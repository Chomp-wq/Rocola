// ROCOLA OS (la 55, encargo PH: la medida de canciones mas ligera; HUECOS1 un canal en la B, HUECOS2 las FFT con vectores): LAS PRUEBAS QUE SE
// COMPARAN ENTRE DOS PROGRAMAS. Este archivo va tal cual en el programa de antes (la base, sin nada mas) y en el de ahora: las mismas ordenes
// tienen que dar LAS MISMAS LINEAS (bit a bit: cada numero va como sus bits o dentro de un SHA-256). Nada aqui elige «lo nuevo» o «lo de antes»:
// el programa no tiene ningun interruptor para eso.
//   rocola-xp --prueba-medida-ligera fft              las FFT de la medida (RocolaOsFft.Hace) de 2 a 65 536 puntos y las del billar (la compleja
//                                                     sin escala, Adelante y Atras de RocolaOsBillar2Fft) de 16 a 65 536, ida y vuelta, con
//                                                     entradas fijas (al azar con semilla, solo reales, chicas con ceros con signo, impulsos,
//                                                     desnormales, enormes, infinitos y NaN): la huella SHA-256 de lo que sale, por largo
//   ... medidor                                       el medidor (RocolaOsMedidor) con senales inventadas: mono siempre, estereo siempre, mono que
//                                                     pasa a estereo en cuadros dificiles (1, 255, 256, 4095, 4096, 8192 + 17, 3 s...), solo un
//                                                     cero con otro signo, silencio y despues mono y estereo, ruido apenas sobre la puerta del corte
//                                                     de agudos, un escalon del derecho justo en el cambio; a 44,1 y 48 kHz; en trozos de 8192, 3002 y
//                                                     2 muestras; con las sondas en vectores y en la escalar: la huella de todo lo medido
//   ... renglon A|B MP3...                            la medida entera de cada cancion (RocolaOsMideCancion sin ficha: la primera pasada con lo
//                                                     crudo, y la segunda si la pide): el renglon de rocola_medida_nueva.txt y el de la ficha (sin
//                                                     la hora) y los bits de lo medido
//   ... huella MP3...                                 lo que SE OYE con el modo billar (la B para sonar: a 44,1 kHz, el bajo virtual de fabrica, el
//                                                     EQ del dueno -memoria del billar- que cambia a media cancion y la ganancia) en trozos de 8192 y
//                                                     3001: SHA-256; y la B de la medida (sin EQ ni ganancia)
//   ... costo A|B MP3...                              procesador del hilo (CLOCK_THREAD_CPUTIME_ID), lo mejor de 3: la medida entera de cada cancion
//                                                     (ms y ms por segundo de musica), la cadena sola y el medidor solo (ms por segundo)
//   ... fftcosto                                      procesador del hilo de las FFT solas (lo mejor de 7)
// Con ROCOLA_OS=1, ROCOLA_DATOS en una carpeta vacia (los ajustes de fabrica: el billar con su bajo virtual) y ROCOLA_PANTALLA=fuera:64x64.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using NAudio.Wave;

namespace Rocola
{
    public partial class Form1
    {
        private static class RocolaOsMedidaLigeraPrueba
        {
            [StructLayout(LayoutKind.Sequential)] private struct Ts { public long S; public long N; }
            [DllImport("libc", EntryPoint = "clock_gettime")] private static extern int Cg(int reloj, out Ts t);
            private static double Cpu() { Ts t; return Cg(3, out t) == 0 ? t.S * 1000.0 + t.N / 1e6 : 0.0; }   // (el procesador de ESTE hilo, ms)
            private static string N(double v, string f) { return v.ToString(f, CultureInfo.InvariantCulture); }
            private static string Hex(byte[] h) { return Convert.ToHexString(h).ToLowerInvariant(); }

