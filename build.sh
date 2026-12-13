#!/usr/bin/env bash
# Build + package the plugin and Windows Setup.exe. Works on Linux/macOS/WSL/Git-Bash
# with .NET SDK 8+ (Windows Desktop targeting pack for the installer) and python3.
#   ./build.sh
#   TT_GAME_MANAGED=/path/to/TrickyTowers_Data/Managed ./build.sh
# Outputs under artifacts/:
#   TrickyTowersPuzzleEditor-<ver>.zip
#   TrickyTowersPuzzleEditor-<ver>-with-BepInEx-5.4.23.6-x86.zip
#   TrickyTowersPuzzleEditor-Setup-<ver>.exe
# and prints sha256 for each.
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
  else echo "ERROR: .NET SDK 8+ not found (https://dot.net)"; exit 1; fi
fi
command -v python3 >/dev/null || { echo "ERROR: python3 is required for packaging"; exit 1; }

export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 DOTNET_ROLL_FORWARD=Major

# 1) Game assemblies (real ones or reference stubs)
GAME_MANAGED="${TT_GAME_MANAGED:-}"
if [ -z "$GAME_MANAGED" ] && [ -f lib/ref/Assembly-CSharp.dll ]; then GAME_MANAGED="$PWD/lib/ref"; fi
if [ -z "$GAME_MANAGED" ] || [ ! -f "$GAME_MANAGED/Assembly-CSharp.dll" ]; then
  echo "ERROR: set TT_GAME_MANAGED to '<Steam>/steamapps/common/Tricky Towers/TrickyTowers_Data/Managed'"; exit 1
fi
echo "Game assemblies: $GAME_MANAGED"

# 2) BepInEx zip: full download + sha256 (never resume/Range — OTH-LAN truncated-embed bug)
mkdir -p lib
ensure_bep_zip() {
  local dest="lib/$BEP_ZIP"
  if [ -f "$dest" ] && echo "$BEP_SHA  $dest" | sha256sum -c - >/dev/null 2>&1; then
    echo "BepInEx zip ok: $dest"
    return 0
  fi
  echo "Fetching $BEP_URL"
  local tmp="$dest.partial"
  rm -f "$tmp"
  # Full GET via python (no curl -C); same approach as OTH-LAN tools/ensure-third-party.sh
  python3 - "$BEP_URL" "$tmp" "$BEP_SHA" <<'PY'
import hashlib, sys, urllib.request
url, tmp, want = sys.argv[1], sys.argv[2], sys.argv[3].lower()
req = urllib.request.Request(url, headers={"User-Agent": "TrickyTowersPuzzleEditor-build/0.1.3"})
with urllib.request.urlopen(req, timeout=300) as r, open(tmp, "wb") as out:
    while True:
        chunk = r.read(1024 * 1024)
        if not chunk:
            break
        out.write(chunk)
h = hashlib.sha256()
with open(tmp, "rb") as f:
    for chunk in iter(lambda: f.read(1024 * 1024), b""):
        h.update(chunk)
got = h.hexdigest()
if got != want:
    raise SystemExit(f"BepInEx checksum mismatch: {got} != {want}")
print(f"downloaded {tmp} sha256={got} size={__import__('os').path.getsize(tmp)}")
PY
  mv -f "$tmp" "$dest"
  echo "$BEP_SHA  $dest" | sha256sum -c -
}
ensure_bep_zip

if [ ! -f lib/bepinex/BepInEx/core/BepInEx.dll ]; then
  mkdir -p lib/bepinex
  python3 -c "import zipfile,sys; zipfile.ZipFile(sys.argv[1]).extractall(sys.argv[2])" "lib/$BEP_ZIP" lib/bepinex
fi

# 3) Compile plugin
"$DOTNET" build src/TrickyTowersPuzzleEditor/TrickyTowersPuzzleEditor.csproj -c Release -nologo \
  -p:GameManagedDir="$GAME_MANAGED" -p:BepInExCoreDir="$PWD/lib/bepinex/BepInEx/core" "$@"

DLL="src/TrickyTowersPuzzleEditor/bin/Release/net35/TrickyTowersPuzzleEditor.dll"
[ -f "$DLL" ] || { echo "ERROR: $DLL not produced"; exit 1; }

VER="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' Directory.Build.props | head -1)"
mkdir -p artifacts

