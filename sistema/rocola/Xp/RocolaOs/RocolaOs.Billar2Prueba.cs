// LA ORDEN DE PRUEBA DE LAS PIEZAS DE LA CADENA NUEVA DEL BILLAR (B; Pruebas/RocolaOs/billar-nuevo/prueba.sh; CADENA_NUEVA_B.md). No hace nada en la
// rocola: `rocola-xp --prueba-billar2 PARTE...` corre aqui con SENALES SINTETICAS y acaba el programa (RocolaOs.Ordenes.cs). Cada comprobacion
// es una linea «BIEN ...» o «MAL ...» (y «INFO ...» para los numeros que se apuntan); sale con 0 solo si todo es BIEN. Las partes:
//   fft         la FFT real contra la DFT directa, y ida y vuelta
//   mono        el mono: lo mono pasa igual, un canal al reves no se cancela (volteado), las dos leyes (-6 y -3 dB) frente a la ganancia de despues
//   pasoalto    el paso alto solo: su respuesta contra el Butterworth de 24 dB/oct, la fase lineal (simetrica: retardo de grupo constante, 0) y el
//               eco previo de un golpe de bombo
//   curva       la curva del billar sola (objetivo + afinacion + claridad) contra lo pedido; total: con el paso alto
//   noche       el corte de noche en la misma curva: dia, noche entera, a medias y una rampa sin escalones
//   bajo        el bajo virtual por bandas (impares y pares): encendido de fabrica, las bandas suman la fuente, sus armonicos con una nota
//               (y en pares sin los impares), homogeneo (a -20 y a 0 dBFS, 20 dB exactos), sin continua, sin aliasing (nada fuera de los
//               armonicos), la intermodulacion con dos notas (bajo y bombo de cumbia y banda) contra el de antes (|x| de todo junto), lo que sale
//               y el eco previo de un bombo
//   bajonoche   (1-12-2026, M4) de noche el bajo virtual baja lo mismo que los graves: con 0 dB bit a bit como antes, con 8 dB lo que suma queda 8 dB
//               mas bajo y lo demas igual, y la medida de la cancion no cambia
//   constante   ganancia constante: ruido rosa con escalones de +-10 dB, cada pieza y todo junto, contra la misma sin escalones (y un compresor
//               de juguete, que tiene que fallar: la prueba si ve la dinamica)
//   disco       disco continuo: dos pistas seguidas contra una sola, sin escalon ni chasquido en el cambio (y sin heredar, el escalon que habria)
//   afinacion   la afinacion de varios puntos (formas, recorte de los extremos, huecos, topes)
//   guarda DIR  la afinacion y los ajustes en rocola_os.txt de DIR (con ROCOLA_OS=billar_nuevo y ROCOLA_DATOS=DIR): guardar y volver a leer
//   pasa E S B  (herramienta) un archivo crudo en coma flotante estereo de 44,1 kHz (E) por el tramo B de fabrica, con el bajo virtual (B = 1) o
//               sin el (0), a S (crudo en coma flotante estereo): para mirar con las cuentas de otras pruebas lo que hace el tramo solo
//   cpu         lo que cuesta (ms de procesador por segundo de musica, la mejor de 3) y lo que tarda el diseno
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;

namespace Rocola
{
    internal static class RocolaOsBillar2Prueba
    {
        private static int bien, mal;
        private const int Tasa = 44100;
        private static string N(double v, string f = "0.000") { return v.ToString(f, CultureInfo.InvariantCulture); }
        private static void Si(string que, bool ok) { if (ok) { bien++; Console.WriteLine("BIEN  " + que); } else { mal++; Console.WriteLine("MAL   " + que); } }
        private static void Info(string que) { Console.WriteLine("INFO  " + que); }
        private static double Db(double a) { return 20.0 * Math.Log10(Math.Max(1e-300, Math.Abs(a))); }

        internal static int Corre(string[] a)
        {
            bien = 0; mal = 0;
            if (a.Length == 0) a = new[] { "fft", "mono", "pasoalto", "curva", "noche", "bajo", "bajonoche", "constante", "disco", "afinacion", "cpu" };
            for (int i = 0; i < a.Length; i++)
            {
                string p = a[i];
                Console.WriteLine("== " + p);
                switch (p)
                {
                    case "fft": Fft(); break;
                    case "mono": Mono(); break;
                    case "pasoalto": PasoAlto(); break;
                    case "curva": Curva(); break;
                    case "noche": Noche(); break;
                    case "bajo": Bajo(); break;
                    case "bajonoche": BajoNoche(); break;
                    case "cuna": Cuna(); break;   // (55, NA) la cuna y la presencia de la noche (no va en la lista de siempre: las 98 de siempre siguen siendo 98)
                    case "constante": Constante(); break;
                    case "disco": Disco(); break;
                    case "afinacion": Afinacion(); break;
                    case "guarda": if (i + 1 < a.Length) Guarda(a[++i]); else { Si("guarda: falta la carpeta", false); } break;
                    case "cpu": Cpu(); break;
                    case "pasa": if (i + 3 < a.Length) PasaArchivo(a[++i], a[++i], a[++i] == "1"); else { Si("pasa: faltan ENTRADA SALIDA BAJO", false); } break;
                    default: Console.Error.WriteLine("parte desconocida: " + p); return 2;
                }
            }
            Console.WriteLine(mal == 0 ? "TODO BIEN (" + bien + " comprobaciones)" : mal + " MAL de " + (bien + mal));
            return mal == 0 ? 0 : 1;
        }

