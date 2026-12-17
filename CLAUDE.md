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

- **Nie zmieniaj niczego w folderze `wydania/` ani nie wypychaj na `main` bez wyraźnej zgody.**
  Pracuj na gałęzi roboczej, a o scaleniu decyduje właściciel.
- Paczki nie są podpisane, a automatyczny powrót do poprzedniej wersji nie istnieje.
  Błąd w wydaniu może wyłączyć program we wszystkich placówkach i nie naprawi się sam.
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
- Biblioteki DLL (`BS_SDK.dll`, OpenSSL 1.0.2u 32-bit) **nie są w repozytorium** (licencja Suprema).
  W środowisku Linux nie da się uruchomić programu ani zbudować instalatora. Kod można najwyżej
  skompilować kontrolnie (np. Mono `mcs`). Testy z czytnikami robi właściciel na Windows.

## Pliki

| Plik | Zawartość |
|---|---|
| `src/Rdzen.cs` | wersja (`Wer`), dziennik, ustawienia (`ustawienia.ini`), rejestr czytników (`czytniki.txt`), wywołania SDK Suprema, odczyt zdarzeń, format CSV |
| `src/Program.cs` | start, instalacja/odinstalowanie, aktualizacje, diagnostyka, ikona w zasobniku (`Zasobnik`), harmonogram pobierania |
| `src/Okna.cs` | okna: ustawienia, zakres dni, okno tekstowe, zmiana adresu IP |
| `src/Siec.cs` | odczyt i zmiana adresu IP czytnika (UDP po ID albo TCP) |
| `src/Zegar.cs` | ochrona przed cofniętą datą komputera (czas z internetu, `najpozniejszy_czas.txt`) |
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
3. Właściciel kompiluje na Windows (polecenie w README) i testuje z czytnikiem.
4. W folderze `wydania/` (tylko za zgodą właściciela):
   - dodać `Czytnik-odbic-vX.Y.zip` (`CzytnikOdbic.exe`, `WERSJE.txt`, `Instrukcja.pdf`),
   - zmienić `najnowsza.txt` na nazwę nowej paczki,
   - podmienić `CzytnikOdbic-Instalator.exe` i `Czytnik-odbic-pelny.zip`.
5. Numer w nazwie paczki musi być równy wersji w pliku exe. Inaczej aktualizacja się nie wykona.

## Wiedza z wcześniejszych rozmów (do uzupełnienia przez właściciela)

<!-- Ustalenia, których nie widać w kodzie: zachowanie czytników w konkretnych placówkach,
     wymagania programu obecności, pomysły odrzucone i powody, plany na kolejne wersje. -->

- 
