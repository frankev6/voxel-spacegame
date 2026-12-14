"""Render an existing Cycles scene with a fixed preview budget. Run inside Blender.

blender -b --factory-startup --disable-autoexec --python-exit-code 1 \
    -P tools/drywake-blender-preview.py -- --scene shot.blend --backend METAL \
    --out Logs/shot01 --mode draft --frames 1,12,24
"""
import argparse
import hashlib
import json
import math
from pathlib import Path
import struct
import sys
import time


# Bounding box and sample ceilings. Keep the authored framing and lower limits.
BUDGETS = {"draft": (960, 540, 4), "review": (1920, 1080, 8), "motion": (1280, 720, 4)}


def frame_plan(mode, selection, saved, fps):
    if mode != "motion":
        frames = [int(value) for value in selection.split(",")] if selection else [saved]
        if len(frames) > 3 or len(set(frames)) != len(frames):
            raise ValueError("Choose one to three distinct still frames")
        return frames, None
    parts = selection.split(":")
    if len(parts) not in (2, 3):
        raise ValueError("Motion requires --frames START:END[:STEP], with an inclusive end")
    first, last = map(int, parts[:2])
    step = int(parts[2]) if len(parts) == 3 else math.ceil(fps / 15)
    if step < 1 or fps / step > 30 or first > last:
        raise ValueError("Use a forward range and a positive step for at most 30 fps")
    frames = range(first, last + 1, step)
    if len(frames) < 2 or len(frames) * step > fps * 10:
        raise ValueError("Select two frames through ten seconds per motion job")
    return frames, fps / step


def dimensions(mode, x, y, percentage, width):
    max_x, max_y, _ = BUDGETS[mode]
    scale = min(1, percentage / 100, min(width or max_x, max_x) / x, max_y / y)
    size = round(x * scale), round(y * scale)
    if min(size) < 4:
        raise ValueError("Preview is too small for Blender")
    return size


def select_gpu(bpy, backend):
    prefs = bpy.context.preferences.addons["cycles"].preferences
    prefs.compute_device_type = backend
    prefs.refresh_devices()
    devices = [d for d in prefs.devices if d.type == backend]
    if len(devices) != 1:
        raise RuntimeError(f"Expected one {backend} device, found {len(devices)}")
    for device in prefs.devices:
        device.use = device.type == backend
    return devices[0].name


def main():
    import bpy

    start = time.monotonic()
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--scene", type=Path, required=True)
    parser.add_argument("--out", type=Path, required=True)
    parser.add_argument("--backend", choices=("OPTIX", "METAL"), required=True)
    parser.add_argument("--version", default="5.2.2", help="Exact Blender release required")
    parser.add_argument("--mode", choices=BUDGETS, default="draft")
    parser.add_argument("--frames", default="", help="Up to three stills or motion START:END[:STEP]")
    parser.add_argument("--width", type=int, help="Optional lower width ceiling")
    parser.add_argument("--samples", type=int, help="Optional lower sample ceiling")
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
    if not bpy.app.background or not {"--disable-autoexec", "--factory-startup"}.issubset(sys.argv):
        parser.error("Use --background --factory-startup --disable-autoexec")
    if args.version != ".".join(map(str, bpy.app.version)):
        parser.error(f"Expected Blender {args.version}, found {bpy.app.version_string}")
    if not args.scene.is_file() or args.scene.suffix.lower() != ".blend":
        parser.error("Supply an existing .blend file")
    if args.out.exists():
        parser.error("Use a fresh --out directory")
    if (args.width is not None and args.width < 4) or (args.samples is not None and args.samples < 1):
        parser.error("Minimum width is four pixels and minimum samples is one")

    source = args.scene.resolve()
    if "FINISHED" not in bpy.ops.wm.open_mainfile(filepath=str(source), load_ui=False, use_scripts=False):
        raise RuntimeError("Could not load scene")
    if bpy.data.version[:2] != bpy.app.version[:2] or bpy.data.version > bpy.app.version_file:
        raise RuntimeError(f"Incompatible .blend file version {bpy.data.version}")
    if any(n.bl_idname == "CompositorNodeOutputFile" for tree in bpy.data.node_groups for n in tree.nodes):
        raise RuntimeError("Use a preview scene without File Output nodes to protect other renders")
    if any(not Path(p).exists() for p in bpy.utils.blend_paths(absolute=True, packed=False)):
        raise RuntimeError("Missing scene dependencies. Stage or pack them before rendering")
    scene = bpy.context.scene
    r = scene.render
    if r.engine != "CYCLES" or not scene.camera or r.use_multiview:
        raise RuntimeError("Expected a single-view Cycles scene with a camera")
    fps = r.fps / r.fps_base
    frames, play_fps = frame_plan(args.mode, args.frames, scene.frame_current, fps)
    if min(frames) < scene.frame_start or max(frames) > scene.frame_end:
        parser.error(f"Use frames in the authored range {scene.frame_start} through {scene.frame_end}")
    device = select_gpu(bpy, args.backend)
    scene.cycles.device = "GPU"
    cap = BUDGETS[args.mode][2]
    scene.cycles.samples = min(scene.cycles.samples, args.samples or cap, cap)
    r.resolution_x, r.resolution_y = dimensions(
        args.mode, r.resolution_x, r.resolution_y, r.resolution_percentage, args.width)
    r.resolution_percentage = 100
    r.image_settings.file_format = "PNG"
    r.image_settings.color_depth = "8"
    r.image_settings.compression = 10
    r.use_persistent_data = len(frames) > 1
    r.use_border = False
    r.use_stamp = False
    out = args.out.absolute()
    out.mkdir(parents=True, exist_ok=False)
    manifest = dict(scene=source.name, camera=scene.camera.name, blender=bpy.app.version_string,
                    backend=args.backend, device=device, mode=args.mode, samples=scene.cycles.samples,
                    width=r.resolution_x, height=r.resolution_y, compositor=r.use_compositing,
                    denoise=scene.cycles.use_denoising, source_fps=fps, playback_fps=play_fps,
                    frames=[])
    print(f"Preview on {device} via {args.backend}, {len(frames)} frames", flush=True)
    for sequence, frame in enumerate(frames, 1):
        # The encoder consumes contiguous files. Keep original ticks in the manifest.
        scene.frame_set(frame)
        number = sequence if play_fps else frame
        image = out / f"frame{number:04d}.png"
        if image.exists():
            raise FileExistsError(image)
        if scene.cycles.device != "GPU" or scene.cycles.samples > manifest["samples"]:
            raise RuntimeError("Animated settings changed the GPU or sample budget")
        r.filepath = str(image)
        started = time.monotonic()
        if "FINISHED" not in bpy.ops.render.render(write_still=True):
            raise RuntimeError(f"Frame {frame} failed")
        data = image.read_bytes()
        if struct.unpack(">II", data[16:24]) != (manifest["width"], manifest["height"]):
            raise RuntimeError(f"Frame {frame} does not match preview dimensions")
        manifest["frames"].append(dict(frame=frame, file=image.name, sha256=hashlib.sha256(data).hexdigest(),
                                       seconds=round(time.monotonic() - started, 3)))
    manifest["elapsed_seconds"] = round(time.monotonic() - start, 3)
    # The manifest is the completion marker. An interrupted job leaves only a partial staging folder.
    staging = out / "manifest.tmp"
    staging.write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
    staging.rename(out / "manifest.json")
    print(f"DRYWAKE_PREVIEW {len(frames)} frames in {manifest['elapsed_seconds']} s", flush=True)


if __name__ == "__main__":
    main()
