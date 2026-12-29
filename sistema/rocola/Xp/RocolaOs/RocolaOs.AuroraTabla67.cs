// (la 67) LOS SENOS DE LA AURORA CON TABLA: los mismos floats, bit por bit, con menos trabajo del procesador. AUTOMATICO, sin interruptor.
using System;
using System.Runtime.Intrinsics;

namespace Rocola
{
    // LOS SENOS DE LAS COLUMNAS DE LA AURORA, CON TABLA: siempre sen(a*x + b) con las mismas x y las mismas a; de una muestra a otra solo cambia b. Se guardan una vez
    // sen(a*x) y cos(a*x), y sen(p + b) = sen(p)*cos(b) + cos(p)*sen(b). El error (la suma p + b redondeada, hasta 2,85e-14 si no llega a 512, y las cuentas, 5e-16)
    // cabe en el margen de 4e-14: si el valor un poco menos y un poco mas dan el MISMO float, ese es el de (float)Math.Sin; si no, se llama a Math.Sin.
    internal sealed unsafe class RocolaOsTablaSenos
    {
        private const double Margen = 4e-14, Tope = 511.0;
        private readonly double[] veces; private long[] deX = new long[0]; private double[] s, c, mayor; private int n;
        internal RocolaOsTablaSenos(params double[] a) { veces = a; }
        // las x de ahora (cuantas: par); si son otras (otra malla), se rehace
        internal void De(double* x, int cuantas)
        {
            ReadOnlySpan<long> ya = new ReadOnlySpan<long>(x, cuantas);
            if (ya.SequenceEqual(deX)) return;
            n = cuantas; s = new double[n * veces.Length]; c = new double[n * veces.Length]; mayor = new double[veces.Length];
            for (int k = 0; k < veces.Length; k++)
                for (int i = 0; i < n; i++) { double p = x[i] * veces[k]; s[k * n + i] = Math.Sin(p); c[k * n + i] = Math.Cos(p); if (!(Math.Abs(p) <= mayor[k])) mayor[k] = Math.Abs(p); }
            deX = ya.ToArray();
        }
        // d[i] = (float)Math.Sin(x[i]*a + b), bit por bit
        internal void F(double* x, int k, double b, float* d)
        {
            if (!(Math.Abs(b) + mayor[k] < Tope)) { RocolaOsCuentas.SenosF(x, veces[k], b, d, n); return; }
            (double sb, double cb) = Math.SinCos(b);
            Vector128<double> vs = Vector128.Create(sb), vc = Vector128.Create(cb), m = Vector128.Create(Margen);
            fixed (double* s0 = s, c0 = c)
            {
                double* ps = s0 + k * n, pc = c0 + k * n;
                for (int i = 0; i < n; i += 2)
                {
                    Vector128<double> v = Vector128.Load(ps + i) * vc + Vector128.Load(pc + i) * vs;
                    Vector128<float> f = Vector128.Narrow(v - m, v + m);
                    if (f.AsUInt64().GetElement(0) == f.AsUInt64().GetElement(1)) f.GetLower().Store(d + i);
                    else { d[i] = (float)Math.Sin(x[i] * veces[k] + b); d[i + 1] = (float)Math.Sin(x[i + 1] * veces[k] + b); }
                }
            }
        }
    }
}
