// LA MEDIDA NUEVA, EL MP3 AL MAXIMO (decision del dueno del 28-11-2026 sobre el artefacto «El MP3 al maximo»: «Haz todo lo del sonido, de la
// forma que mas me recomiendas»; CADENA_NUEVA_A.md, «El MP3 al maximo»). Lo que la medida de fondo (y la de la cola) LEE DEL MP3, ademas de su
// sonoridad: los cuadros rotos y su sitio exacto (P1), y lo que lleva la ficha de calidad de cada cancion (P2, RocolaOs.MedidaFicha.cs).
//
//   RocolaOsRevisaMp3       cada cuadro que llega al descompresor de la medida (RocolaOsDescompresorRevisa lo envuelve): su cabecera (version,
//                           tasa, modo, enfasis, tasa de bits: para la ficha), su CRC si lo trae (ISO/IEC 11172-3: la cabecera y la informacion
//                           lateral, polinomio 0x8005), que siga al de antes sin basura en medio y que no cambie de version o tasa, y lo que el
//                           lector propio de la capa III (RocolaOsHuecosMp3 con ConLsf: MPEG-1, 2 y 2.5) encuentra imposible (big_values de mas
//                           de 288, las tablas 4 y 14, el bloque prohibido, factores o Huffman que no caben en part2_3_length, mas datos de los
//                           que trae, un deposito que no hay). Un cuadro roto deja su tramo en el sitio EXACTO de lo que sale del descompresor:
//                           sus 1152 (o 576) muestras, mas el granulo de despues (el solape de la IMDCT) y media franja del banco de cada lado.
//   RocolaOsAnalisisMp3     lo que sale del descompresor (antes de nada mas): el pico de cada granulo de 576 muestras (el detector de lo roto que
//                           no se ve en los bits: exp/e1c-e de la investigacion, con DOBLE umbral para no confundir un golpe de verdad: 12 dB
//                           sobre lo normal de la cancion, o 12 sobre sus vecinos y 6 sobre lo normal; y los granulos mudos a media musica), el
//                           espectro medio (el corte real de agudos) y los huecos (casillas de 3 a 16 kHz 20 dB bajo la mediana de sus 9
//                           vecinas: el «falso 320»), el lado frente al centro (el mono metido en estereo), la energia bajo 20 Hz (el retumbe
//                           de un vinilo) y el pre-eco (RocolaOsPreEcoMedidor, la cuenta del repaso viejo copiada: RocolaOs.MedidaPreEco.cs).
//   RocolaOsTapa            AL SONAR (y en la segunda pasada de la medida: lo medido es lo que suena), una pieza FIJA tapa cada tramo roto en lo
//                           que sale del descompresor: repite lo de justo antes con fundidos de 5 ms (si no hay bastante de antes: baja a cero y
//                           vuelve en 3 ms); y en una descarga cortada, 50 ms de fundido hasta el corte. Nada sigue a la musica: los tramos y los
//                           fundidos estan decididos antes de sonar.
//   RocolaOsInfoMp3         lo que dice el archivo sin descomprimir: la etiqueta LAME (codificador, ajuste, paso bajo, ReplayGain y pico, largo y
//                           CRC de la musica), el VBRI de Fraunhofer, el iTunSMPB, el ReplayGain 2 de un TXXX de la ID3v2, si la descarga esta
//                           cortada (el ultimo cuadro no cabe en el archivo) y LA CLAVE DEL CONTENIDO (P11: el largo de la musica y una cuenta de
//                           todos sus bytes, sin las etiquetas: mover el archivo o cambiarle etiquetas o portada no la cambia; un cuadro roto, si).
using System;
using System.Runtime.Intrinsics;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using NAudio.Wave;

namespace Rocola
{
    // ------------------------------------------------------------------ la cabecera de un cuadro de capa III
    internal struct RocolaOsCuadroMp3
    {
        internal int Version;        // 1, 2 o 25
        internal bool Crc;
        internal int KbpsIdx, Kbps, Tasa, TasaIdx9, Modo, ModoExt, Enfasis, Largo, PorCuadro, Lateral;
        internal int Canales { get { return Modo == 3 ? 1 : 2; } }
        // true si en b[i] empieza una cabecera de capa III valida que cabe (su largo, de la cabecera)
        internal static bool Lee(byte[] b, int i, int n, out RocolaOsCuadroMp3 c)
        {
            c = new RocolaOsCuadroMp3();
            if (i < 0 || i + 4 > n || b[i] != 0xFF || (b[i + 1] & 0xE0) != 0xE0) return false;
            int ver = (b[i + 1] >> 3) & 3, capa = (b[i + 1] >> 1) & 3, bri = b[i + 2] >> 4, sri = (b[i + 2] >> 2) & 3;
            if (ver == 1 || capa != 1 || bri == 0 || bri == 15 || sri == 3) return false;
            c.Version = ver == 3 ? 1 : ver == 2 ? 2 : 25;
            c.Crc = (b[i + 1] & 1) == 0;
            c.KbpsIdx = bri;
            c.Kbps = ver == 3 ? RocolaOsHuecosTablas.KbpsMpeg1[bri] : RocolaOsHuecosTablas.KbpsMpeg2[bri];
            c.TasaIdx9 = (ver == 3 ? 0 : ver == 2 ? 3 : 6) + sri;
            c.Tasa = RocolaOsHuecosTablas.Tasa9[c.TasaIdx9];
            c.Modo = b[i + 3] >> 6; c.ModoExt = (b[i + 3] >> 4) & 3; c.Enfasis = b[i + 3] & 3;
            int pad = (b[i + 2] >> 1) & 1;
            c.PorCuadro = ver == 3 ? 1152 : 576;
            c.Largo = (ver == 3 ? 144000 : 72000) * c.Kbps / c.Tasa + pad;
            c.Lateral = ver == 3 ? (c.Modo == 3 ? 17 : 32) : (c.Modo == 3 ? 9 : 17);
            return c.Largo >= 4 + c.Lateral;
        }
    }

    internal static class RocolaOsCrcMp3
    {
        private static readonly ushort[] tMpeg = Tabla(0x8005), tArc = TablaArc();
        private static ushort[] Tabla(int poli)
        {
            ushort[] t = new ushort[256];
            for (int i = 0; i < 256; i++) { int c = i << 8; for (int k = 0; k < 8; k++) c = (c & 0x8000) != 0 ? (c << 1) ^ poli : c << 1; t[i] = (ushort)c; }
            return t;
        }
        private static ushort[] TablaArc()
        {
            ushort[] t = new ushort[256];
            for (int i = 0; i < 256; i++) { int c = i; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? (c >> 1) ^ 0xA001 : c >> 1; t[i] = (ushort)c; }
            return t;
        }
        // EL CRC DEL CUADRO (ISO/IEC 11172-3, 2.4.3.1): CRC-16 con 0x8005, desde 0xFFFF, de los bytes 2 y 3 de la cabecera y la informacion lateral
        internal static int Mpeg(byte[] b, int o, int n, int crc = 0xFFFF)
        {
            for (int i = o; i < o + n; i++) crc = ((crc << 8) ^ tMpeg[((crc >> 8) ^ b[i]) & 0xFF]) & 0xFFFF;
            return crc;
        }
        // EL CRC DE LA ETIQUETA LAME (CRC-16/ARC, como RellenoMp3.Crc16 de XP, por trozos)
        internal static int Arc(byte[] b, int o, int n, int crc = 0)
        {
            for (int i = o; i < o + n; i++) crc = (crc >> 8) ^ tArc[(crc ^ b[i]) & 0xFF];
            return crc & 0xFFFF;
        }
        internal static bool CuadroBien(byte[] b, int largo, RocolaOsCuadroMp3 c)
        {
            if (!c.Crc || largo < 6 + c.Lateral) return true;
            int calc = Mpeg(b, 2, 2);
            calc = Mpeg(b, 6, c.Lateral, calc);
            return calc == ((b[4] << 8) | b[5]);
        }
    }

