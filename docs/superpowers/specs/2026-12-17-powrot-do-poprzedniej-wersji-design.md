# Automatyczny powrót do poprzedniej wersji – projekt (wariant 1)

## Po co

Wydania trafiają prosto na `main` i w ciągu ~12 godzin do wszystkich placówek. Wersja, która się nie
uruchamia, wyłączyłaby program wszędzie i nie naprawiłaby się sama. Program ma sam wrócić do
poprzedniej wersji, bez pomocy na miejscu.

## Cele

- Nowa wersja, która **nie wystartowała albo nie przeszła pierwszego sprawdzenia czytników w ciągu
  5 minut** (zamknęła się, zawiesiła lub pokazała okno błędu), zostaje zastąpiona poprzednią.
- Zła wersja jest zapamiętana i automatyczna aktualizacja jej nie pobiera, dopóki nie pojawi się wyższa.
- Placówka widzi dymek, a właściciel widzi problem w dzienniku i w arkuszu monitoringu.

## Poza zakresem

- Awarie, które pojawiają się później niż w pierwszych 5 minutach (wariant 2).
- Wersja, która działa, ale źle pobiera odbicia (tę sytuację pokazuje monitoring).
- Ochrona aktualizacji wykonywanej przez wersje ≤ 2.8: strażnikiem jest stara wersja, więc ochrona
  działa od aktualizacji **z** pierwszej wersji, która ma ten mechanizm.
- Globalna obsługa nieoczekiwanych błędów (osobny temat).

## Podejścia

1. **Stara wersja jako strażnik w tym samym procesie (wybrane).** Po podmianie plików stary proces chowa
   ikonę, zwalnia blokadę, uruchamia nową wersję i czeka na jej potwierdzenie. Strażnik nie potrzebuje
   osobnego pliku ani parametrów, a podczas pracy działa z pliku `CzytnikOdbic.old.exe`.
2. Osobny proces strażnika uruchamiany z `poprzednia_wersja\` – odpada: inny folder programu
   (dziennik i ustawienia liczone od folderu exe), więcej elementów, które mogą zawieść.
3. Nowa wersja sama sprawdza, czy działa, i się cofa – odpada: nie pomoże, gdy nowa wersja nie wystartuje.

## Jak działa

1. `Zainstaluj()` zapisuje kopię exe **oraz** `WERSJE.txt` i `Instrukcja.pdf` w `poprzednia_wersja\`.
2. Po podmianie stara wersja usuwa ewentualny stary plik `uruchomiono_ok.txt`, uruchamia nową
   (`/poaktualizacji`), kończy pętlę okna, zwalnia blokadę i przechodzi w tryb strażnika.
3. Nowa wersja, uruchomiona z `/poaktualizacji`, po pierwszym `Kontrola()` w `Tik()` zapisuje
   `uruchomiono_ok.txt` z numerem swojej wersji.
4. Strażnik co 2 s sprawdza:
   - plik potwierdzenia z numerem nowej wersji → sukces: usuwa plik, usuwa blokadę tej wersji, jeśli
     była, wpisuje do dziennika i kończy pracę,
   - nowy proces się zakończył albo minęło 5 minut → porażka.
5. Porażka: strażnik zatrzymuje nowy proces, przywraca 3 pliki z `poprzednia_wersja\` (do 10 prób co
   1 s), zapisuje `zablokowana_wersja.txt` (numer złej wersji) i `przywrocono.txt` (zła → przywrócona),
   wpisuje do dziennika i uruchamia przywróconą wersję z `/poaktualizacji`.
6. Przywrócona wersja przy starcie czyta `przywrocono.txt`: dymek „Nowa wersja X.Y nie uruchomiła się
   – przywrócono wersję A.B.”, wpis do dziennika, usunięcie pliku.
7. Dopóki istnieje `zablokowana_wersja.txt`, raport do monitoringu zawiera problem
   „aktualizacja do X.Y nie powiodła się – działa A.B”.
8. `Aktualizacja.Najnowsza()` pomija paczki z zablokowaną wersją. `Aktualizuj()` w trybie
   automatycznym odrzuca paczkę, jeśli wersja exe jest zablokowana. „Aktualizuj z pliku…” pozwala ją
   zainstalować, a udane uruchomienie zdejmuje blokadę.
9. „Sprawdź aktualizacje teraz” przy zablokowanej wersji informuje, że wersja X.Y jest pomijana i dlaczego.

## Ograniczenia

- .NET Framework 4.x, bez nowych bibliotek, bez PowerShella.
- Komentarze i dziennik bez polskich znaków, komunikaty dla użytkownika z polskimi znakami.
- Programu nie da się uruchomić w Linuksie: sprawdzenie to kompilacja (`mcs`) i test logiki wyboru
  wersji. Właściciel może przetestować powrót na Windows, wydając wersję testową z celowym błędem
  przez „Aktualizuj z pliku…”.

## Decyzje zostawione wykonawcy

Nazwy metod, dokładne komunikaty w dzienniku, sposób przekazania danych strażnika z `Zasobnik`
do `Main`.
