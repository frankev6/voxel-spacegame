"""Offline capture checks. No Unity installation or player footage required."""
from pathlib import Path
import runpy
import struct
import subprocess
import sys
import tempfile
import unittest
import zlib


SCRIPT = Path(__file__).resolve().parents[1] / 'playtest' / 'check-wardens.py'
checks = runpy.run_path(str(SCRIPT))


def png(width=1280):
    def chunk(tag, payload):
        return struct.pack('>I', len(payload)) + tag + payload + struct.pack('>I', zlib.crc32(tag + payload))
    header = struct.pack('>2I5B', width, 720, 8, 2, 0, 0, 0)
    rows = zlib.compress(bytes((width * 3 + 1) * 720))
    return b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', header) + chunk(b'IDAT', rows) + chunk(b'IEND', b'')


class PatrolTests(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.root = Path(folder.name)
        self.log = self.root / 'player.log'
        self.log.write_text('Initialize engine version: 6000.6\n')
        self.summary = self.root / 'result.txt'
        self.summary.write_text('PASS   defeated 3   vehicle hits 1   emissions 6')
        self.table = self.root / 'wardens.tsv'
        self.rows = ['frame\ttick\tride\tage\tfired\talive\tfirstHP\tstrikes\tposition']
        for i, name in enumerate(('Ballast', 'Kite', 'Splinter')):
            for n in [*range(0, 174, 3), 173]:
                counters = [0, 0, 0, 0, 0] if n < 12 else [0, 0, 3, 100, 0]
                if n == 173:
                    counters = [9, i + 1, 2, 0, int(i == 2)]
                row = [i * 174 + n, i * 349 + 2*n + 3, name, *counters, '(1.00, 2.00, 3.00)']
                self.rows.append('\t'.join(map(str, row)))
        self.table.write_text('\n'.join(self.rows))

    def test_command_and_sequence(self):
        frame = png()
        for n in range(522):
            (self.root / f'wardens{n:04d}.png').write_bytes(frame)
        result = subprocess.run([sys.executable, str(SCRIPT), str(self.root)],
                                capture_output=True, text=True, timeout=25)
        self.assertEqual(0, result.returncode, result.stderr)
        self.assertIn('522 PNGs, 177 samples', result.stdout)
        path = self.root / 'wardens0001.png'
        path.write_bytes(frame[:-5])
        with self.assertRaisesRegex(ValueError, 'wardens0001.png'):
            checks['check'](self.root)
        path.rename(self.root / 'wardens0522.png')
        with self.assertRaisesRegex(ValueError, 'missing.*0001.*unexpected.*0522'):
            checks['check'](self.root)

    def test_bad_images(self):
        frame = png()
        for data, issue in [(b'', 'signature'), (png(640), '1280x720'),
                            (frame[:-1] + b'x', 'checksum'), (frame[:-12], 'end')]:
            with self.subTest(issue=issue), self.assertRaisesRegex(ValueError, issue):
                path = self.root / 'bad.png'
                path.write_bytes(data)
                checks['check_image'](path)

    def test_samples(self):
        for line, col, value, error in [(0, 0, 'index', 'columns'), (1, 0, '1', 'frame 0'),
                                       (60, 1, '351', 'tick 352'), (119, 2, 'Kite', 'Splinter'),
                                       (2, 3, '-1', 'counter'), (3, 8, '(0, nan, 0)', 'position'),
                                       (5, 5, '2', 'arrivals'), (118, 4, '0', 'Kite: missing'),
                                       (59, 6, '1', 'Ballast: missing'), (177, 7, '0', 'no vehicle hits')]:
            with self.subTest(line=line, col=col), self.assertRaisesRegex(ValueError, error):
                rows = self.rows.copy()
                fields = rows[line].split('\t')
                fields[col] = value
                rows[line] = '\t'.join(fields)
                self.table.write_text('\n'.join(rows))
                checks['check_table'](self.table)
        self.table.write_text('\n'.join(self.rows[:-1]))
        with self.assertRaisesRegex(ValueError, '177 samples'):
            checks['check_table'](self.table)

    def test_log_and_result(self):
        for result in ('FAIL', 'PASS defeated 3 vehicle hits 1 emissions 5'):
            self.summary.write_text(result)
            with self.assertRaisesRegex(ValueError, 'result.txt'):
                checks['check'](self.root)
        for error in ('', 'NullReferenceException: problem', 'Assertion failed', 'Shader error in Sky'):
            self.log.write_text(error)
            with self.assertRaisesRegex(ValueError, 'player.log'):
                checks['check'](self.root)
        self.log.unlink()
        with self.assertRaisesRegex(FileNotFoundError, 'player.log'):
            checks['check'](self.root)


if __name__ == '__main__':
    unittest.main()
