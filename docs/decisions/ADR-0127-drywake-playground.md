# ADR-0127 — Put the fleet in a playable valley before building the heist

**Status** — Accepted scope for the WLD branch, 2026-12-12, per Frank. [SPEC-94](../specs/SPEC-94-wasteland.md) defines the work. No change to main or the spaceship roadmap.

## Context

Salt Road proved that a Keel could jump and a Diver could leave it in Unity. Its single car, straight approach, moving prize and automatic repair put the focus on completing a run. Frank wants to feel the difference between vehicles and explore on his own terms. He also wants the space game removed from the working project.

## Decision

1. The first slice is a solo playground. Start the Diver on foot in a large, destructible Belfry. Put every retained vehicle there, ready to drive. Give each a reason to take a different line through the same terrain. Make the Breakwater a driveable heavy vehicle and optional moving platform. Remove the boarding objective and pad economy from the default experience.
2. Judge handling, character movement, breakage and environment together in the native Unity player. These take precedence over progression, a separate editor, persistence, online sessions and additional content. Keep exploration, the four pack mounts, the two compatible construction kits and the physical seat rule.
3. Retire the ship application on this branch, in measured, reversible batches. Remove its unused source and imported content after the shared dependencies have a working ground path. Preserve the voxel engine, ECS ownership, fixed tick, useful tools, stable identities and replication path. The temporary boot switch and prefab parking in [ADR-0126](ADR-0126-wasteland-study.md) describe a prototype. They are insufficient as the final cleanup.
4. Frank's request for two GPT-6.3 Astra subagents supersedes the spaceship staffing arrangement in ADR-0062 for this experiment. The lead owns the playable integration, repository and Editor. The agents own handling and vehicles, and world and effects respectively. Keep work on the WLD lineage. Only local integration is in scope.

## Consequences

The book and old first drive remain references. Neither proves the new slice. The playable build needs no mission state to unlock any seat. A person can still jump onto a moving truck simply because it looks possible.

This decision records scope and staffing only. It grants no blanket change to public types, package references, assembly rules, the network protocol or the single-writer table. Record specific changes in their own accepted ADR before changing those contracts. No deletion or runtime migration happens in this specification pass.

## Alternatives considered

Building extraction now would reward completing a route before it is fun to repeat. A vehicle selector would conceal entry, parking, scale and handoff problems. Filtering a player build alone leaves the Editor importing the old project. Replacing the engine would discard the grid, damage and replication systems the branch exists to reuse.
