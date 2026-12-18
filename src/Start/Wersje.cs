// Wersje.cs - wybor wersji programu z folderu "wersje" (od 2.11).
//
// UMOWA ze stalym plikiem startowym CzytnikOdbic.exe (Start.cs). Ten plik jest kompilowany i do exe,
// i do biblioteki programu. Exe w placowkach NIE jest aktualizowany, wiec nazw plikow, folderow i formatu
// ponizej NIE ZMIENIAC - nowa biblioteka musi dzialac ze starym exe.
//
//   <folder programu>\wersje\<X.Y>\CzytnikOdbic.Logika.dll   - kolejne wersje programu
//   wersje\proba.txt        "X.Y;N"  - nowa wersja na probie, N = liczba startow (zapisuje instalacja,
//                                      usuwa program po pierwszym udanym sprawdzeniu czytnikow)
//   wersje\odrzucone.txt    wersje (po jednej w wierszu), ktore nie uruchomily sie - sa pomijane
//   wersje\przywrocono.txt  wersja, ktora wlasnie odrzucono (program pokazuje dymek i usuwa plik)
//
// Uruchamiana jest najwyzsza wersja z biblioteka, ktorej nie odrzucono.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace CzytnikOdbic.Start
{
    static class Wersje
    {
        public const string Katalog = "wersje";
        public const string Biblioteka = "CzytnikOdbic.Logika.dll";
        public const string PlikProby = "proba.txt";
        public const string PlikOdrzucone = "odrzucone.txt";
        public const string PlikPrzywrocono = "przywrocono.txt";
        public const int MaxProb = 3;   // tyle startow nowa wersja ma na potwierdzenie, potem powrot do poprzedniej

        static string Sciezka(string folder, string plik) { return Path.Combine(folder, Katalog, plik); }

        // 2.12.0.0 -> 2.12, 2.12.1.0 -> 2.12.1 (porownania wersji zawsze na postaci znormalizowanej)
        public static Version Normalizuj(Version v)
        {
            if (v == null) return null;
            return v.Build > 0 ? new Version(v.Major, v.Minor, v.Build) : new Version(v.Major, v.Minor);
        }

        public static string NazwaFolderu(Version v) { return Normalizuj(v).ToString(); }

        static Version Parsuj(string s)
        {
            Version v;
            return Version.TryParse((s ?? "").Trim(), out v) ? Normalizuj(v) : null;
        }

        public static string FolderWersji(string folder, Version v) { return Path.Combine(folder, Katalog, NazwaFolderu(v)); }

        // Wersje, ktorych folder zawiera biblioteke programu.
        public static List<Version> Dostepne(string folder)
        {
            var wynik = new List<Version>();
            string k = Path.Combine(folder, Katalog);
            if (!Directory.Exists(k)) return wynik;
            foreach (var d in Directory.GetDirectories(k))
            {
                var v = Parsuj(Path.GetFileName(d));
                if (v != null && File.Exists(Path.Combine(d, Biblioteka))) wynik.Add(v);
            }
            return wynik;
        }

        public static HashSet<Version> Odrzucone(string folder)
        {
            var wynik = new HashSet<Version>();
            string p = Sciezka(folder, PlikOdrzucone);
            if (!File.Exists(p)) return wynik;
            foreach (var l in File.ReadAllLines(p))
            {
                var v = Parsuj(l);
                if (v != null) wynik.Add(v);
            }
            return wynik;
        }

        // Najwyzsza nieodrzucona wersja; gdy wszystkie odrzucono - najwyzsza w ogole; null, gdy nie ma zadnej.
        public static Version Wybierz(string folder)
        {
            var dost = Dostepne(folder);
            if (dost.Count == 0) return null;
            var odrz = Odrzucone(folder);
            var dobre = dost.Where(v => !odrz.Contains(v)).ToList();
            return (dobre.Count > 0 ? dobre : dost).Max();
        }

        public static void Odrzuc(string folder, Version v)
        {
            Directory.CreateDirectory(Path.Combine(folder, Katalog));
            var odrz = Odrzucone(folder);
            odrz.Add(Normalizuj(v));
            File.WriteAllLines(Sciezka(folder, PlikOdrzucone), odrz.Select(x => x.ToString()).ToArray(), Encoding.ASCII);
            File.WriteAllText(Sciezka(folder, PlikPrzywrocono), NazwaFolderu(v), Encoding.ASCII);
            UsunProbe(folder);
        }

        public static void UsunOdrzucenie(string folder, Version v)
        {
            var odrz = Odrzucone(folder);
            if (!odrz.Remove(Normalizuj(v))) return;
            File.WriteAllLines(Sciezka(folder, PlikOdrzucone), odrz.Select(x => x.ToString()).ToArray(), Encoding.ASCII);
        }

        // ---- proba nowej wersji ----
        public static void ZapiszProbe(string folder, Version v)
        {
            Directory.CreateDirectory(Path.Combine(folder, Katalog));
            File.WriteAllText(Sciezka(folder, PlikProby), NazwaFolderu(v) + ";0", Encoding.ASCII);
        }

        static void UsunProbe(string folder)
        {
            string p = Sciezka(folder, PlikProby);
            if (File.Exists(p)) File.Delete(p);
        }

        // Odczyt proby: wersja i liczba dotychczasowych startow; null, gdy brak lub plik nieczytelny.
        static Tuple<Version, int> Proba(string folder)
        {
            string p = Sciezka(folder, PlikProby);
            if (!File.Exists(p)) return null;
            var cz = File.ReadAllText(p).Trim().Split(new[] { ';' });
            var v = Parsuj(cz[0]);
            int n;
            if (v == null || cz.Length < 2 || !int.TryParse(cz[1], out n)) return null;
            return Tuple.Create(v, n);
        }

        public static bool WProbie(string folder, Version v)
        {
            var p = Proba(folder);
            return p != null && p.Item1 == Normalizuj(v);
        }

        // Wywoluje program po pierwszym udanym sprawdzeniu czytnikow: nowa wersja dziala.
        public static void Potwierdz(string folder) { UsunProbe(folder); }

        // To samo, ale tylko gdy na probie jest wersja v (dzialajaca). Starsza wersja nie zdejmie proby nowszej,
        // zainstalowanej bez ponownego uruchomienia.
        public static void PotwierdzWersje(string folder, Version v) { if (WProbie(folder, v)) UsunProbe(folder); }

        // Wywoluje plik startowy: wybiera wersje i liczy starty wersji na probie.
        // Po MaxProb startach bez potwierdzenia odrzuca ja i wybiera poprzednia.
        public static Version WybierzPrzyStarcie(string folder)
        {
            var v = Wybierz(folder);
            if (v == null) return null;
            string p = Sciezka(folder, PlikProby);
            if (!File.Exists(p)) return v;
            var proba = Proba(folder);
            if (proba == null || proba.Item1 != v) { UsunProbe(folder); return v; }   // proba nieaktualna
            int n = proba.Item2 + 1;
            if (n > MaxProb)
            {
                Odrzuc(folder, v);
                return Wybierz(folder);
            }
            File.WriteAllText(p, NazwaFolderu(v) + ";" + n, Encoding.ASCII);
            return v;
        }
    }
}
