// Aktualizacja.cs - informacja o nowej wersji i instrukcja recznej aktualizacji.
// Od wersji 2.10 program niczego sam nie pobiera ani nie podmienia (antywirusy uznawaly to za zachowanie wirusa).
// Tylko czyta krotki plik najnowsza.txt (nazwa najnowszej paczki) i, gdy wersja jest wyzsza, pokazuje dymek
// oraz instrukcje: skad pobrac paczke i gdzie ja rozpakowac.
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
        // Pelna paczka (bez podfolderu): program, biblioteki DLL, WERSJE.txt, Instrukcja.pdf. Zawsze najnowsza wersja.
        public const string LinkPaczki = "https://raw.githubusercontent.com/raczkap-code/czytnik-odbic/main/wydania/Czytnik-odbic-pelny.zip";

        // Wersja z nazwy paczki, np. "Czytnik-odbic-v2.10.zip" -> 2.10; null, gdy nazwa nie pasuje.
        public static Version WersjaZNazwy(string nazwa)
        {
            var m = Regex.Match(nazwa ?? "", @"v(\d+\.\d+(\.\d+)?)");
            Version v;
            return m.Success && Version.TryParse(m.Groups[1].Value, out v) ? v : null;
        }

        // Wersja z pliku najnowsza.txt, jesli jest wyzsza od biezacej; w kazdym innym przypadku null
        // (w tym gdy zamiast nazwy paczki przyszla strona bledu).
        public static Version NowszaWersja(string zawartoscNajnowszaTxt, Version biezaca)
        {
            string nazwa = (zawartoscNajnowszaTxt ?? "").Trim();
            if (!nazwa.StartsWith("Czytnik-odbic-v", StringComparison.OrdinalIgnoreCase) || !nazwa.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) return null;
            var w = WersjaZNazwy(nazwa);
            return w != null && w > biezaca ? w : null;
        }

        // Przypomnienie najwyzej raz dziennie, zeby nie meczyc obslugi dymkiem co kilka godzin.
        public static bool CzyPrzypomniec(DateTime? ostatnio, DateTime teraz)
        {
            return !ostatnio.HasValue || ostatnio.Value.Date != teraz.Date;
        }

        // Pyta serwer o najnowsza wersje. Zwraca wersje wyzsza od biezacej albo null.
        // Zrodlo: adres https (domyslnie GitHub) z plikiem najnowsza.txt; "brak" lub puste = wylaczone.
        public static Version Sprawdz(Ustawienia u)
        {
            string zr = (u.ZrodloAktualizacji ?? "").Trim();
            if (zr.Length == 0 || zr.Equals("brak", StringComparison.OrdinalIgnoreCase)) return null;
            if (!Regex.IsMatch(zr, "^https?://", RegexOptions.IgnoreCase)) return null;   // dawne zrodla (Nextcloud, folder) nie sa juz obslugiwane
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var req = (HttpWebRequest)WebRequest.Create(zr.TrimEnd('/') + "/najnowsza.txt");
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
            sb.AppendLine("Jak zaktualizować (kilka minut):");
            sb.AppendLine();
            sb.AppendLine("1. Kliknij przycisk „Pobierz nową wersję”. Plik Czytnik-odbic-pelny.zip zapisze się w folderze Pobrane.");
            sb.AppendLine("2. Kliknij ten plik prawym przyciskiem myszy i wybierz Właściwości. Jeśli na dole jest pole „Odblokuj”, zaznacz je i kliknij OK.");
            sb.AppendLine("3. Zamknij program: kliknij ikonę przy zegarze prawym przyciskiem myszy i wybierz Zakończ.");
            sb.AppendLine("4. Kliknij plik ZIP prawym przyciskiem myszy i wybierz Wyodrębnij wszystkie…");
            sb.AppendLine("5. W polu folderu wpisz:  " + folderProgramu + "  i kliknij Wyodrębnij.");
            sb.AppendLine("6. Jeśli Windows zapyta o pliki, które już istnieją, wybierz „Zastąp pliki w folderze docelowym”.");
            sb.AppendLine("7. Uruchom program: w folderze " + folderProgramu + " kliknij dwa razy CzytnikOdbic.exe. Ikona pojawi się przy zegarze.");
            sb.AppendLine();
            sb.AppendLine("Ustawienia, czytniki i pliki z odbiciami zostają bez zmian.");
            sb.AppendLine("Jeśli antywirus zablokuje plik, poproś o pomoc informatyka.");
            return sb.ToString();
        }
    }
}
