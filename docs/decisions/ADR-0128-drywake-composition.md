# ADR-0128 — A single scene and a local ground world

Accepted for the WLD branch by the implementation lead, 2026-12-12. Follows Frank’s ground-only direction in [ADR-0127](ADR-0127-drywake-playground.md). Main retains SPEC-01.

## Boot and lifetime

ProjectSetup and EditorBuildSettings register one tracked Drywake scene. The Editor Play start scene and Mac player use that exact asset. Keep the procedural mesh library in LFS with stable scene references. Only deliberate art rebuilds require Blender. Remove the ship Resources prefab, ship startup callback and the legacy converter graph. Retire dead application consumers in groups after the ground replacement runs. Remove references to retired assemblies only from their former consumers. Keep existing permitted dependency directions, the domain reload setting, project guards and the automatic bootstrap disable define.

## Writers

* DrywakePlayer owns input sampling, an accumulator and presentation lifetime. A scene owns a local Entities World with a Solo SimRole. No network session or automatic space system group runs. The pilot authority orders seat requests and owns occupancy. Only a validated driver supplies controls.
* DriveSuspension computes support forces at fitted devices. The simulation owns integration around the centre of mass at 60 Hz. Inter-body contacts use point impulses. Apply gravity once. Commit poses, velocities and fitting changes under stable grid identities before presentation. The rendering path may interpolate the two latest poses.
* These are small editable grids in an isolated world. VoxelShape uses the existing BrickMaskBits, BrickColliderBuilder, GridColliderAssembler, MassAccumulator and GridMassMath. Own and release blobs synchronously after the last query. Install changes before another sample. Do not register a second writer on a ship PhysicsWorld or send ground cuts to a ship-only death system. The site owns environment edits. Rig edits invalidate affected supports, mass, seat IDs and query shapes together. Preserve Game.Net, replica fixtures and the shared grid contracts untouched. Ground replication on a live connection remains future work.
* Game.Input may expose internal bindings to Game.App. There is no new public engine API or wire type. Use monotonic per-instance fitting IDs and reject requests against old revisions. A local tick and actor order provide a testable path for future host authority.

## Consequences

The application and scene change are deliberately branch-local. The old game, legacy migration tools and their fixtures can be recovered from a68885ec. A clean checkout requires Git LFS. A playable build alone cannot demonstrate improved Editor performance.
