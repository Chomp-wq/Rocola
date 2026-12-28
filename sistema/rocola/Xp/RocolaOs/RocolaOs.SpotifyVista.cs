// LO QUE EL CLIENTE VE DE SPOTIFY (Rocola OS; encargo SV de sistema-49, mejoras 8, 10 y 11 de la lista del dueno del 2-12-2026, maqueta aprobada
// en OBRA_49/maquetas/spotify/; decision del dueno del 4-12-2026: «Si, las tres» y los avisos dicen solo «Spotify no disponible»).
// Aqui va la LOGICA (sin dibujo, sin Form1 en lo que se puede probar con `--prueba-spotify-vista`):
//   (1) LO MAS PEDIDO DE LA SEMANA, UNA SOLA LISTA: lo tuyo y lo de Spotify mezclados por veces (RocolaOsSpDisp.Mezcla). Lo tuyo cuenta en
//       rocola_semana.txt como siempre; lo de Spotify NO entra ahi (RecordPlay lo deja fuera, g20: «lo de Spotify no cuenta para lo mas sonado»),
//       asi que se RECUERDA APARTE 7 dias en rocola_semana_spotify.txt (RocolaOsSpotifySemanaDatos): solo nombre, artista, duracion, uri y si es
//       explicita (para esconderla), sin portadas, apuntado cuando la pedida ENTRA a la cola (no cuando suena) y sin una sola llamada a la API.
//       Una tuya que suena desde Spotify por calidad (la sustitucion invisible) cuenta como TUYA: entra a la cola con la ruta de tu MP3.
//   (2) SPOTIFY NO DISPONIBLE (RocolaOsSpDisp.Disponible): lo que dice el nucleo (PuedePedir) mas la API (sin red, frenada o llave
//       rechazada), con un margen de unos 10 s para apagarse (la 53; al momento con un 429 o la llave rechazada) y de 2 s para encenderse (nada parpadea) y un fundido corto de las tarjetas.
//   (3) «CARGANDO DE SPOTIFY…» (RocolaOsSpotifyCargando): solo si el silencio del principio pasa de 0,7 s, se queda al menos 1 s y se va con el
//       primer sonido; nunca con una tuya (ni la que suena desde Spotify por calidad: su ruta es la de tu MP3).
// Ganchos de Codigo/ (g850-g859): ver el final de este comentario y RocolaOs/GANCHOS.tsv.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;

namespace Rocola
{
    // ================================================================== LA DISPONIBILIDAD (con su margen y su fundido)
    internal sealed class RocolaOsSpotifyMargen
    {
        // (la 53, decision del dueno del 7-12-2026: «Spotify no disponible» espera unos 10 s) lo que debe durar el «no se puede» de verdad para que las tarjetas
        // se apaguen: con la red que va y viene (o Soloist que pierde la sesion un momento) nadie nota nada. Volver a encenderlas sigue siendo a los 2 s
        // (nada parpadea). Con el freno de un 429 o la llave rechazada (se saben al momento y duran minutos) se apaga YA (`inmediato`).
        internal const int ApagaMs = 10000, EnciendeMs = 2000;
        internal const int FundidoMs = 350;     // lo que tardan las tarjetas en apagarse o encenderse
        internal const float AlfaApagada = 0.42f;
        private readonly object cj = new object();
        private bool efectivo = true, ultimoCrudo = true; private long desde, cambio = long.MinValue / 4;
        private int version;
        internal bool Efectivo { get { lock (cj) return efectivo; } }
        internal int Version { get { return Volatile.Read(ref version); } }   // sube con cada cambio de lo que se ve
        // el estado de verdad en este instante (ms); devuelve lo que se ve
        internal bool Actualiza(bool crudo, long ahora, bool inmediato = false)
        {
            lock (cj)
            {
                if (crudo == efectivo) { ultimoCrudo = crudo; return efectivo; }
                if (ultimoCrudo != crudo) { ultimoCrudo = crudo; desde = ahora; }
                if (ahora - desde >= (crudo ? EnciendeMs : inmediato ? 0 : ApagaMs)) { efectivo = crudo; cambio = ahora; Interlocked.Increment(ref version); }
                return efectivo;
            }
        }
        // cuanto se ve una tarjeta de Spotify (de AlfaApagada a 1): el fundido empieza cuando el estado cambia de verdad
        internal float Alfa(long ahora)
        {
            lock (cj)
            {
                float t = Math.Max(0f, Math.Min(1f, (ahora - cambio) / (float)FundidoMs));
                return efectivo ? AlfaApagada + (1f - AlfaApagada) * t : 1f - (1f - AlfaApagada) * t;
            }
        }
        internal bool Fundiendo(long ahora) { lock (cj) return ahora - cambio < FundidoMs; }
        internal void Reinicia() { lock (cj) { efectivo = true; ultimoCrudo = true; desde = 0; cambio = long.MinValue / 4; version++; } }
    }

