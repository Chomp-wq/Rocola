// (la 60) LA TARJETA SIN PINTAR LO VACIO. Tres imagenes grandes se pintaban enteras aunque casi todo en ellas es transparente del todo:
// el panel del reposo con musica (1280x327: 47 700 puntos con algo de 418 560), la pagina de canciones del disco (6 200 a 7 700 de 428 840
// con dos canciones) y cada verso de la letra (su mapa mide el ancho de la columna, diga lo que diga). En cada punto vacio la tarjeta
// leia la imagen, leia la pantalla, mezclaba con alfa cero y volvia a escribir lo que habia.
//   - El panel y la pagina van punto a texel: se parten en cuadros de 16 y se mandan solo los que tienen algo, en UNA llamada, como la
//     interfaz de XP (Codigo/DibujoLigeroGpu.cs: un cuadro se salta solo si el Y el texel de alrededor son transparentes del todo).
//   - Los versos van a escala y a medio punto: partirlos moveria el redondeo. El dibujo es EL MISMO y la tarjeta solo lo recorta
//     (glScissor) al rectangulo que tiene algo, con un texel y un punto de sobra: dentro sale el mismo numero, bit a bit.
// Sin interruptor: no cambia lo que se ve. La prueba: --prueba-tarjeta60 (RocolaOs.Tarjeta60Prueba.cs).
#if ROCOLA_GPU
using System;
using System.Collections.Generic;
using System.Drawing;
using Rocola.Nativo;
using Rocola.Pantalla;
using SkiaSharp;

namespace Rocola
{
    // QUE CUADROS DE UNA IMAGEN TIENEN ALGO. Se mira cuando lleva un rato quieta y por tramos de filas (un cuadro nunca espera). Lo que se
    // retoca despues por zonas (el reloj del panel) queda marcado «con algo» para siempre: no hay que volver a mirarla.
    internal sealed class RocolaOsTrozos60
    {
        internal const int Lado = GpuPanel.LadoTeselaUi, Filas = 64;
        internal static bool Entero;   // (la prueba) pintarlo todo, como antes
        private static readonly List<int> r = new List<int>(), abiertasA = new List<int>(), abiertasB = new List<int>();   // (solo el hilo de la pantalla)
        internal SKBitmap De;
        private int w, h, tx, ty, fila;
        private bool[] pinta = new bool[0];
        private double desdeMs;
        private bool mirada;
        private TeselasVisibles hecha;

