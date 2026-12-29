// ROCOLA OS (cadena de audio nueva; P11 del dueno del 28-11-2026, «contadores de salud»; CADENA_NUEVA_salida.md, «La salud»): LA SALUD DE LA
// SALIDA NUEVA. SOLO CUENTA Y MIDE: nada de aqui toca el sonido. Lo que antes iba a la comparacion ciega (que ya no se hace) y lo que el
// dueno pidio para saber si algo va mal:
//   - LO QUE PASO DEL TECHO: las muestras de lo que dan las fuentes por encima del techo C de la cadena (techo_dbtp=, con 0,1 dB de holgura),
//     antes del volumen del dueno: lo que la cadena promete (el motor las cuenta, RocolaOs.SalidaNuevaMotor.cs). Meta: cero.
//   - LOS CORTES DE UNA FUENTE: una cancion que a media cancion no llego a tiempo y el motor relleno con ceros (RocolaOs.SalidaNuevaCliente.cs),
//     ademas de los xruns de la tarjeta.
//   - LO QUE LINUX DICE DEL APARATO: /proc/asound/cardN/stream0 de la USB (formato, bits, si el reloj lo pone el convertidor -ASYNC- y la
//     frecuencia de verdad que mide el retorno).
//   - LA SONORIDAD DE SALIDA DE LAS ULTIMAS CANCIONES: cada cancion de la cadena nueva que suena entera se mide (BS.1770 con sus puertas, de lo
//     que sale de la cadena con su ganancia y sin el modo noche, el fundido ni el volumen del dueno) y la hoja dice su dispersion (la desviacion
//     tipica de las que cabian, sueltas y medidas antes: meta 0,5 LU o menos); las del disco en racha, las que el techo dejo mas bajas y las
//     estimadas (sin medir, Spotify la primera vez) se cuentan aparte.
//   - LA PRUEBA DE GANANCIA CONSTANTE (a pedido, en la hoja): el mismo ruido rosa por la cadena de ahora (la A o la B, con el ecualizador del
//     dueno) tal cual y con escalones de +10 y -10 dB: bloque a bloque de 10 ms, la salida tiene que subir y bajar exactamente lo mismo (meta:
//     un vaiven de 0,1 dB o menos). Una cadena que moviera el nivel en tiempo real (un limitador, un compresor) no la pasa.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using NAudio.Wave;

