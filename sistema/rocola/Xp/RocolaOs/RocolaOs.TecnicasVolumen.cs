// ROCOLA OS (la 55, TEB): LA TECNICA 5, GRAVES Y AGUDOS SEGUN EL VOLUMEN (clave tecnica_curva_volumen, APAGADA de fabrica; solo la cadena B, el modo billar).
//
// EL PROBLEMA: el oido no oye igual todos los tonos a todos los volumenes (las curvas de igual sonoridad, ISO 226:2003): al bajar el volumen se pierden primero los
// graves y, algo menos, los agudos; la musica suena «flaca» y apagada. Con la rocola baja (de noche, o cuando el dueno baja la perilla) se oye menos completa.
// LA TECNICA: cuando el volumen de la rocola baja, repone esa diferencia con DOS ESTANTES (uno de graves en 220 Hz, uno de agudos en 7 kHz), con su ganancia calculada de
// las curvas de ISO 226 (la tabla de 29 frecuencias y su formula, RocolaOsContorno): lo que el oido perderia al bajar de P0 a P0 + A fonios, con P0 = 75 (la sala
// con la rocola a su volumen de siempre) y A = lo que baja el volumen del dueno (volumen_db) mas lo que el nivel de la cancion (nivel_lufs) se aparta de -24 (el del bar), mas lo
// que baja la noche; ajustado por minimos cuadrados (en dB) a los graves de 80 a 400 Hz y a los agudos de 6,3 a 12,5 kHz (el hueco de 3 a 5 kHz, donde el oido es mas fino, no se toca). LA REFERENCIA ES EL AJUSTE DE HOY DEL BAR (volumen 0 dB, nivel -24):
// ahi no cambia NADA; solo cuando se baja de ahi (A < 0). Subir por encima de la referencia no quita nada (solo repone, nunca recorta).
// CAMBIA EL TONO SOLO CUANDO CAMBIA EL VOLUMEN: el volumen (los botones de volumen, volumen_db) se lee cada ~12 ms y las ganancias de los estantes siguen a su objetivo con una
// rampa de 6 dB por segundo (sin escalones). El volumen real de lo que sale lo pone la salida, DESPUES de la cadena, con su propia rampa: la tecnica va ~0,3 s adelantada (el colchon de la tarjeta).
// DE NOCHE NO DEVUELVE LOS GRAVES: lo que el modo noche quita por los vecinos (el estante de 120 Hz o la cuna, GraveMono.NocheMezcla y SalaLocal.GravesNocheDb) no se repone: el
// estante de graves se escala por (1 - lo que la noche ya quito, de 0 a 1), asi que con la noche entera solo repone los AGUDOS. Los agudos si cuentan lo que baja la noche (el
// factor de noche de la ganancia). No se pelea con la cuna (esa baja solo el grave) ni con la presencia de la noche (3 kHz, aparte).
// NUNCA PASA DE LO QUE CABE: la subida de cada estante se acota a la holgura de la cancion hasta 0 dBFS con su ganancia (que el techo C deja en C dBTP) mas lo que baja el volumen del dueno
// (despues de la cadena): con la perilla en 0 y una cancion al techo, no sube nada; con el volumen abajo, la subida cabe de sobra. Topes: 8 dB los graves, 4 dB los agudos.
// DISCO CONTINUO: sigue con las ganancias de la pista anterior. Con la tecnica apagada la pieza ni se arma (bit a bit como antes).
using System;
using System.Collections.Generic;

