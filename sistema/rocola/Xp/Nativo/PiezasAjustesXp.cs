// LAS PIEZAS PROPIAS DE LA VENTANA DE AJUSTES, movidas aqui (1-12-2026, ventana unica de ajustes, etapa 3) desde Codigo/Form1.Ajustes.cs y
// Codigo/Form1.EcualizadorDueno.cs, que se borraron con la ventana de Ctrl+F3 de XP: la tarjeta, el deslizador, el interruptor, el boton plano
// y la curva del ecualizador. Las usa la ventana unica (RocolaOs/RocolaOs.Unica*.cs) y las hojas que quedan de Rocola OS. SIN CAMBIAR NI UNA COMA
// de lo que hacen, y declaradas igual (clases anidadas privadas de Form1: asi siguen viendo ContornoRedondo, que es privado, y se siguen
// llamando Form1.Tarjeta, etc.). La otra mitad de cada una, la que le da a la caja lo que XP usaba de Control, esta en Nativo/PiezasAjustes.cs.
using System;
using System.Drawing; using Rocola.Nativo; using SkiaSharp;

namespace Rocola
{
    public partial class Form1
    {
        // TARJETA: el recuadro redondeado que agrupa unos cuantos ajustes bajo un titulo.
        private sealed class Tarjeta : Grupo   // EN LINUX: Panel -> Grupo (Nativo/Rotulo.cs): la tarjeta hereda del grupo de la rocola como heredaba del panel de WinForms
        {
            public string Titulo = "";
            public Color Acento = Color.FromArgb(120, 200, 255);
            private Rocola.Nativo.Letra fTitulo;   // EN LINUX: Font -> Letra (Nativo/Letras.cs)
            protected override void Dispose(bool d) { if (d && fTitulo != null) { fTitulo.Dispose(); fTitulo = null; } base.Dispose(d); }
            public Tarjeta()
            {
                ((IPieza)this).Caja.RepintaConMedida = true;   // EN LINUX: SetStyle(UserPaint | AllPaintingInWmPaint | OptimizedDoubleBuffer | ResizeRedraw): la hoja pinta cada pieza sola y en un bufer, siempre (UserPaint, AllPaintingInWmPaint, OptimizedDoubleBuffer); ResizeRedraw = RepintaConMedida, Selectable = Seleccionable y SupportsTransparentBackColor = Transparente de su caja (Nativo/Pieza.cs)
                BackColor = Color.Transparent;
            }
            protected override void Pinta(SKCanvas e)   // EN LINUX: OnPaint (de Panel) -> Pinta (de Grupo): el lienzo de la hoja con el origen en la tarjeta y recortado a ella (Nativo/Hoja.Pinta.cs)
            {
                SKCanvas g = e;   // EN LINUX: e.Graphics -> el lienzo (SkiaSharp)
                bool suave = true;   // EN LINUX: g.SmoothingMode = SmoothingMode.AntiAlias: el estado del Graphics en una variable (PORT_DIBUJO.md)
                AjusteLetra modoLetra = AjusteLetra.ClearTypeAjustada;   // EN LINUX: g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit
                Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
                using (SKPath pa = ContornoRedondo(r, 12))   // EN LINUX: GraphicsPath y RoundedPath (Form1.Fondo.cs) -> el SKPath de ContornoRedondo (Form1.Fondo.cs, ya traducida: el mismo trazo, par-impar y cerrado), soltado como en XP
                using (SKPaint b = PinturaXp.Pincel(Color.FromArgb(22, 28, 56)))   // EN LINUX: SolidBrush -> SKPaint con su color (Nativo/PinturaXp.cs, lo que GDI+ hace con un pincel)
                using (SKPaint pn = PinturaXp.Pluma(Color.FromArgb(46, 58, 104), 1f))   // EN LINUX: new Pen(color): ancho 1, esquinas en inglete y puntas planas (Nativo/PinturaXp.cs)
                { Pixel.Rellena(g, pa, b, suave); Pixel.Traza(g, pa, pn, suave); }   // EN LINUX: FillPath y DrawPath (Nativo/Pixel.cs) con ese SKPath, directo
                if (!string.IsNullOrEmpty(Titulo))
                {
                    using (SKPaint ac = PinturaXp.Pincel(Acento))   // EN LINUX: SolidBrush -> SKPaint
                    using (SKPath ba = ContornoRedondo(new Rectangle(16, 15, 4, 14), 2))   // EN LINUX: GraphicsPath y RoundedPath (Form1.Fondo.cs) -> el SKPath de ContornoRedondo (Form1.Fondo.cs, ya traducida: el mismo trazo, par-impar y cerrado), soltado como en XP
                        Pixel.Rellena(g, ba, ac, suave);   // EN LINUX: FillPath (Nativo/Pixel.cs) con ese SKPath, directo
                    if (fTitulo == null) fTitulo = Rocola.Nativo.Letra.EnPuntos(Font.Familia, 10.5f, true);   // una vez, no en cada repintado; EN LINUX: new Font(Font.FontFamily, 10.5f, FontStyle.Bold) -> la Letra de la misma familia, 10,5 puntos, negrita
                    using (SKPaint tb = PinturaXp.Pincel(Color.FromArgb(226, 234, 255)))   // EN LINUX: SolidBrush -> SKPaint
                        TextoGdiPlus.Escribe(g, Titulo, fTitulo, modoLetra, tb, new RectangleF(28, 12, 0, 0), FormatoTexto.SinFormato);   // EN LINUX: DrawString(s, f, b, x, y): la caja (x, y, 0, 0) con el formato de fabrica (Nativo/TextoGdiPlus.cs)
                }
            }
        }

