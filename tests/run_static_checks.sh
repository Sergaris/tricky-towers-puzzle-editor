#!/usr/bin/env bash
# Static checks that run without the game: clean build + logic unit tests + repo hygiene.
set -euo pipefail
cd "$(dirname "$0")/.."
./build.sh
DOTNET="${DOTNET:-}"
if [ -z "$DOTNET" ]; then
  if command -v dotnet >/dev/null 2>&1; then DOTNET="$(command -v dotnet)";
  elif [ -x "$HOME/.dotnet/dotnet" ]; then DOTNET="$HOME/.dotnet/dotnet";
  else echo "ERROR: .NET SDK not found"; exit 1; fi
fi
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
"$DOTNET" test tests/TrickyTowersPuzzleEditor.Logic.Tests/TrickyTowersPuzzleEditor.Logic.Tests.csproj -c Release --nologo
"$DOTNET" test tests/TrickyTowersPuzzleEditor.Installer.Tests/TrickyTowersPuzzleEditor.Installer.Tests.csproj -c Release --nologo
tools/check_repo_clean.sh
echo "static checks OK"
