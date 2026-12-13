#!/usr/bin/env bash
# Build + package the plugin. Works on Linux/macOS/WSL/Git-Bash with .NET SDK 6+ and python3.
#   ./build.sh                 -> artifacts/TrickyTowersPuzzleEditor-<ver>.zip (+ -with-BepInEx bundle)
#   TT_GAME_MANAGED=/path/to/TrickyTowers_Data/Managed ./build.sh   (use real game DLLs)
# In the private dev repo lib/ref/ (reference-only stubs) is used automatically when TT_GAME_MANAGED is unset.
set -euo pipefail
cd "$(dirname "$0")"

BEP_VER="5.4.23.6"
BEP_ZIP="BepInEx_win_x86_${BEP_VER}.zip"          # game is 32-bit (PE machine 0x014C)
BEP_SHA="a4024dafaca5d3784097e34b3c2921415030c0b461e52f30053ed8914be9622d"
BEP_URL="https://github.com/BepInEx/BepInEx/releases/download/v${BEP_VER}/${BEP_ZIP}"

DOTNET="${DOTNET:-}"
if [ -z "$DOTNET" ]; then
  if command -v dotnet >/dev/null 2>&1; then DOTNET="$(command -v dotnet)";
  elif [ -x "$HOME/.dotnet/dotnet" ]; then DOTNET="$HOME/.dotnet/dotnet";
  else echo "ERROR: .NET SDK 6+ not found (https://dot.net)"; exit 1; fi
fi
command -v python3 >/dev/null || { echo "ERROR: python3 is required for packaging"; exit 1; }

# 1) Game assemblies (real ones or reference stubs)
GAME_MANAGED="${TT_GAME_MANAGED:-}"
if [ -z "$GAME_MANAGED" ] && [ -f lib/ref/Assembly-CSharp.dll ]; then GAME_MANAGED="$PWD/lib/ref"; fi
if [ -z "$GAME_MANAGED" ] || [ ! -f "$GAME_MANAGED/Assembly-CSharp.dll" ]; then
  echo "ERROR: set TT_GAME_MANAGED to '<Steam>/steamapps/common/Tricky Towers/TrickyTowers_Data/Managed'"; exit 1
fi
echo "Game assemblies: $GAME_MANAGED"

# 2) BepInEx (downloaded, verified, never committed)
if [ ! -f lib/bepinex/BepInEx/core/BepInEx.dll ]; then
  mkdir -p lib/bepinex
  [ -f "lib/$BEP_ZIP" ] || curl -fsSL -o "lib/$BEP_ZIP" "$BEP_URL"
  echo "$BEP_SHA  lib/$BEP_ZIP" | sha256sum -c - >/dev/null || { echo "ERROR: BepInEx checksum mismatch"; rm -f "lib/$BEP_ZIP"; exit 1; }
  python3 -c "import zipfile,sys; zipfile.ZipFile(sys.argv[1]).extractall(sys.argv[2])" "lib/$BEP_ZIP" lib/bepinex
fi

# 3) Compile
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
"$DOTNET" build src/TrickyTowersPuzzleEditor/TrickyTowersPuzzleEditor.csproj -c Release -nologo \
  -p:GameManagedDir="$GAME_MANAGED" -p:BepInExCoreDir="$PWD/lib/bepinex/BepInEx/core" "$@"

DLL="src/TrickyTowersPuzzleEditor/bin/Release/net35/TrickyTowersPuzzleEditor.dll"
[ -f "$DLL" ] || { echo "ERROR: $DLL not produced"; exit 1; }

# 4) Package
VER="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' Directory.Build.props | head -1)"
mkdir -p artifacts
python3 - "$DLL" "$VER" <<'PY'
import sys, zipfile, os
dll, ver = sys.argv[1], sys.argv[2]
plug = "BepInEx/plugins/TrickyTowersPuzzleEditor/"
docs = [f for f in ("README.md", "LICENSE", "THIRD-PARTY-NOTICES.md") if os.path.isfile(f)]
def add_plugin(z):
    z.write(dll, plug + "TrickyTowersPuzzleEditor.dll")
    for f in docs: z.write(f, plug + f)
p1 = "artifacts/TrickyTowersPuzzleEditor-%s.zip" % ver
with zipfile.ZipFile(p1, "w", zipfile.ZIP_DEFLATED) as z: add_plugin(z)
p2 = "artifacts/TrickyTowersPuzzleEditor-%s-with-BepInEx-5.4.23.6-x86.zip" % ver
with zipfile.ZipFile(p2, "w", zipfile.ZIP_DEFLATED) as z:
    for root, _, files in os.walk("lib/bepinex"):
        for f in files:
            full = os.path.join(root, f); z.write(full, os.path.relpath(full, "lib/bepinex"))
    add_plugin(z)
print("Packaged:", p1); print("Packaged:", p2)
PY
