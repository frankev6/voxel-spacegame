"""Clearance witnesses are local geometry estimates, never workshop verdicts."""
import copy
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest

import numpy as np

import fit
import trial


class FitTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        logs = trial.ROOT/'Logs'
        logs.mkdir(exist_ok=True)
        cls.directory = tempfile.TemporaryDirectory(dir=logs)
        cls.addClassCleanup(cls.directory.cleanup)
        cls.model = Path(cls.directory.name)/'corner.dwmodel'
        cls.command = [sys.executable, str(trial.ROOT/'tools/pv'), 'keel_wheel', '--unity', str(cls.model)]
        subprocess.run(cls.command, check=True, timeout=15)
        cls.rest = trial.verify(cls.model)

    def test_stock_gap_and_intrusion(self):
        data = copy.deepcopy(self.rest)
        result = fit.report(data)
        self.assertTrue(result['complete'])
        self.assertLessEqual(result['maxStep'],.125)
        self.assertGreater(result['minimum'],.01)
        self.assertIn('unaudited',result['summary'])
        self.assertEqual([t['status'] for t in result['probes']], ['Wheel travel','Needs support'])
        self.assertAlmostEqual(result['trim'][1],.062)
        self.assertAlmostEqual(result['trim'][0],-.018)
        for surface in data['parts'][1]['boxes']:
            surface['center'][1] -= .25
        clash = fit.report(data)
        self.assertEqual(clash['issue'],'Visual clash')
        self.assertLess(clash['minimum'],0)
        np.testing.assert_allclose(result['seat']['opening'][1],[3.25,.30,.30])
        self.assertGreater(result['seat']['head'][2],result['seat']['socket'][2])

    def test_mirror_and_corner(self):
        data = copy.deepcopy(self.rest)
        for part in data['parts']:
            part['min'][0] = -part['min'][0]-part['cells'][0]
            for box in part.get('boxes',[]):
                box['center'][0] *= -1
        left = fit.report(data)
        right = fit.report(self.rest)
        self.assertEqual(left['trim'],right['trim'][::-1])
        self.assertAlmostEqual(left['minimum'],right['minimum'])
        a = dict(min=[0,0,0],cells=[1]*3)
        for x, expected in [([1,0,0],True),([1,1,0],False),([1,1,1],False)]:
            self.assertEqual(fit.touch(a,dict(min=x,cells=[1]*3)),expected)

    def test_mid_stroke_and_limits(self):
        ring = [.20,.75]
        box = dict(center=[0,.8,0],size=[.012]*3,name='stop')
        endpoints = fit.sweep(np.zeros(3),ring,[box],.33,.236,39.,12)
        self.assertFalse(endpoints['complete'])
        self.assertEqual(endpoints['issue'],'Sample limit')
        self.assertGreater(endpoints['minimum'],0)
        full = fit.sweep(np.zeros(3),ring,[box],.33,.236,39.)
        self.assertLess(full['minimum'],0)
        self.assertAlmostEqual(full['travel'],.05)
        for sign in (-1,1):
            # At the equator only the matching lock can put a point here.
            c,s = fit.axes(sign*39)
            box['center'] = [.75*s,0,.75*c]
            hit = fit.sweep(np.zeros(3),ring,[box],.33,.236,39.)
            self.assertEqual(hit['steer'],sign*39)
            self.assertLess(hit['minimum'],0)

    def test_snapshot_and_plain_text(self):
        snap = dict(self.rest['parts'][0], revision=17, hub=[1.25,.75,1.75],
                    width=.5, droop=.33, bump=.236, radius=.75, steer=28.)
        result = fit.report(self.rest,snap)
        self.assertEqual(result['lock'],28.)
        self.assertIn('native revision 17',result['summary'])
        snap['hub'][0] += .25
        with self.assertRaisesRegex(ValueError,'hub'):
            fit.report(self.rest,snap)
        reply = subprocess.check_output([*self.command,'--inspect','text'],text=True,timeout=15)
        self.assertIn('Wheel travel',reply)
        self.assertIn('3.25 × 0.30 × 0.30',reply)

    def test_unusual_material_can_supply_explicit_tread(self):
        import model
        import shapes
        self.addCleanup(setattr,shapes,'emit',shapes.emit)
        self.addCleanup(model.reset)
        model.reset()
        with model.part('wheel'):
            shapes.box((0,0,0),(.4,1.4,1.4),'coat')
            model.socket('mount')
            model.fitting('front',profile=6,mount='mount',axle=(1,0,0),
                          travel=(0,0,1),rubber=(.2,.7))
        self.assertEqual(model.fittings['front']['rubber'],[.2,.7])

    def test_overlay_is_disposable(self):
        import model
        import shapes
        import transfer
        self.addCleanup(setattr,shapes,'emit',shapes.emit)
        self.addCleanup(model.reset)
        model.reset()
        model.fittings.update({p['id']:p for p in self.rest['parts']})
        for item in model.fittings.values():
            with model.part(item['node']):
                shapes.box((0,0,0),(.1,.12,.14),'coat')
        chunks = list(model.batches())
        original = transfer.encode(chunks)
        views = dict(CASE='keel',VIEWS=[None]*3)
        overlay = fit.inspect(views, dict(inspect='cells,faces,axis'),chunks)
        self.assertGreater(len(overlay),len(chunks))
        self.assertEqual(transfer.encode(overlay),original)