        // ================================================================ lo comun
        // UN ORIGEN de un arreglo intercalado; entrega a trozos de los tamanos dados (para probar lecturas partidas)
        private sealed class Origen : NAudio.Wave.ISampleProvider
        {
            private readonly float[] d; private int p; private readonly int[] trozos; private int t;
            private readonly NAudio.Wave.WaveFormat f;
            internal Origen(float[] datos, int canales, int tasa, params int[] trozosMax) { d = datos; f = NAudio.Wave.WaveFormat.CreateIeeeFloatWaveFormat(tasa, canales); trozos = trozosMax; }
            public NAudio.Wave.WaveFormat WaveFormat { get { return f; } }
            System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // (30-11-2026, rendimiento) el delegado guardado en un campo: sin reservar uno por lectura
            public int Read(float[] b, int o, int c)
            {
                if (trozos != null && trozos.Length > 0) { c = Math.Min(c, trozos[t % trozos.Length]); t++; }
                int n = Math.Min(c, d.Length - p);
                if (n <= 0) return 0;
                Array.Copy(d, p, b, o, n); p += n; return n;
            }
        }
        // todo lo que sale de una etapa, leyendo a trozos raros (441, 1031, 3, 4096...)
        private static float[] Saca(NAudio.Wave.ISampleProvider s, int esperadas)
        {
            List<float> r = new List<float>(esperadas + 16);
            float[] b = new float[8192];
            int[] pide = { 441, 1031, 3, 4096, 882, 1 };
            int k = 0;
            while (true)
            {
                int n = s.Read(b, 0, pide[k++ % pide.Length]);
                if (n <= 0) break;
                for (int i = 0; i < n; i++) r.Add(b[i]);
            }
            return r.ToArray();
        }
        private static RocolaOsBillar2Params Plano() { RocolaOsBillar2Params p = new RocolaOsBillar2Params(); p.ConPasoAlto = false; p.ConCurva = false; return p; }
        private static RocolaOsBillar2Params SoloPasoAlto(double hz) { RocolaOsBillar2Params p = new RocolaOsBillar2Params(); p.PasoAltoHz = hz; p.ConCurva = false; return p; }
        private static readonly double[] AfinaPrueba = { -3.0, 2.0, -2.5, 0.0, 1.0, -1.5, 1.5, -4.0 };
        private static RocolaOsBillar2Params Completa(bool bajo)
        {
            RocolaOsBillar2Params p = new RocolaOsBillar2Params(); p.Afinacion = (double[])AfinaPrueba.Clone(); p.BajoVirtual = bajo; return p;
        }
        private static RocolaOsBillar2Tramo Tramo(RocolaOsBillar2Params p, float[] estereo, bool voltear, Func<double> mezcla, params int[] trozos)
        {
            return new RocolaOsBillar2Tramo(new Origen(estereo, 2, Tasa, trozos), RocolaOsBillar2Diseno.Para(Tasa, p), voltear, mezcla);
        }
        private static float[] Pasa(RocolaOsBillar2Params p, float[] estereo, bool voltear = false, Func<double> mezcla = null)
        {
            return Saca(Tramo(p, estereo, voltear, mezcla), estereo.Length);
        }
        private static float[] Izquierdo(float[] e) { float[] r = new float[e.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = e[2 * i]; return r; }
        private static float[] Estereo(float[] l, float[] r) { float[] e = new float[2 * l.Length]; for (int i = 0; i < l.Length; i++) { e[2 * i] = l[i]; e[2 * i + 1] = r[i]; } return e; }
        private static double Rms(float[] x, int desde, int hasta) { double s = 0; for (int i = desde; i < hasta; i++) s += (double)x[i] * x[i]; return Math.Sqrt(s / Math.Max(1, hasta - desde)); }
        private static double Pico(float[] x) { double m = 0; foreach (float v in x) m = Math.Max(m, Math.Abs(v)); return m; }
        // la amplitud de un tono de f Hz (Goertzel, ventana rectangular de [desde, hasta))
        private static double Tono(float[] x, int desde, int hasta, double f)
        {
            double w = 2.0 * Math.PI * f / Tasa, c = 2.0 * Math.Cos(w), s1 = 0, s2 = 0;
            for (int i = desde; i < hasta; i++) { double s = x[i] + c * s1 - s2; s2 = s1; s1 = s; }
            double re = s1 - s2 * Math.Cos(w), im = s2 * Math.Sin(w);
            return 2.0 * Math.Sqrt(re * re + im * im) / (hasta - desde);
        }
        // ruido rosa (el filtro de Paul Kellet, como el de AfinarLocal.cs), a 'rms' eficaz
        private static float[] Rosa(int n, uint semilla, double rms)
        {
            double b0 = 0, b1 = 0, b2 = 0, b3 = 0, b4 = 0, b5 = 0, b6 = 0;
            double[] y = new double[n]; double s2 = 0;
            for (int i = 0; i < n; i++)
            {
                semilla = semilla * 1664525u + 1013904223u;
                double w = (semilla >> 8) * (2.0 / 16777216.0) - 1.0;
                b0 = 0.99886 * b0 + w * 0.0555179; b1 = 0.99332 * b1 + w * 0.0750759; b2 = 0.96900 * b2 + w * 0.1538520;
                b3 = 0.86650 * b3 + w * 0.3104856; b4 = 0.55000 * b4 + w * 0.5329522; b5 = -0.7616 * b5 - w * 0.0168980;
                double p = b0 + b1 + b2 + b3 + b4 + b5 + b6 + w * 0.5362; b6 = w * 0.115926;
                y[i] = p; s2 += p * p;
            }
            double k = rms / Math.Sqrt(s2 / n);
            float[] r = new float[n]; for (int i = 0; i < n; i++) r[i] = (float)(y[i] * k);
            return r;
        }
        private static float[] Seno(int n, double f, double amp, double fase = 0)
        {
            float[] r = new float[n]; for (int i = 0; i < n; i++) r[i] = (float)(amp * Math.Sin(2.0 * Math.PI * f * i / Tasa + fase)); return r;
        }
        // LA RESPUESTA AL IMPULSO de una etapa (los dos canales con el mismo impulso en el centro de 2^17 cuadros): lo que sale en L
        private const int LargoImpulso = 131072, CentroImpulso = 65536;
        private static float[] Impulso(RocolaOsBillar2Params p)
        {
            float[] l = new float[LargoImpulso]; l[CentroImpulso] = 1f;
            return Izquierdo(Pasa(p, Estereo(l, l)));
        }
        // su espectro (la FFT de la respuesta, con el centro del impulso en 0): real si la fase es cero
        private static void Espectro(float[] h, out double[] re, out double[] im)
        {
            double[] x = new double[LargoImpulso];
            for (int i = 0; i < LargoImpulso; i++) x[i] = h[(i + CentroImpulso) % LargoImpulso];
            re = new double[LargoImpulso / 2 + 1]; im = new double[LargoImpulso / 2 + 1];
            new RocolaOsBillar2Fft(LargoImpulso).Adelante(x, 0, re, im);
        }
        private static double[] Frecuencias(double desde, double hasta, int n) { double[] f = new double[n]; for (int i = 0; i < n; i++) f[i] = desde * Math.Pow(hasta / desde, i / (n - 1.0)); return f; }
        private static double Interp(double[] re, double f) { double k = f * LargoImpulso / Tasa; int i = (int)k; double t = k - i; return re[i] + (re[Math.Min(re.Length - 1, i + 1)] - re[i]) * t; }

        // ================================================================ fft
        private static void Fft()
        {
            Random r = new Random(7);
            foreach (int n in new[] { 16, 64, 1024 })
            {
                double[] x = new double[n]; for (int i = 0; i < n; i++) x[i] = r.NextDouble() * 2 - 1;
                double[] re = new double[n / 2 + 1], im = new double[n / 2 + 1];
                RocolaOsBillar2Fft f = new RocolaOsBillar2Fft(n);
                f.Adelante(x, 0, re, im);
                double err = 0, mx = 0;
                for (int k = 0; k <= n / 2; k++)
                {
                    double sr = 0, si = 0;
                    for (int j = 0; j < n; j++) { double a = -2.0 * Math.PI * k * j / n; sr += x[j] * Math.Cos(a); si += x[j] * Math.Sin(a); }
                    err = Math.Max(err, Math.Max(Math.Abs(sr - re[k]), Math.Abs(si - im[k]))); mx = Math.Max(mx, Math.Sqrt(sr * sr + si * si));
                }
                double[] y = new double[n]; f.Atras(re, im, y, 0);
                double ev = 0; for (int i = 0; i < n; i++) ev = Math.Max(ev, Math.Abs(y[i] - x[i]));
                Si("fft " + n + ": contra la DFT directa, error " + err.ToString("0.0e0", CultureInfo.InvariantCulture) + " de " + N(mx, "0.0") + "; ida y vuelta " + ev.ToString("0.0e0", CultureInfo.InvariantCulture), err < 1e-10 * Math.Max(1, mx) && ev < 1e-12);
            }
        }

        // ================================================================ mono
        private static void Mono()
        {
            int n = 44100;
            float[] x = Rosa(n, 11, 0.1), z = new float[n], menos = new float[n];
            for (int i = 0; i < n; i++) menos[i] = -x[i];
            RocolaOsBillar2Params p = Plano();
            float[] o = Pasa(p, Estereo(x, x));
            double e = 0; bool igual = true;
            for (int i = 0; i < n; i++) { e = Math.Max(e, Math.Abs(o[2 * i] - x[i])); if (o[2 * i] != o[2 * i + 1]) igual = false; }
            Si("mono: lo que ya es mono (L = R) sale igual (error " + e.ToString("0.0e0", CultureInfo.InvariantCulture) + ") y L = R bit a bit", e < 1e-6 && igual);
            o = Pasa(p, Estereo(x, menos), false);
            Si("mono: un canal al reves SIN voltear se cancela (lo que sale: " + N(Db(Rms(o, 0, o.Length) / Rms(x, 0, n)), "0.0") + " dB): por eso la medida tiene que decirlo", Rms(o, 0, o.Length) < 1e-6 * Rms(x, 0, n));
            o = Pasa(p, Estereo(x, menos), true);
            e = 0; for (int i = 0; i < n; i++) e = Math.Max(e, Math.Abs(o[2 * i] - x[i]));
            Si("mono: un canal al reves, volteado ((L - R)/2): no se cancela, sale la musica entera (error " + e.ToString("0.0e0", CultureInfo.InvariantCulture) + ")", e < 1e-6);
            o = Pasa(p, Estereo(x, z));
            e = 0; for (int i = 0; i < n; i++) e = Math.Max(e, Math.Abs(o[2 * i] - 0.5f * x[i]));
            Si("mono: un canal mudo da la mitad (-6 dB; la ganancia de despues lo sube; los arreglos copian el que suena)", e < 1e-6);

            // LAS DOS LEYES: (L + R)/2 (-6 dB) y (L + R)/raiz de 2 (-3 dB), con cuatro materiales. La ganancia de la cancion se mide DESPUES (con la
            // sonoridad y el pico real de lo que sale): una constante delante no cambia nada de lo que se oye. Lo que importa es no subir picos.
            float[] voz = Rosa(n, 21, 0.1), anchoL = Rosa(n, 31, 0.1), anchoR = Rosa(n, 41, 0.1);
            string[] nombre = { "mono (L = R)", "estereo sin correlacion", "mezcla (voz al centro + ancho)", "todo a un lado" };
            bool plr = true, picos = true;
            for (int m = 0; m < 4; m++)
            {
                float[] L = new float[n], R = new float[n];
                for (int i = 0; i < n; i++)
                {
                    if (m == 0) { L[i] = voz[i]; R[i] = voz[i]; }
                    else if (m == 1) { L[i] = anchoL[i]; R[i] = anchoR[i]; }
                    else if (m == 2) { L[i] = voz[i] + 0.6f * anchoL[i]; R[i] = voz[i] + 0.6f * anchoR[i]; }
                    else { L[i] = voz[i]; R[i] = 0; }
                }
                double rIn = Math.Sqrt(0.5 * (Rms(L, 0, n) * Rms(L, 0, n) + Rms(R, 0, n) * Rms(R, 0, n))), pIn = Math.Max(Pico(L), Pico(R));
                double[] ley = { 0.5, Math.Sqrt(0.5) };
                double[] plrDe = new double[2];
                string t = "";
                for (int k = 0; k < 2; k++)
                {
                    float[] s = new float[n]; for (int i = 0; i < n; i++) s[i] = (float)(ley[k] * (L[i] + R[i]));
                    double rr = Rms(s, 0, n), pp = Pico(s);
                    plrDe[k] = Db(pp) - Db(rr);
                    t += (k == 0 ? " -6 dB: " : "; -3 dB: ") + "eficaz " + N(Db(rr / rIn), "+0.0;-0.0") + " dB, pico " + N(Db(pp / pIn), "+0.0;-0.0") + " dB";
                    if (k == 0 && pp > pIn * (1 + 1e-6)) picos = false;
                }
                if (Math.Abs(plrDe[0] - plrDe[1]) > 0.01) plr = false;
                Info("mono, " + nombre[m] + ":" + t + " (pico/eficaz " + N(plrDe[0], "0.00") + " dB con las dos)");
            }
            Si("mono: la proporcion pico/eficaz es la misma con las dos leyes (la ganancia de despues las deja iguales)", plr);
            Si("mono: con -6 dB el pico nunca pasa del de la entrada (con -3 dB lo mono sube 3 dB)", picos);
        }

        // ================================================================ paso alto
        private static void PasoAlto()
        {
            foreach (double fc in new[] { 80.0, 50.0, 120.0 })
            {
                float[] h = Impulso(SoloPasoAlto(fc));
                double hm = 0, asim = 0;
                for (int k = 0; k < 20000; k++) { hm = Math.Max(hm, Math.Abs(h[CentroImpulso + k])); asim = Math.Max(asim, Math.Abs(h[CentroImpulso + k] - h[CentroImpulso - k])); }
                double[] re, im; Espectro(h, out re, out im);
                double fase = 0;
                for (int k = 1; k < re.Length; k++) { double mag = Math.Sqrt(re[k] * re[k] + im[k] * im[k]); if (mag > 1e-3) fase = Math.Max(fase, Math.Abs(Math.Atan2(im[k], Math.Abs(re[k])))); }
                Si("paso alto " + fc + " Hz: fase lineal (la respuesta es simetrica alrededor del impulso: " + asim.ToString("0.0e0", CultureInfo.InvariantCulture) + " de " + N(hm, "0.00")
                    + "; fase " + fase.ToString("0.0e0", CultureInfo.InvariantCulture) + " rad: retardo de grupo constante, 0 muestras, sobre -60 dB)", asim < 1e-6 * hm && fase < 1e-4);
                double err20 = 0, err40 = 0, rizo = 0; string tabla = "";
                foreach (double f in Frecuencias(10, 20000, 300))
                {
                    double t = Db(RocolaOsBillar2Curva.PasoAlto(f, fc)), g = Db(Interp(re, f));
                    if (t > -20) err20 = Math.Max(err20, Math.Abs(g - t));
                    if (t > -40) err40 = Math.Max(err40, Math.Abs(g - t));
                    if (f > 2 * fc) rizo = Math.Max(rizo, Math.Abs(g));
                }
                foreach (double f in new[] { 20.0, fc / 2, fc, 1.5 * fc, 2 * fc, 1000.0 }) tabla += " " + N(f, "0") + " Hz " + N(Db(Interp(re, f)), "0.00");
                Info("paso alto " + fc + " Hz:" + tabla + " dB");
                Si("paso alto " + fc + " Hz: contra el Butterworth de cuarto orden, " + N(err20, "0.0000") + " dB donde esta sobre -20 dB y " + N(err40, "0.000") + " sobre -40; rizo arriba de 2 fc " + N(rizo, "0.0000") + " dB",
                    err20 < 0.02 && err40 < 0.2 && rizo < 0.03);
                double a40 = -Db(Interp(re, fc / 2));
                Si("paso alto " + fc + " Hz: 24 dB por octava (una octava abajo quita " + N(a40, "0.0") + " dB)", a40 > 23.5 && a40 < 24.6);
            }
            // EL ORDEN (12, 18 o 24 dB por octava) Y EL ECO PREVIO DE UN GOLPE (el precio de la fase lineal): un bombo de 50 Hz que empieza de golpe en
            // el cuadro c (y uno de 60 Hz); lo que sale ANTES de c, frente al golpe que entra; y lo que se le quita al golpe (amplificador y conos)
            int n = 65536, c = 32768;
            double ecoDe4 = 0;
            foreach (int orden in new[] { 2, 3, 4 })
            {
                RocolaOsBillar2Params po = SoloPasoAlto(80); po.Orden = orden;
                string t = "";
                foreach (double fb in new[] { 50.0, 60.0 })
                {
                    float[] b = new float[n];
                    for (int i = c; i < n; i++) { double tt = (i - c) / (double)Tasa; b[i] = (float)(0.5 * Math.Sin(2 * Math.PI * fb * tt) * Math.Exp(-tt / 0.08)); }
                    float[] o = Izquierdo(Pasa(po, Estereo(b, b)));
                    double antes = 0, entra = 0, sale = 0, pk = 0; int primero = c;
                    for (int i = 0; i < c; i++) antes += (double)o[i] * o[i];
                    for (int i = c; i < n; i++) { entra += (double)b[i] * b[i]; sale += (double)o[i] * o[i]; pk = Math.Max(pk, Math.Abs(o[i])); }
                    for (int i = 0; i < c; i++) if (Math.Abs(o[i]) > pk * 1e-3) { primero = i; break; }
                    double eco = 10 * Math.Log10(antes / entra);
                    if (orden == 4) ecoDe4 = Math.Max(ecoDe4 == 0 ? -999 : ecoDe4, eco);
                    t += "; bombo de " + N(fb, "0") + " Hz: le quita " + N(-10 * Math.Log10((antes + sale) / entra), "0.0") + " dB, eco previo " + N(eco, "0.0") + " dB del golpe desde "
                        + N((c - primero) * 1000.0 / Tasa, "0") + " ms antes";
                }
                Info("paso alto 80 Hz de " + (6 * orden) + " dB/oct: a 40 Hz " + N(Db(RocolaOsBillar2Curva.PasoAlto(40, 80, orden)), "0.0") + " dB, a 120 Hz " + N(Db(RocolaOsBillar2Curva.PasoAlto(120, 80, orden)), "0.00")
                    + ", a 160 Hz " + N(Db(RocolaOsBillar2Curva.PasoAlto(160, 80, orden)), "0.00") + t);
            }
            Si("paso alto 24 dB/oct: el eco previo de un bombo de 50-60 Hz queda 20 dB o mas por debajo del golpe que entra (" + N(ecoDe4, "0.0") + " dB)", ecoDe4 < -20);
        }

        // ================================================================ curva
        private static void Curva()
        {
            RocolaOsBillar2Params p = Completa(false); p.ConPasoAlto = false;
            float[] h = Impulso(p);
            double[] re, im; Espectro(h, out re, out im);
            double err = 0; string tabla = "";
            foreach (double f in Frecuencias(20, 20000, 300)) err = Math.Max(err, Math.Abs(Db(Interp(re, f)) - RocolaOsBillar2Curva.CurvaDb(f, p)));
            foreach (double f in RocolaOsBillar2Curva.Centros) tabla += " " + N(f, "0") + " " + N(RocolaOsBillar2Curva.CurvaDb(f, p), "+0.0;-0.0");
            Info("curva de prueba (afinacion " + string.Join(" ", Array.ConvertAll(AfinaPrueba, v => N(v, "+0.0;-0.0"))) + ", objetivo -0.75 dB/oct, claridad -2/+2):" + tabla);
            Si("curva sola: lo que hace contra lo pedido, " + N(err, "0.0000") + " dB de 20 Hz a 20 kHz", err < 0.05);
            double asim = 0, hm = 0;
            for (int k = 0; k < 20000; k++) { hm = Math.Max(hm, Math.Abs(h[CentroImpulso + k])); asim = Math.Max(asim, Math.Abs(h[CentroImpulso + k] - h[CentroImpulso - k])); }
            Si("curva sola: fase lineal (simetrica, " + asim.ToString("0.0e0", CultureInfo.InvariantCulture) + ")", asim < 1e-6 * hm);
            // los topes: cortes hasta -9, subidas hasta +3
            RocolaOsBillar2Params q = new RocolaOsBillar2Params(); q.Afinacion = new double[] { -6, 3, 3, -6, -6, 3, 3, 2 }; q.ClaridadMenos = 4; q.ClaridadMas = 3; q.Inclinacion = -1.5;
            double mn = 99, mx = -99;
            foreach (double f in Frecuencias(20, 20000, 400)) { double v = RocolaOsBillar2Curva.CurvaDb(f, q); mn = Math.Min(mn, v); mx = Math.Max(mx, v); }
            Si("curva: con todo al extremo, de " + N(mn, "0.0") + " a " + N(mx, "+0.0") + " dB (topes -9 y +3)", mn >= -9.0001 && mx <= 3.0001);
            // y la de fabrica sin medir
            RocolaOsBillar2Params d = new RocolaOsBillar2Params();
            tabla = ""; foreach (double f in new[] { 63.0, 125, 250, 315, 500, 1000, 2000, 2828, 4000, 8000, 16000 }) tabla += " " + N(f, "0") + " " + N(RocolaOsBillar2Curva.TotalDb(f, d, false), "+0.0;-0.0");
            Info("la de fabrica sin afinacion (paso alto 80, objetivo -0.75, claridad -2/+2), en dB:" + tabla);
            // con el paso alto: todo junto
            RocolaOsBillar2Params t = Completa(false);
            h = Impulso(t); Espectro(h, out re, out im);
            err = 0;
            foreach (double f in Frecuencias(20, 20000, 300)) { double tt = RocolaOsBillar2Curva.TotalDb(f, t, false); if (tt > -20) err = Math.Max(err, Math.Abs(Db(Interp(re, f)) - tt)); }
            Si("total (paso alto y curva en un solo filtro): contra lo pedido, " + N(err, "0.0000") + " dB donde esta sobre -20 dB", err < 0.05);
        }

        // ================================================================ la cuna y la presencia de la noche (55, NA; RocolaOs.NocheForma.cs)
        private static void Cuna()
        {
            Si("cuna: -12 dB hasta el paso alto, 0 dB desde 2,125 veces el paso alto (170 Hz con 80) y a medias en medio",
                RocolaOsBillar2Curva.CunaDb(50, 80) == -12.0 && RocolaOsBillar2Curva.CunaDb(80, 80) == -12.0 && RocolaOsBillar2Curva.CunaDb(170, 80) == 0.0 && RocolaOsBillar2Curva.CunaDb(400, 80) == 0.0
                && Math.Abs(RocolaOsBillar2Curva.CunaDb(80 * Math.Sqrt(2.125), 80) + 6.0) < 1e-9);
            RocolaOsBillar2Params p0 = Completa(false); p0.NocheHz = 80;
            RocolaOsBillar2Params p1 = Completa(false); p1.NocheHz = 80; p1.NocheForma = 1;
            RocolaOsBillar2Diseno d0 = RocolaOsBillar2Diseno.Para(Tasa, p0), d1 = RocolaOsBillar2Diseno.Para(Tasa, p1);
            Si("cuna: con la forma 0 (hoy) y el corte de noche en el paso alto (80 y 80) no hay filtro de noche, como siempre", d0.Noche == null && d0.NocheRel == null && !p0.Clave().Contains("cuna"));
            Si("cuna: con la forma 1 el diseno trae el filtro de noche con la cuna, su clave lo dice y la huella de la medida es la misma que sin ella", d1.Noche != null && d1.NocheRel != null && p1.Clave().Contains(";cuna") && p0.Huella() == p1.Huella());
            RocolaOsBillar2Params sinNoche = Completa(false); sinNoche.NocheForma = 1;
            Si("cuna: sin corte de noche (0: el modo noche sin corte ni madrugada) la forma 1 no trae nada", RocolaOsBillar2Diseno.Para(Tasa, sinNoche).Noche == null);
            // la respuesta de verdad (impulso por el tramo): dia y noche entera; la de noche es la de dia mas la cuna
            double errNoche = 0, errDia = 0;
            foreach (double m in new[] { 0.0, 1.0 })
            {
                double mm = m;
                float[] l = new float[LargoImpulso]; l[CentroImpulso] = 1f;
                float[] h = Izquierdo(Pasa(p1, Estereo(l, l), false, () => mm));
                double[] re, im; Espectro(h, out re, out im);
                foreach (double f in Frecuencias(30, 20000, 300))
                {
                    double t = RocolaOsBillar2Curva.TotalDb(f, p1, m == 1.0);
                    if (t > -25) { double e = Math.Abs(Db(Interp(re, f)) - t); if (m == 1.0) errNoche = Math.Max(errNoche, e); else errDia = Math.Max(errDia, e); }
                }
            }
            Si("cuna: de dia la respuesta es la de siempre (" + N(errDia, "0.0000") + " dB de error) y con la noche entera la de siempre MAS la cuna (" + N(errNoche, "0.0000") + " dB)", errDia < 0.05 && errNoche < 0.05);
            int k100 = (int)Math.Round(100.0 * d1.N / Tasa), k125 = (int)Math.Round(125.0 * d1.N / Tasa), k200 = (int)Math.Round(200.0 * d1.N / Tasa);
            double a100 = Db(d1.NocheRel[k100]), a125 = Db(d1.NocheRel[k125]), a200 = Db(d1.NocheRel[k200]);
            Si("cuna: el bajo virtual de noche pasa por la cuna: " + N(a100, "0.0") + " dB a 100 Hz, " + N(a125, "0.0") + " a 125 y " + N(a200, "0.0") + " a 200 (la de la musica, banda por banda)",
                Math.Abs(a100 - RocolaOsBillar2Curva.CunaDb((double)k100 * Tasa / d1.N, 80)) < 0.001 && Math.Abs(a125 - RocolaOsBillar2Curva.CunaDb((double)k125 * Tasa / d1.N, 80)) < 0.001 && Math.Abs(a200) < 0.001);
            // con la cuna el tramo ya no baja el bajo virtual por los graves del estante (los 8 dB de SalaLocal): el factor se queda en 1
            int n = 2 * Tasa; float[] rosa = Rosa(n, 5, 0.1), nota = Seno(n, 55.0, 0.15);
            for (int i = 0; i < n; i++) rosa[i] += nota[i];
            float[] e2 = Estereo(rosa, rosa);
            RocolaOsBillar2Params b0 = Completa(true); b0.NocheHz = 80; RocolaOsBillar2Params b1 = Completa(true); b1.NocheHz = 80; b1.NocheForma = 1;
            RocolaOsBillar2Tramo t0 = new RocolaOsBillar2Tramo(new Origen(e2, 2, Tasa), RocolaOsBillar2Diseno.Para(Tasa, b0), false, null, () => 8.0);
            RocolaOsBillar2Tramo t1 = new RocolaOsBillar2Tramo(new Origen(e2, 2, Tasa), RocolaOsBillar2Diseno.Para(Tasa, b1), false, () => 1.0, () => 8.0);
            Saca(t0, e2.Length); Saca(t1, e2.Length);
            Si("cuna: el bajo virtual baja 8 dB con los graves de noche de hoy (" + N(Db(t0.BajoNocheFactor), "0.00") + " dB) y con la cuna ya no (" + N(Db(t1.BajoNocheFactor), "0.00") + " dB: va por la cuna)", Math.Abs(Db(t0.BajoNocheFactor) + 8.0) < 0.01 && t1.BajoNocheFactor == 1.0);
            // LA PRESENCIA
            double nd = Form1.RocolaOsNocheDbHoy();
            Si("presencia: la noche de ahora baja " + N(nd, "0.00") + " dB (el porcentaje por omision)", nd < -1.0 && nd > -12.0);
            int m3 = 2 * Tasa; float[] tono = Seno(m3, 3000, 0.3); float[] grave = Seno(m3, 300, 0.3), medio = Seno(m3, 1000, 0.3);
            Func<float[], float, double, double, float[]> pasaP = delegate (float[] x, float f, double maxDb, double dummy)
            {
                Form1.RocolaOsPublicaNoche(f);
                return Saca(new RocolaOsNochePresencia(new Origen(Estereo(x, x), 2, Tasa), maxDb), 2 * x.Length);
            };
            try
            {
                float[] dia = Estereo(tono, tono), sal = pasaP(tono, 1f, 1.5, 0);
                bool igual = dia.Length == sal.Length; for (int i = 0; igual && i < dia.Length; i++) if (dia[i] != sal[i]) igual = false;
                Si("presencia: de dia (el volumen de la noche sin bajar) no toca nada, bit a bit", igual);
                float lleno = (float)Math.Pow(10.0, nd / 20.0);
                double g3 = Db(Tono(Izquierdo(pasaP(tono, lleno, 1.5, 0)), Tasa / 2, m3, 3000) / 0.3);
                Si("presencia: con la noche entera y 1,5 dB, el tono de 3 kHz sube " + N(g3, "0.000") + " dB (1,5 +-0,03)", Math.Abs(g3 - 1.5) < 0.03);
                double gm = Db(Tono(Izquierdo(pasaP(tono, (float)Math.Pow(10.0, nd / 2 / 20.0), 1.5, 0)), Tasa / 2, m3, 3000) / 0.3);
                Si("presencia: a la mitad de la bajada (la misma rampa del volumen) sube " + N(gm, "0.000") + " dB (0,75 +-0,03)", Math.Abs(gm - 0.75) < 0.03);
                double gt = Db(Tono(Izquierdo(pasaP(tono, lleno, 10.0, 0)), Tasa / 2, m3, 3000) / 0.3);
                Si("presencia: nunca sube mas de lo que baja el volumen (pedida de 10 dB: " + N(gt, "0.000") + " dB; la noche baja " + N(-nd, "0.000") + ")", Math.Abs(gt + nd) < 0.03);
                double g300 = Db(Tono(Izquierdo(pasaP(grave, lleno, 1.5, 0)), Tasa / 2, m3, 300) / 0.3), g1k = Db(Tono(Izquierdo(pasaP(medio, lleno, 1.5, 0)), Tasa / 2, m3, 1000) / 0.3);
                Si("presencia: es una campana de 3 kHz: a 300 Hz " + N(g300, "0.000") + " dB y a 1 kHz " + N(g1k, "0.00") + " dB", Math.Abs(g300) < 0.05 && g1k > 0.0 && g1k < 0.75);
            }
            finally { Form1.RocolaOsPublicaNoche(1f); }
        }

        // ================================================================ noche
        private static void Noche()
        {
            RocolaOsBillar2Params p = Completa(false); p.NocheHz = 110;
            RocolaOsBillar2Diseno d = RocolaOsBillar2Diseno.Para(Tasa, p);
            Si("noche: con el corte de noche (110 Hz) mayor que el paso alto (80), el diseno trae el filtro de noche", d.Noche != null);
            RocolaOsBillar2Params q = Completa(false); q.NocheHz = 70;
            Si("noche: con el corte de noche (70 Hz) menor que el paso alto (80), no hay otro filtro (el de dia ya corta mas)", RocolaOsBillar2Diseno.Para(Tasa, q).Noche == null);
            foreach (double m in new[] { 0.0, 0.5, 1.0 })
            {
                double mm = m;
                float[] l = new float[LargoImpulso]; l[CentroImpulso] = 1f;
                float[] h = Izquierdo(Pasa(p, Estereo(l, l), false, () => mm));
                double[] re, im; Espectro(h, out re, out im);
                double err = 0;
                foreach (double f in Frecuencias(20, 20000, 300))
                {
                    double dia = Math.Pow(10, RocolaOsBillar2Curva.TotalDb(f, p, false) / 20), noche = Math.Pow(10, RocolaOsBillar2Curva.TotalDb(f, p, true) / 20);
                    double t = Db(dia + m * (noche - dia));
                    if (t > -20) err = Math.Max(err, Math.Abs(Db(Interp(re, f)) - t));
                }
                Si("noche: con la mezcla en " + N(m, "0.0") + ", una sola curva (" + (m == 0 ? "la de dia" : m == 1 ? "el paso alto en 110 Hz" : "entre las dos") + "): " + N(err, "0.0000") + " dB", err < 0.05);
            }
            // la rampa: de dia a noche entera en 2 s sobre un tono de 95 Hz; lo que sale no da saltos (la derivada no pasa de la del tono)
            int n = 6 * Tasa;
            float[] s = Seno(n, 95, 0.5);
            long cuadro = 0; int bb = d.B;
            Func<double> rampa = delegate { double v = Math.Max(0, Math.Min(1, (cuadro - Tasa) / (2.0 * Tasa))); cuadro += bb; return v; };   // (se pide una vez por bloque de B cuadros: asi avanza como el reloj)
            float[] o = Izquierdo(Saca(new RocolaOsBillar2Tramo(new Origen(Estereo(s, s), 2, Tasa), d, false, rampa), 2 * n));
            double salto = 0, natural = 2 * Math.PI * 95 / Tasa * 0.5;
            for (int i = Tasa / 2; i < n - Tasa / 2; i++) salto = Math.Max(salto, Math.Abs(o[i + 1] - o[i]));
            Si("noche: la mezcla en rampa (0 a 1 en 2 s, tomada por bloque y en linea recta dentro de el): el paso mas grande entre dos muestras es " + N(salto / natural, "0.000") + " del de un tono de 95 Hz", salto <= natural * 1.02);
        }


        // ================================================================ el bajo virtual de noche (1-12-2026, M4)
        // de noche el modo noche baja el grave (SalaLocal.GravesNocheDb: 8 dB de fabrica, 12 de madrugada) con un estante de 120 Hz que casi no toca
        // los armonicos del bajo virtual (de 100 a 320 Hz): el tramo multiplica lo que suma el bajo virtual por 10^(-G/20), G leido una vez por bloque
        private static void BajoNoche()
        {
            int n = 3 * Tasa;
            float[] rl = Rosa(n, 11, 0.1), rr = Rosa(n, 22, 0.1), nota = Seno(n, 55.0, 0.15);   // (musica con grave: ruido rosa y una nota de 55 Hz, con armonicos en la banda del bajo)
            for (int i = 0; i < n; i++) { rl[i] += nota[i]; rr[i] += nota[i]; }
            float[] e = Estereo(rl, rr);
            RocolaOsBillar2Params con = ConBajo(RocolaOsBillar2Bajo.ModoImpares), sin = Completa(false);
            Func<double, RocolaOsBillar2Params, float[]> pasa = delegate (double g, RocolaOsBillar2Params p)
            {
                Func<double> gn = g < 0 ? null : (Func<double>)delegate { return g; };
                return Saca(new RocolaOsBillar2Tramo(new Origen(e, 2, Tasa), RocolaOsBillar2Diseno.Para(Tasa, p), false, null, gn), e.Length);
            };
            float[] hoy = Pasa(con, e), nulo = pasa(-1, con), cero = pasa(0, con);
            bool igual = hoy.Length == nulo.Length && hoy.Length == cero.Length;
            for (int i = 0; igual && i < hoy.Length; i++) if (hoy[i] != nulo[i] || hoy[i] != cero[i]) igual = false;
            Si("bajonoche: con 0 dB de graves de noche (y sin leerlos) la salida es identica, bit a bit, a la de hoy", igual);
            float[] ocho = pasa(8.0, con), sinB = pasa(0, sin), sinB8 = pasa(8.0, sin);
            bool igualSin = sinB.Length == sinB8.Length; for (int i = 0; igualSin && i < sinB.Length; i++) if (sinB[i] != sinB8[i]) igualSin = false;
            Si("bajonoche: sin bajo virtual los graves de noche no cambian nada del tramo (bit a bit)", igualSin);
            // lo que suma el bajo virtual = con - sin; con 8 dB queda 8 dB mas bajo (la de 0 dB es la de hoy)
            int a = Tasa / 2, z = n - Tasa / 2;
            double e0 = 0, e8 = 0, resto = 0, ref0 = 0;
            for (int i = 0; i < n; i++)
            {
                double b0 = (double)cero[2 * i] - sinB[2 * i], b8 = (double)ocho[2 * i] - sinB[2 * i];
                if (i >= a && i < z) { e0 += b0 * b0; e8 += b8 * b8; }
                resto = Math.Max(resto, Math.Abs((double)ocho[2 * i] - b8 - sinB[2 * i]));   // (0 por construccion: lo que no es el bajo; se mide abajo con la tolerancia de la cuenta)
                ref0 = Math.Max(ref0, Math.Abs(sinB[2 * i]));
            }
            double bajaDb = 10.0 * Math.Log10(Math.Max(1e-300, e8) / Math.Max(1e-300, e0));
            Si("bajonoche: con 8 dB la parte del bajo virtual (con menos sin) queda " + N(-bajaDb, "0.00") + " dB mas baja (8,0 +-0,1)", Math.Abs(-bajaDb - 8.0) <= 0.1);
            // lo demas igual: con 8 dB menos el bajo bajado a mano sale lo mismo que sin bajo virtual (lo que no es el bajo no se movio)
            double dif = 0;
            double f8 = Math.Pow(10.0, -8.0 / 20.0);
            for (int i = 0; i < n; i++) dif = Math.Max(dif, Math.Abs((double)ocho[2 * i] - (sinB[2 * i] + f8 * ((double)cero[2 * i] - sinB[2 * i]))));
            Si("bajonoche: y lo demas igual: la salida con 8 dB es la de sin bajo mas el bajo de hoy por 10^(-8/20) (a lo mas " + (dif / ref0).ToString("0.0e0", CultureInfo.InvariantCulture) + " del pico)", dif < 1e-5 * ref0);
            // el escalon entre dos bloques con la rampa de una hora: 0,0009 dB por bloque de 86 ms (8 dB en 3 600 s); con «Probar» (0,5 dB por bloque) tampoco se oye
            double bloque = 86.0 / 1000.0, rampaHora = 8.0 / 3600.0 * bloque;
            Si("bajonoche: con la rampa de una hora el factor cambia " + N(rampaHora, "0.0000") + " dB por bloque (milesimas de dB: no se oye)", rampaHora < 0.005);
            // la medida de la cancion no cambia con los graves de noche puestos: la cadena B armada para medir no los lee
            // (55: de fabrica va la cuna, noche_forma=1, y con ella el bajo virtual de noche pasa por la cuna y no por los graves de noche: lo de M4
            // se mira con la forma 0, la de antes, y con la 1 solo que lo que se mide no cambia)
            float prev = Form1.RocolaOsGravesNocheDb;
            string formaAntes = RocolaOs.Ajuste(RocolaOsNocheForma.KForma);
            try
            {
                foreach (string forma in new[] { "0", "1" })
                {
                    // (sin ROCOLA_OS no se puede cambiar la clave: se mira solo la forma que vale, la de fabrica)
                    if (!RocolaOs.PonAjuste(RocolaOsNocheForma.KForma, forma) && RocolaOs.AjusteEntero(RocolaOsNocheForma.KForma).ToString(CultureInfo.InvariantCulture) != forma)
                    { Console.WriteLine("INFO  bajonoche: sin ROCOLA_OS no se puede poner noche_forma=" + forma + " (se mira con ROCOLA_OS=1)"); continue; }
                    float[] baseM, conNoche;
                    Form1.RocolaOsGravesNocheDb = 0f; baseM = Saca(Form1.RocolaOsBillar2Arma(new Origen(e, 2, Tasa), false, true), e.Length);
                    Form1.RocolaOsGravesNocheDb = 8f; conNoche = Saca(Form1.RocolaOsBillar2Arma(new Origen(e, 2, Tasa), false, true), e.Length);
                    float[] suena = Saca(Form1.RocolaOsBillar2Arma(new Origen(e, 2, Tasa), false, false), e.Length);
                    Form1.RocolaOsGravesNocheDb = 0f; float[] suena0 = Saca(Form1.RocolaOsBillar2Arma(new Origen(e, 2, Tasa), false, false), e.Length);
                    bool igualM = baseM.Length == conNoche.Length; for (int i = 0; igualM && i < baseM.Length; i++) if (baseM[i] != conNoche[i]) igualM = false;
                    bool difiere = false; for (int i = 0; i < suena.Length && i < suena0.Length; i++) if (suena[i] != suena0[i]) { difiere = true; break; }
                    if (forma == "0") Si("bajonoche (noche_forma=0, el estante): lo que sale para MEDIR la cancion es lo mismo con 8 dB de graves de noche puestos (bit a bit), y la que suena si cambia", igualM && difiere);
                    else Si("bajonoche (noche_forma=1, la cuna, de fabrica): lo que sale para MEDIR la cancion es lo mismo con 8 dB de graves de noche puestos (bit a bit)", igualM);
                }
            }
            finally { Form1.RocolaOsGravesNocheDb = prev; RocolaOs.PonAjuste(RocolaOsNocheForma.KForma, formaAntes); }
        }

        // ================================================================ bajo virtual (por bandas, 28-11-2026)
        // lo que suma el bajo virtual = lo que sale con el menos lo que sale sin el (todo lo demas es lineal e igual en los dos)
        private static float[] SoloBajo(RocolaOsBillar2Params con, float[] mono)
        {
            RocolaOsBillar2Params sin = con.Copia(); sin.BajoVirtual = false;
            float[] e = Estereo(mono, mono);
            float[] oc = Izquierdo(Pasa(con, e)), os = Izquierdo(Pasa(sin, e));
            float[] d = new float[mono.Length]; for (int i = 0; i < d.Length; i++) d[i] = oc[i] - os[i];
            return d;
        }
        private static RocolaOsBillar2Params ConBajo(int modo, double db = RocolaOsBillar2Bajo.MezclaDeFabricaDb)
        {
            RocolaOsBillar2Params p = Completa(true); p.BajoModo = modo; p.BajoVirtualDb = db; return p;
        }
        // EL DE ANTES (hasta el 28-11-2026), para comparar: |x| de toda la fuente junta (la fuente ideal: 1 - |paso alto| sin lo de debajo de 25 Hz,
        // de fase cero, sobre la senal periodica) y sus filtros de despues a la tasa entera (paso alto de 4.o en 80 Hz y paso bajo de 2.o en 320 Hz),
        // con su mezcla (el 2.o armonico a 'db' de la nota)
        private static float[] BajoDeAntes(float[] x, int periodo, double db)
        {
            double[] u = new double[periodo]; for (int i = 0; i < periodo; i++) u[i] = x[i];
            RocolaOsBillar2Fft f = new RocolaOsBillar2Fft(periodo);
            double[] re = new double[periodo / 2 + 1], im = new double[periodo / 2 + 1];
            f.Adelante(u, 0, re, im);
            for (int k = 0; k <= periodo / 2; k++)
            {
                double hz = (double)k * Tasa / periodo, g = (1.0 - RocolaOsBillar2Curva.PasoAlto(hz, 80)) * RocolaOsBillar2Curva.PasoAlto2(hz, RocolaOsBillar2Bajo.FuenteBajoHz);
                re[k] *= g; im[k] *= g;
            }
            f.Atras(re, im, u, 0);
            RocolaOsBillar2Bajo.Coefs c = RocolaOsBillar2Bajo.Coefs.Para(Tasa, 80);
            double[] z = new double[6];
            double k2 = Math.Pow(10.0, db / 20.0) / (4.0 / (3.0 * Math.PI));
            float[] y = new float[x.Length];
            for (int i = 0; i < x.Length; i++) y[i] = (float)(k2 * c.Uno(z, Math.Abs(u[i % periodo])));
            return y;
        }
        // EL ESPECTRO de 'fftN' cuadros desde 'desde' (amplitud de cada bin; la senal tiene periodos justos en la ventana: sin ventana)
        private static double[] Espectro(float[] x, int desde, int fftN)
        {
            double[] u = new double[fftN]; for (int i = 0; i < fftN; i++) u[i] = x[desde + i];
            double[] re = new double[fftN / 2 + 1], im = new double[fftN / 2 + 1];
            new RocolaOsBillar2Fft(fftN).Adelante(u, 0, re, im);
            double[] a = new double[fftN / 2 + 1]; for (int k = 0; k <= fftN / 2; k++) a[k] = 2.0 * Math.Sqrt(re[k] * re[k] + im[k] * im[k]) / fftN;
            return a;
        }
        // LO QUE SALE CON DOS NOTAS (bins k1 y k2 de la ventana): la energia de la intermodulacion (p·k1 + q·k2 con p y q no nulos, hasta 8) y de lo
        // demas (ni armonico ni intermodulacion: aliasing o imagenes) frente a la de los armonicos de las dos, en dB; y lo mas fuerte que no es armonico
        private static void Reparte(double[] a, int k1, int k2, int fftN, out double imd, out double otro, out string fuerte)
        {
            double harm = 0, im = 0, ot = 0, tope = 0; for (int b = 1; b < a.Length; b++) tope = Math.Max(tope, a[b]);
            double mf = 0; int bf = 0; bool fImd = false;
            int hasta = (int)(1200.0 * fftN / Tasa);
            for (int b = 1; b <= hasta && b < a.Length; b++)
            {
                if (a[b] < tope * 1e-6) continue;   // (debajo de -120 dB del mas fuerte: el redondeo)
                double e = a[b] * a[b];
                if (b % k1 == 0 || (k2 > 0 && b % k2 == 0)) { harm += e; continue; }
                bool esImd = false;
                if (k2 > 0) for (int pp = -8; pp <= 8 && !esImd; pp++) { if (pp == 0) continue; int r = b - pp * k1; if (r != 0 && r % k2 == 0 && Math.Abs(r / k2) <= 8) esImd = true; }
                if (esImd) im += e; else ot += e;
                if (a[b] > mf) { mf = a[b]; bf = b; fImd = esImd; }
            }
            imd = im > 0 ? 10 * Math.Log10(im / harm) : -999; otro = ot > 0 ? 10 * Math.Log10(ot / harm) : -999;
            fuerte = bf > 0 ? N(bf * (double)Tasa / fftN, "0.0") + " Hz (" + (fImd ? "intermodulacion" : "otro") + ") a " + N(Db(mf / tope), "0.0") + " dB del mas fuerte" : "nada";
        }
        // las componentes mas fuertes de lo que sale (Hz, dB frente a 'refAmp', que es: armonico de cual, o intermodulacion)
        private static string Componentes(double[] a, int k1, int k2, int fftN, double refAmp, int cuantas)
        {
            List<int> bins = new List<int>();
            int hasta = (int)(700.0 * fftN / Tasa);
            for (int b = 2; b < hasta; b++) if (a[b] > a[b - 1] && a[b] >= a[b + 1] && a[b] > refAmp * 1e-4) bins.Add(b);
            bins.Sort((x, y) => a[y].CompareTo(a[x]));
            string t = "";
            for (int i = 0; i < Math.Min(cuantas, bins.Count); i++)
            {
                int b = bins[i];
                string que = b % k1 == 0 ? (b / k1) + ".o de " + N(k1 * (double)Tasa / fftN, "0.0") : (k2 > 0 && b % k2 == 0) ? (b / k2) + ".o de " + N(k2 * (double)Tasa / fftN, "0.0") : "INTERMODULACION";
                t += (i > 0 ? "; " : "") + N(b * (double)Tasa / fftN, "0.0") + " Hz " + N(Db(a[b] / refAmp), "0.0") + " dB (" + que + ")";
            }
            return t;
        }

        private static void Bajo()
        {
            // ---- lo de fabrica y el diseno
            Si("bajo: de fabrica ENCENDIDO, impares y -10 dB (billar_bajo_virtual=" + RocolaOs.Ajuste(RocolaOsBillar2.KBajo) + ", _modo=" + RocolaOs.Ajuste(RocolaOsBillar2.KBajoModo) + ", _db=" + RocolaOs.Ajuste(RocolaOsBillar2.KBajoDb) + ")",
                RocolaOs.Ajuste(RocolaOsBillar2.KBajo) == "1" && RocolaOs.Ajuste(RocolaOsBillar2.KBajoModo) == "impares" && RocolaOs.Ajuste(RocolaOsBillar2.KBajoDb) == "-10"
                && RocolaOsBillar2.ParamsDeAjustes().BajoVirtual && RocolaOsBillar2.ParamsDeAjustes().BajoModo == RocolaOsBillar2Bajo.ModoImpares);
            RocolaOsBillar2Params con = ConBajo(RocolaOsBillar2Bajo.ModoImpares), sin = Completa(false);
            RocolaOsBillar2Diseno dc = RocolaOsBillar2Diseno.Para(Tasa, con), ds = RocolaOsBillar2Diseno.Para(Tasa, sin);
            Si("bajo: el diseno con y sin el bajo virtual tiene el mismo filtro de dia (K " + dc.K + " y " + ds.K + ")", dc.K == ds.K && dc.TapsDia.Length == ds.TapsDia.Length && dc.Bajo != null);
            RocolaOsBillar2Bajo.Banco bb = dc.Bajo;
            Info("bajo: " + bb.Bandas + " bandas de 1/3 de octava (" + bb.Bandas_Texto() + " Hz), a 1/" + bb.D + " de la tasa (" + N(bb.TasaBaja, "0") + " Hz, FFT compleja de " + bb.M
                + "), cada banda +-" + bb.Kb + " coeficientes (" + N(bb.Kb * 1000.0 / Tasa, "0") + " ms), el paso bajo de vuelta +-" + bb.Ku + "; bins +0.." + bb.KP + " y -1..-" + bb.KN + " de la FFT de " + bb.N);
            // las bandas suman la fuente entera (sus pesos suman 1 y sus FIR, el FIR de la fuente)
            double peor = 0;
            for (double f = 5; f < 2000; f *= 1.01) { double sp = 0; for (int b = 0; b < bb.Bandas; b++) sp += bb.Peso(b, f); peor = Math.Max(peor, Math.Abs(sp - 1)); }
            Si("bajo: los pesos de las bandas suman 1 (a lo mas " + peor.ToString("0.0e0", CultureInfo.InvariantCulture) + " de 5 Hz a 2 kHz)", peor < 1e-12);
            double peorF = 0, fuenteMax = 0;
            for (int k = 1; k <= bb.KP; k++)
            {
                double hz = (double)k * Tasa / bb.N, g = 0;
                for (int b = 0; b < bb.Bandas; b++) g += bb.Gp[b][k];
                double ideal = 2.0 * (1.0 - RocolaOsBillar2Curva.PasoAlto(hz, 80)) * RocolaOsBillar2Curva.PasoAlto2(hz, RocolaOsBillar2Bajo.FuenteBajoHz);
                peorF = Math.Max(peorF, Math.Abs(g - ideal)); fuenteMax = Math.Max(fuenteMax, ideal);
            }
            Si("bajo: la suma de las bandas (analiticas: el doble en las frecuencias positivas) es la fuente (la de +-" + N(bb.Kb * 1000.0 / Tasa, "0") + " ms): a lo mas " + N(peorF / fuenteMax, "0.0000") + " de su maximo (" + N(Db(1 + peorF / fuenteMax), "0.00") + " dB)", peorF < 0.02 * fuenteMax);
            string tf = ""; foreach (double f in new[] { 20.0, 40, 80, 160, 320, 640, 1280 }) tf += " " + N(f, "0") + " " + N(Db(bb.Post.Respuesta(f)), "0.0");
            Info("bajo: los filtros de despues, a la tasa baja (paso alto 24 dB/oct en 80 Hz, paso bajo 12 dB/oct en 320 Hz), dB:" + tf);
            string tu = ""; foreach (double f in new[] { 500.0, 1000, 1378, 2000, 2756, 3500, 3858, 5512, 8000 }) { int k = (int)Math.Round(f * bb.N / Tasa); tu += " " + N(f, "0") + " " + N(Db(bb.Ufac[Math.Min(k, bb.N / 2)] / (bb.D * RocolaOsBillar2Bajo.Mezcla(bb.MezclaDb))), "0.0"); }
            Info("bajo: el paso bajo de vuelta a la tasa entera, dB:" + tu);

            // ---- UNA NOTA: sus armonicos (y nada mas), en los dos modos
            int fftN = 65536, k0 = 67; double f0 = k0 * (double)Tasa / fftN;
            int n = 4 * Tasa;
            foreach (int modo in new[] { RocolaOsBillar2Bajo.ModoImpares, RocolaOsBillar2Bajo.ModoPares })
            {
                string nm = RocolaOsBillar2Bajo.NombreModo(modo);
                RocolaOsBillar2Params pm = ConBajo(modo);
                float[][] bv = new float[2][];
                double[] arm2 = new double[2];
                for (int a = 0; a < 2; a++)
                {
                    float[] s1 = Seno(n, f0, a == 0 ? 0.1 : 1.0);
                    bv[a] = SoloBajo(pm, s1);
                    arm2[a] = Tono(bv[a], Tasa, Tasa + fftN, 2 * f0);
                }
                double dif = Db(arm2[1]) - Db(arm2[0]);
                Si("bajo " + nm + ": homogeneo: el 2.o armonico a 0 dBFS y a -20 dBFS se lleva " + N(dif, "0.0000") + " dB (20 exactos)", Math.Abs(dif - 20.0) < 0.001);
                double maxRel = 0, ref1 = Pico(bv[1]);
                for (int i = 0; i < n; i++) maxRel = Math.Max(maxRel, Math.Abs(bv[1][i] - 10.0 * bv[0][i]));
                Si("bajo " + nm + ": y muestra a muestra: lo de 0 dBFS es 10 veces lo de -20 (" + (maxRel / ref1).ToString("0.0e0", CultureInfo.InvariantCulture) + " del pico)", maxRel < 1e-5 * ref1);
                double[] h = new double[7];
                for (int q = 1; q <= 6; q++) h[q] = Db(Tono(bv[1], Tasa, Tasa + fftN, q * f0));
                Info("bajo " + nm + ": una nota de " + N(f0, "0.0") + " Hz a 0 dBFS (la fuente toma " + N(Db(1 - RocolaOsBillar2Curva.PasoAlto(f0, 80)), "0.0") + " dB): sus armonicos, frente a la nota: 1.o "
                    + N(h[1], "0.0") + " · 2.o " + N(h[2], "0.0") + " · 3.o " + N(h[3], "0.0") + " · 4.o " + N(h[4], "0.0") + " · 5.o " + N(h[5], "0.0") + " · 6.o " + N(h[6], "0.0") + " dB");
                Si("bajo " + nm + ": el 2.o armonico sale donde dice la mezcla (-10; con la fuente y los filtros de despues, de -10 a -13 dB de la nota: " + N(h[2], "0.0") + ")", h[2] > -13.5 && h[2] < -9.5);
                if (modo == RocolaOsBillar2Bajo.ModoImpares)
                    Si("bajo impares: el 3.o y el 4.o estan (el oido arma la nota que se toco, no la octava de arriba): 3.o a " + N(h[3] - h[2], "+0.0;-0.0") + " dB del 2.o (0,6 = -4,4 mas los filtros), 4.o a " + N(h[4] - h[2], "+0.0;-0.0"),
                        h[3] - h[2] > -7 && h[3] - h[2] < -1 && h[4] - h[2] > -17 && h[4] - h[2] < -10);
                else
                    Si("bajo pares: solo pares (la serie de |x|): el 3.o a " + N(h[3] - h[2], "0.0") + " dB del 2.o y el 5.o a " + N(h[5] - h[2], "0.0") + " (nada), el 4.o a " + N(h[4] - h[2], "+0.0;-0.0") + " (-14 de |x| mas los filtros)",
                        h[3] - h[2] < -60 && h[5] - h[2] < -60 && h[4] - h[2] > -17 && h[4] - h[2] < -10);
                Si("bajo " + nm + ": no deja pasar la nota (el 1.o queda a " + N(h[1] - h[2], "0.0") + " dB del 2.o: lo del paso alto de despues)", h[1] - h[2] < -15);
                double media = 0, rms = Rms(bv[1], Tasa, Tasa + fftN);
                for (int i = Tasa; i < Tasa + fftN; i++) media += bv[1][i];
                media /= fftN;
                Si("bajo " + nm + ": sin continua (la media de lo que suma: " + (Math.Abs(media) / rms).ToString("0.0e0", CultureInfo.InvariantCulture) + " de su eficaz)", Math.Abs(media) < 1e-4 * rms);
                // EL ALIASING: con periodos justos en la ventana, todo lo armonico cae en los multiplos de k; lo demas (doblado o imagenes) fuera
                foreach (int kk in new[] { 52, 67, 104 })
                {
                    double ff = kk * (double)Tasa / fftN;
                    float[] d = SoloBajo(pm, Seno(n, ff, 1.0));
                    double[] a = Espectro(d, Tasa, fftN);
                    double h2 = a[2 * kk], fuera = 0; int donde = 0;
                    for (int b = 1; b < a.Length; b++) { if (b % kk == 0) continue; if (a[b] > fuera) { fuera = a[b]; donde = b; } }
                    Si("bajo " + nm + ": sin aliasing con una nota de " + N(ff, "0.0") + " Hz: lo mas alto fuera de sus armonicos queda a " + N(Db(fuera / h2), "0.0") + " dB del 2.o armonico (en " + N(donde * (double)Tasa / fftN, "0") + " Hz)", Db(fuera / h2) < -80);
                }
            }

            // ---- DOS NOTAS A LA VEZ: el bajo y el bombo (o la tuba), lo tipico de la cumbia y la banda. La intermodulacion frente a los armonicos,
            // con el de antes (|x| de todo junto), con «impares» y con «pares».
            double[][] pares = { new[] { 41.2, 55.0 }, new[] { 43.65, 58.27 }, new[] { 49.0, 60.0 }, new[] { 55.0, 65.4 }, new[] { 41.2, 61.7 }, new[] { 55.0, 73.4 }, new[] { 36.7, 55.0 }, new[] { 46.25, 61.7 } };
            string[] nombres = { "mi1 (bajo) + bombo de 55", "fa1 + sib1 (tuba)", "sol1 + bombo de 60", "la1 + do2", "mi1 + si1 (quinta)", "la1 + re2 (cuarta)", "re1 + la1 (bombo)", "fa#1 + si1" };
            double sumaAntes = 0, sumaImp = 0, sumaPar = 0, peorMejora = 999;
            RocolaOsBillar2Params pImp = ConBajo(RocolaOsBillar2Bajo.ModoImpares), pPar = ConBajo(RocolaOsBillar2Bajo.ModoPares);
            for (int i = 0; i < pares.Length; i++)
            {
                int k1 = (int)Math.Round(pares[i][0] * fftN / Tasa), k2 = (int)Math.Round(pares[i][1] * fftN / Tasa);
                float[] x = new float[n];
                for (int t = 0; t < n; t++) x[t] = (float)(0.5 * Math.Sin(2 * Math.PI * k1 * t / fftN) + 0.5 * Math.Sin(2 * Math.PI * k2 * t / fftN + 0.7));
                double ia, oa, ii, oi, ip, op; string fa, fi, fp;
                double[] aA = Espectro(BajoDeAntes(x, fftN, RocolaOsBillar2Bajo.MezclaDeFabricaDb), fftN, fftN);   // (el segundo periodo: los filtros ya en su estado estable)
                Reparte(aA, k1, k2, fftN, out ia, out oa, out fa);
                double[] aI = Espectro(SoloBajo(pImp, x), Tasa, fftN);
                Reparte(aI, k1, k2, fftN, out ii, out oi, out fi);
                double[] aP = Espectro(SoloBajo(pPar, x), Tasa, fftN);
                Reparte(aP, k1, k2, fftN, out ip, out op, out fp);
                sumaAntes += ia; sumaImp += ii; sumaPar += ip; peorMejora = Math.Min(peorMejora, ia - ii);
                Info("bajo, intermodulacion, " + nombres[i] + " (" + N(k1 * (double)Tasa / fftN, "0.0") + " + " + N(k2 * (double)Tasa / fftN, "0.0") + " Hz, -6 dBFS cada una): frente a los armonicos, el de antes "
                    + N(ia, "+0.0;-0.0") + " dB, impares " + N(ii, "+0.0;-0.0") + ", pares " + N(ip, "+0.0;-0.0") + "; lo mas fuerte que no es armonico: antes " + fa + "; impares " + fi);
                Info("bajo, " + nombres[i] + ": la intermodulacion de orden alto (mas de 8 por nota, de la fase de dos notas en la misma banda): impares " + N(oi, "0") + " dB, pares " + N(op, "0") + " dB de los armonicos (el de antes " + N(oa, "0") + ")");
                if (i == 0)
                {
                    Info("bajo, lo que sale con mi1 + bombo de 55, EL DE ANTES: " + Componentes(aA, k1, k2, fftN, 0.5, 8));
                    Info("bajo, lo que sale con mi1 + bombo de 55, IMPARES: " + Componentes(aI, k1, k2, fftN, 0.5, 10));
                    Info("bajo, lo que sale con mi1 + bombo de 55, PARES: " + Componentes(aP, k1, k2, fftN, 0.5, 8));
                }
            }
            // EL ALIASING CON DOS NOTAS: bins 60 y 84 (40,4 y 56,5 Hz; los dos multiplos de 12): todo armonico e intermodulacion, de cualquier orden, cae
            // en multiplos de 12; lo doblado o las imagenes, fuera
            {
                float[] x = new float[n];
                for (int t = 0; t < n; t++) x[t] = (float)(0.5 * Math.Sin(2 * Math.PI * 60 * t / fftN) + 0.5 * Math.Sin(2 * Math.PI * 84 * t / fftN + 0.7));
                foreach (RocolaOsBillar2Params pp in new[] { pImp, pPar })
                {
                    double[] a = Espectro(SoloBajo(pp, x), Tasa, fftN);
                    double tope = 0, fuera = 0; int donde = 0;
                    for (int b = 1; b < a.Length; b++) { if (b % 12 == 0) tope = Math.Max(tope, a[b]); else if (a[b] > fuera) { fuera = a[b]; donde = b; } }
                    Si("bajo " + RocolaOsBillar2Bajo.NombreModo(pp.BajoModo) + ": sin aliasing con dos notas (40,4 + 56,5 Hz): lo mas alto fuera de sus combinaciones queda a " + N(Db(fuera / tope), "0.0") + " dB de lo mas fuerte (en " + N(donde * (double)Tasa / fftN, "0") + " Hz)", Db(fuera / tope) < -90);
                }
            }
            int np = pares.Length;
            Si("bajo: la intermodulacion baja con las bandas en TODOS los pares (lo menos: " + N(peorMejora, "0.0") + " dB menos que el de antes; tope 8)", peorMejora >= 8);
            Si("bajo: en promedio, el de antes " + N(sumaAntes / np, "+0.0;-0.0") + " dB, impares " + N(sumaImp / np, "+0.0;-0.0") + " dB, pares " + N(sumaPar / np, "+0.0;-0.0") + " dB (frente a los armonicos; tope -10)", sumaImp / np <= -10 && sumaPar / np <= -10);

            // ---- EL ECO PREVIO de un bombo (55 Hz, cae en 60 ms): lo que suma el bajo virtual antes del golpe (el de las bandas, de fase lineal)
            {
                int t0 = 2 * Tasa; float[] x = new float[4 * Tasa];
                for (int t = t0; t < x.Length; t++) { double tt = (t - t0) / (double)Tasa; x[t] = (float)(0.8 * Math.Sin(2 * Math.PI * 55 * tt) * Math.Exp(-tt / 0.06)); }
                float[] d = SoloBajo(pImp, x);
                double antes = 0, todo = 0, pico = 0;
                for (int t = 0; t < x.Length; t++) { double e = (double)d[t] * d[t]; todo += e; if (t < t0) antes += e; pico = Math.Max(pico, Math.Abs(d[t])); }
                string ms = "";
                foreach (int m in new[] { 5, 10, 20, 30, 40, 50 })
                {
                    double mx = 0; int a = t0 - m * Tasa / 1000;
                    for (int t = a - Tasa / 400; t <= a + Tasa / 400; t++) mx = Math.Max(mx, Math.Abs(d[t]));   // (alrededor de esa espera, +-2,5 ms)
                    ms += " " + m + " ms: " + N(Db(mx / pico), "0");
                }
                Info("bajo, el eco previo de un bombo: lo que suma antes del golpe es " + N(10 * Math.Log10(Math.Max(1e-30, antes) / todo), "0.0") + " dB de su energia; su nivel antes del golpe, frente a su pico:" + ms + " dB");
                double lejos = 0; for (int t = 0; t < t0 - 60 * Tasa / 1000; t++) lejos = Math.Max(lejos, Math.Abs(d[t]));
                Si("bajo: el eco previo del bombo no pasa de 55 ms (lo que las bandas leen por delante): de 60 ms para atras, " + N(Db(lejos / pico), "0") + " dB de su pico", Db(lejos / pico) < -60);
            }
        }

        // ================================================================ ganancia constante
        // ruido rosa (estereo, cada canal el suyo) a -20 dBFS con escalones de +-10 dB cada 2 s; la referencia: la misma etapa con el ruido sin
        // escalones, por los escalones. En bloques de 10 ms, fuera de lo que el filtro alcanza de cada escalon, la ganancia tiene que ser la misma.
        private static void Constante()
        {
            int seg = 2 * Tasa, tramos = 8, n = seg * tramos;
            float[] l = Rosa(n, 5, 0.1), r = Rosa(n, 6, 0.1);
            double[] nivel = { 0, -10, 0, 10, 0, -10, 10, 0 };
            float[] le = new float[n], re = new float[n]; double[] a = new double[n];
            for (int i = 0; i < n; i++) { a[i] = Math.Pow(10, nivel[i / seg] / 20); le[i] = (float)(l[i] * a[i]); re[i] = (float)(r[i] * a[i]); }
            var casos = new List<Tuple<string, RocolaOsBillar2Params, Func<double>>>();
            casos.Add(Tuple.Create("mono solo", Plano(), (Func<double>)null));
            casos.Add(Tuple.Create("paso alto solo", SoloPasoAlto(80), (Func<double>)null));
            RocolaOsBillar2Params cs = Completa(false); cs.ConPasoAlto = false;
            casos.Add(Tuple.Create("curva sola", cs, (Func<double>)null));
            casos.Add(Tuple.Create("paso alto y curva", Completa(false), (Func<double>)null));
            casos.Add(Tuple.Create("con el bajo virtual", Completa(true), (Func<double>)null));
            RocolaOsBillar2Params cp = Completa(true); cp.BajoModo = RocolaOsBillar2Bajo.ModoPares;
            casos.Add(Tuple.Create("con el bajo virtual en pares", cp, (Func<double>)null));
            RocolaOsBillar2Params cn = Completa(true); cn.NocheHz = 110;
            casos.Add(Tuple.Create("con la noche a 0,7 y el bajo virtual", cn, (Func<double>)(() => 0.7)));
            foreach (var c in casos)
            {
                float[] y = Izquierdo(Pasa(c.Item2, Estereo(le, re), false, c.Item3));
                float[] yr0 = Izquierdo(Pasa(c.Item2, Estereo(l, r), false, c.Item3));
                double peor = Peor(y, yr0, a, seg, n, RocolaOsBillar2Diseno.Para(Tasa, c.Item2).K);
                Si("ganancia constante, " + c.Item1 + ": en bloques de 10 ms, a lo mas " + N(peor, "0.000000") + " dB de la referencia (tope 0,05)", peor < 0.05);
            }
            // el control: un compresor de juguete (envolvente eficaz de 50 ms, 2:1 sobre -25 dBFS) TIENE que fallar
            float[] cy = Comprime(le), cr = Comprime(l);
            double pc = Peor(cy, cr, a, seg, n, 2205);
            Si("ganancia constante, control: un compresor de juguete se sale " + N(pc, "0.0") + " dB (la prueba si ve la dinamica)", pc > 1.0);
        }
        private static double Peor(float[] y, float[] yr0, double[] a, int seg, int n, int K)
        {
            int blq = Tasa / 100, margen = K + (int)(0.15 * Tasa);
            double peor = 0;
            for (int b = 0; b + blq <= n; b += blq)
            {
                int esc = (b + blq / 2) / seg;
                if (b - esc * seg < margen || (esc + 1) * seg - (b + blq) < margen) continue;   // cerca de un escalon
                double s1 = 0, s2 = 0;
                for (int i = b; i < b + blq; i++) { s1 += (double)y[i] * y[i]; double q = yr0[i] * a[i]; s2 += q * q; }
                if (s2 <= 0) continue;
                peor = Math.Max(peor, Math.Abs(10 * Math.Log10(s1 / s2)));
            }
            return peor;
        }
        private static float[] Comprime(float[] x)
        {
            float[] y = new float[x.Length]; double e = 0, al = 1 - Math.Exp(-1.0 / (0.05 * Tasa)), u = Math.Pow(10, -25 / 20.0);
            for (int i = 0; i < x.Length; i++)
            {
                e += (x[i] * (double)x[i] - e) * al;
                double r = Math.Sqrt(e), g = r > u ? Math.Sqrt(u / r) : 1.0;
                y[i] = (float)(x[i] * g);
            }
            return y;
        }

        // ================================================================ disco continuo
        private static void Disco()
        {
            int n = 20 * Tasa, corte = 10 * Tasa + 13;
            float[] L = new float[n], R = new float[n];
            float[] ruido = Rosa(n, 77, 0.03), ruido2 = Rosa(n, 78, 0.03);
            double[] notas = { 41.2, 55.0, 61.7, 73.4, 82.4 };
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Tasa;
                double nota = notas[(int)(t / 0.5) % notas.Length];
                double bajo = 0.25 * Math.Sin(2 * Math.PI * nota * t);
                double tb = t % 0.5, bombo = 0.4 * Math.Sin(2 * Math.PI * 50 * tb) * Math.Exp(-tb / 0.06);
                double voz = 0.1 * Math.Sin(2 * Math.PI * 1000 * t);
                L[i] = (float)(bajo + bombo + voz + ruido[i]); R[i] = (float)(bajo + bombo + voz + ruido2[i]);
            }
            float[] e = Estereo(L, R);
            foreach (bool bv in new[] { false, true })
            {
                RocolaOsBillar2Params p = Completa(bv);
                RocolaOsBillar2Diseno d = RocolaOsBillar2Diseno.Para(Tasa, p);
                float[] una = Izquierdo(Pasa(p, e));
                double rmsM = Rms(una, 0, n);
                float[] e1 = new float[2 * corte], e2 = new float[e.Length - 2 * corte];
                Array.Copy(e, 0, e1, 0, e1.Length); Array.Copy(e, e1.Length, e2, 0, e2.Length);
                string q = bv ? " (con el bajo virtual)" : "";
                // EL MODO EXACTO: Sigue antes de que acabe la primera (como el relevo: al armar la siguiente)
                {
                    RocolaOsBillar2Tramo a = new RocolaOsBillar2Tramo(new Origen(e1, 2, Tasa, 1000, 7), d, false, null);
                    RocolaOsBillar2Tramo b = new RocolaOsBillar2Tramo(new Origen(e2, 2, Tasa, 999, 5), d, false, null);
                    b.Sigue(a);
                    float[] y1 = Izquierdo(Saca(a, e1.Length)), y2 = Izquierdo(Saca(b, e2.Length));
                    Si("disco" + q + ", modo exacto: las dos pistas salen enteras (" + y1.Length + " + " + y2.Length + " cuadros), la segunda heredo y empezo con lo que la primera ya leyo", y1.Length == corte && y2.Length == n - corte && b.Heredo && b.Exacto);
                    double dmax = 0; int donde = 0;
                    for (int i = 0; i < n; i++) { double v = Math.Abs((i < corte ? y1[i] : y2[i - corte]) - una[i]); if (v > dmax) { dmax = v; donde = i; } }
                    Si("disco" + q + ", modo exacto: sale igual que las dos pegadas en una sola, cuadro a cuadro (a lo mas " + dmax.ToString("0.0e0", CultureInfo.InvariantCulture) + ", " + N(Db(dmax / rmsM), "0") + " dB del eficaz, en " + N((donde - corte) * 1000.0 / Tasa, "0.0") + " ms del cambio): sin escalon ni chasquido", dmax < 1e-5 * Math.Max(1, rmsM));
                }
                // SI NO (Sigue cuando la primera ya acabo): el empalme
                {
                    RocolaOsBillar2Tramo a = new RocolaOsBillar2Tramo(new Origen(e1, 2, Tasa, 1000, 7), d, false, null);
                    float[] y1 = Izquierdo(Saca(a, e1.Length));
                    RocolaOsBillar2Tramo b = new RocolaOsBillar2Tramo(new Origen(e2, 2, Tasa, 999), d, false, null);
                    b.Sigue(a);
                    float[] y2 = Izquierdo(Saca(b, e2.Length));
                    RocolaOsBillar2Tramo c = new RocolaOsBillar2Tramo(new Origen(e2, 2, Tasa), d, false, null);   // sin heredar
                    float[] y3 = Izquierdo(Saca(c, e2.Length));
                    Si("disco" + q + ", con empalme (Sigue tarde): las dos pistas salen enteras y la segunda heredo, sin el modo exacto", y1.Length == corte && y2.Length == n - corte && b.Heredo && !b.Exacto);
                    double pasoRef = una[corte] - una[corte - 1], pasoDos = y2[0] - y1[corte - 1], pasoSin = y3[0] - y1[corte - 1];
                    double esc = Math.Abs(pasoDos - pasoRef), escSin = Math.Abs(pasoSin - pasoRef);
                    Si("disco" + q + ", con empalme: sin escalon en el cambio: " + N(esc / rmsM, "0.00000") + " del eficaz de mas (sin heredar seria " + N(escSin / rmsM, "0.000") + "; el empalme quito " + N(b.EmpalmeDia, "0.0000") + (bv ? " y " + N(b.EmpalmeBajo, "0.0000") + " de la fuente del bajo" : "") + ")", esc < 0.02 * rmsM);
                    double[] dif = new double[n];
                    for (int i = 0; i < n; i++) dif[i] = (i < corte ? y1[i] : y2[i - corte]) - una[i];
                    double cl = Chasquido(dif, corte - d.K - 2000, corte + 4000);
                    double tras = 0, entre = 0, cola = 0;
                    for (int i = corte + (int)(0.2 * Tasa); i < n; i++) tras = Math.Max(tras, Math.Abs(dif[i]));
                    for (int i = corte + (int)(0.03 * Tasa); i < corte + (int)(0.2 * Tasa); i++) entre = Math.Max(entre, Math.Abs(dif[i]));
                    for (int i = corte - d.K; i < corte; i++) cola = Math.Max(cola, Math.Abs(dif[i]));
                    Si("disco" + q + ", con empalme: pasados 200 ms sale igual que una sola pista (" + tras.ToString("0.0e0", CultureInfo.InvariantCulture) + ")", tras < 1e-5);
                    Info("disco" + q + ", con empalme (lo que el modo exacto evita): la cola de la primera (sus ultimos " + N(d.K * 1000.0 / Tasa, "0") + " ms) se aparta hasta " + N(Db(cola / rmsM), "0.0")
                        + " dB del eficaz (el grave que el paso alto no quita sin saber lo que sigue); lo de arriba de 1 kHz alrededor del cambio, " + N(Db(cl / rmsM), "0.0") + " dB; de 30 a 200 ms despues, " + N(Db(entre / rmsM), "0.0") + " dB");
                }
            }
        }
        // lo mas alto de 'x' por arriba de 1 kHz (un paso alto de segundo orden en 1 kHz) entre desde y hasta
        private static double Chasquido(double[] x, int desde, int hasta)
        {
            RocolaOsBillar2Bajo.Bicuadrada h = RocolaOsBillar2Bajo.Bicuadrada.PasoAlto(Tasa, 1000, 0.7071);
            double z1 = 0, z2 = 0, m = 0;
            for (int i = Math.Max(0, desde - 4000); i < Math.Min(x.Length, hasta); i++)
            {
                double v = x[i], y = h.B0 * v + z1; z1 = h.B1 * v - h.A1 * y + z2; z2 = h.B2 * v - h.A2 * y;
                if (i >= desde) m = Math.Max(m, Math.Abs(y));
            }
            return m;
        }

