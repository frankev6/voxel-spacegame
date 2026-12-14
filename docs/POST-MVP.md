# Drywake · Beyond the playground

**Implementation brief · WLD-023 and WLD-024 · 12 December 2026**

**Authoring · WLD-035 · 14 December.** Use [SPEC-82](specs/SPEC-82-authoring-tools.md) for the internal tools. The KIT tasks sit outside the thirteen game proposals and their field guide. The [four examples](../ArtSource/Wasteland/PREVIZ.md#repeat-the-four-trials) cover all three passes. The [roadmap](ROADMAP.md) gives each pass a concrete demonstration.

**Scope review · WLD-036 to WLD-038.** [Current owner direction](design/wasteland/field-guide/index.html) supersedes conflicting proposals below. Keep loot in inventory, use hotbar shortcuts, let players equip their own four relic slots and build their home with blocks. Character choice changes traversal. Keep the Diver as one of four choices under review. All four can use a jetpack, swim and take a seat. The other bodies are proposals. Retire hand carrying, cargo racks and spills, winches, towing, scripted home upgrades, suit swaps and mandatory buddy fitting. Hold crew, reputation and campaign work until the world and loop are settled.

The historical examples below describe the previous design. Preserve useful work on shared editing, identity, damage and persistence independently of that design. All current Playground content is for testing.

[Order of work](ROADMAP.md) · [Task status](LEDGER.md) · [Current application](01-architecture.md) · [Field test](QA-EXPEDITION.md) · [Working agreements](04-workflow.md)

**[Open the illustrated field guide](design/wasteland/field-guide/index.html)** for the playable baseline, requested mechanics, combinations, concept options and open loop questions. The proposed inventory and control changes are browser demonstrations. WLD-029 already removed the player climb and dry sprint and added nearby driver priority. WLD-025 through WLD-028 delivered the separate Sounding Lake experiment.

## What is settled

Frank accepts the current visual fidelity for the MVP and the existing mechanics after roughly an hour of play. He reports Daniel also played successfully for roughly an hour on PC. This closes WLD-010, WLD-012 and WLD-019 for this slice. Keep the reference shots and named controls as regression comparisons. Do not infer that an individual named route was observed, that two people played together, or that the current images are identical to Blender. WLD-021 remains a separate expedition review. The starting code is main at `b2d18872`, with the last recorded native crossing candidate at `cd727a29`.

The Diver remains the player. One controlled vehicle per Diver. A seat is physical. Exit at speed, move under pack power and board another machine. Every relevant surface must explain its opacity, support, damage and remaining clearance. Keep Foundry and Trestle compatible. Retain the ten stock rides, approved day cycle, first-person in-world workshop and the frictionless reset of the original Playground. The old fleet, spaceship shell and legacy task list stay retired.

## First five minutes for an implementer

1. Open the [handoff](HANDOFF.md) and read the [numbered guides](README.md). In the [ledger](LEDGER.md) look up the exact task, its direct predecessors and outstanding questions. Task order is given by the dependency graph. M4 is a compatibility bucket. A ready flag alone never adopts a proposal as an accepted API.
2. Read sections 1–5 of the domain spec for the player promise, scope, decisions, data and flow. Sections 6–8 locate ownership, failure policy and resource bounds. Section 9 has independently claimable cards. Check sections 10–11 for assumptions and proof. Work on one card. Label code paths and measurements that do not yet exist as planned.
3. Start with the named live files and one failing fixture. For each risk write down what an actual player does, the expected state before and after, the refusal path and what should remain unchanged. Check the visible consequence on an ordinary build. A debug spawn may shorten setup only if disclosed.
4. Run the relevant focused checks and native steps under the [single Editor schedule](ORCHESTRATION.md). Record the controls, state trace and exact build ID. Capture short uncut gameplay when timing is under test. Follow [testing](05-testing.md) for broader integration, headless limitations and performance policy. Update the ledger and handoff with actual observations.
5. Keep the destructible crossing in the test fixtures. Once player work resumes, the proposed first assignments are RIG-001 for layouts and binding, DUO-001 for actor authority and UXD-001 for input states. The lead owns the integration decision. Before touching the same file, agree on one writer. A blocked writer can still exercise the named fixtures in an independent test file.

## Implementation map

| Read this specification | What a player can eventually do | Handoff to verify |
|---|---|---|
| [95 · Vehicle construction](specs/SPEC-95-vehicle-construction.md) | Design from an empty pad, inspect loads, change hardware and save a drawing | RIG-003 drives a real 17-part chassis. RIG-010 verifies failure, recovery and editor. |
| [25 · Characters](specs/SPEC-25-diver.md) | Travel differently with the same controls, board and manage your own pack | DVR-006 compares three routes and the same seat. DVR-005 checks ownership of the four slots. |
| [96 · Ground co-op](specs/SPEC-96-ground-coop.md) | Join, ride together, edit the same rig, damage the world and recover a lost connection | DUO-010 proves the same changes on Mac and Windows with roles reversed. |
| [97 · Physical salvage](specs/SPEC-97-physical-salvage.md) | Free a buried device, tow it, secure it or lose it | HAUL-007 returns the actual scarred piece. HAUL-008 races two claimants. |
| [15 · The Switchyard](specs/SPEC-15-switchyard.md) | Alter the building, feed a press, lift a vehicle and restore power | HOME-005 reopens an altered shared garage. |
| [06 · World saves](specs/SPEC-06-world-saves.md) | Leave and return with the same discoveries, damage, equipment and work | KEEP-005 interrupts a save. KEEP-007 checks the combined world on both platforms. |
| [98 · The living valley](specs/SPEC-98-living-valley.md) | Find a hanging reservoir, read weather and follow creatures through changing terrain | WILD-006 crosses the Hanging Flume three ways. WILD-010 revisits all regions. |
| [36 · The breathing sea](specs/SPEC-36-living-ocean.md) | Drive off a beach, trim a homebuilt rig, swim beneath a feeding giant and open the backward mill | TIDE-004 crosses the shelf. TIDE-010 repeats the live dive with a friend, damage and a restart. |
| [34 · Road crews](specs/SPEC-34-factions.md) | Meet an ordinary working convoy, trade, intervene and see the effect later | CIV-003 shows a moving hauler without a job. CIV-008 checks passenger play and escape. |
| [99 · Road heists](specs/SPEC-99-road-heists.md) | Board the moving target, release a prize and bring it back by road | RAID-005 closes the solo loop. RAID-006 proves a rolling catch. RAID-007 changes a whole site. |
| [35 · Progression](specs/SPEC-35-progression.md) | Earn equipment by exploration, service, engineering or a raid | PROG-005 makes the first ending physical. PROG-007 releases a verified candidate to internal review. |
| [65 · Player experience](specs/SPEC-65-player-experience.md) | Learn without a lecture, rebind, play comfortably and recover settings | UXD-009 checks the desktop packages with native inputs. |
| [26 · Optional companion](specs/SPEC-26-companions.md) | Compare three possible followers, each with one 1×1 socket | MATE-005 requires a selected design. The core chapter needs none. |

## Which decisions can change

The **existing** baseline remains [SPEC-94](specs/SPEC-94-wasteland.md). All thirteen documents here are proposals for implementation. Their numbers give two people reproducible fixtures. They are not measurements or sign-off. They assume an optional host-owned **Expedition** for scarcity, world persistence and story. Free **Playground** still boots as today. Use the same physics, parts, terrain, shots and controls in both. Quoting stock, deciding legal recovery and selecting a world are rules at commit boundaries. Avoid a fork of the game loop. Start with disposable fixtures until saving is safe.

The first two-player proof uses one host and one guest on a trusted LAN. Relay, provider cost, public matching, any new territory beyond the valley, language list, store, additional platform and production companion remain decisions. The three exoplanets are independent Blender concepts in WLD-022 on local branch `task/WLD-022-exoplanets`, commit `f8903817`. No adoption is implied. A second suit or creature starts with a procedural study reviewed in context. Use the [art rules](design/DESIGN-GUIDE.md). No unapproved generated assets.

## Shared behaviour at the seams

### Keep identity straight

| Identity | Lifetime | Never substitute |
|---|---|---|
| ContentId and definition version | Authored, stable across worlds | Menu index, local bake order or mesh name |
| Document and slot | A saved drawing and an intended placement in it | The physical part, run-time installation or permission to create it |
| WorldId and ItemId | One transferable piece, through damage, cargo, work and reinstallation | A slot, colour or local entity index |
| Grid and installation | A particular rig and a current live fitting | A previous installation after replacement |
| Actor and connection | Actor for this host session, independent of the current network connection | Display name, player index or physical seat |
| World participant | Saved return rights, independent of transient actor and credentials | The next visitor to arrive |
| Epoch, actor and sequence | One immutable reliable action in DUO | A repeat click after rejection or an old packet after load |
| World, source cycle and job | One economic settlement regardless of outcome | A second payout for a renamed, broken or repaired successor |

**Worked example.** Drawing 8 slot 14 asks for a pad. World A item 205 is clamped to a wreck. Two actors request release at revision 7. One commits to loose, revision 8. The other sees **Taken**. Latching moves 205 to a rack, revises that rig and loads 44 kg. On the hoist 205 is a home installation. On the vehicle it becomes a new fitting with the same item identity. Losing that fitting changes the live assembly. The plan still asks for a pad. An old eject or fit request against the previous installation must fail. In Expedition the empty plan slot never mints 205. A successful rebuild of a ruined core spends the old identity and preserves its lineage. The receipt key still settles once.

### Source of truth in one tick

Start from [the running order](01-architecture.md#5-frame-pipeline-system-groups-and-ordering). The proposed joint extension is [DUO §5.2](specs/SPEC-96-ground-coop.md). Resolve disconnect and permissions, then staged build and custody requests from prior state, then seat and recovery interactions, then supports, motion and contact. Resolve world cuts, site events and outcomes against the resulting state. Publish a single ordered commit and then snapshot. A physical loss later in the tick may supersede a valid earlier action. Preserve both ordered facts. A save, late join, achievement or HUD reads a complete commit. Never use rendering as confirmation.

Keep a sole owner for each field. The custody coordinator validates a batch, owners prepare new values, all validate and only then publish. No observer sees the intermediate state. No input callback performs an edit. Proposed ownership, protocol, public types, new packages, participant schemas, writers or assembly changes require the [ADR procedure](04-workflow.md#5-decisions-and-adrs) before implementation. No new contract was accepted by writing these specifications.

| First author | Decision to record before changing the boundary | Attach to the decision |
|---|---|---|
| RIG-001 | Immutable layout, allocated grid, slot and installation lifetime | Factory conflict scan, duplicate layout and retired ID fixture |
| DUO-001 | Per-actor writer, tick ordering, ground protocol and compatibility | Two competing seats, loss of control and exact cell application |
| HAUL-001 | World identity allocator and atomic ownership across actors, sites, fixtures and inventory | Double pickup, intended slot loss, broken parent and failed batch |
| KEEP-001 | Capture, staging, service shutdown, versioned participant registry | Backup chosen after semantic failure, zero premature load events |
| WILD-001 and CIV-001 | Region and incident ownership, lifecycle and AI input path | Two observers apart, blocked road, unknown culprit and legitimate visitor |
| TIDE-001 | Wet intervals, trim states, life and cross-region portals under the existing WILD and RIG writers | Same XZ with a dry gallery, wet cavern and raised trough, plus a cut across a region line |
| HOME-001, RAID-001 and PROG-001 | Fixture, job and award ownership under a shared world | Escrow, disputed cargo, check-in versus return and reward-once tests |

### Who resolves a conflict

- The approved solo handling and controls win a Playground regression. Keep the reference run. In Expedition the specific custody and recovery restrictions in HAUL override free restoration.
- DUO determines command ordering and liveness. DVR owns reach and actor clearance, RIG owns geometry and applied load. HAUL decides the unique location. HOME owns the moving transfer bed. Keep a single physical path through all five.
- A sealed inventory fixture contains real IDs. A design or journal cannot hold an item. Work in progress, contested freight and the contents of a companion case follow HAUL. KEEP writes a committed copy of that graph.
- WILD owns evidence and environmental changes. CIV owns witnesses and public response. RAID owns consent, current prize lineage and terminal job state. PROG owns the price sheet, shared wallet, rewards and chapter consequences. Resolve an affected purchase, job, incident or discovery only once.
- A task can use an explicit fixed fixture for a later service. Label it in the test, never ship mock rewards, and replace the fixture in the receiving integration task. Never close a three-system acceptance case on a single-system fixture.

## What to show Frank

Use [the expedition drive](QA-EXPEDITION.md) and preserve [the original control lap](QA-PLAYGROUND.md). Present an ordinary playable candidate early at each checkpoint. For co-op show the two actual players with clock references and a disconnect. For persistent changes quit the process, launch again and compare IDs. For an art change match the references, then show the actual approach at speed. Always separate observations, measured state, proposed tuning and what the next player still needs to test.
