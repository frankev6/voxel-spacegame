# 01 — Drywake architecture

**Binding on `main` under [ADR-0129](decisions/ADR-0129-drywake-main.md).** [SPEC-94](specs/SPEC-94-wasteland.md) describes play. [ADR-0128](decisions/ADR-0128-drywake-composition.md) defines how the ground game uses the shared engine. Start at [DrywakePlayer](../Assets/Game/App/Drywake/DrywakePlayer.cs) for a frame or [Valley](../Assets/Game/App/Drywake/Valley.cs) for a tick without a camera.

## 1. The rules (memorize these)

- One fixed 60 Hz simulation owns the valley. One Diver can drive one machine at a time. A seat, camera target or UI selection alone grants no control.
- Give each piece of mutable state one owner (§8). Send requests to that owner. Keep rendering, audio, UI and input sampling outside the solver.
- Store cell occupancy in bricks. A cell gets neither an entity nor a GameObject. Use stable identities, deterministic input order and explicit revisions for edits.
- Keep dependencies pointing down (§3). Changes to assembly references, packages, shared types, public APIs or writers need an accepted ADR.

## 2. Technical shape of the game

Unity 6000.6.5f1, URP 17.6, Entities, Unity Physics and Entities Graphics 6.6. The reference player runs on Apple Silicon macOS. The [Windows x64 playtest](WINDOWS.md) uses the same keyboard and mouse controls. UI Toolkit draws the HUD. Editor Play and the player use the same [Drywake scene](../Assets/Game/Scenes/Drywake.unity).

The playable world is local and solo. C# owns the ground simulation. It uses Unity Physics queries, mass properties and impulses with a private Entities world. There is no second PhysX vehicle solver. The shared voxel, save and transport modules remain available to their consumers and tests. The playground has no cross-session restore or live replication.

## 3. Modules and assemblies

Use `Assets/Game/<Module>`. The table lists the current runtime game references, omitting the `Game.` prefix. Keep `autoReferenced` false. [AssemblyRulesTests](../Assets/Game/Tests/EditMode/Project/AssemblyRulesTests.cs) checks the permitted directions. Its historical entries do not install additional modules.

| Assembly | Game references | Responsibility |
|---|---|---|
| Core | None | Identity, time, hashing, logging, shared contracts |
| Data | Core | Definitions, event channels and tables |
| Input | Core | Device access and actions |
| Persistence | Core, Data | Shared storage and codecs |
| Voxel | Core, Data | Bricks, masks, mass, colliders, damage and rendering |
| Simulation | Core, Data, Voxel | Shared simulation types and systems |
| Galaxy | Core, Data, Voxel, Simulation | Retained dependencies of the shared engine and replica path |
| Net | Core, Data, Voxel, Simulation, Galaxy | Transport and translation of replication data |
| Presentation | Core, Data, Input, Voxel, Simulation, Galaxy | Shared presentation code |
| App | All runtime modules above | Scene composition and the ground game in `Game.App.Drywake` |

`Game.Editor` and `Game.Tests.*` may depend on runtime code. Keep editor and test dependencies out of the player.

### 3.1 Third-party and Unity packages per module

The checked-in [manifest](../Packages/manifest.json), lock file and each `.asmdef` define package access. Keep device reads in Input. Net owns transport. App assembles the pieces. A package available elsewhere in the project is not automatically available to a module.

### 3.2 Content definitions and the logic vocabulary live in `Game.Data`

Shared definitions, IDs and typed block data belong in Data and Core. The ground scene references a versioned mesh and plan library (`Art.bytes`) read by `ModelLibrary`. Play uses the checked-in LFS asset directly. Rebuild it only for an intentional content change. Factory plans stay immutable.

### 3.3 How a lower module talks to a higher one

Use a request, event or interface in a permitted shared assembly. Wire concrete dependencies in App. For example, a ground query implements `IGroundWorld` locally and calls Voxel helpers. Voxel has no dependency on the valley or HUD.

## 4. Runtime topology

### 4.1 Scenes

`DrywakePlayer.Start` creates the lens and light, reads the plans, constructs the valley, then connects the views, effects, UI document, input and audio. A confirmed reset reloads scene 0. Keep the tracked scene, its asset references and its build registration together.

### 4.2 Services (managed side)

`Valley` owns the sand, editable terrain and structures, suit shape, rides, local session, simulation and optional warden encounter. Each `MotorPool` represents **one** machine. `DriveSimulation` resolves the Diver and all machines, including unattended ones. Scene teardown disposes owned resources, including the private world, blobs, meshes and actions. Do not depend on domain reload.

### 4.3 ECS world

