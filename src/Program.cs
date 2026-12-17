// Program.cs - program w zasobniku systemowym, instalacja, aktualizacje, diagnostyka.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace CzytnikOdbic
{
    static class Program
    {
        public const string Tytul = "Czytnik odbić";
        public static Mutex Blokada;
        public static bool MamBlokade;
        public static bool PoAktualizacji;          // uruchomiony przez aktualizacje (albo straznika)
        public static Action Straznik;              // tryb straznika po aktualizacji, wykonywany po zamknieciu okna
        public static string ExePath { get { return Assembly.GetExecutingAssembly().Location; } }

        public static void Okno(string tekst, MessageBoxIcon ikona = MessageBoxIcon.Information)
        {
            MessageBox.Show(tekst, Tytul + " v" + Wer.Wersja, MessageBoxButtons.OK, ikona);
        }

        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var a = new HashSet<string>(args.Select(x => x.TrimStart('-', '/').ToLowerInvariant()));

            // sprzatanie po aktualizacji
            try { foreach (var f in Directory.GetFiles(Wer.Folder, "*.old.exe")) File.Delete(f); } catch { }

            // uruchomiony prosto z archiwum ZIP (Windows wypakowal tylko exe do folderu tymczasowego)
            if (Wer.Folder.StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase) && !File.Exists(Path.Combine(Wer.Folder, "BS_SDK.dll")))
            {
                Okno("Najpierw rozpakuj archiwum:\nkliknij plik ZIP prawym przyciskiem → Wyodrębnij wszystkie → wpisz C:\\Odbicia → Wyodrębnij.\nPotem uruchom CzytnikOdbic.exe z folderu C:\\Odbicia.", MessageBoxIcon.Warning);
                return 1;
            }

            if (a.Contains("odinstaluj")) { Odinstaluj(a.Contains("cicho")); return 0; }
            if (a.Contains("instaluj")) ZakonczStaraWersje();

            Ustawienia u;
            try { u = Ustawienia.Wczytaj(); Sdk.Zaladuj(u); }
            catch (Exception e)
            {
                Dziennik.Log("Blad startu: " + e.Message);
                Okno("Nie mogę uruchomić programu:\n" + e.Message, MessageBoxIcon.Error);
                return 1;
            }

            if (a.Contains("test")) { Diagnostyka.Test(u); return 0; }
            // pierwsze uruchomienie bez instalatora (z rozpakowanego ZIP) = instalacja: ustawienia + autostart
            PoAktualizacji = a.Contains("poaktualizacji");
            if (!u.Skonfigurowane && !PoAktualizacji) a.Add("instaluj");

            // Tylko jedna kopia programu na komputerze. Po aktualizacji nowa kopia czeka na zamkniecie starej.
            Blokada = new Mutex(false, @"Global\CzytnikOdbicTray");
            try { MamBlokade = Blokada.WaitOne(a.Contains("poaktualizacji") || a.Contains("instaluj") ? 30000 : 0); }
            catch (AbandonedMutexException) { MamBlokade = true; }

            if (a.Contains("instaluj"))
            {
                if (!u.Skonfigurowane)
                {
                    using (var o = new OknoUstawien(u, "Witaj! Ustaw nazwę przedszkola, folder na pliki i sprawdź czytniki."))
                        if (o.ShowDialog() != DialogResult.OK) { Okno("Instalacja przerwana - ustawienia nie zostały zapisane.", MessageBoxIcon.Warning); return 0; }
                    u = Ustawienia.Wczytaj(); Sdk.U = u;
                }
                UstawAutostart(true);
                Dziennik.Log("Zainstalowano autostart (v" + Wer.Wersja + ", " + ExePath + ")");
                if (!MamBlokade) { if (!a.Contains("cicho")) Okno("Zainstalowano autostart.\nProgram już działa - uruchom ponownie komputer, aby wczytał nową wersję."); return 0; }
                if (!a.Contains("cicho")) Okno("Zainstalowano. Program będzie uruchamiał się razem z Windows.\nIkona pojawi się przy zegarze.");
            }
            else if (!MamBlokade) { Okno("Program już działa - ikona jest przy zegarze."); return 0; }

            if (!u.Skonfigurowane)
            {
                using (var o = new OknoUstawien(u, "Program nie jest jeszcze skonfigurowany. Uzupełnij ustawienia."))
                    if (o.ShowDialog() == DialogResult.OK) { u = Ustawienia.Wczytaj(); Sdk.U = u; }
            }

            Application.Run(new Zasobnik(u));
            try { Blokada.ReleaseMutex(); } catch { }
            if (Straznik != null) Straznik();
            return 0;
        }

        // ---------------- Autostart (rejestr uzytkownika - bez uprawnien administratora) ----------------
        const string KluczRun = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public static void UstawAutostart(bool wlacz)
        {
            using (var k = Registry.CurrentUser.OpenSubKey(KluczRun, true))
            {
                if (wlacz) k.SetValue("CzytnikOdbic", "\"" + ExePath + "\"");
                else if (k.GetValue("CzytnikOdbic") != null) k.DeleteValue("CzytnikOdbic");
            }
        }

        // Zatrzymuje stara wersje (PowerShell) i usuwa jej skrot z autostartu.
        static void ZakonczStaraWersje()
        {
            try
            {
                string lnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Czytnik odbic.lnk");
                if (File.Exists(lnk)) { File.Delete(lnk); Dziennik.Log("Usunieto autostart starej wersji (PowerShell)"); }
                Thread.Sleep(1000);
            }
            catch (Exception e) { Dziennik.Log("Zatrzymywanie starej wersji: " + e.Message); }
        }

        static void Odinstaluj(bool cicho)
        {
            try { UstawAutostart(false); } catch { }
            ZakonczStaraWersje();
            foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(ExePath)))
                if (p.Id != Process.GetCurrentProcess().Id) try { p.Kill(); } catch { }
            Dziennik.Log("Odinstalowano autostart");
            if (!cicho) Okno("Program usunięty z autostartu i zatrzymany.");
        }

        public static Process UruchomPonownie()
        {
            return Process.Start(new ProcessStartInfo(ExePath, "/poaktualizacji") { WorkingDirectory = Wer.Folder, UseShellExecute = false });
        }
    }

    // ---------------- Aktualizacje ----------------
    static class Aktualizacja
    {
        public const string NazwaExe = "CzytnikOdbic.exe";
        public const string PlikInstrukcji = "Instrukcja.pdf";

        public static Version WersjaZNazwy(string nazwa)
        {
            var m = Regex.Match(nazwa ?? "", @"v(\d+\.\d+(\.\d+)?)");
            Version v;
            return m.Success && Version.TryParse(m.Groups[1].Value, out v) ? v : null;
        }
        static Version Teraz { get { return Version.Parse(Wer.Wersja); } }

        // ---- Nextcloud (udostepniony folder z haslem) przez WebDAV ----
        static string Dav(string url, string metoda, string login, string haslo, string plikWyjsciowy)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = metoda;
            req.Timeout = 60000;
            req.UserAgent = "CzytnikOdbic/" + Wer.Wersja;
            req.Headers.Add("Authorization", "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(login + ":" + haslo)));
            req.Headers.Add("X-Requested-With", "XMLHttpRequest");
            if (metoda == "PROPFIND")
            {
                req.Headers.Add("Depth", "1");
                req.ContentType = "application/xml";
                var body = Encoding.UTF8.GetBytes("<?xml version=\"1.0\"?><d:propfind xmlns:d=\"DAV:\"><d:prop><d:displayname/></d:prop></d:propfind>");
                req.ContentLength = body.Length;
                using (var st = req.GetRequestStream()) st.Write(body, 0, body.Length);
            }
            using (var resp = req.GetResponse())
            using (var st = resp.GetResponseStream())
            {
                if (plikWyjsciowy != null) { using (var fs = File.Create(plikWyjsciowy)) st.CopyTo(fs); return null; }
                using (var r = new StreamReader(st, Encoding.UTF8)) return r.ReadToEnd();
            }
        }

        // Zwraca sciezke do pobranej paczki z nowsza wersja albo null.
        public static string Szukaj(Ustawienia u)
        {
            string zr = (u.ZrodloAktualizacji ?? "").Trim();
            if (zr.Length == 0 || zr.Equals("brak", StringComparison.OrdinalIgnoreCase)) return null;
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

            var nc = Regex.Match(zr, @"^(https?://.+?)/(?:index\.php/)?s/([A-Za-z0-9]+)/?$");
            if (nc.Success)
            {
                string baza = nc.Groups[1].Value, token = nc.Groups[2].Value;
                var proby = new[]
                {
                    new[] { baza + "/public.php/webdav/", token },
                    new[] { baza + "/public.php/dav/files/" + token + "/", "anonymous" },
                    new[] { baza + "/public.php/dav/files/" + token + "/", token },
                };
                var bledy = new List<string>();
                foreach (var p in proby)
                {
                    string xml;
                    try { xml = Dav(p[0], "PROPFIND", p[1], u.HasloAktualizacji, null); }
                    catch (Exception e) { bledy.Add(p[0] + ": " + e.Message); continue; }
                    var pliki = Regex.Matches(xml, @"<[a-zA-Z]*:?href>([^<]+)</[a-zA-Z]*:?href>").Cast<Match>()
                        .Select(m => Uri.UnescapeDataString(m.Groups[1].Value.TrimEnd('/').Split('/').Last())).ToList();
                    var naj = Najnowsza(pliki);
                    if (naj == null) return null;
                    string cel = Path.Combine(Path.GetTempPath(), naj);
                    Dav(p[0] + Uri.EscapeDataString(naj), "GET", p[1], u.HasloAktualizacji, cel);
                    return cel;
                }
                throw new Exception("Nie mogę odczytać folderu aktualizacji (sprawdź link i hasło). " + string.Join(" | ", bledy));
            }
            if (Regex.IsMatch(zr, "^https?://"))
            {
                using (var wc = new WebClient { Encoding = Encoding.UTF8 })
                {
                    wc.Headers.Add("User-Agent", "CzytnikOdbic/" + Wer.Wersja);
                    string baza = zr.TrimEnd('/');
                    string nazwa = wc.DownloadString(baza + "/najnowsza.txt").Trim();
                    if (Najnowsza(new[] { nazwa }) == null) return null;
                    string cel = Path.Combine(Path.GetTempPath(), nazwa);
                    wc.Headers.Add("User-Agent", "CzytnikOdbic/" + Wer.Wersja);
                    wc.DownloadFile(baza + "/" + nazwa, cel);
                    return cel;
                }
            }
            if (!Directory.Exists(zr)) throw new Exception("Źródło aktualizacji jest niedostępne: " + zr);
            var plik = Najnowsza(Directory.GetFiles(zr, "Czytnik-odbic-v*.zip").Select(Path.GetFileName));
            if (plik == null) return null;
            string c2 = Path.Combine(Path.GetTempPath(), plik);
            File.Copy(Path.Combine(zr, plik), c2, true);
            return c2;
        }

        // Nazwa najnowszej paczki z wersja wyzsza od biezacej (z pominieciem zablokowanej) albo null.
        static string Najnowsza(IEnumerable<string> nazwy)
        {
            return Powrot.WybierzPaczke(nazwy, Teraz, Powrot.Zablokowana(Wer.Folder));
        }

        // Rozpakowuje paczke; zwraca folder tymczasowy i wersje programu z paczki.
        public static string Rozpakuj(string zip, out Version wersja)
        {
            string tmp = Path.Combine(Path.GetTempPath(), "CzytnikAktualizacja_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tmp);
            using (var arch = ZipFile.OpenRead(zip))
                foreach (var e in arch.Entries)
                    if (e.Name.Equals(NazwaExe, StringComparison.OrdinalIgnoreCase) || e.Name.Equals("WERSJE.txt", StringComparison.OrdinalIgnoreCase) || e.Name.Equals(PlikInstrukcji, StringComparison.OrdinalIgnoreCase))
                        e.ExtractToFile(Path.Combine(tmp, e.Name), true);
            string exe = Path.Combine(tmp, NazwaExe);
            if (!File.Exists(exe)) throw new Exception("To nie jest paczka programu Czytnik odbić (brak " + NazwaExe + ").");
            var v = AssemblyName.GetAssemblyName(exe).Version;
            wersja = new Version(v.Major, v.Minor);
            return tmp;
        }

        // Podmienia plik exe (dzialajacy plik mozna przemianowac) i WERSJE.txt.
        public static void Zainstaluj(string tmp)
        {
            string obecny = Assembly.GetExecutingAssembly().Location;
            Powrot.ZapiszKopie(Wer.Folder, obecny);
            string stary = Path.Combine(Wer.Folder, Path.GetFileNameWithoutExtension(obecny) + ".old.exe");
            if (File.Exists(stary)) File.Delete(stary);
            File.Move(obecny, stary);
            File.Copy(Path.Combine(tmp, NazwaExe), obecny, true);
            string wer = Path.Combine(tmp, "WERSJE.txt");
            if (File.Exists(wer)) File.Copy(wer, Path.Combine(Wer.Folder, "WERSJE.txt"), true);
            string ins = Path.Combine(tmp, PlikInstrukcji);
            if (File.Exists(ins)) try { File.Copy(ins, Path.Combine(Wer.Folder, PlikInstrukcji), true); } catch { }
            try { Directory.Delete(tmp, true); } catch { }
        }
    }

    // ---------------- Diagnostyka (zamiast konsoli) ----------------
    static class Diagnostyka
    {
        public static void Test(Ustawienia u)
        {
            using (var o = new OknoTekstu("Test czytników - Czytnik odbić v" + Wer.Wersja))
            {
                o.Show();
                o.Pisz("Czytnik odbić - wersja " + Wer.Wersja + " (" + Wer.Data + ")");
                o.Pisz("Lokalizacja: " + u.Lokalizacja);
                o.Pisz("Folder programu: " + Wer.Folder);
                o.Pisz("Wyszukiwanie czytników (sieć lokalna UDP + adresy: " + string.Join(", ", u.AdresyDodatk) + ")...");
                var lista = Rejestr.Wczytaj(u);
                var w = Sdk.Wykryj(lista, u.AdresyDodatk, true);
                foreach (var z in w.Znalezione) o.Pisz(string.Format("  ID {0,-11} adres {1,-15} (znaleziony przez {2})", z.Id, z.Ip, z.PrzezTCP ? "TCP" : "UDP"));
                if (w.Znalezione.Count == 0) o.Pisz("  Nic nie znaleziono w sieci.");
                if (!w.Znalezione.Any(z => !z.PrzezTCP)) o.Pisz("  Uwaga: wyszukiwanie UDP nic nie zwróciło (zapora Windows?).");
                foreach (var k in w.Konflikty) o.Pisz("  KONFLIKT: kilka czytników ma adres " + k + "!");
                foreach (var cz in lista)
                {
                    o.Pisz("");
                    o.Pisz("=== " + cz.Nazwa + " (ID " + cz.Id + ") ===");
                    var c = Sdk.Polacz(cz.Adres, cz.Id);
                    if (c == null) { o.Pisz("  Brak połączenia (ostatni adres: " + cz.Adres + ")."); continue; }
                    try
                    {
                        o.Pisz("  Połączono: adres " + c.Ip + ":" + u.Port + ", typ " + c.Typ);
                        o.Pisz("  Zapisów w pamięci : " + Sdk.LiczbaZapisow(c));
                        o.Pisz("  Zegar komputera   : " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                        var z = Sdk.Zegar(c);
                        o.Pisz("  Zegar czytnika    : " + (z.HasValue ? z.Value.ToString("yyyy-MM-dd HH:mm:ss") : "?"));
                    }
                    finally { Sdk.Rozlacz(c); }
                }
                o.Pisz("");
                o.Pisz("Koniec testu.");
                o.Hide();
                o.ShowDialog();
            }
        }

        public static void Surowe(Ustawienia u, List<Czytnik> czytniki)
        {
            using (var z = new OknoZakresu("Zrzut surowych zdarzeń", "Zapisz"))
            {
                if (z.ShowDialog() != DialogResult.OK) return;
                var linie = new List<string> { "czas,id_czytnika,ip,zdarzenie,podkod,tna,uzytkownik,czas_surowy" };
                var bledy = new List<string>();
                foreach (var cz in czytniki)
                {
                    var c = Sdk.Polacz(cz.Adres, cz.Id);
                    if (c == null) { bledy.Add(cz.Nazwa); continue; }
                    try
                    {
                        foreach (var r in Sdk.CzytajRekordy(c, z.Od, z.Do))
                            linie.Add(string.Format("{0:yyyy-MM-dd HH:mm:ss},{1},{2},0x{3:X2},0x{4:X2},{5},{6},{7}", r.Czas, c.Id, c.Ip, r.Ev, r.Sub, r.Tna, r.UserID, r.CzasSurowy));
                    }
                    finally { Sdk.Rozlacz(c); }
                }
                string plik = Path.Combine(Wer.Folder, "surowe_" + z.Od.ToString("yyyy-MM-dd") + "_" + z.Do.ToString("yyyy-MM-dd") + ".csv");
                File.WriteAllLines(plik, linie, new UTF8Encoding(false));
                Dziennik.Log("Zrzut surowy: " + (linie.Count - 1) + " zdarzen -> " + plik);
                Program.Okno("Zapisano " + (linie.Count - 1) + " zdarzeń do pliku:\n" + plik + (bledy.Count > 0 ? "\n\nBrak połączenia z: " + string.Join(", ", bledy) : ""));
                Process.Start("explorer.exe", "/select,\"" + plik + "\"");
            }
        }
    }

    // ---------------- Program w zasobniku ----------------
    class Zasobnik : ApplicationContext
    {
        Ustawienia u;
        readonly List<Czytnik> czytniki;
        readonly NotifyIcon ikona;
        readonly ContextMenuStrip menu;
        readonly ToolStripMenuItem mLok;
        readonly List<ToolStripItem> pozycjeCzytnikow = new List<ToolStripItem>();
        readonly System.Windows.Forms.Timer timer;
        readonly Icon ikZiel, ikPom, ikCzer, ikSzara;
        readonly DateTime start = DateTime.Now;
        readonly string plikStanu = Path.Combine(Wer.Folder, "stan.txt");
        readonly string plikPoAktualizacji = Path.Combine(Wer.Folder, "zaktualizowano.txt");
        readonly Dictionary<string, DateTime> pierwszaProba = new Dictionary<string, DateTime>();
        bool zajety;
        bool potwierdzonoStart;
        DateTime? ostatnieSzukanie, nastepnaKontrola, ostatniaAktualizacja;
        readonly HashSet<string> zgloszoneKonflikty = new HashSet<string>();
        DateTime? ostatniRaport;
        bool raportPoPobraniu;
        readonly Dictionary<uint, DateTime> probyPrzywrocenia = new Dictionary<uint, DateTime>();
        ZaufanyCzas.Ocena czas = new ZaufanyCzas.Ocena { PcWiarygodny = true };
        string zgloszonyProblemZegara = "";
        string ostatniStanRaportu;
        bool bladRaportuZgloszony;
        int? zdarzenWczoraj;

        public Zasobnik(Ustawienia ust)
        {
            u = ust;
            czytniki = Rejestr.Wczytaj(u);
            ikZiel = Kropka(Color.LimeGreen); ikPom = Kropka(Color.Orange); ikCzer = Kropka(Color.Red); ikSzara = Kropka(Color.Gray);

            menu = new ContextMenuStrip();
            mLok = new ToolStripMenuItem(u.Lokalizacja) { Enabled = false, Visible = u.Lokalizacja.Length > 0 };
            mLok.Font = new Font(mLok.Font, FontStyle.Bold);
            menu.Items.Add(mLok);
            menu.Items.Add(new ToolStripSeparator());
            var m1 = new ToolStripMenuItem("Pobierz odbicia teraz...", null, (s, e) => PobierzRecznie());
            m1.Font = new Font(m1.Font, FontStyle.Bold);
            menu.Items.Add(m1);
            menu.Items.Add("Sprawdź czytniki", null, (s, e) => Kontrola(true, false));
            menu.Items.Add("Wyszukaj czytniki w sieci", null, (s, e) => Kontrola(true, true));
            menu.Items.Add("Otwórz folder z plikami", null, (s, e) => { Directory.CreateDirectory(u.FolderPlikow); Process.Start("explorer.exe", "\"" + u.FolderPlikow + "\""); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Instrukcja obsługi", null, (s, e) => OtworzInstrukcje());
            menu.Items.Add("Ustawienia...", null, (s, e) => ZmienUstawienia());
            var serwis = new ToolStripMenuItem("Serwis");
            serwis.DropDownItems.Add("Test czytników", null, (s, e) => Bezpiecznie(() => Diagnostyka.Test(u)));
            serwis.DropDownItems.Add("Zrzut surowych zdarzeń...", null, (s, e) => Bezpiecznie(() => Diagnostyka.Surowe(u, czytniki)));
            serwis.DropDownItems.Add("Zapomnij czytniki i wyszukaj od nowa", null, (s, e) => ZapomnijCzytniki());
            serwis.DropDownItems.Add("Zmień adres IP czytnika...", null, (s, e) => ZmienAdresRecznie());
            serwis.DropDownItems.Add("Wyślij raport teraz", null, (s, e) => WyslijRaport("recznie", true));
            serwis.DropDownItems.Add("Otwórz dziennik", null, (s, e) => { if (File.Exists(Dziennik.Plik)) Process.Start("notepad.exe", "\"" + Dziennik.Plik + "\""); });
            menu.Items.Add(serwis);
            menu.Items.Add("Sprawdź aktualizacje teraz", null, (s, e) => SprawdzAktualizacje(true));
            menu.Items.Add("Aktualizuj z pliku...", null, (s, e) => AktualizujZPliku());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("Wersja " + Wer.Wersja + " (" + Wer.Data + ")") { Enabled = false });
            menu.Items.Add("Zakończ", null, (s, e) => { Dziennik.Log("Program zakonczony przez uzytkownika"); Zakoncz(); });
            menu.Opening += (s, e) => OdswiezMenu();

            ikona = new NotifyIcon { Icon = ikSzara, Text = "Czytnik odbić - uruchamianie...", Visible = true, ContextMenuStrip = menu };
            ikona.DoubleClick += (s, e) => PobierzRecznie();

            timer = new System.Windows.Forms.Timer { Interval = 30000 };
            timer.Tick += (s, e) => Tik();
            timer.Start();

            Dziennik.Log("Start programu v" + Wer.Wersja + " (exe; lokalizacja: " + u.Lokalizacja + "; znane czytniki: " +
                (czytniki.Count > 0 ? string.Join("; ", czytniki.Select(c => "ID " + c.Id + " @ " + c.Adres)) : "brak - zostana wyszukane") + "; pliki: " + u.FolderPlikow + ")");
            string plikPrzywrocono = Path.Combine(Wer.Folder, Powrot.PlikPrzywrocono);
            if (File.Exists(plikPrzywrocono))
            {
                string[] w = (File.ReadAllText(plikPrzywrocono).Trim() + ";").Split(';');
                try { File.Delete(plikPrzywrocono); } catch { }
                try { File.Delete(plikPoAktualizacji); } catch { }
                Dziennik.Log("Start po powrocie: wersja " + w[0] + " nie uruchomila sie, dziala wersja " + Wer.Wersja);
                Dymek("Nowa wersja " + w[0] + " nie uruchomiła się – przywrócono wersję " + Wer.Wersja + ".", ToolTipIcon.Warning);
            }
            else if (File.Exists(plikPoAktualizacji))
            {
                string poprz = File.ReadAllText(plikPoAktualizacji).Trim();
                try { File.Delete(plikPoAktualizacji); } catch { }
                Dymek("Program zaktualizowany: wersja " + poprz + " -> " + Wer.Wersja + ".", ToolTipIcon.Info);
            }
        }

        // ---------- pomocnicze ----------
        static Icon Kropka(Color kolor)
        {
            var bmp = new Bitmap(16, 16);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var b = new SolidBrush(kolor)) g.FillEllipse(b, 1, 1, 14, 14);
                using (var p = new Pen(Color.FromArgb(90, 0, 0, 0))) g.DrawEllipse(p, 1, 1, 14, 14);
            }
            return Icon.FromHandle(bmp.GetHicon());
        }
        void Dymek(string tekst, ToolTipIcon typ) { ikona.ShowBalloonTip(8000, Program.Tytul, tekst, typ); }
        void Stan(string tekst, Icon i)
        {
            string t = "Czytnik odbić - " + tekst;
            ikona.Text = t.Length > 63 ? t.Substring(0, 63) : t;
            ikona.Icon = i;
        }
        void Bezpiecznie(Action a)
        {
            if (zajety) { Dymek("Trwa inna operacja, spróbuj za chwilę.", ToolTipIcon.Info); return; }
            zajety = true;
            try { a(); }
            catch (Exception e) { Dziennik.Log("Blad: " + e.Message); Program.Okno("Wystąpił błąd:\n" + e.Message, MessageBoxIcon.Error); }
            finally { zajety = false; }
        }
        void Zakoncz()
        {
            timer.Stop();
            ikona.Visible = false;
            ikona.Dispose();          // bez ukrytego okna ikony straznik nie wstrzymuje zamykania Windows
            ExitThread();
        }

        void OdswiezMenu()
        {
            foreach (var p in pozycjeCzytnikow) menu.Items.Remove(p);
            pozycjeCzytnikow.Clear();
            int idx = 1;
            if (czytniki.Count == 0)
            {
                var x = new ToolStripMenuItem("Nie znaleziono jeszcze czytników") { Enabled = false };
                menu.Items.Insert(idx, x); pozycjeCzytnikow.Add(x);
                return;
            }
            foreach (var cz in czytniki)
            {
                var x = new ToolStripMenuItem("[" + (cz.Ok ? "OK" : "BRAK") + "] " + cz.Nazwa + " - " + cz.Info) { Enabled = false };
                menu.Items.Insert(idx++, x); pozycjeCzytnikow.Add(x);
            }
        }

        // ---------- wyszukiwanie i laczenie ----------
        WynikWykrywania Wyszukaj(bool wymus)
        {
            if (!wymus && ostatnieSzukanie.HasValue && (DateTime.Now - ostatnieSzukanie.Value).TotalMinutes < 4) return null;
            ostatnieSzukanie = DateTime.Now;
            var w = Sdk.Wykryj(czytniki, u.AdresyDodatk, true);
            foreach (var cz in w.Nowe) Dymek("Wykryto czytnik ID " + cz.Id + " pod adresem " + cz.Adres + ".", ToolTipIcon.Info);
            foreach (var ip in w.Konflikty)
            {
                if (!zgloszoneKonflikty.Add(ip)) continue;
                string t = "Kilka czytników ma ten sam adres " + ip + " (ID: " + string.Join(", ", w.Znalezione.Where(z => z.Ip == ip).Select(z => z.Id)) + "). Prawdopodobnie po zaniku prądu wróciły do ustawień fabrycznych.";
                if (!w.DoPrzywrocenia.Any(x => x.Item2.Ip == ip)) t += " Zmień adres: Serwis → Zmień adres IP czytnika.";
                Dziennik.Log("UWAGA: " + t); Dymek(t, ToolTipIcon.Error);
            }
            foreach (var x in w.DoPrzywrocenia) PrzywrocAdres(x.Item1, x.Item2);
            return w;
        }

        // Czytnik wrocil do adresu fabrycznego - ustawiamy mu z powrotem adres z rejestru
        void PrzywrocAdres(Czytnik cz, Znaleziony z)
        {
            DateTime ost;
            if (probyPrzywrocenia.TryGetValue(cz.Id, out ost) && (DateTime.Now - ost).TotalMinutes < 15) return;
            probyPrzywrocenia[cz.Id] = DateTime.Now;
            var siec = SiecCzytnika.SiecDla(cz.Adres);
            Dziennik.Log(cz.Nazwa + " (ID " + cz.Id + "): przywracam adres " + cz.Adres + " (jest " + z.Ip + ", przez " + (z.AdrUdp != 0 ? "UDP" : "TCP") + ")");
            string wynik;
            try { wynik = SiecCzytnika.ZmienAdres(z, cz.Adres, siec != null ? siec.Maska : null, siec != null && siec.Brama.Length > 0 ? siec.Brama : null, t => { }); }
            catch (Exception e) { wynik = e.Message; }
            if (wynik.Length == 0)
            {
                Dziennik.Log(cz.Nazwa + ": przywrocono adres " + cz.Adres);
                Dymek(cz.Nazwa + ": czytnik wrócił do ustawień fabrycznych (" + z.Ip + ") - przywrócono jego adres " + cz.Adres + ".", ToolTipIcon.Info);
            }
            else
            {
                Dziennik.Log("UWAGA: " + cz.Nazwa + ": nie udalo sie przywrocic adresu " + cz.Adres + ": " + wynik);
                Dymek(cz.Nazwa + ": czytnik ma adres fabryczny " + z.Ip + " i nie udało się przywrócić adresu " + cz.Adres + ".\nZgłoś informatykowi.", ToolTipIcon.Error);
            }
        }

        void ZmienAdresRecznie()
        {
            if (zajety) { Dymek("Trwa inna operacja, spróbuj za chwilę.", ToolTipIcon.Info); return; }
            zajety = true;
            try
            {
                using (var o = new OknoAdresu(czytniki, u)) o.ShowDialog();
                Rejestr.Zapisz(czytniki);
                ostatnieSzukanie = null;
            }
            finally { zajety = false; }
            Kontrola(false, false);
            OdswiezMenu();
        }

        void OznaczPolaczony(Czytnik cz, Polaczenie c)
        {
            if (cz.Adres != c.Ip)
            {
                if (cz.Adres.Length > 0) Dymek(cz.Nazwa + ": czytnik zmienił adres na " + c.Ip + ".", ToolTipIcon.Warning);
                Dziennik.Log(cz.Nazwa + " (ID " + c.Id + "): polaczono pod adresem " + c.Ip);
                cz.Adres = c.Ip;
                Rejestr.Zapisz(czytniki);
            }
            if (cz.BrakOd.HasValue) Dziennik.Log(cz.Nazwa + ": polaczenie przywrocone");
            cz.Ok = true; cz.BrakOd = null; cz.Zgloszono = "";
            cz.Info = "ID " + c.Id + ", " + c.Ip;
        }

        Dictionary<uint, Polaczenie> PolaczWszystkie()
        {
            var pol = new Dictionary<uint, Polaczenie>();
            bool okresowo = !ostatnieSzukanie.HasValue || (DateTime.Now - ostatnieSzukanie.Value).TotalMinutes >= u.SzukajMin;
            if (czytniki.Count == 0 || okresowo) Wyszukaj(true);

            foreach (var cz in czytniki)
            {
                var c = Sdk.Polacz(cz.Adres, cz.Id);
                if (c != null) { pol[cz.Id] = c; OznaczPolaczony(cz, c); }
            }
            var brakujace = czytniki.Where(cz => !pol.ContainsKey(cz.Id)).ToList();
            if (brakujace.Count > 0)
            {
                var w = Wyszukaj(false);
                if (w != null)
                    foreach (var cz in brakujace)
                    {
                        var c = Sdk.Polacz(cz.Adres, cz.Id);
                        if (c != null) { pol[cz.Id] = c; OznaczPolaczony(cz, c); continue; }
                        var z = w.Znalezione.FirstOrDefault(x => x.Id == cz.Id);
                        if (z != null)
                        {
                            cz.Info = "odpowiada pod " + z.Ip + ", brak połączenia";
                            if (cz.Zgloszono != z.Ip)
                            {
                                Dziennik.Log("UWAGA: " + cz.Nazwa + " (ID " + cz.Id + ") odpowiada pod adresem " + z.Ip + ", ale nie mozna sie polaczyc (prawdopodobnie inna siec)");
                                Dymek(cz.Nazwa + ": czytnik jest pod adresem " + z.Ip + ", ale komputer nie może się z nim połączyć.\nPrawdopodobnie stracił ustawienia sieci.", ToolTipIcon.Error);
                                cz.Zgloszono = z.Ip;
                            }
                        }
                        else cz.Info = "nie znaleziono w sieci";
                    }
                foreach (var cz in czytniki)   // nowo wykryte w tym wyszukiwaniu
                {
                    if (pol.ContainsKey(cz.Id) || brakujace.Contains(cz)) continue;
                    var c = Sdk.Polacz(cz.Adres, cz.Id);
                    if (c != null) { pol[cz.Id] = c; OznaczPolaczony(cz, c); }
                }
            }
            foreach (var cz in czytniki)
            {
                if (pol.ContainsKey(cz.Id)) continue;
                cz.Ok = false;
                if (!cz.BrakOd.HasValue) { cz.BrakOd = DateTime.Now; Dziennik.Log(cz.Nazwa + " (ID " + cz.Id + "): brak polaczenia"); }
                if (cz.Info.StartsWith("ID ") || cz.Info == "jeszcze nie sprawdzany") cz.Info = "brak połączenia";
                if (cz.Zgloszono.Length == 0 && (DateTime.Now - cz.BrakOd.Value).TotalMinutes >= 15)
                {
                    Dymek(cz.Nazwa + ": brak połączenia z czytnikiem od 15 minut.\nSprawdź, czy czytnik jest włączony.", ToolTipIcon.Error);
                    cz.Zgloszono = "brak";
                }
            }
            return pol;
        }
        static void RozlaczWszystkie(Dictionary<uint, Polaczenie> pol) { if (pol != null) foreach (var c in pol.Values) Sdk.Rozlacz(c); }

        // ---------- zegar czytnika ----------
        void OcenCzas()
        {
            czas = ZaufanyCzas.Sprawdz();
            if (!czas.PcWiarygodny && zgloszonyProblemZegara != czas.Problem)
            {
                Dziennik.Log("UWAGA: " + czas.Problem + (czas.Wzorzec.HasValue ? " (czytniki ustawiam wg czasu z internetu)" : " - nie zmieniam zegarow czytnikow i nie pobieram automatycznie"));
                Dymek("Data lub godzina na komputerze jest nieprawidłowa:\n" + czas.Problem + ".\nCzytnik zapisuje odbicia według własnego zegara - ten nie zostanie zmieniony.", ToolTipIcon.Warning);
                zgloszonyProblemZegara = czas.Problem;
            }
            else if (czas.PcWiarygodny && zgloszonyProblemZegara.Length > 0)
            {
                Dziennik.Log("Zegar komputera znow prawidlowy");
                zgloszonyProblemZegara = "";
            }
        }

        void SprawdzZegar(Czytnik cz, Polaczenie c)
        {
            if (!czas.Wzorzec.HasValue) return;           // nie wiemy, ktora jest godzina - nie ruszamy czytnika
            var z = Sdk.Zegar(c);
            if (!z.HasValue) return;
            DateTime czytnik = z.Value, teraz = czas.Teraz;   // czas internetowy albo zweryfikowany zegar PC
            double roznica = (teraz - czytnik).TotalSeconds;
            if (czytnik.Year >= 2020 && Math.Abs(roznica) <= 120) return;
            string powod = "zly zegar";
            if (czytnik.Year >= 2020)
            {
                double godz = Math.Abs(roznica) / 3600;
                if (godz >= 0.98 && Math.Abs(godz - Math.Round(godz)) < 0.02)
                {
                    // pelne godziny: zmiana czasu letni/zimowy (poprawiamy) albo zle CzasUTC (nie ruszamy)
                    double zmiana = (TimeZoneInfo.Local.GetUtcOffset(teraz) - TimeZoneInfo.Local.GetUtcOffset(teraz.AddDays(-14))).TotalSeconds;
                    if (u.CzasUTC || zmiana == 0 || Math.Abs(roznica - zmiana) > 120)
                    {
                        if (!cz.OstrzezonoGodziny)
                        {
                            Dziennik.Log(string.Format("UWAGA: {0}: zegar rozni sie o pelne godziny ({1:N0} h), a nie bylo zmiany czasu - sprawdz CzasUTC. Nie poprawiam.", cz.Nazwa, roznica / 3600));
                            cz.OstrzezonoGodziny = true;
                        }
                        return;
                    }
                    powod = zmiana > 0 ? "zmiana na czas letni" : "zmiana na czas zimowy";
                }
                // OCHRONA: czytnika z sensowna data nie cofamy o wiecej niz 15 minut (poza zmiana czasu)
                if (roznica < -900 && !powod.StartsWith("zmiana"))
                {
                    if (!cz.OstrzezonoWstecz)
                    {
                        Dziennik.Log(string.Format("UWAGA: {0}: zegar czytnika ({1:yyyy-MM-dd HH:mm}) jest PRZED wzorcem ({2:yyyy-MM-dd HH:mm}, zrodlo: {3}). Nie cofam zegara czytnika - sprawdz recznie.", cz.Nazwa, czytnik, teraz, czas.Zrodlo));
                        cz.OstrzezonoWstecz = true;
                    }
                    return;
                }
            }
            cz.OstrzezonoWstecz = false;
            int r = Sdk.UstawZegar(c, czas.Teraz);
            if (r == 0)
            {
                Dziennik.Log(string.Format("{0}: poprawiono zegar ({1}, wzorzec: {4}): bylo {2:yyyy-MM-dd HH:mm:ss}, jest {3:yyyy-MM-dd HH:mm:ss}", cz.Nazwa, powod, czytnik, teraz, czas.Zrodlo));
                if (powod.StartsWith("zmiana")) Dymek(cz.Nazwa + ": przestawiono zegar (" + powod + ").", ToolTipIcon.Info);
                else if (czytnik.Year < 2020) Dymek(cz.Nazwa + ": poprawiono datę czytnika (była " + czytnik.ToString("dd.MM.yyyy HH:mm") + ").", ToolTipIcon.Warning);
            }
            else Dziennik.Log(cz.Nazwa + ": nie udalo sie ustawic zegara (kod " + r + ")");
        }

        // ---------- pobieranie ----------
        List<Wiersz> ZbierzWiersze(Dictionary<uint, Polaczenie> pol, DateTime od, DateTime d)
        {
            var w = new List<Wiersz>();
            foreach (var cz in czytniki)
            {
                Polaczenie c;
                if (pol.TryGetValue(cz.Id, out c)) w.AddRange(Sdk.Wiersze(c, cz.Nr, Sdk.CzytajRekordy(c, od, d)));
            }
            return w;
        }

        DateTime? OstatniDzien()
        {
            try
            {
                DateTime d;
                if (File.Exists(plikStanu) && DateTime.TryParseExact(File.ReadAllText(plikStanu).Trim(), "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out d)) return d;
            }
            catch { }
            return null;
        }

        void PobierzZalegle(Dictionary<uint, Polaczenie> pol)
        {
            if ((DateTime.Now - start).TotalMinutes < u.OpoznienieMin || czytniki.Count == 0) return;
            if (!czas.Wzorzec.HasValue) return;           // data komputera niepewna - czekamy
            var wczoraj = czas.Teraz.Date.AddDays(-1);
            var ostatni = OstatniDzien() ?? wczoraj.AddDays(-1);
            if (ostatni < wczoraj.AddDays(-31)) ostatni = wczoraj.AddDays(-31);
            for (var dzien = ostatni.AddDays(1); dzien <= wczoraj; dzien = dzien.AddDays(1))
            {
                var brak = czytniki.Where(cz => !pol.ContainsKey(cz.Id)).ToList();
                if (brak.Count > 0)
                {
                    string klucz = dzien.ToString("yyyy-MM-dd");
                    if (!pierwszaProba.ContainsKey(klucz))
                    {
                        pierwszaProba[klucz] = DateTime.Now;
                        Dziennik.Log(klucz + ": czekam na czytniki: " + string.Join(", ", brak.Select(x => x.Nazwa)));
                    }
                    if ((DateTime.Now - pierwszaProba[klucz]).TotalHours < u.CzekajGodz || pol.Count == 0) return;
                }
                var wiersze = ZbierzWiersze(pol, dzien, dzien);
                if (dzien == wczoraj) zdarzenWczoraj = wiersze.Count;
                if (wiersze.Count > 0)
                {
                    string plik = Sdk.ZapiszPlik(wiersze, Sdk.NazwaPliku(dzien, dzien), u.FolderPlikow);
                    Dziennik.Log("Pobrano " + dzien.ToString("yyyy-MM-dd") + ": " + wiersze.Count + " zdarzen -> " + plik);
                }
                else Dziennik.Log(dzien.ToString("yyyy-MM-dd") + ": brak zdarzen, plik nie utworzony");
                if (brak.Count > 0)
                {
                    string nazwy = string.Join(", ", brak.Select(x => x.Nazwa));
                    Dziennik.Log("UWAGA: " + dzien.ToString("yyyy-MM-dd") + " zapisano BEZ danych z: " + nazwy);
                    Dymek("Plik z " + dzien.ToString("dd.MM") + " zapisano bez danych z: " + nazwy + ".\nPo naprawie pobierz ten dzień ręcznie.", ToolTipIcon.Warning);
                }
                File.WriteAllText(plikStanu, dzien.ToString("yyyy-MM-dd"));
                raportPoPobraniu = true;
            }
        }

        // ---------- kontrola ----------
        void Kontrola(bool recznie, bool szukaj)
        {
            if (zajety) return;
            zajety = true;
            Dictionary<uint, Polaczenie> pol = null;
            try
            {
                if (szukaj) Wyszukaj(true);
                OcenCzas();
                pol = PolaczWszystkie();
                foreach (var cz in czytniki) { Polaczenie c; if (pol.TryGetValue(cz.Id, out c)) SprawdzZegar(cz, c); }
                PobierzZalegle(pol);

                int ok = czytniki.Count(c => c.Ok), wsz = czytniki.Count;
                if (wsz == 0) Stan("nie znaleziono czytników", ikCzer);
                else if (ok == wsz) Stan(string.Format("działa {0}/{1} ({2:HH:mm})", ok, wsz, DateTime.Now), ikZiel);
                else if (ok == 0) Stan("brak połączenia z czytnikami", ikCzer);
                else Stan("brak: " + string.Join(", ", czytniki.Where(c => !c.Ok).Select(c => c.Nazwa)), ikPom);
                if (!czas.PcWiarygodny) Stan("zła data komputera! " + (ok == wsz && wsz > 0 ? "czytniki OK" : ""), ikPom);

                // raport: po starcie, co 4 godziny i przy zmianie stanu
                string sygnatura = StanRaportu().Item1 + "|" + string.Join(",", czytniki.Where(c => !c.Ok && c.BrakOd.HasValue && (DateTime.Now - c.BrakOd.Value).TotalMinutes >= 15).Select(c => c.Id));
                if (!ostatniRaport.HasValue || (DateTime.Now - ostatniRaport.Value).TotalHours >= 4 || sygnatura != ostatniStanRaportu || raportPoPobraniu)
                {
                    ostatniStanRaportu = sygnatura;
                    WyslijRaport(raportPoPobraniu ? "pobrano" : !ostatniRaport.HasValue ? "start" : "kontrola", false);
                    raportPoPobraniu = false;
                }

                if (recznie)
                {
                    var sb = new StringBuilder();
                    if (u.Lokalizacja.Length > 0) sb.AppendLine("Lokalizacja: " + u.Lokalizacja).AppendLine();
                    if (wsz == 0) sb.AppendLine("Nie znaleziono żadnego czytnika.").AppendLine("Sprawdzono sieć lokalną (UDP) i adresy: " + string.Join(", ", u.AdresyDodatk));
                    foreach (var cz in czytniki)
                    {
                        sb.AppendLine(cz.Nazwa + " (ID " + cz.Id + "):");
                        Polaczenie c;
                        if (pol.TryGetValue(cz.Id, out c))
                        {
                            var z = Sdk.Zegar(c);
                            sb.AppendLine("   działa - adres " + c.Ip + ":" + u.Port);
                            sb.AppendLine("   zegar czytnika: " + (z.HasValue ? z.Value.ToString("dd.MM.yyyy HH:mm:ss") : "?"));
                        }
                        else sb.AppendLine("   BRAK - " + cz.Info + " (ostatni adres: " + cz.Adres + ")");
                    }
                    Program.Okno(sb.ToString(), wsz > 0 && ok == wsz ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                }
            }
            catch (Exception e)
            {
                Dziennik.Log("Blad: " + e.Message);
                Stan("błąd - zobacz dziennik", ikCzer);
                Dymek("Wystąpił błąd: " + e.Message, ToolTipIcon.Error);
            }
            finally { RozlaczWszystkie(pol); zajety = false; }
        }

        void Tik()
        {
            timer.Interval = 60000;
            if (!zajety) SprawdzAktualizacje(false);
            string wczoraj = DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd");
            var ost = OstatniDzien();
            bool zalegle = !ost.HasValue || ost.Value.ToString("yyyy-MM-dd") != wczoraj;
            if (!nastepnaKontrola.HasValue || DateTime.Now >= nastepnaKontrola.Value)
            {
                nastepnaKontrola = DateTime.Now.AddMinutes(u.KontrolaMin);
                Kontrola(false, false);
                if (Program.PoAktualizacji && !potwierdzonoStart)
                {
                    // straznik starej wersji czeka na to potwierdzenie (Powrot.Pilnuj)
                    potwierdzonoStart = true;
                    try { Powrot.Potwierdz(Wer.Folder); } catch (Exception e) { Dziennik.Log("Nie moge zapisac potwierdzenia startu: " + e.Message); }
                }
            }
            else if (zalegle && (DateTime.Now - start).TotalMinutes >= u.OpoznienieMin && !pierwszaProba.ContainsKey(wczoraj))
                Kontrola(false, false);
        }

        // ---------- raporty do arkusza monitoringu ----------
        Tuple<string, string> StanRaportu()
        {
            var problemy = new List<string>();
            if (czytniki.Count == 0) problemy.Add("nie znaleziono czytników");
            foreach (var c in czytniki.Where(c => !c.Ok && c.BrakOd.HasValue && (DateTime.Now - c.BrakOd.Value).TotalMinutes >= 15))
                problemy.Add("brak połączenia z: " + c.Nazwa + " (od " + c.BrakOd.Value.ToString("dd.MM HH:mm") + ")");
            if (!czas.PcWiarygodny) problemy.Add(czas.Problem);
            var zablokowana = Powrot.Zablokowana(Wer.Folder);
            if (zablokowana != null && zablokowana > Version.Parse(Wer.Wersja)) problemy.Add("aktualizacja do " + zablokowana + " nie powiodła się – działa " + Wer.Wersja);
            var ost = OstatniDzien();
            var wczoraj = (czas.Wzorzec.HasValue ? czas.Teraz : DateTime.Now).Date.AddDays(-1);
            if ((DateTime.Now - start).TotalMinutes > u.OpoznienieMin + 15 && (!ost.HasValue || ost.Value < wczoraj))
                problemy.Add("nie pobrano odbić za " + (ost.HasValue ? ost.Value.AddDays(1).ToString("dd.MM") : "wczoraj") + (ost.HasValue && ost.Value.AddDays(1) < wczoraj ? " - " + wczoraj.ToString("dd.MM") : ""));
            return Tuple.Create(problemy.Count == 0 ? "OK" : "PROBLEM", string.Join("; ", problemy));
        }

        void WyslijRaport(string powod, bool recznie)
        {
            string adres = (u.AdresRaportow ?? "").Trim();
            if (adres.Length == 0 || adres.Equals("brak", StringComparison.OrdinalIgnoreCase))
            {
                if (recznie) Program.Okno("Wysyłanie raportów jest wyłączone w ustawieniach.", MessageBoxIcon.Warning);
                return;
            }
            ostatniRaport = DateTime.Now;
            var st = StanRaportu();
            var ost = OstatniDzien();
            string json = Raporty.Zbuduj(u, czytniki, st.Item1, st.Item2, ost.HasValue ? ost.Value.ToString("yyyy-MM-dd") : "", zdarzenWczoraj, powod);
            var ui = SynchronizationContext.Current;
            Raporty.Wyslij(adres, json, (ok, wynik) =>
            {
                if (ok)
                {
                    if (bladRaportuZgloszony) Dziennik.Log("Raport wyslany ponownie poprawnie");
                    bladRaportuZgloszony = false;
                }
                else if (!bladRaportuZgloszony || recznie)
                {
                    Dziennik.Log("Nie udalo sie wyslac raportu: " + wynik);
                    bladRaportuZgloszony = true;
                }
                if (recznie && ui != null)
                    ui.Post(_ => Program.Okno(ok ? "Raport wysłany do arkusza monitoringu.\nStan: " + st.Item1 + (st.Item2.Length > 0 ? " - " + st.Item2 : "")
                                                 : "Nie udało się wysłać raportu:\n" + wynik, ok ? MessageBoxIcon.Information : MessageBoxIcon.Warning), null);
            });
        }

        // ---------- pobieranie reczne ----------
        void PobierzRecznie()
        {
            if (zajety) { Dymek("Trwa inna operacja, spróbuj za chwilę.", ToolTipIcon.Info); return; }
            DateTime od, d;
            using (var z = new OknoZakresu("Pobieranie odbić", "Pobierz"))
            {
                if (z.ShowDialog() != DialogResult.OK) return;
                od = z.Od; d = z.Do;
            }
            zajety = true;
            Dictionary<uint, Polaczenie> pol = null;
            try
            {
                pol = PolaczWszystkie();
                if (pol.Count == 0) { Program.Okno("Nie mogę połączyć się z żadnym czytnikiem.", MessageBoxIcon.Error); return; }
                OcenCzas();
                foreach (var cz in czytniki) { Polaczenie c; if (pol.TryGetValue(cz.Id, out c)) SprawdzZegar(cz, c); }
                var wiersze = ZbierzWiersze(pol, od, d);
                var brak = czytniki.Where(cz => !pol.ContainsKey(cz.Id)).Select(cz => cz.Nazwa).ToList();
                if (wiersze.Count == 0) { Program.Okno("W wybranym okresie czytniki nie mają żadnych zapisów.", MessageBoxIcon.Warning); return; }
                string plik = Sdk.ZapiszPlik(wiersze, Sdk.NazwaPliku(od, d), u.FolderPlikow);
                Dziennik.Log("Pobrano recznie " + od.ToString("yyyy-MM-dd") + " - " + d.ToString("yyyy-MM-dd") + ": " + wiersze.Count + " zdarzen -> " + plik);
                string msg = "Gotowe. Zapisano " + wiersze.Count + " zdarzeń do pliku:\n" + plik;
                if (brak.Count > 0) Program.Okno(msg + "\n\nUWAGA: brak danych z: " + string.Join(", ", brak), MessageBoxIcon.Warning);
                else Program.Okno(msg);
            }
            catch (Exception e) { Dziennik.Log("Blad pobierania recznego: " + e.Message); Program.Okno("Wystąpił błąd: " + e.Message, MessageBoxIcon.Error); }
            finally { RozlaczWszystkie(pol); zajety = false; }
        }

        // ---------- instrukcja ----------
        void OtworzInstrukcje()
        {
            string plik = Path.Combine(Wer.Folder, Aktualizacja.PlikInstrukcji);
            try
            {
                if (File.Exists(plik)) Process.Start(new ProcessStartInfo(plik) { UseShellExecute = true });
                else Process.Start(new ProcessStartInfo("https://github.com/raczkap-code/czytnik-odbic/blob/main/Instrukcja.pdf") { UseShellExecute = true });
            }
            catch (Exception e) { Program.Okno("Nie mogę otworzyć instrukcji:\n" + e.Message, MessageBoxIcon.Warning); }
        }

        // ---------- ustawienia ----------
        void ZmienUstawienia()
        {
            if (zajety) { Dymek("Trwa inna operacja, spróbuj za chwilę.", ToolTipIcon.Info); return; }
            zajety = true;
            try
            {
                using (var o = new OknoUstawien(u, ""))
                    if (o.ShowDialog() != DialogResult.OK) return;
                u = Ustawienia.Wczytaj(); Sdk.U = u;
                var nowe = Rejestr.Wczytaj(u);
                czytniki.Clear(); czytniki.AddRange(nowe);
                mLok.Text = u.Lokalizacja; mLok.Visible = u.Lokalizacja.Length > 0;
                ostatnieSzukanie = DateTime.Now;
            }
            catch (Exception e) { Dziennik.Log("Blad ustawien: " + e.Message); Program.Okno("Wystąpił błąd: " + e.Message, MessageBoxIcon.Error); return; }
            finally { zajety = false; }
            Kontrola(true, false);
        }

        void ZapomnijCzytniki()
        {
            if (zajety) { Dymek("Trwa inna operacja, spróbuj za chwilę.", ToolTipIcon.Info); return; }
            if (MessageBox.Show("Program zapomni zapamiętane czytniki i wyszuka je w sieci od nowa.\nUżyj tego np. po wymianie lub usunięciu czytnika.\n\nKontynuować?", Program.Tytul, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            czytniki.Clear();
            Rejestr.Zapisz(czytniki);
            Dziennik.Log("Lista czytnikow wyczyszczona przez uzytkownika - wyszukiwanie od nowa");
            Kontrola(true, true);
        }

        // ---------- aktualizacje ----------
        void SprawdzAktualizacje(bool recznie)
        {
            string zr = (u.ZrodloAktualizacji ?? "").Trim();
            if (zr.Length == 0 || zr.Equals("brak", StringComparison.OrdinalIgnoreCase))
            {
                if (recznie) Program.Okno("Automatyczne aktualizacje są wyłączone (brak źródła w ustawieniach).", MessageBoxIcon.Warning);
                return;
            }
            if (!recznie)
            {
                if (ostatniaAktualizacja.HasValue && (DateTime.Now - ostatniaAktualizacja.Value).TotalHours < 12) return;
                if ((DateTime.Now - start).TotalMinutes < 2) return;
            }
            ostatniaAktualizacja = DateTime.Now;
            try
            {
                string zip = Aktualizacja.Szukaj(u);
                if (zip != null) { Dziennik.Log("Znaleziono aktualizacje: " + zip); Aktualizuj(zip, recznie); }
                else
                {
                    Dziennik.Log("Sprawdzanie aktualizacji: wersja " + Wer.Wersja + " jest najnowsza");
                    var zablokowana = Powrot.Zablokowana(Wer.Folder);
                    if (recznie && zablokowana != null && zablokowana > Version.Parse(Wer.Wersja))
                        Program.Okno("Masz wersję " + Wer.Wersja + ". Wersja " + zablokowana + " jest pomijana, bo nie uruchomiła się na tym komputerze.\nMożna ją zainstalować przez „Aktualizuj z pliku…”.", MessageBoxIcon.Warning);
                    else if (recznie) Program.Okno("Masz najnowszą wersję programu (" + Wer.Wersja + ").");
                }
            }
            catch (Exception e)
            {
                Dziennik.Log("Sprawdzanie aktualizacji: " + e.Message);
                if (recznie) Program.Okno("Nie udało się sprawdzić aktualizacji:\n" + e.Message, MessageBoxIcon.Error);
            }
        }

        void AktualizujZPliku()
        {
            using (var d = new OpenFileDialog { Title = "Wskaż paczkę z nową wersją programu", Filter = "Paczka programu (Czytnik-odbic-v*.zip)|Czytnik-odbic-v*.zip|Pliki zip|*.zip" })
                if (d.ShowDialog() == DialogResult.OK) Aktualizuj(d.FileName, true);
        }

        void Aktualizuj(string zip, bool recznie)
        {
            if (zajety) { if (recznie) Dymek("Trwa inna operacja, spróbuj za chwilę.", ToolTipIcon.Info); return; }
            zajety = true;
            try
            {
                Version wersja;
                string tmp = Aktualizacja.Rozpakuj(zip, out wersja);
                if (wersja <= Version.Parse(Wer.Wersja))
                {
                    if (!recznie || MessageBox.Show("Paczka zawiera wersję " + wersja + ", a działa wersja " + Wer.Wersja + ".\nZainstalować mimo to?", Program.Tytul, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    { try { Directory.Delete(tmp, true); } catch { } return; }
                }
                if (!recznie && wersja.Equals(Powrot.Zablokowana(Wer.Folder)))
                {
                    Dziennik.Log("Pomijam paczke " + zip + ": wersja " + wersja + " jest zablokowana (nie uruchomila sie na tym komputerze)");
                    try { Directory.Delete(tmp, true); } catch { }
                    return;
                }
                Aktualizacja.Zainstaluj(tmp);
                File.WriteAllText(plikPoAktualizacji, Wer.Wersja);
                try { File.Delete(Path.Combine(Wer.Folder, Powrot.PlikOk)); } catch { }
                Dziennik.Log("Aktualizacja z wersji " + Wer.Wersja + " do " + wersja + " (" + zip + ") - ponowne uruchomienie");
                var nowy = Program.UruchomPonownie();
                var stara = Version.Parse(Wer.Wersja);
                string exe = Program.ExePath;
                Program.Straznik = () => Powrot.Pilnuj(exe, wersja, stara, nowy);
                Zakoncz();
            }
            catch (Exception e)
            {
                Dziennik.Log("Blad aktualizacji: " + e.Message);
                if (recznie) Program.Okno("Nie udało się zaktualizować:\n" + e.Message, MessageBoxIcon.Error);
                else Dymek("Nie udało się zaktualizować programu: " + e.Message, ToolTipIcon.Warning);
            }
            finally { zajety = false; }
        }
    }
}
