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
// LA CUENTA VA EN UN HILO DE FONDO (la 59, RocolaOsLunaFondo): la pantalla solo la sube cuando esta lista; mientras, sigue la que habia.
// Ganchos: g652 (EnsureLunaCielo: ¿cambio la clave desde que se horneo?), g2630 (¿ya esta horneada?) y g653 (el horno).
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
        private static volatile bool intentado, hay;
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
        // la luna de verdad se va a usar: la clave puesta y los mapas no faltan (si faltan, la de XP). No los lee ni espera: eso es del hilo de fondo
        internal static bool Usa { get { return Activa && (hay || !intentado); } }

        // los dos mapas, decodificados una vez (unos 1,2 MB); false (y una linea en la bitacora, una sola vez) si faltan o fallan
        internal static bool CargaMapas()
        {
            lock (candado)
            {
                if (intentado) return hay;
                try
                {
                    byte[] col = Lee("luna-color.jpg"), rel = Lee("luna-relieve.png");
                    int n = LadoMapa * LadoMapa;
                    float[] r = new float[n], g = new float[n], b = new float[n], x = new float[n], z = new float[n];
                    for (int i = 0; i < n; i++) { r[i] = col[i * 4]; g[i] = col[i * 4 + 1]; b[i] = col[i * 4 + 2]; x[i] = rel[i * 4] / 127.5f - 1f; z[i] = rel[i * 4 + 2] / 127.5f - 1f; }
                    cR = r; cG = g; cB = b; nX = x; nZ = z;
                    Percentil();
                    hay = true;
                }
                catch (Exception ex)
                {
                    RocolaOs.Apunta("cielo", "la luna de verdad: faltan o fallan los mapas (" + ex.Message + "): queda la luna de XP");
                }
                intentado = true;   // (al final: 'hay' ya dice la verdad)
                return hay;
            }
        }
        // LA LUNA NUEVA (la 59, clave luna_nueva; la cuenta de la maqueta): el gris del percentil 99 del disco y la media de la normal, una vez
        private static double gris99 = 200, medNx, medNz = 1;
        private static void Percentil()
        {
            int[] his = new int[256]; int n = 0; double sx = 0, sz = 0;
            for (int y = 0; y < LadoMapa; y++)
                for (int x = 0; x < LadoMapa; x++)
                {
                    double u = (x + 0.5) / LadoMapa * 2 - 1, v = (y + 0.5) / LadoMapa * 2 - 1;
                    if (u * u + v * v > 0.96) continue;   // (z > 0,2)
                    int i = y * LadoMapa + x; int gr = (int)((cR[i] + cG[i] + cB[i]) / 3f); his[gr < 0 ? 0 : gr > 255 ? 255 : gr]++; n++; sx += nX[i]; sz += nZ[i];
                }
            int suma = 0, k = 0; while (k < 255 && (suma += his[k]) < n * 0.99) k++;
            gris99 = Math.Max(32, k); medNx = sx / n; medNz = sz / n;
        }
        internal static bool Nueva { get { RocolaOsCieloFoto f = RocolaOsCielo.Foto; return f != null && f.LunaNueva; } }
        private static double Acota(double v, double a, double b) { return v < a ? a : v > b ? b : v; }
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
        internal static SKBitmap Hornea(int lado, double fase, RocolaOsLunaEsp esp) { return Hornea(lado, fase, esp, Nueva); }
        internal static SKBitmap Hornea(int lado, double fase, RocolaOsLunaEsp esp, bool nueva)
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
            double sinSol = 0.06 + 0.28 * Sm(0.85, 0.97, frac);   // la parte sin sol casi no se ve; solo junto a la llena, como en la maqueta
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
                    double cr, cg, cb, alfa, r0, g0, b0;
                    if (nueva)
                    {
                        // contraste 1,28 sobre el percentil 99, I = (1,55 mu)^0,62 x relieve, orilla 0,62 + 0,38 raiz de z
                        double mn = ux * sx + z * sz, d = mnx * sx + mnz * sz, cerca = Acota(1 - mn / 0.55, 0, 1);
                        double ilu = Math.Pow(Acota(mn * 1.55, 0, 1), 0.62) * (1 + cerca * Acota((d - (medNx * sx + medNz * sz)) * 2.2, -0.5, 0.6));
                        double orilla = 0.62 + 0.38 * Math.Sqrt(z), I01 = Acota(ilu, 0, 1), k = ilu * orilla * 1.06, osc = 1 - I01;
                        r0 = Acota(0.5 + (Acota(mr / gris99, 0, 1.1) - 0.5) * 1.28, 0, 1.15) * k;
                        g0 = Acota(0.5 + (Acota(mg / gris99, 0, 1.1) - 0.5) * 1.28, 0, 1.15) * 0.985 * k;
                        b0 = Acota(0.5 + (Acota(mb / gris99, 0, 1.1) - 0.5) * 1.28, 0, 1.15) * 0.95 * k;
                        if (sombra) Sombra(esp, ux, uy, scx, scy, sw, ref r0, ref g0, ref b0);
                        // la parte sin sol: casi transparente, con un azul del cielo
                        cr = Acota(r0 + 0.075 * osc, 0, 1) * 255; cg = Acota(g0 + 0.14 * osc, 0, 1) * 255; cb = Acota(b0 + 0.33 * osc, 0, 1) * 255;
                        alfa = cov * (sinSol + (1 - sinSol) * Acota(I01 * 3, 0, 1));
                        px[y * lado + x] = (Cuantiza(alfa * 255.0) << 24) | (Cuantiza(cr) << 16) | (Cuantiza(cg) << 8) | Cuantiza(cb);
                        continue;
                    }
                    double bas = ux * sx + z * sz;
                    double mu = mnx * sx + mnz * sz;
                    mu = bas + (mu - bas) * (1.0 - 0.75 * Sm(0.1, 0.6, bas)) * Sm(0.28, 0.8, z);   // el relieve se nota junto a la sombra; a pleno sol y en el borde, casi plano
                    double m0 = mu > 0 ? mu : 0.0, ls = 2.0 * m0 / (m0 + z + 0.001);
                    double I = Sm(-0.02, 0.1, mu) * Math.Min(1.12, 0.5 * ls + 0.5 * Math.Pow(m0, 0.5)) * 1.12, a = Sm(-0.03, 0.13, bas);
                    double al = mg / 255.0, ae = (1.0 - a) * es * al, at = a + ae;
                    if (at <= 0.0) continue;
                    r0 = Rev(mr / 255.0 * I) * 255.0; g0 = Rev(mg / 255.0 * 0.995 * I) * 255.0; b0 = Rev(mb / 255.0 * 0.975 * I) * 255.0;
                    if (sombra) Sombra(esp, ux, uy, scx, scy, sw, ref r0, ref g0, ref b0);
                    cr = (r0 * a + 150.0 * ae) / at;
                    cg = (g0 * a + 172.0 * ae) / at;
                    cb = (b0 * a + 215.0 * ae) / at;
                    alfa = at * cov; if (alfa > 1.0) alfa = 1.0;
                    px[y * lado + x] = (Cuantiza(alfa * 255.0) << 24) | (Cuantiza(cr) << 16) | (Cuantiza(cg) << 8) | Cuantiza(cb);
                }
            Pixeles.EscribeSinPremultiplicar(bm, px, lado);   // los puntos sin premultiplicar van al mapa premultiplicado, como HorneaLuna
            return bm;
        }
        // dentro de la sombra de la Tierra (borde suave): negro rojizo si solo toca, cobrizo (la «sangre» de la maqueta, mas clara hacia un borde) cuanto mas entra
        private static void Sombra(RocolaOsLunaEsp esp, double ux, double uy, double scx, double scy, double sw, ref double r0, ref double g0, ref double b0)
        {
            double s = Sm(2.74, 2.5, Math.Sqrt((ux - scx) * (ux - scx) + (uy - scy) * (uy - scy)));
            if (s <= 0) return;
            double gg = ux * 0.6 - uy * 0.8, f = 0.4 + 0.2 * gg, g1 = gg > 0 ? gg : 0;
            double tr = 0.2 + (f - 0.2) * sw, tg = 0.07 + (f * (0.36 + 0.14 * g1) - 0.07) * sw, tb = 0.05 + (f * (0.2 + 0.07 * g1) - 0.05) * sw;
            r0 *= 1 + s * (tr - 1); g0 *= 1 + s * (tg - 1); b0 *= 1 + s * (tb - 1);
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

    // EL HORNO DE FONDO: una luna cada vez, la ultima que se pidio. La pantalla pregunta en cada cuadro y se lleva la suya cuando esta lista
    internal static class RocolaOsLunaFondo
    {
        private sealed class Pedido
        {
            internal int Lado, Llave; internal double Fase; internal bool Nueva; internal RocolaOsLunaEsp Esp; internal SKBitmap B; internal volatile bool Hecho;
            internal bool Es(int lado, double fase, bool nueva, RocolaOsLunaEsp esp) { return Lado == lado && Fase == fase && Nueva == nueva && Llave == (esp != null ? esp.Llave : 0); }
        }
        private static Pedido actual;       // (solo la toca el hilo de la pantalla)
        internal static double UltimaMs;    // (pruebas) lo que tardo la ultima cuenta, en su hilo
        // true si esa luna ya esta (o si no se pudo: entonces la de XP); si no, la pide y no espera
        internal static bool Lista(int lado, double fase, bool nueva, RocolaOsLunaEsp esp)
        {
            Pedido p = actual;
            if (p != null)
            {
                if (!p.Hecho) return false;
                if (p.Es(lado, fase, nueva, esp)) return true;
                if (p.B != null) p.B.Dispose();   // (se pidio y ya no es la que toca)
            }
            Pedido q = new Pedido { Lado = lado, Fase = fase, Nueva = nueva, Esp = esp, Llave = esp != null ? esp.Llave : 0 };
            actual = q;
            RocolaOs.Hilo("luna de verdad", delegate
            {
                long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                try { q.B = RocolaOsCieloLunaReal.Hornea(q.Lado, q.Fase, q.Esp, q.Nueva); }
                catch (Exception ex) { RocolaOs.Falla("cielo", "hornear la luna", ex); }
                UltimaMs = System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
                q.Hecho = true;
            });
            return false;
        }
        // la que Lista dijo que ya estaba (null si no se pudo); quien se la lleva la suelta
        internal static SKBitmap Toma(int lado, double fase, bool nueva, RocolaOsLunaEsp esp)
        {
            Pedido p = actual;
            if (p == null || !p.Hecho || !p.Es(lado, fase, nueva, esp)) return null;
            actual = null; return p.B;
        }
    }

    internal sealed partial class GpuPanel
    {
        private RocolaOsLunaEsp lunaEspPedida; private bool lunaNuevaPedida;   // con que se pidio (la foto del cielo la cambia otro hilo: entre preguntar y llevarsela podria ser ya otra)
        private bool lunaRealHorneada, lunaNuevaHorneada; private int lunaRealLlave;   // la textura de la luna que hay se horneo con la luna de verdad (y con esta sombra: 0 ninguna)
        private static RocolaOsLunaEsp RocolaOsEspAhora() { RocolaOsCieloFoto f = RocolaOsCielo.Foto; return f != null ? f.Esp : null; }
        // g652 (EnsureLunaCielo): ¿la clave luna_real cambio, o la sombra de un eclipse se movio, desde que se horneo la textura que hay? (entonces se vuelve a hornear). false sin ROCOLA_OS.
        internal bool RocolaOsLunaRealCambio()
        {
            bool usa = RocolaOsCieloLunaReal.Usa;
            if (usa != lunaRealHorneada) return true;
            if (!usa) return false;
            if (RocolaOsCieloLunaReal.Nueva != lunaNuevaHorneada) return true;
            RocolaOsLunaEsp e = RocolaOsEspAhora();
            return (e != null ? e.Llave : 0) != lunaRealLlave;
        }
        // g2630 (EnsureLunaCielo): ¿todavia se esta horneando? (se queda la que haya). Con la de XP, nunca: se hornea ahi mismo, como siempre
        private bool RocolaOsLunaEspera(int lado, double fase)
        { lunaEspPedida = RocolaOsEspAhora(); lunaNuevaPedida = RocolaOsCieloLunaReal.Nueva; return RocolaOsCieloLunaReal.Usa && !RocolaOsLunaFondo.Lista(lado, fase, lunaNuevaPedida, lunaEspPedida); }
        // g653 (EnsureLunaCielo): el horno de la luna: la de verdad con la clave luna_real y el cielo vivo; si no (o si faltan los mapas), Form1.HorneaLuna, como siempre.
        private SKBitmap RocolaOsHornoLuna(int lado, double fase)
        {
            RocolaOsLunaEsp e = lunaEspPedida;
            bool usa = RocolaOsCieloLunaReal.Usa, real; SKBitmap b = usa ? RocolaOsLunaFondo.Toma(lado, fase, lunaNuevaPedida, e) : null;
            if (b != null) real = true; else b = RocolaOsCieloLunaReal.Horno(false, lado, fase, e, out real);
            lunaRealHorneada = real || usa; lunaNuevaHorneada = lunaNuevaPedida; lunaRealLlave = real && e != null ? e.Llave : 0;
            return b;
        }
    }
}
