// LAS FECHAS NUEVAS: EL DIBUJO EN LA TARJETA. Un tramo de vertices del motor (RocolaOsF6.V e I: 20 bytes por punto, triangulos por indices u16) con UNA hoja y
// UN envio. La hoja y los colores ya vienen multiplicados por su transparencia y la mezcla es (ONE, ONE_MINUS_SRC_ALPHA): lo que lleva el alfa en 0 suma luz,
// lo demas tapa, y todo cabe en el mismo dibujo. El sombreador es el de siempre (textura por color). Nada de esto pide memoria.
//   Con la traza o los dibujos saltados (TrazaTarjeta) o mirando los errores de OpenGL va por la lista de siempre, sin indices, para que la prueba lo vea;
//   la cinta de la tarjeta no sabe de esto (como el cielo nuevo y el vidrio); el medidor de area (CuentaArea) si lo cuenta.
#if ROCOLA_GPU
using System;
using System.Runtime.InteropServices;
using Rocola.Pantalla;

namespace Rocola
{
    internal sealed unsafe partial class SombreadoresTarjeta
    {
        // p (atributo 0) lleva solo x, y: OpenGL pone z = 0 y w = 1, que es lo que la rocola manda siempre. ELEMENT_ARRAY_BUFFER a 0: los indices van de la memoria
        internal void TriangulosF6(RocolaOsF6Vtx* v, ushort* indices, int n, int ancho, int alto)
        {
            Medida(puesto, ancho, alto);
            byte* b = (byte*)v; int paso = sizeof(RocolaOsF6Vtx);
            GL.VertexAttribPointer(0, 2, GL.FLOAT, 0, paso, (IntPtr)b); GL.EnableVertexAttribArray(0);
            GL.VertexAttribPointer(1, 4, GL.UNSIGNED_BYTE, 1, paso, (IntPtr)(b + 16)); GL.EnableVertexAttribArray(1);
            GL.VertexAttribPointer(2, 2, GL.FLOAT, 0, paso, (IntPtr)(b + 8)); GL.EnableVertexAttribArray(2);
            GL.BindBuffer(GlMas.ELEMENT_ARRAY_BUFFER, 0);
            GlMas.DrawElements(GL.TRIANGLES, n, GlMas.UNSIGNED_SHORT, indices);
        }
    }

    internal sealed unsafe partial class DispositivoTarjeta
    {
        private Tarjeta.Vtx[] f6Lista;   // (solo pruebas) la lista sin indices
        // nI indices de v (ya en puntos de la pantalla menos medio punto, con el color B, G, R, A). corte: nada debajo de esa fila. True: hecho o no habia que hacer nada
        internal bool RocolaOsF6(uint hoja, RocolaOsF6Vtx[] v, int nV, ushort[] idx, int nI, int corte)
        {
            if (CintaTarjeta.Graba && CintaTarjeta.Fuera) return true;
            if (dev == IntPtr.Zero || lost || !inScene || enMedia || hoja == 0 || nI < 3 || nV < 3 || corte <= 0 || sombreadores == null) return true;
            Tex((IntPtr)hoja); TssModulate(); if (lost) return true;
            Junta(); if (lost) return true;                          // lo pendiente, con SU mezcla
            bool recorta = corte < destAlto;
            Pedidos++;
            if (CuentaArea) AreaPx += F6Area(v, idx, nI, recorta ? corte : destAlto);
            GL.Enable(GL.BLEND); GL.BlendFunc(GL.ONE, GL.ONE_MINUS_SRC_ALPHA);
            stBlend = 0; sombreadores.Usa(sombreadores.TexturaPorColor);   // (la 67) con esta mezcla un punto de alfa cero puede sumar luz: el programa de siempre
            if (recorta) { GL.Enable(GL.SCISSOR_TEST); GL.Scissor(0, 0, destAncho, corte); }   // (la fila 0 es la de arriba: Nativo/DispositivoTarjetaGl.cs)
            try
            {
                if (TrazaTarjeta.Activa || erroresGl) return F6SinIndices(v, idx, nI);
                fixed (RocolaOsF6Vtx* pv = v) fixed (ushort* pi = idx) sombreadores.TriangulosF6(pv, pi, nI, destAncho, destAlto);
                Envios++;
                return true;
            }
            finally
            {
                if (recorta) GL.Disable(GL.SCISSOR_TEST);
                stBlend = 0; Cambios++;                              // (no se sabe: el siguiente Blend la vuelve a poner)
            }
        }
        private bool F6SinIndices(RocolaOsF6Vtx[] v, ushort[] idx, int nI)
        {
            if (f6Lista == null || f6Lista.Length < nI) f6Lista = new Tarjeta.Vtx[nI + 1023];
            for (int i = 0; i < nI; i++) { RocolaOsF6Vtx q = v[idx[i]]; f6Lista[i] = new Tarjeta.Vtx { X = q.X, Y = q.Y, Z = 0f, Rhw = 1f, Color = q.C, U = q.U, V = q.V }; }
            fixed (Tarjeta.Vtx* p = f6Lista) { if (!Triangulos((IntPtr)p, nI / 3)) return false; }
            Envios++;
            return true;
        }
        private double F6Area(RocolaOsF6Vtx[] v, ushort[] idx, int nI, float h)
        {
            float w = destAncho; double a = 0;
            for (int i = 0; i + 2 < nI; i += 3)
            {
                RocolaOsF6Vtx p = v[idx[i]], q = v[idx[i + 1]], r = v[idx[i + 2]];
                float x0 = Recorta(p.X + .5f, w), y0 = Recorta(p.Y + .5f, h), x1 = Recorta(q.X + .5f, w), y1 = Recorta(q.Y + .5f, h), x2 = Recorta(r.X + .5f, w), y2 = Recorta(r.Y + .5f, h);
                a += Math.Abs((double)(x1 - x0) * (y2 - y0) - (double)(x2 - x0) * (y1 - y0)) * 0.5;
            }
            return a;
        }
    }

    internal sealed partial class GpuStarfield
    {
        internal bool RocolaOsF6(uint hoja, RocolaOsF6Vtx[] v, int nV, ushort[] idx, int nI, int corte) { return !Ok || gpu.RocolaOsF6(hoja, v, nV, idx, nI, corte); }
    }
}
#endif
