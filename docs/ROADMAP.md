# Drywake roadmap

[Illustrated field guide](design/wasteland/field-guide/index.html) · [Implementation brief](POST-MVP.md) · [Ledger](LEDGER.md) · [Current player](specs/SPEC-94-wasteland.md) · [Expedition field test](QA-EXPEDITION.md)

> **14 December · Scope review.** All current Playground content exists for testing. Carry forward lessons from the mechanics and art. No current locations, encounters, rewards or other test content will carry into the final game. The future loop and scope remain proposals pending Frank’s review.

## Accepted starting point

Frank accepted the solo MVP’s visuals and existing mechanics on 12 December 2026 after roughly one hour of play. Daniel’s reported hour of successful PC play closes the first Windows drive. Preserve the shipped experience. The inland sea’s three [named manual routes](QA-PLAYGROUND.md#inland-sea) retain separate review notes. Treat the existing comparisons as regression evidence.

## First priority · Authoring and iteration

**Build [SPEC-82](specs/SPEC-82-authoring-tools.md) before adding new content.** [KIT-001–009](08-tools.md#disposable-unity-trials) are available. Continue with [KIT-010](specs/SPEC-82-authoring-tools.md#9-tasks). The ledger tracks these internal tools separately from the proposed player features below.

| Order | What the next worker should be able to do |
|---|---|
| KIT-001–005 · Fit and try | Edit a Keel guard, inspect travel, run the changed wheel in Unity and check loss and repair without rebuilding a test scene. |
| KIT-006–009 · Move and listen | Pose a rig, review six frames, replay a real drive and bind an outlet that responds to water and damage. |
| KIT-010–013 · Build and break | Generate a small destructible crossing, find a blocked route and hand the same change to a second author. |

Measure [time from brief to verified result](specs/SPEC-82-authoring-tools.md#8-performance-and-authoring-cost), commands, token use where available, retries and visual quality. A 2–3× improvement is a target. Keep the simple paths available regardless of the timing result.

## What the next expedition must prove

A new driver can choose a destination by sight, bring an identifiable part back and name what changed because they fitted it. The strongest signal is a voluntary second departure. At checkpoint 3, try [one ferry, two sockets and two leads](specs/SPEC-35-progression.md#55-measure-pacing-and-freedom) before tuning a whole economy. Preserve this experiment as separate from the engineering route that tests both sockets.

## Proposed playable checkpoints

When player work resumes, read down for the proposed integration order. Each card in §9 of its spec is one scoped assignment. Use the [ledger](LEDGER.md) for the actual dependencies and claim.

| Checkpoint | Implement in this order within the track | Demonstrate before expanding |
|---|---|---|
| 1 · Build on bare rails | [RIG](specs/SPEC-95-vehicle-construction.md) 001–003, then 004–010. Start [DVR](specs/SPEC-25-diver.md) 001–004 and 006, [UXD](specs/SPEC-65-player-experience.md) 001–007. | A driver builds Roller from an empty pad, swaps six plates, makes a bad landing and fixes it. Keep the drawing after restart. |
| 2 · Bring a friend | [DUO](specs/SPEC-96-ground-coop.md) 001–010 alongside the first vehicle work. Use the same actor and order in offline fixtures. | Windows and Mac trade seats, eject onto a moving deck, build together, cut the same wall and reconnect. |
| 3 · Bring something home | [HAUL](specs/SPEC-97-physical-salvage.md) 001–006, [PROG](specs/SPEC-35-progression.md) 001, [HOME](specs/SPEC-15-belfry.md) 001–004, DVR-005, HAUL-007–008. | The ferry’s 44 kg pad changes a climb or powers the lift. A friend adds a device to the pack. The load survives a spill. Use disposable worlds until checkpoint 4. |
| 4 · Come back tomorrow | [KEEP](specs/SPEC-06-world-saves.md) 001–006 alongside checkpoint 3, then HOME-005 and PROG-002. | Quit, recover a backup, rejoin and finish a half-completed workshop project. Check the same serial, charge, dents, holes and missing stock. |
| 5 · Learn a landscape | [WILD](specs/SPEC-98-living-valley.md) 001–010 can start early. Add KEEP-007 after the region adapters. [CIV](specs/SPEC-34-factions.md) 001–008, HOME-006 and PROG-003. | Read a front, reach the Rain Bell three ways, follow a working road crew and see the consequence of a broken crossing on the return. |
| 5b · The breathing sea | Start [TIDE](specs/SPEC-36-living-ocean.md) 001 after WILD-004. Deliver 002–004 for the first playable beach crossing. Build 005–006 alongside it, then 007–010. | Float, dive, leave the vehicle, follow the feeding column to the pump, surface on another shore. Check a night return and the same trip with a friend. |
| 6 · Catch the truck | [RAID](specs/SPEC-99-road-heists.md) 001–005 solo, 006 paired, 007–008 second site and repeat. PROG-004 adds service alternatives. | Leave a bike at speed, land on a working hauler, secure its load and return. With the same starting inventory earn the technology peacefully. |
| 7 · The Last Share | PROG-005–006, UXD-008–009, PROG-007. | Include TIDE-010 in the release evidence. Unbriefed solo and paired field tests, two endings, a loss and recovery, restart and a second voluntary trip. Retest the free Playground on the exact release builds. |
| Independent study | [MATE](specs/SPEC-26-companions.md) 001–005, subject to concept choice for production. | Compare attachment and travel on a common course. No mandatory companion or planet choice. |

Once complete, the ordinary route through the game is to explore, recognise a useful component, improvise a way of getting it home, rebuild and go somewhere the previous design struggled to reach. Check the cost of a failed outing and the value of a second visit as carefully as a successful one.

## Limits

Do not revive legacy ship tasks. The published game is a Unity ground simulation. No new engine, provider purchase, publication, third-party art or asset generation follows from the planning work. Coded progression, services, routes, budgets and narratives in the post-MVP specs are design choices pending implementation and play. Remote relay, public matchmaking, store submission and additional platforms have decision and verification paths in DUO and UXD. No commercial or network service is needed for the local proofs.
