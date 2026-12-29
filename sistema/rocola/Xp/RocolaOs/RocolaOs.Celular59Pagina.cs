// ROCOLA OS (la 59, decision del dueno del 21-12-2026): LA PAGINA del celular nuevo y su icono. La pagina es RocolaOs/Recursos/celular59.html
// (un solo archivo, sin bibliotecas ni nada de fuera), embebida; se lee una vez. Lo unico que cambia en cada entrega son las tres banderas de las
// funciones del dueno (la semana, revisar, esconder). Al final del archivo, entre «<!--ENLAZA» y «ENLAZA-->», va la de enlazar un telefono.
// «<!--firma-->» es el sitio donde la pagina segura (/s/) mete su codigo de la firma.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsC59Pagina
    {
        private const string Banderas = "/*BANDERAS*/{sem:1,rev:1,esc:1,rep:1};", Corte = "\n<!--ENLAZA\n";
        internal const string Reproductor = "celular_reproductor";   // (25-12-2026) el reproductor grande del celular; con 0, la barra de abajo lleva a Inicio y la letra se abre sola, como en la 62
        private static string principal, enlaza, cabeza;
        private static readonly object candado = new object();

        private static void Lee()
        {
            lock (candado)
            {
                if (principal != null) return;
                string t = "";
                using (Stream s = typeof(RocolaOsC59Pagina).Assembly.GetManifestResourceStream("celular59.html"))
                    if (s != null) using (StreamReader r = new StreamReader(s, Encoding.UTF8)) t = r.ReadToEnd();
                t = t.Replace("\r\n", "\n");
                int i = t.IndexOf(Corte, StringComparison.Ordinal);
                if (i < 0) { principal = t; return; }
                string e = t.Substring(i + Corte.Length);
                int f = e.LastIndexOf("ENLAZA-->", StringComparison.Ordinal);
                int c = t.IndexOf("</head>", StringComparison.Ordinal);
                if (f > 0 && c > 0) { enlaza = e.Substring(0, f); cabeza = t.Substring(0, c); }
                principal = t.Substring(0, i) + "\n";
            }
        }

        // la pagina de todos los dias (null si el archivo no esta: entonces sale la de antes)
        internal static string Principal()
        {
            Lee();
            if (principal.Length == 0) return null;
            return principal.Replace(Banderas, "{sem:" + (RocolaOsDueno.Semana ? "1" : "0") + ",rev:" + (RocolaOsDueno.RevisaTel ? "1" : "0") + ",esc:" + (RocolaOsDueno.EsconderTel ? "1" : "0") + ",rep:" + (RocolaOs.Encendida(Reproductor) ? "1" : "0") + "};");
        }

        // la de enlazar (la del QR). jsProvisional: la llave provisional ya entre comillas y limpia
        internal static string Enlaza(string jsProvisional)
        {
            Lee();
            if (enlaza == null) return null;
            return cabeza + "</head><body><div id=\"tel\"><div id=\"cielo\"></div><div id=\"v\" style=\"padding-bottom:28px\">" + enlaza.Replace("/*PROVISIONAL*/\"\"", jsProvisional) + "</div></div></body></html>";
        }

        // ---------------------------------------------------------------- el icono: morado y azul, un disco con su etiqueta y un destello
        private static readonly Dictionary<int, byte[]> iconos = new Dictionary<int, byte[]>();
        internal static byte[] Icono(int lado)
        {
            lock (iconos)
            {
                byte[] r;
                if (iconos.TryGetValue(lado, out r)) return r;
                try
                {
                    using (SKBitmap bm = new SKBitmap(lado, lado))
                    using (SKCanvas c = new SKCanvas(bm))
                    {
                        float u = lado / 104f;
                        using (SKPaint p = new SKPaint { IsAntialias = true })
                        {
                            using (SKShader degradado = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(lado, lado), new[] { new SKColor(0x5a, 0x3d, 0xf0), new SKColor(0x0c, 0x14, 0x40) }, null, SKShaderTileMode.Clamp)) p.Shader = degradado;   // (la 67) sujeto hasta que el pincel lo toma: RocolaOs.DiscoDoradoCubierta.cs
                            c.DrawRect(new SKRect(0, 0, lado, lado), p);
                            p.Shader = null;
                            p.Color = new SKColor(0x07, 0x08, 0x18); c.DrawCircle(52 * u, 57 * u, 35 * u, p);
                            p.Style = SKPaintStyle.Stroke; p.StrokeWidth = 1.2f * u; p.Color = new SKColor(0x27, 0x2b, 0x55);
                            c.DrawCircle(52 * u, 57 * u, 30 * u, p); c.DrawCircle(52 * u, 57 * u, 25 * u, p); c.DrawCircle(52 * u, 57 * u, 20 * u, p);
                            p.Style = SKPaintStyle.Fill; p.Color = new SKColor(0xff, 0xe7, 0xa8); c.DrawCircle(52 * u, 57 * u, 13 * u, p);
                            p.Color = new SKColor(0x4a, 0x3b, 0xd8); c.DrawCircle(57 * u, 53 * u, 11 * u, p);
                            p.Color = SKColors.White;
                            using (SKPath d = SKPath.ParseSvgPathData("M82 12l3 8 8 3-8 3-3 8-3-8-8-3 8-3z"))
                            {
                                c.Save(); c.Scale(u, u); c.DrawPath(d, p); c.Restore();
                            }
                        }
                        using (SKImage im = SKImage.FromBitmap(bm))
                        using (SKData d = im.Encode(SKEncodedImageFormat.Png, 100)) r = d.ToArray();
                    }
                }
                catch { r = new byte[0]; }
                iconos[lado] = r;
                return r;
            }
        }

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Apunta()
        {
            RocolaOsC59.Pagina = Principal;
            RocolaOsC59.Icono = Icono;
        }
    }
}
