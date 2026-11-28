// LOS NIVELES DE SPOTIFY DE ANTES, SOLO PARA LEER (28-11-2026). La funcion «spotify_nivela» (22-11-2026: medir las pedidas de Spotify que sonaban
// enteras y nivelarlas al limite con la cadena de XP, y un nivelado suave en vivo los primeros 30 s) se BORRO con la cadena vieja
// (CADENA_NUEVA.md, «La cadena vieja borrada»): la cadena nueva mide las de Spotify en vivo con su medida (RocolaOs.Medida*.cs) y nada mueve
// el nivel mientras suena. Lo que ya estaba medido en rocola_spotify_niveles.txt (la sonoridad integrada y el pico de cada id) se sigue LEYENDO
// como estimacion de la 1.a vez de esa cancion (RocolaOsSpotifySuya, RocolaOs.MedidaArreglos.cs) y su mediana (RocolaOsSpotifyEstimada,
// RocolaOs.CadenaNuevaGanancia.cs) mientras la medida nueva no tenga bastantes suyas. El archivo ya no se escribe.
using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsSpotifyNivela
    {
        internal const string Archivo = "rocola_spotify_niveles.txt";
        internal const string Cabecera = "ROCOLA-SPOTIFY-NIVELES v1";

        internal sealed class Medida
        {
            internal float PicoDb, P99Db, P90Db, Lkfs; internal long Unix;
        }
        private static readonly ConcurrentDictionary<string, Medida> tabla = new ConcurrentDictionary<string, Medida>(StringComparer.Ordinal);
        internal static ConcurrentDictionary<string, Medida> Tabla { get { return tabla; } }

        // una vez, en el hilo que la pida (lo llama el arranque de la cadena nueva: RocolaOs.CadenaVieja.cs)
        private static int leida;
        internal static void CargaParaLeer()
        {
            if (Interlocked.Exchange(ref leida, 1) != 0) return;
            int n = Carga();
            if (n > 0) RocolaOs.Apunta(RocolaOsCadenasNuevas.Nombre, "solo para leer: " + n.ToString(CultureInfo.InvariantCulture) + " canciones de Spotify medidas de antes en " + Archivo + " (la ganancia estimada de la 1.a vez)");
        }

        internal static string RutaTabla { get { return RocolaOs.Datos(Archivo); } }
        private static int Carga()
        {
            string[] ls;
            try { ls = Form1.RocolaOsLeeLineas(RutaTabla); } catch { ls = null; }
            if (ls == null) return 0;
            foreach (string l in ls)
            {
                if (string.IsNullOrEmpty(l) || l[0] == '#' || l == Cabecera) continue;
                string[] c = l.Split('\t');
                if (c.Length < 6) continue;
                string id = c[0];
                if (RocolaOsSpotify.IdBase62("spotify:track:" + id, "spotify:track:").Length == 0) continue;
                Medida m = new Medida { PicoDb = Fl(c[1]), P99Db = Fl(c[2]), P90Db = Fl(c[3]), Lkfs = Fl(c[4]), Unix = L(c[5]) };
                if (float.IsNaN(m.PicoDb) || float.IsNaN(m.P99Db) || float.IsNaN(m.P90Db)) continue;
                tabla[id] = m;
            }
            return tabla.Count;
        }
        private static long L(string s) { long v; return long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : 0; }
        private static float Fl(string s) { float v; return s != "-" && float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : float.NaN; }

        internal static string IdDe(string uri) { string id = RocolaOsSpotify.IdBase62(uri, "spotify:track:"); return id.Length > 0 ? id : null; }
    }
}
