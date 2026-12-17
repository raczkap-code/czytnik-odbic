# Czytnik odbić

Program dla przedszkoli: pilnuje czytników kart Suprema (BioStar 1) i codziennie zapisuje odbicia
w pliku CSV w formacie eksportu BioStara, który wczytuje program obecności. Zastępuje BioStar.

## Instalacja w placówce

Pobierz i uruchom instalator (zawsze najnowsza wersja):

**https://github.com/raczkap-code/czytnik-odbic/raw/main/wydania/CzytnikOdbic-Instalator.exe**

Instalacja bez pytań: `CzytnikOdbic-Instalator.exe /S`

Instrukcja obsługi: [Instrukcja.pdf](Instrukcja.pdf). Historia zmian: [WERSJE.txt](WERSJE.txt).

## Aktualizacje

Zainstalowany program co 12 godzin sprawdza folder [`wydania`](wydania) w tym repozytorium
(`https://raw.githubusercontent.com/raczkap-code/czytnik-odbic/main/wydania/najnowsza.txt`) i sam się aktualizuje.

Nowa wersja X.Y = trzy zmiany w folderze `wydania`:

- dodać `Czytnik-odbic-vX.Y.zip` – paczka aktualizacji (CzytnikOdbic.exe, WERSJE.txt, Instrukcja.pdf),
- zmienić `najnowsza.txt` – jedna linia z nazwą paczki, np. `Czytnik-odbic-v2.2.zip`,
- podmienić `CzytnikOdbic-Instalator.exe` – instalator do pierwszej instalacji (stały link).

## Budowa

Program: C# dla .NET Framework 4.x (wbudowany w Windows 10/11), 32-bit (wymaga tego `BS_SDK.dll`).

```
C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe /target:winexe /platform:x86 /optimize+ /out:CzytnikOdbic.exe /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll src\Rdzen.cs src\Okna.cs src\Program.cs src\Raporty.cs src\Zegar.cs src\Siec.cs src\Powrot.cs
```

Instalator: NSIS (`makensis -DWERSJA=X.Y instalator\Instalator.nsi`). W folderze `instalator\pliki` muszą być:
`CzytnikOdbic.exe`, `BS_SDK.dll`, `libeay32.dll`, `ssleay32.dll` (OpenSSL 1.0.2u, 32-bit), `WERSJE.txt`, `Instrukcja.pdf`.
Biblioteki DLL nie są przechowywane w repozytorium.

## Monitoring placówek

Programy wysyłają raporty stanu (bez odbić i numerów kart) do arkusza Google przez skrypt
[`monitoring/Monitoring-Kod.gs`](monitoring/Monitoring-Kod.gs) wdrożony jako aplikacja internetowa.
Arkusz ma zakładki „Stan placówek” i „Raporty”; codziennie o 7:00 przychodzi e-mail z listą problemów.