        // ================================================================ afinacion
        // (1-12-2026, M2) lo que la ponderacion A o C (IEC 61672) le quita al ruido de una octava de PruebaBanda.Generador (Codigo/AfinarLocal.cs), a 44,1 kHz:
        // 10*log10( integral de P(f) * 10^(W(f)/10) / integral de P(f) ), con P = |rosa de Kellet|^2 * |paso-banda RBJ|^4 (dos en serie), cada 0,5 Hz
        private static double PonderacionEfectiva(double fc, bool a)
        {
            const double fs = 44100.0;
            double w0 = 2.0 * Math.PI * fc / fs, alfa = Math.Sin(w0) * Math.Sinh(Math.Log(2.0) / 2.0 * w0 / Math.Sin(w0)), a0 = 1.0 + alfa;
            double c0 = alfa / a0, c2 = -alfa / a0, d1 = -2.0 * Math.Cos(w0) / a0, d2 = (1.0 - alfa) / a0;
            double[] ap = { 0.99886, 0.99332, 0.96900, 0.86650, 0.55000, -0.7616 }, gp = { 0.0555179, 0.0750759, 0.1538520, 0.3104856, 0.5329522, -0.0168980 };
            double sumaP = 0, sumaW = 0;
            for (double f = 0.5; f < fs / 2; f += 0.5)
            {
                double w = 2.0 * Math.PI * f / fs;
                System.Numerics.Complex zi = new System.Numerics.Complex(Math.Cos(w), -Math.Sin(w));   // z^-1
                System.Numerics.Complex h = 0.5362 + 0.115926 * zi;
                for (int k = 0; k < ap.Length; k++) h += gp[k] / (1.0 - ap[k] * zi);
                h *= 0.11;
                System.Numerics.Complex hb = (c0 + c2 * zi * zi) / (1.0 + d1 * zi + d2 * zi * zi);
                double hb2 = hb.Magnitude * hb.Magnitude;
                double p = h.Magnitude * h.Magnitude * hb2 * hb2;
                double f2 = f * f, r, db;
                if (a) { r = 12194.0 * 12194.0 * f2 * f2 / ((f2 + 20.6 * 20.6) * (f2 + 12194.0 * 12194.0) * Math.Sqrt((f2 + 107.7 * 107.7) * (f2 + 737.9 * 737.9))); db = 20.0 * Math.Log10(r) + 2.0; }
                else { r = 12194.0 * 12194.0 * f2 / ((f2 + 20.6 * 20.6) * (f2 + 12194.0 * 12194.0)); db = 20.0 * Math.Log10(r) + 0.06; }
                sumaP += p; sumaW += p * Math.Pow(10.0, db / 10.0);
            }
            return 10.0 * Math.Log10(sumaW / sumaP);
        }
        private static void Afinacion()
        {
            double[] base1 = { 72, 74, 73, 71, 70, 69, 67, 61 };   // en dBC: un local con grave de mas y agudo de menos
            RocolaOsBillar2Afinacion uno = new RocolaOsBillar2Afinacion();
            Array.Copy(base1, uno.Lecturas[0], 8);
            string[] mot; double[] c1 = uno.Correccion(out mot);
            Info("afinacion, un punto (" + string.Join(" ", Array.ConvertAll(base1, v => N(v, "0"))) + " dBC): correccion " + string.Join(" ", Array.ConvertAll(c1, v => N(v, "+0.0;-0.0"))) + " (fuerza " + N(uno.Fuerza, "0.00") + ")");
            Si("afinacion: un punto se corrige al 70 %", Math.Abs(uno.Fuerza - 0.7) < 1e-9 && c1 != null);
            Si("afinacion: 63 Hz nunca sube (" + N(c1[0], "+0.0;-0.0") + ")", c1[0] <= 0);
            // ocho puntos iguales: la misma forma, sin dispersion
            RocolaOsBillar2Afinacion ocho = new RocolaOsBillar2Afinacion();
            for (int p = 0; p < 8; p++) Array.Copy(base1, ocho.Lecturas[p], 8);
            double[] f1, f8, d8; int[] n1, n8; double[] d1;
            uno.Forma(out f1, out n1, out d1); ocho.Forma(out f8, out n8, out d8);
            bool igual = true; for (int b = 0; b < 8; b++) if (Math.Abs(f1[b] - f8[b]) > 1e-9 || d8[b] > 1e-9) igual = false;
            Si("afinacion: ocho puntos iguales dan la misma forma que uno, sin dispersion (y la fuerza sube a " + N(ocho.Fuerza, "0.00") + ")", igual && Math.Abs(ocho.Fuerza - 0.8) < 1e-9);
            // un punto pegado a una bocina (todo 10 dB mas) no cambia la forma
            RocolaOsBillar2Afinacion cerca = new RocolaOsBillar2Afinacion();
            for (int p = 0; p < 3; p++) Array.Copy(base1, cerca.Lecturas[p], 8);
            for (int b = 0; b < 8; b++) cerca.Lecturas[3][b] = base1[b] + 10;
            double[] fc_; int[] nc; double[] dc; cerca.Forma(out fc_, out nc, out dc);
            igual = true; for (int b = 0; b < 8; b++) if (Math.Abs(fc_[b] - f1[b]) > 1e-9) igual = false;
            Si("afinacion: un punto junto a una bocina (todo +10 dB) pesa por su forma: la forma no cambia", igual);
            // seis puntos, uno con 63 Hz de mas (junto al woofer): con cinco o mas, se quita
            RocolaOsBillar2Afinacion seis = new RocolaOsBillar2Afinacion();
            for (int p = 0; p < 6; p++) Array.Copy(base1, seis.Lecturas[p], 8);
            seis.Lecturas[2][0] += 15;
            double[] fs; int[] ns; double[] ds; seis.Forma(out fs, out ns, out ds);
            Si("afinacion: seis puntos, uno con 63 Hz +15 dB: se quitan el mas alto y el mas bajo (63 Hz queda en " + N(fs[0] - f1[0], "+0.00;-0.00") + " dB de los demas; dispersion " + N(ds[0], "0.0") + ")", Math.Abs(fs[0] - f1[0]) < 1e-9);
            // un hueco: 1 kHz 6 dB por debajo de sus vecinas -> no sube
            RocolaOsBillar2Afinacion hueco = new RocolaOsBillar2Afinacion();
            double[] h1 = { 70, 70, 70, 70, 63, 70, 70, 70 };
            Array.Copy(h1, hueco.Lecturas[0], 8);
            double[] ch = hueco.Correccion(out mot);
            Si("afinacion: un hueco del local (1 kHz 7 dB abajo) no se sube (" + N(ch[4], "+0.0;-0.0") + ", «" + mot[4] + "»)", ch[4] <= 0 && mot[4] != null && mot[4].StartsWith("hueco"));
            // lo que cambia mucho de un punto a otro (con 3 o mas) tampoco sube
            RocolaOsBillar2Afinacion varia = new RocolaOsBillar2Afinacion();
            double[][] vv = { new double[] { 70, 73, 70, 70, 70, 70, 70, 70 }, new double[] { 70, 63, 70, 70, 70, 70, 70, 70 }, new double[] { 70, 68, 70, 70, 70, 70, 70, 70 } };
            for (int p = 0; p < 3; p++) Array.Copy(vv[p], varia.Lecturas[p], 8);
            double[] cv = varia.Correccion(out mot);
            Si("afinacion: una banda que cambia 4 dB o mas de un punto a otro no se sube (125 Hz: " + N(cv[1], "+0.0;-0.0") + ", «" + mot[1] + "»)", cv[1] <= 0 && mot[1] != null && mot[1].StartsWith("cambia"));
            // los topes
            RocolaOsBillar2Afinacion topes = new RocolaOsBillar2Afinacion();
            double[] t1 = { 64, 66, 70, 70, 70, 70, 90, 70 };   // 4 kHz +20
            Array.Copy(t1, topes.Lecturas[0], 8);
            double[] ct = topes.Correccion(out mot);
            RocolaOsBillar2Afinacion topes2 = new RocolaOsBillar2Afinacion();
            double[] t2b = { 62, 62, 70, 70, 70, 70, 64, 61 };   // 63 y 125 Hz -8, 4 kHz -6, 8 kHz -9 (no son huecos: 3 dB o menos bajo su vecina)
            Array.Copy(t2b, topes2.Lecturas[0], 8);
            string[] mot2; double[] ct2 = topes2.Correccion(out mot2);
            Si("afinacion: los topes: 4 kHz con +20 dB baja " + N(ct[6], "0.0") + " (lo mas, -6); con -8 dB, 63 Hz sube " + N(ct2[0], "+0.0") + " (nunca), 125 Hz " + N(ct2[1], "+0.0") + " (hasta +3); 8 kHz con -9 sube " + N(ct2[7], "+0.0") + " (hasta +2)",
                Math.Abs(ct[6] + 6) < 1e-9 && ct2[0] <= 0 && Math.Abs(ct2[1] - 3) < 1e-9 && Math.Abs(ct2[7] - 2) < 1e-9);
            // sin las bandas de la voz no hay correccion
            RocolaOsBillar2Afinacion falta = new RocolaOsBillar2Afinacion();
            double[] t2 = { 70, 70, double.NaN, 70, 70, 70, 70, 70 };
            Array.Copy(t2, falta.Lecturas[0], 8);
            Si("afinacion: un punto sin 250 Hz (de la voz) no vale: sin correccion", falta.Correccion() == null && falta.Validos == 0);
            // dBA: se le devuelve lo que la A le quita al grave
            RocolaOsBillar2Afinacion a = new RocolaOsBillar2Afinacion(); a.Pond = 0;
            for (int b = 0; b < 8; b++) a.Lecturas[0][b] = 70 + RocolaOsBillar2Afinacion.Ponderacion[0][b];
            double[] fa; int[] na; double[] da; a.Forma(out fa, out na, out da);
            double mx = 0; for (int b = 0; b < 8; b++) mx = Math.Max(mx, Math.Abs(fa[b]));
            Si("afinacion: un local plano medido en dBA sale plano (" + N(mx, "0.0000") + " dB)", mx < 1e-9);
            // (1-12-2026, M2) la tabla de la ponderacion es la EFECTIVA para el ruido de una octava de PruebaBanda.Generador: se recalcula aqui con las
            // formulas del generador (el rosa de Paul Kellet y dos paso-banda RBJ de una octava en serie: su respuesta al cuadrado por |paso-banda|^4,
            // integrada con la curva A y la C de IEC 61672) y tiene que dar la de la tabla a +-0,15 dB
            double peor = 0; string detalle = "";
            for (int b = 0; b < 8; b++)
                for (int q = 0; q < 2; q++)
                {
                    double calc = PonderacionEfectiva(Form1.AfinaCentros[b], q == 0);
                    double dif = Math.Abs(calc - RocolaOsBillar2Afinacion.Ponderacion[q][b]);
                    if (dif > peor) { peor = dif; detalle = (q == 0 ? "A " : "C ") + Form1.AfinaCentros[b] + " Hz: " + N(calc, "0.00") + " contra " + N(RocolaOsBillar2Afinacion.Ponderacion[q][b], "0.0"); }
                }
            Si("afinacion: la tabla de la ponderacion A y C es la efectiva del ruido de una octava de la prueba (la peor diferencia " + N(peor, "0.00") + " dB: " + detalle + ")", peor <= 0.15);
            double centroA = -26.2, tabA = RocolaOsBillar2Afinacion.Ponderacion[0][0], calc63 = PonderacionEfectiva(63f, true);
            Si("afinacion: en 63 Hz la A efectiva es " + N(calc63, "0.0") + " y no los " + N(centroA, "0.0") + " de la curva en el centro (con la de antes el local salia " + N(calc63 - centroA, "0.0") + " dB de mas)", Math.Abs(calc63 - tabA) <= 0.15 && Math.Abs(calc63 - centroA) > 1.5);
            // el texto de rocola_os.txt, ida y vuelta
            double[] tx = { 71.5, double.NaN, 80, 79.2, 78, 77, 70, 64 };
            string s = RocolaOsBillar2Afinacion.Texto(tx);
            double[] back = RocolaOsBillar2Afinacion.Lee(s);
            igual = true; for (int b = 0; b < 8; b++) if (!(double.IsNaN(tx[b]) ? double.IsNaN(back[b]) : Math.Abs(back[b] - tx[b]) < 1e-9)) igual = false;
            Si("afinacion: el texto «" + s + "» va y vuelve, y vale", igual && RocolaOsBillar2Afinacion.TextoVale(s) && !RocolaOsBillar2Afinacion.TextoVale("1;2;3") && !RocolaOsBillar2Afinacion.TextoVale("x;x;x;x;x;x;x;200"));
        }

