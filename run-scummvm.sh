#!/bin/sh
# Other ScummVM games: same as stock ScummVM, using the patched engine.
ROOT="$(CDPATH= cd -- "$(dirname "$0")" && pwd)"
ENGINE="$ROOT/engine-rm/scummvm"
if [ -x "$ROOT/engine-rm/scummvm.app/Contents/MacOS/scummvm" ]; then
  ENGINE="$ROOT/engine-rm/scummvm.app/Contents/MacOS/scummvm"
fi
if [ ! -x "$ENGINE" ]; then
  echo "Build the patched engine first. See README.md" >&2
  exit 1
fi
mkdir -p "$ROOT/profiles/generic/saves"
if [ ! -f "$ROOT/profiles/generic/scummvm.ini" ]; then
  printf '[scummvm]\ngui_language=en\nsavepath=%s\n' "$ROOT/profiles/generic/saves" > "$ROOT/profiles/generic/scummvm.ini"
fi
export LD_LIBRARY_PATH="$ROOT/engine-rm/lib:$ROOT/models:${LD_LIBRARY_PATH:-}"
export DYLD_LIBRARY_PATH="$ROOT/engine-rm/lib:$ROOT/models:${DYLD_LIBRARY_PATH:-}"
THEME="$ROOT/engine-rm"
if [ -d "$ROOT/engine-rm/scummvm.app/Contents/Resources" ]; then
  THEME="$ROOT/engine-rm/scummvm.app/Contents/Resources"
fi
exec "$ENGINE" --config="$ROOT/profiles/generic/scummvm.ini" --savepath="$ROOT/profiles/generic/saves" --themepath="$THEME" --extrapath="$THEME"
