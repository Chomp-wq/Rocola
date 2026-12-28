// LAS FECHAS NUEVAS, VESTIR LO DEMAS: la lista del disco, los dos paneles del buscador, el escaparate (la portada que se mece y las pastillas de su ficha) y lo
// que pasa por delante. Siguen la entrada y la transparencia que la rocola ya lleva en cada cosa.
#if ROCOLA_GPU
using System;
using System.Drawing;
using System.Runtime.CompilerServices;
using SkiaSharp;

namespace Rocola
{
    internal sealed partial class GpuPanel
    {
        // ---------------------------------------------------------------- LA LISTA DEL DISCO (RocolaOsVpaPieza: encima de su vidrio y su raya, debajo de sus renglones)
        // El vidrio nuevo es v59[0]. No cuelga nada si su orilla de abajo queda junto a la franja.
        private void RocolaOsF6Lista()
        {
            if (!RocolaOsF6Ropa.Hay || sceneMode != 3 || v59N < 1) return;
            try
            {
                RocolaOsVidrio59.Panel p = v59[0]; float k = RocolaOsF6Vista.K; double hasta = (Height - uiBotH - (p.Y + p.H)) / k;
                Form1 fo = RocolaOs.LaRocola; float letras = fo == null ? 0f : fo.RocolaOsF6HojasAbajo(); double sube = letras > 0f && letras < p.Y ? Math.Max(5, (p.Y - letras) / k - 3) : 1e9;   // con varias paginas, sin llegar a «PAGINA 1 / 2»
                RocolaOsF6Vista.Abre(); RocolaOsF6.hojas = sube < 1e8;
                RocolaOsF6Ropa.Pon(RocolaOsF6.lista, p.X, p.Y, p.W, p.H, p.R, p.Alfa, RocolaOsF6Ropa.Todo, sube, hasta > 40 ? hasta - 12 : 0); RocolaOsF6.hojas = false;
                RocolaOsF6Vista.Cierra(this);
            }
            catch (Exception ex) { RocolaOsF6Vista.Falla("vestir la lista", ex); }
        }

        // ---------------------------------------------------------------- LOS PANELES DEL BUSCADOR y lo de atras de su campo (antes de la imagen: teclas y letras encima)
        private System.Drawing.PointF rotuloDonde;
        internal void RocolaOsF6Paneles()
        {
            if (v59BusN == 0 && !f6Win && sceneMode != 2) return;
            try
            {
                float k = RocolaOsF6Vista.K, ui = SceneAlpha() * PaletteAlpha() * ControlsOpacity * AtrUiAlfa;
                RocolaOsF6Vista.Abre();
                Form1 fo = RocolaOs.LaRocola; float atajos = fo == null ? -1e6f : fo.RocolaOsF6AtajosAbajo(); bool sug = fo != null && fo.RocolaOsF6HaySug;   // «Lo mas pedido hoy» casi toca los paneles: ahi la orilla va mas baja
                System.Drawing.PointF rotulo = default; bool hayRotulo = fo != null && fo.RocolaOsF6Rotulo(out rotulo); long ahora = Environment.TickCount64;
                double sinRotulo = RocolaOsF6Ropa.Rotulo(hayRotulo, ahora);
                if (v59BusN > 0)
                    for (int i = Math.Max(0, v59N - v59BusN); i < v59N; i++)
                    {
                        RocolaOsVidrio59.Panel p = v59[i]; double hasta = (Height - uiBotH - (p.Y + p.H)) / k;
                        if (hayRotulo) rotuloDonde = rotulo;   // (se recuerda donde iba: la esquina vuelve poco a poco en la misma caja)
                        RocolaOsVidrio59.Panel q = v59Bus[i - Math.Max(0, v59N - v59BusN)];   // la misma caja en su sitio: al abrirse y cerrarse la ventana se desliza, y el renglon va con ella
                        if (rotuloDonde.X >= q.X && rotuloDonde.X < q.X + q.W && rotuloDonde.Y >= q.Y && rotuloDonde.Y < q.Y + q.H) RocolaOsF6Ropa.EsquinaIzq = sinRotulo;
                        RocolaOsF6Ropa.Pon(RocolaOsF6.panel, p.X, p.Y, p.W, p.H, p.R, p.Alfa, RocolaOsF6Ropa.Todo, p.Y - atajos < 14f * k ? 6 : 1e9, hasta > 40 && !sug ? hasta - 12 : 0);
                        RocolaOsF6Ropa.EsquinaIzq = 1;
                    }
                RocolaOsF6Busca(ui, RocolaOsF6Ropa.Abajo | RocolaOsF6Ropa.Esquinas | RocolaOsF6Ropa.Suyo);
                RocolaOsF6Vista.Cierra(this, 1f, RocolaOsF6CorteVentana);
            }
            catch (Exception ex) { RocolaOsF6Vista.Falla("vestir el buscador", ex); }
        }