    // ------------------------------------------------------------------ la revision de cada cuadro (la medida)
    internal sealed class RocolaOsRevisaMp3
    {
        internal const int MediaFranja = 288;          // (la mitad del banco polifasico y el solape: lo que un cuadro roto mancha de cada lado)
        internal readonly RocolaOsHuecosMp3 Lector = new RocolaOsHuecosMp3(1) { ConLsf = true };
        internal long Cuadros, Malos, CrcCon, CrcMal, Basura, Cambios, Imposibles;
        internal readonly long[] PorKbps = new long[16], PorEnfasis = new long[4], PorModo = new long[4];
        internal long ConMs, ConIntensidad;
        internal long Bytes;                           // lo que traen los cuadros revisados (la tasa media)
        internal int Version, Tasa, Canales, PorCuadro;
        private bool primero = true;
        private long finAntes = -1;
        private int sfAntes = -1, chAntes = -1;
        private readonly List<long> tramos = new List<long>();   // de dos en dos: [desde, hasta) en muestras de lo que sale del descompresor
        internal List<long> Tramos { get { return tramos; } }
        private readonly byte[] trabajo = new byte[4096];

        // un cuadro, y cuantas muestras (por canal) habia dado el descompresor DESPUES de recibirlo (lo que da es lo mas nuevo: este cuadro)
        internal void Cuadro(Mp3Frame f, long salidaTras)
        {
            if (f == null || f.RawData == null) return;
            byte[] b = f.RawData; int n = Math.Min(f.FrameLength, b.Length);
            RocolaOsCuadroMp3 c;
            Cuadros++;
            bool malo = false;
            if (!RocolaOsCuadroMp3.Lee(b, 0, n, out c)) { malo = true; Imposibles++; }
            else
            {
                if (primero) { primero = false; Version = c.Version; Tasa = c.Tasa; Canales = c.Canales; PorCuadro = c.PorCuadro; sfAntes = c.TasaIdx9; chAntes = c.Canales; }
                else if (c.TasaIdx9 != sfAntes || c.Canales != chAntes) { malo = true; Cambios++; }
                PorKbps[c.KbpsIdx]++; PorEnfasis[c.Enfasis]++; PorModo[c.Modo]++;
                if (c.Modo == 1) { if ((c.ModoExt & 2) != 0) ConMs++; if ((c.ModoExt & 1) != 0) ConIntensidad++; }
                Bytes += n;
                if (c.Crc) { CrcCon++; if (!RocolaOsCrcMp3.CuadroBien(b, n, c)) { malo = true; CrcMal++; } }
                // (el lector, siempre: su deposito sigue al del descompresor; un cuadro de mas de 4 KB no existe en capa III)
                if (n <= trabajo.Length) { Buffer.BlockCopy(b, 0, trabajo, 0, n); Lector.Cuadro(trabajo, n, null, false); if (Lector.Error != 0) malo = true; }
            }
            // basura entre este cuadro y el de antes: falta un cuadro o esta roto (y lo de despues lee un deposito que no es)
            long ini = f.FileOffset;
            if (finAntes >= 0 && ini > finAntes) { malo = true; Basura++; }
            finAntes = ini + n;
            if (malo)
            {
                Malos++;
                int spf = PorCuadro > 0 ? PorCuadro : 1152;
                long desde = salidaTras > 0 ? salidaTras - spf - MediaFranja : 0;
                // (y el cuadro de despues: su deposito puede venir de los bytes de este)
                long hasta = salidaTras > 0 ? salidaTras + spf + 576 + MediaFranja : 3 * spf + 576 + MediaFranja;
                Anade(Math.Max(0, desde), hasta);
            }
        }
        private void Anade(long a, long z)
        {
            int k = tramos.Count;
            if (k >= 2 && a <= tramos[k - 1]) { if (z > tramos[k - 1]) tramos[k - 1] = z; return; }
            tramos.Add(a); tramos.Add(z);
        }
        internal int KbpsMedio(double segundos) { return segundos > 0.5 ? (int)Math.Round(Bytes * 8.0 / 1000.0 / segundos) : 0; }
        internal bool Vbr
        {
            get
            {
                long mx = 0, tot = 0; foreach (long v in PorKbps) { tot += v; if (v > mx) mx = v; }
                return tot > 10 && mx < tot * 0.97;   // (un CBR con su cuadro de relleno: casi todos con la misma)
            }
        }
    }

    // el descompresor de la medida, envuelto: el mismo sonido; cada cuadro tambien a la revision (lo que el descompresor de verdad recibe)
    internal sealed class RocolaOsDescompresorRevisa : IMp3FrameDecompressor
    {
        private readonly IMp3FrameDecompressor dentro;
        private readonly RocolaOsRevisaMp3 rev;
        private readonly int porMuestra;
        private long salida;
        private bool primero = true;
        internal RocolaOsDescompresorRevisa(IMp3FrameDecompressor d, RocolaOsRevisaMp3 r)
        {
            dentro = d; rev = r;
            WaveFormat f = d.OutputFormat;
            porMuestra = Math.Max(1, f.Channels) * (f.Encoding == WaveFormatEncoding.IeeeFloat ? 4 : Math.Max(1, f.BitsPerSample / 8));
        }
        public WaveFormat OutputFormat { get { return dentro.OutputFormat; } }
        public int DecompressFrame(Mp3Frame frame, byte[] dest, int destOffset)
        {
            int n = dentro.DecompressFrame(frame, dest, destOffset);
            if (n > 0) salida += n / porMuestra;
            if (frame == null) return n;
            if (primero)
            {
                primero = false;
                if (RocolaOsGapless.EsCabecera(frame.RawData, 0, frame.FrameLength)) return n;   // (como el descompresor: la cabecera no es musica)
            }
            try { rev.Cuadro(frame, salida); } catch { }
            return n;
        }
        public void Reset() { dentro.Reset(); }
        public void Dispose() { dentro.Dispose(); }
    }

