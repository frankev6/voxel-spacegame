# SPEC-98 — Drywake · The living valley

| | |
|---|---|
| **Status** | Proposed after the solo MVP. All additions below are implementation targets. |
| **Area code** | WILD |
| **Module(s)** | Game.App.Drywake, existing Game.Input actions, Game.Tests.EditMode and Game.Tests.PlayMode |
| **Depends on specs** | [SPEC-94](SPEC-94-wasteland.md) for the playable valley and ground rules. Coordinate future storage with SPEC-06, shared sessions with SPEC-96 and items with SPEC-97. |
| **Milestone** | M4 |

## 1. Purpose

In the reeds beyond the last pier, rain is falling out of a clear sky. A hundred metres upstream, a city block of blue steel hangs between two cliffs. A row of white gauges slides up and down beneath the crossing as the water moves. Drive straight across the water or step out below to discover why the bridge has an extra lane.

Make curiosity pay in useful knowledge. By the second trip the driver can read which road stays dry, where the wind will turn, which wall is hollow and where the calf will surface. A passenger can spot the next move. Someone who knows all the answers can take a shortcut on the first day.

## 2. Scope

Keep the continuous valley, ten rides, ordinary workshop and free start at the Switchyard. Add the Hanging Flume, two smaller crossings, changing ground conditions, legible animal behaviour and a record of what people have learned. Deepen each [inland sea journey](../design/wasteland/crossings/README.md). Keep the northern channel inside the present rim. There is no destination on another planet in this plan.

**Playground** starts clear. Use ordinary tools, free materials and the session reset. **Expedition** uses the same physical layout, clues and alternate entrances. A player short of materials can always reach a clue without spending a fitting. Expedition remembers the world's history when KEEP is integrated. No required combat, purchase, occupation of a second seat or completion order. Convoy schedules, human factions, companion decisions and heist consequences belong to their own systems.

### Starting point

Read [Valley.Step](../../Assets/Game/App/Drywake/Valley.cs), [Sand](../../Assets/Game/App/Drywake/Sand.cs), [Badlands](../../Assets/Game/App/Drywake/Badlands.cs), [DriveSuspension.Sample](../../Assets/Game/App/Drywake/DriveSuspension.cs) and [Expeditions](../../Assets/Game/App/Drywake/Expeditions.cs). The cap triangulates 2 m patches. Brine shares a zero datum. Pads check for a bed within an extra 0.56 m. The crossing carries edits in local space. The orchard has two cuttable seams. Three sample points decide whether an intake is clear. The answering saltbacks currently follow a prescribed arc. Tab shows approach bearings and nearby writing. These are regression fixtures.

## 3. Decisions

- Use a single fixed 60 Hz world. Derive predictable changes from world seed, tick, place and committed actions. Freeze on solo pause. No time advances while a save is closed. Keep the 36,000-tick lighting cycle. A lighting preview never advances a herd, tide or storm.
- Preserve accepted handling in clear conditions. Weather changes **where** a driver can see, find water and take a turn. Leave steering, engine, jump and pack controls intact. No surprise shove from a wind effect.
- Show each important clue at three distances. At driving speed a gap in a silhouette frames the turn. A stopped driver sees a worn rail or continuous mineral seam. A Diver can touch the relevant cells and read a human trace. Every sound clue has a moving or patterned visual counterpart.
- Hide knowledge in the arrangement of real things. A destroyed marker stays destroyed. Losing one sign leaves another clue or a physical route. Never respawn buildings to protect a puzzle. Extensive deliberate demolition can end a route.
- Keep the [six originals and transition](../design/wasteland/approved/README.md) as the visual reference. Wind moves grit along the ground, leaving blue sky between banks. At dusk keep long shadows and apricot light under violet clouds. At night keep cobalt beds, cool rims and warm points beneath the flume. Check the Diver's cream shoulder plates, cyan visor, open truss gaps, scarlet chips and dark tread through spray. Keep the same local material and damage through wetting and drying.

