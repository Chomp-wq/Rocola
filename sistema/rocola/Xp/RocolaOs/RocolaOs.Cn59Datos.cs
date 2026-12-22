// LOS DATOS DEL CIELO NUEVO (ruido 3D de las nubes, mapa, Via Lactea y estrellas), abiertos en un hilo de fondo (nice 19) una sola vez. Las
// imagenes salen tal cual (sin premultiplicar ni cambiar el color), como en la maqueta. El motor las sube despues, una por cuadro.
using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using SkiaSharp;

namespace Rocola
{
    internal sealed class RocolaOsCnDatos
    {
        internal byte[] Forma, Detalle;                 // 3D, un byte por punto: 128x64x128 y 32x32x32
        internal byte[] Mapa; internal int MapaW, MapaH;         // RGBA
        internal byte[] Lactea, LacteaTenues; internal int LacteaW, LacteaH;   // RGBA; la segunda con las estrellas tenues horneadas (nivel ligero)
        internal float[] Estrellas; internal int Catalogo, Todas;              // (rumbo, altura, magnitud, color) x estrella; primero las del catalogo

        internal static volatile RocolaOsCnDatos Listos;
        internal static volatile bool Fallo;
        private static Thread hilo;

        internal static void Pide()
        {
            if (hilo != null) return;
            hilo = new Thread(PrioridadHilo.Con(Abre)) { IsBackground = true, Name = "cielo nuevo: datos" };
            PrioridadHilo.Pon(hilo, ThreadPriority.Lowest);
            hilo.Start();
        }

        private static byte[] Imagen(string nombre, out int w, out int h)
        {
            using Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(nombre);
            using SKCodec c = SKCodec.Create(s);
            w = c.Info.Width; h = c.Info.Height;
            SKImageInfo info = new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Unpremul);
            byte[] px = new byte[w * h * 4];
            GCHandle g = GCHandle.Alloc(px, GCHandleType.Pinned);
            try { SKCodecResult r = c.GetPixels(info, g.AddrOfPinnedObject()); if (r != SKCodecResult.Success) throw new InvalidDataException(nombre + ": " + r); }
            finally { g.Free(); }
            return px;
        }
        // un atlas de cortes de nx x nz (col por renglon) a una textura 3D de nx x ny x nz (el canal rojo), como la maqueta
        private static byte[] Tres(string nombre, int nx, int ny, int nz, int col)
        {
            int w, h; byte[] d = Imagen(nombre, out w, out h);
            byte[] v = new byte[nx * ny * nz];
            for (int y = 0; y < ny; y++)
                for (int z = 0; z < nz; z++)
                    for (int x = 0; x < nx; x++) v[(z * ny + y) * nx + x] = d[(((y / col) * nz + z) * w + (y % col) * nx + x) * 4];
            return v;
        }

        private static void Abre()
        {
            try
            {
                RocolaOsCnDatos d = new RocolaOsCnDatos();
                d.Forma = Tres("cn-forma.webp", 128, 64, 128, 8);
                d.Detalle = Tres("cn-detalle.png", 32, 32, 32, 8);
                d.Mapa = Imagen("cn-mapa.png", out d.MapaW, out d.MapaH);
                d.Lactea = Imagen("cn-lactea.webp", out d.LacteaW, out d.LacteaH);
                EstrellasDe(d);
                Listos = d;
            }
            catch (Exception ex) { Fallo = true; RocolaOs.Falla("cielo nuevo", "abrir sus datos (queda el cielo de antes)", ex); }
        }

        // las del catalogo y el polvo tenue repartido como la Via Lactea (mismo azar que la maqueta)
        private static void EstrellasDe(RocolaOsCnDatos d)
        {
            byte[] b;
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("cn-estrellas.bin")) using (MemoryStream m = new MemoryStream()) { s.CopyTo(m); b = m.ToArray(); }
            ReadOnlySpan<ushort> u = MemoryMarshal.Cast<byte, ushort>(b);
            int cat = u.Length / 4; float[] a = new float[(cat + 26000) * 4];
            for (int i = 0; i < cat * 4; i += 4)
            {
                a[i] = (float)(u[i] / 65535.0 * 2 * Math.PI); a[i + 1] = (float)((u[i + 1] / 65535.0 - .5) * Math.PI);
                a[i + 2] = u[i + 2] / 1000f - 2f; a[i + 3] = u[i + 3] / 1000f - .5f;
            }
            // la Via Lactea chica (256x128, promedio), para saber donde caen las tenues
            int w = d.LacteaW, h = d.LacteaH;
            float[] chica = new float[256 * 128]; int[] cuantos = new int[256 * 128];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int q = y * 128 / h * 256 + x * 256 / w; chica[q] += d.Lactea[(y * w + x) * 4 + 1]; cuantos[q]++; }
            for (int i = 0; i < chica.Length; i++) chica[i] /= 255f * Math.Max(1, cuantos[i]);
            d.LacteaTenues = (byte[])d.Lactea.Clone();
            long s7 = 7; int n = cat;
            double Az() { s7 = s7 * 16807 % 2147483647; return s7 / 2147483647.0; }
            int k = 0;
            while (k < 26000)
            {
                double ra = Az() * 2 * Math.PI, de = Math.Asin(2 * Az() - 1);
                int px = (int)(((.5 - ra / (2 * Math.PI) + 1) % 1) * 255), py = (int)((.5 - de / Math.PI) * 127);
                double br = chica[py * 256 + px];
                if (Az() > .12 + br * 1.1) continue;
                double mg = 6.6 + 1.5 * Math.Sqrt(Az()), bv = Az() * 1.1;
                a[n * 4] = (float)ra; a[n * 4 + 1] = (float)de; a[n * 4 + 2] = (float)mg; a[n * 4 + 3] = (float)bv; n++; k++;
                // la misma, como un punto en la Via Lactea (nivel ligero)
                int tx = Math.Min(w - 1, (int)(((.5 - ra / (2 * Math.PI) + 1) % 1) * w)), ty = Math.Min(h - 1, (int)((.5 - de / Math.PI) * h)), q = (ty * w + tx) * 4;
                int suma = (int)(130 * Math.Pow(10, -.24 * (mg - 6.6)));
                for (int c = 0; c < 3; c++) d.LacteaTenues[q + c] = (byte)Math.Min(255, d.LacteaTenues[q + c] + suma);
            }
            d.Estrellas = a; d.Catalogo = cat; d.Todas = n;
        }
    }
}
