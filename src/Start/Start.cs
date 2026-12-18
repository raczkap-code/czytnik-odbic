// Start.cs - staly plik startowy CzytnikOdbic.exe (od 2.11).
//
// Ten plik NIE jest aktualizowany w placowkach (antywirusy blokowaly program, ktory podmienial wlasny exe).
// Wybiera wersje programu z folderu wersje (Wersje.cs) i uruchamia ja z biblioteki CzytnikOdbic.Logika.dll:
// publiczna klasa CzytnikOdbic.Wejscie, metoda "public static int Uruchom(string[] args)".
// Zmiana tej umowy albo tego pliku wymaga ponownej instalacji z pelnej paczki we wszystkich placowkach.
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

[assembly: AssemblyTitle("Czytnik odbic")]
[assembly: AssemblyProduct("Czytnik odbic")]
[assembly: AssemblyCompany("CUW Bytom")]
[assembly: AssemblyCopyright("CUW Bytom 2026")]
[assembly: AssemblyDescription("Odczyt odbic kart z czytnikow Suprema - plik startowy")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace CzytnikOdbic.Start
{
    static class Start
    {
        const string Tytul = "Czytnik odbić";

        [STAThread]
        static int Main(string[] args)
        {
            string folder = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(new[] { '\\', '/' });
            Version v;
            try { v = Wersje.WybierzPrzyStarcie(folder); }
            catch (Exception e) { Log(folder, "Start: blad wyboru wersji: " + e.Message); v = Wersje.Wybierz(folder); }

            if (v == null)
            {
                bool zZip = folder.StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase);
                MessageBox.Show(zZip
                    ? "Najpierw rozpakuj archiwum:\nkliknij plik ZIP prawym przyciskiem → Wyodrębnij wszystkie → wpisz C:\\Odbicia → Wyodrębnij.\nPotem uruchom CzytnikOdbic.exe z folderu C:\\Odbicia."
                    : "Brak plików programu (folder „wersje” w " + folder + ").\nRozpakuj ponownie pełną paczkę Czytnik-odbic-pelny.zip do tego folderu.",
                    Tytul, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return 1;
            }

            string dll = Path.Combine(Wersje.FolderWersji(folder, v), Wersje.Biblioteka);
            try
            {
                var asm = Assembly.LoadFrom(dll);
                var typ = asm.GetType("CzytnikOdbic.Wejscie", true);
                var m = typ.GetMethod("Uruchom", BindingFlags.Public | BindingFlags.Static);
                return (int)m.Invoke(null, new object[] { args });
            }
            catch (Exception e)
            {
                var b = (e is TargetInvocationException && e.InnerException != null) ? e.InnerException : e;
                Log(folder, "Start: wersja " + v + " nie uruchomila sie: " + b.GetType().Name + ": " + b.Message);
                if (Wersje.WProbie(folder, v))
                {
                    // nowa wersja na probie - wracamy do poprzedniej i uruchamiamy ja w nowym procesie
                    try
                    {
                        Wersje.Odrzuc(folder, v);
                        if (Wersje.Wybierz(folder) != v)
                        {
                            Process.Start(new ProcessStartInfo(Path.Combine(folder, "CzytnikOdbic.exe"), "/restart") { UseShellExecute = false, WorkingDirectory = folder });
                            return 1;
                        }
                    }
                    catch (Exception e2) { Log(folder, "Start: powrot do poprzedniej wersji nie udal sie: " + e2.Message); }
                }
                MessageBox.Show("Nie mogę uruchomić programu (wersja " + v + "):\n" + b.Message +
                    "\n\nJeśli to się powtarza, rozpakuj ponownie pełną paczkę Czytnik-odbic-pelny.zip do folderu " + folder + ".",
                    Tytul + " v" + v, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }

        // Wpis do dziennika programu w tym samym formacie co Dziennik.Log.
        static void Log(string folder, string t)
        {
            try { File.AppendAllText(Path.Combine(folder, "dziennik.txt"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + t + Environment.NewLine, Encoding.UTF8); }
            catch (Exception) { }
        }
    }
}
