// ROCOLA OS (cadena de audio nueva; CADENA_NUEVA_salida.md): LA SALUD DE LA SALIDA NUEVA, EN PALABRAS. Las hojas de la salida nueva de la antigua ventana de
// Ctrl+F4 (lo abierto, medir el convertidor, ajustar el amplificador) se fueron con ella: ahora estan en Ctrl+F3 -> Bocinas (RocolaOs.UnicaBocinas.cs).
// Aqui queda el texto de la salud (P11 del 28-11-2026: lo que paso del techo, la proteccion, los cortes de una fuente, los xruns, la sonoridad de salida de
// las ultimas canciones y su dispersion), que tambien da la orden «salud» del doble de pruebas (RocolaOs.SalidaNuevaPrueba.cs).
using System;
using System.Globalization;
using System.Text;

namespace Rocola
{
    public partial class Form1
    {
        // LA SALUD, en palabras (la hoja; tambien la orden «salud» del doble de pruebas)
        internal string RocolaOsSalidaNuevaSaludTexto()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("Sobre el techo (").Append(SalidaNuevaMide.D(SalidaNueva.TechoDb).Replace(",0", "")).Append(" dBTP, antes del volumen): ")
              .Append(SalidaNueva.SobreTechoMuestras == 0 ? "ninguna muestra (bien: la meta es cero)" : SalidaNueva.SobreTechoMuestras + " muestras en " + SalidaNueva.SobreTechoVeces + " veces (MAL: la meta es cero)").Append('\n');
            sb.Append("Lo más alto que dieron las fuentes: ").Append(SalidaNueva.PicoMusicaMax > 0 ? SalidaNuevaMide.D(20 * Math.Log10(SalidaNueva.PicoMusicaMax)) + " dBFS" : "— (aún no sonó nada)").Append('\n');
            sb.Append("Protección de 0 dBFS: ").Append(SalidaNueva.ProteccionVeces == 0 ? "no ha actuado" : "ACTUÓ " + SalidaNueva.ProteccionVeces + " veces").Append('\n');
            sb.Append("Cortes de una fuente (no llegó a tiempo): ").Append(SalidaNueva.CortesFuente);
            if (SalidaNueva.CortesFuente > 0) sb.Append(" (").Append(SalidaNueva.Ms(SalidaNueva.CortesCuadros)).Append(" ms en total; el último, ").Append(SalidaNueva.CorteUltimoNombre).Append(", ").Append(SalidaNueva.Ms(SalidaNueva.CorteUltimoCuadros)).Append(" ms)");
            sb.Append(" · xruns: ").Append(SalidaNueva.Xruns).Append(" · caídas: ").Append(SalidaNueva.Caidas).Append('\n');
            string st = SalidaNueva.TarjetaUsb ? SalidaNueva.Stream0(SalidaNueva.TarjetaNumero) : "";
            sb.Append("Linux dice del aparato: ").Append(st.Length > 0 ? st : SalidaNueva.TarjetaUsb ? "(no se pudo leer stream0)" : "(no es USB: no hay stream0)").Append('\n');
            int n; double media;
            double disp = SalidaNueva.Dispersion(out n, out media);
            SalidaNueva.SalidaDeCancion[] ss = SalidaNueva.SalidasRecientes;
            int d = 0, b = 0, e = 0; double bMax = 0;
            foreach (SalidaNueva.SalidaDeCancion s in ss) { if (s.Tipo == 'd') d++; else if (s.Tipo == 'b') { b++; bMax = Math.Max(bMax, s.MasBajaDb); } else if (s.Tipo == 'e') e++; }
            sb.Append("Las últimas canciones (lo que sale de la cadena, sin la noche ni el volumen):\n");
            if (ss.Length == 0) sb.Append("  aún ninguna sonó entera con la cadena nueva.\n");
            else
            {
                sb.Append("  ").Append(n).Append(" medidas que cabían");
                if (n >= 2) sb.Append(": ").Append(SalidaNuevaMide.D(media)).Append(" LU de su objetivo de media, dispersión ").Append(disp.ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ','))
                    .Append(" LU — ").Append(disp <= 0.5 ? "bien (meta 0,5 o menos)" : "MAL (meta 0,5 o menos)");
                sb.Append('\n');
                if (d + b + e > 0) sb.Append("  aparte: ").Append(d).Append(" del disco en racha, ").Append(b).Append(" más bajas por el techo").Append(b > 0 ? " (hasta " + SalidaNuevaMide.D1(bMax) + " dB)" : "").Append(", ").Append(e).Append(" estimadas\n");
                SalidaNueva.SalidaDeCancion u = ss[ss.Length - 1];
                sb.Append("  la última: ").Append(u.Nombre).Append(", ").Append(u.Lufs.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',')).Append(" LUFS\n");
            }
            return sb.ToString();
        }
    }
}
