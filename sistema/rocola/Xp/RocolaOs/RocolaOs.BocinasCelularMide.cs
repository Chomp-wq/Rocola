// ROCOLA OS (encargo D de sistema-49, 4-12-2026; CADENA_NUEVA_B.md, «Corregir las bocinas con el celular»): LEER UNA GRABACION DEL CELULAR Y SACAR
// LA RESPUESTA DEL LOCAL. Solo cuentas (y ffmpeg para abrir el archivo): ninguna parte toca la salida de sonido, la pantalla ni los ajustes. Se
// corre en un hilo de fondo (RocolaOs.Hilo: nice 19), nunca en el del sonido.
//
// LOS PASOS (cada grabacion, mono, a 44 100 Hz con ffmpeg: WAV, M4A, MP3, OGG, FLAC, 3GP, AMR... lo que grabe un telefono):
//   1. LA MARCA: correlacion normalizada (por bloques, con la FFT del billar) con el barrido lineal de 1,5 a 5 kHz; se busca la pareja de
//      barridos separados 0,6 s (las dos marcas deben encontrarse: una sola puede ser un ruido). De ahi salen donde empieza todo lo demas.
//   2. LA DECONVOLUCION (Farina): de cada barrido (subida y bajada) y su sitio, se divide el espectro de lo grabado entre el del barrido (con un
//      piso de -50 dB del mayor, que mata lo de fuera de 40 Hz a 16 kHz): sale la respuesta al impulso del local (bocina + nave + celular). El
//      seno exponencial manda sus armonicos de distorsion ANTES de la respuesta (subida) o DESPUES de ~1 s (bajada), fuera de la ventana que
//      se usa: la distorsion de la bocina o del microfono no entra.
//   3. LA VENTANA: de 3 ms antes del pico a 350 ms despues (el ultimo 30 % con media curva de coseno): lo que oye un cliente, el sonido
//      directo y la sala (los modos graves duran mas de 100 ms), no la cola larga que ya se confunde con el ruido. Su espectro (FFT de 32 768:
//      1,35 Hz) se suaviza a 1/6 de OCTAVA promediando la POTENCIA (la manera de oir: un hueco estrecho no hunde la banda) en los 41 nodos
//      de 100 Hz a 10,16 kHz de RocolaOs.BocinasCelularCurva.cs.
//   4. EL RUIDO: la misma cuenta con 350 ms de la deconvolucion que no trae respuesta (de -0,60 a -0,25 s del pico: antes de la respuesta y
//      despues de los armonicos del seno exponencial) es lo que el ruido del local mete en cada banda: se le resta (el sesgo de un ruido 10 dB
//      abajo es 0,4 dB) y su cociente es la SENAL SOBRE EL RUIDO de cada nodo.
//   5. LAS DOS PASADAS se promedian (potencia) y se comparan: la subida y la bajada de un local que no cambia dan la misma respuesta.
// LO QUE SE COMPRUEBA (cada cosa, con su aviso en palabras sencillas):
//   - que se encuentre la marca (si no, no es esta grabacion o empezo tarde), que la grabacion llegue entera hasta el final del barrido de bajada;
//   - SATURADA: 6 o mas muestras en el tope (el celular recorto);
//   - QUITARUIDO: el silencio de delante o el de entre barridos llega como CERO DIGITAL (la mitad de las muestras exactamente en 0 o menos de
//     -100 dBFS: ningun microfono es tan callado, es una puerta de ruido);
//   - GANANCIA AUTOMATICA O COMPRESION (cualquiera de estas cuatro): (a) el segundo barrido de la marca, igual al primero, sale a mas de 3 dB de
//     el; (b) la ESCALERA de tres pitidos (-18, -9, 0 dB) no sale a 9 dB uno de otro (+-4 dB): una grabadora que comprime o se sube sola el
//     volumen los junta; (c) el ruido de fondo SUBE 6 dB o mas en los segundos de silencio de despues de un barrido (la ganancia que se
//     recupera); (d) la subida y la bajada no dan la misma respuesta (mas de 2,0 dB de diferencia eficaz entre 100 Hz y 8 kHz);
//   - POCA SENAL: menos de 7 de cada 10 nodos con 10 dB sobre el ruido: se dice en que parte (graves o agudos) y se acerca el celular.
// Lo que sale: RocolaOsBocinasMedicion (los problemas que impiden usarla, los avisos que no, la respuesta por nodo y su relacion con el ruido).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;

