# CLAUDE.md – wskazówki do pracy nad programem „Czytnik odbić”

## Czym jest program

Program dla przedszkoli (CUW Bytom). Działa w zasobniku systemowym Windows. Pilnuje czytników kart
Suprema (BioStar 1, przez `BS_SDK.dll`). Codziennie zapisuje odbicia do pliku CSV w formacie
eksportu BioStara (np. `9grudzien2026.csv`), który wczytuje program obecności. Zastępuje BioStar.
Program jest zainstalowany w wielu placówkach, a obsługują go osoby nietechniczne.

## Najważniejsze: każde wydanie dociera do wszystkich placówek

Od wersji 2.10 program **nie aktualizuje się sam** (antywirusy, np. Norton, uznawały samodzielne
pobieranie i podmianę pliku za zachowanie wirusa). Co 12 godzin (i 2 minuty po starcie) czyta tylko
plik z gałęzi `main` na GitHubie (`src/Aktualizacja.cs`): od 2.11 `wydania/aktualizacja.txt`
(nazwa `Czytnik-odbic-aktualizacja-vX.Y.zip`), wersja 2.10 `wydania/najnowsza.txt`. Gdy wersja z nazwy paczki
jest wyższa od działającej, pokazuje dymek (najwyżej raz dziennie) i okno z przyciskami „Pobierz aktualizację”
(link do paczki aktualizacji, pobiera przeglądarka) i „Zainstaluj z pobranego pliku…”.
Właściciel dodatkowo informuje placówki e-mailem. Dlatego:

- **Przed każdym wydaniem zapytaj właściciela: „Wydać wersję X.Y?”**, podając krótko, co się zmienia.
  Dopiero po wyraźnym „tak” w tej samej rozmowie wypchnij wydanie **prosto na `main`** (bez pull
  requestu). Zgoda dotyczy tylko jednego, konkretnego wydania, a nie kolejnych.
  Do tego czasu pracuj na gałęzi roboczej i nie zmieniaj `wydania/` na `main`.
- Zmiana `najnowsza.txt` wywołuje dymek we wszystkich placówkach, a w programach 2.9 i starszych
  **automatyczną aktualizację** do wskazanej paczki. Dlatego `najnowsza.txt` zmieniaj na końcu.
- **Od 2.11 (stały plik startowy):** `CzytnikOdbic.exe` to stały program startowy (`src/Start/Start.cs`, wersja 1.0.0.0),
  którego aktualizacje nie zmieniają. Program to `wersje\X.Y\CzytnikOdbic.Logika.dll`; plik startowy wybiera najwyższą
  nieodrzuconą wersję i wywołuje `CzytnikOdbic.Wejscie.Uruchom(string[])`. Aktualizacja z pliku (`src/Instalator.cs`)
  wypakowuje tylko bibliotekę (i `WERSJE.txt`, `Instrukcja.pdf`) do nowego folderu, zapisuje próbę (`wersje\proba.txt`)
  i uruchamia program ponownie (`/restart`). Nowa wersja potwierdza się po pierwszym sprawdzeniu czytników; bez tego
  po 3 uruchomieniach albo przy wyjątku na starcie plik startowy ją odrzuca (`odrzucone.txt`, `przywrocono.txt`).
  **Nie zmieniaj** nazw plików i folderów w `src/Start/Wersje.cs`, nazwy typu `CzytnikOdbic.Wejscie`, sygnatury
  `Uruchom` ani pliku `.config`: plik startowy w placówkach zostaje taki, jaki był w pełnej paczce.
  Zmiana pliku startowego wymaga ponownego rozpakowania pełnej paczki we wszystkich placówkach.
