#!/bin/bash
# Buduje program wzgledem PRAWDZIWYCH bibliotek .NET Framework 4.8 (a nie Mono).
# Mono ma nowsze przeciazenia (np. string.Split(char, StringSplitOptions)), ktorych nie ma w Windows:
# program zbudowany bez tego sprawdzenia wywala sie na Windows ("Nie odnaleziono metody").
# Od 2.11 wynik to:
#   CzytnikOdbic.exe (+ CzytnikOdbic.exe.config) - staly plik startowy (src/Start), w placowkach sie nie zmienia
#   CzytnikOdbic.Logika.dll                      - program (src/*.cs), trafia do wersje\X.Y\
# Uzycie: tests/buduj48.sh folder_wynikowy
set -e
cd "$(dirname "$0")/.."
OUT="${1:?Podaj folder wynikowy}"
mkdir -p "$OUT"
REF=/tmp/ref48
if [ ! -d "$REF/build/.NETFramework/v4.8" ]; then
  mkdir -p "$REF"
  curl -sSL -o "$REF/ra.nupkg" https://api.nuget.org/v3-flatcontainer/microsoft.netframework.referenceassemblies.net48/1.0.3/microsoft.netframework.referenceassemblies.net48.1.0.3.nupkg
  unzip -q -o "$REF/ra.nupkg" -d "$REF"
fi
R="$REF/build/.NETFramework/v4.8"
# CS1701: System.IO.Compression.FileSystem wskazuje Compression 4.0, a pakiet odniesienia ma 4.2 - .NET Framework ujednolica to sam (csc robi to samo)
STD="-nostdlib -platform:x86 -optimize+ -warnaserror+ -nowarn:1701 -r:$R/mscorlib.dll -r:$R/System.dll -r:$R/System.Core.dll -r:$R/System.Windows.Forms.dll"
mcs $STD -target:library -out:"$OUT/CzytnikOdbic.Logika.dll" -r:$R/System.Drawing.dll -r:$R/System.IO.Compression.dll -r:$R/System.IO.Compression.FileSystem.dll \
  src/Rdzen.cs src/Okna.cs src/Program.cs src/Raporty.cs src/Zegar.cs src/Siec.cs src/Aktualizacja.cs src/Potwierdzenie.cs src/Instalator.cs src/Start/Wersje.cs
mcs $STD -target:winexe -out:"$OUT/CzytnikOdbic.exe" src/Start/Start.cs src/Start/Wersje.cs
cp src/Start/CzytnikOdbic.exe.config "$OUT/"
echo "Zbudowano: $OUT/CzytnikOdbic.exe, $OUT/CzytnikOdbic.Logika.dll"
