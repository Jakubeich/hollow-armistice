#!/bin/zsh
# short build output: only unique errors with paths relative to the project
cd "$(dirname "$0")/.." && source ./env.sh
dotnet build -v q "$@" 2>&1 | grep -E "error|Error\(s\)" | sed -E "s|$PWD/||g; s| \[.*\]$||" | sort -u | head -${N:-40}