        internal void Olvida() { De = null; hecha = null; mirada = false; }
        internal void Nueva(SKBitmap b, double ms)
        {
            Olvida();
            if (b == null || !TeselasVisibles.LecturaNativa(b)) return;
            De = b; w = b.Width; h = b.Height; tx = (w + Lado - 1) / Lado; ty = (h + Lado - 1) / Lado; fila = 0; desdeMs = ms;
            if (pinta.Length < tx * ty) pinta = new bool[tx * ty]; else Array.Clear(pinta, 0, tx * ty);
        }
        internal void Retoca(Rectangle z)
        {
            if (De == null || z.Width <= 0 || z.Height <= 0) return;
            bool cambia = false;
            int ia = Math.Max(0, (z.Left - 1) / Lado), ib = Math.Min(tx - 1, z.Right / Lado), ja = Math.Max(0, (z.Top - 1) / Lado), jb = Math.Min(ty - 1, z.Bottom / Lado);
            for (int j = ja; j <= jb; j++) for (int i = ia; i <= ib; i++) if (!pinta[j * tx + i]) { pinta[j * tx + i] = true; cambia = true; }
            if (cambia && mirada) Arma();
        }
        // lo que hay que pintar de 'b', o null: todavia no se sabe, no es esa, o casi no ahorra (entonces, entera como siempre)
        internal TeselasVisibles Dame(SKBitmap b, double ms)
        {
            if (De == null || !ReferenceEquals(b, De) || Entero) return null;
            if (mirada) return hecha;
            if (ms - desdeMs < GpuPanel.TeselasQuieta) return null;
            int hasta = Math.Min(h, fila + Filas);
            Mira(fila, hasta); fila = hasta;
            if (fila < h) return null;
            mirada = true; Arma();
            return hecha;
        }
        internal void MiraTodo() { if (De == null) return; Mira(0, h); fila = h; mirada = true; Arma(); }   // (la prueba)
        private unsafe void Mira(int ya, int yb)
        {
            byte* p = (byte*)De.GetPixels(); if (p == null) return;
            long paso = De.RowBytes;
            for (int y = ya; y < yb; y++)
            {
                ReadOnlySpan<uint> s = new ReadOnlySpan<uint>(p + y * paso, w);   // (premultiplicado: sin alfa, el punto entero es 0)
                int ja = y == 0 ? 0 : (y - 1) / Lado, jb = Math.Min(ty - 1, (y + 1) / Lado);
                for (int i = 0, x = 0; i < tx; i++, x += Lado)
                {
                    ReadOnlySpan<uint> c = s.Slice(x, Math.Min(Lado, w - x));
                    if (c.IndexOfAnyExcept(0u) < 0) continue;
                    int ia = c[0] != 0 && i > 0 ? i - 1 : i, ib = c.Length == Lado && c[Lado - 1] != 0 && i + 1 < tx ? i + 1 : i;
                    for (int j = ja; j <= jb; j++) for (int k = ia; k <= ib; k++) pinta[j * tx + k] = true;
                }
            }
        }
        // los cuadros seguidos de una fila hacen una tira; una tira igual a la de arriba la alarga (como TeselasVisibles.De)
        private void Arma()
        {
            r.Clear(); abiertasA.Clear(); abiertasB.Clear();
            List<int> abiertas = abiertasA, nuevas = abiertasB; long pintado = 0;
            for (int j = 0; j < ty; j++)
            {
                nuevas.Clear();
                int y0 = j * Lado, y1 = Math.Min(h, y0 + Lado), anterior = 0;
                for (int i = 0; i < tx; )
                {
                    if (!pinta[j * tx + i]) { i++; continue; }
                    int k = i; while (k < tx && pinta[j * tx + k]) k++;
                    int x0 = i * Lado, x1 = Math.Min(w, k * Lado), sigue = TeselasVisibles.TramoAnterior(r, abiertas, ref anterior, x0, x1);
                    if (sigue >= 0) { r[sigue * 4 + 3] = y1; nuevas.Add(sigue); }
                    else { nuevas.Add(r.Count / 4); r.Add(x0); r.Add(y0); r.Add(x1); r.Add(y1); }
                    pintado += (long)(x1 - x0) * (y1 - y0); i = k;
                }
                List<int> t = abiertas; abiertas = nuevas; nuevas = t;
            }
            TeselasVisibles v = new TeselasVisibles { Ancho = w, Alto = h, Rect = r.ToArray(), N = r.Count / 4, Fraccion = (double)pintado / ((double)w * h) };
            v.Vtx = new Tarjeta.Vtx[v.N * 6];
            for (int i = 0; i < v.Vtx.Length; i++) v.Vtx[i].Rhw = 1f;
            hecha = GpuPanel.SiAhorran(v);
        }
        // EL RECTANGULO CON ALGO de una imagen (texeles; el de fuera excluido); si no se puede leer directo, entera
        internal static unsafe Rectangle Caja(SKBitmap b)
        {
            int w = b.Width, h = b.Height; byte* p = (byte*)b.GetPixels();
            if (p == null || !TeselasVisibles.LecturaNativa(b)) return new Rectangle(0, 0, w, h);
            long paso = b.RowBytes; int xa = w, xb = 0, ya = -1, yb = 0;
            for (int y = 0; y < h; y++)
            {
                ReadOnlySpan<uint> s = new ReadOnlySpan<uint>(p + y * paso, w);
                int a = s.IndexOfAnyExcept(0u); if (a < 0) continue;
                if (ya < 0) ya = y; yb = y + 1;
                if (a < xa) xa = a;
                int z = s.LastIndexOfAnyExcept(0u) + 1; if (z > xb) xb = z;
            }
            return ya < 0 ? Rectangle.Empty : new Rectangle(xa, ya, xb - xa, yb - ya);
        }
    }

    internal sealed partial class GpuPanel
    {
        private readonly RocolaOsTrozos60 estado60 = new RocolaOsTrozos60(), pagina60 = new RocolaOsTrozos60();

        // g2730, g2731: el panel del reposo recien subido: entero, o solo la zona del reloj
        private void RocolaOsEstadoSube60(SKBitmap b, bool zona)
        {
            if (idleTex == IntPtr.Zero) estado60.Olvida();
            else if (zona && ReferenceEquals(estado60.De, b)) estado60.Retoca(IdlePanelDirty);
            else estado60.Nueva(b, AhoraMs());
        }
        // g2732: el panel, con el reposo del todo abierto y punto a texel, sin sus cuadros vacios; si no, el cuadrilatero que ya viene puesto
        private void RocolaOsEstadoPinta60(float py)
        {
            TeselasVisibles t = idleBlend >= 1f && idleW == Width && py == (float)Math.Floor(py) ? estado60.Dame(idleLastBmp, AhoraMs()) : null;
            if (t == null) { stars.DrawQuad(idleTex, adornoQuad); return; }
            DibujaTeselas(idleTex, t, 0, py, Width, py + idleH, idleU, idleV, adornoQuad[0].Color, adornoQuad);
        }

