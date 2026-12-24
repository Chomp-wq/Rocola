// LA PRUEBA DE LAS COPIAS REPETIDAS SIN BASURA (la 53, Q1): `ROCOLA_OS=1 ROCOLA_DATOS=... ROCOLA_PANTALLA=fuera:64x64 rocola-xp --prueba-copias-q1 [grupos]`.
// Arma miles de parejas inventadas (grupos de dos y de tres archivos con su forma, medidas y fichas), y en cada paso (todo por medir, un 3 % medido, la mitad,
// todo, una ficha que cambia, una medida de una cancion sin pareja, nada) compara lo que publica el codigo de ANTES (copiado aqui tal cual) con lo que publica el de
// ahora: el mismo estado (las mismas parejas en el mismo orden con el mismo veredicto, la misma mejor de cada una, los mismos grupos) y cuanta memoria pidio cada uno.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading;

namespace Rocola
{
    internal static partial class RocolaOsCopias
    {
        [System.Runtime.CompilerServices.ModuleInitializer]
        internal static void RegistraPruebaQ1() { RocolaOsOrdenes.Si("--prueba-copias-q1", PruebaQ1); }

        // ---- el codigo de ANTES de la 53 (Publica entera, sin publicar: devuelve el estado)
        private static Estado PublicaAntes(List<List<Rec>> grupos, char cad, int archivos)
        {
            Estado e = new Estado(); e.Archivos = archivos;
            int gid = 0;
            foreach (List<Rec> g in grupos)
            {
                e.Candidatas += g.Count;
                foreach (Rec r in g) if (r.Forma != null && r.Forma.Length > 0) e.ConForma++;
                RocolaOsMedidaNueva[] m = new RocolaOsMedidaNueva[g.Count];
                RocolaOsCopiaFicha[] f = new RocolaOsCopiaFicha[g.Count];
                for (int i = 0; i < g.Count; i++)
                {
                    RocolaOsMedidaNueva x = ValidaFn(g[i].Ruta, cad);
                    m[i] = x != null && x.Alg == RocolaOsMedidaNueva.Algoritmo && !x.Muda ? x : null;
                    f[i] = FichaDe(g[i], m[i]);
                }
                bool[,] misma = new bool[g.Count, g.Count];
                int[,] gana = new int[g.Count, g.Count];
                for (int i = 0; i < g.Count; i++)
                    for (int j = i + 1; j < g.Count; j++)
                    {
                        Par p = ComparaAntes(g[i], m[i], f[i], g[j], m[j], f[j]);
                        e.Pares.Add(p);
                        if (p.Estado == 1) { misma[i, j] = misma[j, i] = true; if (p.Mejor == 1) gana[i, j] = 1; else if (p.Mejor == 2) gana[j, i] = 1; }
                    }
                int[] grupo = new int[g.Count]; for (int i = 0; i < grupo.Length; i++) grupo[i] = -1;
                for (int i = 0; i < g.Count; i++)
                {
                    if (grupo[i] >= 0) continue;
                    bool alguna = false; for (int j = 0; j < g.Count; j++) if (misma[i, j]) alguna = true;
                    if (!alguna) continue;
                    int id = ++gid; Queue<int> q = new Queue<int>(); q.Enqueue(i); grupo[i] = id;
                    while (q.Count > 0) { int a = q.Dequeue(); for (int b = 0; b < g.Count; b++) if (misma[a, b] && grupo[b] < 0) { grupo[b] = id; q.Enqueue(b); } }
                }
                for (int i = 0; i < g.Count; i++) if (grupo[i] >= 0) e.Grupo[g[i].Ruta] = grupo[i];
                for (int i = 0; i < g.Count; i++)
                {
                    int mejor = -1;
                    for (int j = 0; j < g.Count; j++)
                    {
                        if (gana[j, i] != 1) continue;
                        if (mejor < 0 || gana[j, mejor] == 1 || (gana[mejor, j] != 1 && Puntos(f[j], g[j]) > Puntos(f[mejor], g[mejor]))) mejor = j;
                    }
                    if (mejor >= 0) e.Mejor[g[i].Ruta] = g[mejor].Ruta;
                }
            }
            e.Pares.Sort((a, b) => Orden(a).CompareTo(Orden(b)));
            return e;
        }
        // (el de antes armaba el texto de «por medir» de cada pareja al decidirla)
        private static Par ComparaAntes(Rec a, RocolaOsMedidaNueva ma, RocolaOsCopiaFicha fa, Rec b, RocolaOsMedidaNueva mb, RocolaOsCopiaFicha fb)
        {
            if (ma == null || mb == null)
            {
                Par p = new Par { A = a.Ruta, B = b.Ruta };
                p.Por = "por medir (" + (ma == null ? System.IO.Path.GetFileName(a.Ruta) : System.IO.Path.GetFileName(b.Ruta)) + ")";
                return p;
            }
            return Compara(a, ma, fa, b, mb, fb);
        }

