// LOS CONTROLES DIBUJADOS A MANO: lista, letras, encabezado, pastillas y progreso
//
// Parte de Form1. La clase esta repartida en varios archivos por temas -son todos "partial class Form1"-
// para poder venir a tocar UNA cosa sin leerse el programa entero. Aqui no hay nada nuevo: es el mismo
// codigo que estaba en Form1.cs, movido tal cual.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing; using Rocola.Nativo; using SkiaSharp;   // EN LINUX: (XP) using System.Drawing.Drawing2D y los demas de GDI+: el archivo dibuja con SkiaSharp directo y las funciones nativas (Xp/Nativo); la Font de las vistas es una Letra (Nativo/Letras.cs; rotulos-y-letras) y se usa directo; las vistas ya no heredan de Control (vistas-disco) y no reciben ningun Graphics; la barra de avance de Ctrl+F3 (BarraAvance, paso C de ventanas2) es una pieza de la hoja con SkiaSharp directo
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace Rocola
{
    public partial class Form1   // EN LINUX: (XP) «: Form». La rocola no hereda de nada: es la duena de su ventana, que le abre la pantalla nativa; lo que XP usaba de Form, con sus nombres, esta en Nativo/Form1.Ventana.cs
    {

        // DONDE CAE lo tecleado dentro de un texto, ignorando mayusculas y acentos, pero devolviendo la
        // posicion en el texto ORIGINAL. Normalizar el texto entero y buscar ahi NO vale: al quitar los acentos
        // las posiciones se corren y el resaltado caeria una letra mas alla de donde debe.
        private sealed class TextoTramo
        {
            public string Limpio;
            public int[] Mapa;
        }
        private sealed class CacheTramos
        {
            public readonly Dictionary<string, TextoTramo> Textos = new Dictionary<string, TextoTramo>(StringComparer.Ordinal);
            public readonly Queue<string> Orden = new Queue<string>();
            public int Bytes;
        }

        // ==========  TIRA DE LETRAS (con brillo animado)  ==========
        // Barra de paginas de la lista de canciones: "Pagina X de Y" al centro, y a los lados las
        // instrucciones VARIABLES con flechas DIBUJADAS (la fuente de XP no trae flechas unicode):
        //   [<] pagina 1        Pagina 2 de 3        pagina 3 [>]
        private class SongPagerBar : IVista, IDisposable   // EN LINUX: : Control -> sin herencia (port nativo, vistas-disco: W3a): una vista de la pantalla nativa (Nativo/IVista.cs) con su CajaVista; la pantalla la tiene en la lista de su ventana (Nativo/PantallaRocola.Vistas.cs), la pinta con Pinta y le da el raton como WinForms al control (Raton); ya no es partial (como en XP): RenderContent recibe el lienzo (su OnPaint es Pinta)
        {
            private int pagina = 0; // pagina actual (desde 0)
            public int Pages = 1;   // total de paginas
            private Rocola.Nativo.Letra pgFont;    // fuente cacheada (esta barra se redibuja al paginar / con el brillo)   // EN LINUX: Font: la letra nativa (Nativo/Letras.cs); Letra con su espacio entero (Form1 tiene un metodo Letra)

            // "Pagina 2 de 5" cambiaba de golpe mientras la lista de debajo se deslizaba, y las dos cosas
            // contaban lo mismo yendo cada una por su lado. Ahora el letrero acompana a la lista: el numero
            // viejo se va hacia el mismo lado y el nuevo entra detras, con la MISMA curva y la misma duracion.
            private int animTick = -1; private int pagAnt = 0; private float animDir;
            public int Page
            {
                get { return pagina; }
                set
                {
                    if (value == pagina) return;
                    animDir = (value > pagina) ? 1f : -1f;
                    pagAnt = pagina; pagina = value; animTick = TickVivo();
                }
            }
            public bool Animando { get { return animTick != -1 && Environment.TickCount - animTick < SongListView.SlideMs; } }
            // Cuanto falta por recorrer, con la curva de la lista. Cero = ya llego.
            private float FaltaAhora()
            {
                if (animTick == -1) return 0f;
                int dt = Environment.TickCount - animTick;
                if (dt < 0 || dt >= SongListView.SlideMs) { animTick = -1; return 0f; }
                return SongListView.CurvaLista(dt);
            }
            // Al abrir un disco el letrero se pone donde toque, sin viaje.
            public void PonSinAnimar(int p) { pagina = p; animTick = -1; }

            void IDisposable.Dispose() { Dispose(true); } private void Dispose(bool disposing)   // EN LINUX: protected override void Dispose(bool disposing) de Control: la llama la pantalla al desecharse la ventana (PantallaRocola.Ventana.cs, DesechaVista: Control.Dispose desecha a los hijos) con disposing = true, como WinForms; sin finalizador no hay Dispose(false), que aqui no hacia nada
            {
                // Solo recursos creados por esta vista: Font y portadas recibidas son prestadas.
                try { if (disposing) { SueltaDibujo(ref pgFont); } }
                finally { }   // EN LINUX: base.Dispose(disposing) (sacarla de la ventana, su handle, el aviso Disposed): lo hace la pantalla despues de llamar aqui, en el mismo orden (Nativo/PantallaRocola.Ventana.cs)
            }

            public SongPagerBar()
            {
                caja = new CajaVista(this);   // EN LINUX: SetStyle(AllPaintingInWmPaint | UserPaint | OptimizedDoubleBuffer | ResizeRedraw, true): sin ventana propia no hay WM_ERASEBKGND ni doble bufer: la pinta su Pinta entera; ResizeRedraw = RepintaConMedida, que la CajaVista trae de fabrica (al cambiar de medida se pinta entera); un Control mide 0x0 de fabrica (DefaultSize), como la caja
                // EN LINUX: (la segunda linea del SetStyle de XP) Selectable, TabStop, StandardClick y StandardDoubleClick quedan los de fabrica de Control, que la pantalla conserva (IVista)
            }

            public void Pinta(SKCanvas g) { RenderContent(g, false, false, false); } private readonly CajaVista caja; public Rectangle Bounds { get { return caja.Bounds; } set { caja.Bounds = value; } } public int Left { get { return caja.Left; } set { caja.Left = value; } } public int Top { get { return caja.Top; } set { caja.Top = value; } } public int Width { get { return caja.Width; } set { caja.Width = value; } } public int Height { get { return caja.Height; } set { caja.Height = value; } } public void SetBounds(int x, int y, int width, int height) { caja.SetBounds(x, y, width, height); } public bool Visible { get { return caja.Visible; } set { caja.Visible = value; } } public void Invalidate() { caja.Invalidate(); } private Color backColor = CajaPieza.ColorDeFondo; public Color BackColor { get { return backColor; } set { if (!value.IsEmpty && value.A < 255) throw new ArgumentException("Control does not support transparent background colors."); if (backColor.Equals(value)) return; backColor = value; caja.Invalidate(); } }   // EN LINUX: protected override void OnPaint(PaintEventArgs e) { RenderContent(e.Graphics); }: la pinta la pantalla (IVista.Pinta) en su lienzo, con el estado del Graphics de un WM_PAINT (el de fabrica: sin suavizado, copia ni medio pixel); lo que XP le dejaba al Graphics (el suavizado y el modo de letra) se iba con el. En la misma linea, lo que XP usa de este control por fuera y le daba Control: Bounds, Left, Top, Width, Height, SetBounds, Visible e Invalidate (con su CajaVista) y el BackColor: un campo propio que repinta al cambiar (Control.OnBackColorChanged) y, como Control sin SupportsTransparentBackColor, no admite un color con alfa; sin poner seria el de su dueno (ambiental): Form1 siempre lo pone antes de leerlo
            // Dibuja la barra de paginas en cualquier Graphics (el control, o la textura de UI del modo GPU).
            public void RenderContent(SKCanvas g, bool suave, bool copia, bool medio)   // EN LINUX: el lienzo de Skia (con su matriz y su recorte) y el estado del Graphics del que llama que aqui pesa: el suavizado (el fondo se pinta con el que trae; despues se pone AntiAlias), la copia y el medio pixel; el modo de letra se pone aqui (ClearTypeGridFit). XP deja puestos en el Graphics el suavizado y el modo de letra (si no sale antes): quien la llama los pone despues; la llaman directo su Pinta (el OnPaint de XP) y DrawCtrlOverlay (Form1.Video.cs)
            {
                int w = Width, h = Height;
                using (SKPaint fondo = new SKPaint { Color = BackColor.Sk() }) Pixel.Rellena(g, new RectangleF(0, 0, w, h), fondo, suave, medio, copia);   // pincel reusable (mutado)   // EN LINUX: g.FillRectangle(CB(BackColor), 0, 0, w, h) (Nativo/Pixel.cs), con el suavizado del que llama. CB (Form1.Pared.cs) es un SolidBrush de GDI+ guardado al que se le pone el color en cada uso (nadie lo lee sin ponerselo): aqui, el pincel de ese color en un SKPaint
                if (Pages <= 1 || w < 60 || h < 10) return;
                suave = true;   // EN LINUX: g.SmoothingMode = SmoothingMode.AntiAlias: el estado del dibujo en variables
                AjusteLetra ajuste = AjusteLetra.ClearTypeAjustada;   // EN LINUX: g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit
                int cy = h / 2;
                Color txt = Color.FromArgb(228, 236, 252);
                Color dim = Color.FromArgb(175, 188, 215);
                Color yellow = Color.FromArgb(242, 206, 72);   // mismo amarillo que la cruceta izq/der
                if (pgFont == null) pgFont = Rocola.Nativo.Letra.EnPuntos(Letras.SinRemates, 9.5f, true);   // EN LINUX: new Font(FontFamily.GenericSansSerif, 9.5f, FontStyle.Bold): la generica sin remates de XP (Microsoft Sans Serif), en puntos y en negrita
                Rocola.Nativo.Letra f = pgFont;   // EN LINUX: Font -> Letra
                {
                    // Centro: Pagina X de Y. Mientras se hojea, el numero viejo sale y el nuevo entra; el
                    // viaje es corto (un tercio del ancho) porque lo que tiene que leerse es el numero, no
                    // el movimiento. Las flechas de los lados NO viajan: son botones y deben quedarse quietas.
                    float falta = FaltaAhora();
                    string c = RocolaOsT59.Pagina + (pagina + 1) + " de " + Pages;   // ROCOLA OS g1911: (XP) string c = "Pagina " + (pagina + 1) + " de " + Pages; — (la 59, textos_59) «Página»
                    SizeF cs = TextoGdiPlus.Mide(c, f, ajuste, new SizeF(0, 0), null);   // EN LINUX: g.MeasureString(c, f): sin caja y sin formato, con el modo de letra de arriba (Nativo/TextoGdiPlus.cs)
                    float viaje = w / 3f;
                    if (falta > 0.001f)
                    {
                        string cAnt = RocolaOsT59.Pagina + (pagAnt + 1) + " de " + Pages;   // ROCOLA OS g1912: (XP) string cAnt = "Pagina " + (pagAnt + 1) + " de " + Pages; — (la 59, textos_59) «Página»
                        SizeF as_ = TextoGdiPlus.Mide(cAnt, f, ajuste, new SizeF(0, 0), null);   // EN LINUX: g.MeasureString(cAnt, f)
                        int aAnt = (int)(255f * falta); if (aAnt > 255) aAnt = 255; else if (aAnt < 0) aAnt = 0;
                        using (SKPaint b = new SKPaint { Color = Color.FromArgb(aAnt, txt).Sk() }) TextoGdiPlus.Escribe(g, cAnt, f, ajuste, b,   // EN LINUX: g.DrawString(cAnt, f, CB(color), x, y): desde ese punto (una caja sin ancho ni alto) y sin formato; el pincel de CB, en un SKPaint (Nativo/TextoGdiPlus.cs)
                                     new RectangleF((w - as_.Width) / 2f - animDir * viaje * (1f - falta), cy - as_.Height / 2f, 0, 0), null, copia, medio);   // EN LINUX: el punto (x, y) de XP, con sus mismas cuentas
                    }
                    int aNue = (int)(255f * (1f - falta)); if (aNue > 255) aNue = 255; else if (aNue < 0) aNue = 0;
                    using (SKPaint b = new SKPaint { Color = Color.FromArgb(aNue, txt).Sk() }) TextoGdiPlus.Escribe(g, c, f, ajuste, b,   // EN LINUX: g.DrawString(c, f, CB(color), x, y), igual
                                 new RectangleF((w - cs.Width) / 2f + animDir * viaje * falta, cy - cs.Height / 2f, 0, 0), null, copia, medio);   // EN LINUX: el punto (x, y) de XP

                    // Izquierda: [<] pagina anterior (solo si existe)
                    if (Page > 0)
                    {
                        float x = 4;
                        x = CtrlDirLeft(g, suave, ajuste, copia, medio, x, cy, 11, yellow) + 5;   // EN LINUX: CtrlDirLeft(g, ...) (Form1.Pared.cs, ya traducida), directo con el lienzo y el estado de este (el suavizado, el modo de letra, la copia y el medio pixel)
                        CtrlTxt(g, suave, ajuste, copia, medio, f, RocolaOsT59.PaginaChica + Page, x, cy, dim);   // EN LINUX: CtrlTxt(g, f, ...) (Form1.Pared.cs, ya traducida), directo con el lienzo y el estado de este (el suavizado, el modo de letra, la copia y el medio pixel) y la Letra   // ROCOLA OS g2185: (XP) CtrlTxt(g, suave, ajuste, copia, medio, f, "pagina " + Page, x, cy, dim);   // EN LINUX: CtrlTxt(g, f, ...) (Form1.Pared.cs, ya traducida), directo con el lienzo y el estado de este (el suavizado, el modo de letra, la copia y el medio pixel) y la Letra — (la 59, textos_59) «página»
                    }
                    // Derecha: pagina siguiente [>] (solo si existe)
                    if (Page < Pages - 1)
                    {
                        string r = RocolaOsT59.PaginaChica + (Page + 2);   // ROCOLA OS g1913: (XP) string r = "pagina " + (Page + 2); — (la 59, textos_59) «página»
                        SizeF rs = TextoGdiPlus.Mide(r, f, ajuste, new SizeF(0, 0), null);   // EN LINUX: g.MeasureString(r, f)
                        float xr = w - 4 - 11 - 5 - rs.Width;
                        xr = CtrlTxt(g, suave, ajuste, copia, medio, f, r, xr, cy, dim) + 5;   // EN LINUX: CtrlTxt, directo
                        CtrlDirRight(g, suave, ajuste, copia, medio, xr, cy, 11, yellow);   // EN LINUX: CtrlDirRight(g, ...) (Form1.Pared.cs, ya traducida), directo
                    }
                }
            }
        }

        private class LetterBar : IVista   // EN LINUX: : Control -> sin herencia (port nativo, vistas-disco: W3a): una vista de la pantalla nativa (Nativo/IVista.cs) con su CajaVista; la pantalla la tiene en la lista de su ventana (Nativo/PantallaRocola.Vistas.cs), la pinta con Pinta y le da el raton como WinForms al control (Raton); ya no es partial (como en XP): RenderContent recibe el lienzo (su OnPaint es Pinta); no es IDisposable: XP no le sobrescribe Dispose
        {
            private SKPaint pulseBrush; private SKPaint pulsePen;                       // resaltado de letra (reusables)   // EN LINUX: SolidBrush y Pen: el pincel (su color) y la pluma (su color, su ancho y su union) en un SKPaint cada uno
            private SKPath pulsePath; private RectangleF pulseBox = RectangleF.Empty;  // trayectoria cacheada   // EN LINUX: GraphicsPath -> SKPath
            private SKPath goldPath; private RectangleF goldBox = RectangleF.Empty;    // marcador TOP dorado   // EN LINUX: GraphicsPath -> SKPath
            private SKPaint goldBrush; private SKPaint goldPen; private SKPaint goldTextBrush;   // EN LINUX: SolidBrush, Pen y SolidBrush -> SKPaint
            private SKBitmap stripCache; private int scW = -1, scH = -1; private char scCur = '\0';   // EN LINUX: Bitmap -> SKBitmap (los mismos puntos: BGRA premultiplicado, Mapas.Nuevo)
            private string scLetters; private int scAvailN = -2; private int scDatos = 0;     // firma de la tira cacheada
            private Rocola.Nativo.Letra fMain, fVideo, fNum;   // EN LINUX: Font -> Letra (Nativo/Letras.cs; con su espacio entero: Form1 tiene un metodo Letra)
            private float fontSlot = -1f, fontAlto = -1f;   // cuerpos elegidos, y para que hueco de ancho y alto
            // NUMEROS MAS GRANDES (T2, 12-10-2026; solo con tarjeta grafica, LayoutControls lo enciende). En 1024x768 el
            // numero de canciones de cada letra salia diminuto: se reserva sitio para "8888". Con los miles abreviados
            // ("2.3k") cabe una letra un 20 % mas grande. Apagado (sin tarjeta) todo queda como siempre.
            private bool cuentaCorta, fontCorta;
            public bool CuentaCorta { get { return cuentaCorta; } set { if (cuentaCorta == value) return; cuentaCorta = value; fontSlot = -1f; scLetters = null; Invalidate(); } }   // y la tira cacheada se rehace: lleva los numeros
            private string lblVideo = "VIDEO";                          // palabra, o simbolo si no cabe
            private FormatoTexto sfCen; private SKPaint whiteB;   // EN LINUX: StringFormat -> FormatoTexto (Nativo/TextoGdiPlus.cs) y SolidBrush -> SKPaint
            public string Letters = "\u2605#ABCDEFGHIJKLMNOPQRSTUVWXYZ\u25BA";
            // AL CAMBIAR DE LETRA la capsula se DESLIZA de la casilla que dejas a la que eliges, en vez de
            // aparecer de golpe al otro lado de la barra. Dura poco y frena al llegar: eso es lo que hace que
            // se lea como un movimiento y no como un parpadeo.
            private const int AnimMs = 190;
            private char cur = '#', animDesde = '\0';
            private readonly System.Diagnostics.Stopwatch animReloj = new System.Diagnostics.Stopwatch();
            public char Current
            {
                get { return cur; }
                set
                {
                    if (value == cur) return;
                    // Solo se desliza si las dos casillas existen; si no, cambio seco (que es lo que habia).
                    if (Letters != null && Letters.IndexOf(cur) >= 0 && Letters.IndexOf(value) >= 0)
                    { animDesde = cur; animReloj.Reset(); animReloj.Start(); }
                    cur = value;
                }
            }
            // 0 = acaba de salir, 1 = ya llego. Fuera de la animacion vale 1.
            public float AnimPaso
            {
                get
                {
                    if (!animReloj.IsRunning) return 1f;
                    double ms = animReloj.Elapsed.TotalMilliseconds;
                    if (ms >= AnimMs) { animReloj.Stop(); return 1f; }
                    float t = (float)(ms / AnimMs);
                    float q = 1f - t;
                    return 1f - q * q * q;   // frena al llegar
                }
            }
            // Ojo: NO vale con preguntarle al cronometro si anda, porque quien lo para es la lectura de
            // AnimPaso. Si nadie la ha leido todavia, el cronometro sigue andando aunque el tiempo ya haya
            // pasado, y entonces "hay animacion" mentiria (y en modo GPU obligaria a rehacer la textura para
            // siempre). Se mira el tiempo, que es la verdad.
            public bool AnimViva
            {
                get { return animReloj.IsRunning && animReloj.Elapsed.TotalMilliseconds < AnimMs; }
            }
            public double Phase = 0;
            public HashSet<char> Available;
            // Cuantas canciones hay detras de cada letra, y de que color es el genero que MANDA en ella. Form1
            // los REEMPLAZA enteros cuando el rastreo de fondo aprende mas generos (nunca los toca por dentro),
            // asi que aqui se pueden leer sin candado: o se ve el diccionario viejo o se ve el nuevo, entero.
            public Dictionary<char, int> Counts;
            public Dictionary<char, Color> Tints;
            public Action<char> OnPick;

            public LetterBar()
            {
                caja = new CajaVista(this); caja.RepintaConMedida = false;   // EN LINUX: this.SetStyle(AllPaintingInWmPaint | UserPaint | OptimizedDoubleBuffer | SupportsTransparentBackColor, true): sin ventana propia no hay WM_ERASEBKGND, doble bufer ni comprobacion del fondo transparente: la pinta su Pinta entera; SIN ResizeRedraw (no lo pone): al cambiar de medida no se pinta entera (Control.SetBoundsCore); Selectable, TabStop, StandardClick y StandardDoubleClick, los de fabrica de Control, que la pantalla conserva (IVista)
                this.BackColor = Color.Transparent;
            }

            public void Raton(AvisoRaton que, Raton e)   // EN LINUX: protected override void OnMouseClick(MouseEventArgs e): el raton de la vista (IVista.Raton), que la pantalla le da como WinForms al control; solo el clic (MouseClick)
            { if (que != AvisoRaton.Clic) return;   // EN LINUX: los demas avisos del raton, los de fabrica de Control (no hacen nada)
                int n = Letters.Length;
                if (n == 0 || Width <= 0 || RocolaOsParedSinLetras(Current)) { return; }   // ROCOLA OS g242: (XP) if (n == 0 || Width <= 0) { return; } — en una pared del buscador la franja no elige letra (RocolaOs/RocolaOs.ParedLetrero.cs; de XP, false)   // EN LINUX: base.OnMouseClick(e) (el aviso MouseClick a los que escuchan) lo da la pantalla despues de Raton (PantallaRocola.AvisaOyentes), como el On* de fabrica
                // CON DECIMALES, igual que se DIBUJA. Con division entera la casilla en la que crees pinchar y
                // la que la barra dibuja se iban separando hacia la derecha -en 1024 casi un tercio de casilla
                // al final, y con un video al lado MAS DE UNA CASILLA ENTERA-: pinchabas una letra y te llevaba
                // a la de al lado.
                float slot = (float)Width / n;
                int i = (int)(e.X / slot);
                if (i < 0) i = 0; else if (i >= n) i = n - 1;
                if (OnPick != null) OnPick(Letters[i]);
                // EN LINUX: base.OnMouseClick(e): el aviso MouseClick lo da la pantalla despues de Raton (PantallaRocola.AvisaOyentes), en el mismo orden
            }

            private void EnsureRes()
            {
                if (whiteB == null) whiteB = new SKPaint { Color = Color.White.Sk() };   // EN LINUX: new SolidBrush(Color.White)
                if (sfCen == null)
                {
                    sfCen = new FormatoTexto();   // EN LINUX: new StringFormat()
                    sfCen.Horizontal = Alinea.Centro; sfCen.Vertical = Alinea.Centro;   // EN LINUX: Alignment y LineAlignment = Center
                    sfCen.Banderas = BanderasTexto.SinPartir;   // una etiqueta JAMAS se parte en renglones   // EN LINUX: FormatFlags = NoWrap (con = deja solo esa)
                }
            }

            // ---------- REPARTO DE ALTO ----------
            // Debajo de cada letra va su numero de canciones, pero solo si hay sitio (con un video al lado la
            // barra se queda a la mitad de ancho y ahi no se leeria) Y solo si de verdad hay algun numero que
            // ensenar: reservarle el renglon a un numero que nunca llega deja las letras subidas, pegadas al
            // techo de la barra y con un hueco vacio debajo.
            private bool HayCuenta(float slot, int h)
            {
                if (Counts == null || slot < 21f || h < 34 || Letters == null) return false;
                return HayNumeros();
            }
            private float AltoCuenta(float slot, int h) { return HayCuenta(slot, h) ? h * 0.30f : 0f; }

            // EL CUERPO DE LETRA SE ELIGE SEGUN EL HUECO QUE HAY. "VIDEO" mide 36 px y la casilla 34 con la
            // pantalla entera; y con un video puesto al lado la barra se encoge a la mitad, asi que no cabe.
            // Antes se dibujaba con un cuerpo fijo dentro de su casilla y GDI+ lo partia en varios renglones,
            // que ademas no cabian de alto: se veia "VI / D / EO" recortado. Ahora se busca el cuerpo mas
            // grande con el que QUEPA, y como el formato ya no deja partir renglon, no puede volver a pasar.
            private void AjustaFuentes(AjusteLetra ajuste, float slot, int h)   // EN LINUX: el Graphics solo servia para medir (MeasureString): de su estado pesa el modo de letra, que llega como parametro (el del que llama a RenderContent la vez que se eligen los cuerpos, como en XP)
            {
                float altoL = h - AltoCuenta(slot, h);
                if (fMain != null && Math.Abs(fontSlot - slot) < 0.5f && Math.Abs(fontAlto - altoL) < 0.5f && fontCorta == cuentaCorta) return;
                if (fMain != null) fMain.Dispose();
                if (fVideo != null) fVideo.Dispose();
                if (fNum != null) { fNum.Dispose(); fNum = null; }
                float hueco = slot - 2f;
                // EL CUERPO SALE DEL ALTO DE LA BARRA, no de un numero fijo. Con 40 px de barra da los 10.5
                // puntos de siempre, asi que en 1024x768 no cambia nada; pero en una pantalla ancha, donde la
                // barra crece, las letras crecen con ella en vez de quedarse chiquitas y perdidas en medio de
                // una casilla de 100 pixeles.
                float cuerpo = altoL * 0.375f;
                fMain = CuerpoQueQuepa(ajuste, "W", hueco, cuerpo);   // EN LINUX: con el modo de letra
                // La estrella no lleva cuerpo de letra: se dibuja, y su tamano sale de la casilla. Sale del
                // ALTO -como el de las letras- y se recorta si la casilla es tan estrecha que no cabria.
                radioEstrella = altoL * 0.25f;
                if (radioEstrella > hueco * 0.50f) radioEstrella = hueco * 0.50f;
                if (radioEstrella < 2f) radioEstrella = 2f;
                Rocola.Nativo.Letra fPal = CuerpoQueQuepa(ajuste, "VIDEO", hueco, cuerpo * 0.72f);   // EN LINUX: Font -> Letra; con el modo de letra
                if (TextoGdiPlus.Mide("VIDEO", fPal, ajuste, new SizeF(0, 0), null).Width <= hueco)   // EN LINUX: g.MeasureString("VIDEO", fPal): sin caja y sin formato (Nativo/TextoGdiPlus.cs)
                {
                    lblVideo = "VIDEO"; fVideo = fPal;
                }
                else
                {
                    // Ni bajando el cuerpo cabe la palabra: ahi se pone el SIMBOLO, que ocupa lo mismo que una
                    // letra, se lee igual de lejos y dice lo mismo.
                    fPal.Dispose();
                    lblVideo = "\u25BA";
                    fVideo = CuerpoQueQuepa(ajuste, "\u25BA", hueco, cuerpo);   // EN LINUX: con el modo de letra
                }
                if (AltoCuenta(slot, h) > 0f)
                    fNum = cuentaCorta ? CuerpoQueQuepa(ajuste, "8.8k", hueco, cuerpo * 0.74f) : CuerpoQueQuepa(ajuste, "8888", hueco, cuerpo * 0.62f);   // EN LINUX: con el modo de letra
                fontSlot = slot; fontAlto = altoL; fontCorta = cuentaCorta;
            }
            // El cuerpo pedido, encogido de medio en medio lo justo para que 'muestra' quepa a lo ancho de su
            // casilla. Nunca baja de 5 puntos: por debajo no se leeria de todos modos.
            private Rocola.Nativo.Letra CuerpoQueQuepa(AjusteLetra ajuste, string muestra, float hueco, float cuerpo)   // EN LINUX: da una Letra; el Graphics solo media: su modo de letra, como parametro
            {
                if (!(cuerpo > 5f)) cuerpo = 5f;
                for (; ; )
                {
                    Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPuntos(this.Font.Familia, cuerpo, true);   // EN LINUX: new Font(this.Font.FontFamily, cuerpo, FontStyle.Bold): la familia de la Letra de la vista (Nativo/Letras.cs), directo; en puntos y en negrita
                    if (cuerpo <= 5f || TextoGdiPlus.Mide(muestra, f, ajuste, new SizeF(0, 0), null).Width <= hueco) return f;   // EN LINUX: g.MeasureString(muestra, f)
                    f.Dispose();
                    cuerpo -= 0.5f;
                }
            }

            // ---------- COLOR DE CADA LETRA ----------
            // El del genero que manda dentro de ella, pero SUBIDO hacia el blanco: el color puro de un genero
            // oscuro (el metal es rojo sangre, el gotico morado profundo) no se leeria en una franja de 40
            // pixeles vista de pie a dos metros. Asi conserva la familia y se sigue leyendo de lejos.
            private Color TonoLetra(char ch, bool hay)
            {
                if (!hay) return Color.FromArgb(104, 114, 144);          // sin canciones: apagada, como siempre
                Color g;
                if (Tints == null || !Tints.TryGetValue(ch, out g)) return Color.FromArgb(232, 238, 250);
                return Color.FromArgb(255,
                    g.R + (int)((255 - g.R) * 0.45f),
                    g.G + (int)((255 - g.G) * 0.45f),
                    g.B + (int)((255 - g.B) * 0.45f));
            }

            // Firma de los datos que se pintan en la tira: si cambia, hay que rehacerla. El rastreo de fondo
            // va aprendiendo generos y contando canciones, y la barra tiene que enterarse.
            public int DatosSig() { return FirmaDatos(); }

            private Dictionary<char, int> fCnt; private Dictionary<char, Color> fTin;
            private int fVal, fNCnt = -1, fNTin = -1; private bool fOk;
            private int FirmaDatos()
            {
                // Se recorrian 29 letras con dos busquedas de diccionario cada una, DOS veces por cuadro: al
                // dibujar y al firmar la textura de la GPU. Y el resultado casi nunca cambia -solo cuando el
                // paseo de fondo aprende algo-. Como Form1 REEMPLAZA los diccionarios enteros (nunca los toca
                // por dentro), basta con mirar si siguen siendo los mismos objetos y del mismo tamano.
                int nC = (Counts == null) ? -1 : Counts.Count, nT = (Tints == null) ? -1 : Tints.Count;
                if (fOk && ReferenceEquals(fCnt, Counts) && ReferenceEquals(fTin, Tints) && fNCnt == nC && fNTin == nT)
                    return fVal;
                fVal = CalculaFirma();
                fCnt = Counts; fTin = Tints; fNCnt = nC; fNTin = nT; fOk = true;
                return fVal;
            }
            private int CalculaFirma()
            {
                int f = 17;
                for (int i = 0; i < Letters.Length; i++)
                {
                    char c = Letters[i];
                    int n = 0; if (Counts != null) Counts.TryGetValue(c, out n);
                    int t = 0; Color col;
                    if (Tints != null && Tints.TryGetValue(c, out col)) t = col.ToArgb();
                    f = f * 31 + n; f = f * 31 + t;
                }
                return f;
            }

            // Lo mismo para "hay algun numero que ensenar": tambien recorria las 29 letras, y se pregunta
            // varias veces por cuadro (al repartir el alto, al elegir los cuerpos y al situar los halos).
            private bool hcVal; private bool hcOk;
            private Dictionary<char, int> hcCnt; private int hcN = -1;
            private bool HayNumeros()
            {
                int nC = (Counts == null) ? -1 : Counts.Count;
                if (hcOk && ReferenceEquals(hcCnt, Counts) && hcN == nC) return hcVal;
                bool r = false;
                if (Counts != null && Letters != null)
                    for (int i = 0; i < Letters.Length; i++)
                    {
                        int n;
                        if (Counts.TryGetValue(Letters[i], out n) && n > 0) { r = true; break; }
                    }
                hcVal = r; hcCnt = Counts; hcN = nC; hcOk = true;
                return r;
            }

            // ---------- EL RIEL DE VIDRIO ----------
            // La fila se apoya en un riel oscuro con un brillo arriba: deja de flotar sobre el fondo y se lee
            // como una pieza de la maquina, no como texto suelto encima del cielo.
            private void Riel(SKCanvas g, bool suave, bool medio, bool copia, int w, int h)   // EN LINUX: el lienzo de Skia y el estado del que llama (las dos tiras: suavizado y lo demas de fabrica)
            {
                RectangleF r = new RectangleF(0, 1, w - 1, h - 2);
                using (SKPath p = RoundRectF(r, 12))   // EN LINUX: GraphicsPath -> SKPath
                {
                    using (SKShader degradado = Degradado.Lineal(   // EN LINUX: LinearGradientBrush(caja, a, b, 90): su shader (Nativo/Degradado.cs) en un SKPaint
                               new RectangleF(r.X, r.Y, r.Width, r.Height + 1),
                               Color.FromArgb(96, 34, 46, 88), Color.FromArgb(64, 14, 20, 46), 90f)) using (SKPaint lb = new SKPaint { Shader = degradado })   // EN LINUX: el pincel del degradado: un SKPaint con su shader (se sueltan con sus using)
                        Pixel.Rellena(g, p, lb, suave, medio, copia);   // EN LINUX: g.FillPath (Nativo/Pixel.cs)
                    using (SKPaint bo = new SKPaint { Color = Color.FromArgb(58, 140, 180, 255).Sk(), StrokeWidth = 1f }) Pixel.Traza(g, p, bo, suave, medio, copia);   // EN LINUX: Pen(color, 1): la pluma en un SKPaint (Pixel le pone el minimo de un pixel y las esquinas de GDI+); g.DrawPath
                }
                float hb = h * 0.32f;
                using (SKPath p2 = RoundRectF(new RectangleF(3, 2.5f, w - 7, hb), 7))   // EN LINUX: GraphicsPath -> SKPath
                using (SKShader degradado = Degradado.Lineal(new RectangleF(3, 2.5f, w - 7, hb + 1),   // EN LINUX: LinearGradientBrush(caja, a, b, 90): su shader
                           Color.FromArgb(34, 190, 215, 255), Color.FromArgb(0, 190, 215, 255), 90f)) using (SKPaint hl = new SKPaint { Shader = degradado })   // EN LINUX: el pincel del degradado
                    Pixel.Rellena(g, p2, hl, suave, medio, copia);   // EN LINUX: g.FillPath
            }

            // LA ESTRELLA DE "LO MAS SONADO" SE DIBUJA, NO SE ESCRIBE.
            //
            // Antes se escribia, como se escribe una A: se le pedia a la letra de Windows el simbolo "estrella
            // negra". Y en Windows XP eso no funciona. La rocola pide Segoe UI, que en XP no existe, Windows le
            // da Tahoma, y Tahoma de XP trae el juego de simbolos WGL4, donde la estrella NO esta. Cuando a
            // Windows le piden un simbolo que no tiene, pinta un rectangulo vacio: eso era lo que se veia en la
            // rocola del bar, un rectangulo en el sitio de la estrella. En la otra maquina si se veia bien, que
            // es por lo que no se noto.
            //
            // Dibujada con lineas se ve igual en cualquier maquina, no depende de las letras que tenga Windows
            // instaladas, y ademas cuesta menos que escribir texto.
            private static readonly PointF[] estrellaUnidad = FormaEstrella();
            private readonly PointF[] estrellaPts = new PointF[10];   // se rellena y se reusa: cero basura por cuadro
            private float radioEstrella = 6f;
            private static PointF[] FormaEstrella()
            {
                // Cinco puntas: se va alternando el radio de fuera y el de dentro cada 36 grados. La proporcion
                // 0.382 es la de siempre, la misma que usan las estrellas de las letras de Windows.
                PointF[] p = new PointF[10];
                const double dentro = 0.382;
                for (int i = 0; i < 10; i++)
                {
                    double a = (-90 + i * 36) * Math.PI / 180.0;
                    double r = ((i & 1) == 0) ? 1.0 : dentro;
                    // El 0.09549 baja la estrella para que quede centrada POR SU DIBUJO: la punta de arriba
                    // llega mas lejos que las dos patas de abajo, asi que sin esto se veria alta.
                    p[i] = new PointF((float)(Math.Cos(a) * r), (float)(Math.Sin(a) * r + 0.09549));
                }
                return p;
            }
            // Rellena la estrella centrada en 'r' y corrida (dx,dy). Es el reemplazo exacto del texto de antes.
            private void Estrella(SKCanvas g, bool suave, bool medio, bool copia, SKPaint b, RectangleF r, float dx, float dy)   // EN LINUX: el lienzo de Skia, el estado del que llama (suavizado, medio pixel y copia) y el pincel en un SKPaint
            {
                float cx = r.X + r.Width * 0.5f + dx, cy = r.Y + r.Height * 0.5f + dy, ra = radioEstrella;
                for (int i = 0; i < 10; i++)
                    estrellaPts[i] = new PointF(cx + estrellaUnidad[i].X * ra, cy + estrellaUnidad[i].Y * ra);
                Pixel.RellenaPoligono(g, estrellaPts, b, suave, true, medio, copia);   // EN LINUX: g.FillPolygon(b, puntos): con el relleno de fabrica (Alternate) (Nativo/Pixel.cs)
            }
            // La estrella con el mismo RELIEVE que las letras: sombra debajo y filo claro arriba.
            private void EstrellaGrabada(SKCanvas g, bool suave, bool medio, bool copia, SKPaint b, RectangleF r, Color tono, bool hay)   // EN LINUX: el lienzo, su estado y el pincel (SKPaint)
            {
                b.Color = Color.FromArgb(hay ? 150 : 70, 0, 0, 0).Sk();   // EN LINUX: el color del pincel, en Skia
                Estrella(g, suave, medio, copia, b, r, 0f, 1.4f);   // EN LINUX: con el lienzo y su estado
                b.Color = (hay ? Color.FromArgb(66, 190, 215, 255) : Color.FromArgb(26, 150, 170, 210)).Sk();   // EN LINUX: el color del pincel, en Skia
                Estrella(g, suave, medio, copia, b, r, 0f, -1.1f);   // EN LINUX: con el lienzo y su estado
                b.Color = tono.Sk();   // EN LINUX: el color del pincel, en Skia
                Estrella(g, suave, medio, copia, b, r, 0f, 0f);   // EN LINUX: con el lienzo y su estado
            }

            // Una letra con RELIEVE: sombra debajo y filo claro arriba, como grabada en cristal.
            private void Grabada(SKCanvas g, AjusteLetra ajuste, bool copia, bool medio, SKPaint b, string txt, Rocola.Nativo.Letra f, RectangleF r, Color tono, bool hay)   // EN LINUX: el lienzo de Skia, el estado del que llama que pesa en el texto (modo de letra, copia y medio pixel), el pincel (SKPaint) y la Letra
            {
                b.Color = Color.FromArgb(hay ? 150 : 70, 0, 0, 0).Sk();   // EN LINUX: el color del pincel, en Skia
                TextoGdiPlus.Escribe(g, txt, f, ajuste, b, new RectangleF(r.X, r.Y + 1.4f, r.Width, r.Height), sfCen, copia, medio);   // EN LINUX: g.DrawString(texto, letra, pincel, caja, formato) (Nativo/TextoGdiPlus.cs)
                b.Color = (hay ? Color.FromArgb(66, 190, 215, 255) : Color.FromArgb(26, 150, 170, 210)).Sk();   // EN LINUX: el color del pincel, en Skia
                TextoGdiPlus.Escribe(g, txt, f, ajuste, b, new RectangleF(r.X, r.Y - 1.1f, r.Width, r.Height), sfCen, copia, medio);   // EN LINUX: g.DrawString(...)
                b.Color = tono.Sk();   // EN LINUX: el color del pincel, en Skia
                TextoGdiPlus.Escribe(g, txt, f, ajuste, b, r, sfCen, copia, medio);   // EN LINUX: g.DrawString(...)
            }

            // Dibuja el riel y TODAS las letras (menos la actual y la estrella, que van en vivo) en una tira
            // reusable. Solo se rehace al cambiar de letra, de tamano, de disponibles o de datos.
            private void RebuildStrip(int w, int h, int n, float slot)
            {
                if (stripCache == null || stripCache.Width != w || stripCache.Height != h)
                {
                    if (stripCache != null) stripCache.Dispose();
                    stripCache = Mapas.Nuevo(w, h);   // EN LINUX: new Bitmap(w, h, PixelFormat.Format32bppPArgb): transparente, BGRA premultiplicado (Nativo/Mapas.cs)
                }
                float bajo = AltoCuenta(slot, h);
                float altoL = h - bajo;
                using (SKCanvas g = new SKCanvas(stripCache))   // EN LINUX: Graphics.FromImage(stripCache): un lienzo nuevo; su estado va en variables (abajo)
                using (SKPaint tb = new SKPaint { Color = Color.White.Sk() })   // EN LINUX: SolidBrush
                {
                    g.Clear(Color.Transparent.Sk());   // EN LINUX: g.Clear(Color.Transparent)
                    bool suave = true, copia = false, medio = false; AjusteLetra ajuste = AjusteLetra.DelSistema;   // EN LINUX: g.SmoothingMode = SmoothingMode.AntiAlias; y lo demas del estado de un Graphics nuevo, el de fabrica (SourceOver, PixelOffsetMode.Default y TextRenderingHint.SystemDefault), en variables
                    Riel(g, suave, medio, copia, w, h);   // EN LINUX: con el lienzo y su estado
                    // Una raya finisima entre casilla y casilla: ORDENA la fila sin llamar la atencion.
                    using (SKPaint sep = new SKPaint { Color = Color.FromArgb(24, 150, 175, 225).Sk(), StrokeWidth = 1f })   // EN LINUX: Pen(color): la pluma de 1 de ancho en un SKPaint
                        for (int i = 1; i < n; i++)
                            Pixel.Linea(g, i * slot, 10, i * slot, h - 10, sep, suave, medio, copia);   // EN LINUX: g.DrawLine (Nativo/Pixel.cs)
                    for (int i = 0; i < n; i++)
                    {
                        char ch = Letters[i];
                        bool isTop = (ch == TopMark);
                        bool avail = (Available == null) || Available.Contains(ch);
                        RectangleF rL = new RectangleF(i * slot, 0, slot, altoL);
                        if (ch != Current && !(isTop && avail))   // la actual y la estrella encendida van en vivo
                        {
                            bool isVideo = (ch == VideoMark);
                            if (isTop) EstrellaGrabada(g, suave, medio, copia, tb, rL, Color.FromArgb(122, 116, 96), avail);   // EN LINUX: con el lienzo y su estado
                            else Grabada(g, ajuste, copia, medio, tb, isVideo ? lblVideo : ch.ToString(), isVideo ? fVideo : fMain,   // EN LINUX: con el lienzo y su estado
                                         rL, TonoLetra(ch, avail), avail);
                        }
                        if (bajo > 0f && fNum != null) Cuenta(g, ajuste, copia, medio, tb, ch, i, slot, h, bajo, avail);   // EN LINUX: con el lienzo y su estado
                    }
                }
            }

            // El numero de canciones que hay detras de una letra, debajo de ella y en su mismo color pero mas
            // apagado: el cliente ve de un vistazo donde esta lo gordo y deja de entrar a letras casi vacias.
            private void Cuenta(SKCanvas g, AjusteLetra ajuste, bool copia, bool medio, SKPaint b, char ch, int i, float slot, int h, float bajo, bool avail)   // EN LINUX: el lienzo de Skia, el estado del que llama que pesa en el texto (modo de letra, copia y medio pixel) y el pincel (SKPaint)
            {
                int cuantas = 0;
                if (Counts == null || !Counts.TryGetValue(ch, out cuantas) || cuantas <= 0) return;
                Color tono = TonoLetra(ch, avail);
                b.Color = Color.FromArgb(avail ? 185 : 105,
                                         (tono.R * 3 + 90) / 4, (tono.G * 3 + 105) / 4, (tono.B * 3 + 150) / 4).Sk();   // EN LINUX: el color del pincel, en Skia
                TextoGdiPlus.Escribe(g, RocolaOsP1024.Cuenta(cuentaCorta ? TextoCuentaCorta(cuantas) : TextoCuenta(cuantas), fNum), fNum, ajuste, b, new RectangleF(i * slot, h - bajo - (RocolaOs.Activo ? 3f : 1f), slot, bajo), sfCen, copia, medio);   // EN LINUX: g.DrawString(texto, letra, pincel, caja, formato) (Nativo/TextoGdiPlus.cs)   // ROCOLA OS g1693: (XP) TextoGdiPlus.Escribe(g, cuentaCorta ? TextoCuentaCorta(cuantas) : TextoCuenta(cuantas), fNum, ajuste, b, new RectangleF(i * slot, h - bajo - 1f, slot, bajo), sfCen, copia, medio);   // EN LINUX: g.DrawString(texto, letra, pincel, caja, formato) (Nativo/TextoGdiPlus.cs) — (la 55, EXT4) a 1024x768 la cuenta de la letra se esconde si su letra queda por debajo de 7 puntos (no se lee); a otra medida, el mismo texto; (la 59) el numero sin tocar la raya de abajo
            }
            // El hueco esta medido para CUATRO cifras. Una biblioteca con mas de 9999 canciones en una sola
            // letra escribiria un numero mas largo del que cabe, asi que a partir de ahi se dice en miles.
            // Con miles abreviados: 147, 2.3k, 12k... (cabe en lo que mide "8.8k"). Punto decimal, como el resto de la rocola.
            internal static string TextoCuentaCorta(int n)
            {
                if (n < 1000) return n.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (n < 9950) return (n / 1000.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "k";
                int miles = (n + 500) / 1000;
                return (miles > 999 ? 999 : miles).ToString(System.Globalization.CultureInfo.InvariantCulture) + "k";
            }
            private static string TextoCuenta(int n)
            {
                if (n < 10000) return n.ToString();
                int miles = n / 1000;
                return (miles > 999 ? 999 : miles) + "k";
            }

            public void Pinta(SKCanvas g) { RenderContent(g, AjusteLetra.DelSistema, false, Filtro.Bilineal, false, false); } private readonly CajaVista caja; public Rectangle Bounds { get { return caja.Bounds; } set { caja.Bounds = value; } } public int Left { get { return caja.Left; } set { caja.Left = value; } } public int Top { get { return caja.Top; } set { caja.Top = value; } } public int Width { get { return caja.Width; } set { caja.Width = value; } } public int Height { get { return caja.Height; } set { caja.Height = value; } } public void SetBounds(int x, int y, int width, int height) { caja.SetBounds(x, y, width, height); } public bool Visible { get { return caja.Visible; } set { caja.Visible = value; } } public void Invalidate() { caja.Invalidate(); } public void Invalidate(Rectangle rc) { caja.Invalidate(); } public int Bottom { get { return caja.Top + caja.Height; } } private Color backColor = CajaPieza.ColorDeFondo; public Color BackColor { get { return backColor; } set { if (backColor.Equals(value)) return; backColor = value; caja.Invalidate(); } } private Rocola.Nativo.Letra font; public Rocola.Nativo.Letra Font { get { return font ?? CajaPieza.LetraDeFabrica; } set { Rocola.Nativo.Letra antes = Font; if (value == null ? font != null : (font == null || !Letras.Iguales(value, font))) font = value; if (value == null || !Letras.Iguales(antes, value)) caja.Invalidate(); } }   // EN LINUX: protected override void OnPaint(PaintEventArgs e) { RenderContent(e.Graphics, false); }: la pinta la pantalla (IVista.Pinta) en su lienzo, con el estado del Graphics de un WM_PAINT (el de fabrica: modo de letra SystemDefault, sin copia, filtro bilineal, sin medio pixel); lo que XP le dejaba al Graphics (el suavizado) se iba con el. En la misma linea, lo que XP usa de este control por fuera y le daba Control: Bounds, Left, Top, Width, Height, SetBounds, Visible, Invalidate, Invalidate(Rectangle) (Form1.cs, el latido de la letra: como en la referencia, la vista se pinta entera; el rectangulo solo acotaba la region del WM_PAINT en Windows) y Bottom (Form1.Video.cs; con su CajaVista), el BackColor: un campo propio que repinta al cambiar (Control.OnBackColorChanged); el constructor de XP lo pone transparente, y la Font: Font -> Letra (Nativo/Letras.cs, rotulos-y-letras), con lo de Control.Font: sin la suya, la del dueno (propiedad ambiental), que es la de la ventana, que XP nunca cambia: Control.DefaultFont, la letra de fabrica de XP, el mismo objeto (CajaPieza.LetraDeFabrica: Microsoft Sans Serif de 8,25 puntos); con Font.Equals (Letras.Iguales); al ponerla, la propia solo cambia si es otra letra (una igual deja el objeto de antes) y avisa si la que se ve cambia (resolved.Equals(value)) (XP no le sobrescribe OnFontChanged: el de fabrica la repinta)
            // Casilla de la letra ACTUAL (para el pulso por GPU): centro/radio en coords del control.
            // false si no aplica (la actual es TOP, que lleva su propio halo dorado, o no esta en la tira).
            public bool GetCurrentGlow(out float cx, out float cy, out float r)
            {
                cx = cy = r = 0f;
                int n = Letters.Length; if (n == 0 || Width < 4 || Height < 4) return false;
                if (Current == TopMark) return false;
                int i = Letters.IndexOf(Current); if (i < 0) return false;
                float slot = (float)Width / n;
                float altoL = Height - AltoCuenta(slot, Height);
                cx = XCapsula(i, slot) + slot / 2f; cy = altoL / 2f;   // mientras se desliza, el halo va con ella
                r = Math.Max(slot, altoL) * 0.75f;
                return true;
            }
            // Casilla del marcador TOP (para su dorado pulsante por GPU); false si TOP no esta disponible.
            public bool GetTopGlow(out float cx, out float cy, out float r)
            {
                cx = cy = r = 0f;
                int n = Letters.Length; if (n == 0 || Width < 4 || Height < 4) return false;
                if (Available == null || !Available.Contains(TopMark) || RocolaOsParedSinLetras(Current)) return false;   // ROCOLA OS g241: (XP) if (Available == null || !Available.Contains(TopMark)) return false; — en una pared del buscador no hay barra: ni el dorado de TOP (RocolaOs/RocolaOs.ParedLetrero.cs; de XP, false)
                int i = Letters.IndexOf(TopMark); if (i < 0) return false;
                float slot = (float)Width / n;
                float altoL = Height - AltoCuenta(slot, Height);
                cx = i * slot + slot / 2f; cy = altoL / 2f;
                r = Math.Max(slot, altoL) * 0.75f;
                return true;
            }
            // QUE TROZOS DE LA BARRA CAMBIAN DE UN CUADRO A OTRO.
            //
            // Solo dos laten: la casilla elegida y la estrellita de LO MAS SONADO. Las otras veintiocho letras
            // viven en una tira ya horneada que no se mueve. Repintar la barra ENTERA por esos dos latidos
            // costaba el triple de lo necesario -0.35 ms contra 0.11 en una barra de 1024 px- y eso son
            // veinticuatro veces por segundo, todo el rato que la rocola esta encendida.
            //
            // Devuelve false cuando hay que repintarla entera: mientras la capsula viaja de una letra a otra
            // cambia media barra, y ahi no hay atajo que valga.
            public bool ZonasLatido(out Rectangle uno, out Rectangle dos)
            {
                uno = Rectangle.Empty; dos = Rectangle.Empty;
                if (Width < 8 || Height < 8) return false;
                if (AnimViva) return false;
                float cx, cy, r;
                if (GetCurrentGlow(out cx, out cy, out r)) uno = CajaLatido(cx, r);
                if (GetTopGlow(out cx, out cy, out r)) dos = CajaLatido(cx, r);
                return uno.Width > 0 || dos.Width > 0;
            }
            private Rectangle CajaLatido(float cx, float r)
            {
                int x = (int)(cx - r) - 2, an = (int)(r * 2) + 5;   // con aire: el halo se sale de la casilla
                if (x < 0) { an += x; x = 0; }
                if (x + an > Width) an = Width - x;
                return (an < 1) ? Rectangle.Empty : new Rectangle(x, 0, an, Height);
            }

            // La X de la casilla elegida AHORA MISMO: mientras dura el deslizamiento va entre la casilla que
            // se deja y la que se elige; el resto del tiempo es la de destino y punto.
            private float XCapsula(int iDestino, float slot)
            {
                float paso = AnimPaso;
                if (paso >= 1f) return iDestino * slot;
                int iDe = (Letters != null) ? Letters.IndexOf(animDesde) : -1;
                if (iDe < 0) return iDestino * slot;
                return (iDe + (iDestino - iDe) * paso) * slot;
            }

            // Dibuja la barra de letras en cualquier Graphics (el control, o la textura de UI del modo GPU).
            // forGpu=true: brillos FIJOS (mitad del pulso) en la textura; el pulso vivo lo ponen los halos por
            // quad (GetCurrentGlow/GetTopGlow) -> la textura de UI ya no se rehace ~13 veces/seg por esta barra.
            public void RenderContent(SKCanvas g, AjusteLetra ajuste, bool copia, Filtro filtro, bool medio, bool forGpu)   // EN LINUX: el lienzo de Skia (con su matriz y su recorte) y el estado del Graphics del que llama que aqui no se pone: el modo de letra, la copia, el filtro (el de la tira, DrawImageUnscaled) y el medio pixel. El suavizado se pone aqui (AntiAlias) y XP lo deja puesto en el Graphics (si la barra tiene medida y letras): quien la llama lo pone despues; la llaman directo su Pinta (el OnPaint de XP) y DrawCtrlOverlay (Form1.Video.cs)
            {
                int w = Width, h = Height, n = (Letters == null) ? 0 : Letters.Length;
                if (w < 4 || h < 4 || n == 0 || RocolaOsParedLetrero(Current, g, ajuste, copia, medio, w, h)) return;   // ROCOLA OS g240: (XP) if (w < 4 || h < 4 || n == 0) return; — en una pared del buscador (Spotify) no va el abecedario: el letrero «REGRESAR AL BUSCADOR» con el boton rojo (RocolaOs/RocolaOs.ParedLetrero.cs; de XP, false)
                bool suave = true;   // EN LINUX: g.SmoothingMode = SmoothingMode.AntiAlias: el estado del dibujo en variables
                float slot = (float)w / n;
                double pulse = forGpu ? 0.45 : 0.5 + 0.5 * Math.Sin(Phase * 2.2);
                EnsureRes();
                AjustaFuentes(ajuste, slot, h);   // EN LINUX: mide con el modo de letra del que llama
                float bajo = AltoCuenta(slot, h);
                float altoL = h - bajo;
#if ROCOLA_GPU
                if (forGpu && LupaGpu) { RenderLupa(g, suave, ajuste, copia, filtro, medio, w, h, n, slot, altoL, bajo); return; }   // Ctrl+F3 -> Pantalla (abajo)   // EN LINUX: con el lienzo y su estado
#endif

                // TIRA CACHEADA: el riel y las ~28 letras solo se redibujan al cambiar letra/tamano/datos.
                // Por cuadro: copiar la tira + la letra ACTUAL con su capsula + la estrella (antes: ~28 textos).
                int availN = (Available == null) ? -1 : Available.Count;
                int datos = FirmaDatos();
                if (stripCache == null || scW != w || scH != h || scCur != Current || scLetters != Letters
                    || scAvailN != availN || scDatos != datos)
                {
                    RebuildStrip(w, h, n, slot);
                    scW = w; scH = h; scCur = Current; scLetters = Letters; scAvailN = availN; scDatos = datos;
                }
                Imagenes.Pinta(g, stripCache, new SKRect(0, 0, stripCache.Width, stripCache.Height), new SKRect(0, 0, stripCache.Width, stripCache.Height), filtro, medio, copia);   // EN LINUX: g.DrawImageUnscaled(stripCache, 0, 0): entera en ese punto, con el filtro, el medio pixel y la copia del que llama (Nativo/Imagenes.cs)

                // LA CASILLA ELEGIDA: una capsula de NEON, del mismo material que la aurora del fondo -halo por
                // fuera, contorno encendido y el centro casi vacio- en vez de una caja azul plana.
                for (int i = 0; i < n; i++)
                {
                    char ch = Letters[i];
                    if (ch != Current || ch == TopMark) continue;   // TOP lo dibuja el bloque dorado
                    bool isVideo = (ch == VideoMark);
                    string lbl = isVideo ? lblVideo : ch.ToString();
                    Rocola.Nativo.Letra useF = isVideo ? fVideo : fMain;   // EN LINUX: Font -> Letra
                    float paso = AnimPaso, xCap = XCapsula(i, slot);
                    RectangleF slotRect = new RectangleF(i * slot, 0, slot, altoL);
                    // Mientras la capsula viaja, la letra de destino no puede quedarse en blanco: la tira
                    // cacheada la deja fuera (es la elegida), asi que aqui se dibuja con su color normal y se
                    // va poniendo blanca conforme la capsula llega.
                    if (paso < 1f)
                    {
                        // Se reusa la brocha de siempre: Grabada le pone el color que necesita, y mas abajo se
                        // le vuelve a poner el suyo antes de usarla. Una brocha nueva por cuadro seria basura
                        // para el recolector justo mientras algo se esta moviendo.
                        bool hayD = (Available == null) || Available.Contains(ch);
                        Grabada(g, ajuste, copia, medio, whiteB, lbl, useF, slotRect, TonoLetra(ch, hayD), hayD);   // EN LINUX: con el lienzo y su estado
                    }
                    RectangleF box = new RectangleF(xCap + 3.5f, 3.5f, slot - 7f, altoL - 7f);
                    if (pulsePath == null || box != pulseBox)   // misma casilla -> misma trayectoria
                    {
                        if (pulsePath != null) pulsePath.Dispose();
                        pulsePath = RoundRectF(box, 9);
                        pulseBox = box;
                    }
                    if (pulseBrush == null) pulseBrush = new SKPaint { Color = Color.Black.Sk() };   // EN LINUX: new SolidBrush(Color.Black)
                    if (pulsePen == null) pulsePen = new SKPaint { Color = Color.Black.Sk(), StrokeWidth = 2.6f };   // EN LINUX: new Pen(Color.Black, 2.6f): la pluma en un SKPaint (Pixel.Traza le pone el minimo de un pixel y el limite de esquinas de GDI+)
                    pulsePen.StrokeJoin = SKStrokeJoin.Round;   // EN LINUX: LineJoin.Round
                    for (int k = 5; k >= 1; k--)   // el halo: pasadas cada vez mas anchas y mas tenues
                    {
                        pulsePen.Color = Color.FromArgb(9 + (int)(pulse * 7 * (6 - k)), 120, 190, 255).Sk();   // EN LINUX: el color de la pluma, en Skia
                        pulsePen.StrokeWidth = k * 2.4f;   // EN LINUX: Pen.Width
                        Pixel.Traza(g, pulsePath, pulsePen, suave, medio, copia);   // EN LINUX: g.DrawPath (Nativo/Pixel.cs)
                    }
                    pulseBrush.Color = Color.FromArgb(26 + (int)(pulse * 30), 70, 150, 240).Sk();   // EN LINUX: el color del pincel, en Skia
                    Pixel.Rellena(g, pulsePath, pulseBrush, suave, medio, copia);   // EN LINUX: g.FillPath
                    pulsePen.Color = Color.FromArgb(120 + (int)(pulse * 70), 130, 200, 255).Sk(); pulsePen.StrokeWidth = 2.6f;   // EN LINUX: el color y el ancho de la pluma
                    Pixel.Traza(g, pulsePath, pulsePen, suave, medio, copia);   // EN LINUX: g.DrawPath
                    pulsePen.Color = Color.FromArgb(215 + (int)(pulse * 40), 225, 242, 255).Sk(); pulsePen.StrokeWidth = 1.1f;   // EN LINUX: el color y el ancho de la pluma
                    Pixel.Traza(g, pulsePath, pulsePen, suave, medio, copia);   // EN LINUX: g.DrawPath
                    whiteB.Color = ((paso >= 1f) ? Color.White : Color.FromArgb((int)(255 * paso), 255, 255, 255)).Sk();   // EN LINUX: el color del pincel, en Skia
                    TextoGdiPlus.Escribe(g, lbl, useF, ajuste, whiteB, slotRect, sfCen, copia, medio);   // EN LINUX: g.DrawString(texto, letra, pincel, caja, formato) (Nativo/TextoGdiPlus.cs)
                    break;
                }

                // LA ESTRELLITA DORADA de "lo mas sonado": siempre pulsando para llamar la atencion del
                // cliente (solo si hay algo dentro). Se dibuja en vivo este o no seleccionada.
                int topI = Letters.IndexOf(TopMark);
                if (topI >= 0 && Available != null && Available.Contains(TopMark))
                {
                    RectangleF gsl = new RectangleF(topI * slot, 0, slot, altoL);
                    double gpu = forGpu ? 0.5 : 0.5 + 0.5 * Math.Sin(Phase * 2.6);   // GPU: brillo FIJO en la textura (el pulso dorado lo pone el halo por quad, GetTopGlow)
                    bool topSel = (Current == TopMark);
                    if (goldTextBrush == null) goldTextBrush = new SKPaint { Color = Color.Black.Sk() };   // EN LINUX: new SolidBrush(Color.Black)
                    if (topSel)
                    {
                        // SELECCIONADA: capsula dorada, del mismo corte que la de neon de las letras.
                        RectangleF gbx = new RectangleF(XCapsula(topI, slot) + 3.5f, 3.5f, gsl.Width - 7f, altoL - 7f);
                        int ga = 80 + (int)(gpu * 150);
                        if (goldPath == null || gbx != goldBox) { if (goldPath != null) goldPath.Dispose(); goldPath = RoundRectF(gbx, 9); goldBox = gbx; }
                        if (goldBrush == null) goldBrush = new SKPaint { Color = Color.Black.Sk() };   // EN LINUX: new SolidBrush(Color.Black)
                        if (goldPen == null) goldPen = new SKPaint { Color = Color.Black.Sk(), StrokeWidth = 2.2f };   // EN LINUX: new Pen(Color.Black, 2.2f): la pluma en un SKPaint
                        goldPen.StrokeJoin = SKStrokeJoin.Round;   // EN LINUX: LineJoin.Round
                        goldBrush.Color = Color.FromArgb(ga, 255, 200, 40).Sk();   // EN LINUX: el color del pincel, en Skia
                        goldPen.Color = Color.FromArgb(235, 255, 228, 130).Sk(); goldPen.StrokeWidth = 2.2f;   // EN LINUX: el color y el ancho de la pluma
                        Pixel.Rellena(g, goldPath, goldBrush, suave, medio, copia);   // EN LINUX: g.FillPath (Nativo/Pixel.cs)
                        Pixel.Traza(g, goldPath, goldPen, suave, medio, copia);   // EN LINUX: g.DrawPath
                        goldTextBrush.Color = Color.White.Sk();   // EN LINUX: el color del pincel, en Skia
                        Estrella(g, suave, medio, copia, goldTextBrush, gsl, 0f, 0f);   // EN LINUX: con el lienzo y su estado
                    }
                    else
                    {
                        // NO seleccionada: brilla SOLO la estrella (sin caja, para no confundir con seleccion).
                        // halo dorado tenue (4 pasadas desplazadas) + la estrella dorada pulsante encima.
                        int hAlpha = 35 + (int)(gpu * 55);
                        goldTextBrush.Color = Color.FromArgb(hAlpha, 255, 205, 90).Sk();   // EN LINUX: el color del pincel, en Skia
                        Estrella(g, suave, medio, copia, goldTextBrush, gsl, -1f, 0f);   // EN LINUX: con el lienzo y su estado
                        Estrella(g, suave, medio, copia, goldTextBrush, gsl, 1f, 0f);   // EN LINUX: con el lienzo y su estado
                        Estrella(g, suave, medio, copia, goldTextBrush, gsl, 0f, -1f);   // EN LINUX: con el lienzo y su estado
                        Estrella(g, suave, medio, copia, goldTextBrush, gsl, 0f, 1f);   // EN LINUX: con el lienzo y su estado
                        int gb = 60 + (int)(gpu * 70); if (gb > 255) gb = 255;
                        goldTextBrush.Color = Color.FromArgb(255, 255, 210, gb).Sk();   // dorado pulsante brillante   // EN LINUX: el color del pincel, en Skia
                        Estrella(g, suave, medio, copia, goldTextBrush, gsl, 0f, 0f);   // EN LINUX: con el lienzo y su estado
                    }
                }
            }

            private static SKPath RoundRectF(RectangleF r, int radius)   // EN LINUX: da un SKPath
            {
                SKPath p = new SKPath { FillType = SKPathFillType.EvenOdd };   // EN LINUX: new GraphicsPath(): su relleno de fabrica (Alternate) es par-impar
                float d = radius * 2;
                if (d > r.Height) d = r.Height;
                if (d > r.Width) d = r.Width;
                if (d < 2) d = 2;
                p.ArcTo(new SKRect(r.X, r.Y, r.X + d, r.Y + d), 180, 90, true);   // EN LINUX: p.AddArc(x, y, d, d, 180, 90): el primero empieza la figura
                p.ArcTo(new SKRect(r.Right - d, r.Y, r.Right - d + d, r.Y + d), 270, 90, false);   // EN LINUX: p.AddArc: como GDI+, se une con una linea al punto anterior de la figura abierta
                p.ArcTo(new SKRect(r.Right - d, r.Bottom - d, r.Right - d + d, r.Bottom - d + d), 0, 90, false);   // EN LINUX: p.AddArc, unido al anterior
                p.ArcTo(new SKRect(r.X, r.Bottom - d, r.X + d, r.Bottom - d + d), 90, 90, false);   // EN LINUX: p.AddArc, unido al anterior
                p.Close();   // EN LINUX: p.CloseFigure()
                return p;
            }
#if ROCOLA_GPU
            // ---------- LA LUPA (solo con tarjeta grafica: Ctrl+F3 -> Pantalla, PantallaVivaGpu.cs) ----------
            // La letra elegida y sus vecinas se dibujan mas grandes, como bajo una lupa que viaja con la capsula, y una
            // rayita debajo de cada letra dice cuanta musica tiene comparada con la que mas tiene. Va en su PROPIA
            // tira (lupaCache): la de siempre, la del dibujo por procesador, no se toca ni se rehace por esto. Y como
            // la barra por tarjeta se hornea en la textura de la interfaz, esto solo cuesta al cambiar de letra (y en
            // los cuadros que dura el deslizamiento de la capsula), nunca en un cuadro quieto.
            public bool LupaGpu;
            internal const float LupaMax = .45f;     // cuanto crece la del centro (un 45 %: mas, y la letra roza la capsula)
            internal const float LupaAncho = 1.6f;   // y a cuantas casillas llega: a dos ya casi no crece, a tres nada
            private SKBitmap lupaCache; private int luW = -1, luH = -1, luAvailN = -2, luDatos, luCentro = int.MinValue;   // EN LINUX: Bitmap -> SKBitmap
            private char luCur = '\0'; private string luLetters;
            private readonly Dictionary<char, float> anchoLetra = new Dictionary<char, float>(); private Rocola.Nativo.Letra anchoDe;   // EN LINUX: Font -> Letra

            // Cuanto crece una letra que esta a 'd' casillas del centro de la lupa (1 = nada).
            internal static float EscalaLupa(float d) { return 1f + LupaMax * (float)Math.Exp(-(d / LupaAncho) * (d / LupaAncho)); }
            // ...pero sin salirse de su casilla ni de la barra: 'ancho' es lo que mide la letra sin crecer.
            internal static float TopeLupa(float s, float ancho, float slot, float alto, float altoL)
            {
                if (ancho > 0f) s = Math.Min(s, Math.Max(1f, (slot - 3f) / ancho));
                if (alto > 0f) s = Math.Min(s, Math.Max(1f, (altoL - 3f) / alto));
                return s;
            }
            // Lo que mide de verdad el dibujo de una letra (sin el aire que le pone GDI+ a los lados). Se mide una vez
            // por letra y cuerpo.
            private float AnchoDe(AjusteLetra ajuste, string lbl, Rocola.Nativo.Letra f)   // EN LINUX: el Graphics solo media: su modo de letra, como parametro; la Letra
            {
                if (!ReferenceEquals(anchoDe, fMain)) { anchoLetra.Clear(); anchoDe = fMain; }
                char k = (lbl.Length == 1) ? lbl[0] : '\u0001';   // "VIDEO" va por su cuenta
                float a;
                if (anchoLetra.TryGetValue(k, out a)) return a;
                a = TextoGdiPlus.Mide(lbl, f, ajuste, new SizeF(0, 0), FormatoTexto.TipograficoCompartido).Width;   // EN LINUX: g.MeasureString(lbl, f, PointF.Empty, StringFormat.GenericTypographic): sin caja, con EL tipografico compartido (el mismo objeto: con lo que otros le hayan cambiado)
                anchoLetra[k] = a;
                return a;
            }
            // Lo que crece la letra de la casilla 'i' con la lupa centrada en 'centro' (en casillas, 0.5 = el medio
            // de la primera).
            private float EscalaDe(AjusteLetra ajuste, int i, float centro, float slot, float altoL)   // EN LINUX: el Graphics solo media: su modo de letra, como parametro
            {
                char ch = Letters[i];
                float s = EscalaLupa(i + .5f - centro);
                if (ch == TopMark) return TopeLupa(s, radioEstrella * 2f, slot, radioEstrella * 2f, altoL);
                bool isVideo = (ch == VideoMark);
                Rocola.Nativo.Letra f = isVideo ? fVideo : fMain;   // EN LINUX: Font -> Letra
                string lbl = isVideo ? lblVideo : ch.ToString();
                float alto = f.Puntos * 96f / 72f * .78f;   // lo que sube una mayuscula, mas o menos   // EN LINUX: f.SizeInPoints * g.DpiY / 72f * .78f: los puntos de la Letra y los 96 puntos por pulgada de la rocola en XP (g.DpiY)
                return TopeLupa(s, AnchoDe(ajuste, lbl, f), slot, alto, altoL);   // EN LINUX: con el modo de letra
            }
            // Dibuja 'accion' con el lienzo agrandado 's' veces alrededor del centro de 'r'.
            private delegate void Dibujo();
            private static void Agrandado(SKCanvas g, RectangleF r, float s, Dibujo accion)   // EN LINUX: el lienzo de Skia
            {
                if (s <= 1.001f) { accion(); return; }
                int st = g.Save();   // EN LINUX: g.Save(): la matriz y el recorte del lienzo (el resto del estado va en variables y la accion no lo cambia)
                float cx = r.X + r.Width * .5f, cy = r.Y + r.Height * .5f;
                g.Translate(cx, cy); g.Scale(s, s); g.Translate(-cx, -cy);   // EN LINUX: TranslateTransform, ScaleTransform y TranslateTransform
                accion();
                g.RestoreToCount(st);   // EN LINUX: g.Restore(st)
            }

            private void RenderLupa(SKCanvas g, bool suave, AjusteLetra ajuste, bool copia, Filtro filtro, bool medio, int w, int h, int n, float slot, float altoL, float bajo)   // EN LINUX: el lienzo de Skia y el estado de RenderContent (el suavizado que ella pone y el modo de letra, la copia, el filtro y el medio pixel del que la llama)
            {
                const double pulse = 0.45;   // brillo FIJO, como en el camino de la tarjeta de siempre (el pulso va por halo)
                int iCur = Letters.IndexOf(Current);
                float centro = (iCur >= 0) ? XCapsula(iCur, slot) / slot + .5f : -100f;   // la lupa va con la capsula
                int availN = (Available == null) ? -1 : Available.Count;
                int datos = FirmaDatos();
                int cq = (int)Math.Round(centro * 64f);
                if (lupaCache == null || luW != w || luH != h || luCur != Current || luLetters != Letters
                    || luAvailN != availN || luDatos != datos || luCentro != cq)
                {
                    RebuildLupa(ajuste, w, h, n, slot, altoL, bajo, centro);   // EN LINUX: el Graphics solo servia para medir: su modo de letra
                    luW = w; luH = h; luCur = Current; luLetters = Letters; luAvailN = availN; luDatos = datos; luCentro = cq;
                }
                Imagenes.Pinta(g, lupaCache, new SKRect(0, 0, lupaCache.Width, lupaCache.Height), new SKRect(0, 0, lupaCache.Width, lupaCache.Height), filtro, medio, copia);   // EN LINUX: g.DrawImageUnscaled(lupaCache, 0, 0): entera en ese punto, con el filtro, el medio pixel y la copia del que llama (Nativo/Imagenes.cs)

                // LA CASILLA ELEGIDA: la misma capsula de neon, y la letra agrandada.
                for (int i = 0; i < n; i++)
                {
                    char ch = Letters[i];
                    if (ch != Current || ch == TopMark) continue;
                    bool isVideo = (ch == VideoMark);
                    string lbl = isVideo ? lblVideo : ch.ToString();
                    Rocola.Nativo.Letra useF = isVideo ? fVideo : fMain;   // EN LINUX: Font -> Letra
                    float paso = AnimPaso, xCap = XCapsula(i, slot);
                    RectangleF slotRect = new RectangleF(i * slot, 0, slot, altoL);
                    float s = EscalaDe(ajuste, i, centro, slot, altoL);   // EN LINUX: con el modo de letra
                    if (paso < 1f)
                    {
                        bool hayD = (Available == null) || Available.Contains(ch);
                        Color tono = TonoLetra(ch, hayD);
                        Agrandado(g, slotRect, s, delegate { Grabada(g, ajuste, copia, medio, whiteB, lbl, useF, slotRect, tono, hayD); });   // EN LINUX: con el lienzo y su estado
                    }
                    RectangleF box = new RectangleF(xCap + 3.5f, 3.5f, slot - 7f, altoL - 7f);
                    if (pulsePath == null || box != pulseBox)
                    {
                        if (pulsePath != null) pulsePath.Dispose();
                        pulsePath = RoundRectF(box, 9);
                        pulseBox = box;
                    }
                    if (pulseBrush == null) pulseBrush = new SKPaint { Color = Color.Black.Sk() };   // EN LINUX: new SolidBrush(Color.Black)
                    if (pulsePen == null) pulsePen = new SKPaint { Color = Color.Black.Sk(), StrokeWidth = 2.6f };   // EN LINUX: new Pen(Color.Black, 2.6f): la pluma en un SKPaint (Pixel.Traza le pone el minimo de un pixel y el limite de esquinas de GDI+)
                    pulsePen.StrokeJoin = SKStrokeJoin.Round;   // EN LINUX: LineJoin.Round
                    for (int k = 5; k >= 1; k--)
                    {
                        pulsePen.Color = Color.FromArgb(9 + (int)(pulse * 7 * (6 - k)), 120, 190, 255).Sk();   // EN LINUX: el color de la pluma, en Skia
                        pulsePen.StrokeWidth = k * 2.4f;   // EN LINUX: Pen.Width
                        Pixel.Traza(g, pulsePath, pulsePen, suave, medio, copia);   // EN LINUX: g.DrawPath (Nativo/Pixel.cs)
                    }
                    pulseBrush.Color = Color.FromArgb(26 + (int)(pulse * 30), 70, 150, 240).Sk();   // EN LINUX: el color del pincel, en Skia
                    Pixel.Rellena(g, pulsePath, pulseBrush, suave, medio, copia);   // EN LINUX: g.FillPath
                    pulsePen.Color = Color.FromArgb(120 + (int)(pulse * 70), 130, 200, 255).Sk(); pulsePen.StrokeWidth = 2.6f;   // EN LINUX: el color y el ancho de la pluma
                    Pixel.Traza(g, pulsePath, pulsePen, suave, medio, copia);   // EN LINUX: g.DrawPath
                    pulsePen.Color = Color.FromArgb(215 + (int)(pulse * 40), 225, 242, 255).Sk(); pulsePen.StrokeWidth = 1.1f;   // EN LINUX: el color y el ancho de la pluma
                    Pixel.Traza(g, pulsePath, pulsePen, suave, medio, copia);   // EN LINUX: g.DrawPath
                    whiteB.Color = ((paso >= 1f) ? Color.White : Color.FromArgb((int)(255 * paso), 255, 255, 255)).Sk();   // EN LINUX: el color del pincel, en Skia
                    Agrandado(g, slotRect, s, delegate { TextoGdiPlus.Escribe(g, lbl, useF, ajuste, whiteB, slotRect, sfCen, copia, medio); });   // EN LINUX: g.DrawString(texto, letra, pincel, caja, formato) (Nativo/TextoGdiPlus.cs)
                    break;
                }

                // LA ESTRELLITA DORADA de "lo mas sonado", tambien bajo la lupa si esta cerca.
                int topI = Letters.IndexOf(TopMark);
                if (topI >= 0 && Available != null && Available.Contains(TopMark))
                {
                    RectangleF gsl = new RectangleF(topI * slot, 0, slot, altoL);
                    const double gpu = 0.5;
                    bool topSel = (Current == TopMark);
                    if (goldTextBrush == null) goldTextBrush = new SKPaint { Color = Color.Black.Sk() };   // EN LINUX: new SolidBrush(Color.Black)
                    float r0 = radioEstrella;
                    radioEstrella = r0 * EscalaDe(ajuste, topI, centro, slot, altoL);   // EN LINUX: con el modo de letra
                    if (topSel)
                    {
                        RectangleF gbx = new RectangleF(XCapsula(topI, slot) + 3.5f, 3.5f, gsl.Width - 7f, altoL - 7f);
                        int ga = 80 + (int)(gpu * 150);
                        if (goldPath == null || gbx != goldBox) { if (goldPath != null) goldPath.Dispose(); goldPath = RoundRectF(gbx, 9); goldBox = gbx; }
                        if (goldBrush == null) goldBrush = new SKPaint { Color = Color.Black.Sk() };   // EN LINUX: new SolidBrush(Color.Black)
                        if (goldPen == null) goldPen = new SKPaint { Color = Color.Black.Sk(), StrokeWidth = 2.2f };   // EN LINUX: new Pen(Color.Black, 2.2f): la pluma en un SKPaint
                        goldPen.StrokeJoin = SKStrokeJoin.Round;   // EN LINUX: LineJoin.Round
                        goldBrush.Color = Color.FromArgb(ga, 255, 200, 40).Sk();   // EN LINUX: el color del pincel, en Skia
                        goldPen.Color = Color.FromArgb(235, 255, 228, 130).Sk(); goldPen.StrokeWidth = 2.2f;   // EN LINUX: el color y el ancho de la pluma
                        Pixel.Rellena(g, goldPath, goldBrush, suave, medio, copia);   // EN LINUX: g.FillPath (Nativo/Pixel.cs)
                        Pixel.Traza(g, goldPath, goldPen, suave, medio, copia);   // EN LINUX: g.DrawPath
                        goldTextBrush.Color = Color.White.Sk();   // EN LINUX: el color del pincel, en Skia
                        Estrella(g, suave, medio, copia, goldTextBrush, gsl, 0f, 0f);   // EN LINUX: con el lienzo y su estado
                    }
                    else
                    {
                        int hAlpha = 35 + (int)(gpu * 55);
                        goldTextBrush.Color = Color.FromArgb(hAlpha, 255, 205, 90).Sk();   // EN LINUX: el color del pincel, en Skia
                        Estrella(g, suave, medio, copia, goldTextBrush, gsl, -1f, 0f);   // EN LINUX: con el lienzo y su estado
                        Estrella(g, suave, medio, copia, goldTextBrush, gsl, 1f, 0f);   // EN LINUX: con el lienzo y su estado
                        Estrella(g, suave, medio, copia, goldTextBrush, gsl, 0f, -1f);   // EN LINUX: con el lienzo y su estado
                        Estrella(g, suave, medio, copia, goldTextBrush, gsl, 0f, 1f);   // EN LINUX: con el lienzo y su estado
                        int gb = 60 + (int)(gpu * 70); if (gb > 255) gb = 255;
                        goldTextBrush.Color = Color.FromArgb(255, 255, 210, gb).Sk();   // EN LINUX: el color del pincel, en Skia
                        Estrella(g, suave, medio, copia, goldTextBrush, gsl, 0f, 0f);   // EN LINUX: con el lienzo y su estado
                    }
                    radioEstrella = r0;
                }
            }

            // La tira de la lupa: el mismo riel y las mismas letras que RebuildStrip, pero cada letra crecida segun lo
            // cerca que este del centro, y la rayita de cuanta musica tiene cada una.
            private void RebuildLupa(AjusteLetra ajusteMide, int w, int h, int n, float slot, float altoL, float bajo, float centro)   // EN LINUX: gMide solo servia para medir: su modo de letra
            {
                if (lupaCache == null || lupaCache.Width != w || lupaCache.Height != h)
                {
                    if (lupaCache != null) lupaCache.Dispose();
                    lupaCache = Mapas.Nuevo(w, h);   // EN LINUX: new Bitmap(w, h, PixelFormat.Format32bppPArgb): transparente, BGRA premultiplicado (Nativo/Mapas.cs)
                }
                // Lo que mas tiene una letra: la rayita de cada una se mide contra eso.
                int mas = 0;
                if (Counts != null)
                    for (int i = 0; i < n; i++) { int c; if (Counts.TryGetValue(Letters[i], out c) && c > mas) mas = c; }
                using (SKCanvas g = new SKCanvas(lupaCache))   // EN LINUX: Graphics.FromImage(lupaCache): un lienzo nuevo; su estado va en variables (abajo)
                using (SKPaint tb = new SKPaint { Color = Color.White.Sk() })   // EN LINUX: SolidBrush
                {
                    g.Clear(Color.Transparent.Sk());   // EN LINUX: g.Clear(Color.Transparent)
                    bool suave = true, copia = false, medio = false; AjusteLetra ajuste = AjusteLetra.DelSistema;   // EN LINUX: g.SmoothingMode = SmoothingMode.AntiAlias; y lo demas del estado de un Graphics nuevo, el de fabrica (SourceOver, PixelOffsetMode.Default y TextRenderingHint.SystemDefault), en variables
                    Riel(g, suave, medio, copia, w, h);   // EN LINUX: con el lienzo y su estado
                    using (SKPaint sep = new SKPaint { Color = Color.FromArgb(24, 150, 175, 225).Sk(), StrokeWidth = 1f })   // EN LINUX: Pen(color): la pluma de 1 de ancho en un SKPaint
                        for (int i = 1; i < n; i++)
                            Pixel.Linea(g, i * slot, 10, i * slot, h - 10, sep, suave, medio, copia);   // EN LINUX: g.DrawLine (Nativo/Pixel.cs)
                    float grueso = Math.Max(1.5f, h * .035f);
                    float yRaya = (bajo > 0f) ? altoL - grueso * .5f - (RocolaOs.Activo ? 1.5f : 0f) : h - grueso - 2f;   // ROCOLA OS g2477: (XP) float yRaya = (bajo > 0f) ? altoL - grueso * .5f : h - grueso - 2f; — (la 59) la rayita no toca el numero
                    for (int i = 0; i < n; i++)
                    {
                        char ch = Letters[i];
                        bool isTop = (ch == TopMark);
                        bool avail = (Available == null) || Available.Contains(ch);
                        RectangleF rL = new RectangleF(i * slot, 0, slot, altoL);
                        if (ch != Current && !(isTop && avail))
                        {
                            bool isVideo = (ch == VideoMark);
                            float s = EscalaDe(ajusteMide, i, centro, slot, altoL);   // EN LINUX: con el modo de letra del que llama a RenderLupa (gMide)
                            if (isTop)
                            {
                                float r0 = radioEstrella; radioEstrella = r0 * s;
                                EstrellaGrabada(g, suave, medio, copia, tb, rL, Color.FromArgb(122, 116, 96), avail);   // EN LINUX: con el lienzo y su estado
                                radioEstrella = r0;
                            }
                            else
                            {
                                string lbl = isVideo ? lblVideo : ch.ToString();
                                Rocola.Nativo.Letra f = isVideo ? fVideo : fMain;   // EN LINUX: Font -> Letra
                                Color tono = TonoLetra(ch, avail);
                                Agrandado(g, rL, s, delegate { Grabada(g, ajuste, copia, medio, tb, lbl, f, rL, tono, avail); });   // EN LINUX: con el lienzo y su estado
                            }
                        }
                        if (bajo > 0f && fNum != null) Cuenta(g, ajuste, copia, medio, tb, ch, i, slot, h, bajo, avail);   // EN LINUX: con el lienzo y su estado
                        // LA RAYITA: cuanta musica hay detras de esta letra, contra la que mas tiene.
                        int cuantas = 0;
                        if (mas > 0 && Counts != null && Counts.TryGetValue(ch, out cuantas) && cuantas > 0)
                        {
                            float largo = RayaLupa(cuantas, mas, slot); if (RocolaOs.Activo && fNum != null && bajo > 0f && largo < TextoGdiPlus.Mide(TextoCuenta(cuantas), fNum, ajuste, SizeF.Empty, null).Width) continue;   // ROCOLA OS g2478: (XP) float largo = RayaLupa(cuantas, mas, slot); — (la 59) sin la rayita mas corta que su numero (parecia un acento)
                            Color tono = TonoLetra(ch, avail);
                            tb.Color = Color.FromArgb(avail ? 170 : 80, tono).Sk();   // EN LINUX: el color del pincel, en Skia
                            Pixel.Rellena(g, new RectangleF(i * slot + (slot - largo) * .5f, yRaya - grueso * .5f, largo, grueso), tb, suave, medio, copia);   // EN LINUX: g.FillRectangle(pincel, x, y, ancho, alto) (Nativo/Pixel.cs)
                        }
                    }
                }
            }
            // Lo larga que es la rayita de una letra: proporcional a lo que tiene, y al menos 3 px para que se vea
            // que hay algo.
            internal static float RayaLupa(int cuantas, int mas, float slot)
            {
                if (cuantas <= 0 || mas <= 0) return 0f;
                float max = Math.Max(3f, slot - 10f);
                return Math.Max(3f, max * Math.Min(1f, cuantas / (float)mas));
            }
#endif
        }

        // ==========  ENCABEZADO DE LA SECCION  ==========
        // Antes era una etiqueta de texto plano: "LO MAS SONADO    -    pagina 1 de 3". Ahora el nombre de la
        // seccion va en SU color -el mismo que la letra luce en la barra de arriba- y las paginas se ven de un
        // vistazo como puntitos: cuantas hay y en cual estas se sabe sin leer, que es lo que le sirve a alguien
        // que esta de pie delante de la maquina.
        private class HeaderView : IVista, IDisposable   // EN LINUX: : Control -> sin herencia (port nativo, vistas-disco: W3a): una vista de la pantalla nativa (Nativo/IVista.cs) con su CajaVista; la pantalla la tiene en la lista de su ventana (Nativo/PantallaRocola.Vistas.cs), la pinta con Pinta y le da el raton como WinForms al control (Raton); ya no es partial (como en XP): RenderContent recibe el lienzo (su OnPaint es Pinta)
        {
            public string Section = "";
            public int Page = 0, Total = 1;
            public Color Accent = DefaultAccent;

            private Rocola.Nativo.Letra fSec, fPag; private float fontAlto = -1f;   // EN LINUX: Font: las letras del encabezado son Letra (Nativo/Letras.cs; Form1 tiene un metodo Letra)
            private SKPaint brocha; private FormatoTexto sfIzq;   // EN LINUX: SolidBrush: el pincel de un color en un SKPaint; StringFormat: un FormatoTexto (Nativo/TextoGdiPlus.cs)

            private void OnFontChanged(EventArgs e)   // EN LINUX: protected override void OnFontChanged: lo llama el Font de esta vista (abajo, junto a Pinta) cuando cambia la que se ve, como Control.Font
            {
                SueltaDibujo(ref fSec); SueltaDibujo(ref fPag);
                fontAlto = -1f;
                caja.Invalidate(); Invalidate();   // EN LINUX: base.OnFontChanged(e): Control.OnFontChanged la repinta (Invalidate) y avisa FontChanged (nadie lo escucha; no tiene hijas)
            }
            void IDisposable.Dispose() { Dispose(true); } private void Dispose(bool disposing)   // EN LINUX: protected override void Dispose(bool disposing) de Control: la llama la pantalla al desecharse la ventana (PantallaRocola.Ventana.cs, DesechaVista: Control.Dispose desecha a los hijos) con disposing = true, como WinForms; sin finalizador no hay Dispose(false), que aqui no hacia nada
            {
                // Solo recursos creados por esta vista: Font y portadas recibidas son prestadas.
                try { if (disposing) { SueltaDibujo(ref fSec); SueltaDibujo(ref fPag); SueltaDibujo(ref brocha); sfIzq = null; } }   // EN LINUX: SueltaDibujo(ref sfIzq): un FormatoTexto no tiene nada que soltar; queda en null, como lo dejaba SueltaDibujo
                finally { }   // EN LINUX: base.Dispose(disposing) (sacarla de la ventana, su handle, el aviso Disposed): lo hace la pantalla despues de llamar aqui, en el mismo orden (Nativo/PantallaRocola.Ventana.cs)
            }

            public HeaderView()
            {
                caja = new CajaVista(this); caja.RepintaConMedida = false;   // EN LINUX: this.SetStyle(AllPaintingInWmPaint | UserPaint | OptimizedDoubleBuffer | SupportsTransparentBackColor, true): sin ventana propia no hay WM_ERASEBKGND, doble bufer ni comprobacion del fondo transparente: la pinta su Pinta entera; SIN ResizeRedraw (no lo pone): al cambiar de medida no se pinta entera; Selectable, StandardClick y StandardDoubleClick, los de fabrica de Control, que la pantalla conserva (IVista)
                this.BackColor = Color.Transparent;
                // EN LINUX: this.TabStop = false;   // aqui no se pincha nada: antes era una etiqueta, que nunca tomaba el foco -> ParaElTabulador = false (junto a Pinta): la pantalla no se para en ella con el tabulador (Nativo/PantallaRocola.Foco.cs)
            }

            private void EnsureRes(int h)
            {
                if (brocha == null) brocha = new SKPaint { Color = Color.White.Sk() };   // EN LINUX: new SolidBrush(Color.White)
                if (sfIzq == null) sfIzq = CreaSfDibuja(Alinea.Cerca);   // EN LINUX: CreaSfDibuja(StringAlignment.Near) (Form1.Ajustes.cs, ya traducida): su FormatoTexto, directo, con Alinea (los mismos numeros)
                if (fSec != null && Math.Abs(fontAlto - h) < 0.5f) return;
                if (fSec != null) fSec.Dispose();
                if (fPag != null) fPag.Dispose();
                // Los cuerpos salen del alto del propio encabezado: con 28 px dan los 12.5 puntos de siempre.
                fSec = Rocola.Nativo.Letra.EnPuntos(this.Font.Familia, h * 0.446f, true);   // EN LINUX: new Font(familia, pt, Bold): la familia de la Letra de la vista (Nativo/Letras.cs), en puntos y en negrita (Nativo/Letras.cs)
                fPag = Rocola.Nativo.Letra.EnPuntos(this.Font.Familia, h * 0.303f, true);   // EN LINUX: new Font(familia, pt, Bold); la familia de la Letra de la vista (Nativo/Letras.cs)
                fontAlto = h;
            }

            // El color del acento, subido hacia el blanco lo justo para que un genero oscuro se siga leyendo.
            private static Color Claro(Color c)
            {
                return Color.FromArgb(255, c.R + (int)((255 - c.R) * 0.40f),
                                           c.G + (int)((255 - c.G) * 0.40f),
                                           c.B + (int)((255 - c.B) * 0.40f));
            }

            public void Pinta(SKCanvas g) { RenderContent(g, AjusteLetra.DelSistema, false, false); } private readonly CajaVista caja; public Rectangle Bounds { get { return caja.Bounds; } set { caja.Bounds = value; } } public int Left { get { return caja.Left; } set { caja.Left = value; } } public int Top { get { return caja.Top; } set { caja.Top = value; } } public int Width { get { return caja.Width; } set { caja.Width = value; } } public int Height { get { return caja.Height; } set { caja.Height = value; } } public void SetBounds(int x, int y, int width, int height) { caja.SetBounds(x, y, width, height); } public bool Visible { get { return caja.Visible; } set { caja.Visible = value; } } public void Invalidate() { caja.Invalidate(); } public int Bottom { get { return caja.Top + caja.Height; } } public bool ParaElTabulador { get { return false; } } private Color backColor = CajaPieza.ColorDeFondo; public Color BackColor { get { return backColor; } set { if (backColor.Equals(value)) return; backColor = value; caja.Invalidate(); } } private Rocola.Nativo.Letra font; public Rocola.Nativo.Letra Font { get { return font ?? CajaPieza.LetraDeFabrica; } set { Rocola.Nativo.Letra antes = Font; if (value == null ? font != null : (font == null || !Letras.Iguales(value, font))) font = value; if (value == null || !Letras.Iguales(antes, value)) OnFontChanged(EventArgs.Empty); } }   // EN LINUX: protected override void OnPaint(PaintEventArgs e) { RenderContent(e.Graphics); }: la pinta la pantalla (IVista.Pinta) en su lienzo, con el estado del Graphics de un WM_PAINT (el de fabrica: modo de letra SystemDefault, sin copia ni medio pixel); lo que XP le dejaba al Graphics (el suavizado) se iba con el. En la misma linea, lo que XP usa de este control por fuera y le daba Control: Bounds, Left, Top, Width, Height, SetBounds, Visible, Invalidate y Bottom (Form1.Video.cs; con su CajaVista), el TabStop = false de su constructor (ParaElTabulador), el BackColor: un campo propio que repinta al cambiar (Control.OnBackColorChanged); el constructor de XP lo pone transparente, y la Font: Font -> Letra (Nativo/Letras.cs, rotulos-y-letras), con lo de Control.Font: sin la suya, la del dueno (propiedad ambiental), que es la de la ventana, que XP nunca cambia: Control.DefaultFont, la letra de fabrica de XP, el mismo objeto (CajaPieza.LetraDeFabrica: Microsoft Sans Serif de 8,25 puntos); con Font.Equals (Letras.Iguales); al ponerla, la propia solo cambia si es otra letra (una igual deja el objeto de antes) y avisa si la que se ve cambia (resolved.Equals(value))
#if ROCOLA_GPU
            // LO QUE PIDE EN LA FILA DE ARRIBA (con tarjeta grafica, AcomodaAyuda): el nombre de seccion mas largo
            // ("LO MAS SONADO", que va sin paginas) o "LETRA W" con su numero de pagina corto ("12/12"), a su tamano,
            // sin encogerse ni callarse. Los puntitos y "pagina X de Y" entran si sobra. Se mide una vez por alto.
            private int pideAlto = -1, pide;
            private Rocola.Nativo.Letra pideFuente;   // EN LINUX: Font -> Letra (Nativo/Letras.cs): la letra de la vista, que aqui solo se compara por identidad (ReferenceEquals, como XP)
            public int AnchoPedido(int h)
            {
                if (h == pideAlto && ReferenceEquals(pideFuente, this.Font)) return pide;
                using (SKBitmap b = Mapas.Nuevo(1, 1)) using (SKCanvas g = new SKCanvas(b))   // EN LINUX: new Bitmap(1, 1) y Graphics.FromImage(b): un lienzo de 1x1 con que medir (su modo de letra, el de fabrica de un Graphics nuevo: DelSistema)
                using (Rocola.Nativo.Letra fs = Rocola.Nativo.Letra.EnPuntos(this.Font.Familia, h * 0.446f, true))   // EN LINUX: new Font(familia, pt, Bold): la familia de la Letra de la vista (Nativo/Letras.cs), en puntos y en negrita (Nativo/Letras.cs)
                using (Rocola.Nativo.Letra fp = Rocola.Nativo.Letra.EnPuntos(this.Font.Familia, h * 0.303f, true))   // EN LINUX: new Font(familia, pt, Bold); la familia de la Letra de la vista (Nativo/Letras.cs)
                {
                    float nombre = Math.Max(3f, h * 0.13f) + h * 0.32f + 4f + 2f;   // pastilla, su hueco y el aire del final
                    float top = nombre + AnchoTexto(AjusteLetra.DelSistema, "LO MAS SONADO", fs);   // EN LINUX: AnchoTexto(g, t, f) (Form1.Ajustes.cs, ya traducida), directo: del Graphics solo mira su modo de letra, el de fabrica de uno nuevo (SystemDefault: AjusteLetra.DelSistema); la Letra en vez de la Font
                    float letra = nombre + AnchoTexto(AjusteLetra.DelSistema, "LETRA W", fs) + h * 0.5f + h * 0.45f + AnchoTexto(AjusteLetra.DelSistema, "12/12", fp) + 8f;   // EN LINUX: AnchoTexto, directo, con el modo de letra de un Graphics nuevo
                    pide = (int)Math.Ceiling(Math.Max(top, letra));
                }
                pideAlto = h; pideFuente = this.Font;
                return pide;
            }
#endif
            public void RenderContent(SKCanvas g, AjusteLetra ajuste, bool copia, bool medio)   // EN LINUX: el lienzo de Skia (con su matriz y su recorte) y el estado del que llama que aqui no se pone (el modo de letra, la copia y el medio pixel); la llaman directo su Pinta (el OnPaint de XP) y DrawCtrlOverlay (Form1.Video.cs)
            {
                int w = Width, h = Height;
                if (w < 8 || h < 8) return;
                bool suave = true;   // EN LINUX: g.SmoothingMode = AntiAlias: el estado del dibujo en variables
                EnsureRes(h);
                Color ac = Claro(Accent);

                // SE MIDE TODO ANTES DE PINTAR NADA. Este encabezado comparte fila con las instrucciones, asi
                // que el sitio que le toca cambia con la pantalla. Y lo que quepa se pega a la DERECHA, para
                // que no quede colgando en medio de un hueco.
                float pw0 = Math.Max(3f, h * 0.13f);
                float anchoNombre = pw0 + h * 0.32f + AnchoTexto(ajuste, Section, fSec) + 4f + RocolaOsParedIconoAncho(Section, h);   // ROCOLA OS g243: (XP) float anchoNombre = pw0 + h * 0.32f + AnchoTexto(ajuste, Section, fSec) + 4f;   // EN LINUX: AnchoTexto(g, t, f) (Form1.Ajustes.cs, ya traducida), directo: del Graphics solo mira su modo de letra, el del que llama; la Letra en vez de la Font — junto a la cabecera de una pared del buscador va el icono de Spotify: su sitio (RocolaOs/RocolaOs.ParedLetrero.cs; de XP, 0)
                int pag0 = Page; if (pag0 < 0) pag0 = 0; else if (Total > 0 && pag0 >= Total) pag0 = Total - 1;

                // LA RAYITA SEPARADORA se dibuja SIEMPRE que detras del nombre venga algo, lleve puntitos o no.
                // Su ancho estaba metido DENTRO de la cuenta de los puntitos, asi que en una letra con mas de
                // doce paginas -que no lleva puntitos- el reparto se quedaba corto justo por ella y el
                // "pagina X de Y" se caia entero... teniendo 150 px de sitio libre al lado. Eso era lo de
                // "LETRA B" sin numero de paginas, y por eso las letras con pocas paginas si se veian bien.
                // Ahora va por su cuenta y se cuenta siempre.
                float anchoSep = h * 0.5f;

                float r0 = Math.Max(2.2f, h * 0.115f), paso0 = r0 * 3.4f;
                // El punto de la pagina en la que estas lleva un halo alrededor, bastante mas ancho que el
                // punto. Se reservaba el punto pelado, asi que estando en la ultima pagina el halo se salia por
                // el borde y se veia cortado. Se reserva el halo.
                float halo0 = r0 * 1.35f * 2.1f;
                float anchoPuntos0 = (Total > 1 && Total <= 12) ? (halo0 + (Total - 1) * paso0 + halo0) : 0f;

                // EL NUMERO DE PAGINA SIEMPRE SE DICE. Antes era todo o nada: si "pagina 3 de 18" no cabia
                // entero no se dibujaba nada, y el cliente se quedaba sin saber cuantas paginas hay -que es
                // justo el dato que necesita para decidir si sigue pasando-. Ahora, si no cabe la frase larga,
                // se prueba una mas corta, y luego la mas corta de todas.
                string[] formas = new string[] { RocolaOsT59.PaginaChica + (pag0 + 1) + " de " + Total,   // ROCOLA OS g1914: (XP) string[] formas = new string[] { "pagina " + (pag0 + 1) + " de " + Total, — (la 59, textos_59) «página»
                                                 (pag0 + 1) + " de " + Total,
                                                 (pag0 + 1) + "/" + Total };
                float[] anchoForma = new float[formas.Length];
                for (int i = 0; i < formas.Length; i++) anchoForma[i] = h * 0.45f + AnchoTexto(ajuste, formas[i], fPag) + 8f;   // EN LINUX: AnchoTexto, directo, con el modo de letra del que llama

                // Se prueba con los puntitos puestos y, si aun asi no entra ninguna forma, se quitan: los
                // puntitos dicen en que pagina estas de un vistazo, pero el numero es el UNICO que dice cuantas
                // hay en total, asi que si hay que elegir gana el numero.
                bool conPuntos0 = anchoPuntos0 > 0f;
                int forma = -1;
                if (Total > 1)
                    for (int intento = 0; intento < 2 && forma < 0; intento++)
                    {
                        if (intento == 1) { if (!conPuntos0) break; conPuntos0 = false; }
                        float libre = w - anchoNombre - anchoSep - (conPuntos0 ? anchoPuntos0 : 0f);
                        for (int i = 0; i < formas.Length; i++)
                            if (anchoForma[i] <= libre) { forma = i; break; }
                    }
                if (conPuntos0 && anchoNombre + anchoSep + anchoPuntos0 > w) conPuntos0 = false;
                string txt0 = (forma >= 0) ? formas[forma] : "";
                bool algoDetras = conPuntos0 || forma >= 0;
                float total0 = anchoNombre + (algoDetras ? anchoSep : 0f)
                             + (conPuntos0 ? anchoPuntos0 : 0f) + ((forma >= 0) ? anchoForma[forma] : 0f);
                // Pegado a la derecha, con 2 px de aire: medir un texto y dibujarlo no dan exactamente lo mismo
                // -el dibujo se pasa como un pixel- y sin ese aire la ultima letra se salia de la caja.
                float x = (total0 + 2f < w) ? (w - total0 - 2f) : 0f;

                // Una pastilla del color de la seccion delante del nombre: ata el encabezado con la letra que
                // esta encendida arriba, para que se vea que hablan de lo mismo.
                float pw = Math.Max(3f, h * 0.13f), ph = h * 0.58f;
                using (SKPaint pb = new SKPaint { Color = Color.FromArgb(230, ac).Sk() })   // EN LINUX: SolidBrush: el pincel de un color en un SKPaint
                using (SKPath pp = Redondo(new RectangleF(x, (h - ph) / 2f, pw, ph), pw / 2f))   // EN LINUX: GraphicsPath: un SKPath (Redondo, abajo)
                    Pixel.Rellena(g, pp, pb, suave, medio, copia);   // EN LINUX: g.FillPath (Nativo/Pixel.cs) con el estado del lienzo
                x += pw + h * 0.32f;

                // EL NOMBRE MANDA, pero no puede comerse la fila entera: si no cabe con el cuerpo elegido, se
                // encoge hasta caber. Y lo que venga detras solo se dibuja SI CABE ENTERO; nada se dibuja "a
                // medias" ni se sale por la derecha.
                string sec = Section ?? "";
                Rocola.Nativo.Letra fUsar = fSec; Rocola.Nativo.Letra fApreta = null;   // EN LINUX: Font: Letra
                float tope = Math.Max(10f, w - x - RocolaOsParedIconoAncho(sec, h));   // ROCOLA OS g245: (XP) float tope = Math.Max(10f, w - x); — el texto de la cabecera de una pared del buscador deja sitio al icono de Spotify que va detras (RocolaOs/RocolaOs.ParedLetrero.cs; de XP, 0)
                float anchoSec = AnchoTexto(ajuste, sec, fUsar);   // EN LINUX: AnchoTexto, directo, con el modo de letra del que llama
                if (anchoSec > tope)
                {
                    float cuerpo = fSec.Puntos;   // EN LINUX: Font.SizeInPoints
                    while (cuerpo > 6f)
                    {
                        cuerpo -= 0.5f;
                        if (fApreta != null) fApreta.Dispose();
                        fApreta = Rocola.Nativo.Letra.EnPuntos(this.Font.Familia, cuerpo, true);   // EN LINUX: new Font(familia, pt, Bold): la familia de la Letra de la vista (Nativo/Letras.cs), en puntos y en negrita (Nativo/Letras.cs)
                        anchoSec = AnchoTexto(ajuste, sec, fApreta);   // EN LINUX: AnchoTexto, directo, con el modo de letra del que llama
                        if (anchoSec <= tope) break;
                    }
                    if (fApreta != null) fUsar = fApreta;
                }
                brocha.Color = Color.FromArgb(160, 0, 0, 0).Sk();   // EN LINUX: el color del pincel (SolidBrush.Color), en el de Skia
                TextoGdiPlus.Escribe(g, sec, fUsar, ajuste, brocha, new RectangleF(x, 1.4f, tope, h), sfIzq, copia, medio);   // EN LINUX: g.DrawString (Nativo/TextoGdiPlus.cs) con el modo de letra, la copia y el medio pixel del lienzo
                brocha.Color = ac.Sk();   // EN LINUX: el color del pincel (SolidBrush.Color), en el de Skia
                TextoGdiPlus.Escribe(g, sec, fUsar, ajuste, brocha, new RectangleF(x, 0, tope, h), sfIzq, copia, medio);   // EN LINUX: g.DrawString
                if (fApreta != null) fApreta.Dispose();
                x += anchoSec + RocolaOsParedIcono(g, sec, x + anchoSec, h, copia, medio);   // ROCOLA OS g244: (XP) x += anchoSec; — el icono de Spotify despues del texto de la cabecera de una pared del buscador (RocolaOs/RocolaOs.ParedLetrero.cs; de XP, 0)

                if (!algoDetras) return;   // una sola pagina, o no cabe nada mas
                int pag = pag0;
                float r = r0, paso = paso0;
                bool conPuntos = conPuntos0;

                using (SKPaint sep = new SKPaint { Color = Color.FromArgb(70, 150, 175, 225).Sk(), StrokeWidth = 1f })   // EN LINUX: Pen(color): la pluma de un pixel en un SKPaint
                    Pixel.Linea(g, x, h * 0.26f, x, h * 0.74f, sep, suave, medio, copia);   // EN LINUX: g.DrawLine (Nativo/Pixel.cs) con el estado del lienzo
                x += anchoSep;

                // LOS PUNTITOS. Con muchas paginas no caben ni se contarian de un vistazo, asi que a partir de
                // doce se dice con numeros y ya.
                if (conPuntos)
                {
                    float cy = h / 2f;
                    for (int i = 0; i < Total; i++)
                    {
                        float cx = x + halo0 + i * paso;
                        bool esta = (i == pag);
                        float rr = esta ? r * 1.35f : r;
                        if (esta)
                        {
                            using (SKPaint halo = new SKPaint { Color = Color.FromArgb(60, ac).Sk() })   // EN LINUX: SolidBrush: el pincel de un color en un SKPaint
                                Pixel.RellenaOvalo(g, new RectangleF(cx - rr * 2.1f, cy - rr * 2.1f, rr * 4.2f, rr * 4.2f), halo, suave, medio, copia);   // EN LINUX: g.FillEllipse(pincel, x, y, w, h) (Nativo/Pixel.cs)
                            using (SKPaint b2 = new SKPaint { Color = ac.Sk() })   // EN LINUX: SolidBrush: el pincel de un color en un SKPaint
                                Pixel.RellenaOvalo(g, new RectangleF(cx - rr, cy - rr, rr * 2f, rr * 2f), b2, suave, medio, copia);   // EN LINUX: g.FillEllipse
                        }
                        else
                            using (SKPaint p2 = new SKPaint { Color = Color.FromArgb(120, 150, 168, 205).Sk(), StrokeWidth = Math.Max(1f, r * 0.5f) })   // EN LINUX: Pen(color, ancho): la pluma en un SKPaint (Nativo/Pixel.cs le pone el minimo de un pixel y las esquinas de GDI+)
                                Pixel.TrazaOvalo(g, new RectangleF(cx - rr * 0.75f, cy - rr * 0.75f, rr * 1.5f, rr * 1.5f), p2, suave, medio, copia);   // EN LINUX: g.DrawEllipse(pluma, x, y, w, h) (Nativo/Pixel.cs)
                    }
                    x += halo0 + (Total - 1) * paso + halo0;
                }

                if (forma < 0) return;
                x += h * 0.45f;
                // Ultima comprobacion con el ancho que de verdad ocupo el nombre (si hubo que encogerlo sobra
                // sitio, y si el reparto se quedo corto por un pelo se acorta la frase antes que callarse). Solo
                // se calla si no cabe ni "3/18": entonces si, mejor nada que un numero a medias -"pagina 3 de 1"
                // con la ultima cifra comida ademas dice algo FALSO-.
                while (AnchoTexto(ajuste, txt0, fPag) > w - x && forma < formas.Length - 1) txt0 = formas[++forma];   // EN LINUX: AnchoTexto, directo, con el modo de letra del que llama
                if (AnchoTexto(ajuste, txt0, fPag) > w - x) return;   // EN LINUX: AnchoTexto, directo, con el modo de letra del que llama
                brocha.Color = Color.FromArgb(150, 160, 190).Sk();   // EN LINUX: el color del pincel (SolidBrush.Color), en el de Skia
                TextoGdiPlus.Escribe(g, txt0, fPag, ajuste, brocha, new RectangleF(x, 0, Math.Max(10f, w - x), h), sfIzq, copia, medio);   // EN LINUX: g.DrawString
            }

            private static SKPath Redondo(RectangleF r, float radio)   // EN LINUX: GraphicsPath: un SKPath
            {
                SKPath p = new SKPath { FillType = SKPathFillType.EvenOdd };   // EN LINUX: new GraphicsPath(): su relleno de fabrica, Alternate, es par-impar
                float d = radio * 2;
                if (d > r.Height) d = r.Height;
                if (d > r.Width) d = r.Width;
                if (d < 2) d = 2;
                p.ArcTo(SKRect.Create(r.X, r.Y, d, d), 180, 90, true);   // EN LINUX: AddArc: el primero empieza la figura
                p.ArcTo(SKRect.Create(r.Right - d, r.Y, d, d), 270, 90, false);   // EN LINUX: AddArc: GDI+ une el arco con el punto anterior de la figura abierta
                p.ArcTo(SKRect.Create(r.Right - d, r.Bottom - d, d, d), 0, 90, false);   // EN LINUX: AddArc, unido al anterior
                p.ArcTo(SKRect.Create(r.X, r.Bottom - d, d, d), 90, 90, false);   // EN LINUX: AddArc, unido al anterior
                p.Close();   // EN LINUX: CloseFigure
                return p;
            }
        }

        private partial class PastillaView : IVista, IDisposable   // EN LINUX: : Control -> sin herencia (port nativo, vistas-disco: W3a): una vista de la pantalla nativa (Nativo/IVista.cs) con su CajaVista; la pantalla la tiene en la lista de su ventana (Nativo/PantallaRocola.Vistas.cs), la pinta con Pinta y le da el raton como WinForms al control (Raton); partial como en XP (DiscoVivoGpu.cs, SuenaVivoGpu.cs; Ancho, que Form1.cs y Form1.Datos.cs llaman con el nombre de la familia de la letra de la ventana)
        {
            public string Etiqueta = "", Valor = "";
            public Color Acento = DefaultAccent;

            // ---------- LAS PORTADITAS DE LA COLA ----------
            // "En cola  3" es un dato del local: dice CUANTAS hay. Tres portaditas dicen lo mismo y
            // ademas CUALES son, que es lo que el cliente quiere saber para no volver a pedir la que
            // ya pidio. Se ven las tres primeras; si hay mas, la tercera lleva un "+2" en la esquina.
            public bool ConPortadas;      // esta capsula lleva hueco para portaditas (la de la cola si, la de la moneda no)
            public SKBitmap[] Portadas;      // las tres primeras de la cola (huecos vacios donde no haya)   // EN LINUX: Image[]: las portadas las da y las compara por identidad Form1 (LoadCover, Form1.Biblioteca.cs): SKBitmap de la cache de portadas
            public int Mas;               // cuantas quedan detras de las tres
            private const int Huecos = 3;

            private Rocola.Nativo.Letra fEtq, fVal, fMas; private float fontAlto = -1f;   // EN LINUX: Font: Letra (Nativo/Letras.cs)
            private SKPaint brocha; private FormatoTexto sfCen;   // EN LINUX: SolidBrush: el pincel de un color en un SKPaint; StringFormat: un FormatoTexto

            // ---------- LA CEREMONIA DE LA MONEDA ----------
            // El numero de creditos cambiaba de 0 a 1 y se acabo. Es informacion correcta y, a dos metros,
            // de noche y con los amigos hablando, invisible. Aqui la moneda CAE, el numero RUEDA y la
            // capsula DESTELLA: es el instante en que el dinero se vuelve musica y tiene que notarse
            // desde la barra. Es lo mismo dicho de una forma que no hay que leer.
            private int monTick, rodTick, aviTick;   // 0 = esa parte no esta corriendo
            private string rodDe = "";               // el numero de ANTES, el que se va rodando hacia arriba
            private const int MonMs = 420, RodMs = 240, AviMs = 520, DestMs = 520;

            public void Moneda()
            {
                int t = Environment.TickCount; if (t == 0) t = 1;
                monTick = t;
                rodTick = t + MonMs;      // el numero rueda cuando la moneda ATERRIZA, no antes
                rodDe = Valor ?? "";      // se guarda AHORA: quien llama todavia no ha puesto el nuevo
            }
            // Cuando no hay creditos: la capsula se sacude. Hoy solo salia un letrero, y a las dos de la
            // manana nadie lee letreros -el cliente sigue picandole al boton creyendo que esta descompuesta-.
            public void Aviso()
            {
                int t = Environment.TickCount; if (t == 0) t = 1;
                aviTick = t;
            }
            // Si hay algo moviendose. Lo preguntan el reloj de la pantalla, para repintar, y la firma de la
            // textura de la interfaz, para rehacerse: sin eso, CON TARJETA GRAFICA la moneda no se veria
            // caer -la textura no cambiaria y la animacion se quedaria congelada dentro de ella-.
            public bool Animando
            {
                get
                {
                    int t = Environment.TickCount;
#if ROCOLA_GPU
                    if (LlegaViva(t)) return true;   // la cancion que llega a la cola (DiscoVivoGpu.cs)
#endif
                    return (monTick != 0 && t - monTick < MonMs + DestMs)
                        || (aviTick != 0 && t - aviTick < AviMs);
                }
            }
            // Un numero que cambia mientras dura la animacion, y SOLO entonces: quieta, la firma no se
            // mueve y la textura no se rehace ni una vez de mas.
            public int Paso { get { return Animando ? (Environment.TickCount / 16) : 0; } }

            private void OnFontChanged(EventArgs e)   // EN LINUX: protected override void OnFontChanged: lo llama el Font de esta vista (abajo, junto a Pinta) cuando cambia la que se ve, como Control.Font
            {
                SueltaDibujo(ref fEtq); SueltaDibujo(ref fVal); SueltaDibujo(ref fMas);
                fontAlto = -1f;
                caja.Invalidate(); Invalidate();   // EN LINUX: base.OnFontChanged(e): Control.OnFontChanged la repinta (Invalidate) y avisa FontChanged (nadie lo escucha; no tiene hijas)
            }
            void IDisposable.Dispose() { Dispose(true); } private void Dispose(bool disposing)   // EN LINUX: protected override void Dispose(bool disposing) de Control: la llama la pantalla al desecharse la ventana (PantallaRocola.Ventana.cs, DesechaVista: Control.Dispose desecha a los hijos) con disposing = true, como WinForms; sin finalizador no hay Dispose(false), que aqui no hacia nada
            {
                // Solo recursos creados por esta vista: Font y portadas recibidas son prestadas.
                try { if (disposing) { SueltaDibujo(ref fEtq); SueltaDibujo(ref fVal); SueltaDibujo(ref fMas); SueltaDibujo(ref brocha); sfCen = null; } }   // EN LINUX: SueltaDibujo(ref sfCen): un FormatoTexto no tiene nada que soltar; queda en null
                finally { }   // EN LINUX: base.Dispose(disposing) (sacarla de la ventana, su handle, el aviso Disposed): lo hace la pantalla despues de llamar aqui, en el mismo orden (Nativo/PantallaRocola.Ventana.cs)
            }

            public PastillaView()
            {
                caja = new CajaVista(this); caja.RepintaConMedida = false;   // EN LINUX: this.SetStyle(AllPaintingInWmPaint | UserPaint | OptimizedDoubleBuffer | SupportsTransparentBackColor, true): sin ventana propia no hay WM_ERASEBKGND, doble bufer ni comprobacion del fondo transparente: la pinta su Pinta entera; SIN ResizeRedraw (no lo pone): al cambiar de medida no se pinta entera; Selectable, StandardClick y StandardDoubleClick, los de fabrica de Control, que la pantalla conserva (IVista)
                this.BackColor = Color.Transparent;
                // EN LINUX: this.TabStop = false; -> ParaElTabulador = false (junto a Pinta): la pantalla no se para en ella con el tabulador (Nativo/PantallaRocola.Foco.cs)
            }

            // Lo que mide de ancho una pastilla con ese contenido y ese alto. Lo usa el acomodo, que necesita
            // saberlo ANTES de dibujar nada (y por eso mide con TextRenderer, sin Graphics).
            //
            // 'conPortadas' dice si ESTA capsula lleva portaditas, y no CUANTAS lleva ahora mismo, a
            // proposito. El ancho de la capsula de la cola manda hasta donde puede llegar el TITULO de la
            // cancion (derPast, en el acomodo); si dependiera de la cola, el titulo se repartiria de otra
            // manera en dos lineas cada vez que alguien pide algo, y el nombre de la que suena bailaria
            // solo, sin que nadie lo hubiera tocado. Se mide siempre el hueco de las tres, llenas o vacias.
            public static int Ancho(string etiq, string valor, int alto, string fam, bool conPortadas)   // EN LINUX: FontFamily: la familia por su nombre; Form1.cs y Form1.Datos.cs le pasan el de la letra de la ventana (this.Font.FontFamily.Name), directo
            {
                // Se mide con GDI+, que es con lo que RenderContent la PINTA. Antes se media con TextRenderer,
                // que es GDI: otro motor, otros anchos. En la pantalla del bar la diferencia eran dos pixeles y
                // pasaba desapercibida; en una pantalla grande crecia con el cuerpo de la letra y se comia el
                // final de "Inserta una moneda".
                using (Rocola.Nativo.Letra fe = Rocola.Nativo.Letra.EnPuntos(fam, alto * 0.34f, true))   // EN LINUX: new Font(fam, pt, Bold): en puntos y en negrita (Nativo/Letras.cs)
                using (Rocola.Nativo.Letra fv = Rocola.Nativo.Letra.EnPuntos(fam, alto * 0.52f, true))   // EN LINUX: new Font(fam, pt, Bold)
                {
                    int w = AnchoTexto(etiq, fe);   // EN LINUX: AnchoTexto(t, f) sin Graphics (Form1.Ajustes.cs, ya traducida), directo, con la Letra en vez de la Font
                    if (!string.IsNullOrEmpty(valor)) w += AnchoTexto(valor, fv) + (int)(alto * 0.22f);   // EN LINUX: AnchoTexto, directo
                    if (conPortadas) w += AnchoPortaditas(alto);
                    return w + (int)(alto * 0.9f);
                }
            }
            // El hueco de las tres portaditas: el suyo propio, lo que las separa y lo que las separa del numero.
            private static int LadoPortadita(int alto) { return (int)(alto * 0.52f); }
            private static int AnchoPortaditas(int alto)
            {
                return Huecos * LadoPortadita(alto) + (Huecos - 1) * (int)(alto * 0.09f) + (int)(alto * 0.20f);
            }

            private void EnsureRes(int h)
            {
                if (brocha == null) brocha = new SKPaint { Color = Color.White.Sk() };   // EN LINUX: new SolidBrush(Color.White)
                if (sfCen == null) sfCen = CreaSfDibuja(Alinea.Centro);   // EN LINUX: CreaSfDibuja(StringAlignment.Center) (Form1.Ajustes.cs, ya traducida): su FormatoTexto, directo, con Alinea (los mismos numeros)
                if (fEtq != null && Math.Abs(fontAlto - h) < 0.5f) return;
                if (fEtq != null) fEtq.Dispose();
                if (fVal != null) fVal.Dispose();
                if (fMas != null) fMas.Dispose();
                fEtq = Rocola.Nativo.Letra.EnPuntos(this.Font.Familia, h * 0.34f, true);   // EN LINUX: new Font(familia, pt, Bold): la familia de la Letra de la vista (Nativo/Letras.cs), en puntos y en negrita (Nativo/Letras.cs)
                fVal = Rocola.Nativo.Letra.EnPuntos(this.Font.Familia, h * 0.52f, true);   // EN LINUX: new Font(familia, pt, Bold); la familia de la Letra de la vista (Nativo/Letras.cs)
                fMas = Rocola.Nativo.Letra.EnPuntos(this.Font.Familia, LadoPortadita(h) * 0.34f, true);   // EN LINUX: new Font(familia, pt, Bold); la familia de la Letra de la vista (Nativo/Letras.cs)
                fontAlto = h;
            }

            public void Pinta(SKCanvas g) { RenderContent(g, AjusteLetra.DelSistema, false, Filtro.Bilineal, false); } private readonly CajaVista caja; public Rectangle Bounds { get { return caja.Bounds; } set { caja.Bounds = value; } } public int Left { get { return caja.Left; } set { caja.Left = value; } } public int Top { get { return caja.Top; } set { caja.Top = value; } } public int Width { get { return caja.Width; } set { caja.Width = value; } } public int Height { get { return caja.Height; } set { caja.Height = value; } } public void SetBounds(int x, int y, int width, int height) { caja.SetBounds(x, y, width, height); } public bool Visible { get { return caja.Visible; } set { caja.Visible = value; } } public void Invalidate() { caja.Invalidate(); } public bool ParaElTabulador { get { return false; } } private Color backColor = CajaPieza.ColorDeFondo; public Color BackColor { get { return backColor; } set { if (backColor.Equals(value)) return; backColor = value; caja.Invalidate(); } } private Rocola.Nativo.Letra font; public Rocola.Nativo.Letra Font { get { return font ?? CajaPieza.LetraDeFabrica; } set { Rocola.Nativo.Letra antes = Font; if (value == null ? font != null : (font == null || !Letras.Iguales(value, font))) font = value; if (value == null || !Letras.Iguales(antes, value)) OnFontChanged(EventArgs.Empty); } }   // EN LINUX: protected override void OnPaint(PaintEventArgs e) { RenderContent(e.Graphics); }: la pinta la pantalla (IVista.Pinta) en su lienzo, con el estado del Graphics de un WM_PAINT (el de fabrica: modo de letra SystemDefault, sin copia, filtro bilineal, sin medio pixel); lo que XP le dejaba al Graphics (el suavizado) se iba con el. En la misma linea, lo que XP usa de este control por fuera y le daba Control: Bounds, Left, Top, Width, Height, SetBounds, Visible e Invalidate (con su CajaVista), el TabStop = false de su constructor (ParaElTabulador), el BackColor: un campo propio que repinta al cambiar (Control.OnBackColorChanged); el constructor de XP lo pone transparente, y la Font: Font -> Letra (Nativo/Letras.cs, rotulos-y-letras), con lo de Control.Font: sin la suya, la del dueno (propiedad ambiental), que es la de la ventana, que XP nunca cambia: Control.DefaultFont, la letra de fabrica de XP, el mismo objeto (CajaPieza.LetraDeFabrica: Microsoft Sans Serif de 8,25 puntos); con Font.Equals (Letras.Iguales); al ponerla, la propia solo cambia si es otra letra (una igual deja el objeto de antes) y avisa si la que se ve cambia (resolved.Equals(value))
            public void RenderContent(SKCanvas g, AjusteLetra ajuste, bool copia, Filtro filtro, bool medio)   // EN LINUX: el lienzo de Skia (con su matriz y su recorte) y el estado del que llama que aqui no se pone (modo de letra, copia, filtro y medio pixel); la llaman directo su Pinta (el OnPaint de XP) y RenderContentGpu (DiscoVivoGpu.cs)
            {
                int w = Width, h = Height;
                if (w < 8 || h < 8) return;
                bool suave = true;   // EN LINUX: g.SmoothingMode = AntiAlias: el estado del dibujo en variables
                EnsureRes(h);
                int t = Environment.TickCount;
                // LA SACUDIDA del aviso de sin creditos: dos idas y venidas que se apagan solas.
                int stSac = -1;   // EN LINUX: GraphicsState stSac = null: la cuenta de Save del lienzo (-1: no se guardo)
                if (aviTick != 0)
                {
                    int da = t - aviTick;
                    if (da >= 0 && da < AviMs)
                    {
                        float ua = da / (float)AviMs;
                        float dx = (float)(Math.Sin(ua * 18.0) * h * 0.13 * (1.0 - ua));
                        stSac = g.Save(); g.Translate(dx, 0f);   // EN LINUX: g.Save() y TranslateTransform: el lienzo guarda su matriz y su recorte (lo demas del estado no cambia entre el Save y el Restore: el filtro se devuelve a mano, como en XP)
                    }
                    else if (da >= AviMs) aviTick = 0;
                }
#if ROCOLA_GPU
                // EL SALTITO de la cancion que llega a la cola: solo en la imagen de la tarjeta (DiscoVivoGpu.cs).
                float salto = SaltoLlegada(t) * SaltoMoneda(t);   // y el golpe de la moneda grande (SuenaVivoGpu.cs)
                if (stSac == -1 && salto != 1f)   // EN LINUX: stSac == null
                {
                    stSac = g.Save();
                    g.Translate(w * 0.5f, h * 0.5f); g.Scale(salto, salto); g.Translate(-w * 0.5f, -h * 0.5f);   // EN LINUX: TranslateTransform, ScaleTransform y TranslateTransform, que se anteponen a la matriz como en GDI+
                }
#endif
                using (SKPath p = RoundRectF(new RectangleF(0.5f, 0.5f, w - 1, h - 1), h / 2f))   // EN LINUX: GraphicsPath: un SKPath (RoundRectF, abajo)
                {
                    using (SKPaint b = new SKPaint { Color = Color.FromArgb(RocolaOsT59Alfa(Etiqueta), Acento).Sk() }) Pixel.Rellena(g, p, b, suave, medio, copia);   // EN LINUX: SolidBrush: el pincel de un color en un SKPaint; g.FillPath (Nativo/Pixel.cs) con el estado del lienzo   // ROCOLA OS g1924: (XP) using (SKPaint b = new SKPaint { Color = Color.FromArgb(52, Acento).Sk() }) Pixel.Rellena(g, p, b, suave, medio, copia);   // EN LINUX: SolidBrush: el pincel de un color en un SKPaint; g.FillPath (Nativo/Pixel.cs) con el estado del lienzo — (la 59, textos_59) la pastilla «1 moneda = N créditos», dorada como en la maqueta
                    using (SKPaint pe = new SKPaint { Color = Color.FromArgb(95, Acento).Sk(), StrokeWidth = 1f }) Pixel.Traza(g, p, pe, suave, medio, copia);   // EN LINUX: Pen(color, ancho): la pluma en un SKPaint (Nativo/Pixel.cs le pone el minimo de un pixel y las esquinas de GDI+); g.DrawPath (Nativo/Pixel.cs) con el estado del lienzo
                    // EL DESTELLO: el borde se enciende y se apaga cuando la moneda aterriza. Es lo que se
                    // ve desde lejos, cuando el numero ya es demasiado chico para leerse.
                    float br = 0f;
                    if (monTick != 0) { int dd = t - (monTick + MonMs); if (dd >= 0 && dd < DestMs) br = 1f - dd / (float)DestMs; }
                    if (aviTick != 0) { int da2 = t - aviTick; if (da2 >= 0 && da2 < AviMs) br = Math.Max(br, 1f - da2 / (float)AviMs); }
#if ROCOLA_GPU
                    br = Math.Max(br, DestelloLlegada(t));
#endif
                    if (br > 0.01f)
                    {
                        using (SKPaint b2 = new SKPaint { Color = Color.FromArgb((int)(70 * br), Acento).Sk() }) Pixel.Rellena(g, p, b2, suave, medio, copia);   // EN LINUX: SolidBrush y g.FillPath
                        using (SKPaint pe2 = new SKPaint { Color = Color.FromArgb((int)(210 * br), Acento).Sk(), StrokeWidth = 2f }) Pixel.Traza(g, p, pe2, suave, medio, copia);   // EN LINUX: Pen(color, 2) y g.DrawPath
                    }
                }
                // El contenido va CENTRADO: al acomodo se le puede dar un pelo mas de ancho del justo y sigue
                // viendose bien, en vez de quedar pegado a un lado.
                string et = Etiqueta ?? "", va = Valor ?? "";
                float we = TextoGdiPlus.Mide(et, fEtq, ajuste, new SizeF(0, 0), null).Width;   // EN LINUX: g.MeasureString(et, fEtq): sin caja (0, 0) y sin formato (null: el de fabrica), con el modo de letra del lienzo (Nativo/TextoGdiPlus.cs)
                float wv = (va.Length > 0) ? TextoGdiPlus.Mide(va, fVal, ajuste, new SizeF(0, 0), null).Width : 0f;   // EN LINUX: g.MeasureString(va, fVal)
                float hueco = (va.Length > 0) ? h * 0.18f : 0f;
                float wPort = ConPortadas ? AnchoPortaditas(h) : 0f;
                float x = (w - (we + wv + hueco + wPort)) / 2f;
                if (x < h * 0.25f) x = h * 0.25f;
                brocha.Color = (RocolaOsT59EsMoneda(et) ? Color.FromArgb(255, 227, 154) : Color.FromArgb(215, 205, 214, 238)).Sk();   // EN LINUX: el color del pincel (SolidBrush.Color), en el de Skia   // ROCOLA OS g1925: (XP) brocha.Color = Color.FromArgb(215, 205, 214, 238).Sk();   // EN LINUX: el color del pincel (SolidBrush.Color), en el de Skia — (la 59, textos_59) con sus letras doradas
                TextoGdiPlus.Escribe(g, et, fEtq, ajuste, brocha, new RectangleF(x, 0, we + 6, h), sfCen, copia, medio);   // EN LINUX: g.DrawString (Nativo/TextoGdiPlus.cs) con el modo de letra, la copia y el medio pixel del lienzo
                float xv = x + we + hueco;
                // EL NUMERO RUEDA COMO UN ODOMETRO: el de antes sube y se va, el nuevo entra por abajo. Se
                // recorta a su hueco para que ninguno de los dos asome fuera de la capsula.
                float rp = -1f;
                string de = rodDe;
                if (monTick != 0) { int dr = t - rodTick; if (dr < 0) rp = 0f; else if (dr < RodMs) rp = dr / (float)RodMs; }
#if ROCOLA_GPU
                if (rp < 0f) rp = RodadoLlegada(t, ref de);   // el numero de la cola sube cuando llega el boleto
#endif
                if (rp >= 0f)
                {
                    float sube = (float)(1.0 - Math.Pow(1.0 - rp, 3));   // frena al llegar, como un rodillo
                    int st = g.Save();   // EN LINUX: GraphicsState st = g.Save(): la cuenta del lienzo
                    { RectangleF rc = new RectangleF(xv - 3f, 1f, Math.Max(wv, 10f) + 12f, h - 2f); g.ClipRect(new SKRect(rc.Left, rc.Top, rc.Right, rc.Bottom), SKClipOperation.Intersect, false); }   // EN LINUX: g.SetClip(caja, Intersect): se suma al recorte que haya, en pixeles enteros (sin suavizar, como GDI+); lo quita el Restore de abajo
                    brocha.Color = Acento.Sk();   // EN LINUX: el color del pincel (SolidBrush.Color), en el de Skia
                    if (de.Length > 0)
                        TextoGdiPlus.Escribe(g, de, fVal, ajuste, brocha, new RectangleF(xv, -h * sube, wv + 6, h), sfCen, copia, medio);   // EN LINUX: g.DrawString
                    if (va.Length > 0)
                        TextoGdiPlus.Escribe(g, va, fVal, ajuste, brocha, new RectangleF(xv, h * (1f - sube), wv + 6, h), sfCen, copia, medio);   // EN LINUX: g.DrawString
                    g.RestoreToCount(st);   // EN LINUX: g.Restore(st): el lienzo vuelve a su matriz y su recorte
                }
                else if (va.Length > 0)
                {
                    brocha.Color = Acento.Sk();   // EN LINUX: el color del pincel (SolidBrush.Color), en el de Skia
                    TextoGdiPlus.Escribe(g, va, fVal, ajuste, brocha, new RectangleF(xv, 0, wv + 6, h), sfCen, copia, medio);   // EN LINUX: g.DrawString
                }

                // LAS PORTADITAS DE LA COLA, detras del numero. Los huecos vacios se insinuan apenas: dicen
                // "aqui van las que pidas" sin pelearle la vista a nada.
                if (ConPortadas)
                {
                    int lado = LadoPortadita(h);
                    int sep = (int)(h * 0.09f);
                    float py = (h - lado) / 2f;
                    float px0 = xv + wv + h * 0.20f;
                    Filtro antes = filtro;   // EN LINUX: InterpolationMode antes = g.InterpolationMode: el filtro del lienzo, en su variable
                    filtro = Filtro.BilinealAlta;   // achicar una portada a 20 px sin que salga a granos   // EN LINUX: g.InterpolationMode = HighQualityBilinear
                    for (int i = 0; i < Huecos; i++)
                    {
                        RectangleF rq = new RectangleF(px0 + i * (lado + sep), py, lado, lado);
                        SKBitmap im = (Portadas != null && i < Portadas.Length) ? Portadas[i] : null;   // EN LINUX: Image: la portada, un SKBitmap de la cache de portadas
                        using (SKPath ph = RoundRectF(rq, lado * 0.22f))   // EN LINUX: GraphicsPath: un SKPath
                        {
                            if (im != null)
                            {
                                int sp = g.Save();   // EN LINUX: GraphicsState sp = g.Save()
                                g.ClipPath(ph, SKClipOperation.Intersect, false);   // EN LINUX: g.SetClip(trazo, Intersect): en pixeles enteros, sin suavizar, como GDI+
                                Imagenes.Pinta(g, im, new SKRect(0, 0, im.Width, im.Height), new SKRect(rq.Left, rq.Top, rq.Right, rq.Bottom), filtro, medio, copia);   // EN LINUX: g.DrawImage(im, rq): la portada entera en esa caja, con el filtro, el medio pixel y la copia del lienzo (Nativo/Imagenes.cs); la portada es el SKBitmap mismo
                                g.RestoreToCount(sp);   // EN LINUX: g.Restore(sp)
                                using (SKPaint pe = new SKPaint { Color = Color.FromArgb(120, 235, 240, 255).Sk(), StrokeWidth = 1f }) Pixel.Traza(g, ph, pe, suave, medio, copia);   // EN LINUX: Pen(color, 1) y g.DrawPath
                            }
                            else using (SKPaint pe = new SKPaint { Color = Color.FromArgb(52, Acento).Sk(), StrokeWidth = 1f }) Pixel.Traza(g, ph, pe, suave, medio, copia);   // EN LINUX: Pen(color, 1) y g.DrawPath
                        }
                    }
                    filtro = antes;   // EN LINUX: g.InterpolationMode = antes
                    // Y SI HAY MAS DE TRES, cuantas quedan detras. Sin esto, una cola de nueve se veria
                    // igual que una de tres y el numero de al lado parecerian dos cosas que no cuadran.
                    if (Mas > 0)
                    {
                        RectangleF ru = new RectangleF(px0 + (Huecos - 1) * (lado + sep), py, lado, lado);
                        float hb = lado * 0.46f;
                        using (SKPath ph = RoundRectF(ru, lado * 0.22f))   // EN LINUX: GraphicsPath: un SKPath
                        {
                            int sp = g.Save();   // EN LINUX: GraphicsState sp = g.Save()
                            g.ClipPath(ph, SKClipOperation.Intersect, false);   // EN LINUX: g.SetClip(trazo, Intersect)
                            using (SKPaint b3 = new SKPaint { Color = Color.FromArgb(205, 8, 11, 28).Sk() })   // EN LINUX: SolidBrush: el pincel de un color en un SKPaint
                                Pixel.Rellena(g, new RectangleF(ru.X, ru.Bottom - hb, ru.Width, hb), b3, suave, medio, copia);   // EN LINUX: g.FillRectangle(pincel, x, y, w, h) (Nativo/Pixel.cs)
                            brocha.Color = Color.FromArgb(238, 232, 240, 255).Sk();   // EN LINUX: el color del pincel (SolidBrush.Color), en el de Skia
                            TextoGdiPlus.Escribe(g, "+" + Mas, fMas, ajuste, brocha, new RectangleF(ru.X, ru.Bottom - hb, ru.Width, hb), sfCen, copia, medio);   // EN LINUX: g.DrawString
                            g.RestoreToCount(sp);   // EN LINUX: g.Restore(sp)
                        }
                    }
                }

                // LA MONEDA. Entra por arriba, gira -se aplasta a lo ancho, que es como se ve girar una
                // moneda- y aterriza sobre el numero con un botecito.
                if (monTick != 0)
                {
                    int dt = t - monTick;
                    bool monedita = dt >= 0 && dt < MonMs;
#if ROCOLA_GPU
                    if (MoneditaTapada()) monedita = false;   // la tapa la moneda grande de la tarjeta (SuenaVivoGpu.cs)
#endif
                    if (monedita)
                    {
                        float u = dt / (float)MonMs;
                        float d = h * 0.44f;
                        float cx = (va.Length > 0 || rodDe.Length > 0) ? xv + Math.Max(wv, 10f) * 0.5f : w * 0.5f;
                        float cy = -d + (h * 0.5f + d) * (u * u);
                        if (u > 0.74f) cy -= (float)Math.Abs(Math.Sin((u - 0.74f) * 12.0)) * h * 0.16f * ((1f - u) / 0.26f);
                        float aw = Math.Max(d * 0.16f, d * (float)Math.Abs(Math.Cos(u * 11.5)));
                        using (SKPaint b = new SKPaint { Color = Color.FromArgb(240, 246, 206, 96).Sk() })   // EN LINUX: SolidBrush: el pincel de un color en un SKPaint
                            Pixel.RellenaOvalo(g, new RectangleF(cx - aw * 0.5f, cy - d * 0.5f, aw, d), b, suave, medio, copia);   // EN LINUX: g.FillEllipse
                        using (SKPaint pe = new SKPaint { Color = Color.FromArgb(190, 255, 242, 196).Sk(), StrokeWidth = 1.2f })   // EN LINUX: Pen(color, 1,2)
                            Pixel.TrazaOvalo(g, new RectangleF(cx - aw * 0.5f, cy - d * 0.5f, aw, d), pe, suave, medio, copia);   // EN LINUX: g.DrawEllipse
                    }
                    if (dt >= MonMs + DestMs) monTick = 0;
                }
                if (stSac != -1) g.RestoreToCount(stSac);   // EN LINUX: if (stSac != null) g.Restore(stSac): el lienzo vuelve a su matriz y su recorte
            }

            private static SKPath RoundRectF(RectangleF r, float radio)   // EN LINUX: GraphicsPath: un SKPath
            {
                SKPath p = new SKPath { FillType = SKPathFillType.EvenOdd };   // EN LINUX: new GraphicsPath(): su relleno de fabrica, Alternate, es par-impar
                float d = radio * 2;
                if (d > r.Height) d = r.Height;
                if (d > r.Width) d = r.Width;
                if (d < 2) d = 2;
                p.ArcTo(SKRect.Create(r.X, r.Y, d, d), 180, 90, true);   // EN LINUX: AddArc: el primero empieza la figura
                p.ArcTo(SKRect.Create(r.Right - d, r.Y, d, d), 270, 90, false);   // EN LINUX: AddArc: GDI+ une el arco con el punto anterior de la figura abierta
                p.ArcTo(SKRect.Create(r.Right - d, r.Bottom - d, d, d), 0, 90, false);   // EN LINUX: AddArc, unido al anterior
                p.ArcTo(SKRect.Create(r.X, r.Bottom - d, d, d), 90, 90, false);   // EN LINUX: AddArc, unido al anterior
                p.Close();   // EN LINUX: CloseFigure
                return p;
            }
        }

        // ==========  PASTILLA DE GENERO  ==========
        // La misma que sale en la lista de un disco y en los resultados del buscador -relleno muy tenue del
        // color del genero, borde fino y el texto en ese color aclarado-, pero como control suelto, para
        // ponerla en la franja de abajo: asi, al sonar una cancion, tambien se ve DE QUE ES.
        //
        // Se mide sola: le da su ancho y su alto al acomodo, que es quien la coloca detras del artista.
        private class GeneroView : IVista, IDisposable   // EN LINUX: : Control -> sin herencia (port nativo, vistas-disco: W3a): una vista de la pantalla nativa (Nativo/IVista.cs) con su CajaVista; la pantalla la tiene en la lista de su ventana (Nativo/PantallaRocola.Vistas.cs), la pinta con Pinta y le da el raton como WinForms al control (Raton); ya no es partial (como en XP): RenderContent recibe el lienzo (su OnPaint es Pinta)
        {
            private string texto = "";
            public string Texto
            {
                get { return texto; }
                set { string v = value ?? ""; if (v != texto) { texto = v; medido = false; Invalidate(); } }
            }
            public Color Tinte = DefaultAccent;

            private bool medido; private int anchoPide, altoPide;
            private SKPaint brocha; private FormatoTexto sfCen;   // EN LINUX: SolidBrush: el pincel de un color en un SKPaint; StringFormat: un FormatoTexto

            void IDisposable.Dispose() { Dispose(true); } private void Dispose(bool disposing)   // EN LINUX: protected override void Dispose(bool disposing) de Control: la llama la pantalla al desecharse la ventana (PantallaRocola.Ventana.cs, DesechaVista: Control.Dispose desecha a los hijos) con disposing = true, como WinForms; sin finalizador no hay Dispose(false), que aqui no hacia nada
            {
                // Solo recursos creados por esta vista: Font y portadas recibidas son prestadas.
                try { if (disposing) { SueltaDibujo(ref brocha); sfCen = null; } }   // EN LINUX: SueltaDibujo(ref sfCen): un FormatoTexto no tiene nada que soltar; queda en null
                finally { }   // EN LINUX: base.Dispose(disposing) (sacarla de la ventana, su handle, el aviso Disposed): lo hace la pantalla despues de llamar aqui, en el mismo orden (Nativo/PantallaRocola.Ventana.cs)
            }

            public GeneroView()
            {
                caja = new CajaVista(this); caja.RepintaConMedida = false;   // EN LINUX: this.SetStyle(AllPaintingInWmPaint | UserPaint | OptimizedDoubleBuffer | SupportsTransparentBackColor, true): sin ventana propia no hay WM_ERASEBKGND, doble bufer ni comprobacion del fondo transparente: la pinta su Pinta entera; SIN ResizeRedraw (no lo pone): al cambiar de medida no se pinta entera; Selectable, StandardClick y StandardDoubleClick, los de fabrica de Control, que la pantalla conserva (IVista)
                this.BackColor = Color.Transparent;
                // EN LINUX: this.TabStop = false; -> ParaElTabulador = false (junto a Pinta): la pantalla no se para en ella con el tabulador (Nativo/PantallaRocola.Foco.cs)
            }
            private void OnFontChanged(EventArgs e) { caja.Invalidate(); medido = false; }   // EN LINUX: protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); ... }: lo llama el Font de esta vista (junto a Pinta) cuando cambia la que se ve, como Control.Font; base.OnFontChanged la repinta (Invalidate) y avisa FontChanged (nadie lo escucha)

            private void Mide()
            {
                if (medido) return;
                anchoPide = (texto.Length > 0) ? AnchoTexto(texto, this.Font) + 20 : 0;
                altoPide = this.Font.AltoEntero + 6;   // EN LINUX: Font.Height: el alto del renglon redondeado hacia arriba de la Letra de la vista (Nativo/Letras.cs)
                medido = true;
            }
            public int AnchoQuePide() { Mide(); return anchoPide; }
            public int AltoQuePide() { Mide(); return altoPide; }

            public void Pinta(SKCanvas g) { RenderContent(g, AjusteLetra.DelSistema, false, false); } private readonly CajaVista caja; public Rectangle Bounds { get { return caja.Bounds; } set { caja.Bounds = value; } } public int Left { get { return caja.Left; } set { caja.Left = value; } } public int Top { get { return caja.Top; } set { caja.Top = value; } } public int Width { get { return caja.Width; } set { caja.Width = value; } } public int Height { get { return caja.Height; } set { caja.Height = value; } } public void SetBounds(int x, int y, int width, int height) { caja.SetBounds(x, y, width, height); } public bool Visible { get { return caja.Visible; } set { caja.Visible = value; } } public void Invalidate() { caja.Invalidate(); } public int Right { get { return caja.Left + caja.Width; } } public bool ParaElTabulador { get { return false; } } private Color backColor = CajaPieza.ColorDeFondo; public Color BackColor { get { return backColor; } set { if (backColor.Equals(value)) return; backColor = value; caja.Invalidate(); } } private Rocola.Nativo.Letra font; public Rocola.Nativo.Letra Font { get { return font ?? CajaPieza.LetraDeFabrica; } set { Rocola.Nativo.Letra antes = Font; if (value == null ? font != null : (font == null || !Letras.Iguales(value, font))) font = value; if (value == null || !Letras.Iguales(antes, value)) OnFontChanged(EventArgs.Empty); } }   // EN LINUX: protected override void OnPaint(PaintEventArgs e) { RenderContent(e.Graphics); }: la pinta la pantalla (IVista.Pinta) en su lienzo, con el estado del Graphics de un WM_PAINT (el de fabrica: modo de letra SystemDefault, sin copia ni medio pixel); lo que XP le dejaba al Graphics (el suavizado) se iba con el. En la misma linea, lo que XP usa de este control por fuera y le daba Control: Bounds, Left, Top, Width, Height, SetBounds, Visible, Invalidate y Right (EstiloGpu.cs; con su CajaVista), el TabStop = false de su constructor (ParaElTabulador), el BackColor: un campo propio que repinta al cambiar (Control.OnBackColorChanged); el constructor de XP lo pone transparente, y la Font: Font -> Letra (Nativo/Letras.cs, rotulos-y-letras), con lo de Control.Font: sin la suya, la del dueno (propiedad ambiental), que es la de la ventana, que XP nunca cambia: Control.DefaultFont, la letra de fabrica de XP, el mismo objeto (CajaPieza.LetraDeFabrica: Microsoft Sans Serif de 8,25 puntos); con Font.Equals (Letras.Iguales); al ponerla, la propia solo cambia si es otra letra (una igual deja el objeto de antes) y avisa si la que se ve cambia (resolved.Equals(value)) (Form1.cs la pone al crearla)
            public void RenderContent(SKCanvas g, AjusteLetra ajuste, bool copia, bool medio)   // EN LINUX: el lienzo de Skia y el estado del que llama que aqui no se pone (modo de letra, copia y medio pixel); la llaman directo su Pinta (el OnPaint de XP) y DrawCtrlOverlay (Form1.Video.cs)
            {
                int w = Width, h = Height;
                if (w < 6 || h < 6 || texto.Length == 0) return;
                bool suave = true;   // EN LINUX: g.SmoothingMode = AntiAlias: el estado del dibujo en variables
                if (brocha == null) brocha = new SKPaint { Color = Color.White.Sk() };   // EN LINUX: new SolidBrush(Color.White)
                if (sfCen == null) sfCen = CreaSfDibuja(Alinea.Centro);   // EN LINUX: CreaSfDibuja(StringAlignment.Center) (Form1.Ajustes.cs, ya traducida): su FormatoTexto, directo, con Alinea (los mismos numeros)
                using (SKPath p = ContornoRedondo(new Rectangle(0, 0, w - 1, h - 1), Math.Min(7, (h - 1) / 2)))   // EN LINUX: GraphicsPath y RoundedPath (Form1.Fondo.cs) -> el SKPath de ContornoRedondo (Form1.Fondo.cs, ya traducida: el mismo trazo, par-impar y cerrado), directo, y se suelta como en XP
                {
                    using (SKPaint b = new SKPaint { Color = Color.FromArgb(60, Tinte).Sk() }) Pixel.Rellena(g, p, b, suave, medio, copia);   // EN LINUX: SolidBrush y g.FillPath
                    using (SKPaint pe = new SKPaint { Color = Color.FromArgb(120, Tinte).Sk(), StrokeWidth = 1f }) Pixel.Traza(g, p, pe, suave, medio, copia);   // EN LINUX: Pen(color, 1) y g.DrawPath
                }
                brocha.Color = Lighten(Tinte, 0.45).Sk();   // EN LINUX: el color del pincel (SolidBrush.Color), en el de Skia
                TextoGdiPlus.Escribe(g, texto, this.Font, ajuste, brocha, new RectangleF(0, 0, w, h), sfCen, copia, medio);   // EN LINUX: g.DrawString (Nativo/TextoGdiPlus.cs) con el modo de letra, la copia y el medio pixel del lienzo; la letra es la de la vista: su Letra, directo
            }
        }

        // ==========  BARRA DE PROGRESO  ==========
        private class ProgressView : IVista, IDisposable   // EN LINUX: : Control -> sin herencia (port nativo, vistas-disco: W3a): una vista de la pantalla nativa (Nativo/IVista.cs) con su CajaVista; la pantalla la tiene en la lista de su ventana (Nativo/PantallaRocola.Vistas.cs), la pinta con Pinta y le da el raton como WinForms al control (Raton); ya no es partial (como en XP): RenderContent recibe el lienzo (su OnPaint es Pinta)
        {
            private bool _neon;
            public bool Neon { get { return _neon; } set { if (_neon != value) { _neon = value; Invalidate(); } } }
            private double _value;
            public double Value { get { return _value; } set { double v = !(value > 0) ? 0 : (value > 1 ? 1 : value); if (v != _value) { _value = v; Invalidate(); } } } // NaN tampoco es progreso valido
            private Color _accent = DefaultAccent;   // ESTETICA: la barra toma el color del genero que suena
            public Color Accent { get { return _accent; } set { if (value.ToArgb() != _accent.ToArgb()) { _accent = value; Invalidate(); } } }

            private SKPaint trackB; private SKPaint trackP;   // riel: colores fijos -> se cachean (se dibuja en cada reconstruccion de UI)   // EN LINUX: SolidBrush y Pen: SKPaint

            void IDisposable.Dispose() { Dispose(true); } private void Dispose(bool disposing)   // EN LINUX: protected override void Dispose(bool disposing) de Control: la llama la pantalla al desecharse la ventana (PantallaRocola.Ventana.cs, DesechaVista: Control.Dispose desecha a los hijos) con disposing = true, como WinForms; sin finalizador no hay Dispose(false), que aqui no hacia nada
            {
                // Solo recursos creados por esta vista: Font y portadas recibidas son prestadas.
                try { if (disposing) { SueltaDibujo(ref trackB); SueltaDibujo(ref trackP); } }
                finally { }   // EN LINUX: base.Dispose(disposing) (sacarla de la ventana, su handle, el aviso Disposed): lo hace la pantalla despues de llamar aqui, en el mismo orden (Nativo/PantallaRocola.Ventana.cs)
            }

            public ProgressView()
            {
                caja = new CajaVista(this); caja.RepintaConMedida = false;   // EN LINUX: this.SetStyle(AllPaintingInWmPaint | UserPaint | OptimizedDoubleBuffer | SupportsTransparentBackColor, true): sin ventana propia no hay WM_ERASEBKGND, doble bufer ni comprobacion del fondo transparente: la pinta su Pinta entera; SIN ResizeRedraw (no lo pone): al cambiar de medida no se pinta entera; Selectable, TabStop, StandardClick y StandardDoubleClick, los de fabrica de Control, que la pantalla conserva (IVista)
                this.BackColor = Color.Transparent;
            }

            public void Pinta(SKCanvas g) { RenderContent(g, false, false); } private readonly CajaVista caja; public Rectangle Bounds { get { return caja.Bounds; } set { caja.Bounds = value; } } public int Left { get { return caja.Left; } set { caja.Left = value; } } public int Top { get { return caja.Top; } set { caja.Top = value; } } public int Width { get { return caja.Width; } set { caja.Width = value; } } public int Height { get { return caja.Height; } set { caja.Height = value; } } public void SetBounds(int x, int y, int width, int height) { caja.SetBounds(x, y, width, height); } public bool Visible { get { return caja.Visible; } set { caja.Visible = value; } } public void Invalidate() { caja.Invalidate(); } private Color backColor = CajaPieza.ColorDeFondo; public Color BackColor { get { return backColor; } set { if (backColor.Equals(value)) return; backColor = value; caja.Invalidate(); } }   // EN LINUX: protected override void OnPaint(PaintEventArgs e) { RenderContent(e.Graphics); }: la pinta la pantalla (IVista.Pinta) en su lienzo, con el estado del Graphics de un WM_PAINT (el de fabrica: sin copia ni medio pixel); lo que XP le dejaba al Graphics (el suavizado) se iba con el. En la misma linea, lo que XP usa de este control por fuera y le daba Control: Bounds, Left, Top, Width, Height, SetBounds, Visible e Invalidate (con su CajaVista) y el BackColor: un campo propio que repinta al cambiar (Control.OnBackColorChanged); el constructor de XP lo pone transparente
            // Dibuja la barra de progreso en cualquier Graphics (el control, o la textura de UI del modo GPU).
            public void RenderContent(SKCanvas g, bool copia, bool medio)   // EN LINUX: el lienzo de Skia y el estado del que llama que aqui no se pone (copia y medio pixel); la llaman directo su Pinta (el OnPaint de XP) y DrawCtrlOverlay (Form1.Video.cs)
            {
                bool suave = true;   // EN LINUX: g.SmoothingMode = AntiAlias: el estado del dibujo en variables
                int w = Width, h = Height;
                if (w < 4 || h < 4) return;
                if (_neon)
                {
                    // El brillo cabe dentro de la altura existente, también al hornear la UI GPU.
                    // Trazos simples: sin bitmap intermedio, desenfoque ni reloj de animación.
                    float pad = Math.Min((w - 1) * 0.25f, Math.Min(4f, (h - 1) * 0.5f));
                    float y = (h - 1) * 0.5f;
                    float end = w - 1 - pad;
                    using (SKPaint rail = new SKPaint { Color = Color.FromArgb(135, 8, 15, 35).Sk(), StrokeWidth = Math.Max(1f, h - 2) })   // EN LINUX: Pen(color, ancho): la pluma en un SKPaint (Nativo/Pixel.cs le pone el minimo de un pixel y las esquinas de GDI+)
                    { rail.StrokeCap = SKStrokeCap.Round; Pixel.Linea(g, pad, y, end, y, rail, suave, medio, copia); }   // EN LINUX: StartCap = EndCap = Round; g.DrawLine (Nativo/Pixel.cs)
                    float length = (float)(_value * (end - pad));
                    if (length > 0)
                    {
                        Color tint = Lighten(_accent, 0.35);
                        using (SKPaint halo = new SKPaint { Color = Color.FromArgb(45, tint).Sk(), StrokeWidth = Math.Max(1f, h - 1) })   // EN LINUX: Pen(color, ancho)
                        using (SKPaint tube = new SKPaint { Color = Color.FromArgb(160, tint).Sk(), StrokeWidth = Math.Max(1f, h * 0.48f) })   // EN LINUX: Pen(color, ancho)
                        using (SKPaint core = new SKPaint { Color = Lighten(_accent, 0.88).Sk(), StrokeWidth = Math.Max(1f, h * 0.16f) })   // EN LINUX: Pen(color, ancho)
                        {
                            halo.StrokeCap = tube.StrokeCap = core.StrokeCap = SKStrokeCap.Round;   // EN LINUX: las dos puntas de cada pluma, redondas (StartCap = EndCap = Round)
                            Pixel.Linea(g, pad, y, pad + length, y, halo, suave, medio, copia);   // EN LINUX: g.DrawLine
                            Pixel.Linea(g, pad, y, pad + length, y, tube, suave, medio, copia);   // EN LINUX: g.DrawLine
                            Pixel.Linea(g, pad, y, pad + length, y, core, suave, medio, copia);   // EN LINUX: g.DrawLine
                        }
                    }
                    return;
                }

                // Riel HUNDIDO: oscuro translucido + borde interior tenue (parece rebajado, no plano).
                Rectangle track = new Rectangle(0, 0, w - 1, h - 1);
                if (trackB == null) { trackB = new SKPaint { Color = Color.FromArgb(130, 6, 10, 26).Sk() }; trackP = new SKPaint { Color = Color.FromArgb(40, 255, 255, 255).Sk(), StrokeWidth = 1f }; }   // EN LINUX: new SolidBrush(color) y new Pen(color, 1)
                using (SKPath tp = ContornoRedondo(track, h / 2))   // EN LINUX: GraphicsPath y RoundedPath (Form1.Fondo.cs) -> el SKPath de ContornoRedondo (Form1.Fondo.cs, ya traducida: el mismo trazo, par-impar y cerrado), directo, y se suelta como en XP
                {
                    Pixel.Rellena(g, tp, trackB, suave, medio, copia);   // EN LINUX: g.FillPath (Nativo/Pixel.cs) con el estado del lienzo
                    Pixel.Traza(g, tp, trackP, suave, medio, copia);   // EN LINUX: g.DrawPath (Nativo/Pixel.cs) con el estado del lienzo
                }

                int fw = (int)(_value * (w - 2));
                if (fw >= 3)
                {
                    Rectangle fill = new Rectangle(1, 1, fw, h - 3);
                    int rad = Math.Max(1, (h - 3) / 2);
                    using (SKPath fp = ContornoRedondo(fill, rad))   // EN LINUX: RoundedPath: el SKPath de ContornoRedondo, directo
                    {
                        // halo "neon" alrededor del relleno (acorde al cielo estrellado)
                        using (SKPaint glow = new SKPaint { Color = Color.FromArgb(70, Lighten(_accent, 0.5)).Sk(), StrokeWidth = 3f }) { glow.StrokeJoin = SKStrokeJoin.Round; Pixel.Traza(g, fp, glow, suave, medio, copia); }   // EN LINUX: Pen(color, 3) con LineJoin.Round y g.DrawPath
                        // cuerpo: degradado vertical brillante arriba -> acento abajo
                        using (SKShader fbS = Degradado.Lineal(new Rectangle(fill.X, fill.Y, fill.Width, fill.Height + 1), Lighten(_accent, 0.6), Shade(_accent, 0.1), Degradado.Vertical, true)) using (SKPaint fb = new SKPaint { Shader = fbS })   // EN LINUX: LinearGradientBrush(caja, a, b, Vertical): su shader (Nativo/Degradado.cs: el modo es un angulo escalable de 90) en un SKPaint; se sueltan los dos con sus using
                            Pixel.Rellena(g, fp, fb, suave, medio, copia);   // EN LINUX: g.FillPath (Nativo/Pixel.cs) con el estado del lienzo
                        // gloss: franja clara en la mitad superior (aspecto vidrioso)
                        Rectangle gloss = new Rectangle(fill.X + 1, fill.Y + 1, Math.Max(1, fill.Width - 2), Math.Max(1, (fill.Height - 1) / 2));
                        using (SKPath gpath = ContornoRedondo(gloss, Math.Max(1, gloss.Height / 2)))   // EN LINUX: RoundedPath: el SKPath de ContornoRedondo, directo
                        using (SKShader gbS = Degradado.Lineal(new Rectangle(gloss.X, gloss.Y, gloss.Width, gloss.Height + 1), Color.FromArgb(150, 255, 255, 255), Color.FromArgb(15, 255, 255, 255), Degradado.Vertical, true)) using (SKPaint gb = new SKPaint { Shader = gbS })   // EN LINUX: LinearGradientBrush(caja, a, b, Vertical): su shader en un SKPaint
                            Pixel.Rellena(g, gpath, gb, suave, medio, copia);   // EN LINUX: g.FillPath (Nativo/Pixel.cs) con el estado del lienzo
                        // borde nitido brillante
                        using (SKPaint edge = new SKPaint { Color = Color.FromArgb(180, Lighten(_accent, 0.65)).Sk(), StrokeWidth = 1f }) Pixel.Traza(g, fp, edge, suave, medio, copia);   // EN LINUX: Pen(color, 1) y g.DrawPath
                    }
                }
            }
        }

        // ==========  LISTA DE CANCIONES (dibujada a mano, no ListBox nativo) ==========
        // Reemplaza al ListBox: asi el interior del disco se puede componer por GPU (un control nativo no se
        // puede poner sobre D3D). Es una VISTA de UNA pagina: la seleccion global la maneja el form (songSel).
        private partial class SongListView : IVista, IDisposable   // EN LINUX: : Control -> sin herencia (port nativo, vistas-disco: W3a): una vista de la pantalla nativa (Nativo/IVista.cs) con su CajaVista; la pantalla la tiene en la lista de su ventana (Nativo/PantallaRocola.Vistas.cs), la pinta con Pinta y le da el raton como WinForms al control (Raton); partial como en XP (AcabadoGpu.cs, DiscoVivoGpu.cs)
        {
            public Func<int> GetCount;          // total de items (songItems.Count)
            public Func<int, string> GetText;   // texto del item i
            public Func<int, string> GetRight;   // texto CORTO a la derecha del item i (la duracion); "" = nada
            public Func<int, int> GetQueuePos;   // 0 = no esta pedida; n = va en el puesto n de la cola
            // SEPARADO de la cola a proposito: una cancion puede estar SONANDO y ADEMAS estar pedida otra
            // vez, y el cliente necesita las dos cosas -que la esta oyendo, y que ya la va a volver a oir-.
            // Con un solo dato una marca tapaba a la otra.
            public Func<int, bool> GetSonando;
            public Func<int, string> GetGenero;  // etiqueta de genero del item i ("" = aun no se sabe)
            public int PageStart = 0;           // primer item de la pagina visible
            public int Sel = 0;                 // seleccion GLOBAL (entre todas las paginas)
            public int Datos = 0;               // sube cuando cambia el CONTENIDO (cola, generos, duraciones): obliga a rehornear
            public int RowH = 30;
            public Color Accent = DefaultAccent;   // color del genero (para el resaltado)
            public Action<int> OnActivate;      // doble-click sobre un item (encolar)
            public Action<int> OnPick;          // click simple: fija la seleccion

            private SKPaint hlB; private SKPaint hlP;   // EN LINUX: SolidBrush y Pen: SKPaint
            private SKPaint txtB; private FormatoTexto txtFmt; private SKPaint bgB;   // EN LINUX: SolidBrush: SKPaint; StringFormat: FormatoTexto (Nativo/TextoGdiPlus.cs)
            private SKPaint durB; private FormatoTexto durFmt;   // duracion: gris suave, pegada a la derecha   // EN LINUX: SKPaint y FormatoTexto
            // El circulito del numero de pista y la marca de "ya pedida". Todo cacheado: la lista se redibuja
            // entera cada vez que cambia algo, y crear una brocha por fila seria basura por gusto.
            private SKPaint colaB;   // EN LINUX: SolidBrush: SKPaint
            // Sin tarjeta grafica no hay lista transparente y esto no compila nada: es un metodo parcial
            // sin cuerpo, que el compilador borra junto con su llamada.
            partial void SueltaAcabadoGpu();
            private Rocola.Nativo.Letra fNum, fCola; private float fontFuente = -1f;   // EN LINUX: Font: Letra (Nativo/Letras.cs)
            private FormatoTexto cenFmt;   // EN LINUX: StringFormat: FormatoTexto
            // EL CIRCULITO Y LA PASTILLA, HORNEADOS. Dibujar dos elipses suavizadas por fila costaba 80 us por
            // fila -mas que todo el resto de la fila junta- y la pastilla otros 55. Como son SIEMPRE la misma
            // figura, se pintan una vez a un mapa de bits y despues cada fila solo las copia. Lo unico que se
            // sigue dibujando por fila es el numero, que si cambia.
            private SKBitmap bmpCirc, bmpCircCola, bmpCircSon;   // EN LINUX: Bitmap: un SKBitmap (Bgra8888 premultiplicado, lo que era Format32bppPArgb)
            // Las pastillas se hornean POR ANCHO: cada texto mide lo suyo ("SONANDO" no mide lo mismo que
            // "EN COLA 12"), y con un ancho fijo el texto se salia -de ahi que se leyera "SONAND"-.
            private readonly Dictionary<int, SKBitmap> hornoPastV = new Dictionary<int, SKBitmap>();   // EN LINUX: SKBitmap
            private readonly Dictionary<int, SKBitmap> hornoPastA = new Dictionary<int, SKBitmap>();   // EN LINUX: SKBitmap
            private int hornoPastAlto = -1;
            private SKBitmap Pastilla(bool ambar, int w, int h)   // EN LINUX: la pastilla horneada, un SKBitmap
            {
                if (h != hornoPastAlto) { TiraPastillas(); hornoPastAlto = h; }
                Dictionary<int, SKBitmap> horno = ambar ? hornoPastA : hornoPastV;   // EN LINUX: SKBitmap
                SKBitmap b;   // EN LINUX: SKBitmap
                if (horno.TryGetValue(w, out b) && b != null) return b;
                b = HorneaPastilla(w, h, ambar ? SonAmbar : ColaVerde);
                horno[w] = b;
                return b;
            }
            private void TiraPastillas()
            {
                foreach (SKBitmap b in hornoPastV.Values) if (b != null) b.Dispose();   // EN LINUX: SKBitmap
                foreach (SKBitmap b in hornoPastA.Values) if (b != null) b.Dispose();   // EN LINUX: SKBitmap
                hornoPastV.Clear(); hornoPastA.Clear();
            }
            private SKBitmap[] bmpDig, bmpDigCola, bmpDigSon;   // las diez cifras, tambien horneadas   // EN LINUX: SKBitmap
            private int hornoLado = -1, digW, digH;
            private float hornoCuerpo = -1f;
            private static SKBitmap HorneaCirculo(int lado, Color c, bool fuerte)   // EN LINUX: el circulito horneado, un SKBitmap
            {
                if (lado < 3) lado = 3;
                SKBitmap b = Mapas.Nuevo(lado, lado);   // EN LINUX: new Bitmap(w, h, Format32bppPArgb): un SKBitmap premultiplicado y transparente (Nativo/Mapas.cs)
                using (SKCanvas g = new SKCanvas(b))   // EN LINUX: Graphics.FromImage(b): un lienzo nuevo; su estado, el de fabrica, va en variables
                {
                    bool suave = true;   // EN LINUX: g.SmoothingMode = AntiAlias
                    g.Clear(Color.Transparent.Sk());   // EN LINUX: g.Clear(Color.Transparent)
                    RectangleF r = new RectangleF(0.6f, 0.6f, lado - 1.7f, lado - 1.7f);
                    using (SKPaint sb = new SKPaint { Color = Color.FromArgb(fuerte ? 70 : 34, c).Sk() }) Pixel.RellenaOvalo(g, r, sb, suave);   // EN LINUX: SolidBrush y g.FillEllipse (Nativo/Pixel.cs)
                    using (SKPaint p = new SKPaint { Color = Color.FromArgb(fuerte ? 150 : 60, c).Sk(), StrokeWidth = 1f }) Pixel.TrazaOvalo(g, r, p, suave);   // EN LINUX: Pen(color, 1) y g.DrawEllipse
                }
                return b;
            }
            private static SKBitmap HorneaPastilla(int w, int h, Color c)   // EN LINUX: la pastilla horneada, un SKBitmap
            {
                if (w < 4) w = 4;
                if (h < 4) h = 4;
                SKBitmap b = Mapas.Nuevo(w, h);   // EN LINUX: new Bitmap(w, h, Format32bppPArgb): un SKBitmap premultiplicado y transparente (Nativo/Mapas.cs)
                using (SKCanvas g = new SKCanvas(b))   // EN LINUX: Graphics.FromImage(b): un lienzo nuevo; su estado, el de fabrica, va en variables
                {
                    bool suave = true;   // EN LINUX: g.SmoothingMode = AntiAlias
                    g.Clear(Color.Transparent.Sk());   // EN LINUX: g.Clear(Color.Transparent)
                    using (SKPath gp = ContornoRedondo(new Rectangle(0, 0, w - 1, h - 1), h / 2))   // EN LINUX: GraphicsPath y RoundedPath (Form1.Fondo.cs) -> el SKPath de ContornoRedondo (Form1.Fondo.cs, ya traducida: el mismo trazo, par-impar y cerrado), directo, y se suelta como en XP
                    {
                        using (SKPaint sb = new SKPaint { Color = (RocolaOsVista59.Disco ? Color.FromArgb(175, 8, 12, 24) : Color.FromArgb(52, c)).Sk() }) Pixel.Rellena(g, gp, sb, suave);   // EN LINUX: SolidBrush y g.FillPath   // ROCOLA OS g1937: (XP) using (SKPaint sb = new SKPaint { Color = Color.FromArgb(52, c).Sk() }) Pixel.Rellena(g, gp, sb, suave);   // EN LINUX: SolidBrush y g.FillPath — (la 59, disco_59) las marcas sobre fondo oscuro: se leen sobre cualquier color
                        using (SKPaint p = new SKPaint { Color = Color.FromArgb(RocolaOsVista59.Disco ? 170 : 110, c).Sk(), StrokeWidth = 1f }) Pixel.Traza(g, gp, p, suave);   // EN LINUX: Pen(color, 1) y g.DrawPath   // ROCOLA OS g1938: (XP) using (SKPaint p = new SKPaint { Color = Color.FromArgb(110, c).Sk(), StrokeWidth = 1f }) Pixel.Traza(g, gp, p, suave);   // EN LINUX: Pen(color, 1) y g.DrawPath — (la 59, disco_59) con el borde un poco mas fuerte
                    }
                }
                return b;
            }
            // Las diez cifras, de un ancho comun para que los numeros queden alineados entre filas.
            private void HorneaCifras(Rocola.Nativo.Letra f, Color c, out SKBitmap[] destino, out int w, out int h)   // EN LINUX: la Letra de las cifras y sus mapas, SKBitmap
            {
                w = 6; h = 8;
                // EN LINUX: using (Bitmap med = new Bitmap(4, 4)): el mapa de 4x4 solo daba un Graphics con que medir, y medir no pide lienzo (TextoGdiPlus.Mide)
                // EN LINUX: using (Graphics g = Graphics.FromImage(med)): su modo de letra, el de fabrica de un Graphics nuevo (DelSistema), va en la llamada
                    for (int d = 0; d < 10; d++)
                    {
                        SizeF sz = TextoGdiPlus.Mide(((char)('0' + d)).ToString(), f, AjusteLetra.DelSistema, new SizeF(999, 999999f), FormatoTexto.TipograficoCompartido);   // EN LINUX: g.MeasureString(s, f, 999, GenericTypographic): en una caja de 999 de ancho y 999999 de alto (la sobrecarga de .NET), con EL tipografico compartido y el modo de letra de un Graphics nuevo
                        if (sz.Width > w) w = (int)Math.Ceiling(sz.Width);
                        if (sz.Height > h) h = (int)Math.Ceiling(sz.Height);
                    }
                w += 2; h += 2;
                destino = new SKBitmap[10];   // EN LINUX: SKBitmap
                // EN LINUX: using (StringFormat sf = new StringFormat()): el formato es un FormatoTexto (abajo), que no se suelta; el bloque queda como estaba
                {
                    FormatoTexto sf = new FormatoTexto(); sf.Horizontal = Alinea.Centro; sf.Vertical = Alinea.Centro;   // EN LINUX: new StringFormat() con Alignment y LineAlignment = Center (Nativo/TextoGdiPlus.cs)
                    sf.Banderas = BanderasTexto.SinPartir;   // EN LINUX: FormatFlags = NoWrap: reemplaza todas las banderas
                    using (SKPaint sb = new SKPaint { Color = c.Sk() })   // EN LINUX: SolidBrush: el pincel de un color en un SKPaint
                        for (int d = 0; d < 10; d++)
                        {
                            SKBitmap b = Mapas.Nuevo(w, h);   // EN LINUX: new Bitmap(w, h, Format32bppPArgb): un SKBitmap premultiplicado y transparente (Nativo/Mapas.cs)
                            using (SKCanvas g = new SKCanvas(b))   // EN LINUX: Graphics.FromImage(b): un lienzo nuevo; su estado, el de fabrica, va en variables
                            {
                                // EN LINUX: g.SmoothingMode = AntiAlias: aqui solo se escribe texto, que no mira el suavizado (lo manda el modo de letra)
                                AjusteLetra ajuste = AjusteLetra.Suave;   // EN LINUX: g.TextRenderingHint = AntiAlias, en una variable
                                g.Clear(Color.Transparent.Sk());   // EN LINUX: g.Clear(Color.Transparent)
                                TextoGdiPlus.Escribe(g, ((char)('0' + d)).ToString(), f, ajuste, sb, new RectangleF(0, 0, w, h), sf);   // EN LINUX: g.DrawString (Nativo/TextoGdiPlus.cs): sin copia ni medio pixel (un Graphics nuevo)
                            }
                            destino[d] = b;
                        }
                }
            }
            // Pinta un numero copiando sus cifras ya horneadas, centrado en 'cx'.
            // marca: 0 = normal, 1 = pedida (verde), 2 = sonando ahora (ambar)
            private void PintaNumero(SKCanvas g, bool copia, Filtro filtro, bool medio, int v, float cx, float cy, int marca)   // EN LINUX: el lienzo de Skia y lo que pesa aqui del estado del que llama (copia, filtro y medio pixel)
            {
                SKBitmap[] set = RocolaOsDoradoCifras((marca == 2) ? bmpDigSon : (marca == 1) ? bmpDigCola : bmpDig, marca);   // EN LINUX: SKBitmap   // ROCOLA OS g665: (XP) SKBitmap[] set = (marca == 2) ? bmpDigSon : (marca == 1) ? bmpDigCola : bmpDig;   // EN LINUX: SKBitmap — en el disco dorado abierto, las cifras van oscuras sobre su circulo de oro, como en la maqueta (RocolaOs/RocolaOs.DiscoDoradoCubierta.cs; los demas discos y las pedidas o la que suena, las de XP)
                if (set == null) return;
                if (v < 0) v = 0;
                int cifras = (v < 10) ? 1 : (v < 100) ? 2 : (v < 1000) ? 3 : 4;
                int x = (int)(cx - cifras * digW * 0.5f), y = (int)(cy - digH * 0.5f);
                int div = 1;
                for (int k = 1; k < cifras; k++) div *= 10;
                for (int k = 0; k < cifras; k++)
                {
                    int d = (v / div) % 10; div /= 10;
                    if (d >= 0 && d <= 9) { SKBitmap im = set[d]; if (im != null) Imagenes.Pinta(g, im, new SKRect(0, 0, im.Width, im.Height), new SKRect(x + k * digW, y, x + k * digW + im.Width, y + im.Height), filtro, medio, copia); }   // EN LINUX: g.DrawImageUnscaled(imagen, x, y): entera y en su tamano en ese punto, con el filtro, el medio pixel y la copia del lienzo (Nativo/Imagenes.cs); una nula no se pinta, como en GDI+
                }
            }

            // PASTILLA DE GENERO ya dibujada. Se hornea UNA por etiqueta (son una docena en toda la rocola)
            // y luego cada fila solo la copia. Dibujar por fila un rectangulo redondeado con borde mas su
            // texto era justo lo que encarecia la lista, y la lista se repinta entera al moverse por ella.
            private readonly Dictionary<string, SKBitmap> hornoGen = new Dictionary<string, SKBitmap>();   // EN LINUX: SKBitmap
            private float hornoGenCuerpo = -1f;
            private SKBitmap HorneaGenero(string etiqueta)   // EN LINUX: la pastilla del genero horneada, un SKBitmap
            {
                if (string.IsNullOrEmpty(etiqueta) || fCola == null) return null;
                if (Math.Abs(hornoGenCuerpo - fCola.Puntos) > 0.01f) { TiraHornoGen(); hornoGenCuerpo = fCola.Puntos; }   // EN LINUX: Font.SizeInPoints
                SKBitmap b;   // EN LINUX: SKBitmap
                if (hornoGen.TryGetValue(etiqueta, out b)) return b;
                Color c = ColorDeEtiqueta(etiqueta);
                int w, h;
                // EN LINUX: using (Bitmap med = new Bitmap(4, 4)): el mapa de 4x4 solo daba un Graphics con que medir, y medir no pide lienzo (TextoGdiPlus.Mide)
                // EN LINUX: using (Graphics mg = Graphics.FromImage(med)): su modo de letra, el de fabrica de un Graphics nuevo (DelSistema), va en la llamada
                {
                    SizeF sz = TextoGdiPlus.Mide(etiqueta, fCola, AjusteLetra.DelSistema, new SizeF(999, 999999f), FormatoTexto.TipograficoCompartido);   // EN LINUX: mg.MeasureString(s, f, 999, GenericTypographic): caja de 999 x 999999, EL tipografico compartido y el modo de letra de un Graphics nuevo
                    w = (int)Math.Ceiling(sz.Width) + 16;
                    h = (int)Math.Ceiling(sz.Height) + 5;
                }
                if (w < 8) w = 8; if (h < 8) h = 8;
                b = Mapas.Nuevo(w, h);   // EN LINUX: new Bitmap(w, h, Format32bppPArgb): un SKBitmap premultiplicado y transparente (Nativo/Mapas.cs)
                using (SKCanvas g = new SKCanvas(b))   // EN LINUX: Graphics.FromImage(b): un lienzo nuevo; su estado, el de fabrica, va en variables
                {
                    bool suave = true;   // EN LINUX: g.SmoothingMode = AntiAlias
                    AjusteLetra ajuste = AjusteLetra.Suave;   // EN LINUX: g.TextRenderingHint = AntiAlias
                    g.Clear(Color.Transparent.Sk());   // EN LINUX: g.Clear(Color.Transparent)
                    // El MISMO aspecto que la pastilla de genero de los resultados del buscador: relleno muy
                    // tenue del color del genero, borde fino y el texto en ese color aclarado.
                    using (SKPath gp = ContornoRedondo(new Rectangle(0, 0, w - 1, h - 1), Math.Min(7, (h - 1) / 2)))   // EN LINUX: GraphicsPath y RoundedPath (Form1.Fondo.cs) -> el SKPath de ContornoRedondo (Form1.Fondo.cs, ya traducida: el mismo trazo, par-impar y cerrado), directo, y se suelta como en XP
                    {
                        using (SKPaint sb = new SKPaint { Color = Color.FromArgb(60, c).Sk() }) Pixel.Rellena(g, gp, sb, suave);   // EN LINUX: SolidBrush y g.FillPath
                        using (SKPaint pn = new SKPaint { Color = Color.FromArgb(120, c).Sk(), StrokeWidth = 1f }) Pixel.Traza(g, gp, pn, suave);   // EN LINUX: Pen(color, 1) y g.DrawPath
                    }
                    // EN LINUX: using (StringFormat sf = new StringFormat()): el formato es un FormatoTexto (abajo), que no se suelta; el bloque queda como estaba
                    {
                        FormatoTexto sf = new FormatoTexto(); sf.Horizontal = Alinea.Centro; sf.Vertical = Alinea.Centro;   // EN LINUX: new StringFormat() con Alignment y LineAlignment = Center
                        sf.Banderas = BanderasTexto.SinPartir;   // EN LINUX: FormatFlags = NoWrap: reemplaza todas las banderas
                        using (SKPaint sb = new SKPaint { Color = Lighten(c, 0.45).Sk() })   // EN LINUX: SolidBrush: el pincel de un color en un SKPaint
                            TextoGdiPlus.Escribe(g, etiqueta, fCola, ajuste, sb, new RectangleF(0, 0, w, h), sf);   // EN LINUX: g.DrawString (Nativo/TextoGdiPlus.cs)
                    }
                }
                hornoGen[etiqueta] = b;
                return b;
            }
            private void TiraHornoGen()
            {
                foreach (SKBitmap b in hornoGen.Values) if (b != null) b.Dispose();   // EN LINUX: SKBitmap
                hornoGen.Clear();
            }

            private void EnsureHorno(int lado, int ph)
            {
                if (bmpDig == null || Math.Abs(hornoCuerpo - fNum.Puntos) > 0.01f)   // EN LINUX: Font.SizeInPoints
                {
                    if (bmpDig != null) for (int i = 0; i < bmpDig.Length; i++) if (bmpDig[i] != null) bmpDig[i].Dispose();
                    if (bmpDigCola != null) for (int i = 0; i < bmpDigCola.Length; i++) if (bmpDigCola[i] != null) bmpDigCola[i].Dispose();
                    if (bmpDigSon != null) for (int i = 0; i < bmpDigSon.Length; i++) if (bmpDigSon[i] != null) bmpDigSon[i].Dispose();
                    int w1, h1, w2, h2, w3, h3;
                    HorneaCifras(fNum, Color.FromArgb(178, 190, 218), out bmpDig, out w1, out h1);
                    HorneaCifras(fNum, ColaVerde, out bmpDigCola, out w2, out h2);
                    HorneaCifras(fNum, SonAmbar, out bmpDigSon, out w3, out h3);
                    digW = Math.Max(w1, Math.Max(w2, w3)); digH = Math.Max(h1, Math.Max(h2, h3));
                    hornoCuerpo = fNum.Puntos;   // EN LINUX: Font.SizeInPoints
                }
                if (bmpCirc == null || hornoLado != lado)
                {
                    if (bmpCirc != null) bmpCirc.Dispose();
                    if (bmpCircCola != null) bmpCircCola.Dispose();
                    if (bmpCircSon != null) bmpCircSon.Dispose();
                    bmpCirc = HorneaCirculo(lado, NumGris, false);
                    bmpCircCola = HorneaCirculo(lado, ColaVerde, true);
                    bmpCircSon = HorneaCirculo(lado, SonAmbar, true);
                    hornoLado = lado;
                }
                if (hornoPastAlto != ph) { TiraPastillas(); hornoPastAlto = ph; }   // otro alto de fila: se rehornean
            }
            private static readonly Color NumGris = Color.FromArgb(150, 170, 220);

            public SongListView()
            {
                caja = new CajaVista(this); caja.RepintaConMedida = false;   // EN LINUX: SetStyle(AllPaintingInWmPaint | UserPaint | OptimizedDoubleBuffer, true): sin ventana propia no hay WM_ERASEBKGND ni doble bufer: la pinta su Pinta entera; SIN ResizeRedraw (no lo pone): al cambiar de medida no se pinta entera; Selectable, TabStop, StandardClick y StandardDoubleClick (el doble clic, abajo), los de fabrica de Control, que la pantalla conserva (IVista)
                BackColor = Shade(DefaultAccent, 0.76);
            }

            private void ClearFontDrawing()
            {
                SueltaDibujo(ref fNum); SueltaDibujo(ref fCola);
                SueltaBitmaps(ref bmpDig); SueltaBitmaps(ref bmpDigCola); SueltaBitmaps(ref bmpDigSon);   // EN LINUX: SueltaBitmaps (Form1.Pared.cs, ya traducida), directo: los mapas son SKBitmap[]
                if (hornoGen != null) TiraHornoGen();
                SueltaDibujo(ref hornoPag); SueltaDibujo(ref hornoAnt);
                fontFuente = hornoCuerpo = hornoGenCuerpo = -1f;
                slideTick = -1;
            }
            private void OnFontChanged(EventArgs e)   // EN LINUX: protected override void OnFontChanged: lo llama el Font de esta vista (junto a Pinta) cuando cambia la que se ve, como Control.Font
            {
                caja.Invalidate();   // EN LINUX: base.OnFontChanged(e): Control.OnFontChanged la repinta (Invalidate) y avisa FontChanged (nadie lo escucha; no tiene hijas)
                // Familia y estilo tambien importan: la firma anterior solo veia el cuerpo.
                ClearFontDrawing();
                Invalidate();
            }
            void IDisposable.Dispose() { Dispose(true); } private void Dispose(bool disposing)   // EN LINUX: protected override void Dispose(bool disposing) de Control: la llama la pantalla al desecharse la ventana (PantallaRocola.Ventana.cs, DesechaVista: Control.Dispose desecha a los hijos) con disposing = true, como WinForms; sin finalizador no hay Dispose(false), que aqui no hacia nada
            {
                try
                {
                    if (disposing)
                    {
                        ClearFontDrawing();
                        if (hornoPastV != null && hornoPastA != null) TiraPastillas();
                        SueltaDibujo(ref bmpCirc); SueltaDibujo(ref bmpCircCola); SueltaDibujo(ref bmpCircSon);
                        SueltaDibujo(ref hlB); SueltaDibujo(ref hlP); SueltaDibujo(ref txtB); txtFmt = null;   // EN LINUX: SueltaDibujo(ref txtFmt): un FormatoTexto no tiene nada que soltar; queda en null
                        SueltaDibujo(ref bgB); SueltaDibujo(ref durB); durFmt = null;   // EN LINUX: SueltaDibujo(ref durFmt): queda en null
                        SueltaDibujo(ref colaB); cenFmt = null;   // EN LINUX: SueltaDibujo(ref cenFmt): queda en null
                        SueltaAcabadoGpu();   // el velo y la clave de color de la lista transparente (solo con tarjeta)
                    }
                }
                finally { }   // EN LINUX: base.Dispose(disposing) (sacarla de la ventana, su handle, el aviso Disposed): lo hace la pantalla despues de llamar aqui, en el mismo orden (Nativo/PantallaRocola.Ventana.cs)
            }

            // ================= HOJEAR DENTRO DE UN DISCO =================
            // Un disco con mas de una pagina cambiaba de pagina DE GOLPE: catorce canciones se convertian en
            // otras catorce sin que nada dijera hacia donde te habias movido, y era facil perderse. Ahora la
            // pagina que dejas SALE por un lado y la que eliges ENTRA por el otro, con el mismo frenado suave
            // y la misma duracion que ya usa la pared de discos: la rocola se mueve toda igual.
            //
            // Y se puede hacer sin que cueste nada porque las dos paginas van HORNEADAS: dibujar una cuesta
            // 1,8 ms y durante la animacion hacen falta las dos en cada cuadro (3,7 ms, que en el equipo de
            // XP serian bastantes mas y romperian el movimiento). Horneadas, cada cuadro son dos copias.
            public const int SlideMs = 230;
            private int slideTick = -1; private float slideDesde;
            private SKBitmap hornoPag, hornoAnt;          // la pagina de ahora y la que se esta yendo   // EN LINUX: Bitmap: un SKBitmap (Bgra8888 premultiplicado, lo que era Format32bppPArgb)
            private long hornoSig = long.MinValue;      // que hay horneado (pagina, seleccion, tamano, datos...)
            private int hornoAncho = -1, hornoAlto = -1;

            // dir: +1 la nueva entra por la DERECHA (vas hacia delante), -1 por la izquierda.
            public void StartSlide(int dir)
            {
                int w = ClientSize.Width;
                if (w < 8 || hornoPag == null) { slideTick = -1; return; }   // sin nada horneado no hay de donde salir
                // Los dos mapas de bits se INTERCAMBIAN, no se tiran: uno pasa a ser la pagina que se va y en
                // el otro se dibuja encima la que entra. Tirarlos obligaria a reservar dos megas en cada
                // cambio de pagina, y hojeando deprisa eso son recogidas de basura -o sea, tirones- justo
                // mientras la animacion esta corriendo.
                SKBitmap t = hornoAnt; hornoAnt = hornoPag; hornoPag = t;   // EN LINUX: SKBitmap
                hornoSig = long.MinValue;
                slideDesde = dir * (float)w; slideTick = TickVivo();
            }
            public bool Sliding { get { return slideTick != -1 && Environment.TickCount - slideTick < SlideMs; } }
            // Olvida lo horneado y corta cualquier hojeo en curso. Se llama al ABRIR un disco: si no, venir de
            // la pagina 3 de otro disco haria "hojear" hasta la 1 del nuevo, que no significa nada.
            public void OlvidaPagina()
            {
                slideTick = -1;
                if (hornoAnt != null) { hornoAnt.Dispose(); hornoAnt = null; }
                if (hornoPag != null) { hornoPag.Dispose(); hornoPag = null; }
                hornoSig = long.MinValue; hornoAncho = hornoAlto = -1;
            }
            // Cuanto lleva hecha la animacion (0..1). Entra en la firma de la textura de UI del modo GPU: sin
            // eso la textura no se rehace y la animacion no se veria mover.
            public float SlidePaso
            {
                get
                {
                    if (slideTick == -1) return 1f;
                    int dt = Environment.TickCount - slideTick;
                    return (dt >= SlideMs) ? 1f : (dt / (float)SlideMs);
                }
            }
            // CURVA del hojeo (la misma que la pared de discos, para que las dos se muevan igual): devuelve
            // cuanto FALTA por recorrer, de 1 (recien empieza) a 0 (ya llego).
            internal static float CurvaLista(int dt)
            {
                if (dt < 0 || dt >= SlideMs) return 0f;
                float t = dt / (float)SlideMs;
                return (1f - t) * (1f - t) * (1f - t);   // frenado suave al llegar (cubico)
            }
            private float DesplazaAhora()
            {
                if (slideTick == -1) return 0f;
                int dt = Environment.TickCount - slideTick;
                if (dt < 0 || dt >= SlideMs) { slideTick = -1; return 0f; }   // el mapa de la pagina vieja se GUARDA: es el otro lado del intercambio
                return slideDesde * CurvaLista(dt);
            }

            // Lo que identifica al mapa de bits horneado. Si algo de esto cambia, hay que volver a dibujarlo.
            private long FirmaPagina(int w, int h)
            {
                long k = 17;
                k = k * 31 + PageStart; k = k * 31 + Sel; k = k * 31 + Datos;
                k = k * 31 + w; k = k * 31 + h; k = k * 31 + RowH;
#if ROCOLA_GPU
                // El acento solo pinta el resaltado. La capa sin seleccion no cambia con el tinte.
                k = k * 31 + (pintandoGpu && Sel < 0 ? 0 : Accent.ToArgb());
#else
                k = k * 31 + Accent.ToArgb();
#endif
                k = k * 31 + BackColor.ToArgb();
                k = k * 31 + (int)(Font.Puntos * 64f);   // EN LINUX: Font.SizeInPoints -> Letra.Puntos (Nativo/Letras.cs)
                k = k * 31 + ((GetCount != null) ? GetCount() : 0);
#if ROCOLA_GPU
                if (Vivo != 0) { k = k * 31 + Vivo; k = k * 31 + EsperaVer; }   // lo que cambia con la tarjeta (DiscoVivoGpu.cs)
                if (pintandoGpu) k = k * 31 + 7;   // la fila elegida dentro del cristal (DentroDelCristal): otro horneado
#endif
                return k;
            }

            // Asegura que 'hornoPag' es la pagina de ahora, dibujada tal cual. El fondo del horneado es OPACO
            // -el mismo relleno que pinta la lista- asi que copiarlo despues da EXACTAMENTE los mismos pixeles
            // que dibujarlo directo. (Hornear sobre transparente NO valdria: el texto suavizado sale mas fino.)
            private void AseguraHorneada(int w, int h)
            {
                long sig = FirmaPagina(w, h);
                if (hornoPag != null && hornoSig == sig && hornoAncho == w && hornoAlto == h) return;
                if (hornoPag == null || hornoAncho != w || hornoAlto != h)
                {
                    if (hornoPag != null) hornoPag.Dispose();
                    if (hornoAnt != null && (hornoAncho != w || hornoAlto != h)) { hornoAnt.Dispose(); hornoAnt = null; slideTick = -1; }
                    hornoPag = Mapas.Nuevo(w, h);   // EN LINUX: new Bitmap(w, h, Format32bppPArgb): un SKBitmap premultiplicado y transparente (Nativo/Mapas.cs)
                    hornoAncho = w; hornoAlto = h;
                }
#if ROCOLA_GPU
                eqIdx = -1;   // donde van las barritas del ecualizador: lo vuelve a apuntar este horneado (DiscoVivoGpu.cs)
                gpuSnapshotSel = -1;   // el mapa nuevo ya no contiene la fila guardada del mapa anterior
#endif
                using (SKCanvas gb = new SKCanvas(hornoPag)) { bool suave = false; PintaPagina(gb, ref suave, AjusteLetra.DelSistema, false, Filtro.Bilineal, false, PageStart); }   // EN LINUX: Graphics.FromImage(hornoPag): un lienzo nuevo, con el estado de fabrica de un Graphics (sin suavizar -PintaPagina lo cambia-, DelSistema, sin copia, Bilinear, sin medio pixel)
                hornoSig = sig;
            }

            // Lo que ve el cliente: la pagina horneada, y mientras se hojea, las DOS deslizandose.
            public void RenderContent(SKCanvas g, bool copia, Filtro filtro, bool medio)   // EN LINUX: el lienzo de Skia y lo que pesa aqui del estado del que llama (copia, filtro y medio pixel); la llaman directo su Pinta (el OnPaint de XP, abajo), DrawCtrlOverlay (Form1.Video.cs) y EnSeco (Form1.Portadas.cs y PrecargaPaginaGpu.cs)
            {
                int w = ClientSize.Width, h = ClientSize.Height;
                if (w < 4 || h < 4) return;
                AseguraHorneada(w, h);
                float dx = DesplazaAhora();
                if (dx == 0f || hornoAnt == null) { Imagenes.Pinta(g, hornoPag, new SKRect(0, 0, hornoPag.Width, hornoPag.Height), new SKRect(0, 0, hornoPag.Width, hornoPag.Height), filtro, medio, copia); return; }   // EN LINUX: g.DrawImageUnscaled(hornoPag, 0, 0): entera y en su tamano, con el filtro, el medio pixel y la copia del lienzo (Nativo/Imagenes.cs)
                // La que SE VA sale por el lado contrario al que entra la nueva.
                { int xa = (int)(dx - slideDesde); Imagenes.Pinta(g, hornoAnt, new SKRect(0, 0, hornoAnt.Width, hornoAnt.Height), new SKRect(xa, 0, xa + hornoAnt.Width, hornoAnt.Height), filtro, medio, copia); }   // EN LINUX: g.DrawImageUnscaled(hornoAnt, x, 0)
                { int xp = (int)dx; Imagenes.Pinta(g, hornoPag, new SKRect(0, 0, hornoPag.Width, hornoPag.Height), new SKRect(xp, 0, xp + hornoPag.Width, hornoPag.Height), filtro, medio, copia); }   // EN LINUX: g.DrawImageUnscaled(hornoPag, x, 0)
            }

            public int RowsPerPage { get { int ih = Math.Max(1, RowH); return Math.Max(1, ClientSize.Height / ih); } }

            public void Pinta(SKCanvas g) { RenderContent(g, false, Filtro.Bilineal, false); }   // EN LINUX: protected override void OnPaintBackground(PaintEventArgs e) { /* todo en OnPaint */ } y OnPaint(e) { RenderContent(e.Graphics); }: la pinta la pantalla (IVista.Pinta) en su lienzo, fondo y contenido (la pantalla no le pinta fondo), con el estado del Graphics de un WM_PAINT (el de fabrica: sin copia, filtro bilineal, sin medio pixel)
            private readonly CajaVista caja; public Rectangle Bounds { get { return caja.Bounds; } set { caja.Bounds = value; } } public int Left { get { return caja.Left; } set { caja.Left = value; } } public int Top { get { return caja.Top; } set { caja.Top = value; } } public int Width { get { return caja.Width; } set { caja.Width = value; } } public int Height { get { return caja.Height; } set { caja.Height = value; } } public void SetBounds(int x, int y, int width, int height) { caja.SetBounds(x, y, width, height); } public bool Visible { get { return caja.Visible; } set { caja.Visible = value; } } public void Invalidate() { caja.Invalidate(); } public Size ClientSize { get { return new Size(caja.Width, caja.Height); } } private Color backColor = CajaPieza.ColorDeFondo; public Color BackColor { get { return backColor; } set { if (!value.IsEmpty && value.A < 255) throw new ArgumentException("Control does not support transparent background colors."); if (backColor.Equals(value)) return; backColor = value; caja.Invalidate(); } } private Rocola.Nativo.Letra font; public Rocola.Nativo.Letra Font { get { return font ?? CajaPieza.LetraDeFabrica; } set { Rocola.Nativo.Letra antes = Font; if (value == null ? font != null : (font == null || !Letras.Iguales(value, font))) font = value; if (value == null || !Letras.Iguales(antes, value)) OnFontChanged(EventArgs.Empty); } }   // EN LINUX: (el OnPaint de XP va en Pinta, arriba) lo que XP usa de este control por fuera y le daba Control: Bounds, Left, Top, Width, Height, SetBounds, Visible, Invalidate y ClientSize (con su CajaVista; el cliente de un control sin borde ni barras es su medida: lo leen esta clase y AcabadoGpu.cs), el BackColor: un campo propio que repinta al cambiar (Control.OnBackColorChanged) y, como Control sin SupportsTransparentBackColor, no admite un color con alfa; sin poner seria el de su dueno (ambiental): Form1 siempre lo pone antes de leerlo (lo pone tambien su constructor), y la Font: Font -> Letra (Nativo/Letras.cs, rotulos-y-letras), con lo de Control.Font: sin la suya, la del dueno (propiedad ambiental), que es la de la ventana, que XP nunca cambia: Control.DefaultFont, la letra de fabrica de XP, el mismo objeto (CajaPieza.LetraDeFabrica: Microsoft Sans Serif de 8,25 puntos); con Font.Equals (Letras.Iguales); al ponerla, la propia solo cambia si es otra letra (una igual deja el objeto de antes) y avisa si la que se ve cambia (resolved.Equals(value)) (Form1.cs y DiscoVivoGpu.cs la ponen)

            // Dibuja la pagina visible en cualquier Graphics (el control, o la textura de UI del modo GPU).
            // El fondo es OPACO (como el ListBox): la lista tapa el starfield donde esta (igual que en CPU).
            // Dibuja UNA pagina entera (la que empiece en 'arranque'). Antes esto era RenderContent tal cual;
            // se separo para poder HORNEARLA a un mapa de bits y despues solo copiarla: dibujar una pagina
            // cuesta 1,8 ms -son catorce filas con su texto, su numero, su genero y su duracion- y al hojear
            // hacen falta DOS a la vez, en cada cuadro de la animacion. Horneada, cada cuadro es una copia.
            // LA FILA ELEGIDA, DENTRO DEL CRISTAL (solo con tarjeta grafica). El cristal de la lista (BakeSongGlassTint) tiene
            // esquinas de radio min(28, lado/4); la fila elegida se apartaba solo 4 px del borde y, en la primera y la ultima
            // fila, sus esquinas se salian por la curva. Con la tarjeta se recorta a la forma del cristal: sigue la curva de
            // la esquina sin estrecharse (no pisa el numero). Las filas del medio quedan igual.
#if ROCOLA_GPU
            internal bool pintandoGpu; internal int gpuFilaY;
            // Recorta lo que se pinte a la forma del cristal, 2 px hacia dentro (la fila elegida sigue la curva de la esquina).
            internal void RecortaAlCristal(SKCanvas g)   // EN LINUX: el lienzo de Skia
            {
                int w = ClientSize.Width, h = ClientSize.Height;
                int R = Math.Min(28, Math.Min(w, h) / 4);
                SKPath p = ContornoRedondo(new Rectangle(3, 3 - gpuFilaY, w - 7, h - 7), Math.Max(1, R - 2));   // EN LINUX: GraphicsPath y RoundedPath (Form1.Fondo.cs) -> el SKPath de ContornoRedondo (Form1.Fondo.cs, ya traducida: el mismo trazo, par-impar y cerrado), directo; se suelta como en XP (p.Dispose, abajo)
                g.ClipPath(p, SKClipOperation.Intersect, false);   // EN LINUX: g.SetClip(trazo, Intersect): se suma al recorte que haya, en pixeles enteros (sin suavizar, como GDI+); lo quita el Restore de quien llama
                p.Dispose();
            }
#endif
            private void PintaPagina(SKCanvas g, ref bool suave, AjusteLetra ajuste, bool copia, Filtro filtro, bool medio, int arranque)   // EN LINUX: el lienzo de Skia y el estado de su Graphics como parametros: el suavizado por referencia, porque PintaPagina lo deja puesto y la siguiente llamada sobre el mismo lienzo lo hereda (AcabadoGpu.cs: las dos de la fila elegida), como en XP
            {
                int w = ClientSize.Width, h = ClientSize.Height;
                if (w < 4 || h < 4) return;
                int n = (GetCount != null) ? GetCount() : 0;
                int rpp = RowsPerPage;
                if (hlB == null) { hlB = new SKPaint { Color = Color.Black.Sk() }; hlP = new SKPaint { Color = Color.Black.Sk(), StrokeWidth = 1.4f }; }   // EN LINUX: new SolidBrush(Color.Black) y new Pen(Color.Black, 1,4)
                if (txtB == null)
                {   // GDI+ (DrawString), NO TextRenderer: TextRenderer usa GDI e IGNORA la traslacion del Graphics,
                    txtB = new SKPaint { Color = Color.White.Sk() };   // asi que sobre la textura de UI (trasladada) el texto caia en 0,0   // EN LINUX: new SolidBrush(Color.White)
                    txtFmt = new FormatoTexto();   // EN LINUX: new StringFormat() (Nativo/TextoGdiPlus.cs)
                    txtFmt.Banderas = BanderasTexto.SinPartir;   // EN LINUX: FormatFlags = NoWrap: reemplaza todas las banderas
                    txtFmt.Corte = CorteTexto.PuntosPorLetra;   // EN LINUX: Trimming = EllipsisCharacter
                    txtFmt.Horizontal = Alinea.Cerca;   // EN LINUX: Alignment = Near
                    txtFmt.Vertical = Alinea.Centro;   // EN LINUX: LineAlignment = Center
                }
                if (bgB == null) bgB = new SKPaint { Color = BackColor.Sk() }; else bgB.Color = BackColor.Sk();   // EN LINUX: new SolidBrush(BackColor) y bgB.Color = BackColor
                if (colaB == null)
                {
                    colaB = new SKPaint { Color = Color.Black.Sk() };   // EN LINUX: new SolidBrush(Color.Black)
                    cenFmt = CreaSfDibuja(Alinea.Centro);   // EN LINUX: CreaSfDibuja(StringAlignment.Center) (Form1.Ajustes.cs, ya traducida): su FormatoTexto, directo, con Alinea (los mismos numeros)
                }
                float cuerpo = Font.Puntos;   // EN LINUX: Font.SizeInPoints -> Letra.Puntos (Nativo/Letras.cs)
                if (fNum == null || Math.Abs(fontFuente - cuerpo) > 0.01f)
                {
                    if (fNum != null) fNum.Dispose();
                    if (fCola != null) fCola.Dispose();
                    fNum = Rocola.Nativo.Letra.EnPuntos(Font.Familia, cuerpo * 0.78f, true);   // EN LINUX: new Font(familia, pt, Bold): la familia de la Letra de la vista (Nativo/Letras.cs), en puntos y en negrita (Nativo/Letras.cs)
                    fCola = Rocola.Nativo.Letra.EnPuntos(Font.Familia, cuerpo * 0.72f, true);   // EN LINUX: new Font(familia, pt, Bold); la familia de la Letra de la vista (Nativo/Letras.cs)
                    fontFuente = cuerpo;
                }
                Pixel.Rellena(g, new RectangleF(0, 0, w, h), bgB, suave, medio, copia);   // EN LINUX: g.FillRectangle(bgB, 0, 0, w, h) (Nativo/Pixel.cs), con el suavizado con que llega el lienzo
                suave = true;   // EN LINUX: g.SmoothingMode = AntiAlias: queda puesto para quien llama (ref)
                float rad = Math.Min(11f, RowH * 0.34f);        // el circulito del numero
#if ROCOLA_GPU
                if ((Vivo & VivoGrande) != 0) rad = RadioGrande(RowH);   // lista grande (DiscoVivoGpu.cs): crece con la fila
#endif
                float xTexto = 16 + rad * 2 + 10;
                // ALTO de las marcas. Sale del circulito del numero, pero ese va TOPADO (rad no pasa de 11)
                // para que en una fila alta no quede un circulo gigante... y la letra si crece con la fila. En
                // una pantalla grande eso dejaba el texto MAS ALTO que su propia pastilla, asomando por arriba
                // y por abajo. Asi que la pastilla crece tambien si hace falta para envolver a su letra.
                int hCola = Math.Max((int)(rad * 1.64f), fCola.AltoEntero + 4);   // EN LINUX: Font.Height: el alto del renglon redondeado hacia arriba
                EnsureHorno((int)(rad * 2), hCola);
#if ROCOLA_GPU
                if ((Vivo & VivoGrande) != 0) PlanPaginaGpu(g, ajuste, rpp, n, w, xTexto, hCola);   // el genero: en toda la pagina o en ninguna fila   // EN LINUX: PlanPaginaGpu (DiscoVivoGpu.cs, ya traducido): directo, con el lienzo y su modo de letra
#endif
                for (int row = 0; row < rpp; row++)
                {
                    int idx = arranque + row;
                    if (idx >= n || (row > 0 && rocolaOsSoloFila)) break;   // ROCOLA OS g2587: (XP) if (idx >= n) break; — para la fila elegida suelta, solo su renglon (RocolaOs/RocolaOs.ListaUnaVez.cs)
                    Rectangle r = new Rectangle(0, row * RowH, w, RowH);
                    RocolaOsDpTinte(g, idx, r); if (idx == Sel)   // ROCOLA OS g2383: (XP) if (idx == Sel) — (la 59, disco_pedidas) el tinte del metal en los renglones con medalla
                    {
                        Rectangle hl = new Rectangle(r.X + 4, r.Y + 3, r.Width - 8, r.Height - 6);
#if ROCOLA_GPU
                        int recorte = -1; if (pintandoGpu) { recorte = g.Save(); RecortaAlCristal(g); }   // solo la tarjeta: el procesador no cambia   // EN LINUX: GraphicsState recorte = null y g.Save(): la cuenta del lienzo (-1: no se guardo)
#endif
                        hlB.Color = RocolaOsVidrio59.Fila(Color.FromArgb(150, Lighten(Accent, 0.15))).Sk();   // EN LINUX: el color del pincel (SolidBrush.Color), en el de Skia   // ROCOLA OS g2142: (XP) hlB.Color = Color.FromArgb(150, Lighten(Accent, 0.15)).Sk();   // EN LINUX: el color del pincel (SolidBrush.Color), en el de Skia — (la 59, vidrio_nuevo) de vidrio: la fila elegida es una lente clara
                        hlP.Color = RocolaOsVidrio59.FilaOrilla(Color.FromArgb(180, Lighten(Accent, 0.45))).Sk();   // EN LINUX: el color de la pluma (Pen.Color)   // ROCOLA OS g2143: (XP) hlP.Color = Color.FromArgb(180, Lighten(Accent, 0.45)).Sk();   // EN LINUX: el color de la pluma (Pen.Color) — (la 59, vidrio_nuevo) de vidrio: su orilla
                        using (SKPath gp = ContornoRedondo(hl, 9)) { Pixel.Rellena(g, gp, hlB, suave, medio, copia); Pixel.Traza(g, gp, hlP, suave, medio, copia); }   // EN LINUX: GraphicsPath y RoundedPath (Form1.Fondo.cs) -> el SKPath de ContornoRedondo (Form1.Fondo.cs, ya traducida: el mismo trazo, par-impar y cerrado), directo, y se suelta como en XP; g.FillPath y g.DrawPath (Nativo/Pixel.cs)
#if ROCOLA_GPU
                        if (recorte != -1) g.RestoreToCount(recorte);   // EN LINUX: if (recorte != null) g.Restore(recorte)
#endif
                    }
                    // EL NUMERO DE PISTA en un circulito, y en VERDE si esa cancion ya esta pedida. Antes no
                    // habia forma de saber que ya la habias puesto: la volvias a pedir y gastabas otro credito.
                    // (y en AMBAR si es la que esta sonando en este momento)
                    int pos = (GetQueuePos != null) ? GetQueuePos(idx) : 0;
                    bool suena = (GetSonando != null) && GetSonando(idx);
                    bool enCola = pos > 0;
                    int marca = suena ? 2 : (enCola ? 1 : 0);   // el circulito manda lo mas urgente: que SUENA
                    float cy = r.Y + RowH * 0.5f;
                    { SKBitmap im = (marca == 2) ? bmpCircSon : (marca == 1) ? bmpCircCola : RocolaOsDoradoCirculo(bmpCirc); if (im != null && !dpLetreros) Imagenes.Pinta(g, im, new SKRect(0, 0, im.Width, im.Height), new SKRect(16, (int)(cy - rad), 16 + im.Width, (int)(cy - rad) + im.Height), filtro, medio, copia); }   // EN LINUX: g.DrawImageUnscaled(imagen, x, y): entera y en su tamano en ese punto, con el filtro, el medio pixel y la copia del lienzo (Nativo/Imagenes.cs); una nula no se pinta, como en GDI+   // ROCOLA OS g679: (XP) { SKBitmap im = (marca == 2) ? bmpCircSon : (marca == 1) ? bmpCircCola : bmpCirc; if (im != null) Imagenes.Pinta(g, im, new SKRect(0, 0, im.Width, im.Height), new SKRect(16, (int)(cy - rad), 16 + im.Width, (int)(cy - rad) + im.Height), filtro, medio, copia); }   // EN LINUX: g.DrawImageUnscaled(imagen, x, y): entera y en su tamano en ese punto, con el filtro, el medio pixel y la copia del lienzo (Nativo/Imagenes.cs); una nula no se pinta, como en GDI+ — el circulo del numero de cada fila del disco dorado, de oro (RocolaOs/RocolaOs.DiscoDoradoCubierta.cs; los demas discos, el de XP)
                    if (!dpLetreros && !(suena && RocolaOsD59Barras(g, idx, rad, cy, (Vivo & VivoEq) == 0))) PintaNumero(g, copia, filtro, medio, idx + 1, 16 + rad, cy, marca);   // EN LINUX: el lienzo y su estado   // ROCOLA OS g1934: (XP) PintaNumero(g, copia, filtro, medio, idx + 1, 16 + rad, cy, marca);   // EN LINUX: el lienzo y su estado — (la 59, disco_59) la que suena lleva las barritas en su circulo
                    // DURACION a la derecha (m:ss). Se dibuja primero para saber cuanto ancho quitarle al
                    // titulo: asi un nombre largo se corta con "..." ANTES de encimarse con la duracion.
                    RocolaOsDpCirculo(g, filtro, medio, copia, idx, rad, cy, enCola); string dur = (GetRight != null) ? GetRight(idx) : "";   // ROCOLA OS g2384: (XP) string dur = (GetRight != null) ? GetRight(idx) : ""; — (la 59, disco_pedidas) la medalla o el circulo azul
                    int durW = 0;
                    if (!string.IsNullOrEmpty(dur))
                    {
                        if (durB == null)
                        {
                            durB = new SKPaint { Color = Color.White.Sk() };   // EN LINUX: new SolidBrush(Color.White)
                            durFmt = new FormatoTexto();   // EN LINUX: new StringFormat()
                            durFmt.Banderas = BanderasTexto.SinPartir;   // EN LINUX: FormatFlags = NoWrap: reemplaza todas las banderas
                            durFmt.Horizontal = Alinea.Lejos;   // EN LINUX: Alignment = Far
                            durFmt.Vertical = Alinea.Centro;   // EN LINUX: LineAlignment = Center
                        }
                        durW = 58;
#if ROCOLA_GPU
                        if ((Vivo & VivoGrande) != 0) durW = AnchoDuracion(g, ajuste);   // con la letra grande no caben 58 px   // EN LINUX: AnchoDuracion (DiscoVivoGpu.cs, ya traducido): directo, con el lienzo y su modo de letra
#endif
                        durB.Color = ((idx == Sel) ? Color.FromArgb(235, 245, 255) : RocolaOsVidrio59.Gris(Color.FromArgb(175, 190, 215))).Sk();   // EN LINUX: el color del pincel (SolidBrush.Color), en el de Skia   // ROCOLA OS g2144: (XP) durB.Color = ((idx == Sel) ? Color.FromArgb(235, 245, 255) : Color.FromArgb(175, 190, 215)).Sk();   // EN LINUX: el color del pincel (SolidBrush.Color), en el de Skia — (la 59, vidrio_nuevo) de vidrio: el gris, mas claro para que se lea
                        TextoGdiPlus.Escribe(g, dur, RocolaOsD59LetraDur(), ajuste, durB, new Rectangle(r.Right - durW - 14, r.Y, durW, r.Height), durFmt, copia, medio);   // EN LINUX: g.DrawString (Nativo/TextoGdiPlus.cs) con el modo de letra, la copia y el medio pixel del lienzo; la letra es la de la vista: su Letra, directo   // ROCOLA OS g1932: (XP) TextoGdiPlus.Escribe(g, dur, Font, ajuste, durB, new Rectangle(r.Right - durW - 14, r.Y, durW, r.Height), durFmt, copia, medio);   // EN LINUX: g.DrawString (Nativo/TextoGdiPlus.cs) con el modo de letra, la copia y el medio pixel del lienzo; la letra es la de la vista: su Letra, directo — (la 59, disco_59) la duracion mas chica
                    }
                    // EL GENERO, en una pastillita, justo al lado de la duracion. Es el mismo genero y el
                    // mismo color que ya salen en los resultados del buscador: la rocola habla siempre igual.
                    int quitaGen = 0;
                    string gen = (GetGenero != null && !RocolaOsVista59.Disco) ? GetGenero(idx) : null;   // ROCOLA OS g1936: (XP) string gen = (GetGenero != null) ? GetGenero(idx) : null; — (la 59, disco_59) el genero va en el titulo del disco, no en cada renglon
#if ROCOLA_GPU
                    // Con la tarjeta grafica (DiscoVivoGpu.cs) manda el titulo: una pedida dice sus minutos si caben, y
                    // con la lista grande el genero sale solo si el titulo cabe entero a su lado.
                    string tColaGpu = null;
                    if ((Vivo & (VivoGrande | VivoMinutos)) != 0) tColaGpu = PlanFilaGpu(g, ajuste, idx, pos, enCola, suena, r, durW, xTexto, hCola, ref gen);   // EN LINUX: PlanFilaGpu (DiscoVivoGpu.cs, ya traducido): directo, con el lienzo y su modo de letra
#endif
                    if (!string.IsNullOrEmpty(gen))
                    {
                        SKBitmap pg = HorneaGenero(gen);   // EN LINUX: SKBitmap
                        // Solo si sobra sitio: en una pantalla estrecha manda el nombre de la cancion.
                        if (pg != null && pg.Width + 18 <= (r.Width - (int)xTexto) / 2)
                        {
                            // Los 18 son los huecos de los dos lados: asi la pastilla nunca llega a rozar ni la
                            // duracion (a su derecha) ni la marca de "ya pedida" ni el nombre (a su izquierda).
                            quitaGen = pg.Width + 18;
                            { int gx = r.Right - 20 - durW - pg.Width, gy = (int)(cy - pg.Height * 0.5f); Imagenes.Pinta(g, pg, new SKRect(0, 0, pg.Width, pg.Height), new SKRect(gx, gy, gx + pg.Width, gy + pg.Height), filtro, medio, copia); }   // EN LINUX: g.DrawImageUnscaled(pg, x, y): entera y en su tamano en ese punto (Nativo/Imagenes.cs)
                        }
                    }
                    // LAS DOS MARCAS CONVIVEN. Una cancion puede estar sonando Y estar pedida otra vez, y el
                    // cliente necesita saber las dos cosas: que la esta oyendo, y que ya la va a volver a oir.
                    // Antes la de la cola tapaba a la de sonando y parecia que no estaba sonando.
                    // Cada pastilla se mide POR SU TEXTO: con un ancho fijo, "SONANDO" no cabia y salia
                    // "SONAND". El triangulito de play delante deja claro cual es incluso sin leer la palabra.
                    int quitaCola = 0;
                    float xMarca = r.Right - 14 - durW - quitaGen;
                    if (enCola)
                    {
                        string t = "EN COLA " + pos;
#if ROCOLA_GPU
                        if (tColaGpu != null) t = tColaGpu;   // "EN COLA 3 · en ~9 min"
#endif
                        int wp = AnchoTexto(ajuste, t, fCola) + (dpLetreros ? hCola * 2 / 3 : hCola);   // ROCOLA OS g2386: (XP) int wp = AnchoTexto(ajuste, t, fCola) + hCola;   // EN LINUX: AnchoTexto(g, t, f) (Form1.Ajustes.cs, ya traducida), directo: del Graphics solo mira su modo de letra, el del que llama; la Letra en vez de la Font — (la 59, disco_pedidas) «EN COLA» un poco mas angosta: le quita menos sitio al nombre
                        xMarca -= wp;
                        RectangleF cr = new RectangleF(xMarca, cy - hCola * 0.5f, wp, hCola);
                        { SKBitmap im = Pastilla(false, wp, hCola); if (im != null) Imagenes.Pinta(g, im, new SKRect(0, 0, im.Width, im.Height), new SKRect((int)cr.X, (int)cr.Y, (int)cr.X + im.Width, (int)cr.Y + im.Height), filtro, medio, copia); }   // EN LINUX: g.DrawImageUnscaled(imagen, x, y): entera y en su tamano en ese punto, con el filtro, el medio pixel y la copia del lienzo (Nativo/Imagenes.cs); una nula no se pinta, como en GDI+
                        colaB.Color = ColaVerde.Sk();   // EN LINUX: el color del pincel (SolidBrush.Color), en el de Skia
                        TextoGdiPlus.Escribe(g, t, fCola, ajuste, colaB, cr, cenFmt, copia, medio);   // EN LINUX: g.DrawString
                        xMarca -= 8; quitaCola += wp + 8;
                    }
#if ROCOLA_GPU
                    // Con el ecualizador (DiscoVivoGpu.cs) la pastilla de SONANDO lleva el hueco de las barritas en vez
                    // del triangulito, y ya no hace falta la de siempre.
                    if (suena && RocolaOsVista59.Disco && !dpLetreros) suena = false; if (suena && dpLetreros && enCola) { quitaCola += RocolaOsDpSonandoCorta(g, filtro, copia, medio, idx, ref xMarca, cy, hCola); suena = false; } if (suena && (Vivo & VivoEq) != 0) { quitaCola += PastillaSonandoEq(g, ajuste, filtro, copia, medio, idx, ref xMarca, cy, hCola); suena = false; }   // EN LINUX: PastillaSonandoEq (DiscoVivoGpu.cs, ya traducido): directo, con el lienzo y su estado   // ROCOLA OS g1935: (XP) if (suena && (Vivo & VivoEq) != 0) { quitaCola += PastillaSonandoEq(g, ajuste, filtro, copia, medio, idx, ref xMarca, cy, hCola); suena = false; }   // EN LINUX: PastillaSonandoEq (DiscoVivoGpu.cs, ya traducido): directo, con el lienzo y su estado — (la 59, disco_59) sin la pastilla SONANDO: ya estan en el circulo
#endif
                    if (suena)
                    {
                        // U+25BA y no U+25B6: son dos triangulitos casi identicos, pero el otro no esta en el
                        // juego de simbolos que trae Windows XP y alli saldria un rectangulo vacio.
                        const string t = "\u25BA SONANDO";
                        int wp = AnchoTexto(ajuste, t, fCola) + hCola;   // EN LINUX: AnchoTexto, directo, con el modo de letra del que llama
                        xMarca -= wp;
                        RectangleF cr = new RectangleF(xMarca, cy - hCola * 0.5f, wp, hCola);
                        { SKBitmap im = Pastilla(true, wp, hCola); if (im != null) Imagenes.Pinta(g, im, new SKRect(0, 0, im.Width, im.Height), new SKRect((int)cr.X, (int)cr.Y, (int)cr.X + im.Width, (int)cr.Y + im.Height), filtro, medio, copia); }   // EN LINUX: g.DrawImageUnscaled(imagen, x, y): entera y en su tamano en ese punto, con el filtro, el medio pixel y la copia del lienzo (Nativo/Imagenes.cs); una nula no se pinta, como en GDI+
                        colaB.Color = SonAmbar.Sk();   // EN LINUX: el color del pincel (SolidBrush.Color), en el de Skia
                        TextoGdiPlus.Escribe(g, t, fCola, ajuste, colaB, cr, cenFmt, copia, medio);   // EN LINUX: g.DrawString
                        quitaCola += wp + 8;
                    }
                    quitaCola += RocolaOsSemanaMarca(g, ajuste, filtro, copia, medio, idx, ref xMarca, cy, hCola, r.X + (int)xTexto); if (quitaCola > 0) quitaCola += 4;   // ROCOLA OS g1511: (XP) if (quitaCola > 0) quitaCola += 4;   // un pelo de aire antes del nombre — (FV4, F22) la pastilla «N× ESTA SEMANA» a la izquierda de las de la cola y SONANDO (RocolaOs.PedidasVista.cs); con la clave apagada, 0 y nada se dibuja
                    // El nombre acaba SEIS PIXELES antes de lo primero que haya a su derecha. Antes se restaba
                    // un margen distinto del que usa la marca de "ya pedida", y un nombre largo llegaba a
                    // tocarla; ahora se calcula desde el mismo borde para los dos y siempre queda separacion.
                    int derContenido = r.Right - 14 - durW - quitaGen - quitaCola;
                    Rectangle tr = new Rectangle(r.X + (int)xTexto, r.Y, Math.Max(10, derContenido - 6 - r.X - (int)xTexto), r.Height);
                    string text = (GetText != null) ? GetText(idx) : ""; RocolaOsD59bFila(g, ajuste, copia, medio, idx, text, ref tr);   // ROCOLA OS g2536: (XP) string text = (GetText != null) ? GetText(idx) : ""; — (la 59, dudas_59) quien canta en el renglon del disco de varios
#if ROCOLA_GPU
                    PintaTextoMovil(g, ajuste, copia, medio, text, RocolaOsD59Letra(ajuste, text, tr.Width), txtB, tr, txtFmt);   // EN LINUX: PintaTextoMovil (TextoMovilGpu.cs, ya traducido): directo, con el lienzo y su estado; la letra es la de la vista: su Letra, directo   // ROCOLA OS g1931: (XP) PintaTextoMovil(g, ajuste, copia, medio, text, Font, txtB, tr, txtFmt);   // EN LINUX: PintaTextoMovil (TextoMovilGpu.cs, ya traducido): directo, con el lienzo y su estado; la letra es la de la vista: su Letra, directo — (la 59, disco_59) el nombre entero: letra mas chica antes de deslizarse
#else
                    TextoGdiPlus.Escribe(g, text, Font, ajuste, txtB, tr, txtFmt, copia, medio);   // EN LINUX: g.DrawString; la Letra de la vista, directo
#endif   // GDI+: respeta la traslacion del Graphics (en el control es identidad; en la textura de UI lleva la lista a su sitio)
                }
            }

            private int RowIndexAt(int y) { int row = y / Math.Max(1, RowH); return PageStart + row; }

            public void Raton(AvisoRaton que, Raton e)   // EN LINUX: protected override void OnMouseClick(MouseEventArgs e) y OnMouseDoubleClick: el raton de la vista (IVista.Raton), que la pantalla le da como WinForms al control (con StandardClick y StandardDoubleClick: el segundo clic da DobleClic y no Clic)
            { if (que == AvisoRaton.Clic) {   // EN LINUX: OnMouseClick
                int idx = RowIndexAt(e.Y);
                if (GetCount != null && idx >= 0 && idx < GetCount() && OnPick != null) OnPick(idx);
                }   // EN LINUX: base.OnMouseClick(e): el aviso MouseClick lo da la pantalla despues de Raton (PantallaRocola.AvisaOyentes)
            if (que == AvisoRaton.DobleClic) {   // EN LINUX: OnMouseDoubleClick
            // EN LINUX: protected override void OnMouseDoubleClick(MouseEventArgs e): en Raton, con DobleClic (arriba)
            {
                int idx = RowIndexAt(e.Y);
                if (GetCount != null && idx >= 0 && idx < GetCount() && OnActivate != null) OnActivate(idx);
                } }   // EN LINUX: base.OnMouseDoubleClick(e): el aviso MouseDoubleClick (nadie lo escucha) lo daria la pantalla despues de Raton
            }
        }

        // ==========  ETIQUETAS (ID3)  ==========
        private class Track
        {
            public string Path;
            public string Artist;
            public string Title;
            public string Album;
            public string Genre;

            // En la lista del disco se muestra EXACTAMENTE el nombre del archivo (sin extension), tal
            // cual esta en la carpeta: cero adivinanzas. Title/Artist se siguen usando por dentro para
            // "Sonando:", el color por genero y el buscador.
            public override string ToString()
            {
                try { return RocolaOsSpotifyCatalogoNombre(Path) ?? System.IO.Path.GetFileNameWithoutExtension(Path); }   // ROCOLA OS g48: (XP) try { return System.IO.Path.GetFileNameWithoutExtension(Path); } — una cancion de Spotify se ve en la lista del disco con su numero y su titulo, como el archivo de una de XP (RocolaOs/RocolaOs.SpotifyCatalogo.cs; de XP, null)
                catch { return Title; }
            }

            private static readonly string[] Id3v1Genres = {
                "Blues","Classic Rock","Country","Dance","Disco","Funk","Grunge","Hip-Hop","Jazz","Metal",
                "New Age","Oldies","Other","Pop","R&B","Rap","Reggae","Rock","Techno","Industrial",
                "Alternative","Ska","Death Metal","Pranks","Soundtrack","Euro-Techno","Ambient","Trip-Hop","Vocal","Jazz+Funk",
                "Fusion","Trance","Classical","Instrumental","Acid","House","Game","Sound Clip","Gospel","Noise",
                "AlternRock","Bass","Soul","Punk","Space","Meditative","Instrumental Pop","Instrumental Rock","Ethnic","Gothic",
                "Darkwave","Techno-Industrial","Electronic","Pop-Folk","Eurodance","Dream","Southern Rock","Comedy","Cult","Gangsta",
                "Top 40","Christian Rap","Pop/Funk","Jungle","Native American","Cabaret","New Wave","Psychadelic","Rave","Showtunes",
                "Trailer","Lo-Fi","Tribal","Acid Punk","Acid Jazz","Polka","Retro","Musical","Rock & Roll","Hard Rock"
            };

            private static string NormalizeGenre(string raw)
            {
                if (string.IsNullOrEmpty(raw)) return "";
                raw = raw.Trim();
                if (raw.Length > 0 && raw[0] == '(')
                {
                    int close = raw.IndexOf(')');
                    if (close > 1)
                    {
                        string num = raw.Substring(1, close - 1);
                        int n;
                        if (int.TryParse(num, out n) && n >= 0 && n < Id3v1Genres.Length)
                        {
                            string rest = raw.Substring(close + 1).Trim();
                            if (rest.Length > 0) return rest;
                            return Id3v1Genres[n];
                        }
                    }
                }
                int num2;
                if (int.TryParse(raw, out num2) && num2 >= 0 && num2 < Id3v1Genres.Length) return Id3v1Genres[num2];
                return raw;
            }

            // RAPIDO: no abre el archivo. Titulo/artista salen del nombre y la carpeta.
            // (Con +100k canciones, abrir cada MP3 para leer ID3 era lo que tardaba.)
            public static Track FromFile(string path)
            {
                Track t = new Track();
                t.Path = Pool(path); t.Artist = ""; t.Title = ""; t.Album = ""; t.Genre = "";
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                string fa, ft;
                bool split = SplitArtist(name, out fa, out ft);
                if (split && AllDigits(fa))
                {
                    // "01 - X - Y": quitar el numero de pista y reanalizar -> artista X, titulo Y.
                    string fa2, ft2;
                    if (SplitArtist(ft, out fa2, out ft2) && !AllDigits(fa2)) { if (RocolaOsSoloInvitado(ft2)) t.Title = fa + " - " + fa2 + " " + ft2; else { t.Artist = fa2; t.Title = ft2; } }   // ROCOLA OS g2803: (XP) if (SplitArtist(ft, out fa2, out ft2) && !AllDigits(fa2)) { t.Artist = fa2; t.Title = ft2; } — lo de la derecha es solo «(Feat. X)»: no es el titulo (RocolaOs/RocolaOs.NombreInvitado.cs)
                    else t.Title = name;   // "01 - Titulo": igual que siempre
                }
                else if (split) { if (RocolaOsSoloInvitado(ft)) t.Title = fa + " " + ft; else { t.Artist = fa; t.Title = ft; } }   // ROCOLA OS g2804: (XP) else if (split) { t.Artist = fa; t.Title = ft; } — igual, sin numero de pista
                else { t.Title = name; }
                if (string.IsNullOrEmpty(t.Artist))
                {
                    // El artista que sale de la CARPETA es el mismo para todas las canciones de ella (y llegan seguidas): se saca una vez por
                    // carpeta y las demas comparten la misma cadena, en vez de armar cada vez GetDirectoryName, LeafName y los pedazos de
                    // SplitArtist (varios objetos por cancion, y uno retenido por cada una). Solo si el comienzo de la ruta, hasta el ultimo
                    // separador, es letra por letra el de la carpeta recordada: GetDirectoryName depende de ese comienzo y de nada mas.
                    int corte = path.LastIndexOfAny(SepChars);
                    ArtistaDeCarpeta ultima = ultimaCarpeta;
                    if (corte > 0 && ultima != null && ultima.Corte == corte && string.CompareOrdinal(path, 0, ultima.Prefijo, 0, corte) == 0)
                        t.Artist = ultima.Artista;
                    else
                    {
                        string d = System.IO.Path.GetDirectoryName(path);
                        string leaf = (d != null) ? LeafName(d) : "Desconocido";
                        string da, dn;
                        if (SplitArtist(leaf, out da, out dn)) t.Artist = da; else t.Artist = leaf;
                        if (corte > 0) ultimaCarpeta = new ArtistaDeCarpeta(path.Substring(0, corte), t.Artist);
                    }
                }
                return t;
            }
            private sealed class ArtistaDeCarpeta
            {
                internal readonly string Prefijo, Artista; internal readonly int Corte;
                internal ArtistaDeCarpeta(string prefijo, string artista) { Prefijo = prefijo; Artista = artista; Corte = prefijo.Length; }
            }
            private static volatile ArtistaDeCarpeta ultimaCarpeta;   // una sola referencia: leer y cambiar es atomico entre hilos

            // EL GENERO A SOLAS, LEYENDO LO MENOS POSIBLE.
            //
            // La etiqueta de texto de un MP3 puede llevar la CARATULA dentro y medir megas. Leerla entera para
            // sacar UNA palabra es tirar el disco a la basura, y el paseo de fondo hacia eso con TODAS las
            // canciones de la biblioteca: con veinte mil archivos son gigas de lectura inutil.
            //
            // La etiqueta va por MARCOS, y cada marco dice de antemano cuanto mide. Aqui se leen solo las diez
            // letras de cabecera de cada marco y se SALTAN los que no interesan -la caratula, sobre todo- sin
            // llegar a leerlos. De un archivo con caratula de 300 KB se leen unos cientos de bytes. Si la
            // etiqueta larga no trae genero, se prueba la corta del final (128 bytes); y si tampoco, se queda
            // sin genero, que es decoracion, en vez de leerse el archivo entero.
            private static int SyncSafe4(byte[] b, int p)
            {
                if (b == null || p < 0 || p + 4 > b.Length) return -1;
                if ((b[p] | b[p + 1] | b[p + 2] | b[p + 3]) >= 128) return -1;
                return (b[p] << 21) | (b[p + 1] << 14) | (b[p + 2] << 7) | b[p + 3];
            }
            private static int BigEndian4(byte[] b, int p)
            {
                if (b == null || p < 0 || p + 4 > b.Length) return -1;
                uint v = ((uint)b[p] << 24) | ((uint)b[p + 1] << 16) | ((uint)b[p + 2] << 8) | b[p + 3];
                return v > int.MaxValue ? -1 : (int)v;
            }
            private static byte[] DeUnsync(byte[] b, int start, int size)
            {
                if (b == null || start < 0 || size < 0 || start + size > b.Length) return new byte[0];
                byte[] d = new byte[size]; int n = 0, end = start + size;
                for (int i = start; i < end; i++)
                {
                    byte v = b[i]; d[n++] = v;
                    if (v == 0xff && i + 1 < end && b[i + 1] == 0x00) i++;
                }
                if (n == d.Length) return d;
                byte[] exact = new byte[n]; Array.Copy(d, 0, exact, 0, n); return exact;
            }


            public static string SoloGenero(string path)
            {
                Track t = new Track();
                t.Path = path; t.Artist = ""; t.Title = ""; t.Album = ""; t.Genre = "";
                try
                {
                    if (System.IO.Path.GetExtension(path).ToLowerInvariant() != ".mp3") return "";
                    using (Stream fs = RocolaOsLectorCorto.Abre(path))   // ROCOLA OS g3050: (XP) using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 4096)) — (la 67) el genero de toda la biblioteca sin pedir 4 KB por archivo: el colchon es uno por hilo (RocolaOs/RocolaOs.LectorCorto.cs)
                        ReadGenreStream(fs, t);
                }
                catch { }
                return t.Genre ?? "";
            }

            private static void ReadGenreStream(Stream fs, Track t)
            {
                // Si v2 esta truncada/corrupta, intentar v1 sin abrir otro archivo.
                try
                {
                    fs.Position = 0;
                    byte[] cab = new byte[10];
                    if (ReadFully(fs, cab, 0, 10) == 10 && cab[0] == (byte)'I' && cab[1] == (byte)'D' && cab[2] == (byte)'3'
                        && cab[3] >= 3 && cab[3] <= 4)   // 2.2 y versiones futuras tienen otra forma
                    {
                        int major = cab[3];
                        // En 2.3 la des-sincronizacion cubre el cuerpo entero y cambia sus posiciones.
                        // Es un caso raro: se usa el lector completo, que la revierte antes de separar marcos.
                        if (major <= 3 && (cab[5] & 0x80) != 0)
                        {
                            ReadId3Stream(fs, t);
                            return;
                        }
                        long size = SyncSafe4(cab, 6);
                        long fin = 10 + size;
                        if (size <= 0 || fin > fs.Length) throw new InvalidDataException("ID3 truncado");
                        if ((cab[5] & 0x40) != 0)
                        {
                            byte[] eh = new byte[4]; if (ReadFully(fs, eh, 0, 4) != 4) throw new EndOfStreamException();
                            int es = (major >= 4) ? SyncSafe4(eh, 0) : BigEndian4(eh, 0);
                            long resta = (major >= 4) ? es - 4L : es;
                            if (es < (major >= 4 ? 6 : 0) || resta < 0 || fs.Position + resta > fin) throw new InvalidDataException("ID3 extendido invalido");
                            fs.Position += resta;
                        }
                        byte[] fh = new byte[10];
                        while (fs.Position + 10 <= fin)
                        {
                            if (ReadFully(fs, fh, 0, 10) != 10) break;
                            if (fh[0] == 0) break;   // relleno: se acabaron los marcos
                            int fsz;
                            if (major >= 4) fsz = SyncSafe4(fh, 4);
                            else fsz = BigEndian4(fh, 4);
                            if (fsz <= 0 || fs.Position + fsz > fin) break;
                            bool esGenero = (fh[0] == (byte)'T' && fh[1] == (byte)'C' && fh[2] == (byte)'O' && fh[3] == (byte)'N');
                            if (esGenero && fsz <= 4096)
                            {
                                // Se le pasa el marco entero (cabecera incluida) al mismo lector de siempre,
                                // asi el genero se interpreta exactamente igual que cuando se lee todo.
                                byte[] uno = new byte[10 + fsz];
                                Array.Copy(fh, 0, uno, 0, 10);
                                int leidos = 0, r;
                                while (leidos < fsz && (r = fs.Read(uno, 10 + leidos, fsz - leidos)) > 0) leidos += r;
                                ParseId3v2(uno, 10 + leidos, major, cab[5] & 0x80, t);
                                if (!string.IsNullOrEmpty(t.Genre)) break;
                            }
                            else fs.Position += fsz;   // la caratula y lo demas: ni se tocan
                        }
                    }
                }
                catch { }
                if (string.IsNullOrEmpty(t.Genre)) { try { ReadId3v1Stream(fs, t); } catch { } }
            }

            // Lee el ID3 bajo demanda (una sola vez), sobre todo para el GENERO (color de fondo).
            private bool tagsLoaded = false;
            public bool TagsLoaded { get { return tagsLoaded; } }
            public void EnsureTags() { if (tagsLoaded) return; string antes = Title; EnsureTagsYa(); if (!ReferenceEquals(antes, Title)) RocolaOsB2TituloNuevo(Path); } private void EnsureTagsYa()   // ROCOLA OS g4002: (XP) public void EnsureTags() — (la 68) el titulo que cambia se apunta para el orden del buscador (RocolaOs.Buscador2Puestos.cs)
            {
                if (tagsLoaded) return;
                tagsLoaded = true;
                if (TomaEtiquetaLeida()) return;   // ya leida por adelantado, y sigue valiendo (ver abajo)
                try { if (System.IO.Path.GetExtension(Path).ToLowerInvariant() == ".mp3") ReadId3(Path, this); }
                catch { }
            }

            // LA ETIQUETA DE LA SIGUIENTE, LEIDA POR ADELANTADO (29/09). Leerla al empezar la cancion era abrir el MP3 y
            // leer su cabecera en el hilo de la pantalla, justo al cambiar de cancion: con un disco mecanico ocupado, o con
            // el antivirus mirando cada archivo que se abre, un tiron. Ahora la lectura por adelantado de la siguiente
            // (PrecalientaSiguiente) la lee en su hilo, de los MISMOS bytes que acaba de leer, sobre una COPIA de la cancion
            // hecha en la pantalla (CopiaEtiqueta), y la deja aqui. Al empezar, EnsureTags la pasa a la cancion si:
            //   - es para esta cancion (el mismo objeto) y la cancion sigue como cuando se copio, y
            //   - el archivo no cambio desde que se leyo: tamano y fechas (AudioFileSignature), sin abrirlo ni leerlo.
            // Si no, se lee como siempre. El resultado es el mismo campo por campo: el mismo lector sobre los mismos bytes.
            // Hay UN solo hueco (la siguiente es una): no se agranda cada cancion de la biblioteca.
            private static readonly object etiquetaCerrojo = new object();
            private static Track etiquetaDe, etiquetaAntes, etiquetaLeida;
            private static string etiquetaFirma;
            // En la pantalla: la cancion tal como esta (solo lo que la etiqueta puede cambiar).
            public Track CopiaEtiqueta()
            {
                Track c = new Track();
                c.Path = Path; c.Artist = Artist; c.Title = Title; c.Album = Album; c.Genre = Genre;
                return c;
            }
            // En el hilo de fondo: lo que EnsureTags dejaria en la cancion, leido sobre una copia de 'antes', de 'datos'
            // (el archivo entero ya en memoria) o, si no los hay, del archivo. No toca ninguna cancion de la biblioteca.
            public static Track LeeEtiquetaAparte(Track antes, byte[] datos)
            {
                Track c = antes.CopiaEtiqueta();
                try
                {
                    if (System.IO.Path.GetExtension(c.Path).ToLowerInvariant() == ".mp3")
                    {
                        if (datos != null) { using (MemoryStream ms = new MemoryStream(datos, false)) ReadId3Stream(ms, c); }
                        else ReadId3(c.Path, c);
                    }
                }
                catch { }
                return c;
            }
            // Y la deja lista para 'cancion', con la firma que tenia el archivo ANTES de leerlo.
            public static void PonEtiquetaLeida(Track cancion, Track antes, Track leida, string firma)
            {
                if (cancion == null || antes == null || leida == null || firma == null) return;
                lock (etiquetaCerrojo) { etiquetaDe = cancion; etiquetaAntes = antes; etiquetaLeida = leida; etiquetaFirma = firma; }
            }
            private bool TomaEtiquetaLeida()
            {
                Track antes, leida; string firma;
                lock (etiquetaCerrojo)
                {
                    if (!object.ReferenceEquals(etiquetaDe, this)) return false;
                    antes = etiquetaAntes; leida = etiquetaLeida; firma = etiquetaFirma;
                    etiquetaDe = null; etiquetaAntes = null; etiquetaLeida = null; etiquetaFirma = null;
                }
                if (antes == null || leida == null || firma == null) return false;
                if (!string.Equals(antes.Path, Path, StringComparison.Ordinal) || antes.Artist != Artist || antes.Title != Title
                    || antes.Album != Album || antes.Genre != Genre) return false;
                if (firma != Form1.AudioFileSignature(Path)) return false;   // el archivo cambio: se lee el de ahora
                Artist = leida.Artist; Title = leida.Title; Album = leida.Album; Genre = leida.Genre;
                return true;
            }

            private static void ReadId3(string path, Track t)
            {
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    ReadId3Stream(fs, t);
            }

            // Cabecera y etiqueta v1 usan el mismo handle; no reabrir el MP3 al cambiar cancion.
            private static void ReadId3Stream(Stream fs, Track t)
            {
                fs.Position = 0;
                byte[] header = new byte[10];
                if (ReadFully(fs, header, 0, 10) == 10 && header[0] == (byte)'I' && header[1] == (byte)'D' && header[2] == (byte)'3'
                    && header[3] >= 3 && header[3] <= 4)
                {
                    int major = header[3];
                    int size = SyncSafe4(header, 6);
                    if (size > 0 && size <= 33554432)   // tope 32MB: un encabezado CORRUPTO puede declarar hasta 256MB y ese new byte[] tumbaria la RAM de la rocola; se cae al ID3v1
                    {
                        int flags = header[5];
                        if (major <= 3 && (flags & 0x80) != 0)
                        {
                            // En 2.3 el escape global cambia posiciones: conservar el lector completo.
                            byte[] tag = new byte[size];
                            int read = ReadFully(fs, tag, 0, size);
                            tag = DeUnsync(tag, 0, read); read = tag.Length; flags &= ~0x80;
                            ParseId3v2(tag, read, major, flags, t);
                        }
                        else ReadId3Frames(fs, size, major, flags, t);
                    }
                }
                if (string.IsNullOrEmpty(t.Title) || string.IsNullOrEmpty(t.Artist) || string.IsNullOrEmpty(t.Album) || string.IsNullOrEmpty(t.Genre))
                    ReadId3v1Stream(fs, t);
            }

            // Lee solo los marcos de texto. Saltar APIC evita leer megabytes de portada al pulsar.
            // El parser existente interpreta los textos/flags; esta rutina solo recorre el archivo.
            private static void ReadId3Frames(Stream fs, int size, int major, int flags, Track t)
            {
                long end = Math.Min(fs.Length, fs.Position + size);
                if ((flags & 0x40) != 0)
                {
                    byte[] ext = new byte[4];
                    if (end - fs.Position < 4 || ReadFully(fs, ext, 0, 4) != 4) return;
                    int es = major >= 4 ? SyncSafe4(ext, 0) : BigEndian4(ext, 0);
                    long remaining = major >= 4 ? es - 4L : es;
                    if (es < (major >= 4 ? 6 : 0) || remaining < 0 || remaining > end - fs.Position) return;
                    fs.Seek(remaining, SeekOrigin.Current);
                }
                byte[] header = new byte[10];
                while (end - fs.Position >= 10)
                {
                    if (ReadFully(fs, header, 0, 10) != 10) return;
                    bool valid = true;
                    for (int i = 0; i < 4; i++)
                        if (!((header[i] >= 'A' && header[i] <= 'Z') || (header[i] >= '0' && header[i] <= '9'))) { valid = false; break; }
                    if (!valid) return;
                    int frameSize = major >= 4 ? SyncSafe4(header, 4) : BigEndian4(header, 4);
                    if (frameSize <= 0 || frameSize > end - fs.Position) return;
                    string id = Encoding.ASCII.GetString(header, 0, 4);
                    if (id == "TIT2" || id == "TPE1" || id == "TALB" || id == "TCON")
                    {
                        byte[] frame = new byte[10 + frameSize];
                        Array.Copy(header, frame, 10);
                        if (ReadFully(fs, frame, 10, frameSize) != frameSize) return;
                        ParseId3v2(frame, frame.Length, major, flags & 0x80, t);
                    }
                    else fs.Seek(frameSize, SeekOrigin.Current);
                }
            }

            private static int ReadFully(Stream stream, byte[] buffer, int offset, int count)
            {
                int done = 0, read;
                while (done < count && (read = stream.Read(buffer, offset + done, count - done)) > 0) done += read;
                return done;
            }

            private static void ParseId3v2(byte[] tag, int len, int major, int tagFlags, Track t)
            {
                int pos = 0;
                if ((tagFlags & 0x40) != 0)
                {
                    if (len < 4) return;
                    int es = (major >= 4) ? SyncSafe4(tag, 0) : BigEndian4(tag, 0);
                    int skip = (major >= 4) ? es : (es < 0 ? -1 : es + 4);
                    if (es < (major >= 4 ? 6 : 0) || skip < 4 || skip > len) return;
                    pos = skip;
                }
                while (pos + 10 <= len)
                {
                    string id = Encoding.ASCII.GetString(tag, pos, 4);
                    if (id[0] == '\0') break;
                    bool valid = true;
                    for (int i = 0; i < 4; i++) { char c = id[i]; if (!((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))) { valid = false; break; } }
                    if (!valid) break;
                    int frameSize;
                    if (major >= 4) frameSize = SyncSafe4(tag, pos + 4);
                    else frameSize = BigEndian4(tag, pos + 4);
                    int startPos = pos + 10;
                    if (frameSize <= 0 || startPos + frameSize > len) break;
                    if (id == "TIT2" || id == "TPE1" || id == "TALB" || id == "TCON")
                    {
                        int formatFlags = tag[pos + 9];
                        bool compressed = major >= 4 ? (formatFlags & 0x08) != 0 : (formatFlags & 0x80) != 0;
                        bool encrypted = major >= 4 ? (formatFlags & 0x04) != 0 : (formatFlags & 0x40) != 0;
                        byte[] body = tag; int bs = startPos, bn = frameSize;
                        if (major >= 4 && (((tagFlags & 0x80) != 0) || (formatFlags & 0x02) != 0))
                        { body = DeUnsync(tag, startPos, frameSize); bs = 0; bn = body.Length; }
                        if (major >= 4)
                        {
                            if ((formatFlags & 0x40) != 0) { bs++; bn--; }       // identidad de grupo
                            if ((formatFlags & 0x01) != 0) { bs += 4; bn -= 4; } // indicador de longitud
                        }
                        else if ((formatFlags & 0x20) != 0) { bs++; bn--; }
                        string val = (!compressed && !encrypted && bn > 0 && bs >= 0 && bs + bn <= body.Length)
                            ? DecodeText(body, bs, bn) : "";
                        if (val != null) val = val.Trim();
                        bool has = !string.IsNullOrEmpty(val);
                        // El ID3 MANDA sobre titulo/artista: el nombre de archivo es solo una adivinanza
                        // (en discos de varios artistas suele venir al reves, o sin titulo siquiera).
                        if (id == "TIT2" && has) t.Title = val;
                        else if (id == "TPE1" && has) t.Artist = val;
                        else if (id == "TALB" && has && string.IsNullOrEmpty(t.Album)) t.Album = val;
                        else if (id == "TCON" && has && string.IsNullOrEmpty(t.Genre)) t.Genre = NormalizeGenre(val);
                    }
                    pos = startPos + frameSize;
                }
            }

            private static string DecodeText(byte[] b, int start, int size)
            {
                if (size < 1) return "";
                byte enc = b[start];
                int s = start + 1, n = size - 1;
                string result;
                switch (enc)
                {
                    case 1:
                        if (n >= 2 && b[s] == 0xFF && b[s + 1] == 0xFE) result = Encoding.Unicode.GetString(b, s + 2, n - 2);
                        else if (n >= 2 && b[s] == 0xFE && b[s + 1] == 0xFF) result = Encoding.BigEndianUnicode.GetString(b, s + 2, n - 2);
                        else result = Encoding.Unicode.GetString(b, s, n);
                        break;
                    case 2: result = Encoding.BigEndianUnicode.GetString(b, s, n); break;
                    case 3: result = Encoding.UTF8.GetString(b, s, n); break;
                    default: result = Encoding.GetEncoding(28591).GetString(b, s, n); break;
                }
                int z = result.IndexOf('\0');
                if (z >= 0) result = result.Substring(0, z);
                return result.Trim();
            }

            private static void ReadId3v1Stream(Stream fs, Track t)
            {
                if (fs.Length < 128) return;
                fs.Seek(-128, SeekOrigin.End);
                byte[] b = new byte[128];
                if (ReadFully(fs, b, 0, 128) != 128) return;
                if (!(b[0] == (byte)'T' && b[1] == (byte)'A' && b[2] == (byte)'G')) return;
                Encoding latin = Encoding.GetEncoding(28591);
                char[] tc = new char[] { '\0', ' ' };
                string title = latin.GetString(b, 3, 30).Trim(tc);
                string artist = latin.GetString(b, 33, 30).Trim(tc);
                string album = latin.GetString(b, 63, 30).Trim(tc);
                if (string.IsNullOrEmpty(t.Title) && title.Length > 0) t.Title = title;
                if (string.IsNullOrEmpty(t.Artist) && artist.Length > 0) t.Artist = artist;
                if (string.IsNullOrEmpty(t.Album) && album.Length > 0) t.Album = album;
                int gi = b[127];
                if (string.IsNullOrEmpty(t.Genre) && gi >= 0 && gi < Id3v1Genres.Length) t.Genre = Id3v1Genres[gi];
            }
        }
    }
}
