// LA PANTALLA VIVA: las ideas del lienzo de bocetos que eligio el dueño (24-09-2026). Solo con tarjeta grafica.
//
// Cada idea tiene su interruptor en Ctrl+F3 -> Pantalla y se guarda en rocola_config.txt. Sin tarjeta grafica no
// hacen nada: el dibujo por procesador esta congelado y sale exactamente como antes.
//
// TANDA 1, LA PARED Y LAS LETRAS:
//  - PORTADA ENFOCADA. La portada elegida crece un 12 % hacia arriba y hacia los lados (hacia abajo no: debajo va su
//    nombre y tiene que seguir leyendose), su halo toma el color de su propia portada, las demas bajan un poco de
//    brillo y sobre su borde de abajo sale un letrero con cuantas canciones trae y cuanto dura.
//  - FICHA RAPIDA. Si el cursor se queda un segundo en un disco, al lado sale una tarjeta con sus canciones mas
//    pedidas y cuantas suyas van ya en la cola. Si nadie toca nada se va sola a los nueve segundos.
//  - PASAR DE PAGINA DESLIZANDO. La pagina vieja sale por un lado mientras la nueva entra por el otro, columna a
//    columna, y el cielo se corre un poco, mas despacio que las portadas: da profundidad. Dura lo mismo que el
//    deslizamiento de antes (Form1.Pared.cs, AlbumView.CurvaColumna).
//  - BARRA DE LETRAS CON LUPA. La letra elegida y sus vecinas se ven mas grandes, y una rayita debajo de cada una
//    dice cuanta musica tiene (Form1.Vistas.cs, LetterBar.RenderLupa).
//
// TANDA 2, DENTRO DEL DISCO, en DiscoVivoGpu.cs: la lista grande, el ecualizador en la que suena,
// los minutos de la cola y el boleto que vuela a la cola. Sus interruptores van en esta misma pestaña, en su tarjeta.
//
// TANDA 3, LO QUE SUENA Y LOS CREDITOS, en SuenaVivoGpu.cs: lo que suena en grande, la moneda que cae, la tarjeta que
// invita cuando no hay creditos y los avisos que se entienden. Van en la segunda hoja de esta pestaña.
//
// TANDA 4, EL MODO ATRACCION, en AtraccionGpu.cs: el escaparate y lo mas pedido esta noche. Van en la tercera hoja.
//
// TANDA 5, EL ESTILO GENERAL, en EstiloGpu.cs: la letra para leer de lejos y el color del genero en todo. En la tercera
// hoja, al lado del modo atraccion.
using System;
using System.Collections.Generic;
using System.Drawing; using Rocola.Nativo; using SkiaSharp;   // EN LINUX: el letrero de la portada elegida, la ficha rapida y la portada enfocada dibujan con SkiaSharp directo y las funciones nativas (Xp/Nativo), no con GDI+; las portadas son los SKBitmap de la cache de portadas

namespace Rocola
{
    public partial class Form1
    {
        // Existen en los dos perfiles porque la configuracion es la misma; sin tarjeta grafica no se usan.
        private bool portadaEnfocada = true;   // "portada_enfocada="
        private bool fichaDisco = true;        // "ficha_disco="
        private bool paginaDesliza = true;     // "pagina_desliza="
        private bool letrasLupa = true;        // "letras_lupa="

        // El letrero de la portada elegida: "12 canciones · 38 min". Los minutos solo si se sabe lo que dura CADA
        // cancion ('segundos' <= 0 = falta alguna): mejor callar que adivinar.
        internal static string TextoFoco(int canciones, int videos, double segundos)
        {
            string s;
            if (canciones <= 0 && videos > 0) s = videos + (videos == 1 ? " video" : " videos");
            else s = RocolaOsFichaTexto(canciones);   // ROCOLA OS g911: (XP) else s = canciones + (canciones == 1 ? " canción" : " canciones"); — la ficha y el letrero de un disco de Spotify sin su lista no dicen «0 canciones» (RocolaOs/RocolaOs.SpotifyFicha.cs)
            if (segundos > 0 && canciones > 0)
            {
                int min = (int)Math.Round(segundos / 60.0);
                if (min < 1) s += " · menos de 1 min";
                else if (min < 60) s += " · " + min + " min";
                else s += " · " + (min / 60) + " h " + (min % 60).ToString("00") + " min";
            }
            return s;
        }
    }

#if ROCOLA_GPU
    // La ficha rapida y el letrero de la portada elegida, tal como se los pasa Form1 al panel.
    internal struct GpuFicha { public bool Has; public SKBitmap Bmp; public int Ver; public float X, Y, Alpha; }   // EN LINUX: el mapa es un SKBitmap (la tarjeta lo sube tal cual)
    internal struct GpuFoco { public bool Has; public SKBitmap Bmp; public int Ver; }   // EN LINUX: el mapa es un SKBitmap (la tarjeta lo sube tal cual)

    public partial class Form1
    {
        // ---------------- EL DISCO ELEGIDO EN LA PARED ----------------
        // Solo cuando la pared es lo que se esta mirando: ni dentro de un disco, ni con el buscador, ni en modo
        // atraccion, ni mientras la pagina se desliza.
        private Album AlbumElegidoEnPared()
        {
            if (!gpuEnabled || albumView == null || !albumView.Visible || searchOpen || attractOn) return null;
            if (panelSongs != null && panelSongs.Visible) return null;
            if (albumView.Sliding || albumView.Page == null) return null;
            int i = albumView.Selected;
            if (i < 0 || i >= albumView.Page.Count) return null;
            return RocolaOsSpotifyCatalogoElegido(albumView.Page[i]);   // ROCOLA OS g52: (XP) return albumView.Page[i]; — un disco de Spotify aun sin sus canciones que se queda elegido en la pared las pide (para que la ficha y el letrero de XP digan cuantas trae; RocolaOs/RocolaOs.SpotifyCatalogo.cs; devuelve el mismo disco)
        }

        // Cuantas canciones, cuantos videos y cuanto dura el disco (-1 si falta la duracion de alguna). Las
        // duraciones son las ya apuntadas (SegundosDe): aqui no se abre ningun archivo.
        private void CuentaDisco(Album a, out int canciones, out int videos, out double segundos)
        {
            canciones = (a != null && a.Tracks != null) ? a.Tracks.Count : 0; RocolaOsFichaMarca(a, canciones);   // ROCOLA OS g910: (XP) canciones = (a != null && a.Tracks != null) ? a.Tracks.Count : 0; — la ficha y el letrero de un disco de Spotify sin su lista no dicen «0 canciones» (RocolaOs/RocolaOs.SpotifyFicha.cs)
            videos = (a != null && a.VideoFiles != null) ? a.VideoFiles.Count : 0;
            segundos = 0;
            if (canciones == 0) { segundos = -1; return; }
            for (int i = 0; i < canciones; i++)
            {
                float d = SegundosDe(a.Tracks[i].Path);
                if (d <= 0f) { segundos = -1; return; }
                segundos += d;
            }
        }

