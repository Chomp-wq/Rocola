// LAS PIEZAS DE LA CADENA NUEVA NORMAL (A) Y DEL MARCO COMUN (CADENA_NUEVA.md §2; el contrato: RocolaOs.CadenaNuevaPieza.cs). Todas son
// IRocolaOsPieza: float, dos canales, sin retardo, con parametros fijos decididos antes de sonar; nada sigue a la musica. Van dentro de Form1
// por lo que necesitan de ella (el pulso de las estrellas, las memorias del ecualizador del dueno, el modo noche).
//   RocolaOsPiezaEntrada        la primera: el pulso visual (ReportAudioBlock, lo que hacia LevelTap con lo crudo) y, si la cancion no esta medida,
//                          lo crudo para los arreglos de la proxima (RocolaOsCrudo). No toca la muestra.
//   RocolaOsArreglosFijos  la continua de cada canal (se resta), el canal invertido (se voltea) y el canal mudo (se le copia el otro): FIJOS,
//                          decididos por la medida. Sin arreglos no toca la muestra. (El zumbido va antes: QuitaZumbido de XP.)
//   RocolaOsTonoParejo     tono_parejo (apagado): la correccion fija de la cancion con 8 filtros que, juntos, dan EXACTAMENTE la curva pedida
//                          en el centro de cada banda (se resuelve el solape: TonoParejoGanancias), suave y de +-3 dB como mucho.
//   RocolaOsGravesCentro   los graves al centro por debajo de 120 Hz: el lado (L-R)/2 pierde su grave con un paso bajo FIR de fase lineal (seno
//                          cardinal con Kaiser, -6 dB en el corte, 60 dB de rechazo: el mismo de GraveMono), por FFT y leyendo por delante. Sin
//                          lo dinamico de GraveMono (ni S3, ni estrecho, ni la vuelta del canal al reves: ese ya lo voltea el arreglo fijo).
//                          Un estereo con los dos canales iguales sale tal cual, bit a bit.
//   RocolaOsMedidorVivo    lo que no se midio antes (Spotify, o una que entro a la cola sin tiempo): se mide mientras suena (RocolaOsMedidor),
//                          sin tocar la muestra; si suena entera, se guarda para la siguiente vez.
//   RocolaOsEqDuenoPieza   el ecualizador del dueno (sus 10 bandas, la memoria normal en la A y la del billar en la B), SIN su preganancia: la
//                          cuenta la ganancia de la cancion. En vivo como el de hoy (rampa de 12 dB en 50 ms), «Sin ecualizador» incluido.
//   RocolaOsGananciaPieza  LA GANANCIA de la cancion (fija toda la cancion) por el factor del modo noche (el reloj: su rampa de una hora, como
//                          hoy, alisada 20 ms). Unica ganancia de la cadena.
// Detras, el corte del grave de noche (GraveMono.DeNoche), los graves de noche (SalaLocal con todo lo demas apagado) y el fundido de XP.
using System;
using System.Threading;
using NAudio.Wave;

namespace Rocola
{
    public partial class Form1
    {
        // ------------------------------------------------------------------ la entrada: el pulso y lo crudo
        private sealed class RocolaOsPiezaEntrada : IRocolaOsPieza
        {
            private readonly ISampleProvider src;
            private readonly Form1 owner;
            private readonly long publicacion;
            private readonly int tasa;
            internal RocolaOsCrudo Crudo;   // null: no se mide (ya esta medida)
            internal RocolaOsTonoAcum Tono;   // (55, TEA) la tecnica 25: el tono de la cancion mientras se mide (null: nada)
            internal RocolaOsPiezaEntrada(ISampleProvider s, Form1 o, bool midiendo)
            {
                src = s; owner = o; tasa = s.WaveFormat.SampleRate;
                publicacion = o != null ? o.publicacionAudio : 0;
                if (midiendo) Crudo = new RocolaOsCrudo(tasa);
            }
            public WaveFormat WaveFormat { get { return src.WaveFormat; } }
            System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // NAudio 3 (Puente.cs)   // (30-11-2026, rendimiento) el delegado guardado en un campo: sin reservar uno por lectura
            public int Read(float[] buffer, int offset, int count)
            {
                int n = src.Read(buffer, offset, count);
                if (n <= 0) return n;
                // la red de seguridad de XP (LevelTap): un archivo roto que da NaN o 1e30 no pasa (a cero)
                for (int i = offset; i < offset + n; i++) { float x = buffer[i]; if (!(x >= -8f && x <= 8f)) buffer[i] = 0f; }
                RocolaOsCrudo c = Crudo; if (c != null) c.Procesa(buffer, offset, n);
                RocolaOsTonoAcum ta = Tono; if (ta != null) ta.Procesa(buffer, offset, n);   // (55, TEA)
                Form1 o = owner;
                if (o != null)
                    lock (o.audioDatosLock)
                    {
                        if (publicacion == o.publicacionAudio) o.ReportAudioBlock(buffer, offset, n, tasa, 2);
                    }
                return n;
            }
            public void Sigue(IRocolaOsPieza anterior) { }
        }

        // ------------------------------------------------------------------ los arreglos fijos
        private sealed class RocolaOsArreglosFijos : IRocolaOsPieza
        {
            private readonly ISampleProvider src;
            private readonly float dl, dr;
            private readonly bool inv;
            private readonly int mudo;
            private readonly bool nada;
            internal RocolaOsArreglosFijos(ISampleProvider s, RocolaOsReceta r)
            {
                src = s; dl = r.ContinuaL; dr = r.ContinuaR; inv = r.Invertido; mudo = r.CanalMudo;
                nada = dl == 0f && dr == 0f && !inv && mudo < 0;
            }
            internal bool Nada { get { return nada; } }
            public WaveFormat WaveFormat { get { return src.WaveFormat; } }
            System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // NAudio 3 (Puente.cs)   // (30-11-2026, rendimiento) el delegado guardado en un campo: sin reservar uno por lectura
            public int Read(float[] buffer, int offset, int count)
            {
                int n = src.Read(buffer, offset, count);
                if (n <= 0 || nada) return n;
                int fin = offset + (n & ~1);   // (cuadros enteros: lo que pide la cadena es par)
                for (int i = offset; i < fin; i += 2)
                {
                    float l = buffer[i] - dl, r = buffer[i + 1] - dr;
                    if (inv) r = -r;
                    if (mudo == 0) l = r; else if (mudo == 1) r = l;
                    buffer[i] = l; buffer[i + 1] = r;
                }
                return n;
            }
            public void Sigue(IRocolaOsPieza anterior) { }
        }

