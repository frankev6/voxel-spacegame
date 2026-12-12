# Drywake playtests

Open the WLD checkout in Unity and press Play, or run the Mac app made by `tools/build-drywake.sh`. Build from a closed project in the background. Let any running Editor tests and builds finish before changing C#.

* `tools/playtest/rc.sh` recompiles in the open Editor. `tools/playtest/g.sh editor_status` sends a built-in command. `tools/playtest/shot.sh yard` saves the Game view under Logs/playtest.
* `python3 tools/verify-drywake.py --output Logs/wld/drive` exercises a continuous walk to Keel, exit and transfer to Needle. The separate regression resets Keel onto the jump approach and checks the bore and rock cut.
* Add `--film` with a fresh output path to record an uncut transfer. On macOS run `swift tools/drywake-film.swift Logs/wld/drive frame` to encode the captured PNGs.
* Launch the player executable with `-drywakeStudy "$PWD/Logs/wld/lighting" -screen-fullscreen 0 -screen-width 2048 -screen-height 1200` for the six comparison views. Adding `-drywakeFilm` instead records a continuous cycle for the parked and moving cameras. Encode the two sequences with the same Swift tool using prefixes `park` and `drive`.

The ship commands and old co-op scenarios required the retired ship composition. The shared ECS, transport and replica fixtures still run through `tools/test.sh`. See [SPEC-94](../../docs/specs/SPEC-94-wasteland.md) for manual checks.
