// Rdzen.cs - logika programu Czytnik odbic: ustawienia, rejestr czytnikow, SDK Suprema, odczyt logow.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

[assembly: AssemblyTitle("Czytnik odbic")]
[assembly: AssemblyProduct("Czytnik odbic")]
[assembly: AssemblyCompany("CUW Bytom")]
[assembly: AssemblyCopyright("CUW Bytom 2026")]
[assembly: AssemblyDescription("Odczyt odbic kart z czytnikow Suprema (BioStar 1) bez programu BioStar")]
[assembly: AssemblyVersion("2.7.0.0")]
[assembly: AssemblyFileVersion("2.7.0.0")]

namespace CzytnikOdbic
{
    static class Wer
    {
        public const string Wersja = "2.7";
        public const string Data = "2026-12-14";
        public static readonly string Folder = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
    }

    // ---------------- Dziennik ----------------
    static class Dziennik
    {
        public static readonly string Plik = Path.Combine(Wer.Folder, "dziennik.txt");
        static readonly object blokada = new object();
        public static void Log(string t)
        {
            try
            {
                lock (blokada)
                {
                    if (File.Exists(Plik) && new FileInfo(Plik).Length > 1024 * 1024)
                    {
                        string old = Plik + ".old";
                        if (File.Exists(old)) File.Delete(old);
                        File.Move(Plik, old);
                    }
                    File.AppendAllText(Plik, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + t + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch { }
        }
    }

    // ---------------- Ustawienia (ustawienia.ini, sekcja [Ogolne]) ----------------
    class Ustawienia
    {
        public const string DomyslneZrodlo = "https://raw.githubusercontent.com/raczkap-code/czytnik-odbic/main/wydania";
        public const string DomyslneHaslo = "";
        public const string DomyslneRaporty = "https://script.google.com/macros/s/AKfycbxK-b_on86iiIVOvACWoJTUbCKRnfJTKNZPThMsk8EhV_g4xy-FUFxXmBDJFaHaJ3w/exec";
        public const string KluczRaportu = "CzytnikOdbic-raport-2026";   // musi byc taki sam jak KLUCZ w skrypcie monitoringu
        public static readonly string Plik = Path.Combine(Wer.Folder, "ustawienia.ini");

        public string Lokalizacja = "";
        public int Port = 1471;
        public bool CzasUTC = false;
        public List<string> AdresyDodatk = new List<string> { "192.168.1.180", "192.168.0.180", "192.168.0.1" };
        public string FolderPlikow = "";
        public int OpoznienieMin = 3;
        public int KontrolaMin = 5;
        public int SzukajMin = 60;
        public double CzekajGodz = 2;
        public string ZrodloAktualizacji = DomyslneZrodlo;
        public string HasloAktualizacji = DomyslneHaslo;
        public string AdresRaportow = DomyslneRaporty;
        public bool PrzywracajAdresy = true;          // czytnik znaleziony pod adresem fabrycznym dostaje z powrotem swoj adres
        public string AdresFabryczny = "192.168.0.1";
        public Dictionary<string, string> Nazwy = new Dictionary<string, string>();

        public static Ustawienia Wczytaj()
        {
            var u = new Ustawienia();
            var o = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (File.Exists(Plik))
            {
                string sekcja = "Ogolne";
                Dictionary<string, string> czytnik = null;
                foreach (var surowa in File.ReadAllLines(Plik))
                {
                    var l = surowa.Trim();
                    if (l.Length == 0 || l.StartsWith("#") || l.StartsWith(";")) continue;
                    if (l.StartsWith("[") && l.EndsWith("]"))
                    {
                        sekcja = l.Substring(1, l.Length - 2).Trim();
                        czytnik = sekcja.StartsWith("Czytnik", StringComparison.OrdinalIgnoreCase) ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) : null;
                        continue;
                    }
                    int i = l.IndexOf('=');
                    if (i <= 0) continue;
                    string k = l.Substring(0, i).Trim(), v = l.Substring(i + 1).Trim();
                    if (sekcja.Equals("Ogolne", StringComparison.OrdinalIgnoreCase)) o[k] = v;
                    else if (czytnik != null)
                    {
                        czytnik[k] = v;
                        if (czytnik.ContainsKey("Id") && czytnik.ContainsKey("Nazwa")) u.Nazwy[czytnik["Id"]] = czytnik["Nazwa"];
                    }
                }
            }
            string w;
            if (o.TryGetValue("Lokalizacja", out w)) u.Lokalizacja = w;
            int n; double d;
            if (o.TryGetValue("Port", out w) && int.TryParse(w, out n)) u.Port = n;
            if (o.TryGetValue("CzasUTC", out w)) u.CzasUTC = w == "1";
            if (o.TryGetValue("AdresyDoSprawdzenia", out w)) u.AdresyDodatk = w.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
            if (o.TryGetValue("FolderPlikow", out w)) u.FolderPlikow = w;
            if (o.TryGetValue("OpoznienieMin", out w) && int.TryParse(w, out n)) u.OpoznienieMin = n;
            if (o.TryGetValue("KontrolaCoMin", out w) && int.TryParse(w, out n) && n > 0) u.KontrolaMin = n;
            if (o.TryGetValue("WyszukiwanieCoMin", out w) && int.TryParse(w, out n) && n > 0) u.SzukajMin = n;
            if (o.TryGetValue("CzekajNaCzytnikGodz", out w) && double.TryParse(w.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out d)) u.CzekajGodz = d;
            if (o.TryGetValue("ZrodloAktualizacji", out w) && w.Length > 0) u.ZrodloAktualizacji = w;
            if (o.TryGetValue("HasloAktualizacji", out w) && w.Length > 0) u.HasloAktualizacji = w;
            if (o.TryGetValue("AdresRaportow", out w) && w.Length > 0) u.AdresRaportow = w;
            if (o.TryGetValue("PrzywracajAdresy", out w) && w.Length > 0) u.PrzywracajAdresy = w != "0" && !w.Equals("nie", StringComparison.OrdinalIgnoreCase);
            if (o.TryGetValue("AdresFabryczny", out w) && w.Length > 0) u.AdresFabryczny = w;
            if (string.IsNullOrWhiteSpace(u.FolderPlikow))
                u.FolderPlikow = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Odbicia");
            u.FolderPlikow = Environment.ExpandEnvironmentVariables(u.FolderPlikow);
            return u;
        }

        public bool Skonfigurowane { get { return Lokalizacja.Trim().Length > 0 && !Lokalizacja.Contains("..."); } }

        // Zmienia albo dopisuje klucze w sekcji [Ogolne], zachowujac reszte pliku i komentarze.
        public static void ZapiszKlucze(Dictionary<string, string> wartosci)
        {
            var linie = File.Exists(Plik) ? File.ReadAllLines(Plik).ToList() : new List<string>();
            if (!linie.Any(x => x.Trim().Equals("[Ogolne]", StringComparison.OrdinalIgnoreCase))) linie.Insert(0, "[Ogolne]");
            var zrobione = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string sekcja = "Ogolne";
            for (int i = 0; i < linie.Count; i++)
            {
                var l = linie[i].Trim();
                if (l.StartsWith("[") && l.EndsWith("]")) { sekcja = l.Substring(1, l.Length - 2).Trim(); continue; }
                if (!sekcja.Equals("Ogolne", StringComparison.OrdinalIgnoreCase) || l.StartsWith("#") || l.StartsWith(";")) continue;
                int p = l.IndexOf('=');
                if (p <= 0) continue;
                string k = l.Substring(0, p).Trim();
                foreach (var kv in wartosci)
                    if (kv.Key.Equals(k, StringComparison.OrdinalIgnoreCase)) { linie[i] = kv.Key + "=" + kv.Value; zrobione.Add(kv.Key); }
            }
            int poz = linie.FindIndex(x => x.Trim().Equals("[Ogolne]", StringComparison.OrdinalIgnoreCase)) + 1;
            foreach (var kv in wartosci)
                if (!zrobione.Contains(kv.Key)) linie.Insert(poz++, kv.Key + "=" + kv.Value);
            File.WriteAllLines(Plik, linie, new UTF8Encoding(true));
        }
    }

    // ---------------- Czytnik i rejestr (czytniki.txt: Id;IP;Nazwa) ----------------
    class Czytnik
    {
        public uint Id;
        public string Adres = "";
        public string Nazwa = "";
        public int Nr;
        // stan w czasie pracy
        public bool Ok;
        public DateTime? BrakOd;
        public string Zgloszono = "";       // "" = nic nie zgloszono, "brak" lub adres IP
        public string Info = "jeszcze nie sprawdzany";
        public bool OstrzezonoGodziny;
        public bool OstrzezonoWstecz;
    }

    static class Rejestr
    {
        public static readonly string Plik = Path.Combine(Wer.Folder, "czytniki.txt");

        public static Czytnik Nowy(List<Czytnik> lista, uint id, string ip, string nazwa, Ustawienia u)
        {
            int nr = lista.Count + 1;
            if (string.IsNullOrWhiteSpace(nazwa))
            {
                string z;
                nazwa = u != null && u.Nazwy.TryGetValue(id.ToString(), out z) ? z : "Czytnik " + nr;
            }
            return new Czytnik { Id = id, Adres = ip ?? "", Nazwa = nazwa, Nr = nr };
        }

        public static List<Czytnik> Wczytaj(Ustawienia u)
        {
            var lista = new List<Czytnik>();
            if (!File.Exists(Plik)) return lista;
            foreach (var l in File.ReadAllLines(Plik, Encoding.UTF8))
            {
                var p = l.Split(';');
                uint id;
                if (p.Length < 1 || !uint.TryParse(p[0].Trim(), out id) || id == 0) continue;
                if (lista.Any(c => c.Id == id)) continue;
                lista.Add(Nowy(lista, id, p.Length > 1 ? p[1].Trim() : "", p.Length > 2 ? p[2].Trim() : "", u));
            }
            return lista;
        }

        public static void Zapisz(List<Czytnik> lista)
        {
            try { File.WriteAllLines(Plik, lista.Select(c => c.Id + ";" + c.Adres + ";" + c.Nazwa), new UTF8Encoding(true)); }
            catch (Exception e) { Dziennik.Log("Nie moge zapisac czytniki.txt: " + e.Message); }
        }
    }

    // ---------------- SDK Suprema (BS_SDK.dll, 32-bit) ----------------
    static class BSSDK
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool SetDllDirectory(string path);
        [DllImport("BS_SDK.dll")] public static extern int BS_InitSDK();
        [DllImport("BS_SDK.dll", CharSet = CharSet.Ansi)] public static extern int BS_OpenSocket(string addr, int port, ref int handle);
        [DllImport("BS_SDK.dll")] public static extern int BS_CloseSocket(int handle);
        [DllImport("BS_SDK.dll")] public static extern int BS_GetDeviceID(int handle, ref uint deviceID, ref int deviceType);
        [DllImport("BS_SDK.dll")] public static extern int BS_SetDeviceID(int handle, uint deviceID, int deviceType);
        [DllImport("BS_SDK.dll")] public static extern int BS_GetLogCount(int handle, ref int logCount);
        [DllImport("BS_SDK.dll")] public static extern int BS_GetTime(int handle, ref int timeVal);
        [DllImport("BS_SDK.dll")] public static extern int BS_SetTime(int handle, int timeVal);
        [DllImport("BS_SDK.dll")] public static extern int BS_ReadLog(int handle, int startTime, int endTime, ref int logCount, IntPtr logRecord);
        [DllImport("BS_SDK.dll")] public static extern int BS_OpenInternalUDP(ref int handle);
        [DllImport("BS_SDK.dll")] public static extern int BS_CloseInternalUDP(int handle);
        [DllImport("BS_SDK.dll")] public static extern int BS_SearchDeviceInLAN(int handle, ref int numOfDevice, [Out] uint[] deviceIDs, [Out] int[] deviceTypes, [Out] uint[] deviceAddrs);
    }