        // ---------------- EL LETRERO DE LA PORTADA ELEGIDA ----------------
        // Una sola imagen, horneada al cambiar de disco (no en cada cuadro) y reusada: el panel la sube solo
        // cuando cambia la version.
        private Album focoAlbum; private SKBitmap focoBmp; private int focoVer, focoLado = -1, focoDatosVer = -1;   // EN LINUX: el mapa es un SKBitmap (Nativo/Mapas.cs)
        private string focoTexto;
        private GpuFoco BuildFocoState()
        {
            GpuFoco f = new GpuFoco();
            if (!portadaEnfocada) return f;
            Album a = AlbumElegidoEnPared();
            if (a == null) return f;
            int lado = AlbumView.LadoPortada(albumView.Width, albumView.Height), cw = albumView.Width / Cols;
            int medida = lado * 4096 + cw;   // se rehace si cambia la portada o la casilla
            bool rehacer = !ReferenceEquals(a, focoAlbum) || focoBmp == null || medida != focoLado || RocolaOsNostFocoCambio(a);   // ROCOLA OS g1744: (XP) bool rehacer = !ReferenceEquals(a, focoAlbum) || focoBmp == null || medida != focoLado; — (la 55, NOSTALGIA, F30) la ficha se rehace tambien si cambia el año que lleva (llego la tabla, se prendio o apago la clave); sin la clave, false
            if (!rehacer && focoDatosVer != duracionesVer)
            {
                int can, vid; double seg; CuentaDisco(a, out can, out vid, out seg);
                rehacer = focoTexto != TextoFoco(can, vid, seg);
            }
            if (rehacer) { HorneaFoco(a, lado, cw); focoAlbum = a; focoLado = medida; }
            focoDatosVer = duracionesVer; // medir OTRO disco no provoca otra rasterizacion/subida
            f.Has = focoBmp != null; f.Bmp = focoBmp; f.Ver = focoVer;
            return f;
        }
        // La pastilla puede ser un poco mas ancha que la portada -"12 canciones · 38 min" no cabe a una letra que se
        // lea en una portada de 128 px, que es la de 1024x768- pero NUNCA se sale de su casilla: asi no pisa a la de
        // al lado. Si aun asi el texto no cabe, la letra baja un poco y, si ni asi, se quitan los minutos. Su alto
        // sale del lado de la portada.
        internal static int AltoFoco(int lado) { return Math.Max(18, Math.Min(34, lado / 5)); }
        internal static int AnchoFoco(int lado, int cw) { return Math.Max(40, Math.Min(cw - 8, (int)(lado * 1.35f))); }
        private void HorneaFoco(Album a, int lado, int cw)
        {
            int can, vid; double seg; CuentaDisco(a, out can, out vid, out seg);
            int w = AnchoFoco(lado, cw), h = RocolaOsNostAltoFoco(a, lado);   // ROCOLA OS g1745: (XP) int w = AnchoFoco(lado, cw), h = AltoFoco(lado); — (la 55, NOSTALGIA, F30) con año, la pastilla un renglon chico mas alta (crece hacia arriba); sin año, AltoFoco
            if (focoBmp == null || focoBmp.Width != w || focoBmp.Height != h)
            {
                if (focoBmp != null) focoBmp.Dispose();
                focoBmp = Mapas.Nuevo(w, h);   // EN LINUX: new Bitmap(w, h, Format32bppPArgb): un SKBitmap premultiplicado y transparente (Nativo/Mapas.cs)
            }
            focoTexto = TextoFoco(can, vid, seg);
            if (!RocolaOsNostPintaFoco(focoBmp, focoTexto, TextoFoco(can, vid, -1), FamiliaUi())) PintaFoco(focoBmp, focoTexto, TextoFoco(can, vid, -1), FamiliaUi());   // ROCOLA OS g1746: (XP) PintaFoco(focoBmp, focoTexto, TextoFoco(can, vid, -1), FamiliaUi()); — (la 55, NOSTALGIA, F30, forma B) con año, el año chico encima de «12 canciones · 38 min» (RocolaOs/RocolaOs.Nostalgia.cs); sin año, la pastilla de XP
            focoVer++;
        }
        // La pastilla, centrada en su imagen: fondo oscuro translucido, filo claro y el texto blanco. Devuelve el
        // texto que de verdad escribio (el largo, o el corto si el largo no cabia).
        internal static string PintaFoco(SKBitmap bmp, string txt, string corto, string fam)   // EN LINUX: el mapa es un SKBitmap y la familia su nombre (FontFamily.Name); quien la llama (PrecargaPaginaGpu.cs) ya pasa el SKBitmap y el nombre
        {
            using (SKCanvas g = new SKCanvas(bmp))   // EN LINUX: Graphics.FromImage
            {
                g.Clear(Color.Transparent.Sk());   // EN LINUX: Graphics.Clear
                bool suave = true;   // EN LINUX: g.SmoothingMode = AntiAlias, en una variable (el medio pixel y la copia, los de fabrica)
                AjusteLetra ajuste = AjusteLetra.SuaveAjustada;   // EN LINUX: g.TextRenderingHint = AntiAliasGridFit, en una variable
                int h = bmp.Height;
                float cabe = bmp.Width - 2f - h * 1.1f;   // lo que queda para el texto, quitando las puntas redondas
                string t = txt;
                Rocola.Nativo.Letra f = LetraQueQuepa(ajuste, fam, t, h * .46f, h * .34f, cabe);   // EN LINUX: la letra es una Letra (Form1 tiene un metodo Letra: con su espacio entero); se mide con el modo de letra del lienzo
                if (f == null && corto != null && corto != txt) { t = corto; f = LetraQueQuepa(ajuste, fam, t, h * .46f, h * .34f, cabe); }   // EN LINUX: el modo de letra del lienzo, como arriba
                if (f == null) f = Rocola.Nativo.Letra.EnPixeles(fam, h * .34f, true);   // y si ni asi, puntos suspensivos (EN LINUX: new Font(fam, px, Bold, Pixel): Nativo/Letras.cs)
                using (f)
                {
                    float tw = TextoGdiPlus.Mide(t, f, ajuste, SizeF.Empty, null).Width;   // EN LINUX: g.MeasureString(t, f) (Nativo/TextoGdiPlus.cs), con el modo de letra del lienzo
                    float w = Math.Min(bmp.Width - 2f, tw + h * 1.1f);
                    RectangleF r = new RectangleF((bmp.Width - w) / 2f, 0.5f, w, h - 1.5f);
                    using (SKPath p = Pildora(r))   // EN LINUX: GraphicsPath: un SKPath (Pildora, abajo)
                    {
                        using (SKPaint b = new SKPaint { Color = Color.FromArgb(214, 8, 12, 30).Sk() }) Pixel.Rellena(g, p, b, suave);   // EN LINUX: SolidBrush y g.FillPath (Nativo/Pixel.cs)
                        using (SKPaint pe = new SKPaint { Color = Color.FromArgb(110, 225, 235, 255).Sk(), StrokeWidth = 1f }) Pixel.Traza(g, p, pe, suave);   // EN LINUX: Pen(color, 1) y g.DrawPath
                    }
                    using (SKPaint b = new SKPaint { Color = Color.FromArgb(250, 240, 245, 255).Sk() })   // EN LINUX: SolidBrush
                    {   // EN LINUX: (el StringFormat es un FormatoTexto, que no se suelta: va dentro)
                        FormatoTexto sf = new FormatoTexto();   // EN LINUX: new StringFormat() (Nativo/TextoGdiPlus.cs)
                        sf.Horizontal = Alinea.Centro; sf.Vertical = Alinea.Centro;   // EN LINUX: Alignment y LineAlignment = Center
                        sf.Banderas = BanderasTexto.SinPartir; sf.Corte = CorteTexto.PuntosPorLetra;   // EN LINUX: FormatFlags = NoWrap (solo esa) y Trimming = EllipsisCharacter
                        TextoGdiPlus.Escribe(g, t, f, ajuste, b, r, sf);   // EN LINUX: g.DrawString (Nativo/TextoGdiPlus.cs), con el modo de letra del lienzo
                    }
                }
                return t;
            }
        }
        // La letra mas grande, entre 'desde' y 'hasta' (en pixeles), con la que 't' cabe en 'ancho'; null si ninguna.
        private static Rocola.Nativo.Letra LetraQueQuepa(AjusteLetra ajuste, string fam, string t, float desde, float hasta, float ancho)   // EN LINUX: del Graphics solo medía: su modo de letra; la familia, por su nombre; da una Letra
        {
            for (float c = desde; c >= hasta - 0.01f; c -= 0.5f)
            {
                Rocola.Nativo.Letra f = Rocola.Nativo.Letra.EnPixeles(fam, c, true);   // EN LINUX: new Font(fam, c, Bold, Pixel) (Nativo/Letras.cs)
                if (TextoGdiPlus.Mide(t, f, ajuste, SizeF.Empty, null).Width <= ancho) return f;   // EN LINUX: g.MeasureString(t, f), con el modo de letra del lienzo
                f.Dispose();
            }
            return null;
        }
        private static SKPath Pildora(RectangleF r)   // EN LINUX: un SKPath (GraphicsPath)
        {
            SKPath p = new SKPath { FillType = SKPathFillType.EvenOdd };   // EN LINUX: new GraphicsPath(): su relleno de fabrica, Alternate, es par-impar
            float d = Math.Min(r.Height, r.Width);
            p.ArcTo(SKRect.Create(r.X, r.Y, d, d), 90, 180, true);   // EN LINUX: AddArc: el primero empieza la figura
            p.ArcTo(SKRect.Create(r.Right - d, r.Y, d, d), 270, 180, false);   // EN LINUX: AddArc: GDI+ une el arco con el punto anterior de la figura abierta
            p.Close();   // EN LINUX: CloseFigure
            return p;
        }

