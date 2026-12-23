// (la 59; «los detalles chicos importan») arreglos chicos de lo que se ve. Solo con Rocola OS; sin ella, la de XP.
using System;
using System.Collections.Generic;
using System.Drawing;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    public partial class Form1
    {
        // la guia, «Vuelve a los discos»: senala la leyenda del boton rojo de arriba (no la cancion)
        private RectangleF RocolaOsVolverRect()
        {
            if (helpBar != null && helpBar.Visible && panelSongs != null && panelSongs.Visible && helpBar.RocolaOsVolver.Width > 0f)
            { RectangleF r = helpBar.RocolaOsVolver; r.Offset(helpBar.Left, helpBar.Top); return r; }
            return CancionElegidaRect();
        }
        private partial class AlbumView
        {
            // el marco de la guia abraza tambien el nombre del disco (antes la raya de abajo lo cruzaba)
            internal Rectangle RocolaOsContornoConNombre()
            {
                Rectangle r = ContourScreenRect();
                if (r.Width <= 0 || !RocolaOs.Activo) return r;
                Rectangle area, lbl; Geometry(Width, Height, Selected, out area, out lbl);
                return lbl.Height > 0 ? Rectangle.Union(r, lbl) : r;
            }
        }
        // la ficha de la pared: con una o dos pedidas, las filas se completan con otras del disco, en su orden. El titulo solo dice
        // «LAS MAS PEDIDAS» si todas las que salen lo son.
        internal static List<int> RocolaOsFichaCompleta(List<int> top, int n, ref bool pedidas)
        {
            if (!RocolaOs.Activo) return top;
            for (int i = 0; i < n && top.Count < 3; i++) if (!top.Contains(i)) { top.Add(i); pedidas = false; }
            return top;
        }
        // el nombre de una cancion de la fila sin su numero de pista: solo si coincide con su lugar en el disco (la misma regla que dentro del disco)
        private static string RocolaOsNombreFila(PlayItem it, string titulo)
        {
            if (!RocolaOsVista59.Textos || it == null || it.Disc == null || it.Song == null || it.Disc.Tracks == null || string.IsNullOrEmpty(titulo) || !char.IsDigit(titulo[0])) return titulo;
            var ts = it.Disc.Tracks; int k = -1;
            var nombres = new string[ts.Count];
            for (int i = 0; i < ts.Count; i++)
            {
                nombres[i] = ts[i].Title ?? "";
                if (k < 0 && string.Equals(ts[i].Path, it.Song.Path, StringComparison.Ordinal)) k = i;
            }
            if (k < 0 || nombres[k] != titulo) return titulo;
            return RocolaOsD59.Limpia(nombres)[k];
        }
        // la duracion solo si el nombre cabe entero a su lado
        private static bool RocolaOsFichaCabe(string nombre, Rocola.Nativo.Letra f, AjusteLetra ajuste, float ancho, float minimo)
        {
            if (!RocolaOs.Activo) return ancho >= minimo;
            return TextoGdiPlus.Mide(nombre ?? "", f, ajuste, SizeF.Empty, null).Width <= ancho;
        }
        // el nombre de la cancion en la ficha: si no cabe, letra mas chica (hasta el 80 %) antes de los puntos
        private static void RocolaOsFichaFila(SKCanvas g, string nombre, Rocola.Nativo.Letra f, string fam, AjusteLetra ajuste, SKPaint br, RectangleF r, FormatoTexto fmt)
        {
            float w = RocolaOs.Activo ? TextoGdiPlus.Mide(nombre, f, ajuste, SizeF.Empty, null).Width : 0f;
            if (w <= r.Width) { TextoGdiPlus.Escribe(g, nombre, f, ajuste, br, r, fmt); return; }
            using (Rocola.Nativo.Letra chica = Rocola.Nativo.Letra.EnPixeles(fam, f.Px * Math.Max(.8f, r.Width / w * .99f), true))
                TextoGdiPlus.Escribe(g, nombre, chica, ajuste, br, r, fmt);
        }
    }
}
