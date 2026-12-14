// R1: RELLENAR LOS HUECOS DE LOS MP3 VIEJOS (decision del dueno del 22-11-2026: «R1: rellenar huecos de los MP3 viejos» en Rocola OS; la
// propuesta, AUDIO_P1_D1_D2_Y_TECNICAS_MODEST_2026-10-30.md; por que no se pudo en XP, AUDIO_R2_Y_SEPARACION_VOZ_MODEST_2026-10-31.md §2;
// como quedo, FASE11_relleno-huecos.md). Dos funciones de Rocola OS, como R2 (el pre-eco: el repaso mide, el interruptor decide):
//   huecos_mide     (ENCENDIDA de fabrica: solo mide, no cambia el sonido) un repaso de fondo (RocolaOs.Hilo, nice 19) lee de cada MP3 de la
//                   biblioteca tres tramos (al 20, 50 y 80 %, unos 380 KB cada uno; el archivo entero si es chico) con el lector de
//                   RocolaOs.HuecosMp3.cs y cuenta, de 3 kHz al corte de cada granulo, las lineas que vinieron a cero y cuanto les pondria el
//                   relleno frente a lo que traen esas bandas (en dB). Una vez por archivo (otra si cambia su tamano o su fecha), en
//                   rocola_huecos.txt de la carpeta de datos («ruta TAB tamano TAB fecha TAB algoritmo TAB cuadros TAB candidatas TAB huecos
//                   TAB relleno en decimas de dB»; solo numeros). Una cancion TRAE HUECOS si su relleno llega a UmbralDb (-20 dB) o mas, con
//                   un minimo de lineas candidatas (medido con musica sintetica: LAME 320, 192 y 128 dan -39, -25 y -21 dB y no; LAME 96 y 64
//                   y shine 128 y 96, de -18 a -14 dB, si). El veredicto se saca de los numeros al leerlos: cambiar el umbral no obliga a
//                   medir otra vez.
//   relleno_huecos  (APAGADA de fabrica: cambia el sonido y hay que oirlo en el bar antes) en las canciones que TRAEN HUECOS, el descompresor
//                   de la cancion (libmpg123, o NLayer en coma flotante) va envuelto: cada cuadro se descomprime como siempre y el mismo
//                   cuadro pasa por el lector de los huecos, que da el relleno ya sintetizado, y se suma (RocolaOsRellenoHuecos). Ganchos
//                   g260 (Codigo/Form1.Sonido.cs, AbreMp3) y g261 (Codigo/CancionEnMemoria.cs, AbreMp3 desde la memoria): solo donde se abre
//                   una cancion PARA QUE SUENE; lo que mide XP (LectorMedida) no se envuelve. «Escuchar sin mejoras» lo deja pasar (desde el
//                   latido, en un segundo como mucho). Encenderla vale desde el siguiente arranque y para las canciones que se abran desde
//                   entonces (como R2, que no se mete a media cancion).
// APAGADA (o sin medida, o una cancion sin huecos): g260 y g261 devuelven el MISMO descompresor de XP: bit a bit como hoy.
// SIN ROCOLA_OS: tambien (RocolaOs.Activo es false), y no se mide ni se escribe nada.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using NAudio.Wave;

namespace Rocola
{
    internal static class RocolaOsHuecos
    {
        internal const string Mide = "huecos_mide", Rellena = "relleno_huecos";
        internal const string Archivo = "rocola_huecos.txt";
        internal const int Algoritmo = 2;
        internal const double UmbralDb = -20.0;         // desde cuanto relleno frente a lo que traen las bandas «trae huecos» (FASE11_relleno-huecos.md)
        internal const long CandidatasMin = 20000;      // y con cuantas lineas candidatas como minimo (una cancion casi muda en los agudos no opina)
        internal const int TramoBytes = 384 * 1024, Tramos = 3;
        internal const int PausaMs = 50;                // entre archivo y archivo (y lo que tarde cada uno)

