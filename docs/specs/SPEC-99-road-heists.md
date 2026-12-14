# SPEC-99 — Board the hauler, bring back the lift

| | |
|---|---|
| **Status** | Proposed implementation after the accepted solo MVP. Values are initial fixtures. |
| **Area code** | RAID |
| **Module(s)** | Game.App, Game.Simulation, Game.Net, Game.Input |
| **Depends on specs** | SPEC-94, SPEC-06, SPEC-15, SPEC-25, SPEC-34, SPEC-96, SPEC-97, SPEC-98 |
| **Milestone** | M4 · see [playable sequence](../ROADMAP.md) for release order |

[Start here](../POST-MVP.md) · [Current writers](../01-architecture.md#8-state-ownership-single-writer) · [Acceptance](../05-testing.md)

## 1. Purpose

See a moving eight-wheeler from a ridge, choose a bike, catch it, jet to its roof, separate a useful piece and get the exact piece home. A friend can run the catch vehicle. Alone, a player can bring down the prize and circle back later. The pursuit is a story about what happened to this cargo, with consequences for the next visit.

## 2. Scope

Expedition adds two authored jobs and procedural variation within surveyed routes. The board offers information and shared intent. Jobs exist before a briefing. Returning to the yard never changes scenes. Keep the selectable eight-wheel Breakwater, ordinary inland-sea sites, manual T patrol and free Playground separate. No forced raid, auto-boarding, floating loot drops, autonomous player rides, star gates or compulsory combat.

## 3. Decisions

### A hangar full of leads

Put a dented freight stub on the route table, a matching hook mark at the ferry and the same paint scar on the Sounders’ rack. Each lead shows owner, last sighting with age, cargo silhouette, dimensions, gross mass, where it could fit, known return route and an empty space for an observation. An unobserved time displays **Schedule unknown**. Confirming a lead pins its bearing alongside home and the last ride. Never show an exact moving marker after losing sight. Tab can unpin it without resetting anything. Turning the pin off cannot erase an alarm.

**Risk is per participant.** Before the first unauthorised release or intentional cut of a marked fixture, show the owning crew, consequence and safe alternative. Require a separate confirmed Use edge for this actor and job. Recheck title and consent on every disputed transfer. A guest can decline. Crossing a boundary, approaching, taking a wrong turn, an accidental collision or a stray cut never enrols a player. Incidental damage may change the physical site and create an unassigned local loss. Taking the exposed prize still requires the same decision. Allow a legal visit without a raid prompt. Consent never equals witness evidence.

A crew may track one primary lead. Either participant can propose a change, the other acknowledges a shared route change, a solo pilot gets immediate confirmation. Timeout after 600 ticks leaves an individual bookmark and existing shared pin unchanged. Keep ambient incidents stateful independently of that selection. The player may simply encounter the truck and decide to try.

### Fiction and reward

Sounders are recovering a matched set of hoist pads that belonged to the last outbound cable street. The Lockkeepers’ regulator controls water to a yard full of grounded hulls. Read a bent tag behind the first pad to learn why a transfer was diverted. The two sites disagree about who authorised it. The second job changes something visible upstream. Keep an alternative service contract for the same functional reward at different cost. Do not require deciding a crew is evil to advance.

## 4. Data model

| Record | Proposed fields and invariants |
|---|---|
| Lead definition | Content key, owner crew, observed clue keys, named target type, site version, candidate route, reward definition, compatible rack and minimum clearance, fallback job. |
| Job instance | WorldId, JobId, source cycle, site/rig ID, prize ItemId, mount/clip IDs, state and revision, accepted claim, incident pointer, first detach tick, last known position, destination, outcome receipt. |
| Site puzzle | Local anchor coordinates in grid frame, ordered district states, active bypasses, authored witness volumes, candidate release positions, last functional event. Occupancy and device presence come from real cells. |
| Reward | Single terminal key (WorldId, JobId, source cycle) shared by every outcome. Store outcome, original and current prize IDs, item retained or handed over, token/knowledge deltas, standing request and receipt. Physical custody always belongs to HAUL. |
| Participation | Actor ID, last observed tick, clue evidence and current action. Being on a mission is never a seat grant or legal immunity. |

Phase is derived from facts where possible. Offered → Observed when evidence is recorded, either → Engaged on a committed site operation. First successful detach → Released. Moving the live item to a crew-controlled rack or tow → Carried. Spill → Released. Delivery stand confirmation → Settled. These transitions can occur without a pin. An intact return to the original owner → Returned. A ruined prize → Salvageable if a core survives, Lost if the replacement path is exhausted. Each terminal outcome settles exactly once. Only the world director can allocate a distinct later source cycle.

## 5. Systems, services and flow

### 5.1 The Long Freight

1. **Survey the road.** Use the Sounders’ east run in CIV §5.1 and actual road graph. Survey a straight or adjacent spur to preserve 240 m of approach outside braking and bend transitions. Reserve that approach with a parallel bike line, two shallow takeoff lips and a lower return bowl before the next bend. Aim for 12–16 m/s cruise on the demonstration straight and 6–8 m/s at the climbing turnout. Adjust only after measuring Vandal’s loaded catch, on-foot jet reach, braking and camera sight lines. Keep a stationary service stop as an accessible entry. Do not script the player’s speed to the truck.
2. **Build the target.** Start with a distinct eight-wheel Breakwater-derived instance, one driver controller and an accessible aft deck. Protect normal drivetrain contact paths. Author a 2 m clear landing strip, rails with two real gaps, a walkable aft ramp reachable at a stop, a walkable roof, an underframe seen through slats and an aft sliding cradle. Add contact-relative paint marks spaced a metre apart. Give the player a cue for deck motion even in helmet view. Verify every new block’s local address against the actual bake. Leave forward sight lines clear of the prize.
3. **Board in motion.** Catch on the outside, jump or use the rising shoulder, exit with F and feather the pack. Use the seat’s point velocity. No suction to a deck. A missed jump lands in the lower bowl. The bike carries on. The truck continues along its route. A jammed truck stops at a turnout or becomes a stationary site with the same cargo. Do not unload a rig under somebody.
4. **Read the machine.** The two unpowered clamp wheels have different sounds. A yellow handle frees the aft side. A pale handle takes a 36-tick hold beneath the visible cable. Unfastening the aft one first makes the cradle dip towards the road. Freeing the inner one first leaves the pad in a horizontal tray. Reflect the result in physical tilt and route options. A broken supporting rail releases the supported side through the same state transition. Verify the player can still reach both releases on a stopped vehicle.
5. **Secure the load.** While the second clip is closed, a friend can bring the rack shoe alongside at less than 1 m/s relative speed and hold the open contact for 45 ticks. This stages a receiver with no transfer. Recheck the receiving sweep, speed and revisions on release. At final detachment either latch atomically into that receiver or leave one physical loose item on the tray with deck velocity. Publish the two outcomes distinctly. If the truck turns away the receiver is invalid. A contact crossing never silently grants cargo.
6. **Solo solution.** Observe the unloading stripe, release into the horizontal tray, ride to the work stop and tip the tray over the sloped drag rail. Follow the scar to collect the same pad later. A planned winch at the stop or a trolley from home works. A player can lay a ramp from the lay-by towards the stopped deck. It belongs solely to the static bank. Require physical clearance before departure. The truck is never welded to another moving body by one edit.
7. **Get home.** The sound of a missing load prompts a local response. Take the fast exposed salt or risk cable snagging through the covered cut. A player who abandons the prize can find it or negotiate its return later. No automatic victory on entering the apron.

### 5.2 The Lower Intake

Use the Lockkeepers’ gate near X −450, Z 480 as the road landmark. Survey the site around X −420, Z 480 clear of the old caldera and validate its three vertical layers against HighWaterMark. Use a separate shallow WILD water compartment at each wet landing, maximum 0.5 m over a real bed. No swimming dependency. Keep the public cistern and existing spiral drive clear. Target an accessible 28 × 22 m floor with three depths. At grade a departure ramp and empty ferry cradle, 4 m below an observation walkway behind a split water wheel, 9 m below an old delivery sump. The top gantry rises 7 m over grade. Provide handrails, ordinary stairs, one bike-width pipe gallery and a high jet entrance. Cuttable walls and anchors share the existing structural pitch. Check a wet exit, an alternate high exit and the unpowered stair route in darkness.

A circulating counterweight carries a regulator (4×2×4, 16 kg, 60 HP) between the sump and lip. Give the transit 480 ticks and a 240-tick dwell at each end. Two regional fixtures drive it. Decouple the upper drive first and it rests at its next landing. Disconnect the lower feed first and water recedes toward the lower walk. Ordinary cuts through a support can arrest travel mid-shaft. A manual wheel beside each landing moves it 0.25 m per 30 held ticks with full swept clearance. An excavated rear reach allows detachment at the stranded position. A blocked platform waits with a visible load bar. Reversal never teleports an occupant or restores severed material.

At either landing the regulator’s two half rings line up with the opening in the wall. Free the clamp and take the unit onto the service sled. Its shape exceeds hand bounds even though it weighs less than 18 kg. Use a rack, winch or push the short wheeled sled along the shallow side route. At home it lets the press store surplus power for the next interrupted cycle under PROG. At the owner’s counter restitution settles the dispute without a replacement. A separate completed service can earn a different unit under PROG. When removed, the disconnected channel falls dry and exposes a line of abandoned berth numbers. Bypassing the feed with the recovered seal restores only the water. A repeated visit retains both facts. A local route remains after the pump is dismantled.

### 5.3 Alarm, return and damage

CIV owns one incident per crew and territory. Feed it accepted world facts with a source tick and revision. A normal arrival or lawful service tag may stay Quiet. After risk confirmation a disturbed clip or hard cargo collision can cause Curious. The last unresolved release produces Called even if nobody saw the actor. Keep an unobserved theft distinct from an identified actor. Crew responses, pursuit, loss of contact, surrender, return and cooldown follow CIV. A pursuing arcade warden uses readable existing visual and audio tells. Stop spawning once committed responders are exhausted. Avoid bringing another optional patrol into the same pursuit. An absent actor’s friendly affiliation alone is insufficient evidence.

At a valid receipt stand the cargo must be physically supported, stopped below 0.2 m/s for 30 ticks, disconnected from a live tow and clear of an active pursuit at the yard. For a heavy part dock the rack to the lift or winch it onto the stand while still attached, then release the cable. A local **Check in** prompt lists the exact item, useful destinations and any unresolved reason. Explicit E confirms a transfer into home storage or installation at a marked free stand. If the player wants to keep the pad on the current ride, check it in on the stopped, attached rack and remove contested status without changing the mass. Record the part’s provenance, progress, standing and payout key together. Recovery, disconnection, quitting, changing camera or dropping a part on the platform never bank a reward.

If the prize breaks, atomically retire the original and bind its sole successor core or shell to the disputed lineage. Check in or return the successor before it may enter any repair, trading or processing operation. Rebuild requires fresh consumables. Retain one terminal receipt across all descendants. On return and check-in racing in one tick, one transaction commits and the other observes the outcome without payout. If the owner takes it back, update the last sighting and permit restitution. Preserve pursuit evidence across loss of the cargo. A failed job leaves damage, changed terrain and opportunities intact. An empty machine may re-enter the circuit after repairs. First verify no prior live prize under that source key. Allocate a later item only with a new supply receipt, never on crossing a region boundary.

### 5.4 Variants after the hand-authored run

Read the actual WILD forecast. Use a deterministic choice over routes, stops, clip arrangements and cargo definitions compatible with that forecast. A job cannot change the weather. Reject combinations with inaccessible mounts, impossible payload, no solo access, unreachable exit or an earlier unresolved prize. The first pass swaps one variable per run. Do not vary the meaning of the coloured latches. At a blocked route offer the parked version or a repair lead. Keep the two main job IDs distinct and printable on a field log.

## 6. Public API and integration boundaries

Job code in App owns lead state and reward requests. CIV owns independent drivers, legal service permission and incidents. A job subscribes to contact, observed presence, committed latch and transfer events. It cannot move an actor, force an incident culprit, grant a pilot seat, or unlock inventory in a HUD callback. Extend DLIF for job clocks and DLOG for outcome keys. DITM is the custody authority. Include each owner’s revision in late-join state. Submit any new writer or event layout for approval before use.

## 7. Edge cases and failure behaviour

Competing last clips, receiver disconnect or a destroyed latch on the drop tick resolve against one committed world. If a clip is gone, derive open from the missing support. Preserve the prize if still on a supported tray. Reject any receiver already loaded or passing through a wall. Prevent a stationary rider inside a closed counterweight from being crushed by testing the whole sweep. Delay motion on blockage and expose the service release. Disallow a return-home shortcut while holding contested cargo. If lost below the map choose the site basket and retain ItemId. Stale service tags expire on the source cycle, not on reconnect.

## 8. Performance and resource lifetime

Use the existing AI update and streamed route ownership with full physical support when occupied. Cache local clips and address them by grid ID and cell. Keep game event history bounded by resolved source keys. Measure two moving vehicles, loose pad, one damaged deck, guest and responders together. Inspect any collision tunnelling at maximum catch speed and treat it as a functional failure.

## 9. Tasks

### RAID-001 — Define world leads and job identity
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-023, HAUL-001, CIV-001
- **Do:** Add observable leads, source keys and canonical phases before the board UI.
- **Files:** Valley, Tab and home journal, job records
- **Acceptance criteria:** Encounter a parked target without a pin, accept a hint afterwards, unpin and observe unchanged cargo.
- **Tests:** RaidLeadTests duplicate discovery, crew disagreement, stale observation and unknown schedule.

### RAID-002 — Run a full-scale independent hauler
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** RAID-001, CIV-003, DVR-002, DUO-005
- **Do:** Author the catch road, landing deck, turnout and bypass. Instrument point velocities and wheel support.
- **Files:** Road graph, GarageDesigns, DeckSurface
- **Acceptance criteria:** Board from Vandal, miss, land on the road, board at a stop and cut the deck. Stock Breakwater remains available.
- **Tests:** RaidDeckTests inside and outside bends, late cut, brake, blocked stop, jump transfer.

### RAID-003 — Free a physical prize by two routes
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** RAID-002, HAUL-007
- **Do:** Add asymmetric releases and tray motion, solo tip, persistent source identity and return sighting.
- **Files:** Fitting anchors, clip interaction, tray and winch
- **Acceptance criteria:** Both orders produce a reachable pad or one core. A solo pilot can retrieve it using the marked lay-by.
- **Tests:** RaidCradleTests clip combinations, hit during release, one body and station fallback.

### RAID-004 — Make the district react locally
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** RAID-003, CIV-005
- **Do:** Route accepted observations and last-seal release to the existing incident.
- **Files:** CIV evidence adapter, patrol selection, encounter feedback
- **Acceptance criteria:** Witnessed and unwitnessed removal produce different results. Only observed actors receive pursuit.
- **Tests:** RaidEventTests absent witness, cargo reacquisition, interrupted chase and manual patrol conflict.

### RAID-005 — Close the loop at the actual workshop
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** RAID-004, HOME-004, KEEP-004
- **Do:** Implement stop, clear, store, check-in and lawful return. Persist each boundary and fallback.
- **Files:** Receipt stand, HAUL, progression facts and save participants
- **Acceptance criteria:** Escape and check in the exact item. Full store, active chase and interrupted confirmation retain it.
- **Tests:** RaidReceiptTests save before/after, two confirmed releases, surrendered item and lost core.

### RAID-006 — Make the rolling handover a co-op manoeuvre
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** RAID-005, DUO-010, HAUL-008, KEEP-006
- **Do:** Stage the receiving rack and revalidate both rigs during release. Reproduce under delayed packets.
- **Files:** DUO actions, moving rack and host checks
- **Acceptance criteria:** One player stands on the moving tray, another brakes alongside. Both see the same latch or missed drop.
- **Tests:** RaidCatchTests relative speed threshold, passenger exit, stale receiver, disconnect and late join.

### RAID-007 — Build the Lower Intake as a second job
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** RAID-005, WILD-004
- **Do:** Construct the three-level pump and run dry, submerged and disabled variants.
- **Files:** Badlands, counterweight support, site power and return routes
- **Acceptance criteria:** Observe both landings and remove the unit after breaking the drive. The return reveals dry berth numbers.
- **Tests:** RaidIntakeTests power order, obstruction, flood input, seal bypass and reverse entry.

### RAID-008 — Verify alternate supply and repeat expeditions
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** RAID-006, RAID-007, CIV-007
- **Do:** Enable bounded variants and a fresh source cycle after recorded supply. Test both jobs without scripted driver input.
- **Files:** Job director, App fixtures and native QA
- **Acceptance criteria:** Two successful and one failed outing change later approaches. No rematerialized part, unexplained alarm or unwinnable solo route.
- **Tests:** RaidCycleTests double check-in, exhaustion, area unload, two-player recovery, review film and unassisted drive.

## 10. Open questions and working defaults

Working choice is one tracked job with many ambient opportunities. A service visit offers a different route to the same equipment. Keep the job playable in daylight without prior mission text. Revise approach length and timing after the first controllable chase. The board does not become a compulsory menu.

## 11. References and native proof

[Original raid concept](../design/wasteland/r2/index.html#raid) · [Old extraction ideas](SPEC-93-extraction.md) · [Physical cargo](SPEC-97-physical-salvage.md) · [Road groups](SPEC-34-factions.md)

Capture an uninterrupted solo catch, ejection, landing and release. Capture a missed transfer and an unbriefed alternative route through the sump. Record both client clocks and local contact velocities for the paired catch. Save on either side of release, restore at full tilt, complete check-in twice and verify one receipt. Show what physically changed on the return visit.