        // DESLIZADOR: la barra de un ajuste. Riel redondeado, la parte ya recorrida en el color del ajuste y un
        // tirador redondo. Responde al raton (arrastrar o pulsar en cualquier punto) y al teclado (flechas de
        // una en una, AvPag/RePag de diez en diez, Inicio/Fin a los extremos).
        private sealed partial class Deslizador : IPieza   // EN LINUX: no hereda de Control: es una pieza de la hoja con su caja (Nativo/Pieza.cs); lo que usaba de Control, en Nativo/PiezasAjustes.cs
        {
            public int Minimum = 0, Maximum = 100;
            public Color Acento = Color.FromArgb(120, 200, 255);
            public event EventHandler Scroll;
            private int val;
            private bool arrastra;
            public Deslizador()
            {
                caja = new CajaPieza(this, 0, 0); caja.RepintaConMedida = true; caja.Seleccionable = true; caja.Transparente = true;   // EN LINUX: un Control mide 0x0 de fabrica (DefaultSize); SetStyle(... | ResizeRedraw | Selectable | SupportsTransparentBackColor): la hoja pinta cada pieza sola y en un bufer, siempre (UserPaint, AllPaintingInWmPaint, OptimizedDoubleBuffer); ResizeRedraw = RepintaConMedida, Selectable = Seleccionable y SupportsTransparentBackColor = Transparente de su caja (Nativo/Pieza.cs)
                BackColor = Color.Transparent;
                TabStop = true;
                Height = 22;
                caja.Mano = true;   // EN LINUX: Cursor = Cursors.Hand: la mano sobre la pieza (CajaPieza.Mano, la pone la hoja)
            }
            public int Value
            {
                get { return val; }
                set { int v = Acota(value); if (v != val) { val = v; Invalidate(); } }
            }
            private int Acota(int v) { return v < Minimum ? Minimum : (v > Maximum ? Maximum : v); }
            private const int Radio = 9;
            private int DeX(int x)
            {
                int w = Width - Radio * 2; if (w < 1) w = 1;
                float f = (x - Radio) / (float)w;
                if (f < 0f) f = 0f; else if (f > 1f) f = 1f;
                return Minimum + (int)(f * (Maximum - Minimum) + 0.5f);
            }
            private void Pon(int v)
            {
                v = Acota(v);
                if (v == val) return;
                val = v; Invalidate();
                if (Scroll != null) Scroll(this, EventArgs.Empty);
            }
            void IPieza.RatonAbajo(Raton e)   // EN LINUX: OnMouseDown -> RatonAbajo de la pieza (la hoja se lo da al bajar un boton encima: WM_LBUTTONDOWN...)
            { if (Enabled) { Focus(); arrastra = true; Pon(DeX(e.X)); } }   // EN LINUX: (XP) base.OnMouseDown(e): el aviso MouseDown de Control, que nadie escucha
            void IPieza.RatonMueve(Raton e)   // EN LINUX: OnMouseMove -> RatonMueve (con el boton abajo, a la pieza que lo capturo: la hoja)
            { if (arrastra && Enabled) Pon(DeX(e.X)); }   // EN LINUX: (XP) base.OnMouseMove(e): el aviso MouseMove, que nadie escucha
            void IPieza.RatonArriba(Raton e) { arrastra = false; }   // EN LINUX: OnMouseUp -> RatonArriba; (XP) base.OnMouseUp(e): el aviso MouseUp, que nadie escucha
            bool IPieza.QuiereTecla(Tecla k)   // EN LINUX: Keys -> Tecla, los mismos numeros; IsInputKey -> QuiereTecla: las que la pieza quiere antes de que la hoja las use para moverse (Control.PreProcessMessage)
            {
                if (k == Tecla.Left || k == Tecla.Right || k == Tecla.Up || k == Tecla.Down   // EN LINUX: Keys -> Tecla, los mismos numeros
                 || k == Tecla.PageUp || k == Tecla.PageDown || k == Tecla.Home || k == Tecla.End) return true;   // EN LINUX: Keys -> Tecla, los mismos numeros
                return false;   // EN LINUX: base.IsInputKey de un control propio da false (Control.IsInputKey, Control.cs:6950-6980: WM_GETDLGCODE de DefWindowProc, 0)
            }
            void IPieza.TeclaAbajo(PulsoTecla e)   // EN LINUX: OnKeyDown -> TeclaAbajo de la pieza con el foco (la hoja, en el orden de WinForms); KeyEventArgs -> PulsoTecla
            {
                if (!Enabled) { return; }   // EN LINUX: (XP) base.OnKeyDown(e): el aviso KeyDown de Control, que nadie escucha
                int salto = ((Maximum - Minimum) >= 40) ? 10 : 2;
                if (e.KeyCode == Tecla.Left || e.KeyCode == Tecla.Down) { Pon(val - 1); e.Handled = true; }   // EN LINUX: Keys -> Tecla, los mismos numeros
                else if (e.KeyCode == Tecla.Right || e.KeyCode == Tecla.Up) { Pon(val + 1); e.Handled = true; }   // EN LINUX: Keys -> Tecla, los mismos numeros
                else if (e.KeyCode == Tecla.PageDown) { Pon(val - salto); e.Handled = true; }   // EN LINUX: Keys -> Tecla, los mismos numeros
                else if (e.KeyCode == Tecla.PageUp) { Pon(val + salto); e.Handled = true; }   // EN LINUX: Keys -> Tecla, los mismos numeros
                else if (e.KeyCode == Tecla.Home) { Pon(Minimum); e.Handled = true; }   // EN LINUX: Keys -> Tecla, los mismos numeros
                else if (e.KeyCode == Tecla.End) { Pon(Maximum); e.Handled = true; }   // EN LINUX: Keys -> Tecla, los mismos numeros
                // EN LINUX: (XP) base.OnKeyDown(e); el aviso KeyDown de Control, que nadie escucha
            }
            void IPieza.AlRecibirFoco() { Invalidate(); }   // EN LINUX: OnGotFocus -> AlRecibirFoco (la hoja, WM_SETFOCUS); (XP) base.OnGotFocus(e): el aviso GotFocus, que nadie escucha
            void IPieza.AlPerderFoco() { Invalidate(); }   // EN LINUX: OnLostFocus -> AlPerderFoco (WM_KILLFOCUS); (XP) base.OnLostFocus(e): el aviso LostFocus, que nadie escucha
            // EN LINUX: (XP) protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }: la caja ya repinta al cambiar Enabled (CajaPieza.Enabled, como OnEnabledChanged de Control con UserPaint) y el aviso EnabledChanged no lo escucha nadie
            void IPieza.PintaContenido(SKCanvas e)   // EN LINUX: OnPaint -> PintaContenido: el lienzo de la hoja con el origen en la pieza y recortado a ella (Nativo/Hoja.Pinta.cs)
            {
                SKCanvas g = e;   // EN LINUX: e.Graphics -> el lienzo (SkiaSharp)
                bool suave = true;   // EN LINUX: g.SmoothingMode = SmoothingMode.AntiAlias: el estado del Graphics en una variable (PORT_DIBUJO.md)
                int cy = Height / 2, alto = 6;
                Rectangle riel = new Rectangle(Radio, cy - alto / 2, Math.Max(1, Width - Radio * 2), alto);
                float f = (Maximum > Minimum) ? (val - Minimum) / (float)(Maximum - Minimum) : 0f;
                int cx = riel.X + (int)(riel.Width * f);
                Color ac = Enabled ? Acento : Color.FromArgb(92, 100, 124);
                using (SKPath pa = ContornoRedondo(riel, alto / 2))   // EN LINUX: GraphicsPath y RoundedPath (Form1.Fondo.cs) -> el SKPath de ContornoRedondo (Form1.Fondo.cs, ya traducida: el mismo trazo, par-impar y cerrado), soltado como en XP
                using (SKPaint b = PinturaXp.Pincel(Color.FromArgb(38, 46, 82)))   // EN LINUX: SolidBrush -> SKPaint
                    Pixel.Rellena(g, pa, b, suave);   // EN LINUX: FillPath (Nativo/Pixel.cs) con ese SKPath, directo
                if (cx > riel.X + 1)
                    using (SKPath pa = ContornoRedondo(new Rectangle(riel.X, riel.Y, cx - riel.X, riel.Height), alto / 2))   // EN LINUX: GraphicsPath y RoundedPath (Form1.Fondo.cs) -> el SKPath de ContornoRedondo (Form1.Fondo.cs, ya traducida: el mismo trazo, par-impar y cerrado), soltado como en XP
                    using (SKPaint b = PinturaXp.Pincel(ac))   // EN LINUX: SolidBrush -> SKPaint
                        Pixel.Rellena(g, pa, b, suave);   // EN LINUX: FillPath (Nativo/Pixel.cs) con ese SKPath, directo
                if (Focused)   // aro exterior: se ve cual esta enfocado al moverse con el teclado
                    using (SKPaint pn = PinturaXp.Pluma(Color.FromArgb(130, ac.R, ac.G, ac.B), 2f))   // EN LINUX: Pen -> SKPaint de trazo (Nativo/PinturaXp.cs)
                        Pixel.TrazaOvalo(g, new RectangleF(cx - Radio - 2, cy - Radio - 2, (Radio + 2) * 2, (Radio + 2) * 2), pn, suave);   // EN LINUX: DrawEllipse (Nativo/Pixel.cs)
                using (SKPaint b = PinturaXp.Pincel(Enabled ? Color.FromArgb(238, 244, 255) : Color.FromArgb(130, 138, 160)))   // EN LINUX: SolidBrush -> SKPaint
                    Pixel.RellenaOvalo(g, new RectangleF(cx - Radio, cy - Radio, Radio * 2, Radio * 2), b, suave);   // EN LINUX: FillEllipse (Nativo/Pixel.cs)
                using (SKPaint pn = PinturaXp.Pluma(ac, 2.2f))   // EN LINUX: Pen -> SKPaint de trazo
                    Pixel.TrazaOvalo(g, new RectangleF(cx - Radio + 1, cy - Radio + 1, Radio * 2 - 2, Radio * 2 - 2), pn, suave);   // EN LINUX: DrawEllipse (Nativo/Pixel.cs)
            }
        }

