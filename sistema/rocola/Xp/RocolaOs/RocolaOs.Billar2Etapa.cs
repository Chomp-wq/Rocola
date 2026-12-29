// ROCOLA OS (la cadena nueva del billar, B; CADENA_NUEVA.md §3, CADENA_NUEVA_B.md): EL TRAMO B, una sola etapa (ISampleProvider de NAudio 3)
// con las piezas del billar en su orden: MONO COMPLETO -> PASO ALTO (y el corte de noche) -> LA CURVA DEL BILLAR -> [BAJO VIRTUAL]. Lo que entra
// es lo que dejan los arreglos fijos de la medida (el canal mudo copiado, la continua, el zumbido); lo que sale va al ecualizador del dueno
// (memoria del billar) y a la ganancia de la cancion (las dos del marco, RocolaOs.CadenaNueva*.cs). Nada aqui sigue a la senal: la etapa entera
// es LINEAL E INVARIANTE salvo el bajo virtual, que es homogeneo de grado 1 (RocolaOs.Billar2Bajo.cs): con la musica a·x sale a·salida.
//
// EL MONO: m = (L + s·R) / 2 a los dos canales, con s = -1 si la medida dijo que un canal viene al reves (voltear: CADENA_NUEVA_B.md §1, por
// que la ley de -6 dB). Desde ahi todo es UN canal: la mitad de trabajo, y lo que sale es el mismo en L y R (bit a bit).
// EL PASO ALTO Y LA CURVA: un solo FIR de fase lineal (RocolaOsBillar2Diseno), por FFT de N con solapar y guardar: la ventana tiene los cuadros
// [p - K, p + B + K) y salen los B de en medio, [p, p + B). LEE POR DELANTE: lo que sale va en su sitio (sin retardo, como el grave en mono de
// hoy); la primera lectura pide B + K cuadros (unos 136 ms a 80 Hz y 44,1 kHz).
// LA NOCHE: si el corte de noche es mayor que el paso alto, el diseno trae el filtro de noche (el mismo con el paso alto en el corte de noche) y
// se sale (1 - m)·dia + m·noche, con m = la mezcla que pone el modo noche (GraveMono.NocheMezcla: 0 de dia, 1 con la noche entera; su bajada de
// una hora), leida una vez por bloque y llevada en linea recta de un bloque al otro (sin escalones). Con m en 0 o 1 una sola FFT inversa.
// EL BAJO VIRTUAL POR BANDAS (si va; RocolaOs.Billar2Bajo.cs): de la misma FFT del bloque sale la senal analitica de cada banda de 1/3 de
// octava de lo que el paso alto quita, a la tasa baja; sus armonicos exactos (homogeneos de grado 1), los filtros de despues y la mezcla vuelven
// al espectro del bloque ANTES de la inversa: la misma inversa del paso alto y la curva los trae a la tasa entera (ninguna inversa mas).
//
// DISCO CONTINUO (Sigue): la pista siguiente del mismo disco, sin fundido, empieza con los ultimos K cuadros de esta en la ventana (el filtro sigue
// donde iba) y con el estado de los filtros del bajo virtual. Un filtro de fase lineal necesita, para sus ultimos K cuadros, los primeros K de la
// que sigue (la mitad de delante del filtro): sin ellos, la cola de esta sale como si despues viniera silencio, y el paso alto deja pasar la mitad
// del grave que quita en esos 50 ms (medido: hasta 5 dB sobre el eficaz de lo que sale, con musica de mucho grave) y la curva le quita a la
// siguiente sus agudos del primer milisegundo (-14 dB: un chasquido).
// EL MODO EXACTO (el de siempre si se llama a Sigue antes de que esta acabe; quien prepara el relevo lo hace al armar la siguiente): al acabar su
// origen, esta lee del origen de la siguiente sus primeros K cuadros (en el hilo del sonido, el mismo que despues lee la siguiente), los usa para
// sus ultimos cuadros y se los PASA a la siguiente, que empieza por ellos sin volverlos a leer. Lo que sale es igual, cuadro a cuadro, que con las
// dos pistas pegadas en una sola (la prueba: 1e-7; el bajo virtual tambien: su rejilla de la tasa baja y su estado siguen). No se hace si la
// siguiente lleva cebado, ya empezo, o es de otro diseno; ExactoAlFinal = false
// lo apaga (por si algo mas leyera la siguiente antes de que suene).
// SI NO (Sigue tarde, o el modo exacto no se pudo): EL EMPALME. Lo que le falto a la ultima de esta en el cuadro -1 es e = suma de h[1 + j]·x[j],
// j = 0..K-1, con x esta pista; los primeros 25 ms de esta salen con -e·(1 - t/25 ms): el salto del cuadro -1 al 0 es el de la musica, sin
// escalon (lo mismo con la senal analitica de cada banda del bajo virtual); la cola de la anterior ya salio como salio. Con fundido, o sin la de antes, se empieza de
// cero (la ventana con silencio delante).
// EL CEBADO (Cebado, lo pone quien arma): cuadros que traen al empezar las etapas de delante que el relevo tira; tras heredar pasan tal cual.
using System;
using System.Threading;

