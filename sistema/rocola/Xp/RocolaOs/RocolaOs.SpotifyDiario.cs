// EL DIARIO DE SPOTIFY (2-12-2026, paquete D de las mejoras; G4-02): UN ARCHIVO CHICO, rocola_spotify_dias.txt, con UNA LINEA POR DIA (los
// ultimos 30) para saber desde la memoria USB o el estado como le fue a Spotify anoche: cuantas se pidieron, cuantas sonaron enteras, cuantas se devolvieron Y POR
// QUE, las tuyas que sonaron desde Spotify, las peticiones a la API web y sus 429, el silencio que oyo el cliente antes del primer sonido, lo
// que tardo en sonar y los reinicios de Soloist. Antes habia que bajar la bitacora (1 MB, rota) y leerla a mano; los contadores del estado
// son desde el arranque y no dicen el motivo.
//
// SOLO SE CUENTA: nada de esto cambia lo que se ve, lo que se oye ni la logica de tocar, cobrar o devolver. Las cuentas se suman bajo un cerrojo
// de un instante (sin E/S dentro; ninguna se hace en el hilo del sonido: las del sonido -silencio, lo que tardo- las lleva la fuente en su
// pedida y las suma el hilo de Spotify al rematarla). El archivo lo escribe el hilo de control de Spotify, como mucho una vez por minuto y al
// cerrarse la rocola, entre try/catch (un fallo de disco se apunta UNA vez y se sigue). En el archivo solo van numeros y nombres de motivo:
// nunca titulos, uris, la cuenta ni llaves. Con el modo Spotify apagado nadie cuenta y el archivo ni se crea ni se toca (solo se escribe
// si algo se conto en esta sesion). Con el reloj mal puesto (ano anterior a 2026) no se cuenta ni se escribe: no se pisan los dias guardados.
//
// EL DIA cambia a las 8 de la manana, como la noche de XP (AtraccionSemanaDatos.ClaveDia): lo de las 2 de la madrugada es del dia anterior.
//
// EL FORMATO (texto, tabuladores, cabecera con «#»; un programa futuro puede AMPLIARLO POR EL FINAL: lo que esta version no conoce se conserva
// tal cual al reescribir; las columnas que falten valen 0; una linea que no se entiende se salta sin tronar):
//   0 dia (AAAA-MM-DD)   1 pedidas (cobradas)   2 enteras (terminaron bien)   3 otras (ni devueltas ni enteras: saltadas, cierres, cortes
//   pasada la mitad)   4 devueltas (en total)   5 motivos de lo devuelto «motivo=n,motivo=n» (un motivo nuevo no rompe nada; «-» sin ninguno)
//   6 no_pedidas (las que Soloist puso solo y se pausaron)   7 sustituidas (tuyas que sonaron desde Spotify)   8 al_mp3 (volvieron a tu MP3)
//   9 api (peticiones a la API web)   10 api_429   11-13 silencio n, mediana y maximo en ms (el silencio que la fuente entrego a XP antes del
//   primer sonido de cada pedida, sin contar la latencia de la salida)   14-16 suena n, mediana y maximo en ms (de que XP abre la cancion a que
//   sale su primer sonido de la fuente)   17 reinicios de Soloist pedidos al vigilante («sordo»). Una retomada tras un corte cuenta como otra
//   peticion: enteras + otras + devueltas puede pasar de pedidas. Las sustituidas no entran en 1-4 ni en 11-16 (no se cobran como de Spotify).
// LA MEDIANA entre reinicios: en memoria van las muestras del dia (hasta 500); en el archivo, la mediana, el maximo y cuantas muestras. Al
// reabrir el mismo dia las cuentas y el MAXIMO se suman/combinan exactos; la mediana sale de lo que tenga mas muestras (la guardada o la de
// esta sesion), porque dos medianas no se pueden juntar de forma exacta sin las muestras.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsSpotifyDiario
    {
        internal const string Archivo = "rocola_spotify_dias.txt";
        internal const int MaxDias = 30, MuestrasTope = 500;
        // los nombres de motivo de RocolaOsSpotifyPeticion.Motivos, sin espacios (un motivo mas nuevo sin nombre aqui sale como «mN»)
        internal static readonly string[] Nombres = { "ninguno", "termino", "otra_cancion", "se_paro", "inactiva", "sin_sesion", "ws_caido", "sin_sonido",
            "no_empezo", "cortada", "cierre", "rechazada" };
        internal static string Nombre(int motivo) { return motivo >= 0 && motivo < Nombres.Length ? Nombres[motivo] : "m" + motivo.ToString(CultureInfo.InvariantCulture); }

        // lo que sirve a las pruebas: el reloj (hora local), la ruta y volver a empezar
        internal static Func<DateTime> Ahora = delegate { return DateTime.Now; };
        internal static string RutaPrueba;
        internal static string Ruta { get { return RutaPrueba ?? RocolaOs.Datos(Archivo); } }

        private const int NCampos = 10, FPedidas = 0, FEnteras = 1, FOtras = 2, FDevueltas = 3, FNoPedidas = 4, FSustituidas = 5, FAlMp3 = 6, FApi = 7, FApi429 = 8, FReinicios = 9;
        private const int ColumnasConocidas = 25;

        private sealed class Dia
        {
            internal string Clave = "";
            internal readonly long[] C = new long[NCampos];
            internal readonly SortedDictionary<string, long> Motivos = new SortedDictionary<string, long>(StringComparer.Ordinal);
            internal long SilN, SilMed, SilMax, SonN, SonMed, SonMax;
            // (la 53, A5) cuanto tarda la API web (cada peticion a /v1: de que sale a que llegan las cabeceras) y la de la llave (/api/token): cuantas, mediana, p95 y maximo en ms
            internal long LatN, LatMed, LatP95, LatMax, LlvN, LlvMed, LlvMax;
            internal readonly List<int> LatMuestras = new List<int>(), LlvMuestras = new List<int>();
            internal string Resto = "";                                  // columnas de mas (de una version futura), tal cual
            internal readonly List<int> SilMuestras = new List<int>(), SonMuestras = new List<int>();   // solo en lo de esta sesion
        }

        private static readonly object cerrojo = new object();
        private static readonly Dictionary<string, Dia> guardados = new Dictionary<string, Dia>(StringComparer.Ordinal);   // lo que habia en el archivo
        private static readonly Dictionary<string, Dia> sesion = new Dictionary<string, Dia>(StringComparer.Ordinal);      // lo de esta sesion
        private static int version, escritoVersion, cacheVersion = -1;
        private static string cacheEstado = "";
        private static bool cargado, falloApuntado, relojApuntado;
        internal static int Escrituras;   // (las pruebas)

        internal static void Reinicia()   // (solo las pruebas)
        {
            lock (cerrojo) { guardados.Clear(); sesion.Clear(); version = 0; escritoVersion = 0; cacheVersion = -1; cacheEstado = ""; cargado = false; falloApuntado = false; relojApuntado = false; Escrituras = 0; }
        }

        // ---------- contar (cualquier hilo; sin E/S) ----------
        private static Dia Hoy()   // con el cerrojo puesto; null si el reloj no sirve
        {
            DateTime t = Ahora();
            if (t.Year < 2026) { return null; }
            string k = AtraccionSemanaDatos.ClaveDia(t);
            Dia d;
            if (!sesion.TryGetValue(k, out d)) { d = new Dia { Clave = k }; sesion[k] = d; }
            return d;
        }
        private static void Suma(int campo)
        {
            try { lock (cerrojo) { Dia d = Hoy(); if (d == null) return; d.C[campo]++; version++; } }
            catch { }
        }
        internal static void Pedida() { Suma(FPedidas); }
        internal static void NoPedida() { Suma(FNoPedidas); }
        internal static void Sustituida() { Suma(FSustituidas); }
        internal static void AlMp3() { Suma(FAlMp3); }
        internal static void Api() { Suma(FApi); }
        internal static void Api429() { Suma(FApi429); }
        internal static void Reinicio() { Suma(FReinicios); }
        // (la 59, punto 11) los reinicios de Soloist de HOY (lo guardado mas lo de esta sesion), para el tope de 6 al dia; -1 si el reloj no sirve
        internal static long ReiniciosHoy()
        {
            try
            {
                lock (cerrojo)
                {
                    DateTime t = Ahora();
                    if (t.Year < 2026) return -1;
                    string k = AtraccionSemanaDatos.ClaveDia(t);
                    Dia g, s; guardados.TryGetValue(k, out g); sesion.TryGetValue(k, out s);
                    return (g != null ? g.C[FReinicios] : 0) + (s != null ? s.C[FReinicios] : 0);
                }
            }
            catch { return -1; }
        }
        // lo que acabo de una pedida cobrada (la remata el hilo de Spotify): enteras, devueltas por su motivo, u otras
        internal static void Remata(bool devuelta, int motivoFin, bool entera, int silencioMs, int sueneMs)
        {
            try
            {
                lock (cerrojo)
                {
                    Dia d = Hoy(); if (d == null) return;
                    if (devuelta) { d.C[FDevueltas]++; string n = Nombre(motivoFin); long v; d.Motivos.TryGetValue(n, out v); d.Motivos[n] = v + 1; }
                    else if (entera) d.C[FEnteras]++;
                    else d.C[FOtras]++;
                    if (silencioMs >= 0) Muestra(d.SilMuestras, ref d.SilN, ref d.SilMax, silencioMs);
                    if (sueneMs >= 0) Muestra(d.SonMuestras, ref d.SonN, ref d.SonMax, sueneMs);
                    version++;
                }
            }
            catch { }
        }
        // (la 53, A5) lo que tardo una peticion a la API (llave = false) o a la llave de la app o de la cuenta (llave = true); en el hilo del catalogo
        internal static void Latencia(long ms, bool llave)
        {
            try
            {
                lock (cerrojo)
                {
                    Dia d = Hoy(); if (d == null) return;
                    int v = (int)Math.Max(0L, Math.Min(ms, int.MaxValue));
                    if (llave) Muestra(d.LlvMuestras, ref d.LlvN, ref d.LlvMax, v); else Muestra(d.LatMuestras, ref d.LatN, ref d.LatMax, v);
                    version++;
                }
            }
            catch { }
        }
        private static void Muestra(List<int> l, ref long n, ref long max, int v)
        {
            if (l.Count >= MuestrasTope) l.RemoveAt(0);
            l.Add(v); n++; if (v > max) max = v;
        }

        // ---------- juntar lo guardado con lo de esta sesion ----------
        private static long Mediana(List<int> l)
        {
            if (l.Count == 0) return 0;
            int[] a = l.ToArray(); Array.Sort(a);
            return a.Length % 2 == 1 ? a[a.Length / 2] : ((long)a[a.Length / 2 - 1] + a[a.Length / 2] + 1) / 2;
        }
        private static void UneMedida(long nPrev, long medPrev, long maxPrev, long nSes, List<int> muestras, long maxSes, out long n, out long med, out long max)
        {
            n = nPrev + nSes; max = Math.Max(maxPrev, maxSes);
            long medSes = Mediana(muestras);
            med = nSes > 0 && (nSes >= nPrev || nPrev == 0) ? medSes : (nPrev > 0 ? medPrev : medSes);
        }
        private static long Percentil95(List<int> l)
        {
            if (l.Count == 0) return 0;
            int[] a = l.ToArray(); Array.Sort(a);
            return a[Math.Min(a.Length - 1, (int)Math.Ceiling(a.Length * 0.95) - 1)];
        }
        private static Dia Une(Dia g, Dia s)   // con el cerrojo puesto; g y s pueden ser null
        {
            Dia r = new Dia { Clave = (g ?? s).Clave };
            for (int i = 0; i < NCampos; i++) r.C[i] = (g != null ? g.C[i] : 0) + (s != null ? s.C[i] : 0);
            if (g != null) foreach (KeyValuePair<string, long> kv in g.Motivos) r.Motivos[kv.Key] = kv.Value;
            if (s != null) foreach (KeyValuePair<string, long> kv in s.Motivos) { long v; r.Motivos.TryGetValue(kv.Key, out v); r.Motivos[kv.Key] = v + kv.Value; }
            UneMedida(g != null ? g.SilN : 0, g != null ? g.SilMed : 0, g != null ? g.SilMax : 0, s != null ? s.SilN : 0, s != null ? s.SilMuestras : new List<int>(), s != null ? s.SilMax : 0, out r.SilN, out r.SilMed, out r.SilMax);
            UneMedida(g != null ? g.SonN : 0, g != null ? g.SonMed : 0, g != null ? g.SonMax : 0, s != null ? s.SonN : 0, s != null ? s.SonMuestras : new List<int>(), s != null ? s.SonMax : 0, out r.SonN, out r.SonMed, out r.SonMax);
            // (la 53, A5) la mediana y el p95 de la API y de la llave: como las demas, de lo que tenga mas muestras (lo guardado o esta sesion)
            long ln = s != null ? s.LatN : 0, lp = g != null ? g.LatN : 0;
            r.LatN = lp + ln; r.LatMax = Math.Max(g != null ? g.LatMax : 0, s != null ? s.LatMax : 0);
            bool usaSes = ln > 0 && (ln >= lp || lp == 0);
            r.LatMed = usaSes ? Mediana(s.LatMuestras) : (lp > 0 ? g.LatMed : 0); r.LatP95 = usaSes ? Percentil95(s.LatMuestras) : (lp > 0 ? g.LatP95 : 0);
            UneMedida(g != null ? g.LlvN : 0, g != null ? g.LlvMed : 0, g != null ? g.LlvMax : 0, s != null ? s.LlvN : 0, s != null ? s.LlvMuestras : new List<int>(), s != null ? s.LlvMax : 0, out r.LlvN, out r.LlvMed, out r.LlvMax);
            if (g != null) r.Resto = g.Resto;
            return r;
        }
        private static List<Dia> Todos()   // con el cerrojo puesto: los dias de mas viejo a mas nuevo, como mucho MaxDias
        {
            SortedDictionary<string, bool> claves = new SortedDictionary<string, bool>(StringComparer.Ordinal);
            foreach (string k in guardados.Keys) claves[k] = true;
            foreach (string k in sesion.Keys) claves[k] = true;
            List<Dia> r = new List<Dia>();
            foreach (string k in claves.Keys)
            {
                Dia g, s; guardados.TryGetValue(k, out g); sesion.TryGetValue(k, out s);
                r.Add(Une(g, s));
            }
            if (r.Count > MaxDias) r.RemoveRange(0, r.Count - MaxDias);
            return r;
        }

        // ---------- el texto del archivo ----------
        private static string Motivos(Dia d)
        {
            if (d.Motivos.Count == 0) return "-";
            StringBuilder sb = new StringBuilder();
            foreach (KeyValuePair<string, long> kv in d.Motivos) { if (sb.Length > 0) sb.Append(','); sb.Append(kv.Key).Append('=').Append(kv.Value.ToString(CultureInfo.InvariantCulture)); }
            return sb.ToString();
        }
        private static void Num(StringBuilder sb, long v) { sb.Append('\t').Append(v.ToString(CultureInfo.InvariantCulture)); }
        private static string Linea(Dia d)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(d.Clave);
            Num(sb, d.C[FPedidas]); Num(sb, d.C[FEnteras]); Num(sb, d.C[FOtras]); Num(sb, d.C[FDevueltas]);
            sb.Append('\t').Append(Motivos(d));
            Num(sb, d.C[FNoPedidas]); Num(sb, d.C[FSustituidas]); Num(sb, d.C[FAlMp3]); Num(sb, d.C[FApi]); Num(sb, d.C[FApi429]);
            Num(sb, d.SilN); Num(sb, d.SilMed); Num(sb, d.SilMax); Num(sb, d.SonN); Num(sb, d.SonMed); Num(sb, d.SonMax);
            Num(sb, d.C[FReinicios]);
            Num(sb, d.LatN); Num(sb, d.LatMed); Num(sb, d.LatP95); Num(sb, d.LatMax); Num(sb, d.LlvN); Num(sb, d.LlvMed); Num(sb, d.LlvMax);
            if (d.Resto.Length > 0) sb.Append('\t').Append(d.Resto);
            return sb.ToString();
        }
        internal const string Cabecera = "# El diario de Spotify (RocolaOs.SpotifyDiario.cs, 2-12-2026): una linea por dia, de 8 de la manana a 8 de la manana; solo numeros.\n"
            + "# dia\tpedidas\tenteras\totras\tdevueltas\tmotivos\tno_pedidas\tsustituidas\tal_mp3\tapi\tapi_429\tsilencio_n\tsilencio_med_ms\tsilencio_max_ms\tsuena_n\tsuena_med_ms\tsuena_max_ms\treinicios_soloist\tapi_lat_n\tapi_lat_med_ms\tapi_lat_p95_ms\tapi_lat_max_ms\tllave_n\tllave_med_ms\tllave_max_ms\n";
        internal static string Texto()
        {
            lock (cerrojo)
            {
                StringBuilder sb = new StringBuilder(Cabecera);
                foreach (Dia d in Todos()) sb.Append(Linea(d)).Append('\n');
                return sb.ToString();
            }
        }

        // ---------- leer (tolerante) ----------
        internal static int Lineas_malas;   // (las pruebas: lineas que no se entendieron)
        private static long L(string[] c, int i) { long v; return i < c.Length && long.TryParse(c[i].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) && v >= 0 ? v : 0; }
        internal static void CargaTexto(string texto)
        {
            lock (cerrojo)
            {
                guardados.Clear(); Lineas_malas = 0;
                foreach (string l0 in (texto ?? "").Split('\n'))
                {
                    string l = l0.TrimEnd('\r');
                    if (l.Trim().Length == 0 || l.TrimStart().StartsWith("#", StringComparison.Ordinal)) continue;
                    try
                    {
                        string[] c = l.Split('\t');
                        DateTime t;
                        if (!DateTime.TryParseExact(c[0].Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out t)) { Lineas_malas++; continue; }
                        Dia d = new Dia { Clave = t.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) };
                        d.C[FPedidas] = L(c, 1); d.C[FEnteras] = L(c, 2); d.C[FOtras] = L(c, 3); d.C[FDevueltas] = L(c, 4);
                        if (c.Length > 5 && c[5].Trim() != "-")
                            foreach (string par in c[5].Split(','))
                            {
                                int ig = par.IndexOf('=');
                                long n;
                                if (ig <= 0 || !long.TryParse(par.Substring(ig + 1).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) || n < 0) continue;
                                string nom = par.Substring(0, ig).Trim();
                                if (nom.Length == 0 || nom.Length > 40) continue;
                                d.Motivos[nom] = n;
                            }
                        d.C[FNoPedidas] = L(c, 6); d.C[FSustituidas] = L(c, 7); d.C[FAlMp3] = L(c, 8); d.C[FApi] = L(c, 9); d.C[FApi429] = L(c, 10);
                        d.SilN = L(c, 11); d.SilMed = L(c, 12); d.SilMax = L(c, 13); d.SonN = L(c, 14); d.SonMed = L(c, 15); d.SonMax = L(c, 16);
                        d.C[FReinicios] = L(c, 17);
                        d.LatN = L(c, 18); d.LatMed = L(c, 19); d.LatP95 = L(c, 20); d.LatMax = L(c, 21); d.LlvN = L(c, 22); d.LlvMed = L(c, 23); d.LlvMax = L(c, 24);
                        if (c.Length > ColumnasConocidas) d.Resto = string.Join("\t", c, ColumnasConocidas, c.Length - ColumnasConocidas);
                        guardados[d.Clave] = d;
                    }
                    catch { Lineas_malas++; }
                }
                cargado = true; version++; cacheVersion = -1;
            }
        }

        // ---------- el disco (solo el hilo de control de Spotify) ----------
        internal static void Carga()
        {
            string t = null;
            try { string r = Ruta; if (File.Exists(r)) t = string.Join("\n", Form1.RocolaOsLeeLineas(r)); }
            catch (Exception ex) { ApuntaUnaVez(ref falloApuntado, "no se pudo leer " + Archivo + ": " + ex.GetType().Name); }
            if (t != null) CargaTexto(t);
            else lock (cerrojo) cargado = true;
            if (Lineas_malas > 0) RocolaOsSpotify.Apunta("diario: " + Lineas_malas.ToString(CultureInfo.InvariantCulture) + " linea(s) de " + Archivo + " no se entendieron y se saltaron");
        }
        private static void ApuntaUnaVez(ref bool marca, string que) { if (marca) return; marca = true; try { RocolaOsSpotify.Apunta("diario: " + que); } catch { } }
        // escribe si hubo cambios desde la ultima vez (como mucho una vez por minuto: lo decide quien llama); nunca con el reloj mal
        internal static void Guarda()
        {
            try
            {
                string texto; int v;
                lock (cerrojo)
                {
                    if (!cargado) return;   // (nunca se escribe antes de haber leido lo de antes)
                    if (version == escritoVersion) return;
                    if (Ahora().Year < 2026) { ApuntaUnaVez(ref relojApuntado, "el reloj del equipo esta mal (antes de 2026): no se cuenta ni se escribe el diario"); return; }
                    v = version;
                }
                texto = Texto();
                Form1.RocolaOsEscribeSeguro(Ruta, texto);
                lock (cerrojo) { escritoVersion = v; Escrituras++; }
            }
            catch (Exception ex) { ApuntaUnaVez(ref falloApuntado, "no se pudo escribir " + Archivo + ": " + ex.GetType().Name + " (se sigue contando en memoria)"); }
        }

        // ---------- hoy, para el estado de /run (la memoria USB lo guarda tal cual) ----------
        internal static string EstadoHoy()
        {
            try
            {
                lock (cerrojo)
                {
                    DateTime t = Ahora();
                    if (t.Year < 2026) return "dia=-\n";
                    if (cacheVersion == version && cacheEstado.StartsWith("dia=" + AtraccionSemanaDatos.ClaveDia(t) + "\n", StringComparison.Ordinal)) return cacheEstado;
                    string k = AtraccionSemanaDatos.ClaveDia(t);
                    Dia g, s; guardados.TryGetValue(k, out g); sesion.TryGetValue(k, out s);
                    StringBuilder sb = new StringBuilder("dia=").Append(k).Append('\n');
                    if (g == null && s == null) { cacheEstado = sb.ToString(); cacheVersion = version; return cacheEstado; }
                    Dia d = Une(g, s);
                    Func<string, long, string> kv = (n, v) => "dia_" + n + "=" + v.ToString(CultureInfo.InvariantCulture) + "\n";
                    sb.Append(kv("pedidas", d.C[FPedidas])).Append(kv("enteras", d.C[FEnteras])).Append(kv("otras", d.C[FOtras])).Append(kv("devueltas", d.C[FDevueltas]))
                      .Append("dia_motivos=").Append(Motivos(d)).Append('\n')
                      .Append(kv("no_pedidas", d.C[FNoPedidas])).Append(kv("sustituidas", d.C[FSustituidas])).Append(kv("al_mp3", d.C[FAlMp3]))
                      .Append(kv("api", d.C[FApi])).Append(kv("api_429", d.C[FApi429]))
                      .Append(kv("silencio_n", d.SilN)).Append(kv("silencio_med_ms", d.SilMed)).Append(kv("silencio_max_ms", d.SilMax))
                      .Append(kv("suena_n", d.SonN)).Append(kv("suena_med_ms", d.SonMed)).Append(kv("suena_max_ms", d.SonMax))
                      .Append(kv("reinicios_soloist", d.C[FReinicios]))
                      .Append(kv("api_lat_n", d.LatN)).Append(kv("api_lat_med_ms", d.LatMed)).Append(kv("api_lat_p95_ms", d.LatP95)).Append(kv("api_lat_max_ms", d.LatMax))
                      .Append(kv("llave_n", d.LlvN)).Append(kv("llave_med_ms", d.LlvMed)).Append(kv("llave_max_ms", d.LlvMax));
                    cacheEstado = sb.ToString(); cacheVersion = version;
                    return cacheEstado;
                }
            }
            catch { return ""; }
        }
    }
}
