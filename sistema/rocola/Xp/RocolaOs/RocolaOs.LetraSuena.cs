// LA LETRA DE LO QUE SUENA, SOLO LOS DATOS (fase 11, grupo letras; FASE11_letras.md). Funcion «letra_cielo», ENCENDIDA de fabrica: solo PIDE
// la letra; NO SE DIBUJA NADA (el dibujo espera la maqueta y el si del dueno: decision del 20-11-2026, AGENTS.md).
// Al empezar a sonar una cancion (tuya o de Spotify; un video no), en el hilo «letra_cielo»:
//   1. LRCLIB (https://lrclib.net/api/get?track_name=&artist_name=&album_name=&duration=, sin llave, con un User-Agent generico con el nombre
//      del programa y nada del dueno): la letra SINCRONIZADA (syncedLyrics, LRC);
//   2. si no hay, la USLT del MP3 (sin tiempos; solo si es un MP3 tuyo);
//   3. si tampoco, la letra sin tiempos de LRCLIB (plainLyrics), si la dio.
// Lo que se sabe queda en una FOTO INMUTABLE (RocolaOsLetra: el proveedor, «LRCLIB» o «el MP3», si es sincronizada, sus tiempos y sus versos)
// y, en cada latido de la pantalla, otra foto inmutable con el VERSO QUE SE CANTA y el SIGUIENTE segun la posicion de lo que suena
// (RocolaOsLetraVerso): de ahi leera el dibujo cuando lo haya (RocolaOsLetraSuena.Verso, y RocolaOsLetra.En para una posicion mas fina).
// LAS LETRAS NO SE GUARDAN: cache en memoria (la sesion, 64 canciones) y en /run/rocola-xp/letras (lo vivo: se borra al apagar). Ni en los
// datos, ni en la bitacora, ni en el estado (/run/rocola-xp/letras/estado: solo numeros, sin texto de la letra).
// EL TOPE: si LRCLIB CONTESTO que no la tiene (y el MP3 tampoco), esa ya no se vuelve a pedir en la sesion; tras un fallo de la red (sin red,
// 5xx o 429) no se pide nada en 2 minutos, y esa cancion SI se vuelve a intentar la siguiente vez que suene pasado el freno (una peticion
// cada vez que empieza, nunca en bucle: la rocola esta prendida semanas y pudo arrancar sin red). Lo que esta en /run se toca al usarlo
// (el recorte quita lo menos usado). Si /api/get no la encuentra sin disco o sin duracion (o no las acepta: 400), una busqueda
// (/api/search) por titulo y artista, la de la duracion mas cercana (a 3 s si se sabe). Con ROCOLA_LETRA_API, un LRCLIB falso (las pruebas).
// Apagada (letra_cielo=0) o sin ROCOLA_OS: ni el hilo ni una peticion.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Threading;

namespace Rocola
{
    // LA LETRA DE UNA CANCION (inmutable)
    internal sealed class RocolaOsLetra
    {
        internal readonly string Ruta, Proveedor;   // Proveedor: «LRCLIB» o «el MP3»
        internal readonly bool Sincronizada;
        internal readonly double[] Tiempos;         // (s; solo si es sincronizada, en orden)
        internal readonly string[] Versos;
        // (4-12-2026, la letra palabra por palabra) el tiempo de cada palabra de cada verso, SI la letra lo trae (LRCLIB con hasWordSync); si no, null y se
        // estima. Se pone una sola vez, antes de publicar la letra (RocolaOs.LetraPalabras.cs)
        internal RocolaOsLetraPal[] Palabras;
        // (la 55, encargo L) la letra ALINEADA CON LA VOZ es otra foto con los MISMOS versos y sus tiempos corregidos: esta es la de LRCLIB de la que
        // sale (null en una sin alinear). Se pone una sola vez, antes de publicarla (RocolaOs.LetraAlinea.cs)
        internal RocolaOsLetra Original;
        internal bool DeIa;   // (la 64: los tiempos son de la IA; RocolaOs.LetraIa.cs)
        internal RocolaOsLetra Entera;   // (la 64: en una mezcla a media cancion, la de la IA sola: al volver a empezar la cancion se pone esta)
        internal double Ritmo = -1;   // (la 59: segundos por silaba de la cancion, se calcula una vez; RocolaOs.LetraPalabras.cs)
        internal RocolaOsLetra(string ruta, string proveedor, bool sincronizada, double[] tiempos, string[] versos)
        { Ruta = ruta; Proveedor = proveedor; Sincronizada = sincronizada; Tiempos = tiempos; Versos = versos; }
        // EL VERSO QUE SE CANTA en pos (s): su numero (-1 antes del primero o sin tiempos) y el siguiente que dice algo (-1 si no hay)
        internal int En(double pos, out int siguiente)
        {
            siguiente = -1;
            if (!Sincronizada || Tiempos == null || Tiempos.Length == 0) return -1;
            int lo = 0, hi = Tiempos.Length - 1, i = -1;
            while (lo <= hi) { int m = (lo + hi) >> 1; if (Tiempos[m] <= pos) { i = m; lo = m + 1; } else hi = m - 1; }
            for (int k = i + 1; k < Versos.Length; k++) if (Versos[k].Length > 0) { siguiente = k; break; }
            return i;
        }
    }
    // EL VERSO DE AHORA (inmutable; lo pone el latido)
    internal sealed class RocolaOsLetraVerso
    {
        internal readonly RocolaOsLetra Letra;
        internal readonly double Pos;
        internal readonly int Indice, Siguiente;
        internal RocolaOsLetraVerso(RocolaOsLetra l, double pos) { Letra = l; Pos = pos; Indice = l.En(pos, out Siguiente); }
        internal string Actual { get { return Indice >= 0 ? Letra.Versos[Indice] : null; } }
        internal string DespuesDice { get { return Siguiente >= 0 ? Letra.Versos[Siguiente] : null; } }
    }

    internal static class RocolaOsLetraSuena
    {
        // (la 59) LA LETRA A SU TIEMPO: sin clave nueva en pantalla; apagada (letra_a_tiempo=0), como antes
        internal const string ClaveATiempo = "letra_a_tiempo";
        internal static bool ATiempo { get { return RocolaOs.Activo && RocolaOs.AjusteSiNo(ClaveATiempo); } }
        internal const string UserAgent = "rocola-xp/1 (Rocola OS)";
        internal const int CacheMax = 64;
        internal static readonly int FrenoRedMs = FrenoDe(Environment.GetEnvironmentVariable("ROCOLA_LETRA_FRENO_MS"));   // (2 min; las pruebas lo acortan)
        private static int FrenoDe(string e) { int ms; return int.TryParse(e, NumberStyles.None, CultureInfo.InvariantCulture, out ms) && ms > 0 ? ms : 120000; }
        internal const int RunMax = 400, RunQueda = 300;   // (/run es memoria: con mas de 400 letras se borran las mas viejas hasta 300)
        internal sealed class Pedido { internal string Ruta, Titulo, Artista, Disco, Mp3; internal int Duracion; internal float Fundido = -1; internal bool DeSpotify, Sustituida; }   // (Sustituida: una tuya que suena desde Spotify; la 55, la letra alineada no se le pone)
        private static readonly Dictionary<string, RocolaOsLetra> cache = new Dictionary<string, RocolaOsLetra>(StringComparer.Ordinal);
        private static readonly Queue<string> orden = new Queue<string>();
        private static readonly HashSet<string> sinLetra = new HashSet<string>(StringComparer.Ordinal);   // (la sesion: LRCLIB contesto que no y el MP3 tampoco)
        private static readonly object cerrojo = new object();
        private static readonly AutoResetEvent despierta = new AutoResetEvent(false);
        private static Pedido pendiente;
        private static Thread hilo;
        private static volatile bool parar;
        private static RocolaOsLetra actual;             // la letra de lo que suena (o null)
        private static RocolaOsLetraVerso verso;         // el verso de ahora (o null)
        private static long buscaDesde;                  // (d60) desde cuando se busca la de lo que suena (0: ya se sabe si hay)
        private static string pidiendo;                  // la ruta que se esta buscando
        private static long peticiones, fallidas, frenoHasta = long.MinValue / 2;
        private static HttpClient http;

