import json
import os
from pathlib import Path
import struct
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch

TOOLS = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(TOOLS))
import kit_trial as trial


class TrialTests(unittest.TestCase):
    def setUp(self):
        work = tempfile.TemporaryDirectory()
        self.addCleanup(work.cleanup)
        self.root = Path(work.name)
        self.run = self.root/'proof'
        self.run.mkdir()
        self.assets = self.root/'Assets'
        self.assets.mkdir()
        self.src = self.run/'0.dwmodel'
        self.src.write_bytes(b'fixture')
        self.cases = [dict(file='Assets/KitTrial-proof/0.dwmodel', sha=trial.digest(self.src))]

    def test_missing_study_never_launches_an_editor(self):
        out = subprocess.run([sys.executable, str(TOOLS/'try'), str(self.root/'missing.py')],
                             text=True, capture_output=True, timeout=5)
        self.assertNotEqual(out.returncode,0)
        self.assertIn('No trusted study', out.stderr)

    def test_owned_cleanup_after_error_and_cancellation(self):
        for error in (KeyboardInterrupt, RuntimeError):
            with self.assertRaises(error):
                with trial.staged(self.root,self.run,self.cases):
                    path=self.root/self.cases[0]['file']
                    self.assertEqual(path.read_bytes(),self.src.read_bytes())
                    Path(str(path)+'.meta').touch()
                    path.parent.with_suffix('.meta').touch()
                    raise error('injected')
            self.assertEqual(list(self.assets.iterdir()), [])

    def test_busy_and_stale_are_rejected(self):
        with trial.ProjectLock(self.root, 'other'):
            with patch.dict(os.environ, {'GAME_UNITY_TOOL_LOCK_ROOT':''}):
                with self.assertRaisesRegex(RuntimeError, 'owns this project'):
                    with trial.staged(self.root,self.run,self.cases):
                        self.fail()
        self.src.write_bytes(b'stale')
        with self.assertRaisesRegex(ValueError,'Stale'):
            with trial.staged(self.root,self.run,self.cases):
                self.fail()
        self.assertEqual(list(self.assets.iterdir()), [])

    def test_stale_receipt_skipped_case_or_partial_capture(self):
        xml=self.run/'tests.xml'
        receipt=self.run/'receipt'
        xml.write_text('<test-run><test-case fullname="DrywakeTrialTests.Stage" result="Skipped"/></test-run>')
        with self.assertRaisesRegex(ValueError,'missing'):
            trial.verify(self.run,self.cases)
        xml.write_text(xml.read_text().replace('Skipped','Passed'))
        receipt.write_text('other')
        with self.assertRaisesRegex(ValueError,'Stale'):
            trial.verify(self.run,self.cases)
        receipt.write_text(self.run.name)
        (self.run/'sheet.png').write_bytes(b'partial')
        with self.assertRaisesRegex(ValueError,'frame'):
            trial.verify(self.run,self.cases)

    def test_duplicate_part_is_caught_before_launch(self):
        entry = dict(name='wheel',parent='',mesh='wheel')
        self.src.write_bytes(struct.pack('<4sIBcII',b'DWM1',1,1,b'a',3,3)+bytes(60)
                             + json.dumps(dict(nodes=[entry,entry])).encode())
        with self.assertRaisesRegex(ValueError,'duplicate part'):
            trial.describe(self.src)
