# CLAUDE.md – wskazówki do pracy nad programem „Czytnik odbić”

## Czym jest program

Program dla przedszkoli (CUW Bytom). Działa w zasobniku systemowym Windows. Pilnuje czytników kart
Suprema (BioStar 1, przez `BS_SDK.dll`). Codziennie zapisuje odbicia do pliku CSV w formacie
eksportu BioStara (np. `9grudzien2026.csv`), który wczytuje program obecności. Zastępuje BioStar.
Program jest zainstalowany w wielu placówkach, a obsługują go osoby nietechniczne.

## Najważniejsze: każde wydanie trafia od razu do wszystkich placówek

Zainstalowane programy co 12 godzin (i 2 minuty po starcie) czytają
`wydania/najnowsza.txt` z gałęzi `main` na GitHubie i same się aktualizują (`src/Program.cs`,
klasa `Aktualizacja`). Dlatego:

- **Przed każdym wydaniem zapytaj właściciela: „Wydać wersję X.Y?”**, podając krótko, co się zmienia.
  Dopiero po wyraźnym „tak” w tej samej rozmowie wypchnij wydanie **prosto na `main`** (bez pull
  requestu). Zgoda dotyczy tylko jednego, konkretnego wydania, a nie kolejnych.
  Do tego czasu pracuj na gałęzi roboczej i nie zmieniaj `wydania/` na `main`.
- Paczki nie są podpisane.
- **Automatyczny powrót do poprzedniej wersji** (`src/Powrot.cs`, od wersji 2.9): po aktualizacji stara
  wersja zostaje jako strażnik i czeka 5 minut, aż nowa zapisze `uruchomiono_ok.txt` (po pierwszym
  sprawdzeniu czytników). Bez potwierdzenia przywraca pliki z `poprzednia_wersja\`, blokuje złą wersję
  (`zablokowana_wersja.txt`) i uruchamia się ponownie. Chroni tylko przed wersją, która nie startuje;
  błąd ujawniający się później nadal trafi do wszystkich placówek. Chroni aktualizacje wykonywane
  przez wersję, która ma ten mechanizm (czyli dopiero przejście z 2.9 na wyższą). Zamknięcie Windows
  lub wylogowanie przed potwierdzeniem nie powoduje powrotu. Luka: jeśli komputer zostanie wtedy
  uruchomiony ponownie, a nowa wersja nie startuje, autostart uruchamia ją bez strażnika. Potwierdzenie
  zawiera wersję z `AssemblyVersion`, więc numery w `Rdzen.cs` muszą się zgadzać (pilnuje tego test
  `TestWersjaProgramuZgodnaZWer`). Nie zmieniaj nazw
  tych plików ani znaczenia potwierdzenia bez zachowania zgodności ze starszymi strażnikami.
- Aktualizacja podmienia tylko `CzytnikOdbic.exe`, `WERSJE.txt` i `Instrukcja.pdf`.
  Zmiana bibliotek DLL wymaga ponownej instalacji w placówkach.
- Nowa wersja musi się uruchamiać na danych starych wersji (`ustawienia.ini`, `czytniki.txt`,
  `stan.txt` itd.). Nowe ustawienia muszą mieć bezpieczną wartość domyślną.

## Technologia i ograniczenia

- C# dla **.NET Framework 4.x** (4.8, wbudowany w Windows 10/11), **32-bit (x86)**, bo wymaga
  tego `BS_SDK.dll`. WinForms. Nie używaj nowszych funkcji języka ani bibliotek spoza .NET
  Framework. Nie dodawaj pakietów NuGet: program kompiluje się wprost `csc.exe` (polecenie w README).
- Bez PowerShella, skryptów `.ps1` i `.bat`. Windows Defender traktował je jako podejrzane (wersja 2.5).
- Program nie wymaga uprawnień administratora: autostart przez rejestr użytkownika, folder `C:\Odbicia`.
- Tylko jedna kopia programu na komputerze (mutex `Global\CzytnikOdbicTray`).
- Biblioteki DLL (`BS_SDK.dll`, `libeay32.dll`, `ssleay32.dll` – OpenSSL 1.0.2u 32-bit) **nie są
  w repozytorium jako osobne pliki** (licencja Suprema). Są w paczce `wydania/Czytnik-odbic-pelny.zip`.
- Programu nie da się tu uruchomić (Windows, czytniki w sieci placówki). Testy z czytnikami może zrobić
  tylko właściciel na Windows. Przed wydaniem zaproponuj test, jeśli zmiana dotyczy komunikacji
  z czytnikiem, zegara, sieci albo formatu CSV.

## Budowa w Claude Code (Linux)

Środowisko „czytnik-odbic” instaluje `mono-mcs`, `mono-devel` i `nsis`. Gdyby ich brakowało:
`apt-get install -y mono-mcs mono-devel nsis`. Pliki pośrednie buduj poza repozytorium.

```bash
# program (to samo co csc.exe z README; wynik zgodny z dotychczasowymi wydaniami)
mcs -target:winexe -platform:x86 -optimize+ -out:CzytnikOdbic.exe \
  -r:System.IO.Compression.dll -r:System.IO.Compression.FileSystem.dll \
  -r:System.Windows.Forms.dll -r:System.Drawing.dll \
  src/Rdzen.cs src/Okna.cs src/Program.cs src/Raporty.cs src/Zegar.cs src/Siec.cs src/Powrot.cs

