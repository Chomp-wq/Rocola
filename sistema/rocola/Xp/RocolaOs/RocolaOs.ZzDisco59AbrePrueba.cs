// rocola-xp --prueba-disco-abre: abrir un disco con menos trabajo (RocolaOs.Disco59Abre.cs) da LO MISMO. 1) el titulo con su sombra, contra como se hacia, punto
// por punto, con muchos titulos y medidas, reusando los mapas; 2) las texturas subidas justas contra las enteras: lo que el filtro puede mirar (la imagen y un
// punto mas) es igual, tambien en una reusada con basura y en un trozo que llega a la orilla; y 3) cuanto se ahorra.
#if ROCOLA_GPU
using System;
using System.Diagnostics;
using Rocola.Nativo;
using Rocola.Pantalla;
using SkiaSharp;

namespace Rocola
{
    internal static unsafe class RocolaOsDiscoAbrePrueba
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-disco-abre", Prueba); }
        private static int buenas, malas;
        private static void Ve(bool ok, string que) { if (ok) buenas++; else malas++; Console.WriteLine((ok ? "  bien  " : "  MAL   ") + que); }
        private static bool Iguales(SKBitmap a, SKBitmap b, out int distintos)
        {
            distintos = 0; if (a.Width != b.Width || a.Height != b.Height) return false;
            for (int y = 0; y < a.Height; y++)
            {
                uint* p = (uint*)((byte*)a.GetPixels() + (long)y * a.RowBytes), q = (uint*)((byte*)b.GetPixels() + (long)y * b.RowBytes);
                for (int x = 0; x < a.Width; x++) if (p[x] != q[x]) distintos++;
            }
            return distintos == 0;
        }
        private static float Escribe(SKBitmap b, Random az, bool letra)
        {
            const string abc = "abcdefghijklmnñopqrstuvwxyzÁÉJQgpy ·&()1234567890"; float y = 12; int n = 1 + az.Next(5);
            using SKCanvas g = new SKCanvas(b);
            for (int i = 0; i < n; i++)
            {
                float px = 14 + az.Next(24); if (y + px * 1.14f > b.Height - 6) break;
                using SKPaint p = new SKPaint { IsAntialias = true, Color = new SKColor((byte)az.Next(256), (byte)az.Next(256), (byte)az.Next(256)) };
                if (letra)
                {
                    char[] t = new char[4 + az.Next(40)]; for (int k = 0; k < t.Length; k++) t[k] = abc[az.Next(abc.Length)];
                    using Letra f = Letra.EnPixeles("Tahoma", px, true);
                    FormatoTexto una = new FormatoTexto(); una.Banderas = BanderasTexto.SinPartir; una.Corte = CorteTexto.PuntosPorLetra;
                    TextoGdiPlus.Escribe(g, new string(t), f, AjusteLetra.SuaveAjustada, p, new System.Drawing.RectangleF(12, y, b.Width - 24, f.AltoRenglon + 4f), una, false, false);
                }
                else for (int k = 0; k < 20; k++) { p.Style = az.Next(2) == 0 ? SKPaintStyle.Fill : SKPaintStyle.Stroke; p.StrokeWidth = 1 + az.Next(4); g.DrawCircle(az.Next(b.Width), y + (float)az.NextDouble() * px, 1 + az.Next(6), p); }
                y += px * 1.3f;
            }
            return y;
        }
        private static int Prueba(string[] a)
        {
            buenas = malas = 0; Random az = new Random(24);
            int malos = 0, casos = 0, peor = 0; SKBitmap usado = null; double antes = 0, ahora = 0;
            foreach (int[] m in new[] { new[] { 700, 200 }, new[] { 486, 156 }, new[] { 674, 200 }, new[] { 224, 156 }, new[] { 900, 280 } })
                for (int i = 0; i < 24; i++)
                {
                    SKBitmap l = RocolaOsTituloSombra.Letras(m[0], m[1]);
                    float pie = Escribe(l, az, i % 3 != 2);
                    long t0 = Stopwatch.GetTimestamp(); SKBitmap v = RocolaOsTituloSombra.Antes(l);
                    long t1 = Stopwatch.GetTimestamp(); usado = RocolaOsTituloSombra.Pinta(l, usado, (int)Math.Ceiling(pie) + 16);
                    long t2 = Stopwatch.GetTimestamp();
                    if (i > 3) { antes += Stopwatch.GetElapsedTime(t0, t1).TotalMilliseconds; ahora += Stopwatch.GetElapsedTime(t1, t2).TotalMilliseconds; }
                    int d; casos++; if (!Iguales(v, usado, out d)) { malos++; peor = Math.Max(peor, d); }
                    v.Dispose();
                }
            Ve(malos == 0, casos + " titulos con su sombra, iguales punto por punto a como se hacian (" + malos + " distintos, el peor con " + peor + " puntos)");
            Console.WriteLine("        la sombra: " + (antes / 100).ToString("0.00") + " ms antes, " + (ahora / 100).ToString("0.00") + " ahora");

            object contexto = new FueraDePantalla(1280, 1024); GC.KeepAlive(contexto);
            DispositivoTarjeta dev = new DispositivoTarjeta(IntPtr.Zero, 1280, 1024);
            if (!dev.Ok) { Ve(false, "la tarjeta fuera de pantalla"); return 1; }
            foreach (int[] m in new[] { new[] { 1280, 930 }, new[] { 592, 802 }, new[] { 1024, 700 }, new[] { 640, 480 }, new[] { 1025, 513 }, new[] { 1023, 1023 }, new[] { 1024, 600 }, new[] { 200, 200 }, new[] { 1000, 40 }, new[] { 1280, 104 } })
            {
                int w = m[0], h = m[1]; SKBitmap b = Mapas.Nuevo(w, h);
                uint* q = (uint*)b.GetPixels(); for (int i = 0; i < w * h; i++) q[i] = 0xFF000000u | (uint)az.Next(1 << 24);
                float u1, v1, u2, v2; int tw, th;
                RocolaOsSubeJusto.Va = false; IntPtr t = dev.CreateTexturePow2(b, out u1, out v1); byte[] entera = Lee(t, out tw, out th);
                // con basura debajo: la textura llena de otra cosa y encima la subida justa
                SKBitmap basura = Mapas.Nuevo(tw, th); basura.Erase(new SKColor(255, 0, 255)); float x1, x2; dev.UpdateTexturePow2(t, basura, out x1, out x2);
                RocolaOsSubeJusto.Va = true; bool ok = dev.UpdateTexturePow2(t, b, out u2, out v2); byte[] justa = Lee(t, out tw, out th);
                int dif = Difiere(entera, justa, tw, Math.Min(tw, w + 1), Math.Min(th, h + 1)), sobra = Difiere(entera, justa, tw, tw, th);
                // y un trozo que llega a las dos orillas
                System.Drawing.Rectangle z = new System.Drawing.Rectangle(w / 2, h / 2, w - w / 2, h - h / 2);
                for (int y = z.Top; y < h; y++) for (int x = z.Left; x < w; x++) q[y * w + x] = 0xFF000000u | (uint)az.Next(1 << 24);
                dev.UpdateTexturePow2(t, basura, out x1, out x2); ok &= dev.UpdateTexturePow2(t, b, out u2, out v2); byte[] total = Lee(t, out tw, out th);
                RocolaOsSubeJusto.Va = false; ok &= dev.UpdateTexturePow2(t, b, out u2, out v2); byte[] total0 = Lee(t, out tw, out th);
                RocolaOsSubeJusto.Va = true; ok &= dev.UpdateTexturePow2(t, basura, out x1, out x2) && dev.UpdateTexturePow2(t, b, out u2, out v2) && dev.UpdateTextureRegion(t, b, z); byte[] trozo = Lee(t, out tw, out th);
                int dif2 = Difiere(total0, trozo, tw, Math.Min(tw, w + 1), Math.Min(th, h + 1)) + Difiere(total0, total, tw, Math.Min(tw, w + 1), Math.Min(th, h + 1));
                bool grande = RocolaOsSubeJusto.Vale(w, h, tw, th);
                Ve(ok && dif == 0 && dif2 == 0 && u1 == u2 && v1 == v2 && (grande ? sobra > 0 : sobra == 0), w + "x" + h + " en " + tw + "x" + th + ": lo que se puede mirar es igual (" + dif + " y " + dif2 + " distintos)" + (grande ? ", y lo de fuera ya no se sube (" + sobra + " puntos)" : ", y se sube entera como siempre"));
                double[] ms = new double[2];
                for (int va = 0; va < 2; va++) { RocolaOsSubeJusto.Va = va == 1; long t0 = Stopwatch.GetTimestamp(); for (int i = 0; i < 20; i++) dev.UpdateTexturePow2(t, b, out u2, out v2); ms[va] = Stopwatch.GetElapsedTime(t0).TotalMilliseconds / 20; }
                RocolaOsSubeJusto.Va = true;
                if (grande) Console.WriteLine("        subirla: " + ms[0].ToString("0.00") + " ms entera, " + ms[1].ToString("0.00") + " justa");
                Tarjeta.Suelta(t); b.Dispose(); basura.Dispose();
            }
            Console.WriteLine(malas == 0 ? "TODO BIEN (" + buenas + ")" : malas + " MAL de " + (buenas + malas));
            return malas == 0 ? 0 : 1;
        }
        private static int Difiere(byte[] a, byte[] b, int tw, int w, int h)
        { int n = 0; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int i = (y * tw + x) * 4; if (a[i] != b[i] || a[i + 1] != b[i + 1] || a[i + 2] != b[i + 2] || a[i + 3] != b[i + 3]) n++; } return n; }
        private static byte[] Lee(IntPtr t, out int tw, out int th)
        {
            TexturasGl.Medida((uint)t, out tw, out th); byte[] p = new byte[tw * th * 4]; uint fb; int antes = 0;
            GL.GetIntegerv(0x8CA6, &antes); GL.GenFramebuffers(1, &fb); GL.BindFramebuffer(GL.FRAMEBUFFER, fb);
            GL.FramebufferTexture2D(GL.FRAMEBUFFER, GL.COLOR_ATTACHMENT0, GL.TEXTURE_2D, (uint)t, 0);
            fixed (byte* q = p) GL.ReadPixels(0, 0, tw, th, GL.RGBA, GL.UNSIGNED_BYTE, q);
            GL.BindFramebuffer(GL.FRAMEBUFFER, (uint)antes); GlMas.DeleteFramebuffers(1, &fb);
            return p;
        }
    }
}
#endif
