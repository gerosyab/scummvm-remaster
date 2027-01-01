#!/bin/bash
# Download ONNX Runtime headers and shared libraries for the current OS.
set -e
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
VER="${ORT_VERSION:-1.24.1}"
AI="$ROOT/.tools/ai"
mkdir -p "$AI"
OS="$(uname -s)"
ARCH="$(uname -m)"

fetch() {
  local url="$1" dest="$2"
  if command -v curl >/dev/null; then curl -fsSL "$url" -o "$dest"
  else wget -q "$url" -O "$dest"
  fi
}

if [ "$OS" = "Linux" ]; then
  PKG="onnxruntime-linux-x64-$VER"
  URL="https://github.com/microsoft/onnxruntime/releases/download/v$VER/$PKG.tgz"
elif [ "$OS" = "Darwin" ]; then
  if [ "$ARCH" != "arm64" ]; then
    echo "ONNX Runtime $VER has no Intel Mac package; fetching headers only."
    PKG="onnxruntime-linux-x64-$VER"
    URL="https://github.com/microsoft/onnxruntime/releases/download/v$VER/$PKG.tgz"
  else
    PKG="onnxruntime-osx-arm64-$VER"
    URL="https://github.com/microsoft/onnxruntime/releases/download/v$VER/$PKG.tgz"
  fi
else
  PKG="onnxruntime-win-x64-$VER"
  URL="https://github.com/microsoft/onnxruntime/releases/download/v$VER/$PKG.zip"
fi

if [ ! -d "$AI/ort" ]; then
  tmp="$AI/$PKG"
  rm -rf "$tmp" "$AI/unpack"
  mkdir -p "$AI/unpack"
  if [[ "$URL" == *.zip ]]; then
    fetch "$URL" "$AI/$PKG.zip"
    if command -v unzip >/dev/null; then
      unzip -q "$AI/$PKG.zip" -d "$AI/unpack"
    elif command -v python3 >/dev/null; then
      python3 -m zipfile -e "$AI/$PKG.zip" "$AI/unpack"
    else
      zip_path="$AI/$PKG.zip"
      unpack_path="$AI/unpack"
      if command -v cygpath >/dev/null; then
        zip_path="$(cygpath -w "$zip_path")"
        unpack_path="$(cygpath -w "$unpack_path")"
      fi
      powershell -NoProfile -Command "Expand-Archive -Force '$zip_path' '$unpack_path'"
    fi
  else
    fetch "$URL" "$AI/$PKG.tgz"
    tar -xzf "$AI/$PKG.tgz" -C "$AI/unpack"
  fi
  src="$(find "$AI/unpack" -maxdepth 1 -type d -name 'onnxruntime-*' | head -n 1)"
  mkdir -p "$AI/ort/build/native"
  cp -R "$src/include" "$AI/ort/build/native/include"
  mkdir -p "$AI/ort/lib"
  cp -R "$src/lib/." "$AI/ort/lib/"
fi

mkdir -p "$ROOT/models"
if [ "$OS" = "Linux" ]; then
  cp -f "$AI/ort/lib/"libonnxruntime.so* "$ROOT/models/" 2>/dev/null || true
  if [ -f "$ROOT/models/libonnxruntime.so.$VER" ]; then
    ln -sfn "libonnxruntime.so.$VER" "$ROOT/models/libonnxruntime.so"
  elif [ ! -e "$ROOT/models/libonnxruntime.so" ]; then
    so="$(ls "$ROOT/models"/libonnxruntime.so* 2>/dev/null | head -n 1 || true)"
    [ -n "$so" ] && ln -sfn "$(basename "$so")" "$ROOT/models/libonnxruntime.so"
  fi
elif [ "$OS" = "Darwin" ]; then
  cp -f "$AI/ort/lib/"libonnxruntime*.dylib "$ROOT/models/" 2>/dev/null || true
  if [ ! -e "$ROOT/models/libonnxruntime.dylib" ]; then
    dy="$(ls "$ROOT/models"/libonnxruntime*.dylib 2>/dev/null | head -n 1 || true)"
    [ -n "$dy" ] && ln -sfn "$(basename "$dy")" "$ROOT/models/libonnxruntime.dylib"
  fi
else
  cp -f "$AI/ort/lib/"*.dll "$ROOT/models/" 2>/dev/null || true
fi
echo "onnxruntime $VER ready"