## 4. Data model

Use internal records in App. [Architecture §§5–9](../01-architecture.md) still governs each write. Positions below are metres in (X,Y,Z), with two-number positions in (X,Z). North is +Z. Floor signed coordinates before subdivision.

| Record | Key and initial state | Changes and reconstruction |
|---|---|---|
| Region | Layout version, signed 128 m square, half-open bounds. Example (−190,700) belongs to (−2,5). | Store definition hash and affected brick revisions. Keep the existing 0.5 m stone and 0.25 m works banks. Retain converted-patch membership even if every cell was removed. |
| Place | Stable content ID such as `site_hanging_flume`, authored bounds, approaches, clue anchors, support grid IDs and local cell boxes | An anchor resolves against current occupancy. Use local coordinates aboard the crossing. Overlap lists can name the same place in several squares. One definition owns each anchor. |
| Change | World identity, target ID, previous and resulting revision, tick, actor and sequence where applicable, local change set | Keep ordered additions, replacements and explicit air against the versioned base. Track the affected material and anchor connectivity. Reconstruct identical edits once even across a corner. |
| Conditions | Seed, schedule version, tick, event ordinal and region. Clear on initial departure. | Derive front position, exposure and recent rain. Keep changed water compartments by ID, start depth in mm, transition tick, source and outlet state, target depth and revision. |
| Observation | Place and fact IDs, first tick and observer, supporting grid and local anchor, observed revision | One world fact per key. Keep first discovery, last corroboration on a changed revision and known approaches. Personal view preferences and selected bearing stay local. |
| Activity | Stable family or machine ID, state, route segment, entry tick, next eligible tick and interruption cause | Persist meaningful transitions, outstanding replies and occupied segments. Reconstruct phase from ticks. Derive individual birds, foam, wind sounds and grit for the view. |

The existing Valley coordinates updates. Badlands owns occupancy and support revision, including natural deposits. DriveSimulation owns motion. Extend the existing journey evaluation for observations and site mechanisms inside the Valley lifetime. Where these proposals need a new writer, shared type, API, package, assembly edge or wire change, obtain an accepted ADR before that change. WILD-001 identifies this boundary. A data sketch here grants no authority.

## 5. Systems and play

### 5.1 Stream detail without losing a road

Keep one scene and the current metric frame. Start with the 16 × 16 square index covering [−1024,1024) on both axes. Preserve the existing playable margin. Keep a coarse silhouette, the height lattice, the compact query data for edited ground and a directory of works resident. Split presentation and heavy derived data first. Verify identical queries against the fully populated build before retiring any base occupancy.

1. **Cold → preparing.** Load detail within two squares in either axis of each Diver. Include moving bodies' swept bounds two seconds ahead with one extra square, recovery destinations, occupied supports, active edits and connected works involved in a collapse. The crossing spans two shores even while empty.
2. **Preparing → current.** Build from base plus current deltas and a neighbour border. Tag results by world generation, region, base hash, own and neighbour revisions. Install matching results only. A late packet or job never closes a cut. Show the changed hole immediately by masking stale faces until its replacement is ready.
3. **Current → retiring.** Require 600 consecutive ticks outside three squares and zero pins. Release meshes, plants, detail sounds and derived caches after readers finish. Preserve query truth, parked bodies, changed bricks, timer origins and observations. Cancel retirement on re-entry. A spectator lens may request visuals only.
4. **Cold again.** Resolve a fast arrival against the same production occupancy, rebuilding a missing query synchronously before use. Never substitute empty terrain, a solid plane or the old cap. Check a recovery destination for real clearance before moving anyone. A corrupt region leaves the current world intact and the operation rejected.

Pin both owners at a seam until connectivity reaches a foundation or proves an island detached. Unloaded space provides no anchor. Compare a single support cut on each side of X = −256 and Z = 640, then cross the corner diagonally in Vandal. Repeat with a second viewer left beside the first cut.

