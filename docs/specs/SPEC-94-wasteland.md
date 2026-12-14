# SPEC-94 — Drywake · The Switchyard playground

| | |
|---|---|
| **Status** | Current game under [ADR-0129](../decisions/ADR-0129-drywake-main.md). Solo MVP accepted by Frank on 12 December 2026. Preserve it as the playable baseline. |
| **Area code** | WLD |
| **Module(s)** | Game.App, Game.Simulation, Game.Voxel, Game.Presentation, Game.Input and their existing content, Editor and test paths |
| **Depends on specs** | SPEC-02 fixed tick, SPEC-04 block data, SPEC-10–13 voxel structures, rendering, physics and destruction. Preserve SPEC-90 replication boundaries. |
| **Milestone** | M4, playable ground sandbox |

**Start here after a handoff.** [ADR-0127](../decisions/ADR-0127-drywake-playground.md) records Frank’s change of priority. This replaces the eight-build roadmap proposed in chat. The [initial idea](../design/ideas/wasteland-buggies.md) explains the longer-term game. The [field guide](../design/wasteland/r2/index.html#routes) supplies design references. The [ledger](../LEDGER.md) records what actually works.

[Playground](#1-purpose) · [Scope](#2-scope) · [Rides](#31-the-rides) · [Map](#32-the-valley) · [Simulation](#4-data-model) · [Feel](#5-systems-services-and-flow) · [Cleanup](#8-performance-and-removing-the-space-game) · [Assignments](#9-tasks) · [Playtest](#11-references-and-final-playtest)

## MVP acceptance and next work

**WLD-030 · 14 December.** The entire map and its content remain test fixtures only. No existing Playground content carries into the final game. Treat the proposed wider scope and loop as under owner review. Collect annotations through the [private HTML review](../08-tools.md#comments-on-private-html). Keep routine QA internal. Show one to three images when they answer the question and short clips for meaningful motion. Keep the original visual references for checking the treatment.

On 12 December 2026 Frank accepted the visual quality and existing mechanics after about one hour of play. He reports Daniel played successfully for about one hour on PC. This supersedes the outstanding MVP review conditions for WLD-010, WLD-012 and WLD-019. The per-shot records, known differences and manual proof recipes remain valid reference material. No specific package hash, exact image equivalence, named expedition route result or online session follows from this report.

This document records the original slice. For work deferred by §2 read [Beyond the playground](../POST-MVP.md), the [playable order](../ROADMAP.md) and the new domain specs. The historic prototype comparison and staffing notes below describe the migration.

## 1. Purpose

**Would you do another lap if the game gave you nothing for it?**

You start on the service deck above a yard full of machines. You can see a high dune through the open doors, hear sand rattling across the roof and watch dust coming off the crest. Take the steps to the Keel or hop the rail and feather the pack down beside Needle. Pick a landmark and go.

On the way back, a bad landing tears off a guard. Leave the damaged car where it stopped. Jet to the roof, take a bike through the gallery, then come back in the crawler to see the same drop from below. The car, its missing plate and the hole in the wall are still there. Nothing assigned this outing. That freedom is the first slice.

**Current slice.** Start on foot with ten rides and a vertical, editable hideout. Three rigs carry interchangeable mounts for an optional fight. Judge tyre contact, wind, dust, camera, landing and recovery on a free drive first. The patrol should add a fresh challenge without interrupting that drive.

## 2. Scope

| Deliver in this slice | Defer until the playground feels right |
|---|---|
| Native Mac and Windows x64 playtest builds and Drywake as the normal Editor Play path | Browser runtime work, additional platform ports and store packaging |
| One continuous, varied basin with a large walkable and driveable hideout. Free route choice from spawn. | A campaign map, separate level loads, faction territory or procedural world scale for its own sake |
| The Diver, first and third person, pack flight, physical boarding, moving ejection, riding and landing | Additional playable suits, online sessions, matchmaking and remote prediction tuning |
| All ten retained machines physically available, with distinct handling, working seats and visible damage | Unlocks, rarity, purchasing, heists, campaign pursuit outside a called patrol, a job board, extraction, loot or combat balance |
| Edit, break, test, leave, return and repair during one session. Unlimited workshop parts. | Crafting, permanent inventory, cross-session saves, a complete blueprint editor and campaign progression |
| Remove ship-only code and content. Keep the shared DOTS simulation and replication path usable. | A wholesale engine rewrite or a multiplayer milestone disguised as cleanup |

### Salt Road at the start of the migration

The reference is the [Salt Road Unity player source](../../Assets/Game/App/Drywake) at `6d6133e8`. Keep its runnable build during the transition. The JavaScript sketch is frozen. Report an engine or licensing blocker to Frank immediately.

| Existing shortcut | Required change |
|---|---|
| `DriveSimulation` owns a single Car, Diver and scripted Truck. `Valley` answers mass, wheels and power for one car. | A pilot occupies a seat on one of many independent bodies. Every control and query resolves the actual body. |
| `DriveSuspension` samples four fixed offsets and applies a common drive model. | Per-fitting support, tyre slip, suspension and mass response. Bikes, trikes, hover and multi-axle vehicles must work on their own terms. |
| `RigView` swaps suit poses and bobs a rigid body. | Articulated locomotion, planted feet, seated hands and believable transitions at walking speed and at speed over ground. |
| `MotorPool` permits single structural cells. `VoxelShape` builds private compounds. Removing a plate changes mass. | Placed parts own their footprints, functionality and support. Damage can change contact, propulsion, control and structure. |
| `Sand` uses a height lattice. `Badlands` uses half-metre masks with a local support check. | Solid, editable terrain including cuts, ceilings and supports. Smooth tyre contacts across voxel seams. Eliminate invisible floors and detached rock suspended beyond the local cut window. |
| `Slipstream` emits wheel and jet puffs. The test road and HUD lead to a truck. | Ground-specific trails, wind across the landscape at rest, believable speed cues and navigable landmarks without a mission. |
| The build switches off ship boot and temporarily parks GameRoot. | Drywake owns normal Play and build. Remove ship-only sources, import roots and boot dependencies from the branch. |

## 3. Decisions

The following are slice requirements. Layout dimensions, vehicle tuning, key bindings and route names are working defaults for playtesting. The lead counts the earlier Spar and Mantle and the eight-wheel Breakwater among the selectable designs. That interpretation gives ten choices. The original art rules still apply. Use original procedural or owned art, SIL OFL fonts and approval for each AI-generated asset. No borrowed game art. Judge progress from matching native captures and playable builds.

### 3.1 The rides

**One Diver, one controlled vehicle.** Frank clarified this on December 12. The yard is a place to find rides. There is no owned fleet, selection roster, command group, escort order, shared throttle or remote driving. Leave a seat and the vehicle coasts under its own momentum. Recovery applies to one physical machine. The Breakwater can provide a moving platform without granting a second steering channel.

Every retained design is a physical, immediately usable machine. The nine smaller rides and the Breakwater have fixed home pitches. Keep [Keel, Spar and Mantle](../design/wasteland/index.html#rigs), [the specialists](../design/wasteland/r2/index.html#fleet), [both bikes and the skiff](../design/wasteland/r2/index.html#road) and [the hauler](../design/wasteland/r2/index.html#raid). Build the earlier silhouettes with Foundry and Trestle. Retire the rejected shell kit completely. Paint variants and kit comparisons do not count as extra vehicles.

| Parked at | Machine | Why pick it | What the driver should feel or see |
|---|---|---|---|
| Central repair apron | **Keel**, two-seat 4×4 | The reference for mixed ground | Predictable brake turn, progressive rear slip and an easy recovery. Carries a useful line on every main route. |
| Open frame hoist | **Spar**, light 4×4 | See the front tyres and place them precisely | Quick direction changes and clean sight lines between braces. Skips sideways sooner in deep ruts. |
| Quarry steps | **Mantle**, 6×6 crawler | Crawl over broken ledges | Low gearing and independent articulation. Stays planted with a wheel hanging, gives up speed on salt. |
| Freight shed | **Ballast**, six flotation tyres | Keep moving on soft sand under load | Wide tyre print and long braking distance. Rolls more slowly onto its outside springs than Mantle. |
| Launch rail | **Kite**, short jump rig | Clear a missing span from a short approach | Paired jump jets give one legible impulse. A visible recharge, no sustained flight. Losing one jet biases the kick. |
| Side gate | **Splinter**, narrow trike | Carry speed through a slot | Fast sprint and precise front placement. Unload the inside wheel on a hard turn and feel the limit. |
| Catwalk ramp | **Needle**, trail bike | Ride the service path and narrow shelf | Light steering, easy low-speed balance, visible lean. Forgives a correction that Vandal would punish. |
| Raised sprint bay | **Vandal**, late-game bike | Chase top speed on a long straight | A stretched wheelbase, planted rear and hard jet surge. Needs space to turn. Available immediately here. |
| Brine slipway | **Undertow**, four lift pads | Cross the shallows and slide across salt | No wheel contacts. Each pad follows available ground within its lift range. Dips over voids, lists on a lost pad, throws spray. |
| Outer through-bay | **Breakwater**, eight-wheel hauler | Drive a moving landmark or practise boarding | Wide turning sweep, delayed load transfer, axle-by-axle impacts and an accessible cab. Starts parked. Momentum after exit carries the Diver on its deck. No prize or timer. |

**Pickup rule.** Walk to a particular seat or saddle, look at it and use the same action on every machine. A menu may locate a machine or recover a wreck. It cannot stand in for the parked machines. First show Keel and Needle together. A second four-wheel reskin would hide the hardest transition.

### 3.2 The valley

Build the Switchyard into a disused cable interchange on the edge of a salt basin. A shaded repair hall opens directly onto three kinds of ground. The hanging service decks climb into the gorge. From the starting rail the skyline reads left to right as a broken viaduct, a pale salt pan and a red arch. A moving windsock and cables show the wind. Keep giant decorative gears and flag forests out.

The sketch shows connections, independent of scale. Each line goes both ways or has a nearby rideable return. The north and south rims wrap around outside the yard. Driving through the hideout is optional.

```text
                THE CUT ─── high bridge ─── rock shelf ─── DUNE SEA
                   │   ╲                      │       ╲       │
             switchbacks     upper path    launch lip   natural arch
                   │         ╲                │              │
           HANGING YARD ─────── SWITCHYARD ═══ fast apron ═══ wind bowl
                   │             ║     ╲                     │
              quarry steps       ║      ╲             mountain bore
                   │             ║       ╲               ╱   │
              FLOODLINE ═════ SALT PAN ═══ brine shelf ═══ canyon bypass
```

**Scale by time behind the wheel.** Start with a roughly 2 × 2 km playable envelope, expanding only where the landmarks and travel justify it. Aim for 10–20 seconds to the first interesting choice in a Keel, 30–60 seconds between major landmarks and a 2–4 minute outer lap. Measure those trips at normal throttle. If they feel empty, fix the route, sight line or spacing first. A player must be able to turn off the marked track and discover a useful line.

| Place | What draws you out | Terrain, alternative and payoff |
|---|---|---|
| Dune Sea | Sand streaming off tall, asymmetric crests | A shallow windward face into a blind drop, a banked bowl and a ridge run. Cross diagonally for grip or square up for air. The low trough rejoins without a reset. |
| Arch and rock shelf | A wedge of daylight above the road | Two driveable lines under layered sandstone. A rock ramp climbs over traffic. A long landing face catches modest jumps. A side scramble reaches the crown on foot. |
| Mountain bore | A second mouth visible through the first | A broad vaulted shortcut, room to pass the hauler, a fork with a daylight shaft and a destructible side chamber. The longer outside bypass has a faster exit. |
| The Cut | Cool shade, exposed strata and high bridges | A distinct vertical gorge with rim, mid-shelf and floor. A heavy vehicle can take switchbacks. Bikes use the narrower gallery. Broken spans have lower routes. |
| Salt pan and Floodline | Pale open horizon, low mirage and strips of water | A long acceleration run, hard crust, shallow brine and the old cistern. Feel the transition at the tyres. A pier and dry service causeway reward different machines. |
| Hanging Yard | Freight platforms and a suspended service walk | Reach the upper deck by traversing, jetting or taking the quarry ramp. Drop into a rough articulation course. Reuse the site as a place, with its co-op puzzle and rewards deferred. |

Require an outer loop, two shorter intersecting loops, cross-country cuts and multiple approaches to each landmark. Never make all roads funnel through the arch. Keep the sun and major landmarks consistent when crossing regions. Surfaces blend across a shared landscape. A change of colour alone does not define a biome. Use cliffs, increasing slope, water and visible return lines to lead the player back before any technical boundary.

#### Exploration and return trips

Frank’s December 12 feedback puts two passes over the whole valley after the six-view lighting and material match. Treat these examples as starting points. Keep the solo playground free of compulsory objectives.

1. **Reasons to stop.** Use the view from each exit to draw a driver toward a different reachable place. Give each stretch of empty ground a purpose such as a run-up, a sight line or a loose surface that changes the driving line. Bury broken vehicle hulls at different angles in the sand. Let a Diver follow an exposed fitting into the wreck and uncover treasure through excavation. Try an optional cache guarded by automated turrets. Preserve a route around the encounter, a way in on foot and room to drive away. Keep the reward tangible during this session.
2. **Terrain and return trips.** Finish the water as a place with readable depth, banks, ripples, wakes, spray and a reason to bring Undertow. Try a low wetland where tall grass bends and stays flattened in the vehicle tracks, with dust giving way to seeds and moisture. Vary traction, geology, roadside silhouettes and colour from region to region. Revisit every route from both directions and all three lighting phases. Look for gaps, repeated props, inaccessible ledges and terrain that appears passable but breaks a bike.

**December 12 playtest choice.** Frank asked to continue through the full spec after driving Handling. The first optional finds are three enamel caches. A stranded sand ferry in the wind bowl, a cable crawler beside the quarry and a receiver under the skylight share the same physical locker cue. Expose a seam in the voxel grid and walk up to collect. A jumpable sorting pulse at the crawler keeps the detour playful. A ride can wear a recovered finish independently of its neighbours. Keep workshop parts free and every route open. A reset clears finds and finishes. These are session discoveries, with no inventory, saved economy or mission.

**Valley Run route.** Missing the broken lower bridge drops the rider to the floor. Recover there with G then 3. Climb the western shelf under the service gallery, follow the hairpin and cross the high bridge. The eastern switchbacks provide another way out. The high deck and the road below must stay separate when excavated. Check both wheel lines where sand meets the ends of the steel deck.

Judge the result as a representative piece of the final world. Record where a fresh player stops, climbs, doubles back for a find or chooses a different machine on a second trip. The examples above are exploratory and do not add a campaign or a heist gate.

### 3.3 The Switchyard is a playground in its own right

- **First view.** Place the Diver at the open edge of the mezzanine, already controllable. Show at least two contrasting rides, a choice of routes and a moving environmental detail in the first frame. A quick drop to Keel or Needle takes about ten seconds on foot. Every pitch is reachable without jet fuel.
- **Ground floor.** A drive-through workshop, open repair pits with side ramps, parts racks and a turning apron big enough for the hauler. A bike can cross the hall on a narrow service line. A car can drift a complete loop past the workbenches without reversing. Give the hauler its own straight entry and room to turn outside.
- **Upper works.** Stairs, a hoist, a roof runway, recessed cable galleries, a broken span and a route down into the gorge. Climb to scout a landing, drop into a seat or use the roof as a takeoff. Use lighting, wear, tyre paths and exposed structure to guide movement.
- **Practice at home.** A one-wheel step, uneven sleepers, a compression dip, a slalom under the deck, a small jump and a sacrificial wall belong to the industrial yard. Leave no abstract test cubes or floating race gates in the normal view.
- **Change it.** The inhabited floor, walls, supports, ramps and decks are voxel structures. Cut a new door, steal a slab for a wheel guard, extend a ramp, undermine a platform, drive through the result. Keep these changes when leaving and returning during the session. Decorative cables, lights and decals lose their attachment when their supporting cells disappear.
- **Recover without friction.** Offer separate actions to right the current body, recover a particular vehicle to a free pitch, restore that vehicle, or reset the whole playground. Recovery preserves damage and edits. Restoration rebuilds only the selected vehicle from its current session plan. Label the destructive full reset distinctly. Provide a safe fallback for a collapsed spawn deck or every pitch being occupied.

## 4. Data model

### 4.1 Ground simulation and ownership

Use the existing Unity 6.6 ECS/DOTS voxel architecture. [Architecture §§3, 5, 6 and 8](../01-architecture.md), [SPEC-10](SPEC-10-voxel-data-model.md), [SPEC-11](SPEC-11-voxel-rendering.md), [SPEC-12](SPEC-12-voxel-physics.md), [SPEC-13](SPEC-13-damage-destruction.md) and [SPEC-90](SPEC-90-coop-prototype.md) govern reused code. Preserve a single fixed 60 Hz authority. The scene, input and camera may never be alternate simulation writers.

This table specifies information and ownership. Field names below are descriptive, internal to the experiment. Reuse equivalent existing definitions. No new public API, network packet or assembly reference is ratified here.

| Record | Minimum information | Sole responsibility |
|---|---|---|
| Vehicle design | Stable content ID, voxel blueprint, functional block instances with local attachment poses, axes and tuning, default home pitch | Content defines the original. A spawned grid owns its changes. |
| Vehicle instance | Grid PersistentId, active seat references, per-contact compression, slip and powered state, hover or boost state, last accepted input tick | Ground motion computes requests. Existing grid mass, collider and physics writers own the resulting body. |
| Pilot and seat | Stable pilot identity, locomotion state, grid identity plus seat instance, local seat anchor, support identity, held and edge inputs, pack charge | One authority resolves occupancy and transfer in a single tick. Derive both views of occupancy from that decision. |
| Environment | Stable region and brick coordinates, grid cell size, material or surface ID, occupancy and edit revision, anchor information | World generation provides the starting volume. One edit path resolves mutations and invalidates dependent caches. |
| Interaction | Tick, actor, sequence, target identity, operation, local cell or fitting, orientation, expected relevant revision | Validate at consumption, apply once, return success or a reason. Never identify a target by a scene name, array order or camera position alone. |
| Presentation | Previous and current poses, suspension travel, wheel rotation, impact energy, ground material, slip, jet and wind samples | Read-only animation, camera, sound, UI and particles. Losing a frame or culling dust cannot change grip. |

Use the existing 16³ brick representation, stable definition IDs and legal block orientations. A cell is part of a grid, never an individual GameObject. The starting placement cell is 25 cm on rigs and the Switchyard, 50 cm on hard terrain. A placement can span several cells. The horizontal **2 × 1 jetpack** has two 50 cm socket positions across, with **two top and two rear** attachment faces. Its physical representation and the construction grid must agree. Keep all four accessible. For future [characters](SPEC-25-diver.md), the wearer manages all four relic slots. Preserve flight and seating for every body plan. The solo playground must work with the stock pack and no companion.

### 4.2 One tick, multiple machines

```mermaid
flowchart LR
    A[Sample input] --> B[Resolve pilot and seat for this tick]
    B --> C[Read supports, contacts and fitted parts]
    C --> D[Submit forces and impulses]
    D --> E[Unity Physics]
    E --> F[Resolve impacts, voxel edits and support changes]
    F --> G[Publish authoritative results]
    G --> H[Camera, sound, HUD and particles]
    G --> I[Next tick and replica data]
```

This is the flow of information. Use the actual group ordering and installation deadlines of the shared engine. Read committed geometry for the tick. Apply structural changes through the existing request streams and command buffers at their owning stages. A collision can invalidate a seat after a command was accepted. Resolve the invalidation once before the next driver command. Keep the last safe pose for recovery.

1. Sample edge actions once across catch-up ticks. Preserve them across render frames with no tick. Solve input in pilot space on foot, in the occupied vehicle’s local frame while driving.
2. Evaluate occupied and moving unattended vehicles. Let settled bodies sleep. Wake them for contact, a valid edit, a new pilot or loss of support. Seat release removes control input and leaves physical velocity intact.
3. Apply tyre, lift and pack effects at their actual points of application. Follow existing impulse ownership, including `ImpulseRequest` where required. Preserve lateral, vertical and angular motion. Resolve gravity for the ground path explicitly. Avoid applying both space constraints and a ground solver to one body.
4. Resolve damage, restored cells and detached structures through the shared writers. Re-evaluate lost supports, active devices and drivers before applying further thrust. Do not double-emit detached cells as both physical pieces and debris.
5. Animate from the results. Interpolate presentation, never feed smoothed camera movement or particles back into simulation.

### 4.3 Networking guardrails for a solo build

- Run locally with `SimRole` Solo. Leave shared authority and data paths usable by Host. Keep transport idle. [ADR-0116](../decisions/ADR-0116-coop-prototype-host-authority.md) and SPEC-90 remain the reference for host decisions, snapshots, cell deltas, splits and replica application.
- Use grid `PersistentId` and the existing chunk identity convention. A seat is part of a grid and can move on a split. Revalidate its identity after a rebuild. Never send a Unity object reference, raw ECS entity index or a transient selection index as persistent identity.
- Resolve simultaneous seat requests against one previous state in a deterministic tick and actor order. A duplicate edge cannot board and then immediately eject. Reject stale edits without partial occupancy. A lost seat leaves exactly one Diver in a safe pose with inherited motion.
- Keep existing `Game.Net`, `ReplicaVoxelApi`, replica readers and tests working while removing space dependencies. Exercise identity and replay with recorded local inputs and an offline fixture with two synthetic actors. No lobby, sockets, second client or new wire protocol is required for this slice.

## 5. Systems, services and flow

### 5.1 Handling is the first feel test

The Keel should be quick to understand and rewarding to correct. Give the driver a visible warning before grip goes, a way to bring the back end around and a clear moment when the tyres bite again. Resist the temptation to hide physics problems with camera shake or a permanent upright constraint.

| Situation | Required response | How to judge it in the yard |
|---|---|---|
| Pull away, crawl, brake, reverse | Smooth torque at low input. Brake through forward motion before reversing. Pitch builds under braking, settles on release. | Ease onto the inspection ramp, stop halfway, back off without a launch or rapid direction toggles. |
| One wheel rises | Each wheel samples its own surface, compression, travel rate, available load and steering axis. Droop, compression stop and damping remain bounded. | Crawl diagonally over the sleepers. The first tyre climbs while the opposite stays planted. Film from the side. |
| Corner and slide | Speed-sensitive steering, progressive slip, combined cornering and braking grip, controllable rear breakaway. Recover by easing off and countersteering. | Slalom on hardpack, then repeat on sand. A novice can stay straight. An intentional slide can finish pointing down the exit. |
| Crest and land | Keep takeoff velocity and pitch. An unloaded wheel cannot steer or drive through air. Allow a natural roll or bad landing. Compress then settle without pogoing or clipping. | Drive the lip slow, fast and diagonally. Compare clean four-wheel, one-corner and nose-first landings. |
| Contact or rollover | Glancing hits scrape and redirect. Square impacts transfer impulse and break exposed cells. A rollover has weight and a deliberate recovery. | Clip a post with one corner, hit the same post square, then slide the roof down a bank. |
| Refit | Derive mass, centre, inertia, drive, spring loads and active contact count from fitted cells and devices. Adding weight high up changes roll. | Compare the same Keel with a low cast load, the same mass on its roof, then a lighter frame over the exact same route. |

**Preview feedback, December 12.** Frank singled out Vandal as the most fun ride. Use it to judge the next drive.

- Keep thrust available in flight with Shift. The jet follows the vehicle and spends the same reserve through a jump. Plain tyres give no airborne drive. The pilot can pitch, roll and yaw and arrest a spin before touchdown. Carrying W over a lip must preserve the takeoff angle until the driver releases it. Make a deliberate flip possible and a mistimed landing costly. Let the chase view keep the landing in sight.
- Link both brakes on a bike. A hard stop after a small turn should finish pointing down the road. Keep rear breakaway available on four wheels.
- Ride both sides of the bore and the stepped arch road from the floor to the deck with Vandal, Needle and Keel. The steel steps remain individual breakable cells. Respect missing treads, sharp drops and full-height impacts.
- Restore the active or last design next to the pilot with G then 3. Check room for the complete edited body before rebuilding. Keep the same seat and role. Preserve nearby builds, cuts and all other vehicles.

**Handling review, December 12.** Repeat the same 60 Hz inputs on the stock designs before and after changes. Keep deliberate rollovers, broken suspension and poor landings possible.

- Size the pitch and roll response for small landing corrections. A held ground turn or brake crossing a crest must not command a flip. A fresh direction works immediately after the brief takeoff grace. Release to slow a rotation and use Space for a stronger catch. Preserve velocity, including with airborne thrust.
- In chase view follow the direction of travel when backing up. A brief rebound should leave the view stable. Look through the turn while the car pivots underneath, keep manual look and cockpit separate and check a fast S to W turnaround with and without reduced motion.
- Compare maximum steering at the same approach speed and through a full-throttle turn, especially Splinter, Vandal and Needle. The trike needs useful steering beyond walking speed. Check for unwanted rotation and wheel lift with W alone on hardpack, the off-centre sleeper, the jump approach and a bank in the wind bowl. Repeat with lateral slip. Steering should remain predictable over broken ground without concealing damage or removing deliberate slides.
- On dismount at a stop, engage the parking brake while the vehicle stands on supported static ground below 50°. Release on boarding, loss of support or impact. Keep an ejected vehicle rolling. A steep slope at or above 50° still lets an unattended machine slide.
- With a driver aboard, give a slow, supported vehicle balanced on a flank time to settle. If it hangs there, gradually tip it to the tyres or roof. Leave free flight, moving crashes, empty rigs and a settled roof alone. No repair, translation or change to fitted blocks. Keep R available.

**Wheel model.** Derive contact positions, radius, rest length, travel, steering, drive, braking and tread from the fitted modules. Prefer a swept footprint over a single ray at sharp edges. A spring reacts to compression and relative hub speed along its axis. Clamp extension forces so tyres cannot pull the ground. Compute slip relative to the contacted surface, including moving supports. Limit the combined tyre force by normal load and surface grip. Use the contact lever arm for weight transfer. Never multiply the complete rig by a single grip factor when a single tyre is lost.

**Special cases.** Assist a bike at walking pace and blend into turn-dependent lean as speed builds. A trike can lift its inside wheel. Six and eight wheelers resolve intermediate axles even when the ends hang free. Hover pads apply bounded lift and damping independently, with lateral drift and finite recovery. A missing pad produces a real moment. Tune suspension per supported mass and use separate compression and rebound behaviour where it earns its complexity.

**Surface response.** Hardpack gives predictable grip. Deep sand builds rolling resistance and a bow of thrown grains. Broken sandstone gives sharp individual hits. Salt permits long fast runs and a less forgiving slide. Shallow brine produces drag, spray and a different tyre sound. Surface identity comes from the same contact the tyre is using. Changing the shader alone fails this test.

### 5.2 The Diver is the player

- **Locomotion.** Accelerate into a single full-input 7.5 m/s pace with proportional analog control, turn on planted feet, step over modest block edges and slide down slopes too steep to stand on. Include a forgiving jump buffer, a brief grounded grace period, tunable air steering, ordinary steps up to 0.39 m and landing recovery proportional to impact. A low step cannot strand a player out of fuel. Remove player climbing, ledge grabs and the extra held-jump step. Preserve tap jump and powered flight.
- **Animation.** The helmet, scarf, harness, heavy boots and pack keep the [Diver silhouette](../design/wasteland/r2/img/diver.jpg). Animate pelvis, torso, arms, knees, feet and head independently. Match stride to actual speed and ground, plant feet on uneven surfaces and hands on controls. Show takeoff, fall, brace, slide, steering, bike lean and dismount. Swapping two rigid statues or bobbing a static mesh fails.
- **Pack.** Jump once on a tap. Holding continues into thrust with a clear ignition, steerable acceleration, conserved horizontal momentum, fuel feedback and a soft cutoff. Let the pilot feather the descent and recover fuel on safe support, including a moving deck. Avoid infinite thrust from grazing walls. Exhaust moves grit only near the surface.
- **Perspective.** V swaps between first and third person on foot and in a seat. Preserve orientation, aim and control through the swap. In first person show hands, tool or bars, dashboard and useful sight lines. Keep the pack, face, visor and seat mesh clear of the camera. The chase camera retracts under an arch, then returns smoothly. On dismount, keep the pilot clear of the rolling tyres. When the camera cannot see the pilot past the departing vehicle, use the helmet view until the shoulder remains clear, then restore the chosen view. Provide restrained motion and shake settings.
- **Interaction.** F targets a visible, reachable seat with an unobstructed approach. Show machine, seat and action near the target. Driver, passenger, saddle and exposed controls have distinct anchors. Resolve the aimed seat by aim and distance with a stable tie-break. For an unmanned vehicle prefer its closest clear driver position within 4.3 m of the eye and 2.25 m of the selected seat. Otherwise keep the selected seat. Prompt and F use the same query. The nearby Forge find prompt retains priority until DVR-001. Never board through a wall. Occupying a passenger seat grants no steering.
- **Exit at speed.** Test the preferred side, alternate side and safe roof clearance. If all fail, remain seated and explain why. On exit inherit the velocity of the actual seat point, including rotation, then add the eject impulse. The released rig continues to roll, collide, tumble or settle. Jet input may continue immediately. Transfer onto moving decks in their local frame and inherit the correct point velocity on departure.

### 5.3 Breakage you can drive through

**Foundry and Trestle share a grid.** Retain the current comparison values as a starting point. Foundry weighs 2.72 kg per occupied cell with 68 HP per intact fitting. Trestle weighs 1.02 kg per cell with 26 HP per fitting. A 3 × 2 × 1 swap therefore trades 16.32 kg for 6.12 kg. Vary the footprint and orientation. A builder can protect a wheel with ordinary plates or extend a walkway with those same parts. No mandatory left-door or bumper parts.

- B on foot opens first-person construction. Offer immediate add, pull, rotate and repair. Show the actual selected model at the snapped orientation and footprint, including device details. Show invalid overlap, missing support, blocked access or wheel travel before committing. Structural blocks and the ride-critical fittings are replaceable in the bay. Pulling a cast or frame cell from the hall selects its matching piece for the next fit. Use free stock. This is a way to change how a machine feels within a minute.
- Keep the intended build per vehicle in memory for this run. Record successful fits and pulls. A crash can detach a section without changing the plan. A new installation in a damaged socket replaces the old one. E patches one damaged fitting in place. G then 3 repairs the current rig or the last one driven or edited, restoring lost fittings and paint. A blocked repair changes nothing. The confirmed playground reset or a fresh launch returns to factory designs.
- Check seat clearance in either build order, including when a stock saddle goes back in after a guard is added. Trestle can span a sight line outside the suit. Recheck all occupied cells at commit. A moving support under the tyres contributes the velocity of the contact point and receives the opposite impulse.
- Apply damage near the actual point of contact using relative speed, effective mass, direction and material. A glancing scrape, a flat landing and a nose-first impact have different outcomes. The same repeatable impact should discriminate between exposed Trestle and a protective cast plate. Keep light bumps playable.
- Losing a steered wheel changes steering, a torn jet changes thrust, a broken seat releases its rider and a detached load lightens its parent. Separate an unsupported assembly into a body with inherited point and angular velocity where the shared engine supports it. Small chips can be cosmetic. Keep meaningful chunks physical and avoid permanent debris buildup.
- Use breakable volume for cliffs, cave ceilings, ramps, bridges, workshop floors and load-bearing props. A material seam can cross many cells. Surface wear and finer relief must follow newly exposed interiors. Sand may interpolate the tyre surface over its editable volume. A height-only sheet cannot close an excavated tunnel, bridge a cut invisibly or carry a tyre over a void.
- Resolve support across brick and region boundaries, including the final supporting cell. Bedrock and deliberate foundation anchors may hold a bridge. A cut-window boundary cannot act as glue. Open a passage wide enough for Keel, drive through at speed, inspect the fresh wall on foot and revisit it after leaving the area. Repairing a hole must restore collision too.

### 5.4 The environment must feel finished at walking speed and at full throttle

Use the [arch](../design/wasteland/r2/img/arch.jpg), [breach](../design/wasteland/r2/img/cut-2.jpg), [launch](../design/wasteland/r2/img/launch.jpg) and [high road](../design/wasteland/r2/img/summit.jpg) as composition, scale and material references. Match them in Unity from the player's height. Keep layers of worn stone, fracture, mineral streaks, sun-bleached ledges, dark cavities, grit in tread, latches, salt bloom and edges polished by use. Avoid toy proportions, smooth polygonal cliffs, uniform stacked cubes, visible texture tiling and a single orange wash.

**Monsters and models.** Follow the [Forge and merchant modeling standard](../design/DESIGN-GUIDE.md#modeling-monsters-and-other-subjects) for new work. Keep anatomy, material transitions and mechanical contact readable at the Diver’s scale. Preserve playable footprints, cuts and attachments as the visible model gains detail.

**Day and night.** Frank chose **Ink & Iron** in daylight and **Midnight Run Ink** after dark. Keep the same paint, fabric, exposed metal, wear and panel markings as the light changes. The reference Keel and Diver use scarlet enamel, cream accents and blue steel. Keep their colours identifiable under cobalt moonlight and warm running lights. Use heavier outlines on silhouettes, fine lines at joints and subtle dithering at full resolution. Check the Diver’s shoulder plates and the Keel’s front guard through the transition.

**Match the [six approved Blender renders and time-lapse](../design/wasteland/approved/README.md) in the playable Unity game.** Use the [editable scenes](../../ArtSource/Wasteland/treatments/scenes/) and [per-shot settings](../design/wasteland/approved/settings/) to establish the baseline. Animate day through dusk and night and back to day continuously. Lengthen the shadows and warm the haze at dusk. Bring up the stars, cyan rim light, practical lights and cobalt distance at night. Keep night grading for the valley separate from the colour response of paint and clothing. Preserve those materials and damage through the cycle, including after a seat change. The movie compresses time for review.

The [Blender study](../../ArtSource/Wasteland/treatments/study.py) uses `enamel`, `sundown` and `midnight` with the same materials. Use `--chase` for the second camera or `cycle` for a time-lapse. The old `noir` render used different paint. The approved references supersede the earlier Oxide palette.

**Contact and line weight.** Frank’s next lighting review called for ambient occlusion and lighter heavy outlines. Darken the narrow gaps under loaded tyres, around boot soles, between fittings and inside rock steps. A raised wheel must lose its contact shading as it lifts. Keep open sand clean, preserve practical lights and protect the visor. Trim the broadest dark strokes first. Keep the fine lines on grille bars, harness, seams and tread. Check at 720p and 2048 × 1200, both stationary and moving across all three light phases. Compare identical camera poses before and after. Watch for dark halos, changes in line thickness as dusk passes, and crawling stripes on slopes.

**Sand at boot level.** Check the patch from the Diver’s feet to Keel’s near contact against the approved close view at each phase. Separate metre-scale mineral washes, asymmetric wind ripples, embedded chips and small areas of reflective grains. Let light catch a few individual facets as the angle changes. Use the same wind axis as the drifts, anchor grain to the ground across tile edges, and filter away details that become too small to resolve at speed. Retain relief in blue and apricot light pools, compress the ridges on hardpack and protect salt and water. Show the climb and the crest of a dune at driving distance too. Reject flat blue underlighting, regularly spaced pebbles, screen noise posing as grain or glints flashing independently of the light.

**One wind direction ties the scene together.** Sample a shared wind field for crest trails, near-ground streamers, airborne grit, scarf, exhaust drift and old hanging cables. Let gusts cross the valley in patches. Sheltered faces, doorways and tunnels attenuate the wind. Give the player clean intervals to read the terrain.

| Moment | Visual response | Sound and camera response |
|---|---|---|
| Parked at the rim | Fine sand skips over the lip. A thin plume peels off the high ridge against the sky. A shaded recess stays quiet. | Wind rises at a gap and falls inside the workshop. Idle vibration belongs to the machine. |
| Wheel starts spinning | Dust starts exactly at the loaded contact. Slip and tread set direction and density. A powered wheel throws coarse ballistic grains under a softer trail. | Hear rubber scrub, sand hiss or stone chatter under engine load. No dirt emission from a wheel in air. |
| Braking, carving and crossing water | Outside tyres load up, lateral spray follows the slide, ruts follow the real path, brine throws a fan then drips away. Dust hangs in the world after the car leaves. | Scrub follows lateral slip. Throttle, revs and speed sound distinct. The wake fades with distance. |
| Boosting into open ground | Low foreground detail, tyre tracks and roadside posts give parallax. Heat distortion stays near active exhaust. Preserve the distant landing silhouette. | Ease the chase arm back and widen the field slightly with speed. Introduce wind pressure, loaded motor sound and a brief boost accent. Avoid a permanent blur, speed lines or a shaking horizon. |
| Leaving a lip and landing | Suspension extends. Existing dust falls away behind. The first loaded corner kicks up a short plume and stones. | Tyre roar drops out in flight. Let the camera follow the arc with a stable horizon. A single damped compression, spring rebound and cabin rattle sell the landing. |
| Entering the bore | Distant glare frames the exit. The headlights pick up cut strata and suspended motes. No sunlit dust blowing through solid ceilings. | Occlude the exterior, shorten wind and introduce tunnel reflections. Adapt exposure in time to see the fork. |
| Cutting rock or losing a panel | Fragments leave the actual exposed face, inherit motion and settle. Loose material reveals a differently weathered interior. | A crack, secondary impacts and short dust decay. Avoid repeating an impact every contact tick. |

Scale effects by distance, visibility and a pooled budget. Preserve the wheel contact and landing cue first. A driver following another car must be able to see a hazard. Provide a reduced-motion setting that retains tyre, sound and world cues. Turn the HUD off for one entire lap. If speed, grip loss, the jump or a landmark becomes unreadable, fix the world or feedback.

**Thrusters and speed.** Frank wants ignition, sustained boost, release and high-speed coasting to be distinguishable without the speedometer. Inspect Vandal from behind and from the side in flight. Look for a hot throat, taper, heat distortion, fine sparks carried by velocity and a brief afterglow. The jet leaves its own nozzle through rotation and stops when the part is lost. Check acceleration through the camera, material-specific spray, nearby streaks, passing scale and a rising air sound. Keep the landing visible. Check the reduced motion setting separately.

**Grass and ignition in motion.** Follow the Floodline from both banks at speed. Grass should already trace the far shore before the skiff reaches the water. No row of blades or shadows should appear together. Tyres must still press tracks into the grass and excavation must remove unsupported roots. Tap and release the Diver’s jets, Vandal’s rear outlets and Kite’s lift. Keep the nozzle flame blue. Let it expand through a white and gold transition into turbulent orange and red tips. The two trails should start separately and shed small, fast sparks. Follow the movement in the chase view, in three-quarter view and on the airborne Diver. Heat ripples must leave the background visible. Let the flame contract on release and resume smoothly on another tap. Keep thrust and fuel immediate. Compare the [native effects film](../design/wasteland/playground/changes.mp4) with the previous build at full and half speed.

### 5.5 Everyday controls

Keep useful muscle memory from the first drive. Actions go through input bindings. Defaults are provisional.

| Action | On foot | In a vehicle |
|---|---|---|
| WASD, mouse | Move and look | Throttle, brake, reverse, steer and look |
| Left Shift, Space | Shift jets underwater only. Tap Space to jump or hold for pack | Forward jets with W on ground or independently in flight, brake on bikes or slide on cars. Space slows spin in flight |
| W/S, A/D, Q/E in flight | Use pack controls | Pitch, roll, yaw. Release and press a held W/S or A/D key again to command that axis |
| F, V | Use aimed seat, change view | Exit or eject, change view |
| B, number keys, pointer | Build, choose part, place or remove. Show the rotation binding. | Leave the seat for build mode |
| X | Excavate with an aimed tool outside construction | Keep the existing playground cut shortcut while evaluating terrain |
| R, G | Recover or return using explicit actions | Right the rig or open recovery choices. G then 3 repairs the edited build here, also available on foot |
| C | Walk close to a breached locker for a new colour | Cycle the unlocked primary enamels on this ride, including its factory finish |
| Hold Tab | Camera-relative bearing and range to home and the last ride | Camera-relative bearing and range to home |
| H, N, Esc | Toggle HUD, advance lighting, pause solo or release pointer | Same |

Display speed, useful contact or boost feedback, pack reserve, a nearby interaction and the selected fitting when relevant. Keep the centre clear. Remove the permanent boarding objective, pad count, mission compass and long control strip. Short contextual prompts fade after use. Only show directions home or to parked rides when requested.

### 5.6 Optional patrols and vehicle fittings

The three original expedition meshes have type IDs 19–21 and appear at the end of the workshop list. Ballast carries Tempest, a three-bolt burst with visible travel. Kite carries Echo, a short, immediate cyan pulse on its roof. Splinter carries the Rift fork. The final fork weighs 8 kg in the game. The study’s 18 kg shifted too much load onto the single front wheel in a banked turn. Its Convergence Lance preserves Daniel’s [charge sequence](SPEC-21-weapons.md#46d-charge-beam-delivery-chargebeam-wpn-019) from d16085cc. Six spokes rotate and close for 90 ticks. The burn lasts 180 ticks. Tracking during the committed sequence is limited to 30° per second. A cycle takes 480 ticks. Release keeps the commitment. Losing the mount or driver ends it. Cooldown belongs to that installed fitting. Gameplay time comes from the existing clock.

Select a fitted mount with the wheel while driving. Aim through the active lens and use left click. T calls up to three hovering wardens in clear space ahead or recalls the surviving patrol. They mark a point before returning a pulse. Terrain and other vehicles intercept shots. Return hits use live voxel damage. Leaving the seat disengages the patrol. Drones use a simplified hit volume and health pool. Warden defeats give no loot. The yard stays quiet unless the player explicitly calls a patrol. Multiplayer, autonomous raiding and progression remain future work.

WardenFlight consumes driver intent after the motion commit and before seat validation. WardenView draws the results. The patrol shares the existing workshop, vehicle identity, recovery and destruction paths. [Playback instructions](../../tools/playtest/README.md) describe staged inputs and acceptance.

## 6. Public API and handoffs

No public contract changes in this document. Before migration, the lead records which existing request paths can support each operation. For a missing shared capability, document the exact types, dependencies, writer and lifetime in an ADR for acceptance. Continue work against local fixtures where possible.

| Producer | Consumer | Minimum information and failure behaviour |
|---|---|---|
| Pilot and seat authority | Vehicle motion | Tick, valid driver, target grid, analogue inputs and one-shot edges. Missing driver yields neutral controls. Old throttle never transfers to the next vehicle. |
| World contact query | Suspension, pack, walking | Point, normal, clearance, surface, support identity, point velocity and revision. Void means no support. Bridge and cave floor can share horizontal coordinates. |
| Fitting or damage resolver | Vehicle motion and presentation | Committed revision, remaining contact and propulsion instances with their actual poses, mass and centre. Invalidate removed instances before another use. |
| Vehicle motion | Effects, camera, sound | Per-contact load, travel, slip, point velocity, material, plus speed, boost, airborne state and individual impacts. Views never invent support or apply damage. |
| World placement and streaming | Pilot, recovery and parked bodies | Occupied bounds, valid approach, stable pitch and safe return point. Never replace a modified parked body with a fresh default on reload. |

## 7. Edge cases and failure behaviour

| Reproduction | Required result |
|---|---|
| Eject beside a wall, under a low ceiling or while rolling | Safe exit or a clear refusal. Never lose the pilot, duplicate it or force it into geometry. |
| Switch from a rolling bike to a truck with boost held | One driver. The bike keeps its speed, the truck waits for its own valid inputs. |
| Drive under a bridge, then over the same position | Tyres, pack, foot support, camera and shadows use the correct layer both times. |
| Cut a tunnel across a region seam and immediately cross it | Respect the collider installation deadline. Communicate pending removal if necessary. Never show a clear road through stale permanent collision. |
| Lose the last supported contact or an occupied seat | Fall, slide, coast or safely eject. No phantom drive force, hover or controls. |
| Return to a destroyed pitch while a second rig occupies the fallback | Choose a safe free location or refuse with an explanation. Preserve other machines and edits. |
| Abandon a damaged car, travel far away, then return | Same body identity, orientation, damage and parts. Sleep is allowed. Respawn is explicit. |
| Miss a jump, empty the pack, fall below a ledge or reach the edge | A readable route out or quick recovery. Keep the player in control and preserve unrelated changes. |

## 8. Performance and removing the space game

**Measure the Drywake project itself.** A smaller player alone does not prove faster Editor startup. Measure the separate costs of import, compilation, scene startup and play. Record the initial state before the first removal.

| Keep and exercise | Separate before removing callers | Retire from the active Unity project after the replacement works |
|---|---|---|
| Fixed clock, input routing, content IDs, shared geometry, block definitions, structural storage, damage streams, split logic, Unity Physics compounds and tests | Grid roles named for ships, planar assumptions, space death rules, propulsion ownership, editor placement helpers, generic hazards and useful developer tools | Star map, navigation and lane-gate flows, galactic travel, orbital cameras, old spacecraft flight controls and space-only AI |
| Replica application, transport boundaries, grid identity, structural updates, shared save foundations and diagnostics | Game.Net’s Galaxy dependency, boot services, mixed assemblies, UI layers, audio catalogue, salvageable block and technology definitions | Ship menus and HUD, campaign or station flow, jobs and extraction UI, ship-specific scenes, prefabs, catalogues, preview tooling, obsolete tests and imported assets with no ground consumer |

1. **Inventory.** Trace scene and prefab GUIDs, assembly references, Resources, ScriptableObjects, runtime initialization, reflection, generated data, tooling, test fixtures and import roots. Mark each candidate keep, split or remove with its remaining consumers. Treat names as clues only. Keep the old design references outside the active import path. Preserve original work in Git.
2. **Own boot.** Make ordinary Editor Play and the standalone build open the same playground. Eliminate the temporary GameRoot move, ship scene fallback, stale preview launchers and reliance on the old shell. Move the shared Blender export out of the frozen browser tool directory before retiring that path. Keep only needed asset references. Preserve licence checks.
3. **Cut by dependency.** Separate reusable services and definitions before deleting their callers. Migrate any surviving tests to the retained behaviour. Remove unused source, assets and paired metadata from the WLD branch, including Editor-only imports and startup hooks. Never delete an entire assembly by folder name. Respect assembly guards and accepted contracts. Commit each reversible group separately. Keep main, other checkouts and unrelated changes untouched.
4. **Prove the cut.** Compare the asset and assembly inventories, clean compilation, missing scripts and GUIDs, default boot, player build contents and focused tests. Demonstrate one normal Play without the ship bootstrap and one build without moving a tracked prefab. Retaining dead code behind a define is an incomplete cut.
5. **Measure honestly.** On the same machine and settings, separate first import, warm Editor open, script recompilation, Play to first steerable frame, player startup, build size, frame time and hitches at the busy yard, crest and first collapse. Use ordinary logs and a short native route. Keep the scene, camera and inputs comparable. Record unavailable comparisons and regressions. No claimed saving without a measurement. Follow [ADR-0042](../decisions/ADR-0042-advisory-performance-targets.md) and [ADR-0070](../decisions/ADR-0070-focused-validation.md) on tuning and test volume.

## 9. Tasks

### Who owns what

The implementation team is the lead and **two GPT-6.3 Astra subagents**. The table describes the original split. Adapt file ownership to the current task under [the coordination guide](../ORCHESTRATION.md). For each agent, supply Frank’s latest scope, this spec, its ledger task, the current integrated commit, the other agent’s ownership and the current Editor state. Ask for the local commit, tests, evidence, integration dependencies and known defects at handoff. Consult the ledger for live claims. The M4 label permits dependencies on the existing engine and networking work. It does not bring the spaceship roadmap into the playground.

| Owner | Owns | Handoff |
|---|---|---|
| Lead | Branch and ledger, shared contracts, Drywake boot, input, pilot, seats, camera, HUD, voxel damage integration, cleanup, assembly and network boundaries, build tools and all Unity runs | Publish the narrow interfaces in §6, review both deliveries, resolve cross-system defects and produce one playable Mac build at each checkpoint. |
| Astra A · Vehicles | Drive dynamics, suspension, wheel and lift modules, vehicle-specific tuning, parked machines definitions, wheel and chassis presentation, vehicle fixtures and tests | Give the lead poses and actual active devices. Give B contact and motion outputs. Keep terrain generation, effects rendering and seat authority outside this work. |
| Astra B · World | World layout, Switchyard geometry and pitches, terrain queries, sand and rock generation, material response, landmark art, atmospheric and contact effects, world fixtures and tests | Give A a measured mixed-surface strip and support data. Give the lead stable pitches, exits, support anchors and dirty-region notifications. Read slip and load directly from A. |

Start isolated task branches from integrated main under [ADR-0129](../decisions/ADR-0129-drywake-main.md). Keep the ledger’s Ready column authoritative for active work. Shared files, including `DriveSimulation.cs`, `Valley.cs`, `DrywakePlayer.cs`, `RigView.cs`, bake entry points, build scripts and the ledger, have one integrator. Extract task-specific code before crossing ownership. A owns `DriveSuspension.cs`. B owns `Sand.cs`, `Badlands.cs`, `RockBeds.cs`, `Slipstream.cs` and their terrain shaders. No agent removes a dependency another still uses.

The lead claims ready rows and coordinates a C# freeze across both workers before any Editor compile, tests or build. Wait for acknowledgements, run in the background with a deadline and exception checks, and release the freeze only after the Editor run exits. Agents may inspect evidence or work on documentation during the freeze. Use focused checks once per compatible batch. Push only with Frank’s explicit authorization. Report engine blockers immediately. Escalate a genuine preference fork with 2–4 options, recommendation first.

### Playable checkpoints

| When | Lead | Astra A | Astra B | Show Frank |
|---|---|---|---|---|
| Establish the shared baseline | 002 | 003 | 004 | Existing drive kept runnable. Identify what each team member is replacing. |
| First exchange | 005 | 006 | 007 | Walk down to Keel, drive out and return, get off and ride Needle up a different path. Show suspension, wind and trails in the player. |
| Full playground | 008 | 009 | 010 | All machines at home. Drive, alter, break, eject, walk, switch and rediscover the changes across the basin. |
| Remove remaining ship code and prove the result | 011 and 012 | Recheck the rides against real damage | Walk and drive the routes after the cut | A clean native boot, same world, no objectives. Matched before/after measurements and a playable build. |

Start pruning verified dead dependencies in 002. Do not save all deletion for 011. Integrate often within each checkpoint. A broken landing or an unreadable fork gets fixed while its author is still working on it. The lead records the delivered commit, run results, captures and open feel issues per checkpoint. Keep previous playable builds available while testing a replacement.

### WLD-001 — Wasteland visual study and Unity first drive
- **Milestone:** A0
- **Tier:** frontier
- **Depends on:** —
- **Do:** Preserve the three studies, first native drive and owner-directed playground specification. The original pitch and early working controls are in the [first drive record](#first-drive-record).
- **Files:** ArtSource/Wasteland, docs/design/wasteland, original prototype runtime, SPEC-94 and branch notes
- **Acceptance criteria:** Retain the visual evolution and existing Unity evidence, distinguish proposed work from delivery and document Frank's change of scope.
- **Tests:** Historical evidence in the ledger. Check the specification, links and task graph. No runtime edit in this revision.

### WLD-002 — Trace the ship dependencies and establish ground ownership
- **Milestone:** M4
- **Tier:** frontier — composition, ownership and dependency cuts
- **Depends on:** `VOX-013`, `PHY-013`, `NET-003`, `NET-013`, `NET-014`
- **Do:** Lead. Use the integrated Salt Road checkout. Map the §6 handoffs to actual writers, take §8 baseline observations, isolate ground boot and remove the first verified dead ship-only group.
- **Files:** Game.App boot and composition, Game.Editor build path, tooling and traced callers
- **Acceptance criteria:** Shared services have named owners, the old player remains runnable and the first cut has dependency evidence and a rollback commit.
- **Tests:** DrywakeBootTests plus AssemblyRulesTests, ProjectSettingsGuardTests and a native boot.

### WLD-003 — Describe contact points from real vehicle fittings
- **Milestone:** M4
- **Tier:** frontier — mixed vehicle topology
- **Depends on:** `VOX-005`, `PHY-005`, `PHY-006`
- **Do:** A. Extract wheel, steering, lift, drive, thruster and seat anchors for the ten designs. Build Keel and Needle fixtures first. Use frame and casting parts on every rig.
- **Files:** Vehicle definition sources, per-vehicle bake data and fitting tests
- **Acceptance criteria:** Each design has a legal footprint, explicit seats and a variable number of actual supports. Removing one invalidates that support alone.
- **Tests:** DrywakeFittingTests covering all support counts, turned footprints and asymmetric removal.

### WLD-004 — Lay out the valley and a mixed-surface proving route
- **Milestone:** M4
- **Tier:** frontier — layered terrain and driveable scale
- **Depends on:** `VOX-012`, `PHY-005`
- **Do:** B. Place the main landmarks, return routes, ten parking envelopes and the §5.1 test features. Supply layered contact queries and sample both sides of surface boundaries.
- **Files:** Ground generation, contact fixtures, site layouts and route tests
- **Acceptance criteria:** One sample route covers a step, slope, lip, bypass, tunnel, bridge above the tunnel and a surface transition. Review key views from foot and seat heights.
- **Tests:** DrywakeSurfaceTests for upper and lower support, voids, slopes and material transitions.

### WLD-005 — Put the Diver in control of independent seats
- **Milestone:** M4
- **Tier:** frontier — input, motion and authority
- **Depends on:** `WLD-002`, `WLD-003`, `WLD-004`
- **Do:** Lead. Replace the single-car assumption with pilot, seat and body identity. Implement §5.2 movement, animation, views, ejection and recovery. Remove mission and extraction dependencies from normal play.
- **Files:** Pilot, seat and interaction logic, Game.Input, camera, suit poses, HUD and tests
- **Acceptance criteria:** Start on foot. Board, swap views, eject, land, walk to another machine and leave the first rolling. No doubled pilot, lost input, gratuitous respawn or mission state.
- **Tests:** DrywakePilotTests for blocked exits, deck-relative velocity, pack exhaustion and same-tick seat contention. Record a continuous transfer.

### WLD-006 — Tune Keel and Needle together
- **Milestone:** M4
- **Tier:** frontier — physical handling and rider balance
- **Depends on:** `WLD-002`, `WLD-003`, `WLD-004`, `DMG-019`
- **Do:** A. Implement the wheel and suspension behaviours in §5.1 with the lead's approved force path. Publish contact telemetry. Tune the reference car and trail bike on the same route.
- **Files:** Drive dynamics, per-device contact sampling, pose outputs and handling tests
- **Acceptance criteria:** Show independent travel, controlled slides, landing recovery and convincing bike balance. Moving the same load changes roll without changing mass.
- **Tests:** DrywakeHandlingTests for single-wheel step, coasting, steering, traction in flight, brake transition, asymmetric landing and recorded tick replay.

### WLD-007 — Make the Switchyard playable from the first frame
- **Milestone:** M4
- **Tier:** frontier — voxel architecture and scene composition
- **Depends on:** `WLD-002`, `WLD-003`, `WLD-004`
- **Do:** B. Complete the traversable hideout, three exits, short local loop and initial wind, dust and contact presentation. Furnish the space at humanoid scale.
- **Files:** Switchyard geometry, terrain, surface shaders, effects and site tests
- **Acceptance criteria:** Frame the first two rides at spawn. Reach every pitch on foot. Exit the hall in a heavy rig. Reach the roof by stairs and find an alternate return by sight.
- **Tests:** DrywakeYardTests for occupied pitch bounds, aisle clearance and safe spawn. Review a HUD-free walk, bike run and return.

### WLD-008 — Make damage, refitting and terrain edits change play
- **Milestone:** M4
- **Tier:** frontier — cross-brick connectivity and authority
- **Depends on:** `WLD-005`, `WLD-006`, `WLD-007`, `PHY-011`, `PHY-022`, `DMG-010`, `DMG-011`, `DMG-019`
- **Do:** Lead. Wire §5.3 through the shared voxel systems. Resolve damaged seats and devices, support, collision, bounded debris and in-session edits. B supplies terrain rebuilds and A consumes changed supports through §6.
- **Files:** Voxel integration, garage, interaction and damage tests
- **Acceptance criteria:** Lose a working wheel, refit it, alter handling with armour, open a route and collapse a supported deck. No ghost collision or reset on switching.
- **Tests:** DrywakeBreakageTests across a brick boundary, functional loss, detached motion, restoration, self-overlap rejection and a revisit after leaving the region.

### WLD-009 — Park and tune the ten rides
- **Milestone:** M4
- **Tier:** frontier — multiple locomotion models
- **Depends on:** `WLD-005`, `WLD-006`, `WLD-007`
- **Do:** A. Bring every §3.1 design to the yard including the controllable hauler. Hook up per-device presentation, hover, leaning, axle articulation and the moving-deck support after the driver ejects.
- **Files:** Vehicle definitions, dynamics, rig-specific views and vehicle tests
- **Acceptance criteria:** Drive all ten from their seats. Show a reason to pick each on the same map. No chassis selection screen, hidden unlock or global car reset.
- **Tests:** DrywakeFleetTests iterate the ten real designs, enter, drive, coast, leave, revisit and test an impaired device on each family.

### WLD-010 — Finish the routes, wind, surface detail and speed feedback
- **Milestone:** M4
- **Tier:** frontier — environment and motion readability
- **Depends on:** `WLD-005`, `WLD-006`, `WLD-007`
- **Do:** B. Complete §3.2 and §5.4. Coordinate speed, audio and camera signals with the lead. Use destructible geometry for every playable route and support. Integrate the continuous §5.4 day, dusk and night treatment with the lead across the Diver, all vehicles, terrain and hideout.
- **Files:** World content and generation, effects, materials, sound presentation and route tests
- **Acceptance criteria:** The outer and local loops connect. Each region reads in motion. Wind crosses a stationary view. Distinct wheel, water, flight, landing and hover effects follow the physical contacts. The native player matches the §5.4 reference finish and lighting in all three phases. Check the transition in motion under §11.
- **Tests:** DrywakeRouteTests and a native route with HUD hidden, including a missed landing, covered tunnel, a sand-to-salt transition and return from the gorge.

### WLD-011 — Retire remaining space-only runtime and Editor imports
- **Milestone:** M4
- **Tier:** frontier — remove dependencies without losing shared tech
- **Depends on:** `WLD-007`, `WLD-008`, `WLD-009`, `NET-007`, `NET-008`
- **Do:** Lead. Finish the staged §8 cuts once the playable valley, breakage and ten rides work. Keep WLD-010 visual review open through WLD-012 so the comparisons cover the cleaned build. Resolve mixed dependencies explicitly and record any retained space-named code with an actual consumer.
- **Files:** Traced Unity modules, assets, boot, Editor, import and build tooling
- **Acceptance criteria:** Clean checkout builds and starts directly in the yard. No dormant ship boot, prefab shuffle or unrelated importer runs. Document before and after measurements and remaining dependencies.
- **Tests:** Assembly and project guards, existing affected voxel and replica fixtures, missing-reference scan, normal Play and native build with its content report.

### WLD-012 — Verify the complete solo playground
- **Milestone:** M4
- **Tier:** frontier — integrated playability
- **Depends on:** `WLD-011`
- **Do:** Lead with both agents. Replace the old straight-drive acceptance run with §11. Retain a short handling regression. Record live defects separately from future game ideas.
- **Files:** Player verification, playtest fixtures, branch handoff and ledger
- **Acceptance criteria:** One playable build demonstrates all ten choices, variable terrain, the Diver, speed, recovery and meaningful breakage without a mission. Record unresolved feel issues honestly. Show the six matched Unity views and the continuous lighting transition under §11. Keep WLD-010 and visual acceptance open while visible differences remain.
- **Tests:** DrywakePlaygroundTests, fixed-input replay at varied render rates, the §11 manual drive and focused branch regression checks. No multiplayer or benchmark gate.

### WLD-013 — Preview the selected workshop fitting
- **Milestone:** M4
- **Tier:** frontier — build feedback
- **Depends on:** `WLD-008`
- **Do:** Show the real part in the first-person preview, including socket snaps and orientation.
- **Files:** Drywake workshop presentation and tests
- **Acceptance criteria:** Correct mesh, turn, size and validity for cast, frame, running gear, seats and jets. Changing selection or leaving the workshop leaves no old preview.
- **Tests:** Preview fixtures and native player images.

### WLD-014 — Park a stopped ride on a slope
- **Milestone:** M4
- **Tier:** frontier — vehicle contact
- **Depends on:** `WLD-009`
- **Do:** Hold a supported vehicle on static ground below 50 degrees after a stopped dismount.
- **Files:** Drywake suspension, driving and tests
- **Acceptance criteria:** Prevent downhill creep, allow gravity at 50 degrees and above and preserve momentum on a fast exit. Release on boarding, impact or lost support.
- **Tests:** Stopped and fast exits, steep ground, boarding and missing support.

### WLD-015 — Repair the current build for this session
- **Milestone:** M4
- **Tier:** frontier — repair and occupancy
- **Depends on:** `WLD-008`, `WLD-009`
- **Do:** Remember accepted construction and deliberate removals per vehicle. Keep the plan separate from impact damage. Restore the edited shape and devices safely during the current session.
- **Files:** Drywake workshop, repair, recovery, HUD, tests and playtest evidence
- **Acceptance criteria:** Preserve added fittings, orientation, selected paint and seating. Repair lost blocks even after other edits. Reject blocked recovery without partial changes. Resetting the playground or reopening starts from factory designs.
- **Tests:** Edited and damaged rigs, replacement parts, removal, clearance, seat ownership, reset and native build.

### WLD-016 — Fit vehicle turrets and challenge the wardens
- **Milestone:** M4
- **Tier:** frontier — integration
- **Depends on:** `WLD-011`, `WLD-015`
- **Do:** Bring back the Tempest, Echo and Rift designs. Carry Daniel’s Convergence Lance charge, commitment and sweeping burn into the playground. Add an optional encounter with moving, hostile machines.
- **Files:** Ground application, tools, tests and current documentation as appropriate
- **Acceptance criteria:** Show actual driver input, aim, enemy response, cover, charge, hits, defeat and reset. Fittings use ordinary workshop, damage and recovery rules. Keep the yard safe.
- **Tests:** Documentation checks and applicable native player evidence per [the QA guide](../05-testing.md).

### WLD-017 — Make Drywake the contributor and QA baseline
- **Milestone:** M4
- **Tier:** frontier — integration
- **Depends on:** `WLD-011`, `WLD-015`
- **Do:** Replace ship instructions with the active game, decision, verification, evidence and handoff workflow.
- **Files:** Ground application, tools, tests and current documentation as appropriate
- **Acceptance criteria:** Walk the entry points from a clean checkout, check links and commands, document the difference between automation, staging and human acceptance.
- **Tests:** Documentation checks and applicable native player evidence per [the QA guide](../05-testing.md).

### WLD-018 — Promote Drywake to main
- **Milestone:** M4
- **Tier:** frontier — integration
- **Depends on:** `WLD-011`, `WLD-015`
- **Do:** Publish the reviewed ground game and its docs on main, retaining ancestry.
- **Files:** Ground application, tools, tests and current documentation as appropriate
- **Acceptance criteria:** Check both tips and LFS, run the native proof and tests, check the remote tip after a normal push.
- **Tests:** Documentation checks and applicable native player evidence per [the QA guide](../05-testing.md).

### WLD-019 — Open Drywake on Windows
- **Milestone:** M4
- **Tier:** frontier — integration
- **Depends on:** `WLD-018`
- **Do:** Give Daniel a Windows x64 player and a short path from a clean Git LFS checkout to Editor Play. Keep the single scene and ordinary input. Prefer a self-contained Mono build and no install for a player.
- **Files:** Editor build entry point, boot checks, contributor and player guides.
- **Acceptance criteria:** Verify the published assets from a clean clone. Build a complete Windows player with the game and model library, check the archive and keep Windows launch separate from cross-compilation. On a Windows PC extract the folder, run Drywake.exe, see the Diver, board with F, drive and exit. Missing Git LFS content must give a useful recovery step.
- **Tests:** Boot and bake checks, Win64 build, packed content audit, ZIP integrity and executable architecture. Leave the on-device check open until observed.

### WLD-020 — Three explorable places · concept study
- **Milestone:** M4
- **Tier:** frontier — design
- **Depends on:** `WLD-018`
- **Do:** Propose three large, distinct journeys in the valley, each with its own playable discovery, visual reveal and reason to return. No implementation commitment.
- **Files:** Procedural studies in ArtSource/Wasteland and a local visual proposal under docs/design/wasteland.
- **Acceptance criteria:** Frank can follow each place from a real landmark to the reveal and back, see the Diver or a vehicle for scale, and tell what works today from what needs new simulation. Preview the actual layout in low resolution and check the presentation offline.
- **Tests:** Inspect renders, follow all routes in the proposal, check links and docs. No Unity gameplay change.

### WLD-021 — Bring all three inland sea expeditions into the valley
- **Milestone:** M4
- **Tier:** frontier — integrated traversal and presentation
- **Depends on:** `WLD-020`, `WLD-018`
- **Do:** Integrate [the three proposals](../design/wasteland/crossings/index.html) into the continuous solo playground. Give each a physical clue, a reveal, a route back and local sound. Frank requested implementation and promotion to main after the preview.
- **Files:** Drywake runtime, EditMode tests, player proof and field notes.
- **Acceptance criteria:** At the western gorge board the travelling neighbourhood, walk or park on the moving deck, follow rooftop clues to the matching berth and return. A miss leaves a way back. At Floodline drive the spiral past four landings, follow the leak, cut through to the skiff orchard and open the reverse exit. In the north follow the wind posts, hear a missing voice, cut the crust and reach the shelf to see the answering pair. Intact crust or an absent listener must not trigger a breach. Preserve vehicle switching, repair and terrain damage.
- **Tests:** Check supporting surfaces, motion, cuts and repeat visits at fixed step. Compile, exercise routes in a packaged native player, inspect footage or stills and document staged positions, shortcuts and remaining human checks.

**Integrated behaviour.** The crossing is a translating quarter-metre bank on a 4,800-tick circuit. Each stop lasts 720 ticks. Boarding uses ordinary movement and transfers support velocity. The cable route has no driver or garage slot. A placed cell stays in deck coordinates. The upper mural joins when the two halves meet at the eastern stop.

The harbour spillway reaches the rim at 61 m. The spiral links quays at 61, 41, 21 and 1 m. A copper voxel emits the drip. Either cuttable seam gives access to the orchard. The shelf at the rear is a second entrance, and the two cuts persist independently for the session.

The horns use a 360-tick phrase. Each grille has a central voxel probe, and the plug checks three samples. With an open intake and all three grilles present, an on-foot listener near the shelf on beat 216 starts a 600-tick passage. The family follows a visible path through the sand. Removing a grille silences its note and prevents later answers. Inscriptions at the room, skiff walk and shelf depend on local support. Their text is available through Tab. The shelf requires a previous answer. Return home preserves the sites. Resetting the playground restores them.

See the [player run](../design/wasteland/crossings/README.md) and [continuous manual routes](../QA-PLAYGROUND.md#inland-sea).

### WLD-023 — Record MVP acceptance and specify the next game
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-010, WLD-012, WLD-019
- **Do:** Translate the deferred features and quality work into linked implementation specifications and tasks. Record human acceptance without inventing individual test results.
- **Files:** Contributor guides, specs, roadmap, ledger and handoff in docs.
- **Acceptance criteria:** A new implementer can locate verified starting behaviour, proposed changes, data owners, ordered steps, failure cases, dependencies and native proof for each playable increment. Keep proposed contracts separate from current code.
- **Tests:** Validate spec structure, dependency graph, links, ledger, cross-system scenarios and handoff.

### WLD-024 — Specify amphibious construction and the living ocean
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-023
- **Do:** Connect the inland sea to playable diving, amphibious construction and an inhabited ocean.
- **Files:** Post-MVP design, world, driving, QA, roadmap, ledger and handoff documents.
- **Acceptance criteria:** Trace a player-built vehicle and a free swimmer from the workshop through a living deep site and back. Specify damage, alternate approaches, recovery and co-op.
- **Tests:** Check links, dependencies, load and dive arithmetic, shared state and adjacent regression cases.

### WLD-025 — Dive the Playground lake
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-024
- **Do:** Build a solo lake with swimming, amphibious driving, a living reef, underwater light, sound, currents and a cave encounter.
- **Files:** Drywake runtime, focused tests, proof, player guide and handoff.
- **Acceptance criteria:** Reach a deep lake, drive and swim below the surface, find and leave the inhabited cave, and preserve the existing Playground routes.
- **Tests:** Guarded compile, lake and adjacent tests, ordinary native build and inspected dive evidence.
- **Owner feedback:** The first lake and cave read too small. Keep the crossing at kilometre scale. Test the descending approach, a blind turn and room for vehicles to turn inside the submerged vault. Keep the encounter out of preview footage and avoid the discarded eye motif.
- **Visibility:** Fade the ink on the geometry that creates each edge. In dry air keep nearby tread and plate seams legible and let distant rock recede. Below the surface lose linework earlier, including silhouettes and contact shading. Looking toward the sky must never restore distant walls. The next pair of lamps should be readable on approach.
- **MVP bounds:** The waterline stays at world zero. Fittings affect lift and propulsion. Only the lake uses these controls. Swimming has unlimited air for exploration. Flora, animal groups and the encounter react locally. World persistence, population simulation and crew play remain in [SPEC-36](SPEC-36-living-ocean.md).

### WLD-026 — Retain visible contours and relight Sounding Lake
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-025
- **Do:** Restore linework on visible middle-distance structures and shore landmarks. Limit submerged ink by the same water path and clarity that hide the objects. Improve the lake surface, shallow and deep lighting with original procedural shading.
- **Files:** Drywake shaders, lake presentation, capture and QA notes.
- **Acceptance criteria:** Drive from L past the pilings and dive through the trench. The far bank has relief, the shallows reveal the bed and the surface reads in motion. Follow outlines on visible rock, fish and lamps without exposing hidden walls or the ending. Keep dry contacts, distant valley details and night lights legible.
- **Tests:** Guarded compile, focused water and camera checks, native Mac build and asset audit. Inspect matched dry, surface and submerged frames and the full scripted dive. Check the state trace against the prior build and protect spoilers.

### WLD-027 — Dive with the pack and revisit Sounding Lake
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-026
- **Do:** Open underwater sight lines while preserving the blind turn. Share the Saltbed river’s colours, glints, foam and reflection response. Keep the lake’s wave field independent. Its swells carry irregular wind ripples at several speeds over changing depth and local refraction. Start new shape studies in the [shared Python workflow](../../ArtSource/Wasteland/PREVIZ.md), then check the chosen direction in the player. Give the animals layered voxel silhouettes. Enable submerged jetpack and fitted boost with bubble exhaust. Frank chose Forge from three original monsters after rejecting the hands, the eye and three environment concepts. Set the encounter at the bottom of the cave. Darken the water to deep red and bring in a low sound. Frank rejected the stepped slab construction. Use the Diver’s modeling approach for three [Blender studies](../../ArtSource/Wasteland/sounding/README.md) with different load-bearing anatomy, tapered tusks, inset sockets and a clear jaw joint. Keep the first player model provisional until the new anatomy is chosen.
- **Files:** Drywake simulation, presentation, tests, study source and QA notes.
- **Acceptance criteria:** Board at L, drive, descend and compare normal and boosted motion. Exit and jet through the reef. Check bubbles originate at live outlets, disappear on release and never emit submerged flames. Removing a fitting removes its force. Compare both banks in daylight. Check for long repeating bands across open water, then inspect dry and submerged outlines, clarity, school silhouettes and the shore in motion. Run to the cave floor, where the light, lung pulse, current and low harmonics must grow with proximity and settle on retreat. Keep the Diver, lighting, body location and two camera positions consistent across the three Blender studies. Frank selects the anatomy before the final model goes into the player.
- **Tests:** Guarded compile, focused EditMode, PlayMode boot, Mac build and asset audit. Inspect the native dive, boost and dry regression. Compare all three Blender bodies at both distances. Rerun the same native dive after the chosen model replaces the temporary version. Keep chamber captures private.

### WLD-028 — Swim inside the sleeping Forge
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-027
- **Do:** Historical WLD-028 direction, superseded for modeling by WLD-041. Frank rejected the three Blender replacements and kept the native encounter. Give the animal a much larger, broken silhouette and bury its rear in the cave wall. Make the mouth a flooded tunnel. Leave a trail from the swallowed travellers to a stomach full of useful session loot.
- **Files:** Drywake simulation, presentation, audio, study, tests and QA.
- **Acceptance criteria:** From L board Lantern, descend, eject and swim down the lamp trail. See a sleeping animal, hear it stir and watch the jaws slowly separate. A closed mouth blocks passage. Swim past the teeth into the throat and look back as the mouth seals. Never crush a swimmer or a vehicle at the lip. Reach the stomach under normal control, find earlier divers, take several different rewards, return through the throat, and re-enter without duplicating loot. Check the camera against the walls, session reset, recovery and retreat before entering.
- **Tests:** Guarded compile, focused EditMode, PlayMode boot, Mac player and asset audit. Verify the continuous native route, dry regression and a visible inside-to-outside return.

### WLD-029 — Expedition field guide and simpler boarding
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-028
- **Do:** Cross-check the live game, future mechanics and proposed additions. Explain the repeat trip, open design choices and production lessons in an illustrated offline guide. Simplify dry movement and driver selection in the game and its specs.
- **Files:** Drywake Diver, controls, route inputs, EditMode tests, live specs, guide, packaging tool, QA and handoff.
- **Acceptance criteria:** One full-input dry pace between the old walk and sprint. No climb or extra lip assist. Keep normal stairs, jump, pack and wet thrust. Looking at a passenger on an empty vehicle selects its reachable nearby driver. Preserve distant and blocked cases. Show the same answer in the prompt. Distinguish playable mechanics, proposed designs, new hypotheses and Swarm measurements.
- **Tests:** Guarded compile, focused EditMode, PlayMode boot, Mac player, asset audit, native drive, documentation check, offline browser and source coverage checks.

### WLD-030 — Commentable design reviews and lighter capture
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-029
- **Do:** Give the owner local Shift-click notes on the guide and reusable review pages. Separate test content from design, reduce capture and encoding cost, support preview budgets and evaluate Blender GPU dispatch without moving Unity to Swarm.
- **Files:** Review tools, capture and encoding tools, field guide, worker guidance, proof, ledger and handoff.
- **Acceptance criteria:** Open a review, Shift-click text or a diagram, save and reload. Keep the section, location and note available to the next worker. Handle failed writes without losing text. Exclude named test content from the guide. Use stills for visual reviews and short video when motion matters. Preserve full checks when needed and keep the simulation rate independent of footage.
- **Tests:** Browser review, persistence and failure checks, guide content audit, guarded media comparison, preview tool checks and docs validation. Compare C++ and Blender on the same art before recommending any change in the authoring workflow.

### WLD-031 — Specify a small internal modeling workflow
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-030
- **Do:** Write a [development-only preview spec](../../ArtSource/Wasteland/PREVIZ.md) for the person or agent authoring Drywake art. Compare Python and C++ for editing, token use and execution. Keep raw geometry and custom helpers available.
- **Files:** ArtSource/Wasteland documentation, tools guide, handoff and ledger.
- **Acceptance criteria:** An author can find the existing drawing functions, extend them for an unusual shape, choose a preview path and tell whether the total work went down. Separate measured times from estimates. This task delivers the spec only.
- **Tests:** Verify the example against source, cross-check the recorded timings, check links and run the documentation checks.

### WLD-032 — Pilot the internal preview workflow
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-031
- **Do:** Implement the [modeling spec](../../ArtSource/Wasteland/PREVIZ.md). Exercise it on a fresh companion, a new planet biome and an abandoned futuristic launch site.
- **Files:** ArtSource/Wasteland, tools guide, handoff and ledger.
- **Acceptance criteria:** From a Python shot, request one draft, related cameras and a revision. Inspect the same edit in the optional preview and Blender. Keep the subject, colours and framing intact. Show the actual renderer, timings and limitations. A missing accelerator or unsupported feature must leave a usable Blender route. Keep all three studies out of game content.
- **Tests:** Compare the three paired studies and a fresh revision, check reuse and fallback, validate the private review and run documentation checks.

### WLD-033 — Iterate on art while modeling
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-032
- **Do:** Shorten authoring with ordinary Python construction and attachment helpers, named controls, paired variations and small local feedback on save. Prefer Metal for concept decisions. Leave Cycles available for unsupported work. No Swarm dependency.
- **Files:** ArtSource/Wasteland, local preview command, checks, tools guide, handoff and ledger.
- **Acceptance criteria:** From a trusted recipe, change a dimension and see attached parts move in a fresh image. Compare three alternatives in one command. Recover from an invalid edit without attributing a stale image to it. Inspect one new companion, biome and structure. Preserve raw modeling, fallback and old shots. Measure actual 720p latency, costs and visual tradeoffs.
- **Tests:** Check controls, variant isolation, camera and construction behavior, invalid jobs, repeat edits and cleanup, renderer compatibility, visual results and documentation.

### WLD-034 — Author once for local previews and Unity
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-033
- **Do:** Remove the Blender application from ordinary concept work and reuse the same authored shapes, pigments, pivots and mounting locations in a staged Unity import. Keep older specialty scenes available. Audit active workflow instructions.
- **Files:** ArtSource/Wasteland, tools/pv, shared mesh reader, Editor import tooling, focused checks, docs and ledger.
- **Acceptance criteria:** With Blender unavailable, preview and revise a trusted recipe, send its selected subject to Unity from source, and reimport an edit. Preserve local axes, scale, material IDs, grouping and sockets. Exclude staging scenery. Reject malformed data. Preserve existing Art.bytes and gameplay. Distinguish automated transfer from rigging, gameplay and asset approval.
- **Tests:** Check native previews against previous shots, exercise controls and warm edits, run a real Unity import and refresh with the production mesh reader, validate error handling and existing art, run guarded compilation and documentation checks.

### WLD-035 — Prioritize the authoring and iteration tools
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-034
- **Do:** Specify functional authoring, Unity staging, moving parts, timed previews, effects, breakable sites and traversal checks. Put this internal work ahead of new content.
- **Files:** Authoring specification, roadmap, coordination and tooling guides, spec index and ledger.
- **Acceptance criteria:** A new worker can select and verify the first assignments with existing game fixtures. Separate current tools from proposals, define the handoff to gameplay owners and measure complete changes including inspection. Preserve the accepted player.
- **Tests:** Validate specification and ledger consistency, dependency order, local links and the separate player scope. Check the diff.

### WLD-036 — Revise the illustrated mechanics review
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-030, KIT-013
- **Do:** Reconcile the owner's annotations with current play. Separate repeatable rules from combinations and proposed content. Demonstrate inventory, relics and the control changes on the page. Present four merchant studies for review. Keep story, world and campaign open.
- **Files:** Field guide, private review exporter and pin targeting, concept study, documentation and ledger.
- **Acceptance criteria:** The review distinguishes current play, requested changes, examples and open choices. Existing notes remain intact and addressable. No private data enters source control. Preserve the player.
- **Tests:** Check anchors, offline media, keyboard and pointer interactions, annotation placement, public and private exports and documentation integrity.

### WLD-037 — Distinct pilots and large alien shops
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-036
- **Do:** Revisit character shape, specialities, jetpacks and seated fit. Give each merchant a substantial stall at a memorable scale. Apply the owner's naming and design direction across active content and guidance.
- **Files:** Concept studies, field guide, affected content names, guidance, proof and ledger.
- **Acceptance criteria:** Contrast three distinct playable body plans with visible jetpacks and a way to sit. Compare four shop and vendor pairs against a human-sized reference. Preserve review access, existing fitting identities, flight behaviour and authored history.
- **Tests:** Verify review media and pins, responsive layout, content references and fitting identity. Compile and exercise affected Unity paths when changed.

### WLD-038 — Diver, organic pilot studies and responsive traders
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-037
- **Do:** Restore the Diver as the fourth choice alongside more natural Jackal, Kestrel and Brine studies. Keep the original four stalls. Add the Inverted, the Tenant, the Many, the Appraiser and the Molter with their own places of trade. Show how a trader looks down and follows a moving customer.
- **Files:** Procedural studies, field guide, direction, handoff, verification and ledger.
- **Acceptance criteria:** Compare all four pilots in motion and seated. Present nine distinct merchants. Show the geography of all five new markets as well as the exchange from a customer’s perspective. Move a customer to either side of a stall and see the eyes follow, including when the customer returns. Keep the existing review address, comments and game intact.
- **Tests:** Verify framed images, motion, controls and note targeting on desktop and narrow screens. Check the offline copy and documentation.

### WLD-039 — Eight market stalls at player scale
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-038
- **Do:** Drop the Many from the current review. Bring the other four new traders and all four originals into one quick Unity scale test with the real Diver. Use the existing transfer path. Keep the displays static and leave trading out.
- **Files:** Market study and import, playground, review page, handoff and ledger.
- **Acceptance criteria:** From the playable build visit all eight, walk up to the counters and around the stalls at normal scale, switch views and return to the hideout. Keep paths clear of the baked customer and concept backdrops. The removed merchant has no active slot.
- **Tests:** Verify the eight choices, grounded approaches and return, packed model, native camera and review page.

### WLD-040 — Live walkaround for authoring studies
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-039, KIT-013
- **Do:** Let tools/try load static studies into a reusable local Unity preview player. Reuse DWM1, ordinary Diver movement, numbered approaches and simple supports. Keep authoring changes outside Assets.
- **Files:** Shared model reader, player, authoring tools, tests and guides.
- **Acceptance criteria:** From a fresh export walk to all eight merchant counters. Change a single recipe with the player open. Replace just that study, preserving the camera and Diver. Reject a broken replacement and keep playing. Ordinary launches keep the packed market.
- **Tests:** Measure export through rendered player, individual edits and approach checks separately. Verify importer compatibility and capture native proof.

### WLD-041 — Sculpt Forge outside and within
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-028, WLD-040
- **Do:** Give the sleeping Forge and the swallowed route the anatomical modeling and surface definition of the new traders. Replace the rectangular jaw, repeated square tunnel ribs and uniform salvage shelves. The belly holds animals, lost travellers and the belongings they swallowed with them. Tie remains to tissue and let swimmers pass under and around the wrecks. Remove every platform, including hidden supports. Preserve the original creature, underwater mood, fixed simulation and discoverable way out.
- **Files:** Wasteland recipe, model and lake presentation, tests, tools guide, handoff and ledger.
- **Acceptance criteria:** From the lake entrance drive, swim and approach a sleeping animal. Recognise the same silhouette as the jaws part. Swim in, see the seal from behind, read a clear passage into a living chamber, distinguish dead travellers and earlier meals in the folds, and recover all twelve finds across four distinct wrecks. Escape through the teeth. No new obstruction on the former route, duplicate rewards or dry change.
- **Tests:** Compile and focused Unity checks, real Mac player with the long swim and normal dry proof. Inspect matched approach, waking, inner seal, throat, stomach and exit images, including at night. Keep reveal captures private.

### WLD-042 — Carry the Forge modeling standard into future work
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-038, WLD-041
- **Do:** Give authors and reviewers one visual standard for monsters and other models, grounded in Forge and the four newer alien merchants. Keep the approved lighting, playable grid and private reveal intact.
- **Files:** Worker instructions, design guide, authoring and review guidance, handoff and ledger.
- **Acceptance criteria:** Starting at the worker instructions or the modeling guide, find the reference images and working recipes. Use the criteria to catch a slab-built creature or an arbitrary platform inside an animal. Apply the same level of finish to a working part without obscuring its placement, wear or motion.
- **Tests:** Check the reference paths, inspect the examples, sync the ledger and run documentation and whitespace checks.

### WLD-043 — Polish the Molter and its museum
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-039, WLD-040, WLD-042
- **Do:** Sculpt the living trader, the molts that frame the path and the exchange at the counter. Separate the face and gesture from the shell and make the stock legible on foot.
- **Files:** Molter recipe, packed market, illustrated field guide, evidence, handoff and ledger.
- **Acceptance criteria:** Take the Diver to stop four, follow the old shells and walk to the counter. Recognise the tilted head and presenting limb against the hollow behind them. Distinguish the stock from the body and read the path from both ends. Preserve all eight stops and the return route. Keep the moving gaze in the study and the static pose in the playground.
- **Tests:** Compare road, counter and reverse views. Check the gaze, the other seven exports, Unity compile, focused tests, native market walk and ordinary launch.

### WLD-044 — Preview angle-dependent light on the Molter
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-043
- **Do:** Explore three ways for the living shell to produce light that changes colour with viewing direction. Use Metal previz only. Leave the existing field guide, Unity project and player alone.
- **Files:** Study recipe, preview tooling, private comparison, handoff and ledger.
- **Acceptance criteria:** Move the viewpoint across the counter and compare treatments at matching angles. See the same markings change colour on the living plates. Returning to an angle restores the colour. Keep the eyes, stock and dead shells stable.
- **Tests:** Check the Metal material and the actual angle sequence. Inspect each option and compare with the unlit markings at the same angle. Check viewer navigation and comment targets. No Unity runs.

### WLD-045 — Animate the Tideglass Molter in the market
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-044
- **Do:** Give the chosen Molter a rig and two readable performances in the game. The player should feel noticed on approach. The crown fans in sequence and the merchant presents his glowing seed. Aim the face and pupils at the actual player, including height. Keep the store, shed shells and floor planted. Preserve all eight market stops and their scale.
- **Files:** Market recipe, transfer tools and data, Drywake presentation, shader, focused tests, player proof and handoff.
- **Acceptance criteria:** Enter stop four and walk towards the counter. See the crest open and the merchant offer the seed. Walk across the counter. Eyes lead the face and respond to player position independently of camera orbit. Tideglass changes hue with view. Walk away or behind the merchant and see a bounded return to rest. No disconnected arms, motion of the old shells or changes to interaction, blocking or the other merchants.
- **Tests:** Inspect the rig export, pose bounds and player targeting. Compile and exercise market tests. Inspect a short moving native player proof. Keep this a visual interaction without adding a trading system.

### WLD-046 — Give the Molter room to move
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-045
- **Do:** Correct the head cutting through the living body when tracking the Diver. Give the mantle, feelers and feeding arms independent motion with convincing joints and attached stock. Keep the Tideglass look, gaze, greeting and seed offer. Carry the same angle-dependent light into the entrance and through a walkable cave. Replace the bare back of the stall with a layered chamber that holds up from above.
- **Files:** Molter source and packed model, Drywake presentation and market supports, tests and capture, playtest record and handoff.
- **Acceptance criteria:** Walk across stop four at helmet height and close to the counter, then wait. The eye line and moving crest clear the shell. The head has a connected throat. Breathing travels along the gills. The arms and soft tissue have distinct actions between offers. The museum, supporting geometry and other merchants stay fixed. Check for detached pieces, clipping and sudden resets when the player leaves. Approach from the open sand. The floor, arches and cave should light in sequence with the Diver and dim after passage. Keep open sky around the first four shells. The broken cliff and its overhang grow in only near the counter, with no extra entrance enclosing the original silhouette. Fly over the entrance and check the roof and rear wall.
- **Tests:** Inspect the packed geometry, compare the other merchants, check extreme tracking and idle attachment, compile, run focused tests and inspect native moving footage and the normal route.

## 10. Open questions

Use these defaults while working. Only an actual change of direction needs a decision. The retained designs, solo priority, Unity and absence of heists are settled for this slice.

| # | Question | Default | Decider |
|---|---|---|---|
| 1 | Which structural kit? | Resolved. Foundry and lighter, weaker Trestle share a grid. See ledger 505. | Owner |
| 2 | Which palette and finish? | Resolved on December 12. Frank chose Ink & Iron by day and Midnight Run Ink by night, with the same vehicle and character materials throughout. See §5.4 and ledger 506. | Owner |
| 3 | What scale makes the valley feel open? | Test the §3.2 travel times, multiple exits and sight lines first. Treat the suggested area as provisional. | Lead |
| 4 | How much assistance should the vehicles give? | Forgiving low-speed bike balance, progressive steering and a manual recovery action. Preserve real slips, wheel lift and failed jumps. Compare matched laps before adding more assistance. | Lead |
| 5 | Which anatomy best fits Forge? | Resolved. Keep the sleeping giant and traversable mouth. WLD-041’s [sculpted anatomy](../design/DESIGN-GUIDE.md#modeling-monsters-and-other-subjects) sets the finish. The fixed simulation still owns clearance and the bite. | Owner |
| 6 | How does a swallowed player escape? | Return to the teeth from inside to trigger a release. Keep recovery available and rewards for the session. | Lead |
| 7 | What counts as nearby and what is the new dry pace? | WLD-029 uses 7.5 m/s, 2.25 m between seats and 4.3 m from the eye. WLD-036 requests easier targeting on both sides of the empty cab while retaining reach and obstruction checks. | Lead |
| 8 | How should we test the next trip and item shortcuts? | Use inventory shortcuts. The [review](../design/wasteland/field-guide/index.html#trip) keeps the reason to leave and return open. The earlier ferry and hoist example is retired. | Owner |
| 9 | Which merchant and starter characters should we build? | Keep [the Diver and three specialists](../design/wasteland/field-guide/index.html#content) as choices. All can fly and take a seat. Compare [four new alien markets](../design/wasteland/field-guide/index.html#market) and the original four. Show each trader tracking the customer in the guide. The Unity test uses still poses. Specialist and merchant selections remain open. | Owner |

## 11. References and final playtest

### Art direction in the playable build

Compare the six [approved originals](../design/wasteland/approved/README.md) beside HUD-free Unity player captures. Use the normal gameplay rendering path with matched framing, a fixed loadout and the same wear. For each phase capture both the parked Keel beside the Diver at a rock arch and the chase view with the Breakwater and airborne Diver. This is a camera and readability comparison. No heist mission is required.

Inspect paint chips, cream plates, tyre grooves, openings in Trestle, silhouettes against the sky, layered voxel stone, shadow detail and night light pools. Watch the transition while parked and driving. Check for palette jumps, swimming wear and flickering edges. Check the same finish on another ride, in the Switchyard, over a fresh cut and leaving a tunnel. Show the native evidence, identify mismatches, fix them and recapture before calling the look matched.

### A continuous acceptance drive

The following is a playtest route for the team. Never turn it into a quest or require this order in the game.

1. **Stand still.** Start in the Switchyard as the Diver. Find the dune, gorge and salt exits without arrows. Watch the breeze move sand outside while the workshop stays sheltered. Walk upstairs, drop off the deck, arrest the fall and land beside a seat.
2. **Pick a line.** Enter Keel, cross the sleepers at walking speed, then accelerate through the arch. Turn off the obvious path, drift the bowl, launch from the shelf and take the bore home. Repeat one section in first person. Inspect tyre load, camera stability, material changes and the landing.
3. **Change machines.** Park off the apron. Get out, walk to Needle, take the high route and look down at the car you just left. Miss a gap on purpose. Return without a full reset. Compare a heavy machine on the same broken ground and cross the brine on Undertow.
4. **Change the world.** Pull a plate from the hall, fit it to a rig and compare the handling. Break a critical part. Open a route through rock or a wall and pass through it. Bring another vehicle through from the opposite side. Revisit the damaged rig and make it driveable again.
5. **Change support.** Drive the hauler, park it, then accelerate again on the freight road. Leave a moving ride, jet onto the deck, walk across it and step off. No loot prompt, job state or completion screen may intervene.
6. **Let go.** Give a fresh player the controls with no briefing. Observe the first choice, missed interactions, places they slow down, places they try to reach and what they voluntarily repeat. Record their comments on steering, weight, speed, camera, on-foot comfort and visual quality separately from automated checks.

**Delivery evidence.** A runnable native player, a short uncut foot → vehicle → foot → different vehicle sequence, matched driver-height and third-person views of the same landing, the arch before and after a cut, and a vehicle checklist with all ten actual seats exercised. Include the build commit, machine, input device, run log, focused test results, measured cleanup change and known rough edges. Verify normal input as well as scripted runs. A straight-line automated pass cannot establish handling quality.

### First drive record

[Drywake III](../design/wasteland/r2/index.html), [original studies](../design/wasteland/index.html), [art sources](../../ArtSource/Wasteland/README.md), [original branch decision](../decisions/ADR-0126-wasteland-study.md) and [playground decision](../decisions/ADR-0127-drywake-playground.md).

At `6d6133e8` the player started seated. W went straight through the arch, jump and tunnel. F ejected or took a pad from the moving roof. Space fired the pack on foot. G repaired the Keel. Those behaviours describe the earlier build. Keep its jump and tunnel as a regression sample. The old pad objective, straight-only proof and automatic repair do not define the playground.

From the branch root, the existing Mac build command is `tools/build-drywake.sh`. Verify the actual reported path with `python3 tools/verify-drywake.py --app Builds/Unity/Drywake.app`, substituting that path as needed. `tools/compile.sh` and `tools/test.sh editmode Drywake` cover compilation and focused tests. Run in the background as in §9. The earlier first drive was archived locally at `Builds/Unity/SaltRoad/Drywake.app`. The [current run record](../design/wasteland/playground/README.md) covers the Switchyard build and its remaining checks.
