#!/bin/bash
# Pack a runnable tree. Game data, saves, and local profiles stay out.
set -e
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
NAME="$1"
OUT="$ROOT/dist/scummvm-remaster-$NAME"
rm -rf "$OUT"
mkdir -p "$OUT" "$ROOT/dist"
copy() { mkdir -p "$OUT/$(dirname "$1")"; cp -R "$ROOT/$1" "$OUT/$1"; }
for item in README.md README.en.md LICENSE NOTICE.md COPYRIGHT.md TODO.md fonts shaders models soundfonts assets games patches launcher docs tools; do
  [ -e "$ROOT/$item" ] && copy "$item"
done
[ -f "$ROOT/run-scummvm.cmd" ] && cp "$ROOT/run-scummvm.cmd" "$OUT/"
[ -f "$ROOT/run-scummvm.sh" ] && cp "$ROOT/run-scummvm.sh" "$OUT/"
[ -f "$ROOT/indiana4.sh" ] && cp "$ROOT/indiana4.sh" "$OUT/"
[ -f "$ROOT/Indiana4.exe" ] && cp "$ROOT/Indiana4.exe" "$OUT/"
mkdir -p "$OUT/engine-rm" "$OUT/profiles" "$OUT/games/atlantis-ko" "$OUT/games/atlantis-en"
if [ -d "$ROOT/engine-rm" ]; then
  # Homebrew dylibs can be read-only. Make the copy writable before any recopy.
  chmod -R u+w "$ROOT/engine-rm" 2>/dev/null || true
  cp -R "$ROOT/engine-rm/." "$OUT/engine-rm/"
  chmod -R u+w "$OUT/engine-rm" 2>/dev/null || true
fi
rm -f "$OUT/engine-rm/.gitkeep"
# Keep the runtime that matches the package.
if [[ "$NAME" != windows* ]]; then
  rm -f "$OUT/models/"*.dll
fi
if [[ "$NAME" != linux* ]]; then
  rm -f "$OUT/models/"*.so "$OUT/models/"*.so.*
fi
if [[ "$NAME" != macos* ]]; then
  rm -f "$OUT/models/"*.dylib
fi
chmod +x "$OUT/indiana4.sh" "$OUT/run-scummvm.sh" "$OUT/tools/"*.sh 2>/dev/null || true
if [ -f "$OUT/engine-rm/scummvm" ]; then chmod +x "$OUT/engine-rm/scummvm"; fi
if [ -f "$OUT/engine-rm/scummvm.app/Contents/MacOS/scummvm" ]; then
  chmod +x "$OUT/engine-rm/scummvm.app/Contents/MacOS/scummvm"
fi
cd "$ROOT/dist"
if [[ "$NAME" == windows* ]]; then
  if command -v zip >/dev/null; then zip -qr "scummvm-remaster-$NAME.zip" "scummvm-remaster-$NAME"
  else powershell -NoProfile -Command "Compress-Archive -Path 'scummvm-remaster-$NAME' -DestinationPath 'scummvm-remaster-$NAME.zip' -Force"
  fi
else
  tar -czf "scummvm-remaster-$NAME.tar.gz" "scummvm-remaster-$NAME"
fi
echo "packed $NAME"
