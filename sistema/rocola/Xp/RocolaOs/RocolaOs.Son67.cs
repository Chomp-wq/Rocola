// LAS TECNICAS DEL BILLAR, DE DOS EN DOS (la 67). La 1 (tipo radio) pasa cada muestra por diez filtros que van por parejas naturales: el paso bajo y el paso alto de un mismo
// corte, con la misma entrada. Aqui cada pareja es un filtro de dos carriles en doble (128 bits). Las cuentas de cada carril son las de RocolaOsBq.Proc, con los mismos numeros
// y en el mismo orden: sale bit a bit lo de antes. Lo mismo la 4 (que reacciona) y el pasar a mono y de vuelta de las tres. Sin interruptor; RocolaOsSonVectores.DeUno (pruebas)
// vuelve al bucle de antes.
using System;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace Rocola
{
    internal struct RocolaOsBq2
    {
        internal Vector128<double> B0, B1, B2, A1, A2, Z1, Z2;
        internal RocolaOsBq2(in RocolaOsBq a, in RocolaOsBq b)
        {
            B0 = Vector128.Create(a.B0, b.B0); B1 = Vector128.Create(a.B1, b.B1); B2 = Vector128.Create(a.B2, b.B2);
            A1 = Vector128.Create(a.A1, b.A1); A2 = Vector128.Create(a.A2, b.A2); Z1 = Vector128.Create(a.Z1, b.Z1); Z2 = Vector128.Create(a.Z2, b.Z2);
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal Vector128<double> Proc(Vector128<double> x)
        {
            Vector128<double> y = Sse2.Add(Sse2.Multiply(B0, x), Z1);
            Z1 = Sse2.Add(Sse2.Subtract(Sse2.Multiply(B1, x), Sse2.Multiply(A1, y)), Z2);
            Z2 = Sse2.Subtract(Sse2.Multiply(B2, x), Sse2.Multiply(A2, y));
            return y;
        }
        internal void Deja(ref RocolaOsBq a, ref RocolaOsBq b) { a.Z1 = Z1.ToScalar(); a.Z2 = Z2.ToScalar(); b.Z1 = Z1.GetElement(1); b.Z2 = Z2.GetElement(1); }
        internal void DejaPrimero(ref RocolaOsBq a) { a.Z1 = Z1.ToScalar(); a.Z2 = Z2.ToScalar(); }
    }

    internal static unsafe partial class RocolaOsSonVectores
    {
        // (la izquierda + la derecha) por la mitad, en doble; lo que no es un numero, 0. b: k cuadros de dos canales
        internal static int Junta(float* b, double* m, int k)
        {
            Vector128<double> mitad = Vector128.Create(0.5), abs = Vector128.Create(0x7FFFFFFFFFFFFFFFL).AsDouble(), inf = Vector128.Create(double.PositiveInfinity);
            int i = 0;
            for (; i + 2 <= k; i += 2)
            {
                Vector128<float> v = Sse.LoadVector128(b + 2 * i);
                Vector128<double> p = Sse2.ConvertToVector128Double(v), q = Sse2.ConvertToVector128Double(Sse.MoveHighToLow(v, v));
                Vector128<double> s = Sse2.Multiply(mitad, Sse2.Add(Sse2.UnpackLow(p, q), Sse2.UnpackHigh(p, q)));
                Sse2.Store(m + i, Sse2.And(s, Sse2.CompareLessThan(Sse2.And(s, abs), inf)));
            }
            return i;
        }
        // de vuelta a coma flotante, la misma en los dos canales
        internal static int Reparte(double* m, float* b, int k)
        {
            int i = 0;
            for (; i + 2 <= k; i += 2) { Vector128<float> f = Sse2.ConvertToVector128Single(Sse2.LoadVector128(m + i)); Sse.Store(b + 2 * i, Sse.UnpackLow(f, f)); }
            return i;
        }
    }

    internal sealed partial class RocolaOsRadio
    {
        // un trozo por las parejas: [bajo 1, alto 1] dos veces; [detector, el que gira lo de abajo]; [bajo 2, alto 2] dos veces
        private unsafe void DeDosEnDos(double[] xa, int o, int k)
        {
            RocolaOsBq2 f1 = new RocolaOsBq2(l1a, h1a), f2 = new RocolaOsBq2(l1b, h1b), f3 = new RocolaOsBq2(l2a, h2a), f4 = new RocolaOsBq2(l2b, h2b), f0 = new RocolaOsBq2(hpDet, ap);
            Vector128<double> niv = Vector128.Create(pRapida, pLenta), aNiv = Vector128.Create(aRapida, aLenta);
            Vector128<double> p12 = Vector128.Create(pb[1], pb[2]), at = Vector128.Create(aAt[1], aAt[2]), su = Vector128.Create(aSu[1], aSu[2]);
            Vector128<double> p0 = Vector128.CreateScalar(pb[0]), at0 = Vector128.CreateScalar(aAt[0]), su0 = Vector128.CreateScalar(aSu[0]);
            Vector128<double> k12 = Vector128.Create(c1, c2);
            double k0 = c0, g = gl, gG = G, codo = codoLin, techo = techoLin; long rec = 0;
            fixed (double* x0 = &xa[o])
                for (double* p = x0, fin = x0 + k; p < fin; p++)
                {
                    Vector128<double> v = Vector128.Create(*p);
                    Vector128<double> a = f2.Proc(f1.Proc(v));                       // [grave, el resto]
                    Vector128<double> d = f0.Proc(Sse2.UnpackLow(v, a));             // [detector, grave girado]
                    Vector128<double> mh = f4.Proc(f3.Proc(Sse2.UnpackHigh(a, a)));   // [medio, agudo]
                    Vector128<double> d2 = Sse2.Multiply(d, d);
                    niv = Sse2.Add(niv, Sse2.Multiply(aNiv, Sse2.Subtract(Sse2.UnpackLow(d2, d2), niv)));
                    Vector128<double> s0 = Sse2.UnpackHigh(d2, d2), s = Sse2.Multiply(mh, mh);
                    p0 = Sse2.AddScalar(p0, Sse2.MultiplyScalar(Sse41.BlendVariable(su0, at0, Sse2.CompareGreaterThan(s0, p0)), Sse2.SubtractScalar(s0, p0)));
                    p12 = Sse2.Add(p12, Sse2.Multiply(Sse41.BlendVariable(su, at, Sse2.CompareGreaterThan(s, p12)), Sse2.Subtract(s, p12)));
                    Vector128<double> mk = Sse2.Multiply(mh, k12);
                    double y = (d.GetElement(1) * k0 + mk.ToScalar() + mk.GetElement(1)) * g;
                    double u = y * gG;
                    if (Math.Abs(u) > codo) { u = Recorta(u, codo, techo); y = u / gG; rec++; }
                    *p = y;
                }
            f1.Deja(ref l1a, ref h1a); f2.Deja(ref l1b, ref h1b); f3.Deja(ref l2a, ref h2a); f4.Deja(ref l2b, ref h2b); f0.Deja(ref hpDet, ref ap);
            pRapida = niv.ToScalar(); pLenta = niv.GetElement(1); pb[0] = p0.ToScalar(); pb[1] = p12.ToScalar(); pb[2] = p12.GetElement(1);
            Recortadas += rec;
            if (rec != 0) System.Threading.Interlocked.Add(ref RecortadasDeTodas, rec);
        }
    }

    internal sealed partial class RocolaOsReactivoEq
    {
        // [el cuerpo, las durezas] y [las eses, la primera campana]: los cuatro leen lo mismo
        private unsafe void DeDosEnDos(double[] xa, int o, int k, bool u3, bool uS)
        {
            RocolaOsBq2 f = new RocolaOsBq2(bRef, b3), h = new RocolaOsBq2(bS, c3); RocolaOsBq kS = cS;
            Vector128<double> q = Vector128.Create(pRef, p3), qS = Vector128.CreateScalar(pS), ap = Vector128.Create(aPot);
            fixed (double* x0 = &xa[o])
                for (double* p = x0, fin = x0 + k; p < fin; p++)
                {
                    Vector128<double> v = Vector128.Create(*p), a = f.Proc(v), b = h.Proc(v);
                    q = Sse2.Add(q, Sse2.Multiply(ap, Sse2.Subtract(Sse2.Multiply(a, a), q)));
                    qS = Sse2.AddScalar(qS, Sse2.MultiplyScalar(ap, Sse2.SubtractScalar(Sse2.MultiplyScalar(b, b), qS)));
                    if (u3 || uS) { double w = u3 ? b.GetElement(1) : *p; *p = uS ? kS.Proc(w) : w; }
                }
            f.Deja(ref bRef, ref b3); if (u3) h.Deja(ref bS, ref c3); else h.DejaPrimero(ref bS); cS = kS;
            pRef = q.ToScalar(); p3 = q.GetElement(1); pS = qS.ToScalar();
        }
    }

    // LA SONORIDAD DE SALIDA: los dos canales a la vez (la izquierda y la derecha llevan los mismos filtros), con las mismas cuentas y en el mismo orden
    internal sealed partial class SalidaNuevaSonoridad
    {
        private unsafe void DosEnUno(float[] x, int o, int fin)
        {
            if (fin <= o) return;
            if (o < 0 || fin > x.Length) throw new ArgumentOutOfRangeException(nameof(o));
            Vector128<double> x1 = Vector128.Create(lx1, rx1), x2 = Vector128.Create(lx2, rx2), s1 = Vector128.Create(ls1, rs1), s2 = Vector128.Create(ls2, rs2), t1 = Vector128.Create(lt1, rt1), t2 = Vector128.Create(lt2, rt2);
            Vector128<double> B0 = Vector128.Create(b0), B1 = Vector128.Create(b1), B2 = Vector128.Create(b2), A1 = Vector128.Create(a1), A2 = Vector128.Create(a2), R1 = Vector128.Create(r1), R2 = Vector128.Create(r2), Dos = Vector128.Create(2.0);
            double e = subE;
            fixed (float* p0 = x)
            {
                float* p = p0 + o, q = p0 + fin;
                while (p < q)
                {
                    long van = Math.Min((q - p) / 2, finSub - cuadros);
                    if (van < 1) van = 1;
                    for (float* a = p + 2 * van; p < a; p += 2)
                    {
                        Vector128<double> v = Sse2.ConvertToVector128Double(Vector128.CreateScalarUnsafe(*(long*)p).AsSingle());
                        Vector128<double> s = Sse2.Subtract(Sse2.Subtract(Sse2.Add(Sse2.Add(Sse2.Multiply(B0, v), Sse2.Multiply(B1, x1)), Sse2.Multiply(B2, x2)), Sse2.Multiply(A1, s1)), Sse2.Multiply(A2, s2));
                        Vector128<double> t = Sse2.Subtract(Sse2.Subtract(Sse2.Add(Sse2.Subtract(s, Sse2.Multiply(Dos, s1)), s2), Sse2.Multiply(R1, t1)), Sse2.Multiply(R2, t2));
                        x2 = x1; x1 = v; s2 = s1; s1 = s; t2 = t1; t1 = t;
                        t = Sse2.Multiply(t, t);
                        e += Sse2.AddScalar(t, Sse2.UnpackHigh(t, t)).ToScalar();
                    }
                    subN += van; cuadros += van;
                    if (cuadros == finSub)
                    {
                        subE100.Add(e); subN100.Add((int)subN); e = 0; subN = 0;
                        if (Math.Abs(s1.GetElement(0)) < 1e-25) { s1 = s1.WithElement(0, 0.0); s2 = s2.WithElement(0, 0.0); t1 = t1.WithElement(0, 0.0); t2 = t2.WithElement(0, 0.0); }
                        if (Math.Abs(s1.GetElement(1)) < 1e-25) { s1 = s1.WithElement(1, 0.0); s2 = s2.WithElement(1, 0.0); t1 = t1.WithElement(1, 0.0); t2 = t2.WithElement(1, 0.0); }
                        indiceSub++;
                        finSub = (long)(indiceSub + 1) * tasa / 10;
                    }
                }
            }
            subE = e;
            lx1 = x1.GetElement(0); rx1 = x1.GetElement(1); lx2 = x2.GetElement(0); rx2 = x2.GetElement(1); ls1 = s1.GetElement(0); rs1 = s1.GetElement(1); ls2 = s2.GetElement(0); rs2 = s2.GetElement(1);
            lt1 = t1.GetElement(0); rt1 = t1.GetElement(1); lt2 = t2.GetElement(0); rt2 = t2.GetElement(1);
        }
    }
}
