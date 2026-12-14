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
        TextBox tLok, tFol, tIp, tAkt, tHas;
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

            Controls.Add(new Label { Text = "Źródło aktualizacji (adres https://, link Nextcloud albo folder; 'brak' = wyłączone):", Location = new Point(16, y), AutoSize = true });
            tAkt = new TextBox { Location = new Point(16, y + 22), Width = 590, Text = u.ZrodloAktualizacji };
            Controls.Add(tAkt);
            Controls.Add(new Label { Text = "Hasło (jeśli potrzebne):", Location = new Point(16, y + 56), AutoSize = true });
            tHas = new TextBox { Location = new Point(140, y + 53), Width = 240, UseSystemPasswordChar = true, Text = u.HasloAktualizacji };
            Controls.Add(tHas);
            y += 92;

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

            string zr = tAkt.Text.Trim(), has = tHas.Text;
            Ustawienia.ZapiszKlucze(new Dictionary<string, string>
            {
                { "Lokalizacja", tLok.Text.Trim() },
                { "FolderPlikow", tFol.Text.Trim() },
                { "ZrodloAktualizacji", zr == Ustawienia.DomyslneZrodlo ? "" : zr },     // puste = zrodlo domyslne
                { "HasloAktualizacji", has == Ustawienia.DomyslneHaslo ? "" : has },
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
}
