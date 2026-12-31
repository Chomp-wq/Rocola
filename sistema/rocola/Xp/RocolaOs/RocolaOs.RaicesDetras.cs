// LAS CARPETAS DE MUSICA SE MIRAN DETRAS (la 70). Dos funciones del latido («dueno», para la papelera de la musica, y «telefono_ideas», para saber donde se suben
// canciones) preguntaban cada 10 s, en el hilo de la pantalla, si las carpetas de musica existen: es lo unico del disco de la musica que la pantalla tocaba sin que nadie
// pidiera nada (medido), y con ese disco ocupado (guardar, copiar, leer otra cancion) se quedaba quieta lo que el disco tardara: en el bar, 105 y 21 latidos lentos en 15 dias,
// de 58 ms de mediana y hasta 1,8 s. Ahora la pantalla solo apunta que carpetas hay puestas y un hilo fijo (RocolaOsHiloFijo) las mira; las dos funciones leen lo
// ultimo que se supo. Una mirada a la vez: con el disco atorado no se amontonan. Lo que alguien pide (F5, la papelera, los ajustes) sigue mirando en el momento.
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        internal const int RocolaOsRaicesCadaMs = 10000;
        private static readonly RocolaOsHiloFijo rocolaOsRaicesHilo = new RocolaOsHiloFijo("carpetas-musica");
        private int rocolaOsRaicesMirando; private long rocolaOsRaicesMs = long.MinValue / 2;

        // (hilo de la pantalla, desde los dos latidos: el primero que llega lo pide)
        private void RocolaOsRaicesLatido()
        {
            long t = Environment.TickCount64;
            if (t - rocolaOsRaicesMs < RocolaOsRaicesCadaMs || Interlocked.CompareExchange(ref rocolaOsRaicesMirando, 1, 0) != 0) return;
            rocolaOsRaicesMs = t;
            try
            {
                string[] puestas = new string[1 + extraMusicDirs.Count]; extraMusicDirs.CopyTo(puestas, 1);   // (la lista de carpetas solo se toca en la pantalla)
                rocolaOsRaicesHilo.Encarga(delegate
                {
                    try
                    {
                        puestas[0] = MusicFolder;   // (tambien mira el disco: solo depende de la carpeta de datos)
                        List<string> hay = RocolaOsRaicesDe(puestas);
                        RocolaOsPapeleraMusica.Raices = hay.ToArray();
                        string d, motivo = RocolaOsMusicaDestinoCache(hay, out d);
                        RocolaOsTelefonoIdeas.PonDestino(d, motivo);
                    }
                    finally { Volatile.Write(ref rocolaOsRaicesMirando, 0); }
                });
            }
            catch (Exception ex) { Volatile.Write(ref rocolaOsRaicesMirando, 0); RocolaOs.Falla("carpetas-musica", "mirarlas detras", ex); }
        }
        // lo mismo que AllMusicRoots (Codigo/Form1.Datos.cs) con la lista ya en la mano: las que existen, en su orden, sin las que estan dentro de otra
        internal static List<string> RocolaOsRaicesDe(string[] puestas)
        {
            List<string> cand = new List<string>(), raices = new List<string>();
            foreach (string p in puestas) try { if (Directory.Exists(p)) cand.Add(p); } catch { }
            for (int i = 0; i < cand.Count; i++)
            {
                bool dentro = false;
                for (int j = 0; j < cand.Count && !dentro; j++) dentro = j != i && PathInside(cand[i], cand[j]) && (!PathInside(cand[j], cand[i]) || j < i);
                if (!dentro) raices.Add(cand[i]);
            }
            return raices;
        }
    }

    // rocola-xp --prueba-raices-detras: con carpetas de verdad, 10 casos con lo que debe salir (la regla de AllMusicRoots)
    internal static class RocolaOsRaicesDetrasPrueba
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-raices-detras", Corre); }
        private static int Corre(string[] a)
        {
            int bien = 0, mal = 0; string b = Path.Combine(Path.GetTempPath(), "raices-" + Environment.ProcessId);
            foreach (string d in new[] { "musica/a", "musica2", "MUSICA3", "otra/dentro/mas" }) Directory.CreateDirectory(Path.Combine(b, d));
            string[][] casos = { new[] { "musica" }, new[] { "musica", "musica2" }, new[] { "musica", "" }, new[] { "musica", "musica/a", "musica2" }, new[] { "no-esta", "musica2" }, new[] { "musica", "musica" },
                new[] { "musica/", "musica" }, new[] { "no-esta" }, new[] { "otra/dentro", "otra", "otra/dentro/mas", "musica" }, new[] { "MUSICA3", "musica2", "no", "musica2/" } };
            string[] espera = { "musica", "musica|musica2", "", "musica|musica2", "musica2", "musica", "musica/", "", "otra|musica", "MUSICA3|musica2" };
            for (int i = 0; i < casos.Length; i++)
            {
                string[] p = Array.ConvertAll(casos[i], x => x.Length == 0 ? b : b + "/" + x);
                string sale = string.Join("|", Form1.RocolaOsRaicesDe(p).ConvertAll(x => x.Length <= b.Length ? "" : x.Substring(b.Length + 1)));
                bool ok = sale == espera[i]; if (ok) bien++; else mal++;
                Console.WriteLine((ok ? "BIEN  " : "MAL   ") + string.Join(" + ", casos[i]) + " -> «" + sale + "»");
            }
            try { Directory.Delete(b, true); } catch { }
            Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal"); return mal == 0 ? 0 : 1;
        }
    }
}
