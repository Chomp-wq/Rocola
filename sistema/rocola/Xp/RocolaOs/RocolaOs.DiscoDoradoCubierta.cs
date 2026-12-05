// EL DISCO DORADO, SU PORTADA Y SU HALO (buscador nuevo, encargo D; REDISENO_BUSCADOR/PROPUESTA.md, V5; la maqueta: «A · Disco de oro»).
//   - LA PORTADA es un dibujo del programa con Skia, no una foto: fondo casi negro calido, un disco de vinilo DORADO (surcos finos, reflejos
//     en abanico de dorado claro a oscuro, etiqueta clara con su agujero) y una cinta dorada en el tercio de abajo que dice «LO MEJOR». Es la
//     misma para todos los artistas: se hornea UNA vez (un PNG de 512 x 512 en /run/rocola-xp/disco-dorado/) y todos los discos dorados
//     apuntan a ese archivo; XP la lee como cualquier portada (la casilla, la ficha, el cubo del disco abierto).
//   - EL HALO (g672): un resplandor dorado que late despacio (2,8 s) detras de la primera casilla de la pared, mas fuerte con ella elegida, y
//     cada 3,6 s un destello pequeno que la cruza de izquierda a derecha. Salen de los halos de GPU que ya existen (FillUiGlows: quads
//     aditivos): ninguna textura nueva por cuadro. Solo con la pared a la vista (no con el buscador, un disco abierto, la atraccion ni
//     mientras la pagina se desliza).
using System;
using System.Drawing;
using System.IO;
using SkiaSharp;
using Rocola.Nativo;

namespace Rocola
{
    public partial class Form1
    {
        private const string RocolaOsDoradoArchivo = "lo-mejor-v1.png";
        private const int RocolaOsDoradoLado = 512;
        private static readonly object rocolaOsDoradoCerrojo = new object();

