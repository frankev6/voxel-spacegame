# SPEC-26 — One travelling companion

| | |
|---|---|
| **Status** | Optional proposal. No companion selected. The solo MVP works without one. |
| **Area code** | MATE |
| **Module(s)** | Game.App in `Assets/Game/App/Drywake/`, existing Game.Input, Voxel, Net and Persistence boundaries |
| **Depends on specs** | [SPEC-94](SPEC-94-wasteland.md), [SPEC-95](SPEC-95-vehicle-construction.md), [SPEC-97](SPEC-97-physical-salvage.md), later [SPEC-96](SPEC-96-ground-coop.md) and [SPEC-06](SPEC-06-world-saves.md) |
| **Milestone** | M4 |

Read [architecture](../01-architecture.md), [conventions](../02-conventions.md), [glossary](../03-glossary.md) and [the design guide](../design/DESIGN-GUIDE.md). See §11 for the second WLD-022 study. Its proposals remain independent of any planet selection.

## 1. Purpose

Walk down the Switchyard steps. A companion catches up and settles beside one boot. Fit a lamp, board Keel, and watch that same lamp fold into place beside the rear rail. After an awkward landing you can tell where your companion ended up by following the light.

## 2. Scope

A Diver can travel alone or with one companion. The companion follows on foot, carries **one fitting on one 1×1 shoe**, travels physically aboard a vehicle and returns to the ground. Ask it to wait, call it back or recover it. Preserve the entire ordinary route without a companion. No fleet, remote piloting, automatic collection, combat role, compulsory progression or implied commitment to ship all three.

## 3. Decisions

Compare all three second-study candidates in the same valley using original procedural test pieces. Keep the distinctive movement, difficulty and docking pose visible even with the lamp removed.

| Candidate | Behaviour to demonstrate | What the demonstration should reveal |
|---|---|---|
| **Heel** | Track the Diver’s path on one turning tread. Counter-rotate the loaded hub, brake uphill and plant two outriggers. Lock vertically to a rear carrier. | Reads ground through the bob of its beam. Loose scree stays passable. Tall steps separate it from the Diver. |
| **Vellum** | Glide off the shoulder. Trail two ribbons with relative airflow. Cup both wings over a side rail, lamp facing out. | The ribbons telegraph a rising current. Loading the case reduces glide reach. An ejection can unfold into the slipstream. |
| **Bind** | Brace the rear loop, extend the front jaws across a gap and draw the segments after them. Fold feet and wrap around a roof bar. | The sequence of cream plates measures reach. The upright lamp can look down a shaft from the lip. |

The study suggests lending Heel’s tread, charging a pack from a thermal or letting Bind support a Diver. Keep these as separate follow-up ideas. Each would change a physical or energy contract. Prove the shared journey and choose the form before adding its specialist interaction.

## 4. Data model

Proposed internal records subject to §6. Use stable world identities, bounded arrays and explicit revisions.

| State | Fields and owner |
|---|---|
| Companion | World-scoped PersistentId, assigned actor, concept key and version, revision, mode, mode-start tick, current and previous pose, velocity, last safe pose, support identity and local anchor. A proposed App companion owner resolves motion and docking. |
| Mount | One 25 cm square shoe, local pose, two visible jaws, optional ItemId and quarter-turn. SPEC-97 owns unique custody. The mounted item has one location on this companion. A case’s child stays inside that case. |
| Dock | Ride ID, installation ID, local clamp pose, compatibility, folded and opening clearance, occupant ID, revision. MotorPool owns the fitting and derived loading. Dock binding must agree on both sides in one commit. |
| Trail | Up to 64 recent supported Diver samples, tick, surface ID, revision and point in support space. Rebuild after restore. Views own ribbons, foot poses, tyre spin and sound. |

Prototype an empty 1×1 mount, **case** at 2 kg with one 1×1×1 find up to 2 kg, **lamp** at 2 kg with three warm lenses and **power cell** at 4 kg with exposed fins. All use the same base and at most two cells of height. Max gross mounted load 4,000 g. Use a 12 kJ companion cell. Preserve stored energy through every transfer. Present charge on inspection. Energy transfer waits for a selected use. A work lamp from the vehicle drawer is too wide. Never stack mounts.

## 5. Systems, services and flow

### 5.1 On foot

