// LA MEZCLA CON SPOTIFY SIN NORMALIZAR LOS MISMOS NOMBRES EN CADA TECLA (la 53, B16; PLAN_53_MEMORIA.md). Para no ensenar dos veces la misma grabacion, cada cancion
// de Spotify se compara con cada cancion tuya de la lista (RocolaOsSpotifyYaEstaEnLocal, RocolaOs.SpotifyCatalogo.cs): la duracion a 3 s, el titulo base, las marcas
// de version y el artista principal (la misma regla que «no repetir» de la cola, RocolaOsMismaPorDatos de RocolaOs.SpotifyRepetida.cs). Cada uno de esos pasos
// normaliza los dos nombres (FormaD, quitar acentos, partir el artista...), y se hacia otra vez por cada pareja en cada tecla y en cada llegada de Spotify, con los
// mismos nombres. Aqui la MISMA cuenta, paso por paso y en el mismo orden, pero lo normalizado de cada nombre (y si dos artistas son el mismo) se recuerda mientras
// se busca: son funciones puras de su texto (RocolaOs.CalidadReglas.cs), asi que da lo mismo (--prueba-buscador-piezas lo compara); la memoria se vacia al pasar
// de su tope. Solo la usa el hilo de la pantalla (las dos mezclas).
using System;
using System.Collections.Generic;

namespace Rocola
{
    internal static class RocolaOsMezclaMemo
    {
        private static readonly Dictionary<string, string> bases = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> marcas = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<(string, string), bool> artistas = new Dictionary<(string, string), bool>();
        internal const int Tope = 4096;
        internal static long Calculos, Recordados;   // (las pruebas y la medida)

        // RocolaOsMismaPorDatos con la cancion tuya por partes: su duracion (ms), su titulo -ya sin el numero de pista, si toca- y su artista
        internal static bool Misma(int dl, string tituloLocal, string artistaLocal, string ts, string ars, int ds)
        {
            if (ds <= 0 || dl <= 0 || Math.Abs(ds - dl) > RocolaOsSpotify.CopiaToleranciaMs) return false;
            string bl = TituloBase(tituloLocal), bs = TituloBase(ts);
            if (bl.Length == 0 || bl != bs || MarcasDe(tituloLocal) != MarcasDe(ts)) return false;
            return MismoArtista(artistaLocal, ars) || MismoArtista(ars, artistaLocal);
        }
        private static void Topes()
        {
            if (bases.Count + marcas.Count + artistas.Count < Tope) return;
            bases.Clear(); marcas.Clear(); artistas.Clear();
        }
        // RocolaOsCalidad.TituloBase (null y "" dan lo mismo: "")
        internal static string TituloBase(string t)
        {
            string k = t ?? "", r;
            if (bases.TryGetValue(k, out r)) { Recordados++; return r; }
            Topes(); Calculos++;
            r = RocolaOsCalidad.TituloBase(t); bases[k] = r; return r;
        }
        // RocolaOsCalidad.MarcasDe (null y "" dan lo mismo: "")
        internal static string MarcasDe(string t)
        {
            string k = t ?? "", r;
            if (marcas.TryGetValue(k, out r)) { Recordados++; return r; }
            Topes(); Calculos++;
            r = RocolaOsCalidad.MarcasDe(t); marcas[k] = r; return r;
        }
        // RocolaOsCalidad.MismoArtista(a, PartesArtista(b))
        internal static bool MismoArtista(string a, string b)
        {
            bool r;
            if (artistas.TryGetValue((a, b), out r)) { Recordados++; return r; }
            Topes(); Calculos++;
            r = RocolaOsCalidad.MismoArtista(a, RocolaOsCalidad.PartesArtista(b)); artistas[(a, b)] = r; return r;
        }
    }

    public partial class Form1
    {
        // RocolaOsMismaPorDatos (RocolaOs.SpotifyRepetida.cs) con la cancion tuya por partes (su ruta, su titulo y su artista) y lo normalizado recordado
        private bool RocolaOsMismaPorDatosMemo(string ruta, string tituloLocal, string artistaLocal, string ts, string ars, int ds)
        {
            return RocolaOsMezclaMemo.Misma((int)Math.Round(SegundosDe(ruta) * 1000.0), tituloLocal, artistaLocal, ts, ars, ds);
        }
    }
}
