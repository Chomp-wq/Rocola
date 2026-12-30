// (la 55, encargo NOSTALGIA, 15-12-2026) EL AÑO DE CADA CANCION (el paso 0 del encargo; AGENTS.md, entrada del 15-12-2026: F28, F29 y F30).
// Hoy la biblioteca de XP no guarda el año. Aqui un repaso de fondo (RocolaOs.Hilo: nice 19, como el de las letras, RocolaOs.Letras.cs) lee de
// cada MP3 SOLO los marcos de fecha del ID3v2.3/2.4, UNA vez por archivo (y otra si cambia su tamano o su fecha):
//   EL AÑO de la cancion  = TDRC (2.4) o TYER (2.3); si no trae ninguno, el de TDOR (2.4) o TORY (2.3), la salida original.
//   LA FECHA EXACTA       = TDOR completa (AAAA-MM-DD, la salida original); si no, TDRC completa; si no (2.3), TYER con TDAT (DDMM).
//                           Solo si trae mes y dia de verdad: con el puro año no hay fecha exacta (y F28 no sale).
// Un año fuera de 1900..2100 o una fecha que no existe (31 de abril) no cuentan: no hay dato. Nunca se adivina ni se pide nada a internet.
// LA TABLA: rocola_anios.txt en la carpeta de datos, «ruta TAB tamano TAB fecha TAB dato» (solo numeros, como rocola_letras_mp3.txt sin las
// palabras), con «dato» los dos de arriba en un solo entero (Empaca); 0 = el MP3 no trae año. En memoria, por cancion: su ruta (la misma cadena
// que la biblioteca, RocolaOsRutas.De), un sello de 4 bytes (tamano y fecha) y el dato: unos 24 bytes por cancion mas el diccionario; con
// 118 000 canciones, unos 5 MB (la medida del INFORME). TOPE: MaxCanciones; las de mas no se miran (se apunta una vez en la bitacora).
// Lo publicado (Publicado) es otro diccionario solo con las de la ultima foto de la biblioteca que traen año: lo lee la pantalla sin cerrojo.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsAnios
    {
        internal const string Archivo = "rocola_anios.txt";
        internal const int MaxCanciones = 150000;          // el tope (pensado para 118 000 canciones con holgura)
        internal const int PausaMs = 20, TandaPausa = 4;   // como las letras: cada 4 archivos, 80 ms de descanso
        private struct Entrada { internal int Sello, Dato; }
        private static readonly Dictionary<string, Entrada> porRuta = new Dictionary<string, Entrada>(StringComparer.Ordinal);   // (solo su hilo)
        private static Dictionary<string, int> publicado;   // ruta -> dato (solo las que traen año, de la ultima foto); null = aun nada
        private static List<string> pendiente; private static Action alAcabar;
        private static readonly object cerrojo = new object();
        private static readonly AutoResetEvent despierta = new AutoResetEvent(false);
        private static Thread hilo;
        private static volatile bool parar;
        private static bool leido, avisoTope;
        internal static int Mirados, ConAnio, ConFecha, EnLaTabla;   // (vivo.txt y las pruebas)
        internal static volatile bool Listo;
        internal static volatile int Version;                        // sube cada vez que se publica
        internal static volatile int Cambios;                        // (la 68) sube solo si lo publicado trae otras canciones u otros años que lo anterior
        private static readonly bool SinPausa = Environment.GetEnvironmentVariable("ROCOLA_LETRAS_SIN_PAUSA") == "1" || Environment.GetEnvironmentVariable("ROCOLA_ANIOS_SIN_PAUSA") == "1";

        internal static Dictionary<string, int> Publicado { get { return Volatile.Read(ref publicado); } }
        private static string Ruta { get { return RocolaOs.Datos(Archivo); } }

        // LA PANTALLA (por su encargo de fondo) DA LA FOTO de las rutas de los MP3; al acabar el repaso se llama 'acabado' en este hilo
        internal static void Repasa(List<string> rutas, Action acabado)
        {
            lock (cerrojo)
            {
                pendiente = rutas; alAcabar = acabado;
                if (hilo == null) hilo = RocolaOs.Hilo("nostalgia_anios", Bucle);
            }
            despierta.Set();
        }
        internal static void Para() { parar = true; despierta.Set(); }

        private static void Bucle()
        {
            Form1.PpDiscoOcioso();   // (la prioridad de disco mas baja, como el hilo de las portadas: leer 118 000 MP3 no le quita el disco a nadie)
            while (!parar)
            {
                List<string> rutas; Action fin;
                lock (cerrojo) { rutas = pendiente; fin = alAcabar; pendiente = null; alAcabar = null; }
                if (rutas == null) { despierta.WaitOne(60000); continue; }
                if (!leido) { leido = true; Lee(); }
                Pasa(rutas);
                if (parar) return;
                Publica(rutas);
                Listo = true;
                if (fin != null) { try { fin(); } catch (Exception ex) { RocolaOs.Falla(RocolaOsNostalgia.Funcion, "armar lo de cada disco", ex); } }
            }
        }

        // ------------------------------------------------------------------ el dato de una cancion
        // (anio-1800) << 18 | (anio de la fecha - 1800) << 9 | mes << 5 | dia. Cero = nada.
        internal static int Empaca(int anio, int fAnio, int fMes, int fDia)
        {
            int a = anio >= 1900 && anio <= 2100 ? anio - 1800 : 0;
            int fa = 0, fm = 0, fd = 0;
            if (FechaVale(fAnio, fMes, fDia)) { fa = fAnio - 1800; fm = fMes; fd = fDia; }
            if (a == 0 && fa != 0) a = fa;   // (con la fecha y sin el año: el de la fecha)
            return (a << 18) | (fa << 9) | (fm << 5) | fd;
        }
        internal static int AnioDe(int dato) { int a = (dato >> 18) & 511; return a == 0 ? 0 : a + 1800; }
        // la fecha exacta como AAAAMMDD, o 0 si no la hay
        internal static int FechaDe(int dato)
        {
            int fa = (dato >> 9) & 511; if (fa == 0) return 0;
            return (fa + 1800) * 10000 + ((dato >> 5) & 15) * 100 + (dato & 31);
        }
        internal static bool FechaVale(int a, int m, int d)
        {
            return a >= 1900 && a <= 2100 && m >= 1 && m <= 12 && d >= 1 && d <= DateTime.DaysInMonth(a, m);
        }

        // ------------------------------------------------------------------ la tabla en el disco
        private static int Sello(long tam, long fecha) { unchecked { ulong x = (ulong)tam * 0x9E3779B97F4A7C15UL ^ (ulong)fecha * 0xC2B2AE3D27D4EB4FUL; x ^= x >> 29; return (int)(x ^ (x >> 32)); } }
        internal static int Cortadas;
        private static void Lee()
        {
            try
            {
                if (!File.Exists(Ruta)) return;
                int lineas = 0; bool cortada = false;
                using (StreamReader sr = new StreamReader(Ruta, Encoding.UTF8, true, new FileStreamOptions { Access = FileAccess.Read, Share = FileShare.Read, BufferSize = 65536 }))
                {
                    char[] b = new char[65536]; int n = 0, ini = 0;
                    while (true)
                    {
                        int i = ini;
                        while (true)
                        {
                            int p = Array.IndexOf(b, '\n', i, n - i);
                            if (p < 0) break;
                            lineas++;
                            UnRenglon(new ReadOnlySpan<char>(b, ini, p - ini).TrimEnd('\r'));
                            i = ini = p + 1;
                        }
                        if (ini > 0) { Array.Copy(b, ini, b, 0, n - ini); n -= ini; ini = 0; }
                        else if (n == b.Length) Array.Resize(ref b, b.Length * 2);
                        int k = sr.Read(b, n, b.Length - n);
                        if (k <= 0) { cortada = n > 0; break; }
                        n += k;
                    }
                }
                // un corte de luz a media escritura: la ultima linea se descarta (ese MP3 se vuelve a mirar) y el archivo se corta ahi
                if (cortada)
                {
                    string texto = File.ReadAllText(Ruta, Encoding.UTF8);
                    int ult = texto.LastIndexOf('\n');
                    string t0 = Ruta + ".nuevo";
                    File.WriteAllText(t0, ult >= 0 ? texto.Substring(0, ult + 1) : "", new UTF8Encoding(false));
                    File.Move(t0, Ruta, true);
                    Interlocked.Increment(ref Cortadas);
                    RocolaOs.Apunta(RocolaOsNostalgia.Funcion, Archivo + " acababa a medias (un corte de luz): se descarto su ultima linea");
                }
                // se compacta como la de las letras: si sobra mas de un tercio (y al menos 200 renglones viejos), el ultimo de cada archivo
                if (lineas - porRuta.Count >= 200 && lineas > porRuta.Count * 3 / 2) Reescribe(lineas);
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsNostalgia.Funcion, "leer " + Archivo, ex); }
        }
        // (el archivo guarda el tamano y la fecha; en memoria solo su sello)
        private static readonly Dictionary<string, long[]> crudo = new Dictionary<string, long[]>(StringComparer.Ordinal);   // (solo para reescribir al compactar; se vacia)
        private static void UnRenglon(ReadOnlySpan<char> l)
        {
            Span<int> ini = stackalloc int[4], fin = stackalloc int[4];
            if (RocolaOsTexto.Campos(l, '\t', ini, fin) < 4) return;
            long tam, fecha; int dato;
            if (!long.TryParse(l.Slice(ini[1], fin[1] - ini[1]), NumberStyles.Integer, CultureInfo.InvariantCulture, out tam)) return;
            if (!long.TryParse(l.Slice(ini[2], fin[2] - ini[2]), NumberStyles.Integer, CultureInfo.InvariantCulture, out fecha)) return;
            if (!int.TryParse(l.Slice(ini[3], fin[3] - ini[3]), NumberStyles.Integer, CultureInfo.InvariantCulture, out dato)) return;
            if (dato != 0 && AnioDe(dato) == 0) dato = 0;   // (un dato raro no se da por bueno)
            string r = RocolaOsRutas.De(l.Slice(ini[0], fin[0] - ini[0]));
            if (!porRuta.ContainsKey(r) && porRuta.Count >= MaxCanciones) return;
            porRuta[r] = new Entrada { Sello = Sello(tam, fecha), Dato = dato };
            crudo[r] = new[] { tam, fecha };
        }
        private static void Reescribe(int lineas)
        {
            StringBuilder sb = new StringBuilder();
            foreach (KeyValuePair<string, Entrada> kv in porRuta)
            {
                long[] tf; if (!crudo.TryGetValue(kv.Key, out tf)) continue;
                Renglon(sb, kv.Key, tf[0], tf[1], kv.Value.Dato);
            }
            string t = Ruta + ".nuevo";
            File.WriteAllText(t, sb.ToString(), new UTF8Encoding(false));
            File.Move(t, Ruta, true);
            RocolaOs.Apunta(RocolaOsNostalgia.Funcion, Archivo + " compactado: " + lineas.ToString(CultureInfo.InvariantCulture) + " renglones a " + porRuta.Count.ToString(CultureInfo.InvariantCulture));
        }
        private static void Renglon(StringBuilder sb, string ruta, long tam, long fecha, int dato)
        {
            sb.Append(ruta.Replace('\t', ' ').Replace('\n', ' ')).Append('\t').Append(tam.ToString(CultureInfo.InvariantCulture)).Append('\t')
              .Append(fecha.ToString(CultureInfo.InvariantCulture)).Append('\t').Append(dato.ToString(CultureInfo.InvariantCulture)).Append('\n');
        }

        // ------------------------------------------------------------------ el repaso
        private static void Pasa(List<string> rutas)
        {
            crudo.Clear(); crudo.TrimExcess();   // (lo de leer ya no hace falta)
            StringBuilder nuevas = new StringBuilder();
            int vistas = 0, conAnio = 0, sinPausa = 0;
            foreach (string r in rutas)
            {
                if (parar) break;
                long tam, fecha;
                if (!RocolaOsSelloArchivo.Mira(r, out tam, out _, out fecha)) continue;
                int s = Sello(tam, fecha);
                Entrada ya;
                bool esta = porRuta.TryGetValue(r, out ya);
                if (esta && ya.Sello == s) continue;
                if (!esta && porRuta.Count >= MaxCanciones)
                {
                    if (!avisoTope) { avisoTope = true; RocolaOs.Apunta(RocolaOsNostalgia.Funcion, "la biblioteca pasa de " + MaxCanciones.ToString(CultureInfo.InvariantCulture) + " canciones: las demas no se miran (sin año)"); }
                    continue;
                }
                int dato = 0;
                try { dato = DatoDelMp3(r); } catch { }
                porRuta[r] = new Entrada { Sello = s, Dato = dato };
                Renglon(nuevas, r, tam, fecha, dato);
                vistas++; if (dato != 0) conAnio++;
                if (nuevas.Length > 64 * 1024) Escribe(nuevas);
                if (!SinPausa && ++sinPausa >= TandaPausa) { sinPausa = 0; Thread.Sleep(PausaMs * TandaPausa); }
            }
            Escribe(nuevas);
            Interlocked.Add(ref Mirados, vistas); Interlocked.Add(ref ConAnio, conAnio);
            if (vistas > 0) RocolaOs.Apunta(RocolaOsNostalgia.Funcion, vistas.ToString(CultureInfo.InvariantCulture) + " MP3 mirados, " + conAnio.ToString(CultureInfo.InvariantCulture) + " con año");
        }
        private static void Escribe(StringBuilder sb)
        {
            if (sb.Length == 0) return;
            try { File.AppendAllText(Ruta, sb.ToString(), new UTF8Encoding(false)); }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsNostalgia.Funcion, "escribir " + Archivo, ex); }
            sb.Clear();
        }
        private static void Publica(List<string> rutas)
        {
            int conFecha = 0;
            Dictionary<string, int> d = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (string r in rutas)
            {
                Entrada x;
                if (!porRuta.TryGetValue(r, out x) || x.Dato == 0) continue;
                d[r] = x.Dato;
                if (FechaDe(x.Dato) != 0) conFecha++;
            }
            EnLaTabla = d.Count; ConFecha = conFecha;
            bool otra = !Igual(publicado, d);
            Volatile.Write(ref publicado, d);
            if (otra) Cambios++;   // (despues de publicar: quien lee Cambios y luego Publicado no se queda con la vieja)
            Version++;
        }

        private static bool Igual(Dictionary<string, int> a, Dictionary<string, int> b)
        {
            if (a == null || a.Count != b.Count) return false;
            foreach (KeyValuePair<string, int> kv in b) { int v; if (!a.TryGetValue(kv.Key, out v) || v != kv.Value) return false; }
            return true;
        }

        // ------------------------------------------------------------------ los marcos de fecha del ID3v2.3 / 2.4
        // El dato de un MP3 (0 si no trae año). Solo lee los marcos de texto de fecha; salta todo lo demas (la portada, la letra) sin leerlo.
        internal static int DatoDelMp3(string ruta)
        {
            string tyer = null, tdrc = null, tdor = null, tory = null, tdat = null;
            using (FileStream fs = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 4096))
            {
                byte[] cab = new byte[10];
                if (fs.Read(cab, 0, 10) != 10 || cab[0] != 'I' || cab[1] != 'D' || cab[2] != '3' || cab[3] < 3 || cab[3] > 4) return 0;
                int major = cab[3]; bool unsync = (cab[5] & 0x80) != 0;
                long size = ((cab[6] & 0x7f) << 21) | ((cab[7] & 0x7f) << 14) | ((cab[8] & 0x7f) << 7) | (cab[9] & 0x7f);
                long fin = Math.Min(fs.Length, 10 + size);
                if (major == 3 && unsync) return 0;   // (2.3 con el escape global: muy raro; se queda sin año antes que leerlo mal)
                if ((cab[5] & 0x40) != 0)
                {
                    byte[] eh = new byte[4]; if (fs.Read(eh, 0, 4) != 4) return 0;
                    long es = major >= 4 ? ((eh[0] & 0x7f) << 21) | ((eh[1] & 0x7f) << 14) | ((eh[2] & 0x7f) << 7) | (eh[3] & 0x7f) : ((long)eh[0] << 24) | ((long)eh[1] << 16) | ((long)eh[2] << 8) | eh[3];
                    fs.Position += major >= 4 ? es - 4 : es;
                }
                byte[] fh = new byte[10];
                while (fs.Position + 10 <= fin)
                {
                    if (fs.Read(fh, 0, 10) != 10 || fh[0] == 0) break;
                    long fsz = major >= 4 ? ((fh[4] & 0x7f) << 21) | ((fh[5] & 0x7f) << 14) | ((fh[6] & 0x7f) << 7) | (fh[7] & 0x7f) : ((long)fh[4] << 24) | ((long)fh[5] << 16) | ((long)fh[6] << 8) | fh[7];
                    if (fsz <= 0 || fs.Position + fsz > fin) break;
                    int cual = fh[0] != 'T' ? 0
                        : fh[1] == 'Y' && fh[2] == 'E' && fh[3] == 'R' ? 1
                        : fh[1] == 'D' && fh[2] == 'R' && fh[3] == 'C' ? 2
                        : fh[1] == 'D' && fh[2] == 'O' && fh[3] == 'R' ? 3
                        : fh[1] == 'O' && fh[2] == 'R' && fh[3] == 'Y' ? 4
                        : fh[1] == 'D' && fh[2] == 'A' && fh[3] == 'T' ? 5 : 0;
                    if (cual == 0 || fsz > 256) { fs.Position += fsz; continue; }
                    byte[] b = new byte[fsz]; int leidos = 0, rr;
                    while (leidos < fsz && (rr = fs.Read(b, leidos, (int)fsz - leidos)) > 0) leidos += rr;
                    bool raro = major >= 4 ? (fh[9] & 0x0C) != 0 : (fh[9] & 0xC0) != 0;   // comprimido o cifrado
                    if (raro) continue;
                    if (major >= 4 && (unsync || (fh[9] & 0x02) != 0)) b = SinUnsync(b);
                    int s = 0;
                    if (major >= 4) { if ((fh[9] & 0x40) != 0) s++; if ((fh[9] & 0x01) != 0) s += 4; }
                    else if ((fh[9] & 0x20) != 0) s++;
                    string v = Texto(b, s);
                    switch (cual) { case 1: tyer = v; break; case 2: tdrc = v; break; case 3: tdor = v; break; case 4: tory = v; break; case 5: tdat = v; break; }
                }
            }
            return DatoDe(tyer, tdrc, tdor, tory, tdat);
        }
        // (de los textos de los marcos; separado para las pruebas)
        internal static int DatoDe(string tyer, string tdrc, string tdor, string tory, string tdat)
        {
            int a, m, d, anio = 0;
            if (Fecha(tdrc, out a, out m, out d)) anio = a;
            else if (Fecha(tyer, out a, out m, out d)) anio = a;
            int fa = 0, fm = 0, fd = 0;
            if (Fecha(tdor, out a, out m, out d))
            {
                if (m > 0 && d > 0) { fa = a; fm = m; fd = d; }
                if (anio == 0) anio = a;
            }
            if (fa == 0 && Fecha(tdrc, out a, out m, out d) && m > 0 && d > 0) { fa = a; fm = m; fd = d; }
            if (fa == 0 && tdrc == null && Fecha(tyer, out a, out m, out d) && tdat != null && tdat.Trim().Length == 4)
            {
                // 2.3: TDAT es «DDMM»
                int dd, mm; string t = tdat.Trim();
                if (int.TryParse(t.AsSpan(0, 2), NumberStyles.None, CultureInfo.InvariantCulture, out dd) && int.TryParse(t.AsSpan(2, 2), NumberStyles.None, CultureInfo.InvariantCulture, out mm)) { fa = a; fm = mm; fd = dd; }
            }
            if (anio == 0 && Fecha(tory, out a, out m, out d)) anio = a;
            if (!FechaVale(fa, fm, fd)) { fa = fm = fd = 0; }
            return Empaca(anio, fa, fm, fd);
        }
        // «1985», «1985-03», «1985-03-21», «1985-03-21T10:00»: el año (1900..2100) y, si vienen, el mes y el dia (0 si no)
        internal static bool Fecha(string s, out int a, out int m, out int d)
        {
            a = m = d = 0;
            if (s == null) return false;
            s = s.Trim();
            if (s.Length < 4) return false;
            for (int i = 0; i < 4; i++) if (s[i] < '0' || s[i] > '9') return false;
            if (s.Length > 4 && s[4] >= '0' && s[4] <= '9') return false;   // (no es un año: «19851»)
            a = (s[0] - '0') * 1000 + (s[1] - '0') * 100 + (s[2] - '0') * 10 + (s[3] - '0');
            if (a < 1900 || a > 2100) { a = 0; return false; }
            if (s.Length >= 7 && s[4] == '-' && char.IsDigit(s[5]) && char.IsDigit(s[6]) && (s.Length == 7 || !char.IsDigit(s[7])))
            {
                int mm = (s[5] - '0') * 10 + (s[6] - '0');
                if (mm >= 1 && mm <= 12)
                {
                    m = mm;
                    if (s.Length >= 10 && s[7] == '-' && char.IsDigit(s[8]) && char.IsDigit(s[9]) && (s.Length == 10 || !char.IsDigit(s[10])))
                    {
                        int dd = (s[8] - '0') * 10 + (s[9] - '0');
                        if (dd >= 1 && dd <= DateTime.DaysInMonth(a, mm)) d = dd; else m = 0;   // (una fecha que no existe: solo el año)
                    }
                }
            }
            return true;
        }
        private static string Texto(byte[] b, int s)
        {
            if (s >= b.Length) return null;
            byte enc = b[s]; s++;
            int n = b.Length - s; if (n <= 0) return null;
            string r;
            switch (enc)
            {
                case 1:
                    if (n >= 2 && b[s] == 0xFF && b[s + 1] == 0xFE) r = Encoding.Unicode.GetString(b, s + 2, n - 2);
                    else if (n >= 2 && b[s] == 0xFE && b[s + 1] == 0xFF) r = Encoding.BigEndianUnicode.GetString(b, s + 2, n - 2);
                    else r = Encoding.Unicode.GetString(b, s, n);
                    break;
                case 2: r = Encoding.BigEndianUnicode.GetString(b, s, n); break;
                case 3: r = Encoding.UTF8.GetString(b, s, n); break;
                default: r = Encoding.Latin1.GetString(b, s, n); break;
            }
            int z = r.IndexOf('\0'); if (z >= 0) r = r.Substring(0, z);   // (varios valores: el primero)
            return r;
        }
        private static byte[] SinUnsync(byte[] b)
        {
            List<byte> r = new List<byte>(b.Length);
            for (int i = 0; i < b.Length; i++) { r.Add(b[i]); if (b[i] == 0xFF && i + 1 < b.Length && b[i + 1] == 0x00) i++; }
            return r.ToArray();
        }

        // (pruebas) la tabla en memoria de cero
        internal static void PruebaOlvida() { porRuta.Clear(); crudo.Clear(); leido = false; Volatile.Write(ref publicado, null); Mirados = ConAnio = 0; }
        internal static void PruebaRepasaYa(List<string> rutas) { if (!leido) { leido = true; Lee(); } Pasa(rutas); Publica(rutas); }
        internal static int PruebaEnMemoria { get { return porRuta.Count; } }
        internal static void PruebaPon(string ruta, int dato) { porRuta[ruta] = new Entrada { Sello = ruta.Length, Dato = dato }; }
        internal static void PruebaPublica(List<string> rutas) { Publica(rutas); }
    }
}
