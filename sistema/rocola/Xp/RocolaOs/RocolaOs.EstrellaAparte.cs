// (la 59, repaso) LA ESTRELLA Y LA LUNA SE HACEN A UN LADO donde estorban a la letra: en «Lo mas pedido de la semana» se atenuan (lo
// que dure la lista, con la misma entrada y salida suave de la pagina) y en el buscador vacio la estrella se apaga al pasar por
// «Escribe el nombre». Solo cambia la transparencia: su camino es el de siempre y no hay brincos. Sin ROCOLA_OS valen 1.
using System;
using System.Drawing;

namespace Rocola
{
    public partial class Form1
    {
        // lo que queda de la luz mientras esta la lista de la semana (1 fuera de ella, .22 con la lista entera). Va con viva_top, la clave
        // de esa pagina: apagada, la luna y la estrella salen como siempre
        internal static float RocolaOsTopVela()
        {
            Form1 r = RocolaOs.LaRocola;
            if (!RocolaOs.Activo || !RocolaOsViva.Top || r == null || !r.attractOn || !r.atrVivo) return 1f;
            float m = MezclaTop(GpuPanel.AhoraMs() - r.atrDesde, r.HayTopNoche());
            return 1f - .78f * m;
        }
        // el rectangulo del texto del buscador vacio, en puntos de la ventana
        internal bool RocolaOsTextoVacio(out RectangleF caja)
        {
            caja = RectangleF.Empty;
            return searchOpen && searchOverlay != null && searchOverlay.Nuevo && searchOverlay.RocolaOsBusTextoCaja(out caja);
        }
        // la ficha del escaparate entera («EN ESTA ROCOLA», nombre y artista) (lo deja puesto AtraccionGpu.cs; Y < 0: no hay ficha)
        internal static float RocolaOsRotuloX, RocolaOsRotuloY = -1f, RocolaOsRotuloW, RocolaOsRotuloH;
        // con el disco abierto: la estrella tambien se apaga sobre la cabecera del disco y sobre el renglon de la pagina; en el escaparate, sobre la ficha
        internal float RocolaOsEstrellaDeDisco(float v, float cx, float cy, float radio)
        {
            if (attractOn) { if (RocolaOsRotuloY >= 0f) v = Math.Min(v, RocolaOsLejosDe(new RectangleF(RocolaOsRotuloX, RocolaOsRotuloY, RocolaOsRotuloW, RocolaOsRotuloH), cx, cy, radio)); return v; }
            if (searchOpen || panelSongs == null || !panelSongs.Visible || songList == null) return v;
            float k = Math.Max(.78f, Math.Min(1.4f, ClientSize.Height / 1024f));
            float izq = panelSongs.Left + songList.Left - 26f;
            if (izq > 60f) v = Math.Min(v, RocolaOsLejosDe(new RectangleF(20f, 70f * k, izq - 20f, 160f * k), cx, cy, radio));
            if (songPager != null && songPager.Visible)
                v = Math.Min(v, RocolaOsLejosDe(new RectangleF(panelSongs.Left + songPager.Bounds.X, panelSongs.Top + songPager.Bounds.Y, songPager.Bounds.Width, songPager.Bounds.Height), cx, cy, radio));
            return v;
        }
        // 0 con el centro de la estrella sobre la caja (o casi), 1 lejos; en medio, suave
        internal static float RocolaOsLejosDe(RectangleF caja, float cx, float cy, float radio)
        {
            float dx = Math.Max(0f, Math.Max(caja.Left - cx, cx - caja.Right));
            float dy = Math.Max(0f, Math.Max(caja.Top - cy, cy - caja.Bottom));
            float k = ((float)Math.Sqrt(dx * dx + dy * dy) - radio * .6f) / Math.Max(1f, radio * 1.2f);
            k = Math.Max(0f, Math.Min(1f, k));
            return k * k * (3f - 2f * k);
        }

        private partial class SearchOverlay
        {
            // lo que ocupan los renglones de RocolaOsBus59Invita (mismas cuentas), en puntos de la ventana
            internal bool RocolaOsBusTextoCaja(out RectangleF caja)
            {
                caja = RectangleF.Empty;
                if (!RocolaOsVista59.Buscador || ModoAtajo != null || !string.IsNullOrEmpty(Query)) return false;
                RepartoBusca r = AseguraReparto();
                float s = r.S, y = r.Resultados.Y + Math.Max(8f, Math.Min(110f * s, r.Resultados.Height * .18f));
                float ancho = Math.Min(r.Resultados.Width, 400f * s), alto = Math.Max(110f, 130f * s) + (atajoRects.Count > 0 ? 45f * s : 0f);
                caja = new RectangleF(Left + r.Resultados.X + (r.Resultados.Width - ancho) / 2f, Top + y, ancho, alto);
                return true;
            }
        }
    }

    internal sealed partial class GpuPanel
    {
        // g2160 (Codigo/LunaGpu.cs, la estrella): cuanto se ve en este cuadro; lo mismo lee su color (RocolaOsLetraEstrellaColor)
        internal static float RocolaOsEstrellaVela = 1f;
        private float RocolaOsEstrellaAparte(float cx, float cy, float radio)
        {
            float v = Form1.RocolaOsTopVela();
            Form1 r = RocolaOs.LaRocola; RectangleF caja;
            if (RocolaOs.Activo && r != null && r.RocolaOsTextoVacio(out caja)) v = Math.Min(v, Form1.RocolaOsLejosDe(caja, cx, cy, radio));
            if (RocolaOs.Activo && r != null) v = r.RocolaOsEstrellaDeDisco(v, cx, cy, radio);
            RocolaOsEstrellaVela = v;
            return v;
        }
    }
}
