// LA MEDIDA NUEVA, EL MP3 AL MAXIMO: LO FIJO QUE SALE DE LA FICHA (decision del dueno del 28-11-2026; CADENA_NUEVA_A.md, «El MP3 al maximo»).
// Piezas de la cadena nueva (el contrato de RocolaOs.CadenaNuevaPieza.cs: float, dos canales, sin retardo, parametros fijos antes de sonar), que
// van justo detras de los arreglos de XP (canal mudo, invertido, continua) en lo que se mide y en lo que suena (RocolaOsArreglosNuevos):
//   RocolaOsDesEnfasis   P4: si la cabecera del MP3 trae la bandera de enfasis de 50/15 us, el filtro de des-enfasis de la norma (un estante de
//                        primer orden: el polo en 3183 Hz y el cero en 10 610 Hz, -10,5 dB arriba; un polo y un cero digitales ajustados al
//                        analogico, a 0,03 dB de 20 Hz a 16 kHz a 44,1 kHz), en la A y en la B. Lo medido es despues de el.
//   RocolaOsMonoFijo     P5: si en lo que sale del descompresor el lado esta 30 dB o mas bajo que el centro (exp/e3b), (L+R)/2 en los dos: el
//                        ruido de codificar que el codificador puso distinto en cada canal se va (en la B, que ya es mono, no hace falta).
//   RocolaOsSubsonico    P11: con mucha energia bajo 20 Hz (25 dB o menos bajo el centro), un paso alto FIJO de Butterworth de 4.o orden en 20 Hz
//                        (en 30 Hz baja 0,2 dB), solo en la A (la B ya tiene el suyo de 80).
// Y la estimacion de lo nunca medido (P10): el ReplayGain 2 de un TXXX de la ID3v2, o el de la etiqueta LAME (exp/e0: fallo 1,6 dB), en vez de
// suponer «-8 LUFS y +3 dBTP»; solo hasta que la medida exista. Y la ficha misma (RocolaOsArmaFicha), con lo de la primera pasada.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using NAudio.Wave;

namespace Rocola
{
    // ------------------------------------------------------------------ P4: el des-enfasis de 50/15 us
    internal sealed class RocolaOsDesEnfasis : IRocolaOsPieza
    {
        internal const double Tau1 = 50e-6, Tau2 = 15e-6;
        private readonly ISampleProvider src;
        private readonly int tasa;
        private readonly double b0, b1, a1;
        private double xl, yl, xr, yr;
        private volatile RocolaOsDesEnfasis anterior;
        private bool empezo;
        internal RocolaOsDesEnfasis(ISampleProvider s)
        {
            src = s; tasa = s.WaveFormat.SampleRate;
            double[] c = Coef(tasa); b0 = c[0]; b1 = c[1]; a1 = c[2];
        }
        // EL FILTRO: H(z) = k (1 - q/z) / (1 - p/z), con k = (1 - p) / (1 - q) (la continua pasa entera). De partida el polo y el cero «emparejados»
        // con los de H(s) = (1 + s t2) / (1 + s t1) (p = e^(-1/(t1 fs)), q = e^(-1/(t2 fs))), y despues una busqueda chica que deja lo menos posible
        // de diferencia con el analogico de 20 Hz a 16 kHz (o 0,45 de la tasa): a 44,1 kHz, 0,03 dB (la bilineal se iba 1,5 dB a 10 kHz). Una vez por tasa.
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, double[]> coefs = new System.Collections.Concurrent.ConcurrentDictionary<int, double[]>();
        internal static double[] Coef(int tasa) { return coefs.GetOrAdd(tasa, Disena); }
        private static double Error(double p, double q, int tasa, double[] w, double[] an)
        {
            double k = (1 - p) / (1 - q), mx = 0;
            for (int i = 0; i < w.Length; i++)
            {
                double c = Math.Cos(w[i] / tasa), s = Math.Sin(w[i] / tasa);
                double nr = 1 - q * c, ni = q * s, dr = 1 - p * c, di = p * s;
                double d = 10 * Math.Log10(k * k * (nr * nr + ni * ni) / (dr * dr + di * di)) - an[i];
                if (Math.Abs(d) > mx) mx = Math.Abs(d);
            }
            return mx;
        }
        private static double[] Disena(int tasa)
        {
            int n = 160; double tope = Math.Min(16000.0, 0.45 * tasa);
            double[] w = new double[n], an = new double[n];
            for (int i = 0; i < n; i++)
            {
                double f = 20.0 * Math.Exp(Math.Log(tope / 20.0) * i / (n - 1)); w[i] = 2 * Math.PI * f;
                an[i] = 10 * Math.Log10((1 + Math.Pow(w[i] * Tau2, 2)) / (1 + Math.Pow(w[i] * Tau1, 2)));
            }
            double p = Math.Exp(-1.0 / (Tau1 * tasa)), q = Math.Exp(-1.0 / (Tau2 * tasa)), e = Error(p, q, tasa, w, an), paso = 0.02;
            for (int vuelta = 0; vuelta < 400 && paso > 1e-7; vuelta++)
            {
                bool mejor = false;
                foreach (double dp in new double[] { paso, -paso, 0, 0 })
                    foreach (double dq in dp == 0 ? new double[] { paso, -paso } : new double[] { 0 })
                    {
                        double np = p + dp, nq = q + dq;
                        if (np <= 0 || np >= 0.999 || nq < -0.9 || nq >= 0.999) continue;
                        double ne = Error(np, nq, tasa, w, an);
                        if (ne < e) { e = ne; p = np; q = nq; mejor = true; }
                    }
                if (!mejor) paso *= 0.5;
            }
            double k = (1 - p) / (1 - q);
            return new double[] { k, -k * q, -p };   // b0, b1, a1 (y = b0 x + b1 x1 - a1 y1)
        }
        internal static double Db(int tasa, double hz)
        {
            double[] c = Coef(tasa); double w = 2 * Math.PI * hz / tasa;
            double nr = c[0] + c[1] * Math.Cos(w), ni = -c[1] * Math.Sin(w), dr = 1 + c[2] * Math.Cos(w), di = -c[2] * Math.Sin(w);
            return 10 * Math.Log10((nr * nr + ni * ni) / (dr * dr + di * di));
        }
        public WaveFormat WaveFormat { get { return src.WaveFormat; } }
        System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // NAudio 3 (Puente.cs)   // (30-11-2026, rendimiento) el delegado guardado en un campo: sin reservar uno por lectura
        public int Read(float[] buffer, int offset, int count)
        {
            if (!empezo) { empezo = true; RocolaOsDesEnfasis a = anterior; anterior = null; if (a != null && a.tasa == tasa) { xl = a.xl; yl = a.yl; xr = a.xr; yr = a.yr; } }
            int n = src.Read(buffer, offset, count);
            int fin = offset + (n & ~1);
            for (int i = offset; i < fin; i += 2)
            {
                double l = buffer[i], r = buffer[i + 1];
                double ol = b0 * l + b1 * xl - a1 * yl; xl = l; yl = ol;
                double or = b0 * r + b1 * xr - a1 * yr; xr = r; yr = or;
                buffer[i] = (float)ol; buffer[i + 1] = (float)or;
            }
            if (Math.Abs(yl) < 1e-30) yl = 0; if (Math.Abs(yr) < 1e-30) yr = 0;
            return n;
        }
        public void Sigue(IRocolaOsPieza a) { RocolaOsDesEnfasis p = a as RocolaOsDesEnfasis; if (p != null && !ReferenceEquals(p, this)) anterior = p; }
    }

