# 03 — Drywake glossary

**Binding on `main` under [ADR-0129](decisions/ADR-0129-drywake-main.md).** Use these terms in code reviews, specifications and playtest notes. See [architecture §8](01-architecture.md#8-state-ownership-single-writer) for writers and [SPEC-94](specs/SPEC-94-wasteland.md) for the intended experience.

## Voxels and structures

| Term | Meaning in Drywake |
|---|---|
| Grid | A local integer lattice with a cell size and an origin. A ride moves with its own grid. |
| Cell or voxel | One addressable volume. Rigs and built works use 25 cm cells. Stone and excavated sand use 50 cm cells. A cell is data, never a separate GameObject. |
| Brick | 16 × 16 × 16 cells. A 4 m span on a rig or 8 m in rock. `BrickMaskBits` records occupancy. The workshop also has a small part labelled Brick. |
| Dirty brick | A brick whose occupancy or exposed boundary has changed. Its mesh or collider needs rebuilding. A cut may expose a neighbour’s face. |
| Voxel bank | Sparse terrain or structure bricks owned by `VoxelBank`. The bank supplies surfaces, collision queries and visible faces. |
| Fitting | One installed part with a local minimum, size, type, turn, paint, health and live instance ID. One fitting may occupy many cells. |
| Footprint and clearance | Cells occupied by a part and the additional space required for operation or access, such as a wheel’s travel or a seat’s headroom. |
| Foundry and Trestle | Compatible construction kits. Foundry castings are heavier and tougher. Trestle frames save weight. Open visual detail alone does not make a footprint available. |
| Support and island | Structural support connects fittings or cells to an anchor through shared faces. An island is a connected group. Losing support can detach a group. |
| Refit | Recompute a ride’s derived mass, collision shapes, supports and motion data after the live assembly changes. |
| Revision | A change counter on a target. Recheck the expected revision before applying a previously sampled operation. |

## Simulation

| Term | Meaning |
|---|---|
| Tick / frame | A tick advances gameplay by 1/60 s. A rendered frame can contain zero to six interactive ticks. |
| Authority | The simulation owner allowed to decide an outcome. `GroundSession` runs with the Solo role. |
| Ride | One physical vehicle. `MotorPool` owns that instance. `GarageDesigns` describes its design. |
| Diver | The one local player character, on foot, flying the pack or occupying a seat. |
| Seat | An installed driver or passenger fitting. A driver may steer. A passenger follows the seat’s motion. |
| Active / last | `Active` is the occupied ride, null on foot. `Last` remembers the ride selected by boarding or workshop interaction for recovery. |
| Support contact | A tyre or lift pad’s sampled surface, point, travel, velocity and load. A ground probe can miss. |
| Point velocity | The body’s linear velocity plus its rotation about the mass centre at a particular point. Used for moving platforms and dismounts. |
| Park | Automatic hold when the driver leaves a nearly stationary ride with adequate static support on a slope below 50°. Coasting, parking and simulation sleep are separate states. |
| Boost / pack | Vehicle boost uses fitted propulsion. The Diver’s jetpack is a separate movement system with its own charge. |

## World

- **Valley** is the continuous playable region and the name of the object coordinating terrain, rides and simulation.
- **The Switchyard** is the cable interchange where the Diver starts. A **pitch** here means a home parking position and orientation. In flight, pitch means nose rotation.
- **Dune Sea**, **The Cut** and **Floodline** refer to the dunes, vertical gorge and brine channels. The **bore** is the mountain tunnel. The **Hanging Yard** is the elevated industrial site.
- **Sand cap** means the smooth, uncut surface. Excavation converts the affected volume to voxels. **Brine** describes shallow water over a physical bed. Check the sampled support separately from the visible water.
- **Wardens** are the moving mechanical opponents in the optional encounter. `WardenFlight` owns the encounter and `WardenView` draws it.

## Player and editor

| Term | Meaning |
|---|---|
| Session | The current playground from startup or reset until reset or exit. Edits and recovered finishes last for that session. |
| Workshop | First-person building in the live world. A ghost is a preview. A commit revalidates the operation before changing a ride or the site. |
| Factory plan / repair plan / live parts | The original design, the session build including deliberate changes, and what is physically present after damage. |
| Fit / pull / patch | Add an assembly part, deliberately remove one, or restore health to a damaged part still present. Pulling changes the repair plan. Losing a part in a crash leaves it in the plan. |
| Right / repair / reset | Righting preserves damage. Repair restores the selected ride from its session plan. Confirming a reset recreates the entire playground. |

## Art and presentation

**Oxide** is the ground visual direction. **Ink** refers to the contour and shading treatment. A **study** uses a controlled scene, time or camera for visual comparison. A **circuit** feeds repeatable input through the simulation. A **capture** records the native player’s output. Record which conditions were staged and which were driven.

## Process

A **spec** defines behaviour and numbered **tasks**. The [ledger](LEDGER.md) tracks ownership, outcomes and open questions. An **ADR** records a binding decision. **Functional acceptance** requires the promised behaviour and evidence. A **performance target** guides measurement and tuning under [ADR-0042](decisions/ADR-0042-advisory-performance-targets.md). A passing script tests its assertions. Only a human can report how the game felt to play.
