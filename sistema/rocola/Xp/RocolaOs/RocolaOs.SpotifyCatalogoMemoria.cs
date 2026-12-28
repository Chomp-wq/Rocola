// LA MEMORIA EN DISCO DE LO QUE CONTESTA SPOTIFY (Rocola OS, modo Spotify; mejora que el dueno eligio el 27-11-2026: «recordar en disco lo que
// contesto Spotify [...] para abrir mas rapido y gastar menos cuota tambien tras apagar»; FASE11_paredes-buscador.md, ultima seccion).
//
// Hasta hoy lo contestado vivia solo en memoria (RocolaOs.SpotifyCatalogoApi.cs: busquedas, discos y paginas con tope): al apagar la rocola, lo
// pedido otra vez (una busqueda, un disco, la pared de un artista) volvia a gastar cuota de la API web (modo desarrollo de 2026) y a esperar la
// red. Ahora cada contestacion de ESTOS cuatro tipos tambien se guarda en un archivo de texto chico, y el hilo de la API la lee del disco antes
// de preguntar a Spotify:
//   busqueda   lo que contesta /search (canciones, discos y artistas, 10 de cada)    caduca a las 12 h
//   pared_todos   una pagina de «Todos los discos de...» (10 discos)                  12 h
//   pared_canciones   una pagina de «Lo mejor de ARTISTA» (10 canciones)             7 dias (2-12-2026: antes 2)
//   pared_artista  una pagina de los discos de un artista (10 discos)                 7 dias (2-12-2026: antes 3)
//   disco      un disco de Spotify con sus canciones                                  30 dias
// (un disco casi no cambia; las busquedas y lo de un artista sí, poco). Vencido pero sin red (o con Spotify frenando: 429), se sirve igual
// (hasta 7 veces la caducidad): mejor lo de ayer que nada. Lo de la CUENTA (tus listas, favoritas, lo mas escuchado, lo reciente), las parejas de
// la sustitucion y las llaves NUNCA se guardan aqui: solo datos publicos de la API (ids, nombres, numeros, direcciones de portadas).
//
// DONDE: en los datos grandes de la rocola (Nativo/DatosGrandes.cs: ROCOLA_IA_DATOS, el disco de la musica) en «rocola_spotify_cache/»,
// NUNCA en /rocola/datos (512 MB); sin ese disco aparte (o con menos de 256 MB libres) la memoria en disco no se usa y todo sigue como antes.
// TOPE: 48 MB y 6000 archivos; al arrancar el hilo de la API (y cada 6 h) se borran los vencidos del todo (mas de 7 veces su caducidad) y, si
// pasa del tope, los mas viejos primero. La fecha de lo guardado es la del archivo.
// FORMATO: texto, una linea por cosa, campos con tabuladores (los tabuladores y saltos dentro de un campo van escapados); la primera linea
// lleva la clave exacta (si el nombre del archivo, un hash de la clave, chocara con otra, no se usa). Un archivo que no se entiende se borra.
// Ctrl+F3 -> Spotify muestra cuanto se acerto, cuanto pesa y puede vaciarla.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsSpotifyMemoria
    {
        internal const string Subcarpeta = "rocola_spotify_cache";
        internal const long TopeBytes = 48L * 1024 * 1024;
        internal const int TopeArchivos = 6000;
        // (2-12-2026, C10) 2 y no 7: la memoria de Spotify es TEMPORAL (los terminos de Spotify; la regla del dueno del 1-12-2026), y con 7 lo vencido se servia sin red hasta 49
        // dias (busquedas) y 210 (discos). Con 2: busquedas 14 dias, discos 60, paginas de «Todos los discos» 1 dia, de canciones 4, de artista 6. Sin red, Spotify tampoco puede tocar
        internal const int VencidoVecesMax = 2;       // servido aun vencido, hasta tantas veces su caducidad (sin red o frenada)
        private const long LimpiaCadaMs = 6L * 3600 * 1000;
        internal const string TBusqueda = "busqueda", TDisco = "disco";
        // (15-12-2026, encargo DORADO) el id de Spotify de TU artista, por su nombre: «artistaid» (lo tiene: 7 dias) y «artistano» (Spotify no lo tiene: 1 dia)
        internal const string TArtistaId = "artistaid", TArtistaNo = "artistano";

        // (spotify-12) que disco de Spotify es cada disco de la pared que vino sin id: 30 dias
        internal const string TDiscoId = "discoid";

        // cuanto vale lo guardado de cada tipo (horas)
        internal static double CaducaHoras(string tipo)
        {
            switch (tipo)
            {
                case TBusqueda: return RocolaOsBuscador2.Activa ? 7 * 24 : 12;   // (buscador nuevo, 1-12-2026: 7 dias, con la clave del texto ya corregido)
                case RocolaOsSpotifyCatalogoApi.ParedTodos: return 12;
                // (2-12-2026, S2: la lista del dueno, numero 2) «Lo mejor de ARTISTA» y las paredes de artista, como las busquedas: 7 dias. El repertorio de un bar es estable y
                // «lo mejor» de un artista cambia en semanas: de 4 peticiones por artista cada 2-3 dias a 4 cada 7 (y la mitad de las veces ya viene del disco). Sigue siendo memoria TEMPORAL
                // con fecha (los terminos de Spotify): lo leido del disco no estrena vida y lo vencido solo se sirve hasta VencidoVecesMax veces su caducidad (14 dias)
                case RocolaOsSpotifyCatalogoApi.ParedCanciones: return 7 * 24;
                case RocolaOsSpotifyCatalogoApi.ParedArtista: return 7 * 24;
                case TDisco: return 24 * 30;
                case TArtistaId: return 7 * 24;   // (15-12-2026) solo el nombre normalizado y el id: memoria TEMPORAL con fecha, como lo demas
                case TArtistaNo: return 24;       // un artista que Spotify no tiene: 1 dia (para no preguntar en cada busqueda)
                case TDiscoId: return 24 * 30;
                default: return 0;
            }
        }

        private static readonly object cerrojo = new object();
        private static long aciertos, aciertosVencidos, fallos, guardadas, borradas;
        private static long totalBytes = -1; private static int totalArchivos = -1;   // (-1: aun sin sumar)
        private static long ultimaLimpieza = long.MinValue / 2;
        private static bool avisadoSinDisco;

        // la carpeta, o null si no se usa (sin disco aparte o sin sitio)
        private static string Carpeta()
        {
            if (!DatosGrandes.EnDiscoAparte || DatosGrandes.SinSitio())
            {
                lock (cerrojo) if (!avisadoSinDisco) { avisadoSinDisco = true; RocolaOs.Apunta("spotify_catalogo", "memoria en disco: " + (DatosGrandes.EnDiscoAparte ? "poco sitio en el disco de la rocola" : "sin disco aparte (ROCOLA_IA_DATOS)") + ": no se guarda lo que contesta Spotify"); }
                return null;
            }
            return DatosGrandes.Ruta(Subcarpeta);
        }
        internal static bool Activa { get { return DatosGrandes.EnDiscoAparte; } }
        internal static string CarpetaDePrueba { get { return DatosGrandes.Ruta(Subcarpeta); } }
        internal static Func<DateTime> AhoraUtc = delegate { return DateTime.UtcNow; };   // (las pruebas ponen un reloj malo)
        internal static bool RelojBueno { get { return AhoraUtc().Year >= 2026; } }

        private static string Archivo(string carpeta, string tipo, string clave)
        {
            byte[] h;
            using (SHA1 sha = SHA1.Create()) h = sha.ComputeHash(Encoding.UTF8.GetBytes(clave));
            StringBuilder sb = new StringBuilder(tipo.Length + 22).Append(tipo).Append('-');
            for (int i = 0; i < 10; i++) sb.Append(h[i].ToString("x2", CultureInfo.InvariantCulture));
            return Path.Combine(carpeta, sb.ToString() + ".txt");
        }

        // ---------- escribir y leer lineas ----------
        private static string Esc(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            if (s.IndexOfAny(new[] { '\\', '\t', '\n', '\r' }) < 0) return s;
            return s.Replace("\\", "\\\\").Replace("\t", "\\t").Replace("\n", "\\n").Replace("\r", "\\r");
        }
        private static string Des(string s)
        {
            if (s.IndexOf('\\') < 0) return s;
            StringBuilder sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c != '\\' || i + 1 >= s.Length) { sb.Append(c); continue; }
                char n = s[++i];
                sb.Append(n == 't' ? '\t' : n == 'n' ? '\n' : n == 'r' ? '\r' : n);
            }
            return sb.ToString();
        }
        private static string NuloSiVacio(string s) { return string.IsNullOrEmpty(s) ? null : s; }
        private static string I(int n) { return n.ToString(CultureInfo.InvariantCulture); }

        private static void LineaCancion(StringBuilder sb, RocolaOsSpotifyCatalogoCancion c)
        {
            sb.Append("c\t").Append(Esc(c.Id)).Append('\t').Append(Esc(c.Uri)).Append('\t').Append(Esc(c.Titulo)).Append('\t').Append(Esc(c.Artista)).Append('\t')
              .Append(Esc(c.ArtistaIds != null ? string.Join("|", c.ArtistaIds) : "")).Append('\t').Append(Esc(c.Disco)).Append('\t').Append(Esc(c.DiscoId)).Append('\t')
              .Append(Esc(c.DiscoUri)).Append('\t').Append(Esc(c.PortadaUrl)).Append('\t').Append(I(c.DuracionMs)).Append('\t').Append(I(c.Numero))
              .Append('\t').Append(c.Explicita == 1 ? "1" : c.Explicita == 0 ? "0" : "").Append('\n');   // (2-12-2026, S2) el campo 13: «explicit» (vacio = no se sabe); las lineas de antes no lo traen
        }
        private static void LineaDisco(StringBuilder sb, string marca, RocolaOsSpotifyCatalogoDisco d)
        {
            sb.Append(marca).Append('\t').Append(Esc(d.Id)).Append('\t').Append(Esc(d.Uri)).Append('\t').Append(Esc(d.Nombre)).Append('\t').Append(Esc(d.Artista)).Append('\t')
              .Append(Esc(d.PortadaUrl)).Append('\t').Append(Esc(d.Tipo)).Append('\t').Append(I(d.NumCanciones)).Append('\n');
        }
        private static void LineaArtista(StringBuilder sb, RocolaOsSpotifyCatalogoArtista a)
        {
            sb.Append("a\t").Append(Esc(a.Id)).Append('\t').Append(Esc(a.Uri)).Append('\t').Append(Esc(a.Nombre)).Append('\t').Append(Esc(a.PortadaUrl)).Append('\n');
        }
        private static RocolaOsSpotifyCatalogoCancion LeeCancion(string[] f)
        {
            if (f.Length < 12) return null;
            int dur, num;
            int.TryParse(f[10], NumberStyles.Integer, CultureInfo.InvariantCulture, out dur); int.TryParse(f[11], NumberStyles.Integer, CultureInfo.InvariantCulture, out num);
            string ids = f[5];
            return new RocolaOsSpotifyCatalogoCancion
            {
                Id = f[1], Uri = f[2], Titulo = f[3], Artista = f[4], ArtistaIds = ids.Length > 0 ? ids.Split('|') : null, Disco = f[6], DiscoId = NuloSiVacio(f[7]),
                DiscoUri = NuloSiVacio(f[8]), PortadaUrl = NuloSiVacio(f[9]), DuracionMs = dur, Numero = num,
                Explicita = f.Length > 12 ? (f[12] == "1" ? 1 : f[12] == "0" ? 0 : -1) : -1   // (2-12-2026, S2) una linea de antes no lo trae: no se sabe
            };
        }
        private static RocolaOsSpotifyCatalogoDisco LeeDisco(string[] f)
        {
            if (f.Length < 8 || f[1].Length == 0) return null;
            int n; int.TryParse(f[7], NumberStyles.Integer, CultureInfo.InvariantCulture, out n);
            return new RocolaOsSpotifyCatalogoDisco { Id = f[1], Uri = f[2], Nombre = f[3], Artista = f[4], PortadaUrl = NuloSiVacio(f[5]), Tipo = f[6].Length > 0 ? f[6] : "album", NumCanciones = n };
        }

        // guarda (temporal y cambio de nombre) la entrada de un tipo y una clave
        private static void Guarda(string tipo, string clave, string cuerpo)
        {
            try
            {
                string carpeta = Carpeta();
                if (carpeta == null) return;
                Directory.CreateDirectory(carpeta);
                string ruta = Archivo(carpeta, tipo, clave), t = ruta + ".n";
                // (27-11-2026, revision) linea de cierre «fin<TAB>numero de lineas»: un archivo truncado por un apagon tras el cambio de nombre (sin fsync)
                // no la trae y Lee lo descarta; con ella sabe tambien que no falto ninguna linea
                int lineas = 0;
                for (int k = 0; k < cuerpo.Length; k++) if (cuerpo[k] == '\n') lineas++;
                string texto = "v1\t" + Esc(clave) + "\n" + cuerpo + "fin\t" + I(lineas) + "\n";
                long antes = File.Exists(ruta) ? new FileInfo(ruta).Length : 0;
                File.WriteAllText(t, texto, new UTF8Encoding(false));
                File.Move(t, ruta, true);
                lock (cerrojo)
                {
                    guardadas++;
                    if (totalBytes >= 0) { totalBytes += new UTF8Encoding(false).GetByteCount(texto) - antes; if (antes == 0) totalArchivos++; }   // (30-11-2026, revision) bytes, no caracteres
                }
            }
            catch (Exception ex) { RocolaOsSpotifyCatalogoApi.ApuntaCallado("memoria en disco: no se pudo guardar (" + ex.GetType().Name + ")"); }   // (2-12-2026, C13) un renglon cada 10 min: con el disco lleno saldria uno por busqueda
        }
        // las lineas de la entrada (sin la de la clave), o null: sin archivo, vencido (y no «viejo»), de otra clave o que no se entiende
        // (2-12-2026, C10) horasDeVida: la edad del archivo (la fecha con la que se guardo), para que lo leido del disco NO estrene vida en memoria
        private static List<string[]> Lee(string tipo, string clave, bool viejo) { double h; return Lee(tipo, clave, viejo, out h); }
        private static List<string[]> Lee(string tipo, string clave, bool viejo, out double horasDeVida)
        {
            horasDeVida = 0;
            try
            {
                string carpeta = Carpeta();
                if (carpeta == null) return null;
                string ruta = Archivo(carpeta, tipo, clave);
                FileInfo fi = new FileInfo(ruta);
                if (!fi.Exists) { lock (cerrojo) fallos++; return null; }
                double horas = (DateTime.UtcNow - fi.LastWriteTimeUtc).TotalHours, vale = CaducaHoras(tipo);
                if (horas < 0) { lock (cerrojo) fallos++; return null; }   // (revision 52, B3) fecha del futuro (reloj adelantado): no es «recien hecho», es vencido
                horasDeVida = horas;
                if (horas > vale && (!viejo || horas > vale * VencidoVecesMax)) { lock (cerrojo) fallos++; return null; }
                string[] ls = File.ReadAllLines(ruta, Encoding.UTF8);
                if (ls.Length < 1 || ls[0] != "v1\t" + Esc(clave)) { lock (cerrojo) fallos++; if (ls.Length < 1 || !ls[0].StartsWith("v1\t", StringComparison.Ordinal)) TryBorra(ruta); return null; }
                // el cierre: ultima linea «fin<TAB>N» con N = las lineas de datos; sin el (archivo viejo o truncado) o con otra cuenta, no vale y se borra
                int cuerpoN = ls.Length - 2, cierre;
                if (ls.Length < 2 || !ls[ls.Length - 1].StartsWith("fin\t", StringComparison.Ordinal)
                    || !int.TryParse(ls[ls.Length - 1].Substring(4), NumberStyles.Integer, CultureInfo.InvariantCulture, out cierre) || cierre != cuerpoN)
                { lock (cerrojo) fallos++; TryBorra(ruta); return null; }
                List<string[]> r = new List<string[]>(ls.Length);
                for (int i = 1; i < ls.Length - 1; i++)
                {
                    if (ls[i].Length == 0) continue;
                    string[] f = ls[i].Split('\t');
                    for (int k = 0; k < f.Length; k++) f[k] = Des(f[k]);
                    r.Add(f);
                }
                lock (cerrojo) { if (horas > vale) aciertosVencidos++; else aciertos++; }
                return r;
            }
            catch (Exception ex) { RocolaOsSpotifyCatalogoApi.ApuntaCallado("memoria en disco: no se pudo leer (" + ex.GetType().Name + ")"); return null; }
        }
        private static void TryBorra(string ruta) { try { File.Delete(ruta); } catch { } }

        // ---------- las cuatro clases de cosas ----------
        internal static bool TieneBusqueda(string clave)
        {
            try
            {
                if (!DatosGrandes.EnDiscoAparte) return false;
                string carpeta = DatosGrandes.Ruta(Subcarpeta);
                FileInfo fi = new FileInfo(Archivo(carpeta, TBusqueda, clave));
                return fi.Exists && (DateTime.UtcNow - fi.LastWriteTimeUtc).TotalHours <= CaducaHoras(TBusqueda);
            }
            catch { return false; }
        }
        internal static void GuardaBusqueda(string clave, RocolaOsSpotifyCatalogoBusqueda b)
        {
            if (b == null || !DatosGrandes.EnDiscoAparte) return;
            StringBuilder sb = new StringBuilder();
            foreach (RocolaOsSpotifyCatalogoCancion c in b.Canciones) LineaCancion(sb, c);
            foreach (RocolaOsSpotifyCatalogoDisco d in b.Discos) LineaDisco(sb, "d", d);
            foreach (RocolaOsSpotifyCatalogoArtista a in b.Artistas) LineaArtista(sb, a);
            Guarda(TBusqueda, clave, sb.ToString());
        }
        // (15-12-2026, encargo DORADO) EL ARTISTA DE SPOTIFY DE TU ARTISTA, por su nombre: Guarda con null = «Spotify no lo tiene» (1 dia); lo otro, 7 dias.
        // ArtistaId: 1 = lo tiene (a), 0 = no lo tiene, -1 = no se sabe; horas = la edad de lo guardado (lo leido del disco no estrena vida); viejo = tambien lo vencido (hasta VencidoVecesMax)
        internal static void GuardaArtistaId(string clave, RocolaOsSpotifyCatalogoArtista a)
        {
            if (!DatosGrandes.EnDiscoAparte) return;
            try
            {
                string carpeta = Carpeta();
                if (carpeta == null) return;
                // (el contrario se quita: si se guarda que SI lo tiene, el «no» de antes ya no vale, y al reves)
                TryBorra(Archivo(carpeta, a != null ? TArtistaNo : TArtistaId, clave));
            }
            catch { }
            if (a != null) { StringBuilder sb = new StringBuilder(); LineaArtista(sb, a); Guarda(TArtistaId, clave, sb.ToString()); }
            else Guarda(TArtistaNo, clave, "");
        }
        internal static int ArtistaId(string clave, bool viejo, out RocolaOsSpotifyCatalogoArtista a, out double horas)
        {
            a = null; horas = 0;
            double h;
            List<string[]> ls = Lee(TArtistaId, clave, viejo, out h);
            if (ls != null)
                foreach (string[] f in ls)
                    if (f[0] == "a" && f.Length >= 5 && f[1].Length > 0) { a = new RocolaOsSpotifyCatalogoArtista { Id = f[1], Uri = f[2], Nombre = f[3], PortadaUrl = NuloSiVacio(f[4]) }; horas = h; return 1; }
            ls = Lee(TArtistaNo, clave, viejo, out h);
            if (ls != null) { horas = h; return 0; }
            return -1;
        }
        // (spotify-12) «artista + disco = id» (claves: los nombres normalizados); null = no se sabe. Solo en el hilo de la API
        internal static void GuardaDiscoId(string clave, string id) { if (DatosGrandes.EnDiscoAparte && !string.IsNullOrEmpty(id)) Guarda(TDiscoId, clave, "i\t" + Esc(id) + "\n"); }
        internal static string DiscoId(string clave)
        {
            List<string[]> ls = Lee(TDiscoId, clave, false);
            return ls != null && ls.Count == 1 && ls[0].Length == 2 && ls[0][0] == "i" && ls[0][1].Length > 0 ? ls[0][1] : null;
        }
        internal static void OlvidaDiscoId(string clave)
        {
            if (!DatosGrandes.EnDiscoAparte) return;
            try { string carpeta = Carpeta(); if (carpeta != null) TryBorra(Archivo(carpeta, TDiscoId, clave)); } catch { }
        }
        internal static RocolaOsSpotifyCatalogoBusqueda Busqueda(string clave, string consulta, bool viejo)
        {
            double horas;
            List<string[]> ls = Lee(TBusqueda, clave, viejo, out horas);
            if (ls == null) return null;
            RocolaOsSpotifyCatalogoBusqueda b = BusquedaDe(ls, consulta);
            if (!viejo && RocolaOsSpotifyExplicitas.Encendida && RocolaOsSpotifyExplicitas.HayDesconocidas(b.Canciones)) return null;   // (2-12-2026, S2) guardada sin su «explicit»: se vuelve a pedir (sin red, aun asi se sirve y esas no salen)
            b.Tomada = Environment.TickCount64 - (long)(horas * 3600000.0);   // (2-12-2026, C10) con la fecha con la que se guardo: una de 6,9 dias vivia otros 7 en memoria (hasta 14)
            return b;
        }
        private static RocolaOsSpotifyCatalogoBusqueda BusquedaDe(List<string[]> ls, string consulta)
        {
            RocolaOsSpotifyCatalogoBusqueda b = new RocolaOsSpotifyCatalogoBusqueda { Consulta = consulta };
            foreach (string[] f in ls)
            {
                if (f[0] == "c") { RocolaOsSpotifyCatalogoCancion c = LeeCancion(f); if (c != null) b.Canciones.Add(c); }
                else if (f[0] == "d") { RocolaOsSpotifyCatalogoDisco d = LeeDisco(f); if (d != null) b.Discos.Add(d); }
                else if (f[0] == "a" && f.Length >= 5 && f[1].Length > 0) b.Artistas.Add(new RocolaOsSpotifyCatalogoArtista { Id = f[1], Uri = f[2], Nombre = f[3], PortadaUrl = NuloSiVacio(f[4]) });
            }
            return b;
        }
        // (buscador nuevo, B8; en un hilo de fondo, al arrancar) LAS BUSQUEDAS GUARDADAS Y AUN VIGENTES, las mas nuevas primero, hasta `max`: cada una con
        // la consulta con que se pidio (la clave de su primera linea). Solo lee: no cuenta aciertos, no borra, no toca lo demas. Sin disco aparte, nada.
        internal static List<RocolaOsSpotifyCatalogoBusqueda> BusquedasGuardadas(int max)
        {
            List<RocolaOsSpotifyCatalogoBusqueda> r = new List<RocolaOsSpotifyCatalogoBusqueda>();
            BusquedasGuardadas(max, delegate (RocolaOsSpotifyCatalogoBusqueda b) { r.Add(b); });
            return r;
        }
        // (2-12-2026, R6) LO MISMO, DE UNA EN UNA: cada busqueda se lee y se entrega a `cada` (que la aprende) y se suelta antes de leer la siguiente, en vez de tener las 1 500
        // vivas a la vez; devuelve cuantas entrego (el orden y lo leido son los mismos)
        internal static int BusquedasGuardadas(int max, Action<RocolaOsSpotifyCatalogoBusqueda> cada)
        {
            int entregadas = 0;
            try
            {
                if (!DatosGrandes.EnDiscoAparte) return 0;
                string carpeta = DatosGrandes.Ruta(Subcarpeta);
                if (!Directory.Exists(carpeta)) return 0;
                List<FileInfo> l = new List<FileInfo>();
                DateTime ya = DateTime.UtcNow; double vale = CaducaHoras(TBusqueda);
                foreach (FileInfo fi in new DirectoryInfo(carpeta).GetFiles(TBusqueda + "-*.txt"))
                    if ((ya - fi.LastWriteTimeUtc).TotalHours <= vale) l.Add(fi);
                l.Sort((a, b) => b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc));
                for (int i = 0; i < l.Count && entregadas < max; i++)
                {
                    string[] ls;
                    try { ls = File.ReadAllLines(l[i].FullName, Encoding.UTF8); } catch { continue; }
                    // el mismo cierre que Lee: «v1<TAB>clave» al principio y «fin<TAB>N» al final con las lineas de en medio
                    int cierre;
                    if (ls.Length < 3 || !ls[0].StartsWith("v1\t", StringComparison.Ordinal) || !ls[ls.Length - 1].StartsWith("fin\t", StringComparison.Ordinal)
                        || !int.TryParse(ls[ls.Length - 1].Substring(4), NumberStyles.Integer, CultureInfo.InvariantCulture, out cierre) || cierre != ls.Length - 2) continue;
                    string clave = Des(ls[0].Substring(3));
                    List<string[]> cuerpo = new List<string[]>(ls.Length);
                    for (int k = 1; k < ls.Length - 1; k++)
                    {
                        if (ls[k].Length == 0) continue;
                        string[] f = ls[k].Split('\t');
                        for (int q = 0; q < f.Length; q++) f[q] = Des(f[q]);
                        cuerpo.Add(f);
                    }
                    RocolaOsSpotifyCatalogoBusqueda b = BusquedaDe(cuerpo, clave);
                    b.Tomada = Environment.TickCount64 - (long)((ya - l[i].LastWriteTimeUtc).TotalMilliseconds);
                    entregadas++;
                    cada(b);
                }
            }
            catch (Exception ex) { RocolaOs.Apunta("spotify_catalogo", "memoria en disco: no se pudieron leer las busquedas guardadas (" + ex.GetType().Name + ")"); }
            return entregadas;
        }
        internal static void GuardaDisco(string id, RocolaOsSpotifyCatalogoDisco d)
        {
            if (d == null || d.Canciones == null || d.Canciones.Count == 0 || !DatosGrandes.EnDiscoAparte) return;
            StringBuilder sb = new StringBuilder();
            LineaDisco(sb, "D", d);
            foreach (RocolaOsSpotifyCatalogoCancion c in d.Canciones) LineaCancion(sb, c);
            sb.Append("e\t1\n");   // (la 65, P-2) leido entero: uno de 130 con solo 90 que se pueden tocar aqui no se vuelve a pedir (la 64 se salta esta linea)
            Guarda(TDisco, id, sb.ToString());
        }
        internal static RocolaOsSpotifyCatalogoDisco Disco(string id, bool viejo)
        {
            List<string[]> ls = Lee(TDisco, id, viejo);
            if (ls == null || ls.Count == 0 || ls[0][0] != "D") return null;
            RocolaOsSpotifyCatalogoDisco d = LeeDisco(ls[0]);
            if (d == null) return null;
            d.Canciones = new List<RocolaOsSpotifyCatalogoCancion>();
            for (int i = 1; i < ls.Count; i++) if (ls[i][0] == "c") { RocolaOsSpotifyCatalogoCancion c = LeeCancion(ls[i]); if (c != null) d.Canciones.Add(c); }
            if (!viejo && RocolaOsSpotifyExplicitas.Encendida && RocolaOsSpotifyExplicitas.HayDesconocidas(d.Canciones)) return null;   // (2-12-2026, S2) como Busqueda
            d.Incompleto = d.NumCanciones > 100 && d.Canciones.Count <= 100 && ls[ls.Count - 1][0] != "e";   // (la 65, P-2) lo guardo la 64, que cortaba en 100 y lo daba por entero 30 dias: al abrirlo se pide completo
            return d.Canciones.Count > 0 ? d : null;
        }
        // una pagina de pared: «clave» es la de la memoria («tipo\ndesde\nde»)
        private static string TipoDePagina(string clave) { int i = clave.IndexOf('\n'); return i < 0 ? "" : clave.Substring(0, i); }
        internal static void GuardaPagina(string clave, RocolaOsSpotifyCatalogoPagina pg)
        {
            if (pg == null || !DatosGrandes.EnDiscoAparte) return;
            StringBuilder sb = new StringBuilder();
            sb.Append("p\t").Append(I(pg.Offset)).Append('\t').Append(I(pg.Total)).Append('\t').Append(I(pg.Crudos)).Append('\n');
            foreach (RocolaOsSpotifyCatalogoDisco d in pg.Discos) LineaDisco(sb, "d", d);
            foreach (RocolaOsSpotifyCatalogoCancion c in pg.Canciones) LineaCancion(sb, c);
            Guarda(TipoDePagina(clave), clave, sb.ToString());
        }
        internal static RocolaOsSpotifyCatalogoPagina Pagina(string clave, bool viejo)
        {
            List<string[]> ls = Lee(TipoDePagina(clave), clave, viejo);
            if (ls == null || ls.Count == 0 || ls[0][0] != "p" || ls[0].Length < 4) return null;
            RocolaOsSpotifyCatalogoPagina pg = new RocolaOsSpotifyCatalogoPagina();
            int o, t, cr;
            int.TryParse(ls[0][1], NumberStyles.Integer, CultureInfo.InvariantCulture, out o); int.TryParse(ls[0][2], NumberStyles.Integer, CultureInfo.InvariantCulture, out t);
            int.TryParse(ls[0][3], NumberStyles.Integer, CultureInfo.InvariantCulture, out cr);
            pg.Offset = o; pg.Total = t; pg.Crudos = cr;
            for (int i = 1; i < ls.Count; i++)
            {
                if (ls[i][0] == "d") { RocolaOsSpotifyCatalogoDisco d = LeeDisco(ls[i]); if (d != null) pg.Discos.Add(d); }
                else if (ls[i][0] == "c") { RocolaOsSpotifyCatalogoCancion c = LeeCancion(ls[i]); if (c != null) pg.Canciones.Add(c); }
            }
            if (!viejo && RocolaOsSpotifyExplicitas.Encendida && RocolaOsSpotifyExplicitas.HayDesconocidas(pg.Canciones)) return null;   // (2-12-2026, S2) como Busqueda
            return pg;
        }

        // ---------- limpiar y vaciar ----------
        // (en el hilo de la API, al arrancar y cada 6 h) borra los vencidos del todo y, si pasa del tope, los mas viejos
        internal static void Limpia()
        {
            long ahora = Environment.TickCount64;
            // (2-12-2026, C13) con el reloj del equipo mal (sin pila, 1970) las fechas de los archivos parecen otras y Limpia borraria todo lo guardado: sin hora de verdad no se limpia
            // (no gasta el plazo de 6 h: en cuanto el reloj este bien, la siguiente vez limpia; la cache es solo cache, pero cada busqueda guardada ahorra cuota)
            if (!RelojBueno) { RocolaOsSpotifyCatalogoApi.ApuntaCallado("memoria en disco: el reloj del equipo esta mal (antes de 2026): no se limpia la cache"); return; }
            lock (cerrojo) { if (ahora - ultimaLimpieza < LimpiaCadaMs) return; ultimaLimpieza = ahora; }
            try
            {
                if (!DatosGrandes.EnDiscoAparte) return;
                string carpeta = DatosGrandes.Ruta(Subcarpeta);
                if (!Directory.Exists(carpeta)) { lock (cerrojo) { totalBytes = 0; totalArchivos = 0; } return; }
                List<FileInfo> l = new List<FileInfo>();
                long suma = 0; int quitadas = 0;
                DateTime ya = DateTime.UtcNow;
                foreach (FileInfo fi in new DirectoryInfo(carpeta).GetFiles())
                {
                    string n = fi.Name; int g = n.IndexOf('-');
                    double vale = g > 0 ? CaducaHoras(n.Substring(0, g)) : 0;
                    bool temporal = n.EndsWith(".n", StringComparison.Ordinal) && (ya - fi.LastWriteTimeUtc).TotalMinutes > 10;
                    if (vale <= 0 || temporal || (ya - fi.LastWriteTimeUtc).TotalHours > vale * VencidoVecesMax) { TryBorra(fi.FullName); quitadas++; continue; }
                    l.Add(fi); suma += fi.Length;
                }
                if (suma > TopeBytes || l.Count > TopeArchivos)
                {
                    l.Sort((a, b) => a.LastWriteTimeUtc.CompareTo(b.LastWriteTimeUtc));
                    int i = 0;
                    while (i < l.Count && (suma > TopeBytes * 9 / 10 || l.Count - i > TopeArchivos * 9 / 10)) { suma -= l[i].Length; TryBorra(l[i].FullName); quitadas++; i++; }
                    l.RemoveRange(0, i);
                }
                lock (cerrojo) { totalBytes = suma; totalArchivos = l.Count; borradas += quitadas; }
                if (quitadas > 0) RocolaOs.Apunta("spotify_catalogo", "memoria en disco: se borraron " + quitadas + " archivos vencidos o de mas (quedan " + l.Count + ", " + (suma / 1024) + " KB)");
            }
            catch (Exception ex) { RocolaOs.Apunta("spotify_catalogo", "memoria en disco: no se pudo limpiar (" + ex.GetType().Name + ")"); }
        }
        // «Vaciar la cache» de la hoja: todo lo guardado (nada mas); devuelve cuantos archivos se borraron
        internal static int Vacia()
        {
            int n = 0;
            try
            {
                if (!DatosGrandes.EnDiscoAparte) return 0;
                string carpeta = DatosGrandes.Ruta(Subcarpeta);
                if (Directory.Exists(carpeta))
                    foreach (FileInfo fi in new DirectoryInfo(carpeta).GetFiles()) { try { fi.Delete(); n++; } catch { } }
                lock (cerrojo) { totalBytes = 0; totalArchivos = 0; borradas += n; }
                RocolaOs.Apunta("spotify_catalogo", "memoria en disco: vaciada desde Ctrl+F3 -> Spotify (" + n + " archivos)");
            }
            catch (Exception ex) { RocolaOs.Apunta("spotify_catalogo", "memoria en disco: no se pudo vaciar (" + ex.GetType().Name + ")"); }
            return n;
        }

        // ---------- lo que se sabe (el estado de /run y la hoja de Spotify) ----------
        internal static void Numeros(out long aciertosDisco, out long vencidos, out long sinNada, out long escritas, out long bytes, out int archivos)
        {
            lock (cerrojo) { aciertosDisco = aciertos; vencidos = aciertosVencidos; sinNada = fallos; escritas = guardadas; bytes = totalBytes; archivos = totalArchivos; }
            if (bytes < 0 || archivos < 0)
            {   // (aun sin sumar: una vez, sin borrar nada; barato: unos cientos de archivos chicos)
                try
                {
                    long b = 0; int n = 0;
                    if (DatosGrandes.EnDiscoAparte)
                    {
                        string carpeta = DatosGrandes.Ruta(Subcarpeta);
                        if (Directory.Exists(carpeta)) foreach (FileInfo fi in new DirectoryInfo(carpeta).GetFiles()) { b += fi.Length; n++; }
                    }
                    lock (cerrojo) { totalBytes = b; totalArchivos = n; }
                    bytes = b; archivos = n;
                }
                catch { bytes = 0; archivos = 0; }
            }
        }
        internal static string TextoEstado()
        {
            long a, v, f, g, b; int n;
            Numeros(out a, out v, out f, out g, out b, out n);
            StringBuilder sb = new StringBuilder();
            sb.Append("cache_disco=").Append(DatosGrandes.EnDiscoAparte ? "si" : "no").Append('\n');
            sb.Append("cache_aciertos=").Append(a.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("cache_vencidas_servidas=").Append(v.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("cache_sin_nada=").Append(f.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("cache_guardadas=").Append(g.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("cache_archivos=").Append(n.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("cache_kb=").Append((b / 1024).ToString(CultureInfo.InvariantCulture)).Append('\n');
            return sb.ToString();
        }
    }
}
