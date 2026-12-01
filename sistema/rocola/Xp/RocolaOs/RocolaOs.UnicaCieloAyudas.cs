// ROCOLA OS (ventana unica de ajustes): LAS AYUDAS DE LAS SECCIONES «CIELO» Y «PANTALLA» (RocolaOs.UnicaCielo*.cs y RocolaOs.UnicaPantalla.cs).
// Lo que las dos comparten, para no repetir cuentas:
//   UnicaB.Os        un interruptor de una clave de rocola_os.txt que vale en vivo (una idea del cielo: sol, nubes, relampagos...).
//   UnicaB.Funcion   un interruptor de una FUNCION (cielo, fiestas, clima, aurora_vibra, letra_cielo): se guarda al momento pero vale desde el
//                    SIGUIENTE ARRANQUE (se decide una vez por arranque: RocolaOs.Encendida). Mientras lo guardado no es lo que esta en marcha, el
//                    renglon del interruptor lo dice en ambar («Empieza al reabrir la rocola.» / «Se quita al reabrir la rocola.») SIN ponerlo en gris
//                    (un motivo del marco apaga el mando; aqui hay que poder volver a tocarlo): por eso es una fila propia.
//   UnicaB.Xp        un interruptor de una variable de XP (Rendimiento.cs, PantallaVivaGpu.cs...): hace lo mismo que el suyo de Ctrl+F3, con
//                    AplicaEfectosGpu al cambiarlo.
//   UnicaB.Idea      el motivo gris de una idea cuya funcion esta apagada («Necesita «Cielo vivo».»).
// Sin Rocola OS armado del todo (la prueba --prueba-unica usa un Form1 sin construir) todo se guarda igual: lo que toca la tarjeta se salta si no hay.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using Rocola.Nativo;

namespace Rocola
{
    public partial class Form1
    {
        // ================================================================== el interruptor que avisa en ambar sin ponerse en gris
        internal sealed class UnicaFilaInterruptorAviso : UnicaMando
        {
            public string Desc; public Func<string> Motivo, Aviso; public string[] AvisosPosibles = new string[0];
            private UnicaInterruptorPieza sw;
            private bool poniendo; private int ancho;
            private static string De(Func<string> f) { try { return f == null ? null : f(); } catch { return null; } }
            internal override void Crea(UnicaCtx u, Grupo padre, Color ac)
            {
                U = u; Acento = ac;
                sw = new UnicaInterruptorPieza(u.FNom, u.FDes); sw.Acento = ac; sw.Name = "Unica:" + Nombre;
                sw.CheckedChanged += delegate { if (poniendo) return; Establece(sw.Checked ? 1 : 0); Refresca(); };
                padre.Controls.Add(sw);
                Lee();
            }
            private void Lee()
            {
                poniendo = true;
                try { bool v = LeeFn() != 0; if (sw.Checked != v) sw.Checked = v; } finally { poniendo = false; }
                string m = MotivoSinRocolaOs() ?? De(Motivo), a = m == null ? De(Aviso) : null;
                sw.Enabled = m == null;
                sw.Pon(Nombre, m ?? a ?? (Desc ?? ""), m != null ? U.CApagado : U.CTexto, (m != null || a != null) ? U.CAviso : U.CTenue, Nuevo);
            }
            internal override int AltoPara(int w) { ancho = w; return sw.Mide(w); }
            internal override void Coloca(int x, int y, int w) { sw.SetBounds(x, y, w, AltoPara(w)); }
            internal override bool Refresca() { int antes = AltoPara(ancho); Lee(); return AltoPara(ancho) != antes; }
            internal override int[] ValoresDePrueba() { return new[] { 0, 1 }; }
            internal override List<string> Problemas()
            {
                List<string> p = new List<string>();
                PalabrasAnchas(p, "«" + Nombre + "» (nombre)", Nombre, U.FNom, ancho - UnicaInterruptorPieza.Sangria);
                PalabrasAnchas(p, "«" + Nombre + "» (descripcion)", Desc, U.FDes, ancho - UnicaInterruptorPieza.Sangria);
                if (Desc != null && Desc.Contains("\n")) p.Add("«" + Nombre + "»: la descripcion debe ser UN renglon (sin saltos)");
                foreach (string s in AvisosPosibles) PalabrasAnchas(p, "«" + Nombre + "» (aviso)", s, U.FDes, ancho - UnicaInterruptorPieza.Sangria);
                return p;
            }
        }

        // ================================================================== las ayudas
        internal static class UnicaB
        {
            internal const string AvisoEmpieza = "Empieza al reabrir la rocola.", AvisoSeQuita = "Se quita al reabrir la rocola.";

