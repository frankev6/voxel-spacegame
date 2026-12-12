#!/bin/zsh
# WLD-001. Generate the Blender mesh library, then build the dedicated Mac player.
. "$(dirname "$0")/_env.sh"
if [[ "$GAME_UNITY_TOOL_LOCK_ROOT" != "${PROJECT_ROOT:A}" ]]; then
  exec python3 "$TOOLS_DIR/unity_tool_lock.py" "$PROJECT_ROOT" -- "$TOOLS_DIR/build-drywake.sh" "$@"
fi
if editor_open; then echo "Close the Editor for this checkout before a batch build."; exit 1; fi
set -e
mkdir -p Logs/drywake Builds/Unity/Stage
if [[ "${1:-}" != "--reuse-art" || ! -f Logs/drywake/art.bin || ! -f Logs/drywake/art.json ]]; then
  "${BLENDER:-/Applications/Blender.app/Contents/MacOS/Blender}" -b --factory-startup --python-exit-code 1 \
    --python tools/drywake/geometry.py -- "$PWD/Logs/drywake/art.bin" > Logs/drywake/art.log
fi
python3 ArtSource/Wasteland/r2/unity_bake.py Logs/drywake/art.bin Assets/DrywakeBake/Art.bytes
log="$OUT_DIR/build-drywake.log"
"$(unity_editor)" -batchmode -nographics -quit -projectPath "$PROJECT_ROOT" -logFile "$log" \
  -buildTarget OSXUniversal -executeMethod Game.Editor.Build.DrywakeBuild.BuildMac >/dev/null 2>&1 || {
    grep -E '(error CS[0-9]+|[Ee]xception:|Shader error|Error building)' "$log" | head -25
    echo "Build failed. See $log"
    exit 1
  }
test -f Builds/Unity/Stage/Drywake.app/Contents/Info.plist
test -f Assets/Game/App/Resources/GameRoot.prefab
if grep -q 'Assets/Game/Audio/Sfx/repair_weld.wav' "$log"; then
  echo "Unexpected ship audio in Drywake. See $log"; exit 1
fi
# Keep the last good player available until the replacement has built.
if pgrep -f -x "$PWD/Builds/Unity/Drywake.app/Contents/MacOS/Drywake( .*)?" >/dev/null; then
  destination=$(mktemp -d Builds/Unity/playtest.XXXXXXXX)
  mv Builds/Unity/Stage/Drywake.app "$destination/"
  echo "Drywake is running. New build at $PWD/$destination/Drywake.app"
  exit 0
fi
if [[ -d Builds/Unity/Drywake.app ]]; then
  previous=$(mktemp -d Builds/Unity/previous.XXXXXXXX)
  mv Builds/Unity/Drywake.app "$previous/"
fi
mv Builds/Unity/Stage/Drywake.app Builds/Unity/
echo "Unity build ready at $PWD/Builds/Unity/Drywake.app"
