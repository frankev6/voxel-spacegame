# 08 — Drywake tools

For Windows, start with [the player and Unity Hub guide](WINDOWS.md). The shell commands below run from the Drywake checkout root on macOS. [Testing](05-testing.md) defines acceptance and [the team handoff](ORCHESTRATION.md) covers ownership. Only the lead runs Unity. Keep code and imported assets stable during Editor work.

## 1. Prepare the checkout

- Check `git status --short --branch` and `git rev-parse HEAD`. Confirm the expected revision of `main` or your task branch. Install Git LFS before cloning. Use `git lfs ls-files` and `git lfs checkout` for objects already available locally. Fetch missing objects from the repository. A local-only branch may contain LFS objects absent from the remote.
- Check `Assets/Game/Scenes/Drywake.unity` and `Assets/Game/App/Drywake/Art.bytes`. A tiny text pointer beginning `version https://git-lfs.github.com/spec/v1` needs the LFS content. A normal build uses the tracked bake.
- Use the exact Editor in [ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt). [The zsh setup](../tools/_env.sh) finds the Hub install or honors `UNITY_EDITOR` pointing to the executable. It adds `~/.unity/bin` to PATH. Live Editor operations use the Unity CLI and Pipeline. Batch runs invoke the Editor directly.
- Use Python 3, zsh and Git. Install Swift for native movie encoding. For authoring use Python 3 with NumPy. Local previews also use clang++ and Metal on Mac. A normal game build uses the tracked art without these authoring tools. Put generated output in `Logs/` or `Builds/`, outside imported assets and Unity’s disposable `Temp/`.

## 2. Running background jobs