namespace Rocola
{
    internal sealed class RocolaOsBocinasMedicion
    {
        internal string Nombre = "";
        internal bool Ok;                                      // sirve para sacar la curva
        internal readonly List<string> Problemas = new List<string>();   // lo que impide usarla (palabras sencillas: que paso y que hacer)
        internal readonly List<string> Avisos = new List<string>();      // lo que se ve raro pero no la impide
        internal double[] Db;           // la respuesta (dB) en cada nodo, promedio de las dos pasadas, con la parte media (500 Hz a 2 kHz) en 0
        internal double[] SnrDb;        // lo que sobresale sobre el ruido en cada nodo (la peor de las dos pasadas)
        internal double[] Sube, Baja;   // cada pasada (en dB, cada una con la parte media en 0)
        internal double DiferenciaRms;  // lo que se aparta una pasada de la otra (dB eficaces entre 100 Hz y 8 kHz)
        internal double DuraS;          // lo que dura la grabacion
        internal double PicoLineal;     // el mayor pico de la grabacion (0 a 1)
        internal double RuidoDbfs = double.NaN;   // el ruido de fondo de delante (dBFS eficaces)
        internal string Resumen
        {
            get
            {
                if (Ok) return "sirve" + (Avisos.Count > 0 ? " (" + string.Join("; ", Avisos) + ")" : "");
                return Problemas.Count > 0 ? Problemas[0] : "no sirve";
            }
        }
    }

    internal static class RocolaOsBocinasMide
    {
        internal const int Tasa = RocolaOsBocinasSenal.Tasa;
        internal const double VentanaPreS = 0.003, VentanaPostS = 0.350, RuidoDesdeS = -0.60;   // la ventana de la respuesta y la del ruido (relativas al pico)
        internal const double PisoDeconv = 1e-5;                  // el piso de la division (-50 dB del mayor |X|^2)
        internal const int Fft = 32768;                           // la FFT de la ventana
        internal const double MarcaMinima = 0.10;                 // correlacion normalizada minima de cada barrido de la marca
        internal const double CorteCaidaDb = 15.0;               // (la 59) barrido cortado: la bajada se oye tanto menos que la subida...
        internal const int CorteNodos = 5;                        // ...en al menos tantas bandas (casi una octava) y una de cada 8
        internal const double DiferenciaMaxDb = 2.0;              // subida contra bajada
        internal const double SnrBuenoDb = 10.0, SnrFracMin = 0.70;
        internal const double EscalonDb = 9.0, EscalonTolDb = 4.0;
        internal const double MarcaDifMaxDb = 3.0, RuidoSubeDb = 6.0;
        internal const int SaturadasMin = 6;
        internal const double MaxSegundos = 200.0;

        // ---------------------------------------------------------------- abrir el archivo (ffmpeg: mono, coma flotante, 44 100 Hz)
        internal static float[] Lee(string ruta, out string error)
        {
            error = null;
            try
            {
                ProcessStartInfo pi = new ProcessStartInfo("ffmpeg") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
                foreach (string a in new[] { "-nostdin", "-v", "error", "-i", "file:" + ruta, "-vn", "-ac", "1", "-ar", Tasa.ToString(CultureInfo.InvariantCulture),
                    "-t", MaxSegundos.ToString(CultureInfo.InvariantCulture), "-f", "f32le", "pipe:1" }) pi.ArgumentList.Add(a);
                using (Process p = Process.Start(pi))
                {
                    if (p == null) { error = "No pude abrir ffmpeg."; return null; }
                    MemoryStream ms = new MemoryStream();
                    Task copia = Task.Run(delegate { p.StandardOutput.BaseStream.CopyTo(ms); });
                    Task<string> err = Task.Run(delegate { try { string s = p.StandardError.ReadToEnd(); return s.Length > 400 ? s.Substring(0, 400) : s; } catch { return ""; } });
                    if (!copia.Wait(120000)) { try { p.Kill(true); } catch { } error = "Tardó demasiado en leerse."; return null; }
                    if (!p.WaitForExit(20000)) { try { p.Kill(true); } catch { } }
                    byte[] b = ms.GetBuffer();   // (52, S3) sin otra copia entera (el LOH): se lee hasta ms.Length
                    int n = (int)(ms.Length / 4);
                    if (n < Tasa) { error = "No pude leer este archivo de sonido" + (err.Wait(500) && err.Result.Trim().Length > 0 ? " (" + err.Result.Trim().Split('\n')[0] + ")" : "") + "."; return null; }
                    float[] x = new float[n];
                    Buffer.BlockCopy(b, 0, x, 0, n * 4);
                    for (int i = 0; i < n; i++) if (!float.IsFinite(x[i])) x[i] = 0f;
                    return x;
                }
            }
            catch (Exception ex) { error = "No pude leer este archivo de sonido (" + ex.GetType().Name + ")."; return null; }
        }

