# Drywake playtests

Open the Drywake checkout in Unity and press Play, or run the Mac app made by `tools/build-drywake.sh`. Build from a closed project in the background. Let any running Editor tests and builds finish before changing C#. Set `app` to the absolute destination printed by the build.

* `tools/playtest/rc.sh` recompiles in the open Editor. `tools/playtest/g.sh editor_status` sends a built-in command. `tools/playtest/shot.sh yard` saves the Game view under Logs/playtest.
* `python3 tools/verify-drywake.py --app "$app" --output Logs/wld/drive` exercises a continuous walk to Keel, exit and transfer to Needle. The separate regression resets Keel onto the jump approach and checks the bore and rock cut.
* Add `--film` with a fresh output path to record an uncut transfer. On macOS run `swift tools/drywake-film.swift Logs/wld/drive frame` to encode the captured PNGs.
* Launch the player executable with `-drywakeStudy "$PWD/Logs/wld/stills" -screen-fullscreen 0 -screen-width 2048 -screen-height 1200` for the six comparison views. Use a different folder such as `Logs/wld/cycle` and add `-drywakeFilm` to record a continuous cycle for the parked and moving cameras. Encode the two sequences with the same Swift tool using prefixes `park` and `drive`.

The ship commands and old co-op scenarios required the retired ship composition. The shared ECS, transport and replica fixtures still run through `tools/test.sh`. See [SPEC-94](../../docs/specs/SPEC-94-wasteland.md) for manual checks.

## Checking a release

`python3 tools/playtest/drywake-audit.py` compares the current tracked assets and packed build report to the last pre-cut tree. It flags stale references to removed Unity assets. It requires the original Git history.

Run the native executable with `-drywakeTour "$PWD/Logs/wld/tour"` to exercise walking up to and driving the ten Switchyard machines from their own seats, followed by four independent regional samples. The TSV file records the driver seat, body identity, tick, movement and speed. The tour deliberately stages the approaches. The seat-change film takes the Diver from the starting deck to a second machine in one shot.

Add `-drywakeSprint` to `-drywakeTour` with a fresh output directory for a separate Vandal start, sprint up the tunnel wall, boosted flight and landing. The player saves 300 frames and a driving log.

Use `-drywakeTour "$PWD/Logs/wld/flow" -drywakeFlow` in a fresh directory for a 14-second effects check. The three staged starts show the Diver’s jetpack, two Vandal burns and Undertow crossing the Floodline. Check `result.txt` and `flow.tsv` for the recorded firing frames, rushes and water. Encode with `swift tools/drywake-film.swift Logs/wld/flow flow`. Inspect the transitions and far bank in the film. The automated result checks the inputs and crossing only.

Launch the player with `-drywakePreview "$PWD/Logs/wld/preview"` for ten workshop stills at 1280 × 720. Check `result.txt`, `preview.tsv` and the PNGs. The study stages views of Keel, tests the normal placement ray and HUD, then fits the rotated jet, removes it with a simulated impact and issues the same recovery as G then 3 on foot. The camera follows the repaired vehicle to compare sockets.

Run the same tour command with `-drywakeTurn` in place of `-drywakeSprint` for a 210-frame reverse turn on salt. The steering change follows Keel’s actual heading. The car needs to exit in forward motion with the driver and parts intact. Use `tools/test.sh editmode DrywakeHandlingMeasurements` for `Logs/wld/handling.tsv`, a repeatable 60 Hz comparison across all eleven rides. Start tests in the background with the C# freeze in place.

For the longer drives, use the same tour command and a fresh output directory for each of these switches. The movies use the native player with scripted analogue inputs at 60 Hz and two ticks per frame.