        private static int pBien, pMal;
        private static void PEs(bool ok, string que, string dato = "") { if (ok) pBien++; else pMal++; Console.WriteLine((ok ? "BIEN " : "MAL  ") + que + (dato.Length > 0 ? "  (" + dato + ")" : "")); }
        private static bool IgualD(double a, double b) { return (double.IsNaN(a) && double.IsNaN(b)) || a == b; }
        private static string Distinto(Estado a, Estado b)
        {
            if (a.Archivos != b.Archivos || a.Candidatas != b.Candidatas || a.ConForma != b.ConForma) return "cuentas";
            if (a.Pares.Count != b.Pares.Count) return "parejas " + a.Pares.Count + " contra " + b.Pares.Count;
            for (int i = 0; i < a.Pares.Count; i++)
            {
                Par x = a.Pares[i], y = b.Pares[i];
                if (x.A != y.A || x.B != y.B || x.Estado != y.Estado || x.Mejor != y.Mejor || x.Por != y.Por || !IgualD(x.R, y.R) || !IgualD(x.EspectroDb, y.EspectroDb) || !IgualD(x.DifSeg, y.DifSeg))
                    return "pareja " + i + " (" + x.A + " " + x.B + ")";
            }
            if (a.Mejor.Count != b.Mejor.Count) return "mejores";
            foreach (KeyValuePair<string, string> kv in a.Mejor) { string v; if (!b.Mejor.TryGetValue(kv.Key, out v) || v != kv.Value) return "mejor de " + kv.Key; }
            if (a.Grupo.Count != b.Grupo.Count) return "grupos";
            foreach (KeyValuePair<string, int> kv in a.Grupo) { int v; if (!b.Grupo.TryGetValue(kv.Key, out v) || v != kv.Value) return "grupo de " + kv.Key; }
            return null;
        }
        private static int[] CuentaEstados(Estado e) { int[] c = new int[3]; foreach (Par p in e.Pares) c[p.Estado == 0 ? 0 : p.Estado > 0 ? 1 : 2]++; return c; }
        private static string Mb(long b) { return (b / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture); }

        private static int PruebaQ1(string[] a)
        {
            pBien = pMal = 0;
            try { ConvertidaNoSuple(); Q1(a.Length > 0 ? int.Parse(a[0], CultureInfo.InvariantCulture) : 25000); }
            catch (Exception ex) { Console.WriteLine("ERROR " + ex.GetType().Name + ": " + ex.Message + "\n" + ex.StackTrace); return 1; }
            Console.WriteLine((pMal == 0 ? "TODO BIEN" : "HAY FALLOS") + ": " + pBien + " bien, " + pMal + " mal");
            return pMal == 0 ? 0 : 1;
        }

        // (la 59) la que tiene mas agudos se pone en lugar de la otra si es un MP3 de verdad; si es un M4A con nombre .mp3 (su cabecera), cada una suena como es
        private static void ConvertidaNoSuple()
        {
            string buena = RocolaOs.Datos("q1-buena.mp3"), m4a = RocolaOs.Datos("q1-m4a.mp3");
            System.IO.File.WriteAllBytes(buena, new byte[] { 0xFF, 0xFB, 0x90, 0x64, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 });
            System.IO.File.WriteAllBytes(m4a, new byte[] { 0, 0, 0, 0x20, (byte)'f', (byte)'t', (byte)'y', (byte)'p', (byte)'M', (byte)'4', (byte)'A', (byte)' ', 0, 0, 0, 0, 0, 0, 0, 0 });
            short[] forma = new short[120]; for (int t = 0; t < forma.Length; t++) forma[t] = (short)(-200 + (int)(150 * Math.Sin(t * 0.2)));
            Func<string, float, KeyValuePair<Rec, RocolaOsMedidaNueva>> una = (ruta, corte) =>
            {
                RocolaOsMedidaNueva m = new RocolaOsMedidaNueva { Ruta = ruta, Segundos = 180.0, Lufs = -18.0, CorteHz = corte, Tercios = new float[RocolaOsMedidaNueva.Bandas] };
                for (int k = 0; k < m.Tercios.Length; k++) m.Tercios[k] = -30f - k * 0.3f;
                return new KeyValuePair<Rec, RocolaOsMedidaNueva>(new Rec { Ruta = ruta, Base = "t", Artista = "a", Hz = 44100, Forma = forma }, m);
            };
            var peor = una("/musica/q1-peor.mp3", 16000f); var fp = new RocolaOsCopiaFicha { CorteHz = 16000f, Huecos = 0 };
            foreach (string ruta in new[] { buena, m4a })
            {
                var mejor = una(ruta, 19000f); var fm = new RocolaOsCopiaFicha { CorteHz = 19000f, Huecos = 0 };
                Par x = Compara(peor.Key, peor.Value, fp, mejor.Key, mejor.Value, fm), y = Compara(mejor.Key, mejor.Value, fm, peor.Key, peor.Value, fp);
                bool vale = ruta == buena;
                PEs(x.Estado == 1 && y.Estado == 1 && x.Mejor == (vale ? 2 : 0) && y.Mejor == (vale ? 1 : 0), vale ? "la de mas agudos, MP3 de verdad: suena en lugar de la otra" : "la de mas agudos es un M4A con nombre .mp3: cada una suena como es", x.Por);
            }
            System.IO.File.Delete(buena); System.IO.File.Delete(m4a);
        }

