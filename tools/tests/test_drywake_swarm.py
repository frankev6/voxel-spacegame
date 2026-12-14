"""Exercise the Blender-only client without contacting Newton or launching Blender."""
from contextlib import redirect_stderr, redirect_stdout
from io import StringIO
import json
from pathlib import Path
import runpy
import shlex
import subprocess
import sys
import unittest
from unittest.mock import patch


SCRIPT = Path(__file__).resolve().parents[1] / "drywake-swarm.py"


class SwarmPreviewTests(unittest.TestCase):
    def invoke(self, *args, reply=None, expected=0):
        output, errors = StringIO(), StringIO()
        with patch("subprocess.run", side_effect=reply) as run, \
                patch.object(sys, "argv", [str(SCRIPT), *args]), \
                redirect_stdout(output), redirect_stderr(errors):
            code = 0
            try:
                runpy.run_path(str(SCRIPT), run_name="__main__")
            except SystemExit as exc:
                code = exc.code
        self.assertEqual(code, expected, errors.getvalue())
        if reply is None:
            run.assert_not_called()
        return output.getvalue(), errors.getvalue(), run.call_count

    def planned(self, *args):
        output, _, _ = self.invoke("--plan", *args)
        jobs = {}
        for cmd in json.loads(output):
            self.assertEqual(cmd[:4], ["newton", "ops", "run", "--host"])
            self.assertNotIn("--repo", cmd)
            host = cmd[4]
            self.assertNotIn(host, jobs)
            self.assertEqual(cmd[5:7], ["--cwd", "/" if host == "mac" else "~"])
            self.assertEqual(cmd[-3:-1], ["--json", "--"])
            command = cmd[-1]
            argv = shlex.split(command.split('exec "$exe" ', 1)[1])
            self.assertIn("--disable-autoexec", argv)
            self.assertIn("--factory-startup", argv)
            script = argv[argv.index("--python-expr") + 1]
            jobs[host] = command, script, argv[argv.index("--") + 1:]
        return jobs

    def test_probe_plans_one_job_per_physical_gpu(self):
        jobs = self.planned("--probe")
        self.assertEqual(set(jobs), {"mac", "newton-windows"})
        probe = (SCRIPT.parent / "drywake-render-probe.py").read_text(encoding="utf-8")
        self.assertEqual(jobs["mac"][1:], (probe, ["METAL", "--quick"]))
        self.assertEqual(jobs["newton-windows"][1:], (probe, ["OPTIX", "--quick"]))

    def test_staged_paths_survive_shell_quoting_with_exact_worker(self):
        scene = "/Work/O'Brien $draft (2)/angle #1.blend"
        out = "/Work/June & July/frames 01"
        pc_scene = r"C:\Diver's work\Camera $3.blend"
        pc_out = r"D:\Day & night\draft 01"
        jobs = self.planned("--mac", scene, out, "--windows", pc_scene, pc_out, "--mode", "motion",
                            "--frames", "1:48:2", "--samples", "3", "--width", "640")
        self.assertEqual(set(jobs), {"mac", "newton-windows"})
        worker = (SCRIPT.parent / "drywake-blender-preview.py").read_text(encoding="utf-8")
        for host, backend, source, target in (("mac", "METAL", scene, out),
                                             ("newton-windows", "OPTIX", pc_scene, pc_out)):
            with self.subTest(host=host):
                command, script, flags = jobs[host]
                self.assertEqual(script, worker)
                self.assertEqual(flags, ["--scene", source.replace("\\", "/"),
                                         "--out", target.replace("\\", "/"), "--version", "5.2.2",
                                         "--backend", backend, "--mode", "motion", "--frames",
                                         "1:48:2", "--samples", "3", "--width", "640"])
                self.assertNotIn("for f in", command)

    def test_windows_only_pins_release_and_defaults_to_draft(self):
        jobs = self.planned("--windows", "C:/shot.blend", "C:/out", "--version", "5.1.0")
        self.assertEqual(set(jobs), {"newton-windows"})
        command, _, flags = jobs["newton-windows"]
        self.assertIn("Blender 5.1/blender.exe", command)
        self.assertEqual(flags[-6:], ["--version", "5.1.0", "--backend", "OPTIX", "--mode", "draft"])

    def test_invalid_requests_do_not_dispatch_even_the_first_host(self):
        mac = ("--mac", "/scene.blend", "/out")
        for args in ((), ("--probe", *mac), ("--pc", "C:/scene.blend", "C:/out"),
                     (*mac, "--mode", "motion"), (*mac, "--version", "5.2"),
                     ("--mac", "scene.blend", "/out"), ("--mac", "/scene.png", "/out"),
                     ("--mac", "/scene.blend", "/out/../other"),
                     (*mac, "--windows", "C:/shot.blend", "relative"),
                     (*mac, "--windows", "C:/broken\npath.blend", "C:/out")):
            with self.subTest(args=args):
                self.invoke(*args, expected=2)

    def test_uncertain_submission_reports_other_job_and_never_retries(self):
        def fake_run(cmd, **kwargs):
            if cmd[4] == "mac":
                raise subprocess.TimeoutExpired(cmd[:5], kwargs["timeout"])
            return subprocess.CompletedProcess(cmd, 0, json.dumps({"runId": "preview-job"}), "")

        output, errors, calls = self.invoke("--probe", reply=fake_run, expected=1)
        self.assertEqual(calls, 2)
        self.assertIn("newton-windows preview-job", output)
        self.assertIn("mac", errors)
        self.assertIn("status", errors)
