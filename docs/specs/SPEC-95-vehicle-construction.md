# SPEC-95 — Build a ride from the ground up

| | |
|---|---|
| **Status** | Proposed after the accepted solo MVP. All RIG behaviour and numbers below are implementation targets. |
| **Area code** | RIG |
| **Module(s)** | Game.App in `Assets/Game/App/Drywake`, Game.Input, existing Data, Core, Voxel and Persistence services |
| **Depends on specs** | [SPEC-94](SPEC-94-wasteland.md) for the live workshop, seats and solver. SPEC-02, SPEC-04, SPEC-05 and SPEC-10–13 for retained engine contracts. |
| **Depended on by** | [SPEC-06 world saves](SPEC-06-world-saves.md), [SPEC-96 ground co-op](SPEC-96-ground-coop.md), [SPEC-97 physical salvage](SPEC-97-physical-salvage.md) |
| **Milestone** | M4 |

Read [architecture §§5–8](../01-architecture.md), [conventions](../02-conventions.md), [glossary](../03-glossary.md) and [ADR-0128](../decisions/ADR-0128-drywake-composition.md). The accepted [solo game](SPEC-94-wasteland.md) remains playable throughout.

## 1. Purpose

Walk to an empty pad at the Switchyard. Lay down six cast plates, hang the wheels outboard, bolt on a seat and power the hubs. Drive the sleepers, listen for the suspension hitting its stops, come back and move the load. After the next landing, see exactly which bracket gave way and decide whether to reinforce it or keep the speed. Save the design so a friend can build their own copy from the parts they have.

## 2. Scope

**Today at `b2d18872`.** [ModelLibrary](../../Assets/Game/App/Drywake/ModelLibrary.cs) reads DW02 meshes and ten immutable plans. [MotorPool](../../Assets/Game/App/Drywake/MotorPool.cs) uses `design + 2` as its grid ID and generates new fitting IDs on restore. [Workshop](../../Assets/Game/App/Drywake/Workshop.cs) validates fit, guards access, snaps missing sockets, splits by connected mass and maintains repair intent. [GarageDesigns](../../Assets/Game/App/Drywake/GarageDesigns.cs) infers a chair’s role from X and assigns steering from Z and design. [DriveSuspension](../../Assets/Game/App/Drywake/DriveSuspension.cs) captures reference loads at first refit. Those assumptions explain why making an eleventh entry in the factory array would fail for player builds.

**Deliver here.** An empty grid, mixed-kit structures, working modules, quick edits, assembly inspection, structural failure, recovery, local design files, a detailed editor and a repeatable road test. Playground parts stay free. Leave all ten machines on their pitches. A custom build joins the same world.

**Elsewhere.** SPEC-06 owns restoring that world. SPEC-96 owns other players, authority and transfer. SPEC-97 owns Expedition stock, availability, costs, cargo, dismantling and salvage. This spec provides physical effects and a validated change proposal. Solo delivery requires none of those services. Keep the existing patrol optional. No fleet management, remote spawning from a list, public design exchange or pack construction in RIG.

## 3. Decisions

1. **One physical ride per driver.** Start on foot. Finish construction on foot. Approach a real seat and press F. An editor selection, a file or a passenger seat grants no control.
2. **One set of placement rules.** Feed the same oriented geometry to preview, validation, deployment, repair, collision and inspection. Show the part that will actually be installed. The editor can retain an unfinished drawing.
3. **Separate intent from possession.** Copying a drawing gives geometry and settings. Materializing it consumes actual available items in Expedition. Pulling a fitting changes repair intent. An impact changes live condition. Neither rewrites a saved drawing.
4. **Protect stock tuning.** Preserve factory identities, legacy seat roles, input, fitted reserves and force curves for stock machines. Explicitly distinguish the custom solver parameters below. A copied layout uses custom rules and reports any required conversions before launch.
5. **Use the existing 60 Hz solver.** Everything from a one-cell bracket to a loaded rack contributes to inertia. Every wheel, pad and nozzle acts at its actual location. A cosmetic change cannot drive, support or repair a ride.

## 4. Data model

### 4.1 Identity and lifetime

Proposed internal records in App. Types describe fields, independently of packing. Lists crossing a validation or file boundary are immutable snapshots. Use existing Core IDs and the accepted catalogue conventions. §6 governs any contract changes.

