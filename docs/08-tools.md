# 08 — Drywake tools

For Windows, start with [the player and Unity Hub guide](WINDOWS.md). The shell commands below run from the Drywake checkout root on macOS. [Testing](05-testing.md) defines acceptance and [the team handoff](ORCHESTRATION.md) covers ownership. Only the lead runs Unity. Keep code and imported assets stable during Editor work.

## 1. Prepare the checkout

- Check `git status --short --branch` and `git rev-parse HEAD`. Confirm the expected revision of `main` or your task branch. Install Git LFS before cloning. Use `git lfs ls-files` and `git lfs checkout` for objects already available locally. Fetch missing objects from the repository. A local-only branch may contain LFS objects absent from the remote.
- Check `Assets/Game/Scenes/Drywake.unity` and `Assets/Game/App/Drywake/Art.bytes`. A tiny text pointer beginning `version https://git-lfs.github.com/spec/v1` needs the LFS content. A normal build uses the tracked bake.
- Use the exact Editor in [ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt). [The zsh setup](../tools/_env.sh) finds the Hub install or honors `UNITY_EDITOR` pointing to the executable. It adds `~/.unity/bin` to PATH. Live Editor operations use the Unity CLI and Pipeline. Batch runs invoke the Editor directly.
- Use Python 3, zsh and Git. Install Swift for native movie encoding. Blender is needed for an intentional art bake. Put generated output in `Logs/` or `Builds/`, outside imported assets and Unity’s disposable `Temp/`.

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
  -- python3 tools/verify-drywake.py --app "$app" --output "$run/proof" --film &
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

For six matched views use `-drywakeStudy`. Add `-drywakeFilm` in a separate run for parked and moving transitions. Use `-drywakeTour` for the ten seats and its route switches for individual drives. Leave several GB free for long sequences. Encode consecutive PNGs with `swift tools/drywake-film.swift "$run/proof" frame` under the guard. The encoder writes a silent 30 fps H.264 movie. Inspect ordering and missing frames before encoding. [The review builder](../tools/playtest/drywake-review.py) can reuse existing movies, so keep each candidate’s inputs separate.

For intentional geometry changes, add `--bake` to the build command. Set `BLENDER` to the executable if it differs from `/Applications/Blender.app/Contents/MacOS/Blender`. The script runs [geometry.py](../ArtSource/Wasteland/r2/geometry.py) and [unity_bake.py](../ArtSource/Wasteland/r2/unity_bake.py). Inspect `Logs/drywake/art.log` and review the tracked `Art.bytes` change. Recheck the result in the normal player against [the approved plates](design/wasteland/approved/README.md).

### Check render hardware

[The field guide](design/wasteland/field-guide/index.html#tools) separates Blender work from native player capture and encoding. Use the [factory probe](../tools/drywake-render-probe.py) for a device check without loading game art or writing a rendered file. From the repo root, run a guarded background command with the executable and backend for the specific machine. For a PC with one supported NVIDIA device use `OPTIX`. For the Mac use `METAL`. Run one job per physical device. Two host names can reach the same hardware.

```sh
python3 tools/guard-drywake.py --log "$run/probe.log" --timeout 600 --stall 300 -- \
  /Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup -t 4 \
  --python-exit-code 1 --python tools/drywake-render-probe.py -- METAL --quick &
```

Read the final `DRYWAKE_PROBE` record and guard exit. Omit `--quick` for four frames at reference resolution. Keep the first-frame and warm times separate. Compare actual artwork only with matching Blender builds, inputs, cameras and compositor, counting transfer and verification. The probe is a diagnostic. The proposed Swarm GPU scheduler remains future work.

## 6. Documentation

The lead runs `tools/ledger-sync.py` to refresh task metadata, readiness and counts. Inspect the ledger diff, then run `tools/check-docs.py` for spec, dependency and ledger checks. Check changed links, artifact paths and build claims separately. Follow [workflow](04-workflow.md) for local commits and permission to publish.

### Export the illustrated guide

[The source page](design/wasteland/field-guide/index.html) reads a [task snapshot](design/wasteland/field-guide/ledger.js) generated from the active specs and ledger. `python3 tools/drywake-field-guide.py` checks that snapshot. After intentional roadmap changes review the prose and diagrams, run with `--refresh`, then inspect the diff. Use `--output "$run/Field Guide.html"` to embed the images, type licences and cards. Add `--exchange "$run/proof/frame.mp4"` only for the checked Keel-to-Needle film from this candidate. Verify the embedded clip against the original. Keep private builds and films outside the source tree.

Preflight the native toolchain before committing to a player demonstration. Flag a failed license or missing target promptly. Preserve the current working player while resolving it. Record the source revision, check filters and native route with each handoff. Keep raw frames until the movie and delivery copy pass verification. Review cleanup candidates separately from the last working build, local commits and original studies.
