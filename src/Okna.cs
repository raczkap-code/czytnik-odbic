// Okna.cs - okna programu: ustawienia, wybor zakresu dni, diagnostyka.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace CzytnikOdbic
{
    // ---------------- Okno ustawien ----------------
    class OknoUstawien : Form
    {
        readonly Ustawienia u;
        TextBox tLok, tFol, tIp;
        ListView lv;

        public OknoUstawien(Ustawienia ust, string naglowek)
        {
            u = ust;
            Text = "Ustawienia - Czytnik odbić v" + Wer.Wersja;
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false; TopMost = true;
            Font = new Font("Segoe UI", 10);
            int y = 12;
            if (!string.IsNullOrEmpty(naglowek))
            {
                Controls.Add(new Label { Text = naglowek, Location = new Point(16, y), Size = new Size(600, 40), Font = new Font("Segoe UI", 10, FontStyle.Bold) });
                y += 44;
            }

            Controls.Add(new Label { Text = "Nazwa przedszkola:", Location = new Point(16, y), AutoSize = true });
            tLok = new TextBox { Location = new Point(16, y + 22), Width = 590, Text = u.Skonfigurowane ? u.Lokalizacja : "" };
            Controls.Add(tLok); y += 58;

            Controls.Add(new Label { Text = "Folder na pliki z odbiciami:", Location = new Point(16, y), AutoSize = true });
            tFol = new TextBox { Location = new Point(16, y + 22), Width = 480, Text = u.FolderPlikow };
            Controls.Add(tFol);
            var bFol = new Button { Text = "Wybierz...", Location = new Point(506, y + 20), Size = new Size(100, 28) };
            bFol.Click += (s, e) =>
            {
                using (var d = new FolderBrowserDialog { Description = "Wybierz folder na pliki z odbiciami", ShowNewFolderButton = true })
                {
                    if (Directory.Exists(tFol.Text)) d.SelectedPath = tFol.Text;
                    if (d.ShowDialog(this) == DialogResult.OK) tFol.Text = d.SelectedPath;
                }
            };
            Controls.Add(bFol); y += 64;

            var g = new GroupBox { Text = "Czytniki", Location = new Point(16, y), Size = new Size(590, 300) };
            Controls.Add(g);
            lv = new ListView { View = View.Details, FullRowSelect = true, GridLines = true, LabelEdit = true, HideSelection = false, Location = new Point(12, 24), Size = new Size(566, 150) };
            lv.Columns.Add("Nazwa (kliknij 2x, aby zmienić)", 230);
            lv.Columns.Add("ID czytnika", 110);
            lv.Columns.Add("Adres IP", 110);
            lv.Columns.Add("Stan", 110);
            lv.DoubleClick += (s, e) => { if (lv.SelectedItems.Count > 0) lv.SelectedItems[0].BeginEdit(); };
            g.Controls.Add(lv);
            foreach (var cz in Rejestr.Wczytaj(u)) DodajWiersz(cz.Id, cz.Adres, cz.Nazwa, "zapamiętany");

            g.Controls.Add(new Label { Text = "Adres IP czytnika:", Location = new Point(12, 186), AutoSize = true });
            tIp = new TextBox { Location = new Point(140, 183), Width = 150, Text = "192.168.1.180" };
            g.Controls.Add(tIp);
            var bSpr = new Button { Text = "Sprawdź i dodaj", Location = new Point(300, 181), Size = new Size(150, 28) };
            bSpr.Click += (s, e) => SprawdzAdres();
            g.Controls.Add(bSpr);
            var bSzukaj = new Button { Text = "Wyszukaj czytniki automatycznie", Location = new Point(12, 222), Size = new Size(260, 30) };
            bSzukaj.Click += (s, e) => Wyszukaj();
            g.Controls.Add(bSzukaj);
            var bUsun = new Button { Text = "Usuń zaznaczony", Location = new Point(418, 222), Size = new Size(160, 30) };
            bUsun.Click += (s, e) => { foreach (ListViewItem it in lv.SelectedItems.Cast<ListViewItem>().ToList()) lv.Items.Remove(it); };
            g.Controls.Add(bUsun);
            g.Controls.Add(new Label { Text = "Czytniki można dodać ręcznie (adres + Sprawdź) albo wyszukać automatycznie. Program i tak co godzinę szuka nowych czytników w sieci.", Location = new Point(12, 260), Size = new Size(566, 36), ForeColor = Color.DimGray });
            y += 312;


            var bOk = new Button { Text = "Zapisz", Location = new Point(330, y), Size = new Size(130, 36) };
            bOk.Click += (s, e) => Zapisz();
            var bAn = new Button { Text = "Anuluj", Location = new Point(476, y), Size = new Size(130, 36), DialogResult = DialogResult.Cancel };
            Controls.Add(bOk); Controls.Add(bAn);
            AcceptButton = bOk; CancelButton = bAn;
            ClientSize = new Size(622, y + 50);
        }

        void DodajWiersz(uint id, string ip, string nazwa, string stan)
        {
            foreach (ListViewItem it in lv.Items)
                if (it.SubItems[1].Text == id.ToString()) { it.SubItems[2].Text = ip; it.SubItems[3].Text = stan; return; }
            var n = new ListViewItem(nazwa);
            n.SubItems.Add(id.ToString()); n.SubItems.Add(ip); n.SubItems.Add(stan);
            lv.Items.Add(n);
        }

        static bool PoprawnyIp(string ip)
        {
            System.Net.IPAddress a;
            return System.Net.IPAddress.TryParse(ip, out a) && ip.Count(ch => ch == '.') == 3;
        }

        void SprawdzAdres()
        {
            string ip = tIp.Text.Trim();
            if (!PoprawnyIp(ip)) { MessageBox.Show(this, "Wpisz poprawny adres IP, np. 192.168.1.180.", "Ustawienia", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            Cursor = Cursors.WaitCursor;
            Polaczenie c = null;
            try { c = Sdk.Polacz(ip, 0); } finally { Cursor = Cursors.Default; }
            if (c != null)
            {
                var zegar = Sdk.Zegar(c);
                Sdk.Rozlacz(c);
                DodajWiersz(c.Id, ip, "Czytnik " + (lv.Items.Count + 1), "sprawdzony - OK");
                MessageBox.Show(this, "Pod adresem " + ip + " jest czytnik.\n\nID czytnika: " + c.Id + "\nZegar czytnika: " + (zegar.HasValue ? zegar.Value.ToString("dd.MM.yyyy HH:mm:ss") : "?"), "Ustawienia", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
                MessageBox.Show(this, "Pod adresem " + ip + " (port " + u.Port + ") nie odpowiada żaden czytnik.\n\nSprawdź adres, kabel sieciowy i czy czytnik jest włączony.", "Ustawienia", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        void Wyszukaj()
        {
            Cursor = Cursors.WaitCursor;
            try
            {
                var tymczasowa = new List<Czytnik>();
                foreach (ListViewItem it in lv.Items) tymczasowa.Add(Rejestr.Nowy(tymczasowa, uint.Parse(it.SubItems[1].Text), it.SubItems[2].Text, it.Text, u));
                var dodatkowe = new[] { tIp.Text.Trim() }.Where(PoprawnyIp).Concat(u.AdresyDodatk).Distinct();
                var w = Sdk.Wykryj(tymczasowa, dodatkowe, false);
                foreach (var z in w.Znalezione)
                    DodajWiersz(z.Id, z.Ip, "Czytnik " + (lv.Items.Count + 1), z.PrzezTCP ? "znaleziony (TCP)" : "znaleziony (UDP)");
                string msg = w.Znalezione.Count > 0 ? "Znaleziono czytników: " + w.Znalezione.Count + "." : "Nie znaleziono żadnego czytnika.\nWpisz adres IP ręcznie i kliknij 'Sprawdź i dodaj'.";
                if (w.Konflikty.Count > 0) msg += "\n\nUWAGA: kilka czytników ma ten sam adres: " + string.Join(", ", w.Konflikty);
                MessageBox.Show(this, msg, "Ustawienia", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { MessageBox.Show(this, "Błąd wyszukiwania: " + ex.Message, "Ustawienia", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            finally { Cursor = Cursors.Default; }
        }

        void Zapisz()
        {
            if (tLok.Text.Trim().Length == 0) { MessageBox.Show(this, "Wpisz nazwę przedszkola.", "Ustawienia", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (tFol.Text.Trim().Length == 0) { MessageBox.Show(this, "Wybierz folder na pliki.", "Ustawienia", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            try { Directory.CreateDirectory(tFol.Text.Trim()); }
            catch (Exception ex) { MessageBox.Show(this, "Nie mogę utworzyć folderu:\n" + ex.Message, "Ustawienia", MessageBoxButtons.OK, MessageBoxIcon.Error); return; }

            Ustawienia.ZapiszKlucze(new Dictionary<string, string>
            {
                { "Lokalizacja", tLok.Text.Trim() },
                { "FolderPlikow", tFol.Text.Trim() },
            });
            var nowa = new List<Czytnik>();
            foreach (ListViewItem it in lv.Items)
            {
                uint id;
                if (uint.TryParse(it.SubItems[1].Text, out id) && id > 0) nowa.Add(Rejestr.Nowy(nowa, id, it.SubItems[2].Text, it.Text.Trim(), u));
            }
            Rejestr.Zapisz(nowa);
            Dziennik.Log("Zapisano ustawienia: " + tLok.Text.Trim() + "; folder " + tFol.Text.Trim() + "; czytniki: " + string.Join("; ", nowa.Select(c => c.Nazwa + " ID " + c.Id + " @ " + c.Adres)));
            DialogResult = DialogResult.OK;
        }
    }

    // ---------------- Okno wyboru dni ----------------
    class OknoZakresu : Form
    {
        public DateTime Od { get; private set; }
        public DateTime Do { get; private set; }
        public OknoZakresu(string tytul, string przycisk)
        {
            Text = tytul;
            StartPosition = FormStartPosition.CenterScreen; FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false; TopMost = true;
            Font = new Font("Segoe UI", 11);
            ClientSize = new Size(360, 220);
            Controls.Add(new Label { Text = "Od dnia:", Location = new Point(20, 22), AutoSize = true });
            var pOd = new DateTimePicker { Location = new Point(110, 18), Width = 230, MaxDate = DateTime.Today, Value = DateTime.Today };
            Controls.Add(pOd);
            Controls.Add(new Label { Text = "Do dnia:", Location = new Point(20, 62), AutoSize = true });
            var pDo = new DateTimePicker { Location = new Point(110, 58), Width = 230, MaxDate = DateTime.Today, Value = DateTime.Today };
            Controls.Add(pDo);
            var b1 = new Button { Text = "Dzisiaj", Location = new Point(110, 100), Size = new Size(110, 32) };
            b1.Click += (s, e) => { pOd.Value = DateTime.Today; pDo.Value = DateTime.Today; };
            var b2 = new Button { Text = "Wczoraj", Location = new Point(230, 100), Size = new Size(110, 32) };
            b2.Click += (s, e) => { pOd.Value = DateTime.Today.AddDays(-1); pDo.Value = DateTime.Today.AddDays(-1); };
            Controls.Add(b1); Controls.Add(b2);
            var ok = new Button { Text = przycisk, Location = new Point(20, 160), Size = new Size(155, 40), DialogResult = DialogResult.OK };
            var an = new Button { Text = "Anuluj", Location = new Point(185, 160), Size = new Size(155, 40), DialogResult = DialogResult.Cancel };
            Controls.Add(ok); Controls.Add(an);
            AcceptButton = ok; CancelButton = an;
            FormClosing += (s, e) =>
            {
                Od = pOd.Value.Date; Do = pDo.Value.Date;
                if (Do < Od) { var x = Od; Od = Do; Do = x; }
            };
        }
    }

    // ---------------- Okno wynikow (diagnostyka) ----------------
    class OknoTekstu : Form
    {
        readonly TextBox t;
        public OknoTekstu(string tytul)
        {
            Text = tytul;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(760, 520);
            Font = new Font("Consolas", 10);
            t = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, WordWrap = false, Dock = DockStyle.Fill, BackColor = Color.White };
            var panel = new Panel { Dock = DockStyle.Bottom, Height = 44 };
            var bKop = new Button { Text = "Kopiuj do schowka", Location = new Point(8, 6), Size = new Size(200, 32), Font = new Font("Segoe UI", 10) };
            bKop.Click += (s, e) => { if (t.Text.Length > 0) Clipboard.SetText(t.Text); };
            var bZam = new Button { Text = "Zamknij", Location = new Point(216, 6), Size = new Size(120, 32), Font = new Font("Segoe UI", 10), DialogResult = DialogResult.OK };
            panel.Controls.Add(bKop); panel.Controls.Add(bZam);
            Controls.Add(t); Controls.Add(panel);
            CancelButton = bZam;
        }
        public void Pisz(string linia)
        {
            t.AppendText(linia + Environment.NewLine);
            Application.DoEvents();
        }
    }

    // ---------------- Informacja o nowej wersji i instrukcja recznej aktualizacji ----------------
    class OknoAktualizacji : Form
    {
        // DialogResult.Yes = uzytkownik chce zainstalowac z pobranego pliku.
        public OknoAktualizacji(Version nowa, Version biezaca, string zrodlo)
        {
            Text = "Nowa wersja programu - Czytnik odbić";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(680, 470);
            Font = new Font("Segoe UI", 10);
            var t = new TextBox
            {
                Multiline = true, ReadOnly = true, WordWrap = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill,
                BackColor = Color.White, TabStop = false,
                Text = Aktualizacja.TrescInstrukcji(nowa, biezaca, Wer.Folder).Replace("\r\n", "\n").Replace("\n", Environment.NewLine)
            };
            var panel = new Panel { Dock = DockStyle.Bottom, Height = 52 };
            string link = Aktualizacja.LinkAktualizacji(nowa, string.IsNullOrEmpty(zrodlo) || !zrodlo.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? Ustawienia.DomyslneZrodlo : zrodlo);
            var bPobierz = new Button { Text = "Pobierz aktualizację", Location = new Point(8, 9), Size = new Size(200, 34) };
            bPobierz.Click += (s, e) => Otworz(link);
            var bInstaluj = new Button { Text = "Zainstaluj z pobranego pliku…", Location = new Point(216, 9), Size = new Size(260, 34), DialogResult = DialogResult.Yes };
            var bZam = new Button { Text = "Zamknij", Location = new Point(484, 9), Size = new Size(110, 34), DialogResult = DialogResult.OK };
            panel.Controls.Add(bPobierz); panel.Controls.Add(bInstaluj); panel.Controls.Add(bZam);
            Controls.Add(t); Controls.Add(panel);
            CancelButton = bZam;
        }

        void Otworz(string cel)
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(cel) { UseShellExecute = true }); }
            catch (Exception e) { MessageBox.Show(this, "Nie mogę otworzyć:\n" + cel + "\n\n" + e.Message, "Czytnik odbić", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }
    }
}

namespace CzytnikOdbic
{
    // ---------------- Zmiana adresu IP czytnika ----------------
    class OknoAdresu : Form
    {
        readonly List<Czytnik> rejestr;
        readonly Ustawienia u;
        ListView lv;
        TextBox tIp, tMaska, tBrama;
        Label lStan, lPC, lObecne;
        Button bSzukaj, bOdczytaj, bZmien, bZamknij;
        List<Znaleziony> znalezione = new List<Znaleziony>();
        bool pracuje;

        public OknoAdresu(List<Czytnik> rej, Ustawienia ust)
        {
            rejestr = rej; u = ust;
            Text = "Zmiana adresu IP czytnika - Czytnik odbić v" + Wer.Wersja;
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false; TopMost = true;
            Font = new Font("Segoe UI", 10);
            ClientSize = new Size(640, 560);

            Controls.Add(new Label { Text = "1. Wybierz czytnik:", Location = new Point(16, 12), AutoSize = true, Font = new Font("Segoe UI", 10, FontStyle.Bold) });
            lv = new ListView { View = View.Details, FullRowSelect = true, GridLines = true, HideSelection = false, MultiSelect = false, Location = new Point(16, 36), Size = new Size(608, 150) };
            lv.Columns.Add("Nazwa", 150); lv.Columns.Add("ID czytnika", 100); lv.Columns.Add("Adres IP", 110); lv.Columns.Add("Model", 100); lv.Columns.Add("Uwagi", 140);
            lv.SelectedIndexChanged += (s, e) => Wybrano();
            Controls.Add(lv);
            bSzukaj = new Button { Text = "Szukaj ponownie", Location = new Point(16, 192), Size = new Size(150, 30) };
            bSzukaj.Click += (s, e) => Szukaj();
            Controls.Add(bSzukaj);
            bOdczytaj = new Button { Text = "Odczytaj ustawienia", Location = new Point(176, 192), Size = new Size(170, 30), Enabled = false };
            bOdczytaj.Click += (s, e) => Odczytaj();
            Controls.Add(bOdczytaj);
            lObecne = new Label { Location = new Point(356, 192), Size = new Size(268, 34), ForeColor = Color.DimGray, Font = new Font("Segoe UI", 8.5f) };
            Controls.Add(lObecne);

            Controls.Add(new Label { Text = "2. Wpisz nowy adres:", Location = new Point(16, 236), AutoSize = true, Font = new Font("Segoe UI", 10, FontStyle.Bold) });
            Controls.Add(new Label { Text = "Nowy adres IP:", Location = new Point(16, 266), AutoSize = true });
            tIp = new TextBox { Location = new Point(150, 263), Width = 160 };
            tIp.Leave += (s, e) => PodpowiedzSiec();
            Controls.Add(tIp);
            Controls.Add(new Label { Text = "Maska:", Location = new Point(16, 298), AutoSize = true });
            tMaska = new TextBox { Location = new Point(150, 295), Width = 160 };
            Controls.Add(tMaska);
            Controls.Add(new Label { Text = "Brama:", Location = new Point(16, 330), AutoSize = true });
            tBrama = new TextBox { Location = new Point(150, 327), Width = 160 };
            Controls.Add(tBrama);
            var sieci = SiecCzytnika.SieciKomputera();
            lPC = new Label
            {
                Location = new Point(330, 263), Size = new Size(294, 90), ForeColor = Color.DimGray, Font = new Font("Segoe UI", 8.5f),
                Text = "Ten komputer:\n" + (sieci.Count == 0 ? "(brak danych)" : string.Join("\n", sieci.Take(3).Select(x => x.Ip + " / " + x.Maska + (x.Brama.Length > 0 ? ", brama " + x.Brama : "")))) +
                       "\nNowy adres musi być w tej samej sieci i nie może być zajęty."
            };
            Controls.Add(lPC);

            bZmien = new Button { Text = "3. Zmień adres", Location = new Point(16, 368), Size = new Size(200, 36), Enabled = false, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            bZmien.Click += (s, e) => Zmien();
            Controls.Add(bZmien);

            lStan = new Label
            {
                Location = new Point(16, 414), Size = new Size(608, 96), BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(6),
                Text = "Gdy dwa czytniki mają ten sam adres, a na liście widać tylko jeden: zmień jego adres, " +
                       "odczekaj 1-2 minuty i kliknij \"Szukaj ponownie\" - pojawi się drugi."
            };
            Controls.Add(lStan);
            bZamknij = new Button { Text = "Zamknij", Location = new Point(524, 518), Size = new Size(100, 30), DialogResult = DialogResult.Cancel };
            Controls.Add(bZamknij); CancelButton = bZamknij;
            FormClosing += (s, e) => { if (pracuje) e.Cancel = true; };
            Shown += (s, e) => Szukaj();
        }

        Znaleziony Zaznaczony { get { return lv.SelectedItems.Count == 0 ? null : (Znaleziony)lv.SelectedItems[0].Tag; } }

        void Stan(string t) { if (InvokeRequired) BeginInvoke(new Action(() => lStan.Text = t)); else lStan.Text = t; }

        void Blokuj(bool b)
        {
            pracuje = b; UseWaitCursor = b;
            foreach (var c in new Control[] { lv, bSzukaj, bOdczytaj, bZmien, tIp, tMaska, tBrama, bZamknij }) c.Enabled = !b;
            if (!b) { bOdczytaj.Enabled = bZmien.Enabled = Zaznaczony != null; }
        }

        void WTle(Action praca, Action potem)
        {
            Blokuj(true);
            var th = new System.Threading.Thread(() =>
            {
                try { praca(); }
                catch (Exception e) { Stan("Błąd: " + e.Message); Dziennik.Log("Zmiana adresu - blad: " + e); }
                BeginInvoke(new Action(() => { Blokuj(false); if (potem != null) potem(); }));
            });
            th.IsBackground = true; th.Start();
        }

        void Szukaj()
        {
            Stan("Szukam czytników w sieci...");
            List<Znaleziony> wynik = null; List<string> konflikty = null;
            WTle(() =>
            {
                var tymczasowa = rejestr.Select(c => new Czytnik { Id = c.Id, Adres = c.Adres, Nazwa = c.Nazwa, Nr = c.Nr }).ToList();
                var w = Sdk.Wykryj(tymczasowa, u.AdresyDodatk, false);
                wynik = w.Znalezione; konflikty = w.Konflikty;
            }, () =>
            {
                znalezione = wynik ?? new List<Znaleziony>();
                lv.Items.Clear();
                foreach (var z in znalezione)
                {
                    var cz = rejestr.FirstOrDefault(c => c.Id == z.Id);
                    string uw = konflikty.Contains(z.Ip) ? "TEN SAM ADRES!" : (z.Ip == u.AdresFabryczny ? "adres fabryczny" : "");
                    if (cz != null && cz.Adres.Length > 0 && cz.Adres != z.Ip) uw = (uw.Length > 0 ? uw + ", " : "") + "powinien: " + cz.Adres;
                    var it = new ListViewItem(cz != null ? cz.Nazwa : "(nowy)") { Tag = z };
                    it.SubItems.Add(z.Id.ToString()); it.SubItems.Add(z.Ip); it.SubItems.Add(SiecCzytnika.NazwaTypu(z.Typ)); it.SubItems.Add(uw);
                    if (uw.Length > 0) it.ForeColor = Color.Firebrick;
                    lv.Items.Add(it);
                }
                Stan(znalezione.Count == 0 ? "Nie znaleziono żadnego czytnika. Sprawdź kabel sieciowy i zasilanie czytników."
                     : "Znaleziono czytników: " + znalezione.Count + (znalezione.All(z => z.AdrUdp == 0) ? " (tylko przez TCP - gdy dwa mają ten sam adres, widać jeden naraz)" : "") + ". Wybierz czytnik z listy.");
                if (lv.Items.Count > 0) lv.Items[0].Selected = true;
            });
        }

        void Wybrano()
        {
            var z = Zaznaczony;
            bOdczytaj.Enabled = bZmien.Enabled = z != null && !pracuje;
            lObecne.Text = "";
            if (z == null) return;
            var cz = rejestr.FirstOrDefault(c => c.Id == z.Id);
            // podpowiedz: adres z rejestru, jesli czytnik go zgubil
            tIp.Text = cz != null && cz.Adres.Length > 0 && cz.Adres != z.Ip ? cz.Adres : "";
            PodpowiedzSiec();
        }

        void PodpowiedzSiec()
        {
            var ip = tIp.Text.Trim();
            if (ip.Length == 0) return;
            var s = SiecCzytnika.SiecDla(ip);
            if (s == null) return;
            if (tMaska.Text.Trim().Length == 0) tMaska.Text = s.Maska;
            if (tBrama.Text.Trim().Length == 0) tBrama.Text = s.Brama;
        }

        void Odczytaj()
        {
            var z = Zaznaczony; if (z == null) return;
            Stan("Odczytuję ustawienia sieci czytnika ID " + z.Id + "...");
            KonfigSieci k = null; string blad = "";
            WTle(() => { k = SiecCzytnika.Czytaj(z, out blad); }, () =>
            {
                if (k == null) { Stan("Nie udało się odczytać ustawień: " + blad); return; }
                lObecne.Text = "Teraz: " + k.Opis;
                Stan("Odczytano ustawienia czytnika ID " + z.Id + ": " + k.Opis);
                if (tMaska.Text.Trim().Length == 0) tMaska.Text = k.Maska;
            });
        }

        void Zmien()
        {
            var z = Zaznaczony; if (z == null) return;
            PodpowiedzSiec();
            string ip = tIp.Text.Trim(), maska = tMaska.Text.Trim(), brama = tBrama.Text.Trim();
            if (ip.Length == 0) { Stan("Wpisz nowy adres IP."); tIp.Focus(); return; }
            if (maska.Length == 0) maska = null;
            if (SiecCzytnika.SiecDla(ip) == null &&
                MessageBox.Show(this, "Adres " + ip + " nie należy do sieci tego komputera - komputer nie połączy się z czytnikiem pod tym adresem.\n\nCzy mimo to zmienić adres?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            if (MessageBox.Show(this, "Zmienić adres czytnika ID " + z.Id + "\nz " + z.Ip + " na " + ip + "?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            string wynik = null;
            WTle(() => { wynik = SiecCzytnika.ZmienAdres(z, ip, maska, brama, Stan); }, () =>
            {
                if (wynik.Length > 0) { Stan("Nie udało się: " + wynik); MessageBox.Show(this, wynik, Text, MessageBoxButtons.OK, MessageBoxIcon.Error); return; }
                var cz = rejestr.FirstOrDefault(c => c.Id == z.Id);
                if (cz == null) { cz = Rejestr.Nowy(rejestr, z.Id, ip, null, u); rejestr.Add(cz); }
                cz.Adres = ip;
                Rejestr.Zapisz(rejestr);
                Stan("Gotowe: czytnik ID " + z.Id + " działa pod adresem " + ip + ". Jeśli inny czytnik miał ten sam adres, odczekaj 1-2 minuty i kliknij \"Szukaj ponownie\".");
                MessageBox.Show(this, "Czytnik ID " + z.Id + " działa pod nowym adresem " + ip + ".", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                tIp.Text = "";
                Szukaj();
            });
        }
    }
}
