"""The stock tower holds the tilted cabin on two separate lines."""
from pathlib import Path
import sys
import unittest
from unittest.mock import patch

import numpy as np

import model, shapes
from poses import sequence


class CounterweightTests(unittest.TestCase):
    def test_lines_follow_the_hook_and_fixed_anchors(self):
        with patch.object(sys, 'path', [str(Path(__file__).resolve().parents[1]/'studies'), *sys.path]):
            import counterweight as study
        self.addCleanup(setattr, shapes, 'emit', shapes.emit)
        self.addCleanup(model.reset)
        model.reset()
        study.build(1)
        poses = sequence(vars(study), 'lift')
        self.assertEqual(len(poses), 6)
        self.assertEqual(len(study.SPANS), 2)

        def point(name):
            return np.append(model.nodes[name][1], 1.)

        for pose in poses:
            moving = pose['matrices']
            lower = moving['hook'] @ point('hook')
            for cable, (a, b) in study.SPANS.items():
                self.assertNotIn(cable, pose['hidden'])
                np.testing.assert_allclose(moving[cable] @ point(a), lower)
                np.testing.assert_allclose(moving[cable] @ point(b), point(b))
            np.testing.assert_allclose(moving['lift'], np.eye(4), atol=1e-10)
            np.testing.assert_allclose(lower[:2], point('hook')[:2])
        np.testing.assert_allclose(poses[3]['matrices']['hook'] @ point('hook'),
                                   point('hook') - [0,0,study.DESIGN['drop'],0])
