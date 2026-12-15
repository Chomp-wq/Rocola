// ROCOLA OS (la 55, TEA): LA TECNICA 3, PASAR A MONO SIN CANCELACIONES (clave tecnica_mono_bandas, APAGADA de fabrica; solo la cadena B, el modo billar).
//
// EL PROBLEMA: la B hace m = (L + R)/2. Donde L y R estan en contrafase (ecos de la grabacion, coros abiertos, reverberacion ancha, efectos de estereo), la
// suma se anula en parte y esa banda queda baja: la cancion suena «hueca» (en estereo no se notaba porque cada oido oia un canal). En una banda con
// energias PL y PR y correlacion C, la suma queda con (PL + PR + 2C)/4 y lo que se esperaba de dos fuentes sin relacion era (PL + PR)/4.
// LA TECNICA: por bandas de 1/3 de octava (de 125 Hz a 16 kHz), en la MISMA FFT de cada bloque que ya hace la etapa (RocolaOs.Billar2Etapa.cs), se mide la
// energia del centro (L+R)/2 y la del lado (L-R)/2 (una FFT mas por bloque); como PL + PR = 2 (Pm + Ps), lo que se perdio es Pm frente a (Pm + Ps)/2, asi que
// la ganancia de la banda es  g² = (Pm + Ps) / (2 Pm), solo si pasa de 1 (si el centro gana al lado no se toca nada: una cancion mono, L = R, tiene Ps = 0
// y sale IGUAL que sin la tecnica, bit a bit), con tope de +3 dB. Entre los centros de las bandas la ganancia se interpola en dB (curva suave: su respuesta al
// impulso cabe en la guarda K de la FFT) y debajo de 125 Hz sube desde 0 dB en la mitad de la frecuencia del primer centro (el grave, centrado, no se toca).
// NO MUEVE EL VOLUMEN: la ganancia depende solo de la relacion entre los canales (si la musica se multiplica por a, sale a·salida: grado 1, como el bajo
// virtual) y no de cuanto suena; cambia el equilibrio entre bandas hasta +3 dB cuando se anulaban. No hay compresion ni seguimiento del nivel. A SABIENDAS: la
// ganancia sigue la relacion de los canales BLOQUE A BLOQUE (cada ~86 ms) con un cambio maximo de 0,8 dB por bloque (hacia arriba o hacia abajo): no es una
// curva fija por cancion, pero es lenta y no depende del nivel.
// DONDE VA y POR QUE ALLI: despues de la FFT del mono y ANTES del paso alto, la curva del billar y el bajo virtual (que toma de ese mismo espectro lo que el
// paso alto quita): lo que se repone lo ven todas las piezas de despues y el ecualizador del dueno, la ganancia de la cancion y la noche quedan como estan.
// La huella de la B lleva «;mb1» cuando va (la medida de la B cambia: la biblioteca se vuelve a medir una vez, junto con las demas tecnicas).
// DISCO CONTINUO: la ganancia de cada banda sigue con la de la pista anterior; el modo exacto del relevo (los primeros cuadros de la siguiente leidos por la
// anterior) lleva el lado en silencio en esos K cuadros (solo para estimar: sin la tecnica, bit a bit como siempre).
using System;
using System.Collections.Generic;

namespace Rocola
{
    internal sealed class RocolaOsMonoBandas
    {
        internal const double FMin = 125.0, FMax = 16000.0, TopeDb = 3.0, PasoDb = 0.8, Piso = 1e-18, RodillaDb = 0.6, Suaviza = 0.6;
        // el reparto de los bins en bandas (una vez por tasa y largo de FFT)
        private sealed class Mapa
        {
            internal int Bandas; internal double[] Centro;
            internal int[] BandaDe;      // por bin: la banda de energia (-1: ninguna)
            internal int[] I0; internal float[] T;   // por bin: entre que centros va la interpolacion (I0 = -1: sube desde 0 dB hasta el primer centro)
            internal int Desde, Hasta;   // los bins que cuentan (el resto: ganancia 1)
        }
        private static readonly Dictionary<long, Mapa> mapas = new Dictionary<long, Mapa>();
        private static Mapa MapaPara(int tasa, int n)
        {
            long clave = ((long)tasa << 32) | (uint)n;
            lock (mapas)
            {
                Mapa m;
                if (mapas.TryGetValue(clave, out m)) return m;
                m = new Mapa();
                List<double> cs = new List<double>();
                for (int i = 0; ; i++) { double c = FMin * Math.Pow(2.0, i / 3.0); if (c > FMax || c > 0.45 * tasa) break; cs.Add(c); }
                m.Bandas = cs.Count; m.Centro = cs.ToArray();
                int bins = n / 2 + 1;
                m.BandaDe = new int[bins]; m.I0 = new int[bins]; m.T = new float[bins];
                double lo0 = FMin * Math.Pow(2.0, -0.5 / 3.0), cPrimero = m.Centro.Length > 0 ? m.Centro[0] : FMin;
                m.Desde = bins; m.Hasta = -1;
                for (int k = 0; k < bins; k++)
                {
                    double f = (double)k * tasa / n;
                    int b = -1;
                    if (m.Bandas > 0 && f >= lo0)
                    {
                        b = (int)Math.Floor(Math.Log(f / FMin, 2.0) * 3.0 + 0.5);
                        if (b < 0) b = 0; if (b >= m.Bandas) b = -1;   // (por encima de la ultima banda: sin banda)
                    }
                    m.BandaDe[k] = b;
                    int i0 = -2; float t = 0f;
                    if (m.Bandas > 0)
                    {
                        double lf = Math.Log(Math.Max(f, 1e-9) / FMin, 2.0) * 3.0;   // en tercios de octava desde el primer centro
                        if (f <= cPrimero * 0.5) { i0 = -2; }   // debajo de la mitad del primer centro: 0 dB
                        else if (lf < 0) { i0 = -1; t = (float)((Math.Log(f / (cPrimero * 0.5), 2.0)) / 1.0); }   // sube de 0 dB (mitad del primer centro) al primer centro
                        else if (lf >= m.Bandas - 1) { i0 = m.Bandas - 1; t = 0f; }   // mas arriba del ultimo centro: se queda en su ganancia
                        else { i0 = (int)Math.Floor(lf); t = (float)(lf - i0); }
                    }
                    m.I0[k] = i0; m.T[k] = t;
                    if (i0 != -2 || b >= 0) { if (k < m.Desde) m.Desde = k; m.Hasta = k; }
                }
                mapas[clave] = m;
                return m;
            }
        }