    // ------------------------------------------------------------------ P5: el mono metido en estereo
    internal sealed class RocolaOsMonoFijo : IRocolaOsPieza
    {
        private readonly ISampleProvider src;
        internal RocolaOsMonoFijo(ISampleProvider s) { src = s; }
        public WaveFormat WaveFormat { get { return src.WaveFormat; } }
        System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // NAudio 3 (Puente.cs)   // (30-11-2026, rendimiento) el delegado guardado en un campo: sin reservar uno por lectura
        public int Read(float[] buffer, int offset, int count)
        {
            int n = src.Read(buffer, offset, count);
            int fin = offset + (n & ~1);
            for (int i = offset; i < fin; i += 2) { float m = 0.5f * (buffer[i] + buffer[i + 1]); buffer[i] = m; buffer[i + 1] = m; }
            return n;
        }
        public void Sigue(IRocolaOsPieza anterior) { }
    }

    // ------------------------------------------------------------------ P11: el paso alto fijo de 20 Hz
    internal sealed class RocolaOsSubsonico : IRocolaOsPieza
    {
        internal const double Hz = 20.0;
        private readonly ISampleProvider src;
        private readonly int tasa;
        private readonly double[] c = new double[10];
        private readonly double[] st = new double[8];   // por canal: los dos biquads (forma transpuesta II: dos estados cada uno)
        private volatile RocolaOsSubsonico anterior;
        private bool empezo;
        internal RocolaOsSubsonico(ISampleProvider s)
        {
            src = s; tasa = s.WaveFormat.SampleRate;
            Biquad(0.54119610, 0); Biquad(1.30656296, 5);
        }
        private void Biquad(double q, int o)
        {
            double w = 2 * Math.PI * Hz / tasa, al = Math.Sin(w) / (2 * q), cs = Math.Cos(w), a0 = 1 + al;
            c[o] = (1 + cs) / 2 / a0; c[o + 1] = -(1 + cs) / a0; c[o + 2] = (1 + cs) / 2 / a0; c[o + 3] = -2 * cs / a0; c[o + 4] = (1 - al) / a0;
        }
        internal static double Db(int tasa, double hz)
        {
            RocolaOsSubsonico p = new RocolaOsSubsonico(new Nada(tasa));
            double w = 2 * Math.PI * hz / tasa, d = 0;
            for (int o = 0; o < 10; o += 5) d += EcualizadorDueno.MagDb(new double[] { p.c[o], p.c[o + 1], p.c[o + 2], p.c[o + 3], p.c[o + 4] }, 0, w);
            return d;
        }
        private sealed class Nada : ISampleProvider
        {
            private readonly WaveFormat f; internal Nada(int t) { f = WaveFormat.CreateIeeeFloatWaveFormat(t, 2); }
            public WaveFormat WaveFormat { get { return f; } }
            public int Read(Span<float> d) { return 0; }
        }
        public WaveFormat WaveFormat { get { return src.WaveFormat; } }
        System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // NAudio 3 (Puente.cs)   // (30-11-2026, rendimiento) el delegado guardado en un campo: sin reservar uno por lectura
        public int Read(float[] buffer, int offset, int count)
        {
            if (!empezo) { empezo = true; RocolaOsSubsonico a = anterior; anterior = null; if (a != null && a.tasa == tasa) Array.Copy(a.st, st, st.Length); }
            int n = src.Read(buffer, offset, count);
            int fin = offset + (n & ~1);
            for (int i = offset; i < fin; i += 2)
                for (int ch = 0; ch < 2; ch++)
                {
                    double x = buffer[i + ch]; int e = ch * 4;
                    double y = c[0] * x + st[e]; st[e] = c[1] * x - c[3] * y + st[e + 1]; st[e + 1] = c[2] * x - c[4] * y;
                    double y2 = c[5] * y + st[e + 2]; st[e + 2] = c[6] * y - c[8] * y2 + st[e + 3]; st[e + 3] = c[7] * y - c[9] * y2;
                    buffer[i + ch] = (float)y2;
                }
            for (int k = 0; k < st.Length; k++) if (Math.Abs(st[k]) < 1e-30) st[k] = 0;
            return n;
        }
        public void Sigue(IRocolaOsPieza a) { RocolaOsSubsonico p = a as RocolaOsSubsonico; if (p != null && !ReferenceEquals(p, this)) anterior = p; }
    }

