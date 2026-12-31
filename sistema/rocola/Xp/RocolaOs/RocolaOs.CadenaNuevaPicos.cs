// CUANTO SUBE EL PICO REAL CON EL ECUALIZADOR DEL DUENO (cadena de sonido nueva; arreglo a1 del 28-11-2026, CADENA_NUEVA_A.md «Arreglos»).
// La ganancia de la cadena nueva es fija y no hay limitador: el pico real de lo que sale (TP') se estima antes de sonar. Hasta el 28-11-2026 se
// le sumaba a lo medido LO MAXIMO que sube la curva del dueno: con +6 dB en 63 Hz, 6 dB de pico en un bolero (al que de verdad le sube 0,14) y en
// un master aplastado (5,85): las dinamicas quedaban hasta 6 dB mas bajas. Y lo maximo tampoco es una cota: con dos bandas vecinas subidas, el
// pico de un master aplastado sube MAS que la curva (+4 en 31 y +4 en 63: la curva sube 4,2 y el pico 4,5).
// AHORA, dos cotas y la menor:
//   1) LA DE LAS SONDAS (con la medida de la cancion): la curva del dueno es la cascada de sus diez bandas; lo que una banda le SUMA a la musica
//      al subirla G veces (en amplitud) es (G - 1) por lo que deja pasar su sonda (RocolaOsSondasEq: el limite de (H - 1) / (G - 1) cuando la
//      subida tiende a 0, que es la sonda mas ancha: con mas subida la banda se estrecha y pasa menos), asi que, por la desigualdad del
//      triangulo, TP' <= TP + suma (G_b - 1) * P_b, con P_b el pico de la sonda b medido en la cancion entera (RocolaOsMedidor). Un bolero sin
//      graves tiene P_63 pequeno: casi no sube; un master aplastado lo tiene casi en el pico: sube casi todo.
//   2) LA DE LA RESPUESTA AL IMPULSO de la curva entera: |y| <= suma |h| * |x| (tambien entre muestras): rigurosa para cualquier cancion, y
//      cubre la fase de las bandas vecinas (donde lo maximo de la curva se quedaba corto).
//   3) Y LO MAXIMO DE LA CURVA CON 1,5 dB DE MARGEN (MargenMaximoDb): con una curva ancha (todo subido) la 1 y la 2 se pasan de largo (la 1 suma
//      las diez bandas; la 2, la fase de los estantes); lo mas que el pico paso a lo maximo de la curva en lo medido fue 0,9 dB.
// Sin la medida de la cancion (Spotify la primera vez, una sin medir, o medida antes del 28-11-2026 sin las sondas): los picos de las sondas
// TIPICOS de la biblioteca (la mediana de lo medido, relativo a su pico real) en la cota 1; sin nada medido, la 2 sola.
// Lo mismo para la sonoridad sin espectro: el espectro TIPICO de la biblioteca (la mediana de los tercios medidos), y sin nada medido el de un
// ruido rosa (lo mismo en cada tercio), nunca lo maximo de la curva.
// Si el dueno mueve el ecualizador mientras suena una cancion, la pieza del EQ vuelve a estimar con lo suyo y, si con la curva nueva el pico
// pasaria el techo, la ganancia de esa cancion baja lo que haga falta (RocolaOsGananciaPieza.TopeLin; nunca sube de su ganancia fija): bajar lo que
// el dueno sube es accion del dueno.
using System;
using System.Collections.Generic;
using System.Threading;

