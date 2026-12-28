// (la 55, encargo VIS2, 15-12-2026; REHECHA en el encargo F6B, 15-12-2026) F6 COMO ANIMACION: «Si, pero debe ser como un video o animacion con explicacion detallada, y muy facil de entender» (el dueno, 15-12-2026).
// Clave `guia_atraccion`, ENCENDIDA de fabrica desde F6B (el dueno: «¿Se enciende de fabrica? Si, pero con los cambios que escribo abajo»; cada 70 s).
//
// QUE ES: en la atraccion, de vez en cuando (12 s despues de entrar y luego 70 s DESPUES DE QUE ACABA la anterior), un cuadro abajo con una ANIMACION de 11 pasos de 5,5 a 7 s cada uno (unos 73 s), que
// explica lo fundamental de la rocola SOLO con lo que de verdad hace cada boton (comprobado en Codigo/Form1.cs ProcessCmdKey y Form1.Biblioteca.cs; ver INFORME-F6B.md):
//   (1) una mano echa una moneda y los creditos suben; (2) la pared de discos (por letra); (3) las FLECHAS AMARILLAS (los lados) van de disco en disco dentro de la MISMA pagina;
//   (4) las FLECHAS ROJAS (arriba y abajo) CAMBIAN DE PAGINA (arriba la siguiente, abajo la anterior: «pagina 2 de 40»); (5) el BOTON ROJO REDONDO mantenido + una flecha amarilla salta de LETRA;
//   (6) el VERDE abre el disco y las flechas rojas eligen la cancion; (7) el VERDE pide la cancion (un credito) y el rojo redondo regresa a la pared; (8) la cancion se forma en la cola y suena
//   (con varias monedas se eligen todas de una vez); (9) ROJO redondo mantenido + flecha roja de ARRIBA abre el buscador; (10) se escribe con las flechas y el verde (el rojo borra) y abajo salen
//   los nombres; (11) ROJO redondo mantenido + flecha roja de ABAJO abre la ayuda: la estrella (sin cara) pregunta que quieres hacer.
// A la izquierda el dibujo animado (los botones dibujados como los del pie de XP: las flechas rojas arriba y abajo y amarillas a los lados, el verde y el rojo redondos), a la derecha, en letra
// grande, el numero del paso, su titulo y una explicacion (el tiempo de cada paso sale de sus palabras: unas 2 por segundo mas 1,5 s, de 4,5 a 7 s).
// Se quita al apretar cualquier boton o echar moneda (la atraccion se va), y no abre la estrella. Cuando sale la lista de «lo mas pedido» (15 s de cada 45) la guia se va, espera y, al volver el
// escaparate, EMPIEZA OTRA VEZ EL PASO en que iba.
//
// COMO SE DIBUJA (sin video de archivo, sin trabajo por cuadro): ~60 dibujos sueltos (los botones, la mano, la moneda, la reja de discos...) se hornean UNA vez con SkiaSharp EN UN HILO DE FONDO
// (nice 19, al entrar la atraccion) y se suben a la tarjeta; cada cuadro solo coloca unos 20 de ellos como cuadros de textura con alfa (la funcion pura RocolaOsGuia.Arma da donde y con que alfa,
// sin pedir memoria). El reloj es el del panel.
// Para el video del dueno: ROCOLA_GUIA_PELI=CARPETA pone el reloj de la guia a 20 cuadros por segundo exactos y guarda UN PNG por cuadro de la guia (el compositor, Capturas);
// ROCOLA_GUIA_PELI_DESDE=MS empieza el video en ese ms de la guia (para rehacer solo un trozo) y ROCOLA_GUIA_PELI_PASO=MS cambia los 50 ms por cuadro.
using System;
using System.Drawing;
using System.IO;
using SkiaSharp;
using Rocola.Nativo;

namespace Rocola
{
    internal sealed class RocolaOsGuiaTarjeta
    {
        internal float Env;   // lo que se ve el panel en este cuadro (la pastilla del clima se quita con el)
        internal volatile bool Has;
        internal long FalloHasta;                 // (el horneo fallo: no se reintenta antes de esta hora, Environment.TickCount64)
        internal SKBitmap[] Bmp; internal int Ver; internal float S; internal int W, H;
        internal float Px, Py;                    // la esquina de arriba a la izquierda del cuadro (pixeles)
        internal double Desde, Salida = -1, Fin;  // el reloj del panel (GpuPanel.AhoraMs)
        internal int Cuadros;                     // (el video) cuadros pintados
        // el reloj de la guia: avanza solo mientras se ve (con la lista de «lo mas pedido» encima se para y, al volver, el paso empieza otra vez)
        internal double U, Ultimo; internal bool Rebobinada; internal int Salidas; internal int Creditos = -1, NuevoC = -1;   // los creditos por moneda con que estan horneados los dibujos
        internal volatile int Subida = -1;   // la version de los dibujos que ya esta arriba en la tarjeta (la guia solo sale cuando estan todos)
        // el horneo de fondo
        internal volatile bool Horneando; internal volatile SKBitmap[] Nuevo; internal float NuevoS; internal string NuevoFam; internal long NuevoMs; internal int Horneadas;
    }

    // un dibujo puesto en un cuadro: su centro (unidades del cuadro de 1100 x 270), cuanto se estira y su alfa
    internal struct RocolaOsGuiaItem { internal int Id; internal float X, Y, SX, SY, A; }