    // ------------------------------------------------------------------ los marcos del espectro, en memoria nativa (fuera del recolector)
    internal sealed unsafe class RocolaOsMarcos : IDisposable
    {
        private const int PorBloque = 64;                      // (64 x 513 floats: unos 131 KB; malloc devuelve esos trozos al sistema)
        private readonly int ancho;
        private readonly List<IntPtr> bloques = new List<IntPtr>();
        private int n;
        internal static int Vivos;                             // (bloques sin soltar: para las pruebas)
        internal RocolaOsMarcos(int ancho) { this.ancho = ancho; }
        // el lugar del marco siguiente (se escribe entero) y el del marco i
        internal Span<float> Nuevo()
        {
            if (n == bloques.Count * PorBloque)
            {
                bloques.Add((IntPtr)System.Runtime.InteropServices.NativeMemory.Alloc((nuint)(PorBloque * ancho * sizeof(float))));
                System.Threading.Interlocked.Increment(ref Vivos);
            }
            return De(n++);
        }
        internal Span<float> De(int i) { return new Span<float>((float*)bloques[i / PorBloque] + (i % PorBloque) * ancho, ancho); }
        public void Dispose() { Libera(); GC.SuppressFinalize(this); }
        ~RocolaOsMarcos() { Libera(); }                        // (de respaldo, si alguien no suelta)
        private void Libera()
        {
            foreach (IntPtr p in bloques) { System.Runtime.InteropServices.NativeMemory.Free((void*)p); System.Threading.Interlocked.Decrement(ref Vivos); }
            bloques.Clear(); n = 0;
        }
    }

    // ------------------------------------------------------------------ lo que sale del descompresor (la medida, primera pasada)
    internal sealed partial class RocolaOsAnalisisMp3
    {
        internal const int Granulo = 576;
        internal const int FftN = 1024, FftCada = 4096;      // (la cuarta parte de la cancion: el espectro medio y los huecos no necesitan mas)
        internal const double HuecoDb = 20.0, FuerteDb = 70.0, HuecoDesdeHz = 3000.0, HuecoHastaHz = 16000.0;
        internal const double SubHz = 20.0;
        private readonly int tasa, canales;
        // los granulos
        private float[] picos = new float[8192];
        private int nPicos; private float picoAhora; private int enGranulo;
        internal long Muestras;                               // por canal
        // lado y centro, y lo de bajo 20 Hz (del centro): por granulo (para no contar lo roto: Excluye) y el total que queda
        private double eM, eS, eSub, gM, gS, gSub;
        private float[] egM = new float[8192], egS = new float[8192], egSub = new float[8192];
        private readonly double[] sbc = new double[10];
        private double s1a, s2a, s1b, s2b;
        // el espectro
        private readonly double[] acc = new double[FftN / 2 + 1];
        private readonly double[] re = new double[FftN], im = new double[FftN];
        private readonly float[] marco = new float[FftN];
        private static readonly double[] hann = CreaHann();   // (la 65: siempre es la misma; antes se calculaba por cancion)
        private static double[] CreaHann() { double[] h = new double[FftN]; for (int i = 0; i < FftN; i++) h[i] = 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / FftN); return h; }
        private readonly double[] q = new double[FftN / 2 + 1];
        private int enMarco; private long hastaMarco; internal long Marcos, HuecosN, HuecosCand;
        // cada marco del espectro, por si cae sobre algo roto (Excluye): donde empieza, su potencia (float) y sus huecos. La potencia (513 floats
        // por marco) va en memoria nativa (RocolaOsMarcos) y se suelta en Excluye: antes eran ~4,6 MB de objetos vivos por cancion
        private readonly List<long> marcoDesde = new List<long>(1024);
        private RocolaOsMarcos marcoP;
        private readonly List<bool> marcoQuitado = new List<bool>(1024);
        private readonly List<int> marcoH = new List<int>(1024), marcoC = new List<int>(1024);
        private readonly RocolaOsPreEcoMedidor preEco;

