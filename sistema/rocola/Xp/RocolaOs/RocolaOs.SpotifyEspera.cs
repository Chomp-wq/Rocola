// ROCOLA OS (la 59, decision D1 del dueno): SI SPOTIFY SE CAE, SUS CANCIONES ESPERAN. Clave `spotify_espera` (encendida de fabrica; con 0, como antes).
//   - Una de Spotify que no empieza a sonar (sin internet, sin sesion, Soloist trabado) ya no se tira: vuelve a su lugar de la fila. Mientras Spotify no
//     pueda, pasan primero las de tu musica (las demas siguen en su orden); con solo de Spotify en la fila, el infinito entra con tu musica.
//   - Se vuelve a probar una cada tanto (1 min, 3 min y ya nada: como mucho 45 s callada en total por cada caida) o en cuanto vuelve el internet o la
//     sesion. A los 10 minutos esperando se quitan; la pagada devuelve su credito (lo del telefono y lo del infinito no se cobro: nada).
//   - En pantalla, solo «Spotify no disponible».
using System;
using System.Runtime.CompilerServices;

namespace Rocola
{
    public partial class Form1
    {
        private partial class PastillaView
        {
            internal bool EnVuelo { get { return llegaTick != 0 && unchecked(Environment.TickCount - llegaTick) < 0; } }   // (el boleto aun vuela hacia «En cola»)
        }
        internal const string RocolaOsSpEsperaFuncion = "spotify_espera";
        internal const long RocolaOsSpEsperaTopeMs = 600000;

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsSpEsperaRegistra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsSpEsperaFuncion, DeFabrica = true,
                Que = "si Spotify se cae, sus canciones esperan en la fila (hasta 10 min) y suena antes tu musica",
                Latido = f => f.RocolaOsSpEsperaLatido(),
            });
        }

        private sealed class SpEspera { internal long Desde; }
        private static readonly ConditionalWeakTable<PlayItem, SpEspera> spEsperas = new ConditionalWeakTable<PlayItem, SpEspera>();
        private static volatile bool rocolaOsSpEsperaVa;   // (la mira la fuente desde el hilo del sonido)
        private static volatile bool rocolaOsSpSono;       // una de Spotify sono: se acabo la caida
        private long spNoHastaMs; private int spFallos; private bool spCaidaAntes, spParada;

        internal static void RocolaOsSpEsperaSono() { rocolaOsSpSono = true; }

        private static bool SpEsDeSpotify(PlayItem it) { return it != null && !it.IsVideo && it.Song != null && RocolaOsSpotify.EsUriDeCancion(it.Song.Path); }
        // ¿esta de la fila no puede sonar ahora?
        private bool RocolaOsSpEsperaBloqueada(PlayItem it)
        {
            if (!rocolaOsSpEsperaVa || !SpEsDeSpotify(it)) return false;
            string no; return Environment.TickCount64 < spNoHastaMs || !RocolaOsSpotify.PuedePedir(out no);
        }
        // g2180 (PlayNext): pone delante la primera que si puede sonar; true si ninguna puede (no se toma: esperan)
        private bool RocolaOsSpEsperaPrimero()
        {
            if (queue.Count == 0 || !RocolaOsSpEsperaBloqueada(queue[0])) return false;
            for (int i = 1; i < queue.Count; i++)
            {
                if (RocolaOsSpEsperaBloqueada(queue[i])) continue;
                PlayItem x = queue[i]; queue.RemoveAt(i); queue.Insert(0, x); RefrescaCola(); SaveState();
                return false;
            }
            spParada = true;
            return true;
        }

        // acabo la que sonaba (antes de elegir la siguiente): si era de Spotify y nunca sono, vuelve a la fila a esperar
        private bool RocolaOsSpEsperaAcabo()
        {
            RocolaOsFuenteSpotify f = reader as RocolaOsFuenteSpotify;
            PlayItem it = nowPlaying;
            if (f == null || !f.Aparta || !SpEsDeSpotify(it) || RocolaOsInfEs(it)) return false;
            long ahora = Environment.TickCount64;
            spFallos++;
            spNoHastaMs = ahora + (spFallos == 1 ? 60000 : spFallos == 2 ? 180000 : RocolaOsSpEsperaTopeMs);
            spEsperas.GetValue(it, k => new SpEspera { Desde = ahora });
            queue.Insert(0, it);
            RefrescaCola();
            RocolaOs.Apunta(RocolaOsSpEsperaFuncion, "«" + (it.Song.Title ?? "") + "» no empezo: espera en la fila (fallo " + spFallos + "); creditos " + credits);
            ShowToast(RocolaOsSpDisp.AvisoCorto, System.Drawing.Color.FromArgb(200, 130, 35));
            return true;
        }

        private void RocolaOsSpEsperaLatido()
        {
            rocolaOsSpEsperaVa = RocolaOs.Encendida(RocolaOsSpEsperaFuncion) && RocolaOsSpotify.Encendido;
            if (!rocolaOsSpEsperaVa) return;
            long ahora = Environment.TickCount64;
            // volvio el internet o la sesion, o una ya sono: se puede probar ya
            RocolaOsSpotifyEstado e = RocolaOsSpotify.Estado;
            bool caida = RocolaOsRedVigila.SinInternet || !e.Ws || !e.Sesion;
            if (rocolaOsSpSono || (spCaidaAntes && !caida)) { rocolaOsSpSono = false; spFallos = 0; spNoHastaMs = 0; }
            spCaidaAntes = caida;
            // las que llevan 10 minutos sin poder sonar se quitan (la pagada devuelve su credito)
            bool quito = false;
            for (int i = queue.Count - 1; i >= 0; i--)
            {
                PlayItem it = queue[i];
                if (!SpEsDeSpotify(it)) continue;
                SpEspera m;
                if (!RocolaOsSpEsperaBloqueada(it)) { if (spFallos == 0) spEsperas.Remove(it); continue; }
                if (!spEsperas.TryGetValue(it, out m)) { spEsperas.Add(it, new SpEspera { Desde = ahora }); continue; }
                if (ahora - m.Desde < RocolaOsSpEsperaTopeMs) continue;
                queue.RemoveAt(i); quito = true;
                bool pagada = !RocolaOsTfNoDevuelve(it) && !RocolaOsInfEs(it);
                RocolaOs.Apunta(RocolaOsSpEsperaFuncion, "«" + (it.Song.Title ?? "") + "» espero 10 minutos: se quita" + (pagada ? " y devuelve su credito" : ""));
                if (pagada) RocolaOsSpotifyDevuelve();
            }
            if (quito) { RefrescaCola(); SaveState(); }
            // estaban todas esperando y ya se puede con alguna (o entro tu musica): sigue
            if (nowPlaying != null || queue.Count == 0) spParada = false;
            else if (spParada && !RocolaOsSpEsperaPrimero()) { spParada = false; PlayNext(); }
        }
    }
}
