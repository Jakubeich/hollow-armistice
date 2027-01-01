#!/bin/zsh
# Renders every picture and exports every model of the game with Blender. ./tools/models/build.sh [portraits|map|pictures]
# Finished portraits and tank designs are skipped; delete a file to have it rendered again.
set -e
HERE="${0:A:h}"; cd "$HERE"; B=${BLENDER:-/Applications/Blender.app/Contents/MacOS/Blender}; ROOT="${HERE:h:h}"; R="$ROOT/src/Client/assets/renders"; part=${1:-all}
run() { "$B" -b --factory-startup -P "$1" -- "${@:2}" 2>&1 | grep --line-buffered -E '^(DONE|PORTRAIT|MORE)|Error|File "/' || true; }
if [[ $part == all || $part == map ]]; then run export.py; fi
if [[ $part == all || $part == pictures ]]; then for w in icons rings goods buildings; do run things.py $w; done; run weapons.py all; for w in events lands menu sprites appicon; do run scenes.py $w; done; run weapons.py tanks; fi
if [[ $part == all || $part == portraits ]]; then python3 people.py
  # Blender does not give memory back, so it starts anew after every 25 faces
  for i in 0 1; do (while run portrait.py "$ROOT/build/models/portraits.json" "$R/portraits" part=$i/2 most=25 | tee /dev/stderr | grep -q MORE; do :; done) & done; wait
fi
# the game reads these files itself, so the engine must keep them as they are
find "$R" "$ROOT/src/Client/assets/models" -type f \( -name '*.webp' -o -name '*.png' -o -name '*.glb' \) | while read -r f; do printf '[remap]\n\nimporter="keep"\n' > "$f.import"; done
