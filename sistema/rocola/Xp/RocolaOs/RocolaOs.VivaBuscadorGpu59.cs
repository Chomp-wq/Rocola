// (la 59, «Rocola mas viva») EL BUSCADOR EN LA TARJETA: la luz que va de tecla en tecla y de tarjeta en tarjeta, el cursor que invita,
// el brillo de «Buscando en Spotify», su destello al llegar y la portada que vuela a la fila. Todo son cuadros y halos con otra posicion y
// alfa: nada se hornea ni se sube por cuadro y no se pide memoria. Con la clave en 0 no se dibuja nada y la pieza va donde iba.
#if ROCOLA_GPU
using System;
using System.Drawing;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal sealed partial class GpuPanel
    {
        private const double RocolaOsLuzMs = 120, RocolaOsVueloMs = 500, RocolaOsLlegaMs = 500;
        private readonly Tarjeta.Vtx[] rocolaOsBusQuad = new Tarjeta.Vtx[6];
        private IntPtr rocolaOsDestelloTex; private int rocolaOsDestelloW, rocolaOsDestelloH; private float rocolaOsDestelloU, rocolaOsDestelloV;
        private SKBitmap rocolaOsDestelloBmp;

        // LA LUZ QUE SE DESLIZA: de donde estaba (o por donde iba) a donde esta. 'visto' = ultimo cuadro en que se vio (si no, salta).
        private struct RocolaOsDesliza { public RectangleF De, A, Ahora; public double Desde, Visto; public float K; }
        private RocolaOsDesliza rocolaOsLuzTecla, rocolaOsLuzCarta;
        private static RectangleF RocolaOsSigue(ref RocolaOsDesliza d, RectangleF a, double ahora)
        {
            if (ahora - d.Visto > 100.0) { d.De = d.A = d.Ahora = a; d.Desde = -1e9; }
            else if (a != d.A) { d.De = d.Ahora; d.A = a; d.Desde = ahora; }
            d.Visto = ahora;
            d.K = RocolaOsViva.Frena((float)((ahora - d.Desde) / RocolaOsLuzMs));
            d.Ahora = d.K >= 1f ? d.A : new RectangleF(RocolaOsViva.Mez(d.De.X, d.A.X, d.K), RocolaOsViva.Mez(d.De.Y, d.A.Y, d.K),
                RocolaOsViva.Mez(d.De.Width, d.A.Width, d.K), RocolaOsViva.Mez(d.De.Height, d.A.Height, d.K));
            return d.Ahora;
        }

        // (g2077) antes de dibujar la pieza i: la tecla elegida (0) va por donde va su luz; la tarjeta elegida (2) sube con la lista
        private Rectangle RocolaOsBusDesliza(int i, Rectangle pr)
        {
            if (!(RocolaOsViva.Luz || RocolaOsViva.Filas)) return pr;
            Form1 f = RocolaOs.LaRocola;
            if (f == null || !f.RocolaOsBusAbierto) return pr;   // (solo en el buscador: la pieza 0 del disco es su cristal y se encendia entero)
            double ahora = AhoraMs();
            if (i == 0 && RocolaOsViva.Luz)
            {
                RectangleF q = RocolaOsSigue(ref rocolaOsLuzTecla, pr, ahora);
                float respira = .5f + .5f * (float)Math.Sin(ahora / 1000.0 * 2.4);
                stars.GlowBatchBegin(1);
                stars.GlowBatchAdd(q.X + q.Width / 2f, q.Y + q.Height / 2f, q.Width * .62f, q.Height * .62f, ((uint)(20 + 70 * respira) << 24) | 0x00508CFFu);
                stars.GlowBatchEnd();
                return Rectangle.Round(q);
            }
            if (i == 2)
            {
                float dy = f.RocolaOsBusFilaDyAhora(ahora);
                if (RocolaOsViva.Luz) RocolaOsSigue(ref rocolaOsLuzCarta, pr, ahora);
                if (dy != 0f) pr.Y += (int)Math.Round(dy);
            }
            return pr;
        }

        private void RocolaOsBusColor(float x, float y, float w, float h, uint color)
        {
            SetTexQuadA(rocolaOsBusQuad, x, y, x + w, y + h, 1, 1, color);
            stars.DrawColorQuad(rocolaOsBusQuad);
        }
        // el trozo del destello (una franja clara) que cae dentro de 'en', centrado en cx
        private void RocolaOsBusBrillo(RectangleF en, float cx, float mitad, float alfa)
        {
            float x0 = Math.Max(en.Left, cx - mitad), x1 = Math.Min(en.Right, cx + mitad);
            if (x1 - x0 < 1f || alfa <= .004f || rocolaOsDestelloTex == IntPtr.Zero) return;
            float u0 = (x0 - (cx - mitad)) / (2f * mitad) * rocolaOsDestelloU, u1 = (x1 - (cx - mitad)) / (2f * mitad) * rocolaOsDestelloU, v = rocolaOsDestelloV * .5f;
            uint c = ((uint)(Math.Min(1f, alfa) * 255f) << 24) | 0x00FFFFFFu;
            VC(ref rocolaOsBusQuad[0], x0, en.Top, c, u0, v); VC(ref rocolaOsBusQuad[1], x1, en.Top, c, u1, v); VC(ref rocolaOsBusQuad[2], x1, en.Bottom, c, u1, v);
            VC(ref rocolaOsBusQuad[3], x0, en.Top, c, u0, v); VC(ref rocolaOsBusQuad[4], x1, en.Bottom, c, u1, v); VC(ref rocolaOsBusQuad[5], x0, en.Bottom, c, u0, v);
            stars.DrawTexturedBatch(rocolaOsDestelloTex, rocolaOsBusQuad, 2);
        }
        private void RocolaOsBusDestelloTex()
        {
            if (rocolaOsDestelloTex != IntPtr.Zero) return;
            if (rocolaOsDestelloBmp == null)
            {
                rocolaOsDestelloBmp = Mapas.Nuevo(64, 4);
                using (SKCanvas g = new SKCanvas(rocolaOsDestelloBmp))
                using (SKShader s = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(64, 0), new[] { new SKColor(190, 255, 220, 0), new SKColor(190, 255, 220, 200), new SKColor(190, 255, 220, 0) }, new float[] { 0f, .5f, 1f }, SKShaderTileMode.Clamp))
                using (SKPaint p = new SKPaint { Shader = s })
                    g.DrawRect(new SKRect(0, 0, 64, 4), p);
            }
            rocolaOsDestelloTex = Upload(IntPtr.Zero, ref rocolaOsDestelloW, ref rocolaOsDestelloH, rocolaOsDestelloBmp, out rocolaOsDestelloU, out rocolaOsDestelloV);
        }

        private readonly RectangleF[] rocolaOsBarras = new RectangleF[24], rocolaOsCartasB = new RectangleF[12], rocolaOsLlegadas = new RectangleF[12];
        private readonly float[] rocolaOsBarrasA = new float[24];
        private int rocolaOsNLlegadas, rocolaOsNAntes; private double rocolaOsLlegoMs = -1e9; private string rocolaOsAntesQuery;

        // (g2048) lo de encima de las piezas (con la ventana quieta)
        private void RocolaOsBusPinta()
        {
            if (!(RocolaOsViva.Luz || RocolaOsViva.Filas)) return;
            Form1 f = RocolaOs.LaRocola;
            if (f == null) return;
            double ahora = AhoraMs(), t = ahora / 1000.0;
            RocolaOsBusEstado e;
            if (!f.RocolaOsBusAhora(out e)) { rocolaOsNAntes = rocolaOsNLlegadas = 0; return; }
            if (RocolaOsViva.Luz)
            {
                if (!e.Cursor.IsEmpty)
                {
                    float s = (float)Math.Sin(t * 4.2);
                    stars.GlowBatchBegin(2);
                    stars.GlowBatchAdd(e.Cursor.X + e.Cursor.Width / 2f, e.Cursor.Y + e.Cursor.Height / 2f, 26f * e.S, 40f * e.S, ((uint)(255 * (.22f + .16f * s)) << 24) | 0x0078AAFFu);
                    if (e.InvitaAncho > 0f) stars.GlowBatchAdd(e.Invita.X, e.Invita.Y, e.InvitaAncho * (1f + .06f * (float)Math.Sin(t * 1.8)), 46f * e.S, ((uint)(255 * (.10f + .07f * (float)Math.Sin(t * 1.8))) << 24) | 0x0078AAFFu);
                    stars.GlowBatchEnd();
                    RocolaOsBusColor(e.Cursor.X, e.Cursor.Y, e.Cursor.Width, e.Cursor.Height, ((uint)(255 * (s > -.2f ? 1f : .35f)) << 24) | 0x008CBEFFu);
                }
                // de una tarjeta a otra, el aro viaja (la elegida ya es la nueva desde el primer cuadro)
                if (rocolaOsLuzCarta.Visto >= ahora - 100.0 && rocolaOsLuzCarta.K < 1f && e.EnCartas)
                {
                    RectangleF q = rocolaOsLuzCarta.Ahora;
                    q.Inflate(-e.MargenCarta, -e.MargenCarta);
                    float a = 1f - rocolaOsLuzCarta.K * .4f, g = 3f * e.S;
                    stars.GlowBatchBegin(1);
                    stars.GlowBatchAdd(q.X + q.Width / 2f, q.Y + q.Height / 2f, q.Width * .55f, q.Height * .8f, ((uint)(110 * a) << 24) | 0x006EA0FFu);
                    stars.GlowBatchEnd();
                    uint c = ((uint)(220 * a) << 24) | 0x00FFFFFFu;
                    RocolaOsBusColor(q.X, q.Y, q.Width, g, c); RocolaOsBusColor(q.X, q.Bottom - g, q.Width, g, c);
                    RocolaOsBusColor(q.X, q.Y + g, g, q.Height - 2 * g, c); RocolaOsBusColor(q.Right - g, q.Y + g, g, q.Height - 2 * g, c);
                }
            }
            if (RocolaOsViva.Filas) RocolaOsBusSpotify(f, ahora, e);
        }
        // «Buscando en Spotify»: el brillo corre parejo por las barras; al llegar la respuesta, un destello cruza esas tarjetas
        private void RocolaOsBusSpotify(Form1 f, double ahora, RocolaOsBusEstado e)
        {
            int nc;
            int n = f.RocolaOsBusBarrasAhora(rocolaOsBarras, rocolaOsBarrasA, rocolaOsCartasB, out nc, ahora);
            if (n == 0 && rocolaOsNAntes > 0 && ReferenceEquals(rocolaOsAntesQuery, e.Query))
            {   // (la 65) solo por donde quedo una tarjeta: si Spotify no trajo nada (o menos), la luz cruzaba casillas que ya no estan, encima de «Sin resultados»
                rocolaOsLlegoMs = ahora; rocolaOsNLlegadas = 0;
                for (int i = 0; i < rocolaOsNAntes; i++) if (f.RocolaOsBusHayCarta(rocolaOsLlegadas[i])) rocolaOsLlegadas[rocolaOsNLlegadas++] = rocolaOsLlegadas[i];
            }
            if (n > 0)
            {
                RocolaOsBusDestelloTex();
                float fase = (float)(ahora % 1100.0 / 1100.0);
                for (int i = 0; i < n; i++)
                {
                    RectangleF b = rocolaOsBarras[i];
                    RocolaOsBusBrillo(b, b.X - 40f * e.S + fase * (b.Width + 80f * e.S), 46f * e.S, rocolaOsBarrasA[i]);
                }
                Array.Copy(rocolaOsCartasB, rocolaOsLlegadas, nc);
                rocolaOsLlegoMs = -1e9;
            }
            rocolaOsNAntes = nc; rocolaOsAntesQuery = e.Query;
            double z = (ahora - rocolaOsLlegoMs) / RocolaOsLlegaMs;
            if (z < 1.6)
            {
                RocolaOsBusDestelloTex();
                for (int i = 0; i < rocolaOsNLlegadas; i++)
                {
                    float k = (float)(z - i * .1);
                    if (k <= 0f || k >= 1f) continue;
                    RectangleF c = rocolaOsLlegadas[i];
                    c.Inflate(-4f * e.S, -2f * e.S);
                    RocolaOsBusBrillo(c, c.X - 60f * e.S + k * (c.Width + 120f * e.S), 60f * e.S, .45f * (1f - k * .5f));
                }
            }
        }

        // ---------------- LA PORTADA QUE VUELA A LA FILA ----------------
        private RectangleF rocolaOsVueloDe; private PointF rocolaOsVueloA; private float rocolaOsVueloFin; private uint rocolaOsVueloColor; private double rocolaOsVueloDesde = -1e9;
        private float rocolaOsVueloU0, rocolaOsVueloV0, rocolaOsVueloU1, rocolaOsVueloV1; private IntPtr rocolaOsVueloTex;
        // Los puntos de la portada ya estan en la textura de las tarjetas: se guarda su trozo (no se sube nada)
        internal void RocolaOsBusDespega(Rectangle de, PointF a, float fin, Color acento)
        {
            rocolaOsVueloDesde = -1e9;
            IntPtr tex = piezaTex[PiezaCartas];
            if (tex == IntPtr.Zero || GetPiezaRect == null) return;
            Rectangle pr = GetPiezaRect(PiezaCartas);
            if (!pr.Contains(de)) return;
            float su = piezaU[PiezaCartas] / Math.Max(1, piezaW[PiezaCartas]), sv = piezaV[PiezaCartas] / Math.Max(1, piezaH[PiezaCartas]);
            rocolaOsVueloU0 = (de.X - pr.X) * su; rocolaOsVueloU1 = (de.Right - pr.X) * su;
            rocolaOsVueloV0 = (de.Y - pr.Y) * sv; rocolaOsVueloV1 = (de.Bottom - pr.Y) * sv;
            rocolaOsVueloTex = tex; rocolaOsVueloDe = de; rocolaOsVueloA = a; rocolaOsVueloFin = fin;
            rocolaOsVueloColor = (uint)acento.ToArgb() & 0x00FFFFFFu;
            rocolaOsVueloDesde = AhoraMs();
        }
        private void RocolaOsBusPunto(float k, out float x, out float y, out float lado)
        {
            x = RocolaOsViva.Mez(rocolaOsVueloDe.X + rocolaOsVueloDe.Width / 2f, rocolaOsVueloA.X, k);
            y = RocolaOsViva.Mez(rocolaOsVueloDe.Y + rocolaOsVueloDe.Height / 2f, rocolaOsVueloA.Y, k) - Height * .117f * (float)Math.Sin(Math.PI * k) * (1f - k * .4f);
            lado = RocolaOsViva.Mez(rocolaOsVueloDe.Width, rocolaOsVueloFin, k);
        }
        // (g2079) encima de todo menos los avisos
        private void RocolaOsBusVueloPinta()
        {
            if (rocolaOsVueloDesde < 0) return;
            double z = (AhoraMs() - rocolaOsVueloDesde) / RocolaOsVueloMs;
            if (z >= 1.6 || rocolaOsVueloTex != piezaTex[PiezaCartas]) { rocolaOsVueloDesde = -1e9; return; }
            if (z >= 1.0)
            {   // llego: un destello en la pastilla
                float q = (float)(1.0 - (z - 1.0) / .6);
                stars.GlowBatchBegin(1);
                stars.GlowBatchAdd(rocolaOsVueloA.X, rocolaOsVueloA.Y, rocolaOsVueloFin * (3f + 3f * (1f - q)), rocolaOsVueloFin * 2f, ((uint)(200 * q) << 24) | 0x008FCBFFu);
                stars.GlowBatchEnd();
                return;
            }
            float x, y, lado;
            stars.GlowBatchBegin(4);
            for (int j = 3; j > 0; j--)
            {
                float kk = RocolaOsViva.Suave((float)(z - j * .07));
                if (kk <= 0f) continue;
                RocolaOsBusPunto(kk, out x, out y, out lado);
                stars.GlowBatchAdd(x, y, 34 - j * 7, ((uint)128 << 24) | rocolaOsVueloColor);
            }
            RocolaOsBusPunto(RocolaOsViva.Suave((float)z), out x, out y, out lado);
            stars.GlowBatchAdd(x, y, lado, ((uint)150 << 24) | rocolaOsVueloColor);
            stars.GlowBatchEnd();
            const uint blanco = 0xFFFFFFFFu;
            float x0 = x - lado / 2f, y0 = y - lado / 2f, x1 = x + lado / 2f, y1 = y + lado / 2f;
            VC(ref rocolaOsBusQuad[0], x0, y0, blanco, rocolaOsVueloU0, rocolaOsVueloV0); VC(ref rocolaOsBusQuad[1], x1, y0, blanco, rocolaOsVueloU1, rocolaOsVueloV0);
            VC(ref rocolaOsBusQuad[2], x1, y1, blanco, rocolaOsVueloU1, rocolaOsVueloV1); VC(ref rocolaOsBusQuad[3], x0, y0, blanco, rocolaOsVueloU0, rocolaOsVueloV0);
            VC(ref rocolaOsBusQuad[4], x1, y1, blanco, rocolaOsVueloU1, rocolaOsVueloV1); VC(ref rocolaOsBusQuad[5], x0, y1, blanco, rocolaOsVueloU0, rocolaOsVueloV1);
            stars.DrawTexturedBatch(rocolaOsVueloTex, rocolaOsBusQuad, 2);
        }
        // (g2088) al soltar la tarjeta
        private void RocolaOsBusSuelta()
        {
            if (rocolaOsDestelloTex != IntPtr.Zero) { Tarjeta.Suelta(rocolaOsDestelloTex); rocolaOsDestelloTex = IntPtr.Zero; }
            rocolaOsDestelloW = rocolaOsDestelloH = 0; rocolaOsVueloDesde = -1e9;
        }
    }

    // lo que el formulario le dice a la tarjeta en cada cuadro (un valor: no pide memoria)
    internal struct RocolaOsBusEstado
    {
        public RectangleF Cursor; public PointF Invita; public float InvitaAncho, S, MargenCarta; public bool EnCartas; public string Query;
    }

    public partial class Form1
    {
        internal bool RocolaOsBusAhora(out RocolaOsBusEstado e)
        {
            e = default(RocolaOsBusEstado);
            if (!searchOpen || searchOverlay == null || !searchOverlay.Nuevo) return false;
            SearchOverlay o = searchOverlay;
            e.S = o.RocolaOsBusEscala;
            RectangleF c = o.RocolaOsBusCursorEn;
            if (!c.IsEmpty && o.RocolaOsBusSinEscribir) { c.Offset(o.Left, o.Top); e.Cursor = c; }
            PointF p; float w;
            if (o.RocolaOsBusInvitacion(out p, out w)) { e.Invita = new PointF(p.X + o.Left, p.Y + o.Top); e.InvitaAncho = w; }
            int carta; e.EnCartas = o.RocolaOsBusFoco(out carta);
            e.MargenCarta = SearchOverlay.RocolaOsBusMargenCarta(e.S);
            e.Query = o.Query;
            return true;
        }
        internal bool RocolaOsBusAbierto { get { return searchOpen && searchOverlay != null && searchOverlay.Nuevo; } }
        internal float RocolaOsBusFilaDyAhora(double ahora) { return searchOpen && searchOverlay != null && searchOverlay.Nuevo ? searchOverlay.RocolaOsBusFilaDy(ahora) : 0f; }
        internal bool RocolaOsBusHayCarta(RectangleF c) { return searchOpen && searchOverlay != null && searchOverlay.RocolaOsBusHayCartaEn((int)(c.X + c.Width / 2f) - searchOverlay.Left, (int)(c.Y + c.Height / 2f) - searchOverlay.Top); }
        internal int RocolaOsBusBarrasAhora(RectangleF[] barras, float[] alfas, RectangleF[] cartas, out int nc, double ahora)
        {
            nc = 0;
            if (!searchOpen || searchOverlay == null || !searchOverlay.Nuevo) return 0;
            int n = searchOverlay.RocolaOsBusBarras(barras, alfas, cartas, out nc, ahora);
            for (int i = 0; i < n; i++) barras[i].Offset(searchOverlay.Left, searchOverlay.Top);
            for (int i = 0; i < nc; i++) cartas[i].Offset(searchOverlay.Left, searchOverlay.Top);
            return n;
        }
        private partial class SearchOverlay
        {
            internal static float RocolaOsBusMargenCarta(float s) { return Px(20, s) + 4; }
        }
    }
}
#endif
