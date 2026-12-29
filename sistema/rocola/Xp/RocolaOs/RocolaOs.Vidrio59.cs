// (la 59, vidrio_nuevo) EL VIDRIO QUE PARECE VIDRIO, en la lista del disco y en los dos paneles (y las teclas) del buscador.
//   - La tarjeta guarda UNA imagen borrosa del cielo (RocolaOs.Vidrio59Gl.cs) y le hornea ahi mismo, a 1/8, el tinte, el brillo de
//     arriba y las dos franjas de reflejo. Cada panel la estira OPACA (la orilla la muestra corrida: el grosor) y encima solo va
//     la raya de la orilla (Horneada): ningun panel entero se mezcla dos veces.
//   - Como es opaco, el cielo de abajo no se pinta (un hueco, como las portadas). Para refrescar la borrosa (1 vez por segundo,
//     y solo con vidrio a la vista) se deja sin hueco UNA franja (un dieciseisavo) en cada cuadro: no hay ningun cuadro que pinte todo.
//   - La barra de abajo se queda como estaba: con vidrio costaba mas que hoy (no tenia panel que sustituir).
// Con la clave en 0, todo como antes. Si la tarjeta no puede, tambien.
using System;
using System.Drawing;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsVidrio59
    {
        internal const double CadaMs = 1000.0;              // una imagen borrosa nueva como mucho 1 vez por segundo
        internal const int Franjas = 16, Margen = 32;        // en cuantos cuadros se copia y cuanto se copia de mas alrededor
        internal static volatile bool SinSoporte;
        internal static volatile bool Puesto;               // la clave (RocolaOs.Viva59.cs, el latido)
        internal static bool Va { get { return Puesto && !SinSoporte && RocolaOsCielo.Va; } }   // (sin el cielo nuevo no hay de donde copiar)
        internal static int Clave { get { return Va ? 1 : 0; } }   // para las firmas de lo horneado

        // EL TINTE, el brillo de arriba y las franjas van en la imagen borrosa. Se hornean 1/Dentro mas claros: el panel se pinta
        // con Dentro y la banda de la orilla con 1, que asi sale mas clara.
        internal const int TinteR = 30, TinteG = 44, TinteB = 90;
        internal const float Dentro = 0.8f;
        internal const float TinteAlfa = 0.52f, BrilloAlfa = 0.16f, FranjaAlfa = 0.055f;
        // las teclas del buscador, tambien de vidrio (solo cambia con que se hornean)
        internal static void Tecla(bool borrar, ref Color fondo, ref Color borde)
        {
            if (!Va) return;
            fondo = borrar ? Color.FromArgb(105, 190, 50, 80) : Color.FromArgb(34, 205, 222, 255);
            borde = borrar ? Color.FromArgb(150, 255, 170, 185) : Color.FromArgb(105, 235, 242, 255);
        }
        // las otras piezas que van sobre el vidrio: tarjetas, sugerencias, la caja de escribir y la fila elegida
        internal static Color Carta(Color antes, bool elegida) { return !Va ? antes : elegida ? Color.FromArgb(150, 112, 137, 187) : Color.FromArgb(104, 12, 18, 46); }
        // (la elegida ya trae sumado el color de la de abajo, que con ella encima no se pinta, y el resplandor azul que ahora tapa mas: g880, RocolaOsTapaCarta)
        internal static Color Orilla(Color antes) { return Va ? Color.FromArgb(92, 235, 242, 255) : antes; }
        internal static Color Fila(Color antes) { return Va ? Color.FromArgb(70, 205, 222, 255) : antes; }
        internal static Color FilaOrilla(Color antes) { return Va ? Color.FromArgb(180, 240, 246, 255) : antes; }
        internal static readonly Color GrisVidrio = Color.FromArgb(222, 232, 251);   // (con el brillo de arriba llega a contraste 4,5)
        internal static Color Gris(Color antes) { return Va ? GrisVidrio : antes; }
        internal static float Borde(float s) { return 12f * s; }
        // lo unico que se hornea y va encima de la imagen borrosa: la raya de la orilla
        internal static void Horneada(SKCanvas g, SKRect r, float radio, float s)
        {
            // la orilla: brillante arriba a la izquierda, suave abajo a la derecha
            float ancho = 1.8f * s;
            using (SKRoundRect rr = new SKRoundRect(new SKRect(r.Left + ancho / 2f, r.Top + ancho / 2f, r.Right - ancho / 2f, r.Bottom - ancho / 2f), Math.Max(0f, radio - ancho / 2f)))
            using (SKShader orilla = SKShader.CreateLinearGradient(new SKPoint(r.Left, r.Top), new SKPoint(r.Left + Math.Min(r.Width, r.Height * 3f), r.Bottom),
                       new[] { new SKColor(255, 255, 255, 235), new SKColor(255, 255, 255, 87), new SKColor(255, 255, 255, 22), new SKColor(255, 255, 255, 56), new SKColor(255, 255, 255, 150) },
                       new[] { 0f, 0.22f, 0.55f, 0.85f, 1f }, SKShaderTileMode.Clamp))
            using (SKPaint p = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = ancho, Shader = orilla }) g.DrawRoundRect(rr, p);
        }

        internal struct Panel { internal float X, Y, W, H, R, Alfa; }
        internal const int CadaCuadros = 24;                // y nunca en menos cuadros (las franjas y las copias chicas caben)
        // si toca copiar el cielo otra vez (y apunta el reloj y el cuadro)
        internal static bool Toca(double ahora, ref double ultima, bool lista, ref int cuadros)
        {
            cuadros++;
            if (lista && (ahora - ultima < CadaMs || cuadros < CadaCuadros)) return false;
            cuadros = 0;
            ultima = ahora;
            return true;
        }
        // lo que se copia del cielo: la caja de todos los paneles, con su margen, sin salirse de la pantalla
        internal static void Region(Panel[] v, int nv, int ancho, int alto, out int x0, out int y0, out int x1, out int y1)
        {
            x0 = ancho; y0 = alto; x1 = y1 = 0;
            for (int k = 0; k < nv; k++)
            {
                x0 = Math.Min(x0, (int)v[k].X - Margen); y0 = Math.Min(y0, (int)v[k].Y - Margen);
                x1 = Math.Max(x1, (int)Math.Ceiling(v[k].X + v[k].W) + Margen); y1 = Math.Max(y1, (int)Math.Ceiling(v[k].Y + v[k].H) + Margen);
            }
            x0 = Math.Max(0, x0); y0 = Math.Max(0, y0); x1 = Math.Max(x0, Math.Min(ancho, x1)); y1 = Math.Max(y0, Math.Min(alto, y1));
        }
        // Los huecos del cielo (x0, y0, x1, y1) con los paneles de vidrio: cada panel opaco pone el suyo, por dentro de sus esquinas,
        // y a todos se les quita la franja que hay que pintar para copiarla (vacia si no toca). Devuelve cuantos quedan y en
        // 'cambio' los pixeles que se suman (o se restan) a lo que no se pinta. No pide memoria.
        internal static int Recorta(int[] huecos, int n, int cabe, Panel[] v, int nv, int fx0, int fy0, int fx1, int fy1, int ancho, int alto, int minimo, out long cambio)
        {
            cambio = 0;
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
            if (fx1 > fx0 && fy1 > fy0) n = Quita(huecos, n, cabe, fx0, fy0, fx1, fy1, minimo, ref cambio);
            return n;
        }
        // quita un rectangulo de todos los huecos: de cada uno quedan hasta cuatro trozos
        private static int Quita(int[] huecos, int n, int cabe, int fx0, int fy0, int fx1, int fy1, int minimo, ref long cambio)
        {
            for (int i = 0; i < n; i++)
            {
                int o = i * 4, x0 = huecos[o], y0 = huecos[o + 1], x1 = huecos[o + 2], y1 = huecos[o + 3];
                if (x0 >= fx1 || x1 <= fx0 || y0 >= fy1 || y1 <= fy0) continue;
                cambio -= (long)(x1 - x0) * (y1 - y0);
                n--;
                Array.Copy(huecos, n * 4, huecos, o, 4);   // el ultimo ocupa su lugar (y se mira en la vuelta que sigue)
                i--;
                n = Pon(huecos, n, cabe, x0, y0, x1, Math.Min(y1, fy0), minimo, ref cambio);
                n = Pon(huecos, n, cabe, x0, Math.Max(y0, fy1), x1, y1, minimo, ref cambio);
                n = Pon(huecos, n, cabe, x0, Math.Max(y0, fy0), Math.Min(x1, fx0), Math.Min(y1, fy1), minimo, ref cambio);
                n = Pon(huecos, n, cabe, Math.Max(x0, fx1), Math.Max(y0, fy0), x1, Math.Min(y1, fy1), minimo, ref cambio);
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
        internal static float Brillo(float noche) { return 0.54f + 0.20f * Math.Max(0f, Math.Min(1f, noche)); }
        // el color que queda en el vidrio con un cielo gris 'fondo' (0 a 1) donde pega el brillo 'w': para la prueba de contraste
        internal static double Luminancia(double fondo, float noche, double w)
        {
            double b = fondo * Brillo(noche), a = TinteAlfa;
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
        private readonly RocolaOsVidrio59.Panel[] v59 = new RocolaOsVidrio59.Panel[4], v59Bus = new RocolaOsVidrio59.Panel[2];
        private int v59N, v59BusN;
        private double v59Ultima = -1e9, v59Vista = -1e9;
        private int v59Cuadros, v59Franja = -1, v59Firma;
        private bool v59Copiar, v59Hornear;                  // este cuadro: hay franja que copiar; hay que rehornear los reflejos
        private int v59Fx0, v59Fy0, v59Fx1, v59Fy1;          // la franja de este cuadro
        private int v59Rx0, v59Ry0, v59Rx1, v59Ry1;          // lo que ya esta copiado
        private readonly Tarjeta.Vtx[] v59V = new Tarjeta.Vtx[RocolaOsVidrio.MaxPuntos * 9 * 4];   // los triangulos de todos los paneles
        private readonly Tarjeta.Vtx[] v59Raya = new Tarjeta.Vtx[48];
        private readonly float[] v59X = new float[RocolaOsVidrio.MaxPuntos], v59Y = new float[RocolaOsVidrio.MaxPuntos], v59Xi = new float[RocolaOsVidrio.MaxPuntos], v59Yi = new float[RocolaOsVidrio.MaxPuntos];

        private static float V59Radio(float w, float h) { return Math.Min(28f, Math.Min(w, h) / 4f); }
        private void V59Pon(float x, float y, float w, float h, float radio, float alfa)
        {
            if (v59N >= v59.Length || w < 40 || h < 30 || alfa <= 0.004f) return;
            RocolaOsVidrio59.Panel p; p.X = x; p.Y = y; p.W = w; p.H = h; p.R = radio; p.Alfa = alfa > 0.999f ? 1f : alfa;
            v59[v59N++] = p;
        }
        // viva_lista: la lista entra desde la derecha y apareciendo (RocolaOs.VivaPared.cs, RocolaOsVpaPieza): el vidrio va con ella
        private void V59Entrada(out float dx, out float z)
        {
            dx = 0f; z = 1f;
            if (!vpaEnDisco || !vpaEntrando) return;
            z = RocolaOsViva.Frena(((float)((AhoraMs() - vpaAbre) / (1000.0 * RocolaOsVpa.Lento)) - .02f) / .24f);
            dx = 26f * (Height / 1024f) * (1f - z);
        }

        // (antes de abrir la escena, tras HuecosDePortadas) que paneles de vidrio va a haber y que huecos dejan
        private void RocolaOsVidrio59Cuadro(GpuWin gw)
        {
            v59N = 0; v59Copiar = v59Hornear = false; RocolaOsF6Ventana(gw); RocolaOsTapada67.Nada();
            if (!RocolaOsVidrio59.Va || stars == null) return;
            if (stars.V59NoPuede) { RocolaOsVidrio59.SinSoporte = true; RocolaOs.Apunta("cielo", "vidrio_nuevo: la tarjeta no pudo hacer la imagen borrosa; los paneles quedan como antes"); return; }
            double ahora = AhoraMs();
            float ui = ControlsOpacity * SceneAlpha();
            if (GlassPieces && GetPiezaRect != null && PiezasN > 0 && piezaTex[0] != IntPtr.Zero)
            {
                Rectangle r = GetPiezaRect(0); float dx, z; V59Entrada(out dx, out z);
                if (r.Width >= 40) V59Pon(r.X + 1 + dx, r.Y + 1, r.Width - 3, r.Height - 3, V59Radio(r.Width, r.Height), ui * z);
            }
            // los del buscador; mientras su ventana se abre o se cierra, se mueven y aparecen con ella
            Form1 fo = RocolaOs.LaRocola;
            Rectangle izq, der; float radio;
            if (fo != null && fo.RocolaOsVidrio59Buscador(out izq, out der, out radio))
            {
                float al = ui * PaletteAlpha() * AtrUiAlfa;
                v59BusN = 0;
                foreach (bool otro in V59Dos)
                {
                    Rectangle q = otro ? der : izq;
                    if (q.IsEmpty) continue;
                    RocolaOsVidrio59.Panel p; p.X = q.X; p.Y = q.Y; p.W = q.Width; p.H = q.Height; p.R = radio; p.Alfa = al;
                    v59Bus[v59BusN++] = p;
                }
            }
            else if (!gw.Has) v59BusN = 0;   // (al cerrarse ya no hay buscador, pero su ventana sigue en la pantalla: los mismos de antes)
            for (int i = 0; i < v59BusN; i++)
            {
                RocolaOsVidrio59.Panel p = v59Bus[i];
                if (!gw.Has) { V59Pon(p.X, p.Y, p.W, p.H, p.R, p.Alfa); continue; }
                float cx = Width * 0.5f, cy = Height * 0.5f;
                V59Pon(cx + (p.X - cx) * gw.Scale, cy + (p.Y - cy) * gw.ScaleY + gw.Dy, p.W * gw.Scale, p.H * gw.ScaleY, p.R, ui * Math.Min(1f, gw.Alpha));
            }
            if (v59N == 0) return;

            int rx0, ry0, rx1, ry1;
            RocolaOsVidrio59.Region(v59, v59N, Width, Height, out rx0, out ry0, out rx1, out ry1);
            bool nuevo = ahora - v59Vista > 500 || !stars.V59Lista;                                  // no habia vidrio
            bool fuera = rx0 < v59Rx0 || ry0 < v59Ry0 || rx1 > v59Rx1 || ry1 > v59Ry1;              // o cambio de sitio
            v59Vista = ahora;
            int firma = 17;
            for (int i = 0; i < v59N; i++) firma = unchecked((firma * 31 + (int)v59[i].W) * 31 + (int)v59[i].H);
            if (nuevo || (fuera && !gw.Has))
            {   // de golpe: todo en este cuadro
                v59Rx0 = v59Fx0 = rx0; v59Ry0 = v59Fy0 = ry0; v59Rx1 = v59Fx1 = rx1; v59Ry1 = v59Fy1 = ry1;
                v59Copiar = true; v59Franja = -1; v59Ultima = ahora; v59Cuadros = 0; v59Firma = firma;
            }
            else if (!gw.Has)
            {
                if (RocolaOsVidrio59.Toca(ahora, ref v59Ultima, true, ref v59Cuadros) && v59Franja < 0)
                {
                    v59Franja = 0; v59Rx0 = rx0; v59Ry0 = ry0; v59Rx1 = rx1; v59Ry1 = ry1;
                }
                if (v59Franja >= 0)
                {
                    int alto = v59Ry1 - v59Ry0;
                    v59Fx0 = v59Rx0; v59Fx1 = v59Rx1;
                    v59Fy0 = v59Ry0 + alto * v59Franja / RocolaOsVidrio59.Franjas;
                    v59Fy1 = v59Ry0 + alto * (v59Franja + 1) / RocolaOsVidrio59.Franjas;
                    v59Copiar = true;
                }
                else if (firma != v59Firma) { v59Firma = firma; v59Hornear = true; }                // otros paneles: sus reflejos
            }
            long cambio;
            nHuecos = RocolaOsVidrio59.Recorta(huecos, nHuecos, MaxCells + 1, v59, v59N,
                v59Copiar ? v59Fx0 : 0, v59Copiar ? v59Fy0 : 0, v59Copiar ? v59Fx1 : 0, v59Copiar ? v59Fy1 : 0, Width, Height, (int)HuecoMinimo, out cambio);
            PixelesHueco += cambio;
            RocolaOsTapada67Pon(!gw.Has);   // (la 67) lo que la aurora no necesita pintar (RocolaOs.Aurora67Tapada.cs)
        }
        private static readonly bool[] V59Dos = { false, true };

        internal void RocolaOsVidrio59Copia()
        {
            if (v59N == 0) return;
            bool todo = v59Copiar && v59Franja < 0;
            bool ultima = v59Copiar && (todo || v59Franja == RocolaOsVidrio59.Franjas - 1);
            stars.V59Avanza(v59Copiar, v59Fx0, v59Fy0, v59Fx1, v59Fy1, ultima, todo, v59Hornear, v59, v59N, RocolaOsCielo.NocheCuadro);
            if (v59Copiar && v59Franja >= 0) v59Franja = ultima ? -1 : v59Franja + 1;
        }

        // cada panel: la imagen borrosa estirada, con la orilla corrida (el grosor) y mas clara
        internal void RocolaOsVidrio59Paneles()
        {
            if (v59N == 0 || !stars.V59Lista) return;
            float s = Math.Max(0.8f, Height / 1024f);
            Tarjeta.Vtx[] v = v59V; int t = 0; bool mezcla = false;
            for (int q = 0; q < v59N; q++)
            {
                RocolaOsVidrio59.Panel p = v59[q];
                float b = Math.Min(RocolaOsVidrio59.Borde(s), p.H * 0.2f);
                int n = RocolaOsVidrio.Contorno(p.X, p.Y, p.W, p.H, p.R, v59X, v59Y);
                int m = RocolaOsVidrio.Contorno(p.X + b, p.Y + b, p.W - 2 * b, p.H - 2 * b, Math.Max(1.3f, p.R - b), v59Xi, v59Yi);
                if (n < 4 || m < 4) continue;
                if (n != m) { for (int i = 0; i < n; i++) { v59Xi[i] = v59X[i]; v59Yi[i] = v59Y[i]; } }   // (sin esquinas redondas: sin banda)
                uint a = (uint)(p.Alfa * 255f + 0.5f) << 24, g = (uint)(RocolaOsVidrio59.Dentro * 255f + 0.5f);
                uint dentro = a | g * 0x010101u, orilla = a | 0x00FFFFFFu;
                float cx = p.X + p.W * 0.5f, cy = p.Y + p.H * 0.5f;
                if (p.Alfa < 1f) mezcla = true;
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    V59V(ref v[t++], cx, cy, cx, cy, 1f, dentro); V59V(ref v[t++], v59Xi[i], v59Yi[i], cx, cy, 1f, dentro); V59V(ref v[t++], v59Xi[j], v59Yi[j], cx, cy, 1f, dentro);
                    // la banda de la orilla: lo de atras, corrido hacia adentro (como en el canto de un vaso)
                    V59V(ref v[t++], v59X[i], v59Y[i], cx, cy, 0.86f, orilla); V59V(ref v[t++], v59X[j], v59Y[j], cx, cy, 0.86f, orilla); V59V(ref v[t++], v59Xi[j], v59Yi[j], cx, cy, 1f, dentro);
                    V59V(ref v[t++], v59X[i], v59Y[i], cx, cy, 0.86f, orilla); V59V(ref v[t++], v59Xi[j], v59Yi[j], cx, cy, 1f, dentro); V59V(ref v[t++], v59Xi[i], v59Yi[i], cx, cy, 1f, dentro);
                }
            }
            stars.V59Malla(v, t / 3, mezcla);
        }
        private void V59V(ref Tarjeta.Vtx v, float x, float y, float cx, float cy, float corre, uint c)
        {
            v.X = x - 0.5f; v.Y = y - 0.5f; v.Z = 0f; v.Rhw = 1f; v.Color = c;
            v.U = (cx + (x - cx) * corre) / Width; v.V = (cy + (y - cy) * corre) / Height;
        }

        // (RocolaOsVpaPieza) la textura de la lista solo trae la raya de la orilla: se pintan sus cuatro esquinas y sus cuatro
        // lados, no el cuadro entero
        private bool V59Orilla(Rectangle pr, uint ink)
        {
            float dx, z; V59Entrada(out dx, out z);
            uint c = (ink & 0x00FFFFFFu) | ((uint)((ink >> 24) * z) << 24);
            float e = V59Radio(pr.Width, pr.Height) + 3f, g = 4f, w = pr.Width, h = pr.Height;
            if (w < 2 * e || h < 2 * e) return false;
            int t = 0;
            V59Trozo(ref t, pr, dx, 0, 0, e, e, c); V59Trozo(ref t, pr, dx, w - e, 0, w, e, c); V59Trozo(ref t, pr, dx, 0, h - e, e, h, c); V59Trozo(ref t, pr, dx, w - e, h - e, w, h, c);
            V59Trozo(ref t, pr, dx, e, 0, w - e, g, c); V59Trozo(ref t, pr, dx, e, h - g, w - e, h, c); V59Trozo(ref t, pr, dx, 0, e, g, h - e, c); V59Trozo(ref t, pr, dx, w - g, e, w, h - e, c);
            stars.DrawTexturedBatch(piezaTex[0], v59Raya, t / 3);
            return true;
        }
        private void V59Trozo(ref int t, Rectangle pr, float dx, float x0, float y0, float x1, float y1, uint c)
        {
            float u = piezaU[0] / pr.Width, v = piezaV[0] / pr.Height;
            VpaQuad(pr.X + dx + x0, pr.Y + y0, pr.X + dx + x1, pr.Y + y1, x0 * u, y0 * v, x1 * u, y1 * v, c);
            Array.Copy(vpaQuad, 0, v59Raya, t, 6); t += 6;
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
