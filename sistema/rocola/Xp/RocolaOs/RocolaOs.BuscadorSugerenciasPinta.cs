// EL BUSCADOR NUEVO, DEBAJO DEL TECLADO: EL DIBUJO, LA ELECCION Y EL SUBRAYADO (encargo V; RocolaOs.BuscadorSugerencias.cs dice que es y como se llega).
// Es parte del buscador con portadas (SearchOverlay): usa su reparto, sus letras y sus pinceles. Los ganchos de Codigo/ (g690 a g697) solo llaman a lo de aqui.
//   - LA GEOMETRIA: el panel va del borde de abajo del teclado (14 px de respiro a 1024x768) a la franja de ayudas (8 px de respiro): 454 x 246 a 1024x768, como en la maqueta
//     (cabecera de 22, renglones de 40 con 4 de separacion). En otras medidas escala como el resto del buscador (s/0,8) pero sin pasar de lo que cabe en el hueco: a 1920x1080 el
//     hueco mide casi lo mismo que a 1024 (258 contra 250 px), asi que los cinco renglones se quedan casi del mismo tamano.
//   - EL RENGLON ELEGIDO brilla como una tecla elegida (el mismo resplandor, fondo y borde horneados: PegaQuieto) y va en la imagen quieta: moverse rehace esa imagen (una vez por
//     pulsacion: solo hay cinco renglones, a diferencia de recorrer el teclado). Mientras se esta en el panel la tecla elegida se esconde (SelRow = -1) y al salir vuelve a donde estaba.
//   - LO QUE QUEDA FUERA DE LA IMAGEN: nada animado, nada por cuadro.
#if ROCOLA_GPU
using System;
using System.Collections.Generic;
using System.Drawing;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    public partial class Form1
    {
        private partial class SearchOverlay
        {
            private SugModelo sugM;                       // el panel que se ve (puede ser el de la consulta anterior un instante, mientras el hilo de fondo contesta)
            internal bool EnSug;                          // la eleccion esta en el panel (y no en las teclas, los atajos ni las tarjetas)
            internal int SelSug;                          // el renglon elegido
            private int sugVolverFila, sugVolverCol;      // la tecla de donde se entro (SelRow vale -1 mientras se esta dentro)
            private string sugConsultaDeEntrada = "";     // la consulta con la que se entro: si cambia, se sale
            private bool sugIrAResultados;                // PONER escribio un nombre: la eleccion pasa a la primera tarjeta en cuanto hay tarjetas
            private Rocola.Nativo.Letra sgCab, sgTxt, sgDe, sgCorr, sgCorrS, sgVacio; private float sgK = -1f;

            // ------------------------------------------------------------------------------------------------------
            //  LA VERSION DEL PANEL (g690: entra en la firma de la imagen quieta) Y LO QUE SE VE AHORA
            // ------------------------------------------------------------------------------------------------------
            internal long RocolaOsSugVersion()
            {
                Form1 f = RocolaOs.LaRocola;
                if (f == null || !Nuevo || !RocolaOsSugerencias.Activa) { if (EnSug) SaleDeSug(); sugM = null; sugIrAResultados = false; return 0; }
                // la eleccion se movio por otro lado (el buscador se abrio de nuevo, un atajo, las tarjetas): ya no esta en el panel
                if (EnSug && (SelRow >= 0 || EnChips || FocusResults)) EnSug = false;
                string q = ModoAtajo != null ? "" : (Query ?? "").Trim();
                if (sugM != null && sugM.Juntas) sugM = juntasDebajo;   // (FV4, F21) el de debajo sigue su camino de siempre
                if (q.Length < RocolaOsFv3.SugMinLetras) sugM = f.RocolaOsSugSemanaAlDia(sugM);   // (la 55, FV3, F14) con el teclado facil, las sugerencias desde 2 letras
                else
                {
                    SugModelo m = RocolaOsSugHilo.Listo;
                    int gen = RocolaOsBuscador2.Generacion;
                    if (m != null && !m.Semana && m.Para == q && m.Gen == gen) sugM = m;
                    else
                    {
                        RocolaOsSugHilo.Pide(q, gen);
                        if (sugM != null && sugM.Semana) sugM = null;   // (lo de la semana no es de lo que se escribe: nada hasta que conteste)
                    }
                }
                { SugModelo jm = RocolaOsJuntasVigente(q); if (jm != null) { juntasDebajo = sugM; sugM = jm; } }   // (FV4, F21) «tambien pidieron» encima, sus 20 s
                SugModelo s = sugM;
                bool hay = s != null && !s.Oculto && s.Filas.Length > 0;
                if (EnSug && (!hay || q != sugConsultaDeEntrada)) SaleDeSug();   // el panel desaparecio o la consulta cambio
                if (EnSug && SelSug >= s.Filas.Length) SelSug = s.Filas.Length - 1;
                if (sugIrAResultados)
                {
                    if (EnSug || EnChips || q != sugConsultaDeEntrada) sugIrAResultados = false;
                    else if (CartasTotales() > 0) { sugIrAResultados = false; FocusResults = true; SelResult = 0; AjustaScroll(); }
                }
                long h = 0;
                if (s != null) h = Mix(h, s.Id);
                h = Mix(h, EnSug); h = Mix(h, SelSug);
                h = Mix(h, RocolaOsSugVacio());                       // («Ya esta escrito completo» o «Nada parecido»)
                h = Mix(h, f.RocolaOsBuscador2Mando);                  // (la linea «Resultados de» solo sale con los resultados del motor nuevo)
                return h;
            }

            // se sale del panel: la tecla elegida vuelve a su sitio
            private void SaleDeSug()
            {
                EnSug = false;
                if (SelRow < 0) { SelRow = sugVolverFila; SelCol = sugVolverCol; }
            }
            private void EntraASug()
            {
                if (EnSug) return;
                sugVolverFila = SelRow; sugVolverCol = SelCol;
                if (sugVolverFila < 0) { sugVolverFila = rows.Count - 1; sugVolverCol = 0; }
                EnSug = true; SelRow = -1; EnChips = false; FocusResults = false;
                sugConsultaDeEntrada = ModoAtajo != null ? "" : (Query ?? "").Trim();
            }

            // ------------------------------------------------------------------------------------------------------
            //  LA GEOMETRIA
            // ------------------------------------------------------------------------------------------------------
            private float SugK(RepartoBusca r)
            {
                float u = r.S / 0.8f;
                float cabe = (r.Ayudas.Top - 8) - (r.Teclado.Bottom + 14);
                return RocolaOsFv3.TecladoFacil ? Math.Max(0.8f, Math.Min(u * 1.35f, cabe / 154f)) : Math.Max(0.7f, Math.Min(u, cabe / 242f));   // (la 55, FV3, F14) el teclado facil: renglones y letra mas grandes (tres renglones)
            }
            private Rectangle SugPanel(RepartoBusca r, float k)
            {
                int y = r.Teclado.Bottom + 14, y2 = r.Ayudas.Top - 8;
                return new Rectangle(r.Teclado.X, y, r.Teclado.Width, Math.Max(10, y2 - y));
            }
            private Rectangle SugRect(int i)
            {
                RepartoBusca r = rep; float k = SugK(r); Rectangle pn = SugPanel(r, k);
                // (la 59) el paso se redondea UNA vez: entre renglones siempre el mismo hueco
                int paso = (int)(44 * k);
                return new Rectangle(pn.X, pn.Y + (int)Math.Round(26 * k) + paso * i, pn.Width, paso - (int)Math.Round(4 * k));
            }
            // lo que senala la estrella al decir «Escribe el nombre» (g696): el teclado y, si esta, el panel de abajo
            internal Rectangle RocolaOsSugZona(Rectangle teclado)
            {
                SugModelo s = sugM;
                if (!Nuevo || !RocolaOsSugerencias.Activa || s == null || s.Oculto) return teclado;
                RepartoBusca r = AseguraReparto();
                return Rectangle.Union(teclado, SugPanel(r, SugK(r)));
            }

            // ------------------------------------------------------------------------------------------------------
            //  MOVERSE, PONER Y TOCAR (g692, g693, g694)
            // ------------------------------------------------------------------------------------------------------
            internal bool RocolaOsSugMueve(int dx, int dy)
            {
                if (!RocolaOsSugerencias.Activa) return false;
                SugModelo m = sugM;
                sugIrAResultados = false;
                if (m == null || m.Oculto || m.Filas.Length == 0)
                {
                    if (EnSug) { SaleDeSug(); Invalidate(); return false; }
                    // (23-12-2026) «Ya está escrito completo.»: no hay renglones a donde bajar; ABAJO desde ESPACIO o BORRAR va a la primera tarjeta
                    if (m == null || m.Oculto || dy <= 0 || EnChips || FocusResults || rows.Count == 0 || SelRow != rows.Count - 1 || CartasTotales() == 0) return false;
                    FocusResults = true; SelResult = 0; AjustaScroll(); Invalidate();
                    return true;
                }
                int n = m.Filas.Length;
                if (EnSug)
                {
                    if (SelSug >= n) SelSug = n - 1;
                    if (dy < 0) { if (SelSug > 0) SelSug--; else SaleDeSug(); }
                    else if (dy > 0) { if (SelSug < n - 1) SelSug++; }
                    else if (dx > 0)
                    {
                        int nc = CartasTotales();
                        if (nc > 0)
                        {
                            Rectangle rr = SugRect(SelSug);
                            SaleDeSug();
                            FocusResults = true; SelResult = CartaMasCerca(rr.Y + rr.Height / 2f, nc);
                            AjustaScroll();
                        }
                    }
                    Invalidate();
                    return true;
                }
                // desde la fila de ESPACIO y BORRAR, ABAJO entra al primer renglon
                if (dy > 0 && !EnChips && !FocusResults && rows.Count > 0 && SelRow == rows.Count - 1)
                {
                    EntraASug(); SelSug = 0;
                    Invalidate();
                    return true;
                }
                return false;
            }
            // PONER en el renglon elegido
            internal bool RocolaOsPosaAqui;
            internal bool RocolaOsSugPone()
            {
                if (!EnSug) return false;
                SugModelo m = sugM;
                if (m == null || m.Oculto || SelSug < 0 || SelSug >= m.Filas.Length) { SaleDeSug(); return true; }
                SugFila f = m.Filas[SelSug];
                if (m.Semana)
                {
                    // lo mas pedido de la semana: se PIDE, como una tarjeta de cancion (su credito y sus avisos)
                    if (f.Pista != null) { Form1 fr = RocolaOs.LaRocola; if (fr != null) fr.RocolaOsSpotifyPide(f.Pista, true); return true; }   // (4-12-2026, SV) una de Spotify: por el mismo punto que toda pedida de Spotify (su credito y sus avisos)
                    if (f.Item != null && OnChoose != null) OnChoose(f.Item);
                    return true;
                }
                // una sugerencia: se ESCRIBE (lo escrito pasa a ser su nombre), se buscan los resultados y la eleccion pasa a la primera tarjeta
                string texto = f.Texto;
                SaleDeSug();
                Escrito = texto;
                RocolaOsPosaAqui = true; try { if (OnTecleo != null) OnTecleo(); } finally { RocolaOsPosaAqui = false; }   // (la 67, tercera vuelta: se posa aqui mismo, sin pasar por el hilo)
                PosaConsulta();
                sugConsultaDeEntrada = (Query ?? "").Trim();
                if (CartasTotales() > 0) { FocusResults = true; SelResult = 0; AjustaScroll(); }
                else sugIrAResultados = true;
                Invalidate();
                return true;
            }
            internal bool RocolaOsSugClic(Point p)
            {
                if (!RocolaOsSugerencias.Activa) return false;
                SugModelo m = sugM;
                if (m == null || m.Oculto || m.Filas.Length == 0) return false;
                AseguraReparto();
                for (int i = 0; i < m.Filas.Length; i++)
                    if (SugRect(i).Contains(p))
                    {
                        EntraASug(); SelSug = i;
                        Invalidate();
                        RocolaOsSugPone();
                        return true;
                    }
                return false;
            }

            // ------------------------------------------------------------------------------------------------------
            //  EL DIBUJO (g691): el panel y la linea «Resultados de», en la imagen quieta
            // ------------------------------------------------------------------------------------------------------
            private void SugFuentes(float k)
            {
                if (sgK == k && sgCab != null) return;
                Rocola.Nativo.Letra[] viejas = { sgCab, sgTxt, sgDe, sgCorr, sgCorrS, sgVacio };
                for (int i = 0; i < viejas.Length; i++) if (viejas[i] != null) viejas[i].Dispose();
                sgCab = Letra(11f * k, 8f, true, false); sgTxt = Letra(15.5f * k, 10f, true, false); sgDe = Letra(11.5f * k, 8f, true, false);
                sgCorr = Letra(12f * k, 9f, true, false); sgCorrS = Letra(11f * k, 8f, false, false); sgVacio = Letra(15.5f * k, 11f, true, false);
                sgK = k;
            }
            internal void RocolaOsSugDibuja(SKCanvas g, bool suave, AjusteLetra ajuste, bool copia, Filtro filtro, bool medio, RepartoBusca r)
            {
                if (!RocolaOsSugerencias.Activa) return;
                SugModelo m = sugM;
                if (m == null) return;
                long t0 = RocolaOsSugerencias.Ahora();
                float k = SugK(r); SugFuentes(k);
                DibujaSugCorr(g, ajuste, copia, medio, m, r, k);
                if (m.Oculto) { RocolaOsSugerencias.MideDibujo(t0); return; }
                Rectangle pn = SugPanel(r, k);
                // la cabecera: letra chica y espaciada, con una raya que se va a la derecha
                Color ccab = m.Amb ? Color.FromArgb(255, 206, 120) : Color.FromArgb(170, 182, 220);
                float cy = pn.Y + 11f * k;
                float x = SugRastreo(g, ajuste, copia, medio, m.Cab, sgCab, ccab, pn.X, cy, .08f * 11f * k) + 8f * k;
                if (x + 6 < pn.Right)
                {
                    RectangleF raya = new RectangleF(x, (float)Math.Round(cy), pn.Right - x, 1f);
                    using (SKShader deg = Degradado.Lineal(raya, Color.FromArgb(128, 150, 175, 255), Color.FromArgb(0, 150, 175, 255), 0f))
                    using (SKPaint pb = new SKPaint { Shader = deg }) Pixel.Rellena(g, raya, pb, suave, medio, copia);
                }
                if (m.Filas.Length == 0)
                {
                    pincelS.Color = Color.FromArgb(127, 141, 189).Sk();
                    int va = RocolaOsSugVacio(); string t = va == 1 ? "Ya está escrito completo." : va == 2 ? "" : "Nada parecido. Prueba con menos letras.";
                    if (t.Length > 0) Renglon(g, ajuste, copia, medio, t, sgVacio, Color.FromArgb(204, 216, 247), pn.X, pn.Y + (22f + 10f + 8f) * k, pn.Width);
                    RocolaOsSugerencias.MideDibujo(t0);
                    return;
                }
                string qn = m.Semana ? null : Normalize(Query ?? "");
                for (int i = 0; i < m.Filas.Length; i++) if (!(EnSug && i == SelSug)) DibujaSugFila(g, suave, ajuste, copia, filtro, medio, m, i, false, qn, k);
                if (EnSug && SelSug >= 0 && SelSug < m.Filas.Length) DibujaSugFila(g, suave, ajuste, copia, filtro, medio, m, SelSug, true, qn, k);
                RocolaOsSugerencias.MideDibujo(t0);
            }
            // (la 70) sin renglones que ofrecer: 0 no hay nada, 1 lo escrito ES el nombre de la primera tarjeta, 2 hay tarjetas pero no es eso (antes decia «Ya está escrito
            // completo» con «interm», y quien no acaba de escribir creia que ya). Se recuerda por lo escrito y la primera tarjeta: esto se pregunta cada cuadro
            private string sugVacioQ; private SearchItem sugVacioR; private int sugVacioDa;
            private int RocolaOsSugVacio()
            {
                if (CartasTotales() <= 0) return 0;
                SearchItem r = Results != null && Results.Count > 0 ? Results[0] : null; string q = Query ?? "";
                if (r == null || r.Kind == RocolaOsSpKindEspera) return 2;
                if (!ReferenceEquals(r, sugVacioR) || !string.Equals(q, sugVacioQ, StringComparison.Ordinal)) { sugVacioR = r; sugVacioQ = q; sugVacioDa = Normalize(q).Trim() == Normalize(RocolaOsF65TituloDe(r) ?? "").Trim() ? 1 : 2; }
                return sugVacioDa;
            }
            // una palabra con la letra espaciada (la cabecera): se pone letra por letra
            private float SugRastreo(SKCanvas g, AjusteLetra ajuste, bool copia, bool medio, string t, Rocola.Nativo.Letra f, Color c, float x, float cy, float espacio)
            {
                float h = f.AltoRenglon;
                pincelS.Color = c.Sk();
                for (int i = 0; i < t.Length; i++)
                {
                    string ch = t.Substring(i, 1);
                    float w = Mide(ajuste, ch, f);
                    if (ch != " ") TextoGdiPlus.Escribe(g, ch, f, ajuste, pincelS, new RectangleF(x, cy - h, w + 4f, 2f * h), sfLinea, copia, medio);
                    x += w + espacio;
                }
                return x;
            }
            private void DibujaSugFila(SKCanvas g, bool suave, AjusteLetra ajuste, bool copia, Filtro filtro, bool medio, SugModelo m, int i, bool sel, string qn, float k)
            {
                SugFila f = m.Filas[i];
                Rectangle rr = SugRect(i);
                Color v = Vivo(Accent);
                int radio = Math.Max(3, (int)Math.Round(9f * k));
                Color tinta, escrito = Color.White, de;
                if (sel) { PegaQuieto(g, suave, copia, filtro, medio, QuietoTecla, rr, v, RocolaOsD59b.Borde(Lighten(v, .35))); tinta = RocolaOsD59b.Tinta(Color.FromArgb(236, 241, 255)); de = Color.FromArgb(226, 233, 255); if (RocolaOsD59b.Va) { escrito = tinta; de = RocolaOsD59b.OscuroSuave; } }
                else
                {
                    Color fondo = f.Corr ? Color.FromArgb(RocolaOsVidrio59.Va ? 140 : 209, 58, 44, 20) : RocolaOsVidrio59.Carta(FondoCarta, false), borde = f.Corr ? Color.FromArgb(204, 255, 206, 120) : RocolaOsVidrio59.Orilla(Color.FromArgb(115, v));
                    using (SKPath gp = ContornoRedondo(rr, radio))
                    {
                        pincelS.Color = fondo.Sk(); Pixel.Rellena(g, gp, pincelS, suave, medio, copia);
                        plumaS.Color = borde.Sk(); plumaS.StrokeWidth = 1f; Pixel.Traza(g, gp, plumaS, suave, medio, copia);
                    }
                    tinta = f.Corr ? Color.FromArgb(255, 227, 176) : Color.FromArgb(185, 198, 239);
                    de = Color.FromArgb(170, 182, 220);
                }
                float cy = rr.Y + rr.Height / 2f, d = 22f * k;
                float ix = rr.X + 12f * k;
                if (f.Pista != null) RocolaOsIconoSpotify(g, ix + d / 2f, cy, d / 2f, copia, medio);   // (4-12-2026, SV) lo de Spotify lleva su marca verde en vez de la nota
                else SugIcono(g, suave, copia, medio, f.Tipo, ix, cy, d, sel && RocolaOsD59b.Va);
                float tx = ix + d + 10f * k, der = rr.Right - 12f * k;
                string tipoDe = f.Tipo == 0 ? "Artista" : f.Tipo == 1 ? (RocolaOsVista59.Buscador && !string.IsNullOrEmpty(f.De) ? "Disco · " + f.De : "Disco") : (f.De ?? "");   // (la 59, buscador_59: el disco dice de quien es)
                float anchoDe = 0f;
                if (tipoDe.Length > 0)
                {
                    float maxDe = 190f * k;
                    string td = Recorta(ajuste, tipoDe, sgDe, maxDe);
                    anchoDe = Mide(ajuste, td, sgDe);
                    Renglon(g, ajuste, copia, medio, td, sgDe, de, der - anchoDe, cy, anchoDe + 4f);
                    anchoDe += 8f * k;
                }
                float ancho = der - anchoDe - tx;
                if (ancho < 8f) return;
                if (m.Semana) { Renglon(g, ajuste, copia, medio, f.Texto, sgTxt, escrito, tx, cy, ancho); return; }
                // lo ya escrito en blanco y lo que se completa mas tenue (palabra por palabra)
                string t2 = RocolaOsF65SugTexto(ajuste, m, f.Texto, ancho);   // (la 65) los que se verian iguales, cortados por en medio
                List<int> tr = RocolaOsSugTramos(t2, qn);
                if (tr == null) { Renglon(g, ajuste, copia, medio, t2, sgTxt, tinta, tx, cy, ancho); return; }
                int pos = 0; Rocola.Nativo.LetraNueva.Entero = t2;   // (la 65) todos los pedazos con la letra del renglon entero (LetraNueva.cs)
                try { for (int s = 0; s <= tr.Count; s += 2)
                {
                    int ini = s < tr.Count ? tr[s] : t2.Length, fin = s < tr.Count ? tr[s + 1] : t2.Length;
                    if (ini > pos) { SugTramo(g, ajuste, copia, medio, t2, pos, ini, sgTxt, tinta, tx, cy); }
                    if (fin > ini) SugTramo(g, ajuste, copia, medio, t2, ini, fin, sgTxt, escrito, tx, cy);
                    pos = Math.Max(pos, fin);
                } } finally { Rocola.Nativo.LetraNueva.Entero = null; }
            }
            // t[desde..hasta] en su sitio dentro de t (el tramo empieza donde dice la medida de lo de antes)
            private void SugTramo(SKCanvas g, AjusteLetra ajuste, bool copia, bool medio, string t, int desde, int hasta, Rocola.Nativo.Letra f, Color c, float x, float cy)
            {
                float x0 = x + Mide(ajuste, t.Substring(0, desde), f);
                float w = Mide(ajuste, t.Substring(0, hasta), f) - (x0 - x);
                Renglon(g, ajuste, copia, medio, t.Substring(desde, hasta - desde), f, c, x0, cy, Math.Max(4f, w + 3f));
            }
            // el icono del tipo: un circulo (artista, con una cabeza y los hombros; disco, con su aro) o un cuadrado verde (cancion, con una nota)
            private void SugIcono(SKCanvas g, bool suave, bool copia, bool medio, int tipo, float x, float cy, float d, bool sobreBlanco = false)
            {
                RectangleF b = new RectangleF(x, cy - d / 2f, d, d);
                float cx = x + d / 2f;
                Color glifo = Color.FromArgb(223, 232, 255);
                if (tipo == 2)
                {
                    pincelS.Color = (sobreBlanco ? Color.FromArgb(40, 120, 96) : Color.FromArgb(140, 60, 150, 120)).Sk();
                    using (SKPath gp = ContornoRedondo(Rectangle.Round(b), Math.Max(2, (int)Math.Round(d * .23f)))) Pixel.Rellena(g, gp, pincelS, suave, medio, copia);
                    pincelS.Color = glifo.Sk();
                    Pixel.RellenaOvalo(g, new RectangleF(cx - .24f * d, cy + .02f * d, .27f * d, .21f * d), pincelS, suave, medio, copia);
                    Pixel.Rellena(g, new RectangleF(cx + .01f * d, cy - .27f * d, .07f * d, .34f * d), pincelS, suave, medio, copia);
                    Pixel.Rellena(g, new RectangleF(cx + .01f * d, cy - .27f * d, .21f * d, .09f * d), pincelS, suave, medio, copia);
                    return;
                }
                pincelS.Color = (sobreBlanco ? Color.FromArgb(70, 90, 190) : Color.FromArgb(128, 90, 120, 220)).Sk();
                Pixel.RellenaOvalo(g, b, pincelS, suave, medio, copia);
                if (tipo == 0)
                {
                    pincelS.Color = glifo.Sk();
                    Pixel.RellenaOvalo(g, new RectangleF(cx - .15f * d, cy - .31f * d, .30f * d, .30f * d), pincelS, suave, medio, copia);
                    Pixel.RellenaOvalo(g, new RectangleF(cx - .27f * d, cy + .04f * d, .54f * d, .38f * d), pincelS, suave, medio, copia);
                }
                else
                {
                    plumaS.Color = glifo.Sk(); plumaS.StrokeWidth = Math.Max(1.2f, .09f * d);
                    Pixel.TrazaOvalo(g, new RectangleF(cx - .26f * d, cy - .26f * d, .52f * d, .52f * d), plumaS, suave, medio, copia);
                    pincelS.Color = glifo.Sk();
                    Pixel.RellenaOvalo(g, new RectangleF(cx - .06f * d, cy - .06f * d, .12f * d, .12f * d), pincelS, suave, medio, copia);
                }
            }
            // «Resultados de «Nombre»  (escribiste «texto»)»: entre la fila de atajos y las tarjetas, solo si el motor corrigio o aplico un apodo
            // si la linea «Resultados de «Nombre»...» sale ahora (la hornada de la imagen quieta mira esto para saber si el panel es lo unico que cambia)
            internal bool RocolaOsSugLineaVisible()
            {
                SugModelo m = sugM;
                if (m == null || m.Semana || m.Nombre == null) return false;
                ReadOnlySpan<char> q = ModoAtajo != null ? default : (Query ?? "").AsSpan().Trim();   // (sin pedir memoria: se pregunta en cada cuadro)
                Form1 f = RocolaOs.LaRocola;
                return q.Length > 0 && m.Para != null && q.SequenceEqual(m.Para.AsSpan()) && f != null && f.RocolaOsBuscador2Mando;
            }
            private void DibujaSugCorr(SKCanvas g, AjusteLetra ajuste, bool copia, bool medio, SugModelo m, RepartoBusca r, float k)
            {
                if (m.Semana || m.Nombre == null) return;
                string q = ModoAtajo != null ? "" : (Query ?? "").Trim();
                Form1 f = RocolaOs.LaRocola;
                if (q.Length == 0 || q != m.Para || f == null || !f.RocolaOsBuscador2Mando) return;
                float x = r.Resultados.X, ancho = r.Resultados.Width;
                float cy = r.Resultados.Y - Px(16, r.S);   // (la 59) al centro de la banda entre el borde del panel y las tarjetas
                string pre = "Resultados de ", suf = "  (escribiste «" + m.Escribiste + "»)";
                string nom = "«" + m.Nombre + "»";
                float wp = Mide(ajuste, pre, sgCorr), ws = Mide(ajuste, suf, sgCorrS);
                nom = Recorta(ajuste, nom, sgCorr, Math.Max(20f, ancho - wp - ws));
                float wn = Mide(ajuste, nom, sgCorr);
                if (wp + wn + ws > ancho) { suf = ""; ws = 0f; }
                if (wp + wn > ancho) return;
                Renglon(g, ajuste, copia, medio, pre, sgCorr, Color.FromArgb(170, 182, 220), x, cy, wp + 4f);
                Renglon(g, ajuste, copia, medio, nom, sgCorr, Color.FromArgb(255, 206, 120), x + wp, cy, wn + 4f);
                if (suf.Length > 0) Renglon(g, ajuste, copia, medio, suf, sgCorrS, Color.FromArgb(128, 144, 196), x + wp + wn, cy, ws + 4f);
            }

            // ------------------------------------------------------------------------------------------------------
            //  EL SUBRAYADO POR PALABRA (g695): cada palabra del titulo que EMPIEZA por una palabra escrita
            // ------------------------------------------------------------------------------------------------------
            // los tramos [ini, fin) de t que empiezan una palabra de lo escrito (parejas seguidas en la lista); null si ninguno. qn: lo escrito sin acentos ni mayusculas
            private static List<int> RocolaOsSugTramos(string t, string qn)
            {
                if (string.IsNullOrEmpty(t) || string.IsNullOrEmpty(qn)) return null;
                string[] qs = MotorBusqueda.Normaliza(qn).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (qs.Length == 0) return null;
                List<int> r = null;
                int i = 0;
                while (i < t.Length)
                {
                    if (char.IsWhiteSpace(t[i])) { i++; continue; }
                    int j = i; while (j < t.Length && !char.IsWhiteSpace(t[j])) j++;
                    string pal = t.Substring(i, j - i), l = MotorBusqueda.Normaliza(pal);
                    if (l.Length > 0)
                    {
                        string mejor = null;
                        for (int q = 0; q < qs.Length; q++) if (l.StartsWith(qs[q], StringComparison.Ordinal) && (mejor == null || qs[q].Length > mejor.Length)) mejor = qs[q];
                        if (mejor != null)
                        {
                            int n = 0, e = 0;
                            while (e < pal.Length && n < mejor.Length) { if (MotorBusqueda.Normaliza(pal.Substring(e, 1)).Length > 0) n++; e++; }
                            while (e < pal.Length && System.Globalization.CharUnicodeInfo.GetUnicodeCategory(pal[e]) == System.Globalization.UnicodeCategory.NonSpacingMark) e++;   // (la 65) el acento suelto va con su letra
                            if (r == null) r = new List<int>();
                            r.Add(i); r.Add(i + e);
                        }
                    }
                    i = j;
                }
                return r;
            }
            // g695: un renglon de una tarjeta con lo escrito subrayado palabra por palabra (lo hace en vez de LineaResaltada cuando el motor nuevo hizo la busqueda);
            // false = lo de siempre
            internal bool RocolaOsSugLinea(SKCanvas g, bool suave, AjusteLetra ajuste, bool copia, bool medio, string t, Rocola.Nativo.Letra f, Color c, float x, float cy, float ancho, string qn)
            {
                if (string.IsNullOrEmpty(qn) || !RocolaOsSugerencias.Activa) return false;
                Form1 fr = RocolaOs.LaRocola;
                if (fr == null || !fr.RocolaOsBuscador2Mando) return false;
                // si no cabe entero se corta con puntos suspensivos y se subraya lo que se ve (como XP, que subraya mientras lo que casa quepa)
                if (Mide(ajuste, t, f) > ancho) t = Recorta(ajuste, t, f, ancho);
                List<int> tr = RocolaOsSugTramos(t, qn);
                if (tr == null) { Renglon(g, ajuste, copia, medio, t, f, c, x, cy, ancho); return true; }   // (nada que subrayar)
                float hTxt = f.AltoRenglon;
                int pos = 0; Rocola.Nativo.LetraNueva.Entero = t;   // (la 65) todos los pedazos con la letra del renglon entero (LetraNueva.cs)
                try { for (int s = 0; s <= tr.Count; s += 2)
                {
                    int ini = s < tr.Count ? tr[s] : t.Length, fin = s < tr.Count ? tr[s + 1] : t.Length;
                    if (ini > pos) SugTramo(g, ajuste, copia, medio, t, pos, ini, f, c, x, cy);
                    if (fin > ini)
                    {
                        float xa = x + Mide(ajuste, t.Substring(0, ini), f), wc = Mide(ajuste, t.Substring(0, fin), f) - (xa - x);
                        using (SKPath gp = ContornoRedondo(new Rectangle((int)xa - 1, (int)(cy - hTxt / 2f), (int)Math.Ceiling(wc) + 2, (int)Math.Ceiling(hTxt)), 3))
                        { pincelS.Color = Resalte.Sk(); Pixel.Rellena(g, gp, pincelS, suave, medio, copia); }
                        SugTramo(g, ajuste, copia, medio, t, ini, fin, f, TextoResalte, x, cy);
                    }
                    pos = Math.Max(pos, fin);
                } } finally { Rocola.Nativo.LetraNueva.Entero = null; }
                return true;
            }
        }
    }
}
#endif