- **Stan z wydania 2.10:** `najnowsza.txt` jest celowo „zamrożony” na `Czytnik-odbic-v2.6.zip`, czyli najniższej
  wersji w terenie. Programy 2.6–2.9 aktualizują się tylko do wersji wyższej od własnej, więc nic nie pobierają sami
  (antywirusy uznawały to za zachowanie wirusa). Wersja 2.9 prawdopodobnie nigdzie nie działa (arkusz z 18.12: tylko 2.6 i 2.8).
  Placówki instalują 2.10 ręcznie z `Czytnik-odbic-pelny.zip` po e-mailu właściciela. Nie ustawiaj `najnowsza.txt` na
  nowszą paczkę bez zgody właściciela: wywoła to samoaktualizację starych programów.
  Od 2.11 nowe wydania ogłasza się w `aktualizacja.txt`, a `najnowsza.txt` zostaje na `v2.6` (2.10 i starsze nie
  dostaną dymka; przejście z nich na 2.11 to jednorazowe rozpakowanie pełnej paczki po e-mailu).
- Nie da się już naprawić błędnej wersji zdalnie: placówki muszą ją zainstalować ręcznie. Przed wydaniem
  dokładnie testuj i proponuj właścicielowi test na Windows.
- Paczki i program nie są podpisane cyfrowo (certyfikat jest płatny). Antywirusy mogą go blokować;
  dokument „Czytnik odbić – wyjątki w antywirusie (dla informatyka)” w Claude Docs opisuje, co dodać do wyjątków.
- **Zgodność z wersją 2.9:** program 2.9 aktualizuje się jeszcze sam do 2.10 i pilnuje tego 5 minut.
  Po aktualizacji nowa wersja musi zapisać `uruchomiono_ok.txt` z numerem swojej wersji z `AssemblyVersion`
  (`src/Potwierdzenie.cs`, wywołanie w `Zasobnik.Tik` po pierwszym sprawdzeniu czytników, gdy program
  uruchomiono z parametrem `/poaktualizacji`). Bez tego 2.9 cofa aktualizację i blokuje wersję. Nie zmieniaj
  nazwy pliku, formatu ani warunku zapisu, dopóki w placówkach mogą być programy 2.9. Numery w `Rdzen.cs`
  muszą się zgadzać (pilnuje tego test `TestWersjaProgramuZgodnaZWer`). Program sprząta też pliki
  `*.old.exe` po dawnych aktualizacjach i pokazuje dymek, gdy jest `zaktualizowano.txt` (zapisuje go 2.9).
- Pełna paczka rozpakowana nad folderem programu nadpisuje `CzytnikOdbic.exe`, biblioteki DLL, `WERSJE.txt`
  i `Instrukcja.pdf` i dodaje `wersje\X.Y`, a ustawienia (`ustawienia.ini`, `czytniki.txt`, `stan.txt`)
  zostają. Nowa wersja musi więc uruchamiać się na danych starych wersji, a nowe ustawienia mają mieć
  bezpieczną wartość domyślną.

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

Środowisko „czytnik-odbic” instaluje `mono-mcs` i `mono-devel` (i `nsis`, który nie jest już potrzebny).
Gdyby ich brakowało: `apt-get install -y mono-mcs mono-devel`. Pliki pośrednie buduj poza repozytorium.

```bash
tests/buduj48.sh /tmp/wynik   # CzytnikOdbic.exe (+ .config) i CzytnikOdbic.Logika.dll
```

Listę plików źródłowych mają `tests/buduj48.sh`, `tests/uruchom.sh` i README (polecenia `csc.exe`).

Nie ma już instalatora. Biblioteki `BS_SDK.dll`, `libeay32.dll`, `ssleay32.dll` do paczki wypakuj
z poprzedniego `wydania/Czytnik-odbic-pelny.zip`.

**Wydanie buduj poleceniem `tests/buduj48.sh folder`**, a nie samym `mcs`. Mono ma nowsze przeciążenia
(np. `string.Split(char, StringSplitOptions)`, `TrimEnd(char)`), których nie ma w .NET Framework 4.8 w Windows.
Program zbudowany zwykłym `mcs` (wersja 2.9 i pierwsza 2.10) uruchamia się w Mono, a w Windows kończy się błędem
„Nie odnaleziono metody ... String.Split(Char, StringSplitOptions)”. Skrypt pobiera biblioteki odniesienia .NET 4.8
z nuget.org (host `api.nuget.org`) do `/tmp/ref48` i kompiluje względem nich.
Kompilacja bez błędów i ostrzeżeń jest warunkiem wydania.