[GroundSession](../Assets/Game/App/Drywake/GroundSession.cs) creates a local `World`, `SimRoleKind.Solo`, `GameplayActive` and `SimClock`. It installs `DamageStreamsSystem` and `ImpulseApplySystem` and registers one entity per ride. Keep automatic ECS bootstrap disabled. Adding a system to a shared update group does not schedule it here.

## 5. Frame pipeline (system groups and ordering)

1. `DrywakePlayer.Update` samples `PlaygroundActions`. Pause and recovery menus gate the tick loop. Latch discrete actions until a tick consumes them. Keep axes and held controls available for every tick.
2. Before stepping `Valley`, submit any pending workshop operation once. `DriveSimulation.Step` begins the next tick, saves prior poses and resolves recovery or seat interaction before driving.
3. Capture moving supports. Wake affected rides. For each awake body, sample its actual fittings, apply suspension, traction, thrust and gravity, integrate around the centre of mass and resolve world contacts. Only the continuing driver supplies controls.
4. Resolve pair contacts. `GroundSession.Commit` publishes transform, mass and velocity, applies queued point impulses and returns the resulting velocities. [WardenFlight.Step](../Assets/Game/App/Drywake/WardenFlight.cs) updates the optional encounter against the committed bodies. Then force an exit if the occupied fitting disappeared. Move the Diver or follow the seat at its point velocity.
5. `Valley.Step` finishes cuts, exploration and detached chunks. Consume input edges. Repeat for remaining ticks.
6. `Present` interpolates poses, places the camera and any study lens, then updates the HUD, audio, environment, effects and preview. [WardenView](../Assets/Game/App/Drywake/WardenView.cs) draws the patrol and its effects. Camera-facing effects use the final lens.

### 5.1 Timing rules

[SimTime](../Assets/Game/Core/SimTime.cs) sets 60 ticks/s and at most six ticks per interactive frame. Accumulate in double-precision ticks and carry the fraction into presentation. A zero-tick frame must retain its input edges. Elapsed render time controls scheduling and visuals only. Reproduce gameplay with the same machine, build, state and per-tick input. This is not a cross-platform lockstep guarantee.

In shared ECS worlds, declare group and order explicitly. Use `GameInitGroup` for initialization and the pre/post physics groups for fixed-step work. Record structural changes for `GameplayEndCommandBufferSystem`. Keep `VoxelRebuildGroup` and `PresentationBridgeGroup` work out of simulation authority. Jobs spanning frames read owned snapshots and discard stale results.

## 6. Shared contracts

The types below retain their existing definitions. Ground adapters are internal to App. Changing a public layout, identity scheme or wire format requires an ADR and compatible readers.

| Contract | Meaning |
|---|---|
| Core | `PersistentId` identifies a runtime instance. `ContentId` and `ContentHash` identify definitions. `SimClock` holds simulation time. Keep save keys and versions stable. |
| Data | `BlockIndex` is local to a catalogue, with 0 for air. Preserve the 24 proper cube rotations and append-only module and producer IDs. Use `SimEventChannel<T>` with explicit producer and sequence order. |
| Voxel | Shared `Cell` occupies four bytes. `Ref` selects palette or instance, with zero for air. HP and flags travel with it. `VoxelStructure`, `VoxelGrid`, `Brick`, `BlockInstance` and `BrickMaskBits` retain their shared layouts. |
| Ground | `DriveInput` carries levels and edges. `SeatRequest` includes tick, actor, sequence, grid, revision and seat ID. `Placement` is a preview for later validation. `IGroundWorld.Sample` returns a `GroundHit` or false for no support. |
| Replication | Preserve the existing role, snapshot and replica contracts. Net can translate validated state and decisions. Shared appliers own the consequences. See [NetWriterRulesTests](../Assets/Game/Tests/EditMode/Net/NetWriterRulesTests.cs). |

## 7. Key flows

- **Board and exit.** Validate the seat and current revision. Order competing requests by actor then sequence. Passenger seats carry the Diver. A stopped driver exiting on supported ground below 50° can park. Exiting at speed leaves momentum in the machine.
- **Build and break.** `Valley.Pick` computes the candidate. `Valley.Edit` validates it against the current world. A committed fitting change updates the live assembly and session repair plan. Impact loss affects the live assembly. Refit the body, supports and query shapes together.
- **Cut.** `Badlands` materializes the affected sand volume where needed. `VoxelBank` updates occupancy, connectivity and exposed surfaces. Refresh queries and invalidate stale support. A hole must affect the next probe.
- **Recover.** Righting preserves damage. Repair uses the occupied or last boarded or edited machine’s session plan and checks space for the restored shape. Resetting the playground discards session edits.