namespace Rocola
{
    // LAS CURVAS DE IGUAL SONORIDAD (ISO 226:2003): para cada frecuencia, que nivel sonoro (dB SPL) suena tan fuerte como 'fonios' fonios a 1 kHz
    internal static class RocolaOsContorno
    {
        private static readonly double[] F = { 20, 25, 31.5, 40, 50, 63, 80, 100, 125, 160, 200, 250, 315, 400, 500, 630, 800, 1000, 1250, 1600, 2000, 2500, 3150, 4000, 5000, 6300, 8000, 10000, 12500 };
        private static readonly double[] Af = { 0.532, 0.506, 0.480, 0.455, 0.432, 0.409, 0.387, 0.367, 0.349, 0.330, 0.315, 0.301, 0.288, 0.276, 0.267, 0.259, 0.253, 0.250, 0.246, 0.244, 0.243, 0.243, 0.243, 0.242, 0.242, 0.245, 0.254, 0.271, 0.301 };
        private static readonly double[] Lu = { -31.6, -27.2, -23.0, -19.1, -15.9, -13.0, -10.3, -8.1, -6.2, -4.5, -3.1, -2.0, -1.1, -0.4, 0.0, 0.3, 0.5, 0.0, -2.7, -4.1, -1.0, 1.7, 2.5, 1.2, -2.1, -7.1, -11.2, -10.7, -3.1 };
        private static readonly double[] Tf = { 78.5, 68.7, 59.5, 51.1, 44.0, 37.5, 31.5, 26.5, 22.1, 17.9, 14.4, 11.4, 8.6, 6.2, 4.4, 3.0, 2.2, 2.4, 3.5, 1.7, -1.3, -4.2, -6.0, -5.4, -1.5, 6.0, 12.6, 13.9, 12.3 };
        internal const double FonioReferencia = 75.0, TopeGravesDb = 8.0, TopeAgudosDb = 4.0, FcGraves = 220.0, FcAgudos = 7000.0;
        internal static readonly double[] FrecuenciasGraves = { 80, 100, 125, 160, 200, 250, 315, 400 };
        internal static readonly double[] FrecuenciasAgudos = { 6300, 8000, 10000, 12500 };
        internal static int Puntos { get { return F.Length; } }
        internal static double Hz(int i) { return F[i]; }
        // el nivel (dB SPL) de i-esima frecuencia de la tabla que suena como 'fonios' fonios (valido de 20 a 90)
        internal static double Spl(int i, double fonios)
        {
            double a = 4.47e-3 * (Math.Pow(10.0, 0.025 * fonios) - 1.15) + Math.Pow(0.4 * Math.Pow(10.0, (Tf[i] + Lu[i]) / 10.0 - 9.0), Af[i]);
            return 10.0 / Af[i] * Math.Log10(a) - Lu[i] + 94.0;
        }
        // el nivel que suena como 'fonios' a CUALQUIER frecuencia (interpolando en log f)
        internal static double Spl(double hz, double fonios)
        {
            if (hz <= F[0]) return Spl(0, fonios);
            if (hz >= F[F.Length - 1]) return Spl(F.Length - 1, fonios);
            int i = 0; while (i + 2 < F.Length && hz > F[i + 1]) i++;
            double t = Math.Log(hz / F[i]) / Math.Log(F[i + 1] / F[i]);
            return Spl(i, fonios) * (1 - t) + Spl(i + 1, fonios) * t;
        }
        // lo que hay que SUBIR a 'hz' (dB, respecto a 1 kHz) para que, bajando 'bajaDb' dB del volumen de referencia, el oido siga oyendo lo mismo que a la referencia
        internal static double Reposicion(double hz, double bajaDb)
        {
            double p1 = Math.Max(20.0, FonioReferencia - bajaDb);
            return (Spl(hz, p1) - Spl(1000.0, p1)) - (Spl(hz, FonioReferencia) - Spl(1000.0, FonioReferencia));
        }