        // (la 68, el dueno: «un switch para quitar las liricas de las canciones y por ende desactivar la IA y todo lo relacionado») ¿VA LA LETRA? Su clave vale AL
        // MOMENTO, encendida o apagada, sin reabrir la rocola. Apagada: no se pide a LRCLIB, no se alinea, la IA se corta, no se dibuja y no va al celular
        internal const string Clave = "letra_cielo";
        internal static bool Va { get { return RocolaOs.Activo && RocolaOs.Encendida(Clave) && RocolaOs.AjusteSiNo(Clave); } }
        internal static volatile bool SeApago;   // (la fila la apago: aunque se encienda antes del siguiente latido, hay que soltar y pedir todo otra vez)
        internal static void Pon(bool v) { RocolaOs.PonAjuste(Clave, v ? "1" : "0"); if (!v) SeApago = true; }
        internal static RocolaOsLetra Cruda { get { return Volatile.Read(ref actual); } }   // (la que llego o la alineada: con ella trabaja quien la cambia)
        internal static RocolaOsLetra Actual { get { return RocolaOsLetraAjuste.Aplica(Volatile.Read(ref actual)); } }   // la que se ve: con lo que el dueno la movio desde su celular
        // (d60) ¿aun se busca? (30 s como mucho). Antes bastaba que sonara: el celular decia «Buscando la letra…» toda la cancion si no habia letra
        internal static bool EnBusca { get { long d = Volatile.Read(ref buscaDesde); return d != 0 && Environment.TickCount64 - d < 30000; } }
        internal static bool Buscando(string ruta) { return Volatile.Read(ref pidiendo) == ruta && EnBusca; }   // (la 59) la letra en el celular: ¿aun se esta buscando?
        internal static RocolaOsLetraVerso Verso { get { return Volatile.Read(ref verso); } }
        internal static long Peticiones { get { return Interlocked.Read(ref peticiones); } }
        internal static long Fallidas { get { return Interlocked.Read(ref fallidas); } }

        // ---------- desde la pantalla ----------
        internal static void Pide(Pedido p)
        {
            lock (cerrojo)
            {
                pendiente = p; Volatile.Write(ref pidiendo, p.Ruta); Volatile.Write(ref posAhora, 0); Volatile.Write(ref posCuando, 0); Volatile.Write(ref buscaDesde, Math.Max(1, Environment.TickCount64));
                RocolaOsLetra l; RocolaOsLetraAjuste.Suena(p.Ruta, p.Sustituida);
                Volatile.Write(ref actual, cache.TryGetValue(p.Ruta, out l) ? (p.Sustituida ? l : RocolaOsLetraAlinea.EnMemoria(l)) : null);   // (la 55: la alineada si ya se tiene; apagado, la misma)
                if (hilo == null) hilo = RocolaOs.Hilo("letra_cielo", Bucle);
            }
            despierta.Set();
        }
        internal static void Quita()
        {
            lock (cerrojo) { pendiente = null; Volatile.Write(ref buscaDesde, 0); Volatile.Write(ref pidiendo, null); Volatile.Write(ref actual, null); Volatile.Write(ref verso, null); }
            despierta.Set();
        }
        // el verso de la posicion de lo que suena (cada latido)
        private static double posAhora;   // (la 59: por donde va lo que suena, para no cambiar de letra a media cancion)
        // (la 64) por donde va AHORA: lo visto en el ultimo latido (es de hace hasta 1 s) mas lo que paso desde entonces. Con lo viejo, la letra de la IA podia
        // entrar contando el verso de antes y regresar uno que ya se cantaba
        private static long posCuando;
        internal static double PosVista
        {
            get
            {
                double p = Volatile.Read(ref posAhora); long c = Volatile.Read(ref posCuando);
                return c == 0 ? p : p + Math.Min(1.5, Math.Max(0, Environment.TickCount64 - c) / 1000.0);
            }
        }
        // (la 64, el celular) sube cada vez que la letra de lo que suena cambia: el telefono la vuelve a pedir
        private static RocolaOsLetra contada; private static int cambios, contadoAjuste;
        internal static int Cambios { get { lock (cerrojo) { int aj = RocolaOsLetraAjuste.Version; if (!ReferenceEquals(actual, contada) || aj != contadoAjuste) { contada = actual; contadoAjuste = aj; cambios++; } return cambios; } } }
        internal static void PonEnMemoria(string ruta, RocolaOsLetra l) { lock (cerrojo) { if (!cache.ContainsKey(ruta)) orden.Enqueue(ruta); cache[ruta] = l; } }   // (las pruebas)
        internal static void Mira(string ruta, double pos)
        {
            bool empezoOtraVez = false;
            if (Volatile.Read(ref pidiendo) == ruta) { empezoOtraVez = pos < Volatile.Read(ref posAhora) - 3; Volatile.Write(ref posAhora, pos); Volatile.Write(ref posCuando, Environment.TickCount64); }
            RocolaOsLetra l = Cruda;
            if (l == null || l.Ruta != ruta) { if (Verso != null) Volatile.Write(ref verso, null); return; }
            // (la 64) la misma otra vez (repetir, regresar): la mezcla traia los versos de antes del cambio con los tiempos viejos
            if (empezoOtraVez && l.Entera != null) lock (cerrojo) { if (ReferenceEquals(actual, l)) { Volatile.Write(ref actual, l.Entera); l = actual; } }
            // (la 55) la letra alineada con la voz: apagado el interruptor, vuelve la de LRCLIB al momento; encendido con la cancion ya sonando, se pide
            RocolaOsLetra la = RocolaOsLetraAlinea.Revisa(l);
            if (!ReferenceEquals(la, l)) { lock (cerrojo) { if (ReferenceEquals(Volatile.Read(ref actual), l)) Volatile.Write(ref actual, la); } l = Cruda; if (l == null || l.Ruta != ruta) return; }
            l = RocolaOsLetraAjuste.Aplica(l);
            RocolaOsLetraVerso v = Verso;
            if (v != null && v.Letra == l && v.Indice == l.En(pos, out _)) return;   // (el mismo verso: la misma foto)
            Volatile.Write(ref verso, new RocolaOsLetraVerso(l, pos));
            despierta.Set();
        }
        internal static void Para() { parar = true; despierta.Set(); }

