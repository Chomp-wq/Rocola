// EL BOTON UN CUADRO ANTES: Kms.cs y RocolaOs.BotonYa.cs DE VERDAD (los del programa) contra libdrm, GBM y EGL de mentira (falso.c), con un bucle como el
// de GpuPanel.OnIdle, teclas en otro hilo y lo que cuesta cada una fijado por su numero. Lo corre prueba.sh.
//   Arnes 0|1 SEGUNDOS clases|bar|lento|normal [raro|-] [MS_ENTRE_TECLAS]
using System; using System.Collections.Generic; using System.Diagnostics; using System.Linq; using System.Runtime.InteropServices; using System.Text; using System.Threading;
using Rocola.Pantalla;

namespace Rocola
{
    // lo poco del programa que piden esos dos archivos
    public partial class Form1 { internal static bool ResolucionNativaGuardada() { return true; } }
    internal class RocolaOsFuncion { public string Nombre, Que; public bool DeFabrica; public Action<Form1> Arranca; public Action<Form1, StringBuilder> Vivo; }
    internal static class RocolaOs
    {
        internal static RocolaOsFuncion F;
        internal static void Registra(RocolaOsFuncion f) { F = f; }
        internal static Thread Hilo(string n, ThreadPriority p, Action a) { Thread t = new Thread(() => a()) { IsBackground = true }; t.Start(); return t; }
        internal static void Apunta(string n, string m) { Console.WriteLine("[" + n + "] " + m); }
    }
    internal sealed partial class GpuPanel { internal static double AhoraMs() { return Stopwatch.GetTimestamp() * 1000.0 / Stopwatch.Frequency; } }
    internal static class PantallaRocola
    {
        internal static Action AlEntrar, AntesDeDormir;
        internal static readonly Queue<int> cola = new Queue<int>();
        internal static readonly AutoResetEvent senal = new AutoResetEvent(false);
        internal static bool HayEntrada { get { lock (cola) return cola.Count > 0; } }
        internal static void Entrada(int t) { lock (cola) cola.Enqueue(t); senal.Set(); Action a = AlEntrar; if (a != null) a(); }
    }

    internal static class Arnes
    {
        [DllImport("libgbm.so.1")] private static extern void f_dibuja(int v);
        [DllImport("libgbm.so.1")] private static extern void f_empieza();
        [DllImport("libgbm.so.1")] private static extern int f_cuenta(int q);
        [DllImport("libgbm.so.1")] private static extern unsafe void f_pon_al_ver(delegate* unmanaged<int, long, void> f);
        [DllImport("libc")] private static extern int mkfifo(string p, int m);

        // LO QUE SE VE: en cada barrido, que cuadro (15 bits) y la ultima tecla que lleva (16 bits)
        private static readonly long[] horaTecla = new long[100000];
        private static readonly double[] horaCuadro = new double[32768];
        private static readonly List<double> lat = new List<double>();
        private static int teclaVista, desiguales, huecos;
        private static long antes, repetidos, mayor;
        private static double horaAntes;
        [UnmanagedCallersOnly]
        private static void AlVer(int v, long us)
        {
            while (teclaVista < (v & 0xFFFF)) { teclaVista++; lat.Add((us - horaTecla[teclaVista]) / 1000.0); }
            double hora = horaCuadro[(v >> 16) & 0x7FFF];
            if (antes > 0)
            {
                long k = (us - antes + 8000) / 16667 - 1;
                if (k > 0) { repetidos += k; huecos++; mayor = Math.Max(mayor, k); }
                if (Math.Abs((hora - horaAntes) - (us - antes) / 1000.0) > 8) desiguales++;   // lo que se mueve solo dio un paso que no es el del barrido
            }
            antes = us; horaAntes = hora;
        }

        // LO QUE CUESTA CADA TECLA (ms): atenderla y dibujar su cuadro. «clases»: flechas ligeras y, una de cada cinco, abrir un disco
        private static int Codigo(int n) { return n * 7919 % 10 < 2 ? 13 : 39; }
        private static double Atender(int n, string m)
        {
            Random r = new Random(n * 7919); double u = r.NextDouble();
            if (m == "normal") return u * 3;
            if (m == "lento") return 10 + u * 60;
            if (m == "clases") return Codigo(n) == 13 ? 3 + u * 9 : .5 + u * 3;
            return u < .80 ? .5 + r.NextDouble() * 5 : u < .95 ? 8 + r.NextDouble() * 22 : 20 + r.NextDouble() * 54;
        }
        private static double Dibujar(int n, string m)
        {
            Random r = new Random(n * 104729); double u = r.NextDouble();
            if (m == "normal") return 2;
            if (m == "clases") return Codigo(n) == 13 ? 16 + u * 9 : 2 + u * 5;
            return u < .7 ? 2 + r.NextDouble() * 5 : 7 + r.NextDouble() * 8;
        }
        private static void Gira(double ms) { Stopwatch s = Stopwatch.StartNew(); while (s.Elapsed.TotalMilliseconds < ms) { } }