        private static void Q1(int ngr)
        {
            Random rnd = new Random(53);
            List<List<Rec>> grupos = new List<List<Rec>>(); List<Rec> todos = new List<Rec>();
            Dictionary<string, RocolaOsMedidaNueva> med = new Dictionary<string, RocolaOsMedidaNueva>(StringComparer.Ordinal);
            Dictionary<string, RocolaOsCopiaFicha> fic = new Dictionary<string, RocolaOsCopiaFicha>(StringComparer.Ordinal);
            int pares = 0;
            for (int gi = 0; gi < ngr; gi++)
            {
                int n = gi % 25 == 0 ? 3 : 2;
                short[] baseForma = new short[120];
                for (int t = 0; t < baseForma.Length; t++) baseForma[t] = (short)(-200 + (int)(150 * Math.Sin(t * (0.2 + (gi % 7) * 0.03) + gi)));
                List<Rec> g = new List<Rec>();
                for (int k = 0; k < n; k++)
                {
                    Rec r = new Rec { Ruta = "/musica/G" + gi + "/c" + k + ".mp3", Base = "t" + gi, Artista = "a" + gi, Hz = 0 };
                    short[] f = (short[])baseForma.Clone();
                    if (gi % 5 == 4 && k == 1) for (int t = 0; t < f.Length; t++) f[t] = (short)(-200 + rnd.Next(150));   // (otra grabacion)
                    else for (int t = 0; t < f.Length; t += 9) f[t] += (short)rnd.Next(-3, 4);
                    r.Forma = f; g.Add(r); todos.Add(r);
                }
                grupos.Add(g); pares += n * (n - 1) / 2;
            }
            Console.WriteLine("== " + ngr + " grupos, " + todos.Count + " archivos, " + pares + " parejas");
            Func<Rec, int, RocolaOsMedidaNueva> medida = (r, k) =>
            {
                RocolaOsMedidaNueva m = new RocolaOsMedidaNueva { Ruta = r.Ruta, Segundos = 180.0 + (k == 2 ? 0.2 : 0.0), Lufs = -18.0, CorteHz = k == 0 ? 16000f : 19000f, Tercios = new float[RocolaOsMedidaNueva.Bandas] };
                int gi = int.Parse(r.Ruta.Substring(9, r.Ruta.IndexOf('/', 9) - 9));
                for (int b = 0; b < m.Tercios.Length; b++) m.Tercios[b] = -30f - b * 0.3f + (gi % 11 == 0 && k == 1 ? b * 0.2f : 0f) + (float)((k * 7 + b) % 3) * 0.05f;
                return m;
            };
            ValidaFn = (r, c) => { RocolaOsMedidaNueva m; return med.TryGetValue(r, out m) ? m : null; };
            Ficha = r => { RocolaOsCopiaFicha f; return fic.TryGetValue(r, out f) ? new RocolaOsCopiaFicha { Danos = f.Danos, Falsa = f.Falsa, CorteHz = f.CorteHz, Huecos = f.Huecos } : null; };
            HashSet<string> enG = new HashSet<string>(StringComparer.Ordinal); foreach (Rec r in todos) enG.Add(r.Ruta);
            Volatile.Write(ref enGrupos, enG);
            for (int i = 0; i < todos.Count; i++) if (i % 3 == 1) fic[todos[i].Ruta] = new RocolaOsCopiaFicha { Danos = 0, Falsa = 0, CorteHz = 0f, Huecos = i % 9 == 1 ? 1 : 0 };

            Action<int, int> mide = (de, hasta) => { for (int i = de; i < hasta && i < todos.Count; i++) { if (med.ContainsKey(todos[i].Ruta)) continue; med[todos[i].Ruta] = medida(todos[i], i % 3); Tocada(todos[i].Ruta); } };
            string[] pasos = { "todo por medir", "un 3 % medido", "la mitad medida", "todo medido", "una ficha cambia", "una medida de una cancion sin pareja", "nada cambia" };
            long memAntes = 0, memAhora = 0; double msAntes = 0, msAhora = 0;
            for (int paso = 0; paso < pasos.Length; paso++)
            {
                if (paso == 1) mide(0, todos.Count * 3 / 100);
                else if (paso == 2) mide(0, todos.Count / 2);
                else if (paso == 3) mide(0, todos.Count);
                else if (paso == 4) { for (int i = 0; i < 40; i++) fic[todos[i * 7].Ruta] = new RocolaOsCopiaFicha { Danos = 1, Falsa = 0, CorteHz = 0f, Huecos = 0 }; }
                else if (paso == 5)
                {
                    int v0 = Volatile.Read(ref VersionCopias);
                    Tocada("/musica/otra-cosa/sin-pareja.mp3");
                    int vSin = Volatile.Read(ref VersionCopias) - v0;
                    PEs(vSin == 0, "una medida de una cancion que no esta en ningun grupo no pide publicar", "subio " + vSin);
                    int v1 = Volatile.Read(ref VersionCopias);
                    Tocada(todos[3].Ruta);
                    PEs(Volatile.Read(ref VersionCopias) - v1 == 1, "una medida de una que si esta, si");
                }
                GC.Collect(); GC.WaitForPendingFinalizers();
                long m0 = GC.GetAllocatedBytesForCurrentThread(); long t0 = Stopwatch.GetTimestamp();
                Estado antes = PublicaAntes(grupos, 'A', todos.Count);
                long m1 = GC.GetAllocatedBytesForCurrentThread(); long t1 = Stopwatch.GetTimestamp();
                long pub0 = Publicaciones;
                Publica(grupos, 'A', todos.Count, paso == 0);   // (la primera vez es la pasada completa; despues, como entre foto y foto)
                long m2 = GC.GetAllocatedBytesForCurrentThread(); long t2 = Stopwatch.GetTimestamp();
                Estado ahora = Volatile.Read(ref estado);
                string d = Distinto(antes, ahora);
                int[] c = CuentaEstados(ahora);
                PEs(d == null, "paso «" + pasos[paso] + "»: el mismo estado (" + ahora.Pares.Count + " parejas: " + c[0] + " por medir, " + c[1] + " la misma, " + c[2] + " no; " + ahora.Mejor.Count + " con mejor, " + ahora.Grupo.Count + " en grupos)", d ?? "");
                long dAntes = m1 - m0, dAhora = m2 - m1; double mAntes = (t1 - t0) * 1000.0 / Stopwatch.Frequency, mAhora = (t2 - t1) * 1000.0 / Stopwatch.Frequency;
                Console.WriteLine("     MEMORIA antes " + Mb(dAntes) + " MB en " + mAntes.ToString("0", CultureInfo.InvariantCulture) + " ms; ahora " + Mb(dAhora) + " MB en " + mAhora.ToString("0", CultureInfo.InvariantCulture) + " ms" + (Publicaciones == pub0 ? " (sin rehacer el estado)" : ""));
                if (paso == 6) PEs(Publicaciones == pub0, "sin nada nuevo no se rehace el estado");
                if (paso == 6) PEs(dAhora < dAntes / 5, "sin nada nuevo pide menos de la quinta parte de memoria", (dAhora / 1024) + " KB contra " + (dAntes / 1024) + " KB");
                if (paso == 1) { memAntes = dAntes; memAhora = dAhora; msAntes = mAntes; msAhora = mAhora; }
            }
            Console.WriteLine("     (un 3 % medido: antes " + Mb(memAntes) + " MB y " + msAntes.ToString("0", CultureInfo.InvariantCulture) + " ms; ahora " + Mb(memAhora) + " MB y " + msAhora.ToString("0", CultureInfo.InvariantCulture) + " ms)");
            Par pm = new Par(); pm.PorMedir("/musica/x/Cancion Uno.mp3");
            PEs(pm.Por == "por medir (Cancion Uno.mp3)", "el texto de «por medir» sale igual al leerlo", pm.Por);
        }
    }
}