        // ---------------------------------------------------------------- LA MARCA
        // correlacion normalizada de x con la plantilla c, de cada posicion n (n + c.Length <= x.Length): de -1 a 1
        internal static float[] Correlacion(float[] x, double[] c)
        {
            int m = c.Length, nb = 1 << 17;   // 131 072
            if (nb < 4 * m) nb = 1 << 18;
            RocolaOsBillar2Fft fft = new RocolaOsBillar2Fft(nb);
            double[] cc = new double[nb], cr = new double[nb / 2 + 1], ci = new double[nb / 2 + 1];
            Array.Copy(c, cc, m);
            fft.Adelante(cc, 0, cr, ci);
            double ec = 0; for (int i = 0; i < m; i++) ec += c[i] * c[i];
            int validos = x.Length - m + 1;
            if (validos <= 0) return new float[0];
            float[] s = new float[validos];
            // la energia local de x (suma de cuadrados en cada ventana de m)
            double[] acum = new double[x.Length + 1];
            for (int i = 0; i < x.Length; i++) acum[i + 1] = acum[i] + (double)x[i] * x[i];
            double[] bl = new double[nb], br = new double[nb / 2 + 1], bi = new double[nb / 2 + 1], y = new double[nb];
            int paso = nb - m + 1;
            for (int ini = 0; ini < validos; ini += paso)
            {
                int cuantos = Math.Min(nb, x.Length - ini);
                for (int i = 0; i < nb; i++) bl[i] = i < cuantos ? x[ini + i] : 0.0;
                fft.Adelante(bl, 0, br, bi);
                for (int k = 0; k <= nb / 2; k++)   // X * conj(C)
                {
                    double re = br[k] * cr[k] + bi[k] * ci[k], im = bi[k] * cr[k] - br[k] * ci[k];
                    br[k] = re; bi[k] = im;
                }
                fft.Atras(br, bi, y, 0);
                int hasta = Math.Min(paso, validos - ini);
                for (int i = 0; i < hasta; i++)
                {
                    int n = ini + i;
                    double ex = acum[n + m] - acum[n];
                    s[n] = ex > 1e-18 ? (float)(y[i] / Math.Sqrt(ex * ec)) : 0f;
                }
            }
            return s;
        }
        // donde empieza la marca (el primer barrido) o -1; 'fuerza' = la menor de las dos correlaciones
        internal static int BuscaMarca(float[] x, out double fuerza, out double[] sc)
        {
            fuerza = 0; sc = null;
            double[] c = RocolaOsBocinasSenal.ChirpMarca();
            float[] s = Correlacion(x, c);
            sc = null;
            int sep = (int)Math.Round((RocolaOsBocinasSenal.Marca2 - RocolaOsBocinasSenal.Marca1) * Tasa);
            double mejor = 0; int donde = -1;
            for (int n = 0; n + sep + 4 < s.Length; n++)
            {
                double a = s[n];
                if (a < MarcaMinima || a < mejor) continue;
                double b = 0; for (int d = -3; d <= 3; d++) { double v = s[n + sep + d]; if (v > b) b = v; }
                double q = Math.Min(a, b);
                if (q > mejor) { mejor = q; donde = n; }
            }
            if (donde < 0 || mejor < MarcaMinima) return -1;
            // afinar al maximo local del primer barrido
            int fin = Math.Min(s.Length - 1, donde + 8), mx = donde;
            for (int n = Math.Max(0, donde - 8); n <= fin; n++) if (s[n] > s[mx]) mx = n;
            fuerza = mejor;
            return mx;
        }

