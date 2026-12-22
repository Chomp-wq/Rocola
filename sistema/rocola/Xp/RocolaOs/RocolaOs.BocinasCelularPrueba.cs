// LA ORDEN DE PRUEBA DE «CORREGIR LAS BOCINAS CON EL CELULAR» (encargo D de sistema-49; Pruebas/RocolaOs/bocinas-celular/prueba.sh; CADENA_NUEVA_B.md).
// `rocola-xp --prueba-bocinas-celular PARTE...` corre aqui con SENALES SINTETICAS (y ffmpeg para los archivos) y acaba el programa
// (RocolaOs.Ordenes.cs). Cada comprobacion es una linea «BIEN ...» o «MAL ...» (y «INFO ...» para los numeros); sale con 0 solo si todo es BIEN. Las partes:
//   senal        la senal que toca la rocola: largo, nivel (sin recortar), marca, escalera y barridos donde dice el documento
//   decon        la deconvolucion de un sistema conocido (un local inventado, sin ruido) devuelve su respuesta suavizada a +-0,5 dB
//   suaviza      el suavizado a 1/6 de octava (ruido blanco: plano; una campana: su altura)
//   curva        la curva: topes, banda de confianza, parte media en 0, huecos que no se suben, lugares que no se parecen, poca senal, lo guardado
//   billar       la curva entra en la del billar: el FIR contra lo pedido, la huella, la sustitucion de la afinacion de 8 bandas, bit a bit sin ella
//   grabaciones  de punta a punta: el barrido pasado por un local y un microfono de celular inventados, guardado como WAV, M4A, MP3, OGG, FLAC y 3GP: la
//                curva que sale encuentra lo inventado (+-1,5 dB dentro de la banda de confianza); tres lugares se promedian
//   fallos       cada problema de grabacion avisado con su motivo: ganancia automatica, quitaruido, saturada, cortada, sin marca, con mucho ruido, muy corta
//   total        DE PUNTA A PUNTA: lo que se oye en el local (R + la curva del billar con lo guardado - la claridad) contra lo que la rocola quiere (T); un local que ya cae como T; cambiar la inclinacion despues de guardar
//   escucha      con o sin la correccion en vivo: la rampa de 0,3 s sin escalones, al final es el otro diseno, y sin objetivo el tramo sale bit a bit igual
//   guarda DIR   la correccion en rocola_os.txt de DIR (ROCOLA_OS=1 y ROCOLA_DATOS=DIR): guardar, volver a leer, quitar, y lo que no vale no se acepta
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsBocinasPrueba
    {
        private static int bien, mal;
        private const int Tasa = RocolaOsBocinasSenal.Tasa;
        private static string N(double v, string f = "0.00") { return v.ToString(f, CultureInfo.InvariantCulture); }
        private static void Si(string que, bool ok) { if (ok) { bien++; Console.WriteLine("BIEN  " + que); } else { mal++; Console.WriteLine("MAL   " + que); } }
        private static void Info(string que) { Console.WriteLine("INFO  " + que); }

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-bocinas-celular", Corre); }

        internal static int Corre(string[] a)
        {
            bien = 0; mal = 0;
            if (a.Length == 0) a = new[] { "senal", "decon", "suaviza", "curva", "billar", "grabaciones", "fallos", "escucha", "total" };
            for (int i = 0; i < a.Length; i++)
            {
                Console.WriteLine("== " + a[i]);
                try
                {
                    switch (a[i])
                    {
                        case "senal": Senal(); break;
                        case "decon": Decon(); break;
                        case "suaviza": Suaviza(); break;
                        case "curva": Curva(); break;
                        case "billar": Billar(); break;
                        case "grabaciones": Grabaciones(); break;
                        case "fallos": Fallos(); break;
                        case "escucha": Escucha(); break;
                        case "total": Total(); break;
                        case "guarda": Guarda(i + 1 < a.Length ? a[++i] : null); break;
                        default: Si("la parte «" + a[i] + "» existe", false); break;
                    }
                }
                catch (Exception ex) { Si("la parte «" + a[i] + "» no revienta (" + ex.GetType().Name + ": " + ex.Message + ")", false); Console.WriteLine(ex); }
            }
            Console.WriteLine();
            Console.WriteLine("RESUMEN: " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

        // ================================================================ lo de siempre: un generador, filtros, convolucion
        private sealed class Gauss
        {
            private readonly Random r; private bool tiene; private double otro;
            internal Gauss(int semilla) { r = new Random(semilla); }
            internal double Sig()
            {
                if (tiene) { tiene = false; return otro; }
                double u1 = 1.0 - r.NextDouble(), u2 = r.NextDouble(), m = Math.Sqrt(-2.0 * Math.Log(u1));
                otro = m * Math.Sin(2 * Math.PI * u2); tiene = true;
                return m * Math.Cos(2 * Math.PI * u2);
            }
        }
        // un biquad (las formulas de RBJ)
        private sealed class Bq
        {
            double b0, b1, b2, a1, a2, x1, x2, y1, y2;
            private Bq(double b0_, double b1_, double b2_, double a0, double a1_, double a2_) { b0 = b0_ / a0; b1 = b1_ / a0; b2 = b2_ / a0; a1 = a1_ / a0; a2 = a2_ / a0; }
            internal static Bq Pico(double f, double q, double db)
            {
                double A = Math.Pow(10, db / 40), w = 2 * Math.PI * f / Tasa, al = Math.Sin(w) / (2 * q), c = Math.Cos(w);
                return new Bq(1 + al * A, -2 * c, 1 - al * A, 1 + al / A, -2 * c, 1 - al / A);
            }
            internal static Bq PasoAlto(double f, double q)
            {
                double w = 2 * Math.PI * f / Tasa, al = Math.Sin(w) / (2 * q), c = Math.Cos(w);
                return new Bq((1 + c) / 2, -(1 + c), (1 + c) / 2, 1 + al, -2 * c, 1 - al);
            }
            internal static Bq EstanteAgudo(double f, double db)
            {
                double A = Math.Pow(10, db / 40), w = 2 * Math.PI * f / Tasa, c = Math.Cos(w), s = Math.Sin(w), al = s / 2 * Math.Sqrt(2.0), sa = 2 * Math.Sqrt(A) * al;
                return new Bq(A * ((A + 1) + (A - 1) * c + sa), -2 * A * ((A - 1) + (A + 1) * c), A * ((A + 1) + (A - 1) * c - sa), (A + 1) - (A - 1) * c + sa, 2 * ((A - 1) - (A + 1) * c), (A + 1) - (A - 1) * c - sa);
            }
            internal double Pasa(double x) { double y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2; x2 = x1; x1 = x; y2 = y1; y1 = y; return y; }
        }
        private static double[] Filtra(double[] x, params Bq[] bs)
        {
            double[] y = (double[])x.Clone();
            foreach (Bq b in bs) for (int i = 0; i < y.Length; i++) y[i] = b.Pasa(y[i]);
            return y;
        }
        // convolucion por FFT (la salida del largo de x)
        private static double[] Conv(double[] x, double[] h)
        {
            int n = 1 << 12; while (n < x.Length + h.Length) n <<= 1;
            RocolaOsBillar2Fft f = new RocolaOsBillar2Fft(n);
            double[] a = new double[n], b = new double[n], ar = new double[n / 2 + 1], ai = new double[n / 2 + 1], br = new double[n / 2 + 1], bi = new double[n / 2 + 1], y = new double[n];
            Array.Copy(x, a, x.Length); Array.Copy(h, b, h.Length);
            f.Adelante(a, 0, ar, ai); f.Adelante(b, 0, br, bi);
            for (int k = 0; k <= n / 2; k++) { double re = ar[k] * br[k] - ai[k] * bi[k], im = ar[k] * bi[k] + ai[k] * br[k]; ar[k] = re; ai[k] = im; }
            f.Atras(ar, ai, y, 0);
            double[] r = new double[x.Length]; Array.Copy(y, r, r.Length);
            return r;
        }

        // ================================================================ UN LOCAL INVENTADO (la respuesta al impulso: lo que de verdad hace el aire)
        // Resonancias y huecos conocidos (la parte comun a todos los lugares), el retardo de la bocina al celular, un eco y una cola de sala (RT60 1,2 s a -18 dB
        // de la energia directa) y, por lugar, otro hueco que cambia de sitio. Con SU microfono de celular: sin grave (paso alto de 2.o orden en 90 Hz) y un
        // poco de agudo de mas (+2 dB sobre 6 kHz).
        internal sealed class Local
        {
            internal double[] H;          // la respuesta al impulso total (local + microfono)
            internal int Pico;            // donde esta el sonido directo
        }
        private static Local CreaLocal(int lugar, int semilla, bool conMicrofono = true, double reverbDb = -18.0)
        {
            int largo = (int)(1.6 * Tasa);
            double[] d = new double[largo]; int pico = (int)(0.012 * Tasa); d[pico] = 1.0;
            double[] dir = Filtra(d,
                Bq.Pico(140, 6, +7.0),        // un modo de la nave, estrecho y fuerte
                Bq.Pico(260, 5, +4.0),        // otro, mas suave
                Bq.Pico(520, 1.2, -3.0),      // un valle ancho
                Bq.Pico(1800, 0.8, +2.5),
                Bq.Pico(2500, 14, -9.0),      // un hueco ESTRECHO (una cancelacion: no se arregla subiendo)
                Bq.Pico(4200, 0.7, -4.0),     // un deficit ANCHO (una bocina que no llega)
                Bq.Pico(160 + 40 * lugar, 12, -6.0 - lugar));   // el hueco de CADA lugar (cambia de sitio)
            double[] h = new double[largo];
            for (int i = 0; i < largo; i++) h[i] = dir[i];
            // un eco (a 38 ms) y la cola de la sala
            int eco = pico + (int)(0.038 * Tasa);
            for (int i = 0; i < largo - eco; i++) h[eco + i] += 0.25 * dir[pico + i];
            Gauss g = new Gauss(semilla);
            double[] cola = new double[largo];
            int ini = pico + (int)(0.025 * Tasa);
            double tau = 1.2 / Math.Log(1000.0) , e = 0;
            for (int i = ini; i < largo; i++) { double t = (double)(i - ini) / Tasa; cola[i] = g.Sig() * Math.Exp(-t / tau); e += cola[i] * cola[i]; }
            double escala = Math.Sqrt(Math.Pow(10.0, reverbDb / 10.0) / Math.Max(e, 1e-12));
            double[] colaF = Filtra(cola, Bq.Pico(140, 6, +7.0), Bq.Pico(260, 5, +4.0));   // (la sala resuena en sus modos tambien)
            for (int i = 0; i < largo; i++) h[i] += escala * colaF[i];
            if (conMicrofono) h = Filtra(h, Bq.PasoAlto(90, 0.7071), Bq.EstanteAgudo(6000, +2.0));
            for (int i = 0; i < h.Length; i++) h[i] *= 0.25;   // (lo que llega al celular)
            int pk = 0; double mx = 0; for (int i = 0; i < h.Length; i++) if (Math.Abs(h[i]) > mx) { mx = Math.Abs(h[i]); pk = i; }
            return new Local { H = h, Pico = pk };
        }

        // la respuesta que debe salir: la misma cuenta de la medida, de la respuesta al impulso verdadera
        private static double[] Verdad(Local l)
        {
            int desde = l.Pico - (int)Math.Round(RocolaOsBocinasMide.VentanaPreS * Tasa), ws = (int)Math.Round((RocolaOsBocinasMide.VentanaPreS + RocolaOsBocinasMide.VentanaPostS) * Tasa);
            double[] p = RocolaOsBocinasMide.PotenciaNodos(l.H, desde, ws, null);
            double[] db = new double[p.Length];
            for (int i = 0; i < p.Length; i++) db[i] = 10.0 * Math.Log10(Math.Max(p[i], 1e-30));
            return RocolaOsBocinasMide.Media500a2k(db);
        }

        // LO QUE GRABA UN CELULAR: la senal por el local, con el ruido del bar, delante unos segundos de silencio con ruido y al final otros.
        // lead: segundos de grabacion antes de que empiece la senal; ruidoDbfs: el ruido de bar (rosa) eficaz.
        private sealed class Opc
        {
            internal double Lead = 3.0, Cola = 2.0, RuidoBarDbfs = -55.0, RuidoMicDbfs = -78.0;
            internal bool Agc, Puerta, Recorta; internal double CortaEnS = -1;
            internal double GananciaDb;   // (para saturar)
            internal int Semilla = 1;
            internal bool SinMarca;
            internal double ParaEnS = -1; internal bool Encima;   // el barrido se para en ese segundo de la senal; Encima: y empieza una «cancion»
        }
        private static float[] Graba(Local l, Opc o)
        {
            double[] s = new double[RocolaOsBocinasSenal.Muestras];
            float[] t = RocolaOsBocinasSenal.Todo();
            for (int i = 0; i < s.Length; i++) s[i] = t[i];
            if (o.SinMarca) { int a = (int)(RocolaOsBocinasSenal.Marca1 * Tasa), b = (int)((RocolaOsBocinasSenal.Marca2 + RocolaOsBocinasSenal.MarcaDura + 0.1) * Tasa); for (int i = a; i < b; i++) s[i] = 0; }
            if (o.ParaEnS > 0)
            {
                float[] m = o.Encima ? Musica(s.Length / Tasa + 1) : null;
                for (int i = (int)(o.ParaEnS * Tasa); i < s.Length; i++) s[i] = m != null ? m[i] * 0.3 : 0.0;
            }
            double[] y = Conv(s, l.H);
            int lead = (int)(o.Lead * Tasa), cola = (int)(o.Cola * Tasa);
            double[] x = new double[lead + y.Length + cola];
            Array.Copy(y, 0, x, lead, y.Length);
            Gauss g = new Gauss(o.Semilla * 7919);
            // ruido de bar: blanco por un paso bajo de un polo (rosa-ish), y el del microfono: blanco
            double bar = 0, k = 0.985, aBar = Math.Pow(10, o.RuidoBarDbfs / 20) * 0.1 * Math.Sqrt((1 - k * k)) * 0 + 0;
            double[] ruido = new double[x.Length]; double sq = 0;
            for (int i = 0; i < x.Length; i++) { bar = k * bar + g.Sig(); ruido[i] = bar; sq += bar * bar; }
            double rms = Math.Sqrt(sq / x.Length);
            double eb = Math.Pow(10, o.RuidoBarDbfs / 20) / rms, em = Math.Pow(10, o.RuidoMicDbfs / 20);
            for (int i = 0; i < x.Length; i++) x[i] += ruido[i] * eb + em * g.Sig();
            if (o.GananciaDb != 0) { double ga = Math.Pow(10, o.GananciaDb / 20); for (int i = 0; i < x.Length; i++) x[i] *= ga; }
            if (o.Agc)
            {   // una ganancia automatica: sigue la envolvente (ataque 50 ms, recuperacion 1,5 s) hacia -25 dBFS, hasta +45 dB
                double env = 0, gan = 1.0, objetivo = Math.Pow(10, -25.0 / 20);
                double aat = Math.Exp(-1.0 / (0.05 * Tasa)), are = Math.Exp(-1.0 / (1.5 * Tasa)), ae = Math.Exp(-1.0 / (0.02 * Tasa));
                for (int i = 0; i < x.Length; i++)
                {
                    double a = Math.Abs(x[i]);
                    env = a > env ? a : ae * env + (1 - ae) * a;
                    double deseada = Math.Max(0.03, Math.Min(180.0, objetivo / Math.Max(env * 1.4, 1e-7)));
                    gan = deseada < gan ? aat * gan + (1 - aat) * deseada : are * gan + (1 - are) * deseada;
                    x[i] *= gan;
                }
            }
            if (o.Puerta)
            {   // una puerta de ruido: lo que queda bajo -38 dBFS de envolvente se vuelve cero
                double env = 0, ae = Math.Exp(-1.0 / (0.03 * Tasa)), umbral = Math.Pow(10, -38.0 / 20);
                for (int i = 0; i < x.Length; i++) { double a = Math.Abs(x[i]); env = a > env ? a : ae * env + (1 - ae) * a; if (env < umbral) x[i] = 0.0; }
            }
            if (o.CortaEnS > 0) { int n = (int)(o.CortaEnS * Tasa); if (n < x.Length) Array.Resize(ref x, n); }
            float[] f = new float[x.Length];
            for (int i = 0; i < f.Length; i++) { double v = x[i]; if (o.Recorta) v = Math.Max(-1.0, Math.Min(1.0, v)); f[i] = (float)v; }
            return f;
        }

        // guardar como archivo con ffmpeg (desde f32 crudo): ext = wav, m4a, mp3, ogg, flac, 3gp
        private static string Guarda(string dir, string nombre, float[] x, string ext)
        {
            Directory.CreateDirectory(dir);
            string raw = Path.Combine(dir, nombre + ".raw"), destino = Path.Combine(dir, nombre + "." + ext);
            byte[] b = new byte[x.Length * 4]; Buffer.BlockCopy(x, 0, b, 0, b.Length);
            File.WriteAllBytes(raw, b);
            string[] cod;
            switch (ext)
            {
                case "wav": cod = new[] { "-c:a", "pcm_s16le" }; break;
                case "m4a": cod = new[] { "-c:a", "aac", "-b:a", "192k" }; break;
                case "mp3": cod = new[] { "-c:a", "libmp3lame", "-b:a", "256k" }; break;
                case "ogg": cod = new[] { "-c:a", "libvorbis", "-q:a", "6" }; break;
                case "flac": cod = new[] { "-c:a", "flac" }; break;
                case "3gp": cod = new[] { "-c:a", "aac", "-b:a", "128k" }; break;
                default: cod = new string[0]; break;
            }
            ProcessStartInfo pi = new ProcessStartInfo("ffmpeg") { UseShellExecute = false, RedirectStandardError = true, RedirectStandardOutput = true };
            foreach (string a in new[] { "-nostdin", "-v", "error", "-y", "-f", "f32le", "-ar", Tasa.ToString(), "-ac", "1", "-i", raw }) pi.ArgumentList.Add(a);
            foreach (string a in cod) pi.ArgumentList.Add(a);
            pi.ArgumentList.Add(destino);
            using (Process p = Process.Start(pi)) { p.StandardError.ReadToEnd(); p.WaitForExit(); }
            File.Delete(raw);
            return destino;
        }
        private static string Carpeta(string nombre)
        {
            string raiz = Environment.GetEnvironmentVariable("ROCOLA_DATOS") ?? Path.GetTempPath();
            string d = Path.Combine(raiz, "bocinas-" + nombre);
            try { if (Directory.Exists(d)) Directory.Delete(d, true); } catch { }
            Directory.CreateDirectory(d);
            return d;
        }

        // ================================================================ senal
        private static void Senal()
        {
            float[] t = RocolaOsBocinasSenal.Todo();
            double pico = 0, s2 = 0; foreach (float v in t) { pico = Math.Max(pico, Math.Abs(v)); }
            int a = (int)(RocolaOsBocinasSenal.BarridoSube * Tasa), b = a + (int)(RocolaOsBocinasSenal.DuraBarrido * Tasa);
            for (int i = a; i < b; i++) s2 += (double)t[i] * t[i];
            double rms = Math.Sqrt(s2 / (b - a));
            Si("senal: dura " + N(RocolaOsBocinasSenal.Total, "0.0") + " s (" + t.Length + " muestras a " + Tasa + " Hz)", t.Length == (int)Math.Round(RocolaOsBocinasSenal.Total * Tasa));
            Si("senal: el pico es " + N(20 * Math.Log10(pico), "0.0") + " dBFS (no recorta: debajo de -12 dBFS) y el barrido tiene " + N(20 * Math.Log10(rms), "0.0") + " dBFS eficaces (la musica de la rocola esta a -18 LUFS)", pico <= 0.1801 && pico > 0.17 && Math.Abs(20 * Math.Log10(rms) + 18.0) < 1.0);
            // la entrada de la senal y los silencios son silencio exacto
            double lead = 0; for (int i = 0; i < (int)(1.4 * Tasa); i++) lead = Math.Max(lead, Math.Abs(t[i]));
            double gap = 0; for (int i = b + (int)(0.1 * Tasa); i < (int)(RocolaOsBocinasSenal.BarridoBaja * Tasa) - 10; i++) gap = Math.Max(gap, Math.Abs(t[i]));
            Si("senal: el silencio de delante y el de entre barridos son silencio exacto", lead == 0 && gap == 0);
            // el barrido sube de 40 Hz a 16 kHz: la frecuencia instantanea (por cruces por cero) crece
            double[] sw = RocolaOsBocinasSenal.Barrido(true);
            Func<int, int, double> hz = (i0, i1) => { int c = 0; for (int i = i0 + 1; i < i1; i++) if (sw[i - 1] < 0 && sw[i] >= 0) c++; return c / ((i1 - i0) / (double)Tasa); };
            double f1 = hz((int)(1.0 * Tasa), (int)(2.0 * Tasa)), f2 = hz((int)(5.0 * Tasa), (int)(5.2 * Tasa)), f3 = hz((int)(9.0 * Tasa), (int)(9.05 * Tasa));
            double esp1 = RocolaOsBocinasSenal.F1 * Math.Pow(RocolaOsBocinasSenal.F2 / RocolaOsBocinasSenal.F1, 1.5 / RocolaOsBocinasSenal.DuraBarrido);
            double esp2 = RocolaOsBocinasSenal.F1 * Math.Pow(RocolaOsBocinasSenal.F2 / RocolaOsBocinasSenal.F1, 5.1 / RocolaOsBocinasSenal.DuraBarrido);
            Si("senal: el barrido SUBE como un seno exponencial (a 1,5 s " + N(f1, "0") + " Hz, esperado " + N(esp1, "0") + "; a 5,1 s " + N(f2, "0") + " Hz, esperado " + N(esp2, "0") + "; a 9,0 s " + N(f3, "0") + " Hz)",
                Math.Abs(f1 / esp1 - 1) < 0.1 && Math.Abs(f2 / esp2 - 1) < 0.05 && f3 > f2 * 3);
            double[] bj = RocolaOsBocinasSenal.Barrido(false);
            double g1 = 0; { int c = 0; for (int i = 1; i < (int)(0.5 * Tasa); i++) if (bj[i - 1] < 0 && bj[i] >= 0) c++; g1 = c / 0.5; }
            Si("senal: el de bajada empieza en los agudos (" + N(g1, "0") + " Hz en el primer medio segundo, mas de 10 kHz)", g1 > 10000);
            // la marca esta en una grabacion sin ruido y en una con ruido fuerte
            float[] tt = new float[t.Length + 3 * Tasa]; Array.Copy(t, 0, tt, 2 * Tasa, t.Length);
            double fz; double[] sc; int m1 = RocolaOsBocinasMide.BuscaMarca(tt, out fz, out sc);
            Si("senal: la marca se encuentra a " + N((m1 - 2 * Tasa) / (double)Tasa * 1000, "0.0") + " ms de donde esta (" + N((double)(m1 - 2 * Tasa - RocolaOsBocinasSenal.Marca1 * Tasa), "0") + " muestras de 1,5 s), fuerza " + N(fz, "0.00"), Math.Abs(m1 - 2 * Tasa - (int)(RocolaOsBocinasSenal.Marca1 * Tasa)) <= 2 && fz > 0.9);
            Gauss g = new Gauss(3); float[] r = new float[tt.Length];
            for (int i = 0; i < r.Length; i++) r[i] = (float)(0.15 * tt[i] + 0.14 * g.Sig());   // (el ruido a -7 dB del barrido: una nave con musica lejana)
            m1 = RocolaOsBocinasMide.BuscaMarca(r, out fz, out sc);
            Si("senal: la marca se encuentra tambien con un ruido casi igual de fuerte que la senal (fuerza " + N(fz, "0.00") + ")", Math.Abs(m1 - 2 * Tasa - (int)(RocolaOsBocinasSenal.Marca1 * Tasa)) <= 3);
            float[] soloRuido = new float[tt.Length]; for (int i = 0; i < soloRuido.Length; i++) soloRuido[i] = (float)(0.1 * g.Sig());
            Si("senal: en puro ruido no se encuentra marca", RocolaOsBocinasMide.BuscaMarca(soloRuido, out fz, out sc) < 0);
            // lo que suena: mono en los dos canales
            RocolaOsBocinasSenalSuena p = new RocolaOsBocinasSenalSuena();
            float[] buf = new float[2000]; int n = p.Read(buf, 0, buf.Length);
            bool igual = true; for (int i = 0; i < n; i += 2) igual &= buf[i] == buf[i + 1];
            Si("senal: lo que suena es el mismo en los dos canales y empieza donde dice (" + n + " valores)", igual && n == 2000 && p.WaveFormat.Channels == 2 && p.WaveFormat.SampleRate == Tasa);
        }

        // ================================================================ decon
        private static void Decon()
        {
            Local l = CreaLocal(0, 11);
            // sin ruido, sin cola larga: la deconvolucion tiene que devolver la respuesta
            float[] x = Graba(l, new Opc { RuidoBarDbfs = -75, RuidoMicDbfs = -85 });
            RocolaOsBocinasMedicion m = RocolaOsBocinasMide.Analiza(x, "decon");
            double[] verdad = Verdad(l);
            Si("decon: la grabacion limpia sirve (" + m.Resumen + ")", m.Ok);
            double peor = 0; int dondePeor = 0, cuenta = 0;
            for (int i = 0; i < verdad.Length; i++) { double d = Math.Abs(m.Db[i] - verdad[i]); if (d > peor) { peor = d; dondePeor = i; } cuenta++; }
            Si("decon: la respuesta que sale esta a " + N(peor) + " dB de la verdadera como mucho en los " + cuenta + " nodos (peor: " + N(RocolaOsBocinasCurva.NodoHz(dondePeor), "0") + " Hz; tope 0,5 dB)", peor <= 0.5);
            double rms = 0; for (int i = 0; i < verdad.Length; i++) rms += (m.Db[i] - verdad[i]) * (m.Db[i] - verdad[i]);
            Info("decon: error eficaz " + N(Math.Sqrt(rms / verdad.Length)) + " dB; las dos pasadas difieren " + N(m.DiferenciaRms) + " dB");
            Si("decon: la subida y la bajada dan lo mismo (" + N(m.DiferenciaRms) + " dB eficaces; tope 0,5)", m.DiferenciaRms < 0.5);
            // la distorsion de la bocina (un tercer armonico fuerte, no lineal) no entra en la respuesta: la respuesta se saca de la ventana lineal
            float[] y = new float[x.Length];
            for (int i = 0; i < y.Length; i++) { double v = x[i] * 6.0; y[i] = (float)(Math.Tanh(v) / 6.0); }   // (un recorte suave: armonicos impares)
            RocolaOsBocinasMedicion md = RocolaOsBocinasMide.Analiza(y, "distorsion");
            double pd = 0; if (md.Db != null) for (int i = 0; i < verdad.Length; i++) { double fh = RocolaOsBocinasCurva.NodoHz(i); if (fh >= 100 && fh <= 10000) pd = Math.Max(pd, Math.Abs(md.Db[i] - verdad[i])); }
            Si("decon: con la distorsion de un recorte suave la respuesta sigue a " + N(pd) + " dB de la verdadera (tope 1,0 dB: los armonicos caen fuera de la ventana)", md.Db != null && pd <= 1.0);
            // un desfase de arranque cualquiera (la grabacion empieza 7,31 s antes) y una tasa de otro valor (48 kHz via ffmpeg se prueba en «grabaciones»)
            x = Graba(l, new Opc { Lead = 7.31, RuidoBarDbfs = -75, RuidoMicDbfs = -85 });
            m = RocolaOsBocinasMide.Analiza(x, "desfase");
            double p2 = 0; for (int i = 0; i < verdad.Length; i++) p2 = Math.Max(p2, Math.Abs(m.Db[i] - verdad[i]));
            Si("decon: no importa cuando se puso a grabar (7,31 s antes de la senal): sigue a " + N(p2) + " dB", m.Ok && p2 <= 0.5);
        }

        // ================================================================ suaviza
        private static void Suaviza()
        {
            // ruido blanco -> la potencia de cada nodo es la misma (la media sobre ~8 a muchos bins: error de unos dB en los primeros nodos por pocos bins)
            Gauss g = new Gauss(5);
            double[] ir = new double[(int)(0.5 * Tasa)]; for (int i = 0; i < ir.Length; i++) ir[i] = g.Sig();
            double[] p = RocolaOsBocinasMide.PotenciaNodos(ir, 0, (int)(0.353 * Tasa), null);
            double med = 0; foreach (double v in p) med += 10 * Math.Log10(v); med /= p.Length;
            double ma = 0; for (int i = 0; i < p.Length; i++) ma = Math.Max(ma, Math.Abs(10 * Math.Log10(p[i]) - med));
            Si("suaviza: ruido blanco da una respuesta plana en los 41 nodos (el mayor apartado: " + N(ma) + " dB; tope 3,5 por los pocos bins de 100 Hz)", ma < 3.5);
            double ma2 = 0; for (int i = 24; i < p.Length; i++) ma2 = Math.Max(ma2, Math.Abs(10 * Math.Log10(p[i]) - med));
            Si("suaviza: de 1,6 kHz arriba el apartado es de " + N(ma2) + " dB (tope 2,0)", ma2 < 2.0);
            // una campana de +6 dB en 1 kHz con Q 4: el suavizado a 1/6 de octava la deja casi entera
            double[] d = new double[(int)(1.0 * Tasa)]; d[10] = 1.0;
            double[] pic = Filtra(d, Bq.Pico(1000, 4, 6.0));
            double[] pp = RocolaOsBocinasMide.PotenciaNodos(pic, 0, (int)(0.353 * Tasa), null);
            int k = 0; for (int i = 0; i < pp.Length; i++) if (Math.Abs(RocolaOsBocinasCurva.NodoHz(i) - 1000) < Math.Abs(RocolaOsBocinasCurva.NodoHz(k) - 1000)) k = i;
            double alto = 10 * Math.Log10(pp[k]);
            Si("suaviza: una campana de +6 dB (Q 4) en 1 kHz se ve a " + N(alto, "0.0") + " dB en su nodo (de 4,0 a 6,2: el suavizado a 1/6 de octava la achata un poco)", alto > 4.0 && alto < 6.2);
            // los nodos
            Si("suaviza: los nodos son 41, de 100 Hz a " + N(RocolaOsBocinasCurva.NodoHz(40), "0") + " Hz, a 1/6 de octava", RocolaOsBocinasCurva.Nodos == 41 && Math.Abs(RocolaOsBocinasCurva.NodoHz(0) - 100) < 1e-9 && Math.Abs(RocolaOsBocinasCurva.NodoHz(6) - 200) < 1e-6);
        }

        // ================================================================ curva
        private static RocolaOsBocinasMedicion Med(Func<double, double> db, double snr = 40.0, string nombre = "x")
        {
            RocolaOsBocinasMedicion m = new RocolaOsBocinasMedicion { Nombre = nombre, Ok = true };
            m.Db = new double[RocolaOsBocinasCurva.Nodos]; m.SnrDb = new double[m.Db.Length];
            for (int i = 0; i < m.Db.Length; i++) { m.Db[i] = db(RocolaOsBocinasCurva.NodoHz(i)); m.SnrDb[i] = snr; }
            return m;
        }
        private static double Camp(double f, double f0, double oct, double db) { double u = Math.Log(f / f0, 2.0) / oct; return db * Math.Exp(-0.5 * u * u); }
        private static void Curva()
        {
            List<RocolaOsBocinasMedicion> uno = new List<RocolaOsBocinasMedicion>();
            // un local plano: no hay nada que corregir
            uno.Add(Med(f => 0.0));
            RocolaOsBocinasResultado r = RocolaOsBocinasCurva.Calcula(uno, 0.0);
            double mx = 0; foreach (double c in r.Correccion) mx = Math.Max(mx, Math.Abs(c));
            Si("curva: un local plano no se corrige (|c| maximo " + N(mx) + " dB)", mx == 0.0);
            // una resonancia fuerte (+10 dB en 150 Hz, ancha de 1/2 oct): se recorta, sin pasar del tope
            uno.Clear(); uno.Add(Med(f => Camp(f, 150, 0.35, 10.0)));
            r = RocolaOsBocinasCurva.Calcula(uno, 0.0);
            int k150 = Nodo(150);
            Si("curva: una resonancia de +10 dB en 150 Hz se recorta a " + N(r.Correccion[k150], "0.0") + " dB (entre -8,0 y -4,5: al 70 % de lo que pasa de 1 dB, con tope suave de -8)", r.Correccion[k150] <= -4.5 && r.Correccion[k150] >= -8.0);
            uno.Clear(); uno.Add(Med(f => Camp(f, 150, 0.35, 30.0)));
            r = RocolaOsBocinasCurva.Calcula(uno, 0.0);
            double minimo = 0; foreach (double c in r.Correccion) minimo = Math.Min(minimo, c);
            Si("curva: ni con +30 dB baja mas de 8 dB (baja " + N(-minimo, "0.0") + ")", minimo >= -8.0 - 1e-9 && minimo <= -7.0);
            // un deficit ancho (-9 dB en 3 kHz, 1,5 oct): sube poco, hasta el tope de +2,5
            uno.Clear(); uno.Add(Med(f => Camp(f, 3000, 0.9, -9.0)));
            r = RocolaOsBocinasCurva.Calcula(uno, 0.0);
            double max = 0; foreach (double c in r.Correccion) max = Math.Max(max, c);
            Si("curva: un deficit ancho de -9 dB sube a lo mas +" + N(max, "0.0") + " dB (tope +2,5)", max > 1.5 && max <= 2.5 + 1e-9);
            // un hueco estrecho (-9 dB, 1/6 de octava) no se sube
            uno.Clear(); uno.Add(Med(f => Camp(f, 2500, 0.12, -9.0)));
            r = RocolaOsBocinasCurva.Calcula(uno, 0.0);
            max = 0; foreach (double c in r.Correccion) max = Math.Max(max, c);
            Si("curva: un hueco estrecho no se sube (la mayor subida " + N(max, "0.0") + " dB; tope 0,3)", max <= 0.3);
            Si("curva: y dice por que (" + r.Motivo[Nodo(2500)] + ")", r.Motivo[Nodo(2500)].Contains("hueco"));
            // fuera de la banda de confianza la correccion es 0; el taper de las orillas
            uno.Clear(); uno.Add(Med(f => (f < 130 ? 8.0 : 0.0) + (f > 8000 ? 6.0 : 0.0)));
            r = RocolaOsBocinasCurva.Calcula(uno, 0.0);
            Si("curva: el nodo de 100 Hz y el de 10 kHz valen 0 aunque el local se aparte (taper: " + N(r.Correccion[0]) + " y " + N(r.Correccion[40]) + ")", r.Correccion[0] == 0.0 && r.Correccion[40] == 0.0);
            Si("curva: debajo de 100 Hz y encima de 10,2 kHz la curva del billar no recibe nada (Interpola = 0)", RocolaOsBocinasCurva.Interpola(60, r.Correccion) == 0.0 && RocolaOsBocinasCurva.Interpola(50, r.Correccion) == 0.0 && RocolaOsBocinasCurva.Interpola(12000, r.Correccion) == 0.0 && RocolaOsBocinasCurva.Interpola(100, r.Correccion) == 0.0);
            // la parte media en 0: un local con un valle ancho en la voz no cambia el nivel de la voz
            uno.Clear(); uno.Add(Med(f => Camp(f, 250, 0.5, 8.0) + Camp(f, 1000, 1.0, 6.0)));
            r = RocolaOsBocinasCurva.Calcula(uno, 0.0);
            double sm = 0; int cm = 0; for (int i = 0; i < r.Correccion.Length; i++) if (r.Hz[i] >= 500 && r.Hz[i] <= 2000) { sm += r.Correccion[i]; cm++; }
            Si("curva: la correccion media entre 500 Hz y 2 kHz es " + N(sm / cm) + " dB (0 +-0,1: la voz no cambia de nivel)", Math.Abs(sm / cm) <= 0.11);
            // la inclinacion del dueno: un local con -1,5 dB/oct sobre 1 kHz (justo lo que pide la curva objetivo) no se corrige
            uno.Clear(); uno.Add(Med(f => RocolaOsBillar2Curva.Objetivo(f, -1.0)));
            r = RocolaOsBocinasCurva.Calcula(uno, -1.0);
            mx = 0; foreach (double c in r.Correccion) mx = Math.Max(mx, Math.Abs(c));
            Si("curva: un local que ya sigue la inclinacion del dueno (-1 dB/oct) no se toca (|c| " + N(mx) + " dB)", mx <= 0.15);
            r = RocolaOsBocinasCurva.Calcula(uno, 0.0);
            Si("curva: y con la inclinacion en 0 se corrige el agudo caido (la subida en 8 kHz: " + N(r.Correccion[Nodo(8000)]) + " dB; mas de 0,2)", r.Correccion[Nodo(8000)] > 0.2);
            // lugares: tres que se parecen -> la curva comun; uno que no se parece -> menos corte y sin subir
            List<RocolaOsBocinasMedicion> tres = new List<RocolaOsBocinasMedicion>();
            tres.Add(Med(f => Camp(f, 150, 0.35, 10.0) + Camp(f, 400, 0.15, -8.0)));
            tres.Add(Med(f => Camp(f, 150, 0.35, 9.0) + Camp(f, 700, 0.15, -8.0)));
            tres.Add(Med(f => Camp(f, 150, 0.35, 11.0) + Camp(f, 1500, 0.15, -8.0)));
            r = RocolaOsBocinasCurva.Calcula(tres, 0.0);
            double c1 = r.Correccion[k150];
            RocolaOsBocinasResultado r1 = RocolaOsBocinasCurva.Calcula(new List<RocolaOsBocinasMedicion> { tres[0] }, 0.0);
            Si("curva: el modo comun a los tres lugares se recorta (" + N(c1, "0.0") + " dB; con uno solo " + N(r1.Correccion[k150], "0.0") + ")", c1 <= -4.5 && r.Lugares == 3);
            Si("curva: con tres lugares se corrige mas que con uno (fuerza 80 % contra 70 %)", c1 < r1.Correccion[k150]);
            RocolaOsBocinasResultado rd = RocolaOsBocinasCurva.Calcula(new List<RocolaOsBocinasMedicion> { Med(f => Camp(f, 300, 0.3, 14.0)), Med(f => Camp(f, 300, 0.3, 10.0)), Med(f => Camp(f, 300, 0.3, -6.0)) }, 0.0);
            Si("curva: donde los lugares no se parecen (+14, +10 y -6 dB en 300 Hz) la correccion es de " + N(rd.Correccion[Nodo(300)]) + " dB, solo la mitad (entre -3,2 y -0,5)", rd.Correccion[Nodo(300)] > -3.2 && rd.Correccion[Nodo(300)] < -0.5 && rd.Motivo[Nodo(300)].Contains("no se parecen"));
            // poca senal sobre el ruido: la correccion se va a 0
            uno.Clear(); uno.Add(Med(f => Camp(f, 800, 0.35, 10.0)));
            double[] cb = RocolaOsBocinasCurva.Calcula(uno, 0.0).Correccion;
            RocolaOsBocinasMedicion ruidosa = Med(f => Camp(f, 800, 0.35, 10.0)); for (int i = 0; i < ruidosa.SnrDb.Length; i++) ruidosa.SnrDb[i] = 4.0;
            double[] cr = RocolaOsBocinasCurva.Calcula(new List<RocolaOsBocinasMedicion> { ruidosa }, 0.0).Correccion;
            RocolaOsBocinasMedicion media = Med(f => Camp(f, 800, 0.35, 10.0)); for (int i = 0; i < media.SnrDb.Length; i++) media.SnrDb[i] = 12.0;
            double[] cm2 = RocolaOsBocinasCurva.Calcula(new List<RocolaOsBocinasMedicion> { media }, 0.0).Correccion;
            Si("curva: con 4 dB sobre el ruido no se corrige nada (" + N(cr[Nodo(800)]) + "), con 12 dB la mitad (" + N(cm2[Nodo(800)], "0.0") + " contra " + N(cb[Nodo(800)], "0.0") + ")", cr[Nodo(800)] == 0.0 && Math.Abs(cm2[Nodo(800)]) > 0.3 * Math.Abs(cb[Nodo(800)]) && Math.Abs(cm2[Nodo(800)]) < 0.8 * Math.Abs(cb[Nodo(800)]));
            // una grabacion que no sirve no cuenta; ninguna que sirva: null
            RocolaOsBocinasMedicion mala = Med(f => 5.0); mala.Ok = false;
            Si("curva: sin grabaciones que sirvan no hay curva", RocolaOsBocinasCurva.Calcula(new List<RocolaOsBocinasMedicion> { mala }, 0.0) == null && RocolaOsBocinasCurva.Calcula(new List<RocolaOsBocinasMedicion>(), 0.0) == null);
            // lo que se guarda: texto, relectura, huella
            double[] cu = tres.Count > 0 ? RocolaOsBocinasCurva.Calcula(tres, 0.0).Correccion : null;
            string t = RocolaOsBocinasCurva.Texto(cu);
            double[] c2 = RocolaOsBocinasCurva.Lee(t);
            bool eq = c2 != null; for (int i = 0; eq && i < cu.Length; i++) eq &= Math.Abs(cu[i] - c2[i]) < 1e-9;
            Si("curva: el texto de rocola_os.txt (" + t.Length + " caracteres) se lee igual, y tiene 41 numeros", eq && t.Split(';').Length == 41 && t.Length < 400);
            Si("curva: lo que no vale se rechaza (40 numeros, uno de 90 dB, letras, vacio es «ninguna»)", RocolaOsBocinasCurva.Lee("1;2;3") == null && RocolaOsBocinasCurva.Lee(t.Replace(t.Split(';')[3], "900")) == null && RocolaOsBocinasCurva.Lee(t.Replace(t.Split(';')[3], "x")) == null
                && RocolaOsBocinasCurva.TextoVale("") && !RocolaOsBocinasCurva.TextoVale("1;2;3"));
            double[] c3 = (double[])cu.Clone(); c3[20] += 0.1;
            Si("curva: la huella (" + RocolaOsBocinasCurva.Huella(cu) + ") cambia con una decima de dB en un nodo y es la misma con la misma curva", RocolaOsBocinasCurva.Huella(cu) != RocolaOsBocinasCurva.Huella(c3) && RocolaOsBocinasCurva.Huella(cu) == RocolaOsBocinasCurva.Huella(RocolaOsBocinasCurva.Lee(t)));
            Si("curva: guardada con fecha y lugares se vuelve a leer (y una fecha o un numero de lugares mal puestos, no)",
                RocolaOsBocinasCelular.Parsea("2026-12-04|3|" + t) != null && RocolaOsBocinasCelular.Parsea("2026-12-04|3|" + t).Lugares == 3 && RocolaOsBocinasCelular.Parsea("hoy|3|" + t) == null && RocolaOsBocinasCelular.Parsea("2026-12-04|0|" + t) == null && RocolaOsBocinasCelular.Parsea("2026-12-04|" + t) == null);
        }
        private static int Nodo(double hz) { int k = 0; for (int i = 0; i < RocolaOsBocinasCurva.Nodos; i++) if (Math.Abs(Math.Log(RocolaOsBocinasCurva.NodoHz(i) / hz)) < Math.Abs(Math.Log(RocolaOsBocinasCurva.NodoHz(k) / hz))) k = i; return k; }

        // ================================================================ billar
        private static double RespuestaFir(double[] taps, double hz)   // dB de un filtro simetrico h[0..K]
        {
            double w = 2 * Math.PI * hz / Tasa, s = taps[0];
            for (int n = 1; n < taps.Length; n++) s += 2.0 * taps[n] * Math.Cos(w * n);
            return 20 * Math.Log10(Math.Max(Math.Abs(s), 1e-12));
        }
        private static void Billar()
        {
            double[] c = new double[RocolaOsBocinasCurva.Nodos];
            for (int i = 0; i < c.Length; i++) { double f = RocolaOsBocinasCurva.NodoHz(i); c[i] = Math.Round((Camp(f, 140, 0.3, -6.0) + Camp(f, 2000, 0.8, 2.0) + Camp(f, 5000, 0.5, -3.0)) * RocolaOsBocinasCurva.Taper(i) * 10) / 10; }
            RocolaOsBillar2Params sin = new RocolaOsBillar2Params(), con = new RocolaOsBillar2Params { Celular = c };
            RocolaOsBillar2Diseno ds = RocolaOsBillar2Diseno.Para(Tasa, sin), dc = RocolaOsBillar2Diseno.Para(Tasa, con);
            double peor = 0, peorAlto = 0; double hzPeor = 0;
            for (double f = 100; f <= 10000; f *= Math.Pow(2.0, 1.0 / 24.0))
            {
                double pedido = RocolaOsBillar2Curva.TotalDb(f, con, false) - RocolaOsBillar2Curva.TotalDb(f, sin, false), real = RespuestaFir(dc.TapsDia, f) - RespuestaFir(ds.TapsDia, f);
                double d = Math.Abs(pedido - real); if (d > peor) { peor = d; hzPeor = f; } if (f >= 250 && d > peorAlto) peorAlto = d;
            }
            Si("billar: el filtro FIR de fase lineal anade lo pedido (lo que suma la correccion) a " + N(peor, "0.000") + " dB como mucho entre 100 Hz y 10 kHz (peor en " + N(hzPeor, "0") + " Hz; tope 0,5 dB: el filtro tiene la resolucion de 80 Hz del paso alto) y de 250 Hz arriba a " + N(peorAlto, "0.000") + " dB (tope 0,1)", peor <= 0.5 && peorAlto <= 0.1);
            double dif = RespuestaFir(dc.TapsDia, 140) - RespuestaFir(ds.TapsDia, 140);
            Si("billar: en 140 Hz la correccion recorta " + N(dif, "0.0") + " dB respecto a sin ella (pedido -6, con el suavizado de 1/6 de octava de los nodos)", dif < -4.5 && dif > -6.3);
            double d2k = RespuestaFir(dc.TapsDia, 2000) - RespuestaFir(ds.TapsDia, 2000), d500 = RespuestaFir(dc.TapsDia, 500) - RespuestaFir(ds.TapsDia, 500), d60 = RespuestaFir(dc.TapsDia, 60) - RespuestaFir(ds.TapsDia, 60);
            Si("billar: en 2 kHz sube " + N(d2k, "0.0") + " dB, en 500 Hz " + N(d500, "0.0") + " y debajo de 100 Hz nada (" + N(d60, "0.000") + ")", d2k > 1.0 && Math.Abs(d500) < 0.5 && Math.Abs(d60) < 0.05);
            // el tope de la curva (-9 a +3) lo respeta aunque la suma de todo se pase
            double[] fuerte = new double[RocolaOsBocinasCurva.Nodos]; for (int i = 0; i < fuerte.Length; i++) fuerte[i] = i >= 3 && i <= 37 ? 2.5 : 0;
            RocolaOsBillar2Params pf = new RocolaOsBillar2Params { Celular = fuerte, ClaridadMas = 3.0 };
            double mx = -99; for (double f = 100; f <= 10000; f *= 1.05) mx = Math.Max(mx, RocolaOsBillar2Curva.CurvaDb(f, pf));
            Si("billar: la curva del billar sigue acotada en +3 dB aunque la correccion y la claridad sumen mas (" + N(mx) + " dB)", mx <= RocolaOsBillar2Curva.CurvaMaxDb + 1e-9);
            // sustituye a la afinacion: Celular manda en la huella aparte, y con null todo igual que antes
            Si("billar: la huella sin la correccion no lleva «cel» (" + sin.Huella() + ") y con ella si (...;cel" + RocolaOsBocinasCurva.Huella(c) + ")", !sin.Huella().Contains("cel") && con.Huella().EndsWith(";cel" + RocolaOsBocinasCurva.Huella(c)) && sin.Huella() != con.Huella());
            RocolaOsBillar2Params ceros = new RocolaOsBillar2Params { Celular = new double[RocolaOsBocinasCurva.Nodos] };
            RocolaOsBillar2Diseno dz = RocolaOsBillar2Diseno.Para(Tasa, ceros);
            bool igual = dz.Dia.Length == ds.Dia.Length; for (int i = 0; igual && i < ds.Dia.Length; i++) igual &= dz.Dia[i] == ds.Dia[i];
            Si("billar: una correccion toda en 0 da el MISMO filtro de siempre, bit a bit", igual);
            Si("billar: Copia() copia tambien la correccion", object.ReferenceEquals(con.Copia().Celular, con.Celular) == false && con.Copia().Celular[10] == con.Celular[10]);
            Si("billar: la correccion sale de la curva del billar cuando no hay (Interpola de null = 0)", RocolaOsBocinasCurva.Interpola(1000, null) == 0.0);
            // con las claves de rocola_os.txt: el tramo de verdad (ParamsDeAjustes) usa la guardada y encendida, y no la afinacion de 8 bandas
            Si("billar: sin nada guardado, ParamsDeAjustes no trae correccion (y la huella de la medida es la de siempre)", RocolaOsBillar2.ParamsDeAjustes().Celular == null && !RocolaOsBillar2.Huella().Contains("cel"));
        }

        // ================================================================ grabaciones
        private static double PeorEn(double[] a, double[] b, double desde, double hasta)
        {
            double p = 0;
            for (int i = 0; i < a.Length; i++) { double f = RocolaOsBocinasCurva.NodoHz(i); if (f < desde || f > hasta) continue; p = Math.Max(p, Math.Abs(a[i] - b[i])); }
            return p;
        }
        private static void Grabaciones()
        {
            string dir = Carpeta("grabaciones");
            Local[] ls = { CreaLocal(0, 21), CreaLocal(1, 22), CreaLocal(2, 23) };
            double[][] verdad = { Verdad(ls[0]), Verdad(ls[1]), Verdad(ls[2]) };
            string[] exts = { "wav", "m4a", "mp3", "ogg", "flac", "3gp" };
            // cada formato, el primer lugar: la respuesta que sale contra la verdadera
            float[] g0 = Graba(ls[0], new Opc { Semilla = 31 });
            foreach (string e in exts)
            {
                string ruta = Guarda(dir, "lugar1-" + e, g0, e);
                string err; float[] x = RocolaOsBocinasMide.Lee(ruta, out err);
                if (x == null) { Si("grabaciones: «" + e + "» se lee (" + err + ")", false); continue; }
                RocolaOsBocinasMedicion m = RocolaOsBocinasMide.Analiza(x, "lugar1." + e);
                double p = m.Db != null ? PeorEn(m.Db, verdad[0], 100, 10000) : 99;
                double tope = e == "mp3" || e == "m4a" || e == "3gp" || e == "ogg" ? 1.5 : 0.8;
                Si("grabaciones: «" + e + "» (" + new FileInfo(ruta).Length / 1024 + " KB) se lee, sirve (" + m.Resumen + ") y su respuesta esta a " + N(p) + " dB de la verdadera como mucho (tope " + N(tope, "0.0") + ")", m.Ok && p <= tope);
            }
            // un ruido de bar de verdad: la respuesta sigue en su sitio
            float[] gr = Graba(ls[0], new Opc { Semilla = 32, RuidoBarDbfs = -42, RuidoMicDbfs = -70 });
            RocolaOsBocinasMedicion mr = RocolaOsBocinasMide.Analiza(gr, "ruidosa");
            double pr = mr.Db != null ? PeorEn(mr.Db, verdad[0], 100, 10000) : 99;
            Si("grabaciones: con un ruido de bar de -42 dBFS (la senal sobre el ruido unos 12 dB en banda ancha) sigue sirviendo (" + mr.Resumen + ") y esta a " + N(pr) + " dB de la verdadera (tope 1,5)", mr.Ok && pr <= 1.5);
            // las tres a la vez, por el camino de la hoja: la carpeta hace de USB
            string usb = Carpeta("usb");
            string[] nombres = new string[3];
            for (int i = 0; i < 3; i++) nombres[i] = Guarda(Path.Combine(usb, "Grabaciones", "celular"), "REC_" + (i + 1), Graba(ls[i], new Opc { Semilla = 40 + i, Lead = 2.5 + i }), i == 1 ? "m4a" : "wav");
            File.WriteAllText(Path.Combine(usb, "Grabaciones", "notas.txt"), "no es sonido");
            string papelera = Path.Combine(usb, "$RECYCLE.BIN"); Directory.CreateDirectory(papelera); File.Copy(nombres[0], Path.Combine(papelera, "vieja.wav"));
            string antes = Hash(usb);
            RocolaOsBocinasCelular.Olvida();
            Stopwatch sw = Stopwatch.StartNew();
            RocolaOsBocinasCelular.LeeCarpetas(usb);
            Info("leido en " + N(sw.Elapsed.TotalSeconds, "0.0") + " s");
            RocolaOsBocinasMedicion[] ms = RocolaOsBocinasCelular.Mediciones; RocolaOsBocinasResultado res = RocolaOsBocinasCelular.Resultado;
            Si("grabaciones: la hoja encuentra las 3 grabaciones de la «USB» (sin la Papelera, sin lo que no es sonido) y las 3 sirven (" + ms.Length + ": " + string.Join(", ", Array.ConvertAll(ms, m => m.Nombre + (m.Ok ? " bien" : " mal"))) + ")", ms.Length == 3 && Array.TrueForAll(ms, m => m.Ok) && res != null && res.Lugares == 3);
            Si("grabaciones: la memoria USB queda EXACTAMENTE como estaba (la rocola solo lee: mismo contenido, mismos tamanos y mismas fechas)", antes == Hash(usb));
            if (res != null)
            {
                // lo esperado: la misma regla puesta en la respuesta verdadera de los tres lugares
                List<RocolaOsBocinasMedicion> vs = new List<RocolaOsBocinasMedicion>();
                for (int i = 0; i < 3; i++) { RocolaOsBocinasMedicion v = new RocolaOsBocinasMedicion { Ok = true, Db = verdad[i], SnrDb = new double[41] }; for (int k = 0; k < 41; k++) v.SnrDb[k] = 60; vs.Add(v); }
                RocolaOsBocinasResultado esperada = RocolaOsBocinasCurva.Calcula(vs, RocolaOsBillar2.ParamsDeAjustes(2).Inclinacion);
                double p = PeorEn(res.Correccion, esperada.Correccion, 100, 10000);
                Si("grabaciones: la curva de los tres lugares (WAV, M4A y WAV) esta a " + N(p) + " dB de la que da la respuesta verdadera como mucho en toda la banda (tope 1,5 dB)", p <= 1.5);
                Informe(res, esperada, ls);
                int k140 = Nodo(140), k2500 = Nodo(2500), k4200 = Nodo(4200), k260 = Nodo(260);
                Si("grabaciones: encuentra lo inventado: la resonancia de 140 Hz (+7 dB, estrecha, y cada lugar con su propio hueco cerca) se recorta " + N(res.Correccion[Nodo(126)], "0.0") + " dB en 126 Hz y la de 260 Hz (+4) " + N(res.Correccion[k260], "0.0") + " dB (las dos, menos de -0,4: lo que los tres lugares comparten, con la zona muerta de 1 dB)", res.Correccion[Nodo(126)] <= -0.5 && res.Correccion[k260] <= -0.4);
                Si("grabaciones: el hueco estrecho de 2,5 kHz (-9 dB) NO se sube (" + N(res.Correccion[k2500], "0.0") + " dB; tope +0,5) y el deficit ancho de 4,2 kHz se sube poco (+" + N(res.Correccion[k4200], "0.0") + " dB; entre 0 y 2,5)", res.Correccion[k2500] <= 0.5 && res.Correccion[k4200] >= 0 && res.Correccion[k4200] <= 2.5);
                Si("grabaciones: el hueco de cada lugar (cambia de sitio: 160+40k Hz) no se sube", MaxSube(res, 150, 300) <= 0.5);
                Si("grabaciones: topes: nunca baja mas de 8 dB ni sube mas de 2,5 dB (baja " + N(-res.MaxCorte, "0.0") + ", sube " + N(res.MaxSube, "0.0") + ")", res.MaxCorte >= -8.0 && res.MaxSube <= 2.5);
                double sm = 0; int cm = 0; for (int i = 0; i < 41; i++) if (res.Hz[i] >= 500 && res.Hz[i] <= 2000) { sm += res.Correccion[i]; cm++; }
                Si("grabaciones: la parte media queda en 0 (" + N(sm / cm) + " dB entre 500 Hz y 2 kHz)", Math.Abs(sm / cm) <= 0.11);
            }
            // (la 59) una grabacion de hace dos dias no se mezcla con las de hoy
            File.SetLastWriteTimeUtc(nombres[0], DateTime.UtcNow.AddDays(-2));
            string cancion = Guarda(usb, "cancion", Musica(40), "wav");
            File.SetLastWriteTimeUtc(cancion, DateTime.UtcNow.AddHours(25));   // una cancion mas nueva que las grabaciones no aparta nada
            RocolaOsBocinasCelular.Olvida(); RocolaOsBocinasCelular.LeeCarpetas(usb);
            Si("grabaciones: la de hace dos dias se aparta y se dice, y la cancion mas nueva no aparta las buenas («" + RocolaOsBocinasCelular.Aviso + "»)",
                Array.FindAll(RocolaOsBocinasCelular.Mediciones, m => m.Ok).Length == 2 && RocolaOsBocinasCelular.Resultado != null && RocolaOsBocinasCelular.Resultado.Lugares == 2 && RocolaOsBocinasCelular.Aviso.Contains("Aparté 1 grabación vieja"));
            // sin memoria o sin grabaciones: el aviso en palabras sencillas
            string vacia = Carpeta("usbvacia");
            RocolaOsBocinasCelular.Olvida(); RocolaOsBocinasCelular.LeeCarpetas(vacia);
            Si("grabaciones: una memoria sin grabaciones lo dice («" + RocolaOsBocinasCelular.Aviso + "»)", RocolaOsBocinasCelular.Aviso.Contains("no hay grabaciones") && RocolaOsBocinasCelular.Resultado == null);
        }
        private static double MaxSube(RocolaOsBocinasResultado r, double desde, double hasta) { double m = 0; for (int i = 0; i < r.Hz.Length; i++) if (r.Hz[i] >= desde && r.Hz[i] <= hasta) m = Math.Max(m, r.Correccion[i]); return m; }
        private static string Hash(string dir)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            foreach (string f in Directory.GetFileSystemEntries(dir, "*", SearchOption.AllDirectories))
            { FileInfo i = new FileInfo(f); sb.Append(f).Append('|').Append((i.Attributes & FileAttributes.Directory) != 0 ? 0 : i.Length).Append('|').Append(i.LastWriteTimeUtc.Ticks).Append('\n'); if ((i.Attributes & FileAttributes.Directory) == 0) sb.Append(Convert.ToHexString(System.Security.Cryptography.SHA1.HashData(File.ReadAllBytes(f)))); }
            return sb.ToString();
        }
        // la tabla de lo recuperado (para el informe)
        private static void Informe(RocolaOsBocinasResultado res, RocolaOsBocinasResultado esperada, Local[] ls)
        {
            Info("tabla: Hz | local inventado (dB, media de 3 lugares, parte media en 0) | medido | correccion que sale | la que da la respuesta verdadera");
            double[] hz = { 100, 126, 160, 200, 250, 320, 400, 630, 1000, 1600, 2500, 4000, 6300, 8000, 10000 };
            foreach (double h in hz)
            {
                int k = Nodo(h);
                double v = 0; foreach (Local l in ls) v += Verdad(l)[k]; v /= ls.Length;
                Info("tabla: " + N(res.Hz[k], "0").PadLeft(6) + " | " + N(v, "0.0").PadLeft(6) + " | " + N(res.Respuesta[k], "0.0").PadLeft(6) + " | " + N(res.Correccion[k], "0.0").PadLeft(5) + " | " + N(esperada.Correccion[k], "0.0").PadLeft(5));
            }
        }

        // ================================================================ fallos
        private static string MotivoPrimero(RocolaOsBocinasMedicion m) { return m.Problemas.Count > 0 ? m.Problemas[0] : "(sirve)"; }
        private static void Fallos()
        {
            Local l = CreaLocal(0, 51);
            RocolaOsBocinasMedicion buena = RocolaOsBocinasMide.Analiza(Graba(l, new Opc { Semilla = 61 }), "buena");
            Si("fallos: la grabacion buena sirve y no trae avisos de problemas (" + buena.Resumen + ")", buena.Ok && buena.Problemas.Count == 0);
            // ganancia automatica
            RocolaOsBocinasMedicion agc = RocolaOsBocinasMide.Analiza(Graba(l, new Opc { Semilla = 62, Agc = true }), "agc");
            Si("fallos: con ganancia automatica NO sirve y dice «mueve el volumen» y la solucion de RecForge (" + MotivoPrimero(agc) + ")", !agc.Ok && MotivoPrimero(agc).Contains("moviendo el volumen") && MotivoPrimero(agc).Contains("sin procesar"));
            Info("fallos: ganancia automatica, lo que vio: " + MotivoPrimero(agc));
            // quitaruido
            RocolaOsBocinasMedicion gate = RocolaOsBocinasMide.Analiza(Graba(l, new Opc { Semilla = 63, Puerta = true }), "puerta");
            Si("fallos: con quitaruido (el silencio llega como cero) NO sirve y lo dice (" + MotivoPrimero(gate) + ")", !gate.Ok && gate.Problemas.Exists(p => p.Contains("borró el silencio")));
            // saturada
            RocolaOsBocinasMedicion sat = RocolaOsBocinasMide.Analiza(Graba(l, new Opc { Semilla = 64, GananciaDb = 38.0, Recorta = true }), "saturada");
            Si("fallos: saturada (recortada en 1,0) NO sirve y lo dice (" + MotivoPrimero(sat) + ")", !sat.Ok && sat.Problemas.Exists(p => p.Contains("saturó")));
            // cortada
            RocolaOsBocinasMedicion cor = RocolaOsBocinasMide.Analiza(Graba(l, new Opc { Semilla = 65, Lead = 2, CortaEnS = 2 + 22 }), "cortada");
            Si("fallos: cortada a mitad del barrido de bajada NO sirve y lo dice (" + MotivoPrimero(cor) + ")", !cor.Ok && cor.Problemas.Exists(p => p.Contains("se cortó")));
            // el barrido parado a media prueba, con el celular grabando: callada o con una cancion encima
            foreach (double en in new[] { 8.0, 13.0, 16.0, 19.0, 25.0 })
                foreach (bool encima in new[] { false, true })
                {
                    RocolaOsBocinasMedicion pa = RocolaOsBocinasMide.Analiza(Graba(l, new Opc { Semilla = 70, ParaEnS = en, Encima = encima }), "parado");
                    Si("fallos: barrido parado a los " + N(en, "0") + " s" + (encima ? " con musica encima" : "") + ": NO sirve y no culpa al celular (" + MotivoPrimero(pa) + ")",
                        !pa.Ok && pa.Problemas.Exists(x => x.Contains("se cortó") || x.Contains("poco el barrido")) && !pa.Problemas.Exists(x => x.Contains("moviendo el volumen")));
                }
            // sin marca
            RocolaOsBocinasMedicion sm = RocolaOsBocinasMide.Analiza(Graba(l, new Opc { Semilla = 66, SinMarca = true }), "sin marca");
            Si("fallos: sin los dos pitidos del principio NO sirve y lo dice (" + MotivoPrimero(sm) + ")", !sm.Ok && sm.Problemas.Exists(p => p.Contains("No encontré")));
            // otro sonido cualquiera (musica: un seno suelto de 1 kHz)
            float[] otro = new float[40 * Tasa]; for (int i = 0; i < otro.Length; i++) otro[i] = (float)(0.2 * Math.Sin(2 * Math.PI * 440 * i / Tasa) * (0.5 + 0.5 * Math.Sin(2 * Math.PI * 0.4 * i / Tasa)));
            Si("fallos: otro sonido cualquiera (no es el barrido) no se confunde con una grabacion buena", !RocolaOsBocinasMide.Analiza(otro, "musica").Ok);
            // muy corta
            RocolaOsBocinasMedicion corta = RocolaOsBocinasMide.Analiza(new float[3 * Tasa], "corta");
            Si("fallos: de 3 s NO sirve y dice cuanto dura el barrido (" + MotivoPrimero(corta) + ")", !corta.Ok && MotivoPrimero(corta).Contains("muy corta"));
            // silencio digital completo
            RocolaOsBocinasMedicion nada = RocolaOsBocinasMide.Analiza(new float[40 * Tasa], "silencio");
            Si("fallos: una grabacion en silencio total NO sirve", !nada.Ok);
            // demasiado ruido para oir el barrido
            RocolaOsBocinasMedicion ruido = RocolaOsBocinasMide.Analiza(Graba(l, new Opc { Semilla = 67, RuidoBarDbfs = -18, RuidoMicDbfs = -60 }), "ruidosisima");
            Si("fallos: con un ruido de bar mas fuerte que el barrido NO sirve y dice que se oye poco (" + MotivoPrimero(ruido) + ")", !ruido.Ok && ruido.Problemas.Exists(p => p.Contains("poco el barrido") || p.Contains("No encontré")));
            // un archivo que no es sonido: ffmpeg no lo lee
            string dir = Carpeta("fallos");
            File.WriteAllText(Path.Combine(dir, "falso.wav"), "esto no es un wav");
            string err; float[] f = RocolaOsBocinasMide.Lee(Path.Combine(dir, "falso.wav"), out err);
            Si("fallos: un archivo que no es sonido no se lee y lo dice (" + err + ")", f == null && err != null && err.Contains("No pude leer"));
            // el celular que baja y sube el volumen durante la grabacion SIN llegar a los pitidos: solo la subida y la bajada no coinciden
            // (una grabacion con la ganancia que se mueve despacio: dos pasadas distintas)
            Info("fallos: grabacion buena: pasadas a " + N(buena.DiferenciaRms) + " dB; con ganancia automatica a " + N(agc.DiferenciaRms) + " dB (tope " + N(RocolaOsBocinasMide.DiferenciaMaxDb, "0.0") + ")");
        }

        // ================================================================ escucha
        private static float[] Musica(int seg)
        {
            Gauss g = new Gauss(77); float[] x = new float[seg * Tasa]; double b1 = 0, b2 = 0;
            for (int i = 0; i < x.Length; i++) { double w = g.Sig(); b1 = 0.99 * b1 + w * 0.1; b2 = 0.9 * b2 + w * 0.2; x[i] = (float)(0.3 * (b1 + 0.4 * b2) + 0.05 * Math.Sin(2 * Math.PI * 140 * i / Tasa)); }
            return x;
        }
        private sealed class Fuente : NAudio.Wave.ISampleProvider
        {
            private readonly float[] x; private int pos; private readonly NAudio.Wave.WaveFormat f = NAudio.Wave.WaveFormat.CreateIeeeFloatWaveFormat(Tasa, 2);
            internal Fuente(float[] mono) { x = mono; }
            public NAudio.Wave.WaveFormat WaveFormat { get { return f; } }
            System.Func<float[], int, int, int> lp_; public int Read(Span<float> d) { return Puente.Lee(lp_ ??= Read, d); }
            public int Read(float[] b, int o, int n) { int c = Math.Min(n / 2, x.Length - pos); for (int i = 0; i < c; i++) { b[o + 2 * i] = x[pos + i]; b[o + 2 * i + 1] = x[pos + i]; } pos += c; return c * 2; }
        }
        private static void Escucha()
        {
            float[] m = Musica(6);
            double[] c = new double[RocolaOsBocinasCurva.Nodos];
            for (int i = 0; i < c.Length; i++) c[i] = Math.Round(Camp(RocolaOsBocinasCurva.NodoHz(i), 140, 0.3, -7.0) * RocolaOsBocinasCurva.Taper(i) * 10) / 10;
            RocolaOsBillar2Diseno sin = RocolaOsBillar2Diseno.Para(Tasa, new RocolaOsBillar2Params()), con = RocolaOsBillar2Diseno.Para(Tasa, new RocolaOsBillar2Params { Celular = c });
            Func<RocolaOsBillar2Diseno, float[]> corre = d => { float[] o = new float[m.Length * 2]; RocolaOsBillar2Tramo t = new RocolaOsBillar2Tramo(new Fuente(m), d, false, null); float[] b = new float[4410]; int p = 0, n; while ((n = t.Read(b, 0, b.Length)) > 0) { Array.Copy(b, 0, o, p, n); p += n; } Array.Resize(ref o, p); return o; };
            RocolaOsBocinasEscucha.Reinicia();
            float[] a = corre(sin), bb = corre(con);
            double dd = 0; for (int i = 0; i < a.Length; i += 2) dd = Math.Max(dd, Math.Abs(a[i] - bb[i]));
            Si("escucha: sin objetivo, el tramo con la correccion y el de sin ella dan cosas distintas (hay algo que oir: diferencia " + N(dd, "0.0000") + ")", dd > 0.001);
            // sin objetivo no cambia nada, bit a bit: dos corridas iguales
            float[] a2 = corre(sin);
            bool igual = a.Length == a2.Length; for (int i = 0; igual && i < a.Length; i++) igual &= a[i] == a2[i];
            Si("escucha: nadie comparando, el tramo da los mismos bytes de siempre (dos corridas iguales)", igual);
            // ahora el objetivo se pone a media cancion
            RocolaOsBillar2Tramo tr = new RocolaOsBillar2Tramo(new Fuente(m), sin, false, null);
            float[] o2 = new float[a.Length]; float[] buf = new float[4410]; int pos = 0, n2; int cambioEn = -1;
            while ((n2 = tr.Read(buf, 0, buf.Length)) > 0)
            {
                Array.Copy(buf, 0, o2, pos, n2); pos += n2;
                if (cambioEn < 0 && pos >= 2 * (int)(2.0 * Tasa)) { RocolaOsBocinasEscucha.Objetivo = con; cambioEn = pos / 2; }
            }
            RocolaOsBocinasEscucha.Objetivo = null;
            // la mezcla: f = (o2 - a)/(bb - a) donde se distinguen; debe subir de 0 a 1 sin escalones y quedar en 1
            int ini = cambioEn, fin = Math.Min(a.Length / 2, ini + (int)(1.2 * Tasa));
            double fPrev = 0; double salto = 0; bool monotona = true; int vistas = 0; double ultima = double.NaN; int llegoEn = -1;
            double[] fx = new double[fin - ini];
            for (int i = ini; i < fin; i++)
            {
                double den = bb[2 * i] - a[2 * i];
                if (Math.Abs(den) < 0.02) { fx[i - ini] = double.NaN; continue; }
                double f = (o2[2 * i] - a[2 * i]) / den; fx[i - ini] = f;
            }
            // promedios de 441 muestras donde hay datos
            List<double> medias = new List<double>(); List<int> pos2 = new List<int>();
            for (int s = 0; s + 441 <= fx.Length; s += 441) { double su = 0; int cu = 0; for (int i = s; i < s + 441; i++) if (!double.IsNaN(fx[i])) { su += fx[i]; cu++; } if (cu > 40) { medias.Add(su / cu); pos2.Add(ini + s); } }
            for (int i = 1; i < medias.Count; i++) { if (medias[i] < medias[i - 1] - 0.05) monotona = false; salto = Math.Max(salto, medias[i] - medias[i - 1]); }
            for (int i = 0; i < medias.Count; i++) if (medias[i] > 0.99 && llegoEn < 0) llegoEn = pos2[i];
            Si("escucha: pasa de sin a con en una rampa que sube sin volver atras (" + medias.Count + " medias; la mayor subida entre dos de 10 ms: " + N(salto, "0.00") + " de 1; tope 0,25)", medias.Count >= 10 && monotona && salto < 0.25);
            double seg = llegoEn > 0 ? (llegoEn - cambioEn) / (double)Tasa : -1;
            Si("escucha: llega a «con» en unos " + N(seg, "0.00") + " s (de 0,2 a 0,7: la rampa es de 0,3 s mas lo que tarda en empezar el bloque)", seg > 0.2 && seg < 0.7);
            // despues de la rampa es el otro diseno, bit a bit (misma entrada, mismos bloques: el filtro de un FIR no tiene memoria de lo anterior)
            int desde = llegoEn + (int)(0.1 * Tasa), cuenta = 0; double dmax = 0;
            for (int i = desde; i < a.Length / 2; i++) { dmax = Math.Max(dmax, Math.Abs(o2[2 * i] - bb[2 * i])); cuenta++; }
            Si("escucha: pasada la rampa lo que suena es el diseno nuevo, igual al de uno que hubiera empezado con el (diferencia maxima " + N(dmax, "0.000000") + " en " + cuenta + " muestras; tope 1e-6)", cuenta > Tasa && dmax < 1e-6);
            // antes del cambio es el otro tal cual
            double d0 = 0; for (int i = 0; i < cambioEn - 2 * 4410; i++) d0 = Math.Max(d0, Math.Abs(o2[2 * i] - a[2 * i]));
            Si("escucha: antes de pedir el cambio sale igual que sin la comparacion (diferencia " + N(d0, "0.000000") + ")", d0 == 0.0);
            // un objetivo de otro largo (otro paso alto) se ignora: ni cambia ni revienta
            RocolaOsBillar2Diseno otro = RocolaOsBillar2Diseno.Para(Tasa, new RocolaOsBillar2Params { PasoAltoHz = 120 });
            RocolaOsBocinasEscucha.Objetivo = otro;
            float[] a3 = corre(sin); RocolaOsBocinasEscucha.Objetivo = null;
            bool ig3 = a3.Length == a.Length; for (int i = 0; ig3 && i < a.Length; i++) ig3 &= a3[i] == a[i];
            Si("escucha: un objetivo que no es compatible (otro largo de filtro) se ignora y el tramo sale como siempre", ig3);
            // (52, S1) un tramo armado PARA MEDIR (sigueLaComparacion=false) ignora el objetivo de la comparacion: su salida sale igual que sin comparar;
            // el de sonar (por omision) si lo sigue. Con el codigo de antes el de medir seguia al objetivo y esto falla.
            {
                RocolaOsBocinasEscucha.Objetivo = con;
                Func<bool, float[]> corre2 = sigue => { float[] o = new float[m.Length * 2]; RocolaOsBillar2Tramo t = new RocolaOsBillar2Tramo(new Fuente(m), sin, false, null, null, sigue); float[] b = new float[4410]; int p = 0, n; while ((n = t.Read(b, 0, b.Length)) > 0) { Array.Copy(b, 0, o, p, n); p += n; } Array.Resize(ref o, p); return o; };
                float[] medido = corre2(false), sonado = corre2(true);
                RocolaOsBocinasEscucha.Objetivo = null;
                bool igM = medido.Length == a.Length; for (int i = 0; igM && i < a.Length; i++) igM &= medido[i] == a[i];
                double dS = 0; for (int i = 0; i < Math.Min(sonado.Length, bb.Length); i += 2) dS = Math.Max(dS, Math.Abs(sonado[i] - a[i]));
                Si("escucha (S1): armado para medir, el tramo NO sigue la comparacion (sale bit a bit como sin comparar)", igM);
                Si("escucha (S1): armado para sonar, el tramo si sigue la comparacion (diferencia " + N(dS, "0.0000") + ")", dS > 0.001);
            }
            RocolaOsBocinasEscucha.Reinicia();
            // la que se esta oyendo, sin guardar: ParamsDeAjustes la usa para sonar y NO para medir
            RocolaOsBocinasEscucha.Candidata = c;
            Si("escucha: sin escuchar, la candidata no entra en los parametros (ni para sonar ni para medir)", RocolaOsBillar2.ParamsDeAjustes(0).Celular == null && RocolaOsBillar2.ParamsDeAjustes(1).Celular == null);
            RocolaOsBocinasEscucha.Reinicia();
        }


        // ================================================================ total (la cuenta de punta a punta: T no se cuenta dos veces)
        private static double[] Quedara(double[] resp, double[] guardada, double inclinacion, out double[] tn)
        {
            RocolaOsBillar2Params p = new RocolaOsBillar2Params { Celular = guardada, Inclinacion = inclinacion, ConPasoAlto = false };
            double[] y = new double[RocolaOsBocinasCurva.Nodos]; tn = new double[y.Length];
            for (int i = 0; i < y.Length; i++)
            {
                double f = RocolaOsBocinasCurva.NodoHz(i);
                double v = RocolaOsBillar2Curva.Claridad(f, p.ClaridadMenos, p.ClaridadMas);
                y[i] = resp[i] + RocolaOsBillar2Curva.CurvaDb(f, p) - v;   // R + C - V (C ya lleva T, el celular y V)
                tn[i] = RocolaOsBillar2Curva.Objetivo(f, inclinacion);
            }
            y = RocolaOsBocinasMide.Media500a2k(y); tn = RocolaOsBocinasMide.Media500a2k(tn);
            return y;
        }
        private static double peorEnBanda(double[] y, double[] tn, RocolaOsBocinasResultado r) { double m = 0; for (int i = 0; i < y.Length; i++) if (RocolaOsBocinasCurva.Taper(i) >= 1.0 && r.Motivo[i].Length == 0) m = Math.Max(m, Math.Abs(y[i] - tn[i])); return m; }
        private static void Total()
        {
            double incl = RocolaOsBillar2Curva.InclinacionDeFabrica;
            Local[] ls = { CreaLocal(0, 21), CreaLocal(1, 22), CreaLocal(2, 23) };
            List<RocolaOsBocinasMedicion> ms = new List<RocolaOsBocinasMedicion>();
            for (int i = 0; i < 3; i++) ms.Add(RocolaOsBocinasMide.Analiza(Graba(ls[i], new Opc { Semilla = 90 + i }), "lugar" + i));
            RocolaOsBocinasResultado res = RocolaOsBocinasCurva.Calcula(ms, incl);
            Si("total: las 3 grabaciones fingidas sirven y salen una curva (" + (res == null ? "nada" : res.Lugares + " lugares") + ")", res != null && res.Lugares == 3);
            if (res == null) return;
            double[] tn; double[] y = Quedara(res.Respuesta, res.Guardar, incl, out tn);
            // lo que pasaria con el fallo de antes (D = x(e), sin restar T): T dos veces
            double[] y2 = Quedara(res.Respuesta, res.Correccion, incl, out tn);
            // LO QUE SE OYE ES R + x(e) (T no entra dos veces): lo que queda contra T es EXACTAMENTE e + x(e), lo que las reglas (zona muerta, 70-80 %, subir poco)
            // dejan sin corregir. Se comprueba la identidad en todos los nodos de la banda, y el +-1,5 dB donde |e| <= 1,6 (mas alla, que quede algo es el diseno)
            double idNueva = 0, idVieja = 0, peor15 = 0; int n15 = 0;
            for (int i = 0; i < y.Length; i++)
            {
                if (RocolaOsBocinasCurva.Taper(i) < 1.0) continue;
                double e = res.Desvio[i], esperado = e + res.Correccion[i];
                idNueva = Math.Max(idNueva, Math.Abs((y[i] - tn[i]) - esperado));
                idVieja = Math.Max(idVieja, Math.Abs((y2[i] - tn[i]) - esperado));
                if (Math.Abs(e) <= 1.6 && res.Motivo[i].Length == 0) { n15++; peor15 = Math.Max(peor15, Math.Abs(y[i] - tn[i])); }
            }
            Si("total: lo que se oye (R + curva del billar - claridad) menos T es e + x(e) con " + N(idNueva) + " dB de diferencia como mucho (tope 0,25: redondeo a decimas y la media de 500 Hz a 2 kHz); con la regla de antes (D = x(e), T dos veces) la diferencia era " + N(idVieja) + " dB", idNueva <= 0.25 && idVieja > 0.25);
            Si("total: donde el local se apartaba de T 1,6 dB o menos (" + n15 + " nodos sin hueco), lo que se oye queda a " + N(peor15) + " dB de T (tope 1,5)", n15 > 5 && peor15 <= 1.5);
            double apartadoAntes = 0, apartadoDespues = 0;
            for (int i = 0; i < y.Length; i++) if (RocolaOsBocinasCurva.Taper(i) >= 1.0 && res.Motivo[i].Length == 0 && Math.Abs(res.Desvio[i]) > 1.0) { apartadoAntes += Math.Abs(res.Desvio[i]); apartadoDespues += Math.Abs(y[i] - tn[i]); }
            Info("total: apartado total de T fuera de la zona muerta y sin hueco: " + N(apartadoAntes, "0.0") + " dB antes y " + N(apartadoDespues, "0.0") + " dB despues; el peor nodo de la banda queda a " + N(peorEnBanda(y, tn, res), "0.0") + " dB");
            // fuera de la banda: R + T como sin correccion
            double fuera = 0; RocolaOsBillar2Params sinc = new RocolaOsBillar2Params { Inclinacion = incl, ConPasoAlto = false };
            for (double f = 30; f < 12000; f *= 1.07) if (f < 100 || f > 10159) { double a = RocolaOsBillar2Curva.CurvaDb(f, new RocolaOsBillar2Params { Celular = res.Guardar, Inclinacion = incl, ConPasoAlto = false }), b = RocolaOsBillar2Curva.CurvaDb(f, sinc); fuera = Math.Max(fuera, Math.Abs(a - b)); }
            Si("total: fuera de 100 Hz a 10 kHz la curva del billar con la correccion es la misma que sin ella (" + N(fuera, "0.000") + " dB)", fuera < 1e-9);
            // (b) un local que ya cae como T: casi nada que corregir, y lo que se oye es T (no 2T)
            double[] tdb = new double[RocolaOsBocinasCurva.Nodos]; for (int i = 0; i < tdb.Length; i++) tdb[i] = RocolaOsBillar2Curva.Objetivo(RocolaOsBocinasCurva.NodoHz(i), incl);
            RocolaOsBocinasMedicion lt = Med(f => RocolaOsBillar2Curva.Objetivo(f, incl));
            RocolaOsBocinasResultado rt = RocolaOsBocinasCurva.Calcula(new List<RocolaOsBocinasMedicion> { lt }, incl);
            double mx = 0; foreach (double c0 in rt.Correccion) mx = Math.Max(mx, Math.Abs(c0));
            double[] yt = Quedara(rt.Respuesta, rt.Guardar, incl, out tn); double dt = 0; for (int i = 0; i < yt.Length; i++) if (RocolaOsBocinasCurva.Taper(i) >= 1.0) dt = Math.Max(dt, Math.Abs(yt[i] - tn[i]));
            double dtViejo = 0; double[] yv = Quedara(rt.Respuesta, rt.Correccion, incl, out tn); for (int i = 0; i < yv.Length; i++) if (RocolaOsBocinasCurva.Taper(i) >= 1.0) dtViejo = Math.Max(dtViejo, Math.Abs(yv[i] - tn[i]));
            Si("total (b): un local que ya cae como T casi no se corrige (|x(e)| maximo " + N(mx) + " dB) y lo que se oye queda en T (a " + N(dt) + " dB; con la regla de antes habria quedado a " + N(dtViejo) + " dB, T dos veces)", mx <= 0.3 && dt <= 0.3);
            // (c) cambiar la inclinacion despues de guardar: lo que se oye sigue la T nueva
            foreach (double nueva in new[] { -1.5, -0.25, 0.0 })
            {
                double[] y3 = Quedara(res.Respuesta, res.Guardar, nueva, out tn); double pc = 0, id = 0; int nc = 0;
                for (int i = 0; i < y3.Length; i++)
                {
                    if (RocolaOsBocinasCurva.Taper(i) < 1.0) continue;
                    id = Math.Max(id, Math.Abs((y3[i] - tn[i]) - (res.Desvio[i] + res.Correccion[i])));
                    if (res.Motivo[i].Length > 0 || Math.Abs(res.Desvio[i]) > 0.9) continue;
                    nc++; pc = Math.Max(pc, Math.Abs(y3[i] - tn[i]));
                }
                Si("total (c): con la inclinacion cambiada a " + N(nueva) + " dB/oct despues de guardar, lo que se oye sigue la T nueva: queda a e + x(e) de ella (a " + N(id) + " dB de lo calculado; tope 0,25: es lo mismo que con la inclinacion de antes, no cambia con ella) y a " + N(pc) + " dB de T donde el local se apartaba menos de 0,9 dB (" + nc + " nodos; tope 1,0)", nc > 5 && pc <= 1.0 && id <= 0.25);
            }
        }

        // ================================================================ guarda
        private static void Guarda(string dir)
        {
            Si("guarda: Rocola OS encendido y una carpeta de datos (ROCOLA_OS=1 ROCOLA_DATOS=...)", RocolaOs.Activo && dir != null);
            if (!RocolaOs.Activo) return;
            double[] c = new double[RocolaOsBocinasCurva.Nodos];
            for (int i = 0; i < c.Length; i++) c[i] = Math.Round(Camp(RocolaOsBocinasCurva.NodoHz(i), 140, 0.3, -7.0) * RocolaOsBocinasCurva.Taper(i) * 10) / 10;
            string h0 = RocolaOsBillar2.Huella();
            Si("guarda: sin nada guardado no hay correccion (ni Guardada ni Vigente) y la huella de la medida es la de siempre", RocolaOsBocinasCelular.Guardada() == null && RocolaOsBocinasCelular.Vigente() == null && !h0.Contains("cel"));
            // la afinacion de 8 bandas puesta: manda mientras no haya correccion
            RocolaOs.PonAjuste(RocolaOsBillar2.KPunto + "1", "72;74;73;71;70;69;67;61");
            Si("guarda: con la afinacion de 8 bandas sola, los parametros la traen", RocolaOsBillar2.ParamsDeAjustes().Afinacion != null && RocolaOsBillar2.ParamsDeAjustes().Celular == null);
            string hA = RocolaOsBillar2.Huella();
            Si("guarda: «Quedarme con la correccion» la guarda", RocolaOsBocinasCelular.Guarda(c, 3));
            RocolaOs.GuardaYa();
            string archivo = Path.Combine(dir, "rocola_os.txt");
            string[] lineas = File.Exists(archivo) ? File.ReadAllLines(archivo) : new string[0];
            string linea = Array.Find(lineas, l => l.StartsWith("bocinas_celular_curva=", StringComparison.Ordinal));
            Si("guarda: rocola_os.txt tiene la curva con la fecha de hoy y 3 lugares (" + (linea ?? "").Length + " caracteres)", linea != null && linea.Contains(DateTime.Now.ToString("yyyy-MM-dd")) && linea.Contains("|3|"));
            RocolaOsBocinasGuardada g = RocolaOsBocinasCelular.LeeGuardada();
            bool igual = g != null && g.Lugares == 3; for (int i = 0; igual && i < c.Length; i++) igual &= Math.Abs(g.Curva[i] - c[i]) < 1e-9;
            Si("guarda: se vuelve a leer igual", igual);
            RocolaOsBillar2Params p = RocolaOsBillar2.ParamsDeAjustes();
            Si("guarda: ahora los parametros traen la correccion y SIN la afinacion de 8 bandas (las dos a la vez, nunca)", p.Celular != null && p.Afinacion == null);
            string hB = RocolaOsBillar2.Huella();
            Si("guarda: la huella de la medida cambia (" + hA + " -> " + hB + "): lo medido de cada cancion con la B se pide otra vez", hB != hA && hB.Contains(";cel"));
            // (la 59) guardar una vez: apretar otra vez no la escribe de nuevo (no cambia la fecha que ya tenia)
            string vieja = "2026-01-02|3|" + RocolaOsBocinasCurva.Texto(c);
            RocolaOs.PonAjuste(RocolaOsBocinasCelular.KCurva, vieja);
            Si("guarda: la misma curva otra vez no se vuelve a escribir", RocolaOsBocinasCelular.Guarda(c, 3) && RocolaOsBocinasCelular.LeeGuardada().Fecha == "2026-01-02" && RocolaOsBocinasCelular.YaGuardada(c));
            RocolaOs.PonAjuste(RocolaOsBocinasCelular.KUsar, "0");
            Si("guarda: con el interruptor apagado vuelve la afinacion de 8 bandas y la huella de antes (" + RocolaOsBillar2.Huella() + ")", RocolaOsBillar2.ParamsDeAjustes().Celular == null && RocolaOsBillar2.ParamsDeAjustes().Afinacion != null && RocolaOsBillar2.Huella() == hA);
            RocolaOs.PonAjuste(RocolaOsBocinasCelular.KUsar, "1");
            Si("guarda: lo que no vale no se acepta (40 numeros, 99 dB, fecha rara)", !RocolaOs.PonAjuste(RocolaOsBocinasCelular.KCurva, "2026-12-04|3|1;2;3") && !RocolaOs.PonAjuste(RocolaOsBocinasCelular.KCurva, "hoy|3|" + RocolaOsBocinasCurva.Texto(c)) && !RocolaOs.PonAjuste(RocolaOsBocinasCelular.KUsar, "si"));
            // lo que se esta comparando
            double[] otra = (double[])c.Clone(); for (int i = 0; i < otra.Length; i++) otra[i] = Math.Max(-8, otra[i] * 0.5);
            RocolaOsBocinasEscucha.Candidata = otra; RocolaOsBocinasEscucha.Pide(false);
            string hMedir = RocolaOsBillar2.Huella();
            Si("guarda: mientras se escucha otra, esa suena (los parametros de sonar la traen) pero la huella de la MEDIDA sigue siendo la de la guardada", RocolaOsBillar2.ParamsDeAjustes(0).Celular[Nodo(140)] == otra[Nodo(140)] && hMedir == hB);
            RocolaOsBocinasEscucha.Termina();
            Si("guarda: al terminar de escuchar, suena la guardada", RocolaOsBillar2.ParamsDeAjustes(0).Celular[Nodo(140)] == c[Nodo(140)]);
            RocolaOsBocinasCelular.Quita();
            RocolaOs.GuardaYa();
            lineas = File.Exists(archivo) ? File.ReadAllLines(archivo) : new string[0];
            Si("guarda: «Quitar» deja el archivo sin la curva y la huella vuelve a la de la afinacion (" + RocolaOsBillar2.Huella() + ")", Array.Find(lineas, l => l.StartsWith("bocinas_celular_curva=", StringComparison.Ordinal)) == null && RocolaOsBillar2.Huella() == hA);
            RocolaOs.PonAjuste(RocolaOsBillar2.KPunto + "1", "");
            RocolaOsBocinasEscucha.Reinicia();
        }
    }
}