    internal static class RocolaOsGuia
    {
        internal const double FundeMs = 380, EntraMs = 450, SaleMs = 450, PrimeraMs = 12000, RepiteMs = 70000;
        internal const int Pasos = 11;
        internal const float PW = 1100f, PH = 270f;
        internal static readonly string Peli = Environment.GetEnvironmentVariable("ROCOLA_GUIA_PELI");
        internal static readonly double PeliPaso = double.TryParse(Environment.GetEnvironmentVariable("ROCOLA_GUIA_PELI_PASO"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double pp) && pp > 0 ? pp : 50.0;   // ms de la guia por cuadro del video
        internal static readonly double PeliDesde = double.TryParse(Environment.GetEnvironmentVariable("ROCOLA_GUIA_PELI_DESDE"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double pd) && pd > 0 ? pd : 0.0;   // (el video) desde que ms de la guia empieza (para rehacer solo un trozo)
        internal static volatile string PidePng;   // (el video) el compositor la guarda tras componer y la borra

        // los dibujos
        internal const int PANEL = 0, TXT = 1 /* 1..11 */, DOT_ON = 12, DOT_OFF = 13, SLOT = 14, DISP0 = 15, DISP1 = 16, DISP3 = 17, COIN = 18, MANO_PINZA = 19, MANO_DEDO = 20, BRILLO = 21,
            FL = 22 /* 22..25: arriba, abajo, izquierda, derecha */, FL_ON = 26 /* 26..29 */, VERDE = 30, VERDE_ON = 31, ROJO = 32, ROJO_ON = 33,
            REJA = 34, REJA2 = 35, REJA3 = 36, MARCO = 37, LISTA = 38, FILA = 39, VISTO = 40, COLA2 = 41, COLA3 = 42, TARJ_SUENA = 43, BARRA = 44, RELLENO = 45,
            BUSCA0 = 46, BUSCA1 = 47, BUSCA2 = 48, MAS = 49, CAB_A1 = 50, CAB_A2 = 51, CAB_B1 = 52, LETRAS = 53, LETRA_SEL = 54, TECLA_SEL = 55,
            VS = 56, VS_ON = 57, RS = 58, RS_ON = 59, ESTRELLA = 60, OPC_SEL = 61, N = 62;
        // anchos, altos y el punto de anclaje (donde se pone el dibujo: el centro, o la punta del dedo, o el centro de la moneda)
        internal static readonly float[] Wd = new float[N], Ht = new float[N], Hx = new float[N], Hy = new float[N];
        internal const float TXW = 470f, TXH = 164f;
        static RocolaOsGuia()
        {
            Def(PANEL, PW, PH); for (int i = 0; i < Pasos; i++) Def(TXT + i, TXW, TXH); Def(DOT_ON, 14, 14); Def(DOT_OFF, 14, 14);
            Def(SLOT, 190, 150); Def(DISP0, 190, 84); Def(DISP1, 190, 84); Def(DISP3, 190, 84); Def(COIN, 52, 52);
            Def(MANO_PINZA, 104, 68, 14, 34); Def(MANO_DEDO, 136, 104, 52, 8); Def(BRILLO, 120, 120);
            for (int i = 0; i < 8; i++) Def(FL + i, 62, 62);
            Def(VERDE, 150, 136, 75, 50); Def(VERDE_ON, 150, 136, 75, 50); Def(ROJO, 150, 136, 75, 50); Def(ROJO_ON, 150, 136, 75, 50);
            Def(REJA, 240, 124); Def(REJA2, 240, 124); Def(REJA3, 240, 124); Def(MARCO, 66, 66); Def(LISTA, 250, 160); Def(FILA, 226, 28); Def(VISTO, 200, 40);
            Def(COLA2, 250, 44); Def(COLA3, 250, 44); Def(TARJ_SUENA, 320, 124); Def(BARRA, 12, 56, 6, 56); Def(RELLENO, 8, 6);
            Def(BUSCA0, 250, 210); Def(BUSCA1, 250, 210); Def(BUSCA2, 250, 210); Def(MAS, 40, 40);
            Def(CAB_A1, 270, 30); Def(CAB_A2, 270, 30); Def(CAB_B1, 270, 30); Def(LETRAS, 270, 30); Def(LETRA_SEL, 27, 28); Def(TECLA_SEL, 25, 25);
            Def(VS, 84, 108, 42, 42); Def(VS_ON, 84, 108, 42, 42); Def(RS, 84, 108, 42, 42); Def(RS_ON, 84, 108, 42, 42);
            Def(ESTRELLA, 260, 210); Def(OPC_SEL, 236, 34);
            // el tiempo de cada paso sale de sus palabras: unas 2 por segundo mas 1,5 s, de 4,5 a 7 s
            double t = 0;
            for (int i = 0; i < Pasos; i++)
            {
                int palabras = (Titulos[i] + " " + Explica[i]).Split(new[] { ' ', '\u00a0' }, StringSplitOptions.RemoveEmptyEntries).Length;
                double d = Math.Min(7.0, Math.Max(4.5, palabras / 2.0 + 1.5)) * 1000.0;
                Dur[i] = d; Ini[i] = t; t += d;
            }
            Ini[Pasos] = t; TotalMs = t;
        }
        private static void Def(int id, float w, float h) { Wd[id] = w; Ht[id] = h; Hx[id] = w / 2; Hy[id] = h / 2; }
        private static void Def(int id, float w, float h, float hx, float hy) { Wd[id] = w; Ht[id] = h; Hx[id] = hx; Hy[id] = hy; }

        internal static readonly string[] Titulos =
        {
            "Echa una moneda", "La pared de discos", "Flechas amarillas", "Flechas rojas", "Salta de letra", "Verde: abre el disco", "Verde: pide la canción", "La cola",
            "Abre el buscador", "Escribe el nombre", "¿Necesitas ayuda?",
        };
        internal static readonly string[] Explica =
        {
            "Cada moneda es un crédito: una\u00a0canción.",   // (con 1 crédito por moneda; con N, Texto1(N))
            "Aquí están todos los discos, por\u00a0letra.",
            "Van de disco en disco, en la misma página.",
            "Arriba: página siguiente. Abajo: la página anterior.",
            "Rojo redondo apretado y una flecha amarilla.",
            "Las flechas rojas eligen la canción.",
            "Cuesta un crédito. El rojo redondo regresa.",
            "Suena cuando le toca. Con varios créditos, elige todas.",
            "Rojo apretado y flecha roja de arriba.",
            "Muévete con flechas, escribe con verde; rojo borra.",
            "Rojo apretado y flecha de abajo: te guía la estrella.",
        };
        // (la 59, encargo ROJ) con menu_rojo=1 los pasos 5, 9 y 11 ensenan el ROJO apretado solo y el menu que sale (mismos tiempos, mismos dibujos de memoria: el menu va en el
        // sitio de ESTRELLA). Se pone antes de hornear, como Creditos
        internal static volatile bool MenuRojo;
        private static string ExplicaDe(int paso)
        {
            if (MenuRojo)
            {
                if (paso == 4) return "Aprieta el rojo: «Ir a una letra».";
                if (paso == 8) return "Aprieta el botón rojo y elige «Buscar».";
                if (paso == 10) return "Aprieta el rojo y elige «Aprender a moverme».";
            }
            return Explica[paso];
        }
        internal static string Explicacion(int paso) { return ExplicaDe(paso); }
        // cuantos creditos da cada moneda (Form1.CreditsPerCoin: hoy 4): lo que dice el paso 1 y el numero que sube en su animacion. Se pone antes de hornear
        internal static volatile int Creditos = 1;
        internal static string Texto1(int n) { return n <= 1 ? "Cada moneda es un crédito: una\u00a0canción." : "Cada moneda da " + n + " créditos: " + n + "\u00a0canciones."; }
        internal static readonly double[] Dur = new double[Pasos], Ini = new double[Pasos + 1];
        internal static readonly double TotalMs;
        // donde empieza el paso en que va el reloj u
        internal static int PasoDe(double u) { int p = 0; for (int i = 0; i < Pasos; i++) if (u >= Ini[i]) p = i; return p; }
        internal static double InicioDelPaso(double u) { return Ini[PasoDe(u)]; }
        // cuantos bytes ocupan los dibujos a la escala s (lo que cuesta de memoria)
        internal static long Bytes(float s) { long b = 0; for (int i = 0; i < N; i++) b += (long)Math.Max(1, (int)Math.Round(Wd[i] * s)) * Math.Max(1, (int)Math.Round(Ht[i] * s)) * 4L; return b; }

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
        // una mano que sigue una ruta: wp = {tiempo, x, y, tiempo, x, y...}; entra a su primer tiempo y se va en el ultimo
        private static void Dedo(double v, float[] wp, bool aprieta, float a)
        {
            int m = wp.Length / 3; double t0 = wp[0], tn = wp[(m - 1) * 3];
            float x = wp[1], y = wp[2];
            for (int i = 1; i < m; i++)
            {
                double ta = wp[(i - 1) * 3], tb = wp[i * 3];
                if (v >= tb) { x = wp[i * 3 + 1]; y = wp[i * 3 + 2]; continue; }
                if (v > ta) { float k = Seg(v, ta, tb); x = Lerp(wp[(i - 1) * 3 + 1], wp[i * 3 + 1], k); y = Lerp(wp[(i - 1) * 3 + 2], wp[i * 3 + 2], k); }
                break;
            }
            float al = Seg(v, t0, t0 + .4) * (1f - Seg(v, tn - .5, tn));
            Mano(MANO_DEDO, x, y, a * al, aprieta);
        }

        // todos los dibujos de un instante (u: milisegundos desde que salio; ge: el fundido de entrada y salida de todo el cuadro, 0 a 1). Devuelve cuantos puso en 'salida'
        internal static int Arma(double u, float ge, RocolaOsGuiaItem[] salida)
        {
            o = salida; n = 0;
            if (ge <= .004f) return 0;
            Pon(PANEL, PW / 2, PH / 2, ge);
            int paso = PasoDe(u);
            double vms = u - Ini[paso], v = vms / 1000.0;
            float e = Math.Min(Sm(vms / FundeMs), Sm((Dur[paso] - vms) / FundeMs));
            float ae = e * ge;
            // los puntos de abajo y el texto del paso
            for (int i = 0; i < Pasos; i++) Pon(i == paso ? DOT_ON : DOT_OFF, 40 + i * 18, 256, i == paso ? 1.25f : 1f, i == paso ? 1.25f : 1f, ge);
            Pon(TXT + paso, 835 + (1f - e) * 18f, 135, ae);
            switch (paso)
            {
                case 0: Moneda(v, ae); break;
                case 1: Pared(v, ae); break;
                case 2: Amarillas(v, ae); break;
                case 3: Rojas(v, ae); break;
                case 4: if (MenuRojo) LetraMenu(v, ae); else Letra(v, ae); break;
                case 5: AbreDisco(v, ae); break;
                case 6: PideCancion(v, ae); break;
                case 7: Cola(v, ae); break;
                case 8: if (MenuRojo) BuscaMenu(v, ae); else AbreBuscador(v, ae); break;
                case 9: EscribeNombre(v, ae); break;
                default: if (MenuRojo) AyudaMenu(v, ae); else Ayuda(v, ae); break;
            }
            int r = n; o = null; return r;
        }

        // el centro de lo que se dibuja a la derecha del dibujo de los botones (la pared, el disco, el buscador)
        private const float RX = 430f, RY = 142f;
        // el centro de la casilla (c, r) de la reja puesta en (rx, RY): la reja mide 240 x 124 y sus casillas 54 con paso de 60
        private static float DiscoX(float rx, float c) { return rx - 90f + 60f * c; }
        private static float DiscoY(float r) { return RY - 32f + 60f * r; }

        // la cruz de flechas: on = cual esta apretada (0 arriba, 1 abajo, 2 izquierda, 3 derecha; -1 ninguna)
        private static void Cruz(float a, int on, float cx, float uy, float dy, float lx, float rx, float ly)
        {
            Pon(on == 0 ? FL_ON : FL, cx, uy, a);
            Pon(on == 1 ? FL_ON + 1 : FL + 1, cx, dy, a);
            Pon(on == 2 ? FL_ON + 2 : FL + 2, lx, ly, a);
            Pon(on == 3 ? FL_ON + 3 : FL + 3, rx, ly, a);
        }

        // (1) la moneda: la mano la baja a la ranura y los creditos pasan de 0 a 1 (mas despacio que antes: el paso dura 6,5 s)
        private static void Moneda(double v0, float a)
        {
            double v = v0 / 1.55;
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

        // (2) la pared de discos: la cabecera con la letra y la pagina, la reja de discos y el abecedario
        private static void Pared(double v, float a)
        {
            const float px = 300f;
            Pon(CAB_A1, px, 64, a * Seg(v, .3, .8));
            Pon(REJA, px, RY, a * Seg(v, .6, 1.1));
            Pon(LETRAS, px, 226, a * Seg(v, 1.4, 1.9));
            // la letra A se marca (late), y despues el disco de arriba a la izquierda
            float late = .65f + .35f * (float)Math.Sin(v * 5.0);
            Pon(LETRA_SEL, px - 121.5f, 226, a * Seg(v, 2.2, 2.6) * late);
            Pon(MARCO, px - 90f, RY - 32f, a * Seg(v, 3.4, 3.9));
        }

        // (3) las FLECHAS AMARILLAS (izquierda y derecha): mueven el marco de disco en disco, dentro de la misma pagina
        private static readonly float[] RutaAmarillas = { 0.0f, 300, 250, 0.9f, 232, 146, 3.1f, 232, 146, 3.9f, 108, 146, 4.5f, 108, 146, 5.6f, 250, 262 };
        private static void Amarillas(double v, float a)
        {
            bool pd = Pul(v, 1.3, 1.55) || Pul(v, 2.0, 2.25) || Pul(v, 2.7, 2.95), pi = Pul(v, 4.0, 4.25);
            Cruz(a, pd ? 3 : pi ? 2 : -1, 170, 78, 202, 108, 232, 140);
            Pon(CAB_A1, RX, 60, a);
            Pon(REJA, RX, RY, a);
            float c = Seg(v, 1.4, 1.6) + Seg(v, 2.1, 2.3) + Seg(v, 2.8, 3.0) - Seg(v, 4.1, 4.3);
            Pon(MARCO, DiscoX(RX, c), DiscoY(0), a);
            Dedo(v, RutaAmarillas, pd || pi, a);
        }

        // (4) las FLECHAS ROJAS (arriba y abajo): cambian de pagina (arriba la siguiente, abajo la anterior)
        private static readonly float[] RutaRojas = { 0.0f, 300, 250, 0.9f, 170, 84, 2.0f, 170, 84, 2.8f, 170, 208, 4.0f, 170, 208, 5.2f, 250, 262 };
        private static void Rojas(double v, float a)
        {
            bool pu = Pul(v, 1.4, 1.65), pdn = Pul(v, 3.3, 3.55);
            Cruz(a, pu ? 0 : pdn ? 1 : -1, 170, 78, 202, 108, 232, 140);
            float p = Seg(v, 1.55, 2.1) - Seg(v, 3.45, 4.0);   // 0 = pagina 1, 1 = pagina 2
            Pon(CAB_A1, RX, 60, a * (1f - p));
            Pon(CAB_A2, RX, 60, a * p);
            Pon(REJA, RX - 40f * p, RY, a * (1f - p));
            Pon(REJA2, RX + 40f * (1f - p), RY, a * p);
            Pon(MARCO, DiscoX(RX, 0), DiscoY(0), a);
            Dedo(v, RutaRojas, pu || pdn, a);
        }

        // (5) el BOTON ROJO REDONDO mantenido + una flecha amarilla: salta de letra (A -> B)
        private static readonly float[] RutaLetraRojo = { 0.0f, 190, 258, 0.8f, 112, 156, 4.4f, 112, 156, 5.4f, 60, 262 };
        private static readonly float[] RutaLetraFlecha = { 0.4f, 320, 258, 1.3f, 242, 156, 3.4f, 242, 156, 4.4f, 330, 262 };
        private static void Letra(double v, float a)
        {
            bool rojo = Pul(v, .8, 4.5), fl = Pul(v, 2.5, 2.8);
            Pon(rojo ? ROJO_ON : ROJO, 112, 150, a);
            Pon(MAS, 177, 148, a);
            Pon(fl ? FL_ON + 3 : FL + 3, 242, 150, a);
            float l = Seg(v, 2.7, 3.3);   // 0 = letra A, 1 = letra B
            Pon(CAB_A1, RX, 60, a * (1f - l));
            Pon(CAB_B1, RX, 60, a * l);
            Pon(REJA, RX, RY, a * (1f - l));
            Pon(REJA3, RX, RY, a * l);
            Pon(LETRAS, RX, 226, a);
            Pon(LETRA_SEL, RX - 121.5f + 27f * l, 226, a);
            Pon(MARCO, DiscoX(RX, 0), DiscoY(0), a);
            Dedo(v, RutaLetraRojo, rojo, a);
            Dedo(v, RutaLetraFlecha, fl, a);
        }

        // (6) el VERDE abre el disco; dentro, las flechas rojas (arriba y abajo) eligen la cancion
        private static readonly float[] RutaAbre = { 0.0f, 150, 258, 0.8f, 100, 146, 2.3f, 100, 146, 3.1f, 235, 201, 4.6f, 235, 201, 5.6f, 300, 262 };
        private static void AbreDisco(double v, float a)
        {
            bool vd = Pul(v, 1.2, 1.5), ab = Pul(v, 3.6, 3.85);
            Pon(vd ? VERDE_ON : VERDE, 100, 140, a);
            Pon(FL, 235, 85, a);
            Pon(ab ? FL_ON + 1 : FL + 1, 235, 195, a);
            float k = Seg(v, 1.25, 1.8);
            Pon(REJA, RX, RY, a * (1f - k));
            Pon(MARCO, DiscoX(RX, 1), DiscoY(0), a * (1f - k));
            if (k > 0) Pon(LISTA, Lerp(DiscoX(RX, 1), RX, k), Lerp(DiscoY(0), RY, k), Lerp(.3f, 1f, k), Lerp(.3f, 1f, k), a * k);
            float row = Seg(v, 3.7, 3.95);
            Pon(FILA, RX, 139f + 30f * row, 1f, 1f, a * Seg(v, 1.9, 2.2));
            Dedo(v, RutaAbre, vd || ab, a);
        }

        // (7) el VERDE pide la cancion (cuesta un credito) y el ROJO redondo regresa a la pared
        private static readonly float[] RutaPide = { 0.0f, 150, 258, 0.8f, 100, 146, 2.4f, 100, 146, 3.4f, 225, 146, 4.9f, 225, 146, 5.9f, 300, 262 };
        private static void PideCancion(double v, float a)
        {
            bool vd = Pul(v, 1.3, 1.6), rj = Pul(v, 4.2, 4.5);
            Pon(vd ? VERDE_ON : VERDE, MenuRojo ? 90 : 100, 140, a);
            Pon(rj ? ROJO_ON : ROJO, MenuRojo ? 236 : 225, 140, a);   // (con «MENÚ / VOLVER» debajo, un poco mas separado)
            float back = Seg(v, 4.5, 5.0);   // 0 = el disco abierto, 1 = la pared
            Pon(LISTA, RX, RY, a * (1f - back));
            Pon(FILA, RX, 169, a * (1f - back));
            float pop = Seg(v, 1.5, 1.75);
            Pon(VISTO, RX, 222, 1f + .12f * (1f - Seg(v, 1.75, 2.1)) * pop, 1f + .12f * (1f - Seg(v, 1.75, 2.1)) * pop, a * pop * (1f - back));
            Pon(REJA, RX, RY, a * Seg(v, 4.7, 5.2));
            Pon(MARCO, DiscoX(RX, 1), DiscoY(0), a * Seg(v, 4.7, 5.2));
            Dedo(v, RutaPide, vd || rj, a);
        }

        // (8) la cola: con 3 monedas se eligen las 3 de una vez, se forman solas y suenan una tras otra
        private static void Cola(double v, float a)
        {
            float d3 = Seg(v, .2, .6) * (1f - Seg(v, 4.2, 4.6));
            Pon(DISP3, 130, 138, a * d3);
            Pon(DISP0, 130, 138, a * Seg(v, 4.2, 4.6));
            const float cx = 410, cy = 98;
            float s = Seg(v, 1.0, 1.5);
            Pon(TARJ_SUENA, cx, cy, .96f + .04f * s, .96f + .04f * s, a * s);
            if (s > 0.01f)
            {
                // las barras que bailan y la linea que avanza
                float t = (float)v;
                for (int k = 0; k < 5; k++)
                {
                    float h = .42f + .58f * (.5f + .5f * (float)Math.Sin(t * (6.2 + k * 1.7) + k * 1.3));
                    Pon(BARRA, cx - 160 + 252 + 14 * k, cy - 62 + 92, 1f, h, a * s);
                }
                float p = Seg(v, 1.5, 6.5) * .5f;
                float w = Math.Max(.01f, 288 * p);
                Pon(RELLENO, cx - 160 + 16 + w / 2, cy - 62 + 107, w / 8f, 1f, a * s);
            }
            float c2 = Seg(v, 2.4, 2.9), c3 = Seg(v, 3.6, 4.1);
            Pon(COLA2, 410 + 24f * (1f - c2), 190, a * c2);
            Pon(COLA3, 410 + 24f * (1f - c3), 238, a * c3);
        }

        // (9) ROJO redondo mantenido + la flecha roja de ARRIBA: abre el buscador
        private static readonly float[] RutaBuscaRojo = { 0.0f, 190, 258, 0.7f, 112, 156, 3.6f, 112, 156, 4.6f, 60, 262 };
        private static readonly float[] RutaBuscaFlecha = { 0.3f, 320, 258, 1.1f, 242, 156, 2.6f, 242, 156, 3.6f, 330, 262 };
        private static void AbreBuscador(double v, float a)
        {
            bool rojo = Pul(v, .8, 3.7), arr = Pul(v, 1.5, 1.8);
            Pon(rojo ? ROJO_ON : ROJO, 112, 150, a);
            Pon(MAS, 177, 148, a);
            Pon(arr ? FL_ON : FL, 242, 150, a);
            float b = Seg(v, 1.7, 2.2);
            Pon(REJA, RX, RY, a * (1f - b));
            Pon(MARCO, DiscoX(RX, 0), DiscoY(0), a * (1f - b));
            if (b > 0) { float k = Lerp(.85f, 1f, b); Pon(BUSCA0, 435, 140, k, k, a * b); }
            Dedo(v, RutaBuscaRojo, rojo, a);
            Dedo(v, RutaBuscaFlecha, arr, a);
        }

        // (10) las flechas mueven el cursor por el teclado de la rocola (el de la 54: los numeros, QWERTY con la Ñ, ESPACIO y BORRAR; empieza en la Q), el VERDE escribe, el ROJO borra y
        // abajo sale lo que se parece: se escribe «Be». (la 57, 17-12-2026: el dueno quiso otra vez el teclado de la 54 y que la guia lo ensene; antes era el teclado ABC de F14, que ya no
        // viene de fabrica). El dedo de la flecha izquierda va en x 54 y no en 48, para que la mano no se salga del cuadro.
        // (la 59, ERRORES-59 punto 30) LA RUTA ES LA DEL TECLADO DE VERDAD: el buscador del bar (el de las portadas, buscador_portadas=1; Codigo/BuscadorPortadasGpu.cs, MoveSelNuevo) al
        // subir o bajar de fila va a la tecla MAS CERCANA (con empate, la de la izquierda), y la fila ZXCVBNM esta corrida tecla y media: desde la B, arriba llega a la H y no a la G. Antes la guia
        // suponia que arriba guardaba el numero de tecla y su «dos arriba y dos a la izquierda» en la rocola escribia «BR». Ahora: B, dos flechas abajo (la A, la Z) y cuatro a la derecha
        // (la X, la C, la V, la B), y verde; E, dos arriba (la H, la Y) y TRES a la izquierda (la T, la R, la E), y verde. --prueba-guia mueve un buscador de verdad con estas mismas flechas.
        private static readonly float[] RutaEscribe = { 0.4f, 300, 250, 0.75f, 110, 208, 1.25f, 110, 208, 1.45f, 172, 146, 2.45f, 172, 146, 2.7f, 250, 98, 3.05f, 250, 98, 3.3f, 110, 84,
            3.8f, 110, 84, 4.0f, 54, 146, 4.72f, 54, 146, 4.97f, 250, 98, 5.3f, 250, 98, 6.1f, 300, 262 };
        // las teclas por las que pasa el cursor (fila y columna, desde la Q) y cuando empieza a moverse a la siguiente; cada flecha se ve apretada de 0,05 s antes a 0,12 s despues.
        // VerdeEscribe: cuando se aprieta el verde (0,25 s), una vez en la B y otra en la E. (internal: --prueba-guia las lee)
        internal static readonly int[] TeclasEscribe = { 1, 0, 2, 0, 3, 0, 3, 1, 3, 2, 3, 3, 3, 4, 2, 5, 1, 5, 1, 4, 1, 3, 1, 2 };
        internal static readonly float[] MueveEscribe = { 0.85f, 1.12f, 1.5f, 1.77f, 2.04f, 2.31f, 3.4f, 3.67f, 4.05f, 4.32f, 4.59f };
        internal static readonly float[] VerdeEscribe = { 2.75f, 5.0f };
        private static void EscribeNombre(double v, float a)
        {
            // el cursor (TECLA_SEL) y la flecha apretada: el dibujo del buscador va con su centro en (435, 140), asi que su esquina esta en (310, 35)
            float x = 310f + TeclaIzq(1, 0) + TecLado / 2, y = 35f + TeclaArr(1) + TecLado / 2;
            int on = -1;
            for (int k = 0; k < MueveEscribe.Length; k++)
            {
                int r0 = TeclasEscribe[2 * k], c0 = TeclasEscribe[2 * k + 1], r1 = TeclasEscribe[2 * k + 2], c1 = TeclasEscribe[2 * k + 3];
                float m = Seg(v, MueveEscribe[k], MueveEscribe[k] + .2);
                x += (TeclaIzq(r1, c1) - TeclaIzq(r0, c0)) * m; y += (TeclaArr(r1) - TeclaArr(r0)) * m;
                if (Pul(v, MueveEscribe[k] - .05, MueveEscribe[k] + .12)) on = r1 < r0 ? 0 : r1 > r0 ? 1 : c1 < c0 ? 2 : 3;
            }
            bool vd = Pul(v, VerdeEscribe[0], VerdeEscribe[0] + .25) || Pul(v, VerdeEscribe[1], VerdeEscribe[1] + .25);
            Cruz(a, on, 110, 78, 202, 48, 172, 140);
            Pon(vd ? VS_ON : VS, 250, 92, a);
            Pon(RS, 250, 192, a);
            float t1 = Seg(v, VerdeEscribe[0] + .15, VerdeEscribe[0] + .45), t2 = Seg(v, VerdeEscribe[1] + .15, VerdeEscribe[1] + .45);
            Pon(BUSCA0, 435, 140, a * (1f - t1));
            Pon(BUSCA1, 435, 140, a * t1 * (1f - t2));
            Pon(BUSCA2, 435, 140, a * t2);
            Pon(TECLA_SEL, x, y, a * Seg(v, .2, .5));
            Dedo(v, RutaEscribe, on >= 0 || vd, a);
        }

        // (11) ROJO redondo mantenido + la flecha roja de ABAJO: abre la ayuda (la estrella, sin cara, pregunta que quieres hacer)
        private static readonly float[] RutaAyudaRojo = { 0.0f, 190, 258, 0.7f, 112, 156, 3.6f, 112, 156, 4.6f, 60, 262 };
        private static readonly float[] RutaAyudaFlecha = { 0.3f, 320, 258, 1.1f, 242, 156, 5.2f, 242, 156, 6.2f, 330, 262 };
        private static void Ayuda(double v, float a)
        {
            bool rojo = Pul(v, .8, 3.7), abj = Pul(v, 1.5, 1.8) || Pul(v, 4.5, 4.8);
            Pon(rojo ? ROJO_ON : ROJO, 112, 150, a);
            Pon(MAS, 177, 148, a);
            Pon(abj ? FL_ON + 1 : FL + 1, 242, 150, a);
            float b = Seg(v, 1.8, 2.4);
            Pon(REJA, RX, RY, a * (1f - b));
            Pon(MARCO, DiscoX(RX, 0), DiscoY(0), a * (1f - b));
            if (b > 0) { float k = Lerp(.85f, 1f, b); Pon(ESTRELLA, 440, 140, k, k, a * b); }
            // la opcion marcada: la primera y, con otra flecha de abajo, la segunda
            float sel = Seg(v, 4.6, 4.9);
            Pon(OPC_SEL, 440f, 140f + 40f * sel, a * Seg(v, 2.6, 3.0));
            Dedo(v, RutaAyudaRojo, rojo, a);
            Dedo(v, RutaAyudaFlecha, abj, a);
        }

        // ---- (la 59) con el menu del boton rojo: una sola mano en el ROJO, sale el menu (ESTRELLA), flechas y VERDE ----
        private const float MX = 440f, MY = 140f;
        // el menu con la opcion 'sel' marcada (0 buscar, 1 ir a una letra, 2 aprender; se desliza entre ellas)
        private static void Menu(float a, float sel) { Pon(ESTRELLA, MX, MY, a); Pon(OPC_SEL, MX, MY + 40f * sel, a); }

        private static readonly float[] RutaLetraMenu = { 0.0f, 190, 258, 0.6f, 98, 156, 1.1f, 98, 156, 1.7f, 162, 70, 2.3f, 162, 70, 2.8f, 228, 156, 3.4f, 228, 156, 3.9f, 162, 70, 4.6f, 162, 70, 5.0f, 228, 156, 5.5f, 228, 156, 6.3f, 300, 262 };
        private static void LetraMenu(double v, float a)
        {
            bool rojo = Pul(v, .7, 1.0), aba = Pul(v, 1.9, 2.15), vd1 = Pul(v, 2.95, 3.2), der = Pul(v, 4.1, 4.35), vd2 = Pul(v, 5.15, 5.4);
            Pon(rojo ? ROJO_ON : ROJO, 95, 140, a);
            Pon(vd1 || vd2 ? VERDE_ON : VERDE, 232, 140, a);
            float reja = Seg(v, 3.3, 3.6);   // 0 = el menu (o antes, la pared), 1 = las letras
            float menu = Seg(v, 1.05, 1.35) * (1f - reja);
            Pon(FL + (reja > .5f ? 3 : 1) + (aba || der ? FL_ON - FL : 0), 162, 62, a);
            float pag = Seg(v, 5.35, 5.8);   // la pared de la letra B
            Pon(CAB_A1, RX, 60, a * (1f - menu) * (1f - pag));
            Pon(REJA, RX, RY, a * (1f - menu) * (1f - pag));
            Menu(a * menu, Seg(v, 2.0, 2.25));
            Pon(CAB_B1, RX, 60, a * pag);
            Pon(REJA3, RX, RY, a * pag);
            Pon(MARCO, DiscoX(RX, 0), DiscoY(0), a * (1f - menu) * (1f - reja + pag));
            Pon(LETRAS, RX, 238, a * reja);   // (28-12-2026) un poco mas abajo: «ENTRAR / PONER» quedaba pegado a la tira (y derecha con el letrero de arriba)
            Pon(LETRA_SEL, RX - 121.5f + 27f * Seg(v, 4.2, 4.45), 238, a * reja);
            Dedo(v, RutaLetraMenu, rojo || aba || vd1 || der || vd2, a);
        }

        private static readonly float[] RutaBuscaMenu = { 0.0f, 190, 258, 0.7f, 98, 156, 1.6f, 98, 156, 2.5f, 228, 156, 4.2f, 228, 156, 5.3f, 300, 262 };
        private static void BuscaMenu(double v, float a)
        {
            bool rojo = Pul(v, .9, 1.2), vd = Pul(v, 3.2, 3.5);
            Pon(rojo ? ROJO_ON : ROJO, 95, 140, a);
            Pon(vd ? VERDE_ON : VERDE, 232, 140, a);
            float menu = Seg(v, 1.3, 1.6), b = Seg(v, 3.55, 4.0);
            Pon(REJA, RX, RY, a * (1f - menu));
            Pon(MARCO, DiscoX(RX, 0), DiscoY(0), a * (1f - menu));
            Menu(a * menu * (1f - b), 0f);
            if (b > 0) { float k = Lerp(.85f, 1f, b); Pon(BUSCA0, 435, 140, k, k, a * b); }
            Dedo(v, RutaBuscaMenu, rojo || vd, a);
        }

        private static readonly float[] RutaAyudaMenu = { 0.0f, 190, 258, 0.6f, 98, 156, 1.2f, 98, 156, 1.9f, 162, 70, 3.8f, 162, 70, 4.5f, 228, 156, 5.6f, 228, 156, 6.6f, 300, 262 };
        private static void AyudaMenu(double v, float a)
        {
            bool rojo = Pul(v, .8, 1.1), ab1 = Pul(v, 2.3, 2.55), ab2 = Pul(v, 3.2, 3.45), vd = Pul(v, 4.9, 5.2);
            Pon(rojo ? ROJO_ON : ROJO, 95, 140, a);
            Pon(vd ? VERDE_ON : VERDE, 232, 140, a);
            Pon(ab1 || ab2 ? FL_ON + 1 : FL + 1, 162, 62, a);
            float menu = Seg(v, 1.2, 1.5);
            Pon(REJA, RX, RY, a * (1f - menu));
            Pon(MARCO, DiscoX(RX, 0), DiscoY(0), a * (1f - menu));
            Menu(a * menu, Seg(v, 2.4, 2.65) + Seg(v, 3.3, 3.55));
            Dedo(v, RutaAyudaMenu, rojo || ab1 || ab2 || vd, a);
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
            try
            {
                for (int id = 0; id < N; id++)
                {
                    SKBitmap b = Mapa(id, s);
                    r[id] = b;
                    using (SKCanvas g = new SKCanvas(b))
                    {
                        g.Clear(SKColors.Transparent);
                        g.Scale(b.Width / Wd[id], b.Height / Ht[id]);
                        Pinta(g, id, s, fam);
                    }
                }
            }
            catch { foreach (SKBitmap b in r) if (b != null) b.Dispose(); throw; }   // (si falla a medias, lo ya hecho se suelta)
            return r;
        }

        private static Rocola.Nativo.Letra Fu(string fam, float px, float s) { return Rocola.Nativo.Letra.EnPixeles(fam, Math.Max(8f, px * s), true); }

        private static void Pinta(SKCanvas g, int id, float s, string fam)
        {
            if (id == PANEL) PintaPanel(g, s, fam);
            else if (id >= TXT && id < TXT + Pasos) PintaTexto(g, id - TXT, s, fam);
            else if (id == DOT_ON) { using (SKPaint p = Rel(C(255, 222, 120))) g.DrawCircle(7, 7, 6, p); }
            else if (id == DOT_OFF) { using (SKPaint p = Rel(C(255, 255, 255, 70))) g.DrawCircle(7, 7, 5, p); }
            else if (id == SLOT) PintaRanura(g, s, fam);
            else if (id == DISP0 || id == DISP1 || id == DISP3) PintaCreditos(g, id == DISP1 ? Creditos.ToString() : id == DISP3 ? "3" : "0", s, fam);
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
            else if (id >= REJA && id <= REJA3) PintaReja(g, id - REJA);
            else if (id == MARCO)
            {
                using (SKPaint p = Tra(C(255, 214, 110, 120), 9)) g.DrawRoundRect(new SKRect(6, 6, 60, 60), 11, 11, p);
                using (SKPaint p = Tra(C(255, 255, 255, 250), 4)) g.DrawRoundRect(new SKRect(4, 4, 62, 62), 11, 11, p);
            }
            else if (id == LISTA) PintaLista(g, s, fam);
            else if (id == FILA) { Caja(g, 1, 1, 224, 26, 8, C(70, 200, 105, 80), C(110, 235, 140, 235), 2.2f); }
            else if (id == VISTO) PintaVisto(g, s, fam);
            else if (id == COLA2 || id == COLA3) PintaCola(g, id == COLA3, s, fam);
            else if (id == TARJ_SUENA) PintaTarjSuena(g, s, fam);
            else if (id == BARRA)
            {
                using (SKShader sh = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(0, 56), new[] { C(170, 255, 195), C(70, 200, 105) }, null, SKShaderTileMode.Clamp))
                using (SKPaint p = new SKPaint { IsAntialias = true, Shader = sh }) g.DrawRoundRect(new SKRect(0, 0, 12, 56), 4, 4, p);
            }
            else if (id == RELLENO) { using (SKPaint p = Rel(C(110, 235, 140))) g.DrawRoundRect(new SKRect(0, 0, 8, 6), 3, 3, p); }
            else if (id >= BUSCA0 && id <= BUSCA2) PintaBusca(g, id - BUSCA0, s, fam);
            else if (id == MAS)
            {
                using (SKPaint p = Tra(C(255, 255, 255, 240), 8)) { g.DrawLine(8, 20, 32, 20, p); g.DrawLine(20, 8, 20, 32, p); }
            }
            else if (id == CAB_A1) PintaCab(g, s, fam, "A", 1, 40);
            else if (id == CAB_A2) PintaCab(g, s, fam, "A", 2, 40);
            else if (id == CAB_B1) PintaCab(g, s, fam, "B", 1, 31);
            else if (id == LETRAS) PintaLetras(g, s, fam);
            else if (id == LETRA_SEL) Caja(g, 1, 1, 25, 26, 7, C(255, 214, 110, 70), C(255, 226, 140), 2.4f);
            else if (id == TECLA_SEL) Caja(g, 1, 1, 23, 23, 5, C(255, 214, 110, 60), C(255, 226, 140), 2.6f);
            else if (id >= VS && id <= RS_ON) PintaBotonChico(g, id == VS || id == VS_ON, id == VS_ON || id == RS_ON, s, fam);
            else if (id == ESTRELLA) PintaEstrella(g, s, fam);   // (con menu_rojo, el menu del boton rojo)
            else if (id == OPC_SEL) Caja(g, 1, 1, 234, 32, 9, C(255, 214, 110, 60), C(255, 226, 140), 2.4f);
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
                float tx = 68, ancho = TXW - tx - 4;
                string[] tl = Parte(Titulos[paso], ft, ancho * s), el = Parte(paso == 0 ? Texto1(Creditos) : paso == 2 && RocolaOsUso.Detalles ? "Van de disco en disco, y siguen en otra página." : ExplicaDe(paso), fs, ancho * s);
                float lt = 42, le = 29, alto = tl.Length * lt + 12 + el.Length * le, y0 = Math.Max(0, (TXH - alto) / 2);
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
            using (Rocola.Nativo.Letra f = Fu(fam, 14, s)) Escribe(g, verde ? "ENTRAR / PONER" : MenuRojo ? "MENÚ / VOLVER" : "VOLVER", f, C(255, 255, 255), 0, 106, 150, 26, Alinea.Centro);
        }

        private static readonly int[] Colores = { 0x7A1FA8, 0x3E9A4A, 0x2D6FC8, 0xD8782C, 0xC03A5E, 0x2FA6A0, 0x8A5CD0, 0xC9A12C };
        private static void PintaReja(SKCanvas g, int variante)
        {
            int[] desfase = { 0, 3, 5 };
            for (int r = 0; r < 2; r++)
                for (int c = 0; c < 4; c++)
                {
                    int k = Colores[(r * 4 + c + desfase[variante]) % 8]; SKColor col = C((k >> 16) & 255, (k >> 8) & 255, k & 255);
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
            Caja(g, 2, 3, 216, 34, 17, C(70, 200, 105), C(140, 250, 170), 2);
            using (SKPaint p = Tra(C(6, 40, 18), 4)) { g.DrawLine(18, 21, 25, 28, p); g.DrawLine(25, 28, 38, 12, p); }
            using (Rocola.Nativo.Letra f = Fu(fam, 18, s)) Escribe(g, "¡Pedida! Cuesta 1 crédito", f, C(6, 40, 18), 44, 4, 170, 32, Alinea.Cerca);
        }

        private static void Portada(SKCanvas g, float x, float y, float l, int color)
        {
            SKColor col = C((color >> 16) & 255, (color >> 8) & 255, color & 255);
            using (SKPaint p = Rel(col)) g.DrawRoundRect(new SKRect(x, y, x + l, y + l), l * .14f, l * .14f, p);
            using (SKPaint p = Rel(C(255, 255, 255, 235))) g.DrawOval(new SKRect(x + l * .3f, y + l * .22f, x + l * .7f, y + l * .78f), p);
        }

        private static void PintaCola(SKCanvas g, bool tercera, float s, string fam)
        {
            Caja(g, 2, 2, 246, 40, 14, C(11, 19, 38), C(110, 160, 230, 200), 2.2f);
            Portada(g, 8, 6, 32, tercera ? 0x2D6FC8 : 0x3E9A4A);
            using (Rocola.Nativo.Letra f = Fu(fam, 17, s)) Escribe(g, tercera ? "Una más" : "Otra canción", f, C(255, 255, 255), 48, 2, 196, 22, Alinea.Cerca);
            using (Rocola.Nativo.Letra f = Fu(fam, 13, s)) Escribe(g, tercera ? "Va en el lugar 2" : "Va en el lugar 1", f, C(170, 195, 250), 48, 22, 196, 18, Alinea.Cerca);
        }

        private static void PintaTarjSuena(SKCanvas g, float s, string fam)
        {
            Caja(g, 2, 2, 316, 120, 18, C(11, 19, 38), C(110, 235, 140, 220), 2.6f);
            Portada(g, 14, 14, 72, 0x7A1FA8);
            using (Rocola.Nativo.Letra f = Fu(fam, 14, s)) Escribe(g, "AHORA SUENA", f, C(120, 240, 150), 98, 12, 200, 20, Alinea.Cerca);
            using (Rocola.Nativo.Letra f = Fu(fam, 21, s)) Escribe(g, "Mi canción", f, C(255, 255, 255), 98, 32, 140, 30, Alinea.Cerca);
            using (Rocola.Nativo.Letra f = Fu(fam, 15, s)) Escribe(g, "Los Ejemplos", f, C(170, 195, 250), 98, 62, 130, 22, Alinea.Cerca);
            using (SKPaint p = Rel(C(255, 255, 255, 40))) g.DrawRoundRect(new SKRect(16, 104, 304, 110), 3, 3, p);
        }

        private const string Letras26 = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        // el buscador con el teclado de la rocola (el de la 54: los numeros, QWERTY con la Ñ y la fila ZXCVBNM corrida una tecla y media, como en la rocola; ESPACIO, mas ancho, y BORRAR
        // abajo), la casilla de lo escrito y abajo lo que se parece (estado 0: nada escrito, 1: «B», 2: «Be» y su sugerencia). (la 57: antes era el teclado ABC de F14)
        // Las teclas miden 21 x 21 con paso de 23,2 a lo ancho y 23 a lo alto dentro del dibujo de 250 x 210.
        private const float TecX0 = 9f, TecY0 = 43f, TecPasoX = 23.2f, TecPasoY = 23f, TecLado = 21f;
        private static readonly string[] FilasTeclas = { "1234567890", "QWERTYUIOP", "ASDFGHJKLÑ", "ZXCVBNM" };
        private static float TeclaIzq(int r, int c) { return TecX0 + TecPasoX * (c + (r == 3 ? 1.5f : 0f)); }
        private static float TeclaArr(int r) { return TecY0 + TecPasoY * r; }
        private static void PintaBusca(SKCanvas g, int estado, float s, string fam)
        {
            Caja(g, 1, 1, 248, 208, 16, C(11, 19, 38), C(110, 170, 240, 225), 2.4f);
            Caja(g, 10, 8, 230, 30, 8, C(5, 11, 26), C(110, 160, 230, 230), 2);
            string txt = estado == 0 ? "" : estado == 1 ? "B" : "Be";
            if (estado == 0)
            {
                using (Rocola.Nativo.Letra f = Fu(fam, 15, s)) Escribe(g, "Escribe el nombre", f, C(140, 160, 205), 20, 8, 210, 30, Alinea.Cerca);
            }
            else
            {
                using (Rocola.Nativo.Letra f = Fu(fam, 20, s)) Escribe(g, txt, f, C(255, 255, 255), 20, 8, 200, 30, Alinea.Cerca);
                using (SKPaint p = Rel(C(255, 255, 255, 240))) g.DrawRect(new SKRect(22 + 13 * txt.Length, 14, 24.5f + 13 * txt.Length, 32), p);
            }
            using (Rocola.Nativo.Letra f = Fu(fam, 13, s))
            {
                for (int r = 0; r < FilasTeclas.Length; r++)
                    for (int c = 0; c < FilasTeclas[r].Length; c++)
                    {
                        float x = TeclaIzq(r, c), y = TeclaArr(r);
                        Caja(g, x, y, TecLado, TecLado, 5, C(60, 100, 170, 60), C(110, 160, 230, 150), 1.3f);
                        Escribe(g, FilasTeclas[r].Substring(c, 1), f, C(255, 255, 255), x, y, TecLado, TecLado, Alinea.Centro);
                    }
            }
            float ye = TeclaArr(4), fin = TeclaIzq(0, 9) + TecLado;
            using (Rocola.Nativo.Letra f = Fu(fam, 12, s))
            {
                Caja(g, TecX0, ye, 134, TecLado, 5, C(60, 100, 170, 60), C(110, 160, 230, 150), 1.3f);
                Escribe(g, "ESPACIO", f, C(255, 255, 255), TecX0, ye, 134, TecLado, Alinea.Centro);
                Caja(g, TecX0 + 138, ye, fin - TecX0 - 138, TecLado, 5, C(228, 72, 72, 50), C(228, 72, 72, 170), 1.3f);
                Escribe(g, "BORRAR", f, C(255, 255, 255), TecX0 + 138, ye, fin - TecX0 - 138, TecLado, Alinea.Centro);
            }
            if (estado == 2)
            {
                Caja(g, 10, 166, 230, 28, 8, C(70, 130, 230, 90), C(110, 170, 240, 190), 1.8f);
                using (Rocola.Nativo.Letra f = Fu(fam, 16, s)) Escribe(g, "Belanova", f, C(255, 255, 255), 20, 166, 210, 28, Alinea.Cerca);
            }
        }

        private static void PintaCab(SKCanvas g, float s, string fam, string letra, int pagina, int total)
        {
            Caja(g, 1, 1, 268, 28, 10, C(12, 24, 52, 235), C(120, 170, 240, 200), 2);
            using (SKPaint p = Rel(C(255, 214, 110))) g.DrawCircle(15, 15, 5, p);
            using (Rocola.Nativo.Letra f = Fu(fam, 15, s)) Escribe(g, "LETRA " + letra, f, C(255, 255, 255), 26, 1, 100, 28, Alinea.Cerca);
            using (Rocola.Nativo.Letra f = Fu(fam, 13, s)) Escribe(g, RocolaOsT59.PaginaChica + pagina + " de " + total, f, C(190, 210, 255), 130, 1, 130, 28, Alinea.Lejos);
        }

        private static void PintaLetras(SKCanvas g, float s, string fam)
        {
            Caja(g, 1, 1, 268, 28, 10, C(12, 24, 52, 235), C(120, 170, 240, 200), 2);
            using (Rocola.Nativo.Letra f = Fu(fam, 15, s))
            {
                for (int i = 0; i < 9; i++) Escribe(g, Letras26.Substring(i, 1), f, C(230, 238, 255), 27 * i, 1, 27, 28, Alinea.Centro);
                Escribe(g, "…", f, C(150, 170, 215), 27 * 9, 1, 27, 28, Alinea.Centro);
            }
        }

        // un boton redondo chico (sin su rotulo de abajo del grande): VERDE «escribe» y ROJO «borra»
        private static void PintaBotonChico(SKCanvas g, bool verde, bool on, float s, string fam)
        {
            SKColor c = verde ? C(70, 200, 105) : C(228, 72, 72), claro = verde ? C(130, 245, 165) : C(255, 130, 130), oscuro = verde ? C(30, 120, 60) : C(130, 30, 30);
            if (on) { using (SKPaint p = Tra(C(255, 255, 255, 190), 4)) g.DrawCircle(42, 42, 39, p); using (SKPaint p = Rel(C(c.Red, c.Green, c.Blue, 90))) g.DrawCircle(42, 42, 41, p); }
            using (SKShader sh = SKShader.CreateRadialGradient(new SKPoint(33, 30), 46, new[] { on ? C(255, 255, 255) : claro, c }, null, SKShaderTileMode.Clamp))
            using (SKPaint p = new SKPaint { IsAntialias = true, Shader = sh }) g.DrawCircle(42, 42, on ? 33 : 35, p);
            using (SKPaint p = Tra(oscuro, 3.4f)) g.DrawCircle(42, 42, on ? 33 : 35, p);
            if (!on) using (SKPaint p = Rel(C(255, 255, 255, 110))) g.DrawOval(new SKRect(28, 18, 50, 28), p);
            using (Rocola.Nativo.Letra f = Fu(fam, 15, s)) Escribe(g, verde ? "escribe" : "borra", f, C(255, 255, 255), 0, 82, 84, 24, Alinea.Centro);
        }

        // la ayuda: la estrella (SIN CARA) y su globo con la pregunta y las tres opciones de la rocola
        private static void PintaEstrella(SKCanvas g, float s, string fam)
        {
            Caja(g, 1, 22, 258, 187, 18, C(24, 42, 74, 250), C(142, 215, 255, 220), 2.4f);
            using (SKPath estrella = new SKPath())
            {
                for (int i = 0; i < 10; i++)
                {
                    double ang = -Math.PI / 2 + i * Math.PI / 5; float rr = (i % 2 == 0) ? 17f : 7.5f;
                    float px = 234f + rr * (float)Math.Cos(ang), py = 21f + rr * (float)Math.Sin(ang);
                    if (i == 0) estrella.MoveTo(px, py); else estrella.LineTo(px, py);
                }
                estrella.Close();
                using (SKShader sh = SKShader.CreateRadialGradient(new SKPoint(230, 16), 26, new[] { C(255, 244, 170), C(240, 184, 40) }, null, SKShaderTileMode.Clamp))
                using (SKPaint p = new SKPaint { IsAntialias = true, Shader = sh }) g.DrawPath(estrella, p);
                using (SKPaint p = Tra(C(160, 105, 20), 2.4f)) g.DrawPath(estrella, p);
            }
            using (Rocola.Nativo.Letra f = Fu(fam, 11.5f, s)) Escribe(g, MenuRojo ? "APRETASTE EL BOTÓN ROJO" : "¡HOLA! TE ACOMPAÑO PASO A PASO", f, C(150, 215, 255), 14, 30, 190, 18, Alinea.Cerca);
            using (Rocola.Nativo.Letra f = Fu(fam, 20, s)) Escribe(g, "¿Qué quieres hacer?", f, C(246, 248, 255), 14, 50, 232, 32, Alinea.Cerca);
            string[] nombres = { MenuRojo ? "Buscar una canción por su nombre" : "Poner una canción", MenuRojo ? "Ir a una letra" : "Buscar una canción por su nombre", "Aprender a moverme" };
            using (Rocola.Nativo.Letra f = Fu(fam, 12, s))
                for (int i = 0; i < 3; i++)
                {
                    float y = 88 + 40 * i;
                    Caja(g, 12, y, 236, 34, 9, C(28, 42, 68, 150), C(90, 113, 150, 190), 1.2f);
                    Escribe(g, nombres[i], f, C(246, 248, 255), 18, y, 226, 34, Alinea.Cerca);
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
            RocolaOsFv3GuiaRecoge(t);       // los dibujos que el hilo de fondo ya acabo
            RocolaOsFv3GuiaPideHorneo(t);   // y, si falta, que se hornee (al entrar la atraccion: hay 12 s hasta que salga la primera vez)
            if (t.Has) return;
            if (t.Fin > 0 && t.Fin + RocolaOsGuia.RepiteMs > rocolaOsGuiaProxima) rocolaOsGuiaProxima = t.Fin + RocolaOsGuia.RepiteMs;
            if (ahora < rocolaOsGuiaProxima || RocolaOsFiestaLibreVa) return;   // (la 59: en la fiesta libre la guia no sale, habla de echar moneda)
            if (searchOpen || configMode || ajustesAbiertos || AsistenteVisible || videoOn || !AvisoClaro()) return;
            if (t.Bmp == null || t.Creditos != RocolaOsFv3GuiaClave() || t.S != RocolaOsFv3GuiaEscala() || rocolaOsGuiaFamilia != RocolaOsFv3GuiaFamilia() || t.Subida != t.Ver) return;   // aun no estan los dibujos (horneados y subidos a la tarjeta): se espera
            if (HayTopNoche())   // (la lista de «lo mas pedido» ocupa la pantalla 15 s de cada 45: la animacion no sale en sus ultimos 9 s de escaparate ni mientras sale; si la lista le cae encima, se para y sigue)
            {
                double ciclo = VitrinaMs + TopMs, tt = (ahora - atrDesde) % ciclo;
                if (tt < 1500 || tt > VitrinaMs - 9000) return;
            }
            try { RocolaOsFv3GuiaPosiciona(t); t.Desde = ahora; t.Salida = -1; t.Fin = 0; t.Cuadros = 0; t.U = 0; t.Ultimo = 0; t.Rebobinada = false; t.Salidas++; t.Has = true; }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsFv3.F6, "sacar la guia", ex); rocolaOsGuiaProxima = ahora + RocolaOsGuia.RepiteMs; }
        }

        // cada cuadro (GpuPanel): ¿sigue la animacion? Con un boton (la atraccion se va), el buscador, la estrella, Ctrl+F3 o un video, no.
        internal bool RocolaOsFv3GuiaSigue()
        {
            return attractOn && !searchOpen && !configMode && !ajustesAbiertos && !AsistenteVisible && !videoOn;
        }

        // cuanto tapa la lista de «lo mas pedido» (0 = nada, 1 = toda la pantalla): mientras tapa, la guia se va y su reloj se para
        internal float RocolaOsFv3GuiaCubierta()
        {
            return MezclaTop(GpuPanel.AhoraMs() - atrDesde, HayTopNoche());
        }

        private static string rocolaOsGuiaFamilia, rocolaOsGuiaFamResuelta;
        private static string RocolaOsFv3GuiaFamilia() { if (rocolaOsGuiaFamResuelta == null) rocolaOsGuiaFamResuelta = Letras.Resuelve("Trebuchet MS"); return rocolaOsGuiaFamResuelta; }
        private float RocolaOsFv3GuiaEscala() { return RocolaOsFv3GuiaEscalaPara(ClientSize.Width, ClientSize.Height); }
        internal static float RocolaOsFv3GuiaEscalaPara(int W, int H)
        {
            // a 1280 de ancho o mas, a su tamano (1,0); con menos (1024x768) se achica solo lo que haga falta para caber con 30 px de aire a cada lado (la letra mas grande que se pueda)
            float s = Math.Min(1f, (W - 60f) / RocolaOsGuia.PW);
            // (la 59, bug pantalla-2) y que quepa DEBAJO del aviso del escaparate (el renglon que se turna va al pie de la columna): a 1024x768 la tarjeta
            // tapaba la mitad de ese renglon; a 1280x1024 y a 1920x1080 sobra sitio y la escala sigue en 1,0
            float libre = H - 14f - (ColumnaEscaparate(W, H).Bottom + 4f);
            if (libre > 0f) s = Math.Min(s, libre / RocolaOsGuia.PH);
            return Math.Max(.6f, s);
        }
        private int RocolaOsFv3GuiaClave() { return CreditsPerCoin + (RocolaOsRojoSolo.Va ? 1000 : 0); }   // con que estan horneados
        // hornea los dibujos en un hilo de fondo (nice 19): al entrar la atraccion, o si cambio la escala (otra resolucion) o la letra
        private void RocolaOsFv3GuiaPideHorneo(RocolaOsGuiaTarjeta t)
        {
            float s = RocolaOsFv3GuiaEscala(); string fam = RocolaOsFv3GuiaFamilia();
            if (t.Horneando || t.Has || t.Nuevo != null) return;
            if (Environment.TickCount64 < t.FalloHasta) return;   // (si el horneo fallo, no se reintenta cada segundo: espera 60 s)
            int cr = CreditsPerCoin, clave = RocolaOsFv3GuiaClave();
            if (t.Bmp != null && t.S == s && t.Creditos == clave && rocolaOsGuiaFamilia == fam) return;
            t.Horneando = true; RocolaOsGuia.Creditos = cr; RocolaOsGuia.MenuRojo = RocolaOsRojoSolo.Va;
            RocolaOs.Hilo("guia-hornea", () =>
            {
                try
                {
                    System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
                    SKBitmap[] r = RocolaOsGuia.Hornea(s, fam);
                    t.NuevoMs = sw.ElapsedMilliseconds; t.NuevoC = clave; t.NuevoS = s; t.NuevoFam = fam; t.Nuevo = r;
                }
                catch (Exception ex) { t.FalloHasta = Environment.TickCount64 + 60000; RocolaOs.Falla(RocolaOsFv3.F6, "hornear la guia", ex); }
                finally { t.Horneando = false; }
            });
        }
        // en el hilo de la pantalla: los dibujos horneados pasan a ser los de la guia (los de antes se sueltan)
        private void RocolaOsFv3GuiaRecoge(RocolaOsGuiaTarjeta t)
        {
            SKBitmap[] nuevo = t.Nuevo;
            if (nuevo == null || t.Has) return;
            t.Nuevo = null;
            SKBitmap[] viejo = t.Bmp;
            t.Bmp = nuevo; t.Creditos = t.NuevoC; t.S = t.NuevoS; t.Ver++; rocolaOsGuiaFamilia = t.NuevoFam; t.Horneadas++;
            if (viejo != null) foreach (SKBitmap b in viejo) if (b != null) b.Dispose();
            long bytes = 0; foreach (SKBitmap b in nuevo) if (b != null) bytes += b.ByteCount;
            RocolaOs.Apunta(RocolaOsFv3.F6, "los dibujos de la animacion horneados en " + t.NuevoMs + " ms, en un hilo de fondo (" + RocolaOsGuia.N + " dibujos, " + (bytes / 1048576.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " MB, escala " + t.S.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + ", " + (RocolaOsGuia.TotalMs / 1000.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " s de animacion)");
        }
        private void RocolaOsFv3GuiaPosiciona(RocolaOsGuiaTarjeta t)
        {
            int W = ClientSize.Width, H = ClientSize.Height; float s = t.S;
            t.W = W; t.H = H;
            float pw = RocolaOsGuia.PW * s;
            t.Px = (W - pw) / 2f; t.Py = RocolaOsFv3GuiaArriba(W, H, s);
        }
        // donde empieza la tarjeta (su borde de arriba): centrada en el 84 % del alto sin salirse por abajo, y (la 59, bug pantalla-2) nunca encima
        // del aviso del escaparate si cabe debajo (a 1280x1024 y a 1920x1080 ya quedaba debajo: no cambia)
        internal static float RocolaOsFv3GuiaArriba(int W, int H, float s)
        {
            float ph = RocolaOsGuia.PH * s, y = Math.Min(H * .84f - ph / 2f, H - 14f - ph);
            return Math.Max(y, Math.Min(ColumnaEscaparate(W, H).Bottom + 4f, H - 14f - ph));
        }
    }

    // la tarjeta grafica: sube, coloca y suelta los dibujos de la animacion (F6; las llaman FV1: RocolaOsFvPrepara, RocolaOsFvPinta y RocolaOsFvSuelta)
    internal sealed partial class GpuPanel
    {
        private readonly IntPtr[] fv3Tex = new IntPtr[RocolaOsGuia.N]; private int fv3Ver = -1;
        private readonly int[] fv3Bw = new int[RocolaOsGuia.N], fv3Bh = new int[RocolaOsGuia.N]; private readonly float[] fv3U = new float[RocolaOsGuia.N], fv3V = new float[RocolaOsGuia.N];
        private readonly Tarjeta.Vtx[] fv3Quad = new Tarjeta.Vtx[6];
        private readonly RocolaOsGuiaItem[] fv3Items = new RocolaOsGuiaItem[48];

        // la subida a la tarjeta es POCO A POCO (un 1,3 MB por cuadro como mucho) apenas estan horneados los dibujos, ANTES de que salga la guia: subir los 62 de golpe (7 MB) era un tiron de 30 a 90 ms
        // cuando la guia salia. Cuando estan todos arriba, t.Subida vale su version y la guia puede salir.
        private int fv3Sig, fv3VerPar = -1;
        private void RocolaOsFv3Prepara()
        {
            RocolaOsGuiaTarjeta t = RocolaOsFv3.Guia;
            if (t.Bmp == null || (t.Ver == fv3Ver && fv3Tex[0] != IntPtr.Zero)) return;
            if (fv3VerPar != t.Ver) { fv3VerPar = t.Ver; fv3Sig = 0; }
            long presupuesto = 1300000;
            while (fv3Sig < RocolaOsGuia.N && presupuesto > 0)
            {
                int i = fv3Sig++;
                if (t.Bmp[i] == null) continue;
                fv3Tex[i] = Upload(fv3Tex[i], ref fv3Bw[i], ref fv3Bh[i], t.Bmp[i], out fv3U[i], out fv3V[i]);
                presupuesto -= t.Bmp[i].ByteCount;
            }
            if (fv3Sig >= RocolaOsGuia.N) { fv3Ver = t.Ver; t.Subida = t.Ver; }
        }

        private void RocolaOsFv3Pinta()
        {
            RocolaOsGuiaTarjeta t = RocolaOsFv3.Guia;
            if (!t.Has || fv3Tex[0] == IntPtr.Zero || t.Bmp == null || t.Subida != t.Ver) return;
            Form1 f = RocolaOs.LaRocola; if (f == null) return;
            double ahora = AhoraMs(), u;
            bool peli = RocolaOsGuia.Peli != null && RocolaOsGuia.Peli.Length > 0;
            float cub = 0f;
            if (peli) u = RocolaOsGuia.PeliDesde + t.Cuadros * RocolaOsGuia.PeliPaso;   // (el video) 20 cuadros por segundo exactos (50 ms; con ROCOLA_GUIA_PELI_PASO otro paso, para una hoja de contactos)
            else
            {
                // el reloj de la guia: avanza solo mientras se ve. Con la lista de «lo mas pedido» encima se para y, ya del todo tapada, vuelve al principio del paso en que iba
                cub = f.RocolaOsFv3GuiaCubierta();
                if (t.Ultimo <= 0) t.Ultimo = ahora;
                double dt = Math.Min(100.0, Math.Max(0.0, ahora - t.Ultimo)); t.Ultimo = ahora;
                if (cub <= .001f) { t.U += dt; t.Rebobinada = false; }
                else if (cub >= .98f && !t.Rebobinada) { t.U = RocolaOsGuia.InicioDelPaso(t.U); t.Rebobinada = true; }
                u = t.U;
            }
            bool sigue = f.RocolaOsFv3GuiaSigue() && u < RocolaOsGuia.TotalMs;
            if (!sigue && t.Salida < 0) t.Salida = peli ? u : ahora;
            float env = Math.Min(1f, (float)(u / RocolaOsGuia.EntraMs));
            if (t.Salida >= 0) env = Math.Min(env, 1f - (float)(((peli ? u : ahora) - t.Salida) / RocolaOsGuia.SaleMs));
            if (t.Salida >= 0 && env <= 0f) { t.Has = false; t.Fin = ahora; return; }
            env = env * env * (3f - 2f * env);
            env *= (1f - cub);
            t.Env = env;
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
            fv3Ver = -1; fv3VerPar = -1; fv3Sig = 0; RocolaOsFv3.Guia.Subida = -1;
        }
    }
}
