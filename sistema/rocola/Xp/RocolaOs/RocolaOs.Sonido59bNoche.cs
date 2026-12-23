// LA MEDIDA DE NOCHE DE LA TECNICA 25 (la 59, A4): `rocola-xp --prueba-sonido59b CARPETA_MP3` (con ROCOLA_OS=1 y ROCOLA_DATOS). Cada cancion pasa por la cadena B de
// verdad con la noche puesta (80 % y 70 %, la cuna, la tecnica 1 media y la 4 como en el bar) y se compara el grave que sale (bandas de 45-56 y 141-178 Hz) con la 25
// como va (entera), con la 25 solo bajando en 50 y 158 Hz, y sin ella. No escribe nada de la rocola fuera de ROCOLA_DATOS (mide y anota tonos ahi).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using NAudio.Wave;

namespace Rocola
{
    public partial class Form1
    {
        private static class RocolaOsNocheGraveMedida
        {
            private static readonly double[][] Bandas = { new double[] { 44.7, 56.2 }, new double[] { 141.0, 178.0 } };
            private static string N(double v) { return v.ToString("0.00", CultureInfo.InvariantCulture); }

            internal static void Corre(string dir)
            {
                RocolaOsTecnicas.ForzarTono = true;
                RocolaOsTecnicasB.ForzarRadio = 2; RocolaOsTecnicasB.ForzarReactivo = true; RocolaOsTecnicasB.ForzarVolumen = false;
                RocolaOs.PonAjuste(RocolaOsNocheForma.KForma, "1");
                string cfg = Path.Combine(CarpetaDatos, "rocola_config.txt");
                if (File.Exists(cfg))
                    foreach (string l in File.ReadAllLines(cfg)) { string s = l.Trim(); if (s.StartsWith("eq_dueno_billar=", StringComparison.Ordinal)) EqDuenoLee(s.Substring(16), eqDuenoBillar); }
                int[] eq = (int[])eqDuenoBillar.Clone();
                string[] f = File.Exists(dir) ? File.ReadAllLines(dir) : Directory.GetFiles(dir, "*.mp3");
                var medidas = new List<(string ruta, RocolaOsMedidaNueva m, RocolaOsFicha fi)>();
                foreach (string ruta in f)
                {
                    if (!File.Exists(ruta)) continue;
                    RocolaOsFicha fi; RocolaOsMedidaNueva m = RocolaOsMideCancion(ruta, 'B', 0, null, null, out fi);
                    if (m != null && !m.Muda) { if (fi != null) RocolaOsFichas.PonEnMemoria(fi); medidas.Add((ruta, m, RocolaOsFichas.Valida(ruta) ?? fi)); }
                }
                Console.WriteLine("canciones medidas: " + medidas.Count + ", con tono: " + RocolaOsTonoTabla.Cuantas + ", ecualizador " + EqDuenoTexto(eqDuenoBillar));
                foreach (int pct in new[] { 80, 70 })
                {
                    nochePct = pct; nocheCorte = 80; nocheGraves = 8;
                    float lin = NocheLin();
                    GraveMono.NocheMezcla = MezclaDeCorte(1f); SalaLocal.GravesNocheDb = 8f; RocolaOsPublicaNoche(lin);
                    var suben = new List<double>[2] { new List<double>(), new List<double>() };
                    var arregladas = new List<double>[2] { new List<double>(), new List<double>() };
                    var vsHoy = new List<double>[2] { new List<double>(), new List<double>() };
                    int conTono = 0, conSube = 0;
                    foreach (var (ruta, m, fi) in medidas)
                    {
                        float[] pedido = RocolaOsTonoPedidoNuevo(ruta);
                        if (pedido == null) continue;
                        conTono++;
                        if (pedido[0] <= 0f && pedido[1] <= 0f) continue;
                        conSube++;
                        float[] solo = (float[])pedido.Clone(); solo[0] = Math.Min(0f, solo[0]); solo[1] = Math.Min(0f, solo[1]);
                        double[] sin = Sale(ruta, m, fi, eq, null, null), hoy = Sale(ruta, m, fi, eq, pedido, pedido), arr = Sale(ruta, m, fi, eq, solo, pedido);
                        if (sin == null || hoy == null || arr == null) continue;
                        for (int b = 0; b < 2; b++) { suben[b].Add(hoy[b] - sin[b]); arregladas[b].Add(arr[b] - sin[b]); vsHoy[b].Add(arr[b] - hoy[b]); }
                        Console.WriteLine("NOCHE " + pct + " " + Path.GetFileName(ruta) + " pide=" + N(pedido[0]) + "/" + N(pedido[1]) + " hoy_menos_sin=" + N(hoy[0] - sin[0]) + "/" + N(hoy[1] - sin[1])
                            + " arreglo_menos_sin=" + N(arr[0] - sin[0]) + "/" + N(arr[1] - sin[1]) + " arreglo_menos_hoy=" + N(arr[0] - hoy[0]) + "/" + N(arr[1] - hoy[1]));
                    }
                    for (int b = 0; b < 2; b++)
                        Console.WriteLine("RESUMEN " + pct + " % " + (b == 0 ? "50 Hz" : "158 Hz") + ": con tono " + conTono + ", piden subir " + conSube
                            + " | la 25 hoy frente a sin ella " + Rango(suben[b]) + " | arreglada frente a sin ella " + Rango(arregladas[b]) + " | arreglada frente a hoy " + Rango(vsHoy[b]));
                }
                RocolaOsPublicaNoche(1f); RocolaOsTecnicas.ForzarTono = null; RocolaOsTecnicasB.ForzarRadio = null; RocolaOsTecnicasB.ForzarReactivo = null; RocolaOsTecnicasB.ForzarVolumen = null;
            }

