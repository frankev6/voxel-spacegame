"""Run inside Blender on the unmodified factory scene. See docs/08-tools.md."""
import argparse
import json
import statistics
import sys
import time


def main():
    import bpy

    parser = argparse.ArgumentParser()
    parser.add_argument("backend", choices=("METAL", "OPTIX"))
    parser.add_argument("--quick", action="store_true", help="Two small frames without denoising")
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
    if "--factory-startup" not in sys.argv or not bpy.app.background or bpy.data.filepath:
        raise RuntimeError("Run with --background --factory-startup and no input .blend")
    scene = bpy.context.scene
    prefs = bpy.context.preferences.addons["cycles"].preferences
    prefs.compute_device_type = args.backend
    prefs.refresh_devices()
    chosen = [d for d in prefs.devices if d.type == args.backend]
    if len(chosen) != 1:
        raise RuntimeError(f"Expected one {args.backend} device, found {len(chosen)}")
    for device in prefs.devices:
        device.use = device.type == args.backend
    scene.render.engine = "CYCLES"
    scene.cycles.device = "GPU"
    scene.cycles.use_denoising = not args.quick
    scene.cycles.samples = 32 if args.quick else 24
    scene.cycles.use_adaptive_sampling = False
    if not args.quick:
        scene.cycles.max_bounces = 3
    scene.render.resolution_x, scene.render.resolution_y = (640, 360) if args.quick else (2048, 1200)
    scene.render.resolution_percentage = 100
    times = []
    for index in range(2 if args.quick else 4):
        start = time.monotonic()
        if "FINISHED" not in bpy.ops.render.render(write_still=False):
            raise RuntimeError("Render did not finish")
        times.append(round(time.monotonic() - start, 3))
        print(f"Frame {index} took {times[-1]} seconds", flush=True)
    print("DRYWAKE_PROBE " + json.dumps(dict(
        blender=bpy.app.version_string, device=chosen[0].name, backend=args.backend,
        width=scene.render.resolution_x, height=scene.render.resolution_y,
        samples=scene.cycles.samples, bounces=scene.cycles.max_bounces, denoise=scene.cycles.use_denoising,
        seconds=times, warm_median=statistics.median(times[1:]))), flush=True)


if __name__ == "__main__":
    main()
