// LO QUE SALE IGUAL QUE EN EL CUADRO PASADO NO SE VUELVE A CALCULAR (la 60, 24-12-2026). Los adornos de luz del cielo nuevo (el canto y el reflejo de cada
// pieza de vidrio, el filo de las pastillas y la luz de cada portada plana) salen solo de su sitio, su tamano, su transparencia y la luz del astro, que
// cambia una vez por segundo. Se armaban en cada cuadro con senos, raices y mezclas de color. Aqui se guarda la malla con su LLAVE (los bytes de todo lo
// que entra en la cuenta): si la llave es la misma byte a byte, la malla es la misma y se copia; si algo cambio, se arma como siempre y se guarda.
// Ningun cuadro reserva memoria: cada casilla crece la primera vez y se reusa. (Los bytes de relleno de una estructura pueden no coincidir: eso solo hace
// armar de mas, nunca copiar algo distinto.)
using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Rocola
{
    internal sealed class RocolaOsMemoMalla
    {
        internal static bool Apagada;            // (las pruebas) armarlo todo, como antes
        internal static long Copiadas, Armadas;  // (las pruebas y la medida)
        private readonly byte[] llave;
        private int largo = -1;
        internal Tarjeta.Vtx[] V = Array.Empty<Tarjeta.Vtx>();
        internal int N;
        internal RocolaOsMemoMalla(int tope) { llave = new byte[tope]; }
        internal bool Es(ReadOnlySpan<byte> k) { if (Apagada || k.Length != largo || !k.SequenceEqual(new ReadOnlySpan<byte>(llave, 0, largo))) { Armadas++; return false; } Copiadas++; return true; }
        internal void Guarda(ReadOnlySpan<byte> k, Tarjeta.Vtx[] de, int desde, int n)
        {
            if (k.Length > llave.Length || n < 0) { largo = -1; return; }
            if (V.Length < n) V = new Tarjeta.Vtx[n];
            Array.Copy(de, desde, V, 0, n); N = n;
            k.CopyTo(llave); largo = k.Length;
        }
        internal static RocolaOsMemoMalla De(RocolaOsMemoMalla[] todas, int i, int tope)
        { return (uint)i >= (uint)todas.Length ? null : todas[i] ?? (todas[i] = new RocolaOsMemoMalla(tope)); }
        internal static ReadOnlySpan<byte> Bytes<T>(in T x) where T : unmanaged { return MemoryMarshal.AsBytes(new ReadOnlySpan<T>(in x)); }
    }

    internal sealed partial class GpuPanel
    {
        // todo lo que entra en la cuenta del canto y del reflejo de una pieza
        private struct CnLlave { internal CnPieza P; internal RocolaOsCnLuz Luz; internal int W, H; }
        // la luz que entra en la cuenta: su sitio, su color, su sombra y el rayo. Lo demas (el viento, que con rafagas cambia en cada cuadro) no la toca y
        // no debe obligar a armar de nuevo; si una de esas cuentas llega a usarlo, se quita de aqui
        private static RocolaOsCnLuz CnLuzLlave() { RocolaOsCnLuz z = RocolaOsCn.Luz; z.Dia = z.Noche = z.Tapado = z.Lluvia = z.Viento = z.Niebla = z.SolGrados = 0f; return z; }
        private readonly RocolaOsMemoMalla[] cnMemoCanto = new RocolaOsMemoMalla[16], cnMemoReflejo = new RocolaOsMemoMalla[16];
        private bool CnCopia(RocolaOsMemoMalla m, in CnLlave k)
        {
            if (m == null || cnN + m.N > cnM.Length || !m.Es(RocolaOsMemoMalla.Bytes(k))) return false;
            Array.Copy(m.V, 0, cnM, cnN, m.N); cnN += m.N; return true;
        }
        private void CnCanto(in CnPieza p, int k)
        {
            CnLlave l = default; l.P = p; l.Luz = CnLuzLlave(); l.W = Width; l.H = Height;
            RocolaOsMemoMalla m = RocolaOsMemoMalla.De(cnMemoCanto, k, Unsafe.SizeOf<CnLlave>());
            if (CnCopia(m, l)) return;
            int n0 = cnN; CnCanto(p);
            if (m != null && cnN + 3 <= cnM.Length) m.Guarda(RocolaOsMemoMalla.Bytes(l), cnM, n0, cnN - n0);   // (con la malla llena pudo quedar cortada: esa no se guarda)
        }
        private void CnReflejo(in CnPieza p, int k)
        {
            CnLlave l = default; l.P = p; l.Luz = CnLuzLlave(); l.W = Width; l.H = Height;
            RocolaOsMemoMalla m = RocolaOsMemoMalla.De(cnMemoReflejo, k, Unsafe.SizeOf<CnLlave>());
            if (CnCopia(m, l)) return;
            int n0 = cnN; CnReflejo(p);
            if (m != null && cnN + 3 <= cnM.Length) m.Guarda(RocolaOsMemoMalla.Bytes(l), cnM, n0, cnN - n0);
        }

        // la luz de las portadas planas: por orden dentro del cuadro (la rejilla las pide siempre en el mismo). La llave son sus 54 vertices sin luz, y el astro.
        private const int CnVPortada = 54;
        private readonly RocolaOsMemoMalla[] cnMemoPortada = new RocolaOsMemoMalla[64];
        private int cnPortadaI;
        private struct CnLuzYMedida { internal RocolaOsCnLuz Luz; internal float W, H; }
        private Tarjeta.Vtx[] CnPortadaGuardada(Tarjeta.Vtx[] v, int n)
        {
            RocolaOsMemoMalla m = n == CnVPortada && v.Length >= n ? RocolaOsMemoMalla.De(cnMemoPortada, cnPortadaI++, CnVPortada * Unsafe.SizeOf<Tarjeta.Vtx>() + Unsafe.SizeOf<CnLuzYMedida>()) : null;
            if (m == null) return null;
            CnLuzYMedida z = default; z.Luz = CnLuzLlave(); z.W = RocolaOsCnLz.Ancho; z.H = RocolaOsCnLz.Alto;
            Span<byte> k = stackalloc byte[CnVPortada * Unsafe.SizeOf<Tarjeta.Vtx>() + Unsafe.SizeOf<CnLuzYMedida>()];
            MemoryMarshal.AsBytes(new ReadOnlySpan<Tarjeta.Vtx>(v, 0, n)).CopyTo(k);
            RocolaOsMemoMalla.Bytes(z).CopyTo(k.Slice(n * Unsafe.SizeOf<Tarjeta.Vtx>()));
            if (!m.Es(k)) { CnPortadaArma(v, cnPortada, n); m.Guarda(k, cnPortada, 0, n); }
            return m.V;
        }

        // el filo de luz de una pastilla
        private struct VidrioLlave { internal RocolaOsVidrio.Pieza P; internal uint Rgb; }
        private readonly RocolaOsMemoMalla[] vidrioMemo = new RocolaOsMemoMalla[24];
        private void VidrioFiloPastilla(GpuStarfield st, RocolaOsVidrio.Pieza pz, uint rgb, int k)
        {
            VidrioLlave l = default; l.P = pz; l.Rgb = rgb;
            RocolaOsMemoMalla m = RocolaOsMemoMalla.De(vidrioMemo, k, Unsafe.SizeOf<VidrioLlave>());
            if (m != null && vidrioFiloBuf != null && vidrioFiloN + m.N <= vidrioFiloBuf.Length && m.Es(RocolaOsMemoMalla.Bytes(l)))
            { Array.Copy(m.V, 0, vidrioFiloBuf, vidrioFiloN, m.N); vidrioFiloN += m.N; return; }
            int n = VidrioFiloPastilla(st, pz, rgb);   // (puede vaciar antes lo pendiente: lo suyo son siempre los ultimos vertices)
            if (m != null) m.Guarda(RocolaOsMemoMalla.Bytes(l), vidrioFiloBuf, vidrioFiloN - n, n);
        }

        // --prueba-memo-mallas [mide]: lo guardado contra lo armado de nuevo, byte a byte: piezas que se mueven, se apagan o se quedan quietas; la luz que cambia;
        // la malla casi llena. Sin pantalla.
        internal static int RocolaOsMemoMallasPrueba(string[] arg)
        {
            int mal = 0; Action<bool, string> mira = (b, q) => { Console.WriteLine((b ? "BIEN  " : "MAL   ") + q); if (!b) mal++; };
            RocolaOsCnLuz antes = RocolaOsCn.Luz; bool va = RocolaOsCn.Va, luz = RocolaOsCn.LuzEncendida; float an = RocolaOsCnLz.Ancho, al = RocolaOsCnLz.Alto;
            RocolaOsCn.Va = true; RocolaOsCn.LuzEncendida = true; RocolaOsCnLz.Ancho = 1280f; RocolaOsCnLz.Alto = 1024f;
            GpuPanel g = new GpuPanel(); Random r = new Random(60); Func<float> f = () => (float)r.NextDouble();
            Tarjeta.Vtx[] nuevo = new Tarjeta.Vtx[9000]; CnPieza[] pz = new CnPieza[16]; RocolaOsVidrio.Pieza[] pas = new RocolaOsVidrio.Pieza[24]; Tarjeta.Vtx[][] po = new Tarjeta.Vtx[20][];
            Action<int> otraPieza = k => { pz[k] = new CnPieza { X = f() * 900f, Y = f() * 700f, W = 90f + f() * 900f, H = 24f + f() * 500f, R = f() < .2f ? 0f : f() * 30f, Al = f(), Raya = f() < .6f }; };
            Action<int> otraPas = k => { pas[k] = new RocolaOsVidrio.Pieza { X = f() * 900f, Y = f() * 900f, W = 20f + f() * 400f, H = 20f + f() * 100f, R = f() * 40f, Alfa = f(), Tipo = RocolaOsVidrio.Pastillas }; };
            Action<int> otraPort = k => { po[k] = new Tarjeta.Vtx[54]; float x = f() * 1000f, y = f() * 800f, l = 60f + f() * 200f; for (int i = 0; i < 54; i++) po[k][i] = new Tarjeta.Vtx { X = x + f() * l, Y = y + f() * l, Rhw = 1f, U = f(), V = f(), Color = (uint)r.NextInt64(0, 1L << 32) }; };
            Action otraLuz = () => RocolaOsCn.Luz = new RocolaOsCnLuz { Hay = true, X = f() * 1.4f - .2f, Y = f() * 1.2f, R = f(), G = f(), B = f(), K = f() < .1f ? 0f : f(), Ar = f(), Ag = f(), Ab = f(), Rayo = f() < .7f ? 0f : f(), Dia = f(), Noche = f() };
            for (int k = 0; k < 16; k++) otraPieza(k); for (int k = 0; k < 24; k++) otraPas(k); for (int k = 0; k < 20; k++) otraPort(k); otraLuz();
            g.vidrioFiloBuf = new Tarjeta.Vtx[RocolaOsVidrio.MaxPuntos * 6 * 8];
            long c0 = RocolaOsMemoMalla.Copiadas, a0 = RocolaOsMemoMalla.Armadas, dC = 0, dR = 0, dP = 0, dV = 0, vC = 0, cortadas = 0;
            for (int cuadro = 0; cuadro < 3000; cuadro++)
            {
                if (cuadro % 60 == 59) otraLuz();
                RocolaOsCn.Luz.Viento = f(); RocolaOsCn.Luz.Lluvia = f(); RocolaOsCn.Luz.SolGrados = f() * 90f;   // (una rafaga, la lluvia que llega: cambian en cada cuadro y no son de estas cuentas)
                if (cuadro % 7 == 3) { otraPieza(r.Next(16)); otraPas(r.Next(24)); otraPort(r.Next(20)); }
                if (cuadro % 11 == 5) { pz[r.Next(16)].Al = f(); pas[r.Next(24)].Alfa = f(); po[r.Next(20)][r.Next(54)].Color ^= 0x01000000u; }
                g.cnPortadaI = 0;
                for (int k = 0; k < 16; k++)
                    for (int q = 0; q < 2; q++)
                    {
                        int n0 = cuadro % 13 == 6 ? 9000 - r.Next(700) : 0;
                        g.cnN = n0; if (q == 0) g.CnCanto(pz[k]); else g.CnReflejo(pz[k]);
                        int n1 = g.cnN; Array.Copy(g.cnM, n0, nuevo, 0, n1 - n0); if (n1 + 3 > 9000) cortadas++;
                        g.cnN = n0; if (q == 0) g.CnCanto(pz[k], k); else g.CnReflejo(pz[k], k);
                        vC += n1 - n0;
                        if (g.cnN != n1 || !MismosBytes(g.cnM, n0, nuevo, n1 - n0)) { if (q == 0) dC++; else dR++; }
                    }
                for (int k = 0; k < 20; k++) { CnPortadaArma(po[k], nuevo, 54); if (!MismosBytes(g.RocolaOsCnPortada(po[k], 54), 0, nuevo, 54)) dP++; }
                for (int k = 0; k < 24; k++)
                {
                    uint rgb = cuadro < 1500 ? 0xFFCDD7EBu : 0xFFE0B040u;
                    g.vidrioFiloN = 0; int n = g.VidrioFiloPastilla(null, pas[k], rgb); Array.Copy(g.vidrioFiloBuf, 0, nuevo, 0, n);
                    g.vidrioFiloN = 0; g.VidrioFiloPastilla(null, pas[k], rgb, k);
                    if (g.vidrioFiloN != n || !MismosBytes(g.vidrioFiloBuf, 0, nuevo, n)) dV++;
                }
            }
            long co = RocolaOsMemoMalla.Copiadas - c0, ar = RocolaOsMemoMalla.Armadas - a0;
            mira(dC == 0 && dR == 0 && vC > 1000000 && cortadas > 100, "canto y reflejo de las piezas de vidrio, 48000 y 48000 casos (" + cortadas + " con la malla llena): distintos " + dC + " y " + dR);
            mira(dP == 0, "la luz de las portadas planas, 60000 casos: distintos " + dP);
            mira(dV == 0, "el filo de las pastillas, 72000 casos: distintos " + dV);
            mira(co > ar * 4 && ar > 5000, "copiadas " + co + ", armadas " + ar);
            g.cnPortadaI = 0; long b0 = GC.GetAllocatedBytesForCurrentThread();
            for (int v = 0; v < 2000; v++) { if (v % 5 == 0) RocolaOsCn.Luz.X = v * .001f; g.cnN = 0; g.cnPortadaI = 0; for (int k = 0; k < 3; k++) { g.CnCanto(pz[k], k); g.CnReflejo(pz[k], k); } for (int k = 0; k < 20; k++) g.RocolaOsCnPortada(po[k], 54); }
            long pide = GC.GetAllocatedBytesForCurrentThread() - b0;
            mira(pide < 1000, "sin memoria por cuadro (" + pide + " bytes en 2000 cuadros)");
            using (SkiaSharp.SKBitmap va1 = LetraVeloMapa(true), va2 = LetraVeloMapa(false))
                mira(va1.ByteCount == 64 * 64 * 4 && va1.GetPixelSpan().SequenceEqual(va2.GetPixelSpan()), "el velo de la letra escrito directo, los mismos bytes que con SetPixel");
            if (Array.IndexOf(arg, "mide") >= 0)
            {
                for (int vez = 0; vez < 4; vez++) { long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); LetraVeloMapa(vez % 2 == 0).Dispose(); Console.WriteLine("      el velo de la letra " + (vez % 2 == 0 ? "como antes: " : "directo:    ") + System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds.ToString("0.000") + " ms"); }
                for (int k = 0; k < 6; k++) pz[k] = new CnPieza { X = 40f + 200f * k, Y = 900f, W = 180f, H = 48f, R = 24f, Al = 1f, Raya = true };
                for (int k = 0; k < 6; k++) pas[k] = new RocolaOsVidrio.Pieza { X = 40f + 200f * k, Y = 900f, W = 180f, H = 48f, R = 24f, Alfa = 1f, Tipo = RocolaOsVidrio.Pastillas };
                for (int vez = 0; vez < 6; vez++)
                {
                    RocolaOsMemoMalla.Apagada = vez % 2 == 0; long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); const int V = 3000;
                    for (int v = 0; v < V; v++)
                    {
                        g.cnN = 0; g.cnPortadaI = 0; g.vidrioFiloN = 0;
                        for (int k = 0; k < 6; k++) { g.CnCanto(pz[k], k); g.CnReflejo(pz[k], k); g.vidrioFiloN = 0; g.VidrioFiloPastilla(null, pas[k], 0xFFCDD7EBu, k); }
                        for (int k = 0; k < 20; k++) g.RocolaOsCnPortada(po[k], 54);
                    }
                    Console.WriteLine("      " + (vez % 2 == 0 ? "armando todo (como antes)" : "con lo guardado          ") + ": " + ((System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency / V).ToString("0.0000") + " ms por cuadro (6 pastillas y 20 portadas)");
                }
                RocolaOsMemoMalla.Apagada = false;
            }
            RocolaOsCn.Luz = antes; RocolaOsCn.Va = va; RocolaOsCn.LuzEncendida = luz; RocolaOsCnLz.Ancho = an; RocolaOsCnLz.Alto = al;
            Console.WriteLine(mal == 0 ? "TODO BIEN" : "HAY " + mal + " MAL"); return mal == 0 ? 0 : 1;
        }
        private static bool MismosBytes(Tarjeta.Vtx[] a, int d, Tarjeta.Vtx[] b, int n)
        { return MemoryMarshal.AsBytes(new ReadOnlySpan<Tarjeta.Vtx>(a, d, n)).SequenceEqual(MemoryMarshal.AsBytes(new ReadOnlySpan<Tarjeta.Vtx>(b, 0, n))); }
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsMemoMallasRegistra() { RocolaOsOrdenes.Si("--prueba-memo-mallas", RocolaOsMemoMallasPrueba); }
    }
}
