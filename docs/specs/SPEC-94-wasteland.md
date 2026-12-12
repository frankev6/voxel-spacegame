# SPEC-94 — Wasteland buggies

| | |
|---|---|
| **Status** | Visual study and first drive on task/WLD-001-wasteland-buggies only |
| **Area code** | WLD |
| **Module(s)** | ArtSource, design documentation and isolated playable slice |
| **Depends on specs** | — |
| **Milestone** | A0, owner-directed branch experiment |

## 1. Purpose
Let Frank judge the ground game at eye level in a native Unity player.

## 2. Scope
A separate offline HTML look book and procedural Blender scenes. Frank authorised a first playable drive on 2026-12-12. Leave main, NOCTURNE and the ship studies alone.

## 3. Decisions
Frank, 2026-12-12, “THIS is STEP 1 after the branching.” Explore as a person who can leave any moving vehicle, build with a friend and steal working parts. See [ADR-0126](../decisions/ADR-0126-wasteland-study.md) for the proposed direction and limits.

## 4. Data model
A cell on the Keel and the garage measures 25 cm. Foundry uses 2.72 kg per cell and 68 HP per intact fitting. Trestle uses 1.02 kg per cell and 26 HP per fitting. Both use the same integer coordinates. Cliff cells measure 50 cm. Sand stores heights on a metre lattice with quarter-metre edits. Values stay local to the experiment.

## 5. Systems
Show the same journey through traversal, boarding, extraction, damage and a shared refit. The first Unity build is solo. A 60 Hz driver samples four wheel positions. Game.Voxel builds private Unity Physics compounds and derives mass from the occupied cells. Rebuild changed sandstone surfaces, discard their stale collider blobs and rebuild those colliders on demand. Prune detached outcrops at generation. For cuts, test support in the edited volume plus a three-cell margin. Connections beyond this window count as supported.

### Play the local build

Hold W from the garage to pass the arch, launch off the dune and enter the mountain. The Breakwater starts on the left. Match its speed, eject, then jet onto the rear roof. F retrieves a lift pad there. Bring it back to the garage for extra lift while boosting. G cannot bank a carried pad.

| Input | Driving | Walking |
|---|---|---|
| WASD and mouse | Drive and look | Walk and look |
| Space / Shift | Slide / boost | Jetpack / run |
| F | Eject with momentum | Board or recover a pad |
| V / H | View / HUD | View / HUD |
| X | Cut rock or sand | Cut outside build mode |
| B, 1 or 2, mouse buttons | | Enter build view, pick Foundry or Trestle, place or pull |
| R / G | Turn around / garage repair | Return to the car / garage repair |
| Esc | Pause | Pause |

The garage and Keel accept single structural cells and allow intact structural pieces to be pulled. Functional fittings are fixed. Repairs reset the Keel. Loss of a structural part changes mass and collision. This slice has no save, network play or truck disassembly. Specialist builds, the full hideout and co-op jobs are guide proposals.

### Reproduce

Run `tools/build-drywake.sh` in the background on macOS with this checkout closed in the Editor. It generates a disposable scene in `Assets/DrywakeBake`, parks the ship Resources prefab outside Resources just for the batch build and restores it in a finally block. The player uses a separate bundle ID. Check the reported output path if an existing app is running. Run `python3 tools/verify-drywake.py --app Builds/Unity/Drywake.app` in the background with that output path. It captures eight views, including a fixed camera before and after excavation. The drive uses scripted inputs. Run `tools/test.sh editmode Drywake` for the focused tests. Keep C# unchanged during all Editor operations.

## 6. Public API
None.

## 7. Edge cases
Show solo play, lost vehicles, missed jumps, seat limits and the cost of a heavy pack.

## 8. Performance
No benchmark gate. The dedicated scene lives under Game.App.Drywake. It consumes SPEC-10 masks and SPEC-12 collision and mass functions without changing those APIs. See ADR-0126.

## 9. Tasks
### WLD-001 — Wasteland visual study and Unity first drive
- **Milestone:** A0
- **Tier:** frontier
- **Depends on:** —
- **Do:** Render and present an original direction with alternatives and a concrete first heist.
- **Files:** ArtSource/Wasteland, docs/design/wasteland, branch notes, prototype runtime and its tests and build tools
- **Acceptance criteria:** Inspect a humanoid with a horizontal two-cell pack, buggy, motorcycle, eight-wheel hauler, walkable base, reachable landmarks, voxel kit, driving and building views. Show co-op choices and how salvage changes exploration.
- **Round 2 acceptance:** Compare three construction kits independently of paint on one chassis, with reusable structural blocks and detailed functional parts. Show three palettes, editable and damaged home, four pack mounts, the Diver and two new characters, Needle and a late bike, rare hover travel, a flagless hauler and terrain with vertical routes. Preserve the first study.
- **Round 3 acceptance:** Keep the gorge as a separate biome. Show high traversable dunes, a rock jump, natural arches and a wide mountain shortcut. Retain Keel. Show three specialists, additional functional blocks and two co-op sites with distinct challenges and rewards. Mix Foundry and lighter, weaker Trestle on one grid. Retire the third kit and the giant background wheels.
- **First drive:** Give Frank a locally playable Unity terrain vehicle with a clear entry point. Prioritise responsive driving and jumps, a character who can board and leave, terrain and reusable parts. Record what is actually implemented separately from the content proposals.
- **Tests:** Focused runtime validation and a playable build for the first drive. One browser walkthrough of the rendered book and interactions, including narrow layout. Run the documentation checker separately.

## 10. Open questions
| # | Question | Default | Decider |
|---|---|---|---|
| 1 | Which structural kit should shape the whole world? | [Foundry](../design/wasteland/r2/index.html#kits) and lighter, weaker Trestle share a grid, per Frank on 2026-12-12. All three vehicle families remain. | Owner |
| 2 | Which palette should define the valley? | [Oxide](../design/wasteland/r2/index.html#paint). Compare Fjord and Bruise at the same camera. | Owner |

## 11. References
[Original idea](../design/ideas/wasteland-buggies.md) · [Spaceship look book](../design/lookbook/index.html) · [Design guide](../design/DESIGN-GUIDE.md)