        private sealed class Entrada { internal long Tam, Fecha; internal int Alg; internal long Cuadros, Candidatas, Huecos; internal int DecimasDb = -990; }
        private static readonly Dictionary<string, Entrada> porRuta = new Dictionary<string, Entrada>(StringComparer.Ordinal);   // (solo su hilo)
        private static Dictionary<string, float> conHuecos = new Dictionary<string, float>(StringComparer.Ordinal);            // publicado entero
        private static List<string> pendiente;
        private static readonly object cerrojo = new object();
        private static readonly AutoResetEvent despierta = new AutoResetEvent(false);
        private static Thread hilo;
        private static volatile bool parar;
        private static bool leido;
        internal static int Medidas, ConHuecosN, Mirados;
        internal static double MsMedida;                 // lo que tardo la ultima medida (para vivo.txt)
        internal static volatile bool Listo;
        internal static volatile bool Leida;             // (la 55, PM) la tabla ya se leyo al arrancar (RocolaOs.LimpiezaArranque.cs espera a las tablas)
        internal static int Sonando;                     // cuantos descompresores envueltos hay abiertos
        internal static long RellenadosSonando;          // bandas rellenadas en las canciones abiertas (para vivo.txt)
        private static readonly bool SinPausa = Environment.GetEnvironmentVariable("ROCOLA_HUECOS_SIN_PAUSA") == "1";   // (pruebas)

        // ¿esta cancion TRAE HUECOS? (desde cualquier hilo: el diccionario publicado no cambia)
        internal static bool TraeHuecos(string ruta)
        {
            float p;
            return ruta != null && Volatile.Read(ref conHuecos).TryGetValue(ruta, out p);
        }
        internal static bool Veredicto(long candidatas, double rellenoDb) { return candidatas >= CandidatasMin && rellenoDb >= UmbralDb; }
        internal static int Decimas(double db) { return (int)Math.Round(Math.Max(-99.0, Math.Min(99.0, db)) * 10); }

        // (2-12-2026, F2) ¿SIRVE REPASAR? Lo que sale de rocola_huecos.txt solo lo usa el relleno de huecos (que va con el mando «Arreglar agudos y
        // huecos de MP3 viejos», agudos_mp3, apagado de fabrica, o con la funcion relleno_huecos) y, sin ficha, un punto de la regla de las copias.
        // Con eso apagado no se lee 1,15 MB de cada MP3 de la biblioteca (30 000 canciones: unas 2 h de un nucleo en la rocola y 34 GB leidos);
        // para las copias se mide a demanda, solo la pareja que lo pide (TraeHuecosParaCopias). Lo ya medido se conserva.
        internal static bool Sirve { get { return RocolaOsCadenasNuevas.Agudos || RocolaOs.Encendida(Rellena); } }
        internal static volatile bool Repaso;            // el latido lo pone: el repaso de toda la biblioteca esta en marcha
        private static List<string> primeras;            // (con el repaso) lo que suena y lo que espera en la cola: se miden antes y se publican al momento
        internal static void Repasa(List<string> rutas) { Repasa(rutas, null); }
        internal static void Repasa(List<string> rutas, List<string> primero)
        {
            lock (cerrojo)
            {
                pendiente = rutas; if (primero != null && primero.Count > 0) primeras = primero;
                if (hilo == null) hilo = RocolaOs.Hilo(Mide, Bucle);
            }
            despierta.Set();
        }
        // LA REGLA DE LAS COPIAS pregunta «¿trae huecos?» cuando la ficha no lo dice. Con el repaso en marcha, lo de siempre (lo publicado); sin
        // el, se mide ESE archivo ahora (desde el hilo de las copias; 85 ms, una vez por archivo y sello) y el veredicto es el mismo que daria el repaso.
        private sealed class DeDemanda { internal long Tam, Fecha; internal bool Trae; }
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, DeDemanda> aDemanda = new System.Collections.Concurrent.ConcurrentDictionary<string, DeDemanda>(StringComparer.Ordinal);
        internal static long MedidasAlMomento;
        internal static bool TraeHuecosParaCopias(string ruta)
        {
            if (TraeHuecos(ruta)) return true;
            if (Repaso || ruta == null) return false;
            long tam, fecha;
            if (!RocolaOsSelloArchivo.Mira(ruta, out tam, out _, out fecha)) return false;   // (la 55, PM: sin FileInfo, los mismos numeros)
            DeDemanda d;
            if (aDemanda.TryGetValue(ruta, out d) && d.Tam == tam && d.Fecha == fecha) return d.Trae;
            RocolaOsHuecosMp3 m = null;
            try { m = MideArchivo(ruta); } catch { }
            bool trae = m != null && Veredicto(m.Candidatas, Decimas(m.RellenoDb) / 10.0);
            aDemanda[ruta] = new DeDemanda { Tam = tam, Fecha = fecha, Trae = trae };
            Interlocked.Increment(ref MedidasAlMomento);
            return trae;
        }
        internal static void Para() { parar = true; despierta.Set(); }

