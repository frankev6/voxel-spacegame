"""Run python3 ArtSource/Wasteland/r2/test_facets.py from the checkout."""
from collections import Counter
import unittest

import numpy as np

from facets import triangles


cube = [(x,y,z) for z in (-1,1) for x,y in ((-1,-1),(1,-1),(1,1),(-1,1))]
faces = [(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]


class FacetTests(unittest.TestCase):
    def test_chamfered_boxes_are_closed_and_outward(self):
        verts = np.array(cube) * (.0001,1,.5)
        body, edges = triangles(np.vstack([verts,verts]), faces+[tuple(i+8 for i in f) for f in faces], .1)
        self.assertEqual((len(body),len(edges)), (24,64))
        mesh = np.concatenate((body,edges))
        self.assertEqual(mesh.dtype, np.float32)
        a,b,c = mesh.transpose(1,0,2)
        self.assertTrue((np.einsum('ij,ij->i',np.cross(b-a,c-a),a) > 0).all())
        lines = Counter((tuple(p),tuple(q)) for tri in mesh for p,q in zip(tri,tri[[1,2,0]]))
        self.assertTrue(all(lines[q,p] == count == 2 for (p,q),count in lines.items()))

    def test_four_spokes_meet_in_a_closed_cap(self):
        pyramid = cube[:4] + [(0,0,1)]
        sides = [faces[0]] + [(i,(i+1)%4,4) for i in range(4)]
        body, edges = triangles(pyramid,sides,.04)
        self.assertEqual((len(body),len(edges)), (6,22))
        a,b,c = np.concatenate((body,edges)).transpose(1,0,2)
        self.assertTrue((np.einsum('ij,ij->i',np.cross(b-a,c-a),a) > 0).all())

    def test_concave_cap_area_in_both_directions(self):
        # Last Tide's original torn launch fin has a reentrant corner.
        fin = [(x,0,z) for x,z in [(7,11),(17,7),(17,14),(14,21),(12,22),(8,31)]]
        for order in [list(range(6)),list(reversed(range(6)))]:
            mesh, edges = triangles(fin,[order])
            self.assertEqual((len(mesh),len(edges)), (4,0))
            a,b,c = mesh.transpose(1,0,2)
            signed = np.cross(b-a,c-a)[:,1]
            self.assertTrue((signed*signed[0]>0).all())
            self.assertAlmostEqual(abs(signed.sum()), abs(np.cross(fin,np.roll(fin,-1,axis=0))[:,1].sum()))

    def test_reject_invalid_faces_and_unclosed_bevel(self):
        for bad in [[(0,1,8)],[(0,1)],[(0,-1,2)]]:
            with self.assertRaises(ValueError):
                triangles(cube,bad)
        with self.assertRaisesRegex(ValueError,'closed'):
            triangles(cube,faces[:-1],.01)


if __name__ == '__main__':
    unittest.main()
