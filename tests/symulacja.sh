#!/bin/bash
# symulacja.sh - symulacja programu w Mono na Linuksie (zastepuje test na Windows, ktorego nie da sie tu zrobic).
#
# Uruchamia PRAWDZIWY plik startowy CzytnikOdbic.exe (z tests/buduj48.sh) na wirtualnym ekranie (Xvfb),
# z udawana biblioteka czytnika (tests/symulacja/atrapa_bs_sdk.c) i lokalnym serwerem zamiast GitHuba.
# Biblioteka programu jest budowana z tych samych zrodel, z jedna roznica: bez sprawdzenia "32 bity"
# (Mono tutaj jest 64-bitowe). Scenariusze:
#   0. prawdziwa biblioteka wydania wczytuje sie przez plik startowy (dochodzi do sprawdzenia 32 bitow)
#   1. czysta instalacja: start, ikona, sprawdzenie czytnika
#   2. aktualizacja z pobranego pliku (paczka bez exe) i ponowne uruchomienie, potwierdzenie nowej wersji
#   3. zepsuta nowa wersja: plik startowy ja odrzuca i sam uruchamia poprzednia
#   4. nowa wersja, ktora nie dochodzi do sprawdzenia czytnikow: po 3 startach powrot do poprzedniej
#   5. rozpakowanie pelnej paczki nad stara instalacja: ustawienia zostaja, *.old.exe usuniete
#   6. (tylko z parametrem "pelna", +3 min) sprawdzenie nowej wersji przez aktualizacja.txt
# Nie sprawdza: zachowania Windows (SmartScreen, antywirusy, znacznik "pobrane z internetu"), okien
# (wybor pliku, komunikaty) ani prawdziwych czytnikow.
#
# Uzycie: tests/symulacja.sh [pelna]      Wynik "SYMULACJA OK" i kod 0 sa warunkiem wydania.
# Wymaga: mono, mcs, gcc, Xvfb, zip (srodowisko "czytnik-odbic"; brakujace: apt-get install -y xvfb zip gcc).
set -u
cd "$(dirname "$0")/.."
REPO=$PWD
W=$(mktemp -d "${TMPDIR:-/tmp}/czytnik-symulacja.XXXXXX")
BLEDY=0
ok()   { echo "OK    $1"; }
zle()  { echo "BLAD  $1"; BLEDY=$((BLEDY+1)); }
sprawdz() { if eval "$2"; then ok "$1"; else zle "$1"; fi; }
zawiera() { grep -q -- "$2" "$1" 2>/dev/null; }

