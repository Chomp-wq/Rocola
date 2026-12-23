// (la 59, encargo USO; clave avisos_arriba; maqueta r-aviso) LOS AVISOS SIN TAPAR NADA. El de XP sale a la altura de la barra de letras y la
// tapa. Aqui: en la pared, arriba a la derecha, sobre el rotulo «LETRA B» (encima de la barra y sin tapar BUSCAR; en pantallas angostas cubre
// AYUDA mientras dura), con la letra ajustada y el renglon partido en dos si hace falta; en el buscador, en el hueco de la derecha; dentro de
// un disco, donde siempre. Dura 5 s. Se hornea una vez, como el de XP.
using System;
using System.Collections.Generic;
using System.Drawing;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    public partial class Form1
    {
        internal const int RocolaOsAvisoLargoMs = 5000, RocolaOsAvisoCortoMs = 2800;

        // g1887 (HorneaAviso, ya horneado y colocado como XP)
        private void RocolaOsAvisoAcomoda(TipoAviso tipo, string tit, string det, int borde)
        {
            bool va = RocolaOsUso.Avisos;
            AvisoMs = va ? RocolaOsAvisoLargoMs : RocolaOsAvisoCortoMs;
            SKBitmap portada = rocolaOsAvisoPortada; rocolaOsAvisoPortada = null;
            if (!va || attractOn || videoFull) return;
            try
            {
                // (con el letrero «Resultados de ...» a la vista, sobre el renglon de la busqueda: mas abajo lo tapaba)
                if (searchOpen) { aviso.Y = (float)Math.Round(ClientSize.Height * (searchOverlay != null && searchOverlay.RocolaOsSugLineaVisible() ? 26f : 104f) / 1024f); return; }
                if (panelSongs == null || panelSongs.Visible || letterBar == null || !letterBar.Visible || letterBar.Top < 40) return;
                int der = borde - 9;
                int izq = ayudaView != null && ayudaView.Visible ? ayudaView.Left + ayudaView.Width + 8 : ClientSize.Width / 2;
                // (un aviso corto, sin renglon abajo, cabe al lado de AYUDA sin pisarla)
                if (der - izq < (string.IsNullOrEmpty(det) ? 240 : 300) && ayudaView != null && ayudaView.Visible) izq = ayudaView.Left;
                SKBitmap bmp = RocolaOsAvisoAngosto(tipo, tit, det, der - izq, letterBar.Top - 2);
                if (avisoBmp != null) avisoBmp.Dispose();
                avisoBmp = bmp;
                if (portada != null) { rocolaOsFvPortada = portada; rocolaOsFvPortadaTit = tit; RocolaOsAvisoSobre(bmp, tit); rocolaOsAvisoPortada = null; }
                aviso.Bmp = bmp;
                aviso.X = der - bmp.Width; aviso.Y = Math.Max(1, (letterBar.Top - bmp.Height) / 2);
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsUso.F, "colocar el aviso", ex); }
        }

        // el aviso, con a lo mucho 'anchoMax' x 'altoMax': el renglon de abajo se parte por « · » si cabe en dos, y la letra baja si hace falta
        internal static SKBitmap RocolaOsAvisoAngosto(TipoAviso tipo, string titulo, string detalle, int anchoMax, int altoMax)
        {
            titulo = titulo ?? ""; detalle = detalle ?? "";
            string fam = Letras.Resuelve("Trebuchet MS");
            anchoMax = Math.Max(240, anchoMax);
            float pt = 14f, pd = 11.5f;
            while (true)
            {
                using (Rocola.Nativo.Letra ft = Rocola.Nativo.Letra.EnPuntos(fam, pt, true))
                using (Rocola.Nativo.Letra fd = Rocola.Nativo.Letra.EnPuntos(fam, pd, true))
                {
                    int hT = ft.AltoEntero, hD = fd.AltoEntero;
                    int lado = Math.Min(44, altoMax - 2 * (int)AvisoAire - 14);
                    int libre = anchoMax - (16 + lado + 14 + 14);
                    int renglonesCaben = Math.Max(0, (altoMax - 2 * (int)AvisoAire - hT - 6) / hD);
                    List<string> l = RocolaOsAvisoParte(detalle, fd, libre);
                    bool cabe = l.Count <= renglonesCaben && AnchoTexto(titulo, ft) <= libre;
                    foreach (string s in l) if (AnchoTexto(s, fd) > libre) cabe = false;
                    if (!cabe && pt > 11f) { pt -= .5f; pd = Math.Max(9f, pd - .5f); continue; }
                    while (l.Count > Math.Max(1, renglonesCaben)) l.RemoveAt(l.Count - 1);
                    if (renglonesCaben == 0) l.Clear();
                    int texto = AnchoTexto(titulo, ft); foreach (string s in l) texto = Math.Max(texto, AnchoTexto(s, fd));
                    int w = Math.Max(Math.Min(300, anchoMax), Math.Min(anchoMax, 16 + lado + 14 + texto + 22));
                    int h = Math.Max(Math.Min(56, altoMax), Math.Min(altoMax, hT + l.Count * hD + 14 + 2 * (int)AvisoAire));
                    SKBitmap bmp = Mapas.Nuevo(w, h);
                    PintaAviso(bmp, tipo, "", "", ft, fd);   // la caja y el icono de siempre
                    using (SKCanvas g = new SKCanvas(bmp))
                    using (SKPaint blanco = new SKPaint { Color = Color.White.Sk() })
                    using (SKPaint tenue = new SKPaint { Color = Color.FromArgb(214, 222, 245).Sk() })
                    {
                        float alto = h - 2 * AvisoAire - .5f;
                        float ic = Math.Min(44f, alto - 22f);
                        float x = AvisoAire + 16f + ic + 14f, wt = Math.Max(20f, w - x - 12f);
                        float y = AvisoAire + (alto - (hT + l.Count * hD)) * .5f - 1f;
                        FormatoTexto izq = new FormatoTexto(); izq.Banderas = BanderasTexto.SinPartir; izq.Corte = CorteTexto.PuntosPorLetra;
                        TextoGdiPlus.Escribe(g, titulo, ft, AjusteLetra.SuaveAjustada, blanco, new RectangleF(x, y, wt, hT + 2), izq);
                        for (int i = 0; i < l.Count; i++)
                            TextoGdiPlus.Escribe(g, l[i], fd, AjusteLetra.SuaveAjustada, tenue, new RectangleF(x, y + hT + i * hD, wt, hD + 2), izq);
                    }
                    return bmp;
                }
            }
        }

        private static List<string> RocolaOsAvisoParte(string detalle, Rocola.Nativo.Letra f, int libre)
        {
            List<string> l = new List<string>();
            if (string.IsNullOrEmpty(detalle)) return l;
            string[] trozos = detalle.Split(new[] { " · " }, StringSplitOptions.RemoveEmptyEntries);
            string linea = "";
            foreach (string t in trozos)
            {
                string junto = linea.Length == 0 ? t : linea + " · " + t;
                if (linea.Length > 0 && AnchoTexto(junto, f) > libre) { l.Add(linea); linea = t; }
                else linea = junto;
            }
            if (linea.Length > 0) l.Add(linea);
            return l;
        }
    }
}
