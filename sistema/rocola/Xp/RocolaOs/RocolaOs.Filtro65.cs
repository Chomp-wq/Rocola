// (la 65) LOS FILTROS DEL BUSCADOR, LA VERSION SENCILLA (zona fil): filtra lo que ya hay en Results. Al juntar, gana la de la zona mot (mismas firmas:
// F65Todo.., rocolaOsF65, rocolaOsF65Cuenta, RocolaOsF65Hay, RocolaOsF65Pon).
#if ROCOLA_GPU
using System;
using System.Collections.Generic;

namespace Rocola
{
    public partial class Form1
    {
        internal const int F65Todo = 0, F65Canciones = 1, F65Discos = 2, F65Artistas = 3;
        private int rocolaOsF65;
        private readonly int[] rocolaOsF65Cuenta = new int[4];
        private List<SearchItem> rocolaOsF65Todas, rocolaOsF65Puesta; private string rocolaOsF65De; private int rocolaOsF65Total = -1;

        private bool RocolaOsF65Hay
        {
            get
            {
                SearchOverlay so = searchOverlay;
                if (so == null || !RocolaOsFiltros65.Activa) return false;
                RocolaOsF65Sigue(so);
                List<SearchItem> t = rocolaOsF65Todas;
                return !string.IsNullOrEmpty(so.Query) && so.ModoAtajo == null && t != null && rocolaOsF65Cuenta[F65Todo] > 0 && !(t.Count > 0 && t[0] != null && t[0].Kind == 3);
            }
        }
        private void RocolaOsF65Pon(int f)
        {
            SearchOverlay so = searchOverlay;
            if (so == null || f < 0 || f > 3) return;
            RocolaOsF65Sigue(so);
            rocolaOsF65 = f;
            RocolaOsF65Aplica(so);
        }
        private void RocolaOsF65Sigue(SearchOverlay so)
        {
            if (!string.Equals(so.Query, rocolaOsF65De, StringComparison.Ordinal)) { rocolaOsF65De = so.Query; rocolaOsF65 = F65Todo; }
            bool nueva = !ReferenceEquals(so.Results, rocolaOsF65Puesta);
            int total = so.TotalDe == so.Query ? so.TotalResultados : -1;
            if (!nueva && total == rocolaOsF65Total) return;
            if (nueva) rocolaOsF65Todas = so.Results;
            rocolaOsF65Total = total;
            int c = 0, d = 0, a = 0;
            if (rocolaOsF65Todas != null)
                foreach (SearchItem it in rocolaOsF65Todas)
                {
                    if (it == null) continue;
                    if (it.Kind == 2) c++; else if (it.Kind == 1) { if (!RocolaOsF65EsTodos(it)) d++; } else if (it.Kind == 0) a++;
                }
            rocolaOsF65Cuenta[F65Canciones] = c; rocolaOsF65Cuenta[F65Discos] = d; rocolaOsF65Cuenta[F65Artistas] = a;
            rocolaOsF65Cuenta[F65Todo] = c + d + a == 0 ? 0 : Math.Max(total, c + d + a);
            if (nueva) RocolaOsF65Aplica(so);
        }
        private void RocolaOsF65Aplica(SearchOverlay so)
        {
            List<SearchItem> todas = rocolaOsF65Todas;
            if (todas == null) return;
            List<SearchItem> m = todas;
            if (rocolaOsF65 != F65Todo)
            {
                int k = rocolaOsF65 == F65Canciones ? 2 : rocolaOsF65 == F65Discos ? 1 : 0;
                m = new List<SearchItem>();
                foreach (SearchItem it in todas) if (it != null && it.Kind == k) m.Add(it);
            }
            List<SearchItem> antes = so.Results;
            if (so.FocusResults && antes != null && so.SelResult >= 0 && so.SelResult < antes.Count)
            {
                int n = m.IndexOf(antes[so.SelResult]);
                so.SelResult = n >= 0 ? n : Math.Max(0, Math.Min(so.SelResult, m.Count - 1));
            }
            so.Results = m; rocolaOsF65Puesta = m; so.DatosVer++;
        }
    }
}
#endif
