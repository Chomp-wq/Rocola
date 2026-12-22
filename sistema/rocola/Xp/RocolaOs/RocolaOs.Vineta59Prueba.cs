// `rocola-xp --prueba-vineta59` (la 59, DIB-1): la vineta de dos en dos da los mismos bytes que el bucle de XP (Vinetea), con puntos al
// azar (tambien fuera de pantalla, en los bordes, y cuentas impares); y cuanto tarda cada una.
using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Rocola
{
    internal sealed partial class DispositivoTarjeta
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraVineta59() { RocolaOsOrdenes.Si("--prueba-vineta59", RocolaOsVineta59Prueba); }

        private static float Peso(Random az) { int k = az.Next(10); return k == 0 ? 0f : k == 1 ? 1f : (float)az.NextDouble(); }
        private static float[] Azar(Random az, int c) { float[] v = new float[c]; for (int i = 0; i < c; i++) v[i] = Peso(az); return v; }

        private static int RocolaOsVineta59Prueba(string[] a)
        {
            DispositivoTarjeta d = (DispositivoTarjeta)RuntimeHelpers.GetUninitializedObject(typeof(DispositivoTarjeta));
            Random az = new Random(59);
            int mal = 0; long puntos = 0, tocados = 0;
            foreach (int[] m in new[] { new[] { 1280, 1024 }, new[] { 1024, 768 }, new[] { 1, 1 } })
            {
                d.bufAncho = m[0]; d.bufAlto = m[1];
                for (int r = 0; r < 300; r++)
                {
                    int tris = r < 6 ? r + 1 : az.Next(1, 5000);
                    Tarjeta.Vtx[] v = new Tarjeta.Vtx[tris * 3];
                    for (int i = 0; i < v.Length; i++)
                    {
                        v[i].X = az.Next(20) == 0 ? az.Next(-3000, 3000) : (float)(az.NextDouble() * m[0] - 1);
                        v[i].Y = az.Next(20) == 0 ? az.Next(-3000, 3000) : (float)(az.NextDouble() * m[1] - 1);
                        v[i].Color = az.Next(8) == 0 ? 0xFFFFFFFFu : (uint)az.NextInt64(0, 1L << 32);
                    }
                    VinetaDeUnoEnUno = true; byte[] uno = MemoryMarshal.AsBytes(d.Vinetea(v, tris).AsSpan(0, v.Length)).ToArray();
                    VinetaDeUnoEnUno = false; Tarjeta.Vtx[] o = d.Vinetea(v, tris);
                    if (!MemoryMarshal.AsBytes(o.AsSpan(0, v.Length)).SequenceEqual(uno)) mal++;
                    puntos += v.Length; for (int i = 0; i < v.Length; i++) if (o[i].Color != v[i].Color) tocados++;
                }
            }
            Console.WriteLine((mal == 0 ? "BIEN  " : "MAL   ") + puntos + " puntos (" + tocados + " oscurecidos): mallas distintas del bucle de XP: " + mal);

            d.bufAncho = 1280; d.bufAlto = 1024;
            Tarjeta.Vtx[] malla = new Tarjeta.Vtx[13002];
            for (int i = 0; i < malla.Length; i++) { malla[i].X = (float)(az.NextDouble() * 1280); malla[i].Y = (float)(az.NextDouble() * 1024); malla[i].Color = (uint)az.NextInt64(0, 1L << 32); }
            for (int tanda = 0; tanda < 2; tanda++)
                foreach (bool xp in new[] { true, false })
                {
                    VinetaDeUnoEnUno = xp;
                    for (int i = 0; i < 300; i++) d.Vinetea(malla, malla.Length / 3);
                    Stopwatch sw = Stopwatch.StartNew();
                    for (int i = 0; i < 2000; i++) d.Vinetea(malla, malla.Length / 3);
                    Console.WriteLine("      13 002 puntos, " + (xp ? "de uno en uno (XP): " : "de dos en dos:      ") + (sw.Elapsed.TotalMilliseconds / 2000 * 1000).ToString("0.0") + " us");
                }
            VinetaDeUnoEnUno = false;

            // DIB-3: el pico de las nebulosas de cuatro en cuatro, el mismo numero exacto que de uno en uno
            RocolaOsNebulosasMapas n = (RocolaOsNebulosasMapas)RuntimeHelpers.GetUninitializedObject(typeof(RocolaOsNebulosasMapas));
            int distintos = 0, casos = 0;
            foreach (int c in new[] { 1, 3, 4, 7, 1001, 36408 })
            {
                n.CLnf = Azar(az, c); n.CLgf = Azar(az, c); n.CLnn = Azar(az, c); n.CLgn = Azar(az, c); n.Rango = Math.Max(1, (int)Math.Ceiling(c * 0.01));
                for (int r = 0; r < (c > 2000 ? 500 : 3000); r++, casos++)
                {
                    float w0 = Peso(az), w1 = Peso(az), w2 = Peso(az), w3 = Peso(az);
                    RocolaOsNebulosasMapas.PicoDeUnoEnUno = true; float uno = n.Pico(w0, w1, w2, w3);
                    RocolaOsNebulosasMapas.PicoDeUnoEnUno = false;
                    if (BitConverter.SingleToInt32Bits(n.Pico(w0, w1, w2, w3)) != BitConverter.SingleToInt32Bits(uno)) distintos++;
                }
            }
            Console.WriteLine((distintos == 0 ? "BIEN  " : "MAL   ") + "el pico de las nebulosas, " + casos + " casos: distintos del de uno en uno: " + distintos);
            foreach (bool antes in new[] { true, false, true, false })
            {
                RocolaOsNebulosasMapas.PicoDeUnoEnUno = antes;
                for (int i = 0; i < 300; i++) n.Pico(.5f, .2f, .3f, .1f);
                Stopwatch sw = Stopwatch.StartNew();
                for (int i = 0; i < 1000; i++) n.Pico(.5f, .2f, .3f, .1f);
                Console.WriteLine("      pico de 36 408 puntos, " + (antes ? "de uno en uno:     " : "de cuatro en cuatro: ") + (sw.Elapsed.TotalMilliseconds / 1000 * 1000).ToString("0.0") + " us");
            }
            RocolaOsNebulosasMapas.PicoDeUnoEnUno = false;
            return mal + distintos == 0 ? 0 : 1;
        }
    }
}
