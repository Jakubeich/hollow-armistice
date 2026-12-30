#!/bin/zsh
# Godot ships one universal macOS template; this keeps only the arm64 part so that no Intel runtime is needed.
set -e; cd "$(dirname "$0")/../.."; T="$PWD/.tools/templates"; [[ -f $T/macos_arm64.zip ]] && exit 0
W=$(mktemp -d); unzip -q "$T/macos.zip" -d "$W"; cd "$W/macos_template.app/Contents/MacOS"; lipo godot_macos_release.universal -thin arm64 -output godot_macos_release.arm64; chmod +x godot_macos_release.arm64; rm godot_macos_debug.universal godot_macos_release.universal
cd "$W"; zip -q -r "$T/macos_arm64.zip" macos_template.app; rm -rf "$W"