| Record | Fields and constraints |
|---|---|
| Definition v1 | `ContentId key`, `ushort version`, bake key, `int3 size`, occupancy and clearance masks, connectable faces, legal rotation mask, mass, HP, device ratings, socket poses, paint channels. Resolve before constructing a fitting. |
| Layout v1 | `uint nextSlot`, optional primary finish key, ordered array of slots. Local document adds `ulong documentId`, `uint revision`, UTF-8 display name and catalogue fingerprint. A repair plan owns its own layout snapshot. |
| Slot | `uint slotId`, definition key and version, `int3 min`, `byte rotation`, swatch key, `byte role`, `bool driven`, `sbyte steerPercent`, `byte spring`, `bool enabled`. Zero unused fields. Derive size and axes from the definition. |
| Live binding | Grid `PersistentId`, slot ID, monotonic `uint Fitting.Id`, HP, wear seed, device state. Only in Expedition bind to the unique `(WorldId, ItemId)` at its installed location. MotorPool owns installed condition. Transfer condition once on removal. |
| Live systems | Per storage module store charge in watt-ticks. Per drive store thermal load, trip flag, boost reserves, pulse ticks, held gates and cooldowns. Retain contact state by surviving installation and unchanged mount geometry. MotorPool owns installed device state. Revision protects layout and condition changes. Time-varying telemetry carries its sample tick separately. |

Slots start at 1. A move retains its slot. A copy or replacement gets a fresh one. Deletion never recycles a number. Applying a different document creates an explicit source-to-target slot map. Match unchanged records by definition, pose and settings before allocating new slots. Identical slots in different drawings carry no authority over each other. A repaired missing fitting gets a fresh live ID. A surviving installation keeps its ID and condition through unrelated edits.

Allocate new grids from the world’s durable ID allocator, reserving existing identities. Keep the high-water marks for grids, slots and live installations over save/load. Refuse overflow. A new session epoch invalidates old commands. A document ID belongs exclusively to the local library. Repeatedly building one file must yield distinct grids, installations and, in Expedition, distinct physical inputs.

### 4.2 Compatibility and the parts drawer

Use 0.25 m cells. X right, Y up, +Z nose. Bounds include Min and exclude Min + Size. Floor before splitting negative positions into 16³ bricks. Convert the Z-up recipe’s minimum cell to Unity as `(x,z,-y-depth)` once. Preserve the proper cube rotation table. Convert current quarter turns through their actual basis. Serialize stable category-prefixed IDs such as `block_foundry_tile`. Freeze an explicit mapping for every DW02 type and paint key. Never infer identity from drawer order.

| Group | Starting definitions in local X × Y × Z cells | Behaviour |
|---|---|---|
| Foundry 0–5 | 1³, 2×1×2, 3×1×2, 2×2×4, 1×3×2, 4×1×4 | 2.72 kg/cell, 68 HP/fitting. Cast plates, beams and uprights. |
| Trestle 9–14 | 1³, 2×1×2, 3×1×2, 2×2×6, 1×4×1, 4×1×4 | 1.02 kg/cell, 26 HP/fitting. Open braces. Reserve the whole envelope. |
| Seats 7, 23 | Chair 3×6×3, saddle 2×2×3 | Use authored pelvis, grip, eye and approach sockets. Assign driver or passenger explicitly. |
| Wheels 6, 15, 16, 25 | Standard 2×6×6, flotation 3×7×7, blade 2×4×4, bogie 6×16×16 | Independent motor, brake, hub and adjustable suspension on each. Keep tyre-specific width, radius and terrain response. |
| Propulsion 8, 17, 18 | Jet 2×2×3, Jump jet 3×4×3, Sprint 2×2×4 | Forward, vertical pulse and light forward boost. Direction follows the installed socket. |
| Pad 24 | 6×2×6, 44 kg, 71 HP | One working unit assists an axle. Four can carry a light skiff. |
| Existing fittings 19–22 | Preserve published dimensions and models | Existing optional fittings keep SPEC-94 ownership and behaviour. A locker shell carries no implicit contents. |
| Dynamo, storage cell, cooler | 4×2×3 at 66 kg/85 HP, 2×2×2 at 24 kg/48 HP, 4×1×2 at 18 kg/36 HP | Generate, buffer and reject heat per §5.4. |
| Rack, work lamp | 6×1×6 at 8 kg/50 HP, 2×1×1 at 2 kg/18 HP | Reserve 6×2×6 above for up to 80 kg of secured cargo. Lamp uses 1 kW and shows a real pool at night. |