            private static string Rango(List<double> v)
            {
                if (v.Count == 0) return "-";
                v.Sort(); int sube = 0; foreach (double x in v) if (x > 0.2) sube++;
                return "[" + N(v[0]) + ", " + N(v[v.Count / 2]) + ", " + N(v[v.Count - 1]) + "] (" + sube + " suben mas de 0,2)";
            }

            // el nivel (dB) de las dos bandas en lo que sale; null si no se pudo abrir
            private static double[] Sale(string ruta, RocolaOsMedidaNueva m, RocolaOsFicha fi, int[] eq, float[] tono, float[] entero)
            {
                IAudioSource s0 = RocolaOsAbreParaMedir(ruta, null, fi);
                if (s0 == null) return null;
                using (s0)
                {
                    RocolaOsReceta r = new RocolaOsReceta { Cadena = 'B', Ruta = ruta, Tasa = 44100, Medida = m, TonoDb = tono, TonoEnteroDb = entero };
                    r.CanalMudo = m.CanalMudo; r.Invertido = m.Invertido; r.ContinuaL = m.ContinuaL; r.ContinuaR = m.ContinuaR; r.ZumbidoHz = m.ZumbidoHz; r.Mp3 = RocolaOsArreglosDe(ruta);
                    double dl, dtp, ot;
                    RocolaOsDespuesCon(r, eq, m.Tercios, m.TpDb, m.PicosEq, out dl, out dtp, out ot);
                    double g = RocolaOsG(m.Lufs + dl, m.TpDb + dtp);
                    r.GananciaDb = g; r.TechoDb = RocolaOsCadenasNuevas.C - (m.TpDb + dtp);
                    ISampleProvider x = RocolaOsA441Pon(s0, r, false);
                    x = r.Anota(new RocolaOsPiezaEntrada(x, null, false));
                    if (r.ZumbidoHz > 0) x = RocolaOsZumbidoPon(x, r.ZumbidoHz);
                    x = r.Anota(new RocolaOsArreglosFijos(x, r));
                    x = RocolaOsArreglosNuevos(r, x);
                    x = RocolaOsCadenaB.Arma(r, x) ?? r.Anota(new RocolaOsPiezaDePaso(x));
                    if (r.TonoDb != null) x = r.Anota(new RocolaOsTonoParejo(x, TonoParejoGanancias(r.TonoDb, r.Tasa)));
                    x = r.Anota(new RocolaOsEqDuenoPieza(x, null, true, eq));
                    RocolaOsGananciaPieza ga = null;
                    x = RocolaOsTecnicasB.Pon(r, x, delegate { if (ga == null) return 1.0; double gg = ga.Ganancia, tt = ga.TopeLin; return tt < gg ? tt : gg; }, RocolaOsTecnicasB.Holgura(r));
                    ga = r.Anota(new RocolaOsGananciaPieza(x, null, g)); ga.ConNoche = true; x = ga;
                    if (!RocolaOsNocheForma.CunaPuesta(r)) throw new InvalidOperationException("sin la cuna");
                    var bq = new RocolaOsBq[2, 4]; var e = new double[2];
                    for (int b = 0; b < 2; b++) { bq[b, 0] = bq[b, 1] = RocolaOsBq.PasoAlto(Bandas[b][0], 0.7071, 44100); bq[b, 2] = bq[b, 3] = RocolaOsBq.PasoBajo(Bandas[b][1], 0.7071, 44100); }
                    float[] bl = new float[8192]; int n; long c = 0;
                    while ((n = x.Read(bl, 0, bl.Length)) > 0)
                        for (int i = 0; i < n; i += 2, c++)
                            for (int b = 0; b < 2; b++) { double y = bl[i]; for (int k = 0; k < 4; k++) y = bq[b, k].Proc(y); e[b] += y * y; }
                    return new[] { 10 * Math.Log10(e[0] / Math.Max(1, c) + 1e-20), 10 * Math.Log10(e[1] / Math.Max(1, c) + 1e-20) };
                }
            }
        }
    }
}
