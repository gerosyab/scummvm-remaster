#!/bin/bash
# Apply the remaster patch to ScummVM 2026.4.0 and install engine-rm/.
set -e
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
SRC="${SCUMMVM_SRC:-$ROOT/.tools/scummvm}"
DST="$ROOT/engine-rm"
PATCH="$ROOT/patches/scummvm-2026.4.0-remaster.patch"

if [ ! -d "$SRC/.git" ]; then
  mkdir -p "$(dirname "$SRC")"
  git clone --branch v2026.4.0 --depth 1 https://github.com/scummvm/scummvm.git "$SRC"
fi

cd "$SRC"
git checkout -- .
git clean -fd -- common/remaster.cpp common/remaster.h engines/scumm/remaster_text.cpp engines/scumm/remaster_text.h engines/scumm/remaster_indy.cpp engines/scumm/remaster_indy.h >/dev/null
git apply --whitespace=nowarn "$PATCH"
./configure --disable-all-engines --enable-engine=scumm --enable-fluidsynth --enable-png
make -j"$(nproc)"
mkdir -p "$DST"
cp scummvm.exe "$DST/scummvm.exe"
strip "$DST/scummvm.exe" || true
# The engine needs the MSYS2 UCRT64 runtime DLLs next to scummvm.exe.
ldd scummvm.exe | awk '/ucrt64|mingw64/ {print $3}' | xargs -I{} cp -u {} "$DST/"
echo "installed $DST/scummvm.exe"
