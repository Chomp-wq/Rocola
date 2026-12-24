// (la 60, pan) LAS CUENTAS DE LA AURORA DE CUATRO EN CUATRO: los mismos numeros, bit por bit, con menos trabajo del procesador. AUTOMATICO, sin
// interruptor. Aqui, lo que comparten la malla de las lineas (RocolaOs.AuroraVibraIndices.cs) y las columnas (RocolaOs.AuroraColumnas60.cs).
//
// EL SENO, EXACTO Y MAS BARATO. El programa solo usa de cada seno el float mas cercano ((float)Math.Sin(x), o el de una cuenta con dos de ellos).
// Seno2 saca de dos en dos el seno y el coseno con doble precision (error menor que 1e-15); se redondea a float el valor un poco menos y un poco mas
// que ese margen: si los dos dan el MISMO float, ese es, por fuerza, el que da Math.Sin; si no (uno de cada varios millones), se llama a Math.Sin.
// Asi sale siempre el mismo float que antes sin depender de la suerte. --prueba-aurora-cuentas lo comprueba.
using System;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;

namespace Rocola
{
    internal static unsafe class RocolaOsCuentas
    {
        private const double DosPi = 0.63661977236758134308, P1 = 1.57079632673412561417e+00, P2 = 6.07710050630396597660e-11, P3 = 2.02226624871116645580e-21;
        internal const double Tope = 50000.0;       // (mas lejos, los tres trozos de pi/2 ya no son exactos: Math.Sin)
        internal const double Margen = 1e-14;       // (el error de verdad no llega a 1e-15, y el de la cuenta s*c' + c*s', a 3e-15)

        // el seno y el coseno de dos angulos (|x| < Tope)
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void Seno2(Vector128<double> x, out Vector128<double> sen, out Vector128<double> cos)
        {
            Vector128<double> n = Vector128.Round(x * Vector128.Create(DosPi));
            Vector128<double> r = ((x - n * Vector128.Create(P1)) - n * Vector128.Create(P2)) - n * Vector128.Create(P3);
            Vector128<double> z = r * r;
            // (los coeficientes de siempre del seno y del coseno en +-pi/4: los de fdlibm)
            Vector128<double> s = r + r * z * (Vector128.Create(-1.66666666666666324348e-01) + z * (Vector128.Create(8.33333333332248946124e-03) + z * (Vector128.Create(-1.98412698298579493134e-04)
                + z * (Vector128.Create(2.75573137070700676789e-06) + z * (Vector128.Create(-2.50507602534068634195e-08) + z * Vector128.Create(1.58969099521155010221e-10))))));
            Vector128<double> c = Vector128<double>.One - (z * Vector128.Create(0.5) - z * z * (Vector128.Create(4.16666666666666019037e-02) + z * (Vector128.Create(-1.38888888888741095749e-03)
                + z * (Vector128.Create(2.48015872894767294178e-05) + z * (Vector128.Create(-2.75573143513906633035e-07) + z * (Vector128.Create(2.08757232129817482790e-09) + z * Vector128.Create(-1.13596475577881948265e-11)))))));
            // el cuadrante: el entero de n en los bits de abajo (n + 2^52 + 2^51)
            Vector128<long> q = (n + Vector128.Create(6755399441055744.0)).AsInt64();
            Vector128<double> non = (Vector128<long>.Zero - (q & Vector128<long>.One)).AsDouble();
            Vector128<long> ms = (q & Vector128.Create(2L)) << 62, mc = ((q + Vector128<long>.One) & Vector128.Create(2L)) << 62;
            sen = (Vector128.ConditionalSelect(non, c, s).AsInt64() ^ ms).AsDouble();
            cos = (Vector128.ConditionalSelect(non, s, c).AsInt64() ^ mc).AsDouble();
        }

        // d[i] = (float)Math.Sin(a*x[i] + b), bit por bit (n columnas; x y d con holgura hasta multiplo de 2)
        internal static void SenosF(double* x, double a, double b, float* d, int n)
        {
            Vector128<double> va = Vector128.Create(a), vb = Vector128.Create(b), m = Vector128.Create(Margen), tope = Vector128.Create(Tope), s, c;
            for (int i = 0; i < n; i += 2)
            {
                Vector128<double> t = Vector128.Load(x + i) * va + vb;
                Seno2(t, out s, out c);
                Vector128<float> f = Vector128.Narrow(s - m, s + m);   // (dos de menos y dos de mas)
                if (f.AsUInt64().GetElement(0) == f.AsUInt64().GetElement(1) && Vector128.LessThanAll(Vector128.Abs(t), tope)) f.GetLower().Store(d + i);
                else { d[i] = (float)Math.Sin(x[i] * a + b); d[i + 1] = (float)Math.Sin(x[i + 1] * a + b); }
            }
        }

        // cuatro colores (0xRRGGBB, lo de arriba se ignora): sus canales en float
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void Canales(Vector128<uint> c, out Vector128<float> r, out Vector128<float> g, out Vector128<float> b)
        {
            Vector128<uint> m = Vector128.Create(255u);
            r = Vector128.ConvertToSingle(((c >>> 16) & m).AsInt32()); g = Vector128.ConvertToSingle(((c >>> 8) & m).AsInt32()); b = Vector128.ConvertToSingle((c & m).AsInt32());
        }
        // (int)x de cuatro floats que caben en un entero, y juntar tres canales ya enteros
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static Vector128<uint> Junta(Vector128<float> r, Vector128<float> g, Vector128<float> b)
        { return (Vector128.ConvertToInt32Native(r).AsUInt32() << 16) | (Vector128.ConvertToInt32Native(g).AsUInt32() << 8) | Vector128.ConvertToInt32Native(b).AsUInt32(); }
        // AurArgb: el color (sin alfa) con su alfa
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static Vector128<uint> Argb(Vector128<uint> rgb, Vector128<float> a)
        {
            Vector128<int> v = Vector128.ConvertToInt32Native(a * Vector128.Create(255f) + Vector128.Create(0.5f));
            v = Vector128.Min(Vector128.Max(v, Vector128<int>.Zero), Vector128.Create(255));
            return (v.AsUInt32() << 24) | rgb;
        }
        // x acotado como en XP: «if (!(x > 0f)) x = 0f; else if (x > 1f) x = 1f»
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static Vector128<float> Cero1(Vector128<float> x)
        { return Vector128.ConditionalSelect(Vector128.GreaterThan(x, Vector128<float>.One), Vector128<float>.One, x & Vector128.GreaterThan(x, Vector128<float>.Zero)); }
        // la holgura: n al multiplo de 4 de arriba
        internal static int De4(int n) { return (n + 3) & ~3; }
    }
}
