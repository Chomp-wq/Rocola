// EL HILO DE LA TARJETA, DE CUATRO EN CUATRO (la 60, 24-12-2026). Es el unico hilo en tiempo real de la rocola: 50 veces por segundo toma un periodo de cada fuente, le pone el
// volumen, lo guarda en los ultimos 20 s y lo pasa a los numeros de la tarjeta con su tramado. Lo hacia muestra por muestra (con una division entera por cuadro solo para saber
// donde iba en el anillo). Aqui, lo de casi siempre (sin rampas, sin nada que recortar) va de cuatro en cuatro; lo raro lo sigue haciendo el bucle de antes.
// SALE BIT A BIT LO MISMO, tambien el tramado: cada muestra gasta dos pasos del generador (xorshift), y el generador es una cuenta de bits lineal, asi que se puede saltar: cuatro
// hilos de 63 muestras cada uno, el segundo empezando donde acaba el primero... y al final queda en el mismo numero (lo vigila --prueba-son60 igual).
using System;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace Rocola
{
    internal static partial class SalidaNueva
    {
        private static bool DeCuatro { get { return RocolaOsSonVectores.Puede; } }

        // mezcla[0..] += anillo[desde..] * g ('muestras' seguidas)
        internal static unsafe void SumaCon(float[] mezcla, int en, float[] anillo, int desde, int muestras, float g)
        {
            if (muestras <= 0) return;
            if (en < 0 || desde < 0 || en + muestras > mezcla.Length || desde + muestras > anillo.Length) throw new ArgumentOutOfRangeException(nameof(muestras));
            fixed (float* m = &mezcla[en], a = &anillo[desde])
            {
                int i = 0; Vector128<float> vg = Vector128.Create(g);
                if (DeCuatro) for (; i + 4 <= muestras; i += 4) Sse.Store(m + i, Sse.Add(Sse.LoadVector128(m + i), Sse.Multiply(Sse.LoadVector128(a + i), vg)));
                for (; i < muestras; i++) m[i] += a[i] * g;
            }
        }

        // EL VOLUMEN sin rampa: lo de siempre (todo numeros, nada sobre el techo y nada que recortar) de una vez. false = hay algo raro: no toco nada y lo hace el bucle de antes.
        // El pico despues del volumen es el de antes por el volumen: redondear no cambia cual es el mayor.
        internal static unsafe bool VolumenDeGolpe(float[] mezcla, int total, float g, float techo, ref float antes, ref double pico)
        {
            if (!DeCuatro || total > mezcla.Length) return false;
            fixed (float* m = mezcla)
            {
                Vector128<float> abs = Vector128.Create(0x7FFFFFFF).AsSingle(), finito = Vector128.Create(float.MaxValue), mx = Vector128<float>.Zero, malo = mx;
                int i = 0;
                for (; i + 4 <= total; i += 4)
                {
                    Vector128<float> a = Sse.And(Sse.LoadVector128(m + i), abs);
                    malo = Sse.Or(malo, Sse.CompareNotLessThanOrEqual(a, finito)); mx = Sse.Max(mx, a);
                }
                float p = Math.Max(Math.Max(mx.GetElement(0), mx.GetElement(1)), Math.Max(mx.GetElement(2), mx.GetElement(3)));
                bool raro = Sse.MoveMask(malo) != 0;
                for (; i < total; i++) { float a = Math.Abs(m[i]); if (!float.IsFinite(a)) raro = true; else if (a > p) p = a; }
                float ya = p * Math.Abs(g);
                if (raro || p > techo || !(ya <= 1f)) return false;
                if (p > antes) antes = p;
                if (ya > pico) pico = ya;
                if (g == 1f) return true;
                Vector128<float> vg = Vector128.Create(g);
                for (i = 0; i + 4 <= total; i += 4) Sse.Store(m + i, Sse.Multiply(Sse.LoadVector128(m + i), vg));
                for (; i < total; i++) m[i] *= g;
            }
            return true;
        }

        // LOS ULTIMOS 20 s: 'muestras' seguidas a enteros de 16 bits (redondeo al mas cercano, los medios hacia afuera)
        internal static unsafe int A16DeGolpe(float* m, short* a, int muestras)
        {
            int i = 0;
            if (!DeCuatro) return 0;
            Vector128<float> esc = Vector128.Create(32767f), signo = Vector128.Create(0x80000000u).AsSingle(), medio = Vector128.Create(0.5f);
            for (; i + 8 <= muestras; i += 8)
            {
                Vector128<float> v = Sse.Multiply(Sse.LoadVector128(m + i), esc), w = Sse.Multiply(Sse.LoadVector128(m + i + 4), esc);
                v = Sse.Add(v, Sse.Or(Sse.And(v, signo), medio)); w = Sse.Add(w, Sse.Or(Sse.And(w, signo), medio));
                Sse2.Store(a + i, Sse2.PackSignedSaturate(Sse2.ConvertToVector128Int32WithTruncation(v), Sse2.ConvertToVector128Int32WithTruncation(w)));
            }
            return i;
        }

        // ================================================================ LOS NUMEROS DE LA TARJETA, con su tramado (TPDF)
        internal const int Hebra = 63, Tanda = 4 * Hebra;   // (7 tandas justas en un periodo de 882 cuadros)
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static uint Paso(uint s) { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }
        private static readonly uint[] salto = CreaSalto();   // lo que hacen 2 * Hebra pasos a cada grupo de cuatro bits: ocho grupos de dieciseis
        private static uint[] CreaSalto()
        {
            uint[] t = new uint[8 * 16];
            for (int b = 0; b < 32; b++)
            {
                uint v = 1u << b; for (int k = 0; k < 2 * Hebra; k++) v = Paso(v);
                for (int q = 0; q < 16; q++) if ((q >> (b & 3) & 1) != 0) t[(b >> 2) * 16 + q] ^= v;
            }
            return t;
        }
        private static uint Salta(uint s) { uint r = 0; uint[] t = salto; for (int g = 0; g < 8; g++) r ^= t[g * 16 + (int)(s >> (4 * g) & 15)]; return r; }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static Vector128<uint> Pasos(Vector128<uint> s)
        {
            s = Sse2.Xor(s, Sse2.ShiftLeftLogical(s, 13)); s = Sse2.Xor(s, Sse2.ShiftRightLogical(s, 17)); return Sse2.Xor(s, Sse2.ShiftLeftLogical(s, 5));
        }
        // una tanda sin ningun cero (un cero va sin tramado y no gasta numeros: esa tanda la hace el bucle de antes). s: el generador, que queda como despues de 2 * Tanda pasos
        private static unsafe bool TandaDeGolpe(float* m, byte* sale, int formato, ref uint s)
        {
            Vector128<float> cero = Vector128<float>.Zero, hay = cero;
            for (int i = 0; i < Tanda; i += 4) hay = Sse.Or(hay, Sse.CompareEqual(Sse.LoadVector128(m + i), cero));
            if (Sse.MoveMask(hay) != 0) return false;
            double* t = stackalloc double[Tanda];
            {
                uint s1 = Salta(s), s2 = Salta(s1), s3 = Salta(s2);
                Vector128<uint> v = Vector128.Create(s, s1, s2, s3); Vector128<int> alto = Vector128.Create(int.MinValue);
                Vector128<double> esc = Vector128.Create(1.0 / 4294967296.0);
                for (double* p = t, fin = t + Hebra; p < fin; p++)
                {   // (a - b) / 2^32, exacto: con signo se restan igual (a los dos se les quita 2^31)
                    v = Pasos(v); Vector128<int> a = Sse2.Xor(v.AsInt32(), alto);
                    v = Pasos(v); Vector128<int> b = Sse2.Xor(v.AsInt32(), alto);
                    Vector128<double> d = Sse2.Multiply(Sse2.Subtract(Sse2.ConvertToVector128Double(a), Sse2.ConvertToVector128Double(b)), esc);
                    Vector128<double> e = Sse2.Multiply(Sse2.Subtract(Sse2.ConvertToVector128Double(Sse2.Shuffle(a, 0xEE)), Sse2.ConvertToVector128Double(Sse2.Shuffle(b, 0xEE))), esc);
                    Sse2.StoreLow(p, d); Sse2.StoreHigh(p + Hebra, d); Sse2.StoreLow(p + 2 * Hebra, e); Sse2.StoreHigh(p + 3 * Hebra, e);
                }
                s = v.GetElement(3);
            }
            bool dos = formato == SalidaNuevaPcm.S16_LE, tres = formato == SalidaNuevaPcm.S24_3LE;
            Vector128<double> k = Vector128.Create(dos ? 32767.0 : 8388607.0);
            Vector128<int> mas = Vector128.Create(dos ? 32767 : 8388607), menos = Vector128.Create(dos ? -32768 : -8388608);
            Vector128<byte> junta = Vector128.Create((byte)0, 1, 2, 4, 5, 6, 8, 9, 10, 12, 13, 14, 0x80, 0x80, 0x80, 0x80);
            for (int i = 0; i < Tanda; i += 4)
            {
                Vector128<float> x = Sse.LoadVector128(m + i);
                Vector128<int> a = Sse2.ConvertToVector128Int32(Sse2.Add(Sse2.Multiply(Sse2.ConvertToVector128Double(x), k), Sse2.LoadVector128(t + i)));   // (al mas cercano, los medios al par: Math.Round)
                Vector128<int> b = Sse2.ConvertToVector128Int32(Sse2.Add(Sse2.Multiply(Sse2.ConvertToVector128Double(Sse.MoveHighToLow(x, x)), k), Sse2.LoadVector128(t + i + 2)));
                a = Sse41.Max(Sse41.Min(Sse2.UnpackLow(a.AsInt64(), b.AsInt64()).AsInt32(), mas), menos);
                if (dos) { Sse2.StoreScalar((long*)sale, Sse2.PackSignedSaturate(a, a).AsInt64()); sale += 8; }
                else if (tres) { Vector128<byte> c = Ssse3.Shuffle(a.AsByte(), junta); Sse2.StoreScalar((long*)sale, c.AsInt64()); *(uint*)(sale + 8) = c.AsUInt32().GetElement(2); sale += 12; }
                else { Sse2.Store((int*)sale, Sse2.ShiftLeftLogical(a, 8)); sale += 16; }
            }
            return true;
        }
        internal static unsafe void Cuantiza(float[] m, byte[] sale, int total, int formato, ref uint s)
        {
            int bpm = formato == SalidaNuevaPcm.S16_LE ? 2 : formato == SalidaNuevaPcm.S24_3LE ? 3 : 4, i = 0;
            if (total <= 0) return;
            if (total > m.Length || total * bpm > sale.Length) throw new ArgumentOutOfRangeException(nameof(total));
            if (DeCuatro)
                fixed (float* pm = m) fixed (byte* ps = sale)
                    for (; i + Tanda <= total; i += Tanda)
                        if (!TandaDeGolpe(pm + i, ps + i * bpm, formato, ref s)) CuantizaDeUna(m, sale, i, i + Tanda, formato, ref s);
            CuantizaDeUna(m, sale, i, total, formato, ref s);
        }

        // LA PRUEBA (--prueba-son60 igual): lo de una en una contra lo de ahora, con lo raro tambien (ceros, -0, sobre el techo, sobre 1, no numeros). Devuelve cuantas vueltas salieron distintas.
        internal static int PruebaIguales(int vueltas, Random az)
        {
            int mal = 0, tandas = 0; int[] formatos = { SalidaNuevaPcm.S32_LE, SalidaNuevaPcm.S24_3LE, SalidaNuevaPcm.S16_LE };
            for (int v = 0; v < vueltas; v++)
            {
                int cuadros = v % 3 == 0 ? 882 : 1 + az.Next(1500), total = cuadros * 2, cap = cuadros + az.Next(3000), desde = az.Next(cap); float g = v % 4 == 0 ? 1f : (float)az.NextDouble(), vol = v % 5 == 0 ? 1f : v % 5 == 1 ? 0f : (float)az.NextDouble();
                float[] origen = new float[cap * 2];
                for (int i = 0; i < origen.Length; i++)
                {
                    origen[i] = (float)((az.NextDouble() * 2 - 1) * (v % 7 == 0 ? 1.2 : 0.8));
                    if (v % 6 == 1 && az.Next(300) == 0) origen[i] = az.Next(2) == 0 ? 0f : -0f;
                    if (v % 6 == 2 && i > cap && i < cap + 900) origen[i] = 0f;
                    if (v % 11 == 3 && az.Next(2000) == 0) origen[i] = az.Next(2) == 0 ? float.NaN : float.NegativeInfinity;
                    if (v % 11 == 4) origen[i] *= 1e-6f;
                }
                uint semilla = (uint)az.Next(1, int.MaxValue); string[] h = new string[2];
                for (int modo = 0; modo < 2; modo++)
                {
                    RocolaOsSonVectores.DeUno = modo == 0;
                    float[] m = new float[total]; float antes = 0f; double pico = 0.1; uint s = semilla; int f = formatos[v % 3], raras = 0;
                    int n1 = Math.Min(cuadros, cap - desde);
                    SumaCon(m, 0, origen, desde * 2, n1 * 2, g); SumaCon(m, n1 * 2, origen, 0, (cuadros - n1) * 2, g);
                    if (!VolumenDeGolpe(m, total, vol, 0.8913f, ref antes, ref pico))   // (el bucle de Mezcla)
                        for (int i = 0; i < total; i++) { float x0 = m[i]; if (!float.IsFinite(x0)) { x0 = 0f; raras++; } float a0 = Math.Abs(x0); if (a0 > antes) antes = a0; if (a0 > 0.8913f) raras += 1000; float x = x0 * vol, a = Math.Abs(x); if (a > pico) pico = a; if (a > 1f) { x = x > 0 ? 1f : -1f; raras++; } m[i] = x; }
                    else tandas++;
                    short[] a16 = new short[total]; int k; unsafe { fixed (float* pm = m) fixed (short* pa = a16) k = A16DeGolpe(pm, pa, total); }
                    for (; k < total; k++) { float w = m[k] * 32767f; int q = (int)(w >= 0f ? w + 0.5f : w - 0.5f); a16[k] = (short)Math.Max(-32768, Math.Min(32767, q)); }
                    byte[] sale = new byte[total * 4]; Cuantiza(m, sale, total, f, ref s);
                    using (System.Security.Cryptography.IncrementalHash ih = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256))
                    {
                        ih.AppendData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(m.AsSpan())); ih.AppendData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(a16.AsSpan())); ih.AppendData(sale);
                        ih.AppendData(BitConverter.GetBytes(antes)); ih.AppendData(BitConverter.GetBytes(pico)); ih.AppendData(BitConverter.GetBytes(s)); ih.AppendData(BitConverter.GetBytes(raras));
                        h[modo] = Convert.ToHexString(ih.GetHashAndReset());
                    }
                }
                RocolaOsSonVectores.DeUno = false;
                if (h[0] != h[1]) { mal++; if (mal < 6) Console.WriteLine("MAL  la tarjeta, vuelta " + v); }
            }
            if (tandas < vueltas / 4) { Console.WriteLine("MAL  casi nada fue de una vez: " + tandas); mal++; }
            return mal;
        }
    }
}