    // lo que la primera pasada de la medida junta (la revision de los cuadros y lo que sale del descompresor)
    internal sealed class RocolaOsMedidaCruda
    {
        internal RocolaOsInfoMp3 Info;
        internal RocolaOsRevisaMp3 Rev;
        internal RocolaOsAnalisisMp3 Ana;
        // (la 64, medir con menos procesador) En cuanto la primera pasada ya sabe que habra otra (un cuadro roto, o la descarga cortada: la ficha lleva tapa y
        // RocolaOsFichaCambia pide la segunda), lo que midan la cadena y el medidor en esta se va a tirar: se deja de calcular y solo se sigue leyendo (la revision,
        // el analisis y lo crudo, que si valen). PuedeSaltar: solo RocolaOsMideCancion; Saltada: paso (y entonces la segunda se hace siempre).
        internal bool PuedeSaltar, Saltada;
        internal bool SegundaSegura()
        {
            if (Ana == null || Ana.Muestras <= 0) return false;
            if (Info != null && Info.EsMp3 && Info.Cortada) return true;
            return Rev != null && Rev.Cuadros > 0 && Rev.Tramos.Count > 0 && Rev.Tramos[0] < Ana.Muestras;   // (antes del final: Junta no lo quita)
        }
    }

    public partial class Form1
    {
        // LOS ARREGLOS NUEVOS en su sitio (detras de los de XP): el des-enfasis en las dos; el mono y el paso alto de 20 Hz, en la A
        internal static ISampleProvider RocolaOsArreglosNuevos(RocolaOsReceta r, ISampleProvider x)
        {
            RocolaOsArreglosMp3 a = r != null ? r.Mp3 : null;
            if (a == null || !a.Algo) return x;
            if (a.Enfasis) x = r.Anota(new RocolaOsDesEnfasis(x));
            if (r.Cadena == 'A')
            {
                if (a.Mono) x = r.Anota(new RocolaOsMonoFijo(x));
                if (a.Subsonico) x = r.Anota(new RocolaOsSubsonico(x));
            }
            return x;
        }
        // LOS DE UNA CANCION AL ARMARLA (hilo de la pantalla): los de su ficha; sin ficha, solo el des-enfasis de su cabecera (no hace falta medir)
        internal static RocolaOsArreglosMp3 RocolaOsArreglosDe(string ruta)
        {
            if (ruta == null || ruta.StartsWith("spotify:", StringComparison.Ordinal)) return null;
            RocolaOsFicha f = RocolaOsFichas.Valida(ruta);
            if (f != null) return f.Arreglos();
            if (!ruta.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase)) return null;
            int e = RocolaOsInfoMp3.EnfasisDe(ruta);
            return e == 1 ? new RocolaOsArreglosMp3 { Enfasis = true } : null;
        }
        internal static string RocolaOsTapaTexto(RocolaOsTapa t)
        {
            return t == null || t.Nada ? "" : ", tapa de sus cuadros rotos (" + t.Tramos + " tramos" + (t.ConCorte ? " y el fundido del corte" : "") + ")";
        }
        // (28-11-2026, la fase 2 del borrado de la cadena vieja: CADENA_NUEVA.md, «Lo que la nueva necesita antes de borrar», puntos 1-3)
        // EL ZUMBIDO de una cancion: el que encontro la medida nueva en lo crudo (su ficha) y, si aun no se mide, el del repaso de XP (ZumbidoDe)
        private int RocolaOsZumbidoDe(string ruta)
        {
            RocolaOsFicha f = ruta != null && !ruta.StartsWith("spotify:", StringComparison.Ordinal) ? RocolaOsFichas.Valida(ruta) : null;
            if (f != null && f.ZumbidoHz >= 0) return f.ZumbidoHz;
            return ZumbidoDe(ruta);
        }
        // EL MAPA DE SILENCIOS de la medida nueva (la ficha; si no, la medida A o la B de este archivo): g510 (Codigo/SinSilencios.cs, MapaDe) lo mira
        // antes que el de XP. SIN mirar el archivo (sin su sello), como el mapa de XP: lo pide la pantalla en cada cuadro por cada una de la cola
        // (SegundosQueSuenan) y quien lo usa ya comprueba que la duracion sea la medida (MapaSilencios.DeEsteArchivo)
        internal static bool RocolaOsMapaNuevo(string ruta, out MapaSilencios m)
        {
            m = MapaSilencios.Mudo(0f);
            if (ruta == null || ruta.StartsWith("spotify:", StringComparison.Ordinal)) return false;
            RocolaOsFicha f = RocolaOsFichas.Busca(ruta);
            if (f != null && f.Alg == RocolaOsFicha.Algoritmo && f.ConSilencios) { m = f.Silencios; return true; }
            for (int i = 0; i < 2; i++)
            {
                RocolaOsMedidaNueva x = RocolaOsMedidaTabla.Busca(ruta, i == 0 ? 'A' : 'B');
                if (x != null && x.ConSilencios) { m = x.Silencios; return true; }
            }
            return false;
        }
        // DONDE EMPIEZA Y ACABA DE VERDAD (la medida A; si no, la B): la frontera continua de un disco en la sustitucion invisible
        internal static bool RocolaOsUtilesNuevos(string ruta, out float inicio, out float fin)
        {
            inicio = fin = float.NaN;
            if (ruta == null) return false;
            for (int i = 0; i < 2; i++)
            {
                RocolaOsMedidaNueva x = RocolaOsMedidaTabla.Valida(ruta, i == 0 ? 'A' : 'B');
                if (x == null || x.Alg != RocolaOsMedidaNueva.Algoritmo) continue;
                if (x.Muda) { inicio = float.MaxValue; fin = 0f; return true; }   // (muda: ni empieza ni acaba con musica)
                if (!float.IsNaN(x.InicioUtil) && !float.IsNaN(x.FinUtil)) { inicio = x.InicioUtil; fin = x.FinUtil; return true; }
            }
            return false;
        }

