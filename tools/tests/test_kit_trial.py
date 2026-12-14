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


def node(parent='',position=(0,0,0),mesh=''):
    return dict(parent=parent, position=position, mesh=mesh)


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

    def test_traversal_requires_each_controlled_leg(self):
        order = [('under','intact'),('upper','intact'),('under','cut'),('upper','cut'),
                 ('alternate','cut'),('alternate','return'),('upper','restored'),
                 ('pack','stock'),('pack','return')]
        legs = [dict(name=n,state=s,start=i*2,contact=i*2+1,end=i*2+2,grounded=True,
                     status='blocked' if i==3 else 'traversed',progress=4)
                for i,(n,s) in enumerate(order)]
        trial.verify_routes(dict(trips=legs),False)
        for bad in [legs[:1]+legs[2:],legs+[legs[-1]],list(reversed(legs))]:
            with self.assertRaises(ValueError):
                trial.verify_routes(dict(trips=bad),False)
        for change in [dict(status='timeout'),dict(status='clear at sampled points'),
                       dict(contact=0),dict(grounded=False),dict(progress=0)]:
            with self.assertRaises(ValueError):
                trial.verify_routes(dict(trips=[*legs[:1],dict(legs[1],**change),*legs[2:]]),False)
        with self.assertRaises(ValueError):
            trial.verify_routes(dict(trips=legs),True)
        legs[0]['status']='blocked'
        trial.verify_routes(dict(trips=legs),True)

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

    def test_group_shares_lock_and_releases_every_stage_on_error(self):
        second = self.root/'second'
        second.mkdir()
        model = second/'0.dwmodel'
        model.write_bytes(b'new')
        case = dict(file='Assets/KitTrial-second/0.dwmodel',sha=trial.digest(model))
        group = [(second,[case])]
        with trial.staged(self.root,self.run,self.cases,group):
            self.assertEqual((self.root/case['file']).read_bytes(), b'new')
            self.assertTrue((self.root/self.cases[0]['file']).exists())
        self.assertEqual(list(self.assets.iterdir()),[])
        model.write_bytes(b'changed')
        with self.assertRaisesRegex(ValueError, 'Stale'):
            with trial.staged(self.root,self.run,self.cases,group):
                self.fail()
        self.assertEqual(list(self.assets.iterdir()),[])

    def test_no_native_launch_with_mixed_check_only_or_failed_preflight(self):
        with patch.object(trial,'native') as native, patch.object(trial,'prepare') as prepare:
            with patch.object(sys,'argv',['try','bobbin','--then','outlets','--check']), self.assertRaises(SystemExit):
                trial.main()
            prepare.assert_not_called()
            prepare.side_effect = [None,ValueError("bad input")]
            with patch.object(sys,'argv',['try','bobbin','--then','missing.py']), self.assertRaisesRegex(SystemExit,'bad input'):
                trial.main()
            native.assert_not_called()

    def test_stale_group_member_and_cancel_during_copy(self):
        stock = self.root/'Assets/Game/App/Drywake/Art.bytes'
        stock.parent.mkdir(parents=True)
        stock.write_bytes(b'DW02test')
        data = dict(stockSha256=trial.stock_digest(stock), cases=self.cases)
        (self.run/'request.json').write_text(json.dumps(data))
        runs = [(self.run,self.cases)]
        trial.validate_requests(runs,trial.digest(stock))
        with self.assertRaisesRegex(ValueError,'Stale stock'):
            trial.validate_requests(runs,'changed')
        with self.assertRaisesRegex(ValueError,'changed request'):
            trial.validate_requests([(self.run,[])],trial.digest(stock))
        def interrupt(src,dst):
            dst.write_bytes(src.read_bytes())
            trial.signal.raise_signal(trial.signal.SIGTERM)
        with patch.object(trial,'ROOT',self.root), patch.object(trial.sys,'platform','darwin'), \
             patch.object(trial.subprocess,'check_output',return_value=str(self.src)), \
             patch.object(trial.shutil,'copyfile',side_effect=interrupt), \
             patch.object(trial.subprocess,'Popen') as launch:
            with self.assertRaisesRegex(RuntimeError,'Cancelled before'):
                trial.native(runs)
            launch.assert_not_called()
        self.assertFalse((self.assets/'KitTrial-proof').exists())

    def test_busy_and_stale_are_rejected(self):
        from unity_tool_lock import ProjectLock
        with ProjectLock(self.root, 'other'):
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

        # Correct canvas size but capture stopped immediately after the header.
        (self.run/'sheet.png').write_bytes(b'\x89PNG\r\n\x1a\n'+struct.pack('>I4sII',13,b'IHDR',640,360))
        with self.assertRaisesRegex(ValueError,'Incomplete'):
            trial.verify(self.run,self.cases)

    def test_missing_loss_or_wrong_recording_cannot_pass(self):
        case = dict(sha='m',sourceSha256='s')
        (self.run/'drive-1.json').write_text(json.dumps(dict(damageTick=1,repairTick=2,original=5,repaired=7)))
        data = dict(version=1,hz=60,modelSha256='m',sourceSha256='s',
                    samples=[dict(tick=i,owner=owner,present=bool(owner)) for i,owner in enumerate([5,0,7],1)])
        def check():
            (self.run/'turn-1.json').write_text(json.dumps(data))
            return trial.drive_evidence(self.run,1,case)
        self.assertEqual(check()['ticks'],3)
        data['samples'][1]['owner']=5
        with self.assertRaisesRegex(ValueError,'owner at 2'):
            check()
        data['modelSha256']='other'
        with self.assertRaisesRegex(ValueError,'stale'):
            check()

    def test_stock_requires_materialized_lfs(self):
        self.src.write_bytes(b'version https://git-lfs.github.com/spec/v1')
        with self.assertRaisesRegex(ValueError,'git lfs pull'):
            trial.stock_digest(self.src)
        self.src.write_bytes(b'DW02'+bytes(4))
        self.assertEqual(trial.stock_digest(self.src),trial.digest(self.src))

    def test_default_span_and_outlet_lift_come_from_exported_sockets(self):
        bobbin = dict(body=node(),cargo=node('body',(0,.82,0)),
                      wheel_L=node('body',(-.64,.16,0)),wheel_R=node('body',(.64,.16,0)))
        self.assertEqual(trial.bobbin_span(bobbin,{}),.64)
        with self.assertRaisesRegex(ValueError,'wheel_R'):
            trial.bobbin_span(bobbin,dict(span=.52))
        bobbin['wheel_L']['parent']='cargo'
        with self.assertRaisesRegex(ValueError,'wheel_L'):
            trial.bobbin_span(bobbin,{})
        outlets = dict(jet_R=node(mesh='R'),jet_L=node(mesh='L'),pack=node(),
                       exhaust_R=node('jet_R',(0,.073,-.375)),exhaust_L=node('jet_L',(0,0,-.375)),
                       pack_R=node('pack'),pack_L=node('pack'))
        self.assertEqual(trial.outlet_lift(outlets,{}),.073)
        with self.assertRaisesRegex(ValueError,'exhaust_R'):
            trial.outlet_lift(outlets,dict(lift=.18))
        outlets['pack_R']['parent']='jet_R'
        with self.assertRaisesRegex(ValueError,'pack_R'):
            trial.outlet_lift(outlets,{})

    def test_duplicate_part_is_caught_before_launch(self):
        entry = dict(name='wheel',parent='',mesh='wheel')
        self.src.write_bytes(struct.pack('<4sIBcII',b'DWM1',1,1,b'a',3,3)+bytes(60)
                             + json.dumps(dict(nodes=[entry,entry])).encode())
        with self.assertRaisesRegex(ValueError,'duplicate part'):
            trial.describe(self.src)

    def test_wrong_role_missing_guard_moved_hub_and_changed_bake(self):
        from types import SimpleNamespace
        trial_info = dict(case='keel',sourceSha256='recipe',controls=[],parts=[])
        nodes = dict(tyre=node(position=(1.25,.75,1.75),mesh='tyre'),hub=node('tyre'),
                     guard=node(position=(1.25,1.875,2.125),mesh='guard'),bolt=node('guard'),
                     lip=node('guard',(0,.25,0)))
        self.src.with_suffix('.trial.json').touch()
        wheel = dict(id='wheel',node='tyre',mount='hub',profile=6,min=[4,0,4],turn=0,cells=[2,6,6])
        guard = dict(id='plate',node='guard',mount='bolt',profile=2,min=[4,7,7],turn=1,cells=[2,1,3])
        with patch.dict(sys.modules, trial=SimpleNamespace(verify=lambda _:trial_info),
                        fit=SimpleNamespace(report=lambda data,snapshot: dict(summary="test"))):
            for parts, error in (([wheel], 'Missing stock'),([dict(wheel,profile=99)], 'needs game code'),
                                 ([dict(wheel,min=[5,0,4])], 'expected'),([wheel,guard],'Stale stock')):
                trial_info['parts']=parts
                with self.assertRaisesRegex(ValueError,error):
                    trial.wheel_fit(self.src,nodes,dict(stockSha256='bad'))
            # A study can name its controls freely. The actual hierarchy is binding.
            self.assertEqual(trial.wheel_fit(self.src,nodes,None,dict(lift=1))['offset'],.25)
            with self.assertRaisesRegex(ValueError,'lip'):
                trial.wheel_fit(self.src,nodes,None,dict(guard=0))
            nodes['tyre']['parent']='assembly'
            with self.assertRaisesRegex(ValueError,'tyre'):
                trial.wheel_fit(self.src,nodes,None)
            nodes['tyre']['parent']=''
            nodes['edge']=nodes.pop('lip')
            with self.assertRaisesRegex(ValueError,'lip'):
                trial.wheel_fit(self.src,nodes,None)