        // las ganancias de los dos estantes (dB) para 'bajaDb' dB menos de volumen, por minimos cuadrados (en dB) contra la reposicion; sin acotar por la holgura
        private static readonly Dictionary<long, double[]> cache = new Dictionary<long, double[]>();
        internal static void Estantes(double bajaDb, int tasa, out double graves, out double agudos)
        {
            graves = 0.0; agudos = 0.0;
            if (bajaDb <= 0.05) return;
            long clave = ((long)tasa << 20) | (long)Math.Round(Math.Min(bajaDb, 60.0) * 8.0);   // (a 0,125 dB: se calcula una vez por valor)
            double[] v;
            lock (cache) { if (cache.TryGetValue(clave, out v)) { graves = v[0]; agudos = v[1]; return; } }
            double b = (clave & 0xFFFFF) / 8.0;
            graves = Ajusta(b, tasa, FrecuenciasGraves, true);
            agudos = Ajusta(b, tasa, FrecuenciasAgudos, false);
            graves = Math.Max(0.0, Math.Min(TopeGravesDb, graves)); agudos = Math.Max(0.0, Math.Min(TopeAgudosDb, agudos));
            lock (cache) cache[clave] = new[] { graves, agudos };
        }
        private static double Ajusta(double bajaDb, int tasa, double[] fs, bool grave)
        {
            // la forma del estante con 6 dB, sobre 6 (casi lineal en la ganancia)
            RocolaOsBq e = grave ? RocolaOsBq.EstanteGrave(FcGraves, 6.0, tasa) : RocolaOsBq.EstanteAgudo(FcAgudos, 6.0, tasa);
            double sf = 0, ss = 0;
            foreach (double f in fs)
            {
                double s = e.MagDb(f, tasa) / 6.0, c = Reposicion(f, bajaDb);
                sf += s * c; ss += s * s;
            }
            return ss > 0 ? sf / ss : 0.0;
        }
    }

    internal sealed class RocolaOsCurvaVolumen : RocolaOsPiezaMonoB
    {
        internal const int Trozo = 512;
        internal const double RampaDbPorSeg = 6.0;
        private readonly double holguraDb;
        private RocolaOsBq lo = RocolaOsBq.Libre, hi = RocolaOsBq.Libre;
        private double gLo, gHi;                       // lo que lleva puesto (dB)
        private double tLo, tHi;                       // adonde va
        private bool arranco;
        private int fase;                              // cuantas muestras lleva el trozo de ahora (los trozos caen en los mismos sitios lea como lea quien lee)
        internal double GravesDb { get { return gLo; } }
        internal double AgudosDb { get { return gHi; } }
        internal double ObjGravesDb { get { return tLo; } }
        internal double ObjAgudosDb { get { return tHi; } }

        internal RocolaOsCurvaVolumen(NAudio.Wave.ISampleProvider s, double holgura) : base(s) { holguraDb = double.IsNaN(holgura) ? 0.0 : Math.Max(0.0, holgura); }

        // cuanto baja el volumen respecto al de referencia (dB, >= 0) y la escala de los graves (0 con la noche entera); lo lee de la rocola
        internal static void Lee(out double bajaDb, out double escalaGraves, out double volumenDb)
        {
            int vol = RocolaOsTecnicasB.ForzarVolumenDb ?? SalidaNueva.VolumenDb;
            double nivel = RocolaOsTecnicasB.ForzarNivel ?? RocolaOsCadenasNuevas.T;
            double nocheDb = 0.0;
            { float f = Form1.RocolaOsNocheAhora; if (f > 0f && f < 1f) nocheDb = 20.0 * Math.Log10(f); }
            double a = vol + (nivel - RocolaOsTecnicasB.Referencia(nivel)) + nocheDb;
            bajaDb = Math.Max(0.0, -a);
            volumenDb = vol;
            float mezcla, graves; Form1.RocolaOsNocheGraves(out mezcla, out graves);
            double noche = Math.Max((double)mezcla, Math.Min(1.0, (double)graves / 4.0));
            escalaGraves = 1.0 - Math.Max(0.0, Math.Min(1.0, noche));
        }
        // los objetivos (dB) de los dos estantes con lo de ahora, ya acotados a la holgura
        internal static void Objetivos(int tasa, double holguraDb, out double graves, out double agudos)
        {
            double baja, esc, vol; Lee(out baja, out esc, out vol);
            RocolaOsContorno.Estantes(baja, tasa, out graves, out agudos);
            graves *= RocolaOsGrave.Limpio ? 0.0 : esc;   // (la 59) con «grave limpio», la 5 no devuelve grave (los agudos siguen)
            double tope = holguraDb + Math.Max(0.0, -vol);
            graves = Math.Min(graves, tope); agudos = Math.Min(agudos, tope);
        }

