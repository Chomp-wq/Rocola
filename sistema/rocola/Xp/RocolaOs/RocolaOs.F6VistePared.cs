// LAS FECHAS NUEVAS, VESTIR LA PARED Y A LA ESTRELLA: lo que cuelga de las letras, cada portada, el marco del disco elegido y su adorno, y el gorro (la estrella
// ayudante sigue SIN CARA: es un gorro sobre su punta de arriba). La pared va antes de la imagen de la interfaz: BUSCAR, AYUDA y las letras quedan encima.
#if ROCOLA_GPU
using System;
using System.Drawing;
using Rocola.Nativo;

namespace Rocola
{
    internal sealed partial class GpuPanel
    {
        internal void RocolaOsF6Pared()
        {
            if (sceneMode != 1 || !ShowAlbum || stars == null || WallOpacity <= .01f) return;
            try
            {
                float k = RocolaOsF6Vista.K, ui = SceneAlpha() * PaletteAlpha() * ControlsOpacity * AtrUiAlfa;
                RocolaOsF6Vista.Abre(); int habia = RocolaOsF6.EnPantalla(RocolaOsF6.normal);      // (mientras «ahora suena» se abre, la pared sigue con lo suyo)
                // lo que cuelga de BUSCAR y AYUDA (hasta donde empiezan las letras) y de las letras
                Rectangle bu = Rectangle.Empty, ay = Rectangle.Empty, le = Rectangle.Empty; Form1 fo = RocolaOs.LaRocola;
                if (ui > .01f && fo != null && fo.RocolaOsF6Navega(out bu, out ay, out le))
                {
                    double hueco = le.Height > 0 ? (le.Top - bu.Bottom) / k : 1e9;
                    if (bu.Height > 0) RocolaOsF6Ropa.Pon(RocolaOsF6.boton, bu.X, bu.Y, bu.Width, bu.Height, 14f * k, ui, RocolaOsF6Ropa.Abajo, 0, hueco);
                    if (ay.Height > 0) RocolaOsF6Ropa.Pon(RocolaOsF6.boton, ay.X, ay.Y, ay.Width, ay.Height, 14f * k, ui, RocolaOsF6Ropa.Abajo, 0, hueco);
                    if (le.Height > 0) RocolaOsF6Ropa.Pon(RocolaOsF6.letras, le.X, le.Y, le.Width, le.Height, 12f * k, ui, RocolaOsF6Ropa.Abajo);
                }
                for (int i = 0; i < gridN; i++)
                {
                    if (gridTex[i] == IntPtr.Zero && !(gridBuf[i].Direct && nativeGridTex[i] != IntPtr.Zero)) continue;
                    GpuGridCell c = gridBuf[i];
                    if (c.X + c.W <= 0f || c.X >= Width || c.CoverRect.Width < 20f) continue;
                    if (RocolaOsVivaTapada(ref c, vivaCs)) continue;                         // la del cubo elegido (y la que lo acaba de soltar): su marco lleva lo suyo
                    if (c.Sel && !RocolaOsViva.Cubos) continue;
                    Rectangle f = StaticFace(new RectangleF(0, 0, c.CoverRect.Width, c.CoverRect.Height));
                    RocolaOsF6Ropa.Pon(RocolaOsF6.casilla, c.CoverRect.X + f.X, c.CoverRect.Y + f.Y, f.Width, f.Height, 0f, c.A * WallOpacity);
                }
                RocolaOsF6Marco(k, le);
                double al = RocolaOsF6.al, q = RocolaOsF6.Peso(RocolaOsF6.normal) * Math.Min(1f, WallOpacity);
                if (q > .004) { RocolaOsF6.al = al * q; RocolaOsF6.Fecha.Delante(); RocolaOsF6.al = al; }     // (no DelanteDe: el adorno del disco elegido ya lo puso el marco)
                RocolaOsF6.EnPantalla(habia); RocolaOsF6Vista.Cierra(this);
            }
            catch (Exception ex) { RocolaOsF6Vista.Falla("vestir la pared", ex); }
        }
        // el marco del disco elegido, por donde va (contourQuad: la rocola lo acaba de poner, tambien cuando viaja de un disco a otro), y su adorno de la esquina
        private const double TituloEntra = 26;
        private void RocolaOsF6Marco(float k, Rectangle letras)
        {
            if (contourTex == IntPtr.Zero || GetContourRect == null || WallOpacity * 255f < 1f) return;
            Rectangle r = GetContourRect(); if (r.Width <= 0 || r.Height <= 0) return;
            float x0 = contourQuad[0].X + .5f, y0 = contourQuad[0].Y + .5f, x1 = contourQuad[2].X + .5f, y1 = contourQuad[2].Y + .5f;
            if (x1 - x0 < 20f || y1 - y0 < 20f) return;
            // el primer renglon queda pegado a las letras: ahi lo de arriba se baja, para no tapar cuantos discos tiene cada letra
            double sube = letras.Height > 0 && y0 < letras.Bottom + 30f * k ? (y0 - letras.Bottom) / k + 6 : 1e9;
            // y del segundo en adelante, el titulo del disco de arriba llega hasta el marco: la orilla va debajo de sus letras, dentro del vidrio (de camino a otro
            // renglon se va soltando poco a poco: no brinca)
            for (int i = 0; i < gridN; i++)
            {
                if (x1 < gridBuf[i].X || x0 > gridBuf[i].X + gridBuf[i].W) continue;   // (alguno de los de arriba: tambien al ir de una columna a otra)
                double d = (gridBuf[i].Y + gridBuf[i].H - y0) / k - 4, s = d <= TituloEntra ? -d : (d - TituloEntra) * 2 - TituloEntra; if (s >= 30) continue;
                s += (30 - s) * (1 - Math.Max(0f, Math.Min(1f, gridBuf[i].A))); if (s < sube) sube = s;
            }
            RocolaOsF6.marcoBaja = 0;     // (lo pone quien la baje: Pon o Tira)
            RocolaOsF6Ropa.Pon(RocolaOsF6.marco, x0, y0, x1 - x0, y1 - y0, 13f * k, WallOpacity, RocolaOsF6Ropa.Todo, sube);
            double al = RocolaOsF6.al; RocolaOsF6.al = al * Math.Min(1f, WallOpacity);
            // en la primera columna el marco va pegado a la orilla de la pantalla: el adorno de su esquina se corre hacia adentro (salia cortado a la mitad)
            // y si la orilla bajo, el baja con ella: la paloma, la nota, la vela y el sombrero van parados encima (y tapaban las primeras letras de ese titulo)
            RocolaOsF6.Fecha.Elegido(Math.Max(x0 / k, 26), y0 / k + RocolaOsF6.marcoBaja, RocolaOsF6.Hace(RocolaOsF6.mueve)); RocolaOsF6.al = al;
        }

