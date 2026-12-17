#!/usr/bin/env bash
# Renders the README GIFs for the recipes (dev project only; nothing here ships in the package).
#
#   tools/readme_gifs.sh [shot,shot,...|all]   default: toast
#
# Unity (batch mode) runs Assets/StoreMedia/Editor/LiteMediaRunner.cs: each shot in LiteShots.cs builds a plain-USS
# scene, runs the recipe's own code on a manual Glint clock stepped 1/60 s per frame, and writes 2x PNG frames to
# Recordings/ReadmeGifs (ignored by git). ffmpeg then makes a looping 640 x 360, 30 fps GIF per shot in docs/media
# with a palette built from that shot, and the script fails if a GIF is over 3 MB.
# Needs Unity 6000.7.0f1 and ffmpeg (Homebrew). Close any Editor that has this project open first.
set -euo pipefail

cd "$(dirname "$0")/.."
UNITY="${UNITY:-/Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app/Contents/MacOS/Unity}"
FFMPEG="${FFMPEG:-/opt/homebrew/bin/ffmpeg}"
OUT="Recordings/ReadmeGifs"
SHOTS="${1:-toast}"
[ "$SHOTS" = "all" ] && SHOTS="toast,hp-bar-trail,staggered-list,number-counter,gallery"

# The gallery shot loads the Gallery sample's UXML; link the sample in (Assets/ is ignored by git).
if [ ! -e Assets/Samples/Gallery ]; then
  mkdir -p Assets/Samples
  ln -s ../../Packages/dev.bruno-fernandes.glint/Samples~/Gallery Assets/Samples/Gallery
fi

mkdir -p "$OUT" docs/media artifacts
"$UNITY" -batchmode -projectPath "$PWD" \
  -executeMethod BrunoCPF.Glint.StoreMedia.LiteMediaRunner.RenderFromCommandLine \
  -mediaOut "$OUT" -mediaShots "$SHOTS" -logFile artifacts/readme-gifs.log
grep -q "Store media: done" artifacts/readme-gifs.log || { echo "Render failed; see artifacts/readme-gifs.log" >&2; exit 1; }

IFS=',' read -r -a names <<< "$SHOTS"
for name in "${names[@]}"; do
  gif="docs/media/$name.gif"
  # Drop the last frame (it repeats the first, so the loop doesn't stutter), halve to 30 fps and 640 x 360.
  count=$(ls "$OUT/$name"/frame_*.png | wc -l | tr -d ' ')
  "$FFMPEG" -v error -y -framerate 60 -i "$OUT/$name/frame_%04d.png" -frames:v $((count - 1)) \
    -vf "fps=30,scale=640:360:flags=lanczos,split[a][b];[a]palettegen=max_colors=128:stats_mode=diff[p];[b][p]paletteuse=dither=sierra2_4a:diff_mode=rectangle" \
    -loop 0 "$gif"
  size=$(stat -f %z "$gif")
  echo "$gif: $size bytes"
  [ "$size" -le 3145728 ] || { echo "$gif is over 3 MB" >&2; exit 1; }
done
