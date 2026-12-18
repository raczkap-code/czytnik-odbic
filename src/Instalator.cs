// Instalator.cs - instalacja nowej wersji z paczki ZIP pobranej przez uzytkownika (od 2.11).
// Program sam niczego nie pobiera. Z paczki bierze tylko biblioteke CzytnikOdbic.Logika.dll
// (oraz WERSJE.txt i Instrukcja.pdf) i zapisuje ja w nowym folderze wersje\X.Y. Plik CzytnikOdbic.exe
// i biblioteki czytnika (BS_SDK.dll itd.) nie sa nigdy podmieniane - nawet gdy paczka je zawiera (pelna paczka).
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using CzytnikOdbic.Start;

namespace CzytnikOdbic
{
    static class Instalator
    {
        public const string NazwaZestawu = "CzytnikOdbic.Logika";
        public const string PlikPoAktualizacji = "zaktualizowano.txt";   // poprzednia wersja - dymek po ponownym starcie

        // Instaluje wersje z paczki. Zwraca zainstalowana wersje; przy bledzie rzuca wyjatek z komunikatem dla uzytkownika.
        public static Version Zainstaluj(string zip, string folderProgramu, Version biezaca)
        {
            biezaca = Wersje.Normalizuj(biezaca);
            string katalog = Path.Combine(folderProgramu, Wersje.Katalog);
            string tmp = Path.Combine(katalog, "_nowa_" + Guid.NewGuid().ToString("N"));
            try
            {
                using (var arch = ZipFile.OpenRead(zip))
                {
                    var dll = arch.Entries.Where(e => e.Name.Equals(Wersje.Biblioteka, StringComparison.OrdinalIgnoreCase))
                                          .OrderByDescending(e => e.FullName.Length).FirstOrDefault();
                    if (dll == null) throw new Exception("To nie jest paczka aktualizacji programu Czytnik odbić (brak pliku " + Wersje.Biblioteka + ").\nWybierz plik Czytnik-odbic-aktualizacja-v….zip z folderu Pobrane.");
                    Directory.CreateDirectory(tmp);
                    dll.ExtractToFile(Path.Combine(tmp, Wersje.Biblioteka), true);
                    foreach (var nazwa in new[] { "WERSJE.txt", "Instrukcja.pdf" })
                    {
                        var e = arch.Entries.FirstOrDefault(x => x.Name.Equals(nazwa, StringComparison.OrdinalIgnoreCase));
                        if (e != null) e.ExtractToFile(Path.Combine(tmp, nazwa), true);
                    }
                }

                AssemblyName an;
                try { an = AssemblyName.GetAssemblyName(Path.Combine(tmp, Wersje.Biblioteka)); }
                catch (Exception) { throw new Exception("Plik " + Wersje.Biblioteka + " w paczce jest uszkodzony. Pobierz paczkę jeszcze raz."); }
                var nowa = Wersje.Normalizuj(an.Version);
                if (nowa <= biezaca)
                    throw new Exception("Ta paczka zawiera wersję " + nowa + ", a działa już wersja " + biezaca + ".\nPobierz najnowszą paczkę aktualizacji.");

                string cel = Wersje.FolderWersji(folderProgramu, nowa);
                if (Directory.Exists(cel)) Directory.Delete(cel, true);
                Directory.Move(tmp, cel);

                // historia zmian i instrukcja tez w folderze programu (menu "Instrukcja obslugi")
                foreach (var nazwa in new[] { "WERSJE.txt", "Instrukcja.pdf" })
                {
                    string z = Path.Combine(cel, nazwa);
                    if (File.Exists(z)) try { File.Copy(z, Path.Combine(folderProgramu, nazwa), true); } catch (Exception) { }
                }

                Wersje.UsunOdrzucenie(folderProgramu, nowa);
                Wersje.ZapiszProbe(folderProgramu, nowa);
                File.WriteAllText(Path.Combine(folderProgramu, PlikPoAktualizacji), biezaca.ToString(), Encoding.UTF8);
                Sprzataj(folderProgramu, biezaca, nowa);
                return nowa;
            }
            catch (InvalidDataException)   // ZIP uszkodzony, niepelny albo to inny plik
            {
                throw new Exception("Plik " + Path.GetFileName(zip) + " jest uszkodzony albo nie został pobrany do końca. Pobierz paczkę jeszcze raz.");
            }
            catch (IOException e)   // zepsute dane w paczce (Mono) albo blad zapisu, np. antywirus blokuje folder
            {
                throw new Exception("Nie udało się rozpakować paczki " + Path.GetFileName(zip) + " (" + e.Message + ").\nPobierz paczkę jeszcze raz. Jeśli to się powtarza, poproś informatyka o sprawdzenie, czy antywirus nie blokuje folderu programu.");
            }
            finally
            {
                try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch (Exception) { }
            }
        }

        // Zostawia tylko dzialajaca (na wypadek powrotu) i nowa wersje.
        static void Sprzataj(string folderProgramu, Version biezaca, Version nowa)
        {
            string k = Path.Combine(folderProgramu, Wersje.Katalog);
            foreach (var d in Directory.GetDirectories(k))
            {
                Version v;
                if (!Version.TryParse(Path.GetFileName(d), out v)) { if (Path.GetFileName(d).StartsWith("_nowa_")) try { Directory.Delete(d, true); } catch (Exception) { } continue; }
                v = Wersje.Normalizuj(v);
                if (v != biezaca && v != nowa) try { Directory.Delete(d, true); } catch (Exception) { }
            }
        }
    }
}
