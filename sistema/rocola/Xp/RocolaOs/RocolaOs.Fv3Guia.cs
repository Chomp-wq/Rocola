// (la 55, encargo VIS2, 15-12-2026) F6 REHECHA COMO ANIMACION: «Si, pero debe ser como un video o animacion con explicacion detallada, y muy facil de entender» (el dueno, 15-12-2026).
// Clave `guia_atraccion`, APAGADA de fabrica hasta que el dueno apruebe el video (/root/rocola-trabajo/v55/VIS/VIS2). Sustituye las tres tarjetas fijas de FV3.
//
// QUE ES: en la atraccion, de vez en cuando (12 s despues de entrar y luego cada ~70 s; nunca encima de la lista de «lo mas pedido»), un cuadro abajo con una ANIMACION de 5 pasos de
// unos 3,8 s cada uno (19 s): (1) una mano echa una moneda en la ranura y los creditos suben, (2) las flechas se aprietan y la seleccion se mueve por la pared, (3) el VERDE se aprieta, el disco
// se abre y se pide una cancion, (4) la cancion entra a la cola y suena, (5) ROJO + ARRIBA abre el buscador. A la izquierda el dibujo animado (los botones dibujados como los del pie de XP: las
// flechas rojas arriba y abajo y amarillas a los lados, el verde y el rojo redondos), a la derecha, en letra grande, el numero del paso, su titulo y una explicacion.
// Se quita al apretar cualquier boton o echar moneda (la atraccion se va), y no abre la estrella.
//
// COMO SE DIBUJA (sin video de archivo, sin trabajo por cuadro): ~40 dibujos sueltos (los botones, la mano, la moneda, la reja de discos...) se hornean UNA vez con SkiaSharp y se suben a la
// tarjeta; cada cuadro solo coloca unos 20 de ellos como cuadros de textura con alfa (la funcion pura RocolaOsGuia.Arma da donde y con que alfa, sin pedir memoria). El reloj es el del panel.
// Para el video del dueno: ROCOLA_GUIA_PELI=CARPETA pone el reloj de la guia a 20 cuadros por segundo exactos y guarda UN PNG por cuadro de la guia (el compositor, Capturas).
using System;
using System.Drawing;
using System.IO;
using SkiaSharp;
using Rocola.Nativo;

namespace Rocola
{
    internal sealed class RocolaOsGuiaTarjeta
    {
        internal volatile bool Has;
        internal SKBitmap[] Bmp; internal int Ver; internal float S; internal int W, H;
        internal float Px, Py;                    // la esquina de arriba a la izquierda del cuadro (pixeles)
        internal double Desde, Salida = -1, Fin;  // el reloj del panel (GpuPanel.AhoraMs)
        internal int Cuadros;                     // (el video) cuadros pintados
    }

    // un dibujo puesto en un cuadro: su centro (unidades del cuadro de 1100 x 270), cuanto se estira y su alfa
    internal struct RocolaOsGuiaItem { internal int Id; internal float X, Y, SX, SY, A; }