| Switch | Evidence |
|---|---|
| `-drywakeCircuit` | Walk from spawn, board Keel, cross the sleepers, jump and return through the bore. Switch to Undertow, cross the brine in both directions and return. |
| `-drywakeFreight` | Walk to Breakwater, drive, stop, eject while accelerating, jet to the deck and dismount. |
| `-drywakeBowl` | Take the east branch to the wind bowl, slide on the bank and come back. |
| `-drywakeGorge` | Start on Needle at the broken bridge, miss the landing, restore on the floor and climb out. |
| `-drywakeFinds` | Six staged stops in three lighting conditions and three paint samples earned by excavation. |

The four drives write `routeNNNN.png`, `route.tsv` and `result.txt`. Check that the result starts with PASS. Encode each drive using `swift tools/drywake-film.swift Logs/wld/route route` with the actual directory. Allow several gigabytes for the PNGs. A fresh folder prevents frames from a longer run leaking into a replacement. Use `--route`, `--freight`, `--bowl`, `--gorge` and `--finds` with those five folder paths on the review command.

Make a local side-by-side review with `python3 tools/playtest/drywake-review.py Logs/wld/stills Logs/wld/cycle Logs/wld/drive Logs/wld/review --tour Logs/wld/tour --sprint Logs/wld/sprint --turn Logs/wld/turn`. Supply the actual directories from the six-plate run, accelerated cycle, filmed verification, tour and sprint. Optionally pass `--before Logs/wld/before` to include all six native plates from before the ambient occlusion pass. Add `--sand Logs/wld/sand` for a second six-frame baseline from before the sand update. Use `--gravel Logs/wld/ink34` to compare the same light, boots and tyre patches immediately before the finer gravel and tighter shadows. The Ground detail button compares the near tyre and boots at higher magnification. The script checks image size and frame sequencing, encodes video on macOS and includes the OFL font licences.


## Warden encounter

Create a fresh folder with `mkdir -p Logs/wld/patrol`. Under the [background guard](../../docs/08-tools.md), launch the native executable with `-drywakeWardens "$PWD/Logs/wld/patrol"` in a fresh folder. Use `-screen-width 1280 -screen-height 720 -screen-fullscreen 0` and `-logFile "$PWD/Logs/wld/patrol/player.log"`. Inspect player exit, `result.txt` and `wardens.tsv`. Expect 522 consecutive images. Run `python3 tools/playtest/check-wardens.py Logs/wld/patrol` to verify the sequence, PNG checksums, outcomes, ticks and log before encoding. Use `swift tools/drywake-film.swift Logs/wld/patrol wardens` under the same guard for a silent 30 fps movie.

Each 174-frame section stages a vehicle and seat beside the western stairs, sets the light and feeds scripted look and driver inputs to normal play. It checks that three wardens arrive, every ride fires and defeats a warden, the driver remains aboard and some return damage lands across the run. The offline check also rejects any escapes on this short scripted route. Inspect actual convergence, pulse visibility, crosshair, lag and warning lines. Test the physical controls separately. This is a three-part study with cuts between starting positions.

To package the evidence together, run `python3 tools/playtest/drywake-review.py STILLS CYCLE PROOF OUTPUT --tour TOUR --wardens Logs/wld/patrol` under the guard. Use the fresh folders from the matched stills, lighting movies, filmed seat exchange and ten-seat tour for the uppercase arguments. Open `OUTPUT/index.html` locally. The three patrol chapter buttons jump to the staged starts. Keep the unedited footage alongside recorded results.

## Sounding Lake

