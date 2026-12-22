// LA 59, «Cielo, luna y vidrio» (aprobada el 22-12-2026): LOS COLORES DE CADA HORA DE LA MAQUETA, EL AIRE DE AFUERA Y EL RESPLANDOR ANCHO DEL SOL Y LA LUNA.
// Claves (funcion cielo, encendidas de fabrica): cielo_colores, astro_luz, sol_nuevo, luna_nueva. Con las cuatro en 0 el cielo sale igual que antes.
// Nada de esto es un dibujo aparte: todo va en el color de los vertices de la malla del cielo (RocolaOsCieloDia.Arma), que ya se pinta. El sol y la luna
// nuevos estan en RocolaOs.CieloSol.cs, CieloLuna.cs y CieloLunaReal.cs.
using System;
using System.Runtime.CompilerServices;

namespace Rocola
{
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
        internal static float TapaAstro = 1f;         // cuanto se ven el sol y la luna a traves de la nube (1 = del todo)
        internal static bool ConTexto;                // portadas, buscador, disco o alguien eligiendo: regla de 0,17 tambien para el resplandor
        internal static float Letra;                  // el reposo con musica (la letra en el cielo): 0 a 1
        internal static uint XpArriba, XpMedio, XpAbajo;   // el cielo de XP sin tinte de genero ni de hora (de ahi sale como tinir la noche)