        private readonly bool completo = true;
        internal RocolaOsAnalisisMp3(int tasa, int canales, bool completo) : this(tasa, canales) { this.completo = completo; }
        internal RocolaOsAnalisisMp3(int tasa, int canales)
        {
            this.tasa = Math.Max(8000, tasa); this.canales = Math.Max(1, Math.Min(2, canales));
            // paso bajo de Butterworth de 4.o orden a 20 Hz (Q 0,5412 y 1,3066), en doble
            Biquad(SubHz, 0.54119610, sbc, 0); Biquad(SubHz, 1.30656296, sbc, 5);
            preEco = new RocolaOsPreEcoMedidor(this.tasa, this.canales);
        }
        private void Biquad(double f, double q, double[] c, int o)
        {
            double w = 2 * Math.PI * f / tasa, al = Math.Sin(w) / (2 * q), cs = Math.Cos(w), a0 = 1 + al;
            c[o] = (1 - cs) / 2 / a0; c[o + 1] = (1 - cs) / a0; c[o + 2] = (1 - cs) / 2 / a0; c[o + 3] = -2 * cs / a0; c[o + 4] = (1 - al) / a0;
        }
        internal void Procesa(float[] x, int o, int n)
        {
            if (n <= 0) return;
            if (ProcesaJunto(x, o, n)) return;   // (la 67: con el pre-eco en un recorrido, RocolaOs.Medida67.cs)
            if (completo) { try { preEco.Procesa(x, o, n); } catch { } }
            int ch = canales, fin = o + n - (n % ch);
            double[] c = sbc;
            for (int i = o; i < fin; i += ch)
            {
                float l = x[i], r = ch == 2 ? x[i + 1] : l;
                float al = l < 0 ? -l : l, ar = r < 0 ? -r : r;
                if (!(al <= 1e30f)) al = 1e30f; if (!(ar <= 1e30f)) ar = 1e30f;   // (NaN o infinito: lo mas roto)
                float pk = al > ar ? al : ar;
                if (pk > picoAhora) picoAhora = pk;
                double m = 0.5 * ((double)l + r), s = 0.5 * ((double)l - r);
                if (!(m >= -8 && m <= 8)) m = 0; if (!(s >= -8 && s <= 8)) s = 0;
                gM += m * m; gS += s * s;
                double y1 = c[0] * m + s1a; s1a = c[1] * m - c[3] * y1 + s2a; s2a = c[2] * m - c[4] * y1;
                double y2 = c[5] * y1 + s1b; s1b = c[6] * y1 - c[8] * y2 + s2b; s2b = c[7] * y1 - c[9] * y2;
                gSub += y2 * y2;
                if (++enGranulo == Granulo) CierraGranulo();
                if (completo && Muestras >= hastaMarco) { marco[enMarco] = (float)m; if (++enMarco == FftN) { Marco(); enMarco = 0; hastaMarco = Muestras + 1 + FftCada - FftN; } }
                Muestras++;
            }
            if (Math.Abs(s1a) < 1e-30) { s1a = s2a = 0; } if (Math.Abs(s1b) < 1e-30) { s1b = s2b = 0; }
        }
        private void CierraGranulo()
        {
            if (nPicos == picos.Length) { int n2 = picos.Length * 2; Array.Resize(ref picos, n2); Array.Resize(ref egM, n2); Array.Resize(ref egS, n2); Array.Resize(ref egSub, n2); }
            picos[nPicos] = picoAhora; egM[nPicos] = (float)gM; egS[nPicos] = (float)gS; egSub[nPicos] = (float)gSub; nPicos++;
            eM += gM; eS += gS; eSub += gSub;
            picoAhora = 0f; enGranulo = 0; gM = gS = gSub = 0;
        }
        // LO ROTO NO CUENTA (la ficha: el mono, el retumbe, el corte y los huecos): se quitan los granulos y los marcos que tocan los tramos
        internal void Excluye(List<long> tramos)
        {
            if (enGranulo > 0) CierraGranulo();
            if (tramos == null || tramos.Count == 0) { Suelta(); return; }
            for (int t = 0; t + 1 < tramos.Count; t += 2)
            {
                int g0 = (int)Math.Max(0, tramos[t] / Granulo), g1 = (int)Math.Min(nPicos - 1, (tramos[t + 1] - 1) / Granulo);
                for (int g = g0; g <= g1; g++) { eM -= egM[g]; eS -= egS[g]; egM[g] = egS[g] = 0; }
                // (lo de bajo 20 Hz suena todavia 0,4 s despues de un estallido: su paso bajo lo arrastra)
                int g2 = (int)Math.Min(nPicos - 1, g1 + (long)Math.Ceiling(0.4 * tasa / Granulo));
                for (int g = g0; g <= g2; g++) { eSub -= egSub[g]; egSub[g] = 0; }
            }
            if (eM < 0) eM = 0; if (eS < 0) eS = 0; if (eSub < 0) eSub = 0;
            for (int f = 0; f < marcoDesde.Count; f++)
            {
                long a = marcoDesde[f], z = a + FftN;
                bool toca = false;
                for (int t = 0; t + 1 < tramos.Count && !toca; t += 2) if (a < tramos[t + 1] && z > tramos[t]) toca = true;
                if (!toca || marcoQuitado[f] || marcoP == null) continue;
                Span<float> pf = marcoP.De(f);
                for (int k = 0; k < pf.Length; k++) acc[k] = Math.Max(0, acc[k] - pf[k]);
                HuecosN -= marcoH[f]; HuecosCand -= marcoC[f]; Marcos--; marcoQuitado[f] = true;
            }
            GC.KeepAlive(this);
            Suelta();
        }
        // lo guardado para Excluye ya no sirve (se uso, o la medida se corto): se devuelve la memoria
        internal void Suelta()
        {
            if (marcoP != null) { marcoP.Dispose(); marcoP = null; }
            marcoDesde.Clear(); marcoQuitado.Clear(); marcoH.Clear(); marcoC.Clear();
        }
        private void Marco()
        {
            for (int i = 0; i < FftN; i++) { re[i] = marco[i] * hann[i]; im[i] = 0; }
            RocolaOsFft.Hace(re, im, false);
            int nb = FftN / 2;
            double qmx = 0;
            if (marcoP == null) marcoP = new RocolaOsMarcos(nb + 1);
            Span<float> pf = marcoP.Nuevo();
            for (int k = 0; k <= nb; k++)
            {
                double p = re[k] * re[k] + im[k] * im[k];
                acc[k] += p; pf[k] = (float)p;
                double v = p + 1e-24; q[k] = v; if (v > qmx) qmx = v;
            }
            long h0 = HuecosN, c0 = HuecosCand;
            int k0 = (int)Math.Ceiling(HuecoDesdeHz * FftN / tasa), k1 = Math.Min(nb - 5, (int)Math.Floor(HuecoHastaHz * FftN / tasa));
            CuentaHuecos(Math.Max(5, k0), k1, qmx);
            Marcos++;
            marcoDesde.Add(Muestras - FftN + 1); marcoQuitado.Add(false); marcoH.Add((int)(HuecosN - h0)); marcoC.Add((int)(HuecosCand - c0));
            GC.KeepAlive(this);
        }
        // (la 64, medir con menos procesador) LOS HUECOS DE UN MARCO SIN ORDENAR Y SIN LOGARITMOS. La cuenta: con d = 10 log10(potencia), env = la mediana de las
        // nueve casillas de alrededor; es candidata si env > maximo - 70 dB y hueco si d < env - 20 dB. «La mediana de nueve pasa de T» es «cinco o mas pasan de T», y
        // en potencias -70 dB es por 1e-7 y 20 dB por 100. Lo que queda a menos de una parte en mil millones del umbral (casi nunca: el redondeo del logaritmo) se
        // decide con las cuentas de antes, en dB: el resultado es el mismo. (--prueba-medida-menos)
        private const double Orilla = 1e-9;
        private void CuentaHuecos(int desde, int hasta, double qmx)
        {
            double piso = qmx * 1e-7, pisoSi = piso * (1 + Orilla), pisoNo = piso * (1 - Orilla);
            double[] v = q;
            for (int k = desde; k <= hasta; k++)
            {
                double x = v[k], alto = x * (100.0 * (1 + Orilla)), bajo = x * (100.0 * (1 - Orilla));
                int si = 0, no = 0, hsi = 0, hno = 0;
                if (Vector128.IsHardwareAccelerated)
                {
                    ref double r = ref System.Runtime.InteropServices.MemoryMarshal.GetArrayDataReference(v);
                    Vector128<double> a = Vector128.Create(pisoSi), b = Vector128.Create(pisoNo), c = Vector128.Create(alto), d = Vector128.Create(bajo);
                    Vector128<long> na = Vector128<long>.Zero, nbb = na, nc = na, nd = na;
                    for (int j = k - 4; j < k + 4; j += 2)
                    {
                        Vector128<double> w = Vector128.LoadUnsafe(ref r, (nuint)j);
                        na -= Vector128.GreaterThan(w, a).AsInt64(); nbb -= Vector128.GreaterThan(w, b).AsInt64();
                        nc -= Vector128.GreaterThan(w, c).AsInt64(); nd -= Vector128.GreaterThan(w, d).AsInt64();
                    }
                    double u = v[k + 4];
                    si = (int)Vector128.Sum(na) + (u > pisoSi ? 1 : 0); no = (int)Vector128.Sum(nbb) + (u > pisoNo ? 1 : 0);
                    hsi = (int)Vector128.Sum(nc) + (u > alto ? 1 : 0); hno = (int)Vector128.Sum(nd) + (u > bajo ? 1 : 0);
                }
                else
                    for (int j = k - 4; j <= k + 4; j++) { double u = v[j]; if (u > pisoSi) si++; if (u > pisoNo) no++; if (u > alto) hsi++; if (u > bajo) hno++; }
                if (si >= 5 && (hsi >= 5 || hno < 5)) { HuecosCand++; if (hsi >= 5) HuecosN++; continue; }
                if (no < 5) continue;
                CuentaEnDb(k, qmx);   // (en la orilla: las cuentas de antes)
            }
        }
        private void CuentaEnDb(int k, double qmx)
        {
            Span<double> o = stackalloc double[9];
            for (int j = 0; j < 9; j++) o[j] = 10.0 * Math.Log10(q[k - 4 + j]);
            o.Sort();
            double env = o[4];
            if (env <= 10.0 * Math.Log10(qmx) - FuerteDb) return;
            HuecosCand++;
            if (10.0 * Math.Log10(q[k]) < env - HuecoDb) HuecosN++;
        }