### 5.2 A forecast the player can see

Ship two moving fronts. Use a reproducible initial schedule in both modes. The first reaches the western edge at tick 7,200. Alternate dust from the west and rain from the north every 18,000 ticks thereafter. Use arrival tick `7200 + 18000 × ordinal + offset`. Offset is zero for the first front, then a deterministic integer from −1,800 to +1,800 keyed by seed and ordinal. Sample by world position. At 16 m/s, delay in ticks is the floor of 60 times distance from the entering edge divided by 16. At the Switchyard origin, the first warning starts at tick 11,040.

| Local ticks since arrival | What the driver sees | Consequence |
|---|---|---|
| 0–719 | Cable pennants line up, wind vanes turn sideways, a distant curtain travels over the ridge. A low roll reaches the yard. | Twelve seconds to choose the bore, exposed shelf or shelter. Repeat the cue on the next visible post for a driver meeting the front at speed. |
| 720–1,079 | Shoulder grit streams across the track or the first drops darken bare steel. | Ease intensity from zero to full. Fade distant contrast first. |
| 1,080–2,879 | Dust peels over crests or runoff streaks through the drain holes. | Preserve at least 90 m of legible road in dust and 150 m in rain where terrain permits. Fill marked basins during rain. Exposed metal gains a wet sheen. |
| 2,880–3,599 | Trailing strips pass overhead. Water still falls from scuppers. | Ease airborne effects to zero. Leave wet ground and written traces on independent timers. |

Sample shelter at the actual emitter or contact. Check overhead cover for rain and upwind occlusion over 12 m for low dust. A ceiling cut lets rain through on the next sample. Use fractional blends at portals, a hollow roof sound inside and a distinct tyre hiss on wet exits. Local wet sheen fades over 1,800 dry ticks. Grip changes only where a real brine bed becomes wet under §5.3. Keep full response and the forecast visible with particles reduced, sound muted or the HUD hidden. A quiet weather option for a fresh Playground fixes the schedule clear and retains site plumbing. Record it in the world setup.

### 5.3 Water and loose ground

The [living ocean](SPEC-36-living-ocean.md) extends these samples with connected volumes, current and a deeper northeast coast. Reserve its approaches during layout. Apply the 560 mm cap below to shallow pad support alone. Only the named shelf is a deep source. A cut into a dry tunnel does not create water by elevation alone.

Resolve a solid support first. Sample its water layer by bank, footprint and vertical interval. Preserve untouched Floodline contours. Give the raised trough its own datum. Both layers can coexist at the same XZ. An overhead deck stays dry above either. Wheels and boots stand on solids. Only a working pad within normal stroke above an intact wet bed can use the local free surface. Clamp supported depth to 560 mm. Never bridge an excavation with a wet mask. Carry one result to traction, pad compression, wake, spray, footsteps and reflection.

Check shallow compartments after floor or retaining edge changes. A through-hole below the waterline starts a drain. Drop lift directly over the opening immediately. Draw outflow to the first lower surface and stop it when empty. A connected repair seals that leak. Connected compartments have named spill links in descending order. Water leaving the last link sinks into porous ground. Avoid a valley-wide fluid grid.

- At a northern flood bench near (−215,600) form a 34 × 9 m side channel, 50 mm at rest and 450 mm after rain. Keep a 7 m hard shoulder above the high line. Fill at 1 mm/tick during the full rain phase. Hold through the tail and 900 more ticks. Return to rest at 1 mm every three ticks. An open drain empties the channel at 3 mm/tick, overriding all feeds. Rebase each change on current depth and clamp to the target. Preserve remainder across unloads.
- Mark 100 mm intervals with alternating square and round cut-outs. Reeds bend under actual tyres along a 0.5 m trail grid. Hold flat for 1,800 ticks, rise over 3,600, restart on contact. Lost root cells remove reeds immediately. Leave streaks and clinging droplets on wet exits.
- In the eastern wind bowl move one shallow crescent of loose sediment between two authored shoulders per dust event. Transfer up to eight 0.5 m cells every 30 ticks during full intensity, up to 64 pairs. Use stable row order. Prebuild both banks from loose cells above the cap. Require an exposed natural donor and an empty supported recipient. Skip both on any conflict with a body, active footprint, player edit, converted excavation, route foundation or supported structure. Apply the pair together through Badlands. Limit change to one layer per event. Reverse the donor on the next dust event. Leave a fixed escape flank. Expose and rebury the §5.8 mooring rings. Exclude the §6 salvage sites and their approaches.