        // ---------- el hilo ----------
        private static void Bucle()
        {
            string escrito = null;
            while (!parar)
            {
                Pedido p;
                lock (cerrojo) { p = pendiente; pendiente = null; }
                if (p != null)
                {
                    bool mejorable;
                    RocolaOsLetra l = Busca(p, out mejorable);
                    Pon(p, l);
                    if (mejorable && Va) PideMejor(p, l);
                    lock (cerrojo) { if (pendiente == null) Volatile.Write(ref buscaDesde, 0); }   // (d60: ya se sabe; si entre tanto empezo otra, sigue contando la suya)
                    RocolaOsLetraAlinea.Despierta();
                }
                string e = Estado();
                if (e != escrito) { escrito = e; EscribeEstado(e); }
                despierta.WaitOne(Va ? 5000 : -1);   // (la 53, Q7: todo lo que cambia el estado llama a despierta.Set(); antes despertaba cada segundo para armarlo y compararlo)
            }
        }
        // la letra de lo que suena, a la vista (la 55: la alineada con la voz si ya se tiene, o se encarga medirla; apagado, la misma)
        private static void Pon(Pedido p, RocolaOsLetra l)
        {
            RocolaOsLetra puesta = RocolaOsLetraAlinea.AlEmpezar(l, p);
            lock (cerrojo) { if (Volatile.Read(ref pidiendo) == p.Ruta) Volatile.Write(ref actual, puesta); }
            if (!p.Sustituida) RocolaOsLetraAlinea.Repasa(puesta);   // (d60)
        }
        internal static string Estado()
        {
            RocolaOsLetra l = Actual; RocolaOsLetraVerso v = Verso; string r = Volatile.Read(ref pidiendo);
            StringBuilder sb = new StringBuilder();
            sb.Append("letra=").Append(r == null ? "nada_suena" : l == null ? "ninguna" : l.Sincronizada ? "sincronizada" : "sin_tiempos").Append('\n');
            sb.Append("proveedor=").Append(l != null ? l.Proveedor : "").Append('\n');
            sb.Append("versos=").Append(l != null ? l.Versos.Length.ToString(CultureInfo.InvariantCulture) : "0").Append('\n');
            sb.Append("verso=").Append(v != null && v.Letra == l ? v.Indice.ToString(CultureInfo.InvariantCulture) : "-1").Append('\n');
            sb.Append("siguiente=").Append(v != null && v.Letra == l ? v.Siguiente.ToString(CultureInfo.InvariantCulture) : "-1").Append('\n');
            sb.Append("peticiones=").Append(Peticiones.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("fallidas=").Append(Fallidas.ToString(CultureInfo.InvariantCulture)).Append('\n');
            return sb.ToString();
        }
        private static void EscribeEstado(string e)
        {
            try
            {
                string d = RocolaOs.Run("rocola-xp/letras");
                Directory.CreateDirectory(d);
                string ruta = Path.Combine(d, "estado"), t = ruta + ".t";
                File.WriteAllText(t, e);
                File.Move(t, ruta, true);
            }
            catch { }
        }

        // (la 55, encargo L) LA LETRA ALINEADA de lo que suena: 'cambia' recibe la letra de ahora y devuelve la que la sustituye (o null: nada)
        internal static void Alinea(string ruta, Func<RocolaOsLetra, RocolaOsLetra> cambia)
        {
            lock (cerrojo)
            {
                if (Volatile.Read(ref pidiendo) != ruta) return;
                RocolaOsLetra n = cambia(Volatile.Read(ref actual));
                if (n == null) return;
                Volatile.Write(ref actual, n);
            }
            despierta.Set();
        }
        // (la 55, encargo L) LA LETRA DE LA SIGUIENTE DE LA COLA, para alinearla antes de que suene: de memoria, de /run o de LRCLIB, SIN GUARDARLA (ni en
        // memoria, ni en /run, ni lo que LRCLIB conteste que no: eso pasa al sonar). Solo la sincronizada de LRCLIB (o null). Desde el hilo «letra_alinea».
        // (la 59, barrido 2) lo que contesto se queda aqui (solo el de la siguiente) y al sonar se usa en vez de preguntarle a LRCLIB lo mismo otra vez
        private sealed class Adelanto { internal Pedido P; internal RocolaOsLetra L; internal string SinTiempos; internal bool Mejorable; }
        private static Adelanto adelanto;
        internal static RocolaOsLetra DeMemoria(string ruta) { RocolaOsLetra l; lock (cerrojo) return cache.TryGetValue(ruta, out l) ? l : null; }   // (d60)
        internal static RocolaOsLetra BuscaAdelantada(Pedido p)
        {
            RocolaOsLetra l;
            lock (cerrojo) { if (cache.TryGetValue(p.Ruta, out l)) return l; if (sinLetra.Contains(p.Ruta)) return null; }
            l = DeRun(p.Ruta);
            if (l != null) return l;
            string sinTiempos; bool contesto, mejorable;
            l = DeLrclib(p, out sinTiempos, out contesto, out mejorable);
            if (mejorable)
            {
                RocolaOsLetra m = Mejora(p, l);   // (la 59: la misma que se pondra al sonar)
                if (m != null) l = m;
                mejorable = m == null && Environment.TickCount64 < Interlocked.Read(ref frenoHasta);   // (la lista no contesto: se pide al sonar)
            }
            if (contesto) lock (cerrojo) adelanto = new Adelanto { P = p, L = l, SinTiempos = sinTiempos, Mejorable = mejorable };
            return l;
        }

        // (la 59, letra_a_tiempo) LA MEJOR: se pide la lista, y la que salga mejor queda para la proxima vez; ahora solo se cambia si aun no empezo a
        // cantarse un verso (que la letra no brinque a media cancion)
        private static void PideMejor(Pedido p, RocolaOsLetra l)
        {
            RocolaOsLetra m = Mejora(p, l);
            if (m == null) return;
            lock (cerrojo)
            {
                sinLetra.Remove(p.Ruta);
                if (!cache.ContainsKey(p.Ruta) && p.Duracion > 0) { orden.Enqueue(p.Ruta); while (orden.Count > CacheMax) cache.Remove(orden.Dequeue()); }
                if (p.Duracion > 0) cache[p.Ruta] = m;   // (d60: sin saber cuanto dura no se guarda; mira Busca)
            }
            if (p.Duracion > 0) ARun(m, p.Ruta);
            if (Volatile.Read(ref pidiendo) != p.Ruta || !SePuedeCambiar(Cruda, m, Volatile.Read(ref posAhora))) return;
            Pon(p, m);
        }
        // ¿se puede cambiar la que se ve? si no hay ninguna, si; una sin tiempos, solo al principio; con tiempos, antes del primer verso de las dos (la
        // posicion vista es de hace a lo mas un latido)
        internal const double MargenCambioS = 1.5;
        internal static bool SePuedeCambiar(RocolaOsLetra vista, RocolaOsLetra nueva, double pos)
        {
            if (vista == null) return true;
            if (!vista.Sincronizada) return pos < 5;
            return pos + MargenCambioS < Math.Min(PrimerVerso(vista), PrimerVerso(nueva));
        }
        private static double PrimerVerso(RocolaOsLetra l)
        {
            if (l != null && l.Sincronizada) for (int i = 0; i < l.Versos.Length; i++) if (l.Versos[i].Length > 0) return l.Tiempos[i];
            return double.MaxValue;
        }
        // la busqueda (/api/search) por titulo y artista, y la mejor de la lista; null si ninguna es mejor que la que se tiene
        private static RocolaOsLetra Mejora(Pedido p, RocolaOsLetra tengo)
        {
            if (Environment.TickCount64 < Interlocked.Read(ref frenoHasta)) return null;
            string api = Api, titulo = p.DeSpotify ? TituloLimpio(p.Titulo) : p.Titulo.Trim();
            string primero = p.DeSpotify ? ArtistaPrimero(p.Artista) : p.Artista.Trim();
            foreach (string ar in primero.Equals(p.Artista.Trim(), StringComparison.Ordinal) ? new[] { primero } : new[] { primero, p.Artista.Trim() })
            {
                int cod;
                string lista = Pide(api, api + "/api/search?track_name=" + Uri.EscapeDataString(titulo) + "&artist_name=" + Uri.EscapeDataString(ar), out cod);
                if (lista == null) return null;
                RocolaOsLetra m = LaMejor(p, lista, titulo, ar, tengo);
                if (m != null) return m;
            }
            return null;
        }
        // LA MEJOR DE LA LISTA: la misma cancion (titulo, artista y las marcas de otra grabacion de los dos lados), a 2 s como mucho; entre esas, primero
        // con palabras sanas, despues con versos y la duracion mas cercana. Solo si le gana a la que se tiene (palabras, o versos con tiempo)
        private static readonly string[] MarcasQueCuentan = { "vivo", "mezcla", "acustica", "karaoke" };
        private static string Marcas(string s)
        {
            string m = "," + RocolaOsCalidad.MarcasDe(s) + ",", r = "";
            foreach (string x in MarcasQueCuentan) if (m.IndexOf("," + x + ",", StringComparison.Ordinal) >= 0) r += x + " ";
            return r;
        }
        internal static RocolaOsLetra LaMejor(Pedido p, string lista, string titulo, string artista, RocolaOsLetra tengo)
        {
            string tt = RocolaOsCalidad.Normaliza(TituloLimpio(titulo)), aa = " " + RocolaOsCalidad.Normaliza(artista) + " ", marcas = Marcas(p.Titulo + " | " + p.Disco);
            try
            {
                using (JsonDocument d = JsonDocument.Parse(lista))
                {
                    if (d.RootElement.ValueKind != JsonValueKind.Array) return null;
                    RocolaOsLetra mejor = null; double puntos = double.MaxValue;
                    foreach (JsonElement e in d.RootElement.EnumerateArray())
                    {
                        if (e.ValueKind != JsonValueKind.Object) continue;
                        JsonElement v;
                        string t = e.TryGetProperty("trackName", out v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";
                        string a = e.TryGetProperty("artistName", out v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";
                        string disco = e.TryGetProperty("albumName", out v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";
                        if (RocolaOsCalidad.Normaliza(TituloLimpio(t)) != tt || Marcas(t + " | " + disco) != marcas) continue;
                        string an = " " + RocolaOsCalidad.Normaliza(a) + " ";
                        if (an.Trim().Length == 0 || (an.IndexOf(aa, StringComparison.Ordinal) < 0 && aa.IndexOf(an, StringComparison.Ordinal) < 0)) continue;
                        double dur = e.TryGetProperty("duration", out v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : 0;
                        double dif = p.Duracion > 0 && dur > 0 ? Math.Abs(dur - p.Duracion) : 0;
                        if (dif > 2) continue;
                        string sinTiempos;
                        RocolaOsLetra l = DeRegistro(p.Ruta, e, out sinTiempos);
                        if (l == null) continue;
                        double pts = dif + (l.Palabras != null ? 0 : 100);
                        if (pts < puntos) { puntos = pts; mejor = l; }
                    }
                    if (mejor == null) return null;
                    bool gana = tengo == null || !tengo.Sincronizada || (mejor.Palabras != null && tengo.Palabras == null);
                    return gana ? mejor : null;
                }
            }
            catch { return null; }
        }
        // LA LETRA CON TIEMPOS DE UN REGISTRO DE LRCLIB (o null; sinTiempos: su plainLyrics). (4-12-2026) si trae el tiempo de CADA PALABRA (hasWordSync)
        // sale de su lyricsfile (YAML); si no se entiende, de syncedLyrics
        internal static RocolaOsLetra DeRegistro(string ruta, JsonElement e, out string sinTiempos)
        {
            sinTiempos = null;
            if (e.ValueKind != JsonValueKind.Object) return null;
            JsonElement s;
            string yaml = null; bool conPalabras = false;
            if (e.TryGetProperty("hasWordSync", out s) && s.ValueKind == JsonValueKind.True
                && e.TryGetProperty("lyricsfile", out s) && s.ValueKind == JsonValueKind.String) { yaml = s.GetString(); conPalabras = true; }
            string lrc = e.TryGetProperty("syncedLyrics", out s) && s.ValueKind == JsonValueKind.String ? s.GetString() : null;
            if (e.TryGetProperty("plainLyrics", out s) && s.ValueKind == JsonValueKind.String) sinTiempos = s.GetString();
            RocolaOsLetra l = conPalabras ? RocolaOsLetraPalabras.DeLyricsfile(ruta, "LRCLIB", yaml) : null;
            // (la 59, letra_a_tiempo) palabras que no son de fiar: se usan los versos del registro y se reparten por silabas
            if (l != null && ATiempo)
            {
                RocolaOsLetra v = DeLrc(ruta, "LRCLIB", lrc);
                if (!RocolaOsLetraPalabras.Sanas(l, v)) { if (v != null) l = v; else l.Palabras = null; }
            }
            return l ?? DeLrc(ruta, "LRCLIB", lrc);
        }

        // LA LETRA DE UNA CANCION: de memoria, de /run, de LRCLIB, de su MP3 (en este orden). Tambien la usa la orden de prueba (sin hilo).
        // mejorable: LRCLIB acaba de contestar algo sin tiempos por palabra (PideMejor)
        internal static RocolaOsLetra Busca(Pedido p) { bool m; return Busca(p, out m); }
        private static RocolaOsLetra Busca(Pedido p, out bool mejorable)
        {
            mejorable = false;
            RocolaOsLetra l;
            lock (cerrojo) { if (cache.TryGetValue(p.Ruta, out l)) return l; }
            l = DeRun(p.Ruta);
            if (l == null)
            {
                lock (cerrojo) { if (sinLetra.Contains(p.Ruta)) return null; }   // (LRCLIB ya dijo que no en la sesion: nada, sin otra peticion)
                string sinTiempos; bool contesto;
                Adelanto a; lock (cerrojo) { a = adelanto; if (a != null && a.P.Ruta == p.Ruta) adelanto = null; }
                if (a != null && a.P.Ruta == p.Ruta && a.P.Duracion == p.Duracion && a.P.Titulo == p.Titulo && a.P.Artista == p.Artista && a.P.Disco == p.Disco)
                { l = a.L; sinTiempos = a.SinTiempos; contesto = true; mejorable = a.Mejorable; }
                else l = DeLrclib(p, out sinTiempos, out contesto, out mejorable);
                if (l == null && p.Mp3 != null)
                {
                    string uslt = null;
                    try { uslt = RocolaOsLetrasMp3.LetraDelMp3(p.Mp3); } catch { }
                    l = DeTexto(p.Ruta, "el MP3", false, uslt);
                }
                if (l == null && sinTiempos != null) l = DeTexto(p.Ruta, "LRCLIB", false, sinTiempos);
                // (d60) SIN SABER CUANTO DURA la cancion, la que contesto LRCLIB puede ser la de otra grabacion (con otros tiempos): vale para ahora, no se guarda (ni en
                // memoria ni en /run); en cuanto se sepa la duracion (RocolaOsLetraLatido) se pide con ella
                if (l != null && p.Duracion <= 0 && l.Proveedor == "LRCLIB") return l;
                if (l != null && !contesto) return l;   // (barrido 70) sin red solo se tiene la del MP3, sin tiempos: vale para ahora, y la proxima vez se pregunta otra vez
                if (l != null) ARun(l, p.Ruta);
                else if (contesto && p.Duracion > 0) lock (cerrojo) sinLetra.Add(p.Ruta);   // (sin contestar -freno, sin red, 5xx, 429-: la siguiente vez que suene)
            }
            if (l == null) return null;
            lock (cerrojo)
            {
                if (!cache.ContainsKey(p.Ruta)) { cache[p.Ruta] = l; orden.Enqueue(p.Ruta); while (orden.Count > CacheMax) cache.Remove(orden.Dequeue()); }
            }
            return l;
        }

        private static string Api
        {
            get { string e = Environment.GetEnvironmentVariable("ROCOLA_LETRA_API"); return string.IsNullOrEmpty(e) ? "https://lrclib.net" : e.TrimEnd('/'); }
        }
        private static HttpClient Http(string api)
        {
            if (http != null) return http;
            bool local = api.StartsWith("http://127.0.0.1", StringComparison.Ordinal);   // (las pruebas: sin el proxy del entorno)
            SocketsHttpHandler h = new SocketsHttpHandler { UseProxy = !local, ConnectTimeout = TimeSpan.FromSeconds(6), AutomaticDecompression = DecompressionMethods.All };
            HttpClient c = new HttpClient(h) { Timeout = TimeSpan.FromSeconds(10) };
            c.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", UserAgent);
            http = c;
            return c;
        }
        // LRCLIB: la sincronizada (o null), y en sinTiempos la que no trae tiempos, si la dio
        // contesto: LRCLIB dijo algo (200 o un 4xx que no es 429); false si no se pregunto (el freno) o no contesto (sin red, 5xx, 429)
        private static RocolaOsLetra DeLrclib(Pedido p, out string sinTiempos, out bool contesto, out bool mejorable)
        {
            sinTiempos = null; contesto = true; mejorable = false;
            if (string.IsNullOrWhiteSpace(p.Titulo) || string.IsNullOrWhiteSpace(p.Artista)) return null;
            if (Environment.TickCount64 < Interlocked.Read(ref frenoHasta)) { contesto = false; return null; }   // (la red fallo hace poco: nada)
            string api = Api;
            // (2-12-2026) una de Spotify trae el artista como «A, B, C» y el titulo con « - Remastered 2011»: LRCLIB pide el nombre tal cual lo tiene,
            // asi que se pregunta con el primer artista y el titulo limpio (si ese no esta, la busqueda prueba tambien con el artista entero)
            string titulo = p.DeSpotify ? TituloLimpio(p.Titulo) : p.Titulo.Trim();
            string artista = p.DeSpotify ? ArtistaPrimero(p.Artista) : p.Artista.Trim();
            StringBuilder u = new StringBuilder(api).Append("/api/get?track_name=").Append(Uri.EscapeDataString(titulo))
                .Append("&artist_name=").Append(Uri.EscapeDataString(artista));
            if (!string.IsNullOrWhiteSpace(p.Disco)) u.Append("&album_name=").Append(Uri.EscapeDataString(p.Disco.Trim()));
            if (p.Duracion > 0) u.Append("&duration=").Append(p.Duracion.ToString(CultureInfo.InvariantCulture));
            int cod;
            string cuerpo = Pide(api, u.ToString(), out cod);
            bool deGet = cuerpo != null;
            if (cuerpo == null && cod == 0) { contesto = false; return null; }
            // (2-12-2026) tras un 404 (o un 400) SIEMPRE una busqueda por titulo y artista, tambien con disco y duracion: /api/get solo acepta la
            // duracion a 2 s y el disco tal cual, y antes un 404 con los dos dejaba la cancion «sin letra» toda la sesion. Es una peticion a LRCLIB
            if (cuerpo == null && (cod == 400 || cod == 404))
            {
                string[] artistas = artista.Equals(p.Artista.Trim(), StringComparison.Ordinal) ? new[] { artista } : new[] { artista, p.Artista.Trim() };
                foreach (string ar in artistas)
                {
                    StringBuilder b = new StringBuilder(api).Append("/api/search?track_name=").Append(Uri.EscapeDataString(titulo))
                        .Append("&artist_name=").Append(Uri.EscapeDataString(ar));
                    string lista = Pide(api, b.ToString(), out cod);
                    if (lista == null) { contesto = cod != 0; return null; }
                    if (!lista.AsSpan().TrimStart().StartsWith("[")) { contesto = false; Interlocked.Increment(ref fallidas); return null; }   // (barrido 70: 200 con una pagina en vez de la lista)
                    cuerpo = DeLaLista(lista, p);
                    if (cuerpo != null) break;
                }
                if (cuerpo == null) return null;   // (el 404 o 400 de antes ya conto como fallida)
            }
            if (cuerpo == null) return null;
            try
            {
                using (JsonDocument d = JsonDocument.Parse(cuerpo))
                {
                    RocolaOsLetra l = DeRegistro(p.Ruta, d.RootElement, out sinTiempos);
                    if (l == null && sinTiempos == null) Interlocked.Increment(ref fallidas);
                    mejorable = deGet && ATiempo && (l == null || l.Palabras == null);
                    return l;
                }
            }
            // (barrido 70) 200 con una pagina, vacio o a medias (el WiFi que pide entrar, un servidor de paso): eso NO es «no hay letra»; se pide la proxima vez que suene
            catch (Exception ex) { contesto = false; Interlocked.Increment(ref fallidas); RocolaOs.Apunta("letra_cielo", "LRCLIB contesto algo raro (" + ex.GetType().Name + ")"); return null; }
        }
        // (2-12-2026) EL ARTISTA Y EL TITULO DE UNA DE SPOTIFY COMO LOS TIENE LRCLIB: el primer artista (la API los junta con «, ») y el titulo sin
        // la cola « - Remastered 2011», « - Single Version», « - Mono»... ni los parentesis de invitados o remasterizacion («(feat. X)», «(Remastered)»).
        // Lo demas del titulo («(En vivo)», «- Acoustic») se queda: es otra grabacion
        internal static string ArtistaPrimero(string a)
        {
            if (string.IsNullOrWhiteSpace(a)) return "";
            int k = a.IndexOf(", ", StringComparison.Ordinal);
            return (k > 0 ? a.Substring(0, k) : a).Trim();
        }
        private static readonly string[] ColasDeEdicion = { "remaster", "version", "mono", "stereo", "estereo", "edit", "single", "deluxe", "bonus", "original", "radio" };
        private static bool EsCola(string s)
        {
            string t = RocolaOsCalidad.Normaliza(s);
            if (t.Length == 0) return false;
            // por PALABRAS enteras (la sesion, al juntar: por trozos, «(Meditación)» llevaba «edit» y «(Monotonía)» «mono»); solo «remaster» vale
            // como principio («remastered», «remasterizado»)
            foreach (string w in t.Split(' '))
            {
                if (w.Length == 0) continue;
                if (w.StartsWith("remaster", StringComparison.Ordinal) || Array.IndexOf(ColasDeEdicion, w) >= 0) return true;
                if (w.Length == 4 && (w.StartsWith("19", StringComparison.Ordinal) || w.StartsWith("20", StringComparison.Ordinal)) && int.TryParse(w, out _)) return true;
            }
            return false;
        }
        internal static string TituloLimpio(string titulo)
        {
            string s = (titulo ?? "").Trim();
            if (s.Length == 0) return s;
            // los parentesis y corchetes de invitados o de edicion
            StringBuilder b = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '(' || c == '[')
                {
                    int f = s.IndexOf(c == '(' ? ')' : ']', i + 1);
                    if (f > i)
                    {
                        string dentro = s.Substring(i + 1, f - i - 1);
                        string n = " " + RocolaOsCalidad.Normaliza(dentro) + " ";
                        bool invitado = n.StartsWith(" feat ", StringComparison.Ordinal) || n.StartsWith(" ft ", StringComparison.Ordinal) || n.StartsWith(" featuring ", StringComparison.Ordinal) || n.StartsWith(" with ", StringComparison.Ordinal) || n.StartsWith(" con ", StringComparison.Ordinal);
                        if (invitado || EsCola(dentro)) { i = f; continue; }
                    }
                }
                b.Append(c);
            }
            s = b.ToString().Trim();
            int g = s.LastIndexOf(" - ", StringComparison.Ordinal);
            if (g > 0 && EsCola(s.Substring(g + 3))) s = s.Substring(0, g);
            s = s.Trim();
            return s.Length > 0 ? s : titulo.Trim();
        }
        // (2-12-2026) LA DURACION QUE SE MANDA A LRCLIB (solo admite 2 s de diferencia): lo que dura la grabacion. reader.TotalTime de una de
        // Spotify es esa duracion MAS el silencio que se entrego mientras Soloist arrancaba (de 0,3 a 3 s), asi que de una de Spotify sale la del
        // catalogo (0 si no se sabe: sin duracion, la busqueda por titulo y artista) y de una tuya que suena sustituida, la de su pareja
        internal static int DuracionDe(string ruta, double lectorSeg, int duracionParejaMs)
        {
            if (ruta != null && ruta.StartsWith("spotify:", StringComparison.Ordinal))
            {
                RocolaOsSpotifyPista pi;
                if (RocolaOsSpotify.Pistas.TryGetValue(ruta, out pi) && pi != null && pi.DuracionMs >= 1000) return (int)Math.Round(pi.DuracionMs / 1000.0);
                lectorSeg = 0;   // (d60) si el catalogo no la tiene, la que dice Soloist al sonar ('duracionParejaMs'); la del lector nunca
            }
            if (duracionParejaMs >= 1000) return (int)Math.Round(duracionParejaMs / 1000.0);
            return lectorSeg >= 1 ? (int)Math.Round(lectorSeg) : 0;
        }
        // UNA PETICION: el cuerpo (200) o null; cod = el codigo, 0 si no contesto (y entonces, 5xx y 429 tambien, el freno de 2 minutos)
        private static string Pide(string api, string url, out int cod)
        {
            cod = 0;
            if (RocolaOs.Activo && !Va) return null;   // (la 68: apagada a media busqueda, no sale otra peticion)
            try
            {
                Interlocked.Increment(ref peticiones);
                using (HttpResponseMessage r = Http(api).Send(new HttpRequestMessage(HttpMethod.Get, url)))
                {
                    int c = (int)r.StatusCode;
                    if (c != 200)
                    {
                        Interlocked.Increment(ref fallidas);
                        if (c != 404) RocolaOs.Apunta("letra_cielo", "LRCLIB contesto " + c.ToString(CultureInfo.InvariantCulture));
                        if (c >= 500 || c == 429) { Interlocked.Exchange(ref frenoHasta, Environment.TickCount64 + FrenoRedMs); return null; }
                        cod = c;
                        return null;
                    }
                    cod = 200;
                    using (StreamReader sr = new StreamReader(r.Content.ReadAsStream(), Encoding.UTF8)) return sr.ReadToEnd();
                }
            }
            catch (Exception ex)
            {
                Interlocked.Increment(ref fallidas);
                Interlocked.Exchange(ref frenoHasta, Environment.TickCount64 + FrenoRedMs);
                RocolaOs.Apunta("letra_cielo", "LRCLIB no contesto (" + ex.GetType().Name + "): nada en 2 minutos");
                return null;
            }
        }
        // DE LO QUE DIO /api/search (una lista): la de la duracion mas cercana (a 3 s o menos si se sabe), mejor si es sincronizada; su JSON o null
        // (la 59, barrido 2) y que SEA LA MISMA CANCION: la lista trae las que llevan esas palabras («Amigo» de Roberto Carlos daba «Mi Querido, Mi Viejo, Mi
        // Amigo», «Te quiero» de Jose Jose daba «Te Quiero, Te Quiero, Te Quiero» de Jose Alfredo) y con la duracion parecida se ensenaba la letra de otra
        private static string DeLaLista(string lista, Pedido p)
        {
            int duracion = p.Duracion; string marcas = Marcas(p.Titulo + " | " + p.Disco);
            try
            {
                using (JsonDocument d = JsonDocument.Parse(lista))
                {
                    if (d.RootElement.ValueKind != JsonValueKind.Array) return null;
                    string mejor = null; double puntos = double.MaxValue;
                    foreach (JsonElement e in d.RootElement.EnumerateArray())
                    {
                        if (e.ValueKind != JsonValueKind.Object) continue;
                        JsonElement v;
                        bool sinc = e.TryGetProperty("syncedLyrics", out v) && v.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(v.GetString());
                        bool plana = e.TryGetProperty("plainLyrics", out v) && v.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(v.GetString());
                        if (!sinc && !plana) continue;
                        double dur = e.TryGetProperty("duration", out v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : 0;
                        double dif = duracion > 0 && dur > 0 ? Math.Abs(dur - duracion) : 0;
                        if (duracion > 0 && dur > 0 && dif > 3) continue;
                        string t = Texto(e, "trackName");
                        if (!EsLaMisma(p, t, Texto(e, "artistName"))) continue;
                        bool pal = e.TryGetProperty("hasWordSync", out v) && v.ValueKind == JsonValueKind.True;
                        double pts = dif + (sinc ? 0 : 100) - (pal ? 0.25 : 0);   // (4-12-2026: a igual duracion, la que trae el tiempo de cada palabra)
                        if (Marcas(t + " | " + Texto(e, "albumName")) != marcas) pts += 50;   // (en vivo, acustica, mezcla...: la de la otra grabacion, solo si no hay de la suya)
                        if (pts < puntos) { puntos = pts; mejor = e.GetRawText(); }
                    }
                    return mejor;
                }
            }
            catch { return null; }
        }

        private static string Texto(JsonElement e, string campo) { JsonElement v; return e.TryGetProperty(campo, out v) && v.ValueKind == JsonValueKind.String ? v.GetString() : ""; }
        // ¿es la misma cancion? un artista de los dos lados (pegado: «Los Freddy's» = «Los Freddys») y el titulo igual: tal cual, o sin parentesis, sin la cola
        // « - ...» y sin articulos ni «y» («Rock & Roll» = «Rock and Roll»). Los titulos de LRCLIB los escribe la gente: mas estricto se perdian letras buenas
        internal static bool EsLaMisma(Pedido p, string titulo, string artista)
        {
            if (!UnoDe(p.Artista, artista) && !UnoDe(artista, p.Artista)) return false;
            if (RocolaOsCalidad.Normaliza(p.Titulo) == RocolaOsCalidad.Normaliza(titulo)) return true;
            string a = Nucleo(p.Titulo), b = Nucleo(titulo);
            return a.Length > 0 && b.Length > 0 && (a == b || a == Nucleo(SinCola(titulo)) || b == Nucleo(SinCola(p.Titulo)));
        }
        private static string SinCola(string t) { int g = t.IndexOf(" - ", StringComparison.Ordinal); return g > 0 ? t.Substring(0, g) : t; }
        private static readonly string[] Sueltas = { "el", "la", "los", "las", "un", "una", "the", "y", "and", "n" };
        private static string Nucleo(string t)
        {
            string s = RocolaOsCalidad.TituloBase(t), r = "";
            foreach (string w in s.Split(' ')) if (Array.IndexOf(Sueltas, w) < 0) r += w + " ";
            return r.Length > 0 ? r.TrimEnd() : s;
        }
        private static bool UnoDe(string partes, string entero)
        {
            string e = RocolaOsCalidad.Normaliza(entero).Replace(" ", "");
            foreach (string x in RocolaOsCalidad.PartesArtista((partes ?? "").Replace("&", " y ").Replace(",", " y ").Replace(";", " y ").Replace("/", " y ")))
                if (e.IndexOf(x.Replace(" ", ""), StringComparison.Ordinal) >= 0) return true;
            return false;
        }

        // ---------- leer una letra ----------
        // UNA LRC: «[mm:ss.xx]texto» (uno o varios tiempos por renglon; [offset:+/-ms]; las demas etiquetas no cuentan). null si no tiene tiempos.
        internal static RocolaOsLetra DeLrc(string ruta, string proveedor, string lrc)
        {
            if (string.IsNullOrWhiteSpace(lrc)) return null;
            List<KeyValuePair<double, string>> l = new List<KeyValuePair<double, string>>();
            double offset = 0;
            foreach (string crudo in lrc.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
            {
                string r = crudo.Trim();
                List<double> ts = new List<double>();
                int i = 0;
                while (i < r.Length && r[i] == '[')
                {
                    int f = r.IndexOf(']', i);
                    if (f < 0) break;
                    string et = r.Substring(i + 1, f - i - 1);
                    double t;
                    if (Tiempo(et, out t)) ts.Add(t);
                    else if (et.StartsWith("offset:", StringComparison.OrdinalIgnoreCase))
                    {
                        double ms;
                        if (double.TryParse(et.Substring(7).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out ms) && double.IsFinite(ms) && Math.Abs(ms) <= 1e9) offset = ms / 1000.0;   // (30-11-2026, revision de sistema-48: +-1e6 s; uno mayor se ignora)
                    }
                    i = f + 1;
                }
                if (ts.Count == 0) continue;
                string texto = RocolaOsLetraPalabras.LimpiaMarcas(r.Substring(i).Trim());   // (4-12-2026: las marcas <mm:ss.xx> del LRC mejorado no salen como texto)
                foreach (double t in ts) l.Add(new KeyValuePair<double, string>(t, texto));
            }
            if (l.Count == 0) return null;
            // (orden estable por tiempo)
            KeyValuePair<double, string>[] a = l.ToArray();
            int[] idx = new int[a.Length]; for (int k = 0; k < idx.Length; k++) idx[k] = k;
            Array.Sort(idx, (x, y) => a[x].Key != a[y].Key ? a[x].Key.CompareTo(a[y].Key) : x.CompareTo(y));
            double[] tiempos = new double[a.Length]; string[] versos = new string[a.Length];
            for (int k = 0; k < idx.Length; k++) { tiempos[k] = Math.Max(0, a[idx[k]].Key - offset); versos[k] = a[idx[k]].Value; }
            return new RocolaOsLetra(ruta, proveedor, true, tiempos, versos);
        }
        // «mm:ss», «mm:ss.xx», «mm:ss.xxx» o «mm:ss:xx»
        private static bool Tiempo(string s, out double t)
        {
            t = 0;
            int c = s.IndexOf(':');
            if (c <= 0) return false;
            int mm;
            if (!int.TryParse(s.Substring(0, c), NumberStyles.None, CultureInfo.InvariantCulture, out mm)) return false;
            string resto = s.Substring(c + 1);
            int c2 = resto.IndexOf(':');
            if (c2 >= 0) resto = resto.Substring(0, c2) + "." + resto.Substring(c2 + 1);
            double ss;
            if (resto.Length == 0 || !char.IsDigit(resto[0]) || !double.TryParse(resto, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out ss) || ss >= 60) return false;
            t = mm * 60 + ss;
            return true;
        }
        // UNA SIN TIEMPOS: sus renglones (null si no tiene texto)
        internal static RocolaOsLetra DeTexto(string ruta, string proveedor, bool _, string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return null;
            List<string> v = new List<string>();
            foreach (string r in texto.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n')) v.Add(r.Trim());
            while (v.Count > 0 && v[v.Count - 1].Length == 0) v.RemoveAt(v.Count - 1);
            while (v.Count > 0 && v[0].Length == 0) v.RemoveAt(0);
            return v.Count == 0 ? null : new RocolaOsLetra(ruta, proveedor, false, null, v.ToArray());
        }

        // ---------- /run (lo vivo: se va al apagar) ----------
        private static string RutaRun(string ruta)
        {
            ulong h = 14695981039346656037UL; foreach (char ch in ruta) { h ^= ch; h *= 1099511628211UL; }
            return Path.Combine(RocolaOs.Run("rocola-xp/letras"), h.ToString("x16", CultureInfo.InvariantCulture) + ".lrc");
        }
        // el archivo: «proveedor TAB 1|0 TAB ruta» y luego la letra (LRC con sus tiempos, o el texto)
        private static void ARun(RocolaOsLetra l, string ruta)
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.Append(l.Proveedor).Append('\t').Append(l.Sincronizada ? "1" : "0").Append('\t').Append(ruta.Replace('\n', ' ')).Append('\n');
                for (int i = 0; i < l.Versos.Length; i++)
                {
                    if (l.Sincronizada)
                    {
                        long totMs = (long)Math.Round(Math.Max(0, l.Tiempos[i]) * 1000.0);
                        int mm = (int)(totMs / 60000); double ss = (totMs % 60000) / 1000.0;
                        sb.Append('[').Append(mm.ToString("00", CultureInfo.InvariantCulture)).Append(':').Append(ss.ToString("00.000", CultureInfo.InvariantCulture)).Append(']');
                    }
                    sb.Append(l.Versos[i]).Append('\n');
                }
                if (l.Sincronizada) sb.Append(RocolaOsLetraPalabras.APalabras(l));   // (4-12-2026: el tiempo de cada palabra, si la letra lo trae; DeLrc salta lo que no empieza con «[»)
                string f = RutaRun(ruta), d = Path.GetDirectoryName(f);
                Directory.CreateDirectory(d);
                File.WriteAllText(f + ".t", sb.ToString(), new UTF8Encoding(false));
                File.Move(f + ".t", f, true);
                RecortaRun(d, f);
            }
            catch { }
        }
        // EL TOPE DE /run: una rocola prendida meses no llena la memoria con letras (se quitan las de fecha mas vieja; nunca la que se acaba de poner)
        private static void RecortaRun(string d, string puesta)
        {
            try
            {
                string[] fs = Directory.GetFiles(d, "*.lrc");
                if (fs.Length <= RunMax) return;
                Array.Sort(fs, delegate (string a, string b) { return File.GetLastWriteTimeUtc(a).CompareTo(File.GetLastWriteTimeUtc(b)); });
                for (int i = 0, sobran = fs.Length - RunQueda; i < fs.Length && sobran > 0; i++)
                {
                    if (string.Equals(fs[i], puesta, StringComparison.Ordinal)) continue;
                    try { File.Delete(fs[i]); sobran--; } catch { }
                }
            }
            catch { }
        }
        private static RocolaOsLetra DeRun(string ruta)
        {
            try
            {
                string f = RutaRun(ruta);
                if (!File.Exists(f)) return null;
                string s = File.ReadAllText(f, Encoding.UTF8);
                int n = s.IndexOf('\n');
                if (n < 0) return null;
                string[] c = s.Substring(0, n).Split('\t');
                if (c.Length < 3 || c[2] != ruta.Replace('\n', ' ')) return null;   // (otra cancion con el mismo resumen: no)
                try { File.SetLastWriteTimeUtc(f, DateTime.UtcNow); } catch { }   // (usada: el recorte de /run quita las menos usadas)
                string cuerpo = s.Substring(n + 1);
                if (c[1] != "1") return DeTexto(ruta, c[0], false, cuerpo);
                RocolaOsLetra l = DeLrc(ruta, c[0], cuerpo);
                RocolaOsLetraPalabras.DePalabras(l, cuerpo);
                return l;
            }
            catch { return null; }
        }

        // ---------- la orden de prueba ----------
        // rocola-xp --prueba-letra-cielo TITULO ARTISTA DISCO DURACION MP3|- POS... : busca la letra como el hilo (LRCLIB con ROCOLA_LETRA_API,
        // el MP3, /run con ROCOLA_RUN) y dice, sin la letra entera, el proveedor y el verso de cada posicion; con «otra», busca otra vez; con
        // «cancion=TITULO», otra vuelta con otra cancion (sin MP3, el mismo artista, disco y duracion); con «pausa=MS», espera antes de la siguiente
        internal static int Prueba(string[] a)
        {
            if (a.Length < 5) { Console.Error.WriteLine("uso: --prueba-letra-cielo TITULO ARTISTA DISCO DURACION MP3|- [POS...] [otra] [cancion=TITULO] [pausa=MS]"); return 2; }
            int dur; int.TryParse(a[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out dur);
            Pedido p = new Pedido { Titulo = a[0], Artista = a[1], Disco = a[2], Duracion = dur, Mp3 = a[4] == "-" ? null : a[4] };
            p.Ruta = p.Mp3 ?? ("prueba:" + a[0] + "|" + a[1]);
            List<Pedido> vueltas = new List<Pedido> { p };
            List<int> pausas = new List<int> { 0 };
            List<double> pos = new List<double>();
            for (int i = 5; i < a.Length; i++)
            {
                if (a[i] == "otra") { vueltas.Add(p); pausas.Add(0); continue; }
                // spotify=URI|DURMS|LECTORSEG: es una de Spotify (el catalogo dice que dura DURMS y el lector, con la espera de Soloist, LECTORSEG):
                // la duracion que se manda sale de DuracionDe, como en el latido de la rocola (2-12-2026)
                if (a[i].StartsWith("spotify=", StringComparison.Ordinal))
                {
                    string[] f = a[i].Substring(8).Split('|'); int dms = 0; double lec = 0;
                    if (f.Length >= 2) int.TryParse(f[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out dms);
                    if (f.Length >= 3) double.TryParse(f[2], NumberStyles.Float, CultureInfo.InvariantCulture, out lec);
                    p.Ruta = f[0]; p.Mp3 = null; p.DeSpotify = true;
                    RocolaOsSpotify.Pistas[f[0]] = new RocolaOsSpotifyPista { Uri = f[0], Titulo = a[0], Artista = a[1], Disco = a[2], DuracionMs = dms };
                    p.Duracion = DuracionDe(f[0], lec, 0);
                    Console.WriteLine("duracion_enviada=" + p.Duracion.ToString(CultureInfo.InvariantCulture));
                    continue;
                }
                if (a[i].StartsWith("cancion=", StringComparison.Ordinal))
                {
                    string t = a[i].Substring(8);
                    vueltas.Add(new Pedido { Titulo = t, Artista = a[1], Disco = a[2], Duracion = dur, Ruta = "prueba:" + t + "|" + a[1] }); pausas.Add(0); continue;
                }
                int ms;
                if (a[i].StartsWith("pausa=", StringComparison.Ordinal) && int.TryParse(a[i].Substring(6), NumberStyles.None, CultureInfo.InvariantCulture, out ms)) { pausas[pausas.Count - 1] += ms; continue; }
                double x; if (double.TryParse(a[i], NumberStyles.Float, CultureInfo.InvariantCulture, out x)) pos.Add(x);
            }
            for (int v = 0; v < vueltas.Count; v++)
            {
                if (v > 0 && pausas[v - 1] > 0) Thread.Sleep(pausas[v - 1]);
                // como el hilo: si LRCLIB contesto algo sin palabras, se pide la lista (y la mejor queda en memoria y en /run)
                bool mejorable;
                RocolaOsLetra l = Busca(vueltas[v], out mejorable);
                if (mejorable) { PideMejor(vueltas[v], l); l = Busca(vueltas[v]); }
                Console.WriteLine("vuelta=" + (v + 1).ToString(CultureInfo.InvariantCulture) + " letra=" + (l == null ? "ninguna" : l.Sincronizada ? "sincronizada" : "sin_tiempos")
                    + " proveedor=" + (l != null ? l.Proveedor : "") + " versos=" + (l != null ? l.Versos.Length : 0).ToString(CultureInfo.InvariantCulture)
                    + " peticiones=" + Peticiones.ToString(CultureInfo.InvariantCulture) + " fallidas=" + Fallidas.ToString(CultureInfo.InvariantCulture) + " cancion=" + vueltas[v].Titulo + " palabras=" + (l != null && l.Palabras != null ? "si" : "no"));
                if (l == null || v > 0) continue;
                foreach (double x in pos)
                {
                    RocolaOsLetraVerso vv = new RocolaOsLetraVerso(l, x);
                    Console.WriteLine("pos=" + x.ToString("0.###", CultureInfo.InvariantCulture) + " verso=" + vv.Indice.ToString(CultureInfo.InvariantCulture) + " «" + (vv.Actual ?? "") + "»"
                        + " siguiente=" + vv.Siguiente.ToString(CultureInfo.InvariantCulture) + " «" + (vv.DespuesDice ?? "") + "»");
                }
            }
            return 0;
        }
    }

    public partial class Form1
    {
        private string rocolaOsLetraRuta;            // lo que suena (su ruta), visto por el latido
        private long rocolaOsLetraDesdeMs;
        private bool rocolaOsLetraSust;   // (barrido 70) se pidio para la que suena desde Spotify en lugar de tu MP3
        private bool rocolaOsLetraPedida, rocolaOsLetraSinDur;   // (SinDur, d60: se pidio sin saber cuanto dura)

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraLetraCielo()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = "letra_cielo",
                Que = "la letra de lo que suena en el cielo del reposo (LRCLIB, o la del MP3): se pide y se dibuja (RocolaOs.LetraCielo.cs)",
                DeFabrica = true, EnVivo = true,
                // (4-12-2026) la letra palabra por palabra: encendida de fabrica; apagada, el verso que se canta se enciende entero como antes. Vale al momento
                Claves = new RocolaOsClave[]
                {
                    RocolaOsClave.SiNo(RocolaOsLetraSuena.ClaveATiempo, true, true, "la letra va con la voz: en Spotify sin contar la espera ni los cortes de la red, los versos sin tiempos por palabra no se estiran en los solos y se pide la mejor letra (1), o como antes (0)"),
                    RocolaOsClave.SiNo("letra_palabras", true, true, "la letra del cielo se enciende palabra por palabra mientras se dice (1) o el verso entero (0)"),
                    RocolaOsClave.SiNo(RocolaOsLetraDia.F, true, true, "la letra del cielo, con luz de dia: lo cantado en dorado (1) o todo en blanco (0); de noche, siempre en blanco"),
                    // (la 55, encargo L) la letra alineada con la voz y el pequeno adelanto (RocolaOs.LetraAlinea.cs): apagada, ni se mide ni se adelanta
                    RocolaOsClave.SiNo(RocolaOsLetraAlinea.Clave, true, true, "la letra de LRCLIB se alinea con la voz de la cancion y cada verso se ilumina un poco antes (1) o tal cual viene (0)"),
                    RocolaOsClave.SiNo(RocolaOsLetraIa.Clave, true, true, "con letra_alinea, una IA que va dentro de la rocola pone cada palabra de tus MP3 en su momento (1) o solo la alineacion de siempre (0)"),
                    RocolaOsClave.Entero(RocolaOsLetraAlinea.ClaveAdelanto, 150, 0, RocolaOsLetraAlinea.AdelantoMaxMs, true, "cuanto antes de su tiempo se ilumina cada verso con la letra alineada (ms)"),
                },
                Latido = f => f.RocolaOsLetraLatido(),
                Vivo = (f, sb) =>
                {
                    RocolaOsLetra l = RocolaOsLetraSuena.Actual; RocolaOsLetraVerso v = RocolaOsLetraSuena.Verso;
                    sb.Append("letra_cielo=").Append(!RocolaOsLetraSuena.Va ? "apagada" : l == null ? "ninguna" : (l.Sincronizada ? "sincronizada " : "sin_tiempos ") + (l.Proveedor == "LRCLIB" ? "LRCLIB" : "MP3"))
                      .Append(" verso=").Append(v != null ? v.Indice.ToString(CultureInfo.InvariantCulture) : "-1")
                      .Append(" peticiones=").Append(RocolaOsLetraSuena.Peticiones.ToString(CultureInfo.InvariantCulture)).Append('\n');
                    if (RocolaOsLetraIa.Pedida)
                        sb.Append("letra_ia=").Append(RocolaOsLetraIa.Hechas.ToString(CultureInfo.InvariantCulture)).Append('/')
                          .Append(RocolaOsLetraIa.NoSeguras.ToString(CultureInfo.InvariantCulture)).Append('/').Append(RocolaOsLetraIa.Fallas.ToString(CultureInfo.InvariantCulture)).Append(" (hechas/no seguras/fallas)\n");
                },
                ParaAlCerrar = r => { RocolaOsLetraSuena.Para(); RocolaOsLetraAlinea.Para(); },
            });
            RocolaOsOrdenes.Si("--prueba-letra-cielo", RocolaOsLetraSuena.Prueba);
            RocolaOsOrdenes.Si("--prueba-letra-alinea", RocolaOsLetraAlineaPrueba.Corre);
            RocolaOsOrdenes.ConHilos("--prueba-letra-ia", RocolaOsLetraIaPrueba.Corre);
            RocolaOsOrdenes.Si("--prueba-letra-a-tiempo", RocolaOsLetraATiempoPrueba);
        }

        // EL LATIDO (1 s, en la pantalla): si empezo a sonar otra cancion, se pide su letra (con su duracion, en cuanto se sepa); y el verso de ahora
        private bool rocolaOsLetraFuera;
        private void RocolaOsLetraLatido()
        {
            bool apagada = !RocolaOsLetraSuena.Va, seApago = RocolaOsLetraSuena.SeApago;
            if (apagada || seApago)
            {   // (la 68) APAGADA: se suelta todo una vez (lo que se pide, lo que se alinea y la IA) y no se vuelve a mirar nada
                RocolaOsLetraSuena.SeApago = false;
                if (!rocolaOsLetraFuera)
                {
                    rocolaOsLetraFuera = true; rocolaOsLetraRuta = null; rocolaOsLetraPedida = rocolaOsLetraSinDur = false; rocolaOsLetraSp = null;
                    RocolaOsLetraSuena.Quita(); RocolaOsLetraAlinea.Suena(null); RocolaOsLetraAlinea.Siguiente(null); RocolaOsLetraIa.SueltaOido();
                    RocolaOs.Apunta("letra_cielo", "la letra de las canciones esta apagada: ni se pide, ni se alinea, ni va la IA");
                }
                if (apagada) return;
            }
            if (rocolaOsLetraFuera) { rocolaOsLetraFuera = false; RocolaOs.Apunta("letra_cielo", "la letra de las canciones, encendida otra vez"); }
            PlayItem np = nowPlaying;
            RocolaOsLetraApunta(np == null || np.IsVideo ? null : reader);
            if (np == null || np.IsVideo || np.Song == null || string.IsNullOrEmpty(np.Song.Path))
            {
                if (rocolaOsLetraRuta != null) { rocolaOsLetraRuta = null; RocolaOsLetraSuena.Quita(); RocolaOsLetraAlinea.Suena(null); }
                return;
            }
            string ruta = np.Song.Path;
            long ahora = Environment.TickCount64;
            if (ruta != rocolaOsLetraRuta) { rocolaOsLetraRuta = ruta; rocolaOsLetraDesdeMs = ahora; rocolaOsLetraPedida = rocolaOsLetraSinDur = false; RocolaOsLetraSuena.Quita(); RocolaOsLetraAlinea.Suena(ruta); }
            // (barrido 70) LA MISMA CANCION, OTRA GRABACION: Spotify fallo y sigue tu MP3, o al repetirla suena de la otra. Su letra se pide otra vez (esta en memoria: no parpadea), con su
            // ajuste y su alineacion. Antes seguia tratada como la de Spotify toda la cancion
            if (rocolaOsLetraPedida && reader != null && (reader is RocolaOsFuenteCalidad) != rocolaOsLetraSust && !ruta.StartsWith("spotify:", StringComparison.Ordinal)) {
                rocolaOsLetraPedida = rocolaOsLetraSinDur = false; rocolaOsLetraDesdeMs = ahora;
                RocolaOs.Apunta("letra_cielo", "la letra se pide otra vez: la misma cancion suena ahora " + (rocolaOsLetraSust ? "de tu MP3" : "desde Spotify"));
            }
            if (!rocolaOsLetraPedida || rocolaOsLetraSinDur)
            {
                // (2-12-2026) la duracion de la GRABACION (RocolaOsLetraSuena.DuracionDe): la del catalogo si es de Spotify, la de su pareja si es una
                // tuya que suena desde Spotify; reader.TotalTime solo para una tuya de siempre
                bool deSp = ruta.StartsWith("spotify:", StringComparison.Ordinal);
                double total = 0; int durPar = 0; bool sust = false, mudo = false;
                try
                {
                    IAudioSource r = reader;
                    RocolaOsFuenteCalidad fc = r as RocolaOsFuenteCalidad;
                    if (fc != null) sust = true;
                    if (fc != null && fc.Par != null) { durPar = fc.Par.DurSpMs > 0 ? fc.Par.DurSpMs : fc.Par.DurMp3Ms; }
                    else if (!deSp && r != null) total = r.TotalTime.TotalSeconds;
                    RocolaOsFuenteSpotify sp = r as RocolaOsFuenteSpotify;
                    if (sp != null) { durPar = sp.CancionMs; mudo = sp.CuadrosSonido == 0; }   // (d60: la que dice Soloist al sonar)
                }
                catch { }
                int dur = RocolaOsLetraSuena.DuracionDe(ruta, total, durPar);
                // (la duracion aun no se sabe: hasta 5 s, y si no, sin ella; d60: una de Spotify que el catalogo no tiene, hasta que suene, 30 s como mucho)
                if (dur < 1 && !rocolaOsLetraPedida && ahora - rocolaOsLetraDesdeMs < (mudo ? 30000 : 5000)) return;
                if (dur >= 1 || !rocolaOsLetraPedida) RocolaOsLetraPideLa(np, ruta, dur, deSp, sust);
            }
            RocolaOsLetraSuena.Mira(ruta, RocolaOsLetraPos());
            if (RocolaOsLetraAlinea.Va)
            {
                if (RocolaOsLetraPareja.Va) RocolaOsLetraPareja.Falta(RestanDeLaQueSuena());   // (duo-picos) cuanto tiempo hay para preparar la siguiente sin prisa
                RocolaOsLetraAlineaSiguiente();
            }
        }
        private void RocolaOsLetraPideLa(PlayItem np, string ruta, int dur, bool deSp, bool sust)
        {
            rocolaOsLetraSust = sust; rocolaOsLetraPedida = true; rocolaOsLetraSinDur = dur < 1;   // (d60: pedida sin saber cuanto dura, se pide otra vez en cuanto se sepa)
            Track t = np.Song;
            string artista = !string.IsNullOrEmpty(t.Artist) ? t.Artist : np.Disc != null ? np.Disc.Artist ?? "" : "";
            string disco = !string.IsNullOrEmpty(t.Album) ? t.Album : np.Disc != null && !RocolaOsEsSpotify(np.Disc) ? np.Disc.Name ?? "" : "";
            if (disco.Length == 0 && np.Disc != null && RocolaOsEsSpotify(np.Disc)) disco = np.Disc.Name ?? "";
            bool mp3 = ruta.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) && !ruta.StartsWith("spotify:", StringComparison.Ordinal);
            RocolaOsLetraSuena.Pide(new RocolaOsLetraSuena.Pedido
            {
                Ruta = ruta, Titulo = deSp ? (t.Title ?? "") : TituloSinPista(t.Title ?? ""), Artista = artista, Disco = disco,
                Duracion = dur, Mp3 = mp3 ? ruta : null, DeSpotify = deSp, Sustituida = sust,
            });
        }
        // (d60, el celular) ¿la letra de esa cancion aun se busca, o ni se ha pedido (el latido la pide en cuanto sabe cuanto dura)?
        private bool RocolaOsLetraBuscando(string ruta)
        {
            if (!RocolaOsLetraSuena.Va) return false;
            return ruta != rocolaOsLetraRuta || !rocolaOsLetraPedida || RocolaOsLetraSuena.Buscando(ruta);
        }
        // (la 55, encargo L) LA SIGUIENTE DE LA COLA, para alinear su letra antes de que suene (solo un MP3 tuyo; su duracion la pone el hilo)
        private void RocolaOsLetraAlineaSiguiente()
        {
            PlayItem s = queue.Count > 0 ? queue[0] : null;
            if (s == null || s.IsVideo || s.Song == null || string.IsNullOrEmpty(s.Song.Path)) { RocolaOsLetraAlinea.Siguiente(null); return; }
            string ruta = s.Song.Path;
            if (ruta.StartsWith("spotify:", StringComparison.Ordinal) || !ruta.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase)) { RocolaOsLetraAlinea.Siguiente(null); return; }
            Track t = s.Song;
            string artista = !string.IsNullOrEmpty(t.Artist) ? t.Artist : s.Disc != null ? s.Disc.Artist ?? "" : "";
            string disco = !string.IsNullOrEmpty(t.Album) ? t.Album : s.Disc != null && !RocolaOsEsSpotify(s.Disc) ? s.Disc.Name ?? "" : "";
            RocolaOsLetraAlinea.Siguiente(new RocolaOsLetraSuena.Pedido { Ruta = ruta, Titulo = TituloSinPista(t.Title ?? ""), Artista = artista, Disco = disco, Mp3 = ruta,
                Fundido = saltaSilencios ? crossfadeSec : -1f });
            // (la 67) lo que va a durar al sonar: el lector que ya la espera. Si va a sonar desde Spotify, su MP3 no se abre: no hay a quien esperar
            if (!RocolaOsLetraAlinea.FaltaAbierta(ruta)) return;
            if (RutaQueSonaria(ruta) != ruta) RocolaOsLetraAlinea.Abierta(ruta, 0);
            else if (lookahead != null) lookahead.Cumple(ruta, delegate (IAudioSource r)
            {
                try { RocolaOsLetraAlinea.Abierta(ruta, RocolaOsLetraSuena.DuracionDe(ruta, r.TotalTime.TotalSeconds, 0)); } catch { }
                return true;
            });
        }
    }
}