        // los resplandores (se suman al cielo): centro, radios en x y en y, color y fuerza
        internal struct Luz59 { internal float X, Y, Rx, Ry, R, G, B, A; }
        internal static readonly Luz59[] Luces = new Luz59[5];
        internal static int NLuces;
        internal static float LunaX, LunaY; internal static bool HayLuna;   // (las estrellas cerca de la luna se apagan un poco)
        private static void Pon(float x, float y, float rx, float ry, uint rgb, float a)
        {
            if (!(a > .01f) || NLuces >= Luces.Length) return;
            ref Luz59 l = ref Luces[NLuces++];
            l.X = x; l.Y = y; l.Rx = rx; l.Ry = ry; l.R = (rgb >> 16) & 255; l.G = (rgb >> 8) & 255; l.B = rgb & 255; l.A = a;
        }
        // la forma del brillo de la maqueta (0: 1; 0,3: 0,46; 0,62: 0,13; 1: 0)
        private static float Forma(float d)
        {
            if (d >= 1f) return 0f;
            if (d < .3f) return 1f + (.46f - 1f) * (d / .3f);
            if (d < .62f) return .46f + (.13f - .46f) * ((d - .3f) / .32f);
            return .13f * (1f - (d - .62f) / .38f);
        }
        internal static void Resplandor(float x, float y, ref float r, ref float g, ref float b)
        {
            for (int i = 0; i < NLuces; i++)
            {
                ref Luz59 l = ref Luces[i];
                float dx = (x - l.X) / l.Rx, dy = (y - l.Y) / l.Ry, d2 = dx * dx + dy * dy;
                if (d2 >= 1f) continue;
                float k = l.A * Forma(MathF.Sqrt(d2));
                r += l.R * k; g += l.G * k; b += l.B * k;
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
            if (Bruma > 0f)
            {
                float yh = yf / H, kb = Bruma * .55f * RocolaOsCieloAstros.Paso(yh, .45, 1.0), m = 1f - .65f * noche;
                r += (170f * m - r) * kb; g += (185f * m - g) * kb; b += (205f * m - b) * kb;
                float on = Bruma * .40f * naranja * RocolaOsCieloAstros.Paso(yh, .6, 1.0);
                r += (240f - r) * on; g += (135f - g) * on; b += (75f - b) * on;
            }
        }

        // LA REGLA DE LA LETRA Y LOS TEXTOS: nunca mas de 0,17 de luminancia detras de ellos (se oscurece el color del vertice)
        internal static void NoMasClaro(float x, float y, float ancho, float alto, float H, ref float r, ref float g, ref float b)
        {
            float k = 0f;
            if (ConTexto && y <= RocolaOsCieloDia.Corre(RocolaOsCieloDia.Regla3Hasta, H) * alto) k = 1f;
            else if (Letra > 0f)
                k = Letra * RocolaOsCieloAstros.Paso(x, ancho * .04, ancho * .14) * (1f - RocolaOsCieloAstros.Paso(x, ancho * .86, ancho * .96))
                          * (1f - RocolaOsCieloAstros.Paso(y, H * alto * .68, H * alto * .86));   // (junto al horizonte no: ahi no hay letra y va el atardecer)
            if (k <= 0f) return;
            double lum = RocolaOsCieloDia.Luminancia(Math.Min(r, 255f), Math.Min(g, 255f), Math.Min(b, 255f));
            if (lum <= RocolaOsCieloDia.Regla3Luz) return;
            float f = (float)Math.Pow(RocolaOsCieloDia.Regla3Luz / lum, 1.0 / 2.0);
            float m = 1f + (f - 1f) * k;
            r = Math.Min(r, 255f) * m; g = Math.Min(g, 255f) * m; b = Math.Min(b, 255f) * m;
        }

        // ---------- la cuenta de cada cuadro ----------
        internal static void Apaga() { Colores = false; Aire = false; NLuces = 0; HayLuna = false; Bruma = 0f; TapaAstro = 1f; ConTexto = false; Letra = 0f; }
        private static int firmaAntes;
        internal static void Calcula(RocolaOsCieloFoto f, RocolaOsCieloEscena e)
        {
            NLuces = 0; HayLuna = false;
            float noche = RocolaOsCielo.NocheCuadro;
            Colores = f.Colores && f.DN1;
            Aire = Colores && f.ClimaReal;
            bool listo = RocolaOsCieloReal.Listo;
            RocolaOsCieloMuestra m = f.Real ?? RocolaOsCieloMuestra.SinSaber;
            bool real = f.ClimaReal;
            Total = real ? (listo ? RocolaOsCieloReal.Total : m.Total) : 0f;
            Espesor = real ? (listo ? RocolaOsCieloReal.Espesor : m.Espesor) : 0f;
            Bruma = real ? (listo ? RocolaOsCieloReal.Bruma : m.Bruma) : 0f;
            TapaAstro = 1f - .85f * Math.Max(0f, Math.Min(1f, Total * Espesor));
            ConTexto = RocolaOsCieloAstros.ConPortadas(e) || e.Eligiendo || e.Modo == 2 || e.Modo == 3;
            Letra = Math.Max(0f, Math.Min(1f, e.Reposo));
            float ex = e.Ancho / 1280f, ey = e.Alto / 1024f, hz = e.Horizonte;
            float velo = TapaAstro * (1f - .35f * Bruma), ancho = 1f + .6f * Bruma;
            // el sol: alto, luz blanca y ancha; bajo, el horizonte dorado. Se ve desde que asoma el resplandor (6 grados bajo la raya)
            if (f.AstroLuz && f.DN2 && f.SolAlt > -6.0)
            {
                float x, y; RocolaOsCieloAstros.Proyecta(RocolaOsCieloAstros.Este(f.SolAlt, f.SolAz), Math.Max(f.SolAlt, -1.0), e.Ancho, hz, out x, out y);
                float k = RocolaOsCieloAstros.Paso(f.SolAlt, -6.0, -0.5) * velo * (RocolaOsCieloAstros.ConPortadas(e) ? .22f : 1f);
                float alto = RocolaOsCieloAstros.Paso(f.SolAlt, 2.0, 16.0), bajo = 1f - alto;
                Pon(x, y, 620f * ex * ancho, 560f * ey * ancho, 0xbee1ff, .42f * k * alto);
                Pon(x, y, 270f * ex * ancho, 270f * ey * ancho, 0xfff0cd, .55f * k * alto);
                Pon(x, y + 20f * ey, 980f * ex * ancho, 330f * ey * ancho, 0xff783c, .62f * k * bajo);
                Pon(x, y, 420f * ex * ancho, 300f * ey * ancho, 0xffaa50, .60f * k * bajo);
            }
            // la luna: su resplandor ancho y uno chico, segun lo iluminado; de dia no
            if (f.Cielo)
            {
                float x, y, r;
                if (RocolaOsCieloLuna.LunaDeAhora(e, out x, out y, out r))
                {
                    HayLuna = true; LunaX = x; LunaY = y;
                    float k = noche * velo * (float)Math.Max(0.0, Math.Min(1.0, 0.25 + f.LunaLuz));
                    if (f.DN3B) k *= RocolaOsCieloAstros.Paso(f.LunaAlt, -2.0, 4.0);
                    if (f.AstroLuz)
                    {
                        Pon(x, y, 430f * ex * ancho, 400f * ey * ancho, 0x5f87eb, .42f * k);
                        Pon(x, y, 190f * ex * ancho, 190f * ey * ancho, 0xa5beff, .45f * k);
                    }
                }
            }
        }
        // el resumen para repintar la imagen del cielo: en pasos (4 px, 1/24 de fuerza), o sea cada varios minutos
        internal static int Firma()
        {
            unchecked
            {
                int h = (Colores ? 3 : 1) + (Aire ? 8 : 0) + (ConTexto ? 16 : 0);
                h = h * 31 + (int)(Letra * 8f);
                h = h * 31 + (int)(Total * 24f) * 1009 + (int)(Espesor * 24f) * 37 + (int)(Bruma * 24f);
                for (int i = 0; i < NLuces; i++)
                    h = h * 31 + (int)(Luces[i].X / 8f) * 100003 + (int)(Luces[i].Y / 8f) * 1009 + (int)(Luces[i].A * 48f) + (int)(Luces[i].Rx / 16f) * 7;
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
            internal Pintor() { Quien = "59 colores y resplandor"; Orden = RocolaOsCieloOrden.Luna + 1; }   // (despues de la luna: ya sabe donde esta)
            internal override void Prepara(GpuPanel p)
            {
                RocolaOsCieloFoto f = RocolaOsCielo.Foto; RocolaOsCieloEscena e = RocolaOsCielo.Escena;
                if (f == null || e.Ancho < 64 || e.Alto < 64) { Apaga(); return; }
                if (!f.Colores && !f.AstroLuz && !f.LunaNueva) Apaga();
                else Calcula(f, e);
                Revisa();
            }
            internal override void Pinta(GpuPanel p, int capa) { }
        }
        // las estrellas cerca de la luna se apagan un poco y con bruma se ven menos
        private sealed class Estrellas : RocolaOsCieloEstrella
        {
            private float lx, ly, s; private bool luna; private float br = 1f;
            internal Estrellas() { Quien = "59 estrellas junto a la luna"; Orden = RocolaOsCieloOrden.Luna + 1; }
            internal override bool Activo { get { return (HayLuna || Bruma > 0f) && RocolaOsCielo.Foto != null && (RocolaOsCielo.Foto.LunaNueva || Aire); } }
            internal override bool Neutra
            {
                get
                {
                    RocolaOsCieloFoto f = RocolaOsCielo.Foto;
                    luna = HayLuna && f != null && f.LunaNueva; br = Aire ? 1f - .6f * Bruma : 1f;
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
                return br * (.25f + .75f * Math.Max(0f, Math.Min(1f, k)));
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