### 5.4 Field notes and knowledge progression

Use [SPEC-65](SPEC-65-player-experience.md) bindings and preserve Tab's bearings. Add **Field notes** to the pause menu, usable while stationary in shared play with the usual live-world warning. Selecting a known approach adds one temporary bearing to Tab. Clear it on arrival within 12 m or by selecting it again. Do not reveal hidden chambers in the approach list. Keep bearings readable at 1280 × 720 with the longest inscription visible. Suppress notes while the workshop owns focus.

Facts accumulate independently. A place page appears on crossing an approach threshold in either direction. Record the actual entrance. A passage records when a Diver or occupied ride crosses both of its ordered planes, at least 3 m apart, in either direction inside the corridor. Clear a partial crossing on recovery, teleport, leaving the corridor or losing the actor. On foot, within 4.5 m and with an unobstructed view, hold Tab for 24 ticks to copy supported writing. Show the local text immediately as today. Release, occlusion or losing the source cancels copying. Keep a copy after demolition, dated to observation. Distinguish “Last seen open” from a currently visible blockage. A remote edit cannot grant knowledge of a room.

Connect fragments without prescribing order. The school register counts 29 children. The skiff promises fruit for them. The watch asks the ferryman to wait for the small ones. Pair matching copies with their shared mark highlighted. The register plus tally lets the Diver annotate the model street with a branch towards the northern intake. The skiff plus tally points to the root return by its two-row planting. The watch plus a witnessed calf adds the time gap to the field sketch. Derive annotations from facts on load. Leave the fate of the town open.

### 5.5 The Hanging Flume

**First sight.** From the cistern lookout at (−333,24,485), frame a row of pale sluice gates against two dark towers, near (−190,700). Hang a 60 m wide collector on four breakable truss bundles above the existing river. Run cables up to anchored towers at X −230 and −150. Leave daylight below the span. Separate approaches from the suspended bank with 0.25 m expansion gaps and test wheel clearance. Only the four hangers carry the collector. From below, staggered drip trays sound like rain. A working high spring supplies the spill even in clear weather. Make each joint inspectable, with rubbed cream bands, blue steel cross-bracing, ochre mineral bloom down the rivets and chipped red lips.

**Run.** Target 2–4 minutes from the cistern to the upper rest and back on a first visit with one stop. Shape and verify the following prototype coordinates against the baked plans. Keep the ordinary pier, intake ruins, outer lap and Undertow circuit clear.

| Leg | Playable geometry and action | What it teaches |
|---|---|---|
| Approach | Follow the causeway east past X −273, turn north off the open side, cross the bench near (−215,600). Follow the bank to (−258,0,620). | The left bank shows a white high-water line. The dark right rut splashes almost to the rim after rain. A second fork follows the river under the collector. |
| Ascent | Climb a 9 m wide west service ramp to (−258,18,700). Give the crest a 20 m turning apron. Turn east. Use 0.25 m breakable treads, rounded approach grades and paired rails outside both wheel lines. | The gauge nearest the turn is stuck halfway up. A spring overflow spills off the south side. The cream stripe leads straight into the flow. |
| Wet line | Cross three 12 m troughs between X −208 and −172, centred at Z 700. Keep 8 m usable width. Beds at Y 17.5, high water at 18, lips flush with the approaches. Ease both ends over 4 m. | Four working pads ride the surface. Wheels dip and lose speed. A light wheeled rig can drive the bed or take the old inspectors' path. At low water the exposed cuts in the bed warn of real holes. |
| Dry line | Fork before the trough. Two polished ribs form a continuous 2.5 m lane along Z 707. Dogleg around an open 5 m section using the 3 m wide outward brace at Z 711. Flare each bend to 6 m. | Trace the cream undersides from below to see the detour. Needle can roll through at walking speed. A short player-built span can straighten the bend. A wide rig has a turning bay before the fork. |
| Foot line | From the undercroft climb the east tower on four 4.5 m flights of 0.25 m rises with 0.5 m treads, 2 m clear, flat landings. Wind through the open truss onto the east platform. | The stair needs no pack charge. Each landing shows the next pair of wear marks. A Diver coming from above can descend straight to the hidden rack. |

