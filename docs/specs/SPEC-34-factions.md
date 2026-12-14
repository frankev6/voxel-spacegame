# SPEC-34 — Drywake · Road crews

| | |
|---|---|
| **Status** | Proposed after the solo MVP. Numbers below are first playable defaults. |
| **Area code** | CIV |
| **Module(s)** | Game.App.Drywake, existing Game.Input actions and test assemblies |
| **Depends on specs** | [SPEC-94](SPEC-94-wasteland.md), [SPEC-98](SPEC-98-living-valley.md), [SPEC-97](SPEC-97-physical-salvage.md), [SPEC-96](SPEC-96-ground-coop.md), [SPEC-06](SPEC-06-world-saves.md) |
| **Milestone** | M4 |

## 1. Purpose

Drive south at dawn and pass a hauler with an empty rack. Cut across the dunes. On its return the same machine carries cable reels above a bent mudguard. Near the water, a waiting repair cart has unrolled a strip of blue canvas. A missing bridge joint explains both the delay and what someone here needs. Let the Diver follow the truck, offer help or take another road.

## 2. Scope

**Playground** keeps its quiet start, all ten pitches, unlimited building, three enamel finds and optional **T** patrol. No automatic pursuit or standing ledger follows a free drive. Use a separate disposable Expedition fixture while building CIV. **Expedition** adds three road groups, routine travel, small favours, exchanges and local responses to explicitly accepted risky work. Players can visit every region peacefully from the start.

SPEC-99 owns job consent, incident triggers, specific alarm escalations, prizes and completion. SPEC-35 owns supply, prices, settlement and progression. This spec supplies ordinary movement, identification, response, crew memory and the physical post. Use fixed local fixtures for missing consumers. Never grant permanent rewards from a fixture.

## 3. Decisions