        private static void Bucle()
        {
            while (!parar)
            {
                List<string> rutas, primero;
                lock (cerrojo) { rutas = pendiente; pendiente = null; primero = primeras; primeras = null; }
                if (rutas == null) { despierta.WaitOne(60000); continue; }
                if (!leido) { leido = true; Lee(); Publica(); Leida = true; }
                // (2-12-2026, F2) lo que suena y lo que espera en la cola, antes y publicado al momento (si no, hasta unos 650 archivos despues)
                if (primero != null && Pasa(primero) > 0) Publica();
                // (30-11-2026, rendimiento) si el repaso no midio ninguno nuevo o cambiado, el diccionario publicado ya es el mismo: no se rehace
                if (Pasa(rutas) > 0) Publica();
                Listo = true;
            }
        }

        private static string Ruta { get { return RocolaOs.Datos(Archivo); } }
        private static void Lee()
        {
            int lineas = 0;
            try
            {
                if (!File.Exists(Ruta)) return;
                // (2-12-2026, F4) renglon a renglon y sin cadenas de mas: ver RocolaOs.TextoSpan.cs
                RocolaOsTexto.LeeRenglones(Ruta, delegate (ReadOnlySpan<char> l)
                {
                    lineas++;
                    Span<int> ini = stackalloc int[16], fin = stackalloc int[16];
                    int nc = RocolaOsTexto.Campos(l, '\t', ini, fin);
                    if (nc < 8) return;
                    Entrada x = new Entrada();
                    long.TryParse(l.Slice(ini[1], fin[1] - ini[1]), NumberStyles.Integer, CultureInfo.InvariantCulture, out x.Tam);
                    long.TryParse(l.Slice(ini[2], fin[2] - ini[2]), NumberStyles.Integer, CultureInfo.InvariantCulture, out x.Fecha);
                    int.TryParse(l.Slice(ini[3], fin[3] - ini[3]), NumberStyles.Integer, CultureInfo.InvariantCulture, out x.Alg);
                    long.TryParse(l.Slice(ini[4], fin[4] - ini[4]), NumberStyles.Integer, CultureInfo.InvariantCulture, out x.Cuadros);
                    long.TryParse(l.Slice(ini[5], fin[5] - ini[5]), NumberStyles.Integer, CultureInfo.InvariantCulture, out x.Candidatas);
                    long.TryParse(l.Slice(ini[6], fin[6] - ini[6]), NumberStyles.Integer, CultureInfo.InvariantCulture, out x.Huecos);
                    int.TryParse(l.Slice(ini[7], fin[7] - ini[7]), NumberStyles.Integer, CultureInfo.InvariantCulture, out x.DecimasDb);
                    porRuta[RocolaOsRutas.De(l.Slice(ini[0], fin[0] - ini[0]))] = x;   // (la 55, PM) la misma cadena que la ruta de la biblioteca
                });
                // (como rocola_letras_mp3.txt) solo se anaden renglones: si sobra mas de un tercio (y al menos 200), se reescribe con el ultimo de cada uno
                if (lineas - porRuta.Count >= 200 && lineas > porRuta.Count * 3 / 2)
                {
                    StringBuilder sb = new StringBuilder();
                    foreach (KeyValuePair<string, Entrada> kv in porRuta) Renglon(sb, kv.Key, kv.Value);
                    string t = Ruta + ".nuevo";
                    File.WriteAllText(t, sb.ToString(), new UTF8Encoding(false));
                    File.Move(t, Ruta, true);
                    RocolaOs.Apunta(Mide, Archivo + " compactado: " + lineas.ToString(CultureInfo.InvariantCulture) + " renglones a " + porRuta.Count.ToString(CultureInfo.InvariantCulture));
                }
            }
            catch (Exception ex) { RocolaOs.Falla(Mide, "leer " + Archivo, ex); }
        }
        private static void Renglon(StringBuilder sb, string ruta, Entrada x)
        {
            sb.Append(ruta.Replace('\t', ' ').Replace('\n', ' ')).Append('\t').Append(x.Tam.ToString(CultureInfo.InvariantCulture)).Append('\t')
              .Append(x.Fecha.ToString(CultureInfo.InvariantCulture)).Append('\t').Append(x.Alg.ToString(CultureInfo.InvariantCulture)).Append('\t')
              .Append(x.Cuadros.ToString(CultureInfo.InvariantCulture)).Append('\t').Append(x.Candidatas.ToString(CultureInfo.InvariantCulture)).Append('\t')
              .Append(x.Huecos.ToString(CultureInfo.InvariantCulture)).Append('\t').Append(x.DecimasDb.ToString(CultureInfo.InvariantCulture)).Append('\n');
        }
        private static void Publica()
        {
            Dictionary<string, float> d = new Dictionary<string, float>(StringComparer.Ordinal);
            int medidas = 0;
            foreach (KeyValuePair<string, Entrada> kv in porRuta)
            {
                if (kv.Value.Alg != Algoritmo) continue;
                medidas++;
                if (Veredicto(kv.Value.Candidatas, kv.Value.DecimasDb / 10.0)) d[kv.Key] = kv.Value.DecimasDb / 10f;
            }
            Medidas = medidas; ConHuecosN = d.Count;
            Volatile.Write(ref conHuecos, d);
        }
        private static int Pasa(List<string> rutas)
        {
            StringBuilder nuevas = new StringBuilder();
            int vistas = 0, con = 0;
            foreach (string r in rutas)
            {
                if (parar) break;
                long tam, fecha;
                // (la 55, PM: RocolaOs.SelloArchivo.cs) sin un FileInfo por archivo: lo mismo con una llamada a statx (o con FileInfo si es un caso raro)
                if (!RocolaOsSelloArchivo.Mira(r, out tam, out _, out fecha)) continue;
                Entrada ya;
                if (porRuta.TryGetValue(r, out ya) && ya.Tam == tam && ya.Fecha == fecha && ya.Alg == Algoritmo) continue;
                RocolaOsHuecosMp3 m = null;
                long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                try { m = MideArchivo(r); } catch { }
                MsMedida = RocolaOs.Ms(t0);
                Entrada x = new Entrada { Tam = tam, Fecha = fecha, Alg = Algoritmo };
                if (m != null) { x.Cuadros = m.Cuadros - m.CuadrosRaros; x.Candidatas = m.Candidatas; x.Huecos = m.Huecos; x.DecimasDb = Decimas(m.RellenoDb); }
                porRuta[r] = x;
                Renglon(nuevas, r, x);
                vistas++; Interlocked.Increment(ref Mirados);
                if (Veredicto(x.Candidatas, x.DecimasDb / 10.0)) con++;
                if (nuevas.Length > 64 * 1024) { Escribe(nuevas); Publica(); }
                if (!SinPausa) Thread.Sleep(PausaMs);
            }
            Escribe(nuevas);
            if (vistas > 0) RocolaOs.Apunta(Mide, vistas.ToString(CultureInfo.InvariantCulture) + " MP3 medidos, " + con.ToString(CultureInfo.InvariantCulture) + " con huecos");
            return vistas;
        }
        private static void Escribe(StringBuilder sb)
        {
            if (sb.Length == 0) return;
            try { File.AppendAllText(Ruta, sb.ToString(), new UTF8Encoding(false)); }
            catch (Exception ex) { RocolaOs.Falla(Mide, "escribir " + Archivo, ex); }
            sb.Clear();
        }

