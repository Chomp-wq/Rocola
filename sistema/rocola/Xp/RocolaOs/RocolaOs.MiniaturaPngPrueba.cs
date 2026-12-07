// `rocola-xp --prueba-miniatura-png` (la 53, encargo I, L1): ¿LO QUE SE PINTA DE UNA PORTADA CHICA ES IGUAL con y sin su miniatura PNG?
// Una portada JPEG de 250/300 px (las de Spotify y las del catalogo) se decodifica, se lleva a 256x256 y se guarda como PNG; las veces siguientes se lee ese PNG.
// Aqui se arma la portada de las dos formas con el MISMO codigo de XP (DecodeCoverCore): la primera vez (con su guardado) y la segunda (leyendo el PNG), y se
// comparan byte a byte, y tambien contra la que sale sin miniatura (cacheFile null). Si salen iguales, no guardar la miniatura de esas portadas no cambia lo que se pinta.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using SkiaSharp;

namespace Rocola
{
    public partial class Form1
    {
        internal static int RocolaOsPruebaMiniaturaPng(string dir, out int bien, out int mal)
        {
            bien = 0; mal = 0;
            Random r = new Random(53);
            // (la 55, P2, PARED2) la copia de la miniatura de la cache (RocolaOsCopiaMiniatura, sin arreglo por portada) da los mismos puntos que la de XP (CopiaMiniaturaGpu), con y sin alfa
            for (int k = 0; k < 4; k++)
            {
                int w2 = k == 3 ? 100 : 256, h2 = k == 3 ? 37 : 256;
                using (SKBitmap o = new SKBitmap(new SKImageInfo(w2, h2, SKColorType.Bgra8888, SKAlphaType.Premul)))
                {
                    for (int y = 0; y < h2; y++) for (int x = 0; x < w2; x++) { byte a = k == 0 ? (byte)255 : (byte)r.Next(256); byte v = (byte)r.Next(a + 1); o.SetPixel(x, y, new SKColor(v, (byte)r.Next(a + 1), (byte)r.Next(a + 1), a)); }
                    SKBitmap c1 = RocolaOsCopiaMiniatura(o), c2 = CopiaMiniaturaGpu(o); int d0 = 0;
                    bool ok = Igual(c1, c2, ref d0) && Igual(c1, o, ref d0);
                    Console.WriteLine((ok ? "BIEN  " : "MAL   ") + "la copia de la miniatura de la cache = la de XP (" + w2 + "x" + h2 + (k == 0 ? ", opaca" : ", con alfa") + ")");
                    if (ok) bien++; else mal++;
                    c1.Dispose(); c2.Dispose();
                }
            }
            using (SKBitmap o = new SKBitmap(new SKImageInfo(256, 256, SKColorType.Bgra8888, SKAlphaType.Premul)))
            {
                o.Erase(new SKColor(10, 200, 30, 255));
                for (int pasada = 0; pasada < 2; pasada++)
                {
                    long a0 = GC.GetAllocatedBytesForCurrentThread(); var sw = System.Diagnostics.Stopwatch.StartNew();
                    for (int k = 0; k < 1000; k++) using (SKBitmap c = CopiaMiniaturaGpu(o)) { }
                    double msXp = sw.Elapsed.TotalMilliseconds; long bXp = GC.GetAllocatedBytesForCurrentThread() - a0;
                    a0 = GC.GetAllocatedBytesForCurrentThread(); sw.Restart();
                    for (int k = 0; k < 1000; k++) using (SKBitmap c = RocolaOsCopiaMiniatura(o)) { }
                    double msNuevo = sw.Elapsed.TotalMilliseconds; long bNuevo = GC.GetAllocatedBytesForCurrentThread() - a0;
                    if (pasada == 1) Console.WriteLine("      copiar una miniatura de la cache (256x256): la de XP " + (msXp / 1000).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " ms y " + (bXp / 1000) + " bytes de basura; la nueva " + (msNuevo / 1000).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " ms y " + (bNuevo / 1000) + " bytes");
                }
            }
            int[] lados = { 250, 300, 300, 250 };
            int caso = 0, pixelesDistintos = 0;
            for (int variante = 0; variante < 12; variante++)
            {
                int w = lados[variante % lados.Length], h = variante == 11 ? 240 : w;
                using (SKBitmap b = new SKBitmap(w, h, SKColorType.Bgra8888, SKAlphaType.Premul))
                {
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < w; x++)
                        {
                            byte R, G, B;
                            switch (variante % 6)
                            {
                                case 0: R = (byte)(x * 255 / w); G = (byte)(y * 255 / h); B = (byte)((x + y) & 255); break;
                                case 1: R = G = B = (byte)r.Next(256); break;
                                case 2: R = G = B = (byte)(((x / 8 + y / 8) & 1) * 255); break;
                                case 3: R = 255; G = 255; B = 255; if (x > 20 && x < w - 20 && y > 20 && y < h - 20) { R = 200; G = 10; B = 40; } break;
                                case 4: R = (byte)(r.Next(3) * 127); G = (byte)(r.Next(3) * 127); B = (byte)(r.Next(3) * 127); break;
                                default: R = 0; G = 0; B = 0; if (((x - w / 2) * (x - w / 2) + (y - h / 2) * (y - h / 2)) < w * w / 9) { R = 255; G = 180; B = 0; } break;
                            }
                            b.SetPixel(x, y, new SKColor(R, G, B, 255));
                        }
                    string jpg = Path.Combine(dir, "portada" + variante.ToString() + ".jpg");
                    using (SKData d = SKImage.FromBitmap(b).Encode(SKEncodedImageFormat.Jpeg, 85)) File.WriteAllBytes(jpg, d.ToArray());
                    string ident = Path.Combine(dir, "mini" + variante.ToString() + "_256_v2.png");
                    SKBitmap pendiente, pendiente2, pendiente3;
                    SKBitmap primera = DecodeCoverCore(jpg, ident, true, false, out pendiente);   // la primera vez: se publica esta y se guarda la copia
                    if (pendiente != null) { SaveThumb(pendiente, ident); pendiente.Dispose(); }
                    SKBitmap segunda = DecodeCoverCore(jpg, ident, true, false, out pendiente2);   // las siguientes: leyendo el PNG
                    SKBitmap sin = DecodeCoverCore(jpg, null, true, false, out pendiente3);        // sin miniatura: siempre desde la portada
                    caso++;
                    bool a = Igual(primera, segunda, ref pixelesDistintos), c = Igual(primera, sin, ref pixelesDistintos);
                    bool existe = File.Exists(ident);
                    Console.WriteLine((a && c ? "BIEN  " : "MAL   ") + "portada " + variante + " (" + w + "x" + h + "): la 1.a = la leida del PNG: " + a + "; la 1.a = la hecha sin miniatura: " + c + "; PNG guardado: " + existe + " (" + (existe ? new FileInfo(ident).Length : 0) + " bytes contra " + new FileInfo(jpg).Length + " del JPEG)");
                    if (a && c) bien++; else mal++;
                    if (primera != null) primera.Dispose(); if (segunda != null) segunda.Dispose(); if (sin != null) sin.Dispose();
                    if (pendiente2 != null) pendiente2.Dispose(); if (pendiente3 != null) pendiente3.Dispose();
                }
            }
            Console.WriteLine("pixeles distintos en total: " + pixelesDistintos);
            return pixelesDistintos;
        }
        private static bool Igual(SKBitmap x, SKBitmap y, ref int distintos)
        {
            if (x == null || y == null) return x == y;
            if (x.Width != y.Width || x.Height != y.Height) return false;
            bool igual = true;
            // (los bytes crudos, premultiplicados: GetPixel los desmultiplica y taparia una diferencia de 1)
            ReadOnlySpan<byte> px = x.GetPixelSpan(), py = y.GetPixelSpan();
            for (int j = 0; j < x.Height; j++)
                for (int i = 0; i < x.Width * 4; i++)
                    if (px[j * x.RowBytes + i] != py[j * y.RowBytes + i]) { igual = false; distintos++; }
            return igual;
        }
    }

    internal static class RocolaOsMiniaturaPngPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-miniatura-png", Corre); RocolaOsOrdenes.Si("--prueba-portada-imagen", CorreImagen); }
        private static int bien2, mal2;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien2++; else mal2++; }
        // (L2) lo que se baja y no es una imagen no se guarda; lo que si lo es, si. Un servidor de mentira en 127.0.0.1 contesta 200 con HTML, vacio, cortado y un JPEG.
        private static int CorreImagen(string[] a)
        {
            string dir = Path.Combine(Path.GetTempPath(), "rocola-portada-imagen-" + Environment.ProcessId);
            Directory.CreateDirectory(dir);
            System.Net.HttpListener l = new System.Net.HttpListener();
            int puerto = 18000 + Environment.ProcessId % 1000;
            try
            {
                Environment.SetEnvironmentVariable("ROCOLA_SPOTIFY_API", "http://127.0.0.1:" + puerto + "/v1");
                l.Prefixes.Add("http://127.0.0.1:" + puerto + "/"); l.Start();
                byte[] jpg; using (SKBitmap b = new SKBitmap(64, 64)) { b.Erase(new SKColor(200, 30, 30)); using (SKData d = SKImage.FromBitmap(b).Encode(SKEncodedImageFormat.Jpeg, 80)) jpg = d.ToArray(); }
                System.Threading.Tasks.Task.Run(delegate
                {
                    while (l.IsListening)
                    {
                        System.Net.HttpListenerContext c;
                        try { c = l.GetContext(); } catch { return; }
                        byte[] cuerpo = System.Text.Encoding.ASCII.GetBytes("<html>error del proxy</html>");
                        string r = c.Request.Url.AbsolutePath;
                        if (r.EndsWith("/bien.jpg")) cuerpo = jpg; else if (r.EndsWith("/vacia.jpg")) cuerpo = new byte[0]; else if (r.EndsWith("/corta.jpg")) cuerpo = new byte[] { 0xFF, 0xD8 };
                        c.Response.StatusCode = 200; c.Response.ContentLength64 = cuerpo.Length;
                        c.Response.OutputStream.Write(cuerpo, 0, cuerpo.Length); c.Response.Close();
                    }
                });
                Si("EsImagen: JPEG, PNG y WebP si; HTML, vacio y cortado no",
                    RocolaOsPortadaBytes.EsImagen(jpg, jpg.Length) && RocolaOsPortadaBytes.EsImagen(new byte[] { 0x89, 0x50, 0x4E, 0x47, 1, 2 }, 6)
                    && RocolaOsPortadaBytes.EsImagen(System.Text.Encoding.ASCII.GetBytes("RIFF....WEBPVP8 "), 16)
                    && !RocolaOsPortadaBytes.EsImagen(System.Text.Encoding.ASCII.GetBytes("<html>"), 6) && !RocolaOsPortadaBytes.EsImagen(new byte[0], 0) && !RocolaOsPortadaBytes.EsImagen(new byte[] { 0xFF, 0xD8 }, 2));
                string carpeta = Path.Combine(dir, "portadas") + "/";
                string[] nombres = { "html", "vacia", "corta", "bien" };
                // (sin los hilos de las portadas: la orden corre dentro del arranque y un hilo que toque RocolaOs esperaria a que acabe)
                foreach (string n in nombres)
                    RocolaOsSpotifyCatalogoPortadas.Baja(new RocolaOsSpotifyCatalogoPortadas.Pedido { Url = "http://127.0.0.1:" + puerto + "/" + n + ".jpg", Ruta = Path.Combine(dir, "portadas", n + ".jpg"), Lote = 1, Orden = 1 });
                Si("Spotify: la imagen buena se guarda", File.Exists(Path.Combine(dir, "portadas", "bien.jpg")));
                Si("Spotify: el HTML, la vacia y la cortada NO se guardan", !File.Exists(Path.Combine(dir, "portadas", "html.jpg")) && !File.Exists(Path.Combine(dir, "portadas", "vacia.jpg")) && !File.Exists(Path.Combine(dir, "portadas", "corta.jpg")));
                string[] sobras = Directory.GetFiles(Path.Combine(dir, "portadas"), "*.t*");
                Si("Spotify: sin archivos de paso colgados", sobras.Length == 0);
                // la cache del catalogo al indexarla: una .jpg con HTML se ve como invalida y una buena no
                string mala = Path.Combine(dir, "mala.jpg"), buena = Path.Combine(dir, "buena.jpg"), corta = Path.Combine(dir, "c.jpg");
                File.WriteAllText(mala, "<html>error</html> y mas texto"); File.WriteAllBytes(buena, jpg); File.WriteAllBytes(corta, new byte[] { 0xFF, 0xD8 });
                Si("Indexa: ArchivoEsImagen distingue la buena de la mala y de la cortada", RocolaOsPortadaBytes.ArchivoEsImagen(buena) && !RocolaOsPortadaBytes.ArchivoEsImagen(mala) && !RocolaOsPortadaBytes.ArchivoEsImagen(corta));
            }
            catch (Exception ex) { Si("sin excepciones (" + ex.GetType().Name + ": " + ex.Message + ")", false); }
            finally { try { l.Stop(); } catch { } try { Directory.Delete(dir, true); } catch { } }
            Console.WriteLine("\nresumen: " + bien2 + " bien y " + mal2 + " mal");
            return mal2 == 0 ? 0 : 1;
        }
        private static int Corre(string[] a)
        {
            string dir = Path.Combine(Path.GetTempPath(), "rocola-mini-png-" + Environment.ProcessId);
            Directory.CreateDirectory(dir);
            try
            {
                int bien, mal;
                Form1.RocolaOsPruebaMiniaturaPng(dir, out bien, out mal);
                Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal");
                return mal == 0 ? 0 : 1;
            }
            catch (Exception ex) { Console.WriteLine("MAL   excepcion " + ex); return 1; }
            finally { try { Directory.Delete(dir, true); } catch { } }
        }
    }
}
