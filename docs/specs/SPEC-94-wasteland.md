# SPEC-94 — Wasteland buggies

| | |
|---|---|
| **Status** | Concept study on task/WLD-001-wasteland-buggies only |
| **Area code** | WLD |
| **Module(s)** | ArtSource and design documentation |
| **Depends on specs** | — |
| **Milestone** | A0, owner-directed branch experiment |

## 1. Purpose
Let Frank judge the ground game at eye level before committing to a Unity rework.

## 2. Scope
A separate offline HTML look book and procedural Blender scenes. Leave main, NOCTURNE, the ship studies and runtime alone.

## 3. Decisions
Frank, 2026-12-12, “THIS is STEP 1 after the branching.” Explore as a person who can leave any moving vehicle, build with a friend and steal working parts. See [ADR-0126](../decisions/ADR-0126-wasteland-study.md) for the proposed direction and limits.

## 4. Data model
The illustrations and interactive examples use illustrative values only. No game data changes.

## 5. Systems
Show the same journey through traversal, boarding, extraction, damage and a shared refit.

## 6. Public API
None.

## 7. Edge cases
Show solo play, lost vehicles, missed jumps, seat limits and the cost of a heavy pack.

## 8. Performance
No runtime or benchmarking work.

## 9. Tasks
### WLD-001 — Wasteland buggies visual proposal
- **Milestone:** A0
- **Tier:** frontier
- **Depends on:** —
- **Do:** Render and present an original direction with alternatives and a concrete first heist.
- **Files:** ArtSource/Wasteland, docs/design/wasteland, branch notes
- **Acceptance criteria:** Inspect a humanoid with a horizontal two-cell pack, buggy, motorcycle, eight-wheel hauler, walkable base, reachable landmarks, voxel kit, driving and building views. Show co-op choices and how salvage changes exploration.
- **Round 2 acceptance:** Compare three construction kits independently of paint on one chassis, with reusable structural blocks and detailed functional parts. Show three palettes, editable and damaged home, four pack mounts, the Diver and two new characters, Needle and a late bike, rare hover travel, a flagless hauler and terrain with vertical routes. Preserve the first study.
- **Round 3 acceptance:** Keep the gorge as a separate biome. Show high traversable dunes, a rock jump, natural arches and a wide mountain shortcut. Retain Keel. Show three specialists, additional functional blocks and two co-op sites with distinct challenges and rewards. Mix Foundry and lighter, weaker Trestle on one grid. Retire the third kit and the giant background wheels.
- **Tests:** One browser walkthrough of the rendered book and interactions, including narrow layout. Run the documentation checker separately.

## 10. Open questions
| # | Question | Default | Decider |
|---|---|---|---|
| 1 | Which structural kit should shape the whole world? | [Foundry](../design/wasteland/r2/index.html#kits) and lighter, weaker Trestle share a grid, per Frank on 2026-12-12. All three vehicle families remain. | Owner |
| 2 | Which palette should define the valley? | [Oxide](../design/wasteland/r2/index.html#paint). Compare Fjord and Bruise at the same camera. | Owner |

## 11. References
[Original idea](../design/ideas/wasteland-buggies.md) · [Spaceship look book](../design/lookbook/index.html) · [Design guide](../design/DESIGN-GUIDE.md)
