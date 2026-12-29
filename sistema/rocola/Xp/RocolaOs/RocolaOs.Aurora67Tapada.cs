// (la 67) LA AURORA QUE QUEDA ENTERA DEBAJO DE UN VIDRIO OPACO NO SE PINTA (disco y buscador). El vidrio_nuevo toma su imagen borrosa antes de la
// aurora (RocolaOs.Vidrio59.cs, capa TrasFondo) y despues su panel, opaco, la tapa: esos puntos se pintaban para nada. Solo se quitan triangulos ENTEROS
// dentro de un rectangulo interior del panel (sin las esquinas redondas), y solo con el panel quieto, opaco y con su imagen lista; entrando o saliendo, todo
// como siempre. La malla guardada no se toca: se escogen los triangulos al mandarla. Sin memoria nueva por cuadro.
#if ROCOLA_GPU
using System;

namespace Rocola
{
    internal static class RocolaOsTapada67
    {
        private static readonly float[] r = new float[4 * 8];   // x0, y0, x1, y1 de cada rectangulo
        private static int n;
        private static ushort[] idxQueda = new ushort[0];
        private static Tarjeta.Vtx[] vtxQueda = new Tarjeta.Vtx[0];
        internal static long Quitados;

        internal static void Nada() { n = 0; }
        // un panel: dos rectangulos (a lo ancho sin las esquinas y a lo alto sin las esquinas), con 2 puntos de orilla
        internal static void Panel(float x, float y, float w, float h, float radio)
        {
            Pon(x + 2f, y + radio + 2f, x + w - 2f, y + h - radio - 2f);
            Pon(x + radio + 2f, y + 2f, x + w - radio - 2f, y + h - 2f);
        }
        private static void Pon(float x0, float y0, float x1, float y1)
        {
            if (n >= 8 || x1 <= x0 || y1 <= y0) return;
            r[n * 4] = x0; r[n * 4 + 1] = y0; r[n * 4 + 2] = x1; r[n * 4 + 3] = y1; n++;
        }
        private static bool Dentro(in Tarjeta.Vtx a, in Tarjeta.Vtx b, in Tarjeta.Vtx c)
        {
            for (int i = 0; i < n * 4; i += 4)
                if (a.X >= r[i] && a.X <= r[i + 2] && a.Y >= r[i + 1] && a.Y <= r[i + 3]
                    && b.X >= r[i] && b.X <= r[i + 2] && b.Y >= r[i + 1] && b.Y <= r[i + 3]
                    && c.X >= r[i] && c.X <= r[i + 2] && c.Y >= r[i + 1] && c.Y <= r[i + 3]) return true;
            return false;
        }
        // malla con indices: true si quito alguno; 'queda' lleva los de 'quedan' triangulos
        internal static bool Indices(Tarjeta.Vtx[] p, ushort[] idx, int tris, out ushort[] queda, out int quedan)
        {
            queda = idx; quedan = tris;
            if (n == 0) return false;
            if (idxQueda.Length < tris * 3) idxQueda = new ushort[idx.Length];
            int m = 0;
            for (int i = 0; i < tris * 3; i += 3)
            {
                ushort a = idx[i], b = idx[i + 1], c = idx[i + 2];
                if (Dentro(p[a], p[b], p[c])) continue;
                idxQueda[m] = a; idxQueda[m + 1] = b; idxQueda[m + 2] = c; m += 3;
            }
            if (m == tris * 3) return false;
            Quitados += tris - m / 3;
            queda = idxQueda; quedan = m / 3;
            return true;
        }
        // lista de triangulos (la bruma de la raya)
        internal static Tarjeta.Vtx[] Lista(Tarjeta.Vtx[] v, ref int tris)
        {
            if (n == 0) return v;
            if (vtxQueda.Length < tris * 3) vtxQueda = new Tarjeta.Vtx[v.Length];
            int m = 0;
            for (int i = 0; i < tris * 3; i += 3)
            {
                if (Dentro(v[i], v[i + 1], v[i + 2])) continue;
                vtxQueda[m] = v[i]; vtxQueda[m + 1] = v[i + 1]; vtxQueda[m + 2] = v[i + 2]; m += 3;
            }
            if (m == tris * 3) return v;
            Quitados += tris - m / 3; tris = m / 3;
            return vtxQueda;
        }
    }

    internal sealed partial class GpuPanel
    {
        // (al final de RocolaOsVidrio59Cuadro) los paneles quietos y opacos de este cuadro
        private void RocolaOsTapada67Pon(bool quieto)
        {
            if (!quieto || !stars.V59Lista) return;
            for (int i = 0; i < v59N; i++) if (v59[i].Alfa < 1f) return;
            for (int i = 0; i < v59N; i++) RocolaOsTapada67.Panel(v59[i].X, v59[i].Y, v59[i].W, v59[i].H, v59[i].R);
        }
    }
}
#endif
