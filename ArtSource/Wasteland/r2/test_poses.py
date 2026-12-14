"""Named local motion in tilted frames, without Metal or Unity."""
from pathlib import Path
import sys
import unittest
from unittest.mock import patch

import numpy as np

import model
import shapes
from poses import frame, hinge, pose, rotor, sequence, slide, two_link


def apply(matrix,point):
    return matrix[:3,:3] @ point + matrix[:3,3]


class PoseTests(unittest.TestCase):
    def setUp(self):
        self.addCleanup(setattr,shapes,'emit',shapes.emit)
        self.addCleanup(model.reset)
        model.reset()

    def test_local_pivot_carried_by_tilted_parent(self):
        with shapes.at((1,2,3),(0,0,np.pi/2)), model.part('base'):
            with model.part('pin',(1,0,0)):
                model.socket('tip',(2,0,0))
        direct = frame(origin=(.5,0,0))
        matrices = pose(dict(base=direct,pin=hinge((0,0,1),100,(-30,90))))['matrices']
        np.testing.assert_allclose(apply(matrices['tip'],model.nodes['tip'][1]),(0,3.5,3),atol=1e-10)
        np.testing.assert_allclose(rotor((0,0,2),810),rotor((0,0,1),90),atol=1e-10)
        with self.assertRaisesRegex(ValueError,'limits'):
            hinge((0,1,0),0,(20,-20))
        with self.assertRaisesRegex(ValueError,'axis'):
            slide((0,0,0),0)
        with self.assertRaisesRegex(ValueError,'writers'):
            pose([('base',direct),('base',direct)])
        with self.assertRaisesRegex(ValueError,'cycle'):
            pose({},dict(base=('tip','pin')))

    def test_span_follows_pin_and_hides_at_collapse(self):
        with model.part('cable'):
            model.socket('label')
        with model.part('a'):
            model.socket('start')
        with model.part('b',(2,0,0)):
            model.socket('end',(2,0,0))
        links = dict(cable=('start','end'))
        sample = pose(dict(b=slide((1,0,0),-2)),links)
        self.assertEqual(sample['hidden'],{'cable','label'})
        sample = pose(dict(b=slide((1,0,0),-3)),links)
        self.assertFalse(sample['hidden'])
        np.testing.assert_allclose(apply(sample['matrices']['cable'],[2,0,0]),[-1,0,0],atol=1e-9)
        with self.assertRaisesRegex(ValueError,'writers'):
            pose(dict(cable=np.eye(4)),links)

    def test_target_clamps_without_stretch_and_bends_either_way(self):
        a,b,c = map(np.array,[(0,0,0),(1,0,0),(2,0,0)])
        for side in (-1,1):
            upper,lower,miss = two_link(a,b,c,[1,0,0],[0,side,0])
            elbow = apply(upper,b)
            self.assertEqual(miss,0)
            self.assertGreater(side*elbow[1],.85)
            np.testing.assert_allclose(elbow+(upper @ lower)[:3,:3]@(c-b),[1,0,0],atol=1e-9)
        self.assertAlmostEqual(two_link(a,b,c,[0,0,4])[2],2.)
        self.assertAlmostEqual(two_link(a,b,[3,0,0],a)[2],1.)

    def test_bobbin_keeps_all_pins_attached_at_two_spans(self):
        with patch.object(sys,'path',[str(Path(__file__).resolve().parents[1]/'studies'),*sys.path]):
            import bobbin
        for variant,span in ((2,.52),(3,.64)):
            model.reset()
            with patch.dict(bobbin.DESIGN,span=span):
                bobbin.build(variant)
                samples = sequence(vars(bobbin),'fold')
                self.assertEqual(len(samples),6)
                self.assertEqual(len(sequence(vars(bobbin),'spin',fps=24)),14)
                _,_,basis = model.nodes['body']
                for i in (2,0,4,1,5,3,0,2):
                    m = pose(bobbin.poses('fold',i/5))['matrices']
                    for node,transform in m.items():
                        np.testing.assert_allclose(transform,samples[i]['matrices'][node],atol=1e-10)
                        if i in (0,5):
                            np.testing.assert_allclose(transform,np.eye(4),atol=1e-9)
                    for tag,(base,knee,tip) in bobbin.arms.items():
                        a,b,c = (basis@point for point in (base,knee,tip))
                        upper,lower = m['arm_'+tag],m['rod_'+tag]
                        guard,rim = m['guard_'+tag[0]],m['wheel_'+tag[0]]
                        np.testing.assert_allclose(apply(m['body'],a),apply(upper,a),atol=1e-9)
                        np.testing.assert_allclose(apply(upper,b),apply(lower,b),atol=1e-9)
                        np.testing.assert_allclose(apply(guard,c),apply(lower,c),atol=1e-9)
                        np.testing.assert_allclose(apply(rim,c),apply(lower,c),atol=1e-9)
                        if i==2:
                            self.assertGreater(np.linalg.norm(rim-guard),.2)
                            np.testing.assert_allclose(guard[:3,:3],np.eye(3),atol=1e-9)
