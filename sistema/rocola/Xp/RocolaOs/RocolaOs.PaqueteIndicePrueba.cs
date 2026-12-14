// LA PRUEBA DEL INDICE DEL PAQUETE DE PORTADAS (14-12-2026, la 55, PP: el paquete completo, 158 798 portadas en 25 partes; RocolaOs.ParedPortadas.cs,
// RocolaOsPgPaquete). `rocola-xp --prueba-paquete-indice PAQUETE [CATALOGO] [VUELTAS]` corre aqui y acaba el programa. Sin pantalla ni hilos.
// PAQUETE: una carpeta con las partes (rocola_portadas_NN.pak y su «.ok»), como las deja la bajada; CATALOGO: la carpeta de un catalogo
// (rocola_catalogo.tsv.gz) cuyos MBID tambien se preguntan. Compara el indice compacto de ahora con EL DE ANTES (PqiAntes: copiado tal cual de la base,
// cc55639b; solo para comparar, la pared no lo usa):
//   1. LO QUE CUESTA cargar el indice (CargaIndice) con las partes de PAQUETE: lo que tarda, lo que pide y lo que se queda en la memoria, y otra vez sin
//      que nada cambie; y lo que tarda preguntar (Tiene) por cada MBID del catalogo;
//   2. LAS MISMAS RESPUESTAS con el paquete: cuantas portadas y que partes; de cada renglon de cada tabla (y de cada MBID del catalogo) lo que da Tiene
//      escrito de 16 maneras (minusculas, mayusculas, con guiones, de mas y de menos, con una letra que no es hexadecimal...) y lo que dice el indice
//      (la parte, el desplazamiento y el largo); unos MBID raros (null, vacio, solo guiones, 40 y 41 caracteres, cifras de otros alfabetos...); y lo que
//      saca Extrae (los mismos bytes) de una muestra;
//   3. LO MISMO CON PARTES RARAS hechas aqui: el mismo MBID en dos partes y dos veces en la misma, renglones que no valen (largo de 0, 1 y mas de 2 MB, fuera
//      de la parte), una parte sin «.ok», otra que no empieza con «RPK1», otra con un indice que no cabe, otra corta, una vacia, nombres que se ordenan raro;
//   4. LA BAJADA, PARTE POR PARTE: las partes de PAQUETE puestas una a una (como la bajada del bar), cada una con DOS CargaIndice (como BajaParte y Mira), y
//      despues una que llega fuera de orden, una reemplazada por otra con el mismo nombre, una que se quita, y lo que hace BajaParte antes de reemplazar una
//      parte (anularla) y CargaIndice sin que nada cambie: lo mismo en cada paso (y la pared se rearma cuando antes: ManoSig), y lo que pide toda la bajada.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraPruebaPaqueteIndice() { RocolaOsOrdenes.Si("--prueba-paquete-indice", RocolaOsPqiPrueba); }

        private static int pqiBien, pqiMal;
        private static void PqiEs(bool ok, string que, string dato = "") { if (ok) pqiBien++; else pqiMal++; Console.WriteLine((ok ? "BIEN " : "MAL  ") + que + (dato.Length > 0 ? "  (" + dato + ")" : "")); }
        private static double PqiMed(List<double> l) { l.Sort(); return l[l.Count / 2]; }
        private static long PqiMed(List<long> l) { l.Sort(); return l[l.Count / 2]; }
        private static string PqiF(double v) { return v.ToString("0.0", CultureInfo.InvariantCulture); }
        private static void PqiLimpia() { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }

        private static int RocolaOsPqiPrueba(string[] a)
        {
            if (a.Length < 1) { Console.Error.WriteLine("uso: rocola-xp --prueba-paquete-indice CARPETA_DEL_PAQUETE [CARPETA_DEL_CATALOGO|-] [VUELTAS]"); return 2; }
            string paq = Path.GetFullPath(a[0]);
            string catDir = a.Length > 1 && a[1] != "-" ? a[1] : null;
            int vueltas = a.Length > 2 ? int.Parse(a[2], CultureInfo.InvariantCulture) : 3;
            pqiBien = pqiMal = 0;
            string tmp = Path.Combine(Path.GetTempPath(), "rocola-pqi-" + Environment.ProcessId.ToString(CultureInfo.InvariantCulture));
            try
            {
                if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
                Directory.CreateDirectory(tmp);
                // los MBID de las tablas de PAQUETE (en el orden de las partes) y, si hay, los de los discos del catalogo
                List<string> deTablas = PqiMbidsDeTablas(paq);
                List<string> delCatalogo = new List<string>();
                if (catDir != null)
                {
                    string err;
                    byte[] datos = RocolaOsPgDescarga.Descomprime(File.ReadAllBytes(Path.Combine(catDir, "rocola_catalogo.tsv.gz")), out err);
                    RocolaOsPgCatalogo c = datos == null ? null : RocolaOsPgIndexa(datos, out err);
                    if (c == null) { Console.WriteLine("ERROR el catalogo: " + err); return 1; }
                    foreach (char l in c.Bloques.Keys) foreach (RocolaOsPgArtista ar in RocolaOsPgLeeLetraAntes(c, l)) foreach (RocolaOsPgDisco d in ar.Discos) delCatalogo.Add(d.Mbid);
                    pgpAniosAntes.Clear();
                }
                Console.WriteLine("paquete " + paq + ": " + deTablas.Count + " renglones en sus tablas; " + delCatalogo.Count + " discos del catalogo; " + vueltas + " vueltas (la mediana)");

                // 1. LO QUE CUESTA
                List<double> msA = new List<double>(), msN = new List<double>(), msN2 = new List<double>(), msA2 = new List<double>();
                List<long> pideA = new List<long>(), pideN = new List<long>(), pideN2 = new List<long>(), quedaA = new List<long>(), quedaN = new List<long>();
                for (int v = 0; v < vueltas; v++)
                {
                    PqiAntes.Suelta(); RocolaOsPgPaquete.PruebaSuelta(); PqiLimpia();
                    long m0 = GC.GetTotalMemory(true), b0 = GC.GetAllocatedBytesForCurrentThread(); Stopwatch sw = Stopwatch.StartNew();
                    PqiAntes.CargaIndice(paq);
                    msA.Add(sw.Elapsed.TotalMilliseconds); pideA.Add(GC.GetAllocatedBytesForCurrentThread() - b0); quedaA.Add(GC.GetTotalMemory(true) - m0);
                    b0 = GC.GetAllocatedBytesForCurrentThread(); sw.Restart();
                    PqiAntes.CargaIndice(paq);
                    msA2.Add(sw.Elapsed.TotalMilliseconds);
                    PqiAntes.Suelta(); PqiLimpia();
                    RocolaOsPgPaquete.PruebaCarpeta(paq);
                    m0 = GC.GetTotalMemory(true); b0 = GC.GetAllocatedBytesForCurrentThread(); sw.Restart();
                    RocolaOsPgPaquete.CargaIndice();
                    msN.Add(sw.Elapsed.TotalMilliseconds); pideN.Add(GC.GetAllocatedBytesForCurrentThread() - b0); quedaN.Add(GC.GetTotalMemory(true) - m0);
                    b0 = GC.GetAllocatedBytesForCurrentThread(); sw.Restart();
                    RocolaOsPgPaquete.CargaIndice();   // (otra vez, sin que nada cambie: lo de cada mirada y lo de BajaParte y Mira seguidos)
                    msN2.Add(sw.Elapsed.TotalMilliseconds); pideN2.Add(GC.GetAllocatedBytesForCurrentThread() - b0);
                }
                Console.WriteLine("CARGAR EL INDICE (" + RocolaOsPgPaquete.Discos + " portadas en " + RocolaOsPgPaquete.Partes + " partes): antes " + PqiF(PqiMed(msA)) + " ms, pide " + (PqiMed(pideA) / 1024) + " KB y se queda "
                    + (PqiMed(quedaA) / 1024) + " KB; ahora " + PqiF(PqiMed(msN)) + " ms, pide " + (PqiMed(pideN) / 1024) + " KB y se queda " + (PqiMed(quedaN) / 1024) + " KB");
                Console.WriteLine("OTRA VEZ SIN CAMBIOS: antes " + PqiF(PqiMed(msA2)) + " ms (lo rehace entero), ahora " + PqiF(PqiMed(msN2)) + " ms y pide " + (PqiMed(pideN2) / 1024) + " KB (no rehace nada)");
                PqiEs(PqiMed(quedaN) * 3 < PqiMed(quedaA), "el indice nuevo se queda con menos de la tercera parte de la memoria del de antes", (PqiMed(quedaN) / 1024) + " KB contra " + (PqiMed(quedaA) / 1024));
                PqiEs(PqiMed(pideN2) < 1024 * 1024, "cargar el indice otra vez sin que nada cambie no pide (casi) nada", (PqiMed(pideN2) / 1024) + " KB");
                // PREGUNTAR: cada MBID del catalogo (o de las tablas), como el armado de las letras
                PqiAntes.CargaIndice(paq);
                List<string> pregunta = delCatalogo.Count > 0 ? delCatalogo : deTablas;
                List<double> nsA = new List<double>(), nsN = new List<double>(); int siA = 0, siN = 0; long pideT = 0;
                for (int v = 0; v < vueltas; v++)
                {
                    long b0 = GC.GetAllocatedBytesForCurrentThread();
                    nsA.Add(PqiMideTiene(pregunta, false, out siA)); nsN.Add(PqiMideTiene(pregunta, true, out siN));
                    pideT = GC.GetAllocatedBytesForCurrentThread() - b0;
                }
                Console.WriteLine("PREGUNTAR (Tiene) por " + pregunta.Count + " MBID (" + siN + " a la mano): antes " + PqiF(PqiMed(nsA)) + " ns por pregunta, ahora " + PqiF(PqiMed(nsN)) + " ns (pide " + pideT + " bytes)");
                PqiEs(siA == siN && pideT < 1024, "preguntar da lo mismo y no pide memoria", siA + " y " + siN + "; " + pideT + " bytes en " + pregunta.Count + " preguntas");

                // 2. LAS MISMAS RESPUESTAS con el paquete
                string d2 = PqiCompara("el paquete", deTablas, delCatalogo);
                PqiEs(d2 == null, "con el paquete: " + RocolaOsPgPaquete.Discos + " portadas, las mismas partes y lo mismo en Tiene (16 maneras de escribir cada uno de " + (deTablas.Count + delCatalogo.Count) + " MBID) y en el indice", d2 ?? "");
                string dx = PqiComparaExtrae(deTablas, 397, Path.Combine(tmp, "ex"));
                PqiEs(dx == null, "Extrae saca lo mismo (los mismos bytes) en una muestra de " + (deTablas.Count / 397 + 1) + " y en unos que no estan", dx ?? "");

                // 3. PARTES RARAS
                string raro = Path.Combine(tmp, "raro"); Directory.CreateDirectory(raro);
                List<string> deRaro = PqiArmaRaras(raro);
                PqiAntes.Suelta(); RocolaOsPgPaquete.PruebaSuelta(); PqiAntes.CargaIndice(raro); RocolaOsPgPaquete.PruebaCarpeta(raro); RocolaOsPgPaquete.CargaIndice();
                string d3 = PqiCompara("las partes raras", deRaro, null);
                PqiEs(d3 == null, "con las partes raras: " + RocolaOsPgPaquete.Discos + " portadas en " + RocolaOsPgPaquete.Partes + " partes, lo mismo (" + deRaro.Count + " renglones)", d3 ?? "");
                string dx3 = PqiComparaExtrae(deRaro, 1, Path.Combine(tmp, "ex3"));
                PqiEs(dx3 == null, "con las partes raras, Extrae saca lo mismo en todas", dx3 ?? "");

                // 4. LA BAJADA, PARTE POR PARTE
                PqiBajada(paq, Path.Combine(tmp, "bajada"), deTablas);
            }
            finally
            {
                PqiAntes.Suelta(); RocolaOsPgPaquete.PruebaSuelta();
                try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch { }
            }
            Console.WriteLine((pqiMal == 0 ? "TODO BIEN" : "HAY FALLOS") + ": " + pqiBien + " bien, " + pqiMal + " mal");
            return pqiMal == 0 ? 0 : 1;
        }

        // lo que tarda preguntar (Tiene) por cada MBID de la lista, en ns por pregunta: con el indice de antes o con el de ahora (optimizado de entrada, sin
        // los niveles del compilador: lo que se mide es la pregunta, como en NativeAOT)
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveOptimization)]
        private static double PqiMideTiene(List<string> l, bool nuevo, out int si)
        {
            Stopwatch sw = Stopwatch.StartNew(); int k = 0;
            if (nuevo) { for (int i = 0; i < l.Count; i++) if (RocolaOsPgPaquete.Tiene(l[i].AsSpan())) k++; }
            else { for (int i = 0; i < l.Count; i++) if (PqiAntes.Tiene(l[i].AsSpan())) k++; }
            si = k;
            return sw.Elapsed.TotalMilliseconds * 1e6 / Math.Max(1, l.Count);
        }
        // los MBID (32 cifras en minusculas) de las tablas de las partes de una carpeta, como las lee CargaIndice (las que tienen «.ok», por nombre), validas o no; o de una parte
        private static List<string> PqiMbidsDeTablas(string dir)
        {
            List<string> l = new List<string>();
            List<string> nombres = new List<string>();
            if (File.Exists(dir)) nombres.Add(dir);   // (una parte sola)
            else foreach (string f in Directory.GetFiles(dir, "rocola_portadas_*.pak")) if (File.Exists(f + ".ok")) nombres.Add(f);
            nombres.Sort(StringComparer.Ordinal);
            foreach (string f in nombres)
            {
                byte[] b = File.ReadAllBytes(f);
                if (b.Length < 8 || b[0] != (byte)'R') continue;
                long n = BitConverter.ToUInt32(b, 4);
                for (long i = 0; i < n && 8 + i * 24 + 16 <= b.Length; i++) l.Add(Convert.ToHexString(b, (int)(8 + i * 24), 16).ToLowerInvariant());
            }
            return l;
        }

        // las 16 maneras de escribir un MBID (validas y no)
        private static string[] PqiManeras(string m)
        {
            if (m == null || m.Length != 32) return new[] { m };
            string g = m.Substring(0, 8) + "-" + m.Substring(8, 4) + "-" + m.Substring(12, 4) + "-" + m.Substring(16, 4) + "-" + m.Substring(20);
            return new[]
            {
                m, m.ToUpperInvariant(), g, g.ToUpperInvariant(), m.Substring(0, 16).ToUpperInvariant() + m.Substring(16),
                "--------" + m, "---------" + m, m.Replace("a", "-a"), " " + m, m + " ", m.Substring(0, 31), m + "0", m.Substring(0, 31) + "g",
                m.Substring(0, 10) + "١" + m.Substring(11), "-" + g + "-", m.Substring(1) + m[0],
            };
        }
        // la primera diferencia entre el indice de antes (PqiAntes, ya cargado) y el de ahora (RocolaOsPgPaquete, ya cargado); null: iguales
        private static string PqiCompara(string que, List<string> mbids, List<string> otros)
        {
            if (PqiAntes.Cuantas != RocolaOsPgPaquete.Discos) return que + ": " + PqiAntes.Cuantas + " portadas antes y " + RocolaOsPgPaquete.Discos + " ahora";
            string[] pa = PqiAntes.Partes, pn = RocolaOsPgPaquete.PruebaPartes();
            if (pa.Length != pn.Length) return que + ": " + pa.Length + " partes antes y " + pn.Length + " ahora";
            for (int i = 0; i < pa.Length; i++) if (!string.Equals(pa[i], pn[i], StringComparison.Ordinal)) return que + ": la parte " + i + " es «" + pa[i] + "» antes y «" + pn[i] + "» ahora";
            foreach (List<string> l in new[] { mbids, otros })
            {
                if (l == null) continue;
                foreach (string m in l)
                {
                    foreach (string x in PqiManeras(m))
                    {
                        if (PqiAntes.Tiene(x.AsSpan()) != RocolaOsPgPaquete.Tiene(x) || PqiAntes.Tiene(x.AsSpan()) != RocolaOsPgPaquete.Tiene(x.AsSpan())) return que + ": Tiene(«" + x + "»)";
                        int p1, p2; uint o1, o2, l1, l2;
                        bool h1 = PqiAntes.Busca(x, out p1, out o1, out l1), h2 = RocolaOsPgPaquete.PruebaBusca(x.AsSpan(), out p2, out o2, out l2);
                        if (h1 != h2 || p1 != p2 || o1 != o2 || l1 != l2) return que + ": el indice de «" + x + "»: antes " + h1 + " " + p1 + "/" + o1 + "/" + l1 + ", ahora " + h2 + " " + p2 + "/" + o2 + "/" + l2;
                    }
                }
            }
            // los raros
            string[] raros = { null, "", "-", new string('-', 32), new string('-', 40), new string('0', 32), new string('f', 32), new string('F', 32), new string('0', 40), new string('0', 41),
                "0000000000000000000000000000000-", "٠١٢٣٤٥٦٧٨٩٠١٢٣٤٥٦٧٨٩٠١٢٣٤٥٦٧٨٩٠١",
                "０１２３４５６７８９０１２３４５６７８９０１２３４５６７８９０１",
                "0123456789abcdef0123456789abcdeG", "0123456789abcdef0123456789abcdeİ", "\0" + new string('a', 31), new string('a', 32) + "\0", "12345678-1234-1234-1234-123456789abc",
                "12345678-1234-1234-1234-123456789ab", "{12345678-1234-1234-1234-123456789abc}" };
            // y cada caracter de 0 a 65535 en el lugar 10 de un MBID que esta (si lo hay) y de uno que no: la tabla de las cifras
            {
                string uno = mbids != null && mbids.Count > 0 && mbids[0] != null && mbids[0].Length == 32 ? mbids[0] : new string('a', 32);
                foreach (string b in new[] { uno, "0123456789abcdef0123456789abcdef" })
                    for (int ch = 0; ch < 65536; ch++)
                    {
                        string x = b.Substring(0, 10) + (char)ch + b.Substring(11), y = b + (char)ch;
                        if (PqiAntes.Tiene(x.AsSpan()) != RocolaOsPgPaquete.Tiene(x) || PqiAntes.Tiene(y.AsSpan()) != RocolaOsPgPaquete.Tiene(y)) return que + ": Tiene con el caracter " + ch;
                    }
            }
            foreach (string x in raros)
            {
                if (PqiAntes.Tiene(x == null ? default : x.AsSpan()) != RocolaOsPgPaquete.Tiene(x)) return que + ": Tiene de un raro (" + (x == null ? "null" : "«" + x + "»") + ")";
                if (PqiAntes.Extrae(x, "/nada/" + "x.jpg") != RocolaOsPgPaquete.Extrae(x, "/nada/x.jpg")) return que + ": Extrae de un raro";
            }
            return null;
        }
        // Extrae (de antes y de ahora, cada uno a su carpeta) una de cada 'cada' y unos que no estan: lo que devuelve y los bytes
        private static string PqiComparaExtrae(List<string> mbids, int cada, string dir)
        {
            string da = Path.Combine(dir, "antes"), dn = Path.Combine(dir, "ahora");
            Directory.CreateDirectory(da); Directory.CreateDirectory(dn);
            List<string> l = new List<string>();
            for (int i = 0; i < mbids.Count; i += cada) l.Add(mbids[i]);
            if (mbids.Count > 0) l.Add(mbids[mbids.Count - 1]);
            l.Add("00000000000000000000000000000001"); l.Add(new string('e', 31) + "1");
            try
            {
                for (int i = 0; i < l.Count; i++)
                {
                    foreach (string m in new[] { l[i], l[i].ToUpperInvariant() })
                    {
                        string fa = Path.Combine(da, i + ".jpg"), fn = Path.Combine(dn, i + ".jpg");
                        long ra = PqiAntes.Extrae(m, fa), rn = RocolaOsPgPaquete.Extrae(m, fn);
                        if (ra != rn) return "Extrae(«" + m + "»): " + ra + " antes y " + rn + " ahora";
                        if (ra > 0)
                        {
                            byte[] ba = File.ReadAllBytes(fa), bn = File.ReadAllBytes(fn);
                            if (ba.Length != ra || !ba.AsSpan().SequenceEqual(bn)) return "Extrae(«" + m + "»): otros bytes";
                        }
                        else if (File.Exists(fa) || File.Exists(fn)) return "Extrae(«" + m + "»): dio 0 y dejo un archivo";
                        try { File.Delete(fa); File.Delete(fn); } catch { }
                    }
                }
            }
            finally { try { Directory.Delete(dir, true); } catch { } }
            return null;
        }

        // UNA PARTE a mano: «RPK1», n y la tabla (MBID, desplazamiento, largo) de las entradas; despues, JPEG chiquitos inventados donde dice cada renglon (si cabe)
        private struct PqiRen { internal string M; internal long Off; internal long Len; }
        private static void PqiParte(string ruta, List<PqiRen> r, long relleno, uint nDice = uint.MaxValue, string magia = "RPK1", bool ok = true)
        {
            long tam = 8 + r.Count * 24L + relleno;
            byte[] b = new byte[tam];
            Encoding.ASCII.GetBytes(magia, 0, 4, b, 0);
            BitConverter.TryWriteBytes(b.AsSpan(4), nDice == uint.MaxValue ? (uint)r.Count : nDice);
            for (int i = 0; i < r.Count; i++)
            {
                int o = 8 + i * 24;
                Convert.FromHexString(r[i].M).CopyTo(b, o);
                BitConverter.TryWriteBytes(b.AsSpan(o + 16), (uint)r[i].Off); BitConverter.TryWriteBytes(b.AsSpan(o + 20), (uint)r[i].Len);
                if (r[i].Off >= 0 && r[i].Off + r[i].Len <= tam && r[i].Len >= 2) { b[r[i].Off] = 0xFF; b[r[i].Off + 1] = 0xD8; for (long k = 2; k < r[i].Len; k++) b[r[i].Off + k] = (byte)(i * 7 + k); }
            }
            File.WriteAllBytes(ruta, b);
            if (ok) File.WriteAllText(ruta + ".ok", "x\n");
        }
        private static string PqiM(int n) { return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(BitConverter.GetBytes(n)), 0, 16).ToLowerInvariant(); }
        // LAS PARTES RARAS: devuelve los MBID de sus tablas (para preguntar por todos)
        private static List<string> PqiArmaRaras(string dir)
        {
            List<string> todos = new List<string>();
            List<PqiRen> l;
            long cuerpo;
            // _01: normal, con el mismo MBID dos veces (gana el primero), renglones que no valen (largo 0, 1, de mas de 2 MB y fuera de la parte) y un MBID que solo esta
            //      bien en la _02 (aqui su renglon no vale: gana el de la _02)
            l = new List<PqiRen>(); cuerpo = 0;
            for (int i = 0; i < 40; i++) { l.Add(new PqiRen { M = PqiM(i), Off = 8 + 46 * 24 + cuerpo, Len = 50 + i }); cuerpo += 50 + i; }
            l.Add(new PqiRen { M = PqiM(3), Off = 8 + 46 * 24, Len = 60 });                    // otra vez el 3 (no cuenta)
            l.Add(new PqiRen { M = PqiM(100), Off = 8 + 46 * 24, Len = 0 });                   // largo 0
            l.Add(new PqiRen { M = PqiM(101), Off = 8 + 46 * 24, Len = 1 });                   // largo 1
            l.Add(new PqiRen { M = PqiM(102), Off = 8 + 46 * 24, Len = 2 * 1024 * 1024 + 1 }); // de mas de 2 MB
            l.Add(new PqiRen { M = PqiM(103), Off = 8 + 46 * 24 + cuerpo - 10, Len = 20 });     // se sale de la parte
            l.Add(new PqiRen { M = PqiM(104), Off = 8 + 46 * 24, Len = 2 });                   // el mas chico que vale
            PqiParte(Path.Combine(dir, "rocola_portadas_01.pak"), l, cuerpo);
            // _02: repite unos de la _01 (gana la _01), trae bien los 100 a 103 y unos suyos
            l = new List<PqiRen>(); cuerpo = 0;
            foreach (int k in new[] { 0, 5, 39, 100, 101, 102, 103, 200, 201, 202 }) { l.Add(new PqiRen { M = PqiM(k), Off = 8 + 10 * 24 + cuerpo, Len = 30 + k % 7 }); cuerpo += 30 + k % 7; }
            PqiParte(Path.Combine(dir, "rocola_portadas_02.pak"), l, cuerpo);
            // _03 sin «.ok» (no cuenta), _04 que no empieza con RPK1, _05 con un n que no cabe, _06 vacia (vale, sin portadas), _07 con un n de mas de 4 000 000
            l = new List<PqiRen> { new PqiRen { M = PqiM(300), Off = 32, Len = 10 }, new PqiRen { M = PqiM(0), Off = 32, Len = 10 } };
            PqiParte(Path.Combine(dir, "rocola_portadas_03.pak"), l, 20, ok: false);
            PqiParte(Path.Combine(dir, "rocola_portadas_04.pak"), new List<PqiRen> { new PqiRen { M = PqiM(301), Off = 32, Len = 10 } }, 20, magia: "RPK2");
            PqiParte(Path.Combine(dir, "rocola_portadas_05.pak"), new List<PqiRen> { new PqiRen { M = PqiM(302), Off = 32, Len = 10 } }, 20, nDice: 1000);
            PqiParte(Path.Combine(dir, "rocola_portadas_06.pak"), new List<PqiRen>(), 0);
            PqiParte(Path.Combine(dir, "rocola_portadas_07.pak"), new List<PqiRen> { new PqiRen { M = PqiM(303), Off = 32, Len = 10 } }, 20, nDice: 4000001);
            // _08: de menos de 8 bytes
            File.WriteAllBytes(Path.Combine(dir, "rocola_portadas_08.pak"), new byte[] { (byte)'R', (byte)'P', (byte)'K' }); File.WriteAllText(Path.Combine(dir, "rocola_portadas_08.pak.ok"), "x");
            // nombres que se ordenan raro (Ordinal): «_10» antes que «_9», «_A» antes que «_a»; el mismo MBID en las tres (gana la primera por nombre)
            foreach (string nom in new[] { "rocola_portadas_9.pak", "rocola_portadas_10.pak", "rocola_portadas_A.pak", "rocola_portadas_a.pak" })
            {
                l = new List<PqiRen> { new PqiRen { M = PqiM(400), Off = 56, Len = 12 + nom.Length }, new PqiRen { M = PqiM(401 + nom.Length), Off = 56, Len = 10 } };
                PqiParte(Path.Combine(dir, nom), l, 40);
            }
            // y un MBID con los 16 bits de arriba iguales a otros (el mismo cajon del directorio) y los de abajo distintos, en mayusculas y minusculas
            l = new List<PqiRen>();
            for (int i = 0; i < 30; i++) l.Add(new PqiRen { M = "abcd" + PqiM(500 + i).Substring(4), Off = 8 + 31 * 24, Len = 5 });
            l.Add(new PqiRen { M = "abcd" + new string('0', 28), Off = 8 + 31 * 24, Len = 5 });
            PqiParte(Path.Combine(dir, "rocola_portadas_zz.pak"), l, 20);
            todos.AddRange(PqiMbidsDeTablas(dir));
            for (int i = 0; i < 600; i++) todos.Add(PqiM(i));
            todos.Add("abcd" + new string('f', 28)); todos.Add(new string('f', 32)); todos.Add(new string('0', 32));
            return todos;
        }

        // 4. LA BAJADA: las partes una a una (enlaces a las de PAQUETE), con dos CargaIndice cada vez; despues fuera de orden, reemplazada, quitada y anulada
        private static void PqiBajada(string paq, string dir, List<string> deTablas)
        {
            List<string> partes = new List<string>();
            foreach (string f in Directory.GetFiles(paq, "rocola_portadas_*.pak")) if (File.Exists(f + ".ok")) partes.Add(f);
            partes.Sort(StringComparer.Ordinal);
            // lo que pide y tarda toda la bajada, con lo de antes y con lo de ahora (cada uno solo)
            foreach (bool nuevo in new[] { false, true })
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
                Directory.CreateDirectory(dir);
                PqiAntes.Suelta(); RocolaOsPgPaquete.PruebaSuelta(); RocolaOsPgPaquete.PruebaCarpeta(dir); PqiLimpia();
                int g0 = GC.CollectionCount(0), g1 = GC.CollectionCount(1), g2 = GC.CollectionCount(2); TimeSpan pa = GC.GetTotalPauseDuration();
                long b0 = GC.GetAllocatedBytesForCurrentThread(); Stopwatch sw = Stopwatch.StartNew();
                if (nuevo) RocolaOsPgPaquete.CargaIndice(); else PqiAntes.CargaIndice(dir);
                foreach (string f in partes)
                {
                    PqiPon(f, dir);
                    if (nuevo) { RocolaOsPgPaquete.CargaIndice(); RocolaOsPgPaquete.CargaIndice(); }
                    else { PqiAntes.CargaIndice(dir); PqiAntes.CargaIndice(dir); }
                }
                Console.WriteLine("LA BAJADA de " + partes.Count + " partes (" + (2 * partes.Count + 1) + " CargaIndice), " + (nuevo ? "ahora" : "antes") + ": " + PqiF(sw.Elapsed.TotalMilliseconds) + " ms, pidio "
                    + ((GC.GetAllocatedBytesForCurrentThread() - b0) / 1048576) + " MB, limpiezas " + (GC.CollectionCount(0) - g0) + "/" + (GC.CollectionCount(1) - g1) + "/" + (GC.CollectionCount(2) - g2)
                    + ", pausas " + PqiF((GC.GetTotalPauseDuration() - pa).TotalMilliseconds) + " ms");
            }
            // paso por paso, las dos juntas: lo mismo en cada paso y la pared avisada (ManoSig) las mismas veces
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            PqiAntes.Suelta(); RocolaOsPgPaquete.PruebaSuelta(); RocolaOsPgPaquete.PruebaCarpeta(dir);
            string dif = null; int pasos = 0, avisosA = 0, avisosN = 0;
            Action paso = delegate
            {
                for (int k = 0; k < 2; k++)
                {
                    long m0 = Interlocked.Read(ref RocolaOsPgPortadas.ManoSigValor);
                    RocolaOsPgPaquete.CargaIndice();
                    bool avisoN = Interlocked.Read(ref RocolaOsPgPortadas.ManoSigValor) != m0, avisoA = PqiAntes.CargaIndice(dir);
                    if (avisoA) avisosA++; if (avisoN) avisosN++;
                    if (dif == null && avisoA != avisoN) dif = "paso " + pasos + ": la pared " + (avisoA ? "se avisaba" : "no se avisaba") + " antes y ahora no";
                }
                pasos++;
            };
            Func<string, string> mira = delegate (string que)
            {
                if (dif != null) return dif;
                List<string> mb = new List<string>(PqiMbidsDeTablas(dir));
                for (int i = 0; i < 200 && i < deTablas.Count; i++) mb.Add(deTablas[i * (deTablas.Count / 200)]);
                return PqiComparaMin(que, mb);
            };
            paso();
            foreach (string f in partes) { PqiPon(f, dir); paso(); if (dif == null) dif = mira("con " + Path.GetFileName(f)); }
            int puestas = partes.Count;
            PqiEs(dif == null, "la bajada parte por parte (" + puestas + " partes, " + 2 * pasos + " CargaIndice): lo mismo en cada paso y la pared avisada las mismas veces (" + avisosN + ")", dif ?? "");
            if (partes.Count >= 3)
            {
                // fuera de orden: se quita la segunda y vuelve despues de la tercera (ahora su nombre va antes que una que ya estaba)
                string f1 = partes[1];
                File.Delete(Path.Combine(dir, Path.GetFileName(f1))); paso(); if (dif == null) dif = mira("sin la segunda");
                PqiPon(f1, dir); paso(); if (dif == null) dif = mira("con la segunda otra vez (fuera de orden)");
                // reemplazada: la ultima, con el contenido de la primera, con el mismo nombre (como la bajada: otro archivo y despues el cambio de nombre)
                string ult = Path.Combine(dir, Path.GetFileName(partes[partes.Count - 1])), t = ult + ".t";
                File.Copy(partes[0], t, true); File.Move(t, ult, true); paso(); if (dif == null) dif = mira("con la ultima reemplazada");
                // y de vuelta
                File.Copy(partes[partes.Count - 1], t, true); File.Move(t, ult, true); paso(); if (dif == null) dif = mira("con la ultima de vuelta");
                // sin su «.ok» (no cuenta)
                File.Delete(ult + ".ok"); paso(); if (dif == null) dif = mira("sin el .ok de la ultima");
                File.WriteAllText(ult + ".ok", "x\n"); paso(); if (dif == null) dif = mira("con el .ok de la ultima");
                PqiEs(dif == null, "fuera de orden, reemplazada, de vuelta, sin y con su «.ok»: lo mismo en cada paso", dif ?? "");
                // ANULADA (BajaParte antes de reemplazar una parte) y CargaIndice sin que nada cambie: la parte vuelve (como antes, que lo rehacia entero)
                string seg = Path.Combine(dir, Path.GetFileName(partes[1]));
                string[] antesDe = RocolaOsPgPaquete.PruebaPartes();
                RocolaOsPgPaquete.PruebaAnula(seg); PqiAntes.Anula(seg);
                string[] anuladas = RocolaOsPgPaquete.PruebaPartes();
                string uno = null;
                foreach (string m in PqiMbidsDeTablas(seg)) { uno = m; break; }
                string ex = Path.Combine(dir, "x.jpg");
                long r0 = uno == null ? -1 : RocolaOsPgPaquete.Extrae(uno, ex), r0a = uno == null ? -1 : PqiAntes.Extrae(uno, ex);
                paso(); if (dif == null) dif = mira("anulada y otra vez");
                string[] despues = RocolaOsPgPaquete.PruebaPartes();
                long r1 = uno == null ? -1 : RocolaOsPgPaquete.Extrae(uno, ex);
                try { File.Delete(ex); } catch { }
                PqiEs(dif == null && Array.IndexOf(anuladas, null) >= 0 && r0 == 0 && r0a == 0 && r1 > 0 && despues.Length == antesDe.Length && Array.IndexOf(despues, null) < 0 && Array.IndexOf(despues, seg) >= 0,
                    "una parte anulada (BajaParte) no se saca (0) y CargaIndice sin cambios la devuelve (se saca otra vez)", dif ?? ("anulada " + r0 + "/" + r0a + ", despues " + r1));
            }
            PqiAntes.Suelta(); RocolaOsPgPaquete.PruebaSuelta();
            try { Directory.Delete(dir, true); } catch { }
        }
        private static void PqiPon(string f, string dir)
        {
            string d = Path.Combine(dir, Path.GetFileName(f));
            if (File.Exists(d)) File.Delete(d);
            File.CreateSymbolicLink(d, f);
            File.Copy(f + ".ok", d + ".ok", true);
        }
        // lo mismo que PqiCompara, sin las 16 maneras (solo minusculas y mayusculas con guiones): para cada paso de la bajada
        private static string PqiComparaMin(string que, List<string> mbids)
        {
            if (PqiAntes.Cuantas != RocolaOsPgPaquete.Discos) return que + ": " + PqiAntes.Cuantas + " portadas antes y " + RocolaOsPgPaquete.Discos + " ahora";
            string[] pa = PqiAntes.Partes, pn = RocolaOsPgPaquete.PruebaPartes();
            if (pa.Length != pn.Length) return que + ": " + pa.Length + " partes antes y " + pn.Length + " ahora";
            for (int i = 0; i < pa.Length; i++) if (!string.Equals(pa[i], pn[i], StringComparison.Ordinal)) return que + ": la parte " + i;
            foreach (string m in mbids)
            {
                string g = m.Substring(0, 8) + "-" + m.Substring(8, 4) + "-" + m.Substring(12, 4) + "-" + m.Substring(16, 4) + "-" + m.Substring(20);
                foreach (string x in new[] { m, g.ToUpperInvariant() })
                {
                    int p1, p2; uint o1, o2, l1, l2;
                    bool h1 = PqiAntes.Busca(x, out p1, out o1, out l1), h2 = RocolaOsPgPaquete.PruebaBusca(x.AsSpan(), out p2, out o2, out l2);
                    if (h1 != h2 || p1 != p2 || o1 != o2 || l1 != l2 || h2 != RocolaOsPgPaquete.Tiene(x)) return que + ": el indice de «" + x + "»";
                }
            }
            return null;
        }

        // ================================================================= EL INDICE DE ANTES (solo para comparar; copiado tal cual de la base, cc55639b) ==========
        // (sin la bitacora ni el estado; CargaIndice devuelve si antes se avisaba a la pared, «cambio»)
        private static class PqiAntes
        {
            private struct Ent { internal int Parte; internal uint Off, Len; }
            private static readonly object cerrojo = new object();
            private static Dictionary<string, Ent> indice = new Dictionary<string, Ent>(StringComparer.Ordinal);
            private static string[] partes = new string[0];
            internal static int Cuantas { get { lock (cerrojo) return indice.Count; } }
            internal static string[] Partes { get { lock (cerrojo) return (string[])partes.Clone(); } }
            internal static void Suelta() { lock (cerrojo) { indice = new Dictionary<string, Ent>(StringComparer.Ordinal); partes = new string[0]; } }
            internal static void Anula(string ruta) { lock (cerrojo) { for (int i = 0; i < partes.Length; i++) if (string.Equals(partes[i], ruta, StringComparison.Ordinal)) partes[i] = null; } }
            internal static string Clave(string mbid)
            {
                if (string.IsNullOrEmpty(mbid) || mbid.Length > 40) return null;
                StringBuilder sb = new StringBuilder(32);
                foreach (char c in mbid)
                {
                    if (c == '-') continue;
                    char m = c >= 'A' && c <= 'F' ? (char)(c + 32) : c;
                    if (!((m >= '0' && m <= '9') || (m >= 'a' && m <= 'f'))) return null;
                    sb.Append(m);
                }
                return sb.Length == 32 ? sb.ToString() : null;
            }
            internal static bool Tiene(ReadOnlySpan<char> mbid)
            {
                if (mbid.IsEmpty || mbid.Length > 40) return false;
                Span<char> k = stackalloc char[32];
                int n = 0;
                foreach (char c in mbid)
                {
                    if (c == '-') continue;
                    char m = c >= 'A' && c <= 'F' ? (char)(c + 32) : c;
                    if (!((m >= '0' && m <= '9') || (m >= 'a' && m <= 'f')) || n == 32) return false;
                    k[n++] = m;
                }
                if (n != 32) return false;
                lock (cerrojo) return indice.GetAlternateLookup<ReadOnlySpan<char>>().ContainsKey(k);
            }
            internal static bool Busca(string mbid, out int parte, out uint off, out uint len)
            {
                parte = -1; off = len = 0;
                string k = Clave(mbid); if (k == null) return false;
                Ent e; lock (cerrojo) { if (!indice.TryGetValue(k, out e)) return false; }
                parte = e.Parte; off = e.Off; len = e.Len; return true;
            }
            internal static bool CargaIndice(string dir)
            {
                if (dir == null || !Directory.Exists(dir)) return false;
                List<string> nombres = new List<string>();
                foreach (string f in Directory.GetFiles(dir, "rocola_portadas_*.pak")) if (File.Exists(f + ".ok")) nombres.Add(f);
                nombres.Sort(StringComparer.Ordinal);
                Dictionary<string, Ent> nuevo = new Dictionary<string, Ent>(StringComparer.Ordinal);
                List<string> validas = new List<string>();
                foreach (string f in nombres)
                {
                    try
                    {
                        using (FileStream s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.Read))
                        {
                            byte[] cab = new byte[8];
                            if (s.Read(cab, 0, 8) != 8 || cab[0] != (byte)'R' || cab[1] != (byte)'P' || cab[2] != (byte)'K' || cab[3] != (byte)'1') { continue; }
                            uint n = BitConverter.ToUInt32(cab, 4);
                            if (n > 4000000 || 8L + n * 24 > s.Length) { continue; }
                            byte[] tab = new byte[n * 24];
                            int leido = 0; while (leido < tab.Length) { int k = s.Read(tab, leido, tab.Length - leido); if (k <= 0) break; leido += k; }
                            if (leido != tab.Length) continue;
                            int parte = validas.Count;
                            for (int i = 0; i < n; i++)
                            {
                                int o = i * 24;
                                string clave = Convert.ToHexString(tab, o, 16).ToLowerInvariant();
                                uint off = BitConverter.ToUInt32(tab, o + 16), len = BitConverter.ToUInt32(tab, o + 20);
                                if (len < 2 || len > 2 * 1024 * 1024 || (long)off + len > s.Length) continue;
                                if (!nuevo.ContainsKey(clave)) nuevo[clave] = new Ent { Parte = parte, Off = off, Len = len };
                            }
                            validas.Add(f);
                        }
                    }
                    catch (Exception) { }
                }
                bool cambio;
                lock (cerrojo)
                {
                    cambio = nuevo.Count != indice.Count || validas.Count != partes.Length;
                    indice = nuevo; partes = validas.ToArray();
                }
                return cambio;
            }
            internal static long Extrae(string mbid, string ruta)
            {
                string k = Clave(mbid);
                if (k == null) return 0;
                Ent e; string parte;
                lock (cerrojo)
                {
                    if (!indice.TryGetValue(k, out e) || e.Parte >= partes.Length) return 0;
                    parte = partes[e.Parte];
                }
                if (parte == null) return 0;
                byte[] b = null;
                try
                {
                    int largo = (int)e.Len;
                    b = System.Buffers.ArrayPool<byte>.Shared.Rent(largo);
                    using (FileStream s = new FileStream(parte, FileMode.Open, FileAccess.Read, FileShare.Read))
                    {
                        if ((long)e.Off + e.Len > s.Length) return 0;
                        s.Seek(e.Off, SeekOrigin.Begin);
                        int leido = 0; while (leido < largo) { int n = s.Read(b, leido, largo - leido); if (n <= 0) break; leido += n; }
                        if (leido != largo) return 0;
                    }
                    lock (cerrojo)
                    {
                        Ent e2;
                        if (!indice.TryGetValue(k, out e2) || e2.Parte != e.Parte || e2.Off != e.Off || e2.Len != e.Len || e.Parte >= partes.Length || !string.Equals(partes[e.Parte], parte, StringComparison.Ordinal)) return 0;
                    }
                    if (b[0] != 0xFF || b[1] != 0xD8) return 0;
                    RocolaOsPgDescarga.EscribeAtomico(ruta, b, largo, !RocolaOsPgPortadas.EspacioPropio);
                    return largo;
                }
                catch (Exception) { return 0; }
                finally { if (b != null) System.Buffers.ArrayPool<byte>.Shared.Return(b); }
            }
        }
    }
}
