// Testy.cs - testy logiki niezaleznej od okien (uruchamiane w Mono, polecenie w CLAUDE.md).
using System;
using System.IO;
using System.Linq;
using System.Reflection;

namespace CzytnikOdbic.Testy
{
    static class Testy
    {
        static int bledy;
        static string biezacy;

        static int Main()
        {
            foreach (var m in typeof(Testy).GetMethods(BindingFlags.Static | BindingFlags.NonPublic)
                                           .Where(m => m.Name.StartsWith("Test")).OrderBy(m => m.Name))
            {
                biezacy = m.Name;
                int przed = bledy;
                try { m.Invoke(null, null); }
                catch (TargetInvocationException e) { Blad("wyjatek: " + e.InnerException); }
                if (bledy == przed) Console.WriteLine("OK    " + m.Name);
            }
            Console.WriteLine(bledy == 0 ? "WSZYSTKIE TESTY OK" : "BLEDOW: " + bledy);
            return bledy;
        }

        static void Blad(string opis) { bledy++; Console.WriteLine("BLAD  " + biezacy + ": " + opis); }
        static void Rowne(object oczekiwane, object wynik, string opis)
        {
            if (!Equals(oczekiwane, wynik)) Blad(opis + " - oczekiwano [" + (oczekiwane ?? "null") + "], jest [" + (wynik ?? "null") + "]");
        }
        static void Prawda(bool warunek, string opis) { if (!warunek) Blad(opis); }
        static string NowyFolder()
        {
            string f = Path.Combine(Path.GetTempPath(), "czytnik_test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(f);
            return f;
        }
        static Version V(string s) { return Version.Parse(s); }

        // ---------- informacja o nowej wersji (bez pobierania czegokolwiek) ----------
        static void TestNowszaWersjaWyzsza()
        {
            // 2.10 jest nowsza od 2.9 (porownanie liczbowe, nie tekstowe)
            Rowne(V("2.10"), Aktualizacja.NowszaWersja("Czytnik-odbic-v2.10.zip", V("2.9")), "2.10 > 2.9");
        }
        static void TestNowszaWersjaTaSama()
        {
            Rowne(null, Aktualizacja.NowszaWersja("Czytnik-odbic-v2.9.zip", V("2.9")), "ta sama wersja");
        }
        static void TestNowszaWersjaStarsza()
        {
            Rowne(null, Aktualizacja.NowszaWersja("Czytnik-odbic-v2.8.zip", V("2.9")), "starsza wersja");
        }
        static void TestNowszaWersjaZeSpacjami()
        {
            Rowne(V("2.11"), Aktualizacja.NowszaWersja("  Czytnik-odbic-v2.11.zip\r\n", V("2.10")), "biale znaki z konca pliku");
        }
        static void TestNowszaWersjaSmieci()
        {
            Rowne(null, Aktualizacja.NowszaWersja("", V("2.9")), "pusty tekst");
            Rowne(null, Aktualizacja.NowszaWersja(null, V("2.9")), "null");
            Rowne(null, Aktualizacja.NowszaWersja("<html>404: Not Found</html>", V("2.9")), "strona bledu zamiast nazwy paczki");
            Rowne(null, Aktualizacja.NowszaWersja("inny-program-v9.9.zip", V("2.9")), "obca nazwa paczki");
        }

        // ---------- przypomnienie raz dziennie ----------
        static void TestPrzypomnienieRazDziennie()
        {
            var teraz = new DateTime(2026, 12, 18, 14, 0, 0);
            Rowne(true, Aktualizacja.CzyPrzypomniec(null, teraz), "jeszcze nie przypominano");
            Rowne(false, Aktualizacja.CzyPrzypomniec(new DateTime(2026, 12, 18, 8, 0, 0), teraz), "juz dzis przypominano");
            Rowne(true, Aktualizacja.CzyPrzypomniec(new DateTime(2026, 12, 17, 23, 59, 0), teraz), "przypominano wczoraj");
        }

        // ---------- instrukcja aktualizacji pokazywana w programie ----------
        static void TestLinkWskazujePelnaPaczke()
        {
            Prawda(Aktualizacja.LinkPaczki.StartsWith("https://"), "link musi byc https");
            Prawda(Aktualizacja.LinkPaczki.EndsWith("/Czytnik-odbic-pelny.zip"), "link do pelnej paczki (z bibliotekami), nie do paczki z podfolderem");
        }
        static void TestInstrukcjaZawieraWszystkoCoPotrzebne()
        {
            string t = Aktualizacja.TrescInstrukcji(V("2.11"), V("2.10"), @"C:\Odbicia");
            Prawda(t.Contains("2.11") && t.Contains("2.10"), "numer nowej i obecnej wersji");
            Prawda(t.Contains(@"C:\Odbicia"), "folder, do ktorego rozpakowac");
            Prawda(t.Contains("Wyodrębnij"), "krok rozpakowania");
            Prawda(t.Contains("Zakończ"), "krok zamkniecia programu");
            Prawda(t.Contains("Odblokuj"), "krok odblokowania pobranego pliku");
            Prawda(t.Contains("Zastąp"), "zgoda na zastapienie plikow");
        }
        static void TestInstrukcjaPokazujeRzeczywistyFolder()
        {
            // program uruchomiony z innego folderu (np. Pobrane) ma kazac rozpakowac wlasnie tam
            string t = Aktualizacja.TrescInstrukcji(V("2.11"), V("2.10"), @"D:\Moje\Czytnik");
            Prawda(t.Contains(@"D:\Moje\Czytnik"), "folder programu");
            Prawda(!t.Contains(@"C:\Odbicia"), "bez sztywnego C:\\Odbicia, gdy program dziala gdzie indziej");
        }

        // ---------- zgodnosc z wersja 2.9 (jej straznik czeka na potwierdzenie startu 2.10) ----------
        static void TestNazwaPlikuPotwierdzeniaBezZmian()
        {
            // wersja 2.9 szuka dokladnie tego pliku po aktualizacji - nie zmieniac nazwy
            Rowne("uruchomiono_ok.txt", Potwierdzenie.PlikOk, "nazwa pliku potwierdzenia");
        }
        static void TestPotwierdzZapisujeWersje()
        {
            string f = NowyFolder();
            Potwierdzenie.Potwierdz(f);
            Rowne(Potwierdzenie.WersjaProgramu().ToString(), File.ReadAllText(Path.Combine(f, Potwierdzenie.PlikOk)), "wersja z metadanych exe (ta sama, ktora czyta straznik 2.9)");
        }
        static void TestWersjaProgramuZgodnaZWer()
        {
            // przypomina o podniesieniu obu numerow przy wydaniu (AssemblyVersion i Wer.Wersja)
            Rowne(Wer.Wersja, Potwierdzenie.WersjaProgramu().ToString(), "Wer.Wersja = AssemblyVersion (Major.Minor)");
        }
    }
}
