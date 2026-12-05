// LA ORDEN `rocola-xp --prueba-texto-memoria`: la memoria nueva que gasta cada texto que se dibuja o se mide (Nativo/TextoGdiPlus.cs). Es lo que se repite decenas de veces
// al rehacer la imagen de la interfaz (la barra de letras, el encabezado...): lo que sobra aqui lo recoge el recolector de basura en pleno hojeo. Cuenta los bytes del hilo
// (GC.GetAllocatedBytesForCurrentThread) por llamada, ya caliente, y comprueba que lo dibujado queda igual (mismo mapa de bits) con el camino de siempre.
using System;
using System.Drawing;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Runtime.CompilerServices;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsTextoMemoriaPrueba
    {
        private static int bien, mal;
        private static void Es(bool ok, string que, string dato = "") { if (ok) bien++; else mal++; Console.WriteLine((ok ? "BIEN " : "MAL  ") + que + (dato.Length > 0 ? "  (" + dato + ")" : "")); }

        internal static int Corre(string[] a)
        {
            bien = mal = 0;
            const int N = 2000;
            using (SKBitmap bm = new SKBitmap(new SKImageInfo(300, 60, SKColorType.Bgra8888, SKAlphaType.Premul)))
            using (SKCanvas c = new SKCanvas(bm))
            using (SKPaint p = new SKPaint { Color = SKColors.White })
            using (Letra f = Letra.EnPuntos(Letras.SinRemates, 9.5f, true))
            {
                FormatoTexto cen = new FormatoTexto { Horizontal = Alinea.Centro, Vertical = Alinea.Centro, Banderas = BanderasTexto.SinPartir };
                string[] textos = { "A", "Pagina 3 de 20", "pagina 12", "LO MAS SONADO" };
                AjusteLetra aj = AjusteLetra.ClearTypeAjustada;
                foreach (string s in textos)
                {
                    for (int i = 0; i < 200; i++) { TextoGdiPlus.Escribe(c, s, f, aj, p, new RectangleF(0, 0, 40, 30), cen); TextoGdiPlus.Mide(s, f, aj, new SizeF(0, 0), null); }
                    long b0 = GC.GetAllocatedBytesForCurrentThread();
                    for (int i = 0; i < N; i++) TextoGdiPlus.Escribe(c, s, f, aj, p, new RectangleF(0, 0, 40, 30), cen);
                    long b1 = GC.GetAllocatedBytesForCurrentThread();
                    for (int i = 0; i < N; i++) TextoGdiPlus.Escribe(c, s, f, aj, p, new RectangleF(10, 10, 0, 0), null);
                    long b2 = GC.GetAllocatedBytesForCurrentThread();
                    for (int i = 0; i < N; i++) TextoGdiPlus.Mide(s, f, aj, new SizeF(0, 0), null);
                    long b3 = GC.GetAllocatedBytesForCurrentThread();
                    Console.WriteLine("     «" + s + "»: Escribe en caja " + ((b1 - b0) / N) + " B, Escribe desde un punto " + ((b2 - b1) / N) + " B, Mide " + ((b3 - b2) / N) + " B por llamada");
                    PorLlamada(s, (b1 - b0) / N, (b2 - b1) / N, (b3 - b2) / N);
                }
            }
            // la misma cuenta que antes de reusar los arreglos: lo medido y lo dibujado de una rejilla de textos, letras, formatos y cajas, hecho una sola huella
            string huella = Huella(out int casos);
            Console.WriteLine("     HUELLATEXTO " + casos + " casos sha256=" + huella);
            string esperada = a != null && a.Length > 0 && a[0].Length == 64 ? a[0] : (Environment.GetEnvironmentVariable("ROCOLA_HUELLA_TEXTO") ?? "");
            if (esperada.Length == 64) Es(huella == esperada, "lo medido y lo dibujado de " + casos + " casos igual que con el programa de antes (sha256)", huella);
            Console.WriteLine((mal == 0 ? "TODO BIEN" : "HAY FALLOS") + ": " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
        // LA REJILLA: lo que mide Mide (ancho, alto, letras, renglones) y lo que dibuja Escribe (todos los puntos del mapa de bits), con cada combinacion
        private static string Huella(out int casos)
        {
            casos = 0;
            string[] textos = { "A", "Pagina 3 de 20", "pagina 12 ", "LO MAS SONADO esta noche en la rocola", "una linea\ncon salto\r\ny otro mas", "  espacios  al borde  ", "", "Angel Ñandú señor", "𝄞 clave de sol 𝄞", "supercalifragilisticoespialidosoynounapalabramasdelargaquecabe", "guion-medio y–raya—larga", "ex\ttab" };
            float[] puntos = { 9.5f, 14f };
            BanderasTexto[] banderas = { BanderasTexto.Ninguna, BanderasTexto.SinPartir, BanderasTexto.SinPartir | BanderasTexto.ContarEspacios, BanderasTexto.SoloEnteros, BanderasTexto.CajaNegra | BanderasTexto.SoloEnteros | BanderasTexto.SinRecortar };
            CorteTexto[] cortes = { CorteTexto.Nada, CorteTexto.PorLetra, CorteTexto.PorPalabra, CorteTexto.PuntosPorLetra, CorteTexto.PuntosPorPalabra };
            RectangleF[] cajas = { new RectangleF(5, 6, 0, 0), new RectangleF(3, 4, 60, 18), new RectangleF(3, 4, 150, 40), new RectangleF(2, 2, 210, 90), new RectangleF(2, 2, -5, 20), new RectangleF(1, 1, 9, 9) };
            AjusteLetra[] ajustes = { AjusteLetra.ClearTypeAjustada, AjusteLetra.Suave };
            using (IncrementalHash h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            using (SKBitmap bm = new SKBitmap(new SKImageInfo(220, 100, SKColorType.Bgra8888, SKAlphaType.Premul)))
            using (SKCanvas c = new SKCanvas(bm))
            using (SKPaint p = new SKPaint { Color = new SKColor(230, 240, 255) })
            {
                foreach (float pt in puntos)
                    using (Letra f = Letra.EnPuntos(Letras.SinRemates, pt, true))
                        foreach (string t in textos)
                            foreach (AjusteLetra aj in ajustes)
                                foreach (BanderasTexto b in banderas)
                                    foreach (CorteTexto ct in cortes)
                                    {
                                        FormatoTexto sf = new FormatoTexto { Banderas = b, Corte = ct, Horizontal = (Alinea)(casos % 3), Vertical = (Alinea)((casos / 3) % 3), SinMargen = (casos % 7) == 0 };
                                        foreach (RectangleF r in cajas)
                                        {
                                            casos++;
                                            int letras, lineas; SizeF m = TextoGdiPlus.Mide(t, f, aj, new SizeF(r.Width, r.Height), sf, out letras, out lineas);
                                            h.AppendData(Encoding.ASCII.GetBytes(m.Width.ToString("R", CultureInfo.InvariantCulture) + "," + m.Height.ToString("R", CultureInfo.InvariantCulture) + "," + letras + "," + lineas + ";"));
                                            c.Clear(SKColors.Black);
                                            TextoGdiPlus.Escribe(c, t, f, aj, p, r, sf);
                                            h.AppendData(bm.GetPixelSpan());
                                        }
                                    }
                return Convert.ToHexString(h.GetHashAndReset()).ToLowerInvariant();
            }
        }
        // el tope de lo que puede gastar un texto de un renglon (en bytes por llamada; antes de la mejora salian cientos)
        internal static long Tope = 160;
        private static void PorLlamada(string s, long caja, long punto, long mide)
        {
            Es(caja <= Tope && punto <= Tope && mide <= Tope, "«" + s + "»: cada llamada gasta como mucho " + Tope + " B", caja + " " + punto + " " + mide);
        }
    }

    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraPruebaTextoMemoria() { RocolaOsOrdenes.Si("--prueba-texto-memoria", RocolaOsTextoMemoriaPrueba.Corre); }
    }
}