**Find the room.** At the eastern apron, three service chutes descend beneath the trough. The loud pair end in open grates. Leave room to turn and see both outlets. The silent third has a dry handle with two fruit-shaped punches. Its stair leads west to a salt wall at (−182,13,691). Two rows of copper staples vanish into the crust. Aim X halfway between them. Leave at least 3 m from the cut centre to critical supports and the channel floor. A single normal 2.35 m cut opens a walkable gap into the suspended weighing room. The dry streak survives a lost handle. A Diver can also jet in through the broken west scales.

**Reveal.** Behind the pans, 29 etched depth gauges cast a stepped mountain onto the far wall. Their high-water marks form the profile of the Last Crossing mural, visible by silhouette in daylight and from one warm lamp after dark. A thirtieth gauge sits in a narrow cut in the floor. Rising water pushes up its brass float. The custodian scratched *“Twenty-nine shares carried up. One left below for the last one through.”* Step behind the scale to see the float point at a catch gallery running beneath the wet lane. Follow the matching gauge marks out.

**Consequence and return.** At the gallery's south end a crusted side outlet stands clear of the walking floor. Cut it to drain the centre trough past the gauge floats. Drain from a maximum of 500 mm at 3 mm/tick. Let the floats drop in sequence as the water passes, exposing a stripe of red paint down each gauge. Isolate the three troughs with flush sills. A surviving feed refills its sealed compartment at 1 mm/tick. Show the dry bed, red gauges and open outlet together once empty. A marked one-cell throat in a thick housing can be plugged by an ordinary structural cell if the housing remains intact. Test both a precise removal and a wide cut that needs rebuilding. Opening this outlet never awards a second observation for the same discovery.

Take the eastern ramp down from (−124,18,700) to (−44,0,670), then follow the intake ruins back to the bore. A missed crossing drops through genuine gaps to a lower catch road at Y 8 with a western exit, outside the weighing room. Keep the river open below. A cut through both levels leaves the lower bank and stair. Removing the last hanger detaches unsupported cells, empties affected compartments and releases any unsupported gauges. Test arrival by the reverse ramp with the outlet already open.

### 5.6 Return to the inland sea

**Last Crossing.** Keep the 4,800-tick circuit, 720-tick stops and deck movement from X −649 to −493 at Y 50, Z −470. Add a sliding counterweight visible through a grated window. A double knock and two lifting vanes signal 180 ticks to departure. At the east stop, sight along the joined mural. Its new cream valley line continues through a missing baluster to a stair behind the school model. Descend onto the existing lower return. Keep a stationary landing outside the sweep. Recheck a parked Keel, an ejection, a missed boarding and a block added mid-trip. Severing a clue removes that cue alone.

**High Water Mark.** Drive the full 61 → 41 → 21 → 1 m spiral. Place tide cuts on the outside parapet with one more notch per landing. The first three pipes leave chalky fans. The fourth makes a wet stripe even during rain because the pipe runs inside a covered niche. Cut near (−590,3.15,481). Walk among six planted skiffs, climb both rows of racks and step through the root shaft at (−636,15.15,481) onto a new descending ledge to the reeds. Give each tree uneven windward gaps, shaded leaf clusters and a trunk visible from beneath. Test the shaft first. Cutting the copper stops the drip. Salt rings and root direction still explain the route.

