// (la 65, barrido) LA FRANJA DE ABAJO, SOLO LO QUE CAMBIO. Con musica, «1:47 / 4:12» cambia cada segundo y la franja ya se repintaba solo por el recuadro
// del reloj (Codigo/FranjaLigeraGpu.cs). Pero seguia armando TODO lo demas -el titulo, el artista, la pastilla del genero, la tarjeta de lo que sigue, las
// capsulas de los creditos y de la cola con sus portaditas- para que el recorte lo tirara: la tercera parte de la memoria que pide la rocola sonando. Y
// mientras una capsula se mueve (cae la moneda, llega una cancion a la cola: 1 s a 60 cuadros) se rehacia y se subia la franja ENTERA en cada cuadro.
// Aqui: lo que se mueve de cada capsula sale de la firma de «todo lo demas» (como el reloj) y se repinta su recuadro; y dentro del recuadro solo se arma lo
// que lo toca. Lo que se ve es lo mismo, punto a punto: lo de fuera del recorte nunca se vio. Si algo mas lo toca (o no se sabe), todo como siempre.
#if ROCOLA_GPU
using System.Drawing;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    public partial class Form1
    {
        internal static long RocolaOsFranjaParciales;   // (las pruebas) cuantas veces basto con lo que cambio
        private int fr65Cred, fr65Cola, fr65CredHecho, fr65ColaHecho;   // el paso de cada capsula: el de la firma de ahora y el de la imagen hecha

        // g2955 (UiBotSig): lo que se mueve de las capsulas, aparte de la firma fija
        private long RocolaOsFranjaPasos(long sb)
        {
            fr65Cred = pastCred != null ? pastCred.Paso : 0; fr65Cola = pastCola != null ? pastCola.Paso : 0;
            return Mix(Mix(sb, fr65Cred), fr65Cola);
        }
        // g2956 (ApuntaFranja): la imagen ya lleva esos pasos
        private void RocolaOsFranjaHecha() { fr65CredHecho = fr65Cred; fr65ColaHecho = fr65Cola; }

        // hasta donde llega una capsula moviendose: el saltito la agranda (14 % como mucho, 7 a cada lado) y el aviso la sacude (13 % de su alto). Con la moneda
        // grande de la tarjeta apagada («la moneda que cae»), la monedita entra por arriba de la capsula: se cuenta otro tanto hacia arriba
        // La de la cola solo da el saltito: ni la sacude nadie ni le cae moneda. Con su caja justa no llega a la tarjeta de lo que sigue (20 puntos a su izquierda)
        // y, con musica, ponerse una cancion en la fila ya no rehace la franja entera medio segundo.
        private Rectangle RocolaOsCajaCapsula(PastillaView p)
        {
            if (ReferenceEquals(p, pastCola)) return Rectangle.Inflate(p.Bounds, (int)(p.Width * .07f) + 2, (int)(p.Height * .07f) + 2);
            Rectangle c = Rectangle.Inflate(p.Bounds, (int)(p.Width * .08f + p.Height * .14f) + 3, (int)(p.Height * .08f) + 3);
            if (!p.MonedaGrande) { c.Y -= p.Height; c.Height += p.Height; }
            return c;
        }

        // (RocolaOsCargandoZona, g982) el recuadro de lo que cambio, con las capsulas que se movieron. 'z': el del reloj y la barra (o vacio)
        // 'entera': se movio una y no basta su recuadro. Se dice aparte: vacio, con el anillo de «Cargando de Spotify…» girando en ese mismo cuadro, solo repintaba
        // el anillo y la capsula se quedaba en el paso de antes. Con el anillo a la vista y una capsula moviendose, la franja entera, como siempre
        private Rectangle RocolaOsFranjaCapsulas(Rectangle z, out bool entera)
        {
            entera = false;
            bool cred = fr65Cred != fr65CredHecho && pastCred != null, cola = fr65Cola != fr65ColaHecho && pastCola != null;
            if (!cred && !cola) return z;
            entera = true;
            if (lblTime == null || pastCred == null || pastCola == null || RocolaOsCargandoSale) return Rectangle.Empty;
            // (la que esta quieta, con su caja de siempre: sin musica o con ella, la moneda no obliga a rehacer el titulo, que acaba junto a «En cola»)
            Rectangle a = cred || fr65Cred != 0 ? RocolaOsCajaCapsula(pastCred) : Rectangle.Inflate(pastCred.Bounds, 3, 3), b = cola || fr65Cola != 0 ? RocolaOsCajaCapsula(pastCola) : Rectangle.Inflate(pastCola.Bounds, 3, 3);
            Rectangle r = Rectangle.Inflate(lblTime.Bounds, MargenReloj, MargenReloj);
            if (cred) z = z.IsEmpty ? a : Rectangle.Union(z, a);
            if (cola) z = z.IsEmpty ? b : Rectangle.Union(z, b);
            // nada se corta a la mitad: el filo redondo de una capsula partida por el recorte sale con el suavizado de Skia un pelo distinto (12 puntos). La que
            // toca el recuadro entra entera (y puede tocar a la otra: tres pasadas); si toca algo de lo demas, la franja entera, como antes
            for (int i = 0; i < 3; i++) { if (z.IntersectsWith(a)) z = Rectangle.Union(z, a); if (z.IntersectsWith(b)) z = Rectangle.Union(z, b); if (z.IntersectsWith(r)) z = Rectangle.Union(z, r); }
            entera = RocolaOsFranjaTocaOtro(z, ClientSize.Height);
            return entera ? Rectangle.Empty : z;
        }
        // ¿el recuadro (en puntos de la rocola) toca algo de la franja que no sean el reloj ni las capsulas?
        private bool RocolaOsFranjaTocaOtro(Rectangle z, int bajo)
        {
            if (lblNowTop == null || lblNow == null || lblNext == null) return true;
            if (RocolaOsT59Sola)   // «Pon tu cancion»: su moneda y sus dos renglones (RocolaOsT59Invita, RocolaOs.Textos59.cs)
            {
                float k = System.Math.Max(.82f, System.Math.Min(1.4f, bajo / 1024f));
                return RocolaOsTocaZona(z, Rectangle.FromLTRB(miniCube.Left, 0, (int)(lblNowTop.Left + 600f * k) + 2, bajo), 4);
            }
            int baja = LetraLejosActiva() ? BajaArtistaLejos() : 0;
            // hasta donde se pinta cada cosa, no la etiqueta entera: con la tarjeta de lo que sigue, el titulo acaba 20 puntos antes de ella (PintaTituloCompacto) y su
            // renglon de reserva no sale; y el del artista acaba donde acaba su texto, su pastilla o su letrero
            Rectangle tit = lblNowTop.Bounds, art = lblNow.Bounds, sig = CajaSiguienteCompacto(); tit.Height += baja; art.Offset(0, baja);
            if (sig.IsEmpty) { if (RocolaOsTocaZona(z, lblNext.Bounds, 4)) return true; }
            else { if (RocolaOsTocaZona(z, sig, 2)) return true; tit.Width = System.Math.Min(tit.Width, System.Math.Max(0, sig.Left - tit.Left - 20)); }
            if (RocolaOsTocaZona(z, tit, 4)) return true;
            if (RocolaOsTocaZona(z, art, 4)) { art.Width = System.Math.Min(art.Width, FinRenglonArtista() + 12 - art.Left); if (RocolaOsTocaZona(z, art, 4)) return true; }
            if (lblMejorada != null && lblMejorada.Visible) { Rectangle m = lblMejorada.Bounds; m.Height += baja; if (RocolaOsTocaZona(z, m, 4)) return true; }
            if (pastGenero != null && pastGenero.Visible) { Rectangle p = pastGenero.Bounds; p.Height += baja; if (RocolaOsTocaZona(z, p, 4)) return true; }
            return false;
        }

        // ¿toca 'caja' (con su margen, por lo que un dibujo se salga de su caja) el recuadro que se repinta?
        private static bool RocolaOsTocaZona(Rectangle zona, Rectangle caja, int margen)
        { return caja.Width > 0 && caja.Height > 0 && Rectangle.Inflate(caja, margen, margen).IntersectsWith(zona); }

        // g2950 (EnsureUiBotOverlay): 'zona' es el recuadro que se repinta, en puntos de la franja (vacio: la imagen entera). true: ya esta pintada
        private bool RocolaOsFranjaTrozo(SKCanvas g, Rectangle zona, int top, AjusteLetra ajuste)
        {
            if (zona.IsEmpty || RocolaOsCargandoSale || !progresoFluido) return false;
            if (lblTime == null || pastCred == null || pastCola == null) return false;
            Rectangle z = zona; z.Offset(0, top);   // en puntos de la rocola
            if (RocolaOsFranjaTocaOtro(z, ClientSize.Height)) return false;
            bool sola = RocolaOsT59Sola;
            bool suave = true, copia = false, medio = false;   // (el mismo estado y el mismo orden que EnsureUiBotOverlay)
            g.Translate(0, -top);
            if (!sola && RocolaOsTocaZona(z, lblTime.Bounds, MargenReloj)) DrawLabelOverlay(g, ajuste, copia, medio, lblTime);
            if (RocolaOsTocaZona(z, RocolaOsCajaCapsula(pastCred), 0)) DrawCtrlOverlay(g, suave, ajuste, copia, Filtro.Bilineal, medio, pastCred);
            else RocolaOsF6ApuntaArtista();   // (lo que se apunta al pintarla: RocolaOsCargandoFranja)
            if (RocolaOsTocaZona(z, RocolaOsCajaCapsula(pastCola), 0)) DrawCtrlOverlay(g, suave, ajuste, copia, Filtro.Bilineal, medio, pastCola);
            RocolaOsFranjaParciales++;
            return true;
        }
    }
}
#endif
