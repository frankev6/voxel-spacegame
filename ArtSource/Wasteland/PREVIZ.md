# Drywake internal modeling and preview spec

**WLD-031 design · WLD-032 working pilot.** Keep the art in ordinary Python files. Blender builds the model once. Use the optional Mac preview for shapes and Cycles for the lighting decision.

## What the author needs to see

Keep this advice in the [drawing module](render.py) and [local guide](README.md). The [runner](r2/run.py) repeats it in `--help`.

> **If the shape you need is missing, make the tool for it.** Write a local Python function, combine primitives or emit vertices and faces directly. Use Blender directly when that helps. Keep the design you intended. Share a helper when it saves work on another model.

Copy the closest working shot. Read just the helpers you need. Keep dimensions, colours, pose and seed together. Trying a new silhouette should take one file edit, with no C++ rebuild or part registration.

### Mix levels freely

In an existing Blender shot that has loaded [studio.py](r2/studio.py), this adds a triangular indicator to a stock hub. Change one argument to revise the mark. Both pieces inherit the same transform.

```python
from studio import accent, at, mesh, wheel

def marked_wheel(tip=0.026):
    with at((0, 0, 0.75)):
        wheel(detail=False)
        mesh([(0.313, -0.015, -0.012), (0.313, 0.015, -0.012),
              (0.313, 0, tip)], [(0, 1, 2)], accent)
```

- For a finished part, call the existing recipe. See [wheel and trim](r2/geometry.py) and [the custom rim](r2/garage_fleet.py).
- For a new shape, use [at, box, beam, rod and mesh](render.py). Keep `mesh(verts, faces, color, bevel=0)` available in the same scope, with local metres, Z up and zero-based polygon indices. Keep arbitrary surfaces alongside [voxel terrain](r2/strata.py). A wing membrane need not be a solid grid.
- For unusual modifiers, materials or lights, use `bpy` in the shot. The fast path may be approximate. If it drops a requested feature, say which one and use Blender for that view. Never silently omit geometry.

## Run a shot

Run from the checkout root with Blender 5.2.2. Set `BLENDER` to the executable if needed. The default is one 768 × 450 PNG. Keep jobs in the background. The example uses a fresh log for the guard.

```sh
mkdir -p Logs/wld
run=$(mktemp -d Logs/wld/shot.XXXXXX)
python3 tools/guard-drywake.py --log "$run/job.log" --timeout 210 --stall 185 -- \
  python3 ArtSource/Wasteland/r2/run.py --recipe crimp --views 1 2 --renderer both &
```

Change only the arguments after `run.py` to try these studies.

| Arguments | What to check |
|---|---|
| `--recipe crimp` | Bare mount and asymmetric jaws. Add `--variant 1` to load the reel or `--variant 2` to see the roof saddle on the Keel. |
| `--recipe choir --views 1 2 3` | A drivable salt road, a view under a crown and the route from above. Add `--variant 1` for high water. |
| `--recipe umbilical --views 1 3 --renderer both` | Compare the launch site and baggage hall in Metal and Cycles. The glow on the floor is easiest to judge in Cycles. |

Use `--recipe path/to/my.py` for any trusted local script. There is no registry. The smallest complete file looks like this.

```python
from studio import at, box, mesh, paint, beacon

VIEWS = [((1.1, -2, 1.1), (0, 0, .3), 46)]

def build(variant=0):
    with at((0, 0, .3)):
        box((0, 0, 0), (.6, .5, .6), paint, .02)
        tip = .09 + .06 * variant
        mesh([(-.1, -.26, 0), (.1, -.26, 0), (0, -.26, tip)], [(0, 1, 2)], beacon)
```

- Each view is an eye, target and lens in mm on a 36 mm horizontal sensor. Choose one to three indices starting at 1. The runner calls `build` once and exports one evaluated mesh for all requested cameras. Different variants start clean. Keep expensive terrain generation separate from local fittings when it matters.
- Use the enamel keys or six hex digits. Prefix a custom glow with `+`. Optional `SUN` points toward the light. `SKY` holds horizon, zenith and sunlight hex values. `FOG` sets the approximate haze distance in metres. See [Crimp’s forged claw](studies/crimp.py), [the shared siphon](studies/choir.py) and [launch site](studies/umbilical.py).
- `fast` uses the [C++ / Metal path](r2/metal/draft.mm) adapted from [C++ Motion Guide](https://github.com/cth9191/cpp-motion-guide) under [MIT](r2/metal/LICENSE). It needs a Mac with Metal and clang++. The host builds on demand in `Logs/wld/metal`. The shader loads at runtime. One shadow map, surface wear, outlines, haze and glow colours approximate the scene. Use `cycles` for bounce light, glow spill, physical finishes and custom effects. It tries Metal on Mac and OptiX elsewhere, then CPU. `both` shares the build. Windows has no native preview path in this pilot.
- Add ordinary Blender objects in `build` when useful. Added objects, unsupported cameras and a missing accelerator report a fallback to Cycles. Set `CYCLES_ONLY = "custom world shader"` for other direct changes such as a node graph the exporter cannot detect. Use a specific reason. The runner owns the camera pose. Keep specialist scenes in their existing Blender scripts if that is easier.
- Each run prints actual renderers, cumulative elapsed time and paths into a new `Logs/wld/r2` folder. The guard records those lines. Check the detailed `preview.log` for compilation, assembly, export and device details. Do not subtract two outputs from a shared run to compare cold launches. See [pilot results](../../docs/08-tools.md#editing-the-model).

Keep this small. No separate editor, service, Unity importer or saved preview format. The existing Blender GPU route on the 3060 remains available for compatible packed scenes. The numbers here describe local Mac work.

## Check whether it helps the author

For the pilot, try the same fresh shape and one revision with both workflows. Start from equivalent files, model, reasoning effort, framing and quality. Count time and tokens for any new helper. Separate the one-time setup cost from each edit.

| Record once per route | Include |
|---|---|
| Time | Brief to first useful image, then revision request to inspected result. Include reading, coding, debugging, rendering and retries. |
| Tokens and difficulty | Record reported input tokens, the cached portion and output tokens. Mark missing counts unknown. Note extra files read, failed attempts, manual fixes and rebuilds. |
| Quality | Check proportions, joints, material separation and the intended light. Count any necessary fallback and rework. |

Keep a shortcut for the jobs where it saves overall time or tokens without making edits harder or degrading the decision. If a tiny shape change requires C++ work, simplify the Python side first. A short note in the existing task log is enough.