        // ================================================================ guardar y leer (rocola_os.txt)
        private static void Guarda(string dir)
        {
            Si("guarda: ROCOLA_OS puesto (" + RocolaOs.Variable + ") y la carpeta de datos es " + dir, RocolaOs.Activo && Path.GetFullPath(Form1.CarpetaDatos) == Path.GetFullPath(dir));
            double[][] pts = { new double[] { 72, 74, 73, 71, 70, 69, 67, 61 }, new double[] { 80, 79, 81, 80, 79, 78, 76, 70 }, new double[] { 65, double.NaN, 66, 64, 64, 62, 60, 52 } };
            bool ok = true;
            for (int p = 0; p < pts.Length; p++) ok &= RocolaOs.PonAjuste(RocolaOsBillar2.KPunto + (p + 1), RocolaOsBillar2Afinacion.Texto(pts[p]));
            ok &= RocolaOs.PonAjuste(RocolaOsBillar2.KPond, "A");
            ok &= RocolaOs.PonAjuste(RocolaOsBillar2.KPasoAlto, "75");
            ok &= RocolaOs.PonAjuste(RocolaOsBillar2.KInclinacion, "-1.25");
            ok &= RocolaOs.PonAjuste(RocolaOsBillar2.KBajo, "1");
            ok &= RocolaOs.PonAjuste(RocolaOsBillar2.KBajoModo, "pares");
            ok &= RocolaOs.PonAjuste(RocolaOsBillar2.KBajoDb, "-12");
            Si("guarda: los ajustes se aceptan", ok);
            Si("guarda: los que no valen no se aceptan (200 dB, -3 dB/oct, 30 Hz, la mezcla del bajo en -4 dB, el modo «medio»)", !RocolaOs.PonAjuste(RocolaOsBillar2.KPunto + "4", "x;x;x;x;x;x;x;200") && !RocolaOs.PonAjuste(RocolaOsBillar2.KInclinacion, "-3") && !RocolaOs.PonAjuste(RocolaOsBillar2.KPasoAlto, "30")
                && !RocolaOs.PonAjuste(RocolaOsBillar2.KBajoDb, "-4") && !RocolaOs.PonAjuste(RocolaOsBillar2.KBajoModo, "medio"));
            RocolaOs.GuardaYa();
            string archivo = Path.Combine(dir, "rocola_os.txt");
            string[] lineas = File.Exists(archivo) ? File.ReadAllLines(archivo) : new string[0];
            Func<string, bool> tiene = l => Array.IndexOf(lineas, l) >= 0;
            Si("guarda: rocola_os.txt tiene los tres puntos, la ponderacion y los demas (" + lineas.Length + " renglones)",
                tiene("billar_afina_1=72;74;73;71;70;69;67;61") && tiene("billar_afina_3=65;x;66;64;64;62;60;52") && tiene("billar_afina_pond=A") && tiene("billar_paso_alto=75") && tiene("billar_inclinacion=-1.25") && tiene("billar_bajo_virtual=1") && tiene("billar_bajo_virtual_modo=pares") && tiene("billar_bajo_virtual_db=-12"));
            RocolaOsBillar2Afinacion a = RocolaOsBillar2.AfinacionDeAjustes();
            bool igual = a.Pond == 0 && a.Validos == 3 && !a.Tiene(3);
            for (int p = 0; p < 3; p++) for (int b = 0; b < 8; b++) igual &= double.IsNaN(pts[p][b]) ? double.IsNaN(a.Lecturas[p][b]) : Math.Abs(a.Lecturas[p][b] - pts[p][b]) < 1e-9;
            Si("guarda: y se vuelve a leer igual (3 puntos validos, dBA)", igual);
            RocolaOsBillar2Params pr = RocolaOsBillar2.ParamsDeAjustes();
            Si("guarda: los parametros de la cadena salen de ahi (paso alto 75, -1.25 dB/oct, bajo virtual en pares a -12 dB, con afinacion)", pr.PasoAltoHz == 75 && Math.Abs(pr.Inclinacion + 1.25) < 1e-9 && pr.BajoVirtual
                && pr.BajoModo == RocolaOsBillar2Bajo.ModoPares && pr.BajoVirtualDb == -12 && pr.Afinacion != null);
            string hp = RocolaOsBillar2.Huella();
            RocolaOs.PonAjuste(RocolaOsBillar2.KBajoModo, "impares");
            Si("guarda: la huella cambia con el modo del bajo virtual (" + hp + ")", hp != RocolaOsBillar2.Huella() && hp.Contains(";bv2;pares"));
            RocolaOs.PonAjuste(RocolaOsBillar2.KPond, "C");   // (lo que se anoto parece dBC)
            string h1 = RocolaOsBillar2.Huella();
            RocolaOs.PonAjuste(RocolaOsBillar2.KPunto + "2", "80;85;81;80;79;78;76;70");   // (125 Hz +6 en un punto: su media sube 2 dB y su correccion 1,6)
            string h2 = RocolaOsBillar2.Huella();
            RocolaOs.PonAjuste(RocolaOsBillar2.KAfinacion, "0");
            string h3 = RocolaOsBillar2.Huella();
            Si("guarda: la huella cambia al cambiar una lectura que cambia la curva y al quitar la afinacion (la medida de la cancion ya no vale); una que no la cambia (un hueco, que no sube), no", h1 != h2 && h2 != h3 && HuellaSinCambio());
            Info("guarda: huella " + h3);
        }

