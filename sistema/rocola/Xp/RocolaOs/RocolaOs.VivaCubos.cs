// (la 59, «Rocola mas viva», rama vcu) LOS CUBOS Y LA ATRACCION: portadas completas en los cubos (viva_cubos), el reflejo del disco
// abierto (viva_piso), el cuarto de vuelta con su halo (viva_giro), la ficha por partes y el mensaje en su pastilla (viva_ficha) y los
// brillos de «Lo mas pedido» (viva_top). Las claves, en RocolaOs.Viva59.cs; en Codigo/ solo hay ganchos de una linea (g2020 a g2034).
// Nada pide memoria por cuadro: los vertices son arreglos fijos y lo que se hornea (la pastilla) se hornea una vez por atraccion.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsVivaCu
    {
        internal static bool Plano;   // el siguiente cubo es una previa plana de la pared: no se toca

        // segun cuanto mide el cubo respecto al alto de la pantalla: la barra, la pared, lo que suena, el disco y la atraccion
        private static readonly float[] Lado = { .066f, .21f, .244f, .38f, .45f };
        private static readonly float[] Cara = { .87f, 1.0f, .87f, .89f, .92f };   // lado de la cara de frente, sobre la caja de XP
        private static readonly float[] Tope = { 1.08f, 1.06f, 1.05f, 1.215f, 1.24f };   // lo mas ancho que puede llegar a verse

        internal static void Antes(IntPtr tex, ref float x, ref float y, ref float w, ref float h, double angulo, int alto)
        {
            bool plano = Plano; Plano = false;
            if (!RocolaOsViva.Cubos || tex == IntPtr.Zero) return;
            if (plano) { float ancho = w * 1.41421356f; x -= (ancho - w) * .5f; w = ancho; return; }   // la previa de la pared: la cara, cuadrada
            Caja(ref x, ref y, ref w, ref h, angulo, alto);
        }

        internal static Rectangle Ancha(Rectangle r)   // la caja de un cubo de frente cuya cara mide justo r
        {
            int b = (int)Math.Round(r.Width * 1.41421356);
            return new Rectangle(r.X - (b - r.Width) / 2, r.Y, b, r.Height);
        }
        private static readonly Dictionary<string, string> claves = new Dictionary<string, string>(StringComparer.Ordinal);
        internal static string ClaveAncha(string k)   // una cadena por disco, una sola vez
        {
            string c;
            if (!claves.TryGetValue(k, out c)) claves[k] = c = "c|" + k;
            return c;
        }

        // La caja de XP (aw x ah, caras de 0,71 aw) pasa a una caja cuyas caras son CUADRADAS: lado e, con la caja e*raiz(2) x e. Al pasar
        // la esquina el cubo se encoge un poco para no salirse de su lugar (el tope).
        internal static void Caja(ref float x, ref float y, ref float w, ref float h, double angulo, int alto)
        {
            float s = Math.Min(w, h);
            if (s < 4f || alto <= 0) return;
            float f = s / alto, k = Cara[0], m = Tope[0];
            int i = 0;
            while (i < Lado.Length - 1 && f > Lado[i + 1]) i++;
            if (f >= Lado[Lado.Length - 1]) { k = Cara[Cara.Length - 1]; m = Tope[Tope.Length - 1]; }
            else if (f > Lado[0])
            {
                float t = (f - Lado[i]) / (Lado[i + 1] - Lado[i]);
                k = Cara[i] + (Cara[i + 1] - Cara[i]) * t; m = Tope[i] + (Tope[i + 1] - Tope[i]) * t;
            }
            float e = k * s;
            float ancho = (float)(Math.Abs(Math.Cos(angulo)) + Math.Abs(Math.Sin(angulo)));
            if (e * ancho > m * s) e = m * s / ancho;
            float cx = x + w * .5f, cy = y + h * .5f, b = e * 1.41421356f;
            x = cx - b * .5f; y = cy - e * .5f; w = b; h = e;
        }

        // LO QUE SUENA, EN GRANDE: el cubo cuadrado se encoge al pasar la esquina, y por el centro quedaba flotando (unos 20 a 35 px sobre la
        // barra). Se apoya abajo, donde llegaba la portada de siempre, y lo que le falta queda arriba. k: cuanto (0 en la barra chica, 1 en grande).
        internal static float Pisa(float x, float y, float w, float h, double angulo, int alto, float k)
        {
            if (!RocolaOsViva.Cubos || k <= 0f) return y;
            float a = x, b = y, c = w, d = h;
            Caja(ref a, ref b, ref c, ref d, angulo, alto);
            return y + (y + h - (b + d)) * Math.Min(1f, k);
        }

        // El angulo del cubo de la atraccion: se mece como siempre, se endereza antes de cambiar de disco y da un cuarto de vuelta.
        internal static double AnguloVitrina(double fase, double mece)
        {
            int idx; float f; Form1.CicloVitrina(fase, 1, out idx, out f);
            if (f > 0f) return RocolaOsViva.Suave(f) * Math.PI / 2;
            double dentro = fase - Math.Floor(fase / Form1.VitrinaCiclo) * Form1.VitrinaCiclo;
            return mece * RocolaOsViva.Suave((float)(Math.Min(dentro, Form1.VitrinaQuieto - dentro) / 1.2));
        }

        // La parte k (0 letrero, 1 titulo, 2 artista, 3 pastillas) de la ficha nueva, t segundos despues de que empieza a entrar.
        internal static void Parte(float t, int k, out float alfa, out float dy)
        {
            float d = t - k * .1f;
            alfa = RocolaOsViva.Lim(d / .2f);
            dy = 20f * (1f - RocolaOsViva.Frena(d / .34f));
        }
        internal static readonly ConditionalWeakTable<SKBitmap, float[]> Cortes = new ConditionalWeakTable<SKBitmap, float[]>();

        // las pastillas de los mensajes, horneadas juntas (un renglon de la imagen por mensaje)
        internal static SKBitmap Pastillas;
        internal static int PastillasVer, PastillaRenglon;
        internal static float[] PastillaAncho, PastillaAlto;

        internal static void Hornea(List<string> lista, float[] anchos, int altoMensaje, int altoFila)
        {
            if (Pastillas != null) { Pastillas.Dispose(); Pastillas = null; }
            if (!RocolaOsViva.Ficha || lista == null || anchos == null || anchos.Length == 0 || anchos.Length != lista.Count) return;
            int n = anchos.Length;
            PastillaAncho = new float[n]; PastillaAlto = new float[n];
            float ancho = 0f, alto = 0f;
            for (int i = 0; i < n; i++)
            {
                PastillaAncho[i] = (float)Math.Ceiling(anchos[i]) + 48f;
                PastillaAlto[i] = Form1.RocolaOsNostEsDia(lista[i]) ? altoFila + 12 : altoMensaje + 14;
                ancho = Math.Max(ancho, PastillaAncho[i]); alto = Math.Max(alto, PastillaAlto[i]);
            }
            PastillaRenglon = (int)alto + 2;
            Pastillas = Rocola.Nativo.Mapas.Nuevo((int)ancho, PastillaRenglon * n);
            using (SKCanvas g = new SKCanvas(Pastillas))
            using (SKPaint fondo = new SKPaint { Color = new SKColor(8, 12, 36, 219), IsAntialias = true })
            using (SKPaint borde = new SKPaint { Color = new SKColor(255, 220, 120, 178), IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.8f })
            {
                g.Clear(SKColors.Transparent);
                for (int i = 0; i < n; i++)
                {
                    SKRect r = new SKRect(1f, i * PastillaRenglon + 1f, PastillaAncho[i] - 1f, i * PastillaRenglon + PastillaAlto[i] - 1f);
                    float radio = Math.Min(28f, r.Height * .5f);
                    g.DrawRoundRect(r, radio, radio, fondo);
                    g.DrawRoundRect(r, radio, radio, borde);
                }
            }
            PastillasVer++;
        }
    }

    // LAS CARAS SUELTAS DEL CUBO (el giro con dos portadas y el reflejo): las mismas cuentas que PreparaCubo.
    internal sealed partial class DispositivoTarjeta
    {
        private readonly Tarjeta.Vtx[] vivaCara = new Tarjeta.Vtx[6];
        private readonly Tarjeta.Vtx[] vivaReflejo = new Tarjeta.Vtx[2 * 2 * 6];
        private static readonly float[] vivaD = { 0f, 74f, 165f };              // hasta donde baja el reflejo (cubo de 346)
        private static readonly uint[] vivaA = { 117u, 41u, 0u };               // .46, .16 y 0

        public void RocolaOsGiro(IntPtr a, float ua, float va, IntPtr b, float ub, float vb, float ax, float ay, float aw, float ah, double angulo, float alfa, double inclina)
        {
            if (dev == IntPtr.Zero || lost || alfa <= .001f || aw < 1f || ah < 1f) return;
            uint av = (uint)(Math.Min(1f, alfa) * 255f + .5f);
            double cx = ax + aw / 2.0, cy = ay + ah / 2.0, R = aw / 2.0, ct = Math.Cos(inclina), st = Math.Sin(inclina);
            for (int k = 0; k < 4; k++)
            {
                double z = Math.Sin(angulo + Math.PI / 2 + k * Math.PI / 2);
                if (z <= 1e-6) continue;
                double p = cx + R * Math.Cos(angulo + Math.PI / 4 + k * Math.PI / 2), q = cx + R * Math.Cos(angulo + Math.PI / 4 + (k + 1) * Math.PI / 2);
                float izq = (float)Math.Round(Math.Min(p, q)), der = (float)Math.Round(Math.Max(p, q));
                if (der - izq < 1f) continue;
                uint g = (uint)(255 - (int)((1.0 - z) * 130));
                bool nueva = k == 3;
                CubeFace(vivaCara, izq, ay, der, ay + ah, cx, cy, ct, st, nueva ? ub : ua, nueva ? vb : va, (av << 24) | (g << 16) | (g << 8) | g);
                Tex(nueva ? b : a); TssModulate(); Blend(3); Draw(vivaCara, 2);
            }
        }

        // El cubo al reves debajo del disco: la misma textura, con la luz bajando hasta nada. Un solo dibujo.
        public void RocolaOsReflejo(IntPtr tex, float um, float vm, float ax, float ay, float aw, float ah, double angulo, float alfa, double inclina)
        {
            if (dev == IntPtr.Zero || lost || tex == IntPtr.Zero || alfa <= .001f || aw < 1f || ah < 1f) return;
            double cx = ax + aw / 2.0, cy = ay + ah / 2.0, R = aw / 2.0, ct = Math.Cos(inclina), st = Math.Sin(inclina);
            double escala = ah / 346.0, espejo = 2.0 * (ay + ah + 7.0 * escala);
            int n = 0;
            for (int k = 0; k < 4; k++)
            {
                double z = Math.Sin(angulo + Math.PI / 2 + k * Math.PI / 2);
                if (z <= 1e-6 || n + 12 > vivaReflejo.Length) continue;
                double p = cx + R * Math.Cos(angulo + Math.PI / 4 + k * Math.PI / 2), q = cx + R * Math.Cos(angulo + Math.PI / 4 + (k + 1) * Math.PI / 2);
                double izq = Math.Round(Math.Min(p, q)), der = Math.Round(Math.Max(p, q));
                if (der - izq < 1) continue;
                uint g = (uint)(255 - (int)((1.0 - z) * 130)), gris = (g << 16) | (g << 8) | g;
                for (int f = 0; f < 2; f++)
                {
                    double y0 = ay + ah - vivaD[f] * escala, y1 = ay + ah - vivaD[f + 1] * escala;
                    float v0 = (float)(1.0 - vivaD[f] * escala / ah) * vm, v1 = (float)(1.0 - vivaD[f + 1] * escala / ah) * vm;
                    uint c0 = ((uint)(vivaA[f] * alfa) << 24) | gris, c1 = ((uint)(vivaA[f + 1] * alfa) << 24) | gris;
                    VivaPunto(ref vivaReflejo[n], izq, y0, cx, cy, ct, st, espejo, c0, 0f, v0);
                    VivaPunto(ref vivaReflejo[n + 1], der, y0, cx, cy, ct, st, espejo, c0, um, v0);
                    VivaPunto(ref vivaReflejo[n + 2], der, y1, cx, cy, ct, st, espejo, c1, um, v1);
                    vivaReflejo[n + 3] = vivaReflejo[n]; vivaReflejo[n + 4] = vivaReflejo[n + 2];
                    VivaPunto(ref vivaReflejo[n + 5], izq, y1, cx, cy, ct, st, espejo, c1, 0f, v1);
                    n += 6;
                }
            }
            if (n == 0) return;
            Tex(tex); TssModulate(); Blend(3); Draw(vivaReflejo, n / 3);
        }
        private static void VivaPunto(ref Tarjeta.Vtx v, double x, double y, double cx, double cy, double ct, double st, double espejo, uint c, float u, float vv)
        {
            float ox, oy; RotP((float)x, (float)y, cx, cy, ct, st, out ox, out oy);
            CFV(ref v, ox, (float)(espejo - oy), c, u, vv);
        }
    }

    internal sealed partial class GpuStarfield
    {
        public void RocolaOsGiro(IntPtr a, float ua, float va, IntPtr b, float ub, float vb, float x, float y, float w, float h, double angulo, float alfa, double inclina)
        { if (Ok) gpu.RocolaOsGiro(a, ua, va, b, ub, vb, x, y, w, h, angulo, alfa, inclina); }
        public void RocolaOsReflejo(IntPtr tex, float um, float vm, float x, float y, float w, float h, double angulo, float alfa, double inclina)
        { if (Ok) gpu.RocolaOsReflejo(tex, um, vm, x, y, w, h, angulo, alfa, inclina); }
    }

    internal sealed partial class GpuPanel
    {
        private readonly SKBitmap[] vivaDe = new SKBitmap[2];
        private readonly uint[] vivaColor = new uint[2];
        private int vivaSig;

        // el color de una portada (se calcula una vez por portada; se guardan dos: la de ahora y la que entra)
        private uint VivaColor(SKBitmap b)
        {
            for (int i = 0; i < 2; i++) if (ReferenceEquals(vivaDe[i], b)) return vivaColor[i];
            uint c;
            if (b == null || !ColorDePortada(b, NebColor | 0xFF000000u, out c)) c = 0xFF7090E0u;
            vivaDe[vivaSig] = b; vivaColor[vivaSig] = c; vivaSig ^= 1;
            return c;
        }

        // g2101: la casilla elegida no pinta su portada plana ni su contorno: quedaban a la vista cuando el cubo se encoge en la esquina
        private bool RocolaOsVivaTapada(ref GpuGridCell c, GpuCubeState cs)
        {
            // tambien la casilla del cubo de relevo (la que acaba de soltar la eleccion): se encoge al girar y asomaba la portada plana
            bool relevo = cs.Relay.Has && relTex != IntPtr.Zero && Math.Abs(cs.Relay.X + cs.Relay.W * .5f - c.X - c.W * .5f) < c.W * .25f
                && Math.Abs(cs.Relay.Y + cs.Relay.H * .5f - c.Y - c.H * .5f) < c.H * .25f;
            if (!RocolaOsViva.Cubos || !(relevo || (c.Sel && cs.Sel.Has && selTexA != IntPtr.Zero))) return false;
            c.Layout.TopAt = c.Layout.BottomAt = c.Layout.LeftAt = c.Layout.RightAt = c.Layout.FaceAt = Rectangle.Empty;   // (23-12-2026) FaceAt: la pastilla del genero y el NUEVO van debajo del cubo y asomaban cortados al girar
            return true;
        }

        // g2200 y g2201: los huecos del cielo (lo que no se pinta) usan LA MISMA cuenta que la portada plana. Si una casilla no pinta
        // su portada (g2101), bajo ella el cielo se pinta entero: si no, quedaban restos del cuadro anterior.
        private GpuCubeState vivaCs;
        private void RocolaOsVivaCs(GpuCubeState cs) { vivaCs = cs; }
        private bool RocolaOsVivaSinHueco(ref GpuGridCell c)   // (c es una copia: RocolaOsVivaTapada le borra los contornos)
        { return (c.Sel && RocolaOsViva.Cubos) || RocolaOsVivaTapada(ref c, vivaCs); }

        // g2182: con los cubos cuadrados el de la elegida es mas ancho que el contorno: se vuelve a pintar encima, como en la maqueta
        private void RocolaOsVivaMarcoEncima()
        {
            if (!RocolaOsViva.Cubos || !ShowAlbum || !(WallOpacity * 255f >= 1f) || contourTex == IntPtr.Zero || GetContourRect == null) return;
            Rectangle r = GetContourRect();
            if (r.Width > 0 && r.Height > 0) stars.DrawQuad(contourTex, contourQuad);   // (contourQuad ya quedo puesto antes de los cubos)
        }

        // g2021: antes del cubo elegido. true = ya se dibujo (el giro), no dibujar el de XP.
        private bool RocolaOsVivaSel(ref GpuCubeState cs)
        {
            if (!cs.Sel.Has) return false;
            if (sceneMode == 3 && RocolaOsViva.Piso)
            {
                cs.Sel.Tilt *= .3f;
                float alfa = ShowAlbum ? WallOpacity : 1f;
                float x = cs.Sel.X, y = cs.Sel.Y, w = cs.Sel.W, h = cs.Sel.H;
                if (RocolaOsViva.Cubos && selTexA != IntPtr.Zero) RocolaOsVivaCu.Caja(ref x, ref y, ref w, ref h, cs.Sel.Angle, Height);
                stars.RocolaOsReflejo(selTexA, selUA, selVA, x, y, w, h, cs.Sel.Angle, alfa, cs.Sel.Tilt);
                if (selTexA != IntPtr.Zero)
                {
                    stars.GlowBatchBegin(1);
                    stars.GlowBatchAdd(x + w * .5f, y + h * 1.02f, h * .84f, h * .038f, FadeArgb(0x6B000000u | (VivaColor(cs.Sel.CoverA) & 0xFFFFFFu), alfa));
                    stars.GlowBatchEnd();
                }
                return false;
            }
            if (sceneMode != 4 || !RocolaOsViva.Giro || !atrCuadro.Has || !atrCuadro.Vitrina || atrCuadro.VitrinaA <= .003f || selTexA == IntPtr.Zero) return false;
            bool gira = cs.Sel.CoverB != null && cs.Sel.Fade > .002f && selTexB != IntPtr.Zero;
            float va = atrCuadro.VitrinaA * SceneAlpha() * ControlsOpacity;
            uint color = VivaColor(cs.Sel.CoverA);
            if (gira) color = MezclaArgb(color, VivaColor(cs.Sel.CoverB), RocolaOsViva.Suave(cs.Sel.Fade));
            color &= 0xFFFFFFu;
            float cx = cs.Sel.X + cs.Sel.W * .5f, cy = cs.Sel.Y + cs.Sel.H * .5f, s = cs.Sel.H;
            float luz = .42f + .06f * (float)Math.Sin(AhoraMs() / 1000.0 * 1.3);
            stars.GlowBatchBegin(2);
            stars.GlowBatchAdd(cx, cy, s * .93f, ((uint)(luz * va * 255f) << 24) | color);
            stars.GlowBatchAdd(cx, cy + s * .548f, s * .72f, s * .087f, ((uint)(.45f * va * 255f) << 24) | color);
            stars.GlowBatchEnd();
            if (!gira) return false;
            float bx = cs.Sel.X, by = cs.Sel.Y, bw = cs.Sel.W, bh = cs.Sel.H;
            if (RocolaOsViva.Cubos) RocolaOsVivaCu.Caja(ref bx, ref by, ref bw, ref bh, cs.Sel.Angle, Height);
            stars.RocolaOsGiro(selTexA, selUA, selVA, selTexB, selUB, selVB, bx, by, bw, bh, cs.Sel.Angle, 1f, cs.Sel.Tilt);
            return true;
        }

        private IntPtr vivaPastTex; private int vivaPastVer, vivaPastBw, vivaPastBh; private float vivaPastU, vivaPastV;
        private readonly Tarjeta.Vtx[] vivaLuzV = new Tarjeta.Vtx[12];

        // g2026: la pastilla del mensaje, debajo de su brillo y de su letra
        private void RocolaOsVivaPastilla(GpuAtraccion a, float esc)
        {
            SKBitmap b = RocolaOsVivaCu.Pastillas;
            if (!RocolaOsViva.Ficha || b == null) return;
            int k = a.MsgFila;
            if (k < 0 || k >= RocolaOsVivaCu.PastillaAncho.Length) return;
            float alfa = a.MsgA * a.VitrinaA * esc;
            if (alfa <= .003f) return;
            if (vivaPastVer != RocolaOsVivaCu.PastillasVer || vivaPastTex == IntPtr.Zero)
            { vivaPastTex = Upload(vivaPastTex, ref vivaPastBw, ref vivaPastBh, b, out vivaPastU, out vivaPastV); vivaPastVer = RocolaOsVivaCu.PastillasVer; }
            float pw = RocolaOsVivaCu.PastillaAncho[k], ph = RocolaOsVivaCu.PastillaAlto[k];
            float x = a.MsgX - 24f, y = a.BrilloY - ph * .5f;
            float v0 = k * RocolaOsVivaCu.PastillaRenglon / (float)b.Height * vivaPastV, v1 = v0 + ph / b.Height * vivaPastV;
            QuadUV(atrQuad, x, y, x + pw, y + ph, 0f, v0, pw / b.Width * vivaPastU, v1, Alfa(alfa));
            stars.DrawQuad(vivaPastTex, atrQuad);
            // un reflejo cruza la pastilla una vez por mensaje
            float r = ((float)(AhoraMs() % Form1.MensajeMs) / 1000f - .5f) / 1.1f;
            if (r <= 0f || r >= 1f) return;
            float x0 = x + ph * .5f, x1 = x + pw - ph * .5f;
            float centro = x - pw * .6f + pw * 2.2f * r, medio = pw * .22f, sesgo = ph * .18f;
            float orilla = Math.Min(centro - x0, x1 - centro) / medio;   // (23-12-2026) entra y sale apagandose: con su centro fuera quedaba un rectangulo claro cortado a plomo
            if (orilla <= 0f) return;
            uint luz = ((uint)(70f * alfa * Math.Min(1f, orilla)) << 24) | 0xFFFFFFu, nada = 0x00FFFFFFu;
            VivaBanda(0, centro - medio, centro, nada, luz, x0, x1, y + 3f, y + ph - 3f, sesgo);
            VivaBanda(6, centro, centro + medio, luz, nada, x0, x1, y + 3f, y + ph - 3f, sesgo);
            stars.DrawMeshAdd(vivaLuzV, 4);
        }
        private void VivaBanda(int o, float a, float b, uint ca, uint cb, float x0, float x1, float y0, float y1, float sesgo)
        {
            float a0 = Math.Max(x0, Math.Min(x1, a)), b0 = Math.Max(x0, Math.Min(x1, b));
            float a1 = Math.Max(x0, Math.Min(x1, a - sesgo)), b1 = Math.Max(x0, Math.Min(x1, b - sesgo));
            V3(vivaLuzV, o, a0, y0, ca); V3(vivaLuzV, o + 1, b0, y0, cb); V3(vivaLuzV, o + 2, b1, y1, cb);
            V3(vivaLuzV, o + 3, a0, y0, ca); V3(vivaLuzV, o + 4, b1, y1, cb); V3(vivaLuzV, o + 5, a1, y1, ca);
        }

        // g2027: al soltar la atraccion
        private void RocolaOsVivaSuelta()
        {
            if (vivaPastTex != IntPtr.Zero) { Tarjeta.Suelta(vivaPastTex); vivaPastTex = IntPtr.Zero; }
            vivaPastVer = vivaPastBw = vivaPastBh = 0; vivaDe[0] = vivaDe[1] = null; RocolaOsFichaHaloSuelta();
        }

        // g2024: la ficha que entra, por partes (cuatro trozos de la misma imagen en un solo dibujo)
        private bool RocolaOsVivaRayas(int s, float x, float y, SKBitmap b, float alfa)
        {
            if (!RocolaOsViva.Ficha || !ReferenceEquals(b, atrCuadro.FichaB)) return false;
            float[] c;
            if (!RocolaOsVivaCu.Cortes.TryGetValue(b, out c)) return false;
            float t = (Form1.RocolaOsVivaFichaEnt - .5f) * (float)(Form1.VitrinaCiclo - Form1.VitrinaQuieto);
            float h = b.Height, w = b.Width;
            int n = 0;
            for (int k = 0; k < 4; k++)
            {
                float pa, dy; RocolaOsVivaCu.Parte(t, k, out pa, out dy);
                float y0 = k == 0 ? 0f : c[k - 1], y1 = k == 3 ? h : Math.Min(h, c[k]);
                if (pa <= 0f || y1 - y0 < 1f) continue;
                QuadUV(atrFilas, n * 6, x, y + y0 + dy, x + w, y + y1 + dy, 0f, y0 / h * vitTexV[s], vitTexU[s], y1 / h * vitTexV[s], Alfa(alfa * pa));
                n++;
            }
            if (n > 0) stars.DrawTexturedBatch(vitTex[s], atrFilas, n * 2);
            return true;
        }

        // g2029: «Lo mas pedido» con vida: el 1 respira, las puntas laten, un brillo baja por las barras y un reflejo cruza el letrero
        private int VivaTopMas { get { return RocolaOsViva.Top ? 12 : 0; } }
        private void RocolaOsVivaTop(GpuAtraccion a, float esc, int nb)
        {
            if (!RocolaOsViva.Top || a.Filas <= 0 || a.FilaA == null) return;
            double ms = AhoraMs();
            float t = (float)(ms % 100000.0) / 1000f;
            float r = ((float)(ms % 6000.0) / 1000f) / 1.1f;
            if (r < 1f && a.CabA > .003f)
            {
                // el reflejo del letrero es una luz ovalada sin orillas, que nace y se apaga sola (la caja del titulo no tiene fondo:
                // una banda recortada se veia como un rectangulo flotando en el cielo)
                float w = a.TopBmp.Width * .72f, medio = w * .16f;
                stars.GlowBatchAdd(a.TopX + w * r, a.TopY + a.CabH * .5f, medio, a.CabH * .5f,
                    ((uint)(46f * a.CabA * esc * (float)Math.Sin(Math.PI * r)) << 24) | 0xFFFFFFu);
            }
            float uno = a.FilaA[0] * esc;
            if (uno > .003f)
                stars.GlowBatchAdd(a.TopX + a.FilaDx[0] + a.FilaH * .4f, a.TopY + a.FilasY + a.FilaH * .5f, a.FilaH * 1.35f, a.FilaH * .8f,
                    ((uint)((.3f + .12f * (float)Math.Sin(t * 2f)) * uno * 255f) << 24) | 0x00FFC850u);
            for (int i = 0; i < nb && i < 5; i++)
            {
                float fa = a.FilaA[i] * esc, largo = a.BarraW * a.BarraLargo[i] * a.Barra[i];
                if (fa <= .003f || largo < 8f) continue;
                float bx = a.TopX + a.FilaDx[i] + a.BarraX, by = a.TopY + a.FilasY + i * a.FilaH + a.BarraDy + a.BarraH * .5f;
                stars.GlowBatchAdd(bx + largo - a.BarraH * .3f, by, a.BarraH * (1.5f + .45f * (float)Math.Sin(t * 3f + i)), ((uint)(.5f * fa * 255f) << 24) | 0x00FFE282u);
                float corre = (t * .9f + 5 - i) % 5f;
                if (corre < 1f && a.Barra[i] >= 1f)
                    stars.GlowBatchAdd(bx + largo * corre, by, Math.Max(24f, Math.Min(70f, largo * .25f)), a.BarraH * 1.3f,
                        ((uint)(.9f * fa * (float)Math.Sin(Math.PI * corre) * 255f) << 24) | 0x00FFFFE6u);
            }
        }
    }

    public partial class Form1
    {
        internal static float RocolaOsVivaFichaEnt;   // cuanto va del cambio de disco (0 a 1), para las partes de la ficha

        // g2023: con la ficha por partes, la nueva se pinta entera desde la mitad del cambio (cada parte trae su alfa y su sitio)
        private static void RocolaOsVivaFichaF(float f, ref float na, ref float ndy)
        {
            RocolaOsVivaFichaEnt = f;
            if (!RocolaOsViva.Ficha) return;
            na = f > .5f ? 1f : 0f; ndy = 0f;
        }
        // g2025: donde se parte la ficha horneada
        private static void RocolaOsVivaCortes(SKBitmap b, float a, float c, float d) { RocolaOsVivaCu.Cortes.AddOrUpdate(b, new[] { a, c, d }); if (RocolaOs.Activo) RocolaOsFichaHalo.Hornea(b); }
    }
}
