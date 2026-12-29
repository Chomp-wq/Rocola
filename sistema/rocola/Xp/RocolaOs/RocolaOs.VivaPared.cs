// (la 59, «La rocola mas viva») LA PARED Y EL DISCO ABIERTO, las cuentas y el dibujo (maqueta aprobada; claves en RocolaOs.Viva59.cs):
//   viva_marco    el marco de luz viaja de un disco a otro y su halo respira
//   viva_ola      al cambiar de pagina los discos llegan en ola (en lugar de «pasar de pagina deslizando»)
//   viva_brillo   un reflejo cruza una portada cada 9 s; el disco que suena lleva barritas
//   viva_chispas  chispas desde la capsula de creditos al caer la moneda
//   viva_lista    el titulo y los renglones entran uno tras otro y la elegida se desliza
// Solo mueve lo que ya se dibuja. Con la clave en 0 cada funcion regresa sin tocar nada.
using System;
using System.Collections.Generic;
using System.Drawing;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    // las cuentas, sin tarjeta (las prueba --prueba-viva-vpa)
    internal static class RocolaOsVpa
    {
        internal const int MarcoMs = 150, OlaMs = 360, FilaMs = 140;
        // SOLO para fotografiar el movimiento: ROCOLA_VIVA_LENTO=20 lo hace 20 veces mas lento (sin la variable, 1)
        internal static readonly double Lento = double.TryParse(Environment.GetEnvironmentVariable("ROCOLA_VIVA_LENTO"),
            System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double l) && l >= 1 ? l : 1;

        // EL MARCO: de donde viene (x, y, w, h de lo que se ve) a donde va (el de la elegida, que puede estar creciendo)
        internal struct Viaje
        {
            internal bool Hay; private float tx, ty; private object pagina; private double t0;
            private float fx, fy, fw, fh, vx, vy, vw, vh;
            internal void Olvida() { Hay = false; pagina = null; }
            // bx, by: esquina de la elegida SIN crecer (dice cual es); x..h: donde va ahora (entra) y donde se ve (sale)
            internal void Paso(object pag, float bx, float by, double ms, ref float x, ref float y, ref float w, ref float h)
            {
                if (!Hay || !ReferenceEquals(pag, pagina)) { Hay = true; pagina = pag; t0 = -1e9; }
                else if (bx != tx || by != ty)
                {
                    float dx = x - vx, dy = y - vy;
                    if (Math.Abs(dx) > w * 1.6f || Math.Abs(dy) > h * 1.6f)
                    {   // lejos: no cruza la pantalla, entra desde un paso antes (al cambiar de renglon, en el orden de leer)
                        bool renglon = Math.Abs(dx) > w * 1.6f && Math.Abs(dy) > h * .5f;
                        float sx = renglon ? Math.Sign(dy) : Math.Sign(dx), sy = Math.Abs(dx) > w * 1.6f ? 0f : Math.Sign(dy);
                        fx = x - sx * w * .3f; fy = y - sy * h * .3f; fw = w; fh = h;
                    }
                    else { fx = vx; fy = vy; fw = vw; fh = vh; }   // de donde va ahora, aunque iba a medio camino
                    t0 = ms;
                }
                tx = bx; ty = by;
                float k = (float)((ms - t0) / (MarcoMs * Lento));
                if (k < 1f)
                {
                    k = RocolaOsViva.Frena(k);
                    x = RocolaOsViva.Mez(fx, x, k); y = RocolaOsViva.Mez(fy, y, k); w = RocolaOsViva.Mez(fw, w, k); h = RocolaOsViva.Mez(fh, h, k);
                }
                vx = x; vy = y; vw = w; vh = h;
            }
            // cuanto respira el halo: despacio, y algo menos recien movido
            internal float Respira(double ms) { return (.72f + .3f * (float)Math.Sin(ms * .0019) + .29f) * (ms - t0 < 400 * Lento ? .85f : 1f); }
        }

        // LA OLA: una casilla a los dtMs de cambiar de pagina (dir 1 = la nueva llega por la derecha)
        internal static void Ola(int col, int fila, int dir, float dtMs, bool vieja, out float ox, out float oy, out float esc, out float alfa)
        {
            float v = dtMs / (float)(1000 * Lento) - (dir > 0 ? col + fila : 5 - col + 2 - fila) * .016f;
            oy = 0f;
            if (vieja)
            {
                float o = RocolaOsViva.Lim(1f - v / .12f);
                if (dtMs >= 200 * Lento) o = 0f;
                alfa = o * .9f; ox = -dir * 26f * (1f - o); esc = .94f + .06f * o;
                return;
            }
            float k = RocolaOsViva.Frena(v / .24f);
            alfa = RocolaOsViva.Lim((v - .04f) / .12f); ox = dir * 70f * (1f - k); oy = 16f * (1f - k); esc = .86f + .14f * k;
        }

        // LA LISTA: cuanto va la parte n (0 = el titulo; 1.. = los renglones) a los s segundos de abrir el disco
        internal static float Entra(int n, int cuantos, float s)
        {
            float paso = Math.Min(.022f, .15f / Math.Max(1, cuantos));
            return RocolaOsViva.Frena((s - .05f - n * paso) / .18f);
        }
        internal const float EntraS = .40f;   // a partir de aqui todo esta en su sitio

        internal static float Azar(int n) { double s = Math.Sin(n * 127.1 + 11.7) * 43758.5453; return (float)(s - Math.Floor(s)); }
    }

    public partial class Form1
    {
        // la pagina de la pared (para saber si el marco viaja dentro de ella)
        internal object RocolaOsVpaPagina() { return albumView == null ? null : albumView.Page; }

        // el puesto, en la pagina de la pared, del disco que tiene lo que suena; -1 si ninguno. Se busca solo al cambiar algo.
        private object rocolaOsVpaPag, rocolaOsVpaPri; private string rocolaOsVpaKey; private int rocolaOsVpaPuesto = -1;
        internal int RocolaOsVpaSuena()
        {
            List<Album> p = albumView == null ? null : albumView.Page;
            if (p == null || sonandoKey.Length == 0) return -1;
            object pri = p.Count > 0 ? p[0] : null;
            if (ReferenceEquals(p, rocolaOsVpaPag) && ReferenceEquals(pri, rocolaOsVpaPri) && ReferenceEquals(sonandoKey, rocolaOsVpaKey)) return rocolaOsVpaPuesto;
            rocolaOsVpaPag = p; rocolaOsVpaPri = pri; rocolaOsVpaKey = sonandoKey; rocolaOsVpaPuesto = -1;
            for (int i = 0; i < p.Count && rocolaOsVpaPuesto < 0; i++)
            {
                Album a = p[i];
                if (a == null || a.IsTop) continue;
                foreach (Track t in a.Tracks) if (string.Equals(t.Path, sonandoKey, StringComparison.OrdinalIgnoreCase)) { rocolaOsVpaPuesto = i; break; }
            }
            return rocolaOsVpaPuesto;
        }

        // el disco abierto: que disco, donde va su lista y cual renglon esta elegido
        internal struct RocolaOsVpaLista { internal object Disco; internal Rectangle Lista; internal int Fila, Filas, Cuantas, PrimeraDe; internal Color Acento; }
        internal bool RocolaOsVpaDisco(out RocolaOsVpaLista l)
        {
            l = new RocolaOsVpaLista();
            if (gpuMode != 3 || searchOpen || currentAlbum == null || songList == null || panelSongs == null || !panelSongs.Visible || songList.RowH < 8) return false;
            l.Disco = currentAlbum;
            l.Lista = new Rectangle(panelSongs.Left + songList.Left, panelSongs.Top + songList.Top, songList.Width, songList.Height);
            l.PrimeraDe = songList.PageStart; l.Filas = songList.RowH;
            l.Cuantas = Math.Min(songList.RowsPerPage, songItems.Count - songList.PageStart);
            l.Fila = songList.Sel - songList.PageStart;
            l.Acento = songList.Accent;
            return true;
        }

        private partial class AlbumView
        {
            // el tiempo que dura el cambio de pagina: el de la ola o el de deslizar
            internal static int RocolaOsVpaMs { get { return RocolaOsViva.Ola ? (int)(RocolaOsVpa.OlaMs * RocolaOsVpa.Lento) : SlideMs; } }

            // mueve una casilla de la pagina que llega (o de la que se va) segun la ola; corrido = lo que ya le puso el deslizamiento
            private void RocolaOsVpaOla(ref GpuGridCell c, int i, float dt, float corrido, bool vieja)
            {
                if (!RocolaOsViva.Ola || dt < 0) return;
                float ox, oy, esc, alfa;
                RocolaOsVpa.Ola(i % Cols, i / Cols, slideFrom > 0f ? 1 : -1, dt, vieja, out ox, out oy, out esc, out alfa);
                RectangleF r = c.CoverRect; r.X -= corrido; c.X -= corrido;
                float k = Width / 1280f, cx = r.X + r.Width * .5f, cy = r.Y + r.Height * .5f;
                ox *= k; oy *= k;
                c.CoverRect = new RectangleF(cx + (r.X - cx) * esc + ox, cy + (r.Y - cy) * esc + oy, r.Width * esc, r.Height * esc);
                c.X = cx + (c.X - cx) * esc + ox; c.Y = cy + (c.Y - cy) * esc + oy; c.W *= esc; c.H *= esc;
                c.A = alfa * (vieja ? 1f : RocolaOsParedAlfa(Page[i]));
            }
        }
    }

