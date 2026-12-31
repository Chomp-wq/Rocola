// (la 59, disco_59; cliente-uso-10 y cliente-diseno-9) LAS INSTRUCCIONES DE LOS BOTONES, mas grandes y diciendo lo que hacen ahi:
// en la pared «Mover · Abrir · Menú» (con menu_rojo; sin el, «Volver») y dentro del disco «Mover · Poner esta canción · Regresar a
// los discos». En una pantalla angosta la pared se queda como estaba (BUSCAR empieza justo al lado).
using System;
using System.Drawing;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    public partial class Form1
    {
        private partial class HelpBar
        {
            internal Func<bool> EnDisco;   // lo pone el latido
            private Rocola.Nativo.Letra rocolaOsB59Letra; private float rocolaOsB59Px;
            internal RectangleF RocolaOsVolver;   // donde quedo «● Regresar a los discos» (coordenadas de la barra): lo senala la guia

            // (la pared angosta dibuja los de XP: con los botones nuevos dicen lo mismo que la ancha, que es mas corto)
            private static string RocolaOsB59Corto(string xp)
            {
                if (!RocolaOsVista59.Disco) return xp;
                return xp != "Volver" ? "Abrir" : RocolaOsB59Rojo(xp);
            }
            // en una pared del buscador el ROJO regresa (lo dice tambien su letrero): no «Menú»
            private static string RocolaOsB59Rojo(string xp)
            {
                Form1 f = RocolaOs.LaRocola;
                if (f != null && RocolaOsParedSinLetras(f.currentLetter)) return "Regresar";
                return RocolaOs.AjusteSiNo("menu_rojo") ? "Menú" : xp;
            }
            private static bool RocolaOsB59Grande(int alto, bool enDisco, bool justa) { return RocolaOsVista59.Disco && alto >= 44 && (enDisco || !justa); }
            private static float RocolaOsB59Tam(int alto, bool enDisco) { return enDisco ? Math.Max(17f, Math.Min(24f, alto * .36f)) : Math.Max(15f, Math.Min(20f, alto * .29f)); }
            private static string[] RocolaOsB59Textos(bool enDisco)
            {
                // (el disco abierto desde «No me acuerdo quien canta»: ROJO no lleva a los discos; la 70: ni el que se abrio desde el buscador, que regresa al buscador)
                Form1 f = RocolaOs.LaRocola;
                return enDisco ? new[] { "Mover", "Poner esta canción", f != null && (f.RocolaOsAdvEnSuDisco || (f.rocolaOsSpVueltaDisco != null && ReferenceEquals(f.currentAlbum, f.rocolaOsSpVueltaAlbum))) ? "Regresar" : "Regresar a los discos" }
                    : new[] { "Mover", "Abrir", RocolaOsB59Rojo("Volver") };
            }
            private static float RocolaOsB59Icono(int alto, bool enDisco) { return Math.Min(enDisco ? 32f : 27f, alto - 10); }

            // g1940 y g1941: lo que mide en la pared (el acomodo pone BUSCAR despues); 0 = como XP
            private static int RocolaOsB59Ancho(int alto, bool justa)
            {
                if (!RocolaOsB59Grande(alto, false, justa)) return 0;
                float d = RocolaOsB59Icono(alto, false), x = 2 + d + 4 + 8;
                using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(Letras.SinRemates, RocolaOsB59Tam(alto, false), true))
                {
                    int k = 0;
                    foreach (string t in RocolaOsB59Textos(false)) { x += (k > 0 ? d + 8 : 0) + TextoGdiPlus.Mide(t, f, AjusteLetra.DelSistema, SizeF.Empty, FormatoTexto.SinFormato).Width + (k < 2 ? 16f : 0f); k++; }
                }
                return (int)x + 6;
            }

            // g1942: true = ya se dibujo lo nuevo
            private bool RocolaOsB59Dibuja(SKCanvas g, AjusteLetra ajuste, bool copia, bool medio, bool forGpu)
            {
                bool enDisco = EnDisco != null && EnDisco();
                if (!RocolaOsB59Grande(Height, enDisco, Justa)) return false;
                bool suave = true;
                int cy = Height / 2;
                Color txt = Color.FromArgb(238, 242, 255);
                float d = RocolaOsB59Icono(Height, enDisco), px = RocolaOsB59Tam(Height, enDisco);
                if (rocolaOsB59Letra == null || rocolaOsB59Px != px) { rocolaOsB59Letra = Rocola.Nativo.Letra.EnPixeles(Letras.SinRemates, px, true); rocolaOsB59Px = px; }
                string[] t = RocolaOsB59Textos(enDisco);
                float grp = enDisco ? 30f : 16f, x = 2;
                StoreGlow(FMover, x, cy, d + 4);
                if (!forGpu) GlowAround(g, suave, ajuste, copia, medio, x, cy, d + 4, flash.Level(FMover), flash.Col(FMover));
                x = CtrlPad(g, suave, ajuste, copia, medio, x, cy, (int)d + 4);
                x = CtrlTxt(g, suave, ajuste, copia, medio, rocolaOsB59Letra, t[0], x + 8, cy, txt) + grp;
                StoreGlow(FEntrar, x, cy, d);
                if (!forGpu) GlowAround(g, suave, ajuste, copia, medio, x, cy, d, flash.Level(FEntrar), flash.Col(FEntrar));
                x = CtrlDot(g, suave, ajuste, copia, medio, x, cy, (int)d, GreenC);
                x = CtrlTxt(g, suave, ajuste, copia, medio, rocolaOsB59Letra, t[1], x + 8, cy, txt) + grp;
                StoreGlow(FVolver, x, cy, d);
                if (!forGpu) GlowAround(g, suave, ajuste, copia, medio, x, cy, d, flash.Level(FVolver), flash.Col(FVolver));
                float xr = x;
                x = CtrlDot(g, suave, ajuste, copia, medio, x, cy, (int)d, RedC);
                x = CtrlTxt(g, suave, ajuste, copia, medio, rocolaOsB59Letra, t[2], x + 8, cy, txt);
                RocolaOsVolver = enDisco ? new RectangleF(xr - 6f, cy - d / 2f - 6f, x - xr + 12f, d + 12f) : RectangleF.Empty;
                return true;
            }
        }
    }
}
