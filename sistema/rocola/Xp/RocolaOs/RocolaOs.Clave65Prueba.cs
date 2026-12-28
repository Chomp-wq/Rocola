// ROCOLA OS (la 65, J-2): `rocola-xp --prueba-clave65`: la clave de la casilla guardada en el disco es SIEMPRE la que se armaria en ese momento
// (RocolaOsParedGenerosClaveArma), con todo lo que la mueve cambiando al azar (el dia, la tabla de los nuevos, el alto del rotulo, los cubos, las
// listas de la pared, la portada y la carpeta del disco); y lo que cuesta preguntarla de una y de otra forma. Sale con 0 si no hay mal.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsClave65Prueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-clave65", delegate(string[] a) { return Form1.RocolaOsClave65Corre(); }); }
    }
    public partial class Form1
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference RocolaOsClave65Letra(Album a, int i)
        {
            RocolaOsPgLetra l = new RocolaOsPgLetra { Pastillas = new Dictionary<Album, string> { { a, "genero " + i } } };
            rocolaOsPgVista = new[] { l }; RocolaOsParedGenerosClave(a, a.Folder); return new WeakReference(l);
        }
        internal static int RocolaOsClave65Corre()
        {
            const int N = 36; Random az = new Random(65); int bien = 0, mal = 0, distintas = 0; DateTime dia = new DateTime(2026, 12, 28);
            RocolaOsFv2NuevoTabla.CargaPrueba(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "rocola-clave65-" + Environment.ProcessId + ".txt"));
            Album[] ds = new Album[N];
            for (int i = 0; i < N; i++) { ds[i] = new Album { Folder = "/rocola/musica/Artista numero " + i + "/Un disco con el nombre largo " + i, IsTop = i % 9 == 0, CoverPath = "/p/" + i + ".jpg" }; }
            RocolaOsFv2NuevoTabla.PonHoy(dia); RocolaOsFv2NuevoTabla.Visto(ds[1].Folder, RocolaOsFv2NuevoTabla.DiaDe(dia), RocolaOsFv2NuevoTabla.DiaDe(dia), true);
            RocolaOsPgLetra[] vista0 = rocolaOsPgVista; int alto0 = RocolaOsFv2.AltoActual; bool cubos0 = RocolaOsViva.Cubos; string[] antes = new string[N];
            Action listas = delegate
            {
                Dictionary<Album, string> p = new Dictionary<Album, string>(); foreach (Album d in ds) if (az.Next(3) > 0) p[d] = "genero " + az.Next(5);
                rocolaOsPgVista = az.Next(5) == 0 ? null : new[] { new RocolaOsPgLetra { Pastillas = p } }; rocolaOsPgClaves.Clear();
            };
            try
            {
                for (int v = 0; v < 20000; v++)
                {
                    switch (az.Next(40))
                    {
                        case 0: listas(); break;
                        case 1: dia = dia.AddDays(az.Next(-3, 5)); RocolaOsFv2NuevoTabla.PonHoy(dia); break;
                        case 2: { int h = RocolaOsFv2NuevoTabla.DiaDe(dia); RocolaOsFv2NuevoTabla.Visto(ds[az.Next(N)].Folder, h, h - az.Next(90), true); break; }
                        case 3: RocolaOsFv2.AltoActual = az.Next(3) == 0 ? 0 : 44 + az.Next(4); break;
                        case 4: RocolaOsViva.Cubos = az.Next(2) == 0; break;
                        case 5: ds[az.Next(N)].CoverPath = "/p/" + az.Next(9999) + ".jpg"; break;
                        case 6: { int i = az.Next(N); ds[i].Folder = "/rocola/musica/Otro " + az.Next(9999); break; }
                        case 7: if (az.Next(20) == 0) RocolaOsFv2NuevoTabla.Reinicia(); break;
                    }
                    for (int i = 0; i < N; i++)
                    {
                        Album d = ds[i]; string xp = d.IsTop ? (d.KeyFrom != d.CoverPath ? (d.KeyFrom = d.CoverPath) == null ? null : (d.KeyCache = d.Folder + "|" + d.CoverPath) : d.KeyCache) : d.Folder;
                        string r = RocolaOsParedGenerosClave(d, xp), q = RocolaOsParedGenerosClaveArma(d, xp);
                        if (r == q) bien++; else { mal++; if (mal < 6) Console.WriteLine("MAL vuelta " + v + " disco " + i + ": «" + r + "» y era «" + q + "»"); }
                        if (r != antes[i]) { distintas++; antes[i] = r; }
                    }
                }
                // lo guardado en un disco TUYO no deja viva la letra que la pared ya solto (con miles de discos del catalogo cada una)
                WeakReference[] idas = new WeakReference[8]; Album[] mios = new Album[8];
                for (int i = 0; i < idas.Length; i++) { mios[i] = new Album { Folder = "/rocola/musica/mio " + i }; idas[i] = RocolaOsClave65Letra(mios[i], i); }
                rocolaOsPgVista = null; rocolaOsPgClaves.Clear(); GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                int vivas = 0; foreach (WeakReference w in idas) if (w.IsAlive) vivas++;
                if (vivas == 0) bien++; else { mal++; Console.WriteLine("MAL " + vivas + " de " + idas.Length + " letras soltadas siguen en la memoria"); }
                GC.KeepAlive(mios);
                rocolaOsPgVista = null; listas(); while (rocolaOsPgVista == null) listas(); RocolaOsFv2.AltoActual = 58; RocolaOsViva.Cubos = true;
                double[] ns = new double[2]; int nada = 0;
                for (int vez = 0; vez < 10; vez++)
                    for (int c = 0; c < 2; c++)
                    {
                        long t0 = Stopwatch.GetTimestamp();
                        for (int v = 0; v < 2000; v++) foreach (Album d in ds) { string k = c == 0 ? RocolaOsParedGenerosClaveArma(d, d.KeyCache ?? d.Folder) : RocolaOsParedGenerosClave(d, d.KeyCache ?? d.Folder); nada += k.Length; }
                        double x = Stopwatch.GetElapsedTime(t0).TotalMilliseconds * 1e6 / (2000.0 * N); ns[c] = vez == 0 ? x : Math.Min(ns[c], x);
                    }
                Console.WriteLine("por casilla: armarla " + ns[0].ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " ns, guardada " + ns[1].ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " ns" + (nada == 0 ? "." : ""));
            }
            finally { rocolaOsPgVista = vista0; RocolaOsFv2.AltoActual = alto0; RocolaOsViva.Cubos = cubos0; rocolaOsPgClaves.Clear(); }
            Console.WriteLine("clave65: " + bien + " bien y " + mal + " mal (" + distintas + " cambios de clave)");
            return mal == 0 && distintas > 1000 ? 0 : 1;
        }
    }
}
