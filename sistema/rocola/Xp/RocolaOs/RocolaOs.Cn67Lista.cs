// SOLO LAS ESTRELLAS QUE QUEDAN A LA VISTA (la 67). Las 34 751 del cielo entero (8 751 del catalogo y 26 000 de polvo) pasaban por la tarjeta en cada cuadro
// y en la pantalla caen unas 4 500: las demas estan detras, abajo del horizonte o fuera de los lados. Aqui se guarda la lista de las que caen (con margen),
// en su mismo orden, y solo esas se dibujan: los puntos salen iguales. El cielo da la vuelta muy despacio: la lista vale unos dos minutos.
//   - Se arma por partes, Parte estrellas por cuadro, en el hilo de la pantalla y sin memoria nueva: ningun cuadro lo nota.
//   - Mientras no hay lista que valga (al prender, al cambiar el patron, si la hora o la escena saltan) se dibujan todas, como antes: nunca falta una.
#if ROCOLA_GPU
using System;
using Rocola.Pantalla;

namespace Rocola
{
    internal static unsafe class RocolaOsCnLista
    {
        internal static bool Encendida = true;                 // (las pruebas: todas, como antes)
        internal const int Parte = 2048;                       // cuantas se miran por cuadro
        internal const float Margen = .07f, Vale = .024f, Pide = .014f;   // el margen en la pantalla (0 a 1), cuanto puede girar el cielo con ella y cuando se hace otra
        internal static readonly Lote Polvo = new Lote();
        internal static readonly Lote[] Catalogo = { new Lote(), new Lote() };   // una por patron (la de ahora y la de antes, mientras se funden)
        internal static int Vertices, Dibujos;                 // (pruebas) lo que se ha mandado

        internal static float[] RumbosDe(float[] e, int n)
        {
            float[] v = new float[n * 3];
            for (int i = 0; i < n; i++)
            {
                float ra = e[i * 4], de = e[i * 4 + 1], c = MathF.Cos(de);
                v[i * 3] = c * MathF.Cos(ra); v[i * 3 + 1] = c * MathF.Sin(ra); v[i * 3 + 2] = MathF.Sin(de);
            }
            return v;
        }
        internal static void Olvida() { Polvo.Olvida(); Catalogo[0].Olvida(); Catalogo[1].Olvida(); }
        // (al subir las estrellas a la tarjeta) sus buferes y su memoria, de una vez: despues no se pide nada
        internal static void Nace(int todas, int catalogo) { Polvo.Nace(todas); Catalogo[0].Nace(catalogo); Catalogo[1].Nace(catalogo); }
        internal static void Suelta() { Polvo.Suelta(); Catalogo[0].Suelta(); Catalogo[1].Suelta(); }

        internal sealed class Lote
        {
            private readonly float[] de = new float[13], haz = new float[13];   // el giro (9) y la camara (4) de la lista que se ve y de la que se arma
            private ushort[] nueva = new ushort[0]; private int nNueva, va = -1, desde, hasta;
            private int n = -1, nDesde, nHasta; private uint bufer;
            internal int N { get { return n; } }
            internal void Olvida() { n = -1; va = -1; }
            internal void Nace(int cuantas) { Olvida(); nNueva = 0; if (nueva.Length < cuantas) nueva = new ushort[cuantas]; Sube(); }
            internal void Suelta() { Olvida(); if (bufer != 0) { uint b = bufer; GlMas.DeleteBuffers(1, &b); bufer = 0; } }

            // lo mas que pudo moverse un rumbo desde esa lista (la norma del cambio del giro, mas el de la camara); 9 si no se parecen
            private static float Lejos(float[] a, float[] giro, float[] cam)
            {
                if (a[9] != cam[0] || a[10] != cam[1]) return 9f;
                float s = 0f; for (int i = 0; i < 9; i++) { float d = a[i] - giro[i]; s += d * d; }
                return MathF.Sqrt(s) + Math.Abs(a[11] - cam[2]) + Math.Abs(a[12] - cam[3]);
            }
            private static void Apunta(float[] a, float[] giro, float[] cam) { Array.Copy(giro, a, 9); Array.Copy(cam, 0, a, 9, 4); }

