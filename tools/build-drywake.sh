#!/bin/zsh
# Use the tracked DW02 library unless the author explicitly requests a rebake.
. "$(dirname "$0")/_env.sh"
if [[ "$GAME_UNITY_TOOL_LOCK_ROOT" != "${PROJECT_ROOT:A}" ]]; then
  exec python3 "$TOOLS_DIR/unity_tool_lock.py" "$PROJECT_ROOT" -- "$TOOLS_DIR/build-drywake.sh" "$@"
fi
if editor_open; then echo "Close the Editor for this checkout before a batch build."; exit 1; fi
set -e
mkdir -p Logs/drywake Builds/Unity/Stage
if [[ "${1:-}" == "--bake" ]]; then
  python3 ArtSource/Wasteland/r2/geometry.py -- "$PWD/Logs/drywake/art.bin" > Logs/drywake/art.log
  python3 ArtSource/Wasteland/r2/unity_bake.py Logs/drywake/art.bin Assets/Game/App/Drywake/Art.bytes
elif [[ ! -s Assets/Game/App/Drywake/Art.bytes ]] || grep -aq '^version https://git-lfs.github.com/spec/' Assets/Game/App/Drywake/Art.bytes; then
  echo "Missing Drywake Art.bytes. Restore the tracked library with git lfs pull."
  exit 1
fi
method=BuildMac
stage=Stage
if [[ "${1:-}" == "--walk" ]]; then
  method=BuildWalk
  stage=Walk
  if pgrep -f -x "$PWD/Builds/Unity/Walk/Drywake.app/Contents/MacOS/Drywake( .*)?" >/dev/null; then
    echo "Quit the walkaround player before rebuilding it."; exit 1
  fi
fi
log="$OUT_DIR/build-drywake.log"
"$(unity_editor)" -batchmode -nographics -quit -projectPath "$PROJECT_ROOT" -logFile "$log" \
  -buildTarget OSXUniversal -executeMethod Game.Editor.Build.DrywakeBuild.$method >/dev/null 2>&1 || {
    grep -E '(error CS[0-9]+|[Ee]xception:|Shader error|Error building)' "$log" | head -25
    echo "Build failed. See $log"
    exit 1
  }
test -f "Builds/Unity/$stage/Drywake.app/Contents/Info.plist"
test -s Logs/wld/packed-assets.txt
# Unity may report a successful build with a missing Metal variant.
if grep -q 'Shader error in ' "$log"; then
  grep 'Shader error in ' "$log" | head -25
  echo "Shader compilation failed. Keeping the previous player. See $log"
  exit 1
fi
if grep -q 'Assets/Game/Audio/Sfx/repair_weld.wav' "$log"; then
  echo "Unexpected ship audio in Drywake. See $log"; exit 1
fi
if [[ "$stage" == Walk ]]; then
  echo "Walkaround ready at $PWD/Builds/Unity/Walk/Drywake.app"
  exit 0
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
