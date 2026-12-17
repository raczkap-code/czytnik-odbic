// Testy.cs - testy logiki niezaleznej od okien (uruchamiane w Mono, polecenie w CLAUDE.md).
using System;
using System.Collections.Generic;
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
        static string NowyFolder()
        {
            string f = Path.Combine(Path.GetTempPath(), "czytnik_test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(f);
            return f;
        }
        static Version V(string s) { return Version.Parse(s); }

        // ---------- Task 1: wybor paczki i blokada wersji ----------
        static void TestWyborNajwyzszej()
        {
            var n = new[] { "Czytnik-odbic-v2.8.zip", "Czytnik-odbic-v2.10.zip", "Czytnik-odbic-v2.9.zip" };
            Rowne("Czytnik-odbic-v2.10.zip", Powrot.WybierzPaczke(n, V("2.8"), null), "najwyzsza wersja");
        }
        static void TestPomijaZablokowana()
        {
            Rowne(null, Powrot.WybierzPaczke(new[] { "Czytnik-odbic-v2.9.zip" }, V("2.8"), V("2.9")), "zablokowana pominieta");
        }
        static void TestWyzszaOdZablokowanej()
        {
            var n = new[] { "Czytnik-odbic-v2.9.zip", "Czytnik-odbic-v2.10.zip" };
            Rowne("Czytnik-odbic-v2.10.zip", Powrot.WybierzPaczke(n, V("2.8"), V("2.9")), "wyzsza od zablokowanej");
        }
        static void TestNieStarsza()
        {
            Rowne(null, Powrot.WybierzPaczke(new[] { "Czytnik-odbic-v2.8.zip" }, V("2.8"), null), "ta sama wersja");
        }
        static void TestBlokadaPlik()
        {
            string f = NowyFolder();
            Rowne(null, Powrot.Zablokowana(f), "brak pliku");
            Powrot.Zablokuj(f, V("2.9"));
            Rowne(V("2.9"), Powrot.Zablokowana(f), "po zablokowaniu");
            Powrot.Odblokuj(f, V("2.10"));
            Rowne(V("2.9"), Powrot.Zablokowana(f), "odblokowanie innej wersji");
            Powrot.Odblokuj(f, V("2.9"));
            Rowne(null, Powrot.Zablokowana(f), "po odblokowaniu");
        }
        static void TestBlokadaUszkodzona()
        {
            string f = NowyFolder();
            File.WriteAllText(Path.Combine(f, Powrot.PlikBlokady), "abc");
            Rowne(null, Powrot.Zablokowana(f), "tresc abc");
            File.WriteAllText(Path.Combine(f, Powrot.PlikBlokady), "");
            Rowne(null, Powrot.Zablokowana(f), "pusty plik");
        }

        // ---------- Task 2: kopia i przywracanie plikow ----------
        static string Czytaj(string f, string n) { return File.ReadAllText(Path.Combine(f, n)); }
        static void Pisz(string f, string n, string t) { File.WriteAllText(Path.Combine(f, n), t); }

        static void TestKopiaIPowrot()
        {
            string f = NowyFolder(), exe = Path.Combine(f, "CzytnikOdbic.exe");
            Pisz(f, "CzytnikOdbic.exe", "A"); Pisz(f, "WERSJE.txt", "wA");
            Powrot.ZapiszKopie(f, exe);
            Pisz(f, "CzytnikOdbic.exe", "B"); Pisz(f, "WERSJE.txt", "wB");
            Rowne(true, Powrot.PrzywrocKopie(f, exe), "wynik przywracania");
            Rowne("A", Czytaj(f, "CzytnikOdbic.exe"), "exe przywrocony");
            Rowne("wA", Czytaj(f, "WERSJE.txt"), "WERSJE.txt przywrocony");
        }
        static void TestBrakKopii()
        {
            string f = NowyFolder(), exe = Path.Combine(f, "CzytnikOdbic.exe");
            Pisz(f, "CzytnikOdbic.exe", "B");
            Rowne(false, Powrot.PrzywrocKopie(f, exe), "brak kopii");
            Rowne("B", Czytaj(f, "CzytnikOdbic.exe"), "exe bez zmian");
        }
        static void TestBrakInstrukcji()
        {
            string f = NowyFolder(), exe = Path.Combine(f, "CzytnikOdbic.exe");
            Pisz(f, "CzytnikOdbic.exe", "A");
            Powrot.ZapiszKopie(f, exe);
            Pisz(f, "CzytnikOdbic.exe", "B");
            Rowne(true, Powrot.PrzywrocKopie(f, exe), "bez WERSJE.txt i Instrukcja.pdf");
            Rowne("A", Czytaj(f, "CzytnikOdbic.exe"), "exe przywrocony");
            Rowne(false, File.Exists(Path.Combine(f, "Instrukcja.pdf")), "brak instrukcji nie tworzy pliku");
        }

        // ---------- Task 3: straznik ----------
        static readonly TimeSpan Krok = TimeSpan.FromMilliseconds(100);
        static System.Diagnostics.Process Spij(string sekundy)
        {
            return System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("sleep", sekundy) { UseShellExecute = false });
        }

        static void TestPotwierdzenie()
        {
            string f = NowyFolder();
            var p = Spij("30");
            new System.Threading.Thread(() => { System.Threading.Thread.Sleep(300); Pisz(f, Powrot.PlikOk, "2.9"); }).Start();
            Rowne(Powrot.Wynik.Potwierdzono, Powrot.CzekajNaPotwierdzenie(p, V("2.9"), f, TimeSpan.FromSeconds(10), Krok, () => false), "potwierdzono");
            Rowne(false, File.Exists(Path.Combine(f, Powrot.PlikOk)), "plik potwierdzenia usuniety");
            Rowne(false, p.HasExited, "nowa wersja dziala dalej");
            p.Kill();
        }
        static void TestInnaWersjaWPliku()
        {
            string f = NowyFolder();
            Pisz(f, Powrot.PlikOk, "2.8");
            var p = Spij("30");
            Rowne(Powrot.Wynik.Blad, Powrot.CzekajNaPotwierdzenie(p, V("2.9"), f, TimeSpan.FromSeconds(1), Krok, () => false), "inna wersja w pliku");
            Rowne(true, p.HasExited, "proces zatrzymany");
        }
        static void TestProcesSieZakonczyl()
        {
            string f = NowyFolder();
            var p = Spij("0.2");
            var t = DateTime.Now;
            Rowne(Powrot.Wynik.Blad, Powrot.CzekajNaPotwierdzenie(p, V("2.9"), f, TimeSpan.FromSeconds(5), Krok, () => false), "proces sie zakonczyl");
            Rowne(true, (DateTime.Now - t).TotalSeconds < 2, "wykryte szybko, bez czekania na limit");
        }
        static void TestLimit()
        {
            string f = NowyFolder();
            var p = Spij("30");
            Rowne(Powrot.Wynik.Blad, Powrot.CzekajNaPotwierdzenie(p, V("2.9"), f, TimeSpan.FromSeconds(1), Krok, () => false), "minal limit");
            Rowne(true, p.HasExited, "zawieszony proces zatrzymany");
        }
        static void TestPotwierdzZapisujeWersje()
        {
            string f = NowyFolder();
            Powrot.Potwierdz(f);
            Rowne(Powrot.WersjaProgramu().ToString(), Czytaj(f, Powrot.PlikOk), "wersja z metadanych exe (ta sama, ktora czyta straznik)");
        }
        static void TestWersjaProgramuZgodnaZWer()
        {
            // przypomina o podniesieniu obu numerow przy wydaniu (AssemblyVersion i Wer.Wersja)
            Rowne(Wer.Wersja, Powrot.WersjaProgramu().ToString(), "Wer.Wersja = AssemblyVersion (Major.Minor)");
        }
        static void TestKoniecSesji()
        {
            // wylogowanie/zamykanie Windows przed potwierdzeniem: nie wolno uznac wersji za zla
            string f = NowyFolder();
            var p = Spij("0.2");
            Rowne(Powrot.Wynik.KoniecSesji, Powrot.CzekajNaPotwierdzenie(p, V("2.9"), f, TimeSpan.FromSeconds(5), Krok, () => true), "koniec sesji");
        }
    }
}
