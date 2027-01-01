#!/bin/bash
# Copy non-system shared libraries next to the engine so a release can start
# without the user installing the same Homebrew or distro packages.
set -e
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
DST="$ROOT/engine-rm"
OS="$(uname -s)"
mkdir -p "$DST/lib"

copy_linux() {
  local bin="$1"
  ldd "$bin" | awk '/=> \// {print $3}' | while read -r lib; do
    base="$(basename "$lib")"
    case "$base" in
      ld-linux*|libc.so*|libm.so*|libdl.so*|libpthread*|librt.so*|libresolv*|libgcc_s*|libstdc++*|libanl*|libutil*) continue ;;
    esac
    cp -L "$lib" "$DST/lib/$base"
  done
}

copy_mac() {
  local bin="$1"
  otool -L "$bin" | awk 'NR>1 {print $1}' | while read -r lib; do
    case "$lib" in
      /usr/lib/*|/System/*|@*) continue ;;
    esac
    if [ -f "$lib" ]; then
      dest="$DST/lib/$(basename "$lib")"
      cp -f "$lib" "$dest"
      chmod u+w "$dest" || true
    fi
  done
}

if [ "$OS" = "Linux" ]; then
  [ -x "$DST/scummvm" ] && copy_linux "$DST/scummvm"
  [ -f "$ROOT/models/librmai.so" ] && copy_linux "$ROOT/models/librmai.so"
elif [ "$OS" = "Darwin" ]; then
  if [ -x "$DST/scummvm.app/Contents/MacOS/scummvm" ]; then
    copy_mac "$DST/scummvm.app/Contents/MacOS/scummvm"
  elif [ -x "$DST/scummvm" ]; then
    copy_mac "$DST/scummvm"
  fi
  [ -f "$ROOT/models/librmai.dylib" ] && copy_mac "$ROOT/models/librmai.dylib"
fi
echo "bundled libraries in $DST/lib"
