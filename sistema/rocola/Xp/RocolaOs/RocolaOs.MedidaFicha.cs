// LA FICHA DE CALIDAD DE CADA CANCION (P2 de «El MP3 al maximo», aprobado por el dueno el 28-11-2026; CADENA_NUEVA_A.md). La arma la medida
// nueva en la MISMA pasada (RocolaOs.MedidaTabla.cs: la de fondo y la de la cola) con lo que lee del archivo, de cada cuadro y de lo que sale del
// descompresor (RocolaOs.MedidaMp3.cs). Es del ARCHIVO, no de la cadena: una por cancion (la A y la B la comparten).
//
// LO QUE TRAE: el codificador y su ajuste (de la etiqueta LAME; Xing, FhG/VBRI o iTunes; «sin bloques cortos», como shine), los kbps de media,
// si es VBR, la tasa y la version de MPEG, los modos de estereo, el corte REAL de agudos (del espectro medio) y si parpadea (la ultima linea con
// algo de cada granulo, del propio MP3), los huecos (de lo que sale y del MP3), si es un «falso 320» (exp/e2: muchos kbps con el corte o los
// huecos de uno chico), el pre-eco, los cuadros rotos (tramos tapados, CRC de los cuadros y de la musica, descarga cortada), la bandera de
// enfasis, el mono metido en estereo, la energia bajo 20 Hz, si le faltan las marcas de sin huecos y el PLR (pico real menos sonoridad). Y lo
// que la cadena hace con ella, fijo: los arreglos de XP (canal mudo, invertido, continua), el des-enfasis (P4), el mono (P5), el paso alto de
// 20 Hz (P11), y los tramos tapados y el fundido del corte (P1).
//
// LA TABLA: rocola_ficha.txt en la carpeta de datos (aparte de todo lo de XP), cabecera «ROCOLA-FICHA v1» y un renglon por archivo con su sello
// (largo, creada, escrita) y su CLAVE DEL CONTENIDO (P11): si el archivo se mueve o se le cambian las etiquetas o la portada, la ficha y sus
// medidas se pasan a la ruta nueva sin volver a medir (RocolaOsFichas.Reubica). Solo la ruta, el nombre del codificador y numeros; unos 200
// bytes. Se anaden renglones y al leerla se compacta si sobra mas de un tercio.
//
// QUIEN LA LEE: la ganancia y la cadena (lo fijo de arriba), la sustitucion invisible por Spotify (RocolaOsFichas.SuenaPeor: danada, cortada o
// falsa suena peor), la regla de las dos copias (otro agente: RocolaOsFichas.Valida y Puntos) y la hoja «La biblioteca» de Ctrl+F3 -> Sonido.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Rocola
{
    // LOS ARREGLOS NUEVOS de una cancion (los de la ficha; fijos toda la cancion): van en la receta (RocolaOsReceta.Mp3)
    internal sealed class RocolaOsArreglosMp3
    {
        internal bool Enfasis;        // des-enfasis de 50/15 us (P4), en la A y la B
        internal bool Mono;           // el mono metido en estereo: (L+R)/2 en los dos (P5), solo la A
        internal bool Subsonico;      // paso alto de 20 Hz (P11), solo la A
        internal bool Algo { get { return Enfasis || Mono || Subsonico; } }
    }

    internal sealed class RocolaOsFicha
    {
        internal const int Algoritmo = 1;
        internal const double MonoLadoDb = -30.0, SubDbMin = -25.0, FalsoKbps = 224, FalsoCorteHz = 17500, FalsoHuecosPct = 2.0;
        internal const double TapaMaxFraccion = 0.03; internal const int TapaMaxTramos = 400;
        internal string Ruta;
        internal long Largo, Creada, Escrita;
        internal int Alg = Algoritmo;
        internal string Clave = "-";
        internal string Codificador = "-", Ajuste = "-";
        internal int Version, Tasa, Kbps, Canales = 2;
        internal bool Vbr, SinCortos, SinMarcas, Mp3;
        internal int Modos;                      // 1 estereo, 2 joint (M/S), 4 intensidad, 8 dos canales, 16 mono (lo que traen sus cuadros)
        internal float CorteHz, CorteMp3Hz, ParpadeoPct = -1, HuecosPct = -1, HuecosDb = -99, PreEcoMs = -1;
        internal bool Falso, PreEco;
        internal int CuadrosMalos, CrcCon, CrcMal, CrcMusica = -1;   // CrcMusica: 1 cuadra, 0 no, -1 sin etiqueta LAME
        internal bool Cortada;
        internal int Enfasis;                    // el de la cabecera: 0 ninguno, 1 50/15 us, 3 CCITT J.17
        internal float LadoDb = 0, SubDb = -99, Plr = -1;
        // (1-12-2026) ¿el analisis de lo que sale del descompresor existio? LadoDb vale 0 de fabrica: sin esto, «sin LadoDb» se confundiria con
        // «LadoDb = 0». Se escribe como un bit mas del renglon; en uno de antes (sin el bit) se deduce de que el analisis dejo algo de lo suyo.
        internal bool ConAna;
        internal int CanalMudo = -1; internal bool Invertido; internal float ContinuaL, ContinuaR;   // (los arreglos de XP, para no depender de la medida A)
        internal bool Mono, Subsonico;           // lo que la cadena hace con ella (P5, P11)
        internal long Fin = -1;                  // con Cortada: el final de lo que sale del descompresor (el fundido de 50 ms acaba ahi)
        internal List<long> Tramos = new List<long>();   // de dos en dos: lo que se tapa (P1), en muestras de lo que sale del descompresor
        internal long Unix;
        // (28-11-2026) el mapa de silencios y el zumbido de lo crudo (RocolaOsCrudo.Silencios): -1 sin buscar (renglon de antes), 0 no hay, 50 o 60
        internal MapaSilencios Silencios = MapaSilencios.Mudo(0f);
        internal bool ConSilencios;
        internal int ZumbidoHz = -1;

        internal int TramosN { get { return Tramos.Count / 2; } }
        internal bool Danada { get { return TramosN > 0 || CrcMusica == 0 || Cortada; } }
        internal RocolaOsArreglosMp3 Arreglos() { return new RocolaOsArreglosMp3 { Enfasis = Enfasis == 1, Mono = Mono, Subsonico = Subsonico }; }
        internal bool TapaAlgo { get { return TramosN > 0 || (Cortada && Fin > 0); } }

        // LO QUE LE FALTA (para «las mas pedidas que peor suenan» y la regla de las copias): 0 suena bien; mas, peor. Y que le pasa.
        internal double Defecto
        {
            get
            {
                double d = 0;
                if (TramosN > 0) d += 3; else if (CrcMusica == 0) d += 2;
                if (Cortada) d += 2;
                if (Falso) d += 3;
                if (CorteHz > 100 && CorteHz < 15000) d += 3; else if (CorteHz > 100 && CorteHz < 16000) d += 2;
                if (HuecosDb >= RocolaOsHuecos.UmbralDb) d += 1.5;
                if (Mp3 && !Vbr && Kbps > 0 && Kbps < 128) d += 2;
                if (Tasa > 0 && Tasa < 44100) d += 2;
                if (PreEco) d += 1;
                return d;
            }
        }
        // una nota de 0 a 100 (para comparar dos copias de la misma cancion: la de mas puntos suena mejor)
        internal double Puntos { get { return Math.Max(0.0, 100.0 - 10.0 * Defecto + Math.Min(10.0, Math.Max(0.0, (CorteHz - 15000) / 500.0))); } }
        internal string Que()
        {
            List<string> l = new List<string>();
            if (TramosN > 0) l.Add(TramosN + (TramosN == 1 ? " cuadro roto" : " tramos rotos"));
            else if (CrcMusica == 0) l.Add("el CRC de la musica no cuadra");
            if (Cortada) l.Add("descarga cortada");
            if (Falso) l.Add("falso " + Kbps + " kbps");
            if (CorteHz > 100 && CorteHz < 16000) l.Add("agudos cortados en " + ((int)Math.Round(CorteHz / 100) / 10.0).ToString("0.0", CultureInfo.InvariantCulture) + " kHz");
            if (HuecosDb >= RocolaOsHuecos.UmbralDb) l.Add("con huecos");
            if (Mp3 && !Vbr && Kbps > 0 && Kbps < 128) l.Add(Kbps + " kbps");
            if (Tasa > 0 && Tasa < 44100) l.Add("a " + (Tasa / 1000.0).ToString("0.###", CultureInfo.InvariantCulture) + " kHz");
            if (PreEco) l.Add("pre-eco");
            return l.Count == 0 ? "sana" : string.Join(", ", l);
        }
        internal string Resumen()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(Codificador == "-" ? (Mp3 ? "MP3 sin etiqueta del codificador" : "no es MP3") : Codificador);
            if (Ajuste != "-" && Ajuste.Length > 0) sb.Append(' ').Append(Ajuste);
            if (Mp3) sb.Append(", ").Append(Kbps).Append(" kbps").Append(Vbr ? " VBR" : "").Append(", MPEG-").Append(Version == 25 ? "2.5" : Version.ToString(CultureInfo.InvariantCulture));
            if (Tasa > 0) sb.Append(", ").Append((Tasa / 1000.0).ToString("0.###", CultureInfo.InvariantCulture)).Append(" kHz");
            if (CorteHz > 0) sb.Append(", corte ").Append((CorteHz / 1000.0).ToString("0.0", CultureInfo.InvariantCulture)).Append(" kHz");
            if (ParpadeoPct >= 10) sb.Append(" (parpadea)");
            if (SinCortos) sb.Append(", sin bloques cortos");
            if (Enfasis == 1) sb.Append(", con enfasis");
            if (Mono) sb.Append(", mono en estereo");
            if (Subsonico) sb.Append(", retumbe bajo 20 Hz");
            if (SinMarcas && Mp3) sb.Append(", sin marcas de sin huecos");
            if (Plr >= 0) sb.Append(", PLR ").Append(Plr.ToString("0.0", CultureInfo.InvariantCulture));
            sb.Append(": ").Append(Que());
            return sb.ToString();
        }

        // ---------- el renglon ----------
        private static string N(double v, string f) { return v.ToString(f, CultureInfo.InvariantCulture); }
        internal void Renglon(StringBuilder sb)
        {
            sb.Append(Ruta.Replace('\t', ' ').Replace('\n', ' ')).Append('\t').Append(Largo).Append('\t').Append(Creada).Append('\t').Append(Escrita).Append('\t')
              .Append(Alg).Append('\t').Append(Clave ?? "-").Append('\t').Append(Limpio(Codificador)).Append('\t').Append(Limpio(Ajuste)).Append('\t')
              .Append(Version).Append('\t').Append(Tasa).Append('\t').Append(Kbps).Append('\t').Append(Canales).Append('\t')
              .Append((Vbr ? 1 : 0) | (SinCortos ? 2 : 0) | (SinMarcas ? 4 : 0) | (Mp3 ? 8 : 0) | (Falso ? 16 : 0) | (PreEco ? 32 : 0) | (Cortada ? 64 : 0) | (Mono ? 128 : 0) | (Subsonico ? 256 : 0) | (Invertido ? 512 : 0) | (ConAna ? 1024 : 0)).Append('\t')
              .Append(Modos).Append('\t').Append(N(CorteHz, "0")).Append('\t').Append(N(CorteMp3Hz, "0")).Append('\t').Append(N(ParpadeoPct, "0.0")).Append('\t')
              .Append(N(HuecosPct, "0.00")).Append('\t').Append(N(HuecosDb, "0.0")).Append('\t').Append(N(PreEcoMs, "0")).Append('\t')
              .Append(CuadrosMalos).Append('\t').Append(CrcCon).Append('\t').Append(CrcMal).Append('\t').Append(CrcMusica).Append('\t').Append(Enfasis).Append('\t')
              .Append(N(LadoDb, "0.0")).Append('\t').Append(N(SubDb, "0.0")).Append('\t').Append(N(Plr, "0.0")).Append('\t')
              .Append(CanalMudo).Append('\t').Append(N(ContinuaL, "0.000000")).Append('\t').Append(N(ContinuaR, "0.000000")).Append('\t').Append(Fin).Append('\t');
            if (Tramos.Count == 0) sb.Append('-');
            else for (int i = 0; i + 1 < Tramos.Count; i += 2) { if (i > 0) sb.Append(';'); sb.Append(Tramos[i]).Append('-').Append(Tramos[i + 1]); }
            sb.Append('\t').Append(Unix).Append('\t').Append(RocolaOsMedidaNueva.SilenciosTexto(ConSilencios, Silencios)).Append('\t').Append(ZumbidoHz).Append('\n');
        }
        internal const int Campos = 34;   // (y dos mas desde el 28-11-2026: el mapa de silencios y el zumbido; uno de 34 va sin ellos)
        private static string Limpio(string s) { if (string.IsNullOrEmpty(s)) return "-"; return s.Replace('\t', ' ').Replace('\n', ' '); }
        private static long L(string s) { long v; return long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : 0; }
        private static float F(string s) { float v; return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : 0f; }
        internal static RocolaOsFicha DeRenglon(string l)
        {
            string[] c = l.Split('\t');
            if (c.Length < Campos || c[0].Length == 0) return null;
            RocolaOsFicha f = new RocolaOsFicha();
            int i = 0;
            f.Ruta = c[i++]; f.Largo = L(c[i++]); f.Creada = L(c[i++]); f.Escrita = L(c[i++]); f.Alg = (int)L(c[i++]); f.Clave = c[i++];
            f.Codificador = c[i++]; f.Ajuste = c[i++]; f.Version = (int)L(c[i++]); f.Tasa = (int)L(c[i++]); f.Kbps = (int)L(c[i++]); f.Canales = (int)L(c[i++]);
            long b = L(c[i++]);
            f.Vbr = (b & 1) != 0; f.SinCortos = (b & 2) != 0; f.SinMarcas = (b & 4) != 0; f.Mp3 = (b & 8) != 0; f.Falso = (b & 16) != 0; f.PreEco = (b & 32) != 0;
            f.Cortada = (b & 64) != 0; f.Mono = (b & 128) != 0; f.Subsonico = (b & 256) != 0; f.Invertido = (b & 512) != 0; f.ConAna = (b & 1024) != 0;
            f.Modos = (int)L(c[i++]); f.CorteHz = F(c[i++]); f.CorteMp3Hz = F(c[i++]); f.ParpadeoPct = F(c[i++]); f.HuecosPct = F(c[i++]); f.HuecosDb = F(c[i++]); f.PreEcoMs = F(c[i++]);
            f.CuadrosMalos = (int)L(c[i++]); f.CrcCon = (int)L(c[i++]); f.CrcMal = (int)L(c[i++]); f.CrcMusica = (int)L(c[i++]); f.Enfasis = (int)L(c[i++]);
            f.LadoDb = F(c[i++]); f.SubDb = F(c[i++]); f.Plr = F(c[i++]);
            f.CanalMudo = (int)L(c[i++]); f.ContinuaL = F(c[i++]); f.ContinuaR = F(c[i++]); f.Fin = L(c[i++]);
            string t = c[i++];
            if (t != "-")
                foreach (string par in t.Split(';'))
                {
                    int g = par.IndexOf('-'); if (g <= 0) continue;
                    long a = L(par.Substring(0, g)), z = L(par.Substring(g + 1));
                    if (z > a && a >= 0) { f.Tramos.Add(a); f.Tramos.Add(z); }
                }
            f.Unix = L(c[i++]);
            if (c.Length >= Campos + 2)
            {
                f.ConSilencios = RocolaOsMedidaNueva.LeeSilencios(c[i++], out f.Silencios);
                long z = L(c[i++]); f.ZumbidoHz = z == 0 || z == 50 || z == 60 ? (int)z : -1;
            }
            if (f.CanalMudo < -1 || f.CanalMudo > 1) f.CanalMudo = -1;
            if (!f.ConAna && f.Mp3 && (f.CorteHz > 0 || f.SubDb > -98f || f.PreEcoMs >= 0 || f.HuecosPct >= 0)) f.ConAna = true;   // (un renglon de antes del bit: su analisis dejo algo)
            return f;
        }
        internal RocolaOsFicha Copia(string ruta, long largo, long creada, long escrita)
        {
            RocolaOsFicha f = (RocolaOsFicha)MemberwiseClone();
            f.Ruta = ruta; f.Largo = largo; f.Creada = creada; f.Escrita = escrita; f.Tramos = new List<long>(Tramos);
            return f;
        }
    }

    internal static class RocolaOsFichas
    {
        internal const string Archivo = "rocola_ficha.txt", Cabecera = "ROCOLA-FICHA v1";
        private static readonly ConcurrentDictionary<string, RocolaOsFicha> tabla = new ConcurrentDictionary<string, RocolaOsFicha>(StringComparer.OrdinalIgnoreCase);
        private static readonly ConcurrentDictionary<string, RocolaOsFicha> porClave = new ConcurrentDictionary<string, RocolaOsFicha>(StringComparer.Ordinal);
        private static volatile bool cargada;
        private static readonly object cerrojoCarga = new object(), cerrojoEscribe = new object();
        internal static long Reubicadas;
        internal static int Cuantas { get { return tabla.Count; } }
        internal static string Ruta { get { return RocolaOs.Datos(Archivo); } }
        internal static ICollection<RocolaOsFicha> Todas { get { return tabla.Values; } }   // (lo que haya: la cargan los hilos de la medida)
        internal static bool Cargada { get { return cargada; } }

        internal static void Carga()
        {
            if (cargada) return;
            lock (cerrojoCarga)
            {
                if (cargada) return;
                int lineas = 0;
                try
                {
                    string[] ls = File.Exists(Ruta) ? Form1.RocolaOsLeeLineas(Ruta) : null;
                    if (ls != null)
                        foreach (string l in ls)
                        {
                            if (string.IsNullOrEmpty(l) || l[0] == '#' || l == Cabecera) continue;
                            lineas++;
                            RocolaOsFicha f = RocolaOsFicha.DeRenglon(l);
                            if (f != null) { tabla[f.Ruta] = f; if (f.Clave != null && f.Clave != "-") porClave[f.Clave] = f; }
                        }
                    if (lineas - tabla.Count >= 200 && lineas > tabla.Count * 3 / 2)
                    {
                        StringBuilder sb = new StringBuilder(Cabecera + "\n");
                        foreach (RocolaOsFicha f in tabla.Values) f.Renglon(sb);
                        Form1.RocolaOsEscribeSeguro(Ruta, sb.ToString());
                        RocolaOs.Apunta(RocolaOsCadenasNuevas.Medida, Archivo + " compactada: " + lineas + " renglones a " + tabla.Count);
                    }
                }
                catch (Exception ex) { RocolaOs.Falla(RocolaOsCadenasNuevas.Medida, "leer " + Archivo, ex); }
                cargada = true;
            }
            RocolaOsInvertidoRevisa.Intenta();   // (1-12-2026, M1) si la tabla de medidas ya esta, a revisar lo marcado «invertido» con el criterio viejo
        }
        internal static void Pon(RocolaOsFicha f)
        {
            if (f == null || f.Ruta == null) return;
            Carga();
            tabla[f.Ruta] = f;
            if (f.Clave != null && f.Clave != "-") porClave[f.Clave] = f;
            StringBuilder sb = new StringBuilder();
            lock (cerrojoEscribe)
            {
                try
                {
                    if (!File.Exists(Ruta)) sb.Append(Cabecera).Append('\n');
                    f.Renglon(sb);
                    RocolaOsMedidaTabla.AnexaSeguro(Ruta, sb.ToString());   // (30-11-2026, revision) sin pegarse a un renglon cortado
                }
                catch (Exception ex) { RocolaOs.Falla(RocolaOsCadenasNuevas.Medida, "escribir " + Archivo, ex); }
            }
        }
        // (28-11-2026, el pie de la prueba) sin escribir el archivo: la orden de prueba de la cadena nueva, para que la siguiente apertura de ese
        // mismo archivo lleve su tapa (RocolaOsAbreParaMedir)
        internal static void PonEnMemoria(RocolaOsFicha f) { if (f != null && f.Ruta != null) { tabla[f.Ruta] = f; if (f.Clave != null && f.Clave != "-") porClave[f.Clave] = f; } }
        // la que hay (sin mirar el archivo: para el latido). No lee la tabla (la leen los hilos de la medida al empezar): sin leer, ninguna
        internal static RocolaOsFicha Busca(string ruta)
        {
            if (ruta == null) return null;
            RocolaOsFicha f; return tabla.TryGetValue(ruta, out f) ? f : null;
        }
        internal static bool Tiene(string ruta) { RocolaOsFicha f = Busca(ruta); return f != null && f.Alg == RocolaOsFicha.Algoritmo; }
        // LA QUE VALE: la del mismo archivo (su sello) y del algoritmo de hoy
        internal static RocolaOsFicha Valida(string ruta)
        {
            RocolaOsFicha f = Busca(ruta);
            if (f == null || f.Alg != RocolaOsFicha.Algoritmo) return null;
            long l, c, e;
            if (!RocolaOsMedidaTabla.Sello(ruta, out l, out c, out e) || l != f.Largo || c != f.Creada || e != f.Escrita) return null;
            return f;
        }
        // P11: EL MISMO CONTENIDO CON OTRO NOMBRE (se movio, se copio, o se le cambiaron las etiquetas o la portada): la ficha y las medidas de
        // la A y de la B (las que valgan) se pasan a esta ruta con su sello, sin medir. true si se paso algo. En el hilo de la medida.
        internal static bool Reubica(string ruta, out string porQue) { string clave; return Reubica(ruta, out porQue, out clave); }
        // 'clave': la del contenido de este archivo (null si no es MP3 o no se pudo leer), para no medir a la vez dos con el mismo contenido
        internal static bool Reubica(string ruta, out string porQue, out string clave)
        {
            porQue = null; clave = null;
            if (ruta == null || ruta.StartsWith("spotify:", StringComparison.Ordinal) || !ruta.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase)) return false;
            Carga();
            long l, c, e;
            if (!RocolaOsMedidaTabla.Sello(ruta, out l, out c, out e)) return false;
            RocolaOsInfoMp3 info = RocolaOsInfoMp3.Lee(ruta);
            clave = info.Clave;
            RocolaOsFicha vieja;
            if (info.Clave == null || !porClave.TryGetValue(info.Clave, out vieja) || vieja.Alg != RocolaOsFicha.Algoritmo) return false;
            if (string.Equals(vieja.Ruta, ruta, StringComparison.OrdinalIgnoreCase) && vieja.Largo == l && vieja.Creada == c && vieja.Escrita == e) return false;
            RocolaOsFicha nueva = vieja.Copia(ruta, l, c, e);
            nueva.Unix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            Pon(nueva);
            int medidas = 0;
            foreach (char cad in new char[] { 'A', 'B' })
            {
                RocolaOsMedidaNueva m = RocolaOsMedidaTabla.Busca(vieja.Ruta, cad);
                if (m == null || m.Alg != RocolaOsMedidaNueva.Algoritmo) continue;
                RocolaOsMedidaNueva n = m.Copia();
                n.Ruta = ruta; n.Largo = l; n.Creada = c; n.Escrita = e;
                RocolaOsMedidaTabla.Pon(n);
                medidas++;
            }
            System.Threading.Interlocked.Increment(ref Reubicadas);
            porQue = "el mismo contenido que " + Path.GetFileName(vieja.Ruta) + (string.Equals(vieja.Ruta, ruta, StringComparison.OrdinalIgnoreCase) ? " (otras etiquetas)" : "") + ": la ficha y " + medidas + " medidas, sin medir";
            return true;
        }
        // para la sustitucion invisible por Spotify y la regla de las copias: ¿suena peor por lo que dice su ficha? (danada, cortada, falsa o los
        // agudos cortados bajo 16 kHz, como la regla A)
        internal static bool SuenaPeor(string ruta, out string motivo)
        {
            motivo = null;
            RocolaOsFicha f = Valida(ruta);
            if (f == null) return false;
            if (f.Danada) { motivo = "la ficha: " + (f.TramosN > 0 ? f.TramosN + " tramos rotos" : f.Cortada ? "descarga cortada" : "el CRC de la musica no cuadra"); return true; }
            if (f.Falso) { motivo = "la ficha: falso " + f.Kbps + " kbps"; return true; }
            if (f.CorteHz > 100 && f.CorteHz < RocolaOsCalidad.CorteMalHz) { motivo = "la ficha: agudos cortados en " + ((int)f.CorteHz).ToString(CultureInfo.InvariantCulture) + " Hz"; return true; }
            return false;
        }
        internal static float CorteHz(string ruta) { RocolaOsFicha f = Valida(ruta); return f != null ? f.CorteHz : 0f; }

        // (1-12-2026, M1) UNA MARCA DE «CANAL INVERTIDO» PUESTA SOLO POR EL GRAVE: de un MP3 con analisis cuyo lado no gana al centro
        // (LadoDb <= 0, o sea la suma de l*r de la cancion entera NO es negativa): con el criterio de hoy no se voltearia, y voltear el derecho en
        // el billar (mono) borra la voz. Sin analisis (ConAna) o sin ser MP3, no hay con que decidir y se deja como esta.
        internal static bool InvertidoDudoso(RocolaOsFicha f) { return f != null && f.Mp3 && f.ConAna && f.Invertido && f.LadoDb <= 0f; }
        // lo que la ficha dice ahora de una cancion que su medida marca invertida: ¿se contradicen? (la ficha ya corregida, sin invertido)
        internal static bool NoEsInvertida(string ruta) { RocolaOsFicha f = Busca(ruta); return f != null && f.Alg == RocolaOsFicha.Algoritmo && f.Mp3 && f.ConAna && !f.Invertido; }
    }

    // (1-12-2026, M1) LO YA MEDIDO CON EL CRITERIO VIEJO DEL CANAL INVERTIDO. Una pasada unica cuando la tabla de fichas y la de medidas ya estan
    // leidas (la carga la acaba el hilo de la medida que llegue ultimo): (1) a cada ficha dudosa (RocolaOsFichas.InvertidoDudoso) se le quita el
    // «invertido» y se escribe corregida (el renglon de despues manda); (2) a cada medida (A y B: la B se midio con el canal volteado) que dice
    // invertida y cuya ficha dice que no, se le quita de la tabla: sin medida valida la cancion se vuelve a pedir (el repaso de fondo y la medida al
    // entrar a la cola), y como la ficha ya no marca invertido, la nueva sale sin voltear. No hay bucle: la medida nueva trae Invertido = false y la
    // regla solo mira a las que dicen que si. Lo de (2) se repite en cada arranque mientras el renglon viejo siga en el archivo (en memoria), sin
    // escribir nada; el renglon nuevo lo deja atras.
    internal static class RocolaOsInvertidoRevisa
    {
        private static readonly object cerrojo = new object();
        private static bool hecha;
        internal static int FichasCorregidas, MedidasQuitadas;
        // la llaman al acabar de cargar las dos tablas (cada una al suyo); la segunda en llegar hace el trabajo
        internal static void Intenta()
        {
            if (!RocolaOsFichas.Cargada || !RocolaOsMedidaTabla.Cargada) return;
            lock (cerrojo) { if (hecha) return; hecha = true; }
            Hace();
        }
        internal static void Hace()
        {
            List<RocolaOsFicha> corregidas = new List<RocolaOsFicha>();
            foreach (RocolaOsFicha f in RocolaOsFichas.Todas)
                if (f.Alg == RocolaOsFicha.Algoritmo && RocolaOsFichas.InvertidoDudoso(f)) { f.Invertido = false; corregidas.Add(f); }
            int quitadas = RocolaOsMedidaTabla.QuitaInvertidasQueLaFichaNiega();
            foreach (RocolaOsFicha f in corregidas) RocolaOsFichas.Pon(f);
            FichasCorregidas = corregidas.Count; MedidasQuitadas = quitadas;
            if (corregidas.Count > 0 || quitadas > 0)
                RocolaOs.Apunta(RocolaOsCadenasNuevas.Medida, "canal invertido dudoso (el grave en contrafase pero la cancion en fase): " + corregidas.Count + " fichas corregidas y "
                    + quitadas + " medidas por repetir (sin voltear)");
        }
    }
}
