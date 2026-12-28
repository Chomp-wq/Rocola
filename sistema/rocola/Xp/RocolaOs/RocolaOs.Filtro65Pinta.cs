// (la 65) LOS FILTROS DEL BUSCADOR: LO QUE SE VE Y LAS FLECHAS (clave «busca_filtros»; apagada o sin ROCOLA_OS, el buscador de la 64 punto por punto).
// Con algo escrito y resultados, en el lugar de la fila de atajos salen cuatro botones grandes: «Todo N», «Canciones N», «Discos N», «Artistas N».
// Los botones ocupan el sitio de los atajos (atajoRects: asi los adornos de las fechas los visten igual): A, a todo lo ancho (la de fabrica); B (solo
// para la maqueta: ROCOLA_F65_MODO=B), encima de los resultados y los atajos que quepan a la izquierda.
// El filtro elegido sin cursor va en color lleno, orilla blanca gruesa y palomita; con el cursor, en blanco (como los atajos). El de cero, apagado y se salta.
// Los botones sin cursor se hornean con la casilla de lo escrito (pieza 1), que ya cambia con cada consulta: la imagen grande no se rehace al teclear.
// Aqui tambien: el aviso de «no hay ... en lo que buscaste» y los titulos de tarjeta que se verian iguales al cortarse (se cortan por en medio).
// Ganchos (Codigo/BuscadorPortadasGpu.cs): g2860-g2872.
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
        internal static bool ModoB = Environment.GetEnvironmentVariable("ROCOLA_F65_MODO") == "B";   // (solo para ver la otra manera; no es una clave)
        internal const double GuardaMs = 900;   // un VERDE sobre una tarjeta justo despues de cambiar la lista no pide nada (1 s o menos)
        internal static readonly string[] Nombres = { "Todo", "Canciones", "Discos", "Artistas" };
        internal static readonly string[] Plurales = { "resultados", "canciones", "discos", "artistas" };
    }

    public partial class Form1
    {
        private partial class SearchOverlay
        {
            private bool f65Va; private int f65Base;                  // si estan puestos los botones, y cual es el primero en atajoRects
            private int f65Ver = -1, f65W = -1; private float f65S = -1f; private bool f65B;
            private Rectangle f65Zona;                                // lo que ocupan (con su margen)
            private Rocola.Nativo.Letra f65Fn, f65FnChica; private float f65FnS = -1f;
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

            // g2860 (MideAtajos): los botones en el sitio de los atajos; false = los atajos de siempre
            private bool RocolaOsF65Mide(RepartoBusca r)
            {
                if (!RocolaOsF65VaAhora())
                {
                    if (f65Va) { f65Va = false; f65Base = 0; atajosMedidosVer = -1; }
                    return false;
                }
                bool b = RocolaOsFiltros65.ModoB;
                if (f65Va && f65Ver == atajosVer && f65S == r.S && f65W == Width && f65B == b) return true;
                bool enBoton = EnChips && f65Va && SelChip >= f65Base;
                f65Va = true; f65Ver = atajosVer; f65S = r.S; f65W = Width; f65B = b; atajosMedidosVer = -1;
                AseguraFuentes(r.S);
                atajoRects.Clear();
                int y = r.Caja.Bottom + Px(12, r.S), h = Px(48, r.S), x0 = r.Caja.X, ancho = r.Caja.Width, hueco = Px(12, r.S);
                if (b)
                {
                    x0 = r.Resultados.X; ancho = r.Barra.Right - x0; hueco = Px(8, r.S);
                    int x = r.Atajos.X, pad = Px(14, r.S), h2 = Px(10, r.S);
                    for (int i = 0; i < atajos.Count; i++)
                    {
                        int w = (int)Math.Ceiling(TextoGdiPlus.Mide(atajos[i], fnAtajo, Medidor(), new SizeF(9999, 999999f), sfMide).Width) + 2 * pad;
                        if (x + w > x0 - Px(22, r.S)) break;
                        atajoRects.Add(new Rectangle(x, y + (h - r.Atajos.Height) / 2, w, r.Atajos.Height));
                        x += w + h2;
                    }
                }
                f65Base = atajoRects.Count;
                for (int i = 0; i < 4; i++)
                {
                    int xa = x0 + (ancho + hueco) * i / 4, xb = x0 + (ancho + hueco) * (i + 1) / 4 - hueco;
                    atajoRects.Add(new Rectangle(xa, y, xb - xa, h));
                }
                int m = Px(16, r.S) + 3;
                f65Zona = Rectangle.FromLTRB(x0 - m, y - m, x0 + ancho + m, y + h + m);
                if (EnChips) { if (enBoton || !b || SelChip >= f65Base) SelChip = f65Base + RocolaOsF65Cual(); }
                return true;
            }

            private void RocolaOsF65Letras(float s)
            {
                if (f65Fn != null && f65FnS == s) return;
                if (f65Fn != null) { f65Fn.Dispose(); f65FnChica.Dispose(); }
                f65Fn = Letra(25f * s, 15f, true, false); f65FnChica = Letra(18f * s, 12f, true, false); f65FnS = s;
            }
            // g2861 (DibujaAtajo): el de un boton de filtro lo dibuja esto. Sin cursor se hornea con la casilla (RocolaOsF65Fila), no en la imagen grande
            private bool RocolaOsF65Atajo(SKCanvas g, bool suave, AjusteLetra ajuste, bool copia, Filtro filtro, bool medio, int i, bool sel, int dx, int dy)
            {
                if (!f65Va || i < f65Base) return false;
                if (sel && i < atajoRects.Count) RocolaOsF65Dibuja(g, suave, ajuste, copia, filtro, medio, i - f65Base, true, dx, dy);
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
                // una sola letra para los cuatro: si uno no cabe (cuentas largas, o la manera B), los cuatro van con la chica
                bool chica = false;
                for (int k = 0; k < 4 && !chica; k++)
                    chica = Mide(ajuste, RocolaOsFiltros65.Nombres[k] + "  " + RocolaOsF65Cuantos(k).ToString(), f65Fn) + Px(32, s) > atajoRects[f65Base + k].Width - Px(18, s);
                Rocola.Nativo.Letra fn = chica ? f65FnChica : f65Fn;
                string texto = RocolaOsFiltros65.Nombres[f] + (chica ? " " : "  ") + cuantos.ToString();
                float marca = puesto ? Px(chica ? 16 : 24, s) : 0f, sep = puesto ? Px(chica ? 5 : 8, s) : 0f, w = Mide(ajuste, texto, fn);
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
                float alto = fn.AltoRenglon;
                TextoGdiPlus.Escribe(g, texto, fn, ajuste, pincelS, new RectangleF(x + marca + sep, cy - alto, w + 3f, 2f * alto), sfLinea, copia, medio);
            }

            // lo que cambia lo que se ve de los botones (g2863-g2866)
            private long RocolaOsF65Firma(long h)
            {
                AseguraReparto();
                h = Mix(h, f65Va);
                if (!f65Va) return h;
                h = Mix(h, f65Base); h = Mix(h, RocolaOsF65Cual());
                for (int f = 0; f < 4; f++) h = Mix(h, RocolaOsF65Cuantos(f));
                return h;
            }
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
                f65VistoSel = SelResult; f65Visto = it;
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
                            else if (k < 0 && f65Base > 0) SelChip = f65Base - 1;             // (B) a los atajos
                        }
                        Invalidate();
                        return true;
                    }
                    if (dx > 0 && SelChip == f65Base - 1) { SelChip = f65Base + RocolaOsF65Cual(); Invalidate(); return true; }   // (B) de los atajos a los botones
                    return false;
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
                if (dy < 0 && SelRow == 0 && f65Base == 0)
                {
                    EnChips = true; SelChip = f65Base + RocolaOsF65Cual();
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
                if (EnChips) { if (SelChip < f65Base) return false; RocolaOsF65ALasTarjetas(); Invalidate(); return true; }
                if (!FocusResults) return false;
                RocolaOsF65Mira();
                return GpuPanel.AhoraMs() - f65Cambio < RocolaOsFiltros65.GuardaMs;
            }
            // g2869 (ClickNuevo)
            private bool RocolaOsF65Clic(Point p)
            {
                if (!f65Va) return false;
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