namespace Rocola
{
    // LA SONORIDAD INTEGRADA (BS.1770-4) SIN MAS: la ponderacion K, la energia de cada 100 ms y las puertas al final (como RocolaOsMedidor, sin
    // el pico real ni el espectro: lo que cuesta en el hilo del sonido es una ponderacion por muestra). Dos canales con peso 1.
    internal sealed partial class SalidaNuevaSonoridad
    {
        private readonly int tasa;
        private readonly double b0, b1, b2, a1, a2, r1, r2;
        private double lx1, lx2, ls1, ls2, lt1, lt2, rx1, rx2, rs1, rs2, rt1, rt2;
        private double subE; private long subN, finSub, cuadros; private int indiceSub;
        private readonly List<double> subE100 = new List<double>(4096);
        private readonly List<int> subN100 = new List<int>(4096);
        internal SalidaNuevaSonoridad(int tasaMuestreo)
        {
            tasa = Math.Max(8000, tasaMuestreo);
            double[] e1 = MedidorBs1770.Estante(tasa), e2 = MedidorBs1770.PasoAlto(tasa);
            b0 = e1[0]; b1 = e1[1]; b2 = e1[2]; a1 = e1[3]; a2 = e1[4]; r1 = e2[3]; r2 = e2[4];
            finSub = tasa / 10;
        }
        internal long Cuadros { get { return cuadros; } }
        internal int Tasa { get { return tasa; } }
        internal void Procesa(float[] x, int o, int n)
        {
            int fin = o + (n & ~1);
            if (RocolaOsSonVectores.Puede) { DosEnUno(x, o, fin); return; }   // (la 67) los dos canales a la vez (RocolaOs.Son67.cs)
            for (int i = o; i < fin; i += 2)
            {
                double l = x[i], r = x[i + 1];
                double s = b0 * l + b1 * lx1 + b2 * lx2 - a1 * ls1 - a2 * ls2;
                double t = s - 2.0 * ls1 + ls2 - r1 * lt1 - r2 * lt2;
                lx2 = lx1; lx1 = l; ls2 = ls1; ls1 = s; lt2 = lt1; lt1 = t;
                double e = t * t;
                s = b0 * r + b1 * rx1 + b2 * rx2 - a1 * rs1 - a2 * rs2;
                t = s - 2.0 * rs1 + rs2 - r1 * rt1 - r2 * rt2;
                rx2 = rx1; rx1 = r; rs2 = rs1; rs1 = s; rt2 = rt1; rt1 = t;
                subE += e + t * t; subN++;
                if (++cuadros == finSub)
                {
                    subE100.Add(subE); subN100.Add((int)subN); subE = 0; subN = 0;
                    if (Math.Abs(ls1) < 1e-25) { ls1 = 0; ls2 = 0; lt1 = 0; lt2 = 0; }
                    if (Math.Abs(rs1) < 1e-25) { rs1 = 0; rs2 = 0; rt1 = 0; rt2 = 0; }
                    indiceSub++;
                    finSub = (long)(indiceSub + 1) * tasa / 10;
                }
            }
        }
        private double Bloque(int k) { double e = 0; long n = 0; for (int j = k - 3; j <= k; j++) { e += subE100[j]; n += subN100[j]; } return n > 0 ? e / n : 0; }
        internal double Integrada()
        {
            int nb = subE100.Count;
            if (nb < 4) return double.NegativeInfinity;
            double abs = MedidorBs1770.Potencia(MedidorBs1770.PuertaAbsoluta);
            double s = 0; int n = 0;
            for (int k = 3; k < nb; k++) { double p = Bloque(k); if (p > abs) { s += p; n++; } }
            if (n == 0) return double.NegativeInfinity;
            double rel = Math.Max(abs, s / n * Math.Pow(10.0, MedidorBs1770.PuertaRelativa / 10.0));
            s = 0; n = 0;
            for (int k = 3; k < nb; k++) { double p = Bloque(k); if (p > rel) { s += p; n++; } }
            return n > 0 ? MedidorBs1770.Lkfs(s / n) : double.NegativeInfinity;
        }
    }

