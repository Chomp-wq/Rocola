// AJUSTAR LA LETRA DESDE EL CELULAR (clave «letra_ajuste», encendida; el dueno escogio la maqueta A, dos botones, el 30-12-2026). A veces la letra que llega de internet
// viene corrida: «La letra va tarde» la adelanta medio segundo y «La letra va adelantada» la atrasa, hasta 10 s; «Regresar a normal» la deja como llego. La rocola lo
// recuerda para ESA cancion (rocola_letra_ajuste.txt) y se mueve igual en el cielo de la rocola y en los celulares.
//   - NO TOCA NINGUNA LETRA: RocolaOsLetraSuena.Actual da una copia con los mismos versos y los tiempos movidos; quien alinea (LetraAlinea, la IA) sigue viendo la de
//     verdad (RocolaOsLetraSuena.Cruda). El cielo cambia de una a otra sin soltar lo horneado, igual que cuando llega la letra alineada (son los mismos versos).
//   - LO QUE SE GUARDA NO ES SOLO «CUANTO», es A QUE HORA QUEDO CADA VERSO: con el ajuste van las horas de 8 versos de la letra que se estaba viendo. Si despues la rocola la
//     pone a tiempo sola (alineada con la voz o con la IA), esos versos ya estan donde el dueno los dejo y no se vuelve a mover (sumarle otra vez lo mismo la dejaria mal).
//     Si llega otra letra que no tiene ninguno de esos versos, va tal cual. En una mezcla de la IA a media cancion, las horas son las de la letra de la IA sola (Entera).
//   - UNA TUYA QUE SUENA DESDE SPOTIFY (sustituida) lleva su ajuste aparte: es otra grabacion, con otro principio (revision de la 70).
#if ROCOLA_GPU
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsLetraAjuste
    {
        internal const string Clave = "letra_ajuste", Archivo = "rocola_letra_ajuste.txt";
        internal const int PasoMs = 500, TopeMs = 10000, MaxCanciones = 1000, Muestras = 8, MinimoMs = 250;
        internal static bool? PruebaVa;
        internal static bool Va { get { return PruebaVa ?? (RocolaOs.Activo && RocolaOs.Encendida(Clave)); } }

        // Ms: lo que se movio (mas es adelantarla); H y T: 8 versos de la letra que se veia (la huella de su texto y su hora sin mover, en ms)
        private sealed class Nota { internal int Ms; internal uint[] H; internal int[] T; internal long Uso; }
        private static readonly object cj = new object();
        private static readonly Dictionary<string, Nota> tabla = new Dictionary<string, Nota>(StringComparer.Ordinal);
        private static long usos;
        private static volatile int cuantas, version;
        private static string sust;   // la que suena sustituida, o null
        internal static void Suena(string ruta, bool sustituida) { string s = sustituida ? ruta : null; lock (cj) if (s != sust) { sust = s; if (cuantas > 0) version++; } }
        private static string ClaveDe(RocolaOsLetra l) { return l.Ruta == sust ? l.Ruta + "|sp" : l.Ruta; }
        // ¿el dueno la tiene movida? (barato: lo que ya se pregunta cada cuadro)
        internal static bool Movida(RocolaOsLetra l) { return !ReferenceEquals(Aplica(l), l); }
        // sube con cada cambio: el celular vuelve a pedir la letra (RocolaOsLetraSuena.Cambios)
        internal static int Version { get { return version; } }

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion { Nombre = Clave, Que = "adelantar o atrasar desde el celular la letra de la cancion que suena, y recordarlo para esa cancion", DeFabrica = true, Arranca = f => Lee(Form1.C59LeeAjustes()) });
            RocolaOsC59.Orden("letra-ajuste", false, (f, p) => f.C59LetraAjusta(p));
            RocolaOsOrdenes.Si("--prueba-letra-ajuste", RocolaOsLetraAjustePrueba.Prueba);
        }

        // ---------------------------------------------------------------- la letra que se ve
        private sealed class Par { internal RocolaOsLetra De, Sale; internal int Ver; internal bool Va; }
        private static Par par;
        // la letra con su ajuste (la misma si no tiene). La pregunta cada cuadro: sin nada guardado o ya hecha, no cuesta nada
        internal static RocolaOsLetra Aplica(RocolaOsLetra l)
        {
            if (l == null || cuantas == 0) return l;
            Par p = Volatile.Read(ref par); int v = version; bool va = Va;
            if (p != null && ReferenceEquals(p.De, l) && p.Ver == v && p.Va == va) return p.Sale;
            lock (cj)
            {
                p = par; if (p != null && ReferenceEquals(p.De, l) && p.Ver == version && p.Va == va) return p.Sale;
                int ms = va ? De(l) : 0;
                p = new Par { De = l, Sale = ms == 0 ? l : Mueve(l, ms), Ver = version, Va = va };
                Volatile.Write(ref par, p);
                return p.Sale;
            }
        }
        // lo que hay que mover ESTA letra (ms; mas es adelantarla)
        internal static int De(RocolaOsLetra l)
        {
            if (l == null || !l.Sincronizada || l.Tiempos == null || l.Ruta == null) return 0;
            lock (cj)
            {
                Nota n; if (!tabla.TryGetValue(ClaveDe(l), out n)) return 0;
                Dictionary<uint, int> suyos = Versos(l.Entera ?? l);
                List<int> dif = new List<int>(n.H.Length);
                for (int i = 0; i < n.H.Length; i++) { int t; if (suyos.TryGetValue(n.H[i], out t)) dif.Add(t - n.T[i]); }
                if (dif.Count == 0) return 0;                                  // (otra letra)
                dif.Sort();
                int ms = n.Ms + dif[dif.Count / 2];                            // (donde quedo cada verso: si esta letra ya los trae ahi, 0)
                return Math.Abs(ms) < MinimoMs ? 0 : Math.Max(-TopeMs, Math.Min(TopeMs, ms));
            }
        }
        internal static RocolaOsLetra Mueve(RocolaOsLetra l, int ms)
        {
            double s = ms / 1000.0; double[] t = new double[l.Tiempos.Length];
            for (int i = 0; i < t.Length; i++) t[i] = Math.Max(0, l.Tiempos[i] - s);
            RocolaOsLetraPal[] pals = null;
            if (l.Palabras != null)
            {
                pals = new RocolaOsLetraPal[l.Palabras.Length];
                for (int i = 0; i < pals.Length; i++)
                {
                    RocolaOsLetraPal p = l.Palabras[i]; if (p == null) continue;
                    double[] a = new double[p.Ini.Length], b = new double[p.Fin.Length];
                    for (int k = 0; k < a.Length; k++) a[k] = Math.Max(0, p.Ini[k] - s);
                    for (int k = 0; k < b.Length; k++) b[k] = Math.Max(0, p.Fin[k] - s);
                    pals[i] = new RocolaOsLetraPal(a, b);
                }
            }
            return new RocolaOsLetra(l.Ruta, l.Proveedor, true, t, l.Versos) { Palabras = pals, Original = l.Original, DeIa = l.DeIa, Entera = l.Entera, Ritmo = l.Ritmo };
        }

        // ---------------------------------------------------------------- los versos que la reconocen
        private static uint Huella(string s) { uint h = 2166136261; foreach (char c in s) { h ^= c; h *= 16777619; } return h; }
        // los versos que se dicen UNA sola vez en la letra (los del coro no: su hora es otra en cada vuelta) con su hora en ms
        private static Dictionary<uint, int> Versos(RocolaOsLetra l)
        {
            Dictionary<uint, int> r = new Dictionary<uint, int>(); HashSet<uint> dobles = new HashSet<uint>();
            for (int i = 0; i < l.Versos.Length && i < l.Tiempos.Length; i++)
            {
                string t = MotorBusqueda.Normaliza(l.Versos[i] ?? ""); if (t.Length == 0) continue;
                uint h = Huella(t); if (!r.TryAdd(h, (int)Math.Round(l.Tiempos[i] * 1000))) dobles.Add(h);
            }
            if (dobles.Count < r.Count) foreach (uint h in dobles) r.Remove(h);   // (si todos se repiten, valen los primeros)
            return r;
        }

        // ---------------------------------------------------------------- cambiarlo
        // ms: como debe quedar ESTA letra; 0 lo olvida, salvo que se llegara a 0 a toques (normal: false) en una ya puesta a tiempo cuya letra de internet si estaba movida:
        // ahi se guarda que asi quedo bien (olvidarlo todo la devolvia, la proxima vez, a como llego). false: no tiene tiempos que mover
        internal static bool Pon(RocolaOsLetra l, int ms, bool normal = true)
        {
            if (l == null || !l.Sincronizada || l.Tiempos == null || l.Ruta == null) return false;
            lock (cj)
            {
                string k0 = ClaveDe(l);
                if (ms == 0 && (normal || l.Original == null || De(l.Original) == 0)) tabla.Remove(k0);
                else
                {
                    List<KeyValuePair<uint, int>> v = new List<KeyValuePair<uint, int>>(Versos(l.Entera ?? l)); if (v.Count == 0) return false;
                    v.Sort((a, b) => a.Value != b.Value ? a.Value.CompareTo(b.Value) : a.Key.CompareTo(b.Key));
                    int n = Math.Min(Muestras, v.Count); Nota x = new Nota { Ms = Math.Max(-TopeMs, Math.Min(TopeMs, ms)), H = new uint[n], T = new int[n], Uso = ++usos };
                    for (int i = 0; i < n; i++) { KeyValuePair<uint, int> k = v[n == 1 ? 0 : (int)((long)i * (v.Count - 1) / (n - 1))]; x.H[i] = k.Key; x.T[i] = k.Value; }
                    tabla[k0] = x;
                    if (tabla.Count > MaxCanciones) { string viejo = null; long u = long.MaxValue; foreach (KeyValuePair<string, Nota> k in tabla) if (k.Value.Uso < u) { u = k.Value.Uso; viejo = k.Key; } tabla.Remove(viejo); }
                }
                cuantas = tabla.Count + 1;   // (+1: tras olvidar el ultimo, «Aplica» aun tiene que soltar la copia movida)
                version++;
            }
            return true;
        }

        // ---------------------------------------------------------------- el archivo: «ms TAB huella:hora,... TAB cancion», de lo mas viejo a lo mas nuevo
        internal static string Texto()
        {
            lock (cj)
            {
                List<KeyValuePair<string, Nota>> l = new List<KeyValuePair<string, Nota>>(tabla); l.Sort((a, b) => a.Value.Uso.CompareTo(b.Value.Uso));
                StringBuilder s = new StringBuilder(l.Count * 160);
                foreach (KeyValuePair<string, Nota> k in l)
                {
                    if (k.Key.IndexOf('\n') >= 0 || k.Key.IndexOf('\r') >= 0) continue;
                    s.Append(k.Value.Ms.ToString(CultureInfo.InvariantCulture)).Append('\t');
                    for (int i = 0; i < k.Value.H.Length; i++) s.Append(i > 0 ? "," : "").Append(k.Value.H[i].ToString("x8", CultureInfo.InvariantCulture)).Append(':').Append(k.Value.T[i].ToString(CultureInfo.InvariantCulture));
                    s.Append('\t').Append(k.Key).Append('\n');
                }
                return s.ToString();
            }
        }
        // junta: lo que no se pudo leer al abrir, sin quitar lo que se movio mientras
        internal static void Lee(IEnumerable<string> renglones, bool junta = false)
        {
            lock (cj)
            {
                if (!junta) tabla.Clear();
                if (renglones != null)
                    foreach (string l in renglones)
                    {
                        string[] c = l.Split('\t', 3); int ms; if (c.Length != 3 || c[2].Length == 0 || !int.TryParse(c[0], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out ms) || Math.Abs((long)ms) > TopeMs || (junta && tabla.ContainsKey(c[2]))) continue;
                        List<uint> h = new List<uint>(); List<int> t = new List<int>(); bool sano = true;
                        foreach (string par1 in c[1].Split(','))
                        {
                            int dos = par1.IndexOf(':'); uint a; int b;
                            if (dos <= 0 || !uint.TryParse(par1.AsSpan(0, dos), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out a) || !int.TryParse(par1.AsSpan(dos + 1), NumberStyles.None, CultureInfo.InvariantCulture, out b)) { sano = false; break; }
                            h.Add(a); t.Add(b);
                        }
                        if (sano && h.Count > 0 && h.Count <= Muestras && tabla.Count < MaxCanciones) tabla[c[2]] = new Nota { Ms = ms, H = h.ToArray(), T = t.ToArray(), Uso = ++usos };
                    }
                cuantas = tabla.Count + (junta ? 1 : 0); version++;
            }
        }
        internal static int Cuantas { get { lock (cj) return tabla.Count; } }
    }

    public partial class Form1
    {
        private static readonly RocolaOsNoPisa c59AjustesLectura = new RocolaOsNoPisa(RocolaOsLetraAjuste.Clave);   // (K-1: lo que no se pudo leer no se pisa)
        internal static string[] C59LeeAjustes() { try { return c59AjustesLectura.Lee(C59Ruta(RocolaOsLetraAjuste.Archivo)); } catch { return new string[0]; } }
        internal static bool C59GuardaAjustes()
        {
            if (c59AjustesLectura.Mala) { string[] l = C59LeeAjustes(); if (!c59AjustesLectura.Mala) RocolaOsLetraAjuste.Lee(l, true); else if (!C59Pisa(c59AjustesLectura, RocolaOsLetraAjuste.Archivo)) return false; }
            C59Escribe(RocolaOsLetraAjuste.Archivo, RocolaOsLetraAjuste.Texto()); return true;
        }

        // POST api/c59/letra-ajuste?ref=...&d=500 | d=-500 | normal=1 (solo el telefono del dueno)
        internal string C59LetraAjusta(RocolaOsC59Pide p)
        {
            if (!RocolaOsLetraAjuste.Va || !RocolaOsLetraSuena.Va) return p.No(404, "Ajustar la letra está apagado en esta rocola.");
            PlayItem n = nowPlaying; string ruta = n != null && !n.IsVideo && n.Song != null ? n.Song.Path : null;
            if (ruta == null || p.Dato("ref") != C59Hash(ruta)) return p.No(409, "Ya está sonando otra canción.");
            RocolaOsLetra l = RocolaOsLetraSuena.Cruda;
            if (l == null || l.Ruta != ruta || !l.Sincronizada) return p.No(409, "Esta letra no trae tiempos, no se puede mover.");
            int d = 0, antes = RocolaOsLetraAjuste.De(l), queda;
            if (p.Dato("normal") == "1") queda = 0;
            else if (int.TryParse(p.Dato("d"), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out d) && Math.Abs((long)d) == RocolaOsLetraAjuste.PasoMs) queda = Math.Max(-RocolaOsLetraAjuste.TopeMs, Math.Min(RocolaOsLetraAjuste.TopeMs, antes + d));
            else return p.No(400, "Falta para dónde.");
            if (queda != antes || queda == 0)
            {
                if (!RocolaOsLetraAjuste.Pon(l, queda, p.Dato("normal") == "1")) return p.No(409, "Esta letra no se puede mover.");
                C59GuardaAjustes();
                RocolaOs.Apunta("letra", "«" + p.Nombre + "» ajusto la letra de lo que suena: " + queda.ToString(CultureInfo.InvariantCulture) + " ms (antes " + antes.ToString(CultureInfo.InvariantCulture) + ")");
            }
            return "\"ok\":1,\"letra\":{" + C59Letra(p) + "}," + RocolaOsTelefonoCuerpo();
        }
    }
}
#endif
