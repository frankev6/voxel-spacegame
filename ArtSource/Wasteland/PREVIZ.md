# Drywake internal modeling and preview spec

**WLD-033.** Model in ordinary Python, preview locally with Metal and inspect the work as you build. Start with the [short feedback loop](#short-feedback-loop).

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

## Short feedback loop

Use [tools/pv](../../tools/pv) from the checkout root for new concepts. It runs a trusted Python file in Blender 5.2.2. On this Mac, Metal is the default for exploration **and** concept decisions. Use Cycles when you need indirect light, custom materials or unsupported geometry. Keep game acceptance in Unity. There is no Swarm step.

1. Set a camera, a scale reference, an empty stage and the distinguishing shape. Inspect it before dressing the scene. Check the second angle when parts overlap.
2. For a one-off change, run one command. For several source edits, start a bounded watch. Keep working while it renders. The worker who made the model should see the first result directly.
3. Inspect one compact sheet when there is a decision to make. Check a full-size frame for a mount, clearance, contact, wear or light. Review one final shot in context before presenting it. Don't send every save to the model or to Frank.

The examples show the arguments after the [background guard](../../docs/08-tools.md#2-running-background-jobs). Set BLENDER to the executable if needed. Use `python3 tools/pv` where the executable bit is unavailable.

```sh
tools/pv bobbin --controls
tools/pv bobbin length=.62,.76,.91 --variant 2 --views 1 2
tools/pv selvage wind=-.6,.6,1.2 reach=.8,1,1.2 --variant 1
tools/pv counterweight tilt=-.17,.23,.46 --variant 1
tools/pv counterweight --views 1 2
```

Each invocation gets a fresh folder. Keep controls before `--views`. Columns A–C pair values in order. A single value applies to all columns. Rows are camera indices in the requested order. Each column builds once. `peek.png` shows one 640 × 360 view or a grid of 320 × 180 cells. Inspect `fast-1.png` at 1280 × 720 in the same folder or the relevant column. Check `preview.log` for profiling, fallback reasons and details. A Cycles fallback uses `cycles-1.png` and contributes its actual pixels to the sheet. With `--renderer both` the sheet shows Metal when available and both full renders remain on disk.

### Feedback on save

In a persistent shell start one watch per active recipe. This example gives it two minutes. The first line after the guard's command in the log is the private output folder. Use that path as `session`.

```sh
mkdir -p Logs/wld
job=$(mktemp -d Logs/wld/watch.XXXXXX)
python3 tools/guard-drywake.py --log "$job/job.log" --timeout 310 --stall 305 -- \
  tools/pv bobbin --variant 3 --watch 120 &
```

```sh
session=$(sed -n '2p' "$job/job.log")
tools/pv "$session" --peek
touch "$session/stop"
```

Run `--peek` after a meaningful edit. It prints one local image path. In a tool call, save the file and pass that path to the local image viewer on success. The check allows up to three seconds for the current revision. A slow Cycles pass can take longer. A failed save reports the error and a later valid save recovers in the same process. The last command ends the session early. Check the guard's exit. The watcher replaces its previews on each edit, so copy a keeper before the next edit.

Only the named study is watched. Save a complete edit, preferably by atomic replacement. The watcher keeps Blender and the Metal process warm and rebuilds geometry. Avoid mutable module-level state in imports. Restart after editing imported Python, shader or data files. The freshness check compares the recipe bytes and timestamps of local imported Python helpers. It cannot detect arbitrary external data changes. Use a fresh launch for the final check. Sessions expire after the chosen duration, at most ten minutes. No background service or scene cache is installed.

### Model with local dimensions

Keep likely changes in a top-level `DESIGN` dictionary of numbers. Read it inside `build` or functions it calls. The CLI applies temporary overrides after loading the script. Keep integers for counts and floats for continuous values. Validate impossible combinations in the recipe. Copy the chosen defaults into the file to keep them.

```python
from studio import at, box, paint, steel
from mechanics import shell, limb

DESIGN = dict(width=.82)
VIEWS = [((1.7,-3,1.3),(0,0,.44),48)]

def build(variant=0):
    body = shell((0,0,.56), (DESIGN['width'],.42,.32), paint)
    with at(body.top):
        box((0,0,.03), (.25,.25,.06), steel, .008)
    for side in (-1,1):
        hip = body.point(side,0,0)
        limb(hip, (hip.x*1.4,0,.33), (hip.x*1.75,0,.06))
```

| Need | Reuse | Example |
|---|---|---|
| Adjustable silhouette and sockets | [shell, joint, limb and forge](r2/mechanics.py). A mount uses local half-extents. Front is −Y. Use `at` in the same parent transform. | [Bobbin](studies/bobbin.py) rides a cable, carries a reel in variant 1 and rolls on the ground in variant 2. Variant 3 omits the landscape. |
| Repeated growth and a clear route | [spine and scatter](r2/habitat.py). Seed each location separately so changing one plant leaves its neighbours intact. | [Selvage](studies/selvage.py) isolates one full-detail plant in variant 1. |
| Damaged structures | [cladding and fracture](r2/panels.py). Give the −Y face a grid and a callable damage mask. | [Counterweight](studies/counterweight.py) moves its hanging cabin with the severed arm. Variant 1 isolates the mechanism. |

Keep the geometry in these isolated views identical to the main shot. Use the whole scene for framing. Add a small helper when you need one, or work directly at the vertex level.

For regression checks run `python3 ArtSource/Wasteland/r2/test_variations.py`, Blender in background with `--factory-startup --disable-autoexec --python-exit-code 1 -P ArtSource/Wasteland/r2/check_helpers.py` and on a Metal Mac `python3 ArtSource/Wasteland/r2/check_preview.py`. Check the [measured costs and limitations](../../docs/08-tools.md#editing-the-model).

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

- Each view is an eye, target and lens in mm on a 36 mm horizontal sensor. Choose one to three indices starting at 1. The runner calls `build` once and exports one evaluated mesh for all requested cameras. A separate command starts clean. The short loop can also pair up to three designs in one invocation. Keep expensive terrain generation separate from local fittings when it matters.
- Use the enamel keys or six hex digits. Prefix a custom glow with `+`. Optional `SUN` points toward the light. `SKY` holds horizon, zenith and sunlight hex values. `FOG` sets the approximate haze distance in metres. See [Crimp’s forged claw](studies/crimp.py), [the shared siphon](studies/choir.py) and [launch site](studies/umbilical.py).
- `fast` uses the [C++ / Metal path](r2/metal/draft.mm) adapted from [C++ Motion Guide](https://github.com/cth9191/cpp-motion-guide) under [MIT](r2/metal/LICENSE). It needs a Mac with Metal and clang++. The host builds on demand in `Logs/wld/metal`. The shader loads at runtime. One shadow map, surface wear, outlines, haze and glow colours approximate the scene. Use `cycles` for bounce light, glow spill, physical finishes and custom effects. It tries Metal on Mac and OptiX elsewhere, then CPU. `both` shares the build. Windows has no native preview path in this pilot.
- Add ordinary Blender objects in `build` when useful. Added objects, unsupported cameras and a missing accelerator report a fallback to Cycles. Set `CYCLES_ONLY = "custom world shader"` for other direct changes such as a node graph the exporter cannot detect. Use a specific reason. The runner owns the camera pose. Keep specialist scenes in their existing Blender scripts if that is easier.
- Each run prints actual renderers, cumulative elapsed time and paths into a new `Logs/wld/r2` folder. The guard records those lines. Check the detailed `preview.log` for compilation, assembly, export and device details. Do not subtract two outputs from a shared run to compare cold launches. See [pilot results](../../docs/08-tools.md#editing-the-model).

Keep this small. No separate editor, service, Unity importer or saved scene format. The numbers here describe local Mac work.

## Check whether it helps the author

For the pilot, try the same fresh shape and one revision with both workflows. Start from equivalent files, model, reasoning effort, framing and quality. Count time and tokens for any new helper. Separate the one-time setup cost from each edit.

| Record once per route | Include |
|---|---|
| Time | Brief to first useful image, then revision request to inspected result. Include reading, coding, debugging, rendering and retries. |
| Tokens and difficulty | Record reported input tokens, the cached portion and output tokens. Mark missing counts unknown. Note extra files read, failed attempts, manual fixes and rebuilds. |
| Quality | Check proportions, joints, material separation and the intended light. Count any necessary fallback and rework. |

Keep a shortcut for the jobs where it saves overall time or tokens without making edits harder or degrading the decision. If a tiny shape change requires C++ work, simplify the Python side first. A short note in the existing task log is enough.
