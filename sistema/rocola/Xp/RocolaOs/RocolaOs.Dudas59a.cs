// (la 59) LAS DUDAS DE DISENO APROBADAS (23-12-2026), la parte del disco y la letra. UNA clave para las nueve, dudas_59 (de fabrica 1;
// en 0 todo queda como antes):
//   1. diez canciones en una sola pagina (renglones mas juntos, la letra igual de grande);
//   2. «Te falta un credito» abajo de la portada, sin tapar la lista; «1 moneda = N creditos»;
//   5. el disco dorado con el mismo encabezado que los demas;
//   6. la letra del cielo: el renglon que sigue se lee y los largos se parten parejo;
//   y los decimales de los ajustes con punto. (La letra esta en RocolaOs.LetraCielo.cs.)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsDudas59
    {
        internal const string F = "dudas_59", K = "dudas_59";

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = F,
                Que = "las nueve dudas de diseno aprobadas (la 59): el disco, los avisos, la letra, el buscador y la fila",
                DeFabrica = true,
                // (su clave, dudas_59, la declara Registra sola con el nombre de la funcion)
                Latido = f => f.RocolaOsD59bPrecarga(),
            });
        }

        internal static bool Va { get { return RocolaOs.Activo && RocolaOs.Encendida(F) && RocolaOs.AjusteSiNo(K); } }

        // los decimales: con punto (el texto llega con punto, como lo escribe InvariantCulture); con la clave en 0, con coma como antes
        internal static string Dec(this string s) { return Va ? s : s.Replace('.', ','); }
    }

    public partial class Form1
    {
        // ------------------------------------------------------------------ 1. diez por pagina
        // (g2510) el alto de renglon: con 10 canciones o mas, diez por pagina; con menos, el de siempre
        private int RocolaOsDudasFila(int alto)
        {
            int f = FilaGrande(alto);
            if (!RocolaOsDudas59.Va || songItems.Count < 10) return f;
            return Math.Max(40, Math.Min(f, alto / 10));
        }
        // (g2512) antes de repartir las paginas: el disco que se abre puede traer otra cuenta de canciones
        private void RocolaOsDudasFilas()
        {
            if (!RocolaOsDudas59.Va || songList == null || (songList.Vivo & SongListView.VivoGrande) == 0) return;
            int f = RocolaOsDudasFila(songList.Height);
            if (songList.RowH != f) { songList.RowH = f; RefrescaLista(); }
        }

        // ------------------------------------------------------------------ 2. «Te falta un credito»
        private Rocola.Nativo.Letra fDudaTit, fDudaTxt, fDudaPie; private float fDudaK;
        private Rectangle dudaSitio;   // donde va la tarjeta, en pixeles de la ventana
        private int dudaPantalla = -1;   // en que pantalla salio (-1: aun no se ha mirado)

        // (g2516) la tarjeta se puso en un sitio pensado para esa pantalla: al entrar o salir de un disco o del buscador, se quita
        private bool RocolaOsDudasOtraPantalla()
        {
            if (!invita.Has || !RocolaOsDudas59.Va) return false;
            int p = (searchOpen ? 2 : 0) | (panelSongs != null && panelSongs.Visible ? 1 : 0);
            if (dudaPantalla < 0) { dudaPantalla = p; return false; }
            return p != dudaPantalla;
        }

        // (g2513) la medida de la tarjeta; su sitio se calcula aqui y lo pone g2515
        private Size RocolaOsDudasTam(int libre)
        {
            if (!RocolaOsDudas59.Va) return TamanoInvita(libre);
            int w = ClientSize.Width, h = ClientSize.Height;
            float k = Math.Max(.75f, Math.Min(1.4f, h / 1024f));
            int margen = (int)Math.Round(24 * k), alto = (int)Math.Round(232 * k), ancho = (int)Math.Round(512 * k);
            int piso = BotStripTop(h) - margen;
            int x = margen, y = piso - alto;
            if (panelSongs != null && panelSongs.Visible && songList != null && !searchOpen)
            {   // dentro del disco: abajo de la portada, hasta donde empieza la lista
                ancho = panelSongs.Left + songList.Left - 10 - x;
                piso = BotStripTop(h) - (int)Math.Round(8 * k); y = piso - alto;
                if (cubeBox != null)
                {   // la cara de la portada acaba aqui (mide 0,78 de su caja, al centro: FillCubeBoxGeom); la tarjeta empieza debajo, con aire para cuando el cubo se ladea
                    int lado = (int)(Math.Min(cubeBox.Width, cubeBox.Height) * 0.78);
                    int fin = panelSongs.Top + cubeBox.Top + (cubeBox.Height + lado) / 2 + 6 + (int)Math.Round(12 * k);
                    if (fin > y) { y = Math.Min(fin, piso - 150); alto = piso - y; }
                }
            }
            else
            {   // sin disco (la pared, el buscador): abajo, del lado contrario a lo elegido
                ancho = Math.Min(ancho, w / 2 - margen);
                RectangleF e = RectangleF.Empty;
                if (searchOpen && searchOverlay != null) e = ZonaBuscadorGuia(searchOverlay.RocolaOsDudasEnResultados ? 2 : 1);
                else if (!searchOpen) e = DiscoElegidoRect();
                if (searchOpen) y -= (int)(16 * k);   // (arriba del renglon de los botones)
                int der = w - margen - ancho;
                if (!e.IsEmpty && e.X + e.Width / 2f < w / 2f) x = der;
            }
            ancho = Math.Max(240, ancho); alto = Math.Max(150, alto);
            dudaSitio = new Rectangle(x, y, ancho, alto);
            return dudaSitio.Size;
        }
        // (g2515) despues de centrarla como XP, a su sitio
        private void RocolaOsDudasSitio()
        {
            if (!RocolaOsDudas59.Va) return;
            invita.X = dudaSitio.X; invita.Y = dudaSitio.Y; dudaPantalla = -1;
        }
        // (g2514) la tarjeta: fondo solido, la moneda grande y los tres textos. MonedaR = 0: ya no vuela la monedita
        private void RocolaOsDudasPinta(SKBitmap bmp, string cancion, bool esVideo, int porMoneda, ref PointF ranura, ref float radio)
        {
            if (!RocolaOsDudas59.Va) return;
            int w = bmp.Width, h = bmp.Height;
            float k = Math.Min(h / 232f, w / 470f);
            if (fDudaTit == null || Math.Abs(fDudaK - k) > .001f)
            {
                if (fDudaTit != null) { fDudaTit.Dispose(); fDudaTxt.Dispose(); fDudaPie.Dispose(); }
                string fam = lblToast.Font.Familia;
                fDudaTit = Rocola.Nativo.Letra.EnPixeles(fam, 31f * Math.Max(.82f, k), true);
                fDudaTxt = Rocola.Nativo.Letra.EnPixeles(fam, 25f * Math.Max(.82f, k), true);
                fDudaPie = Rocola.Nativo.Letra.EnPixeles(fam, 23f * Math.Max(.82f, k), true);
                fDudaK = k;
            }
            float kf = Math.Max(.82f, k);
            ranura = new PointF(0, 0); radio = 0f;
            AjusteLetra aj = AjusteLetra.SuaveAjustada;
            Color oro = Color.FromArgb(255, 221, 120);
            using (SKCanvas g = new SKCanvas(bmp))
            {
                g.Clear(SKColors.Transparent);
                using (SKPaint p = new SKPaint { IsAntialias = true, Color = new SKColor(44, 33, 8) }) g.DrawRoundRect(1.5f, 1.5f, w - 3, h - 3, 14, 14, p);
                using (SKPaint p = new SKPaint { IsAntialias = true, Color = new SKColor(222, 178, 70), Style = SKPaintStyle.Stroke, StrokeWidth = 2.5f }) g.DrawRoundRect(1.5f, 1.5f, w - 3, h - 3, 14, 14, p);
                bool angosta = w < 460;   // a 1024x768: la moneda mas chica para que la frase quepa
                float lado = Math.Min(116f * kf, w * (angosta ? .19f : .24f)), cx = 20 * kf + lado / 2, cy = h * .46f;
                using (SKPaint p = new SKPaint { IsAntialias = true, Color = new SKColor(233, 184, 70) }) g.DrawCircle(cx, cy, lado * .45f, p);
                using (SKPaint p = new SKPaint { IsAntialias = true, Color = new SKColor(150, 105, 25), Style = SKPaintStyle.Stroke, StrokeWidth = lado * .03f }) g.DrawCircle(cx, cy, lado * .45f, p);
                using (SKPaint p = new SKPaint { IsAntialias = true, Color = new SKColor(170, 120, 30), Style = SKPaintStyle.Stroke, StrokeWidth = lado * .025f }) g.DrawCircle(cx, cy, lado * .35f, p);
                FormatoTexto c = new FormatoTexto(); c.Horizontal = Alinea.Centro; c.Vertical = Alinea.Centro; c.Banderas = BanderasTexto.SinPartir;
                using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(fDudaTit.Familia, lado * .58f, true))
                using (SKPaint p = new SKPaint { Color = new SKColor(120, 82, 15) })
                    TextoGdiPlus.Escribe(g, "$", f, aj, p, new RectangleF(cx - lado / 2, cy - lado / 2, lado, lado), c, false, false);
                float x = cx + lado / 2 + (angosta ? 14 : 22) * kf, ancho = w - x - 14 * kf;
                string que = string.IsNullOrEmpty(cancion) ? (esVideo ? "tu video" : "tu canción") : "«" + cancion + "»";
                string pie = "1 moneda = " + porMoneda + (porMoneda == 1 ? " crédito" : " créditos");
                float rTit = fDudaTit.AltoRenglon, rTxt = fDudaTxt.AltoRenglon, rPie = fDudaPie.AltoRenglon;
                float libre = h - 16 * kf - rTit - 6 * kf - 4 * kf - rPie;   // lo que queda para la frase
                int caben = Math.Max(2, (int)(libre / rTxt));
                // la frase seguida (hasta 3 renglones); si no cabe entera, el nombre aparte y, si hace falta, un poco mas chico. Los puntos, solo para los larguisimos
                List<string> lineas = RocolaOsDudasParte("Echa una moneda para poner " + que, fDudaTxt, aj, ancho);
                int antes = lineas.Count; float pxNombre = fDudaTxt.Px;
                if (!RocolaOsDudasCabe(lineas, Math.Min(3, caben), fDudaTxt, aj, ancho))
                {
                    lineas = RocolaOsDudasParte("Echa una moneda para poner", fDudaTxt, aj, ancho);
                    antes = lineas.Count;
                    int max = Math.Max(1, Math.Min(2, caben - antes));
                    for (float s = 1f; ; s -= .05f)
                    {
                        using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(fDudaTxt.Familia, fDudaTxt.Px * s, true))
                        {
                            List<string> n = RocolaOsDudasParte(que, f, aj, ancho);
                            pxNombre = f.Px;
                            if (RocolaOsDudasCabe(n, max, f, aj, ancho)) { lineas.AddRange(n); break; }
                            if (s > .801f) continue;
                            // antes de cortar (a 1024x768): la frase seguida, toda un poco mas chica
                            bool entera = false;
                            for (float m = .95f; m > .79f && !entera; m -= .05f)
                                using (Rocola.Nativo.Letra fm = Rocola.Nativo.Letra.EnPixeles(fDudaTxt.Familia, fDudaTxt.Px * m, true))
                                {
                                    List<string> t = RocolaOsDudasParte("Echa una moneda para poner " + que, fm, aj, ancho);
                                    if (RocolaOsDudasCabe(t, Math.Min(3, caben), fm, aj, ancho)) { lineas = t; antes = 0; pxNombre = fm.Px; entera = true; }
                                }
                            if (entera) break;
                            // larguisimo: la frase seguida, lo que quepa, con puntos y su » de cierre
                            lineas = RocolaOsDudasCorta("Echa una moneda para poner " + que, Math.Min(3, caben), fDudaTxt, aj, ancho);
                            antes = lineas.Count; break;
                        }
                    }
                }
                float bloque = rTit + 6 * kf + rTxt * lineas.Count + 4 * kf + rPie;
                float y = Math.Max(3f, (h - 12 * kf - bloque) * .5f);
                RocolaOsD59Escribe(g, aj, "Te falta un crédito", fDudaTit, oro, x, y, ancho); y += rTit + 6 * kf;
                using (Rocola.Nativo.Letra fNombre = Rocola.Nativo.Letra.EnPixeles(fDudaTxt.Familia, pxNombre, true))
                    for (int i = 0; i < lineas.Count; i++) { RocolaOsD59Escribe(g, aj, lineas[i], i < antes ? fDudaTxt : fNombre, Color.White, x, y, ancho + 2); y += rTxt; }
                RocolaOsD59Escribe(g, aj, pie, fDudaPie, oro, x, y + 4 * kf, ancho);
            }
        }
        // el texto por palabras en los renglones que pida (una palabra mas ancha que el renglon se queda sola en el suyo)
        private static List<string> RocolaOsDudasParte(string t, Rocola.Nativo.Letra f, AjusteLetra aj, float ancho)
        {
            var r = new List<string>(); string lin = "";
            foreach (string p in t.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string cand = lin.Length == 0 ? p : lin + " " + p;
                if (lin.Length > 0 && TextoGdiPlus.Mide(cand, f, aj, SizeF.Empty, null).Width > ancho) { r.Add(lin); lin = p; }
                else lin = cand;
            }
            if (lin.Length > 0) r.Add(lin);
            return r;
        }
        // a lo mas 'max' renglones; en el ultimo, lo que quepa, y «…»»
        private static List<string> RocolaOsDudasCorta(string t, int max, Rocola.Nativo.Letra f, AjusteLetra aj, float ancho)
        {
            List<string> r = RocolaOsDudasParte(t, f, aj, ancho);
            if (r.Count > max) { r[max - 1] = string.Join(" ", r.GetRange(max - 1, r.Count - max + 1)); r.RemoveRange(max, r.Count - max); }
            for (int i = 0; i < r.Count; i++)
            {
                if (TextoGdiPlus.Mide(r[i], f, aj, SizeF.Empty, null).Width <= ancho) continue;
                string c = r[i].TrimEnd('»');
                while (c.Length > 1 && TextoGdiPlus.Mide(c + "…»", f, aj, SizeF.Empty, null).Width > ancho) c = c.Substring(0, RocolaOsCorte.Sano(c, c.Length - 1));
                r[i] = c.TrimEnd() + "…»";
            }
            return r;
        }
        private static bool RocolaOsDudasCabe(List<string> r, int max, Rocola.Nativo.Letra f, AjusteLetra aj, float ancho)
        {
            if (r.Count > max) return false;
            foreach (string l in r) if (TextoGdiPlus.Mide(l, f, aj, SizeF.Empty, null).Width > ancho) return false;
            return true;
        }

        private partial class SearchOverlay
        {
            internal bool RocolaOsDudasEnResultados { get { return FocusResults; } }
        }
    }
}