# 4) Manual zips (plugin-only + with BepInEx); fixed timestamps for reproducible hashes
python3 - "$DLL" "$VER" <<'PY'
import sys, zipfile, os
from datetime import datetime
dll, ver = sys.argv[1], sys.argv[2]
plug = "BepInEx/plugins/TrickyTowersPuzzleEditor/"
# Prefer repo-root notices; fall back to public-overlay copy.
docs = []
for f in ("README.md", "LICENSE", "THIRD-PARTY-NOTICES.md"):
    if os.path.isfile(f):
        docs.append(f)
    elif f == "THIRD-PARTY-NOTICES.md" and os.path.isfile("public-overlay/THIRD-PARTY-NOTICES.md"):
        docs.append("public-overlay/THIRD-PARTY-NOTICES.md")
license_files = []
for root, _, files in os.walk("LICENSES"):
    for f in sorted(files):
        license_files.append(os.path.join(root, f))
if not license_files and os.path.isdir("public-overlay/LICENSES"):
    for root, _, files in os.walk("public-overlay/LICENSES"):
        for f in sorted(files):
            license_files.append(os.path.join(root, f))

# Fixed zip entry time (SOURCE_DATE_EPOCH or 2000-01-01) for reproducible archives.
epoch = int(os.environ.get("SOURCE_DATE_EPOCH", "946684800"))
fixed = datetime.fromtimestamp(epoch, tz=__import__("datetime").timezone.utc).timetuple()[:6]

def add(z, full, arcname):
    info = zipfile.ZipInfo(arcname.replace("\\", "/"), date_time=fixed)
    info.compress_type = zipfile.ZIP_DEFLATED
    info.external_attr = 0o644 << 16
    with open(full, "rb") as fh:
        z.writestr(info, fh.read())

def add_plugin(z):
    add(z, dll, plug + "TrickyTowersPuzzleEditor.dll")
    for f in docs:
        add(z, f, plug + os.path.basename(f))
    for f in license_files:
        add(z, f, plug + "LICENSES/" + os.path.basename(f))

p1 = "artifacts/TrickyTowersPuzzleEditor-%s.zip" % ver
with zipfile.ZipFile(p1, "w", zipfile.ZIP_DEFLATED) as z:
    add_plugin(z)
p2 = "artifacts/TrickyTowersPuzzleEditor-%s-with-BepInEx-5.4.23.6-x86.zip" % ver
with zipfile.ZipFile(p2, "w", zipfile.ZIP_DEFLATED) as z:
    for root, _, files in os.walk("lib/bepinex"):
        for f in sorted(files):
            full = os.path.join(root, f)
            add(z, full, os.path.relpath(full, "lib/bepinex"))
    add_plugin(z)
print("Packaged:", p1)
print("Packaged:", p2)
PY

# 5) Windows Setup.exe (self-contained win-x64 WinForms; embeds verified BepInEx zip + plugin)
echo "Publishing installer…"
"$DOTNET" publish src/TrickyTowersPuzzleEditor.Installer/TrickyTowersPuzzleEditor.Installer.csproj \
  -c Release -o artifacts/installer-publish -nologo

SETUP_PUB="artifacts/installer-publish/TrickyTowersPuzzleEditor-Setup.exe"
SETUP_DLL="artifacts/installer-publish/TrickyTowersPuzzleEditor-Setup.dll"
# Prefer managed DLL from the build output tree (single-file publish may omit sibling dll next to exe)
if [ ! -f "$SETUP_DLL" ]; then
  SETUP_DLL="$(find src/TrickyTowersPuzzleEditor.Installer/bin/Release -name 'TrickyTowersPuzzleEditor-Setup.dll' 2>/dev/null | head -1 || true)"
fi
[ -f "$SETUP_PUB" ] || { echo "ERROR: Setup.exe not produced"; exit 1; }

SETUP_OUT="artifacts/TrickyTowersPuzzleEditor-Setup-${VER}.exe"
cp -f "$SETUP_PUB" "$SETUP_OUT"

# 6) Verify embedded payloads vs manifest + source BepInEx zip
"$DOTNET" run --project tools/VerifyInstallerPayloads -c Release -- \
  "${SETUP_DLL:-$SETUP_PUB}" manifest/installer.json "lib/$BEP_ZIP"

# 7) sha256 of all artifacts
echo
echo "=== Artifacts ==="
sha256sum \
  "artifacts/TrickyTowersPuzzleEditor-${VER}.zip" \
  "artifacts/TrickyTowersPuzzleEditor-${VER}-with-BepInEx-5.4.23.6-x86.zip" \
  "$SETUP_OUT" \
  | tee artifacts/SHA256SUMS.txt
ls -la \
  "artifacts/TrickyTowersPuzzleEditor-${VER}.zip" \
  "artifacts/TrickyTowersPuzzleEditor-${VER}-with-BepInEx-5.4.23.6-x86.zip" \
  "$SETUP_OUT"
echo "Build OK."