1. At the Switchyard service rail, opt into the current test candidate. Spawn it once on clear ground. Aim and use E for **Follow**, **Wait** or **Change fitting**. The player sees the actual selected block and projected clearance. Use the usual visible action picker on ambiguous targets. Keep F for seats.
2. Require the assigned actor on foot within 2 m and a clear line of sight. Fit or release after 18 consecutive valid ticks while settled. Recheck mass, bounds, assignment, source, destination and revisions. A full hand and a blocked drop preserve the fitting. In Expedition move exactly one physical item. Playground uses free local stock.
3. At 60 Hz record a supported trail sample after 0.5 m of travel or a support change. Follow from 1.5 m behind and 0.75 m to the clearer side. Stop at 1.2 m and resume beyond 2 m. Prefer the last clear side, then left. Sweep the loaded body along each move. Give the Diver room at doors and dismounts. Update moving anchors in support space. A severed support releases its point velocity once.
4. Start Heel at up to 8 m/s on slopes below 35° with a 0.25 m step. Use radius and travelled distance for spin. Vellum seeks 1.1 m above sampled ground at up to 9 m/s, descending 0.8 m/s over gaps, 1.2 when carrying the full case. Bind advances at 5 m/s, extends up to 1.25 m and releases its rear only after a second valid grip. Break contact if the anchored cell disappears.
5. After 120 ticks without progress, test shorter trail segments and nearby left/right detours. After 300 ticks, settle safely and display a reason on Tab. A call retries from the current location. Never call through rock. Keep a bearing to its last reported location while apart.

### 5.2 Boarding and retrieval

```mermaid
flowchart LR
    A[Follow] --> B[Approach clamp]
    B --> C[Docked]
    B --> D[Wait]
    D --> A
    C --> E[Find safe exit]
    E --> A
    C --> F[Detached]
    F --> D
```

Use a compatible rear carrier, side rail or roof bar. Begin the approach on boarding or an explicit request near a parked machine. Select a free compatible fitting by shortest clear approach then installation ID. Validate the entire folding sweep against the Diver, rack, travel envelopes and world at start and latch. Require relative speed under 1 m/s, distance under 0.35 m and 18 clear ticks. Departure stays immediate. If the car pulls away, the companion waits and the HUD briefly names the location.

Commit one dock binding and add body plus gross mounted mass at the clamp using the RIG refit path. Begin with 12 kg per proxy for comparison. With a 2 kg case and 2 kg find, the proxy adds 16 kg. The closed pose follows the captured ride transform. Never grant a seat, drive input or extra support. Keep a reachable outer jaw for fitting changes while parked.

