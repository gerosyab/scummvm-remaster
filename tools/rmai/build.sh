#!/bin/bash
# Build the DirectML upscaler runtime into models/.
set -e
ROOT="$(cd "$(dirname "$0")/../../.." && pwd)"
AI="${AI:-$ROOT/.tools/ai}"
DST="$ROOT/models"
cd "$ROOT/tools/rmai"
mkdir -p "$DST"
g++ -w -O3 -std=c++17 -shared -o rmai.new.dll rmai.cpp -I"$AI/ort/build/native/include" -static -static-libgcc -static-libstdc++
strip rmai.new.dll
rm -f "$DST"/rmai.old*.dll 2>/dev/null || true
if [ -f "$DST/rmai.dll" ]; then mv "$DST/rmai.dll" "$DST/rmai.old$$.dll"; fi
mv rmai.new.dll "$DST/rmai.dll"
rm -f "$DST/rmai.old$$.dll" 2>/dev/null || true
cp -u "$AI/ort/runtimes/win-x64/native/"*.dll "$AI/dml/bin/x64-win/DirectML.dll" "$DST/"
echo ok
