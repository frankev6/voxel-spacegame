"""Deterministic checks for ecology isolated from the crossing's protected corridors."""
import unittest

import model
from shelf import fans, stream
from test_works_site import crossing
from works_site import resolve, stamp, supported


class ShelfTests(unittest.TestCase):
    def test_seed_repeat_independence_and_no_growth(self):
        default = crossing(seed=17)
        self.assertEqual(default,crossing(seed=17))
        self.assertNotEqual(default['boxes'],crossing(seed=18)['boxes'])
        empty = crossing(seed=17,plants=0)
        self.assertFalse(any(d['node'].startswith('stem_') for d in empty['details']))
        self.assertEqual(default['routes'],empty['routes'])
        self.assertEqual(default['boxes'],empty['boxes'])
        extra = crossing(seed=17,plants=36)
        self.assertEqual(extra['details'][:len(default['details'])],default['details'])
        # Move the independent second patch ahead of the first, keeping cuts last.
        boxes = default['boxes']
        moved = [b for b in boxes if b['key']=='spire']+[b for b in boxes if b['key']!='spire']
        self.assertNotEqual(boxes,moved)
        self.assertEqual(resolve(moved),resolve(boxes))
        self.assertEqual(resolve(extra['boxes']),resolve(moved))
        self.assertNotEqual(stream(17,'shelf'),stream(17,'roots'))

    def test_corridors_and_roots(self):
        for seed in (17,18):
            site = crossing(seed=seed)
            cells = resolve(site['boxes'])
            stone = cells['stone']
            # Vehicle strips including turn margins, plus both walking passages.
            for x,y,z in stone:
                if x>=-8 or (-5<=z<5 and x>=-11) or (-4<=z<4 and y<6):
                    self.fail(f'Seed {seed} / protected corridor occupied at {(x,y,z)}')
            self.assertTrue(any(y>=7 and abs(z)<=2 for x,y,z in stone))
            roots = [d for d in site['details'] if d['node'].startswith('stem_')]
            self.assertEqual(len(roots),site['controls']['plants'])
            for detail in roots:
                self.assertTrue(supported(detail,cells))
                x,y,z = detail['anchors'][0]['cell']
                self.assertNotIn((x,y+1,z),stone)

    def test_raw_cut_drops_only_its_own_root(self):
        self.addCleanup(model.reset)
        site = crossing(plants=2)
        root = next(d for d in site['details'] if d['node']=='stem_0')
        cut = stamp('edit',root['anchors'][0]['cell'],(1,1,1),-1,'stone')
        banks = resolve([*site['boxes'],cut])
        self.assertFalse(supported(root,banks))
        model.reset()
        fans(site,banks)
        self.assertEqual(set(model.nodes),{'stem_1'})
        self.assertTrue(list(model.batches(subject_only=True)))
