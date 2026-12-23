// DETALLES DE USO (23-12-2026, lo que quedaba de los dos barridos de la 59). Fallas, sin interruptor:
//   - EL FRENO DE LAS FLECHAS (g2620). XP dejaba pasar como mucho una flecha cada 40 ms, contados cuando la ATENDIA. Si la pantalla venia
//     atrasada, dos pulsaciones distintas quedaban pegadas en la cola y la segunda se tiraba. Ahora frena solo las repeticiones del boton
//     mantenido (eso ya se decide en el origen: Plataforma/TeclasMotor.cs, y aqui llega siempre). Y como ese freno tambien tapaba el rebote
//     de un contacto (el mismo boton dos veces en menos de 40 ms, que con el dedo no se puede), eso se sigue tirando, pero con la hora que
//     el nucleo le puso a cada pulsacion, no con la de cuando se atendio.
//   - LOS GENEROS CON SU ACENTO (g2621 a g2627). Por dentro siguen siendo «Electronica», «Clasica» y «Gotico» (los usan los colores, lo mas
//     pedido y el infinito); el acento se pone al darselos a lo que los escribe.
//   - «SPOTIFY NO DISPONIBLE» ENCIMA DE LAS 8 PORTADAS (g2087): el globo grande tapaba el aviso.
//   - EL SOL (O LA LUNA) DETRAS DEL TITULO DE LA FICHA (g2629): al mediodia el sol, amarillo claro, quedaba detras de la primera letra blanca de
//     «En esta rocola». Solo mientras un astro cae sobre las letras, estas llevan una orilla oscura (las mismas letras en negro, corridas un
//     poco); con el cielo libre detras no se dibuja nada de mas y todo se ve como siempre.
//   - UN NOMBRE LARGUISIMO QUE SE RECORTA no parte un emoji ni una letra con su acento suelto por la mitad (g2628, g2670 a g2672 y los demas recortes).
using System;
using System.Globalization;

namespace Rocola
{
    internal static class RocolaOsGenero
    {
        // como se escribe
        internal static string Visto(string g)
        {
            if (!RocolaOs.Activo) return g;
            switch (g)
            {
                case "Electronica": return "Electrónica";
                case "Clasica": return "Clásica";
                case "Gotico": return "Gótico";
            }
            return g;
        }
        // el nombre de dentro (el de los colores)
        internal static string Interno(string g)
        {
            switch (g)
            {
                case "Electrónica": return "Electronica";
                case "Clásica": return "Clasica";
                case "Gótico": return "Gotico";
            }
            return g;
        }
    }

    internal static class RocolaOsCorte
    {
        // donde cortar «s» para quedarse con «n» letras o menos sin partir un caracter compuesto (un emoji, una bandera, una letra con su acento suelto)
        internal static int Sano(string s, int n)
        {
            if (s == null || n <= 0) return 0;
            if (n >= s.Length) return s.Length;
            char a = s[n - 1], b = s[n];
            if (a < '\u0300' && b < '\u0300') return n;   // (lo normal: letras latinas)
            for (int i = 0; ;)
            {
                int l = Math.Max(1, StringInfo.GetNextTextElementLength(s, i));
                if (i + l > n) return i;
                i += l;
            }
        }
    }

    public partial class Form1
    {
        private Tecla flechaDe; private long flechaUs;   // la ultima pulsacion de flecha: cual y la hora que le puso el nucleo

        // g2620 (ProcessCmdKey): true = esta flecha no cuenta
        private bool RocolaOsFlechaSobra(Tecla kc, bool repetida, int ahora)
        {
            if (repetida || !RocolaOs.Activo) return ahora - ultimaFlecha < MsEntreFlechas;
            long us = TeclasLinux.HoraDeLaTecla, d = us - flechaUs;
            if (us > 0 && flechaUs > 0 && kc == flechaDe && d >= 0 && d < MsEntreFlechas * 1000L) return true;   // el rebote de un contacto
            flechaDe = kc; flechaUs = us;
            return false;
        }
    }

    internal sealed partial class GpuPanel
    {
        // g2087 (DibujaAsistente, despues del globo): el aviso de arriba a la derecha («Spotify no disponible») se pinta antes que la ayuda, y el globo de las 8
        // portadas de «No me acuerdo quien canta» lo tapaba entero: el VERDE no hacia nada y no se veia por que. Si el globo lo tapa, se pinta otra vez encima
        private void RocolaOsAvisoEncima(System.Drawing.Rectangle panel, float alfa)
        {
            if (!RocolaOs.Activo || alfa < .5f || !avisoCuadro.Has || avisoCuadro.Bmp == null) return;
            if (avisoCuadro.X >= panel.Right || avisoCuadro.X + avisoCuadro.Bmp.Width <= panel.Left || avisoCuadro.Y >= panel.Bottom || avisoCuadro.Y + avisoCuadro.Bmp.Height <= panel.Top) return;
            DibujaAviso();
        }

