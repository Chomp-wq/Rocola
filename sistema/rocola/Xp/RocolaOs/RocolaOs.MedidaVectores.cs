// EL PICO ENTRE MUESTRAS DE LA MEDIDA, SIN CALCULAR LO QUE NO PUEDE GANAR (la 60, 24-12-2026). Era lo que mas pesaba al medir una cancion (y al medir una de Spotify MIENTRAS suena,
// RocolaOsMedidorVivo): siete filtros de veinte coeficientes en cada muestra, para quedarse solo con el mayor de todos. Ya se saltaba el trozo de 256 muestras que no podia pasar del
// mayor de hasta ahora; aqui se pregunta de ocho en ocho, con dos cotas: el mayor de las 27 muestras que tocan por la suma de los coeficientes, y otra mas fina que cuenta aparte las
// dos del centro, que son las que mandan. Lo que no se salta se calcula con las mismas cuentas y en el mismo orden, cuatro filtros a la vez. EL MAYOR SALE EL MISMO, bit a bit:
// las cotas llevan un margen de 1 en 100 000, muy por encima de lo que redondea la suma de veinte productos (1 en un millon). (--prueba-son60 igual; --prueba-medida-ligera renglon)
using System;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace Rocola
{
    internal static unsafe class RocolaOsMedidaVectores
    {
        private const int T = RocolaOsMedidor.TpFase, C1 = T / 2 - 1, C2 = T / 2;   // los dos coeficientes del centro
        private sealed class Tabla { internal float[] C; internal int Fases; internal float Todo, Centro, Resto; }
        private static volatile Tabla hecha;
        private static Tabla De(float[][] f)
        {
            Tabla t = hecha; if (t != null) return t;
            t = new Tabla { C = new float[T * 8], Fases = f.Length };
            double todo = 0, centro = 0, resto = 0;
            for (int p = 0; p < f.Length; p++)
            {
                double s = 0; for (int a = 0; a < T; a++) { t.C[a * 8 + p] = f[p][a]; s += Math.Abs((double)f[p][a]); }
                double c = Math.Abs((double)f[p][C1]) + Math.Abs((double)f[p][C2]);
                todo = Math.Max(todo, s); centro = Math.Max(centro, c); resto = Math.Max(resto, s - c);
            }
            const double margen = 1.00001;
            t.Todo = (float)(todo * margen); t.Centro = (float)(centro * margen); t.Resto = (float)(resto * margen);
            hecha = t; return t;
        }
        internal static long Miradas, Hechas;   // (la prueba)
        internal static bool Cuenta;
        // x: las T - 1 muestras de antes y las n nuevas (salen n valores por filtro). t: el mayor hasta ahora. Devuelve hasta donde llego (multiplo de 8); lo demas, el bucle de antes.
        internal static int Pico(float[] x, int n, float[][] fases, ref float mayor)
        {
            if (!Avx.IsSupported || !RocolaOsSonVectores.Puede || fases.Length > 8 || fases.Length < 4 || n + T - 1 > x.Length || n > 1024) return 0;
            Tabla tb = De(fases); int resto = tb.Fases - 4, b = 0; float t = mayor;
            float* g = stackalloc float[(1024 + T) / 4 + 8];   // el mayor de cada cuatro muestras
            Vector128<float> abs = Vector128.Create(0x7FFFFFFF).AsSingle();
            fixed (float* px = x, pc = tb.C)
            {
                int hay = n + T - 1, gs = hay / 4;
                for (int i = 0; i < gs; i++)
                {
                    Vector128<float> v = Sse.And(Sse.LoadVector128(px + 4 * i), abs);
                    v = Sse.Max(v, Sse.MoveHighToLow(v, v)); g[i] = Sse.MaxScalar(v, Sse.Shuffle(v, v, 1)).ToScalar();
                }
                g[gs] = 0f; for (int i = 4 * gs; i < hay; i++) g[gs] = Math.Max(g[gs], Math.Abs(px[i]));
                for (; b + 8 <= n; b += 8)
                {
                    if (Cuenta) Miradas++;
                    float* q = g + b / 4;
                    float m = Math.Max(Math.Max(Math.Max(q[0], q[1]), Math.Max(q[2], q[3])), Math.Max(Math.Max(q[4], q[5]), q[6]));   // (b .. b + 27)
                    if (!(m * tb.Todo > t)) continue;
                    float c = Math.Max(q[2], Math.Max(q[3], q[4]));   // (b + 8 .. b + 19: dentro estan las del centro, b + 9 .. b + 17)
                    if (!(c * tb.Centro + m * tb.Resto > t)) continue;
                    if (Cuenta) Hechas++;
                    float* e = px + b;
                    Vector128<float> mx = Cuatro(e, pc);
                    if (resto > 0) mx = Sse.Max(mx, resto == 4 ? Cuatro(e, pc + 4) : Pocos(e, pc + 4, resto));
                    mx = Sse.Max(mx, Sse.MoveHighToLow(mx, mx)); float s = Sse.MaxScalar(mx, Sse.Shuffle(mx, mx, 1)).ToScalar();
                    if (s > t) t = s;
                }
            }
            mayor = t;
            return b;
        }
        // cuatro filtros sobre ocho muestras: el mayor de los treinta y dos valores (en cuatro casillas)
        private static Vector128<float> Cuatro(float* x, float* c)
        {
            Vector128<float> a0 = Vector128<float>.Zero, a1 = a0, a2 = a0, a3 = a0, b0 = a0, b1 = a0, b2 = a0, b3 = a0;
            for (float* fin = x + T; x < fin; x++, c += 8)
            {
                Vector128<float> u = Sse.LoadVector128(x), w = Sse.LoadVector128(x + 4), k = Avx.BroadcastScalarToVector128(c);
                a0 = Sse.Add(a0, Sse.Multiply(k, u)); b0 = Sse.Add(b0, Sse.Multiply(k, w)); k = Avx.BroadcastScalarToVector128(c + 1);
                a1 = Sse.Add(a1, Sse.Multiply(k, u)); b1 = Sse.Add(b1, Sse.Multiply(k, w)); k = Avx.BroadcastScalarToVector128(c + 2);
                a2 = Sse.Add(a2, Sse.Multiply(k, u)); b2 = Sse.Add(b2, Sse.Multiply(k, w)); k = Avx.BroadcastScalarToVector128(c + 3);
                a3 = Sse.Add(a3, Sse.Multiply(k, u)); b3 = Sse.Add(b3, Sse.Multiply(k, w));
            }
            Vector128<float> abs = Vector128.Create(0x7FFFFFFF).AsSingle();
            a0 = Sse.Max(Sse.And(a0, abs), Sse.And(b0, abs)); a1 = Sse.Max(Sse.And(a1, abs), Sse.And(b1, abs)); a2 = Sse.Max(Sse.And(a2, abs), Sse.And(b2, abs)); a3 = Sse.Max(Sse.And(a3, abs), Sse.And(b3, abs));
            return Sse.Max(Sse.Max(a0, a1), Sse.Max(a2, a3));
        }
        // de uno a tres filtros
        private static Vector128<float> Pocos(float* x, float* c, int cuantos)
        {
            Vector128<float> a0 = Vector128<float>.Zero, a1 = a0, a2 = a0, b0 = a0, b1 = a0, b2 = a0;
            for (float* fin = x + T; x < fin; x++, c += 8)
            {
                Vector128<float> u = Sse.LoadVector128(x), w = Sse.LoadVector128(x + 4), k = Avx.BroadcastScalarToVector128(c);
                a0 = Sse.Add(a0, Sse.Multiply(k, u)); b0 = Sse.Add(b0, Sse.Multiply(k, w)); k = Avx.BroadcastScalarToVector128(c + 1);
                a1 = Sse.Add(a1, Sse.Multiply(k, u)); b1 = Sse.Add(b1, Sse.Multiply(k, w)); k = Avx.BroadcastScalarToVector128(c + 2);
                a2 = Sse.Add(a2, Sse.Multiply(k, u)); b2 = Sse.Add(b2, Sse.Multiply(k, w));
            }
            Vector128<float> abs = Vector128.Create(0x7FFFFFFF).AsSingle(), m = Sse.Max(Sse.And(a0, abs), Sse.And(b0, abs));
            if (cuantos > 1) m = Sse.Max(m, Sse.Max(Sse.And(a1, abs), Sse.And(b1, abs)));
            if (cuantos > 2) m = Sse.Max(m, Sse.Max(Sse.And(a2, abs), Sse.And(b2, abs)));
            return m;
        }
    }

    // (la 64, medir con menos procesador) EL MAYOR VALOR ABSOLUTO de cada trozo del mapa de silencios (PicosBloques, Codigo/Sonoridad.cs), de cuatro en cuatro. Igual que de
    // una en una: un NaN no pasa (maxps da su segundo operando, el mayor que ya habia).
    internal static class RocolaOsPicosVectores
    {
        internal static int Maximo(float[] datos, int i, int hasta, ref float mayor)
        {
            if (!Sse.IsSupported || hasta - i < 8 || i < 0 || hasta > datos.Length) return i;
            ref float r = ref System.Runtime.InteropServices.MemoryMarshal.GetArrayDataReference(datos);
            Vector128<float> abs = Vector128.Create(0x7FFFFFFF).AsSingle(), m = Vector128.Create(mayor);
            for (; i + 4 <= hasta; i += 4) m = Sse.Max(Sse.And(Vector128.LoadUnsafe(ref r, (nuint)i), abs), m);
            m = Sse.Max(m, Sse.MoveHighToLow(m, m)); mayor = Sse.MaxScalar(m, Sse.Shuffle(m, m, 1)).ToScalar();
            return i;
        }
    }
}
