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

        // LAS MEDIDAS DE TODA LA FRANJA (22-12-2026: «Agranda tambien el de a continuacion para que combinen, pero debes ajustar muy bien los
        // espacios de todo»). Los dos letreros miden igual y van en la misma linea: a media altura entre el filo y lo mas alto a donde llega la
        // portada al girar. Debajo, lo de cada lado se reparte en el sitio que queda hasta el reloj y la barra. Solo cuentas con (w, h, cuantas).
        internal static float Escala(int h) { return Math.Max(.8f, Math.Min(1.3f, h / 260f)); }
        internal static float LetreroPx(int w, int h) { return (float)Math.Floor(GpuPanel.IdleCoverRect(w, h).Width * 1.04f / 7.35f); }   // «AHORA SUENA» del ancho de la portada
        internal static float LetreroY(int w, int h)
        {
            Rectangle c = GpuPanel.IdleCoverRect(w, h);
            float techo = c.Bottom - (RocolaOsViva.Cubos ? c.Height >= 240 ? .89f : .97f : 1f) * c.Height;
            return (float)Math.Round((GpuPanel.StatusEdgeOffset + techo) * .5f);
        }
        internal static float Arriba(int w, int h) { return (float)Math.Round(LetreroY(w, h) + LetreroPx(w, h) * .35f + 11f * Escala(h)); }
        internal static float Abajo(int h) { return h - 37f; }
        // las tarjetas de la fila: de una a tres
        internal static void Fila(int w, int h, int n, out float y, out float alto, out float hueco)
        {
            float s = Escala(h) / 1.25f, a = Arriba(w, h), sitio = Abajo(h) - a;
            n = Math.Max(1, Math.Min(3, n)); hueco = n == 3 ? 8f : 12f * s;
            alto = (float)Math.Floor(Math.Min(n == 1 ? 112f * s : 98f * s, (sitio - hueco * (n - 1)) / n));
            y = (float)Math.Round(a + Math.Max(0f, sitio - alto * n - hueco * (n - 1)) * .42f);
        }
        // de cuatro a doce: dos columnas (tres si son mas de ocho), con el mismo reparto a lo alto
        internal static void Celda(int w, int h, int n, int i, out float x, out float y, out float ancho, out float alto)
        {
            n = Math.Min(n, 12);   // (25-12-2026, foto del dueno con 30 en la fila) se pintan doce: con las 30 las cuentas daban diez renglones y la nieve caia encima de los nombres
            int split = (int)(w * .52f), cols = n > 8 ? 3 : 2, filas = (n + cols - 1) / cols;
            float a = Arriba(w, h), sitio = Abajo(h) - a, s = Escala(h) / 1.25f, hueco = filas > 2 ? 8f : 12f * s;
            ancho = (float)Math.Floor((w - split - 24 - (cols - 1) * 10f) / cols);
            alto = (float)Math.Floor(Math.Min(88f * s, (sitio - hueco * (filas - 1)) / filas));
            x = split + i % cols * (ancho + 10f);
            y = (float)Math.Round(a + Math.Max(0f, sitio - alto * filas - hueco * (filas - 1)) * .42f) + i / cols * (alto + hueco);
        }
        internal static int Cuantas = 1, RelevoN = 1;   // cuantas hay en la fila; y cuantas habia cuando la primera se fue a sonar

        // donde queda la tarjeta 1 de la fila (en el panel) y su portada: las mismas cuentas de RocolaOsRep59Cola
        internal static void Caja1(int w, int h, int n, out float x0, out float y0, out float x1, out float y1)
        {
            float alto, hueco; Fila(w, h, n, out y0, out alto, out hueco);
            x0 = (int)(w * .52f); x1 = w - 24; y1 = y0 + alto;
        }
        internal static void Tarjeta1(int w, int h, int n, out float x, out float y, out float lado)
        {
            if (n > 3) { float cw, ca; Celda(w, h, n, 0, out x, out y, out cw, out ca); x += 5; y += 5; lado = ca - 10; return; }
            float x0, y0, x1, y1; Caja1(w, h, n, out x0, out y0, out x1, out y1);
            float alto = y1 - y0;
            x = x0 + 14 + Math.Min(40f, alto * .46f) + 14; y = y0 + 6; lado = alto - 12;
        }

        // va en la firma del panel: al cambiar (creditos, interruptor) se rehace
        internal static string Firma(Form1 f)
        {
            if (f == null || !RocolaOsVista59.Reposo) return "";
            f.RocolaOsRep59Lee(); Cuantas = f.RocolaOsRep59EnFila;
            return "R" + (HayCreditos ? "1" : "0") + (Libre ? "L" : "") + PorMoneda + (RocolaOsViva.Moneda ? "g" : "") + (RocolaOsViva.Relevo && RocolaOsVs.YaCasi ? "c" : "");
        }
    }

    public partial class Form1
    {
        internal int RocolaOsRep59EnFila { get { return queue.Count; } }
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
            int split = (int)(w * .52f);
            float px = RocolaOsRep59.LetreroPx(w, h), y = RocolaOsRep59.LetreroY(w, h);
            FormatoTexto una = new FormatoTexto(); una.Vertical = Alinea.Centro; una.Banderas = BanderasTexto.SinPartir;
            using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(small.Familia, px, true))
                TextoGdiPlus.Escribe(g, "A CONTINUACIÓN", f, ajuste, color, new RectangleF(split + 2 - px / 6f, y - px, w - split - 130, px * 2f), una, false, false);
            if (count > 0)
                using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(small.Familia, (float)Math.Round(small.Tamano * 1.2f), true))
                using (SKPaint gris = new SKPaint { Color = Color.FromArgb(166, 185, 221).Sk() })
                {
                    FormatoTexto der = new FormatoTexto(); der.Banderas = BanderasTexto.SinPartir; der.Horizontal = Alinea.Lejos; der.Vertical = Alinea.Centro;
                    TextoGdiPlus.Escribe(g, count == 1 ? "1 canción" : count + " canciones", f, ajuste, gris, new RectangleF(w - 224, y - px, 200 + f.Tamano / 6f, px * 2f), der, false, false);
                }
            return true;
        }

        // g1947: sin fila, la moneda grande que invita (con creditos puestos, «Elige tu canción»)
        private static bool RocolaOsRep59Vacia(SKCanvas g, AjusteLetra ajuste, int w, int h)
        {
            if (!RocolaOsVista59.Reposo) return false;
            float scale = Math.Max(.8f, Math.Min(1.3f, h / 260f));
            int split = (int)(w * .52f);
            float lado = Math.Min(142f, Math.Min(h * .44f, (w - split) * .24f));
            float x = split + 24, y = RocolaOsRep59.Arriba(w, h) + (RocolaOsRep59.Abajo(h) - RocolaOsRep59.Arriba(w, h) - lado) * .46f;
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

        // g1948: hasta tres en la fila, con tarjetas grandes; cuatro o mas, en columnas (RocolaOsRep59Muchas). false = como XP
        private static bool RocolaOsRep59Cola(SKCanvas g, bool suave, AjusteLetra ajuste, int w, int h, string[] qt, string[] qa, SKBitmap[] covers, ReposoGrande extra, SKPaint blanco, SKPaint tenue, SKPaint color, FormatoTexto line)
        {
            if (!RocolaOsVista59.Reposo || qt == null || qt.Length == 0) return false;
            if (qt.Length > 3) return RocolaOsRep59Muchas(g, suave, ajuste, w, h, qt, qa, covers, extra, blanco, tenue, color, line);
            int split = (int)(w * .52f), ancho = w - split - 24;
            float arriba, alto, hueco, s = RocolaOsRep59.Escala(h) / 1.25f; RocolaOsRep59.Fila(w, h, qt.Length, out arriba, out alto, out hueco);
            if (alto < 42) return false;
            float circulo = Math.Min(40f, alto * .46f), pxN = (float)Math.Round(Math.Min(32f * s, 9f * s + alto * .25f)), pxA = (float)Math.Round(Math.Min(23f * s, 7f * s + alto * .17f));
            string familia = Letras.Resuelve("Trebuchet MS");
            using (Rocola.Nativo.Letra nombre = Rocola.Nativo.Letra.EnPixeles(familia, pxN, true))
            using (Rocola.Nativo.Letra artista = Rocola.Nativo.Letra.EnPixeles(familia, pxA, true))
            using (Rocola.Nativo.Letra numero = Rocola.Nativo.Letra.EnPixeles(familia, circulo * .56f, true))
            using (SKPaint tarjeta = new SKPaint { IsAntialias = true, Color = new SKColor(40, 56, 58, 135) })
            using (SKPaint fondo = new SKPaint { IsAntialias = true, Color = new SKColor(213, 236, 140, 46) })
            using (SKPaint limon = new SKPaint { Color = new SKColor(213, 236, 140) })
            using (SKPaint azul = new SKPaint { Color = new SKColor(155, 208, 255) })
            {
                FormatoTexto centro = new FormatoTexto(); centro.Horizontal = Alinea.Centro; centro.Vertical = Alinea.Centro; centro.Banderas = BanderasTexto.SinPartir;
                float pxUno = pxN;   // un solo tamano para todas: lo justo para la mas larga que aun cabe encogiendo (hasta un 70 %); las que ni asi, se deslizan
                {
                    float twN = split + ancho - (split + 14 + circulo + 14 + (alto - 12) + 14) - 14;
                    for (int i = 0; i < qt.Length; i++) { float m = TextoGdiPlus.Mide(RocolaOsRep59SinCero(qt[i] ?? ""), nombre, ajuste, SizeF.Empty, null).Width; float c = m > twN - 4f ? (float)Math.Floor(pxN * (twN - 6f) / m) : pxN; if (c >= pxN * .7f) pxUno = Math.Min(pxUno, c); }
                }
                for (int i = 0; i < qt.Length; i++)
                {
                    float y = arriba + i * (alto + hueco);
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
                    using (Rocola.Nativo.Letra justa = Rocola.Nativo.Letra.EnPixeles(familia, pxUno, true))
                        PintaTextoMovil(g, ajuste, false, false, como, justa, blanco, new RectangleF(tx, ty, tw, a1), line);
                    string min = extra != null ? TextoMinutosCola(extra, i) : "";
                    if (i == 0 && RocolaOsViva.Relevo && RocolaOsVs.YaCasi) min = "¡ya casi!";
                    float wm = min.Length > 0 ? TextoGdiPlus.Mide(min, artista, ajuste, SizeF.Empty, null).Width + 4f : 0f;
                    if (wm == 0f || tw - wm - 8f >= 90f)
                        PintaTextoMovil(g, ajuste, false, false, qa != null && i < qa.Length ? qa[i] ?? "" : "", artista, tenue, new RectangleF(tx, ty + a1, tw - wm - (wm > 0 ? 8f : 0f), a2), line);
                    if (wm > 0) TextoGdiPlus.Escribe(g, min, artista, ajuste, azul, new RectangleF(r.Right - 14 - wm, ty + a1, wm + 2, a2), line, false, false);
                }
            }
            return true;
        }

        // de cuatro a doce en la fila: el numero va sobre la esquina de la portada, y todo el ancho queda para el nombre
        private static bool RocolaOsRep59Muchas(SKCanvas g, bool suave, AjusteLetra ajuste, int w, int h, string[] qt, string[] qa, SKBitmap[] covers, ReposoGrande extra, SKPaint blanco, SKPaint tenue, SKPaint color, FormatoTexto line)
        {
            float x, y, cw, alto, s = RocolaOsRep59.Escala(h) / 1.25f; RocolaOsRep59.Celda(w, h, qt.Length, 0, out x, out y, out cw, out alto);
            if (alto < 26f) return false;
            float pxN = (float)Math.Round(Math.Min(25f * s, 5f * s + alto * .27f)), pxA = (float)Math.Round(Math.Min(19f * s, 5f * s + alto * .19f)), bola = Math.Min(26f * s, alto * .44f);
            string familia = Letras.Resuelve("Trebuchet MS");
            using (Rocola.Nativo.Letra artista = Rocola.Nativo.Letra.EnPixeles(familia, pxA, true))
            using (Rocola.Nativo.Letra numero = Rocola.Nativo.Letra.EnPixeles(familia, bola * .56f, true))
            using (SKPaint tarjeta = new SKPaint { IsAntialias = true, Color = new SKColor(40, 56, 58, 135) })
            using (SKPaint fondo = new SKPaint { IsAntialias = true, Color = new SKColor(22, 27, 30, 235) })
            using (SKPaint limon = new SKPaint { Color = new SKColor(213, 236, 140) })
            using (SKPaint azul = new SKPaint { Color = new SKColor(155, 208, 255) })
            {
                FormatoTexto centro = new FormatoTexto(); centro.Horizontal = Alinea.Centro; centro.Vertical = Alinea.Centro; centro.Banderas = BanderasTexto.SinPartir;
                float pxUno = pxN;   // un solo tamano para todas las casillas, hasta un 74 % (si alguna ni asi cabe, todas al 74 % y esa desliza)
                using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(familia, pxN, true))
                {
                    float twN = cw - (5 + (alto - 10f) + bola * .38f + 2f * s) - 5f;
                    for (int i = 0; i < qt.Length; i++) { float m = TextoGdiPlus.Mide(RocolaOsRep59SinCero(qt[i] ?? ""), f, ajuste, SizeF.Empty, null).Width; float c = m > twN - 3f ? (float)Math.Floor(pxN * (twN - 4f) / m) : pxN; pxUno = Math.Min(pxUno, Math.Max(c, (float)Math.Floor(pxN * .74f))); }
                }
                for (int i = 0; i < qt.Length; i++)
                {
                    RocolaOsRep59.Celda(w, h, qt.Length, i, out x, out y, out cw, out alto);
                    g.DrawRoundRect(new SKRect(x, y, x + cw, y + alto), 8, 8, tarjeta);
                    float lado = alto - 10f;
                    if (covers != null && i < covers.Length && covers[i] != null) Imagenes.Pinta(g, covers[i], new SKRect(0, 0, covers[i].Width, covers[i].Height), new SKRect(x + 5, y + 5, x + 5 + lado, y + 5 + lado), Filtro.Bilineal, false, false);
                    else g.DrawRect(x + 5, y + 5, lado, lado, color);
                    float bx = x + 5 + lado - bola * .62f, by = y + 5 + lado - bola * .62f;
                    g.DrawCircle(bx + bola * .5f, by + bola * .5f, bola * .5f, fondo);
                    TextoGdiPlus.Escribe(g, (i + 1).ToString(), numero, ajuste, limon, new RectangleF(bx - 4, by - 4, bola + 8, bola + 8), centro, false, false);
                    float tx = bx + bola + 2f * s, tw = x + cw - tx - 5f;
                    string como = RocolaOsRep59SinCero(qt[i] ?? "");
                    float a2 = artista.AltoRenglon + 2f;
                    using (Rocola.Nativo.Letra nombre = Rocola.Nativo.Letra.EnPixeles(familia, pxUno, true))
                    {
                        float a1 = nombre.AltoRenglon + 1f, ty = y + (alto - a1 - a2) * .5f;
                        PintaTextoMovil(g, ajuste, false, false, como, nombre, blanco, new RectangleF(tx, ty, tw, a1), line);
                        string min = extra != null ? TextoMinutosCola(extra, i) : "", quien = qa != null && i < qa.Length ? qa[i] ?? "" : "";
                        float wm = min.Length > 0 ? TextoGdiPlus.Mide(min, artista, ajuste, SizeF.Empty, null).Width + 2f : 0f;
                        bool ambos = wm > 0f && tw - wm - 6f >= 90f;   // angosta: solo los minutos (una ventanita de artista no se lee)
                        if (wm > 0f) TextoGdiPlus.Escribe(g, min, artista, ajuste, azul, new RectangleF(ambos ? tx + tw - wm : tx, ty + a1, wm + 4f, a2), line, false, false);
                        if (ambos || wm == 0f) PintaTextoMovil(g, ajuste, false, false, quien, artista, tenue, new RectangleF(tx, ty + a1, ambos ? tw - wm - 6f : tw, a2), line);
                    }
                }
            }
            return true;
        }
    }
}