            // el valor de fabrica de una clave de rocola_os.txt (el que ella declara: asi la fila y la clave no pueden discrepar)
            internal static bool Fab(string clave)
            {
                RocolaOsClave c = RocolaOs.ClaveDe(clave);
                return c != null && c.DeFabrica == "1";
            }
            internal static void Pon(string clave, bool v) { RocolaOs.PonAjuste(clave, v ? "1" : "0"); }

            // el primer motivo que se de (en gris); null si ninguno
            internal static Func<string> Primero(params Func<string>[] ms)
            {
                return delegate
                {
                    foreach (Func<string> m in ms) { if (m == null) continue; string s = null; try { s = m(); } catch { } if (s != null) return s; }
                    return null;
                };
            }

            // «Necesita «Cielo vivo».»: la idea vale solo con su funcion PEDIDA (lo guardado, no lo que esta en marcha, como hoy en Ctrl+F4)
            internal static Func<string> Idea(string funcion, string nombreDeLaFila)
            {
                return () => RocolaOs.AjusteSiNo(funcion) ? null : "Necesita «" + nombreDeLaFila + "».";
            }

            // lo que dice una funcion cuando lo guardado no es lo que esta en marcha
            internal static string Pendiente(string funcion)
            {
                bool va = RocolaOs.Encendida(funcion), pide = RocolaOs.AjusteSiNo(funcion);
                if (!va && pide) return AvisoEmpieza;
                if (va && !pide) return AvisoSeQuita;
                return null;
            }

            // UNA IDEA que vale en vivo: su clave de rocola_os.txt, su valor de fabrica, su motivo si depende de otra
            internal static UnicaFila Os(string nombre, string desc, string clave, Func<string> motivo = null, bool nuevo = false)
            {
                return UnicaFilas.Interruptor(nombre, desc, () => RocolaOs.AjusteSiNo(clave), v => Pon(clave, v), fabrica: Fab(clave), clave: clave, motivo: motivo, nuevo: nuevo);
            }

            // UNA FUNCION (vale desde el siguiente arranque): su clave de rocola_os.txt y el aviso en ambar
            internal static UnicaFila Funcion(string nombre, string desc, string clave, Func<string> motivo = null, bool nuevo = false)
            {
                return new UnicaFilaInterruptorAviso
                {
                    Nombre = nombre, Desc = desc, Clave = clave, Motivo = motivo, Nuevo = nuevo, Fabrica = Fab(clave) ? 1 : 0,
                    LeeFn = () => RocolaOs.AjusteSiNo(clave) ? 1 : 0, PonFn = v => Pon(clave, v != 0),
                    Aviso = () => Pendiente(clave), AvisosPosibles = new[] { AvisoEmpieza, AvisoSeQuita },
                };
            }

            // UNA VARIABLE DE XP (su interruptor de Ctrl+F3): lee, pone (y aplica a la tarjeta como el suyo), de fabrica y su clave de rocola_config.txt
            internal static UnicaFila Xp(Form1 f, string nombre, string desc, Func<bool> lee, Action<bool> pon, bool fabrica, string claveConfig,
                Func<string> motivo = null, bool conTarjeta = true, bool aplica = true)
            {
                Func<string> m = conTarjeta ? Primero(f.UnicaSinTarjeta, motivo) : motivo;
                return UnicaFilas.Interruptor(nombre, desc, lee, v => { pon(v); if (aplica) f.UnicaAplica(); }, fabrica: fabrica, claveConfig: claveConfig, motivo: m);
            }
        }

        // «Esto solo se ve con la tarjeta grafica» (SoloConTarjeta de Ctrl+F3)
        internal string UnicaSinTarjeta() { return HayTarjeta() ? null : "Solo se ve con la tarjeta gráfica."; }

        // lo que hace Ctrl+F3 tras tocar un interruptor de la tarjeta: aplicarlo (sin nada armado, como en la prueba, no hay a quien)
        internal void UnicaAplica()
        {
            if (albumView == null && gpuPanel == null && progress == null) return;
            try { AplicaEfectosGpu(); } catch (Exception ex) { RocolaOs.Falla("ventana-unica", "aplicar los efectos", ex); }
        }
        // y el fondo (los cuatro colores): se ve detras de la ventana
        internal void UnicaRepintaFondo()
        {
            if (albumView == null && gpuPanel == null && formStars == null) return;
            try { RepintaFondo(); } catch (Exception ex) { RocolaOs.Falla("ventana-unica", "repintar el fondo", ex); }
        }
    }
}
