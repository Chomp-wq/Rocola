// ROCOLA OS (la 55, encargo MR: la medida rapida al pedir y «Preparando canción…»): LAS PRUEBAS DE LA MEDIDA RAPIDA.
//   rocola-xp --prueba-medida-rapida perfil A|B MP3...     el procesador del hilo (CLOCK_THREAD_CPUTIME_ID, lo mejor de 3) de cada parte: decodificar,
//                                                           la cadena (con decodificar), el medidor solo, la medida rapida (una pasada) y la entera
//   ... error A|B MP3...                                    la medida rapida (como va a sonar la primera vez: sin ficha ni arreglos) contra la entera
//                                                           (la de la cola: sin ficha, con su primera pasada y la segunda si la pide) de cada cancion: la
//                                                           sonoridad, el pico real y la ganancia (T = -18, C = -1, sin EQ del dueno), el procesador y el reloj
//   ... hilos A|B MP3...                                    la rapida en un hilo y en dos (el medidor aparte, RocolaOsTuboMedida): lo medido IGUAL bit a bit
//                                                           (la huella de todo lo medido) y el reloj de cada una (lo mejor de 3, alternadas)
// Con ROCOLA_OS=1, ROCOLA_DATOS en una carpeta vacia (los ajustes de fabrica: el billar con su bajo virtual) y ROCOLA_PANTALLA=fuera:64x64.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using NAudio.Wave;

namespace Rocola
{
    public partial class Form1
    {
        private static class RocolaOsMedidaRapidaPrueba
        {
            [StructLayout(LayoutKind.Sequential)] private struct Ts { public long S; public long N; }
            [DllImport("libc", EntryPoint = "clock_gettime")] private static extern int Cg(int reloj, out Ts t);
            private static double Cpu() { Ts t; return Cg(3, out t) == 0 ? t.S * 1000.0 + t.N / 1e6 : 0.0; }   // (el procesador de ESTE hilo, ms)
            private static string N(double v, string f) { return v.ToString(f, CultureInfo.InvariantCulture); }

            internal static int Corre(string[] a)
            {
                if (a.Length >= 3 && a[0] == "perfil") { for (int i = 2; i < a.Length; i++) Perfil(a[i], a[1][0]); return 0; }
                if (a.Length >= 3 && a[0] == "error") { for (int i = 2; i < a.Length; i++) Error(a[i], a[1][0]); return 0; }
                if (a.Length >= 3 && a[0] == "hilos") { int mal = 0; for (int i = 2; i < a.Length; i++) mal += Hilos(a[i], a[1][0]); Console.WriteLine("HILOS " + (mal == 0 ? "TODO IGUAL" : mal + " DISTINTAS")); return mal == 0 ? 0 : 1; }
                Console.Error.WriteLine("uso: rocola-xp --prueba-medida-rapida perfil A|B MP3...");
                return 2;
            }