    internal static class RocolaOsGuia
    {
        internal const double PasoMs = 3800, FundeMs = 380, EntraMs = 450, SaleMs = 450, PrimeraMs = 12000, RepiteMs = 70000;
        internal const int Pasos = 5;
        internal const double TotalMs = Pasos * PasoMs;
        internal const float PW = 1100f, PH = 270f;
        internal static readonly string Peli = Environment.GetEnvironmentVariable("ROCOLA_GUIA_PELI");
        internal static readonly double PeliPaso = double.TryParse(Environment.GetEnvironmentVariable("ROCOLA_GUIA_PELI_PASO"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double pp) && pp > 0 ? pp : 50.0;   // ms de la guia por cuadro del video
        internal static volatile string PidePng;   // (el video) el compositor la guarda tras componer y la borra

        // los dibujos
        internal const int PANEL = 0, TXT = 1 /* 1..5 */, DOT_ON = 6, DOT_OFF = 7, SLOT = 8, DISP0 = 9, DISP1 = 10, COIN = 11, MANO_PINZA = 12, MANO_DEDO = 13, BRILLO = 14,
            FL = 15 /* 15..18: arriba, abajo, izquierda, derecha */, FL_ON = 19 /* 19..22 */, VERDE = 23, VERDE_ON = 24, ROJO = 25, ROJO_ON = 26, REJA = 27, MARCO = 28, LISTA = 29, FILA = 30,
            VISTO = 31, TARJ_COLA = 32, TARJ_SUENA = 33, BARRA = 34, RELLENO = 35, BUSCA_A = 36, BUSCA_B = 37, MAS = 38, N = 39;
        // anchos, altos y el punto de anclaje (donde se pone el dibujo: el centro, o la punta del dedo, o el centro de la moneda)
        internal static readonly float[] Wd = new float[N], Ht = new float[N], Hx = new float[N], Hy = new float[N];
        static RocolaOsGuia()
        {
            Def(PANEL, PW, PH); for (int i = 0; i < 5; i++) Def(TXT + i, 470, 240); Def(DOT_ON, 14, 14); Def(DOT_OFF, 14, 14);
            Def(SLOT, 190, 150); Def(DISP0, 190, 84); Def(DISP1, 190, 84); Def(COIN, 52, 52);
            Def(MANO_PINZA, 104, 68, 14, 34); Def(MANO_DEDO, 136, 104, 52, 8); Def(BRILLO, 120, 120);
            for (int i = 0; i < 8; i++) Def(FL + i, 62, 62);
            Def(VERDE, 150, 136, 75, 50); Def(VERDE_ON, 150, 136, 75, 50); Def(ROJO, 150, 136, 75, 50); Def(ROJO_ON, 150, 136, 75, 50);
            Def(REJA, 240, 124); Def(MARCO, 66, 66); Def(LISTA, 250, 160); Def(FILA, 226, 28); Def(VISTO, 150, 40);
            Def(TARJ_COLA, 250, 84); Def(TARJ_SUENA, 320, 124); Def(BARRA, 12, 56, 6, 56); Def(RELLENO, 8, 6); Def(BUSCA_A, 300, 150); Def(BUSCA_B, 300, 150); Def(MAS, 40, 40);
        }
        private static void Def(int id, float w, float h) { Wd[id] = w; Ht[id] = h; Hx[id] = w / 2; Hy[id] = h / 2; }
        private static void Def(int id, float w, float h, float hx, float hy) { Wd[id] = w; Ht[id] = h; Hx[id] = hx; Hy[id] = hy; }

        internal static readonly string[] Titulos =
        {
            "Echa una moneda", "Muévete con las flechas", "El verde abre el disco y pide la canción", "Tu canción se forma y suena", "Para buscar por nombre: rojo + arriba",
        };
        internal static readonly string[] Explica =
        {
            "Cada moneda es un crédito para elegir una canción.",
            "Las flechas mueven la selección entre los discos.",
            "VERDE abre el disco; otra vez, pide esa canción.",
            "Se pone en la cola y suena cuando le toca.",
            "Mantén apretado el botón rojo y aprieta la flecha de arriba. Escribe el nombre y listo.",
        };

        // ---- las cuentas de movimiento (puras) ----
        private static float Sm(double x) { if (x <= 0) return 0f; if (x >= 1) return 1f; return (float)(x * x * (3 - 2 * x)); }
        private static float Seg(double v, double a, double b) { return Sm((v - a) / (b - a)); }
        private static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
        private static bool Pul(double v, double a, double b) { return v >= a && v <= b; }

        private static int n;
        private static RocolaOsGuiaItem[] o;
        private static void Pon(int id, float ax, float ay, float sx, float sy, float a)
        {
            if (a <= .004f || n >= o.Length) return;
            // (ax, ay): donde cae el punto de anclaje; el dibujo se estira alrededor de el
            float cx = ax - (Hx[id] - Wd[id] / 2) * sx, cy = ay - (Hy[id] - Ht[id] / 2) * sy;
            o[n].Id = id; o[n].X = cx; o[n].Y = cy; o[n].SX = sx; o[n].SY = sy; o[n].A = a > 1f ? 1f : a; n++;
        }
        private static void Pon(int id, float ax, float ay, float a) { Pon(id, ax, ay, 1f, 1f, a); }
        private static void Mano(int id, float x, float y, float a, bool aprieta)
        {
            if (aprieta) Pon(id, x + 1.5f, y + 3.5f, .95f, .95f, a); else Pon(id, x, y, a);
        }

        // todos los dibujos de un instante (u: milisegundos desde que salio; ge: el fundido de entrada y salida de todo el cuadro, 0 a 1). Devuelve cuantos puso en 'salida'
        internal static int Arma(double u, float ge, RocolaOsGuiaItem[] salida)
        {
            o = salida; n = 0;
            if (ge <= .004f) return 0;
            Pon(PANEL, PW / 2, PH / 2, ge);
            int paso = (int)Math.Max(0, Math.Min(Pasos - 1, Math.Floor(u / PasoMs)));
            double v = (u - paso * PasoMs) / 1000.0, vms = v * 1000.0;
            float e = Math.Min(Sm(vms / FundeMs), Sm((PasoMs - vms) / FundeMs));
            float ae = e * ge;
            // los puntos de abajo y el texto del paso
            for (int i = 0; i < Pasos; i++) Pon(i == paso ? DOT_ON : DOT_OFF, 74 + i * 30, 248, i == paso ? 1.25f : 1f, i == paso ? 1.25f : 1f, ge);
            Pon(TXT + paso, 835 + (1f - e) * 18f, 135, ae);
            switch (paso)
            {
                case 0: Moneda(v, ae); break;
                case 1: Flechas(v, ae); break;
                case 2: Verde(v, ae); break;
                case 3: Cola(v, ae); break;
                default: Busca(v, ae); break;
            }
            int r = n; o = null; return r;
        }

        // (1) la moneda: la mano la baja a la ranura y los creditos pasan de 0 a 1
        private static void Moneda(double v, float a)
        {
            const float sx = 190;   // el centro de la ranura (del dibujo SLOT puesto en 190,138)
            Pon(SLOT, 190, 138, a);
            float d1 = 1f - Seg(v, 2.0, 2.25);   // los creditos en 0
            Pon(DISP0, 430, 138, a * d1);
            float pop = Seg(v, 2.05, 2.35);
            Pon(DISP1, 430, 138, 1f + .22f * (1f - pop), 1f + .22f * (1f - pop), a * Seg(v, 2.0, 2.2));
            float bri = Seg(v, 2.0, 2.2) * (1f - Seg(v, 2.3, 3.0));
            Pon(BRILLO, 430, 138, 1.7f, 1.2f, a * bri * .9f);
            // la mano: llega por arriba a la derecha, se detiene sobre la ranura, baja y suelta
            float x, y, ah = Seg(v, 0.0, 0.4) * (1f - Seg(v, 2.55, 3.2));
            if (v < 1.3) { float t = Seg(v, 0.0, 1.3); x = Lerp(430, sx, t); y = Lerp(36, 72, t); }
            else if (v < 1.55) { x = sx; y = 72; }
            else if (v < 2.1) { float t = Seg(v, 1.55, 2.1); x = sx; y = Lerp(72, 120, t); }
            else { float t = Seg(v, 2.1, 3.0); x = Lerp(sx, 360, t); y = Lerp(120, 40, t); }
            // la moneda va en la mano y se achica de lado al entrar (de canto), y se pierde en la ranura
            float ca = v < 2.0 ? 1f : 1f - Seg(v, 2.0, 2.15);
            float cw = v < 1.6 ? 1f : Lerp(1f, .18f, Seg(v, 1.7, 2.1));
            if (ca > 0 && v < 2.2) Pon(COIN, x - 2, y, cw, 1f, a * ca * (v < .35 ? Seg(v, 0.0, 0.3) : 1f));
            Pon(MANO_PINZA, x, y, a * ah);
        }

        // (2) las flechas: la mano aprieta DERECHA dos veces y ABAJO una; el marco se mueve por los discos
        private static void Flechas(double v, float a)
        {
            float[] fx = { 108, 232 };
            float uy = 78, dy = 202, ly = 140; const float cx = 170, lx = 108, rx = 232;
            bool pa = false, pb = Pul(v, 2.65, 2.9), pc = Pul(v, .95, 1.2) || Pul(v, 1.55, 1.8);
            Pon(pa ? FL_ON : FL, cx, uy, a);
            Pon(pb ? FL_ON + 1 : FL + 1, cx, dy, a);
            Pon(FL + 2, lx, ly, a);
            Pon(pc ? FL_ON + 3 : FL + 3, rx, ly, a);
            Pon(REJA, 420, 142, a);
            // el marco: de la casilla (0,0) a la (1,0), a la (2,0) y a la (2,1)
            float c = 0, r = 0;
            c = Seg(v, 1.0, 1.3) + Seg(v, 1.6, 1.9); r = Seg(v, 2.7, 3.0);
            Pon(MARCO, 330 + 60 * c, 110 + 60 * r, a);
            // la mano
            float x, y, ah = Seg(v, 0.0, 0.5) * (1f - Seg(v, 3.2, 3.75));
            if (v < .75) { float t = Seg(v, 0.0, .75); x = Lerp(300, rx, t); y = Lerp(250, ly + 6, t); }
            else if (v < 2.0) { x = rx; y = ly + 6; }
            else if (v < 2.55) { float t = Seg(v, 2.0, 2.55); x = Lerp(rx, cx, t); y = Lerp(ly + 6, dy + 6, t); }
            else if (v < 3.2) { x = cx; y = dy + 6; }
            else { float t = Seg(v, 3.2, 3.75); x = Lerp(cx, 250, t); y = Lerp(dy + 6, 262, t); }
            Mano(MANO_DEDO, x, y, a * ah, pb || pc);
        }

        // (3) VERDE: abre el disco, y VERDE otra vez pide la cancion
        private static void Verde(double v, float a)
        {
            const float bx = 150, by = 140;
            bool on = Pul(v, .9, 1.2) || Pul(v, 2.2, 2.5);
            Pon(on ? VERDE_ON : VERDE, bx, by, a);
            Pon(REJA, 420, 142, a);
            Pon(MARCO, 450, 170, a * (1f - Seg(v, 1.05, 1.3)));
            float ab = Seg(v, 1.0, 1.45);
            if (ab > 0) Pon(LISTA, Lerp(450, 420, ab), Lerp(170, 142, ab), Lerp(.3f, 1f, ab), Lerp(.3f, 1f, ab), a * ab);
            float fa = Seg(v, 1.5, 1.75);
            Pon(FILA, 420, 139, 1f, 1f, a * fa);
            Pon(VISTO, 420, 212, 1f + .12f * (1f - Seg(v, 2.5, 2.8)), 1f + .12f * (1f - Seg(v, 2.5, 2.8)), a * Seg(v, 2.5, 2.7));
            float x, y, ah = Seg(v, 0.0, 0.5) * (1f - Seg(v, 3.05, 3.6));
            if (v < .8) { float t = Seg(v, 0.0, .8); x = Lerp(260, bx, t); y = Lerp(256, by + 4, t); }
            else if (v < 3.05) { x = bx; y = by + 4; }
            else { float t = Seg(v, 3.05, 3.6); x = Lerp(bx, 250, t); y = Lerp(by + 4, 262, t); }
            Mano(MANO_DEDO, x, y, a * ah, on);
        }

        // (4) la cola y sonar
        private static void Cola(double v, float a)
        {
            float q = Seg(v, .15, .6) * (1f - Seg(v, 1.4, 1.9));
            float desl = Seg(v, 1.3, 1.95);
            Pon(TARJ_COLA, Lerp(275, 330, desl), 138, a * q);
            float s = Seg(v, 1.45, 1.95);
            const float cx = 400, cy = 138;
            Pon(TARJ_SUENA, cx, cy, a * s);
            if (s > 0.01f)
            {
                // las barras que bailan y la linea que avanza
                float t = (float)v;
                for (int k = 0; k < 5; k++)
                {
                    float h = .42f + .58f * (.5f + .5f * (float)Math.Sin(t * (6.2 + k * 1.7) + k * 1.3));
                    Pon(BARRA, cx - 160 + 238 + 16 * k, cy - 62 + 92, 1f, h, a * s);
                }
                float p = Seg(v, 1.95, 3.6);
                float w = Math.Max(.01f, 288 * p);
                Pon(RELLENO, cx - 160 + 16 + w / 2, cy - 62 + 107, w / 8f, 1f, a * s);
            }
        }

        // (5) ROJO + ARRIBA: abre el buscador
        private static void Busca(double v, float a)
        {
            const float rx = 112, ry = 150, ax = 242, ay = 150;
            bool rojo = v >= .85 && v <= 2.45, arr = Pul(v, 1.3, 1.6);
            Pon(rojo ? ROJO_ON : ROJO, rx, ry, a);
            Pon(MAS, 177, ry - 2, a);
            Pon(arr ? FL_ON : FL, ax, ay, a);
            float b = Seg(v, 1.75, 2.15);
            if (b > 0) { float k = Lerp(.82f, 1f, b); Pon(BUSCA_A, 430, 142, k, k, a * b * (1f - Seg(v, 2.8, 3.1))); }
            Pon(BUSCA_B, 430, 142, 1f, 1f, a * Seg(v, 2.8, 3.1));
            float ah1 = Seg(v, 0.0, 0.5) * (1f - Seg(v, 2.55, 3.1)), ah2 = Seg(v, .45, .95) * (1f - Seg(v, 2.55, 3.1));
            float x1, y1, x2, y2;
            if (v < .75) { float t = Seg(v, 0.0, .75); x1 = Lerp(190, rx, t); y1 = Lerp(258, ry + 6, t); } else if (v < 2.5) { x1 = rx; y1 = ry + 6; } else { float t = Seg(v, 2.5, 3.1); x1 = Lerp(rx, 60, t); y1 = Lerp(ry + 6, 262, t); }
            if (v < 1.1) { float t = Seg(v, .45, 1.1); x2 = Lerp(320, ax, t); y2 = Lerp(258, ay + 6, t); } else if (v < 2.5) { x2 = ax; y2 = ay + 6; } else { float t = Seg(v, 2.5, 3.1); x2 = Lerp(ax, 330, t); y2 = Lerp(ay + 6, 262, t); }
            Mano(MANO_DEDO, x1, y1, a * ah1, rojo);
            Mano(MANO_DEDO, x2, y2, a * ah2, arr);
        }

        // ---------------------------------------------------------------------------------------------
        //  Los dibujos
        // ---------------------------------------------------------------------------------------------
        private static SKColor C(int r, int g, int b, int a = 255) { return new SKColor((byte)r, (byte)g, (byte)b, (byte)a); }
        private static SKPaint Rel(SKColor c) { return new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill, Color = c }; }
        private static SKPaint Tra(SKColor c, float w) { return new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = w, Color = c, StrokeJoin = SKStrokeJoin.Round, StrokeCap = SKStrokeCap.Round }; }
        private static void Caja(SKCanvas g, float x, float y, float w, float h, float r, SKColor fill, SKColor borde, float bw)
        {
            SKRect rc = new SKRect(x, y, x + w, y + h);
            using (SKPaint p = Rel(fill)) g.DrawRoundRect(rc, r, r, p);
            if (bw > 0) using (SKPaint p = Tra(borde, bw)) g.DrawRoundRect(rc, r, r, p);
        }
        private static void Escribe(SKCanvas g, string t, Rocola.Nativo.Letra f, SKColor c, float x, float y, float w, float h, Alinea hor)
        {
            FormatoTexto fc = new FormatoTexto(FormatoTexto.TipograficoCompartido); fc.Banderas |= BanderasTexto.SinPartir; fc.Corte = CorteTexto.Nada;
            fc.Horizontal = hor; fc.Vertical = Alinea.Centro;
            using (SKPaint p = new SKPaint { Color = c })
                TextoGdiPlus.Escribe(g, t, f, AjusteLetra.SuaveAjustada, p, new RectangleF(x, y, w, h), fc);
        }
        private static SKBitmap Mapa(int id, float s)
        {
            int w = Math.Max(1, (int)Math.Round(Wd[id] * s)), h = Math.Max(1, (int)Math.Round(Ht[id] * s));
            return Mapas.Nuevo(w, h);
        }

