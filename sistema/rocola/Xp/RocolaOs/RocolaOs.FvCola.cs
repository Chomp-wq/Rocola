// (la 55, encargo FV1, 14-12-2026) LA COLA A LA VISTA DEL CLIENTE: F1, F2, F20 y F24 (AGENTS.md: F1-F9 del 9-12-2026, F20 y F24 del 10-12-2026).
// ESTO CAMBIA LO QUE SE VE: cada una es una funcion con su clave en rocola_os.txt, APAGADA DE FABRICA (vale al reabrir la rocola; su mando va en
// Ctrl+F3 -> Pantalla -> «La cola»); con todas apagadas la rocola sale igual que la base. Nada cambia en como se cobra ni en la cola.
//   F1  cola_aviso      AL PEDIR, el aviso de siempre (el «Pusiste ...» que sale arriba a la derecha) pasa a decir «Va en el lugar 4 · suena en unos 12 min»
//                       con la PORTADA del disco en vez de la palomita (lo que falta de la que suena mas la duracion de las de delante, lo mismo que ya
//                       calcula XP para su aviso: turnoSegs); «Tu canción suena ahora» si no habia nada, «Va siguiente · suena enseguida» si falta menos de 1 min.
//   F2  cola_fila       LA FILA EN PANTALLA: sobre la tarjeta «A CONTINUACION» de la franja de abajo (la de XP dice una sola cancion), las siguientes 3 de la
//                       cola, cada una con su portada chiquita, su titulo y cuanto falta («ya casi», «en ~4 min»). Solo se pinta si caben al menos dos renglones
//                       legibles (a 1024x768 caben dos; a 1280x1024, tres). En el reposo con musica no sale: ahi el panel de XP YA trae la fila de la cola con sus
//                       portadas y minutos (cola_doce).
//   F20 elige_todas     «PON TODAS TUS CANCIONES DE UNA VEZ»: cuando TERMINA una cancion y la cola queda vacia con creditos sin usar, la estrella lo dice EN GRANDE, al centro
//                       (la 66, 28-12-2026; el dueno: «El mensaje debe verse, que el cliente lo lea de ahuevo»). Solo se quita con VERDE (o ROJO), y no antes de 2,5 s;
//                       las flechas no hacen nada. Si nadie toca nada en 40 s se guarda, y vuelve a salir con el primer boton de quien se acerque. UNA vez leido no sale
//                       mas con esos creditos (la tanda acaba al llegar a 0). La moneda y SALTAR funcionan como siempre. No sale con el infinito, ni con el buscador abierto
//                       (sale al cerrarlo). Hasta la 65 era un letrero chico en la franja de abajo que casi nunca salia: la atraccion entraba en el mismo instante en
//                       que acababa la cancion (dura mas de los 40 s que espera sin botones). Ahora la atraccion lo espera.
//   F24 festejo_pedida  FESTEJAR AL MOMENTO: cuando EMPIEZA a sonar la cancion que pidio un cliente (no la de la casa, ni un video, ni la que arranco al pedirla:
//                       esa ya la dijo F1) sale el aviso «¡Tu canción ya suena!» con su portada y una fugaz dorada. Corto (el aviso de siempre, 2,8 s) y sin tapar
//                       lo que alguien elige: espera a que no haya buscador, ayuda ni ajustes y 2 s sin botones (hasta 20 s; si no, se queda sin festejo).
// COMO SE DIBUJA: F1 y F24 usan el aviso de XP (SuenaVivoGpu.cs: el mismo sitio, la misma entrada y salida) con la portada dibujada en su circulo (g1451);
// F2 es una tarjeta propia, horneada una vez por cambio en el latido (nunca por cuadro) y pintada como un cuadro de textura por la tarjeta
// (g1452 la sube, g1453 la pinta, g1454 la suelta). F20 es el globo de la estrella, como F18. Lo que se guarda: nada.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using SkiaSharp;
using Rocola.Nativo;

