#!/bin/bash
# Kompiluje program razem z testami (Mono) i uruchamia testy. Kod wyjscia = liczba bledow.
set -e
cd "$(dirname "$0")/.."
T="${TMPDIR:-/tmp}/czytnik-testy"
mkdir -p "$T"
# sztuczne biblioteki CzytnikOdbic.Logika.dll w roznych wersjach (do testow instalacji z paczki)
for w in 2.9 2.12; do
  mkdir -p "$T/dll/$w"
  echo "[assembly: System.Reflection.AssemblyVersion(\"$w.0.0\")] class X {}" > "$T/dll/$w.cs"
  mcs -nologo -target:library -out:"$T/dll/$w/CzytnikOdbic.Logika.dll" "$T/dll/$w.cs"
done
export CZYTNIK_TEST_DLL="$T/dll"
mcs -nologo -out:"$T/testy.exe" -main:CzytnikOdbic.Testy.Testy \
  -r:System.Windows.Forms.dll -r:System.Drawing.dll -r:System.IO.Compression.dll -r:System.IO.Compression.FileSystem.dll \
  src/*.cs src/Start/Wersje.cs tests/Testy.cs
mono "$T/testy.exe"
