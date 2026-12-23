// ROCOLA OS (la 59): EL ECUALIZADOR AUTOMATICO DEL MODO BILLAR (clave eq_auto_billar, APAGADO; no se junta hasta que el dueno lo oiga).
// La rocola mueve por el dueno LAS MISMAS DIEZ BARRAS de su ecualizador, una vez por cancion y antes de que suene:
//   barras = curva fija (lo que siempre termina poniendo a mano) + ajuste de la cancion (sus tercios ya medidos contra la cancion del medio de la biblioteca)
// Entran por la pieza de siempre (RocolaOsEqDuenoPieza): no hay filtros nuevos y nada se vuelve a medir. Encendido, sus barras guardadas no se tocan:
// las que mueve son retoques (eq_auto_billar_retoques) que se suman; la tecnica 25 en el billar y «Grave limpio» no se arman (hacen lo mismo).
// DE NOCHE (y desde 10 minutos antes) la curva de 40 a 280 Hz no pasa de la de hoy, y la cancion no queda mas fuerte que hoy.
// Apagado: ni se mira; todo bit a bit como antes. Las cuentas son puras (la prueba: --prueba-eq-auto).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsEqAuto
    {
        internal const string Clave = "eq_auto_billar", KRetoques = "eq_auto_billar_retoques", KMeta = "eq_auto_billar_meta";
        internal const int MinimoMeta = 300;                 // con menos canciones medidas, la del medio de fabrica
        // forzar en este hilo (para calcular «la de hoy» con el automatico encendido, o al reves); null: lo que dice el archivo
        [ThreadStatic] internal static bool? Forzado;
        internal static bool Puesto { get { return Forzado ?? RocolaOs.AjusteSiNo(Clave); } }
        internal static RocolaOsClave[] Claves()
        {
            return new[]
            {
                RocolaOsClave.SiNo(Clave, false, true, "billar, ecualizador automatico: mueve las diez barras segun cada cancion; las tuyas quedan de retoques; al momento"),
                RocolaOsClave.Texto(KRetoques, "0,0,0,0,0,0,0,0,0,0", v => LeeMedios(v, new int[EcualizadorDueno.Bandas]), false, "billar: los retoques sobre el ecualizador automatico (10 numeros en dB, separados por comas)"),
                RocolaOsClave.Texto(KMeta, "", v => v.Length == 0 || LeeMeta(v) != null, false, "billar: la cancion del medio de la biblioteca (8 numeros, lo guarda sola)"),
            };
        }

        // ---------------------------------------------------------------- los retoques (sus barras cuando esta encendido)
        internal static readonly int[] RetoquesVivos = new int[EcualizadorDueno.Bandas];   // (lo lee el hilo del sonido)
        private static string leido;
        // los retoques al dia (en la pantalla); es el MISMO arreglo siempre
        internal static int[] Retoques
        {
            get
            {
                string s = RocolaOs.Ajuste(KRetoques) ?? "";
                if (s != leido) { LeeMedios(s, RetoquesVivos); leido = s; }
                return RetoquesVivos;
            }
        }
        internal static void GuardaRetoques()
        {
            if (!Puesto) return;
            string t = TextoMedios(RetoquesVivos);
            if (t != (RocolaOs.Ajuste(KRetoques) ?? "") && RocolaOs.PonAjuste(KRetoques, t)) leido = RocolaOs.Ajuste(KRetoques);
        }
        internal static string TextoMedios(int[] m)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < m.Length; i++) { if (i > 0) sb.Append(','); sb.Append((m[i] * 0.5).ToString("0.#", CultureInfo.InvariantCulture)); }
            return sb.ToString();
        }
        internal static bool LeeMedios(string s, int[] destino)
        {
            string[] p = (s ?? "").Split(',');
            bool bien = p.Length == destino.Length;
            for (int i = 0; i < destino.Length; i++)
            {
                double v = 0;
                if (i >= p.Length || !double.TryParse(p[i].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) || !double.IsFinite(v)) { v = 0; bien = false; }
                destino[i] = EcualizadorDueno.Acota((int)Math.Round(Math.Max(-100.0, Math.Min(100.0, v)) * 2.0, MidpointRounding.AwayFromZero));
            }
            return bien;
        }
        private static double[] LeeMeta(string s)
        {
            string[] p = (s ?? "").Split(',');
            if (p.Length != Fabrica.Length) return null;
            double[] r = new double[p.Length];
            for (int i = 0; i < p.Length; i++) if (!double.TryParse(p[i], NumberStyles.Float, CultureInfo.InvariantCulture, out r[i]) || !double.IsFinite(r[i])) return null;
            return r;
        }

        // ---------------------------------------------------------------- LA CANCION DEL MEDIO
        // la guardada o la de fabrica, y (guarda) la de la biblioteca si hay bastantes medidas y se movio mas de 1 dB
        internal static double[] Meta(bool guarda)
        {
            double[] hay = LeeMeta(RocolaOs.Ajuste(KMeta)) ?? Fabrica;
            float[] tt, tp; RocolaOsPicosEq.Tipico('B', out tt, out tp);
            if (tt == null || tt.Length < RocolaOsMedidaNueva.Bandas || RocolaOsPicosEq.Medidas('B') < MinimoMeta) return hay;
            double[] o = new double[8]; Octavas(tt, o);
            bool mueve = false;
            for (int i = 0; i < 8; i++) { o[i] = Math.Round(Math.Max(Fabrica[i] - 4, Math.Min(Fabrica[i] + 4, o[i])), 2); if (Math.Abs(o[i] - hay[i]) > 1.0) mueve = true; }
            if (!mueve) return hay;
            if (guarda)
            {
                string[] t = new string[8]; for (int i = 0; i < 8; i++) t[i] = o[i].ToString("0.##", CultureInfo.InvariantCulture);
                RocolaOs.PonAjuste(KMeta, string.Join(",", t));
            }
            return o;
        }

        // ---------------------------------------------------------------- LA CURVA FIJA, en medios de dB (31 63 125 250 500 1k 2k 4k 8k 16k): -3,5 -4,5 -4,5 -2 -1 0 +1 +1 +1,5 0
        internal static readonly int[] Fija = { -7, -9, -9, -4, -2, 0, 2, 2, 3, 0 };
        // EL AJUSTE, para las barras 63 a 8k: cuanto de lo que se aparta se corrige y hasta cuantos dB
        private static readonly double[] Quieta = { 0.5, 0.5, 0.5, 1, 1, 1, 1, 1 };   // lo que se aparta menos no se toca (el caracter de cada cancion)
        private static readonly double[] FuerzaBaja = { 1, 1, 1, 0.8, 0.8, 0.8, 0.8, 0.8 };
        private const double Fuerza = 0.8, Falta = 12, Nada = 20;   // a lo que le falta mas de 12 dB se le sube cada vez menos, nada en 20: ahi ya no hay musica
        internal const int BarraMin = -20, BarraMax = 8;              // (medios de dB)
        private static readonly double[] Baja = { 6, 6, 6, 4, 4, 4, 4, 4 }, Sube = { 3, 4.5, 3.5, 2.5, 2.5, 2.5, 3, 3 };
        private static readonly double[] Tope = { -0.5, 0, 0, 9, 9, 9, 9, 9 };   // fija + ajuste: el grave nunca queda por encima de lo que sale de la B
        private const int VozDe = 12, VozA = 20;                    // 400 a 2 500 Hz: contra esto se mide el tono
        internal static readonly double[] Fabrica = { -12.02, -6.12, -8.38, -8.00, -9.90, -11.52, -14.48, -19.58 };
        private static double[,] inv; private static double[] fijaDb;
        private static readonly object cerrojo = new object();

        private static double P(float db) { return Math.Pow(10.0, db / 10.0); }
        // la octava de cada barra (su tercio y la mitad de los dos de al lado) contra la voz, en dB
        internal static void Octavas(float[] t, double[] o)
        {
            double v = 0; for (int k = VozDe; k <= VozA; k++) v += P(t[k]);
            v = 10.0 * Math.Log10(Math.Max(1e-30, v));
            for (int i = 0; i < 8; i++) { int k = 4 + 3 * i; o[i] = 10.0 * Math.Log10(Math.Max(1e-30, 0.25 * P(t[k - 1]) + 0.5 * P(t[k]) + 0.25 * P(t[k + 1]))) - v; }
        }
        // LAS BARRAS de una cancion (medios de dB). Sin tercios (sin medir): solo la curva fija
        internal static int[] Barras(float[] tercios, double[] medio, float corteHz)
        {
            int[] r = (int[])Fija.Clone();
            if (tercios == null || tercios.Length < RocolaOsMedidaNueva.Bandas) return r;
            Prepara();
            double[] o = new double[8], m = new double[8], med = medio ?? Fabrica;
            Octavas(tercios, o);
            for (int i = 0; i < 8; i++)
            {
                double d = o[i] - med[i], q = Math.Sign(d) * Math.Max(0, Math.Abs(d) - Quieta[i]);
                double s = Math.Max(-Baja[i], Math.Min(Sube[i], -(q > 0 ? FuerzaBaja[i] : Fuerza) * q));
                if (s > 0) s *= Math.Max(0, Math.Min(1, (Nada + d) / (Nada - Falta)));
                if (s > 0 && corteHz > 100f && EcualizadorDueno.Hz[i + 1] > corteHz / 1.25) s = 0;   // no subir lo que el MP3 no trae
                m[i] = Math.Min(fijaDb[i] + s, Tope[i]);
            }
            for (int i = 0; i < 8; i++)
            {
                double g = 0; for (int j = 0; j < 8; j++) g += inv[i, j] * m[j];
                r[i + 1] = Math.Max(BarraMin, Math.Min(BarraMax, (int)Math.Round(2.0 * g)));
            }
            return r;
        }

        // ---------------------------------------------------------------- DE NOCHE
        internal static readonly double[] NocheHz = { 40, 45, 50, 56, 63, 71, 80, 90, 100, 112, 125, 140, 160, 180, 200, 224, 250, 280 };
        internal const double MargenNocheDb = 0.5;
        // la ganancia de noche no pasa de la de hoy ni la cancion queda mas fuerte que hoy (g, l: con el automatico; gHoy, lHoy: sin el)
        internal static double GananciaNoche(double g, double l, double gHoy, double lHoy) { return Math.Min(g, Math.Min(gHoy, lHoy + gHoy - l)); }
        // hasta donde puede llegar la curva: las barras guardadas y lo que la tecnica 25 le bajaba a esa cancion (lo que le subia no cuenta)
        internal static double[] TechoNoche(int[] suyas, double[] tono25, int tasa)
        {
            double[] h = EcualizadorDueno.Respuesta(suyas, tasa, NocheHz);
            for (int i = 0; i < h.Length; i++) h[i] += (tono25 != null ? Math.Min(0.0, tono25[i]) : 0.0) - MargenNocheDb;
            return h;
        }
        internal static int[] DeNoche(int[] barras, double[] techo, int tasa)
        {
            int[] r = (int[])barras.Clone();
            for (int v = 0; v < 96; v++)
            {
                double[] a = EcualizadorDueno.Respuesta(r, tasa, NocheHz); double peor = 0.02; int donde = -1;
                for (int i = 0; i < NocheHz.Length; i++) if (a[i] - techo[i] > peor) { peor = a[i] - techo[i]; donde = i; }
                if (donde < 0) break;
                int b = NocheHz[donde] < 45 ? 0 : NocheHz[donde] < 89 ? 1 : NocheHz[donde] < 177 ? 2 : 3;
                if (r[b] <= -24) break;
                r[b]--;
            }
            return r;
        }
        // lo que una barra le hace a sus vecinas, al reves, y lo que deja puesto la curva fija
        private static void Prepara()
        {
            lock (cerrojo)
            {
                if (inv != null) return;
                double[,] a = new double[8, 16]; double[] hz = new double[8]; Array.Copy(EcualizadorDueno.Hz, 1, hz, 0, 8);
                for (int j = 0; j < 8; j++)
                {
                    int[] una = new int[EcualizadorDueno.Bandas]; una[j + 1] = 2;
                    double[] c = EcualizadorDueno.Respuesta(una, 44100, hz); for (int i = 0; i < 8; i++) a[i, j] = c[i];
                    a[j, 8 + j] = 1;
                }
                double[] f = new double[8]; for (int i = 0; i < 8; i++) for (int j = 0; j < 8; j++) f[i] += a[i, j] * Fija[j + 1] * 0.5;
                for (int p = 0; p < 8; p++)
                {
                    double e = a[p, p]; for (int k = 0; k < 16; k++) a[p, k] /= e;
                    for (int i = 0; i < 8; i++) if (i != p) { double q = a[i, p]; for (int k = 0; k < 16; k++) a[i, k] -= q * a[p, k]; }
                }
                double[,] r = new double[8, 8]; for (int i = 0; i < 8; i++) for (int j = 0; j < 8; j++) r[i, j] = a[i, 8 + j];
                fijaDb = f; inv = r;
            }
        }
    }

    public partial class Form1
    {
        // LAS BARRAS QUE VAN DE VERDAD en esta receta (medios de dB): las de la memoria que toca (con el automatico, los retoques) mas las de la cancion
        internal static int[] RocolaOsEqBarras(RocolaOsReceta r)
        {
            int[] eq = (int[])(r.Cadena != 'B' ? eqDuenoNormal : RocolaOsEqAuto.Puesto ? RocolaOsEqAuto.Retoques : eqDuenoBillar).Clone();
            if (r.Cadena == 'B' && r.BarrasAuto != null) for (int i = 0; i < eq.Length; i++) eq[i] = EcualizadorDueno.Acota(eq[i] + r.BarrasAuto[i]);
            return eq;
        }
        internal static bool RocolaOsEqAutoDeNoche() { return RocolaOsGolpesDeNoche(DateTime.Now, TimeSpan.FromMinutes(10)) || RocolaOsNocheAhora < 0.999f || RocolaOsNocheQuitaGrave(); }

        // LAS BARRAS de una cancion B (antes que la ganancia). 'ruta': la que suena; 'suya': tu MP3 en la sustitucion (o null); 'anterior': la que
        // suena, si esta entra sin pausa detras (disco continuo: las mismas, para que la union no cambie de tono)
        private int[] RocolaOsAutoBarras(RocolaOsReceta r, string ruta, string suya, int tasaOrig, RocolaOsArmada anterior)
        {
            if (anterior != null && anterior.Ganancia != null && anterior.Receta != null && anterior.Receta.Cadena == 'B' && anterior.Receta.BarrasAuto != null)
                return anterior.Receta.BarrasAuto;
            RocolaOsMedidaNueva m = r.Medida;
            if (m == null && suya != null) m = RocolaOsMedidaTabla.Valida(suya, 'B');
            float[] t = m != null && m.Alg == RocolaOsMedidaNueva.Algoritmo && !m.Muda ? m.Tercios : null;
            int tr; float corte = t != null ? RocolaOsCorteDe(r, suya ?? ruta, tasaOrig, out tr) : 0f;
            int[] b = RocolaOsEqAuto.Barras(t, t != null ? RocolaOsEqAuto.Meta(true) : null, corte);
            if (!RocolaOsEqAutoDeNoche()) return b;
            float[] tono = RocolaOsTecnicas.TonoNuevo ? RocolaOsTonoPedidoNuevo(suya ?? ruta) : null;
            double[] tc = tono != null ? TonoParejoRespuesta(TonoParejoGanancias(tono, r.Tasa), r.Tasa, RocolaOsEqAuto.NocheHz) : null;
            return RocolaOsEqAuto.DeNoche(b, RocolaOsEqAuto.TechoNoche(eqDuenoBillar, tc, r.Tasa), r.Tasa);
        }

        // LA GANANCIA DE HOY (sin el automatico) de la misma cancion, y la sonoridad con que salio: para el tope de noche
        private double RocolaOsAutoHoy(RocolaOsReceta hoy, Track t, Track original, bool sombra, RocolaOsArmada anterior)
        {
            string carpeta = rocolaOsRachaCarpeta; bool disco = rocolaOsRachaDisco;
            bool? antes = RocolaOsEqAuto.Forzado;
            try
            {
                RocolaOsEqAuto.Forzado = false;
                hoy.BarrasAuto = null;
                if (RocolaOsTecnicas.TonoNuevo) { hoy.TonoEnteroDb = RocolaOsTonoPedidoNuevo(sombra ? original.Path : t.Path); hoy.TonoDb = RocolaOsGrave.SinGrave(hoy.TonoEnteroDb); }
                return RocolaOsGananciaNueva(hoy, t, original, sombra, anterior);
            }
            finally { RocolaOsEqAuto.Forzado = antes; rocolaOsRachaCarpeta = carpeta; rocolaOsRachaDisco = disco; }
        }
        // LA GANANCIA de una cancion con el automatico: la suya y, de noche, sin pasar de la de hoy. 'r' ya trae sus barras
        private double RocolaOsAutoGanancia(RocolaOsReceta r, Track t, Track original, bool sombra, RocolaOsArmada anterior)
        {
            RocolaOsReceta hoy = r.BarrasAuto != null && RocolaOsEqAutoDeNoche() ? r.Clon() : null;
            double g = RocolaOsGananciaNueva(r, t, original, sombra, anterior);
            if (hoy == null) return g;
            double gh = RocolaOsAutoHoy(hoy, t, original, sombra, anterior);
            if (double.IsNaN(r.LDb) || double.IsNaN(hoy.LDb)) return Math.Min(g, gh);
            return RocolaOsEqAuto.GananciaNoche(g, r.LDb, gh, hoy.LDb);
        }

        // AL MOMENTO: el dueno prende o apaga el interruptor con una cancion armada (la que suena y la preparada)
        internal void RocolaOsEqAutoCambio()
        {
            try
            {
                RocolaOsRehazArmada(cadenaSonando);
                RocolaOsRehazArmada(cadenaPreparada);
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsCadenasNuevas.Nombre, "el ecualizador automatico al momento", ex); }
            RocolaOsVivo.Cambio();   // (los tramos del tono parejo y del grave se rehacen solos, con su paso de 0,3 s)
        }
        private void RocolaOsRehazArmada(CadenaCancion c)
        {
            RocolaOsArmada arm = RocolaOsArmadaDe(c);
            if (arm == null || arm.EqDueno == null || arm.Ganancia == null || arm.Receta.Cadena != 'B' || c.Cancion == null) return;
            Track t = c.Cancion, original = arm.Original ?? t;
            bool sombra = arm.Sombra;
            RocolaOsReceta r = arm.Receta.Clon();
            r.Como = ""; r.TechoDb = double.NaN; r.LDb = double.NaN; r.PicoRealDb = double.NaN; r.GolpesDb = 0;
            r.TonoDb = null; r.TonoEnteroDb = null;
            r.BarrasAuto = RocolaOsEqAuto.Puesto ? RocolaOsAutoBarras(r, t.Path, sombra ? original.Path : null, c.Lector.WaveFormat.SampleRate, null) : null;
            if (r.BarrasAuto == null && RocolaOsTecnicas.TonoNuevo)
            {
                r.TonoEnteroDb = RocolaOsTonoPedidoNuevo(sombra ? original.Path : t.Path); r.TonoDb = RocolaOsGrave.SinGrave(r.TonoEnteroDb);
            }
            string carpeta = rocolaOsRachaCarpeta; bool disco = rocolaOsRachaDisco;
            try { r.GananciaDb = RocolaOsAutoGanancia(r, t, original, sombra || arm.Copia, null); }
            finally { rocolaOsRachaCarpeta = carpeta; rocolaOsRachaDisco = disco; }
            arm.Ganancia.PonAuto(r.GananciaDb, r.GolpesDb);
            arm.EqDueno.PonAuto(r.BarrasAuto, r.TpAntesEqDb, r.DtpOtrosDb, r.PicosEq, r.PicoRealDb);
            arm.Receta = r;
            RocolaOsCadenasNuevas.Apunta("ecualizador automatico " + (r.BarrasAuto != null ? "encendido" : "apagado") + " en «" + System.IO.Path.GetFileName(original.Path) + "»: ganancia " + RocolaOsD1(r.GananciaDb) + " dB"
                + (r.BarrasAuto != null ? "; barras " + RocolaOsEqAuto.TextoMedios(r.BarrasAuto) : ""));
        }
    }
}