        // ---------------------------------------------------------------- EL ESCAPARATE: la portada (su caja, tambien mientras gira), las pastillas de la ficha y lo de delante
        internal void RocolaOsF6Atraccion()
        {
            if (sceneMode != 4 || !atrCuadro.Has) return;
            try
            {
                float k = RocolaOsF6Vista.K, esc = SceneAlpha() * ControlsOpacity; GpuAtraccion a = atrCuadro;
                RocolaOsF6Vista.Abre();
                if (vivaCs.Sel.Has && selTexA != IntPtr.Zero)
                {
                    float x = vivaCs.Sel.X, y = vivaCs.Sel.Y, w = vivaCs.Sel.W, h = vivaCs.Sel.H, al = (a.Vitrina ? Math.Max(a.VitrinaA, a.Top ? 1f : 0f) : 1f) * esc; double g = vivaCs.Sel.Angle;
                    if (RocolaOsViva.Cubos) RocolaOsVivaCu.Caja(ref x, ref y, ref w, ref h, g, Height);
                    float cara = RocolaOsViva.Cubos ? h : w * .70710678f, an = cara * (float)(Math.Abs(Math.Cos(g)) + Math.Abs(Math.Sin(g))), cx = x + w * .5f;
                    double av = RocolaOsF6.al; RocolaOsF6.al = av * Math.Min(1f, al);
                    RocolaOsF6.Cubo((cx - an * .5f) / k, y / k, an / k, h / k); RocolaOsF6.al = av;
                }
                else RocolaOsF6.cu = null;
                if (a.Vitrina && a.VitrinaA > .003f)
                {
                    if (atrSlotA >= 0 && a.Ficha != null) RocolaOsF6Ficha(a.Ficha, a.FichaX, a.FichaY, a.FichaAlfa * a.VitrinaA * esc, false);
                    if (atrSlotB >= 0 && a.FichaB != null) RocolaOsF6Ficha(a.FichaB, a.FichaX, a.FichaBY, a.FichaBAlfa * a.VitrinaA * esc, true);
                }
                RocolaOsF6.DelanteDe(RocolaOsF6.atraccion);
                RocolaOsF6Vista.Cierra(this);
            }
            catch (Exception ex) { RocolaOsF6Vista.Falla("vestir el escaparate", ex); }
        }
        private void RocolaOsF6Ficha(SKBitmap b, float x, float y, float alfa, bool entra)
        {
            RocolaOsF6Pastillas p; if (alfa <= .01f || !RocolaOsF6Pastillas.De.TryGetValue(b, out p)) return;
            if (entra && RocolaOsViva.Ficha)
            {
                float pa, dy; RocolaOsVivaCu.Parte((Form1.RocolaOsVivaFichaEnt - .5f) * (float)(Form1.VitrinaCiclo - Form1.VitrinaQuieto), 3, out pa, out dy);
                if (pa <= 0f) return; alfa *= pa; y += dy;
            }
            for (int i = 0; i < p.N; i++) RocolaOsF6Ropa.Pon(RocolaOsF6.pastilla, x + p.X[i], y + p.Y[i], p.W[i], p.H, p.H * .5f, alfa, RocolaOsF6Ropa.Arriba | RocolaOsF6Ropa.Suyo, 9);
        }

        internal bool RocolaOsF6TopLleno { get { return atrCuadro.Has && atrCuadro.Filas >= 5; } }      // «Lo mas pedido» con sus cinco renglones

        // ---------------------------------------------------------------- DELANTE, en «ahora suena» (debajo de la ficha y de los avisos)
        internal void RocolaOsF6Delante()
        {
            bool suena = RocolaOsF6.Peso(RocolaOsF6.extendido) > .004, sale = sceneMode != 4 && RocolaOsF6.Peso(RocolaOsF6.atraccion) > .004;     // (la atraccion, al irse: su capa ya no se pinta)
            if (!suena && !sale) return;
            try
            {
                RocolaOsF6Vista.Abre();
                if (sale) RocolaOsF6.DelanteDe(RocolaOsF6.atraccion);
                if (suena) RocolaOsF6.DelanteDe(RocolaOsF6.extendido);
                RocolaOsF6Vista.Cierra(this);
            }
            catch (Exception ex) { RocolaOsF6Vista.Falla("lo de delante", ex); }
        }
    }

    // donde quedaron las pastillas de una ficha del escaparate al hornearla (en puntos de esa imagen)
    internal sealed class RocolaOsF6Pastillas
    {
        internal static readonly ConditionalWeakTable<SKBitmap, RocolaOsF6Pastillas> De = new ConditionalWeakTable<SKBitmap, RocolaOsF6Pastillas>();
        internal readonly float[] X = new float[4], Y = new float[4], W = new float[4]; internal float H; internal int N;
        internal static void Apunta(SKBitmap b, float x, float y, float w, float h)
        {
            RocolaOsF6Pastillas p = De.GetOrCreateValue(b); if (p.N >= p.X.Length) return;
            p.X[p.N] = x; p.Y[p.N] = y; p.W[p.N] = w; p.H = h; p.N++;
        }
    }
}
#endif