        // ---------------------------------------------------------------- EL GORRO, sobre la punta de arriba de la estrella (e3px[0], e3py[0]: recien proyectada).
        // estira y pie: lo que la ayuda la alarga o la aplasta desde sus pies
        private void RocolaOsF6PonGorro(float cx, float cy, float r, double yaw, uint alfa, float estira, float pie)
        {
            if (!RocolaOsF6Ropa.Hay || RocolaOsF6.Fecha.gorro == null || alfa < 8 || r < 8f) return;
            try
            {
                double k = RocolaOsF6Vista.K, px = e3px[0], py = e3py[0], incl = Math.Atan2(px - cx, cy - py), al = RocolaOsF6.al, y = cy, R = r;
                if (Math.Abs(estira) >= .0005f) { double s = Math.Max(-.35f, Math.Min(.35f, estira)); y = pie + (cy - pie) * (1 + s); R = r * (1 + s * .25); }
                RocolaOsF6Vista.Abre(); RocolaOsF6.al = al * Math.Min(1.0, alfa / 255.0);
                RocolaOsF6.Gorro(cx / k, y / k, R / k, yaw, incl); RocolaOsF6.al = al;
                RocolaOsF6Vista.Cierra(this);
            }
            catch (Exception ex) { RocolaOsF6Vista.Falla("el gorro de la estrella", ex); }
        }
    }

