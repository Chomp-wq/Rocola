// (la 59, vidrio_nuevo) EL VIDRIO QUE PARECE VIDRIO, en la lista del disco y en los dos paneles (y las teclas) del buscador.
//   - La tarjeta guarda UNA imagen borrosa del cielo (RocolaOs.Vidrio59Gl.cs), rehecha una vez por segundo y solo si hay vidrio a la
//     vista (el cielo se mueve despacio; al copiarlo hay que pintarlo entero bajo los paneles, y eso es lo unico que cuesta de mas).
//   - La barra de abajo se queda como estaba: con vidrio costaba mas que hoy (no tenia panel que sustituir).
//   - Cada panel la estira OPACA (la orilla la muestra corrida: el grosor) y encima va la imagen del panel de siempre, que ahora lleva
//     horneados el tinte, el brillo, las dos franjas de reflejo y la orilla (Horneada): no hay otra pasada ni nada nuevo por cuadro.
//   - Como es opaca, el cielo de abajo no se pinta (un hueco, como las portadas), salvo en el cuadro en que se copia para la borrosa.
// Con la clave en 0, todo como antes. Si la tarjeta no puede, tambien.
using System;
using System.Drawing;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsVidrio59
    {
        internal const double CadaMs = 1000.0;              // una imagen borrosa nueva como mucho 1 vez por segundo
        internal static volatile bool SinSoporte;
        internal static volatile bool Puesto;               // la clave (RocolaOs.Viva59.cs, el latido)
        internal static bool Va { get { return Puesto && !SinSoporte; } }
        internal static int Clave { get { return Va ? 1 : 0; } }   // para las firmas de lo horneado

        // LO QUE SE HORNEA (encima de la imagen borrosa): el tinte, el brillo de arriba, dos franjas de reflejo, el grosor y la orilla
        internal const int TinteR = 30, TinteG = 44, TinteB = 90;
        internal const float TinteAlfa = 0.60f, BrilloAlfa = 0.07f;
        // las teclas del buscador, tambien de vidrio (solo cambia con que se hornean)
        internal static void Tecla(bool borrar, ref Color fondo, ref Color borde)
        {
            if (!Va) return;
            fondo = borrar ? Color.FromArgb(105, 190, 50, 80) : Color.FromArgb(34, 205, 222, 255);
            borde = borrar ? Color.FromArgb(150, 255, 170, 185) : Color.FromArgb(105, 235, 242, 255);
        }
        internal static float Borde(float s) { return 12f * s; }
        internal static void Horneada(SKCanvas g, SKRect r, float radio, float s)
        {
            using (SKRoundRect rr = new SKRoundRect(r, radio))
            using (SKPaint p = new SKPaint { IsAntialias = true })
            {
                p.Color = new SKColor(TinteR, TinteG, TinteB, (byte)(TinteAlfa * 255f + 0.5f));
                g.DrawRoundRect(rr, p);
                int guardado = g.Save();
                g.ClipRoundRect(rr, SKClipOperation.Intersect, true);
                float alto = Math.Min(r.Height, 170f * s);
                using (SKShader brillo = SKShader.CreateLinearGradient(new SKPoint(r.Left, r.Top), new SKPoint(r.Left, r.Top + alto),
                           new[] { new SKColor(255, 255, 255, (byte)(BrilloAlfa * 255f)), new SKColor(255, 255, 255, 0) }, null, SKShaderTileMode.Clamp))
                using (SKPaint pb = new SKPaint { Shader = brillo }) g.DrawRect(r, pb);
                if (r.Height > 45f * s)
                {   // las dos franjas inclinadas
                    float h = Math.Min(r.Height, 420f * s);
                    using (SKPaint pf = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 11) })
                        for (int i = 0; i < 2; i++)
                        {
                            float x = r.Left + r.Width * (i == 0 ? 0.12f : 0.33f), n = r.Width * (i == 0 ? 0.17f : 0.05f);
                            using (SKPath f = new SKPath())
                            {
                                f.MoveTo(x + h * 0.5f, r.Top); f.LineTo(x + h * 0.5f + n, r.Top); f.LineTo(x + n - h * 0.1f, r.Top + h * 1.2f); f.LineTo(x - h * 0.1f, r.Top + h * 1.2f); f.Close();
                                g.DrawPath(f, pf);
                            }
                        }
                }
                g.RestoreToCount(guardado);
            }
            // la orilla: brillante arriba a la izquierda, suave abajo a la derecha
            float ancho = 1.8f * s;
            using (SKRoundRect rr = new SKRoundRect(new SKRect(r.Left + ancho / 2f, r.Top + ancho / 2f, r.Right - ancho / 2f, r.Bottom - ancho / 2f), Math.Max(0f, radio - ancho / 2f)))
            using (SKShader orilla = SKShader.CreateLinearGradient(new SKPoint(r.Left, r.Top), new SKPoint(r.Left + Math.Min(r.Width, r.Height * 3f), r.Bottom),
                       new[] { new SKColor(255, 255, 255, 235), new SKColor(255, 255, 255, 87), new SKColor(255, 255, 255, 22), new SKColor(255, 255, 255, 56), new SKColor(255, 255, 255, 150) },
                       new[] { 0f, 0.22f, 0.55f, 0.85f, 1f }, SKShaderTileMode.Clamp))
            using (SKPaint p = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = ancho, Shader = orilla }) g.DrawRoundRect(rr, p);
        }

        internal struct Panel { internal float X, Y, W, H, R, Alfa; }
        internal const int CadaCuadros = 5;                 // y nunca en menos de 5 cuadros (los 4 pasos caben y queda uno con huecos)
        // si toca copiar el cielo otra vez (y apunta el reloj y el cuadro)
        internal static bool Toca(double ahora, ref double ultima, bool lista, ref int cuadros)
        {
            cuadros++;
            if (lista && (ahora - ultima < CadaMs || cuadros < CadaCuadros)) return false;
            cuadros = 0;
            ultima = ahora;
            return true;
        }
        // Los huecos del cielo (x0, y0, x1, y1) con los paneles de vidrio: al copiar se quitan los que caen cerca de un panel (lo que
        // alcanza el desenfoque); si no, cada panel opaco pone el suyo, por dentro de sus esquinas. Devuelve cuantos quedan y en
        // 'cambio' los pixeles que se suman (o se restan) a lo que no se pinta. No pide memoria.
        internal static int Recorta(int[] huecos, int n, int cabe, Panel[] v, int nv, bool capturar, int ancho, int alto, int minimo, out long cambio)
        {
            cambio = 0;
            if (capturar)
            {
                int q = 0;
                for (int i = 0; i < n; i++)
                {
                    int o = i * 4; bool toca = false;
                    for (int k = 0; k < nv; k++)
                        if (huecos[o] < v[k].X + v[k].W + 40 && huecos[o + 2] > v[k].X - 40 && huecos[o + 1] < v[k].Y + v[k].H + 40 && huecos[o + 3] > v[k].Y - 40) { toca = true; break; }
                    if (!toca) { Array.Copy(huecos, o, huecos, q * 4, 4); q++; }
                    else cambio -= (long)(huecos[o + 2] - huecos[o]) * (huecos[o + 3] - huecos[o + 1]);
                }
                return q;
            }
            for (int k = 0; k < nv; k++)
            {
                Panel p = v[k];
                if (p.Alfa < 1f) continue;
                // en cruz: todo el panel menos los cuadritos de las cuatro esquinas redondas
                int r = (int)Math.Ceiling(p.R), x0 = Math.Max(0, (int)Math.Ceiling(p.X) + 1), y0 = Math.Max(0, (int)Math.Ceiling(p.Y) + 1);
                int x1 = Math.Min(ancho, (int)(p.X + p.W) - 1), y1 = Math.Min(alto, (int)(p.Y + p.H) - 1);
                n = Pon(huecos, n, cabe, x0, y0 + r, x1, y1 - r, minimo, ref cambio);
                n = Pon(huecos, n, cabe, x0 + r, y0, x1 - r, y0 + r, minimo, ref cambio);
                n = Pon(huecos, n, cabe, x0 + r, y1 - r, x1 - r, y1, minimo, ref cambio);
            }
            return n;
        }
        private static int Pon(int[] huecos, int n, int cabe, int x0, int y0, int x1, int y1, int minimo, ref long cambio)
        {
            if (n >= cabe || x1 - x0 < minimo || y1 - y0 < minimo) return n;
            int o = n * 4;
            huecos[o] = x0; huecos[o + 1] = y0; huecos[o + 2] = x1; huecos[o + 3] = y1;
            cambio += (long)(x1 - x0) * (y1 - y0);
            return n + 1;
        }

        // el brillo de la imagen borrosa: de noche se deja ver mas; con cielo claro, menos (el texto se lee)
        internal static float Brillo(float noche) { return 0.36f + 0.42f * Math.Max(0f, Math.Min(1f, noche)); }
        // el color que queda en el vidrio con un cielo gris 'fondo' (0 a 1): para la prueba de contraste
        internal static double Luminancia(double fondo, float noche)
        {
            double b = fondo * Brillo(noche), a = TinteAlfa, w = BrilloAlfa;
            Func<double, double, double> m = (bb, t) => (bb * (1 - a) + t * a) * (1 - w) + w;
            return RocolaOsVidrio.Lum(m(b * 0.92, TinteR / 255.0), m(b * 0.96, TinteG / 255.0), m(b, TinteB / 255.0));
        }