        // ---- lo medido ----
        internal double LadoDb { get { return eM > 1e-12 ? 10.0 * Math.Log10(Math.Max(1e-30, eS) / eM) : 0.0; } }
        internal double SubDb { get { return eM > 1e-12 ? 10.0 * Math.Log10(Math.Max(1e-30, eSub) / eM) : -99.0; } }
        internal double EnergiaCentro { get { return Muestras > 0 ? eM / Muestras : 0; } }
        internal int Canales { get { return canales; } }
        internal double HuecosPct { get { return HuecosCand > 200 ? 100.0 * HuecosN / HuecosCand : -1.0; } }
        // el corte real de agudos: la frecuencia mas alta del espectro medio a menos de 30 dB de lo que hay de 2 a 8 kHz (exp/e2)
        internal double CorteHz
        {
            get
            {
                if (Marcos < 4) return 0;
                double ref_ = 0; int n = 0;
                for (int k = 0; k <= FftN / 2; k++) { double f = k * (double)tasa / FftN; if (f > 2000 && f < 8000) { ref_ += acc[k]; n++; } }
                if (n == 0 || ref_ <= 0) return 0;
                ref_ /= n;
                for (int k = FftN / 2; k > 0; k--) if (acc[k] > ref_ * 1e-3) return k * (double)tasa / FftN;
                return 0;
            }
        }
        internal bool PreEco(out float subidaMs)
        {
            int golpes; subidaMs = float.NaN;
            try { return preEco.Resultado(out subidaMs, out golpes) && subidaMs >= RocolaOsPreEcoMedidor.SubidaMinMs; } catch { return false; }
        }
        // EL DETECTOR DE LO ROTO EN LO QUE SALE (exp/e1e): un granulo 12 dB sobre lo normal de la cancion (el percentil 98 de los picos por
        // granulo) y sobre -12 dBFS; o 12 dB sobre lo mas fuerte de sus vecinos (de 3 a 8 granulos de cada lado) y 6 dB sobre lo normal; o
        // mudo (bajo -120 dBFS) con musica alrededor (la mediana de los vecinos sobre -40 dBFS). Y el de cada lado (el solape de la IMDCT).
        // Los tramos, de dos en dos, en muestras de lo que sale del descompresor.
        internal const double Percentil = 0.98;   // «lo normal»: el percentil 98 (con el 99,5 de exp/e1e, tres cuadros rotos en una cancion de 14 s ya eran «lo normal»)
        internal List<long> Tramos(out int granulos)
        {
            granulos = 0;
            if (enGranulo > 0) CierraGranulo();
            List<long> t = new List<long>();
            int g = nPicos;
            if (g < 32) return t;
            float[] s = new float[g]; Array.Copy(picos, s, g); Array.Sort(s);
            double normal = s[Math.Min(g - 1, (int)Math.Floor(Percentil * (g - 1)))];
            bool[] m = new bool[g];
            float[] vec = new float[12];
            for (int k = 0; k < g; k++)
            {
                double p = picos[k];
                int nv = 0; float vmax = 0f;
                for (int j = k - 8; j <= k + 8; j++)
                {
                    if (j < 0 || j >= g || Math.Abs(j - k) < 3) continue;
                    float v = picos[j]; vec[nv++] = v; if (v > vmax) vmax = v;
                }
                if (p > 4 * normal && p > 0.25) m[k] = true;
                else if (nv >= 4 && p > 4 * Math.Max(vmax, 1e-4) && p > 2 * normal) m[k] = true;
                else if (nv >= 4 && p < 1e-6)
                {
                    Array.Sort(vec, 0, nv);
                    double med = nv % 2 == 1 ? vec[nv / 2] : 0.5 * (vec[nv / 2 - 1] + vec[nv / 2]);
                    if (med > 0.01) m[k] = true;
                }
            }
            for (int k = 0; k < g; k++)
            {
                if (!(m[k] || (k > 0 && m[k - 1]) || (k + 1 < g && m[k + 1]))) continue;
                granulos++;
                long a = (long)k * Granulo, z = a + Granulo;
                int c = t.Count;
                if (c >= 2 && a <= t[c - 1]) { t[c - 1] = z; continue; }
                t.Add(a); t.Add(z);
            }
            return t;
        }
    }

    // ------------------------------------------------------------------ LA TAPA: los tramos rotos y el corte, al sonar (fija)
    internal sealed class RocolaOsTapa
    {
        internal const double FundidoSeg = 0.005, CeroSeg = 0.003, CorteSeg = 0.050, RepiteMaxSeg = 0.400;
        private readonly long[] a, z;                 // los tramos (lo que sale del descompresor)
        private readonly long fin;                    // la descarga cortada: el final (-1: no)
        private readonly int ch, F, F0, FC, H;
        private readonly bool[] decidido, repite;
        private readonly float[] hist;                // lo que ya salio (para repetirlo)
        private long pos, histDesde;
        private int k;
        internal long Tapados, Repetidos, ACero;
        internal RocolaOsTapa(List<long> tramos, long finCortada, int tasa, int canales)
        {
            int n = tramos != null ? tramos.Count / 2 : 0;
            a = new long[n]; z = new long[n];
            for (int i = 0; i < n; i++) { a[i] = tramos[2 * i]; z[i] = tramos[2 * i + 1]; }
            fin = finCortada;
            ch = Math.Max(1, canales);
            F = Math.Max(1, (int)Math.Round(FundidoSeg * tasa)); F0 = Math.Max(1, (int)Math.Round(CeroSeg * tasa)); FC = Math.Max(1, (int)Math.Round(CorteSeg * tasa));
            H = (int)Math.Round(RepiteMaxSeg * tasa) + 4 * F + 8;
            hist = new float[H * ch];
            decidido = new bool[n]; repite = new bool[n];
        }
        internal bool Nada { get { return a.Length == 0 && fin < 0; } }
        internal int Tramos { get { return a.Length; } }
        internal bool ConCorte { get { return fin >= 0; } }
        // tras un salto: la posicion nueva, sin lo de antes
        internal void Salta(long nueva)
        {
            pos = Math.Max(0, nueva); histDesde = pos; k = 0;
            for (int i = 0; i < decidido.Length; i++) decidido[i] = false;
        }
        private static float Limpia(float v) { return v >= -8f && v <= 8f ? v : 0f; }
        // muestras entrelazadas (n: cuantas, de todos los canales)
        internal void Aplica(float[] x, int o, int n)
        {
            int cuadros = n / ch;
            for (int f = 0; f < cuadros; f++, pos++)
            {
                int i = o + f * ch;
                while (k < a.Length && pos >= z[k] + F) k++;
                bool tapa = false; double w = 1.0; bool rep = false; long L = 0;
                if (k < a.Length && pos >= a[k] - F)
                {
                    if (!decidido[k])
                    {
                        decidido[k] = true;
                        long largo = (z[k] - a[k]) + 2L * F;
                        repite[k] = pos <= a[k] - F && largo + F <= H - 2 && pos - largo - F >= histDesde;
                    }
                    rep = repite[k];
                    int ff = rep ? F : F0;
                    if (pos >= a[k] - ff && pos < z[k] + ff)
                    {
                        tapa = true;
                        if (pos < a[k]) w = 0.5 * (1.0 + Math.Cos(Math.PI * (pos - (a[k] - ff)) / ff));
                        else if (pos < z[k]) w = 0.0;
                        else w = 0.5 * (1.0 - Math.Cos(Math.PI * (pos - z[k]) / ff));
                        L = (z[k] - a[k]) + 2L * F;
                    }
                }
                if (tapa)
                {
                    if (pos >= a[k] && pos < z[k]) { Tapados++; if (rep) Repetidos++; else ACero++; }
                    for (int c = 0; c < ch; c++)
                    {
                        float orig = w > 0 ? Limpia(x[i + c]) : 0f;
                        float otra = rep ? hist[(int)((pos - L) % H) * ch + c] : 0f;
                        x[i + c] = (float)(w * orig + (1.0 - w) * otra);
                    }
                }
                if (fin >= 0)
                {
                    if (pos >= fin) for (int c = 0; c < ch; c++) x[i + c] = 0f;
                    else if (pos >= fin - FC) { double g = 0.5 * (1.0 + Math.Cos(Math.PI * (pos - (fin - FC)) / FC)); for (int c = 0; c < ch; c++) x[i + c] = (float)(x[i + c] * g); }
                }
                int h = (int)(pos % H) * ch;
                for (int c = 0; c < ch; c++) hist[h + c] = tapa ? x[i + c] : Limpia(x[i + c]);
            }
        }
    }

    // ------------------------------------------------------------------ lo que dice el archivo (sin descomprimir)
    internal sealed class RocolaOsInfoMp3
    {
        internal bool EsMp3;
        internal long Largo, Audio, FinAudio;          // el archivo, donde empieza el primer cuadro y donde acaban los cuadros (sin ID3v1 ni APE)
        internal RocolaOsCuadroMp3 Primero;
        internal int Enfasis;                          // el del primer cuadro de musica
        internal string Marca;                         // la de sin huecos: LAME, iTunSMPB, VBRI (null: ninguna)
        internal bool Xing, Vbri, Lame;
        internal string Codificador = "";              // «LAME3.100», «Lavc58.91»... (de la etiqueta LAME; «FhG (VBRI)», «Xing», «iTunes»)
        internal string Ajuste = "";                   // «CBR 192», «V2», «ABR 160»... (de la etiqueta LAME)
        internal int PasoBajoHz;                       // el paso bajo que dice la etiqueta LAME (0: no lo dice)
        internal long CuadrosDice = -1;                // los cuadros que dice la cabecera Xing/Info/VBRI
        internal double RadioRgDb = double.NaN, PicoLame = double.NaN;   // el ReplayGain de pista y el pico de la etiqueta LAME
        internal long LargoMusica; internal int CrcMusica = -1; internal long TagInicio = -1; internal int TagLargo;   // para el CRC de la musica
        internal double Rg2Db = double.NaN, Rg2Pico = double.NaN;        // el ReplayGain de un TXXX REPLAYGAIN_TRACK_GAIN/PEAK de la ID3v2
        internal bool Cortada;                         // el ultimo cuadro no cabe en el archivo (o faltan cuadros de los que dice la etiqueta)
        internal string Clave;                         // la del contenido (P11)

        // lo del principio (la etiqueta ID3v2, el primer cuadro y su cabecera): para armar una cancion sin medir (el enfasis, el ReplayGain)
        internal static RocolaOsInfoMp3 LeeCabeza(string ruta) { return Lee(ruta, false); }
        internal static int EnfasisDe(string ruta) { RocolaOsInfoMp3 i = LeeCabeza(ruta); return i.EsMp3 ? i.Enfasis : 0; }
        // todo (tambien el final: la descarga cortada y la clave del contenido): la medida
        internal static RocolaOsInfoMp3 Lee(string ruta) { return Lee(ruta, true); }
        // (la 55, SONIDO8) lo que Reubica acaba de leer de una cancion NUEVA lo usa enseguida RocolaOsMideCancion (antes se leia el archivo otra vez, entero, para la misma clave): se
        // recuerda unos minutos, con el sello del archivo (si cambia, no vale), y quien lo toma se lo lleva (nadie mas lo comparte: RevisaCrcMusica lo modifica)
        private sealed class Recordada { internal string Ruta; internal long L, C, E, Tick; internal RocolaOsInfoMp3 Info; }
        private static readonly List<Recordada> recordadas = new List<Recordada>();
        internal static void Recuerda(string ruta, long l, long c, long e, RocolaOsInfoMp3 info)
        {
            if (ruta == null || info == null || !info.EsMp3) return;
            long ahora = Environment.TickCount64;
            lock (recordadas)
            {
                recordadas.RemoveAll(x => ahora - x.Tick > 600000 || string.Equals(x.Ruta, ruta, StringComparison.Ordinal));
                if (recordadas.Count >= 16) recordadas.RemoveAt(0);
                recordadas.Add(new Recordada { Ruta = ruta, L = l, C = c, E = e, Tick = ahora, Info = info });
            }
        }
        internal static RocolaOsInfoMp3 TomaRecordada(string ruta, long l, long c, long e)
        {
            long ahora = Environment.TickCount64;
            lock (recordadas)
            {
                for (int i = 0; i < recordadas.Count; i++)
                {
                    Recordada x = recordadas[i];
                    if (!string.Equals(x.Ruta, ruta, StringComparison.Ordinal)) continue;
                    recordadas.RemoveAt(i);
                    return ahora - x.Tick <= 600000 && x.L == l && x.C == c && x.E == e ? x.Info : null;
                }
            }
            return null;
        }
        private static RocolaOsInfoMp3 Lee(string ruta, bool cola)
        {
            RocolaOsInfoMp3 r = new RocolaOsInfoMp3();
            byte[] id3 = null;   // (la 55, SONIDO8) de un ArrayPool (hasta 512 KB: con portada dentro caia en el monton grande en cada llamada); se devuelve al final
            try
            {
                using (FileStream fs = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 16384))
                {
                    r.Largo = fs.Length;
                    byte[] h = new byte[10]; long ini = 0;
                    if (Lee(fs, 0, h, 10) == 10 && h[0] == 'I' && h[1] == 'D' && h[2] == '3')
                    {
                        int tam = (h[6] & 0x7F) << 21 | (h[7] & 0x7F) << 14 | (h[8] & 0x7F) << 7 | (h[9] & 0x7F);
                        ini = RocolaOsId3Largo.Inicio(fs, 10, 10 + tam + ((h[5] & 0x10) != 0 ? 10 : 0));
                        if (tam > 0 && tam <= 512 * 1024)
                        {
                            id3 = System.Buffers.ArrayPool<byte>.Shared.Rent(10 + tam); Array.Copy(h, id3, 10);
                            int leidos = Lee(fs, 10, id3, 10, tam);
                            if (leidos < tam) Array.Clear(id3, 10 + leidos, tam - leidos);   // (un archivo cortado: ceros, como con el arreglo nuevo de antes)
                        }
                    }
                    // el primer cuadro (confirmado por el siguiente)
                    byte[] d = new byte[16384];
                    int n = Lee(fs, ini, d, 0, d.Length);
                    int i0 = -1; RocolaOsCuadroMp3 c = new RocolaOsCuadroMp3();
                    for (int i = 0; i + 4 <= n && i < 8192; i++)
                    {
                        RocolaOsCuadroMp3 c2;
                        if (!RocolaOsCuadroMp3.Lee(d, i, n, out c)) continue;
                        if (i + c.Largo + 4 <= n && (!RocolaOsCuadroMp3.Lee(d, i + c.Largo, n, out c2) || c2.TasaIdx9 != c.TasaIdx9)) continue;
                        i0 = i; break;
                    }
                    if (i0 < 0) return r;
                    r.EsMp3 = true; r.Audio = ini + i0; r.Primero = c; r.Enfasis = c.Enfasis;
                    LeeCabecera(r, d, i0, n);
                    RocolaOsMarcaGapless mg;
                    if (RocolaOsGapless.Lee(id3, d, n, out mg)) r.Marca = mg.Marca;
                    if (id3 != null) LeeTxxx(r, id3);
                    if (!cola) return r;
                    // el final de los cuadros: sin ID3v1 («TAG», 128) ni APEv2 (su pie «APETAGEX» de 32 con su largo)
                    long fin = r.Largo;
                    byte[] t = new byte[160];
                    if (fin - 128 > r.Audio && Lee(fs, fin - 128, t, 0, 3) == 3 && t[0] == 'T' && t[1] == 'A' && t[2] == 'G') fin -= 128;
                    if (fin - 32 > r.Audio && Lee(fs, fin - 32, t, 0, 32) == 32 && Encoding.ASCII.GetString(t, 0, 8) == "APETAGEX")
                    {
                        long ape = t[12] | (long)t[13] << 8 | (long)t[14] << 16 | (long)t[15] << 24;
                        bool conCabecera = (t[23] & 0x80) != 0;
                        if (ape > 0 && ape < fin - r.Audio) fin -= ape + (conCabecera ? 32 : 0);
                    }
                    r.FinAudio = fin;
                    r.Cortada = EstaCortada(fs, r, c);
                    r.Clave = ClaveDe(fs, r);
                }
            }
            catch { }
            finally { if (id3 != null) System.Buffers.ArrayPool<byte>.Shared.Return(id3); }
            return r;
        }
        private static int Lee(Stream s, long donde, byte[] b, int n) { return Lee(s, donde, b, 0, n); }
        private static int Lee(Stream s, long donde, byte[] b, int o, int n)
        {
            if (donde < 0) return 0;
            s.Position = donde;
            int hecho = 0;
            while (hecho < n) { int k = s.Read(b, o + hecho, n - hecho); if (k <= 0) break; hecho += k; }
            return hecho;
        }
        private static bool Es(byte[] b, int o, string s) { if (o < 0 || o + s.Length > b.Length) return false; for (int k = 0; k < s.Length; k++) if (b[o + k] != s[k]) return false; return true; }
        private static int Be32(byte[] d, int p) { return (d[p] << 24) | (d[p + 1] << 16) | (d[p + 2] << 8) | d[p + 3]; }
        // la cabecera Xing/Info (con la etiqueta LAME) o VBRI del primer cuadro
        private static void LeeCabecera(RocolaOsInfoMp3 r, byte[] d, int i, int n)
        {
            RocolaOsCuadroMp3 c = r.Primero;
            int x = i + 4 + (c.Crc ? 2 : 0) + c.Lateral;
            if (!(Es(d, x, "Xing") || Es(d, x, "Info"))) x = i + 4 + c.Lateral;
            if (x + 8 <= n && (Es(d, x, "Xing") || Es(d, x, "Info")))
            {
                r.Xing = true;
                int flags = Be32(d, x + 4), p = x + 8;
                if ((flags & 1) != 0 && p + 4 <= n) { r.CuadrosDice = (uint)Be32(d, p); p += 4; }
                if ((flags & 2) != 0) p += 4;
                if ((flags & 4) != 0) p += 100;
                if ((flags & 8) != 0) p += 4;
                r.Codificador = "Xing";
                if (p + 36 <= n && (Es(d, p, "LAME") || Es(d, p, "Lavc") || Es(d, p, "Lavf") || Es(d, p, "GOGO") || Es(d, p, "L3.9")))
                {
                    string nom = Encoding.ASCII.GetString(d, p, 9).TrimEnd('\0', ' ');
                    StringBuilder sb = new StringBuilder(); foreach (char ch in nom) if (ch >= 32 && ch < 127) sb.Append(ch);
                    r.Codificador = sb.ToString();
                    int metodo = d[p + 9] & 0x0F, abr = d[p + 20];
                    r.PasoBajoHz = d[p + 10] * 100;
                    double pico = (uint)Be32(d, p + 11) / 8388608.0;   // (LAME 3.9x: 9.23 en punto fijo; 1,0 = el maximo)
                    if (pico > 0 && pico < 100) r.PicoLame = pico;
                    int rg = (d[p + 15] << 8) | d[p + 16];
                    if ((rg >> 13) == 1 && (rg & 0x1FF) != 0) r.RadioRgDb = ((rg >> 9) & 1) != 0 ? -(rg & 0x1FF) / 10.0 : (rg & 0x1FF) / 10.0;
                    int preset = ((d[p + 26] & 0x07) << 8) | d[p + 27];
                    r.Ajuste = AjusteDe(metodo, abr, preset, c.Kbps);
                    r.LargoMusica = (uint)Be32(d, p + 28);
                    r.CrcMusica = (d[p + 32] << 8) | d[p + 33];
                    r.TagInicio = r.Audio; r.TagLargo = c.Largo;
                    r.Lame = Es(d, p, "LAME") || Es(d, p, "Lavc") || Es(d, p, "Lavf");
                }
                return;
            }
            int v = i + 4 + 32;
            if (v + 18 <= n && Es(d, v, "VBRI"))
            {
                r.Vbri = true; r.Codificador = "FhG (VBRI)";
                long cu = (uint)Be32(d, v + 14); if (cu > 0) r.CuadrosDice = cu;
            }
        }
        private static string AjusteDe(int metodo, int abr, int preset, int kbps)
        {
            string p = "";
            if (preset >= 410 && preset <= 500 && preset % 10 == 0) p = "V" + ((500 - preset) / 10).ToString(CultureInfo.InvariantCulture);
            else if (preset == 1001) p = "--preset standard"; else if (preset == 1002) p = "--preset extreme"; else if (preset == 1003) p = "--preset insane";
            else if (preset == 1006) p = "--preset medium";
            switch (metodo)
            {
                case 1: case 8: return "CBR " + (abr > 0 && abr < 255 ? abr : kbps).ToString(CultureInfo.InvariantCulture) + (p.Length > 0 ? " " + p : "");
                case 2: case 9: return "ABR " + (abr > 0 ? abr.ToString(CultureInfo.InvariantCulture) : "?");
                case 3: case 4: case 5: case 6: return p.Length > 0 ? p : "VBR";
                default: return p;
            }
        }
        // EL REPLAYGAIN 2 DE UN TXXX (ID3v2.3/2.4): REPLAYGAIN_TRACK_GAIN «-7.23 dB» y REPLAYGAIN_TRACK_PEAK «0.988»
        private static void LeeTxxx(RocolaOsInfoMp3 r, byte[] t)
        {
            try
            {
                int v = t[3]; if (v < 3) return;
                int fin = Math.Min(t.Length, 10 + ((t[6] & 0x7F) << 21 | (t[7] & 0x7F) << 14 | (t[8] & 0x7F) << 7 | (t[9] & 0x7F)));
                int p = 10;
                if ((t[5] & 0x40) != 0) p += v == 4 ? ((t[p] & 0x7F) << 21 | (t[p + 1] & 0x7F) << 14 | (t[p + 2] & 0x7F) << 7 | (t[p + 3] & 0x7F)) : (Be32(t, p) + 4);
                while (p + 10 <= fin)
                {
                    if (t[p] == 0) break;
                    string id = Encoding.ASCII.GetString(t, p, 4);
                    int tam = v == 4 ? ((t[p + 4] & 0x7F) << 21 | (t[p + 5] & 0x7F) << 14 | (t[p + 6] & 0x7F) << 7 | (t[p + 7] & 0x7F)) : Be32(t, p + 4);
                    int datos = p + 10;
                    if (tam <= 0 || datos + tam > fin) break;
                    if (id == "TXXX" && tam > 2)
                    {
                        int enc = t[datos];
                        string todo = Texto(t, datos + 1, tam - 1, enc);
                        int cero = todo.IndexOf('\0');
                        if (cero > 0)
                        {
                            string desc = todo.Substring(0, cero).Trim().ToUpperInvariant(), val = todo.Substring(cero + 1).Trim('\0', ' ');
                            double num;
                            string limpio = val.Replace("dB", "").Replace("DB", "").Replace("db", "").Trim().Replace(',', '.');
                            if (double.TryParse(limpio, NumberStyles.Float, CultureInfo.InvariantCulture, out num))
                            {
                                if (desc == "REPLAYGAIN_TRACK_GAIN" && num > -60 && num < 60) r.Rg2Db = num;
                                else if (desc == "REPLAYGAIN_TRACK_PEAK" && num > 0 && num < 100) r.Rg2Pico = num;
                            }
                        }
                    }
                    p = datos + tam;
                }
            }
            catch { }
        }
        private static string Texto(byte[] t, int p, int n, int enc)
        {
            if (n <= 0) return "";
            if (enc == 0) return Encoding.Latin1.GetString(t, p, n);
            if (enc == 3) return Encoding.UTF8.GetString(t, p, n);
            if (enc == 2) return Encoding.BigEndianUnicode.GetString(t, p, n & ~1);
            if (n >= 2 && t[p] == 0xFE && t[p + 1] == 0xFF) return Encoding.BigEndianUnicode.GetString(t, p + 2, (n - 2) & ~1);
            if (n >= 2 && t[p] == 0xFF && t[p + 1] == 0xFE) return Encoding.Unicode.GetString(t, p + 2, (n - 2) & ~1);
            return Encoding.Unicode.GetString(t, p, n & ~1);
        }
        // LA DESCARGA CORTADA: desde un cuadro confirmado cerca del final, cuadro tras cuadro hasta el final de la musica; si el ultimo no cabe,
        // esta cortada. Y si la etiqueta dice mas cuadros de los que caben en el archivo (con tres de margen), tambien.
        private static bool EstaCortada(FileStream fs, RocolaOsInfoMp3 r, RocolaOsCuadroMp3 c0)
        {
            long fin = r.FinAudio;
            int lee = (int)Math.Min(65536, fin - r.Audio);
            if (lee < 64) return false;
            byte[] b = System.Buffers.ArrayPool<byte>.Shared.Rent(lee);   // (rendimiento, 23-12-2026) prestado, como id3: tres de 64 KB nuevos por cancion hacian una limpieza de memoria cada pocas canciones
            try { return EstaCortada(fs, r, c0, b, lee, fin); } finally { System.Buffers.ArrayPool<byte>.Shared.Return(b); }
        }
        private static bool EstaCortada(FileStream fs, RocolaOsInfoMp3 r, RocolaOsCuadroMp3 c0, byte[] b, int lee, long fin)
        {
            long desde = fin - lee;
            if (Lee(fs, desde, b, 0, lee) != lee) return false;
            int i = 0; RocolaOsCuadroMp3 c, c2;
            for (; i + 4 <= lee; i++)
            {
                if (!RocolaOsCuadroMp3.Lee(b, i, lee, out c) || c.TasaIdx9 != c0.TasaIdx9) continue;
                if (i + c.Largo + 4 <= lee && RocolaOsCuadroMp3.Lee(b, i + c.Largo, lee, out c2) && c2.TasaIdx9 == c0.TasaIdx9) break;
            }
            if (i + 4 > lee) return false;
            while (i + 4 <= lee && RocolaOsCuadroMp3.Lee(b, i, lee, out c) && c.TasaIdx9 == c0.TasaIdx9)
            {
                if (i + c.Largo > lee) return true;   // el ultimo cuadro no cabe: se corto la descarga
                i += c.Largo;
            }
            if (r.CuadrosDice > 0 && r.Primero.Largo > 0)
            {
                // (la cuenta: lo que cabe en el archivo, con la tasa del primero si es CBR; en VBR la etiqueta LAME dice el largo de la musica)
                if (r.LargoMusica > 0 && r.TagInicio >= 0 && r.TagInicio + r.LargoMusica > fin + 2L * r.Primero.Largo) return true;
            }
            return false;
        }
        // LA CLAVE DEL CONTENIDO (P11): el largo de la musica y una cuenta de 64 bits de TODOS sus bytes (de 8 en 8: multiplicar, rotar y mezclar),
        // despues de la cabecera Xing/Info/VBRI (que algunos programas reescriben) y sin las etiquetas del principio ni del final. Leer el archivo
        // entero (unos 5 MB) cuesta lo que medir un segundo de el; un cuadro que se rompe a la mitad cambia la clave.
        private static string ClaveDe(FileStream fs, RocolaOsInfoMp3 r)
        {
            long desde = r.Audio + ((r.Xing || r.Vbri) ? r.Primero.Largo : 0), hasta = r.FinAudio;
            if (hasta - desde < 4096) return null;
            ulong h = 0x9E3779B97F4A7C15UL ^ (ulong)(hasta - desde);
            byte[] b = System.Buffers.ArrayPool<byte>.Shared.Rent(65536);
            try
            {
                fs.Position = desde;
                long falta = hasta - desde;
                while (falta > 0)
                {
                    int k = 0, quiere = (int)Math.Min(65536, falta);   // (de 64 KB justos: Mezcla cuenta los bytes sueltos del final de cada trozo)
                    while (k < quiere) { int q = fs.Read(b, k, quiere - k); if (q <= 0) return null; k += q; }
                    h = Mezcla(h, b, k);
                    falta -= k;
                }
            }
            finally { System.Buffers.ArrayPool<byte>.Shared.Return(b); }
            h ^= h >> 33; h *= 0xFF51AFD7ED558CCDUL; h ^= h >> 33;
            return h.ToString("x16", CultureInfo.InvariantCulture);
        }
        private static ulong Mezcla(ulong h, byte[] b, int n)
        {
            ReadOnlySpan<ulong> w = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, ulong>(new ReadOnlySpan<byte>(b, 0, n & ~7));
            for (int i = 0; i < w.Length; i++) { h ^= w[i]; h *= 0x9E3779B97F4A7C15UL; h = (h << 31) | (h >> 33); }
            for (int i = n & ~7; i < n; i++) { h ^= b[i]; h *= 0x100000001B3UL; }
            return h;
        }

        // EL CRC DE LA MUSICA de la etiqueta LAME (lo que el codificador escribio): 1 cuadra, 0 no cuadra (el archivo cambio o se rompio), -1 sin etiqueta
        internal int RevisaCrcMusica(string ruta)
        {
            if (!Lame || CrcMusica < 0 || TagInicio < 0 || LargoMusica <= TagLargo) return -1;
            try
            {
                using (FileStream fs = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 65536))
                {
                    long desde = TagInicio + TagLargo, hasta = TagInicio + LargoMusica;
                    if (hasta > fs.Length) return 0;
                    byte[] b = new byte[65536]; int crc = 0;
                    fs.Position = desde;
                    long falta = hasta - desde;
                    while (falta > 0)
                    {
                        int k = fs.Read(b, 0, (int)Math.Min(b.Length, falta));
                        if (k <= 0) return 0;
                        crc = RocolaOsCrcMp3.Arc(b, 0, k, crc); falta -= k;
                    }
                    return crc == CrcMusica ? 1 : 0;
                }
            }
            catch { return -1; }
        }
    }
}
