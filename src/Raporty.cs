// Raporty.cs - wysylanie raportow stanu do arkusza monitoringu (Google Apps Script).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;

namespace CzytnikOdbic
{
    static class Raporty
    {
        static string J(string s)
        {
            if (s == null) return "\"\"";
            var sb = new StringBuilder("\"");
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': break;
                    case '\t': sb.Append("\\t"); break;
                    default: if (c < 32) sb.Append("\\u" + ((int)c).ToString("x4")); else sb.Append(c); break;
                }
            }
            return sb.Append('"').ToString();
        }
        static string Lista(IEnumerable<string> l) { return "[" + string.Join(",", l.Select(J)) + "]"; }

        // Ostatnie wpisy dziennika: (wszystkie ostatnie N, bledy z ostatniej doby)
        static void Dziennik(out List<string> ostatnie, out List<string> bledy)
        {
            ostatnie = new List<string>(); bledy = new List<string>();
            try
            {
                if (!File.Exists(Dziennik_.Plik)) return;
                string[] linie;
                using (var fs = new FileStream(Dziennik_.Plik, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var r = new StreamReader(fs, Encoding.UTF8)) linie = r.ReadToEnd().Split('\n').Select(x => x.TrimEnd('\r')).Where(x => x.Length > 0).ToArray();
                ostatnie = linie.Skip(Math.Max(0, linie.Length - 30)).ToList();
                var granica = DateTime.Now.AddHours(-24);
                foreach (var l in linie.Skip(Math.Max(0, linie.Length - 2000)))
                {
                    DateTime t;
                    if (l.Length < 19 || !DateTime.TryParseExact(l.Substring(0, 19), "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out t) || t < granica) continue;
                    string m = l.ToLowerInvariant();
                    if (m.Contains("blad") || m.Contains("uwaga") || m.Contains("brak polaczenia") || m.Contains("poprawiono zegar") || m.Contains("nie udalo")) bledy.Add(l);
                }
                if (bledy.Count > 50) bledy = bledy.Skip(bledy.Count - 50).ToList();
            }
            catch { }
        }

        public static string Zbuduj(Ustawienia u, List<Czytnik> czytniki, string stan, string opis, string ostatniDzien, int? zdarzenWczoraj, string powod)
        {
            List<string> ostatnie, bledy;
            Dziennik(out ostatnie, out bledy);
            var cz = czytniki.Select(c => "{\"nazwa\":" + J(c.Nazwa) + ",\"id\":" + c.Id + ",\"adres\":" + J(c.Adres) + ",\"ok\":" + (c.Ok ? "true" : "false") + ",\"info\":" + J(c.Info) + "}");
            return "{\"klucz\":" + J(Ustawienia.KluczRaportu) +
                ",\"placowka\":" + J(u.Lokalizacja) +
                ",\"komputer\":" + J(Environment.MachineName) +
                ",\"wersja\":" + J(Wer.Wersja) +
                ",\"stan\":" + J(stan) +
                ",\"opis\":" + J(opis) +
                ",\"powod\":" + J(powod) +
                ",\"czytniki\":[" + string.Join(",", cz) + "]" +
                ",\"ostatniDzien\":" + J(ostatniDzien) +
                ",\"zdarzenWczoraj\":" + (zdarzenWczoraj.HasValue ? zdarzenWczoraj.Value.ToString() : "null") +
                ",\"bledy\":" + Lista(bledy) +
                ",\"dziennik\":" + Lista(ostatnie) + "}";
        }

        // Wysyla w tle; wynik (tekst odpowiedzi albo blad) przekazuje do 'gotowe' (moze byc null).
        public static void Wyslij(string adres, string json, Action<bool, string> gotowe)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                bool ok = false; string wynik;
                try
                {
                    ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                    var req = (HttpWebRequest)WebRequest.Create(adres);
                    req.Method = "POST";
                    req.ContentType = "application/json; charset=utf-8";
                    req.Timeout = 60000;
                    req.AllowAutoRedirect = true;
                    req.UserAgent = "CzytnikOdbic/" + Wer.Wersja;
                    var body = Encoding.UTF8.GetBytes(json);
                    req.ContentLength = body.Length;
                    using (var st = req.GetRequestStream()) st.Write(body, 0, body.Length);
                    using (var resp = req.GetResponse())
                    using (var r = new StreamReader(resp.GetResponseStream(), Encoding.UTF8)) wynik = r.ReadToEnd().Trim();
                    ok = wynik == "ok";
                    if (!ok && wynik.Length > 200) wynik = wynik.Substring(0, 200);
                }
                catch (Exception e) { wynik = e.Message; }
                if (gotowe != null) gotowe(ok, wynik);
            });
        }
    }

    static class Dziennik_ { public static string Plik { get { return Dziennik.Plik; } } }
}
