// LAS FECHAS NUEVAS: EL MOTOR, LOS VERTICES. Cada dibujo se vuelve triangulos de UNA sola hoja en dos arreglos que se reusan (V e I); quien pinta los manda
// tal cual. No se pintan puntos transparentes de balde: cada imagen lleva una malla ajustada a su forma (columnas con su alto justo, hechas por
// Pruebas/Fechas60/hojas.py), y se usa pieza por pieza, solo cuando en ese tamano ahorra mas puntos de los que cuestan sus vertices; si no, un rectangulo. Los brillos grandes van en ocho
// lados (las esquinas de un brillo redondo estan vacias).
using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Rocola
{
    // un vertice: 20 bytes. x, y en puntos de la rocola; u, v de 0 a 1 en la hoja; c = R, G, B, A de 8 bits en ese orden, YA MULTIPLICADO por la transparencia
    [StructLayout(LayoutKind.Sequential)]
    internal struct RocolaOsF6Vtx { internal float X, Y, U, V; internal uint C; }

    internal static partial class RocolaOsF6
    {
        internal const int CUPO_V = 32768, CUPO_I = 98304;
        internal static readonly RocolaOsF6Vtx[] V = new RocolaOsF6Vtx[CUPO_V]; internal static readonly ushort[] I = new ushort[CUPO_I];
        internal static int nV, nI;                     // cuantos van en este cuadro (Cuadro los pone en 0)
        internal static int Perdidos;                   // dibujos que no cupieron (no debe pasar nunca)
        private const double COSTO_V = 24;              // lo que cuesta un vertice, en pixeles pintados (48 por corte: MAPA-CAPAS §3.4)
        private static double costoV = COSTO_V;         // lo mismo, en puntos de cuentas de esta pantalla
        private static double iw, ih;                   // un punto de la hoja, de 0 a 1

        internal static void Limpia() { nV = nI = 0; }
        private static void PreparaHoja() { if (Hoja == null) return; iw = 1.0 / Hoja.Ancho; ih = 1.0 / Hoja.Alto; }

        // ---------- los colores
        [MethodImpl(MethodImplOptions.AggressiveInlining)] private static uint B8(double v) { return (uint)(v * 255 + .5); }
        private static uint Tinta(double A, bool suma, bool crudo) { return (crudo ? B8(A) * 0x010101u : B8(tr * A) | B8(tg * A) << 8 | B8(tb * A) << 16) | (suma ? 0 : B8(A) << 24); }
        private static uint Color(uint c, double A, bool suma) { double k = A / 255; return B8((c >> 16 & 255) * k) | B8((c >> 8 & 255) * k) << 8 | B8((c & 255) * k) << 16 | (suma ? 0 : B8(A) << 24); }

        // ---------- lo basico
        private static bool Cabe(int v, int i) { if (nV + v <= CUPO_V && nI + i <= CUPO_I) return true; Perdidos++; return false; }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void Ver(double x, double y, double u, double v, uint c) { ref RocolaOsF6Vtx q = ref V[nV++]; q.X = (float)x; q.Y = (float)y; q.U = (float)(u * iw); q.V = (float)(v * ih); q.C = c; }
        // une los dos ultimos vertices (arriba, abajo) con los dos de antes
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void Une() { int k = nV - 4, i = nI; nI += 6; I[i] = (ushort)k; I[i + 1] = (ushort)(k + 1); I[i + 2] = (ushort)(k + 2); I[i + 3] = (ushort)(k + 2); I[i + 4] = (ushort)(k + 1); I[i + 5] = (ushort)(k + 3); }
        private static void Recto(double a, double b, double w, double h, double su, double sv, double sw, double sh, uint c)
        {
            if (!Cabe(4, 6)) return;
            Ver(a, b, su, sv, c); Ver(a, b + h, su, sv + sh, c); Ver(a + w, b, su + sw, sv, c); Ver(a + w, b + h, su + sw, sv + sh, c); Une();
        }

        // ---------- una imagen con su matriz: (L, U) su esquina antes de girar y s su escala; area = lo que ocuparia el rectangulo en la pantalla
        private static void Imagen(in RocolaOsF6Imagen q, double m0, double m1, double m2, double m3, double tx, double ty, double L, double U, double s, uint c, double area, bool cruda)
        {
            double qx = cruda ? q.CX : q.X, qy = cruda ? q.CY : q.Y;
            tx += m0 * L + m2 * U; ty += m1 * L + m3 * U; m0 *= s; m1 *= s; m2 *= s; m3 *= s;
            if (q.N > 2 && area * q.Sobra > costoV * (2 * q.N - 4) || q.N == 2 && q.Sobra > 0)
            {
                if (!Cabe(2 * q.N, 6 * q.N - 6)) return;
                float[] X = Hoja.MX, T = Hoja.MT, B = Hoja.MB;
                for (int i = q.M; i < q.M + q.N; i++)
                {
                    double x = X[i], y0 = T[i], y1 = B[i], ax = tx + m0 * x, ay = ty + m1 * x, u = qx + x;
                    Ver(ax + m2 * y0, ay + m3 * y0, u, qy + y0, c); Ver(ax + m2 * y1, ay + m3 * y1, u, qy + y1, c); if (i > q.M) Une();
                }
                return;
            }
            if (!Cabe(4, 6)) return;
            double wx = m0 * q.W, wy = m1 * q.W, hx = m2 * q.H, hy = m3 * q.H;
            Ver(tx, ty, qx, qy, c); Ver(tx + hx, ty + hy, qx, qy + q.H, c); Ver(tx + wx, ty + wy, qx + q.W, qy, c); Ver(tx + wx + hx, ty + wy + hy, qx + q.W, qy + q.H, c); Une();
        }

        // ---------- el brillo redondo
        private const double Oct = 0.41421356237309503;
        private static void Brillo(double a, double b, double rx, double ry, uint c)
        {
            double u = Hoja.BrilloX + 64, v = Hoja.BrilloY + 64;
            if (4 * rx * ry * .1716 < costoV * 4) { Recto(a - rx, b - ry, 2 * rx, 2 * ry, u - 64, v - 64, 128, 128, c); return; }
            if (!Cabe(8, 18)) return;
            const double k = 64 * Oct; double ox = rx * Oct, oy = ry * Oct;   // cuatro columnas: la de la izquierda, dos de en medio y la de la derecha
            Ver(a - rx, b - oy, u - 64, v - k, c); Ver(a - rx, b + oy, u - 64, v + k, c);
            Ver(a - ox, b - ry, u - k, v - 64, c); Ver(a - ox, b + ry, u - k, v + 64, c); Une();
            Ver(a + ox, b - ry, u + k, v - 64, c); Ver(a + ox, b + ry, u + k, v + 64, c); Une();
            Ver(a + rx, b - oy, u + 64, v - k, c); Ver(a + rx, b + oy, u + 64, v + k, c); Une();
        }

        // ---------- la tira que se mece. Cada columna se corre lo que dice la onda ahi; donde la malla tiene columnas muy anchas para la onda, se parten
        private static void Onda(in RocolaOsF6Imagen q, double a, double b, double w, double s, double am, double fase, bool voltea, uint c)
        {
            float[] X = Hoja.MX, T = Hoja.MT, B = Hoja.MB; double b0 = b + q.OY * s, va = Math.Abs(am); bool primero = true;
            for (int i = q.M; i < q.M + q.N; i++)
            {
                int m = 1; double x1 = X[i], t1 = T[i], z1 = B[i], x0 = x1, t0 = t1, z0 = z1;
                if (i > q.M) { x0 = X[i - 1]; t0 = T[i - 1]; z0 = B[i - 1]; double dk = 8 * (x1 - x0) / q.FW; m = Math.Max(1, (int)Math.Ceiling(dk * Math.Sqrt(va / (8 * .12)))); }   // a menos de 0,12 puntos de la onda de verdad
                if (!Cabe(2 * m, 6 * m)) return;
                for (int j = 1; j <= m; j++)
                {
                    double f = (double)j / m, x = x0 + (x1 - x0) * f, y0 = t0 + (t1 - t0) * f, y1 = z0 + (z1 - z0) * f, k = (q.OX + x) / q.FW, d = b0 + am * Math.Sin(t * 1.15 + k * 7 + fase) * Math.Sin(PI * k), px = voltea ? a + w - (q.OX + x) * s : a + (q.OX + x) * s;
                    Ver(px, d + y0 * s, q.X + x, q.Y + y0, c); Ver(px, d + y1 * s, q.X + x, q.Y + y1, c); if (!primero) Une(); primero = false;
                }
            }
        }

        // ---------- una rebanada del reflejo: de x0 a x1 de la imagen, su alto sh desde sy, de cabeza
        private static void Rebanada(in RocolaOsF6Imagen q, double X, double Y, double sx, double L, double s, double x0, double x1, double sy, double sh, double alto, uint c)
        {
            if (!Cabe(4, 6)) return;
            double p0 = X + sx * (L + x0 * s), p1 = X + sx * (L + x1 * s), u0 = q.X + x0, u1 = q.X + x1, v0 = q.Y + sy, v1 = v0 + sh;
            Ver(p0, Y, u0, v0, c); Ver(p0, Y - alto, u0, v1, c); Ver(p1, Y, u1, v0, c); Ver(p1, Y - alto, u1, v1, c); Une();
        }

        // ---------- una orilla: punta, pedazos de en medio (uno derecho y otro en espejo) y punta, en una sola malla: donde uno acaba empieza el otro
        private static void Orilla(in RocolaOsF6Imagen q, double a, double b, double w, double h, double ew, double L, double s, bool una, int N, uint c)
        {
            const double f = .12; double A = q.W * f, B = q.W * (1 - f), cw = L > 1 ? L / N : 0; bool m = q.N > 2 && w * h * q.Sobra > costoV * 2 * (q.N - 2) * Math.Max(1, L / (q.W * s));
            Tramo(q, 0, A, a, a + ew, b, h, m, true, c);
            if (una) { if (L > 1) Tramo(q, A, A + L / s, a + ew, a + ew + L, b, h, m, false, c); Tramo(q, B, q.W, a + w - ew, a + w, b, h, m, true, c); return; }
            for (int i = 0; i < N && L > 1; i++) { double x = a + ew + i * cw; if (i % 2 != 0) Tramo(q, B, A, x, x + cw, b, h, m, false, c); else Tramo(q, A, B, x, x + cw, b, h, m, false, c); }
            if (N % 2 != 0) Tramo(q, B, q.W, a + w - ew, a + w, b, h, m, L <= 1, c); else Tramo(q, A, 0, a + w - ew, a + w, b, h, m, L <= 1, c);
        }
        // de la columna x0 a la x1 de la imagen (para atras si x1 < x0), puestas de X0 a X1. empieza: con vertices nuevos; si no, sigue de los dos ultimos
        private static void Tramo(in RocolaOsF6Imagen q, double x0, double x1, double X0, double X1, double b, double h, bool malla, bool empieza, uint c)
        {
            if (!Cabe(2 * q.N + 4, 6 * q.N + 12)) return;
            float[] X = Hoja.MX; double k = (X1 - X0) / (x1 - x0), s = h / q.H; bool adelante = x1 > x0;
            if (empieza) Columna(q, x0, X0, b, s, malla, c);
            if (malla)
                for (int j = 0; j < q.N; j++) { double x = X[q.M + (adelante ? j : q.N - 1 - j)]; if (adelante ? x > x0 + .01 && x < x1 - .01 : x < x0 - .01 && x > x1 + .01) { Columna(q, x, X0 + (x - x0) * k, b, s, true, c); Une(); } }
            Columna(q, x1, X1, b, s, malla, c); Une();
        }
        private static void Columna(in RocolaOsF6Imagen q, double x, double px, double b, double s, bool malla, uint c)
        {
            double y0 = 0, y1 = q.H;
            if (malla)
            {
                float[] X = Hoja.MX, T = Hoja.MT, B = Hoja.MB; int i = q.M + 1; while (i < q.M + q.N - 1 && X[i] < x) i++;
                double f = (x - X[i - 1]) / (X[i] - X[i - 1]); y0 = T[i - 1] + (T[i] - T[i - 1]) * f; y1 = B[i - 1] + (B[i] - B[i - 1]) * f;
            }
            Ver(px, b + y0 * s, q.X + x, q.Y + y0, c); Ver(px, b + y1 * s, q.X + x, q.Y + y1, c);
        }

        // ---------- un hilo de gr de ancho y una rayita derecha, con la orilla suave (la hoja trae una raya y un cuadrito blancos con un punto de aire)
        private static void Hilo(double x0, double y0, double x1, double y1, double gr, uint c)
        {
            double dx = x1 - x0, dy = y1 - y0, l = Math.Sqrt(dx * dx + dy * dy); if (l <= 0 || !Cabe(4, 6)) return;
            double nx = -dy / l * gr, ny = dx / l * gr, u0 = Hoja.RayaX - .5, u1 = Hoja.RayaX + 1.5, v = Hoja.RayaY + 2;
            Ver(x0 - nx, y0 - ny, u0, v, c); Ver(x0 + nx, y0 + ny, u1, v, c); Ver(x1 - nx, y1 - ny, u0, v, c); Ver(x1 + nx, y1 + ny, u1, v, c); Une();
        }
        private static void Rayita(double a, double b, double w, double h, uint color, double fuerza)
        {
            double A = Lim(fuerza * Ga); ApuntaRayita(a, b, w, h, color, A); if (A <= 0) return;
            Recto(a - w * .125, b, w * 1.25, h, Hoja.BlancoX - .5, Hoja.BlancoY + 1, 5, 2, Color(color, A, false));
        }
    }
}
