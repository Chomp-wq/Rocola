// ROCOLA OS (sistema-49, encargo TS): «MUSICA DESDE LA APP DE SPOTIFY», LO QUE PASA EN LA PANTALLA (el hilo de la pantalla). Lo del hilo de Spotify
// esta en RocolaOs.MusicaCasaNucleo.cs; el interruptor, en RocolaOs.MusicaCasa.cs.
//   - La funcion «musica-casa» (encendida de fabrica; sin el interruptor encendido no hace nada): su latido publica si algo PAGADO suena o espera
//     (la casa nunca lo corta) y suelta la marca de la de la casa cuando acaba.
//   - RocolaOsCasaOferta: lo que el hilo de Spotify ofrece (una cancion de la app); entra a la cola de XP sin credito ni «lo mas sonado».
//   - Los ganchos g830 a g833 de Codigo/ (la cancion de la casa no cuenta para «no repetir la ultima», no se guarda en el estado vivo, no devuelve
//     credito y lleva su marquita «★ Puesta por la casa» en la franja «AHORA SUENA» del reposo).
//   - Lo que ve el cliente: la marquita «★ Puesta por la casa» (dorada, en el renglon del titulo de la franja de lo que suena; en el reposo, junto al
//     rotulo «A H O R A   S U E N A») y el letrerito «Musica de la casa · encendida» junto a la pastilla de los creditos (un pintor del cielo vivo, antes
//     de la interfaz). Con las pastillas de XP: texto claro sobre fondo oscuro o tinta oscura sobre oro (mas de 4,5 a 1).
//   - Para las pruebas (ROCOLA_MUSICA_CASA_PRUEBA=1): el archivo $ROCOLA_RUN/rocola-xp/spotify/casa-prueba, un renglon por orden: «enciende NOMBRE»
//     o «apaga» (lo que en la rocola hace un telefono enlazado).
using System;
using System.Drawing;
using System.IO;
using System.Runtime.CompilerServices;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraMusicaCasa()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = "musica-casa",
                Que = "musica desde la app de Spotify: lo que la app pone en la rocola suena sin creditos mientras el telefono enlazado lo permita (sustituye «nada suena sin creditos» solo en ese modo)",
                DeFabrica = true,
                Arranca = f => f.RocolaOsArrancaMusicaCasa(),
                Latido = f => f.RocolaOsLatidoMusicaCasa(),
            });
        }
        private void RocolaOsArrancaMusicaCasa()
        {
            RocolaOsMusicaCasa.Cambio += delegate
            {   // (en el hilo de quien cambia el interruptor: el telefono o la pantalla)
                RocolaOsSpotify.CasaCambio();
                RocolaOs.Encarga("casa-cambio", delegate { Form1 r = RocolaOs.LaRocola; if (r != null) { r.RocolaOsC59CasaApagada(); r.RocolaOsCasaRepinta(); } });
            };
            RocolaOsCielo.PonPintor(RocolaOsCieloCapa.AntesDeLaInterfaz, new RocolaOsCasaPintor());
        }
        private void RocolaOsCasaRepinta() { try { CambioElPanelDeReposo(); this.Invalidate(); } catch { } }

        private void RocolaOsLatidoMusicaCasa()
        {
            bool libre = nowPlaying == null && queue.Count == 0;
            if (libre) { if (RocolaOsSpotify.CasaXpLibreDesdeMs == 0) RocolaOsSpotify.CasaXpLibreDesdeMs = Environment.TickCount64; }
            else RocolaOsSpotify.CasaXpLibreDesdeMs = 0;
            RocolaOsSpotify.CasaXpLibre = libre;
            if (RocolaOsCasaReg.Item != null && !RocolaOsCasaReg.Es(nowPlaying)) { RocolaOsCasaReg.Item = null; RocolaOsCasaReg.Olvida(); CambioElPanelDeReposo(); }
            if (Environment.GetEnvironmentVariable("ROCOLA_MUSICA_CASA_PRUEBA") == "1")
            {
                string ruta = RocolaOsSpotify.RunSpotify("casa-prueba");
                if (File.Exists(ruta))
                {
                    string[] ls; try { ls = File.ReadAllLines(ruta); File.Delete(ruta); } catch { return; }
                    foreach (string l0 in ls)
                    {
                        string l = l0.Trim();
                        if (l.StartsWith("enciende")) RocolaOsMusicaCasa.Enciende(l.Length > 9 ? l.Substring(9).Trim() : "prueba");
                        else if (l == "apaga") RocolaOsMusicaCasa.Apaga("prueba");
                    }
                }
            }
        }

        // LO QUE EL HILO DE SPOTIFY OFRECE: Soloist toca una cancion que puso la app. Devuelve el veredicto (RocolaOsSpotify.Casa*)
        internal int RocolaOsCasaOferta(RocolaOsSpotifyPista p)
        {
            if (!RocolaOsMusicaCasa.Encendida) return RocolaOsSpotify.CasaApagada;
            if (RocolaOsCasaReg.Es(nowPlaying)) return queue.Count > 0 ? RocolaOsSpotify.CasaOcupada : RocolaOsSpotify.CasaEspera;   // (aun suena la anterior de la casa: sin nada pagado detras, se espera; con algo, ocupada)
            if (nowPlaying != null || queue.Count > 0) return RocolaOsSpotify.CasaOcupada;   // (algo pagado suena o espera: la casa nunca lo corta)
            RocolaOsSpotify.Pistas[p.Uri] = p;
            Track t = new Track();
            t.Path = p.Uri; t.Title = p.Titulo ?? ""; t.Artist = p.Artista ?? ""; t.Album = p.Disco ?? ""; t.Genre = "";
            string portada = RocolaOsSpotify.PidePortada(p);
            Album disco = null;
            if (portada != null) disco = RocolaOsSpotifyDiscoDePortada(p, portada);
            else RocolaOsSpotifyPortadaPendiente(p);
            PlayItem it = new PlayItem(); it.IsVideo = false; it.Song = t; it.Disc = disco;
            RocolaOsCasaReg.Prepara(p.Uri); RocolaOsCasaReg.Item = it;
            queue.Add(it);
            PlayNext();   // (sin AddItem: ni credito, ni lo mas sonado, ni «no repetir la ultima»)
            CambioElPanelDeReposo();
            return RocolaOsSpotify.CasaAceptada;
        }

        // ---------------- los ganchos (g830 a g833) ----------------
        // g830 (AddItem): lo ultimo en sonar o encolar para «no repetir»: la de la casa no cuenta (no la pidio nadie)
        private PlayItem RocolaOsCasaUltima(PlayItem last) { return RocolaOsCasaUltimaDe(last, queue, nowPlaying); }
        // (la 59: tampoco lo que puso el infinito) (bug infinito-2) PERO lo del infinito que espera en la fila sale en cuanto entra algo pagado: entonces
        // cuenta la de antes (lo pagado de la fila o lo que suena). Antes daba null y la que sonaba pagada se podia pagar otra vez y sonaba dos veces seguidas.
        private static PlayItem RocolaOsCasaUltimaDe(PlayItem last, System.Collections.Generic.List<PlayItem> fila, PlayItem suena)
        {
            if (RocolaOsCasaReg.Es(last)) return null;
            if (!RocolaOsInfEs(last)) return last;
            for (int i = fila.Count - 1; i >= 0; i--) { PlayItem q = fila[i]; if (q != null && !RocolaOsInfEs(q)) return RocolaOsCasaReg.Es(q) ? null : q; }
            return suena == null || RocolaOsCasaReg.Es(suena) || RocolaOsInfEs(suena) ? null : suena;
        }
        // g831 (SaveState): la de la casa no se guarda en el estado vivo (tras un apagon se devolveria como un credito de Spotify que nadie pago)
        private bool RocolaOsCasaSeGuarda(PlayItem it) { return !RocolaOsCasaReg.Es(it) && (!RocolaOsInfEs(it) || RocolaOsInfSeGuarda(it)) && !RocolaOsYaDevueltaNoSeGuarda(it); }   // (la 59: de lo del infinito solo la MP3 que suena; g831 y g1747)
        // g832 (RefundCredit): si falla la de la casa no hay credito que devolver
        // (la sesion al juntar, 5-12-2026) un credito de una PEDIDA DE SPOTIFY (RocolaOsSpotifyDevuelve y las devoluciones pendientes) siempre vuelve,
        // aunque en ese momento suene ya la de la casa: el encargo llega del hilo de Spotify y la pantalla pudo pasar a la de la casa entre medias
        private bool rocolaOsCasaPagada;
        internal bool RocolaOsCasaDevuelve() { bool d = rocolaOsCasaPagada || !(RocolaOsCasaReg.Es(nowPlaying) || RocolaOsTfNoDevuelve(nowPlaying)); if (d) RocolaOsDiarioNoche.Devuelta(); if (d && !rocolaOsCasaPagada) rocolaOsDevueltaDe = nowPlaying; return d; }   // (la 55, TB: el diario de la noche cuenta las devueltas)
        internal void RocolaOsDevuelvePagada() { rocolaOsCasaPagada = true; try { RefundCredit(); } finally { rocolaOsCasaPagada = false; } }
        // g833 (la franja del reposo): la marquita junto a «A H O R A   S U E N A» (se hornea en la textura de la franja; CambioElPanelDeReposo la rehace)
        internal static void RocolaOsCasaMarcaFranja(SKCanvas g, Rocola.Nativo.Letra small, AjusteLetra ajuste, FormatoTexto line, float scale)
        {
            if (!RocolaOsCasaReg.EnPantalla) return;
            float hw = TextoGdiPlus.Mide("A H O R A   S U E N A", small, ajuste, SizeF.Empty, null).Width;
            float tw = TextoGdiPlus.Mide(RocolaOsCasaPildora.Marquita, small, ajuste, SizeF.Empty, null).Width;
            float x = rep59RotuloFin > 0f ? rep59RotuloFin + 4 * scale : 24 + hw + 16 * scale, h = small.AltoRenglon + 4;
            RectangleF r = new RectangleF(x, rep59RotuloFin > 0f ? rep59RotuloY - h * .5f : 12 + (26 * scale - h) / 2f + 1, tw + 20 * scale, h);
            RocolaOsCasaPildora.Dibuja(g, r, small, ajuste, line, RocolaOsCasaPildora.Marquita, true);
        }

        // donde va la marquita en la franja de lo que suena (pared, disco, buscador): a la derecha del titulo; vacio si no cabe o no se ve
        // (revision 52, B1) el resultado se guarda por su clave (texto, letra, cajas, medidas): medir el texto y buscar la escala del titulo cada cuadro era trabajo tirado
        private string casaRtTexto; private object casaRtFuente; private Rectangle casaRtCb, casaRtBox; private float casaRtAncho, casaRtAlto, casaRtBaja; private int casaRtTope = int.MinValue;
        private bool casaRtOk, casaRtHay; private Rectangle casaRtR;
        internal bool RocolaOsCasaRectTitulo(float anchoPildora, float alto, out Rectangle r)
        {
            r = Rectangle.Empty;
            if (lblNowTop == null || !lblNowTop.Visible || string.IsNullOrEmpty(lblNowTop.Text)) return false;
            Rectangle cbK = lblNowTop.Bounds; Rectangle boxK = CajaSiguienteCompacto(); float bajaK = BajaArtistaLejos();
            int topeK = (pastCola != null && pastCola.Visible) ? pastCola.Left - 2 : lblNowTop.Right + 40;
            if (casaRtHay && casaRtTexto == lblNowTop.Text && ReferenceEquals(casaRtFuente, lblNowTop.Font) && casaRtCb == cbK && casaRtBox == boxK
                && casaRtAncho == anchoPildora && casaRtAlto == alto && casaRtBaja == bajaK && casaRtTope == topeK)
            { r = casaRtR; return casaRtOk; }
            bool ok = RocolaOsCasaRectTituloCalcula(anchoPildora, alto, out r);
            casaRtTexto = lblNowTop.Text; casaRtFuente = lblNowTop.Font; casaRtCb = cbK; casaRtBox = boxK; casaRtAncho = anchoPildora; casaRtAlto = alto; casaRtBaja = bajaK; casaRtTope = topeK;
            casaRtOk = ok; casaRtR = r; casaRtHay = true;
            return ok;
        }
        private bool RocolaOsCasaRectTituloCalcula(float anchoPildora, float alto, out Rectangle r)
        {
            r = Rectangle.Empty;
            // el titulo de la franja crece hasta llenar su renglon (PintaTituloEnCaja): se mide con la misma escala, la mayor de las dos formas
            Rectangle cb = lblNowTop.Bounds; Rectangle box = CajaSiguienteCompacto();
            if (!box.IsEmpty) cb.Width = Math.Min(cb.Width, Math.Max(0, box.Left - cb.Left - 20));
            float w0 = TextoGdiPlus.Mide(lblNowTop.Text, lblNowTop.Font, AjusteLetra.SuaveAjustada, SizeF.Empty, FormatoTexto.TipograficoCompartido).Width;
            float e0 = Math.Max(EscalaTituloLejos(AjusteLetra.SuaveAjustada, lblNowTop.Text, lblNowTop.Font, cb.Width, cb.Height),
                                EscalaTituloLejos(AjusteLetra.SuaveAjustada, lblNowTop.Text, lblNowTop.Font, cb.Width, cb.Height + BajaArtistaLejos()));
            int tw = (int)Math.Ceiling(w0 * Math.Max(1f, e0)); if (tw > cb.Width) tw = cb.Width;
            int x = lblNowTop.Left + tw + 8;
            int tope = (pastCola != null && pastCola.Visible) ? pastCola.Left - 2 : lblNowTop.Right + 40;
            if (x + anchoPildora > tope) return false;
            r = new Rectangle(x, lblNowTop.Top + (lblNowTop.Height - (int)alto) / 2, (int)Math.Ceiling(anchoPildora), (int)alto);
            return true;
        }
        // donde va el letrerito: a la izquierda de la pastilla de los creditos, a su altura
        internal bool RocolaOsCasaRectCreditos(float ancho, float alto, out Rectangle r)
        {
            r = Rectangle.Empty;
            if (pastCred == null || !pastCred.Visible) return false;
            // encima de las capsulas, alineado a su borde derecho: abajo no cabe junto al titulo y la marquita
            int der = pastCred.Left + pastCred.Width, arriba = pastCred.Top;
            if (pastCola != null && pastCola.Visible) arriba = Math.Min(arriba, pastCola.Top);
            int x = der - (int)Math.Ceiling(ancho);
            if (x < 8) return false;
            int y = arriba - (int)alto - 4;
            if (y < 0) return false;
            r = new Rectangle(x, y, (int)Math.Ceiling(ancho), (int)alto);
            return true;
        }
    }

    // LA PASTILLA (se dibuja con Skia; la usan la franja del reposo y los pintores)
    internal static class RocolaOsCasaPildora
    {
        internal const string Marquita = "★ Puesta por la casa", Letrero = "Música de la casa · encendida";
        internal static void Dibuja(SKCanvas g, RectangleF r, Rocola.Nativo.Letra f, AjusteLetra ajuste, FormatoTexto formato, string texto, bool dorada)
        {
            SKColor fondo = dorada ? new SKColor(255, 196, 107, 255) : new SKColor(15, 20, 45, 200);
            SKColor borde = dorada ? new SKColor(255, 224, 160, 255) : new SKColor(122, 90, 26, 255);
            SKColor tinta = dorada ? new SKColor(29, 20, 0, 255) : new SKColor(255, 227, 176, 255);
            using (SKPaint pf = new SKPaint { Color = fondo, IsAntialias = true })
            using (SKPaint pb = new SKPaint { Color = borde, IsAntialias = true, IsStroke = true, StrokeWidth = 1f })
            using (SKPaint pt = new SKPaint { Color = tinta, IsAntialias = true })
            {
                float rad = r.Height / 2f;
                g.DrawRoundRect(new SKRect(r.Left, r.Top, r.Right, r.Bottom), rad, rad, pf);
                g.DrawRoundRect(new SKRect(r.Left + .5f, r.Top + .5f, r.Right - .5f, r.Bottom - .5f), rad, rad, pb);
                FormatoTexto c = new FormatoTexto(formato); c.Horizontal = Alinea.Centro; c.Vertical = Alinea.Centro; c.Corte = CorteTexto.Nada; c.Banderas = BanderasTexto.SinPartir;
                TextoGdiPlus.Escribe(g, texto, f, ajuste, pt, r, c, false, false);
            }
        }
        // una textura de la pastilla (ancho y alto en pixeles)
        internal static SKBitmap Hornea(string texto, float px, bool dorada, out int w, out int h)
        {
            AjusteLetra ajuste = AjusteLetra.SuaveAjustada;
            using (Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(Letras.Resuelve("Trebuchet MS"), px, true))
            {
                float tw = TextoGdiPlus.Mide(texto, f, ajuste, SizeF.Empty, null).Width;
                w = (int)Math.Ceiling(tw + px * 1.5f); h = (int)Math.Ceiling(f.AltoRenglon + px * .5f);
                SKBitmap bmp = Mapas.Nuevo(w, h);
                using (SKCanvas g = new SKCanvas(bmp)) Dibuja(g, new RectangleF(0, 0, w, h), f, ajuste, new FormatoTexto(), texto, dorada);
                return bmp;
            }
        }
    }

    // EL PINTOR (antes de la interfaz): el letrerito junto a los creditos y la marquita junto al titulo, en pared, disco y buscador
    internal sealed class RocolaOsCasaPintor : RocolaOsCieloPintor
    {
        internal RocolaOsCasaPintor() { Quien = "TS la musica de la casa"; Orden = RocolaOsCieloOrden.Vidrio + 50; }
        internal override void Prepara(GpuPanel p) { p.RocolaOsCasaPrepara(); }
        internal override void Pinta(GpuPanel p, int capa) { p.RocolaOsCasaPinta(); }
    }

    internal sealed partial class GpuPanel
    {
        private GpuStarfield casaEstrellas; private int casaAlto;
        private IntPtr casaTexL, casaTexM; private int casaWL, casaHL, casaWM, casaHM; private float casaUL, casaVL, casaUM, casaVM;
        private readonly Tarjeta.Vtx[] casaQuad = new Tarjeta.Vtx[6];
        internal void RocolaOsCasaPrepara()
        {
            bool quiere = RocolaOsMusicaCasa.Encendida;
            if (!quiere && !RocolaOsCasaReg.EnPantalla) return;
            if (casaTexL != IntPtr.Zero && ReferenceEquals(casaEstrellas, stars) && casaAlto == Height) return;
            GpuStarfield st = stars; if (st == null) return;
            if (casaTexL != IntPtr.Zero) { Tarjeta.Suelta(casaTexL); casaTexL = IntPtr.Zero; }
            if (casaTexM != IntPtr.Zero) { Tarjeta.Suelta(casaTexM); casaTexM = IntPtr.Zero; }
            float px = Math.Max(12f, Height * 0.02f);
            using (SKBitmap b = RocolaOsCasaPildora.Hornea(RocolaOsCasaPildora.Letrero, px, false, out casaWL, out casaHL)) casaTexL = st.CreateOverlay(b, out casaUL, out casaVL);
            using (SKBitmap b = RocolaOsCasaPildora.Hornea(RocolaOsCasaPildora.Marquita, px, true, out casaWM, out casaHM)) casaTexM = st.CreateOverlay(b, out casaUM, out casaVM);
            casaEstrellas = st; casaAlto = Height;
        }
        private static Tarjeta.Vtx CasaVt(float x, float y, float u, float v, uint c) { Tarjeta.Vtx r = new Tarjeta.Vtx(); r.X = x - 0.5f; r.Y = y - 0.5f; r.Z = 0; r.Rhw = 1; r.Color = c; r.U = u; r.V = v; return r; }
        private void CasaCaja(IntPtr tex, Rectangle r, float u, float v, float alfa)
        {
            if (tex == IntPtr.Zero || alfa <= 0.004f || casaEstrellas == null) return;
            uint c = ((uint)(Math.Min(1f, alfa) * 255f + 0.5f) << 24) | 0xFFFFFFu;
            casaQuad[0] = CasaVt(r.Left, r.Top, 0, 0, c); casaQuad[1] = CasaVt(r.Right, r.Top, u, 0, c);
            casaQuad[2] = CasaVt(r.Right, r.Bottom, u, v, c); casaQuad[5] = CasaVt(r.Left, r.Bottom, 0, v, c);
            casaQuad[3] = casaQuad[0]; casaQuad[4] = casaQuad[2];
            casaEstrellas.DrawQuad(tex, casaQuad);
        }
        internal void RocolaOsCasaPinta()
        {
            Form1 f = RocolaOs.LaRocola; if (f == null || !ReferenceEquals(casaEstrellas, stars)) return;
            Rectangle r;
            if (RocolaOsMusicaCasa.Encendida && casaTexL != IntPtr.Zero && idleBlend < 0.98f && f.RocolaOsCasaRectCreditos(casaWL, casaHL, out r)) CasaCaja(casaTexL, r, casaUL, casaVL, 1f - idleBlend);
            // (en el reposo la marquita va en la textura de la franja: aqui solo con el reposo ya fuera)
            if (RocolaOsCasaReg.EnPantalla && casaTexM != IntPtr.Zero && idleBlend < 0.98f && f.RocolaOsCasaRectTitulo(casaWM, casaHM, out r)) CasaCaja(casaTexM, r, casaUM, casaVM, 1f - idleBlend);
        }
    }
}