        // ------------------------------------------------------------------ biquads fijos (tono parejo) y del dueno
        // Un biquad normalizado (b0 b1 b2 a1 a2) en doble: |H| en dB a la frecuencia 'hz'
        internal static double RocolaOsBiquadDb(double[] c, int o, double hz, int tasa) { return EcualizadorDueno.MagDb(c, o, 2.0 * Math.PI * hz / tasa); }
        // una campana RBJ (Q 1,41: una octava) o un estante en los extremos, como el ecualizador del dueno
        internal static void RocolaOsCampana(double hz, double db, double q, int tasa, double[] c, int o)
        {
            double A = Math.Pow(10.0, db / 40.0), w0 = 2.0 * Math.PI * hz / tasa, al = Math.Sin(w0) / (2.0 * q), cs = Math.Cos(w0);
            double a0 = 1.0 + al / A;
            c[o] = (1.0 + al * A) / a0; c[o + 1] = -2.0 * cs / a0; c[o + 2] = (1.0 - al * A) / a0; c[o + 3] = -2.0 * cs / a0; c[o + 4] = (1.0 - al / A) / a0;
        }

        // TONO PAREJO: LAS GANANCIAS DE LOS 8 FILTROS PARA QUE, JUNTOS, DEN LA CURVA PEDIDA. Las campanas de hoy (Q 1,1) se solapan: con +3 dB en dos
        // bandas vecinas, entre ellas sube mas de 3 y en cada centro tambien (la vecina suma). Aqui se resuelve: se empieza con lo pedido y se
        // corrige con lo que de verdad sale en cada centro (unas vueltas: la respuesta en dB es casi lineal en las ganancias), con Q = 1,41 (una
        // octava: el ancho de las bandas de la huella), acotado a +-RocolaOsTonoMaxDb por filtro. Puro.
        internal const double RocolaOsTonoQ = 1.41, RocolaOsTonoMaxDb = 3.0;
        internal static double[] TonoParejoGanancias(float[] pedido, int tasa)
        {
            float[] cen = EqCentros;
            double[] g = new double[8], c = new double[5];
            for (int b = 0; b < 8; b++) g[b] = pedido[b];
            for (int vuelta = 0; vuelta < 30; vuelta++)
            {
                double peor = 0;
                double[] sale = new double[8];
                for (int b = 0; b < 8; b++)
                {
                    if (cen[b] >= 0.45 * tasa) continue;
                    if (Math.Abs(g[b]) < 1e-6) continue;
                    RocolaOsCampana(cen[b], g[b], RocolaOsTonoQ, tasa, c, 0);
                    for (int k = 0; k < 8; k++) if (cen[k] < 0.45 * tasa) sale[k] += RocolaOsBiquadDb(c, 0, cen[k], tasa);
                }
                for (int b = 0; b < 8; b++)
                {
                    if (cen[b] >= 0.45 * tasa) { g[b] = 0; continue; }
                    double err = pedido[b] - sale[b];
                    peor = Math.Max(peor, Math.Abs(err));
                    g[b] = Math.Max(-RocolaOsTonoMaxDb * 1.5, Math.Min(RocolaOsTonoMaxDb * 1.5, g[b] + 0.8 * err));
                }
                if (peor < 0.01) break;
            }
            return g;
        }
        // la respuesta (dB) del tono parejo de una cancion en esas frecuencias (para estimar su efecto en la sonoridad y el pico)
        internal static double[] TonoParejoRespuesta(double[] g, int tasa, double[] hz)
        {
            double[] r = new double[hz.Length], c = new double[5];
            float[] cen = EqCentros;
            for (int b = 0; b < 8; b++)
            {
                if (g == null || Math.Abs(g[b]) < 1e-6 || cen[b] >= 0.45 * tasa) continue;
                RocolaOsCampana(cen[b], g[b], RocolaOsTonoQ, tasa, c, 0);
                for (int i = 0; i < hz.Length; i++) if (hz[i] > 0 && hz[i] < 0.5 * tasa) r[i] += RocolaOsBiquadDb(c, 0, hz[i], tasa);
            }
            return r;
        }

        private sealed class RocolaOsTonoParejo : IRocolaOsPieza
        {
            private readonly ISampleProvider src;
            private readonly int tasa, nf;
            private readonly double[] co;      // nf * 5
            private readonly double[] st;      // 2 canales * nf * 4
            private readonly double[] gDb;
            private volatile RocolaOsTonoParejo anterior;
            private bool empezo;
            internal RocolaOsTonoParejo(ISampleProvider s, double[] ganancias)
            {
                src = s; tasa = s.WaveFormat.SampleRate; gDb = ganancias;
                int n = 0;
                for (int b = 0; b < 8; b++) if (Math.Abs(ganancias[b]) >= 0.05 && EqCentros[b] < 0.45 * tasa) n++;
                nf = n; co = new double[n * 5]; st = new double[2 * n * 4];
                int k = 0;
                for (int b = 0; b < 8; b++) if (Math.Abs(ganancias[b]) >= 0.05 && EqCentros[b] < 0.45 * tasa) { RocolaOsCampana(EqCentros[b], ganancias[b], RocolaOsTonoQ, tasa, co, k * 5); k++; }
            }
            public WaveFormat WaveFormat { get { return src.WaveFormat; } }
            System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // NAudio 3 (Puente.cs)   // (30-11-2026, rendimiento) el delegado guardado en un campo: sin reservar uno por lectura
            public int Read(float[] buffer, int offset, int count)
            {
                if (!empezo) { empezo = true; Hereda(); }
                int n = src.Read(buffer, offset, count);
                if (n <= 0 || nf == 0) return n;
                // (tecopt, 15-12-2026) las mismas cuentas en el mismo orden, filtro por filtro sobre todo el bloque: cada campana
                // solo depende de lo que le entra y de su propio estado, asi que da los mismos bits; los coeficientes y el estado
                // van en variables (no en el arreglo) y los dos canales a la par
                int m = n >> 1;
                if (xl == null || xl.Length < m) { xl = new double[m]; xr = new double[m]; }
                Span<double> l = xl.AsSpan(0, m), r = xr.AsSpan(0, m);
                for (int j = 0, i = offset; j < l.Length; j++, i += 2) { l[j] = buffer[i]; r[j] = buffer[i + 1]; }
                for (int k = 0; k < nf; k++)
                {
                    int c5 = k * 5, el = k * 4, er = (nf + k) * 4;
                    double b0 = co[c5], b1 = co[c5 + 1], b2 = co[c5 + 2], a1 = co[c5 + 3], a2 = co[c5 + 4];
                    double l0 = st[el], l1 = st[el + 1], l2 = st[el + 2], l3 = st[el + 3];
                    double r0 = st[er], r1 = st[er + 1], r2 = st[er + 2], r3 = st[er + 3];
                    for (int j = 0; j < l.Length && j < r.Length; j++)
                    {
                        double v = l[j];
                        double y = b0 * v + b1 * l0 + b2 * l1 - a1 * l2 - a2 * l3;
                        if (y < 1e-30 && y > -1e-30) y = 0.0;
                        l1 = l0; l0 = v; l3 = l2; l2 = y; l[j] = y;
                        double w = r[j];
                        double z = b0 * w + b1 * r0 + b2 * r1 - a1 * r2 - a2 * r3;
                        if (z < 1e-30 && z > -1e-30) z = 0.0;
                        r1 = r0; r0 = w; r3 = r2; r2 = z; r[j] = z;
                    }
                    st[el] = l0; st[el + 1] = l1; st[el + 2] = l2; st[el + 3] = l3;
                    st[er] = r0; st[er + 1] = r1; st[er + 2] = r2; st[er + 3] = r3;
                }
                for (int j = 0, i = offset; j < l.Length; j++, i += 2) { buffer[i] = (float)l[j]; buffer[i + 1] = (float)r[j]; }
                return n;
            }
            private double[] xl, xr;   // (tecopt) el bloque de cada canal en double mientras pasa por las campanas (se pide una vez)
            public void Sigue(IRocolaOsPieza a) { RocolaOsTonoParejo p = a as RocolaOsTonoParejo; if (p != null && !ReferenceEquals(p, this)) anterior = p; }
            private void Hereda()
            {
                RocolaOsTonoParejo a = anterior; anterior = null;
                if (a == null || a.tasa != tasa || a.nf != nf) return;
                for (int b = 0; b < 8; b++) if (Math.Abs(a.gDb[b] - gDb[b]) > 1e-9) return;   // otra curva: de cero (el fundido de siempre no hace falta: es 0 a 0)
                Array.Copy(a.st, st, st.Length);
            }
        }