Testy (logika niezależna od okien, `tests/Testy.cs`): `tests/uruchom.sh`. Wynik `WSZYSTKIE TESTY OK`
i kod wyjścia 0 są warunkiem wydania.

Symulacja programu (`tests/symulacja.sh`, ok. 4 min; `tests/symulacja.sh pelna` dodaje sprawdzenie nowej wersji, +3 min):
prawdziwy plik startowy uruchamia program w Mono na wirtualnym ekranie (Xvfb) z atrapą czytnika
(`tests/symulacja/atrapa_bs_sdk.c`). Sprawdza start, wyszukanie czytnika, aktualizację z pliku, powrót z zepsutej
wersji, powrót po 3 startach bez potwierdzenia i rozpakowanie pełnej paczki nad starą instalacją. Wynik
`SYMULACJA OK` jest warunkiem wydania, bo właściciel zwykle nie może testować na Windows. Symulacja nie sprawdza
SmartScreen, antywirusów, okien ani prawdziwych czytników: zmiany w tych obszarach opisz właścicielowi jako ryzyko.
Nowe pliki w `src/` dopisuj do `tests/buduj48.sh`, `tests/symulacja.sh`,
`tests/uruchom.sh` i poleceń `csc.exe` w README.

## Pliki

| Plik | Zawartość |
|---|---|
| `src/Rdzen.cs` | wersja (`Wer`), dziennik, ustawienia (`ustawienia.ini`), rejestr czytników (`czytniki.txt`), wywołania SDK Suprema, odczyt zdarzeń, format CSV |
| `src/Program.cs` | start, autostart/odinstalowanie, diagnostyka, ikona w zasobniku (`Zasobnik`), harmonogram pobierania, dymek o nowej wersji |
| `src/Okna.cs` | okna: ustawienia, zakres dni, okno tekstowe, zmiana adresu IP, instrukcja aktualizacji (`OknoAktualizacji`) |
| `src/Siec.cs` | odczyt i zmiana adresu IP czytnika (UDP po ID albo TCP) |
| `src/Zegar.cs` | ochrona przed cofniętą datą komputera (czas z internetu, `najpozniejszy_czas.txt`) |
| `src/Aktualizacja.cs` | sprawdzenie nowej wersji (`aktualizacja.txt`), tekst instrukcji aktualizacji, linki do paczek |
| `src/Start/Start.cs`, `src/Start/Wersje.cs` | stały plik startowy `CzytnikOdbic.exe`: wybór wersji z `wersje\`, próba nowej wersji i powrót do poprzedniej (`Wersje.cs` jest też w bibliotece) |
| `src/Start/CzytnikOdbic.exe.config` | `loadFromRemoteSources`, żeby biblioteka pobrana z internetu dała się załadować |
| `src/Instalator.cs` | instalacja aktualizacji z pobranego pliku ZIP do `wersje\X.Y`, sprzątanie starych wersji |
| `paczki/JAK-ZAINSTALOWAC.txt` | instrukcja w pełnej paczce |
| `src/Potwierdzenie.cs` | potwierdzenie startu dla strażnika wersji 2.9 (`uruchomiono_ok.txt`) |
| `tests/` | testy logiki bez okien (`tests/uruchom.sh`), budowa wydania (`tests/buduj48.sh`), symulacja programu (`tests/symulacja.sh`) |
| `src/Raporty.cs` | raporty stanu do arkusza monitoringu Google (bez odbić i numerów kart) |
| `monitoring/Monitoring-Kod.gs` | Google Apps Script arkusza monitoringu |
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

1. Numer wersji zmienić we wszystkich miejscach: `src/Rdzen.cs` (`AssemblyVersion`, `AssemblyFileVersion`,
   `Wer.Wersja`, `Wer.Data`). Test `TestWersjaProgramuZgodnaZWer` pilnuje zgodności.
2. Dopisać wpis na górze `WERSJE.txt`. W razie potrzeby zaktualizować `Instrukcja.pdf`.
3. Zbudować program przez `tests/buduj48.sh` (sekcja „Budowa w Claude Code”), uruchomić `tests/uruchom.sh`
   i `tests/symulacja.sh`.
4. Przygotować pliki w folderze `wydania/` poleceniem `tests/paczki.sh wydania` (buduje obie paczki, sprawdza
   zgodność z .NET 4.8 i bierze biblioteki czytnika z pełnej paczki na `main`):
   - `Czytnik-odbic-aktualizacja-vX.Y.zip` – bez podfolderu i **bez pliku exe**: `CzytnikOdbic.Logika.dll`,
     `WERSJE.txt`, `Instrukcja.pdf`,
   - `Czytnik-odbic-pelny.zip` – bez podfolderu: `CzytnikOdbic.exe`, `CzytnikOdbic.exe.config`,
     `wersje/X.Y/CzytnikOdbic.Logika.dll`, 3 biblioteki DLL (z poprzedniej pełnej paczki), `WERSJE.txt`,
     `Instrukcja.pdf`, `JAK-ZAINSTALOWAC.txt` (z `paczki/`). Plik startowy `paczki.sh` bierze bajt w bajt z poprzedniej paczki (zaufanie antywirusów),
     chyba że świadomie go zmieniamy (`NOWY_START=1`),
   - nie robić już `Czytnik-odbic-vX.Y.zip` i nie zmieniać `najnowsza.txt` (zostaje `Czytnik-odbic-v2.6.zip`),
   - `aktualizacja.txt` z nazwą nowej paczki aktualizacji – zmienić **na końcu**, bo ta zmiana wywołuje dymek w placówkach.
5. Sprawdzić: numer w nazwie paczki = wersja biblioteki, paczki dają się otworzyć, a każde odwołanie w exe i bibliotece
   istnieje w .NET 4.8 (sprawdzenie Mono.Cecil względem `/tmp/ref48`).
6. Zapytać właściciela „Wydać wersję X.Y?” i po „tak” wypchnąć na `main` jednym commitem
   `Wydanie X.Y: opis`. Potem sprawdzić, że
   `https://raw.githubusercontent.com/raczkap-code/czytnik-odbic/main/wydania/aktualizacja.txt`
   wskazuje nową paczkę. Właściciel informuje placówki e-mailem.

