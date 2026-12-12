# Drywake handoff

**12 December 2026.** Drywake is the game on main under [ADR-0129](decisions/ADR-0129-drywake-main.md). The old space application, its task queues and the earlier Astra handoff are historical. Its last published main revision was `a7e3b4a4`. Keep local topic checkouts intact, including any unrelated performance work. From an existing checkout verify the branch and dirty files before acting.

## Where things stand

- For Daniel and other Windows users, follow [Windows setup](WINDOWS.md). A pull provides Editor Play and **Game → Drywake → Build Windows x64**. Share a verified ZIP separately. WLD-019 tracks the first actual Windows drive. Keep that separate from cross-compilation and Editor tests on the Mac.


- Start in [Drywake.unity](../Assets/Game/Scenes/Drywake.unity) as the Diver above ten machines. The native Apple Silicon checkpoint is Summit VI. Use the [controls](../README.md) and [native run record](design/wasteland/playground/README.md) for the actual evidence and reproduction details. Builds are local. A fresh checkout needs Git LFS and the [documented build](08-tools.md#4-build-and-prove-the-mac-player).
- The single driver, session workshop, support-aware parking and recovery remain intact. Ballast, Kite and Splinter have working fittings. Drive outside, face open ground and tap T for a patrol. The encounter is optional. The three vehicle starts in the film are staged. There is no heist, save progression or multiplayer session.
- [SPEC-94](specs/SPEC-94-wasteland.md) is the active scope. Read the [ledger](LEDGER.md) WLD rows and most recent log before claiming a task. WLD-010 and WLD-012 retain manual and art acceptance. Prior ship milestones do not select the next task.

## Next

Run [the player review](QA-PLAYGROUND.md) with a fresh driver and finish [the six-view comparison](design/wasteland/approved/README.md), including moving and stationary transitions. Record what was observed and where the native image still differs. Keep those decisions separate from automated passes. Track future additions as new tasks.

## Working agreement

Read [AGENTS](../AGENTS.md) and [the index](README.md). The lead coordinates at least two subagents and one Editor schedule. Guard all long jobs, tests and builds in the background. No C# changes during Editor runs. [Testing](05-testing.md) sets the evidence standard. [Tools](08-tools.md) supplies commands and known limits. Present playable builds, short native footage and reproducible checks to Frank. Log significant decisions and keep this page short. Commit locally. Frank’s authorization to publish the transition to main applies only to that release.
