// (la 59, reposo_59; maquetas r-reposo y r-vacioB aprobadas) EL REPOSO: el titulo completo en dos renglones, «A CONTINUACION» con
// tarjetas grandes (numero en un circulo, portada, nombre completo, artista y «en 2 min»; hasta 3) y, sin fila, la moneda grande.
// Todo se pinta en la imagen del panel, que se hace una vez por cambio; con la clave en 0, lo de XP.
using System;
using System.Collections.Generic;
using System.Drawing;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsRep59
    {
        internal static bool HayCreditos, Libre;   // para la fila vacia; los pone la firma del panel
        internal static int PorMoneda = 4;
        internal static float MonedaX, MonedaY, MonedaLado;   // (viva_moneda) donde va la moneda que da vueltas; lado 0: no hay

        // donde queda la tarjeta 1 de la fila (en el panel) y su portada: las mismas cuentas de RocolaOsRep59Cola
        internal static void Caja1(int w, int h, out float x0, out float y0, out float x1, out float y1)
        {
            int split = (int)(w * .52f);
            x0 = split; y0 = 44; x1 = w - 24; y1 = 44 + Math.Min(88, (h - 44 - 36 - 16) / 3);
        }
        internal static void Tarjeta1(int w, int h, out float x, out float y, out float lado)
        {
            float x0, y0, x1, y1; Caja1(w, h, out x0, out y0, out x1, out y1);
            float alto = y1 - y0;
            x = x0 + 14 + Math.Min(36f, alto * .46f) + 14; y = y0 + 6; lado = alto - 12;
        }

        // va en la firma del panel: al cambiar (creditos, interruptor) se rehace
        internal static string Firma(Form1 f)
        {
            if (f == null || !RocolaOsVista59.Reposo) return "";
            f.RocolaOsRep59Lee();
            return "R" + (HayCreditos ? "1" : "0") + (Libre ? "L" : "") + PorMoneda + (RocolaOsViva.Moneda ? "g" : "") + (RocolaOsViva.Relevo && RocolaOsVs.YaCasi ? "c" : "");
        }
    }

    public partial class Form1
    {
        internal void RocolaOsRep59Lee() { RocolaOsRep59.HayCreditos = RocolaOsCredVe > 0; RocolaOsRep59.Libre = RocolaOsFiestaLibreVa; RocolaOsRep59.PorMoneda = CreditsPerCoin; }

        // g1945: el titulo que no cabe en un renglon se parte en dos (con la misma letra o hasta un 72 %); si ni asi, se desliza
        internal static RectangleF RocolaOsRep59DosRenglones(SKCanvas g, AjusteLetra ajuste, ReposoGrande x, string title, Rocola.Nativo.Letra big, SKPaint white, int tx, int tw, RectangleF caja)
        {
            if (!RocolaOsVista59.Reposo) return caja;
            float alto = caja.Height;
            // dos renglones; si el nombre es larguisimo, tres con letra chica
            for (int paso = 0; paso < 10; paso++)
            {
                int pc = paso < 5 ? 100 - paso * 7 : 72 - (paso - 5) * 4, tope = paso < 5 ? 2 : 3;
                using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(big.Familia, (float)Math.Floor(big.Tamano * pc / 100f), true))
                {
                    List<string> r = RocolaOsDosRenglones(title, f, ajuste, tw);
                    if (r.Count == 2 && tope == 3 && TextoGdiPlus.Mide(r[1], f, ajuste, SizeF.Empty, null).Width > tw)
                    {
                        List<string> resto = RocolaOsDosRenglones(r[1], f, ajuste, tw);
                        r.RemoveAt(1); r.AddRange(resto);
                    }
                    if (r.Count == 0 || r.Count > tope) continue;
                    bool cabe = true;
                    foreach (string t in r) if (TextoGdiPlus.Mide(t, f, ajuste, SizeF.Empty, null).Width > tw) cabe = false;
                    if (!cabe) continue;
                    float renglon = (float)Math.Round(f.Tamano * 1.15f), y = caja.Top - 4f;
                    FormatoTexto una = new FormatoTexto(); una.Banderas = BanderasTexto.SinPartir;
                    foreach (string t in r)
                    {
                        TextoGdiPlus.Escribe(g, t, f, ajuste, white, new RectangleF(tx, y, tw + 8, f.AltoRenglon + 4f), una, false, false);
                        y += renglon;
                    }
                    x.TituloFuera = false;
                    RectangleF nueva = new RectangleF(caja.X, caja.Y - 4f, caja.Width, r.Count * renglon);
                    x.TituloCaja = nueva;
                    return nueva;
                }
            }
            return caja;
        }

        // g1946: «A C O N T I N U A C I Ó N», como «A H O R A   S U E N A», y cuantas a la derecha
        private static bool RocolaOsRep59Encabezado(SKCanvas g, AjusteLetra ajuste, int w, int h, int count, Rocola.Nativo.Letra small, SKPaint color, FormatoTexto line)
        {
            RocolaOsRep59.MonedaLado = 0;   // (viva_moneda) la pone la fila vacia
            if (!RocolaOsVista59.Reposo) return false;
            float scale = Math.Max(.8f, Math.Min(1.3f, h / 260f));
            int split = (int)(w * .52f);
            TextoGdiPlus.Escribe(g, "A   C O N T I N U A C I Ó N", small, ajuste, color, new RectangleF(split, 12, w - split - 130, 26 * scale), line, false, false);
            if (count > 0)
                using (SKPaint gris = new SKPaint { Color = Color.FromArgb(166, 185, 221).Sk() })
                {
                    FormatoTexto der = new FormatoTexto(); der.Banderas = BanderasTexto.SinPartir; der.Horizontal = Alinea.Lejos;
                    TextoGdiPlus.Escribe(g, count == 1 ? "1 canción" : count + " canciones", small, ajuste, gris, new RectangleF(w - 180, 12, 180 - 26, 26 * scale), der, false, false);
                }
            return true;
        }

        // g1947: sin fila, la moneda grande que invita (con creditos puestos, «Elige tu canción»)
        private static bool RocolaOsRep59Vacia(SKCanvas g, AjusteLetra ajuste, int w, int h)
        {
            if (!RocolaOsVista59.Reposo) return false;
            float scale = Math.Max(.8f, Math.Min(1.3f, h / 260f));
            int split = (int)(w * .52f);
            float lado = Math.Min(136f, Math.Min(h * .44f, (w - split) * .24f));
            float x = split + 24, y = 44 + (h - 80 - lado) * .5f;
            bool cr = RocolaOsRep59.HayCreditos;
            if (cr) RocolaOsDibujaNota(g, x + lado * .06f, y + lado * .06f, lado * .88f, Color.FromArgb(125, 240, 176));
            else if (RocolaOsViva.Moneda) { RocolaOsRep59.MonedaX = x; RocolaOsRep59.MonedaY = y; RocolaOsRep59.MonedaLado = lado; }   // la dibuja la tarjeta, dando vueltas
            else RocolaOsDibujaMoneda(g, x, y, lado);
            float tx = x + lado + 30, ancho = w - tx - 12;
            string uno = cr ? "Elige tu canción" : "Echa una moneda", dos = RocolaOsRep59.Libre ? "Hoy todas son libres, sin moneda" : cr ? "y aprieta el botón verde" : "y elige tu canción";
            string pie = cr ? "" : "1 moneda = " + RocolaOsRep59.PorMoneda + (RocolaOsRep59.PorMoneda == 1 ? " crédito" : " créditos");
            float px = 34f * scale / 1.25f;
            string familia = Letras.Resuelve("Trebuchet MS");
            while (px > 16f)
            {
                using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(familia, px, true))
                    if (Math.Max(TextoGdiPlus.Mide(uno, f, ajuste, SizeF.Empty, null).Width, TextoGdiPlus.Mide(dos, f, ajuste, SizeF.Empty, null).Width) <= ancho) break;
                px -= 1f;
            }
            float alto = px * 1.27f, ty = y + lado * .5f - (alto * 2 + (pie.Length > 0 ? px : 0)) * .5f;
            using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(familia, px, true))
            {
                RocolaOsTextoSombra(g, ajuste, uno, f, Color.White, tx, ty, ancho);
                RocolaOsTextoSombra(g, ajuste, dos, f, Color.White, tx, ty + alto, ancho);
            }
            if (pie.Length > 0)
                using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(familia, px * .66f, true))
                    RocolaOsTextoSombra(g, ajuste, pie, f, Color.FromArgb(255, 227, 154), tx, ty + alto * 2 + 10f * scale, ancho);
            return true;
        }

        // «02 Titulo» es la pista: el cero delante no deja duda (las demas se quedan: aqui no se sabe el lugar en el disco)
        private static string RocolaOsRep59SinCero(string s)
        {
            int desde; bool signo; int cifras;
            return RocolaOsD59.Pista(s, out desde, out signo, out cifras) > 0 && cifras == 2 && s[0] == '0' ? s.Substring(desde) : s;
        }

        // g1948: hasta tres en la fila, con tarjetas grandes. false = como XP (cuatro o mas: las dos columnas de siempre)
        private static bool RocolaOsRep59Cola(SKCanvas g, bool suave, AjusteLetra ajuste, int w, int h, string[] qt, string[] qa, SKBitmap[] covers, ReposoGrande extra, SKPaint blanco, SKPaint tenue, SKPaint color, FormatoTexto line)
        {
            if (!RocolaOsVista59.Reposo || qt == null || qt.Length == 0 || qt.Length > 3) return false;
            int split = (int)(w * .52f), ancho = w - split - 24;
            int alto = Math.Min(88, (h - 44 - 36 - 16) / 3);   // tres caben arriba del reloj y la barra
            if (alto < 46) return false;
            float circulo = Math.Min(36f, alto * .46f);
            string familia = Letras.Resuelve("Trebuchet MS");
            using (Rocola.Nativo.Letra nombre = Rocola.Nativo.Letra.EnPixeles(familia, Math.Min(27f, alto * .35f), true))
            using (Rocola.Nativo.Letra artista = Rocola.Nativo.Letra.EnPixeles(familia, Math.Min(20f, alto * .26f), true))
            using (Rocola.Nativo.Letra chica = Rocola.Nativo.Letra.EnPixeles(familia, Math.Min(27f, alto * .35f) * .76f, true))
            using (Rocola.Nativo.Letra numero = Rocola.Nativo.Letra.EnPixeles(familia, circulo * .56f, true))
            using (SKPaint tarjeta = new SKPaint { IsAntialias = true, Color = new SKColor(40, 56, 58, 135) })
            using (SKPaint fondo = new SKPaint { IsAntialias = true, Color = new SKColor(213, 236, 140, 46) })
            using (SKPaint limon = new SKPaint { Color = new SKColor(213, 236, 140) })
            using (SKPaint azul = new SKPaint { Color = new SKColor(155, 208, 255) })
            {
                FormatoTexto centro = new FormatoTexto(); centro.Horizontal = Alinea.Centro; centro.Vertical = Alinea.Centro; centro.Banderas = BanderasTexto.SinPartir;
                for (int i = 0; i < qt.Length; i++)
                {
                    float y = 44 + i * (alto + 8);
                    RectangleF r = new RectangleF(split, y, ancho, alto);
                    g.DrawRoundRect(new SKRect(r.Left, r.Top, r.Right, r.Bottom), 9, 9, tarjeta);
                    float cx = r.Left + 14 + circulo / 2f, cy = r.Top + alto / 2f;
                    g.DrawCircle(cx, cy, circulo / 2f, fondo);
                    TextoGdiPlus.Escribe(g, (i + 1).ToString(), numero, ajuste, limon, new RectangleF(cx - circulo / 2f, cy - circulo / 2f, circulo, circulo), centro, false, false);
                    float lado = alto - 12, mx = r.Left + 14 + circulo + 14;
                    if (covers != null && i < covers.Length && covers[i] != null) Imagenes.Pinta(g, covers[i], new SKRect(0, 0, covers[i].Width, covers[i].Height), new SKRect(mx, r.Top + 6, mx + lado, r.Top + 6 + lado), Filtro.Bilineal, false, false);
                    else g.DrawRect(mx, r.Top + 6, lado, lado, color);
                    float tx = mx + lado + 14, tw = r.Right - tx - 14;
                    float a1 = nombre.AltoRenglon + 1f, a2 = artista.AltoRenglon + 2f, ty = r.Top + (alto - a1 - a2) / 2f;
                    string como = RocolaOsRep59SinCero(qt[i] ?? "");
                    Rocola.Nativo.Letra conque = TextoGdiPlus.Mide(como, nombre, ajuste, SizeF.Empty, null).Width > tw ? chica : nombre;   // antes de deslizarse, mas chica
                    PintaTextoMovil(g, ajuste, false, false, como, conque, blanco, new RectangleF(tx, ty, tw, a1), line);
                    string min = extra != null ? TextoMinutosCola(extra, i) : "";
                    if (i == 0 && RocolaOsViva.Relevo && RocolaOsVs.YaCasi) min = "¡ya casi!";
                    float wm = min.Length > 0 ? TextoGdiPlus.Mide(min, artista, ajuste, SizeF.Empty, null).Width + 4f : 0f;
                    PintaTextoMovil(g, ajuste, false, false, qa != null && i < qa.Length ? qa[i] ?? "" : "", artista, tenue, new RectangleF(tx, ty + a1, Math.Max(10f, tw - wm - (wm > 0 ? 8f : 0f)), a2), line);
                    if (wm > 0) TextoGdiPlus.Escribe(g, min, artista, ajuste, azul, new RectangleF(r.Right - 14 - wm, ty + a1, wm + 2, a2), line, false, false);
                }
            }
            return true;
        }
    }
}