    class Polaczenie
    {
        public int H; public uint Id; public int Typ; public string Ip;
    }

    class Znaleziony
    {
        public uint Id; public string Ip; public bool PrzezTCP;
        public int Typ; public uint AdrUdp;          // AdrUdp != 0: znaleziony przez UDP (mozna konfigurowac po ID)
    }

    class WynikWykrywania
    {
        public List<Czytnik> Nowe = new List<Czytnik>();
        public List<Znaleziony> Znalezione = new List<Znaleziony>();
        public List<string> Konflikty = new List<string>();
        public List<Tuple<Czytnik, Znaleziony>> DoPrzywrocenia = new List<Tuple<Czytnik, Znaleziony>>();
    }

    class Rekord
    {
        public DateTime Czas; public int CzasSurowy; public int Ev; public int Sub; public int Tna; public uint UserID; public int Idx;
    }

    class Wiersz
    {
        public DateTime Czas; public int Nr; public int Idx; public string Tekst;
    }

    static class Sdk
    {
        const int MaxNaRaz = 32768;
        const int Rozmiar = 16;
        static IntPtr bufor = IntPtr.Zero;
        static readonly DateTime Epoka = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        public static Ustawienia U;

        public static void Zaladuj(Ustawienia u)
        {
            U = u;
            foreach (var p in new[] { "BS_SDK.dll", "libeay32.dll", "ssleay32.dll" })
                if (!File.Exists(Path.Combine(Wer.Folder, p))) throw new Exception("Brak pliku " + p + " w folderze " + Wer.Folder);
            if (IntPtr.Size != 4) throw new Exception("Program musi działać jako 32-bitowy.");
            BSSDK.SetDllDirectory(Wer.Folder);
            int r = BSSDK.BS_InitSDK();
            if (r != 0) throw new Exception("Nie udało się uruchomić biblioteki czytnika (kod " + r + ")");
            if (bufor == IntPtr.Zero) bufor = Marshal.AllocHGlobal(MaxNaRaz * Rozmiar);
        }