    // LA SONORIDAD DE SALIDA DE UNA CANCION (una pieza de paso de la cadena nueva, despues del ecualizador del dueno y antes de la ganancia: lo
    // que sale es lo de aqui mas su ganancia fija; el modo noche, el fundido y el volumen del dueno no cuentan). Solo mide.
    internal sealed class SalidaNuevaSaludTap : ISampleProvider
    {
        internal const double MinimoSeg = 30.0, EnteraFraccion = 0.9;
        private readonly ISampleProvider src;
        private readonly SalidaNuevaSonoridad med;
        private readonly SalidaNueva.SalidaDeCancion dato;
        private readonly double esperadoSeg;
        private readonly bool desdeElPrincipio;
        private readonly object cerrojo = new object();
        private bool cerrado;
        internal RocolaOsGolpes Golpes;   // (la 59) los de la pieza de la ganancia de esta cancion
        private static SalidaNuevaSaludTap ultimo;   // la que sono la ultima vez (al empezar otra, si sono casi entera, cuenta)
        internal SalidaNuevaSaludTap(ISampleProvider s, SalidaNueva.SalidaDeCancion d, double esperado, bool desdeElPrincipio)
        {
            src = s; dato = d; esperadoSeg = esperado; this.desdeElPrincipio = desdeElPrincipio;
            med = new SalidaNuevaSonoridad(s.WaveFormat.SampleRate);
        }
        public WaveFormat WaveFormat { get { return src.WaveFormat; } }
        System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // NAudio 3 (Puente.cs)   // (30-11-2026, rendimiento) el delegado guardado en un campo: sin reservar uno por lectura
        public int Read(float[] buffer, int offset, int count)
        {
            if (med.Cuadros == 0 && !cerrado)
            {
                SalidaNuevaSaludTap u = Interlocked.Exchange(ref ultimo, this);
                if (u != null && !ReferenceEquals(u, this)) { try { u.Cierra(false); } catch { } }
            }
            int n = src.Read(buffer, offset, count);
            if (n > 0)
            {
                if (!cerrado) lock (cerrojo) { if (!cerrado) { try { med.Procesa(buffer, offset, n); } catch { } } }
            }
            else Cierra(true);
            return n;
        }
        private void Cierra(bool alFinal)
        {
            double seg, l;
            lock (cerrojo)
            {
                if (cerrado) return;
                cerrado = true;
                seg = med.Cuadros / (double)med.Tasa;
                if (!desdeElPrincipio || seg < MinimoSeg) return;
                if (!alFinal && esperadoSeg > 0 && seg < EnteraFraccion * esperadoSeg) return;   // (se salto: lo que sono no es la cancion entera)
                l = med.Integrada();
            }
            if (double.IsNegativeInfinity(l) || double.IsNaN(l)) return;
            // (la 59) «golpes sueltos»: lo que suena AHORA (el interruptor y la noche pueden haber cambiado desde que se armo)
            double mas = Golpes != null ? Golpes.SuenaDb : 0.0;
            if (mas != 0.0)
            {
                dato.GananciaDb += mas;
                if (dato.Tipo == 'b') { dato.MasBajaDb = Math.Max(0.0, dato.MasBajaDb - mas); if (dato.MasBajaDb <= 0.05) dato.Tipo = 'c'; }
            }
            dato.Lufs = l + dato.GananciaDb; dato.Segundos = seg;
            SalidaNueva.AnotaSalidaDeCancion(dato);
        }
    }

    internal static partial class SalidaNueva
    {
        // ================================================================== EL TECHO (lo que cuenta el motor)
        internal const double TechoHolguraDb = 0.1;
        internal static double TechoDb = -1;
        private static double techoPrueba = double.NaN;   // (solo pruebas: ROCOLA_SALIDA_NUEVA_TECHO_DB)
        internal static void PonTechoDeLaCadena()
        {
            if (double.IsNaN(techoPrueba))
            {
                string v = null; try { v = Environment.GetEnvironmentVariable("ROCOLA_SALIDA_NUEVA_TECHO_DB"); } catch { }
                double d; techoPrueba = double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d) ? d : double.PositiveInfinity;
            }
            double c = !double.IsPositiveInfinity(techoPrueba) ? techoPrueba : RocolaOsCadenasNuevas.C;
            TechoDb = c;
            TechoLineal = (float)Math.Pow(10.0, (c + TechoHolguraDb) / 20.0);
        }

        // ================================================================== LOS CORTES DE UNA FUENTE (los cuenta la fuente, en el hilo del motor)
        internal static long CortesFuente, CortesCuadros;
        internal static string CorteUltimoNombre = "";
        internal static long CorteUltimoCuadros, CorteUltimoTick;
        internal static void CorteDeFuente(string nombre, long cuadros)
        {
            CortesFuente++; CortesCuadros += cuadros;
            CorteUltimoNombre = nombre; CorteUltimoCuadros = cuadros; CorteUltimoTick = Environment.TickCount64;
        }
        // (solo pruebas: «hambre MS» del doble: la cancion «no llega a tiempo» esos ms)
        internal static long HambreHasta;
        internal static bool HambrePrueba(string nombre) { return HambreHasta != 0 && nombre == "cancion" && Environment.TickCount64 < HambreHasta; }

