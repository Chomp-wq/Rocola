// ROCOLA OS (la 55, TEC): LAS SENALES Y SU ANALISIS de las herramientas del equipo (RocolaOs.TecnicasC.cs). Todo puro (sin Form1, sin ajustes, sin tarjeta):
//   LOS CLICS (tecnica 9): 8 parejas; en cada una un chirrido corto (1,5 a 6 kHz, 8 ms) SOLO por la izquierda y, 0,5 s despues, el mismo SOLO por la derecha;
//     una pareja cada 2 s. El dueno lo graba con el celular donde se sientan los clientes: en la grabacion, la separacion de cada pareja menos 0,5 s es lo que
//     la zona de la derecha llega tarde (o pronto, si sale negativa) a ese lugar. El retraso que se propone es ese, en el canal que llega primero (el de la zona
//     mas cercana), de 0,5 en 0,5 ms y hasta 40 ms.
//   LAS RAFAGAS (tecnica 10): dos chirridos de marca (1 y 2 s) y 14 escalones de 2,5 s: en cada uno una rafaga de 80 Hz y, 1 s despues, una de 1 kHz, de 0,5 s
//     y con el pico de la de 1 kHz en -18, -17... -5 dBFS (la de 80 Hz va 10 dB por debajo: a ese nivel era 16 a 23 dB mas fuerte que lo mas fuerte de la musica) (sube 1 dB en cada escalon). La grabacion dice donde empieza la distorsion (los armonicos de la rafaga de 1 kHz contra
//     el ruido del lugar) o donde el nivel deja de subir; sin grabacion, el dueno dice desde que escalon sono mal.
//   LOS TONOS (tecnica 11): 80, 100 y 125 Hz, 3 s cada uno con 1 s de silencio, todos a -24 dBFS de pico (la 59: menos de 80 Hz no se propone y a -12 eran de 10 a 30 dB de mas). SIN grabacion: el microfono de un celular
//     no mide por debajo de unos 100 Hz, y lo que importa es lo que OYE el dueno.
// Siempre por la salida nueva sola (SalidaNueva.EmpiezaPrueba, con el volumen del dueno puesto: es lo que pide el encargo).
using System;
using System.Collections.Generic;
using System.Globalization;
using NAudio.Wave;

namespace Rocola
{
    internal sealed class RocolaOsTecnicasFuente : ISampleProvider
    {
        private readonly float[] x; private int pos;
        private readonly WaveFormat f = WaveFormat.CreateIeeeFloatWaveFormat(SalidaNueva.Tasa, 2);
        internal RocolaOsTecnicasFuente(float[] estereo) { x = estereo; }
        public WaveFormat WaveFormat { get { return f; } }
        public int Read(Span<float> d)
        {
            int n = Math.Min(d.Length & ~1, x.Length - pos);
            if (n <= 0) return 0;
            new ReadOnlySpan<float>(x, pos, n).CopyTo(d); pos += n; return n;
        }
    }

