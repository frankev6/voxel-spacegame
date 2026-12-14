# SPEC-36 — The breathing sea

| | |
|---|---|
| **Status** | Frank requested amphibious vehicles, underwater exploration and oceans teeming with life. The places, systems and numbers below are proposed. |
| **Area code** | TIDE |
| **Module(s)** | Game.App.Drywake, existing input, voxel, persistence, EditMode and PlayMode modules |
| **Depends on specs** | [Valley](SPEC-98-living-valley.md), [construction](SPEC-95-vehicle-construction.md), [Diver](SPEC-25-diver.md), [controls](SPEC-65-player-experience.md). Integrate [salvage](SPEC-97-physical-salvage.md), [co-op](SPEC-96-ground-coop.md) and [saves](SPEC-06-world-saves.md) by §9. |
| **Milestone** | M4 |

**Playable baseline added after this plan.** [WLD-025](SPEC-94-wasteland.md#wld-025--dive-the-playground-lake) is a solo experiment at Sounding Lake. Its 1.48 km basin, Lantern, two fittings, depth hold, swimming and responsive wildlife are available now. Its dimensions, free breathing and fixed waterline belong to the Playground. Use the [manual route](../QA-PLAYGROUND.md#sounding-lake) for regression. Inspect `Sounding`, `Hydrostat`, `LakeView` and `LakeSound` before implementing the ocean. The task sequence below still covers regional water, progression, ecosystem state, streaming, co-op and saves.

## 1. Purpose

From the strand, a line of white water runs uphill against the waves. Follow it out on four wheels. The bottom drops away. Feather the two screws, flood the side tanks and watch the sun break apart overhead. The streak is thousands of tiny swimmers following a column of warm water. Then the whole column bends. Something the length of a road train has just taken a breath below you.

Leave the driver's seat. Swim between the plates on its back and descend in the shelter of its wake. The floor opens into the vault where the valley's first pumps used to run. One of them is still turning. Go inside to learn what turns it. Get a damaged part back up the cliff, fit it on the original vehicle and drive home.

The test is whether a player goes back to see where the animals went. Let the player learn something useful by looking up, switching off a motor or simply staying still.

## 2. Scope and the actual starting point

Deliver a continuous stretch of ocean in the same Unity world. Include beach driving, afloat travel, deliberate submergence, driving on the bottom, swimming, underwater ejection and boarding, excavation, life at several scales and a resurfacing exit elsewhere. Make the first discovery reachable by swimming straight in from shore. A vehicle changes what a crew can move, the distances they cover and what they can observe. Neither the story ending nor a particular vehicle drawing requires a dive.

Start with the northeastern shelf in §5.1. It proves the ocean systems at playable density. An isolated test tank, scattered fish near Floodline or one enclosed flooded passage cannot satisfy the world requirement. Support adding connected basins and open-water regions by data. Survey the wider coastline and streaming cost before extending the current world rim. Use the 240 × 140 m shelf as the first playable district. Beyond the shelf, prove traversal into a second connected habitat in a streamed extension fixture. Cross its region seam while following a migrating family, return through another inlet and compare portal states on both sides. Leave the three inland sea journeys, the Hanging Flume, the free Playground and the optional companion track intact.

**Read these first.** [Sand](../../Assets/Game/App/Drywake/Sand.cs) sets the present bedrock at −64 m and shapes a shallow channel. [Floodline](../../Assets/Game/App/Drywake/Floodline.cs) draws the surface. [DriveSuspension](../../Assets/Game/App/Drywake/DriveSuspension.cs) can raise a pad contact over an intact bed within an extra 0.56 m. [DriveDiver](../../Assets/Game/App/Drywake/DriveDiver.cs) still treats a large fall as a return home. [Badlands](../../Assets/Game/App/Drywake/Badlands.cs) treats unconverted terrain below the cap as solid. Extending a shader or a hover probe leaves a solid ocean. Prove the hollow with the normal collision queries before dressing it.

## 3. Decisions

1. Build amphibians in the same first-person workshop. Any viable layout can carry the parts. An open Trestle frame floods immediately between its braces. Enamel colour, wear, seat identity, pack load, cargo and damage survive both crossings of the waterline.
2. Give the Diver a closed-loop suit in both modes. Start with unlimited breathing and passive swimming. Depth, current, darkness, broken equipment and route finding create the challenge. Keep the four player-pack mounts free. No repeated surfacing timer, breathable vehicle cabin requirement or upgrade gate on basic swimming.
3. Use one host-owned fixed 60 Hz world. Apply forces continuously. Labels such as floating or submerged change controls and feedback. Never snap a vehicle to a plane or replace it with a different prefab. The player remains the Diver.
4. Keep the ocean a named connected body with a level and a boundary. Small troughs still drain under WILD rules. A tunnel through a sea wall can flood a dry gallery. A ditch cannot empty the ocean. No valley-wide fluid simulation.
5. Give animals understandable needs and tolerances. Avoid mandatory harm, scripted rides, invulnerable invisible walls and cutscenes that take the controls. Keep the established saltback family and its unresolved story separate.

## 4. Data model and authority

Proposed internal data. Obtain an accepted ADR before changing any binding writer, public type, package, save schema or network protocol. Extend the existing [tick order](../POST-MVP.md#source-of-truth-in-one-tick).

| Record | Key and state to commit | Owner and reconstruction |
|---|---|---|
| Sea region | World, layout version, region, body ID, connected water intervals, boundary portals, flow field version, solid revision | WILD and Badlands supply actual connected spaces. Bake untouched intervals once. Rebuild affected connectivity from edits and stored portal states. |
| Pocket | Chamber ID, reachable openings and sills, water level mm, rate remainder, target, transition tick, revision | WILD owns changes. Persist isolated water after resealing. Recompute reachable graph before admitting a body. |
| Wet sample | Body ID, valid interval, local level, immersed fraction, flow velocity, clarity band, revision | Read-only derived query at a point or hull sample. Reject unloaded space. Supply the same result to motion, fauna and effects. |
| Trim | Grid and installation IDs, retained fill in mL per tank, pump remainder, breach, command, target depth mm, mode, blend counters | RIG fittings own fill and condition. DriveSimulation owns movement and the retained target. Persist fill even on a loose salvage item. |
| Diver | Actor, head/chest wet counters, swim state, relative velocity, last clear ascent breadcrumb and seat generation | DriveSimulation uses DVR load and capsule. Revalidate restored anchors. Camera medium stays local. |
| Family | Stable family ID, species, size class, route edge, progress mm, activity, interruption, alarm until tick, next feeding tick, last valid habitat | WILD activity owner. Persist meaningful changes. Recreate nearby shoal members deterministically from family seed and tick. |
| Evidence | Fact ID, supporting place or family, tick, observer, geometry revision, recovered item identity if applicable | WILD owns discovery. HAUL owns the physical item. KEEP serializes one committed world. DUO transmits that same result. |

## 5. Systems and flow

### 5.1 Cut the coast first

**Recheck against the live lake before carving.** The proposed shelf centre below is south of Sounding. Its original northern radius ends at Z 740. [Sounding](../../Assets/Game/App/Drywake/Sounding.cs) begins testing its own footprint beyond Z 799 and switches bedrock at Z 812. The existing ramp is at (110,1,837). Preserve the continuous dive to Forge and its return. Survey both dry and flooded intervals before joining any two basins. A neighbouring coastline alone does not establish flow or a navigable passage. Keep the feeding family and mill distinct from Forge.

Survey the proposed basin centred on (230,670) in world X,Z with initial radii 120 m east and 70 m north, datum Y 0. Keep the floor above −48 m, with a first deep floor at −42 m. Reserve space for player cuts above the current −64 m bound. Verify the terrain and every route in a clean world before freezing coordinates. Record relocated anchors, measured driving widths and the revised layout version together.

| Approach or layer | Build it | What the player reads |
|---|---|---|
| South strand | Run a 9 m wide wet approach from (245,494) through (245,560) to (245,605). Grade the first shore to 1 in 8 for at least 24 m into the water, with a 12 m turning shelf. | Water crosses the tyres, then the hubs, then the sill. The wheels are still visible when the propulsors take over. |
| West beach | Leave a second 10 m wide return at (112,670), visible from the last intake poles. Keep a dry connection around the west lip. | A crew can recover an underpowered rig via the gentler side. Land drivers see an animal shadow crossing under their road. |
| Ribbon beds, 2–9 m | Build staggered shelves, permeable root fans, shell drifts, two erosion slots and an open sand lane. | Moving flashes trace a feeding route. A free swimmer can circle the first reef and surface anywhere above it. |
| Bellmouth, 10–26 m | Carve an immense terraced throat. Leave a full-height break visible from both beaches. Span the drop with a hollow breakable reef. | In one view see the shallows overhead, lights below and a 24 m animal threading between. A rib with a broken end points to the swimmer entrance. |
| Pump vault, 27–42 m | Cut a 54 × 26 m chamber with 16 m clear height into the eastern wall. Leave 9 × 7 m clear on the vehicle approach, a 2.5 × 3 m winding swim bypass and an initially dry upper air gallery. | Old vanes rotate backwards. Follow the bright scraps caught on their seaward faces. Two daylight shafts lead out by different routes. |

Allow at least a 12 m wide, 10 m high unobstructed lane for the large animal outside the vault, with room to turn its full length. Use a cuttable saddle and two bridged inlets on the north side for the extension fixture. Locate its 100 × 60 m open-water feeding ground around (230,765) and survey the existing outer lap before any cut. Keep the road at its original grade with solid approaches and an underwater span below it. If this overlap harms the lap, move the extension east inside the rim and resurvey. Keep the open centre crossing navigable without threading a puzzle. Protect the existing mesa, Waterworks, Bone Choir, outer lap, approach roads and journey grades by survey. Test the deepest point and highest reef at native chase-camera height. A flat blue ceiling over a sparse bowl fails the site.

Lower the actual 2 m cap. Materialize 0.5 m stone where ceilings or cuts need multiple vertical intervals. Use the existing 0.25 m works bank for pump parts, walkways and salvage. Build ledges, broken fans, thick beds with eroded corners, stained joints and dark undersides out of real material. Keep the voxel bedding visible through haze. A diver must be able to pass through a player-cut slot and revisit its exact negative space.

### 5.2 Decide where water exists

Resolve a solid first. In a connected empty span, clip against its own surface elevation. Never infer wetness from Y alone. Query ocean, air gallery, raised trough and dry ground at the same XZ in tests. A tunnel below zero beyond the basin remains dry until a real connection exists.

For each dirty brick, reconstruct face-connected open spans, match portals across signed brick and region boundaries, then propagate reachability from named ocean sources below level. Corners alone do not connect. Keep untouched spans compressed. At loaded edges use the last committed neighbour portal summary. Require both sides before committing a cut that changes connectivity. Stage the cut and resulting topology atomically. Refuse with **Boundary loading** if either side is unavailable. Do not guess wet or pass a body through stale geometry.

Open the lower vault seam. Its connected chamber fills from its floor at 50 mm/tick to the accessible sea level or roof, whichever comes first. A 6 m rise takes 120 ticks. Stop at the committed level on reseal. A lower open outlet to a dry receiving sink drains at 25 mm/tick to the outlet sill when sea supply is absent. Sea supply wins while connected. Support flooding ordinary player-dug pockets by the same rule. Store trapped level and split or join by conserved occupied water volume using the actual span area at each height. On a merge with open sea let the bounded transition settle any difference. Test a simultaneous second cut and a reconnect halfway through fill.

### 5.3 Four wheels, two screws, four tanks

Start from [Roller](SPEC-95-vehicle-construction.md#52-reproducible-builds). Add these generic components. Dimensions are in 0.25 m cells, minima half-open, +Z nose. Use an ordinary working seat and Dynamo. Preserve normal suspension clearance. No global amphibious flag.

| Fitting | Occupancy and default cost in mass | Behaviour and inspection |
|---|---|---|
| Trim tank | 2×2×6, 18 kg empty, 52 HP | Rated sealed displacement 300 L within its 375 L envelope. Variable ballast 0–150 L. Two recessed bands show fill and breach. No power to float. |
| Reversible screw | 2×2×2, 20 kg, 42 HP | 18 kW at full command, up to 2.4 kN per unit in water. One free exhaust cell layer. Distinct rotating guard and flowing debris show direction. |
| Current vane | 2×2×2, 6 kg, 24 HP | Salvageable passive instrument. A folding needle shows local relative flow and a second mark records the last reversal. Fits an ordinary structural face. No automatic navigation. |

**First build trial.** Fit tanks above the deck at X −4 and 2, Y 1, Z −6 and 0 in all four combinations. Each has a lower face on cast plate. Mount the two screws on their rear faces at X −4 and 2, Y 1, Z −8, discharge aft. Keep all four centre columns clear between the tanks for the original chair and Dynamo. Use the forward seat approach. Check the actual pack sweep, driver eye, wheel turn, cooling outlets, rear exhaust and seat entry on the baked geometry. If the fit fails, revise the drawing and the audited values together. Arithmetic proves no clearance claim.

**Weigh it.** The 17-part 656.64 kg Roller becomes a 23-part 768.64 kg dry amphibian. The test fixture uses the original unoccupied mass convention. The solver must use actual committed mass including any supported passengers, contents and attached equipment counted once. At a game density of 1 kg/L four intact full-immersion tanks displace 1,200 kg. Empty reserve is 431.36 kg. Neutral at full immersion needs 431.36 L total, 107.84 L apiece. With a 44 kg test load it needs 96.84 L apiece. An empty lost tank removes 300 L and 18 kg for 149.36 kg reserve. A second leaves a 132.64 kg deficit. Test these as independent states. In a real split recompute any screw or other fitting lost with it.

In the workshop show dry mass, current wet mass, float reserve, neutral range, trim bias and a diagram of the proposed waterline. Distinguish **Sinks even empty**, **Surfaces but cannot dive**, **Can trim** and **No water propulsion**. Allow an otherwise valid road vehicle to launch after a warning. Recalculate on cargo, crew, HP, separation and power changes. Provide the drawing and parts free in Playground. For Expedition propose starter stock at the beach salvage stand, one set per world with individually allocated IDs. Offer replacement manufacture at the Switchyard under PROG prices, subject to the cost check in §7. A swimmer always has physical access.

### 5.4 Make the transition feel continuous

1. At 60 Hz sample four equal horizontal quadrants of each tank at their transformed centres. Clip each vertical column against actual connected water, accounting for body orientation. For near-horizontal columns use bounded subsamples of the rotated volume. Accumulate submerged displaced litres and their centres. Apply upward force at each centre equal to displaced kg × the existing 19.1 m/s² gravity. Use 1/60 s impulses. Only rated chambers give lift in this first model. Avoid credit for an open frame, a flooded wreck or an empty bounding box.
2. Include retained water at its actual tank in mass, inertia and centre of mass. Change mass through the RIG refit path without resetting pose, wheel travel, charge or spin. On intake mix new mass at local current velocity. On release expel at the port's current point velocity. A pump cycle cannot accelerate a stationary chassis in still water. Recompute on installation loss. A detached intact tank carries its fill. A destroyed tank loses lift and spills its contents into that body once.
3. For wetted exterior samples apply opposing drag using velocity at that point relative to the current. Start at 0.3/s longitudinal, 1.7/s sideways and 1.1/s vertical, weighted by immersion and normalized sample weight. Clamp each aggregate directional impulse to the momentum needed to match the flow. Dry chassis on the control lap must take the original solver path. Preserve wheel torque and real bottom contacts. Remove dry-air flip assistance and land parking in free water. Do not create hover contact from a deep free surface.
4. At the first wet exhaust blend screw force by immersed fraction and granted power. Mix signed forward and steer commands as left = throttle + steer and right = throttle − steer, divided together by the larger of 1 or either absolute demand. Check the sign against the authored socket basis. Steer at rest by counter-rotation. Brake requests opposing thrust until relative speed drops below 0.25 m/s. If one screw breaks the real off-centre force yaws the vehicle. A failed unit never supplies corrective torque.
5. Each working tank takes or releases at most 250 mL/tick at 2 kW. At full power from empty, neutral in the basic fixture takes 432 ticks with a partial last step. Allocate pumps with lift, screws with driven contacts, then follow RIG boost, lamps, heat and grant rules. Carry integer mL remainders. Admit water only at a submerged inlet. Permit drained water to leave in air. A powered valve closes on loss of supply. Manual emergency purge vents remaining ballast once at 500 mL/tick per intact tank using a mechanical release. Reset the latch only after reaching the surface with an empty tank. A submerged purge cannot create replacement water or clear heat. Empty reserve still determines if it rises.
6. While submerged with full tank immersion, target neutral fill from current dry mass, then apply a bounded depth correction. Start with +12 L per metre the target lies below the rig, minus 20 L per m/s of downward velocity, clamped to ±60 L total. Distribute to intact tanks within capacity, bias toward the high side for trim and preserve the sum. Saturation is visible. Cross the surface under **Dive** by filling toward maximum until all tanks are wet. Stop that demand after full immersion. Do not use this controller to pin a floating hull to a plane. On a powered stationary exit keep the depth target. An unpowered rig drifts. On the bottom brake only through confirmed contacts.

Validate with two-minute hands-off tests in still water, loaded slopes, a diagonal surf launch at road speed, rocking after a side hit and a missing rear quarter. Target <0.5 m depth error after settling for ten seconds in the symmetric fixture. Tune from recorded trajectories. A hard water-plane impact, input-free spin, instant posture correction or airborne pitch carried into the sea fails.

### 5.5 Let the Diver go anywhere the body fits

Use separate states for the actor and camera. Blend out dry aerial controls at first immersion. Enter water control after chest or central chassis sample is wet for six ticks. Leave after twelve dry ticks, or immediately on verified standing support with head and chest clear for the Diver. On a floating rig allow the wet exhaust plus a floating tank to select water control even with a dry driver. Require release of newly repurposed actions. Keep continuous steering and movement through the transition.

| Context | Keyboard and mouse | Controller and response |
|---|---|---|
| Surface or submerged ride | W/S propel, A/D steer, Space brakes, Q down, E up, F exits. Hold both depth actions for 30 ticks to purge with a progress cue. | Triggers, left stick, south brake, shoulders down/up, north exit. Provide a remappable single purge action and hold alternative. Air yaw cannot trigger a dive. |
| Swimming | WASD moves with view, Space ascends, C descends, Shift kicks, E interacts, F boards, J sheds as before. | Left stick, right stick look, south up, left shoulder down, stick click kicks, west Use, north seat, right shoulder shed. Keep pack offers on land. |
| Hovering or reading | Let go to hold trim or gently tread. Look around without steering the rig. | Use UXD preferred camera, inversion, sensitivity and reduced motion. No mandatory chord. |

Change the ride target at 2 m/s, positive down. Release holds the selected depth. Up to zero requests full surfacing. A bottom below the planned route cannot be assumed. Trace the hull in the direction of motion. Indicate blocked ascent by a ceiling, highlight the nearest previously observed open shaft and leave steering active. Never push through solid rock.

Free swimming starts at 3 m/s horizontal and 2 m/s vertical relative to flow, diagonal input normalized. Scale by 80/(80 + DVR extra kg). A powered kick targets 5 m/s for up to 36 ticks using the existing pack fuel drain, then needs release. Use bubbles and stronger strokes. Preserve enough passive motion with empty fuel and 32 kg of load to swim against the strongest required current of 0.8 m/s. Remove dry jet flame on flooded outlets. Keep the suit's own light and a high-contrast depth scale even when the pack is bare.

Check the actual capsule, both top mounts, two rear mounts and held article against the roof and walls. Allow hand interaction under the same DVR range and occlusion rules. Walk onto shallow support. Provide a graded way out with ordinary steps no higher than 0.39 m and clearance for the loaded suit. Do not hop repeatedly at a waterline. A submerged exit inherits point motion once. Sweep both sides and above. On voluntary failure stay seated and identify the obstruction. If the seat breaks, follow DUO forced release using the last clear water sample before dry fallback. Let another player hold the rig while the swimmer works. Leave coasting velocity intact if both jump.

Track a short ribbon of last clear positions for retracing in silt. Invalidate through a new obstruction. Retain a confirmed return to the last safe shore for a stuck swimmer after ordinary escape fails. Preview where hand cargo will remain. Apply HAUL custody and existing recovery limits. Never return a vehicle or duplicate recovered parts just because the actor surfaced. Check for valid loaded bounds before the old fall reset.

### 5.6 Make the water teem with life

Populate each habitat from its light, current, cover and actual root cells. The first reef should read in layers while the player is still moving. A distant shape interrupts sunlight, a band of animals crosses the intended path, and something small changes behaviour at touching distance. Stop for a minute and see a relationship complete. Return at night and find a different use for the same space.

| Life | Behaviour to build | Response to a player and a second visit |
|---|---|---|
| Sieve gardens | Mineral fans grow across flow at 3–18 m. Flexible translucent fringes trap a bright drifting food band. Upstream fronds bend first. Close each row as the shadow of a large feeder passes. | Touch folds a patch for 180 ticks. A screw scatters its food downstream. A missing root releases that fan and opens the gap permanently. New growth can occupy surviving roots on the next light cycle. |
| Needleglass | Several schools of silver, hollow-bodied grazers feed along the fringes. Groups choose the richest reachable patch. The whole flank turns edge-on to hide, then catches light in a rolling wave. | Within 6 m of a powered screw split around the wake. Rejoin downstream after 300 quiet ticks. A still swimmer can be surrounded. At dusk follow ascending food into open water. |
| Silt masons | Six-legged filterers carry bright shell chips between the floor and the warm return vents. Model legs touching actual rock and a loaded return gait. | Approach fast and they bury, leaving two breathing pores. Wait or cut the lamp and the next trip reveals the buried bypass. Never move player inventory or rebuild a mined wall. |
| Veil hunters | Pairs hang vertically, nearly transparent against the reef ribs. A cloud of grazers bunches against current before a hunter folds through it. | Flee a noisy vehicle. A patient swimmer sees a whole approach, scattering school and return to cover. Change feeding edge if that cover is mined. They do not patrol a circle around the player. |
| Cathedral swimmers | One adult roughly 24 m long and two followers move between feeding corridors. Rows of overlapping plates open sequentially, exposing a luminous filter. At the throat the adult draws in a vertical food column, turns and expels it down the old return pipe. | The moving shadow first reaches the beach. Follow the body at swimming speed during feeding. A blocked channel diverts the family to the west vent. A juvenile noses the idle vane there at night. A second player at the outlet can see the resulting pulse. |

**Simulate the causes.** Give each habitat a capacity, nutrient stock 0–1000 and a bounded graph of edges with depth range, clear radius, target cover and next update. Every 60 ticks add 12 units to connected vent patches and 4 to other rooted gardens. Subtract 8 per feeding school in stable ID order, clamped at zero. Below 120 seek the richest reachable neighbour, ties by edge ID. Reserve capacity before moving. Above 300 allow returning schools. Disturbance interrupts feeding. Seed at least two viable feeding loops per reef so destruction has a visible alternative. Destroy all viable roots and migrants leave for open water. Record the consequence.

**First schedule fixture.** In a 3,600-tick cycle spend 1,800 ticks cruising, 600 approaching, 600 filtering, 240 flushing and 360 peeling away. Start the adult near the southern mouth in the fresh fixture. Derive visible approach cues from actual position. Gate the pulse on a reachable intake, aligned adult and connected water. If obstructed, cancel that pulse and replan. During flush ramp a local 0.8 m/s maximum flow through the pipe and fade it at the outlet. Bound the combined required route current to 0.8 m/s even with weather. A missing feeder leaves still water. A hand bypass always works. A time-of-day preview changes the lighting only.

**Simulate the important bodies.** Each school has one authoritative envelope and feeding count. Derive smaller swimmers from stable local offsets, avoiding the occupied cells, other fish and the two nearest wakes. Never give cosmetic instances rewards, collision damage or save IDs. The host owns the adult's path, up to eight swept body segments, avoidance and pulse. Use gentle separation at the skin. Allow passage between widely spaced outer plates. Prevent trapping a Diver against rock by yielding and withdrawing before the sweep closes. If the fins cannot be traversed safely, widen the physical gap and recheck both cameras. The family cannot carry a seat, clip a wall, sink a rig on contact or force a camera cut.

**Density fixture.** From the sunlit lip target three visible schools of 40–100 individuals, at least two active floor groups, one hunting pair and a readable far animal during approach. Use different depths and directions. At night move the prey up, bring the masons out and expose thin radiant seams on the feeding plates. In the deep shaft use isolated bursts of life so a quiet drop makes the next chamber feel enormous. One uniform cloud of particle sprites fails.

### 5.7 The backward mill

1. On shore the intake still has arrows pointing inland. A submerged return grate faces the wrong way. Show mineral accretion on the side that now receives the pulse. The wall has three rows of worn handprints at successive waterlines. The arrival clue is visible from either beach.
2. Following the animals reveals an old impeller behind a broken wall. During the real flush a visible chain raises a service shutter for 480 ticks. Pause against a body and reopen on obstruction. Release control to the counterweight after the interval. Keep a clear return lever on both faces. A swimmer can hold Use for 90 valid ticks at the lever to raise and mechanically latch the shutter without waiting. A second player can stay outside to direct the vehicle through.
3. The quiet route follows the masons between the ribs. The destructive route cuts a 0.5 m stone seam at the gallery floor and passes through a newly flooded service room. The wide route follows the shutter. Test the narrow route with all four mounts. A rider too wide must see the obstruction from a safe turning pocket.
4. Inside, show an old polished axle passing through a ceramic wall into a nursery. The pump makers extended the axle to make the returning flow aerate nesting beds. Fresh shell growth follows those hand-cut grooves. A small unpowered work light swings each time the clutch engages. The discovery comes from seeing the same pulse on both sides. Leave the other journeys' missing passengers unresolved.
5. Offer a physical choice. A spare current vane rests behind two clips on the service rail. Either install it on the nursery manifold to make the next pulse visible from the beach or bring it home for a working flow instrument. The vane starts clipped to the rail beside the empty indicator mount. The clutch still runs without the indicator. A hand lever and drifting particles remain usable. Let the player bring the same vane back later. A wrecked indicator leaves a readable bent shaft.
6. Require an actual hand pickup, case, rack or tow using HAUL. A solo swimmer can release both clips, carry the 6 kg vane one-handed up the open return and walk it to the shore stand. Another option is a free rack on a longer amphibian. A bare Roller has no cargo space. Refuse boarding with it still in hand until explicitly stowed. Have an unencumbered player drive the vehicle back to collect the dropped article. No remote installation, invisible pocket or compulsory friend.
7. On returning after dark the western overflow exposes a nursery passage through the light of the juveniles. Removing a grille can open the exit early. A removed grille stays gone. Discovery facts record the reversed flow, the working clutch and the installed indicator separately. Seeing one inscription cannot unlock the others.

### 5.8 See and hear depth

Match [the approved material and cycle](../design/wasteland/approved/README.md). Preserve local material identity. Render a shallows view, a half-submerged chase view, a swimmer looking up through the arch and a view from the vault at day, dusk and midnight. Keep cream armour, chipped scarlet and Trestle gaps recognisable in the suit light at depth. No blanket blue screen or inaccessible painted horizon.

- Determine underwater optics from the camera's own interval and the actual entry and exit distances along each ray. Attenuate red first, keep a moving window of sky, darken the undersides of roofs and let shafts stop on rock. A lit dry gallery behind water still has a dry interior. Bound near-surface refraction to prevent doubled tyres or outlines. Reduce caustic contrast with depth and occlusion. Retain clear aim through the first-person visor.
- Keep the geometric datum stable. Displace only visual waves near the surface. Use a continuous crossing mask, short audio transition and independent breathing state. A chase camera above an immersed pilot hears mostly air outside the visor. Test repeated centimetre crossings without full-screen popping, repeating splash sounds or exposure jumps.
- Emit wakes at wet hull edges, silt where real wheels contact fines, bubbles at active screws and displaced pockets on a breach. Let bubbles slide to the underside of a ceiling and collect or disperse. Blend effects in and out over 6–12 ticks. Use sparse suspended grit for speed, clustered pollen in lit water and shadow motion for scale.
- Separate a close mechanical hum, knocks carried through a hull, distant low song and the sudden thinning of noise beneath the shelf. Make every critical sound readable by motion, captions or a patterned light. At reduced particles keep the moving fronds, shutter stroke, animal shadows, lever pose and depth reference. Add a reduced-distortion setting. Do not tie essential clues to hearing, colour vision or rapid flashing.

## 6. Public API and continuity

- **Authority.** Route Dive, Rise, Purge, Use and boarding through the current actor and seat generation. Recheck submerged outlets, clearances and item revisions on the host. A passenger cannot alter ballast. Resending a purge cannot spend a second latch. Replicate committed tank state, changed portal summaries, family phase and limb envelopes relevant to collision. Local fish presentation need not be identical.
- **Save.** Capture tank fill, retained pump fraction, damage, loose items, installed vane, shutter state, held-open safety, family edge, food stock, site facts, water levels and portal revisions on the same committed tick. Cancel uncommitted interaction holds on restore. Stage terrain and wet intervals before placing actors and rigs. Revalidate the swimmer against roof and water. Follow KEEP and DUO settlement for an absent guest. An older world needs a versioned migration with a collision survey or a clear incompatible-world message. Never erase a pre-existing base by stamping a basin.
- **Streaming.** Pin the swept path of both actors, their live rigs and approaching bodies. Transfer a family once across a region border. Keep a compact simulation for unattended active habitats at the same 60-tick cadence. Store last processed tick. A distant observer must not double food updates or summon a second adult. A sleeping rig wakes on changed water, currents, contact loss, load or a broken tank. An unloaded chamber cannot become a breathable shortcut.
- **World modes.** Playground resets the site and fittings. Expedition gives the four tanks and two screws one physical set of stands at the south apron with a transfer rail to the workshop pad. Allow the normal fitting transfer at that stand. Fit by fixture, never silently hand-carry the oversized parts. Teach the two common patterns at the stand before collecting. Include stamped backup drawings on the Switchyard press so a demolished stand cannot lock progress. Any future companion that cannot dive waits at its last safe beach or dry dock. No cargo warp.

## 7. Edge cases and recovery

| Deliberate fault | Visible result and invariant |
|---|---|
| Losing a tank or travelling upside down | Show the changed reserve and failed side immediately. Roll, settle or rise through actual forces. No automatic snap to Y 0. Permit exiting and towing at any depth. |
| A thermal trip under an overhang | Powered depth hold stops. Mechanical purge remains available. Show the ceiling and open return. The empty suit can swim clear. An overhead obstacle cannot be bypassed by recovery spam. |
| A loose part or disconnected hand | Apply HAUL once with inherited point motion. Dense items settle on valid floor. Filled tanks retain ballast. Bundle locally if no legal release. Trigger no reward. |
| Both Divers reach for the last vane | One revision wins. The other sees Taken. Disconnect the winner, resume, quit and reload. Exactly one item or explicitly spent lineage remains. |
| Closing shutter, broken indicator, mined inlet or absent herd | Stop on an obstruction. Leave the hand route and physical alternate path available. Clear stale journal directions and react to cuts at the next commit. |
| Missing water region at speed | Keep the loaded boundary solid to simulation, show streaming delay and resume without tunnelling or a fabricated splash. Record the stall. |
| Total equipment loss | A free swimmer still reaches both ends. Register replacement tank at 18 packets and screw at 20, each 360 powered press ticks. Ordinary full-condition recycling returns 10 or 12 respectively per PROG. Drain water at the stand first. A unique vane yields a single bent core, restored with two packets and 360 press ticks. No market quotation or second starter set. |

## 8. Performance bounds and observability

Start with region-level habitat graphs, a 30 m close swarm, simplified shoals to 90 m and broad silhouettes beyond. Use 10 m hysteresis, enter already in phase and crossfade over 45 ticks. Keep counts stable when the camera rotates or two views overlap. Batch the small bodies. Pool bubbles, fronds and trail geometry. Do not allocate a physics entity per speck. No cosmetic culling of collision, cover, clue state or pump effects.

Expose in the development overlay the water interval and revision at each probe, displaced litres, retained ballast, mass centre, actuator grant, current, depth target, support, family edge, disturbance, school budget, visible instances and latest receipt. Compare the control beach, the fullest daylight reef, surface crossing at speed, the occupied vault and split-player views. Record CPU, GPU, allocations, changed brick count, active portals, streaming stalls and join payload. Use [the existing performance policy](../06-performance-budgets.md). Report misses separately from play failures.

## 9. Tasks

### TIDE-001 — Survey and open the connected shelf
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-024, WILD-004
- **Do:** Survey §5.1 against all live paths. Record the layout version and writer decision. Carve the actual deep cap, portal-connected water and breakable vault.
- **Files:** Sand, Badlands, Floodline, Valley, WILD region tests and the site survey.
- **Acceptance criteria:** Traverse dry road to water in the ordinary scene. Surface, bed, air room and cut share one occupancy revision.
- **Tests:** Cross signed bricks, reopen a seam, isolate a 6 m fill at tick 60 and compare shallow Undertow with the control lap.

### TIDE-002 — Swim the reef without a vehicle
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** TIDE-001, DVR-004, UXD-002
- **Do:** Add §5.5 immersion, swimming, controls, interactions, camera sampling and safe escape. Include basic clear water rendering for the first descent. Test at zero fuel before tuning the pack.
- **Files:** DriveDiver, DriveSimulation, PlaygroundActions, input contexts, Diver presentation and capsule fixtures.
- **Acceptance criteria:** Walk in, dive to the vault, pick up a test sample, swim through the open shaft and walk out on the graded shore in first and third person.
- **Tests:** Hold jump across the boundary, change device, test a loaded pack, brush a ceiling, interrupt a hold, cut the bottom out and return to a dry pocket.

### TIDE-003 — Build a machine that floats by displacement
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** TIDE-001, RIG-005, RIG-006
- **Do:** Add §5.3 tanks and screws to real definitions, bake, workshop and inspection. Implement §5.4 displacement, immersion, fill and split state.
- **Files:** GarageDesigns, ModelLibrary, Workshop, MotorPool, DriveSuspension, bake validation and mass fixtures.
- **Acceptance criteria:** Workshop reports correct reserve and underwater limitations. The original Roller sinks. The modified one floats, lists and changes reserve after a cut.
- **Tests:** Check all 23 envelopes, actual steering sweep, dry smoke test, partial immersion, neutral fill, side damage, separated loaded tank and dry recovery.

### TIDE-004 — Drive a beach to beach dive
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** TIDE-002, TIDE-003
- **Do:** Integrate power, trim, braking, submerged control, boarding and exit. Deliver a first ordinary playable build before adding wildlife.
- **Files:** DriveSimulation, DriveSuspension, DriveDiver, ride HUD and input tests.
- **Acceptance criteria:** Drive off the south strand, dive, steer through the arch, stop, exit, board, surface and climb the west return on the same physical machine.
- **Tests:** One screw, current drift, thermal trip, blocked purge ascent, two-minute stability, wheel contact under water, unpowered re-entry and held air inputs.

### TIDE-005 — Raise a feeding reef
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** TIDE-002, WILD-008
- **Do:** Implement §5.6 garden roots, prey, hunters and builders. Place habitat edges and deterministic interruption rules.
- **Files:** WILD activity records, Badlands, ExpeditionView, regional habitat and renderer tests.
- **Acceptance criteria:** Encounter three different interactions on one unbroken swim. Follow a mason to the side opening and scatter a real feeding band.
- **Tests:** Destroy roots, restore a pocket, mute audio, change light preview, turn away and return. Compare two 60-tick food updates against one catch-up.

### TIDE-006 — Follow a cathedral swimmer to the throat
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** TIDE-005
- **Do:** Add the family, its safe path and timed current. Bind the shadow, plates and food to committed motion.
- **Files:** Activity owner, Valley, DriveSimulation, family pose and clearance tests.
- **Acceptance criteria:** Follow one feeding pass, see the outflow at the other end and force a reroute by changing the actual terrain.
- **Tests:** Block a full-body turn, swim between plates, interrupt alignment, unload a sector and watch the family from both ends. Cross both connecting inlets and verify uninterrupted migration. No orphan pulse or duplicated adult.

### TIDE-007 — Reopen the backward mill
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** TIDE-004, TIDE-006, HAUL-007, PROG-003
- **Do:** Complete §5.7, both beach fixtures, physical vane and replacement recipes. Preserve a solo way in and out after credible damage.
- **Files:** Expeditions, WILD evidence, HAUL custody, HOME press, PROG sheet and site fixtures.
- **Acceptance criteria:** Reach the clutch three ways. Return the actual vane to a machine and reinstall it at the nursery. Revisit with a different approach.
- **Tests:** Test the interrupted latch, obstructed shutter, stale pickup, loaded seat refusal, full rack, service reserve loss and recycling bounds.

### TIDE-008 — Prove the look and sound of a living ocean
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** TIDE-004, TIDE-006, UXD-005
- **Do:** Implement §5.8 and §8, including comfort controls. Recheck the existing approved land treatment from the lip.
- **Files:** Floodline, water and terrain shaders, camera, audio and effects owners, native evidence.
- **Acceptance criteria:** In each light state read the shore, through-surface crossing, swimmer and vault with intact paint and working low-effects cues.
- **Tests:** Half-submerged lens, dry interior, cut shaft, rear screw, camera orbit, dusk through night, school transitions, reduced motion and muted sound.

### TIDE-009 — Keep a flooded world across a disconnect
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** TIDE-007, DUO-010, HAUL-008, KEEP-007
- **Do:** Extend authority, snapshots, staged loading, co-op settlement and migrations under the §6 decision.
- **Files:** DUO host and replay, KEEP capture and loader, HAUL graph, WILD regions and cross-platform fixtures.
- **Acceptance criteria:** Recover mid-fill and mid-dive with the same leaks, handoff, feeding edge and opening. Two actors can swim and pilot independently.
- **Tests:** Inject stale seat commands, loss during purge, duplicate grab, interrupted save, unavailable portal, old layout, two distant viewers and swapped hosts.

### TIDE-010 — Certify a continuous coast and living deep sea
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** TIDE-008, TIDE-009
- **Do:** Run §11 with a fresh driver and an independent technical reviewer. Log failures and retest the exact candidate.
- **Files:** QA-EXPEDITION, native capture, ledger, player controls and reviewer evidence.
- **Acceptance criteria:** A player discovers the reef from the road, makes the underwater trip solo, revisits at night and completes the cooperative return. Original drives remain intact.
- **Tests:** Guarded compile, EditMode, PlayMode, asset checks, Mac and Windows players, offline and real paired runs. Separate staged fixtures from normal exploration.

## 10. Open questions

| Question | Working default | Decider |
|---|---|---|
| How demanding should exploration be? | Unlimited breathing, equipment and route challenges, no vehicle prerequisite. Verify with a curious swimmer and a driver who loses a tank. | Owner |
| How far should the water extend? | Start with §5.1. Include connected open sea, two beaches, a reef, a trench and a deep interior. Validate appetite and streaming before deciding on a larger coastline. | Owner |
| Do built cabins trap air? | Only authored galleries and terrain pockets in this pass. Attribute buoyancy to actual tank installations. Revisit sealed hull analysis once edits, splits and replication work. | Lead |

## 11. References and native acceptance

Record the [field run](../QA-EXPEDITION.md#5-across-the-breathing-sea) on the ordinary build. Keep one unbroken departure, dive and landfall with normal speed, controls, a readable horizon and sound. From the same revision record a quiet unbriefed swimmer, an obstructed ascent and a night return. Show the original Undertow and all three inland journeys against their reference paths. Record missing or changed human observations honestly.

Repeat paired with the other platform hosting. Record both views of the same pulse and the disconnect with host ticks overlaid on a separate debug copy. Compare geometry, seat, tank, vane, settlement and family identity after quit and relaunch. Do not count a fixed camera, cinematic animal flyby, offline replay or a second locally controlled pawn as evidence for a human session.
