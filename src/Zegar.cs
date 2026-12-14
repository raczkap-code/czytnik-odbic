// Zegar.cs - ochrona przed cofnieta data na komputerze.
// Wzorzec czasu: czas z internetu (naglowek Date serwerow HTTPS), a bez internetu
// "najpozniejszy widziany czas" zapisany na dysku + wykrywanie skokow zegara Windows.
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;

namespace CzytnikOdbic
{
    static class ZaufanyCzas
    {
        static readonly string[] Serwery = {
            "https://raw.githubusercontent.com/",
            "https://www.google.com/",
            "https://www.microsoft.com/"
        };
        const double TolerancjaMin = 5;          // dopuszczalna roznica PC - internet
        const double CofniecieMin = 10;          // cofniecie wzgledem najpozniejszego widzianego czasu

        static readonly Stopwatch sw = Stopwatch.StartNew();
        static TimeSpan? przesuniecie;            // czas internetowy - zegar PC (UTC)
        static TimeSpan swPomiaru;                // kiedy (wg stopera) zmierzono
        static TimeSpan swOstatniejProby = TimeSpan.FromDays(-1);
        static double? bazaSkoku;                 // UtcNow - stoper, do wykrywania przestawienia zegara
        public static string Plik { get { return Path.Combine(Wer.Folder, "najpozniejszy_czas.txt"); } }

        public static Func<DateTime?> Internet = PobierzZInternetu;   // podmienialne w testach
        public static Func<DateTime> ZegarPC = () => DateTime.UtcNow;

        // Czas z internetu (UTC) albo null
        static DateTime? PobierzZInternetu()
        {
            foreach (var adres in Serwery)
            {
                try
                {
                    ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                    var req = (HttpWebRequest)WebRequest.Create(adres);
                    req.Method = "HEAD"; req.Timeout = 6000; req.AllowAutoRedirect = false;
                    req.UserAgent = "CzytnikOdbic/" + Wer.Wersja;
                    var t0 = sw.Elapsed;
                    string data;
                    try { using (var r = req.GetResponse()) data = r.Headers["Date"]; }
                    catch (WebException we) { if (we.Response == null) throw; data = we.Response.Headers["Date"]; we.Response.Close(); }
                    DateTime d;
                    if (data != null && DateTime.TryParseExact(data, "r", CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out d))
                        return d.AddSeconds((sw.Elapsed - t0).TotalSeconds / 2);
                }
                catch { }
            }
            return null;
        }

        public class Ocena
        {
            public bool PcWiarygodny;
            public DateTime? Wzorzec;     // czas lokalny, ktorym wolno ustawiac czytniki (null = nie ruszac)
            public TimeSpan Przesuniecie; // Wzorzec - DateTime.Now w chwili oceny
            public DateTime Teraz { get { return DateTime.Now + Przesuniecie; } }
            public string Zrodlo = "";    // "internet" / "komputer"
            public string Problem = "";   // opis dla uzytkownika, gdy zegar PC jest podejrzany
        }

        public static Ocena Sprawdz()
        {
            var o = new Ocena();
            DateTime pc = ZegarPC();
            // skok zegara Windows od ostatniego sprawdzenia -> pomiar internetowy jest nieaktualny
            double baza = (pc - DateTime.MinValue).TotalSeconds - sw.Elapsed.TotalSeconds;
            if (bazaSkoku.HasValue && Math.Abs(baza - bazaSkoku.Value) > 60)
            {
                Dziennik.Log(string.Format("Zegar komputera zostal przestawiony o {0:+0;-0} min", (baza - bazaSkoku.Value) / 60));
                przesuniecie = null; swOstatniejProby = TimeSpan.FromDays(-1);
            }
            bazaSkoku = baza;

            // czas z internetu: co godzine (po nieudanej probie co 15 minut)
            bool swiezy = przesuniecie.HasValue && (sw.Elapsed - swPomiaru).TotalHours < 1;
            if (!swiezy && (sw.Elapsed - swOstatniejProby).TotalMinutes >= 15)
            {
                swOstatniejProby = sw.Elapsed;
                var net = Internet();
                if (net.HasValue) { przesuniecie = net.Value - ZegarPC(); swPomiaru = sw.Elapsed; }
            }

            DateTime najpozniej = WczytajNajpozniejszy();
            if (przesuniecie.HasValue && (sw.Elapsed - swPomiaru).TotalHours < 6)
            {
                DateTime prawdziwy = pc + przesuniecie.Value;
                double min = przesuniecie.Value.TotalMinutes;
                o.Wzorzec = prawdziwy.ToLocalTime(); o.Zrodlo = "internet";
                o.Przesuniecie = przesuniecie.Value;
                o.PcWiarygodny = Math.Abs(min) <= TolerancjaMin;
                if (!o.PcWiarygodny) o.Problem = "zegar komputera różni się od czasu z internetu o " + Opisz(-min);
                ZapiszNajpozniejszy(prawdziwy);   // internet ustala prawde, takze gdy wczesniej ktos przesunal date do przodu
                return o;
            }
            // bez internetu: nie wolno byc wczesniej niz kiedykolwiek widziany czas
            if (najpozniej > DateTime.MinValue && pc < najpozniej.AddMinutes(-CofniecieMin))
            {
                o.PcWiarygodny = false;
                o.Problem = "data komputera jest cofnięta (wcześniej było już " + najpozniej.ToLocalTime().ToString("dd.MM.yyyy HH:mm") + ")";
                return o;
            }
            o.PcWiarygodny = true; o.Wzorzec = pc.ToLocalTime(); o.Zrodlo = "komputer";
            if (pc > najpozniej) ZapiszNajpozniejszy(pc);
            return o;
        }

        static string Opisz(double min)
        {
            double a = Math.Abs(min); string z = min < 0 ? "-" : "+";
            if (a >= 2880) return z + (a / 1440).ToString("0") + " dni";
            if (a >= 120) return z + (a / 60).ToString("0") + " godz.";
            return z + a.ToString("0") + " min";
        }

        static DateTime WczytajNajpozniejszy()
        {
            try
            {
                DateTime d;
                if (File.Exists(Plik) && DateTime.TryParseExact(File.ReadAllText(Plik).Trim(), "o", CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out d)) return d;
            }
            catch { }
            return DateTime.MinValue;
        }
        static void ZapiszNajpozniejszy(DateTime utc)
        {
            try { File.WriteAllText(Plik, DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToString("o", CultureInfo.InvariantCulture)); } catch { }
        }
        public static void Resetuj() { przesuniecie = null; bazaSkoku = null; swOstatniejProby = TimeSpan.FromDays(-1); }
    }
}
