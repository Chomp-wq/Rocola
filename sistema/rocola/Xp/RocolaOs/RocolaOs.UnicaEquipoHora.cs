// ROCOLA OS (ventana unica de ajustes, 2-12-2026): LO QUE SE AGREGA A «EQUIPO» DE LAS MEJORAS ELEGIDAS POR EL DUENO (REVISION_MEJORAS_2026-12-02.md §3 n.os 3, 4 y 7):
//   «La rocola»  -> la tarjeta REABRIR LA ROCOLA: el boton «Reabrir la rocola ahora» (con su pregunta antes), que cierra la rocola en orden y la vuelve a abrir
//                   conservando creditos, cola y lo que suena (RocolaOs.ReabreConservando: la marca del lanzador y SIGUSR1; solo con el lanzador de Rocola OS)
//   «El sistema» -> FECHA Y HORA (la de ahora, de donde vino, «Poner la hora de internet ahora» y «Poner a mano…», que abre la hojita «Poner a mano») y
//                   ACTUALIZACIONES (el interruptor «Instalar las actualizaciones de madrugada» y el aviso de que hay un sistema nuevo esperando)
// La hojita «Poner a mano»: el ano, el mes, el dia, la hora y los minutos con los deslizadores de siempre (el teclado -flechas-, el raton y los botones de la
// rocola, que son teclas, los mueven igual que a los demas); el dia nunca pasa de los del mes (con anos bisiestos) ni el ano baja de 2026; lo que se va a poner
// se dice con palabras («5 de diciembre de 2026 a las 21:40») y «Poner esta fecha y hora…» PREGUNTA antes («¿Poner el 5 de diciembre de 2026 a las 21:40?»).
// El cambio lo hace el guion del sistema rocola-hora (RocolaOs.Hora.cs). Sin Rocola OS o sin el guion: en gris con el motivo.
using System;
using System.Drawing;
using System.Globalization;

namespace Rocola
{
    public partial class Form1
    {
        // ================================================================== REABRIR LA ROCOLA (Equipo > La rocola)
        private static string UnicaReabrirNoSePuede()
        {
            if (!RocolaOs.Activo) return "Necesita Rocola OS encendido.";
            if (!RocolaOsActualizaMadrugada.ConLanzador) return "Solo con el lanzador de Rocola OS: aquí nadie volvería a abrir la rocola.";
            return null;
        }
        private UnicaTarjeta UnicaTarjetaReabrir(UnicaCtx u)
        {
            return UnicaTarjeta.Nueva("REABRIR LA ROCOLA", unicaEqLila, 1,
                UnicaFilas.Botones(UnicaFilas.Boton("Reabrir la rocola ahora", () => UnicaReabreAhora(u), () => UnicaReabrirNoSePuede() != null)),
                UnicaFilas.Texto(() => "Se cierra y vuelve en unos segundos. Conserva los créditos, la cola y lo que suena."),
                UnicaAviso(() => UnicaReabrirNoSePuede()));
        }
        private void UnicaReabreAhora(UnicaCtx u)
        {
            if (UnicaReabrirNoSePuede() != null) return;
            if (!RocolaOsConfirma(UnicaVentanaCtx(u), "¿Reabrir la rocola ahora?",
                "Se cierra y vuelve en unos segundos.\nConserva los créditos, la cola y lo que suena.\nSirve para que valgan los ajustes que dicen «vale al reabrir la rocola».",
                "Sí, reabrir")) return;
            RocolaOs.Apunta("ventana-unica", "«Reabrir la rocola ahora» (Ctrl+F3 -> Equipo): se reabre conservando creditos, cola y lo que suena");
            try { if (u.Dlg != null) u.Dlg.Close(); } catch { }   // (la ventana se cierra primero, como al elegir otra salida de sonido)
            RocolaOs.ReabreConservando("Reabrir la rocola ahora (Ctrl+F3 -> Equipo)");
        }

