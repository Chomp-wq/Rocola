// LA CUENTA DE CADA PIEZA DEL SONIDO (24-12-2026). Solo pruebas:
//   rocola-xp --prueba-son60 piezas MP3...     cada pieza SOLA con la cancion ya descomprimida, en lecturas de 25 ms como las del hilo de la musica: procesador del hilo (lo
//                                              mejor de 5, en ms por segundo de cancion y en us por lectura) y la huella de lo que saca (tiene que ser la misma antes y despues)
//   rocola-xp --prueba-son60 igual [MP3...]    los filtros en fila contra el bucle de antes, con senales dificiles (silencios, restos diminutos, -0, saltos, lecturas de tamano raro)
//   rocola-xp --prueba-son60 tarjeta SEG       el hilo de la tarjeta de verdad contra la ALSA «null» (al ritmo del reloj): procesador por segundo y veces que despierta
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using NAudio.Wave;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraSon60Prueba() { RocolaOsOrdenes.ConHilos("--prueba-son60", RocolaOsSon60Prueba.Corre); }

        private static class RocolaOsSon60Prueba
        {
            [StructLayout(LayoutKind.Sequential)] private struct Ts { public long S; public long N; }
            [DllImport("libc", EntryPoint = "clock_gettime")] private static extern int Cg(int reloj, out Ts t);
            private static double Cpu() { Ts t; return Cg(3, out t) == 0 ? t.S * 1000.0 + t.N / 1e6 : 0.0; }
            private const int Lectura = 1102 * 2, Vueltas = 5;

            internal static int Corre(string[] a)
            {
                if (a.Length >= 2 && a[0] == "piezas") { for (int i = 1; i < a.Length; i++) Piezas(a[i]); return 0; }
                if (a.Length >= 1 && a[0] == "igual") return Igual(a);
                if (a.Length == 2 && a[0] == "tarjeta") return Tarjeta(int.Parse(a[1], CultureInfo.InvariantCulture));
                Console.Error.WriteLine("uso: rocola-xp --prueba-son60 piezas MP3... | igual [MP3...] | tarjeta SEG");
                return 2;
            }

            private sealed class DeMemoria : ISampleProvider
            {
                private readonly float[] d; private int p;
                internal DeMemoria(float[] x, int tasa) { d = x; WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(tasa, 2); }
                public WaveFormat WaveFormat { get; }
                public int Read(Span<float> s) { int n = Math.Min(s.Length, d.Length - p); d.AsSpan(p, n).CopyTo(s); p += n; return n; }
            }
            private static float[] Entera(ISampleProvider s)
            {
                List<float> l = new List<float>(); float[] b = new float[Lectura]; int n;
                while ((n = s.Read(b, 0, b.Length)) > 0) l.AddRange(new ArraySegment<float>(b, 0, n));
                return l.ToArray();
            }
            private static string Hu(float[] x) { return Convert.ToHexString(SHA256.HashData(MemoryMarshal.AsBytes(x.AsSpan())), 0, 8).ToLowerInvariant(); }
            private static double tara;
            private static float[] Pasa(string nombre, float[] x, int tasa, Func<ISampleProvider, ISampleProvider> pieza)
            {
                double mejor = double.MaxValue; float[] sal = null;
                for (int v = 0; v < Vueltas; v++)
                {
                    ISampleProvider p = pieza(new DeMemoria(x, tasa));
                    float[] o = new float[x.Length + 8 * Lectura]; int q = 0, n;
                    long g0 = GC.GetAllocatedBytesForCurrentThread(); double c0 = Cpu();
                    while (q + Lectura <= o.Length && (n = p.Read(o, q, Lectura)) > 0) q += n;
                    mejor = Math.Min(mejor, Cpu() - c0); g0 = GC.GetAllocatedBytesForCurrentThread() - g0;
                    if (v == Vueltas - 1 && g0 > 200000) Console.WriteLine("      (" + nombre + " pide " + g0 / 1024 + " KB de memoria)");
                    Array.Resize(ref o, q);
                    if (sal != null && Hu(sal) != Hu(o)) Console.WriteLine("MAL  " + nombre + ": dos vueltas distintas");
                    sal = o;
                }
                Di(nombre, mejor - tara, x.Length / 2.0 / tasa, Hu(sal));
                return sal;
            }
            private static void Di(string nombre, double ms, double seg, string huella)
            {
                Console.WriteLine("PIEZA " + nombre.PadRight(34) + " ms_por_s=" + (ms / seg).ToString("0.000", CultureInfo.InvariantCulture) + " us_por_lectura=" + (ms * 25.0 / seg).ToString("0.0", CultureInfo.InvariantCulture) + " huella=" + huella);
            }

            private static void Piezas(string mp3)
            {
                Console.WriteLine("CANCION " + Path.GetFileName(mp3));
                float[] x = null; int tasa = 44100; double mejor = double.MaxValue;
                for (int v = 0; v < Vueltas; v++)
                {
                    double c0 = Cpu();
                    IAudioSource s = RocolaOsAbreParaMedir(mp3); tasa = s.WaveFormat.SampleRate;
                    float[] b = new float[Lectura]; int n; while ((n = s.Read(b, 0, b.Length)) > 0) { }
                    mejor = Math.Min(mejor, Cpu() - c0); s.Dispose();
                }
                { IAudioSource s = RocolaOsAbreParaMedir(mp3); x = Entera(s); s.Dispose(); }
                double seg = x.Length / 2.0 / tasa;
                Di("abrir y descomprimir", mejor, seg, Hu(x));
                tara = 0; double m0 = double.MaxValue;
                for (int v = 0; v < 9; v++) { ISampleProvider p = new DeMemoria(x, tasa); float[] o = new float[x.Length + 8 * Lectura]; int q = 0, n; double c0 = Cpu(); while ((n = p.Read(o, q, Lectura)) > 0) q += n; m0 = Math.Min(m0, Cpu() - c0); }
                tara = m0; Di("(la prueba sola: se descuenta)", tara, seg, "-");
                Pasa("entrada (sin efectos)", x, tasa, e => new RocolaOsPiezaEntrada(e, null, false));
                Pulso(x, tasa, true); Pulso(x, tasa, false);
                RocolaOsReceta ra = new RocolaOsReceta { Cadena = 'A', Tasa = tasa };
                float[] ya = Pasa("A graves al centro", x, tasa, e => RocolaOsNucleo(ra, e, 0));
                int[] curva = { 6, -4, 3, 1, -6, 2, 5, -3, 4, 8 };
                Pasa("A ecualizador 10 bandas estereo", ya, tasa, e => new RocolaOsEqDuenoPieza(e, null, false, curva) { Pide = () => curva });
                float[] yb = Pasa("B tramo del billar", x, tasa, e => RocolaOsNucleo(new RocolaOsReceta { Cadena = 'B', Tasa = tasa }, e, 0));
                float[] ye = Pasa("B ecualizador 10 bandas mono", yb, tasa, e => new RocolaOsEqDuenoPieza(e, null, true, curva) { Pide = () => curva });
                int[] otra = { 2, 0, 0, -5, 0, 7, 0, 0, -8, 3 }; int veces = 0;
                Pasa("B ecualizador moviendose", yb, tasa, e => { veces = 0; return new RocolaOsEqDuenoPieza(e, null, true, curva) { Pide = () => (++veces / 40) % 2 == 0 ? curva : otra }; });
                double pico = 0; foreach (float f in ye) pico = Math.Max(pico, Math.Abs(f));
                double g = -1.0 - 20.0 * Math.Log10(Math.Max(1e-6, pico));
                RocolaOsGolpes.ForzarCerca = false; RocolaOsGolpes.Forzar = true;
                foreach (double db in new[] { 0.0, 2.0, 4.0 })
                {
                    float[] yg = Pasa("B ganancia, golpes " + db.ToString("0", CultureInfo.InvariantCulture) + " dB", ye, tasa, e => Gana(e, g, db));
                    RocolaOsGananciaPieza gp = Gana(new DeMemoria(ye, tasa), g, db); gp.Read(new float[Lectura], 0, Lectura);
                    Pasa("B techo, golpes " + db.ToString("0", CultureInfo.InvariantCulture) + " dB", yg, tasa, e => new RocolaOsGolpesTecho(e, gp.Golpes));
                }
                Pasa("sala (sin nada puesto)", ye, tasa, e => new SalaLocal(e, null, 0.26f, false, false, 0, 0, 0));
                mejor = double.MaxValue; string hm = "";
                for (int v = 0; v < Vueltas; v++)
                {
                    BombaSonido bo = new BombaSonido(new DeMemoria(ye, tasa), 1000, 600);
                    float[] b = new float[Lectura]; int n; double c0 = Cpu(); while ((n = bo.Read(b, 0, b.Length)) > 0) { }
                    mejor = Math.Min(mejor, Cpu() - c0); bo.Dispose();
                }
                Di("bomba (la copia del que pide)", mejor, seg, "-");
                foreach (float[] m in new[] { x, yb })
                {
                    mejor = double.MaxValue;
                    for (int v = 0; v < Vueltas; v++)
                    {
                        RocolaOsMedidor med = new RocolaOsMedidor(tasa); double c0 = Cpu();
                        for (int o = 0; o < m.Length; o += RocolaOsMideBloque) med.Procesa(m, o, Math.Min(RocolaOsMideBloque, m.Length - o));
                        RocolaOsMedidaNueva mm = new RocolaOsMedidaNueva(); med.Cierra(mm); mejor = Math.Min(mejor, Cpu() - c0);
                        hm = BitConverter.DoubleToInt64Bits(mm.Lufs).ToString("x") + "/" + BitConverter.DoubleToInt64Bits(mm.TpDb).ToString("x");
                    }
                    Di(m == x ? "medidor (estereo)" : "medidor (mono)", mejor, seg, hm);
                }
            }
            private static RocolaOsGananciaPieza Gana(ISampleProvider e, double g, double db)
            {
                RocolaOsGananciaPieza p = new RocolaOsGananciaPieza(e, null, g); p.Golpes.Pon(db); return p;
            }

            // LO MISMO, BIT A BIT: cada senal por el bucle de antes y por el de ahora
            private static float[] Senal(int cual, int n, Random az)
            {
                float[] x = new float[2 * n]; double f = 0.01 + az.NextDouble() * 0.3; int corte = az.Next(n / 4, n / 2), vuelve = az.Next(n / 2, n);
                for (int i = 0; i < n; i++)
                {
                    float l = (float)(0.5 * Math.Sin(i * f) + 0.3 * (az.NextDouble() * 2 - 1)), r = (float)(0.4 * Math.Sin(i * f * 0.31) + 0.2 * (az.NextDouble() * 2 - 1));
                    if (cual == 1) r = l;                                                                   // mono
                    if (cual == 2 && i >= corte && i < vuelve) { l = 0f; r = 0f; }                          // silencio: las colas bajan hasta la limpieza
                    if (cual == 3 && i >= corte) { l = i < vuelve ? -0f : 0f; r = i < vuelve ? 0f : -0f; }  // -0 no es 0, bit a bit
                    if (cual == 4) { l *= 1e-15f; r *= 1e-14f; }                                            // restos diminutos todo el rato
                    if (cual == 5) { l *= 1e-29f; r = l; }
                    if (cual == 6 && i % 97 == 0) { l = 1f; r = -1f; }                                      // saltos
                    if (cual == 7) { l = i == corte ? 1f : 0f; r = 0f; }                                    // un solo golpe
                    x[2 * i] = l; x[2 * i + 1] = r;
                }
                return x;
            }
            private static float[] Efectos(float[] x, int tasa, int[] lecturas)
            {
                Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
                typeof(Form1).GetField("levelLock", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(f, new object());
                typeof(Form1).GetField("levelQ", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(f, new Queue<Lvl>());
                f.auroraAmount = 1f; RelojAuroraPrueba = () => 0.0;
                List<float> h = new List<float>();
                {
                    for (int o = 0, j = 0; o < x.Length; j++)
                    {
                        int c = Math.Min(lecturas[j % lecturas.Length], x.Length - o); f.ReportAudioBlock(x, o, c, tasa, 2); o += c;
                        while (f.levelQ.Count > 0) { Lvl l = f.levelQ.Dequeue(); h.Add(l.Lo); h.Add(l.Mid); h.Add(l.Hi); if (l.Esp != null) { foreach (float e in l.Esp) h.Add(e); f.ReturnLevelBuffer(l.Esp); } }
                        if (f.aurFinQ != null) while (f.aurFinQ.Count > 0) { LvlFino l = f.aurFinQ.Dequeue(); h.Add((float)l.At); foreach (float e in l.Esp) h.Add(e); f.AuroraFinaDevuelve(l.Esp); }
                    }
                    foreach (float e in f.specLp) h.Add(e); h.Add(f.fLp1); h.Add(f.fLp2); h.Add(f.limpiaPulso);
                    RelojAuroraPrueba = null; return h.ToArray();
                }
            }
            private static int Igual(string[] mp3)
            {
                int mal = 0, van = 0; Random az = new Random(60);
                for (int v = 0; v < 160; v++)
                {
                    int tasa = v % 3 == 0 ? 48000 : 44100; float[] x = Senal(v % 8, 20000, az);
                    int[] lee = new int[1 + az.Next(6)]; for (int j = 0; j < lee.Length; j++) lee[j] = v % 5 == 0 ? 1 + az.Next(3000) : v % 5 == 1 ? 2204 : 2 * (1 + az.Next(3000));
                    RocolaOsSonVectores.DeUno = true; float[] antes = Efectos(x, tasa, lee); RocolaOsSonVectores.DeUno = false; float[] ahora = Efectos(x, tasa, lee);
                    van++; if (Hu(antes) != Hu(ahora)) { mal++; Console.WriteLine("MAL  efectos, senal " + v % 8 + ", vuelta " + v + ": la primera distinta es la " + antes.AsSpan().CommonPrefixLength(ahora) + " de " + antes.Length); }
                }
                for (int j = 1; j < mp3.Length; j++)
                {
                    IAudioSource f = RocolaOsAbreParaMedir(mp3[j]); int tasa = f.WaveFormat.SampleRate; float[] x = Entera(f); f.Dispose();
                    RocolaOsSonVectores.DeUno = true; float[] antes = Efectos(x, tasa, new[] { Lectura }); RocolaOsSonVectores.DeUno = false; float[] ahora = Efectos(x, tasa, new[] { Lectura });
                    van++; if (Hu(antes) != Hu(ahora)) { mal++; Console.WriteLine("MAL  efectos, " + Path.GetFileName(mp3[j]) + ": la primera distinta es la " + antes.AsSpan().CommonPrefixLength(ahora) + " de " + antes.Length); }
                }
                Console.WriteLine((mal == 0 ? "BIEN" : "MAL") + "  los efectos (pulso y aurora): " + van + " senales, " + mal + " distintas"); int mal1 = mal; van = 0;
                for (int v = 0; v < 160; v++)
                {
                    float[] x = Senal(v % 8, 12000, az); int[] curva = new int[EcualizadorDueno.Bandas], otra = new int[EcualizadorDueno.Bandas];
                    int puestas = 1 + v % EcualizadorDueno.Bandas;
                    for (int j = 0; j < puestas; j++) { curva[az.Next(curva.Length)] = az.Next(-24, 25); otra[az.Next(curva.Length)] = az.Next(-24, 25); }
                    int lee = v % 4 == 0 ? 2204 : 2 * (1 + az.Next(1500)); int cambia = az.Next(1, 12); float[][] y = new float[2][];
                    for (int modo = 0; modo < 2; modo++)
                    {
                        RocolaOsSonVectores.DeUno = modo == 0; int veces = 0; float[] o = new float[x.Length + 2 * lee]; int q = 0, n;
                        RocolaOsEqDuenoPieza e = new RocolaOsEqDuenoPieza(new DeMemoria(x, v % 3 == 0 ? 48000 : 44100), null, true, curva) { Pide = () => (++veces / cambia) % 3 == 1 ? otra : curva };
                        while (q + lee <= o.Length && (n = e.Read(o, q, lee)) > 0) q += n;
                        Array.Resize(ref o, q); y[modo] = o;
                    }
                    RocolaOsSonVectores.DeUno = false; van++;
                    if (Hu(y[0]) != Hu(y[1])) { mal++; Console.WriteLine("MAL  ecualizador, senal " + v % 8 + ", vuelta " + v); }
                }
                Console.WriteLine((mal == mal1 ? "BIEN" : "MAL") + "  el ecualizador: " + van + " senales, " + (mal - mal1) + " distintas");
                int mal2 = mal; van = 0; SortedSet<int> formas = new SortedSet<int>();   // las entradas donde lo unico distinto es la forma de un «no es un numero»
                for (int n = 16; n <= 16384; n *= 2)
                    for (int vv = 0; vv < 11; vv++, van++)
                    {
                        int v = vv % 6; double[] x = new double[n + 8]; for (int i = 0; i < x.Length; i++) x[i] = vv == 1 ? 0.0 : vv == 2 ? -0.0 : vv == 3 && i > n / 3 ? 0.0 : (az.NextDouble() * 2 - 1) * (vv == 4 ? 1e-300 : 1.0);
                        if (vv == 6) for (int i = 0; i < n; i++) x[i] *= (i & 1) == 0 ? 1e-308 : (i & 3) == 1 ? 4.9e-321 : 1.0;                             // desnormales
                        if (vv == 7) for (int i = 0; i < n; i++) x[i] *= (i & 1) == 0 ? 1e300 : 1e-300;                                                        // enormes y diminutas
                        if (vv == 8) for (int i = 0; i < n; i++) x[i] = (i & 1) == 0 ? (i % 14 == 0 ? -0.0 : x[i] * 1e-3) : i % 10 == 1 ? -0.0 : x[i] * 1e-3;   // ceros con signo
                        if (vv == 9) { Array.Clear(x); x[0 + v] = 0.5; x[2 + v] = 1; x[n / 2 + 1 + v] = -1; }                                                   // impulsos
                        if (vv == 10) { x[6 + v] = double.PositiveInfinity; x[11 + v] = double.NaN; }                                                          // lo que no es un numero (en la cadena no entra: Mono lo deja en 0)
                        double[][] r = new double[2][];
                        for (int modo = 0; modo < 2; modo++)
                        {
                            RocolaOsSonVectores.DeUno = modo == 0; RocolaOsBillar2Fft f = new RocolaOsBillar2Fft(n);
                            double[] re = new double[n / 2 + 1], im = new double[n / 2 + 1], y = new double[n + 8]; f.Adelante(x, v, re, im); f.Atras(re, im, y, 7 - v);
                            List<double> t = new List<double>(re); t.AddRange(im); t.AddRange(y); r[modo] = t.ToArray();
                            if (modo == 1 && !MemoryMarshal.AsBytes(r[0].AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(r[1].AsSpan()))) formas.Add(vv);
                            if (modo == 1) foreach (double[] w in r) for (int i = 0; i < w.Length; i++) if (double.IsNaN(w[i])) w[i] = double.NaN;   // («no es un numero» tiene muchas formas y no significan nada: cual sale lo decide el compilador)
                        }
                        RocolaOsSonVectores.DeUno = false;
                        if (!MemoryMarshal.AsBytes(r[0].AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(r[1].AsSpan()))) { mal++; Console.WriteLine("MAL  la FFT del billar de " + n + ", vuelta " + vv); }
                    }
                Console.WriteLine((mal == mal2 ? "BIEN" : "MAL") + "  la FFT del billar, ida y vuelta: " + van + " senales, " + (mal - mal2) + " distintas (otra forma de NaN, solo en las entradas " + string.Join(" y ", formas) + ": 7 = pasa a infinito, 10 = trae NaN)"); mal2 = mal; van = 0;
                List<float[]> can = new List<float[]>(); for (int v = 0; v < 24; v++) can.Add(Senal(v % 8, 30000, az));
                for (int j = 1; j < mp3.Length; j++) { IAudioSource f = RocolaOsAbreParaMedir(mp3[j]); can.Add(Entera(f)); f.Dispose(); }
                foreach (float[] x0 in can)
                    for (int noche = 0; noche < 3; noche++, van++)
                    {
                        float[] x = x0; if (noche == 1 && van % 5 == 0) { x = (float[])x0.Clone(); x[x.Length / 3] = float.NaN; }
                        float[][] y = new float[2][]; int lee = van % 2 == 0 ? Lectura : 2 * (1 + az.Next(4000));
                        for (int modo = 0; modo < 2; modo++)
                        {
                            RocolaOsSonVectores.DeUno = modo == 0; float[] o = new float[x.Length + 2 * lee]; int q = 0, n, veces = 0;
                            RocolaOsBillar2Params pa = new RocolaOsBillar2Params { BajoVirtual = van % 7 != 6, MonoBandas = van % 11 == 10, NocheHz = noche > 0 ? 120 : 0, NocheForma = van / 3 % 2, BajoModo = van / 6 % 2 };
                            ISampleProvider p = new RocolaOsBillar2Tramo(new DeMemoria(x, 44100), RocolaOsBillar2Diseno.Para(44100, pa), van % 4 == 3, noche == 0 ? null : noche == 1 ? () => 1.0 : () => Math.Min(1.0, ++veces * 0.07), van % 3 == 2 ? () => 4.0 : null, false);
                            while (q + lee <= o.Length && (n = p.Read(o, q, lee)) > 0) q += n;
                            Array.Resize(ref o, q); y[modo] = o;
                        }
                        RocolaOsSonVectores.DeUno = false;
                        if (Hu(y[0]) != Hu(y[1])) { mal++; Console.WriteLine("MAL  el tramo del billar, senal " + van / 3 + ", noche " + noche + ": la primera distinta es la " + y[0].AsSpan().CommonPrefixLength(y[1]) + " de " + y[0].Length); }
                    }
                Console.WriteLine((mal == mal2 ? "BIEN" : "MAL") + "  el tramo del billar (de dia, de noche y en la rampa): " + van + " senales, " + (mal - mal2) + " distintas");
                mal2 = mal; van = 0; RocolaOsMedidaVectores.Cuenta = true; RocolaOsMedidaVectores.Miradas = RocolaOsMedidaVectores.Hechas = 0;
                foreach (float[] x in can)
                {
                    string[] h = new string[2]; van++;
                    for (int modo = 0; modo < 2; modo++)
                    {
                        RocolaOsSonVectores.DeUno = modo == 0; RocolaOsMedidor med = new RocolaOsMedidor(44100); int trozo = van % 3 == 0 ? RocolaOsMideBloque : 2 * (1 + az.Next(3000));
                        for (int o = 0; o < x.Length; o += trozo) med.Procesa(x, o, Math.Min(trozo, x.Length - o));
                        RocolaOsMedidaNueva mm = new RocolaOsMedidaNueva(); med.Cierra(mm);
                        h[modo] = BitConverter.DoubleToInt64Bits(mm.Lufs) + " " + BitConverter.DoubleToInt64Bits(mm.TpDb) + " " + BitConverter.DoubleToInt64Bits(mm.PicoDb) + " " + BitConverter.DoubleToInt64Bits(mm.Lra) + " " + (mm.Tercios == null ? "-" : Hu(mm.Tercios)) + " " + Hu(mm.PicosEq);
                    }
                    RocolaOsSonVectores.DeUno = false;
                    if (h[0] != h[1]) { mal++; Console.WriteLine("MAL  el medidor, senal " + van + ": " + h[0] + " y " + h[1]); }
                }
                RocolaOsMedidaVectores.Cuenta = false;
                Console.WriteLine((mal == mal2 ? "BIEN" : "MAL") + "  el medidor: " + van + " senales, " + (mal - mal2) + " distintas (de los trozos de ocho se calculo el " + (100.0 * RocolaOsMedidaVectores.Hechas / Math.Max(1, RocolaOsMedidaVectores.Miradas)).ToString("0.0", CultureInfo.InvariantCulture) + " %)");
                mal2 = mal; van = 0;
                for (int v = 0; v < 120; v++, van++)
                {
                    float[] x = Senal(v % 8, 3000, az), a = (float[])x.Clone(), b = (float[])x.Clone(); double db = v % 4 == 0 ? 0.0 : az.NextDouble() * 4;
                    RocolaOsGolpes.ForzarCerca = false; RocolaOsGolpes.Forzar = true; if (v % 13 == 0) { a[777] = b[777] = float.NaN; }
                    foreach (float[] y in new[] { a, b })
                    {
                        RocolaOsSonVectores.DeUno = y == a; RocolaOsGananciaPieza p = Gana(new DeMemoria(y, 44100), v % 3 - 1.0, db); float[] o = new float[y.Length + 4000]; int q = 0, n, lee = 2 * (1 + v * 7);
                        while (q + lee <= o.Length && (n = p.Read(o, q, lee)) > 0) q += n;
                        Array.Copy(o, y, y.Length);
                    }
                    RocolaOsSonVectores.DeUno = false; if (Hu(a) != Hu(b)) { mal++; Console.WriteLine("MAL  la ganancia con golpes, vuelta " + v); }
                    BombaSonido bo = new BombaSonido(new DeMemoria(x, 44100), 200 + v, 600); float[] s = new float[x.Length + 4000]; int w = 0, m, pide = 1 + v * 31; while (w + pide <= s.Length && (m = bo.Read(s, w, pide)) > 0) w += m; bo.Dispose();
                    if (w != x.Length || Hu(x) != Hu(s.AsSpan(0, w).ToArray())) { mal++; Console.WriteLine("MAL  la bomba, vuelta " + v + ": " + w + " de " + x.Length); }
                }
                Console.WriteLine((mal == mal2 ? "BIEN" : "MAL") + "  la ganancia, los golpes y la bomba: " + van + " vueltas, " + (mal - mal2) + " distintas");
                int malT = SalidaNueva.PruebaIguales(600, az); mal += malT;
                Console.WriteLine((malT == 0 ? "BIEN" : "MAL") + "  el hilo de la tarjeta (fuentes, volumen, ultimos 20 s, tramado): 600 periodos, " + malT + " distintos");
                return mal == 0 ? 0 : 1;
            }

            // EL PULSO y la aurora: lo que hace el hilo de la musica con cada lectura para los efectos
            private static void Pulso(float[] x, int tasa, bool aurora)
            {
                double mejor = double.MaxValue; string hu = "";
                for (int v = 0; v < Vueltas; v++)
                {
                    Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
                    typeof(Form1).GetField("levelLock", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(f, new object());
                    typeof(Form1).GetField("levelQ", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(f, new Queue<Lvl>());
                    f.auroraAmount = aurora ? 1f : 0f;
                    using (IncrementalHash h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
                    {
                        double t = 0;
                        for (int o = 0; o < x.Length; o += Lectura)
                        {
                            double c0 = Cpu();
                            f.ReportAudioBlock(x, o, Math.Min(Lectura, x.Length - o), tasa, 2);
                            t += Cpu() - c0;
                            while (f.levelQ.Count > 0) { Lvl l = f.levelQ.Dequeue(); Pon(h, l.Lo); Pon(h, l.Mid); Pon(h, l.Hi); if (l.Esp != null) { foreach (float e in l.Esp) Pon(h, e); f.ReturnLevelBuffer(l.Esp); } }
                            if (f.aurFinQ != null) while (f.aurFinQ.Count > 0) { LvlFino l = f.aurFinQ.Dequeue(); foreach (float e in l.Esp) Pon(h, e); f.AuroraFinaDevuelve(l.Esp); }
                        }
                        hu = Convert.ToHexString(h.GetHashAndReset(), 0, 8).ToLowerInvariant();
                        mejor = Math.Min(mejor, t);
                    }
                }
                Di(aurora ? "pulso y aurora" : "pulso sin aurora", mejor, x.Length / 2.0 / tasa, hu);
            }
            private static void Pon(IncrementalHash h, float v) { Span<byte> b = stackalloc byte[4]; BitConverter.TryWriteBytes(b, v); h.AppendData(b); }

            // EL HILO DE LA TARJETA de verdad, sin tarjeta: una fuente a 44,1 kHz en coma flotante que se rellena como la de la rocola
            private static int Tarjeta(int seg)
            {
                SalidaNueva.PcmFijo = "null";
                if (!SalidaNueva.Arranca(5000)) { Console.WriteLine("MAL  la salida no abre: " + SalidaNueva.Motivo); return 1; }
                SalidaNueva.AnilloReserva();
                WaveFormat wf = WaveFormat.CreateIeeeFloatWaveFormat(44100, 2);
                SalidaNuevaCliente c = SalidaNueva.Abre("prueba", wf, 882, 25);
                Random az = new Random(60); byte[] b = new byte[882 * 8]; float[] fl = new float[1764];
                string sch = "/proc/self/task/" + SalidaNueva.MotorTid + "/schedstat", est = "/proc/self/task/" + SalidaNueva.MotorTid + "/status";
                long[] ini = null; long t0 = 0; long fase = 0;
                long fin = Environment.TickCount64 + 1000 + seg * 1000L;
                while (Environment.TickCount64 < fin)
                {
                    while (c.Libres() >= 882)
                    {
                        for (int i = 0; i < 882; i++, fase++) { fl[2 * i] = (float)(0.4 * Math.Sin(fase * 0.05) + 0.1 * (az.NextDouble() - 0.5)); fl[2 * i + 1] = fl[2 * i]; }
                        Buffer.BlockCopy(fl, 0, b, 0, b.Length); c.Escribe(b, b.Length);
                    }
                    if (ini == null && Environment.TickCount64 >= fin - seg * 1000L) { ini = Cuenta(sch, est); t0 = Environment.TickCount64; }
                    Thread.Sleep(10);
                }
                long[] ya = Cuenta(sch, est); double s = (Environment.TickCount64 - t0) / 1000.0;
                Console.WriteLine("TARJETA ms_por_s=" + ((ya[0] - ini[0]) / 1e6 / s).ToString("0.000", CultureInfo.InvariantCulture) + " despierta_por_s=" + ((ya[1] - ini[1]) / s).ToString("0.0", CultureInfo.InvariantCulture)
                    + " quitado_por_s=" + ((ya[2] - ini[2]) / s).ToString("0.0", CultureInfo.InvariantCulture) + " cortes=" + c.Cortes + " xruns=" + SalidaNueva.Xruns);
                SalidaNueva.Para();
                return 0;
            }
            private static long[] Cuenta(string sch, string est)
            {
                long[] r = new long[3];
                r[0] = long.Parse(File.ReadAllText(sch).Split(' ')[0], CultureInfo.InvariantCulture);
                foreach (string l in File.ReadAllLines(est))
                    if (l.StartsWith("voluntary_ctxt", StringComparison.Ordinal)) r[1] = long.Parse(l.Substring(l.IndexOf(':') + 1).Trim(), CultureInfo.InvariantCulture);
                    else if (l.StartsWith("nonvoluntary_ctxt", StringComparison.Ordinal)) r[2] = long.Parse(l.Substring(l.IndexOf(':') + 1).Trim(), CultureInfo.InvariantCulture);
                return r;
            }
        }
    }
}
