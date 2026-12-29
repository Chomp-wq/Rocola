// (la 67, solo rendimiento) LAS CUENTAS EN SERIE DE MEDIR UNA CANCION, JUNTAS Y CON VECTORES DE 128. Todo da lo mismo BIT A BIT que las de antes, que
// siguen en su sitio para lo que aqui no entra (mono, un cuadro partido, numeros que no son de -8 a 8): el analisis de la ficha con el pre-eco, lo crudo con
// el zumbido, el lector de Huffman (tambien el del relleno de agudos al sonar) y la sonoridad con las diez sondas.
// (--prueba-medida-menos piezas y canciones, --prueba-medida-ligera medidor y renglon, --prueba-vec59, contra el programa de antes)
using System;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace Rocola
{
    internal static class RocolaOsMedidaJunta
    {
        // ¿todas las muestras son numeros de -8 a 8? (y de paso, nada mas)
        internal static unsafe bool Sano(float* p, int n)
        {
            Vector128<float> abs = Vector128.Create(0x7FFFFFFF).AsSingle(), ocho = Vector128.Create(8f), mal = Vector128<float>.Zero;
            int i = 0;
            for (; i + 8 <= n; i += 8)
                mal = Sse.Or(mal, Sse.Or(Sse.CompareNotLessThanOrEqual(Sse.And(Sse.LoadVector128(p + i), abs), ocho), Sse.CompareNotLessThanOrEqual(Sse.And(Sse.LoadVector128(p + i + 4), abs), ocho)));
            if (Sse.MoveMask(mal) != 0) return false;
            for (; i < n; i++) if (!(p[i] >= -8f && p[i] <= 8f)) return false;
            return true;
        }
        internal static unsafe float Mayor(float* p, int n, float m0)
        {
            Vector128<float> abs = Vector128.Create(0x7FFFFFFF).AsSingle(), m = Vector128.Create(m0);
            int i = 0;
            for (; i + 4 <= n; i += 4) m = Sse.Max(m, Sse.And(Sse.LoadVector128(p + i), abs));
            m = Sse.Max(m, Sse.MoveHighToLow(m, m)); float s = Sse.MaxScalar(m, Sse.Shuffle(m, m, 1)).ToScalar();
            for (; i < n; i++) { float a = Math.Abs(p[i]); if (a > s) s = a; }
            return s;
        }
    }

    internal sealed partial class RocolaOsPreEcoMedidor
    {
        internal bool EnPar { get { return canales == 2 && fase == 0; } }
        internal int FaltanBloque { get { return largoBloque - enBloque; } }
        internal struct Estado { internal double B0, B1, B2, A1, A2, X1, X2, Y1, Y2, Suma; }
        internal void Toma(out Estado e) { e.B0 = b0; e.B1 = b1; e.B2 = b2; e.A1 = a1; e.A2 = a2; e.X1 = x1; e.X2 = x2; e.Y1 = y1; e.Y2 = y2; e.Suma = sumaBloque; }
        internal void Deja(in Estado e) { x1 = e.X1; x2 = e.X2; y1 = e.Y1; y2 = e.Y2; sumaBloque = e.Suma; }
        // 'k' cuadros mas de este bloque (la suma ya en 'suma'); al completarlo, su nivel y la busqueda de golpes
        internal double Avanza(int k, double suma)
        {
            enBloque += k;
            if (enBloque < largoBloque) return suma;
            enBloque = 0;
            edb[(int)(bloques % Anillo)] = 10.0 * Math.Log10(suma / largoBloque + 1e-14);
            sumaBloque = 0.0; bloques++; Mira();
            return 0.0;
        }
    }

    internal sealed partial class RocolaOsAnalisisMp3
    {
        // EL PRE-ECO Y EL ANALISIS EN UN SOLO RECORRIDO: por tramos en los que no se cierra nada (ni bloque de 1 ms, ni granulo, ni marco), sin preguntas por muestra
        private unsafe bool ProcesaJunto(float[] x, int o, int n)
        {
            if (!completo || canales != 2 || (n & 1) != 0 || o < 0 || o + n > x.Length || !preEco.EnPar || !Sse3.IsSupported) return false;
            fixed (float* px = &x[o])
            {
                if (!RocolaOsMedidaJunta.Sano(px, n)) return false;
                RocolaOsPreEcoMedidor.Estado e; preEco.Toma(out e);
                double b0 = e.B0, b1 = e.B1, b2 = e.B2, a1 = e.A1, a2 = e.A2, x1 = e.X1, x2 = e.X2, y1 = e.Y1, y2 = e.Y2, sb = e.Suma;
                double[] c = sbc;
                double c0 = c[0], c1 = c[1], c2 = c[2], c3 = c[3], c4 = c[4], c5 = c[5], c6 = c[6], c7 = c[7], c8 = c[8], c9 = c[9];
                double t1 = s1a, t2 = s2a, u1 = s1b, u2 = s2b, sub = gSub;
                Vector128<double> gms = Vector128.Create(gS, gM), medio = Vector128.Create(0.5);
                int faltan = n >> 1; float* p = px;
                while (faltan > 0)
                {
                    bool capta = Muestras >= hastaMarco;
                    int k = Math.Min(faltan, Math.Min(preEco.FaltanBloque, Granulo - enGranulo));
                    if (capta) k = Math.Min(k, FftN - enMarco); else if (hastaMarco - Muestras < k) k = (int)(hastaMarco - Muestras);
                    float* fin = p + 2 * k;
                    if (capta)
                        fixed (float* mc = &marco[enMarco])
                        {
                            int j = 0;
                            for (float* q = p; q < fin; q += 2) mc[j++] = (float)(0.5 * ((double)q[0] + q[1]));
                        }
                    for (float* q = p; q < fin; q += 2)
                    {
                        Vector128<double> v = Sse2.ConvertToVector128Double(Sse2.LoadScalarVector128((double*)q).AsSingle());
                        // (l + r, l - r)
                        Vector128<double> sd = Sse3.AddSubtract(Sse2.UnpackLow(v, v), Sse2.UnpackHigh(v, v));   // (l - r, l + r)
                        Vector128<double> ms = Sse2.Multiply(medio, sd);
                        gms = Sse2.Add(gms, Sse2.Multiply(ms, ms));
                        double s = Sse2.UnpackHigh(sd, sd).ToScalar(), m = Sse2.UnpackHigh(ms, ms).ToScalar();
                        double y = b0 * s + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                        if (y < 1e-30 && y > -1e-30) y = 0.0;
                        x2 = x1; x1 = s; y2 = y1; y1 = y;
                        sb += y * y;
                        double w1 = c0 * m + t1; t1 = c1 * m - c3 * w1 + t2; t2 = c2 * m - c4 * w1;
                        double w2 = c5 * w1 + u1; u1 = c6 * w1 - c8 * w2 + u2; u2 = c7 * w1 - c9 * w2;
                        sub += w2 * w2;
                    }
                    picoAhora = RocolaOsMedidaJunta.Mayor(p, 2 * k, picoAhora);
                    p = fin; faltan -= k;
                    sb = preEco.Avanza(k, sb);
                    if ((enGranulo += k) == Granulo) { gS = gms.GetElement(0); gM = gms.GetElement(1); gSub = sub; CierraGranulo(); gms = Vector128<double>.Zero; sub = 0; }
                    Muestras += k;
                    if (capta && (enMarco += k) == FftN) { Muestras--; Marco(); enMarco = 0; hastaMarco = Muestras + 1 + FftCada - FftN; Muestras++; }
                }
                gS = gms.GetElement(0); gM = gms.GetElement(1); gSub = sub; s1a = t1; s2a = t2; s1b = u1; s2b = u2;
                e.X1 = x1; e.X2 = x2; e.Y1 = y1; e.Y2 = y2; e.Suma = sb; preEco.Deja(e);
            }
            if (Math.Abs(s1a) < 1e-30) { s1a = s2a = 0; } if (Math.Abs(s1b) < 1e-30) { s1b = s2b = 0; }
            return true;
        }
    }

    internal sealed partial class MedidorZumbido
    {
        internal bool EnPar { get { return canales == 2 && fase == 0 && rPos == faseDiezmo; } }
        internal int Lleva { get { return rPos; } }
        internal int Cada { get { return diezmo; } }
        internal double Id { get { return invDiezmo; } }
        internal double[] Q1 { get { return r1; } }
        internal double[] Q2 { get { return r2; } }
        internal double[] Q3 { get { return r3; } }
        internal void Toma(out double a1, out double a2, out double a3, out double en) { a1 = s1; a2 = s2; a3 = s3; en = energia; }
        internal void Deja(double a1, double a2, double a3, double en) { s1 = a1; s2 = a2; s3 = a3; energia = en; }
        internal double Avanza(int k, double a3, double en)
        {
            muestras += k; int p = rPos + k;
            if (p < diezmo) { rPos = faseDiezmo = p; return en; }
            rPos = faseDiezmo = 0; energia = en; Baja(a3 * invDiezmo); return energia;
        }
    }

    internal sealed partial class RocolaOsCrudo
    {
        // LAS SUMAS, EL GRAVE DE CADA LADO (izquierda y derecha en los dos carriles) Y EL DIEZMO DEL ZUMBIDO EN UN SOLO RECORRIDO
        private unsafe bool ProcesaJunto(float[] x, int o, int fin)
        {
            if (fin <= o) return true;
            if (!Sse2.IsSupported || !zumbido.EnPar) return false;
            double a1, a2, a3, en; zumbido.Toma(out a1, out a2, out a3, out en);
            double id = zumbido.Id; int cada = zumbido.Cada;
            Vector128<double> s = Vector128.Create(sL, sR), e2 = Vector128.Create(eL, eR), v1 = Vector128.Create(l1, r1), v2 = Vector128.Create(l2, r2), y1 = Vector128.Create(ly1, ry1), y2 = Vector128.Create(ly2, ry2), be = Vector128.Create(bLL, bRR);
            Vector128<double> k0 = Vector128.Create(c0), k1 = Vector128.Create(c1), k2 = Vector128.Create(c2), h1 = Vector128.Create(d1), h2 = Vector128.Create(d2), cru = Vector128.Create(eLR, bLR);
            fixed (float* px = x) fixed (double* q1 = zumbido.Q1, q2 = zumbido.Q2, q3 = zumbido.Q3)
            {
                int i = o;
                while (i < fin)
                {
                    int p = zumbido.Lleva, k = Math.Min((fin - i) >> 1, cada - p);
                    for (int z = p + k; p < z; p++, i += 2)
                    {
                        Vector128<double> v = Sse2.ConvertToVector128Double(Sse2.LoadScalarVector128((double*)(px + i)).AsSingle());
                        s = Sse2.Add(s, v); e2 = Sse2.Add(e2, Sse2.Multiply(v, v));
                        Vector128<double> y = Sse2.Subtract(Sse2.Subtract(Sse2.Add(Sse2.Add(Sse2.Multiply(k0, v), Sse2.Multiply(k1, v1)), Sse2.Multiply(k2, v2)), Sse2.Multiply(h1, y1)), Sse2.Multiply(h2, y2));
                        v2 = v1; v1 = v; y2 = y1; y1 = y;
                        be = Sse2.Add(be, Sse2.Multiply(y, y));
                        // (l * r del crudo, l * r del grave)
                        cru = Sse2.Add(cru, Sse2.Multiply(Sse2.UnpackLow(v, y), Sse2.UnpackHigh(v, y)));
                        double u = (0.0 + v.ToScalar() + Sse2.UnpackHigh(v, v).ToScalar()) * 0.5;
                        en += u * u;
                        a1 += u - q1[p]; q1[p] = u; double m1 = a1 * id;
                        a2 += m1 - q2[p]; q2[p] = m1; double m2 = a2 * id;
                        a3 += m2 - q3[p]; q3[p] = m2;
                    }
                    en = zumbido.Avanza(k, a3, en);
                }
            }
            zumbido.Deja(a1, a2, a3, en);
            sL = s.GetElement(0); sR = s.GetElement(1); eL = e2.GetElement(0); eR = e2.GetElement(1); eLR = cru.GetElement(0); bLR = cru.GetElement(1); bLL = be.GetElement(0); bRR = be.GetElement(1);
            l1 = v1.GetElement(0); r1 = v1.GetElement(1); l2 = v2.GetElement(0); r2 = v2.GetElement(1); ly1 = y1.GetElement(0); ry1 = y1.GetElement(1); ly2 = y2.GetElement(0); ry2 = y2.GetElement(1);
            n += (fin - o) >> 1;
            if (Math.Abs(ly1) < 1e-25) { ly1 = ly2 = 0; } if (Math.Abs(ry1) < 1e-25) { ry1 = ry2 = 0; }
            mapa.Procesa(x, o, fin - o);
            return true;
        }
    }

    internal sealed partial class RocolaOsHuecosMp3
    {
        private readonly double[][] lin67 = { new double[576], new double[576] }, cruda67 = { new double[22], new double[22] };
        // EL HUFFMAN CON UNA VENTANA DE 64 BITS: una pareja (o un cuarteto) con sus signos de una vez si cabe en 10 bits; lo demas, en la misma ventana
        private const int Ancho = 10;
        private static readonly uint[] Par = ArmaPar();   // por arbol (17) y 10 bits: x (byte 0), y (byte 1) con signo... o los cuatro del cuarteto; y en LargoPar los bits (0: no cabe)
        private static byte[] LargoPar;
        private static uint[] ArmaPar()
        {
            int na = RocolaOsHuecosTablas.Arboles.Length; uint[] t = new uint[na << Ancho]; byte[] lar = new byte[na << Ancho];
            Span<int> v = stackalloc int[4];
            for (int a = 0; a < na; a++)
                for (int w = 0; w < (1 << Ancho); w++)
                {
                    int usados, sim; if (!AndaN(RocolaOsHuecosTablas.Arboles[a], w, Ancho, out usados, out sim)) continue;
                    int nv = a >= 15 ? 4 : 2; v.Clear();
                    if (nv == 2) { v[0] = sim >> 4; v[1] = sim & 15; }
                    else { v[0] = (sim >> 3) & 1; v[1] = (sim >> 2) & 1; v[2] = (sim >> 1) & 1; v[3] = sim & 1; }
                    if (nv == 2 && a >= PrimerLin && (v[0] == 15 || v[1] == 15)) continue;   // (con linbits: a mano)
                    bool cabe = true;
                    for (int k = 0; k < nv; k++) if (v[k] != 0) { if (usados >= Ancho) { cabe = false; break; } if (((w >> (Ancho - 1 - usados)) & 1) != 0) v[k] = -v[k]; usados++; }
                    if (!cabe) continue;
                    t[(a << Ancho) + w] = (uint)((byte)v[0] | (byte)v[1] << 8 | (byte)v[2] << 16 | (byte)v[3] << 24); lar[(a << Ancho) + w] = (byte)usados;
                }
            LargoPar = lar; return t;
        }
        private const int PrimerLin = 13;   // (los arboles de las tablas 16 a 31: los unicos con linbits)
        private static bool AndaN(byte[] h, int w, int ancho, out int usados, out int sim)
        {
            int nodos = h.Length / 2, p = 0; usados = 0; sim = 0;
            for (;;)
            {
                if (p < 0 || p >= nodos) return false;
                if (h[2 * p] == 0) { sim = h[2 * p + 1]; return usados > 0; }
                if (usados >= ancho) return false;
                int bit = (w >> (ancho - 1 - usados)) & 1; usados++;
                if (bit == 1) { while (p < nodos && h[2 * p + 1] >= 250) p += h[2 * p + 1]; if (p >= nodos) return false; p += h[2 * p + 1]; }
                else { while (p < nodos && h[2 * p] >= 250) p += h[2 * p]; if (p >= nodos) return false; p += h[2 * p]; }
            }
        }
        // el nodo del arbol en que se queda tras los 8 primeros bits (los codigos de mas de 8): de ahi se sigue
        private static readonly short[] Nodo8 = ArmaNodo8();
        private static short[] ArmaNodo8()
        {
            short[] t = new short[RocolaOsHuecosTablas.Arboles.Length << 8];
            for (int a = 0; a < RocolaOsHuecosTablas.Arboles.Length; a++) for (int w = 0; w < 256; w++) t[(a << 8) + w] = (short)Baja8(RocolaOsHuecosTablas.Arboles[a], w);
            return t;
        }
        private static int Baja8(byte[] h, int w)
        {
            int p = 0, nodos = h.Length / 2;
            for (int k = 0; k < 8; k++)
            {
                if (p >= nodos || h[2 * p] == 0) return -1;
                int o = (w >> (7 - k)) & 1; while (p < nodos && h[2 * p + o] >= 250) p += h[2 * p + o]; if (p >= nodos) return -1; p += h[2 * p + o];
            }
            return p < nodos ? p : -1;
        }
        private static bool Sigue(byte[] h, int p, ulong w, out int usados, out int sim)
        {
            usados = 0; sim = 0; if (p < 0) return false;
            while (h[2 * p] != 0)
            {
                int o = (int)(w >> 63); w <<= 1; if (++usados > 17) return false;
                while (h[2 * p + o] >= 250) p += h[2 * p + o]; p += h[2 * p + o];
            }
            sim = h[2 * p + 1]; return true;
        }
        private unsafe bool LeeHuffman67(int gr, int c)
        {
            byte[] f = fuente;
            int p = bitPos, fin = bitFin, largo = f.Length;
            if (!Sse41.IsSupported || !BitConverter.IsLittleEndian || f != datos || fin > largo * 8 || p < 0) return false;
            int[] v = valor[c];
            Array.Clear(v, 0, 576);
            int r1 = reg1[gr, c], r2 = reg2[gr, c], t0 = tablaSel[gr, c, 0], t1 = tablaSel[gr, c, 1], t2 = tablaSel[gr, c, 2];
            int grandes = bigValues[gr, c] * 2, i = 0;
            int rapido = Math.Min(fin - 50, (largo - 8) * 8);   // hasta aqui, 50 bits de verdad y 8 bytes que leer
            fixed (byte* d = f, la = LargoPar)
            fixed (int* o = v)
            fixed (uint* tp = Par)
            fixed (ushort* tab = RapidaPlana)
            {
                while (i < grandes && p < fin)
                {
                    int t = i < r1 ? t0 : i < r2 ? t1 : t2, z = i < r1 ? r1 : i < r2 ? r2 : 576; if (z > grandes) z = grandes;
                    if (t == 4 || t == 14) Error |= ErrTabla;
                    int arbol = RocolaOsHuecosTablas.ArbolDeTabla[t], lb = RocolaOsHuecosTablas.LinBits[t];
                    if (arbol < 0) { while (i < z) i += 2; continue; }
                    uint* tpa = tp + (arbol << Ancho); byte* laa = la + (arbol << Ancho);
                    byte[] hoja = RocolaOsHuecosTablas.Arboles[arbol];
                    while (i < z && p < rapido)
                    {
                        ulong w = System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(*(ulong*)(d + (p >> 3))) << (p & 7);
                        // dos parejas por ventana si la primera cupo (20 bits de 57)
                        int e = (int)(w >> (64 - Ancho)), n = laa[e];
                        if (n != 0)
                        {
                            Sse2.StoreScalar((long*)(o + i), Sse41.ConvertToVector128Int32(Vector128.CreateScalarUnsafe(tpa[e]).AsSByte()).AsInt64()); i += 2; p += n;
                            if (i >= z) break;
                            w <<= n; e = (int)(w >> (64 - Ancho)); n = laa[e];
                            if (n != 0) { Sse2.StoreScalar((long*)(o + i), Sse41.ConvertToVector128Int32(Vector128.CreateScalarUnsafe(tpa[e]).AsSByte()).AsInt64()); i += 2; p += n; }
                            continue;
                        }
                        // a mano: el simbolo (la tabla de 8 bits o el arbol, en la misma ventana), los linbits y los signos
                        int xy; int e8 = tab[(arbol << RapidaBits) + (int)(w >> 56)];
                        if (e8 != 0) { xy = e8 & 0xFF; w <<= e8 >> 8; p += e8 >> 8; }
                        else
                        {
                            int us; if (!Sigue(hoja, Nodo8[(arbol << 8) + (int)(w >> 56)], w << 8, out us, out xy)) break;   // (los codigos largos, desde el nodo del bit 8)
                            us += 8;
                            w <<= us; p += us;
                        }
                        int x = xy >> 4, y = xy & 15;
                        if (lb > 0 && x == 15) { x += (int)(w >> (64 - lb)); w <<= lb; p += lb; }
                        if (x != 0) { int s = (int)((long)w >> 63); x = (x ^ s) - s; w <<= 1; p++; }
                        if (lb > 0 && y == 15) { y += (int)(w >> (64 - lb)); w <<= lb; p += lb; }
                        if (y != 0) { int s = (int)((long)w >> 63); y = (y ^ s) - s; p++; }
                        o[i] = x; o[i + 1] = y; i += 2;
                    }
                    // el final de la region, como siempre
                    if (i < z && p < fin)
                    {
                        int xy = SimboloRapido(d, largo, tab, arbol, ref p, fin), x = xy >> 4, y = xy & 15;
                        if (lb > 0 && x == 15) { bitPos = p; x += BitsAcotados(lb); p = bitPos; }
                        if (x != 0) { if (p < fin && (d[p >> 3] & (0x80 >> (p & 7))) != 0) x = -x; p++; }
                        if (lb > 0 && y == 15) { bitPos = p; y += BitsAcotados(lb); p = bitPos; }
                        if (y != 0) { if (p < fin && (d[p >> 3] & (0x80 >> (p & 7))) != 0) y = -y; p++; }
                        o[i] = x; o[i + 1] = y; i += 2;
                    }
                }
                if (i < grandes || p > fin) Error |= ErrHuffman;
                int arbol1 = count1B[gr, c] ? 16 : 15;
                {
                    uint* tpa = tp + (arbol1 << Ancho); byte* laa = la + (arbol1 << Ancho);
                    while (i + 4 <= 576 && p < rapido)
                    {
                        ulong w = System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(*(ulong*)(d + (p >> 3))) << (p & 7);
                        int e = (int)(w >> (64 - Ancho));
                        Sse2.Store(o + i, Sse41.ConvertToVector128Int32(Vector128.CreateScalarUnsafe(tpa[e]).AsSByte())); i += 4; p += laa[e];   // (siempre cabe: 6 bits y 4 signos)
                    }
                }
                while (i + 4 <= 576 && p < fin)
                {
                    int vwxy = SimboloRapido(d, largo, tab, arbol1, ref p, fin);
                    int a = (vwxy >> 3) & 1, bb = (vwxy >> 2) & 1, x = (vwxy >> 1) & 1, y = vwxy & 1;
                    if (a != 0) { if (p < fin && (d[p >> 3] & (0x80 >> (p & 7))) != 0) a = -1; p++; }
                    if (bb != 0) { if (p < fin && (d[p >> 3] & (0x80 >> (p & 7))) != 0) bb = -1; p++; }
                    if (x != 0) { if (p < fin && (d[p >> 3] & (0x80 >> (p & 7))) != 0) x = -1; p++; }
                    if (y != 0) { if (p < fin && (d[p >> 3] & (0x80 >> (p & 7))) != 0) y = -1; p++; }
                    if (p > fin) break;
                    o[i] = a; o[i + 1] = bb; o[i + 2] = x; o[i + 3] = y; i += 4;
                }
            }
            bitPos = p;
            return true;
        }
    }

    internal sealed partial class RocolaOsMedidor
    {
        // LA SONORIDAD Y LAS DIEZ SONDAS EN UN SOLO RECORRIDO (un canal), por tramos en los que no se cierra nada
        private unsafe bool ProcesaUnoJunto(float[] x, int o, int fin)
        {
            const int B = EcualizadorDueno.Bandas;
            if (!ConVectores || B != 10) return false;   // (con las sondas en la escalar, la prueba: todo por el camino de antes)
            ArmaSondaV();
            fixed (float* px = x, ph = hL, pf = fL) fixed (double* cv = sondaV, sv = sondaVSt)
            {
                double x1 = sondaSt[0], x2 = sondaSt[1];
                Vector256<double> c0a = Avx.LoadVector256(cv), c1a = Avx.LoadVector256(cv + 4), c2a = Avx.LoadVector256(cv + 8), d1a = Avx.LoadVector256(cv + 12), d2a = Avx.LoadVector256(cv + 16);
                Vector256<double> c0b = Avx.LoadVector256(cv + 20), c1b = Avx.LoadVector256(cv + 24), c2b = Avx.LoadVector256(cv + 28), d1b = Avx.LoadVector256(cv + 32), d2b = Avx.LoadVector256(cv + 36);
                Vector128<double> c0c = Sse2.LoadVector128(cv + 40), c1c = Sse2.LoadVector128(cv + 44), c2c = Sse2.LoadVector128(cv + 48), d1c = Sse2.LoadVector128(cv + 52), d2c = Sse2.LoadVector128(cv + 56);
                Vector256<double> y1a = Avx.LoadVector256(sv), y1b = Avx.LoadVector256(sv + 4), y2a = Avx.LoadVector256(sv + 12), y2b = Avx.LoadVector256(sv + 16);
                Vector128<double> y1c = Sse2.LoadVector128(sv + 8), y2c = Sse2.LoadVector128(sv + 20);
                Vector256<double> pa = Vector256<double>.Zero, pb = pa, abs = Vector256.Create(0x7FFFFFFFFFFFFFFFL).AsDouble(); Vector128<double> pc = Vector128<double>.Zero;
                Vector256<double> v1 = Avx.BroadcastScalarToVector256(&x1), v2 = Avx.BroadcastScalarToVector256(&x2);
                double B0 = b0, B1 = b1, B2 = b2, A1 = a1, A2 = a2, R1 = r1, R2 = r2;
                Vector128<float> pk = Vector128.CreateScalar(pico), absf = Vector128.Create(0x7FFFFFFF).AsSingle();
                int i = o;
                while (i < fin)
                {
                    bool capta = cuadros >= hastaFft;
                    int k = Math.Min((fin - i) >> 1, TpTrozo - hN); if (finSub - cuadros < k) k = (int)(finSub - cuadros);
                    if (capta) k = Math.Min(k, FftN - fN); else if (hastaFft - cuadros < k) k = (int)(hastaFft - cuadros);
                    float* h = ph + TpFase - 1 + hN, q = px + i, z = q + 2 * k; if (capta) { float* f = pf + fN; for (int j = 0; j < k; j++) f[j] = q[2 * j]; }
                    double l1 = lx1, l2 = lx2, s1 = ls1, s2 = ls2, t1 = lt1, t2 = lt2, e2 = subE;
                    for (; q < z; q += 2)
                    {
                        float l = *q; *h++ = l;
                        pk = Sse.MaxScalar(Sse.And(Vector128.CreateScalarUnsafe(l), absf), pk);
                        double v = l;
                        double s = B0 * v + B1 * l1 + B2 * l2 - A1 * s1 - A2 * s2;
                        double t = s - 2.0 * s1 + s2 - R1 * t1 - R2 * t2;
                        l2 = l1; l1 = v; s2 = s1; s1 = s; t2 = t1; t1 = t;
                        double e = t * t; e2 += e + e;
                        Vector256<double> vv = Avx.BroadcastScalarToVector256(&v);
                        Vector256<double> ya = M(c0a, vv, c1a, v1, c2a, v2, d1a, y1a, d2a, y2a), yb = M(c0b, vv, c1b, v1, c2b, v2, d1b, y1b, d2b, y2b);
                        Vector128<double> yc = Sse2.Subtract(Sse2.Subtract(Sse2.Add(Sse2.Add(Sse2.Multiply(c0c, vv.GetLower()), Sse2.Multiply(c1c, v1.GetLower())), Sse2.Multiply(c2c, v2.GetLower())), Sse2.Multiply(d1c, y1c)), Sse2.Multiply(d2c, y2c));
                        y2a = y1a; y1a = ya; y2b = y1b; y1b = yb; y2c = y1c; y1c = yc;
                        pa = Avx.Max(pa, Avx.And(ya, abs)); pb = Avx.Max(pb, Avx.And(yb, abs)); pc = Sse2.Max(pc, Sse2.And(yc, abs.GetLower()));
                        v2 = v1; v1 = vv;
                    }
                    lx1 = l1; lx2 = l2; ls1 = s1; ls2 = s2; lt1 = t1; lt2 = t2; subE = e2;
                    subN += k; i += 2 * k; hN += k; if (hN == TpTrozo) Trozo();
                    cuadros += k;
                    if (capta && (fN += k) == FftN) { Fft(); fN = 0; hastaFft = cuadros - 1 + FftCada - FftN; }
                    if (cuadros == finSub) CierraSub();
                }
                pico = pk.ToScalar();
                x1 = v1.ToScalar(); x2 = v2.ToScalar();
                Avx.Store(sv, y1a); Avx.Store(sv + 4, y1b); Sse2.Store(sv + 8, y1c); Avx.Store(sv + 12, y2a); Avx.Store(sv + 16, y2b); Sse2.Store(sv + 20, y2c);
                for (int b = 0; b < B; b++)
                {
                    sondaSt[b * 4] = x1; sondaSt[b * 4 + 1] = x2;
                    double p = b < 4 ? pa.GetElement(b) : b < 8 ? pb.GetElement(b - 4) : pc.GetElement(b - 8);
                    if (sondaVale[b] && p > sondaPico[b]) sondaPico[b] = p;
                    int g = (b / 4) * 4 + (b % 4);
                    if (Math.Abs(sv[g]) < 1e-25 && Math.Abs(sv[g + 12]) < 1e-25) { sv[g] = 0; sv[g + 12] = 0; }
                }
            }
            return true;
        }
        private void ArmaSondaV()   // los coeficientes por grupos de cuatro: [g][coef][4]
        {
            if (sondaVLista) return; sondaVLista = true;
            for (int b = 0; b < 12; b++) for (int k = 0; k < 5; k++) sondaV[(b / 4) * 20 + k * 4 + (b % 4)] = b < EcualizadorDueno.Bandas && sondaVale[b] ? sonda[b * 5 + k] : 0.0;
        }
    }
}
