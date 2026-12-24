// ROCOLA OS (la 59, revisores del sonido, fallas 0 y 5): EL PUENTE DE LA MEDIDA DE LA B. Antes, mover el paso alto, la inclinacion, la claridad, la
// afinacion o la correccion del celular tiraba todo lo medido (dias de volumen disparejo). Como el tramo B es un filtro lineal, lo medido con la curva
// de antes se corrige con la diferencia de las dos curvas, tercio por tercio, hasta que el repaso de fondo vuelva a medir esa cancion.
//
// EL BAJO VIRTUAL (moverlo, apagarlo o cambiar su modo) si se puentea aunque no sea lineal. Medido a -6, -10, -14 y apagado. Con el paso alto en 80 Hz
// la sonoridad cambia 0,1 dB o menos en la mayoria (hasta 0,5 en la de grave mas hondo) y el pico queda cubierto con MargenBajoDb. Con el paso alto mas
// arriba, al encenderlo o subirlo se corre mucho mas: hasta 1,1 dB de sonoridad (110 a 150 Hz; la puente puede sonar eso de mas hasta el repaso) y 1,2 de
// pico, que se cubren con MargenBajoAltoDb.
// NO se puentea (vale lo de antes: sin medida): si cambio el mono por bandas (tecnica 3), el recorte de agudos de la 11, el
// orden del paso alto; si la huella no se entiende («sin-piezas»); si no se tiene la curva del celular de antes; o si la medida no trae sus tercios.
// Con la curva de la medida igual a la de ahora, nada de esto corre: todo como antes, bit a bit.
//
// LA MEDIDA PUENTE es una copia solo en memoria (Puente = true, HuellaB = la de ahora + «~puente»): nunca se escribe en la tabla, el repaso de fondo la
// sigue contando como pendiente (la cola tambien la vuelve a medir) y no hace esperar («Preparando cancion…») a nadie. La curva del celular no va en la huella (solo su resumen): se guarda
// aparte en rocola_curvas_celular.txt (resumen TAB 41 decimas de dB) la primera vez que se usa.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsPuente
    {
        internal const string Marca = "~puente";
        internal const string ArchivoCurvas = "rocola_curvas_celular.txt";
        // EL MARGEN DE PICO de una medida puente (dB). El pico no se puede calcular de los tercios: se le suma lo que sube la sonoridad (si baja, NADA se
        // resta: si el pico es del grave y la curva quita agudos, el pico no baja) y este margen. Ajustado con 60 fragmentos de musica real y 24 cambios
        // de curva; lo que se suma de mas dura hasta que la cola o el repaso miden la cancion de nuevo. No es una garantia: en combinaciones raras
        // (quitar la afinacion de 8 bandas) alguna cancion pasa del techo hasta 2 dB.
        internal const double MargenBaseDb = 0.3;        // siempre
        internal const double MargenSubeDb = 0.5;        // si la curva sube mas de SubeDb en algun tercio de 200 Hz para arriba...
        internal const double MargenPorDbSube = 0.3;     // ...y mas cuanto mas sube
        internal const double MargenCelularDb = 1.7;     // si cambio la correccion del celular (se puso, se quito o es otra)
        internal const double MargenAfinaDb = 2.9;       // si cambio la afinacion de 8 bandas (formas libres) y sube algo: el pico se corrio hasta 2,1 dB
        internal const double MargenPasoDb = 0.6;        // ademas, si sube el paso alto (mueve la fase y con ella los picos: se corrio hasta 1,1 dB)
        internal const double MargenBajaPasoDb = 1.0;    // ademas, por cada octava que BAJA el paso alto (entra grave que la sonoridad casi no cuenta)
        internal const double MargenBajoDb = 0.3;        // ademas, si cambio el bajo virtual (encendido, apagado, su mezcla o su modo)
        internal const double MargenBajoAltoDb = 1.5;    // en su lugar, si se enciende, sube o cambia de modo con el paso alto nuevo arriba de PasoBajoAltoHz
        private const double PasoBajoAltoHz = 90.0;
        private const double SubeDesdeHz = 200.0, SubeDb = 1.0, SubeAlgoDb = 0.2;
        private const double CambioMaxDb = 10.0;         // una correccion mayor que esta no se cree (renglon danado)
        // EL BAJO VIRTUAL sale de lo que el paso alto quita: al subirlo suena un poco mas de lo que dice la curva (dB por octava de paso alto, medido)
        internal const double BajoPorOctavaDb = 0.4;

        // ---------- la curva del celular por su resumen ----------
        private static readonly object cerrojo = new object();
        private static Dictionary<string, double[]> curvas;
        private static string rutaLeida;
        private static Dictionary<string, double[]> Curvas()
        {
            string ruta = RocolaOs.Datos(ArchivoCurvas);
            if (curvas != null && rutaLeida == ruta) return curvas;
            Dictionary<string, double[]> d = new Dictionary<string, double[]>(StringComparer.Ordinal);
            try
            {
                if (File.Exists(ruta))
                    foreach (string l in File.ReadAllLines(ruta))
                    {
                        int t = l.IndexOf('\t');
                        double[] c = t > 0 ? RocolaOsBocinasCurva.Lee(l.Substring(t + 1)) : null;
                        if (c != null && RocolaOsBocinasCurva.Huella(c) == l.Substring(0, t)) d[l.Substring(0, t)] = c;
                    }
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsCadenasNuevas.Medida, "leer " + ArchivoCurvas, ex); }
            curvas = d; rutaLeida = ruta;
            return d;
        }
        // (la pide quien arma la huella: en cuanto hay una correccion puesta queda guardada; el disco, en un hilo de fondo)
        internal static void Recuerda(double[] c)
        {
            if (c == null) return;
            string h = RocolaOsBocinasCurva.Huella(c), ruta, renglon;
            lock (cerrojo)
            {
                Dictionary<string, double[]> d = Curvas();
                if (d.ContainsKey(h)) return;
                d[h] = (double[])c.Clone(); ruta = rutaLeida; renglon = h + "\t" + RocolaOsBocinasCurva.Texto(c) + "\n";
            }
            RocolaOs.Hilo("puente-curva", delegate
            {
                try { lock (ArchivoCurvas) RocolaOsMedidaTabla.AnexaSeguro(ruta, renglon); }
                catch (Exception ex) { RocolaOs.Falla(RocolaOsCadenasNuevas.Medida, "escribir " + ArchivoCurvas, ex); }
            });
        }
        internal static void Olvida() { lock (cerrojo) { curvas = null; hechas.Clear(); } }   // (las pruebas)

        // ---------- la huella de la B, de vuelta a sus parametros ----------
        internal sealed class Huella { internal RocolaOsBillar2Params P; internal string Fijo; internal string Cel; internal string Bajo; }
        private static bool Entre(double v, double a, double b) { return v >= a && v <= b; }   // (NaN: no)
        private static double D(string s) { return double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture); }
        internal static Huella Lee(string h)
        {
            if (h == null) return null;
            string[] t = h.Split(';');
            if (t.Length < 3 || t[0] != "b2v1") return null;
            try
            {
                Huella r = new Huella();
                RocolaOsBillar2Params p = new RocolaOsBillar2Params();
                int i = 1;
                double paso = D(t[i++]);
                if (paso != 0 && !Entre(paso, RocolaOsBillar2Curva.PasoAltoMin, RocolaOsBillar2Curva.PasoAltoMax)) return null;   // (un renglon danado no se usa)
                p.ConPasoAlto = paso > 0; if (paso > 0) p.PasoAltoHz = paso;
                if (t[i].Length > 1 && t[i][0] == 'o') p.Orden = int.Parse(t[i++].Substring(1), CultureInfo.InvariantCulture);
                if (t[i] == "plana") return null;
                p.Inclinacion = D(t[i++]); p.ClaridadMenos = D(t[i++]); p.ClaridadMas = D(t[i++]);
                if (!Entre(p.Inclinacion, RocolaOsBillar2Curva.InclinacionMin, RocolaOsBillar2Curva.InclinacionMax) || !Entre(p.ClaridadMenos, 0, RocolaOsBillar2Curva.ClaridadMenosMax)
                    || !Entre(p.ClaridadMas, 0, RocolaOsBillar2Curva.ClaridadMasMax) || p.Orden < 1 || p.Orden > 8) return null;
                if (t[i] == "-") i++;
                else { p.Afinacion = new double[8]; for (int b = 0; b < 8; b++) if (!Entre(p.Afinacion[b] = D(t[i++]), -24, 24)) return null; }
                StringBuilder fijo = new StringBuilder("o").Append(p.Orden);   // lo que NO se puede puentear: tiene que ser igual
                for (; i < t.Length; i++)
                {
                    if (t[i].StartsWith("cel", StringComparison.Ordinal)) r.Cel = t[i].Substring(3);
                    else if (t[i] == "bv2")
                    {
                        if (!Entre(D(t[i + 2]), RocolaOsBillar2Bajo.MezclaMinDb, RocolaOsBillar2Bajo.MezclaMaxDb) || t[i + 1] != "impares" && t[i + 1] != "pares") return null;
                        r.Bajo = t[i + 1] + ";" + t[i + 2]; i += 2;
                    }
                    else fijo.Append(';').Append(t[i]);
                }
                r.P = p; r.Fijo = fijo.ToString();
                return r;
            }
            catch (FormatException) { return null; }
            catch (IndexOutOfRangeException) { return null; }
            catch (OverflowException) { return null; }
        }

        // ---------- la diferencia de dos curvas, por tercio (dB) ----------
        private sealed class Cambio { internal double[] Db; internal double[] Eq; internal double Margen, BajoDb; internal string Huella, HuellaNoche; }   // (la 59: las dos huellas de la puente, una vez para todas las canciones y no una copia en cada medida)
        private static readonly Dictionary<string, Cambio> hechas = new Dictionary<string, Cambio>(StringComparer.Ordinal);
        private static double Diferencia(double f, RocolaOsBillar2Params de, RocolaOsBillar2Params a)
        {
            return RocolaOsBillar2Curva.TotalDb(f, a, false) - RocolaOsBillar2Curva.TotalDb(f, de, false);
        }
        private static bool MismaAfinacion(double[] a, double[] b)
        {
            if (a == null || b == null) return a == b;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }
        // se enciende, sube su mezcla o cambia de modo ("modo;dB"; null = apagado)
        private static bool SubeElBajo(string de, string a)
        {
            if (a == null) return false;
            if (de == null) return true;
            string[] x = de.Split(';'), y = a.Split(';');
            return x[0] != y[0] || D(y[1]) > D(x[1]);
        }
        private static Cambio CambioDe(string vieja, string nueva)
        {
            string k = vieja + "|" + nueva;
            lock (cerrojo)
            {
                Cambio c;
                if (hechas.TryGetValue(k, out c)) return c;
                Huella a = Lee(vieja), b = Lee(nueva);
                bool vale = a != null && b != null && a.Fijo == b.Fijo;
                if (vale && a.Cel != null) vale = Curvas().TryGetValue(a.Cel, out a.P.Celular);
                if (vale && b.Cel != null) vale = Curvas().TryGetValue(b.Cel, out b.P.Celular);
                if (vale)
                {
                    c = new Cambio { Huella = nueva + Marca, HuellaNoche = nueva + Marca + RocolaOsMedidaTabla.MarcaNoche, Db = new double[RocolaOsMedidaNueva.Bandas], Eq = new double[EcualizadorDueno.Bandas] };
                    double sube = 0;
                    for (int i = 0; i < c.Db.Length; i++)
                    {
                        double f = RocolaOsMedidaNueva.Hz(i);
                        c.Db[i] = Diferencia(f, a.P, b.P);
                        if (f >= SubeDesdeHz && f < 18000) sube = Math.Max(sube, c.Db[i]);
                    }
                    for (int i = 0; i < c.Eq.Length; i++) c.Eq[i] = Diferencia(EcualizadorDueno.Hz[i], a.P, b.P);
                    c.Margen = sube > SubeDb ? Math.Max(MargenSubeDb, MargenPorDbSube * sube) : MargenBaseDb;
                    if (a.Cel != b.Cel) c.Margen = Math.Max(c.Margen, MargenCelularDb);
                    if (sube > SubeAlgoDb && !MismaAfinacion(a.P.Afinacion, b.P.Afinacion)) c.Margen = Math.Max(c.Margen, MargenAfinaDb);
                    if (b.P.ConPasoAlto && (!a.P.ConPasoAlto || b.P.PasoAltoHz > a.P.PasoAltoHz)) c.Margen += MargenPasoDb;
                    else if (a.P.ConPasoAlto && b.P.ConPasoAlto) c.Margen += MargenBajaPasoDb * Math.Log2(a.P.PasoAltoHz / b.P.PasoAltoHz);
                    if (a.Bajo != b.Bajo) c.Margen += b.P.ConPasoAlto && b.P.PasoAltoHz > PasoBajoAltoHz && SubeElBajo(a.Bajo, b.Bajo) ? MargenBajoAltoDb : MargenBajoDb;
                    if (a.Bajo != null && b.Bajo != null && a.P.ConPasoAlto && b.P.ConPasoAlto) c.BajoDb = BajoPorOctavaDb * Math.Log2(b.P.PasoAltoHz / a.P.PasoAltoHz);
                }
                if (hechas.Count >= 32) hechas.Clear();
                hechas[k] = c;   // (null: no se puede; tambien se recuerda)
                return c;
            }
        }

        // LA MEDIDA VIEJA CORREGIDA a la curva 'nueva' (null: no se puede). Puro: no toca la tabla.
        internal static RocolaOsMedidaNueva Puentea(RocolaOsMedidaNueva m, string nueva)
        {
            if (m == null || m.Cadena != 'B' || m.Alg != RocolaOsMedidaNueva.Algoritmo || m.Muda || m.Tercios == null || m.HuellaB == null) return null;
            if (!double.IsFinite(m.Lufs) || !double.IsFinite(m.TpDb)) return null;
            string vieja = m.HuellaB;
            bool noche = vieja.EndsWith(RocolaOsMedidaTabla.MarcaNoche, StringComparison.Ordinal);
            if (noche) vieja = vieja.Substring(0, vieja.Length - RocolaOsMedidaTabla.MarcaNoche.Length);
            Cambio c = CambioDe(vieja, nueva);
            if (c == null) return null;
            double dl = Form1.RocolaOsDeltaL(m.Tercios, c.Db, 44100, 'B');
            dl += c.BajoDb;
            if (!(Math.Abs(dl) <= CambioMaxDb)) return null;
            double pico = Math.Max(0.0, dl) + c.Margen;
            RocolaOsMedidaNueva r = m.Copia();
            r.Lufs = m.Lufs + dl; r.TpDb = m.TpDb + pico; r.PicoDb = m.PicoDb + pico;
            double total = 0;
            for (int i = 0; i < r.Tercios.Length; i++) total += Math.Pow(10.0, (m.Tercios[i] + c.Db[i]) / 10.0);
            double antes = 0;
            for (int i = 0; i < r.Tercios.Length; i++) antes += Math.Pow(10.0, m.Tercios[i] / 10.0);
            double norma = total > 0 && antes > 0 ? 10.0 * Math.Log10(total / antes) : 0.0;
            for (int i = 0; i < r.Tercios.Length; i++) r.Tercios[i] = (float)(m.Tercios[i] + c.Db[i] - norma);
            if (r.PicosEq != null) for (int i = 0; i < r.PicosEq.Length; i++) r.PicosEq[i] = (float)(m.PicosEq[i] + Math.Max(0.0, c.Eq[i]) + c.Margen);
            r.HuellaB = noche ? c.HuellaNoche : c.Huella;   // (nueva + «~puente», y «~noche» si lo era)
            r.Puente = true;
            r.PuenteSobraDb = pico - dl;   // lo que el pico lleva de mas sobre la pura correccion de la curva
            return r;
        }

        // la puente de esa medida para la curva de AHORA, hecha una sola vez por medida y curva. Se guarda en la propia medida (antes en una
        // ConditionalWeakTable: con miles, cada limpieza de memoria de .NET tardaba unas 20 veces mas)
        private sealed class Hecha { internal string Huella; internal RocolaOsMedidaNueva M; }
        internal static RocolaOsMedidaNueva De(RocolaOsMedidaNueva m)
        {
            if (m == null) return null;
            string ya = RocolaOsCadenaB.HuellaAhora;
            Hecha h = m.PuenteHecha as Hecha;
            if (h != null && h.Huella == ya) return h.M;
            h = new Hecha { Huella = ya, M = Puentea(m, ya) };
            m.PuenteHecha = h;   // (una sola referencia: si dos hilos la hacen a la vez, queda una de las dos, iguales)
            return h.M;
        }
    }
}