        // ================================================================== EN EL LATIDO (hilo de la pantalla): la bitacora
        private static long cortesApuntados, sobreTechoApuntado, saludApuntada = long.MinValue / 2;
        internal static void LatidoSalud()
        {
            PonTechoDeLaCadena();
            TiempoRealLatido();          // (5-12-2026, la 48.1) el tiempo real del motor y su mayor atraso, a la bitacora
            ApuntaCortesDeLaTarjeta();   // (1-12-2026, S1) los cortes de la tarjeta (XRUN), con su propio freno (los 10 primeros uno por uno, despues uno por minuto)
            long ahora = Environment.TickCount64;
            if (ahora - saludApuntada < 10000) return;
            if (CortesFuente != cortesApuntados)
            {
                saludApuntada = ahora; cortesApuntados = CortesFuente;
                RocolaOs.Apunta(NombreFuncion, "CORTE DE UNA FUENTE (" + CorteUltimoNombre + ": no llego a tiempo, " + Ms(CorteUltimoCuadros) + " ms con ceros): "
                    + CortesFuente + " en la sesion, " + Ms(CortesCuadros) + " ms en total");
            }
            if (SobreTechoMuestras != sobreTechoApuntado)
            {
                saludApuntada = ahora; sobreTechoApuntado = SobreTechoMuestras;
                RocolaOs.Apunta(NombreFuncion, "lo que dan las fuentes PASO DEL TECHO de la cadena (" + SalidaNuevaMide.D(TechoDb) + " dBTP): " + SobreTechoVeces + " veces, "
                    + SobreTechoMuestras + " muestras en la sesion; lo mas alto " + SalidaNuevaMide.D(20 * Math.Log10(Math.Max(1e-9, PicoMusicaMax))) + " dBFS (antes del volumen del dueno)");
            }
        }
        internal static long Ms(long cuadros) { return cuadros * 1000 / Tasa; }

        // ================================================================== LO QUE LINUX DICE DEL APARATO (/proc/asound/cardN/stream0)
        internal static string Stream0(int tarjeta)
        {
            if (tarjeta < 0) return "";
            string r = null; try { r = Environment.GetEnvironmentVariable("ROCOLA_ASOUND"); } catch { }
            string ruta = Path.Combine(string.IsNullOrEmpty(r) ? "/proc/asound" : r, "card" + tarjeta.ToString(CultureInfo.InvariantCulture), "stream0");
            string[] ls;
            try { if (!File.Exists(ruta)) return ""; ls = File.ReadAllLines(ruta); } catch { return ""; }
            return Stream0Texto(ls);
        }
        // de lo que da el nucleo (snd-usb-audio, proc.c): la seccion «Playback:», su «Status», «Momentary freq» y el Altset que suena (o el
        // primero) con su Format, Bits, Channels, Endpoint (ASYNC / ADAPTIVE / SYNC) y Rates
        internal static string Stream0Texto(string[] ls)
        {
            bool enPlay = false; string estado = "", frec = "", altSonando = "";
            Dictionary<string, Dictionary<string, string>> alts = new Dictionary<string, Dictionary<string, string>>();
            List<string> orden = new List<string>();
            string altActual = null;
            foreach (string l0 in ls)
            {
                string l = l0.Trim();
                if (l0.Length > 0 && !char.IsWhiteSpace(l0[0])) { enPlay = l.StartsWith("Playback:", StringComparison.Ordinal); altActual = null; continue; }
                if (!enPlay || l.Length == 0) continue;
                if (l.StartsWith("Status:", StringComparison.Ordinal)) { estado = l.Substring(7).Trim(); continue; }
                if (l.StartsWith("Momentary freq", StringComparison.Ordinal)) { int k = l.IndexOf('='); frec = k >= 0 ? l.Substring(k + 1).Trim() : ""; int p = frec.IndexOf(" ("); if (p > 0) frec = frec.Substring(0, p); continue; }
                if (l.StartsWith("Altset =", StringComparison.Ordinal)) { altSonando = l.Substring(8).Trim(); continue; }
                if (l.StartsWith("Altset ", StringComparison.Ordinal)) { altActual = l.Substring(7).Trim(); if (!alts.ContainsKey(altActual)) { alts[altActual] = new Dictionary<string, string>(); orden.Add(altActual); } continue; }
                if (altActual == null) continue;
                int c = l.IndexOf(':');
                if (c > 0) alts[altActual][l.Substring(0, c).Trim()] = l.Substring(c + 1).Trim();
            }
            if (estado.Length == 0 && orden.Count == 0) return "";
            string alt = altSonando.Length > 0 && alts.ContainsKey(altSonando) ? altSonando : orden.Count > 0 ? orden[0] : null;
            StringBuilder sb = new StringBuilder();
            sb.Append(estado.Length > 0 ? (estado.StartsWith("Running", StringComparison.OrdinalIgnoreCase) ? "sonando" : estado.ToLowerInvariant()) : "?");
            if (alt != null)
            {
                Dictionary<string, string> a = alts[alt];
                string v;
                if (a.TryGetValue("Format", out v)) sb.Append(", ").Append(v);
                if (a.TryGetValue("Bits", out v)) sb.Append(" (").Append(v).Append(" bits)");
                if (a.TryGetValue("Channels", out v)) sb.Append(", ").Append(v).Append(" canales");
                if (a.TryGetValue("Endpoint", out v))
                {
                    string u = v.ToUpperInvariant();
                    sb.Append(u.Contains("ASYNC") ? ", ASYNC (el reloj lo pone el convertidor)" : u.Contains("ADAPTIVE") ? ", ADAPTIVE (el convertidor sigue el reloj de la PC)" : u.Contains("SYNC") ? ", SYNC" : "");
                }
                if (a.TryGetValue("Rates", out v)) sb.Append("; acepta ").Append(v.Length > 60 ? v.Substring(0, 60) + "..." : v);
            }
            if (frec.Length > 0) sb.Append("; frecuencia de verdad ").Append(frec);
            return sb.ToString();
        }