        private readonly Mapa mapa;
        private readonly double[] pm, ps, pmS, psS, g;   // por banda: la energia del centro y del lado en este bloque y suavizadas entre bloques; la ganancia de ahora (dB)
        private bool iniciado, hay;
        internal RocolaOsMonoBandas(int tasa, int n)
        {
            mapa = MapaPara(tasa, n);
            pm = new double[Math.Max(1, mapa.Bandas)]; ps = new double[pm.Length]; pmS = new double[pm.Length]; psS = new double[pm.Length]; g = new double[pm.Length];
        }
        internal int Bandas { get { return mapa.Bandas; } }
        internal double GananciaDb(int b) { return g[b]; }
        internal double MaxDb { get { double m = 0; for (int b = 0; b < mapa.Bandas; b++) m = Math.Max(m, g[b]); return m; } }
        internal void Hereda(RocolaOsMonoBandas a)
        {
            if (a == null || a.mapa != mapa || !a.iniciado) return;
            Array.Copy(a.g, g, g.Length); Array.Copy(a.pmS, pmS, pmS.Length); Array.Copy(a.psS, psS, psS.Length); iniciado = true; hay = a.hay;
        }

        // la ganancia de cada banda con el centro (re, im) y el lado (sre, sim) de este bloque; true si alguna es mayor que 0 dB
        internal bool Calcula(double[] re, double[] im, double[] sre, double[] sim)
        {
            int nb = mapa.Bandas;
            if (nb == 0) return false;
            Array.Clear(pm, 0, pm.Length); Array.Clear(ps, 0, ps.Length);
            int[] bd = mapa.BandaDe;
            for (int k = 0; k < bd.Length; k++)
            {
                int b = bd[k]; if (b < 0) continue;
                pm[b] += re[k] * re[k] + im[k] * im[k];
                ps[b] += sre[k] * sre[k] + sim[k] * sim[k];
            }
            hay = false;
            for (int b = 0; b < nb; b++)
            {
                if (!iniciado) { pmS[b] = pm[b]; psS[b] = ps[b]; }
                else { pmS[b] = Suaviza * pmS[b] + (1.0 - Suaviza) * pm[b]; psS[b] = Suaviza * psS[b] + (1.0 - Suaviza) * ps[b]; }
                double tot = pmS[b] + psS[b], objetivo = 0.0;
                if (tot > Piso)
                {   // (la rodilla de 0,6 dB: dos canales sin relacion dan un centro y un lado casi iguales, con vaivenes al azar que no hay que repartir)
                    double r = pmS[b] > 0.0 ? tot / (2.0 * pmS[b]) : double.PositiveInfinity;
                    objetivo = double.IsInfinity(r) ? TopeDb : Math.Max(0.0, Math.Min(TopeDb, 10.0 * Math.Log10(r) - RodillaDb));
                }
                if (!iniciado) g[b] = objetivo;
                else { double d = objetivo - g[b]; if (d > PasoDb) d = PasoDb; else if (d < -PasoDb) d = -PasoDb; g[b] += d; }
                if (g[b] < 0.0) g[b] = 0.0;   // (nunca baja de 0 dB)
                if (g[b] > 0.0) hay = true;
            }
            iniciado = true;
            return hay;
        }

        // el espectro del centro por la ganancia suave de cada bin (el cero de los bins fuera de rango y de las bandas sin ganancia no se toca)
        internal void Aplica(double[] re, double[] im)
        {
            int[] i0a = mapa.I0; float[] ta = mapa.T;
            int nb = mapa.Bandas;
            long bAnt = BitConverter.DoubleToInt64Bits(-1.0); double mAnt = 0.0;   // (-1,0: gdb nunca llega negativa a la cuenta)
            for (int k = mapa.Desde; k <= mapa.Hasta; k++)
            {
                int i0 = i0a[k]; if (i0 == -2) continue;
                double gdb;
                if (i0 < 0) gdb = ta[k] * g[0];
                else if (i0 >= nb - 1) gdb = g[nb - 1];
                else gdb = g[i0] + ta[k] * (g[i0 + 1] - g[i0]);
                if (gdb <= 1e-9) continue;
                // (tecopt, 15-12-2026) Math.Pow(10.0, gdb / 20.0) solo cuando gdb (bit a bit) no es la del bin de al lado: con la misma
                // entrada sale el mismo numero (arriba del ultimo centro, y entre dos bandas con la misma ganancia, todos los bins llevan la misma)
                long bits = BitConverter.DoubleToInt64Bits(gdb);
                double m;
                if (bits == bAnt) m = mAnt;
                else m = Math.Pow(10.0, gdb / 20.0);
                bAnt = bits; mAnt = m;
                re[k] *= m; im[k] *= m;
            }
        }
    }
}