        private static unsafe int Main(string[] a)
        {
            bool boton = a[0] == "1", raro = a.Length > 3 && a[3] == "raro", renueva = a.Length > 3 && a[3] == "renueva"; int renovadas = 0; int seg = int.Parse(a[1]), entre = a.Length > 4 ? int.Parse(a[4]) : 300; string modo = a[2];
            string fifo = Environment.GetEnvironmentVariable("FIFO"); System.IO.File.Delete(fifo); mkfifo(fifo, 384);
            f_pon_al_ver(&AlVer);
            Kms k = new Kms(fifo); Form1.RocolaOsRegistraBotonYa(); if (boton) RocolaOs.F.Arranca(null);
            bool fin = false; int mandadas = 0;
            Thread h = new Thread(() =>
            {
                Random r = new Random(5);
                while (!fin)
                {
                    Thread.Sleep(r.Next(8, entre)); int n = ++mandadas; horaTecla[n] = Kms.AhoraUs(); PantallaRocola.Entrada(n);
                    if (r.Next(3) == 0) { Thread.Sleep(r.Next(1, 30)); PantallaRocola.Entrada(0); }   // (soltarla)
                }
            });
            h.Start();
            Random az = new Random(9); int nueva = 0, atendidas = 0, cuadros = 0, n2 = 0; Stopwatch t = Stopwatch.StartNew(); double prox = 0;
            while (t.Elapsed.TotalSeconds < seg || PantallaRocola.HayEntrada)
            {
                if (t.Elapsed.TotalSeconds >= seg) { fin = true; h.Join(); }
                if (PantallaRocola.HayEntrada)
                {
                    int x; lock (PantallaRocola.cola) x = PantallaRocola.cola.Dequeue();
                    if (x > 0) { Gira(Atender(x, modo)); nueva = atendidas = x; RocolaOsBotonYa.Tecla(Codigo(x)); }
                    continue;
                }
                if (RocolaOsBotonYa.Espera(0)) continue;                                                                    // (g3902)
                double ahora = GpuPanel.AhoraMs();
                if (!RocolaOsBotonYa.Rehace && ahora + 0.6 < prox) { PantallaRocola.senal.WaitOne(1); continue; }           // (g3903)
                double hora = GpuPanel.MueveMs();
                if (!RocolaOsBotonYa.Rehace) { prox += 15; if (prox < ahora) prox = ahora + 15; }                           // (AgendaCuadro, g3907)
                f_empieza(); Gira(nueva > 0 ? Dibujar(nueva, modo) : 2); nueva = 0; cuadros++;
                n2 = (n2 + 1) & 0x7FFF; horaCuadro[n2] = hora; f_dibuja(n2 << 16 | atendidas);
                k.Presenta();
                if (renueva && az.Next(90) == 0) { string er; if (k.Renueva(out er)) { renovadas++; if (az.Next(4) == 0) k.Renueva(out er); if (az.Next(4) == 0) { k.Suelta(); k.Recupera(); } } }   // (la 69) imagenes nuevas; a veces dos seguidas, a veces cediendo la pantalla
                if (raro && az.Next(200) == 0) { k.Suelta(); Thread.Sleep(30); k.Recupera(); }                              // ceder la pantalla a un video
                if (raro && az.Next(100) == 0) { Action l = PantallaRocola.AntesDeDormir; if (l != null) l(); Thread.Sleep(20); }   // el bucle se duerme
            }
            fin = true; h.Join(); k.PideListo(); Thread.Sleep(100); int violaciones = f_cuenta(0); k.Dispose();
            lat.Sort(); StringBuilder sb = new StringBuilder(); if (boton) RocolaOs.F.Vivo(null, sb); Func<double, double> pc = p => lat[Math.Min(lat.Count - 1, (int)(lat.Count * p))];
            Console.WriteLine($"RES boton={a[0]} modo={modo}{(raro ? "-raro" : "")} teclas={mandadas} p50={pc(.5):F1} p95={pc(.95):F1} p99={pc(.99):F1} max={lat[^1]:F1} repetidos={repetidos} huecos={huecos} mayor={mayor} desiguales={desiguales} cuadros={cuadros} vistos={f_cuenta(2)} buffers={f_cuenta(3)} usados={f_cuenta(4)} renovadas={renovadas} violaciones={violaciones} sin_aviso={Kms.CambiosSinAviso} fallos={k.FallosDeCambio} {sb.ToString().Trim()}");
            return 0;
        }
    }
}
