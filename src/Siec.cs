// Siec.cs - odczyt i zmiana adresu IP czytnika (BS_ReadConfig/WriteConfig, przez UDP po ID albo przez TCP).
// Wzorowane na przykladzie NetworkConfig z BioStar SDK 1.x: konfiguracja jest czytana w calosci,
// zmieniane sa tylko pola adresu, maski, bramy i DHCP, potem calosc jest zapisywana z powrotem.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace CzytnikOdbic
{
    static class BSSDKSiec
    {
        [DllImport("BS_SDK.dll")] public static extern int BS_ReadConfig(int handle, int configType, ref int configSize, IntPtr data);
        [DllImport("BS_SDK.dll")] public static extern int BS_WriteConfig(int handle, int configType, int configSize, IntPtr data);
        [DllImport("BS_SDK.dll")] public static extern int BS_ReadConfigUDP(int handle, uint targetAddr, uint targetID, int configType, ref int configSize, IntPtr data);
        [DllImport("BS_SDK.dll")] public static extern int BS_WriteConfigUDP(int handle, uint targetAddr, uint targetID, int configType, int configSize, IntPtr data);
        [DllImport("BS_SDK.dll")] public static extern int BS_ReadIPConfig(int handle, IntPtr config);
        [DllImport("BS_SDK.dll")] public static extern int BS_WriteIPConfig(int handle, IntPtr config);
    }

    class KonfigSieci
    {
        public int Rodzaj;          // 0x50 BioEntry Plus / Xpass, 0x70 BioLite Net, 0x10 BioStation (tekstowa)
        public byte[] Dane;
        public int Rozmiar;
        public int OffIp;           // binarna: ip, +4 brama, +8 maska, -4 DHCP; tekstowa: ip(32), brama(32), maska(32)
        public bool Tekstowa;
        public string Ip, Brama, Maska;
        public bool Dhcp;
        public string Opis { get { return Ip + " / maska " + Maska + " / brama " + Brama + (Dhcp ? " (DHCP)" : ""); } }
    }

    static class SiecCzytnika
    {
        public const int BEPLUS_CONFIG = 0x50, BLN_CONFIG = 0x70, BS_CONFIG_TCPIP = 0x10;
        const int Bufor = 65536;

        public static string NazwaTypu(int t)
        {
            switch (t)
            {
                case 0: return "BioStation"; case 1: return "BioEntry Plus"; case 2: return "BioLite Net";
                case 3: return "Xpass"; case 4: return "D-Station"; case 5: return "X-Station"; case 6: return "BioStation T2";
                default: return "typ " + t;
            }
        }

        static int[] Rodzaje(int typ)
        {
            if (typ == 1 || typ == 3) return new[] { BEPLUS_CONFIG };
            if (typ == 2) return new[] { BLN_CONFIG };
            if (typ == 0 || typ == 4 || typ == 5 || typ == 6) return new[] { BS_CONFIG_TCPIP };
            return new[] { BEPLUS_CONFIG, BLN_CONFIG, BS_CONFIG_TCPIP };
        }

        // ---- adresy jako liczby w formacie SDK (jak IPAddress.Address: pierwszy oktet w najmlodszym bajcie) ----
        public static uint NaLiczbe(string ip) { return BitConverter.ToUInt32(IPAddress.Parse(ip).GetAddressBytes(), 0); }
        public static string ZLiczby(uint a) { return new IPAddress(BitConverter.GetBytes(a)).ToString(); }
        public static bool CzyMaska(uint a)
        {
            var b = BitConverter.GetBytes(a);
            uint m = ((uint)b[0] << 24) | ((uint)b[1] << 16) | ((uint)b[2] << 8) | b[3];
            if (m == 0 || b[0] != 255) return false;
            uint odwr = ~m; return (odwr & (odwr + 1)) == 0;   // same jedynki, potem same zera
        }
        static bool CzyPrywatny(uint a) { var b = BitConverter.GetBytes(a); return b[0] == 192 || b[0] == 10 || b[0] == 172; }

        static string Tekst(byte[] d, int off, int dl)
        {
            int n = 0; while (n < dl && d[off + n] != 0) n++;
            return Encoding.ASCII.GetString(d, off, n).Trim();
        }

        // Rozpoznaje uklad pol w odczytanej konfiguracji
        public static bool Rozpoznaj(KonfigSieci k, uint? obecny)
        {
            var d = k.Dane;
            if (k.Rodzaj == BS_CONFIG_TCPIP)
            {
                // BSIPConfig: int lanType; bool useDHCP (+3); uint port; char ip[32]; char gateway[32]; char mask[32]; ...
                if (k.Rozmiar < 12 + 96) return false;
                IPAddress t;
                string ip = Tekst(d, 12, 32), gw = Tekst(d, 44, 32), m = Tekst(d, 76, 32);
                if (!IPAddress.TryParse(ip, out t) || !IPAddress.TryParse(m, out t)) return false;
                k.Tekstowa = true; k.OffIp = 12; k.Ip = ip; k.Brama = gw; k.Maska = m; k.Dhcp = d[4] != 0;
                return true;
            }
            // BEConfigData / BEConfigDataBLN: ... bool useDHCP (+3); uint ipAddr; uint gateway; uint subnetMask; ...
            var kandydaci = new List<int>();
            if (k.Rodzaj == BEPLUS_CONFIG) kandydaci.Add(104);
            for (int o = 32; o + 12 <= Math.Min(k.Rozmiar, 1024); o += 4) if (!kandydaci.Contains(o)) kandydaci.Add(o);
            foreach (bool scisle in new[] { true, false })
                foreach (int o in kandydaci)
                {
                    uint ip = BitConverter.ToUInt32(d, o), mask = BitConverter.ToUInt32(d, o + 8);
                    if (!CzyMaska(mask) || !CzyPrywatny(ip)) continue;
                    if (scisle && obecny.HasValue && ip != obecny.Value) continue;
                    if (d[o - 4] > 1) continue;   // useDHCP to bool
                    k.OffIp = o; k.Ip = ZLiczby(ip); k.Brama = ZLiczby(BitConverter.ToUInt32(d, o + 4)); k.Maska = ZLiczby(mask); k.Dhcp = d[o - 4] == 1;
                    return true;
                }
            return false;
        }

        static string Zrzut(byte[] d, int n)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < Math.Min(n, 256); i++) sb.Append(d[i].ToString("X2")).Append(i % 32 == 31 ? " | " : " ");
            return sb.ToString();
        }

        // Odczyt: przez UDP (gdy znamy adres z wyszukiwania UDP) albo przez otwarte polaczenie TCP
        public static KonfigSieci Czytaj(Znaleziony z, out string blad)
        {
            blad = "";
            uint? obecny = null; try { obecny = NaLiczbe(z.Ip); } catch { }
            foreach (int rodzaj in Rodzaje(z.Typ))
            {
                var k = new KonfigSieci { Rodzaj = rodzaj };
                int r = Wykonaj(z, (h, udp, buf) =>
                {
                    int size = 0, wynik;
                    if (udp) wynik = BSSDKSiec.BS_ReadConfigUDP(h, z.AdrUdp, z.Id, rodzaj, ref size, buf);
                    else if (rodzaj == BS_CONFIG_TCPIP) { wynik = BSSDKSiec.BS_ReadIPConfig(h, buf); size = 256; }
                    else wynik = BSSDKSiec.BS_ReadConfig(h, rodzaj, ref size, buf);
                    if (wynik == 0)
                    {
                        if (size <= 0 || size > Bufor) size = rodzaj == BS_CONFIG_TCPIP ? 256 : 12288;
                        k.Rozmiar = size; k.Dane = new byte[size]; Marshal.Copy(buf, k.Dane, 0, size);
                    }
                    return wynik;
                });
                if (r != 0) { blad = "odczyt konfiguracji 0x" + rodzaj.ToString("X2") + ": kod " + r; continue; }
                if (Rozpoznaj(k, obecny))
                {
                    Dziennik.Log(string.Format("Konfiguracja sieci ID {0} ({1}, 0x{2:X2}, {3} B, przez {4}): {5}", z.Id, NazwaTypu(z.Typ), rodzaj, k.Rozmiar, z.AdrUdp != 0 ? "UDP" : "TCP", k.Opis));
                    return k;
                }
                Dziennik.Log("Nie rozpoznano ukladu konfiguracji ID " + z.Id + " (0x" + rodzaj.ToString("X2") + ", " + k.Rozmiar + " B): " + Zrzut(k.Dane, k.Rozmiar));
                blad = "nie rozpoznano ustawień sieci w konfiguracji czytnika (szczegóły w dzienniku)";
            }
            return null;
        }

        // Otwiera UDP albo TCP, wykonuje operacje na buforze, zamyka
        static int Wykonaj(Znaleziony z, Func<int, bool, IntPtr, int> op)
        {
            IntPtr buf = Marshal.AllocHGlobal(Bufor);
            try
            {
                for (int i = 0; i < Bufor; i++) Marshal.WriteByte(buf, i, 0);
                if (z.AdrUdp != 0)
                {
                    int hu = 0;
                    int r = BSSDK.BS_OpenInternalUDP(ref hu);
                    if (r != 0) return r;
                    try { return op(hu, true, buf); } finally { BSSDK.BS_CloseInternalUDP(hu); }
                }
                var c = Sdk.Polacz(z.Ip, z.Id);
                if (c == null) return -1;
                try { return op(c.H, false, buf); } finally { Sdk.Rozlacz(c); }
            }
            finally { Marshal.FreeHGlobal(buf); }
        }

        // Zmienia adres (maska/brama null = bez zmian). Zwraca "" gdy zapis sie udal.
        public static byte[] Zmodyfikuj(KonfigSieci k, string ip, string maska, string brama)
        {
            var d = (byte[])k.Dane.Clone();
            if (k.Tekstowa)
            {
                Action<int, string> pisz = (off, s) => { for (int i = 0; i < 32; i++) d[off + i] = 0; var b = Encoding.ASCII.GetBytes(s); Buffer.BlockCopy(b, 0, d, off, Math.Min(b.Length, 31)); };
                pisz(12, ip); if (brama != null) pisz(44, brama); if (maska != null) pisz(76, maska);
                d[4] = 0;   // bez DHCP
            }
            else
            {
                Buffer.BlockCopy(BitConverter.GetBytes(NaLiczbe(ip)), 0, d, k.OffIp, 4);
                if (brama != null) Buffer.BlockCopy(BitConverter.GetBytes(NaLiczbe(brama)), 0, d, k.OffIp + 4, 4);
                if (maska != null) Buffer.BlockCopy(BitConverter.GetBytes(NaLiczbe(maska)), 0, d, k.OffIp + 8, 4);
                d[k.OffIp - 4] = 0;   // bez DHCP
            }
            return d;
        }

        public static string Zapisz(Znaleziony z, KonfigSieci k, string ip, string maska, string brama)
        {
            var d = Zmodyfikuj(k, ip, maska, brama);
            int r = Wykonaj(z, (h, udp, buf) =>
            {
                Marshal.Copy(d, 0, buf, k.Rozmiar);
                if (udp) return BSSDKSiec.BS_WriteConfigUDP(h, z.AdrUdp, z.Id, k.Rodzaj, k.Rozmiar, buf);
                if (k.Rodzaj == BS_CONFIG_TCPIP) return BSSDKSiec.BS_WriteIPConfig(h, buf);
                return BSSDKSiec.BS_WriteConfig(h, k.Rodzaj, k.Rozmiar, buf);
            });
            Dziennik.Log(string.Format("Zmiana adresu ID {0}: {1} -> {2} (maska {3}, brama {4}), wynik zapisu: {5}", z.Id, k.Ip, ip, maska ?? k.Maska, brama ?? k.Brama, r));
            // po zmianie adresu czytnik moze zerwac polaczenie, zanim odpowie - wtedy decyduje sprawdzenie nowego adresu
            return r == 0 ? "" : "kod " + r;
        }

        // Czeka, az czytnik odezwie sie pod nowym adresem
        public static bool CzekajNaAdres(string ip, uint id, int sekund, Action<int> postep)
        {
            var koniec = DateTime.Now.AddSeconds(sekund);
            Thread.Sleep(3000);
            while (DateTime.Now < koniec)
            {
                var c = Sdk.Polacz(ip, id);
                if (c != null) { Sdk.Rozlacz(c); return true; }
                if (postep != null) postep((int)(koniec - DateTime.Now).TotalSeconds);
                Thread.Sleep(3000);
            }
            return false;
        }

        // ---- siec komputera ----
        public class SiecPC { public string Ip, Maska, Brama; }
        public static List<SiecPC> SieciKomputera()
        {
            var l = new List<SiecPC>();
            try
            {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    var p = ni.GetIPProperties();
                    var gw = p.GatewayAddresses.Select(g => g.Address).FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork);
                    foreach (var a in p.UnicastAddresses)
                        if (a.Address.AddressFamily == AddressFamily.InterNetwork && a.IPv4Mask != null)
                            l.Add(new SiecPC { Ip = a.Address.ToString(), Maska = a.IPv4Mask.ToString(), Brama = gw != null ? gw.ToString() : "" });
                }
            }
            catch { }
            return l;
        }
        public static bool WPodsieci(string ip, string siecIp, string maska)
        {
            try
            {
                uint a = NaLiczbe(ip), b = NaLiczbe(siecIp), m = NaLiczbe(maska);
                return (a & m) == (b & m);
            }
            catch { return false; }
        }
        public static SiecPC SiecDla(string ip) { return SieciKomputera().FirstOrDefault(s => WPodsieci(ip, s.Ip, s.Maska)); }

        // Czy adres jest wolny (nikt nie odpowiada na ping ani na porcie czytnika)
        public static bool Wolny(string ip)
        {
            try { using (var p = new Ping()) if (p.Send(ip, 800).Status == IPStatus.Success) return false; } catch { }
            try
            {
                using (var t = new TcpClient())
                {
                    var ar = t.BeginConnect(ip, Sdk.U.Port, null, null);
                    if (ar.AsyncWaitHandle.WaitOne(800) && t.Connected) return false;
                }
            }
            catch { }
            return true;
        }

        // Pelna zmiana adresu z kontrola; zwraca "" gdy OK, inaczej opis problemu
        public static string ZmienAdres(Znaleziony z, string nowyIp, string maska, string brama, Action<string> info)
        {
            IPAddress t;
            if (!IPAddress.TryParse(nowyIp, out t) || t.AddressFamily != AddressFamily.InterNetwork || nowyIp.Split('.').Length != 4) return "Nieprawidłowy adres: " + nowyIp;
            if (maska != null && (!IPAddress.TryParse(maska, out t) || !CzyMaska(NaLiczbe(maska)))) return "Nieprawidłowa maska: " + maska;
            if (!string.IsNullOrEmpty(brama) && !IPAddress.TryParse(brama, out t)) return "Nieprawidłowa brama: " + brama;
            if (SieciKomputera().Any(s => s.Ip == nowyIp)) return "To jest adres tego komputera.";
            if (nowyIp != z.Ip)
            {
                info("Sprawdzam, czy adres " + nowyIp + " jest wolny...");
                if (!Wolny(nowyIp)) return "Adres " + nowyIp + " jest już zajęty przez inne urządzenie w sieci.";
            }
            info("Odczytuję ustawienia czytnika ID " + z.Id + "...");
            string blad;
            var k = Czytaj(z, out blad);
            if (k == null) return "Nie udało się odczytać ustawień czytnika: " + blad;
            info("Zapisuję nowy adres " + nowyIp + "...");
            string w = Zapisz(z, k, nowyIp, maska, string.IsNullOrEmpty(brama) ? null : brama);
            info("Czekam, aż czytnik odezwie się pod adresem " + nowyIp + "...");
            if (CzekajNaAdres(nowyIp, z.Id, 90, s => info("Czekam na czytnik pod adresem " + nowyIp + " (jeszcze " + s + " s)...")))
            {
                Dziennik.Log("Czytnik ID " + z.Id + " dziala pod nowym adresem " + nowyIp);
                return "";
            }
            return "Czytnik nie odezwał się pod adresem " + nowyIp + (w.Length > 0 ? " (zapis: " + w + ")" : "") +
                   ". Sprawdź, czy adres jest w tej samej sieci co komputer.";
        }
    }
}
