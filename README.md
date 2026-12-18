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

Od wersji 2.10 program nie aktualizuje się sam. Co 12 godzin czyta tylko plik
`https://raw.githubusercontent.com/raczkap-code/czytnik-odbic/main/wydania/najnowsza.txt`
i gdy jest nowsza wersja, pokazuje dymek oraz okno z instrukcją: pobierz tę samą paczkę
`Czytnik-odbic-pelny.zip` i rozpakuj ją do folderu programu (z zastąpieniem plików).
Placówki są dodatkowo informowane e-mailem.

Nowa wersja X.Y = zmiany w folderze `wydania`:

- dodać `Czytnik-odbic-vX.Y.zip` (jej nazwa wskazuje wersję; starsze programy 2.9 i niższe aktualizują się z niej same),
- podmienić `Czytnik-odbic-pelny.zip` – pełna paczka do instalacji i ręcznej aktualizacji,
- zmienić `najnowsza.txt` – jedna linia z nazwą paczki, np. `Czytnik-odbic-v2.10.zip`.

## Budowa

Program: C# dla .NET Framework 4.x (wbudowany w Windows 10/11), 32-bit (wymaga tego `BS_SDK.dll`).

```
C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe /target:winexe /platform:x86 /optimize+ /out:CzytnikOdbic.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll src\Rdzen.cs src\Okna.cs src\Program.cs src\Raporty.cs src\Zegar.cs src\Siec.cs src\Aktualizacja.cs src\Potwierdzenie.cs
```

Paczka `Czytnik-odbic-pelny.zip` zawiera `CzytnikOdbic.exe`, `BS_SDK.dll`, `libeay32.dll`, `ssleay32.dll`
(OpenSSL 1.0.2u, 32-bit), `WERSJE.txt`, `Instrukcja.pdf` i `JAK-ZAINSTALOWAC.txt`.

## Monitoring placówek

Programy wysyłają raporty stanu (bez odbić i numerów kart) do arkusza Google przez skrypt
[`monitoring/Monitoring-Kod.gs`](monitoring/Monitoring-Kod.gs) wdrożony jako aplikacja internetowa.
Arkusz ma zakładki „Stan placówek” i „Raporty”; codziennie o 7:00 przychodzi e-mail z listą problemów.
