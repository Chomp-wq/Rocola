// ROCOLA OS (la 59): EL TECHO TAMBIEN ENTRE MUESTRAS. «Golpes sueltos» (RocolaOs.Golpes.cs) y la tecnica 1 redondean las MUESTRAS, pero lo que sale
// ENTRE dos muestras puede quedar mas alto: con golpes agudos inventados llego a +1,55 dBTP con el techo en -1, y con pico_real 2 de 124 canciones
// quedaron hasta 0,6 dB arriba. La regla del dueno es que el techo no se rebasa nunca.
// Esta pieza va justo detras de la ganancia. Mira lo que saldra entre muestras (el mismo sinc con que se mide, 48 muestras y 64 pasos) y, SOLO donde
// pasa del techo, baja ese golpe lo justo con una campana de 1,8 ms. Lo que no pasa sale con los mismos bits. Para verlo antes de soltarlo lee 80
// cuadros por delante de la cancion (1,8 ms): nada sale mas tarde ni se pierde. Sin golpes sueltos ni tecnica 1, de paso: ni lee por delante.
using System;
using System.Numerics;
using System.Runtime.InteropServices;
using NAudio.Wave;

namespace Rocola
{
    internal sealed class RocolaOsGolpesTecho : ISampleProvider
    {
        internal const int Medio = 24, Ancho = 40, Adelanto = 2 * Ancho;   // cuadros: medio sinc, media campana, lo que se lee por delante
        private const int Pasos = 64, Gruesos = 8;
        private const double BajoTechoDb = 0.02;                               // al bajarlo, un pelo por debajo
        private static readonly float[] sinc = Tabla();                        // [paso, 48]: el valor en i + paso/64 con los cuadros i-23 a i+24
        private static readonly float norma = Norma();                         // lo mas que puede multiplicar ese sinc
        private static float Norma()
        {
            float m = 1f;
            for (int f = 0; f < Pasos; f++) { float s = 0f; for (int k = 0; k < 2 * Medio; k++) s += Math.Abs(sinc[f * 2 * Medio + k]); if (s > m) m = s; }
            return m;
        }
        private static float[] Tabla()
        {
            float[] h = new float[Pasos * 2 * Medio];
            for (int f = 0; f < Pasos; f++)
                for (int k = 0; k < 2 * Medio; k++)
                {
                    double x = k - Medio + 1 - f / (double)Pasos;
                    h[f * 2 * Medio + k] = (float)((x == 0 ? 1.0 : Math.Sin(Math.PI * x) / (Math.PI * x)) * (0.5 + 0.5 * Math.Cos(Math.PI * x / Medio)));
                }
            return h;
        }

        private readonly ISampleProvider src;
        private readonly RocolaOsGolpes golpes;
        private int visto = int.MinValue; private bool tecnica1; private float techo = 1f;   // (los ajustes, solo cuando cambian)
        private bool marcha, fin, tocaba;
        private float[] iz = new float[0], de = new float[0], par = new float[0];   // los 24 cuadros ya sueltos, los que esperan y el pico de lo que sigue
        private int espera, mirados;                                           // cuadros que esperan; hasta donde se miro (en iz)
        internal long Bajadas;                                                 // cuantos golpes bajo en esta cancion
        internal static long BajadasDeTodas;
        internal RocolaOsGolpesTecho(ISampleProvider s, RocolaOsGolpes g) { src = s; golpes = g; }
        public WaveFormat WaveFormat { get { return src.WaveFormat; } }
        System.Func<float[], int, int, int> leePuente_; public int Read(Span<float> destino) { return Puente.Lee(leePuente_ ??= Read, destino); }
        private void Ajustes()
        {
            int v = System.Threading.Volatile.Read(ref RocolaOsVivo.Version);
            if (v == visto) return;
            visto = v; tecnica1 = RocolaOsTecnicasB.Radio > 0; techo = (float)Math.Pow(10.0, RocolaOsCadenasNuevas.C / 20.0);
        }
        private bool Toca() { return golpes.Suena != 1f || tecnica1; }

        public int Read(float[] buffer, int offset, int count)
        {
            Ajustes();
            if (!marcha)
            {
                if (!golpes.Va && !tecnica1) return src.Read(buffer, offset, count);
                marcha = true; mirados = Medio;
            }
            int pide = count / 2;
            if (pide <= 0) return 0;
            if (iz.Length < Medio + pide + Adelanto + Medio) Crece(Medio + pide + Adelanto + Medio);
            for (;;)
            {
                if (!fin && espera < pide + Adelanto)
                {
                    int quiere = pide + Adelanto - espera;
                    int n = src.Read(par, 0, 2 * quiere) / 2;
                    if (n <= 0) { fin = true; Array.Clear(iz, Medio + espera, Medio); Array.Clear(de, Medio + espera, Medio); }
                    else
                    {
                        for (int i = 0, q = Medio + espera; i < n; i++, q++) { iz[q] = par[2 * i]; de[q] = par[2 * i + 1]; }
                        espera += n;
                    }
                    bool toca = Toca();
                    int hasta = fin ? Medio + espera - 1 : espera + Medio - Ancho;   // el ultimo cuadro con su media campana ya leida (al acabar, todos)
                    if (toca || tocaba) Mira(mirados, hasta);
                    tocaba = toca;
                    if (hasta > mirados) mirados = hasta;
                }
                int sale = Math.Min(pide, fin ? espera : espera - Adelanto + 1);
                if (sale <= 0) { if (!fin) continue; fin = false; mirados = Medio; return 0; }   // (acabo; si volviera a dar, sigue)
                for (int i = 0, q = Medio; i < sale; i++, q++) { buffer[offset + 2 * i] = iz[q]; buffer[offset + 2 * i + 1] = de[q]; }
                espera -= sale; mirados = Math.Max(Medio, mirados - sale);
                int queda = Medio + espera + (fin ? Medio : 0);
                Array.Copy(iz, sale, iz, 0, queda); Array.Copy(de, sale, de, 0, queda);
                return 2 * sale;
            }
        }
        private void Crece(int n) { Array.Resize(ref iz, n); Array.Resize(ref de, n); par = new float[2 * n]; }