# instalator: do instalator/pliki/ (folder w .gitignore) trafiaja CzytnikOdbic.exe, WERSJE.txt,
# Instrukcja.pdf oraz BS_SDK.dll, libeay32.dll, ssleay32.dll wypakowane z poprzedniego
# wydania/Czytnik-odbic-pelny.zip; potem w folderze instalator/:
makensis -DWERSJA=X.Y Instalator.nsi     # wynik: instalator/CzytnikOdbic-Instalator.exe
```

Kompilacja bez błędów i ostrzeżeń jest warunkiem wydania.

Testy (logika niezależna od okien, `tests/Testy.cs`): `tests/uruchom.sh`. Wynik `WSZYSTKIE TESTY OK`
i kod wyjścia 0 są warunkiem wydania. Nowe pliki w `src/` dopisuj do obu poleceń kompilacji
(tu i w README).

## Pliki

| Plik | Zawartość |
|---|---|
| `src/Rdzen.cs` | wersja (`Wer`), dziennik, ustawienia (`ustawienia.ini`), rejestr czytników (`czytniki.txt`), wywołania SDK Suprema, odczyt zdarzeń, format CSV |
| `src/Program.cs` | start, instalacja/odinstalowanie, aktualizacje, diagnostyka, ikona w zasobniku (`Zasobnik`), harmonogram pobierania |
| `src/Okna.cs` | okna: ustawienia, zakres dni, okno tekstowe, zmiana adresu IP |
| `src/Siec.cs` | odczyt i zmiana adresu IP czytnika (UDP po ID albo TCP) |
| `src/Zegar.cs` | ochrona przed cofniętą datą komputera (czas z internetu, `najpozniejszy_czas.txt`) |
| `src/Powrot.cs` | powrót do poprzedniej wersji: blokada złej wersji, kopia plików, strażnik |
| `tests/` | testy logiki bez okien (`tests/uruchom.sh`) |
| `src/Raporty.cs` | raporty stanu do arkusza monitoringu Google (bez odbić i numerów kart) |
| `monitoring/Monitoring-Kod.gs` | Google Apps Script arkusza monitoringu |
| `instalator/Instalator.nsi` | instalator NSIS |
| `WERSJE.txt` | historia zmian, którą widzą użytkownicy |
| `Instrukcja.pdf` | instrukcja obsługi dla placówek |

## Konwencje

- Komentarze w kodzie, wpisy dziennika (`Dziennik.Log`) i `WERSJE.txt` piszemy **po polsku, bez znaków
  diakrytycznych**. Teksty widoczne dla użytkownika (okna, dymki, menu) piszemy po polsku
  **ze znakami diakrytycznymi**.
- Komunikaty dla użytkownika mają być proste i mówić, co zrobić. Odbiorcami są pracownicy przedszkoli.
- Błędy w pracy automatycznej idą do dziennika i dymka, a nie do okien blokujących pracę.
- Dane osobowe (odbicia, numery kart) nie mogą wychodzić poza komputer placówki, także w raportach.
- Format pliku CSV musi zgadzać się z eksportem BioStara. Nie zmieniaj go bez potwierdzenia,
  że program obecności nadal go wczyta.
- Commity: `Wydanie X.Y: krótki opis` dla wydań, w innych przypadkach `Obszar: opis`.

## Lista kontrolna wydania X.Y

1. Numer wersji zmienić we wszystkich miejscach:
   `src/Rdzen.cs` (`AssemblyVersion`, `AssemblyFileVersion`, `Wer.Wersja`, `Wer.Data`)
   oraz domyślny `WERSJA` w `instalator/Instalator.nsi`.
2. Dopisać wpis na górze `WERSJE.txt`. W razie potrzeby zaktualizować `Instrukcja.pdf`.
3. Zbudować program i instalator (sekcja „Budowa w Claude Code”).
4. Przygotować pliki w folderze `wydania/`:
   - `Czytnik-odbic-vX.Y.zip` – pliki w podfolderze `Odbicia/`: `CzytnikOdbic.exe`, `WERSJE.txt`,
     `Instrukcja.pdf` (jak w poprzednich paczkach),
   - `Czytnik-odbic-pelny.zip` – bez podfolderu: `CzytnikOdbic.exe`, 3 biblioteki DLL, `WERSJE.txt`,
     `Instrukcja.pdf`, `JAK-ZAINSTALOWAC.txt` (przenieść z poprzedniej pełnej paczki),
   - nowy `CzytnikOdbic-Instalator.exe`,
   - `najnowsza.txt` z nazwą nowej paczki – zmienić **na końcu**, bo ta zmiana uruchamia aktualizacje.
5. Sprawdzić: numer w nazwie paczki = wersja w pliku exe (inaczej aktualizacja się nie wykona),
   a paczka da się otworzyć i zawiera `CzytnikOdbic.exe`.
6. Zapytać właściciela „Wydać wersję X.Y?” i po „tak” wypchnąć na `main` jednym commitem
   `Wydanie X.Y: opis`. Potem sprawdzić, że
   `https://raw.githubusercontent.com/raczkap-code/czytnik-odbic/main/wydania/najnowsza.txt`
   wskazuje nową paczkę.