namespace Rocola
{
    internal sealed class RocolaOsBillar2Tramo : IRocolaOsPieza   // (el contrato de las piezas: RocolaOs.CadenaNuevaPieza.cs, CADENA_NUEVA.md §8.1)
    {
        private readonly NAudio.Wave.ISampleProvider src;
        private readonly int canales, tasa;
        private readonly bool pasa;                  // lo que no se puede (mas de dos canales, menos de 8 kHz): tal cual
        internal readonly RocolaOsBillar2Diseno D;
        private readonly bool voltear;
        private readonly Func<double> mezclaNoche;   // null: siempre de dia (la medida de la cancion)
        // (1-12-2026, M4) LOS GRAVES DE NOCHE (dB que baja el modo noche; 0 de dia): lo que suma el bajo virtual se multiplica por 10^(-G/20), leido UNA
        // vez por bloque (~86 ms: con la rampa de una hora el escalon es de milesimas de dB). Null (la medida, de dia, y las pruebas de siempre): nada. El
        // estado del bajo virtual y lo que entrega a sus filtros siguen siendo los sin bajar; solo lo que se SUMA al espectro del bloque se escala.
        private readonly Func<double> gravesNoche;
        internal double BajoNocheFactor { get; private set; } = 1.0;   // el ultimo factor aplicado (para la prueba)
        private readonly RocolaOsBillar2Fft fft;
        private readonly int K, N, B;
        private readonly double[] win, re, im, pr, pi, yd, yn;
        private readonly float[] lee, cola;
        private int colaI, colaN;
        private long leidos, emitidos;
        private bool primero = true, acabo, finHecho, empezo;
        private readonly double[] fin;               // los ultimos K cuadros (en mono) al acabar: para la siguiente del mismo disco
        private volatile RocolaOsBillar2Tramo anterior, siguiente;
        private bool union; private int unionN; private double eD, eB;
        // (55, TEA) LA TECNICA 3, PASAR A MONO SIN CANCELACIONES (RocolaOs.TecnicasMono.cs): null sin ella (la etapa hace exactamente lo de siempre). Con ella, la ventana del
        // LADO (L - R)/2, su FFT y las ganancias por banda que reponen lo que L + R anula; solo se usan para el espectro del mono
        private readonly RocolaOsMonoBandas monoBandas;
        private readonly double[] ws, sre, sim;
        internal double MonoBandasMaxDb { get { return monoBandas != null ? monoBandas.MaxDb : 0.0; } }   // (la prueba)
        private readonly double[] eBr, eBi;          // el empalme de cada banda del bajo virtual (lo que le falto a la ultima de la anterior)
        // (D, 4-12-2026) «ESCUCHAR CON O SIN LA CORRECCION» (RocolaOs.BocinasCelularEscucha.cs): el dueno compara en vivo, con lo que suena, la curva con y
        // sin la correccion del celular. Mientras nadie compara, RocolaOsBocinasEscucha.Objetivo es null y este tramo no hace NADA de esto (los mismos
        // bytes de siempre). Si hay un objetivo (otro diseno del mismo largo: solo cambia la curva), el tramo hace con el lo que hace con la noche: calcula
        // tambien su filtro y pasa de uno a otro en una rampa de 0,3 s (una mezcla lineal de las dos salidas, sin escalon); al llegar, el nuevo es el que sigue.
        // (52, S1) el tramo armado PARA MEDIR no sigue la comparacion «con o sin»: su medida (y la huella de la guardada) es con la curva guardada, no con la candidata
        private readonly bool sigueComparacion = true;
        private RocolaOsBillar2Diseno dAct, dHacia;   // el de ahora y, mientras pasa de uno a otro, el de destino
        private double fadeA;                          // por donde va el paso (0 a 1)
        private double[] yd2, yn2;
        internal const double PasoDisenoSeg = 0.3;
        internal RocolaOsBillar2Diseno DisenoAhora { get { return dAct; } }
        // EL MODO EXACTO: en la de antes, lo que leyo del origen de la siguiente (intercalado, tal cual) y en mono (para su ventana); en la siguiente,
        // eso mismo pendiente de entregar como lo primero de su origen
        internal bool ExactoAlFinal = true;
        // (27-11-2026) la preparada que XP retira sin empezar (SiguienteConElInterruptor, «saltar los silencios» en los ultimos 12 s) suelta su lector
        // en el hilo de la pantalla: la anterior no debe estar leyendo su origen en ese momento. Retira y la lectura del adelanto van bajo este candado
        // (el de la siguiente): o el adelanto ya se leyo entero, o ya no se lee. Lo llama RocolaOsCadenaNuevaNoSigue (gancho g463) antes del Dispose.
        private readonly object candadoOrigen = new object();
        internal void Retira() { lock (candadoOrigen) ExactoAlFinal = false; }
        private float[] adelanto; private int adelantoN; private bool adelantoAcabo, adelantoVisto;
        private double[] adelantoMono; private int adelantoMonoN;
        private volatile RocolaOsBillar2Tramo adelantoPara;
        private float[] pendiente; private int pendI, pendN; private bool pendAcabo;
        internal bool Exacto { get; private set; }
        private double mAntes = -1.0, mFin;          // la mezcla de noche del bloque anterior (-1: aun no) y la del ultimo cuadro
        private readonly RocolaOsBillar2Bajo.Estado bajo;   // el bajo virtual por bandas (null sin el)
        internal int Cebado;                         // (lo pone quien arma, antes de la primera lectura)
        private int cebadoPorPasar;
        internal long Bloques;                       // (para la vista y las pruebas)
        internal bool Heredo { get; private set; }
        internal double EmpalmeDia { get { return eD; } }
        internal double EmpalmeBajo { get { return eB; } }

