// ROCOLA OS (ventana unica de ajustes): LAS PIEZAS PROPIAS DEL MARCO (RocolaOs.Unica.cs). Las de siempre (Tarjeta, Interruptor, Deslizador, BotonPlano,
// CurvaEqView, Rotulo, Grupo) se reusan tal cual; aqui solo lo que Ctrl+F3 no tenia: la etiqueta NUEVO, la luz de estado, el renglon de una lista,
// el boton de una seccion de la columna y el visor que desplaza el contenido (rueda, RePag/AvPag).
using System;
using System.Drawing;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    public partial class Form1
    {
        // LA ETIQUETA «NUEVO»: una pastilla verde con letra chica
        internal sealed class UnicaEtiqueta : IPieza
        {
            private readonly CajaPieza caja;
            CajaPieza IPieza.Caja { get { return caja; } }
            private readonly Rocola.Nativo.Letra letra;
            internal readonly string Texto = "NUEVO";
            internal UnicaEtiqueta(Rocola.Nativo.Letra l)
            {
                letra = l;
                caja = new CajaPieza(this, 0, 0); caja.Seleccionable = false; caja.Transparente = true; caja.TabStop = false; caja.BackColor = Color.Transparent;
            }
            internal void SetBounds(int x, int y, int w, int h) { caja.SetBounds(x, y, w, h); }
            internal int AnchoNecesario { get { return TextoGdi.Mide(Texto, letra).Width + 8; } }
            void IPieza.PintaContenido(SKCanvas g)
            {
                using (SKPath pa = ContornoRedondo(new Rectangle(0, 0, caja.Bounds.Width, caja.Bounds.Height), 4))
                using (SKPaint b = PinturaXp.Pincel(Color.FromArgb(120, 230, 165))) Pixel.Rellena(g, pa, b, true);
                TextoGdi.Escribe(g, g.TotalMatrix, Texto, letra, new Rectangle(0, 0, caja.Bounds.Width, caja.Bounds.Height), Color.FromArgb(11, 32, 24),
                    BanderasGdi.Centrado | BanderasGdi.EnMedio | BanderasGdi.UnRenglon | BanderasGdi.SinPrefijo, false);
            }
        }


        // EL INTERRUPTOR DE UNA FILA: la pastilla de siempre (la de Interruptor, Form1.Ajustes.cs) con su nombre (negrita, puede ocupar dos renglones),
        // la etiqueta NUEVO y UN renglon de descripcion (o el motivo, ambar), todo en la misma pieza: la hoja recorta cada pieza por sus hermanas de
        // encima, asi que un interruptor transparente sobre sus rotulos los taparia. Pulsar en cualquier parte (pastilla o texto) lo cambia.
        internal sealed class UnicaInterruptorPieza : IPieza
        {
            private readonly CajaPieza caja;
            CajaPieza IPieza.Caja { get { return caja; } }
            private readonly Rocola.Nativo.Letra fNom, fDes;
            private string nombre = "", desc = ""; private Color cNombre, cDesc; private bool marcado, nuevo; private int altoNm, altoDs, ancho;
            internal Color Acento = Color.FromArgb(110, 225, 160);
            internal const int Sangria = 52;
            internal event EventHandler CheckedChanged;
            internal string Ayuda; internal Action<string> AlAyuda;   // (la 55, TEA) la descripcion larga y a quien se la dice
            internal UnicaInterruptorPieza(Rocola.Nativo.Letra n, Rocola.Nativo.Letra d)
            {
                fNom = n; fDes = d; cNombre = Color.FromArgb(222, 230, 250); cDesc = Color.FromArgb(138, 149, 182);
                caja = new CajaPieza(this, 0, 0); caja.RepintaConMedida = true; caja.Seleccionable = true; caja.Transparente = true; caja.BackColor = Color.Transparent; caja.TabStop = true; caja.Mano = true;
            }
            internal string Name { get { return caja.Name; } set { caja.Name = value; } }
            internal bool Enabled { get { return caja.Enabled; } set { caja.Enabled = value; } }
            internal void SetBounds(int x, int y, int w, int h) { caja.SetBounds(x, y, w, h); }
            internal bool Checked { get { return marcado; } set { if (marcado != value) { marcado = value; caja.Invalidate(); if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty); } } }
            // lo que dice (nombre, descripcion o motivo y sus colores); el alto sale de medirlo
            internal void Pon(string n, string d, Color cn, Color cd, bool conNuevo)
            { if (n == nombre && d == desc && cn == cNombre && cd == cDesc && conNuevo == nuevo) return; nombre = n ?? ""; desc = d ?? ""; cNombre = cn; cDesc = cd; nuevo = conNuevo; caja.Invalidate(); }
            internal int Mide(int w)
            {
                ancho = w;
                int an = w - Sangria;
                altoNm = Math.Max(UnicaFila.AltoTexto(nombre, fNom, an), 18);
                altoDs = UnicaFila.AltoTexto(desc, fDes, an);
                return Math.Max(26, 2 + altoNm + (altoDs > 0 ? 2 + altoDs : 0));
            }
            internal int AnchoEtiqueta { get { return TextoGdi.Mide("NUEVO", fDes).Width + 8; } }
            void IPieza.RatonAbajo(Raton e) { if (caja.Enabled) { caja.Focus(); Checked = !Checked; } }
            bool IPieza.QuiereTecla(Tecla k) { return k == Tecla.Space; }
            void IPieza.TeclaAbajo(PulsoTecla e) { if (caja.Enabled && (e.KeyCode == Tecla.Space || e.KeyCode == Tecla.Enter)) { Checked = !Checked; e.Handled = true; } }
            void IPieza.AlRecibirFoco() { caja.Invalidate(); if (Ayuda != null && AlAyuda != null) AlAyuda(Ayuda); }
            void IPieza.AlPerderFoco() { caja.Invalidate(); if (Ayuda != null && AlAyuda != null) AlAyuda(null); }
            void IPieza.RatonEntra() { if (Ayuda != null && AlAyuda != null) AlAyuda(Ayuda); }
            void IPieza.RatonSale() { if (Ayuda != null && AlAyuda != null) AlAyuda(caja.Focused ? Ayuda : null); }
            void IPieza.PintaContenido(SKCanvas g)
            {
                bool en = caja.Enabled, foco = caja.Focused;
                int h = 20, w = 40, y = 3;
                Color ac = !en ? Color.FromArgb(80, 88, 112) : (marcado ? Acento : Color.FromArgb(58, 68, 108));
                using (SKPath pa = ContornoRedondo(new Rectangle(0, y, w, h), h / 2))
                using (SKPaint b = PinturaXp.Pincel(ac)) Pixel.Rellena(g, pa, b, true);
                if (foco)
                    using (SKPaint pn = PinturaXp.Pluma(Color.FromArgb(150, 190, 210, 255), 1f))
                    using (SKPath pa = ContornoRedondo(new Rectangle(0, y, w, h), h / 2)) Pixel.Traza(g, pa, pn, true);
                int r = h - 6, kx = marcado ? (w - r - 3) : 3;
                using (SKPaint b = PinturaXp.Pincel(en ? Color.FromArgb(244, 248, 255) : Color.FromArgb(150, 156, 176))) Pixel.RellenaOvalo(g, new RectangleF(kx, y + 3, r, r), b, true);
                int an = Math.Max(1, ancho - Sangria);
                TextoGdi.Escribe(g, g.TotalMatrix, nombre, fNom, new Rectangle(Sangria, 2, an, altoNm), cNombre, BanderasGdi.Partir | BanderasGdi.CajaTexto | BanderasGdi.SinPrefijo, false);
                int twN = AnchoEtiqueta, nwN = nuevo ? TextoGdi.Mide(nombre, fNom).Width : 0;
                if (nuevo && nwN + 8 + twN <= an)   // (solo si cabe en el renglon del nombre: sobre un nombre largo lo taparia)
                {
                    int tw = twN, nw = nwN, px = Sangria + nw + 8;
                    using (SKPath pa = ContornoRedondo(new Rectangle(px, 3, tw, 15), 4))
                    using (SKPaint b = PinturaXp.Pincel(Color.FromArgb(120, 230, 165))) Pixel.Rellena(g, pa, b, true);
                    TextoGdi.Escribe(g, g.TotalMatrix, "NUEVO", fDes, new Rectangle(px, 3, tw, 15), Color.FromArgb(11, 32, 24), BanderasGdi.Centrado | BanderasGdi.EnMedio | BanderasGdi.UnRenglon | BanderasGdi.SinPrefijo, false);
                }
                if (altoDs > 0)
                    TextoGdi.Escribe(g, g.TotalMatrix, desc, fDes, new Rectangle(Sangria, 2 + altoNm + 2, an, altoDs), cDesc, BanderasGdi.Partir | BanderasGdi.CajaTexto | BanderasGdi.SinPrefijo, false);
            }
        }

        // LA LUZ DE ESTADO: un punto de 8 px (verde, ambar o apagado)
        internal sealed class UnicaLuzPieza : IPieza
        {
            private readonly CajaPieza caja;
            CajaPieza IPieza.Caja { get { return caja; } }
            private UnicaLuz luz;
            internal UnicaLuzPieza()
            { caja = new CajaPieza(this, 8, 8); caja.Seleccionable = false; caja.Transparente = true; caja.TabStop = false; caja.BackColor = Color.Transparent; }
            internal UnicaLuz Luz { get { return luz; } set { if (luz != value) { luz = value; caja.Invalidate(); } } }
            internal void SetBounds(int x, int y, int w, int h) { caja.SetBounds(x, y, w, h); }
            void IPieza.PintaContenido(SKCanvas g)
            {
                Color c = luz == UnicaLuz.Bien ? Color.FromArgb(120, 230, 165) : luz == UnicaLuz.Aviso ? Color.FromArgb(255, 196, 96) : luz == UnicaLuz.Mal ? Color.FromArgb(255, 112, 104) : Color.FromArgb(70, 78, 108);
                using (SKPaint b = PinturaXp.Pincel(c)) Pixel.RellenaOvalo(g, new RectangleF(0, 0, caja.Bounds.Width, caja.Bounds.Height), b, true);
            }
        }

        // EL RENGLON DE UNA LISTA: texto a la izquierda y otro tenue a la derecha; elegible o solo para ver
        internal sealed class UnicaRenglon : IPieza
        {
            private readonly CajaPieza caja;
            CajaPieza IPieza.Caja { get { return caja; } }
            private readonly Rocola.Nativo.Letra letra, chica;
            private string izq = "", der = "";
            private bool elegido;
            internal event Action Elige;
            internal UnicaRenglon(Rocola.Nativo.Letra l, Rocola.Nativo.Letra c, bool elegible)
            {
                letra = l; chica = c;
                caja = new CajaPieza(this, 0, 0); caja.Transparente = true; caja.RepintaConMedida = true; caja.BackColor = Color.Transparent;
                caja.Seleccionable = elegible; caja.TabStop = elegible; caja.Mano = elegible;
            }
            internal void SetBounds(int x, int y, int w, int h) { caja.SetBounds(x, y, w, h); }
            internal bool Visible { get { return caja.Visible; } set { caja.Visible = value; } }
            internal void Pon(string i, string d, bool sel)
            { i = i ?? ""; d = d ?? ""; if (i == izq && d == der && sel == elegido) return; izq = i; der = d; elegido = sel; caja.Invalidate(); }
            void IPieza.RatonAbajo(Raton e) { if (caja.Seleccionable) { caja.Focus(); if (Elige != null) Elige(); } }
            bool IPieza.QuiereTecla(Tecla k) { return caja.Seleccionable && k == Tecla.Space; }
            void IPieza.TeclaAbajo(PulsoTecla e)
            { if (caja.Seleccionable && (e.KeyCode == Tecla.Space || e.KeyCode == Tecla.Enter)) { if (Elige != null) Elige(); e.Handled = true; } }
            void IPieza.AlRecibirFoco() { caja.Invalidate(); }
            void IPieza.AlPerderFoco() { caja.Invalidate(); }
            void IPieza.PintaContenido(SKCanvas g)
            {
                int w = caja.Bounds.Width, h = caja.Bounds.Height;
                Color rel = elegido ? Color.FromArgb(28, 62, 104) : Color.FromArgb(18, 23, 47);
                Color bor = elegido ? Color.FromArgb(150, 205, 255) : (caja.Focused ? Color.FromArgb(110, 130, 190) : Color.FromArgb(18, 23, 47));
                using (SKPath pa = ContornoRedondo(new Rectangle(0, 0, w - 1, h - 1), 7))
                using (SKPaint b = PinturaXp.Pincel(rel))
                using (SKPaint pn = PinturaXp.Pluma(bor, 1f)) { Pixel.Rellena(g, pa, b, true); Pixel.Traza(g, pa, pn, true); }
                int anchoDer = der.Length == 0 ? 0 : Math.Min(w / 2, TextoGdi.Mide(der, chica).Width + 6);
                Color ci = elegido ? Color.White : Color.FromArgb(200, 210, 238);
                TextoGdi.Escribe(g, g.TotalMatrix, izq, letra, new Rectangle(10, 0, Math.Max(1, w - 20 - anchoDer), h), ci,
                    BanderasGdi.EnMedio | BanderasGdi.UnRenglon | BanderasGdi.SinPrefijo | BanderasGdi.PuntosAlFinal, false);
                if (anchoDer > 0)
                    TextoGdi.Escribe(g, g.TotalMatrix, der, chica, new Rectangle(w - 10 - anchoDer, 0, anchoDer, h), Color.FromArgb(138, 149, 182),
                        BanderasGdi.Derecha | BanderasGdi.EnMedio | BanderasGdi.UnRenglon | BanderasGdi.SinPrefijo | BanderasGdi.PuntosAlFinal, false);
            }
        }

        // EL BOTON DE UNA SECCION (la columna de la izquierda): la barrita de su color, el nombre; la activa con relleno y borde
        internal sealed class UnicaBotonSeccion : IPieza
        {
            private readonly CajaPieza caja;
            CajaPieza IPieza.Caja { get { return caja; } }
            private readonly Rocola.Nativo.Letra letra;
            private readonly string nombre; private Color color; private bool activa, falta, encima;
            internal event Action Elige;
            internal UnicaBotonSeccion(string n, Color c, bool falta, Rocola.Nativo.Letra l)
            {
                nombre = n; color = c; this.falta = falta; letra = l;
                caja = new CajaPieza(this, 0, 0); caja.Transparente = true; caja.RepintaConMedida = true; caja.BackColor = Color.Transparent;
                caja.Seleccionable = false; caja.TabStop = false; caja.Mano = true;
            }
            internal void SetBounds(int x, int y, int w, int h) { caja.SetBounds(x, y, w, h); }
            internal bool Activa { get { return activa; } set { if (activa != value) { activa = value; caja.Invalidate(); } } }
            // (3-12-2026) la barrita de la seccion puede llevar la luz de su estado (Actualizaciones: verde, ambar, roja)
            internal Color Barrita { get { return color; } set { if (color != value) { color = value; caja.Invalidate(); } } }
            void IPieza.RatonAbajo(Raton e) { if (Elige != null) Elige(); }
            void IPieza.RatonEntra() { encima = true; caja.Invalidate(); }
            void IPieza.RatonSale() { encima = false; caja.Invalidate(); }
            void IPieza.PintaContenido(SKCanvas g)
            {
                int w = caja.Bounds.Width, h = caja.Bounds.Height;
                if (activa || encima)
                    using (SKPath pa = ContornoRedondo(new Rectangle(0, 0, w - 1, h - 1), 9))
                    using (SKPaint b = PinturaXp.Pincel(activa ? Color.FromArgb(28, 62, 104) : Color.FromArgb(16, 22, 46)))
                    using (SKPaint pn = PinturaXp.Pluma(activa ? Color.FromArgb(150, 205, 255) : Color.FromArgb(30, 38, 72), 1f)) { Pixel.Rellena(g, pa, b, true); Pixel.Traza(g, pa, pn, true); }
                Color cb = falta ? Color.FromArgb(color.R / 3, color.G / 3, color.B / 3) : color;
                using (SKPath ba = ContornoRedondo(new Rectangle(10, (h - 14) / 2, 4, 14), 2))
                using (SKPaint b = PinturaXp.Pincel(cb)) Pixel.Rellena(g, ba, b, true);
                Color ct = activa ? Color.White : falta ? Color.FromArgb(96, 104, 128) : Color.FromArgb(138, 149, 182);
                TextoGdi.Escribe(g, g.TotalMatrix, nombre, letra, new Rectangle(29, 0, w - 31, h), ct, BanderasGdi.EnMedio | BanderasGdi.UnRenglon | BanderasGdi.SinPrefijo, false);
            }
        }

        // EL VISOR: una ventana a un contenido mas alto que ella; lo desplaza la rueda (llega por el foco, que sube por los padres), y RePag/AvPag
        // desde la ventana (UnicaVentana). El contenido no se pinta ni se toca fuera del visor.
        internal sealed class UnicaVisor : Grupo, IPieza
        {
            internal Grupo Contenido;
            internal int Desp;
            internal UnicaVisor() { BackColor = Color.Transparent; }
            internal int AltoContenido { get { return Contenido == null ? 0 : Contenido.Height; } }
            internal int Maximo { get { return Math.Max(0, AltoContenido - Height); } }
            internal void Pon(Grupo c)
            {
                if (Contenido != null) { Controls.Remove(Contenido); Contenido.Dispose(); }
                Contenido = c; Desp = 0;
                if (c != null) { c.SetBounds(0, 0, Width, c.Height); Controls.Add(c); }
            }
            internal void Mueve(int dy) { Va(Desp + dy); }
            internal void Va(int d)
            {
                d = Math.Max(0, Math.Min(Maximo, d));
                if (d == Desp || Contenido == null) return;
                Desp = d; Contenido.SetBounds(0, -d, Width, Contenido.Height);
            }
            void IPieza.Rueda(Raton e) { if (Maximo > 0) { Mueve(-e.Delta / 120 * 48); e.Handled = true; } }
            // que se vea una pieza (por el tabulador): sube o baja lo justo
            internal void AVista(IPieza p)
            {
                if (p == null || Contenido == null || Maximo == 0) return;
                int y = 0; IContenedor c = p.Caja.Padre;
                y += p.Caja.Bounds.Y;
                while (c != null && c != (IContenedor)Contenido) { IPieza pp = c as IPieza; if (pp == null) return; y += pp.Caja.Bounds.Y; c = c.PadreDe; }
                if (c == null) return;
                int h = p.Caja.Bounds.Height;
                if (y - Desp < 8) Va(y - 8); else if (y + h - Desp > Height - 8) Va(y + h - Height + 8);
            }
        }
    }
}