        // ---- czas ----
        public static int NaCzytnik(DateTime d)
        {
            if (U.CzasUTC) return (int)(d.ToUniversalTime() - Epoka).TotalSeconds;
            return (int)(DateTime.SpecifyKind(d, DateTimeKind.Utc) - Epoka).TotalSeconds;
        }
        public static DateTime ZCzytnika(int s)
        {
            var t = Epoka.AddSeconds(s);
            if (U.CzasUTC) return t.ToLocalTime();
            return DateTime.SpecifyKind(t, DateTimeKind.Unspecified);
        }

        // ---- opisy zdarzen (jak w eksporcie BioStara) ----
        static readonly Dictionary<string, string> Opisy = new Dictionary<string, string>
        {
            { "27-2F", "Verify Success(Card Only)" },   // potwierdzone: kazde odbicie karty ma podkod 0x2F
            { "27", "Verify Success" },
            { "28", "Verify Fail" },
            { "37", "Identify Success" },
            { "38", "Identify Fail" },
            { "D3", "Socket Connected" },               // rozpoznane: pojawia sie przy laczeniu z czytnikiem
            { "D4", "Socket Disconnected" },            // rozpoznane: para do 0xD3
            // { "8A", "Door Relay On" },               // do potwierdzenia (czytnik 19160)
        };
        public static string Opis(int ev, int sub)
        {
            string k2 = ev.ToString("X2") + "-" + sub.ToString("X2"), k1 = ev.ToString("X2"), w;
            if (Opisy.TryGetValue(k2, out w)) return w;
            if (Opisy.TryGetValue(k1, out w)) return w;
            return "Unknown(0x" + ev.ToString("X2") + "/0x" + sub.ToString("X2") + ")";
        }