        // ------------------------------------------------------------------ los graves al centro (fase lineal)
        private sealed class RocolaOsGravesCentro : IRocolaOsPieza
        {
            internal const double AtenuacionDb = 60.0, EmpalmeSeg = 0.025;
            private readonly ISampleProvider src;
            private readonly int tasa, K, M, B, nUnion;
            private readonly bool activo;
            internal readonly float Hz;
            private readonly double[] H;                  // el paso bajo en frecuencia (real: fase cero), 0..M-1
            private readonly double[] wl, wr, re, im;     // la ventana [p - K, p + B + K) y la FFT de trabajo
            private readonly float[] lee, cola;
            private int colaI, colaN;
            private long leidos, emitidos;
            private bool primero = true, acabo, empezo, union;
            private readonly double[] finL, finR;         // los ultimos K cuadros (para la siguiente del mismo disco)
            private bool finHecho;
            private volatile RocolaOsGravesCentro anterior;
            internal RocolaOsGravesCentro(ISampleProvider s, float hz)
            {
                src = s; tasa = s.WaveFormat.SampleRate; Hz = hz;
                activo = hz > 0f && hz < 0.2f * tasa && s.WaveFormat.Channels == 2;
                nUnion = Math.Max(1, (int)Math.Round(EmpalmeSeg * tasa));
                if (!activo) return;
                double w0 = 2.0 * Math.PI * hz / tasa;
                K = ((int)Math.Ceiling((AtenuacionDb - 8.0) / (2.285 * w0)) + 1) / 2;
                int m = 2048; while (m < 4 * K) m <<= 1;
                M = m; B = M - 2 * K;
                H = Filtro(tasa, hz, K, M);
                wl = new double[M]; wr = new double[M]; re = new double[M]; im = new double[M];
                lee = new float[2 * (B + K)]; cola = new float[2 * B];
                finL = new double[K]; finR = new double[K];
            }
            private static readonly object cerrojo = new object();
            private static int fTasa, fK, fM; private static float fHz; private static double[] fH;
            private static double[] Filtro(int tasa, float hz, int K, int M)
            {
                lock (cerrojo) if (fH != null && fTasa == tasa && fHz == hz && fK == K && fM == M) return fH;
                double beta = 0.1102 * (AtenuacionDb - 8.7), fc = hz / (double)tasa, i0 = I0(beta), suma = 0;
                double[] h = new double[K + 1];
                for (int n = 0; n <= K; n++)
                {
                    double x = 2.0 * fc * n, u = (double)n / K;
                    double sinc = n == 0 ? 1.0 : Math.Sin(Math.PI * x) / (Math.PI * x);
                    h[n] = 2.0 * fc * sinc * I0(beta * Math.Sqrt(Math.Max(0.0, 1.0 - u * u))) / i0;
                    suma += n == 0 ? h[n] : 2.0 * h[n];
                }
                double[] r = new double[M], q = new double[M];
                for (int n = 0; n <= K; n++) { r[n] = h[n] / suma; if (n > 0) r[M - n] = r[n]; }
                RocolaOsFft.Hace(r, q, false);   // (simetrico: q queda en cero; se usa r)
                lock (cerrojo) { fTasa = tasa; fHz = hz; fK = K; fM = M; fH = r; }
                return r;
            }
            private static double I0(double x)
            {
                double s = 1.0, t = 1.0;
                for (int k = 1; k < 200; k++) { double v = x / (2.0 * k); t *= v * v; s += t; if (t < 1e-16 * s) break; }
                return s;
            }
            public WaveFormat WaveFormat { get { return src.WaveFormat; } }
            System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // NAudio 3 (Puente.cs)   // (30-11-2026, rendimiento) el delegado guardado en un campo: sin reservar uno por lectura
            public int Read(float[] buffer, int offset, int count)
            {
                if (!activo) return src.Read(buffer, offset, count);
                if (!empezo) { empezo = true; Hereda(); }
                int hechos = 0;
                while (hechos < count)
                {
                    if (colaN == 0 && !Bloque()) break;
                    int k = Math.Min(colaN, count - hechos);
                    Array.Copy(cola, colaI, buffer, offset + hechos, k);
                    colaI += k; colaN -= k; hechos += k;
                }
                return hechos;
            }
            public void Sigue(IRocolaOsPieza a) { RocolaOsGravesCentro p = a as RocolaOsGravesCentro; if (p != null && !ReferenceEquals(p, this)) anterior = p; }
            private void Hereda()
            {
                RocolaOsGravesCentro a = anterior; anterior = null;
                if (a == null || !a.activo || !a.acabo || !a.finHecho || a.tasa != tasa || a.Hz != Hz || a.K != K) return;
                for (int k = 0; k < K; k++) { wl[k] = a.finL[k]; wr[k] = a.finR[k]; }
                union = true;
            }
            private int Enteros(float[] b, int o, int quiero)
            {
                int tiene = 0;
                while (tiene < quiero)
                {
                    int r = src.Read(b, o + tiene, quiero - tiene);
                    if (r <= 0) { acabo = true; break; }
                    tiene += r;
                }
                return tiene & ~1;
            }
            // el grave del lado de toda la ventana (hasta 'hasta': lo de despues cuenta como ceros), en re[0..M)
            // (28-11-2026, la medida lo mas rapida posible) el lado es REAL: una FFT compleja de M/2 con los pares en la parte real y los nones en la
            // imaginaria, separada con los giros de M (la «FFT real»), y lo mismo de vuelta: la mitad de cuentas que con la de M entera, y lo mismo
            // hasta el redondeo
            private double[] zr, zi, tc, ts;
            private void GraveDelLado(int hasta)
            {
                // (30-11-2026, rendimiento) UNA CANCION MONO (L == R en toda la ventana): el lado es 0 y las dos FFT dan 0. Se salta todo y re queda en
                // ceros. Mismas muestras: lo unico que cambia es el signo de algun cero de re (±0 en vez de +0), y abajo solo se usa h2 = s - lo con
                // s = +0 (l - r = +0), que da +0 con cualquiera de los dos; con un NaN o un infinito la resta no da 0 y se hace como siempre.
                bool mono = true;
                for (int a = 0; a < hasta; a++) { if (wl[a] - wr[a] != 0.0) { mono = false; break; } }
                if (mono) { Array.Clear(re, 0, M); return; }
                int h = M / 2;
                if (zr == null)
                {
                    zr = new double[h]; zi = new double[h]; tc = new double[h + 1]; ts = new double[h + 1];
                    for (int k = 0; k <= h; k++) { tc[k] = Math.Cos(2 * Math.PI * k / M); ts[k] = Math.Sin(2 * Math.PI * k / M); }
                }
                for (int n = 0; n < h; n++)
                {
                    int a = 2 * n, b = a + 1;
                    zr[n] = a < hasta ? 0.5 * (wl[a] - wr[a]) : 0.0;
                    zi[n] = b < hasta ? 0.5 * (wl[b] - wr[b]) : 0.0;
                }
                RocolaOsFft.Hace(zr, zi, false);
                // X[k] = (Z[k] + conj Z[h-k]) / 2 + W^k (Z[k] - conj Z[h-k]) / 2i, W = e^(-2 pi i / M); Y = H X; y par/non de vuelta:
                // Z'[k] = (Y[k] + conj Y[h-k]) / 2 + i W^-k (Y[k] - conj Y[h-k]) / 2, k < h (Y[k + h] = conj Y[h - k])
                for (int k = 0; k <= h / 2; k++)
                {
                    int j = (h - k) % h, kk = k, jj = h - k;   // (k y su pareja h - k; con k = 0 la pareja es h, el de Nyquist)
                    double ar = zr[kk], ai = zi[kk], br = zr[j], bi = -zi[j];          // Z[k] y conj Z[h-k]
                    double er = 0.5 * (ar + br), ei = 0.5 * (ai + bi), or_ = 0.5 * (ai - bi), oi = -0.5 * (ar - br);   // Xe, Xo
                    double c = tc[kk], sn = -ts[kk];                                     // W^k
                    double xr = er + c * or_ - sn * oi, xi = ei + c * oi + sn * or_;      // X[k]
                    // X[h - k] = conj(Xe[k]) - W^(h-k)... de la misma pareja: Xe[h-k] = conj Xe[k], Xo[h-k] = conj Xo[k]
                    double c2 = tc[jj], s2 = -ts[jj];
                    double pr = er, pi = -ei, qr = or_, qi = -oi;
                    double yr2 = pr + c2 * qr - s2 * qi, yi2 = pi + c2 * qi + s2 * qr;    // X[h - k]
                    double hk = H[kk], hj = H[jj];
                    xr *= hk; xi *= hk; yr2 *= hj; yi2 *= hj;                             // Y[k], Y[h - k]
                    // de vuelta: para k y para h - k
                    Vuelta(kk, xr, xi, yr2, yi2);
                    if (jj != kk && jj < h) Vuelta(jj, yr2, yi2, xr, xi);
                    else if (jj == h) { }   // (k = 0: su pareja es h, que no se escribe: Z' va de 0 a h - 1)
                }
                RocolaOsFft.Hace(zr, zi, true);
                for (int n = 0; n < h; n++) { re[2 * n] = zr[n]; re[2 * n + 1] = zi[n]; }
            }
            // Z'[k] con Y[k] = (ar, ai) y Y[h - k] = (br, bi): E = (Y[k] + conj Y[h-k]) / 2, O = (Y[k] - conj Y[h-k]) W^-k / 2, Z' = E + i O
            private void Vuelta(int k, double ar, double ai, double br, double bi)
            {
                double er = 0.5 * (ar + br), ei = 0.5 * (ai - bi), dr = 0.5 * (ar - br), di = 0.5 * (ai + bi);
                double c = tc[k], sn = ts[k];                                             // W^-k = cos + i sen
                double orr = dr * c - di * sn, oi = dr * sn + di * c;
                zr[k] = er - oi; zi[k] = ei + orr;
            }
            private bool Bloque()
            {
                if (acabo && emitidos >= leidos) return false;
                int desde = primero ? K : 2 * K, quiere = primero ? B + K : B;
                int tiene = acabo ? 0 : Enteros(lee, 0, 2 * quiere);
                int got = tiene >> 1;
                for (int f = 0, k = 0; f < got; f++, k += 2) { wl[desde + f] = lee[k]; wr[desde + f] = lee[k + 1]; }
                for (int f = got; f < quiere; f++) { wl[desde + f] = 0.0; wr[desde + f] = 0.0; }
                primero = false;
                long p = emitidos;
                leidos += got;
                if (acabo && !finHecho)
                {
                    finHecho = true;
                    for (int k = 0; k < K; k++)
                    {
                        long nq = leidos - K + k; int w = (int)(nq - p + K);
                        finL[k] = (nq < 0 || w < 0) ? 0.0 : wl[w]; finR[k] = (nq < 0 || w < 0) ? 0.0 : wr[w];
                    }
                }
                int salen = (int)Math.Min((long)B, leidos - p);
                if (salen <= 0) return false;
                int nu = 0; double eu = 0.0;
                if (union)
                {   // EL EMPALME con la anterior del mismo disco: su ultimo cuadro no conocia lo de esta; esa diferencia se lleva a cero en 25 ms
                    union = false; nu = Math.Min(nUnion, salen);
                    GraveDelLado(K); double solo = re[K];
                    GraveDelLado(M); eu = re[K] - solo;
                }
                else GraveDelLado(M);
                double iu = 1.0 / nUnion;
                for (int t = 0, w = K, q = 0; t < salen; t++, w++, q += 2)
                {
                    double l = wl[w], r = wr[w];
                    double m = 0.5 * (l + r), s = 0.5 * (l - r);
                    double lo = re[w];
                    if (t < nu) lo -= (1.0 - t * iu) * eu;
                    double h2 = s - lo;
                    cola[q] = (float)(m + h2); cola[q + 1] = (float)(m - h2);
                }
                Array.Copy(wl, B, wl, 0, 2 * K); Array.Copy(wr, B, wr, 0, 2 * K);
                emitidos += salen; colaI = 0; colaN = 2 * salen;
                return true;
            }
        }

