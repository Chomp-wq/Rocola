// LA ORDEN DE PRUEBA DE LAS MEJORAS DEL 28-11-2026 DE LA CADENA NUEVA (P3, P6, P9; Pruebas/RocolaOs/cadena-nueva/prueba.sh; CADENA_NUEVA_A.md):
// `rocola-xp --prueba-mejoras-cadena ...` corre aqui y acaba el programa. Cada renglon empieza por su parte en mayusculas con «clave=valor».
//   a441 WAV22 WAV48 MP3      P6: la conversion a 44,1 kHz al entrar (un tono de 9 kHz a 22,05 kHz frente a la interpolacion lineal, lo que deja
//                             de un tono de 23 kHz a 48 kHz, el largo, el disco continuo partido en dos y la medida de un MP3 de 22,05 kHz)
//   nochepareja WAV...        P9: lo que baja de noche cada cancion (8 dB de graves y el corte de 80 Hz entero), con y sin la compensacion, y de dia
//   copias RUTA|TITULO|ARTISTA...  P3: los nombres, la medida, la forma y el veredicto de cada pareja con la primera
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using NAudio.Wave;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraMejorasPrueba() { RocolaOsOrdenes.Si("--prueba-mejoras-cadena", RocolaOsMejorasPrueba.Corre); }

        private static class RocolaOsMejorasPrueba
        {
            private static string N(double v, string f = "0.000") { return double.IsNaN(v) ? "nan" : double.IsNegativeInfinity(v) ? "-inf" : v.ToString(f, CultureInfo.InvariantCulture); }
            internal static int Corre(string[] a)
            {
                try
                {
                    if (a.Length == 4 && a[0] == "a441") return A441(a[1], a[2], a[3]);
                    if (a.Length >= 2 && a[0] == "nochepareja") { string[] w = new string[a.Length - 1]; Array.Copy(a, 1, w, 0, w.Length); return NochePareja(w); }
                    if (a.Length >= 3 && a[0] == "copias") { string[] w = new string[a.Length - 1]; Array.Copy(a, 1, w, 0, w.Length); return Copias(w); }
                }
                catch (Exception ex) { Console.WriteLine("ERROR " + ex.GetType().Name + ": " + ex.Message + "\n" + ex.StackTrace); return 1; }
                Console.Error.WriteLine("uso: rocola-xp --prueba-mejoras-cadena a441 WAV22 WAV48 MP3 | nochepareja WAV... | copias RUTA|TITULO|ARTISTA...");
                return 2;
            }

            private sealed class DeArreglo : ISampleProvider
            {
                private readonly float[] d; private int p; private readonly WaveFormat f;
                internal DeArreglo(float[] datos, int tasa) { d = datos; f = WaveFormat.CreateIeeeFloatWaveFormat(tasa, 2); }
                public WaveFormat WaveFormat { get { return f; } }
                System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // (30-11-2026, rendimiento) el delegado guardado en un campo: sin reservar uno por lectura
                public int Read(float[] b, int o, int c) { int n = Math.Min(c, d.Length - p); if (n <= 0) return 0; Array.Copy(d, p, b, o, n); p += n; return n; }
            }
            private static float[] LeeTodo(ISampleProvider s)
            {
                List<float> l = new List<float>(1 << 20); float[] b = new float[8192]; int n;
                while ((n = s.Read(b, 0, b.Length)) > 0) for (int i = 0; i < n; i++) l.Add(b[i]);
                return l.ToArray();
            }
            private static float[] LeeWav(string ruta, out int tasa)
            {
                using (WaveFileReader w = new WaveFileReader(ruta))
                {
                    tasa = w.WaveFormat.SampleRate;
                    float[] x = LeeTodo(new NAudio.Wave.SampleProviders.SampleChannel(w, false));
                    if (w.WaveFormat.Channels == 1) { float[] y = new float[x.Length * 2]; for (int i = 0; i < x.Length; i++) { y[2 * i] = x[i]; y[2 * i + 1] = x[i]; } return y; }
                    return x;
                }
            }
            // la amplitud de un tono (canal izquierdo), del 20 al 80 % (Goertzel con ventana de Hann)
            private static double Tono(float[] x, int tasa, double hz)
            {
                int n = x.Length / 2, a = n / 5, b = n * 4 / 5, m = b - a;
                double w = 2 * Math.PI * hz / tasa, c = 2 * Math.Cos(w), s1 = 0, s2 = 0, sw = 0;
                for (int i = 0; i < m; i++) { double h = 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / (m - 1)); sw += h; double s = x[2 * (a + i)] * h + c * s1 - s2; s2 = s1; s1 = s; }
                double re = s1 - s2 * Math.Cos(w), im = s2 * Math.Sin(w);
                return 2 * Math.Sqrt(re * re + im * im) / sw;
            }
            private static double Db(double v) { return v > 1e-15 ? 20 * Math.Log10(v) : -300; }
            private static float[] Lineal(float[] x, int de, int a)
            {
                int n = x.Length / 2; long m = (long)Math.Ceiling(n * (double)a / de); float[] y = new float[2 * m];
                for (long k = 0; k < m; k++) { double t = k * (double)de / a; int i = (int)t; double f = t - i; for (int c = 0; c < 2; c++) { double v0 = x[2 * Math.Min(i, n - 1) + c], v1 = x[2 * Math.Min(i + 1, n - 1) + c]; y[2 * k + c] = (float)(v0 + (v1 - v0) * f); } }
                return y;
            }

            // ---------------- P6
            private static int A441(string w22, string w48, string mp3)
            {
                int t22, t48;
                float[] x22 = LeeWav(w22, out t22), x48 = LeeWav(w48, out t48);
                RocolaOsReceta r = new RocolaOsReceta { Tasa = t22 };
                float[] y = LeeTodo(RocolaOsA441Pon(new DeArreglo(x22, t22), r, false));
                float[] yl = Lineal(x22, t22, 44100);
                double ent9 = Tono(x22, t22, 9000), sale9 = Tono(y, 44100, 9000), lin9 = Tono(yl, 44100, 9000), imagen = Tono(y, 44100, t22 - 9000), imagenLin = Tono(yl, 44100, t22 - 9000);
                long esperado = (long)Math.Ceiling(x22.Length / 2 * 44100.0 / t22);
                Console.WriteLine("A441 tono22 tasa_entra=" + t22 + " tasa_cadena=" + RocolaOsTasaDe(WaveFormat.CreateIeeeFloatWaveFormat(t22, 2)) + " receta_tasa=" + r.Tasa + " piezas=" + r.Piezas.Count
                    + " cuadros=" + (y.Length / 2) + " esperados=" + esperado + " tono9k_db=" + N(Db(sale9) - Db(ent9), "0.000") + " lineal9k_db=" + N(Db(lin9) - Db(ent9), "0.00")
                    + " imagen_db=" + N(Db(imagen) - Db(ent9), "0.0") + " imagen_lineal_db=" + N(Db(imagenLin) - Db(ent9), "0.0"));
                RocolaOsReceta r48 = new RocolaOsReceta { Tasa = t48 };
                float[] z = LeeTodo(RocolaOsA441Pon(new DeArreglo(x48, t48), r48, false));
                double ent1 = Tono(x48, t48, 1000), sale1 = Tono(z, 44100, 1000), ent23 = Tono(x48, t48, 23000), alias = Tono(z, 44100, 44100 - 23000);
                Console.WriteLine("A441 tono48 tasa_entra=" + t48 + " receta_tasa=" + r48.Tasa + " tono1k_db=" + N(Db(sale1) - Db(ent1), "0.000") + " alias23k_db=" + N(Db(alias) - Db(ent23), "0.0"));
                // una de 44,1 kHz: sin pieza (tal cual)
                RocolaOsReceta r44 = new RocolaOsReceta { Tasa = 44100 };
                ISampleProvider s44 = new DeArreglo(new float[2000], 44100);
                Console.WriteLine("A441 tal44 sin_pieza=" + (ReferenceEquals(RocolaOsA441Pon(s44, r44, false), s44) && r44.Piezas.Count == 0 ? 1 : 0));
                // EL DISCO CONTINUO: partida en dos (en un cuadro impar), la segunda sigue a la primera; frente a una sola conversion
                int n = x22.Length / 2, corte = n / 2 + 1;
                float[] p1 = new float[2 * corte], p2 = new float[2 * (n - corte)];
                Array.Copy(x22, 0, p1, 0, p1.Length); Array.Copy(x22, p1.Length, p2, 0, p2.Length);
                RocolaOsA441 c1 = new RocolaOsA441(new DeArreglo(p1, t22), null), c2 = new RocolaOsA441(new DeArreglo(p2, t22), null);
                c2.Sigue(c1);
                float[] u1 = LeeTodo(c1), u2 = LeeTodo(c2);
                double mx = 0;
                for (int i = 0; i < y.Length; i++) { double v = i < u1.Length ? u1[i] : (i - u1.Length < u2.Length ? u2[i - u1.Length] : 0); mx = Math.Max(mx, Math.Abs(v - y[i])); }
                RocolaOsA441 d1 = new RocolaOsA441(new DeArreglo(p1, t22), null), d2 = new RocolaOsA441(new DeArreglo(p2, t22), null);
                float[] v1 = LeeTodo(d1), v2 = LeeTodo(d2);
                double mxSin = 0;
                for (int i = 0; i < y.Length; i++) { double v = i < v1.Length ? v1[i] : (i - v1.Length < v2.Length ? v2[i - v1.Length] : 0); mxSin = Math.Max(mxSin, Math.Abs(v - y[i])); }
                Console.WriteLine("A441 disco cuadros=" + ((u1.Length + u2.Length) / 2) + " una_sola=" + (y.Length / 2) + " err_db=" + N(Db(mx), "0.0") + " err_sin_seguir_db=" + N(Db(mxSin), "0.0"));
                // LA MEDIDA a 44,1 kHz
                RocolaOsMedidaNueva m = RocolaOsUnaPasada(mp3, 'A', 0, null, true, null);
                Console.WriteLine("A441 medida archivo=" + Path.GetFileName(mp3) + " tasa_medida=" + (m != null ? m.Tasa : 0) + " segundos=" + (m != null ? N(m.Segundos, "0.00") : "-"));
                return 0;
            }

            // ---------------- P9
            private static int NochePareja(string[] wavs)
            {
                int tasa = 44100;
                List<RocolaOsMedidaNueva> ms = new List<RocolaOsMedidaNueva>();
                foreach (string w in wavs) { RocolaOsMedidaNueva m = RocolaOsMideCancion(w, 'A', 0, null, null); if (m == null) { Console.WriteLine("ERROR sin medida " + w); return 1; } ms.Add(m); }
                // la tipica: la mediana de cada tercio (como RocolaOsPicosEq.Tipico)
                float[] tip = new float[RocolaOsMedidaNueva.Bandas];
                for (int b = 0; b < tip.Length; b++) { List<double> v = new List<double>(); foreach (RocolaOsMedidaNueva m in ms) v.Add(m.Tercios[b]); tip[b] = (float)RocolaOsMediana(v); }
                List<double> sin = new List<double>(), con = new List<double>();
                bool diaIgual = true, rampaBien = true;
                for (int k = 0; k < wavs.Length; k++)
                {
                    RocolaOsNochePareja p = RocolaOsNochePareja.Para(ms[k].Tercios, tip, tasa, f => RocolaOsBillar2Curva.PasoAlto(f, 80.0));
                    float[] dia0 = Pasa(wavs[k], null, 0f, 0f), dia1 = Pasa(wavs[k], p, 0f, 0f);
                    for (int i = 0; i < dia0.Length && i < dia1.Length; i++) if (dia0[i] != dia1[i]) { diaIgual = false; break; }
                    if (dia0.Length != dia1.Length) diaIgual = false;
                    double lDia = Lufs(dia0), lSin = Lufs(Pasa(wavs[k], null, 8f, 1f)) - NocheDb80, lCon = Lufs(Pasa(wavs[k], p, 8f, 1f)) - NocheDb80;   // (sin los -3,22 dB del volumen de la noche, iguales para todas)
                    double medio = p.En(4.0, MezclaDeCorte(0.5f)), entero = p.En(8.0, 1.0);
                    if (Math.Abs(entero) > 1e-6 && !(Math.Abs(medio) < Math.Abs(entero) + 1e-6 && Math.Sign(medio) == Math.Sign(entero))) rampaBien = false;
                    sin.Add(lSin - lDia); con.Add(lCon - lDia);
                    Console.WriteLine("NOCHEPAREJA archivo=" + Path.GetFileName(wavs[k]) + " dia_lufs=" + N(lDia, "0.00") + " baja_sin=" + N(lSin - lDia, "0.00") + " baja_con=" + N(lCon - lDia, "0.00")
                        + " comp8_db=" + N(entero, "0.00") + " comp_media_noche_db=" + N(medio, "0.00") + " dl_cancion=" + N(p.DlCancion8, "0.00") + " dl_tipica=" + N(p.DlTipica8, "0.00"));
                }
                double dSin = Max(sin) - Min(sin), dCon = Max(con) - Min(con);
                Console.WriteLine("NOCHEPAREJA resumen dif_sin=" + N(dSin, "0.00") + " dif_con=" + N(dCon, "0.00") + " dia_igual=" + (diaIgual ? 1 : 0) + " rampa=" + (rampaBien ? 1 : 0));
                SalaLocal.GravesNocheDb = 0f; GraveMono.NocheMezcla = 0f;
                return 0;
            }
            private static readonly double NocheDb80 = 20.0 * Math.Log10(0.6903);
            private static double Max(List<double> v) { double m = double.MinValue; foreach (double x in v) m = Math.Max(m, x); return m; }
            private static double Min(List<double> v) { double m = double.MaxValue; foreach (double x in v) m = Math.Min(m, x); return m; }
            // la cancion por la cadena A (sin la rocola: ganancia 0 dB) con la noche publicada (graves, mezcla del corte); la noche pareja si se da
            private static float[] Pasa(string wav, RocolaOsNochePareja p, float graves, float mezcla)
            {
                SalaLocal.GravesNocheDb = graves; GraveMono.NocheMezcla = mezcla; RocolaOsPublicaNoche(graves > 0f || mezcla > 0f ? 0.6903f : 1f);   // (de noche, el volumen al 80 %: -3,22 dB)
                IAudioSource s = RocolaOsAbreParaMedir(wav);
                try
                {
                    RocolaOsReceta r = new RocolaOsReceta { Tasa = s.WaveFormat.SampleRate };
                    ISampleProvider x = RocolaOsNucleo(r, new RocolaOsPiezaEntrada(s, null, false), 0);
                    RocolaOsGananciaPieza g = new RocolaOsGananciaPieza(x, null, 0.0) { ConNoche = true, Pareja = p };
                    x = GraveMono.DeNoche(g, 80f);
                    x = new SalaLocal(x, null, 0.26f, false, false, 0, 0, 0);
                    return LeeTodo(x);
                }
                finally { s.Dispose(); }
            }
            private static double Lufs(float[] x) { RocolaOsMedidor m = new RocolaOsMedidor(44100); m.Procesa(x, 0, x.Length); RocolaOsMedidaNueva r = new RocolaOsMedidaNueva(); m.Cierra(r); return r.Lufs; }

            // ---------------- P3
            private static int Copias(string[] args)
            {
                List<RocolaOsCopias.Rec> rs = new List<RocolaOsCopias.Rec>(); List<RocolaOsMedidaNueva> ms = new List<RocolaOsMedidaNueva>(); List<RocolaOsCopiaFicha> fs = new List<RocolaOsCopiaFicha>();
                foreach (string a in args)
                {
                    string[] c = a.Split('|');
                    long lg, cr, es; RocolaOsMedidaTabla.Sello(c[0], out lg, out cr, out es);
                    RocolaOsCopias.Rec r = RocolaOsCopias.Lee(new RocolaOsCopias.Pista { Ruta = c[0], Titulo = c.Length > 1 ? c[1] : "", Artista = c.Length > 2 ? c[2] : "" }, lg, cr, es);
                    long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    r.Forma = RocolaOsFormaDe(c[0], null);
                    double msForma = RocolaOs.Ms(t0);
                    RocolaOsMedidaNueva m = RocolaOsMideCancion(c[0], 'A', 0, null, null);
                    RocolaOsCopiaFicha f = RocolaOsCopias.FichaDe(r, m);
                    rs.Add(r); ms.Add(m); fs.Add(f);
                    Console.WriteLine("COPIAS archivo=" + Path.GetFileName(c[0]) + " clave=" + (r.Clave ?? "-").Replace(' ', '_') + " isrc=" + r.Isrc + " hz=" + r.Hz + " kbps=" + r.Kbps
                        + " forma=" + (r.Forma != null ? r.Forma.Length : -1) + " forma_ms=" + N(msForma, "0") + " corte=" + N(f.CorteHz, "0") + " segundos=" + (m != null ? N(m.Segundos, "0.00") : "-"));
                }
                for (int i = 0; i < rs.Count; i++)
                    for (int j = i + 1; j < rs.Count; j++)
                    {
                        bool mismoNombre = rs[i].Clave != null && rs[i].Clave == rs[j].Clave || (rs[i].Isrc != "-" && rs[i].Isrc == rs[j].Isrc);
                        RocolaOsCopias.Par p = RocolaOsCopias.Compara(rs[i], ms[i], fs[i], rs[j], ms[j], fs[j]);
                        Console.WriteLine("COPIAS par=" + Path.GetFileNameWithoutExtension(rs[i].Ruta) + "-" + Path.GetFileNameWithoutExtension(rs[j].Ruta) + " mismo_nombre=" + (mismoNombre ? 1 : 0)
                            + " estado=" + p.Estado + " mejor=" + p.Mejor + " r=" + N(p.R, "0.000") + " espectro_db=" + N(p.EspectroDb, "0.00") + " dif_seg=" + N(p.DifSeg, "0.00") + " por=" + p.Por.Replace(' ', '_'));
                    }
                return 0;
            }
        }
    }
}
