# ADR-0126 — Drywake, a ground game with salvageable voxel assemblies

**Status** — Accepted for the branch experiment, 2026-12-12. This experiment only applies on `task/WLD-001-wasteland-buggies`. The [visual comparison](../design/wasteland/r2/index.html#kits) is the decision surface. The ship guide, vision and runtime contracts are unchanged.

> [ADR-0127](ADR-0127-drywake-playground.md) sets the next slice. Keep the fleet and construction direction. The first drive’s pad objective and temporary boot path are historical.

## Context

Frank wants to explore hard terrain on foot and in vehicles, then climb aboard moving targets. The first smooth body hid what the player could build. Repeating the ship kit at seat height made the next car look like a toy. See [the earlier trial](../design/wasteland/index.html#rigs) and ledger question 504.

## Revision after the second review

Frank clarified “what I meant when i said "give me options" was referring to the voxel/block types”. Keep Keel, Spar, Mantle and Needle as vehicles. The fork is now the construction system for the whole world. Volume I records the earlier alternatives and 6.25 cm samples. [Volume III](../design/wasteland/r2/index.html) supersedes its pack, cargo target and vehicle construction proposals.

## Decision

Start with **Foundry and Trestle on the same grid** in Oxide. Rotate general-purpose cast pieces to fit the nose, shield a wheel or repair the garage. Keep special functions in parts like seats and jets. The garage floor, terrain, structural parts and fittings are all destructible in the design. Pull a part intact or cut through individual cells. Use weathered material, tool marks and recessed details to read a small part up close. Try quieter edges on repeated wall pieces.

Show a 25 cm placement grid. Each half of the horizontal 2 × 1 pack spans two placement cells across. A friend can fit a part on top of either half and on the back of either half. The wearer can drop the load. Use a 26 kg maximum and 1% slower running per kilogram in the illustration. A solo route still works on base thrust.

Make the prize a lift pad. One helps a laden trailer up the climb. Four let a rig skim brine. Borrow the pad from a garage lift between jobs. This gives the first raid a useful reward and a reason to go back. The Breakwater loses the flags. The ladder, chase car and airborne player give it scale. A driver or rider can exit at speed.

## Consequences

Frank approved the shared kit and the first drive on December 12. Cast parts cost weight and resist damage. Trestle saves mass and breaks sooner. Retire the shell kit. Keep the gorge as a separate biome and give the desert a fast line through towering dunes, an arch and a mountain gallery. Expose a new interior surface when either lip of a hole is cut.

## The first playable build

An initial failed Unity licence check led to a standalone JavaScript sketch (ec322bde). Frank asked for Unity once signed in. Freeze the sketch. Flag engine blockers immediately. Future playable work here uses Unity. The HTML book remains a design viewer.

Use a dedicated scene generated for the native Mac player, with a build-only entry switch in Bootstrap. This keeps ship boot, save data, assembly references, Unity settings and the space simulation intact. The scene has its own UI Toolkit document. Reuse Game.Voxel masks, brick colliders, compound assembly and mass moments directly. A local fixed-step driver owns tyre springs, gravity and pilot movement. Its shapes are privately owned query blobs, never published to the ECS world. This keeps space's planar and zero-gravity contracts intact. This experiment does not run the space game's world scheduler, network replication or automatic grid splitting.

Use a smooth surface on sand so tyres can follow dune crests. Keep hard terrain on an editable half-metre grid with finer visual strata, and build vehicles and the garage on a quarter-metre grid. No save format or co-op authority is decided here.
