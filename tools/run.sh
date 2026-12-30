#!/bin/zsh
# builds the console runner in Release and starts it with the given arguments
cd "$(dirname "$0")/.." && source ./env.sh
dotnet build -c Release -v q src/Runner 2>&1 | grep -oE "[A-Za-z]+\.cs\([0-9,]+\): error .*" | sed 's/ \[.*//' | sort -u | head -8
[ ${pipestatus[1]:-0} -eq 0 ] || exit 1
exec dotnet src/Runner/bin/Release/net10.0/HollowArmistice.Runner.dll "$@"