#if ROCOLA_GPU
    internal sealed partial class GpuPanel
    {
        private RocolaOsVpa.Viaje vpaViaje;
        private double vpaHaloMs;

        // el halo y el contorno de la elegida: de la caja de su casilla a donde se ven ahora
        private void RocolaOsVpaMarco(Rectangle casilla, ref float x, ref float y, ref float w, ref float h)
        {
            if (!RocolaOsViva.Marco || RocolaOs.LaRocola == null) { vpaViaje.Olvida(); return; }
            vpaHaloMs = AhoraMs();
            vpaViaje.Paso(RocolaOs.LaRocola.RocolaOsVpaPagina(), casilla.X, casilla.Y, vpaHaloMs, ref x, ref y, ref w, ref h);
        }
        private uint RocolaOsVpaHalo(uint c)
        {
            if (!RocolaOsViva.Marco || !vpaViaje.Hay) return c;
            int a = (int)((c >> 24) * vpaViaje.Respira(vpaHaloMs) + .5f); if (a > 255) a = 255;
            return ((uint)a << 24) | (c & 0x00FFFFFFu);
        }

        // ---------------- EL REFLEJO DE UNA PORTADA Y LAS BARRITAS DE LA QUE SUENA ----------------
        internal const double VpaReflejoCada = 9000, VpaReflejoDura = 1150;
        private void RocolaOsVpaReflejo()
        {
            if (!RocolaOsViva.Brillo || gridN < 2 || !(WallOpacity > 0f)) return;   // (la 68: con la pared transparente el reflejo salia con alfa cero)
            double ms = MueveMs();
            double t = ms % (VpaReflejoCada * RocolaOsVpa.Lento) / RocolaOsVpa.Lento;
            if (t > VpaReflejoDura) return;
            int i = (int)(RocolaOsVpa.Azar((int)(ms / (VpaReflejoCada * RocolaOsVpa.Lento))) * gridN) % gridN;
            if (gridBuf[i].Sel) i = (i + 1) % gridN;
            GpuGridCell c = gridBuf[i];
            if (c.Sel || c.A < .99f || !c.HasCover || c.CoverRect.Width < 24f) return;
            Rectangle cara = StaticFace(new RectangleF(0, 0, c.CoverRect.Width, c.CoverRect.Height));
            float fx = c.CoverRect.X + cara.X, fy = c.CoverRect.Y, fw = cara.Width, fh = cara.Height;
            float s = (float)(t / VpaReflejoDura) * 2.6f - .3f, pico = 87f * WallOpacity * RocolaOsCielo.Escena.Calma;
            const float bw = .3f;
            int v = FranjaRecortada(0, s - bw, s, 0f, pico, fx, fy, fw, fh);
            v = FranjaRecortada(v, s, s + bw, pico, 0f, fx, fy, fw, fh);
            if (v >= 3) stars.DrawMeshAdd(brilloV, v / 3);
        }

        private IntPtr vpaSelloTex; private float vpaSelloU, vpaSelloV, vpaSelloW, vpaSelloH;
        private readonly float[] vpaAlto = new float[4];
        private double vpaAltoMs;
        private readonly Tarjeta.Vtx[] vpaQuad = new Tarjeta.Vtx[6], vpaBarras = new Tarjeta.Vtx[24];

        private void RocolaOsVpaSello(GpuCubeState cs)
        {
            if (!RocolaOsViva.Brillo || !ShowAlbum || vpaSelloTex == IntPtr.Zero || RocolaOs.LaRocola == null) return;
            int puesto = RocolaOs.LaRocola.RocolaOsVpaSuena();
            if (puesto < 0 || puesto >= gridN) return;
            GpuGridCell c = gridBuf[puesto];
            if (c.A < .99f) return;   // la pagina se esta moviendo
            RectangleF r = c.Sel && cs.Sel.Has ? new RectangleF(cs.Sel.X, cs.Sel.Y, cs.Sel.W, cs.Sel.H) : c.CoverRect;
            Rectangle cara = StaticFace(new RectangleF(0, 0, r.Width, r.Height));
            float k = Height / 1024f;
            float x = r.X + cara.Right - 52f * k, y = r.Y + 7f * k;
            int a = (int)(Math.Max(0f, Math.Min(1f, WallOpacity)) * 255f + .5f);
            if (a <= 0) return;
            VpaQuad(x, y, x + vpaSelloW, y + vpaSelloH, 0, 0, vpaSelloU, vpaSelloV, ((uint)a << 24) | 0x00FFFFFFu);
            stars.DrawQuad(vpaSelloTex, vpaQuad);
            // las barritas, con la musica: suben casi al instante y bajan mas despacio (como las de la lista)
            double ms = AhoraMs();
            float dt = (float)Math.Max(0, Math.Min(.1, (ms - vpaAltoMs) / 1000.0)); vpaAltoMs = ms;
            float sube = 1f - (float)Math.Exp(-dt * 30.0), baja = 1f - (float)Math.Exp(-dt * 10.0);
            uint verde = ((uint)a << 24) | 0x007DF0A8u;
            for (int i = 0; i < 4; i++)
            {
                float nivel = (i == 0) ? lunaBeat : (i == 1) ? lunaMid : (i == 2) ? (lunaMid + lunaHigh) * .5f : lunaHigh;
                float meta = AlturaBarra(i, ms / 1000.0, nivel);
                vpaAlto[i] += (meta - vpaAlto[i]) * (meta > vpaAlto[i] ? sube : baja);
                float alto = Math.Max(2f, 23f * k * RocolaOsViva.Lim(vpaAlto[i])), x0 = x + (8f + i * 8.1f) * k, y1 = y + 29f * k;
                VpaCaja(vpaBarras, i * 6, x0, y1 - alto, x0 + 5.1f * k, y1, verde);
            }
            stars.DrawMesh(vpaBarras, 8);
        }

        // ---------------- LAS CHISPAS DE LA MONEDA ----------------
        private const int VpaChispas = 22;
        private readonly Tarjeta.Vtx[] vpaChispaV = new Tarjeta.Vtx[VpaChispas * 6];
        private static readonly uint[] VpaOro = { 0x00FFD65Au, 0x00FFF0BEu, 0x00FFB43Cu };
        private void RocolaOsVpaChispas(double ms)
        {
            if (!RocolaOsViva.Chispas) return;
            float t = (float)((ms - Form1.MonedaCaeMs) / (1000.0 * RocolaOsVpa.Lento)), k = t / .75f;
            if (t < 0f || k >= 1f) return;
            float e = Height / 1024f, x = monedaCuadro.GolpeX, y = monedaCuadro.GolpeY - 13f * e;
            float al = (1f - k) * (1f - k * .3f);
            uint a = (uint)(al * 255f + .5f);
            stars.GlowBatchBegin(VpaChispas + 1);
            int ha = (int)(.55f * 255f * RocolaOsViva.Lim(1f - t / .5f));
            if (ha > 0) stars.GlowBatchAdd(x, y + 13f * e, (60f + 260f * t) * e, (26f + 90f * t) * e, ((uint)ha << 24) | 0x00FFD66Eu);
            for (int i = 0; i < VpaChispas; i++)
            {
                float q = RocolaOsVpa.Azar(i + 7) * 2f - 1f, v = .45f + .55f * RocolaOsVpa.Azar(i + 57);
                float px = x + q * 250f * e * v * t, py = y - 330f * e * v * t + 260f * e * t * t;
                uint c = VpaOro[i % 3];
                stars.GlowBatchAdd(px, py, 9f * e, (a << 24) | c);
                float g = i + t * 6f, co = (float)Math.Cos(g) * e, se = (float)Math.Sin(g) * e;
                float ax = 3.4f * co, ay = 3.4f * se, bx = -2.2f * se, by = 2.2f * co;
                uint col = (a << 24) | c;
                VpaPunto(vpaChispaV, i * 6, px - ax - bx, py - ay - by, col); VpaPunto(vpaChispaV, i * 6 + 1, px + ax - bx, py + ay - by, col);
                VpaPunto(vpaChispaV, i * 6 + 2, px + ax + bx, py + ay + by, col); VpaPunto(vpaChispaV, i * 6 + 3, px - ax - bx, py - ay - by, col);
                VpaPunto(vpaChispaV, i * 6 + 4, px + ax + bx, py + ay + by, col); VpaPunto(vpaChispaV, i * 6 + 5, px - ax + bx, py - ay + by, col);
            }
            stars.GlowBatchEnd();
            stars.DrawMesh(vpaChispaV, VpaChispas * 2);
        }

        // ---------------- LA LISTA DEL DISCO ----------------
        private object vpaDisco; private double vpaAbre = -1e9;
        private bool vpaEnDisco, vpaEntrando;
        private Form1.RocolaOsVpaLista vpaLista;
        private int vpaFila, vpaPrimera; private float vpaFilaDe, vpaFilaVe; private double vpaFilaMs = -1e9;
        private IntPtr vpaFilaTex; private float vpaFilaU, vpaFilaV; private int vpaFilaW, vpaFilaH, vpaFilaColor;

        // antes de Begin: lo que dice el disco y las dos texturas (una vez; la de la fila, al cambiar de medida o de color)
        private void RocolaOsVpaPrepara()
        {
            double ms = AhoraMs();
            vpaEnDisco = RocolaOsViva.Lista && RocolaOs.LaRocola != null && RocolaOs.LaRocola.RocolaOsVpaDisco(out vpaLista);
            if (!vpaEnDisco) { vpaDisco = null; vpaEntrando = false; }
            else
            {
                if (!ReferenceEquals(vpaDisco, vpaLista.Disco))
                { vpaDisco = vpaLista.Disco; vpaAbre = ms; vpaFila = vpaLista.Fila; vpaPrimera = vpaLista.PrimeraDe; vpaFilaVe = vpaLista.Fila; vpaFilaMs = -1e9; }
                else if (vpaPrimera != vpaLista.PrimeraDe) { vpaPrimera = vpaLista.PrimeraDe; vpaFila = vpaLista.Fila; vpaFilaMs = -1e9; }
                else if (vpaFila != vpaLista.Fila) { vpaFila = vpaLista.Fila; vpaFilaDe = vpaFilaVe; vpaFilaMs = ms; }
                vpaEntrando = ms - vpaAbre < RocolaOsVpa.EntraS * 1000 * RocolaOsVpa.Lento;
                vpaFilaVe = RocolaOsViva.Mez(vpaFilaDe, vpaFila, RocolaOsViva.Frena((float)((ms - vpaFilaMs) / (RocolaOsVpa.FilaMs * RocolaOsVpa.Lento))));
                if (ms - vpaFilaMs >= RocolaOsVpa.FilaMs * RocolaOsVpa.Lento) vpaFilaVe = vpaFila;
                int w = vpaLista.Lista.Width, h = vpaLista.Filas, col = vpaLista.Acento.ToArgb() ^ RocolaOsVidrio59.Clave;
                if (vpaFilaTex == IntPtr.Zero || w != vpaFilaW || h != vpaFilaH || col != vpaFilaColor)
                {
                    if (vpaFilaTex != IntPtr.Zero) Tarjeta.Suelta(vpaFilaTex);
                    using (SKBitmap b = Form1.RocolaOsVpaHorneaFila(w, h, vpaLista.Acento)) vpaFilaTex = stars.CreateOverlay(b, out vpaFilaU, out vpaFilaV);
                    vpaFilaW = w; vpaFilaH = h; vpaFilaColor = col;
                }
            }
            if (RocolaOsViva.Brillo && vpaSelloTex == IntPtr.Zero && Height > 0)
            {
                float k = Height / 1024f;
                using (SKBitmap b = Form1.RocolaOsVpaHorneaSello(k))
                { vpaSelloTex = stars.CreateOverlay(b, out vpaSelloU, out vpaSelloV); vpaSelloW = b.Width; vpaSelloH = b.Height; }
            }
        }
        private void RocolaOsVpaSuelta()
        {
            if (vpaSelloTex != IntPtr.Zero) { Tarjeta.Suelta(vpaSelloTex); vpaSelloTex = IntPtr.Zero; }
            if (vpaFilaTex != IntPtr.Zero) { Tarjeta.Suelta(vpaFilaTex); vpaFilaTex = IntPtr.Zero; }
        }

        // la interfaz mientras entra la lista: todo igual salvo la franja del titulo, que sube y aparece
        private bool RocolaOsVpaUi(uint alfa)
        {
            if (!vpaEnDisco || !vpaEntrando || uiBmpW <= 0 || uiBmpH <= 0) return false;
            float k = Math.Max(.78f, Math.Min(1.4f, Height / 1024f));
            float y0 = (float)Math.Floor(66f * k), y1 = Math.Min(uiBmpH, (float)Math.Floor((float)vpaLista.Lista.Top - 6f));
            float x1 = Math.Min(uiBmpW, (float)vpaLista.Lista.Left - 6f);
            if (y1 <= y0 || x1 <= 0) return false;
            uint c = (alfa << 24) | 0x00FFFFFFu;
            VpaUiTrozo(0, 0, uiBmpW, y0, 0, c); VpaUiTrozo(x1, y0, uiBmpW, y1, 0, c); VpaUiTrozo(0, y1, uiBmpW, uiBmpH, 0, c);
            float z = RocolaOsVpa.Entra(0, vpaLista.Cuantas, (float)((AhoraMs() - vpaAbre) / (1000.0 * RocolaOsVpa.Lento)));
            VpaUiTrozo(0, y0, x1, y1, 14f * k * (1f - z), ((uint)(alfa * z) << 24) | 0x00FFFFFFu);
            return true;
        }
        private void VpaUiTrozo(float x0, float y0, float x1, float y1, float dy, uint color)
        {
            if (x1 <= x0 || y1 <= y0 || (color >> 24) == 0) return;
            VpaQuad(x0, y0 + dy, x1, y1 + dy, uiU * x0 / uiBmpW, uiV * y0 / uiBmpH, uiU * x1 / uiBmpW, uiV * y1 / uiBmpH, color);
            stars.DrawQuad(uiTex, vpaQuad);
        }

        // las piezas de la lista: 0 el cristal, 1 la pagina, 2 el renglon elegido. true = ya la dibuje yo
        private bool RocolaOsVpaPieza(int i, Rectangle pr, uint ink)
        {
            if (i == 0 && RocolaOsVidrio59.Va) { bool puesta = V59Orilla(pr, ink); RocolaOsF6Lista(); return puesta; }   // (vidrio_nuevo) solo la raya de la orilla
            if (!vpaEnDisco || i > 2) return false;
            double ms = AhoraMs();
            float s = (float)((ms - vpaAbre) / (1000.0 * RocolaOsVpa.Lento));
            bool viaja = ms - vpaFilaMs < RocolaOsVpa.FilaMs * RocolaOsVpa.Lento;
            if (!vpaEntrando && !viaja) return false;
            uint a = ink >> 24;
            float k = Height / 1024f;
            float z = vpaEntrando ? RocolaOsViva.Frena((s - .02f) / .24f) : 1f, dx = 26f * k * (1f - z);
            if (i == 0)
            {
                VpaQuad(pr.X + dx, pr.Y, pr.Right + dx, pr.Bottom, 0, 0, piezaU[0], piezaV[0], (ink & 0x00FFFFFFu) | ((uint)(a * z) << 24));
                stars.DrawQuad(piezaTex[0], vpaQuad);
                return true;
            }
            if (i == 2 && viaja) return true;   // mientras viaja la luz, el renglon elegido es el de la pagina con la luz debajo
            int alto = vpaLista.Filas;
            Rectangle lista = vpaLista.Lista;
            if (i == 1 && viaja && vpaFilaTex != IntPtr.Zero)
            {
                float y = lista.Top + vpaFilaVe * alto;
                VpaQuad(lista.Left + dx, y, lista.Right + dx, y + alto, 0, 0, vpaFilaU, vpaFilaV, ((uint)(a * z) << 24) | 0x00FFFFFFu);
                stars.DrawQuad(vpaFilaTex, vpaQuad);
            }
            if (!vpaEntrando)
            {
                if (i != 1) return false;
                VpaBanda(1, pr, pr.Top, pr.Bottom, 0, 0, ink);   // la pagina entera (sin el corte de la elegida)
                return true;
            }
            for (int r = 0; r < vpaLista.Cuantas; r++)
            {
                float w = RocolaOsVpa.Entra(r + 1, vpaLista.Cuantas, s);
                if (w <= 0f) continue;
                int top = lista.Top + r * alto;
                if (i == 2 && r != vpaFila) continue;
                if (i == 1 && r == vpaFila && !viaja) continue;   // ahi va el renglon elegido
                VpaBanda(i, i == 2 ? pr : new Rectangle(pr.X, pr.Y, pr.Width, pr.Height), Math.Max(pr.Top, top), Math.Min(pr.Bottom, top + alto), dx, 14f * k * (1f - w),
                    (ink & 0x00FFFFFFu) | ((uint)(a * w * z) << 24));
            }
            return true;
        }
        private void VpaBanda(int i, Rectangle pagina, int top, int bottom, float dx, float dy, uint color)
        {
            if (bottom <= top || (color >> 24) == 0 || piezaTex[i] == IntPtr.Zero || pagina.Height <= 0) return;
            float v0 = piezaV[i] * (top - pagina.Top) / pagina.Height, v1 = piezaV[i] * (bottom - pagina.Top) / pagina.Height;
            VpaQuad(pagina.Left + dx, top + dy, pagina.Right + dx, bottom + dy, 0, v0, piezaU[i], v1, color);
            stars.DrawQuad(piezaTex[i], vpaQuad);
        }

        private void VpaQuad(float x0, float y0, float x1, float y1, float u0, float v0, float u1, float v1, uint c)
        {
            SetV(ref vpaQuad[0], x0, y0, u0, v0); SetV(ref vpaQuad[1], x1, y0, u1, v0); SetV(ref vpaQuad[2], x1, y1, u1, v1);
            SetV(ref vpaQuad[5], x0, y1, u0, v1);
            vpaQuad[0].Color = vpaQuad[1].Color = vpaQuad[2].Color = vpaQuad[5].Color = c;
            vpaQuad[3] = vpaQuad[0]; vpaQuad[4] = vpaQuad[2];
        }
        private static void VpaPunto(Tarjeta.Vtx[] v, int i, float x, float y, uint c) { SetV(ref v[i], x, y, 0, 0); v[i].Color = c; }
        private static void VpaCaja(Tarjeta.Vtx[] v, int o, float x0, float y0, float x1, float y1, uint c)
        {
            VpaPunto(v, o, x0, y0, c); VpaPunto(v, o + 1, x1, y0, c); VpaPunto(v, o + 2, x1, y1, c);
            VpaPunto(v, o + 3, x0, y0, c); VpaPunto(v, o + 4, x1, y1, c); VpaPunto(v, o + 5, x0, y1, c);
        }
    }
