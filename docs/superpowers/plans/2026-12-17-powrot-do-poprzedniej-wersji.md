# Automatyczny powrót do poprzedniej wersji – plan implementacji

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Po automatycznej aktualizacji stara wersja pilnuje nowej przez 5 minut i przywraca się, gdy nowa nie potwierdzi startu; zła wersja zostaje zablokowana.

**Architecture:** Nowy plik `src/Powrot.cs` z logiką niezależną od okien (blokada wersji, kopia i przywracanie plików, strażnik procesu), testowaną programem konsolowym `tests/Testy.cs` uruchamianym w Mono. `src/Program.cs` tylko wpina te elementy w aktualizację, start i raporty.

**Tech Stack:** C# dla .NET Framework 4.x (kompilacja `mcs`/`csc.exe`), WinForms, testy: własny program konsolowy uruchamiany `mono`.

**Spec:** `docs/superpowers/specs/2026-12-17-powrot-do-poprzedniej-wersji-design.md`

## Global Constraints

- .NET Framework 4.x, x86, bez NuGeta i nowych bibliotek, bez PowerShella.
- Komentarze i `Dziennik.Log` po polsku bez znaków diakrytycznych; teksty dla użytkownika ze znakami.
- Limit strażnika: **5 minut**; sprawdzanie co **2 s**; przywracanie pliku: do **10 prób co 1 s**.
- Pliki w folderze programu: `uruchomiono_ok.txt`, `zablokowana_wersja.txt`, `przywrocono.txt`, kopia w `poprzednia_wersja\`.
- Kopiowane i przywracane pliki: `CzytnikOdbic.exe`, `WERSJE.txt`, `Instrukcja.pdf` (brak dwóch ostatnich nie jest błędem).
- Nowy plik źródłowy dopisać do polecenia kompilacji w `README.md` i `CLAUDE.md`.

## Review Focus

- Brak `poprzednia_wersja\CzytnikOdbic.exe` przy porażce → strażnik nie kasuje bieżącego exe, loguje błąd i uruchamia to, co jest (test w Task 2).
- Plik potwierdzenia z **innym** numerem wersji (pozostałość) → nie liczy się jako sukces (test w Task 3).
- Uszkodzony lub pusty `zablokowana_wersja.txt` → traktowany jak brak blokady, bez wyjątku (test w Task 1).
- Nowy proces zawieszony (okno błędu WinForms) → po limicie zatrzymany i porażka (test w Task 3: proces `sleep` dłuższy niż limit).
- Paczka o wersji wyższej niż zablokowana → nadal wybierana (test w Task 1).

---

### Task 1: Blokada wersji i wybór paczki + szkielet testów

**Files:**
- Create: `src/Powrot.cs`, `tests/Testy.cs`
- Modify: `src/Program.cs` (`Aktualizacja.Najnowsza`), `README.md`, `CLAUDE.md` (polecenie kompilacji + uruchamianie testów)

**Interfaces:**
- Produces (w `src/Powrot.cs`, namespace `CzytnikOdbic`, `static class Powrot`):
  - `const string PlikOk = "uruchomiono_ok.txt", PlikBlokady = "zablokowana_wersja.txt", PlikPrzywrocono = "przywrocono.txt", FolderKopii = "poprzednia_wersja";`
  - `static Version Zablokowana(string folder)` – null, gdy brak lub nieczytelny plik.
  - `static void Zablokuj(string folder, Version v)`, `static void Odblokuj(string folder, Version v)` – usuwa plik tylko, gdy zawiera `v`.
  - `static string WybierzPaczke(IEnumerable<string> nazwy, Version teraz, Version zablokowana)` – najwyższa `Czytnik-odbic-vX.Y.zip` > `teraz` i ≠ `zablokowana`, inaczej null.
- `tests/Testy.cs`: `static int Main()` uruchamia metody `Test*`, wypisuje `OK`/`BLAD nazwa: opis`, zwraca liczbę błędów; pomocnik `Rowne(object oczekiwane, object wynik, string opis)`.

- [ ] **Step 1: Testy**
  - `TestWyborNajwyzszej`: `{"Czytnik-odbic-v2.8.zip","Czytnik-odbic-v2.10.zip","Czytnik-odbic-v2.9.zip"}`, teraz 2.8, blokada null → `"Czytnik-odbic-v2.10.zip"`.
  - `TestPomijaZablokowana`: `{"Czytnik-odbic-v2.9.zip"}`, teraz 2.8, blokada 2.9 → null.
  - `TestWyzszaOdZablokowanej`: `{"Czytnik-odbic-v2.9.zip","Czytnik-odbic-v2.10.zip"}`, blokada 2.9 → `"Czytnik-odbic-v2.10.zip"`.
  - `TestNieStarsza`: `{"Czytnik-odbic-v2.8.zip"}`, teraz 2.8 → null.
  - `TestBlokadaPlik`: folder tymczasowy; `Zablokowana` → null; `Zablokuj(2.9)` → 2.9; `Odblokuj(2.10)` → nadal 2.9; `Odblokuj(2.9)` → null.
  - `TestBlokadaUszkodzona`: plik z treścią `"abc"` i pusty → null, bez wyjątku.
- [ ] **Step 2: Uruchomić – oczekiwany błąd kompilacji (brak `Powrot`)**
  Run: `mcs -out:/tmp/t.exe -r:System.IO.Compression.dll -r:System.IO.Compression.FileSystem.dll -r:System.Windows.Forms.dll -r:System.Drawing.dll src/*.cs tests/Testy.cs -main:CzytnikOdbic.Testy.Testy && mono /tmp/t.exe`
- [ ] **Step 3: Implementacja** w `src/Powrot.cs`; `Aktualizacja.Najnowsza(nazwy)` deleguje do `Powrot.WybierzPaczke(nazwy, Teraz, Powrot.Zablokowana(Wer.Folder))`. Dopisać `src\Powrot.cs` do poleceń kompilacji w README i CLAUDE.md oraz w CLAUDE.md polecenie testów ze Step 2.
- [ ] **Step 4: Testy przechodzą** – wynik: same `OK`, kod wyjścia 0; kompilacja programu (polecenie z CLAUDE.md) bez błędów i ostrzeżeń.
- [ ] **Step 5: Commit** `Aktualizacje: blokada zlej wersji przy wyborze paczki`

### Task 2: Kopia i przywracanie plików

**Files:** Modify: `src/Powrot.cs`, `src/Program.cs` (`Aktualizacja.Zainstaluj`), `tests/Testy.cs`

**Interfaces:**
- Produces: `static void ZapiszKopie(string folder, string exe)` – kopiuje exe i istniejące `WERSJE.txt`, `Instrukcja.pdf` do `folder\poprzednia_wersja\`.
- Produces: `static bool PrzywrocKopie(string folder, string exe)` – false (i nic nie zmienia), gdy brak kopii exe; inaczej kopiuje 3 pliki z powrotem, każdy do 10 prób co 1 s; true po sukcesie exe.

- [ ] **Step 1: Testy**
  - `TestKopiaIPowrot`: folder z `CzytnikOdbic.exe`="A", `WERSJE.txt`="wA"; `ZapiszKopie`; nadpisać na "B"/"wB"; `PrzywrocKopie` → true, treści "A"/"wA".
  - `TestBrakKopii`: brak `poprzednia_wersja` → false, `CzytnikOdbic.exe` nadal "B".
  - `TestBrakInstrukcji`: brak `Instrukcja.pdf` → kopia i powrót bez wyjątku.
- [ ] **Step 2: Uruchomić – błędy kompilacji/testów**
- [ ] **Step 3: Implementacja**; `Zainstaluj` zamiast ręcznego kopiowania exe woła `Powrot.ZapiszKopie(Wer.Folder, obecny)`.
- [ ] **Step 4: Testy i kompilacja programu przechodzą**
- [ ] **Step 5: Commit** `Aktualizacje: kopia i przywracanie plikow poprzedniej wersji`

### Task 3: Strażnik

**Files:** Modify: `src/Powrot.cs`, `tests/Testy.cs`

**Interfaces:**
- Produces: `static bool CzekajNaPotwierdzenie(Process nowy, Version nowa, string folder, TimeSpan limit, TimeSpan krok)` – true, gdy `uruchomiono_ok.txt` zawiera `nowa` (plik usuwa); false, gdy proces się zakończył lub minął limit (wtedy zabija proces, jeśli żyje).
- Produces: `static void Potwierdz(string folder)` – zapisuje `uruchomiono_ok.txt` z `Wer.Wersja`.
- Produces: `static void Pilnuj(string exe, Version nowa, Version stara, Process nowy)` – limit 5 min, krok 2 s; sukces: `Odblokuj(nowa)`, log; porażka: `PrzywrocKopie`, `Zablokuj(nowa)`, `przywrocono.txt` = `"<nowa>;<stara>"`, log, start `exe /poaktualizacji`. Bez testu jednostkowego (start procesu Windows); składa wyłącznie przetestowane części.

- [ ] **Step 1: Testy** (procesy `sleep` z Linuksa, krok 100 ms)
  - `TestPotwierdzenie`: `sleep 30`, po 300 ms zapis pliku z `2.9` → true, plik usunięty; proces zabić w teście.
  - `TestInnaWersjaWPliku`: plik z `2.8`, oczekiwana 2.9, `sleep 30`, limit 1 s → false, proces zakończony.
  - `TestProcesSieZakonczyl`: `sleep 0.2`, limit 5 s → false w czasie < 2 s.
  - `TestLimit`: `sleep 30`, limit 1 s → false, `HasExited` true.
- [ ] **Step 2: Uruchomić – błędy**
- [ ] **Step 3: Implementacja**
- [ ] **Step 4: Testy i kompilacja przechodzą**
- [ ] **Step 5: Commit** `Aktualizacje: straznik nowej wersji`

### Task 4: Wpięcie w program

**Files:** Modify: `src/Program.cs`

**Interfaces:** Consumes wszystko z Task 1–3. Produces: `Program.PoAktualizacji` (bool z argumentów), `Program.Straznik` (`Action` ustawiana przez `Zasobnik`, wykonywana w `Main` po `Application.Run` i zwolnieniu blokady).

- [ ] **Step 1: `Main`** – `PoAktualizacji = a.Contains("poaktualizacji")`; po `Application.Run` i `ReleaseMutex` wykonać `Straznik`, jeśli ustawiony.
- [ ] **Step 2: `Zasobnik.Aktualizuj`** – po `Zainstaluj`: usunąć `uruchomiono_ok.txt`, uruchomić nowy proces (`UruchomPonownie` zwraca `Process`), ustawić `Program.Straznik = () => Powrot.Pilnuj(ExePath, wersja, Version.Parse(Wer.Wersja), proces)`, `Zakoncz()`. W trybie automatycznym odrzucić paczkę, gdy `wersja == Powrot.Zablokowana(Wer.Folder)` (log).
- [ ] **Step 3: `Tik`** – po pierwszym wywołaniu `Kontrola` przy `Program.PoAktualizacji` jednorazowo `Powrot.Potwierdz(Wer.Folder)`.
- [ ] **Step 4: Start `Zasobnik`** – gdy jest `przywrocono.txt`: dymek „Nowa wersja X.Y nie uruchomiła się – przywrócono wersję A.B.” (Warning), log, usunąć plik; wtedy nie pokazywać dymka „Program zaktualizowany” (usunąć też `zaktualizowano.txt`).
- [ ] **Step 5: `StanRaportu`** – przy blokadzie dodać problem „aktualizacja do X.Y nie powiodła się – działa A.B”.
- [ ] **Step 6: `SprawdzAktualizacje(true)`** – gdy brak paczki, a jest blokada: „Masz wersję A.B. Wersja X.Y jest pomijana, bo nie uruchomiła się na tym komputerze. Można ją zainstalować przez „Aktualizuj z pliku…”.”
- [ ] **Step 7: Kompilacja bez błędów i ostrzeżeń; testy z Task 1–3 przechodzą.**
- [ ] **Step 8: Commit** `Aktualizacje: automatyczny powrot do poprzedniej wersji`

### Task 5: Dokumentacja

**Files:** Modify: `CLAUDE.md` (usunąć zdanie „automatyczny powrót do poprzedniej wersji nie istnieje”, opisać mechanizm i to, że chroni od kolejnego wydania).

- [ ] **Step 1: Edycja** - [ ] **Step 2: Commit** `CLAUDE.md: powrot do poprzedniej wersji`

Wpis w `WERSJE.txt` i podniesienie numeru wersji należą do wydania i wymagają zgody właściciela.
