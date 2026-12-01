// EL CIELO VIVO DE ROCOLA OS: LA LUNA DE VERDAD (1-12-2026, la opcion L1 «Real» de CIELO_NOCHE/maqueta-nebulosas-y-luna.html; LEEME.md, «La luna»).
// Mapas: NASA's Scientific Visualization Studio (CGI Moon Kit, uso libre), https://svs.gsfc.nasa.gov/4720.
//
// Cambia SOLO la textura de la luna: en vez de la de XP (HorneaLuna: una bola con mares y la parte sin sol en gris azulado casi opaco) se hornea el
// mapa real de la cara visible (luna-color.jpg, 384 x 384, ya proyectado y ladeado 14 grados) con el relieve (luna-relieve.png: la normal de cada punto
// como RGB, n = rgb/127,5 - 1; x a la derecha, y hacia arriba, z hacia quien mira), alumbrado desde donde le da el sol en esa fase. La parte oscura es
// TRANSPARENTE (se ve el cielo, sin disco negro) con un poco de luz cenicienta en las fases finas. La cuenta es la de la funcion luna(tipo,R,p) de la maqueta.
// Mismo lado, misma geometria (centro lado/2, radio lado/2 - 1) y mismo formato que HorneaLuna: el cuadrilatero de XP (DibujaLunaCielo) y el de DN3
// (RocolaOsLunaPinta) sirven tal cual; el halo no cambia. Se hornea cuando cambia el paso de la fase o el lado, como hoy.
// Clave luna_real (encendida de fabrica; vale en vivo): apagada, con el cielo vivo apagado o sin ROCOLA_OS, la luna es la de XP bit a bit.
// Ganchos: g652 (EnsureLunaCielo: ¿cambio la clave desde que se horneo?) y g653 (el horno).
using System;
using System.IO;
using System.Reflection;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsCieloLunaReal
    {
        internal const int LadoMapa = 384;
        private static readonly object candado = new object();
        private static bool intentado; private static bool hay;
        private static float[] cR, cG, cB;   // el color del mapa, 0 a 255
        private static float[] nX, nZ;       // la normal: x y z (de -1 a 1)

        // la clave, con el cielo vivo y Rocola OS encendidos (la foto del cielo la trae; sin foto, no)
        internal static bool Activa
        {
            get
            {
                if (!RocolaOs.Activo) return false;
                RocolaOsCieloFoto f = RocolaOsCielo.Foto;
                return f != null && f.Cielo && f.LunaReal;
            }
        }
        // la luna de verdad se va a usar: la clave puesta Y los mapas en memoria (si faltan, la de XP)
        internal static bool Usa { get { return Activa && CargaMapas(); } }

        // los dos mapas, decodificados una vez (unos 1,2 MB); false (y una linea en la bitacora, una sola vez) si faltan o fallan
        internal static bool CargaMapas()
        {
            lock (candado)
            {
                if (intentado) return hay;
                intentado = true;
                try
                {
                    byte[] col = Lee("luna-color.jpg"), rel = Lee("luna-relieve.png");
                    int n = LadoMapa * LadoMapa;
                    float[] r = new float[n], g = new float[n], b = new float[n], x = new float[n], z = new float[n];
                    for (int i = 0; i < n; i++) { r[i] = col[i * 4]; g[i] = col[i * 4 + 1]; b[i] = col[i * 4 + 2]; x[i] = rel[i * 4] / 127.5f - 1f; z[i] = rel[i * 4 + 2] / 127.5f - 1f; }
                    cR = r; cG = g; cB = b; nX = x; nZ = z;
                    hay = true;
                }
                catch (Exception ex)
                {
                    hay = false;
                    RocolaOs.Apunta("cielo", "la luna de verdad: faltan o fallan los mapas (" + ex.Message + "): queda la luna de XP");
                }
                return hay;
            }
        }
        private static byte[] Lee(string nombre)   // los puntos RGBA (sin premultiplicar) de un mapa embebido de 384 x 384
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(nombre))
            {
                if (s == null) throw new FileNotFoundException(nombre);
                using (SKBitmap b = SKBitmap.Decode(s, new SKImageInfo(LadoMapa, LadoMapa, SKColorType.Rgba8888, SKAlphaType.Unpremul)))
                {
                    if (b == null || b.Width != LadoMapa || b.Height != LadoMapa) throw new InvalidDataException(nombre + " no es de " + LadoMapa + " x " + LadoMapa);
                    return b.GetPixelSpan().ToArray();
                }
            }
        }

        private static double Sm(double a, double b, double x)
        {
            double t = (x - a) / (b - a); t = t < 0 ? 0 : t > 1 ? 1 : t; return t * t * (3 - 2 * t);
        }
        private static double Rev(double v)   // el revelado: la luna se ve clara contra el cielo, sin quemarse (v de 0 a 1)
        {
            if (v > 1) v = 1; if (v < 0) v = 0; return 1.0 - Math.Pow(1.0 - v, 1.55);
        }
        // el mapa muestreado con filtro bilineal en (u, v) (en puntos del mapa, de centro de punto a centro de punto)
        private static void Muestra(double u, double v, out double r, out double g, out double b, out double nx, out double nz)
        {
            int m = LadoMapa - 1;
            if (u < 0) u = 0; else if (u > m) u = m;
            if (v < 0) v = 0; else if (v > m) v = m;
            int x0 = (int)u, y0 = (int)v, x1 = x0 < m ? x0 + 1 : x0, y1 = y0 < m ? y0 + 1 : y0;
            double fx = u - x0, fy = v - y0, w00 = (1 - fx) * (1 - fy), w10 = fx * (1 - fy), w01 = (1 - fx) * fy, w11 = fx * fy;
            int i00 = y0 * LadoMapa + x0, i10 = y0 * LadoMapa + x1, i01 = y1 * LadoMapa + x0, i11 = y1 * LadoMapa + x1;
            r = cR[i00] * w00 + cR[i10] * w10 + cR[i01] * w01 + cR[i11] * w11;
            g = cG[i00] * w00 + cG[i10] * w10 + cG[i01] * w01 + cG[i11] * w11;
            b = cB[i00] * w00 + cB[i10] * w10 + cB[i01] * w01 + cB[i11] * w11;
            nx = nX[i00] * w00 + nX[i10] * w10 + nX[i01] * w01 + nX[i11] * w11;
            nz = nZ[i00] * w00 + nZ[i10] * w10 + nZ[i01] * w01 + nZ[i11] * w11;
        }

        // LA LUNA REAL de esa fase (0 nueva, 0,25 cuarto creciente con la luz a la derecha, 0,5 llena, 0,75 cuarto menguante: la misma fase y el mismo
        // lado de la luz que HorneaLuna de XP: sol = (sin 2 pi fase, 0, -cos 2 pi fase)). null si los mapas no estan.
        internal static SKBitmap Hornea(int lado, double fase) { return Hornea(lado, fase, null); }
        // con la sombra de la Tierra de un eclipse (RocolaOsLunaEsp: centro en radios de la luna y fraccion cubierta; las lunas especiales, RocolaOs.CieloLunasEspeciales.cs)
        internal static SKBitmap Hornea(int lado, double fase, RocolaOsLunaEsp esp)
        {
            if (!CargaMapas()) return null;
            if (lado < 8) lado = 8;
            double p = fase - Math.Floor(fase);
            SKBitmap bm = Mapas.Nuevo(lado, lado);
            int[] px = new int[lado * lado];
            double e = 2.0 * Math.PI * p, sx = Math.Sin(e), sz = -Math.Cos(e);
            double frac = (1.0 - Math.Cos(e)) / 2.0, es = 0.1 * (1.0 - frac) * (1.0 - frac);
            double R = lado * 0.5 - 1.0, c = lado * 0.5;
            double paso = LadoMapa / (2.0 * R);                   // cuantos puntos del mapa abarca un punto de la luna
            int K = (int)Math.Ceiling(paso); if (K < 1) K = 1; if (K > 4) K = 4;
            double ancho = K > 1 ? paso : 0.0;
            double mitad = LadoMapa * 0.5;
            bool sombra = esp != null && esp.Sombra; double scx = sombra ? esp.Cx : 0, scy = sombra ? esp.Cy : 0, sw = sombra ? esp.Cubierta : 0;
            for (int y = 0; y < lado; y++)
                for (int x = 0; x < lado; x++)
                {
                    double ux = (x + 0.5 - c) / R, uy = (y + 0.5 - c) / R, rr = ux * ux + uy * uy;
                    if (rr >= 1.0) continue;
                    double dist = Math.Sqrt(rr), z = Math.Sqrt(1.0 - rr);
                    double cov = Sm(1.0, 1.0 - 2.2 / R, dist);
                    if (cov <= 0.0) continue;
                    // el mapa en este punto: si abarca varios puntos del mapa se promedian (K x K muestras: sin parpadeo)
                    double mr = 0, mg = 0, mb = 0, mnx = 0, mnz = 0;
                    for (int j = 0; j < K; j++)
                        for (int i = 0; i < K; i++)
                        {
                            double ox = K > 1 ? ((i + 0.5) / K - 0.5) * ancho : 0.0, oy = K > 1 ? ((j + 0.5) / K - 0.5) * ancho : 0.0;
                            double qx = ux + ox / mitad, qy = uy + oy / mitad, qr = Math.Sqrt(qx * qx + qy * qy);
                            if (qr > 0.97) { double k = 0.97 / qr; qx *= k; qy *= k; }   // sin salir del disco del mapa (fuera hay un gris)
                            double a1, a2, a3, a4, a5; Muestra(qx * mitad + mitad - 0.5, qy * mitad + mitad - 0.5, out a1, out a2, out a3, out a4, out a5);
                            mr += a1; mg += a2; mb += a3; mnx += a4; mnz += a5;
                        }
                    double inv = 1.0 / (K * K); mr *= inv; mg *= inv; mb *= inv; mnx *= inv; mnz *= inv;
                    double bas = ux * sx + z * sz;
                    double mu = mnx * sx + mnz * sz;
                    mu = bas + (mu - bas) * (1.0 - 0.75 * Sm(0.1, 0.6, bas)) * Sm(0.28, 0.8, z);   // el relieve se nota junto a la sombra; a pleno sol y en el borde, casi plano
                    double m0 = mu > 0 ? mu : 0.0, ls = 2.0 * m0 / (m0 + z + 0.001);
                    double I = Sm(-0.02, 0.1, mu) * Math.Min(1.12, 0.5 * ls + 0.5 * Math.Pow(m0, 0.5)) * 1.12, a = Sm(-0.03, 0.13, bas);
                    double al = mg / 255.0, ae = (1.0 - a) * es * al, at = a + ae;
                    if (at <= 0.0) continue;
                    double r0 = Rev(mr / 255.0 * I) * 255.0, g0 = Rev(mg / 255.0 * 0.995 * I) * 255.0, b0 = Rev(mb / 255.0 * 0.975 * I) * 255.0;
                    if (sombra)
                    {
                        // dentro de la sombra de la Tierra (borde suave): negro rojizo si solo toca, cobrizo (la «sangre» de la maqueta, mas clara hacia un borde) cuanto mas entra
                        double s = Sm(2.74, 2.5, Math.Sqrt((ux - scx) * (ux - scx) + (uy - scy) * (uy - scy)));
                        if (s > 0)
                        {
                            double gg = ux * 0.6 - uy * 0.8, f = 0.4 + 0.2 * gg, g1 = gg > 0 ? gg : 0;
                            double tr = 0.2 + (f - 0.2) * sw, tg = 0.07 + (f * (0.36 + 0.14 * g1) - 0.07) * sw, tb = 0.05 + (f * (0.2 + 0.07 * g1) - 0.05) * sw;
                            r0 *= 1 + s * (tr - 1); g0 *= 1 + s * (tg - 1); b0 *= 1 + s * (tb - 1);
                        }
                    }
                    double cr = (r0 * a + 150.0 * ae) / at;
                    double cg = (g0 * a + 172.0 * ae) / at;
                    double cb = (b0 * a + 215.0 * ae) / at;
                    double alfa = at * cov; if (alfa > 1.0) alfa = 1.0;
                    px[y * lado + x] = (Cuantiza(alfa * 255.0) << 24) | (Cuantiza(cr) << 16) | (Cuantiza(cg) << 8) | Cuantiza(cb);
                }
            Pixeles.EscribeSinPremultiplicar(bm, px, lado);   // los puntos sin premultiplicar van al mapa premultiplicado, como HorneaLuna
            return bm;
        }
        // el horno que usa el gancho g653: la de verdad si 'usa' y los mapas estan; si no, Form1.HorneaLuna de XP, tal cual
        internal static SKBitmap Horno(bool usa, int lado, double fase, RocolaOsLunaEsp esp, out bool real)
        {
            SKBitmap b = usa ? Hornea(lado, fase, esp) : null;
            real = b != null;
            return b ?? Form1.HorneaLuna(lado, fase);
        }
        private static int Cuantiza(double v) { return v <= 0 ? 0 : v >= 255 ? 255 : (int)(v + 0.5); }
    }

    internal sealed partial class GpuPanel
    {
        private bool lunaRealHorneada; private int lunaRealLlave;   // la textura de la luna que hay se horneo con la luna de verdad (y con esta sombra: 0 ninguna)
        private static RocolaOsLunaEsp RocolaOsEspAhora() { RocolaOsCieloFoto f = RocolaOsCielo.Foto; return f != null ? f.Esp : null; }
        // g652 (EnsureLunaCielo): ¿la clave luna_real cambio, o la sombra de un eclipse se movio, desde que se horneo la textura que hay? (entonces se vuelve a hornear). false sin ROCOLA_OS.
        internal bool RocolaOsLunaRealCambio()
        {
            bool usa = RocolaOsCieloLunaReal.Usa;
            if (usa != lunaRealHorneada) return true;
            if (!usa) return false;
            RocolaOsLunaEsp e = RocolaOsEspAhora();
            return (e != null ? e.Llave : 0) != lunaRealLlave;
        }
        // g653 (EnsureLunaCielo): el horno de la luna: la de verdad con la clave luna_real y el cielo vivo; si no (o si faltan los mapas), Form1.HorneaLuna, como siempre.
        private SKBitmap RocolaOsHornoLuna(int lado, double fase)
        {
            RocolaOsLunaEsp e = RocolaOsEspAhora();
            bool real; SKBitmap b = RocolaOsCieloLunaReal.Horno(RocolaOsCieloLunaReal.Usa, lado, fase, e, out real);
            lunaRealHorneada = real; lunaRealLlave = real && e != null ? e.Llave : 0;
            return b;
        }
    }
}