## Wiedza z wcześniejszych rozmów

Zebrane z historii wersji (`WERSJE.txt`), instrukcji, dokumentów w Claude Docs i rozmów w Claude Code.
Rozmów z czatu Claude nie da się odczytać: to, czego tu brakuje, dopisuje właściciel.

### Skąd program

- Od grudnia 2026 BioStar 1 nie działa przy bieżącej dacie. Awaryjnie uruchamiano go z przestawioną
  datą komputera (6 grudnia) – dokument „Instrukcja: awaryjne pobieranie odbić z BioStara”
  (Claude Docs, 2026-12-09). Czytnik odbić zastępuje BioStar od wersji 1.0 (2026-12-11).
- Wersje 1.x były w PowerShellu. Od 2.0 jest jeden plik `CzytnikOdbic.exe` w C#. Od 2.5 nie ma żadnych
  wywołań PowerShella, bo Windows Defender na Windows 11 uznawał instalator za podejrzany.
- Exe nie jest podpisany cyfrowo. Przy pierwszym uruchomieniu pojawia się okno SmartScreen
  („Więcej informacji” → „Uruchom mimo to”), co opisuje instrukcja. Od 2.10 nie ma instalatora NSIS (też
  bywał blokowany); instalacja to rozpakowanie `Czytnik-odbic-pelny.zip` do `C:\Odbicia`.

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
- Instalacja: `Czytnik-odbic-pelny.zip` rozpakowany do `C:\Odbicia` (od 2.6 równolegle z instalatorem, od 2.10 jedyna droga).