namespace Rocola
{
    // LAS SONDAS de las diez bandas del ecualizador del dueno (EcualizadorDueno.Hz; las campanas de Q 1,41 y los estantes de Q 0,7071), en
    // biquads normalizados (b0 b1 b2 a1 a2). Campana: el paso banda de Q 1,41 con 0 dB en el centro (H - 1 de la campana RBJ, por (G - 1), cuando G
    // tiende a 1). Estante de graves: (1 + s / (2Q)) / (s^2 + s/Q + 1) (1 en la continua, el mismo limite); el de agudos, su espejo (1 arriba).
    // Por bilineal con la frecuencia del centro conservada.
    internal static class RocolaOsSondasEq
    {
        internal static void Coef(int banda, int tasa, double[] c, int o)
        {
            double w0 = 2.0 * Math.PI * EcualizadorDueno.Hz[banda] / tasa;
            if (banda > 0 && banda < EcualizadorDueno.Bandas - 1)
            {
                double al = Math.Sin(w0) / (2.0 * EcualizadorDueno.Q), a0 = 1.0 + al;
                c[o] = al / a0; c[o + 1] = 0.0; c[o + 2] = -al / a0; c[o + 3] = -2.0 * Math.Cos(w0) / a0; c[o + 4] = (1.0 - al) / a0;
                return;
            }
            double q = EcualizadorDueno.QEstante, K = 1.0 / Math.Tan(w0 / 2.0), h = 1.0 / (2.0 * q);
            double d0 = K * K + K / q + 1.0, d1 = 2.0 - 2.0 * K * K, d2 = K * K - K / q + 1.0;
            double n0, n1, n2;
            if (banda == 0) { n0 = 1.0 + h * K; n1 = 2.0; n2 = 1.0 - h * K; }
            else { n0 = K * K + h * K; n1 = -2.0 * K * K; n2 = K * K - h * K; }
            c[o] = n0 / d0; c[o + 1] = n1 / d0; c[o + 2] = n2 / d0; c[o + 3] = d1 / d0; c[o + 4] = d2 / d0;
        }
    }

    internal static class RocolaOsPicosEq
    {
        // el pico de muestra de una sonda de 8 y 16 kHz puede quedar debajo de su pico entre muestras: un margen para esas dos
        internal static readonly double[] MargenSonda = { 1, 1, 1, 1, 1, 1, 1, 1, 1.1, 1.25 };
        // lo maximo que sube la curva no es una cota (ver arriba), pero con este margen si lo fue en todo lo medido (la que mas, 0,9 dB): con las
        // curvas anchas (todo subido) las dos cotas se pasan de largo y esta es la que manda
        internal const double MargenMaximoDb = 1.5;

        // LA SUMA DE |h| de la curva del dueno (sin preganancia), con su respuesta al impulso (hasta que la cola ya no suma, o 2 s). 1 sin curva.
        internal static double L1(int[] medios, int tasa)
        {
            int nb = 0;
            double[] c = new double[EcualizadorDueno.Bandas * 5];
            int[] cuales = new int[EcualizadorDueno.Bandas];
            for (int b = 0; b < EcualizadorDueno.Bandas; b++)
            {
                int m = medios != null && b < medios.Length ? EcualizadorDueno.Acota(medios[b]) : 0;
                if (m == 0 || !EcualizadorDueno.Vale(b, tasa)) continue;
                EcualizadorDueno.Coef(b, m * 0.5, tasa, c, nb * 5); cuales[nb++] = b;
            }
            if (nb == 0) return 1.0;
            double[] st = new double[nb * 4];
            double suma = 0, cola = 0; int tope = 2 * Math.Max(8000, tasa);
            for (int n = 0; n < tope; n++)
            {
                double v = n == 0 ? 1.0 : 0.0;
                for (int k = 0; k < nb; k++)
                {
                    int o = k * 5, e = k * 4;
                    double y = c[o] * v + c[o + 1] * st[e] + c[o + 2] * st[e + 1] - c[o + 3] * st[e + 2] - c[o + 4] * st[e + 3];
                    st[e + 1] = st[e]; st[e] = v; st[e + 3] = st[e + 2]; st[e + 2] = y;
                    v = y;
                }
                double a = Math.Abs(v); suma += a; cola += a;
                if ((n & 1023) == 1023) { if (n > 4096 && cola < 1e-9 * suma) break; cola = 0; }
            }
            return Math.Max(1.0, suma);
        }

        // LO QUE SOLO DEPENDE DE LA CURVA Y LA FRECUENCIA (L1 y la preganancia): las ultimas ocho, tal cual salieron. La cuenta de un disco las pedia dos
        // veces por cada pista (15 000 muestras por 10 filtros). Se publica entera de una vez (la leen tambien otros hilos, sin cerrojo).
        private sealed class CurvaContada { internal int[] M; internal int Tasa; internal double L1, Pre; }
        private static readonly CurvaContada[] curvas = new CurvaContada[8];
        private static int curvaSig;
        private static void L1Pre(int[] medios, int tasa, out double l1, out double pre)
        {
            for (int i = 0; i < curvas.Length; i++)
            {
                CurvaContada c = System.Threading.Volatile.Read(ref curvas[i]);
                if (c != null && c.Tasa == tasa && c.M.AsSpan().SequenceEqual(medios)) { l1 = c.L1; pre = c.Pre; return; }
            }
            int[] copia = medios == null ? new int[0] : (int[])medios.Clone();
            l1 = L1(copia, tasa); pre = EcualizadorDueno.PreganDb(copia, tasa);
            System.Threading.Volatile.Write(ref curvas[(System.Threading.Interlocked.Increment(ref curvaSig) & 0x7fffffff) % curvas.Length], new CurvaContada { M = copia, Tasa = tasa, L1 = l1, Pre = pre });
        }

