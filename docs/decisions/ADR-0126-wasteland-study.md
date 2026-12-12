# ADR-0126 — Drywake, a ground game with salvageable voxel assemblies

**Status** — Proposed, 2026-12-12. This experiment only applies on `task/WLD-001-wasteland-buggies`. The [visual comparison](../design/wasteland/index.html#rigs) is the decision surface. The ship guide, vision and runtime contracts are unchanged.

## Context

Frank wants to explore hard terrain on foot and in vehicles, then climb aboard moving targets. The first smooth body hid what the player could build. Repeating the ship kit at seat height made the next car look like a toy. See [the earlier trial](../design/wasteland/index.html#rigs) and ledger question 504.

## Decision proposed

Start with **Keel**. A person places a recognisable salvage part, such as a shaped wing or a seat. It occupies many damageable cells. Aim at the mount to unbolt the whole part. Break through a small region to lose just that material. Show mount faces and clearances in first person. Keep assembly seams visible in the finished vehicle and fine cells visible at cuts. The look book samples a 6.25 cm lattice for comparison. That is a study resolution, with no change to the half-metre ship grid.

Let the player notice an unreachable place before offering a job. Steal a matched pair of jets from the Breakwater to cross the gap, then lower a ramp for other vehicles. Keep the board as a place to share discoveries. Keep the tow, the alarm and physical extraction. The pilot can always leave a rolling vehicle. A friend fits the horizontal 2×1 pack, and the wearer can shed the load. Solo routes work on base thrust.

## Consequences

Try one moving transfer before a world conversion. Prove seat release, inherited momentum, a moving landing surface, a simultaneous edit and loss of a load-bearing part in co-op. The browser can remove, chip and restore sampled cells. It cannot establish suspension feel, collision quality, survival of detached islands, a production grid size or multiplayer authority. Revisit architecture and save contracts separately if the prototype needs them.

## Alternatives

**Spar** exposes the entire frame. It rewards builders and increases the number of decisions before driving. **Mantle** favours swappable armour and heavy recovery work. It hides some failures from the driver. Both remain viable, including as other crews' vehicles. No direction has been approved for production.
