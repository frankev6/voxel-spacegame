# Drywake concept plates

## Modeling a new idea

Start with the [illustrated modeling standard](../../docs/design/DESIGN-GUIDE.md#modeling-monsters-and-other-subjects). The four newer traders show different ways to shape a creature. Forge shows how to finish the surfaces a player can reach inside it.

**If the shape you need is missing, make the tool for it.** Write a local Python function, combine primitives or emit vertices and faces directly. Keep the design you intended. Share a helper when it saves work on another model.

Start with [tools/pv and feedback on save](PREVIZ.md#short-feedback-loop). Use the [original runner](PREVIZ.md#run-a-shot) for a 768 × 450 image or a matched Metal and Cycles pair. [Studio](r2/studio.py) has ready-made parts. [The drawing helpers](r2/shapes.py) expose transforms, primitives and raw `mesh(verts, faces, color, bevel=0)` in the same scene.

Write the asset once using Python and NumPy. Use [named parts and sockets](PREVIZ.md#send-a-subject-to-unity) to take it to Unity. For size and spacing, [walk around an export](../../docs/08-tools.md#live-unity-walkaround) and edit it with the player open. Local Metal previews and the production mesh bake on Mac work without Blender. The older books below use Blender to reproduce their original plates.

## Volume III

Open the [kit comparison](../../docs/design/wasteland/r2/index.html#kits) to review the shared kit. In the current book, one placement cell is 25 cm. The 50 cm pack sockets are a separate measure. The generated plans describe rectangular clearances per part. The rendering adds surface detail, working gear, glass, braces and scenery. The interactive bench edits seven independent copies of those plans in memory. Both the first-person fitting and the four pack switches use fixed-angle Blender plates.

From the repository root, run the checks and export in the background. The first command rebuilds the browser data and verifies overlap, face connectivity, guard rotation and wall counts. The second embeds 68 JPEGs, scripts, fonts and both OFL notices in `Logs/wld/Drywake-III.html`. The final two examples render previews and the complete set respectively. Run the export again after the full render finishes. The runner uses the same Blender path override as Volume I and a 270-second deadline for each image.

```sh
mkdir -p Logs/wld
python3 ArtSource/Wasteland/r2/layout.py > Logs/wld/layout.log 2>&1 &
python3 ArtSource/Wasteland/r2/portable.py > Logs/wld/export.log 2>&1 &
python3 ArtSource/Wasteland/r2/run.py --draft kit-foundry aim fit > Logs/wld/preview.log 2>&1 &
python3 ArtSource/Wasteland/r2/run.py $(for f in docs/design/wasteland/r2/img/*.jpg; do basename "$f" .jpg; done) > Logs/wld/render.log 2>&1 &
```

Run each example separately so a render and a draft never write to the same log. Use `layout.py` for integer plans, `kits.py` for Foundry, Trestle and mixed builds, `studio.py` for light, finish and hardware, `crew.py` for suits, `reach.py` for the valley and base, and `salvage.py` for the bikes, skiff and hauler.

`fleet.py` holds the specialist plans and weights. `expedition.py` renders the extra hardware and vehicles. `strata.py` builds a solid grid, exposes the cut faces and shades the rock. `desert.py` and `sites.py` stage the road and the two co-op challenges. The Unity player uses the same procedural parts through `ArtSource/Wasteland/r2/geometry.py` and `ArtSource/Wasteland/r2/unity_bake.py`. The terrain in that build is generated separately at runtime.

## Volume I

Open [the field guide](../../docs/design/wasteland/index.html) with its sibling files in place. All images are procedural Blender renders. The wordmark and symbols are inline SVG. Inter and JetBrains Mono are the project's SIL OFL fonts. Nothing here is loaded by Unity.

From the repository root, make a portable copy with embedded images, scripts, fonts and notices in `Logs/wld/Drywake.html`.

```sh
python3 ArtSource/Wasteland/portable.py
```

The render runner uses Blender 5.2 in background mode with CPU Cycles and a 240-second limit per plate. Set `BLENDER` to override the Mac path. Run batches in the background. The draft flag writes smaller previews in `Logs/wld`. For example, the first command makes two drafts. The second reproduces the offline voxel data.

```sh
mkdir -p Logs
python3 ArtSource/Wasteland/plates.py --draft keel board > Logs/wld-drafts.log 2>&1 &
python3 ArtSource/Wasteland/plates.py volumes > Logs/wld-volume.log 2>&1 &
```

Pass the base name of any JPEG in `docs/design/wasteland/img` without the extension to regenerate it. To rerender the complete set from the repository root in zsh or bash, first create `Logs` if needed.

```sh
mkdir -p Logs
python3 ArtSource/Wasteland/plates.py $(for f in docs/design/wasteland/img/*.jpg; do basename "$f" .jpg; done) > Logs/wld-renders.log 2>&1 &
```

- `render.py` owns primitives, materials, cameras, the early cube trial, the crew, modules and plate dispatch.
- `frames.py` groups the three new vehicles by removable assembly. The exploded view moves those groups. `grid.py` only describes the earlier half-metre trial.
- `routes.py` builds the terrain, truck, hideout, motorcycle and first-person studies.
- `volume.py` samples convex pieces before bevels. Each sample stores signed XYZ offset by 128, then assembly and colour indices, one byte each. Later details win overlapping cells. This deliberately approximate volume captures visible material and ownership. Thin features can disappear. It is unsuitable for a Unity blueprint or a mass calculation.
- `fleet.js` contains that generated volume in base64. The browser uses the same parts for assembly and damage, with no fetch or external libraries. Edits last until a reset, model switch or reload.

The story, mass and traversal values are exploration targets. No AI image generator, external images or borrowed game assets were used.
