// (la 60, pan) LAS COLUMNAS DE LA AURORA DE CUATRO EN CUATRO. DrawAurora (Codigo/D3D9Star.cs) rehace en cada muestra de la onda (60 por segundo) las 217
// columnas de la aurora: su altura (cinco senos por columna; siete en el reposo), el color de sus siete franjas y de las cinco del suelo (la paleta que
// fluye, el tono segun la musica) y su brillo; y despues la fiesta (FI1), el cuerpo (AV) y la raya de dia (DN5), columna a columna. Aqui se hace lo
// MISMO, con las mismas cuentas en el mismo orden y los mismos redondeos, de cuatro en cuatro (y los senos de dos en dos, exactos: RocolaOsCuentas).
// AUTOMATICO, sin interruptor: los arreglos que quedan son iguales bit por bit (--prueba-aurora-cuentas los compara con la cuenta de XP escrita
// columna a columna, con casos al azar y con los limites). Sin ROCOLA_OS, la de XP.
using System;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;

namespace Rocola
{
    internal sealed unsafe partial class GpuPanel
    {
        // lo que se reusa de una muestra a otra (nada se pide por cuadro). 'cuM', las columnas con holgura hasta multiplo de 4
        private float[] cuF, cuFx, cuNivel; private double[] cuX; private uint[] cuC; private int cuPuntos, cuM; private bool cuSueloHecho;
        private uint[] cuFiestaDe; private int cuFiestaPuntos; private float[] cuFiestaRgb;

        // g2740 (DrawAurora): todo el ciclo de las columnas. False: que lo haga el de XP (sin ROCOLA_OS)
        private bool RocolaOsAurColumnas(in GpuAurora au, int puntos, float t, bool suelo)
        {
            if (!RocolaOs.Activo || flowColors.Length != 64) return false;
            if (cuPuntos != puntos)
            {
                cuM = RocolaOsCuentas.De4(puntos); cuF = new float[10 * cuM]; cuC = new uint[(AurFilas + 1 + AurSuelo + 1 + 1) * cuM]; cuFx = new float[cuM]; cuNivel = new float[cuM]; cuX = new double[cuM];
                for (int i = 0; i < cuM; i++) { cuFx[i] = (float)Math.Min(i, puntos - 1) / AurCols; cuX[i] = cuFx[i] * 6.2831853; }
                cuFiestaDe = null; cuPuntos = puntos;
            }
            float[] nivel = cuNivel;
            for (int i = 0; i < puntos; i++) nivel[i] = AurPerfilColumna(au.B, i, AuroraBandas);
            for (int i = puntos; i < cuM; i++) nivel[i] = nivel[puntos - 1];
            cuSueloHecho = false;
            fixed (float* f = cuF, fx = cuFx, v = nivel) fixed (double* x = cuX) fixed (uint* c = cuC, flujo = flowColors, bas = aurBase, basPie = aurBasePie)
            {
                Columnas(au, puntos, cuM, t, fx, x, v, bas, basPie, flujo, flowBlend, Height, f, c);
                // de los arreglos con holgura a los de siempre
                new Span<float>(f, puntos).CopyTo(aurR); new Span<float>(f + cuM, puntos).CopyTo(aurH); new Span<float>(f + 2 * cuM, puntos).CopyTo(aurA);
                new Span<float>(f + 3 * cuM, puntos).CopyTo(aurNi); new Span<float>(f + 4 * cuM, puntos).CopyTo(aurLi);
                for (int k = 0; k <= AurFilas; k++) new Span<uint>(c + k * cuM, puntos).CopyTo(new Span<uint>(aurCortina, k * puntos, puntos));
                uint* pie = c + (AurFilas + 1 + AurSuelo + 1) * cuM;
                new Span<uint>(c + AurFilas * cuM, puntos).CopyTo(aurNc); new Span<uint>(pie, puntos).CopyTo(aurLc);
                // los colores de la fecha, el cuerpo y la raya (g128): los mismos clientes en el mismo orden, cada uno con todas sus columnas
                RocolaOsCielo.AuroraColumnas(this, aurLc, aurLi, puntos, cuFx, nivel, suelo);
                if (suelo && !cuSueloHecho) SueloColumnas(pie, v, puntos, aurSueloC);   // (la fiesta ya hizo el suyo)
            }
            return true;
        }