    internal static class RocolaOsTecnicasSenal
    {
        internal const int Tasa = SalidaNueva.Tasa;
        // ---- el chirrido
        internal const double ChirpSeg = 0.008, ChirpDesde = 1500.0, ChirpHasta = 6000.0;
        internal static float[] Chirp(int tasa)
        {
            int n = (int)Math.Round(ChirpSeg * tasa);
            float[] h = new float[n];
            double k = (ChirpHasta - ChirpDesde) / ChirpSeg;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / tasa, w = 0.5 - 0.5 * Math.Cos(2 * Math.PI * (i + 0.5) / n);
                h[i] = (float)(w * Math.Sin(2 * Math.PI * (ChirpDesde * t + 0.5 * k * t * t)));
            }
            return h;
        }
        // ---- los clics
        internal const int Parejas = 8;
        internal const double ClicInicio = 1.0, ClicCada = 2.0, ClicSepara = 0.5, ClicAmp = 0.35;
        internal static double ClicsSegundos { get { return ClicInicio + Parejas * ClicCada; } }
        internal static float[] Clics()
        {
            float[] y = new float[(int)((ClicsSegundos + 0.5) * Tasa) * 2], h = Chirp(Tasa);
            for (int p = 0; p < Parejas; p++)
            {
                int a = (int)Math.Round((ClicInicio + p * ClicCada) * Tasa), b = (int)Math.Round((ClicInicio + p * ClicCada + ClicSepara) * Tasa);
                for (int i = 0; i < h.Length; i++) { y[(a + i) * 2] += h[i] * (float)ClicAmp; y[(b + i) * 2 + 1] += h[i] * (float)ClicAmp; }
            }
            return y;
        }
        // ---- las rafagas
        internal const int Escalones = 14;
        internal const double Marca1 = 1.0, Marca2 = 2.0, EscaloInicio = 4.0, EscaloCada = 2.5, RafagaSeg = 0.5, Rafaga1kDesde = 1.0, BordeSeg = 0.01, NivelPrimero = -18.0, Rafaga80Db = -10.0;
        internal static double NivelDelEscalon(int i) { return NivelPrimero + i; }
        internal static double RafagasSegundos { get { return EscaloInicio + Escalones * EscaloCada; } }
        internal static float[] Rafagas()
        {
            float[] y = new float[(int)((RafagasSegundos + 0.5) * Tasa) * 2], h = Chirp(Tasa);
            for (int m = 0; m < 2; m++)
            {
                int a = (int)Math.Round((m == 0 ? Marca1 : Marca2) * Tasa);
                for (int i = 0; i < h.Length; i++) { y[(a + i) * 2] += h[i] * 0.5f; y[(a + i) * 2 + 1] += h[i] * 0.5f; }
            }
            for (int e = 0; e < Escalones; e++)
            {
                double amp = Math.Pow(10.0, NivelDelEscalon(e) / 20.0);
                Rafaga(y, EscaloInicio + e * EscaloCada, 80.0, amp * Math.Pow(10.0, Rafaga80Db / 20.0));
                Rafaga(y, EscaloInicio + e * EscaloCada + Rafaga1kDesde, 1000.0, amp);
            }
            return y;
        }
        private static void Rafaga(float[] y, double desde, double hz, double amp)
        {
            int a = (int)Math.Round(desde * Tasa), n = (int)Math.Round(RafagaSeg * Tasa), b = (int)Math.Round(BordeSeg * Tasa);
            for (int i = 0; i < n; i++)
            {
                double env = i < b ? 0.5 - 0.5 * Math.Cos(Math.PI * i / b) : i >= n - b ? 0.5 - 0.5 * Math.Cos(Math.PI * (n - i) / b) : 1.0;
                float v = (float)(amp * env * Math.Sin(2 * Math.PI * hz * i / Tasa));
                y[(a + i) * 2] += v; y[(a + i) * 2 + 1] += v;
            }
        }
        // el escalon (1..14) que se apunta al apretar «¡Ya raspa!» en el segundo s: la mano llega tarde (flechas o telefono), asi que hasta que la rafaga de 1 kHz
        // del nuevo sono y paso un rato todavia cuenta el anterior: ante la duda, el mas bajo (0: ninguno)
        internal const double ReaccionSeg = 1.5;
        internal static int EscalonQueRaspo(double s)
        {
            if (s < EscaloInicio) return 0;
            int k, e = EscaloDe(s, out k);
            if (s - EscaloInicio - e * EscaloCada < ReaccionSeg) e--;
            return e + 1;
        }
        // en el segundo s de las rafagas: que escalon (0..13), y que suena (0 nada, 1 la de 80 Hz, 2 la de 1 kHz); -1 antes de los escalones
        internal static int EscaloDe(double s, out int que)
        {
            que = 0;
            if (s < EscaloInicio) return -1;
            int e = (int)((s - EscaloInicio) / EscaloCada);
            if (e >= Escalones) return Escalones - 1;
            double u = s - EscaloInicio - e * EscaloCada;
            if (u < RafagaSeg) que = 1; else if (u >= Rafaga1kDesde && u < Rafaga1kDesde + RafagaSeg) que = 2;
            return e;
        }
        // ---- los tonos
        internal static readonly int[] TonosHz = { 80, 100, 125 };
        internal const double TonoInicio = 1.0, TonoSeg = 3.0, TonoPausa = 1.0, TonoNivelDb = -24.0, TonoBorde = 0.05;
        internal static double TonosSegundos { get { return TonoInicio + TonosHz.Length * (TonoSeg + TonoPausa); } }
        internal static float[] Tonos()
        {
            float[] y = new float[(int)((TonosSegundos + 0.5) * Tasa) * 2];
            double amp = Math.Pow(10.0, TonoNivelDb / 20.0);
            for (int t = 0; t < TonosHz.Length; t++)
            {
                int a = (int)Math.Round((TonoInicio + t * (TonoSeg + TonoPausa)) * Tasa), n = (int)Math.Round(TonoSeg * Tasa), b = (int)Math.Round(TonoBorde * Tasa);
                for (int i = 0; i < n; i++)
                {
                    double env = i < b ? 0.5 - 0.5 * Math.Cos(Math.PI * i / b) : i >= n - b ? 0.5 - 0.5 * Math.Cos(Math.PI * (n - i) / b) : 1.0;
                    float v = (float)(amp * env * Math.Sin(2 * Math.PI * TonosHz[t] * i / Tasa));
                    y[(a + i) * 2] = v; y[(a + i) * 2 + 1] = v;
                }
            }
            return y;
        }
        // en el segundo s de los tonos: cual suena (0..2) o -1
        internal static int TonoDe(double s)
        {
            if (s < TonoInicio) return -1;
            int t = (int)((s - TonoInicio) / (TonoSeg + TonoPausa));
            if (t >= TonosHz.Length) return -1;
            return (s - TonoInicio) - t * (TonoSeg + TonoPausa) < TonoSeg ? t : -1;
        }
        // el paso alto que se propone si el tono bueno mas grave es el numero «desde» (1 = 80 Hz, 2 = 100, 3 = 125; 4 = ninguno suena bien)
        internal static int PasoAltoDeTono(int desde)
        {
            if (desde <= 0) return 0;
            if (desde > TonosHz.Length) return 150;
            return TonosHz[desde - 1];
        }
    }

    internal sealed class RocolaOsClicsResultado
    {
        internal bool Ok; internal string Mensaje = "";
        internal int Parejas; internal double DMs, Dispersion;   // lo que llega tarde la derecha (ms; negativo: llega antes)
        internal int Canal, Medios;                              // lo que se propone: el canal que se retrasa (0 izq, 1 der) y el retraso en medios ms (0 = nada)
    }
    internal sealed class RocolaOsEscaleraResultado
    {
        internal bool Ok; internal string Mensaje = "";
        internal double[] Thd = new double[RocolaOsTecnicasSenal.Escalones];     // armonicos / fundamental de la rafaga de 1 kHz (NaN: no se pudo medir)
        internal double[] FundDb = new double[RocolaOsTecnicasSenal.Escalones];  // el nivel grabado de la fundamental (dB relativos)
        internal int Primero = -1;                                                // el primer escalon con distorsion (-1: ninguno)
        internal string Como = "";                                                // por que (distorsion o nivel aplastado)
        internal bool Saturo;                                                     // el microfono del celular se saturo
    }

    internal static class RocolaOsTecnicasAnalisis
    {
        // ---------- una FFT compleja de lo mas simple (n potencia de 2)
        internal static void Fft(double[] re, double[] im, bool inversa)
        {
            int n = re.Length;
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                if (i < j) { double t = re[i]; re[i] = re[j]; re[j] = t; t = im[i]; im[i] = im[j]; im[j] = t; }
            }
            for (int len = 2; len <= n; len <<= 1)
            {
                double ang = 2 * Math.PI / len * (inversa ? 1 : -1), wr = Math.Cos(ang), wi = Math.Sin(ang);
                for (int i = 0; i < n; i += len)
                {
                    double cr = 1, ci = 0;
                    for (int k = 0; k < len / 2; k++)
                    {
                        int a = i + k, b = a + len / 2;
                        double xr = re[b] * cr - im[b] * ci, xi = re[b] * ci + im[b] * cr;
                        re[b] = re[a] - xr; im[b] = im[a] - xi; re[a] += xr; im[a] += xi;
                        double t = cr * wr - ci * wi; ci = cr * wi + ci * wr; cr = t;
                    }
                }
            }
            if (inversa) for (int i = 0; i < n; i++) { re[i] /= n; im[i] /= n; }
        }

        // EL FILTRO ADAPTADO: |correlacion de x con el chirrido h| en cada muestra (por bloques con FFT); env[n] es la que empieza el chirrido en n
        internal static float[] Correlacion(float[] x, float[] h)
        {
            const int N = 1 << 15;
            int m = h.Length, hop = N - m + 1;
            double[] hr = new double[N], hi = new double[N];
            for (int i = 0; i < m; i++) hr[i] = h[i];
            Fft(hr, hi, false);
            float[] env = new float[x.Length];
            double[] re = new double[N], im = new double[N];
            for (int s = 0; s < x.Length; s += hop)
            {
                for (int i = 0; i < N; i++) { re[i] = s + i < x.Length ? x[s + i] : 0.0; im[i] = 0.0; }
                Fft(re, im, false);
                for (int i = 0; i < N; i++) { double a = re[i], b = im[i]; re[i] = a * hr[i] + b * hi[i]; im[i] = b * hr[i] - a * hi[i]; }   // X * conj(H)
                Fft(re, im, true);
                int validos = Math.Min(hop, x.Length - s);
                for (int i = 0; i < validos; i++) env[s + i] = (float)Math.Abs(re[i]);
            }
            return env;
        }
        // LOS INSTANTES (s) de los chirridos que sobresalen: los mas fuertes de cada 120 ms (los ecos de la sala quedan debajo del directo)
        internal static List<double> Picos(float[] x, int tasa, out float mayor)
        {
            float[] env = Correlacion(x, RocolaOsTecnicasSenal.Chirp(tasa));
            mayor = 0f; foreach (float v in env) if (v > mayor) mayor = v;
            List<double> res = new List<double>();
            if (mayor <= 0f) return res;
            List<float> muestra = new List<float>();
            for (int i = 0; i < env.Length; i += 7) muestra.Add(env[i]);
            muestra.Sort();
            double ruido = muestra.Count > 0 ? muestra[muestra.Count / 2] : 0.0;
            double umbral = Math.Max(0.15 * mayor, 12.0 * ruido);
            List<KeyValuePair<float, int>> cand = new List<KeyValuePair<float, int>>();
            for (int i = 1; i < env.Length - 1; i++) if (env[i] >= umbral && env[i] >= env[i - 1] && env[i] > env[i + 1]) cand.Add(new KeyValuePair<float, int>(env[i], i));
            cand.Sort((a, b) => b.Key.CompareTo(a.Key));
            int ventana = (int)(0.12 * tasa);
            List<int> acept = new List<int>();
            foreach (KeyValuePair<float, int> c in cand)
            {
                bool libre = true;
                foreach (int a in acept) if (Math.Abs(a - c.Value) < ventana) { libre = false; break; }
                if (libre) acept.Add(c.Value);
                if (acept.Count > 400) break;
            }
            acept.Sort();
            foreach (int i in acept)
            {
                double y0 = env[i - 1], y1 = env[i], y2 = env[i + 1], den = y0 - 2 * y1 + y2;
                double d = Math.Abs(den) > 1e-12 ? 0.5 * (y0 - y2) / den : 0.0;
                res.Add((i + Math.Max(-1.0, Math.Min(1.0, d))) / tasa);
            }
            return res;
        }

        // ---------- LOS CLICS: cuanto llega tarde la derecha a ese lugar, y el retraso que se propone
        internal static RocolaOsClicsResultado AnalizaClics(float[] x, int tasa)
        {
            RocolaOsClicsResultado r = new RocolaOsClicsResultado();
            float may;
            List<double> t = Picos(x, tasa, out may);
            List<double> ds = new List<double>();
            for (int i = 0; i + 1 < t.Count;)
            {
                double g = t[i + 1] - t[i];
                if (g >= 0.44 && g <= 0.56) { ds.Add((g - RocolaOsTecnicasSenal.ClicSepara) * 1000.0); i += 2; }
                else i++;
            }
            r.Parejas = ds.Count;
            if (ds.Count < 3) { r.Mensaje = "Solo encontré " + ds.Count + " parejas de clics en la grabación (hacen falta 3 o más de las 8). ¿Se grabó el toque entero y cerca de las bocinas? Prueba otra vez con menos ruido."; return r; }
            ds.Sort();
            r.DMs = ds[ds.Count / 2]; r.Dispersion = ds[ds.Count - 1] - ds[0];
            if (r.Dispersion > 2.0) { r.Mensaje = "Las parejas no salen parejas (se separan " + r.Dispersion.ToString("0.0", CultureInfo.InvariantCulture) + " ms entre sí): hay mucho ruido o eco. Graba otra vez más cerca y sin gente hablando."; return r; }
            r.Ok = true;
            double a = Math.Abs(r.DMs);
            if (a > 40.0) { r.Ok = false; r.Mensaje = "Salió una diferencia de " + a.ToString("0", CultureInfo.InvariantCulture) + " ms: es demasiado (el tope es 40 ms). Revisa la grabación."; return r; }
            int medios = (int)Math.Round(a * 2.0);
            r.Medios = medios;
            r.Canal = r.DMs > 0 ? 0 : 1;   // la derecha llega tarde: la izquierda es la mas cercana y es la que se retrasa
            string lado = r.Canal == 0 ? "izquierda" : "derecha";
            r.Mensaje = medios == 0
                ? "En ese lugar las dos zonas llegan juntas (diferencia " + r.DMs.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',') + " ms): no hace falta retraso."
                : "En ese lugar la zona " + (r.Canal == 0 ? "derecha" : "izquierda") + " llega " + a.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',') + " ms después. Se propone retrasar la zona " + lado + " (la más cercana) " + RocolaOsTecnicasC.RetardoTexto(medios) + ".";
            return r;
        }

        // ---------- LAS RAFAGAS: donde empieza la distorsion en la grabacion
        internal static RocolaOsEscaleraResultado AnalizaEscalera(float[] x, int tasa)
        {
            RocolaOsEscaleraResultado r = new RocolaOsEscaleraResultado();
            for (int i = 0; i < r.Thd.Length; i++) { r.Thd[i] = double.NaN; r.FundDb[i] = double.NaN; }
            float may;
            List<double> t = Picos(x, tasa, out may);
            double m1 = double.NaN;
            for (int i = 0; i + 1 < t.Count; i++) { double g = t[i + 1] - t[i]; if (g >= 0.97 && g <= 1.03) { m1 = t[i]; break; } }
            if (double.IsNaN(m1)) { r.Mensaje = "No encontré las dos marcas del principio de la prueba en la grabación. ¿Se grabó desde antes de tocarla? Prueba otra vez."; return r; }
            int nOk = 0;
            long sat = 0, totalSat = 0;
            for (int e = 0; e < RocolaOsTecnicasSenal.Escalones; e++)
            {
                double ini = m1 + (RocolaOsTecnicasSenal.EscaloInicio + e * RocolaOsTecnicasSenal.EscaloCada + RocolaOsTecnicasSenal.Rafaga1kDesde - RocolaOsTecnicasSenal.Marca1) + 0.12;
                int a = (int)Math.Round(ini * tasa), n = (int)Math.Round(0.26 * tasa);
                if (a < 0 || a + n > x.Length) continue;
                for (int i = a; i < a + n; i++) { totalSat++; if (Math.Abs(x[i]) >= 0.99f) sat++; }
                double fund, thd;
                if (Armonicos(x, a, n, tasa, 1000.0, out fund, out thd)) { r.Thd[e] = thd; r.FundDb[e] = 10.0 * Math.Log10(Math.Max(1e-30, fund)); nOk++; }
            }
            r.Saturo = totalSat > 0 && sat > 0.001 * totalSat;
            if (nOk < 5) { r.Mensaje = "La grabación está muy baja o con mucho ruido: solo pude medir " + nOk + " de las 14 rafagas de 1 kHz. Acerca el celular a una bocina o sube un poco las perillas."; return r; }
            // la base: la mediana de los tres primeros que se midieron
            List<double> base3 = new List<double>();
            for (int e = 0; e < r.Thd.Length && base3.Count < 3; e++) if (!double.IsNaN(r.Thd[e])) base3.Add(r.Thd[e]);
            base3.Sort();
            double baseThd = Math.Max(0.002, base3[base3.Count / 2]), umbral = Math.Max(0.02, 3.0 * baseThd);
            for (int e = 0; e < r.Thd.Length && r.Primero < 0; e++)
            {
                if (double.IsNaN(r.Thd[e]) || r.Thd[e] < umbral) continue;
                int sig = e + 1; while (sig < r.Thd.Length && double.IsNaN(r.Thd[sig])) sig++;
                if (sig >= r.Thd.Length || r.Thd[sig] >= umbral) { r.Primero = e; r.Como = "los armónicos pasan del " + (umbral * 100).ToString("0", CultureInfo.InvariantCulture) + " % de la rafaga"; }
            }
            // el nivel que deja de subir (el amplificador o el microfono aplastan)
            for (int e = 1; e + 1 < r.FundDb.Length; e++)
            {
                if (r.Primero >= 0 && e >= r.Primero) break;
                if (double.IsNaN(r.FundDb[e - 1]) || double.IsNaN(r.FundDb[e]) || double.IsNaN(r.FundDb[e + 1])) continue;
                if (r.FundDb[e] - r.FundDb[e - 1] < 0.4 && r.FundDb[e + 1] - r.FundDb[e] < 0.4) { r.Primero = e; r.Como = "el nivel grabado deja de subir (algo aplasta la señal)"; break; }
            }
            r.Ok = true;
            if (r.Saturo && r.Primero >= 0) r.Mensaje = "OJO: el micrófono del celular se saturó (baja el volumen de la grabación o aléjalo): la distorsión pudo ser de él. ";
            r.Mensaje += r.Primero < 0 ? "En la grabación no se oyó distorsión en ningún escalón (hasta " + Niveles(RocolaOsTecnicasSenal.Escalones - 1) + " dBFS)."
                : "En la grabación la señal empieza a estropearse en el escalón " + (r.Primero + 1) + " (" + Niveles(r.Primero) + " dBFS): " + r.Como + ".";
            return r;
        }
        internal static string Niveles(int e) { double v = RocolaOsTecnicasSenal.NivelDelEscalon(e); return (v < 0 ? "−" : "") + Math.Abs(v).ToString("0", CultureInfo.InvariantCulture); }

        // la fundamental (potencia, sin el ruido) y los armonicos 2 a 6 de un trozo con una frecuencia buscada; false si no hay senal sobre el ruido
        internal static bool Armonicos(float[] x, int a, int n, int tasa, double hz, out double fund, out double thd)
        {
            fund = 0; thd = double.NaN;
            int N = 1; while (N < n) N <<= 1; N <<= 1;
            double[] re = new double[N], im = new double[N];
            for (int i = 0; i < n; i++) re[i] = x[a + i] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * (i + 0.5) / n));
            Fft(re, im, false);
            int h = N / 2;
            double[] p = new double[h];
            for (int i = 0; i < h; i++) p[i] = re[i] * re[i] + im[i] * im[i];
            double bin = (double)N / tasa;
            int c1 = (int)Math.Round(hz * bin), pico = c1;
            for (int i = c1 - (int)(8 * bin / 4) ; i <= c1 + (int)(8 * bin / 4); i++) if (i > 0 && i < h && p[i] > p[pico]) pico = i;
            double fpico = pico / bin;
            int anc = 5;
            // el ruido por bin: la mediana entre 1,2 y 1,8 veces la frecuencia (sin armonicos exactos), en la misma tanda
            List<double> mu = new List<double>();
            for (int i = (int)(1.2 * hz * bin); i < (int)(1.45 * hz * bin) && i < h; i++) mu.Add(p[i]);
            for (int i = (int)(1.55 * hz * bin); i < (int)(1.8 * hz * bin) && i < h; i++) mu.Add(p[i]);
            mu.Sort();
            double ruidoBin = mu.Count > 0 ? mu[mu.Count / 2] : 0.0;
            double Suma(int centro) { double s = 0; for (int i = centro - anc; i <= centro + anc; i++) if (i > 0 && i < h) s += Math.Max(0.0, p[i] - ruidoBin); return s; }
            double p1 = Suma(pico);
            double ruidoTotal = ruidoBin * (2 * anc + 1);
            if (p1 < 30.0 * ruidoTotal) return false;
            double ph = 0;
            for (int k = 2; k <= 6; k++) { int c = (int)Math.Round(k * fpico * bin); if (c + anc >= h) break; ph += Suma(c); }
            fund = p1; thd = Math.Sqrt(ph / p1);
            return true;
        }
    }
}
