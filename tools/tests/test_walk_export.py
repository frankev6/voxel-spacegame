"""Check alias resolution and safe edits outside the imported asset tree."""
from importlib.util import find_spec
from pathlib import Path
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from walk_export import MERCHANTS, export, sources


class WalkExportTests(unittest.TestCase):
    def test_market_dependencies_follow_recipe(self):
        self.assertEqual(len(set(MERCHANTS)), 8)
        for name in MERCHANTS:
            paths = set(sources(name))
            self.assertTrue(all(p.is_file() for p in paths))
            self.assertIn('merchant.py', {p.name for p in paths})
            self.assertEqual(set(MERCHANTS) & {p.stem for p in paths},
                             {name} if name in MERCHANTS[:4] else set())

    @unittest.skipUnless(find_spec('numpy'), 'Export needs NumPy')
    def test_generic_study_reloads_helper_and_retains_last_good_model(self):
        with tempfile.TemporaryDirectory() as work:
            source = Path(work)/'test_study.py'
            helper = Path(work)/'pigment.py'
            dest = Path(work)/'study.dwmodel'
            source.write_text('from studio import part, box\nfrom pigment import tint\n'
                              'def build(variant):\n'
                              '    with part("case"):\n'
                              '        box((0,0,0),(1,1,1),tint)\n')
            helper.write_text('tint="ff6135"')
            self.assertEqual(set(sources(str(source))), {source.resolve(), helper.resolve()})
            export(str(source), dest)
            before = dest.read_bytes()
            self.assertEqual(before[:4], b'DWM1')
            helper.write_text('tint="35d1ff"')
            export(str(source), dest)
            after = dest.read_bytes()
            self.assertNotEqual(before, after)
            helper.write_text('tint=')
            with self.assertRaisesRegex(ValueError, 'export failed'):
                export(str(source), dest)
            self.assertEqual(after, dest.read_bytes())
