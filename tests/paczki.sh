#!/bin/bash
# paczki.sh - buduje paczki wydania do folderu wynikowego (od 2.11):
#   Czytnik-odbic-pelny.zip               - instalacja i aktualizacja ze starszych wersji (z plikiem startowym exe)
#   Czytnik-odbic-aktualizacja-vX.Y.zip   - aktualizacja z pobranego pliku, BEZ pliku exe
# Biblioteki czytnika (BS_SDK.dll, libeay32.dll, ssleay32.dll) bierze z wydania/Czytnik-odbic-pelny.zip z gałęzi main
# (nie ma ich w repozytorium jako osobnych plikow - licencja Suprema).
# Sprawdza: kazde odwolanie exe i biblioteki istnieje w .NET 4.8 (Mono.Cecil), wersja biblioteki = wersja w nazwie paczki.
# Uzycie: tests/paczki.sh folder_wynikowy
set -e
cd "$(dirname "$0")/.."
REPO=$PWD
OUT=$(realpath -m "${1:?Podaj folder wynikowy}")
W=$(mktemp -d "${TMPDIR:-/tmp}/czytnik-paczki.XXXXXX")
trap 'rm -rf "$W"' EXIT
CUR=$(sed -n 's/.*public const string Wersja = "\([0-9.]*\)".*/\1/p' src/Rdzen.cs)
R=/tmp/ref48/build/.NETFramework/v4.8

tests/buduj48.sh "$W/bud" >/dev/null

# --- sprawdzenie odwolan wzgledem .NET 4.8 (blad z 2.9/2.10: metoda z Mono, ktorej nie ma w Windows) ---
if [ ! -f /tmp/cecil/Mono.Cecil.dll ]; then
  mkdir -p /tmp/cecil
  curl -sSL -o /tmp/cecil/c.nupkg https://api.nuget.org/v3-flatcontainer/mono.cecil/0.11.5/mono.cecil.0.11.5.nupkg
  unzip -q -o -j /tmp/cecil/c.nupkg lib/net40/Mono.Cecil.dll -d /tmp/cecil
fi
cat > "$W/spr.cs" <<'EOF'
using System; using Mono.Cecil;
class P { static int Main(string[] a) {
  var res = new DefaultAssemblyResolver(); res.AddSearchDirectory(a[1]); res.AddSearchDirectory(a[1] + "/Facades");
  var m = ModuleDefinition.ReadModule(a[0], new ReaderParameters { AssemblyResolver = res }); int zle = 0;
  foreach (var r in m.GetMemberReferences()) { try { if (r.Resolve() == null) { zle++; Console.WriteLine("  BRAK: " + r); } } catch (Exception e) { zle++; Console.WriteLine("  BLAD: " + r + " " + e.Message); } }
  foreach (var r in m.GetTypeReferences()) { try { if (r.Resolve() == null) { zle++; Console.WriteLine("  BRAK typu: " + r); } } catch (Exception e) { zle++; Console.WriteLine("  BLAD: " + r + " " + e.Message); } }
  Console.WriteLine(System.IO.Path.GetFileName(a[0]) + " " + m.Assembly.Name.Version + ": niezgodnych z .NET 4.8: " + zle);
  if (a.Length > 2 && m.Assembly.Name.Version.ToString() != a[2]) { Console.WriteLine("  ZLA WERSJA, oczekiwana " + a[2]); zle++; }
  return zle == 0 ? 0 : 1; } }
EOF
mcs -r:/tmp/cecil/Mono.Cecil.dll -out:"$W/spr.exe" "$W/spr.cs" >/dev/null
cp /tmp/cecil/Mono.Cecil.dll "$W/"
mono "$W/spr.exe" "$W/bud/CzytnikOdbic.exe" $R
mono "$W/spr.exe" "$W/bud/CzytnikOdbic.Logika.dll" $R "$CUR.0.0"

# --- paczki ---
git show origin/main:wydania/Czytnik-odbic-pelny.zip > "$W/poprzednia.zip" 2>/dev/null || cp wydania/Czytnik-odbic-pelny.zip "$W/poprzednia.zip"
P="$W/pelny"; A="$W/akt"; mkdir -p "$P/wersje/$CUR" "$A" "$OUT"
cp "$W/bud/CzytnikOdbic.exe" "$W/bud/CzytnikOdbic.exe.config" "$P/"
# Plik startowy bajt w bajt z poprzedniej paczki (od 2.11): antywirusy i SmartScreen ufaja znanym plikom,
# a Mono za kazdym razem buduje inne bajty. Nowy plik startowy tylko swiadomie: NOWY_START=1 tests/paczki.sh ...
mkdir -p "$W/stary"; unzip -q -o "$W/poprzednia.zip" CzytnikOdbic.exe CzytnikOdbic.exe.config -d "$W/stary" 2>/dev/null || true
if [ -z "${NOWY_START:-}" ] && [ -f "$W/stary/CzytnikOdbic.exe.config" ] && \
   mono "$W/spr.exe" "$W/stary/CzytnikOdbic.exe" $R 1.0.0.0 >/dev/null; then
  cp "$W/stary/CzytnikOdbic.exe" "$W/stary/CzytnikOdbic.exe.config" "$P/"
  echo "Plik startowy: z poprzedniej pelnej paczki (bez zmian)"
else
  echo "Plik startowy: NOWY (zbudowany teraz) - w placowkach zostaje stary, chyba ze rozpakuja pelna paczke"
fi
cp "$W/bud/CzytnikOdbic.Logika.dll" "$P/wersje/$CUR/"
unzip -q -j "$W/poprzednia.zip" BS_SDK.dll libeay32.dll ssleay32.dll -d "$P"
cp WERSJE.txt Instrukcja.pdf paczki/JAK-ZAINSTALOWAC.txt "$P/"
cp "$W/bud/CzytnikOdbic.Logika.dll" WERSJE.txt Instrukcja.pdf "$A/"
rm -f "$OUT/Czytnik-odbic-pelny.zip" "$OUT/Czytnik-odbic-aktualizacja-v$CUR.zip"
(cd "$P" && zip -q -r -X -9 "$OUT/Czytnik-odbic-pelny.zip" CzytnikOdbic.exe CzytnikOdbic.exe.config wersje BS_SDK.dll libeay32.dll ssleay32.dll WERSJE.txt Instrukcja.pdf JAK-ZAINSTALOWAC.txt)
(cd "$A" && zip -q -X -9 "$OUT/Czytnik-odbic-aktualizacja-v$CUR.zip" CzytnikOdbic.Logika.dll WERSJE.txt Instrukcja.pdf)
unzip -tq "$OUT/Czytnik-odbic-pelny.zip" >/dev/null
unzip -tq "$OUT/Czytnik-odbic-aktualizacja-v$CUR.zip" >/dev/null
if unzip -Z1 "$OUT/Czytnik-odbic-aktualizacja-v$CUR.zip" | grep -qi '\.exe$'; then echo "BLAD: paczka aktualizacji zawiera exe"; exit 1; fi
echo "Paczki wersji $CUR w $OUT:"
ls -l "$OUT/Czytnik-odbic-pelny.zip" "$OUT/Czytnik-odbic-aktualizacja-v$CUR.zip" | awk '{print "  " $5 "  " $9}'
echo "Zawartosc pelnej paczki:"; unzip -Z1 "$OUT/Czytnik-odbic-pelny.zip" | sed 's/^/  /'