    internal static class RocolaOsSpDisp
    {
        internal const string Aviso = "Spotify no disponible ahora";         // arriba del buscador (donde va «N resultados»)
        internal const string AvisoCorto = "Spotify no disponible";           // la pastilla de la pared y el aviso de un clic
        internal static readonly RocolaOsSpotifyMargen Margen = new RocolaOsSpotifyMargen();
        internal static bool? DisponiblePrueba;      // (las pruebas: fuerza el estado de verdad sin tocar nada)
        internal static Func<long> RelojPrueba;      // (las pruebas: el reloj en ms)
        internal static long Ahora() { Func<long> r = RelojPrueba; return r != null ? r() : Environment.TickCount64; }

        // el estado de verdad: true = Spotify puede tocar y contestar
        // (revision 51, S5) lo calculado se recuerda 250 ms: Disponible se pregunta por cada tarjeta del buscador en el hilo de la pantalla
        private static long crudoMs = 0; private static bool crudoVal = true;
        internal static bool Crudo()
        {
            bool? f = DisponiblePrueba; if (f.HasValue) return f.Value;
            long t = Environment.TickCount64;
            long cm = Volatile.Read(ref crudoMs); if (cm != 0 && t - cm >= 0 && t - cm < 250) return crudoVal;
            bool v = CrudoCalcula();
            crudoVal = v; Volatile.Write(ref crudoMs, t);
            return v;
        }
        private static bool CrudoCalcula()
        {
            // sin Rocola OS, con el modo apagado o SIN la llave de la API (la rocola sin Spotify configurado: no hay tarjetas de Spotify que apagar) no hay nada que avisar
            if (!RocolaOs.Activo || !RocolaOsSpotify.Encendido || !RocolaOsSpotifyCatalogoApi.HayLlave) return true;
            string motivo;
            if (!RocolaOsSpotify.PuedePedir(out motivo)) return false;
            return !(RocolaOsSpotifyCatalogoApi.SinRed || RocolaOsSpotifyCatalogoApi.Frena || RocolaOsSpotifyCatalogoApi.Rechazada);
        }
        // lo que se ve (con el margen); se pone al dia cada vez que alguien pregunta (el hilo de la pantalla, los hilos de fondo)
        internal static bool Disponible { get { return Margen.Actualiza(Crudo(), Ahora(), Inmediato()); } }
        internal static float Alfa { get { Margen.Actualiza(Crudo(), Ahora(), Inmediato()); return Margen.Alfa(Ahora()); } }
        // (la 53) lo que ya se sabe que va a durar (Spotify frena con un 429 y su Retry-After, o rechaza la llave de la app): no hace falta esperar 10 s
        internal static bool InmediatoPrueba;
        private static bool Inmediato()
        {
            if (DisponiblePrueba.HasValue) return InmediatoPrueba;
            try { return RocolaOs.Activo && (RocolaOsSpotifyCatalogoApi.Frena || RocolaOsSpotifyCatalogoApi.Rechazada); } catch { return false; }
        }
        // ¿esta tarjeta o fila es de Spotify y hoy no se puede pedir?
        internal static bool Apagada { get { return !Disponible; } }