        internal RocolaOsBillar2Tramo(NAudio.Wave.ISampleProvider s, RocolaOsBillar2Diseno d, bool voltearDerecho, Func<double> mezcla, Func<double> gravesDeNoche = null, bool sigueLaComparacion = true)
        {
            src = s; gravesNoche = d != null && d.NocheRel != null ? null : gravesDeNoche; sigueComparacion = sigueLaComparacion;   // (55, NA) con la cuna el bajo virtual de noche sigue a la cuna (Producto), no a los graves del estante
            canales = s.WaveFormat.Channels; tasa = s.WaveFormat.SampleRate;
            pasa = d == null || d.Tasa != tasa || (canales != 1 && canales != 2) || tasa < 8000;
            D = d; dAct = d; voltear = voltearDerecho && canales == 2; mezclaNoche = d != null && d.Noche != null ? mezcla : null;
            if (pasa) return;
            K = d.K; N = d.N; B = d.B;
            fft = RocolaOsBillar2Fft.DeLaMesa(N);   // (la 65, RocolaOs.MedidaMesa65.cs: fuera de la medida de fondo es «new», como siempre)
            win = RocolaOsMesaMedida.D(N); re = RocolaOsMesaMedida.D(N / 2 + 1); im = RocolaOsMesaMedida.D(N / 2 + 1); pr = RocolaOsMesaMedida.D(N / 2 + 1); pi = RocolaOsMesaMedida.D(N / 2 + 1);
            yd = RocolaOsMesaMedida.D(N);
            if (d.Noche != null) yn = RocolaOsMesaMedida.D(N);
            if (d.Bajo != null) { bajo = new RocolaOsBillar2Bajo.Estado(d.Bajo); eBr = new double[d.Bajo.Bandas]; eBi = new double[d.Bajo.Bandas]; }
            if (d.MonoBandas && canales == 2) { monoBandas = new RocolaOsMonoBandas(tasa, N); ws = new double[N]; sre = new double[N / 2 + 1]; sim = new double[N / 2 + 1]; }   // (55, TEA)
            lee = RocolaOsMesaMedida.F((B + K) * canales);
            cola = RocolaOsMesaMedida.F(B * canales);
            fin = RocolaOsMesaMedida.D(K);
        }

