// Potwierdzenie.cs - potwierdzenie startu po aktualizacji.
// Program od wersji 2.10 sam sie nie aktualizuje, ale wersje 2.9 i starsze moga jeszcze zaktualizowac go do 2.10.
// Straznik wersji 2.9 czeka 5 minut na plik uruchomiono_ok.txt z numerem nowej wersji i bez niego cofa aktualizacje
// (blokuje wersje i przywraca 2.9). Dlatego ten plik musi byc nadal zapisywany - nie zmieniac nazwy pliku ani formatu.
using System;
using System.IO;
using System.Reflection;

namespace CzytnikOdbic
{
    static class Potwierdzenie
    {
        public const string PlikOk = "uruchomiono_ok.txt";

        // Zapisuje wersje z metadanych exe - to samo zrodlo, z ktorego straznik 2.9 czyta wersje paczki.
        public static void Potwierdz(string folder)
        {
            File.WriteAllText(Path.Combine(folder, PlikOk), WersjaProgramu().ToString());
        }

        // Wersja dzialajacego programu z AssemblyVersion (Major.Minor).
        public static Version WersjaProgramu()
        {
            var v = Assembly.GetExecutingAssembly().GetName().Version;
            return new Version(v.Major, v.Minor);
        }
    }
}
