// (la 59, encargo USO) «IR A UNA LETRA» (menu del boton rojo, clave menu_rojo; maqueta r-letra): la reja de letras en grande sobre la
// pared. Flechas, VERDE va (una sola armada de pared) y ROJO regresa. Las letras sin artistas salen apagadas y el cursor las salta. Se quita
// sola a los 45 s, o con la atraccion, el buscador, un disco o un video. La imagen se hornea al abrir y al mover el cursor, no por cuadro; la
// pinta la tarjeta junto a lo de FV1 (RocolaOs.FvCola.cs).
using System;
using System.Collections.Generic;
using System.Drawing;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsLetras
    {
        internal static volatile bool Has;
        internal static SKBitmap Bmp;
        internal static int Ver;
        internal static float X, Y;
    }

    public partial class Form1
    {
        internal const int RocolaOsLetrasMs = 45000, RocolaOsLetrasPasoMs = 120, RocolaOsLetrasCols = 10;
        private bool rocolaOsLetrasOn;
        private int rocolaOsLetrasSel;
        private long rocolaOsLetrasActividad, rocolaOsLetrasPaso;
        private char[] rocolaOsReja;

        // ★ y A-Z con la Ñ; «#» (nombres que empiezan con numero) solo si hay alguno
        private char[] RocolaOsReja()
        {
            List<char> l = new List<char> { TopMark };
            foreach (char c in "ABCDEFGHIJKLMNÑOPQRSTUVWXYZ") l.Add(c);
            if (letterAvailable.Contains('#')) l.Add('#');
            if (letterAvailable.Contains(RocolaOsSpotifyMarca)) l.Add(RocolaOsSpotifyMarca);   // la letra de Spotify, si la pared la tiene
            return l.ToArray();
        }

        internal bool RocolaOsLetrasVale()
        {
            return rocolaOsLetrasOn && !searchOpen && !attractOn && !videoFull && !configMode && !libBuilding && !ajustesAbiertos
                && (!asistenteVisible || asistenteMision != 0) && panelSongs != null && !panelSongs.Visible;
        }

        private void RocolaOsLetrasAbre()
        {
            if (!RocolaOsParedSola()) return;
            rocolaOsReja = RocolaOsReja();
            rocolaOsLetrasSel = Array.IndexOf(rocolaOsReja, currentLetter);
            if (rocolaOsLetrasSel < 0 || !letterAvailable.Contains(currentLetter))
                rocolaOsLetrasSel = Array.FindIndex(rocolaOsReja, c => letterAvailable.Contains(c));
            if (rocolaOsLetrasSel < 0) return;
            rocolaOsLetrasOn = true;
            rocolaOsLetrasActividad = Environment.TickCount64;
            RocolaOsLetrasHornea();
            RocolaOsLetras.Has = true;
            asistentePanelLeccion = -1;   // la estrella (si guia) dice ahora como se usa la reja
        }

        private void RocolaOsLetrasCierra()
        {
            rocolaOsLetrasOn = false;
            RocolaOsLetras.Has = false;
            asistentePanelLeccion = -1;
        }

        private void RocolaOsRejaLatido()
        {
            if (rocolaOsLetrasOn && (!RocolaOsLetrasVale() || Environment.TickCount64 - rocolaOsLetrasActividad >= RocolaOsLetrasMs)) RocolaOsLetrasCierra();
        }

        // true = la tecla era del panel. La moneda, saltar y lo demas siguen su camino.
        private bool RocolaOsLetrasTecla(Tecla kc, bool repetida)
        {
            if (!rocolaOsLetrasOn) return false;
            if (!RocolaOsLetrasVale()) { RocolaOsLetrasCierra(); return false; }
            if (IsCoin(kc) || IsSkip(kc)) return false;
            bool izq = IsLeft(kc), der = IsRight(kc), arr = IsUp(kc), aba = IsDown(kc);
            if (!(izq || der || arr || aba || IsOK(kc) || IsBack(kc))) { RocolaOsLetrasCierra(); return false; }   // una tecla de servicio
            lastInput = DateTime.Now; lastInputTick = Environment.TickCount;
            rocolaOsLetrasActividad = Environment.TickCount64;
            if (asistenteVisible) asistenteActividadTick = Environment.TickCount;   // usando la reja, la estrella no se despide
            if (IsBack(kc)) { if (!repetida) RocolaOsLetrasCierra(); return true; }
            if (IsOK(kc)) { if (!repetida) RocolaOsLetrasElige(); return true; }
            if (repetida && rocolaOsLetrasActividad - rocolaOsLetrasPaso < RocolaOsLetrasPasoMs) return true;
            rocolaOsLetrasPaso = rocolaOsLetrasActividad;
            bool[] hay = new bool[rocolaOsReja.Length];
            for (int i = 0; i < hay.Length; i++) hay[i] = letterAvailable.Contains(rocolaOsReja[i]);
            int nueva = RocolaOsLetrasMueve(hay, rocolaOsLetrasSel, izq ? -1 : der ? 1 : 0, arr ? -1 : aba ? 1 : 0);
            if (nueva != rocolaOsLetrasSel) { rocolaOsLetrasSel = nueva; RocolaOsLetrasHornea(); }
            return true;
        }

        private void RocolaOsLetrasElige()
        {
            char letra = rocolaOsReja[rocolaOsLetrasSel];
            RocolaOsLetrasCierra();
            if (!letterAvailable.Contains(letra)) return;
            if (asistenteVisible && asistenteMision == MisionAprender) guiaLetraBase = '\0';   // ya supo ir a una letra, aunque sea la misma
            if (letra == currentLetter && page == 0) return;
            int dir = LetrasOrden.IndexOf(letra) >= LetrasOrden.IndexOf(currentLetter) ? 1 : -1;
            currentLetter = letra; page = 0; selAlbumIndex = 0;
            RefreshAlbums(); DeslizaPagina(dir);
            RocolaOs.Apunta(RocolaOsUso.F, "ir a la letra «" + letra + "»");
        }

        // Izquierda y derecha: la anterior o la siguiente disponible, dando la vuelta. Arriba y abajo: el renglon de al lado (con la vuelta), la
        // disponible mas cercana a la misma columna. Pura.
        internal static int RocolaOsLetrasMueve(bool[] hay, int sel, int dx, int dy)
        {
            int n = hay.Length;
            if (dx != 0)
            {
                for (int k = 1; k < n; k++)
                {
                    int i = ((sel + dx * k) % n + n) % n;
                    if (hay[i]) return i;
                }
                return sel;
            }
            if (dy == 0) return sel;
            int cols = RocolaOsLetrasCols, filas = (n + cols - 1) / cols, col = sel % cols, fila = sel / cols;
            for (int k = 1; k < filas; k++)
            {
                int f = ((fila + dy * k) % filas + filas) % filas;
                for (int d = 0; d < cols; d++)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        int c = col + s * d, i = f * cols + c;
                        if (c >= 0 && c < cols && i < n && hay[i]) return i;
                    }
            }
            return sel;
        }

        private void RocolaOsLetrasHornea()
        {
            int w = ClientSize.Width, h = ClientSize.Height;
            float s = Math.Min(w / 1280f, h / 1024f);
            bool[] hay = new bool[rocolaOsReja.Length];
            for (int i = 0; i < hay.Length; i++) hay[i] = letterAvailable.Contains(rocolaOsReja[i]);
            SKBitmap nuevo = RocolaOsLetrasPinta(s, rocolaOsReja, hay, rocolaOsLetrasSel);
            SKBitmap viejo = RocolaOsLetras.Bmp;
            RocolaOsLetras.Bmp = nuevo; RocolaOsLetras.Ver++;
            RocolaOsLetras.X = (int)((w - nuevo.Width) / 2f); RocolaOsLetras.Y = (int)(h * (asistenteVisible && asistenteMision != 0 ? 215f : 300f) / 1024f);   // (con la estrella guiando, mas arriba: su globo queda abajo y no se amontonan)
            if (viejo != null) viejo.Dispose();
        }

        internal static SKBitmap RocolaOsLetrasPinta(float s, char[] reja, bool[] hay, int sel)
        {
            int w = (int)(1200 * s), h = (int)(445 * s);
            SKBitmap bmp = Mapas.Nuevo(w, h);
            string fam = Letras.Resuelve("Trebuchet MS");
            using (SKCanvas g = new SKCanvas(bmp))
            using (Rocola.Nativo.Letra titulo = Rocola.Nativo.Letra.EnPixeles(fam, 34f * s, true))
            using (Rocola.Nativo.Letra grande = Rocola.Nativo.Letra.EnPixeles(fam, 42f * s, true))
            using (Rocola.Nativo.Letra pie = Rocola.Nativo.Letra.EnPixeles(fam, 22f * s, true))
            using (SKPaint blanco = new SKPaint { Color = Color.FromArgb(248, 250, 255).Sk() })
            using (SKPaint apagado = new SKPaint { Color = Color.FromArgb(110, 150, 165, 195).Sk() })
            {
                g.Clear(Color.Transparent.Sk()); bool suave = true, copia = false, medio = false; AjusteLetra aj = AjusteLetra.Suave;
                using (SKPath borde = ContornoRedondo(new Rectangle(1, 1, w - 3, h - 3), (int)(28 * s)))
                using (SKShader degradado = DegradadoV(new Rectangle(0, 0, w, h), Color.FromArgb(252, 24, 42, 74), Color.FromArgb(250, 10, 18, 37), medio)) using (SKPaint vidrio = new SKPaint { Shader = degradado })
                using (SKPaint brillo = new SKPaint { Color = Color.FromArgb(230, 142, 215, 255).Sk(), StrokeWidth = 1.8f })
                { Pixel.Rellena(g, borde, vidrio, suave, medio, copia); Pixel.Traza(g, borde, brillo, suave, medio, copia); }
                TextoGdiPlus.Escribe(g, "¿Con qué letra empieza el artista?", titulo, aj, blanco, new RectangleF(32 * s, 26 * s, w - 64 * s, 52 * s), null, copia, medio);
                FormatoTexto centro = new FormatoTexto(); centro.Horizontal = Alinea.Centro; centro.Vertical = Alinea.Centro; centro.Banderas = BanderasTexto.SinPartir;
                for (int i = 0; i < reja.Length; i++)
                {
                    int cx = i % RocolaOsLetrasCols, cy = i / RocolaOsLetrasCols;
                    Rectangle r = new Rectangle((int)((32 + cx * 114.6f) * s), (int)((90 + cy * 93) * s), (int)(104 * s), (int)(81 * s));
                    bool elegida = i == sel, va = hay[i];
                    using (SKPath camino = ContornoRedondo(r, (int)(13 * s)))
                    using (SKPaint relleno = new SKPaint { Color = (elegida ? Color.FromArgb(255, 46, 108, 240) : va ? Color.FromArgb(230, 34, 51, 88) : Color.FromArgb(120, 24, 34, 60)).Sk() })
                    using (SKPaint contorno = new SKPaint { Color = (elegida ? Color.FromArgb(255, 205, 228, 255) : va ? Color.FromArgb(150, 90, 120, 180) : Color.FromArgb(60, 90, 110, 150)).Sk(), StrokeWidth = elegida ? 3f : 1f })
                    {
                        if (elegida)
                            using (SKPaint halo = new SKPaint { Color = Color.FromArgb(70, 120, 180, 255).Sk(), StrokeWidth = 9f }) Pixel.Traza(g, camino, halo, suave, medio, copia);
                        Pixel.Rellena(g, camino, relleno, suave, medio, copia); Pixel.Traza(g, camino, contorno, suave, medio, copia);
                    }
                    TextoGdiPlus.Escribe(g, reja[i].ToString(), grande, aj, va ? blanco : apagado, new RectangleF(r.X, r.Y, r.Width, r.Height), centro, copia, medio);
                }
                int ld = (int)(28 * s), lcy = (int)(400 * s);
                Color azulC = Color.FromArgb(200, 222, 255);
                float lx = 32 * s;
                RocolaOsCruz(g, lx, lcy, ld * 1.2f); lx += ld * 1.2f + 10 * s;
                lx = CtrlTxt(g, suave, aj, copia, medio, pie, "moverte", lx, lcy, azulC) + ld;
                lx = CtrlDot(g, suave, aj, copia, medio, lx, lcy, ld, Color.FromArgb(70, 200, 105)) + 8 * s;
                string ir = sel >= 0 && reja[sel] == '★' ? "ir a lo más sonado" : "ir a los de la " + (sel >= 0 ? reja[sel].ToString() : "");
                lx = CtrlTxt(g, suave, aj, copia, medio, pie, ir, lx, lcy, azulC) + ld;
                lx = CtrlDot(g, suave, aj, copia, medio, lx, lcy, ld, Color.FromArgb(228, 72, 72)) + 8 * s;
                CtrlTxt(g, suave, aj, copia, medio, pie, "regresar", lx, lcy, azulC);
            }
            return bmp;
        }
    }
}