    public partial class Form1
    {
        // BUSCAR, AYUDA y las letras, donde de verdad se ven (las mismas condiciones que RocolaOsVidrioPastillas); vacio lo que no
        internal bool RocolaOsF6Navega(out Rectangle busca, out Rectangle ayuda, out Rectangle letras)
        {
            busca = ayuda = letras = Rectangle.Empty;
            if (searchOpen || (panelSongs != null && panelSongs.Visible) || attractOn || videoFull || configMode) return false;
            if (buscaView != null && buscaView.Visible) busca = buscaView.Bounds;
            if (ayudaView != null && ayudaView.Visible) ayuda = ayudaView.Bounds;
            if (letterBar != null && letterBar.Visible && !RocolaOsParedSinCasillas()) letras = letterBar.Bounds;
            return true;
        }
        // el hueco entre la palabra y el boton rojo de BUSCAR (0) y AYUDA (1), con las cuentas de su dibujo (RenderContent). Se mide una vez por tamano: medir letras pide memoria
        private readonly int[] f6HuecoDe = new int[4]; private readonly float[] f6Hueco = new float[4]; private bool f6HuecoRojo;
        internal void RocolaOsF6Hueco(bool ayuda, Rectangle q, float k)
        {
            int i = ayuda ? 1 : 0, w = q.Width, h = q.Height; bool rojo = RocolaOsRojoSolo.Va, sola = ayuda && ayudaView != null && ayudaView.Compacta;
            if (rojo != f6HuecoRojo) { f6HuecoRojo = rojo; f6HuecoDe[0] = f6HuecoDe[2] = 0; }
            int de = sola ? -w : w;
            if (f6HuecoDe[i * 2] != de || f6HuecoDe[i * 2 + 1] != h)
            {
                f6HuecoDe[i * 2] = de; f6HuecoDe[i * 2 + 1] = h;
                int d = Math.Max(12, Math.Min(30, (int)(h * .52f))); float letra;
                using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPuntos(Letras.SinRemates, Math.Max(8f, h * .30f), true))
                    letra = sola ? 0f : TextoGdiPlus.Mide(ayuda ? "AYUDA" : "BUSCAR", f, ayuda ? AjusteLetra.Suave : AjusteLetra.ClearTypeAjustada, new SizeF(0, 0), null).Width;
                float libre = (sola ? 6 : 12) + RocolaOsRojoSolo.Corre(d), todo = (int)(d * 1.15f) + (sola ? 0 : 8 + letra) + libre + d, x0 = 11 + RocolaOsRojoSolo.Centra(w, todo);
                f6Hueco[i * 2] = w - (x0 + todo - d - libre * .5f); f6Hueco[i * 2 + 1] = libre;
            }
            RocolaOsF6.huecoX = f6Hueco[i * 2] / k; RocolaOsF6.huecoW = f6Hueco[i * 2 + 1] / k;
        }
        // hasta donde bajan las letras de «ANTERIOR · PAGINA 1 / 2 · SIGUIENTE», encima de la lista del disco (0 si el disco es de una sola pagina)
        internal float RocolaOsF6HojasAbajo()
        {
            if (panelSongs == null || !panelSongs.Visible || songPager == null || !songPager.Visible) return 0f;
            Rectangle r = songPager.Bounds; float letra = Math.Max(12f, Math.Min(20f, r.Height * .43f));
            return panelSongs.Top + r.Top + r.Height * .5f + letra * .46f;
        }
        // el renglon del artista y el genero en la franja de abajo: hasta donde llega y hasta donde bajan sus letras. Se apunta al dibujar la franja (una vez por imagen:
        // medir letras pide memoria), con las mismas cuentas que lo pintan
        private float f6ArtHasta, f6ArtBajo;
        internal void RocolaOsF6ApuntaArtista()
        {
            if (lblNow == null || lblNow.Font == null) return;
            try { RocolaOsF6.ocupada = !CajaSiguienteCompacto().IsEmpty; f6ArtHasta = FinRenglonArtista(); f6ArtBajo = lblNow.Top + BajaArtistaLejos() + lblNow.Height * .5f + 8f; } catch { f6ArtBajo = 0f; }     // (se dibuja la franja: que no se quede a medias)
        }
        internal bool RocolaOsF6Artista(out float hasta, out float bajo) { hasta = f6ArtHasta; bajo = f6ArtBajo; return bajo > 0f; }
        // «En cola» y «Creditos»
        internal bool RocolaOsF6Franja(out Rectangle cola, out Rectangle cred)
        {
            cola = cred = Rectangle.Empty;
            if (attractOn || videoFull || configMode) return false;
            if (pastCola != null && pastCola.Visible) cola = pastCola.Bounds;
            if (pastCred != null && pastCred.Visible) cred = pastCred.Bounds;
            return true;
        }
    }
}
#endif
