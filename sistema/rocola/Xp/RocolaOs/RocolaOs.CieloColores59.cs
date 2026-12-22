// LA 59, «Cielo, luna y vidrio» (aprobada el 22-12-2026): LOS COLORES DE CADA HORA DE LA MAQUETA, EL AIRE DE AFUERA Y EL RESPLANDOR ANCHO DEL SOL Y LA LUNA.
// Claves (funcion cielo, encendidas de fabrica): cielo_colores, astro_luz, sol_nuevo, luna_nueva. Con las cuatro en 0 el cielo sale igual que antes.
// Nada de esto es un dibujo aparte: todo va en el color de los vertices de la malla del cielo (RocolaOsCieloDia.Arma), que ya se pinta. El sol y la luna
// nuevos estan en RocolaOs.CieloSol.cs, CieloLuna.cs y CieloLunaReal.cs.
using System;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal sealed partial class GpuPanel
    {
        // g2190: la estrella (cuando no esta ayudando) tampoco pasa por encima de los textos de la atraccion
        private static float RocolaOsEstrellaEnTexto(float x, float y, float radio, float presencia)
        { return !RocolaOs.Activo || presencia > 0f ? 1f : RocolaOsCielo59.FueraDeTexto(x, y, radio); }
    }

    internal static class RocolaOsCielo59
    {
        // ---------- las paletas: fraccion del alto con el horizonte en 0,868 (las paradas de la maqueta van de 0 = arriba a 1 = horizonte) ----------
        private static readonly float[] DiaY = { 0f, .40f, .78f, 1f };
        private static readonly uint[] DiaC = { 0x082b74, 0x12489a, 0x2a70b8, 0x5a9bcf };
        private static readonly float[] TardeY = { 0f, .42f, .72f, .90f, 1f };
        private static readonly uint[] TardeC = { 0x14184e, 0x3b2769, 0x83396c, 0xcf6048, 0xffab58 };
        private static readonly float[] NocheY = { 0f, .45f, .80f, 1f };
        private static readonly uint[] NocheC = { 0x050a26, 0x0b1a46, 0x18326a, 0x294b84 };
        private static readonly float[] LluviaY = { 0f, .45f, .80f, 1f };
        private static readonly uint[] LluviaC = { 0x070b1c, 0x121a33, 0x232f4c, 0x36455f };
        private const uint DiaAb = 0x0b1f4c, TardeAb = 0x22133c, NocheAb = 0x0a1330, LluviaAb = 0x0c1222;
        // las 8 fases: las paradas comunes (en fraccion del horizonte) y la raya; las dos ultimas son el suelo
        private static readonly float[] Comunes = { 0f, .42f, .72f, .80f, .90f, 1f };
        internal static readonly float[] Y;
        internal static readonly uint[][] C = new uint[RocolaOsCieloDia.Fases][];

        static RocolaOsCielo59()
        {
            float H = RocolaOsCieloDia.HorizonteMaqueta;
            Y = new float[Comunes.Length + 2];
            for (int i = 0; i < Comunes.Length; i++) Y[i] = Comunes[i] * H;
            Y[Comunes.Length] = RocolaOsCieloDia.SueloDesde; Y[Comunes.Length + 1] = 1f;
            // alba y amanecer: el atardecer con menos naranja; dorada: entre dia y atardecer; anochecer: entre atardecer y noche
            uint[] dia = Muestra(DiaY, DiaC, DiaAb), tarde = Muestra(TardeY, TardeC, TardeAb), noche = Muestra(NocheY, NocheC, NocheAb);
            uint[] amanecer = Mezcla(tarde, dia, .30f);
            C[RocolaOsCieloDia.Noche] = noche;
            C[RocolaOsCieloDia.Alba] = Mezcla(noche, amanecer, .50f);
            C[RocolaOsCieloDia.Amanecer] = amanecer;
            C[RocolaOsCieloDia.Manana] = dia;
            C[RocolaOsCieloDia.Mediodia] = dia;
            C[RocolaOsCieloDia.Dorada] = Mezcla(dia, tarde, .45f);
            C[RocolaOsCieloDia.Atardecer] = tarde;
            C[RocolaOsCieloDia.Anochecer] = Mezcla(tarde, noche, .50f);
            lluvia = Muestra(LluviaY, LluviaC, LluviaAb);
        }
        private static readonly uint[] lluvia;
        private static uint[] Muestra(float[] y, uint[] c, uint ab)
        {
            uint[] r = new uint[Comunes.Length + 2];
            for (int i = 0; i < Comunes.Length; i++)
            {
                float t; int k = 0; while (k + 2 < y.Length && Comunes[i] > y[k + 1]) k++;
                t = Math.Max(0f, Math.Min(1f, (Comunes[i] - y[k]) / (y[k + 1] - y[k])));
                r[i] = Lerp(c[k], c[k + 1], t);
            }
            r[Comunes.Length] = ab; r[Comunes.Length + 1] = ab;
            return r;
        }
        private static uint[] Mezcla(uint[] a, uint[] b, float t) { uint[] r = new uint[a.Length]; for (int i = 0; i < a.Length; i++) r[i] = Lerp(a[i], b[i], t); return r; }
        private static uint Lerp(uint a, uint b, float t)
        {
            float r = ((a >> 16) & 255) + ((float)((b >> 16) & 255) - ((a >> 16) & 255)) * t, g = ((a >> 8) & 255) + ((float)((b >> 8) & 255) - ((a >> 8) & 255)) * t,
                  bl = (a & 255) + ((float)(b & 255) - (a & 255)) * t;
            return ((uint)(r + .5f) << 16) | ((uint)(g + .5f) << 8) | (uint)(bl + .5f);
        }
        private static void Color(uint[] pc, float yf, float H, out float r, out float g, out float b)
        {
            int i = 0;
            while (i + 2 < Y.Length && yf > RocolaOsCieloDia.Corre(Y[i + 1], H)) i++;
            float y0 = RocolaOsCieloDia.Corre(Y[i], H), y1 = RocolaOsCieloDia.Corre(Y[i + 1], H);
            float t = y1 > y0 ? Math.Max(0f, Math.Min(1f, (yf - y0) / (y1 - y0))) : 0f;
            uint a = pc[i], c = pc[i + 1];
            r = ((a >> 16) & 255) + ((((c >> 16) & 255) - (float)((a >> 16) & 255)) * t);
            g = ((a >> 8) & 255) + ((((c >> 8) & 255) - (float)((a >> 8) & 255)) * t);
            b = (a & 255) + (((c & 255) - (float)(a & 255)) * t);
        }
        // el color de la fase p a la altura yf (fraccion del alto) con el horizonte H
        internal static void ColorFase(int p, float yf, float H, out float r, out float g, out float b) { Color(C[p], yf, H, out r, out g, out b); }

        // ---------- lo de este cuadro (lo pone el pintor de abajo en g120, en la pantalla) ----------
        internal static bool Colores;                 // las paletas nuevas
        internal static bool Aire;                    // clima_real con las paletas: Espesor y Bruma van en el color (el tinte gris de CL1 no se aplica)
        internal static float Espesor, Total, Bruma;
        internal static float TapaAstro = 1f;         // cuanto se ve el DISCO del sol y de la luna a traves de la nube (1 = del todo; 0 con el cielo cerrado)
        internal static float Despejado = 1f;         // cuanto se ven las estrellas y la nebulosa: con lo tapado y la bruma, en toda la altura
        internal static float Texto;                  // portadas, buscador, disco o alguien eligiendo (0 a 1): regla de 0,17 tambien para el resplandor
        internal static float Escaparate;             // la columna de textos del escaparate (0 a 1): la misma regla
        private static float colX0, colY0, colX1, colY1;
        internal static float Letra;                  // el reposo con musica (la letra en el cielo): 0 a 1
        internal static uint XpArriba, XpMedio, XpAbajo;   // el cielo de XP sin tinte de genero ni de hora (de ahi sale como tinir la noche)

        // LOS CAMBIOS DE ESCENA NO SALTAN: lo que es si o no (portadas a la vista, textos, escaparate, luna a la vista, luna crecida) va de 0 a 1 en 0,4 s
        private static float sPortadas, sTexto, sAtr, sLuna;
        internal static float Crecido = 1f;           // cuanto crece la luna (lo lee RocolaOsCieloLuna)
        private static bool fresco = true;
        internal static void Reinicia() { fresco = true; sPortadas = sTexto = sAtr = sLuna = 0f; Crecido = 1f; }   // (las pruebas)
        private static void Hacia(ref float v, bool si, float paso) { float o = si ? 1f : 0f; v = v < o ? Math.Min(o, v + paso) : Math.Max(o, v - paso); }

        // los resplandores (se suman al cielo): centro, radios en x y en y, color y fuerza. Crema: detras de la letra se vuelve azul-blanco
        internal struct Luz59 { internal float X, Y, Rx, Ry, R, G, B, A; internal bool Crema; }
        internal static readonly Luz59[] Luces = new Luz59[5];
        internal static int NLuces;
        internal static float LunaX, LunaY; internal static float HayLuna;   // (las estrellas cerca de la luna se apagan un poco: 0 a 1)
        private static void Pon(float x, float y, float rx, float ry, uint rgb, float a, bool crema = false)
        {
            if (!(a > .01f) || NLuces >= Luces.Length) return;
            ref Luz59 l = ref Luces[NLuces++];
            l.X = x; l.Y = y; l.Rx = rx; l.Ry = ry; l.R = (rgb >> 16) & 255; l.G = (rgb >> 8) & 255; l.B = rgb & 255; l.A = a; l.Crema = crema;
        }
        // la forma del brillo de la maqueta (0: 1; 0,3: 0,46; 0,62: 0,13; 1: 0)
        private static float Forma(float d)
        {
            if (d >= 1f) return 0f;
            if (d < .3f) return 1f + (.46f - 1f) * (d / .3f);
            if (d < .62f) return .46f + (.13f - .46f) * ((d - .3f) / .32f);
            return .13f * (1f - (d - .62f) / .38f);
        }
        internal static void Resplandor(float x, float y, float enTexto, ref float r, ref float g, ref float b)
        {
            for (int i = 0; i < NLuces; i++)
            {
                ref Luz59 l = ref Luces[i];
                float dx = (x - l.X) / l.Rx, dy = (y - l.Y) / l.Ry, d2 = dx * dx + dy * dy;
                if (d2 >= 1f) continue;
                float k = l.A * Forma(MathF.Sqrt(d2));
                if (l.Crema) { r += (l.R + (190f - l.R) * enTexto) * k; g += (l.G + (225f - l.G) * enTexto) * k; b += (l.B + (255f - l.B) * enTexto) * k; }
                else { r += l.R * k; g += l.G * k; b += l.B * k; }
            }
        }

        // EL AIRE DE AFUERA (sin escalones): con la nube gruesa el cielo se apaga y se agrisa hasta el de lluvia de la maqueta; con bruma el horizonte se
        // aclara y el atardecer es mas naranja. naranja: el peso de las fases de sol bajo.
        internal static void Clima(float yf, float H, float noche, float naranja, ref float r, ref float g, ref float b)
        {
            if (!Aire || yf > H) return;
            float k = Espesor * (.3f + .7f * Total);
            float wr = RocolaOsCieloAstros.Paso(k, .35, .85);
            float t = Math.Min(.75f, k * .8f) * (1f - wr), osc = 1f - .2f * k * (1f - wr);
            float l = .2126f * r + .7152f * g + .0722f * b;
            r = (r + (l * .96f - r) * t) * osc; g = (g + (l - g) * t) * osc; b = (b + (l * 1.06f - b) * t) * osc;
            if (wr > 0f)
            {
                float lr, lg, lb; Color(lluvia, yf, H, out lr, out lg, out lb);
                float c = 1f + .25f * (1f - noche);
                r += (lr * c - r) * wr; g += (lg * c - g) * wr; b += (lb * c - b) * wr;
            }
            // CIELO CERRADO con nube no tan gruesa: el azul de entre las nubes y el de abajo tambien se vuelve gris nube (gratis: es el color del cielo)
            float cub = RocolaOsCieloAstros.Paso(Total, .66, .96) * .7f * (1f - wr);
            if (cub > 0f)
            {
                float lc = .2126f * r + .7152f * g + .0722f * b, sube = 14f * (1f - noche);
                r += (lc * .92f + sube - r) * cub; g += (lc * 1.0f + sube - g) * cub; b += (lc * 1.14f + sube - b) * cub;
            }
            if (Bruma > 0f)
            {
                float yh = yf / H, kb = Bruma * .55f * RocolaOsCieloAstros.Paso(yh, .45, 1.0), m = 1f - .65f * noche;
                r += (170f * m - r) * kb; g += (185f * m - g) * kb; b += (205f * m - b) * kb;
                float on = Bruma * .40f * naranja * RocolaOsCieloAstros.Paso(yh, .6, 1.0);
                r += (240f - r) * on; g += (135f - g) * on; b += (75f - b) * on;
            }
        }

        // LA REGLA DE LA LETRA Y LOS TEXTOS: nunca mas de 0,17 de luminancia detras de ellos. El cielo se oscurece con el color del vertice y el
        // resplandor se suma solo hasta donde cabe (nunca deja el cielo mas oscuro ni mas gris que sin el).
        private static float Cuanto(float x, float y, float ancho, float alto, float H, bool resplandor)
        {
            float k = 0f;
            if (Texto > 0f && y <= RocolaOsCieloDia.Corre(RocolaOsCieloDia.Regla3Hasta, H) * alto) k = Texto;
            if (Letra > 0f)
            {
                float l = Letra * (1f - RocolaOsCieloAstros.Paso(y, H * alto * .72, H * alto * .88));   // (junto al horizonte no: ahi no hay letra y va el atardecer)
                // (el resplandor se limita de lado a lado: si no, el halo del sol sale partido)
                if (!resplandor) l *= RocolaOsCieloAstros.Paso(x, ancho * .04, ancho * .14) * (1f - RocolaOsCieloAstros.Paso(x, ancho * .86, ancho * .96));
                k = Math.Max(k, l);
            }
            if (Escaparate > 0f)   // la columna de "EN ESTA ROCOLA" y su renglon de abajo, con una celda de la malla de sobra
            {
                float mx = ancho * .05f, my = alto * .07f;
                float e = RocolaOsCieloAstros.Paso(x, colX0 - 2f * mx, colX0 - mx) * (1f - RocolaOsCieloAstros.Paso(x, colX1 + mx, colX1 + 2f * mx))
                        * RocolaOsCieloAstros.Paso(y, colY0 - 2f * my, colY0 - my) * (1f - RocolaOsCieloAstros.Paso(y, colY1 + my, colY1 + 2f * my));
                k = Math.Max(k, Escaparate * e);
            }
            return k;
        }
        private static double LumDe(float r, float g, float b) { return RocolaOsCieloDia.Luminancia(Math.Min(r, 255f), Math.Min(g, 255f), Math.Min(b, 255f)); }
        // el color de un cruce de la malla: el cielo (r, g, b) y encima el resplandor
        internal static void ConLuz(float x, float y, float ancho, float alto, float H, ref float r, ref float g, ref float b)
        {
            // las nubes lejanas de un cielo cerrado: manchas anchas y suaves en el propio cielo, hasta el horizonte
            if (Aire && Total > .66f)
            {
                double u = x * 1024.0 / Math.Max(1f, ancho), v = y * 768.0 / Math.Max(1f, alto);
                float o = (float)(Math.Sin(u / 71.0 + 1.7 * Math.Sin(v / 53.0)) * Math.Sin(v / 47.0 + u / 233.0) + .6 * Math.Sin(u / 131.0 - v / 89.0 + 2.0));
                float m = 1f + .11f * RocolaOsCieloAstros.Paso(Total, .66, .96) * o;
                r *= m; g *= m; b *= m;
            }
            float k = Cuanto(x, y, ancho, alto, H, false), kl = Math.Max(k, Cuanto(x, y, ancho, alto, H, true));
            if (k > 0f)
            {
                double lum = LumDe(r, g, b);
                if (lum > RocolaOsCieloDia.Regla3Luz)
                {
                    float f = (float)Math.Pow(RocolaOsCieloDia.Regla3Luz / lum, 1.0 / 2.0);
                    float m = 1f + (f - 1f) * k;
                    r = Math.Min(r, 255f) * m; g = Math.Min(g, 255f) * m; b = Math.Min(b, 255f) * m;
                }
            }
            float dr = 0f, dg = 0f, db = 0f;
            Resplandor(x, y, kl, ref dr, ref dg, ref db);
            if (dr <= 0f && dg <= 0f && db <= 0f) return;
            if (kl > 0f && LumDe(r + dr, g + dg, b + db) > RocolaOsCieloDia.Regla3Luz)
            {
                float s0 = 0f, s1 = 1f;
                for (int i = 0; i < 7; i++) { float s = (s0 + s1) * .5f; if (LumDe(r + dr * s, g + dg * s, b + db * s) > RocolaOsCieloDia.Regla3Luz) s1 = s; else s0 = s; }
                float m = 1f - kl * (1f - s0);
                dr *= m; dg *= m; db *= m;
            }
            r += dr; g += dg; b += db;
        }

        // ---------- la cuenta de cada cuadro ----------
        internal static void Apaga() { Reinicia(); Colores = false; Aire = false; NLuces = 0; HayLuna = 0f; Bruma = 0f; TapaAstro = 1f; Despejado = 1f; Texto = 0f; Escaparate = 0f; Letra = 0f; Crecido = 1f; }
        private static int firmaAntes;
        // seVe: la luna se pinta (no esta apagada en Ctrl+F3 ni es luna nueva)
        internal static void Calcula(RocolaOsCieloFoto f, RocolaOsCieloEscena e, bool seVe = true, float letraALaVista = -1f)
        {
            NLuces = 0;
            float paso = fresco ? 1f : (float)(e.Dt / 0.4); fresco = false;
            bool portadas = RocolaOsCieloAstros.ConPortadas(e);
            Hacia(ref sPortadas, portadas, paso);
            Hacia(ref sTexto, portadas || e.Eligiendo || e.Modo == 2 || e.Modo == 3, paso);
            Hacia(ref sAtr, e.Modo == 4, paso);
            Hacia(ref Crecido, !(portadas || e.Eligiendo || e.Modo == 2 || e.Modo == 3), paso);
            Texto = sTexto; Escaparate = sAtr;
            if (Escaparate > 0f)
            {
                System.Drawing.RectangleF c = Form1.ColumnaEscaparate((int)e.Ancho, (int)e.Alto);
                colX0 = c.X; colY0 = c.Y; colX1 = c.Right; colY1 = c.Bottom;
            }
            float noche = RocolaOsCielo.NocheCuadro;
            Colores = f.Colores && f.DN1;
            Aire = Colores && f.ClimaReal;
            bool listo = RocolaOsCieloReal.Listo;
            RocolaOsCieloMuestra m = f.Real ?? RocolaOsCieloMuestra.SinSaber;
            bool real = f.ClimaReal;
            Total = real ? (listo ? RocolaOsCieloReal.Total : m.Total) : 0f;
            Espesor = real ? (listo ? RocolaOsCieloReal.Espesor : m.Espesor) : 0f;
            Bruma = real ? (listo ? RocolaOsCieloReal.Bruma : m.Bruma) : 0f;
            // el resplandor baja hasta 0,15 (se sigue sabiendo donde esta el astro); su disco se apaga del todo con el cielo cerrado, y se vela con bruma
            float opaco = 1f - .85f * Math.Max(0f, Math.Min(1f, Total * Espesor));
            float cerrado = RocolaOsCieloAstros.Paso(Total, .7, .97) * RocolaOsCieloAstros.Paso(Espesor, .12, .42);
            TapaAstro = opaco * (1f - cerrado) * (1f - .45f * Bruma);
            Despejado = DespejadoDe(Total, Espesor, Bruma);
            // detras de la letra: la que de verdad esta a la vista (sin letra, en el reposo el resplandor va entero)
            Letra = Math.Max(0f, Math.Min(1f, letraALaVista < 0f ? e.Reposo : Math.Min(e.Reposo, letraALaVista)));
            float ex = e.Ancho / 1280f, ey = e.Alto / 1024f, hz = e.Horizonte;
            // (la calma: 35 % mientras alguien elige)
            float velo = opaco * (1f - .35f * Bruma) * RocolaOsCielo.CalmaDe(e.Calma), ancho = 1f + .6f * Bruma;
            // el sol: alto, luz blanca y ancha; bajo, el horizonte dorado. Se ve desde que asoma el resplandor (6 grados bajo la raya)
            if (f.AstroLuz && f.DN2 && f.SolAlt > -6.0)
            {
                float x, y; RocolaOsCieloAstros.Proyecta(RocolaOsCieloAstros.Este(f.SolAlt, f.SolAz), Math.Max(f.SolAlt, -1.0), e.Ancho, hz, out x, out y);
                float k = RocolaOsCieloAstros.Paso(f.SolAlt, -6.0, -0.5) * velo * (1f - .78f * sPortadas);
                float alto = RocolaOsCieloAstros.Paso(f.SolAlt, 2.0, 16.0), bajo = 1f - alto;
                Pon(x, y, 620f * ex * ancho, 560f * ey * ancho, 0xbee1ff, .42f * k * alto);
                Pon(x, y, 270f * ex * ancho, 270f * ey * ancho, 0xfff0cd, .55f * k * alto, true);
                Pon(x, y + 20f * ey, 980f * ex * ancho, 330f * ey * ancho, 0xff783c, .62f * k * bajo);
                Pon(x, y, 420f * ex * ancho, 300f * ey * ancho, 0xffaa50, .60f * k * bajo);
            }
            // la luna: su resplandor ancho y uno chico, segun lo iluminado; de dia no. Al dejar de verse se apaga donde estaba
            float lx = 0f, ly = 0f, lr;
            bool hay = f.Cielo && seVe && RocolaOsCieloLuna.LunaDeAhora(e, out lx, out ly, out lr);
            if (hay) { LunaX = lx; LunaY = ly; }
            Hacia(ref sLuna, hay, paso);
            HayLuna = sLuna;
            if (sLuna > 0f && f.Cielo && f.AstroLuz)
            {
                float k = sLuna * noche * velo * (float)Math.Max(0.0, Math.Min(1.0, 0.25 + f.LunaLuz));
                if (f.DN3B) k *= RocolaOsCieloAstros.Paso(f.LunaAlt, -2.0, 4.0);
                // la luna dorada y la de sangre: su color; en el eclipse, mas tenue
                float oro = f.DN3B && f.Esp != null ? f.Esp.Oro : 0f, rojo = RocolaOsCieloLuna.RojoDeSangre;
                if (f.Esp != null) k *= 1f - .6f * f.Esp.Cubierta;
                uint ancha = Lerp(Lerp(0x5f87eb, 0xFFB05A, oro), 0xFF4024, rojo), chica = Lerp(Lerp(0xa5beff, 0xFFB05A, oro), 0xFF4024, rojo);
                Pon(LunaX, LunaY, 430f * ex * ancho, 400f * ey * ancho, ancha, .42f * k);
                Pon(LunaX, LunaY, 190f * ex * ancho, 190f * ey * ancho, chica, .45f * k);
            }
        }
        // el resumen para repintar la imagen del cielo: en pasos (4 px, 1/24 de fuerza), o sea cada varios minutos
        internal static int Firma()
        {
            unchecked
            {
                int h = (Colores ? 3 : 1) + (Aire ? 8 : 0) + (int)(Texto * 16f) * 64 + (int)(Escaparate * 16f) * 2048;
                h = h * 31 + (int)(Letra * 8f);
                h = h * 31 + (int)(Total * 24f) * 1009 + (int)(Espesor * 24f) * 37 + (int)(Bruma * 24f);
                for (int i = 0; i < NLuces; i++)
                    h = h * 31 + (int)(Luces[i].X / 8f) * 100003 + (int)(Luces[i].Y / 8f) * 1009 + (int)(Luces[i].A * 48f) + (int)(Luces[i].Rx / 16f) * 7
                             + (((int)Luces[i].R >> 3) * 1024 + ((int)Luces[i].G >> 3) * 32 + ((int)Luces[i].B >> 3)) * 13;
                return h;
            }
        }
        // si cambio, la imagen del cielo se repinta (un cuadro despues)
        internal static void Revisa()
        {
            int f = Firma();
            if (f != firmaAntes) { firmaAntes = f; RocolaOsCielo.TintesVersion++; }
        }

        private sealed class Pintor : RocolaOsCieloPintor
        {
            internal override bool DeAntes { get { return true; } }   // (la 59) con el cielo nuevo no va
            internal Pintor() { Quien = "59 colores y resplandor"; Orden = RocolaOsCieloOrden.Luna + 1; }   // (despues de la luna: ya sabe donde esta)
            internal override void Prepara(GpuPanel p)
            {
                RocolaOsCieloFoto f = RocolaOsCielo.Foto; RocolaOsCieloEscena e = RocolaOsCielo.Escena;
                if (f == null || e.Ancho < 64 || e.Alto < 64) { Apaga(); return; }
                Form1 r = RocolaOs.LaRocola;
                MiraTextos(f, e, e.Modo == 4 && r != null ? r.RocolaOsAtrLista() : 0f);
                if (!f.Colores && !f.AstroLuz && !f.LunaNueva) Apaga();
                else Calcula(f, e, p.LunaDelCielo && p.RocolaOsLunaIluminada() >= Form1.LunaMinima, p.RocolaOsLetraAlfaAhora);
                Revisa();
            }
            internal override void Pinta(GpuPanel p, int capa) { }
        }
        // EN LA ATRACCION NADA BRILLANTE ENCIMA DE LOS TEXTOS: cuanto se ve el sol, la luna o la estrella en (x, y) con radio r. 1 salvo sobre la columna
        // del escaparate o sobre la lista de lo mas pedido, donde se desvanecen (sin salto: la entrada a la atraccion y a la lista va en 0,3 s)
        private static float atrV, listaV;
        private static void MiraTextos(RocolaOsCieloFoto f, RocolaOsCieloEscena e, float lista)
        {
            bool va = f.Colores && f.ClimaReal;
            float k = 1f - (float)Math.Exp(-Math.Max(0.0, Math.Min(0.25, e.Dt)) / 0.3);
            atrV += ((va && e.Modo == 4 ? 1f : 0f) - atrV) * k; listaV += ((va && e.Modo == 4 ? lista : 0f) - listaV) * k;
        }
        internal static float FueraDeTexto(float x, float y, float r)
        {
            if (atrV < .002f) return 1f;
            RocolaOsCieloEscena e = RocolaOsCielo.Escena;
            float tapa = atrV * Sobre(x, y, r, Form1.ColumnaEscaparate((int)e.Ancho, (int)e.Alto));
            if (listaV > .002f)
            {
                System.Drawing.RectangleF pag; float cabW, cabH, filasY, filaH;
                Form1.GeometriaTop((int)e.Ancho, (int)e.Alto, out pag, out cabW, out cabH, out filasY, out filaH);
                tapa = Math.Max(tapa, listaV * Sobre(x, y, r, pag));
            }
            return 1f - .92f * Math.Min(1f, tapa);
        }
        private static float Sobre(float x, float y, float r, System.Drawing.RectangleF c)
        {
            float d = Math.Max(Math.Max(c.X - x, x - c.Right), Math.Max(c.Y - y, y - c.Bottom));
            return 1f - RocolaOsCieloAstros.Paso(d, r, r + 50f);
        }
        // cuanto se ven las estrellas y la nebulosa (0 a 1): casi nada con el cielo cerrado o con tormenta, segun el porcentaje a medio nublar, y menos con bruma
        internal static float DespejadoDe(float total, float espesor, float bruma)
        {
            float tapado = RocolaOsCieloAstros.Paso(total, .2, .97) * (.6f + .4f * RocolaOsCieloAstros.Paso(espesor, .05, .45));
            return (1f - .96f * tapado) * (1f - .8f * Math.Max(0f, Math.Min(1f, bruma)));
        }
        // las estrellas cerca de la luna se apagan un poco y con nubes o bruma se ven menos
        private sealed class Estrellas : RocolaOsCieloEstrella
        {
            private float lx, ly, s, hl; private bool luna; private float br = 1f;
            internal Estrellas() { Quien = "59 estrellas junto a la luna"; Orden = RocolaOsCieloOrden.Luna + 1; }
            internal override bool Activo { get { return (HayLuna > 0f || Despejado < 1f) && RocolaOsCielo.Foto != null && (RocolaOsCielo.Foto.LunaNueva || Aire); } }
            internal override bool Neutra
            {
                get
                {
                    RocolaOsCieloFoto f = RocolaOsCielo.Foto;
                    hl = HayLuna; luna = hl > 0f && f != null && f.LunaNueva; br = Aire ? Despejado : 1f;
                    lx = LunaX; ly = LunaY; s = RocolaOsCielo.Escena.Alto / 1024f;
                    return !luna && br >= 1f;
                }
            }
            internal override float Brillo(bool actual, int i, float x, float y, int tamano)
            {
                if (!luna) return br;
                float dx = x - lx, dy = y - ly, d2 = dx * dx + dy * dy, lejos = 350f * s;
                if (d2 >= lejos * lejos) return br;
                float k = (MathF.Sqrt(d2) - 90f * s) / (260f * s);
                return br * (1f - hl * .75f * (1f - Math.Max(0f, Math.Min(1f, k))));
            }
        }
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOsCielo.PonPintor(RocolaOsCieloCapa.TrasNieblas, new Pintor());
            RocolaOsCielo.PonEstrella(new Estrellas());
        }
    }
}
