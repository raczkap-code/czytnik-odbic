// instaluj.cs - wywoluje Instalator.Zainstaluj z podanej biblioteki programu (zamiast okna wyboru pliku).
// Uzycie: mono instaluj.exe <CzytnikOdbic.Logika.dll> <paczka.zip> <folder programu> <dzialajaca wersja>
using System; using System.Reflection;
class P{ static int Main(string[] a){ // inst.exe dll zip folder biezaca
  var t=Assembly.LoadFrom(a[0]).GetType("CzytnikOdbic.Instalator",true);
  try{ var v=t.GetMethod("Zainstaluj",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).Invoke(null,new object[]{a[1],a[2],Version.Parse(a[3])}); Console.WriteLine("ZAINSTALOWANO "+v); return 0;}
  catch(TargetInvocationException e){ Console.WriteLine("ODMOWA: "+e.InnerException.Message); return 1;} } }
