// EL BUSCADOR NUEVO, UNA TECLA SIN REHACER NI RESUBIR TODA LA IMAGEN QUIETA (2-12-2026, paquete R de las mejoras; REDISENO_BUSCADOR/PROPUESTA.md, «Mas ligero»).
// El panel de sugerencias entra en la firma de la imagen quieta del buscador (g690): cada tecla que cambia el panel rehacia ENTERA esa imagen (se borraba entera, se
// dibujaban otra vez los atajos, las ~45 teclas y las ayudas, que no cambian al teclear) y se subia entera a la tarjeta (3 MB a 1024x768, 7,4 MB a 1920x1080).
// Ahora, si lo unico que cambio desde la hornada anterior es el panel (mismo tamano, mismo color, mismos atajos, sin aviso flotante ni linea «Resultados de»), la imagen
// que ya estaba se deja como esta y solo se borra y se rehace el trozo del panel:
//   - g698 (EnsureUiOverlay, el borrado): en vez de borrar toda la imagen, recorta el lienzo al trozo del panel y borra solo ese; RenderContent dibuja lo de siempre
//     (atajos, teclas, ayudas, panel) pero lo de fuera del recorte no pinta nada: queda lo que ya habia, que es lo que habria dado dibujarlo otra vez. Dentro del recorte
//     el resultado es el mismo que sobre una imagen vacia (se borra y se dibuja en el mismo orden), asi que los bytes son los MISMOS;
//   - g699 (UiCambioDesde): a la tarjeta se le dice que solo cambio ese trozo y solo se sube ese trozo (el mecanismo de BuscadorLigeroGpu.cs).
// El trozo es el panel con un respiro de 2 puntos: no pasa por ninguna tecla ni ayuda (un recorte que cortara una forma redondeada dejaria sus bordes suavizados apenas distintos).
// Cualquier otra cosa (la primera hornada, otra medida o color, otros atajos, un aviso, la linea «Resultados de», un renglon del panel elegido -su resplandor pasa por encima de las
// teclas-, una imagen que ya no es la ultima que hizo el buscador, o un fallo a medias) rehace todo como siempre.
// LA LINEA «Resultados de «…» (escribiste «…»)» (version 53, B14 de PLAN_53_MEMORIA.md): con ella puesta (o quitada) cada tecla rehacia ENTERA la imagen quieta (5 MB
// a 1280x1024) y la subia entera. Ahora la linea tiene su propio trozo: la franja entre los atajos y las tarjetas (encima de las tarjetas, del ancho de los resultados),
// con su respiro de 2 puntos; la hornada borra y rehace la franja de la linea (con su propio recorte rectangular: con un recorte de dos rectangulos juntos, Skia suaviza
// los bordes redondeados de los renglones del panel un punto distinto -se vio con la comparacion: hasta 1 de 255 en las esquinas-), y despues el trozo del panel como
// siempre; la tarjeta sube los dos (g964 en BuscadorLigeroGpu.cs, RocolaOs.BuscadorLigero53.cs). Mismos bytes: se comprueba igual, con ROCOLA_SUG_COMPARA=1.
// ROCOLA_SUG_SIN_LINEA=1 deja lo de antes (la linea rehace todo).
// PARA LAS PRUEBAS: ROCOLA_SUG_COMPARA=1 hace ademas, en cada hornada, la imagen entera de siempre en un mapa aparte, la compara byte a byte con la que quedo de verdad en la
// hornada siguiente y apunta las diferencias y lo que costo (de CPU con ROCOLA_SUG_CPU=1) rehacer todo y rehacer solo el panel; ROCOLA_SUG_SIN_PARCIAL=1 apaga todo esto
// (EnsureUiOverlay corre como en XP).
#if ROCOLA_GPU
using System;
using System.Drawing;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    public partial class Form1
    {
        private SKBitmap sugQMapa;                      // la imagen de la interfaz que dejo la ultima hornada del buscador nuevo
        private long sugQVer = -9, sugQClave;           // la version de uiOverlay ANTES de esa hornada y la clave de lo que no es el panel
        private bool sugQLinea, sugQToast, sugQSel;     // si esa hornada llevaba la linea «Resultados de», el aviso o un renglon del panel elegido (su resplandor pasa por encima de las teclas)
        private bool sugQParcial; private int sugQVerZona = -9; private Rectangle sugQZona;   // esta hornada fue solo del panel: su trozo y la version que dio
        private Rectangle sugQZonaLinea;   // (53, B14) y el trozo de la linea «Resultados de», si iba (vacio si no)
        private static readonly bool sugQSinLinea = Environment.GetEnvironmentVariable("ROCOLA_SUG_SIN_LINEA") == "1";
        // (pruebas)
        private SKBitmap sugQRef; private long sugQRefVer = -9; private bool sugQRefParcial;

        // g698: true = ya se borro lo que hay que borrar (solo el trozo del panel) y RenderContent sigue con el recorte puesto; false = que borre todo como siempre
        internal bool RocolaOsSugLimpia(SKCanvas g)
        {
            sugQParcial = false;
            if (!searchOpen || searchOverlay == null || uiOverlay == null || !searchOverlay.Nuevo || !RocolaOsSugerencias.Activa || RocolaOsSugerencias.SinParcial)
            { sugQMapa = null; return false; }
            RocolaOsSugComparaPendiente();
            long clave; Rectangle zona, zonaLinea; bool linea, sel;
            if (!searchOverlay.RocolaOsQuietoDatos(uiOverlay.Width, uiOverlay.Height, out clave, out zona, out linea, out sel, out zonaLinea)) { sugQMapa = null; return false; }
            bool toast = searchOverlay.ToastOn;
            bool conLinea = linea || sugQLinea;   // (53) la linea va o iba: su franja se rehace tambien
            bool posible = ReferenceEquals(sugQMapa, uiOverlay) && sugQVer + 1 == uiOverlayVer && sugQClave == clave && !toast && !sugQToast && !sel && !sugQSel
                && (!conLinea || (!sugQSinLinea && !zonaLinea.IsEmpty && !zonaLinea.IntersectsWith(zona)));
            Rectangle extra = posible && conLinea ? zonaLinea : Rectangle.Empty;
            if (RocolaOsSugerencias.Compara) RocolaOsSugReferencia(posible, zona, extra);
            // lo que dira la proxima hornada de esta (la version de uiOverlay sube en uno al acabar bien esta)
            sugQMapa = uiOverlay; sugQVer = uiOverlayVer; sugQClave = clave; sugQLinea = linea; sugQToast = toast; sugQSel = sel;
            if (!posible) { RocolaOsSugerencias.CuentaHornada(false, 0, uiOverlay.Width * uiOverlay.Height); return false; }
            if (!extra.IsEmpty) RocolaOsSugPasada(g, extra);   // (53) la franja de la linea, borrada y rehecha con su propio recorte
            g.Save();   // (queda puesto hasta que se suelte el lienzo: lo demas de esta hornada solo pinta dentro del trozo)
            g.ClipRect(new SKRect(zona.Left, zona.Top, zona.Right, zona.Bottom), SKClipOperation.Intersect, false);
            g.Clear(Color.Transparent.Sk());
            sugQParcial = true; sugQZona = zona; sugQZonaLinea = extra; sugQVerZona = uiOverlayVer + 1;
            RocolaOsSugerencias.CuentaHornada(true, zona.Width * zona.Height + extra.Width * extra.Height, uiOverlay.Width * uiOverlay.Height);
            return true;
        }

        // g699: el trozo que cambio desde la version `desde` si la hornada que la hizo fue solo del panel (y, si iba, el de la linea «Resultados de»: lo sube g964)
        internal bool RocolaOsSugSubida(int desde, out Rectangle zona)
        {
            zona = Rectangle.Empty; rocolaOsUiExtra = Rectangle.Empty;
            if (!sugQParcial || sugQVerZona != uiOverlayVer || desde != uiOverlayVer - 1) return false;
            zona = sugQZona; rocolaOsUiExtra = sugQZonaLinea;
            return true;
        }
        // (53) un trozo entero de la imagen quieta: recortar a el, borrarlo y dibujar todo lo del buscador (lo de fuera del recorte no pinta), como hace EnsureUiOverlay
        private void RocolaOsSugPasada(SKCanvas c, Rectangle? zona)
        {
            int s0 = c.Save();
            if (zona.HasValue) { Rectangle z = zona.Value; c.ClipRect(new SKRect(z.Left, z.Top, z.Right, z.Bottom), SKClipOperation.Intersect, false); }
            c.Clear(Color.Transparent.Sk());
            c.Translate(searchOverlay.Left, searchOverlay.Top);
            Filtro filtro = Filtro.Bilineal;
            searchOverlay.RenderContent(c, AjusteLetra.SuaveAjustada, false, ref filtro, false, SKMatrix.Identity, new Rectangle(0, 0, searchOverlay.Width, searchOverlay.Height), true);
            c.RestoreToCount(s0);
        }

        // el latido de la funcion: suelta lo guardado cuando el buscador ya no esta abierto y cierra la comparacion pendiente de las pruebas
        internal void RocolaOsSugSuelta()
        {
            RocolaOsSugComparaPendiente();
            if (!searchOpen) { sugQMapa = null; sugQParcial = false; if (sugQRef != null) { sugQRef.Dispose(); sugQRef = null; } }
        }

        // ---------- las pruebas ----------
        // la imagen entera de siempre (borrar todo y dibujar) en un mapa nuevo: lo que tiene que haber en uiOverlay al acabar la hornada; y, si la hornada va a ser parcial, lo que
        // cuesta rehacer solo el trozo sobre una copia de la hornada anterior (para compararlo con rehacer todo)
        private void RocolaOsSugReferencia(bool parcial, Rectangle zona, Rectangle extra)
        {
            SKBitmap nuevo = Mapas.Nuevo(uiOverlay.Width, uiOverlay.Height);
            long t0 = RocolaOsSugerencias.Ahora();
            RocolaOsSugRender(nuevo, null, Rectangle.Empty);
            RocolaOsSugerencias.MideComparado(true, t0);
            if (parcial && sugQRef != null && sugQRef.Width == nuevo.Width && sugQRef.Height == nuevo.Height)
            {
                using (SKBitmap copia = sugQRef.Copy())
                {
                    long t1 = RocolaOsSugerencias.Ahora();
                    RocolaOsSugRender(copia, zona, extra);
                    RocolaOsSugerencias.MideComparado(false, t1);
                    RocolaOsSugerencias.ApuntaSimulada(IgualesBytes(copia, nuevo));
                }
            }
            if (sugQRef != null) sugQRef.Dispose();
            sugQRef = nuevo; sugQRefVer = uiOverlayVer + 1; sugQRefParcial = parcial;
        }
        private static unsafe long IgualesBytes(SKBitmap a, SKBitmap b)
        {
            if (a.RowBytes != b.RowBytes || a.Height != b.Height) return -1;
            long dif = 0;
            ReadOnlySpan<byte> x = new ReadOnlySpan<byte>(a.GetPixels().ToPointer(), a.RowBytes * a.Height), y = new ReadOnlySpan<byte>(b.GetPixels().ToPointer(), b.RowBytes * b.Height);
            for (int i = 0; i < x.Length; i++) if (x[i] != y[i]) dif++;
            return dif;
        }
        // lo de EnsureUiOverlay para el buscador: borrar (todo, o el trozo) y RenderContent con la traslacion del buscador
        private void RocolaOsSugRender(SKBitmap destino, Rectangle? zona, Rectangle extra)
        {
            using (SKCanvas c = new SKCanvas(destino))
            {
                if (zona.HasValue && !extra.IsEmpty) RocolaOsSugPasada(c, extra);
                RocolaOsSugPasada(c, zona);
            }
        }
        // si la hornada que acaba de pasar dejo en uiOverlay lo mismo que la entera de siempre
        private unsafe void RocolaOsSugComparaPendiente()
        {
            if (sugQRef == null || sugQRefVer != uiOverlayVer) return;
            SKBitmap rf = sugQRef; sugQRefVer = -9;
            if (uiOverlay == null || !ReferenceEquals(sugQMapa, uiOverlay) || uiOverlay.Width != rf.Width || uiOverlay.Height != rf.Height || uiOverlay.RowBytes != rf.RowBytes)
            { RocolaOsSugerencias.ApuntaComparacion(-1, sugQRefParcial); return; }
            long dif = 0;
            ReadOnlySpan<byte> x = new ReadOnlySpan<byte>(uiOverlay.GetPixels().ToPointer(), uiOverlay.RowBytes * uiOverlay.Height), y = new ReadOnlySpan<byte>(rf.GetPixels().ToPointer(), rf.RowBytes * rf.Height);
            for (int i = 0; i < x.Length; i++) if (x[i] != y[i]) dif++;
            RocolaOsSugerencias.ApuntaComparacion(dif, sugQRefParcial);
            string vuelca = Environment.GetEnvironmentVariable("ROCOLA_SUG_VUELCA");
            if (dif > 0 && !string.IsNullOrEmpty(vuelca) && !System.IO.File.Exists(System.IO.Path.Combine(vuelca, "real.png")))
            {
                try
                {
                    System.IO.Directory.CreateDirectory(vuelca);
                    using (SKImage im = SKImage.FromBitmap(uiOverlay)) using (SKData d = im.Encode(SKEncodedImageFormat.Png, 100)) System.IO.File.WriteAllBytes(System.IO.Path.Combine(vuelca, "real.png"), d.ToArray());
                    using (SKImage im = SKImage.FromBitmap(rf)) using (SKData d = im.Encode(SKEncodedImageFormat.Png, 100)) System.IO.File.WriteAllBytes(System.IO.Path.Combine(vuelca, "ref.png"), d.ToArray());
                    RocolaOs.Apunta(RocolaOsSugerencias.Funcion, "vuelco de la primera diferencia en " + vuelca + " (" + dif + " bytes)");
                }
                catch { }
            }
        }

        private partial class SearchOverlay
        {
            // lo que decide si se puede rehacer solo el panel: la clave de todo lo demas de la imagen (la firma sin el panel y donde esta y que tamano tiene), el trozo del panel en
            // la imagen de la interfaz (con lo que sobresale lo elegido y un respiro) y si esta la linea «Resultados de»
            internal bool RocolaOsQuietoDatos(int bw, int bh, out long clave, out Rectangle zonaEnLaImagen, out bool linea, out bool elegido, out Rectangle zonaLinea)
            {
                clave = 0; zonaEnLaImagen = Rectangle.Empty; linea = false; elegido = false; zonaLinea = Rectangle.Empty;
                if (Width < 60 || Height < 60 || bw < 8 || bh < 8) return false;
                RepartoBusca r = AseguraReparto();
                long h = SigBase;
                h = Mix(h, Width); h = Mix(h, Height); Color ac = Accent; h = Mix(h, ac.ToArgb()); h = Mix(h, atajosVer); h = Mix(h, RocolaOsBusVidrioClave());
                h = Mix(h, Left); h = Mix(h, Top); h = Mix(h, bw); h = Mix(h, bh); h = Mix(h, r.S.GetHashCode());
                h = RocolaOsF65FirmaFija(h);   // (la 65) los atajos que se ven son otros con los botones de filtro puestos: sin esto, al aparecer o quitarse, la fila se quedaba con los de antes
                clave = h == 0 ? 1 : h;
                Rectangle pn = SugPanel(r, SugK(r));
                // el trozo es el panel con un respiro de 2 puntos: NO pasa por ninguna tecla ni ayuda (hay 14 puntos hasta el teclado y 8 hasta las ayudas): si el recorte cortara una forma
                // redondeada, sus bordes suavizados saldrian apenas distintos que dibujada entera. Con un renglon elegido, su resplandor SI pasa por encima de las teclas de abajo: esa
                // hornada va entera (y la siguiente tambien, para quitar el resplandor)
                Rectangle z = Rectangle.Inflate(pn, 2, 2);
                z.Intersect(new Rectangle(0, 0, Width, Height));
                z.Offset(Left, Top);
                z.Intersect(new Rectangle(0, 0, bw, bh));
                zonaEnLaImagen = z;
                linea = RocolaOsSugLineaVisible();
                elegido = EnSug;
                // (53, B14) la franja de la linea «Resultados de» (DibujaSugCorr): sus renglones van de cy - h a cy + h (h, el mas alto de sus dos letras) y del principio de los
                // resultados hasta su ancho (con lo que le suma Renglon), con un respiro de 2 puntos
                // (23-12-2026) su altura es la de DibujaSugCorr: el letrero bajo a la mitad de la banda y la franja se habia quedado donde estaba antes; y por la derecha no llega a la
                // esquina redonda del recuadro (cortada por el recorte salian tres puntos distintos)
                float k = SugK(r); SugFuentes(k);
                float cy = r.Resultados.Y - Px(16, r.S), hl = Math.Max(sgCorr.AltoRenglon, sgCorrS.AltoRenglon);
                Rectangle zl = Rectangle.FromLTRB(r.Resultados.X - 2, (int)Math.Floor(cy - hl) - 2, r.Resultados.Right + 2, (int)Math.Ceiling(cy + hl) + 2);
                zl.Intersect(new Rectangle(0, 0, Width, Height));
                zl.Offset(Left, Top);
                zl.Intersect(new Rectangle(0, 0, bw, bh));
                zonaLinea = zl;
                return !z.IsEmpty;
            }
        }
    }
}
#endif
