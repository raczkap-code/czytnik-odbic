// Testy.cs - testy logiki niezaleznej od okien (uruchamiane w Mono, polecenie w CLAUDE.md).
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using CzytnikOdbic.Start;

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

        // ---------- informacja o nowej wersji (plik aktualizacja.txt, bez pobierania czegokolwiek) ----------
        static void TestNowszaWersjaWyzsza()
        {
            // 2.12 jest nowsza od 2.11 (porownanie liczbowe, nie tekstowe)
            Rowne(V("2.12"), Aktualizacja.NowszaWersja("Czytnik-odbic-aktualizacja-v2.12.zip", V("2.11")), "2.12 > 2.11");
            Rowne(V("2.10"), Aktualizacja.NowszaWersja("Czytnik-odbic-aktualizacja-v2.10.zip", V("2.9")), "2.10 > 2.9");
        }
        static void TestNowszaWersjaTaSama()
        {
            Rowne(null, Aktualizacja.NowszaWersja("Czytnik-odbic-aktualizacja-v2.11.zip", V("2.11")), "ta sama wersja");
        }
        static void TestNowszaWersjaStarsza()
        {
            Rowne(null, Aktualizacja.NowszaWersja("Czytnik-odbic-aktualizacja-v2.10.zip", V("2.11")), "starsza wersja");
        }
        static void TestNowszaWersjaZeSpacjami()
        {
            Rowne(V("2.12"), Aktualizacja.NowszaWersja("  Czytnik-odbic-aktualizacja-v2.12.zip\r\n", V("2.11")), "biale znaki z konca pliku");
        }
        static void TestNowszaWersjaSmieci()
        {
            Rowne(null, Aktualizacja.NowszaWersja("", V("2.11")), "pusty tekst");
            Rowne(null, Aktualizacja.NowszaWersja(null, V("2.11")), "null");
            Rowne(null, Aktualizacja.NowszaWersja("<html>404: Not Found</html>", V("2.11")), "strona bledu zamiast nazwy paczki");
            Rowne(null, Aktualizacja.NowszaWersja("inny-program-v9.9.zip", V("2.11")), "obca nazwa paczki");
            // paczki ze starym exe (dla programow 2.9 i starszych) nie sa aktualizacja dla 2.11+
            Rowne(null, Aktualizacja.NowszaWersja("Czytnik-odbic-v2.12.zip", V("2.11")), "dawna paczka z exe");
        }
        static void TestPlikInformacjiOsobnyOdNajnowszaTxt()
        {
            // najnowsza.txt jest zamrozony dla starych programow (2.6-2.9); nowe czytaja osobny plik
            Rowne("aktualizacja.txt", Aktualizacja.PlikInformacji, "nazwa pliku z nazwa paczki aktualizacji");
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
        static void TestLinkiDoPaczek()
        {
            Prawda(Aktualizacja.LinkPaczki.StartsWith("https://"), "link musi byc https");
            Prawda(Aktualizacja.LinkPaczki.EndsWith("/Czytnik-odbic-pelny.zip"), "link do pelnej paczki (pierwsza instalacja)");
            Rowne("https://raw.githubusercontent.com/raczkap-code/czytnik-odbic/main/wydania/Czytnik-odbic-aktualizacja-v2.12.zip",
                Aktualizacja.LinkAktualizacji(V("2.12")), "link do paczki aktualizacji (bez exe)");
        }
        static void TestInstrukcjaZawieraWszystkoCoPotrzebne()
        {
            string t = Aktualizacja.TrescInstrukcji(V("2.12"), V("2.11"), @"C:\Odbicia");
            Prawda(t.Contains("2.12") && t.Contains("2.11"), "numer nowej i obecnej wersji");
            Prawda(t.Contains("Pobierz aktualizację"), "przycisk pobierania");
            Prawda(t.Contains("Zainstaluj z pobranego pliku"), "przycisk instalacji z pliku");
            Prawda(t.Contains("Pobrane"), "gdzie szukac pobranego pliku");
        }
        static void TestInstrukcjaPokazujeRzeczywistyFolder()
        {
            // awaryjnie: pelna paczka rozpakowana do folderu, z ktorego dziala program
            string t = Aktualizacja.TrescInstrukcji(V("2.12"), V("2.11"), @"D:\Moje\Czytnik");
            Prawda(t.Contains(@"D:\Moje\Czytnik"), "folder programu");
            Prawda(!t.Contains(@"C:\Odbicia"), "bez sztywnego C:\\Odbicia, gdy program dziala gdzie indziej");
        }

        // ---------- wybor wersji przez staly plik startowy (folder wersje) ----------
        static string FolderZWersjami(params string[] wersje)
        {
            string f = NowyFolder();
            foreach (var w in wersje)
            {
                string d = Path.Combine(f, Wersje.Katalog, w);
                Directory.CreateDirectory(d);
                File.WriteAllText(Path.Combine(d, Wersje.Biblioteka), "x");
            }
            return f;
        }
        static void TestWersjeWybieraNajwyzsza()
        {
            string f = FolderZWersjami("2.9", "2.11", "2.10");
            Rowne(V("2.11"), Wersje.Wybierz(f), "najwyzsza liczbowo (2.11 > 2.10 > 2.9)");
        }
        static void TestWersjeFolderBezBibliotekiPomijany()
        {
            string f = FolderZWersjami("2.11");
            Directory.CreateDirectory(Path.Combine(f, Wersje.Katalog, "2.12"));
            Directory.CreateDirectory(Path.Combine(f, Wersje.Katalog, "smieci"));
            Rowne(V("2.11"), Wersje.Wybierz(f), "folder bez biblioteki i folder o obcej nazwie sa pomijane");
        }
        static void TestWersjeBrak()
        {
            Rowne(null, Wersje.Wybierz(NowyFolder()), "brak folderu wersje");
        }
        static void TestWersjeOdrzuconaPomijana()
        {
            string f = FolderZWersjami("2.11", "2.12");
            Wersje.Odrzuc(f, V("2.12"));
            Rowne(V("2.11"), Wersje.Wybierz(f), "odrzucona wersja jest pomijana");
            Rowne("2.12", File.ReadAllText(Path.Combine(f, Wersje.Katalog, Wersje.PlikPrzywrocono)).Trim(), "zapis dla dymka o powrocie");
        }
        static void TestWersjeWszystkieOdrzucone()
        {
            string f = FolderZWersjami("2.11");
            Wersje.Odrzuc(f, V("2.11"));
            Rowne(V("2.11"), Wersje.Wybierz(f), "gdy nie ma innej, lepiej uruchomic odrzucona niz nic");
        }
        static void TestProbaNieudanaWracaDoPoprzedniej()
        {
            string f = FolderZWersjami("2.11", "2.12");
            Wersje.ZapiszProbe(f, V("2.12"));
            for (int i = 1; i <= Wersje.MaxProb; i++)
                Rowne(V("2.12"), Wersje.WybierzPrzyStarcie(f), "uruchomienie proby nr " + i);
            Rowne(V("2.11"), Wersje.WybierzPrzyStarcie(f), "po " + Wersje.MaxProb + " nieudanych startach powrot do 2.11");
            Rowne(V("2.11"), Wersje.WybierzPrzyStarcie(f), "i zostaje 2.11");
            Prawda(!File.Exists(Path.Combine(f, Wersje.Katalog, Wersje.PlikProby)), "proba zakonczona");
        }
        static void TestProbaPotwierdzonaZostaje()
        {
            string f = FolderZWersjami("2.11", "2.12");
            Wersje.ZapiszProbe(f, V("2.12"));
            Rowne(V("2.12"), Wersje.WybierzPrzyStarcie(f), "pierwszy start nowej wersji");
            Prawda(Wersje.WProbie(f, V("2.12")), "w trakcie proby");
            Wersje.Potwierdz(f);
            Prawda(!Wersje.WProbie(f, V("2.12")), "po potwierdzeniu juz nie w probie");
            for (int i = 0; i < 10; i++) Rowne(V("2.12"), Wersje.WybierzPrzyStarcie(f), "kolejne starty " + i);
        }
        static void TestProbaNiePotwierdzanaPrzezStaraWersje()
        {
            // 2.11 dziala, uzytkownik zainstalowal 2.12 i wybral "Anuluj" zamiast ponownego uruchomienia;
            // pierwsze sprawdzenie czytnikow w 2.11 nie moze zdjac proby z 2.12
            string f = FolderZWersjami("2.11", "2.12");
            Wersje.ZapiszProbe(f, V("2.12"));
            Wersje.PotwierdzWersje(f, V("2.11"));
            Prawda(Wersje.WProbie(f, V("2.12")), "proba 2.12 zostaje");
            Wersje.PotwierdzWersje(f, V("2.12"));
            Prawda(!Wersje.WProbie(f, V("2.12")), "2.12 potwierdza sama siebie");
        }
        static void TestProbaInnejWersjiUsuwana()
        {
            string f = FolderZWersjami("2.11");
            Wersje.ZapiszProbe(f, V("2.12"));   // paczka 2.12 zniknela (np. antywirus)
            Rowne(V("2.11"), Wersje.WybierzPrzyStarcie(f), "start 2.11");
            Prawda(!File.Exists(Path.Combine(f, Wersje.Katalog, Wersje.PlikProby)), "nieaktualna proba usunieta");
        }
        static void TestNazwaFolderuWersji()
        {
            Rowne("2.12", Wersje.NazwaFolderu(new Version(2, 12, 0, 0)), "wersja z AssemblyVersion");
            Rowne("2.12.1", Wersje.NazwaFolderu(new Version(2, 12, 1, 0)), "poprawka");
            Rowne(V("2.12"), Wersje.Normalizuj(new Version(2, 12, 0, 0)), "2.12.0.0 = 2.12");
        }

        // ---------- instalacja aktualizacji z pobranego pliku ----------
        static string Paczka(params string[] wpisy)   // wpisy: "nazwa w zip=sciezka zrodla albo tekst"
        {
            string zip = Path.Combine(NowyFolder(), "paczka.zip");
            using (var z = ZipFile.Open(zip, ZipArchiveMode.Create))
                foreach (var w in wpisy)
                {
                    int i = w.IndexOf('=');
                    string nazwa = w.Substring(0, i), zr = w.Substring(i + 1);
                    if (File.Exists(zr)) z.CreateEntryFromFile(zr, nazwa);
                    else using (var s = new StreamWriter(z.CreateEntry(nazwa).Open())) s.Write(zr);
                }
            return zip;
        }
        static string Dll(string wersja) { return Path.Combine(Environment.GetEnvironmentVariable("CZYTNIK_TEST_DLL"), wersja, Wersje.Biblioteka); }

        static void TestInstalujZPaczkiAktualizacji()
        {
            string f = FolderZWersjami("2.11");
            File.WriteAllText(Path.Combine(f, "WERSJE.txt"), "stare");
            string zip = Paczka("CzytnikOdbic.Logika.dll=" + Dll("2.12"), "WERSJE.txt=nowe", "Instrukcja.pdf=pdf");
            Rowne(V("2.12"), Instalator.Zainstaluj(zip, f, V("2.11")), "zainstalowana wersja");
            Prawda(File.Exists(Path.Combine(f, Wersje.Katalog, "2.12", Wersje.Biblioteka)), "biblioteka w wersje\\2.12");
            Rowne("nowe", File.ReadAllText(Path.Combine(f, "WERSJE.txt")), "historia zmian w folderze programu");
            Rowne("pdf", File.ReadAllText(Path.Combine(f, "Instrukcja.pdf")), "instrukcja w folderze programu");
            Prawda(Wersje.WProbie(f, V("2.12")), "nowa wersja startuje na probe");
            Rowne(V("2.12"), Wersje.WybierzPrzyStarcie(f), "przy nastepnym starcie uruchomi sie 2.12");
        }
        static void TestInstalujZPelnejPaczkiNieRuszaExe()
        {
            string f = FolderZWersjami("2.11");
            File.WriteAllText(Path.Combine(f, "CzytnikOdbic.exe"), "staly plik startowy");
            string zip = Paczka("CzytnikOdbic.exe=inny exe", "BS_SDK.dll=inna", "wersje/2.12/CzytnikOdbic.Logika.dll=" + Dll("2.12"));
            Rowne(V("2.12"), Instalator.Zainstaluj(zip, f, V("2.11")), "pelna paczka tez dziala");
            Rowne("staly plik startowy", File.ReadAllText(Path.Combine(f, "CzytnikOdbic.exe")), "exe nie jest podmieniany");
            Prawda(!File.Exists(Path.Combine(f, "BS_SDK.dll")), "biblioteki czytnika nie sa podmieniane");
        }
        static void TestInstalujOdrzucaStarszaWersje()
        {
            string f = FolderZWersjami("2.11");
            string zip = Paczka("CzytnikOdbic.Logika.dll=" + Dll("2.9"));
            try { Instalator.Zainstaluj(zip, f, V("2.11")); Blad("brak bledu dla starszej wersji"); }
            catch (Exception e) { Prawda(e.Message.Contains("2.9") && e.Message.Contains("2.11"), "komunikat z obiema wersjami: " + e.Message); }
            Prawda(!Directory.Exists(Path.Combine(f, Wersje.Katalog, "2.9")), "nic nie zainstalowano");
        }
        static void TestInstalujOdrzucaObcaPaczke()
        {
            string f = FolderZWersjami("2.11");
            string zip = Paczka("cos.txt=x");
            try { Instalator.Zainstaluj(zip, f, V("2.11")); Blad("brak bledu dla obcej paczki"); }
            catch (Exception e) { Prawda(e.Message.Contains("Czytnik odbić"), "zrozumialy komunikat: " + e.Message); }
        }
        static void TestInstalujOdrzucaUszkodzonyZip()
        {
            // np. przerwane pobieranie albo inny plik z koncowka .zip
            string f = FolderZWersjami("2.11");
            string zip = Path.Combine(f, "Czytnik-odbic-aktualizacja-v2.12.zip");
            File.WriteAllText(zip, "to nie jest ZIP");
            try { Instalator.Zainstaluj(zip, f, V("2.11")); Blad("brak bledu dla uszkodzonego pliku"); }
            catch (Exception e) { Prawda(e.Message.Contains("Pobierz paczkę jeszcze raz"), "zrozumialy komunikat: " + e.Message); }
            Rowne(V("2.11"), Wersje.Wybierz(f), "dalej 2.11");
        }
        static void TestInstalujOdrzucaZepsutaZawartosc()
        {
            // poprawny spis plikow, ale zepsute dane w srodku (blad pobierania albo dysku)
            string f = FolderZWersjami("2.11");
            string zip = Paczka("CzytnikOdbic.Logika.dll=" + Dll("2.12"));
            var b = File.ReadAllBytes(zip);
            for (int i = 80; i < Math.Min(280, b.Length / 2); i++) b[i] ^= 0x5a;   // dane pierwszego pliku (za naglowkiem)
            File.WriteAllBytes(zip, b);
            try { Instalator.Zainstaluj(zip, f, V("2.11")); Blad("brak bledu dla zepsutej zawartosci"); }
            catch (Exception e) { Prawda(e.Message.Contains("Pobierz paczkę jeszcze raz"), "zrozumialy komunikat: " + e.Message); }
            Rowne(V("2.11"), Wersje.Wybierz(f), "dalej 2.11");
        }
        static void TestInstalujOdrzucaPodrobionaBiblioteke()
        {
            string f = FolderZWersjami("2.11");
            string zip = Paczka("CzytnikOdbic.Logika.dll=to nie jest biblioteka");
            try { Instalator.Zainstaluj(zip, f, V("2.11")); Blad("brak bledu dla uszkodzonej biblioteki"); }
            catch (Exception e) { Prawda(e.Message.Length > 0, "komunikat"); }
            Rowne(V("2.11"), Wersje.Wybierz(f), "dalej 2.11");
        }
        static void TestInstalujUsuwaDawneOdrzucenie()
        {
            string f = FolderZWersjami("2.11");
            Wersje.Odrzuc(f, V("2.12"));
            Instalator.Zainstaluj(Paczka("CzytnikOdbic.Logika.dll=" + Dll("2.12")), f, V("2.11"));
            Rowne(V("2.12"), Wersje.Wybierz(f), "swiadoma ponowna instalacja znosi odrzucenie");
        }
        static void TestInstalujSprzataStareWersje()
        {
            string f = FolderZWersjami("2.9", "2.10", "2.11");
            Instalator.Zainstaluj(Paczka("CzytnikOdbic.Logika.dll=" + Dll("2.12")), f, V("2.11"));
            var zostaly = Directory.GetDirectories(Path.Combine(f, Wersje.Katalog)).Select(Path.GetFileName).OrderBy(x => x).ToArray();
            Rowne("2.11,2.12", string.Join(",", zostaly), "zostaje dzialajaca i nowa");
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