        // INTERRUPTOR: la casilla de encender/apagar, con forma de pastilla. El texto va a su derecha y pulsar
        // en cualquier parte (pastilla o texto) lo cambia.
        private sealed partial class Interruptor : IPieza   // EN LINUX: no hereda de Control: es una pieza de la hoja con su caja (Nativo/Pieza.cs); lo que usaba de Control, en Nativo/PiezasAjustes.cs
        {
            public Color Acento = Color.FromArgb(110, 225, 160);
            public event EventHandler CheckedChanged;
            private bool marcado;
            // LO QUE LE FALTA (A1, 13-10-2026). Con el mando en gris porque depende de otro que esta apagado, dice
            // cual: "Necesita: ... (pagina)". Con DosRenglones va debajo del nombre (el mando mide 38 y el nombre
            // queda a la altura de los demas); si no, detras del nombre y en letra chica.
            public string Necesita;
            public bool DosRenglones;
            internal const int AltoDosRenglones = 38;
            internal static readonly Color ColorNecesita = Color.FromArgb(232, 186, 112);
            public void PonNecesita(string que) { if (que != Necesita) { Necesita = que; Invalidate(); } }
            public Interruptor()
            {
                caja = new CajaPieza(this, 0, 0); caja.RepintaConMedida = true; caja.Seleccionable = true; caja.Transparente = true;   // EN LINUX: un Control mide 0x0 de fabrica (DefaultSize); SetStyle(... | ResizeRedraw | Selectable | SupportsTransparentBackColor): la hoja pinta cada pieza sola y en un bufer, siempre (UserPaint, AllPaintingInWmPaint, OptimizedDoubleBuffer); ResizeRedraw = RepintaConMedida, Selectable = Seleccionable y SupportsTransparentBackColor = Transparente de su caja (Nativo/Pieza.cs)
                BackColor = Color.Transparent;
                TabStop = true;
                Height = 26;
                caja.Mano = true;   // EN LINUX: Cursor = Cursors.Hand: la mano sobre la pieza (CajaPieza.Mano)
            }
            public bool Checked
            {
                get { return marcado; }
                set { if (marcado != value) { marcado = value; Invalidate(); if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty); } }
            }
            void IPieza.RatonAbajo(Raton e) { if (Enabled) { Focus(); Checked = !Checked; } }   // EN LINUX: OnMouseDown -> RatonAbajo de la pieza; (XP) base.OnMouseDown(e): el aviso MouseDown, que nadie escucha
            bool IPieza.QuiereTecla(Tecla k) { return (k == Tecla.Space) || false; }   // EN LINUX: Keys -> Tecla, los mismos numeros; IsInputKey -> QuiereTecla, y base.IsInputKey de un control propio da false (Control.cs:6950-6980)
            void IPieza.TeclaAbajo(PulsoTecla e)   // EN LINUX: OnKeyDown -> TeclaAbajo de la pieza con el foco; KeyEventArgs -> PulsoTecla
            {
                if (Enabled && (e.KeyCode == Tecla.Space || e.KeyCode == Tecla.Enter)) { Checked = !Checked; e.Handled = true; }   // EN LINUX: Keys -> Tecla, los mismos numeros
                // EN LINUX: (XP) base.OnKeyDown(e); el aviso KeyDown de Control, que nadie escucha
            }
            void IPieza.AlRecibirFoco() { Invalidate(); }   // EN LINUX: OnGotFocus -> AlRecibirFoco; (XP) base.OnGotFocus(e): el aviso GotFocus, que nadie escucha
            void IPieza.AlPerderFoco() { Invalidate(); }   // EN LINUX: OnLostFocus -> AlPerderFoco; (XP) base.OnLostFocus(e): el aviso LostFocus, que nadie escucha
            // EN LINUX: (XP) protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }: la caja ya repinta al cambiar Enabled (CajaPieza.Enabled) y el aviso EnabledChanged no lo escucha nadie
            void IPieza.PintaContenido(SKCanvas e)   // EN LINUX: OnPaint -> PintaContenido: el lienzo de la hoja con el origen en la pieza y recortado a ella
            {
                SKCanvas g = e;   // EN LINUX: e.Graphics -> el lienzo (SkiaSharp)
                bool suave = true;   // EN LINUX: g.SmoothingMode = SmoothingMode.AntiAlias: el estado del Graphics en una variable (PORT_DIBUJO.md)
                AjusteLetra modoLetra = AjusteLetra.ClearTypeAjustada;   // EN LINUX: g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit
                int fila = DosRenglones ? 26 : Height;
                int h = 20, w = 40, y = (fila - h) / 2;
                Color ac = !Enabled ? Color.FromArgb(80, 88, 112) : (marcado ? Acento : Color.FromArgb(58, 68, 108));
                using (SKPath pa = ContornoRedondo(new Rectangle(0, y, w, h), h / 2))   // EN LINUX: GraphicsPath y RoundedPath (Form1.Fondo.cs) -> el SKPath de ContornoRedondo (Form1.Fondo.cs, ya traducida: el mismo trazo, par-impar y cerrado), soltado como en XP
                using (SKPaint b = PinturaXp.Pincel(ac))   // EN LINUX: SolidBrush -> SKPaint
                    Pixel.Rellena(g, pa, b, suave);   // EN LINUX: FillPath (Nativo/Pixel.cs) con ese SKPath, directo
                if (Focused)
                    using (SKPaint pn = PinturaXp.Pluma(Color.FromArgb(150, 190, 210, 255), 1f))   // EN LINUX: new Pen(color): ancho 1 (Nativo/PinturaXp.cs)
                    using (SKPath pa = ContornoRedondo(new Rectangle(0, y, w, h), h / 2))   // EN LINUX: GraphicsPath y RoundedPath (Form1.Fondo.cs) -> el SKPath de ContornoRedondo (Form1.Fondo.cs, ya traducida: el mismo trazo, par-impar y cerrado), soltado como en XP
                        Pixel.Traza(g, pa, pn, suave);   // EN LINUX: DrawPath (Nativo/Pixel.cs) con ese SKPath, directo
                int r = h - 6, kx = marcado ? (w - r - 3) : 3;
                using (SKPaint b = PinturaXp.Pincel(Enabled ? Color.FromArgb(244, 248, 255) : Color.FromArgb(150, 156, 176)))   // EN LINUX: SolidBrush -> SKPaint
                    Pixel.RellenaOvalo(g, new RectangleF(kx, y + 3, r, r), b, suave);   // EN LINUX: FillEllipse (Nativo/Pixel.cs)
                if (!string.IsNullOrEmpty(Text))
                    using (SKPaint tb = PinturaXp.Pincel(Enabled ? ForeColor : Color.FromArgb(110, 118, 142)))   // EN LINUX: SolidBrush -> SKPaint
                        TextoGdiPlus.Escribe(g, Text, Font, modoLetra, tb, new RectangleF(w + 10, (fila - Font.AltoEntero) / 2f - 1f, 0, 0), FormatoTexto.SinFormato);   // EN LINUX: DrawString(s, f, b, x, y) con la caja (x, y, 0, 0) y el formato de fabrica (Nativo/TextoGdiPlus.cs); Font.Height -> AltoEntero (el renglon de GDI+ redondeado hacia arriba)
                if (!Enabled && !string.IsNullOrEmpty(Necesita) && Font != null)
                    using (Rocola.Nativo.Letra chica = Rocola.Nativo.Letra.EnPuntos(Font.Familia, 8.5f))   // EN LINUX: new Font(Font.FontFamily, 8.5f) -> la Letra de la misma familia, 8,5 puntos
                    using (SKPaint nb = PinturaXp.Pincel(ColorNecesita))   // EN LINUX: SolidBrush -> SKPaint
                    {
                        if (DosRenglones) TextoGdiPlus.Escribe(g, Necesita, chica, modoLetra, nb, new RectangleF(w + 10, fila - 2f, 0, 0), FormatoTexto.SinFormato);   // EN LINUX: DrawString (Nativo/TextoGdiPlus.cs)
                        else
                        {
                            float x = w + 10 + (string.IsNullOrEmpty(Text) ? 0f : TextoGdiPlus.Mide(Text, Font, modoLetra, new SizeF(0, 0), FormatoTexto.SinFormato).Width + 4f);   // EN LINUX: MeasureString(s, f): sin caja y con el formato de fabrica (Nativo/TextoGdiPlus.cs)
                            TextoGdiPlus.Escribe(g, Necesita, chica, modoLetra, nb, new RectangleF(x, (Height - chica.AltoEntero) / 2f, 0, 0), FormatoTexto.SinFormato);   // EN LINUX: DrawString (Nativo/TextoGdiPlus.cs); Font.Height -> AltoEntero
                        }
                    }
            }
        }

