// LA ORDEN DE PRUEBA DE LAS TECNICAS DE PROCESAMIENTO AVANZADAS DE TEA (3, 23 y 25; RocolaOs.Tecnicas*.cs): `rocola-xp --prueba-tecnicas-a [PARTE...]` con SENALES
// SINTETICAS (cuentas; nada se oyo). Cada comprobacion es una linea «BIEN» o «MAL». Partes: registro (el apartado y sus claves), mono (la 3), zumbido (la 23),
// tono (la 25: el acumulador, la tabla y la correccion) y cpu (lo que cuestan encendidas).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Rocola
{
    internal static class RocolaOsTecnicasPrueba
    {
        private static int bien, mal;
        private const int Tasa = 44100;
        private static string N(double v, string f = "0.00") { return v.ToString(f, CultureInfo.InvariantCulture); }
        private static void Si(string que, bool ok) { if (ok) { bien++; Console.WriteLine("BIEN  " + que); } else { mal++; Console.WriteLine("MAL   " + que); } }
        private static void Info(string que) { Console.WriteLine("INFO  " + que); }

        internal static int Corre(string[] a)
        {
            bien = 0; mal = 0;
            if (a.Length == 0) a = new[] { "registro", "mono", "zumbido", "tono", "cpu" };
            foreach (string p in a)
            {
                Console.WriteLine("== " + p);
                switch (p)
                {
                    case "registro": Registro(); break;
                    case "mono": Mono(); break;
                    case "zumbido": Zumbido(); break;
                    case "tono": Tono(); break;
                    case "cpu": Cpu(); break;
                    default: Console.Error.WriteLine("parte desconocida: " + p); return 2;
                }
            }
            Console.WriteLine(mal == 0 ? "TODO BIEN (" + bien + " comprobaciones)" : mal + " MAL de " + (bien + mal));
            return mal == 0 ? 0 : 1;
        }

        // ---------------------------------------------------------------- lo comun
        private sealed class Origen : NAudio.Wave.ISampleProvider
        {
            private readonly float[] d; private int p; private readonly NAudio.Wave.WaveFormat f;
            internal Origen(float[] datos, int canales) { d = datos; f = NAudio.Wave.WaveFormat.CreateIeeeFloatWaveFormat(Tasa, canales); }
            public NAudio.Wave.WaveFormat WaveFormat { get { return f; } }
            System.Func<float[], int, int, int> lp_; public int Read(Span<float> destino) { return Puente.Lee(lp_ ??= Read, destino); }
            public int Read(float[] b, int o, int c) { int n = Math.Min(c, d.Length - p); if (n <= 0) return 0; Array.Copy(d, p, b, o, n); p += n; return n; }
        }
        private static float[] Saca(NAudio.Wave.ISampleProvider s, params int[] pide)
        {
            List<float> r = new List<float>(); float[] b = new float[16384]; int k = 0;
            if (pide.Length == 0) pide = new[] { 4096 };
            while (true) { int n = s.Read(b, 0, pide[k++ % pide.Length]); if (n <= 0) break; for (int i = 0; i < n; i++) r.Add(b[i]); }
            return r.ToArray();
        }
        private static uint sem = 12345;
        private static double Azar() { sem = sem * 1664525u + 1013904223u; return (sem >> 8) * (2.0 / 16777216.0) - 1.0; }
        private static double[] Rosa(int n, double rms)
        {
            double b0 = 0, b1 = 0, b2 = 0, b3 = 0, b4 = 0, b5 = 0, b6 = 0; double[] y = new double[n]; double s2 = 0;
            for (int i = 0; i < n; i++)
            {
                double w = Azar();
                b0 = 0.99886 * b0 + w * 0.0555179; b1 = 0.99332 * b1 + w * 0.0750759; b2 = 0.96900 * b2 + w * 0.1538520;
                b3 = 0.86650 * b3 + w * 0.3104856; b4 = 0.55000 * b4 + w * 0.5329522; b5 = -0.7616 * b5 - w * 0.0168980;
                double v = b0 + b1 + b2 + b3 + b4 + b5 + b6 + w * 0.5362; b6 = w * 0.115926; y[i] = v; s2 += v * v;
            }
            double g = rms / Math.Sqrt(s2 / n); for (int i = 0; i < n; i++) y[i] *= g;
            return y;
        }
        private static double[] Parciales(int n, double f1, double f2, int cuantos, double rms)
        {
            double[] y = new double[n]; double[] f = new double[cuantos], ph = new double[cuantos];
            for (int k = 0; k < cuantos; k++) { f[k] = f1 + (f2 - f1) * (k + 0.5) / cuantos; ph[k] = (Azar() + 1) * Math.PI; }
            double s2 = 0;
            for (int i = 0; i < n; i++) { double v = 0; for (int k = 0; k < cuantos; k++) v += Math.Sin(2 * Math.PI * f[k] * i / Tasa + ph[k]); y[i] = v; s2 += v * v; }
            double g = rms / Math.Sqrt(s2 / n); for (int i = 0; i < n; i++) y[i] *= g;
            return y;
        }
        private static float[] Intercala(double[] l, double[] r) { float[] e = new float[2 * l.Length]; for (int i = 0; i < l.Length; i++) { e[2 * i] = (float)l[i]; e[2 * i + 1] = (float)r[i]; } return e; }
        private static float[] Izq(float[] e) { float[] r = new float[e.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = e[2 * i]; return r; }
        // la potencia (dB) de x entre f1 y f2 (FFT de 16384 con Hann, promedio de los bloques de [desde, hasta))
        private static double BandaDb(float[] x, int desde, int hasta, double f1, double f2)
        {
            const int n = 16384; double pot = 0; int bl = 0;
            for (int o = desde; o + n <= hasta; o += n)
            {
                double[] re = new double[n], im = new double[n];
                for (int i = 0; i < n; i++) re[i] = x[o + i] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * i / n));
                RocolaOsFft.Hace(re, im, false);
                for (int k = (int)Math.Ceiling(f1 * n / Tasa); k <= (int)(f2 * n / Tasa); k++) pot += re[k] * re[k] + im[k] * im[k];
                bl++;
            }
            return 10.0 * Math.Log10(Math.Max(1e-300, pot / Math.Max(1, bl)));
        }
        private static RocolaOsBillar2Params Params(bool mono) { RocolaOsBillar2Params p = new RocolaOsBillar2Params(); p.BajoVirtual = true; p.MonoBandas = mono; return p; }
        private static RocolaOsBillar2Tramo Tramo(RocolaOsBillar2Params p, float[] e) { return new RocolaOsBillar2Tramo(new Origen(e, 2), RocolaOsBillar2Diseno.Para(Tasa, p), false, null); }

        // ---------------------------------------------------------------- el apartado y las claves
        private static void Registro()
        {
            RocolaOsTecnica[] t = RocolaOsTecnicas.Todas();
            string[] ids = { "mono_bandas", "zumbido_mas", "tono_parejo_nuevo" };
            foreach (string id in ids)
            {
                RocolaOsTecnica x = Array.Find(t, q => q.Id == id);
                Si("«" + id + "» esta en el apartado, con su clave, su renglon y su descripcion", x != null && !string.IsNullOrEmpty(x.Clave) && !string.IsNullOrEmpty(x.Nombre) && !string.IsNullOrEmpty(x.Que) && !string.IsNullOrEmpty(x.Ayuda));
                if (x != null)
                {
                    Si("«" + id + "»: el renglon (" + x.Que.Length + ") y la descripcion (" + x.Ayuda.Length + ") caben (75 y 220 letras)", x.Que.Length <= 75 && x.Ayuda.Length <= 220);
                    Si("«" + id + "»: la clave " + x.Clave + " esta declarada y APAGADA de fabrica", Array.Exists(RocolaOsTecnicas.Claves(), k => k.Nombre == x.Clave && k.DeFabrica == "0"));
                }
            }
            Si("apagadas, la huella de la B es la de siempre (sin «mb1»)", !Params(false).Huella().Contains("mb1") && Params(true).Huella().Contains(";mb1") && Params(true).Huella().Replace(";mb1", "") == Params(false).Huella());
            Si("la B y el diseno de siempre: MonoBandas apagada no cambia la clave del diseno", Params(false).Clave() == new RocolaOsBillar2Params { BajoVirtual = true }.Clave());
        }

        // ---------------------------------------------------------------- la 3
        private static void Mono()
        {
            int n = 14 * Tasa;
            double[] m = Rosa(n, 0.05);
            // 1) una cancion mono (L = R): sale IGUAL, bit a bit, con y sin la tecnica
            float[] eMono = Intercala(m, m);
            float[] a = Saca(Tramo(Params(false), eMono)), b = Saca(Tramo(Params(true), eMono));
            bool igual = a.Length == b.Length; for (int i = 0; igual && i < a.Length; i++) igual = a[i] == b[i];
            Si("una cancion mono (L = R) sale IGUAL, bit a bit, con y sin la tecnica", igual);
            // 2) una banda en contrafase (lo que L + R anula) : sube hasta 3 dB solo alli; el resto, igual
            double[] ap = Parciales(n, 800, 1250, 24, 0.08);
            double[] l = new double[n], r = new double[n];
            for (int i = 0; i < n; i++) { l[i] = m[i] + ap[i]; r[i] = m[i] - ap[i]; }
            float[] eC = Intercala(l, r);
            RocolaOsBillar2Tramo tc = Tramo(Params(true), eC);
            float[] sin = Izq(Saca(Tramo(Params(false), eC))), con = Izq(Saca(tc));
            int d = 6 * Tasa, h = 13 * Tasa;
            double db1 = BandaDb(con, d, h, 800, 1250) - BandaDb(sin, d, h, 800, 1250), db2 = BandaDb(con, d, h, 4000, 5500) - BandaDb(sin, d, h, 4000, 5500), db3 = BandaDb(con, d, h, 250, 500) - BandaDb(sin, d, h, 250, 500);
            Info("mono: banda de 0,8 a 1,25 kHz en contrafase " + N(db1) + " dB, la de 4 a 5,5 kHz " + N(db2) + " dB, la de 250 a 500 Hz " + N(db3) + " dB; la mayor ganancia de banda " + N(tc.MonoBandasMaxDb) + " dB");
            Si("la banda que L + R anulaba sube de 2,4 a 3,2 dB (el tope es 3)", db1 > 2.4 && db1 < 3.2);
            Si("las bandas que no se anulaban no cambian (menos de 0,15 dB)", Math.Abs(db2) < 0.15 && Math.Abs(db3) < 0.15);
            // 3) grado 1: la musica por 0,25 da la salida por 0,25 (no depende del nivel)
            float[] eQ = new float[eC.Length]; for (int i = 0; i < eQ.Length; i++) eQ[i] = eC[i] * 0.25f;
            float[] cQ = Izq(Saca(Tramo(Params(true), eQ)));
            double dif = 0, mx = 0; for (int i = 0; i < cQ.Length; i++) { dif = Math.Max(dif, Math.Abs(cQ[i] - 0.25 * con[i])); mx = Math.Max(mx, Math.Abs(con[i])); }
            Si("no depende del nivel: con la musica a un cuarto, la salida es un cuarto (error " + (dif / mx).ToString("0.0e+0", CultureInfo.InvariantCulture) + " del pico)", dif / mx < 1e-5);
            // 4) dos canales sin relacion: casi no se toca (la rodilla de 0,6 dB y el tope)
            double[] l2 = Rosa(n, 0.05), r2 = Rosa(n, 0.05);
            float[] eU = Intercala(l2, r2);
            RocolaOsBillar2Tramo tu = Tramo(Params(true), eU);
            float[] sU = Izq(Saca(Tramo(Params(false), eU))), cU = Izq(Saca(tu));
            double dU = BandaDb(cU, d, h, 125, 16000) - BandaDb(sU, d, h, 125, 16000);
            Info("mono: dos canales sin relacion: " + N(dU) + " dB en toda la banda; la mayor ganancia de banda " + N(tu.MonoBandasMaxDb) + " dB");
            Si("dos canales sin relacion: menos de 0,3 dB de cambio en toda la banda", Math.Abs(dU) < 0.3);
            // 5) lecturas partidas de otro tamano dan los mismos bytes
            float[] c2 = Izq(Saca(Tramo(Params(true), eC), 441, 1031, 3, 4096, 882, 1));
            bool ig = c2.Length == con.Length; for (int i = 0; ig && i < con.Length; i++) ig = c2[i] == con[i];
            Si("leer a trozos de 441, 1031, 3... da los mismos bytes que leer de a 4096", ig);
            bool fin = true; foreach (float v in con) if (float.IsNaN(v) || float.IsInfinity(v)) fin = false;
            Si("nada de NaN ni infinitos", fin);
        }

        // ---------------------------------------------------------------- la 23
        private static void Zumbido()
        {
            int n = 8 * Tasa;
            double[] musica = Rosa(n, 0.002);   // (casi en silencio: lo que se mira son las rayas del zumbido)
            double[] z = new double[n];
            for (int k = 1; k <= 6; k++) { double a = 0.01 / k; for (int i = 0; i < n; i++) z[i] += a * Math.Sin(2 * Math.PI * 60.0 * k * i / Tasa + k); }
            double[] t = new double[n]; for (int i = 0; i < n; i++) t[i] = 0.05 * Math.Sin(2 * Math.PI * 1000.0 * i / Tasa);
            double[] x = new double[n]; for (int i = 0; i < n; i++) x[i] = musica[i] + z[i] + t[i];
            float[] e = Intercala(x, x);
            float[] viejo = Izq(Saca(new QuitaZumbido(new Origen(e, 2), 60, true))), nuevo = Izq(Saca(new RocolaOsQuitaZumbidoMas(new Origen(e, 2), 60))), crudo = Izq(e);
            int d = 3 * Tasa, h = 7 * Tasa;
            Func<float[], double, double> raya = (y, f) => BandaDb(y, d, h, f - 1.5, f + 1.5);
            double[] hz = { 60, 120, 180, 240, 300, 360 };
            string s = "";
            for (int k = 0; k < 6; k++) s += (k > 0 ? "; " : "") + hz[k] + " Hz: sin " + N(raya(crudo, hz[k]) - raya(crudo, hz[k]), "0") + " antes " + N(raya(viejo, hz[k]) - raya(crudo, hz[k]), "0.0") + " ahora " + N(raya(nuevo, hz[k]) - raya(crudo, hz[k]), "0.0");
            Info("zumbido (dB contra la senal con zumbido): " + s);
            for (int k = 0; k < 4; k++)
                Si("la muesca de " + hz[k] + " Hz: de siempre y a fondo la quitan igual (diferencia " + N(Math.Abs(raya(nuevo, hz[k]) - raya(viejo, hz[k])), "0.00") + " dB, quitan " + N(raya(crudo, hz[k]) - raya(nuevo, hz[k]), "0") + ")", Math.Abs(raya(nuevo, hz[k]) - raya(viejo, hz[k])) < 0.5 && raya(crudo, hz[k]) - raya(nuevo, hz[k]) > 20.0);
            for (int k = 4; k < 6; k++)
                Si("la de " + hz[k] + " Hz solo la quita la de a fondo (de siempre " + N(raya(crudo, hz[k]) - raya(viejo, hz[k]), "0.0") + " dB; a fondo " + N(raya(crudo, hz[k]) - raya(nuevo, hz[k]), "0.0") + " dB)", raya(crudo, hz[k]) - raya(viejo, hz[k]) < 3.0 && raya(crudo, hz[k]) - raya(nuevo, hz[k]) > 20.0);
            double dt = BandaDb(nuevo, d, h, 990, 1010) - BandaDb(crudo, d, h, 990, 1010), dm = BandaDb(nuevo, d, h, 400, 8000) - BandaDb(crudo, d, h, 400, 8000);
            Si("el tono de 1 kHz y la musica de 400 Hz a 8 kHz no cambian (" + N(dt, "0.000") + " y " + N(dm, "0.000") + " dB)", Math.Abs(dt) < 0.02 && Math.Abs(dm) < 0.05);
            // el cambio en lo que se mide (la sonoridad K de la B): una cancion de verdad con zumbido no cambia mas de 0,01 dB
            float[] pasaViejo = viejo, pasaNuevo = nuevo; double ev = 0, en = 0;
            for (int i = d; i < h; i++) { ev += (double)pasaViejo[i] * pasaViejo[i]; en += (double)pasaNuevo[i] * pasaNuevo[i]; }
            Si("la energia total cambia menos de 0,02 dB entre las muescas de siempre y las de a fondo, aun con un zumbido exagerado, mas fuerte que la musica (" + N(10 * Math.Log10(en / ev), "0.0000") + ")", Math.Abs(10 * Math.Log10(en / ev)) < 0.02);
            Si("con la tecnica apagada la cadena pone la etapa de siempre", RocolaOsTecnicas.ZumbidoMas || Form1.RocolaOsZumbidoPon(new Origen(e, 2), 60) is QuitaZumbido);
            // el disco continuo: dos mitades seguidas con Sigue = una sola
            int mit = n / 2; float[] e1 = new float[2 * mit], e2 = new float[2 * mit]; Array.Copy(e, 0, e1, 0, e1.Length); Array.Copy(e, 2 * mit, e2, 0, e2.Length);
            RocolaOsQuitaZumbidoMas z1 = new RocolaOsQuitaZumbidoMas(new Origen(e1, 2), 60), z2 = new RocolaOsQuitaZumbidoMas(new Origen(e2, 2), 60); z2.Sigue(z1);
            float[] u = Saca(z1), v = Saca(z2); float[] todo = Saca(new RocolaOsQuitaZumbidoMas(new Origen(e, 2), 60));
            bool ig = u.Length + v.Length == todo.Length; for (int i = 0; ig && i < u.Length; i++) ig = u[i] == todo[i]; for (int i = 0; ig && i < v.Length; i++) ig = v[i] == todo[u.Length + i];
            Si("disco continuo: dos pistas seguidas con Sigue dan los mismos bytes que una sola", ig);
        }

        // ---------------------------------------------------------------- la 25
        private static void Tono()
        {
            // el acumulador: ruido blanco = las 8 bandas con la misma densidad (la de arriba solo hasta 20 kHz)
            int n = 12 * Tasa; double[] w = new double[n]; for (int i = 0; i < n; i++) w[i] = 0.1 * Azar();
            RocolaOsTonoAcum ac = new RocolaOsTonoAcum(Tasa);
            float[] e = Intercala(w, w); ac.Procesa(e, 0, e.Length);
            float[] d = ac.Resultado();
            Si("el acumulador oyo una cancion de 12 s", ac.Vale && d != null);
            if (d != null)
            {
                float mx = float.MinValue, mn = float.MaxValue; for (int b = 0; b < 7; b++) { mx = Math.Max(mx, d[b]); mn = Math.Min(mn, d[b]); }
                Si("ruido blanco: las densidades de las bandas se parecen (dispersion " + N(mx - mn) + " dB, menos de 3)", mx - mn < 3.0);
                // el rosa baja unos 3 dB por octava: de la banda de 158 Hz a la de 1 000 Hz (2,66 octavas) unos 8 dB
                double[] p = Rosa(n, 0.1); RocolaOsTonoAcum a2 = new RocolaOsTonoAcum(Tasa); float[] ep = Intercala(p, p); a2.Procesa(ep, 0, ep.Length); float[] dp = a2.Resultado();
                double bajada = dp[1] - dp[3];
                Info("tono: ruido rosa, de 158 Hz a 1 kHz baja " + N(bajada) + " dB (se esperan unos 8)");
                Si("ruido rosa: de la banda de 158 Hz a la de 1 kHz baja de 6 a 10 dB", bajada > 6 && bajada < 10);
            }
            Si("una cancion de menos de 20 bloques no cuenta", !new RocolaOsTonoAcum(Tasa).Vale);
            // la correccion: una cancion con +6 dB en la banda de 1 kHz frente al objetivo se baja 3 dB (la mitad, tope 3)
            float[] meta = { 0, 0, 0, 0, 0, 0, 0, 0 };
            float[] c1 = { 40, 40, 40, 46, 40, 40, 40, 40 };
            float[] p1 = Form1.RocolaOsTonoPedidoDe(c1, meta, 0f);
            Info("tono: +6 dB a 1 kHz pide " + (p1 == null ? "nada" : N(p1[3]) + " dB"));
            Si("una cancion con la banda de 1 kHz 6 dB sobre el objetivo se baja (tope de 3 dB)", p1 != null && p1[3] < -2.0 && p1[3] >= -3.0 - 1e-6);
            Si("igual al objetivo: nada que corregir", Form1.RocolaOsTonoPedidoDe(new float[] { 40, 40, 40, 40, 40, 40, 40, 40 }, meta, 0f) == null);
            float[] p2 = Form1.RocolaOsTonoPedidoDe(c1, meta, 8000f);
            Si("lo que esta sobre el corte de agudos de la cancion no se toca (corte 8 kHz: bandas de 10 y 15,8 kHz en 0)", p2 != null && p2[6] == 0f && p2[7] == 0f);
            // (la 59, bug 1) una cancion igual al promedio, con los agudos cortados, no pide nada (antes subia parejo todas sus bandas)
            float[] caida = { 60, 56, 50, 44, 38, 33, 28, 22 }, metaCaida; bool[] vm;
            RocolaOsTonoTabla.Forma(caida, 0f, out metaCaida, out vm);
            float[] p16 = Form1.RocolaOsTonoPedidoDe(caida, metaCaida, 16000f), p11 = Form1.RocolaOsTonoPedidoDe(caida, metaCaida, 11500f);
            Si("igual al promedio y con corte de 16 o de 11,5 kHz: nada que corregir (" + (p16 == null ? "nada" : N(p16[3]) + " dB") + " y " + (p11 == null ? "nada" : N(p11[3]) + " dB") + ")", p16 == null && p11 == null);
            // la tabla: guardar, volver a leer y que un archivo cambiado ya no valga; el objetivo con 30 canciones
            string dir = Path.Combine(Path.GetTempPath(), "tec-tono-" + Environment.ProcessId); Directory.CreateDirectory(dir);
            string cancion = Path.Combine(dir, "a.mp3"); File.WriteAllBytes(cancion, new byte[1000]);
            long l, c, s; RocolaOsMedidaTabla.Sello(cancion, out l, out c, out s);
            RocolaOsTonoTabla.Reinicia();
            RocolaOsTonoTabla.Guarda(cancion, l, c, s, ac);
            Si("guardada, la cancion tiene su tono", RocolaOsTonoTabla.Tiene(cancion));
            File.WriteAllBytes(cancion, new byte[2000]);
            Si("si el archivo cambia, su tono ya no vale", !RocolaOsTonoTabla.Tiene(cancion));
            Si("sin 30 canciones no hay objetivo", RocolaOsTonoTabla.Objetivo() == null);
            // 40 canciones con el mismo tono de base y la banda de 1 kHz 2 dB arriba o abajo al alternar: el objetivo es el promedio
            float[] basePb = { 60, 56, 50, 44, 38, 33, 28, 22 };
            for (int i = 0; i < 40; i++)
            {
                string ci = Path.Combine(dir, "c" + i + ".mp3"); File.WriteAllBytes(ci, new byte[100 + i]);
                long l2, c2, s2; RocolaOsMedidaTabla.Sello(ci, out l2, out c2, out s2);
                float[] di = (float[])basePb.Clone(); di[3] += (i % 2 == 0 ? 2f : -2f) + 0.5f * (i % 3 - 1);
                RocolaOsTonoTabla.Guarda(ci, l2, c2, s2, di);
            }
            float[] ob = RocolaOsTonoTabla.Objetivo();
            Si("con 40 canciones hay objetivo", ob != null);
            if (ob != null)
            {
                float m0 = 0; for (int b = 0; b < 8; b++) m0 += basePb[b]; m0 /= 8f;
                Info("tono: el objetivo es " + string.Join(";", Array.ConvertAll(ob, q => N(q, "0.0"))));
                Si("el objetivo es el promedio de la forma (cada banda de base menos su media; la de 1 kHz alrededor de su base)", Math.Abs(ob[0] - (basePb[0] - m0)) < 0.6 && Math.Abs(ob[7] - (basePb[7] - m0)) < 0.6 && Math.Abs(ob[3] - (basePb[3] - m0)) < 1.0);
            }
            RocolaOsTonoTabla.Reinicia();
            Si("la tabla se lee otra vez del archivo y sigue teniendo lo guardado (40 canciones y las 8 densidades a la decima de dB)", RocolaOsTonoTabla.Cuantas >= 40 && RocolaOsTonoTabla.De(Path.Combine(dir, "c5.mp3")) is float[] q5 && Math.Abs(q5[0] - 60f) < 0.06f && Math.Abs(q5[7] - 22f) < 0.06f);
            try { Directory.Delete(dir, true); } catch { }
        }

        // ---------------------------------------------------------------- lo que cuestan
        private static void Cpu()
        {
            int seg = 30, n = seg * Tasa;
            double[] l = Rosa(n, 0.1), r = Rosa(n, 0.1);
            float[] e = Intercala(l, r);
            float[] b = new float[4410];
            Func<RocolaOsBillar2Params, double> mide = p =>
            {
                RocolaOsBillar2Diseno.Para(Tasa, p); double mejor = double.MaxValue;
                for (int v = 0; v < 3; v++) { RocolaOsBillar2Tramo t = Tramo(p, e); double a0 = RocolaOsBillar2Prueba.CpuMs(); while (t.Read(b, 0, b.Length) > 0) { } mejor = Math.Min(mejor, RocolaOsBillar2Prueba.CpuMs() - a0); }
                return mejor / seg;
            };
            double sin = mide(Params(false)), con = mide(Params(true));
            Info("cpu: el tramo B de fabrica " + N(sin) + " ms de procesador por segundo de musica; con el mono por bandas " + N(con) + " ms (" + N(con - sin) + " mas, " + N((con - sin) / 10.0) + " % de un nucleo)");
            Si("cpu: el mono por bandas cuesta menos de 3 ms por segundo de musica de mas", con - sin < 3.0);
            // el zumbido: 4 muescas frente a 6, por segundo de musica
            float[] x = e; Func<Func<NAudio.Wave.ISampleProvider>, double> medeZ = f =>
            {
                double mejor = double.MaxValue;
                for (int v = 0; v < 3; v++) { NAudio.Wave.ISampleProvider t = f(); double a0 = RocolaOsBillar2Prueba.CpuMs(); while (t.Read(b, 0, b.Length) > 0) { } mejor = Math.Min(mejor, RocolaOsBillar2Prueba.CpuMs() - a0); }
                return mejor / seg;
            };
            double z4 = medeZ(() => new QuitaZumbido(new Origen(x, 2), 60, true)), z6 = medeZ(() => new RocolaOsQuitaZumbidoMas(new Origen(x, 2), 60));
            Info("cpu: el zumbido de siempre (4 muescas) " + N(z4) + " ms por segundo de musica; a fondo (6 muescas) " + N(z6) + " ms (" + N(z6 - z4) + " mas, solo en las canciones con zumbido)");
            Si("cpu: el zumbido a fondo cuesta menos de 3 ms por segundo de musica", z6 < 3.0);
            // el tono: el acumulador mientras se mide, y las 8 campanas
            double mt = double.MaxValue;
            for (int v = 0; v < 3; v++) { RocolaOsTonoAcum a = new RocolaOsTonoAcum(Tasa); double a0 = RocolaOsBillar2Prueba.CpuMs(); a.Procesa(e, 0, e.Length); mt = Math.Min(mt, RocolaOsBillar2Prueba.CpuMs() - a0); }
            Info("cpu: el acumulador del tono (solo mientras se mide) " + N(mt / seg) + " ms por segundo de musica");
            Si("cpu: el acumulador del tono cuesta menos de 1 ms por segundo de musica", mt / seg < 1.0);
        }
    }

    public partial class Form1
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraTecnicasPrueba() { RocolaOsOrdenes.Si("--prueba-tecnicas-a", RocolaOsTecnicasPrueba.Corre); }
    }
}