            // las estrellas [a, b) del bufer ya atado, con ese giro y esa camara
            internal void Pinta(float[] giro, float[] cam, int a, int b)
            {
                if (b <= a) return;
                float[] r = RocolaOsCnDatos.Listos.Rumbos;
                float lejos = n < 0 || nDesde != a || nHasta != b ? 9f : Lejos(de, giro, cam);
                if (Encendida && r != null && b <= 65535)
                {
                    if (va >= 0 && (desde != a || hasta != b || Lejos(haz, giro, cam) > Pide)) va = -1;   // (la que se armaba ya no sirve: otra desde el principio)
                    if (va < 0 && lejos > Pide) { Apunta(haz, giro, cam); desde = va = a; hasta = b; nNueva = 0; if (nueva.Length < b - a) nueva = new ushort[b - a]; }
                    if (va >= 0)
                    {
                        int fin = Math.Min(hasta, va + Parte); Mira(r, va, fin); va = fin;
                        if (va >= hasta)
                        {
                            va = -1; Sube(); Array.Copy(haz, de, 13); n = nNueva; nDesde = desde; nHasta = hasta; lejos = Lejos(de, giro, cam);
                        }
                    }
                }
                Dibujos++;
                if (!Encendida || lejos > Vale) { Vertices += b - a; GL.DrawArrays(GlMas.POINTS, a, b - a); return; }
                if (n == 0) return;
                Vertices += n;
                GL.BindBuffer(GlMas.ELEMENT_ARRAY_BUFFER, bufer); GlMas.DrawElements(GlMas.POINTS, n, GlMas.UNSIGNED_SHORT, null); GL.BindBuffer(GlMas.ELEMENT_ARRAY_BUFFER, 0);
            }
            private void Sube()
            {
                if (bufer == 0) { uint q; GL.GenBuffers(1, &q); bufer = q; }
                GL.BindBuffer(GlMas.ELEMENT_ARRAY_BUFFER, bufer);
                fixed (ushort* p = nueva) GL.BufferData(GlMas.ELEMENT_ARRAY_BUFFER, (IntPtr)(Math.Max(1, nNueva) * 2), p, GlMas.STATIC_DRAW);
                GL.BindBuffer(GlMas.ELEMENT_ARRAY_BUFFER, 0);
            }
            // las cuentas del sombreador (VsEstrellas): arriba del horizonte, delante, y dentro de la pantalla; todo con margen
            private void Mira(float[] r, int a, int b)
            {
                float g0 = haz[0], g1 = haz[1], g2 = haz[2], g3 = haz[3], g4 = haz[4], g5 = haz[5], g6 = haz[6], g7 = haz[7], g8 = haz[8];
                float sx = (.5f + Margen) * haz[9], sy = (.5f + Margen) * haz[10], s = haz[11], c = haz[12]; int k = nNueva;
                fixed (float* v = r) fixed (ushort* o = nueva)
                    for (int i = a; i < b; i++)
                    {
                        float dx = v[i * 3], dy = v[i * 3 + 1], dz = v[i * 3 + 2], y = g1 * dx + g4 * dy + g7 * dz;
                        if (y < .01f - .03f) continue;
                        float x = g0 * dx + g3 * dy + g6 * dz, z = g2 * dx + g5 * dy + g8 * dz, cz = z * c + y * s, cy = y * c - z * s;
                        if (cz < .02f || Math.Abs(x) > sx * cz || Math.Abs(cy) > sy * cz) continue;
                        o[k++] = (ushort)i;
                    }
                nNueva = k;
            }
        }
    }
}
#endif
