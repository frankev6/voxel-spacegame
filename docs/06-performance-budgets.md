# 06 — Drywake performance budgets

**Binding measurement policy on [Drywake main](decisions/ADR-0129-drywake-main.md), advisory numbers.** [ADR-0042](decisions/ADR-0042-advisory-performance-targets.md) applies even where an older spec or fixture calls a target a gate. Record a missed target and continue functional work. Crashes, out-of-memory failures, leaks, invalid access, input loss, incorrect simulation and broken determinism still need fixes.

## Initial optimization limit

Build and connect the feature first. Profile the integrated game before tuning. **At most two initial optimization passes per feature or system** across contributors, branches and handoffs. Zero is fine when no problem has been demonstrated.

One pass means a bounded change based on evidence, a repeat measurement and a keep or revert decision. Troubleshooting a benchmark solely to reach a number counts toward the same limit. Record the baseline, result or reason unavailable, pass count and remaining concern in the [ledger](LEDGER.md). Keep assertions intact. Further optimization needs a demonstrated integrated bottleneck or an explicit owner request.

## Reference machine and settings

Use the owner’s Apple Silicon Mac and native Metal player for player experience. The comparison baseline is a 1920 × 1080 window, default quality and Burst enabled. Record actual hardware, OS, Unity version, commit, resolution, quality, sync or frame cap, build type, profiler connection and safety settings. Keep safety checks on for functional tests. Identify any performance run with checks disabled.

Hold route, vehicle, starting damage, lighting, view and input sequence constant. After at least 60 warm-up frames collect at least 300 rendered frames per comparison. Report median and p95 frame times, the longest hitch and where it happened. For average FPS divide total frames by elapsed seconds. State whether CPU, render thread, GPU, memory or allocation counters were unavailable.

## Frame budget (whole game)

Aim for smooth 60 FPS, about 16.7 ms per displayed frame, with no managed allocation in steady gameplay. `DrywakePlayer` requests 90 FPS. The simulation steps at 60 Hz and accepts at most six ticks in an interactive frame. These are three different quantities. A fixed-step replay, a simulated render rate or a 30 FPS movie cannot establish actual frame rate.

| Exercise | Useful observations |
|---|---|
| Spawn above the Switchyard, look across all ten rides, board Keel | Time to control, first-use hitches, main thread, visible geometry and residency |
| Boost Vandal across the approach and land | Frame pacing, effect and shadow cost, CPU and GPU times, missed input |
| Cross the Floodline in Undertow and return | Terrain and vegetation updates, water, spray, memory after leaving the area |
| Cut the hall or tunnel, change a fitting and repair a ride | Worst edit frame, rebuild cost, collision freshness, retained blobs and meshes |
| Reset and repeat | Native resources, managed allocations and any sustained growth |

Measure the ordinary player separately from screenshot readback, PNG encoding, accelerated lighting studies and test instrumentation. See the [playground record](design/wasteland/playground/README.md) for the scope and limits of existing comparisons.

## Temporary integrity work bound

The former 16,384-cell staged flood limit is historical. [IntegrityReviewTests](../Assets/Game/Tests/EditMode/Voxel/Damage/IntegrityReviewTests.cs) checks that the shared hybrid traversal works even with a smaller legacy cap. Ground edits use `VoxelBank.Collapse` and the fitting support checks. Measure the affected work and verify that detached pieces lose support.

## Voxel gates (SPEC-10/11/12)

Shared engine fixtures still provide useful comparisons. Reference targets include 60 µs to remesh one dirty brick, 150 µs for its collider, 8 ms per frame for a large voxel burst and 40 MB for the million-cell fixture. These measure the stated fixtures. Report cell counts, visible faces, dirty neighbours and peak bytes when changing storage. Recheck the actual ground edit separately.

## Iteration gates (developer experience)

Measure cold import, warm compilation, entering Play, player build, application launch and first controllable frame separately. Keep the same caches, machine and build options for before and after claims. The `DRYWAKE READY` log marks startup initialization. Verify input response separately. Tracked file counts or a smaller bundle alone cannot establish faster startup.

Historical guideposts are 1 s to enter Play without domain reload, 10 s for a no-change compile with an open Editor and 60 s for EditMode. Distinguish a focused run from a broad suite. Follow [testing](05-testing.md) and [tools](08-tools.md) for guarded background runs. Profile expensive paths with `ProfilerCategory.Scripts` and `Type.Step` markers.