Use the ordinary [Mac build](../../docs/08-tools.md#4-build-and-prove-the-mac-player). For a spoiler-free 15 second dive run the following from the checkout in zsh.

```sh
mkdir -p Logs/wld
run="$(mktemp -d "$PWD/Logs/wld/lake.XXXXXXXX")"
python3 tools/guard-drywake.py --log "$run/guard.log" --timeout 800 --stall 265 \
  --watch "$run/player.log" --watch "$run" -- "$PWD/Builds/Unity/Drywake.app/Contents/MacOS/Drywake" \
  -logFile "$run/player.log" -screen-fullscreen 0 -screen-width 1280 -screen-height 720 \
  -drywakeLake "$run" -drywakeFilm -drywakeTeaser &
```

After exit 0 run `python3 tools/playtest/check-dive.py "$run" --film --teaser` under the guard. It checks the 450 PNGs, `state.txt` and the log. For matched comparisons supply `--reference path/to/earlier-run` with a trace from the same route. For dusk or night add `-drywakeLakeDusk` or `-drywakeLakeNight` to the player command. `-drywakeLakeHud` leaves the HUD visible. Change one option per capture and use fresh folders. Encode with `swift tools/drywake-film.swift "$run" lake` under the guard. The teaser is silent. For the private full film keep `-drywakeFilm`, drop `-drywakeTeaser` and use `--film` alone on the checker. The player also writes `water.wav` from the in-game lake synthesizer at 48 kHz, 1,600 samples per frame. The stem excludes the motor and all other dry sounds. After encoding, use `swift tools/drywake-water.swift "$run" "$run/Sounding.mp4"` under the guard with a new output file to mux and check both tracks. Remove both `-drywakeFilm` and `-drywakeTeaser` for the full 1,240-frame run with sampled images. Run the checker without the film and teaser flags for the full sampled route. The player starts at the public slipway shortcut and scripts aim, boarding, steering, thrust, trim, ejection, swim and helmet view, two fixed ticks per frame. HUD hidden by default. The short run requires the occupied vehicle past z 1070 below 72 m. The full run requires the swimmer to trigger the encounter below 137 m. Use a full trace from this route for comparison. The trace records frame, Diver and Lantern positions, yaw, swimming and encounter time. Check the player log for errors and inspect the images. Keep interior captures private. Run the [manual return](../../docs/QA-PLAYGROUND.md#sounding-lake) for hardware input, audio, navigation and recovery.

For the private return through Forge, replace `-drywakeTeaser` with `-drywakeSwallow -drywakeLakeHud`. Run a sampled pass first without `-drywakeFilm`. Verify with `python3 tools/playtest/check-dive.py "$run" --swallow`. Repeat in a fresh directory with `-drywakeFilm` and check with `--swallow --film --reference "$sampled"` where `$sampled` points to the first directory. Encode and mux as above. The 92.5 s film records 2,775 frames. `forge.tsv` samples the Diver position, opening fraction, swallowed, sealed and returning flags and recovery count every ten frames. The checker requires a gradual opening, crossing, closure, all twelve finds at the four sites, reopening and a return outside. Inspect the closing jaw, the helmet view of the traveller and the release.

## Inland sea

Build the Mac app using [the guarded build instructions](../../docs/08-tools.md#4-build-and-prove-the-mac-player). Set `app` to the path reported at the end. From the checkout in zsh run the player in the background with a fresh directory.

```sh
run="$(mktemp -d "$PWD/Logs/wld/inland.XXXXXXXX")"
python3 tools/guard-drywake.py --log "$run/guard.log" --timeout 800 --stall 265 \
  --watch "$run/player.log" --watch "$run" -- "$app/Contents/MacOS/Drywake" \
  -logFile "$run/player.log" -screen-fullscreen 0 -screen-width 1280 -screen-height 720 \
  -drywakeExpeditions "$run" -drywakeFilm &
```

After a clean exit check `python3 tools/playtest/check-expeditions.py "$run" --film`. Omit both film flags for sampled stills. Inspect the images as well as the state table. The 12 shots use one world with scripted starts, seat and aim inputs, time of day and camera choices. The ferry wide shot advances eight ticks per frame and the mural approach advances five. Other shots advance two. Shots 5 and 7 use helmet view. Shot 8 uses Keel's chase camera. The other lenses are staged. The run skips travel between setups, advances to the next ferry stop and waits for the herd on the listening shelf. Use [the manual routes](../../docs/QA-PLAYGROUND.md#inland-sea) for navigation, audio, boarding and unbroken travel.
