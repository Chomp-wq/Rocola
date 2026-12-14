// `rocola-xp --prueba-adelanta-cursor` (la 55, B18, 14-12-2026; RocolaOs.AdelantaCursor.cs): que con la rocola callada la cancion en la que se
// queda quieto el cursor se pida una sola vez, que se deje si el cursor se mueve, si empieza a sonar algo o si las caratulas no sueltan el
// disco, que una leida no se repita en 10 minutos, y el renglon de la bitacora. Usa una carpeta temporal propia (no necesita ROCOLA_OS ni
// datos) y la borra al acabar. Que de verdad se abra mas deprisa solo se ve en el A4 (el renglon «cancion: abierta en ... ms»).
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsAdelantaCursorPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-adelanta-cursor", Corre); }   // (con hilos: espera al reloj)

        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }

        private static int Corre(string[] a)
        {
            string dir = Path.Combine(Path.GetTempPath(), "rocola-adelanta-cursor-" + Guid.NewGuid().ToString("N"));
            try { Directory.CreateDirectory(dir); Decide(); Reloj(); Lectura(dir); Renglon(dir); }
            catch (Exception ex) { Si("sin excepciones (" + ex.GetType().Name + ": " + ex.Message + ")", false); }
            finally { RocolaOsAdelantaCursor.Reinicia(); try { Directory.Delete(dir, true); } catch { } }
            Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

        private static void Decide()
        {
            Console.WriteLine("== cuando se lee");
            Si("sin Rocola OS no se lee", !RocolaOsAdelantaCursor.Toca(false, true, "/m/a.mp3"));
            Si("con algo sonando o en la cola no se lee (la siguiente ya la lee XP)", !RocolaOsAdelantaCursor.Toca(true, false, "/m/a.mp3"));
            Si("sin archivo no se lee", !RocolaOsAdelantaCursor.Toca(true, true, null) && !RocolaOsAdelantaCursor.Toca(true, true, ""));
            Si("solo un MP3 (lo demas no se abre desde la memoria)", !RocolaOsAdelantaCursor.Toca(true, true, "/m/a.wma") && RocolaOsAdelantaCursor.Toca(true, true, "/m/A.MP3"));
        }

        // espera hasta 'ms' a que la lista tenga 'n'
        private static void Espera(List<string> l, int n, int ms)
        {
            int t0 = Environment.TickCount;
            while (unchecked(Environment.TickCount - t0) < ms) { lock (l) { if (l.Count >= n) return; } Thread.Sleep(20); }
        }
        private static string Junta(List<string> l) { lock (l) return string.Join(",", l.ToArray()); }

        private static void Reloj()
        {
            Console.WriteLine("== el cursor quieto");
            RocolaOsAdelantaCursor.Reinicia();
            RocolaOsAdelantaCursor.QuietoMs = 150;
            List<string> l = new List<string>();
            bool suyo = true;
            Action<string, int> a = delegate (string r, int mio) { lock (l) { l.Add(Path.GetFileNameWithoutExtension(r)); if (!RocolaOsAdelantaCursor.Sigue(mio)) suyo = false; } };

            RocolaOsAdelantaCursor.Cursor("/m/a.mp3", a); Thread.Sleep(60);
            RocolaOsAdelantaCursor.Cursor("/m/a.mp3", a);   // se vuelve a pintar la misma: sigue contando
            Espera(l, 1, 2000); Thread.Sleep(300);
            Si("quieto en la misma cancion: se pide una vez (" + Junta(l) + ")", Junta(l) == "a" && suyo);

            RocolaOsAdelantaCursor.Cursor("/m/a.mp3", a); Thread.Sleep(400);
            Si("pintar otra vez la misma no la vuelve a pedir", Junta(l) == "a");

            RocolaOsAdelantaCursor.Cursor("/m/b.mp3", a); Thread.Sleep(40);
            RocolaOsAdelantaCursor.Cursor("/m/c.mp3", a);
            Espera(l, 2, 2000); Thread.Sleep(300);
            Si("si el cursor pasa de largo solo cuenta donde se queda (" + Junta(l) + ")", Junta(l) == "a,c");

            RocolaOsAdelantaCursor.Cursor("/m/d.mp3", a); Thread.Sleep(40);
            RocolaOsAdelantaCursor.Cursor(null, a);   // empezo a sonar algo, o el cursor quedo en un video
            Thread.Sleep(500);
            Si("si antes del plazo empieza a sonar algo, no se pide", Junta(l) == "a,c");
            RocolaOsAdelantaCursor.Reinicia();
        }

        private static string Archivo(string dir, string nombre, int bytes)
        {
            string f = Path.Combine(dir, nombre);
            byte[] b = new byte[bytes];
            for (int i = 0; i < b.Length; i++) b[i] = (byte)(i * 7 + 1);
            File.WriteAllBytes(f, b);
            return f;
        }

        private static void Lectura(string dir)
        {
            Console.WriteLine("== la lectura");
            RocolaOsAdelantaCursor.Reinicia();
            string f = Archivo(dir, "una.mp3", 300 * 1024), g = Archivo(dir, "otra.mp3", 300 * 1024);
            Func<string, long, bool> cabe = delegate (string r, long n) { return true; };
            Func<bool> callada = delegate { return true; };
            RocolaOsAdelantaCursor.Cursor(f, delegate (string r, int m) { });
            int mio = RocolaOsAdelantaCursor.Gen;

            long n1 = RocolaOsAdelantaCursor.Lee(f, mio, cabe, false, callada, null);
            Si("la lee entera (" + n1 + " bytes) y queda apuntada", n1 == 300 * 1024 && RocolaOsAdelantaCursor.LeidaHacePoco(f) && !RocolaOsAdelantaCursor.LeidaHacePoco(g));
            long n1b = RocolaOsAdelantaCursor.Lee(f, mio, cabe, true, callada, delegate (Func<bool> fuera) { return true; });
            Si("en un disco duro, a trozos con pausa, tambien entera", n1b == 300 * 1024);

            Si("si no cabria en memoria, no se lee", RocolaOsAdelantaCursor.Lee(g, mio, delegate (string r, long n) { return false; }, false, callada, null) == -1);
            Si("si ya suena algo, no se lee", RocolaOsAdelantaCursor.Lee(g, mio, cabe, false, delegate { return false; }, null) == -1);

            int veces = 0;
            long n2 = RocolaOsAdelantaCursor.Lee(g, mio, cabe, false, delegate { return ++veces < 3; }, null);
            Si("si empieza a sonar algo a media lectura, se deja y no cuenta como leida", n2 == -1 && veces >= 3 && !RocolaOsAdelantaCursor.LeidaHacePoco(g));

            Si("si las caratulas no sueltan el disco, se deja", RocolaOsAdelantaCursor.Lee(g, mio, cabe, false, callada, delegate (Func<bool> fuera) { return false; }) == -1);

            RocolaOsAdelantaCursor.Cursor(g, delegate (string r, int m) { });   // el cursor se movio
            Si("si el cursor se movio, la lectura de la anterior se deja", RocolaOsAdelantaCursor.Lee(f, mio, cabe, false, callada, null) == -1);

            int antes = RocolaOsAdelantaCursor.RepiteMs;
            RocolaOsAdelantaCursor.RepiteMs = 0;
            Si("pasados los 10 minutos se puede volver a leer", !RocolaOsAdelantaCursor.LeidaHacePoco(f));
            RocolaOsAdelantaCursor.RepiteMs = antes;
            RocolaOsAdelantaCursor.Reinicia();
        }

        private static void Renglon(string dir)
        {
            Console.WriteLine("== el renglon de la bitacora");
            RocolaOsAdelantaCursor.Reinicia();
            string f = Archivo(dir, "pedida.mp3", 70 * 1024);
            RocolaOsAdelantaCursor.Cursor(f, delegate (string r, int m) { });
            RocolaOsAdelantaCursor.Lee(f, RocolaOsAdelantaCursor.Gen, null, false, null, null);
            string r1 = RocolaOsAdelantaCursor.Renglon(85, f, 12, 3);
            Console.WriteLine("      " + r1);
            Si("la que el cursor leyo lo dice", r1 == "cancion: abierta en 85 ms (el cursor la habia leido de antemano); en memoria hasta ahora: 12 de la lectura por adelantado y 3 leidas al abrir");
            string r2 = RocolaOsAdelantaCursor.Renglon(420, Path.Combine(dir, "otra.mp3"), 0, 1);
            Si("otra no", r2 == "cancion: abierta en 420 ms; en memoria hasta ahora: 0 de la lectura por adelantado y 1 leidas al abrir");
            Si("sin cancion (un video) tampoco truena", RocolaOsAdelantaCursor.Renglon(5, null, 0, 0).StartsWith("cancion: abierta en 5 ms;", StringComparison.Ordinal));
            RocolaOsAdelantaCursor.Reinicia();
        }
    }
}