        // ================================================================== LA SONORIDAD DE SALIDA DE LAS ULTIMAS CANCIONES
        internal sealed class SalidaDeCancion
        {
            internal string Nombre = "";
            internal double Lufs = double.NaN, GananciaDb, T, Segundos;
            internal char Tipo = 'c';          // c: medida, suelta y cabia; b: medida pero el techo la dejo mas baja; d: el disco en racha; e: estimada
            internal double MasBajaDb;          // (b) cuanto mas baja la dejo el techo
            internal long Tick;
            internal long Numero;               // (la 55, B3) el orden en que se anoto (1, 2, 3...): el diario de la noche solo cuenta las nuevas
        }
        internal const int SalidasGuardadas = 30;
        private static readonly LinkedList<SalidaDeCancion> salidas = new LinkedList<SalidaDeCancion>();
        private static long anotadas;
        // (la 55, B3) cuantas se han anotado desde que abrio el programa (el diario de la noche lo mira cada segundo sin copiar la lista)
        internal static long Anotadas { get { return Interlocked.Read(ref anotadas); } }
        internal static void AnotaSalidaDeCancion(SalidaDeCancion d)
        {
            d.Tick = Environment.TickCount64;
            lock (salidas) { d.Numero = Interlocked.Increment(ref anotadas); salidas.AddLast(d); while (salidas.Count > SalidasGuardadas) salidas.RemoveFirst(); }
            RocolaOs.Apunta(NombreFuncion, "salida de «" + d.Nombre + "»: " + d.Lufs.ToString("0.00", CultureInfo.InvariantCulture) + " LUFS (objetivo "
                + d.T.ToString("0", CultureInfo.InvariantCulture) + ", ganancia " + d.GananciaDb.ToString("+0.00;-0.00", CultureInfo.InvariantCulture) + " dB, "
                + (d.Tipo == 'c' ? "medida y cabia" : d.Tipo == 'b' ? "el techo la dejo " + d.MasBajaDb.ToString("0.0", CultureInfo.InvariantCulture) + " dB mas baja" : d.Tipo == 'd' ? "la del disco" : "estimada") + ")");
        }
        internal static SalidaDeCancion[] SalidasRecientes { get { lock (salidas) return new List<SalidaDeCancion>(salidas).ToArray(); } }
        // la dispersion (desviacion tipica) de las que cabian, sueltas y medidas; NaN con menos de 2
        internal static double Dispersion(out int n, out double media)
        {
            List<double> v = new List<double>();
            foreach (SalidaDeCancion s in SalidasRecientes) if (s.Tipo == 'c') v.Add(s.Lufs - s.T);   // (respecto a su objetivo: si el dueno cambio T, no cuenta como dispersion)
            n = v.Count; media = double.NaN;
            if (n < 2) { if (n == 1) media = v[0]; return double.NaN; }
            double m = 0; foreach (double x in v) m += x; m /= n; media = m;
            double q = 0; foreach (double x in v) q += (x - m) * (x - m);
            return Math.Sqrt(q / (n - 1));
        }