namespace Rocola
{
    // la tarjeta grafica: un velo oscuro sobre la pared y la reja encima
    internal sealed partial class GpuPanel
    {
        private IntPtr usoTex, usoVelo; private int usoBw, usoBh, usoVw, usoVh, usoVer = -1; private float usoU, usoV, usoVu, usoVv;

        private void RocolaOsLetrasPrepara()
        {
            if (!RocolaOsLetras.Has || RocolaOsLetras.Bmp == null) return;
            if (usoVelo == IntPtr.Zero)
                using (SKBitmap negro = Mapas.Nuevo(8, 8))
                {
                    negro.Erase(new SKColor(4, 7, 20, 150));
                    usoVelo = Upload(usoVelo, ref usoVw, ref usoVh, negro, out usoVu, out usoVv);
                }
            if (RocolaOsLetras.Ver != usoVer || usoTex == IntPtr.Zero)
            {
                usoTex = Upload(usoTex, ref usoBw, ref usoBh, RocolaOsLetras.Bmp, out usoU, out usoV);
                usoVer = RocolaOsLetras.Ver;
            }
        }

        private void RocolaOsLetrasPintaGpu(Form1 f)
        {
            if (!RocolaOsLetras.Has || usoTex == IntPtr.Zero || !f.RocolaOsLetrasVale()) return;
            // con la estrella guiando, el marco, la flecha y la parte sin oscurecer van en la reja (el globo se queda donde estaba)
            if (asistenteEstado.Guia) asistenteEstado.Objetivo = new RectangleF(RocolaOsLetras.X, RocolaOsLetras.Y, RocolaOsLetras.Bmp.Width, RocolaOsLetras.Bmp.Height);
            SetTexQuadA(fvQuad, 0, 0, f.ClientSize.Width, f.ClientSize.Height, usoVu, usoVv, 0xFFFFFFFFu);
            stars.DrawQuad(usoVelo, fvQuad);
            SetTexQuadA(fvQuad, RocolaOsLetras.X, RocolaOsLetras.Y, RocolaOsLetras.X + RocolaOsLetras.Bmp.Width, RocolaOsLetras.Y + RocolaOsLetras.Bmp.Height, usoU, usoV, 0xFFFFFFFFu);
            stars.DrawQuad(usoTex, fvQuad);
        }

        private void RocolaOsLetrasSuelta()
        {
            if (usoTex != IntPtr.Zero) { Tarjeta.Suelta(usoTex); usoTex = IntPtr.Zero; }
            if (usoVelo != IntPtr.Zero) { Tarjeta.Suelta(usoVelo); usoVelo = IntPtr.Zero; }
            usoVer = -1; usoBw = usoBh = usoVw = usoVh = 0;
        }
    }
}