        // ============================================================== LA LISTA MEZCLADA DE LA SEMANA
        internal struct Cand
        {
            internal string Id; internal int Veces; internal long Orden; internal bool Spotify;
        }
        // las `max` mas pedidas: por veces; a igual de veces lo tuyo antes (como el buscador: lo tuyo antes a igual relevancia) y, dentro de lo mismo,
        // lo pedido hace menos tiempo (el Orden mayor); al final el id (para que el orden sea siempre el mismo)
        internal static List<Cand> Mezcla(IList<Cand> todas, int max)
        {
            List<Cand> r = new List<Cand>(todas ?? new List<Cand>());
            r.Sort(delegate (Cand a, Cand b)
            {
                int c = b.Veces.CompareTo(a.Veces); if (c != 0) return c;
                if (a.Spotify != b.Spotify) return a.Spotify ? 1 : -1;
                c = b.Orden.CompareTo(a.Orden); if (c != 0) return c;
                return string.CompareOrdinal(a.Id, b.Id);
            });
            if (r.Count > max) r.RemoveRange(max, r.Count - max);
            return r;
        }
    }

    // ================================================================== LA SEMANA DE LO PEDIDO A SPOTIFY (7 dias; rocola_semana_spotify.txt)
    // Los conteos son los de la semana de XP (AtraccionSemanaDatos: la misma ventana de 7 dias, el mismo dia de las 8 de la manana, el mismo tope de
    // 400 distintas por dia y la misma proteccion con el reloj mal puesto); aparte, por uri, lo que hace falta para ensenar la fila sin preguntar a
    // nadie: titulo, artista, duracion y si es explicita. Formato: «semana=1», «AAAA-MM-DD|veces|uri» (de la semana de XP) y «M|uri|ms|expl|artista|titulo».
    internal sealed class RocolaOsSpotifySemanaDatos
    {
        internal sealed class Meta { internal string Uri, Artista, Titulo; internal int DuracionMs, Explicita; }
        internal readonly AtraccionSemanaDatos Cuentas = new AtraccionSemanaDatos { GuardaLoDeAntes = false };
        private readonly Dictionary<string, Meta> metas = new Dictionary<string, Meta>(StringComparer.Ordinal);
        internal const int TopeMetas = 400;

