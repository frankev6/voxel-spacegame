# SPEC-97 — Take the part home

| | |
|---|---|
| **Status** | Proposed implementation after the accepted solo MVP. Values are initial fixtures. |
| **Area code** | HAUL |
| **Module(s)** | Game.App, Game.Voxel, Game.Data, Game.Net |
| **Depends on specs** | SPEC-94, SPEC-12, SPEC-13, SPEC-25, SPEC-95, SPEC-96 |
| **Milestone** | M4 · see [playable sequence](../ROADMAP.md) for release order |

[Start here](../POST-MVP.md) · [Current writers](../01-architecture.md#8-state-ownership-single-writer) · [Acceptance](../05-testing.md)

## 1. Purpose

Find a damaged lift pad, decide what to leave behind, transport it and recognise its scratches under the next machine. The most important proof is that the thing recovered is the thing driving you up a bank. If a number increments and the original still sits in the sand, the feature fails.

## 2. Scope

Playground keeps its unlimited catalogue, original three paint lockers, experiments and reset. Expedition starts from a separate new world and charges stock for items and repairs. Develop in a disposable Expedition fixture until KEEP can load safely. Moving a thing between hands, ground, rack, pack, machine, store, tow and prize sites is one system. No omnipresent backpack, rarity dice on reload, automatic deposit on crossing the yard or remote inventory for field fitting.

## 3. Decisions

### First recovery, called Dead Weight

Use the existing sand ferry at LostFreight.Origin(1), (498,12,110). Keep its enamel seam. Build a distinct service cradle under the aft lip from local grid coordinates. Define site frame relative to that origin, +Z out towards the approach if clear. Check the real approach in both directions and record the final transform before freezing the site version. Place two diagonal Trestle clips, one exposed orange latch and a cast rail shaped exactly like the vacant rack in the yard. Show the underside of a scorched pad through the gap. Leave a 1.75 m side opening, a sloped drag rail and a reachable back way to the upper latch. At night the missing tooth of the rail is silhouetted against the pale salt. Inspect without HUD.

Follow torn tread marks or the abandoned cable, step down into the cavity, uncover either clip by cutting the surrounding rock and use the latch. A careful player unfastens the clips one by one. A rushed cut drops the pad down the rail with physical damage. A direct hit on the pad can ruin it. First fixture has 52 of 71 HP, a crescent paint scar, definition matching GarageDesigns.Pad, a 6×2×6 cell footprint and mass 44 kg. The pad is 1.50 m wide. Run the rail straight through the 1.75 m opening with 0.125 m nominal clearance on either side. Stop the loose pad square outside, away from the paint seam. Give the 4 m wide carrier a level 5×6 m reversing apron and a clear rail-to-rack sweep. If a broken clip drops it off the stop, let the player tow it out from the other side. A Diver cannot hand-carry it. The empty service rack on the tutorial build is the answer. No special mission state is needed.

There are two other worthwhile pickups. A 6 kg relay at the cable crawler fits a survey case and gives a bench recipe. An 8 kg ceramic seal behind the receiver can replace a spent repair kit at the home bench. Each site has a distinct shape, an intact route, a destructive shortcut and an empty state. A single-use material produces exactly one consumed record. A recovered device remains usable.

## 4. Data model

### Proposed custody model

Give every transferable fitting, structural piece, supply package, case and prize a nonzero persistent ItemId, unique within WorldId. Use monotonic allocation from the approved identity domain. ItemId survives transitions. A Fitting.Id is a separate live installation identity, a SlotId identifies plan intent and a definition identifies a type. Never index custody by any of those three. Store integer grams, HP, charge in watt-ticks, thermal trip, device counters, paint/wear key, origin site or craft transaction, revision, location union, last safe transform and provenance. Compute gross mass from the definition and children exactly once. Author explicit gram values in the catalogue.

| Exclusive location | Locator and authoritative detail |
|---|---|
| Site | Site instance and mount. Keep severed clip mask and site revision on the site. |
| Loose | Body ID with pose, velocities, sleep and last safe regional coordinates. Tow is a constraint on this body, never a second owner. |
| Hand or pack | Actor and grip or named face. Case contents reference the containing item. Only cases accept cargo, never another container. |
| Rack or store | Persistent fixture ID, integer socket. One physical occupant per socket. |
| Installed | Grid, installation ID and occupied footprint. MotorPool owns live health and local transform. Resolve current health and energy during detachment and capture. A spent battery stays flat through remove, save, load and refit. |
| Home installation | Bank, fixture and installed cells, including hoist pads and intact structural slabs. Match DBAY and DREG. |
| Contained | Case ID and one named pocket, or optional companion ID and its one shoe. No nested containers. |
| Recovery | Named regional bundle, fallback basket or return locker ID and slot. Preserve parent and payload at their actual region until collected. |
| Process | Station and job ID in escrow. The job names the reserved output space. |
| Spent | Terminal ID, reason, transaction and optional replacement IDs. Never install or grant a spent ID. Compact only past the durable replay horizon while preserving allocator and site exhaustion. |

A master location record is the authority for uniqueness. Equipment, supports and storage expose checked reverse indexes. If indexes disagree, reject the change and preserve diagnostic state. At every commit assert one location per live ID, one occupant per socket, no cyclic parent chain, no unbound physical occupancy and no item in two worlds. Free Playground stock uses a separate sandbox identity domain and cannot enter Expedition.

## 5. Systems, services and flow

### 5.1 Transaction rule for every transfer

1. Build an immutable DUO command containing actor, operation, item ID, source and target locators, optional rotation, and expected revisions for every affected parent, item, body and site. Capture the offer and target again at completion of any hold. Resending a request must retain its key.
2. At the authoritative tick deduplicate and check all revisions, rights, distance, occupation, capacity, support and sweeps. Reserve every affected container, in increasing ID order, for the duration of this commit only. Compute candidate new assemblies and all output IDs without consuming the allocator. An already changed target fails the entire operation. Never patch over a newer revision.
3. Validate transformed bounds, new centre of mass, seat and tyre clearance, body count and collision placement including pending outputs. On failure discard all scratch and return a precise reason to the affected actor. Old load stays attached and HP, pose, stock and plan remain unchanged.
4. Publish one commit containing all old and new locators, changed masses and support invalidations, parent and item revisions, conditional plan edit and site exhaustion. Each affected object advances one revision per atomic change. Replace fitted shapes before the next probe. Notify views, discovery and progression from the receipt only. Retry returns that same receipt. A later impact can dislodge the item as a separate event with a new revision.
5. For a storage-to-build batch reserve all listed IDs. Either fit the whole approved diff or return a shortage list. Replacing a damaged unit requires space for the original. An undo is a new validated transfer. Never recreate an item from the visual blueprint.

**Inventory and shortcut boundary.** The proposed [inspection and shortcut trial](SPEC-65-player-experience.md#expedition-shortcut-trial--proposed-in-wld-029) reads the holder, item and revision. Only a successful physical handoff can change them. A marked part on a distant stand remains there.

### 5.2 Weight and volume

Hold E for 36 valid ticks to free a clip, 18 to release an open socket. Use a wheel of labelled actions only for multiple operations on the same target. Releasing early preserves completed clips but resets this hold. One-handed packages up to 8 kg and 2×2×2 cells use the off hand. Larger loads through 18 kg and 3×3×3 require both hands. Compare all dimensions after legal orientation. A stowed item may use any of the 24 rigid orientations that clears the container and its approach. Recheck the stricter device mounting orientations when installing. The mounted hand load blocks cutting and building when two-handed. Put cargo down to board unless it fits a free compatible case with explicit confirmation. An occupied pack retains the limits of DVR. E on an empty surface previews the nearest stable drop. No valid drop means keep holding.

The 8 kg rack occupies 6×1×6 structural cells. Reserve a separate 6×2×6 cargo volume above it, one item, 80 kg gross cargo. Show empty rails, projected clearance and a latch band crossing the loaded part. In Expedition the 751.68 kg cargo starter weighs 795.68 kg with the pad, excluding people and other payload. Compute combined centre from old mass moments and the rotated item at the actual socket. Remove the separate loose body only at latch commit. Restoring it on release inherits linear plus angular point velocity, with the corresponding reaction through the shared impulse path. Off-centre loads should compress the nearer wheel line and alter braking. Test the reverse sign by mirroring the rack.

A spring loading shoe on the rack can pull a loose piece over the rail. Require relative speed below 1 m/s and a clear final sweep starting within 1.75 m of the open end. E on the latch shows the candidate. Hold for 45 ticks while stopped to slide along the validated path. Project only the preview until commit. Movement or obstruction cancels. For a moving prize use a relative-speed test against the moving deck. Free the item if its stand loses support. A loose part remains solid while in transit.

**Unload a heavy piece.** Reverse the loading shoe with the receiving stand or a rolling jack locked in alignment. The carrier rack at (−3,1,−10) holds the pad over Y [2,4). The installed pad under the same deck has minimum (−3,−2,−10). Slide aft until the entire part clears the deck at Z −10, lower on the external jack, then slide forward underneath. Sweep the three segments and the final joining face, including jack, wheel travel, rails and adjacent players. Lock both endpoints and require a clear service pit or raised chassis. Keep cargo in the source through the preview. Abort to the original state if movement, contact, source revision or power invalidates the path. A tipped load on a manual cart follows the same path from floor level. A late cut that actually destroys the source releases one loose piece on that tick. The visual slide is never another physical copy.

**Switchyard path.** See [the measured stand proposal](SPEC-15-switchyard.md#511-deliver-the-first-pad-without-hand-carrying-it) for the actual side-entry alternative at the trench. Never attempt the through-deck shortcut. If a player is mid-transfer on the manual stand, keep that physical socket as the single source until the new endpoint accepts.

### 5.3 Tow and recovery

For overweight or awkward loads fit a 2×2×2 winch (8 kg, 48 HP) and a 1×1×1 lug (1 kg, 26 HP). Both fit exposed structural faces and come with the Expedition starter stock. Provide an integral eye on the pad. The hand-cranked trolley has an integrated winch. On the rack shoe place the winding anchor 0.5 m inboard above the lip. A 2 m straight taut line can then place the eye 1.5 m from the lip, inside the 1.75 m capture range. Check the actual 3D distance and sight line. Release any constraint in the final latch transaction. E connects within 2 m with clear view. Select **Reel in**, **Pay out**, **Hold** or **Release** on the lug or the contextual drive panel. Starting length equals separation clamped to 2–12 m, change at 1 m/s. Define d as anchor distance, v as separating speed between anchor points. For d ≤ length output zero. Otherwise use max(0, 1800 × (d − length) + 240 × v) N. Cap applied tension at 4 kN, convert to impulse with 1/60 s and submit equal opposite point impulses once. Break after six consecutive ticks of uncapped force above 4 kN. Reset the counter as soon as it slackens. A blocked cable stops reeling and shows the snag. After 30 obstructed ticks release with a clank, never pull through a wall. Cut endpoints release immediately. No chained tows or cyclic graphs. The load can collide, attract a patrol through a noise event and roll back down a slope. Permit hauling a disabled empty chassis by the same rule.

### 5.4 Repair and loss in Expedition

Intact removal costs time and preserves condition. Deliberate removal clears plan intent. A crash clears live occupancy but leaves the intended slot. Above zero HP, detached components become recoverable items even if their cosmetic fragments expire. At zero HP retire that item once. For an ordinary fitting issue a sorted scrap result below crafting cost. For a pad issue one new ruined-core ID instead, tied to its origin lineage. Rebuilding consumes the core once. No simultaneous scrap or free spare. No new pad also appears at the original cradle.

G then 1 rights the vehicle with all damage. Expedition G then 3 opens a quote only while aboard or within 2 m of the same visible physical rig. Never use Last to bring a remote rig to the player. Audit RoadContact.Recover for both G then 2 (return to a free pitch) and G then 3 (repair). Reject home relocation of any vehicle carrying contested equipment, a tow, a passenger or freight, including cases and companion loads. Custom builds use their saved pad locator, never a stock design index. Patch a present fitting with an eligible supply or consume a compatible replacement for a missing part. Show condition and custody before confirmation. Require nearby stock and safe placement. No rare replacement means a highlighted missing part, never a silent downgrade or cloning. Offer **Repair available only** as a separate explicit selection of a recomputed batch. Confirmed recovery to a clear spot nearby releases tows and leaves loose freight where it fell. Forbid loaded relocation across a raid boundary. R returns the body after dropping hand cargo and contested pack items safely at the departure point. A free reset exists only in Playground. Preserve the original key behaviour there.

## 6. Public API and integration boundaries

Introduce an internal transfer coordinator assembled by Valley. The proposed ownership addition requires an ADR before implementation. It validates location changes and delegates to MotorPool, world and actor owners as a single tick operation. It cannot write ECS impulses, poses, inventory from the HUD or disk. Give persistence a read-only committed snapshot and networking exact accepted transitions plus correction state. Wreck structure belongs to Badlands. Do not extend the three-element enamel arrays to represent item ownership.

## 7. Edge cases and failure behaviour

| Failure | Expected outcome |
|---|---|
| Two actors release the same latch | One receipt changes custody. The other sees who took it and loses nothing. |
| Catch a loose part on the exact tick its support breaks | Resolve by committed tick order. Once loose, a stale site request cannot move it again. |
| Tear away a rack containing a case | Detach the rack group once, keep the case parent edge. If the rack breaks completely, release its one child at its last safe pose. |
| Lost below bedrock or unloaded region | Sleep by region with a persistent map trace. If invalid, relocate that same ID to the last safe local shelf, then the site’s recovery basket. Never respawn another ID. |
| Last means of transport lost | Walk or return empty to borrow a basic service trolley with an inseparable winch. It cannot be dismantled, sold or banked. If lost, recall the same empty ID to the permanent apron after releasing the tow and any load in that region. Refuse occupied recall. A destroyed stand never strands the trolley. |
| Disconnect or expire | Cancel unfinished holds. Drop hand cargo once at support velocity, leave latched stock and installed gear committed. At guest expiry settle the pack to the DUO return locker. A disputed item first drops at the last safe local shelf or region basket, never at home. |
| Crash after pickup, before delivery | Restore the last whole snapshot, including the source seam and custody. A discovery log alone never pays out. |

## 8. Performance and resource lifetime

Cache total grams and moments by revision. Sleep loose bodies outside active regions. Keep persistent locations separate from disposable shards. First sizing fixture 2,048 live items at a target 128 bytes fixed data each (256 KiB excluding indexes, snapshots and variable payloads). Measure actual retained heap and maximum active shapes along the tow route. Bound reactivation per tick without allowing a sleeping pickup to become intangible.

## 9. Tasks

### HAUL-001 — Define the custody transaction and enforce uniqueness
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-023, RIG-001, DUO-001
- **Do:** Model all locators, grams, revisions, staged changes and immutable result. Record ownership ADR.
- **Files:** Valley, proposed custody adapter, EditMode/App
- **Acceptance criteria:** Move a single sample through all legal locators and retire it. Snapshot before rejection equals snapshot afterwards.
- **Tests:** SalvageCustodyTests including duplicate sequence, impossible cycle and spent ID.

### HAUL-002 — Expose real salvage at three sites
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** HAUL-001
- **Do:** Add cradles and clips without changing three enamel rewards. Persist local transforms in data.
- **Files:** LostFreight, Badlands, VoxelBank, site views
- **Acceptance criteria:** Unclip from either side, break support or destroy a pad. Each path yields exactly the expected object or core.
- **Tests:** SalvageSiteTests in all orders plus original DrywakeFindTests and on-foot inspection.

### HAUL-003 — Move items by hand and case
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** HAUL-001, DVR-004
- **Do:** Add grip, held shape, combined limits, hold cancellation, ground placement and case contents.
- **Files:** DriveDiver, DrywakePlayer, PilotHud
- **Acceptance criteria:** Legal package travels on the deck. One gram over the limit gives a reason and no mass change.
- **Tests:** SalvageHandsTests for 8, 18, 32 kg boundaries, buried grip, blocked drop and seat.

### HAUL-004 — Latch and spill rack loads
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** HAUL-002, HAUL-003, RIG-004
- **Do:** Implement reserved loads, loading shoe, mass recomputation, spill and support removal.
- **Files:** MotorPool, VoxelShape, DeckSurface, DriveSuspension
- **Acceptance criteria:** The 44 kg item latches at the approved dimensions and changes wheel loads. Tear away the rack at speed.
- **Tests:** SalvageRackTests for 80 kg, one cell overflow, mirror moments, point velocity, reverse unload and blocked final sweep.

### HAUL-005 — Tow an unwieldy load
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** HAUL-002, RIG-004
- **Do:** Implement both anchor sweeps, impulses and reel states with labelled feedback.
- **Files:** GroundSession, DriveSimulation, tow presentation
- **Acceptance criteria:** Tow over a lip, release and recover. Loose freight persists where dropped.
- **Tests:** SalvageTowTests zero slack force, separation sign, six overload ticks, obstruction, eye-to-lip transfer and cut.

### HAUL-006 — Make repairs and plans pay actual stock
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** HAUL-004, RIG-006, RIG-007
- **Do:** Diff current, desired and held stock by instance. Apply confirmed subset atomically.
- **Files:** Workshop, MotorPool, recovery UI
- **Acceptance criteria:** Lose an item then try repair without stock. A valid replacement uses one real ID. Playground remains free.
- **Tests:** SalvageRepairTests for collision during confirmation, replacement, spent ID and deliberate pull.

### HAUL-007 — Prove the full return solo
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** HAUL-005, HAUL-006, RIG-005, HOME-003, PROG-001
- **Do:** Run Dead Weight with rack then winch and test the emergency trolley.
- **Files:** Playable Expedition fixture, App PlayMode, native evidence
- **Acceptance criteria:** Same scorched item appears under the rig. A missed pickup and disabled vehicle still allow recovery.
- **Tests:** Uncut trip, counts at each transfer, repeated empty site and regression drive.

### HAUL-008 — Replicate transfers and recover dropped freight
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** HAUL-007, DUO-008, DVR-005
- **Do:** Transmit custody and affected masses together. Disconnect after each step.
- **Files:** App session bridge, Net transport fixtures, two players
- **Acceptance criteria:** A new peer sees the same item, location, condition and ride handling. No orphan on a dropped carry.
- **Tests:** SalvagePairTests packet loss, dual latch, tower disconnect, return through region seam.

## 10. Open questions and working defaults

Start with the actual Pad mass of 44 kg. Wrecks stay exhausted within the world. Regeneration is through distinct later sources, never by cycling away. Start with short single-ended towing and the manual ramp as independent solutions. Check whether a solo driver can load without a second person before adjusting time limits.

## 11. References and native proof

[Ferry](../../Assets/Game/App/Drywake/LostFreight.cs) · [Mass and footprint](../../Assets/Game/App/Drywake/GarageDesigns.cs) · [Workshop](../../Assets/Game/App/Drywake/Workshop.cs) · [Construction](SPEC-95-vehicle-construction.md) · [Pack](SPEC-25-diver.md) · [Original extraction idea](SPEC-93-extraction.md)

Record the cradle ID, part ID, condition, signed axle compression, live body count and new owner after every transition. Capture one continuous ferry-to-yard return, a deliberate spill and a second-player attempt to take the same piece. Replay each release one tick before and after removal. Show the new pad working under a loaded rig.