#endif

    public partial class Form1
    {
        // la luz del renglon elegido, sola: la misma que hornea la lista (SongListView.PintaPagina)
        internal static SKBitmap RocolaOsVpaHorneaFila(int w, int h, Color acento)
        {
            SKBitmap b = Mapas.Nuevo(Math.Max(8, w), Math.Max(8, h));
            using (SKCanvas g = new SKCanvas(b))
            {
                g.Clear(SKColors.Transparent);
                using (SKPaint sb = new SKPaint { Color = RocolaOsVidrio59.Fila(Color.FromArgb(150, Lighten(acento, 0.15))).Sk() })
                using (SKPaint p = new SKPaint { Color = RocolaOsVidrio59.FilaOrilla(Color.FromArgb(180, Lighten(acento, 0.45))).Sk(), StrokeWidth = 1f })
                using (SKPath gp = ContornoRedondo(new Rectangle(4, 3, w - 8, h - 6), 9))
                { Pixel.Rellena(g, gp, sb, true); Pixel.Traza(g, gp, p, true); }
            }
            return b;
        }
        // la pastilla oscura con borde verde donde van las barritas de la que suena
        internal static SKBitmap RocolaOsVpaHorneaSello(float k)
        {
            int w = (int)Math.Round(45 * k), h = (int)Math.Round(35 * k);
            SKBitmap b = Mapas.Nuevo(Math.Max(8, w), Math.Max(8, h));
            using (SKCanvas g = new SKCanvas(b))
            {
                g.Clear(SKColors.Transparent);
                using (SKPaint p = new SKPaint { IsAntialias = true, Color = new SKColor(8, 14, 30, 209) }) g.DrawRoundRect(new SKRect(1, 1, w - 1, h - 1), 9 * k, 9 * k, p);
                using (SKPaint p = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f, Color = new SKColor(125, 240, 168, 204) }) g.DrawRoundRect(new SKRect(1, 1, w - 1, h - 1), 9 * k, 9 * k, p);
            }
            return b;
        }
    }
}
