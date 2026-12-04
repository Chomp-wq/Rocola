// ROCOLA OS (sistema-49, encargos TE y TS): «MUSICA DESDE LA APP DE SPOTIFY». El interruptor que SOLO un telefono enlazado enciende (RocolaOs.Telefono*.cs)
// y que la rocola solo apaga (Ctrl+F3 -> Telefono). VIVE SOLO EN LA MEMORIA: no se guarda en ningun archivo; cada arranque del programa empieza apagado
// (decision del dueno del 4-12-2026, por seguridad). Lo que provoca dentro de la rocola esta en RocolaOs.MusicaCasa*.cs y RocolaOs.Spotify*.cs (encargo TS).
using System;

namespace Rocola
{
    internal static class RocolaOsMusicaCasa
    {
        private static volatile bool encendida;
        private static string quien = "";
        private static long desdeMs;
        // encendida de verdad (sin Rocola OS, nunca)
        internal static bool Encendida { get { return encendida && RocolaOs.Activo; } }
        internal static string Quien { get { return quien; } }          // el nombre del telefono que la encendio
        internal static long DesdeMs { get { return desdeMs; } }        // Environment.TickCount64 de cuando se encendio
        internal static event Action Cambio;                            // (en el hilo de quien llama a Enciende o Apaga)
        // lo escribe el encargo TS: true mientras suena una «puesta por la casa» (la pagina del telefono lo dice)
        internal static volatile bool SuenaDeLaCasa;

        internal static void Enciende(string telefono)
        {
            if (encendida || !RocolaOs.Activo) return;
            quien = telefono ?? ""; desdeMs = Environment.TickCount64; encendida = true;
            RocolaOs.Apunta("telefono", "musica desde la app de Spotify: ENCENDIDA desde «" + quien + "»");
            Action c = Cambio; if (c != null) c();
        }
        internal static void Apaga(string porQuien)
        {
            if (!encendida) return;
            encendida = false;
            RocolaOs.Apunta("telefono", "musica desde la app de Spotify: apagada (" + (porQuien ?? "") + ")");
            Action c = Cambio; if (c != null) c();
        }
    }
}