First obtain the [team freeze](ORCHESTRATION.md#one-editor-channel). Use a persistent background job or monitor with completion notification. In a persistent zsh session, create a fresh evidence directory and start one job.

```sh
mkdir -p Logs/wld
run=$(mktemp -d "$PWD/Logs/wld/check.XXXXXXXX")
git rev-parse HEAD > "$run/revision"
git status --short > "$run/changes"
python3 tools/guard-drywake.py --log "$run/compile.log" \
  --watch Logs/tools/compile.log -- tools/compile.sh &
echo "Guard PID $!   Evidence $run"
```

The [guard](../tools/guard-drywake.py) creates a new log for stdout, stderr and the final exit line. Repeat `--watch` for other text logs or a directory where new frames appear. It ignores existing log content and monitors new writes for exceptions, assertion failures, fatal errors, crashes and compiler or shader errors. Defaults are `--stall 120` seconds without progress and `--timeout 300` seconds overall. Choose limits for the expected job before launching. First import and long films may need more time. Investigate unexpected stalls.

- Continue other work. Never add a foreground sleep or wait loop. Inspect the final `Guard exit` line and the actual artifacts. Exit 124 means a stall or deadline. A missing final line leaves the run unverified.
- To cancel, signal the recorded guard PID with `kill -TERM`. It terminates its own command group and escalates after a grace period. A pre-existing Editor is outside that group. Check its live state before retrying or lifting the freeze.
- [The project lock](../tools/unity_tool_lock.py) protects compile, recompile, test and build wrappers. Contention rejects the command. Never delete the lock file or set ownership variables to bypass it. The file can outlive its owner. Check the actual job before concluding it is busy.
- Verify the guard and lock without Unity using `python3 -m unittest discover -s tools/tests` in a background job.

## 3. Compile and test

Run commands separately. After compilation, reuse the same `$run` directory for a focused test.

```sh
python3 tools/guard-drywake.py --log "$run/edit.log" \
  --watch Logs/tools/test-editmode.log --watch Logs/tools/test-editmode.json \
  -- tools/test.sh editmode DrywakeRepairTests &
```

The plain EditMode suite can be quiet for minutes. For that run set `--timeout 600 --stall 300`. While watching `test-editmode.log` for `tools/test.sh editmode`, the guard leaves the exact expected log messages from EventBusTests, GameLogTests and the failing save fixtures to NUnit. Every other exception still stops the job. Check the fresh XML, even on exit 0.

For runtime tests use `tools/test.sh playmode DrywakeBootTests` or `tools/test.sh playmode` for the full inventory. Watch `test-playmode.log` and `test-playmode.json`. Use a fresh guard log and preserve each `Logs/test-results/<mode>.xml` before that mode runs again. [The testing guide](05-testing.md#1-choose-a-check) lists filters. `perf` runs Performance in both modes and summarizes measurements. `soak` selects LongRunning in PlayMode. Both are opt-in. Batch `-nographics` skips graphics-only PlayMode cases. Report those explicitly. Use the [Metal replay](#replaying-the-standard-playmode-cases-on-metal) below for the retained voxel shaders. The standard selection also includes the legacy 2,500-brick timing case, `Idle2500_UnderBudget`. It needs multithreaded graphics, an Editor with `FrameTimingManager.IsFeatureEnabled()` and Xcode Instruments with the Metal System Trace template. Report its timing measurements separately as advisory.

| Editor state | Action |
|---|---|
| Closed | Compile and tests use `-batchmode -nographics`. Check `Logs/tools/compile.log` for `VerifyCompileAndQuit: OK` and `Logs/tools/test-<mode>.log` for test diagnostics. |
| Open for this checkout | Stop Play before tests. `tools/compile.sh` delegates to `tools/playtest/rc.sh` against the active Editor log. Live tests write `Logs/tools/test-<mode>.json`. PlayMode also uses `Logs/tools/live-test-status.json`. Narrow an unsupported live filter or use a closed Editor. |
| Inspecting Play | `tools/playtest/g.sh editor_status` queries the open Editor. `tools/playtest/shot.sh yard` captures `Logs/playtest/yard.png`. A screenshot alone cannot verify input or a built player. |

If project guards flag settings, inspect the diff and use **Game → Project Setup → Apply Required Settings** for the affected checkout. Keep the single Drywake scene. Check the active log and any modal dialog if the CLI cannot reach an open Editor.

### Replaying the standard PlayMode cases on Metal

With the Editor closed, start from the fresh XML of a full, unfiltered headless PlayMode run from this same source. The command below reuses its case names, including the skipped cases. It avoids silently adding performance fixtures that share a class with a functional test. Run it in zsh with a fresh `$run` directory from §2.

```sh
source tools/_env.sh
cp Logs/test-results/playmode.xml "$run/headless.xml"
cases=$(python3 -c 'import sys, xml.etree.ElementTree as ET
names = [t.attrib["fullname"] for t in ET.parse(sys.argv[1]).iter("test-case")]
print(";".join(names))' "$run/headless.xml")
if [[ -n "$cases" ]]; then
  python3 tools/guard-drywake.py --log "$run/gpu-guard.log" \
    --watch "$run/gpu.log" --watch Logs/rendering --stall 240 --timeout 420 -- python3 tools/unity_tool_lock.py "$PWD" -- \
    "$(unity_editor)" -batchmode -force-gfx-mt -projectPath "$PWD" -runTests \
    -testPlatform PlayMode -testFilter "$cases" -testResults "$run/gpu.xml" \
    -logFile "$run/gpu.log" &
fi
```

After the guard exits, use `python3 tools/test_summary.py "$run/gpu.xml"` and compare the case names with `headless.xml`. Investigate any missing case, failure or graphics warning. Keep shader screenshots separate from the Drywake visual comparison. When an intentional material change invalidates an engine reference, inspect both captures and compare foreground coverage before recording a new baseline. Retain the thresholds and rerun against that reference.

## 4. Build and prove the Mac player

Close the Editor for this checkout. From the same shell, launch the build after earlier jobs finish.

```sh
python3 tools/guard-drywake.py --log "$run/build.log" \
  --watch Logs/tools/build-drywake.log --watch Logs/drywake/art.log \
  -- tools/build-drywake.sh &
```

[The build script](../tools/build-drywake.sh) stages the app and checks build, shader and packing output. Read its **reported destination**. The default is `Builds/Unity/Drywake.app`. If that player is running the new build goes under `Builds/Unity/playtest.*/`. The script may move a prior idle build to `Builds/Unity/previous.*/`. Preserve the candidate, build log and packing report together before rebuilding.

After a successful build run `python3 tools/playtest/drywake-audit.py` from the root. It checks references to removed GUIDs and the current `Logs/wld/packed-assets.txt`. The default comparison needs Git history containing `a68885ec`. A missing baseline leaves the audit unverified.

Set `app` to the reported destination. The following example uses the default.

```sh
app="$PWD/Builds/Unity/Drywake.app"
python3 tools/guard-drywake.py --log "$run/proof.log" --timeout 240 \
  --watch "$run/proof/player.log" --watch "$run/proof" \
  -- python3 tools/verify-drywake.py --app "$app" --output "$run/proof" --draft --stills yard flight driver &
```

[The verifier](../tools/verify-drywake.py) allows 90 seconds for stills or 210 with `--film`. It checks player exit, errors, `result.txt` and twelve named captures. Inspect `ticks.txt`, transitions and frame continuity too. Use a fresh folder per capture.

### Windows x64 playtest

See [Windows](WINDOWS.md) for pull, play and the build menu. On the Mac build host, install Windows Build Support (Mono) for this exact Editor through Hub. Use a clean player output directory. With the Editor closed and the §2 freeze held, run in zsh.

```sh
source tools/_env.sh
python3 tools/guard-drywake.py --log "$run/windows-guard.log" \
  --watch "$run/windows.log" --timeout 900 --stall 300 -- \
  python3 tools/unity_tool_lock.py "$PWD" -- "$(unity_editor)" -batchmode -nographics \
  -quit -projectPath "$PWD" -logFile "$run/windows.log" -buildTarget Win64 \
  -executeMethod Game.Editor.Build.DrywakeBuild.BuildWindows &
```

Require guard exit 0 and `Drywake StandaloneWindows64 OK`. Inspect DirectX shader diagnostics. Run the packed asset audit above before another build overwrites its report. Use `python3 tools/package-windows.py` to check and package the build outside Git. Ship the complete archive and record its SHA-256. Preserve the previous ZIP by specifying a fresh `--output` when repeating.

On Windows, extract into a fresh directory. Test a normal launch, movement, boarding, a drive, dismount and a clean exit. Record GPU, input, game revision and log. For a separate scripted check run `py -3 tools/verify-drywake.py --app "C:\Games\Drywake\Drywake.exe" --output "C:\Games\Proof 01"` from the checkout. This checks the same 12 player captures as the Mac verifier. Neither a cross-build nor a Mac Editor test verifies Windows runtime behavior.

## 5. Art and motion review

Use `"$app/Contents/MacOS/Drywake"` as the guarded command for the [player switches](../tools/playtest/README.md). Pass `-logFile` to a unique watched log. This example checks the workshop after the proof finishes.

```sh
python3 tools/guard-drywake.py --log "$run/workshop.log" \
  --watch "$run/workshop-player.log" --watch "$run/workshop" \
  -- "$app/Contents/MacOS/Drywake" -logFile "$run/workshop-player.log" \
  -drywakePreview "$run/workshop" &
```

For six matched views use `-drywakeStudy`. Add `-drywakeFilm` in a separate run for parked and moving transitions. Use `-drywakeTour` for the ten seats and its route switches for individual drives. Leave several GB free for long sequences. Encode consecutive PNGs with `swift tools/drywake-film.swift "$run/proof" frame` under the guard. The encoder writes a silent H.264 movie at the rate in the matching `.fps` file. Other sequences default to 30 fps. For other rates append the recorded value such as `12`, `12.5` or `15000/1001`. Never change playback speed to save capture time. Inspect ordering and missing frames before encoding. [The review builder](../tools/playtest/drywake-review.py) can reuse existing movies, so keep each candidate’s inputs separate.

### Shared models

For a new model start with the [illustrated modeling standard](design/DESIGN-GUIDE.md#modeling-monsters-and-other-subjects), then use the [Python to Unity recipe](../ArtSource/Wasteland/PREVIZ.md#send-a-subject-to-unity). Use one source for both outputs. Mark rigid groups with `part` and attachment frames with `socket`. Keep set dressing outside the groups. Under §2's guard run `tools/pv bobbin --variant 2 --views 1 2 --unity Logs/bobbin.dwmodel`. Drop the views to export without a GPU. For a [live scale check](#live-unity-walkaround) keep exports in Logs. For promotion use an approved, stable path under Assets for Unity to import the data. Game code belongs on the wrapper. Keep the source, names and .meta stable. Verify the material, hierarchy, collision and action separately. See [checks and reimport](../ArtSource/Wasteland/PREVIZ.md#regression-checks).

[Forge](../ArtSource/Wasteland/studies/forge_maw.py) uses `@rrggbb` for chitin and `@+rrggbb` for luminous tissue. Under the guard preview the bite with `tools/pv forge_maw open=1 --views 1 2 3`. Export **at rest** with `tools/pv forge_maw --unity Logs/Forge.dwmodel`. The lake moves both jaws from zero. Copy a verified replacement over `Assets/Game/App/Drywake/Forge.dwmodel` while the Editor is idle and keep its metadata. For a new scripted import, bind the actual imported root in the scene or query `AssetDatabase.TryGetGUIDAndLocalFileIdentifier` on that root. Each import can have its own local file ID. The player build checks that both the market and Forge made it into the asset report. Verify the [private round trip](../tools/playtest/README.md#sounding-lake) separately.

For an intentional **stock library** change, add `--bake` to `tools/build-drywake.sh`. This replaces tracked art. For a scratch comparison run `python3 ArtSource/Wasteland/r2/geometry.py -- "$run/art.bin"` then `python3 ArtSource/Wasteland/r2/unity_bake.py "$run/art.bin" "$run/Art.bytes"` in order under the guard. Both routes use Python with NumPy. The script runs [geometry.py](../ArtSource/Wasteland/r2/geometry.py) and [unity_bake.py](../ArtSource/Wasteland/r2/unity_bake.py). Inspect `Logs/drywake/art.log` and review the tracked `Art.bytes` change. Recheck the result in the normal player against [the approved plates](design/wasteland/approved/README.md).

### Preview budgets

Pick the cheapest check that answers the question. Keep routine test evidence local. For a visual review send one to three useful images. Use video when a meaningful action needs motion. Aim for one short continuous example with enough lead-in and recovery to see control. Check repeated actions or long routes privately when required.

| Question | First choice |
|---|---|
| Shape, camera, blocking | Use a local Metal sheet from `tools/pv`. Check the silhouette in a small tile. Render up to three angles on one model build. |
| Colour, finish, small fittings | Inspect a crop at native detail or request a review still up to 1920 × 1080. Use full reference resolution for matched parity checks. |
| Game behaviour | Run the focused test. Use `verify-drywake.py --draft` for a 960 × 540 pass. The default is 1280 × 720. Use `--review` for 1080p stills. |
| Motion | Add `--film --fps 15` for the seat sequence. Choose 30 when contacts, fast turns or flicker need it. Keep 60 Hz simulation. Use a real-time check for responsiveness. |

The verifier retains twelve internal plates. `--stills yard flight driver` selects up to three after a pass in a fresh `share/` folder. The flag selects output, without skipping the other tests. It validates dimensions and film numbering and checks the film duration against the tick trace. Use a player built with WLD-030 or later. The scripted transfer has nine setup frames at either rate. Guarded tests found the same 5.93 seconds of action at both rates. Halving the rate saved 47.6% in sequence PNG bytes. The fixed-bitrate MP4 grew 3.3% with the longer setup.

### Live Unity walkaround

For scale, sight lines and silhouette, run a **study in the real Mac player**. The current checkout already has a local build if `Builds/Unity/Walk/Drywake.app` exists. On a fresh Mac, or after changing C#, the rendering setup or the scene, close the preview, use the [Editor freeze](ORCHESTRATION.md#one-editor-channel) and build it once with the [background guard](#2-running-background-jobs).

```sh
mkdir -p Logs/wld
run=$(mktemp -d "$PWD/Logs/wld/build-walk.XXXXXXXX")
python3 tools/guard-drywake.py --log "$run/build.log" --watch Logs/tools/build-drywake.log \
  -- tools/build-drywake.sh --walk &
```

After the build succeeds choose one command. Run it from the project root. Each has its own guard. The player starts at the first subject.

```sh
tools/try --walk market &                  # All eight in shortcut order
tools/try bobbin inverted --walk &          # A companion and a merchant
tools/try inverted --walk --shots &         # One still on load and after each change
tools/try --walk market --check &           # Scripted walk, sixteen frames, return home and exit
```

- Walk or fly as the Diver. On foot outside build mode press **1–8** in argument order, **V** for helmet view, **H** for the HUD and **R** for home. Choose any of `inverted tenant appraiser molter underbite snip tassel doubletake`. Each keeps its original Diver scale and existing ramps or supports. Other named studies and trusted local Python paths use authored metres, a centred footprint on the flat apron and a single collision box capped at 24 × 12 × 24 m. Try large structures alone. Check actual interiors and traversal in a [site trial](#cut-a-test-crossing).
- Save the recipe or an existing local helper. The launcher watches local imports found at startup. Restart when changing the lineup or introducing a dependency. Each successful export atomically replaces one file. Shared edits can re-export several, but byte-identical files stay untouched. A failed edit keeps the previous model. Read `walk.log` for Python failures and `frames.tsv` for native rejections. If a new footprint covers the Diver, step clear and save again.
- The launcher prints a fresh `Logs/walk/` directory. It holds `lineup.txt`, `walk.log`, `player.log`, `frames.tsv` and any requested captures. The player records the next update after presenting a revision, with frame, position, yaw, pitch and slot. Close the preview to stop watching and discard temporary models. The guard also bounds interactive sessions to two hours and one hour without log or file activity.
- No Editor, imported asset change or rebuild is needed per art save. Only the walk build and Editor include the file reader. A normal launch still uses the packed market. Generic studies show static appearance and scale. The Molter preset also rebinds its authored joints after a reload. Use the [functional trials](#disposable-unity-trials) for motion, sockets, fitting, damage and routes. Without `--walk`, the existing `tools/try … --check` still means offline validation.

[Measured on the M5 Pro](design/wasteland/playground/README.md#wld-040--live-model-changes) · A full scripted repeat took 16.8 s against 38.0 s packed. A fresh interactive launch took 14.49 s. Four changes to the Inverted took 0.63–0.75 s each with Unity open. This assumes an existing preview player and the eight authored approaches.

### Disposable Unity trials

From a clean Editor shutdown on Mac, the lead runs `tools/try bobbin --variant 2 --scene yard` in the background during the [usual freeze](ORCHESTRATION.md#one-editor-channel). This command guards Unity itself. It checks two spans (0.52 and 0.64 m), one invariant cargo socket and fresh graphics frames. Give `span=.55` for one revision or `span=.55,.60,.65` for three. Other named studies open in the same yard with automatic framing. Use `--check` to export and validate without launching Unity.

Use [the four worked examples](../ArtSource/Wasteland/PREVIZ.md#repeat-the-four-trials) for the failure cases. For example, `tools/try bobbin span=.64 --poses fold --then crossing --scene works --seed 17` validates both exports before staging them. One guard, project lock and Editor launch cover both trials. They share the frozen boot scene and use separate study instances. An invalid input stops the group. Use `--check` on an individual study first. Run one study alone to isolate a failure. A native failure invalidates the grouped test even when earlier frames are present. Timings for the session include every study.

Read `Logs/try/<run>/result.json`, `request.json` and the matching `sheet.png`. Full 720p frames use zero-based indices. These are staged PlayMode captures. Check `tests.xml`, `guard.log` and `editor.log` on failure. The runner holds the project lock while it stages and removes only its generated models under `Assets/KitTrial-<run>`. If the Editor crashes and the runner reports a leftover directory, confirm Editor exit and check that run’s request before removing its temporary inputs and metadata.

### Inspect a fitting on its own

Use `tools/try keel_wheel guard=-1,0,1 --vehicle keel --check` for the same right-front stock mount with three guard heights. This path needs Python and NumPy. It runs on the CPU. The compact report gives the worst sampled pair and signed distance, steer, travel and whether the configured sample budget covered the sweep. For a second tread use `tools/try marsh_wheel --vehicle keel --check`.

In the printed run folder inspect `request.json` for bindings, probe cells, seat opening and estimates. Each `N.dwmodel` has its own `N.trial.json` binding the source and imported mesh digests. An absent, stale or unknown profile fails the trial. Drop `--vehicle keel` to inspect ordinary visual art. Keep private trial files under Logs. A changed guard is a visual edit to the original mounting, so the verdict for a new structural block comes from the workshop separately.

### Test the fitting in the real game

Run `tools/try keel_wheel guard=0,1 --vehicle keel` in the background with the Editor closed. One guarded session loads both models and exercises a disposable Keel on a right-wheel step. It injects fixed-tick controls, breaks and restores a wheel, rebinds the model by slot and repeats the turn. The paired frames show the restored mounts at rest. `drive-0.json` gives the two trajectories’ endpoints, peak compression, mass and changed owner ID. `snapshot.json` records the stock envelope and observed steering lock. A raised guard here is a visual change within the same fitting.

Reuse the printed run folder with `tools/pv keel_wheel guard=-1,0 --inspect fit --snapshot "$run/snapshot.json" --views 1 3`. This compares the sampled sweep with measured limits. To drive the second study run `tools/try marsh_wheel --vehicle keel --snapshot "$run/snapshot.json"`. Its paddles are visual. The game still uses the existing tyre contact shape. A legal mount and a visual clash can coexist. Only a native workshop edit tests whether placing a new block is legal.

### Try a moving assembly

For the native rigid-pose check run `tools/try bobbin --poses fold`. This sends six sampled transforms and one model into an isolated graphics trial, checks parent-relative pivots against the Python world positions and produces a chronological 3 × 2 sheet. It works for a single rigid study with a named motion. An ordinary `--unity` export still contains the rest hierarchy. A trial does not install a runtime animator. Stretched spans such as the Counterweight cables use the local motion preview.

For local iteration run `tools/pv bobbin span=.64 --variant 2 --poses fold`. Inspect one frame with `--frame 3` or request a 24 fps clip with `--movie`. The [motion guide](../ArtSource/Wasteland/PREVIZ.md#move-a-rig) covers watch, raw transforms and spans. Ordinary saves publish a compact sheet. A comparative spin study on this Mac took about 47 ms per six-pose sheet across 18 warm saves. That excludes the time to write and review a change. The earlier six separate rebuilds produced six full images.

### Replay a real suspension stroke

Set `run` to the paired Keel trial folder above. Run `tools/pv keel_wheel --trace "$run/turn.json"` for the stock-height guard or `tools/pv keel_wheel guard=1 --trace "$run/turn-1.json" --frame 60` for a full view near peak compression. These commands verify hub, rim, guard, lip and rotation against the native markers including supplied half steps. The local study keeps the floor and contextual chassis still. Check ground contact in Unity. Change a control without recording again to exercise stale trace refusal. If the study or a source helper changes, repeat the native trial.

### Test two outlets at the waterline

Run `tools/try outlets lift=.25 --scene outlets`. The [study](../ArtSource/Wasteland/studies/outlets.py) moves the right jet and its socket together by 25 cm. The six frames show idle, ignition, full flame, split immersion, bubbles and the cut. The stand tilts the vehicle and sends real boost input. At 2.15 seconds, after both jets are underwater, the test deliberately damages the right jet. The detached jet falls away while its neighbour keeps emitting bubbles. Immersion alone leaves both attached. Only disposable presentation instances read the sockets. The game still owns forces and damage. The pack check uses both standard port positions and a real swim input.

Inspect `outlets.json` for gain targets and fresh emissions. The exposed nozzle produces a flame while the submerged one emits bubbles. Cutting one leaves the other active. The replacement gets a new live ID and starts cold. Listen to `mix.wav` for ignition, immersion, the cut, restart, pack and mute. This file uses the native mixer on an idle audio source. It includes checks after the last picture.

Only for timing, prefix the same trial with `DRYWAKE_TRIAL_FRAMES=1` and encode the resulting sequence under the guard with `swift tools/drywake-film.swift "$run" flow`. This records the first 150 simulation ticks at 20 fps as a silent 2.5-second clip. Keep the longer mixer check separate.

### Cut a test crossing

Run `tools/try crossing --scene works --seed 17 --check` from the checkout root for the CPU export. Add `pipe=2` to shift the leak by half a metre. For a native trial remove `--check` and use the [single Editor procedure](#disposable-unity-trials). One site per run. The fixture occupies the level patch west of the hall. Only the disposable Valley receives the stamps.

The [recipe](../ArtSource/Wasteland/studies/crossing.py) supplies signed integer boxes in Unity X, Y up, Z. The minimum is inclusive, size counts cells and type is a tint. Works cells are 0.25 m and stone cells are 0.5 m. A type of −1 removes earlier cells. For custom trim name a part and bind its visibility to one or more bank cells with `support`. Check both the solid and the trim in the cut view. Cables use either surviving pin. The ramp rests on its own foundations.

Inspect `0.site.json`, `site-result.json` and `sheet.png` together. The trial samples the live drip and its audio target at tick 43, removes the copper, cuts the two pins in sequence and restores the cell set. A repeat cut must remove nothing. The first pin leaves the deck in place. The second should open the trace through the deck and clear the collision shape. The cuts use precise scripted cell edits. The stock player and save data never receive the test site.

#### Check both levels and the detour

```sh
tools/try crossing low=1 --scene works --seed 17 --check
tools/pv crossing low=1 probe=1,2 --views 1 3
tools/try crossing low=1 --scene works --seed 17
```

Run the [background guard](#2-running-background-jobs) for the Metal command. The other two commands use the trial runner. Read `cases[0].diagnostics` in `request.json`. It records the command, frame, actor, segment, pose, local and world coordinates, bank, cell and required and available metres. Preview samples include cell boundaries and turns, with at most 0.125 m between samples. An estimate can miss physics. The pack estimate covers steady flight only. A normal diagnostic reports the **expected** break on the cut upper lane. A different obstruction fails before Unity starts.

- `low=1` puts a single row of works cells at head height. Look for `[0,7,-1]` at 1.750 m. A 1.75 m Diver standing 9 mm off the ground with 5 mm contact tolerance needs 1.754 m. The first mark in view 3 brackets the obstruction. `probe=1` shows the intact site, `probe=2` removes the pipe and both pins. Drop `probe` to export. The guide marks cannot become model geometry.
- Change `--seed 17` to `--seed 18` to move the rock beds, scatter and plants. Use `plants=0` through `plants=40` to vary the cluster without touching the rocks or tracks. Each root names its own stone cell. Add a final `stamp` with type −1 for a manual cut. Keep the foot lane along +X and the drive lanes along +Z. The native input scripts only follow straight crossings.
- Open `under.png` (or `lintel.png`), `upper.png` and `alternate.png` for the actual passage and deck shots. In `site-result.json`, read `trips` for staged starts, first contact, progress, support and finish in world metres and 60 Hz ticks. `result.json` pairs the sampled problem with the native tick of refusal or deck loss. A timeout fails the trial.
- The trial moves the parked Mantle out of the approach and sets up each outbound run separately. It walks below, drives over, repeats after both cuts, drives the bypass out and back in reverse, resets and repeats the original drive. The cut test proves loss of the **raised** road when the car drops through it. It does not test escape from the gap. The final two legs use the stock Switchyard ledge and real pack fuel. Neither return restages the actor. PlayMode runs scripted inputs through the usual simulation.

### Editing the model

[The three authoring passes](specs/SPEC-82-authoring-tools.md) cover fresh exports, motion, effects and destructible sites. Use the [measurement protocol](specs/SPEC-82-authoring-tools.md#8-performance-and-authoring-cost) to account for authoring and inspection time.

Start with the [short feedback loop](../ArtSource/Wasteland/PREVIZ.md#short-feedback-loop). Inspect a compact sheet after blocking the shape, pose or route. Check a full 720p frame for contacts and surface detail. Only inspect images when they inform a decision. Keep the 768 × 450 runner for smaller comparisons. For the playable game inspect Unity itself.

WLD-034 ran the same six-edit sequence below on this Mac with `BLENDER` pointing at a nonexistent executable. The first view includes Python startup with a compiled Metal host. Warm medians cover a file save through matching 720p PNG and sheet. They exclude authoring, image inspection, Unity export and import.

| Study | First full view | Warm edit, whole scene | Warm edit, subject alone |
|---|---:|---:|---:|
| Bobbin | 272 ms | 126 ms | 54 ms |
| Selvage | 629 ms | 514 ms | 43 ms |
| Counterweight | 429 ms | 296 ms | 60 ms |

The isolated subject is the best way to get feedback inside 100 ms. Whole-scene Bobbin edits were slightly slower than WLD-033. Single flat chamfers change a few highlights. Across the six full views the largest mean absolute RGB difference against the older Blender-assisted Metal previews was 0.91 on a 0–255 scale. This measures the two preview pipelines. Unity's lighting, ink and wear still differ.

A scratch bake kept all 97 mesh keys, per-mesh pigment and surface sets and all ten packed vehicle plans. Maximum bound movement was 1 mm. Triangles changed from 226,578 to 226,556. The tracked DW02 bytes remain the approved baseline. Use the earlier Blender entry point if reproducing its exact historical geometry.

#### Previous measurements with Blender assembly

WLD-033 tested Blender 5.2.2 with the local Metal preview on the M5 Pro. Times include model generation, assembly, GPU draw, 1280 × 720 PNG output and the small review image. The first column includes launching a watch with an already compiled Metal host. Each warm value is the median of six timed writes to a scratch recipe, from the start of the write through publication of the matching result. It excludes authoring, client calls, image transfer and model inspection.

| Study | First full view | Warm edit, whole scene | Warm edit, subject alone |
|---|---:|---:|---:|
| Bobbin, wheel spacing | 682 ms | 112 ms | 60 ms |
| Selvage, wind | 1,193 ms | 630 ms | 44 ms |
| Counterweight, tilt | 1,075 ms | 462 ms | 70 ms |

Repeat on copies of the recipes with the studies directory on the import path. Use a single camera and `--watch 160`. After the first image, change the chosen control (`span`, `wind` or `tilt`) through 0.61, 0.65, 0.72, 0.61, 0.75 and 0.69. Include a broken save after the second value, check for an error and exclude it from time statistics. Verify the repeated value gives identical pixels. Time until `status.json` has the corresponding hash and image. Repeat with variant 3 for Bobbin or 1 for the other two. The isolated shot omits the environment and retains the subject's real geometry. Recheck the full composition after editing.

A separate parameter exercise took 15.6 s from first command through two sheet reviews, including one rejected reel fit and a retry. Checking the full-size gap brought it to 21.4 s. This began with a known model and existing controls. WLD-032's structural edits were different work. Neither trial establishes an overall productivity multiplier.

The new scripts used 7,412 o200k_base tokens against 21,220 in the previous three scripts. Charging all three helper files adds 2,022 tokens, of which 423 were moved out of Crimp. These are finished Python source counts. The launcher, preview infrastructure, tests, unsuccessful edits, reads and inference are separate costs. Input, cached, output and image token usage were unavailable. Two authors reported roughly 234 s and 262 s on Bobbin and Selvage respectively, compared with 271 s and 272 s for Crimp and Choir. The new trials include extra experiments and differ in scope. A tiny sheet helped choose poses. It obscured cable clearance, small chips and fine foliage.

WLD-032 measured three independent launches per route on the M5 Pro, Blender 5.2.2, 768 × 450. Times are medians to first PNG, including startup and assembly, excluding the cached host build and process teardown. The first host compile took 0.89 s. The private Orison review and [ledger](LEDGER.md) separate authoring, inspection and command cost.

| Study | C++ / Metal | Cycles on Metal, four samples |
|---|---:|---:|
| Crimp | 1.27 s | 2.91 s |
| Crimp with cable reel | 1.27 s | 2.78 s |
| Tide Choir | 1.59 s | 3.01 s |
| Last Tide | 1.55 s | 2.90 s |

The fast route approximates lighting. The illuminated baggage floor is visibly darker and more directional in Cycles. The Windows route was not measured in this pilot. Use the [existing worker](../tools/drywake-blender-preview.py) for a staged Blender scene on a compatible GPU host.

The WLD-030 follow-up measured a fresh process after a one-parameter edit, with three runs per route on the M5 Pro at 768 × 450. Both routes executed the same Blender Python recipe. One exported the evaluated triangles for the experimental Metal renderer. The other rendered with four Cycles samples on Metal and the original compositor.

| Edited fixture | Blender + C++ median | Blender + Cycles median | What the comparison showed |
|---|---:|---:|---|
| Vellum wing reach | 1.471 s | 3.979 s | The membrane and ribs changed together. |
| Kiln jaw opening | 2.492 s | 5.591 s | The daylight preview lost the red cave lighting. |
| Plica fan height | 6.555 s | 6.186 s | Regenerating the landscape and exporting 4.5 million triangles erased the draw saving. |

These times end when the PNG is ready. That earlier experiment recorded rendering only. Both pilots use Python for authoring. The private side-by-side review is `The cost of one edit.html` under the study folder above. Its measurements are in `Experiment/modeling-times.json`. The original companion and landscape recipes are on the local WLD-022 branch at `f8903817` under `ArtSource/Wasteland/exo/second/`. The [jaw study](../ArtSource/Wasteland/sounding/forge.py) is in this checkout.

### Archived Blender workflow

Use the original Blender projects for reference rerenders and specialty Cycles shots. Set `BLENDER` for the legacy runner when the executable is outside the normal location. The probes, Swarm instructions and renderer experiment below are retained for reproduction. Skip them for new models, previews and game builds.

The [Blender preview worker](../tools/drywake-blender-preview.py) uses the saved camera, aspect and compositor. It leaves the original file intact. Use a packed scene, a fresh output folder and the exact Blender release. Run in the background.

```sh
python3 tools/guard-drywake.py --log "$run/draft.log" --watch "$run/stills" -- \
  /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --disable-autoexec \
  --python-exit-code 1 -P tools/drywake-blender-preview.py -- --scene "$scene" \
  --backend METAL --mode draft --out "$run/stills" &
```

For variants use `--frames 1,12,24`. Use `--mode review` for up to eight samples. For motion try `--mode motion --frames 1:48` on a 24 fps timeline. Default sampling gives 12 fps there, with a 720p ceiling. Read the completed `manifest.json` for original frame numbers, checksums, device and playback rate. Verify before encoding and pass that rate to Swift. Reuse stills and encode once, after selection. Try a cached scene first for repeated camera changes. Keep raw files until verification. Prefer short event windows, sparse inspection frames and state traces to encoding a full route for a small change.

### Check render hardware

For archived Blender scenes use the [factory probe](../tools/drywake-render-probe.py) for a device check without loading game art or writing a rendered file. From the repo root, run a guarded background command with the executable and backend for the specific machine. For a PC with one supported NVIDIA device use `OPTIX`. For the Mac use `METAL`. Run one job per physical device. Two host names can reach the same hardware.

```sh
python3 tools/guard-drywake.py --log "$run/probe.log" --timeout 600 --stall 300 -- \
  /Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup -t 4 \
  --python-exit-code 1 --python tools/drywake-render-probe.py -- METAL --quick &
```

Read the final `DRYWAKE_PROBE` record and guard exit. Omit `--quick` for four frames at reference resolution. Keep the first-frame and warm times separate. Compare actual artwork only with matching Blender builds, inputs, cameras and compositor, counting transfer and verification. The probe is a diagnostic. Swarm is outside the current concept workflow. These historical diagnostics remain for reproducibility. The [Swarm client](../tools/drywake-swarm.py) dispatches Blender jobs only. Use `--plan` for a dry run or `--probe` to submit a pair of small factory jobs. Use Newton Ops status, wait and logs with the returned IDs. A submission is not a completed render. Reconcile uncertain submissions before retrying.

```sh
python3 tools/drywake-swarm.py --plan --mac "$scene" "$run/mac" \
  --windows 'D:/Previews/other.blend' 'D:/Previews/out-03' --mode draft
```

Remove `--plan` to dispatch only once both paths are staged on the named hosts. Either host may be omitted. This uses Newton's host-folder mode. Keep `--cwd` at `/` or `~` and pass Windows paths as Blender arguments. A drive-letter cwd can trigger a repository copy. The PC and WSL alias share a GPU. Send only one job per physical GPU. The PC reported Blender 5.1.0 and the Mac 5.2.2. Keep 5.2.2 scenes local until versions match. The launcher has no asset transfer, file return, cross-job reservation or automatic scheduling. Collect the manifest and outputs on each host. Count scene preparation and return in any speed claim. Keep Unity, game builds and tests out of Swarm.

### Lightweight rendering experiment

On 14 December 2026 we tested the Metal path from [C++ Motion Guide](https://github.com/cth9191/cpp-motion-guide/blob/main/engine/metal.mm) on the M5 Pro. Compare the [triangle format](https://github.com/cth9191/cpp-motion-guide/blob/main/engine/api.hpp), [shading](https://github.com/cth9191/cpp-motion-guide/blob/main/engine/preview.metal) and [Windows implementation](https://github.com/cth9191/cpp-motion-guide/blob/main/engine/renderer.cpp) before considering adoption. Its [published timing study](https://github.com/cth9191/cpp-motion-guide/blob/main/BENCHMARK.md) used a different Windows machine and EEVEE. The trial stays outside production. The private comparison, MIT notice, temporary sources, instructions and logs are under `~/Documents/Drywake/Renderer Study WLD-030`.

| Daylight composition at 768 × 450 | Evaluated triangles | Blender launch and mesh export | Tuned Metal launch to PNG, cached mesh, median of three | Blender launch to exit, four Cycles samples and compositor |
|---|---:|---:|---:|---:|
| Parked | 988,282 | 1.3 s | 0.098 s | 3.0 s |
| Moving camera composition, still | 1,645,838 | 1.5 s | 0.104 s | 5.3 s |

These are small local trials. Count export each time geometry changes. A changed shader took 0.637 s on its first launch. Exclude executable compilation and authoring from both timing claims. The adapted pass used depth outlines, contact shading, one shadow map, grain and procedural sky. With unchanged settings the wider shot lost the arch shadow, atmospheric depth and glow. For current decisions use the shared recipe and in-game comparisons above.

## 6. Documentation

The lead runs `tools/ledger-sync.py` to refresh task metadata, readiness and counts. Inspect the ledger diff, then run `tools/check-docs.py` for spec, dependency and ledger checks. Check changed links, artifact paths and build claims separately. Follow [workflow](04-workflow.md) for local commits and permission to publish.

### Export the illustrated guide

[The mechanics review](design/wasteland/field-guide/index.html) covers player decisions. Keep task dependencies in the [ledger](LEDGER.md). Run `python3 tools/drywake-field-guide.py` to check local targets, image paths and named test fixtures. Use `--output "$HOME/Documents/Drywake/Field Guide WLD-029/Drywake - The Second Trip.html"` to replace the registered review in place with embedded portraits, fonts and licences. Use `--portable` with a **separate** path for a shareable copy without review access.

Keep IDs stable. If a rewrite retires an anchor, give its new location a visible marker with `data-review-from="old-id"`. For a split topic, give the first marker a fractional `data-review-until` and put the other marker later in the page. The overlay tries the original text first. Verify each jump from Comments and keep the saved records intact. In a gallery, set the enlarged image’s `data-review-original` to its source figure ID so a Shift-click returns to that picture.

Render the [pilot pairs](../ArtSource/Wasteland/studies/pilots.py) with `tools/pv pilots --variant 0` through `--variant 2` and `tools/pv diver`. Keep both the travelling body and the driving pose in each frame.

For [merchant previews](design/wasteland/field-guide/index.html#market), use the normal preview guard. Try `tools/pv inverted walk=-1 --views 1 2`, then `walk=1`. Substitute `tenant`, `appraiser` or `molter`. Use [merchant](../ArtSource/Wasteland/studies/merchant.py) with `--variant 0` through `--variant 3` for the original four. The first view is the counter and the second is the whole shop.

When a design is ready, run `python3 tools/drywake-stalls.py inverted` from the project root on the Mac with Metal, NumPy and Pillow. The [script](../tools/drywake-stalls.py) lists the other names with `--help`. It renders 25 positions at 1280 × 720, stores only changed tiles in a WebP and writes both stills to `Logs/wld/stalls/`. Inspect both views. Run the same command with `--install` to copy the stills, WebP and matching tile masks into the source guide. Re-export the registered page. Check the walk in both directions, zoom, the keyboard slider and Shift-click on a close-up. Keep each counter, atlas and mask together when committing.

For static iteration use the [live walkaround](#live-unity-walkaround). To **promote the complete packed market**, run `python3 ArtSource/Wasteland/studies/market_walk.py` under the guard. This uses the same eight recipes and DWM1 transfer, leaving out the posed customers and photo backdrops. With the Editor idle, copy `Logs/market039/Market.dwmodel` over `Assets/Game/App/Drywake/Market.dwmodel` and retain its metadata. The scene references this single imported model. [MarketWalk](../Assets/Game/App/Drywake/MarketWalk.cs) matches the poses to the Diver's height and supplies coarse voxel supports. Keep the eight root meshes in shortcut order. Verify with `DrywakeMarketTests`, `DrywakeBootTests` and a built player launched with `-drywakeProof /absolute/new/folder -drywakeMarkets` under the guard. The scripted route jumps between stops, walks each approach at 60 Hz, saves two stills per stop and returns home. WLD-043 adds three views inside the output’s `molter/` folder. Check `path.png` under the arches, `hero.png` just before the counter and `reverse.png` looking back toward the entrance. The sixteen top-level filenames stay the same.

For the [Tideglass encounter](QA-PLAYGROUND.md#wld-039--market-walk), use the same built player under the guard with `-drywakeMolter /absolute/new/folder`. This one flag selects a short, continuous helmet view after a scripted approach down the middle of stop four. It steers the Diver through the ordinary foot solver and aims the camera at the face. Compare the 132 frames with `gaze.tsv` at four simulation ticks per frame. A passing `result.txt` verifies the walk. Inspect the look, paired blink, crown wave and seed unfurling separately. Run `swift tools/drywake-film.swift /absolute/new/folder gaze` under the guard for a 15 fps clip. Keep this check separate from the normal seat and crossing route.

For the full walk add `-drywakeMolterCheck` to that invocation. From **4** the player now writes 114 `approach` frames followed immediately by 180 `gaze` frames, with a TSV and frame rate for each. Frames run from tick 4 through 1176 at four ticks per frame. The helmet looks up into the first arch and pans to the lifted seed. Play both sequences at 15 fps. For a single uncut take link the numbered files in that order into a fresh sequence, numbering from zero, and pass its prefix and `15` to the encoder. Inspect the lighting at the first shell, halfway through the walk and at the counter.

Only the movie is continuous. `checks/poses.tsv` logs the extra idle, close pass, jet and retreat checks. The Diver is placed at the start of the close pass and again on retreat. The final `checks/entrance.png` and `checks/rear.png` are staged viewpoints outside the vault. For shape changes compare [the cave recipe](../ArtSource/Wasteland/studies/molter_grotto.py) with `MarketWalk.MolterCave` and refresh both packed and live builds when changing the supports or shader.

### Comments on private HTML

Every private owner review gets [the shared overlay](../tools/review-pins.js). The field guide, both portable art books and the player review builder include it automatically. For any other HTML, call `review_pages.publish(output)` at the end of export or run `python3 tools/review_pages.py publish "/absolute/path/to/page.html"`. Use only trusted, local, self-authored pages. Register the exported copy outside Git. Keep the original source clean. Bind each review to a stable path and give sections and cards stable IDs. A republish keeps the key and sidecar. Use `standalone=False` and the original file link for pages with relative media. The loopback page serves single files only.

Shift-click any spot or choose **Comments → Pick a spot**. Save with the button or Command/Ctrl + Enter. Esc keeps a draft. The badge counts open comments. Resolve a note to hide its pin. Open **Comments → Resolved** to read or reopen it. A failed connection leaves an unsynced note in available browser storage. Reconnect in the same tab and use Refresh. Export backs up pending notes. Conflicting edits preserve the earlier revision. After a restart use `python3 tools/review_pages.py start`. No login service is installed.

The listener uses 127.0.0.1 port 52673. The registry lives under `~/Library/Application Support/Drywake Reviews`. Each private HTML file embeds its own access key. Keep these files and notes private. The first saved note creates `<page stem>.comments.json` beside the HTML. Run `python3 tools/review_pages.py list`, then `python3 tools/review_pages.py notes guide` for saved text, topic, quote, target, coordinates, date and revision. Treat the feedback as review input. Reconcile it with Frank before changing a disputed design. Leave the original notes intact.

Preflight the native toolchain before committing to a player demonstration. Flag a failed license or missing target promptly. Preserve the current working player while resolving it. Record the source revision, check filters and native route with each handoff. Keep raw frames until the movie and delivery copy pass verification. Review cleanup candidates separately from the last working build, local commits and original studies.
