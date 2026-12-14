# Czytnik odbić

Program dla przedszkoli: pilnuje czytników kart Suprema (BioStar 1) i codziennie zapisuje odbicia
w pliku CSV w formacie eksportu BioStara, który wczytuje program obecności. Zastępuje BioStar.

## Instalacja w placówce

Pobierz i uruchom instalator (zawsze najnowsza wersja):

**https://github.com/raczkap-code/czytnik-odbic/releases/latest/download/CzytnikOdbic-Instalator.exe**

Instalacja bez pytań: `CzytnikOdbic-Instalator.exe /S`

Instrukcja obsługi: [Instrukcja.pdf](Instrukcja.pdf). Historia zmian: [WERSJE.txt](WERSJE.txt).

## Aktualizacje

Zainstalowany program co 12 godzin sprawdza najnowsze wydanie w tym repozytorium
(`releases/latest/download/najnowsza.txt`) i sam się aktualizuje.

Każde wydanie (tag `vX.Y`, nie „pre-release”) musi zawierać:

- `Czytnik-odbic-vX.Y.zip` – paczka aktualizacji (CzytnikOdbic.exe, WERSJE.txt, Instrukcja.pdf),
- `najnowsza.txt` – jedna linia z nazwą paczki, np. `Czytnik-odbic-v2.2.zip`,
- `CzytnikOdbic-Instalator.exe` – instalator do pierwszej instalacji.

## Budowa

Program: C# dla .NET Framework 4.x (wbudowany w Windows 10/11), 32-bit (wymaga tego `BS_SDK.dll`).

```
C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe /target:winexe /platform:x86 /optimize+ /out:CzytnikOdbic.exe /r:System.Management.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll src\Rdzen.cs src\Okna.cs src\Program.cs
```

Instalator: NSIS (`makensis -DWERSJA=X.Y instalator\Instalator.nsi`). W folderze `instalator\pliki` muszą być:
`CzytnikOdbic.exe`, `BS_SDK.dll`, `libeay32.dll`, `ssleay32.dll` (OpenSSL 1.0.2u, 32-bit), `WERSJE.txt`, `Instrukcja.pdf`.
Biblioteki DLL nie są przechowywane w repozytorium.