        private static readonly RocolaOsTablaSenos tabla = new RocolaOsTablaSenos(1.7, 2.9, 17.9, 9.3, 3.7, 1.3, 2.3);   // (la 67) lo que multiplica a la x en cada seno: RocolaOs.AuroraTabla67.cs
        // LA CUENTA. f: 10 filas de m floats (al acabar, las cinco primeras: rayo, altura, alfa, filo y raya); c: las siete franjas, cinco para el suelo y el pie
        private static void Columnas(in GpuAurora au, int puntos, int m, float t, float* fx, double* x, float* v, uint* bas, uint* basPie, uint* flujo, float mezcla, int altoPanel, float* f, uint* c)
        {
            float* rayo = f, altura = f + m, alfa = f + 2 * m, filo = f + 3 * m, raya = f + 4 * m, s0 = f + 5 * m, s1 = f + 6 * m, s2 = f + 7 * m, s3 = f + 8 * m, s4 = f + 9 * m;
            Vector128<float> uno = Vector128<float>.One;
            tabla.De(x, m);
            if (au.Calma > 0f)   // en reposo manda la forma lenta (AurCalma)
            {
                tabla.F(x, 0, t * 0.11, s0); tabla.F(x, 1, -(t * 0.07), s1);
                for (int j = 0; j < m; j++)
                {
                    float vc = 0.30f + 0.13f * s0[j] + 0.09f * s1[j];
                    if (!(vc > 0.05f)) vc = 0.05f; else if (vc > 0.55f) vc = 0.55f;
                    vc *= au.Calma; if (vc > v[j]) v[j] = vc;
                }
            }
            for (int j = 0; j < m; j++) if (v[j] > 1f) v[j] = 1f;
            // AurOndas
            tabla.F(x, 2, t * 0.44, s0); tabla.F(x, 3, -(t * 0.31), s1); tabla.F(x, 4, t * 0.55, s2); tabla.F(x, 5, t * 0.13, s3); tabla.F(x, 6, -(t * 0.29), s4);
            Vector128<float> vAlto = Vector128.Create(au.Alto), vBase = Vector128.Create(au.BaseY), vFilas = Vector128.Create((float)AurFilas), vPanel = Vector128.Create((float)Math.Max(1, altoPanel));
            Vector128<float> vDim = Vector128.Create(au.Dim), vFiloD = Vector128.Create(au.DimFilo), yPie = Vector128.Create(au.BaseY / Math.Max(1, altoPanel));
            uint* pie = c + (AurFilas + 1 + AurSuelo + 1) * m;
            for (int j = 0; j < m; j += 4)
            {
                Vector128<float> vv = Vector128.Load(v + j), vx = Vector128.Load(fx + j), a = Vector128.Load(s0 + j), b = Vector128.Load(s1 + j), cc = Vector128.Load(s2 + j), d = Vector128.Load(s3 + j), e = Vector128.Load(s4 + j);
                Vector128<float> r = Acota(uno + Vector128.Create(0.09f) * a + Vector128.Create(0.11f) * b + Vector128.Create(0.09f) * cc + Vector128.Create(0.07f) * d, 0.64f, 1.36f);
                Vector128<float> on = Acota(uno + Vector128.Create(0.11f) * cc + Vector128.Create(0.08f) * e + Vector128.Create(0.09f) * d, 0.72f, 1.28f);
                Vector128<float> alt = Vector128.Create(AurPiso) + Vector128.Create(1f - AurPiso) * vv, h = vAlto * alt * on;
                r.Store(rayo + j); h.Store(altura + j);
                for (int k = 0; k <= AurFilas; k++)
                {
                    Vector128<uint> q = Fila(bas + k * puntos, j, puntos);
                    q = Fluye(q, vx, (vBase - h * Vector128.Create((float)k) / vFilas) / vPanel, flujo, mezcla);
                    Vector128<float> cr, cg, cb; RocolaOsCuentas.Canales(q, out cr, out cg, out cb);
                    Tono(cr, cg, cb, vv).Store(c + k * m + j);
                }
                Fluye(Fila(basPie, j, puntos), vx, yPie, flujo, mezcla).Store(pie + j);
                Lado((Vector128.Create(AurAlfaBase) + Vector128.Create(AurAlfaPico) * vv) * vDim).Store(alfa + j);
                Lado((Vector128.Create(AurNeonBase) + Vector128.Create(AurNeonPico) * vv) * r * vDim * vFiloD).Store(filo + j);
                Lado((Vector128.Create(AurLineaBase) + Vector128.Create(AurLineaPico) * vv) * vDim * vFiloD).Store(raya + j);
            }
        }
        // cuatro colores de una fila de 'puntos' (al final, repitiendo el ultimo: no se lee fuera)
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static Vector128<uint> Fila(uint* p, int j, int puntos)
        { return j + 4 <= puntos ? Vector128.Load(p + j) : Vector128.Create(p[Math.Min(j, puntos - 1)], p[Math.Min(j + 1, puntos - 1)], p[Math.Min(j + 2, puntos - 1)], p[puntos - 1]); }
        // «if (!(x > a)) x = a; else if (x > b) x = b»
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static Vector128<float> Acota(Vector128<float> x, float a, float b)
        { Vector128<float> va = Vector128.Create(a), vb = Vector128.Create(b); x = Vector128.ConditionalSelect(Vector128.GreaterThan(x, va), x, va); return Vector128.ConditionalSelect(Vector128.GreaterThan(x, vb), vb, x); }
        // «if (x < 0f) x = 0f; else if (x > 1f) x = 1f»
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static Vector128<float> Lado(Vector128<float> x)
        { x = Vector128.AndNot(x, Vector128.LessThan(x, Vector128<float>.Zero)); return Vector128.ConditionalSelect(Vector128.GreaterThan(x, Vector128<float>.One), Vector128<float>.One, x); }
        // FlowColor (PaletaCaratulaGpu.cs) con PaletteFlow.Sample y Mix
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static Vector128<uint> Fluye(Vector128<uint> de, Vector128<float> x, Vector128<float> y, uint* flujo, float mezcla)
        {
            if (mezcla <= 0) return de;
            Vector128<float> p = (x * Vector128.Create(.80f) + y * Vector128.Create(.27f)) * Vector128.Create(64f), w = Vector128.Floor(p), f = p - w, g = Vector128<float>.One - f, vm = Vector128.Create(mezcla);
            Vector128<int> q = Vector128.ConvertToInt32Native(w) & Vector128.Create(63);
            int i0 = q.GetElement(0), i1 = q.GetElement(1), i2 = q.GetElement(2), i3 = q.GetElement(3);
            Vector128<float> r0, g0, b0, r1, g1, b1, r, gg, b;
            RocolaOsCuentas.Canales(Vector128.Create(flujo[i0], flujo[i1], flujo[i2], flujo[i3]), out r0, out g0, out b0);
            RocolaOsCuentas.Canales(Vector128.Create(flujo[(i0 + 1) & 63], flujo[(i1 + 1) & 63], flujo[(i2 + 1) & 63], flujo[(i3 + 1) & 63]), out r1, out g1, out b1);
            r0 = Vector128.Truncate(r0 * g + r1 * f); g0 = Vector128.Truncate(g0 * g + g1 * f); b0 = Vector128.Truncate(b0 * g + b1 * f);
            RocolaOsCuentas.Canales(de, out r, out gg, out b);
            return (de & Vector128.Create(0xFF000000u)) | RocolaOsCuentas.Junta(r + (r0 - r) * vm, gg + (g0 - gg) * vm, b + (b0 - b) * vm);
        }
        // lo que TonoPorNivel saca del color (sin la musica): su canal mayor, su saturacion y donde cae cada canal en ella
        private struct TonoDe { internal Vector128<float> Mx, Sat, R, G, B; internal Vector128<uint> Negro, Tal; }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static TonoDe Descompone(Vector128<float> r, Vector128<float> g, Vector128<float> b)
        {
            TonoDe d; Vector128<float> uno = Vector128<float>.One;
            Vector128<float> mx = Vector128.Max(Vector128.Max(r, g), b), mn = Vector128.Min(Vector128.Min(r, g), b), sat = (mx - mn) / mx, piso = uno - sat, hay = Vector128.GreaterThan(sat, Vector128.Create(0.0001f)), inv = uno / sat;
            d.Mx = mx; d.Sat = sat; d.Negro = Vector128.LessThan(mx, uno).AsUInt32(); d.Tal = RocolaOsCuentas.Junta(r, g, b);
            d.R = Vector128.ConditionalSelect(hay, ((r / mx) - piso) * inv, uno); d.G = Vector128.ConditionalSelect(hay, ((g / mx) - piso) * inv, uno); d.B = Vector128.ConditionalSelect(hay, ((b / mx) - piso) * inv, uno);
            return d;
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static Vector128<uint> Con(in TonoDe d, Vector128<float> v)
        {
            v = RocolaOsCuentas.Cero1(v);
            Vector128<float> uno = Vector128<float>.One, t = Vector128.Create(255f);
            Vector128<float> val = d.Mx * (Vector128.Create(0.50f) + Vector128.Create(0.50f) * v); val = Vector128.ConditionalSelect(Vector128.GreaterThan(val, t), t, val);
            Vector128<float> sat = d.Sat * (uno - Vector128.Create(0.09f) * v), piso = uno - sat;
            return Vector128.ConditionalSelect(d.Negro, d.Tal, RocolaOsCuentas.Junta(De255(val * (piso + sat * d.R)), De255(val * (piso + sat * d.G)), De255(val * (piso + sat * d.B))));
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static Vector128<float> De255(Vector128<float> x)
        { x = Vector128.AndNot(x, Vector128.LessThan(x, Vector128<float>.Zero)); Vector128<float> t = Vector128.Create(255f); return Vector128.ConditionalSelect(Vector128.GreaterThan(x, t), t, x); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static Vector128<uint> Tono(Vector128<float> r, Vector128<float> g, Vector128<float> b, Vector128<float> v) { return Con(Descompone(r, g, b), v); }

        // AurColoresSuelo de todas las columnas (pie y v, con holgura)
        private void SueloColumnas(uint* pie, float* v, int puntos, uint[] suelo)
        {
            int m = RocolaOsCuentas.De4(puntos);
            fixed (uint* c0 = cuC)
            {
                uint* c = c0 + (AurFilas + 1) * cuM;
                Suelo(pie, v, m, c);
                for (int k = 0; k <= AurSuelo; k++) new Span<uint>(c + k * m, puntos).CopyTo(new Span<uint>(suelo, k * puntos, puntos));
            }
        }
        private static void Suelo(uint* pie, float* v, int m, uint* c)
        {
            for (int j = 0; j < m; j += 4)
            {
                Vector128<float> r, g, b, vv = Vector128.Load(v + j); RocolaOsCuentas.Canales(Vector128.Load(pie + j), out r, out g, out b);
                TonoDe d = Descompone(r, g, b);
                for (int k = 0; k <= AurSuelo; k++) Con(d, vv * Vector128.Create(aurNivelesSuelo[k])).Store(c + k * m + j);
            }
        }

        // FI1, todas las columnas: RocolaOsFiestaColumna (RocolaOs.CieloFiesta.cs) con el color de cada columna guardado (solo cambia con la fecha o la malla)
        internal void RocolaOsFiestaColumnas(uint[] colores, int puntos, float[] fx, float[] nivel, bool suelo)
        {
            if (aurCortina == null || aurNc == null || aurLc == null || colores == null || colores.Length == 0) return;
            if (cuPuntos != puntos) { for (int i = 0; i < puntos; i++) RocolaOsFiestaColumna(colores, i, fx[i], nivel[i], suelo, puntos); return; }
            int m = cuM;
            if (!MismosColores(colores) || cuFiestaPuntos != puntos)
            {
                if (cuFiestaRgb == null || cuFiestaRgb.Length != 3 * m) cuFiestaRgb = new float[3 * m];
                for (int i = 0; i < m; i++) RocolaOsCieloFiestas.Banda(colores, fx[i], out cuFiestaRgb[i], out cuFiestaRgb[m + i], out cuFiestaRgb[2 * m + i]);
                cuFiestaDe = (uint[])colores.Clone(); cuFiestaPuntos = puntos;
            }
            float w = RocolaOsCieloFiestas.PesoAurora(), lib = RocolaOsCieloFiestas.AuroraLib, nc = RocolaOsFiestaDia.Noche(RocolaOsCielo.Foto, RocolaOsCielo.NocheCuadro);
            fixed (float* rgb = cuFiestaRgb, v = nivel) fixed (uint* c = cuC, cor = aurCortina, lc = aurLc)
            {
                uint* fila = c + (AurFilas + 1) * m;
                for (int k = 0; k <= AurFilas; k++) { Fiesta(cor + k * puntos, puntos, m, rgb, w, lib, nc, fila); new Span<uint>(fila, puntos).CopyTo(new Span<uint>(aurCortina, k * puntos, puntos)); }
                new Span<uint>(aurCortina, AurFilas * puntos, puntos).CopyTo(aurNc);
                uint* pie = c + (AurFilas + 1 + AurSuelo + 1) * m;
                Fiesta(lc, puntos, m, rgb, w, lib, nc, pie); new Span<uint>(pie, puntos).CopyTo(aurLc);
                if (suelo && aurSueloC != null) SueloColumnas(pie, v, puntos, aurSueloC);
                cuSueloHecho = true;
            }
        }
        private bool MismosColores(uint[] c)
        {
            if (cuFiestaDe == null || cuFiestaDe.Length != c.Length) return false;
            for (int i = 0; i < c.Length; i++) if (cuFiestaDe[i] != c[i]) return false;
            return true;
        }
        // RocolaOsFiestaConLuz y RocolaOsFiestaMezclaXp de una fila
        private static void Fiesta(uint* de, int puntos, int m, float* rgb, float w, float lib, float nc, uint* a)
        {
            Vector128<float> t = Vector128.Create(255f), medio = Vector128.Create(0.5f), uno = Vector128<float>.One, vw = Vector128.Create(w);
            Vector128<float> k0 = Vector128.Create(0.08f + 0.06f * lib), k1 = Vector128.Create(1.3f + 0.4f * lib), vn = Vector128.Create(nc), k2 = Vector128.Create(0.6f), vd = Vector128.Create(1f - nc);
            for (int j = 0; j < m; j += 4)
            {
                Vector128<float> r, g, b, fr = Vector128.Load(rgb + j), fg = Vector128.Load(rgb + m + j), fb = Vector128.Load(rgb + 2 * m + j);
                RocolaOsCuentas.Canales(Fila(de, j, puntos), out r, out g, out b);
                Vector128<float> l = Vector128.Max(r, Vector128.Max(g, b)) / t;
                l = (k0 + l * k1) * vn + l * k2 * vd; l = Vector128.ConditionalSelect(Vector128.GreaterThan(l, uno), uno, l);
                fr = Vector128.Truncate(fr * l + medio); fg = Vector128.Truncate(fg * l + medio); fb = Vector128.Truncate(fb * l + medio);
                (w >= 0.999f ? RocolaOsCuentas.Junta(fr, fg, fb) : RocolaOsCuentas.Junta(r + (fr - r) * vw + medio, g + (fg - g) * vw + medio, b + (fb - b) * vw + medio)).Store(a + j);
            }
        }
        // AV, todas las columnas: RocolaOsVibraColumna
        internal void RocolaOsVibraColumnas(int puntos)
        {
            if (aurA == null) return;
            float k = 1f + (RocolaOsAuroraVibra.CuerpoK - 1f) * RocolaOsAuroraDia.PesoCuerpo(RocolaOsCielo.NocheCuadro); float[] a = aurA;
            for (int i = 0; i < puntos && i < a.Length; i++) { float x = a[i] * k; a[i] = x > 1f ? 1f : x; }
        }

        // ---------------------------------------------------------------- la orden de prueba
        // rocola-xp --prueba-aurora-cuentas [mide]: las columnas (y la fiesta) de cuatro en cuatro dan lo mismo que la cuenta de XP columna a columna, bit por bit;
        // y los senos exactos, el mismo float que Math.Sin en millones de angulos (y cuantos hubo que pedirle a Math.Sin)
        internal static int RocolaOsCuentasPrueba(string[] arg)
        {
            bool mide = Array.IndexOf(arg, "mide") >= 0; int mal = 0; Random az = new Random(60);
            Func<float> rn = () => (float)az.NextDouble();
            Action<bool, string> si = (ok, q) => { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + q); if (!ok) mal++; };
            // (1) los senos
            {
                const int n = 4096; double[] x = new double[n]; float[] d = new float[n]; long distintos = 0, total = 0; double peor = 0; double[] s2 = new double[2], c2 = new double[2];
                fixed (double* px = x) fixed (float* pd = d) fixed (double* ps = s2, pc = c2)
                    for (int v = 0; v < 2000; v++)
                    {
                        double a = v % 4 == 0 ? 1.0 : az.NextDouble() * 20, b = (az.NextDouble() - .5) * (v % 3 == 0 ? 1 : v % 3 == 1 ? 700 : 40000);
                        for (int i = 0; i < n; i++) x[i] = v % 5 == 0 ? (i - 2048) * Math.PI / 4 / a - b / a : az.NextDouble() * 6.3;
                        RocolaOsCuentas.SenosF(px, a, b, pd, n);
                        for (int i = 0; i < n; i++) { total++; if (BitConverter.SingleToInt32Bits(d[i]) != BitConverter.SingleToInt32Bits((float)Math.Sin(x[i] * a + b))) distintos++; }
                        for (int i = 0; i < n; i += 2)
                        {
                            double t0 = x[i] * a + b, t1 = x[i + 1] * a + b; if (Math.Abs(t0) >= RocolaOsCuentas.Tope || Math.Abs(t1) >= RocolaOsCuentas.Tope) continue;
                            Vector128<double> s, c; RocolaOsCuentas.Seno2(Vector128.Create(t0, t1), out s, out c); s.Store(ps); c.Store(pc);
                            peor = Math.Max(peor, Math.Max(Math.Max(Math.Abs(s2[0] - Math.Sin(t0)), Math.Abs(s2[1] - Math.Sin(t1))), Math.Max(Math.Abs(c2[0] - Math.Cos(t0)), Math.Abs(c2[1] - Math.Cos(t1)))));
                        }
                    }
                si(distintos == 0, "(float)Math.Sin exacto en " + total + " angulos; distintos: " + distintos);
                si(peor < 1e-15, "el seno y el coseno de dos en dos se apartan como mucho " + peor.ToString("0.0e0", System.Globalization.CultureInfo.InvariantCulture) + " (el margen es " + RocolaOsCuentas.Margen.ToString("0e0", System.Globalization.CultureInfo.InvariantCulture) + ")");
            }
            // (2) las columnas
            int cols0 = RocolaOsAuroraSuave.Cols, casos = 0, malos = 0; double tA = 0, tB = 0;
            float nocheAntes = RocolaOsCielo.NocheCuadro, libAntes = RocolaOsCieloFiestas.AuroraLib;
            try
            {
                foreach (int cols in RocolaOsAuroraSuave.ColsDe)
                    for (int vuelta = 0; vuelta < 400; vuelta++)
                    {
                        RocolaOsAuroraSuave.Cols = cols; int puntos = cols + 1, m = RocolaOsCuentas.De4(puntos);
                        GpuAurora au = new GpuAurora { BaseY = 300f + 700f * rn(), Alto = 2f + 400f * rn(), Dim = rn() * 1.2f, DimFilo = rn() * 1.5f, Calma = vuelta % 3 == 0 ? 0f : vuelta % 3 == 1 ? 1f : rn() };
                        float t = vuelta % 7 == 0 ? 0f : 628f * rn(), mezcla = vuelta % 4 == 0 ? 0f : vuelta % 4 == 1 ? 1f : rn(); int alto = vuelta % 5 == 0 ? 768 : 1024;
                        uint[] bas = new uint[(AurFilas + 1) * puntos], basPie = new uint[puntos], flujo = new uint[64]; float[] v = new float[m], fx = new float[m]; double[] x = new double[m];
                        Func<uint> color = () => { switch (az.Next(8)) { case 0: return 0u; case 1: { uint q = (uint)az.Next(256); return q * 0x10101u; } case 2: return 0xFFFFFFu; case 3: return (uint)az.Next(4); case 4: return 0xFF0000u >> az.Next(3) * 8; default: return (uint)az.Next(0x1000000); } };
                        for (int i = 0; i < bas.Length; i++) bas[i] = color(); for (int i = 0; i < puntos; i++) basPie[i] = color() | (vuelta % 6 == 0 ? 0xFF000000u : 0u); for (int i = 0; i < 64; i++) flujo[i] = color();
                        for (int i = 0; i < m; i++) { v[i] = az.Next(6) == 0 ? 0f : az.Next(6) == 0 ? 1f : rn() * 1.1f; fx[i] = (float)Math.Min(i, puntos - 1) / cols; x[i] = fx[i] * 6.2831853; }
                        // la de XP (Codigo/D3D9Star.cs, DrawAurora), columna a columna
                        float[] eR = new float[puntos], eH = new float[puntos], eA = new float[puntos], eN = new float[puntos], eL = new float[puntos], eV = new float[puntos];
                        uint[] eC = new uint[(AurFilas + 1) * puntos], eS = new uint[(AurSuelo + 1) * puntos], eP = new uint[puntos];
                        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                        for (int i = 0; i < puntos; i++)
                        {
                            float fxi = (float)i / cols, vi = v[i];
                            if (au.Calma > 0f) { float vc = AurCalma(fxi, t) * au.Calma; if (vc > vi) vi = vc; }
                            if (vi > 1f) vi = 1f; eV[i] = vi;
                            float alt = AurPiso + (1f - AurPiso) * vi, rayo, onda; AurOndas(fxi, t, out rayo, out onda); eR[i] = rayo; eH[i] = au.Alto * alt * onda;
                            for (int k = 0; k <= AurFilas; k++)
                            {
                                uint c0 = bas[k * puntos + i]; float y = (au.BaseY - eH[i] * k / AurFilas) / Math.Max(1, alto);
                                uint c = mezcla <= 0 ? c0 : (c0 & 0xFF000000u) | AurLerpRgb(c0, PaletteFlow.Sample(flujo, fxi, y), mezcla);
                                float rr = (int)((c >> 16) & 0xFF), gg = (int)((c >> 8) & 0xFF), bb = (int)(c & 0xFF); TonoPorNivel(ref rr, ref gg, ref bb, vi);
                                eC[k * puntos + i] = ((uint)(int)rr << 16) | ((uint)(int)gg << 8) | (uint)(int)bb;
                            }
                            uint cPie = mezcla <= 0 ? basPie[i] : (basPie[i] & 0xFF000000u) | AurLerpRgb(basPie[i], PaletteFlow.Sample(flujo, fxi, au.BaseY / Math.Max(1, alto)), mezcla);
                            AurColoresSuelo(eS, puntos, i, cPie, vi); eP[i] = cPie;
                            float al = (AurAlfaBase + AurAlfaPico * vi) * au.Dim; if (al < 0f) al = 0f; else if (al > 1f) al = 1f; eA[i] = al;
                            float ne = (AurNeonBase + AurNeonPico * vi) * rayo * au.Dim * au.DimFilo; if (ne < 0f) ne = 0f; else if (ne > 1f) ne = 1f; eN[i] = ne;
                            float li = (AurLineaBase + AurLineaPico * vi) * au.Dim * au.DimFilo; if (li < 0f) li = 0f; else if (li > 1f) li = 1f; eL[i] = li;
                        }
                        tA += System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
                        float[] f = new float[10 * m]; uint[] c2 = new uint[(AurFilas + 1 + AurSuelo + 1 + 1) * m]; bool ok = true;
                        fixed (float* pf = f, pv = v, pfx = fx) fixed (double* px = x) fixed (uint* pc = c2, pb = bas, pbp = basPie, pfl = flujo)
                        {
                            t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                            Columnas(au, puntos, m, t, pfx, px, pv, pb, pbp, pfl, mezcla, alto, pf, pc);
                            Suelo(pc + (AurFilas + 1 + AurSuelo + 1) * m, pv, m, pc + (AurFilas + 1) * m);
                            tB += System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
                            Func<IntPtr, float[], bool> igF = (p, e) => new ReadOnlySpan<int>((void*)p, puntos).SequenceEqual(System.Runtime.InteropServices.MemoryMarshal.Cast<float, int>(e));
                            ok = igF((IntPtr)pf, eR) && igF((IntPtr)(pf + m), eH) && igF((IntPtr)(pf + 2 * m), eA) && igF((IntPtr)(pf + 3 * m), eN) && igF((IntPtr)(pf + 4 * m), eL) && igF((IntPtr)pv, eV);
                            for (int k = 0; k <= AurFilas; k++) ok &= new ReadOnlySpan<uint>(pc + k * m, puntos).SequenceEqual(new ReadOnlySpan<uint>(eC, k * puntos, puntos));
                            for (int k = 0; k <= AurSuelo; k++) ok &= new ReadOnlySpan<uint>(pc + (AurFilas + 1 + k) * m, puntos).SequenceEqual(new ReadOnlySpan<uint>(eS, k * puntos, puntos));
                            ok &= new ReadOnlySpan<uint>(pc + (AurFilas + 1 + AurSuelo + 1) * m, puntos).SequenceEqual(eP);
                            // la fiesta sobre esas filas
                            float w = vuelta % 3 == 0 ? 1f : rn(), nc = vuelta % 2 == 0 ? 1f : rn(); RocolaOsCieloFiestas.AuroraLib = vuelta % 2; RocolaOsCielo.NocheCuadro = nc; nc = RocolaOsFiestaDia.Noche(RocolaOsCielo.Foto, nc);
                            uint[] fiesta = new uint[1 + az.Next(4)]; for (int i = 0; i < fiesta.Length; i++) fiesta[i] = color(); float[] rgb = new float[3 * m]; uint[] sale = new uint[m];
                            for (int i = 0; i < m; i++) RocolaOsCieloFiestas.Banda(fiesta, fx[i], out rgb[i], out rgb[m + i], out rgb[2 * m + i]);
                            fixed (float* pr = rgb) fixed (uint* pe = eC, ps = sale)
                                for (int k = 0; k <= AurFilas; k++)
                                {
                                    Fiesta(pe + k * puntos, puntos, m, pr, w, RocolaOsCieloFiestas.AuroraLib, nc, ps);
                                    for (int i = 0; i < puntos; i++) { uint xp = eC[k * puntos + i]; float r, g, b; RocolaOsCieloFiestas.Banda(fiesta, fx[i], out r, out g, out b); ok &= sale[i] == RocolaOsFiestaMezclaXp(xp, RocolaOsFiestaConLuz(r, g, b, xp), w); }
                                }
                        }
                        casos++; if (!ok) malos++;
                    }
            }
            finally { RocolaOsAuroraSuave.Cols = cols0; RocolaOsCielo.NocheCuadro = nocheAntes; RocolaOsCieloFiestas.AuroraLib = libAntes; }
            si(malos == 0, "las columnas de la aurora (alturas, brillos, colores, suelo y fiesta) iguales bit por bit: " + casos + " casos, distintos " + malos);
            if (mide) Console.WriteLine("MIDE  una muestra: columna a columna " + (tA / casos).ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture) + " ms, de cuatro en cuatro " + (tB / casos).ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture) + " ms");
            Console.WriteLine("--prueba-aurora-cuentas: " + (mal == 0 ? "TODO BIEN" : mal + " mal"));
            return mal == 0 ? 0 : 1;
        }
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsCuentasRegistra() { RocolaOsOrdenes.Si("--prueba-aurora-cuentas", RocolaOsCuentasPrueba); }
    }
    internal static partial class RocolaOsCielo
    {
        // AuroraColumna (RocolaOs.CieloEnchufes.cs) de todas las columnas: cada cliente con las suyas (ninguna mira a otra) y la raya, la ultima
        internal static void AuroraColumnas(GpuPanel p, uint[] colorRaya, float[] brilloRaya, int puntos, float[] fx, float[] nivel, bool suelo)
        {
            if (!Va) return;
            RocolaOsCieloAurora[] l = System.Threading.Volatile.Read(ref auroras);
            for (int j = 0; j < l.Length; j++)
            {
                RocolaOsCieloAurora a = l[j];
                if (a.Caido) continue;
                try { if (a.Activo) a.Columnas(p, puntos, fx, nivel, suelo); } catch (Exception ex) { a.Caido = true; Cayo(a.Quien, "colores de la aurora", ex); }
            }
            try { if (RocolaOsCieloDia.DN5Cuadro && NocheCuadro < 1f) for (int i = 0; i < puntos; i++) RocolaOsCieloDia.Raya(colorRaya, brilloRaya, i, fx[i]); }   // DN5, la ultima
            catch (Exception ex) { CaeNucleo("la raya del horizonte (DN5)", ex); }
        }
    }
}