        // LA MEDIDA DE UN MP3: tres tramos (o el archivo entero si es chico), cuadro a cuadro desde la primera cabecera que se confirma con la
        // siguiente. Solo lee: el archivo se abre para leer y se comparte.
        internal static RocolaOsHuecosMp3 MideArchivo(string ruta)
        {
            RocolaOsHuecosMp3 m = new RocolaOsHuecosMp3(1);
            using (FileStream fs = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 65536))
            {
                long largo = fs.Length, inicio = 0;
                byte[] cab = new byte[10];
                if (fs.Read(cab, 0, 10) == 10 && cab[0] == 'I' && cab[1] == 'D' && cab[2] == '3')
                    inicio = 10 + ((cab[6] & 0x7F) << 21 | (cab[7] & 0x7F) << 14 | (cab[8] & 0x7F) << 7 | (cab[9] & 0x7F)) + ((cab[5] & 0x10) != 0 ? 10 : 0);
                long audio = largo - inicio;
                if (audio <= 0) return m;
                // (30-11-2026, rendimiento) un solo arreglo por hilo, reusado (antes uno de hasta 1,15 MB por MP3, al monton de objetos grandes)
                byte[] buf = bufMedida ?? (bufMedida = new byte[TramoBytes * Tramos]);
                if (audio <= (long)TramoBytes * Tramos) { fs.Position = inicio; int n = LeeTodo(fs, buf, (int)audio); Recorre(m, buf, n); return m; }
                for (int k = 0; k < Tramos; k++)
                {
                    long desde = inicio + (long)((audio - TramoBytes) * (0.2 + 0.3 * k));
                    fs.Position = desde;
                    int n = LeeTodo(fs, buf, TramoBytes);
                    m.Reinicia();
                    Recorre(m, buf, n);
                }
            }
            return m;
        }
        [ThreadStatic] private static byte[] bufMedida;
        private static int LeeTodo(Stream s, byte[] b, int n)
        {
            int hecho = 0;
            while (hecho < n) { int r = s.Read(b, hecho, n - hecho); if (r <= 0) break; hecho += r; }
            return hecho;
        }
        // el largo de un cuadro de MPEG-1, MPEG-2 o MPEG-2.5 capa III desde su cabecera (0 si no es uno; B4, 29-11-2026)
        internal static int LargoCuadro(byte[] b, int i)
        {
            if (b[i] != 0xFF || (b[i + 1] & 0xE0) != 0xE0) return 0;   // sincronia
            int version = (b[i + 1] >> 3) & 3, capa = (b[i + 1] >> 1) & 3;
            if (version == 1 || capa != 1) return 0;   // solo capa III, MPEG-1/2/2.5
            int kbpsIdx = b[i + 2] >> 4, ti = (b[i + 2] >> 2) & 3;
            if (kbpsIdx == 0 || kbpsIdx == 15 || ti == 3) return 0;
            bool lsf = version != 3;
            int sf = version == 3 ? ti : (version == 2 ? 3 + ti : 6 + ti);
            int kb = lsf ? RocolaOsHuecosTablas.KbpsMpeg2[kbpsIdx] : RocolaOsHuecosTablas.KbpsMpeg1[kbpsIdx];
            int tasa = RocolaOsHuecosTablas.Tasa9[sf];
            if (kb == 0 || tasa == 0) return 0;
            return (lsf ? 72000 : 144000) * kb / tasa + ((b[i + 2] >> 1) & 1);
        }
        private static void Recorre(RocolaOsHuecosMp3 m, byte[] b, int n)
        {
            int i = 0;
            byte[] cuadro = new byte[2048];
            // la primera cabecera que se confirma con la siguiente (misma version, capa y tasa)
            while (i + 4 <= n)
            {
                int l = LargoCuadro(b, i);
                if (l > 0 && i + l + 4 <= n && LargoCuadro(b, i + l) > 0 && ((b[i + 1] ^ b[i + l + 1]) & 0x1E) == 0 && ((b[i + 2] ^ b[i + l + 2]) & 0x0C) == 0) break;
                i++;
            }
            while (i + 4 <= n)
            {
                int l = LargoCuadro(b, i);
                if (l <= 0 || i + l > n) break;
                Buffer.BlockCopy(b, i, cuadro, 0, l);
                m.Cuadro(cuadro, l, null, false);
                i += l;
            }
        }
    }

    // EL DESCOMPRESOR ENVUELTO (relleno_huecos, en una cancion que TRAE HUECOS): el de XP descomprime; el lector de los huecos lee el MISMO
    // cuadro y da su relleno ya sintetizado, que se suma. libmpg123 da cada cuadro al recibirlo, salvo el primero (y el primero tras un
    // salto), del que no da nada (lo comprueba la prueba: la sintesis propia de la cancion entera cae con desfase 0 sobre lo de libmpg123).
    // El relleno va por una cola para que, aunque el de XP diera a destiempo, cada muestra de relleno caiga en su muestra. Con «Escuchar sin mejoras» el lector sigue (para no perder el hilo) pero no se suma nada. Si el lector falla, se queda
    // callado el resto de la cancion: el sonido de XP nunca deja de salir.
    internal sealed class RocolaOsRellenoHuecos : IMp3FrameDecompressor
    {
        private readonly IMp3FrameDecompressor dentro;
        private readonly RocolaOsHuecosMp3 lector;
        private readonly bool flotante;
        private readonly int canales;
        private readonly float[] cuadro = new float[1152 * 2];
        private readonly float[] cola = new float[1152 * 2 * 8];
        private int colaIni, colaN;
        private bool roto, cerrado;
        internal bool Pasa;                 // (pruebas) no sumar nada, como «Escuchar sin mejoras»
        internal long Desfases;             // veces que la cola se paso de 4 cuadros (no deberia pasar)
        internal long Tirados;              // veces que se tiro lo que el de XP ya no iba a dar (el primer cuadro, al abrir y tras un salto)
        internal long Sumadas;              // muestras a las que se les sumo algo
        internal readonly int[] PrimerosN = new int[4]; internal int Llamadas;   // (pruebas) lo que dio el de XP en los primeros cuadros
        internal RocolaOsHuecosMp3 Lector { get { return lector; } }
        public WaveFormat OutputFormat { get { return dentro.OutputFormat; } }

        internal RocolaOsRellenoHuecos(IMp3FrameDecompressor d, uint semilla)
        {
            dentro = d;
            lector = new RocolaOsHuecosMp3(semilla);
            WaveFormat f = d.OutputFormat;
            flotante = f.Encoding == WaveFormatEncoding.IeeeFloat;
            canales = Math.Max(1, Math.Min(2, f.Channels));
            Interlocked.Increment(ref RocolaOsHuecos.Sonando);
        }

        public int DecompressFrame(Mp3Frame frame, byte[] dest, int destOffset)
        {
            int n = dentro.DecompressFrame(frame, dest, destOffset);
            if (Llamadas < PrimerosN.Length) PrimerosN[Llamadas] = n; Llamadas++;
            if (roto || frame == null) return n;
            try
            {
                long antes = lector.Rellenos;
                int m = lector.Cuadro(frame.RawData, frame.FrameLength, cuadro, true);
                if (m == 0) { m = frame.SampleCount; Array.Clear(cuadro, 0, Math.Min(cuadro.Length, m * canales)); }
                Mete(Math.Min(cuadro.Length, m * canales));
                Interlocked.Add(ref RocolaOsHuecos.RellenadosSonando, lector.Rellenos - antes);
                int muestras = n / (flotante ? 4 : 2);
                // EL PRIMER CUADRO (al abrir y tras cada salto) libmpg123 no lo da en la primera llamada: medido, con uno de LAME lo da en la
                // segunda junto con el siguiente (9216 bytes), y con uno de shine no lo da nunca (lo descomprime, su solape pasa al siguiente,
                // pero se lo calla). Las dos cosas se ven igual desde aqui: lo que da es lo MAS NUEVO, y lo que quede en la cola mas viejo que
                // eso ya no va a salir: se tira. Comprobado con el doble que anula (RocolaOs.HuecosPrueba.cs) en los dos: -103 dB.
                if (muestras > 0 && colaN > muestras) { int tira = colaN - muestras; colaIni = (colaIni + tira) % cola.Length; colaN = muestras; Tirados++; }
                Suma(dest, destOffset, muestras, Pasa);
            }
            catch (Exception ex) { roto = true; RocolaOs.Falla(RocolaOsHuecos.Rellena, "el relleno de los huecos (se calla en esta cancion)", ex); }
            return n;
        }
        private void Mete(int n)
        {
            if (colaN + n > cola.Length / 2)   // (mas de 4 cuadros esperando: el de XP no esta dando lo de cada cuadro; se tira lo viejo)
            {
                Desfases++;
                int tira = colaN + n - cola.Length / 2; colaIni = (colaIni + tira) % cola.Length; colaN -= tira;
            }
            int p = (colaIni + colaN) % cola.Length;
            for (int i = 0; i < n; i++) { cola[p] = cuadro[i]; if (++p == cola.Length) p = 0; }
            colaN += n;
        }
        private void Suma(byte[] dest, int off, int muestras, bool pasa)
        {
            int k = Math.Min(muestras, colaN);
            for (int i = 0; i < k; i++)
            {
                float v = cola[colaIni]; if (++colaIni == cola.Length) colaIni = 0;
                if (pasa || v == 0f) continue;
                Sumadas++;
                if (flotante)
                {
                    int o = off + 4 * i;
                    float s = BitConverter.ToSingle(dest, o) + v;
                    BitConverter.TryWriteBytes(new Span<byte>(dest, o, 4), s);
                }
                else
                {
                    int o = off + 2 * i;
                    int s = (short)(dest[o] | dest[o + 1] << 8);
                    int a = s + (int)Math.Round(v * 32768f);
                    if (a > 32767) a = 32767; else if (a < -32768) a = -32768;
                    dest[o] = (byte)a; dest[o + 1] = (byte)(a >> 8);
                }
            }
            colaN -= k;
        }
        public void Reset()
        {
            dentro.Reset();
            lector.Reinicia(); colaIni = 0; colaN = 0;
        }
        public void Dispose()
        {
            if (!cerrado) { cerrado = true; Interlocked.Decrement(ref RocolaOsHuecos.Sonando); }
            dentro.Dispose();
        }
    }

    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraHuecos()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsHuecos.Mide,
                Que = "medir los huecos de los MP3 (R1; solo mide: rocola_huecos.txt)",
                DeFabrica = true, Sonido = true,
                Latido = f => f.RocolaOsHuecosLatido(),
                Vivo = (f, sb) => sb.Append("huecos_mide=").Append(!RocolaOsHuecos.Repaso && !RocolaOsHuecos.Listo ? "sin repaso (agudos_mp3 apagado)" : RocolaOsHuecos.Listo ? "listo" : "repasando").Append(' ')
                    .Append(RocolaOsHuecos.Medidas.ToString(CultureInfo.InvariantCulture)).Append(" medidas, ")
                    .Append(RocolaOsHuecos.ConHuecosN.ToString(CultureInfo.InvariantCulture)).Append(" con huecos, ultima ")
                    .Append(RocolaOsHuecos.MsMedida.ToString("0", CultureInfo.InvariantCulture)).Append(" ms\n"),
                ParaAlCerrar = r => RocolaOsHuecos.Para(),
            });
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsHuecos.Rellena,
                Que = "rellenar los huecos de los MP3 viejos (R1; solo en las canciones medidas con huecos)",
                DeFabrica = false,   // (cambia el sonido: hay que oirlo en el bar antes)
                Vivo = (f, sb) => sb.Append("relleno_huecos=encendida abiertas=").Append(Volatile.Read(ref RocolaOsHuecos.Sonando).ToString(CultureInfo.InvariantCulture))
                    .Append(" rellenadas=").Append(Interlocked.Read(ref RocolaOsHuecos.RellenadosSonando).ToString(CultureInfo.InvariantCulture))
                    .Append('\n'),
            });
            RocolaOsOrdenes.Si("--prueba-huecos", RocolaOsHuecosPrueba.Corre);
        }

        // g260 y g261 (AbreMp3, desde el archivo y desde la memoria): el descompresor de la cancion que va a sonar. Con relleno_huecos y una
        // cancion medida con huecos, envuelto; si no, EL MISMO (bit a bit como XP).
        internal static IMp3FrameDecompressor RocolaOsRellenoHuecos(IMp3FrameDecompressor d, string ruta)
        {
            if (d == null || !RocolaOs.Activo || !RocolaOs.Encendida(RocolaOsHuecos.Rellena) || !RocolaOsHuecos.TraeHuecos(ruta)) return d;
            try { return new RocolaOsRellenoHuecos(d, (uint)StringComparer.Ordinal.GetHashCode(ruta) | 1u); }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsHuecos.Rellena, "envolver el descompresor", ex); return d; }
        }

        // EL LATIDO de huecos_mide (como el de letras_mp3): la foto de las rutas de los MP3 al repaso cuando la biblioteca termina de armarse o
        // cambia. (2-12-2026, F2) Solo si sirve (RocolaOsHuecos.Sirve): al encender el mando arranca el repaso, con lo que suena y lo que espera
        // en la cola primero. (F3) La pasada de cada hora la hace el hilo de fondo con la ultima lista; la lista solo se rehace si la biblioteca
        // cambio, y en su turno.
        private bool rocolaOsHuecosArmando, rocolaOsHuecosActivo;
        private int rocolaOsHuecosCuenta = -1;
        private long rocolaOsHuecosFotoMs;
        private List<string> rocolaOsHuecosUltima;
        private int rocolaOsHuecosEnFondo;
        private void RocolaOsHuecosLatido()
        {
            bool sirve = RocolaOsHuecos.Sirve;
            RocolaOsHuecos.Repaso = sirve;
            if (!sirve) { rocolaOsHuecosActivo = false; return; }
            if (libBuilding) { rocolaOsHuecosArmando = true; return; }
            if (Volatile.Read(ref rocolaOsHuecosEnFondo) != 0) return;   // (la 53, Q2) la lista se esta armando de fondo
            long ahora = Environment.TickCount64;
            if (rocolaOsHuecosActivo && !rocolaOsHuecosArmando && searchIndex.Count == rocolaOsHuecosCuenta && rocolaOsHuecosUltima != null)
            {
                if (ahora - rocolaOsHuecosFotoMs >= RocolaOsListasFondo.PasadaCadaMs) { rocolaOsHuecosFotoMs = ahora; RocolaOsHuecos.Repasa(rocolaOsHuecosUltima); }
                return;
            }
            if (!RocolaOs.TomaTurnoDeLista()) return;
            bool arranca = !rocolaOsHuecosActivo;
            rocolaOsHuecosActivo = true; rocolaOsHuecosArmando = false; rocolaOsHuecosCuenta = searchIndex.Count; rocolaOsHuecosFotoMs = ahora;
            List<string> primero = null;
            if (arranca)
            {
                primero = new List<string>(); HashSet<string> vistas = new HashSet<string>(StringComparer.Ordinal);
                PlayItem np = nowPlaying;
                if (np != null && !np.IsVideo && np.Song != null && np.Song.Path != null && np.Song.Path.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) && vistas.Add(np.Song.Path)) primero.Add(np.Song.Path);
                for (int i = 0; i < queue.Count && i < 16; i++)
                {
                    PlayItem it = queue[i];
                    if (it == null || it.IsVideo || it.Song == null || it.Song.Path == null || !it.Song.Path.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase)) continue;
                    if (vistas.Add(it.Song.Path)) primero.Add(it.Song.Path);
                }
            }
            // (la 53, Q2) la pantalla solo toma la foto del indice; la lista de rutas la arma el hilo de fondo
            SearchItem[] foto = searchIndex.ToArray();
            Volatile.Write(ref rocolaOsHuecosEnFondo, 1);
            RocolaOsListasFondo.Encarga("huecos", delegate
            {
                try
                {
                    List<string> l = RocolaOsRutasMp3De(foto);
                    Volatile.Write(ref rocolaOsHuecosUltima, l);
                    RocolaOsHuecos.Repasa(l, primero);
                }
                finally { Volatile.Write(ref rocolaOsHuecosEnFondo, 0); }
            });
        }
    }
}