        public NAudio.Wave.WaveFormat WaveFormat { get { return src.WaveFormat; } }

        // LA SIGUIENTE PISTA DEL MISMO DISCO sigue con esta (lo llama quien prepara el relevo, en cualquier hilo; se toma en la primera lectura)
        public void Sigue(IRocolaOsPieza anterior) { Sigue(anterior as RocolaOsBillar2Tramo); }   // (el marco: la misma pieza de la cadena que acaba)
        internal void Sigue(RocolaOsBillar2Tramo previa)
        {
            if (previa == null || object.ReferenceEquals(previa, this)) return;
            anterior = previa;
            previa.siguiente = this;   // (para el modo exacto: si aun no acaba, al acabar lee los primeros K cuadros de esta)
        }

        private void Hereda()
        {
            RocolaOsBillar2Tramo a = anterior; anterior = null;
            if (a == null || a.pasa || pasa || !a.finHecho || !object.ReferenceEquals(a.D, D) || a.canales != canales) return;
            Array.Copy(a.fin, 0, win, 0, K);   // lo de antes del primer cuadro: el final de la anterior
            if (object.ReferenceEquals(a.adelantoPara, this) && a.adelanto != null)
            {   // EL MODO EXACTO: la anterior ya leyo nuestros primeros cuadros (y salio con ellos): empezamos por ellos, sin empalme
                pendiente = a.adelanto; pendI = 0; pendN = a.adelantoN; pendAcabo = a.adelantoAcabo;
                Exacto = true;
            }
            else union = true;
            if (monoBandas != null && a.monoBandas != null) monoBandas.Hereda(a.monoBandas);   // (55, TEA) la ganancia de cada banda sigue la de la pista anterior
            if (bajo != null && a.bajo != null) bajo.HeredaDe(a.bajo, a.leidos);   // (su estado, lo ultimo entregado y la rejilla: la misma, corrida por el largo de la anterior)
            mAntes = a.mFin >= 0 ? a.mFin : -1.0;
            cebadoPorPasar = Math.Max(0, Cebado) * canales;
            Heredo = true;
        }

        System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }   // NAudio 3 (Puente.cs)   // (30-11-2026, rendimiento) el delegado guardado en un campo: sin reservar uno por lectura
        public int Read(float[] buffer, int offset, int count)
        {
            if (count <= 0) return 0;   // (no tomar el relevo hasta la primera lectura de audio)
            if (pasa) return src.Read(buffer, offset, count);
            if (!empezo) { empezo = true; Hereda(); }
            int hechos = 0;
            if (cebadoPorPasar > 0)
            {   // tras la anterior del mismo disco, el cebado pasa tal cual: el filtro sigue justo donde acabo su musica
                int n = src.Read(buffer, offset, Math.Min(count, cebadoPorPasar));
                if (n <= 0) cebadoPorPasar = 0;
                else { cebadoPorPasar -= n; hechos = n; if (cebadoPorPasar > 0) return hechos; }
            }
            while (hechos < count)
            {
                if (colaN == 0 && !Bloque()) break;
                int k = Math.Min(colaN, count - hechos), d = offset + hechos, q = colaI;
                float[] c = cola;
                for (int i = 0; i < k; i++) buffer[d + i] = c[q + i];   // (a mano, como el grave en mono: 'buffer' puede ser una vista)
                colaI += k; colaN -= k; hechos += k;
            }
            return hechos;
        }

