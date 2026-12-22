// LA ORDEN DE PRUEBA DE SON2 (la 59): los arreglos de las tecnicas 4 y 1 (cada uno encendido y apagado) y lo que se junta con «Sono mal».
//   ROCOLA_OS=1 ROCOLA_DATOS=CARPETA ROCOLA_RUN=CARPETA2 ROCOLA_PANTALLA=fuera:64x64 rocola-xp --prueba-son2
//   rocola-xp --prueba-son2 mide ENTRADA.f8 SALIDA ganancia eses estantes bajada   (mono en double a 44,1 kHz; deja SALIDA.f4, lo que sale por
//        cada pieza con su ganancia; .re, lo que baja la 4 cada 64 muestras; .nv, el nivel que pone la 1 cada 32x138). Para medir con canciones.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using NAudio.Wave;

namespace Rocola
{
    internal static class RocolaOsSon2Prueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-son2", Corre); }

        private const int Tasa = 44100;
        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }
        private static string N(double v, string f = "0.00") { return v.ToString(f, CultureInfo.InvariantCulture); }

        private sealed class Origen : ISampleProvider
        {
            private readonly float[] d; private int p; private readonly WaveFormat f = WaveFormat.CreateIeeeFloatWaveFormat(Tasa, 2);
            internal Origen(float[] datos) { d = datos; }
            public WaveFormat WaveFormat { get { return f; } }
            System.Func<float[], int, int, int> lp_; public int Read(Span<float> destino) { return Puente.Lee(lp_ ??= Read, destino); }
            public int Read(float[] b, int o, int c) { int n = Math.Min(c, d.Length - p); if (n <= 0) return 0; Array.Copy(d, p, b, o, n); p += n; return n; }
        }
        private static float[] Estereo(double[] m) { float[] e = new float[2 * m.Length]; for (int i = 0; i < m.Length; i++) e[2 * i] = e[2 * i + 1] = (float)m[i]; return e; }
        // pasa la senal por una pieza en trozos de 'cuadros'; 'cada' se llama tras cada trozo. Devuelve el canal izquierdo
        private static double[] Pasa(Func<ISampleProvider, ISampleProvider> arma, double[] m, int cuadros, Action<int> cada, out ISampleProvider pieza)
        {
            pieza = arma(new Origen(Estereo(m)));
            double[] sal = new double[m.Length]; float[] b = new float[2 * cuadros];
            int o = 0, n;
            while (o < m.Length && (n = pieza.Read(b, 0, b.Length)) > 0) { for (int i = 0; i < n / 2; i++) sal[o + i] = b[2 * i]; o += n / 2; if (cada != null) cada(o); }
            return sal;
        }

        private static int Corre(string[] a)
        {
            if (a.Length >= 7 && a[0] == "mide") return Mide(a);
            Si("Rocola OS encendido (hay que correr con ROCOLA_OS=1)", RocolaOs.Activo);
            Si("ROCOLA_DATOS puesto (carpeta de prueba, no la de verdad)", !Form1.CarpetaDatos.StartsWith("/rocola", StringComparison.Ordinal));
            if (mal > 0) return Cierra();
            Claves(); Eses(); Radio(); SinMemoria(); SonoMal(); Cuesta();
            return Cierra();
        }
        private static int Cierra() { Console.WriteLine(bien + " bien y " + mal + " mal"); return mal == 0 ? 0 : 1; }

        private static void Claves()
        {
            foreach (string k in new[] { RocolaOsTecnicasB.KReactivoEses, RocolaOsTecnicasB.KRadioEstantes, RocolaOsTecnicasB.KRadioBaja, RocolaOsSonoMal.Clave })
            {
                RocolaOsClave c = RocolaOs.ClaveDe(k);
                string de = k == RocolaOsTecnicasB.KRadioEstantes ? "0" : "1";
                Si("la clave " + k + " esta declarada y de fabrica en " + de, c != null && c.DeFabrica == de);
            }
        }

        // ------------------------------------------------------------------ la tecnica 4
        // cuerpo parejo (500 y 900 Hz) con un platillo suave a 3,2 kHz; cada segundo, 120 ms de «s»: el cuerpo se cae y queda el ruido agudo, flojito
        private static double[] ConEses()
        {
            Random r = new Random(7); double[] x = new double[Tasa * 20]; double ant = 0;
            for (int i = 0; i < x.Length; i++)
            {
                double t = (double)i / Tasa, ruido = r.NextDouble() * 2 - 1, agudo = ruido - ant; ant = ruido;
                bool s = t > 3 && t % 1.0 < 0.12;
                x[i] = s ? 0.012 * agudo + 0.01 * Math.Sin(2 * Math.PI * 3200 * t)
                         : 0.14 * Math.Sin(2 * Math.PI * 500 * t) + 0.10 * Math.Sin(2 * Math.PI * 900 * t) + 0.02 * Math.Sin(2 * Math.PI * 3200 * t) + 0.004 * agudo;
            }
            return x;
        }
        // una trompeta dura: cuerpo parejo y de golpe, 300 ms cada 2 s, mucha energia en 3,2 kHz
        private static double[] ConTrompeta()
        {
            double[] x = new double[Tasa * 20];
            for (int i = 0; i < x.Length; i++)
            {
                double t = (double)i / Tasa;
                bool dura = t > 3 && t % 2.0 < 0.3;
                x[i] = 0.12 * Math.Sin(2 * Math.PI * 600 * t) + 0.015 * Math.Sin(2 * Math.PI * 3200 * t) + (dura ? 0.16 * Math.Sin(2 * Math.PI * 3150 * t) : 0);
            }
            return x;
        }
        // lo mas que baja la campana de 3,2 kHz dentro de la ventana «dentro» (dB), y su media ahi
        private static void Baja4(double[] x, bool eses, Func<double, bool> dentro, out double media, out double mayor)
        {
            double s = 0, m = 0; int n = 0; ISampleProvider p = null; RocolaOsReactivoEq eq = null;
            Pasa(o => eq = new RocolaOsReactivoEq(o, eses), x, RocolaOsReactivoEq.Trozo, c =>
            {
                double t = (double)c / Tasa;
                if (t > 4 && dentro(t)) { double v = eq.BajaAhora3; s += v; n++; if (v > m) m = v; }
            }, out p);
            media = n > 0 ? s / n : 0; mayor = m;
        }
        private static void Eses()
        {
            double m0, x0, m1, x1;
            double[] s = ConEses();
            Baja4(s, false, t => t % 1.0 < 0.14, out m0, out x0); Baja4(s, true, t => t % 1.0 < 0.14, out m1, out x1);
            Si("tecnica 4, en las «s» (el cuerpo se cae): sin el arreglo baja " + N(m0) + " dB de media (mayor " + N(x0) + "), con el " + N(m1) + " (mayor " + N(x1) + ")", m0 > 1.0 && m1 < 0.3 * m0);
            double[] d = ConTrompeta();
            Baja4(d, false, t => t % 2.0 < 0.3, out m0, out x0); Baja4(d, true, t => t % 2.0 < 0.3, out m1, out x1);
            Si("tecnica 4, la trompeta dura baja igual: " + N(m0, "0.000") + " dB sin el arreglo y " + N(m1, "0.000") + " con el", m0 > 1.0 && Math.Abs(m0 - m1) < 0.05);
        }

        // ------------------------------------------------------------------ la tecnica 1
        private static RocolaOsRadio Arma1(ISampleProvider o, bool estantes, bool baja) { return new RocolaOsRadio(o, 2, () => 1.0, -24.0, -1.0, estantes, baja); }
        private static double[] Seno(double seg, double amp, double hz) { double[] x = new double[(int)(Tasa * seg)]; for (int i = 0; i < x.Length; i++) x[i] = amp * Math.Sin(2 * Math.PI * hz * i / Tasa); return x; }
        private static void Radio()
        {
            // un tono parejo en el nivel: ningun compresor actua, la ganancia esta en 0: con estantes es la identidad exacta
            double amp = Math.Pow(10.0, (-24.0 - 5.3) / 20.0) * Math.Sqrt(2.0);
            double[] x = Seno(8, amp, 1000);
            ISampleProvider p;
            double[] y = Pasa(o => Arma1(o, true, false), x, 512, null, out p);
            double dif = 0; for (int i = Tasa * 6; i < x.Length; i++) dif = Math.Max(dif, Math.Abs(y[i] - (float)x[i]) / amp);
            Si("tecnica 1 con estantes, tono parejo en el nivel: sale como entro (diferencia " + N(20 * Math.Log10(dif + 1e-12), "0") + " dB)", dif < 0.01);
            // intro bajita (-20 dB bajo el nivel) 12 s y entra la banda (6 dB sobre el nivel): cuanto tarda en quitar lo que puso de mas
            double[] z = new double[Tasa * 24];
            for (int i = 0; i < z.Length; i++)
            {
                double t = (double)i / Tasa;
                z[i] = (i < Tasa * 12 ? amp * 0.1 : amp * 2.0) * (0.7 * Math.Sin(2 * Math.PI * 440 * t) + 0.7 * Math.Sin(2 * Math.PI * 1200 * t));
            }
            double[] seg = new double[2]; double[] antes = new double[2];
            for (int v = 0; v < 2; v++)
            {
                RocolaOsRadio r = null; int k = v; double llega = 0, a0 = 0;
                Pasa(o => r = Arma1(o, false, k == 1), z, RocolaOsRadio.Trozo * 4, c =>
                {
                    double t = (double)c / Tasa;
                    if (t <= 12) a0 = r.NivelDb; else if (llega == 0 && r.NivelDb <= 0.5) llega = t - 12;
                }, out p);
                seg[v] = llega; antes[v] = a0;
            }
            Si("tecnica 1, entra la banda tras una intro bajita (ganancia " + N(antes[0]) + " dB): la ganancia vuelve a 0,5 dB en " + N(seg[0]) + " s sin el arreglo y " + N(seg[1]) + " s con el",
               antes[0] > 2 && seg[0] > 0 && seg[1] > 0 && seg[1] < 0.6 * seg[0]);
            // con la ganancia en cero o abajo, la bajada rapida no hace nada: bit a bit igual
            double[] w = new double[Tasa * 12];
            for (int i = 0; i < w.Length; i++) w[i] = (i < Tasa * 6 ? amp * 2.0 : amp * 5.0) * Math.Sin(2 * Math.PI * 700.0 * i / Tasa);
            double[] w0 = Pasa(o => Arma1(o, false, false), w, 512, null, out p), w1 = Pasa(o => Arma1(o, false, true), w, 512, null, out p);
            bool igual = true; for (int i = 0; i < w.Length; i++) igual &= BitConverter.DoubleToInt64Bits(w0[i]) == BitConverter.DoubleToInt64Bits(w1[i]);
            Si("tecnica 1 con la ganancia en 0 o abajo, la bajada rapida no cambia nada (bit a bit)", igual);
        }

        // ------------------------------------------------------------------ memoria y coste
        private static double[] Mezcla(int seg)
        {
            Random r = new Random(11); double[] x = new double[Tasa * seg];
            for (int i = 0; i < x.Length; i++)
            {
                double t = (double)i / Tasa, g = t % 7.0 < 2.0 ? 0.15 : 1.0;
                x[i] = g * (0.2 * Math.Sin(2 * Math.PI * 80 * t) * (t % 0.5 < 0.1 ? 1 : 0.1) + 0.1 * Math.Sin(2 * Math.PI * 600 * t) + 0.04 * Math.Sin(2 * Math.PI * 3200 * t) + 0.03 * (r.NextDouble() * 2 - 1));
            }
            return x;
        }
        private static void Cadena(bool arreglos, bool estantes, double[] m, out double msPorSeg, out long memoria)
        {
            ISampleProvider p = new RocolaOsRadio(new RocolaOsReactivoEq(new Origen(Estereo(m)), arreglos), 2, () => 1.0, -24.0, -1.0, estantes, arreglos);
            float[] b = new float[2048];
            for (int i = 0; i < 100; i++) p.Read(b, 0, b.Length);
            Stopwatch s = Stopwatch.StartNew(); long m0 = GC.GetAllocatedBytesForCurrentThread(); long cuadros = 0; int n;
            while ((n = p.Read(b, 0, b.Length)) > 0) cuadros += n / 2;
            s.Stop(); memoria = GC.GetAllocatedBytesForCurrentThread() - m0;
            msPorSeg = s.Elapsed.TotalMilliseconds / ((double)cuadros / Tasa);
        }
        private static void SinMemoria()
        {
            double[] m = Mezcla(30); double ms; long a0, a1, a2;
            Cadena(false, false, m, out ms, out a0); Cadena(true, false, m, out ms, out a1); Cadena(true, true, m, out ms, out a2);
            Si("las tecnicas 4 y 1 no piden memoria por bloque en marcha (como la 58 " + a0 + " bytes, de fabrica " + a1 + ", con estantes " + a2 + ")", a0 == 0 && a1 == 0 && a2 == 0);
        }
        private static void Cuesta()
        {
            double[] m = Mezcla(60); double[] mejor = { 1e9, 1e9, 1e9 }; double ms; long mem;
            for (int v = 0; v < 7; v++) for (int k = 0; k < 3; k++) { Cadena(k > 0, k == 2, m, out ms, out mem); mejor[k] = Math.Min(mejor[k], ms); }
            Console.WriteLine("      coste de las tecnicas 4 y 1 juntas, el mejor de 7, ms por segundo de musica: como la 58 " + N(mejor[0]) + ", de fabrica " + N(mejor[1]) + ", con estantes " + N(mejor[2]));
        }

        // ------------------------------------------------------------------ «Sono mal»
        private static void SonoMal()
        {
            SalidaNueva.AnilloReserva();
            RocolaOsSonoMal.Borra();
            long p0 = SalidaNueva.ProteccionMuestras;
            try
            {
                float[] bloque = new float[2048];
                for (int i = 0; i < 1024; i++) bloque[2 * i] = bloque[2 * i + 1] = (float)(0.5 * Math.Sin(2 * Math.PI * 441 * i / Tasa));
                for (int i = 0; i < 100; i++) SalidaNueva.AnilloLlena(bloque, 1024);
                RocolaOsSonoMal.Marca("«La primera» de Uno");
                for (int i = 0; i < 25; i++) RocolaOsSonoMal.Marca("«La segunda» de Dos");
                System.Threading.Interlocked.Add(ref RocolaOsRadio.RecortadasDeTodas, 4410);
                RocolaOsSonoMal.Ultimos u = RocolaOsSonoMal.Lee("«La segunda» de Dos");
                Si("«Sono mal»: en los ultimos 20 s solo cuenta lo de esos segundos (canciones: " + string.Join(", ", u.Canciones) + "; redondeadas " + u.Redondeadas + ")",
                   u.Canciones.Count == 1 && u.Redondeadas == 4410 && u.Protegidas == 0);
                DateTime ahora = new DateTime(2026, 12, 22, 21, 42, 0);
                RocolaOsAlgoPaso.Guarda(ahora, "Teléfono del Dueño", 2, "\"suena\":{}", "vivo", u, -3);
                string bas = "algo-paso-2026-12-22-214200-sono_mal";
                string sec = RocolaOsSonoMal.Seccion(Path.Combine(RocolaOsAlgoPaso.Dir, bas + ".txt"));
                Console.WriteLine("      " + sec.Replace("\n", "\n      "));
                Si("... dice la cancion, lo mas fuerte (-6.0 dB con la onda de 0,5), el volumen, el recorte, la proteccion y el consejo, sin veredicto",
                   sec.Contains("Canción: «La segunda» de Dos") && sec.Contains("-6.0 dB") && sec.Contains("-3 dB") && sec.Contains("redondeó picos") && sec.Contains("100 milésimas")
                   && sec.Contains("no actuó") && sec.EndsWith(RocolaOsSonoMal.Consejo, StringComparison.Ordinal));
                string lista = RocolaOsSonoMal.ListaJson();
                Si("la lista para el celular trae la grabacion y su texto", lista.Contains("\"f\":\"" + bas + ".wav\"") && lista.Contains("\"cuando\":\"22/12 21:42\"") && lista.Contains("La segunda"));
                Si("de fabrica (sono_mal_lista=0) la pagina no ensena las anteriores", !lista.Contains("\"todas\""));
                Si("la grabacion se puede pedir por su nombre; otros nombres no (ni subir de carpeta, ni el .txt)",
                   RocolaOsSonoMal.Ruta(bas + ".wav") != null && RocolaOsSonoMal.Ruta(bas + ".txt") == null && RocolaOsSonoMal.Ruta("../" + bas + ".wav") == null
                   && RocolaOsSonoMal.Ruta("algo-paso-../../x-sono_mal.wav") == null && RocolaOsSonoMal.Ruta(null) == null);
                Si("al encargado, 403: ni la lista ni la grabacion estan en lo que le toca", !RocolaOsTelSeguro.LeToca("GET", "api/sonomal") && !RocolaOsTelSeguro.LeToca("GET", "descarga/sonomal.wav"));
                Si("la grabacion entra con el pase de las descargas", RocolaOsTelSeguro.EsDePase("descarga/sonomal.wav"));
                string medias = Path.Combine(RocolaOsAlgoPaso.Dir, "algo-paso-2026-12-22-214230-sono_mal.wav");
                File.WriteAllBytes(medias, new byte[44]);
                Si("con el .wav y todavia sin el .txt (se esta guardando), la lista no la trae", !RocolaOsSonoMal.ListaJson().Contains("214230") && RocolaOsSonoMal.ListaJson().Contains(bas + ".wav"));
                File.Delete(medias);
                RocolaOsAlgoPaso.Guarda(ahora.AddMinutes(1), "Teléfono del Dueño", 2, "\"suena\":{}", "vivo");
                Si("sin los datos (clave en 0) el archivo queda como antes, sin la seccion", RocolaOsSonoMal.Seccion(Path.Combine(RocolaOsAlgoPaso.Dir, "algo-paso-2026-12-22-214300-sono_mal.txt")) == "");
            }
            finally { SalidaNueva.AnilloSuelta(); }
        }

        // ------------------------------------------------------------------ medir con canciones
        private static int Mide(string[] a)
        {
            double[] x = MemoryMarshal.Cast<byte, double>(File.ReadAllBytes(a[1])).ToArray();
            double g = double.Parse(a[3], CultureInfo.InvariantCulture);
            bool eses = a[4] == "1", estantes = a[5] == "1", baja = a[6] == "1";
            ISampleProvider p;
            List<float> re = new List<float>(), nv = new List<float>();
            RocolaOsReactivoEq r4 = null;
            double[] y4 = Pasa(o => r4 = new RocolaOsReactivoEq(o, eses), x, RocolaOsReactivoEq.Trozo, c => { re.Add((float)r4.BajaAhora3); re.Add((float)r4.BajaAhoraS); }, out p);
            RocolaOsRadio r1 = null; int k = 0;
            double[] y1 = Pasa(o => r1 = new RocolaOsRadio(o, 2, () => g, -24.0, -1.0, estantes, baja), x, RocolaOsRadio.Trozo, c => { if (k++ % 138 == 0) nv.Add((float)r1.NivelDb); }, out p);
            Escribe(a[2] + ".f4", y1, g); Escribe(a[2] + ".4.f4", y4, g);
            File.WriteAllBytes(a[2] + ".re", MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(re)).ToArray());
            File.WriteAllBytes(a[2] + ".nv", MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(nv)).ToArray());
            return 0;
        }
        private static void Escribe(string ruta, double[] x, double g)
        {
            float[] f = new float[x.Length]; for (int i = 0; i < x.Length; i++) f[i] = (float)(x[i] * g);
            File.WriteAllBytes(ruta, MemoryMarshal.AsBytes<float>(f).ToArray());
        }
    }
}
