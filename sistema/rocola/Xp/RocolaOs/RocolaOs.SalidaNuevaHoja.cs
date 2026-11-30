// ROCOLA OS (cadena de audio nueva; CADENA_NUEVA.md §4; CADENA_NUEVA_salida.md): LA SALIDA NUEVA EN LA HOJA «SONIDO» DE CTRL+F4.
// Debajo de «LA QUE SE USA» (RocolaOs.VentanaSalida.cs), un bloque «SALIDA NUEVA»: lo que se abrio (la tarjeta por su nombre, el formato y
// la frecuencia de verdad, si tiene control de volumen por hardware), el volumen del dueno en dB, si actuo la proteccion, si los videos van
// por la rocola y los avisos (la tarjeta guardada que no esta, o el RESPALDO si no abrio por hw:); desde el 28-11-2026 la salida nueva es la
// unica (CADENA_NUEVA.md, «La cadena vieja borrada»): el boton de la izquierda ya no la enciende ni la apaga (sin «¿Se oye bien?»), dice
// «Siempre encendida» en gris; «Más y medir el DAC...», una hoja con todo eso en grande, el volumen a mano, la salud y, en sus propias hojas,
// LA MEDIDA DEL CONVERTIDOR (RocolaOs.SalidaNuevaMide.cs) y LA SENAL PARA AJUSTAR EL AMPLIFICADOR (RocolaOs.SalidaNuevaAjuste.cs):
// RocolaOs.SalidaNuevaHojaMas.cs.
using System;
using System.Drawing;
using System.Globalization;
using System.Text;
using Rocola.Nativo;

namespace Rocola
{
    public partial class Form1
    {
        // EL BLOQUE de la tarjeta «LA QUE SE USA» (desde y): devuelve lo que se repinta cada medio segundo
        private Action RocolaOsSalidaNuevaBloque(RocolaOsVentanaCtx x, Tarjeta t, int y, Action<string, bool> estado)
        {
            const int ancho = 424;
            Color cTit = Color.FromArgb(150, 190, 255);
            Rotulo lTit = new Rotulo(); lTit.SetBounds(16, y, ancho, 18); lTit.BackColor = Color.Transparent; lTit.ForeColor = cTit; lTit.Font = x.FNom;
            lTit.Text = "SALIDA NUEVA · 24 bits, 44,1 kHz, siempre abierta";
            Rotulo lDiag = new Rotulo(); lDiag.SetBounds(16, y + 20, ancho, 102); lDiag.BackColor = Color.Transparent; lDiag.ForeColor = x.CTenue; lDiag.Font = x.FDes;
            BotonPlano bNueva = new BotonPlano(); bNueva.SetBounds(16, y + 126, 206, 34); bNueva.Font = x.FBot;
            BotonPlano bMas = new BotonPlano(); bMas.SetBounds(234, y + 126, 206, 34); bMas.Font = x.FBot; bMas.Text = "Más y medir el DAC...";
            t.Controls.Add(lTit); t.Controls.Add(lDiag); t.Controls.Add(bNueva); t.Controls.Add(bMas);
            bool va = RocolaOs.Encendida(RocolaOs.NombreSalida), encendida = RocolaOs.Encendida(SalidaNueva.NombreFuncion);
            Action pinta = delegate
            {
                lDiag.Text = RocolaOsSalidaNuevaTexto(false);
                // (en ambar si algo no va: encendida y rendida o sin tarjeta, con un aviso o si actuo la proteccion)
                bool mal = encendida && (!SalidaNueva.Abierta || SalidaNueva.Aviso.Length > 0 || SalidaNueva.Respaldo.Length > 0 || SalidaNueva.ProteccionVeces > 0);
                lDiag.ForeColor = mal ? x.CAviso : x.CTenue;
                // (28-11-2026) ya no se enciende ni se apaga: la salida nueva es la unica (se respalda sola si no abre por hw:)
                bNueva.Text = encendida ? "Siempre encendida" : "Sin la salida nueva (lista)";
                bNueva.Relleno = Color.FromArgb(28, 34, 62);
                bNueva.Borde = Color.FromArgb(60, 72, 118);
                bNueva.Enabled = false;
                bMas.Enabled = va;
                bNueva.Invalidate(); bMas.Invalidate();
            };
            bMas.Click += delegate { try { RocolaOsSalidaNuevaHoja(x); } catch (Exception ex) { RocolaOs.Falla(SalidaNueva.NombreFuncion, "la hoja de la salida nueva", ex); } pinta(); };
            pinta();
            return pinta;
        }