        // ---------------------------------------------------------------- LA DECONVOLUCION
        // la respuesta al impulso (lag de -0,75 s a +0,45 s del sitio esperado del barrido): ir[cero + lag]
        private sealed class Ir { internal double[] V; internal int Cero; }
        private const double PreS = 1.0, PostS = 3.0, IrAtrasS = 0.75, IrAdelanteS = 0.45;
        private static Ir Deconvuelve(float[] x, int inicioEsperado, double[] barrido)
        {
            int pre = (int)Math.Round(PreS * Tasa), post = (int)Math.Round(PostS * Tasa);
            int largo = pre + barrido.Length + post;
            int n = 1 << 16; while (n < largo) n <<= 1;
            double[] y = new double[n], r = new double[n];
            int desde = inicioEsperado - pre;
            for (int i = 0; i < largo; i++) { int j = desde + i; if (j >= 0 && j < x.Length) y[i] = x[j]; }
            for (int i = 0; i < barrido.Length; i++) r[pre + i] = barrido[i];
            RocolaOsBillar2Fft fft = new RocolaOsBillar2Fft(n);
            double[] yr = new double[n / 2 + 1], yi = new double[n / 2 + 1], rr = new double[n / 2 + 1], ri = new double[n / 2 + 1];
            fft.Adelante(y, 0, yr, yi); fft.Adelante(r, 0, rr, ri);
            double mayor = 0; for (int k = 0; k <= n / 2; k++) { double p = rr[k] * rr[k] + ri[k] * ri[k]; if (p > mayor) mayor = p; }
            double beta = PisoDeconv * mayor;
            for (int k = 0; k <= n / 2; k++)
            {
                double den = rr[k] * rr[k] + ri[k] * ri[k] + beta;
                double a = yr[k] * rr[k] + yi[k] * ri[k], b = yi[k] * rr[k] - yr[k] * ri[k];   // Y * conj(R)
                yr[k] = a / den; yi[k] = b / den;
            }
            fft.Atras(yr, yi, y, 0);   // (y: la correlacion circular: el lag k >= 0 en y[k], el negativo en y[n + k])
            int atras = (int)Math.Round(IrAtrasS * Tasa), adelante = (int)Math.Round(IrAdelanteS * Tasa);
            double[] ir = new double[atras + adelante];
            for (int i = 0; i < ir.Length; i++) { int lag = i - atras; ir[i] = y[lag >= 0 ? lag : n + lag]; }
            return new Ir { V = ir, Cero = atras };
        }

        // lo de cada nodo de una ventana de la respuesta (potencia suavizada a 1/6 de octava) y su pico
        internal static double[] PotenciaNodos(double[] ir, int desde, int largo, double[] h)
        {
            RocolaOsBillar2Fft fft = new RocolaOsBillar2Fft(Fft);
            double[] x = new double[Fft], re = new double[Fft / 2 + 1], im = new double[Fft / 2 + 1];
            int taper = (int)Math.Round(0.30 * largo), t0 = largo - taper;
            for (int i = 0; i < largo && i < Fft; i++)
            {
                int j = desde + i;
                double v = j >= 0 && j < ir.Length ? ir[j] : 0.0;
                double w = i < t0 ? 1.0 : 0.5 * (1.0 + Math.Cos(Math.PI * (i - t0) / Math.Max(1, taper)));
                x[i] = v * w;
            }
            fft.Adelante(x, 0, re, im);
            double[] cum = new double[Fft / 2 + 2];
            for (int k = 0; k <= Fft / 2; k++) cum[k + 1] = cum[k] + re[k] * re[k] + im[k] * im[k];
            double df = (double)Tasa / Fft;
            double[] p = new double[RocolaOsBocinasCurva.Nodos];
            for (int i = 0; i < p.Length; i++)
            {
                double f = RocolaOsBocinasCurva.NodoHz(i);
                double a = f * Math.Pow(2.0, -1.0 / 12.0) / df, b = f * Math.Pow(2.0, 1.0 / 12.0) / df;
                int ka = (int)Math.Ceiling(a), kb = (int)Math.Floor(b);
                if (kb < ka) { ka = (int)Math.Round(f / df); kb = ka; }
                ka = Math.Max(1, ka); kb = Math.Min(Fft / 2, kb);
                p[i] = (cum[kb + 1] - cum[ka]) / Math.Max(1, kb - ka + 1);
            }
            return p;
        }

