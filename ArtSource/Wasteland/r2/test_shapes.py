"""Reference coordinates for authoring, runnable without Blender or a GPU."""
from math import pi
import unittest

import numpy as np
import shapes as s


class ShapeTests(unittest.TestCase):
    def setUp(self):
        self.calls = []
        self.addCleanup(setattr, s, 'emit', s.emit)
        self.addCleanup(s.reset)
        s.emit = lambda *args: self.calls.append(args)

    def test_nested_socket_and_polygon_follow_same_frame(self):
        with self.assertRaisesRegex(RuntimeError, 'interrupt'):
            with s.at((12,3,2),(0,0,pi/2),2):
                with s.at((0,1,0),(pi/2,0,0),.25):
                    s.mesh([(1,0,0),(0,1,0),(0,0,1)],[(0,1,2)],'glass',.01)
                    np.testing.assert_allclose(s.point((0,1,0)), (10,3,2.5))
                    np.testing.assert_allclose(s.rotation() @ (0,0,1), (1,0,0), atol=1e-9)
                    raise RuntimeError('interrupt')
        verts,faces,key,radius = self.calls.pop()
        np.testing.assert_allclose(verts, [(10,3.5,2),(10,3,2.5),(10.5,3,2)])
        self.assertEqual((faces,key,radius), (((0,1,2),),'glass',.01))
        np.testing.assert_allclose(s.point((1,0,0)), (1,0,0))

    def test_strut_roll_at_vertical_and_horizontal(self):
        # The vertical fallback matters for a non-square beam.
        for axis,corner in [((0,0,1),(1,2,0)), ((0,0,-1),(-1,2,0)), ((1,0,0),(0,-1,-2))]:
            s.beam((0,0,0),axis,2,'iron',4)
            np.testing.assert_allclose(self.calls.pop()[0][0],corner)

    def test_tapered_ends_and_winding(self):
        s.rod((0,0,0),(0,0,1),1,'brass',4,.25)
        verts,faces,_,_ = self.calls.pop()
        np.testing.assert_allclose(verts[[0,4]], [(-1,0,0),(-.25,0,1)])
        self.assertEqual(faces[:2], ((3,2,1,0),(4,5,6,7)))

    def test_coincident_anchors_emit_no_degenerate_mesh(self):
        p = s.V((1,2,3))
        s.beam(p,p,.3,'iron')
        s.rod(p,p,.2,'steel')
        self.assertFalse(self.calls)
        np.testing.assert_array_equal((p-p).normalized(),(0,0,0))


if __name__ == '__main__':
    unittest.main()