### Aktualizacje i monitoring

- Do 2.1 aktualizacje szły z folderu Nextcloud UM Bytom z hasłem. Od 2.2 źródłem jest GitHub bez hasła.
  Od 2.10 nie ma samoaktualizacji ani obsługi Nextclouda i folderów; zostaje tylko odczyt `najnowsza.txt`
  (ustawienie `ZrodloAktualizacji` = adres https lub `brak`, bez zmiany w oknie ustawień).
- Monitoring: arkusz Google ze skryptem `monitoring/Monitoring-Kod.gs` (zakładki „Stan placówek”
  i „Raporty”, e-mail z problemami o 7:00). Klucz `KLUCZ` musi być taki sam w skrypcie i w programie.
  Raport nie może zawierać odbić ani numerów kart.

### Dokumenty

- Instrukcja obsługi powstaje w Claude Docs („Czytnik odbić – instrukcja obsługi”). Zmiany wprowadza
  się tam, a potem eksportuje PDF (A4) do `Instrukcja.pdf`. Nie edytuj samego PDF.
- `Instrukcja.pdf` trafia do placówek tylko w paczce wydania.

### Antywirusy (grudzień 2026)

- Antywirusy blokują program: w dashboardzie są notatki o nr 15 (Norton, ma przyjechać informatyk) i nr 52
  („antywirus blokuje program”). Główna przyczyna to niepodpisany, nieznany plik z zachowaniem „pobierz
  i podmień się sam”. Podpisanie certyfikatem odrzucono, bo jest płatne.
- Rozważone i odrzucone: **Zero Install** (to też automatyczne aktualizacje, wymaga instalacji klienta na każdym
  komputerze i przeniesienia danych programu z folderu obok `.exe`), **SignPath Foundation** (darmowy podpis dla
  projektów open source; blokują: brak licencji OSI w repozytorium, własnościowy `BS_SDK.dll`, wymóg budowania
  w zewnętrznym CI z ręcznym zatwierdzaniem, wymóg polityki prywatności i opcji wyłączenia raportów).
- Zrobione w 2.10: brak samoaktualizacji i brak instalatora NSIS. Dokument dla informatyka z wyjątkami
  jest w Claude Docs („Czytnik odbić – wyjątki w antywirusie (dla informatyka)”).
- Pomysły niezrealizowane: ikona i manifest aplikacji w pliku exe, budowa kompilatorem Microsoft `csc.exe`
  zamiast Mono (porównać wyniki na virustotal.com), zgłaszanie fałszywych alarmów producentom, pytanie
  do SignPath (support@signpath.io), czy projekt zależny od własnościowego SDK się kwalifikuje.
- Placówka nr 33 (instalacja 17.12): program znajduje czytnik 544652177 pod 192.168.1.113, ale nie łączy się
  (TCP 1471; przypuszczalnie inna sieć lub zapora). Uruchamia program z folderu Pobrane. Sprawdzić przez szybką pomoc.

### Ustalenia z Claude Code (grudzień 2026)

- Wydania: Claude przygotowuje całość, pyta „Wydać wersję X.Y?” i po „tak” wysyła prosto na `main`.
- Wersja 2.9 miała automatyczny powrót do poprzedniej wersji po nieudanej aktualizacji. W 2.10 usunięto go razem
  z samoaktualizacją (zostało tylko potwierdzenie startu dla strażnika 2.9, `src/Potwierdzenie.cs`).
- Odłożone: podpisywanie paczek, globalna obsługa nieoczekiwanych błędów.

### Do uzupełnienia przez właściciela

<!-- Czego nie da się odczytać z plików: wymagania programu obecności (nazwa, sposób wczytywania CSV),
     czytniki o nietypowym zachowaniu, pomysły odrzucone na czacie i powody,
     plany na kolejne wersje. -->

- 