        // (28-11-2026, punto 5 de la fase 2: «lo que aun no se midio») LA B SIN MEDIR. Lo que se estima (la integrada de XP, el ReplayGain, la LAME, el
        // K-RMS) es la sonoridad de la cancion SIN la cadena: para la A casi igual, pero la B (mono, paso alto, la curva del billar) la mueve 1-3 dB.
        // Si la cancion ya tiene su medida A, se parte de ella (mas precisa que todo lo de XP); y en las dos se le suma lo que la B le hace a una
        // cancion media: la mediana de (B - A) de las que ya tienen las dos medidas (5 o mas; en la sonoridad, y en el pico solo si sube). Sin
        // bastantes, como estaba.
        internal const int RocolaOsParesMinimo = 5;
        // (la 59, rendimiento) la primera vez se cuenta ahi mismo; despues se usa la ultima hecha y la nueva va en un hilo de fondo (recorre toda la
        // tabla buscando parejas, y esto se pide al armar cada cancion sin medir)
        private sealed class RocolaOsPares { internal int N; internal double Dl, Dtp; internal bool Parcial; }
        private static readonly object rocolaOsParesCerrojo = new object();
        private static RocolaOsPares rocolaOsPares;
        private static int rocolaOsParesVersion = -1, rocolaOsParesCalculando;
        private static long rocolaOsParesNoAntes;
        private static RocolaOsPares RocolaOsCuentaPares()
        {
            List<double> ls = new List<double>(), ts = new List<double>();
            int vistas = 0;
            foreach (RocolaOsMedidaNueva b in RocolaOsMedidaTabla.Todas('B'))
            {
                RocolaOsCuentasParejas.Respira(++vistas);
                if (b.Ruta == null || b.Ruta.StartsWith("spotify:", StringComparison.Ordinal)) continue;
                RocolaOsMedidaNueva a = RocolaOsMedidaTabla.Busca(b.Ruta, 'A');
                if (a == null || a.Alg != RocolaOsMedidaNueva.Algoritmo || a.Muda || a.Largo != b.Largo || a.Escrita != b.Escrita) continue;
                ls.Add(b.Lufs - a.Lufs); ts.Add(b.TpDb - a.TpDb);
            }
            return new RocolaOsPares
            {
                N = ls.Count,
                Dl = ls.Count >= RocolaOsParesMinimo ? RocolaOsMediana(ls) : 0,
                Dtp = ts.Count >= RocolaOsParesMinimo ? Math.Max(0, RocolaOsMediana(ts)) : 0,
                Parcial = !RocolaOsMedidaTabla.Cargada
            };
        }
        // (la 59) la primera cuenta, hecha por el hilo que leyo la tabla, sin el cerrojo mientras cuenta
        internal static void RocolaOsDiferenciaBAdelanta()
        {
            RocolaOsPares p = Volatile.Read(ref rocolaOsPares);
            if (p != null && !p.Parcial) return;
            int v = Volatile.Read(ref RocolaOsMedidaTabla.Version);
            RocolaOsPares n = RocolaOsCuentaPares();
            lock (rocolaOsParesCerrojo)
            {
                p = Volatile.Read(ref rocolaOsPares);
                if (p != null && !p.Parcial) return;
                Volatile.Write(ref rocolaOsPares, n); rocolaOsParesVersion = v;
            }
        }
        internal static int RocolaOsDiferenciaB(out double dl, out double dtp)
        {
            lock (rocolaOsParesCerrojo)
            {
                int v = Volatile.Read(ref RocolaOsMedidaTabla.Version);
                RocolaOsPares p = Volatile.Read(ref rocolaOsPares);
                if (p == null || (p.Parcial && RocolaOsMedidaTabla.Cargada && Volatile.Read(ref rocolaOsParesCalculando) == 0))
                {
                    p = RocolaOsCuentaPares();
                    Volatile.Write(ref rocolaOsPares, p); rocolaOsParesVersion = v;
                }
                else if (v != rocolaOsParesVersion && Environment.TickCount64 >= Interlocked.Read(ref rocolaOsParesNoAntes)
                    && Interlocked.CompareExchange(ref rocolaOsParesCalculando, 1, 0) == 0)
                {
                    rocolaOsParesVersion = v;
                    RocolaOs.Hilo("cadena-nueva-pares", delegate
                    {
                        try { RocolaOsCuentasParejas.Empieza(); Volatile.Write(ref rocolaOsPares, RocolaOsCuentaPares()); }
                        catch (Exception ex)
                        {
                            Interlocked.Exchange(ref rocolaOsParesNoAntes, Environment.TickCount64 + 60000); rocolaOsParesVersion = -2;
                            RocolaOs.Falla(RocolaOsCadenasNuevas.Nombre, "comparar las medidas A y B", ex);
                        }
                        finally { Volatile.Write(ref rocolaOsParesCalculando, 0); }
                    });
                }
                dl = p.Dl; dtp = p.Dtp;
                return p.N;
            }
        }
        private static void RocolaOsEstimaParaB(RocolaOsReceta r, string ruta, ref double l, ref double tp, ref string como, bool yaDeB = false)
        {
            if (r == null || r.Cadena != 'B') return;
            double dl, dtp;
            RocolaOsMedidaNueva a = ruta != null ? RocolaOsMedidaTabla.Valida(ruta, 'A') : null;
            bool conA = a != null && a.Alg == RocolaOsMedidaNueva.Algoritmo && !a.Muda;
            if (!conA && yaDeB) return;   // (la 59: sin su A y ya de la B no hay nada que sumar: ni contar las parejas)
            int n = RocolaOsDiferenciaB(out dl, out dtp);
            bool hay = n >= RocolaOsParesMinimo;
            if (conA)
            {
                l = a.Lufs + dl; tp = a.TpDb + dtp + (hay ? 1.0 : RocolaOsEstimaPicoDb);
                como = "su medida A " + a.Lufs.ToString("0.0", CultureInfo.InvariantCulture) + " LUFS, " + a.TpDb.ToString("0.0", CultureInfo.InvariantCulture) + " dBTP"
                    + (hay ? " y lo que la B le hace a una media (mediana de " + n + ": " + dl.ToString("+0.0;-0.0", CultureInfo.InvariantCulture) + " LU, pico +" + dtp.ToString("0.0", CultureInfo.InvariantCulture) + ") + 1 dB" : " + 3 dB de pico (aun sin bastantes con la A y la B)");
                return;
            }
            if (!hay || yaDeB) return;   // (4-12-2026) yaDeB: lo aprendido ya sale de medidas de la B, que ya cuentan lo que la B le hace
            l += dl; tp += dtp;
            como += "; para la B, " + dl.ToString("+0.0;-0.0", CultureInfo.InvariantCulture) + " LU y pico +" + dtp.ToString("0.0", CultureInfo.InvariantCulture) + " (mediana de " + n + " con la A y la B)";
        }
        // (28-11-2026, punto 5) SPOTIFY LA PRIMERA VEZ CON SU PROPIA MEDIDA DE XP: si rocola_spotify_niveles.txt tiene ESA cancion por su id, su LKFS y
        // su pico + 2 dB (mas precisa que la mediana), hasta que la medida nueva la mida en vivo; con la B, lo de arriba
        private static bool RocolaOsSpotifySuya(RocolaOsReceta r, out double l, out double tp, out string como)
        {
            l = tp = 0; como = null;
            string id = r != null ? RocolaOsSpotifyNivela.IdDe(r.Ruta ?? "") : null;
            RocolaOsSpotifyNivela.Medida m;
            if (id == null || !RocolaOsSpotifyNivela.Tabla.TryGetValue(id, out m) || m == null) return false;
            if (float.IsNaN(m.Lkfs) || float.IsInfinity(m.Lkfs) || m.Lkfs < -60f || float.IsNaN(m.PicoDb) || float.IsInfinity(m.PicoDb)) return false;
            l = m.Lkfs; tp = m.PicoDb + 2.0;
            como = "la suya medida por XP: " + l.ToString("0.0", CultureInfo.InvariantCulture) + " LKFS, pico " + m.PicoDb.ToString("0.0", CultureInfo.InvariantCulture) + " + 2 dB";
            RocolaOsEstimaParaB(r, r.Ruta, ref l, ref tp, ref como);
            return true;
        }

