// ROCOLA OS (la 55, encargo de claude/55-telefono): LA CUARTA PESTANA DE CTRL+F3 -> TELEFONO, «MAS FUNCIONES»: los interruptores de F35, B29, T1 y T2 (no caben sin
// desplazar en la de «Telefonos», como hizo TF con «Pedir musica»). Todos APAGADOS de fabrica; valen al momento.
// Y lo de T1 y T2 en la pestana «Telefonos»: «¿Quién lo va a usar?» al enlazar (solo con telefono_roles) y la lista de dos renglones (maquetas t1-rocola-telefonos.png
// y t2-rocola-enlazar*.png) cuando T1 o T2 estan en uso; con todo apagado la pestana es la de siempre.
using System;
using System.Collections.Generic;
using System.Drawing;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    public partial class Form1
    {
        private UnicaTarjeta[] UnicaTel55Tarjetas(UnicaCtx u)
        {
            return new[]
            {
                UnicaTarjeta.Nueva("EN LA PANTALLA DE LA ROCOLA", unicaTelColor, 0,
                    UnicaB.Os("Anuncios del bar", "Desde «Y más» del teléfono del dueño: un aviso con su etiqueta «AVISO DEL BAR» y borde dorado, entre los avisos de la atracción y arriba en el reposo con música, en los días y horas que elijas. Nunca mientras alguien elige.", RocolaOsAnuncioBar.Clave, nuevo: true)),
                UnicaTarjeta.Nueva("CUANDO ALGO FALLA", unicaTelColor, 1,
                    UnicaB.Os("Botón «Algo pasó»", "Debajo de «Ahora suena»: «Se tragó una moneda», «Se trabó», «Sonó mal» u «Otra cosa». La rocola guarda lo de esos minutos (y con «Sonó mal», los últimos 20 s de sonido) y sale en la bitácora de la USB y del teléfono. Se guardan los últimos 20.", RocolaOsAlgoPaso.Clave, nuevo: true)),
                UnicaTarjeta.Nueva("LOS TELÉFONOS", unicaTelColor, 2,
                    UnicaB.Os("Llave que no viaja por el WiFi", "El QR lleva la llave después del «#» (el navegador nunca la manda) y cada orden va firmada con un número que solo vale una vez. Los teléfonos ya enlazados siguen como hoy hasta que los enlaces otra vez.", RocolaOsTelSeguro.Clave, nuevo: true),
                    UnicaB.Os("Teléfonos de encargado", "Al enlazar eliges «Dueño» o «Encargado». El encargado solo pone canciones y mueve la fila (y «Algo pasó»); no ve el volumen, el modo noche, los ajustes ni «Y más». El dueño puede agregar encargados desde su teléfono.", RocolaOsTelSeguro.ClaveRoles, nuevo: true)),
            };
        }

        // (T2) «¿Quién lo va a usar?» en ENLAZAR: solo con telefono_roles encendida (si no, no ocupa sitio ni se ve nada). Dos cajas como la maqueta
        // t2-rocola-enlazar*.png: «Dueño» / «(todo)» (de entrada) y «Encargado» / «(poner canciones y la fila)».
        private static UnicaFila UnicaTel55Quien()
        {
            return UnicaFilas.ConCondicion(new UnicaFilaQuien
            {
                Nombre = "¿Quién lo va a usar?", Titulos = new[] { "Dueño", "Encargado" }, Subtitulos = new[] { "(todo)", "(poner canciones y la fila)" },
                Lee = () => RocolaOsTelSeguro.EligeEncargado ? 1 : 0, Pon = i => RocolaOsTelSeguro.EligeEncargado = i == 1,
            }, () => !RocolaOsTelSeguro.RolesActiva);
        }

        // (T1 y T2) la lista de dos renglones: nombre y ultima conexion arriba; abajo «● seguro» / «● enlazar otra vez» (T1) y «● Dueño» / «● Encargado» (T2)
        private UnicaFila UnicaTel55Lista()
        {
            return new UnicaFilaLista2 { Nombre = "lista", Filas = RocolaOsTelefono.Maximo, Lee = () => unicaTelSel, Pon = i => unicaTelSel = i };
        }
        private static string UnicaTel55Nota()
        {
            if (RocolaOsTelefono.Cuantos == 0) return "Ninguno todavía. Escanea el QR con tu teléfono.";
            bool t1 = RocolaOsTelSeguro.Encendida || RocolaOsTelefono.HayCon('s');
            return t1 ? "A la derecha, su última conexión. «Enlazar otra vez»: ese teléfono se enlazó con la forma de antes; enlázalo de nuevo con el mismo nombre."
                      : "A la derecha, su última conexión. Para volver a enlazar un teléfono, usa el mismo nombre.";
        }

        // la eleccion de dos cajas con su renglon chico debajo (T2); se esconde entera cuando la fila no esta
        internal sealed class UnicaFilaQuien : UnicaFila
        {
            public string[] Titulos, Subtitulos; public Func<int> Lee; public Action<int> Pon;
            private UnicaRenglon2 rotulo; private UnicaCaja2[] cs;
            internal override void Crea(UnicaCtx u, Grupo padre, Color ac)
            {
                U = u; Acento = ac;
                rotulo = new UnicaRenglon2(u.FDes, u.FDes); rotulo.SoloRotulo = true; padre.Controls.Add(rotulo);
                CajaPieza rc = ((IPieza)rotulo).Caja; rc.Seleccionable = false; rc.TabStop = false; rc.Mano = false;
                rotulo.Pon(Nombre.ToUpperInvariant(), "", 0, 0, false);
                cs = new UnicaCaja2[Titulos.Length];
                for (int i = 0; i < cs.Length; i++)
                {
                    int k = i;
                    UnicaCaja2 c = new UnicaCaja2(u.FNom, u.FDes, Titulos[i], Subtitulos[i]);
                    ((IPieza)c).Caja.Name = "Unica:" + Nombre + ":" + k;
                    c.Elige += delegate { try { Pon(k); if (U != null) U.Cambio(); } catch (Exception ex) { RocolaOs.Falla("ventana-unica", "quien lo va a usar", ex); } Refresca(); };
                    cs[i] = c; padre.Controls.Add(c);
                }
                Refresca();
            }
            internal override void Esconde(bool si) { OcultaVista = si; if (rotulo != null) rotulo.Visible = !si; if (cs != null) foreach (UnicaCaja2 c in cs) c.Visible = !si; }
            internal override int AltoPara(int w) { return 18 + 6 + 60; }
            internal override void Coloca(int x, int y, int w)
            {
                if (OcultaVista) return;
                rotulo.SetBounds(x, y, w, 18);
                int n = cs.Length, cw = (w - (n - 1) * 8) / n;
                for (int i = 0; i < n; i++) cs[i].SetBounds(x + i * (cw + 8), y + 24, i == n - 1 ? w - (n - 1) * (cw + 8) : cw, 60);
            }
            internal override bool Refresca() { int v = 0; try { v = Lee(); } catch { } for (int i = 0; i < cs.Length; i++) cs[i].Pon(i == v); return false; }
            internal override string Describe() { return "eleccion de " + Titulos.Length + " cajas (" + string.Join(", ", Titulos) + ")"; }
        }

        internal sealed class UnicaCaja2 : IPieza
        {
            private readonly CajaPieza caja;
            CajaPieza IPieza.Caja { get { return caja; } }
            private readonly Letra letra, chica; private readonly string tit, sub; private bool elegido;
            internal event Action Elige;
            internal UnicaCaja2(Letra l, Letra c, string t, string s)
            {
                letra = l; chica = c; tit = t; sub = s;
                caja = new CajaPieza(this, 0, 0); caja.Transparente = true; caja.RepintaConMedida = true; caja.BackColor = Color.Transparent;
                caja.Seleccionable = true; caja.TabStop = true; caja.Mano = true;
            }
            internal void SetBounds(int x, int y, int w, int h) { caja.SetBounds(x, y, w, h); }
            internal bool Visible { get { return caja.Visible; } set { caja.Visible = value; } }
            internal void Pon(bool sel) { if (sel == elegido) return; elegido = sel; caja.Invalidate(); }
            void IPieza.RatonAbajo(Raton e) { caja.Focus(); if (Elige != null) Elige(); }
            bool IPieza.QuiereTecla(Tecla k) { return k == Tecla.Space; }
            void IPieza.TeclaAbajo(PulsoTecla e) { if (e.KeyCode == Tecla.Space || e.KeyCode == Tecla.Enter) { if (Elige != null) Elige(); e.Handled = true; } }
            void IPieza.AlRecibirFoco() { caja.Invalidate(); }
            void IPieza.AlPerderFoco() { caja.Invalidate(); }
            void IPieza.PintaContenido(SKCanvas g)
            {
                int w = caja.Bounds.Width, h = caja.Bounds.Height;
                Color rel = elegido ? Color.FromArgb(28, 62, 104) : Color.FromArgb(18, 23, 47);
                Color bor = elegido ? Color.FromArgb(150, 205, 255) : (caja.Focused ? Color.FromArgb(110, 130, 190) : Color.FromArgb(60, 72, 118));
                using (SKPath pa = ContornoRedondo(new Rectangle(0, 0, w - 1, h - 1), 7))
                using (SKPaint b = PinturaXp.Pincel(rel))
                using (SKPaint pn = PinturaXp.Pluma(bor, 1f)) { Pixel.Rellena(g, pa, b, true); Pixel.Traza(g, pa, pn, true); }
                // el circulo de la opcion (lleno si es la elegida)
                Color cc = elegido ? Color.White : Color.FromArgb(138, 149, 182);
                using (SKPaint pn = PinturaXp.Pluma(cc, 1.5f)) g.DrawCircle(16, 15, 6, pn);
                if (elegido) using (SKPaint b = PinturaXp.Pincel(cc)) g.DrawCircle(16, 15, 3, b);
                const BanderasGdi B = BanderasGdi.EnMedio | BanderasGdi.UnRenglon | BanderasGdi.SinPrefijo | BanderasGdi.PuntosAlFinal;
                TextoGdi.Escribe(g, g.TotalMatrix, tit, letra, new Rectangle(28, 4, Math.Max(1, w - 34), 22), elegido ? Color.White : Color.FromArgb(200, 210, 238), B, false);
                TextoGdi.Escribe(g, g.TotalMatrix, sub, chica, new Rectangle(28, 25, Math.Max(1, w - 34), h - 28), Color.FromArgb(138, 149, 182), BanderasGdi.Partir | BanderasGdi.SinPrefijo | BanderasGdi.PuntosAlFinal, false);   // (hasta dos renglones)
            }
        }

        internal sealed class UnicaFilaLista2 : UnicaFila
        {
            public int Filas; public Func<int> Lee; public Action<int> Pon;
            private UnicaRenglon2[] rs; private int visto;
            internal override void Crea(UnicaCtx u, Grupo padre, Color ac)
            {
                U = u; Acento = ac;
                rs = new UnicaRenglon2[Filas];
                for (int i = 0; i < Filas; i++)
                {
                    int k = i;
                    UnicaRenglon2 r = new UnicaRenglon2(u.FDes, u.FDes);
                    ((IPieza)r).Caja.Name = "Unica:" + Nombre + ":" + k;
                    r.Elige += delegate { try { Pon(k); if (U != null) U.Cambio(); } catch (Exception ex) { RocolaOs.Falla("ventana-unica", "la lista de telefonos", ex); } Refresca(); };
                    rs[i] = r; padre.Controls.Add(r);
                }
                Refresca();
            }
            internal override int AltoPara(int w) { return Filas * 44 + (Filas - 1) * 4; }
            internal override void Coloca(int x, int y, int w) { for (int i = 0; i < rs.Length; i++) rs[i].SetBounds(x, y + i * 48, w, 44); }
            internal override bool Refresca()
            {
                RocolaOsTelefonoEnlazado[] l = RocolaOsTelefono.Lista();
                bool t1 = RocolaOsTelSeguro.Encendida || RocolaOsTelefono.HayCon('s'), t2 = RocolaOsTelSeguro.RolesActiva || RocolaOsTelefono.HayCon('e');
                int sel = -1; try { sel = Lee(); } catch { }
                visto = l.Length;
                for (int i = 0; i < rs.Length; i++)
                {
                    if (i >= l.Length) { rs[i].Visible = false; continue; }
                    RocolaOsTelefonoEnlazado t = l[i];
                    rs[i].Visible = true;
                    rs[i].Pon(t.Nombre, UnicaTelCuando(t.Ultima), t1 ? (t.Seguro ? 1 : 2) : 0, t2 ? (t.Encargado ? 2 : 1) : 0, i == sel);
                }
                return false;
            }
            internal override string Describe() { return "lista de " + Filas + " renglones dobles (" + visto + " ahora), elegible"; }
        }

        internal sealed class UnicaRenglon2 : IPieza
        {
            private readonly CajaPieza caja;
            CajaPieza IPieza.Caja { get { return caja; } }
            private readonly Letra letra, chica;
            private string izq = "", der = ""; private int seg, rol; private bool elegido;
            internal bool SoloRotulo;   // (UnicaFilaQuien) solo el texto chico, sin caja ni seleccion
            internal event Action Elige;
            internal UnicaRenglon2(Letra l, Letra c)
            {
                letra = l; chica = c;
                caja = new CajaPieza(this, 0, 0); caja.Transparente = true; caja.RepintaConMedida = true; caja.BackColor = Color.Transparent;
                caja.Seleccionable = true; caja.TabStop = true; caja.Mano = true;
            }
            internal void SetBounds(int x, int y, int w, int h) { caja.SetBounds(x, y, w, h); }
            internal bool Visible { get { return caja.Visible; } set { caja.Visible = value; } }
            // seg: 0 nada, 1 «seguro», 2 «enlazar otra vez»; rol: 0 nada, 1 «Dueño», 2 «Encargado»
            internal void Pon(string i, string d, int s, int r, bool sel)
            { i = i ?? ""; d = d ?? ""; if (i == izq && d == der && s == seg && r == rol && sel == elegido) return; izq = i; der = d; seg = s; rol = r; elegido = sel; caja.Invalidate(); }
            void IPieza.RatonAbajo(Raton e) { caja.Focus(); if (Elige != null) Elige(); }
            bool IPieza.QuiereTecla(Tecla k) { return k == Tecla.Space; }
            void IPieza.TeclaAbajo(PulsoTecla e) { if (e.KeyCode == Tecla.Space || e.KeyCode == Tecla.Enter) { if (Elige != null) Elige(); e.Handled = true; } }
            void IPieza.AlRecibirFoco() { caja.Invalidate(); }
            void IPieza.AlPerderFoco() { caja.Invalidate(); }
            void IPieza.PintaContenido(SKCanvas g)
            {
                int w = caja.Bounds.Width, h = caja.Bounds.Height, m = h / 2;
                if (SoloRotulo) { TextoGdi.Escribe(g, g.TotalMatrix, izq, chica, new Rectangle(0, 0, Math.Max(1, w), h), Color.FromArgb(200, 210, 238), BanderasGdi.EnMedio | BanderasGdi.UnRenglon | BanderasGdi.SinPrefijo | BanderasGdi.PuntosAlFinal, false); return; }
                Color rel = elegido ? Color.FromArgb(28, 62, 104) : Color.FromArgb(18, 23, 47);
                Color bor = elegido ? Color.FromArgb(150, 205, 255) : (caja.Focused ? Color.FromArgb(110, 130, 190) : Color.FromArgb(18, 23, 47));
                using (SKPath pa = ContornoRedondo(new Rectangle(0, 0, w - 1, h - 1), 7))
                using (SKPaint b = PinturaXp.Pincel(rel))
                using (SKPaint pn = PinturaXp.Pluma(bor, 1f)) { Pixel.Rellena(g, pa, b, true); Pixel.Traza(g, pa, pn, true); }
                const BanderasGdi B = BanderasGdi.EnMedio | BanderasGdi.UnRenglon | BanderasGdi.SinPrefijo | BanderasGdi.PuntosAlFinal;
                int anchoDer = der.Length == 0 ? 0 : Math.Min(w / 2, TextoGdi.Mide(der, chica).Width + 6);
                TextoGdi.Escribe(g, g.TotalMatrix, izq, letra, new Rectangle(10, 2, Math.Max(1, w - 20 - anchoDer), m - 2), elegido ? Color.White : Color.FromArgb(200, 210, 238), B, false);
                if (anchoDer > 0) TextoGdi.Escribe(g, g.TotalMatrix, der, chica, new Rectangle(w - 10 - anchoDer, 2, anchoDer, m - 2), Color.FromArgb(138, 149, 182), B | BanderasGdi.Derecha, false);
                int x = 10;
                if (rol != 0) x = Punto(g, x, m, h - m - 2, rol == 2 ? "● Encargado" : "● Dueño", rol == 2 ? Color.FromArgb(233, 196, 106) : Color.FromArgb(150, 205, 255), B);
                if (seg != 0) Punto(g, x, m, h - m - 2, seg == 1 ? "● seguro" : "● enlazar otra vez", seg == 1 ? Color.FromArgb(60, 207, 126) : Color.FromArgb(233, 196, 106), B);
            }
            private int Punto(SKCanvas g, int x, int y, int alto, string s, Color c, BanderasGdi b)
            {
                int a = TextoGdi.Mide(s, chica).Width + 4;
                TextoGdi.Escribe(g, g.TotalMatrix, s, chica, new Rectangle(x, y, a, alto), c, b, false);
                return x + a + 14;
            }
        }
    }
}
