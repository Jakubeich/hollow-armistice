#!/bin/zsh
# tools/release/build.sh <macos|windows|linux> – exports the game and puts data, sample mods and guides beside it (build/release)
set -e; cd "$(dirname "$0")/../.." && source ./env.sh; V=$(sed -n 's/.*const string Version = "\(.*\)".*/\1/p' src/Client/Core/App.cs); T=$1
typeset -A RID=(macos osx-arm64 windows win-x64 linux linux-x64) PRE=(macos macOS windows Windows linux Linux)
[[ -z ${RID[$T]:-} ]] && { echo "macos | windows | linux"; exit 2; }
if [[ $T == macos ]]; then python3 tools/release/make_runtime_pack.py osx-arm64 >/dev/null; tools/release/thin_macos.sh
elif [[ ! -d .tools/nuget/microsoft.netcore.app.runtime.${RID[$T]} && -z $(ls .tools/feed/Microsoft.NETCore.App.Runtime.${RID[$T]}.*.nupkg 2>/dev/null) && ${2:-} != --download ]]; then echo "Chybí běhový balíček Microsoft.NETCore.App.Runtime.${RID[$T]} (nuget.org). Spusťte znovu s přepínačem --download, ať se stáhne."; exit 3; fi
OUT="$PWD/build/release/HollowArmistice-$V-$T"; rm -rf "$OUT" "$OUT.zip"; mkdir -p "$OUT"; case $T in macos) F="$OUT/Hollow Armistice.app";; windows) F="$OUT/HollowArmistice.exe";; linux) F="$OUT/HollowArmistice.x86_64";; esac
# Godot prefers a system-wide .NET over the one in .tools; the export process simply does not see it
HIDE=(); [[ $OSTYPE == darwin* && -d /usr/local/share/dotnet ]] && HIDE=(sandbox-exec -p '(version 1)(allow default)(deny file-read* (subpath "/usr/local/share/dotnet"))')
"${HIDE[@]}" "$GODOT" --headless --path src/Client --export-release ${PRE[$T]} "$F" > build/export-$T.log 2>&1 || true
if grep -q "ERROR" build/export-$T.log; then grep "ERROR" build/export-$T.log | head -8; echo "export selhal, celý výpis je v build/export-$T.log"; exit 1; fi
[[ -e "$F" ]] || { echo "export selhal"; exit 1; }
# signed only for this computer; publishing needs a developer certificate and notarisation
[[ $T == macos ]] && { plutil -replace CFBundleDisplayName -string 'Hollow Armistice' "$F/Contents/Info.plist"; codesign --force --deep -s - "$F" 2>/dev/null; codesign --verify --deep --strict "$F"; }
cp -R data mods "$OUT/"; rm -rf "$OUT/data/scenarios/custom"; mkdir "$OUT/docs"; cp README.md "$OUT/"; for d in PRIRUCKA SCENARE MODDING MULTIPLAYER RULES SOURCES RELEASE_NOTES; do [[ -f docs/$d.md ]] && cp docs/$d.md "$OUT/docs/"; done
du -sh "$OUT" | cut -f1
