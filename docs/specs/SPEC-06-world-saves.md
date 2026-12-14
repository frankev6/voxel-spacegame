# SPEC-06 — Leave the valley and come back

| | |
|---|---|
| **Status** | Proposed implementation after the accepted solo MVP. Values are initial fixtures. |
| **Area code** | KEEP |
| **Module(s)** | Game.App, Game.Persistence, Game.Core, Game.Data |
| **Depends on specs** | SPEC-94, SPEC-05, SPEC-10, SPEC-95, SPEC-96, SPEC-97 |
| **Milestone** | M4 · see [playable sequence](../ROADMAP.md) for release order |

[Start here](../POST-MVP.md) · [Current writers](../01-architecture.md#8-state-ownership-single-writer) · [Acceptance](../05-testing.md)

## 1. Purpose

Quit the game after returning with a damaged part. Reopen tomorrow on the opposite bank of the same cut, drive the same modified rig into the same half-built garage and finish the job. If the latest write was interrupted, identify the last complete generation and say exactly what was recovered.

## 2. Scope

One local host owns an Expedition world and its history. Solo uses the same writer. Playground starts fresh as today. User preferences and RIG blueprint files are independent of either mode. No cloud requirement, live host migration, account service, merging worlds or importing starship worlds. No guest ever writes a world save. Host handoff is a closed, complete world copy with old session credentials invalidated.

## 3. Decisions

### Profile and choice

Esc → Expeditions opens **New**, **Continue**, **Choose checkpoint**, **Save and leave**. A new Expedition asks for a local name and shows what will be retained. Explicitly confirm leaving an edited Playground. Offer to export the current design first. Continue reads actual slot integrity and identifies world, location, playtime, last committed activity and whether a backup was used. Never select a different world because its thumbnail happened to be newest.

Use one locally scoped profile per world and the shared manual slots plus three rotating autosave slots. Label backup, unsupported version and recoverable content separately. Keep the last playable world active until staging succeeds. Deleting a world lists affected local slots and requires confirmation of the named target. Keep settings and exported plans. Permanently deleting files is a player action, never part of loading, migration or an integrity scan.

### Use the surviving implementation

SavePaths, SaveService, SaveContainerWriter, SaveContainerReader, ISaveContext and SaveChunkRegistry already exist. Supply a Drywake registry to the constructor and a ground context to AttachContext. Keep shared META, IDPL, CRCs, ordering, version rules, backup and palette. Leave SaveChunkRegistry.Default and legacy participant semantics intact. Register a ground content translation for Art.bytes and stable definitions. Bring up a real catalogue and pause adapter or agree an internal adapter through ADR. Do not call old Boot or silently run its capture context. Test that a save request during co-op never pauses the peer’s simulation.

**KEEP-001 must address two service behaviours in the ADR.** [SaveService](../../Assets/Game/Persistence/Services/SaveService.cs) chooses its backup on container failure. A readable container may still omit a required ground participant. Its Restore path can apply defaults after a participant error, set the current slot, write the profile and publish GameLoaded. The constructor also subscribes to application quit during play. The existing quit path can close after a failed or timed-out save.

Propose an opt-in Drywake mode under the ADR. Keep shared defaults for existing users. Give the coordinator a bounded single-file read, detached participant decode with explicit failure, and a final activation step. Suppress automatic quit subscription on Drywake services. These capabilities require an accepted decision before implementation. Do not construct a staging service with an active quit handler or call the current Restore on an unvalidated world.

## 4. Data model

### Version 1 candidate participant table

Register the following as proposals under the persistence ADR, one positive order per chunk. Reserve META and IDPL. Put required feature flags and schema version in DWLD. Refuse an incompatible required feature before mutating the current world. An absent optional feature defaults only if its flag is absent and no saved reference requires it.

| Key / order | Capture from | Minimum payload |
|---|---|---|
| DWLD 10 | Ground session | World ID, generation, rule/content hashes, world seed and generator revisions, tick, daylight phase offset, transition start tick and destination offset, deterministic stream state, monotonic ID high-water marks, enabled features and required chunk versions. |
| DREG 20 | Region owners | Stable region and brick address, altered occupancy, material, health, support anchors, baseline hash, removals, authored-site deltas, sediment cap conversion, stored loose body locations. |
| DBAY 30 | Home | Built fixtures and transforms, machine states, fuel, stock bay IDs, construction sites, return lockers, recovery bundle IDs and socket reservations. Reference occupied slots, never duplicate the underlying item. |
| DRIG 40 | MotorPool | Grid and design identity, slot intent and revisions, installed item links and fitting IDs, orientation, damage, paint, installed charge and cooldown counters, heat, trip state and reserves, pose, angular/linear velocity, park and support reference. Preserve intentional pulls separately from loss. |
| DITM 50 | HAUL | ItemId records, location union, HP, serial, wear, detached charge and device counters, children, source, last safe position, reserved outputs, spent evidence and site allocations. Include altered rack and tow endpoints with length and tension counter. |
| DACT 60 | Actor owners | Host and guest participant slots, monotonic admission numbers, pending settlement and last settlement receipt, suit keys, pack faces and stock identities, pose, charge, support, valid seat and last ride. Include recovery anchor and hand cargo. |
| DLIF 70 | Region and event owners | Weather schedule and phase, crossing displacement phase, intact probes and site flags, wildlife and caravan routes, crew standings, local alarm timers and active job phase. Include event instance, seed, route distance, prize identity and blocked state. |
| DLOG 80 | Progression | Learned recipes, discoveries, source evidence, shared milestones, stock restocks, trade receipts and completed reward keys. Cosmetic preferences remain local. |

Save records ordered by persistent ID, then local integer coordinates and slot. Use fixed integer units for mass, HP and time. Serialize finite poses in the existing spatial frame with region-relative positions as applicable. Validate normalised rotations and bounded cell extents. Persist exact physical pose and velocity at the capture boundary. Reconstruct queries, combined mass, render meshes, filters, replicas, cached wheel contacts and HUD. Never store transient entity handles, delegates, pointer addresses, current connection tokens, raw commands or jobs.

Read the same transition tuple as [DayCycle](../../Assets/Game/App/Drywake/DayCycle.cs) and SPEC-96. Preserve elapsed transition time across save, join and resume. For an installed device capture charge, timers and wear from the installation owner. On removal move those values to the same ItemId in one transaction. On refit move them back. The detached record cannot supply a second reserve. Resolve occupied home sockets and return bundles against exactly one DITM record.

A modified 16³ brick has 4,096 cells and a 512-byte occupancy mask (4,096 bits). Test empty, one-cell and full masks. Encode the sorted changed indices and after-values for sparse edits or an entire defined layer for dense edits. Choose the shorter canonical form, including tombstones for removed baseline cells. Mark a fully excavated brick explicitly. Regeneration must distinguish untouched from completely gone. Save a converted sand patch’s cap flag and body edits together.

## 5. Systems, services and flow

### 5.1 Consistent capture

1. Queue a request on manual save, every 18,000 active ticks with dirty world state, accepted prize banking, completed high-value fabrication and clean exit. Coalesce automatic requests while busy, keep the highest dirty commit. A manual request displays the committed generation and may wait for the next safe boundary. No capture during transition or partial transfer.
2. Finish the authoritative tick including all transfers, topology, awarded facts, streaming changes and actor release. Assign one capture generation and committed tick to all participants. Freeze a deep snapshot of changed records and stable references at that boundary. Pin immutable pages through serialization or copy them. Always release on failure and teardown.
3. Use ISaveContext.PrepareCapture and ordered participants. Serialize only owned data. Preserve unknown optional chunks and the seeded ID palette through the shared service. For worker completion compare the generation, dirty-through tick and current WorldId. A late completion cannot clear later edits or update a newly opened world.
4. Write via the shared temp file, flush and replace with backup. A committed world file is authoritative even if meta.json or the thumbnail fails afterwards. Show **Saving** until the actual result. If disk is full keep the previous world and newest dirty state. Offer retry or return to the game. Leaving after failure requires an explicit discard choice showing the last safe generation.
5. Route menu quit and window close through one App exit coordinator. On the first request defer closing, stop admission and input, finish the tick and announce the closing boundary to peers. Keep pumping transport. Await the one active write. Reuse its result if it covers that boundary, otherwise save the last committed tick once. Ignore repeated close events. Approve exit only after success or explicit **Leave without saving** following failure. Send the result before closing. A timeout while replacement may still be running shows **Still saving**. Reconcile the attempt and generation before retry, discard or disposal. Cancel closing can resume the game and preserve newer dirtiness. A crash returns to a whole older generation. No cross-save mixing from guest caches, later journal bytes or sidecars.

### 5.2 Staged restore

1. Open one generation in isolation. Bound the file, table, decoded lengths and thumbnails before allocation. Check magic, flags, versions, CRC, unique keys, palette, required participants and expected WorldId. Decode fully into temporary records. Reject incomplete records and unconsumed bytes. On corruption at any stage through step 5, discard the entire candidate and try the backup from step 1. Preserve both files. For unsupported newer required data, report the version and offer an explicit older checkpoint. Never overwrite the newer generation. Report each failed candidate independently.
2. Compare generator revision and baseline per region. Generate matching pristine terrain, apply every removal, addition, altered material and site record, then rebuild supports. A changed base requires its old generator or a tested coordinate migration. A hash mismatch cannot be fixed by silently clearing edits. Run each version migration on a copy in order. Never overwrite the last readable original during migration.
3. Load item, grid, fixture, participant and job records into a detached graph in two passes. Allocate identities first, then resolve references. Require unique world IDs per object, high-water counters above all assigned IDs, one parent per child, no cycles or duplicate occupancy, conserved quantities and valid recipe/output reservations. Reject non-finite transforms, unknown required definitions and oversized lengths before allocating. Unknown cosmetic keys may fall back visibly while retaining the source key.
4. Rebuild pads, contacts, shapes, camera clearances, deck frame and machine power. Match previous to current poses to avoid initial streaks. Use a clearance sweep for invalid spawn after a compatible content migration. Prefer the same support, nearest valid ledge, then safe Switchyard fallback. Never duplicate a driver, grant missing parts or place a ride over someone else. Surface repairs in a load report.
5. Restore only the host’s seat when valid. Apply the [SPEC-96](SPEC-96-ground-coop.md) settlement once for an absent guest. Free their seat. Keep hand cargo and contested goods at the last valid support or sealed source-region bundle. Resolve personal equipment to the labelled return locker or the same participant’s sealed recovery bundle. Keep unresolved custody and the slot reserved if no placement is safe. Retain the settlement receipt and durable participant slot. A saved settlement reuses its recorded locations. A new authenticated connection needs host approval for that slot. A name alone grants no claim. If unclaimed, allow the host to move gear into shared storage in one recorded transfer. Block if no capacity.
6. Exchange the active world atomically after validation. Only then adopt the palette and preserved chunks, set the current slot, update profile history, notify UI and publish one successful load. A rejected candidate leaves the previous slot, autosave clock and listeners unchanged. Release previous resources after readers finish. Begin a fresh session epoch and connection generation, never replay an older in-flight attachment. Clear hold timers, menus, offers and buffered input. Preserve durable completion IDs. A saved mid-chase clock resumes at that tick with no offline pursuit or manufacturing time.

### 5.3 Fault injection walk

Start from generation 8 with one pad at the ferry. Latch, drive 200 m, remove two wall cells, change a wheel and start a bench reservation. Capture generation 9. During compression throw the pad off the rack. Generation 9 must restore it on the rack and the running game must remain dirty. Inject failure before replace using TestHookBeforeReplace. Continue must load generation 8. Repeat with successful replace and a failed thumbnail. Continue must load 9. Corrupt DITM alone while retaining a valid-looking sidecar. Load 8 with a recovery warning. Repeat with a CRC-valid file missing DITM and with duplicate item ownership. Reject both candidates in a separate trial and assert zero load-success events, unchanged profile and a still-playable original world. Copy the file to the other OS and repeat validation.

**Staged home coverage.** KEEP-004 must round-trip committed stock, basic home fixtures and site state before making Continue selectable in a test build. KEEP-005 covers the live minimal DBAY bench reservation. KEEP-006 adds return locker, apron and recovery bundle settlement. HOME-005 adds the full topology, connected equipment and live lift tests. Before the full adapter is installed, refuse saving an unsupported active fixture state with a named reason and retain the previous generation. Do not release Expedition to players with a partial registry.

## 6. Public API and integration boundaries

Use internal adapters at the composition root, immutable DTOs for participants and a ground load report. A world transition coordinator owns switching. Persistence only decodes, stores and reports. Record the new registry, participants, authority, optional payload handling and migration policy in the ADR and SPEC-05 registry notes before enabling saves. Verify pause handling under a live host, especially if a pause service is currently global. Do not change shared defaults to make a ground fixture pass.

## 7. Edge cases and failure behaviour

Reject a future required major version with **Needs a newer build**. Preserve unknown optional data byte-for-byte where the container permits. A missing route cell is a legitimate edit, a duplicated installation is corruption. If the proposed world fails validation, retain the active world, input focus and current slot. On quit while busy refuse a second replace for the same destination. Test a stale temp file and recovery with the primary missing. Test restore twice from a fresh read each time. Shared LoadedSave is single-use.

## 8. Performance and resource lifetime

Use per-chunk count and byte bounds before decoding. Enforce container maxima and a documented smaller candidate limit for each participant. Pilot 64 MiB per participant and 192 MiB total decompressed for a local test world. Fail a preflight with size information before overwriting the previous generation. At 4 bytes per cell, 1,024 dense bricks cost 16 MiB for that layer before metadata. Measure peak during simultaneous retained world, candidate and upload. Report snapshot pause and write time separately. No persistent native buffer may outlive its capture or teardown.

## 9. Tasks

### KEEP-001 — Lock down the world schema and capture boundary
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-023, HAUL-001
- **Do:** Specify the service split and quit ownership in §3, secure ADR acceptance for changed boundaries, then map adapters, versions and mandatory checks. Use an isolated temporary root.
- **Files:** Game.App ground save composition, SPEC-05 registry note, proposed ADR
- **Acceptance criteria:** One world file contains META, IDPL and candidate ground chunks. Legacy registry tests still pass.
- **Tests:** GroundSaveSchemaTests reserved keys, duplicates, missing required, unknown optional and valid palette.

### KEEP-002 — Persist the cut world and its clock
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** KEEP-001
- **Do:** Round-trip negative region coordinates, anchors, materialised caps, moving edits and last clock.
- **Files:** Sand, Badlands, VoxelBank, crossing and region adapters
- **Acceptance criteria:** Remove a whole brick, stand on its former edge and reload. No regenerated floor, wind or time jump.
- **Tests:** GroundRegionSaveTests pristine, empty, dense, cross-brick, phase and version mismatch. Save midway through N and compare the next 240 ticks with uninterrupted playback.

### KEEP-003 — Persist designs, items and pilot relationships
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** KEEP-001, HAUL-006, DVR-004
- **Do:** Serialize actual and intended plans separately. Check the graph in isolation.
- **Files:** MotorPool, pack, custody and session adapters
- **Acceptance criteria:** A lost wheel stays absent, an intentional pull stays outside intent, case contents have one parent and next ID is fresh.
- **Tests:** GroundGraphTests duplicate, cyclic, dangling, unknown, corrupted and normal records. Remove a partly discharged cell, save, load and refit it without gaining energy.

### KEEP-004 — Resume an Expedition through the actual menu
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** KEEP-002, KEEP-003, PROG-001, HOME-004, HAUL-007, UXD-003
- **Do:** Use the real PROG-001 manifest instead of fixture adapters. Seed exactly once on New, never on Continue or join. Stage a fresh world, perform clearance and swap, manage slots and clean shutdown.
- **Files:** DrywakePlayer, PilotHud, SaveService adapters
- **Acceptance criteria:** Two worlds remain separate. Continue after process exit, then start Playground without restoring expedition items.
- **Tests:** GroundWorldResumeTests play loop, camera, blocked spawn, late completion, teardown twice. Test window close during an active save and repeated close requests.

### KEEP-005 — Recover safely from interruption and version changes
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** KEEP-004, HOME-004
- **Do:** Run §5.3, enforce decode bounds and exercise migrations on copies.
- **Files:** Save fault harness, migration fixtures, slot report
- **Acceptance criteria:** Intact primary wins over stale sidecar. Damaged required data selects only a whole valid backup. Both damaged leaves current session intact.
- **Tests:** GroundSaveFaultTests every write boundary, incompatible content, oversized input, disk full, window-close timeout, explicit discard and retry.

### KEEP-006 — Restore co-op without duplicating a returning participant
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** KEEP-005, DUO-008, HAUL-008
- **Do:** Settle an absent owner, roll epoch, authenticate reassignment and resynchronise.
- **Files:** App admission, guest settlement, shared storage
- **Acceptance criteria:** Close mid-tow after losing a client. Load offline and rejoin, with the same gear accounted for once.
- **Tests:** GroundCrewSaveTests stale packets, full return locker, repeated settlement, guest disconnect at capture and host exit.

### KEEP-007 — Certify durable combined world state
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** KEEP-006, HOME-005, WILD-007
- **Do:** Include site destruction, fabricated stock, spent fuel and weather in the cross-OS reference world.
- **Files:** Cross-platform QA and ground integration fixtures
- **Acceptance criteria:** Load a copy on the other platform and compare semantic graph and the next ordinary interactions.
- **Tests:** Archive fixture versions, differences, leak check, thumbnail fault and native process proof.

## 10. Open questions and working defaults

Start with host-owned worlds and locally named guest slots. No always-online service. World storage and progression become playable only after a real disk restore and failure test. Seed migration fixtures at each content revision. A newer incompatible version may require a migration task, never a hotfix deleting the player’s work.

## 11. References and native proof

[Shared persistence](SPEC-05-persistence.md) · [Registry](../../Assets/Game/Persistence/Services/SaveChunkRegistry.cs) · [Service](../../Assets/Game/Persistence/Services/SaveService.cs) · [Current scene](../../Assets/Game/App/Drywake/DrywakePlayer.cs)

Publish a launch → edit → save → process exit → relaunch video and semantic diff keyed by IDs. Include valuable items and consumed inputs, the actual cut and fresh surface, an intentional omission from a repair plan, cockpit clearance, support phase, guest absence and the restored clock. Record one synthetic disk error and one backup recovery without touching a real player's directory.
