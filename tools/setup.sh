#!/bin/zsh
# tools/setup.sh [release] [map] – downloads the tools into .tools inside the project; nothing is installed into the system.
#   (nothing)  .NET SDK and Godot: enough to build and play the game and to run the tests
#   release    also the Godot export templates (1.1 GB) for tools/release/build.sh
#   map        also the Natural Earth data for tools/map/build_map.py
# Every tool is checked against a fixed SHA-512. What is already there is left alone, so the script may be run again at any time.
set -e; cd "$(dirname "$0")/.."; ROOT=$PWD; T=$ROOT/.tools; DL=$T/dl
SDK=10.0.405; GODOT_V=4.7.2
MS=https://builds.dotnet.microsoft.com/dotnet/Sdk/$SDK; GD=https://github.com/godotengine/godot/releases/download/$GODOT_V-stable
NE=https://raw.githubusercontent.com/nvkelso/natural-earth-vector/master/geojson

for a in "$@"; do [[ $a == release || $a == map ]] || { echo "tools/setup.sh [release] [map]"; exit 2; }; done
[[ $OSTYPE == darwin* ]] || { echo "Skript je jen pro macOS. Jinde si nainstalujte .NET SDK $SDK a Godot $GODOT_V .NET, viz README."; exit 1; }
case $(uname -m) in
  arm64) ARCH=arm64; SDK_SUM=4930fde3d05c805ea811953d18fdad639dc5b06d865a24a5cbfa19552ec136b5cd30795d73c9cac5df4ec7e3f8c9236df154d2edb3ee3adbee0156f674cf4543;;
  *) ARCH=x64; SDK_SUM=7bfabbb3225bf94932bbc22e2bd736b4198c4411845de25e0f20c890acc018d3748932e243110a378d328e4fef46869e484d74078b180fbf596f5ded22db77e5;;
esac
GODOT_SUM=0862c53d7158c7a67f745e2e46f90b68cf5343cbe8b95d6d4333c469e42ca104af9c121d1746a50e5d221a99d09d82ef7016495f8e0d09255842884ed0502795
TPL_SUM=bb5c41d72370ed743660361f6228006f808ab04ca33abdc545d740b044f3fe057f32ae8cb7873a1bc86ddcd82ae683b9f6dfdfe4179852f2c0f1acde2ff6bd5a

# feed is named in NuGet.config; a restore fails when the folder does not exist
mkdir -p $DL $T/feed $T/nuget
sum() { shasum -a 512 "$1" | cut -d' ' -f1; }
# fetch <url> <sha512>: an unfinished download continues, a damaged one is thrown away
fetch() {
  local f=$DL/${1:t}; [[ -f $f && $(sum $f) == $2 ]] && return 0
  echo "stahuji ${1:t}"; curl -fsSL --retry 3 -C - -o $f.part $1 || { echo "stažení selhalo: $1"; return 1; }
  [[ $(sum $f.part) == $2 ]] || { rm -f $f.part; echo "nesouhlasí kontrolní součet: ${1:t}"; return 1; }
  mv -f $f.part $f
}

dotnet_() {
  [[ -d $T/dotnet/sdk/$SDK ]] && { echo ".NET SDK $SDK už je připravené"; return 0; }
  local f=dotnet-sdk-$SDK-osx-$ARCH.tar.gz; fetch $MS/$f $SDK_SUM || return 1
  mkdir -p $T/dotnet && tar -xzf $DL/$f -C $T/dotnet && rm -f $DL/$f && echo ".NET SDK $SDK hotovo"
}
godot_() {
  local app=$T/godot/Godot_mono.app have=""; [[ -d $app ]] && have=$(plutil -extract CFBundleShortVersionString raw $app/Contents/Info.plist)
  [[ $have == $GODOT_V* ]] && { echo "Godot $GODOT_V už je připravený"; return 0; }
  [[ -n $have ]] && { echo "V .tools/godot je Godot $have, potřeba je $GODOT_V. Odstraňte složku .tools/godot a spusťte skript znovu."; return 1; }
  local f=Godot_v$GODOT_V-stable_mono_macos.universal.zip; fetch $GD/$f $GODOT_SUM || return 1
  rm -rf $T/godot.new && mkdir -p $T/godot && unzip -q $DL/$f -d $T/godot.new && mv $T/godot.new/Godot_mono.app $app && rm -rf $T/godot.new && rm -f $DL/$f && echo "Godot $GODOT_V hotovo"
}
templates_() {
  local n ok=1; for n in macos.zip windows_release_x86_64.exe linux_release.x86_64; do [[ -f $T/templates/$n ]] || ok=0; done
  [[ $ok == 1 ]] && { echo "šablony už jsou připravené"; return 0; }
  local f=Godot_v$GODOT_V-stable_mono_export_templates.tpz; fetch $GD/$f $TPL_SUM || return 1
  mkdir -p $T/templates && unzip -qoj $DL/$f templates/version.txt templates/macos.zip templates/windows_release_x86_64.exe templates/linux_release.x86_64 -d $T/templates && rm -f $DL/$f && echo "šablony hotovo"
}
# Natural Earth has no fixed version here: a newer edition may give a slightly different map
map_() {
  local d=$ROOT/.cache/ne f; mkdir -p $d
  for f in ne_10m_admin_1_states_provinces ne_50m_land ne_10m_land ne_50m_lakes ne_50m_rivers_lake_centerlines ne_10m_populated_places_simple ne_10m_geography_regions_polys ne_10m_geography_marine_polys ne_10m_ports ne_50m_admin_0_countries; do
    [[ -f $d/$f.geojson ]] && continue; curl -fsSL --retry 3 -o $d/$f.part $NE/$f.geojson && mv $d/$f.part $d/$f.geojson || { echo "stažení selhalo: $f"; return 1; }
  done; echo "podklady mapy hotovo"
}

JOBS=(); dotnet_ & JOBS+=($!); godot_ & JOBS+=($!)
[[ " $* " == *" release "* ]] && { templates_ & JOBS+=($!); }
[[ " $* " == *" map "* ]] && { map_ & JOBS+=($!); }
BAD=0; for j in $JOBS; do wait $j || BAD=1; done; [[ $BAD == 0 ]] || { echo "Něco se nepovedlo, spusťte skript znovu."; exit 1; }

# a fresh copy has no imported pictures and sounds; without them the game would start with an empty map
if [[ ! -d src/Client/.godot/imported ]]; then
  source ./env.sh; echo "sestavuji hru a připravuji obrázky a zvuky"
  dotnet build -v q -c Debug src/Client > $DL/setup.log 2>&1 || { grep -m5 error $DL/setup.log; echo "sestavení selhalo, výpis je v .tools/dl/setup.log"; exit 1; }
  "$GODOT" --headless --path src/Client --import > $DL/import.log 2>&1 || { tail -5 $DL/import.log; echo "příprava obrázků selhala, výpis je v .tools/dl/import.log"; exit 1; }
fi
echo "Hotovo."
