// «NO ME ACUERDO QUIEN CANTA»: EL DIBUJO (la maqueta aprobada; las cuentas en RocolaOs.Adivina.cs y los botones en RocolaOs.AdivinaPantalla.cs).
// Cada pantalla se hornea UNA vez sin la eleccion (la base, en un hilo de fondo) y al mover la eleccion solo se copia y se le pinta encima
// lo elegido. Nada se dibuja por cuadro.
using System;
using System.Collections.Generic;
using System.Drawing;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    // lo que dice una pantalla (solo datos: se arma en el hilo de la pantalla y se dibuja en el de fondo)
    internal sealed class RocolaOsAdvVista
    {
        internal const int Preguntas = 1, Ocho = 2, Rendida = 3, Acierto = 4;
        internal int Tipo;
        internal string Arriba = "", Titulo = "", Rojo = "regresar";
        internal string[] Opciones = new string[0];        // preguntas y rendida
        internal float Cerca;
        internal string[] Nombres, Canciones;              // las 8 portadas
        internal Color[] Colores;
        internal SKBitmap[] Portadas;                      // chicas, del tamano de su casilla (la del acierto, una sola)
        // ya horneada (Base) y, guardada para volver, con su marca (Listo). Todo es suyo: Suelta() lo libera
        internal SKBitmap Base, Listo; internal int ListoSel; internal bool Soltada;
        internal void Suelta()
        {
            lock (this)
            {
                if (Soltada) return;
                Soltada = true;
                if (Base != null) Base.Dispose();
                if (Listo != null) Listo.Dispose();
                if (Portadas != null) foreach (SKBitmap p in Portadas) if (p != null) p.Dispose();
                Base = null; Listo = null; Portadas = null;
            }
        }
    }

    public partial class Form1
    {
        // donde va el globo de cada tipo de pantalla (0 = el de siempre)
        internal static Rectangle RocolaOsAdvRect(int w, int h, int tipo)
        {
            int margen = Math.Min(20, Math.Max(2, w / 40));
            int reserva = Math.Min(132, Math.Max(48, (int)(h * .11f)));
            // (las 8 a 1024x768: la barra de abajo mide mas que la reserva)
            if (tipo == 2) return new Rectangle(margen / 2, margen / 2, Math.Max(1, w - margen), Math.Max(1, h - (h <= 800 ? Math.Max(reserva, (int)(h * .135f)) : reserva) - margen / 2));
            int x = (int)(w * .34f), y = Math.Max(8, (int)(h * .07f));
            // (a 1024x768 tapaba la orilla de «En cola» y «Creditos»: la misma reserva de abajo que las 8)
            if (h <= 800) reserva = Math.Max(reserva, (int)(h * .135f));
            return new Rectangle(x, y, Math.Max(1, Math.Min(1120, w - x - margen)), Math.Max(1, Math.Min(900, Math.Min((int)(h * .82f), h - y - reserva))));
        }

        // la estrella chica de las 8 portadas: arriba a la izquierda del panel
        internal static PointF RocolaOsAdvEstrellaCentro(int w, int h)
        { Rectangle r = RocolaOsAdvRect(w, h, 2); float rad = RocolaOsAdvEstrellaRadio(w, h); return new PointF(r.Left + rad * 2.35f, r.Top + r.Height * .075f); }
        internal static float RocolaOsAdvEstrellaRadio(int w, int h) { return RocolaOsAdvRect(w, h, 2).Height * .036f; }

        private static readonly Color advAzul = Color.FromArgb(150, 215, 255), advBlanco = Color.FromArgb(246, 248, 255), advVerde = Color.FromArgb(70, 200, 105),
            advRojo = Color.FromArgb(228, 72, 72), advTenue = Color.FromArgb(185, 206, 234);

        // ---------------- texto
        private static Rocola.Nativo.Letra AdvLetra(float px) { return Rocola.Nativo.Letra.EnPixeles(Letras.Resuelve("Trebuchet MS"), Math.Max(10f, px), true); }

        // un renglon que se achica hasta caber
        private static void AdvTexto(SKCanvas g, string t, float px, Color c, RectangleF r, bool centro = false)
        {
            FormatoTexto f = new FormatoTexto(); f.Vertical = Alinea.Centro; f.Horizontal = centro ? Alinea.Centro : Alinea.Cerca; f.Banderas = BanderasTexto.SinPartir;
            Rocola.Nativo.Letra l = AdvLetra(px);
            try
            {
                float ancho = TextoGdiPlus.Mide(t, l, AjusteLetra.Suave, SizeF.Empty, f).Width;
                if (ancho > r.Width) { l.Dispose(); l = AdvLetra(px * r.Width / ancho * .97f); }
                using (SKPaint p = new SKPaint { Color = c.Sk() }) TextoGdiPlus.Escribe(g, t, l, AjusteLetra.Suave, p, r, f, false, false);
            }
            finally { l.Dispose(); }
        }

        // hasta 'max' renglones centrados; devuelve cuantos salieron
        private static int AdvParrafo(SKCanvas g, string t, float px, Color c, float x, float y, float ancho, int max, bool centro)
        {
            string[] l = RocolaOsLetraHornea.Parte(t, px, (int)ancho);
            while (l.Length > max && px > 12) { px -= 2; l = RocolaOsLetraHornea.Parte(t, px, (int)ancho); }
            int n = Math.Min(max, l.Length);
            for (int i = 0; i < n; i++) AdvTexto(g, l[i], px, c, new RectangleF(x, y + i * px * 1.18f, ancho, px * 1.3f), centro);
            return n;
        }

        // ---------------- piezas
        private static void AdvGlobo(SKCanvas g, int w, int h, bool cola)
        {
            using (SKPath borde = cola ? AsistenteGloboCamino(w, h) : ContornoRedondo(new Rectangle(2, 2, w - 4, h - 4), Math.Min(34, h / 16)))
            using (SKShader degradado = DegradadoV(new Rectangle(0, 0, w, h), Color.FromArgb(252, 24, 42, 74), Color.FromArgb(248, 10, 18, 37), false))
            using (SKPaint vidrio = new SKPaint { Shader = degradado })
            using (SKPaint halo = new SKPaint { Color = Color.FromArgb(35, 101, 206, 255).Sk(), StrokeWidth = 5f })
            using (SKPaint brillo = new SKPaint { Color = Color.FromArgb(220, 142, 215, 255).Sk(), StrokeWidth = 1.8f })
            { Pixel.Traza(g, borde, halo, true, false, false); Pixel.Rellena(g, borde, vidrio, true, false, false); Pixel.Traza(g, borde, brillo, true, false, false); }
        }

        private static void AdvCaja(SKCanvas g, Rectangle r, bool elegida)
        {
            using (SKPath camino = ContornoRedondo(r, Math.Min(14, r.Height / 3)))
            using (SKPaint relleno = new SKPaint { Color = (elegida ? Color.FromArgb(255, 42, 87, 130) : Color.FromArgb(190, 28, 42, 68)).Sk() })
            using (SKPaint contorno = new SKPaint { Color = (elegida ? Color.FromArgb(150, 235, 188) : Color.FromArgb(90, 113, 150)).Sk(), StrokeWidth = elegida ? 3f : 1.2f })
            { Pixel.Rellena(g, camino, relleno, true, false, false); Pixel.Traza(g, camino, contorno, true, false, false); }
        }

        private static void AdvBola(SKCanvas g, float x, float cy, float d) { CtrlDot(g, true, AjusteLetra.Suave, false, false, x, (int)cy, (int)d, advVerde); }

        // una opcion de la lista (preguntas y rendida): la elegida lleva su bola verde
        private static void AdvOpcion(SKCanvas g, Rectangle r, string texto, bool elegida, bool tenue)
        {
            AdvCaja(g, r, elegida);
            float bola = r.Height * .52f;
            AdvTexto(g, texto, Math.Min(r.Height * .48f, r.Width * .06f), tenue && !elegida ? advTenue : advBlanco, new RectangleF(r.Left + 16, r.Top, r.Width - 32 - (elegida ? bola + 10 : 0), r.Height));
            if (elegida) AdvBola(g, r.Right - bola - 14, r.Top + r.Height / 2f, bola);
        }

        private static void AdvPie(SKCanvas g, int w, int h, string verde, string rojo, bool centrado)
        {
            float px = Math.Max(13, Math.Min(22, h * .026f));
            int d = (int)(px * 1.15f), cy = (int)(h * .945f);
            float total;
            using (Rocola.Nativo.Letra l = AdvLetra(px))
            {
                FormatoTexto f = new FormatoTexto(); f.Banderas = BanderasTexto.SinPartir;
                total = TextoGdiPlus.Mide("moverte" + verde + rojo, l, AjusteLetra.Suave, SizeF.Empty, f).Width + d * 3.2f + 3 * d + 30;
                float x = centrado ? Math.Max(10, (w - total) / 2) : AsistenteGloboMargen(w);
                RocolaOsCruz(g, x, cy, d * 1.2f); x += d * 1.2f + 8;
                x = CtrlTxt(g, true, AjusteLetra.Suave, false, false, l, "moverte", x, cy, advAzul) + d;
                x = CtrlDot(g, true, AjusteLetra.Suave, false, false, x, cy, d, advVerde) + 6;
                x = CtrlTxt(g, true, AjusteLetra.Suave, false, false, l, verde, x, cy, advAzul) + d;
                x = CtrlDot(g, true, AjusteLetra.Suave, false, false, x, cy, d, advRojo) + 6;
                CtrlTxt(g, true, AjusteLetra.Suave, false, false, l, rojo, x, cy, advAzul);
            }
        }

        // ---------------- donde va cada opcion (coordenadas del globo)
        internal static Rectangle AdvOpcionRect(RocolaOsAdvVista v, int w, int h, int i)
        {
            int x = AsistenteGloboMargen(w), ancho = w - x - Math.Max(12, w / 30);
            if (v.Tipo == RocolaOsAdvVista.Rendida) return new Rectangle(x, (int)(h * (.56f + i * .14f)), ancho, (int)(h * .115f));
            // con pocas opciones se reparten y son mas altas; con 8, como en la maqueta
            float paso = Math.Min(.105f, .664f / Math.Max(1, v.Opciones.Length));
            return new Rectangle(x, (int)(h * (.175f + i * paso)), ancho, (int)(h * (paso - .009f)));
        }

        // las 8 portadas: dos renglones de cuatro; i = 8 (o el numero de portadas) es «Ninguno de estos»
        internal static Rectangle AdvCartaRect(int w, int h, int i, int cuantas)
        {
            int m = Math.Max(10, w / 60), hueco = Math.Max(8, w / 100), cw = (w - 2 * m - 3 * hueco) / 4;
            if (i >= cuantas) return new Rectangle(m, (int)(h * .83f), w - 2 * m, (int)(h * .072f));
            int y0 = (int)(h * .155f), ch = ((int)(h * .815f) - y0 - hueco) / 2;
            return new Rectangle(m + (i % 4) * (cw + hueco), y0 + (i / 4) * (ch + hueco), cw, ch);
        }

        // el lado de la portada en su casilla
        internal static int AdvTapaLado(int w, int h)
        {
            Rectangle r = AdvCartaRect(w, h, 0, 8);
            float pxN = Math.Max(14, h * .029f), pxC = Math.Max(12, h * .023f);
            return (int)Math.Max(40, Math.Min(r.Width - 24, r.Height - (pxN * 2.4f + pxC * 1.35f) - 22));
        }

        // la cancion: en los renglones que deje libres el nombre; si aun no cabe sin quedar ilegible, se corta con puntos suspensivos
        private static void AdvCancion(SKCanvas g, string t, float px, float x, float y, float ancho, int max)
        {
            float chica = Math.Max(11, px * .82f);
            string[] l = RocolaOsLetraHornea.Parte(t, px, (int)ancho);
            if (l.Length > max) { px = chica; l = RocolaOsLetraHornea.Parte(t, px, (int)ancho); }
            int n = Math.Min(max, l.Length);
            if (l.Length > n) l[n - 1] = l[n - 1].TrimEnd(' ', ',') + "…";
            for (int i = 0; i < n; i++) AdvTexto(g, l[i], px, advAzul, new RectangleF(x, y + i * px * 1.14f, ancho, px * 1.3f), true);
        }

        private static void AdvPortada(SKCanvas g, SKBitmap p, Rectangle tapa)
        {
            using (SKPaint sp = new SKPaint { IsAntialias = true })
            using (SKImage img = SKImage.FromBitmap(p))
                g.DrawImage(img, new SKRect(tapa.Left, tapa.Top, tapa.Right, tapa.Bottom), advSuave, sp);
        }

        private static void AdvCarta(SKCanvas g, RocolaOsAdvVista v, int w, int h, int i, bool elegida)
        {
            Rectangle r = AdvCartaRect(w, h, i, v.Nombres.Length);
            AdvCaja(g, r, elegida);
            float pxN = Math.Max(14, h * .029f), pxC = Math.Max(12, h * .023f);
            int lado = AdvTapaLado(w, h);
            Rectangle tapa = new Rectangle(r.Left + (r.Width - lado) / 2, r.Top + 8, lado, lado);
            SKBitmap p = v.Portadas[i];
            if (p != null) AdvPortada(g, p, tapa);
            float y = tapa.Bottom + 4;
            int lineas = AdvParrafo(g, v.Nombres[i], pxN, advBlanco, r.Left + 6, y, r.Width - 12, 2, true);
            y += lineas * pxN * 1.18f + 3;
            if (v.Canciones[i].Length > 0) AdvCancion(g, v.Canciones[i], pxC, r.Left + 6, y, r.Width - 12, lineas > 1 ? 1 : 2);
            if (elegida) AdvBola(g, r.Right - pxN * 1.3f - 8, r.Top + pxN * .95f, pxN * 1.3f);
        }

        private static void AdvNinguno(SKCanvas g, RocolaOsAdvVista v, int w, int h, bool elegida)
        {
            Rectangle r = AdvCartaRect(w, h, v.Nombres.Length, v.Nombres.Length);
            AdvCaja(g, r, elegida);
            AdvTexto(g, "Ninguno de estos", r.Height * .5f, elegida ? advBlanco : advTenue, r, true);
            if (elegida) AdvBola(g, r.Right - r.Height * .55f - 16, r.Top + r.Height / 2f, r.Height * .55f);
        }

        // ---------------- la pantalla sin la eleccion
        internal static SKBitmap RocolaOsAdvHornea(RocolaOsAdvVista v, int w, int h)
        {
            w = Math.Max(1, w); h = Math.Max(1, h);
            SKBitmap bmp = Mapas.Nuevo(w, h);
            using (SKCanvas g = new SKCanvas(bmp))
            {
                g.Clear(Color.Transparent.Sk());
                if (v.Tipo == RocolaOsAdvVista.Ocho)
                {
                    AdvGlobo(g, w, h, false);
                    float xt = RocolaOsAdvEstrellaRadio(w, h) * 4.9f + 30;
                    // (la ventana de la estrella chica queda a la izquierda del titulo)
                    AdvTexto(g, v.Titulo, h * .052f, advBlanco, new RectangleF(xt, h * .025f, w - xt - 20, h * .065f));
                    AdvTexto(g, v.Arriba, h * .030f, advTenue, new RectangleF(xt, h * .092f, w - xt - 20, h * .045f));
                    for (int i = 0; i < v.Nombres.Length; i++) AdvCarta(g, v, w, h, i, false);
                    AdvNinguno(g, v, w, h, false);
                    AdvPie(g, w, h, "elegir", v.Rojo, true);
                    return bmp;
                }
                AdvGlobo(g, w, h, true);
                int x = AsistenteGloboMargen(w), tw = w - x - Math.Max(12, w / 30);
                if (v.Tipo == RocolaOsAdvVista.Acierto)
                {
                    AdvTexto(g, v.Arriba, h * .050f, advAzul, new RectangleF(x, h * .07f, tw, h * .08f));
                    int n = AdvParrafo(g, v.Titulo, h * .085f, advBlanco, x, h * .17f, tw, 2, false);
                    if (v.Portadas != null)
                    {
                        float yp = h * .19f + n * h * .085f * 1.18f;
                        int lado = (int)Math.Min(h * .93f - yp, Math.Min(tw, v.Portadas[0].Width * 1.6f));
                        AdvPortada(g, v.Portadas[0], new Rectangle(x + (tw - lado) / 2, (int)yp, lado, lado));
                    }
                    return bmp;
                }
                AdvTexto(g, v.Arriba, h * .032f, advAzul, new RectangleF(x, h * .028f, tw, h * .046f));
                AdvTexto(g, v.Titulo, h * (v.Tipo == RocolaOsAdvVista.Rendida ? .08f : .060f), advBlanco, new RectangleF(x, h * .075f, tw, h * .09f));
                if (v.Tipo == RocolaOsAdvVista.Rendida)
                {
                    AdvParrafo(g, "Si lo encuentras en el buscador, me lo aprendo para la próxima.", h * .048f, advTenue, x, h * .25f, tw, 4, false);
                    for (int i = 0; i < v.Opciones.Length; i++) AdvOpcion(g, AdvOpcionRect(v, w, h, i), v.Opciones[i], false, false);
                }
                else
                {
                    for (int i = 0; i < v.Opciones.Length; i++) AdvOpcion(g, AdvOpcionRect(v, w, h, i), v.Opciones[i], false, i == v.Opciones.Length - 1);
                    float px = h * .026f, y = h * .865f;
                    AdvTexto(g, "Qué tan cerca voy", px, advTenue, new RectangleF(x, y - px, tw * .34f, px * 2));
                    float bx = x + tw * .36f, bw = tw * .64f, bh = Math.Max(8, h * .014f);
                    using (SKPaint fondo = new SKPaint { Color = new SKColor(43, 58, 100), IsAntialias = true }) g.DrawRoundRect(new SKRect(bx, y - bh / 2, bx + bw, y + bh / 2), bh / 2, bh / 2, fondo);
                    float lleno = Math.Max(bh, bw * v.Cerca);
                    using (SKShader sh = SKShader.CreateLinearGradient(new SKPoint(bx, 0), new SKPoint(bx + bw, 0), new[] { new SKColor(122, 112, 255), new SKColor(120, 230, 255) }, SKShaderTileMode.Clamp))
                    using (SKPaint p = new SKPaint { Shader = sh, IsAntialias = true }) g.DrawRoundRect(new SKRect(bx, y - bh / 2, bx + lleno, y + bh / 2), bh / 2, bh / 2, p);
                }
                AdvPie(g, w, h, "elegir", v.Rojo, false);
            }
            return bmp;
        }

        // (SKBitmap.Copy() deja la copia sin soltar hasta que pase la limpieza de .NET: 4 MB por cada cambio de opcion)
        private static SKBitmap AdvCopia(SKBitmap b) { return Mapas.Copia(b, new Rectangle(0, 0, b.Width, b.Height)); }

        // la base mas lo elegido (en el hilo de la pantalla)
        internal static SKBitmap RocolaOsAdvCompon(RocolaOsAdvVista v, SKBitmap baseBmp, int sel)
        {
            SKBitmap bmp = AdvCopia(baseBmp);
            int w = bmp.Width, h = bmp.Height;
            using (SKCanvas g = new SKCanvas(bmp))
            {
                if (v.Tipo == RocolaOsAdvVista.Ocho)
                {
                    if (sel >= v.Nombres.Length) AdvNinguno(g, v, w, h, true); else AdvCarta(g, v, w, h, sel, true);
                }
                else if (v.Tipo != RocolaOsAdvVista.Acierto && sel >= 0 && sel < v.Opciones.Length)
                    AdvOpcion(g, AdvOpcionRect(v, w, h, sel), v.Opciones[sel], true, false);
            }
            return bmp;
        }
    }
}
