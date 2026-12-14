"""Exercise the shared scene through both encoders without a GPU or Editor."""
from io import BytesIO
import json
from math import pi
import struct
import unittest

import numpy as np

import model, shapes, transfer


class TransferTests(unittest.TestCase):
    def setUp(self):
        self.addCleanup(setattr, shapes, 'emit', shapes.emit)
        self.addCleanup(model.reset)
        model.reset()

    def test_organic_shells_and_pores_keep_rgb_and_emission(self):
        verts = np.array([[(0.,0.,0.),(1.,0.,0.),(0.,1.,0.)]])
        for key,kind,emit in (('ffe0a2',0,0),('+ffe0a2',1,1),('@ffe0a2',10,0),('@+ffe0a2',11,1)):
            chunk = next(model.metal_mesh([('part',key,verts)]))
            self.assertEqual(struct.unpack_from('<I',chunk,12)[0], 0xffe0a2 | emit<<24)
            n,_,body = transfer.indexed([(key,verts)])
            rows = np.frombuffer(body,transfer._vertex,count=n)
            np.testing.assert_array_equal(rows['kind'],kind)
            np.testing.assert_array_equal(rows['color'],[[255,224,162]]*3)

    def test_angle_colour_keeps_both_endpoints_and_owner(self):
        verts = np.array([[(0.,0.,0.),(1.,0.,0.),(0.,1.,0.)]])
        chunk = next(model.metal_mesh([('plate','~ff00ff:00ff00',verts)], {'plate':7}))
        self.assertEqual(struct.unpack_from('<I',chunk,12)[0], 0x80000000 | (31<<25) | (31<<15) | (31<<5))
        self.assertEqual(struct.unpack_from('<I',chunk,28)[0], 7<<2)
        with self.assertRaisesRegex(ValueError,'iridescent'):
            next(model.metal_mesh([('plate','~ff00ff',verts)]))

    def test_paired_pigment_survives_unity_vertex_layout(self):
        # The importer reads R, G, B, kind before the three padding bytes.
        verts = np.array([[(0.,0.,0.),(1.,0.,0.),(0.,1.,0.)]])
        for key in ('~37ffcb:984bff','~9bffe7:65baff','~000000:000000','~ffffff:ffffff'):
            chunk = next(model.metal_mesh([('plate',key,verts)]))
            expected = struct.unpack_from('<I',chunk,12)[0]
            n,_,body = transfer.indexed([(key,verts)])
            self.assertEqual(n,3)
            for i in range(n):
                r,g,b,kind = struct.unpack_from('4B',body,i*16+9)
                self.assertEqual(kind & 192,128)
                self.assertEqual((kind<<24) | (r<<16) | (g<<8) | b,expected)
        with self.assertRaisesRegex(ValueError,'iridescent'):
            transfer.indexed([('~ff00ff',verts)])

    def test_render_and_export_share_the_same_corners(self):
        with shapes.at((0,2,3), (0,0,pi/2), 2), model.part('base'):
            with shapes.at((1,0,0), (pi,0,0)), model.part('spinner', (0,1,0)):
                shapes.mesh([(0,0,0),(1,0,0),(0,1,0)],[(0,1,2)],'coat')
                model.socket('lamp',(0,1,.5))
            with model.scenery(), model.part('prop'):
                shapes.box((0,0,0),(3,3,3),'glass')
                model.socket('skip')
        chunks = list(model.batches())
        drawn = list(model.metal_mesh(chunks))
        self.assertEqual(len(drawn),2)
        blob = transfer.encode(chunks)
        self.assertEqual(blob,transfer.encode(model.batches(subject_only=True)))
        stream = BytesIO(blob)
        self.assertEqual(stream.read(8), b'DWM1\1\0\0\0')
        self.assertEqual(stream.read(stream.read(1)[0]), b'spinner')
        n,m = struct.unpack('<II',stream.read(8))
        vertices = np.frombuffer(stream.read(n*16),transfer._vertex)
        indices = np.frombuffer(stream.read(m*4),'<u4')
        base,spinner,lamp = json.loads(stream.read())['nodes']
        self.assertEqual(spinner['parent'],'base')
        self.assertEqual(lamp['parent'],'spinner')
        np.testing.assert_allclose(base['position'],[0,3,-2])
        np.testing.assert_allclose(spinner['position'],[2,0,2],atol=1e-7)
        np.testing.assert_allclose(spinner['rotation'],[1,0,0,0],atol=1e-7)
        np.testing.assert_allclose(lamp['position'],[0,1,0],atol=1e-7)
        np.testing.assert_array_equal(vertices['kind'],2)
        np.testing.assert_array_equal(vertices['color'],[[255,64,25]]*3)
        # Reconstruct world corners from the local millimetres in the emitted triangle.
        _, origin, basis = model.nodes['spinner']
        xyz = origin + (vertices['point'][indices] * .001) @ basis.T
        raster = np.frombuffer(drawn[0],'<f4').take([0,1,2,4,5,6,8,9,10]).reshape(3,3)
        np.testing.assert_allclose(xyz[:,(0,2,1)]*[1,1,-1],raster,atol=1e-6)

    def test_large_extent_and_small_child_choose_independent_precision(self):
        with model.part('tower'):
            shapes.box((0,0,0),(3,3,380),'glass')
            with model.part('ring',(0,0,190)):
                shapes.box((0,0,190),(.1,.01,.1),'+abcdef')
        data = transfer.encode(model.batches())
        nodes = json.loads(data[data.rindex(b'{"nodes"'):])['nodes']
        self.assertEqual([n['millimetres'] for n in nodes],[6,1])

    def test_refuse_empty_duplicate_invalid_and_flattened_subjects(self):
        shapes.box((0,0,0),(1,1,1),'coat')
        with self.assertRaisesRegex(ValueError,'No named geometry'):
            transfer.encode(model.batches())
        model.socket('one')
        for name in ('one','slash/name',''):
            with self.assertRaises(ValueError):
                model.socket(name)
        with model.part('dust'):
            shapes.box((0,0,0),(.0001,)*3,'coat')
        with self.assertRaisesRegex(ValueError,'empty after quantization'):
            transfer.encode(model.batches())


if __name__ == '__main__':
    unittest.main()
