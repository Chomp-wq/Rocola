// (la 59, buscador_59; maqueta r-buscador aprobada) EL BUSCADOR SIN ESCRIBIR NADA dice en grande que se puede escribir, en el sitio de
// las tarjetas. La letra solo se menciona si de verdad se puede buscar por un pedazo de ella.
using System;
using System.Drawing;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    public partial class Form1
    {
        private partial class SearchOverlay
        {
            private bool RocolaOsBus59Invita(SKCanvas g, AjusteLetra ajuste, RepartoBusca r, int dx, int dy)
            {
                if (!RocolaOsVista59.Buscador || ModoAtajo != null) return false;
                if (!string.IsNullOrEmpty(Query)) return RocolaOsBus59Nada(g, ajuste, r, dx, dy);
                float s = r.S;
                bool letra = RocolaOs.Encendida("letras_mp3") || RocolaOs.Encendida("busca_letra");
                string[] renglones = letra ? new[] { "de una canción, de un artista", "o un pedazo de la letra" } : new[] { "de una canción o de un artista" };
                float x = r.Resultados.X + dx, w = r.Resultados.Width, y = r.Resultados.Y + dy + Math.Max(8f, Math.Min(110f * s, r.Resultados.Height * .18f));
                float grande = Math.Max(20f, 35f * s), chica = Math.Max(14f, 21f * s);
                using (Rocola.Nativo.Letra a = Rocola.Nativo.Letra.EnPixeles(Letras.SinRemates, grande, true))
                using (Rocola.Nativo.Letra b = Rocola.Nativo.Letra.EnPixeles(Letras.SinRemates, chica, true))
                {
                    y = RocolaOsBus59Renglon(g, ajuste, "Escribe el nombre", a, Color.White, x, y, w) + 12f * s;
                    foreach (string t in renglones) y = RocolaOsBus59Renglon(g, ajuste, t, b, Color.FromArgb(204, 216, 247), x, y, w);
                    if (atajoRects.Count > 0) RocolaOsBus59Renglon(g, ajuste, "o elige un atajo de arriba", b, Color.FromArgb(204, 216, 247), x, y + 14f * s, w);
                }
                return true;
            }
            // escrito algo y no hay nada: «Sin resultados» en grande y debajo lo escrito (si es largo, con puntos)
            private bool RocolaOsBus59Nada(SKCanvas g, AjusteLetra ajuste, RepartoBusca r, int dx, int dy)
            {
                float s = r.S;
                float x = r.Resultados.X + dx, w = r.Resultados.Width, y = r.Resultados.Y + dy + Math.Max(8f, Math.Min(110f * s, r.Resultados.Height * .18f));
                using (Rocola.Nativo.Letra a = Rocola.Nativo.Letra.EnPixeles(Letras.SinRemates, Math.Max(20f, 35f * s), true))
                using (Rocola.Nativo.Letra b = Rocola.Nativo.Letra.EnPixeles(Letras.SinRemates, Math.Max(14f, 21f * s), true))
                {
                    y = RocolaOsBus59Renglon(g, ajuste, "Sin resultados", a, Color.White, x, y, w) + 12f * s;
                    string q = Query, t = "para «" + q + "»";
                    while (q.Length > 4 && TextoGdiPlus.Mide(t, b, ajuste, SizeF.Empty, null).Width > w - 24f * s) { q = q.Substring(0, RocolaOsCorte.Sano(q, q.Length - 1)); t = "para «" + q.TrimEnd() + "…»"; }
                    RocolaOsBus59Renglon(g, ajuste, t, b, Color.FromArgb(204, 216, 247), x, y, w);
                }
                return true;
            }
            private Rocola.Nativo.Letra rocolaOsInvita; private float rocolaOsInvitaPx;
            // la invitacion de la casilla vacia, un cuarto mas grande que la de XP
            private Rocola.Nativo.Letra RocolaOsBus59LetraInvita(float s, Rocola.Nativo.Letra xp)
            {
                if (!RocolaOs.Activo || !RocolaOsVista59.Buscador) return xp;
                float px = Math.Max(12.5f, 20f * s);
                if (rocolaOsInvita == null || rocolaOsInvitaPx != px) { rocolaOsInvita = Rocola.Nativo.Letra.EnPixeles(Letras.SinRemates, px, true); rocolaOsInvitaPx = px; }
                return rocolaOsInvita;
            }
            private static float RocolaOsBus59Renglon(SKCanvas g, AjusteLetra ajuste, string t, Rocola.Nativo.Letra f, Color c, float x, float y, float w)
            {
                float ancho = Math.Min(w, TextoGdiPlus.Mide(t, f, ajuste, SizeF.Empty, null).Width);
                RocolaOsTextoSombra(g, ajuste, t, f, c, x + (w - ancho) / 2f, y, ancho + 6f);
                return y + f.AltoRenglon * 1.1f;
            }
        }
    }
}
