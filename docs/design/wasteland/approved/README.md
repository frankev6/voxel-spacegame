# Drywake · Approved art direction

Frank selected **Ink & Iron by day, a warm sunset, and Midnight Run Ink at night** on 12 December 2026. The six original Blender frames below are the visual targets for the playable Unity game. The player, vehicles and their paint must remain recognisable throughout the cycle.

[Watch the transition](Keel-Sunset.mp4) · [Open the Blender source](../../../../ArtSource/Wasteland/treatments/study.py) · [Unity acceptance in SPEC-94](../../../specs/SPEC-94-wasteland.md#54-the-environment-must-feel-finished-at-walking-speed-and-at-full-throttle)

| Light | Keel and Diver | Moving transfer | Editable Cycles scenes | Camera, lamps, colours and render settings |
|---|---|---|---|---|
| Ink & Iron | [Day](enamel.png) | [Day chase](enamel-chase.png) | [Day](../../../../ArtSource/Wasteland/treatments/scenes/enamel.blend) · [Chase](../../../../ArtSource/Wasteland/treatments/scenes/enamel-chase.blend) | [Day](settings/enamel.json) · [Chase](settings/enamel-chase.json) |
| Sunset | [Dusk](sundown.png) | [Dusk chase](sundown-chase.png) | [Dusk](../../../../ArtSource/Wasteland/treatments/scenes/sundown.blend) · [Chase](../../../../ArtSource/Wasteland/treatments/scenes/sundown-chase.blend) | [Dusk](settings/sundown.json) · [Chase](settings/sundown-chase.json) |
| Midnight Run Ink | [Night](midnight.png) | [Night chase](midnight-chase.png) | [Night](../../../../ArtSource/Wasteland/treatments/scenes/midnight.blend) · [Chase](../../../../ArtSource/Wasteland/treatments/scenes/midnight-chase.blend) | [Night](settings/midnight.json) · [Chase](settings/midnight-chase.json) |

![The Keel under a warm sun](enamel.png)

![The sun dropping behind the sandstone arch](sundown.png)

![The same Keel and Diver under moonlight](midnight.png)

## Reproduce the reference

Open any scene in Blender 5.2.2 LTS and render with F12. The geometry, materials, lights, world, modifiers, active camera, render passes and compositor are in the file. Everything is procedural. The meshes are batched by pigment and bevel for rendering. For the editable kit, the articulated Diver or individual fittings, use the source generators.

Each still uses Cycles at 2048 × 1200, 24 samples, three bounces and denoising. The day and sunset plates use Khronos PBR Neutral with exposure −0.22. The night plates use Standard at 0. Gamma is 1. Leave compositing on. The numeric light values are Blender units. Match the image after Unity exposure and tone mapping.

From the repository root, run one command at a time in the background. Output defaults to Logs/wld/treatments. Use the installed Blender executable in place of blender if needed.

```sh
mkdir -p Logs/wld
study=ArtSource/Wasteland/treatments/study.py
blender -b --factory-startup --python-exit-code 1 -P "$study" -- enamel > Logs/wld/day.log 2>&1 &
blender -b --factory-startup --python-exit-code 1 -P "$study" -- sundown --chase > Logs/wld/dusk.log 2>&1 &
blender -b --factory-startup --python-exit-code 1 -P "$study" -- midnight --save-scene > Logs/wld/night-scene.log 2>&1 &
blender -b --factory-startup --python-exit-code 1 -P "$study" -- cycle > Logs/wld/cycle.log 2>&1 &
```

Use any of the three names with either camera. Omit `--chase` for the parked shot. Omit `--save-scene` to render a PNG. Add `--draft` to render a preview. The `cycle` mode renders 49 separate 1024 × 600 lighting samples on one set of meshes. The MP4 plays the sequence at eight source frames a second, interpolated to 24 fps with short holds. Its duration is for review. Gameplay timing remains a tuning choice.

## Match these details in Unity

1. **Lock the framing first.** Both cameras use a 36 mm sensor at 2048 × 1200. The parked shot has a 39.8 mm lens and 29.6841° vertical field of view. The chase uses 23.5 mm, 48.3414° vertical and −2.6° roll in Blender. The JSON matrices include the roll. Apply it once. In the current Unity mesh loader positions map from Blender (x, y, z) to (x, z, −y). Transform the camera position, local −Z forward and +Y up through the same basis and align to the actual vehicle. These are comparison cameras. Keep normal gameplay controls and sight lines usable.
2. **Keep one paint job.** The base colours include scarlet `FF4019`, cream marks `FFF0BC`, suit ivory `FFEBBC`, teal trim `4C93A4`, steel `78A3BB`, tyre `303144` and visor lighting `50FFFF`. Use each JSON palette's linear RGB values directly or decode its hex entries once with the source power of 2.2. Palette keys are pigment IDs, sometimes themselves hex strings. Unmapped hex keys pass through. Inspect the actual materials in the blend for final shading, especially the tinted glass. Keep chips, dust and scars attached to moving parts. A world-space noise pattern on a moving wheel will swim.
3. **Keep the build legible.** Preserve the heavy cast guards and gaps through the lighter truss, distinct tread blocks, brushed edges, straps, hardware and working lights. At walking distance check the sleeve scars, visor strip and knee plates. At chase distance check the airborne Diver, road edge and hauler wheels. Voxel rock faces need seams, mineral streaks and broken shelves, including after damage.
4. **Control the ink.** In the depth and normal pass, use wide outlines around solid silhouettes and thin strokes for joints, cables and tread. Fade with depth, suppress marks around small particles and let emissions burn through. Check tyre rotation and moving edges for shimmer. Use faint halftone in shade and the night sky's subtle ordered dither at native resolution. Keep pixelation off.
5. **Change the light.** Day has warm sun, cool steel, blue sky and warm mineral haze. At dusk the shadows lengthen and the sky shifts through apricot and violet. At night preserve the cobalt canyon, cyan rim, scarlet panels, warm lamps and dark tread. The night compositor grades terrain and sky separately from the Diver, vehicles and other hardware. The earlier `noir`, `moon` and `pixels` modes are superseded comparisons.

## Source map

All paths here are relative to [ArtSource/Wasteland](../../../../ArtSource/Wasteland/).

| Read | What it supplies |
|---|---|
| `treatments/study.py`, `pursuit.py` | Both camera setups, deterministic staging, dust, track marks, power lines, Keel, Diver and hauler |
| `treatments/daylight.py` | Shared enamel palette and physical model, three light rigs, paper screen, day and night compositors |
| `treatments/surfaces.py` | `physical` wear and dust, `moonlight` practicals, `indexed_colors` night palette and dither amplitude 0.020 |
| `treatments/graph.py`, `looks.py` | `contours` thresholds, layer masks, mesh treatment, sky, clouds, stars, colour key order |
| `treatments/cycle.py`, `handoff.py` | Sun motion, twilight weights, night grading, light intensities, scene export and settings |
| `render.py`, `r2/studio.py` | Seeded drawing primitives, pigment conversion, base material layers, roughness, metal and bump |
| `r2/kits.py`, `layout.py`, `crew.py`, `salvage.py` | Mixed Foundry/Trestle Keel, quarter-metre plans, pilot, pack, hauler and fittings |
| `r2/strata.py`, `desert.py`, `reach.py` | Rock volume, exposed face construction, mineral shading, terrain and site geometry |

## Verify the game

Use the actual Unity player and gameplay rendering path. Save a HUD-free matched pair for each of the three phases and compare beside the six PNGs. Watch an uninterrupted transition while parked and another in motion. Keep the same loadout, character, wear and damage across phases. Check a second vehicle, the walkable yard, new rock cuts, the tunnel entrance and an extended route. The chase composition is a readability check and adds no mission requirement. If a pass misses, record the visible difference, correct it and capture again. Keep the native evidence separate from these approved originals.
