// rocola-xp --prueba-cn-franjas [0|1|2|medir]: (la 68) las franjas del cielo de dos en dos contra las de una en una (como la 67), cuadro por cuadro y punto por
// punto, con la camara subiendo, saltos de hora, el amanecer y la escena cambiando a media vuelta. Con «medir», el procesador del hilo de cada forma,
// alternadas en la misma corrida (con la tarjeta de mentira: el envio a la Radeon sin tenerla).
#if ROCOLA_GPU
using System;
using System.Runtime.InteropServices;
using System.Threading;
using Rocola.Pantalla;

namespace Rocola
{
    internal static unsafe partial class RocolaOsCnMotorPrueba
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void RegistraFranjas() { RocolaOsOrdenes.ConHilos("--prueba-cn-franjas", Franjas); }

        [StructLayout(LayoutKind.Sequential)] private struct Hora2 { public long S, N; }
        [DllImport("libc.so.6", EntryPoint = "clock_gettime")] private static extern int Reloj(int cual, out Hora2 t);
        private static long Cpu() { Reloj(3, out Hora2 t); return t.S * 1000000000L + t.N; }

        private const int Largo = 260;
        // lo que le pasa al cielo en el cuadro n
        private static void Guion(int n)
        {
            RocolaOsCnCuadro c = RocolaOsCn.Cuadro;
            c.Salto = false;
            if (n == 137 || n == 202) { Pon(n == 137 ? 2 : 5, n == 137 ? 1 : 2); c.Salto = true; }   // la hora o el clima saltan (a media vuelta)
            c.T = 1000 + n * .25; c.Cam[0] = 1.05f + .002f * (n % 50);
            // la camara sube a golpes cada 11 cuadros (cae en todos los pasos de la vuelta): falta nube arriba y van de cuatro en cuatro
            c.Cam[2] = .35f + .03f * (n < 41 ? 0 : (Math.Min(n, 230) - 30) / 11);
            c.Horizonte = n >= 120 && n < 160 ? .1f + .003f * (n - 120) : .1f;
            float dia = n < 30 ? 0f : n < 50 ? .5f : n < 110 ? (n - 50) / 60f : n < 180 ? 1f : Math.Max(0f, 1f - (n - 180) * .023f);
            RocolaOsCn.Luz = new RocolaOsCnLuz { Hay = true, Dia = dia };      // amanece y anochece
            dado.Modo = n >= 70 && n < 95 ? 4 : n >= 95 && n < 103 ? 2 : n >= 225 && n < 243 ? 4 : 1;   // la escena cambia
        }
        private static ulong[] Corre(int nivel, int parejas, out int repintadas, out int franjas)
        {
            RocolaOsCnMotor.Suelta(); RocolaOsCnMotor.Vueltas = 0; RocolaOsCnMotor.Parejas = 0;
            Pon(4, 1); dado.Modo = 1; dado.Dt = .016f; RocolaOsCn.Luz = new RocolaOsCnLuz { Hay = true, Dia = 0f };
            for (int i = 0; i < 3000 && !(Cuadro(nivel) && RocolaOsCnMotor.Lista && RocolaOsCnMotor.Completo && RocolaOsCnMotor.Asentado); i++) { }
            for (int i = 0; i < 24; i++) Cuadro(nivel);
            RocolaOsCnMotor.Parejas = parejas; RocolaOsCnMotor.SombraOtra = 0; franjas = 0;
            ulong[] h = new ulong[Largo];
            for (int n = 0; n < Largo; n++) { Guion(n); Cuadro(nivel); franjas += RocolaOsCnMotor.FranjasNube + RocolaOsCnMotor.FranjasC; h[n] = HuellaDelFondo(); }
            repintadas = RocolaOsCnMotor.SombraOtra; RocolaOsCnMotor.Parejas = 2;
            return h;
        }
        private static int Distintos(ulong[] a, ulong[] b) { int n = 0; for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) n++; return n; }

        internal static int Franjas(string[] a)
        {
            buenas = malas = 0;
            using FueraDePantalla f = new FueraDePantalla(W, H);
            Console.WriteLine("  " + f.Descripcion);
            int id = 0; GL.GetIntegerv(0x8CA6, &id); fondo = (uint)id;
            RocolaOsCnDatos.Pide(); while (RocolaOsCnDatos.Listos == null && !RocolaOsCnDatos.Fallo) Thread.Sleep(20);
            if (RocolaOsCnDatos.Listos == null) return 1;
            Tarjeta.Vtx[] q = new Tarjeta.Vtx[6]; float x1 = W - .5f, y1 = H - .5f;
            q[0].X = -.5f; q[0].Y = -.5f; q[1].X = x1; q[1].Y = -.5f; q[2].X = x1; q[2].Y = y1;
            q[3].X = -.5f; q[3].Y = -.5f; q[4].X = x1; q[4].Y = y1; q[5].X = -.5f; q[5].Y = y1;
            dado = new RocolaOsCnMotor.Dado { Fondo = fondo, W = W, H = H, Trozos = q, Vertices = 6, LunaU = 1, LunaV = 1, LunaEscala = 1, Modo = 1, Dt = .016f, Base = -1 };
            RocolaOsCnMotor.TeclaDePrueba = () => 1000000; RocolaOsCnMotor.LentoMs = 100000;
            if (a.Length > 0 && a[0] == "medir") return Mide();
            Cuentas();
            for (int nivel = 0; nivel < 3; nivel++)
            if (a.Length == 0 || a[0] == nivel.ToString())   // (con llvmpipe, un nivel cada vez tarda menos de 2 minutos)
            {
                ulong[] una = Corre(nivel, 0, out _, out int f0), una2 = Corre(nivel, 0, out _, out _), dos = Corre(nivel, 2, out int rep, out int f2),
                    antes = Corre(nivel, 1, out _, out _), sinRepintar = Corre(nivel, 3, out _, out _), sinCuenta = Corre(nivel, 4, out _, out _);
                Ve(Distintos(una, una2) == 0, "nivel " + nivel + ": de una en una, dos veces, " + Distintos(una, una2) + " cuadros distintos de " + Largo);
                Ve(Distintos(una, dos) == 0 && GlMas.GetError() == 0, "nivel " + nivel + ": de dos en dos contra de una en una, " + Distintos(una, dos) + " cuadros distintos de " + Largo + " (" + rep + " franjas repintadas por la sombra; franjas pintadas " + f2 + " contra " + f0 + ")");
                Console.WriteLine("        (lo que la prueba caza: las parejas de antes, " + Distintos(una, antes) + " cuadros distintos; sin repintar la sombra, " + Distintos(una, sinRepintar) + "; sin llevar la cuenta de las nubes, " + Distintos(una, sinCuenta) + ")");
            }
            RocolaOsCnMotor.Suelta(); RocolaOsCnMotor.TeclaDePrueba = null;
            Console.WriteLine("cn-franjas: " + buenas + " bien, " + malas + " mal");
            return malas == 0 ? 0 : 1;
        }
        // LAS CUENTAS DE LAS NUBES, sin tarjeta: la camara que sube (falta nube: de cuatro) en cuadros al azar. En que cuadro empieza cada imagen y en cual se
        // estrena, contra la 67 (una por una). Con lo de antes (dos en los pasos impares, sin llevar la cuenta) salian distintos
        private static void Cuentas()
        {
            Random az = new Random(68); int casos = 0, mal = 0, malAntes = 0;
            foreach (int vuelta in new[] { 4, 8, 12 })
                foreach (int fr in new[] { 14, 18 })
                    for (int caso = 0; caso < 20000; caso++)
                    {
                        bool[] falta = new bool[400]; int cada = 1 + az.Next(40);
                        for (int n = 0; n < falta.Length; n++) falta[n] = az.Next(cada) == 0;
                        ulong una = Simula(0, vuelta, fr, falta), dos = Simula(2, vuelta, fr, falta), antes = Simula(1, vuelta, fr, falta);
                        casos++; if (una != dos) mal++; if (una != antes) malAntes++;
                    }
            Ve(mal == 0, "las nubes empiezan y se estrenan en los mismos cuadros que de una en una: " + casos + " casos al azar, distintos " + mal + " (con las parejas de antes, " + malAntes + ")");
        }
        private static ulong Simula(int modo, int vuelta, int fr, bool[] falta)
        {
            int hechas = 0, debe = 0, paso = 0; ulong h = 14695981039346656037;
            for (int n = 0; n < falta.Length; n++)
            {
                int van = falta[n] ? 4 : 1, antes = hechas;
                if (modo == 0) { if (hechas < fr) hechas = Math.Min(fr, hechas + van); }
                else if (modo == 1) { if (van == 1) van = (paso & 1) == 1 ? 2 : 0; hechas = Math.Min(fr, hechas + van); }
                else if (hechas < fr) hechas += RocolaOsCnMotor.CuantasNubes(hechas, ref debe, van, true, paso, fr);
                if (antes == 0 && hechas > 0) h = (h ^ (ulong)(n * 2)) * 1099511628211;          // empieza (se congelan sus numeros)
                if (paso == 0 && hechas >= fr) { h = (h ^ (ulong)(n * 2 + 1)) * 1099511628211; hechas = 0; }   // se estrena
                paso = (paso + 1) % vuelta;
            }
            return h;
        }
        // procesador del hilo por cuadro: 16 cuadros de una en una y 16 de dos en dos, alternados; 9 ms dormidos entre cuadros (como en la rocola)
        private static int Mide()
        {
            Pon(4, 1); RocolaOsCnMotor.Parejas = 0; RocolaOsCn.Luz = new RocolaOsCnLuz { Hay = true, Dia = 0f };
            for (int i = 0; i < 3000 && !(Cuadro(2) && RocolaOsCnMotor.Lista && RocolaOsCnMotor.Completo && RocolaOsCnMotor.Asentado); i++) { }
            const int Tandas = 160; double[] d = new double[Tandas], u = new double[Tandas], v = new double[Tandas];
            for (int t = 0; t < Tandas; t++)
                for (int k = 0; k < 2; k++)
                {
                    RocolaOsCnMotor.Parejas = ((t & 1) ^ k) == 0 ? 0 : 2; long suma = 0;
                    for (int n = 0; n < 16; n++) { Thread.Sleep(9); long a = Cpu(); Cuadro(2); GlMas.Flush(); suma += Cpu() - a; }
                    if (RocolaOsCnMotor.Parejas == 0) u[t] = suma / 16000.0; else v[t] = suma / 16000.0;
                }
            for (int t = 0; t < Tandas; t++) d[t] = v[t] - u[t];
            Array.Sort(d); Array.Sort(u); Array.Sort(v);
            Console.WriteLine("franjas, us de procesador del hilo por cuadro (medianas de " + Tandas + " tandas): de una en una " + u[Tandas / 2].ToString("0.0") + ", de dos en dos " + v[Tandas / 2].ToString("0.0") +
                ", diferencia por parejas " + d[Tandas / 2].ToString("0.0") + " (del 25 al 75 %: " + d[Tandas / 4].ToString("0.0") + " a " + d[3 * Tandas / 4].ToString("0.0") + ")");
            return 0;
        }
    }
}
#endif
