// LO QUE DE VERDAD SE MANDA A LA TARJETA. «compara» revisa las cuentas (lo que el motor APUNTA contra la maqueta); esto revisa que los VERTICES digan lo mismo que lo
// apuntado: cada vertice toma un punto de la hoja y tiene que caer donde la maqueta pinta ese punto, con su color. Lo corre «compara» solo, en cada pintada.
// La guirnalda (Ondea) y las orillas (Tira) son una malla continua donde la maqueta pega rebanadas: en la orilla se permite lo
// que los pedazos se enciman (.4), y la guirnalda tiene que pasar por la mitad de cada rebanada (la maqueta las pone a la altura de su mitad).
using System;
using D = Rocola.RocolaOsF6;

namespace Rocola
{
    internal static partial class Programa
    {
        private static string malV; private static double peorTira, peorOnda;
        private static uint Byte(double v) { return (uint)Math.Round(Math.Max(0, Math.Min(1, v)) * 255); }
        private static bool Color(uint c, double r, double g, double b, double al)
        { return Math.Abs((int)(c & 255) - (int)Byte(r)) <= 1 && Math.Abs((int)(c >> 8 & 255) - (int)Byte(g)) <= 1 && Math.Abs((int)(c >> 16 & 255) - (int)Byte(b)) <= 1 && Math.Abs((int)(c >> 24) - (int)Byte(al)) <= 1; }
        // null: todo bien
        private static string Vertices(RocolaOsF6Hoja h, int v0)
        {
            int n = D.nApuntes; malV = null;
            for (int i = 0; i < n && malV == null; )
            {
                int j = i + 1; while (j < n && D.Apuntes[j].v0 == D.Apuntes[i].v0 && D.Apuntes[j].tira == D.Apuntes[i].tira && D.Apuntes[i].tira != 0) j++;
                int a = D.Apuntes[i].v0, b = j < n ? D.Apuntes[j].v0 : D.nV;
                if (b <= a) { if (D.Apuntes[i].al > 0) malV = "no dejo vertices: " + Di(D.Apuntes[i], h); }
                else if (D.Apuntes[i].q == Que.Imagen) Imagenes(h, i, j, a, b); else Sueltos(h, D.Apuntes[i], a, b);
                i = j;
            }
            for (int i = 0; i < D.nI && malV == null; i++) if (D.I[i] >= D.nV) malV = "un indice apunta a un vertice que no hay";
            if (malV == null && n > 0 && D.Apuntes[0].v0 != v0) malV = "hay vertices antes del primer dibujo";
            return malV;
        }
        private static void Imagenes(RocolaOsF6Hoja h, int i0, int i1, int a, int b)
        {
            ref readonly Apunte p = ref D.Apuntes[i0]; RocolaOsF6Imagen q = h.Imagenes[p.n]; double X = p.crudo ? q.CX : q.X, Y = p.crudo ? q.CY : q.Y, tol = .06; int N = i1 - i0;
            if (p.tira == 2) tol = .5;
            float x0 = 1e9f, x1 = -1e9f;
            for (int v = a; v < b; v++)
            {
                ref RocolaOsF6Vtx t = ref D.V[v]; double u = t.U * h.Ancho - X, w = t.V * h.Alto - Y, mejor = 1e9; x0 = Math.Min(x0, t.X); x1 = Math.Max(x1, t.X);
                if (u < -.01 || u > q.W + .01 || w < -.01 || w > q.H + .01) { malV = "toma un punto fuera de su imagen (" + F(u) + ", " + F(w) + "): " + Di(p, h); return; }
                for (int i = i0; i < i1 && p.tira != 1; i++)
                {
                    ref readonly Apunte s = ref D.Apuntes[i]; double fx = (u - s.a) / s.c, fy = (w - s.b) / s.d; if (p.tira != 0 && (fx < -.02 || fx > 1.02)) continue;
                    double dx = s.x0 + fx * (s.x1 - s.x0) + fy * (s.x2 - s.x0) - t.X, dy = s.y0 + fx * (s.y1 - s.y0) + fy * (s.y2 - s.y0) - t.Y; mejor = Math.Min(mejor, Math.Sqrt(dx * dx + dy * dy));
                }
                if (p.tira == 1) mejor = 0; else if (p.tira == 2) peorTira = Math.Max(peorTira, mejor);
                if (!(mejor <= tol)) { malV = "un vertice cae a " + F(mejor) + " puntos de donde va: " + Di(p, h); return; }
                double r = p.crudo ? 1 : D.TinteR, g = p.crudo ? 1 : D.TinteG, z = p.crudo ? 1 : D.TinteB; if (!Color(t.C, r * p.al, g * p.al, z * p.al, p.suma ? 0 : p.al)) { malV = "otro color de vertice (" + t.C.ToString("x8") + "): " + Di(p, h); return; }
            }
            for (int i = i0; i < i1 && p.tira == 1; i++)
            {
                ref readonly Apunte s = ref D.Apuntes[i]; double e = (s.y2 - s.y0) / s.d, c = s.a + s.c / 2, X0 = (s.x0 + s.x1) / 2; bool hubo = false;
                for (int v = a; v + 3 < b; v += 2)
                {
                    ref RocolaOsF6Vtx k = ref D.V[v]; ref RocolaOsF6Vtx l = ref D.V[v + 2]; double u0 = k.U * h.Ancho - X, u1 = l.U * h.Ancho - X; if (c < Math.Min(u0, u1) - .01 || c > Math.Max(u0, u1) + .01 || u0 == u1) continue;
                    double f = (c - u0) / (u1 - u0), y = (k.Y - (k.V * h.Alto - Y) * e) * (1 - f) + (l.Y - (l.V * h.Alto - Y) * e) * f, x = k.X + (l.X - k.X) * f, d = Math.Abs(y - s.y0 + s.b * e); hubo = true; peorOnda = Math.Max(peorOnda, d);
                    if (d > .2 || Math.Abs(x - X0) > .5 || Math.Abs(D.V[v + 1].Y - k.Y - (D.V[v + 1].V - k.V) * h.Alto * e) > .05 || D.V[v + 1].X != k.X) { malV = "la guirnalda no pasa por su rebanada (a " + F(d) + " puntos): " + Di(s, h); return; }
                }
                if (!hubo) { malV = "la guirnalda no llega a una rebanada: " + Di(s, h); return; }
            }
            if (p.tira != 0)
            {   // que la malla llegue de punta a punta
                double m0 = 1e9, m1 = -1e9; for (int i = i0; i < i1; i++) { m0 = Math.Min(m0, Math.Min(D.Apuntes[i].x0, D.Apuntes[i].x1)); m1 = Math.Max(m1, Math.Max(D.Apuntes[i].x0, D.Apuntes[i].x1)); }
                if (Math.Abs(m0 - x0) > .75 || Math.Abs(m1 - x1) > .75) malV = "no llega de punta a punta (" + F(x0) + " a " + F(x1) + ", la maqueta " + F(m0) + " a " + F(m1) + "): " + Di(p, h);
            }
        }
        private static void Sueltos(RocolaOsF6Hoja h, in Apunte p, int a, int b)
        {
            double r = (p.n >> 16 & 255) / 255.0, g = (p.n >> 8 & 255) / 255.0, z = (p.n & 255) / 255.0;
            for (int v = a; v < b; v++)
            {
                ref RocolaOsF6Vtx t = ref D.V[v]; double u = t.U * h.Ancho, w = t.V * h.Alto, x, y;
                if (p.q == Que.Brillo) { x = p.x0 + (u - h.BrilloX - 64) / 64 * p.a; y = p.y0 + (w - h.BrilloY - 64) / 64 * p.b; if (!Color(t.C, r * p.al, g * p.al, z * p.al, 0)) malV = "otro color: " + Di(p, h); }
                else if (p.q == Que.Sombra) { x = p.x0 + (u - h.SombraX) / 128 * p.a; y = p.y0 + (w - h.SombraY) / 32 * p.b; if (!Color(t.C, 4 / 255.0 * p.al, 6 / 255.0 * p.al, 20 / 255.0 * p.al, p.al)) malV = "otro color: " + Di(p, h); }
                else
                {
                    if (!Color(t.C, r * p.al, g * p.al, z * p.al, p.al)) malV = "otro color: " + Di(p, h);
                    if (p.q == Que.Rayita) { x = p.x0 + (u - h.BlancoX) / 4 * p.a; y = v % 2 == a % 2 ? p.y0 : p.y0 + p.b; if (u < h.BlancoX - .51 || u > h.BlancoX + 4.51 || w < h.BlancoY || w > h.BlancoY + 4) malV = "no toma el blanco: " + Di(p, h); }
                    else
                    {   // el hilo: sus cuatro puntas, a un grueso de la linea
                        double l = Math.Sqrt((p.x1 - p.x0) * (p.x1 - p.x0) + (p.y1 - p.y0) * (p.y1 - p.y0)), k = ((t.X - p.x0) * (p.x1 - p.x0) + (t.Y - p.y0) * (p.y1 - p.y0)) / l, s = ((t.X - p.x0) * (p.y1 - p.y0) - (t.Y - p.y0) * (p.x1 - p.x0)) / l;
                        if (Math.Min(Math.Abs(k), Math.Abs(k - l)) > .06 || Math.Abs(Math.Abs(s) - p.a) > .06 || w < h.RayaY || w > h.RayaY + 4) malV = "el hilo no va de punta a punta: " + Di(p, h); continue;
                    }
                }
                if (Math.Abs(x - t.X) > .06 || Math.Abs(y - t.Y) > .06) malV = "un vertice no cae donde va (" + F(t.X) + ", " + F(t.Y) + " y es " + F(x) + ", " + F(y) + "): " + Di(p, h);
            }
        }
    }
}