        // ================================================================== EL SISTEMA (Equipo > El sistema)
        private UnicaTarjeta[] UnicaSistemaTarjetas(UnicaCtx u)
        {
            Func<string> sinHora = () => RocolaOsHora.NoSePuede();
            Func<bool> grisHora = () => sinHora() != null || RocolaOsHora.Corriendo;
            int desde = RocolaOs.AjusteEntero(RocolaOsActualizaMadrugada.ClaveDesde), hasta = RocolaOs.AjusteEntero(RocolaOsActualizaMadrugada.ClaveHasta);
            return new[]
            {
                UnicaTarjeta.Nueva("FECHA Y HORA", unicaEqAzul, 0,
                    UnicaFilas.Texto(() => "Ahora: " + RocolaOsHora.TextoAhora(DateTime.Now) + "."),
                    UnicaFilas.Texto(() => { UnicaLuz l; return RocolaOsHora.Origen(out l); }, () => { UnicaLuz l; RocolaOsHora.Origen(out l); return l; }),
                    UnicaFilas.Botones(UnicaFilas.Boton(() => RocolaOsHora.Corriendo && RocolaOsHora.QueHace != null ? RocolaOsHora.QueHace : "Poner la hora de internet ahora",
                        () => { RocolaOsHora.PoneInternet(); }, grisHora)),
                    UnicaFilas.Botones(UnicaFilas.Boton("Poner a mano…", () => { UnicaHoraInicia(); u.Abre("hora"); }, grisHora)),
                    UnicaAviso(() => { bool b; string m = RocolaOsHora.Mensaje(out b); return m ?? sinHora(); }, () => { bool b; RocolaOsHora.Mensaje(out b); return b; })),
                UnicaTarjeta.Nueva("ACTUALIZACIONES", unicaEqOro, 1,
                    UnicaFilas.Interruptor("Instalar las actualizaciones de madrugada",
                        "Si hay un sistema nuevo y la rocola lleva media hora libre, se reinicia sola entre las " + desde + " y las " + hasta + ".",
                        () => RocolaOs.AjusteSiNo(RocolaOsActualizaMadrugada.ClaveActiva), v => RocolaOs.PonAjuste(RocolaOsActualizaMadrugada.ClaveActiva, v ? "1" : "0"),
                        fabrica: UnicaB.Fab(RocolaOsActualizaMadrugada.ClaveActiva), clave: RocolaOsActualizaMadrugada.ClaveActiva, nuevo: true),
                    UnicaAviso(() => RocolaOsActualizaMadrugada.Pendiente() == null ? null
                        : RocolaOsActualizaMadrugada.YaReiniciadoPor() == RocolaOsActualizaMadrugada.Pendiente()
                            ? "Hay un sistema nuevo esperando: entra al reiniciar. Ya se reinició sola por él y no se repite."
                            : "Hay un sistema nuevo esperando: entra al reiniciar."),
                    UnicaFilas.Texto(() => RocolaOsActualizaMadrugada.Pendiente() == null ? "No hay ningún sistema nuevo esperando." : "Si no se reinicia sola, entra la próxima vez que se prenda.")),
            };
        }

        // ================================================================== LA HOJITA «PONER A MANO»
        // lo que se esta eligiendo (se arma con la fecha y la hora de ahora cada vez que se abre la hojita)
        private static int unicaHoraA = 2026, unicaHoraM = 1, unicaHoraD = 1, unicaHoraH = 0, unicaHoraMi = 0;
        internal static void UnicaHoraInicia()
        {
            DateTime t = DateTime.Now;
            unicaHoraA = Math.Max(RocolaOsHora.AnoMin, Math.Min(RocolaOsHora.AnoMax, t.Year));
            unicaHoraM = t.Month; unicaHoraD = t.Day; unicaHoraH = t.Hour; unicaHoraMi = t.Minute;
            UnicaHoraAcota();
        }
        private static void UnicaHoraAcota()
        {
            unicaHoraA = Math.Max(RocolaOsHora.AnoMin, Math.Min(RocolaOsHora.AnoMax, unicaHoraA));
            unicaHoraM = Math.Max(1, Math.Min(12, unicaHoraM));
            unicaHoraD = Math.Max(1, Math.Min(RocolaOsHora.DiasDelMes(unicaHoraA, unicaHoraM), unicaHoraD));
            unicaHoraH = Math.Max(0, Math.Min(23, unicaHoraH));
            unicaHoraMi = Math.Max(0, Math.Min(59, unicaHoraMi));
        }
        private static string UnicaHoraTexto()
        {
            return RocolaOsHora.TextoFecha(unicaHoraA, unicaHoraM, unicaHoraD) + " a las " + RocolaOsHora.TextoHora(unicaHoraH, unicaHoraMi);
        }