On a stopped exit, search the near side, far side and clear rear for valid support and a swept opening. Keep the clamp occupied and the ride loaded until a supported handoff commits. A blocked exit leaves it docked. On a [Switchyard lift](SPEC-15-switchyard.md#53-circuits-and-motion) prohibit release, refitting and docking until the vehicle lands and the lift unlocks. At speed Heel and Bind stay secured. Vellum may launch only into a clear glide after the Diver clears the opening. Free its dock and transfer the point velocity in one tick. If the clamp breaks, release once with inherited linear and angular motion, then fall or glide and settle.

**Recover** at the home rail applies only to an inaccessible, stationary, undocked body with a clear destination. Keep all mounted freight in its original region. Before recovery, show the fitting, case contents and local drop. Require confirmation and a safe local support or sealed HAUL recovery bundle. Check the entire item tree for disputed or contested goods. Refuse home recovery while any claim remains unresolved. Refuse active travel, docking, settlement or competing transfers. Commit the local unload and relocation together or leave both unchanged. Unreachable disputed goods use the original site’s recovery path. No recall, disconnection or docking settles a prize.

## 6. Public API and handoffs

No public API changes here. Propose internal `RequestMode`, `TryFit`, `TryDock`, `Release` and `Capture` operations. Accept the ADR for any new writer, identity, location variant, shared type or protocol before implementation. Use DUO §4.1 command keys and receipts. Host checks assignment, mode, range and all affected revisions. Guests interpolate confirmed support-relative poses. A disconnect cancels pending holds. Keep the companion waiting or docked with its current load through the 1,800-tick return window. Only an authenticated resume can regain control.

On removal, expiry, voluntary departure or restore with an absent guest, extend [DUO settlement](SPEC-96-ground-coop.md#56-leaving-and-resuming) with that companion’s binding and payload. Reuse the durable world, participant slot and admission key. A present host may safely land the ride and clear a dock through the ordinary swept transfer. Leave the same companion at that location pending reassignment. Keep disputed goods and any containing case together in the source region. Send eligible personal equipment to the participant’s labelled return locker or sealed recovery bundle. If the ride is moving, the exit blocked or no safe destination exists, retain the binding, mass and unresolved slot. Retry on safe landing. A completed settlement replay returns the original receipt. Clearing a dock grants neither control nor ownership.

KEEP captures the binding, item graph, charge, support, location, pose, revision and settlement receipt or outstanding disposition at a committed tick. Restore after rides and inventory. Revalidate every reverse link before publication. An absent support allows a validated safe fallback. Conflicting item locations fail staging with an explicit diagnosis. Discard pending approaches and old command epochs.

## 7. Edge cases and failure behaviour

Two companions approaching one clamp yield one winner. The other waits. A sealed exit preserves the dock. A broken clamp and an exit on the same tick produce one release. Removing the grip under Bind cancels the crossing. A world reset clears Playground proxies. Reopening an Expedition never refills a cell or restores an item from a drawing.

## 8. Performance and safety

At most two companions in a shared valley. Budget 64 × 48 bytes per trail, 6 KiB total before overhead. Inspect one detour pair per tick. Reuse sweep buffers. Release views, subscriptions and pose history on teardown. Record CPU, allocations and repeated joins under [testing](../05-testing.md).

## 9. Tasks

### MATE-001 — Establish the optional companion and one shoe
- **Milestone:** M4
- **Tier:** frontier — ownership
- **Depends on:** WLD-023, HAUL-003, RIG-003
- **Do:** Resolve §6 and build the shared proxy, custody and opt-in path.
- **Files:** App/Drywake, docs/decisions, Tests/EditMode/App.
- **Acceptance criteria:** Fit all three devices separately. Reject a second item and 4,001 g.
- **Tests:** CompanionMountTests verifies transfer, interruption, identity and disabled baseline.

### MATE-002 — Compare rolling, gliding and climbing
- **Milestone:** M4
- **Tier:** frontier — locomotion
- **Depends on:** MATE-001
- **Do:** Implement §5.1 with distinct procedural poses.
- **Files:** App/Drywake companion motion and view, Tests/EditMode/App.
- **Acceptance criteria:** Complete ordinary following and demonstrate each limitation.
- **Tests:** CompanionTrailTests checks stair, void, removed grip and moving platform.

### MATE-003 — Dock and recover the same passenger
- **Milestone:** M4
- **Tier:** frontier — physical transfer
- **Depends on:** MATE-002, RIG-004
- **Do:** Implement §5.2 including damage and blocked release.
- **Files:** MotorPool, Valley, companion owner and view, Tests/PlayMode/App.
- **Acceptance criteria:** Same body and fitting survive boarding, separation and recovery.
- **Tests:** CompanionDockTests checks 16 kg delta, blocked sweep and velocity on release.

### MATE-004 — Present all three for an owner decision
- **Milestone:** M4
- **Tier:** frontier — comparative evaluation
- **Depends on:** MATE-003
- **Do:** Run §11 and record recommendation, trade-offs and any explicit decision.
- **Files:** docs/design/wasteland, docs/LEDGER.md, native proof harness.
- **Acceptance criteria:** Equal evidence for three candidates. Leave selection open if undecided.
- **Tests:** CompanionComparisonPlayTests repeats the route with each form and alone.

### MATE-005 — Finish and verify the selected companion
- **Milestone:** M4
- **Tier:** frontier — integrated acceptance
- **Depends on:** MATE-004, KEEP-006
- **Do:** Start production only after explicit selection. Integrate approved art, save and shared recovery.
- **Files:** ArtSource/Wasteland, App/Drywake, approved codecs, Tests/PlayMode/App.
- **Acceptance criteria:** One physical companion survives reload, disconnect and retrieval. Solo remains optional.
- **Tests:** CompanionJourneyTests covers two actors, disconnect on a raised lift, rejoin just before expiry, expiry with a blocked exit, disputed case, full locker, duplicate settlement on restore and an independent native drive.

## 10. Open questions

| # | Question | Default | Decider |
|---|---|---|---|
| 1 | Heel, Vellum, Bind or defer? | Defer production until the comparison and explicit selection. | Owner |

## 11. References and playable evidence

Read the local second gallery with `git show 115e12f0:docs/design/wasteland/exo/second/index.html`. From the Switchyard steps traverse scree, a drainage gap, a low doorway and a moving deck. Change one fitting, dock on Keel, drive into dusk, eject, break the clamp in a separate run and retrieve the load. Compare uncut native footage, snags, lost time, lamp readability, camera obstruction and custody traces across candidates. Label staging and remaining owner judgments. Leave the original study intact.