## Wiedza z wcześniejszych rozmów

Zebrane z historii wersji (`WERSJE.txt`), instrukcji, dokumentów w Claude Docs i rozmów w Claude Code.
Rozmów z czatu Claude nie da się odczytać: to, czego tu brakuje, dopisuje właściciel.

### Skąd program

- Od grudnia 2026 BioStar 1 nie działa przy bieżącej dacie. Awaryjnie uruchamiano go z przestawioną
  datą komputera (6 grudnia) – dokument „Instrukcja: awaryjne pobieranie odbić z BioStara”
  (Claude Docs, 2026-12-09). Czytnik odbić zastępuje BioStar od wersji 1.0 (2026-12-11).
- Wersje 1.x były w PowerShellu. Od 2.0 jest jeden plik `CzytnikOdbic.exe` w C#. Od 2.5 nie ma żadnych
  wywołań PowerShella, bo Windows Defender na Windows 11 uznawał instalator za podejrzany.
- Instalator i exe nie są podpisane cyfrowo. Przy instalacji pojawia się okno SmartScreen
  („Więcej informacji” → „Uruchom mimo to”), co opisuje instrukcja.

### Czytniki Suprema

- Zdarzenia: `0x27/0x2F` = „Verify Success(Card Only)” – potwierdzone, tak wygląda każde odbicie karty.
  `0xD3`/`0xD4` (Socket Connected/Disconnected) rozpoznane. `0x8A` (Door Relay On?) do potwierdzenia
  na czytniku 19160 (`Opisy` w `src/Rdzen.cs`).
- Po zaniku prądu czytnik potrafi wrócić do adresu fabrycznego `192.168.0.1`, przez co kilka czytników
  ma ten sam adres. Od 2.7 program sam przywraca adres zapisany w `czytniki.txt` (`PrzywracajAdresy`).
- Po zaniku prądu czytnik traci też datę. Program poprawia zegar czytników i zmianę czasu letni/zimowy.
- Wersje 1.0/1.1 dopisywały nieistniejący „Czytnik 1” (ID 0). Od 1.4 jest pomijany – nie usuwaj tego warunku.
- BioStar może działać równolegle z programem (od 1.3). Gdy nie ma połączenia z czytnikiem, a BioStar
  działa, program tylko zapisuje to w dzienniku.