        private static float Suma(ReadOnlySpan<float> x, int paso)
        {
            ReadOnlySpan<Vector<float>> a = MemoryMarshal.Cast<float, Vector<float>>(x), b = MemoryMarshal.Cast<float, Vector<float>>(sinc.AsSpan(paso * 2 * Medio, 2 * Medio));
            Vector<float> s = Vector<float>.Zero;
            for (int i = 0; i < a.Length && i < b.Length; i++) s += a[i] * b[i];
            return Math.Abs(Vector.Sum(s));
        }
        // lo mas alto entre el cuadro i y el siguiente, y en que paso; primero cada octavo y, si anda cerca del techo, de 64 en 64
        private static float Pico(float[] x, int i, float cerca, out int donde)
        {
            ReadOnlySpan<float> v = x.AsSpan(i - Medio + 1, 2 * Medio);
            float m = 0f; donde = 0;
            for (int f = Pasos / Gruesos; f < Pasos; f += Pasos / Gruesos) { float s = Suma(v, f); if (s > m) { m = s; donde = f; } }
            if (m <= cerca) return m;
            for (int f = Math.Max(1, donde - Pasos / Gruesos + 1), t = Math.Min(Pasos - 1, donde + Pasos / Gruesos - 1); f <= t; f++) { float s = Suma(v, f); if (s > m) { m = s; donde = f; } }
            return m;
        }
        // los pares (i, i+1) de desde a hasta
        private void Mira(int desde, int hasta)
        {
            float mitad = 0.5f * techo, cerca = 0.97f * techo, poco = techo / norma, algo = 0.6f * techo;
            float[] a = iz, b = de;
            if (hasta <= desde) return;
            int de0 = desde - Medio + 1, cuantos = hasta - desde + 2 * Medio - 1;
            bool dos = !a.AsSpan(de0, cuantos).SequenceEqual(b.AsSpan(de0, cuantos));   // (la B es mono: casi siempre basta un canal)
            int alta = int.MinValue;       // la ultima muestra de las que entran en la cuenta que no es floja
            for (int k = desde - Medio + 1; k < desde + Medio; k++) if (Math.Abs(a[k]) > poco || Math.Abs(b[k]) > poco) alta = k;
            for (int i = desde; i < hasta; i++)
            {
                if (Math.Abs(a[i + Medio]) > poco || Math.Abs(b[i + Medio]) > poco) alta = i + Medio;
                if (alta < i - Medio + 1) continue;   // (sus 48 cuadros son flojos: ni entre muestras llega)
                float m = Math.Max(Math.Max(Math.Abs(a[i]), Math.Abs(a[i + 1])), Math.Max(Math.Abs(b[i]), Math.Abs(b[i + 1])));
                // con las dos vecinas bajo la mitad, un pico entre ellas (solo pasa con agudos de mas de 14,7 kHz) cae cerca del centro: basta mirar ahi
                if (m < mitad && Suma(a.AsSpan(i - Medio + 1, 2 * Medio), Pasos / 2) <= algo && (!dos || Suma(b.AsSpan(i - Medio + 1, 2 * Medio), Pasos / 2) <= algo)) continue;
                for (int v = 0; v < 8; v++)
                {
                    int f, f2; float p = Pico(a, i, cerca, out f);
                    if (dos) { float p2 = Pico(b, i, cerca, out f2); if (p2 > p) { p = p2; f = f2; } }
                    if (p <= techo) break;
                    Baja(i, f, 1.0 - techo * Math.Pow(10.0, -BajoTechoDb / 20.0) / p);
                    if (v == 0) { Bajadas++; System.Threading.Interlocked.Increment(ref BajadasDeTodas); }
                }
            }
        }
        // una campana de 'cuanto' con su centro en i + f/64
        private void Baja(int i, int f, double cuanto)
        {
            double c = i + f / (double)Pasos;
            int ultimo = Math.Min(Medio + espera - 1, i + Ancho);
            for (int k = Math.Max(Medio, i - Ancho + 1); k <= ultimo; k++)
            {
                double x = (k - c) / Ancho;
                if (x <= -1.0 || x >= 1.0) continue;
                float g = (float)(1.0 - cuanto * (0.5 + 0.5 * Math.Cos(Math.PI * x)));
                iz[k] *= g; de[k] *= g;
            }
        }
    }
}
