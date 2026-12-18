# Czytnik odbić

Program dla przedszkoli: pilnuje czytników kart Suprema (BioStar 1) i codziennie zapisuje odbicia
w pliku CSV w formacie eksportu BioStara, który wczytuje program obecności. Zastępuje BioStar.

## Instalacja w placówce

Pobierz paczkę (zawsze najnowsza wersja):

**https://github.com/raczkap-code/czytnik-odbic/raw/main/wydania/Czytnik-odbic-pelny.zip**

Rozpakuj ją do folderu `C:\Odbicia` (nie do Pobranych) i uruchom `CzytnikOdbic.exe`. Przy pierwszym
uruchomieniu program prosi o nazwę przedszkola, wyszukuje czytniki i dodaje się do autostartu.
Szczegóły są w pliku `JAK-ZAINSTALOWAC.txt` w paczce. Instrukcja obsługi: [Instrukcja.pdf](Instrukcja.pdf).
Historia zmian: [WERSJE.txt](WERSJE.txt).

Jeśli antywirus blokuje program, informatyk powinien dodać folder `C:\Odbicia` do wyjątków.

## Aktualizacje

Program nie aktualizuje się sam i niczego nie pobiera. Co 12 godzin czyta tylko plik
`https://raw.githubusercontent.com/raczkap-code/czytnik-odbic/main/wydania/aktualizacja.txt`
(od 2.11; wersje 2.10 i starsze czytają `najnowsza.txt`) i gdy jest nowsza wersja, pokazuje dymek
oraz okno z przyciskami „Pobierz aktualizację” i „Zainstaluj z pobranego pliku…”.
Placówki są dodatkowo informowane e-mailem.

Od 2.11 `CzytnikOdbic.exe` jest stałym plikiem startowym (`src/Start`), który się nie zmienia.
Program to biblioteka `wersje\X.Y\CzytnikOdbic.Logika.dll`. Aktualizacja z pobranego pliku dodaje
nowy folder wersji i uruchamia program ponownie. Jeśli nowa wersja nie wystartuje albo nie sprawdzi
czytników w ciągu 3 uruchomień, plik startowy wraca do poprzedniej.

Nowa wersja X.Y = zmiany w folderze `wydania`:

- dodać `Czytnik-odbic-aktualizacja-vX.Y.zip` – paczka aktualizacji bez pliku exe:
  `CzytnikOdbic.Logika.dll`, `WERSJE.txt`, `Instrukcja.pdf`,
- podmienić `Czytnik-odbic-pelny.zip` – pełna paczka do instalacji i aktualizacji ze starszych wersji,
- zmienić `aktualizacja.txt` – jedna linia z nazwą paczki, np. `Czytnik-odbic-aktualizacja-v2.11.zip`.

`najnowsza.txt` zostaje na `Czytnik-odbic-v2.6.zip`: czytają go programy 2.10 i starsze, a wersje
2.6–2.9 same pobrałyby wskazaną nowszą paczkę.

## Budowa

Program: C# dla .NET Framework 4.8 (wbudowany w Windows 10/11), 32-bit (wymaga tego `BS_SDK.dll`).
W Windows (z folderu repozytorium):

```
set CSC=C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe
%CSC% /target:library /platform:x86 /optimize+ /out:CzytnikOdbic.Logika.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll src\Rdzen.cs src\Okna.cs src\Program.cs src\Raporty.cs src\Zegar.cs src\Siec.cs src\Aktualizacja.cs src\Potwierdzenie.cs src\Instalator.cs src\Start\Wersje.cs
%CSC% /target:winexe /platform:x86 /optimize+ /out:CzytnikOdbic.exe /r:System.Windows.Forms.dll src\Start\Start.cs src\Start\Wersje.cs
```

W Linuksie: `tests/buduj48.sh folder` (Mono względem bibliotek odniesienia .NET 4.8). Testy: `tests/uruchom.sh`.

Paczka `Czytnik-odbic-pelny.zip` zawiera `CzytnikOdbic.exe`, `CzytnikOdbic.exe.config`,
`wersje\X.Y\CzytnikOdbic.Logika.dll`, `BS_SDK.dll`, `libeay32.dll`, `ssleay32.dll`
(OpenSSL 1.0.2u, 32-bit), `WERSJE.txt`, `Instrukcja.pdf` i `JAK-ZAINSTALOWAC.txt` (źródło: `paczki/`).

## Monitoring placówek

Programy wysyłają raporty stanu (bez odbić i numerów kart) do arkusza Google przez skrypt
[`monitoring/Monitoring-Kod.gs`](monitoring/Monitoring-Kod.gs) wdrożony jako aplikacja internetowa.
Arkusz ma zakładki „Stan placówek” i „Raporty”; codziennie o 7:00 przychodzi e-mail z listą problemów.
