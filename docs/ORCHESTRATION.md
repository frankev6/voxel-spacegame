# Drywake team handoff

Use [HANDOFF](HANDOFF.md) for current status, [the ledger](LEDGER.md) for claims and [SPEC-94 §9](specs/SPEC-94-wasteland.md#9-tasks) for responsibilities. [ADR-0129](decisions/ADR-0129-drywake-main.md) applies the [Drywake staffing plan](decisions/ADR-0127-drywake-playground.md) on `main`. Historical assignments are closed.

## Start or resume

For [authoring work](specs/SPEC-82-authoring-tools.md#2-scope), give one worker the study, another the independent diagnostics and the lead the disposable native fixture. Use [grouped trials](../ArtSource/Wasteland/PREVIZ.md#repeat-the-four-trials) to share Editor startup. Use the [task cards](specs/SPEC-82-authoring-tools.md#9-tasks) for ownership and the Editor channel below for all Unity work. Reserve the shared preview entry point for one writer.

The lead works alongside at least two active subagents. Frank selected two GPT-6.3 Astra agents for this work. Assign substantial, independent parts of the current request or distinct verification work. Refresh each assignment as the task changes. Report an actual staffing constraint immediately.

| Owner | Default scope | Coordinate first |
|---|---|---|
| Lead | Shared interfaces, input, seats, camera, HUD, breakage integration, build and test runs, branch and ledger | Changes used by both agents, boot, bake entry points and shared files |
| Vehicles | Drive dynamics, fitted devices, tuning, models, parking and vehicle tests | Contact telemetry, geometry, boarding clearance and mount locations |
| World | Terrain and surfaces, the Switchyard, landmarks, effects, lighting and world tests | Surface queries, support invalidation, pitches and route clearance |

Give each agent the user’s current request, claimed task and acceptance checks, absolute checkout, integrated commit, owned files, other owners, shared interfaces and Editor state. Confirm the branch and worktree before editing. Start separate task branches from the current local `main`. When using a shared checkout by agreement, assign one writer per file and stage only owned paths. Preserve other changes. Only the lead integrates and runs Unity.

## One Editor channel

1. Collect the exact changes and proposed test filters. Combine compatible changes for one compile and focused run. Tell every worker when the freeze begins.
2. **Wait for acknowledgement from all writers.** Pause C# writes across the team, including generators and integration that would change scripts. Hold imported assets and settings in the tested checkout stable. Keep reviewing evidence, preparing docs or inspecting code during the freeze.
3. The lead launches one [guarded background command](08-tools.md#2-running-background-jobs) at a time. Record the command, PID, paths and tested commit. Continue other work. No foreground wait loops or repeated launches. A running Editor on another checkout still requires coordination.
4. Check the guard result, Editor log, selected cases and fresh output. After a timeout or cancellation, verify the batch Editor has exited or the live Editor has finished its request. The shell lock cannot cancel a request already sent to a live Editor.
5. Release the freeze explicitly once all Editor jobs have finished. A standalone player runs from its own build. Keep that build stable and label its captures with the source commit while development continues.

## Share one review run

The lead chooses one case that exercises the integrated work. Record a state trace and pick up to three views. Add a short clip when the change depends on timing or transitions. Workers retain focused checks and report faults immediately. Avoid separate films for each worker or fixture. Keep Unity builds, tests and captures local. For ideation give each author a [local watch and review sheet](../ArtSource/Wasteland/PREVIZ.md#feedback-on-save) so they can correct the first silhouette themselves. Use the same local renderer for the finished concept. Keep Swarm out of this workflow. Every private HTML review gets the [shared comment controls](08-tools.md#comments-on-private-html).

## Handoff

Each worker reports the changed paths, local commit or uncommitted scope, interface changes, test names, checks actually run, evidence paths, remaining concerns and freeze state. Report engine blockers as soon as they appear. The lead checks the combined behavior against the request, reconciles overlaps, runs [the relevant checks](05-testing.md) and updates the ledger and handoff. A delivery awaiting integration still needs validation. If a job is in flight, leave the PID, log, deadline, freeze state and next decision for whoever resumes.
