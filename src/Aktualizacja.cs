// Aktualizacja.cs - informacja o nowej wersji i instrukcja aktualizacji.
// Program niczego sam nie pobiera (antywirusy uznawaly to za zachowanie wirusa). Czyta tylko krotki plik
// aktualizacja.txt (nazwa paczki aktualizacji) i, gdy wersja jest wyzsza, pokazuje dymek i okno z instrukcja.
// Paczke pobiera uzytkownik w przegladarce, a program instaluje ja z pliku (Instalator.cs).
// najnowsza.txt jest zamrozony dla starych programow (2.6-2.9), ktore same sie aktualizowaly - nie uzywac.
using System;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace CzytnikOdbic
{
    static class Aktualizacja
    {
        public const string PlikInstrukcji = "Instrukcja.pdf";
        public const string PlikInformacji = "aktualizacja.txt";
        public const string PrzedrostekPaczki = "Czytnik-odbic-aktualizacja-v";
        // Pelna paczka (pierwsza instalacja): plik startowy, biblioteki, folder wersje. Zawsze najnowsza wersja.
        public const string LinkPaczki = Ustawienia.DomyslneZrodlo + "/Czytnik-odbic-pelny.zip";

        // Paczka aktualizacji (bez exe): Czytnik-odbic-aktualizacja-vX.Y.zip
        public static string NazwaPaczki(Version v) { return PrzedrostekPaczki + Start.Wersje.NazwaFolderu(v) + ".zip"; }
        public static string LinkAktualizacji(Version v, string zrodlo = Ustawienia.DomyslneZrodlo)
        {
            return zrodlo.TrimEnd(new[] { '/' }) + "/" + NazwaPaczki(v);
        }

        // Wersja z nazwy paczki, np. "Czytnik-odbic-v2.10.zip" -> 2.10; null, gdy nazwa nie pasuje.
        public static Version WersjaZNazwy(string nazwa)
        {
            var m = Regex.Match(nazwa ?? "", @"v(\d+\.\d+(\.\d+)?)");
            Version v;
            return m.Success && Version.TryParse(m.Groups[1].Value, out v) ? v : null;
        }

        // Wersja z pliku aktualizacja.txt, jesli jest wyzsza od biezacej; w kazdym innym przypadku null
        // (w tym gdy zamiast nazwy paczki przyszla strona bledu).
        public static Version NowszaWersja(string zawartosc, Version biezaca)
        {
            string nazwa = (zawartosc ?? "").Trim();
            if (!nazwa.StartsWith(PrzedrostekPaczki, StringComparison.OrdinalIgnoreCase) || !nazwa.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) return null;
            var w = Start.Wersje.Normalizuj(WersjaZNazwy(nazwa));
            return w != null && w > Start.Wersje.Normalizuj(biezaca) ? w : null;
        }

        // Przypomnienie najwyzej raz dziennie, zeby nie meczyc obslugi dymkiem co kilka godzin.
        public static bool CzyPrzypomniec(DateTime? ostatnio, DateTime teraz)
        {
            return !ostatnio.HasValue || ostatnio.Value.Date != teraz.Date;
        }

        // Pyta serwer o najnowsza wersje. Zwraca wersje wyzsza od biezacej albo null.
        // Zrodlo: adres https (domyslnie GitHub) z plikiem aktualizacja.txt; "brak" lub puste = wylaczone.
        public static Version Sprawdz(Ustawienia u)
        {
            string zr = (u.ZrodloAktualizacji ?? "").Trim();
            if (zr.Length == 0 || zr.Equals("brak", StringComparison.OrdinalIgnoreCase)) return null;
            if (!Regex.IsMatch(zr, "^https?://", RegexOptions.IgnoreCase)) return null;   // dawne zrodla (Nextcloud, folder) nie sa juz obslugiwane
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var req = (HttpWebRequest)WebRequest.Create(zr.TrimEnd(new[] { '/' }) + "/" + PlikInformacji);
            req.Timeout = 15000;
            req.UserAgent = "CzytnikOdbic/" + Wer.Wersja;
            using (var resp = req.GetResponse())
            using (var st = resp.GetResponseStream())
            using (var r = new StreamReader(st, Encoding.UTF8))
                return NowszaWersja(r.ReadToEnd(), Version.Parse(Wer.Wersja));
        }

        // Tekst instrukcji pokazywany w oknie (po polsku, ze znakami diakrytycznymi).
        public static string TrescInstrukcji(Version nowa, Version biezaca, string folderProgramu)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Dostępna jest nowa wersja programu: " + nowa + " (u Ciebie działa " + biezaca + ").");
            sb.AppendLine();
            sb.AppendLine("Jak zaktualizować (1–2 minuty):");
            sb.AppendLine();
            sb.AppendLine("1. Kliknij „Pobierz aktualizację”. Otworzy się przeglądarka i pobierze plik " + NazwaPaczki(nowa) + " do folderu Pobrane.");
            sb.AppendLine("   Jeśli przeglądarka zapyta, czy zachować plik, wybierz Zachowaj.");
            sb.AppendLine("2. Kliknij „Zainstaluj z pobranego pliku…”, wskaż ten plik w folderze Pobrane i kliknij Otwórz.");
            sb.AppendLine("3. Potwierdź instalację. Program uruchomi się ponownie w nowej wersji (ikona przy zegarze zniknie na kilka sekund).");
            sb.AppendLine();
            sb.AppendLine("Ustawienia, czytniki i pliki z odbiciami zostają bez zmian.");
            sb.AppendLine("Jeśli nowa wersja się nie uruchomi, program sam wróci do obecnej.");
            sb.AppendLine();
            sb.AppendLine("Gdyby to nie zadziałało: pobierz pełną paczkę Czytnik-odbic-pelny.zip, zamknij program (Zakończ w menu), rozpakuj paczkę do folderu " + folderProgramu + " (zastąp pliki) i uruchom CzytnikOdbic.exe.");
            return sb.ToString();
        }
    }
}
