// `rocola-xp --prueba-mem59` (la 59): lo que se quito de la pantalla al armar una cancion y la medida de las limpiezas grandes.
//   (1) las medidas de Spotify por su lista de llaves son LAS MISMAS que recorriendo la tabla entera (recien leida, con nuevas, sustituidas y sin tabla rapida), y
//       cuanto procesador cuesta cada camino; (2) lo tipico de la biblioteca adelantado = lo que contaba la pantalla, bit a bit; (3) cada limpieza grande se cuenta
//       una vez y con su clase. Con ROCOLA_DATOS vacio inventa 60 000 medidas; con un rocola_medida_nueva.txt, ese.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        [System.Runtime.CompilerServices.ModuleInitializer]
        internal static void RocolaOsRegistraPruebaMem59() { RocolaOsOrdenes.ConHilos("--prueba-mem59", RocolaOsPruebaMem59); }

        private static RocolaOsMedidaNueva Mem59Una(Random r, char cadena, string ruta)
        {
            RocolaOsMedidaNueva m = new RocolaOsMedidaNueva { Cadena = cadena, Ruta = ruta, Alg = RocolaOsMedidaNueva.Algoritmo, HuellaB = cadena == 'B' ? RocolaOsCadenaB.HuellaAhora : "-", Segundos = 180, Lufs = -24 + 12 * r.NextDouble(),
                TpDb = -12 + 12 * r.NextDouble(), Tercios = new float[RocolaOsMedidaNueva.Bandas], PicosEq = new float[EcualizadorDueno.Bandas] };
            for (int i = 0; i < m.Tercios.Length; i++) m.Tercios[i] = (float)(-10 - 30 * r.NextDouble());
            for (int i = 0; i < m.PicosEq.Length; i++) m.PicosEq[i] = (float)(m.TpDb - 20 * r.NextDouble());
            return m;
        }
        private static int RocolaOsPruebaMem59(string[] a)
        {
            int mal = 0, bien = 0;
            Action<bool, string> es = (ok, que) => { if (ok) bien++; else mal++; Console.WriteLine((ok ? "BIEN " : "MAL  ") + que); };
            Random r = new Random(59);
            string f = RocolaOsMedidaTabla.Ruta;
            if (!File.Exists(f))
            {
                StringBuilder sb = new StringBuilder(RocolaOsMedidaTabla.Cabecera + "\n");
                for (int i = 0; i < 60000; i++) RocolaOsMedidaTabla.Renglon(sb, Mem59Una(r, i % 7 == 0 ? 'A' : 'B', i % 300 == 0 ? "spotify:track:prueba" + i : "/musica/disco " + i / 12 + "/" + i + ".mp3"));
                File.WriteAllText(f, sb.ToString());
            }
            RocolaOsMedidaTabla.Carga();
            Func<char, string> compara = delegate (char c)
            {
                HashSet<RocolaOsMedidaNueva> x = new HashSet<RocolaOsMedidaNueva>(ReferenceEqualityComparer.Instance as IEqualityComparer<RocolaOsMedidaNueva>), y = new HashSet<RocolaOsMedidaNueva>(ReferenceEqualityComparer.Instance as IEqualityComparer<RocolaOsMedidaNueva>);
                List<double> lx = new List<double>(), ly = new List<double>();
                foreach (RocolaOsMedidaNueva m in RocolaOsMedidaTabla.DeSpotify(c)) { x.Add(m); lx.Add(m.Lufs); }
                foreach (RocolaOsMedidaNueva m in RocolaOsMedidaTabla.DeSpotifyRecorriendo(c)) { y.Add(m); ly.Add(m.Lufs); }
                bool igual = x.Count == lx.Count && x.SetEquals(y) && BitConverter.DoubleToInt64Bits(RocolaOsMediana(lx)) == BitConverter.DoubleToInt64Bits(RocolaOsMediana(ly));
                return (igual ? "" : "DISTINTAS ") + x.Count + " de " + y.Count;
            };
            foreach (char c in new[] { 'A', 'B' }) { string s = compara(c); es(!s.StartsWith("DIST", StringComparison.Ordinal) && !s.StartsWith("0 de 0", StringComparison.Ordinal) || c == 'A' && s == "0 de 0", "recien leida, las de Spotify de la " + c + ": " + s + " (tabla de " + RocolaOsMedidaTabla.Cuantas + ")"); }
            for (int i = 0; i < 40; i++) RocolaOsMedidaTabla.Pon(Mem59Una(r, 'B', i % 2 == 0 ? "spotify:track:nueva" + i : "/musica/nueva" + i + ".mp3"));
            for (int i = 0; i < 10; i++) RocolaOsMedidaTabla.Pon(Mem59Una(r, 'B', "spotify:track:nueva" + i * 2));   // (la misma otra vez)
            { string s = compara('B'); es(!s.StartsWith("DIST", StringComparison.Ordinal), "con 20 nuevas y 10 sustituidas: " + s); }
            double[] t = new double[2];
            for (int v = 0; v < 6; v++)
                for (int k = 0; k < 2; k++)
                {
                    long t0 = Stopwatch.GetTimestamp(); int n = 0;
                    foreach (RocolaOsMedidaNueva m in k == 0 ? RocolaOsMedidaTabla.DeSpotifyRecorriendo('B') : RocolaOsMedidaTabla.DeSpotify('B')) n++;
                    double ms = (Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency; if (v > 0) t[k] = v == 1 ? ms : Math.Min(t[k], ms);
                }
            es(t[1] < t[0], "una vuelta por las de Spotify: recorriendo la tabla " + t[0].ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " ms, por sus llaves " + t[1].ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " ms");

            foreach (char c in new[] { 'A', 'B' })
            {   // (2) lo adelantado al leer la tabla, contra la cuenta de siempre con las mismas
                object est = RocolaOsPicosEq.NuevoEstadoParaPrueba(); float[] t1, p1, t2, p2;
                RocolaOsPicosEq.Calcula(RocolaOsMedidaTabla.Todas(c), est, out t1, out p1);
                RocolaOsPicosEq.OlvidaParaPrueba(c); RocolaOsPicosEq.Adelanta(c); RocolaOsPicosEq.Tipico(c, out t2, out p2);
                es(MismosBits(t1, t2) && MismosBits(p1, p2) && t1 != null | RocolaOsPicosEq.Medidas(c) < RocolaOsPicosEq.TipicoMinimo, "lo tipico de la " + c + " por adelantado, bit a bit (" + RocolaOsPicosEq.Medidas(c) + " medidas)");
            }

            // (3) las limpiezas grandes
            RocolaOsLimpiezas.Arranca();
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); GC.WaitForPendingFinalizers(); RocolaOsLimpiezas.Mira(true);
            int b0 = RocolaOsLimpiezas.Bloqueantes, n0 = RocolaOsLimpiezas.Todas;
            for (int i = 0; i < 3; i++) { GC.Collect(2, GCCollectionMode.Forced, true); GC.WaitForPendingFinalizers(); Thread.Sleep(30); }
            es(RocolaOsLimpiezas.Bloqueantes - b0 == 3 && RocolaOsLimpiezas.Todas - n0 == 3, "tres limpiezas grandes pedidas con todo parado: contadas " + (RocolaOsLimpiezas.Bloqueantes - b0) + " bloqueantes de " + (RocolaOsLimpiezas.Todas - n0) + "; la mayor " + RocolaOsLimpiezas.MaxBloqMs.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " ms");
            Thread.Sleep(300); GC.WaitForPendingFinalizers(); RocolaOsLimpiezas.Mira(true);   // (que no quede ninguna de antes por apuntar)
            b0 = RocolaOsLimpiezas.Bloqueantes; n0 = RocolaOsLimpiezas.Todas; int f0 = RocolaOsLimpiezas.DeFondo;
            for (int i = 0; i < 12; i++) { GC.Collect(2, GCCollectionMode.Forced, false); Thread.Sleep(i < 3 ? 250 : 40); if (i < 3) GC.WaitForPendingFinalizers(); RocolaOsLimpiezas.Mira(true); }
            Thread.Sleep(250); RocolaOsLimpiezas.Mira(true);
            int nf = RocolaOsLimpiezas.DeFondo - f0, nb = RocolaOsLimpiezas.Bloqueantes - b0, nt = RocolaOsLimpiezas.Todas - n0;
            es(nf >= 1 && nf + nb <= nt, "doce pedidas de fondo: .NET hizo " + nt + "; apuntadas " + nf + " de fondo y " + nb + " con todo parado (nunca mas de las que hubo)");
            string h = RocolaOsLimpiezas.Hora(); es(h.Contains(" con todo parado (la mayor ", StringComparison.Ordinal), "el renglon de cada hora: " + h);
            string re = RocolaOsLimpiezas.Renglon(new RocolaOsLimpiezas.Una { Indice = 7, Bloqueante = true, PausaMs = 146.2, OcupadaMb = 2310, AltaMb = 2198, TotalMb = 2442, MontonMb = 375, VivoMb = 312, HuecosMb = 63, PedidoMb = 40, Compacto = true }, "en un disco");
            es(re.Contains("146 ms, bloqueante: la memoria del equipo estaba alta, compacto", StringComparison.Ordinal), "el renglon de una larga: " + re);
            long by0 = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 1000; i++) RocolaOsLimpiezas.Mira(true); long por = (GC.GetAllocatedBytesForCurrentThread() - by0) / 1000;
            es(por < 2048, "cada mirada pide " + por + " bytes");
            {   // (4) el arreglo de leer portadas: de un lector al siguiente, y nunca dos a la vez
                string dir = Path.Combine(Path.GetTempPath(), "mem59-" + Environment.ProcessId); Directory.CreateDirectory(dir);
                byte[][] arch = new byte[12][]; for (int i = 0; i < arch.Length; i++) { arch[i] = new byte[i == 11 ? 1500000 : 40000 + 90000 * i]; r.NextBytes(arch[i]); File.WriteAllBytes(Path.Combine(dir, i + ".png"), arch[i]); }
                int malas = 0, leidas = 0, dobles = 0; System.Collections.Concurrent.ConcurrentDictionary<byte[], int> enUso = new System.Collections.Concurrent.ConcurrentDictionary<byte[], int>(ReferenceEqualityComparer.Instance as IEqualityComparer<byte[]>);
                int nuevas0 = LecturasNuevas, nuevas20 = 0;
                for (int tanda = 0; tanda < 40; tanda++)
                {
                    Thread[] hs = new Thread[4];
                    for (int nh = 0; nh < hs.Length; nh++)
                    {
                        int semilla = tanda * 10 + nh;
                        hs[nh] = new Thread(delegate ()
                        {
                            Random x = new Random(semilla); byte[] mio = null;
                            for (int k = 0; k < 12; k++)
                            {
                                int i = x.Next(tanda < 20 ? 11 : 12), largo; byte[] b = LeeEntero(Path.Combine(dir, i + ".png"), out largo);
                                if (!ReferenceEquals(b, mio)) { if (mio != null) enUso.TryRemove(mio, out _); if (!enUso.TryAdd(b, 1)) Interlocked.Increment(ref dobles); mio = b; }
                                Interlocked.Increment(ref leidas);
                                if (largo != arch[i].Length || !b.AsSpan(0, largo).SequenceEqual(arch[i])) Interlocked.Increment(ref malas);
                                Thread.Yield();
                                if (!b.AsSpan(0, largo).SequenceEqual(arch[i])) Interlocked.Increment(ref malas);   // (nadie mas escribio en el)
                            }
                            if (mio != null) enUso.TryRemove(mio, out _);
                            RocolaOsLecturaDeja();
                        });
                    }
                    foreach (Thread t1 in hs) t1.Start(); foreach (Thread t1 in hs) t1.Join();
                    if (tanda == 19) nuevas20 = LecturasNuevas - nuevas0;
                }
                try { Directory.Delete(dir, true); } catch { }
                es(malas == 0, leidas + " portadas leidas por 160 lectores de cuatro en cuatro: " + malas + " con otros bytes");
                es(nuevas20 <= 24, "arreglos pedidos de verdad por los 80 primeros (de 40 a 940 KB): " + nuevas20 + " (antes, uno o mas por lector: 80 o mas)" + (dobles > 0 ? "; " + dobles + " tomados al dejarlos otro" : ""));
            }
            {   // (5) la etiqueta del genero guardada = la cuenta de siempre
                string[] gs = { "Rock", "rock", "Cumbia", "Cumbia Navide\u00f1a", "Balada", "Pop Latino", "Hip-Hop", "Norte\u00f1o", "", null, "xyz", "Cumbia", "Cumbia", "(17)", "Heavy Metal", "Bachata" };
                int d = 0; for (int i = 0; i < 400; i++) { string g = gs[r.Next(gs.Length)]; if (RocolaOsEtiquetaDe(g) != GenreLabel(g)) d++; if (RocolaOsEtiquetaDe(g) != GenreLabel(g)) d++; }
                es(d == 0, "la etiqueta del genero guardada, igual que la de siempre (800 preguntas)");
            }
            Console.WriteLine(mal == 0 ? "TODO BIEN (" + bien + " comprobaciones)" : mal + " MAL de " + (bien + mal));
            return mal == 0 ? 0 : 1;
        }
    }
}
