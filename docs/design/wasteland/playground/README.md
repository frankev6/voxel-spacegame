# The Switchyard · Native playtest

## WLD-046 · The shell passage

| Open approach | Offer | Turn |
|---|---|---|
| ![The first luminous shell against the sky.](molter-passage.jpg) | ![The amber seed unfolds in front of the outer crown.](molter-offer.jpg) | ![The Diver has crossed to the blue seed side and the Molter turns to watch.](molter-turn.jpg) |

Press **4** on foot. The first four shells stand clear of the cliff. As you walk, light travels up the edges above you. The last shells lead into an undercut beneath a taller crag on one side. Look up from the counter to see the hanging seeds. After the amber offer, wait for the small hand to tap and the far wrist to turn the blue seed. Fly up beside the Molter for the overlapping plates at the back of the neck.

These are reduced frames from the Mac player at `8dda0ef5`. The [scripted helmet walk](../../../08-tools.md#export-the-illustrated-guide) uses approach frame 0 and gaze frames 70 and 106. All 294 recorded frames use the ordinary foot solver with scripted inputs and camera aim. The 19.6 s sequence runs without cuts. Separate views cover the idle, close pass, flight, retreat and both sides of the cliff. The close pass, retreat and exterior views have staged starting positions. The roof, walls and steps have static voxel support. Small growths and moving limbs have no separate collision.

## WLD-045 · Tideglass

| He notices the Diver | The seed opens |
|---|---|
| ![A fan of blue-green plates opens over the Molter’s amber eyes.](molter-greeting.jpg) | ![His eyes turn towards the approaching Diver and the open amber seed lights his shell.](molter-bloom.jpg) |

At **4** on foot, walk under the six shells, look up and pause a few steps before the counter. The Molter blinks in pairs and fans out his crest. He lifts the amber seed and turns it as six petals open. Move past him and his eyes lead the turn of his head. The Tideglass veins respond to viewing angle. Only the living animal and his offering are rigged. The blue seed stays attached to the feeding tube.

Frames 13 and 62 come from the same [scripted approach](../../../08-tools.md#export-the-illustrated-guide) on the M5 Pro Mac player at `c553093c`. The recording starts after the walk through the old shells. It uses a helmet view aimed at the counter, 1280 × 720, four fixed steps per captured frame. The Diver moved 6.13 m to either side and came back to centre. All 132 frames were grounded. Checked the look at both sides, the blink, the crown and the unfurling. EditMode covered high and rear targets. The packed and live markets returned identical positions at all eight counters. This is a visual encounter. Trading remains out of scope.

## WLD-043 · The Molter

| Under the old shells | Across the counter |
|---|---|
| ![The path leads between sockets holding spare parts and growing seeds.](molter-path.jpg) | ![At the counter the amber eyes, tilting brow, feeding vein and blue seed are visible together.](molter-counter.jpg) |

These are reduced frames from the 1920 × 1080 Mac player at `871b1dde` on Apple M5 Pro, Unity 6000.6.5f1. The build used a clean checkout and the packed market. Press **4** on foot outside the workshop and follow the path. The view at arrival tilts up five degrees farther so the first crown fits. Look up at the last arch and walk closer to see the vein meet the seed. **R** returns to the Switchyard.

The [scripted market walk](../../../08-tools.md#export-the-illustrated-guide) skips travel between sites, walks at 60 Hz with the ordinary shoulder camera and hides the HUD. All eight visits ended grounded at the previous coordinates. The Molter counter view is 9.6 m from the origin of the stall, at the same pitch as WLD-039. Both amber eyes now fit. The script also turns the camera back toward the exit. The six arches and both edges of the path remain visible.

At this earlier revision the seller and stock were fixed scale models. Only the [illustrated guide](../field-guide/index.html#molter) moved the eyes with the customer. No individual item collision or trading was added. Local full-size frames, logs and test results are in `Logs/molter043/`.

## WLD-040 · Live model changes

[Launch the walk](../../../08-tools.md#live-unity-walkaround) · [Player checks](../../../QA-PLAYGROUND.md#wld-040--live-study-check)

| Original | Wider folds and changed pigments on save |
|---|---|
| ![Original Inverted in the live player](live-walk-base.jpg) | ![The same camera after a scratch edit](live-walk-edit.jpg) |

The two images came from one 1280 × 720 interactive session at `27eca397` on the M5 Pro. In a scratch copy of `inverted.py`, changing the membrane width from `.70+j*.435` to `1.12+j*.690` and three pigments took **0.708 s** from source write to the next update after Unity drew the revision. Restoring the recipe took 0.751 s. After deliberately replacing the first DWM1 file with invalid bytes, the original remained visible. The next edit and restore took 0.686 and 0.626 s. The other seven files retained their timestamps. Position, yaw and pitch stayed fixed. These edits were temporary.

### What the clock includes

| Same eight traders, scripted approaches and return | Packed player | Live walk |
|---|---:|---:|
| Export | 3.1 s | 1.66 s |
| Build regular Mac app | 19.1 s | Reused preview app |
| Start, walk all eight, capture 16 PNGs and exit | 15.8 s | Included in total |
| **Total** | **38.0 s** | **16.8 s** |

One paired trial, Unity 6000.6.5f1 on Apple Silicon, with a warm project cache. Packed time sums guarded commands. The single export matched the installed file byte for byte, so the packed route paid no extra import cost. The live time covers one guarded command from fresh exports through exit. Both runs used the same scripted on-foot inputs with skipped render frames between samples. All eight grounded positions matched exactly. The largest per-image mean absolute RGB difference was 0.023 on a 0–255 scale. The regular player assembly excluded both live types.

The separate interactive run reached its first frame **14.49 s** after starting the command, including Python startup. The walk app took 27.8 s to rebuild once, or 60.8 s during heavy load. That setup is shared across content changes. An earlier parallel export comparison under heavy contention took 109 s before launching Unity. Machine load matters. These measurements exclude modeling, integration work and manual review. They describe repeat checks on the existing apron, including the eight pre-existing support shapes. Generic displays use a coarse box. Test a new complex interior separately.


## WLD-039 · Market walk

[Play the scale walk](../../../../README.md#market-scale-walk) · [All eight approaches](market-approaches.jpg) · [At the counters](market-counters.jpg)

The Apple Silicon Mac player at `Builds/Unity/Drywake.app` uses `ce036881`. The sheets read left to right in shortcut order, with the four new traders above the four originals. Each 1280 × 720 source frame comes from the playable camera and lighting. The [capture](../../../08-tools.md#export-the-illustrated-guide) stages each numbered arrival, advances the ordinary fixed ticks with forward held, changes camera pitch and skips intermediate renders. All eight arrivals at the counters were grounded. The test returned the Diver home. PlayMode also used the keyboard bindings for 1, 8 and R.

The guide can move the eyes. The imported stalls hold one pose and use coarse voxel shapes for walking. This run checks the approach down the middle. It does not establish collision for ornaments, loose stock, cables or every edge around a stall. No trade, destruction of the models or crew interaction is included.

## Summit VI · Patrols

[Watch the patrol](wardens.mp4) · [Tick log](wardens.tsv) · [Play it yourself](../../../../README.md#call-a-patrol)

The Apple Silicon player at `Builds/Unity/Summit6/Drywake.app` uses `43cdcd16`, Unity 6000.6.5f1. Rebuild from the repository with [the guarded workflow](../../../08-tools.md). The app and `Builds/Unity/Summit6/Review/index.html` are generated locally. The page pairs the patrol with a continuous seat swap, the tour, the six approved references and the new native captures.

| Start | Watch for | Recorded result |
|---|---|---|
| 0.0 s · Ballast | Three travelling pulses. Head-on, the bursts are easier to see at impact than in flight. | Two wardens down, one return hit |
| 5.8 s · Kite | Immediate cyan pulses from the rotating roof fitting | Two down, two return hits |
| 11.6 s · Splinter | A single tap starts the closing ring. The sweep follows the second warden as the bike moves. | Two down, two return hits |

The silent movie contains three staged starts with scripted camera input at the western stairs. It uses the normal simulation, chase view, lighting, HUD and renderer. All 522 images and 177 samples matched the [offline check](../../../../tools/playtest/check-wardens.py), including six defeats, five vehicle strikes and 35 emissions. The separate PlayMode test used virtual keyboard and mouse devices on a staged Kite. It checked a quick click, held fire, release, mouse aim and T recall. This is distinct from a human drive.

The same player passed the uncut exchange from the deck to Keel and Needle, the separate jump and bore check (1.70 s airborne), 190 cut cells, ten workshop views, ten seat approaches and four regional samples. All twelve stills in the exchange proof were present. The workshop staged damage and recovered the rotated fitting. The local comparison page also contains the two 180-frame transitions.

**Open visual review.** Comparing the six native frames to the originals, the chase arch opens onto more sky and the canyon has less haze. The front of Keel and the Diver are darker at night. Ground lighting and the orange pack plume differ from the reference. The new exhaust follows Frank’s later feedback. Keep the art and fresh-player reviews open.

To reproduce on another Mac, follow [the player capture instructions](../../../../tools/playtest/README.md#warden-encounter). Git tracks the encoded movie through LFS and the text log directly. The offline validator needs the raw capture folder with all PNGs, player log and result. Build paths in this record identify local checkpoints.

## Summit V and earlier

The previous Mac checkpoint is `Builds/Unity/Summit5/Drywake.app`. This December 12 build uses `0a1a175a` on `task/WLD-001-wasteland-buggies`. [Watch the Summit V reel](changes.mp4). The full-size workshop stills are in `Builds/Unity/Summit5/Workshop/`. The four longer films, six lighting comparisons and ride views in `Builds/Unity/ValleyReview/index.html` show Summit III (`20e05201`).

[Controls](../../../../README.md#first-drive) · [Playtest commands](../../../../tools/playtest/README.md) · [Acceptance route](../../../specs/SPEC-94-wasteland.md#11-references-and-final-playtest)

[Watch the turn](turn.mp4) · [Ride swap](exchange.mp4) · [Vandal on the steps](vandal.mp4)

![The Diver and Keel at midnight in Unity](midnight.png)

## What to try

1. Take Splinter from the east gate. Accelerate across the bank with hands off the steering, then turn hard. Compare the same corner on Needle and Vandal.
2. Back up in Keel with S. Try a short steering input, then let go of steering while still reversing. For a full turnaround hold S and D longer. As the car swings through, change to W, steer briefly the other way and straighten out. The chase camera looks down the road while the bonnet swings through the shot.
3. Take Vandal to the steel steps at the tunnel. Carry steering across the lip. Release and press it again to roll. Trim with a tap, hold Space to slow rotation, then use Left Shift in the air. Try a hard landing and wait on a flank before using R. G then 3 restores your build nearby, including missing fittings. A deliberate pull stays removed.
4. Take the low bridge in the western gorge too slowly. Restore on the floor, climb the long shelf below the gallery and turn back onto the high bridge at the crest.
5. Follow the rails of the broken ferry in the wind bowl. Cut the cyan locker with X and move in on foot. Back in a driver’s seat, C changes the finish of that machine. There are two more colours in the quarry and under the tunnel skylight. The sorting pulse at the crawler can be jumped. A full playground reset clears discoveries and paint.
6. Compare the brine crossing on tyres and on Undertow. Wheels reach the shallow bed. Pads skim the surface while the bed can support them. Wakes fade while pressed reeds keep the line of a previous run. Walk the cistern stair to view the crossing from 24 m above the water.

## What the measurements mean

The [baseline](baseline.tsv) uses the drive code from `f07c51d4`. The [Summit VI measurements](handling.tsv) use the same 150 trials, 15 per design, at 60 simulation ticks per second. **Lock** is one second of acceleration followed by 1.5 seconds at full steering and throttle on level hardpack. **ReverseQuick** uses one second backing up, half a second of full steering, then 1.5 seconds of backing straight. Heading change is the angle swept in that time. It depends on speed as well as steering.

| Trial | Before | Current |
|---|---:|---:|
| Splinter, full lock | 18.8° | 88.2° |
| Vandal, full lock | 39.2° | 85.1° |
| Needle, full lock | 59.0° | 96.9° |
| Keel, full lock | 87.4° | 95.1° |
| Vandal, two seconds of deliberate airborne roll | 584.7° | 161.1° |
| Splinter, final heading change with W alone in the bowl | +38.4° | −5.4° |
| Vehicles still on a flank after three seconds | 4 | 0 |

The wind bowl starts on a bank. Splinter tipped past horizontal on the earlier run. All ten stayed upright in the current six-second throttle-only run. Some drift downslope remains. Under throttle alone, Splinter slid 11.32 m down the bank over 113.15 m of forward travel. On the Road trial its final offset was 3.56 m over 152.50 m, with the suspension still moving at the end of the run. The side trial drops a vehicle from just above a flat surface onto its left flank. All ten settled upright. On uneven terrain an overbalanced vehicle can settle on its roof. A driver still has to right it.

The bike contact change is visible in the same six-second Road trial. Compared with [Handling](handling-preview.tsv), Needle ended 0.23 m off line instead of 6.50 m and Vandal ended 0.057 m off instead of 3.83 m under throttle alone. Full lock on the bank has a cost. Needle’s peak slip angle rose from 36.1° to 50.2° and its exit speed fell from 5.74 to 3.63 m/s. It stayed upright.

In the intermediate TurnTest build, a short reverse correction swung Keel 159.6°. The current result is 47.3°, still moving backwards. The [separate native turn](turn.tsv) on salt reached 10.5 m/s in reverse, turned through 178.6° under sustained steering and exited at 16.3 m/s. Speed in the log is signed along the chassis, so it crosses zero in a sideways slide. The original camera run had too little clear ground after the turn and hit a rock at frame 174. The new one starts farther west and coasts on the runout.

The [run summaries](results.txt) use the full simulation. The turn log samples every third frame and the sprint log every sixth, so peaks and final values can fall between samples.

## Summit V fixes

**Summit V** · The [30-second reel](changes.mp4) starts behind the Diver, cuts to Vandal from the side and follows a boosted launch up the steps. Flame now starts blue at the outlet, blooms through white and gold and breaks into irregular orange and red tips. Small sparks keep travelling after cutoff. At 9 seconds the reel switches to ten held first-person views from the Mac player. At 22 seconds it resumes motion on the wetland approach. Starts and viewpoints are staged.

- **Workshop.** Check the tread and hub on the snapped wheel, the red blocked cast key and both jet orientations. The matching fitted, broken and repaired shots start at 17.1, 18.6 and 20 seconds. The player fits that exact preview, applies simulated impact damage and runs the G then 3 recovery. The camera follows the repaired Keel. The jet returns at 90° with full health and a fresh ID, along with the missing wheel. Preview shows the device mesh. Suspension links, gauges and controls attach on installation.
- **Parking.** Stop completely before F. In the fixtures, all ten vehicles held a 15° incline. Keel held 49.9° and rolled at 50° and 51°. The parking brake engages below 0.75 m/s and 0.35 rad/s on supported static ground. On the western steps the test driver exits, waits for the vehicle to sleep and then either boards again or digs away the support. Both release the brake. A rolling exit still coasts.
- **Repair.** A fit, pull or patch selects the vehicle for recovery. E patches the aimed fitting. G then 3 rebuilds the session design, checking the entire planned shape before changing parts. The latest fit replaces any missing part occupying the same cells. Damage alone never updates the plan. Try adding a frame joint at the right window, losing it, repairing, pulling it and repairing again. Only the first repair should bring it back.
- **Checks.** Native player exchange, takeoff, bore, cut, all ten workshop views, Vandal sprint, short effects drive, six lighting views and the full north and south crossing passed. Unity reported 310 EditMode and 9 PlayMode tests passed. Compared to Summit IV all recorded vehicle samples matched. Eight walking samples at the vehicle swap moved by up to 7 cm. The grass section matched throughout, including the previous worst flash at frame 2259. The full manual playtest and broader visual comparison remain open.

**Earlier builds** · `Builds/Unity/Summit4/comparison.mp4` pairs the Summit III and IV captures at half speed.

Summit IV brings the far bank into view gradually. In the [14-second drive](flow.mp4), check the pack from the start, Vandal from 3 seconds and the grass from 6 seconds. The three starts, lighting and camera angles are staged. Movement uses scripted inputs and normal vehicle and pack physics. The [input log](flow.tsv) records each frame at two simulation ticks per frame. The flame grows over 105 ms and cools over 165 ms at normal frame rates. Tapping again picks up the remaining glow. Heat distorts the background around a red and orange margin. The visual fade leaves thrust timing and fuel use unchanged.

The old wetland mesh ended about 55 m from the player. The new patches grow from the soil between 168 and 96 m. Their depth and shadows follow the same curve. Pressed tracks survive a return and excavation removes unsupported tufts. In the side-by-side film, look along the left horizon from 6 seconds, then the right bank from 15 seconds. At the strongest old flash, frames 2258 and 2259, the number of dark pixels in the far bank changed by 4,908 in Summit III and 190 in IV. The measurement uses luma below 115 in the original 1280 × 720 rectangle x 0–539 and y 285–342. It flags abrupt changes and includes ordinary perspective motion. Both builds recorded identical sprint and full crossing logs. The extra grass keeps more geometry resident. Live frame cost in the densest bank is unmeasured.

The packaged Mac player passed the seat exchange, takeoff, crossing and rock cut. The final selection passed 291 EditMode and 9 PlayMode tests, plus the build audit. The six lighting shots were rechecked for outlet colour. The broader lighting match and fresh-player run remain open.

Summit III keeps the chase lens above a steep bank after the suspension kicks. Four frames in the wind bowl showed sky below the sand in both earlier Summit builds. The correction only applies to the vehicle chase view. The new tests also cover an overhang and a freshly dug hole. Check the same instant at 52.4 seconds [before](crest-before.png) and [after](crest-after.png). Frames 526, 528, 1572 and 1573 are all clear in Summit III.

Summit II added a layer of fine, wind-sorted chips close to the player, with fewer on hardpack and salt. The larger stones remain visible farther out. Loose gravel clears the trailing arc of the tyre and the shoulder flicks some of it sideways. Dusk light now fades sooner. The car’s contact shadow lifts off the ground in a jump, leaving the directional shadow to follow it across the slope. Compare **Before gravel** in the review, or watch the shelf in Crossing at 16 seconds.

The first Summit added two corrections to the Valley Run preview. The chase camera pitches into a steep fall to keep the pilot in frame. A bridge edge can still skim the bottom of the tyre. In [the excavation view](cut.png), the sand mesh now closes against exposed half-metre cells at a freshly opened edge. A sloping patch used to leave a thin line of sky visible through that join. The tyre heights and materialised volumes are unchanged.

## Four longer drives

The local comparison page plays silent 1280 × 720 captures at 30 fps. The simulation receives scripted inputs at 60 Hz. The script varies throttle and steering continuously. A keyboard driver has to feather W to cross the sleepers at the recorded speed. The first three drives start at the Switchyard. The gorge ride starts on the lower bridge. Each film follows one continuous run. The log position follows the Diver, including the seat offset. Use the crossing chapter buttons to revisit the jump, cockpit view, seat swap and water.

| Drive | What the recording covers | Log |
|---|---|---|
| Crossing | Walk to Keel, cross the sleepers at up to 4 m/s, take the arch and shelf, pass through the bore both ways, return and take Undertow across the brine and back. About 2.11 km under power. | [Crossing](route.tsv) |
| Wind bowl | Drive 1.37 km out and back, including 34 ticks over 3 m/s of lateral speed on the south bank. | [Bowl](bowl.tsv) |
| Breakwater | Walk upstairs, enter the cab, brake to a stop, pull away, eject, fly onto the moving deck, walk across it and step off. | [Freight](freight.tsv) |
| Gorge | Miss the span on Needle. A 1.60 s fall costs one fitting. G then 3 restores the ride on the floor. Climb 73 m in 350 m of driving. The snap upright is the requested recovery. The chase view now looks down during the fall while keeping the horizon on ordinary jumps. | [Gorge](gorge.tsv) |

## Additional checks

- [Exchange](exchange.mp4) follows the Diver from the deck through Keel, a rolling exit and Needle in 214 consecutive frames. The [tick log](ticks.txt) switches to a separate jump at stage 4. Keel spent 1.70 s airborne. The driver and chase views of the landing use the same simulation tick. A separate before and after study removed 190 cells from the arch.
- [Seats](seats.tsv) records ten individual approaches, boarding, movement and exits. Four regional checks start in place. [Vandal](vandal.tsv) peaks at 72.5 m/s on the steel steps, stays up for 2.32 s and keeps all 20 parts. The landing still bounces. The [outer lap](outer-lap.tsv) starts on the rim and covers 6,270 m in 168 s in simulation.
- The hall test pulls a plate from the workshop and fits it to Keel. Keel and Needle pass through the same cut in opposite directions. Their approaches are staged. Another test opens a wider arch breach with repeated cuts. In the front-wheel test a right turn on three wheels ended about 6 m from the line after refitting the wheel through its socket. Removing a saddle, fitting a rail in the rider’s space and putting the saddle back is refused.
- The heavy Mantle missed the same bridge as Needle, lost a part, restored and drove 9.4 m on the floor. A separate clearance check sampled both wheel paths and the centre from the western hairpin over the entire high bridge. Only the lower bridge and the climb to the crest were driven in the gorge film.
- A staged Needle rolls on Breakwater’s moving deck. Its tyres receive the velocity of the supporting point and press down on the carrier. Moving the carrier out from under it removes the support. A separate collapse check drops attached metal when the last stone support goes, preserving pieces held up by a second pier.

## Visual comparisons

[Day](keel.png) · [Dusk](sundown.png) · [Midnight](midnight.png) · [Hauler](chase.png) · [Cistern](cistern.png) · [Side chamber](bore.png)

The [approved originals](../approved/README.md) and native comparison plates use the same two lenses at 2048 × 1200. The six stills stage the subjects. The player renders the normal terrain, live material, local wear, wheels, light and particle effects. In the review, **Sand detail** in the top navigation opens the magnified wipe. **Ground detail** magnifies the change beside the boots and tyre. Loaded patches stamp fresh marks. The old grading-machine prints on the freight road are part of the terrain. **Before AO** also predates several rock and surface changes.

The parked and driving films each compress a ten-minute lighting cycle into six seconds. The six exploration views revisit the same sites in all three light phases. The enamel views show the same Keel after the Diver uncovered all three lockers, with staged approaches between sites.

## Earlier verification and limits

Apple M5 Pro, Mac17,8, macOS 27, Metal, Unity 6000.6.5f1. Clean compile. 284 focused EditMode tests and 9 PlayMode tests passed, with no skips. PlayMode used a virtual keyboard and mouse through the ordinary Input System bindings in the opening scene, including movement, camera change, workshop rotation, removal and replacement of a steel cell, entering a staged nearby Needle, driving, ejecting and pausing. The four-second Vandal run reproduced fixed-step motion at simulated render rates of 10, 30, 120 and 144 Hz. These rates are test inputs.

| Cleanup measure | Before at a68885ec | At 20e05201 |
|---|---:|---:|
| Tracked paths under Assets | 7,447 | 2,146 |
| C# sources | 2,649 | 896 |
| Assembly definitions | 19 | 14 |
| Working Assets, KiB | 210,700 | 90,916 |

The content audit checked 2,827 removed GUIDs and 2,490 packed paths. The release player occupied 96,284 KiB. The warm build took 15.3 s. The earlier Salt Road development player occupied 215,112 KiB with a 22.85 s build under different options and caches. The earlier ground revision `c218f9c2` took 102.3 s for a clean import and build. There is no matched comparison for frame rate, hitches, initial import or time to control. Some shared voxel physics, damage, identity and replication types still have space names.

**Open observations.** Frank liked the look and handling of the previous Handling build. This release still needs an unbriefed player’s first choices, manual camera and steering impressions and a full human playthrough of the [acceptance route](../../../specs/SPEC-94-wasteland.md#11-references-and-final-playtest). The separate scripted runs cannot answer those questions. The game keeps a wider road and more visible sky behind Breakwater. The arch silhouette, softer pools of light, brighter cabin, brighter road behind the truck at dusk and night, and smaller loose rock differ from the approved shots. Small glints and tread cuts can shimmer. The waterline is fixed over the cuttable bed and reflections fade near the screen edge. Finds and workshop changes are session-only.
