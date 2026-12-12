# The Belfry · Native playtest

The December 12 build uses `15076b95` on `task/WLD-001-wasteland-buggies`. The Mac preview is in `Builds/Unity/Handling/Drywake.app`. The earlier `TurnTest` player is still available and commits more readily to a fast reverse slide. [Controls](../../../../README.md#first-drive) · [Playtest commands](../../../../tools/playtest/README.md) · [Acceptance route](../../../specs/SPEC-94-wasteland.md#11-references-and-final-playtest)

[Watch the turn](turn.mp4) · [Ride swap](exchange.mp4) · [Vandal on the steps](vandal.mp4)

![The Diver and Keel at midnight in Unity](midnight.png)

## What to try

1. Take Splinter from the east gate. Accelerate across the bank with hands off the steering, then turn hard. Compare the same corner on Needle and Vandal.
2. Back up in Keel with S. Try a short steering input, then let go of steering while still reversing. For a full turnaround hold S and D longer. As the car swings through, change to W, steer briefly the other way and straighten out. The chase camera looks down the road while the bonnet swings through the shot.
3. Take Vandal to the steel steps at the tunnel. Carry steering across the lip. Release and press it again to roll. Trim with a tap, hold Space to slow rotation, then use Left Shift in the air. Try a hard landing and wait on a flank before using R. G then 3 restores the stock ride nearby, discarding edits on that ride.

## What the measurements mean

The [baseline](baseline.tsv) uses the drive code from `f07c51d4`. The [current measurements](handling.tsv) use the same 150 trials, 15 per design, at 60 simulation ticks per second. **Lock** is one second of acceleration followed by 1.5 seconds at full steering and throttle on level hardpack. **ReverseQuick** uses one second backing up, half a second of full steering, then 1.5 seconds of backing straight. Heading change is the angle swept in that time. It depends on speed as well as steering.

| Trial | Before | Current |
|---|---:|---:|
| Splinter, full lock | 18.8° | 78.1° |
| Vandal, full lock | 39.2° | 85.1° |
| Needle, full lock | 59.0° | 96.9° |
| Keel, full lock | 87.4° | 95.1° |
| Vandal, two seconds of deliberate airborne roll | 584.7° | 161.1° |
| Splinter, final heading change with W alone in the bowl | +38.4° | −7.7° |
| Vehicles still on a flank after three seconds | 4 | 0 |

The wind bowl starts on a bank. Splinter tipped past horizontal on the earlier run. All ten stayed upright in the current six-second throttle-only run. Some drift downslope remains. The side trial drops a vehicle from just above a flat surface onto its left flank. All ten settled upright. On uneven terrain an overbalanced vehicle can settle on its roof. A driver still has to right it.

In the intermediate TurnTest build, a short reverse correction swung Keel 159.6°. The current result is 47.3°, still moving backwards. The [separate native turn](turn.tsv) on salt reached 10.5 m/s in reverse, turned through 178.6° under sustained steering and exited at 16.3 m/s. Speed in the log is signed along the chassis, so it crosses zero in a sideways slide. The original camera run had too little clear ground after the turn and hit a rock at frame 174. The new one starts farther west and coasts on the runout.

The [run summaries](results.txt) use the full simulation. The turn log samples every third frame and the sprint log every sixth, so peaks and final values can fall between samples.

## Evidence in the player

Open `Builds/Unity/Review/index.html` locally. The videos are silent 1280 × 720 captures at 30 fps. The same player runs the regular simulation, driver camera, shading, motion and effects. The films use scripted actions. The [approved shots](../approved/README.md) have matched camera studies at 2048 × 1200. The positions are staged for those six stills. The two light cycles compress ten game minutes into six seconds each.

- [Exchange](exchange.mp4) follows the Diver from the deck through Keel, a rolling exit and Needle in 214 consecutive frames. The obstructed camera temporarily uses the helmet. The [tick log](ticks.txt) switches to a separate jump test at stage 4. Keel spent 1.70 s airborne and cleared the bore. The two landing approaches share a simulation tick. A separate cut removed 190 cells from the arch.
- The seat test walks to, boards, moves and exits each machine from a staged start. The [seat log](seats.tsv) records the occupied seat, distance and speed. The four additional samples start directly in their respective regions. The brine sample is a short Undertow run. Full laps and a complete water crossing remain to be observed in ordinary play.
- [Vandal log](vandal.tsv) covers the 10-second run up the steel steps with thrust continuing into flight. Peak forward speed reached 72.4 m/s. The longest flight lasted 2.33 seconds. All 20 parts remained fitted. The landing includes a bounce and some sideways drift.
- **Sand detail** in the comparison page opens the midnight view at the boots and tyre. Compare the old smooth ground with the mineral washes, wind ripples and small reflective inclusions. The active wheel marks come from loaded tyre patches. The existing pair of impressions along the eastern haul road is part of the terrain material. **Before AO** predates several material and rock changes as well as the contact and line pass.

## Checks and limits

Apple M5 Pro, Mac17,8, macOS 27, Metal, Unity 6000.6.5f1. Clean compile. 247 focused EditMode and 9 PlayMode checks passed. A virtual keyboard exercised W, V, B and Escape through the normal Input System bindings in the opening scene. The driving replays supply fixed inputs directly. The same four-second Vandal run reproduced 60 Hz motion at 10, 30, 120 and 144 render frames per second. The camera tests exercise 30, 60 and 120 Hz. These rates are simulated test inputs.

| Cleanup measure | Before at a68885ec | At 15076b95 |
|---|---:|---:|
| Tracked paths under Assets | 7,447 | 2,102 |
| C# sources | 2,649 | 874 |
| Assembly definitions | 19 | 14 |
| Working Assets, KiB | 210,700 | 90,320 |

The packed-content audit checked 2,827 removed GUIDs and 2,478 packed paths. The final local release player occupied 95,812 KiB and the warm build command took 20.4 s. The earlier Salt Road development player occupied 215,112 KiB with a 22.85 s build. Build options and caches differed. A clean import and build at the earlier ground revision `c218f9c2` took 102.3 s and passed the exchange, jump and cut. There is no matched comparison of frame rate, initial import or time to control. Voxel physics, damage, identity and replication retain shared dependencies including some space-named types.

**Still open.** The [day view](keel.png) and night shot show the direction. Unity has a different arch silhouette, simpler wheel and cab wear, softer light pools and differences in airborne dust and the hauler. Some glints and fine tread patterns can shimmer at speed. The water still reads shallow. The six matched studies, regional starts and short scripted routes leave the continuous drive, manual camera feel, first-time player observations and final visual acceptance open. The later wreck, water and grass passes remain in [the map plan](../../../specs/SPEC-94-wasteland.md#32-the-valley).
