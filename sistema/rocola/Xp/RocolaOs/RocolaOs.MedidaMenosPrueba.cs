// ROCOLA OS (la 64, «medir cada cancion con menos procesador»): LA PRUEBA QUE SE COMPARA ENTRE DOS PROGRAMAS. Este archivo va tal cual en el programa
// de antes y en el de ahora: las mismas ordenes tienen que dar LAS MISMAS LINEAS, bit a bit (los numeros van como sus bits o dentro de un SHA-256).
//   rocola-xp --prueba-medida-menos canciones MP3...    de cada cancion, con la A y con la B: la medida entera (RocolaOsMideCancion) y todos sus campos,
//                                                       la ficha y todos los suyos, y lo de dentro de la primera pasada (la revision de los cuadros, el
//                                                       analisis, lo crudo)
//   ... piezas                                          el analisis, el pre-eco y lo crudo con senales inventadas y raras (ceros, -0, no numeros,
//                                                       fuera de rango, desnormales, mono y estereo), en trozos de muchos largos (pares e impares)
//   ... memoria MP3...                                  los bytes pedidos al recolector por la medida entera de cada cancion (no se compara)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Rocola
{
    public partial class Form1
    {
        private static class RocolaOsMedidaMenosPrueba
        {
            private static string B(double v) { return BitConverter.DoubleToInt64Bits(v).ToString("x", CultureInfo.InvariantCulture); }
            private static string F(float v) { return BitConverter.SingleToInt32Bits(v).ToString("x", CultureInfo.InvariantCulture); }
            private static string Todos(float[] v) { if (v == null) return "null"; StringBuilder s = new StringBuilder(); foreach (float x in v) s.Append(F(x)).Append(','); return s.ToString(); }
            private static string Huella<T>(IEnumerable<T> v) { StringBuilder s = new StringBuilder(); if (v != null) foreach (T x in v) s.Append(x).Append(','); return Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(s.ToString()))).Substring(0, 16); }

            internal static int Corre(string[] a)
            {
                if (Environment.GetEnvironmentVariable("ROCOLA_PRUEBA_MESA") == "1") RocolaOsMesaMedida.Abre();   // (la 65) como el hilo del repaso: con los arreglos de la cancion de antes (las mismas lineas)
                if (a.Length >= 2 && a[0] == "canciones") { for (int i = 1; i < a.Length; i++) { Cancion(a[i], 'A'); Cancion(a[i], 'B'); } return 0; }
                if (a.Length == 1 && a[0] == "piezas") { Piezas(); return 0; }
                if (a.Length >= 2 && a[0] == "memoria")
                {
                    for (int i = 1; i < a.Length; i++)
                        for (int v = 0; v < 2; v++)
                        {
                            long b0 = GC.GetAllocatedBytesForCurrentThread();
                            RocolaOsFicha f; RocolaOsMideCancion(a[i], 'B', 0, null, null, out f);
                            Console.WriteLine("MEMORIA " + Path.GetFileName(a[i]) + " vez=" + v + " bytes=" + (GC.GetAllocatedBytesForCurrentThread() - b0));
                        }
                    return 0;
                }
                Console.Error.WriteLine("uso: rocola-xp --prueba-medida-menos canciones MP3... | piezas | memoria MP3...");
                return 2;
            }

            private static string Medida(RocolaOsMedidaNueva m)
            {
                if (m == null) return "null";
                return "lufs=" + B(m.Lufs) + " tp=" + B(m.TpDb) + " pico=" + B(m.PicoDb) + " lra=" + B(m.Lra) + " seg=" + B(m.Segundos) + " tasa=" + m.Tasa
                    + " corte=" + F(m.CorteHz) + " util=" + F(m.InicioUtil) + "/" + F(m.FinUtil) + " tercios=" + Todos(m.Tercios) + " picoseq=" + Todos(m.PicosEq)
                    + " mudo=" + m.CanalMudo + " inv=" + m.Invertido + " cont=" + F(m.ContinuaL) + "/" + F(m.ContinuaR) + " zumb=" + m.ZumbidoHz + "/" + m.ZumbidoMedido
                    + " sil=" + m.ConSilencios + ":" + F(m.Silencios.Desde) + "," + F(m.Silencios.Hasta) + "," + F(m.Silencios.HuecoDesde) + "," + F(m.Silencios.HuecoHasta) + "," + F(m.Silencios.Dura);
            }
            private static string Ficha(RocolaOsFicha f)
            {
                if (f == null) return "-";
                f.Unix = 0; StringBuilder s = new StringBuilder(); f.Renglon(s);
                return "«" + s.ToString().TrimEnd('\n') + "» corte=" + F(f.CorteHz) + " cortemp3=" + F(f.CorteMp3Hz) + " parp=" + F(f.ParpadeoPct) + " huecos=" + F(f.HuecosPct) + "/" + F(f.HuecosDb)
                    + " preeco=" + f.PreEco + "/" + F(f.PreEcoMs) + " lado=" + F(f.LadoDb) + " sub=" + F(f.SubDb) + " plr=" + F(f.Plr) + " malos=" + f.CuadrosMalos + " tramos=" + Huella(f.TramosSiHay);
            }
            private static void Cancion(string mp3, char cad)
            {
                string n = Path.GetFileName(mp3) + " " + cad;
                // lo de dentro de la primera pasada
                RocolaOsMedidaCruda cr = new RocolaOsMedidaCruda();
                if (mp3.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase)) cr.Info = RocolaOsInfoMp3.Lee(mp3);
                RocolaOsFicha prov = new RocolaOsFicha { Enfasis = cr.Info != null && cr.Info.EsMp3 ? cr.Info.Enfasis : 0 };
                short[] forma;
                RocolaOsMedidaNueva p = RocolaOsUnaPasada(mp3, cad, 0, null, true, null, prov, cr, false, out forma);
                Console.WriteLine("PRIMERA " + n + " " + Medida(p));
                RocolaOsRevisaMp3 rv = cr.Rev;
                if (rv != null)
                {
                    RocolaOsHuecosMp3 l = rv.Lector;
                    Console.WriteLine("CUADROS " + n + " cuadros=" + rv.Cuadros + " malos=" + rv.Malos + " crc=" + rv.CrcCon + "/" + rv.CrcMal + " basura=" + rv.Basura + " cambios=" + rv.Cambios + " imposibles=" + rv.Imposibles + " tramos=" + Huella(rv.Tramos)
                        + " granulos=" + l.Granulos + "/" + l.GranulosLargos + " candidatas=" + l.Candidatas + " huecos=" + l.Huecos + " saltadas=" + l.SaltadasTonales + " parp=" + l.SuavizadasParpadeo
                        + " altos=" + B(l.EnergiaAltos) + " relleno=" + B(l.EnergiaRelleno) + " cuadrosmalos=" + l.CuadrosMalos + " errores=" + Huella(l.PorError) + " ultima=" + Huella(l.HistUltima) + " saltos=" + l.SaltosUltima + " ventana=" + l.GranulosVentana);
                }
                RocolaOsAnalisisMp3 an = cr.Ana;
                if (an != null)
                {
                    float pe; bool hay = an.PreEco(out pe); int g; List<long> t = an.Tramos(out g);
                    Console.WriteLine("ANALISIS " + n + " muestras=" + an.Muestras + " marcos=" + an.Marcos + " huecos=" + an.HuecosN + "/" + an.HuecosCand + " lado=" + B(an.LadoDb) + " sub=" + B(an.SubDb) + " centro=" + B(an.EnergiaCentro)
                        + " corte=" + B(an.CorteHz) + " preeco=" + hay + "/" + F(pe) + " granulos=" + g + " tramos=" + Huella(t));
                    an.Suelta();
                }
                RocolaOsFicha f;
                RocolaOsMedidaNueva m = RocolaOsMideCancion(mp3, cad, 0, null, null, out f);
                if (m != null) m.Unix = 0;
                Console.WriteLine("ENTERA " + n + " " + Medida(m));
                Console.WriteLine("FICHA " + n + " " + Ficha(f));
            }

            private static void Piezas()
            {
                int[] largos = { 2, 4, 6, 1, 3, 7, 8, 10, 1150, 1152, 2304, 4097, 8192, 8191, 100, 576, 1153 };
                for (int caso = 0; caso < 8; caso++)
                    foreach (int tasa in new[] { 44100, 48000, 22050 })
                    {
                        Random az = new Random(caso * 101 + tasa);
                        int cuadros = tasa * 8;
                        float[] x = new float[cuadros * 2];
                        for (int i = 0; i < cuadros; i++)
                        {
                            double t = (double)i / tasa;
                            double l = 0.4 * Math.Sin(2 * Math.PI * 440 * t) + 0.2 * Math.Sin(2 * Math.PI * 9000 * t) + 0.02 * (az.NextDouble() - 0.5) + 0.2 * Math.Sin(2 * Math.PI * 12 * t)
                                + ((i % (tasa / 4)) < 200 ? 0.5 * (az.NextDouble() - 0.5) : 0) + (caso == 2 ? 0.01 * Math.Sin(2 * Math.PI * 60 * t) : 0);
                            double r = caso == 1 ? l : 0.6 * l + 0.2 * Math.Sin(2 * Math.PI * 3300 * t);
                            float fl = (float)l, fr = (float)r;
                            if (caso == 3 && (i / tasa) % 2 == 1) { fl = 0f; fr = -0f; }
                            if (caso == 4 && az.Next(500) == 0) { float[] raros = { float.NaN, float.PositiveInfinity, float.NegativeInfinity, 1e30f, -9f, 9f, 8f, -8f, 1e-45f, -0f }; fl = raros[az.Next(raros.Length)]; fr = raros[az.Next(raros.Length)]; }
                            if (caso == 5) { fl *= 1e-20f; fr *= 1e-20f; }
                            if (caso == 6) { fl = i % 3 == 0 ? fl : 0f; fr = i > cuadros / 2 ? -fl : fr; }
                            if (caso == 7) { fl = (float)(az.NextDouble() * 2 - 1); fr = (float)(az.NextDouble() * 2 - 1); }
                            x[2 * i] = fl; x[2 * i + 1] = fr;
                        }
                        foreach (int modo in new[] { 0, 1 })   // 0: trozos pares; 1: tambien impares (un cuadro partido en dos lecturas)
                        {
                            RocolaOsAnalisisMp3 an = new RocolaOsAnalisisMp3(tasa, 2);
                            RocolaOsPreEcoMedidor pre = new RocolaOsPreEcoMedidor(tasa, 2);
                            RocolaOsCrudo cr = new RocolaOsCrudo(tasa);
                            int o = 0, k = 0;
                            while (o < x.Length)
                            {
                                int n = largos[k++ % largos.Length]; if (modo == 0) n = (n + 1) & ~1;
                                n = Math.Min(n, x.Length - o);
                                an.Procesa(x, o, n); pre.Procesa(x, o, n);
                                if (modo == 0) cr.Procesa(x, o, n);
                                o += n;
                            }
                            float pe; int golpes; bool hay = pre.Resultado(out pe, out golpes); float pe2; bool hay2 = an.PreEco(out pe2); int g; List<long> tr = an.Tramos(out g);
                            string s = "PIEZAS caso=" + caso + " tasa=" + tasa + " modo=" + modo + " pre=" + hay + "/" + F(pe) + "/" + golpes + " an.pre=" + hay2 + "/" + F(pe2)
                                + " muestras=" + an.Muestras + " marcos=" + an.Marcos + " huecos=" + an.HuecosN + "/" + an.HuecosCand + " lado=" + B(an.LadoDb) + " sub=" + B(an.SubDb) + " centro=" + B(an.EnergiaCentro) + " corte=" + B(an.CorteHz) + " tramos=" + g + ":" + Huella(tr);
                            an.Suelta();
                            if (modo == 0)
                            {
                                RocolaOsMedidaNueva m = new RocolaOsMedidaNueva(); cr.Arreglos(m); cr.Silencios(m);
                                s += " crudo: corr=" + B(cr.Correlacion) + " " + Medida(m);
                            }
                            Console.WriteLine(s);
                        }
                    }
            }
        }

#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraMedidaMenosPrueba() { RocolaOsOrdenes.Si("--prueba-medida-menos", RocolaOsMedidaMenosPrueba.Corre); }
    }
}
