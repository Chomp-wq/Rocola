// (la 65) LOS FILTROS DEL BUSCADOR: LO QUE SE VE Y LAS FLECHAS (clave «busca_filtros»; apagada o sin ROCOLA_OS, el buscador de la 64).
// Con algo escrito y resultados, en la fila de atajos: a la derecha, encima de los resultados, cuatro botones grandes de dos renglones («Todo» / N,
// «Canciones» / N, «Discos» / N, «Artistas» / N); a la izquierda, como mucho TRES atajos fijos («Lo más pedido hoy», «Lo que acaba de sonar», «Para esta
// hora»; si falta uno, el siguiente de la lista; nunca «Buscaste: …»). Sin nada escrito, la fila completa de XP.
// Los rectangulos van en atajoRects (asi los adornos de las fechas los visten igual): primero los atajos que se ven, luego los cuatro botones; el lugar
// que se ve NO es el de la lista: f65Mapa lo traduce (VERDE y clic).
// El filtro elegido sin cursor va en color lleno, orilla blanca gruesa y palomita; con el cursor, en blanco (como los atajos). El de cero, apagado y se salta.
// Los botones sin cursor se hornean con la casilla de lo escrito (pieza 1), que ya cambia con cada consulta.
// Aqui tambien: el aviso de «no hay ... en lo que buscaste» y los titulos (tarjetas y sugerencias) que se verian iguales al cortarse.
// Ganchos (Codigo/BuscadorPortadasGpu.cs): g2860-g2870.
#if ROCOLA_GPU
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsFiltros65
    {
        internal const string Funcion = "busca_filtros";

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = Funcion,
                Que = "en el buscador, botones grandes para ver solo canciones, discos o artistas (la 65)",
                DeFabrica = true,
            });
        }
        internal static bool Activa { get { return RocolaOs.Activo && RocolaOs.Encendida(Funcion); } }
        internal const int MaxAtajos = 3;
        internal const double GuardaMs = 900;   // un VERDE sobre una tarjeta justo despues de cambiar la lista no pide nada (1 s o menos)
        internal static readonly string[] Nombres = { "Todo", "Canciones", "Discos", "Artistas" };
        internal static readonly string[] Plurales = { "resultados", "canciones", "discos", "artistas" };
    }

    public partial class Form1
    {
        // «Todos los discos de «…»» es una tarjeta que abre una pared: no cuenta como disco
        private static bool RocolaOsF65EsTodos(SearchItem it)
        {
            return it != null && it.Kind == 1 && it.AlbumRef != null && it.AlbumRef.Folder != null && it.AlbumRef.Folder.StartsWith(RocolaOsSpotifyCarpeta + "todos:", StringComparison.Ordinal);
        }
        private partial class SearchOverlay
        {
            private bool f65Va; private int f65Base;                  // si estan puestos los botones, y cual es el primero en atajoRects
            private int f65Ver = -1, f65W = -1; private float f65S = -1f;
            private readonly List<int> f65Mapa = new List<int>();     // el atajo de la lista que es cada uno de los que se ven
            private Rectangle f65Zona;                                // lo que ocupan (con su margen)
            private Rocola.Nativo.Letra f65Fn; private float f65FnS = -1f;
            private int f65Cuerpo = -1, f65Cifras = -1;
            private double f65Cambio = -1e9; private int f65VistoSel = -1; private SearchItem f65Visto;
            internal bool RocolaOsF65Puestos { get { return f65Va; } }
            internal Rectangle RocolaOsF65Boton(int f) { return f65Va && f >= 0 && f < 4 && f65Base + f < atajoRects.Count ? atajoRects[f65Base + f] : Rectangle.Empty; }
            internal int RocolaOsF65Primero { get { return f65Base; } }

            private bool RocolaOsF65VaAhora()
            {
                if (!nuevo || ModoAtajo != null || !RocolaOsFiltros65.Activa) return false;
                Form1 f = RocolaOs.LaRocola;
                return f != null && f.searchOverlay == this && f.RocolaOsF65Hay;
            }
            private static int RocolaOsF65Cuantos(int f) { Form1 r = RocolaOs.LaRocola; return r == null ? 0 : r.rocolaOsF65Cuenta[f]; }
            private static int RocolaOsF65Cual() { Form1 r = RocolaOs.LaRocola; return r == null ? 0 : r.rocolaOsF65; }

            // g2860 (MideAtajos): los atajos que se ven y los botones; false = la fila de siempre
            private bool RocolaOsF65Mide(RepartoBusca r)
            {
                if (!RocolaOsF65VaAhora())
                {
                    if (f65Va)
                    {
                        if (EnChips) SelChip = SelChip < f65Base ? f65Mapa[Math.Max(0, SelChip)] : 0;   // (XP lo acota a los que caben)
                        f65Va = false; f65Base = 0; f65Mapa.Clear(); atajosMedidosVer = -1;
                    }
                    return false;
                }
                if (f65Va && f65Ver == atajosVer && f65S == r.S && f65W == Width) return true;
                int real = !EnChips ? -1 : !f65Va ? SelChip : SelChip < f65Base && SelChip >= 0 ? f65Mapa[SelChip] : -1;
                f65Va = true; f65Ver = atajosVer; f65S = r.S; f65W = Width; atajosMedidosVer = -1;
                AseguraFuentes(r.S);
                atajoRects.Clear();
                int x0 = r.Resultados.X - Px(14, r.S), ancho = r.Barra.Right + Px(8, r.S) - x0, hueco = Px(8, r.S);   // (lo que mide el panel de los resultados)
                RocolaOsF65Atajos(r, x0 - Px(12, r.S));
                f65Base = atajoRects.Count;
                int y = r.Caja.Bottom + Px(12, r.S), h = Px(48, r.S);
                for (int i = 0; i < 4; i++)
                {
                    int xa = x0 + (ancho + hueco) * i / 4, xb = x0 + (ancho + hueco) * (i + 1) / 4 - hueco;
                    atajoRects.Add(new Rectangle(xa, y, xb - xa, h));
                }
                int m = Px(16, r.S) + 3;
                f65Zona = Rectangle.FromLTRB(x0 - m, y - m, x0 + ancho + m, y + h + m);
                if (EnChips)
                {
                    int v = f65Mapa.IndexOf(real);
                    SelChip = v >= 0 ? v : f65Base + RocolaOsF65Cual();
                }
                return true;
            }
            // cuales de los atajos caben enteros a la izquierda (como mucho tres), en su orden de utilidad
            private void RocolaOsF65Atajos(RepartoBusca r, int hasta)
            {
                List<AtajoBusca> lista = RocolaOs.LaRocola.atajosBusca;
                List<int> orden = new List<int>();
                int[] primero = { AtajoPedidas, RocolaOsAtajoAcaba, RocolaOsAtajoParaHora };
                foreach (int tipo in primero)
                    for (int i = 0; lista != null && i < atajos.Count && i < lista.Count; i++) if (lista[i].Tipo == tipo) { orden.Add(i); break; }
                for (int i = 0; i < atajos.Count; i++)
                    if (!orden.Contains(i) && !(lista != null && i < lista.Count && lista[i].Tipo == AtajoBuscaste)) orden.Add(i);
                f65Mapa.Clear();
                int[] anchos = new int[orden.Count];
                for (int i = 0; i < anchos.Length; i++) anchos[i] = (int)Math.Ceiling(TextoGdiPlus.Mide(atajos[orden[i]], fnAtajo, Medidor(), new SizeF(9999, 999999f), sfMide).Width);
                int hay = hasta - r.Atajos.X, n = Math.Min(RocolaOsFiltros65.MaxAtajos, orden.Count), pad = Px(14, r.S), hueco = Px(10, r.S);
                for (; n > 0; n--)
                {
                    int suma = 0; for (int i = 0; i < n; i++) suma += anchos[i];
                    for (pad = Px(14, r.S); pad > Px(7, r.S) && suma + 2 * n * pad + (n - 1) * hueco > hay; pad--) { }
                    if (suma + 2 * n * pad + (n - 1) * hueco <= hay) break;
                }
                for (int i = 0, x = r.Atajos.X; i < n; i++)
                {
                    int w = anchos[i] + 2 * pad;
                    atajoRects.Add(new Rectangle(x, r.Atajos.Y, w, r.Atajos.Height));
                    f65Mapa.Add(orden[i]);
                    x += w + hueco;
                }
            }

            // la letra de los botones: la mas grande con la que «Canciones» y su cuenta caben en un renglon (con sitio para la palomita, la lleve o no: asi no
            // cambia de tamano al cambiar de filtro), igual para los cuatro; con cuentas de tres cifras baja un poco
            private void RocolaOsF65Letras(float s)
            {
                Rectangle b = atajoRects[f65Base];
                int may = 0; for (int k = 0; k < 4; k++) may = Math.Max(may, RocolaOsF65Cuantos(k));
                int cifras = may > 999 ? 4 : may > 99 ? 3 : 2;
                if (f65Fn != null && f65FnS == s && f65Cuerpo == b.Width && f65Cifras == cifras) return;
                if (f65Fn != null) f65Fn.Dispose();
                string cuenta = cifras == 4 ? " 8888" : cifras == 3 ? " 888" : " 88";
                for (float px = 22f * s; ; px -= .5f)
                {
                    f65Fn = Letra(px, 11f, true, false);
                    if (px <= 11f || Mide(AjusteLetra.Suave, RocolaOsFiltros65.Nombres[F65Canciones] + cuenta, f65Fn) + RocolaOsF65Marca(f65Fn) * 1.25f <= b.Width - Px(12, s)) break;
                    f65Fn.Dispose();
                }
                f65FnS = s; f65Cuerpo = b.Width; f65Cifras = cifras;
            }
            private static float RocolaOsF65Marca(Rocola.Nativo.Letra f) { return f.AltoRenglon * .66f; }   // el ancho de la palomita; el cuarto de mas es su separacion
            // g2861 (DibujaAtajo): con los filtros puestos, todo lo de la fila lo dibuja esto. Los botones sin cursor se hornean con la casilla
            private bool RocolaOsF65Atajo(SKCanvas g, bool suave, AjusteLetra ajuste, bool copia, Filtro filtro, bool medio, int i, bool sel, int dx, int dy)
            {
                if (!f65Va) return false;
                if (i < 0 || i >= atajoRects.Count) return true;
                if (i >= f65Base) { if (sel) RocolaOsF65Dibuja(g, suave, ajuste, copia, filtro, medio, i - f65Base, true, dx, dy); return true; }
                Rectangle cr = atajoRects[i]; cr.Offset(dx, dy);
                Color v = Vivo(Accent);
                if (sel) PegaQuieto(g, suave, copia, filtro, medio, QuietoAtajo, cr, v, RocolaOsD59b.Borde(v));
                else
                    using (SKPath gp = ContornoRedondo(cr, Math.Max(2, cr.Height / 2)))
                    {
                        pincelS.Color = FondoAtajo.Sk(); Pixel.Rellena(g, gp, pincelS, suave, medio, copia);
                        plumaS.Color = BordeAtajo.Sk(); plumaS.StrokeWidth = 1f; Pixel.Traza(g, gp, plumaS, suave, medio, copia);
                    }
                pincelS.Color = (sel ? RocolaOsD59b.Tinta(Color.White) : TextoAtajo).Sk();
                TextoGdiPlus.Escribe(g, atajos[f65Mapa[i]], fnAtajo, ajuste, pincelS, cr, sfCentro, copia, medio);
                return true;
            }
            // g2862 (DibujaCajaNueva): los botones sin cursor
            private void RocolaOsF65Fila(SKCanvas g, bool suave, AjusteLetra ajuste, bool copia, Filtro filtro, bool medio, int dx, int dy)
            {
                if (!f65Va) return;
                for (int f = 0; f < 4; f++)
                    if (!(EnChips && SelChip == f65Base + f)) RocolaOsF65Dibuja(g, suave, ajuste, copia, filtro, medio, f, false, dx, dy);
            }
            private void RocolaOsF65Dibuja(SKCanvas g, bool suave, AjusteLetra ajuste, bool copia, Filtro filtro, bool medio, int f, bool sel, int dx, int dy)
            {
                if (f65Base + f >= atajoRects.Count) return;
                float s = rep.S;
                RocolaOsF65Letras(s);
                Rectangle cr = atajoRects[f65Base + f]; cr.Offset(dx, dy);
                int cuantos = RocolaOsF65Cuantos(f);
                bool puesto = RocolaOsF65Cual() == f, hay = cuantos > 0;
                Color v = Vivo(Accent), tinta;
                if (sel)
                {
                    PegaQuieto(g, suave, copia, filtro, medio, QuietoAtajo, cr, v, RocolaOsD59b.Borde(v));
                    tinta = RocolaOsD59b.Tinta(Color.White);
                }
                else
                {
                    Color fondo, borde; float grueso;
                    if (puesto) { fondo = Color.FromArgb(255, v.R * 62 / 100, v.G * 62 / 100, v.B * 62 / 100); borde = Color.White; grueso = Math.Max(3f, 4f * s); tinta = Color.White; }
                    else if (hay) { fondo = Color.FromArgb(225, 24, 40, 88); borde = BordeAtajo; grueso = Math.Max(1.5f, 2f * s); tinta = TextoAtajo; }
                    else { fondo = Color.FromArgb(120, 20, 28, 56); borde = Color.FromArgb(55, 150, 180, 230); grueso = 1f; tinta = Color.FromArgb(105, 190, 200, 225); }
                    using (SKPath gp = ContornoRedondo(cr, Math.Max(2, cr.Height / 2)))
                    {
                        pincelS.Color = fondo.Sk(); Pixel.Rellena(g, gp, pincelS, suave, medio, copia);
                        plumaS.Color = borde.Sk(); plumaS.StrokeWidth = grueso; Pixel.Traza(g, gp, plumaS, suave, medio, copia);
                    }
                }
                // un renglon: la palomita (si es el puesto), el nombre y la cuenta
                string texto = RocolaOsFiltros65.Nombres[f] + " " + cuantos.ToString();
                float marca = puesto ? RocolaOsF65Marca(f65Fn) : 0f, sep = marca * .25f, w = Mide(ajuste, texto, f65Fn), alto = f65Fn.AltoRenglon;
                float x = cr.X + (cr.Width - (marca + sep + w)) / 2f, cy = cr.Y + cr.Height / 2f;
                if (puesto)
                {
                    // la palomita: no solo el color dice cual esta puesto
                    using (SKPaint p = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(2.5f, marca * .2f), StrokeCap = SKStrokeCap.Round, StrokeJoin = SKStrokeJoin.Round, Color = tinta.Sk() })
                    using (SKPath k = new SKPath())
                    {
                        k.MoveTo(x + marca * .08f, cy + marca * .02f); k.LineTo(x + marca * .38f, cy + marca * .32f); k.LineTo(x + marca * .94f, cy - marca * .32f);
                        g.DrawPath(k, p);
                    }
                }
                pincelS.Color = tinta.Sk();
                TextoGdiPlus.Escribe(g, texto, f65Fn, ajuste, pincelS, new RectangleF(x + marca + sep, cy - alto, w + 3f, 2f * alto), sfLinea, copia, medio);
            }

            // lo que cambia lo que se ve de los botones (g2863-g2866)
            private long RocolaOsF65Firma(long h)
            {
                AseguraReparto();
                h = Mix(h, f65Va);
                if (!f65Va) return h;
                h = Mix(h, atajosVer); h = Mix(h, f65Base); h = Mix(h, RocolaOsF65Cual());
                for (int f = 0; f < 4; f++) h = Mix(h, RocolaOsF65Cuantos(f));
                return h;
            }
            // lo de la imagen quieta (g2863 y RocolaOsQuietoDatos): solo que atajos se ven. El filtro puesto y las cuentas van en los botones (pieza 1): al cambiar de filtro
            // o llegar lo de Spotify, el teclado y el panel no se vuelven a hornear ni a subir
            private long RocolaOsF65FirmaFija(long h) { AseguraReparto(); h = Mix(h, f65Va); return f65Va ? Mix(h, f65Base) : h; }
            private long RocolaOsF65FirmaPieza(int cual, long h)
            {
                if (cual == PiezaTecla && EnChips) return RocolaOsF65Firma(h);
                if (cual == PiezaEscrito) { h = RocolaOsF65Firma(h); if (f65Va) { h = Mix(h, EnChips); h = Mix(h, SelChip); } return h; }
                if (cual == 2) RocolaOsF65Mira();   // (cada cuadro: sin pedir memoria)
                return h;
            }
            // si bajo el cursor cambio la tarjeta sin que el cursor se moviera, la lista cambio sola: un VERDE enseguida no pide nada
            private void RocolaOsF65Mira()
            {
                if (!f65Va || !FocusResults || Results == null || SelResult < 0 || SelResult >= Results.Count) { f65VistoSel = -1; f65Visto = null; return; }
                SearchItem it = Results[SelResult];
                if (SelResult == f65VistoSel && !ReferenceEquals(it, f65Visto)) f65Cambio = GpuPanel.AhoraMs();
                else if (f65VistoSel >= 0 && SelResult != f65VistoSel) f65Cambio = -1e9;   // (el cursor se movio: ya esta viendo lo que va a pedir)
                f65VistoSel = SelResult; f65Visto = it;
            }
            // la lista cambio sola con el cursor en las tarjetas (llego Spotify): la elegida queda a la vista, y si ya es otra, un VERDE enseguida no la pide
            internal void RocolaOsF65Llego(SearchItem antes)
            {
                if (!nuevo || !FocusResults || Results == null || SelResult < 0 || SelResult >= Results.Count) return;
                AseguraReparto(); AjustaScroll();
                if (!f65Va) return;
                if (!ReferenceEquals(Results[SelResult], antes)) f65Cambio = GpuPanel.AhoraMs();
                f65VistoSel = SelResult; f65Visto = Results[SelResult];
            }
            private void RocolaOsF65Cambia(int f)
            {
                Form1 r = RocolaOs.LaRocola;
                if (r == null) return;
                r.RocolaOsF65Pon(f);
                SelChip = f65Base + f; resScroll = 0; SelResult = 0;
                f65Cambio = GpuPanel.AhoraMs(); f65VistoSel = -1; f65Visto = null;
                r.MarkSearchActivity();
            }
            private void RocolaOsF65ALasTarjetas()
            {
                EnChips = false;
                if (CartasTotales() > 0) { FocusResults = true; SelResult = 0; resScroll = 0; f65VistoSel = -1; }
                else { FocusResults = false; SelRow = 0; SelCol = TeclaMasCerca(0, Width / 2f); }
            }
            // g2867 (MoveSelNuevo): true = la flecha ya se atendio
            private bool RocolaOsF65Mueve(int dx, int dy, int n)
            {
                if (!f65Va) return false;
                if (EnChips)
                {
                    if (SelChip >= f65Base)
                    {
                        int f = SelChip - f65Base;
                        if (dy > 0) RocolaOsF65ALasTarjetas();
                        else if (dx != 0)
                        {
                            int k = f + dx;
                            while (k >= 0 && k <= 3 && RocolaOsF65Cuantos(k) == 0) k += dx;   // (el de cero se salta)
                            if (k >= 0 && k <= 3) RocolaOsF65Cambia(k);
                            else if (k < 0 && f65Base > 0) SelChip = f65Base - 1;             // a los atajos
                        }
                        Invalidate();
                        return true;
                    }
                    if (dy > 0) return false;                                                 // abajo desde un atajo: al teclado, como en XP
                    if (dx != 0) SelChip = SelChip + dx >= f65Base ? f65Base + RocolaOsF65Cual() : Math.Max(0, SelChip + dx);
                    Invalidate();
                    return true;
                }
                if (FocusResults)
                {
                    if (dy < 0 && (n == 0 || Math.Min(n - 1, Math.Max(0, SelResult)) < 2))
                    {
                        FocusResults = false; EnChips = true; SelChip = f65Base + RocolaOsF65Cual();
                        Invalidate();
                        return true;
                    }
                    return false;
                }
                if (dy < 0 && SelRow == 0 && rows.Count > 0 && SelCol >= 0 && SelCol < rows[0].Count)
                {
                    // arriba desde el teclado: al atajo mas cercano; sin atajos, al boton puesto
                    RectangleF k = rows[0][SelCol].R;
                    int mejor = f65Base + RocolaOsF65Cual(); float d = float.MaxValue;
                    for (int i = 0; i < f65Base; i++)
                    {
                        float dd = Math.Abs(atajoRects[i].X + atajoRects[i].Width / 2f - k.X - k.Width / 2f);
                        if (dd < d) { d = dd; mejor = i; }
                    }
                    EnChips = true; SelChip = mejor;
                    Invalidate();
                    return true;
                }
                return false;
            }
            // g2868 (PressNuevo): true = no hay que hacer nada mas
            private bool RocolaOsF65Pone()
            {
                AseguraReparto();
                if (!f65Va) return false;
                if (EnChips)
                {
                    if (SelChip >= f65Base) { RocolaOsF65ALasTarjetas(); f65Cambio = GpuPanel.AhoraMs(); Invalidate(); }   // (un VERDE doble en el boton no pide la primera)
                    else if (SelChip >= 0 && OnAtajo != null) OnAtajo(f65Mapa[SelChip]);
                    return true;
                }
                if (!FocusResults) return false;
                RocolaOsF65Mira();
                return GpuPanel.AhoraMs() - f65Cambio < RocolaOsFiltros65.GuardaMs;
            }
            // g2869 (ClickNuevo)
            private bool RocolaOsF65Clic(Point p)
            {
                if (!f65Va) return false;
                for (int i = 0; i < f65Base; i++)
                    if (atajoRects[i].Contains(p))
                    {
                        EnChips = true; FocusResults = false; SelChip = i;
                        Invalidate();
                        if (OnAtajo != null) OnAtajo(f65Mapa[i]);
                        return true;
                    }
                for (int f = 0; f < 4; f++)
                    if (atajoRects[f65Base + f].Contains(p))
                    {
                        EnChips = true; FocusResults = false; SelChip = f65Base + RocolaOsF65Cual();
                        if (RocolaOsF65Cuantos(f) > 0) RocolaOsF65Cambia(f);
                        Invalidate();
                        return true;
                    }
                return false;
            }
            // g2870 (DibujaSinCartas): el filtro puesto se quedo sin nada
            private bool RocolaOsF65SinCartas(SKCanvas g, AjusteLetra ajuste, bool copia, bool medio, RepartoBusca r, int dx, int dy)
            {
                int f = RocolaOsF65Cual();
                if (!f65Va || f == F65Todo) return false;
                float y = r.Resultados.Y + dy + Px(70, r.S), h = Alto(fnCaja);
                string a = "No hay " + RocolaOsFiltros65.Plurales[f], b = "Sube con la flecha y elige «Todo»";
                Renglon(g, ajuste, copia, medio, a, fnCaja, Color.White, r.Resultados.X + dx + Math.Max(0f, (r.Resultados.Width - Mide(ajuste, a, fnCaja)) / 2f), y, r.Resultados.Width);
                Renglon(g, ajuste, copia, medio, b, fnVacio, TextoSub, r.Resultados.X + dx + Math.Max(0f, (r.Resultados.Width - Mide(ajuste, b, fnVacio)) / 2f), y + h * 1.3f, r.Resultados.Width);
                return true;
            }

            // ---------------- LOS TITULOS QUE SE VERIAN IGUALES AL CORTARSE ----------------
            private static string RocolaOsF65TituloDe(SearchItem it)
            {
                if (it == null) return "";
                if (it.Kind == 1) return it.AlbumRef != null && !string.IsNullOrEmpty(it.AlbumRef.Name) ? it.AlbumRef.Name : (it.Display ?? "");
                if (it.Kind == 2) return it.TrackRef != null && !string.IsNullOrEmpty(it.TrackRef.Title) ? TituloSinPista(it.TrackRef.Title) : (it.Display ?? "");
                return it.Display ?? "";
            }
            private const int RocolaOsF65Comun = 12;   // letras iguales del principio para que dos titulos se puedan confundir
            // una sugerencia (un solo renglon): el mismo corte si otra de las de arriba se veria igual
            private string RocolaOsF65SugTexto(AjusteLetra ajuste, SugModelo m, string t, float ancho)
            {
                string corto = Recorta(ajuste, t, sgTxt, ancho);
                if (!RocolaOsFiltros65.Activa || t == null || corto == t || t.Length <= RocolaOsF65Comun) return corto;
                string mejor = null; int largo = RocolaOsF65Comun - 1;
                for (int i = 0; i < m.Filas.Length; i++)
                {
                    string o = m.Filas[i].Texto;
                    if (o == null || o.Length == 0) continue;
                    int d = RocolaOsF65Distinto(t, o);
                    if (d > largo && d < t.Length && Recorta(ajuste, o, sgTxt, ancho) == corto) { largo = d; mejor = o; }
                }
                return (mejor == null ? null : RocolaOsF65Corta(ajuste, sgTxt, ancho, t, mejor, t)) ?? corto;
            }
            // otro titulo de la lista que empieza igual y sigue distinto (el que mas se le parezca), o null
            private string RocolaOsF65Gemela(SearchItem it, string titulo)
            {
                if (!RocolaOsFiltros65.Activa || titulo == null || titulo.Length <= RocolaOsF65Comun || Results == null || (it != null && it.Kind == RocolaOsSpKindEspera)) return null;
                string mejor = null; int largo = RocolaOsF65Comun - 1, n = CartasTotales();
                for (int i = 0; i < n; i++)
                {
                    SearchItem o = Results[i];
                    if (o == null || ReferenceEquals(o, it) || o.Kind == RocolaOsSpKindEspera) continue;
                    string t = RocolaOsF65TituloDe(o);
                    int d = RocolaOsF65Distinto(titulo, t);
                    if (d > largo && d < titulo.Length) { largo = d; mejor = t; }
                }
                return mejor;
            }
            private static int RocolaOsF65Distinto(string a, string b)
            {
                int i = 0;
                while (i < a.Length && i < b.Length && char.ToUpperInvariant(a[i]) == char.ToUpperInvariant(b[i])) i++;
                return i;
            }
            // el ultimo renglon del titulo ('resto') cortado por en medio, con lo que lo distingue de 'gemela' a la vista; null = no hace falta (cabe, o al
            // cortar por el final ya se ven distintos)
            private string RocolaOsF65CorteMedio(AjusteLetra ajuste, Rocola.Nativo.Letra f, float ancho, string titulo, string gemela, string primero, string resto)
            {
                if (gemela == null) return null;
                string mio = resto.Length > 0 ? resto : primero;
                if (Mide(ajuste, mio, f) <= ancho) return null;
                string g1, g2;
                RocolaOsDosRenglones(ajuste, gemela, f, ancho, out g1, out g2);
                string suyo = resto.Length > 0 ? g2 : g1;
                if (resto.Length > 0 && g1 != primero) return null;
                if (Recorta(ajuste, mio, f, ancho) != Recorta(ajuste, suyo, f, ancho)) return null;
                return RocolaOsF65Corta(ajuste, f, ancho, titulo, gemela, mio);
            }
            private string RocolaOsF65Corta(AjusteLetra ajuste, Rocola.Nativo.Letra f, float ancho, string titulo, string gemela, string mio)
            {
                // la cola: desde el principio de la palabra donde se separan (y una palabra mas si queda muy corta: «Vol. 2», no «2»)
                int d = Math.Min(RocolaOsF65Distinto(titulo, gemela), titulo.Length - 1);
                int ini = titulo.LastIndexOf(' ', d) + 1;
                if (titulo.Length - ini < 5 && ini > 1) ini = titulo.LastIndexOf(' ', ini - 2) + 1;
                string cola = titulo.Substring(ini).TrimStart();
                if (cola.Length == 0 || cola.Length >= mio.Length) { cola = titulo.Substring(Math.Max(0, titulo.Length - Math.Min(10, mio.Length))).TrimStart(); }
                for (int n = mio.Length - cola.Length; n >= 0; n--)
                {
                    string cabeza = mio.Substring(0, RocolaOsCorte.Sano(mio, n)).TrimEnd();
                    string t = cabeza.Length == 0 ? "\u2026" + cola : cabeza + "\u2026 " + cola;
                    if (Mide(ajuste, t, f) <= ancho) return t;
                }
                // ni la cola sola cabe: el final del titulo, lo mas que quepa (sin partir una letra), si ahi se ve donde se separan; si no, desde donde se separan
                for (int i = Math.Max(1, titulo.Length - mio.Length); i <= d; i++)
                {
                    if (char.IsLowSurrogate(titulo[i])) continue;
                    string t = "\u2026" + titulo.Substring(i).TrimStart();
                    if (Mide(ajuste, t, f) <= ancho) return t;
                }
                string desde = "\u2026" + titulo.Substring(char.IsLowSurrogate(titulo[d]) ? d - 1 : d);
                string c = Recorta(ajuste, desde, f, ancho);
                return Mide(ajuste, c, f) <= ancho ? c : null;   // (en un lugar asi de angosto, el corte de siempre)
            }
        }
    }
}
#endif
