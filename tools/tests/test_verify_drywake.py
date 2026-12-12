"""Exercise the player proof CLI without launching a game or requiring a specific OS."""
from contextlib import redirect_stderr, redirect_stdout
from io import StringIO
from pathlib import Path
import runpy
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch


SCRIPT = Path(__file__).resolve().parents[1] / 'verify-drywake.py'


class PlayerProofTests(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory(prefix='Drywake QA ')
        self.addCleanup(folder.cleanup)
        self.root = Path(folder.name).resolve()
        self.out = self.root / 'Proof folder'
        self.log = self.out / 'player.log'
        self.errors = StringIO()

    def invoke(self, app, *flags):
        argv = [str(SCRIPT), '--app', str(app), '--output', str(self.out), *flags]
        with patch.object(sys, 'argv', argv), redirect_stdout(StringIO()), redirect_stderr(self.errors):
            runpy.run_path(str(SCRIPT), run_name='__main__')

    def capture(self, argv, **kwargs):
        (self.out / 'result.txt').write_text('PASS exchange', encoding='utf-8-sig')
        for name in ('start', 'yard', 'keel', 'arch', 'flight', 'landing', 'driver', 'tunnel',
                     'eject', 'needle', 'basalt-before', 'basalt-after'):
            (self.out / (name + '.png')).touch()
        return subprocess.CompletedProcess(argv, 0)

    def test_player_paths_and_timeout(self):
        for name, film in [('Drywake.exe', False), ('Drywake.app', True)]:
            with self.subTest(name=name):
                app = self.root / name
                exe = app if name.endswith('.exe') else app / 'Contents/MacOS/Drywake'
                exe.parent.mkdir(parents=True, exist_ok=True)
                exe.touch()

                def launch(argv, **kwargs):
                    self.log.write_text('Unity player')
                    return self.capture(argv, **kwargs)

                with patch('subprocess.run', side_effect=launch) as run:
                    self.invoke(app, *(['--film'] if film else []))
                run.assert_called_once()
                argv = run.call_args.args[0]
                self.assertEqual(str(exe), argv[0])
                self.assertEqual(str(self.out), argv[argv.index('-drywakeProof') + 1])
                self.assertEqual(str(self.log), argv[argv.index('-logFile') + 1])
                self.assertEqual(film, '-drywakeFilm' in argv)
                self.assertEqual(210 if film else 90, run.call_args.kwargs['timeout'])

    def test_missing_executable_preserves_previous_evidence(self):
        self.out.mkdir()
        self.log.write_text('Previous run')
        with patch('subprocess.run') as run, self.assertRaises(SystemExit) as failure:
            self.invoke(self.root / 'Drywake.exe')
        self.assertEqual(2, failure.exception.code)
        self.assertIn('Player not found', self.errors.getvalue())
        self.assertEqual('Previous run', self.log.read_text())
        run.assert_not_called()

    def test_previous_log_cannot_verify_a_new_run(self):
        exe = self.root / 'Drywake.exe'
        exe.touch()
        self.out.mkdir()
        self.log.write_text('Previous run')
        with patch('subprocess.run', side_effect=self.capture), self.assertRaises(SystemExit) as failure:
            self.invoke(exe)
        self.assertEqual(1, failure.exception.code)
        self.assertIn('No player log', self.errors.getvalue())
