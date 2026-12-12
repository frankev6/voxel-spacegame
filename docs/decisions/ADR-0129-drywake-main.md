# ADR-0129 — Drywake becomes the game on main

Accepted 2026-12-12 under Frank’s direction to promote the ground game and make its QA process repeatable.

[ADR-0127](ADR-0127-drywake-playground.md) and [ADR-0128](ADR-0128-drywake-composition.md) now apply to main. This supersedes their branch restrictions, the spaceship boot and product roadmap, the old staffing plan and the NOCTURNE art guide. Preserve the history and all still applicable engine contracts. The last published space revision is `a7e3b4a4`. Historical tasks are evidence, not an active queue. The current project starts at [the handoff](../HANDOFF.md) and [SPEC-94](../specs/SPEC-94-wasteland.md).

## Play and evidence

Keep one driver and a free afternoon in the valley. Fit three of the original expedition designs. Give the player a repeatable, optional fight against moving mechanical wardens. Reinterpret the projectile, pulse and Convergence Lance behaviours in the ground simulation. There is no ship runtime, imported sound or new networking contract. The encounter is my default for testing while the heist remains deferred.

A change to play must show what actually happened in the native player. Use the ordinary input, simulation and render path, disclose staged entry and camera work, pair captures with state assertions, and record what still needs a human eye. Follow [the workflow](../04-workflow.md) and [proof policy](../05-testing.md). Frank authorised this promotion and push only. Subsequent pushes still require his word.
