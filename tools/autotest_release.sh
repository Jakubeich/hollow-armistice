#!/bin/zsh
# tools/autotest_release.sh <folder with the exported game> <test> [args] – the same tests on the exported application
setopt nullglob; APP=$(ls -d "$1"/*.app/Contents/MacOS/* "$1"/HollowArmistice* 2>/dev/null | head -1); T=$2; shift 2; mkdir -p build/shots-rel
env -i HOME="$HOME" PATH=/usr/bin:/bin "$APP" --resolution ${RES:-1600x900} -- --fresh --autotest $T "$@" --out "$PWD/build/shots-rel" 2>&1 | grep -vE "^(Godot Engine|OpenGL|Metal|$)|^ +\[[0-9]+\]|^ +(at|C#)" | tail -${N:-1000}
