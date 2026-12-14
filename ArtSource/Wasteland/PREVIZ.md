# Drywake internal modeling and preview spec

Write one Python recipe. Use [local previews](#short-feedback-loop) to choose the design and [transfer the selected parts to Unity](#send-a-subject-to-unity) from that same source. Blender is optional for older scenes and specialty lighting.

[SPEC-82](../../docs/specs/SPEC-82-authoring-tools.md) tracks the remaining tooling. For a working example, [check a wheel](#check-a-wheel) or [move a rig](#move-a-rig).

## What the author needs to see

Keep this advice in the [drawing module](r2/shapes.py) and [local guide](README.md). The [runner](r2/run.py) repeats it in `--help`.

> **If the shape you need is missing, make the tool for it.** Write a local Python function, combine primitives or emit vertices and faces directly. Keep the design you intended. Share a helper when it saves work on another model.

Open the [Forge and merchant modeling standard](../../docs/design/DESIGN-GUIDE.md#modeling-monsters-and-other-subjects) before choosing a recipe. Borrow the construction technique that solves your particular shape. Read just the helpers you need. Keep dimensions, colours, pose and seed together. Trying a new silhouette should take one file edit, with no C++ rebuild or part registration.

### Shape a living surface

- Use [`stroke`, `oval` and `lock`](studies/pilots.py) for an articulated limb, swollen joint or tapered fin. Give `stroke` a path of `(x, y, z, widthRadius, depthRadius)` knots in metres. Set `across` to orient the broad side. Vary the two radii separately. Place colour `bands` along the path in knot units. Inspect the bend from the side before adding detail.
- For a thin folded surface, follow [the Inverted](studies/inverted.py). Sample the membrane and its veins from the same function. For a layered joint, follow [the Molter](studies/molter.py). Keep a flexible core under the moving plates. Use the raw mesh path below whenever a brush forces a simpler shape.
- For a playable opening, follow [Forge](studies/forge_maw.py). Derive the visible edge from the same dimensions as the [simulation](../../Assets/Game/App/Drywake/Forge.cs). Use [the private preview commands](../../docs/08-tools.md#shared-models) to inspect both sides at rest and open. Export at rest and check the full motion in Unity.

### Mix levels freely

In a Python study using [studio.py](r2/studio.py), this adds a triangular indicator to a stock hub. Change one argument to revise the mark. Both pieces inherit the same transform.

```python
from studio import accent, at, mesh, wheel

def marked_wheel(tip=0.026):
    with at((0, 0, 0.75)):
        wheel(detail=False)
        mesh([(0.313, -0.015, -0.012), (0.313, 0.015, -0.012),
              (0.313, 0, tip)], [(0, 1, 2)], accent)
```

- For a finished part, call the existing recipe. See [wheel and trim](r2/geometry.py) and [the custom rim](r2/garage_fleet.py).
- For a new shape, use [at, box, beam, rod and mesh](r2/shapes.py). Keep `mesh(verts, faces, color, bevel=0)` available in the same scope, with local metres, Z up and zero-based polygon indices. Keep arbitrary surfaces alongside [voxel terrain](r2/strata.py). A wing membrane need not be a solid grid.
- Closed solids with consistent winding can use a flat chamfer. Use zero bevel on sheets. Give unusual topology explicit triangles and model the reverse face if it needs to read from both sides in Unity. Keep the transferable shapes in ordinary Python. Custom Blender objects only exist in the legacy route.

## Short feedback loop

Use [tools/pv](../../tools/pv) from the checkout root for new concepts. Use Python 3 with NumPy (`python3 -c "import numpy"` to check). On a Mac with clang++ and Metal, this runs a trusted Python file, builds the triangles in memory and draws the preview locally. No Blender, Swarm or Unity launch. Unity is still the check for playable art. Export alone also works without the Mac renderer.

1. Set a camera, a scale reference, an empty stage and the distinguishing shape. Inspect it before dressing the scene. Check the second angle when parts overlap.
2. For a one-off change, run one command. For several source edits, start a bounded watch. Keep working while it renders. The worker who made the model should see the first result directly.
3. Inspect one compact sheet when there is a decision to make. Check a full-size frame for a mount, clearance, contact, wear or light. Review one final shot in context before presenting it. Don't send every save to the model or to Frank.

Use the [background guard](../../docs/08-tools.md#2-running-background-jobs) for `tools/pv` and the regression commands below. Native `tools/try` runs guard Unity themselves. Run them in the background with the Mac Editor closed and freeze C# until exit. Use `python3 tools/pv` where the executable bit is unavailable.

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

Only the named study is watched. Save a complete edit, preferably by atomic replacement. The watcher keeps Python and the Metal process warm and rebuilds geometry. Avoid mutable module-level state in imports. Restart after editing imported Python, shader or data files. The freshness check compares the recipe bytes and timestamps of local imported Python helpers, even after a failed first save. The shared path also checks the palette, Metal sources when used, and a supplied trace or snapshot. It cannot detect arbitrary external data changes. Use a fresh launch for the final check. Sessions expire after the chosen duration, at most ten minutes. No background service or scene cache is installed.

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

## Send a subject to Unity

For silhouette and scale start with `tools/try bobbin --walk`. Use `tools/try --walk market` for the eight traders or pass up to eight names in desired shortcut order. The [live Unity player](../../docs/08-tools.md#live-unity-walkaround) watches saved recipes, swaps changed models and keeps the Diver and camera in place. No changes to Assets or Editor work per edit. Generic studies use metres and simple blocking. The eight merchants reuse their authored approaches. Use the [timings](../../docs/08-tools.md#live-unity-walkaround) when comparing authoring costs.

For a pivot check, start with `tools/try bobbin --scene yard`. This [disposable Unity trial](../../docs/08-tools.md#disposable-unity-trials) stages two revisions, checks their pivots and removes its temporary inputs. Add `--check` to validate the export without opening Unity. Use the steps below when saving or promoting a model.

Give the useful pieces stable names **in the recipe**. Draw the landscape or scale vehicle outside any part. One command can preview and write the selected subject. The mesh comes from the same triangles used for the preview. No image reconstruction, FBX or scene editor.

```python
from studio import at, box, paint, part, rod, socket, steel

VIEWS = [((1.6,-3,1.2),(0,0,.4),42)]
DESIGN = dict(span=.52)

def build(variant=0):
    with part("body"):
        box((0,0,.4), (1,.5,.25), paint, .015)
        socket("cargo", (0,0,.525))
        for side, name in [(-1,"left"), (1,"right")]:
            with at((side*DESIGN["span"],0,.2)), part(name):
                rod((0,-.12,0),(0,.12,0),.2,steel,24)
    box((0,0,-.05),(8,8,.1),"956b52")  # stage only
```

- `at` moves the pen. `part(name, pivot)` labels a group and sets its hinge in the current frame without moving the pen. Nest parts for parentage. A part with no direct geometry becomes an empty parent. `socket(name, center)` emits an empty transform with the current orientation. Use `with scenery():` inside a subject for preview-only props. Unnamed geometry outside every part is excluded. No named geometry means export fails.
- Keep names unique across the file, 1–100 ASCII letters, digits, underscores or hyphens. The recipe uses metres, Z up and −Y forward. The importer gives Unity X right, Y up and +Z forward. Preserve axes and winding. Scale is baked into dimensions and offsets. Tiny details use 1 mm steps. Large parts choose the smallest integer step that fits their local bounds. Check `MESH` lines in the run log and split out precise fittings at their own pivots.
- [Bobbin](studies/bobbin.py) separates spinning rims from stationary guards and exposes the cargo attachment. [Selvage](studies/selvage.py) exports a plant without its neighbours. Variant 1 centres it at the origin. [Counterweight](studies/counterweight.py) exports a station with a lift, cabin, cables and attachment points. Its 302 m lift uses 6 mm steps while its cabin keeps 1 mm.

From the root, run these under the background guard. Pick one design per output. Without views or a watch, export skips the GPU entirely.

```sh
tools/pv bobbin --variant 2 --views 1 2 --unity Logs/bobbin.dwmodel
tools/pv bobbin span=.64 --variant 2 --unity Logs/bobbin-wide.dwmodel
tools/pv selvage --variant 1 --unity Logs/plant.dwmodel
tools/pv counterweight --unity Logs/station.dwmodel
```

1. Keep experiments in `Logs/`. For a selected asset, point `--unity` at a stable `.dwmodel` path under `Assets/`. An ordinary Unity refresh runs the [importer](../../Assets/Game/Editor/Art/DrywakeModelImporter.cs). It reads data only. It never runs Python. On Windows use `py -3 tools/pv` with NumPy for export. Teammates using a committed asset just pull LFS and open Unity.
2. Drag the imported model into the scene. Check the hierarchy, scale, contact, normals, pivot motion, socket axes and response to light. The importer shares the game's mesh reader and Ochre material. Keep gameplay on a wrapping prefab. Preserve the output path, its `.meta`, node names and parent paths across revisions. Treat imported geometry as generated. Keep the chosen controls in source. Commit the source, approved asset via Git LFS and metadata together.
3. Edit the recipe and export again to the same path. On Mac add `--watch 120` for live preview and replacement on valid saves. Identical output leaves the file untouched. A broken edit leaves the last successful model in place. Check `--peek` for freshness. Restart after changing helpers. Stop a watch targeting Assets before tests, builds or other work requiring frozen inputs.
4. Plain `--unity` export supplies rigid visual parts, pigments, material classes and transforms. Unity owns rigging, animation, behaviour, collisions, voxel occupancy and breakage, block IDs, mass, attachment rules and network state. Build those on the imported visual. A prop alone is neither a functional fitting nor breakable terrain. Do a native check before accepting the result. Nothing in this command registers a new game item or changes the stock library.

### Check a wheel

Start from [Keel’s front right](studies/keel_wheel.py). The visual guard moves in 25 cm steps. Its mounting cells stay put. Lower it one step to reproduce a clash, restore it, then compare a [second tread](studies/marsh_wheel.py) on the same hub.

```sh
tools/pv keel_wheel guard=-1,0 --inspect fit --views 1 3
tools/pv keel_wheel --inspect seat
tools/pv marsh_wheel --inspect text
tools/try keel_wheel guard=0,1 --vehicle keel --check
```

- View 3 zooms to the smallest sampled gap. Red marks a suspected overlap. Select layers separately with `--inspect cells,faces,axis,sweep`. Use `text` for CPU-only estimates. The report distinguishes trim overhang from moving rubber. The extra cell at Unity `(4,6,7)` is a deliberate failure probe.
- For new geometry, keep `CASE = 'keel'` and call `fitting` after drawing each part. Give it a unique ID, existing profile and child socket at the fitting centre. Reuse the [slot transform and guard boxes](studies/keel_wheel.py). Override the tyre estimate with `rubber=(half_width, radius)` in metres for a different material. Raw `mesh()` works too. Keep fitting dimensions in **unturned** authoring cells. The turn comes from `at` once.
- `--check` validates the export. Drop it to [drive and repair the disposable rig](../../docs/08-tools.md#disposable-unity-trials) under the Editor freeze. Give `--inspect fit` a measured `--snapshot "$run/snapshot.json"` from that run. The sweep is advisory. Unity decides whether the workshop accepts a part. Trial JSON stays under `Logs/` and a visual tread never changes physical contact.

### Move a rig

Inspect [Bobbin](studies/bobbin.py) on the ground. Change `span` and check that the pins still meet. For a stretching cable, inspect [Counterweight](studies/counterweight.py) with the tower fixed.

```sh
tools/pv bobbin span=.64 --variant 2 --poses fold
tools/pv bobbin span=.64 --variant 2 --poses fold --frame 3
tools/pv counterweight --variant 1 --poses lift
tools/try bobbin --poses fold
```

Choose one design and camera. Metal uploads the triangles once and samples six poses at a locked framing. Read the 960 × 360 sheet left to right, then top to bottom. `--frame` starts at 1. Check `status.json` for pose times, camera and bytes uploaded. Use `--watch 90` while adjusting the driver. For timing, request `--movie` separately for up to six seconds at 720p and 24 fps.

The last command checks rigid poses in Unity. Counterweight’s stretching lines stay in the local preview. Plain `--unity` exports the rest pose.

For a named part `door`, add this driver to its recipe. Time runs from 0 to 1. Loops omit the duplicate endpoint. Each matrix acts in the named pivot’s local axes. [The sampler](r2/poses.py) starts from rest for every frame.

```python
MOTION = {'open': (1.2, False)}  # seconds, loop

def poses(name, t):
    from poses import hinge
    return {'door': hinge((0, 0, 1), 105*t, limits=(0, 95))}
```

Use `rotor(axis, degrees)`, `slide(axis, metres)` or a direct 4 × 4 matrix. `two_link` gives nested joint rotations and missed distance in metres. Bind a cable with `SPANS = {'line': ('hook', 'anchor')}`. The sampler hides the line when its endpoints meet and rejects a second driver on the same node.

### Replay a recorded suspension stroke

Use the run folder from `tools/try keel_wheel guard=0,1 --vehicle keel` as `run`. Select the matching design. Each trial records contact, steering, loss and replacement at 60 Hz. Replay reads the trace without launching the game.

```sh
tools/pv keel_wheel --trace "$run/turn.json"
tools/pv keel_wheel guard=1 --trace "$run/turn-1.json" --frame 60
```

The [replay](r2/trace_pose.py) checks every recorded tick and supplied half step against Unity’s rig-local transforms. A sheet selects six moments. To inspect one exact sample, use the printed 1-based index with `--frame`. The number after “owner” identifies the installed wheel. Zero means absent. The ghost chassis stays fixed. This checks the fitted tyre, front guard and child sockets. After a model or helper edit, repeat the trial to obtain a matching trace.

### Test exhaust and sound

Run `tools/try outlets lift=.25 --scene outlets` to raise the right nozzle and its socket together. The [waterline trial](../../docs/08-tools.md#test-two-outlets-at-the-waterline) binds both outlets to existing effects and sound. The fixture deliberately breaks the right jet after submersion. Repair and pack checks follow the last frame.

### Repeat the four trials

Start in a clean checkout on Mac. A study copied to `Logs/` can import its neighbours from `studies/`. If you copy a helper beside it, that local copy wins over the original in `studies/`. Restart the watch after changing a helper. Check [setup and background jobs](../../docs/08-tools.md#1-prepare-the-checkout), including LFS. The CPU commands below work without Unity, Blender or a GPU. Use a guarded background job for preview and test commands. The last command launches a guarded Editor itself. Only the lead runs it, with the Editor closed and C# frozen until exit. Keep the printed folders.

1. **Fit.** Run `tools/try keel_wheel guard=-1,0,1 --vehicle keel --check`. Only the lowered lip should intersect the tyre. For a bad mount, copy [keel_wheel.py](studies/keel_wheel.py) to `Logs/shift.py` and edit `socket('hub')` to `socket('hub',(.25,0,0))`. Use `tools/try Logs/shift.py guard=1 --vehicle keel --check`. Expect refusal at the hub. Undo just that edit and rerun. For the live drive, compare `drive-0.json` and `drive-1.json` for compression and new part IDs after repair. [Replay the turn](#replay-a-recorded-suspension-stroke) for a moving view.
2. **Pose.** Run `tools/try bobbin span=.64 --poses missing --check`. An unknown clip must fail. Select `fold` instead. Use `tools/pv bobbin span=.64 --variant 2 --poses fold` for a local six-frame sheet. Compare against the .52 m version. Variant 2 crouches 0.11 m on the ground. The arm pins stay connected as the rollers move along the floor. The native trial also checks the cargo socket relative to the body. For the cable comparison run `tools/pv bobbin span=.64 --variant 3 --poses spin`. The rims rotate while the guards and body stay fixed.
3. **Effects.** Run `tools/try outlets lift=.5 --scene outlets --check`. It must refuse a lift over .4 m. Use `lift=.25` and rerun. Inspect the native sheet, `outlets.json` and `mix.wav` for the [intentional cut, restart and pack checks](../../docs/08-tools.md#test-two-outlets-at-the-waterline).
4. **Site.** Run `tools/try crossing low=1 pipe=2 --scene works --seed 17 --check`. The first problem should be the ceiling at works cell `[0,7,-1]`. A known obstruction is a successful diagnosis. Set `low=0` to restore clearance. The cut lane still loses its support. [Use the overlay](../../docs/08-tools.md#check-both-levels-and-the-detour) to see each cross-section. For an unexpected obstruction in a disposable copy, add `put('sliver',(-9,5,0),(1,1,1),2)` just before the line starting `pipe =`. This one must stop the command. Remove it before running Unity.

Run one brief by dropping `--check`. When checking them together, join the independent commands with `--then` to pay Editor startup once. This does not install any model.

```sh
tools/try keel_wheel guard=0,1 --vehicle keel \
  --then bobbin span=.64 --poses fold \
  --then outlets lift=.25 --scene outlets \
  --then crossing low=1 pipe=2 --scene works --seed 17
```

Open each printed `sheet.png` and at least one full frame. Check `result.json` for the session and `request.json` for the controls and export times. The first folder owns the shared Editor log and test XML. One grouped session is one PlayMode test. The studies share a frozen backdrop and camera. Each request starts with fresh study models and its own simulation where needed. Compare `git status --short` with the start and verify no `Assets/KitTrial-*` remains. The first cold import on 6000.6.5f1 cleared the generated `m_RuntimeSettings.m_List` in `UniversalRenderPipelineGlobalSettings.asset`. Review any diff separately and keep unrelated settings out of the commit. During a timing comparison, note first read, first use, subsequent edits, retries, commands and inspections separately from Editor time. Never add shared durations together.

### Regression checks

Run `python3 -m unittest discover -s tools/tests -p test_kit_trial.py` under the guard for trial validation, cleanup and recording checks.

Under the guard run `python3 -m unittest discover -s ArtSource/Wasteland/r2`, `python3 ArtSource/Wasteland/r2/check_helpers.py` and on Mac `python3 ArtSource/Wasteland/r2/check_preview.py`. The last one checks linked preview and export, invalid saves, recovery and no-op re-export. For motion on Mac also run `python3 ArtSource/Wasteland/r2/check_motion.py`. To prove actual Unity reimport, produce the two Bobbin files above then run the following with the Editor closed under the [normal guard and freeze](../../docs/08-tools.md#3-compile-and-test).

```sh
env DRYWAKE_STUDY="$PWD/Logs/bobbin.dwmodel" DRYWAKE_STUDY_EDIT="$PWD/Logs/bobbin-wide.dwmodel" tools/test.sh editmode DrywakeModelImporterTests
```

Expect three passes. Without the exported files and variables the Bobbin case skips. Check the [measured costs and limitations](../../docs/08-tools.md#editing-the-model).

## Run a shot

Run the smaller comparison from the checkout root. Only historical Blender work, explicit Cycles comparisons and the non-Mac image fallback need Blender. Use 5.2.2 for archived scenes and set `BLENDER` to its executable if needed. The default is one 768 × 450 PNG. Keep jobs in the background. The example uses a fresh log for the guard.

```sh
mkdir -p Logs/wld
run=$(mktemp -d Logs/wld/shot.XXXXXX)
python3 tools/guard-drywake.py --log "$run/job.log" --timeout 210 --stall 185 -- \
  python3 ArtSource/Wasteland/r2/run.py --recipe crimp --views 1 2 &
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
- Use the enamel keys or six hex digits. Prefix a custom glow with `+`. For the lake’s wet shell and luminous tissue use `@rrggbb` and `@+rrggbb` respectively. Metal previews the pigment and emission. Unity supplies the water response and pulse. Optional `SUN` points toward the light. `SKY` holds horizon, zenith and sunlight hex values. `FOG` sets the approximate haze distance in metres. See [Crimp’s forged claw](studies/crimp.py), [the shared siphon](studies/choir.py) and [launch site](studies/umbilical.py).
- Metal studies and the Drywake DWM1 export can pair emissive colours with `~rrggbb:rrggbb`. The hue travels along the lateral axis as the camera moves. The [Molter study](studies/molter_light.py) uses this on the living plates. Preview Tideglass with `tools/pv molter_light --variant 1 --views 1 2 3` or build a private orbit for all three and the original with `python3 tools/drywake-molter.py`. Use `--reuse` only to repack unchanged frames. The two RGB555 endpoints occupy a single colour word with surface values 128–191. The [Molter rig](../../Assets/Game/App/Drywake/MolterRig.cs) shares the stall origin across moving plates, so the colour travels across joints. The sweep and vignette in each renderer can differ. Keep the old husks on the static market root, inherit all glow marks from their living plate and put each rotating group’s pivot at its attachment.
- `fast` uses the [C++ / Metal path](r2/metal/draft.mm) adapted from [C++ Motion Guide](https://github.com/cth9191/cpp-motion-guide) under [MIT](r2/metal/LICENSE). It needs a Mac with Metal and clang++. The host builds on demand in `Logs/wld/metal`. The shader loads at runtime. One shadow map, surface wear, outlines, haze and glow colours approximate the scene. Use `cycles` for bounce light, glow spill, physical finishes and custom effects. It tries Metal on Mac and OptiX elsewhere, then CPU. `both` shares the build. Windows has no native preview path in this pilot.
- For specialty Blender views request `--renderer cycles` explicitly. `both` uses Blender geometry for the comparison. Legacy recipes that directly use `bpy`, `mathutils` or `CYCLES_ONLY` go to the old runner. It falls back to Cycles for unsupported cameras or custom objects. Mark custom shaders with `CYCLES_ONLY` and a reason. A standalone Metal failure is reported. Retry with Cycles if appropriate. Blender-only objects cannot be exported through `--unity`.
- Each run prints actual renderers, cumulative elapsed time and paths into a new `Logs/wld/r2` folder. The guard records those lines. Check the detailed `preview.log` for compilation, assembly, export and device details. Do not subtract two outputs from a shared run to compare cold launches. See [pilot results](../../docs/08-tools.md#editing-the-model).

Keep the recipe authoritative. The small Unity exchange file is generated output. The numbers here describe local Mac work.

## Check whether it helps the author

For the pilot, try the same fresh shape and one revision with both workflows. Start from equivalent files, model, reasoning effort, framing and quality. Count time and tokens for any new helper. Separate the one-time setup cost from each edit.

| Record once per route | Include |
|---|---|
| Time | Brief to first useful image, then revision request to inspected result. Include reading, coding, debugging, rendering and retries. |
| Tokens and difficulty | Record reported input tokens, the cached portion and output tokens. Mark missing counts unknown. Note extra files read, failed attempts, manual fixes and rebuilds. |
| Quality | Check proportions, joints, material separation and the intended light. Count any necessary fallback and rework. |

Keep a shortcut for the jobs where it saves overall time or tokens without making edits harder or degrading the decision. If a tiny shape change requires C++ work, simplify the Python side first. A short note in the existing task log is enough.

### Repeat the authoring comparison

Freeze the same four requests before trying a shortcut. The starting revision is `5fbdb4c9` (WLD-034). Read [SPEC-82 §8](../../docs/specs/SPEC-82-authoring-tools.md#8-performance-and-authoring-cost) for timing boundaries. Use disposable copies and the same camera, lighting, input and detail on both sides. Keep the original and the revised frame. Record a missing control wherever the old tools cannot perform the same trial.

| Request | Starting files | Correct result and deliberate failure |
|---|---|---|
| Fit | `r2/studio.py` wheel, `r2/garage_fleet.py` trim and first plan, stock Keel | Raise the right front guard one 0.25 m cell. Type 6 at minimum (4,0,4) keeps its hub at (1.25,0.75,1.75) m in Unity. Offset the hub by one cell, detect it and undo. Check droop and bump, then drive, lose and refit that wheel. |
| Pose | `studies/bobbin.py`, variant 3, view 1, original sun | Change span from 0.52 to 0.64 m. Inspect both rims at 0°, 7°, 15°, 22°, 11° and 3° about local +Y. The guards stay still. Check cable contact and arm pins, and check the cargo socket remains at body-local (0,0,0.82) m. Break a save, withhold stale proof, then recover. |
| Effects | `GarageDesigns.Nozzle`, `TurbineTrail`, `LakeView.Jets`, `MotorAudio` | Move one of two active outlets 0.25 m up locally. Tilt until only one is wet. Check fire, bubbles and each gain contribution, cut the moved outlet and replace it. Old particles may drift. No fresh emission from a detached outlet. |
| Site | `Badlands`, `Valley`, seed 17 and the [crossing fixture](../../docs/specs/SPEC-82-authoring-tools.md#56-destructible-sites-from-the-same-recipe) | Remove one bridge support then the other. Find the first cell blocking the direct drive. Walk below and drive back on the independent ramp. Restore, then drop the underpass ceiling by one cell at head height and detect that obstruction too. |

**Repeat Bobbin on a Mac.** From the checkout root create a disposable copy to keep later helpers out of the control. The first command below creates the archive, the second measures the unmodified old renderer. The only scripted edit around `rim()` is a local `with at(rot=(0,angle*pi/180,0)):` inside its existing part. The script also changes the span. It leaves six full frames in the printed folder.

```sh
mkdir -p Logs
run=$(mktemp -d Logs/pose.XXXXXX)
git archive 5fbdb4c9 tools/pv ArtSource/Wasteland/r2 ArtSource/Wasteland/studies \
  docs/design/wasteland/approved/settings/enamel.json | tar -x -C "$run"
python3 tools/guard-drywake.py --log "$run/timing.log" --timeout 90 --stall 75 -- \
  python3 ArtSource/Wasteland/r2/check_baseline.py "$run" &
```

For the manual change start the watch below. For a cold host use a fresh archive. Open the printed folder's `fast-1.png`. Change just `'span': .52` to `'span': .64` in `$run/ArtSource/Wasteland/studies/bobbin.py`. Run `"$run/tools/pv" "$folder" --peek` using the printed folder before inspecting the revised full frame. Keep a copy of the revised image and model. Append `oops !` on its own line. Peek must reject the syntax error and the model must remain unchanged. Undo that line. Require a fresh successful peek and byte-identical recovered outputs. Touch `"$folder/stop"` and check the guard exit. The export here stays in Logs. To repeat six scripted saves after the manual change, restore the original recipe in the archive first.

```sh
python3 tools/guard-drywake.py --log "$run/manual.log" --timeout 220 --stall 210 -- \
  "$run/tools/pv" bobbin --variant 3 --views 1 --watch 200 --unity "$run/base.dwmodel" &
```

**Observed 14 December 2026.** Mac M5 Pro, 48 GiB, macOS 27, Python 3.9.6, NumPy 2.0.2. Other work including an Editor run overlapped. These checks used Metal at 1280 × 720 with no video or Unity import.

- One prepared manual edit took **25.3 s** from watch submission through checking exit, including two full-frame inspections, a deliberate rejection and a recovery. The guard ran 21.6 s. Six tool submissions including the exit check, one watch, three peeks, one changed source line, three saves, three rendered frames and two viewed. The first inspection led to the edit at +12.5 s, then rejection and recovery at +21.2 s. The cold watch reported ready at 1.607 s including 831 ms host compilation. After watch detection the linked preview and DWM1 took 116 ms for the edit and 62 ms for recovery. Wheel centres moved from ±0.52 to ±0.64 m, height 1.26 m, cargo height 0.82 m. The revised pins stayed connected and both wheels met the cable. The old geometry gives visual contact only.
- Separately, three fresh processes with a cached host and **no export** took 306, 178 and 179 ms to first view. Six warm saves per process totalled 326, 316 and 314 ms of save-to-ready time. Median per save was **52.4 ms** (49.3–68.7). The probe starts just before writing and ends at a matching source hash and published image. The renderer clock starts later, at detection. Its median was 44 ms, with 13 ms inside mesh assembly and packing and 17 ms between full frame and sheet readiness. The old log combines build, transport, draw, readback and PNG writing across stages. Individual costs are unavailable. Each six-pose sequence sent 8,821,824 triangle bytes. Of 21 renders, one set of six distinct poses was reviewed, including the zero frame identical to the revised manual shot. The spokes moved while guards and cable held position.
- This is a local repeat baseline. Initial reading, the archive, the [timing helper](r2/check_baseline.py), native staging, other authors and billed token counts are outside the measured manual interval or unavailable. Keep them separate in a paired trial. The wheel drive, mixed outlets and seed-17 crossing still lack comparable old-path measurements. Do not infer a full authoring speedup from these numbers.


**KIT-007 comparison on the same Mac.** Run `tools/pv bobbin span=.64 --variant 3 --poses spin` for the matching six angles and view. Use `--frame 1` through `--frame 6` separately to compare full-resolution RGB. Every full frame had a mean absolute channel difference below 0.183 from its corresponding manual rebuild on a 0–255 scale. The first frame matched exactly.

| Six Bobbin poses | Six individual rebuilds | One motion sheet |
|---|---|---|
| Warm save to matching output, median | 316 ms total across six saves | 47.05 ms for one save |
| Geometry sent | 8,821,824 bytes | 1,470,304 bytes plus 1,152 bytes of transforms |
| Stored review output | Six 1280 × 720 frames plus previews | One 960 × 360 sheet, six tiles averaged from 1280 × 720 |

The sheet timing covers 18 warm saves across three watches. Each started at 0.52 m and used spans of 0.64, 0.53, 0.62, 0.57, 0.56 and 0.64 m. Times ranged from 41.8 to 57.4 ms. The six saves at 0.64 m had a median of 47.45 ms. The roughly 6.7× reduction applies to producing a small six-pose review. The earlier workflow also wrote six full images. No new author, inspection or token timing was collected.

### KIT-013 handoff and timings

On 14 December 2026 a second author used [the four trials](#repeat-the-four-trials) from a clean checkout of `319679be`. Mac M5 Pro, macOS 27, Unity 6000.6.5f1, Metal, Python 3.9.6 and NumPy 2.0.2. They started with no Unity Library. The first CPU result arrived after 18.6 s and the first inspected sheet after 29 s. The native command started at +66 s and took **121.02 s** including import, 119.20 s in the Editor guard and 47.04 s in the PlayMode test. Cleanup was checked at +196 s, media and data at +235 s and final hashes at +253 s. These intervals overlap.

| Brief | Deliberate refusal and recovery | Observed result |
|---|---|---|
| Fit | Moved the hub one cell in a scratch recipe, then restored it. | Lowered, stock and raised lip estimates were −49.1, +13.2 and +262.0 mm. Each recorded turn replayed 170 ticks and 161 half steps. The repaired rig repeated its turn with the same mass. |
| Pose | Replaced an unknown clip with `fold`. Recovered a broken save. | The roller positions moved from ±0.64 to ±0.70 m and back, height 0.16 m. Cargo stayed 0.82 m above the body origin. A separate cable spin confirmed guard alignment. An export without a GPU preview matched the staged model byte for byte. |
| Effects | Reduced a refused 0.5 m outlet shift to 0.25 m. | Dry, split, wet and damaged gain targets were 0.105, 0.0705, 0.036 and 0.018. The replacement changed identity. The author checked flame, bubbles, restart, mute and the 4.13 s mix. |
| Site | Inserted an unexpected obstruction in a copy, found the cell and removed it. | The low roof stopped the Diver at tick 153. The second cut detached 839 of 23,391 cells. The car dropped through the upper lane at tick 738. Both return legs ran continuously and the restored drive repeated its original finish. |

The author recorded 32 background jobs (11 CPU trials, 16 previews and five regression jobs) plus a grouped native command and five watch inspections. They consulted 15 shipped texts, starting with a 33 KB guide, and roughly 18 KB of logs. Two one-line fixture edits were undone. An extra scratch watch needed a restart for missing sibling imports. That led to the study-directory fallback in `c340cb2e`. Of 48 local and 23 native frames, the author inspected nine and eight at full size respectively, plus eight local and four native sheets. Exact token counts, manual implementation cost, matched WLD-034 worker times and break-even uses are unavailable.

**Six warm saves.** New watch with a cached Metal executable, crossing view 1, seed 17, 1280 × 720, no export. First image and sheet took 237.45 ms. Changing plants to 8, 16, 24, 32, 0 and 19 took 87.65, 104.26, 115.51, 130.75, 71.50 and 111.33 ms from save to matching output. Median **107.80 ms**. The last image matched the starting view byte for byte. The Editor was busy during this sample. There is no earlier matched crossing watch.

**Sharing startup.** On a checkout with a populated Library, run the [grouped command](#repeat-the-four-trials), then each of its four commands separately in reverse order. Compare the same two guard heights, one folding span, one lifted socket and seed 17 with the lowered lintel and shifted pipe. In each case the timer starts at entry to the Python runner and ends after validation, cleanup and readback. It excludes human input, time between invocations, process startup before Python enters the runner, inspection and video encoding.

| Warm trial on `c340cb2e` | Individual elapsed | Of which PlayMode | Export inside group |
|---|---:|---:|---:|
| Keel, two guards | 19.99 s | 13.96 s | 0.42 s |
| Bobbin, six poses | 15.47 s | 9.80 s | 0.29 s |
| Two outlets and pack | 17.90 s | 12.32 s | 0.19 s |
| Crossing and nine legs | 25.38 s | 19.00 s | 0.53 s |
| **Four launches** | **78.75 s** | **55.07 s** | |
| **One shared launch** | **34.59 s** | **26.76 s** | **1.43 s** |

The four commands became one and saved **about 44 s (2.28×)** in this comparison. Sharing the Editor while still reloading the world took 64.01 s in the first implementation, versus 81.47 s for separate runs. Freezing the backdrop and keeping the simulations independent brought the three warm group observations to 38.04, 36.24 and 34.59 s. The middle observation ran outlets first to expose leaked lighting. The last two runs included the isolation fix. The final grouped session spent 32.95 s in the Editor wrapper including staging, PlayMode and verification. Import, simulation, draw, readback and teardown were not individually timed.

The 17 models, records and sound files were byte-identical across the final group and separate commands. Across 23 full 720p frames the largest per-frame mean absolute RGB channel difference was below 0.555 on a 0–255 scale. Inspect the moving water, skies and debris separately from rigid contacts. No speedup is claimed for a single study, modeling effort or tokens. Two initial tuning passes were used.
