# Working on Drywake

Drywake is a Unity 6.6 voxel driving game. The player is the Diver. The entry scene is [Drywake.unity](Assets/Game/Scenes/Drywake.unity). The spaceship game remains in history. [ADR-0129](docs/decisions/ADR-0129-drywake-main.md) makes the ground game the baseline on main.

## Start a change

1. Read [the handoff](docs/HANDOFF.md) and [documentation map](docs/README.md). Check the actual checkout, branch, HEAD, dirty files and any Editor activity. Keep other workers’ changes intact.
2. Read the numbered guides 00–08, [SPEC-94](docs/specs/SPEC-94-wasteland.md), the relevant dependency decisions and data models, and [the ledger](docs/LEDGER.md). For visuals open [the design guide](docs/design/DESIGN-GUIDE.md) and the approved images themselves. For monsters and other models, follow the [Forge and merchant modeling standard](docs/design/DESIGN-GUIDE.md#modeling-monsters-and-other-subjects). Use it in the brief and during review.
3. Use a ready, claimed task of the right [tier](docs/04-workflow.md#7-task-tiers-which-model-may-take-which-task). Sign as `name (model)`. Add new tasks to the spec and run `tools/ledger-sync.py`. The retained spaceship backlog is historical. Do not pick work from it on the strength of a Ready flag.
4. Start a local `task/<ID>-<slug>` from integrated main. Use [the coordination guide](docs/ORCHESTRATION.md). Frank wants at least two subagents working alongside the lead. Give them distinct responsibilities. The lead owns integration, ledger and the single Editor schedule.
5. Write the acceptance case before coding. Name the starting state, real player action, visible outcome, state assertion and failure case. Record an unresolved technical choice with the simplest compliant default in the spec and ledger. Give Frank 2–4 options, recommendation first, for a genuine owner decision.

## Keep the game playable

- **No bells.**
- Use [the architecture](docs/01-architecture.md) and [conventions](docs/02-conventions.md). Respect one writer, assembly boundaries, stable identities and fixed 60 Hz simulation. No frame delta, system or Unity randomness, or unstable hashes in simulation or saves. Change shared contracts, dependencies, packages and public APIs only under an accepted ADR. Keep the architecture tests meaningful.
- Work in `Assets/Game/App/Drywake/`, the relevant shared module, or its corresponding test assembly. Keep the scene, Editor and native player on the same runtime. Preserve edits, camera, seat authority, recovery, collision and damage. Check the actual prefab or bake, shader, packed player and controls when applicable.
- Use original work and approved sources. No copyrighted third-party art. Fonts must be SIL OFL 1.1. Each AI-generated asset requires Frank’s specific prior approval. Include Unity metadata and use Git LFS.
- Keep local commits scoped as `<ID>: <summary>`. **Every public push requires explicit authorization.** Never force a promotion, overwrite an unrelated checkout or discard another worker’s files.

## Prove the result

- Run every Unity compile, test, build and long player run in the background with logs, a deadline, stall and error detection and cleanup. [Tools and commands](docs/08-tools.md) give the guard invocation. **Freeze C# for everyone sharing the checkout while the Editor compiles, tests or builds.** Wait for actual exit and lock release before resuming source edits. Do independent work meanwhile.
- Use [the verification policy](docs/05-testing.md) and [playable checks](docs/QA-PLAYGROUND.md). Compile cleanly, run focused functional tests, exercise adjacent systems at integration, inspect the exact packaged build, and keep a reproducible result. Performance budgets are advisory under ADR-0042. Limit initial tuning to two passes across handoffs.
- For concept modeling use [local feedback on save](ArtSource/Wasteland/PREVIZ.md#short-feedback-loop). Review a compact sheet early and a full frame for detail. Add missing helpers freely. Use Python and NumPy with Metal on Mac. For [Unity transfer](ArtSource/Wasteland/PREVIZ.md#send-a-subject-to-unity) name parts, pivots and sockets in that same source, use the [live player](docs/08-tools.md#live-unity-walkaround) for static scale checks and [disposable Unity trials](docs/08-tools.md#disposable-unity-trials) to test a study before promotion. Run `tools/pv … --unity` to export a selected model. Keep scratch output in Logs. Blender is optional for archived scenes and specialty shots.
- Keep routine proof with the worker. Show one to three inspected stills for a meaningful visual change. Use a short clip when timing, motion or interaction is the change. Group related mechanics in one take. Exercise ordinary controls and identify scripted inputs, cuts, staging and limitations. Keep a playable build for gameplay milestones. See [review budgets](docs/08-tools.md#preview-budgets).
- Publish every private HTML review through [review_pages](docs/08-tools.md#comments-on-private-html) with Shift-click notes. Keep credentials, notes and private copies out of Git. Preserve Playground content as test fixtures. Frank is revising the future scope and loop.
- Keep [the ledger](docs/LEDGER.md) current with owner decisions, log, evidence and the implementation hash. Update the handoff, proof record and affected specs. Run `tools/check-docs.py` and `git diff --check`. Report what was tested, where to play, what remains unverified and whether anything was published.
