"""Run with python3 ArtSource/Wasteland/r2/test_variations.py."""
import unittest

from variations import apply, pairs


class VariationTests(unittest.TestCase):
    def test_defaults_form_one_shot(self):
        self.assertEqual(pairs([]), [{}])

    def test_pair_columns_and_share_constants(self):
        shots = pairs(['length=.62,.76,.91', 'reach=.55', 'span=.4,.5,.6'])
        self.assertEqual(shots, [
            dict(length=.62, reach=.55, span=.4),
            dict(length=.76, reach=.55, span=.5),
            dict(length=.91, reach=.55, span=.6)])
        shots[0]['reach'] = .75
        self.assertEqual(shots[1]['reach'], .55)

    def test_override_preserves_types_and_unset_controls(self):
        design = dict(rows=1, angle=.5, span=.6)
        apply(design, pairs(['rows=3.0', 'angle=-1'])[0])
        self.assertEqual(design, dict(rows=3, angle=-1., span=.6))
        self.assertIs(type(design['rows']), int)
        self.assertIs(type(design['angle']), float)

    def test_bad_column(self):
        for args in (['span'], ['span='], ['span=1,'], ['span=1/3'], ['1x=1'],
                     ['span=NaN'], ['span=-inf'], ['span=1e400'], ['x=1', 'x=2'],
                     ['a=1,2', 'b=3,4,5'], ['a=1,2,3,4']):
            with self.subTest(args=args), self.assertRaises(ValueError):
                pairs(args)

    def test_unknown_or_incompatible_control(self):
        for entry in ('lenght=1', 'rows=2.5', 'loaded=1', 'finish=2'):
            design = dict(length=.7, rows=3, loaded=False, finish='iron')
            with self.subTest(entry=entry), self.assertRaisesRegex(ValueError, entry.split('=')[0]):
                apply(design, pairs([entry])[0])


if __name__ == '__main__':
    unittest.main()