        // ------------------------------------------------------------------ la medida en vivo
        private sealed class RocolaOsMedidorVivo : IRocolaOsPieza
        {
            private readonly ISampleProvider src;
            internal readonly RocolaOsMedidor Medidor;
            internal Action<RocolaOsMedidorVivo> AlAcabar;   // (en el hilo del sonido: solo encola)
            private bool acabado;
            internal RocolaOsMedidorVivo(ISampleProvider s) { src = s; Medidor = new RocolaOsMedidor(s.WaveFormat.SampleRate); }
            public WaveFormat WaveFormat { get { return src.WaveFormat; } }
            System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // NAudio 3 (Puente.cs)   // (30-11-2026, rendimiento) el delegado guardado en un campo: sin reservar uno por lectura
            public int Read(float[] buffer, int offset, int count)
            {
                int n = src.Read(buffer, offset, count);
                if (n > 0) { try { Medidor.Procesa(buffer, offset, n); } catch { } }
                else if (!acabado) { acabado = true; Action<RocolaOsMedidorVivo> a = AlAcabar; if (a != null) { try { a(this); } catch { } } }
                return n;
            }
            public void Sigue(IRocolaOsPieza anterior) { }
        }

        // ------------------------------------------------------------------ el ecualizador del dueno, sin preganancia
        private sealed class RocolaOsEqDuenoPieza : IRocolaOsPieza
        {
            internal const int Bloque = 32;
            internal static double RampaSeg = 0.2;   // (la 59) 12 dB en 0,2 s (antes en 0,05): al mover seis barras 4 dB de golpe se oia un transitorio flojito. (Solo las pruebas la cambian.)
            private readonly ISampleProvider src;
            private readonly Form1 owner;
            private readonly bool billar;
            private readonly int tasa;
            private readonly double paso1;
            private readonly int[] obj = new int[EcualizadorDueno.Bandas];
            private readonly double[] act = new double[EcualizadorDueno.Bandas], coPara = new double[EcualizadorDueno.Bandas];
            private readonly bool[] corre = new bool[EcualizadorDueno.Bandas], valida = new bool[EcualizadorDueno.Bandas];
            private readonly double[] co = new double[EcualizadorDueno.Bandas * 5];
            private readonly double[] st = new double[2 * EcualizadorDueno.Bandas * 4];
            private bool empezo, algo;
            private readonly double[] trabajo = new double[Bloque];   // (30-11-2026, rendimiento) el bloque de un canal en doble, entre banda y banda
            private volatile RocolaOsEqDuenoPieza anterior;
            // EL TOPE DE LA GANANCIA si el dueno mueve el EQ mientras suena (a1 del 28-11-2026): lo de la cancion con lo que se decidio su ganancia
            // (RocolaOsReceta: el pico real antes del EQ, los picos de sus sondas o los tipicos, lo del tono y los agudos, el techo). Cuando lo
            // pedido cambia se vuelve a estimar con lo mas de lo que va y lo pedido (la rampa del EQ es de 200 ms; el tope, de 20) y otra vez al
            // asentarse; si pasaria el techo, la ganancia baja (Tope.TopeLin). Solo aritmetica, solo al cambiar.
            internal RocolaOsGananciaPieza Tope;
            internal double TpAntesDb = double.NaN, OtrosDb, CDb = -1.0;   // (CDb: el techo C de la cadena, dBTP)
            internal float[] Picos, Tipicos;
            internal Func<int[]> Pide;          // (las pruebas: lo que pide el dueno sin la rocola)
            private int[] estimado;             // con que se estimo la ultima vez
            private bool asentado = true;
            internal long Topes;                // cuantas veces bajo la ganancia
            // (la 59) el ecualizador automatico: las barras de ESTA cancion (null: la memoria de siempre). Van en la pieza: puede haber dos armadas a la vez
            internal volatile int[] Auto;
            internal double RealDb = double.NaN;   // (pico_real) el pico medido con que se armo (NaN: la cuenta)
            internal bool Reparte;                 // (pico_real) al mover una barra, primero repartir «golpes sueltos» y despues bajar
            internal bool Movio;                   // (pico_real, Spotify) cambio lo pedido mientras sonaba
            private int[] inicial;                 // lo pedido al armar
            private double subeArma = double.NaN;  // lo que la cuenta le sumaba a eso
            private volatile bool rehaz;           // cambiaron los datos (el interruptor): volver a mirar el tope
            internal void PonAuto(int[] barras, double tpAntes, double otros, float[] picos, double real)
            {
                TpAntesDb = tpAntes; OtrosDb = otros; Picos = picos; RealDb = real;
                if (picos == null) { float[] tt, tp; RocolaOsPicosEq.Tipico('B', out tt, out tp); Tipicos = tp; }
                Auto = barras; inicial = null; subeArma = double.NaN; rehaz = true;
            }
            internal RocolaOsEqDuenoPieza(ISampleProvider s, Form1 o, bool memoriaBillar, int[] inicial)
            {
                src = s; owner = o; billar = memoriaBillar; tasa = s.WaveFormat.SampleRate;
                paso1 = EcualizadorDueno.RampaDb / (RampaSeg * Math.Max(1, tasa));
                for (int b = 0; b < EcualizadorDueno.Bandas; b++)
                {
                    valida[b] = EcualizadorDueno.Vale(b, tasa); coPara[b] = double.NaN;
                    int m = inicial != null && b < inicial.Length && valida[b] ? EcualizadorDueno.Acota(inicial[b]) : 0;
                    obj[b] = m; act[b] = m * 0.5; if (m != 0) { corre[b] = true; algo = true; }
                }
                estimado = (int[])obj.Clone();
                this.inicial = (int[])obj.Clone();
            }
            public WaveFormat WaveFormat { get { return src.WaveFormat; } }
            System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // NAudio 3 (Puente.cs)   // (30-11-2026, rendimiento) el delegado guardado en un campo: sin reservar uno por lectura
            // lo que pide ahora el dueno (sus enteros de medio dB; con «Sin ecualizador», todo en 0)
            private void Mira()
            {
                Func<int[]> pide = Pide;
                if (pide != null) { int[] q = pide(); for (int b = 0; b < EcualizadorDueno.Bandas; b++) obj[b] = (q == null || b >= q.Length || !valida[b]) ? 0 : EcualizadorDueno.Acota(q[b]); return; }
                Form1 o = owner;
                if (o == null) return;
                bool sin = o.EqDuenoSinPuesto;
                int[] auto = billar ? Auto : null;
                if (auto != null)
                {   // (la 59) las barras de esta cancion mas los retoques; «oir sin ecualizador» quita solo los retoques
                    int[] ret = RocolaOsEqAuto.RetoquesVivos;
                    for (int b = 0; b < EcualizadorDueno.Bandas; b++) obj[b] = !valida[b] ? 0 : EcualizadorDueno.Acota(auto[b] + (sin ? 0 : ret[b]));
                    return;
                }
                int[] mem = billar ? eqDuenoBillar : eqDuenoNormal;
                for (int b = 0; b < EcualizadorDueno.Bandas; b++) obj[b] = (sin || !valida[b]) ? 0 : EcualizadorDueno.Acota(mem[b]);
            }
            public int Read(float[] buffer, int offset, int count)
            {
                if (!empezo) { empezo = true; Hereda(); }
                int n = src.Read(buffer, offset, count);
                if (n <= 0) return n;
                Mira();
                if (Tope != null && owner != null) MiraTecho();   // (la 57) la tecnica 10 al momento
                if (Tope != null) RevisaTope();
                if (!algo) { for (int b = 0; b < EcualizadorDueno.Bandas; b++) if (obj[b] != 0) { algo = true; break; } }
                if (!algo) return n;   // todo en 0 desde el principio: tal cual, bit a bit
                if (EnSerie(buffer, offset, n >> 1)) return n;   // (la 60) las barras quietas: la lectura entera, con los filtros en fila (RocolaOs.SonVectores.cs)
                int fin = offset + (n & ~1), i = offset;
                while (i < fin)
                {
                    int m = Math.Min(Bloque, (fin - i) / 2);
                    double paso = paso1 * m;
                    for (int k = 0; k < EcualizadorDueno.Bandas; k++)
                    {
                        if (!valida[k]) continue;
                        double a = act[k], meta = obj[k] * 0.5;
                        if (a != meta) { double d = meta - a; if (d > paso) a += paso; else if (d < -paso) a -= paso; else a = meta; act[k] = a; }
                        if (a != 0.0) corre[k] = true;
                        if (corre[k] && a != coPara[k])
                        {
                            if (a == 0.0) { co[k * 5] = 1; co[k * 5 + 1] = 0; co[k * 5 + 2] = 0; co[k * 5 + 3] = 0; co[k * 5 + 4] = 0; }
                            else EcualizadorDueno.Coef(k, a, tasa, co, k * 5);
                            coPara[k] = a;
                        }
                    }
                    // (30-11-2026, rendimiento) BANDA POR BANDA sobre el bloque corto, con el estado en variables locales: cada canal es independiente y
                    // las bandas van en cascada, asi que para cada muestra son las mismas operaciones en doble, en el mismo orden (y sin pasar a float
                    // entre banda y banda: el bloque de trabajo es de doble). Mismos bits. (Una banda que vuelve a 0 dB NO se salta: sigue
                    // pasando por su filtro de coeficientes 1,0,0,0,0, que aun lleva a cero lo menor de 1e-30 y el signo de un -0.)
                    double[] vd = trabajo;
                    // (la 59) UNA SOLA CUENTA cuando los dos lados son iguales (el modo billar es mono): si las muestras del bloque y la memoria de
                    // los filtros son las mismas bit a bit, se calcula el izquierdo y se copia; si no, los dos como siempre
                    bool igual = !SinAtajo && Iguales(buffer, i, m);
                    for (int ch = 0; ch < (igual ? 1 : 2); ch++)
                    {
                        for (int f = 0, q = i + ch; f < m; f++, q += 2) vd[f] = buffer[q];
                        for (int k = 0; k < EcualizadorDueno.Bandas; k++)
                        {
                            if (!corre[k]) continue;
                            int c5 = k * 5, e = (ch * EcualizadorDueno.Bandas + k) * 4;
                            double c0 = co[c5], c1 = co[c5 + 1], c2 = co[c5 + 2], c3 = co[c5 + 3], c4 = co[c5 + 4];
                            double s0 = st[e], s1 = st[e + 1], s2 = st[e + 2], s3 = st[e + 3];
                            for (int f = 0; f < m; f++)
                            {
                                double v = vd[f];
                                double y = c0 * v + c1 * s0 + c2 * s1 - c3 * s2 - c4 * s3;
                                if (y < 1e-30 && y > -1e-30) y = 0.0;
                                s1 = s0; s0 = v; s3 = s2; s2 = y;
                                vd[f] = y;
                            }
                            st[e] = s0; st[e + 1] = s1; st[e + 2] = s2; st[e + 3] = s3;
                        }
                        for (int f = 0, q = i + ch; f < m; f++, q += 2) buffer[q] = (float)vd[f];
                    }
                    if (igual)
                    {
                        for (int f = 0, q = i; f < m; f++, q += 2) buffer[q + 1] = buffer[q];
                        Array.Copy(st, 0, st, st.Length / 2, st.Length / 2);
                        Unas++;
                    }
                    i += 2 * m;
                }
                return n;
            }
            // (la 60) CON LAS BARRAS QUIETAS (ya en su sitio y con sus coeficientes hechos) los trozos de 32 cuadros no hacen nada distinto unos de otros: la lectura entera de una
            // vez y los filtros en fila (RocolaOs.SonVectores.cs). Lo mismo bit a bit; moviendose, el bucle de siempre. false = no se hizo.
            private readonly double[] coFila = new double[EcualizadorDueno.Bandas * 5], stFila = new double[EcualizadorDueno.Bandas * 4];
            private unsafe bool EnSerie(float[] buffer, int offset, int cuadros)
            {
                if (cuadros < Bloque || !RocolaOsSonVectores.Puede || EcualizadorDueno.Bandas > RocolaOsSonVectores.SerieMax) return false;
                int nf = 0;
                for (int k = 0; k < EcualizadorDueno.Bandas; k++)
                {
                    if (!valida[k]) { if (corre[k]) return false; continue; }
                    double a = act[k];
                    if (a != obj[k] * 0.5 || (a != 0.0 && !corre[k]) || (corre[k] && a != coPara[k])) return false;
                    if (corre[k]) nf++;
                }
                if (nf == 0) return true;
                bool igual = !SinAtajo && Iguales(buffer, offset, cuadros);
                int B = EcualizadorDueno.Bandas;
                for (int k = 0, f = 0; k < B; k++) if (corre[k]) Array.Copy(co, k * 5, coFila, 5 * f++, 5);
                fixed (float* b = &buffer[offset]) fixed (double* c = coFila, s = stFila)
                    for (int ch = 0; ch < (igual ? 1 : 2); ch++)
                    {
                        for (int k = 0, f = 0; k < B; k++) if (corre[k]) Array.Copy(st, (ch * B + k) * 4, stFila, 4 * f++, 4);
                        RocolaOsSonVectores.Serie(b + ch, cuadros, c, s, nf);
                        for (int k = 0, f = 0; k < B; k++) if (corre[k]) Array.Copy(stFila, 4 * f++, st, (ch * B + k) * 4, 4);
                    }
                if (igual)
                {
                    for (int f = 0, q = offset; f < cuadros; f++, q += 2) buffer[q + 1] = buffer[q];
                    Array.Copy(st, 0, st, st.Length / 2, st.Length / 2);
                    Unas++;
                }
                return true;
            }
            internal static bool SinAtajo;   // (solo las pruebas: la cuenta doble de siempre, para comparar)
            internal long Unas;              // cuantos bloques se calcularon una vez
            private bool Iguales(float[] b, int i, int m)
            {
                for (int f = 0, q = i; f < m; f++, q += 2) if (BitConverter.SingleToInt32Bits(b[q]) != BitConverter.SingleToInt32Bits(b[q + 1])) return false;
                int mitad = st.Length / 2;
                return System.Runtime.InteropServices.MemoryMarshal.AsBytes(st.AsSpan(0, mitad)).SequenceEqual(System.Runtime.InteropServices.MemoryMarshal.AsBytes(st.AsSpan(mitad, mitad)));
            }
            public void Sigue(IRocolaOsPieza a) { RocolaOsEqDuenoPieza p = a as RocolaOsEqDuenoPieza; if (p != null && !ReferenceEquals(p, this)) anterior = p; }
            private void Hereda()
            {
                RocolaOsEqDuenoPieza a = anterior; anterior = null;
                if (a == null || a.tasa != tasa || a.billar != billar) return;
                Array.Copy(a.act, act, act.Length); Array.Copy(a.coPara, coPara, coPara.Length); Array.Copy(a.co, co, co.Length);
                Array.Copy(a.st, st, st.Length); Array.Copy(a.corre, corre, corre.Length); algo = a.algo || algo;
            }
            // (la 57, al momento: RocolaOs.TecnicasVivo.cs) si el dueno cambia el tope de la tecnica 10 mientras suena, el techo C de esta cancion es el nuevo y
            // el tope de la ganancia se vuelve a estimar (solo puede bajarla: subirla de su ganancia fija, no; eso, desde la siguiente)
            private int techoVisto = Volatile.Read(ref RocolaOsVivo.Version);
            private bool techoCambio;
            private void MiraTecho()
            {
                int v = Volatile.Read(ref RocolaOsVivo.Version);
                if (v == techoVisto) return;
                techoVisto = v;
                double c = RocolaOsCadenasNuevas.C;
                if (c != CDb) { CDb = c; techoCambio = true; }
            }
            private void RevisaTope()
            {
                bool cambio = techoCambio || rehaz, quieto = true;
                techoCambio = false; rehaz = false;
                for (int b = 0; b < EcualizadorDueno.Bandas; b++) { if (obj[b] != estimado[b]) cambio = true; if (act[b] != obj[b] * 0.5) quieto = false; }
                if (!cambio && (asentado || !quieto)) return;
                int[] m = new int[EcualizadorDueno.Bandas];
                for (int b = 0; b < m.Length; b++) m[b] = quieto ? obj[b] : Math.Max(obj[b], (int)Math.Ceiling(act[b] * 2.0 - 1e-9));
                Array.Copy(obj, estimado, obj.Length); asentado = quieto;
                if (cambio) Movio = true;
                if (double.IsNaN(TpAntesDb)) return;
                double sube = RocolaOsPicosEq.SubeDb(m, tasa, TpAntesDb, Picos, Tipicos);
                double lim = CDb - (TpAntesDb + OtrosDb + sube);
                if (!double.IsNaN(RealDb))
                {   // (la 59, pico_real) se parte del medido: solo cuenta lo que la cuenta dice que sube DE MAS que al armar
                    if (double.IsNaN(subeArma)) subeArma = inicial != null ? RocolaOsPicosEq.SubeDb(inicial, tasa, TpAntesDb, Picos, Tipicos) : sube;
                    lim = CDb - (RealDb + (sube - subeArma));
                }
                RocolaOsGananciaPieza g = Tope;
                double ganancia = g.ArmadaDb;
                if (Reparte && billar && RocolaOsGolpes.Puesto && !RocolaOsGolpes.NocheCerca && RocolaOsNocheAhora >= 0.9999f)
                {   // (la 59, C3) antes de bajar la cancion, «golpes sueltos» cubre lo que se pueda: la cancion no baja toda
                    double golpes = g.GolpesArmaDb;
                    if (lim < ganancia - 1e-6) golpes = Math.Min(RocolaOsGolpes.MaxDb, Math.Max(0.0, ganancia + g.GolpesArmaDb - lim));
                    g.Golpes.Pon(golpes, RocolaOsGananciaPieza.RampaSeg);   // (al paso del tope: la suma no baja y vuelve a subir)
                }
                if (lim < ganancia - 1e-6) { g.TopeLin = (float)Math.Pow(10.0, lim / 20.0); Interlocked.Increment(ref Topes); }
                else g.TopeLin = float.PositiveInfinity;
            }
        }

