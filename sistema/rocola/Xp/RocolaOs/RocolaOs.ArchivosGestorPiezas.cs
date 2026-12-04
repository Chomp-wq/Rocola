// ROCOLA OS (ventana unica de ajustes, seccion «Archivos»; encargo AR, 4-12-2026; OBRA_49/maquetas/archivos): LAS PIEZAS DEL GESTOR DE ARCHIVOS NUEVO.
// Como el de una distribucion de Linux de escritorio: «Lugares» a la izquierda, la ruta tocable arriba, los archivos con su icono (o en lista), los botones
// con su dibujito abajo y una sola linea de estado. Cada pieza se pinta sola con SkiaSharp, como las demas de Ctrl+F3 (Nativo/Pieza.cs: la caja, el foco, el
// tabulador, el raton y el teclado de la hoja) y NO sabe nada de archivos: el que decide que hacer es el controlador (RocolaOs.ArchivosGestor.cs), que les
// da lo que ensenan y escucha lo que piden. Dos reglas de dibujo: (1) la rejilla y la lista solo se repintan cuando algo cambia (la caja se ensucia solo al
// elegir, desplazar o cargar otra carpeta: el A4 es lento); (2) todo lo que cabe en la ventana de 1024x768 sin desplazar (--prueba-unica lo comprueba).
using System;
using System.Collections.Generic;
using System.Drawing;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    // lo que una pieza con el foco dice sobre Escape: true = «lo atiendo yo» (subir una carpeta, cerrar el menu); si no, Escape cierra la ventana o vuelve un paso
    internal interface IUnicaAtiendeEscape { bool AtiendeEscape(); }

    // los dibujitos (una cajita de 16 x 16 que se estira); todos vectoriales, sin archivos
    internal enum GIco
    {
        Nada, Carpeta, Texto, Imagen, Musica, Llave, Otro, Datos, MusicaLugar, Usb, Papelera, Copiar, Ver, Abrir, Renombrar, Nuevo, Marcar, Desmarcar, Cancelar, Devolver, Borrar, Atras, Sube, Cuadricula, Lista
    }

    // las letras de las piezas del gestor (las crea la fila con la familia de la ventana y las suelta al desecharse)
    internal sealed class GLetras : IDisposable
    {
        internal readonly Letra N, B, C, CB, T;
        internal GLetras(string familia)
        {
            N = Letra.EnPuntos(familia, 9.5f); B = Letra.EnPuntos(familia, 9.5f, true); C = Letra.EnPuntos(familia, 8f); CB = Letra.EnPuntos(familia, 8f, true); T = Letra.EnPuntos(familia, 10f, true);
        }
        public void Dispose() { N.Dispose(); B.Dispose(); C.Dispose(); CB.Dispose(); T.Dispose(); }
    }

    internal static class GDib
    {
        internal static readonly Color Panel = Color.FromArgb(20, 26, 52), Borde = Color.FromArgb(46, 58, 104), Normal = Color.FromArgb(222, 230, 250), Tenue = Color.FromArgb(138, 149, 182),
            Apagado = Color.FromArgb(96, 104, 128), Elegido = Color.FromArgb(28, 62, 104), Acento = Color.FromArgb(150, 205, 255), Verde = Color.FromArgb(120, 220, 160), Ambar = Color.FromArgb(255, 206, 120),
            Rojo = Color.FromArgb(255, 150, 140);
        internal const AjusteLetra Aj = AjusteLetra.ClearTypeAjustada;

        internal static float Ancho(string s, Letra f) { return string.IsNullOrEmpty(s) ? 0 : TextoGdiPlus.Mide(s, f, Aj, new SizeF(0, 0), FormatoTexto.SinFormato).Width; }
        internal static float Alto(Letra f) { return TextoGdiPlus.Mide("Ag", f, Aj, new SizeF(0, 0), FormatoTexto.SinFormato).Height; }
        internal static void Texto(SKCanvas g, string s, Letra f, Color c, float x, float y) { RocolaOsPinta.Texto(g, s, f, c, x, y, Aj); }
        internal static void TextoCentro(SKCanvas g, string s, Letra f, Color c, float xc, float y) { RocolaOsPinta.Texto(g, s, f, c, xc - Ancho(s, f) / 2f, y, Aj); }
        internal static string Recorta(string s, Letra f, float ancho) { return RocolaOsPinta.Recorta(s, f, ancho, Aj); }

        // un texto partido en renglones de ese ancho (por palabras; una palabra mas larga se parte por letras; el ultimo renglon, con puntos suspensivos si no cabe)
        internal static List<string> Lineas(string s, Letra f, float ancho, int max)
        {
            List<string> r = new List<string>();
            if (string.IsNullOrEmpty(s)) return r;
            string actual = "";
            foreach (string pal in s.Split(' '))
            {
                string p = pal;
                while (Ancho(p, f) > ancho && p.Length > 1)
                {
                    int k = p.Length - 1; while (k > 1 && Ancho(p.Substring(0, k), f) > ancho) k--;
                    if (actual.Length > 0) { r.Add(actual); actual = ""; }
                    r.Add(p.Substring(0, k)); p = p.Substring(k);
                }
                string prueba = actual.Length == 0 ? p : actual + " " + p;
                if (Ancho(prueba, f) <= ancho) actual = prueba;
                else { if (actual.Length > 0) r.Add(actual); actual = p; }
            }
            if (actual.Length > 0) r.Add(actual);
            if (r.Count > max)
            {
                string resto = string.Join(" ", r.GetRange(max - 1, r.Count - max + 1));
                r = r.GetRange(0, max - 1); r.Add(Recorta(resto, f, ancho));
            }
            else if (r.Count == max && Ancho(r[max - 1], f) > ancho) r[max - 1] = Recorta(r[max - 1], f, ancho);
            return r;
        }

        // ---------------------------------------------------------------- los dibujitos
        private static SKPaint Rel(Color c) { return new SKPaint { Color = new SKColor(c.R, c.G, c.B, c.A), IsAntialias = true, Style = SKPaintStyle.Fill }; }
        private static SKPaint Lin(Color c, float ancho) { return new SKPaint { Color = new SKColor(c.R, c.G, c.B, c.A), IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = ancho, StrokeCap = SKStrokeCap.Round, StrokeJoin = SKStrokeJoin.Round }; }
        private static Color Apaga(Color c, bool a) { return a ? Color.FromArgb((int)(c.A * 0.45), c.R, c.G, c.B) : c; }

        // x, y: la esquina de arriba a la izquierda; t: el lado (16 chico, 32 de los archivos); apagado: sin fuerza (lo que no se puede o no se copia)
        internal static void Icono(SKCanvas g, GIco k, float x, float y, float t, bool apagado, Color? tinta = null)
        {
            if (k == GIco.Nada) return;
            float e = t / 16f;
            g.Save(); g.Translate(x, y); g.Scale(e, e);
            Color blanco = Apaga(tinta ?? Color.FromArgb(226, 234, 255), apagado), lin = Apaga(Color.FromArgb(150, 160, 190), apagado);
            Color oro = Apaga(Color.FromArgb(244, 190, 78), apagado), oroOsc = Apaga(Color.FromArgb(204, 150, 52), apagado);
            Color azul = Apaga(Color.FromArgb(58, 90, 176), apagado), verde = Apaga(Color.FromArgb(70, 160, 126), apagado), rojo = Apaga(Color.FromArgb(226, 96, 92), apagado);
            switch (k)
            {
                case GIco.Carpeta:
                    using (SKPaint a = Rel(oroOsc)) g.DrawRoundRect(0.5f, 2f, 7f, 5f, 1.2f, 1.2f, a);
                    using (SKPaint b = Rel(oro)) g.DrawRoundRect(0.5f, 4f, 15f, 10.5f, 1.8f, 1.8f, b);
                    break;
                case GIco.Texto:
                case GIco.Otro:
                    using (SKPaint a = Rel(Apaga(k == GIco.Texto ? Color.FromArgb(150, 160, 196) : Color.FromArgb(110, 120, 150), apagado))) g.DrawRoundRect(2.5f, 0.5f, 11f, 15f, 1.6f, 1.6f, a);
                    if (k == GIco.Texto) using (SKPaint l = Lin(Apaga(Color.FromArgb(40, 48, 90), apagado), 1f)) { g.DrawLine(5, 5, 11, 5, l); g.DrawLine(5, 8, 11, 8, l); g.DrawLine(5, 11, 9, 11, l); }
                    break;
                case GIco.Imagen:
                    using (SKPaint a = Rel(verde)) g.DrawRoundRect(0.5f, 1.5f, 15f, 13f, 2f, 2f, a);
                    using (SKPaint s = Rel(Apaga(Color.FromArgb(250, 220, 110), apagado))) g.DrawCircle(5, 6, 1.8f, s);
                    using (SKPaint m = Rel(Apaga(Color.FromArgb(40, 100, 80), apagado))) using (SKPath p = new SKPath()) { p.MoveTo(1.5f, 13.5f); p.LineTo(6f, 8.5f); p.LineTo(9f, 11.5f); p.LineTo(11.5f, 9f); p.LineTo(14.5f, 13.5f); p.Close(); g.DrawPath(p, m); }
                    break;
                case GIco.Musica:
                    using (SKPaint a = Rel(azul)) g.DrawRoundRect(0.5f, 0.5f, 15f, 15f, 3f, 3f, a);
                    using (SKPaint n = Rel(blanco)) { g.DrawCircle(6f, 11.5f, 2f, n); g.DrawCircle(11.5f, 10f, 2f, n); }
                    using (SKPaint l = Lin(blanco, 1.2f)) { g.DrawLine(7.8f, 11f, 7.8f, 3.5f, l); g.DrawLine(13.3f, 9.5f, 13.3f, 3f, l); g.DrawLine(7.8f, 3.5f, 13.3f, 3f, l); }
                    break;
                case GIco.MusicaLugar:
                    Icono(g, GIco.Musica, 0, 0, 14f, apagado);
                    using (SKPaint c = Rel(Apaga(Color.FromArgb(244, 190, 78), apagado))) g.DrawRoundRect(9f, 9.5f, 6.5f, 5.5f, 1.2f, 1.2f, c);
                    using (SKPaint l = Lin(Apaga(Color.FromArgb(244, 190, 78), apagado), 1.1f)) { using (SKPath p = new SKPath()) { p.MoveTo(10.4f, 9.5f); p.LineTo(10.4f, 8f); p.CubicTo(10.4f, 6.2f, 14.1f, 6.2f, 14.1f, 8f); p.LineTo(14.1f, 9.5f); g.DrawPath(p, l); } }
                    break;
                case GIco.Llave:
                    using (SKPaint l = Lin(oro, 1.8f)) { g.DrawCircle(4.5f, 8f, 3.2f, l); g.DrawLine(7.7f, 8f, 15f, 8f, l); g.DrawLine(12.5f, 8f, 12.5f, 11.5f, l); g.DrawLine(15f, 8f, 15f, 10.5f, l); }
                    break;
                case GIco.Datos:
                    using (SKPaint a = Rel(Apaga(Color.FromArgb(176, 112, 40), apagado))) g.DrawRoundRect(0.5f, 0.5f, 15f, 15f, 3f, 3f, a);
                    using (SKPaint l = Lin(Apaga(Color.FromArgb(255, 214, 140), apagado), 1.6f)) { g.DrawCircle(8f, 8f, 3.3f, l); g.DrawLine(8f, 2.2f, 8f, 4.2f, l); g.DrawLine(8f, 11.8f, 8f, 13.8f, l); g.DrawLine(2.2f, 8f, 4.2f, 8f, l); g.DrawLine(11.8f, 8f, 13.8f, 8f, l); }
                    break;
                case GIco.Usb:
                    using (SKPaint a = Rel(Apaga(Color.FromArgb(66, 98, 176), apagado))) g.DrawRoundRect(0.5f, 4f, 11.5f, 8f, 1.8f, 1.8f, a);
                    using (SKPaint b = Rel(Apaga(Color.FromArgb(190, 200, 225), apagado))) g.DrawRect(12f, 6f, 3.5f, 4f, b);
                    using (SKPaint c = Rel(Apaga(Color.FromArgb(20, 30, 70), apagado))) g.DrawRect(2.5f, 6.5f, 3f, 3f, c);
                    break;
                case GIco.Papelera:
                case GIco.Borrar:
                    using (SKPaint a = Rel(rojo)) { g.DrawRoundRect(3f, 4.5f, 10f, 10.5f, 1.4f, 1.4f, a); g.DrawRoundRect(1.5f, 2.5f, 13f, 2f, 1f, 1f, a); g.DrawRoundRect(6f, 0.6f, 4f, 2f, 0.8f, 0.8f, a); }
                    using (SKPaint l = Lin(Apaga(Color.FromArgb(40, 20, 28), apagado), 1f)) { g.DrawLine(6.2f, 7f, 6.2f, 13f, l); g.DrawLine(9.8f, 7f, 9.8f, 13f, l); }
                    break;
                case GIco.Copiar:
                    using (SKPaint l = Lin(blanco, 1.7f)) { g.DrawLine(8f, 1.5f, 8f, 10f, l); g.DrawLine(4.2f, 6.8f, 8f, 10.5f, l); g.DrawLine(11.8f, 6.8f, 8f, 10.5f, l); g.DrawLine(2f, 14f, 14f, 14f, l); }
                    break;
                case GIco.Ver:
                    using (SKPaint l = Lin(blanco, 1.5f)) { using (SKPath p = new SKPath()) { p.MoveTo(1f, 8f); p.CubicTo(4f, 2.6f, 12f, 2.6f, 15f, 8f); p.CubicTo(12f, 13.4f, 4f, 13.4f, 1f, 8f); g.DrawPath(p, l); } g.DrawCircle(8f, 8f, 2.2f, l); }
                    break;
                case GIco.Abrir:
                    using (SKPaint l = Lin(blanco, 1.7f)) { g.DrawLine(2f, 8f, 13f, 8f, l); g.DrawLine(9f, 4f, 13f, 8f, l); g.DrawLine(9f, 12f, 13f, 8f, l); }
                    break;
                case GIco.Renombrar:
                    using (SKPaint l = Lin(blanco, 1.6f)) { g.DrawLine(3f, 13f, 4f, 10f, l); g.DrawLine(4f, 10f, 11.5f, 2.5f, l); g.DrawLine(13.5f, 4.5f, 6f, 12f, l); g.DrawLine(3f, 13f, 6f, 12f, l); g.DrawLine(11.5f, 2.5f, 13.5f, 4.5f, l); }
                    break;
                case GIco.Nuevo:
                    using (SKPaint l = Lin(blanco, 1.8f)) { g.DrawLine(8f, 2.5f, 8f, 13.5f, l); g.DrawLine(2.5f, 8f, 13.5f, 8f, l); }
                    break;
                case GIco.Marcar:
                    using (SKPaint l = Lin(blanco, 1.4f)) { g.DrawRoundRect(1.5f, 1.5f, 13f, 13f, 2f, 2f, l); g.DrawLine(4.5f, 8.2f, 7f, 10.8f, l); g.DrawLine(7f, 10.8f, 11.8f, 5.2f, l); }
                    break;
                case GIco.Desmarcar:
                    using (SKPaint l = Lin(blanco, 1.4f)) g.DrawRoundRect(1.5f, 1.5f, 13f, 13f, 2f, 2f, l);
                    break;
                case GIco.Cancelar:
                    using (SKPaint l = Lin(blanco, 2f)) { g.DrawLine(3f, 3f, 13f, 13f, l); g.DrawLine(13f, 3f, 3f, 13f, l); }
                    break;
                case GIco.Devolver:
                    using (SKPaint l = Lin(blanco, 1.7f)) { g.DrawLine(14f, 8f, 3f, 8f, l); g.DrawLine(7f, 4f, 3f, 8f, l); g.DrawLine(7f, 12f, 3f, 8f, l); }
                    break;
                case GIco.Atras:
                    using (SKPaint a = Rel(blanco)) using (SKPath p = new SKPath()) { p.MoveTo(10.5f, 3f); p.LineTo(10.5f, 13f); p.LineTo(4f, 8f); p.Close(); g.DrawPath(p, a); }
                    break;
                case GIco.Sube:
                    using (SKPaint a = Rel(blanco)) using (SKPath p = new SKPath()) { p.MoveTo(3f, 10.5f); p.LineTo(13f, 10.5f); p.LineTo(8f, 4f); p.Close(); g.DrawPath(p, a); }
                    break;
                case GIco.Cuadricula:
                    using (SKPaint a = Rel(blanco)) { g.DrawRect(2f, 2f, 5f, 5f, a); g.DrawRect(9f, 2f, 5f, 5f, a); g.DrawRect(2f, 9f, 5f, 5f, a); g.DrawRect(9f, 9f, 5f, 5f, a); }
                    break;
                case GIco.Lista:
                    using (SKPaint l = Lin(blanco, 1.7f)) { g.DrawLine(2.5f, 4f, 13.5f, 4f, l); g.DrawLine(2.5f, 8f, 13.5f, 8f, l); g.DrawLine(2.5f, 12f, 13.5f, 12f, l); }
                    break;
            }
            g.Restore();
        }

        // el dibujito de un archivo de la lista
        internal static GIco DeEntrada(RocolaOsEntrada e)
        {
            if (e.Carpeta) return GIco.Carpeta;
            if (e.Llave) return GIco.Llave;
            string x = System.IO.Path.GetExtension(e.Nombre).ToLowerInvariant();
            switch (x)
            {
                case ".txt": case ".cfg": case ".conf": case ".lrc": case ".md": case ".log": case ".json": case ".ini": case ".csv": return GIco.Texto;
                case ".jpg": case ".jpeg": case ".png": case ".bmp": case ".gif": case ".webp": return GIco.Imagen;
                case ".mp3": case ".wav": case ".flac": case ".ogg": case ".m4a": case ".wma": return GIco.Musica;
                default: return GIco.Otro;
            }
        }
    }

    // ======================================================================= UN BOTON (con su dibujito)
    internal sealed class GBoton : IPieza, IUnicaAtiendeEscape, IDisposable
    {
        private readonly CajaPieza caja;
        CajaPieza IPieza.Caja { get { return caja; } }
        internal string Texto = ""; internal GIco Ico; internal GLetras L;
        // 0 de siempre, 1 verde (copiar la musica), 2 rojo (cancelar), 3 rojo suave (a la papelera), 4 elegido (la vista que se usa), 5 solo texto (una nota, no es un boton)
        internal int Estilo;
        internal bool Cuadrado;   // solo el dibujito (las flechas y las vistas)
        internal Func<bool> EscapeFn;
        internal event Action Click;
        internal Action ClickHaz;   // lo que hace ahora (lo cambia el gestor segun donde se este)
        private bool encima;
        internal void Visible(bool v) { if (caja.VisiblePropio != v) caja.Visible = v; }
        internal GBoton(GLetras l, bool seleccionable) { L = l; caja = new CajaPieza(this, 0, 0); caja.RepintaConMedida = true; caja.Seleccionable = seleccionable; caja.Transparente = true; caja.BackColor = Color.Transparent; caja.TabStop = seleccionable; caja.Mano = true; }
        public void Dispose() { caja.Desecha(null); }
        internal bool Enabled { get { return caja.Enabled; } set { if (caja.Enabled != value) caja.Enabled = value; } }
        internal void Pon(string texto, GIco ico, int estilo, string nombre)
        {
            if (Texto != texto || Ico != ico || Estilo != estilo) { Texto = texto; Ico = ico; Estilo = estilo; caja.Invalidate(); }
            if (nombre != null) caja.Name = nombre;
        }
        internal int AnchoIdeal() { return Estilo == 5 ? (int)Math.Ceiling(GDib.Ancho(Texto, L.C)) + 4 : Cuadrado ? 30 : 20 + (Ico != GIco.Nada ? 22 : 0) + (int)Math.Ceiling(GDib.Ancho(Texto, L.B)) + 2; }
        internal void Pulsa() { if (Enabled) { Action h = Click; if (h != null) h(); Action k = ClickHaz; if (k != null) k(); } }
        public bool AtiendeEscape() { return EscapeFn != null && EscapeFn(); }

        void IPieza.RatonEntra() { encima = true; caja.Invalidate(); }
        void IPieza.RatonSale() { encima = false; caja.Invalidate(); }
        void IPieza.RatonAbajo(Raton e) { if (Estilo != 5 && caja.Seleccionable) caja.Focus(); }
        void IPieza.Clic(Raton e) { if (e.Button == BotonRaton.Left && Estilo != 5) Pulsa(); }
        bool IPieza.QuiereTecla(Tecla k) { return k == Tecla.Space; }
        void IPieza.TeclaAbajo(PulsoTecla e)
        {
            if (!Enabled) return;
            if (e.KeyCode == Tecla.Space || e.KeyCode == Tecla.Enter) { Pulsa(); e.Handled = true; e.SuppressKeyPress = true; }
        }
        void IPieza.AlRecibirFoco() { caja.Invalidate(); }
        void IPieza.AlPerderFoco() { caja.Invalidate(); }
        private static Color Aclara(Color c, float t) { return Color.FromArgb(c.A, (int)(c.R + (255 - c.R) * t), (int)(c.G + (255 - c.G) * t), (int)(c.B + (255 - c.B) * t)); }
        void IPieza.PintaContenido(SKCanvas g)
        {
            int w = caja.Bounds.Width, h = caja.Bounds.Height;
            if (Estilo == 5) { GDib.Texto(g, Texto, L.C, GDib.Tenue, 0, (h - GDib.Alto(L.C)) / 2f); return; }
            bool on = Enabled;
            Color rel, bor, tx = Color.White;
            switch (Estilo)
            {
                case 1: rel = Color.FromArgb(34, 104, 74); bor = Color.FromArgb(70, 170, 122); break;
                case 2: rel = Color.FromArgb(104, 38, 42); bor = Color.FromArgb(178, 76, 76); break;
                case 3: rel = Color.FromArgb(52, 32, 48); bor = Color.FromArgb(116, 66, 76); tx = Color.FromArgb(255, 176, 164); break;
                case 4: rel = Color.FromArgb(30, 70, 122); bor = GDib.Acento; break;
                default: rel = Color.FromArgb(34, 42, 84); bor = Color.FromArgb(70, 82, 138); break;
            }
            if (!on) { rel = Estilo == 1 ? Color.FromArgb(24, 44, 44) : Color.FromArgb(22, 28, 50); bor = Estilo == 1 ? Color.FromArgb(40, 70, 62) : Color.FromArgb(44, 52, 88); tx = Color.FromArgb(98, 106, 130); }
            else if (encima) rel = Aclara(rel, 0.14f);
            if (on && caja.Focused) bor = Aclara(bor, 0.45f);
            RocolaOsPinta.Caja(g, new Rectangle(0, 0, w - 1, h - 1), rel, bor, on && caja.Focused ? 2f : 1f);
            float sx = Cuadrado ? (w - 16) / 2f : 11f;
            if (Ico != GIco.Nada) GDib.Icono(g, Ico, sx, (h - 16) / 2f, 16f, !on, on ? tx : (Color?)Color.FromArgb(98, 106, 130));
            if (!Cuadrado) GDib.Texto(g, Texto, L.B, tx, sx + (Ico != GIco.Nada ? 22 : 0), (h - GDib.Alto(L.B)) / 2f);
        }
    }

    // ======================================================================= LOS LUGARES (la columna de la izquierda)
    internal sealed class GLugar
    {
        internal string Id;                 // «datos», «musica», «usb:...», «papelera»
        internal string Nombre, L1, L2;     // el nombre y hasta dos lineas tenues
        internal GIco Ico;
        internal bool Gris, Cabecera, Nota; // sin lugar donde ir (con su motivo en L1), el titulo de un grupo, o una nota suelta («Ninguna conectada»)
        // (lo calcula la pieza)
        internal List<string> RNombre, RL1, RL2; internal int Y, Alto;
    }
    internal sealed class GLugares : IPieza, IUnicaAtiendeEscape, IDisposable
    {
        private readonly CajaPieza caja;
        CajaPieza IPieza.Caja { get { return caja; } }
        private readonly GLetras L;
        private List<GLugar> items = new List<GLugar>();
        private int sel = -1, anchoCalc = -1;
        internal event Action<int> Elige;      // el usuario eligio ese lugar (clic o flechas): hay que ir a el
        internal event Action Entra;           // Intro: a los archivos
        internal GLugares(GLetras l) { L = l; caja = new CajaPieza(this, 0, 0); caja.RepintaConMedida = true; caja.Seleccionable = true; caja.Transparente = true; caja.BackColor = Color.Transparent; caja.Name = "UnicaLugares"; }
        public void Dispose() { caja.Desecha(null); }
        public bool AtiendeEscape() { return false; }   // desde los lugares, Escape cierra la ventana
        internal bool Focus() { return caja.Focus(); }
        internal int Sel { get { return sel; } }
        internal void Pon(List<GLugar> l, int elegido)
        {
            items = l ?? new List<GLugar>(); sel = elegido; anchoCalc = -1; caja.Invalidate();
        }
        internal void PonSel(int i) { if (i != sel) { sel = i; caja.Invalidate(); } }
        private void Calcula()
        {
            int w = caja.Bounds.Width; if (w == anchoCalc) return; anchoCalc = w;
            int y = 10, tx = w - 56;
            foreach (GLugar it in items)
            {
                it.Y = y;
                if (it.Cabecera) { it.Alto = 22; y += it.Alto; continue; }
                if (it.Nota) { it.RNombre = GDib.Lineas(it.Nombre, L.C, w - 26, 2); it.Alto = 8 + it.RNombre.Count * 13; y += it.Alto + 2; continue; }
                it.RNombre = GDib.Lineas(it.Nombre, L.B, tx, 2); it.RL1 = GDib.Lineas(it.L1, L.C, tx, 2); it.RL2 = GDib.Lineas(it.L2, L.C, tx, 1);
                it.Alto = Math.Max(46, 10 + it.RNombre.Count * 15 + (it.RL1.Count + it.RL2.Count) * 13 + 4);
                y += it.Alto + 4;
            }
        }
        private int En(int y) { Calcula(); for (int i = 0; i < items.Count; i++) if (!items[i].Cabecera && !items[i].Nota && y >= items[i].Y && y < items[i].Y + items[i].Alto) return i; return -1; }
        private int Vecino(int desde, int paso) { for (int i = desde + paso; i >= 0 && i < items.Count; i += paso) if (!items[i].Cabecera && !items[i].Nota) return i; return -1; }
        private void Va(int i) { if (i < 0 || i == sel) return; sel = i; caja.Invalidate(); Action<int> h = Elige; if (h != null) h(i); }

        bool IPieza.QuiereTecla(Tecla k)
        {
            Tecla c = k & Tecla.KeyCode; if ((k & (Tecla.Control | Tecla.Alt)) != 0) return false;
            if (c == Tecla.Up) return Vecino(sel, -1) >= 0;
            if (c == Tecla.Down) return Vecino(sel, 1) >= 0;
            return c == Tecla.Enter;
        }
        void IPieza.TeclaAbajo(PulsoTecla e)
        {
            if (!caja.Enabled) return;
            if (e.KeyCode == Tecla.Up) { Va(Vecino(sel, -1)); e.SuppressKeyPress = true; }
            else if (e.KeyCode == Tecla.Down) { Va(Vecino(sel, 1)); e.SuppressKeyPress = true; }
            else if (e.KeyCode == Tecla.Enter) { Action h = Entra; if (h != null) h(); e.SuppressKeyPress = true; }
        }
        void IPieza.RatonAbajo(Raton e) { caja.Focus(); if (e.Button == BotonRaton.Left) { int i = En(e.Y); if (i >= 0) { if (i == sel) { Action h = Elige2; if (h != null) h(); } else Va(i); } } }
        internal event Action Elige2;   // un clic en el que ya esta elegido: volver a su raiz
        void IPieza.AlRecibirFoco() { caja.Invalidate(); }
        void IPieza.AlPerderFoco() { caja.Invalidate(); }
        void IPieza.PintaContenido(SKCanvas g)
        {
            Calcula();
            int w = caja.Bounds.Width, h = caja.Bounds.Height;
            RocolaOsPinta.Caja(g, new Rectangle(0, 0, w - 1, h - 1), GDib.Panel, caja.Focused ? Color.FromArgb(110, 140, 210) : GDib.Borde, caja.Focused ? 2f : 1f);
            for (int i = 0; i < items.Count; i++)
            {
                GLugar it = items[i];
                if (it.Cabecera) { GDib.Texto(g, it.Nombre, L.CB, GDib.Tenue, 14, it.Y + 3); continue; }
                if (it.Nota) { for (int k = 0; k < it.RNombre.Count; k++) GDib.Texto(g, it.RNombre[k], L.C, GDib.Apagado, 14, it.Y + 4 + k * 13); continue; }
                if (i == sel) RocolaOsPinta.Caja(g, new Rectangle(7, it.Y, w - 16, it.Alto - 1), GDib.Elegido, caja.Focused ? GDib.Acento : Color.FromArgb(80, 140, 200), 1f);
                GDib.Icono(g, it.Ico, 16, it.Y + (it.Alto - 22) / 2f, 22f, it.Gris);
                float tx = 46, y = it.Y + 6;
                Color cn = it.Gris ? GDib.Apagado : GDib.Normal;
                foreach (string s in it.RNombre) { GDib.Texto(g, s, L.B, cn, tx, y); y += 15; }
                foreach (string s in it.RL1) { GDib.Texto(g, s, L.C, it.Gris ? Color.FromArgb(120, GDib.Ambar.R, GDib.Ambar.G, GDib.Ambar.B) : GDib.Tenue, tx, y); y += 13; }
                foreach (string s in it.RL2) { GDib.Texto(g, s, L.C, GDib.Tenue, tx, y); y += 13; }
            }
        }
    }

    // ======================================================================= LA RUTA (tocable)
    internal sealed class GMigas : IPieza, IDisposable
    {
        private readonly CajaPieza caja;
        CajaPieza IPieza.Caja { get { return caja; } }
        private readonly GLetras L;
        private List<string> partes = new List<string>();
        private readonly List<Rectangle> zonas = new List<Rectangle>(); private readonly List<int> niveles = new List<int>();
        internal event Action<int> Va;   // un tramo tocado: el nivel (0 = el lugar, 1 = su primera carpeta...)
        internal GMigas(GLetras l) { L = l; caja = new CajaPieza(this, 0, 0); caja.RepintaConMedida = true; caja.Seleccionable = false; caja.TabStop = false; caja.Transparente = true; caja.BackColor = Color.Transparent; caja.Name = "UnicaMigas"; }
        public void Dispose() { caja.Desecha(null); }
        internal void Pon(List<string> p) { partes = p ?? new List<string>(); caja.Invalidate(); }
        void IPieza.Clic(Raton e)
        {
            if (e.Button != BotonRaton.Left) return;
            for (int i = 0; i < zonas.Count; i++) if (zonas[i].Contains(e.X, e.Y) && niveles[i] < partes.Count - 1) { Action<int> h = Va; if (h != null) h(niveles[i]); return; }
        }
        void IPieza.PintaContenido(SKCanvas g)
        {
            int w = caja.Bounds.Width, h = caja.Bounds.Height;
            RocolaOsPinta.Caja(g, new Rectangle(0, 0, w - 1, h - 1), Color.FromArgb(24, 30, 60), GDib.Borde, 1f);
            zonas.Clear(); niveles.Clear();
            // si no cabe, se quitan los tramos de la izquierda (lo que importa es donde se esta)
            int desde = 0; float disp = w - 24;
            while (desde < partes.Count - 1 && Total(desde) > disp) desde++;
            float x = 12; float ty = (h - GDib.Alto(L.N)) / 2f;
            if (desde > 0) { GDib.Texto(g, "...", L.N, GDib.Tenue, x, ty); x += GDib.Ancho("...", L.N) + 6; GDib.Texto(g, "›", L.N, GDib.Apagado, x, ty); x += 16; }
            for (int i = desde; i < partes.Count; i++)
            {
                bool ult = i == partes.Count - 1;
                string s = partes[i];
                float aw = Math.Max(8, Math.Min(GDib.Ancho(s, ult ? L.B : L.N), disp - (x - 12)));
                s = GDib.Recorta(s, ult ? L.B : L.N, aw);
                float sw = GDib.Ancho(s, ult ? L.B : L.N);
                if (ult) RocolaOsPinta.Caja(g, new Rectangle((int)x - 6, 4, (int)sw + 12, h - 9), Color.FromArgb(36, 46, 92), Color.FromArgb(36, 46, 92), 1f);
                GDib.Texto(g, s, ult ? L.B : L.N, ult ? Color.FromArgb(236, 242, 255) : GDib.Tenue, x, ty);
                zonas.Add(new Rectangle((int)x - 4, 0, (int)sw + 8, h)); niveles.Add(i);
                x += sw + 6;
                if (!ult) { GDib.Texto(g, "›", L.N, GDib.Apagado, x, ty); x += 16; }
            }
        }
        private float Total(int desde)
        {
            float t = desde > 0 ? 40 : 0;
            for (int i = desde; i < partes.Count; i++) t += GDib.Ancho(partes[i], i == partes.Count - 1 ? L.B : L.N) + (i < partes.Count - 1 ? 22 : 12);
            return t;
        }
    }

    // ======================================================================= EL ESTADO: una linea (o el progreso de la copia)
    internal sealed class GEstado : IPieza, IDisposable
    {
        private readonly CajaPieza caja;
        CajaPieza IPieza.Caja { get { return caja; } }
        private readonly GLetras L;
        internal Color Punto = GDib.Tenue, ColorResto = GDib.Tenue;
        internal string Sujeto = "", Resto = "";
        // el progreso (si Titulo no es null se pinta en vez de la linea)
        internal string Titulo, Detalle; internal double Fraccion; internal Color Acento = GDib.Acento;
        internal GEstado(GLetras l) { L = l; caja = new CajaPieza(this, 0, 0); caja.RepintaConMedida = true; caja.Seleccionable = false; caja.TabStop = false; caja.Transparente = true; caja.BackColor = Color.Transparent; caja.Name = "UnicaEstado"; }
        public void Dispose() { caja.Desecha(null); }
        // lo que se ve, para las pruebas y para saber si hay que repintar
        internal string Texto { get { return Titulo != null ? Titulo + " | " + Detalle : Sujeto + (Resto.Length > 0 ? (Sujeto.Length > 0 ? " · " : "") + Resto : ""); } }
        internal bool Pon(Color punto, string sujeto, string resto, Color? colorResto = null)
        {
            Color cr = colorResto ?? GDib.Tenue;
            if (Titulo == null && Punto == punto && Sujeto == sujeto && Resto == resto && ColorResto == cr) return false;
            Titulo = null; Punto = punto; Sujeto = sujeto ?? ""; Resto = resto ?? ""; ColorResto = cr; caja.Invalidate(); return true;
        }
        internal bool PonProgreso(string titulo, string detalle, double fr, Color acento)
        {
            int p0 = (int)(Fraccion * 100); int p1 = (int)(fr * 100);
            if (Titulo == titulo && Detalle == detalle && p0 == p1) { Fraccion = fr; return false; }
            Titulo = titulo; Detalle = detalle; Fraccion = fr; Acento = acento; caja.Invalidate(); return true;
        }
        void IPieza.PintaContenido(SKCanvas g)
        {
            int w = caja.Bounds.Width, h = caja.Bounds.Height;
            PinturaXp.Rellena(g, new Rectangle(0, 0, w, 1), Color.FromArgb(34, 44, 84));
            if (Titulo != null)
            {
                string pc = (int)(Fraccion * 100) + " %";
                float tw = GDib.Ancho(Titulo, L.B), pw = GDib.Ancho(pc, L.N);
                GDib.Texto(g, Titulo, L.B, GDib.Normal, 0, 8);
                float bx = tw + 20, bw = w - bx - pw - 16;
                RocolaOsPinta.Caja(g, new Rectangle((int)bx, 13, (int)bw, 6), Color.FromArgb(34, 42, 80), Color.FromArgb(34, 42, 80), 1f);
                int fw = (int)(bw * Math.Max(0, Math.Min(1, Fraccion)));
                if (fw > 2) RocolaOsPinta.Caja(g, new Rectangle((int)bx, 13, fw, 6), Acento, Acento, 1f);
                GDib.Texto(g, pc, L.N, GDib.Normal, w - pw, 8);
                GDib.Texto(g, GDib.Recorta(Detalle ?? "", L.C, w), L.C, GDib.Tenue, 0, 34);
                return;
            }
            using (SKPaint p = PinturaXp.Pincel(Punto)) { p.IsAntialias = true; g.DrawCircle(6, 17, 4f, p); }
            float x = 18; float y = 9;
            if (Sujeto.Length > 0) { string s = GDib.Recorta(Sujeto, L.B, w - x); GDib.Texto(g, s, L.B, GDib.Normal, x, y); x += GDib.Ancho(s, L.B) + (Resto.Length > 0 ? 6 : 0); }
            if (Resto.Length > 0 && w - x > 20) GDib.Texto(g, GDib.Recorta((Sujeto.Length > 0 ? "· " : "") + Resto, L.N, w - x), L.N, ColorResto, x, y);
        }
    }

    // ======================================================================= LOS ARCHIVOS (iconos o lista) Y SU MENU
    internal sealed class GMenuItem
    {
        internal string Texto; internal GIco Ico; internal Action Accion; internal bool Habilitado = true, Separador, Peligro;
        internal static GMenuItem Linea() { return new GMenuItem { Separador = true }; }
    }
    internal sealed class GArchivos : IPieza, IUnicaAtiendeEscape, IDisposable
    {
        private readonly CajaPieza caja;
        CajaPieza IPieza.Caja { get { return caja; } }
        private readonly GLetras L;
        internal List<RocolaOsEntrada> Items = new List<RocolaOsEntrada>();
        internal int Vista;                       // 0 iconos, 1 lista
        internal HashSet<string> Marcas;          // las rutas marcadas (null: sin casillas)
        internal Func<RocolaOsEntrada, bool> Tenue;   // lo que se ve apagado (en la USB, lo que no es musica: se mira, no se copia)
        internal Func<bool> HaySitioParaCrear;
        internal Func<RocolaOsEntrada, List<GMenuItem>> MenuFn;   // el menu de un archivo (null: el del fondo)
        internal string TituloFecha = "Fecha", Vacia = "(vacía)";
        internal event Action Elegido, Abre, Marca, Foco2;
        internal Func<bool> EscapeFn;             // Escape: true si subio una carpeta o llevo a los lugares
        internal event Action Atras;              // Retroceso
        private int sel = -1, top;                // top: la fila de arriba (iconos: fila de celdas; lista: renglon)
        private List<GMenuItem> menu; private Rectangle menuR; private int menuSel = -1;
        private string busca = ""; private long ultimaLetra;
        internal const int CW = 114, CH = 94, Pad = 8, FilaL = 27, CabL = 28;
        internal GArchivos(GLetras l) { L = l; caja = new CajaPieza(this, 0, 0); caja.RepintaConMedida = true; caja.Seleccionable = true; caja.Transparente = true; caja.BackColor = Color.Transparent; caja.Name = "UnicaArchivos"; }
        public void Dispose() { caja.Desecha(null); }
        internal bool Focus() { return caja.Focus(); }
        internal bool MenuAbierto { get { return menu != null; } }
        internal int Elegida { get { return sel; } set { sel = Math.Max(-1, Math.Min(value, Items.Count - 1)); AVista(); caja.Invalidate(); } }
        internal RocolaOsEntrada LaElegida { get { return sel >= 0 && sel < Items.Count ? Items[sel] : null; } }
        internal void Pon(List<RocolaOsEntrada> l, int elegida) { Items = l ?? new List<RocolaOsEntrada>(); top = 0; sel = -1; menu = null; Elegida = elegida; }
        internal void Repinta() { caja.Invalidate(); }
        private int Cols { get { return Math.Max(1, (caja.Bounds.Width - 2 * Pad) / CW); } }
        private int FilasVis { get { return Math.Max(1, (caja.Bounds.Height - 2 * Pad + 2) / CH); } }
        private int RenglonesVis { get { return Math.Max(1, (caja.Bounds.Height - CabL - 6) / FilaL); } }
        private int Unidad(int i) { return Vista == 0 ? i / Cols : i; }
        private int Visibles { get { return Vista == 0 ? FilasVis : RenglonesVis; } }
        private int MaxTop { get { int total = Vista == 0 ? (Items.Count + Cols - 1) / Cols : Items.Count; return Math.Max(0, total - Visibles); } }
        private void AVista()
        {
            if (sel < 0) { top = 0; return; }
            int u = Unidad(sel);
            if (u < top) top = u;
            if (u >= top + Visibles) top = u - Visibles + 1;
            top = Math.Max(0, Math.Min(top, MaxTop));
        }
        private void Elige(int i)
        {
            if (i < 0 || i >= Items.Count) return;
            int a = sel; sel = i; AVista(); caja.Invalidate();
            if (a != sel) { Action h = Elegido; if (h != null) h(); }
        }
        private Rectangle Celda(int i) { int c = i % Cols, f = i / Cols - top; return new Rectangle(Pad + c * CW, Pad + f * CH, CW - 3, CH - 2); }
        private int EnPunto(int x, int y)
        {
            if (Vista == 0)
            {
                if (x < Pad || y < Pad) return -1;
                int c = (x - Pad) / CW, f = (y - Pad) / CH;
                if (c >= Cols || f >= FilasVis) return -1;
                int i = (top + f) * Cols + c; return i < Items.Count ? i : -1;
            }
            if (y < CabL + 2) return -1;
            int k = top + (y - CabL - 2) / FilaL; return k < Items.Count ? k : -1;
        }
        // si esta tecla mueve algo (si no, la hoja la usa para pasar de una zona a otra)
        private int Destino(Tecla c)
        {
            int n = Items.Count; if (n == 0) return -1;
            int s = sel < 0 ? 0 : sel;
            if (Vista == 0)
            {
                int cols = Cols;
                switch (c)
                {
                    case Tecla.Left: return sel > 0 ? sel - 1 : -1;
                    case Tecla.Right: return sel < n - 1 ? sel + 1 : -1;
                    case Tecla.Up: return sel >= cols ? sel - cols : -1;
                    case Tecla.Down: return sel < 0 ? 0 : (sel + cols < n ? sel + cols : (sel / cols < (n - 1) / cols ? n - 1 : -1));
                }
            }
            else
            {
                switch (c)
                {
                    case Tecla.Up: return sel > 0 ? sel - 1 : -1;
                    case Tecla.Down: return sel < 0 ? 0 : (sel < n - 1 ? sel + 1 : -1);
                }
            }
            switch (c)
            {
                case Tecla.PageUp: return Math.Max(0, s - Visibles * (Vista == 0 ? Cols : 1));
                case Tecla.PageDown: return Math.Min(n - 1, s + Visibles * (Vista == 0 ? Cols : 1));
                case Tecla.Home: return 0;
                case Tecla.End: return n - 1;
            }
            return -1;
        }

        public bool AtiendeEscape()
        {
            if (menu != null) { menu = null; caja.Invalidate(); return true; }
            Func<bool> f = EscapeFn; return f != null && f();
        }
        // ---------------------------------------------------------------- el menu
        internal void AbreMenu(int x, int y)
        {
            List<GMenuItem> m = MenuFn != null ? MenuFn(LaElegida) : null;
            if (m == null || m.Count == 0) return;
            int w = 214, h = 8;
            foreach (GMenuItem it in m) h += it.Separador ? 9 : 28;
            x = Math.Max(2, Math.Min(x, caja.Bounds.Width - w - 2)); y = Math.Max(2, Math.Min(y, caja.Bounds.Height - h - 2));
            menu = m; menuR = new Rectangle(x, y, w, h); menuSel = -1;
            for (int i = 0; i < m.Count; i++) if (!m[i].Separador && m[i].Habilitado) { menuSel = i; break; }
            caja.Invalidate();
        }
        private int MenuEn(int x, int y)
        {
            if (menu == null || !menuR.Contains(x, y)) return -1;
            int yy = menuR.Y + 4;
            for (int i = 0; i < menu.Count; i++) { int hh = menu[i].Separador ? 9 : 28; if (y >= yy && y < yy + hh) return menu[i].Separador ? -1 : i; yy += hh; }
            return -1;
        }
        private void MenuMueve(int paso)
        {
            if (menu == null) return;
            int i = menuSel;
            for (int k = 0; k < menu.Count; k++) { i += paso; if (i < 0) i = menu.Count - 1; if (i >= menu.Count) i = 0; if (!menu[i].Separador && menu[i].Habilitado) { menuSel = i; break; } }
            caja.Invalidate();
        }
        private void MenuEjecuta(int i)
        {
            if (menu == null || i < 0 || i >= menu.Count || menu[i].Separador || !menu[i].Habilitado) return;
            Action a = menu[i].Accion; menu = null; caja.Invalidate();
            if (a != null) a();
        }

        // ---------------------------------------------------------------- el teclado
        bool IPieza.QuiereTecla(Tecla k)
        {
            Tecla c = k & Tecla.KeyCode;
            if ((k & (Tecla.Control | Tecla.Alt)) != 0) return false;
            if (menu != null) return c == Tecla.Up || c == Tecla.Down || c == Tecla.Enter || c == Tecla.Space;
            if (c == Tecla.Apps || (c == Tecla.F10 && (k & Tecla.Shift) != 0)) return true;
            if (c == Tecla.Enter || c == Tecla.Back || c == Tecla.Space) return true;
            if (c == Tecla.Left || c == Tecla.Right || c == Tecla.Up || c == Tecla.Down || c == Tecla.PageUp || c == Tecla.PageDown || c == Tecla.Home || c == Tecla.End) return Destino(c) >= 0;
            return RocolaOsEditor.CaracterUs(c, (k & Tecla.Shift) != 0) != '\0' && (k & Tecla.Shift) == 0 && Items.Count > 0;
        }
        void IPieza.TeclaAbajo(PulsoTecla e)
        {
            if (!caja.Enabled || (e.KeyData & (Tecla.Control | Tecla.Alt)) != 0) return;
            Tecla c = e.KeyCode;
            if (menu != null)
            {
                if (c == Tecla.Up) MenuMueve(-1); else if (c == Tecla.Down) MenuMueve(1); else if (c == Tecla.Enter || c == Tecla.Space) MenuEjecuta(menuSel);
                e.SuppressKeyPress = true; return;
            }
            if (c == Tecla.Apps || (c == Tecla.F10 && (e.KeyData & Tecla.Shift) != 0))
            {
                int x = 40, y = 40;
                if (sel >= 0) { if (Vista == 0) { Rectangle r = Celda(sel); x = r.X + 50; y = r.Y + 40; } else { x = 80; y = CabL + 2 + (sel - top) * FilaL + 20; } }
                AbreMenu(x, y); e.SuppressKeyPress = true; return;
            }
            int d = Destino(c);
            if (d >= 0 && (c == Tecla.Left || c == Tecla.Right || c == Tecla.Up || c == Tecla.Down || c == Tecla.PageUp || c == Tecla.PageDown || c == Tecla.Home || c == Tecla.End)) { Elige(d); e.SuppressKeyPress = true; return; }
            switch (c)
            {
                case Tecla.Enter: { Action h = Abre; if (h != null && sel >= 0) h(); e.SuppressKeyPress = true; return; }
                case Tecla.Space: { if (Marcas != null && sel >= 0) { Action h = Marca; if (h != null) h(); } e.SuppressKeyPress = true; return; }
                case Tecla.Back: { Action h = Atras; if (h != null) h(); e.SuppressKeyPress = true; return; }
            }
            char ch = RocolaOsEditor.CaracterUs(c, false);   // lo que se escribe salta al nombre que empieza asi (como el Explorador)
            if (ch == '\0' || Items.Count == 0) return;
            long ahora = Environment.TickCount64;
            if (ahora - ultimaLetra > 1500) busca = "";
            ultimaLetra = ahora; busca += ch;
            for (int i = 0; i < Items.Count; i++) if (Items[i].Nombre.StartsWith(busca, StringComparison.OrdinalIgnoreCase)) { Elige(i); break; }
            e.SuppressKeyPress = true;
        }
        // ---------------------------------------------------------------- el raton
        void IPieza.RatonAbajo(Raton e)
        {
            caja.Focus();
            if (menu != null)
            {
                int m = MenuEn(e.X, e.Y);
                if (e.Button == BotonRaton.Left && m >= 0) { MenuEjecuta(m); return; }
                menu = null; caja.Invalidate();   // un clic fuera lo cierra (y no hace nada mas)
                if (menuR.Contains(e.X, e.Y)) return;
                if (e.Button != BotonRaton.Right) return;
            }
            int i = EnPunto(e.X, e.Y);
            if (e.Button == BotonRaton.Right)
            {
                if (i >= 0) Elige(i); else { sel = -1; caja.Invalidate(); Action h = Elegido; if (h != null) h(); }
                AbreMenu(e.X, e.Y); return;
            }
            if (e.Button != BotonRaton.Left) return;
            if (i < 0) return;
            if (Vista == 1 && Marcas != null && e.X < 30) { Elige(i); Action h = Marca; if (h != null) h(); return; }
            Elige(i);
        }
        void IPieza.RatonMueve(Raton e)
        {
            if (menu == null) return;
            int m = MenuEn(e.X, e.Y);
            if (m >= 0 && m != menuSel && menu[m].Habilitado) { menuSel = m; caja.Invalidate(); }
        }
        void IPieza.DobleClic(Raton e) { if (menu != null || e.Button != BotonRaton.Left) return; int i = EnPunto(e.X, e.Y); if (i >= 0 && i == sel) { Action h = Abre; if (h != null) h(); } }
        void IPieza.Rueda(Raton e)
        {
            e.Handled = true;
            int n = Math.Max(0, Math.Min(top - Math.Sign(e.Delta) * (Vista == 0 ? 1 : 3), MaxTop));
            if (n != top) { top = n; caja.Invalidate(); }
        }
        void IPieza.AlRecibirFoco() { caja.Invalidate(); Action h = Foco2; if (h != null) h(); }
        void IPieza.AlPerderFoco() { caja.Invalidate(); }

        // ---------------------------------------------------------------- el dibujo
        void IPieza.PintaContenido(SKCanvas g)
        {
            int w = caja.Bounds.Width, h = caja.Bounds.Height; bool foco = caja.Focused;
            RocolaOsPinta.Caja(g, new Rectangle(0, 0, w - 1, h - 1), GDib.Panel, foco ? Color.FromArgb(110, 140, 210) : GDib.Borde, foco ? 2f : 1f);
            if (Items.Count == 0) { GDib.TextoCentro(g, Vacia, L.N, GDib.Tenue, w / 2f, h / 2f - 8); }
            else if (Vista == 0) PintaIconos(g, w, h, foco); else PintaLista(g, w, h, foco);
            if (Items.Count > Visibles * (Vista == 0 ? Cols : 1) && MaxTop > 0)   // la barrita de donde se esta
            {
                int alto = h - 16, pul = Math.Max(24, alto * Visibles / Math.Max(1, Vista == 0 ? (Items.Count + Cols - 1) / Cols : Items.Count));
                int py = 8 + (alto - pul) * top / Math.Max(1, MaxTop);
                RocolaOsPinta.Caja(g, new Rectangle(w - 11, py, 5, pul), Color.FromArgb(70, 84, 132), Color.FromArgb(70, 84, 132), 1f);
            }
            if (menu != null) PintaMenu(g);
        }
        private bool Apagada(RocolaOsEntrada e) { return Tenue != null && Tenue(e); }
        private void PintaIconos(SKCanvas g, int w, int h, bool foco)
        {
            int cols = Cols;
            for (int f = 0; f < FilasVis; f++)
                for (int c = 0; c < cols; c++)
                {
                    int i = (top + f) * cols + c; if (i >= Items.Count) return;
                    RocolaOsEntrada en = Items[i]; Rectangle r = Celda(i); bool ap = Apagada(en);
                    if (i == sel) RocolaOsPinta.Caja(g, r, foco ? GDib.Elegido : Color.FromArgb(28, 38, 72), foco ? GDib.Acento : Color.FromArgb(70, 100, 160), 1f);
                    GDib.Icono(g, GDib.DeEntrada(en), r.X + (r.Width - 34) / 2f, r.Y + 9, 34f, ap);
                    List<string> ls = GDib.Lineas(en.Nombre, L.N, r.Width - 8, 2);
                    float y = r.Y + 50;
                    foreach (string s in ls) { GDib.TextoCentro(g, s, L.N, ap ? GDib.Apagado : GDib.Normal, r.X + r.Width / 2f, y); y += 14; }
                    if (!en.Carpeta && ls.Count < 3) GDib.TextoCentro(g, RocolaOsArchivos.Medida(en.Tamano), L.C, ap ? Color.FromArgb(86, 94, 118) : GDib.Tenue, r.X + r.Width / 2f, Math.Min(y, r.Bottom - 14));
                    if (Marcas != null && Marcas.Contains(en.Ruta)) GDib.Icono(g, GIco.Marcar, r.X + 4, r.Y + 4, 14f, false, GDib.Verde);
                }
        }
        private void PintaLista(SKCanvas g, int w, int h, bool foco)
        {
            int cTam = w - 190, cFecha = w - 150; int xn = Marcas != null ? 56 : 36;
            GDib.Texto(g, "Nombre", L.CB, GDib.Tenue, xn, 8);
            RocolaOsPinta.TextoDerecha(g, "Tamaño", L.CB, GDib.Tenue, cTam + 60, 8, GDib.Aj);
            RocolaOsPinta.TextoDerecha(g, TituloFecha, L.CB, GDib.Tenue, w - 16, 8, GDib.Aj);
            PinturaXp.Rellena(g, new Rectangle(8, CabL, w - 16, 1), GDib.Borde);
            for (int k = 0; k < RenglonesVis && top + k < Items.Count; k++)
            {
                int i = top + k; RocolaOsEntrada en = Items[i]; int y = CabL + 2 + k * FilaL; bool ap = Apagada(en);
                if (i == sel) RocolaOsPinta.Caja(g, new Rectangle(4, y, w - 18, FilaL - 2), foco ? GDib.Elegido : Color.FromArgb(28, 38, 72), foco ? GDib.Acento : Color.FromArgb(70, 100, 160), 1f);
                if (Marcas != null && !en.Carpeta && !ap)
                {
                    bool m = Marcas.Contains(en.Ruta);
                    RocolaOsPinta.Caja(g, new Rectangle(14, y + 5, 15, 15), m ? Color.FromArgb(46, 150, 106) : Color.FromArgb(24, 30, 62), m ? Color.FromArgb(120, 220, 170) : Color.FromArgb(86, 100, 150), 1f);
                    if (m) GDib.Icono(g, GIco.Marcar, 14, y + 5, 15f, false, Color.White);
                }
                GDib.Icono(g, GDib.DeEntrada(en), Marcas != null ? 36 : 12, y + 5, 16f, ap);
                Color c = ap ? GDib.Apagado : GDib.Normal;
                GDib.Texto(g, GDib.Recorta(en.Nombre + (en.Enlace ? "  (enlace)" : ""), L.N, cTam - xn - 20), L.N, c, xn + 20 - (Marcas != null ? 0 : 0), y + 5);
                if (!en.Carpeta) RocolaOsPinta.TextoDerecha(g, RocolaOsArchivos.Medida(en.Tamano), L.N, ap ? GDib.Apagado : GDib.Tenue, cTam + 60, y + 5, GDib.Aj);
                RocolaOsPinta.TextoDerecha(g, en.Fecha.ToString("dd-MM-yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture), L.N, ap ? GDib.Apagado : GDib.Tenue, w - 16, y + 5, GDib.Aj);
            }
        }
        private void PintaMenu(SKCanvas g)
        {
            RocolaOsPinta.Caja(g, new Rectangle(menuR.X + 2, menuR.Y + 3, menuR.Width, menuR.Height), Color.FromArgb(120, 0, 0, 0), Color.FromArgb(0, 0, 0, 0), 1f);
            RocolaOsPinta.Caja(g, menuR, Color.FromArgb(26, 34, 68), Color.FromArgb(84, 100, 160), 1f);
            int y = menuR.Y + 4;
            for (int i = 0; i < menu.Count; i++)
            {
                GMenuItem it = menu[i];
                if (it.Separador) { PinturaXp.Rellena(g, new Rectangle(menuR.X + 8, y + 4, menuR.Width - 16, 1), Color.FromArgb(56, 68, 118)); y += 9; continue; }
                if (i == menuSel && it.Habilitado) RocolaOsPinta.Caja(g, new Rectangle(menuR.X + 4, y, menuR.Width - 8, 26), Color.FromArgb(40, 72, 124), Color.FromArgb(40, 72, 124), 1f);
                Color c = !it.Habilitado ? Color.FromArgb(98, 106, 130) : it.Peligro ? Color.FromArgb(255, 176, 164) : Color.FromArgb(232, 238, 255);
                if (it.Ico != GIco.Nada) GDib.Icono(g, it.Ico, menuR.X + 12, y + 5, 16f, !it.Habilitado, c);
                GDib.Texto(g, it.Texto, L.N, c, menuR.X + 38, y + 6);
                y += 28;
            }
        }
    }
}