        // ---- nazwy plikow ----
        static readonly string[] Miesiace = { "styczen", "luty", "marzec", "kwiecien", "maj", "czerwiec", "lipiec", "sierpien", "wrzesien", "pazdziernik", "listopad", "grudzien" };
        public static string NazwaPliku(DateTime od, DateTime d)
        {
            od = od.Date; d = d.Date;
            if (od == d) return od.Day + Miesiace[od.Month - 1] + od.Year + ".csv";
            if (od.Year != d.Year) return od.Day + Miesiace[od.Month - 1] + od.Year + "-" + d.Day + Miesiace[d.Month - 1] + d.Year + ".csv";
            if (od.Month != d.Month) return od.Day + Miesiace[od.Month - 1] + "-" + d.Day + Miesiace[d.Month - 1] + d.Year + ".csv";
            return od.Day + "-" + d.Day + Miesiace[d.Month - 1] + d.Year + ".csv";
        }

        // ---- polaczenie ----
        public static Polaczenie Polacz(string ip, uint oczekiwaneId)
        {
            if (string.IsNullOrWhiteSpace(ip)) return null;
            int h = 0;
            if (BSSDK.BS_OpenSocket(ip, U.Port, ref h) != 0) return null;
            uint id = 0; int typ = 0;
            if (BSSDK.BS_GetDeviceID(h, ref id, ref typ) != 0) { BSSDK.BS_CloseSocket(h); return null; }
            if (oczekiwaneId != 0 && id != oczekiwaneId)
            {
                Dziennik.Log("Pod adresem " + ip + " jest czytnik ID " + id + ", a szukam ID " + oczekiwaneId);
                BSSDK.BS_CloseSocket(h); return null;
            }
            BSSDK.BS_SetDeviceID(h, id, typ);
            return new Polaczenie { H = h, Id = id, Typ = typ, Ip = ip };
        }
        public static void Rozlacz(Polaczenie c) { if (c != null) BSSDK.BS_CloseSocket(c.H); }

