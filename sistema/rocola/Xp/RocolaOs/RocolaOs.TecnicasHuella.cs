// LA HUELLA DE LAS TECNICAS DEL BILLAR (tecopt, 15-12-2026): `rocola-xp --prueba-tecnicas-huella [cpu] [detalle]` (con ROCOLA_OS=1 y un ROCOLA_DATOS propio).
// Es la prueba del barrido de optimizacion de las tecnicas 1, 3, 4, 5, 9, 10, 11, 23 y 25: que gasten menos procesador y que lo que se oye quede IGUAL BIT A BIT.
// Genera en el codigo 7 senales FIJAS (semilla fija, 44,1 kHz, estereo, 30 s cada una): banda (tuba de 40 a 120 Hz, metales con armonicos, bombo), voz con
// eses (rafagas de ruido de 4 a 9 kHz), una intro bajita (-30 dB) que luego sube, silencio, una mono (L = R), una con el canal derecho invertido y una con
// zumbido de 60 Hz y sus armonicos a -48 dBFS. Las pasa por la cadena B (y por la A, donde van la 23 y la 25) armada como la arma la rocola
// (RocolaOsArmaNueva: la entrada, el quita zumbido, los arreglos, el tramo B o lo de la A, el tono, el EQ del dueno, las tecnicas 4, 5 y 1, la ganancia con la
// noche y lo de noche de XP) y el retraso de la 9 al final (donde lo pone el motor). Un renglon por caso (todo apagado; cada tecnica sola, la 1 en sus 3
// grados; todas; de dia y de noche) con el SHA-256 de las muestras de salida de las 7 senales seguidas. Si la lista sale identica, se oye igual.
// Tambien el acumulador del tono de la 25 (el que corre al medir) y la huella de la B (RocolaOsBillar2.Huella) de cada caso.
//   «cpu»      ademas, los ms de procesador (del hilo) por segundo de musica de cada caso, el mejor de 3, de dia; y lo que pide de memoria por bloque ya en marcha
//   «detalle»  ademas, el SHA de cada senal (para saber cual cambio)
//   «solo=t25,t3»  solo la medida (sin las huellas) de esos casos y del apagado; para medir rapido mientras se optimiza
//   «senal=zumbido»  la medida solo con esa senal (la 23, por ejemplo, solo trabaja en la del zumbido)
// Lo que NO lleva (no es de ninguna tecnica): el A441 (las senales ya van a 44,1 kHz), la medida en vivo, la salud, la noche pareja y el fundido.
// Para la 10 y la 11 pone en rocola_os.txt el tope (-6 dBFS), el paso alto (120 Hz) y el recorte de agudos (9 000 Hz), y al final los deja como estaban.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using NAudio.Wave;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraTecnicasHuella() { RocolaOsOrdenes.Si("--prueba-tecnicas-huella", RocolaOsTecHuella.Corre); }

        private static class RocolaOsTecHuella
        {
            private const int Tasa = 44100, Seg = 30, Bloque = 2048;          // Bloque: muestras (1 024 cuadros) por lectura
            private const int RetardoCuadros = 529, RetardoCanal = 1;          // la 9: 12 ms en el derecho
            private const string TopeDb = "-6", PasoAltoHz = "120", RecorteHz = "9000";
            private static readonly string[] Nombres = { "banda", "voz", "intro", "silencio", "mono", "invertido", "zumbido" };
            private static readonly float[] Meta = { 6f, 4f, 2f, 0f, -2f, -4f, -6f, -8f };   // el objetivo del tono (la forma): para la 25
            private static float[][] senales;
            private static double[] picosDb, sonoridad;   // el pico de muestra y una sonoridad aproximada (sin la ponderacion K): para la ganancia
            private static float[][] pedidos;     // lo que pide la 25 a cada senal (de su propio acumulador)
            private static bool detalle;
            private static string[] solo;
            private static int senal = -1;

            private sealed class Caso
            {
                internal string Nombre; internal int Radio; internal bool Mono, Reactivo, Volumen, Retardo, Tope, PasoAlto, Zumbido, Tono;
            }

            internal static int Corre(string[] a)
            {
                if (!RocolaOs.Activo) { Console.Error.WriteLine("falta ROCOLA_OS=1"); return 2; }
                bool cpu = Array.IndexOf(a, "cpu") >= 0; detalle = Array.IndexOf(a, "detalle") >= 0;
                foreach (string x in a) if (x.StartsWith("solo=", StringComparison.Ordinal)) solo = x.Substring(5).Split(',');
                foreach (string x in a) if (x.StartsWith("senal=", StringComparison.Ordinal)) senal = Array.IndexOf(Nombres, x.Substring(6));
                string[] claves = { RocolaOsTecnicasC.KTopeDb, RocolaOsTecnicasC.KPasoAltoHz, RocolaOsTecnicasC.KRecorteHz };
                string[] antes = new string[claves.Length];
                for (int i = 0; i < claves.Length; i++) antes[i] = RocolaOs.AjusteCambiado(claves[i]) ? RocolaOs.Ajuste(claves[i]) : "";
                try
                {
                    if (!RocolaOs.PonAjuste(RocolaOsTecnicasC.KTopeDb, TopeDb) || !RocolaOs.PonAjuste(RocolaOsTecnicasC.KPasoAltoHz, PasoAltoHz) || !RocolaOs.PonAjuste(RocolaOsTecnicasC.KRecorteHz, RecorteHz))
                    { Console.Error.WriteLine("no se pudo poner el tope o el paso alto en rocola_os.txt"); return 3; }
                    Stopwatch reloj = Stopwatch.StartNew();
                    Genera();
                    Console.WriteLine("HUELLA-TECNICAS tasa=" + Tasa + " seg=" + Seg + " senales=" + string.Join(",", Nombres) + " bloque=" + Bloque + " (" + (System.Runtime.JitInfo.GetCompiledMethodCount(false) > 0 ? "JIT" : "NativeAOT") + ")");
                    IncrementalHash todo = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                    List<Caso> b = CasosB(), ca = CasosA();
                    // el acumulador del tono (la 25, al medir)
                    {
                        IncrementalHash h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                        for (int s = 0; s < senales.Length; s++)
                        {
                            float[] d = Acumula(senales[s]);
                            byte[] u = d == null ? new byte[] { 0 } : MemoryMarshal.AsBytes(new ReadOnlySpan<float>(d)).ToArray();
                            h.AppendData(u);
                        }
                        Linea(todo, "HUELLA acum25 " + Hex(h.GetHashAndReset()));
                    }
                    if (solo != null) { Cpu(b, ca); return 0; }
                    foreach (bool noche in new[] { false, true })
                    {
                        foreach (Caso c in b) Linea(todo, Pasa('B', c, noche, null));
                        foreach (Caso c in ca) Linea(todo, Pasa('A', c, noche, null));
                    }
                    Console.WriteLine("HUELLA-TECNICAS fin: " + (2 * (b.Count + ca.Count) + 1) + " casos; todas juntas " + Hex(todo.GetHashAndReset()) + " (" + (reloj.ElapsedMilliseconds / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + " s)");
                    if (cpu) Cpu(b, ca);
                    return 0;
                }
                finally
                {
                    Quita();
                    for (int i = 0; i < claves.Length; i++) RocolaOs.PonAjuste(claves[i], antes[i]);
                }
            }

            private static void Linea(IncrementalHash todo, string s) { Console.WriteLine(s); if (s.StartsWith("HUELLA ", StringComparison.Ordinal)) todo.AppendData(Encoding.UTF8.GetBytes(s + "\n")); }
            private static string Hex(byte[] h) { return Convert.ToHexString(h).ToLowerInvariant(); }

            private static List<Caso> CasosB()
            {
                List<Caso> l = new List<Caso>();
                l.Add(new Caso { Nombre = "apagado" });
                for (int g = 1; g <= 3; g++) l.Add(new Caso { Nombre = "t1-" + g, Radio = g });
                l.Add(new Caso { Nombre = "t3", Mono = true });
                l.Add(new Caso { Nombre = "t4", Reactivo = true });
                l.Add(new Caso { Nombre = "t5", Volumen = true });
                l.Add(new Caso { Nombre = "t9", Retardo = true });
                l.Add(new Caso { Nombre = "t10", Tope = true });
                l.Add(new Caso { Nombre = "t11", PasoAlto = true });
                l.Add(new Caso { Nombre = "t23", Zumbido = true });
                l.Add(new Caso { Nombre = "t25", Tono = true });
                l.Add(new Caso { Nombre = "todas", Radio = 3, Mono = true, Reactivo = true, Volumen = true, Retardo = true, Tope = true, PasoAlto = true, Zumbido = true, Tono = true });
                return l;
            }
            private static List<Caso> CasosA()
            {
                return new List<Caso>
                {
                    new Caso { Nombre = "apagado" }, new Caso { Nombre = "t23", Zumbido = true }, new Caso { Nombre = "t25", Tono = true },
                    new Caso { Nombre = "todas", Zumbido = true, Tono = true },
                };
            }

            // las tecnicas de un caso (y lo demas fijo: el volumen del dueno en -20 dB y el nivel en -24, para que la 5 haga algo)
            private static void Pon(Caso c, bool noche)
            {
                RocolaOsTecnicas.ForzarMono = c.Mono; RocolaOsTecnicas.ForzarZumbido = c.Zumbido; RocolaOsTecnicas.ForzarTono = c.Tono;
                RocolaOsTecnicasB.ForzarRadio = c.Radio; RocolaOsTecnicasB.ForzarReactivo = c.Reactivo; RocolaOsTecnicasB.ForzarVolumen = c.Volumen;
                RocolaOsTecnicasB.ForzarVolumenDb = -20; RocolaOsTecnicasB.ForzarNivel = -24;
                RocolaOsTecnicasC.ForzarRetardo = c.Retardo; RocolaOsTecnicasC.ForzarTope = c.Tope; RocolaOsTecnicasC.ForzarPasoAlto = c.PasoAlto;
                RocolaOsRetardoCanal.Pon(0, 0);
                if (c.Retardo) RocolaOsRetardoCanal.Pon(RetardoCuadros, RetardoCanal);
                if (noche) { GraveMono.NocheMezcla = 1f; SalaLocal.GravesNocheDb = 8f; RocolaOsPublicaNoche(0.5f); }
                else { GraveMono.NocheMezcla = 0f; SalaLocal.GravesNocheDb = 0f; RocolaOsPublicaNoche(1f); }
            }
            private static void Quita()
            {
                RocolaOsTecnicas.ForzarMono = null; RocolaOsTecnicas.ForzarZumbido = null; RocolaOsTecnicas.ForzarTono = null;
                RocolaOsTecnicasB.ForzarRadio = null; RocolaOsTecnicasB.ForzarReactivo = null; RocolaOsTecnicasB.ForzarVolumen = null;
                RocolaOsTecnicasB.ForzarVolumenDb = null; RocolaOsTecnicasB.ForzarNivel = null;
                RocolaOsTecnicasC.ForzarRetardo = null; RocolaOsTecnicasC.ForzarTope = null; RocolaOsTecnicasC.ForzarPasoAlto = null;
                RocolaOsRetardoCanal.Pon(0, 0);
                GraveMono.NocheMezcla = 0f; SalaLocal.GravesNocheDb = 0f; RocolaOsPublicaNoche(1f);
            }

            // LA CADENA de una senal, como RocolaOsArmaNueva (sin la medida en vivo, la salud, la noche pareja ni el fundido)
            private static ISampleProvider Arma(char cadena, int s)
            {
                RocolaOsReceta r = new RocolaOsReceta { Cadena = cadena, Ruta = "huella:" + Nombres[s], Tasa = Tasa };
                r.ZumbidoHz = Nombres[s] == "zumbido" ? 60 : 0;
                if (RocolaOsTecnicas.TonoNuevo) r.TonoDb = pedidos[s];
                r.GananciaDb = RocolaOsG(sonoridad[s], picosDb[s]);   // (la de la rocola con lo medido: la 10 baja la de las que no caben bajo su tope)
                r.TechoDb = RocolaOsCadenasNuevas.C - picosDb[s];
                ISampleProvider x = new RocolaOsHuellaOrigen(senales[s]);
                x = r.Anota(new RocolaOsPiezaEntrada(x, null, false));
                if (r.ZumbidoHz > 0) x = RocolaOsZumbidoPon(x, r.ZumbidoHz);
                x = r.Anota(new RocolaOsArreglosFijos(x, r));
                x = RocolaOsArreglosNuevos(r, x);
                bool nocheEnB = false;
                if (cadena == 'A')
                {
                    if (r.TonoDb != null) x = r.Anota(new RocolaOsTonoParejo(x, TonoParejoGanancias(r.TonoDb, r.Tasa)));
                    x = r.Anota(new RocolaOsGravesCentro(x, RocolaOsCadenasNuevas.GravesCentroHz));
                }
                else
                {
                    ISampleProvider b2 = RocolaOsCadenaB.Arma != null ? RocolaOsCadenaB.Arma(r, x) : null;
                    x = b2 ?? r.Anota(new RocolaOsPiezaDePaso(x));
                    nocheEnB = b2 != null;
                }
                if (cadena == 'B' && r.TonoDb != null) x = r.Anota(new RocolaOsTonoParejo(x, TonoParejoGanancias(r.TonoDb, r.Tasa)));
                x = r.Anota(new RocolaOsEqDuenoPieza(x, null, cadena == 'B', new int[EcualizadorDueno.Bandas]));
                RocolaOsGananciaPieza ga = null;
                x = RocolaOsTecnicasB.Pon(r, x, delegate { RocolaOsGananciaPieza g = ga; if (g == null) return 1.0; double gg = g.Ganancia, tt = g.TopeLin; return tt < gg ? tt : gg; }, RocolaOsTecnicasB.Holgura(r));
                ga = r.Anota(new RocolaOsGananciaPieza(x, null, r.GananciaDb)); ga.ConNoche = true; x = ga;
                float corteNoche = NocheCorteHz();
                if (corteNoche > 0f && !nocheEnB) x = GraveMono.DeNoche(x, corteNoche);
                bool cuna = nocheEnB && RocolaOsNocheForma.CunaPuesta(r);
                if (!cuna) x = new SalaLocal(x, null, 0.26f, false, false, 0, 0, 0);
                x = RocolaOsNocheForma.Presencia(r, x);
                return x;
            }

            // un caso: las 7 senales por su cadena; el SHA de todas las muestras (y el retraso de la 9 al final, como el motor)
            private static string Pasa(char cadena, Caso c, bool noche, float[] bl)
            {
                Pon(c, noche);
                string huellaB = cadena == 'B' ? Hex(SHA256.HashData(Encoding.UTF8.GetBytes(RocolaOsBillar2.Huella()))).Substring(0, 12) : "-";
                IncrementalHash h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                StringBuilder det = detalle ? new StringBuilder() : null;
                bl = bl ?? new float[Bloque];
                long muestras = 0;
                for (int s = 0; s < senales.Length; s++)
                {
                    RocolaOsRetardoCanal.Pon(0, 0); if (c.Retardo) RocolaOsRetardoCanal.Pon(RetardoCuadros, RetardoCanal);   // (cada senal, de cero)
                    ISampleProvider x = Arma(cadena, s);
                    IncrementalHash hs = detalle ? IncrementalHash.CreateHash(HashAlgorithmName.SHA256) : null;
                    int n;
                    while ((n = x.Read(bl, 0, bl.Length)) > 0)
                    {
                        if (cadena == 'B' && RocolaOsRetardoCanal.Cuadros > 0) RocolaOsRetardoCanal.Aplica(bl, n / 2);
                        ReadOnlySpan<byte> u = MemoryMarshal.AsBytes(new ReadOnlySpan<float>(bl, 0, n));
                        h.AppendData(u); if (hs != null) hs.AppendData(u);
                        muestras += n;
                    }
                    if (det != null) det.Append(' ').Append(Nombres[s]).Append('=').Append(Hex(hs.GetHashAndReset()).Substring(0, 16));
                }
                return "HUELLA " + cadena + " " + (noche ? "noche" : "dia") + " " + c.Nombre + " " + Hex(h.GetHashAndReset()) + " muestras=" + muestras + " huellaB=" + huellaB + (det != null ? det.ToString() : "");
            }

            // LO QUE CUESTA: el procesador del hilo por segundo de musica (el mejor de 3, de dia) y la memoria que pide ya en marcha (sin la primera lectura)
            private static void Cpu(List<Caso> b, List<Caso> ca)
            {
                double seg = (double)Seg * (senal >= 0 ? 1 : senales.Length);
                float[] bl = new float[Bloque];
                Console.WriteLine("CPU (ms de procesador del hilo por segundo de musica, el mejor de 3, de dia; delta = menos el apagado de su cadena; mem = bytes pedidos por bloque de " + Bloque + " muestras ya en marcha)");
                foreach (char cadena in new[] { 'B', 'A' })
                {
                    double nada = 0;
                    foreach (Caso c in cadena == 'B' ? b : ca)
                    {
                        if (solo != null && c.Nombre != "apagado" && Array.IndexOf(solo, c.Nombre) < 0) continue;
                        Pon(c, false);
                        double mejor = double.MaxValue; long mem = 0, bloques = 0;
                        for (int v = 0; v < 3; v++)
                        {
                            double t = 0; long m = 0, k = 0;
                            for (int s = 0; s < senales.Length; s++)
                            {
                                if (senal >= 0 && s != senal) continue;
                                RocolaOsRetardoCanal.Pon(0, 0); if (c.Retardo) RocolaOsRetardoCanal.Pon(RetardoCuadros, RetardoCanal);
                                ISampleProvider x = Arma(cadena, s);
                                int n = x.Read(bl, 0, bl.Length);   // (la primera lectura arma lo que falte: no cuenta para la memoria)
                                if (cadena == 'B' && n > 0 && RocolaOsRetardoCanal.Cuadros > 0) RocolaOsRetardoCanal.Aplica(bl, n / 2);
                                long m0 = GC.GetAllocatedBytesForCurrentThread(); double t0 = RocolaOsBillar2Prueba.CpuMs();
                                while ((n = x.Read(bl, 0, bl.Length)) > 0) { if (cadena == 'B' && RocolaOsRetardoCanal.Cuadros > 0) RocolaOsRetardoCanal.Aplica(bl, n / 2); k++; }
                                t += RocolaOsBillar2Prueba.CpuMs() - t0; m += GC.GetAllocatedBytesForCurrentThread() - m0;
                            }
                            if (t < mejor) mejor = t;
                            mem = m; bloques = k;
                        }
                        double ms = mejor / seg;
                        if (c.Nombre == "apagado") nada = ms;
                        Console.WriteLine("CPU " + cadena + " " + c.Nombre.PadRight(8) + " " + ms.ToString("0.000", CultureInfo.InvariantCulture) + " ms/s  delta " + (ms - nada).ToString("+0.000;-0.000;0.000", CultureInfo.InvariantCulture)
                            + "  mem " + (bloques > 0 ? ((double)mem / bloques).ToString("0.0", CultureInfo.InvariantCulture) : "0") + " B/bloque");
                    }
                }
                // el acumulador del tono (la 25, en el hilo de la medida)
                {
                    double mejor = double.MaxValue;
                    for (int v = 0; v < 3; v++) { double t0 = RocolaOsBillar2Prueba.CpuMs(); for (int s = 0; s < senales.Length; s++) if (senal < 0 || s == senal) Acumula(senales[s]); mejor = Math.Min(mejor, RocolaOsBillar2Prueba.CpuMs() - t0); }
                    Console.WriteLine("CPU - acum25   " + (mejor / seg).ToString("0.000", CultureInfo.InvariantCulture) + " ms/s  (al medir)");
                }
                Pon(new Caso { Nombre = "apagado" }, false);
            }

            private static float[] Acumula(float[] e)
            {
                RocolaOsTonoAcum ac = new RocolaOsTonoAcum(Tasa);
                for (int i = 0; i < e.Length; i += 8192) ac.Procesa(e, i, Math.Min(8192, e.Length - i));
                return ac.Resultado();
            }

            // ------------------------------------------------------------ LAS SENALES (fijas: la misma semilla, las mismas cuentas)
            private static uint sem;
            private static double Azar() { sem = sem * 1664525u + 1013904223u; return ((sem >> 8) * (1.0 / 16777216.0)) * 2.0 - 1.0; }

            private static void Genera()
            {
                int n = Seg * Tasa;
                double[] bL, bR; Banda(n, 12345u, out bL, out bR);
                double[] vL, vR; Voz(n, 777u, out vL, out vR);
                senales = new float[Nombres.Length][];
                senales[0] = Intercala(bL, bR, 1.0);
                senales[1] = Intercala(vL, vR, 1.0);
                // la intro: 10 s a -30 dB, sube en 2 s (en dB) y luego entera
                {
                    double[] iL, iR; Banda(n, 999u, out iL, out iR);
                    for (int i = 0; i < n; i++)
                    {
                        double t = (double)i / Tasa, db = t < 10.0 ? -30.0 : t < 12.0 ? -30.0 + 15.0 * (t - 10.0) : 0.0;
                        double g = Math.Pow(10.0, db / 20.0); iL[i] *= g; iR[i] *= g;
                    }
                    senales[2] = Intercala(iL, iR, 1.0);
                }
                senales[3] = new float[2 * n];
                {
                    double[] m = new double[n]; for (int i = 0; i < n; i++) m[i] = 0.5 * (bL[i] + bR[i]);
                    senales[4] = Intercala(m, m, 1.0);
                }
                {
                    double[] r = new double[n]; for (int i = 0; i < n; i++) r[i] = -bR[i];
                    senales[5] = Intercala(bL, r, 1.0);
                }
                {
                    double a = Math.Pow(10.0, -48.0 / 20.0), g = Math.Pow(10.0, -12.0 / 20.0);
                    double[] zL = new double[n], zR = new double[n];
                    for (int i = 0; i < n; i++)
                    {
                        double t = (double)i / Tasa, z = 0;
                        for (int k = 1; k <= 6; k++) z += a * Math.Sin(2.0 * Math.PI * 60.0 * k * t + 0.3 * k);
                        zL[i] = g * vL[i] + z; zR[i] = g * vR[i] + z;
                    }
                    senales[6] = Intercala(zL, zR, 1.0);
                }
                picosDb = new double[senales.Length]; sonoridad = new double[senales.Length];
                pedidos = new float[senales.Length][];
                for (int s = 0; s < senales.Length; s++)
                {
                    double p = 0; foreach (float q in senales[s]) p = Math.Max(p, Math.Abs(q));
                    picosDb[s] = p > 1e-9 ? 20.0 * Math.Log10(p) : -180.0;
                    double e2 = 0; foreach (float q in senales[s]) e2 += (double)q * q;
                    e2 /= senales[s].Length / 2;
                    sonoridad[s] = e2 > 1e-18 ? -0.691 + 10.0 * Math.Log10(e2) : -180.0;
                    float[] d = Acumula(senales[s]);
                    pedidos[s] = d != null ? RocolaOsTonoPedidoDe(d, Meta, 0f) : null;
                }
            }

            // LA BANDA: la tuba (40 a 120 Hz), los metales (acordes con 10 armonicos, abiertos en el estereo) y el bombo (cada medio segundo); pico en -6 dBFS
            private static void Banda(int n, uint semilla, out double[] L, out double[] R)
            {
                sem = semilla;
                L = new double[n]; R = new double[n];
                double[] tuba = { 41.2, 55.0, 61.7, 73.4, 82.4, 98.0, 110.0, 116.5 };
                double[][] acordes = { new[] { 233.1, 293.7, 349.2 }, new[] { 261.6, 329.6, 392.0 }, new[] { 196.0, 246.9, 293.7 }, new[] { 220.0, 277.2, 329.6 } };
                double fT = 0, ph = 0; double[] fm = new double[3], pm = new double[3];
                int nota = Tasa / 2, acorde = Tasa;
                double w = 2.0 * Math.PI / Tasa;
                for (int i = 0; i < n; i++)
                {
                    if (i % nota == 0) fT = tuba[(int)((Azar() * 0.5 + 0.5) * 7.999)];
                    if (i % acorde == 0) { double[] a = acordes[(i / acorde) % acordes.Length]; for (int v = 0; v < 3; v++) fm[v] = a[v] * (1.0 + 0.002 * Azar()); }
                    double tn = (double)(i % nota) / Tasa, env = Math.Min(1.0, tn / 0.02) * Math.Exp(-tn * 1.5);
                    ph += w * fT; if (ph > 2.0 * Math.PI) ph -= 2.0 * Math.PI;
                    double t = 0; for (int k = 1; k <= 6; k++) t += Math.Sin(k * ph) / k;
                    t *= 0.30 * env;
                    double ta = (double)(i % acorde) / Tasa, ea = Math.Min(1.0, ta / 0.05) * (0.7 + 0.3 * Math.Exp(-ta * 2.0));
                    double mL = 0, mR = 0;
                    for (int v = 0; v < 3; v++)
                    {
                        pm[v] += w * fm[v]; if (pm[v] > 2.0 * Math.PI) pm[v] -= 2.0 * Math.PI;
                        double s = 0, amp = 1.0; for (int k = 1; k <= 10; k++) { s += amp * Math.Sin(k * pm[v]); amp *= 0.62; }
                        double pan = 0.25 + 0.25 * v;
                        mL += s * (1.0 - pan); mR += s * pan;
                    }
                    mL *= 0.07 * ea; mR *= 0.07 * ea;
                    // el bombo: un seno que baja de 110 a 50 Hz y se apaga; con su golpe (3 ms de ruido)
                    double tb = (double)(i % nota) / Tasa;
                    double bo = 0.45 * Math.Exp(-tb / 0.12) * Math.Sin(2.0 * Math.PI * (50.0 * tb + 60.0 * 0.03 * (1.0 - Math.Exp(-tb / 0.03))));
                    if (tb < 0.003) bo += 0.2 * Azar() * (1.0 - tb / 0.003);
                    double ru = 0.002 * Azar();   // el cuarto (un poco de ruido, distinto en cada canal)
                    L[i] = t + mL + bo + ru; R[i] = t + mR + bo + 0.002 * Azar();
                }
                Normaliza(L, R, Math.Pow(10.0, -6.0 / 20.0));
            }

            // LA VOZ: una vocal que canta (110 a 220 Hz, con vibrato; formantes que cambian cada 0,4 s) y una «s» cada 1,2 s (150 ms de ruido de 4 a 9 kHz)
            private static void Voz(int n, uint semilla, out double[] L, out double[] R)
            {
                sem = semilla;
                L = new double[n]; R = new double[n];
                double[][] formantes = { new[] { 730.0, 1090.0, 2440.0 }, new[] { 270.0, 2290.0, 3010.0 }, new[] { 530.0, 1840.0, 2480.0 }, new[] { 570.0, 840.0, 2410.0 }, new[] { 300.0, 870.0, 2240.0 } };
                double[] notas = { 110.0, 130.8, 146.8, 164.8, 196.0, 220.0 };
                RocolaOsBq hp1 = RocolaOsBq.PasoAlto(4000.0, 0.7071, Tasa), hp2 = RocolaOsBq.PasoAlto(4000.0, 0.7071, Tasa);
                RocolaOsBq lp1 = RocolaOsBq.PasoBajo(9000.0, 0.7071, Tasa), lp2 = RocolaOsBq.PasoBajo(9000.0, 0.7071, Tasa);
                double ph = 0, f0 = notas[0]; double[] fo = formantes[0];
                int sil = (int)(0.4 * Tasa), ese = (int)(1.2 * Tasa), dEse = (int)(0.15 * Tasa);
                double w = 2.0 * Math.PI / Tasa;
                for (int i = 0; i < n; i++)
                {
                    if (i % sil == 0) { f0 = notas[(int)((Azar() * 0.5 + 0.5) * 5.999)]; fo = formantes[(i / sil) % formantes.Length]; }
                    double t = (double)i / Tasa, f = f0 * (1.0 + 0.01 * Math.Sin(2.0 * Math.PI * 5.5 * t));
                    ph += w * f; if (ph > 2.0 * Math.PI) ph -= 2.0 * Math.PI;
                    int pos = i % ese;
                    double canta = pos < dEse + Tasa / 20 ? 0.0 : Math.Min(1.0, (pos - dEse - Tasa / 20) / (0.03 * Tasa));
                    double v = 0;
                    if (canta > 0)
                        for (int k = 1; k <= 25; k++)
                        {
                            double fk = k * f; if (fk > 5000.0) break;
                            double a = 0; for (int j = 0; j < 3; j++) { double d = (fk - fo[j]) / (80.0 + 0.05 * fo[j]); a += 1.0 / (1.0 + d * d) / (1 + j); }
                            v += a * Math.Sin(k * ph) / Math.Sqrt(k);
                        }
                    v *= 0.18 * canta;
                    double s = 0;
                    if (pos < dEse)
                    {
                        double e = 0.5 - 0.5 * Math.Cos(2.0 * Math.PI * pos / dEse);
                        s = 0.35 * e * lp2.Proc(lp1.Proc(hp2.Proc(hp1.Proc(Azar()))));
                    }
                    L[i] = v + s; R[i] = 0.95 * v + s + 0.0005 * Azar();
                }
                Normaliza(L, R, Math.Pow(10.0, -8.0 / 20.0));
            }

            private static void Normaliza(double[] L, double[] R, double pico)
            {
                double p = 0; for (int i = 0; i < L.Length; i++) { p = Math.Max(p, Math.Abs(L[i])); p = Math.Max(p, Math.Abs(R[i])); }
                if (p <= 0) return;
                double g = pico / p; for (int i = 0; i < L.Length; i++) { L[i] *= g; R[i] *= g; }
            }
            private static float[] Intercala(double[] L, double[] R, double g)
            {
                float[] e = new float[2 * L.Length];
                for (int i = 0; i < L.Length; i++) { e[2 * i] = (float)(g * L[i]); e[2 * i + 1] = (float)(g * R[i]); }
                return e;
            }

            private sealed class RocolaOsHuellaOrigen : ISampleProvider
            {
                private readonly float[] d; private int p; private readonly WaveFormat f;
                internal RocolaOsHuellaOrigen(float[] datos) { d = datos; f = WaveFormat.CreateIeeeFloatWaveFormat(Tasa, 2); }
                public WaveFormat WaveFormat { get { return f; } }
                System.Func<float[], int, int, int> lp_; public int Read(Span<float> destino) { return Puente.Lee(lp_ ??= Read, destino); }
                public int Read(float[] b, int o, int c) { int n = Math.Min(c, d.Length - p); if (n <= 0) return 0; Array.Copy(d, p, b, o, n); p += n; return n; }
            }
        }
    }
}