        // (CieloEnchufes, ya decidido con que cielo va este cuadro) lo de las nubes del estilo «Anterior» se suelta cuando el nuevo lleva 5 s a la vista
        private long cnNubesDesde;   // desde cuando esta a la vista el cielo nuevo con las nubes de antes cargadas (0: no)
        private void RocolaOsCnSueltaNubes()
        {
            if (!RocolaOsCn.Va || !RocolaOsCnMotor.Lista) cnNubesDesde = 0;
            else if (RocolaOsNubesAtlas.Cargado)
            {
                if (cnNubesDesde == 0) cnNubesDesde = Environment.TickCount64;
                else if (Environment.TickCount64 - cnNubesDesde > 5000 && RocolaOsNubesAtlas.Suelta()) RocolaOs.Apunta("cielo", "estilo «Nuevo»: soltadas las nubes del «Anterior» (" + RocolaOsNubesAtlas.SueltaTarjeta / 1024 + " KB de la tarjeta y " + RocolaOsNubesAtlas.SueltaMemoria / 1024 + " KB de memoria)");
            }
        }

        private Tarjeta.Vtx[] fichaSombraV; private float fichaSombraK; private double fichaSombraMs; private SkiaSharp.SKBitmap fichaSombraDe;

        // g2629 (FichaQuad): la orilla oscura de las letras que tienen detras el sol o la luna. Son las mismas letras en negro, cuatro veces, corridas un poco, y solo
        // alrededor del astro (se apaga a tres radios): el resto de la ficha se ve como siempre. Entra en un tercio de segundo
        private void RocolaOsFichaSombra(int s, float x, float y, SkiaSharp.SKBitmap b, float alfa)
        {
            if (!RocolaOs.Activo || !ReferenceEquals(b, atrCuadro.Ficha)) return;
            float[] c;
            if (!RocolaOsVivaCu.Cortes.TryGetValue(b, out c)) return;   // (c[2]: donde acaban el letrero, el nombre y el artista; las pastillas ya llevan su fondo)
            double ms = AhoraMs(), dt = Math.Max(0.0, Math.Min(100.0, ms - fichaSombraMs)); fichaSombraMs = ms;
            if (!ReferenceEquals(fichaSombraDe, b)) { fichaSombraDe = b; fichaSombraK = 0f; }
            fichaSombraK += (1f - fichaSombraK) * (float)(1.0 - Math.Exp(-dt / 120.0));
            float x1 = x + b.Width, y1 = y + Math.Min(b.Height, c[2]), d = Math.Max(1f, Height / 512f);
            int n = 0;
            for (int i = 0; i < 2; i++)   // 0 la luna, 1 el sol
            {
                float r = RocolaOsClimaLuces.AR[i], ax = RocolaOsClimaLuces.AX[i], ay = RocolaOsClimaLuces.AY[i];
                float fuerza = Math.Min(1f, RocolaOsClimaLuces.AA[i] * 2f) * fichaSombraK * alfa * .5f;
                if (fuerza < .01f || r <= 0f || ax + 3f * r <= x || ax - 3f * r >= x1 || ay + 3f * r <= y || ay - 3f * r >= y1) continue;
                if (fichaSombraV == null) fichaSombraV = new Tarjeta.Vtx[2 * 9 * 4 * 6];
                for (int k = 0; k < 4; k++)
                {
                    float ox = (k & 1) == 0 ? -d : d, oy = (k & 2) == 0 ? -d * .5f : d * 1.5f;
                    for (int j = 0; j < 9; j++)
                    {
                        float qx0 = Math.Max(x, Math.Min(x1, ax + FichaSombraEn(j % 3) * r)), qx1 = Math.Max(x, Math.Min(x1, ax + FichaSombraEn(j % 3 + 1) * r));
                        float qy0 = Math.Max(y, Math.Min(y1, ay + FichaSombraEn(j / 3) * r)), qy1 = Math.Max(y, Math.Min(y1, ay + FichaSombraEn(j / 3 + 1) * r));
                        if (qx1 - qx0 < .01f || qy1 - qy0 < .01f) continue;
                        float ku = vitTexU[s] / b.Width, kv = vitTexV[s] / b.Height; int o = n * 6;
                        QuadUV(fichaSombraV, o, qx0 + ox, qy0 + oy, qx1 + ox, qy1 + oy, (qx0 - x) * ku, (qy0 - y) * kv, (qx1 - x) * ku, (qy1 - y) * kv, 0u);
                        float ix0 = FichaSombraCerca(qx0 - ax, r), ix1 = FichaSombraCerca(qx1 - ax, r), iy0 = FichaSombraCerca(qy0 - ay, r), iy1 = FichaSombraCerca(qy1 - ay, r);
                        uint a00 = FichaSombraNegro(fuerza * ix0 * iy0), a10 = FichaSombraNegro(fuerza * ix1 * iy0), a11 = FichaSombraNegro(fuerza * ix1 * iy1), a01 = FichaSombraNegro(fuerza * ix0 * iy1);
                        fichaSombraV[o].Color = a00; fichaSombraV[o + 1].Color = a10; fichaSombraV[o + 2].Color = a11;   // (el orden de QuadUV)
                        fichaSombraV[o + 3].Color = a00; fichaSombraV[o + 4].Color = a11; fichaSombraV[o + 5].Color = a01;
                        n++;
                    }
                }
            }
            if (n > 0) stars.DrawTexturedBatch(vitTex[s], fichaSombraV, n * 2);
        }
        private static float FichaSombraEn(int i) { return i == 0 ? -3f : i == 1 ? -1.4f : i == 2 ? 1.4f : 3f; }   // donde se parte, en radios del astro
        private static float FichaSombraCerca(float d, float r) { return Math.Max(0f, Math.Min(1f, (3f - Math.Abs(d) / r) / 1.6f)); }
        private static uint FichaSombraNegro(float a) { return Alfa(a) & 0xFF000000u; }
    }
}