**Bone Choir.** Retain the 360-tick phrase, notes 72 ticks apart, listener at (477,34,450), check at beat 216, 600-tick answer and 360-tick rest. Test actual connected grille faces and clear air through each mouth, retaining all original sample checks. A loose centre in empty space gives no voice. Mark each damaged throat with a matching pattern on a reachable service collar. Let a player rebuild that contact with ordinary structural stock while the collar survives. Show the missing footprint through the workshop. A seated observer or a Diver below the shelf cannot initiate a reply. Two eligible listeners cause one call. A lost grille during passage suppresses later calls. Reproduce repairs without resetting the other sites.

### 5.7 Tracks, ecology and ambient work

1. Give the same adult and calf stable identities. Between answers show parallel shallow ridges moving below the sand beyond the ribs. Keep both underground near the approach, with the calf's ridge trailing. On a valid call use the existing passage, adult leaving at offset 46 and calf 116 ticks later. Preserve the lower answering sound. A new obstruction in a breach envelope sends that animal beneath it with a travelling ripple and a visible emergence at the next clear interval. Require an actual sightline to the calf for its sketch. Never intersect a newly built deck. The pair remain unrideable. If the entire arc is obstructed, finish the passage underground.
2. After landing leave paired furrows with a narrower inner print pointing back towards a sheltered hollow at (392,526). Retain the last two passages until the next dust front. Clip marks to current sand. Under the overhang the smaller print ends beside a polished strip of old ferry rail. Follow it west out of the hollow. Animals yield no loot.
3. Set a flock of six reed runners along the flood bench. A loaded tyre within 12 m sends them up in pairs six ticks apart. A walking Diver can approach within 4 m. Glide towards standing reeds, settle after 480 quiet ticks, circle if flooded and choose the next intact perch by distance then stable ID. Rain sends them to the dry brace of the flume. One flock can lead a driver there. Cosmetic members have no support or collision.
4. At the Hanging Yard a surviving cable winds through three inspection marks every 1,800 ticks. Give the last mark a worn amber sleeve, a clank and a moving shadow across a slanted path beneath the platform. Removing the drive anchor stops the winding. Reconnect and resume from that phase. This mechanism supplies a visual clue with no moving load.

### 5.8 Two shorter loops

**The undershift.** Starting beside the cable crawler (−268,−73), follow the amber shadow under the raised yard. Enter a 4 m wide wheel trench from the east, pass below the platform near (−319,−102), then turn south where the cable vanishes through a roof slot. The straight line ends at a padded bumper and a turn pocket. Looking back reveals a matching sleeve protruding from a half-metre rust seam. Cut through to a shaded ascent to the quarry shoulder. Keep Keel clearance and a walking ledge round the bend. A heavy hauler can bypass on the ordinary ramp.

**The ninth ring.** Circle the ferry at (498,110) clockwise. Follow eight bolted rings towards the downwind dune. The ninth sits inside a tilted half-buried bow near (552,157). Dust uncovers its stripe. Between storms the exposed chain and a hollow step sound give its position away. Dig through the thin roof or ride a bike through the aft split. The bow frames a previously hidden notch back to the top of the bowl. Leave the opposite lip as a rolling descent. Preserve the three existing enamel lockers and their acquisition rules.

## 6. Public API and handoffs

Keep changes internal. Prepare queries before motion. Sample conditions for the current tick against committed ground. Process cuts and edits in the existing order, invalidate affected supports, apply eligible sediment changes, evaluate sites and emit observations once before publishing the tick. Sort simultaneous observations by actor then sequence. Natural changes yield to player edits. Read back the resulting revision before drawing.

