// LA ORDEN DE PRUEBA DE LAS TECNICAS 1, 4 Y 5 DEL BILLAR (TEB; RocolaOs.TecnicasB.cs y sus tres piezas): `rocola-xp --prueba-tecnicas-b [PARTE...]` con SENALES SINTETICAS (cuentas;
// nada se oyo). Cada comprobacion es una linea «BIEN» o «MAL». Partes: registro (el apartado, las claves y que apagadas no arman nada), volumen (la 5), reactivo (la 4), radio (la 1) y cpu.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Rocola
{
    internal static class RocolaOsTecnicasBPrueba
    {
        private static int bien, mal;
        private const int Tasa = 44100;
        private static string N(double v, string f = "0.00") { return v.ToString(f, CultureInfo.InvariantCulture); }
        private static void Si(string que, bool ok) { if (ok) { bien++; Console.WriteLine("BIEN  " + que); } else { mal++; Console.WriteLine("MAL   " + que); } }
        private static void Info(string que) { Console.WriteLine("INFO  " + que); }

        internal static int Corre(string[] a)
        {
            bien = 0; mal = 0;
            if (a.Length == 0) a = new[] { "registro", "volumen", "reactivo", "radio", "cpu" };
            foreach (string p in a)
            {
                Console.WriteLine("== " + p);
                try
                {
                    switch (p)
                    {
                        case "registro": Registro(); break;
                        case "volumen": Volumen(); break;
                        case "reactivo": Reactivo(); break;
                        case "radio": Radio(); break;
                        case "cpu": Cpu(); break;
                        default: Console.Error.WriteLine("parte desconocida: " + p); return 2;
                    }
                }
                finally { RocolaOsTecnicasB.ForzarRadio = null; RocolaOsTecnicasB.ForzarReactivo = null; RocolaOsTecnicasB.ForzarVolumen = null; RocolaOsTecnicasB.ForzarVolumenDb = null; RocolaOsTecnicasB.ForzarNivel = null; Form1.RocolaOsNochePon(0f, 0f); RocolaOs.PonAjuste(RocolaOsTecnicasB.KVolumenRef, ""); }
            }
            Console.WriteLine(mal == 0 ? "TODO BIEN (" + bien + " comprobaciones)" : mal + " MAL de " + (bien + mal));
            return mal == 0 ? 0 : 1;
        }

        // ---------------------------------------------------------------- lo comun
        private sealed class Origen : NAudio.Wave.ISampleProvider
        {
            private readonly float[] d; private int p; private readonly NAudio.Wave.WaveFormat f;
            internal Origen(float[] datos) { d = datos; f = NAudio.Wave.WaveFormat.CreateIeeeFloatWaveFormat(Tasa, 2); }
            public NAudio.Wave.WaveFormat WaveFormat { get { return f; } }
            System.Func<float[], int, int, int> lp_; public int Read(Span<float> destino) { return Puente.Lee(lp_ ??= Read, destino); }
            public int Read(float[] b, int o, int c) { int n = Math.Min(c, d.Length - p); if (n <= 0) return 0; Array.Copy(d, p, b, o, n); p += n; return n; }
        }
        // lee todo por trozos de 'trozo' muestras (por defecto 2 * 512: un trozo de la pieza de la 5 por llamada); devuelve el mono
        private static float[] Saca(NAudio.Wave.ISampleProvider s, int trozo = 1024, Action<int> trasCada = null)
        {
            List<float> r = new List<float>(); float[] b = new float[trozo]; int k = 0;
            while (true) { int n = s.Read(b, 0, trozo); if (n <= 0) break; for (int i = 0; i + 1 < n; i += 2) r.Add(b[i]); k++; if (trasCada != null) trasCada(k); }
            return r.ToArray();
        }
        private static float[] Dos(double[] m) { float[] e = new float[2 * m.Length]; for (int i = 0; i < m.Length; i++) { e[2 * i] = (float)m[i]; e[2 * i + 1] = (float)m[i]; } return e; }
        private static uint sem = 987654;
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
        // ruido blanco pasado por un paso banda (centro, Q), con su eficaz
        private static double[] Banda(int n, double hz, double q, double rms)
        {
            RocolaOsBq b = RocolaOsBq.PasoBanda(hz, q, Tasa), b2 = RocolaOsBq.PasoBanda(hz, q, Tasa); double[] y = new double[n]; double s2 = 0;
            for (int i = 0; i < n; i++) { double v = b2.Proc(b.Proc(Azar())); y[i] = v; s2 += v * v; }
            double g = rms / Math.Sqrt(s2 / n); for (int i = 0; i < n; i++) y[i] *= g;
            return y;
        }
        private static double Db(double p) { return 10.0 * Math.Log10(p + 1e-30); }
        // el nivel que ve la tecnica 1 (potencia tras el paso alto de 100 Hz) de un trozo
        private static double Nivel(double[] m, int desde, int hasta)
        {
            RocolaOsBq h = RocolaOsBq.PasoAlto(100.0, 0.7071, Tasa); double s = 0; int c = 0;
            for (int i = 0; i < hasta; i++) { double v = h.Proc(m[i]); if (i >= desde) { s += v * v; c++; } }
            return Db(s / Math.Max(1, c)) + RocolaOsRadio.OffsetLufsDb;
        }
        private static double Eficaz(float[] x, int d, int h) { double s = 0; for (int i = d; i < h; i++) s += (double)x[i] * x[i]; return Math.Sqrt(s / Math.Max(1, h - d)); }
        // la potencia (dB) de x entre f1 y f2 (FFT de 16384 con Hann, promedio de los bloques de [desde, hasta))
        private static double BandaDb(float[] x, int desde, int hasta, double f1, double f2, int n = 16384)
        {
            double pot = 0; int bl = 0;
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

        // ---------------------------------------------------------------- el apartado, las claves y lo apagado
        private static void Registro()
        {
            RocolaOsTecnica[] t = RocolaOsTecnicas.Todas();
            string[] ids = { "radio", "eq_reactivo", "curva_volumen" };
            foreach (string id in ids)
            {
                RocolaOsTecnica x = Array.Find(t, q => q.Id == id);
                Si("«" + id + "» esta en el apartado, con su clave, su renglon y su descripcion", x != null && !string.IsNullOrEmpty(x.Clave) && !string.IsNullOrEmpty(x.Nombre) && !string.IsNullOrEmpty(x.Que) && !string.IsNullOrEmpty(x.Ayuda));
                if (x == null) continue;
                Si("«" + id + "»: el renglon (" + x.Que.Length + ") y la descripcion (" + x.Ayuda.Length + ") caben (75 y 230 letras)", x.Que.Length <= 75 && x.Ayuda.Length <= 230);
                Si("«" + id + "»: la clave " + x.Clave + " esta declarada y APAGADA de fabrica", Array.Exists(RocolaOsTecnicas.Claves(), k => k.Nombre == x.Clave && k.DeFabrica == "0"));
            }
            RocolaOsTecnica r1 = Array.Find(t, q => q.Id == "radio");
            Si("la 1 tiene sus tres grados (suave, media y radio) y su clave del grado (de fabrica 1 = media)", r1 != null && r1.Grados != null && r1.Grados.Length == 3 && r1.GradoClave == RocolaOsTecnicasB.KRadioGrado
                && Array.Exists(RocolaOsTecnicas.Claves(), k => k.Nombre == RocolaOsTecnicasB.KRadioGrado && k.DeFabrica == "1"));
            // apagadas: ni se arma una pieza
            RocolaOsReceta rec = new RocolaOsReceta { Cadena = 'B' };
            NAudio.Wave.ISampleProvider o = new Origen(new float[2000]);
            RocolaOsTecnicasB.ForzarRadio = 0; RocolaOsTecnicasB.ForzarReactivo = false; RocolaOsTecnicasB.ForzarVolumen = false;
            NAudio.Wave.ISampleProvider sale = RocolaOsTecnicasB.Pon(rec, o, () => 1.0, 3.0);
            Si("las tres APAGADAS: la cadena B no arma ninguna pieza (bit a bit como antes)", ReferenceEquals(sale, o) && rec.Piezas.Count == 0);
            RocolaOsTecnicasB.ForzarRadio = 2; RocolaOsTecnicasB.ForzarReactivo = true; RocolaOsTecnicasB.ForzarVolumen = true;
            rec = new RocolaOsReceta { Cadena = 'B' };
            sale = RocolaOsTecnicasB.Pon(rec, o, () => 1.0, 3.0);
            Si("las tres encendidas arman 3 piezas en el orden 4, 5, 1", rec.Piezas.Count == 3 && rec.Piezas[0] is RocolaOsReactivoEq && rec.Piezas[1] is RocolaOsCurvaVolumen && rec.Piezas[2] is RocolaOsRadio && ReferenceEquals(sale, rec.Piezas[2]));
            rec = new RocolaOsReceta { Cadena = 'A' };
            Si("en la cadena A (sin el modo billar) no arman nada, aunque esten encendidas", ReferenceEquals(RocolaOsTecnicasB.Pon(rec, o, () => 1.0, 3.0), o) && rec.Piezas.Count == 0);
        }

        // ---------------------------------------------------------------- la 5
        private static void Volumen()
        {
            // las curvas de ISO 226
            Si("ISO 226: a 1 kHz, 40 fonios son 40 dB (" + N(RocolaOsContorno.Spl(1000.0, 40)) + ")", Math.Abs(RocolaOsContorno.Spl(1000.0, 40) - 40.0) < 0.1);
            Si("ISO 226: a 100 Hz, 40 fonios piden unos 64 dB (" + N(RocolaOsContorno.Spl(100.0, 40)) + ", la tabla dice 64,4)", Math.Abs(RocolaOsContorno.Spl(100.0, 40) - 64.4) < 1.0);
            Si("ISO 226: a 63 Hz, 40 fonios piden unos 73 dB (" + N(RocolaOsContorno.Spl(63.0, 40)) + ", la tabla dice 73,1)", Math.Abs(RocolaOsContorno.Spl(63.0, 40) - 73.1) < 1.0);
            Si("ISO 226: a 4 kHz, 40 fonios piden unos 36 dB (" + N(RocolaOsContorno.Spl(4000.0, 40)) + ", la tabla dice 36,6)", Math.Abs(RocolaOsContorno.Spl(4000.0, 40) - 36.6) < 1.0);
            Si("la reposicion a 1 kHz es 0 baje lo que baje el volumen", Math.Abs(RocolaOsContorno.Reposicion(1000.0, 20.0)) < 1e-9 && Math.Abs(RocolaOsContorno.Reposicion(1000.0, 6.0)) < 1e-9);
            double r100 = RocolaOsContorno.Reposicion(100.0, 20.0), r100b = RocolaOsContorno.Reposicion(100.0, 10.0);
            Info("la reposicion a 100 Hz: " + N(r100b) + " dB al bajar 10 dB, " + N(r100) + " dB al bajar 20 dB");
            Si("la reposicion de graves crece con lo que baja el volumen (de 10 dB a 20 dB: 2 a 4,5 y 5 a 8 dB a 100 Hz)", r100b > 2.0 && r100b < 4.5 && r100 > 5.0 && r100 < 8.0 && r100 > r100b);
            double g0, h0, g10, h10, g20, h20;
            RocolaOsContorno.Estantes(0.0, Tasa, out g0, out h0); RocolaOsContorno.Estantes(10.0, Tasa, out g10, out h10); RocolaOsContorno.Estantes(20.0, Tasa, out g20, out h20);
            Info("estantes: -10 dB de volumen = graves +" + N(g10) + " y agudos +" + N(h10) + " dB; -20 dB = graves +" + N(g20) + " y agudos +" + N(h20) + " dB");
            Si("sin bajar el volumen no hay estantes (0 y 0)", g0 == 0.0 && h0 == 0.0);
            Si("al bajar 20 dB: graves entre 3,5 y 8 dB y agudos entre 0,3 y 4 dB; y crecen con la bajada", g20 >= 3.5 && g20 <= 8.0 && h20 >= 0.3 && h20 <= 4.0 && g20 > g10 && h20 >= h10);
            // el ajuste del estante a la curva: a cada frecuencia de los graves, a menos de 1,5 dB de lo que pide el oido
            { RocolaOsBq e = RocolaOsBq.EstanteGrave(RocolaOsContorno.FcGraves, g20, Tasa); double peor = 0; foreach (double f in RocolaOsContorno.FrecuenciasGraves) peor = Math.Max(peor, Math.Abs(e.MagDb(f, Tasa) - RocolaOsContorno.Reposicion(f, 20.0))); Si("el estante de graves sigue a la curva de 80 a 400 Hz a menos de 1,5 dB (peor " + N(peor) + ")", peor < 1.5); }
            { RocolaOsBq e = RocolaOsBq.EstanteAgudo(RocolaOsContorno.FcAgudos, h20, Tasa); double peor = 0; foreach (double f in RocolaOsContorno.FrecuenciasAgudos) peor = Math.Max(peor, Math.Abs(e.MagDb(f, Tasa) - RocolaOsContorno.Reposicion(f, 20.0))); Si("el estante de agudos sigue a la curva de 6,3 a 12,5 kHz a menos de 1,5 dB (peor " + N(peor) + ")", peor < 1.5); }

            int n = 8 * Tasa; double[] m = Rosa(n, 0.05); float[] e2 = Dos(m);
            RocolaOsTecnicasB.ForzarNivel = -24;
            RocolaOs.PonAjuste(RocolaOsTecnicasB.KVolumenRef, "-24");
            // la referencia (volumen 0, nivel -24): NADA cambia, bit a bit
            RocolaOsTecnicasB.ForzarVolumenDb = 0;
            float[] a = Saca(new RocolaOsCurvaVolumen(new Origen(e2), 3.0));
            bool igual = a.Length == n; for (int i = 0; igual && i < n; i++) igual = a[i] == (float)m[i];
            Si("con el volumen de referencia (0 dB, nivel -24) sale IGUAL, bit a bit", igual);
            // -20 dB: la respuesta
            RocolaOsTecnicasB.ForzarVolumenDb = -20;
            RocolaOsCurvaVolumen p20 = new RocolaOsCurvaVolumen(new Origen(e2), 3.0);
            float[] b = Saca(p20);
            float[] ent = new float[n]; for (int i = 0; i < n; i++) ent[i] = (float)m[i];
            double sGraves = BandaDb(b, Tasa, n, 90, 250) - BandaDb(ent, Tasa, n, 90, 250), sMed = BandaDb(b, Tasa, n, 800, 1600) - BandaDb(ent, Tasa, n, 800, 1600), sAg = BandaDb(b, Tasa, n, 8000, 14000) - BandaDb(ent, Tasa, n, 8000, 14000);
            Info("a -20 dB: graves (90-250 Hz) " + N(sGraves) + " dB, medios (0,8-1,6 kHz) " + N(sMed) + " dB, agudos (8-14 kHz) " + N(sAg) + " dB (estantes: +" + N(p20.GravesDb) + " y +" + N(p20.AgudosDb) + ")");
            Si("a -20 dB los graves suben 2 a 7 dB, los medios quedan en 0 (+-0,3 dB) y los agudos suben de 0,3 a 4 dB", sGraves > 2.0 && sGraves < 7.0 && Math.Abs(sMed) < 0.3 && sAg > 0.3 && sAg < 4.0);
            Si("el estante vale lo que la cuenta (los 2 estantes de la pieza = Estantes(20))", Math.Abs(p20.GravesDb - g20) < 0.01 && Math.Abs(p20.AgudosDb - h20) < 0.01);
            // el nivel: -18 con el volumen en 0 es MAS fuerte que la referencia: no resta nada (solo repone)
            RocolaOsTecnicasB.ForzarVolumenDb = 0; RocolaOsTecnicasB.ForzarNivel = -18;
            { double g, h; RocolaOsCurvaVolumen.Objetivos(Tasa, 3.0, out g, out h); Si("con el nivel mas alto que el de referencia (-18) no recorta ni sube nada", g == 0.0 && h == 0.0); }
            RocolaOsTecnicasB.ForzarNivel = -30;
            { double g, h; RocolaOsCurvaVolumen.Objetivos(Tasa, 3.0, out g, out h); double g6, h6; RocolaOsContorno.Estantes(6.0, Tasa, out g6, out h6); Si("el nivel -30 (6 dB bajo el de referencia) cuenta como bajar 6 dB (" + N(g) + " y " + N(h) + ")", Math.Abs(g - g6) < 1e-9 && Math.Abs(h - h6) < 1e-9 && g > 0.5); }
            RocolaOsTecnicasB.ForzarNivel = -24;
            // (la 59, bug 2) la referencia es el nivel del bar y no un numero fijo: con -26 guardado, volumen 0 y de dia, nada cambia
            {
                RocolaOs.PonAjuste(RocolaOsTecnicasB.KVolumenRef, "-26"); RocolaOsTecnicasB.ForzarNivel = -26; RocolaOsTecnicasB.ForzarVolumenDb = 0;
                double g, h; RocolaOsCurvaVolumen.Objetivos(Tasa, 3.0, out g, out h);
                float[] z = Saca(new RocolaOsCurvaVolumen(new Origen(e2), 3.0)); bool bit = z.Length == n; for (int i = 0; bit && i < n; i++) bit = z[i] == (float)m[i];
                Si("con el nivel del bar en -26 (la referencia guardada) y el volumen en 0 no baja nada y sale bit a bit igual (graves " + N(g) + ", agudos " + N(h) + ")", g == 0.0 && h == 0.0 && bit);
                RocolaOs.PonAjuste(RocolaOsTecnicasB.KVolumenRef, "0");
                RocolaOsCurvaVolumen.Objetivos(Tasa, 3.0, out g, out h);
                Si("sin referencia guardada tampoco (cuenta el nivel de ahora)", g == 0.0 && h == 0.0);
                string vAntes = RocolaOs.Ajuste(RocolaOsTecnicasB.KVolumen); string nAntes = RocolaOs.Ajuste(RocolaOsCadenasNuevas.ClaveNivel);
                RocolaOs.PonAjuste(RocolaOsCadenasNuevas.ClaveNivel, "-26");
                RocolaOs.PonAjuste(RocolaOsTecnicasB.KVolumen, "0"); RocolaOsTecnicasB.GuardaReferencia(); int apagada = RocolaOs.AjusteEntero(RocolaOsTecnicasB.KVolumenRef);
                RocolaOs.PonAjuste(RocolaOsTecnicasB.KVolumen, "1"); RocolaOsTecnicasB.GuardaReferencia(); int encendida = RocolaOs.AjusteEntero(RocolaOsTecnicasB.KVolumenRef);
                RocolaOs.PonAjuste(RocolaOsCadenasNuevas.ClaveNivel, "-20"); RocolaOsTecnicasB.GuardaReferencia(); int despues = RocolaOs.AjusteEntero(RocolaOsTecnicasB.KVolumenRef);
                Si("apagada no guarda nada (" + apagada + "); al encenderla guarda el nivel de ahora (" + encendida + ") y ya no lo cambia (" + despues + ")", apagada == 0 && encendida == -26 && despues == -26);
                RocolaOs.PonAjuste(RocolaOsTecnicasB.KVolumen, vAntes ?? ""); RocolaOs.PonAjuste(RocolaOsCadenasNuevas.ClaveNivel, nAntes ?? "");
                RocolaOs.PonAjuste(RocolaOsTecnicasB.KVolumenRef, "-24"); RocolaOsTecnicasB.ForzarNivel = -24; RocolaOsTecnicasB.ForzarVolumenDb = -20;
            }
            // la noche: la mezcla del corte entera = sin graves (solo agudos)
            RocolaOsTecnicasB.ForzarVolumenDb = -20;
            Form1.RocolaOsNochePon(1f, 8f);
            { double g, h; RocolaOsCurvaVolumen.Objetivos(Tasa, 3.0, out g, out h); Si("DE NOCHE (la noche entera) NO devuelve los graves (" + N(g) + " dB) y los agudos si (" + N(h) + " dB)", g == 0.0 && h > 0.1); }
            Form1.RocolaOsNochePon(0.5f, 0f);
            { double g, h; RocolaOsCurvaVolumen.Objetivos(Tasa, 3.0, out g, out h); Si("con la noche a la mitad solo repone la mitad de los graves (" + N(g) + " de " + N(g20) + ")", Math.Abs(g - g20 * 0.5) < 0.01); }
            Form1.RocolaOsNochePon(0f, 0f);
            // la holgura: sin sitio hasta 0 dBFS no sube mas de lo que baja el volumen
            RocolaOsTecnicasB.ForzarVolumenDb = 0; RocolaOsTecnicasB.ForzarNivel = -30;
            { double g, h; RocolaOsCurvaVolumen.Objetivos(Tasa, 0.0, out g, out h); Si("con el volumen en 0 y la cancion al techo (holgura 0) no sube nada (" + N(g) + ")", g == 0.0 && h == 0.0); }
            { double g, h; RocolaOsCurvaVolumen.Objetivos(Tasa, 1.0, out g, out h); Si("con 1 dB de holgura no sube mas de 1 dB (" + N(g) + " y " + N(h) + ")", g <= 1.0 + 1e-9 && h <= 1.0 + 1e-9 && g > 0.9); }
            RocolaOsTecnicasB.ForzarVolumenDb = -10; RocolaOsTecnicasB.ForzarNivel = -24;
            { double g, h; RocolaOsCurvaVolumen.Objetivos(Tasa, 0.0, out g, out h); double g10b, h10b; RocolaOsContorno.Estantes(10.0, Tasa, out g10b, out h10b); Si("con el volumen en -10 la holgura de 10 dB que da el volumen basta (" + N(g) + ")", Math.Abs(g - g10b) < 1e-9); }
            // la rampa: de 0 a -20 dB a mitad de camino, el cambio por trozo es chico y llega
            RocolaOsTecnicasB.ForzarVolumenDb = 0;
            RocolaOsCurvaVolumen pr = new RocolaOsCurvaVolumen(new Origen(e2), 3.0);
            double ant = 0, mayorPaso = 0; int trozos = 0; double alLlegar = -1;
            Saca(pr, 1024, k =>
            {
                if (k == 100) RocolaOsTecnicasB.ForzarVolumenDb = -20;
                double paso = Math.Abs(pr.GravesDb - ant); if (paso > mayorPaso) mayorPaso = paso; ant = pr.GravesDb; trozos++;
                if (alLlegar < 0 && k > 100 && Math.Abs(pr.GravesDb - pr.ObjGravesDb) < 0.01) alLlegar = k;
            });
            Info("rampa: el mayor cambio por trozo de 512 cuadros " + N(mayorPaso, "0.000") + " dB; llega en " + N(alLlegar - 100, "0") + " trozos (" + N((alLlegar - 100) * 512.0 / Tasa) + " s)");
            Si("la rampa no pasa de 6 dB por segundo (0,07 dB por trozo) y llega al objetivo", mayorPaso <= 6.0 * 512.0 / Tasa + 1e-6 && alLlegar > 0);
            // el disco continuo
            RocolaOsTecnicasB.ForzarVolumenDb = -20;
            RocolaOsCurvaVolumen v1 = new RocolaOsCurvaVolumen(new Origen(e2), 3.0); Saca(v1);
            RocolaOsCurvaVolumen v2 = new RocolaOsCurvaVolumen(new Origen(e2), 3.0); v2.Sigue(v1);
            float[] pri = new float[2048]; v2.Read(pri, 0, pri.Length);
            Si("el disco continuo sigue con las ganchos de la anterior (sin rampa desde cero)", Math.Abs(v2.GravesDb - v1.GravesDb) < 0.01);
        }

        // ---------------------------------------------------------------- la 4
        private static void Reactivo()
        {
            int seg = 24, n = seg * Tasa;
            // 1) un tono parejo (ruido rosa estacionario) no activa nada
            double[] m = Rosa(n, 0.05);
            RocolaOsReactivoEq e1 = new RocolaOsReactivoEq(new Origen(Dos(m))); Saca(e1, 4096);
            Info("estacionario: bajada media " + N(e1.MediaD3, "0.000") + " (2 a 5 kHz) y " + N(e1.MediaDS, "0.000") + " dB (eses); mayor " + N(e1.MaxD3) + " y " + N(e1.MaxDS) + " dB");
            Si("un ruido parejo (estacionario) no activa nada: bajada media menos de 0,1 dB y la mayor menos de 1 dB", e1.MediaD3 < 0.1 && e1.MediaDS < 0.1 && e1.MaxD3 < 1.0 && e1.MaxDS < 1.0);
            // 2) rafagas: cada 2 s, 120 ms de energia extra en 2-5 kHz (+12 dB sobre el cuerpo); y por separado en 7 kHz
            double[] cuerpo = Rosa(n, 0.05), dureza = Banda(n, 3200, 1.0, 0.05), ese = Banda(n, 7000, 1.5, 0.05), mezcla = new double[n], mezclaS = new double[n];
            for (int i = 0; i < n; i++)
            {
                int pos = i % (2 * Tasa); bool rafaga = pos < (int)(0.12 * Tasa) && i > 4 * Tasa;
                mezcla[i] = cuerpo[i] + (rafaga ? 6.0 * dureza[i] : 0.0); mezclaS[i] = cuerpo[i] + (rafaga ? 3.2 * ese[i] : 0.0);
            }
            RocolaOsReactivoEq e2 = new RocolaOsReactivoEq(new Origen(Dos(mezcla))); Saca(e2, 4096);
            Info("rafagas de durezas: bajada media " + N(e2.MediaD3, "0.000") + " dB, mayor " + N(e2.MaxD3) + " dB (la de las eses: mayor " + N(e2.MaxDS) + ")");
            Si("las rafagas de durezas (2 a 5 kHz) bajan esa zona entre 2 y 6 dB (mayor " + N(e2.MaxD3) + ")", e2.MaxD3 >= 2.0 && e2.MaxD3 <= 6.0 + 1e-6);
            Si("y en total, menos de medio dB de media (" + N(e2.MediaD3, "0.000") + ")", e2.MediaD3 < 0.5);
            Si("las durezas casi no mueven la zona de las eses (" + N(e2.MaxDS) + " dB, menos de 2,5)", e2.MaxDS < 2.5);
            RocolaOsReactivoEq e3 = new RocolaOsReactivoEq(new Origen(Dos(mezclaS))); Saca(e3, 4096);
            Si("las rafagas de eses (5 a 9 kHz) bajan esa zona entre 2 y 6 dB (mayor " + N(e3.MaxDS) + ") y en total menos de medio dB (" + N(e3.MediaDS, "0.000") + ")", e3.MaxDS >= 2.0 && e3.MaxDS <= 6.0 + 1e-6 && e3.MediaDS < 0.5);
            // 3) lo que sale: en la rafaga la zona baja; fuera de ella, igual
            float[] sal = Saca(new RocolaOsReactivoEq(new Origen(Dos(mezcla))), 4096);
            float[] ent = new float[n]; for (int i = 0; i < n; i++) ent[i] = (float)mezcla[i];
            double dentroB = 0, fueraB = 0; int cd = 0, cf = 0;
            for (int ciclo = 3; ciclo < 11; ciclo++)
            {
                int ini = ciclo * 2 * Tasa;
                double sd = BandaDb(sal, ini + 200, ini + 200 + 4096, 2000, 5000, 4096) - BandaDb(ent, ini + 200, ini + 200 + 4096, 2000, 5000, 4096);   // la rafaga (primeros 93 ms)
                double sf = BandaDb(sal, ini + 3 * Tasa / 2, ini + 3 * Tasa / 2 + 16384, 2000, 5000) - BandaDb(ent, ini + 3 * Tasa / 2, ini + 3 * Tasa / 2 + 16384, 2000, 5000);   // tranquilo
                if (ciclo >= 4) { dentroB += sd; cd++; fueraB += sf; cf++; }
            }
            Info("en la rafaga la zona de 2 a 5 kHz sale " + N(dentroB / Math.Max(1, cd)) + " dB; fuera de ella " + N(fueraB / Math.Max(1, cf)) + " dB (respecto a la entrada)");
            Si("durante la rafaga la zona de 2 a 5 kHz baja de 1,5 a 6 dB y fuera de ella queda igual (menos de 0,3 dB)", dentroB / Math.Max(1, cd) < -1.5 && dentroB / Math.Max(1, cd) > -6.3 && Math.Abs(fueraB / Math.Max(1, cf)) < 0.3);
            // 4) independiente del volumen: la misma musica a 0,1 sale 0,1 veces lo mismo
            float[] peq = Saca(new RocolaOsReactivoEq(new Origen(Dos(Escala(mezcla, 0.1)))), 4096);
            double mayor = 0; for (int i = 0; i < n; i++) mayor = Math.Max(mayor, Math.Abs(peq[i] - 0.1 * sal[i]));
            Si("no depende del volumen: la misma musica a 0,1 sale 0,1 veces lo mismo (error mayor " + N(mayor, "0.0000000") + ")", mayor < 2e-5);
            // 5) leer a trozos raros da los mismos bytes
            float[] raros = Saca(new RocolaOsReactivoEq(new Origen(Dos(mezcla))), 1022);
            bool igual = raros.Length == sal.Length; for (int i = 0; igual && i < sal.Length; i++) igual = raros[i] == sal[i];
            Si("leer a trozos de otro tamano da los mismos bytes", igual);
            // 6) una cancion mono sale mono (los dos canales iguales)
            RocolaOsReactivoEq e6 = new RocolaOsReactivoEq(new Origen(Dos(mezcla))); float[] st = new float[8192]; e6.Read(st, 0, st.Length);
            bool ig = true; for (int i = 0; i < st.Length; i += 2) if (st[i] != st[i + 1]) ig = false;
            Si("los dos canales salen iguales", ig);
            // 7) el disco continuo: dos mitades seguidas = la entera (la segunda sigue con la memoria de la primera)
            int mitad = n / 2;
            double[] A = new double[mitad], B = new double[n - mitad]; Array.Copy(mezcla, 0, A, 0, mitad); Array.Copy(mezcla, mitad, B, 0, n - mitad);
            RocolaOsReactivoEq pa = new RocolaOsReactivoEq(new Origen(Dos(A))); float[] sa = Saca(pa, 4096);
            RocolaOsReactivoEq pb = new RocolaOsReactivoEq(new Origen(Dos(B))); pb.Sigue(pa); float[] sb = Saca(pb, 4096);
            double dif = 0; for (int i = 0; i < sb.Length; i++) dif = Math.Max(dif, Math.Abs(sb[i] - sal[mitad + i]));
            Si("disco continuo: la segunda pista sigue como si fuera una sola (diferencia mayor " + N(dif, "0.0000000") + ")", dif < 1e-6);
        }
        private static double[] Escala(double[] x, double g) { double[] y = new double[x.Length]; for (int i = 0; i < x.Length; i++) y[i] = x[i] * g; return y; }

        // ---------------------------------------------------------------- la 1
        private static void Radio()
        {
            Si("el recorte suave: por debajo del codo, nada", RocolaOsRadio.Recorta(0.5, 0.6, 0.9) == 0.5 && RocolaOsRadio.Recorta(-0.59, 0.6, 0.9) == -0.59);
            Si("el recorte suave: continuo en el codo y nunca pasa del techo", Math.Abs(RocolaOsRadio.Recorta(0.6001, 0.6, 0.9) - 0.6) < 1e-3 && RocolaOsRadio.Recorta(50.0, 0.6, 0.9) <= 0.9 && RocolaOsRadio.Recorta(-50.0, 0.6, 0.9) >= -0.9);
            { bool mono = true; double ant = 0; for (double u = 0.0; u < 5.0; u += 0.01) { double y = RocolaOsRadio.Recorta(u, 0.6, 0.9); if (y < ant - 1e-12) mono = false; ant = y; } Si("el recorte suave crece siempre (sin dobleces)", mono); }
            // las leyes
            Si("el control del nivel: en T no hace nada; bajo T sube (con tope); sobre T baja (con tope), por grado", RocolaOsRadio.Quiere(RocolaOsRadio.Grados[2], -24, -24) == 0.0
                && Math.Abs(RocolaOsRadio.Quiere(RocolaOsRadio.Grados[1], -36, -24) - 3.0) < 1e-9 && Math.Abs(RocolaOsRadio.Quiere(RocolaOsRadio.Grados[3], -50, -24) - 10.0) < 1e-9
                && Math.Abs(RocolaOsRadio.Quiere(RocolaOsRadio.Grados[3], -12, -24) + 4.0) < 1e-9 && Math.Abs(RocolaOsRadio.Quiere(RocolaOsRadio.Grados[1], -20, -24) + 1.2) < 1e-9);
            Si("el compresor: bajo su promedio mas el margen no hace nada; arriba baja por la razon, con tope", RocolaOsRadio.Comprime(RocolaOsRadio.Grados[2], -20, -20) == 0.0
                && Math.Abs(RocolaOsRadio.Comprime(RocolaOsRadio.Grados[2], -10, -20) - 7.5 * (1 - 1 / 1.8)) < 1e-9 && RocolaOsRadio.Comprime(RocolaOsRadio.Grados[3], 10, -20) == RocolaOsRadio.Grados[3].BajadaMax);

            double T = -24.0; double C = -1.0;
            for (int grado = 1; grado <= 3; grado++)
            {
                RocolaOsRadio.Grado g = RocolaOsRadio.Grados[grado];
                // 1) intro bajita: 10 s 12 dB bajo T y despues a T
                int n = 22 * Tasa; double[] r = Rosa(n, 1.0);
                double nivelUno = Nivel(r, 2 * Tasa, 12 * Tasa);      // para dejar el rosa a 'T' sin mas cuentas
                double aT = Math.Pow(10.0, (T - nivelUno) / 20.0);
                double[] x = new double[n];
                for (int i = 0; i < n; i++) x[i] = r[i] * aT * (i < 10 * Tasa ? Math.Pow(10.0, -12.0 / 20.0) : 1.0);
                RocolaOsRadio p = new RocolaOsRadio(new Origen(Dos(x)), grado, () => 1.0, T, C);
                double nivelAl8 = 0, nivelAl20 = 0;
                float[] y = Saca(p, 1024, k => { if (k == 8 * Tasa * 2 / 1024) nivelAl8 = p.NivelDb; if (k == 21 * Tasa * 2 / 1024) nivelAl20 = p.NivelDb; });
                double esperadoMax = Math.Min(g.Sube, g.Rho * 12.0);
                Info("grado " + g.Nombre + ": intro 12 dB bajo T: sube " + N(nivelAl8) + " dB en 8 s (maximo posible " + N(esperadoMax) + "); en T vuelve a " + N(nivelAl20) + " dB");
                Si("grado " + g.Nombre + ": una intro bajita sube de " + N(0.45 * esperadoMax, "0.0") + " a " + N(esperadoMax + 0.05, "0.0") + " dB en 8 s, sin pasar su tope", nivelAl8 >= 0.45 * esperadoMax && nivelAl8 <= esperadoMax + 0.05);
                Si("grado " + g.Nombre + ": a su nivel T vuelve a menos de 0,7 dB de ganancia", Math.Abs(nivelAl20) < 0.7);
                // 2) fuerte: T + 8 dB constante: baja hasta su tope
                double[] f = new double[n]; for (int i = 0; i < n; i++) f[i] = r[i] * aT * Math.Pow(10.0, 8.0 / 20.0);
                RocolaOsRadio pf = new RocolaOsRadio(new Origen(Dos(f)), grado, () => 1.0, T, C); Saca(pf, 4096);
                double esperadoBaja = -Math.Min(g.Baja, g.Rho * 8.0);
                Si("grado " + g.Nombre + ": 8 dB sobre T baja " + N(-esperadoBaja) + " dB como mucho (" + N(pf.NivelDb) + " al final)", pf.NivelDb <= 0.8 * esperadoBaja && pf.NivelDb >= esperadoBaja - 0.05);
                // 3) ruido estacionario a T: las bandas casi no comprimen y el nivel no se mueve
                double[] t0 = new double[n]; for (int i = 0; i < n; i++) t0[i] = r[i] * aT;
                RocolaOsRadio pe = new RocolaOsRadio(new Origen(Dos(t0)), grado, () => 1.0, T, C); float[] ye = Saca(pe, 4096);
                double mx = 0; for (int b = 0; b < 3; b++) mx = Math.Max(mx, -pe.BajadaBandaDb(b));
                Si("grado " + g.Nombre + ": un ruido parejo a T queda casi igual (nivel " + N(Math.Max(Math.Abs(pe.MaxNivelDb), Math.Abs(pe.MinNivelDb))) + " dB; bandas " + N(mx) + " dB)", Math.Max(Math.Abs(pe.MaxNivelDb), Math.Abs(pe.MinNivelDb)) < 1.2 && mx < 1.8);
            }
            // 4) los finales y los silencios: el nivel NO sube mientras la musica cae ni con el silencio
            {
                RocolaOsRadio.Grado g = RocolaOsRadio.Grados[3];
                int n = 24 * Tasa; double[] r = Rosa(n, 1.0); double nivelUno = Nivel(r, 2 * Tasa, 12 * Tasa), aT = Math.Pow(10.0, (T - nivelUno) / 20.0);
                double[] x = new double[n];
                for (int i = 0; i < n; i++)
                {
                    double t = (double)i / Tasa, db = t < 8 ? 0.0 : t < 16 ? -3.75 * (t - 8) : -60.0;   // 8 s a T, 8 s de fundido de 30 dB, y silencio
                    x[i] = r[i] * aT * Math.Pow(10.0, db / 20.0);
                }
                RocolaOsRadio p = new RocolaOsRadio(new Origen(Dos(x)), 3, () => 1.0, T, C);
                double max = double.NegativeInfinity, alSilencio = 0, alFinal = 0;
                Saca(p, 1024, k => { double t = k * 512.0 / Tasa; if (t >= 8 && t < 16) max = Math.Max(max, p.NivelDb); if (k == (int)(17.0 * Tasa / 512)) alSilencio = p.NivelDb; if (k == (int)(23.0 * Tasa / 512)) alFinal = p.NivelDb; });
                Info("final: durante el fundido el nivel sube como mucho " + N(max) + " dB; en el silencio queda en " + N(alSilencio) + " y a los 23 s en " + N(alFinal));
                Si("un fundido de salida no se levanta (menos de 1 dB) y el silencio no sube ni mueve la ganancia", max < 1.0 && Math.Abs(alFinal - alSilencio) < 0.05);
                _ = g;
            }
            // 5) el bombo solo baja los graves (los medios no se enteran)
            {
                int n = 20 * Tasa; double[] med = Banda(n, 1000, 0.7, 0.02), kick = new double[n];
                for (int i = 0; i < n; i++) { int pos = i % (Tasa / 2); if (pos < (int)(0.08 * Tasa)) kick[i] = 0.5 * Math.Sin(2 * Math.PI * 60.0 * pos / Tasa) * Math.Exp(-pos / (0.03 * Tasa)); }
                double[] x = new double[n]; for (int i = 0; i < n; i++) x[i] = med[i] + kick[i];
                double nv = Nivel(x, 2 * Tasa, 18 * Tasa);
                RocolaOsRadio p = new RocolaOsRadio(new Origen(Dos(x)), 3, () => 1.0, nv, C);
                double peorMed = 0, peorGraves = 0;
                Saca(p, 1024, k => { if (k * 512 > 6 * Tasa) { peorGraves = Math.Max(peorGraves, -p.BajadaBandaDb(0)); peorMed = Math.Max(peorMed, -p.BajadaBandaDb(1)); } });
                Info("un bombo cada 0,5 s con un tono de 1 kHz: los graves bajan hasta " + N(peorGraves) + " dB, los medios hasta " + N(peorMed) + " dB");
                Si("el bombo baja los graves (algo: mas de 0,2 dB) y NO los medios (menos de 0,3 dB)", peorGraves > 0.2 && peorMed < 0.3);
                // y un pasaje fuerte (+9 dB durante 0,5 s cada 3 s) en los medios si baja los medios, hasta el tope del grado
                double[] fu = new double[n]; for (int i = 0; i < n; i++) fu[i] = med[i] * ((i % (3 * Tasa)) < Tasa / 2 && i > 5 * Tasa ? 2.8 : 1.0);
                RocolaOsRadio pm = new RocolaOsRadio(new Origen(Dos(fu)), 3, () => 1.0, Nivel(fu, 2 * Tasa, 18 * Tasa), C); double peorM = 0;
                Saca(pm, 1024, k => { peorM = Math.Max(peorM, -pm.BajadaBandaDb(1)); });
                Info("un pasaje de +9 dB en los medios: bajan hasta " + N(peorM) + " dB (el tope del grado radio es " + N(RocolaOsRadio.Grados[3].BajadaMax) + ")");
                Si("un pasaje fuerte baja los medios de 1,5 dB al tope del grado", peorM > 1.5 && peorM <= RocolaOsRadio.Grados[3].BajadaMax + 1e-6);
            }
            // 6) no cambia el tono (la suma de las bandas es plana): un tono de cada octava sale al mismo nivel (+-0,4 dB), con el nivel en su sitio
            {
                foreach (double hz in new double[] { 80, 200, 400, 1000, 2500, 5000, 9000, 15000 })
                {
                    int n = 6 * Tasa; double[] x = new double[n]; for (int i = 0; i < n; i++) x[i] = 0.04 * Math.Sin(2 * Math.PI * hz * i / Tasa);
                    double nv = Nivel(x, 2 * Tasa, n);
                    RocolaOsRadio p = new RocolaOsRadio(new Origen(Dos(x)), 2, () => 1.0, nv, C); float[] y = Saca(p, 4096);
                    double d = 20.0 * Math.Log10(Eficaz(y, 3 * Tasa, n) / Eficaz(Array.ConvertAll(x, v => (float)v), 3 * Tasa, n));
                    if (!(Math.Abs(d) < 0.4)) Si("un tono de " + hz + " Hz sale a " + N(d) + " dB de lo que entro (menos de 0,4)", false);
                    else bien++;
                }
                Console.WriteLine("BIEN  un tono de cada octava (80 Hz a 15 kHz) sale al mismo nivel, menos de 0,4 dB (la suma de las bandas es plana)");
            }
            // 7) el techo: lo que sale (en el dominio final) nunca pasa de C - 0,3 dBTP, aunque suba la intro
            {
                int n = 16 * Tasa; double[] r = Rosa(n, 1.0); double G = 4.0;   // ganancia fija de +12 dB
                double nv = Nivel(r, 2 * Tasa, 12 * Tasa); double a = Math.Pow(10.0, (T - nv - 20.0 * Math.Log10(G)) / 20.0);
                double[] x = new double[n]; for (int i = 0; i < n; i++) { x[i] = r[i] * a; if (i % (Tasa / 2) == 7) x[i] *= 16.0; }   // picos sueltos
                RocolaOsRadio p = new RocolaOsRadio(new Origen(Dos(x)), 3, () => G, T, C); float[] y = Saca(p, 4096);
                double pico = 0, picoEnt = 0; for (int i = 0; i < n; i++) { pico = Math.Max(pico, Math.Abs(y[i] * G)); picoEnt = Math.Max(picoEnt, Math.Abs(x[i] * G)); }
                double techo = Math.Pow(10.0, (C - RocolaOsRadio.SepararCDb) / 20.0);
                Info("el techo: pico de entrada " + N(20 * Math.Log10(picoEnt)) + " dBFS, de salida " + N(20 * Math.Log10(pico)) + " dBFS (techo " + N(C - RocolaOsRadio.SepararCDb) + "); recortadas " + p.Recortadas);
                Si("con picos sueltos que pasan el techo, lo que sale nunca lo pasa", picoEnt > techo && pico <= techo * (1.0 + 1e-9) && p.Recortadas > 0);
            }
            // 8) estereo/mono, trozos raros y disco continuo
            {
                int n = 12 * Tasa; double[] r = Rosa(n, 0.03); float[] e = Dos(r);
                float[] a = Saca(new RocolaOsRadio(new Origen(e), 2, () => 1.0, -30, C), 4096), b = Saca(new RocolaOsRadio(new Origen(e), 2, () => 1.0, -30, C), 998);
                bool igual = a.Length == b.Length; for (int i = 0; igual && i < a.Length; i++) igual = a[i] == b[i];
                Si("leer a trozos de otro tamano da los mismos bytes", igual);
                int mitad = n / 2; double[] A = new double[mitad], B = new double[n - mitad]; Array.Copy(r, 0, A, 0, mitad); Array.Copy(r, mitad, B, 0, n - mitad);
                RocolaOsRadio pa = new RocolaOsRadio(new Origen(Dos(A)), 2, () => 1.0, -30, C); float[] sa = Saca(pa, 4096);
                RocolaOsRadio pb = new RocolaOsRadio(new Origen(Dos(B)), 2, () => 1.0, -30, C); pb.Sigue(pa); float[] sb = Saca(pb, 4096);
                double dif = 0; for (int i = 0; i < sb.Length; i++) dif = Math.Max(dif, Math.Abs(sb[i] - a[mitad + i]));
                Si("disco continuo: la segunda pista sigue como si fuera una sola (diferencia mayor " + N(dif, "0.0000000") + ")", dif < 1e-5);
            }
        }

        // ---------------------------------------------------------------- lo que cuestan
        private static void Cpu()
        {
            int seg = 30, n = seg * Tasa; double[] r = Rosa(n, 0.05); float[] e = Dos(r); float[] b = new float[4410];
            Func<Func<NAudio.Wave.ISampleProvider>, double> mide = f =>
            {
                double mejor = double.MaxValue;
                for (int v = 0; v < 3; v++) { NAudio.Wave.ISampleProvider t = f(); double a0 = RocolaOsBillar2Prueba.CpuMs(); while (t.Read(b, 0, b.Length) > 0) { } mejor = Math.Min(mejor, RocolaOsBillar2Prueba.CpuMs() - a0); }
                return mejor / seg;
            };
            double nada = mide(() => new Origen(e));
            double reactivo = mide(() => new RocolaOsReactivoEq(new Origen(e))) - nada;
            double volumen = mide(() => new RocolaOsCurvaVolumen(new Origen(e), 3.0)) - nada;
            RocolaOsTecnicasB.ForzarVolumenDb = -20;
            double volumenAct = mide(() => new RocolaOsCurvaVolumen(new Origen(e), 3.0)) - nada;
            RocolaOsTecnicasB.ForzarVolumenDb = null;
            double[] rad = new double[3];
            for (int g = 1; g <= 3; g++) { int gg = g; rad[g - 1] = mide(() => new RocolaOsRadio(new Origen(e), gg, () => 1.0, -30, -1)) - nada; }
            double todas = mide(() => new RocolaOsRadio(new RocolaOsCurvaVolumen(new RocolaOsReactivoEq(new Origen(e)), 3.0), 3, () => 1.0, -30, -1)) - nada;
            Info("cpu por segundo de musica (JIT, aqui; en el A4 ~3 veces): la 4 " + N(reactivo) + " ms; la 5 " + N(volumen) + " ms (con el volumen abajo " + N(volumenAct) + "); la 1 " + N(rad[0]) + " / " + N(rad[1]) + " / " + N(rad[2]) + " ms (suave/media/radio); las tres " + N(todas) + " ms");
            Si("cpu: la 4 cuesta menos de 3 ms por segundo de musica", reactivo < 3.0);
            Si("cpu: la 5 cuesta menos de 2 ms por segundo de musica", volumenAct < 2.0);
            Si("cpu: la 1 cuesta menos de 4 ms por segundo de musica", rad[2] < 4.0);
        }
    }

    public partial class Form1
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraTecnicasBPrueba() { RocolaOsOrdenes.Si("--prueba-tecnicas-b", RocolaOsTecnicasBPrueba.Corre); }
        // (las pruebas) pone lo que el modo noche publica del grave: la mezcla del corte y los dB del estante
        internal static void RocolaOsNochePon(float mezcla, float gravesDb) { GraveMono.NocheMezcla = mezcla; SalaLocal.GravesNocheDb = gravesDb; }
    }
}
