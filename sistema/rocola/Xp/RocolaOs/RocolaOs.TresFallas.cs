// (la 59, punto 26 de planes-59/ERRORES-59.md) LA MUSICA YA NO SE QUEDA CALLADA TRAS 3 FALLAS SEGUIDAS. Cuando fallan tres canciones seguidas al
// sonar (Output_PlaybackStopped de Codigo/Form1.Sonido.cs: cada una devuelve su credito y avisa), XP deja de pasar a la siguiente «para no
// ciclar»: pone nowPlaying = null y no hace nada mas. Lo pagado se quedaba esperando en la cola hasta que alguien echara otra moneda o saltara,
// y como no se guardaba el estado vivo, tras un reinicio la que fallo volvia a sonar (gratis: su credito ya se habia devuelto). Ahora (gancho
// g1780, en esa misma linea):
//   - se guarda el estado vivo al momento (ya sin la que fallo; los creditos devueltos quedan guardados);
//   - si queda algo en la cola y nada suena, a los 45 s se sigue con la siguiente (PlayNext, lo mismo que hace XP con una o dos fallas). Si esa
//     tambien falla, devuelve su credito como siempre y se vuelve a esperar 45 s: nunca cicla deprisa, y lo pagado acaba sonando en cuanto algo
//     sirve (con una que termina bien, la cuenta de fallas vuelve a cero, como siempre).
// Si mientras tanto alguien pide otra (con nada sonando, empieza sola, como siempre) o la cola se queda vacia, ya no hace nada. Lo mira el latido
// de la cadena de sonido (va siempre, tambien sin ROCOLA_OS: es «del sonido»; RocolaOs.CadenaNueva.cs), en el hilo de la pantalla.
// Y SI SE VA LA LUZ EN ESA ESPERA (gancho g1781, en RestoreState de Codigo/Form1.Datos.cs): el estado guardado trae la cola y nada sonando. XP
// la dejaba esperando callada (solo reanudaba «lo que sonaba»); ahora, al reabrir, sigue la siguiente de la cola igual que cuando reanuda lo
// que sonaba («Reanudando la musica»). Lo mismo si lo que sonaba ya no esta en la biblioteca (su credito ya se devolvio ahi). Tras reabrir la
// cuenta de fallas empieza de cero: si vuelven a fallar tres, otra vez la espera; nunca cicla deprisa.
// Para las pruebas, ROCOLA_CN_FALLA_LEER (RocolaOs.CadenaNueva.cs, RocolaOs.CadenaNuevaMp3.cs) hace fallar al leer las MP3 que se digan, y
// ROCOLA_TRES_FALLAS_MS cambia los 45 s.
using System;

namespace Rocola
{
    public partial class Form1
    {
        internal static readonly int RocolaOsTresFallasEsperaMs = RocolaOsTresFallasLeeEspera();
        private static int RocolaOsTresFallasLeeEspera()
        {
            int v;
            string s = Environment.GetEnvironmentVariable("ROCOLA_TRES_FALLAS_MS");
            return s != null && int.TryParse(s, out v) && v >= 1000 && v <= 600000 ? v : 45000;
        }
        private long rocolaOsTresFallasHasta;   // 0: nada que esperar; si no, cuando se sigue (Environment.TickCount64)

        // g1780: la tercera falla seguida ya paro la musica (nowPlaying = null): el estado vivo y la espera
        private void RocolaOsTresFallas()
        {
            try { SaveState(); } catch (Exception ex) { RocolaOs.Falla("sonido", "guardar el estado vivo tras 3 fallas seguidas", ex); }
            int esperan = queue != null ? queue.Count : 0;
            rocolaOsTresFallasHasta = esperan > 0 ? Math.Max(1L, Environment.TickCount64 + RocolaOsTresFallasEsperaMs) : 0;
            RocolaOs.Apunta("sonido", "3 canciones seguidas fallaron al sonar (cada una devolvio su credito): se guardo el estado vivo; "
                + (esperan > 0 ? "en " + RocolaOsTresFallasEsperaMs / 1000 + " s sigue la siguiente de la cola (esperan " + esperan + ")" : "la cola esta vacia"));
        }

        // g1781: al reabrir (RestoreState), con la cola ya puesta y nada que sonaba: sigue la siguiente (true) o, sin cola, nada (false)
        private bool RocolaOsReanudaCola()
        {
            if (nowPlaying != null || queue == null || queue.Count == 0) return false;
            RocolaOs.Apunta("sonido", "al reabrir: " + queue.Count + " en la cola y nada sonando (se habia parado tras 3 fallas seguidas, o lo que sonaba ya no esta): sigue la siguiente");
            PlayNext();
            ShowToast("Reanudando la musica");
            return true;
        }

        // (el latido, cada segundo, en el hilo de la pantalla)
        internal void RocolaOsLatidoTresFallas()
        {
            if (rocolaOsTresFallasHasta == 0) return;
            if (nowPlaying != null || queue == null || queue.Count == 0) { rocolaOsTresFallasHasta = 0; return; }   // ya suena algo (alguien pidio otra) o no queda nada
            if (Environment.TickCount64 < rocolaOsTresFallasHasta) return;
            rocolaOsTresFallasHasta = 0;
            RocolaOs.Apunta("sonido", "tras 3 fallas seguidas, sigue la siguiente de la cola (esperan " + queue.Count + ")");
            PlayNext();
        }
    }
}