            internal static int Corre(string[] a)
            {
                if (a.Length == 1 && a[0] == "fft") return Fft();
                if (a.Length == 1 && a[0] == "medidor") return Medidor();
                if (a.Length >= 3 && a[0] == "renglon") { for (int i = 2; i < a.Length; i++) Renglon(a[i], a[1][0]); return 0; }
                if (a.Length >= 2 && a[0] == "huella") { for (int i = 1; i < a.Length; i++) Huella(a[i]); return 0; }
                if (a.Length >= 3 && a[0] == "costo") { for (int i = 2; i < a.Length; i++) Costo(a[i], a[1][0]); return 0; }
                if (a.Length == 1 && a[0] == "fftcosto") return FftCosto();
                if (a.Length >= 2 && a[0] == "memoria") return Memoria(a);
                Console.Error.WriteLine("uso: rocola-xp --prueba-medida-ligera fft | medidor | renglon A|B MP3... | huella MP3... | costo A|B MP3... | fftcosto | memoria MP3...");
                return 2;
            }

            // ---------------------------------------------------------------- las FFT
            private static void Pon(IncrementalHash h, double[] x) { byte[] b = new byte[x.Length * 8]; Buffer.BlockCopy(x, 0, b, 0, b.Length); h.AppendData(b); }
            // la entrada v de largo n (determinista)
            private static void Entrada(int v, int n, int semilla, double[] re, double[] im)
            {
                Random az = new Random(semilla * 31 + v);
                for (int k = 0; k < n; k++)
                {
                    double a = az.NextDouble() * 2 - 1, b = az.NextDouble() * 2 - 1;
                    switch (v)
                    {
                        case 0: re[k] = a; im[k] = b; break;                                            // al azar
                        case 1: re[k] = a; im[k] = 0.0; break;                                          // solo real (la de la medida)
                        case 2: re[k] = a * 1e-3; im[k] = (k % 5 == 0) ? -0.0 : b * 1e-3; if (k % 7 == 0) re[k] = -0.0; break;   // chicas, ceros con signo
                        case 3: re[k] = k == 1 ? 1.0 : (k == 0 ? 0.5 : 0.0); im[k] = k == n / 2 ? -1.0 : 0.0; break;            // impulsos
                        case 4: re[k] = a * 1e-308; im[k] = (k & 1) == 0 ? b * 4.9e-324 * 1000 : b; break;                       // desnormales
                        case 5: re[k] = a * 1e300; im[k] = b * 1e-300; break;                           // enormes (pasan a infinito) y diminutas
                        default: re[k] = a; im[k] = b; if (k == 3 % n) re[k] = double.PositiveInfinity; if (n > 4 && k == 5 % n) im[k] = double.NaN; break;   // infinito y NaN
                    }
                }
            }
            internal static int Fft()
            {
                const int Variantes = 7;
                using (IncrementalHash todo = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
                {
                    for (int n = 2; n <= 1 << 16; n <<= 1)
                    {
                        using (IncrementalHash hm = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
                        using (IncrementalHash hb = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
                        {
                            for (int v = 0; v < Variantes; v++)
                            {
                                double[] r0 = new double[n], i0 = new double[n];
                                Entrada(v, n, n, r0, i0);
                                for (int inv = 0; inv < 2; inv++)
                                {
                                    double[] r = (double[])r0.Clone(), m = (double[])i0.Clone();
                                    RocolaOsFft.Hace(r, m, inv == 1);
                                    Pon(hm, r); Pon(hm, m);
                                }
                                if (n >= 8)
                                {   // la del billar de N = 2n (H = n): la compleja sin escala (el bajo virtual), Adelante y Atras (el FIR)
                                    RocolaOsBillar2Fft f = new RocolaOsBillar2Fft(2 * n);
                                    for (int inv = 0; inv < 2; inv++)
                                    {
                                        double[] r = (double[])r0.Clone(), m = (double[])i0.Clone();
                                        f.ComplejaSinEscala(r, m, inv == 1);
                                        Pon(hb, r); Pon(hb, m);
                                    }
                                    double[] x = new double[2 * n];
                                    for (int k = 0; k < n; k++) { x[2 * k] = r0[k]; x[2 * k + 1] = i0[k]; }
                                    double[] re = new double[n + 1], im = new double[n + 1], y = new double[2 * n + 3];
                                    f.Adelante(x, 0, re, im); Pon(hb, re); Pon(hb, im);
                                    f.Atras(re, im, y, 3); Pon(hb, y);
                                }
                            }
                            byte[] a = hm.GetHashAndReset(), b = hb.GetHashAndReset();
                            todo.AppendData(a); todo.AppendData(b);
                            Console.WriteLine("FFT n=" + n + " medida=" + Hex(a) + (n >= 8 ? " billar(N=" + (2 * n) + ")=" + Hex(b) : ""));
                        }
                    }
                    Console.WriteLine("FFT todas=" + Hex(todo.GetHashAndReset()));
                }
                return 0;
            }

            // ---------------------------------------------------------------- el medidor solo
            // una senal estereo inventada: «musica» (tonos que cambian, ruido, un bombo) en L; R igual a L hasta el cuadro 'desde' (despues, otra mezcla)
            private static float[] Senal(int tasa, double seg, int desde, int tipo)
            {
                int cuadros = (int)(tasa * seg);
                float[] x = new float[cuadros * 2];
                Random az = new Random(tasa + tipo * 7 + desde);
                double f1 = 110, f2 = 523.25, f3 = 3520, ph1 = 0, ph2 = 0, ph3 = 0, ruido = 0;
                for (int i = 0; i < cuadros; i++)
                {
                    double t = (double)i / tasa;
                    if (i % (tasa / 2) == 0) { f1 = 55 + az.Next(200); f2 = 300 + az.Next(1500); f3 = 2000 + az.Next(14000); }
                    ph1 += 2 * Math.PI * f1 / tasa; ph2 += 2 * Math.PI * f2 / tasa; ph3 += 2 * Math.PI * f3 / tasa;
                    double env = 0.5 + 0.5 * Math.Sin(2 * Math.PI * 0.3 * t);
                    ruido = 0.9 * ruido + 0.1 * (az.NextDouble() * 2 - 1);
                    double bombo = (i % (tasa / 2)) < tasa / 20 ? Math.Sin(2 * Math.PI * 60 * t) * Math.Exp(-(i % (tasa / 2)) * 40.0 / tasa) : 0;
                    double l = 0.3 * Math.Sin(ph1) * env + 0.2 * Math.Sin(ph2) + 0.05 * Math.Sin(ph3) + 0.1 * ruido + 0.5 * bombo;
                    if (tipo == 1 && t < 2.0) l = 0;                 // silencio al principio
                    if (tipo == 2 && i % 9000 < 3) l = 1.4 * Math.Sign(l == 0 ? 1 : l);   // picos que pasan de 0 dBFS
                    float fl = (float)l, fr = fl;
                    if (desde >= 0 && i >= desde) fr = (float)(0.6 * l + 0.25 * Math.Sin(ph2 * 1.5) + 0.1 * (az.NextDouble() - 0.5));
                    x[2 * i] = fl; x[2 * i + 1] = fr;
                }
                if (tipo == 3)
                {   // un solo cero con otro signo en R (el resto igual): por enteros es «distinto» (pasa a la cuenta de los dos canales)
                    for (int i = desde < 0 ? cuadros / 3 : desde; i < cuadros; i++) { x[2 * i + 1] = x[2 * i]; }
                    int c = cuadros / 2; x[2 * c] = 0f; x[2 * c + 1] = -0f;
                }
                if (tipo == 4)
                {   // ruido muy bajo (unos -59 dBFS): cada FFT queda apenas sobre la puerta de «hay musica» del corte de agudos (-60 dBFS con los dos
                    // canales): la energia del derecho cuenta para decidir si esa FFT da su corte
                    Random r4 = new Random(tasa + desde);
                    for (int i = 0; i < cuadros; i++)
                    {
                        float l = (float)((r4.NextDouble() * 2 - 1) * 2.05e-3);
                        x[2 * i] = l; x[2 * i + 1] = desde >= 0 && i >= desde ? (float)((r4.NextDouble() * 2 - 1) * 2.05e-3) : l;
                    }
                }
                if (tipo == 5 && desde > 0)
                {   // un escalon de +0,95 a -0,95 en R JUSTO en el cambio (L sigue en +0,95): el pico real de R sale de una ventana con cuadros de antes
                    // del cambio (la historia del sobremuestreo que el derecho toma del izquierdo)
                    for (int i = Math.Max(0, desde - 12); i < Math.Min(cuadros, desde + 12); i++) { x[2 * i] = 0.95f; x[2 * i + 1] = i < desde ? 0.95f : -0.95f; }
                }
                return x;
            }
            private static void PonMedida(IncrementalHash h, StringBuilder sb, RocolaOsMedidaNueva m)
            {
                sb.Clear();
                sb.Append(BitConverter.DoubleToInt64Bits(m.Segundos)).Append(' ').Append(BitConverter.DoubleToInt64Bits(m.Lufs)).Append(' ')
                  .Append(BitConverter.DoubleToInt64Bits(m.TpDb)).Append(' ').Append(BitConverter.DoubleToInt64Bits(m.PicoDb)).Append(' ')
                  .Append(BitConverter.DoubleToInt64Bits(m.Lra)).Append(' ').Append(BitConverter.SingleToInt32Bits(m.CorteHz)).Append(' ')
                  .Append(BitConverter.SingleToInt32Bits(m.InicioUtil)).Append(' ').Append(BitConverter.SingleToInt32Bits(m.FinUtil));
                if (m.Tercios != null) foreach (float v in m.Tercios) sb.Append(',').Append(BitConverter.SingleToInt32Bits(v)); else sb.Append(",null");
                if (m.PicosEq != null) foreach (float v in m.PicosEq) sb.Append(';').Append(BitConverter.SingleToInt32Bits(v)); else sb.Append(";null");
                h.AppendData(Encoding.ASCII.GetBytes(sb.ToString()));
            }
            internal static int Medidor()
            {
                int[] cambios = { -1, 0, 1, 255, 256, 257, 4095, 4096, 4097, 8192 + 17, 12289, 44100 * 3 + 17, 44100 * 4 - 1 };
                StringBuilder sb = new StringBuilder();
                using (IncrementalHash todo = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
                {
                    foreach (int tasa in new[] { 44100, 48000 })
                        for (int tipo = 0; tipo < 6; tipo++)
                            foreach (int desde in cambios)
                            {
                                if (tipo == 3 && desde > 0 && desde < 1000) continue;
                                float[] x = Senal(tasa, tipo == 4 ? 6.5 : 4.0, desde, tipo);
                                using (IncrementalHash h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
                                {
                                    foreach (int trozo in new[] { 8192, 3002, 2 })
                                        for (int vec = 0; vec < 2; vec++)
                                        {
                                            if (trozo == 2 && vec == 1) continue;
                                            bool antes = RocolaOsMedidor.SinVectores;
                                            RocolaOsMedidor.SinVectores = vec == 1;
                                            try
                                            {
                                                RocolaOsMedidor med = new RocolaOsMedidor(tasa);
                                                for (int o = 0; o < x.Length; o += trozo) med.Procesa(x, o, Math.Min(trozo, x.Length - o));
                                                RocolaOsMedidaNueva m = new RocolaOsMedidaNueva();
                                                med.Cierra(m);
                                                PonMedida(h, sb, m);
                                                if (trozo == 8192 && vec == 0) Console.WriteLine("MEDIDOR tasa=" + tasa + " tipo=" + tipo + " desde=" + desde + " lufs=" + N(m.Lufs, "0.000000") + " tp=" + N(m.TpDb, "0.000000") + " lra=" + N(m.Lra, "0.000"));
                                            }
                                            finally { RocolaOsMedidor.SinVectores = antes; }
                                        }
                                    byte[] r = h.GetHashAndReset(); todo.AppendData(r);
                                    Console.WriteLine("MEDIDORHUELLA tasa=" + tasa + " tipo=" + tipo + " desde=" + desde + " sha=" + Hex(r));
                                }
                            }
                    Console.WriteLine("MEDIDOR todas=" + Hex(todo.GetHashAndReset()));
                }
                return 0;
            }

            // ---------------------------------------------------------------- la medida entera de una cancion
            private static void Renglon(string mp3, char cad)
            {
                RocolaOsFicha f;
                RocolaOsMedidaNueva m = RocolaOsMideCancion(mp3, cad, 0, null, null, out f);
                if (m == null) { Console.WriteLine("RENGLON" + cad + " " + Path.GetFileName(mp3) + " null"); return; }
                m.Unix = 0;
                StringBuilder sb = new StringBuilder();
                RocolaOsMedidaTabla.Renglon(sb, m);
                string r = sb.ToString().TrimEnd('\n');
                sb.Clear();
                sb.Append("lufs=").Append(BitConverter.DoubleToInt64Bits(m.Lufs)).Append(" tp=").Append(BitConverter.DoubleToInt64Bits(m.TpDb))
                  .Append(" pico=").Append(BitConverter.DoubleToInt64Bits(m.PicoDb)).Append(" lra=").Append(BitConverter.DoubleToInt64Bits(m.Lra))
                  .Append(" seg=").Append(BitConverter.DoubleToInt64Bits(m.Segundos)).Append(" corte=").Append(BitConverter.SingleToInt32Bits(m.CorteHz))
                  .Append(" util=").Append(BitConverter.SingleToInt32Bits(m.InicioUtil)).Append('/').Append(BitConverter.SingleToInt32Bits(m.FinUtil)).Append(" tercios=");
                if (m.Tercios != null) foreach (float v in m.Tercios) sb.Append(BitConverter.SingleToInt32Bits(v)).Append(','); else sb.Append("null");
                sb.Append(" picoseq=");
                if (m.PicosEq != null) foreach (float v in m.PicosEq) sb.Append(BitConverter.SingleToInt32Bits(v)).Append(','); else sb.Append("null");
                string bits = sb.ToString();
                string ficha = "-";
                if (f != null) { f.Unix = 0; StringBuilder fb = new StringBuilder(); f.Renglon(fb); ficha = fb.ToString().TrimEnd('\n'); }
                Console.WriteLine("RENGLON" + cad + " " + Path.GetFileName(mp3) + " medida=«" + r + "»");
                Console.WriteLine("BITS" + cad + " " + Path.GetFileName(mp3) + " " + bits);
                Console.WriteLine("FICHA" + cad + " " + Path.GetFileName(mp3) + " «" + ficha + "»");
            }

            // ---------------------------------------------------------------- lo que se oye con el modo billar (la B para sonar) y la B de la medida
            private static void Huella(string mp3)
            {
                foreach (int trozo in new[] { 8192, 3001 })
                    for (int midiendo = 0; midiendo < 2; midiendo++)
                    {
                        IAudioSource s = RocolaOsAbreParaMedir(mp3);
                        if (s == null) { Console.WriteLine("HUELLAB " + Path.GetFileName(mp3) + " no abre"); return; }
                        try
                        {
                            RocolaOsReceta r = new RocolaOsReceta { Cadena = 'B', Ruta = mp3, Tasa = s.WaveFormat.SampleRate, Midiendo = midiendo == 1 };
                            ISampleProvider x = RocolaOsA441Pon(s, r, false);
                            x = r.Anota(new RocolaOsPiezaEntrada(x, null, false));
                            x = RocolaOsNucleo(r, x, 0);
                            long cuenta = 0;
                            if (midiendo == 0)
                            {
                                int[] plano = new int[EcualizadorDueno.Bandas], curva = new int[EcualizadorDueno.Bandas];
                                curva[0] = 10; curva[2] = -6; curva[4] = 8; curva[7] = 12; curva[9] = -10;
                                RocolaOsEqDuenoPieza e = r.Anota(new RocolaOsEqDuenoPieza(x, null, true, plano));
                                e.Pide = delegate () { return cuenta < 200000 ? plano : (cuenta < 700000 ? curva : (cuenta < 1000000 ? plano : curva)); };
                                x = r.Anota(new RocolaOsGananciaPieza(e, null, -4));
                            }
                            float[] b = new float[trozo];
                            byte[] by = new byte[trozo * 4];
                            using (IncrementalHash h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
                            {
                                int n; long total = 0;
                                while ((n = x.Read(b, 0, b.Length)) > 0) { Buffer.BlockCopy(b, 0, by, 0, n * 4); h.AppendData(by, 0, n * 4); total += n; cuenta = total; }
                                Console.WriteLine((midiendo == 0 ? "HUELLAB " : "HUELLABMIDE ") + Path.GetFileName(mp3) + " trozo=" + trozo + " tasa=" + r.Tasa + " muestras=" + total + " sha=" + Hex(h.GetHashAndReset()));
                            }
                        }
                        finally { s.Dispose(); }
                    }
            }

            // ---------------------------------------------------------------- la memoria pedida por cancion (GC.GetAllocatedBytesForCurrentThread)
            private static long Pedidos() { return GC.GetAllocatedBytesForCurrentThread(); }
            private static int Memoria(string[] a)
            {
                byte[] b = new byte[65536];
                int mal = 0;
                for (int i = 0; i < 2; i++) { using (Mp3FileReader r = new Mp3FileReader(a[1])) while (r.Read(b, 0, b.Length) > 0) { } }   // (calienta: lo estatico y el JIT)
                { RocolaOsFicha fc; RocolaOsMideCancion(a[1], 'A', 0, null, null, out fc); }
                for (int i = 1; i < a.Length; i++)
                {
                    string n = Path.GetFileName(a[i]);
                    long m0 = Pedidos(); long cuadros = 0;
                    Mp3FileReader r = new Mp3FileReader(a[i]);
                    long abre = Pedidos() - m0;
                    double c0 = Cpu(); m0 = Pedidos();
                    while (r.Read(b, 0, b.Length) > 0) { }
                    long lee = Pedidos() - m0; double leeMs = Cpu() - c0;
                    cuadros = r.Length / r.WaveFormat.BlockAlign / 1152;
                    r.Dispose();
                    int cabeceras; string mal1 = Cuadros(a[i], out cabeceras);
                    bool poca = cabeceras > 128 || lee <= (long)cabeceras * 4 * 900 + 30000;
                    if (mal1 != null || !poca) mal++;
                    bool indice = abre <= cuadros * 12 + 200000;   // (el indice en numeros y sin leer la portada: antes ~55 bytes por cuadro y la etiqueta entera)
                    if (!indice) mal++;
                    Console.WriteLine((indice ? "BIEN " : "MAL ") + "ABRE " + n + " bytes=" + abre + " cuadros=" + cuadros);
                    Console.WriteLine((mal1 == null && poca ? "BIEN " : "MAL ") + "CUADROS " + n + " cabeceras=" + cabeceras + " lee_bytes=" + lee + (mal1 == null ? " iguales a los de NAudio y los 3 de antes intactos" : " " + mal1));
                    c0 = Cpu(); m0 = Pedidos();
                    RocolaOsFicha f; RocolaOsMedidaNueva m = RocolaOsMideCancion(a[i], 'A', 0, null, null, out f);
                    long med = Pedidos() - m0; double medMs = Cpu() - c0;
                    Console.WriteLine("MEMORIA " + n + " cuadros=" + cuadros + " abre_bytes=" + abre + " lee_bytes=" + lee + " lee_ms=" + N(leeMs, "0") + " medida_bytes=" + med + " medida_ms=" + N(medMs, "0") + (m == null ? " (sin medida)" : ""));
                }
                if (!Marcos(a[1])) mal++;
                return mal > 0 ? 1 : 0;
            }
            // los marcos del espectro: fuera de .NET y soltados (medida entera, cancelada 50 veces y analisis solo)
            private static bool Marcos(string mp3)
            {
                float[] x = new float[8192]; Random az = new Random(3); for (int i = 0; i < x.Length; i++) x[i] = (float)(az.NextDouble() - 0.5);
                RocolaOsAnalisisMp3 an = new RocolaOsAnalisisMp3(44100, 2);
                long m0 = Pedidos();
                for (int i = 0; i < 44100 * 2 * 60 / x.Length; i++) an.Procesa(x, 0, x.Length);
                long pedido = Pedidos() - m0;
                int vivos = RocolaOsMarcos.Vivos; an.Excluye(new List<long> { 1000, 90000 });
                bool bien = pedido < 800_000 && vivos > 0 && RocolaOsMarcos.Vivos == 0;
                for (int i = 0; i < 50; i++)
                {
                    int vueltas = 0; RocolaOsFicha f;
                    RocolaOsMideCancion(mp3, 'A', 0, null, delegate { return ++vueltas > 2; }, out f);
                }
                RocolaOsFicha g; RocolaOsMideCancion(mp3, 'A', 0, null, null, out g);
                bien &= RocolaOsMarcos.Vivos == 0;
                Console.WriteLine((bien ? "BIEN " : "MAL ") + "MARCOS 60 s de analisis piden " + pedido + " bytes de .NET; bloques nativos antes de soltar " + vivos + ", sin soltar despues (y tras 50 medidas canceladas) " + RocolaOsMarcos.Vivos);
                return bien;
            }

            // cada cuadro que da el lector contra uno recien hecho por NAudio con sus mismos bytes, y los 3 anteriores sin tocar (null = bien)
            private static string Cuadros(string ruta, out int cabeceras)
            {
                HashSet<uint> claves = new HashSet<uint>();
                byte[][] antes = new byte[3][]; Mp3Frame[] viejos = new Mp3Frame[3];
                cabeceras = 0;
                using (Mp3FileReader r = new Mp3FileReader(ruta))
                {
                    Mp3Frame f; int k = 0;
                    while ((f = r.ReadNextFrame()) != null)
                    {
                        for (int j = 0; j < 3 && j < k; j++)
                            if (!viejos[j].RawData.AsSpan().SequenceEqual(antes[j])) return "el cuadro " + k + " piso a uno de los 3 de antes";
                        byte[] d = (byte[])f.RawData.Clone();
                        claves.Add(BitConverter.ToUInt32(d, 0)); cabeceras = claves.Count;
                        if ((d[3] & 3) == 2) d[3] &= 0xFC;
                        Mp3Frame g = Mp3Frame.LoadFromStream(new MemoryStream(d, false), true);
                        if (g == null || g.SampleRate != f.SampleRate || g.FrameLength != f.FrameLength || g.BitRate != f.BitRate || g.ChannelMode != f.ChannelMode
                            || g.ChannelExtension != f.ChannelExtension || g.SampleCount != f.SampleCount || g.MpegVersion != f.MpegVersion || g.MpegLayer != f.MpegLayer
                            || g.CrcPresent != f.CrcPresent || g.Copyright != f.Copyright || g.BitRateIndex != f.BitRateIndex || f.RawData.Length != f.FrameLength)
                            return "el cuadro " + k + " no es como el de NAudio";
                        viejos[k % 3] = f; antes[k % 3] = (byte[])f.RawData.Clone(); k++;
                    }
                }
                return null;
            }

            // ---------------------------------------------------------------- lo que cuesta
            private static float[] Salida(string mp3, char cad, out int tasa, out double cadenaMs)
            {
                double c0 = Cpu();
                IAudioSource s = RocolaOsAbreParaMedir(mp3);
                RocolaOsReceta r = new RocolaOsReceta { Cadena = cad, Ruta = mp3, Tasa = s.WaveFormat.SampleRate, Midiendo = true };
                ISampleProvider x = RocolaOsA441Pon(s, r, false);
                x = RocolaOsNucleo(r, new RocolaOsPiezaEntrada(x, null, false), 0);
                tasa = r.Tasa;
                List<float[]> partes = new List<float[]>(); int n, total = 0;
                while (true) { float[] b = new float[RocolaOsMideBloque]; n = x.Read(b, 0, b.Length); if (n <= 0) break; if (n < b.Length) Array.Resize(ref b, n); partes.Add(b); total += n; }
                s.Dispose();
                cadenaMs = Cpu() - c0;
                float[] todo = new float[total]; int o = 0;
                foreach (float[] p in partes) { Array.Copy(p, 0, todo, o, p.Length); o += p.Length; }
                return todo;
            }
            private static void Costo(string mp3, char cad)
            {
                double mejorTodo = double.MaxValue, mejorCadena = double.MaxValue, mejorMedidor = double.MaxValue, seg = 0;
                float[] x = null; int tasa = 44100;
                for (int v = 0; v < 3; v++)
                {
                    double c0 = Cpu();
                    RocolaOsFicha f; RocolaOsMedidaNueva m = RocolaOsMideCancion(mp3, cad, 0, null, null, out f);
                    double t = Cpu() - c0;
                    if (m == null) { Console.WriteLine("COSTO" + cad + " " + Path.GetFileName(mp3) + " null"); return; }
                    mejorTodo = Math.Min(mejorTodo, t); seg = m.Segundos;
                    double cad0; x = Salida(mp3, cad, out tasa, out cad0); mejorCadena = Math.Min(mejorCadena, cad0);
                    c0 = Cpu();
                    RocolaOsMedidor med = new RocolaOsMedidor(tasa);
                    for (int o = 0; o < x.Length; o += RocolaOsMideBloque) med.Procesa(x, o, Math.Min(RocolaOsMideBloque, x.Length - o));
                    RocolaOsMedidaNueva mm = new RocolaOsMedidaNueva(); med.Cierra(mm);
                    mejorMedidor = Math.Min(mejorMedidor, Cpu() - c0);
                }
                double s = Math.Max(1e-3, seg);
                Console.WriteLine("COSTO" + cad + " " + Path.GetFileName(mp3) + " seg=" + N(s, "0.0") + " medida_ms=" + N(mejorTodo, "0") + " medida_ms_por_s=" + N(mejorTodo / s, "0.00")
                    + " cadena_ms_por_s=" + N(mejorCadena / s, "0.00") + " medidor_ms_por_s=" + N(mejorMedidor / s, "0.00"));
            }
            internal static int FftCosto()
            {
                foreach (int n in new[] { 256, 2048, 4096 })
                {
                    double[] r = new double[n], m = new double[n]; Random az = new Random(1); for (int k = 0; k < n; k++) r[k] = az.NextDouble() - 0.5;
                    int veces = 400000 / n + 50; double mejor = double.MaxValue;
                    for (int v = 0; v < 7; v++) { double c0 = Cpu(); for (int z = 0; z < veces; z++) RocolaOsFft.Hace(r, m, (z & 1) == 1); mejor = Math.Min(mejor, (Cpu() - c0) / veces); }
                    Console.WriteLine("FFTCOSTO medida n=" + n + " us=" + N(mejor * 1000, "0.00"));
                }
                foreach (int n in new[] { 512, 8192, 16384 })
                {
                    RocolaOsBillar2Fft f = new RocolaOsBillar2Fft(n);
                    double[] x = new double[n], re = new double[n / 2 + 1], im = new double[n / 2 + 1], y = new double[n];
                    Random az = new Random(2); for (int k = 0; k < n; k++) x[k] = az.NextDouble() - 0.5;
                    int veces = 400000 / n + 50; double mejor = double.MaxValue;
                    for (int v = 0; v < 7; v++) { double c0 = Cpu(); for (int z = 0; z < veces; z++) { f.Adelante(x, 0, re, im); f.Atras(re, im, y, 0); } mejor = Math.Min(mejor, (Cpu() - c0) / veces); }
                    Console.WriteLine("FFTCOSTO billar N=" + n + " (ida y vuelta) us=" + N(mejor * 1000, "0.00"));
                }
                Console.WriteLine("FFTCOSTO avx=" + System.Runtime.Intrinsics.X86.Avx.IsSupported + " avx2=" + System.Runtime.Intrinsics.X86.Avx2.IsSupported
                    + " fma=" + System.Runtime.Intrinsics.X86.Fma.IsSupported + " vector256_acelerado=" + System.Runtime.Intrinsics.Vector256.IsHardwareAccelerated);
                return 0;
            }
        }

#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraMedidaLigeraPrueba() { RocolaOsOrdenes.Si("--prueba-medida-ligera", RocolaOsMedidaLigeraPrueba.Corre); }
    }
}
