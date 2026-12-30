#!/bin/zsh
# tools/release/t14.sh <folder with the exported game> – acceptance test T14: a clean profile, no .NET, no Godot and no project folder in reach.
# The game is copied to a temporary folder, started twice and must keep its settings and the save between the two starts.
setopt nullglob; SRC=${1:A}; TMP=$(mktemp -d); OUT="$PWD/build/shots-rel"; mkdir -p "$OUT" "$TMP/home"; cp -R "$SRC" "$TMP/game"; APP=$(ls -d "$TMP"/game/*.app/Contents/MacOS/* "$TMP"/game/HollowArmistice* 2>/dev/null | head -1)
run() { (cd / && env -i HOME="$TMP/home" CFFIXED_USER_HOME="$TMP/home" PATH=/usr/bin:/bin "$APP" --resolution ${RES:-1600x900} -- --autotest $1 --out "$OUT" 2>&1) | grep -vE "^(Godot Engine|OpenGL|Metal|$)|^ +\[[0-9]+\]|^ +(at|C#)"; echo "konec procesu $1: ${pipestatus[1]}"; }
run first; run second; find "$TMP/home" -name "*.khsave" -o -name "settings.json" | sed "s#$TMP#<dočasná složka>#"; rm -rf "$TMP"
