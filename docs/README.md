# Drywake contributor guide

[Play Drywake](../README.md) · [Windows setup](WINDOWS.md) · [Continue work](HANDOFF.md) · [Worker rules](../AGENTS.md) · [Current spec](specs/SPEC-94-wasteland.md) · [Ledger](LEDGER.md)

Read the numbered guides in order before implementation. The design, architecture, rules and verification requirements are binding. Commands evolve with the tools.

| Guide | Use it to |
|---|---|
| [00 · Vision](00-vision.md) | Decide whether a change belongs in the game |
| [01 · Architecture](01-architecture.md) | Locate the writer and understand the tick, rendering and shared engine |
| [02 · Conventions](02-conventions.md) | Keep changes consistent and deterministic |
| [03 · Glossary](03-glossary.md) | Use the same terminology and units |
| [04 · Workflow](04-workflow.md) | Claim work, handle decisions and finish a change |
| [05 · Testing](05-testing.md) | Choose assertions and deliver playable proof |
| [06 · Performance](06-performance-budgets.md) | Measure integrated play and respect the tuning limit |
| [07 · Implementation traps](07-implementation-traps.md) | Review common failures before integration |
| [08 · Tools](08-tools.md) | Run guarded jobs and capture Unity output |

## Beyond the accepted MVP

**[Authoring and iteration tools](specs/SPEC-82-authoring-tools.md)** · Start with the [four examples](../ArtSource/Wasteland/PREVIZ.md#repeat-the-four-trials). They cover fit, motion, effects and [routes through destructible sites](08-tools.md#cut-a-test-crossing). Future player mechanics remain under review.

Start with [the current mechanics review](design/wasteland/field-guide/index.html). Check the scope changes in [the implementation brief](POST-MVP.md) before adopting an older proposal. The [original checkpoints](ROADMAP.md) and [Expedition drive](QA-EXPEDITION.md) are on hold. Use the Playground manual checks for the current build.

## During implementation

For a scale check in Unity, [walk around one to eight live studies](08-tools.md#live-unity-walkaround). Use the [shared modeling guide](../ArtSource/Wasteland/PREVIZ.md) for Python geometry, quick Metal previews and Unity import. See [the tools guide](08-tools.md#editing-the-model) for timings and the separate production bake.

Use [orchestration](ORCHESTRATION.md) for parallel work, [the roadmap](ROADMAP.md) for scope, [the design guide](design/DESIGN-GUIDE.md) for visual decisions and [the review checklist](QA-REVIEWER-PROMPT.md) for independent verification. [Manual routes](QA-PLAYGROUND.md), [capture switches](../tools/playtest/README.md) and [native evidence](design/wasteland/playground/README.md) form the playable record.

## Where the old project went

[ADR-0129](decisions/ADR-0129-drywake-main.md) promotes the solo ground game. [ADR-0128](decisions/ADR-0128-drywake-composition.md) describes its scene and local ECS world. Shared engine rules and dependency data models still apply where those modules survive. Older ship designs, gates, product tasks, demos and QA registers explain history. To recover the former product guides use `git show a7e3b4a4:docs/HANDOFF.md` and the same revision for any other path. Keep the original worktree intact.