namespace Rocola
{
    // (para F18, «¿Necesitas ayuda?», y quien ponga otro aviso grande) «hay un aviso grande en pantalla»: F18 llama RocolaOsAvisoGrande.Pone("ayuda", true) al
    // sacarlo y Pone("ayuda", false) al quitarlo; F20 no sale mientras haya otro, y se apunta aqui como «elige_todas».
    internal static class RocolaOsAvisoGrande
    {
        private static volatile string[] quienes = new string[0];
        private static readonly object cj = new object();
        internal static void Pone(string quien, bool visible)
        {
            if (string.IsNullOrEmpty(quien)) return;
            lock (cj)
            {
                List<string> l = new List<string>(quienes);
                l.Remove(quien);
                if (visible) l.Add(quien);
                quienes = l.ToArray();
            }
        }
        internal static bool EnPantalla { get { return quienes.Length > 0; } }
        // ¿hay alguno que no sea «yo»? (sin pedir memoria: se llama en cada cuadro)
        internal static bool Otro(string yo)
        {
            string[] q = quienes;
            for (int i = 0; i < q.Length; i++) if (q[i] != yo) return true;
            return false;
        }
    }

    // una tarjeta propia (F2): lo que la tarjeta grafica sube y pinta; la hornea el latido (Form1) y la pinta el cuadro (GpuPanel)
    internal sealed class RocolaOsFvTarjeta
    {
        internal volatile bool Has;
        internal SKBitmap Bmp; internal int Ver;
        internal float X, Y;
        internal long Firma;                     // lo que se vio al hornearla
        internal float Alfa;                     // (la fila) el alfa de ahora, que sigue a lo que toca
    }

