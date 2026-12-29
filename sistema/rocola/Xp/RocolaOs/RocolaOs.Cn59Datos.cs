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
        internal byte[] Rizo;                                    // RGBA, como el mapa: (R, R sin cuestas, B, B sin cuestas), para rizar las nubes sin doblarlas
        internal byte[] Lactea; internal int LacteaW, LacteaH;   // RGBA
        internal float[] Estrellas; internal int Catalogo, Todas;              // (rumbo, altura, magnitud, color) x estrella; primero las del catalogo
        internal float[] Rumbos;                                                 // (la 67) hacia donde esta cada una (x, y, z), para saber cuales quedan a la vista
        internal float[] Grandes;                                                // las candidatas a grande o mediana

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
                d.Rizo = RizoDe(d.Mapa, d.MapaW, d.MapaH);
                d.Lactea = Imagen("cn-lactea.webp", out d.LacteaW, out d.LacteaH);
                EstrellasDe(d); d.Rumbos = RocolaOsCnLista.RumbosDe(d.Estrellas, d.Todas);
                d.Grandes = RocolaOsCnGrandes.Arma(d.Estrellas, d.Catalogo); RocolaOsCnRumbos.De(d.Grandes);   // (la 67: hacia donde cae cada una, aqui atras y no al cambiar de patron)
                Listos = d;
            }
            catch (Exception ex) { Fallo = true; RocolaOs.Falla("cielo nuevo", "abrir sus datos (queda el cielo de antes)", ex); }
        }

        // EL RIZO DE LAS NUBES (24-12-2026). El sombreador corre cada punto de la nube con el ruido del mapa, para deshacerle la orilla. Donde el ruido tiene
        // una cuesta mas fuerte que lo que se corre, la imagen se DOBLA y el mismo pedazo sale dos veces: una bolita suelta junto a la nube, o un hoyo de cielo
        // (la «manchita gris azulada») donde la nube esta llena. Aqui se hace, una vez, el mismo ruido con las cuestas limitadas: donde ya era suave queda casi igual.
        internal const int CuestaR = 4, CuestaB = 3;   // lo mas que cambia de un punto al de al lado (de 255); en diagonal, por raiz de 2
        internal static byte[] RizoDe(byte[] mapa, int w, int h)
        {
            byte[] r = new byte[w * h * 4], abajo = new byte[w * h], arriba = new byte[w * h];
            for (int canal = 0; canal <= 2; canal += 2)
            {
                for (int i = 0; i < w * h; i++) { byte v = r[i * 4 + canal] = mapa[i * 4 + canal]; abajo[i] = v; arriba[i] = (byte)(255 - v); }
                int g = canal == 0 ? CuestaR : CuestaB, d = canal == 0 ? 6 : 4;
                Tiende(abajo, w, h, g, d); Tiende(arriba, w, h, g, d);
                for (int i = 0; i < w * h; i++) r[i * 4 + canal + 1] = (byte)((abajo[i] + 255 - arriba[i] + 1) >> 1);   // (en medio de las dos envolventes)
            }
            return r;
        }
        // la mayor imagen que no pasa de b y no sube mas de g por punto (d en diagonal); el mapa se repite, asi que da la vuelta en las orillas
        private static void Tiende(byte[] b, int w, int h, int g, int d)
        {
            for (bool cambio = true; cambio;)
            {
                cambio = false;
                for (int y = 0; y < h; y++)
                {
                    int f = y * w, n = (y == 0 ? h - 1 : y - 1) * w;
                    for (int x = 0; x < w; x++)
                    {
                        int l = x == 0 ? w - 1 : x - 1, e = x == w - 1 ? 0 : x + 1;
                        int m = Math.Min(Math.Min(b[f + l], b[n + x]) + g, Math.Min(b[n + l], b[n + e]) + d);
                        if (m < b[f + x]) { b[f + x] = (byte)m; cambio = true; }
                    }
                }
                for (int y = h - 1; y >= 0; y--)
                {
                    int f = y * w, s = (y == h - 1 ? 0 : y + 1) * w;
                    for (int x = w - 1; x >= 0; x--)
                    {
                        int l = x == 0 ? w - 1 : x - 1, e = x == w - 1 ? 0 : x + 1;
                        int m = Math.Min(Math.Min(b[f + e], b[s + x]) + g, Math.Min(b[s + l], b[s + e]) + d);
                        if (m < b[f + x]) { b[f + x] = (byte)m; cambio = true; }
                    }
                }
            }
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
            }
            d.Estrellas = a; d.Catalogo = cat; d.Todas = n;
        }
    }
}
