// EL CIELO VIVO DE ROCOLA OS, GRUPO «NUBES Y CLIMA»: CL2 (LA LLUVIA), CL3 (LOS RELAMPAGOS) Y CL4 (LA NEBLINA). PLAN_CIELO_VIVO.md §1 y §3;
// FASE11_cielo-clima.md. Solo la tarjeta. Claves lluvia=, tormenta= y neblina= (funcion clima); las tres necesitan el clima sabido (Open-Meteo, 3 h).
//
// CL2 (lluvia=): rayas en dos profundidades (las de atras, chicas, lentas y tenues; las de delante, largas, rapidas y mas claras) que caen
// DETRAS de todo (capa TrasFondo: detras de las portadas, el cubo y los textos, delante de la aurora y las estrellas) inclinadas con el
// VIENTO REAL (la direccion de Open-Meteo: la rocola mira al sur, el este queda a la izquierda; la inclinacion crece con los km/h hasta 0,5). Cuantas
// rayas, por lo que llueve (llovizna 30 %, lluvia 45-80 %, aguacero y tormenta casi todas; 420 como mucho); con nieve, copos blancos que
// bajan despacio y se mecen. Se detienen en el horizonte (no se pintan en el suelo). El color de las rayas no pasa de luminancia 0,17 (la regla
// 3): pizarra azulada, mas apagada de noche (por la luz del cielo).
// CL3 (tormenta=): relampagos DENTRO de las nubes (la mancha de luz, sumada, en el centro de una nube a la vista) con la tormenta: un solo pulso
// suave (sube en 0,07 s y baja en 0,2 s: nunca destellos rapidos ni cambios de la pantalla entera), como mucho UNO CADA 6 SEGUNDOS (de un
// comienzo al siguiente: 6 a 16 s), sin sonido, y su luz suma como mucho +45 al color de la nube (que es oscura: la regla 3). Mientras alguien
// elige no empiezan (regla 5) y los que ya van bajan con la calma. Sin nubes a la vista (nubes=0), no hay relampagos.
// CL4 (neblina=): una franja de niebla sobre el horizonte, de 0,2 del horizonte hacia arriba, que se aclara hacia la raya (alfa 0 a 0,55 en 0,848 del
// alto y 0,7 en el horizonte), con el color de la luz (el de las nubes arriba, mas claro en la franja fina de la raya, 0,853-0,868) y un
// vaiven lento de 24 columnas; detras de la aurora (capa TrasNieblas). Con la neblina de Open-Meteo, entera segun la visibilidad; un velo
// tenue con llovizna, lluvia y nieve.
// REGLA 5: la lluvia pierde rayas (x 0,35 + 0,65 calma) y velocidad (0,55 + 0,45 calma); la niebla no se mueve rapido de por si.
using System;
using System.IO;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal sealed class RocolaOsCieloLluvia : RocolaOsCieloPintor
    {
        internal RocolaOsCieloLluvia() { Quien = "CL2 la lluvia"; Orden = RocolaOsCieloOrden.Clima; }
        internal const int Max = 420, Tope = 1100;   // (Tope: las gotas del cielo nuevo)
        private static readonly float[] rx = new float[Tope], rp = new float[Tope], rl = new float[Tope];
        private static readonly bool[] cerca = new bool[Tope];
        private static readonly int[] prof = new int[Tope];                      // la profundidad de un copo: 0 lejos, 1 en medio, 2 cerca
        private static Tarjeta.Vtx[] buf = new Tarjeta.Vtx[Max * 18 + 12];   // (tambien caben Tope rayas)       // (un copo son 6 triangulos; una raya, 2)
        private static int nv;
        private static double fase;       // el reloj de las rayas (s), frenado por la calma
        private static double msAntes = -1;
        static RocolaOsCieloLluvia()
        {
            for (int i = 0; i < Tope; i++)
            {
                uint a = (uint)(i + 1) * 2654435761u; a ^= a >> 15; a *= 2246822519u; a ^= a >> 13;
                uint b = (uint)(i + 7) * 3266489917u; b ^= b >> 16; b *= 668265263u; b ^= b >> 15;
                uint c = (uint)(i + 31) * 374761393u; c ^= c >> 13; c *= 1274126177u; c ^= c >> 16;
                rx[i] = (a & 0xFFFFFF) / 16777216f; rp[i] = (b & 0xFFFFFF) / 16777216f; rl[i] = 0.75f + 0.5f * ((c & 0xFFFF) / 65536f);
                cerca[i] = i % 3 == 0;                                           // un tercio delante, dos de atras
                prof[i] = i % 5 == 0 ? 2 : (i % 5 <= 2 ? 1 : 0);                 // copos: un quinto cerca, dos de quince en medio, el resto lejos
            }
        }
        // lo mas que sube la inclinacion con el viento (px de x por px de y): el viento hacia la izquierda (-1) da x negativo
        internal static float Inclina(float dirX, float vientoKmh) { return dirX * Math.Min(0.5f, Math.Max(0f, vientoKmh) / 50f); }
        // cuantas rayas (de Max) con tanta lluvia (0-1) y la calma
        internal static int Cuantas(float lluvia, float calma) { return (int)Math.Max(0f, Math.Min(Max, Max * lluvia * (0.35f + 0.65f * calma))); }
        // el color de una raya (0-255) con 'nivel' = la luz del sol (0 a 1): de noche lavanda clara (se ve sobre el cielo oscuro), de dia pizarra (se ve sobre el
        // claro). Lo que pasa del tope de la regla 3 se atenua con el texto (RocolaOsClimaLuces.Proteccion): ahi la raya queda a 0,15 x su alfa
        internal static void Color(bool cercana, float nivel, out float r, out float g, out float b)
        {
            float k = Math.Max(0f, Math.Min(1f, nivel));
            float rn = cercana ? 206f : 190f, gn = cercana ? 214f : 200f, bn = 255f, rd = cercana ? 96f : 88f, gd = cercana ? 112f : 104f, bd = cercana ? 142f : 134f;
            r = rn + (rd - rn) * k; g = gn + (gd - gn) * k; b = bn + (bd - bn) * k;
        }
        // lo que se atenua el clima encima de un punto con texto (alfa x esto)
        internal const float AtenuaTexto = 0.94f;
        private static readonly float[] HexCos = HazHex(true), HexSin = HazHex(false);
        private static float[] HazHex(bool coseno)
        {
            float[] t = new float[7];
            for (int s = 0; s < 7; s++) { float a = s * 1.0472f + 0.5f; t[s] = coseno ? (float)Math.Cos(a) : (float)Math.Sin(a); }
            return t;
        }
        private static uint Rgba(float r, float g, float b, float a)
        {
            int al = (int)(a * 255f + 0.5f); if (al < 0) al = 0; else if (al > 255) al = 255;
            return ((uint)al << 24) | ((uint)(int)(r + 0.5f) << 16) | ((uint)(int)(g + 0.5f) << 8) | (uint)(int)(b + 0.5f);
        }
        private static void P(float x, float y, uint c) { buf[nv].X = x; buf[nv].Y = y; buf[nv].Z = 0f; buf[nv].Rhw = 1f; buf[nv].Color = c; buf[nv].U = 0f; buf[nv].V = 0f; nv++; }
        // UN CUADRO de lluvia o nieve: arma la malla (sin dibujar); devuelve los triangulos. 'llueve' 0-1, 'nieva' 0-1, 'nivel' la luz del sol 0-1. Pura salvo por
        // la fase y por las luces (RocolaOsClimaLuces: sin ellas, nada brilla de mas ni se atenua).
        // largo, vel, alfa y soplo (la 59, con clima_real): la llovizna mas corta, lenta y tenue que el aguacero; la rafaga inclina mas. Sin ellos, como en la 58.
        internal static int Arma(int ancho, float hz, float alto, float lluvia, float nieva, float dirX, float viento, float calma, float nivel, double dt,
                                 float largo = 1f, float vel = 1f, float alfa = 1f, float soplo = 0f, bool nueva = false)
        {
            nv = 0;
            fase += dt * (0.55 + 0.45 * calma) * vel;
            bool nieve = nieva > 0.02f;
            int n = Cuantas(nieve ? nieva : lluvia, calma);
            if (n > 1 && RocolaOsLigera53.Si) n = RocolaOsLigera53.Mitad(n);   // (la 53) «Ligera»: la mitad de la lluvia y de la nieve
            // (la 59) con el cielo nuevo: como en la maqueta, mas gotas, largas, tenues e inclinadas, en tres profundidades
            bool finas = nueva && !nieve;
            if (finas) n = Math.Min(Tope, n * 13 / 5);
            if (n <= 0 || hz < 20f) return 0;
            float esc = alto / 768f, incl = Inclina(dirX, viento) + soplo * dirX;
            if (finas) incl += dirX < 0f ? -0.1f : 0.1f;
            float ka = Math.Min(1f, nieve ? nieva * 1.2f : 1f);
            for (int i = 0; i < n; i++)
            {
                bool c = cerca[i];
                if (nieve)
                {
                    int d = prof[i];
                    float vy = (d == 2 ? 112f : d == 1 ? 68f : 42f) * esc, tam = (d == 2 ? 4.4f + 2.2f * rl[i] : d == 1 ? 2.2f + 1.1f * rl[i] : 1.2f + 0.7f * rl[i]) * esc;
                    float span = hz + 2f * tam + 8f;
                    double tt = rp[i] + fase * vy / span; tt -= Math.Floor(tt);
                    float yh = (float)(tt * span) - 4f;
                    float sway = (float)Math.Sin(fase * (d == 2 ? 0.7 : 0.9) + rp[i] * 6.28) * (d == 2 ? 16f : 9f) * esc;
                    float x = rx[i] * ancho + incl * yh * (d == 2 ? 0.7f : 0.45f) + sway; x -= (float)Math.Floor(x / ancho) * ancho;
                    if (yh - tam >= hz || yh + tam < 0f) continue;
                    float a = (d == 2 ? 0.80f : d == 1 ? 0.66f : 0.48f) * ka, pr = RocolaOsClimaLuces.Proteccion(x, yh);
                    a *= 1f - AtenuaTexto * pr;
                    float lr, lg, lb, br = RocolaOsClimaLuces.Brillo(x, yh, out lr, out lg, out lb);
                    float cr = 236f + (lr - 236f) * 0.4f * br, cg = 242f + (lg - 242f) * 0.4f * br, cb = 255f + (lb - 255f) * 0.4f * br;
                    a = Math.Min(0.95f, a * (1f + 0.6f * br * (1f - pr)));
                    if (a < 0.02f) continue;
                    // un copo: un hexagono suave (el centro con todo su alfa, el borde con un tercio)
                    uint cc = Rgba(cr, cg, cb, a), ce = Rgba(cr, cg, cb, a * 0.3f);
                    float yb = Math.Min(yh, hz + tam * 0.5f);
                    for (int s = 0; s < 6; s++)
                    {
                        // (30-11-2026, rendimiento) los angulos del hexagono son los mismos para todos los copos (s * 1,0472 + 0,5): su coseno y su seno, de una tabla hecha con las mismas cuentas
                        P(x, yb, cc); P(x + HexCos[s] * tam, yb + HexSin[s] * tam, ce); P(x + HexCos[s + 1] * tam, yb + HexSin[s + 1] * tam, ce);
                    }
                    continue;
                }
                int capa = i % 3;
                float vyr = (finas ? (capa == 0 ? 640f : capa == 1 ? 500f : 390f) : c ? 560f : 300f) * esc;
                float len = (finas ? (capa == 0 ? 82f : capa == 1 ? 56f : 36f) : c ? 34f : 15f) * rl[i] * esc;
                float spanr = hz + len + 8f;                                           // (el recorrido no cambia con el largo: si no, las gotas saltarian)
                len *= largo;
                double t = rp[i] + fase * vyr / spanr; t -= Math.Floor(t);
                float yh2 = (float)(t * spanr) - 4f;                                  // la cabeza (abajo) de la raya
                float x0 = rx[i] * ancho + incl * yh2;                                // (la x de la cabeza: se inclina con la altura)
                x0 -= (float)Math.Floor(x0 / ancho) * ancho;
                float yt = yh2 - len; if (yt >= hz || yh2 < 0f) continue;
                float xt = x0 - incl * len;
                float yc = yh2, xc = x0, ac = (finas ? (capa == 0 ? 0.30f : capa == 1 ? 0.23f : 0.18f) : c ? 0.50f : 0.32f) * alfa;
                if (yc > hz) { float u = (hz - yt) / (yh2 - yt); xc = xt + (x0 - xt) * u; yc = hz; ac *= u; }
                float dx = xc - xt, dy = yc - yt, ln = (float)Math.Sqrt(dx * dx + dy * dy); if (ln < 0.5f) continue;
                // el texto atenua la raya; la luz de detras (la luna, la aurora, la estrella, las luces de las fiestas) la hace brillar y la tine de su color
                float mx = (xt + xc) * 0.5f, my = (yt + yc) * 0.5f, pr2 = RocolaOsClimaLuces.Proteccion(mx, my);
                float r, g, b; Color(c, nivel, out r, out g, out b);
                float lr2 = 0f, lg2 = 0f, lb2 = 0f, br2 = finas && capa != 0 ? 0f : RocolaOsClimaLuces.Brillo(xc, yc, out lr2, out lg2, out lb2);
                if (br2 > 0.01f) { float kb = 0.55f * br2; r += (lr2 - r) * kb; g += (lg2 - g) * kb; b += (lb2 - b) * kb; ac = Math.Min(0.92f, ac * (1f + 1.8f * br2 * (1f - pr2))); }
                ac *= 1f - AtenuaTexto * pr2;
                if (ac < 0.015f) continue;
                float w = (finas ? (capa == 0 ? 1.5f : capa == 1 ? 1.2f : 1.0f) : c ? 1.7f : 1.1f) * esc * 0.5f, px = -dy / ln * w, py = dx / ln * w;
                uint cabeza = Rgba(r, g, b, ac), cola = Rgba(r, g, b, 0f);
                P(xt - px, yt - py, cola); P(xt + px, yt + py, cola); P(xc - px, yc - py, cabeza);
                P(xt + px, yt + py, cola); P(xc + px, yc + py, cabeza); P(xc - px, yc - py, cabeza);
            }
            return nv / 3;
        }
        internal override void Pinta(GpuPanel p, int capa)
        {
            RocolaOsCieloFoto f = RocolaOsCielo.Foto;
            if (f == null || !f.CL2 || !f.ClimaSabido) { msAntes = -1; return; }
            RocolaOsCieloEscena e = RocolaOsCielo.Escena;
            if (e.Ancho < 64 || e.Alto < 64) return;
            GpuStarfield st = p.RocolaOsEstrellas; if (st == null) return;
            RocolaOsCieloClimaVista.Actualiza();
            if (f.ClimaReal) RocolaOsCieloReal.SiNadie(f, e.Ms, e.Dt);
            float llueve = RocolaOsCieloAgua.Lluvia, nieva = RocolaOsCieloAgua.Nieve;
            if (llueve < 0.02f && nieva < 0.02f) return;
            float dirX = RocolaOsCieloClimaVista.DirX, viento = RocolaOsCieloClimaVista.Viento, largo = 1f, vel = 1f, alfa = 1f, soplo = 0f;
            if (f.ClimaReal)
            {
                // continuo por los mm: de llovizna (rayas cortas, lentas y tenues) a aguacero; y las rafagas la inclinan y la sueltan
                float mm = RocolaOsCieloReal.LluviaMm, k = Math.Min(1f, mm / 6f);
                dirX = RocolaOsCieloReal.DirX; viento = RocolaOsCieloReal.Viento;
                float fuerza = Math.Max(0f, Math.Min(1f, (RocolaOsCieloReal.Rafaga - RocolaOsCieloReal.Viento) / 25f));
                float r = fuerza * RocolaOsCieloReal.Soplo(e.Ms / 1000.0) * e.Calma;
                soplo = 0.35f * r;
                float incl = Math.Abs(Inclina(dirX, viento) + soplo * dirX);
                largo = (0.55f + 0.45f * k) / (float)Math.Sqrt(1f + incl * incl);      // (nunca mas larga que la de la 58: lo que rellena no sube)
                vel = (0.7f + 0.3f * k) * (1f + 0.25f * r);
                alfa = (0.75f + 0.25f * Math.Min(1f, mm / 4f)) * (1f + 0.8f * RocolaOsCieloClimaVista.Sol);   // de dia las gotas mas claras: si no, casi no se ven
            }
            int tris = Arma(e.Ancho, e.Horizonte, e.Alto, llueve, nieva, dirX, viento, e.Calma, RocolaOsCieloClimaVista.Sol, e.Dt, largo, vel, alfa, soplo, RocolaOsCn.Va);
            if (tris > 0) st.DrawMesh(buf, tris);
        }
        internal static Tarjeta.Vtx[] Malla { get { return buf; } }
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsCielo.PonPintor(RocolaOsCieloCapa.TrasFondo, new RocolaOsCieloLluvia()); }
    }

    // CUANTA AGUA Y CUANTA BRUMA SE VEN AHORA (la 59): con clima_real salen de los numeros suavizados (RocolaOs.CieloReal.cs); en 0, los del tipo de clima
    internal static class RocolaOsCieloAgua
    {
        private static bool Real { get { RocolaOsCieloFoto f = RocolaOsCielo.Foto; return f != null && f.ClimaReal && f.ClimaSabido && RocolaOsCieloReal.Listo; } }
        internal static float Lluvia { get { return Real ? CuantaLluvia(RocolaOsCieloReal.LluviaMm) : RocolaOsCieloClimaVista.Lluvia; } }
        internal static float Nieve { get { return Real ? CuantaNieve(RocolaOsCieloReal.NieveMm) : RocolaOsCieloClimaVista.Nieve; } }
        // la franja de niebla: con lluvia o nieve, la bruma que haya; en seco solo la niebla y la neblina (de 0,35 a 0,55 entra suave): la calima ligera la pinta el cielo
        internal static float Niebla
        {
            get
            {
                if (!Real) return RocolaOsCieloClimaVista.Niebla;
                return Franja(RocolaOsCieloReal.Bruma, RocolaOsCieloReal.LluviaMm + RocolaOsCieloReal.NieveMm);
            }
        }
        // lo que se ve de la franja con tanta bruma y tantos mm/h. Pura.
        internal static float Franja(float bruma, float mm) { return bruma * Math.Max(Math.Min(1f, mm / 0.3f), Math.Max(0f, Math.Min(1f, (bruma - 0.35f) / 0.2f))); }
        private static readonly float[] LlMm = { 0f, 0.05f, 0.3f, 1f, 2.5f, 4f, 8f, 10f, 14f }, LlV = { 0f, 0.07f, 0.25f, 0.40f, 0.56f, 0.66f, 0.85f, 0.90f, 1f };
        private static readonly float[] NiMm = { 0f, 0.1f, 0.5f, 2f, 5f, 10f }, NiV = { 0f, 0.2f, 0.45f, 0.6f, 0.85f, 1f };
        // cuantas rayas (0 a 1) con tantos mm/h: nunca mas que las del tipo de la 58 con los mismos mm. Pura.
        internal static float CuantaLluvia(float mm) { return Tabla(LlMm, LlV, mm); }
        internal static float CuantaNieve(float mm) { return Tabla(NiMm, NiV, mm); }
        private static float Tabla(float[] x, float[] y, float v)
        {
            if (!(v > 0f)) return 0f;
            for (int i = 1; i < x.Length; i++) if (v <= x[i]) return y[i - 1] + (y[i] - y[i - 1]) * (v - x[i - 1]) / (x[i] - x[i - 1]);
            return y[y.Length - 1];
        }
    }

    // CL3: LOS RELAMPAGOS (los pinta la capa de las nubes: dentro de ellas, detras de todo lo demas)
    internal static class RocolaOsCieloNubesRelampago
    {
        private static bool enFlash; private static int nube = -1; private static double inicio, proximo = -1, ultimoInicio = -1e9;   // (30-11-2026, revision) ultimoInicio: el siguiente relampago nunca antes de 6 s despues
        private static uint semilla = 12345u;
        private static string registro; private static bool registroLeido;
        internal const double IntervaloMinimo = 6.0, IntervaloMaximo = 16.0, SubeS = 0.07, BajaS = 0.2, DuraS = 0.9;
        internal const float Suma = 0.50f;   // el alfa de la forma de la nube sumada de (190, 190, 250): +95 como mucho al color de la nube (oscura: la regla 3)
        internal static float Destello;      // lo que brilla ahora el relampago (0 a 1): el piso mojado lo toma
        private static float Azar() { semilla = semilla * 1664525u + 1013904223u; return ((semilla >> 8) & 0xFFFF) / 65536f; }
        // el tiempo hasta el siguiente comienzo (s): de 6 a 16 (nunca menos de 6: el tope de CL3). Pura.
        internal static double Intervalo(float azar01) { return IntervaloMinimo + (IntervaloMaximo - IntervaloMinimo) * Math.Max(0f, Math.Min(1f, azar01)); }
        // la envolvente de un relampago a los u segundos de empezar (0 a 1): sube en 0,07 s, baja con constante de 0,2 s y acaba a los 0,9 s. Pura.
        internal static float Envolvente(double u)
        {
            if (u <= 0.0 || u >= DuraS) return 0f;
            if (u < SubeS) { double x = u / SubeS; return (float)(x * x * (3 - 2 * x)); }
            return (float)Math.Exp(-(u - SubeS) / BajaS);
        }
        // lo que pasa en un cuadro: (nada a la vista: se reinicia)
        internal static void Pinta(GpuStarfield st, RocolaOsCieloEscena e, RocolaOsCieloFoto f)
        {
            if (RocolaOsCn.Va) { Lejos = 0f; return; }   // (la 59) el cielo nuevo: el momento lo lleva PasoCn
            Destello = 0f; Lejos = 0f;
            // (la 59) con clima_real, de 0,15 a 0,7 (posible o lejos) solo resplandores en el horizonte; de ahi arriba, en las nubes, y mas seguido cuanto mas fuerte
            float fuerte = f.ClimaReal ? RocolaOsCieloReal.Tormenta : RocolaOsCieloClimaVista.Tormenta;
            if (!f.CL3 || !f.ClimaSabido) { enFlash = false; proximo = -1; return; }
            double t = e.Ms / 1000.0;
            if (f.ClimaReal && fuerte >= 0.15f && fuerte < 0.7f) { enFlash = false; proximo = -1; DeLejos(t, fuerte, e.Calma); return; }
            if (fuerte < (f.ClimaReal ? 0.7f : 0.5f) || RocolaOsCieloNubes.Visibles <= 0) { enFlash = false; proximo = -1; return; }
            if (proximo < 0) proximo = Math.Max(t + 2.0 + 4.0 * Azar(), ultimoInicio + 6.0);
            if (!enFlash && t >= proximo && e.Calma >= 0.95f)
            {
                int ok = 0; int[] cand = new int[RocolaOsCieloNubes.Max];
                for (int k = 0; k < RocolaOsCieloNubes.Max; k++)
                    if (RocolaOsCieloNubes.Al[k] > 0.25f && RocolaOsCieloNubes.Cx[k] > 0.08f * e.Ancho && RocolaOsCieloNubes.Cx[k] < 0.92f * e.Ancho) cand[ok++] = k;
                if (ok == 0) { proximo = t + 1.0; return; }
                nube = cand[(int)(Azar() * ok) % ok]; enFlash = true; inicio = t; ultimoInicio = t; proximo = t + Intervalo(Azar()) + (f.ClimaReal ? 20.0 * (1f - fuerte) : 0.0);
                Apunta(t);
            }
            if (!enFlash) return;
            double u = t - inicio;
            float env = Envolvente(u);
            if (u >= DuraS) { enFlash = false; return; }
            float al = Math.Min(1f, RocolaOsCieloNubes.Al[nube] / 0.5f);
            float a0 = Suma * env * e.Calma * al * (f.ClimaReal ? 0.6f + 0.4f * fuerte : 1f);
            if (a0 <= 0.003f) return;
            a0 *= 1f - 0.8f * RocolaOsClimaLuces.Proteccion(RocolaOsCieloNubes.Cx[nube], RocolaOsCieloNubes.Cy[nube]);   // (sobre el texto, mas tenue)
            Destello = env * e.Calma * al;
            // la nube se enciende por dentro CON SU FORMA (sus manchas sumadas), no una mancha redonda; sin destello de pantalla
            int tris = RocolaOsCieloNubes.ArmaLuz(nube, 0xBEBEFA, a0, 0f);
            if (tris > 0) st.DrawMeshAdd(RocolaOsCieloNubes.MallaLuz, tris);
        }
        // (la 59, cielo nuevo) EL MISMO MOMENTO para la nube, las gotas y los discos: lo que brilla ahora (0 a 1) y donde (x de 0 a 1, y de 0 abajo a 1 arriba).
        // La forma es la de la maqueta (dos golpes y la cola). Con tormenta lejos, debil; mientras alguien elige no empiezan.
        private static double cnDesde = -100, cnProximo = -1; private static float cnX = .6f, cnY = .72f;
        private static double cnUltimo = -1e9;
        internal static float QuitaCn() { cnProximo = -1; cnDesde = -100; Destello = 0f; return 0f; }
        internal static float PasoCn(double t, float fuerte, float calma, float alturaHorizonte, out float x, out float y)
        {
            x = cnX; y = cnY;
            if (fuerte < 0.15f) return QuitaCn();
            if (cnProximo < 0) cnProximo = Math.Max(t + 2.0 + 4.0 * Azar(), cnUltimo + IntervaloMinimo);
            if (t >= cnProximo && calma >= 0.95f)
            {
                cnDesde = t; cnX = .18f + .64f * Azar(); float a = Math.Min(.8f, alturaHorizonte + .12f); cnY = a + (.86f - a) * Azar();
                cnUltimo = t; cnProximo = t + Intervalo(Azar()) + 20.0 * (1f - fuerte);   // (el tope de siempre: nunca antes de 6 s)
                Apunta(t);
                x = cnX; y = cnY;
            }
            double u = t - cnDesde;
            float r = u < 0 || u >= 1.5 ? 0f : u < .07 ? (float)(u / .07) : u < .16 ? (float)(1 - .8 * (u - .07) / .09) : u < .22 ? (float)(.2 + .75 * (u - .16) / .06) : (float)(.95 * Math.Exp(-(u - .22) * 5));
            r *= (fuerte < 0.7f ? 0.35f : 1f) * calma;
            Destello = r;
            return r;
        }
        internal static float Lejos;        // el resplandor de un relampago lejano (0 a 1): lo pinta la niebla sobre el horizonte
        private static double lejosDesde = -100, lejosProximo = -1;
        private static void DeLejos(double t, float fuerte, float calma)
        {
            if (lejosProximo < 0) lejosProximo = t + 3.0 + 6.0 * Azar();
            if (t >= lejosProximo && calma >= 0.95f) { lejosDesde = t; lejosProximo = t + 10.0 + 20.0 * Azar() + 15.0 * (0.7f - fuerte); }
            Lejos = Envolvente(t - lejosDesde) * calma * (0.4f + 0.6f * fuerte);
        }
        // (pruebas: ROCOLA_CIELO_RELAMPAGOS=archivo: la hora de cada comienzo, en segundos)
        private static void Apunta(double t)
        {
            if (!registroLeido) { registroLeido = true; registro = Environment.GetEnvironmentVariable("ROCOLA_CIELO_RELAMPAGOS"); }
            if (string.IsNullOrEmpty(registro)) return;
            try { File.AppendAllText(registro, t.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + "\n"); } catch { }
        }
    }

    // CL4: LA NEBLINA
    internal sealed class RocolaOsCieloNeblina : RocolaOsCieloPintor
    {
        internal override bool DeAntes { get { return true; } }   // (la 59) con el cielo nuevo no va
        internal RocolaOsCieloNeblina() { Quien = "CL4 la neblina"; Orden = RocolaOsCieloOrden.Clima; }
        internal const int Columnas = 24;
        private static readonly Tarjeta.Vtx[] buf = new Tarjeta.Vtx[Columnas * 12 + 12];
        private static int nv;
        private static void P(float x, float y, uint c) { buf[nv].X = x; buf[nv].Y = y; buf[nv].Z = 0f; buf[nv].Rhw = 1f; buf[nv].Color = c; buf[nv].U = 0f; buf[nv].V = 0f; nv++; }
        // el vaiven de una columna (0,6 a 1): dos ondas lentas
        internal static float Vaiven(int c, double t) { return (float)(0.8 + 0.2 * Math.Sin(c * 1.9 + t * 0.045) * Math.Sin(c * 0.7 - t * 0.031 + 1.3)); }
        // el alfa de la franja a la altura y (px) de un horizonte hz, con la niebla 0-1: 0 a 0,80 hz, 0,55 en el 0,848 del alto (la regla 3), 0,7 en el horizonte
        internal static float Alfa(float y, float hz, float niebla)
        {
            float y0 = hz * 0.80f, y1 = hz * (RocolaOsCieloDia.Regla3Hasta / RocolaOsCieloDia.HorizonteMaqueta), a;
            if (y <= y0) a = 0f; else if (y <= y1) a = 0.55f * (y - y0) / (y1 - y0); else if (y <= hz) a = 0.55f + 0.15f * (y - y1) / (hz - y1); else a = 0f;
            return a * niebla;
        }
        // arma la franja (3 bandas por columna); devuelve los triangulos
        // lejos: el resplandor de un relampago lejano (0 a 1): aclara la raya de la franja que ya se pinta, sin rellenar de mas; sin niebla, una franja baja ese instante
        internal static int Arma(int ancho, float hz, float niebla, double t, float calma, float lejos = 0f)
        {
            nv = 0;
            if ((niebla <= 0.01f && lejos <= 0.02f) || hz < 40f) return 0;
            float y0 = hz * (niebla <= 0.01f ? 0.93f : 0.80f), y1 = hz * (RocolaOsCieloDia.Regla3Hasta / RocolaOsCieloDia.HorizonteMaqueta), y2 = hz;
            float lr = RocolaOsCieloClimaVista.LitR, lg = RocolaOsCieloClimaVista.LitG, lb = RocolaOsCieloClimaVista.LitB;
            // (el cuerpo de la niebla tiene la luz de una nube; en la franja fina de la raya, algo mas clara)
            uint cuerpo = Rgba(lr, lg, lb, 0f);
            float k = 0.5f + 0.5f * calma;
            float dx = (float)ancho / Columnas;
            for (int c = 0; c < Columnas; c++)
            {
                float xa = c * dx, xb = (c + 1) * dx;
                float va = Vaiven(c, t) * k + (1f - k), vb = Vaiven(c + 1, t) * k + (1f - k);
                uint t0 = Rgba(lr, lg, lb, 0f);
                uint a1 = Rgba(lr, lg, lb, Alfa(y1, hz, niebla) * va), b1 = Rgba(lr, lg, lb, Alfa(y1, hz, niebla) * vb);
                float mr = Math.Min(255f, lr * 1.45f), mg = Math.Min(255f, lg * 1.45f), mb = Math.Min(255f, lb * 1.45f);
                float al = Alfa(y2, hz, niebla);
                if (lejos > 0f)
                {
                    // (mas fuerte en una parte del horizonte: la tormenta esta de un lado)
                    float cerca = Math.Max(0f, 1f - Math.Abs((c + 0.5f) / Columnas - 0.72f) * 2.2f), k2 = lejos * cerca;
                    mr += (200f - mr) * k2; mg += (200f - mg) * k2; mb += (255f - mb) * k2; al += (0.55f - al) * k2 * 0.7f;
                }
                uint a2 = Rgba(mr, mg, mb, al * va), b2 = Rgba(mr, mg, mb, al * vb);
                P(xa, y0, t0); P(xb, y0, t0); P(xa, y1, a1);
                P(xb, y0, t0); P(xb, y1, b1); P(xa, y1, a1);
                P(xa, y1, a1); P(xb, y1, b1); P(xa, y2, a2);
                P(xb, y1, b1); P(xb, y2, b2); P(xa, y2, a2);
            }
            return nv / 3;
        }
        private static uint Rgba(float r, float g, float b, float a)
        {
            int al = (int)(a * 255f + 0.5f); if (al < 0) al = 0; else if (al > 255) al = 255;
            return ((uint)al << 24) | ((uint)(int)(r + 0.5f) << 16) | ((uint)(int)(g + 0.5f) << 8) | (uint)(int)(b + 0.5f);
        }
        internal override void Pinta(GpuPanel p, int capa)
        {
            RocolaOsCieloFoto f = RocolaOsCielo.Foto;
            if (f == null || !f.CL4 || !f.ClimaSabido) return;
            RocolaOsCieloEscena e = RocolaOsCielo.Escena;
            if (e.Ancho < 64 || e.Alto < 64) return;
            GpuStarfield st = p.RocolaOsEstrellas; if (st == null) return;
            RocolaOsCieloClimaVista.Actualiza();
            if (f.ClimaReal) RocolaOsCieloReal.SiNadie(f, e.Ms, e.Dt);
            int tris = Arma(e.Ancho, e.Horizonte, RocolaOsCieloAgua.Niebla, RocolaOsCieloClimaVista.Deriva, e.Calma, RocolaOsCieloNubesRelampago.Lejos);
            if (tris > 0) st.DrawMesh(buf, tris);
        }
        internal static Tarjeta.Vtx[] Malla { get { return buf; } }
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsCielo.PonPintor(RocolaOsCieloCapa.TrasNieblas, new RocolaOsCieloNeblina()); }
    }
}
