"""Exercise the complete CLI without Blender, Metal or Unity."""
from io import BytesIO
import json
from math import pi
from pathlib import Path
import struct
import subprocess
import sys
import tempfile
import unittest

import numpy as np

import model, shapes, transfer, trial


def unpack(path):
    stream = BytesIO(path.read_bytes())
    magic, count = struct.unpack('<4sI', stream.read(8))
    assert magic == b'DWM1'
    meshes = {}
    for _ in range(count):
        key = stream.read(stream.read(1)[0]).decode('ascii')
        n, m = struct.unpack('<II', stream.read(8))
        meshes[key] = np.frombuffer(stream.read(n*16), transfer._vertex)['point']
        stream.seek(m*4,1)
    return meshes, {n['name']:n for n in json.load(stream)['nodes']}


class ProfileTests(unittest.TestCase):
    def setUp(self):
        self.addCleanup(setattr, shapes, 'emit', shapes.emit)
        self.addCleanup(model.reset)
        model.reset()

    def test_negative_bounds_across_seams_and_turns(self):
        for q in range(4):
            w,d = (3,2) if q%2 == 0 else (2,3)
            center = ((-17+w/2)*.25,(15+d/2)*.25,-.125)
            name = f'slab{q}'
            with shapes.at(center,(0,0,q*pi/2)), model.part(name):
                model.socket(f'pin{q}')
                model.fitting(name, profile=2, mount=f'pin{q}', cells=(3,2,1))
            p = model.fittings[name]
            self.assertEqual((p['min'],p['cells'],p['turn']), ([-17,-1,-15-d],[w,1,d],q))

    def test_ownership_and_alignment(self):
        with model.part('other'):
            model.socket('pin')
        with model.part('tyre'):
            model.socket('hub')
            model.socket('shifted',(.25,0,0))
            for reason, params in [
                    ('socket',dict(profile=6, mount='pin')),
                    ('socket',dict(profile=2, mount='missing')),
                    ('shifted',dict(profile=6, mount='shifted')),
                    ('axle',dict(profile=6, mount='hub', axle=(0,0,0))),
                    ('travel',dict(profile=6, mount='hub', axle=(1,0,0), travel=(0,0,np.nan))),
                    ('profile',dict(profile=80, mount='hub')),
                    ('cells',dict(profile=6, mount='hub', cells=(2,6,6.1)))]:
                with self.assertRaisesRegex(ValueError, reason):
                    model.fitting('front', **params)
            model.fitting('front', profile=6, mount='hub', axle=(1,0,0), travel=(0,0,1))
        with model.part('other_wheel'):
            with self.assertRaisesRegex(ValueError, 'unique'):
                model.fitting('front', profile=6, mount='hub')


class TrialTests(unittest.TestCase):
    def setUp(self):
        logs = trial.ROOT/'Logs'
        logs.mkdir(exist_ok=True)
        folder = tempfile.TemporaryDirectory(dir=logs)
        self.addCleanup(folder.cleanup)
        self.path = Path(folder.name)/'test.dwmodel'
        self.meta = self.path.with_suffix('.trial.json')

    def export(self, *args, success=True):
        command = [sys.executable, str(trial.ROOT/'tools/pv'), *args, '--unity', str(self.path)]
        run = subprocess.run(command, capture_output=True, text=True, timeout=15)
        self.assertEqual(run.returncode == 0, success, run.stderr)
        return run.stderr

    def test_stock_and_raised_guard_keep_the_mount(self):
        self.export('keel_wheel')
        data = trial.verify(self.path)
        wheel,guard = data['parts']
        self.assertEqual((wheel['min'],wheel['cells'],wheel['axle'],wheel['travel']),
                         ([4,0,4],[2,6,6],[1,0,0],[0,1,0]))
        self.assertEqual((guard['min'],guard['cells'],guard['turn']),([4,7,7],[2,1,3],1))
        meshes, nodes = unpack(self.path)
        self.assertEqual(set(meshes), {'tyre','guard','carrier'})
        xs = meshes['tyre'][:,0]
        self.assertEqual((xs.min(),xs.max()), (-232,312))
        self.assertEqual(nodes['tyre']['position'],[1.25,.75,1.75])
        self.assertEqual(nodes['guard']['position'],[1.25,1.875,2.125])
        self.export('keel_wheel','guard=1')
        raised, after = unpack(self.path)
        self.assertEqual(nodes['guard'],after['guard'])
        self.assertEqual(after['lip']['position'], [0,.25,0])
        np.testing.assert_array_equal(meshes['tyre'], raised['tyre'])
        self.assertEqual(raised['guard'][:,2].min() - meshes['guard'][:,2].min(),250)
        new_wheel,new_guard = trial.verify(self.path)['parts']
        self.assertEqual(wheel,new_wheel)
        self.assertEqual({k:v for k,v in guard.items() if k!='boxes'},
                         {k:v for k,v in new_guard.items() if k!='boxes'})
        self.assertEqual(len(guard['boxes']),len(new_guard['boxes']))
        for a,b in zip(guard['boxes'],new_guard['boxes']):
            self.assertAlmostEqual(a['center'][1]+.25,b['center'][1])

    def test_raw_mesh_freshness_failure_and_metadata_only_edit(self):
        src = self.path.with_suffix('.py')
        dep = src.with_name('my_helper.py')
        dep.write_text('profile=0')
        src.write_text("""from studio import at, mesh, part, socket, fitting
from my_helper import profile
CASE = 'bench'
DESIGN = {'kind': 0, 'shift': 0}
def build(variant):
    with at((.125,.125,.125)), part('square'):
        mesh([(0,0,0),(.1,0,0),(0,0,.1)], [(0,1,2)], 'coat')
        socket('mount',(DESIGN['shift']*.25,0,0))
        fitting('block', profile=profile+DESIGN['kind'], mount='mount')
""")
        self.export(src)
        first = trial.verify(self.path)
        stamp = self.path.stat().st_mtime_ns, self.meta.stat().st_mtime_ns
        self.export(src,'kind=0')
        self.assertEqual((self.path.stat().st_mtime_ns, self.meta.stat().st_mtime_ns),stamp)
        self.export(src,'kind=9')
        second = trial.verify(self.path)
        self.assertNotEqual(first['parts'],second['parts'])
        self.assertEqual(self.path.stat().st_mtime_ns,stamp[0])
        self.assertIn('mount', self.export(src,'shift=1',success=False))
        self.assertEqual(second,trial.verify(self.path))
        dep.write_text('profile=9')
        with self.assertRaisesRegex(ValueError,'source digest'):
            trial.verify(self.path)
        self.path.write_bytes(b'partial')
        with self.assertRaisesRegex(ValueError,'model digest'):
            trial.verify(self.path)

    def test_plain_bobbin_has_no_metadata(self):
        self.export('bobbin','--variant','2')
        self.assertFalse(self.meta.exists())
        self.assertIn('cargo', unpack(self.path)[1])