    internal static class RocolaOsFv
    {
        internal const string F1 = "cola_aviso", F2 = "cola_fila", F20 = "elige_todas", F24 = "festejo_pedida";
        internal static readonly RocolaOsFvTarjeta Fila = new RocolaOsFvTarjeta();
        internal static int TodasVeces;              // F20: cuantas veces salio en la sesion
        internal static bool Activa(string f) { return RocolaOs.Activo && RocolaOs.Encendida(f); }
        // las duraciones (el dueno las puede cambiar)
        internal const int TodasLeerMs = 2500;       // F20: antes de esto ningun boton lo quita
        internal const int TodasSolaMs = 40000;      // F20: sin nadie enfrente, cuanto se queda
        internal const int TodasDejaMs = 20000;      // F20: con alguien que toca botones pero no VERDE, cuanto espera desde el ultimo
        internal const int FestejoEsperaMs = 20000;  // F24: cuanto espera un momento en que nadie elija
        internal const int FestejoQuietoMs = 2000;   // F24: sin botones desde hace tanto
        internal const int FestejoArranqueMs = 15000; // F24: nada en los primeros segundos (el estado que vuelve de un apagon no es un pedido nuevo)

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = F1, DeFabrica = true,
                Que = "al pedir una cancion, el aviso dice «Va en el lugar N · suena en unos M min» y lleva la portada (F1, 9-12-2026)",
            });
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = F2, DeFabrica = true,
                Que = "las siguientes 3 de la cola con su portada chiquita sobre «A CONTINUACION», en la franja de abajo (F2, 9-12-2026)",
                Latido = f => f.RocolaOsFvFilaLatido(),
                AlCerrar = (f, r) => { if (Fila.Ver > 0) RocolaOs.Apunta(F2, "la fila se horneo " + Fila.Ver + " veces en la sesion"); },
            });
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = F20, DeFabrica = true,
                Que = "al terminar una cancion con creditos sin usar y la cola vacia, la estrella dice en grande que se pueden elegir todas de una vez (F20, 10 y 28-12-2026)",
                Latido = f => f.RocolaOsFvTodasLatido(),
                AlCerrar = (f, r) => { f.RocolaOsFvTodasOlvida(); if (TodasVeces > 0) RocolaOs.Apunta(F20, "el mensaje salio " + TodasVeces + " veces en la sesion"); },
            });
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = F24, DeFabrica = true,
                Que = "al empezar a sonar la cancion que pidio un cliente, «¡Tu canción ya suena!» con su portada (F24, 10-12-2026)",
                Latido = f => f.RocolaOsFvFestejoLatido(),
            });
        }
    }

    public partial class Form1
    {
        // ======================================================================================================
        //  F1 y F24: el aviso de XP con la portada
        // ======================================================================================================
        private SKBitmap rocolaOsFvPortada; private string rocolaOsFvPortadaTit;   // la portada del aviso que se va a hornear, y el titulo al que va
        private PlayItem rocolaOsFvInmediato;                                        // la que arranco al pedirla (F1 ya lo dijo: F24 no lo repite)

        // g1450 (AvisoPedido): el texto del aviso de una cancion recien pedida. Sin F1, el de XP (TextoPedido).
        private void RocolaOsTextoPedido(string tit, int puesto, double seg, bool yaSuena, PlayItem it, out string t, out string d)
        {
            rocolaOsFvPortada = null; rocolaOsFvPortadaTit = null;
            if (it != null && yaSuena) rocolaOsFvInmediato = it;
            bool video = it != null && it.IsVideo;
            if (it == null || video || !RocolaOsFv.Activa(RocolaOsFv.F1)) { TextoPedido(tit, puesto, seg, yaSuena, video, out t, out d); return; }
            string art; string tx; it.TituloArtista(out tx, out art); art = RocolaOsD59bArtista(it, art); if (RocolaOsD59b.Va) tit = RocolaOsNombreFila(it, tit);
            string cual = string.IsNullOrEmpty(tit) ? (art ?? "") : ("«" + tit + "»");   // (dos renglones: el aviso de XP no pasa de un 40 % de la pantalla de ancho)
            if (yaSuena) { t = "Tu canción suena ahora"; d = string.IsNullOrEmpty(tit) ? (art ?? "") : (cual + (string.IsNullOrEmpty(art) ? "" : " · " + art)); }
            else if (puesto <= 0) { t = "Va a la cola"; d = cual; }
            else
            {
                t = puesto == 1 ? "Va siguiente" : ("Va en el lugar " + puesto);
                d = seg < 0 ? cual : ((seg < 60 ? "Suena enseguida" : ("Suena en unos " + Math.Max(1, (int)((seg + 30) / 60)) + " min")) + " · " + cual);
            }
            rocolaOsFvPortada = it.Disc != null ? LoadCoverAsync(it.Disc) : null;
            rocolaOsFvPortadaTit = t;
        }

        // g1451 (HorneaAviso): con una portada apuntada para este aviso, se pinta en el sitio del icono, encima de lo que ya dibujo XP
        private SKBitmap rocolaOsAvisoPortada;
        private void RocolaOsAvisoSobre(SKBitmap bmp, string tit)
        {
            SKBitmap c = rocolaOsFvPortada; string pt = rocolaOsFvPortadaTit;
            rocolaOsFvPortada = null; rocolaOsFvPortadaTit = null;
            if (c == null || pt == null || bmp == null || !string.Equals(tit, pt, StringComparison.Ordinal)) return;
            rocolaOsAvisoPortada = c;   // (la 59) si el aviso se vuelve a hornear para la esquina, con la misma portada
            try
            {
                float w = bmp.Width, h = bmp.Height;
                RectangleF caja = new RectangleF(AvisoAire, AvisoAire, w - 2 * AvisoAire - .5f, h - 2 * AvisoAire - .5f);
                float lado = Math.Min(44f, caja.Height - 22f);
                SKRect ri = SKRect.Create(caja.X + 16f, caja.Y + (caja.Height - lado) * .5f - 1f, lado, lado);
                ri.Inflate(1.5f, 1.5f);   // tapa del todo el circulo y su aro
                float lado2 = Math.Min(c.Width, c.Height);   // el centro cuadrado de la portada
                SKRect src = SKRect.Create((c.Width - lado2) * .5f, (c.Height - lado2) * .5f, lado2, lado2);
                using (SKCanvas g = new SKCanvas(bmp))
                using (SKRoundRect rr = new SKRoundRect(ri, 8f, 8f))
                {
                    g.Save();
                    g.ClipRoundRect(rr, SKClipOperation.Intersect, true);
                    Imagenes.Pinta(g, c, src, ri, Filtro.Bilineal);
                    g.Restore();
                    using (SKPaint borde = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.5f, Color = Color.FromArgb(235, 235, 245, 255).Sk() })
                        g.DrawRoundRect(rr, borde);
                }
            }
            catch (Exception ex) { RocolaOs.Falla("cola_aviso", "pintar la portada del aviso", ex); }
        }

        // ---------- F24 ----------
        private PlayItem rocolaOsFvVisto, rocolaOsFvFestejo; private bool rocolaOsFvVistoListo; private int rocolaOsFvFestejoDesde, rocolaOsFvInicio;
        internal void RocolaOsFvFestejoLatido()
        {
            if (rocolaOsFvInicio == 0) { rocolaOsFvInicio = Environment.TickCount; if (rocolaOsFvInicio == 0) rocolaOsFvInicio = 1; }
            PlayItem np = nowPlaying;
            if (!ReferenceEquals(np, rocolaOsFvVisto))
            {
                rocolaOsFvVisto = np;
                rocolaOsFvFestejo = null;
                if (np != null && rocolaOsFvVistoListo && !np.IsVideo && !RocolaOsCasaReg.Es(np) && !RocolaOsInfEs(np) && !ReferenceEquals(np, rocolaOsFvInmediato)
                    && unchecked(Environment.TickCount - rocolaOsFvInicio) >= RocolaOsFv.FestejoArranqueMs)
                { rocolaOsFvFestejo = np; rocolaOsFvFestejoDesde = Environment.TickCount; }
            }
            rocolaOsFvVistoListo = true;
            PlayItem it = rocolaOsFvFestejo;
            if (it == null) return;
            if (!ReferenceEquals(it, nowPlaying) || unchecked(Environment.TickCount - rocolaOsFvFestejoDesde) > RocolaOsFv.FestejoEsperaMs) { rocolaOsFvFestejo = null; return; }
            if (!RocolaOsFvNadieElige(RocolaOsFv.FestejoQuietoMs) || RocolaOsAvisoGrande.EnPantalla) return;   // espera su momento (hasta 20 s)
            rocolaOsFvFestejo = null;
            try
            {
                string tit, art; it.TituloArtista(out tit, out art); tit = RocolaOsNombreFila(it, TituloSinPista(tit)); art = RocolaOsD59bArtista(it, art);
                const string titulo = "¡Tu canción ya suena!";
                PreparaAvisoPropio(TipoAviso.Novedad, titulo, string.IsNullOrEmpty(tit) ? (art ?? "") : ("«" + tit + "»" + (string.IsNullOrEmpty(art) ? "" : " · " + art)));
                rocolaOsFvPortada = it.Disc != null ? LoadCoverAsync(it.Disc) : null; rocolaOsFvPortadaTit = titulo;
                ShowToast(titulo, Color.FromArgb(40, 165, 90));
                if (RocolaOsViva.Festejo) RocolaOsVs.FestejoT0 = Environment.TickCount64;
                FestejaEnElCielo();   // y la fugaz dorada de siempre (con la calma de los efectos)
            }
            catch (Exception ex) { RocolaOs.Falla("festejo_pedida", "sacar el festejo", ex); }
        }

        // «nadie esta eligiendo»: sin buscador, ayuda, ajustes, atraccion ni video, y sin botones desde hace 'quietoMs'. Tambien deja pasar solo con la tarjeta dibujando
        // y los avisos claros (el aviso se hornea ahi).
        private bool RocolaOsFvNadieElige(int quietoMs)
        {
            if (!AvisoClaro() || searchOpen || configMode || ajustesAbiertos || attractOn || videoOn || AsistenteVisible) return false;
            return (DateTime.Now - lastInput).TotalMilliseconds >= quietoMs;
        }

        // ======================================================================================================
        //  F2: la fila sobre «A CONTINUACION»
        // ======================================================================================================
        private readonly SKBitmap[] rocolaOsFvCov = new SKBitmap[3];
        internal void RocolaOsFvFilaLatido()
        {
            RocolaOsFvTarjeta t = RocolaOsFv.Fila;
            if (nowPlaying == null || queue.Count == 0 || !gpuEnabled || gpuPanel == null || videoOn || attractOn) { t.Has = false; return; }
            Rectangle box = CajaSiguienteCompacto();
            if (box.IsEmpty) { t.Has = false; return; }
            // (VIS2, 15-12-2026: «cuida los espacios, nada debe estar muy junto») la tarjeta de la fila sube hasta 14 px sobre la de «A CONTINUACION» (sin pisar la pared: se queda a 2 px de
            // la rejilla) para darle aire a las tres; tapa la de XP por completo
            int sube = Math.Max(0, Math.Min(14, box.Y - (albumView != null ? albumView.Bounds.Bottom : box.Y - 14) - 2));
            // (la 59) un pelo mas abajo para no pegarse a la raya de arriba, y acaba antes de las barras de avance (no las tapa)
            box = new Rectangle(box.X, box.Y - sube + Math.Min(2, sube), box.Width, box.Height + sube - Math.Min(2, sube) - 1);
            int filas = Math.Min(3, queue.Count);
            // con tres, menos aire entre renglones para que el nombre se lea
            int padV = filas == 3 ? 4 : 7, entre = filas == 3 ? 1 : 3;
            int rh = (box.Height - 2 * padV) / Math.Max(1, filas);
            while (filas > 0 && rh < 19) { filas--; if (filas > 0) rh = (box.Height - 2 * padV) / filas; }
            if (filas == 0) { t.Has = false; return; }
            // lo que se ve, en un numero (sin armar textos en cada latido): si no cambia, no se hornea otra vez
            long h = 17;
            h = h * 31 + box.X; h = h * 31 + box.Y; h = h * 31 + box.Width; h = h * 31 + box.Height; h = h * 31 + filas; h = h * 31 + sube;
            SKBitmap[] cov = rocolaOsFvCov;
            cov[0] = cov[1] = cov[2] = null;
            for (int i = 0; i < filas; i++)
            {
                PlayItem q = queue[i];
                cov[i] = q != null && q.Disc != null ? LoadCoverAsync(q.Disc) : null;
                h = h * 31 + (q != null ? q.PathKey().GetHashCode() : 0);
                h = h * 31 + (cov[i] != null ? RuntimeHelpers.GetHashCode(cov[i]) : 0);
                h = h * 31 + EsperaDePuesto(i + 1);
            }
            if (t.Has && t.Firma == h) return;
            string fam = lblToast.Font.Familia;
            SKBitmap bmp = Mapas.Nuevo(box.Width, box.Height);
            using (SKCanvas g = new SKCanvas(bmp))
            {
                g.Clear(Color.Transparent.Sk());
                AjusteLetra aj = AjusteLetra.SuaveAjustada;
                RectangleF todo = new RectangleF(0, 0, box.Width - .5f, box.Height - .5f);
                using (SKPath p = RutaRedonda(todo, Math.Min(12f, box.Height / 3f)))
                {
                    using (SKPaint fondo = new SKPaint { Color = Color.FromArgb(255, 11, 19, 38).Sk() }) Pixel.Rellena(g, p, fondo, true);
                    using (SKPaint borde = new SKPaint { Color = Color.FromArgb(150, 110, 160, 230).Sk(), StrokeWidth = 1f }) Pixel.Traza(g, p, borde, true);
                }
                float pxT = Math.Max(10f, Math.Min(16f, rh * (filas == 3 ? .68f : .6f))), pxM = Math.Max(9f, Math.Min(13f, rh * (filas == 3 ? .56f : .5f)));
                using (Rocola.Nativo.Letra fT = Rocola.Nativo.Letra.EnPixeles(Letras.SinRemates, pxT, true))
                using (Rocola.Nativo.Letra fM = Rocola.Nativo.Letra.EnPixeles(Letras.SinRemates, pxM, true))
                using (SKPaint blanco = new SKPaint { Color = Color.FromArgb(240, 245, 255).Sk() })
                using (SKPaint azul = new SKPaint { Color = Color.FromArgb(150, 205, 255).Sk() })
                using (SKPaint cartulina = new SKPaint { Color = Color.FromArgb(70, 120, 90).Sk() })
                {
                    FormatoTexto fc = new FormatoTexto(FormatoTexto.TipograficoCompartido); fc.Banderas |= BanderasTexto.SinPartir; fc.Corte = CorteTexto.Nada;
                    fc.Horizontal = Alinea.Cerca; fc.Vertical = Alinea.Centro;
                    FormatoTexto fd = new FormatoTexto(FormatoTexto.TipograficoCompartido); fd.Banderas |= BanderasTexto.SinPartir; fd.Corte = CorteTexto.Nada;
                    fd.Horizontal = Alinea.Lejos; fd.Vertical = Alinea.Centro;
                    float y0 = padV + (box.Height - 2f * padV - filas * rh) * .5f;
                    for (int i = 0; i < filas; i++)
                    {
                        PlayItem q = queue[i]; if (q == null) continue;
                        float y = y0 + i * rh, lado = rh - entre - 1f, x = 12f;
                        SKRect rc = SKRect.Create(x, y + (rh - lado) * .5f, lado, lado);
                        SKBitmap c = cov[i];
                        if (c != null)
                        {
                            float l2 = Math.Min(c.Width, c.Height);
                            using (SKRoundRect rr = new SKRoundRect(rc, 3f, 3f))
                            {
                                g.Save(); g.ClipRoundRect(rr, SKClipOperation.Intersect, true);
                                Imagenes.Pinta(g, c, SKRect.Create((c.Width - l2) * .5f, (c.Height - l2) * .5f, l2, l2), rc, Filtro.Bilineal);
                                g.Restore();
                            }
                        }
                        else Pixel.Rellena(g, new RectangleF(rc.Left, rc.Top, rc.Width, rc.Height), cartulina, true);
                        string tit, art; q.TituloArtista(out tit, out art); tit = RocolaOsNombreFila(q, TituloSinPista(tit));
                        int mn = EsperaDePuesto(i + 1);
                        string tiempo = mn < 0 ? "" : (mn == 0 ? "ya casi" : ("en ~" + mn + " min"));
                        if (box.Width < 300) tiempo = "";   // (en una franja estrecha, el titulo primero)
                        float anchoT = tiempo.Length == 0 ? 0f : TextoGdiPlus.Mide(tiempo, fM, aj, SizeF.Empty, null).Width + 4f;
                        float xt = rc.Right + 10f, wt = Math.Max(20f, box.Width - xt - anchoT - (anchoT > 0 ? 22f : 14f));
                        TextoGdiPlus.Escribe(g, RecortaLejos(aj, tit ?? "", fT, wt - 1f), fT, aj, blanco, new RectangleF(xt, y, wt, rh), fc);
                        if (tiempo.Length > 0) TextoGdiPlus.Escribe(g, tiempo, fM, aj, azul, new RectangleF(box.Width - anchoT - 14f, y, anchoT, rh), fd);
                    }
                }
            }
            if (t.Bmp != null) t.Bmp.Dispose();
            t.Bmp = bmp; t.Ver++; t.X = box.X; t.Y = box.Y; t.Firma = h; t.Has = true;
        }

        // cada cuadro (GpuPanel): ¿se ve la fila? Solo con la franja de abajo a la vista (la pared y el disco), con algo sonando y en la cola
        internal bool RocolaOsFvFilaSigue()
        {
            return nowPlaying != null && queue.Count > 0 && (!searchOpen || RocolaOsD59b.Va) && !configMode && !ajustesAbiertos && !attractOn && !videoOn;
        }

        // el mando de Ctrl+F3 -> Pantalla -> «La cola» (RocolaOs.UnicaFv.cs)
        private UnicaTarjeta[] UnicaFvTarjetas()
        {
            return new[]
            {
                UnicaTarjeta.Nueva("LA COLA A LA VISTA", unicaCVerde2, 0,
                    UnicaB.Funcion("Aviso al pedir, con la portada", "«Va en el lugar 4 · suena en unos 12 min», con la portada.", RocolaOsFv.F1, nuevo: true),
                    UnicaB.Funcion("Las siguientes 3 con su portada", "Sobre «A continuación», en la franja de abajo.", RocolaOsFv.F2, nuevo: true),
                    UnicaB.Funcion("Elige todas de una vez", "Si sobran créditos al acabar una canción, la estrella lo explica en grande.", RocolaOsFv.F20, nuevo: true),
                    UnicaB.Funcion("¡Tu canción ya suena!", "Un festejo corto cuando empieza la que pidieron.", RocolaOsFv.F24, nuevo: true)),
                UnicaTarjetaPantalla55(),   // (la 55, pantalla) F31, F32 y F33: sus interruptores, a la derecha (RocolaOs.Pantalla55.cs)
            };
        }
    }

    // la tarjeta grafica: sube, pinta y suelta las dos tarjetas (g1452, g1453, g1454)
    internal sealed partial class GpuPanel
    {
        private IntPtr fvTexF; private int fvVerF = -1, fvBwF, fvBhF; private float fvUF = 1f, fvVF = 1f;
        private readonly Tarjeta.Vtx[] fvQuad = new Tarjeta.Vtx[6];

        internal void RocolaOsFvPrepara()
        {
            if (!RocolaOs.Activo) return;
            RocolaOsFvTarjeta f = RocolaOsFv.Fila;
            if (f.Has && f.Bmp != null && (f.Ver != fvVerF || fvTexF == IntPtr.Zero)) { fvTexF = Upload(fvTexF, ref fvBwF, ref fvBhF, f.Bmp, out fvUF, out fvVF); fvVerF = f.Ver; }
            RocolaOsFv3Prepara();   // (la 55, FV3, F6) la guia de la atraccion
            RocolaOsLetrasPrepara();   // (la 59) la reja de «ir a una letra» (RocolaOs.UsoLetras.cs)
        }

        private void FvCaja(IntPtr tex, RocolaOsFvTarjeta t, float u, float v, float alfa)
        {
            int a = (int)(alfa * 255f + .5f); if (a > 255) a = 255;
            if (a <= 0 || tex == IntPtr.Zero || t.Bmp == null) return;
            SetTexQuadA(fvQuad, t.X, t.Y, t.X + t.Bmp.Width, t.Y + t.Bmp.Height, u, v, ((uint)a << 24) | 0x00FFFFFFu);
            stars.DrawQuad(tex, fvQuad);
        }

        internal void RocolaOsFvPinta()
        {
            if (!RocolaOs.Activo) return;
            RocolaOsVvPinta();   // (la 59) la moneda que da vueltas, «ya casi» y la ola del festejo (RocolaOs.VivaSuPinta.cs)
            Form1 f = RocolaOs.LaRocola; if (f == null) return;
            RocolaOsFvTarjeta fi = RocolaOsFv.Fila;
            if (fi.Has && fvTexF != IntPtr.Zero)
            {
                float objetivo = f.RocolaOsFvFilaSigue() ? 1f - idleBlend : 0f;
                fi.Alfa += (objetivo - fi.Alfa) * .3f;
                if (Math.Abs(objetivo - fi.Alfa) < .01f) fi.Alfa = objetivo;
                FvCaja(fvTexF, fi, fvUF, fvVF, fi.Alfa);
            }
            RocolaOsFv3Pinta();   // (la 55, FV3, F6) la guia de la atraccion
            RocolaOsLetrasPintaGpu(f);   // (la 59) la reja de «ir a una letra»
        }

        internal void RocolaOsFvSuelta()
        {
            if (fvTexF != IntPtr.Zero) { Tarjeta.Suelta(fvTexF); fvTexF = IntPtr.Zero; }
            fvVerF = -1; fvBwF = fvBhF = 0;
            RocolaOsFv3Suelta();   // (la 55, FV3, F6)
            RocolaOsLetrasSuelta();   // (la 59)
        }
    }
}