        // una lectura que no cambia la curva (8 kHz de un punto: esa banda es un hueco del local y no sube) deja la misma huella: la medida sigue valiendo
        private static bool HuellaSinCambio()
        {
            RocolaOs.PonAjuste(RocolaOsBillar2.KAfinacion, "1");
            string a = RocolaOsBillar2.Huella();
            RocolaOs.PonAjuste(RocolaOsBillar2.KPunto + "2", "80;85;81;80;79;78;76;64");
            string b = RocolaOsBillar2.Huella();
            return a == b;
        }

        // ================================================================ pasa (herramienta)
        private static void PasaArchivo(string entrada, string salida, bool bajo)
        {
            byte[] b = File.ReadAllBytes(entrada);
            float[] e = new float[b.Length / 8 * 2];
            Buffer.BlockCopy(b, 0, e, 0, e.Length * 4);
            RocolaOsBillar2Params p = RocolaOsBillar2.ParamsDeAjustes(); p.BajoVirtual = bajo;
            float[] y = Pasa(p, e);
            byte[] o = new byte[y.Length * 4];
            Buffer.BlockCopy(y, 0, o, 0, o.Length);
            File.WriteAllBytes(salida, o);
            Si("pasa: " + (e.Length / 2) + " cuadros por el tramo B (bajo virtual " + (bajo ? "encendido" : "apagado") + ", huella " + p.Huella() + ")", y.Length == e.Length);
        }