        // BOTON plano y redondeado, con su color de relleno. Los de Windows en XP salen grises con degradado.
        private sealed partial class BotonPlano : IPieza   // EN LINUX: no hereda de Control: es una pieza de la hoja con su caja (Nativo/Pieza.cs); lo que usaba de Control, en Nativo/PiezasAjustes.cs
        {
            public Color Relleno = Color.FromArgb(40, 52, 98);
            public Color Borde = Color.FromArgb(72, 90, 150);
            private bool encima;
            public BotonPlano()
            {
                caja = new CajaPieza(this, 0, 0); caja.RepintaConMedida = true; caja.Seleccionable = true; caja.Transparente = true;   // EN LINUX: un Control mide 0x0 de fabrica (DefaultSize); SetStyle(... | ResizeRedraw | Selectable | SupportsTransparentBackColor): la hoja pinta cada pieza sola y en un bufer, siempre (UserPaint, AllPaintingInWmPaint, OptimizedDoubleBuffer); ResizeRedraw = RepintaConMedida, Selectable = Seleccionable y SupportsTransparentBackColor = Transparente de su caja (Nativo/Pieza.cs)
                BackColor = Color.Transparent; TabStop = true; Height = 38; caja.Mano = true;   // EN LINUX: Cursor = Cursors.Hand: la mano sobre la pieza (CajaPieza.Mano)
                ForeColor = Color.White;
            }
            void IPieza.RatonEntra() { encima = true; Invalidate(); }   // EN LINUX: OnMouseEnter -> RatonEntra (la hoja: la pieza de encima cambia); (XP) base.OnMouseEnter(e): el aviso MouseEnter, que nadie escucha
            void IPieza.RatonSale() { encima = false; Invalidate(); }   // EN LINUX: OnMouseLeave -> RatonSale; (XP) base.OnMouseLeave(e): el aviso MouseLeave, que nadie escucha
            void IPieza.RatonAbajo(Raton e) { Focus(); }   // EN LINUX: OnMouseDown -> RatonAbajo; (XP) base.OnMouseDown(e): el aviso MouseDown, que nadie escucha
            bool IPieza.QuiereTecla(Tecla k) { return (k == Tecla.Space) || false; }   // EN LINUX: Keys -> Tecla, los mismos numeros; IsInputKey -> QuiereTecla, y base.IsInputKey de un control propio da false (Control.cs:6950-6980)
            void IPieza.TeclaAbajo(PulsoTecla e)   // EN LINUX: OnKeyDown -> TeclaAbajo de la pieza con el foco; KeyEventArgs -> PulsoTecla
            {
                if (!Enabled) { return; }   // EN LINUX: (XP) base.OnKeyDown(e): el aviso KeyDown de Control, que nadie escucha
                if (e.KeyCode == Tecla.Space || e.KeyCode == Tecla.Enter)   // EN LINUX: Keys -> Tecla, los mismos numeros
                { OnClick(EventArgs.Empty); e.Handled = true; e.SuppressKeyPress = true; }
                // EN LINUX: (XP) base.OnKeyDown(e); el aviso KeyDown de Control, que nadie escucha
            }
            void IPieza.AlRecibirFoco() { Invalidate(); }   // EN LINUX: OnGotFocus -> AlRecibirFoco; (XP) base.OnGotFocus(e): el aviso GotFocus, que nadie escucha
            void IPieza.AlPerderFoco() { Invalidate(); }   // EN LINUX: OnLostFocus -> AlPerderFoco; (XP) base.OnLostFocus(e): el aviso LostFocus, que nadie escucha
            // EN LINUX: (XP) protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }: la caja ya repinta al cambiar Enabled (CajaPieza.Enabled) y el aviso EnabledChanged no lo escucha nadie
            void IPieza.PintaContenido(SKCanvas e)   // EN LINUX: OnPaint -> PintaContenido: el lienzo de la hoja con el origen en la pieza y recortado a ella
            {
                SKCanvas g = e;   // EN LINUX: e.Graphics -> el lienzo (SkiaSharp)
                bool suave = true;   // EN LINUX: g.SmoothingMode = SmoothingMode.AntiAlias: el estado del Graphics en una variable (PORT_DIBUJO.md)
                AjusteLetra modoLetra = AjusteLetra.ClearTypeAjustada;   // EN LINUX: g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit
                Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
                // En gris si no se puede usar (A1: depende de otro ajuste que esta apagado, o no hay tarjeta grafica).
                Color rel = !Enabled ? Color.FromArgb(24, 28, 50) : encima ? Aclara(Relleno, 0.16f) : Relleno;
                Color bor = !Enabled ? Color.FromArgb(52, 60, 96) : Focused ? Aclara(Borde, 0.35f) : Borde;
                using (SKPath pa = ContornoRedondo(r, 9))   // EN LINUX: GraphicsPath y RoundedPath (Form1.Fondo.cs) -> el SKPath de ContornoRedondo (Form1.Fondo.cs, ya traducida: el mismo trazo, par-impar y cerrado), soltado como en XP
                using (SKPaint b = PinturaXp.Pincel(rel))   // EN LINUX: SolidBrush -> SKPaint
                using (SKPaint pn = PinturaXp.Pluma(bor, Focused && Enabled ? 2f : 1f))   // EN LINUX: Pen -> SKPaint de trazo (Nativo/PinturaXp.cs)
                { Pixel.Rellena(g, pa, b, suave); Pixel.Traza(g, pa, pn, suave); }   // EN LINUX: FillPath y DrawPath (Nativo/Pixel.cs) con ese SKPath, directo
                SizeF sz = TextoGdiPlus.Mide(Text, Font, modoLetra, new SizeF(0, 0), FormatoTexto.SinFormato);   // EN LINUX: MeasureString(s, f): sin caja y con el formato de fabrica (Nativo/TextoGdiPlus.cs)
                using (SKPaint tb = PinturaXp.Pincel(Enabled ? ForeColor : Color.FromArgb(96, 104, 128)))   // EN LINUX: SolidBrush -> SKPaint
                    TextoGdiPlus.Escribe(g, Text, Font, modoLetra, tb, new RectangleF((Width - sz.Width) / 2f, (Height - sz.Height) / 2f, 0, 0), FormatoTexto.SinFormato);   // EN LINUX: DrawString(s, f, b, x, y) con la caja (x, y, 0, 0) y el formato de fabrica (Nativo/TextoGdiPlus.cs)
            }
            private static Color Aclara(Color c, float t)
            { return Color.FromArgb(c.A, (int)(c.R + (255 - c.R) * t), (int)(c.G + (255 - c.G) * t), (int)(c.B + (255 - c.B) * t)); }
        }