# ---- wersje: biezaca z Rdzen.cs, nastepne udawane ----
CUR=$(sed -n 's/.*public const string Wersja = "\([0-9.]*\)".*/\1/p' src/Rdzen.cs)
MAJ=${CUR%%.*}; MIN=${CUR#*.}; MIN=${MIN%%.*}
N1="$MAJ.$((MIN+1))"; N2="$MAJ.$((MIN+2))"
echo "Symulacja: wersja $CUR, testowe $N1 (dobra) i $N2 (zepsuta), folder $W"

# ---- budowa ----
tests/buduj48.sh "$W/bud" >/dev/null || { echo "BLAD budowy"; exit 1; }
gcc -shared -fPIC -o "$W/libatrapa.so" tests/symulacja/atrapa_bs_sdk.c || exit 1
mcs -out:"$W/instaluj.exe" tests/symulacja/instaluj.cs >/dev/null || exit 1
cat > "$W/dllmap.config" <<EOF
<configuration>
  <dllmap dll="BS_SDK.dll" target="$W/libatrapa.so"/>
  <dllmap dll="kernel32.dll" target="$W/libatrapa.so"/>
</configuration>
EOF
R=/tmp/ref48/build/.NETFramework/v4.8
buduj_sym() {   # buduj_sym folder wersja [zepsuta]
  local T; T=$(mktemp -d "$W/zr.XXXX"); cp -r src "$T/"
  sed -i 's/if (IntPtr.Size != 4) throw/if (IntPtr.Size == 0) throw/' "$T/src/Rdzen.cs"
  sed -i "s/AssemblyVersion(\"[0-9.]*\")/AssemblyVersion(\"$2.0.0\")/; s/AssemblyFileVersion(\"[0-9.]*\")/AssemblyFileVersion(\"$2.0.0\")/; s/public const string Wersja = \"[0-9.]*\"/public const string Wersja = \"$2\"/" "$T/src/Rdzen.cs"
  if [ -n "${3:-}" ]; then
    sed -i 's/public static int Uruchom(string\[\] args) { return Program.Uruchom(args); }/public static int Uruchom(string[] args) { throw new InvalidOperationException("zepsuta wersja testowa"); }/' "$T/src/Program.cs"
    grep -q "zepsuta wersja testowa" "$T/src/Program.cs" || { echo "BLAD: nie umiem zepsuc wersji testowej (zmienila sie klasa Wejscie?)"; exit 1; }
  fi
  mkdir -p "$1"
  (cd "$T" && mcs -nostdlib -platform:x86 -optimize+ -warnaserror+ -nowarn:1701 -r:$R/mscorlib.dll -r:$R/System.dll -r:$R/System.Core.dll \
    -r:$R/System.Windows.Forms.dll -r:$R/System.Drawing.dll -r:$R/System.IO.Compression.dll -r:$R/System.IO.Compression.FileSystem.dll \
    -target:library -out:"$1/CzytnikOdbic.Logika.dll" \
    src/Rdzen.cs src/Okna.cs src/Program.cs src/Raporty.cs src/Zegar.cs src/Siec.cs src/Aktualizacja.cs src/Potwierdzenie.cs src/Instalator.cs src/Start/Wersje.cs) || exit 1
  cp "$W/dllmap.config" "$1/CzytnikOdbic.Logika.dll.config"
}
buduj_sym "$W/s0" "$CUR"; buduj_sym "$W/s1" "$N1"; buduj_sym "$W/s2" "$N2" zepsuta
for v in 1 2; do (cd "$W/s$v" && zip -q -j "$W/pak$v.zip" CzytnikOdbic.Logika.dll "$REPO/WERSJE.txt"); done

# ---- ekran i serwer ----
EKRAN=:$((90 + RANDOM % 9)); Xvfb $EKRAN -screen 0 1024x768x24 >/dev/null 2>&1 & XPID=$!
PORT=$((20000 + RANDOM % 20000)); mkdir -p "$W/srv"; printf 'Czytnik-odbic-aktualizacja-v%s.zip' "$N1" > "$W/srv/aktualizacja.txt"
(cd "$W/srv" && exec python3 -m http.server $PORT --bind 127.0.0.1 >/dev/null 2>&1) & SPID=$!
sprzataj() { pkill -9 -f "$W/" 2>/dev/null; kill $XPID $SPID 2>/dev/null; }
trap sprzataj EXIT
sleep 2
export DISPLAY=$EKRAN
unset http_proxy https_proxy HTTP_PROXY HTTPS_PROXY

folder() {   # folder P - instalacja jak z pelnej paczki (DLL czytnika jako puste pliki - zastepuje je atrapa)
  local P=$1; rm -rf "$P"; mkdir -p "$P/wersje/$CUR" "$P/home" "$P/pliki"
  cp "$W/bud/CzytnikOdbic.exe" "$W/bud/CzytnikOdbic.exe.config" "$P/"
  touch "$P/BS_SDK.dll" "$P/libeay32.dll" "$P/ssleay32.dll"
  cp "$W/s0/"* "$P/wersje/$CUR/"
  printf 'Lokalizacja=Przedszkole testowe nr 99\nFolderPlikow=%s/pliki\nZrodloAktualizacji=http://127.0.0.1:%s\nAdresRaportow=brak\n' "$P" "$PORT" > "$P/ustawienia.ini"
}
uruchom() {  # uruchom P sekundy [argumenty]
  local P=$1 t=$2; shift 2
  { (cd "$P" && HOME="$P/home" STUBLOG="$P/atrapa.log" timeout -s KILL "$t" mono "$P/CzytnikOdbic.exe" "$@" >>"$P/mono.log" 2>&1); } 2>/dev/null
}
zabij() { pkill -9 -f "$1/CzytnikOdbic.exe" 2>/dev/null; sleep 1; }

# 0. prawdziwa biblioteka wydania
P=$W/S0; folder "$P"; cp "$W/bud/CzytnikOdbic.Logika.dll" "$P/wersje/$CUR/"; rm -f "$P/wersje/$CUR/CzytnikOdbic.Logika.dll.config"
uruchom "$P" 15
sprawdz "0. biblioteka wydania $CUR wczytana przez plik startowy" "zawiera '$P/dziennik.txt' 'musi działać jako 32-bitowy'"

# 1. czysta instalacja
P=$W/S1; folder "$P"; uruchom "$P" 45
sprawdz "1. start wersji $CUR" "zawiera '$P/dziennik.txt' 'Start programu v$CUR '"
sprawdz "1. czytnik wyszukany i zapisany" "zawiera '$P/czytniki.txt' '544652177;127.0.0.1'"
sprawdz "1. polaczenie z czytnikiem" "zawiera '$P/atrapa.log' 'BS_OpenSocket 127.0.0.1 1471'"

# 2. aktualizacja z pobranego pliku
mono "$W/instaluj.exe" "$P/wersje/$CUR/CzytnikOdbic.Logika.dll" "$W/pak1.zip" "$P" "$CUR" > "$P/instaluj.log" 2>&1
sprawdz "2. instalacja $N1 z paczki" "zawiera '$P/instaluj.log' 'ZAINSTALOWANO $N1'"
sprawdz "2. exe nietkniety" "cmp -s '$P/CzytnikOdbic.exe' '$W/bud/CzytnikOdbic.exe'"
cp "$W/dllmap.config" "$P/wersje/$N1/CzytnikOdbic.Logika.dll.config"
mono "$W/instaluj.exe" "$P/wersje/$CUR/CzytnikOdbic.Logika.dll" "$W/pak1.zip" "$P" "$N1" > "$P/instaluj2.log" 2>&1
sprawdz "2. ta sama wersja odrzucona" "zawiera '$P/instaluj2.log' 'ODMOWA'"
: > "$P/dziennik.txt"; uruchom "$P" 45 /restart
sprawdz "2. po restarcie dziala $N1" "zawiera '$P/dziennik.txt' 'Start programu v$N1 '"
sprawdz "2. nowa wersja potwierdzona" "[ ! -e '$P/wersje/proba.txt' ]"
sprawdz "2. dymek po aktualizacji pokazany" "[ ! -e '$P/zaktualizowano.txt' ]"
sprawdz "2. ustawienia zostaly" "zawiera '$P/ustawienia.ini' 'Przedszkole testowe nr 99'"

# 3. zepsuta wersja -> powrot
mono "$W/instaluj.exe" "$P/wersje/$N1/CzytnikOdbic.Logika.dll" "$W/pak2.zip" "$P" "$N1" > "$P/instaluj3.log" 2>&1
: > "$P/dziennik.txt"; uruchom "$P" 20 /restart; sleep 15
sprawdz "3. zepsuta $N2 odrzucona" "zawiera '$P/wersje/odrzucone.txt' '$N2'"
sprawdz "3. plik startowy sam uruchomil $N1" "zawiera '$P/dziennik.txt' 'Start programu v$N1 '"
sprawdz "3. informacja o powrocie" "zawiera '$P/dziennik.txt' 'Wersja $N2 nie uruchomila sie - przywrocono wersje $N1'"
sprawdz "3. stare wersje posprzatane" "[ ! -d '$P/wersje/$CUR' ]"
zabij "$P"

# 4. brak potwierdzenia przez 3 starty
P=$W/S4; folder "$P"
mono "$W/instaluj.exe" "$P/wersje/$CUR/CzytnikOdbic.Logika.dll" "$W/pak1.zip" "$P" "$CUR" > /dev/null 2>&1
cp "$W/dllmap.config" "$P/wersje/$N1/CzytnikOdbic.Logika.dll.config"
for i in 1 2 3; do uruchom "$P" 10; done
sprawdz "4. po 3 startach $N1 dalej na probie" "zawiera '$P/wersje/proba.txt' '$N1;3'"
uruchom "$P" 10
sprawdz "4. czwarty start: powrot do $CUR" "[ \"\$(grep 'Start programu' '$P/dziennik.txt' | tail -1 | grep -c 'v$CUR ')\" = 1 ]"
sprawdz "4. $N1 odrzucona" "zawiera '$P/wersje/odrzucone.txt' '$N1'"

# 5. pelna paczka nad stara instalacja
P=$W/S5; rm -rf "$P"; mkdir -p "$P/home" "$P/pliki"
printf 'stary exe' > "$P/CzytnikOdbic.exe"; printf 'x' > "$P/CzytnikOdbic.old.exe"
printf 'Lokalizacja=Przedszkole nr 99 (stara wersja)\nFolderPlikow=%s/pliki\nAdresRaportow=brak\nZrodloAktualizacji=brak\n' "$P" > "$P/ustawienia.ini"
printf '544652177;127.0.0.1;Wejscie glowne\n' > "$P/czytniki.txt"; printf '2026-12-17' > "$P/stan.txt"
cp "$P/ustawienia.ini" "$P/czytniki.txt" "$P/stan.txt" "$W/"
mkdir -p "$P/wersje/$CUR"; cp "$W/bud/CzytnikOdbic.exe" "$W/bud/CzytnikOdbic.exe.config" "$P/"; touch "$P/BS_SDK.dll" "$P/libeay32.dll" "$P/ssleay32.dll"
cp "$W/s0/"* "$P/wersje/$CUR/"
uruchom "$P" 40
sprawdz "5. start po rozpakowaniu" "zawiera '$P/dziennik.txt' 'Start programu v$CUR '"
sprawdz "5. stare *.old.exe usuniete" "[ ! -e '$P/CzytnikOdbic.old.exe' ]"
sprawdz "5. ustawienia bez zmian" "cmp -s '$P/ustawienia.ini' '$W/ustawienia.ini'"
sprawdz "5. nazwa czytnika zostala" "zawiera '$P/czytniki.txt' 'Wejscie glowne'"

# 6. sprawdzenie nowej wersji (2 minuty po starcie)
if [ "${1:-}" = "pelna" ]; then
  P=$W/S6; folder "$P"; uruchom "$P" 185
  sprawdz "6. wykryta nowa wersja $N1 (aktualizacja.txt)" "zawiera '$P/dziennik.txt' 'Dostepna nowa wersja $N1 (dziala $CUR)'"
fi

if [ $BLEDY -eq 0 ]; then echo "SYMULACJA OK"; rm -rf "$W"; exit 0; fi
echo "SYMULACJA: bledow $BLEDY (pliki w $W)"; exit 1