- **KEEP · [SPEC-06](SPEC-06-world-saves.md)** takes the committed §4 changes. DREG stores geometry, DLIF the unfinished transitions and DLOG discoveries. Rebuild timers from world tick, validate anchors, restore before seating. Playground reset clears these. Returning home preserves them.
- **DUO · [SPEC-96](SPEC-96-ground-coop.md)** receives the same baseline and ordered changes. Share discoveries once across two Divers. A guest arriving halfway through an answer sees its remaining arc. Suppress elapsed sounds and duplicate copies. Exercise with two synthetic actors before live integration.
- **[SPEC-97](SPEC-97-physical-salvage.md)** alone allocates and transfers a physical ItemId. Keep the ferry cradle, crawler relay and receiver seal clear of deposits and new route geometry. A discovered location can refer to an existing cargo anchor. Reading, reopening, streaming or sharing a location creates no stock. Offer route availability and local weather to future convoy planners as read-only facts.

## 7. Edge cases and observable failures

| Disruption | Required result |
|---|---|
| Cut the flume floor above a moving pad while someone reads below | Next probe loses that support. Water lands on the lower layer. Cancel the reading only if its own source or visibility was lost. |
| Close a leak on the same tick as rain ends | Apply the final committed aperture once. Continue from actual depth without a jump or repeated splash. |
| Move home midway through the street trip or a herd passage | The street and herd keep moving. On return, local writing requires current support. |
| Rebuild a sign with generic stock | Restore physical support where valid. A plain plate carries no lost lettering. Existing copies remain. |
| Restore with changed layout or missing grid | Reject incompatible state before apply. Never silently regenerate an edited region. |

## 8. Performance and lifetime

A 64-byte directory entry for each of 256 regions costs 16 KiB before lists. A dense 0.5 m trail mask at four bytes per sample costs 256 KiB per square, 6.25 MiB for 25. Allocate only touched strips. Report actual peaks with two separated actors, changed bricks, queue depths and resident meshes separately. Measure a crest crossing and the last hanger cut under [the performance policy](../06-performance-budgets.md). Drain readers and dispose buffers on failed load and reset.

## 9. Tasks

Paths below refer to [Drywake](../../Assets/Game/App/Drywake/) and [EditMode/App](../../Assets/Game/Tests/EditMode/App/). Add scene and control cases in [PlayMode/App](../../Assets/Game/Tests/PlayMode/App/).

### WILD-001 — Index places and define world changes
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-023
- **Do:** Map existing banks and sites into §4. Record writer decisions and obtain required ADRs.
- **Files:** Valley, Badlands, region definitions and fixtures.
- **Acceptance criteria:** Replaying a signed seam cut and moving edit restores both exact targets once.
- **Tests:** Compare changed cells, anchors and revisions with reversed enumeration and duplicate changes.

### WILD-002 — Stream the valley across cuts
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WILD-001
- **Do:** Implement §5.1 with a fully resident comparison mode.
- **Files:** Sand, VoxelBank, Badlands, GroundLitter and lifetime tests.
- **Acceptance criteria:** Leave and revisit a corner collapse. Ground and parked ride agree with the resident run.
- **Tests:** Delay an old mesh, split viewers, recover across the map, reset during preparation.

### WILD-003 — Bring fronts across the ridge
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WILD-001
- **Do:** Implement §5.2 including forecast, cover and clear control.
- **Files:** DayCycle, Sky, Slipstream, environment audio and schedule tests.
- **Acceptance criteria:** See the curtain before entering it and shelter in the bore. A roof cut admits rain.
- **Tests:** Assert origin arrival, pause, lighting preview, reduced effects and separate regional samples.

### WILD-004 — Change wet beds and exposed sediment
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WILD-002, WILD-003
- **Do:** Implement layered water, changing bench, trails and paired deposits from §5.3.
- **Files:** Badlands, DriveSuspension, Floodline, FloodlineRushes, Sand and route fixtures.
- **Acceptance criteria:** The same ramp carries a pad and a lower wheel. A through-cut removes both contacts.
- **Tests:** Run DrywakeFloodlineTests, breach stacked beds and interrupt a deposit with a parked rig.