        // lee del origen hasta 'cuadros' cuadros enteros (si llega uno partido, se sigue leyendo; al final, medio cuadro se descarta)
        private int LeeCuadros(int cuadros)
        {
            int quiero = cuadros * canales, tiene = 0;
            if (pendN > 0)
            {   // (modo exacto) lo que la anterior ya leyo de nuestro origen va primero
                int k = Math.Min(pendN, quiero);
                Array.Copy(pendiente, pendI, lee, 0, k);
                pendI += k; pendN -= k; tiene = k;
                if (pendN == 0) { pendiente = null; if (pendAcabo) acabo = true; }
            }
            while (tiene < quiero && !acabo)
            {
                int r = src.Read(lee, tiene, quiero - tiene);
                if (r <= 0) { acabo = true; break; }
                tiene += r;
            }
            return tiene / canales;
        }

        // (tecopt) toda la ventana del lado en cero (el -0,0 cuenta como cero)
        private bool LadoCero() { double[] a = ws; for (int f = 0; f < a.Length; f++) if (a[f] != 0.0) return false; return true; }

        // UN BLOQUE: se lee lo que falta de la ventana (el primero, B + K: lee por delante), en mono; la FFT; por el filtro de dia (y el de noche,
        // y la fuente del bajo virtual) y de vuelta; salen los B cuadros de en medio; la ventana avanza B.
        private bool Bloque()
        {
            if (acabo && emitidos >= leidos) return false;
            int desde = primero ? K : 2 * K, quiere = primero ? B + K : B;
            int got = LeeCuadros(quiere);
            double[] w = win;
            float[] l = lee;
            if (canales == 2)
            {
                double s = voltear ? -0.5 : 0.5;
                int f0 = RocolaOsBillar2Vectores.Puede ? RocolaOsBillar2Vectores.Mono(l, w, desde, got, s) : 0;   // (la 60) de dos en dos (RocolaOs.Billar2Vectores.cs)
                for (int f = f0, j = 2 * f0; f < got; f++, j += 2)
                {
                    double v = 0.5 * l[j] + s * l[j + 1];
                    w[desde + f] = double.IsFinite(v) ? v : 0.0;
                }
                if (ws != null)
                {   // (55, TEA) el lado de la misma ventana, (L - R)/2 con el mismo signo del canal (s = -0,5 si un canal viene al reves)
                    for (int f = 0, j = 0; f < got; f++, j += 2)
                    {
                        double v = 0.5 * l[j] - s * l[j + 1];
                        ws[desde + f] = double.IsFinite(v) ? v : 0.0;
                    }
                    for (int f = desde + got; f < N; f++) ws[f] = 0.0;
                }
            }
            else for (int f = 0; f < got; f++) { double v = l[f]; w[desde + f] = double.IsFinite(v) ? v : 0.0; }
            for (int f = desde + got; f < N; f++) w[f] = 0.0;
            bool fuePrimero = primero;
            primero = false;
            long p = emitidos;
            leidos += got;
            if (acabo && !adelantoVisto) { adelantoVisto = true; LeeAdelanto(); }
            if (adelantoMonoN > 0)
            {   // (modo exacto) despues del ultimo cuadro de esta, los primeros de la siguiente: el cuadro n esta en n - p + K
                long b0 = leidos - p + K;
                for (int j = 0; j < adelantoMonoN; j++) { long i = b0 + j; if (i >= N) break; if (i >= 0) w[i] = adelantoMono[j]; }
            }
            if (acabo && !finHecho)
            {   // los ultimos K cuadros de la cancion (en mono), por si la siguiente del mismo disco sigue sin fundido; el cuadro n esta en n - p + K
                finHecho = true;
                for (int k = 0; k < K; k++) { long n = leidos - K + k; long i = n - p + K; fin[k] = i >= 0 && i < N ? w[i] : 0.0; }
            }
            int salen = (int)Math.Min((long)B, leidos - p);
            if (salen <= 0) return false;

            // la mezcla de noche de este bloque (de la del anterior a la de ahora, en linea recta)
            double m1 = 0.0, m0 = 0.0;
            if (mezclaNoche != null)
            {
                double m = 0.0;
                try { m = mezclaNoche(); } catch { }
                m1 = double.IsNaN(m) ? 0.0 : Math.Max(0.0, Math.Min(1.0, m));
                m0 = mAntes < 0 ? m1 : mAntes;
            }
            bool conDia = m0 < 1.0 || m1 < 1.0, conNoche = yn != null && (m0 > 0.0 || m1 > 0.0);
            // (D) lo que el dueno este comparando (null si nadie compara): una sola lectura por bloque
            RocolaOsBillar2Diseno obj = sigueComparacion ? RocolaOsBocinasEscucha.Objetivo : null;
            // (la 68, RocolaOs.Cache68.cs) lo de casi siempre: el espectro en una sola pasada y la salida directa; lo demas, por el camino de siempre
            bool j68 = monoBandas == null && canales == 2 && !(union && fuePrimero) && conDia != conNoche && dHacia == null && obj == null
                && RocolaOsBillar2Vectores.Puede && RocolaOsFft67.Puede(N / 2);
            double nf68 = 1.0;
            if (bajo != null) bajo.SinVuelta68 = j68;
            if (j68) { fft.Ida68(w); if (bajo != null) fft.Separa68(re, im, bajo.Kx); }
            else fft.Adelante(w, 0, re, im);
            if (monoBandas != null)
            {   // (55, TEA) la tecnica 3: lo que L + R anula, repuesto por bandas en el espectro del mono (antes del paso alto, la curva y el bajo virtual)
                // (tecopt, 15-12-2026) si el lado de la ventana es cero (L = R, una mono), su FFT da puros ceros (con o sin signo) y Calcula
                // solo usa sus cuadrados: se ponen en cero sin hacerla y sale lo mismo bit a bit
                if (LadoCero()) { Array.Clear(sre); Array.Clear(sim); }
                else fft.Adelante(ws, 0, sre, sim);
                if (monoBandas.Calcula(re, im, sre, sim)) monoBandas.Aplica(re, im);
            }

            // EL EMPALME con la anterior del mismo disco: lo que le falto en su ultimo cuadro (la mitad de delante del filtro con esta pista)
            if (union && fuePrimero)
            {
                union = false; unionN = Math.Max(1, (int)Math.Round(0.025 * tasa));
                double sd = 0.0, sn = 0.0;
                double[] td = D.TapsDia, tn = D.TapsNoche;
                for (int j = 0; j + 1 <= K; j++)
                {
                    double x = w[K + j];
                    sd += td[j + 1] * x;
                    if (tn != null) sn += tn[j + 1] * x;
                }
                eD = tn != null ? sd + m0 * (sn - sd) : sd;
                if (bajo != null)
                {   // en cada banda (su FIR analitico: g[-1-j] = Hr[1+j] - j·Hi[1+j])
                    RocolaOsBillar2Bajo.Banco bb = D.Bajo;
                    eB = 0.0;
                    for (int b = 0; b < bb.Bandas; b++)
                    {
                        double[] hr = bb.Hr[b], hi = bb.Hi[b];
                        double sr = 0.0, si = 0.0;
                        for (int j = 0; j < bb.Kb; j++) { double x = w[K + j]; sr += hr[j + 1] * x; si -= hi[j + 1] * x; }
                        eBr[b] = sr; eBi[b] = si;
                        eB = Math.Max(eB, Math.Sqrt(sr * sr + si * si));
                    }
                }
            }
            else if (!fuePrimero) unionN = 0;

            // EL BAJO VIRTUAL: de esta misma FFT, a la tasa baja; lo que suma vuelve a este espectro (Ar, Ai) y sale con la inversa de abajo
            if (bajo != null)
            {
                bajo.Bloque(re, im, p, salen, unionN, eBr, eBi);
                if (gravesNoche != null)
                {   // (1-12-2026, M4) de noche el bajo virtual baja lo mismo que los graves: el estante de noche (120 Hz) casi no toca sus armonicos de 100 a 320 Hz
                    double g = 0.0;
                    try { g = gravesNoche(); } catch { }
                    double f = g > 0.0 && g <= 60.0 ? Math.Pow(10.0, -g / 20.0) : 1.0;   // (NaN, negativo o fuera de rango: sin tocar)
                    BajoNocheFactor = f;
                    nf68 = f;
                    if (f != 1.0 && !j68) { double[] ar = bajo.Ar, ai = bajo.Ai; for (int k = 0; k < ar.Length; k++) { ar[k] *= f; ai[k] *= f; } }
                }
            }
            // (D) ¿hay que pasar a otro diseno? (el dueno compara con o sin la correccion del celular; siempre null si nadie compara)
            double fa0 = 0.0, fa1 = 0.0;
            RocolaOsBillar2Diseno hacia = null;
            {
                if (dHacia == null && obj != null && !object.ReferenceEquals(obj, dAct) && obj.Tasa == tasa && obj.K == K && obj.N == N && (obj.Noche != null) == (D.Noche != null) && !(obj.Noche == null && dAct.Noche != null))
                { dHacia = obj; fadeA = 0.0; if (yd2 == null) { yd2 = new double[N]; if (yn != null) yn2 = new double[N]; } }
                if (dHacia != null)
                {
                    hacia = dHacia; fa0 = fadeA;
                    fadeA = Math.Min(1.0, fadeA + (double)salen / (tasa * PasoDisenoSeg)); fa1 = fadeA;
                }
            }
            if (j68)
            {   // (la 68) el filtro (de dia o de noche), la inversa y la salida a la cola
                Final68(conNoche ? dAct.Noche : dAct.Dia, conNoche ? dAct.NocheRel : null, nf68, salen);
                conDia = conNoche = false; hacia = null;
            }
            if (conDia) Producto(dAct.Dia, yd);
            if (conNoche) Producto(dAct.Noche, yn, dAct.NocheRel);
            if (hacia != null)
            {
                if (conDia) Producto(hacia.Dia, yd2);
                if (conNoche) Producto(hacia.Noche, yn2, hacia.NocheRel);
            }

            float[] c = cola;
            double paso = salen > 1 ? (m1 - m0) / salen : 0.0;
            int un = unionN;
            double iu = un > 0 ? 1.0 / un : 0.0;
            int van = j68 ? salen : un == 0 && hacia == null && canales == 2 && (!conNoche || !conDia) && RocolaOsBillar2Vectores.Puede ? RocolaOsBillar2Vectores.Doble(conNoche ? yn : yd, K, c, salen) : 0;   // (la 60) lo de casi siempre
            for (int t = van, q = 2 * van; t < salen; t++)
            {
                int i = K + t;
                double y;
                if (!conNoche) y = yd[i];
                else if (!conDia) y = yn[i];
                else { double m = m0 + paso * t; y = yd[i] + m * (yn[i] - yd[i]); }
                if (hacia != null)
                {   // (D) la mezcla del diseno de ahora con el de destino, en rampa lineal dentro del bloque
                    double y2;
                    if (!conNoche) y2 = yd2[i];
                    else if (!conDia) y2 = yn2[i];
                    else { double m = m0 + paso * t; y2 = yd2[i] + m * (yn2[i] - yd2[i]); }
                    y += (fa0 + (fa1 - fa0) * t / salen) * (y2 - y);
                }
                if (t < un) y -= (1.0 - t * iu) * eD;
                float v = (float)y;
                if (canales == 2) { c[q] = v; c[q + 1] = v; q += 2; } else c[q++] = v;
            }
            mAntes = m1; mFin = m1;
            if (hacia != null && fadeA >= 1.0) { dAct = dHacia; dHacia = null; fadeA = 0.0; }   // (D) llego: el nuevo sigue
            // la ventana avanza un bloque: sus ultimos 2K cuadros pasan al principio
            Array.Copy(w, B, w, 0, 2 * K);
            if (ws != null) Array.Copy(ws, B, ws, 0, 2 * K);   // (55, TEA)
            emitidos += salen; colaI = 0; colaN = salen * canales;
            Bloques++;
            return true;
        }