        // g2733: la pagina de canciones recien subida
        private void RocolaOsPiezaSube60(int i, SKBitmap b) { SubePieza(i, b); if (i == 1) pagina60.Nueva(b, AhoraMs()); }
        // g2734: la pagina quieta (sin correrse) y dentro del cristal: sus cuadros con algo, partidos por la fila elegida igual que siempre
        private Tarjeta.Vtx[] pagVtx60 = new Tarjeta.Vtx[0];
        private int pagN60, pagCorteA60, pagCorteB60; private uint pagTinte60; private Rectangle pagSitio60; private TeselasVisibles pagDe60;
        private bool RocolaOsPagina60(Rectangle page, int i, int corteA, int corteB, uint tinte)
        {
            if (i != 1 || songFrameSlide != 0f || piezaTex[1] == IntPtr.Zero || page.Width != piezaW[1] || page.Height != piezaH[1]) return false;
            if (GetPiezaRect != null && !GetPiezaRect(0).Contains(page)) return false;
            TeselasVisibles t = GetPieza != null ? pagina60.Dame(GetPieza(1), AhoraMs()) : null;
            if (t == null) return false;
            if (!ReferenceEquals(t, pagDe60) || pagSitio60 != page || pagCorteA60 != corteA || pagCorteB60 != corteB || pagTinte60 != tinte)
            {
                pagDe60 = t; pagSitio60 = page; pagCorteA60 = corteA; pagCorteB60 = corteB; pagTinte60 = tinte; pagN60 = 0;
                if (pagVtx60.Length < t.N * 12) { pagVtx60 = new Tarjeta.Vtx[t.N * 12]; for (int k = 0; k < pagVtx60.Length; k++) pagVtx60[k].Rhw = 1f; }
                double su = (double)piezaU[1] / t.Ancho, sv = (double)piezaV[1] / t.Alto;
                for (int k = 0; k < t.N; k++)
                {
                    int x0 = t.Rect[k * 4], y0 = t.Rect[k * 4 + 1], x1 = t.Rect[k * 4 + 2], y1 = t.Rect[k * 4 + 3];
                    Pagina60Trozo(page, x0, y0, x1, Math.Min(y1, corteA - page.Top), su, sv, tinte);
                    Pagina60Trozo(page, x0, Math.Max(y0, corteB - page.Top), x1, y1, su, sv, tinte);
                }
            }
            if (pagN60 > 0) stars.DrawTexturedBatch(piezaTex[1], pagVtx60, pagN60 / 3);
            return true;
        }
        private void Pagina60Trozo(Rectangle page, int x0, int y0, int x1, int y1, double su, double sv, uint c)
        {
            if (y1 <= y0) return;
            float a = page.Left + x0 - 0.5f, b = page.Top + y0 - 0.5f, d = page.Left + x1 - 0.5f, e = page.Top + y1 - 0.5f;
            float u0 = (float)(x0 * su), v0 = (float)(y0 * sv), u1 = (float)(x1 * su), v1 = (float)(y1 * sv);
            Tarjeta.Vtx[] v = pagVtx60; int o = pagN60; pagN60 += 6;
            TV(ref v[o], a, b, c, u0, v0); TV(ref v[o + 1], d, b, c, u1, v0); TV(ref v[o + 2], d, e, c, u1, v1);
            TV(ref v[o + 3], a, b, c, u0, v0); TV(ref v[o + 4], d, e, c, u1, v1); TV(ref v[o + 5], a, e, c, u0, v1);
        }
    }

    internal sealed partial class DispositivoTarjeta
    {
        // RECORTA lo que se mande hasta RocolaOsRecortaFin al rectangulo de puntos (x0,y0)-(x1,y1) de la pantalla (la fila 0 es la de arriba: lo pintado va a la
        // textura del fondo). Lo pendiente se manda antes de cambiarlo.
        internal bool RocolaOsRecorta(int x0, int y0, int x1, int y1)
        {
            if (dev == IntPtr.Zero || lost || !inScene || enMedia) return false;
            Junta();
            GL.Enable(GL.SCISSOR_TEST); GL.Scissor(x0, y0, Math.Max(0, x1 - x0), Math.Max(0, y1 - y0));
            return true;
        }
        internal void RocolaOsRecortaFin() { Junta(); GL.Disable(GL.SCISSOR_TEST); }
    }
}
#endif