### WILD-005 — Record discoveries from real actions
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WILD-001, UXD-003
- **Do:** Add §5.4 fact evaluation, copies, bearing selection and links.
- **Files:** Expeditions, PilotHud, PlaygroundActions and input tests.
- **Acceptance criteria:** Reverse discovery order yields identical links. Destroying a source preserves earlier copies.
- **Tests:** Compare tick 23 and 24, blocked sight, simultaneous readers and recovery between planes.

### WILD-006 — Cross the Hanging Flume
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WILD-004, WILD-005
- **Do:** Build and connect §5.5 including the weighing room and working drains.
- **Files:** Basin, Waterworks, new flume geometry, ExpeditionSound and route fixtures.
- **Acceptance criteria:** Reach the gauges by Undertow, Needle and empty-pack stair. Open and seal the outlet. Return by the lower road.
- **Tests:** Drive both ways, miss a rib, remove the final hanger and inspect each affected layer.

### WILD-007 — Complete the three inland sea returns
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WILD-004, WILD-005
- **Do:** Add §5.6 departures, return paths, orchard and grille repairs.
- **Files:** CrossingStreet, HighWaterMark, BoneChoir, Expeditions and journey tests.
- **Acceptance criteria:** Finish each trip continuously and restore a voice without losing street edits.
- **Tests:** Replay original journey fixtures, enter backwards, remove each clue and sever grille connections.

### WILD-008 — Follow the answering family
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WILD-006, WILD-007
- **Do:** Integrate §5.7 family, prints and flock.
- **Files:** Saltback, ExpeditionView, Expeditions, FloodlineRushes and activity tests.
- **Acceptance criteria:** Follow prints to the hollow and runners to shelter. A blocked breach diverts underground.
- **Tests:** Two listeners, lost perch, missed calf, late viewer and dust erasure.

### WILD-009 — Cut two local return roads
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WILD-004, WILD-005
- **Do:** Connect the §5.7 winch and both §5.8 loops.
- **Files:** Basin, CableWorks, LostFreight, ValleyLandmarks and terrain tests.
- **Acceptance criteria:** Follow the shadow, cut the exit and find the ninth ring between storms.
- **Tests:** Stop and resume the winch, uncover the hull early and revisit all three lockers.

### WILD-010 — Prove one continuous inhabited valley
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WILD-008, WILD-009
- **Do:** Execute §11 and independent system review.
- **Files:** DrywakeProof, route tests, player guide and native run record.
- **Acceptance criteria:** Reproduce the return drive with world changes intact. Reset and repeat with clean sites.
- **Tests:** Compile, integrated EditMode and PlayMode, packed asset audit, Mac and Windows native runs.

## 10. Open questions

| Question | Working default | Decider |
|---|---|---|
| How frequent should weather be after a first drive? | Use §5.2. Record voluntary detours, shelter use and any missed road edge before changing it. | Lead |
| How much of the evacuation should the inscriptions settle? | Retain the count and the unresolved last share. | Owner |

## 11. References and native acceptance

Use [guarded tools](../08-tools.md), [player evidence](../05-testing.md) and [the original drive](../QA-PLAYGROUND.md#inland-sea). Capture a fresh driver leaving the Switchyard in Undertow, seeing the flume from the cistern, taking a wrong chute, cutting the outlet and driving home. Return by Needle after the front. Record actual choices if they differ. Capture a separate uninterrupted spiral, street trip and choir climb with sound. Label scripted positions, staged weather and skipped travel.

Pair each failure and recovery with tick, region, support, water level, observation and affected revisions. Compare both normal cameras, HUD hidden and shown, quiet weather against the six reference plates and a moving dusk through rain. Inspect an edited ride and a fresh cut after drying. Identify the tested executable on each platform. Keep synthetic replay, actual two-player evidence and human judgments distinct.