        // ------------------------------------------------------------------ la ganancia (y el factor del modo noche)
        private sealed class RocolaOsGananciaPieza : IRocolaOsPieza
        {
            internal const double RampaSeg = 0.020;
            private readonly ISampleProvider src;
            private readonly Form1 owner;
            internal readonly float Ganancia;          // lineal, fija toda la cancion
            private float actual = float.NaN;          // lo que lleva ahora (ganancia por noche), muestra a muestra
            private readonly float pasoMax;            // de un extremo al otro en 20 ms
            private volatile RocolaOsGananciaPieza anterior;
            private bool empezo;
            internal readonly double GananciaDb;
            // (la 59) el interruptor del ecualizador automatico: la otra ganancia (sobre la fija, en 0,3 s; 1 = la de armar, bit a bit)
            private volatile float autoMeta = 1f;
            private float autoAhora = 1f;
            internal double GolpesArmaDb;              // los «golpes sueltos» con que se armo (o con la otra ganancia)
            internal float Ahora { get { return Ganancia * autoMeta; } }   // la fija de ahora, en lineal (la tecnica 1 recorta con ella)
            internal double ArmadaDb { get { float a = autoMeta; return a == 1f ? GananciaDb : GananciaDb + 20.0 * Math.Log10(a); } }
            internal void PonAuto(double db, double golpes)
            {
                autoMeta = (float)Math.Pow(10.0, (db - GananciaDb) / 20.0); GolpesArmaDb = golpes; TopeLin = float.PositiveInfinity;
                Golpes.Pon(golpes);
            }
            // EL TOPE (a1 del 28-11-2026): si el dueno sube el ecualizador mientras suena y con la curva nueva el pico pasaria el techo, la pieza del
            // EQ pone aqui lo mas que puede ir la ganancia (lineal); nunca la sube de la fija. Infinito: sin tope.
            internal volatile float TopeLin = float.PositiveInfinity;
            // la del modo noche (a8 del 28-11-2026): la lee del reloj de la pantalla (RocolaOsNocheAhora, que publica PublicaNoche), sin llamar a
            // FactorNoche desde el hilo del sonido. Sin la rocola (las pruebas), 1 salvo que la prueba la pida.
            internal bool ConNoche;
            // P9 (28-11-2026, la noche pareja: RocolaOs.CadenaNuevaNochePareja.cs): la compensacion de esta cancion por lo que le quitan los graves
            // y el corte de noche frente a la tipica; solo lee lo que publica el reloj. null: sin ella.
            internal RocolaOsNochePareja Pareja;
            internal readonly RocolaOsGolpes Golpes = new RocolaOsGolpes();   // (la 59) «golpes sueltos» (RocolaOs.Golpes.cs)
            internal RocolaOsGananciaPieza(ISampleProvider s, Form1 o, double db)
            {
                src = s; owner = o; ConNoche = o != null; GananciaDb = db;
                Ganancia = (float)Math.Pow(10.0, db / 20.0);
                pasoMax = (float)(1.0 / (RampaSeg * Math.Max(1, s.WaveFormat.SampleRate)));
            }
            internal float Noche
            {
                get
                {
                    if (!ConNoche) return 1f;
                    float f = RocolaOsNocheAhora; if (!(f > 0f && f <= 4f)) f = 1f;
                    RocolaOsNochePareja p = Pareja;
                    if (p != null) { f *= p.Factor(); if (f > 1f) f = 1f; }   // (P9: nunca mas fuerte que de dia)
                    return f;
                }
            }
            // la ganancia que lleva de verdad (dB): la fija o, si el EQ del dueno la topo, el tope
            internal double EfectivaDb { get { float t = TopeLin; return t < Ganancia * autoMeta ? 20.0 * Math.Log10(Math.Max(1e-9, t)) : ArmadaDb; } }
            public WaveFormat WaveFormat { get { return src.WaveFormat; } }
            System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // NAudio 3 (Puente.cs)   // (30-11-2026, rendimiento) el delegado guardado en un campo: sin reservar uno por lectura
            public int Read(float[] buffer, int offset, int count)
            {
                if (!empezo) { empezo = true; Hereda(); }
                bool golpes = Golpes.Prepara(src.WaveFormat.SampleRate);   // (la 59; antes de leer: la tecnica 1 pregunta la ganancia al leer)
                int n = src.Read(buffer, offset, count);
                if (n <= 0) return n;
                golpes = Golpes.Prepara(src.WaveFormat.SampleRate);   // (otra vez: la pieza del EQ pudo cambiarlos junto con el tope al leer)
                float am = autoMeta;
                if (autoAhora != am)
                {   // (la 59) de una ganancia a la otra en 0,3 s
                    if (float.IsNaN(actual)) autoAhora = am;
                    else
                    {
                        float p = (float)(n / 2 / (0.3 * Math.Max(1, src.WaveFormat.SampleRate)));
                        autoAhora = autoAhora < am ? Math.Min(am, autoAhora + p) : Math.Max(am, autoAhora - p);
                    }
                }
                float fija = Ganancia * autoAhora;
                float tope = TopeLin, meta = (tope < fija ? tope : fija) * Noche;
                if (float.IsNaN(actual)) actual = meta;
                int fin = offset + (n & ~1);
                if (actual == meta) { RocolaOsSonVectores.Por(buffer, offset, fin, meta); if (golpes) Golpes.Aplica(buffer, offset, fin); return n; }
                // el modo noche (el reloj) o el empalme con la anterior del mismo disco: hacia la meta en 20 ms por cada vez la ganancia
                float paso = pasoMax * Math.Max(meta, actual);
                for (int i = offset; i < fin; i += 2)
                {
                    if (actual < meta) { actual += paso; if (actual > meta) actual = meta; }
                    else if (actual > meta) { actual -= paso; if (actual < meta) actual = meta; }
                    buffer[i] *= actual; buffer[i + 1] *= actual;
                }
                if (golpes) Golpes.Aplica(buffer, offset, fin);
                return n;
            }
            public void Sigue(IRocolaOsPieza a) { RocolaOsGananciaPieza p = a as RocolaOsGananciaPieza; if (p != null && !ReferenceEquals(p, this)) anterior = p; }
            private void Hereda()
            {
                RocolaOsGananciaPieza a = anterior; anterior = null;
                if (a == null || float.IsNaN(a.actual)) return;
                actual = a.actual;
                // (la 59) «golpes sueltos» en la anterior o en esta: el total sigue donde iba (sin escalon). Lo que baja despacio es como mucho lo que la
                // anterior llevaba de golpes (o lo que le toca a esta): la diferencia entre las dos ganancias se va con la rampa de 20 ms de siempre
                float de = a.Golpes.Suena;
                if (de == 1f && !(Golpes.Db > 0.0 && RocolaOsGolpes.Puesto)) return;
                autoAhora = autoMeta;
                float fija = Ganancia * autoAhora;
                float t = TopeLin, g = (t < fija ? t : fija) * Noche;
                if (!(g > 0f)) return;
                float total = actual * de, golpes = Golpes.Parte(total / g, de);
                Golpes.Arranca(golpes); actual = total / golpes;
            }
        }
    }
}
