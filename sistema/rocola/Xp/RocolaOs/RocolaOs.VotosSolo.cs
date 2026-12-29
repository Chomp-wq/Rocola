// (la 68) EL GENERO DE CADA ARTISTA, SOLO EL DE LOS DISCOS QUE CAMBIARON. Mientras el paseo de fondo lee los generos de musica nueva, cada tanda (unas 5 por segundo) volvia a contar los
// 8 400 discos en el hilo de la pantalla: 3 ms aqui, 6 a 14 en el bar. El genero de un artista solo depende de sus discos: con la cuenta entera ya hecha una vez con esta biblioteca, basta
// con volver a contar a los artistas de los discos de esta tanda, en el mismo orden (el empate lo gana el mismo). El primero, y con otra biblioteca, entero, como siempre.
using System;
using System.Collections.Generic;
namespace Rocola
{
    public partial class Form1
    {
        private static readonly bool votosSoloNo = Environment.GetEnvironmentVariable("ROCOLA_VOTOS_ENTERO") == "1";   // (medidas) como antes
        private readonly List<string> rocolaOsVsNuevos = new List<string>();   // las carpetas cuya etiqueta cambio en esta tanda
        private object rocolaOsVsDe; private int rocolaOsVsN; private Album rocolaOsVsFin;
        private Dictionary<string, int> rocolaOsVsCarpeta; private Dictionary<string, List<Album>> rocolaOsVsArtista;
        private void RocolaOsVsAnota(string carpeta) { if (RocolaOs.Activo && !votosSoloNo) rocolaOsVsNuevos.Add(carpeta); }
        // con la biblioteca vieja se va lo contado de ella (guardaba sus discos y con ellos sus canciones: ~20 MB en el bar hasta otra tanda con genero nuevo)
        private void RocolaOsVsSuelta() { rocolaOsVsDe = null; rocolaOsVsFin = null; rocolaOsVsCarpeta = null; rocolaOsVsArtista = null; }
        // true: hecho (solo los de esta tanda); false: hay que contar todo
        private bool RocolaOsVotosSolo()
        {
            try
            {
                if (!RocolaOs.Activo || votosSoloNo || libBuilding || albums == null || discTag.Count == 0 || artistTag.Count == 0) return false;   // (sin ninguno puesto, p. ej. se vaciaron mientras se re-escaneaba: entero)
                Album fin = albums.Count > 0 ? albums[albums.Count - 1] : null;
                if (!ReferenceEquals(rocolaOsVsDe, albums) || rocolaOsVsN != albums.Count || !ReferenceEquals(rocolaOsVsFin, fin))
                {
                    Dictionary<string, int> c = new Dictionary<string, int>(discTag.Comparer); Dictionary<string, List<Album>> ar = new Dictionary<string, List<Album>>(StringComparer.OrdinalIgnoreCase); bool repetida = false;
                    for (int i = 0; i < albums.Count; i++)
                    {
                        Album a = albums[i]; if (a == null || a.Folder == null || string.IsNullOrEmpty(a.Artist)) continue;
                        if (!c.TryAdd(a.Folder, i)) repetida = true;
                        List<Album> l; if (!ar.TryGetValue(a.Artist, out l)) ar[a.Artist] = l = new List<Album>(2);
                        l.Add(a);
                    }
                    rocolaOsVsDe = albums; rocolaOsVsN = albums.Count; rocolaOsVsFin = fin; rocolaOsVsCarpeta = repetida ? null : c; rocolaOsVsArtista = ar;
                    return false;   // (la primera con esta biblioteca, entera)
                }
                if (rocolaOsVsCarpeta == null) return false;
                foreach (string carpeta in rocolaOsVsNuevos)
                {
                    int i; if (!rocolaOsVsCarpeta.TryGetValue(carpeta, out i)) continue;
                    string quien = albums[i].Artist; List<Album> suyos; if (string.IsNullOrEmpty(quien) || !rocolaOsVsArtista.TryGetValue(quien, out suyos)) return false;
                    RocolaOsVotos(); Dictionary<string, int> vv = RocolaOsVotosDe(); string primero = null;
                    foreach (Album a in suyos)
                    {
                        string et; if (!discTag.TryGetValue(a.Folder, out et) || string.IsNullOrEmpty(et)) continue;
                        if (primero == null) primero = a.Artist;
                        int peso = (a.Tracks != null && a.Tracks.Count > 0) ? a.Tracks.Count : 1, ya; vv.TryGetValue(et, out ya); vv[et] = ya + peso;
                    }
                    string mejor = null; int mejorN = 0;
                    foreach (KeyValuePair<string, int> v in vv) if (v.Value > mejorN) { mejorN = v.Value; mejor = v.Key; }
                    if (mejor != null) artistTag[primero] = mejor; else artistTag.Remove(quien);
                }
                return true;
            }
            finally { rocolaOsVsNuevos.Clear(); }
        }
    }
}
