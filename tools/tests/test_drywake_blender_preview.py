"""Check preview budgets, timing and GPU selection without starting Blender."""
from pathlib import Path
import runpy
from types import SimpleNamespace
import unittest
from unittest.mock import Mock


WORKER = runpy.run_path(str(Path(__file__).resolve().parents[1] / "drywake-blender-preview.py"))
frame_plan = WORKER["frame_plan"]
dimensions = WORKER["dimensions"]


class PreviewBudgetTests(unittest.TestCase):
    def test_preview_budgets_and_authoring_limits(self):
        for mode, width, height, samples in (
                ("draft", 960, 540, 4), ("motion", 1280, 720, 4), ("review", 1920, 1080, 8)):
            with self.subTest(mode=mode):
                self.assertEqual(WORKER["BUDGETS"][mode][2], samples)
                self.assertEqual(dimensions(mode, 3840, 2160, 100, 4096), (width, height))
                self.assertEqual(dimensions(mode, 640, 480, 100, None), (640, 480))
                self.assertEqual(dimensions(mode, 640, 480, 50, None), (320, 240))
                self.assertEqual(dimensions(mode, 2048, 1200, 100, 256), (256, 150))
                self.assertEqual(dimensions(mode, 2000, 4000, 100, None), (height // 2, height))
                with self.assertRaises(ValueError):
                    dimensions(mode, 2048, 1200, 100, 4)

    def test_still_frame_selection(self):
        self.assertEqual(frame_plan("draft", "", 15, 24), ([15], None))
        self.assertEqual(frame_plan("review", "3,1,8", 15, 24), ([3, 1, 8], None))
        for selection in ("1,1", "1,2,3,4", "2:30", "1.5"):
            with self.subTest(selection=selection), self.assertRaises(ValueError):
                frame_plan("draft", selection, 15, 24)

    def test_skipping_frames_preserves_time(self):
        for fps, selection, stride in ((24, "1:48", 2), (60, "1:120", 4),
                                       (25, "1:50", 2), (30000 / 1001, "1:60", 2),
                                       (60, "1:600:2", 2), (24, "1:48:1", 1)):
            with self.subTest(fps=fps, selection=selection):
                frames, playback = frame_plan("motion", selection, 1, fps)
                self.assertEqual(frames, range(1, int(selection.split(":")[1]) + 1, stride))
                self.assertAlmostEqual((frames[-1] - frames[0]) / fps, (len(frames) - 1) / playback)
                self.assertLessEqual(playback, 30)

    def test_invalid_or_excessive_motion(self):
        for selection in ("", "2:1", "1:1", "1:30:0", "1:601:2", "1:60:1"):
            with self.subTest(selection=selection), self.assertRaises(ValueError):
                frame_plan("motion", selection, 1, 60)

    def test_only_the_requested_gpu_is_enabled(self):
        prefs = Mock()
        bpy = Mock()
        bpy.context.preferences.addons = {"cycles": SimpleNamespace(preferences=prefs)}
        prefs.devices = [SimpleNamespace(type=t, name=t, use=True) for t in ("CPU", "CUDA", "OPTIX")]
        choose = WORKER["select_gpu"]
        self.assertEqual(choose(bpy, "OPTIX"), "OPTIX")
        self.assertEqual([d.use for d in prefs.devices], [False, False, True])
        with self.assertRaises(RuntimeError):
            choose(bpy, "METAL")
        prefs.devices.append(SimpleNamespace(type="OPTIX", name="second GPU", use=True))
        with self.assertRaises(RuntimeError):
            choose(bpy, "OPTIX")
