// (la 55, F31, clave acaba_de_sonar, apagada de fabrica) «LO QUE ACABA DE SONAR» en el buscador: un atajo junto a «Lo mas pedido hoy» (despues
// de «Para esta hora» si esta) con las ultimas 10 que sonaron, la mas reciente primero, con su portada, nombre, artista y «hace N min» (donde
// va la duracion: g1630 en DuracionResultado, Codigo/BuscadorPortadasGpu.cs). Maquetas: f31-despues-atajo.png y f31-despues-lista.png.
//   - SOLO las que sonaron enteras o casi: hasta el final (les quedaban 3,5 s o menos, contando el salto de silencios), o mas del 90 % y al
//     menos 30 s. Una que se salto a la mitad no cuenta.
//   - Sin la misma dos veces: si vuelve a sonar, queda la ultima vez.
//   - Tambien las de Spotify: si Spotify no esta disponible, salen apagadas como las demas tarjetas de Spotify (RocolaOsCartaAlfa); con la
//     funcion de Spotify apagada, no salen. Con «Ocultar las canciones explicitas», las explicitas (o las que no se sabe) tampoco.
//   - Pedir una cobra su credito como cualquier tarjeta del buscador (ChooseSearchResult, el mismo camino).
// Como se sabe: el latido (1 s, el hilo de la pantalla) mira la que suena (por donde va y cuanto le queda: nada que pida memoria); cuando
// cambia, decide si la anterior sono entera. Lo videos no cuentan. Se guarda en rocola_acaba_de_sonar.txt (en los datos): la hora y la ruta o el
// id de Spotify, 10 renglones, con EscribeSeguro detras y solo cuando cambia. Apagada la clave: no se mira, no se guarda, no sale el atajo.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsAcabaDatos
    {
        internal const int Cuantas = 10;
        internal const double FinSeg = 3.5, CasiParte = 0.9, CasiMinSeg = 30;
        internal sealed class Entrada { internal string Clave; internal DateTime Hora; }
        internal static readonly List<Entrada> Lista = new List<Entrada>(Cuantas + 1);
        internal static bool Cargado, Sucio;
        internal static int Version;

        internal static bool EsSpotify(string k) { return k != null && k.StartsWith("spotify:track:", StringComparison.Ordinal); }

        // sono entera o casi (lo que se vio de ella con el latido)
        internal static bool Entera(double maxVa, double tot, double restan, bool restanSabe, int vistas)
        {
            if (vistas < 2) return false;   // ni dos latidos: no llego a sonar
            if (restanSabe && restan <= FinSeg) return true;
            return tot > 0 && maxVa >= CasiMinSeg && maxVa >= CasiParte * tot;
        }

        internal static void Apunta(string clave, DateTime hora)
        {
            if (string.IsNullOrEmpty(clave) || clave.IndexOf('\t') >= 0 || clave.IndexOf('\n') >= 0 || clave.IndexOf('\r') >= 0) return;
            for (int i = Lista.Count - 1; i >= 0; i--)
                if (string.Equals(Lista[i].Clave, clave, StringComparison.OrdinalIgnoreCase)) Lista.RemoveAt(i);
            Lista.Insert(0, new Entrada { Clave = clave, Hora = hora });
            while (Lista.Count > Cuantas) Lista.RemoveAt(Lista.Count - 1);
            Sucio = true; Version++;
        }

        internal static void Carga(string[] lineas)
        {
            Lista.Clear(); Cargado = true;
            if (lineas == null) return;
            foreach (string l in lineas)
            {
                if (Lista.Count >= Cuantas) break;
                if (string.IsNullOrEmpty(l) || l[0] == '#') continue;
                int t = l.IndexOf('\t'); if (t <= 0 || t == l.Length - 1) continue;
                DateTime h;
                if (!DateTime.TryParseExact(l.Substring(0, t), "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out h)) continue;
                string k = l.Substring(t + 1).Trim();
                bool ya = false;
                foreach (Entrada e in Lista) if (string.Equals(e.Clave, k, StringComparison.OrdinalIgnoreCase)) { ya = true; break; }
                if (!ya && k.Length > 0) Lista.Add(new Entrada { Clave = k, Hora = h });
            }
            Version++;
        }

        internal static string Texto()
        {
            StringBuilder sb = new StringBuilder(128 + Lista.Count * 96);
            sb.Append("# rocola_acaba_de_sonar.txt (F31, clave acaba_de_sonar): lo ultimo que sono entero, la mas reciente primero: hora<TAB>ruta o id de Spotify\n");
            foreach (Entrada e in Lista) sb.Append(e.Hora.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture)).Append('\t').Append(e.Clave).Append('\n');
            return sb.ToString();
        }

        // «hace N min»: los textos se hacen una vez y se guardan (el dibujo los pide en cada cuadro)
        private static readonly string[] min = new string[60], hor = new string[24], dia = new string[32];
        internal static int Minutos(DateTime hora, DateTime ahora)
        {
            double m = (ahora - hora).TotalMinutes;
            return m < 0 ? 0 : (m > 100000 ? 100000 : (int)m);
        }
        internal static string Hace(int m)
        {
            if (m < 1) m = 1;   // «hace un momento» no cabe junto a CANCIÓN: la de hace segundos dice «hace 1 min»
            if (m < 60) return min[m] ?? (min[m] = "hace " + m.ToString(CultureInfo.InvariantCulture) + " min");
            int h = m / 60;
            if (h < 24) return hor[h] ?? (hor[h] = "hace " + h.ToString(CultureInfo.InvariantCulture) + " h");
            int d = h / 24;
            if (d == 1) return "ayer";
            if (d < 32) return dia[d] ?? (dia[d] = "hace " + d.ToString(CultureInfo.InvariantCulture) + " días");
            return "hace más de un mes";
        }
    }

    // lo que se va viendo de la que suena, latido a latido (sin pedir memoria): cuando cambia la que suena, dice si la anterior sono entera
    internal sealed class RocolaOsAcabaMirada
    {
        private object sigue, lectorViejo, lectorUlt;
        private double maxVa, tot, restan; private bool restanSabe; private int vistas;
        internal bool Mirando { get { return sigue != null; } }
        internal void Suelta() { sigue = null; lectorViejo = lectorUlt = null; }
        // el lector de la anterior no cuenta para la nueva (por si el lector cambia un poco despues que la cancion)
        internal bool EsViejo(object lector) { return lector != null && ReferenceEquals(lector, lectorViejo); }
        // un latido: `item` la que suena (null: ninguna, o un video), `va` por donde va (-1: no se sabe), `tot` cuanto dura, `q` cuanto le
        // queda (-1: no se sabe). Devuelve la anterior si acaba de dejar de sonar y sono entera o casi; si no, null.
        internal object Paso(object item, object lector, double va, double total, double q)
        {
            object acabo = null;
            if (!ReferenceEquals(item, sigue))
            {
                if (sigue != null && RocolaOsAcabaDatos.Entera(maxVa, tot, restan, restanSabe, vistas)) acabo = sigue;
                sigue = item; lectorViejo = lectorUlt;
                maxVa = 0; tot = 0; restan = 0; restanSabe = false; vistas = 0;
            }
            if (item != null && lector != null && va >= 0 && !EsViejo(lector))
            {
                lectorUlt = lector;
                if (total > tot) tot = total;
                if (va > maxVa) maxVa = va;
                if (q < 0 && total > 0) q = Math.Max(0, total - va);
                if (q >= 0) { restan = q; restanSabe = true; }
                vistas++;
            }
            return acabo;
        }
    }

    public partial class Form1
    {
        internal const int RocolaOsAtajoAcaba = 103;
        internal const string RocolaOsAcabaTitulo = "Lo que acaba de sonar";
        private static long acabaGuardaVer; private static readonly object acabaGuardaLock = new object();
        internal static string RocolaOsAcabaArchivo() { return RutaDatos("rocola_acaba_de_sonar.txt"); }

        private readonly RocolaOsAcabaMirada acabaMirada = new RocolaOsAcabaMirada();
        // las pistas de Spotify que sonaron en esta sesion (nombre y artista si la memoria de 7 dias no la tiene)
        private readonly Dictionary<string, Track> acabaPistas = new Dictionary<string, Track>(StringComparer.Ordinal);
        // las tarjetas del atajo abierto y la hora a la que sonaron (para «hace N min»)
        private readonly Dictionary<SearchItem, DateTime> acabaHace = new Dictionary<SearchItem, DateTime>();
        private int acabaMinutoVisto = -1;

        private void RocolaOsAcabaCarga()
        {
            if (RocolaOsAcabaDatos.Cargado) return;
            string[] l = null;
            try { l = LeeLineasSeguro(RocolaOsAcabaArchivo()); } catch { }
            RocolaOsAcabaDatos.Carga(l);
        }

        internal void RocolaOsAcabaLatido()
        {
            try
            {
                if (!RocolaOsPantalla55.Acaba) { acabaMirada.Suelta(); acabaHace.Clear(); return; }
                RocolaOsAcabaCarga();
                PlayItem it = nowPlaying;
                if (it != null && (it.IsVideo || it.Song == null || string.IsNullOrEmpty(it.Song.Path))) it = null;
                IAudioSource r = it != null ? reader : null;
                double va = -1, tot = 0, q = -1;
                if (it != null && r != null && !acabaMirada.EsViejo(r))
                {
                    tot = SegundosDe(it.PathKey());
                    try { va = r.CurrentTime.TotalSeconds; if (tot <= 0) tot = r.TotalTime.TotalSeconds; } catch { va = -1; }
                    if (va >= 0) q = RestanDeLaQueSuena();
                }
                PlayItem acabo = acabaMirada.Paso(it, r, va, tot, q) as PlayItem;
                if (acabo != null)
                {
                    Track t = acabo.Song;
                    if (RocolaOsAcabaDatos.EsSpotify(t.Path)) RocolaOsAcabaGuardaPista(t);
                    RocolaOsAcabaDatos.Apunta(t.Path, DateTime.Now);
                }
                if (RocolaOsAcabaDatos.Sucio) RocolaOsAcabaGuarda(true);
                // con el atajo abierto, «hace N min» cambia cada minuto
                if (searchOpen && searchOverlay != null && acabaHace.Count > 0 && searchOverlay.ModoAtajo == RocolaOsAcabaTitulo)
                {
                    int m = (int)(DateTime.Now.Ticks / TimeSpan.TicksPerMinute);
                    if (m != acabaMinutoVisto) { if (acabaMinutoVisto >= 0) { searchOverlay.DatosVer++; searchOverlay.Invalidate(); } acabaMinutoVisto = m; }
                }
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsPantalla55.F, "latido (lo que acaba de sonar)", ex); }
        }

        private void RocolaOsAcabaGuardaPista(Track t)
        {
            acabaPistas[t.Path] = t;
            if (acabaPistas.Count <= RocolaOsAcabaDatos.Cuantas * 2) return;
            List<string> fuera = new List<string>();
            foreach (string k in acabaPistas.Keys)
            {
                bool esta = false;
                foreach (RocolaOsAcabaDatos.Entrada e in RocolaOsAcabaDatos.Lista) if (string.Equals(e.Clave, k, StringComparison.Ordinal)) { esta = true; break; }
                if (!esta && k != t.Path) fuera.Add(k);
            }
            foreach (string k in fuera) acabaPistas.Remove(k);
        }

        internal void RocolaOsAcabaGuarda(bool enFondo)
        {
            if (!RocolaOsAcabaDatos.Cargado || !RocolaOsAcabaDatos.Sucio) return;
            RocolaOsAcabaDatos.Sucio = false;
            string texto = RocolaOsAcabaDatos.Texto(), ruta = RocolaOsAcabaArchivo();
            long ver = System.Threading.Interlocked.Increment(ref acabaGuardaVer);
            System.Action guarda = delegate
            {
                try
                {
                    lock (acabaGuardaLock)
                    {
                        if (ver != System.Threading.Interlocked.Read(ref acabaGuardaVer)) return;
                        EscribeSeguro(ruta, texto);
                    }
                }
                catch { }
            };
            if (enFondo) GuardaDetras(guarda); else guarda();
        }

        internal void RocolaOsAcabaVivo(StringBuilder sb)
        {
            if (!RocolaOsPantalla55.Acaba) return;
            sb.Append("acaba_de_sonar: ").Append(RocolaOsAcabaDatos.Lista.Count).Append(" guardadas")
              .Append(RocolaOsAcabaDatos.Sucio ? ", por guardar" : "").Append(acabaMirada.Mirando ? ", mirando la que suena" : "").Append('\n');
        }

        // ---------------- EL ATAJO ----------------
        // (lo llama RocolaOsSpotifyCatalogoAtajos, despues de «Para esta hora») junto a «Lo mas pedido hoy», a la derecha de «Para esta hora»
        private void RocolaOsAcabaAtajo()
        {
            if (!RocolaOsPantalla55.Acaba) return;
            try
            {
                RocolaOsAcabaCarga();
                if (RocolaOsAcabaLista(false).Count == 0) return;
                int k = 0; bool hay = false;
                for (int i = 0; i < atajosBusca.Count; i++)
                    if (atajosBusca[i].Tipo == AtajoPedidas || atajosBusca[i].Tipo == RocolaOsAtajoParaHora) { k = i + 1; hay = true; }
                if (!hay) k = atajosBusca.Count;   // (sin «Lo mas pedido hoy» ni «Para esta hora»: detras de los de XP, no delante)
                // (la 65) con los filtros del buscador, el mismo orden con algo escrito y sin nada: lo mas pedido, lo que acaba de sonar y para esta hora (no cambian de lugar)
                if (RocolaOsFiltros65.Activa) for (int i = 0; i < atajosBusca.Count; i++) if (atajosBusca[i].Tipo == RocolaOsAtajoParaHora) { k = i; break; }
                AtajoBusca a = new AtajoBusca(); a.Tipo = RocolaOsAtajoAcaba; a.Texto = RocolaOsAcabaTitulo; a.Consulta = null;
                atajosBusca.Insert(k, a);
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsPantalla55.F, "atajo «Lo que acaba de sonar»", ex); }
        }

        private bool RocolaOsAcabaUsa(int tipo)
        {
            if (tipo != RocolaOsAtajoAcaba) return false;
            List<SearchItem> l = new List<SearchItem>();
            try { RocolaOsAcabaCarga(); l = RocolaOsAcabaLista(true); }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsPantalla55.F, "atajo «Lo que acaba de sonar»", ex); }
            acabaMinutoVisto = -1;
            searchOverlay.MuestraAtajo(RocolaOsAcabaTitulo, l);
            return true;
        }

        // las que se pueden ensenar, en el orden guardado (la mas reciente primero); con `apunta`, su hora para «hace N min»
        private List<SearchItem> RocolaOsAcabaLista(bool apunta)
        {
            List<SearchItem> res = new List<SearchItem>(RocolaOsAcabaDatos.Cuantas);
            if (apunta) acabaHace.Clear();
            List<string> locales = new List<string>();
            foreach (RocolaOsAcabaDatos.Entrada e in RocolaOsAcabaDatos.Lista) if (!RocolaOsAcabaDatos.EsSpotify(e.Clave)) locales.Add(e.Clave);
            Dictionary<string, SearchItem> porRuta = locales.Count > 0 ? RocolaOsItemsDeRutas(locales) : null;
            foreach (RocolaOsAcabaDatos.Entrada e in RocolaOsAcabaDatos.Lista)
            {
                SearchItem it = null;
                if (RocolaOsAcabaDatos.EsSpotify(e.Clave)) it = RocolaOsAcabaSpotify(e.Clave);
                else if (porRuta != null) porRuta.TryGetValue(e.Clave, out it);
                if (it == null) continue;
                res.Add(it);
                if (apunta) acabaHace[it] = e.Hora;
            }
            return res;
        }

        // una de Spotify como tarjeta del buscador (como «Para esta hora», pero tambien sin Spotify disponible: sale apagada)
        private SearchItem RocolaOsAcabaSpotify(string uri)
        {
            if (!RocolaOsSpotifyCatalogoVa) return null;
            string titulo = null, artista = ""; int durMs = 0, explicita = -1;
            try
            {
                RocolaOsSpSemanaAsegura(DateTime.Now);
                RocolaOsSpotifySemanaDatos.Meta m = spSemana.DeUri(uri);
                if (m != null && !string.IsNullOrEmpty(m.Titulo)) { titulo = m.Titulo; artista = m.Artista ?? ""; durMs = m.DuracionMs; explicita = m.Explicita; }
            }
            catch { }
            Track t;
            if (titulo == null && acabaPistas.TryGetValue(uri, out t) && !string.IsNullOrEmpty(t.Title)) { titulo = t.Title; artista = t.Artist ?? ""; }
            if (titulo == null) return null;
            if (RocolaOsSpotifyExplicitas.Encendida && explicita != 0) return null;   // explicita, o no se sabe
            string id = uri.Substring(14);
            RocolaOsSpotifyCatalogoCancion c = new RocolaOsSpotifyCatalogoCancion { Id = id, Uri = uri, Titulo = titulo, Artista = artista, Disco = "", DuracionMs = durMs, Explicita = explicita < 0 ? 0 : explicita };
            return new SearchItem { Kind = 2, Display = (c.Artista.Length > 0 ? c.Artista + " - " : "") + c.Titulo, Key = "", AlbumRef = RocolaOsSpotifyCatalogoDiscoDe(c), TrackRef = RocolaOsSpotifyCatalogoPista(c) };
        }

        // g1630 (DuracionResultado, Codigo/BuscadorPortadasGpu.cs): en las tarjetas del atajo, «hace N min» donde va la duracion; null = lo de siempre
        private string RocolaOsAcabaHace(SearchItem it)
        {
            if (it == null || acabaHace.Count == 0 || searchOverlay == null || searchOverlay.ModoAtajo != RocolaOsAcabaTitulo) return null;
            DateTime h;
            if (!acabaHace.TryGetValue(it, out h)) return null;
            return RocolaOsAcabaDatos.Hace(RocolaOsAcabaDatos.Minutos(h, DateTime.Now));
        }
    }
}
