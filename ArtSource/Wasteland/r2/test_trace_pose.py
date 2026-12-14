"""Committed Unity tick witnesses, including cuts between two installations."""
from math import sin, cos, radians, pi
import unittest

import numpy as np

import model
import shapes
import trace_pose


def row(tick,spin,steer,travel,owner=3,revision=1):
    # Independent equations for Unity Y-steer after X-spin. Child lip is +.25 m.
    x,y = radians(spin), radians(steer)
    hub = [1.25,.75+travel,1.75]
    rim = np.array(hub)+.75*np.array([sin(y)*sin(x),cos(x),cos(y)*sin(x)])
    sx,cx,sy,cy = sin(x/2),cos(x/2),sin(y/2),cos(y/2)
    guard = 1.875+max(0,travel-.10)
    return dict(tick=tick,owner=owner,revision=revision,spin=spin,deltaSpin=2,steer=steer,
                travel=travel,present=bool(owner),hub=hub,rim=rim.tolist(),
                rotation=[cy*sx,sy*cx,-sy*sx,cy*cx],guard=[1.25,guard,2.125],lip=[1.25,guard+.25,2.125])


class ReplayTests(unittest.TestCase):
    def setUp(self):
        self.addCleanup(setattr,shapes,'emit',shapes.emit)
        self.addCleanup(model.reset)
        model.reset()
        with shapes.at((1.25,-1.75,.75)),model.part('tyre'):
            model.socket('hub')
            model.fitting('wheel',profile=6,mount='hub',axle=(1,0,0),travel=(0,0,1))
        with shapes.at((1.25,-2.125,1.875),(0,0,pi/2)),model.part('guard'):
            model.socket('anchor')
            model.socket('lip',(0,0,.25))
            model.fitting('guard',profile=2,mount='anchor')
        self.rows = [row(19,359,-33,-.33), row(20,1,33,.236), row(21,0,0,0,0,2),
                     row(22,12,-20,.02,9,3), row(23,14,-24,.15,9,3), row(24,16,-22,.18,9,3)]
        self.data = dict(version=1,hz=60,slot=[4,0,4],modelSha256='model',sourceSha256='source',samples=self.rows)

    def replay(self):
        return trace_pose.replay(self.data,'model','source')

    def test_exact_poses_every_tick_and_absence(self):
        result = self.replay()
        self.assertEqual([p['time'] for p in result],[i/60 for i in range(6)])
        self.assertEqual(result[2]['hidden'],{'tyre','hub'})
        self.assertFalse(result[3]['hidden'])
        self.assertAlmostEqual(result[1]['matrices']['guard'][2,3],.136)
        self.assertAlmostEqual(result[3]['matrices']['guard'][2,3],0.)

    def test_wrap_then_guard_rise_and_cut(self):
        a,b,loss,repair,_,_ = self.rows
        sample = trace_pose.blend(a,b,.5)
        self.assertAlmostEqual(sample['spin'],360.)
        self.assertEqual(sample['steer'],0)
        self.assertEqual(trace_pose.blend(a,b,1),b)
        view = trace_pose.sample(sample,'tyre','guard')
        self.assertAlmostEqual(view['matrices']['guard'][2,3],0.)
        for x,y in [(a,dict(b,reset=True)), (a,dict(b,owner=4)),(b,loss),(loss,repair)]:
            with self.assertRaisesRegex(ValueError,'break'):
                trace_pose.blend(x,y,.5)

    def test_midpoint_checks_channels_and_composed_pose(self):
        self.rows[0]['mid'] = dict(hub=[])
        self.rows[1]['mid'] = row(19.5,360,0,-.047)
        self.replay()
        self.rows[1]['mid']['guard'][1] += .068
        with self.assertRaisesRegex(ValueError,'tick 19.5 / guard'):
            self.replay()

    def test_recorded_phase_and_owner_break(self):
        self.rows[1]['deltaSpin'] += 360
        self.replay()
        self.rows[1]['deltaSpin'] -= .2
        with self.assertRaisesRegex(ValueError,'tick 20 / spin increment'):
            self.replay()
        self.rows[1]['deltaSpin'] = 2
        self.rows[3]['owner'] = self.rows[0]['owner']
        with self.assertRaisesRegex(ValueError,'reused a removed wheel'):
            self.replay()

    def test_digest_ticks_and_first_bad_node(self):
        with self.assertRaisesRegex(ValueError,'Stale trace'):
            trace_pose.replay(self.data,'model','other')
        self.rows[3]['tick'] += 1
        with self.assertRaisesRegex(ValueError,'tick after 21'):
            self.replay()
        self.rows[3]['tick'] -= 1
        self.rows[3]['revision'] = 0
        with self.assertRaisesRegex(ValueError,'stale revision'):
            self.replay()
        self.rows[3]['revision'] = 3
        self.rows[-1]['lip'][1] += .25
        self.rows[1]['rim'][0] += .0012
        with self.assertRaisesRegex(ValueError,'tick 20 / rim'):
            self.replay()
        self.rows[1]['rim'][0] -= .0003
        with self.assertRaisesRegex(ValueError,'tick 24 / lip'):
            self.replay()