        internal static string RocolaOsArreglosTexto(RocolaOsReceta r)
        {
            RocolaOsArreglosMp3 a = r != null ? r.Mp3 : null;
            if (a == null || !a.Algo) return "";
            return "; " + (a.Enfasis ? "des-enfasis " : "") + (a.Mono && r.Cadena == 'A' ? "mono " : "") + (a.Subsonico && r.Cadena == 'A' ? "paso alto de 20 Hz" : "");
        }

        // P10: LA ESTIMACION DE LA ETIQUETA de una cancion nunca medida: el ReplayGain 2 de un TXXX (REPLAYGAIN_TRACK_GAIN, referencia -18 LUFS,
        // y su pico + 1,5 dB) o, con 'lame', el ReplayGain de pista de la etiqueta LAME (el de 89 dB, que queda casi igual: exp/e0, a 1,6 dB) con
        // su pico + 3 dB; sin pico, +3 dBTP supuestos. false si el MP3 no trae ninguno.
        internal const double RocolaOsRg2PicoDb = 1.5, RocolaOsLamePicoDb = 3.0;
        internal static bool RocolaOsEstimaEtiqueta(string ruta, bool lame, out double l, out double tp, out string como)
        {
            l = double.NaN; tp = RocolaOsEstimaPicoDb; como = null;
            if (ruta == null || !ruta.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase)) return false;
            RocolaOsInfoMp3 i = RocolaOsInfoMp3.LeeCabeza(ruta);
            if (!i.EsMp3) return false;
            if (!lame && !double.IsNaN(i.Rg2Db))
            {
                l = -18.0 - i.Rg2Db;
                bool p = !double.IsNaN(i.Rg2Pico);
                if (p) tp = 20.0 * Math.Log10(i.Rg2Pico) + RocolaOsRg2PicoDb;
                como = "el ReplayGain del MP3 (" + RocolaOsD1(l) + " LUFS" + (p ? ", su pico " + RocolaOsD1(tp - RocolaOsRg2PicoDb) + (RocolaOsDudas59.Va ? " + 1.5 dB" : " + 1,5 dB") : ", +3 dBTP supuestos") + ")";
                return true;
            }
            if (lame && !double.IsNaN(i.RadioRgDb))
            {
                l = -18.0 - i.RadioRgDb;
                bool p = !double.IsNaN(i.PicoLame);
                if (p) tp = 20.0 * Math.Log10(i.PicoLame) + RocolaOsLamePicoDb;
                como = "el ReplayGain de la etiqueta LAME (" + RocolaOsD1(l) + " LUFS" + (p ? ", su pico " + RocolaOsD1(tp - RocolaOsLamePicoDb) + " + 3 dB" : ", +3 dBTP supuestos") + ")";
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ LA FICHA, de la primera pasada (hilo de la medida)
        internal static RocolaOsFicha RocolaOsArmaFicha(string ruta, long largo, long creada, long escrita, RocolaOsMedidaCruda cr, RocolaOsMedidaNueva crudo)
        {
            RocolaOsFicha f = new RocolaOsFicha { Ruta = ruta, Largo = largo, Creada = creada, Escrita = escrita, Unix = DateTimeOffset.UtcNow.ToUnixTimeSeconds() };
            RocolaOsInfoMp3 info = cr != null ? cr.Info : null;
            RocolaOsRevisaMp3 rev = cr != null ? cr.Rev : null;
            RocolaOsAnalisisMp3 ana = cr != null ? cr.Ana : null;
            if (crudo != null) { f.CanalMudo = crudo.CanalMudo; f.Invertido = crudo.Invertido; f.ContinuaL = crudo.ContinuaL; f.ContinuaR = crudo.ContinuaR; }
            long muestras = ana != null ? ana.Muestras : 0;
            int tasa = rev != null && rev.Tasa > 0 ? rev.Tasa : info != null && info.EsMp3 ? info.Primero.Tasa : 0;
            if (info != null && info.EsMp3)
            {
                f.Mp3 = true; f.Clave = info.Clave ?? "-";
                f.Codificador = info.Codificador.Length > 0 ? info.Codificador : info.Marca == "iTunSMPB" ? "iTunes" : "-";
                f.Ajuste = info.Ajuste.Length > 0 ? info.Ajuste : "-";
                f.SinMarcas = info.Marca == null;
                f.Cortada = info.Cortada;
                f.Enfasis = info.Enfasis;
                f.CrcMusica = info.RevisaCrcMusica(ruta);
            }
            if (rev != null && rev.Cuadros > 0)
            {
                f.Version = rev.Version; f.Tasa = rev.Tasa; f.Canales = rev.Canales;
                f.Kbps = rev.KbpsMedio(tasa > 0 ? muestras / (double)tasa : 0); f.Vbr = rev.Vbr;
                f.Modos = (rev.PorModo[0] > 0 ? 1 : 0) | (rev.ConMs > 0 ? 2 : 0) | (rev.ConIntensidad > 0 ? 4 : 0) | (rev.PorModo[2] > 0 ? 8 : 0) | (rev.PorModo[3] > 0 ? 16 : 0)
                    | (rev.PorModo[1] > 0 && rev.ConMs == 0 && rev.ConIntensidad == 0 ? 1 : 0);
                long mx = 0; int emx = 0; for (int e = 0; e < 4; e++) if (rev.PorEnfasis[e] > mx) { mx = rev.PorEnfasis[e]; emx = e; }
                f.Enfasis = emx;
                f.CuadrosMalos = (int)Math.Min(int.MaxValue, rev.Malos); f.CrcCon = (int)Math.Min(int.MaxValue, rev.CrcCon); f.CrcMal = (int)Math.Min(int.MaxValue, rev.CrcMal);
                RocolaOsHuecosMp3 lec = rev.Lector;
                bool lame = f.Codificador.StartsWith("LAME", StringComparison.Ordinal);   // (ffmpeg dice «Lavc» con LAME o con shine dentro: no cuenta)
                f.SinCortos = lec.Granulos >= 2000 && lec.GranulosVentana == 0 && !lame;
                // el corte del codificador y su parpadeo (la ultima linea con algo de cada granulo largo, como exp/e9 pero del propio MP3)
                long tot = 0; foreach (int v in lec.HistUltima) tot += v;
                if (tot >= 200 && lec.TasaActual > 0)
                {
                    double hzl = lec.TasaActual / 2.0 / 576.0;
                    long acum = 0; int p90 = 0;
                    for (int k = 0; k <= 576; k++) { acum += lec.HistUltima[k]; if (acum >= 0.9 * tot) { p90 = k; break; } }
                    f.CorteMp3Hz = (float)(p90 * hzl);
                    f.ParpadeoPct = (float)(100.0 * lec.SaltosUltima / tot);   // (granulos seguidos con el corte 1,5 kHz o mas lejos: exp/e9)
                }
                if (lec.Candidatas >= RocolaOsHuecos.CandidatasMin) f.HuecosDb = (float)lec.RellenoDb;
            }
            else if (tasa <= 0 && ana != null) tasa = 0;
            if (ana != null)
            {
                if (f.Tasa <= 0) f.Tasa = tasa;
                if (f.Cortada && muestras > 0) f.Fin = muestras;
                // los tramos rotos: los de los cuadros (exactos) y los de lo que sale (el detector de granulos), juntos si quedan a menos de 20 ms
                List<long> deCuadros = rev != null ? rev.Tramos : new List<long>();
                int g; List<long> deGranulos = ana.Tramos(out g);
                int junta = Math.Max(1, (int)Math.Round(0.020 * Math.Max(8000, tasa)));
                List<long> todos = Junta(deCuadros, deGranulos, junta, muestras);
                long tapado = 0; for (int i = 0; i + 1 < todos.Count; i += 2) tapado += todos[i + 1] - todos[i];
                if (todos.Count / 2 > RocolaOsFicha.TapaMaxTramos || (muestras > 0 && tapado > RocolaOsFicha.TapaMaxFraccion * muestras))
                {   // demasiado: lo de los granulos no se tapa (puede ser la musica); lo de los cuadros, si cabe
                    todos = Junta(deCuadros, new List<long>(), junta, muestras);
                    if (todos.Count / 2 > RocolaOsFicha.TapaMaxTramos) todos.RemoveRange(2 * RocolaOsFicha.TapaMaxTramos, todos.Count - 2 * RocolaOsFicha.TapaMaxTramos);
                }
                f.Tramos = todos;
                // lo de abajo, sin lo roto (un estallido no es retumbe ni agudos)
                ana.Excluye(todos);
                f.CorteHz = (float)ana.CorteHz; f.HuecosPct = (float)ana.HuecosPct;
                float pe; f.PreEco = ana.PreEco(out pe); f.PreEcoMs = float.IsNaN(pe) ? -1 : pe;
                f.LadoDb = (float)ana.LadoDb; f.SubDb = (float)ana.SubDb; f.ConAna = true;
                bool suena = ana.EnergiaCentro > 1e-9;
                f.Mono = ana.Canales == 2 && suena && f.LadoDb <= RocolaOsFicha.MonoLadoDb && f.CanalMudo < 0 && !f.Invertido;
                f.Subsonico = suena && f.SubDb >= RocolaOsFicha.SubDbMin;
            }
            f.Falso = f.Mp3 && f.Kbps >= RocolaOsFicha.FalsoKbps
                && ((f.CorteHz > 100 && f.CorteHz < RocolaOsFicha.FalsoCorteHz) || f.HuecosPct >= RocolaOsFicha.FalsoHuecosPct);
            return f;
        }
        private static List<long> Junta(List<long> a, List<long> b, int junta, long muestras)
        {
            List<KeyValuePair<long, long>> l = new List<KeyValuePair<long, long>>();
            for (int i = 0; i + 1 < a.Count; i += 2) l.Add(new KeyValuePair<long, long>(a[i], a[i + 1]));
            for (int i = 0; i + 1 < b.Count; i += 2) l.Add(new KeyValuePair<long, long>(b[i], b[i + 1]));
            l.Sort((x, y) => x.Key.CompareTo(y.Key));
            List<long> r = new List<long>();
            foreach (KeyValuePair<long, long> t in l)
            {
                long x = Math.Max(0, t.Key), z = muestras > 0 ? Math.Min(muestras, t.Value) : t.Value;
                if (z <= x) continue;
                int c = r.Count;
                if (c >= 2 && x <= r[c - 1] + junta) { if (z > r[c - 1]) r[c - 1] = z; continue; }
                r.Add(x); r.Add(z);
            }
            return r;
        }
        // ¿la segunda pasada? lo que cambia lo que sale para esta cadena (los tramos y el fundido, el mono y el paso alto solo en la A)
        internal static bool RocolaOsFichaCambia(RocolaOsFicha f, char cadena, RocolaOsArreglosMp3 puestos)
        {
            if (f == null) return false;
            if (f.TapaAlgo) return true;
            RocolaOsArreglosMp3 a = f.Arreglos();
            bool enf = puestos != null && puestos.Enfasis;
            if (a.Enfasis != enf) return true;
            if (cadena == 'A' && (a.Mono != (puestos != null && puestos.Mono) || a.Subsonico != (puestos != null && puestos.Subsonico))) return true;
            return false;
        }
        // LA OJEADA (para no pasar dos veces): los primeros 30 s decodificados, sin cadena, dicen si la cancion parece mono metido en estereo o con
        // retumbe bajo 20 Hz; la primera pasada ya los lleva puestos (en la A) y solo si la cancion entera dice otra cosa se pasa otra vez.
        internal const double OjeadaSeg = 30.0;
        internal static void RocolaOsOjeada(string ruta, RocolaOsFicha provisional, char cadena)
        {
            if (cadena != 'A' || !ruta.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase)) return;
            RocolaOsFuenteFlotante f = null;
            try
            {
                f = new RocolaOsFuenteFlotante(ruta, false, false);
                int tasa = f.WaveFormat.SampleRate, ch = f.WaveFormat.Channels;
                if (ch != 2) return;
                RocolaOsAnalisisMp3 a = new RocolaOsAnalisisMp3(tasa, ch, false);
                float[] b = new float[8192];
                long quiero = (long)(OjeadaSeg * tasa) * ch, leidas = 0; int n;
                while (leidas < quiero && (n = f.Read(b, 0, b.Length)) > 0) { a.Procesa(b, 0, n); leidas += n; }
                a.Excluye(null);
                if (a.EnergiaCentro <= 1e-9) return;
                provisional.Mono = a.LadoDb <= RocolaOsFicha.MonoLadoDb;   // (si la cancion entera dice otra cosa, otra pasada: sale bien igual)
                provisional.Subsonico = a.SubDb >= RocolaOsFicha.SubDbMin;
            }
            catch { }
            finally { if (f != null) { try { f.Dispose(); } catch { } } }
        }
    }
}
