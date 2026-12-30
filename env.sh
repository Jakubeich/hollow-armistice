# source env.sh  – použije nástroje uložené v projektu (.tools), systém se nemění
KH_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]:-${(%):-%x}}")" && pwd)"
export DOTNET_ROOT="$KH_ROOT/.tools/dotnet"
export PATH="$DOTNET_ROOT:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
export NUGET_PACKAGES="$KH_ROOT/.tools/nuget"
export GODOT="$KH_ROOT/.tools/godot/Godot_mono.app/Contents/MacOS/Godot"