        public static DateTime? Zegar(Polaczenie c)
        {
            int t = 0;
            if (BSSDK.BS_GetTime(c.H, ref t) != 0) return null;
            return ZCzytnika(t);
        }
        public static int LiczbaZapisow(Polaczenie c) { int n = 0; BSSDK.BS_GetLogCount(c.H, ref n); return n; }
        public static int UstawZegar(Polaczenie c, DateTime d) { return BSSDK.BS_SetTime(c.H, NaCzytnik(d)); }

        static string IpZLiczby(uint a)
        {
            var b = BitConverter.GetBytes(a);
            if (b[0] == 10 || b[0] == 169 || b[0] == 172 || b[0] == 192) return b[0] + "." + b[1] + "." + b[2] + "." + b[3];
            return b[3] + "." + b[2] + "." + b[1] + "." + b[0];
        }

        public static List<Znaleziony> SzukajUDP()
        {
            var wynik = new List<Znaleziony>();
            int hu = 0;
            int r = BSSDK.BS_OpenInternalUDP(ref hu);
            if (r != 0) { Dziennik.Log("Wyszukiwanie UDP: nie moge otworzyc gniazda (kod " + r + ")"); return wynik; }
            try
            {
                int n = 0;
                var ids = new uint[256]; var typy = new int[256]; var adr = new uint[256];
                r = BSSDK.BS_SearchDeviceInLAN(hu, ref n, ids, typy, adr);
                if (r != 0) { Dziennik.Log("Wyszukiwanie UDP: blad (kod " + r + ")"); return wynik; }
                for (int i = 0; i < Math.Min(n, 256); i++)
                    if (ids[i] != 0) wynik.Add(new Znaleziony { Id = ids[i], Ip = IpZLiczby(adr[i]), Typ = typy[i], AdrUdp = adr[i] });
                Dziennik.Log("Wyszukiwanie UDP: znaleziono " + wynik.Count + (wynik.Count > 0 ? ": " + string.Join("; ", wynik.Select(z => "ID " + z.Id + " @ " + z.Ip)) : ""));
            }
            finally { BSSDK.BS_CloseInternalUDP(hu); }
            return wynik;
        }