Keep existing functional masses and strengths from `GarageDesigns`. Append new definitions with validated mesh, tint, sockets and icon. Structural parts support all proper rotations. Seats and pads remain upright, wheels parallel to the chassis, jump jets pointing up. Allow yaw turns on the other devices. Reject unsupported rotations before drawing a valid ghost. Check the bake, reader and old plans together. Preserve intentional factory exceptions only for exact original pairs on their origin ride.

## 5. Systems, services and flow

### 5.1 From the first plate to a running machine

At a marked flat service pad, use B on foot and choose **New build**. Show a forward arrow aimed at the exit, a metric grid, and the first cast tile at working height. Move the ghost to the desired corner and click. Only the first structural fitting may float in an empty drawing. A temporary stand holds the preview. It never supports the Diver or a moving body. Continue building from eye level. Allow stepping away, walking under the preview and resuming. Escape backs out one level and preserves the draft.

```mermaid
flowchart LR
    A[Inputs] --> B[Local draft]
    B --> C[Validate complete candidate]
    C --> D[Show conflicts and changes]
    D --> E[Confirm once]
    E --> F[Authoritative tick recheck]
    F -->|Rejected| D
    F -->|Accepted| G[Publish ride and bindings]
    G --> H[Walk up and board]
```

**Placement.** Snap the selected local face to the aimed cell. Anchor rotation at the picked socket. Transform all corners and recompute the integer minimum, including for a non-square part. Structural faces join on positive area, never edges or corners. Join hubs at their inboard mount, chairs and racks at their base, pads at their top and powered accessories at marked faces. Structural links conduct power and control. A cooler may connect through a Dynamo’s service face. Wheels, seats and cargo cannot bridge two structural islands.

Test occupied cells and both directions of clearance, including reserved cargo, headroom, entry, nozzle outlet and suspension stroke. Sweep steered tyres through lock and travel, allowing only their own mounting hardware in designated hub space. Check at least one continuous seat approach from free space with the actual suit dimensions. Show conflicts in order of invalid data, bounds, overlap, clearance, support, then operation. Tie-break by slot and cell. Highlight both offending parts and offer **Focus**.

**Launch.** Require one connected structure, exactly one driver, clear access, a working source, steering and powered propulsion. A cell alone cannot qualify a ride for launch. Accept two tandem wheels for a saddle, at least three non-collinear wheel supports for a wider chassis, or four operational pads. Warn for unstable balance, overloaded springs, limited cooling, potential brownout or blocked driver sight. Allow risky designs to leave. A broken live rig stays in the world even when it fails these tests.

Project the intended ride at loaded contact height, avoiding pad collisions, other bodies, the pilot and overhead structures. Recheck static ground below each support, slope under 5° and a clear walk-up path. Reject a blocked or excavated pad with the offending point highlighted. Keep the draft. On success install once, release the stand and let the suspension settle. No auto-board. Limit Playground to four additional active custom rides initially. Explicitly dismantle an empty, stationary custom ride at the pad to recover space. Preserve unrelated machines and documents.

### 5.2 Reproducible builds

