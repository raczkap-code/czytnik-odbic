#!/bin/bash
# Kompiluje program razem z testami (Mono) i uruchamia testy. Kod wyjscia = liczba bledow.
set -e
cd "$(dirname "$0")/.."
OUT="${TMPDIR:-/tmp}/czytnik-testy.exe"
mcs -nologo -out:"$OUT" -main:CzytnikOdbic.Testy.Testy \
  -r:System.IO.Compression.dll -r:System.IO.Compression.FileSystem.dll \
  -r:System.Windows.Forms.dll -r:System.Drawing.dll \
  src/*.cs tests/Testy.cs
mono "$OUT"
