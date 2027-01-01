#!/bin/bash
# Apply the remaster patch to ScummVM 2026.4.0 and install engine-rm/.
set -e
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
SRC="${SCUMMVM_SRC:-$ROOT/.tools/scummvm}"
DST="$ROOT/engine-rm"
PATCH="$ROOT/patches/scummvm-2026.4.0-remaster.patch"
JOBS="$(getconf _NPROCESSORS_ONLN 2>/dev/null || sysctl -n hw.ncpu 2>/dev/null || echo 2)"

if [ ! -d "$SRC/.git" ]; then
  mkdir -p "$(dirname "$SRC")"
  git clone --branch v2026.4.0 --depth 1 https://github.com/scummvm/scummvm.git "$SRC"
fi

cd "$SRC"
git checkout -- .
git clean -fd -- common/remaster.cpp common/remaster.h engines/scumm/remaster_text.cpp engines/scumm/remaster_text.h engines/scumm/remaster_indy.cpp engines/scumm/remaster_indy.h >/dev/null
git apply --whitespace=nowarn "$PATCH"
./configure --disable-all-engines --enable-engine=scumm --enable-fluidsynth --enable-png
make -j"$JOBS"
mkdir -p "$DST"

copy_gui_data() {
  local dest="$1"
  mkdir -p "$dest"
  cp -f gui/themes/gui-icons.dat gui/themes/translations.dat gui/themes/shaders.dat "$dest/"
  cp -f gui/themes/*.zip "$dest/"
}

OS="$(uname -s)"
if [ "$OS" = "Darwin" ]; then
  if [ -d scummvm.app ]; then
    rm -rf "$DST/scummvm.app"
    cp -R scummvm.app "$DST/scummvm.app"
    copy_gui_data "$DST/scummvm.app/Contents/Resources"
  else
    cp scummvm "$DST/scummvm"
    strip "$DST/scummvm" || true
    copy_gui_data "$DST"
  fi
elif [ "$OS" = "Linux" ]; then
  cp scummvm "$DST/scummvm"
  chmod +x "$DST/scummvm"
  strip "$DST/scummvm" || true
  copy_gui_data "$DST"
else
  cp scummvm.exe "$DST/scummvm.exe"
  strip "$DST/scummvm.exe" || true
  ldd scummvm.exe | awk '/ucrt64|mingw64/ {print $3}' | xargs -I{} cp -u {} "$DST/"
fi
echo "installed engine in $DST"