        internal static SKBitmap[] Hornea(float s, string fam)
        {
            SKBitmap[] r = new SKBitmap[N];
            for (int id = 0; id < N; id++)
            {
                SKBitmap b = Mapa(id, s);
                using (SKCanvas g = new SKCanvas(b))
                {
                    g.Clear(SKColors.Transparent);
                    g.Scale(b.Width / Wd[id], b.Height / Ht[id]);
                    Pinta(g, id, s, fam);
                }
                r[id] = b;
            }
            return r;
        }

        private static Rocola.Nativo.Letra Fu(string fam, float px, float s) { return Rocola.Nativo.Letra.EnPixeles(fam, Math.Max(8f, px * s), true); }

        private static void Pinta(SKCanvas g, int id, float s, string fam)
        {
            if (id == PANEL) PintaPanel(g, s, fam);
            else if (id >= TXT && id < TXT + 5) PintaTexto(g, id - TXT, s, fam);
            else if (id == DOT_ON) { using (SKPaint p = Rel(C(255, 222, 120))) g.DrawCircle(7, 7, 6, p); }
            else if (id == DOT_OFF) { using (SKPaint p = Rel(C(255, 255, 255, 70))) g.DrawCircle(7, 7, 5, p); }
            else if (id == SLOT) PintaRanura(g, s, fam);
            else if (id == DISP0 || id == DISP1) PintaCreditos(g, id == DISP1 ? "1" : "0", s, fam);
            else if (id == COIN) PintaMoneda(g);
            else if (id == MANO_PINZA) PintaPinza(g);
            else if (id == MANO_DEDO) PintaDedo(g);
            else if (id == BRILLO)
            {
                using (SKShader sh = SKShader.CreateRadialGradient(new SKPoint(60, 60), 60, new[] { C(255, 240, 170, 230), C(255, 220, 100, 0) }, null, SKShaderTileMode.Clamp))
                using (SKPaint p = new SKPaint { IsAntialias = true, Shader = sh }) g.DrawCircle(60, 60, 60, p);
            }
            else if (id >= FL && id < FL + 8) PintaFlecha(g, (id - FL) % 4, id >= FL_ON);
            else if (id >= VERDE && id <= ROJO_ON) PintaBoton(g, id == VERDE || id == VERDE_ON, id == VERDE_ON || id == ROJO_ON, s, fam);
            else if (id == REJA) PintaReja(g);
            else if (id == MARCO)
            {
                using (SKPaint p = Tra(C(255, 214, 110, 120), 9)) g.DrawRoundRect(new SKRect(6, 6, 60, 60), 11, 11, p);
                using (SKPaint p = Tra(C(255, 255, 255, 250), 4)) g.DrawRoundRect(new SKRect(4, 4, 62, 62), 11, 11, p);
            }
            else if (id == LISTA) PintaLista(g, s, fam);
            else if (id == FILA) { Caja(g, 1, 1, 224, 26, 8, C(70, 200, 105, 80), C(110, 235, 140, 235), 2.2f); }
            else if (id == VISTO) PintaVisto(g, s, fam);
            else if (id == TARJ_COLA) PintaTarjCola(g, s, fam);
            else if (id == TARJ_SUENA) PintaTarjSuena(g, s, fam);
            else if (id == BARRA)
            {
                using (SKShader sh = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(0, 56), new[] { C(170, 255, 195), C(70, 200, 105) }, null, SKShaderTileMode.Clamp))
                using (SKPaint p = new SKPaint { IsAntialias = true, Shader = sh }) g.DrawRoundRect(new SKRect(0, 0, 12, 56), 4, 4, p);
            }
            else if (id == RELLENO) { using (SKPaint p = Rel(C(110, 235, 140))) g.DrawRoundRect(new SKRect(0, 0, 8, 6), 3, 3, p); }
            else if (id == BUSCA_A || id == BUSCA_B) PintaBusca(g, id == BUSCA_B, s, fam);
            else if (id == MAS)
            {
                using (SKPaint p = Tra(C(255, 255, 255, 240), 8)) { g.DrawLine(8, 20, 32, 20, p); g.DrawLine(20, 8, 20, 32, p); }
            }
        }

        private static void PintaPanel(SKCanvas g, float s, string fam)
        {
            Caja(g, 1.5f, 1.5f, PW - 3, PH - 3, 26, C(12, 24, 52, 246), C(120, 170, 240, 225), 2.6f);
            using (SKPaint p = Tra(C(255, 255, 255, 22), 1.2f)) g.DrawRoundRect(new SKRect(7, 7, PW - 7, PH - 7), 21, 21, p);
            using (SKPaint p = Tra(C(255, 255, 255, 26), 1.5f)) g.DrawLine(578, 40, 578, 226, p);
            using (Rocola.Nativo.Letra f = Fu(fam, 15, s)) Escribe(g, "¿CÓMO SE USA?", f, C(150, 185, 255), 30, 10, 300, 26, Alinea.Cerca);
        }

        private static string[] Parte(string t, Rocola.Nativo.Letra f, float ancho)
        {
            System.Collections.Generic.List<string> l = new System.Collections.Generic.List<string>();
            string cur = "";
            foreach (string w in t.Split(' '))
            {
                string prueba = cur.Length == 0 ? w : cur + " " + w;
                if (cur.Length > 0 && TextoGdiPlus.Mide(prueba, f, AjusteLetra.SuaveAjustada, SizeF.Empty, null).Width > ancho) { l.Add(cur); cur = w; } else cur = prueba;
            }
            if (cur.Length > 0) l.Add(cur);
            return l.ToArray();
        }

        // el numero del paso, su titulo y su explicacion, en letra grande
        private static void PintaTexto(SKCanvas g, int paso, float s, string fam)
        {
            using (Rocola.Nativo.Letra ft = Fu(fam, 35, s), fs = Fu(fam, 22, s), fn = Fu(fam, 30, s))
            {
                float tx = 68, ancho = 470 - tx - 4;
                string[] tl = Parte(Titulos[paso], ft, ancho * s), el = Parte(Explica[paso], fs, ancho * s);
                float lt = 42, le = 29, alto = tl.Length * lt + 12 + el.Length * le, y0 = Math.Max(0, (240 - alto) / 2);
                // el numero del paso en un circulo dorado
                using (SKPaint p = Rel(C(255, 214, 110, 40))) g.DrawCircle(27, y0 + 21, 25, p);
                using (SKPaint p = Tra(C(255, 214, 110), 3)) g.DrawCircle(27, y0 + 21, 25, p);
                Escribe(g, (paso + 1).ToString(), fn, C(255, 226, 140), 2, y0 - 4, 50, 50, Alinea.Centro);
                for (int i = 0; i < tl.Length; i++) Escribe(g, tl[i], ft, C(255, 255, 255), tx, y0 + i * lt, ancho, lt, Alinea.Cerca);
                for (int i = 0; i < el.Length; i++) Escribe(g, el[i], fs, C(190, 210, 255), tx, y0 + tl.Length * lt + 12 + i * le, ancho, le, Alinea.Cerca);
            }
        }

        private static void PintaRanura(SKCanvas g, float s, string fam)
        {
            Caja(g, 4, 4, 182, 142, 18, C(36, 42, 62), C(205, 165, 75), 4);
            using (SKPaint p = Tra(C(255, 255, 255, 30), 1.5f)) g.DrawRoundRect(new SKRect(11, 11, 179, 139), 13, 13, p);
            using (Rocola.Nativo.Letra f = Fu(fam, 16, s)) Escribe(g, "MONEDAS", f, C(236, 192, 66), 0, 14, 190, 24, Alinea.Centro);
            Caja(g, 85, 38, 20, 88, 10, C(5, 7, 12), C(236, 192, 66), 3);
            using (SKPaint p = Tra(C(255, 232, 150, 120), 2)) g.DrawLine(95, 50, 95, 114, p);
        }

        private static void PintaCreditos(SKCanvas g, string num, float s, string fam)
        {
            Caja(g, 3, 3, 184, 78, 14, C(6, 18, 22), C(70, 200, 105, 210), 3);
            using (Rocola.Nativo.Letra f = Fu(fam, 15, s)) Escribe(g, "CRÉDITOS", f, C(130, 225, 160), 0, 8, 190, 22, Alinea.Centro);
            using (Rocola.Nativo.Letra f = Fu(fam, 48, s)) Escribe(g, num, f, C(120, 240, 150), 0, 24, 190, 56, Alinea.Centro);
        }

        private static void PintaMoneda(SKCanvas g)
        {
            using (SKShader sh = SKShader.CreateRadialGradient(new SKPoint(19, 16), 36, new[] { C(255, 240, 160), C(222, 166, 42) }, null, SKShaderTileMode.Clamp))
            using (SKPaint p = new SKPaint { IsAntialias = true, Shader = sh }) g.DrawCircle(26, 26, 24, p);
            using (SKPaint p = Tra(C(150, 100, 20), 3)) g.DrawCircle(26, 26, 24, p);
            using (SKPaint p = Tra(C(176, 124, 26, 220), 2)) g.DrawCircle(26, 26, 15.5f, p);
            using (SKPaint p = Rel(C(255, 246, 210, 170))) g.DrawOval(new SKRect(11, 8, 24, 15), p);
        }

        private static readonly SKColor Piel = C(255, 214, 170), PielBorde = C(122, 74, 42);
        private static void Capsula(SKCanvas g, float x0, float y0, float x1, float y1, float ancho)
        {
            using (SKPaint p = Tra(PielBorde, ancho + 6)) g.DrawLine(x0, y0, x1, y1, p);
            using (SKPaint p = Tra(Piel, ancho)) g.DrawLine(x0, y0, x1, y1, p);
        }
        private static void CajaPiel(SKCanvas g, float x, float y, float w, float h, float r)
        {
            SKRect rc = new SKRect(x, y, x + w, y + h);
            using (SKPaint p = Rel(Piel)) g.DrawRoundRect(rc, r, r, p);
            using (SKPaint p = Tra(PielBorde, 3)) g.DrawRoundRect(rc, r, r, p);
        }
        private static void PintaPinza(SKCanvas g)
        {
            g.Translate(14, 34); g.Scale(.75f);
            CajaPiel(g, 52, -36, 62, 72, 26);
            Capsula(g, 8, -12, 66, -22, 22);
            Capsula(g, 8, 12, 62, 30, 22);
            using (SKPaint p = Rel(C(60, 100, 190))) g.DrawRoundRect(new SKRect(108, -30, 130, 30), 6, 6, p);
            using (SKPaint p = Tra(C(30, 54, 120), 3)) g.DrawRoundRect(new SKRect(108, -30, 130, 30), 6, 6, p);
        }
        private static void PintaDedo(SKCanvas g)
        {
            g.Translate(52, 8); g.RotateDegrees(-26); g.Scale(.62f);
            g.SaveLayer((SKPaint)null);
            CajaPiel(g, 13, 46, 21, 42, 10);
            CajaPiel(g, 31, 52, 21, 42, 10);
            CajaPiel(g, 49, 58, 19, 38, 9);
            CajaPiel(g, -22, 52, 88, 66, 20);
            CajaPiel(g, -38, 68, 24, 38, 12);
            CajaPiel(g, -13, 0, 26, 74, 13);
            using (SKPaint p = Rel(C(60, 100, 190))) g.DrawRoundRect(new SKRect(-8, 116, 48, 134), 6, 6, p);
            using (SKShader sh = SKShader.CreateLinearGradient(new SKPoint(0, 74), new SKPoint(0, 138), new[] { SKColors.White, C(255, 255, 255, 0) }, null, SKShaderTileMode.Clamp))
            using (SKPaint p = new SKPaint { Shader = sh, BlendMode = SKBlendMode.DstIn }) g.DrawRect(new SKRect(-80, -10, 200, 200), p);
            g.Restore();
        }

        private static void PintaFlecha(SKCanvas g, int dir, bool on)
        {
            SKColor c = dir < 2 ? C(228, 72, 72) : C(242, 206, 72);
            Caja(g, 3, 3, 56, 56, 15, on ? C(c.Red, c.Green, c.Blue, 215) : C(c.Red, c.Green, c.Blue, 70), on ? C(255, 255, 255, 240) : C(c.Red, c.Green, c.Blue, 215), on ? 3.5f : 2.5f);
            float cx = 31, cy = 31, t = 17, an = 14;
            SKPoint[] pt;
            if (dir == 0) pt = new[] { new SKPoint(cx, cy - t), new SKPoint(cx - an, cy + t * .62f), new SKPoint(cx + an, cy + t * .62f) };
            else if (dir == 1) pt = new[] { new SKPoint(cx, cy + t), new SKPoint(cx - an, cy - t * .62f), new SKPoint(cx + an, cy - t * .62f) };
            else if (dir == 2) pt = new[] { new SKPoint(cx - t, cy), new SKPoint(cx + t * .62f, cy - an), new SKPoint(cx + t * .62f, cy + an) };
            else pt = new[] { new SKPoint(cx + t, cy), new SKPoint(cx - t * .62f, cy - an), new SKPoint(cx - t * .62f, cy + an) };
            using (SKPath path = new SKPath())
            {
                path.MoveTo(pt[0]); path.LineTo(pt[1]); path.LineTo(pt[2]); path.Close();
                using (SKPaint p = Rel(on ? C(255, 255, 255) : c)) g.DrawPath(path, p);
            }
        }

        private static void PintaBoton(SKCanvas g, bool verde, bool on, float s, string fam)
        {
            SKColor c = verde ? C(70, 200, 105) : C(228, 72, 72), claro = verde ? C(130, 245, 165) : C(255, 130, 130), oscuro = verde ? C(30, 120, 60) : C(130, 30, 30);
            if (on) { using (SKPaint p = Tra(C(255, 255, 255, 190), 5)) g.DrawCircle(75, 50, 51, p); using (SKPaint p = Rel(C(c.Red, c.Green, c.Blue, 90))) g.DrawCircle(75, 50, 56, p); }
            using (SKShader sh = SKShader.CreateRadialGradient(new SKPoint(63, 36), 62, new[] { on ? C(255, 255, 255) : claro, c }, null, SKShaderTileMode.Clamp))
            using (SKPaint p = new SKPaint { IsAntialias = true, Shader = sh }) g.DrawCircle(75, 50, on ? 44 : 46, p);
            using (SKPaint p = Tra(oscuro, 4)) g.DrawCircle(75, 50, on ? 44 : 46, p);
            if (!on) using (SKPaint p = Rel(C(255, 255, 255, 110))) g.DrawOval(new SKRect(52, 22, 84, 36), p);
            using (Rocola.Nativo.Letra f = Fu(fam, 14, s)) Escribe(g, verde ? "ENTRAR / PONER" : "VOLVER", f, C(255, 255, 255), 0, 106, 150, 26, Alinea.Centro);
        }

        private static readonly int[] Colores = { 0x7A1FA8, 0x3E9A4A, 0x2D6FC8, 0xD8782C, 0xC03A5E, 0x2FA6A0, 0x8A5CD0, 0xC9A12C };
        private static void PintaReja(SKCanvas g)
        {
            for (int r = 0; r < 2; r++)
                for (int c = 0; c < 4; c++)
                {
                    int k = Colores[r * 4 + c]; SKColor col = C((k >> 16) & 255, (k >> 8) & 255, k & 255);
                    float x = 3 + 60 * c, y = 3 + 60 * r;
                    using (SKPaint p = Rel(col)) g.DrawRoundRect(new SKRect(x, y, x + 54, y + 54), 8, 8, p);
                    using (SKPaint p = Rel(C(255, 255, 255, 235))) g.DrawOval(new SKRect(x + 15, y + 11, x + 39, y + 43), p);
                    using (SKPaint p = Tra(C(255, 255, 255, 60), 1.5f)) g.DrawRoundRect(new SKRect(x + 1, y + 1, x + 53, y + 53), 8, 8, p);
                }
        }

        private static void PintaLista(SKCanvas g, float s, string fam)
        {
            Caja(g, 2, 2, 246, 156, 16, C(11, 19, 38), C(110, 160, 230, 210), 2.4f);
            Caja(g, 12, 12, 38, 38, 6, C(122, 31, 168), SKColors.Transparent, 0);
            using (SKPaint p = Rel(C(255, 255, 255, 235))) g.DrawOval(new SKRect(23, 21, 39, 41), p);
            using (Rocola.Nativo.Letra f = Fu(fam, 16, s)) Escribe(g, "Grandes Éxitos", f, C(255, 255, 255), 60, 10, 180, 22, Alinea.Cerca);
            using (Rocola.Nativo.Letra f = Fu(fam, 12, s)) Escribe(g, "3 canciones", f, C(170, 195, 250), 60, 30, 180, 18, Alinea.Cerca);
            using (SKPaint p = Tra(C(255, 255, 255, 30), 1.2f)) g.DrawLine(12, 58, 238, 58, p);
            string[] nombres = { "Mi canción", "Otra canción", "Una más" };
            using (Rocola.Nativo.Letra f = Fu(fam, 15, s))
            using (Rocola.Nativo.Letra fm = Fu(fam, 12, s))
                for (int i = 0; i < 3; i++)
                {
                    float cy = 77 + 30 * i;
                    using (SKPaint p = Tra(C(110, 235, 140, 220), 1.8f)) g.DrawCircle(26, cy, 9, p);
                    Escribe(g, (i + 1).ToString(), fm, C(150, 240, 175), 17, cy - 9, 18, 18, Alinea.Centro);
                    Escribe(g, nombres[i], f, C(255, 255, 255), 44, cy - 12, 130, 24, Alinea.Cerca);
                    Escribe(g, "0:20", fm, C(170, 195, 250), 180, cy - 10, 50, 20, Alinea.Lejos);
                }
        }

        private static void PintaVisto(SKCanvas g, float s, string fam)
        {
            Caja(g, 2, 3, 146, 34, 17, C(70, 200, 105), C(140, 250, 170), 2);
            using (SKPaint p = Tra(C(6, 40, 18), 4)) { g.DrawLine(18, 21, 25, 28, p); g.DrawLine(25, 28, 38, 12, p); }
            using (Rocola.Nativo.Letra f = Fu(fam, 19, s)) Escribe(g, "¡Pedida!", f, C(6, 40, 18), 44, 4, 100, 32, Alinea.Cerca);
        }

        private static void Portada(SKCanvas g, float x, float y, float l, int color)
        {
            SKColor col = C((color >> 16) & 255, (color >> 8) & 255, color & 255);
            using (SKPaint p = Rel(col)) g.DrawRoundRect(new SKRect(x, y, x + l, y + l), l * .14f, l * .14f, p);
            using (SKPaint p = Rel(C(255, 255, 255, 235))) g.DrawOval(new SKRect(x + l * .3f, y + l * .22f, x + l * .7f, y + l * .78f), p);
        }

        private static void PintaTarjCola(SKCanvas g, float s, string fam)
        {
            Caja(g, 2, 2, 246, 80, 16, C(11, 19, 38), C(110, 160, 230, 200), 2.4f);
            Portada(g, 10, 10, 64, 0x7A1FA8);
            using (Rocola.Nativo.Letra f = Fu(fam, 13, s)) Escribe(g, "EN COLA", f, C(160, 190, 255), 86, 8, 150, 20, Alinea.Cerca);
            using (Rocola.Nativo.Letra f = Fu(fam, 21, s)) Escribe(g, "Mi canción", f, C(255, 255, 255), 86, 26, 156, 28, Alinea.Cerca);
            using (Rocola.Nativo.Letra f = Fu(fam, 14, s)) Escribe(g, "Va en el lugar 1", f, C(170, 195, 250), 86, 54, 156, 22, Alinea.Cerca);
        }

        private static void PintaTarjSuena(SKCanvas g, float s, string fam)
        {
            Caja(g, 2, 2, 316, 120, 18, C(11, 19, 38), C(110, 235, 140, 220), 2.6f);
            Portada(g, 14, 14, 72, 0x7A1FA8);
            using (Rocola.Nativo.Letra f = Fu(fam, 14, s)) Escribe(g, "AHORA SUENA", f, C(120, 240, 150), 98, 12, 200, 20, Alinea.Cerca);
            using (Rocola.Nativo.Letra f = Fu(fam, 23, s)) Escribe(g, "Mi canción", f, C(255, 255, 255), 98, 32, 130, 30, Alinea.Cerca);
            using (Rocola.Nativo.Letra f = Fu(fam, 15, s)) Escribe(g, "Los Ejemplos", f, C(170, 195, 250), 98, 62, 130, 22, Alinea.Cerca);
            using (SKPaint p = Rel(C(255, 255, 255, 40))) g.DrawRoundRect(new SKRect(16, 104, 304, 110), 3, 3, p);
        }

        private static void PintaBusca(SKCanvas g, bool escrito, float s, string fam)
        {
            Caja(g, 2, 2, 296, 146, 18, C(11, 19, 38), C(110, 170, 240, 225), 2.6f);
            using (SKPaint p = Tra(C(120, 190, 255), 3.2f)) { g.DrawCircle(30, 28, 10, p); g.DrawLine(37, 35, 45, 43, p); }
            using (Rocola.Nativo.Letra f = Fu(fam, 22, s)) Escribe(g, "BUSCAR", f, C(120, 190, 255), 56, 14, 200, 30, Alinea.Cerca);
            Caja(g, 14, 56, 272, 42, 10, C(5, 11, 26), C(110, 160, 230, 230), 2);
            if (!escrito)
            {
                using (SKPaint p = Rel(C(255, 255, 255, 240))) g.DrawRect(new SKRect(24, 64, 26.5f, 90), p);
                using (Rocola.Nativo.Letra f = Fu(fam, 17, s)) Escribe(g, "Escribe el nombre", f, C(140, 160, 205), 34, 58, 240, 38, Alinea.Cerca);
            }
            else
            {
                using (Rocola.Nativo.Letra f = Fu(fam, 21, s)) Escribe(g, "Los Tigres del N", f, C(255, 255, 255), 24, 58, 240, 38, Alinea.Cerca);
                using (SKPaint p = Rel(C(255, 255, 255, 240))) g.DrawRect(new SKRect(176, 64, 178.5f, 90), p);
                Caja(g, 14, 106, 272, 32, 9, C(70, 130, 230, 80), C(110, 170, 240, 160), 1.6f);
                using (Rocola.Nativo.Letra f = Fu(fam, 17, s)) Escribe(g, "Los Tigres del Norte", f, C(255, 255, 255), 26, 106, 250, 32, Alinea.Cerca);
            }
        }
    }

    public partial class Form1
    {
        private double rocolaOsGuiaProxima; private bool rocolaOsGuiaEnAtr;
        internal void RocolaOsFv3GuiaLatido()
        {
            RocolaOsGuiaTarjeta t = RocolaOsFv3.Guia;
            if (!attractOn || !atrVivo || !gpuEnabled || gpuPanel == null) { rocolaOsGuiaEnAtr = false; return; }
            double ahora = GpuPanel.AhoraMs();
            if (!rocolaOsGuiaEnAtr) { rocolaOsGuiaEnAtr = true; rocolaOsGuiaProxima = ahora + RocolaOsGuia.PrimeraMs; }
            if (t.Has) return;
            if (t.Fin > 0 && t.Fin + RocolaOsGuia.RepiteMs > rocolaOsGuiaProxima) rocolaOsGuiaProxima = t.Fin + RocolaOsGuia.RepiteMs;
            if (ahora < rocolaOsGuiaProxima) return;
            if (searchOpen || configMode || ajustesAbiertos || AsistenteVisible || videoOn || !AvisoClaro()) return;
            double total = RocolaOsGuia.TotalMs + RocolaOsGuia.SaleMs;
            if (HayTopNoche())   // (la lista de «lo mas pedido» ocupa la pantalla 15 s de cada 45: la animacion sale en lo libre, con 1,5 s de aire)
            {
                double ciclo = VitrinaMs + TopMs, tt = (ahora - atrDesde) % ciclo;
                if (tt < 2500 || tt + total + 1500 > VitrinaMs) return;
            }
            try { RocolaOsFv3GuiaHornea(t); t.Desde = ahora; t.Salida = -1; t.Fin = 0; t.Cuadros = 0; t.Has = true; }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsFv3.F6, "sacar la guia", ex); rocolaOsGuiaProxima = ahora + RocolaOsGuia.RepiteMs; }
        }

        // cada cuadro (GpuPanel): ¿sigue la animacion? Con un boton (la atraccion se va), el buscador, la estrella, Ctrl+F3 o un video, no.
        internal bool RocolaOsFv3GuiaSigue()
        {
            return attractOn && !searchOpen && !configMode && !ajustesAbiertos && !AsistenteVisible && !videoOn;
        }

        private static string rocolaOsGuiaFamilia;
        private void RocolaOsFv3GuiaHornea(RocolaOsGuiaTarjeta t)
        {
            int W = ClientSize.Width, H = ClientSize.Height;
            float s = Math.Max(.6f, Math.Min(1.5f, Math.Min(W / 1280f, H / 1024f)));
            if (s > W / (RocolaOsGuia.PW + 40f)) s = W / (RocolaOsGuia.PW + 40f);
            string fam = Letras.Resuelve("Trebuchet MS");
            if (t.Bmp == null || t.S != s || rocolaOsGuiaFamilia != fam)
            {
                System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
                SKBitmap[] nuevo = RocolaOsGuia.Hornea(s, fam);
                if (t.Bmp != null) foreach (SKBitmap b in t.Bmp) if (b != null) b.Dispose();
                t.Bmp = nuevo; t.S = s; t.Ver++; rocolaOsGuiaFamilia = fam;
                RocolaOs.Apunta(RocolaOsFv3.F6, "los dibujos de la animacion horneados en " + sw.ElapsedMilliseconds + " ms (escala " + s.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + ")");
            }
            t.W = W; t.H = H;
            float pw = RocolaOsGuia.PW * s, ph = RocolaOsGuia.PH * s;
            t.Px = (W - pw) / 2f; t.Py = Math.Min(H * .84f - ph / 2f, H - 14f - ph);
        }
    }

    // la tarjeta grafica: sube, coloca y suelta los dibujos de la animacion (F6; las llaman FV1: RocolaOsFvPrepara, RocolaOsFvPinta y RocolaOsFvSuelta)
    internal sealed partial class GpuPanel
    {
        private readonly IntPtr[] fv3Tex = new IntPtr[RocolaOsGuia.N]; private int fv3Ver = -1;
        private readonly int[] fv3Bw = new int[RocolaOsGuia.N], fv3Bh = new int[RocolaOsGuia.N]; private readonly float[] fv3U = new float[RocolaOsGuia.N], fv3V = new float[RocolaOsGuia.N];
        private readonly Tarjeta.Vtx[] fv3Quad = new Tarjeta.Vtx[6];
        private readonly RocolaOsGuiaItem[] fv3Items = new RocolaOsGuiaItem[48];

        private void RocolaOsFv3Prepara()
        {
            RocolaOsGuiaTarjeta t = RocolaOsFv3.Guia;
            if (!t.Has || t.Bmp == null || (t.Ver == fv3Ver && fv3Tex[0] != IntPtr.Zero)) return;
            for (int i = 0; i < RocolaOsGuia.N; i++)
                if (t.Bmp[i] != null) fv3Tex[i] = Upload(fv3Tex[i], ref fv3Bw[i], ref fv3Bh[i], t.Bmp[i], out fv3U[i], out fv3V[i]);
            fv3Ver = t.Ver;
        }

        private void RocolaOsFv3Pinta()
        {
            RocolaOsGuiaTarjeta t = RocolaOsFv3.Guia;
            if (!t.Has || fv3Tex[0] == IntPtr.Zero || t.Bmp == null) return;
            Form1 f = RocolaOs.LaRocola; if (f == null) return;
            double ahora = AhoraMs(), u = ahora - t.Desde;
            bool peli = RocolaOsGuia.Peli != null && RocolaOsGuia.Peli.Length > 0;
            if (peli) u = t.Cuadros * RocolaOsGuia.PeliPaso;   // (el video) 20 cuadros por segundo exactos (50 ms; con ROCOLA_GUIA_PELI_PASO otro paso, para una hoja de contactos)
            bool sigue = f.RocolaOsFv3GuiaSigue() && u < RocolaOsGuia.TotalMs;
            if (!sigue && t.Salida < 0) t.Salida = peli ? u : ahora;
            float env = Math.Min(1f, (float)(u / RocolaOsGuia.EntraMs));
            if (t.Salida >= 0) env = Math.Min(env, 1f - (float)(((peli ? u : ahora) - t.Salida) / RocolaOsGuia.SaleMs));
            if (t.Salida >= 0 && env <= 0f) { t.Has = false; t.Fin = ahora; return; }
            env = env * env * (3f - 2f * env);
            int n = RocolaOsGuia.Arma(Math.Min(u, RocolaOsGuia.TotalMs - 1), env, fv3Items);
            float s = t.S;
            for (int k = 0; k < n; k++)
            {
                int id = fv3Items[k].Id; if (fv3Tex[id] == IntPtr.Zero || t.Bmp[id] == null) continue;
                float w = t.Bmp[id].Width * fv3Items[k].SX, h = t.Bmp[id].Height * fv3Items[k].SY;
                float x0 = t.Px + fv3Items[k].X * s - w / 2f, y0 = t.Py + fv3Items[k].Y * s - h / 2f;
                int a = (int)(fv3Items[k].A * 255f + .5f); if (a > 255) a = 255; if (a <= 0) continue;
                SetTexQuadA(fv3Quad, x0, y0, x0 + w, y0 + h, fv3U[id], fv3V[id], ((uint)a << 24) | 0x00FFFFFFu);
                stars.DrawQuad(fv3Tex[id], fv3Quad);
            }
            if (peli) { if (t.Cuadros == 0) Directory.CreateDirectory(RocolaOsGuia.Peli); t.Cuadros++; RocolaOsGuia.PidePng = Path.Combine(RocolaOsGuia.Peli, "c" + t.Cuadros.ToString("00000") + ".png"); }
        }

        private void RocolaOsFv3Suelta()
        {
            for (int i = 0; i < RocolaOsGuia.N; i++) { if (fv3Tex[i] != IntPtr.Zero) { Tarjeta.Suelta(fv3Tex[i]); fv3Tex[i] = IntPtr.Zero; } fv3Bw[i] = fv3Bh[i] = 0; }
            fv3Ver = -1;
        }
    }
}
