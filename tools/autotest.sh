#!/bin/zsh
# tools/autotest.sh <name> [extra args] – runs the real client with synthetic input, screenshots go to build/shots
# Engine and script errors and anything left in memory at exit make the test fail; the complete output stays in build/autotest-<name>.log
cd "$(dirname "$0")/.." && source ./env.sh; mkdir -p build/shots; LOG=build/autotest-$1.log
"$GODOT" --path src/Client --resolution ${RES:-1600x900} -- --fresh --autotest "$@" --out "$PWD/build/shots" > $LOG 2>&1; CODE=$?
grep -vE "^(Godot Engine|OpenGL|Metal|Vulkan|$)|^ +\[[0-9]+\]|^ +(at|C#)|MSAA" $LOG | tail -${N:-1000}
BAD=$(grep -cE "^(SCRIPT |USER )?ERROR|were leaked" $LOG)
[ $BAD -gt 0 ] && { echo "CHYBY ENGINU: $BAD"; exit 1; }
exit $CODE
