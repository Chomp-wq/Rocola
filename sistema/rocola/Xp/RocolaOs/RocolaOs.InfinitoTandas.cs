// EL INFINITO, lo que la rocola ya sabe (la 59, infinito-12): los artistas que se piden en la misma tanda en 2 noches distintas o mas tambien cuentan
// como parecidos (con poco peso). Sale de rocola_pedidas.txt (RocolaOs.Pedidas.cs): solo tu musica, porque de una de Spotify ahi no queda el artista.
// Sin personas ni nombres: que canciones van juntas. Corre en el hilo del infinito, al armar el indice.
using System;
using System.Collections.Generic;

namespace Rocola
{
    internal static partial class RocolaOsPedidas
    {
        // cada pedida guardada: su tanda, su noche (la noche cambia a las 8 de la manana) y su cancion
        internal static void PorTanda(Action<int, int, string> una)
        {
            lock (cerrojo) foreach (Pedida p in pedidas) una(p.Tanda, (p.Min - 8 * 60) / 1440, claves[p.Id]);
        }
    }

    public partial class Form1
    {
        private const float RocolaOsInfPesoTanda = 0.3f;
        private const int RocolaOsInfNochesTanda = 2, RocolaOsInfTandaMaxArtistas = 8, RocolaOsInfTandaMaxPorArtista = 4;

        // rutaArtista: la ruta de cada cancion de tu musica -> la clave de su artista. Devuelve cuantos parejas sumo
        private static int RocolaOsInfJuntaTandas(InfIndice ix, Dictionary<string, string> rutaArtista)
        {
            Dictionary<int, HashSet<string>> tandas = new Dictionary<int, HashSet<string>>();
            Dictionary<int, int> nocheDe = new Dictionary<int, int>();
            RocolaOsPedidas.PorTanda((tanda, noche, clave) =>
            {
                string art; if (!rutaArtista.TryGetValue(clave, out art)) return;
                HashSet<string> s; if (!tandas.TryGetValue(tanda, out s)) { s = new HashSet<string>(StringComparer.Ordinal); tandas[tanda] = s; nocheDe[tanda] = noche; }
                s.Add(art);
            });
            // pareja -> (noches distintas, la ultima contada). Las tandas van en orden de hora, asi basta comparar con la ultima
            Dictionary<(string, string), (int, int)> parejas = new Dictionary<(string, string), (int, int)>();
            List<int> orden = new List<int>(tandas.Keys); orden.Sort();
            foreach (int t in orden)
            {
                if (tandas[t].Count < 2 || tandas[t].Count > RocolaOsInfTandaMaxArtistas) continue;   // (una tanda enorme no dice nada)
                List<string> l = new List<string>(tandas[t]); l.Sort(StringComparer.Ordinal);
                for (int i = 0; i < l.Count; i++)
                    for (int j = i + 1; j < l.Count; j++)
                    {
                        (int, int) v; if (!parejas.TryGetValue((l[i], l[j]), out v)) v = (0, int.MinValue);
                        if (v.Item2 != nocheDe[t]) parejas[(l[i], l[j])] = (v.Item1 + 1, nocheDe[t]);
                    }
            }
            List<KeyValuePair<(string, string), (int, int)>> buenas = new List<KeyValuePair<(string, string), (int, int)>>();
            foreach (KeyValuePair<(string, string), (int, int)> kv in parejas) if (kv.Value.Item1 >= RocolaOsInfNochesTanda) buenas.Add(kv);
            buenas.Sort((x, y) => y.Value.Item1.CompareTo(x.Value.Item1));
            Dictionary<string, int> puestas = new Dictionary<string, int>(StringComparer.Ordinal);
            int n = 0;
            foreach (KeyValuePair<(string, string), (int, int)> kv in buenas)
                n += RocolaOsInfPonTanda(ix, puestas, kv.Key.Item1, kv.Key.Item2) + RocolaOsInfPonTanda(ix, puestas, kv.Key.Item2, kv.Key.Item1);
            return n;
        }
        private static int RocolaOsInfPonTanda(InfIndice ix, Dictionary<string, int> puestas, string de, string con)
        {
            InfArtista a, b; if (!ix.Artistas.TryGetValue(de, out a) || !ix.Artistas.TryGetValue(con, out b)) return 0;
            if (RocolaOsInfRelacion(ix, de, con) > 0) return 0;
            int c; puestas.TryGetValue(de, out c); if (c >= RocolaOsInfTandaMaxPorArtista) return 0;
            puestas[de] = c + 1;
            if (a.Parecidos == null) a.Parecidos = new List<KeyValuePair<string, float>>();
            a.Parecidos.Insert(Math.Min(a.Parecidos.Count, 10), new KeyValuePair<string, float>(b.Key, RocolaOsInfPesoTanda));   // (entre los 14 que se miran)
            return 1;
        }
    }
}