        private sealed class Pasada { internal double[] Db, Snr, P; internal bool Ok; }
        // UNA PASADA: la respuesta suavizada del barrido que empieza en 'inicio' (muestras de la grabacion)
        private static Pasada Responde(float[] x, int inicio, bool sube)
        {
            Pasada r = new Pasada();
            Ir ir = Deconvuelve(x, inicio, RocolaOsBocinasSenal.Barrido(sube));
            // el pico: el mayor |ir| entre -50 y +120 ms del sitio esperado
            int a = ir.Cero - (int)(0.05 * Tasa), b = ir.Cero + (int)(0.12 * Tasa), pico = ir.Cero; double mx = 0;
            for (int i = Math.Max(0, a); i < Math.Min(ir.V.Length, b); i++) { double v = Math.Abs(ir.V[i]); if (v > mx) { mx = v; pico = i; } }
            if (mx <= 0) return r;
            int ws = (int)Math.Round((VentanaPreS + VentanaPostS) * Tasa);
            double[] ps = PotenciaNodos(ir.V, pico - (int)Math.Round(VentanaPreS * Tasa), ws, null);
            double[] pn = PotenciaNodos(ir.V, pico + (int)Math.Round(RuidoDesdeS * Tasa), ws, null);
            int N = ps.Length;
            r.Db = new double[N]; r.Snr = new double[N]; r.P = new double[N];
            for (int i = 0; i < N; i++)
            {
                double s = ps[i], n = Math.Max(pn[i], 1e-30);
                r.Snr[i] = 10.0 * Math.Log10(Math.Max(s, 1e-30) / n);
                double limpia = Math.Max(s - n, 0.05 * n);
                r.P[i] = limpia;
                r.Db[i] = 10.0 * Math.Log10(limpia);
            }
            r.Ok = true;
            return r;
        }

        // ---------------------------------------------------------------- pequenas cuentas
        private static double Dbfs(double rms) { return 20.0 * Math.Log10(Math.Max(rms, 1e-12)); }
        // rms y fraccion de ceros exactos de x[a, b)
        private static void Nivel(float[] x, int a, int b, out double rms, out double ceros)
        {
            a = Math.Max(0, a); b = Math.Min(x.Length, b);
            if (b <= a) { rms = double.NaN; ceros = 0; return; }
            double s = 0; int z = 0;
            for (int i = a; i < b; i++) { s += (double)x[i] * x[i]; if (x[i] == 0f) z++; }
            rms = Math.Sqrt(s / (b - a)); ceros = (double)z / (b - a);
        }
        // los dB de cada trozo de 100 ms de x[a, b)
        private static List<double> Tramos(float[] x, int a, int b)
        {
            List<double> l = new List<double>();
            int t = Tasa / 10;
            for (int i = Math.Max(0, a); i + t <= Math.Min(x.Length, b); i += t) { double r, z; Nivel(x, i, i + t, out r, out z); l.Add(Dbfs(r)); }
            return l;
        }
        private static double Mediana(List<double> l) { if (l.Count == 0) return double.NaN; List<double> c = new List<double>(l); c.Sort(); return c[c.Count / 2]; }
        // la amplitud de un tono de 'hz' en x[a, b) (Goertzel en coma flotante: 2|suma x e^-jwn|/N)
        private static double Tono(float[] x, int a, int b, double hz)
        {
            a = Math.Max(0, a); b = Math.Min(x.Length, b);
            if (b <= a) return 0;
            double w = 2.0 * Math.PI * hz / Tasa, sr = 0, si = 0;
            for (int i = a; i < b; i++) { double ang = w * (i - a); sr += x[i] * Math.Cos(ang); si -= x[i] * Math.Sin(ang); }
            return 2.0 * Math.Sqrt(sr * sr + si * si) / (b - a);
        }
        private static int Muestra(double s) { return (int)Math.Round(s * Tasa); }

