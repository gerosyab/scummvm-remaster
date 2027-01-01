#!/bin/bash
# Build the upscaler runtime into models/.
set -e
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
AI="${AI:-$ROOT/.tools/ai}"
DST="$ROOT/models"
ORT_INC="${ORT_INC:-$AI/ort/build/native/include}"
if [ ! -f "$ORT_INC/onnxruntime_c_api.h" ]; then
  bash "$ROOT/tools/fetch_ort.sh"
fi
cd "$ROOT/tools/rmai"
mkdir -p "$DST"
OS="$(uname -s)"

if [ "$OS" = "Linux" ]; then
  g++ -w -O3 -std=c++17 -fPIC -shared -o "$DST/librmai.so" rmai.cpp -I"$ORT_INC" -ldl -lpthread
elif [ "$OS" = "Darwin" ]; then
  if [ ! -f "$ORT_INC/onnxruntime_c_api.h" ]; then
    echo "ONNX Runtime headers missing; Intel Mac AI runtime skipped."
    exit 0
  fi
  c++ -w -O3 -std=c++17 -shared -o "$DST/librmai.dylib" rmai.cpp -I"$ORT_INC"
else
  g++ -w -O3 -std=c++17 -shared -o rmai.new.dll rmai.cpp -I"$ORT_INC" -static -static-libgcc -static-libstdc++
  strip rmai.new.dll || true
  mv rmai.new.dll "$DST/rmai.dll"
  if [ -d "$AI/ort/runtimes/win-x64/native" ]; then
    cp -u "$AI/ort/runtimes/win-x64/native/"*.dll "$DST/"
  elif [ -d "$AI/ort/lib" ]; then
    cp -u "$AI/ort/lib/"*.dll "$DST/" 2>/dev/null || true
  fi
  if [ -f "$AI/dml/bin/x64-win/DirectML.dll" ]; then
    cp -u "$AI/dml/bin/x64-win/DirectML.dll" "$DST/"
  fi
fi
echo ok
