// LAS NEBULOSAS NUEVAS DEL CIELO DE NOCHE, QUE SIGUEN LA MUSICA (decision del dueno del 1-12-2026: «las nebulosas vuelven, con otro aspecto y reaccionando a
// la musica en color e intensidad»; aprobada la opcion 1 «Franja con nubes de color», reaccion FUERTE, de la maqueta CIELO_NOCHE/maqueta-nebulosas-y-luna.html).
// Solo Rocola OS, solo la tarjeta (el dibujo por procesador sigue congelado). Funcion «cielo»: claves nebulosas_musica (encendida de fabrica),
// nebulosas_reaccion (0 suave, 1 media, 2 fuerte; 2 de fabrica) y nebulosas_fuerza (40 a 160 %, 100 de fabrica); todas valen en vivo. Sus mandos: la
// Ctrl+F3 -> Cielo -> Aurora y nebulosas (RocolaOs.UnicaCielo.cs).
//
// COMO ES (la pagina es la referencia de la cuenta y del aspecto):
//   - DOS CAPAS dibujadas con ruido de valor (la misma hash, vn y fbm de la pagina): «franja» (una banda de gas con vetas oscuras y polvo de estrellas a lo largo de
//     la recta de la via lactea de XP) y «nubes» (tres nubes de gas, NUBES.C: rosa-violeta, verde-azul, rosa-violeta). Cada una se hornea UNA vez por medida de
//     pantalla, a la MITAD de la pantalla y solo hasta donde llega la capa (0,61 del alto: debajo se desvanece), en un hilo de fondo («nebulosas-
//     hornea», prioridad BelowNormal) y cada una dos veces: con sus colores naturales y en gris (la luminancia por 1,35, como capa() de la pagina) para teñirla con el
//     color de la cancion con el color del vertice. Las coordenadas de la pagina son de 1024x768: a otra medida se escala (x*1024/ancho, y*768/alto). Los mapas llevan
//     un margen de 1 % del ancho por todos lados para la deriva. Al estar listos entran con un fundido de 1,5 s.
//   - DETRAS DE TODO lo del cielo vivo: es un pintor de la capa TrasNieblas (la de g130, donde XP pintaba sus nebulosas, antes de la aurora, el sol, las nubes y las
//     estrellas) con el orden mas bajo; sin pintar bajo las portadas (los huecos de DibujoLigeroGpu.cs). SUMAN luz (la misma mezcla aditiva de las estrellas y de la
//     aurora: Tarjeta.DrawStars, SRC_ALPHA + ONE, con textura): la pagina las pinta con «lighter».
//   - POR CAPA Y POR CUADRO (pinta() de la pagina): intensidad i = fuerza * (1 - e/2 + e*fz + p*golpe*pul) (pul 0,45 la franja, 1 las nubes), alfa = min(1, i/PRE) (las
//     capas se hornean a PRE = 2,1 veces su brillo y la ganancia 0,27 / 0,30 va dentro); color: la version natural con peso (1-k) y la gris teñida con el color de la
//     cancion con peso k (la franja el del GENERO, NebColor; las nubes el de la CARATULA, NebColor2: XP ya los desliza en ~1 s, no se duplica); grados de reaccion suave
//     {p .16, e .26, k .5}, media {.32, .42, .72}, fuerte {.58, .58, .92}. Sin musica: i = 0,8 * fuerza, k = 0 y quietas; el paso entre con y sin musica es de ~1 s.
//   - LA MUSICA: los mismos datos que mueven la aurora (GpuAurora.B: las 8 bandas ya suavizadas de XP, y su reposo): fz es la media de las 8 bandas contra un maximo que se
//     adapta despacio (sube en ~150 ms, baja en ~600 ms) y golpe la mas fuerte de las dos bandas mas graves contra el suyo (sube de golpe, cae en ~150 ms).
//   - LA CALMA (regla 5): mientras alguien elige, e y p se multiplican por la calma del cielo vivo (35 %): se aquieta lo que se mueve.
//   - SOLO DE NOCHE: el factor es la luz de estrellas de DN4 (RocolaOsCielo.EstrellasCuadro: 0 de dia, 0,12 al ponerse el sol, 0,55 a mitad del crepusculo, 1 con la noche
//     cerrada): aparecen y se van como las estrellas.
//   - LA DERIVA: una vuelta lentisima (menos del 1 % del ancho, ~3 min), que solo corre con musica y se frena con la calma; sin musica quietas.
//   - REGLA 3 (el texto blanco se lee): el cielo no pasa de luminancia lineal 0,17 (luma sRGB 0,449). El pico de lo que suman las dos capas (la luma que deja por encima el 0,1 %
//     de los puntos del mapa, con los pesos de cada version de ese cuadro: el polvo suelto no cuenta) no pasa de 0,449 - 0,01 menos la luma del cielo de su zona (las paradas de
//     XP ya con el color del genero), entre 0,12 y 0,40, sea cual sea la fuerza. Las dos capas se escalan por un factor fijo (el que pone en el tope el mayor
//     golpe posible con la fuerza al 100 %: los golpes llegan al tope y los valles quedan debajo, con todo el rango; la fuerza sigue valiendo) (Factor). Se calcula con los ~4 000 puntos mas claros del
//     mapa (unas 4 000 cuentas por cuadro, sin memoria nueva).
// CON nebulosas_musica=0, SIN ROCOLA_OS o con el cielo apagado (cielo=0), no se hornea, no se sube ni se pinta nada y las nebulosas de XP quedan como estaban
// (nebulosas=1 las deja, 0 las quita); encendidas, las de XP no se dibujan nunca (RocolaOsCielo.SinNebulosas).
using System;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    // EL RUIDO DE LA PAGINA, tal cual (hash con la multiplicacion de 32 bits con desborde de Math.imul, ruido de valor y su suma de octavas)
    internal static class RocolaOsNebulosasRuido
    {
        internal static double Hash(int ix, int iy, int s)
        {
            unchecked
            {
                int h = (ix * 374761393) ^ (iy * 668265263) ^ (s * 1442695041);
                h = (h ^ (int)((uint)h >> 13)) * 1274126177;
                return (double)(uint)(h ^ (int)((uint)h >> 16)) / 4294967295.0;
            }
        }
        internal static double Vn(double x, double y, int s)
        {
            double x0 = Math.Floor(x), y0 = Math.Floor(y);
            int ix = (int)x0, iy = (int)y0;
            double fx = x - x0, fy = y - y0, u = fx * fx * (3 - 2 * fx), v = fy * fy * (3 - 2 * fy);
            double a = Hash(ix, iy, s), b = Hash(ix + 1, iy, s), c = Hash(ix, iy + 1, s), d = Hash(ix + 1, iy + 1, s);
            return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
        }
        internal static double Fbm(double x, double y, int s, int o)
        {
            double t = 0, a = .5, f = 1;
            for (int i = 0; i < o; i++) { t += a * Vn(x * f, y * f, s + i * 17); a *= .5; f *= 2.03; }
            return t;
        }
        internal static double Sm(double a, double b, double x)
        {
            double t = (x - a) / (b - a); t = t < 0 ? 0 : t > 1 ? 1 : t; return t * t * (3 - 2 * t);
        }
    }

    // LAS DOS CAPAS COMO CAMPO DE COLOR (en las unidades de la pagina, sin ganancia: pueden pasar de 255)
    internal static class RocolaOsNebulosasCampo
    {
        // la franja: la misma recta de la via lactea de hoy (en coordenadas de la pagina, 1024x768)
        private const double X0 = -82, Y0 = 660, X1 = 1106, Y1 = 46, DX = X1 - X0, DY = Y1 - Y0;
        private static readonly double LL = Math.Sqrt(DX * DX + DY * DY);
        internal const int HojaAlto = 470;   // hasta donde llega el cielo libre de la pagina (debajo, la aurora y la raya del horizonte)

        // suma a o[0..2] lo de la franja en el punto (X, Y) de la pagina
        internal static void Franja(double X, double Y, double[] o)
        {
            double t = ((X - X0) * DX + (Y - Y0) * DY) / (LL * LL), d = ((X - X0) * (-DY) + (Y - Y0) * DX) / LL;
            double w1 = RocolaOsNebulosasRuido.Fbm(X / 190, Y / 190, 11, 4), dd = d + (w1 - .5) * 110, wb = 62 + 30 * Math.Sin(t * 3.1);
            double g = Math.Exp(-(dd * dd) / (wb * wb)); if (g < .004) return;
            double w2 = RocolaOsNebulosasRuido.Fbm(X / 58 + 4 * w1, Y / 58 - 3 * w1, 23, 5);
            double dens = g * (.2 + 2.1 * Math.Pow(w2, 2.0));
            double veta = RocolaOsNebulosasRuido.Fbm(X / 120 + 2.4 * w1, Y / 46 + 1.7 * w1, 41, 4), gl = Math.Exp(-(dd * dd) / (wb * wb * .3)), vt = RocolaOsNebulosasRuido.Sm(.44, .6, veta);
            dens *= 1 - gl * .92 * vt; dens *= .92 + .16 * RocolaOsNebulosasRuido.Vn(X / 1.6, Y / 1.6, 77);
            double nu = Math.Exp(-Math.Pow((t - .45) / .22, 2)) * g;
            o[0] += dens * (122 + 98 * nu); o[1] += dens * (148 + 54 * nu); o[2] += dens * (232 - 40 * nu);
            double hs = RocolaOsNebulosasRuido.Hash((int)Math.Floor(X), (int)Math.Floor(Y), 91);
            if (hs > .9968) { double s = (hs - .9968) / .0032 * g * (1 - gl * .8 * vt) * 330; o[0] += s; o[1] += s; o[2] += s * 1.12; }
        }

        private static readonly double[] ROSA = { 255, 96, 128 }, VIOL = { 118, 112, 235 }, VERD = { 70, 205, 205 }, AZUL = { 96, 128, 245 };
        internal sealed class Nube { internal double X, Y, Rx, Ry, K; internal int S; internal double[] C1, C2; }
        // NUBES.C de la pagina
        internal static readonly Nube[] NubesC =
        {
            new Nube { X = 585, Y = 300, Rx = 92, Ry = 56, C1 = ROSA, C2 = VIOL, S = 13, K = .85 },
            new Nube { X = 905, Y = 128, Rx = 74, Ry = 46, C1 = VERD, C2 = AZUL, S = 17, K = .7 },
            new Nube { X = 355, Y = 398, Rx = 80, Ry = 44, C1 = ROSA, C2 = VIOL, S = 19, K = .6 },
        };
        internal static void Nubes(double X, double Y, double[] o) { for (int i = 0; i < NubesC.Length; i++) UnaNube(X, Y, NubesC[i], o); }
        internal static void UnaNube(double X, double Y, Nube p, double[] o)
        {
            double ux = (X - p.X) / p.Rx, uy = (Y - p.Y) / p.Ry; if (ux * ux + uy * uy > 7) return;
            double w = RocolaOsNebulosasRuido.Fbm(X / 120 + p.S, Y / 120, p.S, 4), w3 = RocolaOsNebulosasRuido.Fbm(X / 120, Y / 120 + p.S, p.S + 3, 4);
            double a = ux + (w - .5) * 1.3, b = uy + (w3 - .5) * 1.3, e = Math.Exp(-(a * a + b * b) * 1.5); if (e < .004) return;
            double f = RocolaOsNebulosasRuido.Fbm(X / 40 + 3.2 * w, Y / 40 - 2.4 * w3, p.S + 9, 5), hil = Math.Pow(f, 2.4) * 3.2, d = e * (.16 + hil) * p.K;
            double k = Math.Min(1, e * f * 2.6);
            o[0] += d * (p.C2[0] + (p.C1[0] - p.C2[0]) * k); o[1] += d * (p.C2[1] + (p.C1[1] - p.C2[1]) * k); o[2] += d * (p.C2[2] + (p.C1[2] - p.C2[2]) * k);
        }
    }

    // LOS MAPAS HORNEADOS DE UNA MEDIDA DE PANTALLA: dos capas (0 franja, 1 nubes), cada una natural y en gris. Sin tarjeta: solo SKBitmap.
    internal sealed class RocolaOsNebulosasMapas : IDisposable
    {
        internal const double Pre = 2.1;                 // las capas se guardan a este brillo y se bajan al pintarlas (asi caben los pulsos)
        internal static readonly double[] Ganancia = { .27, .30 };   // OPC.N1 de la pagina: la ganancia de cada capa
        internal int Ancho, Alto;                        // la pantalla
        internal int Tw, Th, Margen;                     // el mapa: Tw x Th, con un margen (en puntos del mapa) por todos lados; un punto del mapa son 2 de pantalla
        internal SKBitmap[] Nat = new SKBitmap[2], Gris = new SKBitmap[2];
        // LA REJILLA DE MEDIDA (para la regla 3): uno de cada nueve puntos del mapa, con la luma de las cuatro versiones (franja natural y gris, nubes natural y gris), la luma
        // sRGB (0 a 1, a alfa 1) de cada una; Rango es cuantos puntos son el 1 % de todos (el «pico» es el valor del que queda por encima ese 1 %: el polvo suelto y los nucleos no cuentan, como no cuentan las estrellas)
        internal float[] CLnf, CLgf, CLnn, CLgn; internal int Rango = 1;
        internal double Ms; internal string Huella = "";
        internal const int Medio = 2;
        // EL RECUADRO UTIL de cada capa (franja y nubes): lo que no es negro (en la version natural o en la gris) mas un punto por lado (el filtro bilineal lee un vecino);
        // fuera de el la mezcla suma cero, asi que no se dibuja (mismo cuadro, menos puntos). Rec[l*4..]: i0, j0, i1, j1 (i1 y j1 no incluidos), en puntos del mapa; i1 <= i0 = capa vacia.
        internal int[] Rec = new int[8];
        private void CalculaRec(byte[][] nat, byte[][] gris)
        {
            for (int l = 0; l < 2; l++)
            {
                int i0 = Tw, j0 = Th, i1 = -1, j1 = -1;
                for (int v = 0; v < 2; v++)
                {
                    byte[] b = v == 0 ? nat[l] : gris[l];
                    for (int j = 0; j < Th; j++)
                    {
                        int fila = j * Tw * 4;
                        for (int i = 0; i < Tw; i++)
                        {
                            int p = fila + i * 4;
                            if ((b[p] | b[p + 1] | b[p + 2]) == 0) continue;
                            if (i < i0) i0 = i; if (i > i1) i1 = i; if (j < j0) j0 = j; if (j > j1) j1 = j;
                        }
                    }
                }
                if (i1 < 0) { Rec[l * 4] = 0; Rec[l * 4 + 1] = 0; Rec[l * 4 + 2] = 0; Rec[l * 4 + 3] = 0; continue; }
                Rec[l * 4] = Math.Max(0, i0 - 1); Rec[l * 4 + 1] = Math.Max(0, j0 - 1); Rec[l * 4 + 2] = Math.Min(Tw, i1 + 2); Rec[l * 4 + 3] = Math.Min(Th, j1 + 2);
            }
        }

        // El cuadrilatero recortado de la capa l, puesto donde el mapa entero empezaria en (x0, y0) y con sus coordenadas de textura (uMax y vMax: las del mapa entero): false si la capa es toda negra.
        // Cada punto del recuadro cae en la MISMA pantalla y lee la MISMA textura que en el cuadrilatero entero; lo de fuera suma cero.
        internal bool Recuadro(int l, float x0, float y0, float uMax, float vMax, out float cx0, out float cy0, out float cx1, out float cy1, out float u0, out float v0, out float u1, out float v1)
        {
            int i0 = Rec[l * 4], j0 = Rec[l * 4 + 1], i1 = Rec[l * 4 + 2], j1 = Rec[l * 4 + 3];
            cx0 = cy0 = cx1 = cy1 = u0 = v0 = u1 = v1 = 0f;
            if (i1 <= i0 || j1 <= j0) return false;
            float tw = Tw, th = Th, md = Medio;
            cx0 = x0 + i0 * md; cy0 = y0 + j0 * md; cx1 = x0 + i1 * md; cy1 = y0 + j1 * md;
            u0 = uMax * i0 / tw; v0 = vMax * j0 / th; u1 = uMax * i1 / tw; v1 = vMax * j1 / th;
            return true;
        }

        // el tamano del mapa para una pantalla
        internal static void Medidas(int ancho, int alto, out int tw, out int th, out int margen)
        {
            margen = (int)Math.Ceiling(0.01 * ancho / Medio) + 1;
            tw = (ancho + Medio - 1) / Medio + 2 * margen;
            double yMax = (double)RocolaOsNebulosasCampo.HojaAlto * alto / 768.0;
            th = margen + (int)Math.Ceiling(yMax / Medio) + 1;
        }

        internal static RocolaOsNebulosasMapas Hornea(int ancho, int alto)
        {
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            RocolaOsNebulosasMapas r = new RocolaOsNebulosasMapas { Ancho = ancho, Alto = alto };
            int tw, th, m; Medidas(ancho, alto, out tw, out th, out m);
            r.Tw = tw; r.Th = th; r.Margen = m;
            int n = tw * th;
            byte[][] nat = { new byte[n * 4], new byte[n * 4] }, gris = { new byte[n * 4], new byte[n * 4] };
            double[] o = new double[3];
            double ex = 1024.0 / ancho, ey = 768.0 / alto;
            for (int j = 0; j < th; j++)
            {
                double Y = ((j - m + .5) * Medio) * ey;
                double fh = 1 - RocolaOsNebulosasRuido.Sm(352, RocolaOsNebulosasCampo.HojaAlto - 4, Y);   // se desvanece hacia la aurora
                for (int i = 0; i < tw; i++)
                {
                    int p = (j * tw + i) * 4;
                    if (fh <= 0) { for (int l = 0; l < 2; l++) { nat[l][p + 3] = 255; gris[l][p + 3] = 255; } continue; }
                    double X = ((i - m + .5) * Medio) * ex;
                    for (int l = 0; l < 2; l++)
                    {
                        o[0] = o[1] = o[2] = 0;
                        if (l == 0) RocolaOsNebulosasCampo.Franja(X, Y, o); else RocolaOsNebulosasCampo.Nubes(X, Y, o);
                        double mm = fh * Ganancia[l] * Pre, rr = o[0] * mm, vv = o[1] * mm, zz = o[2] * mm, lu = (rr + vv + zz) / 3 * 1.35;
                        nat[l][p] = Byte(zz); nat[l][p + 1] = Byte(vv); nat[l][p + 2] = Byte(rr); nat[l][p + 3] = 255;   // (Bgra)
                        byte g = Byte(lu); gris[l][p] = g; gris[l][p + 1] = g; gris[l][p + 2] = g; gris[l][p + 3] = 255;
                    }
                }
            }
            using (IncrementalHash h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            {
                for (int l = 0; l < 2; l++)
                {
                    h.AppendData(nat[l]); h.AppendData(gris[l]);
                    r.Nat[l] = ABitmap(nat[l], tw, th); r.Gris[l] = ABitmap(gris[l], tw, th);
                }
                r.Huella = Convert.ToHexString(h.GetHashAndReset()).ToLowerInvariant();
                r.PreparaCandidatos(nat, gris, n);
                r.CalculaRec(nat, gris);
            }
            r.Ms = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            return r;
        }
        private static byte Byte(double v) { v = Math.Round(v); return (byte)(v < 0 ? 0 : v > 255 ? 255 : v); }
        private static SKBitmap ABitmap(byte[] bgra, int w, int h)
        {
            SKBitmap b = Mapas.Nuevo(w, h);
            Marshal.Copy(bgra, 0, b.GetPixels(), Math.Min(bgra.Length, b.RowBytes * h));
            b.NotifyPixelsChanged();
            return b;
        }
        private static float Luma(byte[] b, int p) { return (0.2126f * b[p + 2] + 0.7152f * b[p + 1] + 0.0722f * b[p]) / 255f; }
        private void PreparaCandidatos(byte[][] nat, byte[][] gris, int n)
        {
            // (1-12-2026, al juntar) una rejilla de uno de cada tres puntos en cada sentido (un noveno del mapa, unos 14 000 puntos a 1024x768): con el 1 % ya no vale quedarse con
            // «los mas claros por la suma» (con otros pesos son otros puntos); la rejilla vale para cualquier peso y el campo es suave (el polvo suelto no pesa en el 1 %)
            List<int> lista = new List<int>(n / 9 + 16);
            for (int y = 1; y < Th; y += 3) for (int x = 1; x < Tw; x += 3) lista.Add(y * Tw + x);
            int c = lista.Count; Rango = Math.Max(1, (int)Math.Ceiling(c * 0.01));
            CLnf = new float[c]; CLgf = new float[c]; CLnn = new float[c]; CLgn = new float[c];
            for (int q = 0; q < c; q++) { int p = lista[q] * 4; CLnf[q] = Luma(nat[0], p); CLgf[q] = Luma(gris[0], p); CLnn[q] = Luma(nat[1], p); CLgn[q] = Luma(gris[1], p); }
        }
        // EL PICO (luma sRGB de 0 a 1) de lo que suman los dos mapas con los pesos de cada version (alfa por su parte de color; la gris ya por la luma de su tinte): el valor del que
        // queda por encima el 1 % de los puntos. Con los candidatos: unas 16 000 cuentas, sin memoria nueva (por cuadro).
        [ThreadStatic] private static int[] histo;
        internal float Pico(float wnf, float wgf, float wnn, float wgn)
        {
            int c = CLnf != null ? CLnf.Length : 0; if (c == 0) return 0f;
            int[] h = histo ?? (histo = new int[1025]); Array.Clear(h, 0, h.Length);
            for (int q = PicoVectores(h, c, wnf, wgf, wnn, wgn); q < c; q++)   // (la 59, DIB-3) de cuatro en cuatro; aqui, lo que sobra
            {
                float v = wnf * CLnf[q] + wgf * CLgf[q] + wnn * CLnn[q] + wgn * CLgn[q];
                int b = (int)(v * 1024f); h[b < 0 ? 0 : b > 1024 ? 1024 : b]++;
            }
            int acu = 0;
            for (int b = 1024; b >= 0; b--) { acu += h[b]; if (acu >= Rango) return (b + 1) / 1024f; }
            return 0f;
        }
        internal static bool PicoDeUnoEnUno;   // (la prueba: la cuenta de antes)
        // (la 59, DIB-3) las mismas sumas y en el mismo orden, con 4 puntos a la vez (128 bits: el A4 parte en dos las de 256). Dice hasta donde llego.
        private unsafe int PicoVectores(int[] h, int c, float wnf, float wgf, float wnn, float wgn)
        {
            if (PicoDeUnoEnUno || !Sse2.IsSupported) return 0;
            int hasta = c & ~3;
            fixed (float* a = CLnf, b = CLgf, d = CLnn, e = CLgn)
            {
                Vector128<float> x = Vector128.Create(wnf), y = Vector128.Create(wgf), z = Vector128.Create(wnn), w = Vector128.Create(wgn);
                Vector128<float> mil = Vector128.Create(1024f), cero = Vector128<float>.Zero;
                int* n = stackalloc int[4];
                for (int q = 0; q < hasta; q += 4)
                {
                    Vector128<float> v = Sse.Add(Sse.Add(Sse.Add(Sse.Multiply(x, Sse.LoadVector128(a + q)), Sse.Multiply(y, Sse.LoadVector128(b + q))),
                        Sse.Multiply(z, Sse.LoadVector128(d + q))), Sse.Multiply(w, Sse.LoadVector128(e + q)));
                    v = Sse.Min(Sse.Max(Sse.Multiply(v, mil), cero), mil);   // lo mismo que recortar el entero a 0..1024
                    Sse2.Store(n, Sse2.ConvertToVector128Int32WithTruncation(v));
                    h[n[0]]++; h[n[1]]++; h[n[2]]++; h[n[3]]++;
                }
            }
            return hasta;
        }
        public void Dispose()
        {
            for (int l = 0; l < 2; l++) { if (Nat[l] != null) { Nat[l].Dispose(); Nat[l] = null; } if (Gris[l] != null) { Gris[l].Dispose(); Gris[l] = null; } }
        }
    }

    // LA CUENTA (pura: la prueba la recorre): intensidad, color y tope de cada capa por cuadro
    internal static class RocolaOsNebulosasCuenta
    {
        internal static readonly float[] Pul = { 0.45f, 1f };           // cuanto pulsa cada capa con el bajo (OPC.N1 de la pagina)
        internal static readonly float[] ReacP = { .16f, .32f, .58f }, ReacE = { .26f, .42f, .58f }, ReacK = { .5f, .72f, .92f };   // suave, media, fuerte (REAC de la pagina)
        internal const float LumaTotal = 0.449f;                        // la luma sRGB de la luminancia lineal 0,17: lo mas claro que puede estar el cielo bajo el texto blanco (regla 3)
        internal const float LumaTope = 0.40f;                          // lo mas que pueden sumar las nebulosas en su punto mas claro (luma sRGB), aunque el cielo sea muy oscuro

        internal static int Grado(int g) { return g < 0 ? 0 : g > 2 ? 2 : g; }
        // la luz de estrellas (DN4: 0 de dia, 1 con la noche cerrada) a lo que dejan ver las nebulosas (0 a 1)
        internal static float Noche(float luzEstrellas)
        {
            if (!(luzEstrellas > 0f)) return 0f;
            if (luzEstrellas >= 1f) return 1f;
            float t = (luzEstrellas - 0.08f) / 0.92f; if (!(t > 0f)) return 0f;
            return t * t * (3f - 2f * t);
        }
        // LA INTENSIDAD (pinta() de la pagina) y cuanto del color de la cancion (k): w = cuanta musica hay (0 sin ella, 1 con ella), fz y golpe (0 a 1), calma (1 normal, 0,35 eligiendo)
        internal static void Capa(float fuerza, int capa, float w, float fz, float golpe, int reaccion, float calma, out float intensidad, out float k)
        {
            int g = Grado(reaccion); float e = ReacE[g] * calma, p = ReacP[g] * calma;
            float conMusica = 1f - e * 0.5f + e * fz + p * golpe * Pul[capa];
            intensidad = fuerza * ((1f - w) * 0.8f + w * conMusica);
            if (!(intensidad > 0f)) intensidad = 0f;
            k = ReacK[g] * w;
        }
        // (la 53, «Ligera») k de cada capa llevado a una sola version: bajo 0,35 solo la natural, desde 0,65 solo la tenida con el color de la cancion y, en medio, un paso suave
        // (las dos a la vez solo mientras se pasa de una a otra): de 4 cuadrilateros de pantalla a 2 con musica
        internal static float KLigera(float k) { float t = (k - 0.35f) / 0.30f; return t <= 0f ? 0f : t >= 1f ? 1f : t * t * (3f - 2f * t); }
        internal static float Alfa(float intensidad) { float a = intensidad / (float)RocolaOsNebulosasMapas.Pre; return a < 0f ? 0f : a > 1f ? 1f : a; }
        // el tope de la regla 3: si el pico de lo que pintan las capas pasa de lo que deja el cielo, todas bajan juntas
        internal static float Tope(float pico, float tope) { return pico > tope ? tope / pico : 1f; }
        // EL FACTOR DE ESTE CUADRO. Las capas se escalan por un factor FIJO: el que pone en el tope el mayor golpe posible con la fuerza al 100 % (picoRef), con o sin musica. Asi los
        // golpes llegan al tope y los valles quedan por debajo con todo el rango (si se frenara cuadro a cuadro, golpes y valles saldrian igual de claros y no se veria el pulso), y la
        // fuerza sigue valiendo (mas de 100 % aclara lo de abajo y aplasta los golpes contra el tope). Y por si acaso, el pico de ahora nunca pasa del tope.
        internal static float Factor(float picoRef, float picoAhora, float tope)
        {
            float t = Tope(picoRef, tope);
            return t * Tope(picoAhora * t, tope);
        }
        // lo que dejan sumar las nebulosas con un cielo de luma sRGB cielo (el de su zona: lo mas claro entre la parada de arriba y un punto casi al fondo del degradado): el total no pasa de
        // 0,17 (menos 0,01 para el grano), entre 0,12 y 0,40
        internal static float TopeLuma(float cielo)
        {
            float t = LumaTotal - 0.01f - (cielo > 0f ? cielo : 0f);
            return t < 0.12f ? 0.12f : t > LumaTope ? LumaTope : t;
        }
        // la luma de la zona de las nebulosas en un cielo de tres paradas (luma sRGB de arriba, del medio y del fondo)
        internal static float CieloLuma(float arriba, float medio, float fondo)
        {
            float z = medio + 0.85f * (fondo - medio);
            return Math.Max(arriba, Math.Max(medio, z));
        }
        // los pesos de las cuatro versiones (franja natural y gris, nubes natural y gris) a alfas a, color k y luma de tinte c (0 a 1)
        internal static void Pesos(float[] a, float[] k, float[] c, out float wnf, out float wgf, out float wnn, out float wgn)
        {
            wnf = a[0] * (1f - k[0]); wgf = a[0] * k[0] * c[0]; wnn = a[1] * (1f - k[1]); wgn = a[1] * k[1] * c[1];
        }
        // la luma sRGB (0 a 1) de un color 0xRRGGBB
        internal static float LumaDe(uint rgb) { return (0.2126f * ((rgb >> 16) & 255) + 0.7152f * ((rgb >> 8) & 255) + 0.0722f * (rgb & 255)) / 255f; }
    }

    // LOS DOS PICOS DE CADA CUADRO, CON MEMORIA (2-12-2026, F6; G1-03 de la revision). Pico es una cuenta pura de los mapas y de los cuatro pesos (un recorrido de la rejilla,
    // unos 90 us a 1024x768, el doble a 1080p, el triple en la rocola), y Pinta la hacia dos veces por cuadro aunque casi nunca cambie:
    //  - «suma» (con los pesos de ahora): si los cuatro pesos y los mapas son los del cuadro de antes (sin musica o con la musica quieta), es el mismo valor, bit a bit;
    //  - «mayor» (el golpe fuerte que fija el factor): sus pesos salen de la reaccion y de la luma de los dos tintes y de constantes (fuerza 1, fz 0,75, golpe 0,6, sin calma),
    //    asi que solo cambia si cambia alguno de ellos (la cancion, la luna de sangre, el mando) o los mapas.
    // Lo que se calcula es lo mismo (la prueba compara con y sin la memoria cuadro a cuadro en una secuencia de musica inventada); solo se salta repetirlo.
    internal sealed class RocolaOsNebulosasPicos
    {
        internal bool Memoria = true;   // (la prueba lo apaga para comparar)
        internal long Cuentas, Reusos;
        private bool memoSuma, memoMax; private RocolaOsNebulosasMapas memoMapas, memoMaxMapas;
        private float memoW0, memoW1, memoW2, memoW3, memoSumaV, memoM0, memoM1, memoM2, memoM3, memoMaxV;
        internal float Suma(RocolaOsNebulosasMapas mapas, float w0, float w1, float w2, float w3)
        {
            if (Memoria && memoSuma && ReferenceEquals(memoMapas, mapas) && memoW0 == w0 && memoW1 == w1 && memoW2 == w2 && memoW3 == w3) { Reusos++; return memoSumaV; }
            float v = mapas.Pico(w0, w1, w2, w3); Cuentas++;
            memoSuma = true; memoMapas = mapas; memoW0 = w0; memoW1 = w1; memoW2 = w2; memoW3 = w3; memoSumaV = v;
            return v;
        }
        // (la sesion al juntar) la memoria del golpe fuerte va por SUS CUATRO PESOS, como la de «suma» (antes por la reaccion y las lumas de los tintes, de las
        // que salen: lo mismo mientras nadie cambie como se calculan los pesos; por los pesos es lo mismo por construccion). 'reac' y las lumas ya no se usan
        internal float Mayor(RocolaOsNebulosasMapas mapas, int reac, float cl0, float cl1, float w0, float w1, float w2, float w3)
        {
            if (Memoria && memoMax && ReferenceEquals(memoMaxMapas, mapas) && memoM0 == w0 && memoM1 == w1 && memoM2 == w2 && memoM3 == w3) { Reusos++; return memoMaxV; }
            float v = mapas.Pico(w0, w1, w2, w3); Cuentas++;
            memoMax = true; memoMaxMapas = mapas; memoM0 = w0; memoM1 = w1; memoM2 = w2; memoM3 = w3; memoMaxV = v;
            return v;
        }
        internal void Olvida() { memoSuma = memoMax = false; memoMapas = memoMaxMapas = null; }
    }

    // LA MUSICA QUE SIGUEN (fz y golpe, de las ocho bandas de la aurora): sin tarjeta, la prueba la recorre
    internal sealed class RocolaOsNebulosasMusica
    {
        internal float Fz, Golpe, W;              // fz y golpe (0 a 1) y cuanta musica hay (0 a 1, suavizado ~1 s)
        internal float RefFz = 0.25f, RefGolpe = 0.2f;   // los maximos que se adaptan despacio (suben de golpe, bajan en ~20 s)
        private static float Sana(float v) { return !(v > 0f) ? 0f : v > 1f ? 1f : v; }
        // un paso de dt segundos con las ocho bandas b (null si no hay), si hay aurora (hay) y cuanto hay de reposo (1 callada, 0 con musica)
        internal void Paso(float[] b, bool hay, float reposo, double dt)
        {
            if (!(dt > 0)) dt = 0; else if (dt > 0.25) dt = 0.25;
            float meta = hay ? 1f - Sana(reposo) : 0f;
            W += (meta - W) * (float)(1.0 - Math.Exp(-dt / 0.35));
            if (hay && b != null && b.Length >= 8)
            {
                float suma = 0f; for (int i = 0; i < 8; i++) suma += Sana(b[i]);
                float media = suma / 8f, grave = Math.Max(Sana(b[0]), Sana(b[1]));
                float dec = (float)Math.Exp(-dt / 20.0);
                RefFz = Math.Max(media, 0.12f + (RefFz - 0.12f) * dec);
                RefGolpe = Math.Max(grave, 0.15f + (RefGolpe - 0.15f) * dec);
                float fzN = Math.Min(1f, media / RefFz), gN = Math.Min(1f, grave / RefGolpe);
                Fz += (fzN - Fz) * (float)(1.0 - Math.Exp(-dt / (fzN > Fz ? 0.05 : 0.2)));   // sube en ~150 ms, baja en ~600 ms
                Golpe = Math.Max(gN, Golpe * (float)Math.Exp(-dt / 0.15));                   // sube de golpe, cae en ~150 ms
            }
            else
            {
                Fz *= (float)Math.Exp(-dt / 0.2); Golpe *= (float)Math.Exp(-dt / 0.15);
            }
        }
    }

    // LO QUE SE LEE DE LAS CLAVES (una vez por foto del cielo, o sea cada segundo) y el pintor
    internal static class RocolaOsNebulosas
    {
        internal const string Clave = "nebulosas_musica", ClaveReaccion = "nebulosas_reaccion", ClaveFuerza = "nebulosas_fuerza";
        private static RocolaOsCieloFoto fotoLeida; private static bool toma; private static int reaccion = 2, fuerza = 100;
        private static void Lee()
        {
            RocolaOsCieloFoto f = RocolaOsCielo.Foto;
            if (ReferenceEquals(f, fotoLeida)) return;
            bool t = false; int r = 2, fu = 100;
            if (f != null && RocolaOs.Activo && f.Cielo)
            {
                t = RocolaOs.AjusteSiNo(Clave);
                r = RocolaOs.AjusteEntero(ClaveReaccion); if (r < 0 || r > 2) r = 2;
                fu = RocolaOs.AjusteEntero(ClaveFuerza); if (fu < 40 || fu > 160) fu = 100;
            }
            reaccion = r; fuerza = fu; toma = t; fotoLeida = f;
        }
        // si las nebulosas nuevas van (y entonces las de XP no se dibujan)
        internal static bool Toma { get { Lee(); return toma && RocolaOsCielo.Va; } }
        internal static int Reaccion { get { Lee(); return reaccion; } }
        internal static float Fuerza { get { Lee(); return fuerza / 100f; } }
    }

    internal sealed class RocolaOsCieloNebulosas : RocolaOsCieloPintor
    {
        internal override bool DeAntes { get { return true; } }   // (la 59) con el cielo nuevo no va
        internal RocolaOsCieloNebulosas() { Quien = "NB las nebulosas que siguen la musica"; Orden = RocolaOsCieloOrden.Nucleo + 10; }

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsCielo.PonPintor(RocolaOsCieloCapa.TrasNieblas, new RocolaOsCieloNebulosas()); }

        private RocolaOsNebulosasMapas mapas;           // lo horneado (en memoria, para volver a subirlo si la tarjeta se pierde)
        private readonly IntPtr[] tex = new IntPtr[4];  // 0 franja natural, 1 franja gris, 2 nubes natural, 3 nubes gris
        private readonly float[] us = new float[4], vs = new float[4];
        private GpuStarfield de;                        // el campo de estrellas para el que se subieron
        private int horneando; private volatile RocolaOsNebulosasMapas listo; private volatile bool fallo;
        private float entrada;                          // el fundido de entrada (0 a 1)
        private readonly RocolaOsNebulosasMusica musica = new RocolaOsNebulosasMusica();
        private readonly float[] bandas = new float[8];
        private long estadoMs; private double msAvance = -1, deriva;           // la deriva: fase en radianes
        private readonly Tarjeta.Vtx[] quad = new Tarjeta.Vtx[6];
        // lo que dice vivo.txt y la prueba
        // (la 55, B12) el texto de diagnostico se arma al pedirlo, de las cifras de la ultima vez (antes se armaba dos veces por segundo: unos 15 textos nuevos cada vez)
        private static string estadoFijo = ""; private static bool estadoCifras; private static float ueW, ueFz, ueGolpe, ueNoche, uePico, uePicoMax, ueFactor, ueCielo, ueTopeLuma;
        internal static string UltimoEstado
        {
            get
            {
                if (!estadoCifras) return estadoFijo;
                return "w=" + ueW.ToString("0.00", CultureInfo.InvariantCulture) + " fz=" + ueFz.ToString("0.00", CultureInfo.InvariantCulture)
                    + " golpe=" + ueGolpe.ToString("0.00", CultureInfo.InvariantCulture) + " noche=" + ueNoche.ToString("0.00", CultureInfo.InvariantCulture) + " pico=" + uePico.ToString("0.00", CultureInfo.InvariantCulture) + " (mayor " + uePicoMax.ToString("0.00", CultureInfo.InvariantCulture) + ") factor=" + ueFactor.ToString("0.00", CultureInfo.InvariantCulture) + " (cielo " + ueCielo.ToString("0.00", CultureInfo.InvariantCulture) + ", deja sumar " + ueTopeLuma.ToString("0.00", CultureInfo.InvariantCulture) + ")";
            }
        }
        private readonly RocolaOsNebulosasPicos picos = new RocolaOsNebulosasPicos();   // (2-12-2026, F6) los dos picos del cuadro, con memoria

        // ---------- antes del cuadro (fuera de Begin): hornear (hilo de fondo), subir y soltar ----------
        internal override void Prepara(GpuPanel p)
        {
            if (!RocolaOsNebulosas.Toma) { if (mapas != null || listo != null || tex[0] != IntPtr.Zero) Libera(); return; }
            GpuStarfield st = p.RocolaOsEstrellas;
            if (st == null || !ReferenceEquals(st, RocolaOsCielo.Principal) || fallo) return;
            RocolaOsCieloEscena e = RocolaOsCielo.Escena;
            if (e.Ancho < 64 || e.Alto < 64) return;
            // lo que dejo el hilo
            RocolaOsNebulosasMapas r = listo;
            if (r != null)
            {
                listo = null;
                if (r.Ancho == e.Ancho && r.Alto == e.Alto)
                {
                    SueltaTexturas(); if (mapas != null) mapas.Dispose();
                    mapas = r; entrada = 0f;
                    RocolaOs.Apunta("cielo", "nebulosas: " + r.Ancho + "x" + r.Alto + ", mapas de " + r.Tw + "x" + r.Th + " horneados en " + r.Ms.ToString("0", CultureInfo.InvariantCulture) + " ms (sha " + r.Huella.Substring(0, 12) + ")");
                }
                else r.Dispose();
            }
            if (mapas != null && (mapas.Ancho != e.Ancho || mapas.Alto != e.Alto)) { SueltaTexturas(); mapas.Dispose(); mapas = null; entrada = 0f; }
            if (mapas == null) { Pide(e.Ancho, e.Alto); return; }
            if (!ReferenceEquals(de, st) || tex[0] == IntPtr.Zero) Sube(st);
        }
        private void Pide(int ancho, int alto)
        {
            if (Interlocked.CompareExchange(ref horneando, 1, 0) != 0) return;
            RocolaOs.Hilo("nebulosas-hornea", ThreadPriority.BelowNormal, delegate
            {
                try { listo = RocolaOsNebulosasMapas.Hornea(ancho, alto); }
                catch (Exception ex) { fallo = true; RocolaOs.Falla("cielo", "hornear las nebulosas", ex); }
                finally { Volatile.Write(ref horneando, 0); }
            });
        }
        private void Sube(GpuStarfield st)
        {
            SueltaTexturas();
            for (int l = 0; l < 2; l++)
            {
                tex[l * 2] = st.CreateOverlay(mapas.Nat[l], out us[l * 2], out vs[l * 2]);
                tex[l * 2 + 1] = st.CreateOverlay(mapas.Gris[l], out us[l * 2 + 1], out vs[l * 2 + 1]);
            }
            de = st;
        }
        private void SueltaTexturas()
        {
            for (int i = 0; i < tex.Length; i++) if (tex[i] != IntPtr.Zero) { Tarjeta.Suelta(tex[i]); tex[i] = IntPtr.Zero; }
            de = null;
        }
        private void Libera()
        {
            SueltaTexturas();
            if (mapas != null) { mapas.Dispose(); mapas = null; }
            RocolaOsNebulosasMapas r = listo; if (r != null) { listo = null; r.Dispose(); }
            entrada = 0f; msAvance = -1; estadoFijo = ""; estadoCifras = false;
            picos.Olvida();
        }

        // ---------- dentro del cuadro: la capa TrasNieblas ----------
        internal override void Pinta(GpuPanel p, int capa)
        {
            if (mapas == null || tex[0] == IntPtr.Zero || !RocolaOsNebulosas.Toma) return;
            GpuStarfield st = p.RocolaOsEstrellas;
            if (st == null || !ReferenceEquals(st, de) || !ReferenceEquals(st, RocolaOsCielo.Principal) || !p.RocolaOsNebNieblas) return;
            RocolaOsCieloEscena e = RocolaOsCielo.Escena;
            if (mapas.Ancho != e.Ancho || mapas.Alto != e.Alto) return;
            // la musica, la deriva y el fundido (una vez por cuadro de la tarjeta)
            float reposo; bool hay = p.RocolaOsNebAudio(bandas, out reposo);
            if (e.Ms != msAvance)
            {
                double dt = msAvance < 0 ? 0 : Math.Max(0, Math.Min(0.25, e.Dt)); msAvance = e.Ms;
                musica.Paso(hay ? bandas : null, hay, reposo, dt);
                deriva += dt * e.Calma * musica.W * (2 * Math.PI / 200.0);
                if (deriva > 2 * Math.PI) deriva -= 2 * Math.PI;
                entrada = Math.Min(1f, entrada + (float)(dt / 1.5));
            }
            float noche = RocolaOsNebulosasCuenta.Noche(RocolaOsCielo.EstrellasCuadro);
            float visible = noche * entrada;
            if (RocolaOsCielo59.Aire) visible *= Math.Max(0f, RocolaOsCielo59.Despejado - .08f) / .92f;   // (la 59) las nubes y la bruma la tapan; casi tapada no se pinta
            if (!(visible > 0.002f)) { estadoFijo = "dia"; estadoCifras = false; return; }
            float fuerza = RocolaOsNebulosas.Fuerza; int reac = RocolaOsNebulosas.Reaccion;
            float[] al = alfas; float[] kk = ks; uint[] tn = tintes; float[] cl = lumas;
            float rojo = 0.45f * RocolaOsCieloLuna.RojoDeSangre;   // la luna de sangre (lunas especiales): su luz roja tambien en las nebulosas
            tn[0] = AlRojo(Tinte(p.NebColor), rojo); tn[1] = AlRojo(Tinte(p.NebColor2), rojo); cl[0] = RocolaOsNebulosasCuenta.LumaDe(tn[0]); cl[1] = RocolaOsNebulosasCuenta.LumaDe(tn[1]);
            bool lig = RocolaOsLigera53.Si;   // (la 53) «Ligera»: una sola version de cada capa (la natural o la tenida), no las dos sumadas
            for (int l = 0; l < 2; l++)
            {
                float i, k; RocolaOsNebulosasCuenta.Capa(fuerza, l, musica.W, musica.Fz, musica.Golpe, reac, e.Calma, out i, out k);
                al[l] = RocolaOsNebulosasCuenta.Alfa(i); kk[l] = lig ? RocolaOsNebulosasCuenta.KLigera(k) : k;
            }
            float w0, w1, w2, w3; RocolaOsNebulosasCuenta.Pesos(al, kk, cl, out w0, out w1, out w2, out w3);
            float suma = picos.Suma(mapas, w0, w1, w2, w3);
            // un golpe FUERTE de los de siempre con la fuerza al 100 % (fz 0,75 y golpe 0,6, con musica y sin calma): lo que fija el factor. (1-12-2026, al juntar: antes era el mayor golpe posible, fz y golpe en 1, y
            // el reposo quedaba a la mitad del brillo de la maqueta aprobada; los golpes que pasen de este se aplastan contra el tope cuadro a cuadro, como ya hacia Factor)
            for (int l = 0; l < 2; l++) { float iM, kM; RocolaOsNebulosasCuenta.Capa(1f, l, 1f, 0.75f, 0.6f, reac, 1f, out iM, out kM); alM[l] = RocolaOsNebulosasCuenta.Alfa(iM); kM2[l] = lig ? RocolaOsNebulosasCuenta.KLigera(kM) : kM; }
            RocolaOsNebulosasCuenta.Pesos(alM, kM2, cl, out w0, out w1, out w2, out w3);
            float picoMax = picos.Mayor(mapas, reac, cl[0], cl[1], w0, w1, w2, w3);
            float cielo = RocolaOsNebulosasCuenta.CieloLuma(RocolaOsNebulosasCuenta.LumaDe(p.SkyTop), RocolaOsNebulosasCuenta.LumaDe(p.SkyMid), RocolaOsNebulosasCuenta.LumaDe(p.SkyBot));
            float topeLuma = RocolaOsNebulosasCuenta.TopeLuma(cielo), tope = RocolaOsNebulosasCuenta.Factor(picoMax, suma, topeLuma);
            // el sitio: el mapa ocupa de -margen a ancho+margen (y lo mismo arriba) y se mueve dentro de su margen
            int m2 = mapas.Margen * RocolaOsNebulosasMapas.Medio;
            float amp = Math.Max(0f, m2 - 2f);
            float dx = (float)(Math.Sin(deriva) * amp * 0.8), dy = (float)(Math.Sin(deriva * 0.7 + 1.3) * amp * 0.4);
            float x0 = -m2 + dx, y0 = -m2 + dy, x1 = x0 + mapas.Tw * RocolaOsNebulosasMapas.Medio, y1 = y0 + mapas.Th * RocolaOsNebulosasMapas.Medio;
            for (int l = 0; l < 2; l++)
            {
                float af = al[l] * tope * visible, k = kk[l];
                uint a1 = Byte(af * (1f - k)), a2 = Byte(af * k);
                for (int q = 0; q < 2; q++)
                {
                    uint a = q == 0 ? a1 : a2; if (a == 0) continue;
                    int t = l * 2 + q;
                    float cx0, cy0, cx1, cy1, u0, v0, u1, v1;
                    if (!mapas.Recuadro(l, x0, y0, us[t], vs[t], out cx0, out cy0, out cx1, out cy1, out u0, out v0, out u1, out v1)) break;   // capa toda negra: no suma nada
                    p.RocolaOsNebDibuja(tex[t], cx0, cy0, cx1, cy1, u0, v0, u1, v1, (a << 24) | (q == 0 ? 0x00FFFFFFu : tn[l]), quad);
                }
            }
            long ahoraMs = Environment.TickCount64;
            if (ahoraMs - estadoMs < 500) return;   // (el texto de la hoja y de la bitacora, dos veces por segundo: sin memoria nueva en cada cuadro)
            estadoMs = ahoraMs;
            ueW = musica.W; ueFz = musica.Fz; ueGolpe = musica.Golpe; ueNoche = noche; uePico = suma; uePicoMax = picoMax; ueFactor = tope; ueCielo = cielo; ueTopeLuma = topeLuma; estadoCifras = true;
        }
        private readonly float[] alfas = new float[2], ks = new float[2], lumas = new float[2], alM = new float[2], kM2 = new float[2]; private readonly uint[] tintes = new uint[2];
        private static uint Byte(float v) { int b = (int)(v * 255f + 0.5f); return (uint)(b < 0 ? 0 : b > 255 ? 255 : b); }
        // un color 0xRRGGBB llevado una parte (0 a 1) hacia el rojo de la luna de sangre (255,70,50)
        internal static uint AlRojo(uint rgb, float parte)
        {
            if (!(parte > 0.002f)) return rgb; if (parte > 1f) parte = 1f;
            float r = (rgb >> 16) & 255, g = (rgb >> 8) & 255, b = rgb & 255;
            return (Byte((r + (255f - r) * parte) / 255f) << 16) | (Byte((g + (70f - g) * parte) / 255f) << 8) | Byte((b + (50f - b) * parte) / 255f);
        }
        // el color de la cancion a todo su brillo (el de mayor canal a 255, como el de la aurora: ColorReactivo); sin color, el azul de siempre
        internal static uint Tinte(uint argb)
        {
            uint r = (argb >> 16) & 255, g = (argb >> 8) & 255, b = argb & 255, mx = Math.Max(r, Math.Max(g, b));
            if (mx < 10) return 0x008CA0E6u;
            return ((r * 255 / mx) << 16) | ((g * 255 / mx) << 8) | (b * 255 / mx);
        }
    }

    internal sealed partial class GpuPanel
    {
        // lo de XP que necesitan las nebulosas: la perilla de las nieblas, las ocho bandas de la aurora de este cuadro y el dibujo de un mapa sumando luz sin pintar bajo las portadas
        internal bool RocolaOsNebNieblas { get { return Nieblas != GpuStarfield.Bajo; } }
        internal bool RocolaOsNebAudio(float[] dst, out float reposo)
        {
            reposo = 1f;
            if (!auCuadro.Has || auCuadro.B == null || auCuadro.B.Length < 8) return false;
            Array.Copy(auCuadro.B, dst, 8); reposo = auCuadro.Calma;
            return true;
        }
        internal void RocolaOsNebDibuja(IntPtr tex, float x0, float y0, float x1, float y1, float u0, float v0, float u1, float v1, uint argb, Tarjeta.Vtx[] quad)
        {
            if (tex == IntPtr.Zero) return;
            if (nHuecos == 0 || !TocaHueco(x0, y0, x1, y1)) {
                SetV(ref quad[0], x0, y0, u0, v0); quad[0].Color = argb; SetV(ref quad[1], x1, y0, u1, v0); quad[1].Color = argb;
                SetV(ref quad[2], x1, y1, u1, v1); quad[2].Color = argb; SetV(ref quad[5], x0, y1, u0, v1); quad[5].Color = argb;
                quad[3] = quad[0]; quad[4] = quad[2]; stars.RocolaOsDibujaSuma(tex, quad, 2); return;
            }
            int v = Trozos(0, x0, y0, x1, y1, u0, v0, u1, v1, argb);
            if (v >= 3) stars.RocolaOsDibujaSuma(tex, trozosHuecos, v / 3);
        }
    }

    internal sealed partial class GpuStarfield
    {
        // un mapa con textura SUMANDO luz (la mezcla aditiva de las estrellas: SRC_ALPHA + ONE, con el color del vertice por la textura)
        internal void RocolaOsDibujaSuma(IntPtr tex, Tarjeta.Vtx[] v, int tris) { if (Ok && tex != IntPtr.Zero) gpu.DrawStars(v, tris, tex); }
    }
}