        // (la 68) lo mismo que Producto y su salida, de una pasada (RocolaOs.Cache68.cs)
        private unsafe void Final68(double[] fil, double[] rel, double nf, int salen)
        {
            RocolaOsBillar2Bajo.Banco bb = bajo != null ? bajo.B68 : null;
            fixed (double* cn = fft.CosN, sn = fft.SinN, pf = fil, yr = bajo != null ? bajo.Yr68 : null, yi = bajo != null ? bajo.Yi68 : null,
                cs = bb != null ? bb.Cs68 : null, uf = bb != null ? bb.Ufac : null, pl = bajo != null ? rel : null, qr = pr, qi = pi)
                fft.Espectro68(pf, yr, yi, bb != null ? bb.M : 1, bajo != null ? bajo.S68 : 0, cs, uf, pl, qr, qi, nf);
            fft.Vuelta68(pr, pi);
            fixed (float* c = cola) fft.Sale68(K, salen, c);
        }

        // EL MODO EXACTO, al acabar el origen de esta: los primeros K cuadros de la siguiente (si ya se sabe cual es y se puede)
        private void LeeAdelanto()
        {
            RocolaOsBillar2Tramo s = siguiente;
            if (s == null || !ExactoAlFinal || !s.ExactoAlFinal || s.pasa || s.empezo || s.Cebado > 0 || !object.ReferenceEquals(s.D, D) || s.canales != canales) return;
            lock (s.candadoOrigen) try
            {
                if (!s.ExactoAlFinal) return;   // (la retiraron mientras tanto: su lector se suelta o ya se solto)
                float[] b = new float[K * canales];
                int tiene = 0; bool fin = false;
                while (tiene < b.Length) { int r = s.src.Read(b, tiene, b.Length - tiene); if (r <= 0) { fin = true; break; } tiene += r; }
                double[] m = new double[K];
                int cuadros = tiene / canales;
                if (canales == 2) { double sg = s.voltear ? -0.5 : 0.5; for (int f = 0; f < cuadros; f++) { double v = 0.5 * b[2 * f] + sg * b[2 * f + 1]; m[f] = double.IsFinite(v) ? v : 0.0; } }
                else for (int f = 0; f < cuadros; f++) { double v = b[f]; m[f] = double.IsFinite(v) ? v : 0.0; }
                adelanto = b; adelantoN = tiene; adelantoAcabo = fin; adelantoMono = m; adelantoMonoN = cuadros;
                adelantoPara = s;
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsBillar2.Nombre, "leer el principio de la pista siguiente", ex); }
        }

        // el espectro del bloque por un filtro (real), con lo que suma el bajo virtual (si va: el mismo en el de dia y en el de noche, asi que la
        // mezcla de los dos lo deja entero), y de vuelta al tiempo
        private void Producto(double[] h, double[] y, double[] rel = null)
        {
            int n = N / 2;
            if (RocolaOsBillar2Vectores.Puede)
            {   // (la 60) de dos en dos, lo mismo (RocolaOs.Billar2Vectores.cs)
                RocolaOsBillar2Vectores.Producto(re, h, bajo != null ? bajo.Ar : null, bajo != null ? rel : null, pr, n);
                RocolaOsBillar2Vectores.Producto(im, h, bajo != null ? bajo.Ai : null, bajo != null ? rel : null, pi, n);
            }
            else if (bajo != null && rel != null)
            {   // (55, NA) la noche con la cuna: el bajo virtual pasa por la cuna (lo mismo que le hace a la musica), banda por banda
                double[] ar = bajo.Ar, ai = bajo.Ai;
                for (int k = 0; k <= n; k++) { double g = h[k], r = rel[k]; pr[k] = re[k] * g + ar[k] * r; pi[k] = im[k] * g + ai[k] * r; }
            }
            else if (bajo == null) for (int k = 0; k <= n; k++) { double g = h[k]; pr[k] = re[k] * g; pi[k] = im[k] * g; }
            else
            {
                double[] ar = bajo.Ar, ai = bajo.Ai;
                for (int k = 0; k <= n; k++) { double g = h[k]; pr[k] = re[k] * g + ar[k]; pi[k] = im[k] * g + ai[k]; }
            }
            fft.Atras(pr, pi, y, 0);
        }
    }
}