            private static double Lee(ISampleProvider x)
            {
                float[] b = new float[RocolaOsMideBloque]; double s = 0; int n;
                while ((n = x.Read(b, 0, b.Length)) > 0) s += b[0];
                return s;
            }
            private static void Perfil(string mp3, char cad)
            {
                double dec = double.MaxValue, cadena = double.MaxValue, med = double.MaxValue, rap = double.MaxValue, entera = double.MaxValue, seg = 0;
                for (int v = 0; v < 3; v++)
                {
                    double c0 = Cpu();
                    using (IAudioSource s = RocolaOsAbreParaMedir(mp3, null, null)) Lee(s);
                    dec = Math.Min(dec, Cpu() - c0);
                    c0 = Cpu();
                    float[] todo; int tasa;
                    using (IAudioSource s = RocolaOsAbreParaMedir(mp3, null, null))
                    {
                        RocolaOsReceta r = new RocolaOsReceta { Cadena = cad, Ruta = mp3, Tasa = s.WaveFormat.SampleRate, Midiendo = true };
                        ISampleProvider x = RocolaOsA441Pon(s, r, false);
                        x = RocolaOsNucleo(r, new RocolaOsPiezaEntrada(x, null, false), 0);
                        tasa = r.Tasa;
                        List<float[]> partes = new List<float[]>(); int n, total = 0;
                        while (true) { float[] b = new float[RocolaOsMideBloque]; n = x.Read(b, 0, b.Length); if (n <= 0) break; if (n < b.Length) Array.Resize(ref b, n); partes.Add(b); total += n; }
                        cadena = Math.Min(cadena, Cpu() - c0);
                        todo = new float[total]; int o = 0;
                        foreach (float[] p in partes) { Array.Copy(p, 0, todo, o, p.Length); o += p.Length; }
                    }
                    c0 = Cpu();
                    RocolaOsMedidor m = new RocolaOsMedidor(tasa);
                    for (int o = 0; o < todo.Length; o += RocolaOsMideBloque) m.Procesa(todo, o, Math.Min(RocolaOsMideBloque, todo.Length - o));
                    RocolaOsMedidaNueva mm = new RocolaOsMedidaNueva(); m.Cierra(mm);
                    med = Math.Min(med, Cpu() - c0);
                    c0 = Cpu();
                    RocolaOsMedidaNueva q = RocolaOsUnaPasada(mp3, cad, 0, null, false, null, null, null);
                    rap = Math.Min(rap, Cpu() - c0);
                    c0 = Cpu();
                    RocolaOsFicha f; RocolaOsMedidaNueva e = RocolaOsMideCancion(mp3, cad, 0, null, null, out f);
                    entera = Math.Min(entera, Cpu() - c0);
                    seg = e != null ? e.Segundos : q != null ? q.Segundos : 0;
                }
                double sg = Math.Max(1e-3, seg);
                Console.WriteLine("PERFIL" + cad + " " + Path.GetFileName(mp3) + " seg=" + N(sg, "0.0") + " dec=" + N(dec / sg, "0.00") + " cadena=" + N(cadena / sg, "0.00")
                    + " medidor=" + N(med / sg, "0.00") + " rapida=" + N(rap / sg, "0.00") + " entera=" + N(entera / sg, "0.00") + " (ms por s de musica)");
            }

