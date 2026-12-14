# 05 — Drywake testing and acceptance

Binding for Drywake under [ADR-0129](decisions/ADR-0129-drywake-main.md). Functional correctness and safety must pass. Use [ADR-0070](decisions/ADR-0070-focused-validation.md) for focused validation and [ADR-0042](decisions/ADR-0042-advisory-performance-targets.md) for advisory performance. [SPEC-94 §11](specs/SPEC-94-wasteland.md#11-references-and-final-playtest) describes the playable acceptance drive.

## 1. Choose a check

The lead freezes C# across the team, then runs each Unity command separately under the [background guard](08-tools.md#2-running-background-jobs). Compile once per compatible batch. Use the smallest selection that covers the changed behavior. Run broad regression at integrated checkpoints.

| Change | Starting point | Check in the player |
|---|---|---|
| Workshop, fitting or recovery | `tools/test.sh editmode DrywakePreviewTests`, `DrywakeWorkshopTests` or `DrywakeRepairTests` as needed | `-drywakePreview` and normal mouse fit, pull, rotate, patch and repair |
| Driver input, seats or HUD | `tools/test.sh playmode DrywakeBootTests` | Uncut exchange, both cameras, exit and reboard |
| Handling or parking | `tools/test.sh editmode DrywakeHandlingTests` or `DrywakeParkingTests` | Reverse turn, airborne Vandal, stopped and rolling exits |
| Terrain or contact effects | `tools/test.sh editmode DrywakeRouteTests` or `DrywakeFloodlineTests` | Affected drive in both directions, cut, newly exposed edge, shadow and wake |
| Lake, underwater lighting or swimming | `tools/test.sh editmode DrywakeLakeTests` and `DrywakeFloodlineTests` | [Slipway to cave](../tools/playtest/README.md#sounding-lake), drive ashore, inspect distant ink above and below water |
| Release or cross-system integration | `tools/compile.sh`, `tools/test.sh editmode`, `tools/test.sh playmode` | Mac build, packed asset audit and native runs in §3 |
| Shared geometry and import | [Python, Metal and Unity reimport checks](../ArtSource/Wasteland/PREVIZ.md#regression-checks) | Check the actual model, pivots, empty mounts and material in Unity. For shipped changes check collision, breakage and interaction separately. |
| Documentation or tooling | `tools/check-docs.py`, relevant Python checks and link review | Verify commands and evidence against the stated revision |

Names in the table are example filters. Supply one per invocation. `tools/test.sh editmode Drywake` selects Drywake by name and omits shared tests. Both default modes exclude `Performance` and `LongRunning`. Check exit status and the cases in `Logs/test-results/<mode>.xml`. Failed, missing, stale or empty results cannot count as a pass. Count skips separately and verify the expected cases ran. Copy the XML before another run of that mode.

## 2. Fixtures

- Place logic and fixed-step fixtures in [EditMode/App](../Assets/Game/Tests/EditMode/App/) and runtime input and scene checks in [PlayMode/App](../Assets/Game/Tests/PlayMode/App/). Shared subsystem tests mirror their module. Use [Common](../Assets/Game/Tests/Common/) for the ECS test world and performance helpers.
- Write the spec-listed checks, one functional test per owner-requested feature and any explicit review requests. Cover meaningful failure paths, especially when controls, seat ownership, destruction or recovery interact. Reproduce observed failures at the narrowest appropriate level.
- For gameplay, step bounded 60 Hz ticks with real fittings and production queries. Shorten incidental travel or setup and stop once the outcome is known. Preserve balance, assertions and the required scenario. Isolate a routine fixture approaching three minutes before repeating it.
- Check repeatability under identical inputs, retained grid and seat identities, and correct invalidation on edits where applicable. Dispose native data and worlds even on failure. Use Burst safety checks and leak detection for affected jobs.
- `tools/test.sh editmode DrywakeHandlingMeasurements` records `Logs/wld/handling.tsv` for all eleven stock rides. Compare like trials and control sequences. The handling fixtures assert behavior, while the table measures it.

## 3. Release evidence

For [authoring trials](08-tools.md#disposable-unity-trials), label the staged setup, scripted controls, deliberate damage and what the camera omits. Match the sheet and recording to the same run folder. Use the native simulation for contact and the local replay for rig alignment.

For the [crossing](08-tools.md#cut-a-test-crossing) check both ceiling heights. A sampled clearance is an estimate. Check native support, closure on both cuts, the detour and both return legs using `site-result.json`. A timeout or missing leg never passes. [Grouped runs](../ArtSource/Wasteland/PREVIZ.md#repeat-the-four-trials) must also pass as individual trials. Compare the same revisions, sheets, trajectories and sound targets. Verify all staged directories and metadata disappear before testing the stock player.

For gameplay changes verify the behavior in the native player through ordinary input, simulation and rendering. Pair the relevant observation with a state assertion or recorded outcome. Identify staged setups and camera work. Keep automated results and human judgments separate. Choose the rows relevant to the change. Cover the full set for a playground release.

**Separate verification from delivery.** Keep routine tests, traces and diagnostic recordings with the worker. A minor fix can finish with a concise result. Show one to three stills for a new vehicle, location or material. Use a short continuous clip for a meaningful mechanic when timing or transitions matter. One run can prove several related changes. Reuse frames from that run. Preserve longer footage only where continuity is itself under test or Frank asks for it. Use [preview budgets](08-tools.md#preview-budgets) and keep working during captures.

Build the candidate and run the [asset audit and player proof](08-tools.md#4-build-and-prove-the-mac-player). Record the source revision, actual app path, machine, input device, commands, logs, result files, test scope and known defects. Keep the previous verified player until replacement checks finish.

| Evidence | What to establish |
|---|---|
| `verify-drywake.py` for stills, add `--film` for timing | Start on foot in the Switchyard, reach Keel, drive, exit and reach Needle in one continuous shot. Keep the separately staged takeoff, tunnel and before/after rock cut distinct from the transfer. Compare the same landing from driver and chase views. |
| Tour and scripted drives | Verify the ten real seats and body IDs, the selected routes and recorded outcomes. Identify staged starts, scripted inputs and cuts. Inspect motion around transitions, crests, contacts and dismounts. |
| Workshop | Check the selected mesh, snapped rotation, valid and blocked states. Compare fitted, broken and repaired views of the same socket. Verify by hand that deliberately removed parts stay off. |
| `-drywakeWardens`, `DrywakeWardenTests` and `DrywakeWardenInputTests` | Check the ordinary driver controls, visible response, defeat and reset. Confirm free play and the safe yard remain available. |
| Lighting and motion | Compare both compositions for day, dusk and night with the [six approved originals](design/wasteland/approved/README.md). Watch parked and moving transitions. Inspect the same finish in the hall, at a fresh cut and coming out of the bore. Record remaining differences. |
| `-drywakeExpeditions` | Check the [three inland sea routes](QA-PLAYGROUND.md#inland-sea) and [film](design/wasteland/crossings/README.md). Match the cut, street support, intake and call to the TSV. Listen in ordinary play. |
| Human playtest | Verify normal input, then observe a fresh player without briefing. Record choices, misses, comfort, handling, speed and what they repeat. Keep these observations separate from scripts, stills and edited reels. |

Use the [capture guide](../tools/playtest/README.md) for exact flags and the [playground record](design/wasteland/playground/README.md) for previous results. Track outstanding manual and visual checks explicitly. A `PASS` applies to the assertions in that run.

### Evidence to leave for the next worker

Copy this short record into the ledger log or link to it from there. Keep the files together for the build you actually tested. Store durable review media under `docs/design/wasteland/playground/` or the relevant field guide such as `crossings/` with LFS and keep raw runs outside the Unity import tree.

| Field | Include |
|---|---|
| Candidate | Source hash, dirty paths if any, platform, Editor revision, app path |
| Reproduction | Original input sequence, camera and weather, setup, staging and any skipped travel |
| Checks | Commands, exit status, named test filters, fresh XML counts including skips, log and outcome files |
| Evidence | Tested build and state changes at the same ticks. Include relevant stills or timestamps when needed, with the baseline for a comparison. |
| Assessment | Visible improvement, outstanding defect, remaining human checks and who made each decision |

## 4. Definition of Done (every task)

- [ ] Functional acceptance criteria are checked. Required tests and relevant existing regressions pass. The compatible code batch compiles with zero errors and no new `Game.*` warnings.
- [ ] Applicable native or manual checks are recorded. Outstanding acceptance work stays visible in [the ledger](LEDGER.md).
- [ ] Review against [conventions](02-conventions.md) and [implementation traps](07-implementation-traps.md) is complete. Update affected documentation and verify the links and commands.
- [ ] Record relevant performance evidence, unavailable measurements, misses and pass count. Performance and soak runs are opt-in. Keep actual numbers, thresholds and failures. For mixed checks, correctness still gates acceptance.
- [ ] The integrated commit, exact results, `spec-required: N, extra: M` and follow-ups are in the ledger. Close the task when the requirements above hold.

Performance alone never blocks completion. Allow at most two initial optimization passes per feature across all workers and handoffs. Each needs a measured problem, hypothesis and keep/revert decision. Measurement troubleshooting counts. Record `performance deferred` for remaining work. Revisit only for an integrated bottleneck or explicit owner request.

## 5. Old-prototype regression scenarios

Historical references to this section concern the separate game. Drywake acceptance follows §3 and SPEC-94. [ADR-0128](decisions/ADR-0128-drywake-composition.md) describes the retained shared fixtures and the ground composition.
