// Powrot.cs - automatyczny powrot do poprzedniej wersji po nieudanej aktualizacji:
// blokada zlej wersji, kopia i przywracanie plikow, straznik nowej wersji.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CzytnikOdbic
{
    static class Powrot
    {
        public const string PlikOk = "uruchomiono_ok.txt";              // nowa wersja: "dzialam" (numer wersji)
        public const string PlikBlokady = "zablokowana_wersja.txt";     // wersja, ktora sie nie uruchomila
        public const string PlikPrzywrocono = "przywrocono.txt";        // "zla;przywrocona" dla dymka po powrocie
        public const string FolderKopii = "poprzednia_wersja";

        // ---------- blokada zlej wersji ----------
        public static Version Zablokowana(string folder)
        {
            try
            {
                string p = Path.Combine(folder, PlikBlokady);
                Version v;
                return File.Exists(p) && Version.TryParse(File.ReadAllText(p).Trim(), out v) ? v : null;
            }
            catch { return null; }
        }

        public static void Zablokuj(string folder, Version v)
        {
            File.WriteAllText(Path.Combine(folder, PlikBlokady), v.ToString());
        }

        public static void Odblokuj(string folder, Version v)
        {
            if (v != null && v.Equals(Zablokowana(folder)))
                try { File.Delete(Path.Combine(folder, PlikBlokady)); } catch { }
        }

        // Nazwa najnowszej paczki z wersja wyzsza od biezacej i rozna od zablokowanej albo null.
        public static string WybierzPaczke(IEnumerable<string> nazwy, Version teraz, Version zablokowana)
        {
            var naj = nazwy.Where(n => n.StartsWith("Czytnik-odbic-v", StringComparison.OrdinalIgnoreCase) && n.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                           .Select(n => new { Nazwa = n, Wersja = Aktualizacja.WersjaZNazwy(n) })
                           .Where(x => x.Wersja != null && !x.Wersja.Equals(zablokowana))
                           .OrderByDescending(x => x.Wersja).FirstOrDefault();
            return naj != null && naj.Wersja > teraz ? naj.Nazwa : null;
        }

        // ---------- kopia i przywracanie plikow ----------
        static readonly string[] PlikiDodatkowe = { "WERSJE.txt", "Instrukcja.pdf" };

        // Kopiuje exe oraz istniejace WERSJE.txt i Instrukcja.pdf do folder\poprzednia_wersja.
        public static void ZapiszKopie(string folder, string exe)
        {
            string kopia = Path.Combine(folder, FolderKopii);
            Directory.CreateDirectory(kopia);
            File.Copy(exe, Path.Combine(kopia, Path.GetFileName(exe)), true);
            foreach (var n in PlikiDodatkowe)
            {
                string z = Path.Combine(folder, n), k = Path.Combine(kopia, n);
                if (File.Exists(z)) File.Copy(z, k, true);
                else if (File.Exists(k)) File.Delete(k);
            }
        }

        // Przywraca pliki z kopii. false (bez zmian), gdy kopii exe nie ma albo nie da sie jej skopiowac.
        public static bool PrzywrocKopie(string folder, string exe)
        {
            string kopia = Path.Combine(folder, FolderKopii);
            string kExe = Path.Combine(kopia, Path.GetFileName(exe));
            if (!File.Exists(kExe)) return false;
            if (!KopiujZPonowieniem(kExe, exe)) return false;
            foreach (var n in PlikiDodatkowe)
            {
                string k = Path.Combine(kopia, n);
                if (File.Exists(k)) KopiujZPonowieniem(k, Path.Combine(folder, n));
            }
            return true;
        }

        // Do 10 prob co 1 s (plik moze byc jeszcze zablokowany przez konczacy sie proces).
        static bool KopiujZPonowieniem(string z, string cel)
        {
            for (int i = 0; ; i++)
            {
                try { File.Copy(z, cel, true); return true; }
                catch (Exception e)
                {
                    if (i >= 9) { Dziennik.Log("Nie moge przywrocic " + cel + ": " + e.Message); return false; }
                    System.Threading.Thread.Sleep(1000);
                }
            }
        }
    }
}
