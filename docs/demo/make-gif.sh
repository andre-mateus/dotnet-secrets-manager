#!/bin/sh
# Turns a folder of frames into a GIF.
#
#   sh docs/demo/make-gif.sh <frames folder> <output.gif> [width]
#
# Frames are PNG files named NNN_<milliseconds>.png (001_700.png is shown for 0.7 s), played in name order. A browser
# automation script writes one after each key press, so the timing is exactly what it chose and needs no screen recorder.
set -eu

[ $# -ge 2 ] || { echo "usage: sh make-gif.sh <frames folder> <output.gif> [width]" >&2; exit 2; }
frames=$1
out=$2
width=${3:-960}
command -v ffmpeg >/dev/null || { echo "ffmpeg is not installed (brew install ffmpeg)" >&2; exit 2; }

list=$(mktemp "${TMPDIR:-/tmp}/dsm-gif.XXXXXX")
trap 'rm -f "$list"' EXIT

last=
for f in "$frames"/*.png; do
  ms=${f##*_}
  ms=${ms%.png}
  printf "file '%s'\nduration %s\n" "$f" "$(awk -v ms="$ms" 'BEGIN { printf "%.3f", ms / 1000 }')" >> "$list"
  last=$f
done
printf "file '%s'\n" "$last" >> "$list" # the concat filter needs the last frame listed again

# One palette for the whole animation (diff mode keeps the changing areas sharp) keeps the file small and the colours right.
ffmpeg -y -loglevel error -f concat -safe 0 -i "$list" \
  -vf "fps=12,scale=$width:-1:flags=lanczos,split[a][b];[a]palettegen=stats_mode=diff[p];[b][p]paletteuse=dither=bayer:bayer_scale=5" \
  -loop 0 "$out"
echo "wrote $out ($(wc -c < "$out" | tr -d ' ') bytes)"
