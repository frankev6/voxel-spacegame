"""Exercise the background guard with Python children only."""
import pathlib
import subprocess
import sys
import tempfile
import unittest


GUARD = pathlib.Path(__file__).resolve().parents[1] / 'guard-drywake.py'


class GuardTests(unittest.TestCase):
    def run_guard(self, program, *options, previous=''):
        with tempfile.TemporaryDirectory() as folder:
            root = pathlib.Path(folder)
            (root / 'job.log').write_text(previous)
            result = subprocess.run([sys.executable, str(GUARD), '--log', 'guard.log',
                                     '--watch', 'job.log', *options, '--', sys.executable,
                                     '-u', '-c', program], cwd=root, timeout=10, capture_output=True)
            return result.returncode, (root / 'guard.log').read_text() + result.stderr.decode()

    def test_exit_and_stale_log(self):
        code, report = self.run_guard('print("finished")', previous='Exception: yesterday')
        self.assertEqual(code, 0, report)
        self.assertIn('finished', report)
        code, report = self.run_guard('raise SystemExit(7)')
        self.assertEqual(code, 7, report)

    def test_only_the_known_editmode_fixtures_defer_to_nunit(self):
        import runpy
        watch = runpy.run_path(str(GUARD))['Watch']
        with tempfile.TemporaryDirectory() as folder:
            path = pathlib.Path(folder) / 'test-editmode.log'
            editor, ordinary = watch(path, True), watch(path)
            path.write_text('InvalidOperationException: boom\nArgumentException: bad slot\n')
            self.assertTrue(editor.check())
            with self.assertRaises(ValueError):
                ordinary.check()
            with path.open('a') as stream:
                stream.write('InvalidOperationException: boom on a different path\n')
            with self.assertRaises(ValueError):
                editor.check()

    def test_failure_in_final_output_overrides_zero(self):
        code, report = self.run_guard('print("Shader error in Drywake/Sky")')
        self.assertEqual(code, 1, report)
        self.assertIn('Shader error', report)

    def test_replaced_log_and_process_group(self):
        # Let a descendant report receiving the signal before it exits.
        code, report = self.run_guard("""
import subprocess, sys, time
subprocess.Popen([sys.executable, '-u', '-c', '''
import signal, sys, time
def stop(*args):
    print("descendant stopped")
    sys.exit()
signal.signal(signal.SIGTERM, stop)
open("job.log", "w").write("NullReferenceException: broken")
time.sleep(6)
'''])
time.sleep(6)
""", '--timeout', '3', previous='old')
        self.assertEqual(code, 1, report)
        self.assertIn('NullReferenceException', report)
        self.assertIn('descendant stopped', report)

    def test_transient_denial_during_exit_still_reaps_child(self):
        import runpy
        import signal
        from unittest.mock import Mock, call, patch
        cleanup = runpy.run_path(str(GUARD))['cleanup']
        child = Mock(pid=987)
        with patch('os.killpg',side_effect=[None,PermissionError(),ProcessLookupError()]) as send:
            cleanup(child)
        self.assertEqual(send.call_args_list,[call(987,signal.SIGTERM),call(987,0),call(987,0)])
        child.wait.assert_called_once()
        with patch('os.killpg',side_effect=PermissionError()), self.assertRaises(PermissionError):
            cleanup(child)

    def test_stall_and_deadline(self):
        code, report = self.run_guard('import time; time.sleep(6)', '--stall', '0.35')
        self.assertEqual(code, 124, report)
        self.assertIn('no progress', report)
        code, report = self.run_guard('import time\nfor i in range(100): print(i); time.sleep(0.05)',
                                      '--stall', '1', '--timeout', '0.5')
        self.assertEqual(code, 124, report)
        self.assertIn('deadline', report)


if __name__ == '__main__':
    unittest.main()