        // ---------------------------------------------------------------- LA GRABACION ENTERA
        internal static RocolaOsBocinasMedicion Analiza(float[] x, string nombre)
        {
            RocolaOsBocinasMedicion m = new RocolaOsBocinasMedicion { Nombre = nombre ?? "" };
            try { AnalizaDentro(x, m); }
            catch (Exception ex) { m.Ok = false; m.Problemas.Add("No pude medir esta grabación (" + ex.GetType().Name + ")."); RocolaOs.Falla("bocinas_celular", "analizar «" + m.Nombre + "»", ex); }
            if (m.Problemas.Count > 0) m.Ok = false;
            return m;
        }
        private static void AnalizaDentro(float[] x, RocolaOsBocinasMedicion m)
        {
            m.DuraS = (double)x.Length / Tasa;
            double pico = 0; int topes = 0;
            for (int i = 0; i < x.Length; i++) { double a = Math.Abs(x[i]); if (a > pico) pico = a; if (a >= 0.9995) topes++; }
            m.PicoLineal = pico;
            if (m.DuraS < RocolaOsBocinasSenal.Total * 0.4) { m.Problemas.Add("Esta grabación es muy corta (" + m.DuraS.ToString("0", CultureInfo.InvariantCulture) + " s): el barrido dura " + RocolaOsBocinasSenal.Total.ToString("0", CultureInfo.InvariantCulture) + " s. Graba desde que le das a «Tocar el barrido» hasta que acabe."); return; }
            double fuerza; double[] sc;
            int m1 = BuscaMarca(x, out fuerza, out sc);
            if (m1 < 0) { m.Problemas.Add("No encontré el aviso de los dos pitidos al principio del barrido: ¿es la grabación de «Tocar el barrido»? Pon a grabar el celular, espera unos segundos y entonces toca el barrido; deja grabando hasta el final."); return; }
            // donde cae cada cosa en esta grabacion
            Func<double, int> en = s => m1 + Muestra(s - RocolaOsBocinasSenal.Marca1);
            int sube = en(RocolaOsBocinasSenal.BarridoSube), baja = en(RocolaOsBocinasSenal.BarridoBaja);
            int finBaja = baja + Muestra(RocolaOsBocinasSenal.DuraBarrido);
            if (finBaja + Muestra(0.4) > x.Length)
            {
                double llego = (double)(x.Length - m1) / Tasa + RocolaOsBocinasSenal.Marca1;
                m.Problemas.Add("La grabación se cortó antes de que acabara el barrido (llegó al segundo " + llego.ToString("0", CultureInfo.InvariantCulture) + " de " + RocolaOsBocinasSenal.Total.ToString("0", CultureInfo.InvariantCulture)
                    + "). Deja grabando hasta que la rocola termine y unos segundos más.");
                return;
            }
            // ---- saturada
            int topesEnBarrido = 0;
            for (int i = Math.Max(0, m1 - Muestra(0.2)); i < Math.Min(x.Length, finBaja + Muestra(0.5)); i++) if (Math.Abs(x[i]) >= 0.9995f) topesEnBarrido++;
            if (topesEnBarrido >= SaturadasMin)
                m.Problemas.Add("La grabación se saturó (el celular recortó el sonido: " + topesEnBarrido + " muestras en el tope). Aleja un poco el celular de la bocina, o baja la ganancia del micrófono en la app, y vuelve a grabar.");
            // ---- el silencio: de delante, de entre barridos y de la cola
            double rmsLead = double.NaN, cerosLead = 0;
            int l0 = Math.Max(0, m1 - Muestra(1.3)), l1 = m1 - Muestra(0.1);
            if (l1 - l0 >= Muestra(0.5)) { Nivel(x, l0, l1, out rmsLead, out cerosLead); m.RuidoDbfs = Dbfs(rmsLead); }
            double rmsGap, cerosGap, rmsCola, cerosCola;
            int g0 = sube + Muestra(RocolaOsBocinasSenal.DuraBarrido + 1.2), g1 = baja - Muestra(0.15);
            int c0 = finBaja + Muestra(1.2), c1 = Math.Min(x.Length, finBaja + Muestra(2.95));
            Nivel(x, g0, g1, out rmsGap, out cerosGap);
            Nivel(x, c0, c1, out rmsCola, out cerosCola);
            bool gatea = false;
            if (!double.IsNaN(rmsLead) && (cerosLead >= 0.5 || rmsLead < 1e-5)) gatea = true;
            if (!double.IsNaN(rmsGap) && (cerosGap >= 0.5 || rmsGap < 1e-5)) gatea = true;
            if (!double.IsNaN(rmsCola) && c1 - c0 >= Muestra(0.4) && (cerosCola >= 0.5 || rmsCola < 1e-5)) gatea = true;
            if (gatea)
                m.Problemas.Add("Tu celular borró el silencio entre los barridos (un «quitaruido» o supresión de ruido). En la app de grabar elige la fuente «sin procesar» (o desactiva la cancelación de ruido) y vuelve a grabar.");
            // ---- ganancia automatica o compresion
            bool agc = false; List<string> pistas = new List<string>();
            {   // (a) el segundo barrido de la marca, igual al primero
                double[] c = RocolaOsBocinasSenal.ChirpMarca();
                double p1 = Math.Abs(Cruza(x, m1, c)), p2 = Math.Abs(Cruza(x, m1 + Muestra(RocolaOsBocinasSenal.Marca2 - RocolaOsBocinasSenal.Marca1), c));
                if (p1 > 1e-9 && p2 > 1e-9)
                {
                    double d = 20.0 * Math.Log10(p2 / p1);
                    if (Math.Abs(d) > MarcaDifMaxDb) { agc = true; pistas.Add("los dos pitidos del principio salieron a " + Math.Abs(d).ToString("0.0", CultureInfo.InvariantCulture) + " dB uno del otro"); }
                }
            }
            {   // (b) la escalera
                double[] a = new double[3];
                for (int k = 0; k < 3; k++)
                {
                    int ini = en(RocolaOsBocinasSenal.Escalera1 + k * RocolaOsBocinasSenal.EscaleraPaso) + Muestra(0.05);
                    a[k] = Tono(x, ini, ini + Muestra(0.20), RocolaOsBocinasSenal.EscaleraHz);
                }
                double ruido1k = 0;
                if (l1 - l0 >= Muestra(0.5)) ruido1k = Tono(x, l0, l0 + Muestra(0.20), RocolaOsBocinasSenal.EscaleraHz * 1.07);
                if (a[0] > 3.0 * ruido1k && a[0] > 1e-7)   // (el pitido bajo se oye sobre el ruido: la escalera dice algo)
                {
                    double d1 = 20.0 * Math.Log10(a[1] / a[0]), d2 = 20.0 * Math.Log10(a[2] / Math.Max(a[1], 1e-12));
                    if (Math.Abs(d1 - EscalonDb) > EscalonTolDb || Math.Abs(d2 - EscalonDb) > EscalonTolDb)
                    { agc = true; pistas.Add("los tres pitidos de 1 kHz (de 9 dB en 9 dB) salieron a " + d1.ToString("0.0", CultureInfo.InvariantCulture) + " y " + d2.ToString("0.0", CultureInfo.InvariantCulture) + " dB"); }
                }
            }
            {   // (c) el ruido de fondo que sube en el silencio de despues de un barrido
                bool sube1 = Sube(x, g0, g1), sube2 = c1 - c0 >= Muestra(0.9) && Sube(x, c0, c1);
                if (sube1 || sube2) { agc = true; pistas.Add("el ruido de fondo sube solo en los silencios"); }
            }
            // ---- las dos pasadas
            Pasada up = Responde(x, sube, true), dn = Responde(x, baja, false);
            if (!up.Ok || !dn.Ok) { m.Problemas.Add("No pude sacar la respuesta de esta grabación (no se oye el barrido)."); return; }
            int N = RocolaOsBocinasCurva.Nodos;
            // (la 59) EL BARRIDO CORTADO (empezo una cancion, o se paro): donde la subida se oyo bien, la bajada casi no esta. No es culpa del celular
            int bien1 = 0, falta = 0;
            for (int i = 0; i < N; i++)
                if (RocolaOsBocinasCurva.DentroDeLaBanda(i) && up.Snr[i] >= SnrBuenoDb) { bien1++; if (up.Snr[i] - dn.Snr[i] > CorteCaidaDb) falta++; }
            bool cortado = falta >= CorteNodos && falta * 8 >= bien1;
            if (cortado) m.Problemas.Add("El barrido se cortó o algo lo tapó (la bajada no se oye igual que la subida): repítelo con la rocola callada.");
            double[] su = Media500a2k(up.Db), ba = Media500a2k(dn.Db);
            m.Sube = su; m.Baja = ba;
            double s2 = 0; int cnt = 0;
            for (int i = 0; i < N; i++)
            {
                double f = RocolaOsBocinasCurva.NodoHz(i);
                if (f < 100 || f > 8000) continue;
                double d = su[i] - ba[i]; s2 += d * d; cnt++;
            }
            m.DiferenciaRms = Math.Sqrt(s2 / Math.Max(1, cnt));
            if (!cortado && m.DiferenciaRms > DiferenciaMaxDb) { agc = true; pistas.Add("la subida y la bajada del barrido no dan la misma respuesta (" + m.DiferenciaRms.ToString("0.0", CultureInfo.InvariantCulture) + " dB de diferencia)"); }
            if (agc)
                m.Problemas.Add("Tu celular está moviendo el volumen mientras graba (" + string.Join("; ", pistas) + "). En RecForge II elige la fuente «sin procesar» (sin ganancia automática) y vuelve a grabar.");
            // ---- la respuesta y la senal sobre el ruido
            double[] pot = new double[N];
            m.SnrDb = new double[N];
            for (int i = 0; i < N; i++) { pot[i] = 0.5 * (up.P[i] + dn.P[i]); m.SnrDb[i] = Math.Min(up.Snr[i], dn.Snr[i]); }
            double[] db = new double[N];
            for (int i = 0; i < N; i++) db[i] = 10.0 * Math.Log10(Math.Max(pot[i], 1e-30));
            m.Db = Media500a2k(db);
            int buenos = 0, dentro = 0; double bajoMax = 0, altoMin = 1e9;
            for (int i = 0; i < N; i++)
            {
                if (!RocolaOsBocinasCurva.DentroDeLaBanda(i)) continue;
                dentro++;
                if (m.SnrDb[i] >= SnrBuenoDb) buenos++;
                else { double f = RocolaOsBocinasCurva.NodoHz(i); if (f < 400) bajoMax = Math.Max(bajoMax, f); else altoMin = Math.Min(altoMin, f); }
            }
            if (dentro > 0 && (double)buenos / dentro < SnrFracMin)
            {
                string donde = bajoMax > 0 && altoMin > 1e8 ? "sobre todo en los graves" : (altoMin < 1e8 && bajoMax == 0 ? "sobre todo en los agudos" : "en varias partes");
                m.Problemas.Add("Se oye poco el barrido sobre el ruido del local (" + donde + "): acerca el celular a donde se sientan los clientes, o haz la medida con menos ruido, y vuelve a grabar.");
            }
            else if (dentro > 0 && buenos < dentro) m.Avisos.Add("algunas bandas se oyeron poco sobre el ruido y se corrigen menos");
            if (!double.IsNaN(m.RuidoDbfs) && m.RuidoDbfs > -35) m.Avisos.Add("mucho ruido de fondo (" + m.RuidoDbfs.ToString("0", CultureInfo.InvariantCulture) + " dBFS)");
            if (topes > 0 && topesEnBarrido < SaturadasMin) m.Avisos.Add("tocó el tope alguna vez");
            m.Ok = m.Problemas.Count == 0;
        }

