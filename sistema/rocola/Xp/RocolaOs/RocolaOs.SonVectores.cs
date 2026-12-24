// LOS FILTROS DEL SONIDO, VARIOS A LA VEZ (la 60, 24-12-2026). Un filtro recursivo espera a su muestra anterior, y varios en serie se esperan ademas unos a otros: el
// procesador pasa el tiempo esperando sumas, no sumando. AQUI CADA FILTRO VA UN CUADRO DETRAS DEL QUE LE DA DE COMER, como en una linea de montaje: mientras el primero hace
// el cuadro 20, el segundo hace el 19 y el ultimo el 11. Asi en cada paso ninguno espera a otro y se hacen de cuatro en cuatro (float) o de dos en dos (double) con las
// instrucciones de 128 bits que tiene cualquier equipo de la rocola.
// LAS CUENTAS SON LAS MISMAS, con los mismos numeros y en el mismo orden para cada filtro y cada cuadro: sale bit a bit lo de antes (lo vigila --prueba-son60 igual). Las
// puntas (cuando la linea se llena y se vacia) se hacen aparte, y el estado queda como lo dejaba el bucle de antes.
// No llevan interruptor: no cambian nada. 'DeUno' vuelve al bucle de antes (solo pruebas).
using System;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace Rocola
{
    internal static unsafe partial class RocolaOsSonVectores
    {
        internal static bool DeUno;
        internal static bool Puede { get { return Ssse3.IsSupported && Sse41.IsSupported && !DeUno; } }

        // ================================================================ EL ESPECTRO DE LA AURORA (Form1.Video.cs, ReportAudioBlock)
        // Siete paso bajos de tres polos sobre la mezcla mono (y la mezcla misma): lo que hay entre dos vecinos es una banda. Los siete a la vez (cuatro y tres), y sus tres polos
        // en fila. 'filas' recibe, por cuadro, los cuadrados de las ocho bandas. est: los siete primeros polos, los siete segundos y los siete terceros, de ocho en ocho.
        internal const int Peldanos = 7, Tramo = Desnormales.Cada / 2;   // (Tramo: cuadros de dos canales entre limpieza y limpieza)
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static Vector128<float> Polo(Vector128<float> pv, Vector128<float> x, Vector128<float> c) { return Sse.Add(pv, Sse.Multiply(Sse.Subtract(x, pv), c)); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void Bandas(float* fila, Vector128<float> a, Vector128<float> b, float* m)
        {
            b = Sse41.Insert(b, Sse.LoadScalarVector128(m), 0x30);
            Vector128<float> da = Sse.Subtract(a, Sse2.ShiftLeftLogical128BitLane(a.AsByte(), 4).AsSingle()), db = Sse.Subtract(b, Ssse3.AlignRight(b.AsByte(), a.AsByte(), 12).AsSingle());
            Sse.Store(fila, Sse.Multiply(da, da)); Sse.Store(fila + 4, Sse.Multiply(db, db));
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static Vector128<float> Igualados(float* m) { Vector128<float> v = Sse.LoadScalarVector128(m); return Sse.Shuffle(v, v, 0); }
        // un tramo de 1 a Tramo cuadros de 'b' (dos canales); limpia: antes, los restos diminutos de los polos a cero (Desnormales.cs)
        internal static void Espectro(float* b, int n, float* coef, float* est, bool limpia, float* filas)
        {
            float* m = stackalloc float[Tramo + 4];
            {   // la mezcla mono de cada cuadro: (0 + izquierda + derecha) por la mitad
                Vector128<float> mitad = Vector128.Create(0.5f); int i = 0;
                for (; i + 4 <= n; i += 4)
                {
                    Vector128<float> p = Sse.LoadVector128(b + 2 * i), q = Sse.LoadVector128(b + 2 * i + 4);
                    Sse.Store(m + i, Sse.Multiply(Sse.Add(Sse.Add(Vector128<float>.Zero, Sse.Shuffle(p, q, 0x88)), Sse.Shuffle(p, q, 0xDD)), mitad));
                }
                for (; i < n; i++) { float s = 0f; s += b[2 * i]; s += b[2 * i + 1]; m[i] = s * 0.5f; }
            }
            if (limpia)
            {
                Vector128<float> abs = Vector128.Create(0x7FFFFFFF).AsSingle(), tope = Vector128.Create(Desnormales.TopeFloat);
                for (int k = 0; k < 24; k += 4) { Vector128<float> v = Sse.LoadVector128(est + k); Sse.Store(est + k, Sse.AndNot(Sse.CompareLessThan(Sse.And(v, abs), tope), v)); }
            }
            Vector128<float> ca = Sse.LoadVector128(coef), cb = Sse.LoadVector128(coef + 4);
            Vector128<float> a0 = Sse.LoadVector128(est), b0 = Sse.LoadVector128(est + 4), a1 = Sse.LoadVector128(est + 8), b1 = Sse.LoadVector128(est + 12), a2 = Sse.LoadVector128(est + 16), b2 = Sse.LoadVector128(est + 20);
            Vector128<float> x = Igualados(m);
            a0 = Polo(a0, x, ca); b0 = Polo(b0, x, cb);
            if (n > 1)
            {
                x = Igualados(m + 1);
                a1 = Polo(a1, a0, ca); b1 = Polo(b1, b0, cb);
                a0 = Polo(a0, x, ca); b0 = Polo(b0, x, cb);
                for (float* fin = m + n, p = m + 2; p < fin; p++, filas += 8)
                {
                    x = Igualados(p);
                    a2 = Polo(a2, a1, ca); b2 = Polo(b2, b1, cb);
                    a1 = Polo(a1, a0, ca); b1 = Polo(b1, b0, cb);
                    a0 = Polo(a0, x, ca); b0 = Polo(b0, x, cb);
                    Bandas(filas, a2, b2, p - 2);
                }
                a2 = Polo(a2, a1, ca); b2 = Polo(b2, b1, cb);
                Bandas(filas, a2, b2, m + n - 2); filas += 8;
            }
            a1 = Polo(a1, a0, ca); b1 = Polo(b1, b0, cb);
            a2 = Polo(a2, a1, ca); b2 = Polo(b2, b1, cb);
            Bandas(filas, a2, b2, m + n - 1);
            Sse.Store(est, a0); Sse.Store(est + 4, b0); Sse.Store(est + 8, a1); Sse.Store(est + 12, b1); Sse.Store(est + 16, a2); Sse.Store(est + 20, b2);
        }

        // ================================================================ LOS FILTROS DE SEGUNDO ORDEN EN SERIE (el ecualizador, RocolaOsEqDuenoPieza)
        // 'filtros' de 1 a 10, uno detras de otro, sobre un canal (un float de cada dos). co: 5 por filtro (b0 b1 b2 a1 a2); st: 4 por filtro (x1 x2 y1 y2). La misma cuenta que
        // el bucle de antes: y = b0*x + b1*x1 + b2*x2 - a1*y1 - a2*y2, y lo que baja de 1e-30 a cero.
        internal const int SerieMax = 10;
        private struct Par { internal Vector128<double> C0, C1, C2, C3, C4, XA, XB, Y1, Y2; }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static double Uno(double v, double* c, double* s)
        {
            double y = c[0] * v + c[1] * s[0] + c[2] * s[1] - c[3] * s[2] - c[4] * s[3];
            if (y < 1e-30 && y > -1e-30) y = 0.0;
            s[1] = s[0]; s[0] = v; s[3] = s[2]; s[2] = y;
            return y;
        }
        internal static void Serie(float* b, int cuadros, double* co, double* st, int filtros)
        {
            int cola = filtros - 1, pares = (filtros + 1) / 2, ult = cola >> 1; bool alta = (cola & 1) != 0;
            if (cuadros < 2 * filtros) { for (int t = 0; t < cuadros; t++) { double v = b[2 * t]; for (int k = 0; k < filtros; k++) v = Uno(v, co + 5 * k, st + 4 * k); b[2 * t] = (float)v; } return; }
            for (int t = 0; t < cola; t++) { double v = b[2 * t]; for (int k = 0; k < cola - t; k++) v = Uno(v, co + 5 * k, st + 4 * k); }
            Par* ps = stackalloc Par[SerieMax / 2];
            for (int j = 0; j < pares; j++)
            {
                int k = 2 * j; bool dos = k + 1 < filtros; double* c = co + 5 * k, s = st + 4 * k;
                ps[j].C0 = Vector128.Create(c[0], dos ? c[5] : 0.0); ps[j].C1 = Vector128.Create(c[1], dos ? c[6] : 0.0); ps[j].C2 = Vector128.Create(c[2], dos ? c[7] : 0.0);
                ps[j].C3 = Vector128.Create(c[3], dos ? c[8] : 0.0); ps[j].C4 = Vector128.Create(c[4], dos ? c[9] : 0.0);
                ps[j].XA = Vector128.Create(s[0], dos ? s[4] : 0.0); ps[j].XB = Vector128.Create(s[1], dos ? s[5] : 0.0);
                ps[j].Y1 = Vector128.Create(s[2], dos ? s[6] : 0.0); ps[j].Y2 = Vector128.Create(s[3], dos ? s[7] : 0.0);
            }
            Vector128<double> abs = Vector128.Create(0x7FFFFFFFFFFFFFFFL).AsDouble(), tope = Vector128.Create(1e-30);
            int i = cola; float* sale = b;
            for (; i + 1 < cuadros; i += 2, sale += 4)
            {   // de dos en dos cuadros: asi la entrada de hace uno y la de hace dos solo cambian de papel (no se copian)
                Vector128<double> ant = Vector128.Create((double)b[2 * i]), y = default;
                for (Par* p = ps, f = ps + pares; p < f; p++)
                {
                    Vector128<double> y1 = p->Y1, v = Sse2.Shuffle(ant, y1, 1);   // [lo que saco el filtro de antes en el paso anterior]
                    ant = y1;
                    y = Sse2.Subtract(Sse2.Subtract(Sse2.Add(Sse2.Add(Sse2.Multiply(p->C0, v), Sse2.Multiply(p->C1, p->XA)), Sse2.Multiply(p->C2, p->XB)), Sse2.Multiply(p->C3, y1)), Sse2.Multiply(p->C4, p->Y2));
                    y = Sse2.AndNot(Sse2.CompareLessThan(Sse2.And(y, abs), tope), y);
                    p->XB = v; p->Y2 = y;
                    if (p == ps + ult) sale[0] = (float)(alta ? y.GetElement(1) : y.ToScalar());
                }
                ant = Vector128.Create((double)b[2 * i + 2]);
                for (Par* p = ps, f = ps + pares; p < f; p++)
                {
                    Vector128<double> y1 = p->Y2, v = Sse2.Shuffle(ant, y1, 1);
                    ant = y1;
                    y = Sse2.Subtract(Sse2.Subtract(Sse2.Add(Sse2.Add(Sse2.Multiply(p->C0, v), Sse2.Multiply(p->C1, p->XB)), Sse2.Multiply(p->C2, p->XA)), Sse2.Multiply(p->C3, y1)), Sse2.Multiply(p->C4, p->Y1));
                    y = Sse2.AndNot(Sse2.CompareLessThan(Sse2.And(y, abs), tope), y);
                    p->XA = v; p->Y1 = y;
                    if (p == ps + ult) sale[2] = (float)(alta ? y.GetElement(1) : y.ToScalar());
                }
            }
            for (int j = 0; j < pares; j++)
            {
                double* s = st + 8 * j;
                s[0] = ps[j].XA.ToScalar(); s[1] = ps[j].XB.ToScalar(); s[2] = ps[j].Y1.ToScalar(); s[3] = ps[j].Y2.ToScalar();
                if (2 * j + 1 < filtros) { s[4] = ps[j].XA.GetElement(1); s[5] = ps[j].XB.GetElement(1); s[6] = ps[j].Y1.GetElement(1); s[7] = ps[j].Y2.GetElement(1); }
            }
            // la punta de salida: el filtro k lleva hechos los cuadros hasta i - 1 - k
            for (int t = i - cola; t < cuadros; t++)
            {
                int k0 = Math.Max(0, i - t); double v = k0 == 0 ? b[2 * t] : st[4 * (k0 - 1) + 2];
                for (int k = k0; k < filtros; k++) v = Uno(v, co + 5 * k, st + 4 * k);
                b[2 * t] = (float)v;
            }
        }
    }

    // ================================================================ LO SENCILLO: por un numero, y copiar de un anillo
    internal static unsafe partial class RocolaOsSonVectores
    {
        // b[o..fin) *= g
        internal static void Por(float[] b, int o, int fin, float g)
        {
            int i = o;
            if (Puede && o >= 0 && fin <= b.Length && fin - o >= 4)
                fixed (float* p = b) { Vector128<float> v = Vector128.Create(g); for (; i + 4 <= fin; i += 4) Sse.Store(p + i, Sse.Multiply(Sse.LoadVector128(p + i), v)); }
            for (; i < fin; i++) b[i] *= g;
        }
        // LOS GOLPES SUELTOS sin rampa (RocolaOsGolpes.Aplica): b *= g de cuatro en cuatro hasta donde alguna de las cuatro llega al codo (o no es un numero). Devuelve donde se
        // quedo: esas las hace el bucle de siempre. (float por float en double es exacto: pasarlo a float es el mismo redondeo que multiplicar en float. Y si el producto
        // redondeado no llega al mayor float que cabe bajo el codo, el exacto tampoco.)
        internal static int PorSiCabe(float[] b, int i, int fin, float g, double codo)
        {
            if (!Puede || i < 0 || fin > b.Length || i + 4 > fin) return i;
            float c = (float)codo; if (c > codo) c = MathF.BitDecrement(c);
            Vector128<float> v = Vector128.Create(g), vc = Vector128.Create(c), abs = Vector128.Create(0x7FFFFFFF).AsSingle();
            fixed (float* p = b)
                for (; i + 4 <= fin; i += 4)
                {
                    Vector128<float> y = Sse.Multiply(Sse.LoadVector128(p + i), v);
                    if (Sse.MoveMask(Sse.CompareNotLessThan(Sse.And(y, abs), vc)) != 0) break;
                    Sse.Store(p + i, y);
                }
            return i;
        }
        // LA BOMBA (Codigo/BombaSonido.cs): k muestras del anillo desde 'ini' (dando la vuelta) a 'sale', o de 'entra' al anillo. Devuelve donde queda. Con direcciones y no con
        // Array.Copy: el arreglo de fuera puede ser una vista de bytes.
        internal static int DelAnillo(float[] anillo, int ini, float[] sale, int o, int k)
        {
            int a = Math.Min(k, anillo.Length - ini);
            Copia(ref anillo[ini], ref sale[o], a); if (k > a) Copia(ref anillo[0], ref sale[o + a], k - a);
            ini += k; return ini >= anillo.Length ? ini - anillo.Length : ini;
        }
        internal static int AlAnillo(float[] entra, float[] anillo, int p, int k)
        {
            int a = Math.Min(k, anillo.Length - p);
            Copia(ref entra[0], ref anillo[p], a); if (k > a) Copia(ref entra[a], ref anillo[0], k - a);
            return k;
        }
        private static void Copia(ref float de, ref float a, int k)
        { System.Runtime.InteropServices.MemoryMarshal.CreateReadOnlySpan(ref de, k).CopyTo(System.Runtime.InteropServices.MemoryMarshal.CreateSpan(ref a, k)); }
    }

    public partial class Form1
    {
        // EL PULSO Y LA AURORA DE UNA LECTURA (lo llama el bucle de ReportAudioBlock, g2770): el espectro de arriba, por tramos de limpieza a limpieza, y las mismas sumas en el
        // mismo orden. Devuelve cuantos trozos hizo: todos, o 0 si la lectura no es la de siempre (mono, a medias, corta, sin aurora) y la hace el bucle de antes.
        private unsafe int RocolaOsPulsoDeGolpe(float[] buffer, int offset, int count, int chunks, int len, int ch, float[] tLo, float[] tMid, float[] tHi, float[] tEsp, ref float lpA, ref float lpB,
            float[] coef, float[] estado, double[] fino, ref int nFino, int largoFino, int samplesPerSec)
        {
            const int Tramo = RocolaOsSonVectores.Tramo, Peldanos = RocolaOsSonVectores.Peldanos;
            int n = count >> 1;
            if (tEsp == null || fino == null || ch != 2 || (count & 1) != 0 || n < 16 || (limpiaPulso & 1) != 0 || SpecCortes.Length != Peldanos || SpecPolos != 3
                || offset < 0 || offset + count > buffer.Length || !RocolaOsSonVectores.Puede) return 0;
            const float A1 = 0.012f, A2 = 0.13f;   // (los de ReportAudioBlock)
            float* filas = stackalloc float[Tramo * 8], est = stackalloc float[24], co = stackalloc float[8];
            for (int k = 0; k < Peldanos; k++) { co[k] = coef[k]; for (int p = 0; p < 3; p++) est[8 * p + k] = estado[3 * k + p]; }
            co[7] = est[7] = est[15] = est[23] = 0f;
            double* su = stackalloc double[8];
            fixed (float* b = &buffer[offset])
            fixed (double* ac = fino)
            {
                float lp1 = lpA, lp2 = lpB;
                Vector128<double> f0 = Sse2.LoadVector128(ac), f1 = Sse2.LoadVector128(ac + 2), f2 = Sse2.LoadVector128(ac + 4), f3 = Sse2.LoadVector128(ac + 6);
                Vector128<double> e0 = Vector128<double>.Zero, e1 = e0, e2 = e0, e3 = e0;
                double sumLo = 0, sumMid = 0, sumHi = 0;
                int c = 0, i = 0, ini = 0, fin = chunks == 1 ? count : len, cuadros = 0;
                bool limpia = false;   // el primer tramo no la lleva: acaba donde toca la primera
                for (int t0 = 0, t1 = Math.Min(n, Tramo - 1 - limpiaPulso / 2); t0 < n; t0 = t1, t1 = Math.Min(n, t1 + Tramo), limpia = true)
                {
                    if (t1 == t0) continue;   // (la limpieza toca ya en el primer cuadro)
                    RocolaOsSonVectores.Espectro(b + 2 * t0, t1 - t0, co, est, limpia, filas);
                    bool falta = limpia;   // (la de los dos filtros del pulso va al acabar el primer cuadro del tramo)
                    float* r = filas;
                    while (i < 2 * t1)
                    {
                        float v, lo, mid, hi;
                        if ((i & 1) == 0)
                        {
                            v = b[i];   // la izquierda
                            lp1 += (v - lp1) * A1; lp2 += (v - lp2) * A2;
                            lo = lp1; mid = lp2 - lp1; hi = v - lp2;
                            sumLo += lo * lo; sumMid += mid * mid; sumHi += hi * hi;
                            i++;
                        }
                        if (i < fin)
                        {   // cuadros enteros hasta lo primero que toque: el final del trozo, el del tramo, la limpieza o el cierre de la aurora fina
                            int van = falta ? 1 : Math.Min((Math.Min(fin, 2 * t1) - i + 1) >> 1, Math.Max(1, largoFino - nFino));
                            cuadros += van; nFino += van;
                            for (; ; r += 8)
                            {
                                v = b[i];   // la derecha
                                lp1 += (v - lp1) * A1; lp2 += (v - lp2) * A2;
                                lo = lp1; mid = lp2 - lp1; hi = v - lp2;
                                sumLo += lo * lo; sumMid += mid * mid; sumHi += hi * hi;
                                Vector128<double> g0 = Sse2.ConvertToVector128Double(Sse.LoadLow(default, r)), g1 = Sse2.ConvertToVector128Double(Sse.LoadLow(default, r + 2));
                                Vector128<double> g2 = Sse2.ConvertToVector128Double(Sse.LoadLow(default, r + 4)), g3 = Sse2.ConvertToVector128Double(Sse.LoadLow(default, r + 6));
                                e0 = Sse2.Add(e0, g0); e1 = Sse2.Add(e1, g1); e2 = Sse2.Add(e2, g2); e3 = Sse2.Add(e3, g3);
                                f0 = Sse2.Add(f0, g0); f1 = Sse2.Add(f1, g1); f2 = Sse2.Add(f2, g2); f3 = Sse2.Add(f3, g3);
                                i++;
                                if (--van == 0) { r += 8; break; }
                                v = b[i++];   // la izquierda del siguiente
                                lp1 += (v - lp1) * A1; lp2 += (v - lp2) * A2;
                                lo = lp1; mid = lp2 - lp1; hi = v - lp2;
                                sumLo += lo * lo; sumMid += mid * mid; sumHi += hi * hi;
                            }
                            if (falta) { falta = false; lp1 = Desnormales.Limpia(lp1); lp2 = Desnormales.Limpia(lp2); }
                            if (nFino >= largoFino)
                            {
                                Sse2.Store(ac, f0); Sse2.Store(ac + 2, f1); Sse2.Store(ac + 4, f2); Sse2.Store(ac + 6, f3);
                                AuroraFinaCierra(nFino, i, samplesPerSec); nFino = 0;
                                f0 = Sse2.LoadVector128(ac); f1 = Sse2.LoadVector128(ac + 2); f2 = Sse2.LoadVector128(ac + 4); f3 = Sse2.LoadVector128(ac + 6);
                            }
                        }
                        if (i >= fin)
                        {   // el trozo acabo (puede ser a medio cuadro: su derecha es ya del siguiente)
                            int muestras = Math.Max(1, fin - ini), ne = Math.Max(1, cuadros);
                            tLo[c] = (float)Math.Sqrt(sumLo / muestras); tMid[c] = (float)Math.Sqrt(sumMid / muestras); tHi[c] = (float)Math.Sqrt(sumHi / muestras);
                            Sse2.Store(su, e0); Sse2.Store(su + 2, e1); Sse2.Store(su + 4, e2); Sse2.Store(su + 6, e3);
                            for (int k = 0; k < SpecBands; k++) tEsp[c * SpecBands + k] = (float)Math.Sqrt(su[k] / ne);
                            c++; ini = fin; fin = c >= chunks - 1 ? count : fin + len; cuadros = 0;
                            sumLo = sumMid = sumHi = 0; e0 = e1 = e2 = e3 = Vector128<double>.Zero;
                        }
                    }
                }
                Sse2.Store(ac, f0); Sse2.Store(ac + 2, f1); Sse2.Store(ac + 4, f2); Sse2.Store(ac + 6, f3);
                lpA = lp1; lpB = lp2;
            }
            for (int k = 0; k < Peldanos; k++) for (int p = 0; p < 3; p++) estado[3 * k + p] = est[8 * p + k];
            limpiaPulso = (limpiaPulso + count) % Desnormales.Cada;
            return chunks;
        }
    }
}
