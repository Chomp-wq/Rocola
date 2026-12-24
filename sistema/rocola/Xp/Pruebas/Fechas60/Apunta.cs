// Lo que el motor apunta en las pruebas: un renglon por cada dibujo que haria la maqueta (los metodos parciales Apunta... de RocolaOs.F6MotorDibuja.cs; en la
// rocola no existen). Los numeros van en el mismo orden que los del volcador (volcador.js, codigo 5).
using System;

namespace Rocola
{
    internal enum Que { Imagen, Brillo, Sombra, Hilo, Rayita }
    internal struct Apunte { internal Que q; internal int n; internal double a, b, c, d, x0, y0, x1, y1, x2, y2, al; internal bool suma, crudo; internal int v0, tira; }   // v0: los vertices que habia antes de este dibujo; tira: 1 rebanada de una guirnalda, 2 pedazo de una orilla

    internal static partial class RocolaOsF6
    {
        internal static bool Apuntando; internal static readonly Apunte[] Apuntes = new Apunte[8192]; internal static int nApuntes; private static int pedazos;
        private static ref Apunte Otro(Que q, int n, double al) { ref Apunte p = ref Apuntes[nApuntes++]; p = default; p.q = q; p.n = n; p.al = al; p.v0 = nV; p.tira = pedazos; return ref p; }

        static partial void ApuntaImagen(int n, double sx, double sy, double sw, double sh, double m0, double m1, double m2, double m3, double tx, double ty, double L, double U, double w, double h, double al, bool suma, bool crudo)
        {
            if (!Apuntando) return;
            double x0 = tx + m0 * L + m2 * U, y0 = ty + m1 * L + m3 * U, ax = m0 * w, ay = m1 * w, bx = m2 * h, by = m3 * h; if (!(Math.Abs(ax * by - ay * bx) > 1e-6)) return;
            ref Apunte p = ref Otro(Que.Imagen, n, al); p.a = sx; p.b = sy; p.c = sw; p.d = sh; p.x0 = x0; p.y0 = y0; p.x1 = x0 + ax; p.y1 = y0 + ay; p.x2 = x0 + bx; p.y2 = y0 + by; p.suma = suma; p.crudo = crudo;
        }
        static partial void ApuntaLuz(double a, double b, double rx, double ry, uint c, double al) { if (!Apuntando) return; ref Apunte p = ref Otro(Que.Brillo, (int)c, al); p.x0 = a; p.y0 = b; p.a = rx; p.b = ry; }
        static partial void ApuntaSombra(double a, double b, double w, double h, double al) { if (!Apuntando) return; ref Apunte p = ref Otro(Que.Sombra, 0, al); p.x0 = a; p.y0 = b; p.a = w; p.b = h; }
        static partial void ApuntaHilo(double x0, double y0, double x1, double y1, double gr, uint c, double al) { if (!Apuntando) return; ref Apunte p = ref Otro(Que.Hilo, (int)c, al); p.x0 = x0; p.y0 = y0; p.x1 = x1; p.y1 = y1; p.a = gr; }
        static partial void ApuntaRayita(double a, double b, double w, double h, uint c, double al) { if (!Apuntando) return; ref Apunte p = ref Otro(Que.Rayita, (int)c, al); p.x0 = a; p.y0 = b; p.a = w; p.b = h; }

        // las rebanadas de la maqueta (aqui se pinta una sola malla que pasa por los mismos lugares: eso lo mira Vertices.cs)
        static partial void ApuntaOndea(int n, double a, double b, double w, double s, int N, double am, double fase, bool voltea, double al)
        {
            if (!Apuntando) return;
            ref readonly RocolaOsF6Imagen q = ref ima[n]; double rw = q.W / N; pedazos = 1;
            for (int i = 0; i < N; i++)
            {
                double k = (q.OX + (i + .5) * rw) / q.FW, y = am * Math.Sin(t * 1.15 + k * 7 + fase) * Math.Sin(PI * k), X = voltea ? a + w - (q.OX + (i + 1) * rw) * s : a + (q.OX + i * rw) * s;
                ApuntaImagen(n, i * rw, 0, rw, q.H, voltea ? -1 : 1, 0, 0, 1, voltea ? X + rw * s : X, 0, 0, b + q.OY * s + y, rw * s + .7, q.H * s, al, false, false);
            }
            pedazos = 0;
        }
        static partial void ApuntaTira(int n, double a, double b, double w, double h, double ew, double L, double s, bool una, int N, double al)
        {
            if (!Apuntando) return;
            pedazos = 2; Pedazos(n, a, b, w, h, ew, L, s, una, N, al); pedazos = 0;
        }
        private static void Pedazos(int n, double a, double b, double w, double h, double ew, double L, double s, bool una, int N, double al)
        {
            ref readonly RocolaOsF6Imagen q = ref ima[n]; const double f = .12;
            ApuntaImagen(n, 0, 0, q.W * f, q.H, 1, 0, 0, 1, 0, 0, a, b, ew + .4, h, al, false, false);
            if (N % 2 != 0) ApuntaImagen(n, q.W * (1 - f), 0, q.W * f, q.H, 1, 0, 0, 1, 0, 0, a + w - ew - .4, b, ew + .4, h, al, false, false); else ApuntaImagen(n, 0, 0, q.W * f, q.H, -1, 0, 0, 1, a + w, 0, 0, b, ew + .4, h, al, false, false);
            if (L <= 1) return;
            double cw = L / N; if (una) { ApuntaImagen(n, q.W * f, 0, L / s, q.H, 1, 0, 0, 1, 0, 0, a + ew, b, L, h, al, false, false); return; }
            for (int i = 0; i < N; i++) { double X = a + ew + i * cw; if (i % 2 != 0) ApuntaImagen(n, q.W * f, 0, q.W * (1 - 2 * f), q.H, -1, 0, 0, 1, X + cw, 0, 0, b, cw + .4, h, al, false, false); else ApuntaImagen(n, q.W * f, 0, q.W * (1 - 2 * f), q.H, 1, 0, 0, 1, 0, 0, X, b, cw + .4, h, al, false, false); }
        }
    }
}
