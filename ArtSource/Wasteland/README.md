# Drywake concept plates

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