        // CUANTO SUBE (dB, 0 o mas) EL PICO REAL de una cancion con pico real tpDb con la curva 'medios' (medios de dB). 'picos': los de sus sondas
        // (dBFS, medidos con su pico real tpDb) o null; 'tipicos': los de la biblioteca, relativos a su pico real (dB), o null. Puro.
        internal static double SubeDb(int[] medios, int tasa, double tpDb, float[] picos, float[] tipicos)
        {
            bool sube = false;
            if (medios != null) for (int b = 0; b < EcualizadorDueno.Bandas && b < medios.Length; b++) if (medios[b] > 0 && EcualizadorDueno.Vale(b, tasa)) { sube = true; break; }
            if (!sube) return 0.0;   // (solo bajar: como hasta hoy, no se le suma nada)
            double l1, pre; L1Pre(medios, tasa, out l1, out pre); l1 = Math.Min(20.0 * Math.Log10(l1), -pre + MargenMaximoDb);
            double t = Math.Pow(10.0, tpDb / 20.0);
            bool conPicos = picos != null && picos.Length >= EcualizadorDueno.Bandas, conTipicos = !conPicos && tipicos != null && tipicos.Length >= EcualizadorDueno.Bandas;
            if (!(t > 0) || (!conPicos && !conTipicos)) return Math.Max(0.0, l1);
            double s = t;
            for (int b = 0; b < EcualizadorDueno.Bandas && b < medios.Length; b++)
            {
                int m = EcualizadorDueno.Acota(medios[b]);
                if (m <= 0 || !EcualizadorDueno.Vale(b, tasa)) continue;
                double p = conPicos ? Math.Pow(10.0, picos[b] / 20.0) : t * Math.Pow(10.0, tipicos[b] / 20.0);
                s += (Math.Pow(10.0, m * 0.5 / 20.0) - 1.0) * p * MargenSonda[b];
            }
            double cota = 20.0 * Math.Log10(s / t);
            return Math.Max(0.0, Math.Min(cota, l1));
        }