            // la rapida (tal como sonaria la primera vez) contra la entera
            internal static RocolaOsMedidaRapida.Parametros ParametrosSinNada(string mp3)
            {
                RocolaOsMedidaRapida.Parametros p = new RocolaOsMedidaRapida.Parametros();
                p.Mp3 = RocolaOsArreglosDe(mp3); p.Ficha = RocolaOsFichas.Valida(mp3);
                p.Firma = RocolaOsMedidaRapida.FirmaDe(0, -1, false, 0f, 0f, p.Mp3, p.Ficha);
                return p;
            }
            // la huella de todo lo medido (cada numero por sus bits)
            internal static string Huella(RocolaOsMedidaNueva m)
            {
                using (System.Security.Cryptography.IncrementalHash h = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256))
                {
                    void D(double v) { h.AppendData(BitConverter.GetBytes(BitConverter.DoubleToInt64Bits(v))); }
                    D(m.Segundos); D(m.Lufs); D(m.TpDb); D(m.PicoDb); D(m.Lra); D(m.CorteHz); D(m.InicioUtil); D(m.FinUtil);
                    if (m.Tercios != null) foreach (float f in m.Tercios) D(f);
                    if (m.PicosEq != null) foreach (float f in m.PicosEq) D(f);
                    return Convert.ToHexString(h.GetHashAndReset()).ToLowerInvariant().Substring(0, 16);
                }
            }
            private static int Hilos(string mp3, char cad)
            {
                RocolaOsMedidaRapida.Parametros par = ParametrosSinNada(mp3);
                string h1 = null, h2 = null, porque; double seg, r1 = double.MaxValue, r2 = double.MaxValue;
                for (int v = 0; v < 3; v++)
                {
                    long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    RocolaOsMedidaNueva a = RocolaOsMideRapida(mp3, cad, par, null, double.MaxValue, false, out porque, out seg);
                    r1 = Math.Min(r1, RocolaOs.Ms(t0));
                    t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    RocolaOsMedidaNueva b = RocolaOsMideRapida(mp3, cad, par, null, double.MaxValue, true, out porque, out seg);
                    r2 = Math.Min(r2, RocolaOs.Ms(t0));
                    if (a == null || b == null) { Console.WriteLine("HILOS " + Path.GetFileName(mp3) + " nula"); return 1; }
                    h1 = Huella(a); h2 = Huella(b);
                    if (h1 != h2) break;
                }
                // y cancelada a media cancion (la tercera vez que se pregunta): en dos hilos sale sin medida y sin quedarse esperando al medidor
                int veces = 0; long tc = System.Diagnostics.Stopwatch.GetTimestamp();
                RocolaOsMedidaNueva c = RocolaOsMideRapida(mp3, cad, par, delegate { return ++veces >= 3; }, double.MaxValue, true, out porque, out seg);
                double rc = RocolaOs.Ms(tc);
                bool cancelo = c == null && porque == "cancelada" && veces == 3;
                Console.WriteLine("HILOS" + cad + " " + Path.GetFileName(mp3) + " uno=" + h1 + " dos=" + h2 + (h1 == h2 ? " IGUAL" : " DISTINTA") + " reloj_uno=" + N(r1, "0") + " reloj_dos=" + N(r2, "0") + " (ms)"
                    + " cancelada=" + (cancelo ? "si" : "NO") + " en " + N(rc, "0") + " ms");
                return h1 == h2 && cancelo ? 0 : 1;
            }
            private static double G(double l, double tp) { return Math.Max(-40.0, Math.Min(20.0, Math.Min(-18.0 - l, -1.0 - tp))); }
            private static void Error(string mp3, char cad)
            {
                RocolaOsMedidaRapida.Parametros par = ParametrosSinNada(mp3);
                long r0 = System.Diagnostics.Stopwatch.GetTimestamp(); double c0 = Cpu();
                string porque; double seg;
                RocolaOsMedidaNueva q = RocolaOsMideRapida(mp3, cad, par, null, double.MaxValue, out porque, out seg);
                double cq = Cpu() - c0, wq = RocolaOs.Ms(r0);
                r0 = System.Diagnostics.Stopwatch.GetTimestamp(); c0 = Cpu();
                RocolaOsFicha f; RocolaOsMedidaNueva e = RocolaOsMideCancion(mp3, cad, 0, null, null, out f);
                double ce = Cpu() - c0, we = RocolaOs.Ms(r0);
                if (q == null || e == null) { Console.WriteLine("ERROR" + cad + " " + Path.GetFileName(mp3) + " nula rapida=" + (q == null ? porque : "si") + " entera=" + (e == null ? "null" : "si")); return; }
                double gq = G(q.Lufs, q.TpDb), ge = G(e.Lufs, e.TpDb);
                string arr = (f != null && f.TapaAlgo ? "tapa" : "") + (f != null && f.Arreglos().Algo ? "+arreglos" : "") + (e.CanalMudo >= 0 || e.Invertido || e.ContinuaL != 0f || e.ContinuaR != 0f ? "+xp" : "") + (e.ZumbidoHz > 0 ? "+zumbido" : "");
                Console.WriteLine("ERROR" + cad + " " + Path.GetFileName(mp3) + " seg=" + N(q.Segundos, "0.0")
                    + " lq=" + N(q.Lufs, "0.000") + " le=" + N(e.Lufs, "0.000") + " tpq=" + N(q.TpDb, "0.000") + " tpe=" + N(e.TpDb, "0.000")
                    + " dl=" + N(q.Lufs - e.Lufs, "0.000") + " dtp=" + N(q.TpDb - e.TpDb, "0.000") + " gq=" + N(gq, "0.000") + " ge=" + N(ge, "0.000") + " dg=" + N(gq - ge, "0.000")
                    + " tp_sale_q=" + N(q.TpDb + gq, "0.000") + " tp_entera_con_gq=" + N(e.TpDb + gq, "0.000")
                    + " cpu_q=" + N(cq, "0") + " cpu_e=" + N(ce, "0") + " reloj_q=" + N(wq, "0") + " reloj_e=" + N(we, "0") + " arreglos=" + (arr.Length > 0 ? arr : "-"));
            }
        }

#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraMedidaRapidaPrueba() { RocolaOsOrdenes.ConHilos("--prueba-medida-rapida", RocolaOsMedidaRapidaPrueba.Corre); }
    }
}
