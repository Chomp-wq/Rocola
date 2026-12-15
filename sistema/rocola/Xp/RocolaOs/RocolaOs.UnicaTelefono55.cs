// ROCOLA OS (la 55, encargo de claude/55-telefono): LA CUARTA PESTANA DE CTRL+F3 -> TELEFONO, «MAS FUNCIONES»: los interruptores de F35, B29, T1 y T2 (no caben sin
// desplazar en la de «Telefonos», como hizo TF con «Pedir musica»). Todos APAGADOS de fabrica; valen al momento.
// Y lo de T1 en la pestana «Telefonos»: la lista de dos renglones (maqueta t1-rocola-telefonos.png) cuando T1 esta en uso; con todo apagado la pestana es la de siempre.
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
                    UnicaB.Os("Llave que no viaja por el WiFi", "El QR lleva la llave después del «#» (el navegador nunca la manda) y cada orden va firmada con un número que solo vale una vez. Los teléfonos ya enlazados siguen como hoy hasta que los enlaces otra vez.", RocolaOsTelSeguro.Clave, nuevo: true)),
            };
        }

        // (T1) la lista de dos renglones: nombre y ultima conexion arriba; abajo «● seguro» / «● enlazar otra vez»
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
                bool t1 = RocolaOsTelSeguro.Encendida || RocolaOsTelefono.HayCon('s');
                int sel = -1; try { sel = Lee(); } catch { }
                visto = l.Length;
                for (int i = 0; i < rs.Length; i++)
                {
                    if (i >= l.Length) { rs[i].Visible = false; continue; }
                    RocolaOsTelefonoEnlazado t = l[i];
                    rs[i].Visible = true;
                    rs[i].Pon(t.Nombre, UnicaTelCuando(t.Ultima), t1 ? (t.Seguro ? 1 : 2) : 0, i == sel);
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
            private string izq = "", der = ""; private int seg; private bool elegido;
            internal event Action Elige;
            internal UnicaRenglon2(Letra l, Letra c)
            {
                letra = l; chica = c;
                caja = new CajaPieza(this, 0, 0); caja.Transparente = true; caja.RepintaConMedida = true; caja.BackColor = Color.Transparent;
                caja.Seleccionable = true; caja.TabStop = true; caja.Mano = true;
            }
            internal void SetBounds(int x, int y, int w, int h) { caja.SetBounds(x, y, w, h); }
            internal bool Visible { get { return caja.Visible; } set { caja.Visible = value; } }
            // seg: 0 nada, 1 «seguro», 2 «enlazar otra vez»
            internal void Pon(string i, string d, int s, bool sel)
            { i = i ?? ""; d = d ?? ""; if (i == izq && d == der && s == seg && sel == elegido) return; izq = i; der = d; seg = s; elegido = sel; caja.Invalidate(); }
            void IPieza.RatonAbajo(Raton e) { caja.Focus(); if (Elige != null) Elige(); }
            bool IPieza.QuiereTecla(Tecla k) { return k == Tecla.Space; }
            void IPieza.TeclaAbajo(PulsoTecla e) { if (e.KeyCode == Tecla.Space || e.KeyCode == Tecla.Enter) { if (Elige != null) Elige(); e.Handled = true; } }
            void IPieza.AlRecibirFoco() { caja.Invalidate(); }
            void IPieza.AlPerderFoco() { caja.Invalidate(); }
            void IPieza.PintaContenido(SKCanvas g)
            {
                int w = caja.Bounds.Width, h = caja.Bounds.Height, m = h / 2;
                Color rel = elegido ? Color.FromArgb(28, 62, 104) : Color.FromArgb(18, 23, 47);
                Color bor = elegido ? Color.FromArgb(150, 205, 255) : (caja.Focused ? Color.FromArgb(110, 130, 190) : Color.FromArgb(18, 23, 47));
                using (SKPath pa = ContornoRedondo(new Rectangle(0, 0, w - 1, h - 1), 7))
                using (SKPaint b = PinturaXp.Pincel(rel))
                using (SKPaint pn = PinturaXp.Pluma(bor, 1f)) { Pixel.Rellena(g, pa, b, true); Pixel.Traza(g, pa, pn, true); }
                const BanderasGdi B = BanderasGdi.EnMedio | BanderasGdi.UnRenglon | BanderasGdi.SinPrefijo | BanderasGdi.PuntosAlFinal;
                int anchoDer = der.Length == 0 ? 0 : Math.Min(w / 2, TextoGdi.Mide(der, chica).Width + 6);
                TextoGdi.Escribe(g, g.TotalMatrix, izq, letra, new Rectangle(10, 2, Math.Max(1, w - 20 - anchoDer), m - 2), elegido ? Color.White : Color.FromArgb(200, 210, 238), B, false);
                if (anchoDer > 0) TextoGdi.Escribe(g, g.TotalMatrix, der, chica, new Rectangle(w - 10 - anchoDer, 2, anchoDer, m - 2), Color.FromArgb(138, 149, 182), B | BanderasGdi.Derecha, false);
                if (seg != 0) Punto(g, 10, m, h - m - 2, seg == 1 ? "● seguro" : "● enlazar otra vez", seg == 1 ? Color.FromArgb(60, 207, 126) : Color.FromArgb(233, 196, 106), B);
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