        // la respuesta con la parte media (500 Hz a 2 kHz) en 0 dB
        internal static double[] Media500a2k(double[] db)
        {
            double s = 0; int c = 0;
            for (int i = 0; i < db.Length; i++) { double f = RocolaOsBocinasCurva.NodoHz(i); if (f >= 500 && f <= 2000) { s += db[i]; c++; } }
            double m = c > 0 ? s / c : 0;
            double[] r = new double[db.Length];
            for (int i = 0; i < r.Length; i++) r[i] = db[i] - m;
            return r;
        }
        // la correlacion sin normalizar de x en n con la plantilla (la fuerza de la marca)
        private static double Cruza(float[] x, int n, double[] c)
        {
            double s = 0;
            if (n < 0 || n + c.Length > x.Length) return 0;
            for (int i = 0; i < c.Length; i++) s += x[n + i] * c[i];
            return s;
        }
        // el ruido de fondo de x[a, b) SUBE: la mediana del ultimo tercio contra la del primero (en trozos de 100 ms), 6 dB o mas
        private static bool Sube(float[] x, int a, int b)
        {
            List<double> t = Tramos(x, a, b);
            if (t.Count < 9) return false;
            int k = t.Count / 3;
            double ini = Mediana(t.GetRange(0, k)), fin = Mediana(t.GetRange(t.Count - k, k));
            return !double.IsNaN(ini) && !double.IsNaN(fin) && fin - ini >= RuidoSubeDb && ini > -110;
        }
    }
}