        // Wyszukuje czytniki (UDP, potem adresy dodatkowe przez TCP) i uzupelnia liste.
        public static WynikWykrywania Wykryj(List<Czytnik> lista, IEnumerable<string> dodatkoweAdresy, bool zapisz)
        {
            var w = new WynikWykrywania();
            w.Znalezione.AddRange(SzukajUDP());
            w.Konflikty = w.Znalezione.GroupBy(z => z.Ip).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            var doSpr = dodatkoweAdresy.Concat(lista.Select(c => c.Adres)).Where(a => !string.IsNullOrWhiteSpace(a)).Distinct().ToList();
            foreach (var ip in doSpr)
            {
                if (w.Znalezione.Any(z => z.Ip == ip)) continue;
                var c = Polacz(ip, 0);
                if (c != null) { w.Znalezione.Add(new Znaleziony { Id = c.Id, Ip = ip, PrzezTCP = true, Typ = c.Typ }); Rozlacz(c); }
            }
            foreach (var z in w.Znalezione)
            {
                var cz = lista.FirstOrDefault(c => c.Id == z.Id);
                if (cz == null)
                {
                    cz = Rejestr.Nowy(lista, z.Id, z.Ip, null, U);
                    lista.Add(cz); w.Nowe.Add(cz);
                    Dziennik.Log("Wykryto nowy czytnik: ID " + z.Id + " pod adresem " + z.Ip + " -> '" + cz.Nazwa + "'");
                }
                else if (cz.Adres != z.Ip && U != null && U.PrzywracajAdresy && z.Ip == U.AdresFabryczny && cz.Adres.Length > 0 && cz.Adres != U.AdresFabryczny)
                {
                    // czytnik wrocil do adresu fabrycznego (np. po zaniku pradu) - zostawiamy jego adres w rejestrze i przywracamy go
                    Dziennik.Log(cz.Nazwa + " (ID " + cz.Id + "): jest pod adresem fabrycznym " + z.Ip + " zamiast " + cz.Adres);
                    w.DoPrzywrocenia.Add(Tuple.Create(cz, z));
                }
                else if (cz.Adres != z.Ip && !w.Konflikty.Contains(z.Ip))
                {
                    Dziennik.Log(cz.Nazwa + " (ID " + cz.Id + "): nowy adres " + z.Ip + " (byl " + cz.Adres + ")");
                    cz.Adres = z.Ip;
                }
            }
            if (zapisz) Rejestr.Zapisz(lista);
            return w;
        }

        // ---- odczyt logow ----
        public static List<Rekord> CzytajRekordy(Polaczenie c, DateTime od, DateTime d)
        {
            var wynik = new List<Rekord>();
            for (var dzien = od.Date; dzien <= d.Date; dzien = dzien.AddDays(1))
            {
                int s = NaCzytnik(dzien), e = NaCzytnik(dzien.AddDays(1)) - 1, n = 0;
                int r = BSSDK.BS_ReadLog(c.H, s, e, ref n, bufor);
                if (r != 0) throw new Exception("Błąd odczytu dnia " + dzien.ToString("yyyy-MM-dd") + " z czytnika " + c.Id + " (kod " + r + ")");
                if (n >= MaxNaRaz) Dziennik.Log("UWAGA: " + dzien.ToString("yyyy-MM-dd") + " czytnik " + c.Id + ": osiagnieto limit " + MaxNaRaz + " rekordow");
                for (int i = 0; i < n; i++)
                {
                    int o = i * Rozmiar;
                    int cz = Marshal.ReadInt32(bufor, o + 4);
                    wynik.Add(new Rekord
                    {
                        Czas = ZCzytnika(cz),
                        CzasSurowy = cz,
                        Ev = Marshal.ReadByte(bufor, o),
                        Sub = Marshal.ReadByte(bufor, o + 1),
                        Tna = (ushort)Marshal.ReadInt16(bufor, o + 2),
                        UserID = (uint)Marshal.ReadInt32(bufor, o + 8),
                        Idx = wynik.Count
                    });
                }
            }
            return wynik;
        }

        public static IEnumerable<Wiersz> Wiersze(Polaczenie c, int nrCzytnika, List<Rekord> rekordy)
        {
            foreach (var r in rekordy)
            {
                string u2 = r.UserID == 0 ? "" : r.UserID.ToString();
                yield return new Wiersz
                {
                    Czas = r.Czas, Nr = nrCzytnika, Idx = r.Idx,
                    Tekst = r.Czas.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "," + c.Id + "," + c.Id + "[" + c.Ip + "]," + Opis(r.Ev, r.Sub) + ",," + r.UserID + "," + u2 + ","
                };
            }
        }

        public static string ZapiszPlik(IEnumerable<Wiersz> wiersze, string nazwa, string folder)
        {
            Directory.CreateDirectory(folder);
            string plik = Path.Combine(folder, nazwa);
            var linie = wiersze.OrderBy(x => x.Czas).ThenBy(x => x.Nr).ThenBy(x => x.Idx).Select(x => x.Tekst).ToArray();
            File.WriteAllLines(plik, linie, new UTF8Encoding(false));
            return plik;
        }
    }
}
