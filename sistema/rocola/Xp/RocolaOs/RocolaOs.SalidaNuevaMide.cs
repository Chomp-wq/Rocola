// ROCOLA OS (cadena de audio nueva; CADENA_NUEVA.md §4, decision D12 «medir el convertidor primero», y P7 del 28-11-2026 «medir bien el
// convertidor»; CADENA_NUEVA_salida.md, «Medir el convertidor»): MEDIR EL CONVERTIDOR (y la salida verde de la placa). El techo de la cadena
// nueva (techo_dbtp=, -1 dBTP de fabrica) solo vale si el convertidor no recorta por debajo de el (el PROZOR medido por GoldenSound recortaba
// hasta -10 dBFS; el SMSL SU-1 que compro el dueno no deberia). Esto lo mide en la rocola misma, sin aparatos: por la salida suena una senal
// y a la vez se graba la ENTRADA DE LINEA de la placa (la azul), con un cable RCA desde la salida del convertidor. La senal (unos 48 s):
//   - SILENCIO (2 s; no cero exacto: una muestra de 24 bits de tramado, para que un convertidor que se apaga con ceros no mida su silencio
//     apagado): el RUIDO de la entrada (dBFS) y las rayas del ZUMBIDO de 60, 120 y 180 Hz;
//   - un CHASQUIDO (un barrido corto de 30 ms, de 300 Hz a 8 kHz, a -10 dBFS): donde vuelve por la entrada dice el RETRASO DE IDA Y VUELTA
//     (desde que la rocola lo mezcla hasta que vuelve: la tarjeta y el aparato -USB, optico, convertidor y la entrada-), si la senal llega al
//     reves (la polaridad) y alinea todo lo demas;
//   - TONOS DE 1 kHz, 100 Hz Y 6 kHz en escalones de 1 dB de 0 a -14 dBFS y uno a -20 (0,6 s cada uno, 0,15 s entre ellos): de cada uno se
//     ajusta una senoidal (amplitud, fase, continua y la frecuencia exacta: los relojes de la salida y de la entrada no son el mismo) y lo que
//     sobra es la distorsion mas el ruido (THD+N) y, quitandole el ruido y el zumbido medidos en el silencio, la DISTORSION; su nivel en la
//     entrada (si se comprime frente al de -20) y el PICO POSITIVO FRENTE AL NEGATIVO (un recorte de un solo lado); LIMPIO = la distorsion
//     cerca de la mejor (el doble, o 0,05 %) y no mas de 1 %, sin comprimirse (0,5 dB) y sin recortar de un lado (0,5 dB). Por cada tono, el
//     techo es el nivel mas alto desde el que todo lo de abajo sale limpio, menos 1 dB; EL TECHO PROPUESTO ES EL MAS BAJO DE LOS TRES (como
//     mucho -1 dBTP);
//   - un BARRIDO de 15 Hz a 22 kHz (8 s, a -20 dBFS): la RESPUESTA en frecuencia (de ida y vuelta: el convertidor con la entrada) frente a
//     1 kHz, y donde cae 3 dB.
// Si la entrada misma recorta (los escalones de arriba) o no llega senal, lo dice. La medida queda en rocola_medida_salida.txt (la de la salida
// que usa la rocola) o rocola_medida_verde.txt (la verde de la placa): la hoja la ensena y los videos toman de ella el retraso del aparato
// (su audio-delay medido, no calculado: RocolaOs.SalidaNuevaVideo.cs).
// Desde la hoja de la salida nueva de Ctrl+F4 (con la salida nueva: el convertidor por su motor, la musica sigue su curso en silencio; la
// verde, abriendola aparte) o desde la consola de mantenimiento con «rocola-mide-dac» (= rocola-xp --mide-convertidor [--verde], con la rocola
// cerrada: abre la tarjeta el mismo).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static unsafe class SalidaNuevaMide
    {
        // ================================================================== EL PLAN (tiempos de la senal, en s)
        internal const double SilencioDesde = 0.5, SilencioSeg = 2.0;
        internal const double ChasquidoEn = 2.7, ChasquidoSeg = 0.03, ChasquidoDb = -10.0, ChasquidoF1 = 300.0, ChasquidoF2 = 8000.0;
        internal const double TonosDesde = 3.2, TonoSeg = 0.6, PausaSeg = 0.15, RampaSeg = 0.003, TonoMideDesde = 0.15, TonoMideSeg = 0.35;
        internal static readonly double[] Hzs = { 1000.0, 100.0, 6000.0 };
        internal static readonly double[] Niveles = { 0, -1, -2, -3, -4, -5, -6, -7, -8, -9, -10, -11, -12, -13, -14, -20 };
        internal static double BarridoDesde { get { return TonosDesde + Hzs.Length * Niveles.Length * (TonoSeg + PausaSeg) + 0.4; } }
        internal const double BarridoSeg = 8.0, BarridoF1 = 15.0, BarridoF2 = 22000.0, BarridoDb = -20.0, BarridoFundido = 0.02;
        internal static double TotalSeg { get { return BarridoDesde + BarridoSeg + 0.5; } }
        internal const double Tenue = 1e-9;   // lo que sale «en silencio»: con la cuantizacion, un escalon de tramado de 24 bits (no cero exacto)
        internal const double LimpioMin = 0.0005, LimpioMax = 0.01, LinealDb = 0.5, UnLadoDb = 0.5;

        internal static double A(double db) { return Math.Pow(10.0, db / 20.0); }
        // LA SENAL en el instante t (s): la misma para generarla a 44,1 kHz y para buscarla en la grabacion a la tasa de la entrada
        internal static double Valor(double t)
        {
            if (t < 0) return 0;
            if (t >= ChasquidoEn && t < ChasquidoEn + ChasquidoSeg) return Chasquido(t - ChasquidoEn);
            double u = t - TonosDesde;
            if (u >= 0)
            {
                int k = (int)(u / (TonoSeg + PausaSeg));
                if (k < Hzs.Length * Niveles.Length)
                {
                    double dentro = u - k * (TonoSeg + PausaSeg);
                    if (dentro >= TonoSeg) return Tenue;
                    double f = Hzs[k / Niveles.Length], a = A(Niveles[k % Niveles.Length]), r = 1.0;
                    if (dentro < RampaSeg) r = 0.5 - 0.5 * Math.Cos(Math.PI * dentro / RampaSeg);
                    else if (TonoSeg - dentro < RampaSeg) r = 0.5 - 0.5 * Math.Cos(Math.PI * (TonoSeg - dentro) / RampaSeg);
                    double v = a * r * Math.Sin(2 * Math.PI * f * dentro);
                    return v > 1.0 ? 1.0 : v < -1.0 ? -1.0 : v;
                }
            }
            double b = t - BarridoDesde;
            if (b >= 0 && b < BarridoSeg) return Barrido(b);
            return Tenue;
        }
        internal static double Chasquido(double u)
        {
            if (u < 0 || u >= ChasquidoSeg) return 0;
            double w = 0.5 - 0.5 * Math.Cos(2 * Math.PI * u / ChasquidoSeg), k = (ChasquidoF2 - ChasquidoF1) / ChasquidoSeg;
            return A(ChasquidoDb) * w * Math.Sin(2 * Math.PI * (ChasquidoF1 * u + 0.5 * k * u * u));
        }
        private static double BarridoL { get { return Math.Log(BarridoF2 / BarridoF1); } }
        internal static double Barrido(double b)
        {
            double L = BarridoL, fase = 2 * Math.PI * BarridoF1 * BarridoSeg / L * (Math.Exp(b * L / BarridoSeg) - 1.0);
            double r = 1.0;
            if (b < BarridoFundido) r = 0.5 - 0.5 * Math.Cos(Math.PI * b / BarridoFundido);
            else if (BarridoSeg - b < BarridoFundido) r = 0.5 - 0.5 * Math.Cos(Math.PI * (BarridoSeg - b) / BarridoFundido);
            return A(BarridoDb) * r * Math.Sin(fase);
        }
        // cuando pasa el barrido por esa frecuencia (s desde que empieza)
        internal static double BarridoEn(double hz) { return BarridoSeg * Math.Log(hz / BarridoF1) / BarridoL; }

        // ================================================================== EL GENERADOR (lo pide el motor en exclusiva, o el bucle directo)
        internal sealed class Generador : ISalidaNuevaGenerador
        {
            private readonly int tasa; private long pos; private readonly long total;
            internal volatile bool Acabo;
            internal readonly bool PorElMotor;
            internal readonly long PosChasquido;
            internal long Cuadro0 = -1;           // (por el motor) el cuadro de la tarjeta de la primera muestra
            internal long MarcaGenera, MarcaSale; // (Stopwatch) cuando se genero el chasquido (como si sonara al momento) y cuando lo toca la tarjeta
            internal volatile bool Marcado;
            internal Generador(int tasa, bool porElMotor)
            {
                this.tasa = tasa; PorElMotor = porElMotor;
                total = (long)Math.Ceiling(TotalSeg * tasa);
                PosChasquido = (long)Math.Round(ChasquidoEn * tasa);
            }
            internal double Avance { get { return Math.Min(1.0, pos / (double)total); } }
            internal long Pos { get { return pos; } }
            public int Genera(float[] mezcla, int cuadros)
            {
                if (PorElMotor && Cuadro0 < 0) Cuadro0 = SalidaNueva.EscritosTarjetaSinCerrojo;
                long p0 = pos;
                for (int c = 0; c < cuadros; c++, pos++)
                {
                    float v = (float)Valor(pos / (double)tasa);
                    mezcla[c * 2] = v; mezcla[c * 2 + 1] = v;
                }
                if (!Marcado && p0 <= PosChasquido && PosChasquido < p0 + cuadros)
                {
                    MarcaGenera = Stopwatch.GetTimestamp() + (long)((PosChasquido - p0) * (double)Stopwatch.Frequency / tasa);
                    long m;
                    if (PorElMotor && SalidaNueva.TiempoDeCuadro(Cuadro0 + PosChasquido, out m)) MarcaSale = m;
                    Marcado = true;
                }
                if (pos >= total) Acabo = true;
                return cuadros;
            }
        }

        // ================================================================== LO GRABADO (con la hora de cada lectura, para el retraso)
        internal sealed class Captura
        {
            internal readonly List<float> L = new List<float>(1 << 21), R = new List<float>(1 << 21);
            internal readonly List<long> LectCuadro = new List<long>(), LectMarca = new List<long>();
            internal int Tasa;
            internal long Leidos;
            // todo lo que haya (sin esperar); false si la entrada fallo
            internal bool Lee(SalidaNuevaPcm cap, byte[] b)
            {
                long disp = cap.Libres();
                if (disp < 0) return false;
                int cuantos = (int)Math.Min(disp, b.Length / cap.BytesPorCuadro);
                if (cuantos <= 0) return true;
                long hechos;
                fixed (byte* p = b) hechos = cap.Lee(p, cuantos);
                if (hechos < 0) return false;
                Agrega(cap, b, (int)hechos);
                long resto = cap.Libres();
                long marca = Stopwatch.GetTimestamp();
                if (resto >= 0) { LectCuadro.Add(Leidos + resto); LectMarca.Add(marca); }
                return true;
            }
            private void Agrega(SalidaNuevaPcm cap, byte[] b, int cuadros)
            {
                int bpm = cap.BytesPorMuestra, ch = cap.Canales;
                for (int c = 0; c < cuadros; c++)
                    for (int k = 0; k < Math.Min(2, ch); k++)
                    {
                        int o = (c * ch + k) * bpm;
                        float v = cap.Formato == SalidaNuevaPcm.S16_LE ? (short)(b[o] | (b[o + 1] << 8)) / 32768f
                            : cap.Formato == SalidaNuevaPcm.S24_3LE ? (((b[o] | (b[o + 1] << 8) | (b[o + 2] << 16)) << 8) >> 8) / 8388608f
                            : BitConverter.ToInt32(b, o) / 2147483648f;
                        (k == 0 ? L : R).Add(v);
                        if (ch == 1) R.Add(v);
                    }
                Leidos += cuadros;
            }
        }

        // ================================================================== LO QUE SALIO
        internal sealed class Tono
        {
            internal double Hz, Pedido, LlegaDb = double.NaN, ThdN = double.NaN, Dist = double.NaN, AsimDb = double.NaN, PicoEntrada;
            internal bool EntradaRecorta, Limpio, Medido, Comprime, UnLado, Tropiezo;
        }
        internal sealed class Informe
        {
            internal string Que = "convertidor";   // «convertidor» (la salida que usa la rocola) o «verde» (la de la placa)
            internal string Salida = "", Entrada = "", Problema = "", Desde = "";
            internal int TasaEntrada, BuferMs;
            internal DateTime Fecha = DateTime.Now;
            internal readonly List<Tono> Tonos = new List<Tono>();
            internal readonly Dictionary<double, double> TechoPorHz = new Dictionary<double, double>();
            internal double Techo = double.NaN, TechoHz = double.NaN;
            internal bool Alineado, Invertida;
            internal double IdaVueltaMs = double.NaN, TarjetaMs = double.NaN, AparatoMs = double.NaN;
            internal double RuidoDb = double.NaN, GananciaLazoDb = double.NaN;
            internal readonly double[] ZumbidoDb = { double.NaN, double.NaN, double.NaN };
            internal static readonly double[] ZumbidoHz = { 60, 120, 180 };
            internal readonly List<double[]> Respuesta = new List<double[]>();   // {Hz, dB frente a 1 kHz}
            internal double Menos3Bajo = double.NaN, Menos3Alto = double.NaN;
            internal string UnLado = "";
            internal readonly List<string> Renglones = new List<string>();        // (lo leido de un archivo: el texto tal cual)

            internal string Texto()
            {
                if (Renglones.Count > 0 && Tonos.Count == 0) return string.Join("\n", Renglones) + "\n";
                StringBuilder sb = new StringBuilder();
                sb.Append("Salida: ").Append(Salida).Append(" · entrada: ").Append(Entrada).Append(TasaEntrada > 0 ? " (" + TasaEntrada + " Hz)" : "")
                  .Append(Desde.Length > 0 ? " · " + Desde : "").Append('\n');
                sb.Append(TextoRetraso()).Append('\n');
                if (Alineado) sb.Append("Polaridad: ").Append(Invertida ? "INVERTIDA (el convertidor, el amplificador de la entrada o el cable dan la vuelta a la senal)" : "la misma").Append('\n');
                if (!double.IsNaN(RuidoDb)) sb.Append(TextoSilencio()).Append('\n');
                if (!double.IsNaN(GananciaLazoDb)) sb.Append("Lazo: 0 dBFS del convertidor llega a ").Append(D(GananciaLazoDb)).Append(" dBFS a la entrada\n");
                foreach (Tono n in Tonos)
                {
                    sb.Append(NombreHz(n.Hz)).Append(' ').Append(D(n.Pedido)).Append(" dBFS: ");
                    if (!n.Medido) { sb.Append("no se pudo medir\n"); continue; }
                    sb.Append("llega a ").Append(D(n.LlegaDb)).Append(" dBFS, THD+N ").Append(Pct(n.ThdN)).Append(" (").Append(D(20 * Math.Log10(Math.Max(1e-9, n.ThdN)))).Append(" dB)")
                      .Append(", distorsion ").Append(Pct(n.Dist)).Append(", picos +/- ").Append(D(n.AsimDb)).Append(" dB");
                    if (n.Tropiezo) sb.Append(" [un tropiezo en la grabacion: vale la mitad limpia]");
                    if (n.EntradaRecorta) sb.Append(" — la ENTRADA recorta (baja su ganancia)");
                    else sb.Append(n.Limpio ? " — limpio" : " — RECORTA o distorsiona" + (n.Comprime ? " (se comprime)" : "") + (n.UnLado ? " (de un solo lado)" : ""));
                    sb.Append('\n');
                }
                foreach (double hz in Hzs)
                {
                    double t;
                    if (TechoPorHz.TryGetValue(hz, out t)) sb.Append(NombreHz(hz)).Append(": ").Append(double.IsNaN(t) ? "ningun nivel limpio" : "limpio hasta " + Dn(t + 1) + " dBFS -> techo " + Dn(t)).Append('\n');
                }
                if (UnLado.Length > 0) sb.Append("Recorte de un solo lado: ").Append(UnLado).Append('\n');
                if (Respuesta.Count > 0) sb.Append(TextoRespuesta()).Append('\n');
                if (Problema.Length > 0) sb.Append(Problema).Append('\n');
                if (!double.IsNaN(Techo)) sb.Append("Propuesta: techo_dbtp=").Append(Techo.ToString("0", CultureInfo.InvariantCulture)).Append(" (lo pone el de ").Append(NombreHz(TechoHz))
                    .Append(": el nivel mas alto limpio menos 1 dB, el mas bajo de los tres tonos)\n");
                return sb.ToString();
            }
            // lo corto, para la hoja
            internal string Resumen()
            {
                if (Renglones.Count > 0 && Tonos.Count == 0)
                {
                    StringBuilder r = new StringBuilder();
                    foreach (string l in Renglones) if (l.StartsWith("Propuesta", StringComparison.Ordinal) || l.StartsWith("Retraso", StringComparison.Ordinal) || l.StartsWith("Silencio", StringComparison.Ordinal)
                            || l.StartsWith("Respuesta", StringComparison.Ordinal) || l.StartsWith("Recorte", StringComparison.Ordinal) || l.Contains(": limpio hasta") || l.Contains(": ningun nivel")
                            || l.StartsWith("Polaridad: INV", StringComparison.Ordinal)) r.Append(l).Append('\n');
                    return r.ToString();
                }
                StringBuilder sb = new StringBuilder();
                sb.Append(Fecha.ToString("d-M-yyyy HH:mm", CultureInfo.InvariantCulture)).Append(" · ").Append(Salida).Append('\n');
                if (!double.IsNaN(Techo)) sb.Append("Techo propuesto: ").Append(Dn(Techo)).Append(" dBTP (lo pone el de ").Append(NombreHz(TechoHz)).Append(")\n");
                StringBuilder lim = new StringBuilder();
                foreach (double hz in Hzs) { double t; if (TechoPorHz.TryGetValue(hz, out t)) lim.Append(lim.Length > 0 ? " · " : "").Append(NombreHz(hz)).Append(double.IsNaN(t) ? " nada limpio" : " hasta " + Dn(t + 1)); }
                if (lim.Length > 0) sb.Append("Limpio: ").Append(lim).Append(" dBFS\n");
                if (UnLado.Length > 0) sb.Append("Recorta de un solo lado: ").Append(UnLado).Append('\n');
                if (Alineado && Invertida) sb.Append("Polaridad INVERTIDA\n");
                if (!double.IsNaN(RuidoDb)) sb.Append(TextoSilencio()).Append('\n');
                if (Respuesta.Count > 0) sb.Append(TextoRespuesta()).Append('\n');
                sb.Append(TextoRetraso()).Append('\n');
                if (Problema.Length > 0) sb.Append(Problema).Append('\n');
                return sb.ToString();
            }
            internal string TextoRetraso()
            {
                if (double.IsNaN(IdaVueltaMs)) return "Retraso: no se pudo medir" + (Alineado ? "" : " (no se encontro el chasquido)");
                return "Retraso: ida y vuelta " + D1(IdaVueltaMs) + " ms" + (!double.IsNaN(AparatoMs) ? " = la tarjeta " + D1(TarjetaMs) + " ms + el aparato " + D1(AparatoMs) + " ms (USB, optico, convertidor y la entrada)" : "");
            }
            internal string TextoSilencio()
            {
                StringBuilder sb = new StringBuilder("Silencio: ruido ");
                sb.Append(D(RuidoDb)).Append(" dBFS en la entrada (sin el zumbido)");
                if (!double.IsNaN(GananciaLazoDb)) sb.Append(" (").Append(D1(GananciaLazoDb - RuidoDb)).Append(" dB bajo el maximo del convertidor)");
                sb.Append("; zumbido");
                for (int k = 0; k < ZumbidoHz.Length; k++) sb.Append(k == 0 ? " " : " · ").Append(ZumbidoHz[k].ToString("0", CultureInfo.InvariantCulture)).Append(" Hz ").Append(D(ZumbidoDb[k]));
                sb.Append(" dBFS");
                return sb.ToString();
            }
            internal string TextoRespuesta()
            {
                StringBuilder sb = new StringBuilder("Respuesta (frente a 1 kHz):");
                double[] mostrar = { 20, 31.5, 63, 125, 250, 500, 2000, 4000, 8000, 12500, 16000, 20000 };
                foreach (double m in mostrar)
                {
                    double[] mejor = null;
                    foreach (double[] p in Respuesta) if (Math.Abs(Math.Log(p[0] / m)) < 0.06 && (mejor == null || Math.Abs(p[0] - m) < Math.Abs(mejor[0] - m))) mejor = p;
                    if (mejor != null) sb.Append(' ').Append(NombreHz(m)).Append(' ').Append(D(mejor[1])).Append(';');
                }
                sb.Append(" -3 dB: ").Append(double.IsNaN(Menos3Bajo) ? "abajo de 20 Hz" : "en " + NombreHz(Menos3Bajo)).Append(" y ").Append(double.IsNaN(Menos3Alto) ? "arriba de 20 kHz" : "en " + NombreHz(Menos3Alto));
                return sb.ToString();
            }
        }
        internal static string D(double x) { return double.IsNaN(x) ? "?" : x.ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture).Replace('.', ','); }
        internal static string Dn(double x) { return double.IsNaN(x) ? "?" : Math.Round(x).ToString("0", CultureInfo.InvariantCulture); }
        internal static string D1(double x) { return double.IsNaN(x) ? "?" : x.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ','); }
        internal static string Pct(double x) { return double.IsNaN(x) ? "?" : (x * 100).ToString(x * 100 >= 10 ? "0.0" : x * 100 >= 0.1 ? "0.00" : "0.000", CultureInfo.InvariantCulture).Replace('.', ',') + " %"; }
        internal static string NombreHz(double hz)
        {
            if (double.IsNaN(hz)) return "?";
            if (hz >= 1000) { double k = hz / 1000.0; return (Math.Abs(k - Math.Round(k)) < 0.05 ? Math.Round(k).ToString("0", CultureInfo.InvariantCulture) : k.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',')) + " kHz"; }
            return (Math.Abs(hz - Math.Round(hz)) < 0.05 ? Math.Round(hz).ToString("0", CultureInfo.InvariantCulture) : hz.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',')) + " Hz";
        }

        // ================================================================== EN LA ROCOLA (en un hilo de fondo)
        internal static volatile string Estado = "";
        internal static volatile Informe Ultimo, UltimoVerde;
        internal static volatile bool Midiendo;
        internal static volatile string QueMide = "";
        internal static double Avance;
        private static string AsoundRaiz() { string v = null; try { v = Environment.GetEnvironmentVariable("ROCOLA_ASOUND"); } catch { } return string.IsNullOrEmpty(v) ? "/proc/asound" : v; }
        // la entrada de linea de la placa: la primera tarjeta que no es HDMI ni USB con una entrada (pcm0c); con su id
        internal static string EntradaAutomatica(out int tarjeta)
        {
            tarjeta = -1;
            string e = null; try { e = Environment.GetEnvironmentVariable("ROCOLA_SALIDA_NUEVA_ENTRADA"); } catch { }
            if (!string.IsNullOrEmpty(e)) return e;
            foreach (RocolaOsSalida s in RocolaOs.SalidasDeSonido())
            {
                if (s.Hdmi || s.Usb || tarjeta == s.Tarjeta) continue;
                string c = Path.Combine(AsoundRaiz(), "card" + s.Tarjeta.ToString(CultureInfo.InvariantCulture));
                for (int d = 0; d < 8; d++)
                    if (Directory.Exists(Path.Combine(c, "pcm" + d + "c")))
                    {
                        tarjeta = s.Tarjeta;
                        string id = SalidaNueva.IdDe(s.Tarjeta);
                        return id.Length > 0 ? "hw:CARD=" + id + ",DEV=" + d : "hw:" + s.Tarjeta + "," + d;
                    }
            }
            return null;
        }
        // LA SALIDA VERDE de la placa: la primera salida que no es HDMI de la tarjeta de la entrada de linea (la placa); null si no hay
        internal static string SalidaVerde()
        {
            string v = null; try { v = Environment.GetEnvironmentVariable("ROCOLA_SALIDA_NUEVA_VERDE"); } catch { }
            if (!string.IsNullOrEmpty(v)) return v;
            int t; string e = null; try { e = Environment.GetEnvironmentVariable("ROCOLA_SALIDA_NUEVA_ENTRADA"); } catch { }
            if (!string.IsNullOrEmpty(e)) return null;   // (pruebas con otra entrada: la verde se nombra aparte)
            EntradaAutomatica(out t);
            if (t < 0) return null;
            foreach (RocolaOsSalida s in RocolaOs.SalidasDeSonido())
                if (s.Tarjeta == t && !s.Hdmi && !s.Usb)
                {
                    string id = SalidaNueva.IdDe(s.Tarjeta);
                    return id.Length > 0 ? "hw:CARD=" + id + ",DEV=" + s.Dispositivo.ToString(CultureInfo.InvariantCulture) : "hw:" + s.Tarjeta + "," + s.Dispositivo;
                }
            return null;
        }
        // LA ENTRADA LISTA PARA MEDIR (amixer, best-effort): la de linea como fuente de grabacion, la ganancia en 0 dB y sin refuerzo
        internal static string PreparaEntrada(int tarjeta)
        {
            if (tarjeta < 0) return "";
            string t = tarjeta.ToString(CultureInfo.InvariantCulture);
            StringBuilder sb = new StringBuilder();
            foreach (string o in new[] { "-q sset 'Input Source' Line", "-q sset 'Input Source',0 Line", "-q sset 'Capture Source' Line", "-q sset Capture 0dB cap", "-q sset 'Line Boost' 0", "-q sset 'Line Boost Volume' 0", "-q sset 'Mic Boost' 0" })
                if (SalidaNueva.Amixer("-c " + t + " " + o) != null) sb.Append(o.Substring(8)).Append("; ");
            return sb.ToString();
        }
        // EMPIEZA: «convertidor» (la salida de la rocola, por el motor) o «verde» (la verde de la placa, abierta aparte; si la salida nueva ya es
        // la verde, por el motor). false si no se puede ahora.
        internal static bool EmpiezaEnLaRocola(string que = "convertidor")
        {
            if (Midiendo || !SalidaNueva.Va) return false;
            bool verde = que == "verde";
            string pcmVerde = verde ? SalidaVerde() : null;
            if (verde && pcmVerde == null) { Estado = "La placa no tiene salida verde (o no se encontro)."; return false; }
            bool porElMotor = !verde || pcmVerde == SalidaNueva.PcmNombre;
            if (porElMotor && (!SalidaNueva.Abierta || SalidaNueva.Exclusiva != null)) return false;
            Midiendo = true; QueMide = verde ? "verde" : "convertidor"; Estado = "Preparando la entrada..."; Avance = 0;
            RocolaOs.Hilo("salida-nueva-mide", ThreadPriority.AboveNormal, delegate
            {
                try
                {
                    Informe inf = porElMotor ? MidePorElMotor() : MideDirecto(pcmVerde, null, null);
                    inf.Que = verde ? "verde" : "convertidor";
                    if (verde) UltimoVerde = inf; else Ultimo = inf;
                    if (inf.Tonos.Count > 0) Guarda(inf);
                    RocolaOs.Apunta(SalidaNueva.NombreFuncion, "medida " + (verde ? "de la salida verde" : "del convertidor") + ": " + inf.Texto().Replace('\n', ' '));
                }
                catch (Exception ex) { Estado = "Fallo la medida: " + ex.Message; RocolaOs.Falla(SalidaNueva.NombreFuncion, "medir el convertidor", ex); }
                finally { if (SalidaNueva.Exclusiva is Generador) SalidaNueva.Exclusiva = null; Midiendo = false; }
            });
            return true;
        }
        // POR EL MOTOR: la senal en exclusiva (sin el volumen del dueno ni la proteccion; la musica sigue su curso en silencio) y la entrada aqui
        private static Informe MidePorElMotor()
        {
            Informe inf = new Informe { Desde = "desde la rocola", BuferMs = SalidaNueva.RetrasoTarjetaMs };
            int tarjeta;
            string entrada = EntradaAutomatica(out tarjeta);
            inf.Salida = SalidaNueva.PcmNombre + " (" + SalidaNueva.TextoFormato() + ")";
            if (entrada == null) { inf.Problema = "No hay entrada de linea en la placa (ninguna tarjeta con grabacion que no sea HDMI ni USB)."; Estado = inf.Problema; return inf; }
            inf.Entrada = entrada;
            string puestos = PreparaEntrada(tarjeta);
            if (puestos.Length > 0) RocolaOs.Apunta(SalidaNueva.NombreFuncion, "medida: la entrada " + entrada + ": " + puestos);
            int err; string paso;
            SalidaNuevaPcm cap = AbreEntrada(entrada, out err, out paso);
            if (cap == null) { inf.Problema = "No se pudo abrir la entrada " + entrada + ": " + SalidaNuevaPcm.Texto(err) + " en " + paso; Estado = inf.Problema; return inf; }
            inf.TasaEntrada = cap.Tasa;
            Captura c = new Captura { Tasa = cap.Tasa };
            Generador g = new Generador(SalidaNueva.Tasa, true);
            using (cap)
            {
                cap.Arranca();
                long hasta = -1;
                byte[] b = new byte[cap.BytesPorCuadro * 4096];
                long empezo = Environment.TickCount64;
                bool tono = false;
                while (true)
                {
                    long ahora = Environment.TickCount64;
                    if (!tono && ahora - empezo >= 300)
                    {
                        if (SalidaNueva.Exclusiva != null) { inf.Problema = "Hay otra prueba de sonido sonando."; break; }
                        SalidaNueva.ExclusivaConVolumen = false; SalidaNueva.Exclusiva = g; tono = true; Estado = "Sonando la senal (no toques nada)...";
                    }
                    if (tono && !g.Acabo && !object.ReferenceEquals(SalidaNueva.Exclusiva, g)) { inf.Problema = "Se corto: empezo a sonar una cancion o un video (la musica manda). Vuelve a medir con la rocola callada."; break; }
                    if (tono && g.Acabo && hasta < 0) hasta = ahora + 800 + SalidaNueva.RetrasoTarjetaMs;
                    if (hasta >= 0 && ahora >= hasta) break;
                    if (ahora - empezo > (long)(TotalSeg * 1000) + 15000) { inf.Problema = "La salida nueva no dio la senal a tiempo (¿se cayo la tarjeta?)."; break; }
                    Avance = g.Avance;
                    if (cap.Espera(50) < 0 || !c.Lee(cap, b)) { inf.Problema = "La entrada dejo de grabar."; break; }
                }
                if (cap.Xruns > 0 && inf.Problema.Length == 0) inf.Problema = "La entrada perdio " + cap.Xruns + " veces lo grabado (xrun): lo medido puede salir corrido; vuelve a medir.";
            }
            SalidaNueva.SueltaPrueba(g);
            Estado = "Analizando...";
            Analiza(inf, c, g);
            Estado = inf.Tonos.Count == 0 && inf.Problema.Length > 0 ? inf.Problema : "Listo.";
            return inf;
        }
        // DIRECTO: abre la salida y la entrada aqui (la consola, o la verde de la placa con la rocola abierta), las dos sin espera, en este hilo
        internal static Informe MideDirecto(string salida, string entrada, Action<string> dice)
        {
            int tarjetaEntrada = -1;
            Informe inf = new Informe { Desde = dice != null ? "desde la consola" : "desde la rocola, aparte" };
            if (entrada == null) entrada = EntradaAutomatica(out tarjetaEntrada);
            if (entrada == null) { inf.Problema = "No hay entrada de linea en la placa."; Estado = inf.Problema; return inf; }
            if (tarjetaEntrada >= 0) PreparaEntrada(tarjetaEntrada);
            inf.Entrada = entrada;
            int err; string paso;
            SalidaNuevaPcm sal = SalidaNuevaPcm.Abre(salida, false, new[] { SalidaNuevaPcm.S32_LE, SalidaNuevaPcm.S24_3LE, SalidaNuevaPcm.S16_LE }, SalidaNueva.Tasa, 2, SalidaNueva.Tasa / 50, SalidaNueva.Tasa / 5, false, out err, out paso);
            if (sal == null) { inf.Problema = "No abrio la salida " + salida + ": " + SalidaNuevaPcm.Texto(err) + " en " + paso; Estado = inf.Problema; return inf; }
            SalidaNuevaPcm cap = AbreEntrada(entrada, out err, out paso);
            if (cap == null) { sal.Dispose(); inf.Problema = "No abrio la entrada " + entrada + ": " + SalidaNuevaPcm.Texto(err) + " en " + paso; Estado = inf.Problema; return inf; }
            inf.Salida = salida + " (" + SalidaNuevaPcm.NombreFormato(sal.Formato) + ")"; inf.TasaEntrada = cap.Tasa; inf.BuferMs = sal.Bufer * 1000 / SalidaNueva.Tasa;
            Captura c = new Captura { Tasa = cap.Tasa };
            Generador g = new Generador(SalidaNueva.Tasa, false);
            float[] mezcla = new float[sal.Periodo * 2];
            byte[] bs = new byte[sal.Periodo * 2 * sal.BytesPorMuestra];
            byte[] bc = new byte[cap.BytesPorCuadro * 4096];
            uint azar = 0x2545F491u;
            long escritos = 0;
            Estado = "Sonando la senal (no toques nada)...";
            using (sal) using (cap)
            {
                cap.Arranca();
                long empezo = Environment.TickCount64, hasta = -1;
                while (true)
                {
                    long ahora = Environment.TickCount64;
                    if (g.Acabo && hasta < 0) hasta = ahora + 800 + sal.Bufer * 1000L / SalidaNueva.Tasa;
                    if (hasta >= 0 && ahora >= hasta) break;
                    if (ahora - empezo > (long)(TotalSeg * 1000) + 15000) { inf.Problema = "La salida no tomo la senal a tiempo."; break; }
                    long libres = sal.Libres();
                    if (libres < 0) { inf.Problema = "La salida fallo: " + SalidaNuevaPcm.Texto((int)libres); break; }
                    while (libres >= sal.Periodo)
                    {
                        Array.Clear(mezcla, 0, mezcla.Length);
                        long p0 = g.Pos;
                        bool chasquidoAqui = !g.Marcado && p0 <= g.PosChasquido && g.PosChasquido < p0 + sal.Periodo;
                        if (!g.Acabo) g.Genera(mezcla, sal.Periodo); else for (int i = 0; i < mezcla.Length; i++) mezcla[i] = (float)Tenue;
                        CuantizaConsola(mezcla, bs, sal.Formato, sal.Periodo, ref azar);
                        int hechos = 0;
                        while (hechos < sal.Periodo)
                        {
                            long w; fixed (byte* p = bs) w = sal.Escribe(p + hechos * 2 * sal.BytesPorMuestra, sal.Periodo - hechos);
                            if (w < 0) { inf.Problema = "La salida fallo: " + SalidaNuevaPcm.Texto((int)w); break; }
                            if (w == 0) { sal.Espera(20); continue; }
                            hechos += (int)w;
                        }
                        if (inf.Problema.Length > 0) break;
                        escritos += sal.Periodo;
                        if (chasquidoAqui)
                        {
                            // cuando toca el chasquido la tarjeta: lo que tenia por delante al escribirlo
                            long d = sal.Retraso();
                            if (d >= 0) g.MarcaSale = Stopwatch.GetTimestamp() + (long)((g.PosChasquido - (escritos - d)) * (double)Stopwatch.Frequency / SalidaNueva.Tasa);
                        }
                        libres = sal.Libres();
                    }
                    if (inf.Problema.Length > 0) break;
                    if (!c.Lee(cap, bc)) { inf.Problema = "La entrada fallo."; break; }
                    Avance = g.Avance;
                    Thread.Sleep(5);
                }
                if (cap.Xruns > 0 && inf.Problema.Length == 0) inf.Problema = "La entrada perdio " + cap.Xruns + " veces lo grabado (xrun): lo medido puede salir corrido; vuelve a medir.";
            }
            Estado = "Analizando...";
            Analiza(inf, c, g);
            Estado = inf.Tonos.Count == 0 && inf.Problema.Length > 0 ? inf.Problema : "Listo.";
            return inf;
        }
        private static readonly int[] FormatosEntrada = { SalidaNuevaPcm.S32_LE, SalidaNuevaPcm.S16_LE, SalidaNuevaPcm.S24_3LE };
        internal static SalidaNuevaPcm AbreEntrada(string nombre, out int err, out string paso)
        {
            SalidaNuevaPcm c = null; err = 0; paso = "";
            foreach (int hz in new[] { 44100, 48000 })
            {
                c = SalidaNuevaPcm.Abre(nombre, true, FormatosEntrada, hz, 2, hz / 50, hz / 2, false, out err, out paso);
                if (c != null) return c;
            }
            return null;
        }

        // ================================================================== EL ANALISIS
        internal static void Analiza(Informe inf, Captura c, Generador g)
        {
            inf.Tonos.Clear(); inf.TechoPorHz.Clear(); inf.Respuesta.Clear();
            int fs = c.Tasa;
            float[] izq = c.L.ToArray(), der = c.R.ToArray();
            if (izq.Length < fs) { inf.Problema = "Se grabo muy poco (" + izq.Length + " cuadros)."; return; }
            // el canal que llega mas fuerte (con el cable en uno solo, ese)
            float[] x = Energia(der) > Energia(izq) * 1.2 ? der : izq;
            bool preciso; double rho; bool invertida;
            double jc = BuscaChasquido(x, fs, out preciso, out rho, out invertida, out double maxDb);
            if (double.IsNaN(jc))
            {
                inf.Problema = maxDb < -60 ? "No llega senal a la entrada de linea (" + D(maxDb) + " dBFS): revisa el cable RCA de la salida del convertidor a la entrada AZUL de la placa y que la entrada este en «Line»."
                    : "No se encontro la senal en lo grabado.";
                return;
            }
            inf.Alineado = preciso; inf.Invertida = preciso && invertida;
            Func<double, double> J = t => jc + (t - ChasquidoEn) * fs;   // del tiempo de la senal a la muestra de lo grabado

            // ---- EL RETRASO: donde volvio el chasquido (con la hora de las lecturas) frente a cuando se genero y cuando lo toco la tarjeta
            if (preciso && g != null && g.Marcado && c.LectCuadro.Count > 0)
            {
                double F = Stopwatch.Frequency, mejor = double.MaxValue;
                for (int k = 0; k < c.LectCuadro.Count; k++)
                {
                    if (Math.Abs(c.LectCuadro[k] - jc) > 3.0 * fs) continue;
                    double off = c.LectMarca[k] / F - c.LectCuadro[k] / (double)fs;
                    if (off < mejor) mejor = off;
                }
                if (mejor < double.MaxValue)
                {
                    double tc = jc / fs + mejor, tg = g.MarcaGenera / F;
                    inf.IdaVueltaMs = (tc - tg) * 1000.0;
                    if (g.MarcaSale != 0) { double ts = g.MarcaSale / F; inf.TarjetaMs = (ts - tg) * 1000.0; inf.AparatoMs = (tc - ts) * 1000.0; }
                }
            }

            // ---- EL SILENCIO: el ruido y el zumbido (lo que sobra en los tonos, menos esto, es la distorsion)
            double ruidoVar = double.NaN;
            {
                int a = (int)Math.Round(J(SilencioDesde + 0.3)), n = (int)Math.Round((SilencioSeg - 0.45) * fs);
                if (a >= 0 && a + n <= x.Length && n > fs / 2)
                {
                    double m = 0; for (int i = a; i < a + n; i++) m += x[i]; m /= n;
                    double v = 0; for (int i = a; i < a + n; i++) { double y = x[i] - m; v += y * y; }
                    ruidoVar = v / n;   // (con el zumbido: lo que sobra en los tonos tambien lo lleva)
                    double rayas = 0;
                    for (int k = 0; k < Informe.ZumbidoHz.Length; k++)
                    {
                        double amp = Raya(x, a, n, fs, Informe.ZumbidoHz[k], m);
                        inf.ZumbidoDb[k] = 20 * Math.Log10(Math.Max(1e-12, amp));
                        rayas += amp * amp / 2;
                    }
                    // el ruido sin las rayas del zumbido (las rayas van aparte)
                    inf.RuidoDb = 10 * Math.Log10(Math.Max(1e-24, 2 * Math.Max(ruidoVar - rayas, ruidoVar * 0.01)));
                }
            }

            // ---- LOS TONOS
            int NL = Niveles.Length;
            for (int fi = 0; fi < Hzs.Length; fi++)
                for (int li = 0; li < NL; li++)
                {
                    int k = fi * NL + li;
                    Tono t = new Tono { Hz = Hzs[fi], Pedido = Niveles[li] };
                    inf.Tonos.Add(t);
                    double ts = TonosDesde + k * (TonoSeg + PausaSeg);
                    int a = (int)Math.Round(J(ts + TonoMideDesde)), n = (int)Math.Round(TonoMideSeg * fs);
                    if (a < 0 || a + n > x.Length) continue;
                    double mx = double.MinValue, mn = double.MaxValue, pico = 0;
                    for (int i = a; i < a + n; i++) { double y = x[i]; if (y > mx) mx = y; if (y < mn) mn = y; double ay = Math.Abs(y); if (ay > pico) pico = ay; }
                    t.PicoEntrada = pico;
                    t.EntradaRecorta = pico >= 0.985;
                    double amp, sobra, dc;
                    AjustaSeno(x, a, n, fs, t.Hz, out amp, out sobra, out dc);
                    double fund = amp / Math.Sqrt(2.0);
                    t.LlegaDb = 20 * Math.Log10(Math.Max(1e-9, amp));
                    t.ThdN = fund > 0 ? Math.Sqrt(Math.Max(0, sobra) / n) / fund : double.NaN;
                    t.Dist = fund > 0 ? Math.Sqrt(Math.Max(0, sobra / n - (double.IsNaN(ruidoVar) ? 0 : ruidoVar))) / fund : double.NaN;
                    // un tropiezo corto de la grabacion o de la salida (unos ms) no es recorte: el recorte esta en todo el tono. Si una de las dos
                    // mitades sale mucho mas limpia, la distorsion es la de esa mitad (y se dice)
                    if (fund > 0 && t.Dist > LimpioMin)
                    {
                        int h = n / 2; double mejorMitad = double.MaxValue;
                        for (int m = 0; m < 2; m++)
                        {
                            double a2, s2, d2; AjustaSeno(x, a + m * h, h, fs, t.Hz, out a2, out s2, out d2);
                            double f2 = a2 / Math.Sqrt(2.0);
                            if (f2 > 0) mejorMitad = Math.Min(mejorMitad, Math.Sqrt(Math.Max(0, s2 / h - (double.IsNaN(ruidoVar) ? 0 : ruidoVar))) / f2);
                        }
                        if (mejorMitad < t.Dist * 0.25) { t.Dist = mejorMitad; t.Tropiezo = true; }
                    }
                    double pp = mx - dc, pn = dc - mn;
                    t.AsimDb = pp > 0 && pn > 0 ? 20 * Math.Log10(pp / pn) : double.NaN;
                    t.Medido = true;
                }
            // limpio, por tono: frente al mejor y al de -20 (o el mas bajo medido) del mismo tono
            foreach (double hz in Hzs)
            {
                List<Tono> ts = inf.Tonos.FindAll(q => q.Hz == hz && q.Medido && !q.EntradaRecorta);
                if (ts.Count == 0) { inf.TechoPorHz[hz] = double.NaN; continue; }
                double mejor = double.MaxValue; foreach (Tono q in ts) if (q.Dist < mejor) mejor = q.Dist;
                Tono bajo = ts[ts.Count - 1];
                foreach (Tono q in ts)
                {
                    q.Comprime = Math.Abs((q.LlegaDb - bajo.LlegaDb) - (q.Pedido - bajo.Pedido)) > LinealDb;
                    q.UnLado = !double.IsNaN(q.AsimDb) && !double.IsNaN(bajo.AsimDb) && Math.Abs(q.AsimDb - bajo.AsimDb) > UnLadoDb;
                    q.Limpio = q.Dist <= Math.Max(2 * mejor, LimpioMin) && q.Dist <= LimpioMax && !q.Comprime && !q.UnLado;
                }
                // el nivel mas alto desde el que todo lo de abajo esta limpio
                double techo = double.NaN;
                for (int i = 0; i < ts.Count; i++)
                {
                    bool todo = true;
                    for (int j = i; j < ts.Count; j++) if (!ts[j].Limpio) { todo = false; break; }
                    if (todo) { techo = Math.Min(-1.0, Math.Round(ts[i].Pedido - 1.0)); break; }
                }
                inf.TechoPorHz[hz] = techo;
            }
            foreach (double hz in Hzs)
            {
                double t = inf.TechoPorHz[hz];
                if (double.IsNaN(t)) continue;
                if (double.IsNaN(inf.Techo) || t < inf.Techo) { inf.Techo = t; inf.TechoHz = hz; }
            }
            bool algunoSinTecho = false; foreach (double hz in Hzs) if (double.IsNaN(inf.TechoPorHz[hz])) algunoSinTecho = true;
            if (algunoSinTecho) { inf.Techo = double.NaN; inf.TechoHz = double.NaN; }
            // de un solo lado: desde que nivel (por tono) y de que lado
            StringBuilder ul = new StringBuilder();
            foreach (double hz in Hzs)
            {
                Tono desde = null; Tono bajo = null;
                foreach (Tono q in inf.Tonos) if (q.Hz == hz && q.Medido && !q.EntradaRecorta) bajo = q;
                foreach (Tono q in inf.Tonos) if (q.Hz == hz && q.UnLado) desde = q;   // (el ultimo de arriba abajo: el nivel mas bajo con el)
                if (desde == null || bajo == null) continue;
                bool negativo = desde.AsimDb > bajo.AsimDb;   // (el positivo llega mas alto que el negativo: el que se corta es el negativo)
                ul.Append(ul.Length > 0 ? "; " : "").Append(negativo ? "el negativo" : "el positivo").Append(" desde ").Append(D(desde.Pedido)).Append(" dBFS (").Append(NombreHz(hz)).Append(')');
            }
            inf.UnLado = ul.ToString();
            // la ganancia del lazo: lo que llega del de -20 de 1 kHz, mas 20
            Tono ref1k = inf.Tonos.Find(q => q.Hz == 1000.0 && q.Pedido == -20 && q.Medido);
            if (ref1k != null) inf.GananciaLazoDb = ref1k.LlegaDb + 20.0;

            // ---- EL BARRIDO: la respuesta por tercios de octava, frente a 1 kHz
            List<double[]> resp = new List<double[]>();
            double en1k = double.NaN;
            for (int b = -17; b <= 13; b++)
            {
                double hz = 1000.0 * Math.Pow(2.0, b / 3.0);
                double tc = BarridoEn(hz), w = Math.Max(0.01, 3.0 / hz);
                if (tc - w < BarridoFundido * 2 || tc + w > BarridoSeg - BarridoFundido * 2) continue;
                int a = (int)Math.Round(J(BarridoDesde + tc - w)), n = (int)Math.Round(2 * w * fs);
                if (a < 0 || a + n > x.Length || n < 8) continue;
                double m = 0; for (int i = a; i < a + n; i++) m += x[i]; m /= n;
                double e = 0; for (int i = a; i < a + n; i++) { double y = x[i] - m; e += y * y; }
                double db = 10 * Math.Log10(Math.Max(1e-24, 2 * e / n));
                resp.Add(new double[] { hz, db });
                if (b == 0) en1k = db;
            }
            if (!double.IsNaN(en1k) && resp.Count > 0)
            {
                foreach (double[] p in resp) { p[1] -= en1k; inf.Respuesta.Add(p); }
                int i1 = inf.Respuesta.FindIndex(p => Math.Abs(p[0] - 1000.0) < 1.0);
                for (int i = i1; i > 0; i--)
                    if (inf.Respuesta[i - 1][1] < -3.0) { inf.Menos3Bajo = Cruza(inf.Respuesta[i], inf.Respuesta[i - 1]); break; }
                for (int i = i1; i + 1 < inf.Respuesta.Count; i++)
                    if (inf.Respuesta[i + 1][1] < -3.0) { inf.Menos3Alto = Cruza(inf.Respuesta[i], inf.Respuesta[i + 1]); break; }
            }

            bool algunaRecorta = false; foreach (Tono q in inf.Tonos) if (q.EntradaRecorta) algunaRecorta = true;
            List<string> problemas = new List<string>();
            if (inf.Problema.Length > 0) problemas.Add(inf.Problema);
            if (algunaRecorta)
            {
                // (con un convertidor de 2 Vrms, como el SU-1, la entrada de la placa puede no aguantar los escalones de arriba: lo de ahi no se sabe)
                double arriba = double.NaN; foreach (Tono q in inf.Tonos) if (q.Medido && !q.EntradaRecorta && (double.IsNaN(arriba) || q.Pedido > arriba)) arriba = q.Pedido;
                problemas.Add("La entrada de la placa recorta en los tonos mas fuertes: lo de esos niveles no vale y el techo sale de lo de abajo"
                    + (double.IsNaN(arriba) ? "" : " (se pudo medir hasta " + D(arriba) + " dBFS; mas arriba no se sabe si el convertidor esta limpio)")
                    + ". Baja la ganancia de la entrada (amixer: Capture) o pon un atenuador en el cable, y vuelve a medir.");
            }
            if (!preciso) problemas.Add("No se encontro el chasquido con precision: los tonos se alinearon por donde empieza el sonido y el retraso no se midio.");
            if (algunoSinTecho) problemas.Add("Algun tono no salio limpio en ningun nivel (ni a -20 dBFS): revisa la conexion, la tierra (el cargador del convertidor) y la ganancia de la entrada.");
            inf.Problema = string.Join(" ", problemas);
        }
        // donde cruza -3 dB entre dos puntos (en logaritmo de la frecuencia)
        private static double Cruza(double[] a, double[] b)
        {
            double f = (a[1] - (-3.0)) / (a[1] - b[1]);
            return Math.Exp(Math.Log(a[0]) + f * (Math.Log(b[0]) - Math.Log(a[0])));
        }
        private static double Energia(float[] x) { double s = 0; for (int i = 0; i < x.Length; i += 7) s += x[i] * (double)x[i]; return s; }

        // DONDE EMPIEZA EL CHASQUIDO en lo grabado (la muestra, con fraccion): cada subida del sonido (5 ms sobre la decima del maximo, despues de
        // 50 ms por debajo) se correlaciona con el chasquido (a la tasa de la entrada) +-20 ms; la primera con una correlacion normalizada de 0,6 o
        // mas es el (preciso; invertida si la correlacion es negativa). Si ninguna, la primera subida (no preciso). NaN si no hay sonido.
        internal static double BuscaChasquido(float[] x, int fs, out bool preciso, out double rho, out bool invertida, out double maxDb)
        {
            preciso = false; rho = 0; invertida = false;
            int v = Math.Max(1, fs / 200), nv = x.Length / v;
            double[] rms = new double[nv]; double max = 0;
            for (int i = 0; i < nv; i++)
            {
                double s = 0; for (int j = 0; j < v; j++) { double y = x[i * v + j]; s += y * y; }
                rms[i] = Math.Sqrt(s / v); if (rms[i] > max) max = rms[i];
            }
            maxDb = 20 * Math.Log10(Math.Max(1e-12, max * Math.Sqrt(2)));
            if (max < 0.0007) return double.NaN;
            double umbral = max * 0.1;
            List<int> subidas = new List<int>();
            int callados = 10;
            for (int i = 0; i < nv && subidas.Count < 30; i++)
            {
                if (rms[i] > umbral) { if (callados >= 10) subidas.Add(i); callados = 0; }
                else callados++;
            }
            if (subidas.Count == 0) return double.NaN;
            int lc = (int)Math.Round(ChasquidoSeg * fs);
            double[] rf = new double[lc]; double er = 0;
            for (int k = 0; k < lc; k++) { rf[k] = Chasquido(k / (double)fs); er += rf[k] * rf[k]; }
            int busca = (int)(0.02 * fs);
            foreach (int s0 in subidas)
            {
                int centro = s0 * v, desde = Math.Max(0, centro - busca - lc / 2), hasta = Math.Min(x.Length - lc - 1, centro + busca);
                if (hasta <= desde) continue;
                double[] cc = new double[hasta - desde + 1];
                double mejorR = 0; int mejorJ = -1;
                for (int j = desde; j <= hasta; j++)
                {
                    double s = 0, ex = 0;
                    for (int k = 0; k < lc; k++) { double y = x[j + k]; s += y * rf[k]; ex += y * y; }
                    cc[j - desde] = s;
                    double r = ex > 0 ? Math.Abs(s) / Math.Sqrt(er * ex) : 0;
                    if (r > mejorR) { mejorR = r; mejorJ = j; }
                }
                if (mejorJ >= 0 && mejorR >= 0.6)
                {
                    int q = mejorJ - desde;
                    double pos = mejorJ;
                    if (q > 0 && q < cc.Length - 1)
                    {
                        double a0 = Math.Abs(cc[q - 1]), a1 = Math.Abs(cc[q]), a2 = Math.Abs(cc[q + 1]), den = a0 - 2 * a1 + a2;
                        if (den < 0) pos += 0.5 * (a0 - a2) / den;
                    }
                    preciso = true; rho = mejorR; invertida = cc[q] < 0;
                    return pos;
                }
            }
            // sin el chasquido: la primera subida (el chasquido llega a la decima del maximo unos 7 ms despues de empezar)
            return subidas[0] * v - 0.007 * fs;
        }

        // LA RAYA de una frecuencia (+-0,5 Hz) en un trozo: su amplitud, con ventana de Hann (sin la media)
        internal static double Raya(float[] x, int a, int n, int fs, double hz, double media)
        {
            double mejor = 0, sw = 0;
            double[] xv = new double[n];
            for (int i = 0; i < n; i++) { double h = 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / (n - 1)); sw += h; xv[i] = (x[a + i] - media) * h; }
            for (double f = hz - 0.5; f <= hz + 0.5001; f += 0.05)
            {
                double w = 2 * Math.PI * f / fs, re = 0, im = 0, c = 1, s = 0, cw = Math.Cos(w), snw = Math.Sin(w);
                for (int i = 0; i < n; i++)
                {
                    double y = xv[i];
                    re += y * c; im -= y * s;
                    double c2 = c * cw - s * snw; s = s * cw + c * snw; c = c2;
                    if ((i & 1023) == 1023) { double m = 1.0 / Math.Sqrt(c * c + s * s); c *= m; s *= m; }
                }
                double amp = 2 * Math.Sqrt(re * re + im * im) / sw;
                if (amp > mejor) mejor = amp;
            }
            return mejor;
        }

        // la senoidal de la frecuencia mas cercana a la pedida (los relojes: +-(0,1 Hz + 400 ppm)) que mejor ajusta, con su continua: su amplitud,
        // lo que sobra (la suma de los cuadrados) y la continua
        internal static void AjustaSeno(float[] x, int a, int n, int fs, double hz, out double amp, out double sobra, out double dc)
        {
            double rango = 0.1 + hz * 4e-4, paso = rango / 8.0;
            double mejorF = hz, mejorR = double.MaxValue;
            for (double f = hz - rango; f <= hz + rango + 1e-9; f += paso) { double r = Residuo(x, a, n, fs, f, out double _, out double _d); if (r < mejorR) { mejorR = r; mejorF = f; } }
            // afinado: parabola en los tres de alrededor, dos veces mas fino
            for (int vuelta = 0; vuelta < 3; vuelta++)
            {
                double h = vuelta == 0 ? paso / 2 : vuelta == 1 ? paso / 10 : paso / 50;
                double r0 = Residuo(x, a, n, fs, mejorF - h, out double _a, out double _e), r1 = Residuo(x, a, n, fs, mejorF, out double _b, out double _f), r2 = Residuo(x, a, n, fs, mejorF + h, out double _c, out double _g);
                double den = r0 - 2 * r1 + r2;
                if (den > 0) { double d = h * 0.5 * (r0 - r2) / den; if (Math.Abs(d) <= h) mejorF += d; }
            }
            sobra = Residuo(x, a, n, fs, mejorF, out amp, out dc);
        }
        // minimos cuadrados con cos, sen y 1 a la frecuencia f: la suma de los cuadrados que sobran, la amplitud y la continua
        private static double Residuo(float[] x, int a, int n, int fs, double f, out double amp, out double dc)
        {
            double w = 2 * Math.PI * f / fs, cw = Math.Cos(w), sw = Math.Sin(w);
            double c = 1, s = 0;
            double cc = 0, ss = 0, cs = 0, c1 = 0, s1 = 0, xc = 0, xs = 0, x1 = 0, xx = 0;
            for (int i = 0; i < n; i++)
            {
                double y = x[a + i];
                cc += c * c; ss += s * s; cs += c * s; c1 += c; s1 += s; xc += y * c; xs += y * s; x1 += y; xx += y * y;
                double c2 = c * cw - s * sw; s = s * cw + c * sw; c = c2;
                if ((i & 1023) == 1023) { double m = 1.0 / Math.Sqrt(c * c + s * s); c *= m; s *= m; }
            }
            double[,] M = { { cc, cs, c1 }, { cs, ss, s1 }, { c1, s1, n } };
            double[] v = { xc, xs, x1 };
            double[] sol = Resuelve3(M, v);
            if (sol == null) { amp = 0; dc = 0; return xx; }
            amp = Math.Sqrt(sol[0] * sol[0] + sol[1] * sol[1]); dc = sol[2];
            return xx - (sol[0] * xc + sol[1] * xs + sol[2] * x1);
        }
        private static double[] Resuelve3(double[,] m, double[] v)
        {
            double det = m[0, 0] * (m[1, 1] * m[2, 2] - m[1, 2] * m[2, 1]) - m[0, 1] * (m[1, 0] * m[2, 2] - m[1, 2] * m[2, 0]) + m[0, 2] * (m[1, 0] * m[2, 1] - m[1, 1] * m[2, 0]);
            if (Math.Abs(det) < 1e-12) return null;
            double[] r = new double[3];
            for (int k = 0; k < 3; k++)
            {
                double[,] t = (double[,])m.Clone();
                for (int i = 0; i < 3; i++) t[i, k] = v[i];
                r[k] = (t[0, 0] * (t[1, 1] * t[2, 2] - t[1, 2] * t[2, 1]) - t[0, 1] * (t[1, 0] * t[2, 2] - t[1, 2] * t[2, 0]) + t[0, 2] * (t[1, 0] * t[2, 1] - t[1, 1] * t[2, 0])) / det;
            }
            return r;
        }

        // ================================================================== LO GUARDADO (rocola_medida_salida.txt y rocola_medida_verde.txt, en los datos de rocola-xp)
        internal static string Archivo(string que) { return RocolaOs.Datos(que == "verde" ? "rocola_medida_verde.txt" : "rocola_medida_salida.txt"); }
        private static string N(double v) { return double.IsNaN(v) ? "nan" : v.ToString("0.###", CultureInfo.InvariantCulture); }
        internal static void Guarda(Informe inf)
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.Append("# la medida ").Append(inf.Que == "verde" ? "de la salida verde de la placa" : "del convertidor (la salida que usa la rocola)").Append(" (rocola-xp: RocolaOs.SalidaNuevaMide.cs)\n");
                sb.Append("fecha=").Append(inf.Fecha.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)).Append('\n');
                sb.Append("salida=").Append(PcmDe(inf.Salida)).Append('\n');
                sb.Append("entrada=").Append(inf.Entrada).Append('\n');
                sb.Append("desde=").Append(inf.Desde).Append('\n');
                sb.Append("bufer_ms=").Append(inf.BuferMs.ToString(CultureInfo.InvariantCulture)).Append('\n');
                sb.Append("techo=").Append(N(inf.Techo)).Append('\n');
                sb.Append("techo_hz=").Append(N(inf.TechoHz)).Append('\n');
                sb.Append("ida_vuelta_ms=").Append(N(inf.IdaVueltaMs)).Append('\n');
                sb.Append("tarjeta_ms=").Append(N(inf.TarjetaMs)).Append('\n');
                sb.Append("aparato_ms=").Append(N(inf.AparatoMs)).Append('\n');
                sb.Append("ruido_db=").Append(N(inf.RuidoDb)).Append('\n');
                foreach (string l in inf.Texto().Split('\n')) if (l.Length > 0) sb.Append("| ").Append(l).Append('\n');
                Form1.RocolaOsEscribeSeguro(Archivo(inf.Que), sb.ToString());
            }
            catch (Exception ex) { RocolaOs.Falla(SalidaNueva.NombreFuncion, "guardar la medida del convertidor", ex); }
        }
        internal static string PcmDe(string salida) { int k = salida.IndexOf(" ("); return k > 0 ? salida.Substring(0, k) : salida; }
        // lo guardado (null si no hay): los numeros y el texto tal cual
        internal static Informe Carga(string que)
        {
            try
            {
                string ruta = Archivo(que);
                if (!File.Exists(ruta)) return null;
                Informe inf = new Informe { Que = que };
                foreach (string l in File.ReadAllLines(ruta))
                {
                    if (l.StartsWith("| ", StringComparison.Ordinal)) { inf.Renglones.Add(l.Substring(2)); continue; }
                    int k = l.IndexOf('='); if (k <= 0 || l[0] == '#') continue;
                    string c = l.Substring(0, k), v = l.Substring(k + 1);
                    double d; bool hay = double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d);
                    if (!hay) d = double.NaN;
                    switch (c)
                    {
                        case "fecha": DateTime f; if (DateTime.TryParseExact(v, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out f)) inf.Fecha = f; break;
                        case "salida": inf.Salida = v; break;
                        case "entrada": inf.Entrada = v; break;
                        case "desde": inf.Desde = v; break;
                        case "bufer_ms": inf.BuferMs = hay ? (int)d : 0; break;
                        case "techo": inf.Techo = d; break;
                        case "techo_hz": inf.TechoHz = d; break;
                        case "ida_vuelta_ms": inf.IdaVueltaMs = d; break;
                        case "tarjeta_ms": inf.TarjetaMs = d; break;
                        case "aparato_ms": inf.AparatoMs = d; break;
                        case "ruido_db": inf.RuidoDb = d; break;
                    }
                }
                return inf;
            }
            catch { return null; }
        }
        // la de la salida que usa la rocola (la de esta sesion o la guardada)
        internal static Informe DeLaSalida()
        {
            Informe u = Ultimo;
            if (u != null) return u;
            u = Carga("convertidor");
            if (u != null) Ultimo = u;
            return u;
        }
        internal static Informe DeLaVerde() { Informe u = UltimoVerde; if (u != null) return u; u = Carga("verde"); if (u != null) UltimoVerde = u; return u; }

        // ================================================================== DESDE LA CONSOLA (rocola-mide-dac = rocola-xp --mide-convertidor)
        // Con la rocola CERRADA (el guion la cierra conservando su estado y la vuelve a abrir al acabar). Todo en este hilo (las ordenes corren
        // antes del Main: sin otros hilos).
        //   rocola-xp --mide-convertidor [--verde] [--salida PCM] [--entrada PCM]   (sin ellas: la de la salida nueva y la entrada de linea de la placa;
        //   --verde: la salida verde de la placa en vez del convertidor)
        internal static int Orden(string[] a)
        {
            string salida = null, entrada = null; bool verde = false;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] == "--verde") { verde = true; continue; }
                if (i + 1 >= a.Length) continue;
                if (a[i] == "--salida") salida = a[++i]; else if (a[i] == "--entrada") entrada = a[++i];
            }
            int tarjetaEntrada = -1;
            if (salida == null && verde)
            {
                salida = SalidaVerde();
                if (salida == null) { Console.WriteLine("No se encontro la salida verde de la placa."); return 1; }
                Console.WriteLine("Salida: " + salida + " (la verde de la placa)");
            }
            if (salida == null) { SalidaNueva.Eleccion e = SalidaNueva.Elige(); if (e == null) { Console.WriteLine("Linux no ve ninguna tarjeta de sonido."); return 1; } salida = e.Pcm; Console.WriteLine("Salida: " + e.Pcm + " (" + e.Nombre + "; " + e.Porque + ")"); }
            if (entrada == null) { entrada = EntradaAutomatica(out tarjetaEntrada); if (entrada == null) { Console.WriteLine("No hay entrada de linea en la placa."); return 1; } }
            Console.WriteLine("MEDIR " + (verde ? "LA SALIDA VERDE DE LA PLACA" : "EL CONVERTIDOR") + " (unos " + Math.Ceiling(TotalSeg + 2) + " s)");
            Console.WriteLine("  1. Un cable RCA de la SALIDA " + (verde ? "verde de la placa (con un adaptador de 3,5 mm a RCA)" : "del convertidor (el SMSL SU-1)") + " a la entrada de linea AZUL de la placa (izquierdo y derecho, o solo uno).");
            Console.WriteLine("  2. El amplificador APAGADO o al minimo (suenan tonos hasta 0 dBFS).");
            if (tarjetaEntrada >= 0)
                Console.WriteLine("  3. La entrada en «Line» y sin refuerzo; si no lo hace solo: amixer -c " + tarjetaEntrada + " sset 'Input Source' Line; amixer -c " + tarjetaEntrada + " sset Capture 0dB cap");
            Console.WriteLine("Entrada: " + entrada);
            Informe inf = MideDirecto(salida, entrada, s => Console.WriteLine(s));
            inf.Que = verde ? "verde" : "convertidor";
            Console.WriteLine();
            Console.Write(inf.Texto());
            // se guarda la de la salida que usa la rocola (o la verde): la hoja la ensena y los videos toman su retraso
            SalidaNueva.Eleccion el = SalidaNueva.Elige();
            if (inf.Tonos.Count > 0 && (verde || (el != null && el.Pcm == salida))) { Guarda(inf); Console.WriteLine("(guardada en " + Archivo(inf.Que) + ")"); }
            if (!double.IsNaN(inf.Techo) && !verde) Console.WriteLine("Para usarlo: en Ctrl+F4 -> Sonido -> la salida nueva -> «Medir el convertidor...» -> «Guardar el techo», o la orden «ajuste techo_dbtp=" + inf.Techo.ToString("0", CultureInfo.InvariantCulture) + "».");
            return double.IsNaN(inf.Techo) ? 3 : 0;
        }
        private static void CuantizaConsola(float[] m, byte[] b, int f, int n, ref uint s)
        {
            for (int i = 0; i < n * 2; i++)
            {
                s ^= s << 13; s ^= s >> 17; s ^= s << 5; double t1 = s / 4294967296.0;
                s ^= s << 13; s ^= s >> 17; s ^= s << 5; double t = t1 - s / 4294967296.0;
                if (f == SalidaNuevaPcm.S16_LE) { int v = (int)Math.Round(m[i] * 32767.0 + t); v = Math.Max(-32768, Math.Min(32767, v)); b[i * 2] = (byte)v; b[i * 2 + 1] = (byte)(v >> 8); }
                else
                {
                    int v = (int)Math.Round(m[i] * 8388607.0 + t); v = Math.Max(-8388608, Math.Min(8388607, v));
                    if (f == SalidaNuevaPcm.S24_3LE) { b[i * 3] = (byte)v; b[i * 3 + 1] = (byte)(v >> 8); b[i * 3 + 2] = (byte)(v >> 16); }
                    else { int w = v << 8; b[i * 4] = (byte)w; b[i * 4 + 1] = (byte)(w >> 8); b[i * 4 + 2] = (byte)(w >> 16); b[i * 4 + 3] = (byte)(w >> 24); }
                }
            }
        }
    }
}
