# 04 — Drywake workflow

Binding for Drywake on `main` under [ADR-0129](decisions/ADR-0129-drywake-main.md). [ADR-0127](decisions/ADR-0127-drywake-playground.md) sets scope and staffing. [ADR-0128](decisions/ADR-0128-drywake-composition.md) sets scene, lifetime and ownership. Keep the playable solo valley and shared engine contracts intact.

## 1. Before you write code

1. Start with [HANDOFF](HANDOFF.md), [AGENTS](../AGENTS.md) and the [documentation index](README.md). Check the current checkout, branch, commit and local changes against the handoff. Read [SPEC-94](specs/SPEC-94-wasteland.md) and the relevant decisions and data models for dependencies.
2. Select a current Drywake `todo` row with `Ready` set to `yes` in [LEDGER](LEDGER.md). Check the dependencies and tier (§7). The milestone label describes compatibility with existing work. Scope comes from the active Drywake request.
3. The lead claims the row before work starts. Set `in-progress`, `Owner` to `name (model)` and `Updated` to today. Coordinate the lead and two or more subagents using [ORCHESTRATION](ORCHESTRATION.md). Assign one writer to each file.
4. Start a local `task/<ID>-<slug>` branch from the current local `main`. Agree on the observable outcome, checks and shared interfaces. Respect any active Editor freeze.

## 2. While working

- Keep changes within the claimed scope. For a [post-MVP task](POST-MVP.md), also read its domain spec and the live prerequisite decisions before claiming. For new work add the next free task ID, dependencies, tier, files, acceptance and tests in the spec. Have the lead run `tools/ledger-sync.py` and inspect the diff.
- Resolve an ambiguity with the [architecture](01-architecture.md), [conventions](02-conventions.md), [glossary](03-glossary.md) and spec defaults. Otherwise record the simplest compliant default in both the spec and ledger open questions and continue. For an actual owner preference, give 2–4 options with trade-offs, recommendation first.
- Accepted ADRs take precedence over architecture, then the spec. Log conflicts. Follow §5 for a contract change and continue independent work while it is considered.
- Keep gameplay deterministic and fixed at 60 Hz. Maintain one writer, stable identities, explicit disposal and correct support invalidation. Review any affected ECS groups, job dependencies, module references, mutable static resets, hot allocations and log output against [implementation traps](07-implementation-traps.md). Give each TODO a task ID.
- Compare visual work in the normal player using [the approved references](design/wasteland/approved/README.md). Use original or procedural assets and SIL OFL 1.1 fonts. Respect Frank’s restrictions on copyrighted and AI-generated assets.

## 3. Finishing

1. Review changes against the request and acceptance criteria. Follow the [Editor freeze](ORCHESTRATION.md#one-editor-channel) and [Definition of Done](05-testing.md#4-definition-of-done-every-task). Report changed files, tests, known defects and evidence to the lead.
2. Commit scoped paths locally as `<ID>: <summary>`. Include new Unity `.meta` files. AI workers add the appropriate `Co-Authored-By` trailer. The lead verifies the candidate and integrates the task into local `main`. Each push needs Frank’s explicit authorization. The approval for the initial promotion does not cover later pushes.
3. The lead updates the task row and log with the integrated hash, exact checks and results, `spec-required: N, extra: M`, measurements and follow-ups. Record any performance deferral per §4 of [testing](05-testing.md). Sync the ledger after status changes and run `tools/check-docs.py`. Update [HANDOFF](HANDOFF.md) with the playable build, open checks and next work.

## 4. Statuses

| Status | Meaning |
|---|---|
| `todo` | Unclaimed. Check readiness and dependencies. |
| `in-progress` | Claimed and being implemented or integrated. |
| `blocked` | A dependency, decision or ADR prevents progress. Name it in Notes. |
| `review` | Delivery awaits an explicit owner check or outstanding acceptance criterion. |
| `done` | Integrated locally with functional acceptance met and evidence recorded. |
| `dropped` | Retired by the owner or an ADR. Preserve the row. |

## 5. Decisions and ADRs

Propose changes to binding rules, public APIs, shared types, assembly boundaries, packages or writer ownership in an [ADR](decisions/ADR-0000-template.md). Implement a contract change only after acceptance by the owner or tech lead. Link and update the affected spec in the same change. Record owner decisions accurately in the ledger.

## 6. Owner gates

For a `GATE` task record the approval, date and scope in the spec and ledger before closing it. Scope changes need the owner. Keep explicit human playtest and visual decisions visible even after automated checks pass.

## 7. Task tiers (which model may take which task)

- **Frontier** (`frontier`) requires a senior engineer or frontier model at its highest reasoning setting (GPT Astra or Claude Opus class). Use this tier for foundations, job or memory safety, silent-corruption risks, budgeted hot paths, ordered cross-system flows, design decisions and measurement design. Examples include voxel connectivity, authority, serialization and physics integration. Use frontier if uncertain.
- **Standard** (`standard`) permits GPT Sol or Claude Sonnet class and above for well-specified work such as implementing an exact field map or a fixture for defined behavior. A standard worker cannot claim a frontier task. If the scope crosses that line, mark it `blocked`, record `needs-frontier: <reason>` and add an open question. Only the owner or lead changes a tier, with a reason in the spec.

## 8. System reviews

[ADR-0019](decisions/ADR-0019-system-reviews-instead-of-per-task-reviews.md) places independent review at the system level. Dependents may start once their prerequisites are done. Before the milestone gate, a frontier reviewer who did not author the work checks decisions, data model, edge cases, cross-system ordering, integrated scenarios, determinism, allocations, applicable job and leak safety and recorded performance. Record `system-review: name (model)`, scope, findings and follow-ups in the ledger. Keep numerical targets advisory under [ADR-0042](decisions/ADR-0042-advisory-performance-targets.md).
