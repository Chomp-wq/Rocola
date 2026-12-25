// (la 59, reposo_59; el dueno, 22-12-2026: «En el modo extendido, el texto de ahora suena hazlo mas grande, para que esa zona no se vea tan vacia»)
// EL TITULO CON LA LETRA MAS GRANDE QUE QUEPA en su columna (uno, dos o tres renglones, sin partir palabras), y debajo el artista y la pastilla
// del genero, tambien mas grandes; todo repartido a lo alto entre «AHORA SUENA» y el reloj. Se cuenta una vez, al hornear el panel (con la cancion).
// «AHORA SUENA», del ancho de la portada, centrado encima de ella (22-12-2026: «bajalo que este mas centrado, y no pegado al techo»).
// Si un nombre larguisimo no cabe ni en tres renglones con letra clara, false: lo de antes (dos renglones chicos o deslizandose).
using System;
using System.Drawing;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsRep59Gr
    {
        [ThreadStatic] internal static RectangleF ArtistaCaja;   // donde quedo el artista (vacia: lo de antes); la lee «Cargando de Spotify...», que se pinta enseguida
        internal const float TituloMax = 58f, TituloMin = 20f, ArtistaMax = 26f, ArtistaMin = 19f, Genero = 17.5f, Renglon = 1.12f;   // por la escala del panel

        // el reparto en n renglones con el renglon mas largo lo mas corto posible. ancho(i, j): lo que mide de la palabra i a la j. Da los cortes.
        internal static float Reparte(int palabras, int n, Func<int, int, float> ancho, int[] corte)
        {
            if (n == 1) { corte[0] = palabras; return ancho(0, palabras - 1); }
            float mejor = float.MaxValue;
            if (n == 2)
            {
                for (int a = 1; a < palabras; a++)
                {
                    float m = Math.Max(ancho(0, a - 1), ancho(a, palabras - 1));
                    if (m < mejor) { mejor = m; corte[0] = a; corte[1] = palabras; }
                }
                return mejor;
            }
            for (int a = 1; a < palabras - 1; a++)
            {
                float uno = ancho(0, a - 1);
                if (uno >= mejor) break;
                for (int b = a + 1; b < palabras; b++)
                {
                    float m = Math.Max(uno, Math.Max(ancho(a, b - 1), ancho(b, palabras - 1)));
                    if (m < mejor) { mejor = m; corte[0] = a; corte[1] = b; corte[2] = palabras; }
                }
            }
            return mejor;
        }
    }

    public partial class Form1
    {
        // g833 (EstadoReposoGpu.cs): el letrero, a media altura entre el filo del panel y lo mas alto a donde llega la portada al girar; false: como XP
        [ThreadStatic] private static float rep59RotuloFin, rep59RotuloY;   // donde empieza la marquita «Puesta por la casa» (0: como XP) y su linea
        private static bool RocolaOsRep59Rotulo(SKCanvas g, AjusteLetra ajuste, Rocola.Nativo.Letra small, SKPaint color, Rectangle cover, int w, int h)
        {
            rep59RotuloFin = 0f;
            if (!RocolaOsVista59.Reposo) return false;
            float px = RocolaOsRep59.LetreroPx(w, h), y = RocolaOsRep59.LetreroY(w, h);
            FormatoTexto una = new FormatoTexto(); una.Horizontal = Alinea.Centro; una.Vertical = Alinea.Centro; una.Banderas = BanderasTexto.SinPartir;
            using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(small.Familia, px, true))
                TextoGdiPlus.Escribe(g, RocolaOsPausaFiesta.Quiere ? RocolaOsPausaLetrero : "AHORA SUENA", f, ajuste, color, new RectangleF(cover.X - 30f, y - px, cover.Width + 60f, px * 2f), una, false, false);
            rep59RotuloFin = cover.Right + 20; rep59RotuloY = y;
            return true;
        }

        // g2360 (EstadoReposoGpu.cs, RenderIdlePanelEn)
        private static bool RocolaOsRep59Grande(SKCanvas g, bool suave, AjusteLetra ajuste, ReposoGrande x, string title, string artist, Rocola.Nativo.Letra big, SKPaint white, SKPaint color, FormatoTexto line, int tx, int tw, int w, int h)
        {
            RocolaOsRep59Gr.ArtistaCaja = RectangleF.Empty;
            if (!RocolaOsVista59.Reposo || x == null || string.IsNullOrWhiteSpace(title) || tw < 120) return false;
            float s = Math.Max(.8f, Math.Min(1.3f, h / 260f));
            string fam = big.Familia, quien = (artist ?? "").Trim(), gen = x.Genero ?? "";
            string[] p = title.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (p.Length == 0 || p.Length > 18) return false;
            FormatoTexto una = new FormatoTexto(); una.Banderas = BanderasTexto.SinPartir;
            // GDI+ deja a la izquierda del texto un sexto de la letra: sin quitarlo, cada renglon empieza en otro sitio. Todos empiezan en 'orilla'
            float orilla = tx + 4f * s;

            // el artista: grande; si no cabe, hasta su minimo (y de ahi se desliza, como siempre)
            float pxA = RocolaOsRep59Gr.ArtistaMax * s, anchoA = 0f, altoA = 0f;
            if (quien.Length > 0)
            {
                using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(fam, pxA, true)) anchoA = TextoGdiPlus.Mide(quien, f, ajuste, SizeF.Empty, una).Width;
                if (anchoA > tw) pxA = Math.Max(RocolaOsRep59Gr.ArtistaMin * s, (float)Math.Floor(pxA * (tw - 2f) / anchoA));
            }
            using (Rocola.Nativo.Letra artista = Rocola.Nativo.Letra.EnPixeles(fam, pxA, true))
            using (Rocola.Nativo.Letra genero = Rocola.Nativo.Letra.EnPixeles(fam, RocolaOsRep59Gr.Genero * s, true))
            {
                if (quien.Length > 0) { anchoA = Math.Min(tw, TextoGdiPlus.Mide(quien, artista, ajuste, SizeF.Empty, una).Width); altoA = artista.AltoRenglon + 2f; }
                float gw = 0f, gh = 0f;
                if (gen.Length > 0) { gh = genero.AltoRenglon + 8f; gw = Math.Min(tw, TextoGdiPlus.Mide(gen, genero, ajuste, SizeF.Empty, null).Width + gh * .9f); }
                bool alLado = gw > 0f && quien.Length > 0 && anchoA + 16f + gw <= tw;
                float aireA = quien.Length > 0 ? 6f * s : 0f, aireG = gw > 0f && !alLado ? 8f * s : 0f;
                float pie = aireA + Math.Max(altoA, alLado ? gh : 0f) + (alLado ? 0f : aireG + gh);
                float arriba = RocolaOsRep59.Arriba(w, h) - 6f * s, abajo = RocolaOsRep59.Abajo(h) - 9f * s, sitio = abajo - arriba - pie;

                // el titulo: con cuantos renglones queda mas grande (a partes casi iguales, menos renglones)
                float px = 0f; int[] corte = null;
                using (Rocola.Nativo.Letra regla = Rocola.Nativo.Letra.EnPixeles(fam, 60f, true))
                {
                    float[,] ya = new float[p.Length, p.Length];
                    Func<int, int, float> ancho = (i, j) => ya[i, j] > 0f ? ya[i, j] : ya[i, j] = TextoGdiPlus.Mide(string.Join(" ", p, i, j - i + 1), regla, ajuste, SizeF.Empty, una).Width;
                    for (int n = 1; n <= Math.Min(3, p.Length); n++)
                    {
                        int[] c = new int[n];
                        float m = RocolaOsRep59Gr.Reparte(p.Length, n, ancho, c);
                        float cabe = (float)Math.Floor(Math.Min(RocolaOsRep59Gr.TituloMax * s, Math.Min(60f * (tw - 2f) / m, sitio / (n * RocolaOsRep59Gr.Renglon))));
                        if (cabe > px * 1.08f) { px = cabe; corte = c; }
                    }
                }
                if (corte == null || px < RocolaOsRep59Gr.TituloMin * s) return false;

                float renglon = px * RocolaOsRep59Gr.Renglon, alto = renglon * corte.Length + pie, y = arriba + Math.Max(0f, (abajo - arriba - alto) * .5f);
                x.TituloFuera = false; x.TituloCaja = new RectangleF(tx, y, tw, renglon * corte.Length);
                using (Rocola.Nativo.Letra titulo = Rocola.Nativo.Letra.EnPixeles(fam, px, true))
                    for (int i = 0, de = 0; i < corte.Length; de = corte[i], i++)
                    {
                        TextoGdiPlus.Escribe(g, string.Join(" ", p, de, corte[i] - de), titulo, ajuste, white, new RectangleF(orilla - px / 6f, (float)Math.Round(y), tw + 12, titulo.AltoRenglon + 6f), una, false, false);
                        y += renglon;
                    }
                y += aireA;
                float filaA = Math.Max(altoA, alLado ? gh : 0f);
                if (quien.Length > 0)
                {
                    RectangleF ca = new RectangleF(orilla - pxA / 6f, (float)Math.Round(y + (filaA - altoA) * .5f), tw, altoA);
                    PintaTextoMovil(g, ajuste, false, false, quien, artista, color, ca, line);
                    RocolaOsRep59Gr.ArtistaCaja = new RectangleF(ca.X, ca.Y, anchoA, ca.Height);
                }
                x.GeneroCaja = RectangleF.Empty;
                if (gw > 0f)
                {
                    RectangleF pg = alLado ? new RectangleF(orilla + anchoA + 8f, (float)Math.Round(y + (filaA - gh) * .5f), gw, gh) : new RectangleF(orilla, (float)Math.Round(y + filaA + aireG), gw, gh);
                    Color c = x.GeneroColor;
                    using (SKPath forma = RutaRedonda(pg, gh * .5f))
                    using (SKPaint b = new SKPaint { Color = Color.FromArgb(46, c).Sk() })
                    using (SKPaint o = new SKPaint { Color = Color.FromArgb(170, c).Sk(), StrokeWidth = 1.3f })
                    { Pixel.Rellena(g, forma, b, suave, false, false); Pixel.Traza(g, forma, o, suave, false, false); }
                    FormatoTexto cen = new FormatoTexto(); cen.Horizontal = Alinea.Centro; cen.Vertical = Alinea.Centro; cen.Banderas = BanderasTexto.SinPartir;
                    using (SKPaint b = new SKPaint { Color = Lighten(c, .45).Sk() }) TextoGdiPlus.Escribe(g, gen, genero, ajuste, b, pg, cen, false, false);
                    x.GeneroCaja = pg;
                }
                return true;
            }
        }
    }
}
