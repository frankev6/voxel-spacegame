# SPEC-15 — A home made from the things you bring back

| | |
|---|---|
| **Status** | Proposed implementation after the accepted solo MVP. Values are initial fixtures. |
| **Area code** | HOME |
| **Module(s)** | Game.App, Game.Input, Game.Data, Game.Voxel |
| **Depends on specs** | SPEC-94, SPEC-06, SPEC-12, SPEC-13, SPEC-95, SPEC-97 |
| **Milestone** | M4 · see [playable sequence](../ROADMAP.md) for release order |

[Start here](../POST-MVP.md) · [Current writers](../01-architecture.md#8-state-ownership-single-writer) · [Acceptance](../05-testing.md)

## 1. Purpose

On the first morning the service hall has a dead lift and a wet inspection pit. On the fifth, the player can point to a light made from a wreck, a roof cut to clear a friend's tall build and a scoring mark where a loaded rack once fell. Every change should still be there when the cable street comes back.

## 2. Scope

Upgrade the existing walkable Switchyard in place. Keep free building and all ten parking choices in Playground. Expedition uses local stock, limited machinery and manual alternatives. Base editing covers excavation, reclaim, spanning, fixtures, work orders, paint, stowage, test tools and a voluntary defence event. No remote fleet control, idle production while offline, recurring rent, needs meters or offscreen damage.

## 3. Decisions

### The first twenty metres

Start with Switchyard.Spawn at (0,5,−12) and look for two visible paths. The upper stairs lead to the route table and a hole in the gantry overlooking the yard. The floor line leads to a striped receipt stand east of the inspection trench. In [Switchyard.Foundations](../../Assets/Game/App/Drywake/Switchyard.cs) the trench occupies X [−15,−13), Z [5,17), floor Y −2 m. Keep the north stair at Z [13,17) accessible from both levels. Keep the trench void, stairs, every bay’s swept access and Breakwater’s full exit. Survey the actual scene before committing new anchors. Mark each fixture origin with a placement ghost and save the clearances as a regression capture. Never solve an overlap by moving a stock vehicle out of the hall.

The first trip should end with a choice at this trench. Dock the 44 kg lift pad underneath the rig to improve a loaded climb, or slide it under the dead workshop hoist to expose the underside of a new design. The same serial and scar move between jobs. A manual jack makes either choice reversible. No stolen device is required to get a basic car out of the pit.

## 4. Data model

Use the existing 25 cm home bank, backed by stable region and address, plus versioned fixture records. Full terrain support remains with Badlands. Proposed Switchyard coordinator requests region edits, item transfers and committed work state. Its views never own stock.

| Record | Store | Recompute |
|---|---|---|
| Fixture | FixtureId, definition/version, root cell, orientation, anchor cells, HP, ports, ItemId and revision | Contiguous support, interaction volumes, circuit membership, lights and collisions |
| Store | Fixture, ordered socket locators, orientation and reserved destination | Occupants resolved by HAUL, free mass, swept access |
| Circuit | Source fixture, actual stored watt-ticks, manual priorities and breaker state | Reachable ports, connected group key (smallest fixture ID), grant list |
| Work order | JobId, initiating participant, recipe version, consumable IDs, retained target ID, escrow locations, output reservations, start tick, granted ticks, status and completion receipt | Remaining work and estimated duration |
| Home site | Modified bank cells, anchored decorations, occupied pad, manual transfer bed pose and socket, lift travel, clamp bindings, carried grid, last valid spawn candidates, resolved incident keys | Signs, prompts, reachability, contact caches and display order |

For the survey below use the centre of the bottom face for each fixture origin. Store its derived minimum cell and rotation. Integer half-open local bounds use width × height × length. Quarter turns rotate both footprint and operating clearance. Mark contact and access faces separately. Blocking a service face during a later build should warn and allow an explicit **Build anyway** only for optional maintenance access. Never allow overlap with people or a live swept machine path.

## 5. Systems, services and flow

### 5.1 What to build first

| Module | Cells and power at work | Concrete use and fallback |
|---|---|---|
| Receipt stand | 8×3×8, passive, clear 8×8×8 above | One 80 kg socket with integral hand-cranked transfer bed. Show weight, serial, condition and usable destinations. No deposit on proximity. |
| Salvage shelf | 14×8×7, passive | Four sockets in two rows of two. Each accepts 6×2×6 and 80 kg. Permit one stock bin per socket under §5.4. Require a clear front. Lose a support and contents fall as physical packages. |
| Hand bench | 6×4×4, passive | One order. Make basic structure or patches by holding Use for 120 productive ticks. Allow breaks and resume. |
| Powered press | 8×9×6, 12 kW | One current and two queued orders. Closed jaws show work, yellow shutters indicate blocked output. Only a powered press can rebuild a ruined pad. |
| Secured service feed | 12 kW shared | Fixed outside the editable bank. Manual breaker, no dismantling, sale or salvage. It can operate the starter press or lift independently of any vehicle. |
| Dynamo stand | 6×5×5 | Seats one recovered source. Use the RIG generation rating. Do not couple the building grid to a parked vehicle just by touching tyres. |
| Lift | Two recessed 2×4×16 rail units, 12 kW when moving and a working lift pad | Move a stopped, unoccupied chassis up to 1.5 m in 180 ticks for inspection. Mechanical lock on loss of power. Manual service jack gives 0.5 m clearance in 300 held ticks. |
| Task light / status flag | 1×2×1 at 250 W / passive | A cone shows an input hatch at night. A mechanical flag rises when someone returns. The press flips a striped plate when it finishes. |
| Route table | 6×4×6, passive | View job proposals, known bearings and field observations together. Lost panel is recoverable via the same journal in Tab. |

### 5.1.1 Deliver the first pad without hand-carrying it

These are proposed survey poses in metres. Verify the full swept volumes in the existing scene. Use the [RIG carrier](SPEC-95-vehicle-construction.md#52-reproducible-builds) and [HAUL loading shoe](SPEC-97-physical-salvage.md#52-weight-and-volume). Keep the existing bench at X −21…−18.75, Z 9…16 and posts at (−19,2) and (−9,2) clear.

1. **Reverse to the striped stand.** Start the stand at (−7,0,7), socket base Y 0.75. Back in facing +Z until the carrier grid origin is X −7, Z 11. The aft rack lip at Z 8.5 is 0.5 m from the near stand edge. The 1.5 m square pad fits on the 2 m square stand. Nominal rack bed height is 1.25 m. Check the measured offset against the shoe’s actual 1.75 m reach. Accept only a stopped, steady body. Show a reposition arrow when outside tolerance.
2. **Unload.** Hold E for 45 valid ticks on the shoe. Preview the pad sliding aft until centred above Z 7, then lowering onto the bed. The front edge at Z 7.75 clears the deck. Check the complete path. Keep the rack locked through the landing. Accepted transfer changes the 795.68 kg carrier to 751.68 kg and puts the same 44 kg item in the stand socket. A blocked drop leaves the load aboard. For a towed pad the bed extends over a clear floor loading mark centred at X −7, Z 5 and lowers side jaws to Y 0. A 6×2×6 pad resting on the floor has centre Y 0.25. Grip it from the sides, raise the base just above 0.75 m before crossing the stand edge and settle into the socket. Test the swept return with the tow released at handoff.
3. **Move a heavy item.** The stand includes a captive, manually operated transfer bed with telescoping side jaws, 80 kg limit, base height 0–1.75 m. Its fixture socket remains the single parent while extended. Use a marked service lane with a retractable support spanning the trench. Carry above the stand lip until clear. Hold Use at the controls to advance at 0.5 m/s. Release or obstruction stops and locks the bed at its actual position. Reverse on the same validated path. Permit one operator, allow stepping away and never require a second Diver. Reserve the full outgoing envelope including the jaws. Cancel before departure on an invalid route. After departure keep the load where it stopped. Loss of support releases it once through HAUL. Return the empty bed before receiving another load.
4. **Power the hoist.** Move the bed via Z 5.875 to a side socket centred at (−10,0.75,9) measured at the pad base. Place the hoist socket outside the tyre track. Dock a pad with positive HP and close the breaker. The secured feed starts wired to this socket and the press. A ruined core goes to the press first. The service lane must also reach the press and at least one shelf socket. Demonstrate each route from the floor and back.
5. **Alternatively fit the carrier.** With the lift down, park facing +Z with origin X −14, Z 9.5. Tyres centre on X −15.75 and −12.25, Z 7.5 and 10.5. Rail tops are flush at Y 0, spanning Z [7,11). Reserve their below-deck recesses when placing them. Lock the empty vehicle, raise it 0.5 m with the manual jack and keep it clamped. The transfer bed approaches laterally at Z 5.875, between the trench end and the rear wheel envelope beginning at Z 6.75. Centre X at −14, then slide forward to Z 7.75 under the rear deck. Approach low and raise the pad the final distance to the joining face. For deck underside height H the pad base is H − 0.50 m, nominally 0.75 m after jacking. Recheck the measured pose and reach. Reject misalignment or sag before transfer. Commit the fitting at local minimum (−3,−2,−10), withdraw the jaws, lower and release. The ride again weighs 795.68 kg with the rack visibly empty. Reverse the sequence to lend the same device to the hoist.

Reserve clear space above and below every crossing, including people in the pit, raised tyres and cargo. No route may sweep through the floor. Keep jaws within the 2 m trench opening, gripping from left and right so they do not project past the 1.5 m load along Z. Unfold the crossing support only while the lane is free. If the trench has been enlarged or the stand lost, use the portable jack with the reverse shoe at the outside apron. Distinguish moving an item from checking in a prize under SPEC-99 §5.3. A disputed item can rest on the stand. Check title and all case children before use. Refuse consumption, installation and remote recovery until settlement. Require the explicit accepted check-in for progression, including a stopped attached rack.

### 5.2 Construction and support

1. Stand at the floor and press B. Aim at a wall to switch to its grid. Hold the current target while rotating. Outline the selected bank, existing contact cells, support path, reserved cargo clearance and stock cost. Permit arbitrary changes to walls, floors, ramps and roofs. Keep at least one accessible emergency spawn outside the buildable bank.
2. Preview the connected component affected by a removal. Flood through face contacts across brick boundaries to actual foundations. The boundary of the edited area provides no support. Show the number of fixtures and loads at risk. One tap cancels an ordinary selection. A deliberate removal which would drop a loaded store requires a second confirm. A collision still causes immediate damage.
3. Apply cuts in committed order. Sever disconnected power links, stop moving equipment, release dependents and propagate support changes before the next sweep. A two-brick bridge with its last support pulled drops once. Detach decorative lights, ducts, handrails, cables and sounds from the same cells. A structural slab reclaimed intact returns its ItemId. A partial cut pays only the measured scrap yield.
4. Unoccupied material may be dismantled by an authorised builder. A guest cannot dismantle another player’s occupied lift, reserved input or active storage. Preserve a safe shared caretaking action if the builder disconnects. A removed stand’s contents fall to available ground or a named recovery bundle in that region, never vanish.
5. An editable garage can collapse. Test removing the spawn deck and cutting the pit wider. Search valid ledges then the permanent outside apron on next return. Provide a loose starter tool crate there containing only non-tradable hand tools, a manual jack and the service trolley stand. Loan the same tool identities on recovery. An empty trolley recall releases its cable and leaves cargo in its region. The permanent apron remains reachable after stand loss. Provide manual reconnection at the secured feed after cable damage.

### 5.3 Circuits and motion

Switch on the secured feed at the apron. Start Expedition with one passive stand, a hand bench, the powered press and the unpowered hoist awaiting its pad. Keep the feed, captive bed and manual tools out of crafting inputs. Connect through aligned power ports or conduit pieces. Rebuild only dirty connected components. Supply watt-ticks each fixed step from generators then cells. Resolve emergency stops, lift motion, press, then lights, ties by stable fixture ID. Grant full work or zero to machinery. Advance a recipe only on a granted tick. Return idle capacity to storage respecting RIG limits, break cycles with a visited set. Show requested, granted and deficit on the cut cable and the affected fixture. At 12 kW with one press and one task light, the press progresses, lamp goes dark. Add 250 W and both operate. Time of day affects visibility only.

Before a lift accepts a load verify all tyres or support bars overlap the platform, no pilot or passenger remains aboard, clamps are sound and the full intended path is clear. Offer a projected top pose. Acquire the grid as a moving support through the one existing body owner. Sweep each step including attached cargo. At an obstruction stop before contact and hold mechanically. Keep the clamp and pad sockets occupied through power loss, an abandoned hold, disconnect, pause and save. Refuse boarding, recovery, pad removal, dismantling or drive commands during a lift. Provide a hand-operated descent under the same clearance checks. Unlock only after zero travel, actual weight on sound supports and a clear exit for the jaws. On load restore travel and bindings first, resample supports and require a fresh press. A broken rail follows forced release at the actual point velocity. Do not grant a free landing or a second gravity integration.

### 5.4 Fabrication and repair

Select a recipe and show physical sources and destination before committing. Only usable local shelves, the receipt stand and current hands are candidates. Sort exact selected IDs first, then reachable matching stock by socket and ID. Preview and confirm the same IDs. Remote stashes and a teammate’s pack never count. A receipt stand can serve as output after moving the inputs to escrow. A full bay rejects before charging.

For [packet storage](SPEC-35-progression.md#52-the-physical-economy), use the 4 kg tare fixture bin. One shelf socket holds up to 60 one-kilogram packets, 64 kg gross. Index every physical packet by its own ID and slot in the bin. Reserve the whole required batch and check receiving capacity before dismantling. No nested containers.

Queue by stable job ID. Reserve inputs and every output destination together at start. A winch and lug require two free sockets. A blocked second socket refuses both. Move the selected items to process escrow only after validating the physical path into the station. Never source a disputed load, another job’s reservation or an unavailable guest’s belongings. Pause powered work on loss of supply. Before the first productive tick cancellation returns all original IDs. Later cancellation prompts **Work will be lost** and clears progress. Return the same IDs once to free original sockets or a labelled local recovery bundle. A removed station releases its escrow once. If blocked at completion retain escrow in **Waiting for space**. Revalidate the output and job revision on retry. Publish a terminal receipt once.

| Work | Successful atomic settlement |
|---|---|
| Fabricate | Consume quoted ingredients. Allocate only the [recipe](SPEC-35-progression.md) outputs. |
| Repair a damaged part | Retain the target ItemId, wear, charge and serial. Consume the repair material, apply the quoted HP gain capped at max HP and return the target. |
| Rebuild a destroyed pad | The original ID is already spent. Consume its one ruined core and required materials in the press. Create one replacement with fresh ID and inherited provenance. Never issue extra scrap or revive the spent item. |

**Shared workshop.** A disconnect cancels that person’s unfinished holds, clears their control and locks their moving lift or transfer bed. An accepted automatic press order stays in the shared queue. Preserve committed latches, escrow, assignments and reservations. Handle hand items once through HAUL. Allow either present player to stop equipment or lower a load safely. During DUO’s 1,800-tick grace, prohibit takeover of an absent player’s work. After expiry or explicit release, an authorised host may finish or cancel a shared order under its current revision. Reconcile through [DUO settlement](SPEC-96-ground-coop.md#56-leaving-and-resuming). Keep occupied escrow in the job. A cancellation returns shared material to its original sockets, personal items to the absent participant’s locker or sealed recovery bundle, and disputed loads to their source region. Retain unresolved custody and block participant slot reuse if placement fails. Never take personal gear as payment. On rejoin show the authoritative result, including any prior completion. Replaying a hold, disconnect or receipt cannot duplicate a refund.

### 5.5 Returning in company

For the optional test **Night shift**, invite the crew at the table once power runs. Show the affected practice yard and 20 seconds of warning. One wave of local game wardens disables exposed practice relays on the normal encounter path. Win by keeping either of two relays online for 1,800 ticks or restoring both before time ends. Lose both and the gate goes dark until manually reset. Reward the first completed practice with a paint diagram. No repeated stock payout. Use only player-designated practice loads. Never attack player stores while absent. A wrecked gate has a foot bypass and a passive reset handle.

## 6. Public API and integration boundaries

New fixture and work-order ownership needs a documented ADR. Compose with existing Valley, Switchyard, CableWorks, Workshop, VoxelBank and DeckSurface. HAUL owns movement of items. KEEP stores DBAY and affected DITM/DREG, including output reservations, control releases, outstanding receipts, bed travel and loaded clamps. The proposed queue may publish a work-state snapshot to DUO. The route board requests job state from RAID. Target stock queries must run against world state, never against rendered rack contents.

## 7. Edge cases and failure behaviour

An incoming peer at the instant a press finishes receives one coherent state. A power cut on the final tick stops work unless that tick already had a grant. Revalidate source and operating clearance after another builder places a lamp or deck. Test an occupied pitch, destroyed return crate, inaccessible storage, missing output destination and a broken support below a parked tow. Item recovery must preserve mass without allowing payment twice. Verify a working manual return path with every powered machine off.

## 8. Performance and resource lifetime

Use incremental circuit rebuild on topology revision and cached grants until demand changes. No per-frame scene-wide wire scan. First fixture 128 machines with eight ports each, two simultaneous work orders at separate benches and an eight-brick support cut. Report allocations, dirty-brick count, transient loads and time to the first valid collision probe. Never cull functional state with its visible shell.

## 9. Tasks

### HOME-001 — Map buildable home space and fallback
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-023, RIG-002
- **Do:** Survey clearances, one hand bench and receipt stand, fallback anchor and fixture records.
- **Files:** Switchyard, CableWorks, Workshop, PilotHud
- **Acceptance criteria:** Spawn after deck removal. Walk to a usable manual work surface. Drive all stock bays out.
- **Tests:** HomeClearanceTests with collapsed roof, buried trench and parked Breakwater.

### HOME-002 — Make home fixtures physical
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** HOME-001, HAUL-004
- **Do:** Place shelves, reverse the loading shoe and implement the captive transfer bed. Release decorations and stock on real support loss.
- **Files:** Badlands, VoxelBank, store adapter
- **Acceptance criteria:** Load 44 kg from Y 0, then from the rack. Check the same ID on the stand. Store a case, cut a bridge on a brick boundary and recover the same contents.
- **Tests:** HomeSupportTests last anchor, simultaneous cuts, full shelf, displaced item and blocked floor pickup.

### HOME-003 — Connect power and lift a real chassis
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** HOME-002, RIG-005
- **Do:** Add supply, priorities and mechanical locks, then the hoist and manual jack.
- **Files:** DeckSurface, fixture graph, DriveSimulation
- **Acceptance criteria:** Use the secured supply. Disconnect at half travel and reject a pad pull. Resume, land safely and transfer the same pad to the jacked chassis.
- **Tests:** HomePowerTests cycle, port mismatch, exact deficit, occupant, roof block, rail failure and the three measured pad paths in §5.1.1.

### HOME-004 — Build a transactional bench
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** HOME-003, HAUL-006
- **Do:** Reserve stock and outputs, run one manual and one powered recipe from PROG fixtures.
- **Files:** Station queue, HAUL, PilotHud
- **Acceptance criteria:** Two workers order the last kit. Only one order starts. Cancel and restart or break the station.
- **Tests:** HomeWorkTests escrow, retained repair ID, spent core lineage, 60-packet withdrawal, blocked second output, lost power, retry and support loss.

### HOME-005 — Persist the changed home and shared work
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** HOME-004, KEEP-006
- **Do:** Save the custom garage, interrupted work and lifted vehicle. Reject illicit guest overrides.
- **Files:** DBAY adapters, world snapshots, guest edit fixtures
- **Acceptance criteria:** Reload to matching stock, travel, topology, queue and clock. A new join sees the current hall.
- **Tests:** HomeReturnTests interrupted save, transfer at join, parked clamps, settlement at ticks 1,799 and 1,800, disputed inputs and empty fallback.

### HOME-006 — Give the rebuilt yard a voluntary night test
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** HOME-005, CIV-005
- **Do:** Add isolated practice bounds, explicit invite, timer, shutdown and one-time cosmetic.
- **Files:** Switchyard, route table, WardenFlight, cue presentation
- **Acceptance criteria:** No activity until the crew accepts. Leave during the practice and reopen with intact player goods.
- **Tests:** HomeNightTests deactivation, repeat reward and safe gate bypass, day and night footage.

## 10. Open questions and working defaults

Provisional defaults are a removable pad-powered lift, portable manual service, no offline work and explicit practice defence. Verify accessibility at all daylight phases before changing power demand. A confirmed world reset is a separate destructive action. Home repair never regenerates neighbouring player changes.

## 11. References and native proof

[Switchyard layout](../../Assets/Game/App/Drywake/Switchyard.cs) · [Construction](SPEC-95-vehicle-construction.md) · [Transfers](SPEC-97-physical-salvage.md) · [Saving](SPEC-06-world-saves.md)

Deliver one walk from spawn through a recognisably altered workshop, the same structure after returning from a trip and after restarting, a loaded rack collapse, a stopped lift during a blackout, and the original ten Playground bays. Record identity, kW and receipt overlays separately from the clean view.