        // ================================================================ cpu
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct Timespec { public long Seg; public long Nseg; }
        [System.Runtime.InteropServices.DllImport("libc", EntryPoint = "clock_gettime")]
        private static extern int ClockGettime(int reloj, out Timespec t);
        internal static double CpuMs() { Timespec t; if (ClockGettime(3, out t) == 0) return t.Seg * 1000.0 + t.Nseg / 1e6; return Stopwatch.GetTimestamp() * 1000.0 / Stopwatch.Frequency; }
        private static void Cpu()
        {
            int seg = 30, n = seg * Tasa;
            float[] e = Estereo(Rosa(n, 1, 0.1), Rosa(n, 2, 0.1));
            RocolaOsBillar2Params frio = Completa(true); frio.PasoAltoHz = 81; frio.NocheHz = 100;
            double c0 = CpuMs(); RocolaOsBillar2Diseno df = RocolaOsBillar2Diseno.Para(Tasa, frio); double cd = CpuMs() - c0;
            Info("cpu: hacer el diseno (con noche y bajo virtual, en frio): " + N(cd, "0.0") + " ms de procesador (" + N(df.MsDiseno, "0.0") + " de reloj); K=" + df.K + " N=" + df.N + " B=" + df.B + "; la primera lectura pide " + (df.B + df.K) + " cuadros (" + N((df.B + df.K) * 1000.0 / Tasa, "0") + " ms)");
            var casos = new List<Tuple<string, RocolaOsBillar2Params, Func<double>>>();
            casos.Add(Tuple.Create("de dia (paso alto y curva)", Completa(false), (Func<double>)null));
            RocolaOsBillar2Params pn = Completa(false); pn.NocheHz = 100;
            casos.Add(Tuple.Create("en la bajada de la noche (dos filtros)", pn, (Func<double>)(() => 0.5)));
            casos.Add(Tuple.Create("con el bajo virtual (impares)", Completa(true), (Func<double>)null));
            RocolaOsBillar2Params pcp = Completa(true); pcp.BajoModo = RocolaOsBillar2Bajo.ModoPares;
            casos.Add(Tuple.Create("con el bajo virtual (pares)", pcp, (Func<double>)null));
            RocolaOsBillar2Params pt = Completa(true); pt.NocheHz = 100;
            casos.Add(Tuple.Create("todo (noche a medias y bajo virtual)", pt, (Func<double>)(() => 0.5)));
            float[] b = new float[4410];
            foreach (var c in casos)
            {
                RocolaOsBillar2Diseno.Para(Tasa, c.Item2);
                double mejor = double.MaxValue;
                for (int v = 0; v < 3; v++)
                {
                    RocolaOsBillar2Tramo t = Tramo(c.Item2, e, false, c.Item3);
                    double a = CpuMs();
                    while (t.Read(b, 0, b.Length) > 0) { }
                    mejor = Math.Min(mejor, CpuMs() - a);
                }
                double ms = mejor / seg;
                Si("cpu: " + c.Item1 + ": " + N(ms, "0.00") + " ms de procesador por segundo de musica aqui (" + N(ms / 10.0, "0.00") + " % de un nucleo; tope 10 ms)", ms < 10.0);
            }
        }
    }
}
