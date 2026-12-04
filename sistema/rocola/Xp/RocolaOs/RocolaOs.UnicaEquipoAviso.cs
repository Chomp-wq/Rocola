// ROCOLA OS (ventana unica de ajustes): UNA FILA DE AVISO para las secciones Spotify, Equipo y Archivos. Es un renglon (o varios) de texto en AMBAR
// (o en verde, si lo que dice salio bien) que SOLO OCUPA SITIO cuando tiene algo que decir: sin texto mide 0 px y no se pinta, asi que no deja un
// hueco entre dos mandos. Sirve para lo que el marco no da con una fila de mando: «Empieza al reabrir la rocola.» bajo un interruptor SIN ponerlo
// en gris (el «motivo» de un interruptor lo desactiva, y entonces no se podria volver a quitar lo que se acaba de poner), el resultado de un boton
// («Vaciada: 12 archivos.»), un aviso de «sin tarjeta grafica».
// (Propuesta para el marco, si se quiere quitar esta fila: un parametro «aviso» de UnicaFilas.Interruptor, una funcion que devuelve el texto ambar
// que se ve SIN desactivar el interruptor.)
using System;
using System.Collections.Generic;
using System.Drawing;
using Rocola.Nativo;

namespace Rocola
{
    public partial class Form1
    {
        internal sealed class UnicaFilaAviso : UnicaFila
        {
            public Func<string> Texto;
            public Func<bool> Bien;     // true: en verde (salio bien); nulo o false: en ambar
            public Func<bool> Mal;      // (3-12-2026) true: en ROJO (algo fallo: Actualizaciones); manda sobre las otras dos
            private Rotulo r; private int ancho, alto; private string visto; private int x, y;
            private const int Arriba = 6;   // el aire de arriba va dentro de la fila (Separacion = 0: sin texto no deja hueco)
            internal override void Crea(UnicaCtx u, Grupo padre, Color ac)
            {
                U = u; Acento = ac;
                r = Rot(padre, u.FDes, u.CAviso);
                Lee();
            }
            private string Ahora() { try { return Texto() ?? ""; } catch { return ""; } }
            private void Lee()
            {
                string t = Ahora(); visto = t;
                bool bien = false; try { bien = Bien != null && Bien(); } catch { }
                if (r.Text != t) r.Text = t;
                bool mal = false; try { mal = Mal != null && Mal(); } catch { }
                Color c = mal ? Color.FromArgb(255, 120, 120) : bien ? U.COk : U.CAviso;
                if (r.ForeColor != c) r.ForeColor = c;
                CajaPieza cj = ((IPieza)r).Caja;
                bool ve = t.Length > 0 && !OcultaVista;
                if (cj.Visible != ve) cj.Visible = ve;
            }
            internal override int AltoPara(int w) { ancho = w; string t = visto ?? Ahora(); return t.Length == 0 || OcultaVista ? 0 : Arriba + Math.Max(16, AltoTexto(t, U.FDes, w)); }
            // (4-12-2026) un aviso que a veces no corresponde (Actualizaciones: solo con el sistema listo): oculto no ocupa sitio ni se ve
            internal override void Esconde(bool si) { OcultaVista = si; if (r != null) ((IPieza)r).Caja.Visible = !si && (visto ?? "").Length > 0; }
            internal override void Coloca(int x0, int y0, int w)
            {
                x = x0; y = y0; int h = AltoPara(w);
                r.SetBounds(x, y + (h > 0 ? Arriba : 0), w, Math.Max(0, h - Arriba));
            }
            internal override bool Refresca()
            {
                int antes = AltoPara(ancho); Lee(); int despues = AltoPara(ancho);
                if (despues != antes) return true;
                return false;
            }
            internal override string Describe() { return "aviso «" + (visto ?? "").Replace("\n", " / ") + "»"; }
            internal override List<string> Problemas()
            {
                List<string> p = new List<string>();
                if (!OcultaVista) PalabrasAnchas(p, "aviso", visto, U.FDes, ancho);
                return p;
            }
        }

        // «Aviso(() => texto)»: Separacion 0 (sin texto no ocupa ni el hueco de antes)
        internal static UnicaFila UnicaAviso(Func<string> texto, Func<bool> bien = null, Func<bool> mal = null)
        {
            return new UnicaFilaAviso { Nombre = "aviso", Texto = texto, Bien = bien, Mal = mal, Separacion = 0 };
        }
    }
}