        private UnicaHoja UnicaHoraHoja(UnicaCtx u)
        {
            return new UnicaHoja
            {
                Titulo = "Poner a mano",
                Subtitulo = "Elige la fecha y la hora con las flechas o el ratón. Antes de poner nada, la rocola pregunta.",
                Tarjetas = new[]
                {
                    UnicaTarjeta.Nueva("FECHA Y HORA", unicaEqAzul, -1,
                        UnicaFilas.Deslizador("Año", null, RocolaOsHora.AnoMin, RocolaOsHora.AnoMax, () => unicaHoraA, v => { unicaHoraA = v; UnicaHoraAcota(); },
                            v => v.ToString(CultureInfo.InvariantCulture), noDeFabrica: true, compacto: true),
                        UnicaFilas.Deslizador("Mes", null, 1, 12, () => unicaHoraM, v => { unicaHoraM = v; UnicaHoraAcota(); }, v => RocolaOsHora.NombreMes(v).Substring(0, 3), noDeFabrica: true, compacto: true),
                        UnicaFilas.Deslizador("Día", null, 1, 31, () => unicaHoraD, v => { unicaHoraD = v; UnicaHoraAcota(); }, v => v.ToString(CultureInfo.InvariantCulture),
                            noDeFabrica: true, compacto: true, maxFn: () => RocolaOsHora.DiasDelMes(unicaHoraA, unicaHoraM)),
                        UnicaFilas.Deslizador("Hora", null, 0, 23, () => unicaHoraH, v => { unicaHoraH = v; UnicaHoraAcota(); }, v => v.ToString("00", CultureInfo.InvariantCulture), noDeFabrica: true, compacto: true),
                        UnicaFilas.Deslizador("Min.", null, 0, 59, () => unicaHoraMi, v => { unicaHoraMi = v; UnicaHoraAcota(); }, v => v.ToString("00", CultureInfo.InvariantCulture), noDeFabrica: true, compacto: true),
                        UnicaFilas.Texto(() => "Vas a poner: " + UnicaHoraTexto() + "."),
                        UnicaAviso(() => RocolaOsHora.NoSePuede()),
                        UnicaFilas.Botones(
                            UnicaFilas.Boton("Poner esta fecha y hora…", () => UnicaHoraPon(u), () => RocolaOsHora.NoSePuede() != null || RocolaOsHora.Corriendo),
                            UnicaFilas.Boton("Cancelar", () => u.Vuelve()))),
                },
            };
        }
        private void UnicaHoraPon(UnicaCtx u)
        {
            UnicaHoraAcota();
            string mal = RocolaOsHora.Valida(unicaHoraA, unicaHoraM, unicaHoraD, unicaHoraH, unicaHoraMi);
            if (mal != null) return;   // (los deslizadores no dejan llegar aqui con una fecha imposible; por si acaso, no se hace nada)
            if (!RocolaOsConfirma(UnicaVentanaCtx(u), "¿Poner el " + RocolaOsHora.TextoFecha(unicaHoraA, unicaHoraM, unicaHoraD) + " a las " + RocolaOsHora.TextoHora(unicaHoraH, unicaHoraMi) + "?",
                "La fecha y la hora de la rocola cambian ahora, y quedan guardadas en el reloj del equipo.\nLos créditos y la cola no se tocan.", "Sí, poner")) return;
            RocolaOs.Apunta("ventana-unica", "poner la hora a mano: " + RocolaOsHora.ArgFecha(unicaHoraA, unicaHoraM, unicaHoraD) + " " + RocolaOsHora.ArgHora(unicaHoraH, unicaHoraMi));
            RocolaOsHora.PoneAMano(unicaHoraA, unicaHoraM, unicaHoraD, unicaHoraH, unicaHoraMi);
            u.Cambio();
            u.Vuelve();   // (de vuelta en «El sistema»: ahi se ve el «Poniendo la hora…» y luego el «Listo»)
        }
    }
}
