# SPEC-82 — Author once, try it in Drywake

| | |
|---|---|
| **Status** | **Phases 1–3 available** as of 14 December 2026. See [the four examples](../../ArtSource/Wasteland/PREVIZ.md#repeat-the-four-trials). These are internal tools. |
| **Area code** | KIT |
| **Module(s)** | ArtSource/Wasteland, tools, existing Game.Editor and test assemblies with the current Drywake runtime as the reference |
| **Depends on specs** | [SPEC-94](SPEC-94-wasteland.md) through WLD-034 for the game, shared art and import. Retain [voxel](SPEC-10-voxel-data-model.md) and [physics](SPEC-12-voxel-physics.md) contracts. |
| **Depended on by** | Internal production work. [RIG](SPEC-95-vehicle-construction.md) is a future consumer. No new player dependency. |
| **Milestone** | M4 |

[First change](#1-purpose) · [Starting assignments](#2-scope) · [Recipe](#41-one-wheel) · [Trial commands](#6-public-api-and-worker-commands) · [Cost comparison](#8-performance-and-authoring-cost) · [Claim a task](#9-tasks)

## 1. Purpose

**Move the guard one cell and find out whether the tyre hits it.** The author should see the conflict at full lock and compression, move the guard in one Python recipe, then check the same wheel on a real Keel in Unity. Drive over a step, lose the wheel and repair it. The rendered wheel, socket and tyre contact should agree throughout. Nobody should transcribe a coordinate into C# or assemble a new test scene to answer that question.

Measure success on the **next** wheel, elbow, leaking pipe or bridge. Build the smallest tool that finishes each example. Work on this before producing another batch of game content. Leave the accepted solo game playable throughout.

### What already works

- [The current guide](../../ArtSource/Wasteland/PREVIZ.md) covers Python and NumPy, local Metal, watch, compact contact sheets, isolation, controls and GPU-free export. [WLD-034](SPEC-94-wasteland.md) transfers selected rigid geometry, pigments, material classes, local pivots, named sockets and parentage into Unity. Ordinary concept work needs neither Blender nor Swarm.
- [The importer](../../Assets/Game/Editor/Art/DrywakeModelImporter.cs) reads a `DWM1` visual. The normal game loads the tracked `DW02` library. Neither file currently turns an artist’s hinge into motion or a guard into a removable fitting. A successful preview proves appearance from that camera.
- For [static scale checks](../08-tools.md#live-unity-walkaround) use `tools/try --walk` with up to eight studies. WLD-040 reuses the DWM1 decoder in a separate Mac preview build. Live model changes keep the same valley.
- For functional checks `tools/try` stages a fresh PlayMode test from a recipe. Keel and the Marsh tread use the same live fitting. Bobbin and the outlets exercise rigid motion and emission. Recreate all inputs from the checkout. A prior run folder is only needed to replay that specific run.

## 2. Scope

### Order of work

| Pass | First useful result | Stop expanding when |
|---|---|---|
| **1 · Fit and try** · KIT-001–005 | Edit the Keel wheel and guard, see conflicts locally and repeat a disposable Unity drive from one command. | A second author can change the recipe and retest the repaired rig without editing C#, serialized scenes or generated files. |
| **2 · Move and listen** · KIT-006–009 | Pose Bobbin’s limbs, replay an actual suspension stroke, then move an outlet through the waterline. | Motion agrees at sampled ticks. Effects and audio follow their owners through cuts, replacements and reset. |
| **3 · Build and break** · KIT-010–013 | Walk under a bridge, drive over it, cut a support, find a second way up and restore the fixture. | Another worker can vary the site, find a deliberately broken route, fix it and reproduce the result on a clean checkout. |

The initial claims ran from WLD-034. [The guide](../../ArtSource/Wasteland/PREVIZ.md#repeat-the-authoring-comparison) records the baseline. The lead coordinates the one Editor channel. §9 lists hard dependencies. Priority does not turn a timing goal into a gate.

### Keep it small

Use the existing `tools/pv` entry point for modeling and inspection. Add one `tools/try` command for Unity. Prefer a function, a fixture and a focused test over a reusable framework. No new GUI, authoring language, background service, package, game database, physics solver or general asset pipeline. No new game mechanic or location is approved by a fixture.

**If a useful operation is missing, add it where you are working.** Start with raw triangles, boxes, beams, custom matrices, explicit cells or direct socket calls. Extract a named helper when the second use clarifies its shape. Keep callers able to drop down to raw data, inspect the result and override defaults. Give a shared helper one tiny runnable example and one failing case. A novel silhouette must never wait for a library release.

## 3. Decisions

| Question | Decision and owner |
|---|---|
| Where does a change start? | The named Python study or reusable part owns appearance and local authoring intent. Share dimensions, axes and anchors between geometry and metadata. An export is disposable. No editing two sources to move one thing. |
| Who decides what works? | Existing game code owns fit, tick, mass, contact, terrain, damage, control and state. A preview may flag risk. The native test must report the actual game verdict separately, including disagreement. |
| What is automated? | Grouping, pivot placement, socket binding, simple motion, visual proxies, fixture setup, evidence and comparisons. The author still chooses anatomy, silhouettes, interesting timing, intentional gaps, supports, break points and routes. A new behaviour needs a game implementation. |
| What enters Unity? | Data from a trusted local recipe. Keep DWM1 unchanged and add a generated, private trial description under `Logs/` only for cases that need it. Never execute recipe code on import. Never make an experiment a shipping asset by accident. |
| Who owns durable definitions? | [SPEC-95 §§4 and 6](SPEC-95-vehicle-construction.md) reserves catalogue IDs, versions, layouts, ratings and transactions for RIG-001. RIG-002 owns enforcement of new fit rules. KIT compares existing profiles and supplies candidate geometry. It grants no save, replication or runtime authority. |
| What if adoption changes an interface? | Seek the required accepted ADR before changing bindings, assembly references, public APIs, formats or runtime writers. Until then exercise existing interfaces from tools and tests. No reflection backdoor or friend assembly solely for convenience. |

## 4. Data model

### 4.1 One wheel

The [complete example](../../ArtSource/Wasteland/studies/keel_wheel.py) derives the frame from the Keel plan. Keep the hub relative to the fitting centre. The profile supplies the cell dimensions.

```python
with slot(6, 4, -10), part("tyre"):
    wheel()
    garage.wheel_trim()
    socket("hub")
    fitting("keel_wheel", profile=6, mount="hub", axle=(1, 0, 0), travel=(0, 0, 1))
```

The first fixture is Keel’s front-right type 6. Identify it by minimum `(4,0,4)` and profile. Compare the declared cells with `GarageDesigns.Size`, the hub with `Fitting.Center` at `(1.25,0.75,1.75)` m, travel with `SupportMount.Axis` and axle with the cross product of travel and forward. At turn zero the width is 0.50 m, radius 0.75 m, droop 0.33 m and maximum bump 0.236 m. The current wheel mesh spans about 0.544 m across its width. Its X bounds run from −232 to +312 mm. The outer hardware extends 62 mm beyond the reserved box while the inner edge stays 18 mm inside. Mirroring follows `GarageView.ModelScale`. Centring by bounds would displace the hub by 40 mm. Fail a 250 mm hub shift even if the mesh still looks centred.

| Keep distinct | Representation | Consumer |
|---|---|---|
| Visible shape | Named local mesh, finish, palette, pivot, optional visual overhang | Metal and Unity view |
| Reserved space | Explicit integral box for a stock fitting, optional diagnostic cell sets for a study | Workshop comparison. An open Trestle occupies its reserved box even where one sees through it. |
| Attachments | Named face or socket, position, direction, role and required owner | Alignment and support diagnostics. Edge and corner contact alone do not imply support. |
| Motion clearance | Guard box, seat opening or swept envelope tied to a pose | Advice with a failing pose and point. A swept envelope adds no mass. |
| Physical response | Reference to a current role, stock type and live installation in the test | Native mass, strength, contacts, hull and repair. Show current readings next to the study. |
| Destruction | Local owner cells or one live fitting, plus dependent detail and outlet IDs | Remove only the detail that lost its owner. Decorative meshes contribute no invisible walls. |

### 4.2 Coordinates that survive a round trip

Use metres. Authoring axes are X right, −Y nose, Z up. Unity uses X right, Y up, +Z nose. The existing basis `B(x,y,z) = (x,z,-y)` acts once on positions and directions. Convert a local rotation with `B R Bᵀ`. Use the existing mesh reader for vertices and normals. Preserve proper rotations, bake authored scale, reject singular axes. Pivot-local transforms compose parent first. Never rotate a world position a second time as a child offset.

Cell bounds include the minimum and exclude the maximum. For an authoring box at `(x,y,z)` of size `(w,d,h)`, write Unity minimum `(x,z,-y-d)` and size `(w,h,d)`. Example after a quarter turn, `(4,-10,7)` with `(2,3,1)` becomes `(4,7,7)` with `(2,1,3)`. Check this against the asymmetric type 2 plate in `DrywakeFittingTests`. Rotating a symmetric tyre alone misses a swapped axis. Rotate corners around the named pivot, then recompute the minimum. Never apply the turn twice. Test all four stock turns, negative coordinates and a brick seam.

Declare grid spacing on each bank. Rigs and built works use 0.25 m. Terrain uses 0.50 m. A translating deck uses its own local frame. Floor signed coordinates. A mark on a deck stores deck identity and local pose. Resolve its world transform at the sampled tick.

### 4.3 Private trial data

Begin with a study file and a DWM1 export. For richer trials, generate one small JSON description alongside the model. The worker never edits it. Emit only the sections used. Ordinary modeling still works with no trial data. Use flat arrays, explicit values and the project’s existing JSON reader. No schema generator.

| Section | Minimum information |
|---|---|
| Header | Trial version, recipe and variant, normalized controls and seed, digest of actual model bytes and source inputs including used helpers, requested case and expected revisions. |
| Parts | References to existing unique DWM1 nodes. Reuse their rest transforms. Optional fitting profile, cell bounds, mount, connectable faces, clearance proxies and visual exceptions. |
| Motion | Driven node, local axis, channel, units, zero, limits and optional two endpoint names. A node has one writer per component. |
| Outlets | Socket, local emission axis, presentation role, owning part or bank and cell, input signal and medium policy. |
| Site | Bank and spacing, local origin, ordered solid or cut boxes, material and support keys, optional route probes. Batch boxes instead of emitting one node per cell. |
| Result | Separate output recording request ID, source and model digest, game revision and dirty state, case, graphics mode, measured stages, assertions, first failure and paths to selected proof. |

Use the name rules already enforced by `part` and `socket`. Keep test IDs separate from game IDs. Use an explicit mapping to a stock type. No list-index identity, name-based guess or persistent live ID in an art file. Keep large traces separate and optional. Publish a complete run in its own scratch directory, then atomically update the success pointer. Readers verify version, request and hashes before use. Identical model bytes need no reimport. An outlet-only edit must still refresh the trial.


## 5. Systems, services and flow

### 5.1 Make an existing block usable

1. Wrap `studio.wheel()` and `garage_fleet.wheel_trim()` as used by `r2/geometry.py` in a small, independently renderable study. Name the hub, rotating rubber, fixed carrier and neighbouring guard. Draw the matching Keel corner from `garage_fleet.plans()[0]`. The earlier `layout.keel(0)` misses the final guard lift. Exclude the ghost and inspection overlays from export.
2. Read a compact, explicitly generated snapshot of the stock fixture for preview. Include revision, turn, bounds, mount, allowed travel and actual steering range for the selected case. `SupportMount.Steering` is a multiplier. Use drive limits or measured angles, never treat it as degrees. A missing snapshot still permits modeling. Label unaudited values.
3. Show reserved cells, attachment faces, centre, axis and swept clearance as independently selectable layers. Name the part and cell in text as well as by colour. Distinguish the rubber from a visible trim lip. For seats show the actual opening, helmet and lean. For a thruster show nozzle and thrust directions separately. The fit report should still work on a machine without Metal.
4. Run two checks. Reproduce a **known failure** by adding a structural cell at Unity `(4,6,7)` in the reserved row above the front-right tyre. Expect `Wheel travel`. The factory guard begins at Y = 7. Independently search a **visual risk** with a guard outside the reserved row. Sample both locks and centre at droop, rest and bump. Subdivide large angle or travel gaps until the furthest sampled point moves at most half a cell or the stated sample limit is hit. Report the worst pair, signed clearance, pose and sampling limit. Keep a known mid-stroke clash. An approximate proxy pass cannot certify continuous clearance.
   - For this exercise shift the **visual** guard by a cell on its original mount. `GarageView.Pose` raises that lip by `max(0, travel − 0.10 m)` or 136 mm at full bump. Apply the offset after this movement. Relocating the actual fitting can change the selected model and behaviour. Test that separately.
5. In a disposable rig call the existing `MotorPool.Check` and change path. Check both insertion orders, the original factory exception, seat access, an unsupported corner and a valid refit. Respect `MotorPool.Refit` and `VoxelShape` for actual occupancy and mass. The full shape and hull serve different purposes. Wheels and hover supports must not acquire a second chassis collision box.
6. Present the native verdict next to the sampled result. For instance a visual warning at full steer may coexist with a legal workshop fit. Keep that distinction visible until RIG-002. Never auto-shrink, invent attachments, silently move a mount or change the game’s rules to make a warning disappear.

### 5.2 One repeatable Unity trial

**Start with the body and two wheels of grounded Bobbin.** First export variant 2 at `span=.52` and `span=.64`. A single run should show both revisions at the same scale, light, ground contact and camera without manual placement. The cargo socket stays on the body. A stock nearby Diver gives scale. The stage remains a test fixture.

- Validate the request outside Unity first. Resolve exactly one study, variant and case, check expected nodes and paths, export under `Logs/try/<run>/` and print the first actionable failure. `--check` stops here. For a native run use the existing [guard, project lock](../08-tools.md#2-running-background-jobs) and [one Editor schedule](../ORCHESTRATION.md#one-editor-channel). No second Editor to save time.
- Prefer a graphics-enabled batch trial that works from a clean checkout. Acquire the existing project lock before touching imported inputs. Before the batch Editor starts, stage just the requested DWM1 copies under an exclusively created trial folder in `Assets/`. Inside an Editor-only PlayMode fixture use `AssetDatabase.LoadAssetAtPath<GameObject>` after normal import. Exercise the current scene, boot, camera, lights, shader and controls. `Game.Tests.PlayMode` sees game internals but cannot call `Game.Editor` directly. Keep direct importer and GUID tests in EditMode. Never change imported inputs during a run. After confirmed Editor exit remove only the owned copies and their metadata, then release the lock. Recover leftover files after a crash under the same lock. A live Editor path must work with already imported inputs or decline.
- Run several requested revisions in one session. Reset the fixture, input, clock baseline and ownership between cases. Use a warm Editor only when the existing CLI can confirm the matching checkout, idle state and receipt. Refuse a busy or dirty scene. Never close a user session or retry an ambiguous request blindly. If a compatible warm path is unavailable, report the cold cost.
- In the Keel trial use a disposable `ModelLibrary` and `Valley` for controlled runs. For a change to the guard, bind its own mesh to the corresponding guard transform as well. Before movement match exactly one direct child of `MotorPool.Root` by rest centre and shared mesh from that same library. Attach the candidate by its hub. Disable only the original renderer. Preserve its native parent, handedness, steering, contact and renderer state. Keep gameplay on the existing fitting. The trial identifies a slot by design, type, minimum and turn. Check size separately. Rebind on revision, treat zero matches as absent and reject duplicates. Check for a fresh `Fitting.Id` after replacement. Wait for deferred destruction before counting children. A detached copy may still exist as debris. Use an unmistakable study change to prove the new geometry actually rendered. Avoid two overlapping sets of wheels. Also keep a stock control.
- For a controlled run build a 0.25 m right-wheel step using `Valley.Rocks.Edit(cellCentre, 0)` in a free works patch. Verify cell size and each edit. Turn over it, record contact and steering, remove the support in the damage fixture, repair and repeat. Separately exercise boarding and driving via the real action map on the live stock control. Label injected drive input, staged visuals and scripted damage. Record the affected fitting, tick of loss, surviving contacts, post-repair identity and trajectory. No fallback to a different ride when the requested slot is missing.
- Write a concise terminal result with timings, assertion counts and one path to the selected sheet. A time-out, skipped case, missing frame or old frame cannot pass. A state-only run can pass its state assertions with visual evidence marked unavailable. On all exits restore the scene, camera, input and time settings, dispose transient meshes, materials, audio and native data, and remove callbacks. Boot stock again. Compare tracked files and the bake digest with the starting state.

### 5.3 Rigid rigs that are easy to change

Build only the primitive needed by each example. Reuse `part(name, pivot)`, `at` and `socket`. Describe a rest pose once. Evaluate every pose from rest in parent space. Never integrate the previous preview frame into the next one. A random seek to frame 17 must equal playback to frame 17.

| Author intent | Smallest useful operation | Check it with |
|---|---|---|
| Rotate at a joint | Hinge with local axis, signed degrees and stops. A rotor uses continuous phase. | Bobbin’s rim spins inside a stationary guard. Its folded arm carries both. |
| Translate | Slide along a unit vector with travel in metres | Counterweight’s carriage moves while the tower and guide remain fixed. |
| Articulated leg or arm | Two rigid links with named joint and a bend hint. Clamp unreachable targets and show the residual. | Split Bobbin’s current one-piece limb into upper and lower links. Keep both pins attached through a bend. |
| Cable, strut or spring | Two named endpoints with a small span helper. Rebuild just that span or instance links between them. | A lift cable stays on the moving hook. A compression spring keeps the same end caps. Coincident ends have a defined hidden state. |
| Spine or reed | Short chain of hinged rigid segments with authored phase and decreasing amplitude | One Selvage stem bends from a planted root. Reuse the hinge helper when this case arises. |

Start with hinge, rotor and slide. Express compound cases as Python calls producing the same simple nodes and channels. Add a specialized helper when it reduces a measured edit. Keep limits, mirroring, bend direction and authored timing accessible. Do not introduce a full animation graph, skinning pipeline or generic inverse kinematics system. The Diver’s rest points in `crew.py` and `DiverView.Limb` make a later alignment check. Avoid rewriting the playable character for a tooling demo.

### 5.4 Pose sheets and motion from the game

1. Compute per-part vertex ranges and local origins once. In `r2/metal/draft.mm` and `draft.metal` reuse the uploaded geometry for a pose sequence. Change the transform table per pose. The shadow and colour passes must use the same transforms. Transform normals and preserve local wear. Allow an explicit dynamic range for a changing span. Count uploaded geometry bytes separately from matrices.
2. Make a small three-by-two sheet the default motion review. Lock framing across the union of poses. Include rest, extrema, contact, reversal and a recovery pose. For periodic motion omit the duplicate endpoint. Keep sample times, labels and requested views separate. Offer one full 720p frame by index. A short 720p loop at 24 fps is optional for timing. No automatic movie encoding on save.
3. **Real motion starts in Unity.** Step a disposable `Valley` once per tick and record a bounded interval of committed 60 Hz `Motion.Contacts` for one installation. The live `DrywakePlayer` may advance several ticks per image. Record the live tick and leave the private blend unavailable. Never step a player-owned simulation again. Keep the tick, local frame, live ID, pose revision, channel names, units, values and present or missing state. For the Keel use signed suspension metres and steering and spin degrees. Preserve an unwrapped spin sample or the source phase increment. A wrapped angle alone can hide a full revolution.
4. Convert the trace once at the boundary. Replay exact samples first. For exact comparisons call `MotorPool.Pose` on the disposable rig with a known blend. Match `GarageView.Pose` by interpolating steer and travel linearly, using `LerpAngle` for spin, then composing `Orientation(part) * Quaternion.Euler(spin, steer, 0)`. Apply guard rise to blended travel. Interpolating the final orientations directly will drift. Break interpolation at a teleport, cut, reset or new live ID. Keep removed parts absent. Never infer forces or replay gameplay in Python.
5. Compare rest, both limits and an interior tick with the native view at the same interpolation fraction. Check a hub, a rim point, the moving guard and a child socket. Use exact cells, a position tolerance of one mesh quantization step per axis plus 0.1 mm and 0.1° rotation tolerance for rigid test samples. Use a position-independent orientation check with mirrored geometry. Print the first failing node, tick and delta. Native timing and contact remain the sign-off.

### 5.5 One outlet for light, particles and sound

The author places the socket once. A small role binding connects it to an existing presentation effect and its live signal. The [outlet study](../../ArtSource/Wasteland/studies/outlets.py) supplies local poses to disposable `Slipstream`, `LakeView` and `MotorAudio` instances through `JetOutlets`. Stock game instances still use the original positions. A transform by itself would do nothing. Where required, extract a small internal pose resolver within the existing presentation owner. Use the stock calculation by default and pass trial poses only to disposable instances. Keep the force application point with simulation. Keep outlet-local pose, owning installation or cell, medium and gain separate. Change a socket in the recipe, then stage the moved outlet without editing an effect script.

- On the main thread resolve the current world pose and exposure **per outlet**. Use the current thrust, immersion and contact state. Reuse `TurbineTrail`, `Slipstream`, `LakeView`, `MotorAudio` and the pack path. Test one dry and one submerged outlet on a tilted ride. Smooth ignition and shutdown visually. Leave the force response untouched. The dry plume starts blue and breaks into warm turbulent tips. The submerged outlet releases bubbles with residual drift. Do not paint fire below the surface.
- Send bounded scalar targets to existing audio mixing. No lookups, scene transforms, allocation or one voice per particle on the audio thread. `MotorAudio` aggregates jet gain. Observe the owning contribution before mixing and the aggregate with a second outlet still active. Check the target and listen once for onset, attenuation, water transition, pause and mute. Record a short sample only when sound is the thing under review.
- Key transient state by live owner and outlet. On a cut, stop new emission immediately, let old particles finish in world space and fade the existing voice. A replacement in the same place starts cold. A reset or unload releases the pool entries. A disabled visual effect must leave simulation identical.
- For a second use attach a drip to a copper cell. `Expeditions`, `ExpeditionView` and `ExpeditionSound` currently share `HighWaterMark.Leak`. Resolve the cell query, procedural glints and gain against one trial anchor with that stock default. Move the pipe, verify the emitter follows, then remove the cell. Observe actual drip cycles or glint submissions and gain at the same tick in the audible part of the cycle. Avoid a script per pipe.

### 5.6 Destructible sites from the same recipe

Prove the path with **a bridge over a walkable cut**, a side ramp and a pipe at the edge. These are temporary construction fixtures. Keep it small enough to inspect one supporting cell.

1. Emit ordered integer solids and cuts in a selected bank. Derive the Metal surface view and Unity stamps from that same list. Apply the cut after filling. A void must remain open to the camera, the Diver and a trace. `VoxelBank.Box` takes metres and `Column` takes integer cells. Use private standalone banks only for unit tests. A traversal trial must populate the banks queried by `Valley`. Start at a grounded empty works patch inside `abs(x) < 72`, `abs(z) < 56`, `y ≥ −0.5` m. Use `Badlands.Edit` in face-connected order and check every edit. For an exact tint or larger rock stamp, use an internal fixture helper on the owning `Badlands` if necessary. Preserve normal invalidation, mesh flush and cut resolution. Avoid voxelizing trim or creating a GameObject per cell.
2. Mark load-bearing cells, independent supports, supported detail and deliberate gaps. A detail can follow a fitting or an explicitly named cell set. Specify whether any or all of those cells must survive. A severed decorative cable disappears or falls through an existing debris path. A physical span follows the actual game’s connectivity rules. Never claim a structural collapse by hiding an intact solid.
3. Start intact. Cut one of two anchor cells, then the other. Compare visuals, live support, a collision query, a downward trace, fresh emissions and visible holes after each edit. Keep the side ramp independently grounded and separated by a traversable gap so six-neighbour connectivity cannot turn it into a third anchor. Check a cut across a brick boundary, an unrelated anchor and reset. If the native game retains unsupported cells, surface that result and isolate the missing gameplay work. A tool cannot grant new collapse physics.
4. Add seeded variation through existing Python helpers for a rock shelf, opening, scatter and a cluster of anchored stems. Give each a stable key and independent deterministic stream derived from seed and key. Protect explicit approach corridors. Changing the plant count must leave the rock, bridge and route byte-identical. Keep a direct box and cut escape hatch.
5. Partition the site into modest patches. Regenerate or re-upload only changed examples when it helps. No runtime world streamer or new biome system. Persist the compact seed, controls and failing probe so a worker can replay a bad layout.

### 5.7 Find a blocked route before dressing the scene

A route is an ordered set of named points or corridors in a declared support frame, with actor or ride, allowed action, vertical bounds, start and goal conditions. Record required, deliberately blocked and optional paths separately. Attach an expected outcome to each damage state.

| Case | Cheap diagnostic | Native proof |
|---|---|---|
| Walk the underpass | Sweep the actual 2 × 7 × 2 cell suit box, headroom and step along the low corridor. | Use `Valley.Floor`, `Free` and `Trace` within the low height range. Walk through. Drop the ceiling by a cell in a near-limit control and detect the exact obstruction. |
| Drive the raised lane | Sweep a stock rig’s footprint, approach, crest, turning room and wheel support. | Drive the same XZ above the tunnel. Log first contact, progress and final support. A query from the sky can incorrectly select the roof. |
| Get back after damage | Draw a cut through the direct lane and keep the side ramp clear. | Confirm the lower route still works, the severed lane fails and the alternate drive succeeds. Restore and repeat the original run. |
| Reach a ledge or a submerged exit | Mark launch, landing, waterline and exit. Flag doubtful clearance, depth or range. | Exercise actual pack or amphibious controls on an existing fixture. Test the return trip. Use real resources and currents. No authored jump arc certifies reachability. |

Subdivide an interval at cell crossings and bound the untested gap. Check the footprint between points, including turns. Keep floor selection within the authored height band. Query `Badlands.Sample/Solid` and actual works after `Cut/Edit`. On a moving support sample local pose and support velocity at the same fixed tick. Matching transforms alone cannot prove the rider is carried.

Return the first failed segment, world and local position, obstructing bank and cell, available versus required clearance, tick if known, seed and a reproducible command. Highlight one failing cross-section. A coarse check can say **clear at sampled points**, **blocked**, or **unverified**. Only completion under game controls earns **traversed**. A timeout stays inconclusive unless the case explicitly tests a deadline.


## 6. Public API and worker commands

No public game API changes. The [tools guide](../08-tools.md#disposable-unity-trials) documents the current internal interface. Keep command help, an example and the implementation together. Reuse the existing study-name and control parser. Avoid a flag until a real example needs it.

**Available today** under the [normal guard](../08-tools.md#2-running-background-jobs) from the repository root.

```sh
tools/pv bobbin --variant 2 --views 1 2 --unity Logs/bobbin.dwmodel
tools/try bobbin --variant 2 --scene yard
tools/try keel_wheel --vehicle keel --check
tools/pv keel_wheel guard=1 --inspect fit
tools/try keel_wheel guard=1 --vehicle keel
tools/pv bobbin --variant 2 --poses fold
tools/try bobbin --poses fold
tools/pv keel_wheel guard=1 --trace "$run/turn.json"
tools/try outlets lift=.25 --scene outlets
```

For the replay set `run` to the directory printed by the matching Keel trial. Each `tools/try` invocation guards its own Editor session. The graphics trial requires a closed Mac Editor. Use `--check` for CPU validation. A failed native case does not publish a successful result.

**[Destructible site and routes](../08-tools.md#cut-a-test-crossing)**

```sh
tools/try crossing low=1 --scene works --seed 17 --check
tools/pv crossing low=1 probe=1,2 --views 1 3
tools/try crossing --scene works --seed 17
tools/try bobbin --poses fold --then crossing low=1 --scene works --seed 17
```

- Let the study supply sensible case defaults such as slot, framing and required control. A bare `tools/try marsh_wheel --vehicle keel` exercises a second tread using the existing tyre profile. An unknown role should identify the missing game implementation. Offer visual-only inspection explicitly.
- Reuse the existing watch and freshness checks. On save regenerate the affected local preview. Run Unity only on an explicit trial. Keep repeated edits and a short list of revisions in one native run. A plain geometry change should require no source change or player rebuild.
- Print the subject, case and digest prefix, earliest issue with a value and source key, test count, elapsed times and one output path. A useful failure reads `keel_wheel / hub X 1.50 m, expected 1.25 m, +1 cell, Unity skipped`. Keep verbose data in the run directory. Return failure for invalid input, unmet expectations or incomplete required proof. A fixture expecting a specific refusal passes only on that refusal.
- Promotion is deliberate. Keep recipes and small fixtures in source. Commit an approved model and its stable `.meta` only through the [current art path](../../ArtSource/Wasteland/PREVIZ.md#send-a-subject-to-unity). Preserve wrapper overrides. The trial description never becomes a game dependency. When RIG adopts an asset, derive the candidate definition from the same source, compare every field with the authoritative catalogue and bind the approved role. Custom logic remains in game code. Recheck the shipped path without the tooling installed.

### Reuse the work after a study is chosen

For a selected subject, generate a short comparison from the existing trial data. One line per binding should say **reused**, **changed**, **missing** or **needs game code**. Show the old and new value for a change. Resolve the role by explicit key. An unrecognised attachment is never silently mapped to a generic block.

| Change | Carry across automatically | What still needs judgment |
|---|---|---|
| Widen an existing wheel guard | Geometry, finish, mount, clearance proxy and the same drive case | Confirm full compression, side clearance and the approved stock envelope. |
| Move an emitter on an existing arm | Parent, local axis, pose channel, effect role and socket location | Check the timing in motion. A change to physical thrust belongs to the drive owner. |
| Introduce a genuinely new fitting | Geometry, candidate cell layout, supports, clearance, socket names and a reproducible trial | Define the actual capability, ratings, controls, failure and repair behaviour with the gameplay owner. |
| Change a room or crossing | Ordered volumes, cuts, attached details, seed and route cases | Review structure, access after damage and how the space plays. |

Generate that comparison from the same Python call that supplied the trial. Reuse the trial’s resolving function when a game owner adopts the role. Do not ask a worker to copy positions or re-key animation curves. Keep the candidate reviewable while the production contract is pending. **Acceptance for the transfer** is a second edit to a known role with no new C# or manual coordinate entry, plus a deliberately unknown role that reports exactly what is missing.

## 7. Edge cases and failure behaviour

| Inject | Required outcome |
|---|---|
| Half-written edit, helper changed under a watch, old sheet from another variant | Retain the last good preview with its original revision marked stale. Print the bad key or restart instruction. Refuse a mismatched trial. |
| Missing LFS content, malformed mesh, duplicate name, missing socket, cyclic parent, nonfinite axis or unsupported trial version | Fail before mutation. Identify the source and offending node. Clean up partial output and allow the next valid run. |
| Geometry-only revision followed by an outlet-only revision | Refresh exactly the changed data. A byte-identical run leaves the model and its GUID alone. Reimport at a stable path retains subasset IDs for unchanged keys. |
| Tilted or mirrored parent, off-centre mount, negative cell, tiny fitting on a huge assembly | Check handedness, local pivot alignment and per-mesh precision. Use Counterweight’s 302 m lift and separate cabin. Do not quantize the whole assembly to the coarsest part. |
| Removed owner, socket reused immediately, missing trace ticks or two installations with one profile | Never inherit the old effect state or interpolate over gaps. Refuse ambiguous identity. Show which segment could not be compared. |
| Editor busy, stale request, failed test filter, cancellation or second run with same label | Respect the project lock and protect unsaved changes. Refuse stale proof. Retain evidence and a list of owned paths if cleanup must wait for exit. No blanket deletion. |
| Headless machine, no Metal, no audio device | Run export, geometry or state checks that are available. Label the remaining visual or audible checks unverified. A headless result cannot supply a picture. |
| Route found only by teleport or a decorative mesh covers an empty bank | Fail the affected traversal or physical check. Record setup separately. Test the real collision queries after each cut. |

## 8. Performance and authoring cost

### Measure the work, including the wait between commands

The [WLD-034 comparison](../08-tools.md#editing-the-model) measured six saves per study on this Mac. Warm isolated 720p previews took medians of 54 ms for Bobbin, 43 ms for Selvage and 60 ms for Counterweight. Whole scenes took 126, 514 and 296 ms respectively. Those times end at matching image output. They exclude the author, image review and Unity. Six separate graphics-enabled staging attempts took 106.4 seconds combined, including two failed fixture expectations. That history motivates batching. It is not a benchmark for one successful import.

**Aim to finish an accepted change in one-half to one-third of the current time** with the same fidelity, fewer repeated commands and a lower token bill. Keep roughly 100 ms as the warm isolated feedback target. Report actuals even when a pass gets slower. A fast shader cannot compensate for a long authoring round trip.

1. **Freeze comparable briefs first.** Use WLD-034 at `5fbdb4c9` as the existing path. Write down the starting files, machine, editor and cache state, expected landings and failure for each brief. Preserve a runnable baseline description in source. Keep measurements and raw artifacts in `Logs/`. Never assume an old temporary harness exists.
2. **Pair the changes.** Use matched edits of similar difficulty and alternate which path goes first. Use the same author where practical. Repeat with a second worker unfamiliar with the helper. Separate first use, including reading and setup, from repeat changes. Run six scripted saves for machine timing. For worker time collect at least three matched changes where practical and show each observation for a small sample. Report a missing control rather than inferring it.
3. **Time the full change.** Start when the worker receives the brief. Stop when the worker has inspected the correct output, the native assertions agree and temporary setup is clean. Include reading, planning, typing, tool dispatch, waiting, inspecting, retries and fixing the wrong thing. Mark unrelated interruptions and overlapping work. Use wall clock for the total. Do not sum overlapping stages.
4. **Count interaction costs.** Record source files opened or reread, changed handwritten lines, command submissions, launches within them, saves, failed attempts, frames generated versus actually viewed and time to the next useful command. Use harness-reported input, cached input, output and image tokens when available. Otherwise label counts unavailable and give text bytes, calls and viewed image dimensions as proxies. Never equate file size with model tokens. A local watch may render many pictures while the worker reads only one sheet.
5. **Split machine time.** Record export, geometry build, upload, draw, readback, sheet, optional encode, Editor launch, refresh, case setup, simulation, capture and teardown. Separate cold and warm medians with ranges. State source and command, resolution, camera, frame count and which stages ran. Keep encoding outside the default comparison. Record one-time helper implementation separately. Estimate break-even uses as implementation time divided by the positive saving per comparable repeat.
6. **Compare like for like.** For each brief show old and new elapsed time, token observations, command count, retries, quality result and old/new ratio. Inspect the same full frame for contacts, silhouette, finish, grit, lighting and shadow. Compare exact cells and trace samples. Missing detail, a skipped failure, different evidence or a missed interaction invalidates a speed claim. Where a workflow loses, simplify the expensive step before adding another abstraction.

| Brief | Matched change and evidence |
|---|---|
| Fit | Change guard offset by a cell, detect a shifted hub, correct it, then drive and refit. Compare the same wheel under the same travel and light. |
| Pose | Change Bobbin’s span from 0.52 to 0.64 m and inspect the same six poses. Check endpoints, cable and cargo alignment. |
| Effects | Move a socket, submerge one of a pair, detach and replace it. Inspect new emissions and sound targets. |
| Site | Change a support, find an obstructed route and recover the alternate path on seed 17. Compare cells and actual traversal. |

The performance goals are advisory under [ADR-0042](../decisions/ADR-0042-advisory-performance-targets.md). Carry the two initial tuning passes across handoffs. Record a miss and keep integrating. If a helper saves no effort on its second real use, keep the working low-level path and remove avoidable complexity.

## 9. Tasks

For the shortest first read, use §§4.1–4.3 for KIT-001, §5.2 for KIT-002 and §8 for KIT-003. Read the common decisions and failure cases before implementing.

Each card is one claim on a topic branch. Start with the smallest failing example. All implementation cards need a short usage example, focused tests, proof of cleanup, a ledger entry and [normal checks](../05-testing.md) for the code touched. Keep the run private unless a result needs human review. For a major visual result select one to three stills. Use one short combined clip only when motion or interaction needs it.

### KIT-001 — Declare a functional study against an existing profile
- **Milestone:** M4
- **Tier:** frontier — transfer and geometry
- **Depends on:** WLD-034
- **Do:** Implement §4 for one wheel, one asymmetric guard and their direct geometry escape hatch. Generate private trial data in the same visit to the recipe as DWM1. Validate without a GPU.
- **Files:** ArtSource/Wasteland/r2/model.py, transfer.py, studio.py, focused Python tests and a small study next to bobbin.py.
- **Acceptance criteria:** One change moves both geometry and socket. The wheel preserves its asymmetric lip. Untagged exports remain compatible. Output is repeatable and a broken edit keeps the previous successful pair identifiable.
- **Tests:** Compare all turns and signed bounds with §4.2. Test duplicate IDs, wrong owner, axis, hub shift, stale digest, identical export and metadata-only change. Run existing transfer tests.

### KIT-002 — Replace the throwaway Unity stage
- **Milestone:** M4
- **Tier:** frontier — Unity lifecycle
- **Depends on:** WLD-034
- **Do:** Implement the single guarded trial entry in §5.2 using plain DWM1. Batch two Bobbin revisions in one graphics session. Document a fresh-checkout invocation and its cleanup.
- **Files:** tools/try, tools/tests, Assets/Game/Tests/PlayMode/App, existing Editor test fixtures and tools guide.
- **Acceptance criteria:** A worker obtains matching native frames for both spans with the same camera. Both wheel centres shift outward by 0.12 m, height stays 0.16 m and cargo stays at 0.82 m. No hand setup, script edits per study, tracked asset changes or leaked input.
- **Tests:** Run DrywakeModelImporterTests with both exports, a graphics PlayMode trial and a subsequent stock boot. Simulate busy lock, missing study, previous output, skipped case, crash and cancellation. Verify owned paths and fresh results.

### KIT-003 — Record the cost of a real authoring change
- **Milestone:** M4
- **Tier:** standard
- **Depends on:** WLD-034
- **Do:** Freeze the four briefs in §8 and collect the first manual baseline while the other two cards proceed. Extend the existing measurement notes. Use a small timing helper only for missing observations.
- **Files:** ArtSource/Wasteland/PREVIZ.md, docs/08-tools.md and focused tool checks if needed.
- **Acceptance criteria:** Another worker can repeat the wheel or Bobbin brief from tracked inputs and distinguish author time, measured machine time, unavailable token data and image review. Document which baseline cases still need an analogue.
- **Tests:** Repeat a cold and warm edit, a deliberate rejection and a recovered edit. Check the timing boundaries against the command log. Do not count an old image or an uninspected result.

### KIT-004 — Inspect occupancy and motion before launching Unity
- **Milestone:** M4
- **Tier:** frontier — geometry and diagnostics
- **Depends on:** KIT-001
- **Do:** Draw the selected fit layers and implement the sampled checks in §5.1. Use explicit proxies, an editable local fixture and one zoom on the worst pair. Keep the text path independent of rendering.
- **Files:** ArtSource/Wasteland/r2/preview.py, local geometry helpers, studies and Python checks.
- **Acceptance criteria:** A guard edit shows a specific clash and clears on correction. Report the moving lip, valid trim overhang, a seat opening and a missing support. Avoid an unconditional game verdict.
- **Tests:** Include mid-stroke contact, both locks, asymmetric turn, left mirror, known good gap, one-cell intrusion, missing snapshot and sample-limit exhaustion. Check that overlays never reach DWM1.

### KIT-005 — Close the loop on a stock Keel
- **Milestone:** M4
- **Tier:** frontier — drive and repair integration
- **Depends on:** KIT-002, KIT-004
- **Do:** Add the stock snapshot and native comparison. Bind the trial visual, exercise workshop refusal and run the staged drive, loss and refit in §§5.1–5.2. Reuse the profile for a second wheel study with no C# edit. Produce the §6 comparison for the known wheel and an unknown role.
- **Files:** PlayMode and EditMode App fixtures, tools/try, wheel study and the shared modeling guide.
- **Acceptance criteria:** Evidence identifies the actual profile, slot, stock versus candidate mesh, hub, travel and changed live identity. Repair restores one visible wheel on the ride. An invalid request changes no live state. An unmodified stock boot still exposes ten packed plans plus Lantern.
- **Tests:** Run DrywakeFittingTests, DrywakeWorkshopTests, DrywakePreviewTests, DrywakeRepairTests and native trial. Verify the wheel-loss turn regression, post-repair contact, rejected seat obstruction and unchanged Art.bytes. Record elapsed work with §8.

### KIT-006 — Pose rigid parts from local pivots
- **Milestone:** M4
- **Tier:** frontier — transforms
- **Depends on:** KIT-005
- **Do:** Implement rest-relative hinge, rotor and slide and the first two-link and span examples from §5.3. Split one Bobbin limb deliberately. Keep the direct pose override.
- **Files:** ArtSource/Wasteland/r2/model.py, mechanics.py, studies/bobbin.py, studies/counterweight.py and pose tests.
- **Acceptance criteria:** The guard follows the arm, only the rim spins, and the carriage slides without moving its tower. Endpoint residuals identify unreachable poses. Editing span updates all dependent anchors.
- **Tests:** Seek in random order, compare rest after repeated loops, mirror an elbow, reverse a limit, collapse a span, reject a cycle or competing writer and check the original resting views.

### KIT-007 — Review six poses from one upload
- **Milestone:** M4
- **Tier:** frontier — Metal rendering
- **Depends on:** KIT-006
- **Do:** Implement §5.4 steps 1–2 in the existing preview host. Preserve still output and provide focused frame inspection. Use the existing encoding path only on request.
- **Files:** ArtSource/Wasteland/r2/metal/draft.mm, draft.metal, preview.py, run.py and check_preview.py.
- **Acceptance criteria:** Counters show a single static geometry upload for six poses. Both shadows and surfaces follow the part. The same study can still export without Metal. No movie or image ingestion on a default watch save.
- **Tests:** Compare selected frames with independently rebuilt poses at fixed camera, including shadow direction, normals, moving cable ends and seam. Verify reset after invalid save, clip duration, upload bytes and warm timings.

### KIT-008 — Replay a real drive in the local renderer
- **Milestone:** M4
- **Tier:** frontier — fixed-tick motion
- **Depends on:** KIT-007
- **Do:** Add bounded test-side contact traces, sample comparison and local playback in §5.4 steps 3–5. Reuse the Keel trial. Keep the playable simulation untouched.
- **Files:** App test fixtures, ArtSource/Wasteland/r2 preview and pose helpers, tools/try.
- **Acceptance criteria:** At named ticks the hub, guard and tyre match native transforms within declared tolerances. The trace includes a compression and a replacement. A replay cannot affect the game.
- **Tests:** Check spin wrap, negative steer, multiple ticks per rendered frame, a missing tick, a repaired slot, stale revision, exact endpoint and the first reported divergent sample.


### KIT-009 — Bind effects and audio to named outlets
- **Milestone:** M4
- **Tier:** frontier — presentation lifetime
- **Depends on:** KIT-006
- **Do:** Stage the air and water outlet fixture in §5.5 with existing presentation paths. Bind its local pose and signal once. Keep the stage adapter small. Report any role that still requires a runtime seam.
- **Files:** Trial helpers, fixtures beside DrywakeExhaustTests, existing exhaust, lake and audio presentation owners where necessary.
- **Acceptance criteria:** A moved outlet changes the origin without another script. One dry and one wet outlet emit appropriate effects. A lost outlet stops new emission and fades audio. A replacement starts cold. Repeat on an existing pack socket.
- **Tests:** Exercise toggle, pause, mixed immersion, active removal, immediate replacement, reset, audio targets and identical simulation with presentation disabled. Inspect one short native transition and listen to the mix.

### KIT-010 — Cut through a site and remove its supported detail
- **Milestone:** M4
- **Tier:** frontier — voxel ownership
- **Depends on:** KIT-008, KIT-009
- **Do:** Build the bridge and pipe example in §5.6 from a compact list of solids, cuts and owners. Resolve both local preview and native bank from it. Use supported cells for the second outlet example.
- **Files:** ArtSource/Wasteland/r2 site helpers, one study, App fixtures near DrywakeRouteTests and DrywakeExpeditionTests, internal Badlands and leak binding if required.
- **Acceptance criteria:** A trace, visible surface and collision agree before and after a real cut. Losing the second support removes only the dependent detail. The pipe follows a source edit and stops on removal. Reset recreates the intact fixture.
- **Tests:** Exercise negative cells, both grid sizes, overlapping ordered cuts, a brick boundary, two supports, repeat cut, native collapse outcome, emission count and sound target. Run DrywakeBreakageTests and DrywakeRockTests.

### KIT-011 — Vary one landscape without disturbing its routes
- **Milestone:** M4
- **Tier:** standard
- **Depends on:** KIT-010
- **Do:** Reuse existing rock, scatter and plant helpers for an opening, rock shelf and anchored cluster around the crossing. Implement independent seeded variation and preserve explicit corridors. Use one short hinge chain if the plant needs motion.
- **Files:** ArtSource/Wasteland/r2/habitat.py, strata.py, studies and focused generation checks.
- **Acceptance criteria:** A seed and controls recreate the same cells, owners and selected poses. Editing the plant population leaves bridge and geology unchanged. A hand-authored cut can override the generator.
- **Tests:** Compare seeds 17 and 18, two identical runs, a reordered unrelated feature and a zero-density case. Verify protected space, anchored roots, removed support and close-up material detail.

### KIT-012 — Diagnose and traverse stacked routes
- **Milestone:** M4
- **Tier:** frontier — locomotion and world queries
- **Depends on:** KIT-010
- **Do:** Implement §5.7 for the upper lane, tunnel and alternate ramp. Apply the same probe format to one existing pack or amphibious route. Keep probe diagnostics separate from actual traversal.
- **Files:** Crossing study, tools/try, route overlays and App fixtures near DrywakeRouteTests.
- **Acceptance criteria:** A one-cell obstruction at the limiting section identifies the correct floor, actor and coordinate. The high and low paths at the same XZ remain distinct. Cut, detour, return and restore all produce the expected result under real controls.
- **Tests:** Exercise a thin obstacle between probes, tight turn, low roof, missing support, route timeout, deliberately blocked lane, moving-frame sample and an exit in both directions. Verify a skipped native drive cannot pass as traversed.

### KIT-013 — Hand the tools to another author
- **Milestone:** M4
- **Tier:** standard
- **Depends on:** KIT-003, KIT-011, KIT-012
- **Do:** Have a different worker repeat the four §8 briefs from a clean checkout using only the shipped instructions. Fix the largest repeated source of friction within the tuning policy. Document actual limits and retire obsolete trial instructions.
- **Files:** ArtSource/Wasteland/PREVIZ.md, docs/08-tools.md, handoff, QA notes and narrowly affected helpers or tests.
- **Acceptance criteria:** A new author can choose a study, make a raw edit, diagnose a bad fit, inspect motion, move an outlet and rerun a cut site. The report separates measured gains, regressions and unknowns. Gameplay requires no authoring install.
- **Tests:** Reproduce the short paths and at least one failed case per brief. Check tracked assets, tests, normal stock boot and an ordinary build without trial data. Check GPU-free export independently. State which hardware and operating systems actually ran.

## 10. Open questions

| Ledger | Decision | Default | Decider |
|---|---|---|---|
| 523 | What takes priority over new content? | **Resolved, 14 December.** Implement the authoring and iteration tools first. Keep the future game proposals separate. | Owner |
| 524 | How much metadata should ship? | None of the trial data. Keep DWM1 and DW02 unchanged. Revisit only with an accepted production contract and a real consumer. | Lead with RIG-001 |
| 525 | How far should warm Unity reuse go? | **Resolved for the trial.** Batch up to three revisions per fitting or static yard trial. KIT-013 groups independent requests with `--then` in one guarded Editor session and shares the frozen backdrop. Refuse an open Editor. | Lead with KIT-002 |

## 11. References and playable evidence

| Start here | Reason to read it |
|---|---|
| [Modeling](../../ArtSource/Wasteland/PREVIZ.md) · [transfer](../../ArtSource/Wasteland/r2/transfer.py) · [import regression](../../Assets/Game/Tests/EditMode/App/DrywakeModelImporterTests.cs) | Existing working commands, axis conversion, stable mesh keys and paired exports. |
| [Bobbin](../../ArtSource/Wasteland/studies/bobbin.py) · [Counterweight](../../ArtSource/Wasteland/studies/counterweight.py) · [Selvage](../../ArtSource/Wasteland/studies/selvage.py) | Independent wheel and guard, rigid links, moving endpoints and anchored flora. These studies remain test subjects. |
| [Fitting](../../Assets/Game/App/Drywake/Fitting.cs) · [dimensions and mounts](../../Assets/Game/App/Drywake/GarageDesigns.cs) · [workshop](../../Assets/Game/App/Drywake/Workshop.cs) · [view](../../Assets/Game/App/Drywake/GarageView.cs) | Existing authority for signed boxes, seat openings, the one-cell travel rule, handedness and movement. |
| [Workshop tests](../../Assets/Game/Tests/EditMode/App/DrywakeWorkshopTests.cs) · [boot and input](../../Assets/Game/Tests/PlayMode/App/DrywakeBootTests.cs) · [route tests](../../Assets/Game/Tests/EditMode/App/DrywakeRouteTests.cs) | Native loss and refit, real action map, layered ground and repair. |
| [Production boundary](SPEC-95-vehicle-construction.md) · [QA](../QA-PLAYGROUND.md) · [proof costs](../08-tools.md#preview-budgets) | Rules that stay with the game, evidence expectations and when to record motion. |

After each pass leave the next worker a command they can run from checkout, the starting state, expected result and exact refusal to trigger. Link the revision, case and measured costs in the ledger. A useful result includes a limitation. Label local rendering, staged Play Mode and ordinary player evidence separately. See the [independent handoff and timings](../../ArtSource/Wasteland/PREVIZ.md#kit-013-handoff-and-timings) and [ledger](../LEDGER.md#log) for functional checks and limits. For new content, start with the [four examples](../../ArtSource/Wasteland/PREVIZ.md#repeat-the-four-trials). Each `--then` group uses one PlayMode test. Keep the per-study receipts and check that each required native leg finished.
