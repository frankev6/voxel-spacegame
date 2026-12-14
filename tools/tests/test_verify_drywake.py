"""Exercise the player proof CLI without launching a game or requiring a specific OS."""
from contextlib import redirect_stderr, redirect_stdout
from io import StringIO
from pathlib import Path
import runpy
import struct
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch


SCRIPT = Path(__file__).resolve().parents[1] / 'verify-drywake.py'


def png_header(width, height):
    return b'\x89PNG\r\n\x1a\n\x00\x00\x00\rIHDR' + struct.pack('>II', width, height)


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
        header = png_header(int(argv[argv.index('-screen-width') + 1]),
                            int(argv[argv.index('-screen-height') + 1]))
        for name in ('start', 'yard', 'keel', 'arch', 'flight', 'landing', 'driver', 'tunnel',
                     'eject', 'needle', 'basalt-before', 'basalt-after'):
            (self.out / (name + '.png')).write_bytes(header + name.encode())
        if '-drywakeFilm' in argv:
            (self.out / 'ticks.txt').write_text('300 3 0\n360 4 0\n')
            count = 98 if '-drywakeFilm15' in argv else 187
            for n in range(1, count + 1):
                (self.out / f'frame{n:04}.png').write_bytes(header)
        return subprocess.CompletedProcess(argv, 0)

    def launch(self, argv, **kwargs):
        self.log.write_text('Unity player')
        return self.capture(argv, **kwargs)

    def test_player_paths_and_timeout(self):
        for name, film in [('Drywake.exe', False), ('Drywake.app', True)]:
            with self.subTest(name=name):
                app = self.root / name
                exe = app if name.endswith('.exe') else app / 'Contents/MacOS/Drywake'
                exe.parent.mkdir(parents=True, exist_ok=True)
                exe.touch()

                with patch('subprocess.run', side_effect=self.launch) as run:
                    self.invoke(app, *(['--film'] if film else []))
                run.assert_called_once()
                argv = run.call_args.args[0]
                self.assertEqual(str(exe), argv[0])
                self.assertEqual(str(self.out), argv[argv.index('-drywakeProof') + 1])
                self.assertEqual(str(self.log), argv[argv.index('-logFile') + 1])
                self.assertEqual('1280', argv[argv.index('-screen-width') + 1])
                self.assertEqual('720', argv[argv.index('-screen-height') + 1])
                self.assertEqual(film, '-drywakeFilm' in argv)
                self.assertFalse({'-drywakeFilm15', '-drywakeDraft', '-drywakeReview'} & set(argv))
                if film:
                    self.assertEqual('30\n', (self.out / 'frame.fps').read_text())
                else:
                    self.assertFalse((self.out / 'frame.fps').exists())
                self.assertEqual(210 if film else 90, run.call_args.kwargs['timeout'])
                self.assertFalse((self.out / 'share').exists())

    def test_preview_sizes_and_selected_stills(self):
        exe = self.root / 'Drywake.exe'
        exe.touch()
        for flags, size, selected in [
                (['--draft', '--film', '--fps', '15'], ('960', '540'), ['keel']),
                (['--review'], ('1920', '1080'), ['basalt-after', 'driver', 'arch'])]:
            with self.subTest(flags=flags):
                self.out = self.root / flags[0]
                self.log = self.out / 'player.log'
                share = self.out / 'share'

                with patch('subprocess.run', side_effect=self.launch) as run:
                    self.invoke(exe, *flags, '--stills', *selected)
                argv = run.call_args.args[0]
                self.assertEqual(size, (argv[argv.index('-screen-width') + 1],
                                        argv[argv.index('-screen-height') + 1]))
                self.assertEqual('--film' in flags, '-drywakeFilm' in argv)
                self.assertEqual('--draft' in flags, '-drywakeDraft' in argv)
                self.assertEqual('--review' in flags, '-drywakeReview' in argv)
                self.assertEqual('15' in flags, '-drywakeFilm15' in argv)
                if '--film' in flags:
                    self.assertEqual('15\n', (self.out / 'frame.fps').read_text())
                self.assertEqual({name + '.png': (self.out / (name + '.png')).read_bytes() for name in selected},
                                 {p.name: p.read_bytes() for p in share.iterdir()})
                self.assertEqual(12, sum(not p.name.startswith('frame') for p in self.out.glob('*.png')))

    def test_player_ignoring_preview_size_blocks_sharing(self):
        exe = self.root / 'Drywake.exe'
        exe.touch()
        for mode, expected in [('--draft', '960x540'), ('--review', '1920x1080')]:
            with self.subTest(mode=mode):
                def launch(argv, **kwargs):
                    run = self.launch(argv, **kwargs)
                    (self.out / 'basalt-after.png').write_bytes(png_header(1280, 720))
                    return run

                with patch('subprocess.run', side_effect=launch), self.assertRaises(SystemExit) as failure:
                    self.invoke(exe, mode, '--stills', 'keel')
                self.assertIn('basalt-after', str(failure.exception))
                self.assertIn(expected, str(failure.exception))
                self.assertFalse((self.out / 'share').exists())

    def test_invalid_film_blocks_rate_and_stills(self):
        exe = self.root / 'Drywake.exe'
        exe.touch()
        for fault in ('gap', 'signature', 'dimensions', 'ignored rate', 'early end'):
            with self.subTest(fault=fault):
                self.out = self.root / fault
                self.log = self.out / 'player.log'

                def launch(argv, **kwargs):
                    if fault == 'ignored rate':
                        return self.launch([arg for arg in argv if arg != '-drywakeFilm15'], **kwargs)
                    run = self.launch(argv, **kwargs)
                    frame = self.out / 'frame0002.png'
                    if fault == 'gap':
                        frame.unlink()
                    elif fault == 'signature':
                        frame.write_bytes(b'!' + frame.read_bytes()[1:])
                    elif fault == 'early end':
                        (self.out / 'ticks.txt').write_text('360 3 0\n420 4 0\n')
                    else:
                        frame.write_bytes(png_header(960, 540))
                    return run

                fps = '15' if fault == 'ignored rate' else '30'
                with patch('subprocess.run', side_effect=launch) as run, self.assertRaises(SystemExit):
                    self.invoke(exe, '--film', '--fps', fps, '--stills', 'keel')
                run.assert_called_once()
                self.assertFalse((self.out / 'frame.fps').exists())
                self.assertFalse((self.out / 'share').exists())

    def test_invalid_options_preserve_previous_output(self):
        exe = self.root / 'Drywake.exe'
        exe.touch()
        self.out.mkdir()
        for name in ('player.log', 'ticks.txt', 'result.txt', 'keel.png', 'stdout'):
            (self.out / name).write_text('Previous ' + name)

        def snapshot():
            return {p.relative_to(self.out): p.read_bytes() for p in self.out.rglob('*') if p.is_file()}

        def rejected(*flags):
            with self.subTest(flags=flags), patch('subprocess.run') as run:
                before = snapshot()
                with self.assertRaises(SystemExit) as failure:
                    self.invoke(exe, *flags)
                self.assertEqual(2, failure.exception.code)
                run.assert_not_called()
                self.assertEqual(before, snapshot())

        rejected('--draft', '--review')
        rejected('--review', '--film')
        rejected('--fps', '15')
        rejected('--film', '--fps', '24')
        rejected('--stills')
        rejected('--stills', 'unknown')
        rejected('--stills', 'keel', 'keel')
        rejected('--stills', 'start', 'yard', 'keel', 'flight')
        (self.out / 'frame0001.png').write_bytes(b'Previous film')
        rejected('--draft', '--film')
        (self.out / 'share').mkdir()
        (self.out / 'share/keel.png').write_bytes(b'Previous selection')
        rejected('--draft', '--stills', 'keel')

    def test_no_selected_stills_from_a_failed_or_incomplete_run(self):
        exe = self.root / 'Drywake.exe'
        exe.touch()
        for fault in ('unselected plate', 'exit', 'exception', 'summary'):
            with self.subTest(fault=fault):
                def launch(argv, **kwargs):
                    run = self.capture(argv, **kwargs)
                    self.log.write_text('Exception: bad input' if fault == 'exception' else 'Unity player')
                    if fault == 'unselected plate':
                        (self.out / 'tunnel.png').unlink()
                    elif fault == 'exit':
                        run.returncode = 1
                    elif fault == 'summary':
                        (self.out / 'result.txt').write_text('FAIL exchange')
                    return run

                with patch('subprocess.run', side_effect=launch), self.assertRaises(SystemExit) as failure:
                    self.invoke(exe, '--review', '--stills', 'keel')
                self.assertEqual(1, failure.exception.code)
                self.assertFalse((self.out / 'share').exists())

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