        // LO TIPICO DE LA BIBLIOTECA con esa cadena: la mediana de los tercios (dB, relativos al total) y de los picos de las sondas relativos al
        // pico real de cada cancion (dB). null si no hay medidas (con 3 o mas). Se rehace cuando cambia la tabla (como mucho cada 30 s).
        // (la 59, rendimiento) LA PRIMERA VEZ se calcula ahi mismo; despues la pantalla usa SIEMPRE la ultima hecha y la nueva se cuenta en un
        // hilo de fondo (la mediana de miles de medidas no se mueve de forma que se oiga, y antes el tiron caia al armar la cancion).
        private sealed class Res { internal float[] Tercios, Picos; internal bool Parcial; }   // (Parcial: contada antes de acabar de leer la tabla)
        private sealed class Tip { internal int Version = -1, Calculando; internal long Ms; internal Res R; internal RocolaOsMedidaNueva[] RefT = new RocolaOsMedidaNueva[0], RefP = new RocolaOsMedidaNueva[0]; internal float[] Col = new float[0]; internal volatile int N; }
        private static readonly Tip[] tipicos = { new Tip(), new Tip() };
        internal const int TipicoMinimo = 3;
        internal static int Medidas(char cadena) { return tipicos[cadena == 'B' ? 1 : 0].N; }   // (la 59) cuantas entraron en la ultima cuenta
        internal static object NuevoEstadoParaPrueba() { return new Tip(); }
        internal static bool CalculandoParaPrueba(object estado) { return Volatile.Read(ref ((Tip)estado).Calculando) != 0; }
        internal static void Tipico(char cadena, out float[] tercios, out float[] picos)
        {
            TipicoDe(tipicos[cadena == 'B' ? 1 : 0], RocolaOsMedidaTabla.Todas(cadena), Volatile.Read(ref RocolaOsMedidaTabla.Version), Environment.TickCount64, RocolaOsMedidaTabla.Cargada, out tercios, out picos);
        }
        internal static void OlvidaParaPrueba(char cadena) { Tip t = tipicos[cadena == 'B' ? 1 : 0]; lock (t) Volatile.Write(ref t.R, null); }
        // (la 59) la primera cuenta, hecha por quien leyo la tabla y SIN el cerrojo (el va en nice 19): si nadie la pidio aun, queda puesta; si ya hay una entera, nada
        internal static void Adelanta(char cadena)
        {
            Tip t = tipicos[cadena == 'B' ? 1 : 0];
            Res r = Volatile.Read(ref t.R);
            if (r != null && !r.Parcial) return;
            int v = Volatile.Read(ref RocolaOsMedidaTabla.Version);
            float[] ct, cp; Tip mio = new Tip();
            Calcula(RocolaOsMedidaTabla.Todas(cadena), mio, out ct, out cp);
            lock (t)
            {
                r = Volatile.Read(ref t.R);
                if (r != null && !r.Parcial) return;
                Volatile.Write(ref t.R, new Res { Tercios = ct, Picos = cp }); t.Version = v; t.Ms = Environment.TickCount64; t.N = mio.N;
            }
        }
        // (con lo que se le da: la prueba --prueba-picos-tipico le pone una tabla lenta)
        internal static void TipicoDe(object estado, IEnumerable<RocolaOsMedidaNueva> todas, int v, long ahora, bool cargada, out float[] tercios, out float[] picos)
        {
            Tip t = (Tip)estado;
            lock (t)   // (solo entre quienes piden: el hilo de fondo no lo toma, va en nice 19 y la pantalla se quedaria esperandolo)
            {
                Res r = Volatile.Read(ref t.R);
                if (r == null || (r.Parcial && cargada && Volatile.Read(ref t.Calculando) == 0))
                {
                    float[] ct, cp;
                    Calcula(todas, t, out ct, out cp);
                    r = new Res { Tercios = ct, Picos = cp, Parcial = !cargada };
                    Volatile.Write(ref t.R, r); t.Version = v; t.Ms = ahora;
                }
                else if (t.Version != v && ahora - t.Ms >= 30000 && Interlocked.CompareExchange(ref t.Calculando, 1, 0) == 0)
                {
                    t.Version = v; t.Ms = ahora;
                    RocolaOs.Hilo("cadena-nueva-tipico", delegate
                    {
                        try
                        {
                            float[] ct, cp;
                            RocolaOsCuentasParejas.Empieza();   // (duo-picos: poco a poco)
                            Calcula(todas, t, out ct, out cp);
                            Volatile.Write(ref t.R, new Res { Tercios = ct, Picos = cp, Parcial = !cargada });
                        }
                        catch (Exception ex)
                        {
                            Interlocked.Exchange(ref t.Ms, Environment.TickCount64 + 30000); t.Version = -2;   // (si truena, un minuto de espera)
                            RocolaOs.Falla(RocolaOsCadenasNuevas.Nombre, "calcular lo tipico de la biblioteca", ex);
                        }
                        finally { Volatile.Write(ref t.Calculando, 0); }
                    });
                }
                tercios = r.Tercios; picos = r.Picos;
            }
        }
        // (la 55, SONIDO2) LA MISMA MEDIANA SIN ORDENAR NI RESERVAR LISTAS: antes, 40 List<float> (30 tercios y 10 picos) llenas con TODA la biblioteca medida y ordenadas en cada
        // rehecha (con 118 000 medidas, ~36 MB de monton grande y cientos de ms en el A4). Ahora una pasada por la tabla que guarda las medidas validas en dos arreglos de
        // referencias que se reusan, y por cada banda UNA columna reusada y una seleccion del elemento del medio (o los dos, si son pares). Los mismos numeros bit a bit
        // (la prueba --prueba-picos-tipico lo comprueba contra el codigo de antes, que se queda ahi copiado).
        internal static void Calcula(IEnumerable<RocolaOsMedidaNueva> todas, object estado, out float[] tercios, out float[] picos)
        {
            Tip t = estado as Tip ?? new Tip();
            int nT = 0, nP = 0, vistas = 0;
            foreach (RocolaOsMedidaNueva m in todas)
            {
                RocolaOsCuentasParejas.Respira(++vistas);
                if (m.Tercios != null && m.Tercios.Length == RocolaOsMedidaNueva.Bandas) { if (nT == t.RefT.Length) Array.Resize(ref t.RefT, Math.Max(1024, nT * 2)); t.RefT[nT++] = m; }
                if (m.PicosEq != null && m.PicosEq.Length == EcualizadorDueno.Bandas && m.TpDb > -150) { if (nP == t.RefP.Length) Array.Resize(ref t.RefP, Math.Max(1024, nP * 2)); t.RefP[nP++] = m; }
            }
            t.N = nT;
            int cap = Math.Max(nT, nP);
            if (t.Col.Length < cap) t.Col = new float[Math.Max(1024, cap + (cap >> 3))];
            tercios = null; picos = null;
            if (nT >= TipicoMinimo)
            {
                float[] r = new float[RocolaOsMedidaNueva.Bandas];
                for (int b = 0; b < r.Length; b++) { for (int i = 0; i < nT; i++) t.Col[i] = t.RefT[i].Tercios[b]; RocolaOsCuentasParejas.Respira(); r[b] = Mediana(t.Col, nT); RocolaOsCuentasParejas.Respira(); }
                tercios = r;
            }
            if (nP >= TipicoMinimo)
            {
                float[] r = new float[EcualizadorDueno.Bandas];
                for (int b = 0; b < r.Length; b++) { for (int i = 0; i < nP; i++) { RocolaOsMedidaNueva m = t.RefP[i]; t.Col[i] = (float)(m.PicosEq[b] - m.TpDb); } RocolaOsCuentasParejas.Respira(); r[b] = Mediana(t.Col, nP); RocolaOsCuentasParejas.Respira(); }
                picos = r;
            }
            Array.Clear(t.RefT, 0, nT); Array.Clear(t.RefP, 0, nP);   // (que no retengan medidas que la tabla ya solto)
        }
        // la mediana de los n primeros de x (x se desordena): lo mismo que ordenar y tomar x[n/2] (o 0,5f * (x[n/2-1] + x[n/2]) si n es par). Lo que ordenaba List.Sort (NaN primero, luego <)
        // es el orden de float.CompareTo; dos numeros que ahi empatan son el mismo numero salvo +0/-0 y NaN con distinta carga: si lo elegido es uno de esos (cero o NaN), se hace como
        // antes (ordenar el trozo) y se toma el puesto.
        private static float Mediana(float[] x, int n)
        {
            int k = n / 2;
            float hi = SeleccionaF(x, n, k);
            if (n % 2 == 1) { if (hi == 0f || float.IsNaN(hi)) { Array.Sort(x, 0, n); hi = x[k]; } return hi; }
            // par: lo de la izquierda de k quedo <= x[k]; el de al lado es el mayor de ellos
            float lo = x[0];
            for (int i = 1; i < k; i++) if (x[i].CompareTo(lo) > 0) lo = x[i];
            if (hi == 0f || float.IsNaN(hi) || lo == 0f || float.IsNaN(lo)) { Array.Sort(x, 0, n); lo = x[k - 1]; hi = x[k]; }
            return 0.5f * (lo + hi);
        }
        private static float SeleccionaF(float[] a, int n, int k)
        {
            int lo = 0, hi = n - 1, vueltas = 0;
            while (lo < hi)
            {
                if (++vueltas > 64) { Array.Sort(a, lo, hi - lo + 1); return a[k]; }
                int m = lo + ((hi - lo) >> 1);
                float x = a[lo], y = a[m], z = a[hi], piv;
                if (x.CompareTo(y) < 0) piv = y.CompareTo(z) < 0 ? y : (x.CompareTo(z) < 0 ? z : x);
                else piv = x.CompareTo(z) < 0 ? x : (y.CompareTo(z) < 0 ? z : y);
                int lt = lo, i = lo, gt = hi;
                while (i <= gt)
                {
                    int cmp = a[i].CompareTo(piv);
                    if (cmp < 0) { float tmp = a[lt]; a[lt] = a[i]; a[i] = tmp; lt++; i++; }
                    else if (cmp > 0) { float tmp = a[gt]; a[gt] = a[i]; a[i] = tmp; gt--; }
                    else i++;
                }
                if (k < lt) hi = lt - 1;
                else if (k > gt) lo = gt + 1;
                else return a[k];
            }
            return a[k];
        }
        // el espectro de un ruido rosa en tercios (lo mismo en cada uno), relativo al total: lo ultimo sin nada medido
        internal static readonly float[] Rosa = RosaDe();
        private static float[] RosaDe() { float[] r = new float[RocolaOsMedidaNueva.Bandas]; for (int b = 0; b < r.Length; b++) r[b] = (float)(-10.0 * Math.Log10(r.Length)); return r; }
    }
}