        // la ruta de la portada dorada (se hornea la primera vez; null si no se pudo: el disco queda sin portada, como uno sin foto)
        private string RocolaOsDoradoPortada()
        {
            lock (rocolaOsDoradoCerrojo)
            {
                string dir = RocolaOs.Run("rocola-xp/disco-dorado"), ruta = Path.Combine(dir, RocolaOsDoradoArchivo);
                try
                {
                    if (File.Exists(ruta)) return ruta;
                    Directory.CreateDirectory(dir);
                    long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    string tmp = ruta + ".t";
                    using (SKBitmap b = RocolaOsDoradoHornea(RocolaOsDoradoLado, FamiliaUi()))
                    using (SKImage im = SKImage.FromBitmap(b))
                    using (SKData d = im.Encode(SKEncodedImageFormat.Png, 100))
                    using (FileStream fs = new FileStream(tmp, FileMode.Create, FileAccess.Write))
                        d.SaveTo(fs);
                    File.Move(tmp, ruta);
                    RocolaOs.Apunta("disco_dorado", "la portada dorada horneada una vez (" + RocolaOsDoradoLado + "x" + RocolaOsDoradoLado + ", " +
                        ((System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " ms)");
                    return ruta;
                }
                catch (Exception ex) { RocolaOs.Falla("disco_dorado", "hornear la portada dorada", ex); return null; }
            }
        }

        // el dibujo (publico para las pruebas: el mismo con cualquier lado)
        internal static SKBitmap RocolaOsDoradoHornea(int s, string familia)
        {
            SKBitmap bmp = Mapas.Nuevo(s, s);
            using (SKCanvas g = new SKCanvas(bmp))
            {
                float u = s / 190f;                                  // la maqueta es de 190 px: sus medidas, a escala
                g.Clear(new SKColor(0x2a, 0x1e, 0x05));
                float cx = s / 2f, cy = s / 2f, R = s / 2f - 9f * u;
                SKColor[] conico = {
                    new SKColor(0xb8, 0x86, 0x0b), new SKColor(0xff, 0xf1, 0xb8), new SKColor(0xe0, 0xa9, 0x1e), new SKColor(0x8a, 0x64, 0x10),
                    new SKColor(0xf4, 0xc5, 0x42), new SKColor(0xff, 0xf6, 0xcf), new SKColor(0xb8, 0x86, 0x0b), new SKColor(0xf4, 0xc5, 0x42),
                    new SKColor(0x8a, 0x64, 0x10), new SKColor(0xff, 0xf1, 0xb8), new SKColor(0xb8, 0x86, 0x0b) };
                float[] pos = new float[conico.Length];
                for (int i = 0; i < pos.Length; i++) pos[i] = i / (float)(pos.Length - 1);
                // 1) el vinilo: el abanico de reflejos dorados (conico, girado 20 grados como el de la maqueta)
                g.Save(); g.RotateDegrees(20f, cx, cy);
                using (SKPaint p = new SKPaint { IsAntialias = true, Shader = SKShader.CreateSweepGradient(new SKPoint(cx, cy), conico, pos) })
                    g.DrawCircle(cx, cy, R, p);
                g.Restore();
                // 2) los surcos: anillos finos y oscuros cada 3 px de la maqueta
                using (SKPaint p = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(1f, u), Color = new SKColor(120, 80, 0, 90) })
                    for (float r = R * 0.40f; r < R - u; r += 3f * u) g.DrawCircle(cx, cy, r, p);
                // 3) dos destellos blancos en abanico, opuestos (el brillo de un disco que gira)
                using (SKPaint p = new SKPaint { IsAntialias = true })
                {
                    SKColor[] haz = { new SKColor(255, 255, 255, 0), new SKColor(255, 255, 255, 120), new SKColor(255, 255, 255, 0), new SKColor(255, 255, 255, 0),
                        new SKColor(255, 255, 255, 90), new SKColor(255, 255, 255, 0), new SKColor(255, 255, 255, 0) };
                    float[] ph = { 0f, 0.09f, 0.18f, 0.5f, 0.59f, 0.68f, 1f };
                    p.Shader = SKShader.CreateSweepGradient(new SKPoint(cx, cy), haz, ph);
                    g.Save(); g.RotateDegrees(-58f, cx, cy);
                    g.DrawCircle(cx, cy, R, p);
                    g.Restore();
                }
                // 4) el borde del vinilo
                using (SKPaint p = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(1f, 1.5f * u), Color = new SKColor(0x6b, 0x4a, 0x00, 200) })
                    g.DrawCircle(cx, cy, R, p);
                // 5) la etiqueta clara y su agujero
                using (SKPaint p = new SKPaint { IsAntialias = true, Color = new SKColor(0xff, 0xf1, 0xb8) }) g.DrawCircle(cx, cy, R * 0.382f, p);
                using (SKPaint p = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(1f, u), Color = new SKColor(0xb8, 0x86, 0x0b, 170) })
                    g.DrawCircle(cx, cy, R * 0.382f - Math.Max(1f, u), p);
                using (SKPaint p = new SKPaint { IsAntialias = true, Color = new SKColor(0x2a, 0x1e, 0x05) }) g.DrawCircle(cx, cy, R * 0.085f, p);
                // 6) la cinta: «LO MEJOR» en el tercio de abajo (de lado a lado, con su sombra)
                float alto = 22f * u * 1.1f, base_ = s - 36f * u - alto;
                RectangleF cinta = new RectangleF(0, base_, s, alto);
                using (SKPaint p = new SKPaint { IsAntialias = true, Color = new SKColor(0, 0, 0, 120) })
                    g.DrawRect(new SKRect(0, cinta.Top + 2f * u, s, cinta.Bottom + 4f * u), p);
                using (SKPaint p = new SKPaint { IsAntialias = true })
                {
                    p.Shader = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(s, 0),
                        new[] { new SKColor(0x8a, 0x64, 0x10), new SKColor(0xf4, 0xc5, 0x42), new SKColor(0xff, 0xf1, 0xb8), new SKColor(0xf4, 0xc5, 0x42), new SKColor(0x8a, 0x64, 0x10) },
                        new[] { 0f, 0.3f, 0.5f, 0.7f, 1f }, SKShaderTileMode.Clamp);
                    g.DrawRect(new SKRect(0, cinta.Top, s, cinta.Bottom), p);
                }
                using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(familia ?? "", Math.Max(8f, 15f * u), true))
                using (SKPaint b = new SKPaint { IsAntialias = true, Color = new SKColor(0x3d, 0x2a, 0x00) })
                {
                    FormatoTexto sf = new FormatoTexto();
                    sf.Horizontal = Alinea.Centro; sf.Vertical = Alinea.Centro;
                    sf.Banderas = BanderasTexto.SinPartir; sf.Corte = CorteTexto.PuntosPorLetra;
                    TextoGdiPlus.Escribe(g, "LO MEJOR", f, AjusteLetra.SuaveAjustada, b, cinta, sf);
                }
            }
            return bmp;
        }

        // ================================================================= el halo (g672) ================================================

        // el sitio de la primera casilla de la pared en coordenadas de pantalla (la casilla del disco dorado), si se ve quieta
        private partial class AlbumView
        {
            internal bool RocolaOsCasillaUno(out RectangleF r)
            {
                r = RectangleF.Empty;
                if (Page == null || Page.Count == 0 || Sliding) return false;
                int w = Width, h = Height;
                if (w < 8 || h < 8 || w / Cols < 4 || h / Rows < 4) return false;
                Rectangle area, lbl; Geometry(w, h, 0, out area, out lbl);
                if (area.Width < 8 || area.Height < 8) return false;
                r = new RectangleF(Left + area.X, Top + area.Y, area.Width, area.Height);
                return true;
            }
        }

        // g672 (Form1.Video.cs, FillUiGlows, justo antes de los halos de la guia del rojo). El AURA no sale de aqui (los halos de FillUiGlows se pintan
        // ENCIMA de las casillas y lavarian la portada): aqui se calcula donde esta la casilla y cuanta luz toca, y el panel la pinta DETRAS de la rejilla
        // en el cuadro siguiente (g674, RocolaOsDoradoAuraPinta); la elegida tine de dorado su contorno (g675). Lo unico que sale aqui, encima, es el
        // destello que la cruza cada 3,6 s, muy tenue. Devuelve cuantos halos hay ya
        private int RocolaOsDoradoHalos(GpuPanel.UiGlow[] buf, int n)
        {
            RocolaOsDoradoAuraDatos.Has = false; RocolaOsDoradoAuraDatos.Tinte = false;
            if (buf == null || n + 1 > buf.Length || !RocolaOsDoradoVa) return n;
            if (searchOpen || attractOn || albumView == null || !albumView.Visible || (panelSongs != null && panelSongs.Visible)) return n;
            if (currentLetter != RocolaOsSpotifyParedMarca || rocolaOsSpPared == null) return n;
            System.Collections.Generic.List<Album> pag = albumView.Page;
            if (pag == null || pag.Count == 0 || !RocolaOsDoradoEs(pag[0])) return n;
            RectangleF r;
            if (!albumView.RocolaOsCasillaUno(out r)) return n;
            long t = Environment.TickCount64;
            double late = 0.5 + 0.5 * Math.Sin(t * (2 * Math.PI / 2800.0));     // 2,8 s
            bool elegida = albumView.Selected == 0;
            float margen = Math.Max(34f, Math.Min(r.Width, r.Height) * 0.5f);          // hasta donde llega la luz fuera de la casilla
            float sube = margen * 0.32f;                                               // por abajo llega menos: el rotulo de la casilla (dorado sobre el cielo) tiene que leerse
            RocolaOsDoradoAuraDatos.Cx = r.Left + r.Width / 2f; RocolaOsDoradoAuraDatos.Cy = r.Top + r.Height / 2f - sube;
            RocolaOsDoradoAuraDatos.Rx = r.Width / 2f + margen; RocolaOsDoradoAuraDatos.Ry = r.Height / 2f + margen - sube;
            RocolaOsDoradoAuraDatos.Argb = (uint)Color.FromArgb((int)(elegida ? 225 + 30 * late : 165 + 90 * late), 255, 196, 52).ToArgb();
            RocolaOsDoradoAuraDatos.Has = true; RocolaOsDoradoAuraDatos.Tinte = elegida;
            double k = (t % 3600) / 3600.0;                                     // 3,6 s: el destello cruza en el primer 28 %
            if (k < 0.28)
            {
                double s = k / 0.28;
                buf[n].Cx = r.Left + (float)(r.Width * s); buf[n].Cy = r.Top + r.Height * 0.5f; buf[n].R = Math.Max(r.Width, r.Height) * 0.30f;
                buf[n].Argb = (uint)Color.FromArgb((int)(22 * Math.Sin(Math.PI * s)), 255, 244, 200).ToArgb(); n++;
            }
            return n;
        }

        // g679 (Form1.Vistas.cs, la lista del disco): el circulo del numero de cada fila en el disco dorado abierto: un disco de oro (degradado de
        // dorado claro a oscuro, borde claro); los numeros de XP van encima. Los demas discos, el circulo de XP
        private partial class SongListView
        {
            private SKBitmap rocolaOsDorCirc; private int rocolaOsDorLado;
            private SKBitmap RocolaOsDoradoCirculo(SKBitmap deXp)
            {
                if (!RocolaOsDoradoAbierto || deXp == null || deXp.Width < 6) return deXp;
                int w = deXp.Width, h = deXp.Height;
                if (rocolaOsDorCirc != null && rocolaOsDorLado == w * 4096 + h) return rocolaOsDorCirc;
                if (rocolaOsDorCirc != null) rocolaOsDorCirc.Dispose();
                SKBitmap b = Mapas.Nuevo(w, h);
                using (SKCanvas g = new SKCanvas(b))
                {
                    g.Clear(SKColors.Transparent);
                    float cx = w / 2f, cy = h / 2f, R = Math.Min(w, h) / 2f - 0.75f;
                    using (SKPaint p = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(0, h), new[] { new SKColor(0xf4, 0xc5, 0x42), new SKColor(0xb8, 0x86, 0x0b) }, null, SKShaderTileMode.Clamp) })
                        g.DrawCircle(cx, cy, R, p);
                    using (SKPaint p = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.2f, Color = new SKColor(0xff, 0xf1, 0xb8, 230) })
                        g.DrawCircle(cx, cy, R, p);
                }
                rocolaOsDorCirc = b; rocolaOsDorLado = w * 4096 + h;
                return b;
            }
            // g665 (Form1.Vistas.cs, PintaNumero): las cifras del numero de cada fila del disco dorado abierto, OSCURAS sobre su circulo de oro (la maqueta:
            // las claras de XP no se leian sobre el dorado). Solo las filas sin marca: una pedida o la que suena llevan su circulo y sus cifras de XP.
            // Se hornean una vez, con la misma letra que las de XP, y otra vez si XP rehace las suyas (cambio de medida)
            private SKBitmap[] rocolaOsDorDig, rocolaOsDorDigDe;
            private SKBitmap[] RocolaOsDoradoCifras(SKBitmap[] deXp, int marca)
            {
                if (marca != 0 || !RocolaOsDoradoAbierto || deXp == null || fNum == null) return deXp;
                if (rocolaOsDorDig == null || !ReferenceEquals(rocolaOsDorDigDe, deXp))
                {
                    try
                    {
                        SueltaBitmaps(ref rocolaOsDorDig);
                        int w, h; HorneaCifras(fNum, Color.FromArgb(0x3d, 0x2a, 0x00), out rocolaOsDorDig, out w, out h);
                        rocolaOsDorDigDe = deXp;
                    }
                    catch (Exception ex) { RocolaOs.Falla("disco_dorado", "hornear las cifras del disco dorado", ex); rocolaOsDorDig = null; rocolaOsDorDigDe = deXp; }
                }
                return rocolaOsDorDig ?? deXp;
            }
        }
    }

    // lo que el panel necesita para pintar el aura (lo escribe el hilo de la pantalla en FillUiGlows y lo lee al pintar la rejilla)
    internal static class RocolaOsDoradoAuraDatos
    {
        internal static volatile bool Has, Tinte;
        internal static float Cx, Cy, Rx, Ry;
        internal static uint Argb;
    }

    internal sealed partial class GpuPanel
    {
        // g674 (D3D9Star.cs, justo antes de la rejilla de discos): el AURA dorada del disco de la primera casilla, DETRAS de su portada (que queda nitida)
        // el aura se apaga con la casilla cuando Spotify no esta disponible (la dorada elegida es de Spotify)
        private static uint RocolaOsDoradoAlfa(uint argb)
        {
            float k = Form1.RocolaOsParedSelAlfa();
            if (k >= 0.999f) return argb;
            uint a = (uint)((argb >> 24) * k);
            return (argb & 0x00FFFFFFu) | (a << 24);
        }
        private void RocolaOsDoradoAuraPinta()
        {
            if (!RocolaOs.Activo || !RocolaOsDoradoAuraDatos.Has) return;
            // tres halos apilados (aditivos) de menor a mayor: una luz que se ve de lejos y se apaga fuera de la casilla, como una sombra de color
            stars.GlowBatchBegin(4);
            for (int i = 0; i < 4; i++)
            {
                float f = 1f - 0.17f * i;
                stars.GlowBatchAdd(RocolaOsDoradoAuraDatos.Cx, RocolaOsDoradoAuraDatos.Cy, RocolaOsDoradoAuraDatos.Rx * f, RocolaOsDoradoAuraDatos.Ry * f, RocolaOsDoradoAlfa(RocolaOsDoradoAuraDatos.Argb));
            }
            stars.GlowBatchEnd();
        }
        // g675 (D3D9Star.cs, el contorno de la casilla elegida): su color (blanco, el de XP); el de la casilla dorada elegida, dorado
        private static uint RocolaOsDoradoTinte() { return RocolaOs.Activo && RocolaOsDoradoAuraDatos.Tinte ? 0x00FFD257u : 0x00FFFFFFu; }
    }
}
