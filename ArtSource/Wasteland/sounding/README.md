# Sounding Lake studies · archive

For new work use the [current modeling standard](../../../docs/design/DESIGN-GUIDE.md#modeling-monsters-and-other-subjects) and [Python recipe](../studies/forge_maw.py). The Blender commands below reproduce earlier options.

These private, original scale studies use the project’s existing studio, Diver and material library. The second view moves closer. The three monster proposals were Shroud, Sounder and Forge. Frank chose Forge. The first [native study](../../../tools/playtest/README.md#sounding-lake) tested three outer shells. Frank wanted changes to the underlying construction. The rejected studies are **Kiln** with a continuous brow and hinged tusks, **Bellows** with a vertical jaw and two breathing chambers, and **Manta** with extended gills and a suspended lower jaw. The approved Diver model stands in for scale. WLD-028 kept the native bite and movement. WLD-041 rebuilt the visible animal. See [Unity integration and export](../../../docs/08-tools.md#shared-models).

From the checkout root on macOS with Blender 5.2, use a new log file for each run.

```sh
mkdir -p Logs/lake
python3 tools/guard-drywake.py --log Logs/lake/creatures.log --timeout 600 --stall 150 -- \
  /Applications/Blender.app/Contents/MacOS/Blender -b -t 6 --python-exit-code 1 \
  -P ArtSource/Wasteland/sounding/reveals.py -- --save-scenes kiln bellows manta kiln2 bellows2 manta2 &
```

Open the JPEGs and editable scenes under `Logs/lake/creature-studies/`. Omit `--save-scenes` for a faster image-only run. The earlier monster round can be reproduced with `shroud forge sounder shroud2 forge2 sounder2`. The script replaces matching filenames. Keep the reveal out of the public previews.