        // LO QUE DICE (corto en el bloque; largo en la hoja)
        internal static string RocolaOsSalidaNuevaTexto(bool largo)
        {
            StringBuilder sb = new StringBuilder();
            if (!RocolaOs.Encendida(SalidaNueva.NombreFuncion))
            {
                sb.Append("Con esta lista de ROCOLA_OS (pruebas) no va: lo de XP (la tarjeta por su número, plughw, 16 bits y a la frecuencia de cada canción).");
                return sb.ToString();
            }
            if (!SalidaNueva.Abierta) sb.Append("Sin tarjeta ahora: ").Append(SalidaNueva.Motivo.Length > 0 ? SalidaNueva.Motivo : "abriendo").Append(" (se vuelve a buscar cada segundo).\n");
            else if (SalidaNueva.Respaldo.Length > 0) sb.Append("RESPALDO: ").Append(SalidaNueva.Respaldo.StartsWith("respaldo: ", StringComparison.OrdinalIgnoreCase) ? SalidaNueva.Respaldo.Substring(10) : SalidaNueva.Respaldo).Append(".\n");
            else
            {
                sb.Append("Tarjeta: ").Append(SalidaNueva.TarjetaNombre.Length > 0 ? SalidaNueva.TarjetaNombre : SalidaNueva.PcmNombre).Append(SalidaNueva.TarjetaUsb ? " (USB)" : "")
                  .Append(" · ").Append(SalidaNueva.PcmNombre).Append('\n');
                sb.Append("Abierta: ").Append(SalidaNueva.TextoFormato()).Append(" · búfer ").Append(SalidaNueva.RetrasoTarjetaMs).Append("\u00A0ms");
                if (largo) sb.Append(" · periodo ").Append(SalidaNueva.PeriodoAbierto * 1000 / SalidaNueva.Tasa).Append("\u00A0ms");
                sb.Append('\n');
            }
            sb.Append("Volumen por hardware: ").Append(SalidaNueva.ControlHw.Length > 0 ? SalidaNueva.ControlHw : "—").Append('\n');
            sb.Append("Volumen del dueño: ").Append(SalidaNueva.VolumenDb.ToString(CultureInfo.InvariantCulture)).Append(" dB (digital)").Append(SalidaNueva.Mudo ? " · EN SILENCIO" : "").Append('\n');
            sb.Append("Protección 0 dBFS: ").Append(SalidaNueva.ProteccionVeces == 0 ? "no ha actuado" : "ACTUÓ " + SalidaNueva.ProteccionVeces + " veces (" + SalidaNueva.ProteccionMuestras + " muestras)").Append('\n');
            sb.Append("Videos: ").Append(SalidaNueva.VideosPorLaRocola ? "por la rocola (" + RocolaOsVideosMedidos + " medidos)" : "mpv directo (la tarjeta se suelta en cada video)");
            if (largo)
            {
                sb.Append('\n').Append("Aperturas de la tarjeta: ").Append(SalidaNueva.Aperturas).Append(" · caídas: ").Append(SalidaNueva.Caidas).Append(" · xruns: ").Append(SalidaNueva.Xruns)
                  .Append(" · fuentes: ").Append(SalidaNueva.FuentesVivas);
                sb.Append('\n').Append("Frecuencias: cada canción sale de su cadena a la suya y la salida nueva la lleva a 44,1 kHz con el sinc de XP, sin limitador (la frecuencia de salida de Ctrl+F3 no se usa).");
                sb.Append('\n').Append("Pico más alto antes de la protección: ").Append(SalidaNueva.PicoMax > 0 ? SalidaNuevaMide.D(20 * Math.Log10(SalidaNueva.PicoMax)) + " dBFS" : "— (aún no sonó nada)");
                if (SalidaNueva.VideoFlujos > 0) sb.Append('\n').Append("Sonido de los videos: ").Append(SalidaNueva.VideoFlujos).Append(" (el último: ").Append(SalidaNueva.VideoFormato).Append(")");
            }
            if (SalidaNueva.Aviso.Length > 0) sb.Append('\n').Append("AVISO: ").Append(SalidaNueva.Aviso);
            return sb.ToString();
        }

        // LA HOJA «SALIDA NUEVA» (modal, encima de Ctrl+F4): RocolaOs.SalidaNuevaHojaMas.cs (lo abierto, la salud, medir el convertidor y la
        // senal para ajustar el amplificador)
    }
}