        internal static readonly double[] EqCurvaHz = EqCurvaPuntos(120);
        private static double[] EqCurvaPuntos(int n)
        {
            double[] r = new double[n];
            double a = Math.Log(EcualizadorDueno.CurvaMinHz), b = Math.Log(EcualizadorDueno.CurvaMaxHz);
            for (int i = 0; i < n; i++) r[i] = Math.Exp(a + (b - a) * i / (n - 1));
            return r;
        }

        // Un Control propio pintado con GDI+ (como el deslizador y las tarjetas de la ventana): de 20 Hz a 20 kHz en escala logaritmica y de
        // -15 a +15 dB. Gris tenue: lo que ya hace la rocola; de color: tu curva (con la preganancia); blanco tenue: la suma de las dos.
        private sealed partial class CurvaEqView : IPieza   // EN LINUX: no hereda de Control: es una pieza de la hoja con su caja (Nativo/Pieza.cs); lo que usaba de Control, en Nativo/PiezasAjustes.cs
        {
            public Color Acento = Color.FromArgb(120, 200, 255);
            private double[] fijo, dueno, suma;
            public CurvaEqView()
            {
                caja = new CajaPieza(this, 0, 0); caja.RepintaConMedida = true; caja.Transparente = true;   // EN LINUX: un Control mide 0x0 de fabrica (DefaultSize); SetStyle(UserPaint | AllPaintingInWmPaint | OptimizedDoubleBuffer | ResizeRedraw | SupportsTransparentBackColor): la hoja pinta cada pieza sola y en un bufer, siempre; ResizeRedraw = RepintaConMedida y SupportsTransparentBackColor = Transparente de su caja (Nativo/Pieza.cs)
                BackColor = Color.Transparent; TabStop = false;
            }
            // Las tres lineas ya calculadas (en EqCurvaHz); se copian y se repinta.
            public void Pon(double[] f, double[] d, double[] s)
            {
                fijo = f == null ? null : (double[])f.Clone(); dueno = d == null ? null : (double[])d.Clone(); suma = s == null ? null : (double[])s.Clone();
                Invalidate();
            }
            private const double DbMax = 15.0;
            private float X(Rectangle r, double hz)
            {
                double a = Math.Log(EcualizadorDueno.CurvaMinHz), b = Math.Log(EcualizadorDueno.CurvaMaxHz);
                return (float)(r.Left + r.Width * (Math.Log(hz) - a) / (b - a));
            }
            private static float Y(Rectangle r, double db)
            {
                if (db > DbMax) db = DbMax; else if (db < -DbMax) db = -DbMax;
                return (float)(r.Top + r.Height * (DbMax - db) / (2.0 * DbMax));
            }
            private void Linea(SKCanvas g, bool suave, Rectangle r, double[] y, Color c, float ancho)   // EN LINUX: Graphics -> el lienzo (SkiaSharp) y su suavizado en un parametro (PORT_DIBUJO.md)
            {
                if (y == null || y.Length != EqCurvaHz.Length) return;
                PointF[] pts = new PointF[y.Length];
                for (int i = 0; i < y.Length; i++) pts[i] = new PointF(X(r, EqCurvaHz[i]), Y(r, y[i]));
                using (SKPaint p = PinturaXp.Pluma(c, ancho)) { p.StrokeJoin = SKStrokeJoin.Round; Pixel.Lineas(g, pts, p, suave); }   // EN LINUX: new Pen(c, ancho) -> SKPaint de trazo (Nativo/PinturaXp.cs); LineJoin.Round; g.DrawLines (Nativo/Pixel.cs)
            }
            void IPieza.PintaContenido(SKCanvas e)   // EN LINUX: OnPaint -> PintaContenido: el lienzo de la hoja con el origen en la pieza y recortado a ella (Nativo/Hoja.Pinta.cs)
            {
                SKCanvas g = e;   // EN LINUX: e.Graphics -> el lienzo (SkiaSharp)
                bool suave = true; AjusteLetra modoLetra = AjusteLetra.DelSistema;   // EN LINUX: g.SmoothingMode = SmoothingMode.AntiAlias: el estado del Graphics en una variable (PORT_DIBUJO.md); el modo de letra, el de fabrica de un WM_PAINT (TextRenderingHint.SystemDefault)
                Rectangle all = new Rectangle(0, 0, Width - 1, Height - 1);
                using (SKPaint fondo = PinturaXp.Pincel(Color.FromArgb(14, 18, 38))) Pixel.Rellena(g, all, fondo, suave);   // EN LINUX: SolidBrush -> SKPaint; FillRectangle (Nativo/Pixel.cs)
                using (SKPaint borde = PinturaXp.Pluma(Color.FromArgb(46, 58, 104), 1f)) Pixel.TrazaRect(g, all, borde, suave);   // EN LINUX: new Pen(color): ancho 1 (Nativo/PinturaXp.cs); DrawRectangle (Nativo/Pixel.cs)
                Rocola.Nativo.Letra f = Font ?? CajaPieza.LetraDeFabrica;   // EN LINUX: Font -> Letra (Nativo/Letras.cs); SystemFonts.DefaultFont -> la letra de fabrica de XP (CajaPieza.LetraDeFabrica)
                int pie = f.AltoEntero + 8;   // la leyenda va abajo   // EN LINUX: Font.Height -> AltoEntero (el renglon de GDI+ redondeado hacia arriba)
                Rectangle r = new Rectangle(30, 6, Width - 30 - 8, Height - pie - 6 - 14);   // a la izquierda los dB, abajo las frecuencias
                if (r.Width < 20 || r.Height < 20) return;
                using (SKPaint tx = PinturaXp.Pincel(Color.FromArgb(120, 130, 160)))   // EN LINUX: SolidBrush -> SKPaint
                {
                    // la rejilla: cada 5 dB (el 0 dB, mas marcado) y 100 Hz, 1 kHz y 10 kHz
                    for (int db = -15; db <= 15; db += 5)
                    {
                        float y = Y(r, db);
                        using (SKPaint p = PinturaXp.Pluma(db == 0 ? Color.FromArgb(120, 130, 170) : Color.FromArgb(40, 50, 86), 1f)) Pixel.Linea(g, r.Left, y, r.Right, y, p, suave);   // EN LINUX: Pen -> SKPaint de trazo; DrawLine (Nativo/Pixel.cs)
                        string t = db > 0 ? "+" + db : db.ToString();
                        SizeF sz = TextoGdiPlus.Mide(t, f, modoLetra, new SizeF(0, 0), FormatoTexto.SinFormato);   // EN LINUX: MeasureString(s, f): sin caja y con el formato de fabrica (Nativo/TextoGdiPlus.cs)
                        TextoGdiPlus.Escribe(g, t, f, modoLetra, tx, new RectangleF(r.Left - sz.Width - 1, y - sz.Height / 2f, 0, 0), FormatoTexto.SinFormato);   // EN LINUX: DrawString(s, f, b, x, y): la caja (x, y, 0, 0) con el formato de fabrica (Nativo/TextoGdiPlus.cs)
                    }
                    double[] marcas = { 100.0, 1000.0, 10000.0 }; string[] nom = { "100", "1k", "10k" };
                    for (int i = 0; i < marcas.Length; i++)
                    {
                        float x = X(r, marcas[i]);
                        using (SKPaint p = PinturaXp.Pluma(Color.FromArgb(60, 72, 118), 1f)) Pixel.Linea(g, x, r.Top, x, r.Bottom, p, suave);   // EN LINUX: Pen -> SKPaint de trazo; DrawLine (Nativo/Pixel.cs)
                        SizeF sz = TextoGdiPlus.Mide(nom[i], f, modoLetra, new SizeF(0, 0), FormatoTexto.SinFormato);   // EN LINUX: MeasureString(s, f) (Nativo/TextoGdiPlus.cs)
                        TextoGdiPlus.Escribe(g, nom[i], f, modoLetra, tx, new RectangleF(x - sz.Width / 2f, r.Bottom + 1, 0, 0), FormatoTexto.SinFormato);   // EN LINUX: DrawString(s, f, b, x, y) (Nativo/TextoGdiPlus.cs)
                    }
                }
                int recorte = g.Save(); g.ClipRect(new SKRect(r.Left, r.Top, r.Right, r.Bottom), SKClipOperation.Intersect, false);   // EN LINUX: g.SetClip(r): reemplaza el recorte (el de la hoja ya es la pieza entera y r cae dentro: es recortar), de pixeles enteros, sin suavizar, como GDI+
                // Tres colores que no se confunden: lo de la rocola en azul, tu curva en el acento y la suma (lo que de verdad suena) en
                // blanco, encima de todo.
                Linea(g, suave, r, fijo, Color.FromArgb(110, 165, 255), 1.5f);   // EN LINUX: con el suavizado del Graphics
                Linea(g, suave, r, dueno, Acento, 2.25f);   // EN LINUX: con el suavizado del Graphics
                Linea(g, suave, r, suma, Color.FromArgb(235, 240, 255), 1.5f);   // EN LINUX: con el suavizado del Graphics
                g.RestoreToCount(recorte);   // EN LINUX: g.ResetClip(): vuelve el recorte de antes (el de la pieza, que es lo que el WM_PAINT trae)
                // la leyenda: tres rayitas con su nombre
                string[] ley = { "lo que ya hace", "tu curva", "la suma" };
                Color[] col = { Color.FromArgb(110, 165, 255), Acento, Color.FromArgb(235, 240, 255) };
                float lx = 8, ly = Height - pie + 4 + f.AltoEntero / 2f;   // EN LINUX: Font.Height -> AltoEntero
                for (int i = 0; i < 3; i++)
                {
                    using (SKPaint p = PinturaXp.Pluma(col[i], 2f)) Pixel.Linea(g, lx, ly, lx + 14, ly, p, suave);   // EN LINUX: Pen -> SKPaint de trazo; DrawLine (Nativo/Pixel.cs)
                    SizeF sz = TextoGdiPlus.Mide(ley[i], f, modoLetra, new SizeF(0, 0), FormatoTexto.SinFormato);   // EN LINUX: MeasureString(s, f) (Nativo/TextoGdiPlus.cs)
                    using (SKPaint tb = PinturaXp.Pincel(Color.FromArgb(170, 180, 205))) TextoGdiPlus.Escribe(g, ley[i], f, modoLetra, tb, new RectangleF(lx + 18, ly - sz.Height / 2f, 0, 0), FormatoTexto.SinFormato);   // EN LINUX: SolidBrush -> SKPaint; DrawString(s, f, b, x, y) (Nativo/TextoGdiPlus.cs)
                    lx += 18 + sz.Width + 14;
                }
            }
        }
    }
}
