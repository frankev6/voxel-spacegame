"""Route estimates stop at the first issue. Actual crossings require PlayMode."""
import math
import unittest

import routes
import works_site
from test_works_site import crossing


class RoutesTests(unittest.TestCase):
    def test_same_xz_chooses_right_floor_during_damage(self):
        for low in (0,1):
            result = routes.report(crossing(low=low))
            self.assertTrue(result['ok'],result['summary'])
            self.assertIn(f'low={low}',result['command'])
            cases = {(r['name'],r['state']):r for r in result['cases']}
            self.assertEqual(cases['upper','intact']['status'],routes.CLEAR)
            self.assertEqual(cases['under','cut']['status'],routes.CLEAR)
            self.assertEqual(cases['alternate','cut']['status'],routes.CLEAR)
            self.assertEqual(cases['pack','stock']['status'],'unverified')
            broken = cases['upper','cut']['first']
            self.assertEqual(broken['reason'],'missing support')
            self.assertEqual(broken['required'],2.25)
            self.assertEqual(broken['available'],0)
            obstruction = cases['under','intact']['first']
            if low:
                self.assertEqual(obstruction['cell'],[0,7,-1])
                self.assertEqual(obstruction['available'],1.75)
                self.assertLess(obstruction['available'],obstruction['required'])
                self.assertEqual(obstruction['worldCell'],
                    [math.floor(c/.25) for c in obstruction['world']])
            else:
                self.assertIsNone(obstruction)

    def test_different_block_is_not_an_expected_refusal(self):
        layout = crossing(low=1)
        layout['boxes'].append(works_site.stamp('sliver',(-9,5,0),(1,1,1),2))
        result = routes.report(layout)
        self.assertFalse(result['ok'])
        self.assertIn('[-9, 5, 0]',result['summary'])

    def test_tight_turn_hits_rock_between_clear_headings(self):
        def check(points):
            _,issue = routes.sweep(dict(actor='keel',points=points),
                routes.columns({'stone':{(4,2,4):1}}),[0,0,0])
            return issue
        a,b,c = [0,0,-5],[0,0,0],[5,0,0]
        self.assertIsNone(check([a,b]))
        self.assertIsNone(check([b,c]))
        issue = check([a,b,c])
        self.assertEqual(issue['segment'],2)
        self.assertEqual(issue['bank'],'stone')
        self.assertEqual(issue['cell'],[4,2,4])

    def test_cell_crossings_and_rotated_corner_displacement_are_bounded(self):
        points = [[-.07,0,-1.03],[-.07,0,.26],[1,.1,.26]]
        radius = 3.2
        steps = list(routes.samples(points,radius))
        self.assertTrue(any(abs(p[2]) < 1e-7 for _,p,*_ in steps))
        for (_,a,u,_),(_,b,v,_) in zip(steps,steps[1:]):
            angle = math.remainder(u-v,math.tau)
            self.assertLessEqual(math.dist(a,b)+radius*abs(angle),routes.GAP+1e-7)

    def test_missing_and_invalid_paths_never_clear(self):
        with self.assertRaisesRegex(ValueError,'three|under'):
            routes.report(dict(routes=[]))
        with self.assertRaisesRegex(ValueError,'horizontal'):
            routes.sweep(dict(actor='diver',points=[[1,0,1],[1,1,1]]),{},[0,0,0])

    def test_native_driver_cannot_certify_a_different_route(self):
        layout = crossing()
        layout['routes'][1]['points'][1][0] += .25
        with self.assertRaisesRegex(ValueError,'upper / native'):
            routes.report(layout)

    def test_pack_range_warns_without_certifying_flight(self):
        layout = crossing()
        layout['pack']['points'][1] = [0,45,-13]
        result = routes.report(layout)
        self.assertIn('one tank',result['summary'])
        pack = result['cases'][-1]
        self.assertEqual(pack['status'],'unverified')
        self.assertEqual(pack['goal'],[0,45,-13])
        layout['pack']['frame'] = 'site'
        with self.assertRaisesRegex(ValueError,'world'):
            routes.report(layout)
