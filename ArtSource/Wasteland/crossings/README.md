# Three journeys in Drywake

Open [the interactive field guide](../../../docs/design/wasteland/crossings/index.html) locally. Follow the arrows, select a stop on the profile or click an image to enlarge it. Listen plays an original Web Audio sketch. The drawings and profiles are concepts. The three staged views at each site illustrate the discovery sequence, with independent cameras and lighting. They provide no evidence of traversability in Unity.

From the checkout root run Blender 5.2 in the background, with a fresh log per render. Substitute the local Blender executable. Choose street, harbour or choir and one or more of 1, 2 and 3.

```sh
mkdir -p Logs/wld/exp
python3 tools/guard-drywake.py --log Logs/wld/exp/choir.log --timeout 460 -- \
  blender -b --factory-startup --python-exit-code 1 -P ArtSource/Wasteland/crossings/render_places.py -- choir 1 2 3 &
```

The scenes use the existing procedural crew, kits, rock solver, enamel and ink compositor helpers. Light and haze distances are adapted for much longer views. Outputs are 1152 × 648 JPEGs in the guide folder. No new imported art or fonts.
