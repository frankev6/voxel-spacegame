# ADR-0125 — The district map: M opens it, the galaxy map moves to comma

**Status:** Accepted (Daniel, 2026-12-01: "Can we make a warframe style map where you can choose to teleport between different playable levels/districts? it should be usable when you click M"; asked how M should share with the galaxy map: "M everywhere, move Galaxy Map"; asked how districts should exist: "Places in the one World"; asked what an empty district shows: "Plain marker only").

## Context
Daniel wants a map of playable places in the style of a star chart: click a node, read who holds it and what kind of place it is, confirm, and arrive there at once. For now most places are empty. Three existing things decided the shape:
- **M opened the galaxy map** (SPEC-03 §4.2, SPEC-61 §5.5), in both the Flight and Menu maps.
- **The game has four scenes** (Boot, MainMenu, World, BlueprintLab; SPEC-01). Every place built so far (the Hollow, Tollhouse Nine, the Rock, Track 01) is built in the one World at its own coordinates in the playground. ADR-0122 keeps the world continuous.
- **The galaxy map's `MapCanvas`** (HUD-016) already draws coloured nodes, lines and labels, with pan, zoom and click to select.

## Decision
1. **A new action, `OpenDistrictMap`, on M** in the Flight and Menu maps (pad: hold Start + D-pad Down). **`OpenGalaxyMap` moves to comma** (pad unchanged: Start + West). `ScreenHotkeyRouter` routes the new action to the screen key `district-map` with the same rules as the other five hotkey screens.
2. **A new screen, `district-map`** (`DistrictMapView`): Screens layer, Menu context, pauses, hides the HUD, not a root; the same flags as `galaxy-map`. It reuses `MapCanvas` and `MapScreenInteraction`. The details column shows the selected district's name, region, four facts (type, built on, held by, lifeform), its blurb and its state; **Teleport** opens a confirm dialog, and confirming closes the map and moves the ship.
3. **Districts are content:** `DistrictDefinition` (prefix `district_`, SPEC-04): display name, region, owner faction, lifeform, kind, host, blurb, map position, world position (km on the flight plane from the playground's origin) and an optional playground goto. `DistrictBuilder` writes them from one table. Any kind of base can sit on any host.
4. **Districts are places in the one World.** No scene per district. The district map is shown everywhere, but **teleport works only in the playground**: `DistrictMapPresenter` (Presentation) teleports through an `IDistrictTravel` that `DevPlayground` binds while it runs. Elsewhere Teleport is disabled with the reason. Teleporting is a dev write through the existing `DevEcs.TeleportRoot` (SPEC-70 §5.4); no new state owner.
5. **Existing places keep their own goto** (the Hollow, Tollhouse Nine, the Rock). **Empty districts** lie 450 km or more from the playground's origin (beyond the Hollow system), at their map position × 2.2 km. Each shows a plain stand-in for its host (rock, hull, platform over a planet, and so on): GameObjects with no colliders and no simulation, placed from double positions before each frame renders, like the Hollow system's bodies (DEV-028).

## Consequences
- The galaxy map's key changes for every player; muscle memory and any docs that say "M for the galaxy map" must follow. The control sheet reads bindings from the asset.
- `Controls.cs` is regenerated from the actions asset.
- Teleport in the campaign would bypass travel (SPEC-32); it stays out of the campaign until a design says otherwise.
- The district map is the place to grow levels from: building a district means replacing its stand-in and setting its goto, with no change to the map.