        private void PonLo() { lo = gLo > 0.01 ? Conserva(RocolaOsBq.EstanteGrave(RocolaOsContorno.FcGraves, gLo, tasa), lo) : RocolaOsBq.Libre; }
        private void PonHi() { hi = gHi > 0.01 ? Conserva(RocolaOsBq.EstanteAgudo(RocolaOsContorno.FcAgudos, gHi, tasa), hi) : RocolaOsBq.Libre; }
        private static RocolaOsBq Conserva(RocolaOsBq nuevo, RocolaOsBq viejo) { nuevo.Z1 = viejo.Z1; nuevo.Z2 = viejo.Z2; return nuevo; }

        private void Actualiza()
        {
            double g, a; Objetivos(tasa, holguraDb, out g, out a); tLo = g; tHi = a;
            if (!arranco) { arranco = true; gLo = tLo; gHi = tHi; PonLo(); PonHi(); return; }
            double paso = RampaDbPorSeg * Trozo / tasa;
            double nl = gLo + Math.Max(-paso, Math.Min(paso, tLo - gLo)), nh = gHi + Math.Max(-paso, Math.Min(paso, tHi - gHi));
            bool cl = Math.Abs(nl - gLo) > 1e-6, ch = Math.Abs(nh - gHi) > 1e-6;
            gLo = nl; gHi = nh;
            if (cl) PonLo();
            if (ch) PonHi();
        }
        protected override void Proceso(double[] x, int n)
        {
            for (int o = 0; o < n;)
            {
                if (fase == 0) Actualiza();
                int k = Math.Min(Trozo - fase, n - o);
                bool conLo = gLo > 0.01, conHi = gHi > 0.01;
                if (conLo || conHi)
                {   // (tecopt, 15-12-2026) los dos estantes en variables y una vuelta para cada caso (las mismas cuentas en el mismo orden)
                    RocolaOsBq bl = lo, bh = hi;
                    Span<double> xs = x.AsSpan(o, k);
                    if (conLo && conHi) for (int i = 0; i < xs.Length; i++) xs[i] = bh.Proc(bl.Proc(xs[i]));
                    else if (conLo) for (int i = 0; i < xs.Length; i++) xs[i] = bl.Proc(xs[i]);
                    else for (int i = 0; i < xs.Length; i++) xs[i] = bh.Proc(xs[i]);
                    lo = bl; hi = bh;
                }
                o += k; fase += k; if (fase >= Trozo) { fase = 0; lo.Limpia(); hi.Limpia(); }   // (REV55) sin desnormales en un silencio largo
            }
        }
        protected override void Hereda(RocolaOsPiezaMonoB a)
        {
            RocolaOsCurvaVolumen p = (RocolaOsCurvaVolumen)a;
            if (p.tasa != tasa || !p.arranco) return;
            gLo = p.gLo; gHi = p.gHi; lo = p.lo; hi = p.hi; arranco = true; fase = p.fase;
            if (!(gLo > 0.01)) lo = RocolaOsBq.Libre;
            if (!(gHi > 0.01)) hi = RocolaOsBq.Libre;
        }
    }
}

namespace Rocola
{
    public partial class Form1
    {
        // (55, TEB) lo que el modo noche ya quita del grave (GraveMono y SalaLocal son privados de Form1): la mezcla del corte (0 a 1) y los dB del estante
        internal static void RocolaOsNocheGraves(out float mezcla, out float gravesDb) { mezcla = GraveMono.NocheMezcla; gravesDb = SalaLocal.GravesNocheDb; }
    }
}