[TIDE §5.3](SPEC-36-living-ocean.md#53-four-wheels-two-screws-four-tanks) extends Roller with individually placeable ballast tanks and screws. Preserve both wet and dry load readings. No new vehicle class or workshop mode.

**Roller.** All minima below use zero yaw. The first six slots are Foundry 4×1×4 tiles with X in `{-4,0}`, Y 0, Z in `{-6,-2,2}`. Fill rows aft to fore, left first. Build the rest in table order.

| Install | Minima and settings |
|---|---|
| Four Foundry 2×1×2 brackets | Each combination of X −6 or 4, Y 0, Z −5 or 3. Join each to the outer deck edge. |
| Four standard wheels | X −8 or 6, Y −3, Z −7 or 1. Hubs at Z ±4 cells. Drive all four, steer the front pair at +100%, normal springs. |
| Chair | (−1,1,0). Driver, approach over the open forward deck. |
| Dynamo then cooler | (−2,1,−3) and (−2,3,−3). Top vent clear. |

Expect 17 fittings, 2 m wheelbase, 3.5 m track, **656.64 kg** unloaded. Verify 112 Foundry cells, 236 kg of wheels, 32 kg chair and 84 kg of power hardware. Exchange the six deck tiles for Trestle 14. Mass becomes **493.44 kg**. Drive the same line and compare first acceleration, braking and roll. Damage one new tile by 30 HP and repeat against the cast original.

**Expedition carrier.** Add two more cast tiles at Z −10, shift rear brackets and wheels back four cells, install the rack at (−3,1,−10). Expect **751.68 kg** empty and **831.68 kg** at rating. Place an optional pad at (−3,−2,−10). Its top joins the deck and its probe acts under the load. Compare rear travel with assist off and on. Leave the forward aisle clear.

**Skiff.** Starting from Roller, remove all brackets and wheels. Install four pads with minima X −6 or 0, Y −2, Z −6 or 0. Expect **553.12 kg**, 16 kN nominal lift against about 10.56 kN weight. Drive off a ledge. Restore one missing pad only after observing the list and loss of height.

### 5.3 Commit, loading and control

1. Latch the edit once through `PlaygroundActions` and `DrywakePlayer`. Use SPEC-96 §4.1 command semantics even offline. Key by session epoch, stable actor and increasing nonzero 64-bit sequence. Freeze target tick, action, input generation, local proposal and sorted unique expected target IDs and revisions. An exact duplicate gets its original outcome. Reject changed payloads under a used key.
2. Before motion, process admitted requests by tick, actor and sequence. Rebuild reach and visibility from the actor. Quick work has 7 m reach. Require on foot, target speed ≤1 m/s, no occupant in an affected seat, current pose, clearance against all bodies and terrain, permitted pad access and matching revisions. Whole-layout changes require an unoccupied stationary ride at the pad. Revalidate the complete diff and availability. Refuse the entire operation on any conflict.
3. Prepare replacement shapes and bindings off the live assembly. Publish one change via MotorPool, one assembly revision and one receipt only after preparation succeeds. On a new grid register once with GroundSession. Replace fixed ride-array assumptions throughout Valley, DriveSimulation, deck capture, recovery, collision, presentation and telemetry. Traverse stable grid order. On removal invalidate Last, supports and pending targets, then unregister and dispose after the last reader. Preserve stock indices for existing study routes.
4. Refit full and hull-only shapes together. Sum cell masses via `MassAccumulator`. Include secured cargo at its actual local centroid with its own inertia exactly once. Keep rack clearance separate from occupied mass. Recompute principal axes and shift COM velocity by angular velocity crossed with world COM displacement. Wake affected bodies before probing. A moving deck bears the reaction once.
5. Resolve seat interaction through `DriveSimulation`. Only a continuing driver supplies throttle. Releasing or losing a seat clears held drive inputs. Preserve the passenger role through reordering, loss of the driver and left-hand builds. Apply gravity once at 19.1 m/s². Commit motion and impulses through GroundSession. Follow existing post-contact seat invalidation and Diver exit checks.

**Tuning custom wheels.** Assign nominal supported kg per tyre of 180 standard, 220 flotation, 75 blade and 1300 bogie. Soft, normal and firm multiply these by 0.75, 1 and 1.35. Use the existing travel, bump stop, relative surface velocity and contact sample equations. Begin with spring 146 s⁻² and compression/rebound coefficients 1.31/1.59 times its square root. Keep a surviving spring’s setting after load changes. Show actual newtons and remaining bump travel at each patch. A missed sample has zero load, grip and drive.

Set steer per wheel to −100, −25, 0, 25 or 100 percent of speed-sensitive lock. Default the front axle to +100 and others to 0 on initial assembly. Classify front from the midpoint between first and last axle. Freeze the settings on confirmation. Never flip them when a wheel breaks. Use the accepted bike assist only for tandem saddle builds. Start with 39° low-speed lock and 13.8 m/s steering scale. Limit motor force per driven wheel by allocated watts divided by `max(4, abs(longitudinalSpeed))`, then by existing combined traction. Preserve service braking, steering, parking, reverse, slide and airborne controls during power loss.

### 5.4 Power, heat and propulsion

Run once per tick for each connected custom assembly before force integration. Sample contact eligibility first. Use integer watts and watt-ticks throughout allocation. No idle resource cost for a settled unpowered machine.

- Each live enabled Dynamo supplies up to 120,000 W. A cell holds 14,400,000 watt-ticks (240 kJ). Draw up to 60,000 per tick from each cell after generation. Spend only granted aggregate load. Charge from unused generation up to 20,000 per tick per cell in ascending slot order. Never discharge and recharge in one tick. Free new cells begin full in Playground. Retain charge on an installed item across moves, exits and righting.
- Allocate in order to lift, driven contacts, boost and lamps. Within a class divide proportionally to requests rounded down, then distribute leftover watts in slot order. Scale actual output by grant/request. A driven tyre requests 20 kW times absolute throttle when loaded and motoring. Jet, Sprint and Jump jet request 40, 30 and 60 kW respectively while active. Use Shift, the existing pulse/release rules and reserve timing. Apply thrust at the nozzle, starting at 4, 3 or 8 kN respectively. Spend reserve in proportion to delivered thrust. Trace blocked outlets at installation. A missing device produces no plume or impulse.
- An enabled pad with valid ground requests 12 kW for at most 2 kN assist. Four or more enabled pads distributed around the COM permit full hover at 20 kW and 4 kN each. Require the projected COM inside the pad polygon. Use existing Undertow lift sampling, damping, drift and steering, with nominal supported mass 150 kg per full pad and 75 kg per assist. Cap normal force before multiplying by grant fraction. Only full powered mode gives pad propulsion. A missed probe removes only that patch’s force. Losing the fourth device drops surviving pads to assist. Never hover over a cut without a bed. Keep parked hover systems awake while they consume energy.
- For stock retrofits preserve existing propulsion and add a dedicated 12 kW accessory allowance for one assist pad or shared accessories. A stock layout copied into a custom drawing needs its own source. Show the difference before applying.
- Store heat on the ride as integer watt-ticks. Add one fifth of delivered consumer watts each tick, rounded down. Subtract 4,000 passive plus 16,000 per exposed cooler. Exposure equals free cells directly above the vent divided by eight, rounding cooling down. Clamp to 0–6,000,000 watt-ticks. Warn at 75%, cap available generation and discharge together to half at 90%, trip powered outputs at 100%, restart at ≤60%. Apply thresholds to the next tick. Continue cooling when stopped. Show the limiting cause and ticks to restart. Never clear heat by toggling a device or leaving a seat.

**Bench check.** Four loaded wheels at full demand plus two Jets request 160 kW. Without storage both jets receive 20 kW. A full cell supplies the 40 kW deficit for 360 ticks. With one clear cooler, heat rises 12,000 units per tick over those six seconds. Then both jets return to half output if still commanded. Run this sustained demand test separately from the finite in-game boost.

### 5.5 Damage and workshop recovery

Route impact severity from the real contact through the existing damage owner. Pick the closest occupied surface, then lowest slot on a tie. Preserve directional glances and suspension isolation. Accumulate ordered hits against the same tick’s incoming geometry. Remove destroyed installations once. Flood compatible structural faces across brick seams, attach surviving devices to supported sockets, retain the heaviest connected structural assembly with its attached mass and break ties by lowest structural slot. A detached device cannot keep feeding the parent. If no structure survives, retain a disabled recovery record, remove its physical contacts and release occupants safely.

Spawn each separated assembly once with parent angular velocity and inherited point velocity at its COM. Remove parent mass, seats, contacts and views in the same transaction. Physical salvage passes to SPEC-97 before cosmetic cleanup. Playground debris can use the existing 32-piece, 720-tick visual pool. Expiry can never delete Expedition items. A deliberate pull previews every dependent removal, including secured loads, and requires confirmation for multiple losses. Remove those slots from repair intent. Preserve all intended slots on impact.

B and E patch a present part. R rights without healing. G then 3 previews lost and damaged parts on the occupied or last worked ride. Preserve the existing quick free Playground repair when clear. Missing sockets snap to the intended pose. Replacing one deliberately removes conflicting missing slots from intent. Recheck the restored assembly against occupants, world, cargo and other rides. Replacement never grants charge to unrelated survivors. Expedition shows consumed, reused and missing items before confirmation. A shortage returns the unchanged proposal for revision.

### 5.6 Editor, inspection and test

- Keep B, wheel, number shortcuts, Q rotate, left fit, right pull and E patch. Add **Plans** to the pad interface. Open a blank drawing, saved design, current repair plan or **Copy surviving parts**. Label damage omissions. Show a searchable parts drawer and filters for structure, movement, power, crew and utility. Compare mass, HP, demand and stock before placing.
- In detailed view orbit, pan, zoom, isolate a layer, hide the near side, pick through a cutaway and snap back to the Diver’s view. Permit box selection, copy, move, rotate, paint and left/right symmetry. Mirror X as `minX' = 2*planeX - minX - sizeX`. Resolve handed meshes by definition. Deduplicate a self-mirror. Passenger is the default mirrored driver. Batch all changes as one undo step. Keep 64 operations, clear redo after a branch and never undo committed world state.
- Select **Inspect** for occupied cells, missing sockets, disconnected branches, travel envelopes, support polygon, COM projection, mass per axle, grants, heat margin, jet direction and exhaust clearance. Select a warning to frame the exact part. In motion collapse to urgent faults with text and a directional mark. Distinguish “No ground”, “No power” and “Wheel missing”. Pair contact sounds with load, vents with actual cooling and latch clicks with receipts. Support keyboard focus, scaled text, symbols alongside colour, muted sound and reduced motion. Consume UI clicks before binding gameplay. Clear held actions on focus loss.
- **Test** launches the accepted assembly into the real Playground. Mark the pad, sleepers, slope and return. Record distance, peak compression, bump stops, minimum charge, peak heat and damage by slot until the driver ends the test. Compare the last two runs by configuration and route. Keep actual impacts, cuts and edits. Returning offers **Keep changes**, **Repair** or **Reapply drawing** with explicit diff. Expedition offers inspection and ordinary driving with real consequences. No free test copy enters its world.

## 6. Public API and storage

No new public contract is authorized. RIG-001 proposes an ADR covering identity allocation, assembly lifetime, ownership, versions and any new boundaries. Require acceptance before changing a writer, public type, identity, wire format, package or assembly reference. Keep these proposed operations internal to App where possible.

| Operation | Required result |
|---|---|
| `Inspect(layout, context) → report` | Pure. Sorted issues, affected slots, parts delta, COM, reserves and launch eligibility. |
| `Prepare(command, snapshot) → candidate or reason` | Stage a bounded proposal for MotorPool and applicable stock owner. Never publish during preview. |
| `Commit(candidate, tick) → receipt` | Recheck inside authority. Publish all affected owners together or discard staged data. SPEC-96 carries receipts. |
| `CaptureLayout(grid, source) → layout` | Copy plan or survivors explicitly. Exclude HP, wear, cargo, actor, item and grid IDs, pose, charge and cooldowns. SPEC-06 captures live state separately. |

**Local library.** Use an application-owned `blueprints/drywake` directory and generated numeric filenames. Allocate monotonic local IDs, reserve zero, serialize saves per library. Display names are 1–64 UTF-8 bytes with control characters rejected. Never interpret them as paths. Offer Save As, rename, duplicate and confirmed delete. Preserve dirty work if a save fails.

Use the [shared container](SPEC-05-persistence.md) v1 with its header and CRC rules. Propose two document-local chunks, `RIGM` v1 metadata and `RIGL` v1 layout, independent of world slots. Encode §4 fields in listed order, little endian, UTF-8 strings with unsigned 16-bit lengths, signed 32-bit cell coordinates, byte booleans and unsigned 16-bit slot count. Sort slots ascending. Include a 32-bit catalogue fingerprint. Limit keys to 96 bytes. Reject duplicate chunk keys or slot IDs, trailing bytes, unknown versions, invalid lengths and flags before materializing. Repeated part definitions are valid. Bound stored and expanded bytes before decoding. Preserve unreadable originals. Offer a read-only missing-definition report with explicit substitution into a copy. Revalidate on catalogue change. A paint unlock remains local to the world. Show locked requests and require an available substitute.

Snapshot on the main thread, write a sibling temporary file, flush, verify by reading, atomically replace and retain the previous good backup. On startup offer recovery from a valid backup after a corrupt primary. Ignore incomplete temporary files. Save As never overwrites. Reset Playground leaves documents untouched. A world restore must work with the library absent.

## 7. Edge cases and failure behaviour

| Trigger | Observe |
|---|---|
| Second driver, mirrored collision, blocked vent or inaccessible seat | Reject the invalid launch or edit with highlighted slots. Blocked vents reduce cooling and warn. |
| Lose the left hub, then undo a drawing edit | No live wheel reappears. Recover only through the validated repair path. |
| Pilot steps under a ghost or another ride rolls into a repair | Rejection keeps every old shape, ID, part, charge and stock location. |
| Pad support cut while parked | Wake the ride, sample the hole, fall or settle on remaining contacts. |
| Destroy a seat during a turn | Exactly one safe ejection with inherited point velocity. No stale input reaches the next seat. |

## 8. Performance and safety

For custom v1 bound each axis to cells −64 through 63 inclusive, 512 slots, 32,768 occupied cells and 256 bricks per layout. Validate before expanding. One 512-byte occupancy mask per brick costs up to 128 KiB per ride, 512 KiB for four, excluding shapes and views. A 256 KiB document cap bounds 64 full undo snapshots to 16 MiB. Prefer deltas. Bound expanded container chunks in aggregate. Rebuild only on committed changes. Record native blob peaks, staging cost, allocation and frame times across repeated launch, split, repair and disposal. Apply [performance policy](../06-performance-budgets.md).

## 9. Tasks

Paths below are relative to [Drywake](../../Assets/Game/App/Drywake/) unless qualified. Put named checks in EditMode/App and scene checks in PlayMode/App. Each card includes compile, focused regression and relevant native evidence per [testing](../05-testing.md).

### RIG-001 — Establish identity, layout and transaction boundaries
- **Milestone:** M4
- **Tier:** frontier — identity and lifetime
- **Depends on:** WLD-023
- **Do:** Resolve §§4, 6 in an ADR. Inventory fixed-array, seat, ID and factory assumptions. Implement accepted internal records and compatibility fixtures.
- **Files:** docs/decisions, MotorPool, Fitting, GarageDesigns, proposed RigLayout.
- **Acceptance criteria:** Two layouts share definitions and zero mutable state. Old IDs survive. Stale commands cannot bind replacement seats.
- **Tests:** RigIdentityTests covers duplicate build, reordered slots, counter exhaustion and all ten factory plans.

### RIG-002 — Expose both structural kits and validate sockets
- **Milestone:** M4
- **Tier:** frontier — geometry and support
- **Depends on:** RIG-001
- **Do:** Build the catalogue, checked bake and placement report. Extend the B drawer and ghost.
- **Files:** GarageDesigns, Workshop, WorkshopGhost, ModelLibrary, ArtSource/Wasteland/r2.
- **Acceptance criteria:** Both placement orders give the same clearance verdict. The preview matches the fitted part.
- **Tests:** RigPlacementTests exercises every rotation, negative brick seam, corner contact, bad bake and blocked saddle.

### RIG-003 — Drive the first empty-pad chassis
- **Milestone:** M4
- **Tier:** frontier — runtime registration
- **Depends on:** RIG-002
- **Do:** Implement the stand, launch checks, seat roles, working Dynamo and wheel demand, normal springs, dynamic registration and removal.
- **Files:** Switchyard, Valley, GroundSession, DriveSimulation, MotorPool, DriveSuspension, GarageView, PilotHud.
- **Acceptance criteria:** Assemble Roller from scratch, board, drive, exit, reboard Keel. Refuse a blocked pad without consuming the draft.
- **Tests:** RigLaunchTests and RigLaunchPlayTests verify §5.2 mass, all four contacts, steering, one authority and repeated disposal.

### RIG-004 — Make load placement and suspension matter
- **Milestone:** M4
- **Tier:** frontier — mass and force integration
- **Depends on:** RIG-003
- **Do:** Add rack and synthetic payload, per-hub settings, brakes, tandem support and load inspection.
- **Files:** VoxelShape, GarageDesigns, DriveSuspension, DeckSurface, PilotHud.
- **Acceptance criteria:** Loaded carrier settles lower. Removing cargo reverses the load change. A lost hub contributes nothing.
- **Tests:** RigLoadTests compares §§5.2–3, mirrored loads, overrating rejection, moving supports and unchanged factory circuits.

### RIG-005 — Power lift, boost and thermal limits
- **Milestone:** M4
- **Tier:** frontier — coupled fixed-step systems
- **Depends on:** RIG-004
- **Do:** Complete §5.4 including cells, vent obstruction, lamps, pad assistance and skiff mode.
- **Files:** MotorPool, DriveSuspension, GarageView, Slipstream, PilotHud.
- **Acceptance criteria:** One pad helps a loaded axle. Four carry Skiff. Removal, empty storage and a thermal trip have distinct observable consequences.
- **Tests:** RigPowerTests runs the 360-tick bench, slot permutations, restart boundary, void and airborne thrust.

### RIG-006 — Break, inspect and recover custom builds
- **Milestone:** M4
- **Tier:** frontier — atomic failure handling
- **Depends on:** RIG-005
- **Do:** Implement §5.5 and validate the installed-item handoff using test doubles.
- **Files:** Workshop, MotorPool, DriveDiver, DriveSimulation, RecoveredPaint.
- **Acceptance criteria:** Pulling a bracket previews a branch. Breaking it leaves repair intent intact. A blocked repair preserves all state.
- **Tests:** RigFailureTests covers tied mass, last support, occupied seat, cut through a seam, lost rack and duplicate receipt.

### RIG-007 — Keep local blueprints across launches
- **Milestone:** M4
- **Tier:** frontier — file integrity
- **Depends on:** RIG-002
- **Do:** Implement document capture and local library from §6, including recovery and compatibility.
- **Files:** Proposed RigLibrary and RigCodec, PilotHud.
- **Acceptance criteria:** Reopen exact intent after restart. Importing a missing definition preserves the file and grants nothing.
- **Tests:** RigLibraryTests checks canonical bytes, malicious lengths, newer version, interrupted replace, failed backup and duplicate name.

### RIG-008 — Edit, inspect and compare two laps
- **Milestone:** M4
- **Tier:** frontier — UI and authority
- **Depends on:** RIG-006, RIG-007
- **Do:** Implement §5.6, including draft history, diff confirmation, warnings and comparison.
- **Files:** DrywakePlayer, PilotHud and UXML/USS, WorkshopGhost, Game.Input/PlaygroundActions.
- **Acceptance criteria:** Mirror, undo, save, test, damage, modify and retest by normal controls. No overlay click commits twice.
- **Tests:** RigEditorPlayTests covers redo invalidation, focus loss, draft conflicts, paused input and zero-tick frames.

### RIG-009 — Teach the build through the machine
- **Milestone:** M4
- **Tier:** frontier — motion and readability
- **Depends on:** RIG-008
- **Do:** Add dismissible first-build hints, audible travel stops, diagnosis, finish continuity and accessible feedback.
- **Files:** GarageView, MotorAudio, PilotHud, WorkshopGhost, docs/QA-PLAYGROUND.md.
- **Acceptance criteria:** A new driver can locate and fix a disabled wheel in silence at night. Returning builders skip every hint.
- **Tests:** RigFeedbackPlayTests checks one cue per event, keyboard focus, reduced motion, 1280×720 and scaled text.

### RIG-010 — Independently verify construction through recovery
- **Milestone:** M4
- **Tier:** frontier — system review
- **Depends on:** RIG-009
- **Do:** A reviewer independent of implementation repeats §11 on clean data and audits ownership, disposal and rejected writes.
- **Files:** Tests/EditMode/App, Tests/PlayMode/App, docs/design/wasteland/playground, docs/LEDGER.md.
- **Acceptance criteria:** Record actual outcomes, fixes, recaptures, unresolved judgments and system reviewer. No stock handling or art regression.
- **Tests:** Run full EditMode and PlayMode, packed asset audit and native checks below. Compare equivalent tick input at multiple render cadences.

## 10. Open questions

| # | Question | Default | Decider |
|---|---|---|---|
| 1 | How large can an early build be? | §8 limits and four added Playground rides. Measure before expanding. | Tech lead |
| 2 | How punishing should heat and power loss feel? | §5.4 with advance warning, passive recovery and mechanical brakes. Keep factory handling. | Tech lead |

## 11. References and playable evidence

From a fresh native player film Roller from the first click through the sleepers, diagonal landing, exit and walk-around. Record actual inputs, tick traces, slot loss, mass and paint. Repeat with the lighter deck, carrier and Skiff. Trigger a blocked repair, clear it, repair, reset and reload only the drawing. Recheck the ten [stock routes](../QA-PLAYGROUND.md), including Vandal in flight. Compare HUD-free views to the [six approved originals](../design/wasteland/approved/README.md) and parked and moving transitions. Watch tread, brace gaps, scuffed guards, visor and work lamps through dusk, a fresh cut and tunnel exit. Label staged cameras. Record hardware, build, logs, observed differences and actual Mac and Windows coverage separately.