        // ================================================================== LA PRUEBA DE GANANCIA CONSTANTE (la arma Form1: la cadena de ahora)
        internal static volatile string ConstanteTexto = "";
        internal static volatile bool ConstanteCorre;
        internal static double ConstanteVaivenDb = double.NaN;
        internal const double ConstanteMetaDb = 0.1;
        // y = cadena(x) y z = cadena(x con escalones): bloque a bloque de 10 ms, lo que z sube o baja frente a y menos el escalon pedido. El
        // vaiven es el mayor menos el menor (fuera de 0,2 s alrededor de cada escalon: los filtros de fase lineal leen por delante y reparten
        // el cambio). Puro.
        internal static double Vaiven(float[] y, float[] z, float[] escalonDb, int tasa, int bloque, int alrededor, out int bloques)
        {
            int n = Math.Min(y.Length, z.Length) / 2, nb = n / bloque;
            double mn = double.MaxValue, mx = double.MinValue; bloques = 0;
            for (int b = 0; b < nb; b++)
            {
                int i0 = b * bloque, i1 = i0 + bloque;
                bool cerca = false;
                for (int k = 1; k < escalonDb.Length; k++)
                {
                    int borde = k * (n / escalonDb.Length);
                    if (i1 > borde - alrededor && i0 < borde + alrededor) { cerca = true; break; }
                }
                if (cerca || i0 < alrededor || i1 > n - alrededor) continue;
                double ey = 0, ez = 0;
                for (int i = i0; i < i1; i++) { ey += y[2 * i] * (double)y[2 * i] + y[2 * i + 1] * (double)y[2 * i + 1]; ez += z[2 * i] * (double)z[2 * i] + z[2 * i + 1] * (double)z[2 * i + 1]; }
                if (ey < 1e-14 || ez < 1e-14) continue;
                double d = 10 * Math.Log10(ez / ey) - escalonDb[Math.Min(escalonDb.Length - 1, i0 / (n / escalonDb.Length))];
                if (d < mn) mn = d; if (d > mx) mx = d; bloques++;
            }
            return bloques > 0 ? mx - mn : double.NaN;
        }
    }

    public partial class Form1
    {
        // ================================================================== LA SONORIDAD DE SALIDA: LA PIEZA EN LA CADENA NUEVA
        // (el gancho de una linea en RocolaOs.CadenaNueva.cs, RocolaOsArmaNueva, despues del ecualizador del dueno). En el hilo de la pantalla.
        // Si cabia: con la medida y lo que le hace lo que va despues (el EQ del dueno, como en la ganancia), T - L' <= C - TP' y dentro de los
        // topes. Solo mide: devuelve una pieza de paso.
        private ISampleProvider RocolaOsSaludEnvuelve(ISampleProvider x, RocolaOsReceta r, string ruta, IAudioSource fuente, double saltadoSeg)
        {
            try
            {
                SalidaNueva.SalidaDeCancion d = new SalidaNueva.SalidaDeCancion { Nombre = Path.GetFileName(ruta ?? ""), GananciaDb = r.GananciaDb, T = RocolaOsCadenasNuevas.T };
                string como = r.Como ?? "";
                if (como.StartsWith("el disco", StringComparison.Ordinal)) d.Tipo = 'd';
                else if (r.Medida != null && !r.Medida.Muda && como.StartsWith("medida", StringComparison.Ordinal))
                {
                    double dl, dtp, ot;
                    RocolaOsDespues(r, r.Medida.Tercios, r.Medida.TpDb, r.Medida.PicosEq, out dl, out dtp, out ot);
                    double paraT = RocolaOsCadenasNuevas.T - (r.Medida.Lufs + dl);
                    d.MasBajaDb = Math.Max(0.0, paraT - r.GananciaDb);
                    d.Tipo = d.MasBajaDb > 0.05 ? 'b' : 'c';
                }
                else if (r.Medida != null && r.Medida.Muda) return x;
                else d.Tipo = 'e';
                double esperado = 0;
                try { FuenteSinSilencios ss = fuente as FuenteSinSilencios; esperado = (ss != null ? ss.Interior : fuente).TotalTime.TotalSeconds; } catch { }
                return new SalidaNuevaSaludTap(x, d, esperado, saltadoSeg <= 0);
            }
            catch (Exception ex) { RocolaOs.Falla(SalidaNueva.NombreFuncion, "la medida de salida de la cancion", ex); return x; }
        }

        // ================================================================== LA PRUEBA DE GANANCIA CONSTANTE (de fondo; el boton de la hoja)
        internal void RocolaOsSaludPruebaConstante()
        {
            if (SalidaNueva.ConstanteCorre) return;
            SalidaNueva.ConstanteCorre = true; SalidaNueva.ConstanteTexto = "Probando...";
            bool billar = localAuto;
            int[] eq = EqDuenoMedios(billar);
            RocolaOs.Hilo("salida-nueva-constante", delegate
            {
                try
                {
                    const int tasa = 44100;
                    float[] x = RocolaOsRuidoRosa(tasa, 9.0, 7331u, false);
                    float[] esc = { 0f, 10f, -10f };
                    float[] xs = new float[x.Length];
                    int n = x.Length / 2, tramo = n / esc.Length;
                    for (int i = 0; i < n; i++) { float f = (float)Math.Pow(10.0, esc[Math.Min(esc.Length - 1, i / tramo)] / 20.0); xs[2 * i] = x[2 * i] * f; xs[2 * i + 1] = x[2 * i + 1] * f; }
                    float[] y = RocolaOsPorLaCadena(x, tasa, billar, eq), z = RocolaOsPorLaCadena(xs, tasa, billar, eq);
                    int bloques;
                    double v = SalidaNueva.Vaiven(y, z, esc, tasa, tasa / 100, tasa / 5, out bloques);
                    SalidaNueva.ConstanteVaivenDb = v;
                    string txt = "Ganancia constante (cadena " + (billar ? "B" : "A") + ", ruido rosa con escalones de +10 y -10 dB, " + bloques + " bloques de 10 ms): vaiven "
                        + (double.IsNaN(v) ? "?" : v.ToString("0.000", CultureInfo.InvariantCulture).Dec()) + " dB"
                        + (double.IsNaN(v) ? "" : (v <= SalidaNueva.ConstanteMetaDb ? " — BIEN (meta 0.1 dB o menos)" : " — MAL: algo mueve el nivel (meta 0.1 dB o menos)").Dec());
                    SalidaNueva.ConstanteTexto = txt;
                    RocolaOs.Apunta(SalidaNueva.NombreFuncion, txt);
                }
                catch (Exception ex) { SalidaNueva.ConstanteTexto = "No se pudo probar: " + ex.Message; RocolaOs.Falla(SalidaNueva.NombreFuncion, "la prueba de ganancia constante", ex); }
                finally { SalidaNueva.ConstanteCorre = false; }
            });
        }
        // la cadena de ahora para un arreglo (A o B, como se mide: de dia, sin nada de XP) con el ecualizador del dueno y la ganancia fija (0 dB, sin
        // el modo noche): lo que sale
        private static float[] RocolaOsPorLaCadena(float[] x, int tasa, bool billar, int[] eq)
        {
            RocolaOsReceta r = new RocolaOsReceta { Cadena = billar ? 'B' : 'A', Ruta = "prueba", Tasa = tasa, Midiendo = true };
            ISampleProvider s = RocolaOsNucleo(r, new SalidaNuevaArreglo(x, tasa), 0);
            s = new RocolaOsEqDuenoPieza(s, null, billar, eq);
            s = new RocolaOsGananciaPieza(s, null, 0.0);
            List<float> o = new List<float>(x.Length + 4096);
            float[] b = new float[8192];
            int r0;
            while ((r0 = s.Read(b, 0, b.Length)) > 0) for (int i = 0; i < r0; i++) o.Add(b[i]);
            return o.ToArray();
        }
        // ruido rosa (el filtro de Paul Kellet sobre ruido blanco de xorshift con forma casi normal), dos canales: iguales (mono) o distintos
        internal static float[] RocolaOsRuidoRosa(int tasa, double seg, uint semilla, bool mono)
        {
            int n = (int)(tasa * seg);
            float[] x = new float[n * 2];
            SalidaNuevaRosa gl = new SalidaNuevaRosa(semilla), gr = new SalidaNuevaRosa(semilla ^ 0x5bd1e995u);
            for (int i = 0; i < n; i++)
            {
                float l = (float)(gl.Siguiente() * 0.1);
                x[2 * i] = l; x[2 * i + 1] = mono ? l : (float)(gr.Siguiente() * 0.1);
            }
            return x;
        }
    }

    // un arreglo de dos canales como fuente (para la prueba de ganancia constante)
    internal sealed class SalidaNuevaArreglo : ISampleProvider
    {
        private readonly float[] d; private int p; private readonly WaveFormat f;
        internal SalidaNuevaArreglo(float[] datos, int tasa) { d = datos; f = WaveFormat.CreateIeeeFloatWaveFormat(tasa, 2); }
        public WaveFormat WaveFormat { get { return f; } }
        public int Read(Span<float> destino) { int n = Math.Min(destino.Length, d.Length - p); n -= n % 2; if (n <= 0) return 0; d.AsSpan(p, n).CopyTo(destino); p += n; return n; }
    }

    // RUIDO ROSA (Paul Kellet, el «refinado»; el mismo de PruebaBanda.Generador sin la banda) sobre blanco casi normal (suma de cuatro uniformes),
    // con la escala de 1 de desviacion tipica aproximada
    internal sealed class SalidaNuevaRosa
    {
        private uint s;
        private double b0, b1, b2, b3, b4, b5, b6;
        internal SalidaNuevaRosa(uint semilla) { s = semilla == 0 ? 0x9E3779B9u : semilla; }
        internal double Blanco()
        {
            double t = 0;
            for (int k = 0; k < 4; k++) { s ^= s << 13; s ^= s >> 17; s ^= s << 5; t += s / 4294967296.0 - 0.5; }
            return t * 1.7320508;   // (desviacion tipica 1)
        }
        internal double Siguiente()
        {
            double w = Blanco();
            b0 = 0.99886 * b0 + w * 0.0555179; b1 = 0.99332 * b1 + w * 0.0750759; b2 = 0.96900 * b2 + w * 0.1538520;
            b3 = 0.86650 * b3 + w * 0.3104856; b4 = 0.55000 * b4 + w * 0.5329522; b5 = -0.7616 * b5 - w * 0.0168980;
            double p = (b0 + b1 + b2 + b3 + b4 + b5 + b6 + w * 0.5362) * 0.11; b6 = w * 0.115926;
            return p;
        }
    }
}
