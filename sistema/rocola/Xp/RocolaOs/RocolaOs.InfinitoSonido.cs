// EL INFINITO: LA INTENSIDAD DE UNA CANCION (la 59; el dueno, 21-12-2026: «debe poner musica también en base a la intensidad de esta, ya sea algo muy
// movido o tranquilo»). Spotify ya no da a las apps nuevas sus medidas del sonido (energia, tempo), asi que la rocola mide la suya:
//   - DE TU MUSICA: dos trozos de 12 s (al 30 % y al 60 % de la cancion), decodificados en el hilo del infinito (nice 19) solo de las candidatas que hacen
//     falta, y guardados en rocola_infinito_sonido.txt (una vez por cancion).
//   - LO QUE SE MIDE (sin depender del volumen): lo LLENO Y RASPOSO del sonido (las veces por segundo que la onda cruza el cero: guitarras con distorsion,
//     platillos y sintetizadores brillantes dan muchas; una voz con piano, pocas), lo APRETADO (la cresta: el pico contra la media; lo muy comprimido suena
//     mas intenso) y cuanto GRAVE lleva (bombo y bajo). De ahi, una INTENSIDAD de 0 (muy tranquila) a 1 (muy movida). LA FORMULA SE AJUSTO el 21-12-2026 con
//     68 canciones conocidas calificadas de 1 (muy tranquila) a 5 (muy intensa) y sus muestras publicas de 30 s: acierta la tendencia (r = 0,73; error medio
//     0,2 de 1), no cada cancion: por eso en los puntos del infinito es un factor mas, no un filtro. Los golpes, el pulso, el tempo y el brillo se miden y se
//     dicen (--infinito-intensidad), pero no entraron en la formula: no mejoraban el ajuste.
//   - DE SPOTIFY no hay sonido que medir antes de que suene: las de la lista de gustos traen su intensidad medida de antemano (de su muestra publica de
//     30 s, con este mismo medidor); las demas, la media de su artista si se sabe y, si no, lo tipico de su genero (RocolaOsInfIntensidadDeGenero).
// El medidor es puro (lo prueba --prueba-infinito con senales sinteticas y --infinito-intensidad ARCHIVO... lo dice de archivos de verdad).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Rocola
{
    internal struct RocolaOsInfSonido
    {
        internal float Intensidad, Bpm, Golpes, Pulso, BrilloDb, CrestaDb, GravesDb, NivelDb, VarDb, GolpesG, GolpesA, LlenoDb, Cruces;
        internal float Segundos;   // lo que dura la cancion entera (0: no se sabe)
        internal bool Vale;
        internal string Texto()
        {
            return "intensidad " + Intensidad.ToString("0.00", CultureInfo.InvariantCulture) + " (golpes " + Golpes.ToString("0.00", CultureInfo.InvariantCulture) + ", pulso " + Pulso.ToString("0.00", CultureInfo.InvariantCulture)
                + ", " + Bpm.ToString("0", CultureInfo.InvariantCulture) + " bpm, brillo " + BrilloDb.ToString("0.0", CultureInfo.InvariantCulture) + " dB, cresta " + CrestaDb.ToString("0.0", CultureInfo.InvariantCulture)
                + " dB, graves " + GravesDb.ToString("0.0", CultureInfo.InvariantCulture) + " dB)";
        }
        internal string Crudo()   // (para calibrar)
        {
            Func<float, string> f = v => v.ToString("0.000", CultureInfo.InvariantCulture);
            return "golpes=" + f(Golpes) + " pulso=" + f(Pulso) + " bpm=" + f(Bpm) + " brillo=" + f(BrilloDb) + " cresta=" + f(CrestaDb) + " graves=" + f(GravesDb) + " nivel=" + f(NivelDb) + " var=" + f(VarDb)
                + " golpesg=" + f(GolpesG) + " golpesa=" + f(GolpesA) + " lleno=" + f(LlenoDb) + " cruces=" + f(Cruces);
        }
    }

    // EL MEDIDOR: se le dan trozos en dos canales (float entrelazado) y al final da la intensidad. Sin memoria nueva por trozo (arreglos apartados una vez).
    internal sealed class RocolaOsInfMedidor
    {
        private const int MaxCuadros = 6000;                 // (unos 70 s a 86 cuadros por segundo)
        private readonly float[] lf = new float[MaxCuadros], ll = new float[MaxCuadros], lh = new float[MaxCuadros], on = new float[MaxCuadros];
        private int n, salto, enCuadro, tasa;
        private double eF, eL, eH, sF, sL, sH, pico, sumCuad; private long muestras;
        private double lp1, lp2, hp1, hp2, aL, aH, antes; private long cruces;
        private readonly float[] orden = new float[MaxCuadros];
        private readonly List<int> cortes = new List<int>();  // donde empieza cada trozo (no se cuenta el golpe entre trozos)

        internal void Empieza(int tasaHz)
        {
            tasa = Math.Max(8000, tasaHz); n = 0; enCuadro = 0; eF = eL = eH = sF = sL = sH = pico = sumCuad = 0; muestras = 0; lp1 = lp2 = hp1 = hp2 = 0; cortes.Clear(); antes = 0; cruces = 0;
            salto = Math.Max(64, (int)Math.Round(tasa / 86.0));
            aL = 1 - Math.Exp(-2 * Math.PI * 150.0 / tasa);      // paso bajo de 150 Hz (dos veces)
            aH = 1 - Math.Exp(-2 * Math.PI * 3000.0 / tasa);     // lo de encima de 3 kHz = todo menos el paso bajo de 3 kHz (dos veces)
        }
        internal void NuevoTrozo() { cortes.Add(n); enCuadro = 0; eF = eL = eH = 0; lp1 = lp2 = hp1 = hp2 = 0; }
        internal void Alimenta(float[] b, int cuantos)
        {
            for (int i = 0; i + 1 < cuantos; i += 2)
            {
                double x = 0.5 * (b[i] + b[i + 1]);
                lp1 += aL * (x - lp1); lp2 += aL * (lp1 - lp2);
                hp1 += aH * (x - hp1); hp2 += aH * (hp1 - hp2);
                double g = lp2, a = x - hp2;
                eF += x * x; eL += g * g; eH += a * a;
                double ax = x < 0 ? -x : x; if (ax > pico) pico = ax;
                if ((x >= 0) != (antes >= 0)) cruces++; antes = x;
                if (++enCuadro >= salto)
                {
                    if (n < MaxCuadros)
                    {
                        lf[n] = (float)(10.0 * Math.Log10(eF / salto + 1e-10)); ll[n] = (float)(10.0 * Math.Log10(eL / salto + 1e-10)); lh[n] = (float)(10.0 * Math.Log10(eH / salto + 1e-10));
                        n++;
                    }
                    sF += eF; sL += eL; sH += eH; sumCuad += eF; muestras += salto;
                    eF = eL = eH = 0; enCuadro = 0;
                }
            }
        }
        internal RocolaOsInfSonido Termina()
        {
            RocolaOsInfSonido r = new RocolaOsInfSonido();
            if (n < 300 || sF <= 0 || muestras <= 0) return r;   // (menos de ~3,5 s de sonido: no vale)
            double rms = Math.Sqrt(sumCuad / muestras);
            if (rms < 1e-5) return r;                            // (silencio)
            // LOS GOLPES: lo que sube cada banda de un cuadro al siguiente (contra la media de los dos de antes), solo las subidas y solo donde hay sonido
            double suelo = 10.0 * Math.Log10(sF / muestras + 1e-10) - 45.0;   // (45 dB bajo la media: ahi no hay nada que contar)
            double suma = 0, sumaG = 0, sumaA = 0; int cuenta = 0;
            for (int i = 0; i < n; i++) on[i] = 0;
            int c = 0;
            for (int i = 2; i < n; i++)
            {
                while (c < cortes.Count && cortes[c] <= i - 2) c++;
                bool enCorte = false; for (int k = 0; k < cortes.Count; k++) if (i - cortes[k] >= 0 && i - cortes[k] < 3) { enCorte = true; break; }
                if (enCorte) continue;
                double dF = lf[i] - 0.5 * (lf[i - 1] + lf[i - 2]), dL = ll[i] - 0.5 * (ll[i - 1] + ll[i - 2]), dH = lh[i] - 0.5 * (lh[i - 1] + lh[i - 2]);
                if (lf[i] < suelo) { dF = dL = dH = 0; }
                if (dF < 0) dF = 0; if (dL < 0) dL = 0; if (dH < 0) dH = 0;
                if (dF > 24) dF = 24; if (dL > 24) dL = 24; if (dH > 24) dH = 24;
                double o = 0.45 * dL + 0.30 * dF + 0.25 * dH;
                on[i] = (float)o; suma += o; sumaG += dL; sumaA += dH; cuenta++;
            }
            if (cuenta < 200) return r;
            double golpes = suma / cuenta;                       // dB por cuadro, de media
            // EL PULSO: la autocorrelacion de los golpes entre 60 y 190 golpes por minuto (lo regular que es y a que tempo)
            double media = golpes, ac0 = 0;
            for (int i = 0; i < n; i++) { double v = on[i] - media; ac0 += v * v; }
            double cps = tasa / (double)salto;                   // cuadros por segundo
            int lagMin = (int)Math.Floor(cps * 60.0 / 190.0), lagMax = (int)Math.Ceiling(cps * 60.0 / 60.0);
            double mejor = 0; int mejorLag = 0;
            for (int lag = lagMin; lag <= lagMax && lag < n / 2; lag++)
            {
                double s = 0; for (int i = lag; i < n; i++) s += (on[i] - media) * (on[i - lag] - media);
                s /= (n - lag);
                double pref = 1.0 - 0.25 * Math.Abs(Math.Log(cps * 60.0 / lag / 120.0, 2));   // (a igualdad, cerca de 120)
                if (s * pref > mejor) { mejor = s * pref; mejorLag = lag; }
            }
            double pulso = ac0 > 0 && mejorLag > 0 ? Math.Max(0, Math.Min(1, mejor / (ac0 / n))) : 0;
            r.Bpm = mejorLag > 0 ? (float)(cps * 60.0 / mejorLag) : 0;
            r.Golpes = (float)golpes; r.Pulso = (float)pulso;
            r.BrilloDb = (float)(10.0 * Math.Log10(sH / sF + 1e-10));
            r.GravesDb = (float)(10.0 * Math.Log10(sL / sF + 1e-10));
            r.CrestaDb = (float)(20.0 * Math.Log10(Math.Max(pico, 1e-9) / rms));
            r.NivelDb = (float)(20.0 * Math.Log10(rms)); r.GolpesG = (float)(sumaG / cuenta); r.GolpesA = (float)(sumaA / cuenta);
            double mf = 0; for (int i = 0; i < n; i++) mf += lf[i]; mf /= n;
            double vf = 0; for (int i = 0; i < n; i++) vf += (lf[i] - mf) * (lf[i] - mf);
            r.VarDb = (float)Math.Sqrt(vf / n);
            Array.Copy(lf, orden, n); Array.Sort(orden, 0, n);
            r.LlenoDb = (float)(orden[n / 2] - orden[(int)(n * 0.95)]);   // (la mediana contra lo mas fuerte: cerca de 0 = siempre lleno)
            r.Cruces = (float)(cruces / (muestras / (double)tasa) / 44.1);   // (por cada mil muestras a 44,1 kHz: no depende de la frecuencia del archivo)
            r.Intensidad = (float)Junta(r.Cruces, r.CrestaDb, r.GravesDb);
            r.Vale = true;
            return r;
        }
        // LA INTENSIDAD (el ajuste lineal de las 68 canciones de la calibracion, acotado de 0 a 1)
        internal static double Junta(double cruces, double crestaDb, double gravesDb)
        {
            double v = 0.7112 + 0.0076 * cruces - 0.0398 * crestaDb + 0.0161 * gravesDb;
            return v < 0 ? 0 : v > 1 ? 1 : v;
        }
    }

    public partial class Form1
    {
        internal const string RocolaOsInfArchivoSonido = "rocola_infinito_sonido.txt";
        private const double RocolaOsInfTrozoSeg = 12.0;
        // lo tipico de cada genero (cuando no hay nada medido): de 0 (tranquilo) a 1 (movido)
        private static readonly Dictionary<string, double> RocolaOsInfDeGenero = Fam("Metal", .85, "Industrial", .85, "Punk", .82, "DnB", .85, "Electronica", .70, "K-Pop", .70, "Reggaeton", .70,
            "Disco", .70, "Hip-Hop", .62, "Rock", .66, "Tropical", .66, "Pop", .58, "Gotico", .58, "Latino", .55, "Regional", .55, "Flamenco", .50, "Soul", .50, "Oldies", .48, "Reggae", .46,
            "Country", .45, "World", .42, "Cristiana", .40, "Navidad", .42, "Folk", .34, "Jazz", .34, "Vocal", .30, "Soundtrack", .30, "Bolero", .26, "Chill", .20, "Clasica", .20);
        private static readonly string[] RocolaOsInfPalabrasCalma = { "acoustic", "acustic", "unplugged", "balada", "ballad", "piano version", "lento", "slow", "lullaby", "nana ", "a capella", "acapella", "stripped" };
        private static readonly string[] RocolaOsInfPalabrasMovida = { "remix", "club mix", "dance mix", "extended mix", "12\" mix", "maxi", "radio edit" };
        internal static double RocolaOsInfIntensidadDeGenero(string genero, string titulo)
        {
            double v; if (genero == null || !RocolaOsInfDeGenero.TryGetValue(genero, out v)) v = 0.5;
            if (RocolaOsInfTiene(titulo, RocolaOsInfPalabrasCalma)) v -= 0.2; else if (RocolaOsInfTiene(titulo, RocolaOsInfPalabrasMovida)) v += 0.08;
            return Math.Max(0.05, Math.Min(0.95, v));
        }

        // MEDIR UNA DE TU MUSICA (en el hilo del infinito): dos trozos de 12 s; false si no se pudo
        private static readonly RocolaOsInfMedidor rocolaOsInfMedidor = new RocolaOsInfMedidor();
        private static float[] rocolaOsInfBloque;
        private static bool RocolaOsInfMide(string ruta, out RocolaOsInfSonido r)
        {
            r = new RocolaOsInfSonido();
            IAudioSource s = null;
            try
            {
                s = RocolaOsAbreParaMedir(ruta);
                if (s == null) return false;
                int tasa = s.WaveFormat.SampleRate, ch = s.WaveFormat.Channels;
                if (ch != 2 || tasa < 8000) return false;
                double total = s.TotalTime.TotalSeconds;
                if (rocolaOsInfBloque == null) rocolaOsInfBloque = new float[16384];
                float[] b = rocolaOsInfBloque;
                lock (rocolaOsInfMedidor)
                {
                    rocolaOsInfMedidor.Empieza(tasa);
                    double[] donde = total > 50 ? new[] { total * 0.30, total * 0.60 } : new[] { Math.Max(0, total * 0.2) };
                    foreach (double d0 in donde)
                    {
                        if (d0 > 1) { try { s.Salta(TimeSpan.FromSeconds(d0)); } catch { } }
                        rocolaOsInfMedidor.NuevoTrozo();
                        long faltan = (long)(RocolaOsInfTrozoSeg * tasa) * 2; int k;
                        while (faltan > 0 && (k = s.Read(b, 0, (int)Math.Min(b.Length, faltan))) > 0) { rocolaOsInfMedidor.Alimenta(b, k); faltan -= k; }
                    }
                    r = rocolaOsInfMedidor.Termina();
                    r.Segundos = (float)total;
                }
                return r.Vale;
            }
            catch { return false; }
            finally { if (s != null) try { s.Dispose(); } catch { } }
        }

        // LO MEDIDO, GUARDADO (ruta -> intensidad y tempo): se lee una vez y se le anade al final
        private static readonly Dictionary<string, RocolaOsInfSonido> rocolaOsInfSonidos = new Dictionary<string, RocolaOsInfSonido>(StringComparer.Ordinal);
        private static bool rocolaOsInfSonidosLeidos;
        private static void RocolaOsInfLeeSonidos()
        {
            lock (rocolaOsInfSonidos)
            {
                if (rocolaOsInfSonidosLeidos) return;
                rocolaOsInfSonidosLeidos = true;
                try
                {
                    string ruta = RocolaOs.Datos(RocolaOsInfArchivoSonido);
                    if (!File.Exists(ruta)) return;
                    foreach (string l in File.ReadLines(ruta, Encoding.UTF8))
                    {
                        if (l.Length == 0 || l[0] == '#') continue;
                        string[] c = l.Split('\t');
                        float i, bpm;
                        if (c.Length < 3 || !float.TryParse(c[0], NumberStyles.Float, CultureInfo.InvariantCulture, out i) || !float.TryParse(c[1], NumberStyles.Float, CultureInfo.InvariantCulture, out bpm) || i < 0 || i > 1) continue;
                        float seg = 0; if (c.Length >= 4) float.TryParse(c[3], NumberStyles.Float, CultureInfo.InvariantCulture, out seg);   // (los renglones de antes no la traen)
                        rocolaOsInfSonidos[c[2]] = new RocolaOsInfSonido { Intensidad = i, Bpm = bpm, Segundos = seg, Vale = true };
                    }
                }
                catch (Exception ex) { RocolaOs.Falla(RocolaOsInfFuncion, "leer las intensidades guardadas", ex); }
            }
        }
        private static bool RocolaOsInfSonidoDe(string ruta, out RocolaOsInfSonido r) { lock (rocolaOsInfSonidos) return rocolaOsInfSonidos.TryGetValue(ruta ?? "", out r); }
        private static void RocolaOsInfGuardaSonido(string ruta, RocolaOsInfSonido r)
        {
            lock (rocolaOsInfSonidos)
            {
                rocolaOsInfSonidos[ruta] = r;
                try
                {
                    string archivo = RocolaOs.Datos(RocolaOsInfArchivoSonido);
                    bool nuevo = !File.Exists(archivo);
                    using (StreamWriter w = new StreamWriter(archivo, true, new UTF8Encoding(false)))
                    {
                        if (nuevo) w.Write("# el infinito: la intensidad (0 tranquila a 1 movida) y el tempo medidos de cada cancion de tu musica (y sus segundos, al final)\n");
                        w.Write(r.Intensidad.ToString("0.000", CultureInfo.InvariantCulture) + "\t" + r.Bpm.ToString("0", CultureInfo.InvariantCulture) + "\t" + ruta.Replace('\t', ' ').Replace('\n', ' ') + "\t" + r.Segundos.ToString("0", CultureInfo.InvariantCulture) + "\n");
                    }
                }
                catch { }
            }
        }

        // rocola-xp --infinito-intensidad ARCHIVO...: lo que mide de cada archivo (para calibrar y para la lista de gustos)
        internal static int RocolaOsInfIntensidadOrden(string[] a)
        {
            foreach (string f in a)
            {
                RocolaOsInfSonido r;
                bool ok = RocolaOsInfMide(f, out r);
                Console.WriteLine((ok ? r.Intensidad.ToString("0.000", CultureInfo.InvariantCulture) + "\t" + r.Bpm.ToString("0", CultureInfo.InvariantCulture) : "-\t-") + "\t" + Path.GetFileName(f) + "\t" + (ok ? r.Texto() + " " + r.Crudo() : "no se pudo medir"));
            }
            return 0;
        }
    }
}
