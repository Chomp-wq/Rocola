// ROCOLA OS (30-11-2026, rendimiento): LA SUMA DEL CONVERTIDOR DE FRECUENCIA CON CUATRO ACUMULADORES. RemuestreoContinuo.Siguiente (Codigo/SinPausa.cs,
// gancho g651) suma ~200 taps por cuadro de salida, izquierda y derecha, con UNA suma en doble encadenada por canal: cada suma espera a la anterior
// (5-6 ciclos en el A4). Aqui los taps van en cuatro acumuladores de Vector128<double> ([izquierda, derecha] cada uno, SSE2, sin AVX ni FMA: un
// producto y una suma por separado, como en el bucle de antes) y se juntan al final como (a0 + a1) + (a2 + a3). Cada producto es el mismo; lo
// unico que cambia es el ORDEN de la suma en doble (diferencia del orden de 1e-16 relativo antes de bajar a float): NO es bit a bit con el bucle de
// antes, y puede cambiar un ulp en alguna muestra suelta. La orden «--prueba-cadena-nueva sumapar» lo mide.
using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace Rocola
{
    internal static class RocolaOsSumaPar
    {
        // sum_{j = desde}^{hasta-1} an[ring + 2 (j - desde) + c] * fl[q + j], para c = 0 (izquierda) y c = 1 (derecha)
        internal static void Suma(double[] fl, int q, double[] an, int ring, int desde, int hasta, out double izquierda, out double derecha)
        {
            int n = hasta - desde;
            izquierda = 0; derecha = 0;
            if (n <= 0) return;
            if (q + desde < 0 || (long)q + hasta > fl.Length || ring < 0 || (long)ring + 2L * n > an.Length) throw new IndexOutOfRangeException();   // (una sola vez; dentro, sin comprobar)
            ref double a = ref MemoryMarshal.GetArrayDataReference(an);
            ref double h = ref MemoryMarshal.GetArrayDataReference(fl);
            Vector128<double> s0 = Vector128<double>.Zero, s1 = s0, s2 = s0, s3 = s0;
            int j = 0, ia = ring, ih = q + desde;
            for (; j + 4 <= n; j += 4, ia += 8, ih += 4)
            {
                s0 += Vector128.LoadUnsafe(ref a, (nuint)ia) * Vector128.Create(Unsafe.Add(ref h, ih));
                s1 += Vector128.LoadUnsafe(ref a, (nuint)(ia + 2)) * Vector128.Create(Unsafe.Add(ref h, ih + 1));
                s2 += Vector128.LoadUnsafe(ref a, (nuint)(ia + 4)) * Vector128.Create(Unsafe.Add(ref h, ih + 2));
                s3 += Vector128.LoadUnsafe(ref a, (nuint)(ia + 6)) * Vector128.Create(Unsafe.Add(ref h, ih + 3));
            }
            if (j < n) { s0 += Vector128.LoadUnsafe(ref a, (nuint)ia) * Vector128.Create(Unsafe.Add(ref h, ih)); j++; ia += 2; ih++; }
            if (j < n) { s1 += Vector128.LoadUnsafe(ref a, (nuint)ia) * Vector128.Create(Unsafe.Add(ref h, ih)); j++; ia += 2; ih++; }
            if (j < n) { s2 += Vector128.LoadUnsafe(ref a, (nuint)ia) * Vector128.Create(Unsafe.Add(ref h, ih)); }
            Vector128<double> t = (s0 + s1) + (s2 + s3);
            izquierda = t.GetElement(0); derecha = t.GetElement(1);
        }

        // el bucle de antes (la referencia de la prueba)
        internal static void Vieja(double[] fl, int q, double[] an, int ring, int desde, int hasta, out double izquierda, out double derecha)
        {
            double iz = 0, de = 0;
            for (int j = desde; j < hasta; j++, ring += 2)
            {
                double h = fl[q + j];
                iz += an[ring] * h; de += an[ring + 1] * h;
            }
            izquierda = iz; derecha = de;
        }
    }
}
