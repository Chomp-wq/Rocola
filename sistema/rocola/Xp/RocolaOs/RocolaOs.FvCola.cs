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
//   F20 elige_todas     «ELIGE TODAS DE UNA VEZ»: cuando TERMINA una cancion y la cola queda vacia con creditos sin usar, en la franja de abajo (vacia en ese
//                       momento) sale un letrero que dice cuantos creditos quedan y que las canciones se forman solas y suenan una tras otra. UNA sola vez por
//                       tanda de creditos (la tanda acaba al llegar a 0); se quita al abrir el buscador, la ayuda o Ctrl+F3, al poner una cancion, o a los 15 s;
//                       no sale con otro aviso grande a la vista (RocolaOsAvisoGrande: F18 se apunta ahi) ni en la atraccion.
//                       (la 66, 28-12-2026) EN EL BAR CASI NUNCA SALIA: la cancion dura mas de los 40 s que la atraccion espera sin botones, asi que la atraccion
//                       entraba en el mismo instante en que acababa. Ahora la atraccion lo espera; cuenta como visto solo si alguien toco un boton y siguio a la
//                       vista 4 s mas; si no habia nadie (o se abrio algo encima), vuelve a salir con el primer boton de quien se acerque; y los botones de
//                       moverse ya no lo quitan (la franja de abajo esta vacia: no estorba). Letra mas grande.
//   F24 festejo_pedida  FESTEJAR AL MOMENTO: cuando EMPIEZA a sonar la cancion que pidio un cliente (no la de la casa, ni un video, ni la que arranco al pedirla:
//                       esa ya la dijo F1) sale el aviso «¡Tu canción ya suena!» con su portada y una fugaz dorada. Corto (el aviso de siempre, 2,8 s) y sin tapar
//                       lo que alguien elige: espera a que no haya buscador, ayuda ni ajustes y 2 s sin botones (hasta 20 s; si no, se queda sin festejo).
// COMO SE DIBUJA: F1 y F24 usan el aviso de XP (SuenaVivoGpu.cs: el mismo sitio, la misma entrada y salida) con la portada dibujada en su circulo (g1451);
// F2 y F20 son dos tarjetas propias, horneadas una vez por cambio en el latido (nunca por cuadro) y pintadas como un cuadro de textura por la tarjeta
// (g1452 las sube, g1453 las pinta, g1454 las suelta). Lo que se guarda: nada.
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

    // una tarjeta propia (F2, F20): lo que la tarjeta grafica sube y pinta; la hornea el latido (Form1) y la pinta el cuadro (GpuPanel)
    internal sealed class RocolaOsFvTarjeta
    {
        internal volatile bool Has;
        internal SKBitmap Bmp; internal int Ver;
        internal float X, Y;
        internal double Desde, Salida = -1;     // el reloj del panel (GpuPanel.AhoraMs)
        internal int Tick;                       // Environment.TickCount al sacarla
        internal DateTime Entrada;               // lastInput al sacarla: un boton despues la quita
        internal long Firma;                     // lo que se vio al hornearla
        internal float Alfa;                     // (la fila) el alfa de ahora, que sigue a lo que toca
    }

    internal static class RocolaOsFv
    {
        internal const string F1 = "cola_aviso", F2 = "cola_fila", F20 = "elige_todas", F24 = "festejo_pedida";
        internal static readonly RocolaOsFvTarjeta Fila = new RocolaOsFvTarjeta(), Todas = new RocolaOsFvTarjeta();
        internal static bool Activa(string f) { return RocolaOs.Activo && RocolaOs.Encendida(f); }
        // las duraciones (el dueno las puede cambiar)
        internal const double EntraMs = 250, SaleMs = 250;
        internal const int TodasMs = 15000;          // F20: cuanto se queda (desde que sale, o desde el primer boton de quien este enfrente)
        internal const int TodasLeidoMs = 4000;      // F20: con alguien enfrente este rato, ya lo leyo: no vuelve a salir con estos creditos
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
                Que = "al terminar una cancion con creditos sin usar y la cola vacia, un letrero explica que se pueden elegir todas de una vez (F20, 10-12-2026)",
                Latido = f => f.RocolaOsFvTodasLatido(),
                AlCerrar = (f, r) => { if (Todas.Ver > 0) RocolaOs.Apunta(F20, "el letrero salio " + Todas.Ver + " veces en la sesion"); },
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
        //  F20: el letrero de «elige todas de una vez»
        // ======================================================================================================
        private bool rocolaOsFvSono, rocolaOsFvTanda;                // sonaba en el latido de antes; con estos creditos ya lo leyo alguien
        private bool rocolaOsFvPend; private DateTime rocolaOsFvPendDesde;   // falta que alguien lo lea: sale con un boton posterior a esa hora
        private bool rocolaOsFvSalio; private volatile int rocolaOsFvDedo;   // el letrero esta (o estaba) puesto; Environment.TickCount del primer boton con el puesto (0 = ninguno)
        private int rocolaOsFvTodasTick;                              // el ultimo latido de esto
        internal void RocolaOsFvTodasLatido()
        {
            RocolaOsFvTarjeta t = RocolaOsFv.Todas;
            bool sono = nowPlaying != null, libre = !sono && queue.Count == 0 && credits > 0 && !RocolaOsInfEncendido;   // (con el infinito nunca queda en silencio: entre cancion y cancion no sale)
            int ahora = Environment.TickCount; if (ahora == 0) ahora = 1;
            rocolaOsFvTodasTick = ahora;
            if (credits <= 0) { rocolaOsFvTanda = false; rocolaOsFvPend = false; }   // la tanda acaba con el ultimo credito
            if (rocolaOsFvSalio)
            {
                if (rocolaOsFvDedo == 0 && lastInput > t.Entrada) rocolaOsFvDedo = ahora;
                if (!t.Has)   // se quito: ¿lo leyo alguien?
                {
                    rocolaOsFvSalio = false;
                    bool leido = rocolaOsFvDedo != 0 && unchecked(ahora - rocolaOsFvDedo) >= RocolaOsFv.TodasLeidoMs;
                    if (leido) rocolaOsFvTanda = true;
                    else if (libre) { rocolaOsFvPend = true; rocolaOsFvPendDesde = lastInput; }
                    RocolaOs.Apunta("elige_todas", leido ? "alguien lo tuvo a la vista: no vuelve a salir con estos creditos"
                        : "se quito sin que nadie lo leyera" + (libre ? ": vuelve a salir con el primer boton" : ""));
                }
                else if (t.Salida < 0 && libre && t.Firma != credits) RocolaOsFvTodasHornea(t);   // cayo otra moneda: el numero de ahora
            }
            if (rocolaOsFvSono && libre && !rocolaOsFvTanda) { rocolaOsFvPend = true; rocolaOsFvPendDesde = DateTime.MinValue; }   // acaba de terminar la ultima
            else if (!libre) rocolaOsFvPend = false;
            rocolaOsFvSono = sono;
            if (!rocolaOsFvPend || rocolaOsFvTanda || t.Has || lastInput <= rocolaOsFvPendDesde || !RocolaOsFvTodasCabe()) return;
            try
            {
                rocolaOsFvPend = false;
                if (!RocolaOsFvTodasHornea(t)) return;
                rocolaOsFvDedo = 0; rocolaOsFvSalio = true;
                t.Desde = GpuPanel.AhoraMs(); t.Salida = -1; t.Tick = ahora; t.Entrada = lastInput; t.Has = true;
                RocolaOsAvisoGrande.Pone("elige_todas", true);
                RocolaOs.Apunta("elige_todas", "sale el letrero (" + credits + " creditos sin usar" + (rocolaOsFvPendDesde == DateTime.MinValue ? ", acaba de terminar la cancion)" : ", alguien se acerco)"));
            }
            catch (Exception ex) { RocolaOs.Falla("elige_todas", "sacar el letrero", ex); }
        }

        // nada encima de la franja: sin buscador, ayuda, ajustes, atraccion, video ni la reja de las letras
        private bool RocolaOsFvTodasCabe()
        {
            return AvisoClaro() && !searchOpen && !configMode && !ajustesAbiertos && !attractOn && !videoOn && !AsistenteVisible && !rocolaOsLetrasOn
                && !RocolaOsAvisoGrande.Otro("elige_todas");
        }

        // (g1885, RocolaOsUsoAtraccionSecs) la atraccion espera a que el letrero salga y se vaya. Con topes: si el latido o la tarjeta se pararan, entra igual.
        private bool RocolaOsFvTodasEspera()
        {
            if (nowPlaying != null || queue.Count > 0 || credits <= 0 || RocolaOsInfEncendido || !RocolaOsFv.Activa(RocolaOsFv.F20)) return false;
            int ahora = Environment.TickCount;
            if (RocolaOsFv.Todas.Has) return unchecked(ahora - RocolaOsFv.Todas.Tick) < 3 * RocolaOsFv.TodasMs;
            return rocolaOsFvSono && !rocolaOsFvTanda && RocolaOsFvTodasCabe() && unchecked(ahora - rocolaOsFvTodasTick) < 3000;
        }

        private static Rocola.Nativo.Letra rocolaOsFvTodasTit, rocolaOsFvTodasDet; private static string rocolaOsFvTodasFamilia;
        // dibuja el letrero con los creditos de ahora y le pone su sitio; false = no cabe
        private bool RocolaOsFvTodasHornea(RocolaOsFvTarjeta t)
        {
            if (lblNowTop == null || lblNow == null || pastCola == null || gpuPanel == null) return false;
            string fam = lblToast.Font.Familia;
            if (rocolaOsFvTodasTit == null || rocolaOsFvTodasFamilia != fam)
            {
                rocolaOsFvTodasTit = Rocola.Nativo.Letra.EnPuntos(fam, 21f, true); rocolaOsFvTodasDet = Rocola.Nativo.Letra.EnPuntos(fam, 15f, true); rocolaOsFvTodasFamilia = fam;
            }
            string titulo = credits == 1 ? "Te queda 1 crédito" : ("Te quedan " + credits + " créditos");
            string detalle = "Elige todas tus canciones de una vez: se forman solas y suenan una tras otra";
            int x0 = miniCube != null ? miniCube.Left : 18, x1 = pastCola.Left - 14;
            int libre = x1 - x0;
            if (libre < 280) return false;                             // no cabe (una pantalla muy estrecha): sin letrero
            // (VIS2, 15-12-2026: «procura una buena distribucion») el letrero con su propio aire: 15 px arriba y abajo, 22 a la izquierda, 18 entre el numero y el texto,
            // 6 entre los dos renglones y 26 a la derecha; sube lo que haga falta para no quedar pegado a la barra de la cancion
            const int padX = 18, padY = 9, dIcono = 60, entreIc = 18, entreRen = 2, padDer = 20;   // (la 66) letra mas grande en el mismo alto
            Rocola.Nativo.Letra fDet = rocolaOsFvTodasDet, fDetMenor = null;
            int textoLibre = libre - padX - dIcono - entreIc - padDer;
            foreach (float pt in new[] { 14f, 13f, 12f })
            {
                if (AnchoTexto(detalle, fDet) <= textoLibre) break;
                if (fDetMenor != null) fDetMenor.Dispose();
                fDet = fDetMenor = Rocola.Nativo.Letra.EnPuntos(fam, pt, true);
            }
            if (AnchoTexto(detalle, fDet) > textoLibre)   // ni asi: el mismo mensaje, mas corto, con la letra de siempre
            {
                detalle = "Elige todas de una vez: se forman solas y suenan una tras otra";
                if (fDetMenor != null) { fDetMenor.Dispose(); fDetMenor = null; }
                fDet = rocolaOsFvTodasDet;
                foreach (float pt in new[] { 13f, 12f, 10.5f })
                {
                    if (AnchoTexto(detalle, fDet) <= textoLibre) break;
                    if (fDetMenor != null) fDetMenor.Dispose();
                    fDet = fDetMenor = Rocola.Nativo.Letra.EnPuntos(fam, pt, true);
                }
            }
            AjusteLetra aj = AjusteLetra.SuaveAjustada;
            SizeF mT = TextoGdiPlus.Mide(titulo, rocolaOsFvTodasTit, aj, SizeF.Empty, null), mD = TextoGdiPlus.Mide(detalle, fDet, aj, SizeF.Empty, null);
            int anchoTxt = (int)Math.Ceiling(Math.Max(mT.Width, mD.Width)) + 4;
            int ancho = Math.Min(libre, Math.Max(320, padX + dIcono + entreIc + anchoTxt + padDer));
            int alto = Math.Max(dIcono + 2 * padY - 4, (int)Math.Ceiling(mT.Height) + entreRen + (int)Math.Ceiling(mD.Height) + 2 * padY);
            // (la 59) con textos_59 la nota de abajo tiene dos renglones: el letrero los tapa enteros (sin 0:00 ni barra, no hay que subirlo)
            if (RocolaOsVista59.Textos) alto = Math.Max(alto, 2 * (lblNow.Top + lblNow.Height + 18 - (lblNowTop.Top + lblNow.Top + lblNow.Height) / 2)) + 4;   // (la 66: 4 mas, todos hacia abajo: asomaban las colas de «aprieta»)
            Size tam = new Size(ancho, alto);
            SKBitmap bmp = Mapas.Nuevo(tam.Width, tam.Height);
            {
                RectangleF caja = new RectangleF(1f, 1f, tam.Width - 2.5f, tam.Height - 2.5f);
                Color col = ColorAviso(TipoAviso.Novedad);
                using (SKCanvas g = new SKCanvas(bmp))
                using (SKPath p = RutaRedonda(caja, RadioAviso(tam.Height)))
                using (SKPaint opaco = new SKPaint { Color = Color.FromArgb(255, 12, 24, 52).Sk() })   // (el fondo SIN transparencia: la tarjeta tapa del todo lo que dice la franja de XP: «Nada reproduciendose»)
                using (SKPaint borde = new SKPaint { Color = Color.FromArgb(235, col).Sk(), StrokeWidth = 2f })
                using (Rocola.Nativo.Letra fn = Rocola.Nativo.Letra.EnPixeles(fam, Math.Max(14f, dIcono * .56f), true))
                using (SKPaint fondoIc = new SKPaint { Color = FondoAviso(TipoAviso.Novedad).Sk() })
                using (SKPaint plumaIc = new SKPaint { Color = col.Sk(), StrokeWidth = 2f })
                using (SKPaint blanco = new SKPaint { Color = Color.White.Sk() })
                using (SKPaint lila = new SKPaint { Color = Color.FromArgb(225, 205, 220, 255).Sk() })
                {
                    Pixel.Rellena(g, p, opaco, true); Pixel.Traza(g, p, borde, true);
                    // en el circulo del icono, el numero de creditos (en vez de la nota musical)
                    RectangleF ri = new RectangleF(padX, (tam.Height - dIcono) * .5f, dIcono, dIcono);
                    RectangleF disco = ri; disco.Inflate(.5f, .5f);
                    Pixel.RellenaOvalo(g, disco, fondoIc, true); Pixel.TrazaOvalo(g, ri, plumaIc, true);
                    FormatoTexto fc = new FormatoTexto(); fc.Horizontal = Alinea.Centro; fc.Vertical = Alinea.Centro; fc.Banderas = BanderasTexto.SinPartir;
                    TextoGdiPlus.Escribe(g, credits.ToString(), fn, aj, blanco, ri, fc);
                    FormatoTexto ft = new FormatoTexto(); ft.Horizontal = Alinea.Cerca; ft.Vertical = Alinea.Cerca; ft.Banderas = BanderasTexto.SinPartir; ft.Corte = CorteTexto.Nada;
                    float tx = padX + dIcono + entreIc, ty = (tam.Height - (mT.Height + entreRen + mD.Height)) * .5f;
                    TextoGdiPlus.Escribe(g, titulo, rocolaOsFvTodasTit, aj, blanco, new RectangleF(tx, ty, tam.Width - tx - 6, mT.Height + 2), ft);
                    TextoGdiPlus.Escribe(g, detalle, fDet, aj, lila, new RectangleF(tx, ty + mT.Height + entreRen, tam.Width - tx - 6, mD.Height + 2), ft);
                }
            }
            if (fDetMenor != null) fDetMenor.Dispose();
            if (t.Bmp != null) t.Bmp.Dispose();
            t.Bmp = bmp; t.Ver++;
            int yMed = (lblNowTop.Top + lblNow.Top + lblNow.Height) / 2;
            t.X = x0; t.Y = Math.Max(0, Math.Min(yMed - tam.Height / 2 + (RocolaOsVista59.Textos ? 2 : 0), (progress != null && !RocolaOsVista59.Textos ? progress.Top : int.MaxValue / 2) - 14 - tam.Height));   // (sube lo que haga falta para no quedar pegado a la barra)
            t.Firma = credits;
            return true;
        }

        // cada cuadro (GpuPanel): ¿sigue el letrero? Con el buscador, la ayuda, Ctrl+F3, la atraccion, un video, una cancion o algo en la cola, sin creditos o a los 15 s
        // (de que salio, o del primer boton), no. Moverse con las flechas no lo quita.
        internal bool RocolaOsFvTodasSigue()
        {
            RocolaOsFvTarjeta t = RocolaOsFv.Todas;
            if (!t.Has) return false;
            int dedo = rocolaOsFvDedo;
            bool sigue = nowPlaying == null && queue.Count == 0 && credits > 0 && RocolaOsFvTodasCabe()
                && unchecked(Environment.TickCount - (dedo != 0 ? dedo : t.Tick)) < RocolaOsFv.TodasMs;
            if (!sigue) RocolaOsAvisoGrande.Pone("elige_todas", false);   // (ya se esta quitando)
            return sigue;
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
                    UnicaB.Funcion("Elige todas de una vez", "Al acabar una canción con créditos, explica que se forman solas.", RocolaOsFv.F20, nuevo: true),
                    UnicaB.Funcion("¡Tu canción ya suena!", "Un festejo corto cuando empieza la que pidieron.", RocolaOsFv.F24, nuevo: true)),
                UnicaTarjetaPantalla55(),   // (la 55, pantalla) F31, F32 y F33: sus interruptores, a la derecha (RocolaOs.Pantalla55.cs)
            };
        }
    }

    // la tarjeta grafica: sube, pinta y suelta las dos tarjetas (g1452, g1453, g1454)
    internal sealed partial class GpuPanel
    {
        private IntPtr fvTexF, fvTexT; private int fvVerF = -1, fvVerT = -1, fvBwF, fvBhF, fvBwT, fvBhT; private float fvUF = 1f, fvVF = 1f, fvUT = 1f, fvVT = 1f;
        private readonly Tarjeta.Vtx[] fvQuad = new Tarjeta.Vtx[6];

        internal void RocolaOsFvPrepara()
        {
            if (!RocolaOs.Activo) return;
            RocolaOsFvTarjeta f = RocolaOsFv.Fila, t = RocolaOsFv.Todas;
            if (f.Has && f.Bmp != null && (f.Ver != fvVerF || fvTexF == IntPtr.Zero)) { fvTexF = Upload(fvTexF, ref fvBwF, ref fvBhF, f.Bmp, out fvUF, out fvVF); fvVerF = f.Ver; }
            if (t.Has && t.Bmp != null && (t.Ver != fvVerT || fvTexT == IntPtr.Zero)) { fvTexT = Upload(fvTexT, ref fvBwT, ref fvBhT, t.Bmp, out fvUT, out fvVT); fvVerT = t.Ver; }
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
            RocolaOsFvTarjeta fi = RocolaOsFv.Fila, to = RocolaOsFv.Todas;
            if (fi.Has && fvTexF != IntPtr.Zero)
            {
                float objetivo = f.RocolaOsFvFilaSigue() ? 1f - idleBlend : 0f;
                fi.Alfa += (objetivo - fi.Alfa) * .3f;
                if (Math.Abs(objetivo - fi.Alfa) < .01f) fi.Alfa = objetivo;
                FvCaja(fvTexF, fi, fvUF, fvVF, fi.Alfa);
            }
            if (to.Has && fvTexT != IntPtr.Zero)
            {
                double ahora = AhoraMs();
                bool sigue = f.RocolaOsFvTodasSigue();
                if (!sigue && to.Salida < 0) to.Salida = ahora;
                float a = Math.Min(1f, (float)((ahora - to.Desde) / RocolaOsFv.EntraMs));
                if (to.Salida >= 0) a = Math.Min(a, 1f - (float)((ahora - to.Salida) / RocolaOsFv.SaleMs));
                if (to.Salida >= 0 && a <= 0f) { to.Has = false; RocolaOsAvisoGrande.Pone("elige_todas", false); }
                else FvCaja(fvTexT, to, fvUT, fvVT, a * (1f - idleBlend));
            }
            RocolaOsFv3Pinta();   // (la 55, FV3, F6) la guia de la atraccion
            RocolaOsLetrasPintaGpu(f);   // (la 59) la reja de «ir a una letra»
        }

        internal void RocolaOsFvSuelta()
        {
            if (fvTexF != IntPtr.Zero) { Tarjeta.Suelta(fvTexF); fvTexF = IntPtr.Zero; }
            if (fvTexT != IntPtr.Zero) { Tarjeta.Suelta(fvTexT); fvTexT = IntPtr.Zero; }
            fvVerF = fvVerT = -1; fvBwF = fvBhF = fvBwT = fvBhT = 0;
            RocolaOsFv3Suelta();   // (la 55, FV3, F6)
            RocolaOsLetrasSuelta();   // (la 59)
        }
    }
}
