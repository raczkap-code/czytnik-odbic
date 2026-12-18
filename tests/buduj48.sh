#!/bin/bash
# Buduje program wzgledem PRAWDZIWYCH bibliotek .NET Framework 4.8 (a nie Mono).
# Mono ma nowsze przeciazenia (np. string.Split(char, StringSplitOptions)), ktorych nie ma w Windows:
# program zbudowany bez tego sprawdzenia wywala sie na Windows ("Nie odnaleziono metody").
# Uzycie: tests/buduj48.sh wynik.exe
set -e
cd "$(dirname "$0")/.."
OUT="${1:-/tmp/CzytnikOdbic48.exe}"
REF=/tmp/ref48
if [ ! -d "$REF/build/.NETFramework/v4.8" ]; then
  mkdir -p "$REF"
  curl -sSL -o "$REF/ra.nupkg" https://api.nuget.org/v3-flatcontainer/microsoft.netframework.referenceassemblies.net48/1.0.3/microsoft.netframework.referenceassemblies.net48.1.0.3.nupkg
  unzip -q -o "$REF/ra.nupkg" -d "$REF"
fi
R="$REF/build/.NETFramework/v4.8"
mcs -nostdlib -target:winexe -platform:x86 -optimize+ -out:"$OUT" -lib:"$R" \
  -r:mscorlib.dll -r:System.dll -r:System.Core.dll -r:System.Windows.Forms.dll -r:System.Drawing.dll \
  src/Rdzen.cs src/Okna.cs src/Program.cs src/Raporty.cs src/Zegar.cs src/Siec.cs src/Aktualizacja.cs src/Potwierdzenie.cs
echo "Zbudowano: $OUT"