## 8. State ownership (single writer)

| State | Owner and write boundary |
|---|---|
| Input, accumulator, pause and capture selection | `DrywakePlayer` using `Game.Input` |
| Tick, active ride, seat, last ride, pilot pose and pack | `DriveSimulation` including its Diver and recovery code |
| Body pose and motion | Ground simulation via `DriveSuspension` and contact resolution. `GroundSession` is the single ECS bridge for committed motion. Post point impulses through `Push`. |
| Fittings, repair plan, revision, mass and query shapes | `MotorPool` through validated edits, damage, restore and refit |
| World occupancy and support revision | `Badlands` via `Sand` and `VoxelBank`. `DeckSurface` samples captured ride supports and submits reactions. |
| Warden encounter | `Valley.Patrol` owns a `WardenFlight`. Its fixed step advances the encounter and routes damage through the affected ride. `WardenView` reads those results. |
| Camera, models, lights, effects and audio | Presentation reads committed state. Pose interpolation never writes back to the solver. |
| Shared grid cells and functional HP | Authoritative resolution or exact replica application through the shared cell writer. Other features post requests. Spawn, split and the resolving owner invalidate changed bricks. |
| Shared ECS derived state | `BrickMeshApplySystem` owns applied mesh ranges, `ColliderSwapSystem` installed colliders, `GridMassUpdateSystem` mass and `GridLodSystem` dormancy. Post impulses to the shared channel. Preserve replica and initialization boundaries. |

## 9. Coordinate frames and the floating origin

The valley uses local metres, Y up, +Z forward. Use quaternions for orientation, degrees for view yaw and pitch, radians/s for angular velocity. ECS angular velocity is expressed in principal inertia axes. `GroundSession` converts to and from world space. Point velocity includes the angular term about the mass centre. The valley has no floating-origin pass.

Rig and construction cells span 0.25 m. Stone and excavated sand use 0.5 m. A brick has 16³ cells. Floor negative coordinates before splitting them into brick and local indices. Fitting bounds include `Min` and exclude `Min + Size`. [Fitting.Read](../Assets/Game/App/Drywake/Fitting.cs) converts authoring coordinates, including the reflected extent.

## 10. Spec map and area codes

| Area | Relevant reference |
|---|---|
| KIT | [SPEC-82 · Internal authoring tools and Unity trials](specs/SPEC-82-authoring-tools.md) · no change to runtime ownership |
| WLD | [SPEC-94 · Ground game and acceptance](specs/SPEC-94-wasteland.md) |
| CORE, INP, DATA, PERS | [Clock and identity](specs/SPEC-02-core-utilities.md), [input](specs/SPEC-03-input.md), [definitions](specs/SPEC-04-content-and-blocks.md), [storage](specs/SPEC-05-persistence.md) |
| VOX, REN, PHY, DMG | [Grid](specs/SPEC-10-voxel-data-model.md), [rendering](specs/SPEC-11-voxel-rendering.md), [physics](specs/SPEC-12-voxel-physics.md), [damage](specs/SPEC-13-damage-destruction.md) |
| NET, TST | [Replication](specs/SPEC-90-coop-prototype.md), [shared test fixtures](specs/SPEC-71-testing-perf-gates.md) |

[Post-MVP specification map](POST-MVP.md#implementation-map) lists the proposed RIG, DVR, DUO, HAUL, HOME, KEEP, WILD, CIV, RAID, PROG, UXD and optional MATE tracks. Their writer changes and new formats are pending design decisions. The current tables remain binding until amended by an accepted ADR.

Read shared references for retained contracts. Use [ADR-0129](decisions/ADR-0129-drywake-main.md) and the ground composition above for what actually runs and the [ledger](LEDGER.md) for current work.

## 11. Scalability rules (binding)

- Keep derived data incremental. Update dirty bricks and affected neighbours. Queue unbounded work with explicit priorities and budgets. Shared compounds reuse unaffected brick colliders. The small private rig shapes are rebuilt synchronously on refit.
- Batch structural work. Use Burst jobs for hot paths over 100 entities. Keep large buffers outside chunks and shared-component cardinality low.
- Shared brick rendering uses packed vertices, pooled ranges, bounded uploads and deferred retirement under [ADR-0032](decisions/ADR-0032-pooled-brick-renderer.md). Give each resource a lifetime owner. Never retire a collider or range while a reader still uses it.
- State per-item and total memory costs for storage changes. Profile expensive work before and after tuning. [Performance policy](06-performance-budgets.md) distinguishes advisory numbers from correctness and lifetime requirements.