### Placówki i pracownicy

- Program działa w **39 placówkach**. Jedno złe wydanie dotyka wszystkich naraz.
- Placówki to przedszkola miejskie w Bytomiu. Numery: 2, 3, 4, 5, 8 (integracyjne), 9, 10, 12, 14, 15, 16, 18,
  20, 21, 24, 25, 29, 30, 31, 32, 33, 35, 36, 39, 40, 42, 43, 44, 45, 48, 49, 51, 52, 53, 54, 56, 58, 59, 63.
  Kontakty do nich są w dashboardzie „Czytniki odbić – stan placówek” (Claude), nie w repozytorium.
- Stan z 17 grudnia 2026 (arkusz monitoringu): raportuje 32 z 39 placówek. Nie raportują: 16, 29, 30, 32, 42, 43, 58
  (brak programu, brak internetu albo inna nazwa w raporcie). W nr 33 program nie łączy się z czytnikiem
  (192.168.1.113). Nazwy placówek w raportach są wpisywane ręcznie i różnią się zapisem, więc dopasowuj po numerze.
- Pracownicy cofają czasem datę w komputerze, np. do księgowania wstecz. Od 2.4 program wykrywa złą
  datę (czas z internetu, `najpozniejszy_czas.txt`) i wtedy nie zmienia zegara czytników ani nie pobiera
  złego dnia. Czytnika z dobrą datą nie cofa o więcej niż 15 minut (poza zmianą czasu).
- Brak pliku za weekend lub święto jest normalny (nikt nie odbijał karty). Po przerwie program nadrabia
  zaległe dni, każdy do osobnego pliku. Folder z plikami to zwykle `Odbicia` na pulpicie.
- Instalacja bez instalatora: `Czytnik-odbic-pelny.zip` rozpakowany do `C:\Odbicia` (od 2.6).

### Aktualizacje i monitoring

- Do 2.1 aktualizacje szły z folderu Nextcloud UM Bytom z hasłem. Od 2.2 źródłem jest GitHub bez hasła,
  a hasło usunięto z programu. Obsługa Nextclouda i folderu zostaje w kodzie (ustawienie
  `ZrodloAktualizacji`).
- Monitoring: arkusz Google ze skryptem `monitoring/Monitoring-Kod.gs` (zakładki „Stan placówek”
  i „Raporty”, e-mail z problemami o 7:00). Klucz `KLUCZ` musi być taki sam w skrypcie i w programie.
  Raport nie może zawierać odbić ani numerów kart.

### Dokumenty

- Instrukcja obsługi powstaje w Claude Docs („Czytnik odbić – instrukcja obsługi”). Zmiany wprowadza
  się tam, a potem eksportuje PDF (A4) do `Instrukcja.pdf`. Nie edytuj samego PDF.
- `Instrukcja.pdf` trafia do placówek tylko w paczce wydania.

### Ustalenia z Claude Code (grudzień 2026)

- Wydania: Claude przygotowuje całość, pyta „Wydać wersję X.Y?” i po „tak” wysyła prosto na `main`.
- Powrót do poprzedniej wersji: wybrano wariant 1 (awaria w pierwszych 5 minutach). Odłożone:
  wariant 2 (awarie w pierwszej dobie), podpisywanie paczek, globalna obsługa nieoczekiwanych błędów.
- Odłożone drobne uwagi z recenzji 2.9 (`src/Powrot.cs`):
  - dziennik pisze „brak kopii” także wtedy, gdy kopia nie dała się skopiować,
  - błąd kopii `WERSJE.txt` lub `Instrukcja.pdf` przerywa aktualizację,
  - nieudany powrót nie daje dymka ani wpisu w raporcie,
  - brak w dzienniku czasu do potwierdzenia startu,
  - przywrócona wersja zostawia nieużywany `uruchomiono_ok.txt`.

### Do uzupełnienia przez właściciela

<!-- Czego nie da się odczytać z plików: wymagania programu obecności (nazwa, sposób wczytywania CSV),
     czytniki o nietypowym zachowaniu, pomysły odrzucone na czacie i powody,
     plany na kolejne wersje. -->

- 