        internal int Version { get { return Cuentas.Version; } }
        // una pedida de Spotify entro a la cola
        internal bool Cuenta(string uri, string titulo, string artista, int duracionMs, int explicita, string dia)
        {
            if (!RocolaOsSpotify.EsUriDeCancion(uri) || string.IsNullOrEmpty(dia)) return false;
            if (!Cuentas.Cuenta(uri, dia)) return false;
            Meta m;
            if (!metas.TryGetValue(uri, out m)) { m = new Meta { Uri = uri }; metas[uri] = m; }
            m.Titulo = Limpia(titulo); m.Artista = Limpia(artista); m.DuracionMs = Math.Max(0, duracionMs); m.Explicita = explicita;
            return true;
        }
        internal bool Poda(string hoy, bool relojCreible)
        {
            bool algo = Cuentas.Poda(hoy, relojCreible);
            if (algo)
            {
                List<string> sobran = new List<string>();
                foreach (string u in metas.Keys) if (!Cuentas.Orden.ContainsKey(u)) sobran.Add(u);
                for (int i = 0; i < sobran.Count; i++) metas.Remove(sobran[i]);
            }
            return algo;
        }
        internal Meta DeUri(string uri) { Meta m; return uri != null && metas.TryGetValue(uri, out m) ? m : null; }
        internal Dictionary<string, int> Suma(string hoy) { return Cuentas.Suma(hoy); }
        // (nada que rompa el formato de una linea)
        internal static string Limpia(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder sb = new StringBuilder(Math.Min(s.Length, 120));
            for (int i = 0; i < s.Length && sb.Length < 120; i++) { char c = s[i]; sb.Append(c < ' ' || c == '|' || c == (char)0x2028 || c == (char)0x2029 ? ' ' : c); }
            return sb.ToString().Trim();
        }
        internal string Texto(string hoy)
        {
            StringBuilder sb = new StringBuilder(Cuentas.Texto(hoy));
            Dictionary<string, int> suma = Cuentas.Suma(hoy);
            foreach (KeyValuePair<string, Meta> kv in metas)
            {
                if (!suma.ContainsKey(kv.Key)) continue;
                Meta m = kv.Value;
                sb.Append("M|").Append(m.Uri).Append('|').Append(m.DuracionMs.ToString(CultureInfo.InvariantCulture)).Append('|').Append(m.Explicita.ToString(CultureInfo.InvariantCulture))
                  .Append('|').Append(m.Artista ?? "").Append('|').Append(m.Titulo ?? "").Append("\r\n");
            }
            return sb.ToString();
        }
        internal bool Carga(string[] ls, string hoy, bool relojCreible)
        {
            if (!Cuentas.Carga(ls, hoy, relojCreible)) return false;
            for (int i = 1; i < ls.Length && metas.Count < TopeMetas; i++)
            {
                string s = ls[i]; if (s == null || !s.StartsWith("M|", StringComparison.Ordinal)) continue;
                string[] p = s.Substring(2).Split(new[] { '|' }, 5);
                int ms, ex;
                if (p.Length < 5 || !RocolaOsSpotify.EsUriDeCancion(p[0]) || !int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out ms)
                    || !int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out ex)) continue;
                metas[p[0]] = new Meta { Uri = p[0], DuracionMs = Math.Max(0, ms), Explicita = ex < 0 ? -1 : (ex > 0 ? 1 : 0), Artista = Limpia(p[3]), Titulo = Limpia(p[4]) };
            }
            return true;
        }
    }

    // ================================================================== «CARGANDO DE SPOTIFY…»
    internal sealed class RocolaOsSpotifyCargando
    {
        internal const int RetrasoMs = 700;     // el silencio debe pasar de esto para que salga
        internal const int MinimoMs = 1000;     // una vez que sale, se queda al menos esto
        private object actual; private long t0 = -1, visibleDesde = -1; private bool fin;
        internal bool Visible { get { return visibleDesde >= 0; } }
        internal long VisibleDesde { get { return visibleDesde; } }
        // item: la que suena (su identidad cambia con cada cancion); propia: es una pedida de Spotify de verdad (no la sustituida de una tuya);
        // sono: ya llego su primer sonido. Devuelve si se ve.
        internal bool Actualiza(long ahora, object item, bool propia, bool sono)
        {
            if (!ReferenceEquals(item, actual)) { actual = item; t0 = ahora; visibleDesde = -1; fin = false; }
            if (item == null || !propia) { visibleDesde = -1; return false; }
            if (fin) return false;
            if (visibleDesde >= 0)
            {
                if (sono && ahora - visibleDesde >= MinimoMs) { visibleDesde = -1; fin = true; return false; }
                return true;
            }
            if (sono) { fin = true; return false; }
            if (ahora - t0 > RetrasoMs) { visibleDesde = ahora; return true; }
            return false;
        }
        // el cuadro del anillo (8 por segundo, para no rehacer la imagen a cada cuadro): el mismo numero = la misma imagen
        internal static int Cuadro(long ahora) { return (int)((ahora / 125) & 7); }
    }

    internal static class RocolaOsSpotifySono
    {
        // lo que sono de verdad (el primer sonido de cada cancion de Spotify: lo apunta su fuente, desde el hilo del sonido)
        private static readonly ConcurrentDictionary<string, long> sonaron = new ConcurrentDictionary<string, long>(StringComparer.Ordinal);
        internal static void PrimerSonido(string uri) { if (uri != null) { if (sonaron.Count > 32 && !sonaron.ContainsKey(uri)) ExpulsaLaMasVieja(); sonaron[uri] = Environment.TickCount64; } }
        // (revision 51, S6) al pasar de 32 se va la mas vieja, no todas: antes el Clear() borraba tambien la que suena y «Cargando» volvia a salir
        private static void ExpulsaLaMasVieja()
        {
            string vieja = null; long t = long.MaxValue;
            foreach (KeyValuePair<string, long> kv in sonaron) if (kv.Value < t) { t = kv.Value; vieja = kv.Key; }
            long x; if (vieja != null) sonaron.TryRemove(vieja, out x);
        }
        internal static bool Sono(string uri) { return uri != null && sonaron.ContainsKey(uri); }
        internal static void Olvida(string uri) { long x; if (uri != null) sonaron.TryRemove(uri, out x); }
    }
}
