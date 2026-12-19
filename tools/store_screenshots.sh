#!/usr/bin/env bash
# Renders and composes the Glint Motion Asset Store screenshots (dev project only; nothing here ships).
#
#   tools/store_screenshots.sh
#
# 1. Unity (batch mode) renders the recipe scenes at 3x and the Gallery sample at 2x (each frame 1920 x 1080) with
#    Assets/StoreMedia/Editor, on a manual Glint clock stepped 1/60 s per frame, to Recordings/StoreShots (ignored).
# 2. tools/store_screenshots.py sets one frame of each into docs/media/store/0N-*.png with a title, a description and
#    the recipe's code line. The backdrop and fonts come from the Glint FX store-media project (see that script).
# Needs Unity 6000.7.0f1 and uv (for Pillow). Close any Editor that has this project open first.
set -euo pipefail

cd "$(dirname "$0")/.."
UNITY="${UNITY:-/Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app/Contents/MacOS/Unity}"
if [ ! -e Assets/Samples/Gallery ]; then
  mkdir -p Assets/Samples
  ln -s ../../Packages/dev.bruno-fernandes.glint/Samples~/Gallery Assets/Samples/Gallery
fi

mkdir -p artifacts
render() {
  "$UNITY" -batchmode -projectPath "$PWD" \
    -executeMethod BrunoCPF.Glint.StoreMedia.LiteMediaRunner.RenderFromCommandLine \
    -mediaOut Recordings/StoreShots -mediaShots "$1" -mediaScale "$2" -logFile artifacts/store-shots.log
  grep -q "Store media: done" artifacts/store-shots.log || { echo "Render failed; see artifacts/store-shots.log" >&2; exit 1; }
}
render toast,hp-bar-trail,staggered-list,number-counter 3
render gallery 2
uv run -q --with pillow python tools/store_screenshots.py "$@"
