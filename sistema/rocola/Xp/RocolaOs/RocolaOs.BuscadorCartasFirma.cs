// LAS TARJETAS DEL BUSCADOR, SOLO LAS QUE CAMBIAN (version 53, B10 de PLAN_53_MEMORIA.md; peticion del dueno del 6-12-2026: «en el buscador empezo a trabarse
// demasiado [...] 1280X1024, se empezo a trabar cuando le exigi mucho»). AUTOMATICO, sin interruptor: lo que se ve es LO MISMO, byte a byte.
//
// LO DE ANTES (Codigo/BuscadorPortadasGpu.cs, PintaCartasConCambios): la imagen de las tarjetas (la pieza 4, de ~470x600 puntos a 1024x768 y ~590x790 a 1280x1024)
// solo se repintaba por trozos si la lista de resultados era EL MISMO objeto, con la misma consulta y el mismo desplazamiento (una portada que llega, una marca de cola).
// Cada tecla trae una lista nueva (y la consulta nueva), y despues otra con las casillas «BUSCANDO EN SPOTIFY» y otra con lo que contesta Spotify: cada una repintaba
// las 12 tarjetas enteras (fondo horneado, portada, texto en uno o dos renglones con lo escrito subrayado palabra por palabra) y se subia la imagen entera a la tarjeta.
//
// AHORA (gancho g960 en Codigo/Form1.Video.cs, EnsureUiPieza: la llamada pasa por aqui): se guarda la FIRMA de lo que esta pintado en cada CASILLA (no en cada
// resultado): todo lo que entra en el dibujo de la tarjeta (su clase, el rotulo, el titulo, el renglon de abajo y la duracion, su color, la cola y si suena, la
// portada -la miniatura misma, por identidad-, o el genero y las iniciales sin portada, la marca de Spotify no disponible, y lo escrito SOLO si de verdad se
// subraya algo en ella: si ni con lo de antes ni con lo de ahora se subraya nada, la tarjeta es la misma). Lo comun (la medida del buscador, la escala, el color de
// la seccion, el sitio de la pieza, las letras grandes, el subrayado nuevo o el de XP) tiene que ser igual; si no, se repinta todo como siempre. Si es igual, solo
// se borran y se repintan las casillas cuya firma cambio (con el mismo borrado y el mismo dibujo recortado que ya usaba XP para una portada que llega: dentro del
// recorte sale lo mismo que sobre la imagen vacia) y solo esos trozos se suben (SubePieza ya sube por trozos). El trozo de una tarjeta es su tinta (la tarjeta y lo
// que sobresale: MargenQuieto + 2); si toca la tinta de otra casilla, esa tambien se repinta entera (asi lo que queda pintado en cada casilla es siempre lo de su
// firma). Con trozos o sin ellos, la cuenta de la entrada de cada tarjeta (HorneaCartas: cual entra, cuando, que portada le falta) se hace como siempre: aunque no
// cambie ningun punto, la lista nueva entra igual que antes.
// Y LA MEMORIA DE IMAGENES (mas abajo, «LA MEMORIA DE IMAGENES DE LAS CASILLAS»): una casilla que vuelve a una firma que ya tuvo (al borrar una letra, al volver de
// una pared o de un disco) se copia punto por punto de lo que quedo pintado entonces, en vez de pintarse; como mucho 40 imagenes (unos 6 MB a 1280x1024), y con el
// buscador cerrado se suelta entera (el latido de 1 s de la funcion «sugerencias»).
//
// PARA LAS PRUEBAS: ROCOLA_CARTAS_SIN_FIRMA=1 deja lo de XP (como la 52); ROCOLA_CARTAS_COMPARA=1 rehace ademas, en cada hornada, la imagen ENTERA de siempre en un
// mapa aparte y la compara byte a byte con la que quedo (y lo que cuesta cada una); ROCOLA_CARTAS_CUENTA=RUTA apunta un renglon por hornada (lo que tardo, cuantas
// tarjetas se pintaron, cuantos puntos se subieron, la consulta). Al cerrarse, la bitacora de Rocola OS dice el resumen («[buscador-cartas]»).
#if ROCOLA_GPU
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Threading;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsCartasFirma
    {
        internal const string Nombre = "buscador-cartas";
        internal static readonly bool SinFirma = Environment.GetEnvironmentVariable("ROCOLA_CARTAS_SIN_FIRMA") == "1";
        internal static readonly bool Compara = Environment.GetEnvironmentVariable("ROCOLA_CARTAS_COMPARA") == "1";
        private static readonly string rutaCuenta = Environment.GetEnvironmentVariable("ROCOLA_CARTAS_CUENTA");
        internal static bool Activa { get { return RocolaOs.Activo && !SinFirma; } }

        // lo que se cuenta (solo el hilo de la pantalla)
        internal static SKCanvas Lienzo;            // el lienzo de la pieza de las tarjetas mientras se hornea (para contar las tarjetas que se pintan en ella)
        internal static int Pintadas;               // tarjetas pintadas en la hornada que corre
        internal static int Copiadas;               // tarjetas copiadas de la memoria de imagenes en la hornada que corre
        internal static long PortadaDistinta;       // (pruebas) hornadas en que la portada que espera alguna casilla no era la de pintarlas todas
        internal static long TClaves, TPlan, TCopias, TPinta, TGuarda;   // (lo que cuesta cada parte de una hornada, en ticks del reloj)
        internal static long T() { return System.Diagnostics.Stopwatch.GetTimestamp(); }
        private static string Ms(long t) { return (t * 1000.0 / System.Diagnostics.Stopwatch.Frequency).ToString("0.0", ci); }
        private static long hornadas, enteras, parciales, sinPuntos, tarjetas, tarjetasPosibles, puntosSubidos, puntosEnteros, us, usMax;
        private static long comparadas, distintas, bytesDistintos, usEnteraRef, sinComparar;
        private static StreamWriter cuenta;
        private static readonly CultureInfo ci = CultureInfo.InvariantCulture;

        [System.Runtime.InteropServices.DllImport("libc", EntryPoint = "clock_gettime")] private static extern unsafe int ClockGetTime(int reloj, long* ts);
        internal static unsafe long CpuNs() { long* ts = stackalloc long[2]; return ClockGetTime(3, ts) == 0 ? ts[0] * 1000000000L + ts[1] : 0; }   // 3 = CLOCK_THREAD_CPUTIME_ID
        private static long cpuUs, copiadasTotal;
        internal static void Cuenta(bool mia, Rectangle[] reg, int ancho, int alto, int visibles, long ticks, long cpuNs, string consulta)
        {
            long u = ticks * 1000000L / System.Diagnostics.Stopwatch.Frequency, cu = cpuNs / 1000; cpuUs += cu;
            long area = (long)ancho * alto, subidos;
            if (reg == null) { subidos = area; enteras++; }
            else { subidos = 0; for (int i = 0; i < reg.Length; i++) subidos += (long)reg[i].Width * reg[i].Height; if (reg.Length == 0) sinPuntos++; else parciales++; }
            hornadas++; tarjetas += Pintadas; copiadasTotal += Copiadas; tarjetasPosibles += visibles; puntosSubidos += subidos; puntosEnteros += area; us += u; if (u > usMax) usMax = u;
            if (string.IsNullOrEmpty(rutaCuenta)) return;
            try
            {
                if (cuenta == null) cuenta = new StreamWriter(rutaCuenta, true) { AutoFlush = true };
                cuenta.WriteLine((mia ? "nueva" : "xp") + "\t" + Environment.TickCount64.ToString(ci) + "\t" + u.ToString(ci) + "\t" + Pintadas.ToString(ci) + "\t" + visibles.ToString(ci) + "\t"
                    + (reg == null ? "entera" : reg.Length.ToString(ci)) + "\t" + subidos.ToString(ci) + "\t" + area.ToString(ci) + "\t" + (consulta ?? "").Replace('\t', ' ') + "\t" + cu.ToString(ci) + "\t" + Copiadas.ToString(ci));
            }
            catch { }
        }
        internal static void SinComparar() { sinComparar++; }
        internal static void Compara1(long bytes, long ticksRef)
        {
            comparadas++; if (bytes != 0) { distintas++; bytesDistintos += Math.Max(0, bytes); }
            usEnteraRef += ticksRef * 1000000L / System.Diagnostics.Stopwatch.Frequency;
        }
        internal static void Apunta()
        {
            string otros = RocolaOsBuscadorLigero53.MemoriaDeLetrasTexto(), mi = Form1.RocolaOsMiniTexto();
            if (mi.Length > 0) otros += "; " + mi;
            long cr = Form1.RocolaOsCuentaRecordada(), cc = Form1.RocolaOsCuentaCalculada();
            if (cr + cc > 0) otros += "; la firma de la casilla de lo escrito: " + cc + " veces armado el texto y " + cr + " recordada";
            if (otros.Length > 0) RocolaOs.Apunta(Nombre, otros);
            if (hornadas == 0) return;
            RocolaOs.Apunta(Nombre, (Activa ? "solo lo que cambia" : "como XP") + ": " + hornadas + " hornadas de las tarjetas (" + enteras + " enteras, " + parciales + " por trozos, "
                + sinPuntos + " sin ningun punto), " + tarjetas + " tarjetas pintadas de " + tarjetasPosibles + " que se veian, " + (puntosEnteros == 0 ? 0 : puntosSubidos * 100 / puntosEnteros)
                + " % de los puntos subidos; " + (us / (double)hornadas / 1000.0).ToString("0.000", ci) + " ms de media por hornada y " + (usMax / 1000.0).ToString("0.000", ci) + " lo peor ("
                + (cpuUs / (double)hornadas / 1000.0).ToString("0.000", ci) + " ms de procesador del hilo de media)"
                + (comparadas == 0 ? "" : "; comparadas con la entera de siempre " + comparadas + ", distintas " + distintas + " (" + bytesDistintos + " bytes); la entera de siempre habria tardado "
                + (usEnteraRef / (double)comparadas / 1000.0).ToString("0.000", ci) + " ms de media")
                + (sinComparar == 0 ? "" : "; sin poder comparar " + sinComparar + " (llego una portada en medio)")
                + (comparadas == 0 ? "" : "; la portada que espera cada casilla distinta en " + PortadaDistinta)
                + "; copiadas de la memoria de imagenes " + copiadasTotal + " tarjetas (soltada con el buscador cerrado " + Form1.SearchOverlayImgsSueltas() + " veces)"
                + (TClaves == 0 ? "" : "; en total (ms): firmas " + Ms(TClaves) + ", plan " + Ms(TPlan) + ", copias " + Ms(TCopias) + ", pintar " + Ms(TPinta) + ", guardar en la memoria " + Ms(TGuarda)));
        }
    }

    public partial class Form1
    {
        // (latido de 1 s, RocolaOs.BuscadorSugerencias.cs) con el buscador cerrado, la memoria de imagenes de las tarjetas se suelta
        internal static long SearchOverlayImgsSueltas() { return SearchOverlay.RocolaOsImgsSueltas; }
        internal void RocolaOsCartasSuelta() { if (searchOpen) return; RocolaOsMiniSuelta(); if (searchOverlay != null) searchOverlay.RocolaOsImgsSuelta(); }

        // g960 (Form1.Video.cs, EnsureUiPieza): la hornada de la imagen de las tarjetas. Devuelve lo mismo que PintaCartasConCambios (null = entera; si no, los trozos)
        private Rectangle[] RocolaOsPintaCartas(SKCanvas g, bool suave, AjusteLetra ajuste, bool copia, Filtro filtro, bool medio, int dx, int dy, bool entera)
        {
            long portadasAntes = RocolaOsCartasFirma.Compara ? searchOverlay.RocolaOsPortadasYa() : 0;
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp(), c0 = RocolaOsCartasFirma.CpuNs();
            bool mia = RocolaOsCartasFirma.Activa;
            RocolaOsCartasFirma.Lienzo = g; RocolaOsCartasFirma.Pintadas = 0; RocolaOsCartasFirma.Copiadas = 0;
            Rectangle[] reg;
            try
            {
                if (mia) reg = searchOverlay.RocolaOsCartasPinta(g, suave, ajuste, copia, filtro, medio, dx, dy, entera, uiPieza[SearchOverlay.PiezaCartas]);
                else { searchOverlay.RocolaOsCartasInvalida(); reg = searchOverlay.PintaCartasConCambios(g, suave, ajuste, copia, filtro, medio, dx, dy, entera); }
            }
            finally { RocolaOsCartasFirma.Lienzo = null; }
            long t1 = System.Diagnostics.Stopwatch.GetTimestamp(), c1 = RocolaOsCartasFirma.CpuNs();
            SKBitmap pieza = uiPieza[SearchOverlay.PiezaCartas];
            int w = pieza != null ? pieza.Width : 0, h = pieza != null ? pieza.Height : 0;
            RocolaOsCartasFirma.Cuenta(mia, reg, w, h, searchOverlay.RocolaOsCartasVisibles(), t1 - t0, c1 - c0, searchOverlay.Query);
            if (RocolaOsCartasFirma.Compara && pieza != null) RocolaOsCartasComparaYa(pieza, suave, ajuste, copia, filtro, medio, dx, dy, portadasAntes);
            return reg;
        }
        // (pruebas) la imagen entera de siempre, en un mapa aparte, contra la que quedo
        private unsafe void RocolaOsCartasComparaYa(SKBitmap pieza, bool suave, AjusteLetra ajuste, bool copia, Filtro filtro, bool medio, int dx, int dy, long portadasAntes)
        {
            using (SKBitmap rf = Mapas.Nuevo(pieza.Width, pieza.Height))
            {
                long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                bool portadaIgual;
                using (SKCanvas c = new SKCanvas(rf)) portadaIgual = searchOverlay.RocolaOsCartasEntera(c, suave, ajuste, copia, filtro, medio, dx, dy);
                long t1 = System.Diagnostics.Stopwatch.GetTimestamp();
                // las portadas las publica el hilo de las portadas cuando quiere: si entre la hornada y esta llego alguna de las que se ven, no se puede comparar
                // (ni los puntos ni la portada que espera cada casilla: la hornada siguiente la pone, por PortadasVer)
                if (searchOverlay.RocolaOsPortadasYa() != portadasAntes) { RocolaOsCartasFirma.SinComparar(); return; }
                if (!portadaIgual) RocolaOsCartasFirma.PortadaDistinta++;
                long dif = 0;
                if (rf.RowBytes != pieza.RowBytes) dif = -1;
                else
                {
                    ReadOnlySpan<byte> x = new ReadOnlySpan<byte>(pieza.GetPixels().ToPointer(), pieza.RowBytes * pieza.Height), y = new ReadOnlySpan<byte>(rf.GetPixels().ToPointer(), rf.RowBytes * rf.Height);
                    for (int i = 0; i < x.Length; i++) if (x[i] != y[i]) dif++;
                }
                RocolaOsCartasFirma.Compara1(dif, t1 - t0);
                string vuelca = Environment.GetEnvironmentVariable("ROCOLA_CARTAS_VUELCA");
                if (dif != 0 && !string.IsNullOrEmpty(vuelca) && !File.Exists(Path.Combine(vuelca, "real.png")))
                {
                    try
                    {
                        Directory.CreateDirectory(vuelca);
                        using (SKImage im = SKImage.FromBitmap(pieza)) using (SKData d = im.Encode(SKEncodedImageFormat.Png, 100)) File.WriteAllBytes(Path.Combine(vuelca, "real.png"), d.ToArray());
                        using (SKImage im = SKImage.FromBitmap(rf)) using (SKData d = im.Encode(SKEncodedImageFormat.Png, 100)) File.WriteAllBytes(Path.Combine(vuelca, "ref.png"), d.ToArray());
                        RocolaOs.Apunta(RocolaOsCartasFirma.Nombre, "vuelco de la primera diferencia en " + vuelca + " (" + dif + " bytes; consulta «" + searchOverlay.Query + "»)");
                    }
                    catch { }
                }
            }
        }

        private partial class SearchOverlay
        {
            // LA FIRMA DE UNA CASILLA: lo que entra en el dibujo de su tarjeta (DibujaCartaNueva con sel = false)
            private sealed class RocolaOsCarta
            {
                internal bool Nulo; internal int Kind, ColorTipo, Cola; internal bool Suena, MarcaSp;
                internal string Tipo, Titulo, Sub, Dur, Path, Genero, Iniciales, Gemela;
                internal string Qn;          // lo escrito con que se pinto ("" en una casilla «BUSCANDO EN SPOTIFY»: no lo usa)
                internal int Subraya = -1;   // si con Qn se subraya algo en el titulo o el renglon de abajo (-1: no se ha mirado)
                internal int Semana;         // (FV4, F22) las veces de la semana de la pastillita «N× ESTA SEMANA» (0: no sale)
                internal SKBitmap Cover;
            }
            // si la tarjeta pintada con 'o' es la misma que se pintaria con 'f' (lo escrito solo cuenta si con alguno de los dos se subraya algo: el subrayado se mira
            // solo aqui, cuando todo lo demas es igual y lo escrito cambio)
            private bool RocolaOsIgual(RocolaOsCarta f, RocolaOsCarta o, bool sugNueva)
            {
                if (o == null) return false;
                if (f.Nulo || o.Nulo) return f.Nulo && o.Nulo;
                if (!(f.Kind == o.Kind && f.ColorTipo == o.ColorTipo && f.Cola == o.Cola && f.Suena == o.Suena && f.MarcaSp == o.MarcaSp && ReferenceEquals(f.Cover, o.Cover)
                    && f.Tipo == o.Tipo && f.Titulo == o.Titulo && f.Sub == o.Sub && f.Dur == o.Dur && f.Path == o.Path && f.Genero == o.Genero && f.Iniciales == o.Iniciales && f.Semana == o.Semana && f.Gemela == o.Gemela)) return false;
                if (f.Qn == o.Qn) return true;
                return !RocolaOsSubraya(o, sugNueva) && !RocolaOsSubraya(f, sugNueva);
            }
            private bool RocolaOsSubraya(RocolaOsCarta f, bool sugNueva)
            {
                if (f.Subraya < 0) f.Subraya = (RocolaOsSubrayaAlgo(f.Titulo, f.Qn, sugNueva && f.Qn.Length > 0) || RocolaOsSubrayaAlgo(f.Sub, f.Qn, sugNueva && f.Qn.Length > 0)) ? 1 : 0;
                return f.Subraya == 1;
            }
            // lo comun a todas las tarjetas
            private struct RocolaOsCartasMarco
            {
                internal int W, H, Filas, CartaW, CartaH, CartaHueco, Acento, Dx, Dy, Bw, Bh; internal float S; internal Rectangle Resultados, Barra; internal bool Grandes, SugNueva, Activo;
                internal bool Igual(RocolaOsCartasMarco o)
                {
                    return W == o.W && H == o.H && Filas == o.Filas && CartaW == o.CartaW && CartaH == o.CartaH && CartaHueco == o.CartaHueco && Acento == o.Acento && Dx == o.Dx && Dy == o.Dy
                        && Bw == o.Bw && Bh == o.Bh && S == o.S && Resultados == o.Resultados && Barra == o.Barra && Grandes == o.Grandes && SugNueva == o.SugNueva && Activo == o.Activo;
                }
            }
            private RocolaOsCarta[] rocolaOsCartas;          // lo pintado en cada casilla (null: no se sabe, la siguiente va entera)
            private RocolaOsCartasMarco rocolaOsCartasMarco;
            private long rocolaOsCartasBarra = long.MinValue;   // la barrita de la derecha pintada (si se ve, su sitio y su alto)

            internal void RocolaOsCartasInvalida() { rocolaOsCartas = null; }
            // (pruebas) que portadas de las tarjetas que se ven estan ya en memoria (cuales y cuales mapas): cambia si llega una
            internal long RocolaOsPortadasYa()
            {
                RepartoBusca r = rep; int first = resScroll * 2, n = Math.Max(0, Math.Min(CartasTotales() - first, r.Filas * 2));
                long h = 17;
                for (int j = 0; j < n; j++)
                {
                    Album a = AlbumDePortada(Results[first + j]);
                    SKBitmap b = a != null && a.CoverPath != null && GetCoverYa != null ? GetCoverYa(a) : null;
                    h = h * 31 + (b == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(b));
                }
                return h;
            }
            internal int RocolaOsCartasVisibles() { RepartoBusca r = rep; int first = resScroll * 2; return Math.Max(0, Math.Min(CartasTotales() - first, r.Filas * 2)); }

            // si lo escrito se subraya en este texto (el de la tarjeta entero: lo que se pinta de el -uno o dos renglones, cortado con puntos suspensivos- solo puede
            // subrayar si el texto entero subraya)
            private bool RocolaOsSubrayaAlgo(string t, string qn, bool nueva)
            {
                if (string.IsNullOrEmpty(t) || string.IsNullOrEmpty(qn)) return false;
                if (nueva) return RocolaOsSugTramos(t, qn) != null;
                int ini, largo; return BuscaTramo(t, qn, out ini, out largo);
            }

            private RocolaOsCarta RocolaOsCartaDe(SearchItem it, Rectangle cr, float s, string qn, FirmaCarta xp)
            {
                RocolaOsCarta f = new RocolaOsCarta();
                xp.Item = it;
                if (it == null) { f.Nulo = true; return f; }
                f.Kind = it.Kind;
                Color c; DatosCarta(it, out f.Tipo, out c, out f.Titulo, out f.Sub); f.ColorTipo = c.ToArgb();
                f.Cola = GetQueuePos != null ? GetQueuePos(it) : 0; f.Suena = GetSonando != null && GetSonando(it);
                Album album = AlbumDePortada(it); f.Path = album != null ? album.CoverPath : null;
                Rectangle cover = CajaPortadaCarta(cr, s);
                f.Cover = Miniatura(album, cover.Width);
                // lo que XP compara (su firma, por si la siguiente hornada es la de XP)
                xp.Tipo = f.Tipo; xp.ColorTipo = f.ColorTipo; xp.Titulo = f.Titulo; xp.Sub = f.Sub; xp.Cola = f.Cola; xp.Suena = f.Suena; xp.Path = f.Path; xp.Cover = f.Cover;
                xp.Genero = f.Cover == null && GetGenero != null ? GetGenero(it) : null;
                if (f.Cover == null) { f.Genero = GetGenero != null ? (GetGenero(it) ?? "") : ""; f.Iniciales = Iniciales(it); }
                if (it.Kind == 2) f.Dur = GetDuracion != null ? (GetDuracion(it) ?? "") : "";
                if (it.Kind == 2 && it.TrackRef != null) f.Semana = RocolaOsSemanaVeces(it.TrackRef.Path);   // (FV4, F22) apagada: 0
                f.Gemela = RocolaOsF65Gemela(it, f.Titulo);   // (la 65) el titulo con el que se podria confundir
                f.MarcaSp = RocolaOs.Activo && !RocolaOsSpDisp.Disponible && RocolaOsEsSpotifyItem(it);
                f.Qn = it.Kind == RocolaOsSpKindEspera ? "" : qn;
                return f;
            }

            private Rectangle RocolaOsCasilla(RepartoBusca r, int j)
            {
                int fila = j / 2, col = j % 2;
                return new Rectangle(r.Resultados.X + col * (r.CartaW + r.CartaHueco), r.Resultados.Y + fila * (r.CartaH + r.CartaHueco), r.CartaW, r.CartaH);
            }
            // la barrita de la derecha como la pinta HorneaCartas: 0 si no se ve; si no, su sitio y su alto
            private long RocolaOsBarraFirma(RepartoBusca r)
            {
                int filas = FilasTotales();
                if (!(filas > r.Filas && r.Barra.Height > 8)) return 0;
                int alto = Math.Max(Px(24, r.S), r.Barra.Height * r.Filas / filas);
                int y = (r.Barra.Height - alto) * resScroll / Math.Max(1, filas - r.Filas);
                return 1L + ((long)alto << 1) + ((long)y << 32);
            }

            // (pruebas) la entera de siempre en otro lienzo, sin tocar lo que hay pintado
            internal bool RocolaOsCartasEntera(SKCanvas g, bool suave, AjusteLetra ajuste, bool copia, Filtro filtro, bool medio, int dx, int dy)
            {
                bool antes = cartasRecortadas; cartasRecortadas = false;
                SKCanvas l = RocolaOsCartasFirma.Lienzo; RocolaOsCartasFirma.Lienzo = null;
                List<Album> faltan = new List<Album>(portadasFaltan);
                string[] porta = (string[])hornoPortada.Clone();
                try
                {
                    g.Clear(Color.Transparent.Sk()); HorneaCartas(g, suave, ajuste, copia, filtro, medio, dx, dy);
                    // y la portada que le falta a cada casilla (la que espera la cuenta de la entrada) tambien es la misma que la de pintarlas todas
                    bool igual = porta.Length == hornoPortada.Length;
                    for (int k = 0; igual && k < porta.Length; k++) if (!string.Equals(porta[k], hornoPortada[k], StringComparison.Ordinal)) igual = false;
                    return igual;
                }
                finally
                {
                    cartasRecortadas = antes; RocolaOsCartasFirma.Lienzo = l; portadasFaltan.Clear(); portadasFaltan.AddRange(faltan);
                    if (porta.Length == hornoPortada.Length) Array.Copy(porta, hornoPortada, porta.Length);   // (lo de la hornada de verdad, aunque la de la prueba viera otra portada)
                }
            }

            // LA MEMORIA DE IMAGENES DE LAS CASILLAS: la tinta de cada casilla tal como quedo pintada (los puntos mismos), por su firma, su casilla y lo comun. Solo de una
            // casilla AISLADA (su tinta no toca la de ninguna otra ni la barrita: lo que hay en ella es solo de su tarjeta, pintada sobre vacio). Una casilla que tiene
            // que cambiar a una firma que ya estuvo pintada en ella (al borrar una letra, al volver de una pared o de un disco, al teclear otra vez lo mismo) se COPIA
            // de aqui, punto por punto, en vez de pintarse. Tope: RocolaOsImgsTope imagenes (a 1280x1024 cada una mide unos 150 KB: unos 6 MB).
            private sealed class RocolaOsCartaImg { internal int Slot; internal RocolaOsCarta Clave; internal RocolaOsCartasMarco Marco; internal Rectangle Tinta; internal SKBitmap Px; }
            private readonly List<RocolaOsCartaImg> rocolaOsImgs = new List<RocolaOsCartaImg>();   // la ultima, la mas reciente
            private readonly List<SKBitmap> rocolaOsImgsLibres = new List<SKBitmap>();
            private const int RocolaOsImgsTope = 40;
            internal static long RocolaOsImgsCopiadas, RocolaOsImgsGuardadas;

            private RocolaOsCartaImg RocolaOsImgBusca(int slot, RocolaOsCarta f, RocolaOsCartasMarco marco, Rectangle tinta)
            {
                if (f == null || f.Nulo) return null;
                for (int i = rocolaOsImgs.Count - 1; i >= 0; i--)
                {
                    RocolaOsCartaImg e = rocolaOsImgs[i];
                    if (e.Slot != slot || e.Tinta != tinta || !e.Marco.Igual(marco) || !RocolaOsIgual(f, e.Clave, marco.SugNueva)) continue;
                    rocolaOsImgs.RemoveAt(i); rocolaOsImgs.Add(e);
                    return e;
                }
                return null;
            }
            private static unsafe void RocolaOsCopiaPuntos(SKBitmap de, int dx0, int dy0, SKBitmap a, int ax0, int ay0, int w, int h)
            {
                byte* pd = (byte*)de.GetPixels().ToPointer(), pa = (byte*)a.GetPixels().ToPointer();
                int rd = de.RowBytes, ra = a.RowBytes;
                for (int y = 0; y < h; y++)
                    Buffer.MemoryCopy(pd + (long)(dy0 + y) * rd + dx0 * 4, pa + (long)(ay0 + y) * ra + ax0 * 4, (long)w * 4, (long)w * 4);
            }
            // con el buscador cerrado (el latido de 1 s): la memoria de imagenes se suelta entera (al volver a abrirlo las tarjetas se pintan como la primera vez)
            internal void RocolaOsImgsSuelta()
            {
                if (rocolaOsImgs.Count == 0 && rocolaOsImgsLibres.Count == 0) return;
                foreach (RocolaOsCartaImg e in rocolaOsImgs) e.Px.Dispose();
                foreach (SKBitmap b in rocolaOsImgsLibres) b.Dispose();
                rocolaOsImgs.Clear(); rocolaOsImgsLibres.Clear();
                RocolaOsImgsSueltas++;
            }
            internal static long RocolaOsImgsSueltas;
            private void RocolaOsImgGuarda(SKBitmap pieza, int slot, RocolaOsCarta f, RocolaOsCartasMarco marco, Rectangle tinta)
            {
                if (f == null || f.Nulo || tinta.Width < 1 || tinta.Height < 1) return;
                if (RocolaOsImgBusca(slot, f, marco, tinta) != null) return;   // (ya esta: los mismos puntos)
                SKBitmap b = null;
                if (rocolaOsImgs.Count >= RocolaOsImgsTope)
                {
                    // (la mas vieja se va: si mide lo mismo, sus puntos sirven de lienzo para esta y no se pide memoria)
                    SKBitmap v = rocolaOsImgs[0].Px; rocolaOsImgs.RemoveAt(0);
                    if (v.Width == tinta.Width && v.Height == tinta.Height) b = v;
                    else if (rocolaOsImgsLibres.Count < 4) rocolaOsImgsLibres.Add(v); else v.Dispose();
                }
                for (int i = 0; b == null && i < rocolaOsImgsLibres.Count; i++)
                    if (rocolaOsImgsLibres[i].Width == tinta.Width && rocolaOsImgsLibres[i].Height == tinta.Height) { b = rocolaOsImgsLibres[i]; rocolaOsImgsLibres.RemoveAt(i); break; }
                if (b == null) b = Mapas.Nuevo(tinta.Width, tinta.Height);
                RocolaOsCopiaPuntos(pieza, tinta.X, tinta.Y, b, 0, 0, tinta.Width, tinta.Height);
                rocolaOsImgs.Add(new RocolaOsCartaImg { Slot = slot, Clave = f, Marco = marco, Tinta = tinta, Px = b });
                RocolaOsImgsGuardadas++;
                while (rocolaOsImgs.Count > RocolaOsImgsTope)
                {
                    SKBitmap v = rocolaOsImgs[0].Px; rocolaOsImgs.RemoveAt(0);
                    if (rocolaOsImgsLibres.Count < 4) rocolaOsImgsLibres.Add(v); else v.Dispose();
                }
            }

            internal Rectangle[] RocolaOsCartasPinta(SKCanvas g, bool suave, AjusteLetra ajuste, bool copia, Filtro filtro, bool medio, int dx, int dy, bool entera, SKBitmap pieza)
            {
                RepartoBusca r = AseguraReparto(); AseguraFuentes(r.S); EnsurePaintRes();
                int first = resScroll * 2, n = Math.Max(0, Math.Min(CartasTotales() - first, r.Filas * 2));
                Form1 fr = RocolaOs.LaRocola;
                string qn = Normalize(Query ?? "");
                RocolaOsCartasMarco marco = new RocolaOsCartasMarco
                {
                    W = Width, H = Height, Filas = r.Filas, CartaW = r.CartaW, CartaH = r.CartaH, CartaHueco = r.CartaHueco, Acento = Accent.ToArgb(), Dx = dx, Dy = dy,
                    Bw = g.DeviceClipBounds.Width, Bh = g.DeviceClipBounds.Height, S = r.S, Resultados = r.Resultados, Barra = r.Barra,
                    Grandes = rocolaOsLTit != null && RocolaOsBuscadorLetra.Activa, SugNueva = RocolaOsSugerencias.Activa && fr != null && fr.RocolaOsBuscador2Mando, Activo = RocolaOs.Activo,
                };
                long tA = RocolaOsCartasFirma.T();
                RocolaOsCarta[] next = new RocolaOsCarta[n];
                FirmaCarta[] xp = new FirmaCarta[n];
                for (int j = 0; j < n; j++)
                {
                    xp[j] = new FirmaCarta();
                    next[j] = RocolaOsCartaDe(Results[first + j], RocolaOsCasilla(r, j), r.S, qn, xp[j]);
                }
                long tB = RocolaOsCartasFirma.T(); RocolaOsCartasFirma.TClaves += tB - tA;
                long barra = RocolaOsBarraFirma(r);
                RocolaOsCarta[] antes = rocolaOsCartas;
                bool mismaPieza = pieza != null && pieza.Width == marco.Bw && pieza.Height == marco.Bh && pieza.BytesPerPixel == 4;
                bool parcial = !entera && n > 0 && antes != null && antes.Length > 0 && marco.Igual(rocolaOsCartasMarco);
                // la tinta de cada casilla (la tarjeta y lo que sobresale) en la imagen, y si esta aislada
                Rectangle lienzo = Rectangle.Ceiling(RecorteLienzo.Limites(g));
                int slots = Math.Max(Math.Max(n, antes != null ? antes.Length : 0), r.Filas * 2);
                Rectangle[] tinta = new Rectangle[slots];
                for (int j = 0; j < slots; j++)
                {
                    Rectangle cr = RocolaOsCasilla(r, j);
                    int margin = MargenQuieto(QuietoCarta, cr.Width, cr.Height, r.S) + 2;
                    cr.Inflate(margin, margin); cr.Offset(dx, dy); cr.Intersect(lienzo);
                    tinta[j] = cr;
                }
                Rectangle pista = r.Barra; pista.Offset(dx, dy); pista.Inflate(2, 2); pista.Intersect(lienzo);
                bool[] aislada = new bool[slots];
                for (int j = 0; j < slots; j++)
                {
                    bool ok = mismaPieza && !tinta[j].IsEmpty && !tinta[j].IntersectsWith(pista);
                    for (int k = 0; ok && k < slots; k++) if (k != j && tinta[j].IntersectsWith(tinta[k])) ok = false;
                    aislada[j] = ok;
                }
                // que se hace con cada casilla: nada (igual), copiarla de la memoria, o pintarla
                bool[] pinta = new bool[slots], copia1 = new bool[slots];
                RocolaOsCartaImg[] de = new RocolaOsCartaImg[slots];
                int copias = 0;
                for (int j = 0; j < slots; j++)
                {
                    bool igual = parcial && j < n && j < antes.Length && RocolaOsIgual(next[j], antes[j], marco.SugNueva);
                    if (igual) continue;
                    if (j < n && aislada[j] && (de[j] = RocolaOsImgBusca(j, next[j], marco, tinta[j])) != null) { copia1[j] = true; copias++; continue; }
                    if (j < n || (parcial && antes != null && j < antes.Length)) pinta[j] = true;
                }
                Rectangle[] regions = null;
                bool vaciaAntes = !parcial;   // se borra entera y se pone todo (lo que no es copia, se pinta)
                List<Rectangle> dirty = new List<Rectangle>();
                for (int j = 0; j < slots; j++) if (pinta[j] && !tinta[j].IsEmpty) dirty.Add(tinta[j]);
                if ((vaciaAntes || barra != rocolaOsCartasBarra) && !pista.IsEmpty && n > 0) dirty.Add(pista);
                // juntar los trozos que se tocan y meter entera cada casilla cuya tinta toca un trozo, hasta que no cambie nada
                bool otra = true;
                while (otra)
                {
                    otra = false;
                    for (int i = 0; i < dirty.Count; i++)
                        for (int k = i + 1; k < dirty.Count; k++)
                            if (dirty[i].IntersectsWith(dirty[k])) { dirty[i] = Rectangle.Union(dirty[i], dirty[k]); dirty.RemoveAt(k); k = i; }
                    for (int j = 0; j < slots; j++)
                    {
                        if (pinta[j] || tinta[j].IsEmpty) continue;
                        for (int i = 0; i < dirty.Count; i++)
                            if (dirty[i].IntersectsWith(tinta[j])) { pinta[j] = true; if (copia1[j]) { copia1[j] = false; copias--; } dirty.Add(tinta[j]); otra = true; break; }
                    }
                }
                int pintar = 0; for (int j = 0; j < n; j++) if (pinta[j]) pintar++;
                // como siempre, la imagen entera: sin nada que copiar, si no se puede por trozos o si casi todas cambian (una tecla nueva subraya otra cosa en casi
                // todas: una sola hornada entera cuesta menos que muchos trozos, cada uno recorre todas las tarjetas, y da lo mismo)
                bool entera1 = n == 0 || (copias == 0 && (vaciaAntes || (pintar * 4 >= n * 3 && n >= 4)));
                long tC = RocolaOsCartasFirma.T(); RocolaOsCartasFirma.TPlan += tC - tB;
                if (entera1) { g.Clear(Color.Transparent.Sk()); HorneaCartas(g, suave, ajuste, copia, filtro, medio, dx, dy); }
                else
                {
                    if (vaciaAntes) g.Clear(Color.Transparent.Sk());
                    // las copias: la tinta entera de la casilla, punto por punto (lo mismo que borrarla y pintarla: esta aislada)
                    List<Rectangle> copiadas = new List<Rectangle>();
                    for (int j = 0; j < slots; j++)
                        if (copia1[j]) { Rectangle t = tinta[j]; RocolaOsCopiaPuntos(de[j].Px, 0, 0, pieza, t.X, t.Y, t.Width, t.Height); copiadas.Add(t); RocolaOsImgsCopiadas++; RocolaOsCartasFirma.Copiadas++; }
                    Rectangle[] pintadas = dirty.ToArray();
                    long tD = RocolaOsCartasFirma.T(); RocolaOsCartasFirma.TCopias += tD - tC; tC = tD;
                    cartasRecortadas = true;
                    try
                    {
                        if (pintadas.Length == 0)
                        {
                            // nada que pintar: la cuenta de la entrada de cada tarjeta (la lista pudo ser otra) se hace igual, con el lienzo sin nada donde pintar
                            int state = g.Save();
                            try { g.ClipRect(SKRect.Empty, SKClipOperation.Intersect, false); HorneaCartas(g, suave, ajuste, false, filtro, medio, dx, dy); }
                            finally { g.RestoreToCount(state); }
                        }
                        foreach (Rectangle area in pintadas)
                        {
                            int state = g.Save();   // (lo mismo que hace XP al llegar una portada: PintaCartasConCambios)
                            try
                            {
                                g.ClipRect(new SKRect(area.Left, area.Top, area.Right, area.Bottom), SKClipOperation.Intersect, false);
                                using (SKPaint clear = new SKPaint { Color = Color.Transparent.Sk() }) Pixel.Rellena(g, area, clear, suave, medio, true);
                                HorneaCartas(g, suave, ajuste, false, filtro, medio, dx, dy);
                            }
                            finally { g.RestoreToCount(state); }
                        }
                    }
                    finally { cartasRecortadas = false; }
                    // la portada que le falta a cada casilla copiada (la cuenta de arriba no la pinto: dejo la de antes), la que habria dicho su dibujo
                    for (int j = 0; j < slots && j < hornoPortada.Length; j++)
                        if (copia1[j]) { RocolaOsCarta f = next[j]; hornoPortada[j] = (!f.Nulo && f.Kind != RocolaOsSpKindEspera && f.Path != null && f.Cover == null) ? f.Path : null; }
                    if (!vaciaAntes) { copiadas.AddRange(pintadas); regions = copiadas.ToArray(); }
                }
                long tE = RocolaOsCartasFirma.T(); RocolaOsCartasFirma.TPinta += tE - tC;
                // a la memoria, las casillas aisladas que se acaban de pintar enteras
                if (mismaPieza)
                    for (int j = 0; j < n; j++)
                        if (aislada[j] && !copia1[j] && (entera1 || pinta[j])) RocolaOsImgGuarda(pieza, j, next[j], marco, tinta[j]);
                RocolaOsCartasFirma.TGuarda += RocolaOsCartasFirma.T() - tE;
                // lo que XP hace al acabar (las portadas que faltan y su firma)
                portadasFaltan.Clear();
                for (int j = 0; j < xp.Length; j++)
                    if (xp[j].Cover == null && xp[j].Path != null)
                    {
                        Album album = AlbumDePortada(xp[j].Item);
                        if (album != null && !portadasFaltan.Contains(album)) portadasFaltan.Add(album);
                    }
                cartasPintadas = xp; cartasPintadasLista = Results; cartasPintadasScroll = resScroll;
                cartasPintadasW = Width; cartasPintadasH = Height; cartasPintadasQuery = Query;
                cartasPintadasAccent = Accent.ToArgb();
                cartasPintadasResultados = r.Resultados; cartasPintadasBarra = r.Barra; cartasPintadasFilas = r.Filas;
                rocolaOsCartas = n > 0 ? next : null; rocolaOsCartasMarco = marco; rocolaOsCartasBarra = barra;
                return regions;
            }
        }
    }
}
#endif
