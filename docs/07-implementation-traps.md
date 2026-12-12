# 07 — Drywake implementation traps

**Binding review guide for [Drywake main](decisions/ADR-0129-drywake-main.md).** Check the affected rows before handing off. The numbered notes keep the shared engine references used by specs and tests. Follow the [writer table](01-architecture.md#8-state-ownership-single-writer) and [conventions](02-conventions.md) when adding a path.

## Start with the symptom

| Symptom | First check | Useful EditMode fixture |
|---|---|---|
| A tap vanishes or repeats at a different render rate | Latch the edge across zero-tick frames and consume it after the first tick. Keep axes separate. | `DrywakeAttitudeTests` |
| A bike veers under throttle or spins after backing up | Repeat the same steering duration and speed on flat ground and on the real surface. Inspect support normals, loading, yaw and slip. | `DrywakeHandlingTests` |
| The driver clips a tyre on exit | Check outboard clearance and kick direction on both sides. Inspect the Diver’s body and camera independently. | `DrywakePlaygroundTests`, `DrywakeCameraTests` |
| A ride rolls away or hangs above a cut | Check the driver handoff, loaded supports, terrain revision and wake path. A moving exit must keep momentum. | `DrywakeParkingTests` |
| A truck deck feels stationary | Use the captured point velocity and submit the reaction once. Check after walking off the edge. | `DrywakeCarrierTests`, `DrywakeFreightCircuitTests` |
| A removed wall still blocks passage | Compare the committed mask, exposed faces, query collider and support samples at both sides of the cut. | `DrywakeRockTests`, `DrywakeSurfaceTests` |
| A repaired vehicle loses a custom fitting | Compare live parts, factory parts and the session plan. Restore from the plan and validate the restored footprint. | `DrywakeRepairTests` |
| A warden encounter continues after exit | Check active driver and fitting identity in the encounter tick, then compare state with the view. | `DrywakeWardenTests` |
| A preview says a blocked part fits | Check full rotated bounds, sockets, existing seats, wheel travel and revision at preview and commit. | `DrywakeWorkshopTests`, `DrywakePreviewTests` |

See the [fixtures](../Assets/Game/Tests/EditMode/App) and [testing guide](05-testing.md). A test name indicates where to investigate. Verify that its assertions exercise the actual failure.

## 1. ECS data and memory `[all ECS code]`

| ID | Check |
|---|---|
| T1.1 | Keep jobs, components and blobs unmanaged. Pass indices, hashes or `UnityObjectRef<T>` where appropriate. |
| T1.2 | Set inline buffer capacity to zero for data normally over 128 bytes. A dense cell array belongs outside the chunk. |
| T1.3 | Avoid a unique shared-component value per ride, brick or renderer. It fragments chunks. |
| T1.4 | Batch structural changes. Use enableable state for frequent toggles and the designated ECB for deferred changes. |
| T1.5 | Sort keys explicitly. A hash table is a lookup structure. Its traversal order must never decide a split, contact, request winner or checksum. |
| T1.6 | Maintain `LinkedEntityGroup` membership on spawn, split and destruction where a grid owns children. Include the root. |
| T1.7 | Read blob roots and nested arrays by `ref`. Copying structs with relative offsets can invalidate their references. |

## 2. Jobs, dependencies and determinism `[Voxel, Simulation, Galaxy]`

| ID | Check |
|---|---|
| T2.1 | Chain every scheduled handle through `state.Dependency` or the explicit resource owner. Dependencies hidden behind pointers need guards. |
| T2.2 | Avoid forced completions in shared fixed-step systems, including implicit query copies. Keep the private session’s synchronous commit local. |
| T2.3 | Cross-frame jobs read owned immutable snapshots. Include the neighbouring cells required for meshing. Recheck generation and revision before apply. |
| T2.4 | Parallel simulation producers use ordered streams. An unordered queue is appropriate only for notifications and presentation that cannot alter state. |
| T2.5 | Use `ChunkIndexInQuery` or `unfilteredChunkIndex` for parallel ECB sort keys. A thread number changes with scheduling. |
| T2.6 | Parallel lookup writes require a documented proof that indices cannot write the same entity. Otherwise serialize the writes. |
| T2.7 | Use the current root transform and local offset during a tick. `LocalToWorld` and interpolated view transforms may still describe the last frame. |
| T2.8 | Count gameplay time in ticks. Preserve the accumulator fraction and six-tick cap. Exercise equivalent input at several render cadences. |
| T2.9 | Update cached component and buffer lookups and type handles before use on every update. |
| T2.10 | `Temp` needs a Unity allocation scope. Use short-lived `TempJob` scratch or owned persistent snapshots on managed worker threads. Dispose on failure too. |
| T2.11 | Avoid nested native containers in jobs. Hash declared fields only. Padding bytes have no defined value. |
| T2.12 | Create required singletons before taking a world baseline. Lazy first-use entities can look like leaks or disappear during a reset. |
| T2.13 | `Dispose(handle)` schedules another job. Retain that job’s handle through reuse and shutdown. |
| T2.14 | Use Burst-compatible typed component and fixed-string overloads. Check the full log for delayed Burst diagnostics. |
| T2.15 | Exercise teardown after real ticks, including while paused. Complete pending readers and let package cleanup release its own state. Dispose the private `GroundSession` world on scene teardown. |

## 3. Rendering `[Voxel/REN, Presentation, Art]`

- **T3.1–T3.2** Keep the shared brick geometry pool and stable registrations. Retire replaced ranges after the protected frames. Avoid per-brick `RenderMeshArray` instances and repeated mesh registration.
- **T3.3–T3.4** Use packed brick vertices and shared materials. Do not clone a material to vary paint. Keep GPU buffers and temporary meshes under an explicit owner.
- **T3.5** Cull faces against neighbouring bricks. Dirty both sides of a changed boundary. Inspect an opened wall from outside and inside.
- Place the final lens before building camera-facing exhaust. Test ignition, release and a quick second burst from behind and at an angle. Verify that a paused frame, a missing nozzle and a reduced-motion camera do not change thrust.

## 4. Physics `[Voxel/PHY, Simulation]`

- **T4.1** Apply forces through the motion owner and pushes through the impulse path. Apply gravity once. Convert angular velocity into the body’s principal axes at the ECS boundary and back on readback.
- **T4.2** Shared collider blobs retire through `DeferredDisposalSystem` after frame and tick fences. Private `VoxelShape` blobs are synchronous query data. Release them after the last query, including partially constructed children.
- **T4.3** Shared grids rebuild changed brick colliders and reassemble from cached children. A small ride refit updates both its full and hull-only shapes, mass and actual support mounts before the next sample.
- **T4.4–T4.6** Use named `PhysicsLayers` and the right query owner. A private collider query produces a contact result directly. Shared ECS event consumers require collision event response and the correct physics world and tick.
- A support miss means air. Check the probe origin, downward range and exposed surface. Never recover missing support from uncut height. A deck can move under a stationary tyre. A cut or collision must wake an affected parked machine.

## 5. Floating origin and coordinates `[Galaxy, Presentation]`

- **T5.1** Keep the valley in a single metric frame. Move bodies through the solver or recovery path. Interpolation writes only to the view.
- **T5.2** For cell queries transform to grid-local space, divide by that grid’s cell size, then floor. Truncation maps the first negative cell to zero. Reflect both bounds of exported fittings and test non-square rotations. Use stable grid identity and local coordinates for edits.

## 6. Managed code, UI and domain reload

- **T6.1** Test repeated Play entries with domain reload off. Reset unavoidable static state. Check actions, cursor, old world references, native memory and scene object lifetime.
- **T6.2–T6.3** Reuse UI elements. Format text when its value changes. Keep input and navigation under the player’s control. A ghost, lens or HUD refresh cannot commit a fitting or take a seat.
- **T6.4–T6.5** Unsubscribe at the end of the subscriber’s lifetime. Drive one-shot consequences from an accepted action or state transition. Polling a held key every rendered frame can trigger duplicates.

## 7. Saves and content `[Persistence, Data, Editor]`

- **T7.1–T7.2** Ground edits last for one session. Keep shared persistence contracts intact. Store stable identities and versioned data wherever persistence applies. Entity handles, runtime indices and scene names are unsuitable save keys.
- **T7.3–T7.4** Capture owned snapshots before asynchronous work. Validate library version, catalogue entries and asset references early. A missing Git LFS payload can leave a text pointer in place of `Art.bytes`. Check the checkout before regenerating art.
- Test ordinary edits and impact loss separately. Keep factory openings and the intended sight line through Trestle. Test occupied body clearance even for open parts. Reject stale revisions and blocked repairs without partially changing the assembly.

## 8. Tests that lie `[Tests]`

- **T8.1** Leave safety and leak checks enabled in correctness runs. Inspect the process exit, test report and full log.
- **T8.2** Replay from fresh state. Confirm that the relevant machine actually moved, the intended material supported it or the cut removed a cell. Compare equivalent per-tick inputs. A pair of unchanged worlds can produce identical hashes.
- **T8.3** Bound simulations by ticks. Guard external jobs against errors, stalls and deadlines. A staged camera proves the pictured view. An input route proves only the behaviour it exercised. Neither establishes human handling preference or measured FPS.

## Review checklist (copy into your PR / ledger note)

- Which state changed, who owns it and what survives exit, damage, repair or reset?
- Which test reproduces the failure and which control case protects the adjacent behaviour?
- Did a second run start cleanly, including after a pause or failed operation?
- Which build, route, input, camera and logs support the result? What was staged, unmeasured or left for a person to judge?