- One shared world standing per crew, from −3 through +3, initially zero. Remember the responsible participant separately. Two players travelling together share consequences at a counter. Only witnessed participants in an active incident draw a chase.
- Crews compete over resources. Their rivalry appears in queues, missing deliveries and requests for help. It never starts an unsolicited fight or makes a road impassable by decree.
- A named territory follows a route and its service stops, independent of [streaming squares](SPEC-98-living-valley.md#51-stream-detail-without-losing-a-road). Alarms belong to the affected crew and territory. Preserve a clear Switchyard and an ordinary path home.
- Run decisions at 60 Hz on Solo or Host. Menus on a connected peer never advance, freeze or reset a timer. Solo pause freezes it. No offline catch-up. Obtain an accepted ADR before adding authority, a writer, shared API, packet, package or reference. Preserve [current ownership](../01-architecture.md#8-state-ownership-single-writer).

## 4. Data model

Store versioned definitions with stable content IDs. Use persistent instance IDs in the world and integer ticks and distances in decisions.

| Record | Information to retain |
|---|---|
| Crew and post | Crew ID, territory polygons, road priority, post and alternate stop IDs, fixture grids, local use points, service schedule, badge, lamp pattern and supply categories. |
| Road segment | Directed endpoints, intermediate points in millimetres, level and support grid, swept width and clearance, grade, speed ceiling, turn radius, turnout and optional fallback. Track the specific support revisions touched. |
| Traveller | Crew, driver ID, rig ID, current assignment and cycle, ordered stops, selected segment and distance, next decision tick, hold reason, alternate attempts, seat and plan revisions. Store cargo references only. |
| Incident | Unique world event and crew, territory, cause, phase, entry and deadline ticks, evidence keys, optional witnessed actors, last confirmed place and tick per actor, assigned wardens, disputed ItemIds and outcome revision. |
| Memory | Standing, changed tick and reason per crew. Unique resolved outcome keys, active service offers, site and rig scars, repair status, stock quote references and receipt IDs. |

The Valley schedules crew intentions. DriveSimulation validates control and resolves movement. Badlands answers support. MotorPool owns fittings and damage. HAUL owns item locations. The proposed incident record holds a single accepted sequence of phase changes. Job code requests transitions against its revision. The chase, post, HUD and audio consume the same result.

## 5. Systems and play

### 5.1 Three reasons to be on the road

Use the following XZ anchors in metres for a first survey. Measure Y and swept clearance from live support. Keep the cistern, inland-sea entrances, pier, wind bowl, Hanging Yard and outer lap usable. Adjust a conflicting stop and record its final position before freezing the layout. Route a separate slip lane past each counter with room to turn the visiting rig.

| Crew | Daily work and first road | Recognisable details |
|---|---|---|
| Sounders | Salvage cable and castings. Leave the scale at (312,−238), run east via (458,−261) and (588,−198), climb towards the east shoulder of the wind bowl at (626,39), collect at (577,114) and return south via (414,−52). | Eight-wheel Breakwater variant, asymmetric reel forks, split cream circle, two hollow knocks. An empty fork frames sky. With cargo the rear suspension settles. |
| Lockkeepers | Check intake levels and bring ceramic seals from a dry counter at (−370,555) to the pump house near (−450,480). Return east beside the causeway, then circle north around the cistern. | Four-pad inspection sled, three descending gauge slots, ribbed blue steel canopy and three quick lamp steps. A dripping roof returns for repair. |
| Stitchers | Mend yard cables and mark washouts. Leave the spool bench at (−356,−150), inspect the quarry shoulder near (−244,−117), then visit the broken viaduct via the west scrub. Return along the higher dry line. | Short four-wheel cart, crooked diagonal stripe and canvas roll. Two poles lean over a damaged road, with a stitched banner visible from either direction. |

Start the Sounders at tick 600, Lockkeepers at 1,800 and Stitchers at 3,600. Wait 900 ticks at a work stop and at least 1,800 at home after unloading. Vary the next assignment with actual unmet requests. A Sounder load needs two intact rack stops. A missing delivery leaves the Stitchers' empty cradle visible next cycle. Never refill cargo on a timer.

The Sounders want the last coil at the shared weighing bay. The Stitchers have priority while a washout is marked. Park the hauler in the pullout, raise the cart's striped vane and invite the Diver to carry a loose end to the inspection hook. Completing this ordinary service advances only Stitcher standing. The Lockkeepers offer a dry detour after a flood. A crew can delay another without transferring blame to the player.

### 5.2 Working travel AI

[DriveSimulation.Step](../../Assets/Game/App/Drywake/DriveSimulation.cs) currently checks the active driver. Generalise the input decision per rig. Give each road rig its own identity, registered body, real driver socket and one controller. In CIV-003 exercise loading with two pre-mounted HAUL fixtures until physical racks integrate. Keep factory pitches intact. An AI driver occupies no human connection slot. Revoke its commands immediately on loss of the driver fitting. A passenger, visiting Diver or job camera never supplies a second steering command.

1. Build a directed road graph from driven centre lines. Record layer at each sample so the upper bridge and tunnel never intersect in the graph. Exclude edges with inadequate support, loaded height, width or tested turning radius. Replan at a stop, affected revision, weather restriction or unresolved blockage. Choose least estimated travel ticks including queue delay, then lowest segment ID. Stable ordering breaks equal paths.
2. Use [CircuitPilot](../../Assets/Game/App/Drywake/CircuitPilot.cs) as an analogue input example. Supply steering, throttle and brake each tick through ordinary suspension and contacts. Start with lookahead of 0.7 seconds clamped to 4–18 m and loaded road speeds of 12 m/s on open flats, 5 on bends, 2 at a post. Measure stopping distance with the actual load. Check the swept lane through the longer of that distance plus 4 m and lookahead. Slow for wet approaches and stop short of a missing support.
3. Reserve one narrow segment at a time by arrival tick, road priority then traveller ID. Release on rear clearance or cancellation before entry. A human has physical right of way. If blocked, brake, signal with the vane and yield. At 300 stationary ticks probe a reverse path to the last turnout. Back out only with clear support and an empty swept corridor. At 900 ticks try an alternate. With none, mark stranded and offer assistance. Retry after 600 ticks or a relevant change. Never reverse into a Diver or teleport past a cut.
4. Keep all three working rigs physical for the first release. Pin swept regions even when both Divers leave. Continue contacts, rack load, parking and damage. A remote return finds the same traveller on the same clock. On arrival require speed below 0.5 m/s inside the marked bay for 60 ticks before any transfer. Validate the receiving socket and real supply. Leave a rejected load in place.

Prove independence by watching from a stationary Diver on the bank. Then ride on the deck, jump off, cut the next bridge, drive away and return with the needed repair. Reopening the road must clear the blockage once, let the same rig continue and preserve the damaged face.

### 5.3 Witnesses and pursuit

Resolve evidence after the affected action commits. A present crew member or active warden may identify a visible participating Diver. Test sight against committed cells and body poses. Record the event, observer, actor if known, place, tick and cause. An empty socket establishes a loss alone. A bystander, passenger, similar paint, map bearing, disconnected partner or the next visitor never fills an unknown identity. Deduplicate by incident and cause sequence. An ordinary collision, cut, boarding opportunity or optional patrol cannot start a raid.

Show status at the post and one line for participants. Pair every signal with a shape and caption. Enter at tick T and check expiry at T plus the stated duration. Process fresh evidence before timeouts, then publish once.

| Phase | Visible change | Transition |
|---|---|---|
| Quiet | Counter open, working lamps steady | A committed job incident starts Curious. |
| Curious | One raised vane, one short radio pulse | At 120 ticks, clear unsupported suspicion or enter Called on verified evidence. An explicit confirmed job call can advance earlier. |
| Called | Two raised vanes, local service paused | A warden joins a witnessed incident to start Chasing. Unknown culprit or unavailable wing stays local. Enter Cooling after 900 ticks without new evidence. |
| Chasing | Moving crew badge above the answering wing | Follow only confirmed participants. After 300 ticks without a fresh sighting enter Searching. |
| Searching | Broken badge and spaced call | Show the last known stretch. Reacquisition there resumes Chasing. After 900 ticks enter Cooling. |
| Cooling | Folding vanes and a descending chord | End pursuit. Reopen ordinary services after 1,800 ticks and return Quiet. Retain the outcome. |

Use the existing [WardenFlight](../../Assets/Game/App/Drywake/WardenFlight.cs) encounter path. Keep its three-member limit and separate practice state. In a chase, have one or two available wardens visibly leave the active post or escort, follow the confirmed ride and issue the familiar marked arcade challenge. Keep ordinary collision, damage and recovery. Resolve favouring the earliest incident then crew ID if a wing is already occupied. Queue the second call locally until expiry. No extra wing, appearance inside a player, damage to an uninvolved player or rewards for repeat recalls.

Territory follows a 100 m wide band around each crew's road plus a 90 m radius at its sites. Overlapping claims retain separate incident IDs. Add an explicit job extension when needed. Exclude the 100 m Switchyard refuge from road pursuit. Keep invited yard practice independent. A warden reaching the edge turns home. Enter Searching once all confirmed subjects have left. Changing seats, pressing T, leaving a vehicle or unloading a region never clears an incident. On foot offer return without directing arcade damage at the Diver. Losing all deployed wardens ends the chase in Cooling. Final prize ownership remains a job decision.

### 5.4 Giving back a disputed load

Mark a return cradle at the affected post and a second at its alternate turnout. Approach on foot and use **E** to inspect the actual disputed item within reach. Show its condition, existing custodian, destination socket, exact standing outcome and the job consequence. Hold Use for 36 valid ticks after confirmation. Check possession, supporting surfaces, rights, distance, item and socket revisions again at completion. A partner must release their own cargo. Never reclaim unrelated stock or installed parts.

A successful HAUL transfer and accepted job resolution produce one receipt. Enter Cooling when the last disputed item is resolved. If the player has no disputed cargo, offer **Stand down** at the marker to request abandonment under the job's rules. Outstanding freight stays where it is until resolved by its owner. A missing item, full cradle or refusal leaves custody unchanged and identifies the next valid return. If both posts are destroyed, use a marked, supported portable stand at the nearest intact work stop. The no-stock service below is always available.

### 5.5 Standing and barter

At a stopped post, walk up to the counter, hold Use to inspect, place the offered item in the input tray and review the outgoing item, condition, destination and terms. Confirm against a short-lived quote and both tray revisions. The same commit changes custody both ways. Leaving, cancellation, expired terms, a second buyer or a blocked output leaves the original arrangement. Before SPEC-35, test with a fixed one-for-one exchange of two distinct existing seal IDs.

| Standing | Visible consequence |
|---|---|
| −3 to −2 | Shutter over optional offers. Keep return, basic supplies and no-cost work available. |
| −1 to 0 | Ordinary exchanges. Show the last recorded outcome on the notice strip. |
| +1 to +2 | Offer the crew's next departure window and one local route sketch. |
| +3 | Add a crew stencil for this world and advance notice of the next priority load. Preserve learned sketches on later loss. |

A completed service earns +1. An identified, confirmed loss costs −1. A voluntary intact return before resolution leaves standing unchanged. Show a damage dispute before accepting a partial return. Apply the job's recorded outcome once. Resolve once per crew and job or service instance, clamp to range and show old value, new value and cause. An unknown loss leaves a scar with no personal penalty. Repairing a scar never erases a prior outcome.

At −3 with no machine or trade stock, walk the Stitchers' three inspection marks on foot and turn each surviving vane once, then return to the bench. At the other posts count three painted reel ends or set three gauge flags. Supply alternate marks on the portable stand if damaged. Make each route walkable with no pack charge. Start another service after 1,800 ticks so standing can always recover. Keep necessary supplies and first work accessible even during a closure through a neutral roadside stand.

### 5.6 Optional encounters and passenger play

Keep the three original arcade identities and Daniel’s charge-and-sweep rhythm. Record a clean stock run with Ballast, Kite and Splinter before changing cost or pacing. Campaign opponents are mechanical wardens with the existing game feedback. Human passengers and pilots never become valid direct targets. Occupancy of a marked ride does not confer the driver’s identity on a passenger.

For two-player game tests, let the driver offer an unclaimed fitting from the stopped seat panel. The passenger must accept and occupy a seat on the same live grid. Bind one controller per fitting by grid, fitting ID, seat ID and revision. Passenger look and game action edges apply only to the loan. All throttle, steering and recovery remain with the driver. The driver’s cycle list excludes the loan. Show a matching seat-colour token and shape on both displays. End the loan on voluntary release, dismount, change of seat authority, damage, disconnection or invalid support. End the current visual effect through the existing owner exactly once. Preserve cooldown on the surviving device. No second shot on transfer or reconnect. Host routes accepted game events through WardenFlight, never a guest animation hit. When a player is on foot, use the shelter and return paths in §5.3.

Check each of these under clear daylight, mid-transition and night, with sound muted and reduced motion enabled.

| Situation | First balance target | Change if it misses |
|---|---|---|
| First contact at a road bend | One clearly marked response and an unobstructed alternative exit. Give at least 90 ticks from first readable warning to the first hostile game pulse. | Fix occlusion and camera or move the trigger before retuning. |
| Ordinary escape with a full rack | From the same save an unarmed driver can disengage by taking either the serviced tunnel or a second surveyed bypass. | Check pursuit eligibility, moving contacts and tyre loads. Never require a particular mount. |
| Practice with three different rides | A new tester describes the difference between rapid flashes, burst travel and a committed sweep after trying them. Changing seat cannot reset charge. | Inspect anticipation, recovery cue and input edges. Preserve the existing playable identity unless a new playtest justifies change. |
| A player chooses to engage | Offer one readably marked wing first. Reinforcement consumes the existing wing limit. Loss of optional hardware should still leave a chance to recover the vehicle. | Log the first irrecoverable hit, prior warning, escape opportunity and remaining drivable contacts. Change one variable and repeat. |

Measure the ratio of successful unarmed returns, player damage from the first exchange, engagements without readable warnings, mistaken friend attribution and failed disengagements. Record attempted routes including failures. Escalate a compulsory fight, loss of control or a duplicate receipt as a functional defect. Use the other numbers as tuning evidence.

## 6. Public API and handoffs

Keep proposals internal. Expose read-only road occupancy, stop and incident revisions to jobs. Accept verified event requests and return transition reasons. A job retains its own objective state. Use DUO command keys and committed receipts. KEEP captures route progress, incidents, scars and standings in DLIF, linked rig and item state in DRIG and DITM, unique service and exchange receipts in DLOG. Restore absolute deadlines against the world tick.

## 7. Edge cases

- Commit unknown loss at tick 800. Save at 919. On reload expect Called at 920, Cooling at 1,820 and Quiet at 3,620. Keep the neighbouring post quiet. Delivering the same evidence twice never resets the deadline.
- If both Divers leave, keep the loss, elapsed clock and standing. A returning participant uses the durable participant binding. A new guest never inherits another's identity.
- Leave a visibly empty rack, patched guard or dark gauge after loss. Preserve changed geometry until a real repair or delivery. A replacement receives its own ID.

## 8. Performance

Start with three routine rigs and one answering wing. Measure one populated bay, three separated travellers and a simultaneous replan under [the performance policy](../06-performance-budgets.md). At 64 bytes per sample, 4,096 road samples cost 256 KiB before edge lists. Cache validated corridors by revision. Release claims, subscriptions and buffers on teardown.

## 9. Tasks

### CIV-001 — Define road groups and incident ownership
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-023
- **Do:** Define §4 records, validation and required ADRs.
- **Files:** Drywake definitions, Valley, ownership fixtures.
- **Acceptance criteria:** Three stable crews resolve independently of load order.
- **Tests:** Reject duplicate posts, orphan roads and stale incidents.

### CIV-002 — Place three working road circuits
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** CIV-001, WILD-001
- **Do:** Survey §5.1, build stops and mark bypasses.
- **Files:** Basin, road fixtures, crew presentation.
- **Acceptance criteria:** Drive all circuits manually with their loaded envelopes.
- **Tests:** Check grades, turns, overhead gaps, two-way traffic and night badges.

### CIV-003 — Run independent physical drivers
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** CIV-002, WILD-002, HAUL-004
- **Do:** Implement §5.2 and routine loading.
- **Files:** DriveSimulation, GroundSession, MotorPool, traveller fixtures.
- **Acceptance criteria:** Three drivers work concurrently. Block, divert and resume the same loaded hauler.
- **Tests:** Lost seat, broken road, blocked reverse, cold region and player aboard.

### CIV-004 — Distinguish a loss from an identified actor
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** CIV-003
- **Do:** Resolve §5.3 with synthetic accepted job events.
- **Files:** Valley, incident evaluator, HUD and tests.
- **Acceptance criteria:** An unknown loss reaches Called with no chase.
- **Tests:** Bystander, duplicate evidence, tick boundary and two territories.

### CIV-005 — Answer a call and accept surrender
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** CIV-004, DUO-007
- **Do:** Implement pursuit, search, return and cooling.
- **Files:** WardenFlight, WardenView, post controls and actor fixtures.
- **Acceptance criteria:** Return one disputed load while preserving partner cargo and practise separately in Playground.
- **Tests:** Missed sighting, refuge, full cradle, dropped claim and concurrent calls.

### CIV-006 — Remember service and operate barter posts
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** CIV-005, KEEP-004
- **Do:** Implement §5.5, durable outcomes and shortages.
- **Files:** Post UI, HAUL adapter, KEEP participants and exchange fixtures.
- **Acceptance criteria:** Recover from −3 on foot and revisit a damaged hauler after reload.
- **Tests:** Race two buyers, reject a stale offer and replay the service receipt.

### CIV-007 — Verify a complete road day
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** CIV-006, DUO-008, WILD-003
- **Do:** Complete §11 and independent system review.
- **Files:** Native routes, App tests and field guide.
- **Acceptance criteria:** Confirm one continuing world on Mac and Windows.
- **Tests:** Compile, integrated EditMode and PlayMode, packed audit and native drives.

### CIV-008 — Share the encounter without taking the wheel
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** CIV-007, DUO-010, RIG-006
- **Do:** Implement the temporary passenger role, release paths and readable balance trials from §5.6.
- **Files:** DriveSimulation seat owner, WardenFlight, PilotHud, App input and native paired QA.
- **Acceptance criteria:** A passenger uses the shared game fitting without steering. A solo unarmed crew can withdraw. Loss of the grant ends the effect without resetting cooldown.
- **Tests:** PassengerRoleTests competing leases, dropped peer, seat removal and stale events. Compare three stock runs, a loaded escape and a quiet route under a real two-player session.

## 10. Open questions

Does a shared consequence make sense to the unwitnessed partner? Start with shared standing and individual identification. The lead checks whether each player can explain a one-point change at the counter.

## 11. References and proof

Follow [the player evidence rules](../05-testing.md). Film an unobstructed departure, blocked return in a front, missed delivery and subsequent service. Show the same rig's marks after reloading. Record travel ticks, cargo IDs, actual distance and support revisions. In a separate paired run repeat a loss unknown and witnessed. Show the second player's quiet neighbouring post, the surrender receipt, standing before and after and one later departure. Label fixture jobs, skipped travel and any unavailable live integration. Recheck the free [Playground](../QA-PLAYGROUND.md).