        // ---------------- LA FICHA RAPIDA ----------------
        // Sale si el cursor se queda FichaEsperaMs en el mismo disco y se va sola si nadie toca nada. Se hornea UNA
        // vez por parada, un poco ANTES de salir (FichaAntesMs): asi el cuadro en que aparece no carga con el dibujo
        // ni con la subida a la tarjeta. Se va en cuanto el cursor se mueve.
        internal const int FichaEsperaMs = 1100, FichaEntraMs = 220, FichaDuraMs = 9000, FichaSaleMs = 400, FichaAntesMs = 250;
        private Album fichaAlbum; private int fichaDesde, fichaColaVer, fichaDurVer, fichaGenVer, fichaMedida;
        private SKBitmap fichaPortada;   // EN LINUX: Image: la portada que dio PeekCoverGpu (Form1.Pared.cs), un SKBitmap de la cache: se compara por identidad, como en XP
        private string fichaDuracionTexto;
        private bool fichaHecha, fichaAcabada;
        private SKBitmap fichaBmp; private int fichaVer;   // EN LINUX: el mapa es un SKBitmap (Nativo/Mapas.cs)
        private GpuFicha BuildFichaState()
        {
            GpuFicha f = new GpuFicha();
            Album a = (fichaDisco && !(gpuPanel != null && gpuPanel.IdleExpandTarget)) ? AlbumElegidoEnPared() : null;
            if (a != null && a.IsTop) a = null;   // "lo mas sonado" ya es una lista de las mas pedidas
            int ahora = Environment.TickCount;
            if (a == null) { fichaAlbum = null; return f; }
            if (!ReferenceEquals(a, fichaAlbum)) { fichaAlbum = a; fichaDesde = ahora; fichaHecha = false; fichaAcabada = false; return f; }
            if (fichaAcabada) return f;
            int dt = ahora - fichaDesde;
            if (dt < FichaEsperaMs - FichaAntesMs) return f;
            if (dt >= FichaEsperaMs + FichaEntraMs + FichaDuraMs + FichaSaleMs) { fichaAcabada = true; return f; }
            Rectangle celda = albumView.RectElegida();
            if (celda.Width < 8) return f;
            celda.Offset(albumView.Left, albumView.Top);
            // Se rehace si cambio la cola mientras se ve (alguien pidio una de este disco): el numero tiene que cuadrar.
            int medida = albumView.Width * 4096 + albumView.Height;
            SKBitmap portada = albumView.PeekCoverGpu != null ? albumView.PeekCoverGpu(a) : null;   // EN LINUX: Image: la portada de PeekCoverGpu, un SKBitmap de la cache: solo se compara por identidad
            string duracion = !fichaHecha || fichaDurVer != duracionesVer ? DuracionesFicha(a) : fichaDuracionTexto;
            if (!fichaHecha || fichaColaVer != colaVer || duracion != fichaDuracionTexto || fichaGenVer != generoVer
                || fichaMedida != medida || !object.ReferenceEquals(fichaPortada, portada))
            {
                HorneaFicha(a, albumView.Width / Cols, albumView.Height / Rows); fichaHecha = true; fichaColaVer = colaVer;
                fichaDuracionTexto = duracion; fichaGenVer = generoVer; fichaMedida = medida; fichaPortada = portada;
            }
            fichaDurVer = duracionesVer;
            if (fichaBmp == null) return f;
            float alfa = CurvaFicha(dt);
            PointF p = LugarFicha(celda, albumView.Bounds, fichaBmp.Width, fichaBmp.Height);
            f.Has = true; f.Bmp = fichaBmp; f.Ver = fichaVer;   // con alfa 0 tambien: el panel la sube antes de enseñarla
            f.X = p.X; f.Y = p.Y + 14f * (1f - alfa); f.Alpha = alfa;
            return f;
        }
        private string DuracionesFicha(Album a)
        {
            int can, vid; double seg; CuentaDisco(a, out can, out vid, out seg);
            System.Text.StringBuilder texto = new System.Text.StringBuilder(TextoFoco(can, vid, seg));
            if (a.Tracks != null) for (int i = 0; i < a.Tracks.Count; i++) texto.Append('|').Append(DurText(a.Tracks[i].Path));
            return texto.ToString();
        }
        // 0 mientras espera; sube a 1 en FichaEntraMs frenando al llegar, se queda FichaDuraMs y se va en FichaSaleMs.
        internal static float CurvaFicha(int dt)
        {
            if (dt < FichaEsperaMs) return 0f;
            int t = dt - FichaEsperaMs;
            if (t < FichaEntraMs) { float q = 1f - t / (float)FichaEntraMs; return 1f - q * q * q; }
            t -= FichaEntraMs;
            if (t < FichaDuraMs) return 1f;
            t -= FichaDuraMs;
            if (t < FichaSaleMs) { float u = t / (float)FichaSaleMs; return 1f - u * u * (3f - 2f * u); }
            return 0f;
        }
        // A la derecha de la casilla si cabe; si no, a la izquierda. Nunca fuera de la pared.
        internal static PointF LugarFicha(Rectangle celda, Rectangle pared, int w, int h)
        {
            const int sep = 16;
            float x = celda.Right + sep;
            if (x + w > pared.Right - 6) x = celda.Left - sep - w;
            if (x < pared.Left + 6) x = pared.Left + 6;
            float y = celda.Top - 4;
            if (y + h > pared.Bottom - 6) y = pared.Bottom - 6 - h;
            if (y < pared.Top + 4) y = pared.Top + 4;
            return new PointF(x, y);
        }
        // Las tres mas pedidas (por las veces que entraron en la cola), de mas a menos; a igualdad, en el orden del
        // disco. Si ninguna se ha pedido nunca, 'pedidas' sale false y van las tres primeras.
        internal static List<int> MasPedidas(IList<string> rutas, IDictionary<string, int> cuentas, out bool pedidas)
        {
            List<int> r = new List<int>();
            pedidas = false;
            if (rutas == null) return r;
            int n = rutas.Count;
            int[] veces = new int[n];
            for (int i = 0; i < n; i++)
            {
                int v = 0;
                if (cuentas != null && rutas[i] != null) cuentas.TryGetValue(rutas[i], out v);
                veces[i] = v;
                if (v > 0) pedidas = true;
            }
            if (!pedidas) { for (int i = 0; i < n && i < 3; i++) r.Add(i); return r; }
            for (int k = 0; k < 3; k++)
            {
                int mejor = -1;
                for (int i = 0; i < n; i++)
                    if (veces[i] > 0 && !r.Contains(i) && (mejor < 0 || veces[i] > veces[mejor])) mejor = i;
                if (mejor < 0) break;
                r.Add(mejor);
            }
            return r;
        }
        // El tamaño de la tarjeta sale de la casilla: dos casillas de ancho y un poco mas de una de alto.
        internal static Size TamanoFicha(int cw, int ch)
        {
            return new Size(Math.Max(260, Math.Min(480, cw * 2 - 20)), Math.Max(170, Math.Min(300, (int)(ch * 1.36f))));
        }
        private void HorneaFicha(Album a, int cw, int ch)
        {
            Size tam = TamanoFicha(cw, ch);
            if (fichaBmp == null || fichaBmp.Width != tam.Width || fichaBmp.Height != tam.Height)
            {
                if (fichaBmp != null) fichaBmp.Dispose();
                fichaBmp = Mapas.Nuevo(tam.Width, tam.Height);   // EN LINUX: new Bitmap(w, h, Format32bppPArgb): un SKBitmap premultiplicado y transparente (Nativo/Mapas.cs)
            }
            List<string> rutas = new List<string>();
            if (a.Tracks != null) for (int i = 0; i < a.Tracks.Count; i++) rutas.Add(a.Tracks[i].Path);
            IDictionary<string, int> cuentas = RocolaOsDpCuentasFicha(a, rutas); bool pedidas; List<int> top = MasPedidas(rutas, cuentas, out pedidas);   // ROCOLA OS g2380: (XP) bool pedidas; List<int> top = MasPedidas(rutas, songCounts, out pedidas); — (la 59, disco_pedidas) las veces de la ficha y de la lista del disco salen de la misma funcion (RocolaOs/RocolaOs.DiscoPedidas.cs)
            int enCola = 0;
            for (int i = 0; i < queue.Count; i++) if (queue[i] != null && ReferenceEquals(queue[i].Disc, a)) enCola++;
            int can, vid; double seg; CuentaDisco(a, out can, out vid, out seg);
            // La portadita, SOLO si ya esta en memoria: la ficha no encarga nada al disco.
            SKBitmap tapa = (albumView.PeekCoverGpu != null) ? albumView.PeekCoverGpu(a) : null;   // EN LINUX: PeekCoverGpu (Form1.Pared.cs) da la portada de la cache, el SKBitmap mismo
            top = RocolaOsFichaCompleta(top, rutas.Count, ref pedidas); string[] filas = new string[top.Count], durs = new string[top.Count]; int[] veces = new int[top.Count];   // ROCOLA OS g2470: (XP) string[] filas = new string[top.Count], durs = new string[top.Count]; int[] veces = new int[top.Count]; — (la 59) la ficha completa sus tres filas con otras del disco (RocolaOs/RocolaOs.Detalles59.cs)
            for (int k = 0; k < top.Count; k++)
            {
                Track t = a.Tracks[top[k]];
                filas[k] = TituloSinPista(t.ToString()); durs[k] = DurText(t.Path);
                int v = 0; if (t.Path != null) cuentas.TryGetValue(t.Path, out v); veces[k] = v;   // ROCOLA OS g2381: (XP) int v = 0; if (t.Path != null) songCounts.TryGetValue(t.Path, out v); veces[k] = v; — (la 59, disco_pedidas) las mismas cuentas
            }
            // Arriba el artista y debajo el disco, como en el boceto; si el disco no trae artista, solo su nombre.
            string artista = string.IsNullOrEmpty(a.Artist) ? a.Name : a.Artist;
            string disco = string.IsNullOrEmpty(a.Artist) ? "" : a.Name;
            PintaFicha(fichaBmp, tapa, artista, disco, RocolaOsD59bResumen(a, TextoFoco(can, vid, seg)), RocolaOsGenero.Visto(EtiquetaDisco(a)), ColorDisco(a), enCola,   // ROCOLA OS g2526: (XP) PintaFicha(fichaBmp, tapa, artista, disco, TextoFoco(can, vid, seg), EtiquetaDisco(a), ColorDisco(a), enCola, — (la 59, dudas_59) el año del letrerito pasa a la ficha
                       pedidas, filas, durs, veces, can, FamiliaUi());   // EN LINUX: FamiliaUi() (Form1.Ajustes.cs) da ya el nombre de la familia de la interfaz, lo que pide la Letra
            fichaVer++;
        }
        // El dibujo de la ficha, aparte del estado: asi se puede mirar y comprobar sin arrancar la rocola. Va de arriba
        // abajo con un cursor: si las filas no caben entre la cabecera y el pie, van las que caben (nunca se montan).
        internal static void PintaFicha(SKBitmap bmp, SKBitmap tapa, string artista, string disco, string resumen, string genero, Color colGenero,   // EN LINUX: el mapa y la portada son SKBitmap (la portada, la de la cache de portadas); quien la llama (PrecargaPaginaGpu.cs) ya pasa los SKBitmap y el nombre de la familia
            int enCola, bool pedidas, string[] filas, string[] durs, int[] veces, int total, string fam)   // EN LINUX: la familia, por su nombre (FontFamily.Name)
        {
            int w = bmp.Width, h = bmp.Height;
            float u = h / 230f;   // todo sale del alto de la tarjeta
            using (SKCanvas g = new SKCanvas(bmp))   // EN LINUX: Graphics.FromImage
            using (Rocola.Nativo.Letra fTit = Rocola.Nativo.Letra.EnPixeles(fam, 18f * u * RocolaOsFv2.FichaK, true))   // EN LINUX: new Font(fam, px, Bold, Pixel): una Letra (Nativo/Letras.cs; Form1 tiene un metodo Letra: con su espacio entero)   // ROCOLA OS g1474: (XP) using (Rocola.Nativo.Letra fTit = Rocola.Nativo.Letra.EnPixeles(fam, 18f * u, true))   // EN LINUX: new Font(fam, px, Bold, Pixel): una Letra (Nativo/Letras.cs; Form1 tiene un metodo Letra: con su espacio entero) — (la 55, FV2, F3) la ficha del disco con la letra un poco mas grande (x1,12) cuando la funcion esta encendida
            using (Rocola.Nativo.Letra fDisco = Rocola.Nativo.Letra.EnPixeles(fam, 12.5f * u * RocolaOsFv2.FichaK, true))   // EN LINUX: new Font(fam, px, Bold, Pixel)   // ROCOLA OS g1475: (XP) using (Rocola.Nativo.Letra fDisco = Rocola.Nativo.Letra.EnPixeles(fam, 12.5f * u, true))   // EN LINUX: new Font(fam, px, Bold, Pixel) — (la 55, FV2, F3) la ficha: el disco
            using (Rocola.Nativo.Letra fSub = Rocola.Nativo.Letra.EnPixeles(fam, 13f * u * RocolaOsFv2.FichaK, true))   // EN LINUX: new Font(fam, px, Bold, Pixel)   // ROCOLA OS g1476: (XP) using (Rocola.Nativo.Letra fSub = Rocola.Nativo.Letra.EnPixeles(fam, 13f * u, true))   // EN LINUX: new Font(fam, px, Bold, Pixel) — (la 55, FV2, F3) la ficha: el pie
            using (Rocola.Nativo.Letra fMin = Rocola.Nativo.Letra.EnPixeles(fam, 11f * u * RocolaOsFv2.FichaK, true))   // EN LINUX: new Font(fam, px, Bold, Pixel)   // ROCOLA OS g1477: (XP) using (Rocola.Nativo.Letra fMin = Rocola.Nativo.Letra.EnPixeles(fam, 11f * u, true))   // EN LINUX: new Font(fam, px, Bold, Pixel) — (la 55, FV2, F3) la ficha: lo chico (cuantas, pastillas, numeros)
            using (Rocola.Nativo.Letra fFila = Rocola.Nativo.Letra.EnPixeles(fam, 14f * u * RocolaOsFv2.FichaK, true))   // EN LINUX: new Font(fam, px, Bold, Pixel)   // ROCOLA OS g1478: (XP) using (Rocola.Nativo.Letra fFila = Rocola.Nativo.Letra.EnPixeles(fam, 14f * u, true))   // EN LINUX: new Font(fam, px, Bold, Pixel) — (la 55, FV2, F3) la ficha: las canciones
            using (SKPaint br = new SKPaint { Color = Color.White.Sk() })   // EN LINUX: SolidBrush(Color.White): un SKPaint de un color, que se cambia abajo como el de XP (br.Color)
            {   // EN LINUX: (los dos StringFormat son FormatoTexto, que no se sueltan: van dentro)
                FormatoTexto izq = new FormatoTexto();   // EN LINUX: new StringFormat() (Nativo/TextoGdiPlus.cs)
                FormatoTexto cen = new FormatoTexto();   // EN LINUX: new StringFormat()
                g.Clear(Color.Transparent.Sk());   // EN LINUX: Graphics.Clear
                bool suave = true;   // EN LINUX: g.SmoothingMode = AntiAlias, en una variable (el medio pixel y la copia, los de fabrica)
                AjusteLetra ajuste = AjusteLetra.SuaveAjustada;   // EN LINUX: g.TextRenderingHint = AntiAliasGridFit, en una variable
                Filtro filtro = Filtro.BilinealAlta;   // EN LINUX: g.InterpolationMode = HighQualityBilinear, en una variable
                izq.Banderas = BanderasTexto.SinPartir; izq.Corte = CorteTexto.PuntosPorLetra;   // EN LINUX: FormatFlags = NoWrap (solo esa) y Trimming = EllipsisCharacter
                izq.Vertical = Alinea.Centro;   // EN LINUX: LineAlignment = Center
                cen.Horizontal = Alinea.Centro; cen.Vertical = Alinea.Centro;   // EN LINUX: Alignment y LineAlignment = Center
                RectangleF caja = new RectangleF(1, 1, w - 3, h - 3);
                Color filo = Color.FromArgb(150, Mezcla(colGenero, Color.White, .45f));
                using (SKPath p = RutaRedonda(caja, 16f * u))   // EN LINUX: GraphicsPath de Redondo: el SKPath de RutaRedonda (abajo)
                {
                    using (SKPaint b = new SKPaint { Color = Color.FromArgb(RocolaOsVidrio.Alfa(RocolaOsVidrio.Ficha, 232), 12, 18, 42).Sk() }) Pixel.Rellena(g, p, b, suave);   // EN LINUX: SolidBrush y g.FillPath (Nativo/Pixel.cs)   // ROCOLA OS g361: (XP) using (SKPaint b = new SKPaint { Color = Color.FromArgb(232, 12, 18, 42).Sk() }) Pixel.Rellena(g, p, b, suave);   // EN LINUX: SolidBrush y g.FillPath (Nativo/Pixel.cs) — VI1: el relleno de la ficha baja a 0,82 de su alfa para dejar ver lo de detras desenfocado (RocolaOs/RocolaOs.CieloVidrio.cs); apagado o sin ROCOLA_OS, 232
                    using (SKPaint pe = new SKPaint { Color = filo.Sk(), StrokeWidth = 1.5f }) Pixel.Traza(g, p, pe, suave);   // EN LINUX: Pen(filo, 1.5) y g.DrawPath
                }
                float pad = 16f * u, lado = 64f * u;
                RectangleF rT = new RectangleF(pad, pad, lado, lado);
                bool portadaPintada = false;
                if (tapa != null)
                {
                    int st = g.Save();   // EN LINUX: GraphicsState st = g.Save(): la cuenta del lienzo (el estado del dibujo va en variables y aqui dentro no cambia)
                    try
                    {
                        using (SKPath pt = RutaRedonda(rT, 7f * u)) g.ClipPath(pt, SKClipOperation.Intersect, RocolaOs.Activo);   // EN LINUX: g.SetClip(pt): no habia otro recorte (reemplazarlo es recortar); de pixeles enteros, sin suavizar, como GDI+   // ROCOLA OS g2474: (XP) using (SKPath pt = RutaRedonda(rT, 7f * u)) g.ClipPath(pt, SKClipOperation.Intersect, false);   // EN LINUX: g.SetClip(pt): no habia otro recorte (reemplazarlo es recortar); de pixeles enteros, sin suavizar, como GDI+ — (la 59) las esquinas de la portadita de la ficha, suavizadas
                        // Coordenadas de origen en pixeles: no depender del DPI del archivo en GDI+ de XP.
                        Imagenes.Pinta(g, tapa, new SKRect(0, 0, tapa.Width, tapa.Height), new SKRect(rT.Left, rT.Top, rT.Right, rT.Bottom), filtro);   // EN LINUX: g.DrawImage(tapa, rT, origen, Pixel) (Nativo/Imagenes.cs), con el filtro del lienzo
                        portadaPintada = true;
                    }
                    catch (System.Runtime.InteropServices.ExternalException) { } // portada no dibujable en este GDI+
                    catch (ArgumentException) { } // una imagen retirada/invalida tampoco debe parar el panel
                    finally { g.RestoreToCount(st); }   // EN LINUX: g.Restore(st): se va el recorte
                }
                if (!portadaPintada)
                    using (SKPaint b = new SKPaint { Color = Color.FromArgb(80, colGenero).Sk() })   // EN LINUX: SolidBrush
                    using (SKPath pt = RutaRedonda(rT, 7f * u)) Pixel.Rellena(g, pt, b, suave);   // EN LINUX: GraphicsPath de Redondo (el SKPath de RutaRedonda) y g.FillPath
                // LA CABECERA: artista, disco, cuantas y cuanto duran, y las pastillas del genero y de la cola.
                float x = rT.Right + 12f * u, anchoTexto = w - x - pad, y = pad - 2f * u;
                br.Color = RocolaOsDoradoFichaColor(artista, disco, Color.White).Sk();   // EN LINUX: el color del pincel (SolidBrush.Color)   // ROCOLA OS g677: (XP) br.Color = Color.White.Sk();   // EN LINUX: el color del pincel (SolidBrush.Color) — el titulo de la ficha del disco dorado, en dorado claro (RocolaOs/RocolaOs.DiscoDorado.cs; los demas, blanco)
                TextoGdiPlus.Escribe(g, artista ?? "", fTit, ajuste, br, new RectangleF(x, y, anchoTexto, 23f * u), izq);   // EN LINUX: g.DrawString (Nativo/TextoGdiPlus.cs), con el modo de letra del lienzo
                y += 22f * u;
                if (!string.IsNullOrEmpty(disco))
                {
                    br.Color = Color.FromArgb(230, 200, 212, 245).Sk();   // EN LINUX: el color del pincel
                    TextoGdiPlus.Escribe(g, disco, fDisco, ajuste, br, new RectangleF(x, y, anchoTexto, 18f * u), izq);   // EN LINUX: g.DrawString
                    y += 18f * u;
                }
                br.Color = Color.FromArgb(215, 160, 178, 222).Sk();   // EN LINUX: el color del pincel
                TextoGdiPlus.Escribe(g, resumen ?? "", fMin, ajuste, br, new RectangleF(x, y, anchoTexto, 17f * u), izq);   // EN LINUX: g.DrawString
                y += 18f * u;
                float xp = x, altoP = 19f * u;
                bool hayPastilla = !string.IsNullOrEmpty(genero) || enCola > 0;
                if (!string.IsNullOrEmpty(genero)) xp += Etiqueta(g, suave, ajuste, genero, fMin, colGenero, xp, y, altoP) + 8f * u;   // EN LINUX: el lienzo y su estado
                if (enCola > 0) Etiqueta(g, suave, ajuste, enCola + " en la cola", fMin, ColaVerde, xp, y, altoP);   // EN LINUX: el lienzo y su estado
                if (hayPastilla) y += altoP;
                float yl = Math.Max(rT.Bottom, y) + 9f * u;
                using (SKPaint sep = new SKPaint { Color = Color.FromArgb(60, 160, 180, 230).Sk(), StrokeWidth = 1f }) Pixel.Linea(g, pad, yl, w - pad, yl, sep, suave);   // EN LINUX: Pen(color, 1) y g.DrawLine (Nativo/Pixel.cs)
                br.Color = Color.FromArgb(200, 150, 170, 220).Sk();   // EN LINUX: el color del pincel
                TextoGdiPlus.Escribe(g, RocolaOsFichaCabecera(filas, pedidas ? "LAS MÁS PEDIDAS DE ESTE DISCO" : "ALGUNAS DE ESTE DISCO"), fMin, ajuste, br,   // EN LINUX: g.DrawString, con el modo de letra del lienzo   // ROCOLA OS g912: (XP) TextoGdiPlus.Escribe(g, pedidas ? "LAS MÁS PEDIDAS DE ESTE DISCO" : "ALGUNAS DE ESTE DISCO", fMin, ajuste, br,   // EN LINUX: g.DrawString, con el modo de letra del lienzo — la ficha y el letrero de un disco de Spotify sin su lista no dicen «0 canciones» (RocolaOs/RocolaOs.SpotifyFicha.cs)
                             new RectangleF(pad, yl + 3f * u, w - 2 * pad, 17f * u), izq);
                // LAS FILAS: numero, titulo y cuantas veces se pidio. La duracion solo si al titulo le sigue quedando
                // al menos la mitad de la fila: en una tarjeta estrecha manda el titulo.
                float yb = h - pad - 17f * u, rb = 8f * u;   // el pie
                float yf = yl + 21f * u, altoF = 23f * u;
                int caben = Math.Max(0, (int)((yb - 3f * u - yf) / altoF));
                for (int k = 0; k < filas.Length && k < caben; k++)
                {
                    float yk = yf + k * altoF;
                    RectangleF rc = new RectangleF(pad, yk + 3f * u, altoF - 6f * u, altoF - 6f * u);
                    using (SKPaint pc = new SKPaint { Color = Color.FromArgb(200, ColaVerde).Sk(), StrokeWidth = 1.2f }) Pixel.TrazaOvalo(g, rc, pc, suave);   // EN LINUX: Pen(color, 1,2) y g.DrawEllipse (Nativo/Pixel.cs)
                    if (!RocolaOsDpFicha(g, k, rc, veces, fam)) { br.Color = ColaVerde.Sk(); TextoGdiPlus.Escribe(g, (k + 1).ToString(), fMin, ajuste, br, rc, cen); }   // ROCOLA OS g2382: (XP) br.Color = ColaVerde.Sk(); TextoGdiPlus.Escribe(g, (k + 1).ToString(), fMin, ajuste, br, rc, cen);   // EN LINUX: el color del pincel y g.DrawString — (la 59, disco_pedidas) las 3 mas pedidas de la ficha, con oro, plata y bronce, como dentro del disco
                    float xt = rc.Right + 9f * u, derecha = w - pad;
                    if (!RocolaOs.Activo && pedidas && veces != null && k < veces.Length && veces[k] > 0)   // ROCOLA OS g2471: (XP) if (pedidas && veces != null && k < veces.Length && veces[k] > 0) — (la 59) sin «N veces» en la ficha: el cliente no lo entiende y le quitaba sitio al nombre
                    {
                        string vt = veces[k] == 1 ? "1 vez" : (veces[k] + " veces");
                        float vw = TextoGdiPlus.Mide(vt, fMin, ajuste, SizeF.Empty, null).Width;   // EN LINUX: g.MeasureString(vt, fMin), con el modo de letra del lienzo
                        br.Color = SonAmbar.Sk();   // EN LINUX: el color del pincel
                        TextoGdiPlus.Escribe(g, vt, fMin, ajuste, br, new RectangleF(derecha - vw, yk, vw + 2, altoF), izq);   // EN LINUX: g.DrawString
                        derecha -= vw + 8f * u;
                    }
                    string dur = (durs != null && k < durs.Length) ? durs[k] : null;
                    if (!string.IsNullOrEmpty(dur))
                    {
                        float dw = TextoGdiPlus.Mide(dur, fMin, ajuste, SizeF.Empty, null).Width;   // EN LINUX: g.MeasureString(dur, fMin), con el modo de letra del lienzo
                        if (RocolaOsFichaCabe(filas[k], fFila, ajuste, derecha - dw - 8f * u - xt, (w - 2 * pad) * .5f))   // ROCOLA OS g2472: (XP) if (derecha - dw - 8f * u - xt >= (w - 2 * pad) * .5f) — (la 59) la duracion solo si el nombre cabe entero
                        {
                            br.Color = Color.FromArgb(200, 160, 176, 218).Sk();   // EN LINUX: el color del pincel
                            TextoGdiPlus.Escribe(g, dur, fMin, ajuste, br, new RectangleF(derecha - dw, yk, dw + 2, altoF), izq);   // EN LINUX: g.DrawString
                            derecha -= dw + 8f * u;
                        }
                    }
                    br.Color = Color.White.Sk();   // EN LINUX: el color del pincel
                    RocolaOsFichaFila(g, filas[k] ?? "", fFila, fam, ajuste, br, new RectangleF(xt, yk, Math.Max(10f, derecha - xt), altoF), izq);   // EN LINUX: g.DrawString   // ROCOLA OS g2473: (XP) TextoGdiPlus.Escribe(g, filas[k] ?? "", fFila, ajuste, br, new RectangleF(xt, yk, Math.Max(10f, derecha - xt), altoF), izq);   // EN LINUX: g.DrawString — (la 59) el nombre que no cabe baja hasta el 80 % antes de los puntos
                }
                // El pie: el boton verde y lo que hace.
                using (SKPaint verde = new SKPaint { Color = Color.FromArgb(72, 212, 112).Sk() }) Pixel.RellenaOvalo(g, new RectangleF(pad, yb + 1f * u, rb * 2, rb * 2), verde, suave);   // EN LINUX: SolidBrush y g.FillEllipse(x, y, w, h) (Nativo/Pixel.cs)
                br.Color = Color.FromArgb(230, 223, 230, 255).Sk();   // EN LINUX: el color del pincel
                string pie = RocolaOsPieDisco.Texto(total);   // ROCOLA OS g1830: (XP) string pie = total > 0 ? ("Entrar para ver las " + total) : "Entrar al disco"; — con una sola cancion, «Entrar para ver la canción» (RocolaOs/RocolaOs.PieDisco.cs)
                TextoGdiPlus.Escribe(g, pie, fSub, ajuste, br, new RectangleF(pad + rb * 2 + 8f * u, yb - 1f * u, w - 2 * pad, 20f * u), izq);   // EN LINUX: g.DrawString
            }
        }
        // Pastilla de texto con borde del color dado; devuelve su ancho.
        private static float Etiqueta(SKCanvas g, bool suave, AjusteLetra ajuste, string txt, Rocola.Nativo.Letra f, Color c, float x, float y, float alto)   // EN LINUX: el lienzo y lo que pesa de su estado (el suavizado y el modo de letra; el medio pixel y la copia, los de fabrica: los de la ficha), y la Letra
        {
            float tw = TextoGdiPlus.Mide(txt, f, ajuste, SizeF.Empty, null).Width, w = tw + alto * 0.9f;   // EN LINUX: g.MeasureString(txt, f) (Nativo/TextoGdiPlus.cs), con el modo de letra del lienzo
            RectangleF r = new RectangleF(x, y, w, alto);
            using (SKPath p = Pildora(r))   // EN LINUX: GraphicsPath: un SKPath
            {
                using (SKPaint b = new SKPaint { Color = Color.FromArgb(70, 0, 0, 0).Sk() }) Pixel.Rellena(g, p, b, suave);   // EN LINUX: SolidBrush y g.FillPath (Nativo/Pixel.cs)
                using (SKPaint pe = new SKPaint { Color = Color.FromArgb(220, Mezcla(c, Color.White, .25f)).Sk(), StrokeWidth = 1f }) Pixel.Traza(g, p, pe, suave);   // EN LINUX: Pen(color, 1) y g.DrawPath
            }
            using (SKPaint b = new SKPaint { Color = Mezcla(c, Color.White, .35f).Sk() })   // EN LINUX: SolidBrush
            {   // EN LINUX: (el StringFormat es un FormatoTexto, que no se suelta: va dentro)
                FormatoTexto sf = new FormatoTexto();   // EN LINUX: new StringFormat() (Nativo/TextoGdiPlus.cs)
                sf.Horizontal = Alinea.Centro; sf.Vertical = Alinea.Centro; sf.Banderas = BanderasTexto.SinPartir;   // EN LINUX: Alignment y LineAlignment = Center, FormatFlags = NoWrap (solo esa)
                TextoGdiPlus.Escribe(g, txt, f, ajuste, b, r, sf);   // EN LINUX: g.DrawString (Nativo/TextoGdiPlus.cs), con el modo de letra del lienzo
            }
            return w;
        }
        private static Color Mezcla(Color a, Color b, float t)
        {
            return Color.FromArgb(255, (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }
        private static SKPath RutaRedonda(RectangleF r, float radio)   // EN LINUX: Redondo de XP, con un SKPath (GraphicsPath)
        {
            SKPath p = new SKPath { FillType = SKPathFillType.EvenOdd };   // EN LINUX: new GraphicsPath(): su relleno de fabrica, Alternate, es par-impar
            float d = Math.Min(radio * 2f, Math.Min(r.Width, r.Height));
            if (d < 1f) d = 1f;
            p.ArcTo(SKRect.Create(r.X, r.Y, d, d), 180, 90, true);   // EN LINUX: AddArc: el primero empieza la figura
            p.ArcTo(SKRect.Create(r.Right - d, r.Y, d, d), 270, 90, false);   // EN LINUX: AddArc: GDI+ une el arco con el punto anterior de la figura abierta
            p.ArcTo(SKRect.Create(r.Right - d, r.Bottom - d, d, d), 0, 90, false);   // EN LINUX: AddArc, unido al anterior
            p.ArcTo(SKRect.Create(r.X, r.Bottom - d, d, d), 90, 90, false);   // EN LINUX: AddArc, unido al anterior
            p.Close();   // EN LINUX: CloseFigure
            return p;
        }
    }

    internal sealed partial class GpuPanel
    {
        public bool PortadaEnfocada = true;               // Ctrl+F3 -> Pantalla
        public Func<GpuFoco> GetFoco;                     // el letrero "12 canciones · 38 min" de la elegida
        public Func<GpuFicha> GetFicha;                   // la ficha rapida
        public float EmpujeCielo;                         // lo que se corre el cielo este cuadro (pasar de pagina)
        internal const float EnfoqueCrece = .12f;         // la elegida crece un 12 %
        internal const double EnfoqueMs = 170;            // en lo que tarda en crecer
        internal const float AtenuaOtras = .20f;          // y las demas bajan un 20 % de brillo
        private float enfoqueX = float.NaN, enfoqueY = float.NaN;
        private double enfoqueDesde, enfoqueUltMs;
        private float enfoque;                            // 0..1: cuanto crecio la elegida (0 si no toca)
        private float selX0, selY0, selW0, selH0;         // donde estaba la elegida ANTES de crecer
        private SKBitmap enfoqueDe;         // la portada de la que se saco el color (EN LINUX: Bitmap: cs.Sel.CoverA, un SKBitmap de la cache: se compara por identidad, como en XP)
        private uint enfoqueColor = 0xFF8FB4FFu;          // el color de esa portada
        private float haloR = -1f, haloG, haloB;          // el color que se VE en el halo: va hacia enfoqueColor sin saltos
        private float relevoDesde;                        // cuanto habia crecido la que se deja (el relevo encoge desde ahi)
        private readonly float[] atenua = new float[MaxCells];
        private IntPtr focoTex; private int focoVer = -1, focoBw, focoBh; private float focoU = 1f, focoV = 1f;
        private IntPtr fichaTex; private int fichaVer = -1, fichaBw, fichaBh; private float fichaU = 1f, fichaV = 1f;
        private readonly Tarjeta.Vtx[] focoQuad = new Tarjeta.Vtx[6], fichaQuad = new Tarjeta.Vtx[6];

        // Crece desde el borde de abajo, centrado: hacia abajo no se mueve, que ahi va el nombre del disco.
        internal static void Enfoca(float s, ref float x, ref float y, ref float w, ref float h)
        {
            float nw = w * s, nh = h * s;
            x -= (nw - w) * .5f; y -= nh - h; w = nw; h = nh;
        }
        // 0 al llegar a la casilla; 1 a los EnfoqueMs, frenando al final.
        internal static float CurvaEnfoque(double ms)
        {
            if (!(ms > 0)) return 0f;
            if (ms >= EnfoqueMs) return 1f;
            float q = 1f - (float)(ms / EnfoqueMs);
            return 1f - q * q * q;
        }

        // EL COLOR DE UNA PORTADA, para su halo: la media de 36 puntos, pesando mas los que tienen color y luz (un
        // fondo negro o gris no deberia mandar), llevada a un tono vivo. Una portada sin color (gris, negra) se
        // queda con 'siNo'. Se calcula UNA vez por portada, no en cada cuadro. Devuelve false solo si no se pudo
        // leer (la portada estaba ocupada): entonces se vuelve a intentar en el cuadro siguiente.
        internal static bool ColorDePortada(SKBitmap b, uint siNo, out uint color)   // EN LINUX: los puntos de la portada en un SKBitmap (cs.Sel.CoverA, de la cache de portadas: el mismo)
        {
            color = siNo;
            if (b == null || b.Width < 2 || b.Height < 2) return true;
            double r = 0, g = 0, bl = 0, peso = 0;
            try
            {
                for (int j = 0; j < 6; j++)
                    for (int i = 0; i < 6; i++)
                    {
                        Color c = ColorSk.DeSk(b.GetPixel((int)((i + .5) * b.Width / 6), (int)((j + .5) * b.Height / 6)));   // EN LINUX: Bitmap.GetPixel: el color sin premultiplicar de ese punto, como Color (Nativo/Mapas.cs)
                        int mx = Math.Max(c.R, Math.Max(c.G, c.B)), mn = Math.Min(c.R, Math.Min(c.G, c.B));
                        if (mx < 24) continue;
                        double sat = (mx - mn) / (double)mx, p = (0.08 + sat) * (mx / 255.0) * (c.A / 255.0);
                        r += c.R * p; g += c.G * p; bl += c.B * p; peso += p;
                    }
            }
            catch { return false; }
            if (peso <= 1e-6) return true;
            r /= peso; g /= peso; bl /= peso;
            double m = Math.Max(r, Math.Max(g, bl)), n = Math.Min(r, Math.Min(g, bl));
            if (m < 20 || (m - n) / m < .12) return true;   // casi gris: no hay color que dar
            // El MISMO tono, con toda la luz y al menos un 55 % de saturacion: cada canal conserva donde cae entre
            // el mas bajo y el mas alto (eso es el tono), y ese tramo se estira a lo que pide la saturacion.
            double s = Math.Max(.55, (m - n) / m);
            color = 0xFF000000u | ((uint)Canal(r, m, n, s) << 16) | ((uint)Canal(g, m, n, s) << 8) | (uint)Canal(bl, m, n, s);
            return true;
        }
        private static int Canal(double v, double m, double n, double s)
        {
            double c = 255.0 * (1.0 - s * (1.0 - (v - n) / (m - n)));
            return c <= 0 ? 0 : c >= 255 ? 255 : (int)(c + .5);
        }
        // Mezcla dos colores (solo RGB) en 't' (0 = el primero).
        internal static uint MezclaRgb(uint a, uint b, float t)
        {
            if (t <= 0f) return a & 0x00FFFFFFu;
            if (t >= 1f) return b & 0x00FFFFFFu;
            uint r = 0;
            for (int k = 0; k < 24; k += 8)
            {
                float ca = (a >> k) & 0xFF, cb = (b >> k) & 0xFF;
                r |= (uint)(ca + (cb - ca) * t + .5f) << k;
            }
            return r;
        }

        // PORTADA ENFOCADA: si toca, agranda el cubo elegido (y encoge el del relevo) y apunta el color de su halo.
        // Devuelve cuanto crecio (0..1); 0 = no toca (dentro de un disco, buscador, hojeando, o apagado).
        private float AplicaEnfoque(ref GpuCubeState cs)
        {
            double ahora = AhoraMs();
            float dt = enfoqueUltMs > 0 ? (float)Math.Max(0, Math.Min(.1, (ahora - enfoqueUltMs) / 1000.0)) : 0f;
            enfoqueUltMs = ahora;
            bool toca = PortadaEnfocada && ShowAlbum && cs.Pared && cs.Sel.Has;
            AtenuaCeldas(toca, dt);
            if (!toca) { enfoqueX = float.NaN; enfoque = 0f; relevoDesde = 0f; return 0f; }
            if (cs.Sel.X != enfoqueX || cs.Sel.Y != enfoqueY)
            {
                // Otra casilla: la que se deja encoge desde lo que llego a crecer (si el cursor corre, no llego al 12 %).
                relevoDesde = float.IsNaN(enfoqueX) ? 0f : enfoque;
                enfoqueX = cs.Sel.X; enfoqueY = cs.Sel.Y; enfoqueDesde = ahora;
            }
            float e = CurvaEnfoque(ahora - enfoqueDesde);
            selX0 = cs.Sel.X; selY0 = cs.Sel.Y; selW0 = cs.Sel.W; selH0 = cs.Sel.H;
            Enfoca(1f + EnfoqueCrece * e, ref cs.Sel.X, ref cs.Sel.Y, ref cs.Sel.W, ref cs.Sel.H);
            if (cs.Relay.Has) Enfoca(1f + EnfoqueCrece * relevoDesde * (1f - e), ref cs.Relay.X, ref cs.Relay.Y, ref cs.Relay.W, ref cs.Relay.H);
            if (!ReferenceEquals(cs.Sel.CoverA, enfoqueDe))
            {
                uint c;
                if (ColorDePortada(cs.Sel.CoverA, NebColor | 0xFF000000u, out c)) { enfoqueDe = cs.Sel.CoverA; enfoqueColor = c; }
            }
            // El color del halo va hacia el de la portada en medio segundo: "lo mas sonado" cambia de portada cada
            // pocos segundos y el halo no puede saltar de un color a otro.
            float cr = (enfoqueColor >> 16) & 255, cg = (enfoqueColor >> 8) & 255, cb = enfoqueColor & 255;
            if (haloR < 0f) { haloR = cr; haloG = cg; haloB = cb; }
            else
            {
                float k = (dt > 0f) ? 1f - (float)Math.Exp(-dt * 6.0) : 0f;
                haloR += (cr - haloR) * k; haloG += (cg - haloG) * k; haloB += (cb - haloB) * k;
            }
            enfoque = e;
            return e;
        }
        // Las demas casillas bajan de brillo poco a poco (y vuelven igual). 'atenua' va por puesto en la rejilla.
        private void AtenuaCeldas(bool toca, float dt)
        {
            // Todas las casillas comparten el mismo intervalo; no repetir Exp por portada.
            float k = gridN > 0 && dt > 0f ? 1f - (float)Math.Exp(-dt * 12.0) : 0f;
            for (int i = 0; i < gridN && i < atenua.Length; i++)
            {
                float meta = (toca && !gridBuf[i].Sel) ? AtenuaOtras : 0f;
                if (dt > 0f) atenua[i] += (meta - atenua[i]) * k;
                if (atenua[i] < .002f && meta == 0f) atenua[i] = 0f;
            }
        }
        // El color de una casilla: su alfa y, si esta apagada por la portada enfocada, menos luz. Sin apagar sale
        // exactamente el blanco de siempre.
        internal static uint ColorCelda(int alfa, float apagada)
        {
            if (!(apagada > 0f)) return ((uint)alfa << 24) | 0x00FFFFFFu;
            uint g = (uint)(255f * (1f - Math.Min(1f, apagada)) + .5f);
            return ((uint)alfa << 24) | (g << 16) | (g << 8) | g;
        }
        // El contorno y el halo de la elegida crecen con ella, desde el mismo punto (el centro de su borde de abajo).
        private void EnfocaCaja(ref float x, ref float y, ref float w, ref float h)
        {
            if (enfoque <= 0f) return;
            float s = 1f + EnfoqueCrece * enfoque, ax = selX0 + selW0 * .5f, ay = selY0 + selH0;
            x = ax + (x - ax) * s; y = ay + (y - ay) * s; w *= s; h *= s;
        }
        // Donde se VE ahora el cubo elegido (para que la portada que vuela al entrar al disco salga de ahi y no
        // de la casilla sin crecer, que seria un saltito).
        internal RectangleF Enfocado(RectangleF r)
        {
            if (enfoque <= 0f) return r;
            float x = r.X, y = r.Y, w = r.Width, h = r.Height;
            Enfoca(1f + EnfoqueCrece * enfoque, ref x, ref y, ref w, ref h);
            return new RectangleF(x, y, w, h);
        }
        // El halo de la elegida: el de siempre (color de la nebulosa, alfa 90) y, enfocada, el color de SU portada y
        // un poco mas fuerte. Sin enfocar sale bit a bit lo de antes.
        private uint HaloArgb()
        {
            float wo = Math.Max(0f, Math.Min(1f, WallOpacity));
            if (enfoque <= 0f) return ((uint)(90f * wo) << 24) | (NebColor & 0x00FFFFFFu);
            uint visto = 0xFF000000u | ((uint)(haloR + .5f) << 16) | ((uint)(haloG + .5f) << 8) | (uint)(haloB + .5f);
            return ((uint)((90f + 60f * enfoque) * wo) << 24) | MezclaRgb(NebColor, visto, enfoque);
        }
        // Texturas de la ficha y del letrero: ANTES de Begin (crear o bloquear una textura con la escena abierta no
        // vale en Direct3D 9). Solo se suben cuando cambia su version.
        private GpuFicha fichaCuadro; private GpuFoco focoCuadro;
        private void PreparaPantallaViva()
        {
            RocolaOsVpaPrepara(); focoCuadro = (GetFoco != null) ? GetFoco() : new GpuFoco();   // ROCOLA OS g2051: (XP) focoCuadro = (GetFoco != null) ? GetFoco() : new GpuFoco(); — (la 59, la pared y el disco) lo que se prepara antes de dibujar
            if (focoCuadro.Has && focoCuadro.Bmp != null && (focoCuadro.Ver != focoVer || focoTex == IntPtr.Zero))
            { focoTex = Upload(focoTex, ref focoBw, ref focoBh, focoCuadro.Bmp, out focoU, out focoV); focoVer = focoCuadro.Ver; }
            fichaCuadro = (GetFicha != null) ? GetFicha() : new GpuFicha();
            if (fichaCuadro.Has && fichaCuadro.Bmp != null && (fichaCuadro.Ver != fichaVer || fichaTex == IntPtr.Zero))
            { fichaTex = Upload(fichaTex, ref fichaBw, ref fichaBh, fichaCuadro.Bmp, out fichaU, out fichaV); fichaVer = fichaCuadro.Ver; }
            if (EmpujeCielo != 0f) { stars.Empuja(EmpujeCielo, Width); EmpujaNieblas(EmpujeCielo); EmpujeCielo = 0f; }   // las nieblas, menos (CieloVivoGpu.cs)
        }
        // El letrero, DENTRO del borde de abajo de la portada que crecio (aparece con ella), centrado con ella: debajo
        // va el nombre del disco, y ese no se tapa.
        private void DibujaFoco(GpuCubeState cs)
        {
            if (enfoque <= 0.01f || !cs.Sel.Has || !focoCuadro.Has || focoTex == IntPtr.Zero || focoCuadro.Bmp == null) return;
            float bw = focoCuadro.Bmp.Width, bh = focoCuadro.Bmp.Height;
            float x = cs.Sel.X + cs.Sel.W * .5f - bw * .5f, y = LetreroY(cs.Sel.Y, cs.Sel.H, bh);
            int a = (int)(enfoque * Math.Max(0f, Math.Min(1f, WallOpacity)) * 255f + .5f); if (a > 255) a = 255; else if (a < 0) a = 0; if (fichaCuadro.Has && fichaTex != IntPtr.Zero && RocolaOsD59b.Va) a = (int)(a * (1f - fichaCuadro.Alpha) + .5f);   // ROCOLA OS g2525: (XP) int a = (int)(enfoque * Math.Max(0f, Math.Min(1f, WallOpacity)) * 255f + .5f); if (a > 255) a = 255; else if (a < 0) a = 0; — (la 59, dudas_59) el letrerito de la portada se va mientras se ve la ficha (RocolaOs/RocolaOs.Dudas59b.cs)
            if (a <= 0) return;
            SetTexQuadA(focoQuad, x, y, x + bw, y + bh, focoU, focoV, ((uint)a << 24) | 0x00FFFFFFu);
            stars.DrawQuad(focoTex, focoQuad);
        }
        // Donde va el letrero: pegado al borde de abajo de la portada, por dentro.
        internal static float LetreroY(float y, float h, float alto) { return y + h - alto - Math.Max(3f, h * .04f); }
        private void DibujaFicha()
        {
            if (!fichaCuadro.Has || fichaTex == IntPtr.Zero || fichaCuadro.Bmp == null || fichaCuadro.Alpha <= 0.004f) return;
            int a = (int)(fichaCuadro.Alpha * Math.Max(0f, Math.Min(1f, WallOpacity)) * 255f + .5f); if (a > 255) a = 255;
            if (a <= 0) return;
            float x = fichaCuadro.X, y = fichaCuadro.Y;
            SetTexQuadA(fichaQuad, x, y, x + fichaCuadro.Bmp.Width, y + fichaCuadro.Bmp.Height, fichaU, fichaV, ((uint)a << 24) | 0x00FFFFFFu);
            stars.DrawQuad(fichaTex, fichaQuad);
        }
        private void SueltaPantallaViva()
        {
            RocolaOsVpaSuelta(); if (focoTex != IntPtr.Zero) { Tarjeta.Suelta(focoTex); focoTex = IntPtr.Zero; }   // ROCOLA OS g2052: (XP) if (focoTex != IntPtr.Zero) { Tarjeta.Suelta(focoTex); focoTex = IntPtr.Zero; } — (la 59, la pared y el disco) sus texturas se sueltan con las demas
            if (fichaTex != IntPtr.Zero) { Tarjeta.Suelta(fichaTex); fichaTex = IntPtr.Zero; }
            focoVer = fichaVer = -1; focoBw = focoBh = fichaBw = fichaBh = 0;
            enfoque = 0f; enfoqueX = float.NaN; enfoqueDe = null; haloR = -1f; relevoDesde = 0f;
        }
    }

    internal sealed partial class GpuStarfield
    {
        // PASAR DE PAGINA: el campo se corre 'dx' px, cada tamaño segun lo lejos que esta (el polvo menos, las
        // grandes mas: DerivaKind). Deja la deriva en [0, w), que es lo que espera BuildStarVerts.
        internal void Empuja(float dx, int w)
        {
            if (w <= 0 || float.IsNaN(dx) || float.IsInfinity(dx) || dx == 0f) return;
            for (int k = 0; k < 3; k++)
            {
                float v = (driftX[k] + dx * DerivaKind[k]) % w;
                if (v < 0f) v += w;
                if (v >= w) v = 0f;
                driftX[k] = v;
            }
        }
    }
#endif
}