#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
#if ROCOLA_GPU
            RocolaOsCielo.PonPintor(RocolaOsCieloCapa.TrasFondo, new RocolaOsVidrio59Copia());
            RocolaOsCielo.PonPintor(RocolaOsCieloCapa.AntesDeLaInterfaz, new RocolaOsVidrio59Paneles());
#endif
        }
    }

#if ROCOLA_GPU
    internal sealed class RocolaOsVidrio59Copia : RocolaOsCieloPintor
    {
        internal RocolaOsVidrio59Copia() { Quien = "vidrio_nuevo: la imagen borrosa"; Orden = RocolaOsCieloOrden.Vidrio + 90; }
        internal override void Pinta(GpuPanel p, int capa) { p.RocolaOsVidrio59Copia(); }
    }
    internal sealed class RocolaOsVidrio59Paneles : RocolaOsCieloPintor
    {
        internal RocolaOsVidrio59Paneles() { Quien = "vidrio_nuevo: los paneles"; Orden = RocolaOsCieloOrden.Vidrio + 90; }
        internal override void Pinta(GpuPanel p, int capa) { p.RocolaOsVidrio59Paneles(); }
    }

    internal sealed partial class GpuPanel
    {
        private readonly RocolaOsVidrio59.Panel[] v59 = new RocolaOsVidrio59.Panel[4];
        private int v59N;
        private bool v59Capturar, v59Viejo;
        private double v59Ultima = -1e9, v59Vista = -1e9;
        private int v59Cuadros;
        private readonly Tarjeta.Vtx[] v59V = new Tarjeta.Vtx[RocolaOsVidrio.MaxPuntos * 9];
        private readonly float[] v59X = new float[RocolaOsVidrio.MaxPuntos], v59Y = new float[RocolaOsVidrio.MaxPuntos], v59Xi = new float[RocolaOsVidrio.MaxPuntos], v59Yi = new float[RocolaOsVidrio.MaxPuntos];

        private void V59Pon(Rectangle r, float radio, float alfa)
        {
            if (v59N >= v59.Length || r.Width < 40 || r.Height < 30 || alfa <= 0.004f) return;
            RocolaOsVidrio59.Panel p; p.X = r.X; p.Y = r.Y; p.W = r.Width; p.H = r.Height; p.R = radio; p.Alfa = alfa > 0.999f ? 1f : alfa;
            v59[v59N++] = p;
        }

        // (antes de abrir la escena, tras HuecosDePortadas) que paneles de vidrio va a haber y que huecos dejan
        private void RocolaOsVidrio59Cuadro(bool ventanaEnMarcha)
        {
            v59N = 0; v59Capturar = false;
            if (!RocolaOsVidrio59.Va || stars == null) return;
            if (stars.V59NoPuede) { RocolaOsVidrio59.SinSoporte = true; RocolaOs.Apunta("cielo", "vidrio_nuevo: la tarjeta no pudo hacer la imagen borrosa; los paneles quedan como antes"); return; }
            if (!RocolaOsCielo.Va) return;
            float ui = ControlsOpacity * SceneAlpha();
            if (GlassPieces && GetPiezaRect != null && PiezasN > 0 && piezaTex[0] != IntPtr.Zero && !ventanaEnMarcha)
            {
                Rectangle r = GetPiezaRect(0);
                if (r.Width >= 40) V59Pon(new Rectangle(r.X + 1, r.Y + 1, r.Width - 3, r.Height - 3), Math.Min(28f, Math.Min(r.Width, r.Height) / 4f), ui);
            }
            Form1 fo = RocolaOs.LaRocola;
            if (fo != null && !ventanaEnMarcha)
            {
                Rectangle izq, der; float radio;
                if (fo.RocolaOsVidrio59Buscador(out izq, out der, out radio))
                {
                    float al = ui * PaletteAlpha() * AtrUiAlfa;
                    V59Pon(izq, radio, al); V59Pon(der, radio, al);
                }
            }
            if (v59N == 0) return;
            double ahora = AhoraMs();
            v59Viejo = ahora - v59Vista > 500 || !stars.V59Lista;   // no habia vidrio: se rehace ya, de golpe
            v59Vista = ahora;
            v59Capturar = RocolaOsVidrio59.Toca(ahora, ref v59Ultima, !v59Viejo, ref v59Cuadros);
            long cambio;
            nHuecos = RocolaOsVidrio59.Recorta(huecos, nHuecos, MaxCells + 1, v59, v59N, v59Capturar, Width, Height, (int)HuecoMinimo, out cambio);
            PixelesHueco += cambio;
        }

        internal void RocolaOsVidrio59Copia()
        {
            if (v59N == 0) return;
            stars.V59Avanza(v59Capturar, v59Viejo);
        }

        // cada panel: la imagen borrosa estirada, con la orilla corrida (el grosor) y mas clara
        internal void RocolaOsVidrio59Paneles()
        {
            if (v59N == 0 || !stars.V59Lista) return;
            float k = RocolaOsVidrio59.Brillo(RocolaOsCielo.NocheCuadro);
            float s = Math.Max(0.8f, Height / 1024f);
            for (int q = 0; q < v59N; q++)
            {
                RocolaOsVidrio59.Panel p = v59[q];
                float b = Math.Min(RocolaOsVidrio59.Borde(s), p.H * 0.2f);
                int n = RocolaOsVidrio.Contorno(p.X, p.Y, p.W, p.H, p.R, v59X, v59Y);
                int m = RocolaOsVidrio.Contorno(p.X + b, p.Y + b, p.W - 2 * b, p.H - 2 * b, Math.Max(1.3f, p.R - b), v59Xi, v59Yi);
                if (n < 4 || m < 4) continue;
                if (n != m) { for (int i = 0; i < n; i++) { v59Xi[i] = v59X[i]; v59Yi[i] = v59Y[i]; } }   // (sin esquinas redondas: sin banda)
                uint dentro = V59Color(k, p.Alfa), orilla = V59Color(k + 0.18f, p.Alfa);
                float cx = p.X + p.W * 0.5f, cy = p.Y + p.H * 0.5f;
                Tarjeta.Vtx[] v = v59V; int t = 0;
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    V59V(ref v[t++], cx, cy, cx, cy, 1f, dentro); V59V(ref v[t++], v59Xi[i], v59Yi[i], cx, cy, 1f, dentro); V59V(ref v[t++], v59Xi[j], v59Yi[j], cx, cy, 1f, dentro);
                    // la banda de la orilla: lo de atras, corrido hacia adentro (como en el canto de un vaso)
                    V59V(ref v[t++], v59X[i], v59Y[i], cx, cy, 0.86f, orilla); V59V(ref v[t++], v59X[j], v59Y[j], cx, cy, 0.86f, orilla); V59V(ref v[t++], v59Xi[j], v59Yi[j], cx, cy, 1f, dentro);
                    V59V(ref v[t++], v59X[i], v59Y[i], cx, cy, 0.86f, orilla); V59V(ref v[t++], v59Xi[j], v59Yi[j], cx, cy, 1f, dentro); V59V(ref v[t++], v59Xi[i], v59Yi[i], cx, cy, 1f, dentro);
                }
                stars.V59Malla(v, t / 3, p.Alfa < 1f);
            }
        }
        private static uint V59Color(float k, float alfa)
        {
            int r = (int)(Math.Min(1f, k * 0.92f) * 255f), g = (int)(Math.Min(1f, k * 0.96f) * 255f), b = (int)(Math.Min(1f, k) * 255f);
            return ((uint)(alfa * 255f + 0.5f) << 24) | ((uint)r << 16) | ((uint)g << 8) | (uint)b;
        }
        private void V59V(ref Tarjeta.Vtx v, float x, float y, float cx, float cy, float corre, uint c)
        {
            v.X = x - 0.5f; v.Y = y - 0.5f; v.Z = 0f; v.Rhw = 1f; v.Color = c;
            v.U = (cx + (x - cx) * corre) / Width; v.V = (cy + (y - cy) * corre) / Height;
        }
    }

    public partial class Form1
    {
        // los dos paneles del buscador, en coordenadas de la pantalla (solo con el buscador nuevo abierto y su fondo puesto)
        internal bool RocolaOsVidrio59Buscador(out Rectangle izq, out Rectangle der, out float radio)
        {
            izq = der = Rectangle.Empty; radio = 0f;
            if (!searchOpen || searchOverlay == null || !searchOverlay.Nuevo || !RocolaOsViva.Vidrio) return false;
            return searchOverlay.RocolaOsBusVidrio59(out izq, out der, out radio);
        }
        // (gancho de BakeSongGlassTint, por EnsureSongPiece) el vidrio de la lista del disco
        private static SKBitmap RocolaOsVidrio59Lista(int w, int h)
        {
            SKBitmap b = Rocola.Nativo.Mapas.Nuevo(w, h);
            using (SKCanvas g = new SKCanvas(b))
                RocolaOsVidrio59.Horneada(g, new SKRect(1, 1, w - 2, h - 2), Math.Min(28, Math.Min(w, h) / 4), Math.Max(0.8f, h / 800f));
            return b;
        }
    }
#endif
}
