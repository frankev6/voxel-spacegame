"""Check the shared crossing before Unity commits its own connectivity result."""
import json
import os
from pathlib import Path
import runpy
import subprocess
import sys
import tempfile
import unittest

import model
import trial
from works_site import CELL, resolve, stamp, support, supported, state, surfaces
from test_trial import unpack

CROSSING = trial.ROOT/'ArtSource/Wasteland/studies/crossing.py'


def crossing(**settings):
    recipe = runpy.run_path(str(CROSSING))
    recipe['DESIGN'].update(settings)
    return recipe['layout']()


class SiteTests(unittest.TestCase):
    def test_ordered_cross_brick_cut_and_visible_boundary_at_both_spacings(self):
        self.addCleanup(model.reset)
        for name, spacing in CELL.items():
            model.reset()
            # Break the two cells on opposite sides of a signed brick seam.
            fill = stamp('fill',(-18,0,0),(4,1,1),3,name)
            cut = stamp('cut',(-17,0,0),(2,1,1),-1,name)
            banks = resolve([fill,cut])
            self.assertEqual(banks[name], {(-18,0,0):3,(-15,0,0):3})
            self.assertEqual(len(resolve([cut,fill])[name]),4)
            self.assertEqual(resolve([fill,cut,cut]),banks)
            surfaces(banks)
            _,_,vertices = next(model.batches())
            self.assertEqual(len(vertices),24) # Two cubes, including the exposed faces.
            self.assertEqual(vertices[...,0].min(),-18*spacing)
            self.assertEqual(vertices[...,0].max(),-14*spacing)
            self.assertFalse(list(model.batches(subject_only=True)))
        with self.assertRaisesRegex(ValueError,'integer'):
            stamp('bad',(0.,0,0),(1,1,1),3)

    def test_load_path_and_detail_owners(self):
        site = crossing()
        def active(*cuts):
            banks = state(site,cuts)
            return {d['node'] for d in site['details'] if supported(d,banks)}
        self.assertIn('copper',active())
        self.assertNotIn('copper',active('pipe'))
        for key in ('left','right'):
            one = state(site,(key,))
            self.assertTrue({'plating','cable','detour'} <= active('pipe',key))
            self.assertFalse(supported(support('both',site['left'],site['right']),one))
            self.assertEqual(one,state(site,(key,key)))
        self.assertFalse({'plating','cable','copper'} & active('left','right'))
        self.assertIn('detour',active('pipe','left','right'))
        self.assertEqual(state(site),state(crossing()))

    def test_lintel_and_pipe_override(self):
        a,b = crossing(),crossing(low=1,pipe=-2)
        first,second = (state(site)['works'] for site in (a,b))
        self.assertNotIn((0,7,0),first)
        self.assertIn((0,7,0),second)
        self.assertEqual(second[tuple(b['pipe'])],14)
        self.assertNotIn(tuple(a['pipe']),second)
        for p in (a['deck'],a['alternate']):
            self.assertEqual(first[tuple(p)],second[tuple(p)])

    def test_only_supported_details_export(self):
        root = trial.ROOT/'Logs'
        root.mkdir(exist_ok=True)
        with tempfile.TemporaryDirectory(dir=root) as d:
            path = Path(d)/'study.dwmodel'
            subprocess.run([sys.executable,str(trial.ROOT/'tools/pv'),'crossing','pipe=1',
                            '--unity',str(path)],check=True,timeout=15,
                           env=dict(os.environ,DRYWAKE_TRIAL_SITE='1'))
            site = json.loads(path.with_suffix('.site.json').read_text())
            self.assertEqual(site['modelSha256'],trial._digest(path.read_bytes()))
            self.assertEqual(site['sourceSha256'],trial.source_digest(site['inputs']))
            self.assertEqual(site['boxes'],crossing(pipe=1)['boxes'])
            meshes,nodes = unpack(path)
            self.assertEqual(set(nodes),{item['node'] for item in site['details']})
            self.assertEqual(set(meshes),set(nodes))
