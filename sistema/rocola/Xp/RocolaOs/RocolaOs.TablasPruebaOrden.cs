// LA PRUEBA DE LO NUEVO DE LAS TABLAS (la 55, encargo PM): rocola-xp --prueba-tablas-orden hash|orden|sello LISTA (LISTA: un archivo con una ruta por renglon)
//   hash   el numero de dispersion de RocolaOsHashOic contra el de .NET (string.GetNonRandomizedHashCodeOrdinalIgnoreCase) de «A|ruta» y «B|ruta» de cada
//          ruta, y de textos con todas las letras de 16 bits, pares sueltos y al azar: TODOS IGUALES
//   orden  dos diccionarios como la tabla de la medida, el de antes (llave «A|ruta», StringComparer.OrdinalIgnoreCase) y el de ahora (RocolaOsClaveMedida):
//          las mismas altas, cambios y bajas, y se recorren en el MISMO orden
//   sello  RocolaOsSelloArchivo.Mira contra FileInfo (Exists, Length, CreationTimeUtc y LastWriteTimeUtc) de cada ruta y de casos raros: TODOS IGUALES
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsTablasPruebaOrden
    {
        [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "GetNonRandomizedHashCodeOrdinalIgnoreCase")]
        private static extern int HashNet(string s);
        private static int bien, mal;
        private static void Es(bool ok, string que) { if (ok) bien++; else mal++; Console.WriteLine((ok ? "BIEN " : "MAL  ") + que); }

        internal static int Corre(string[] a)
        {
            if (a.Length < 2) { Console.Error.WriteLine("uso: --prueba-tablas-orden hash|orden|sello LISTA"); return 2; }
            List<string> rutas = new List<string>(File.ReadLines(a[1]));
            bien = mal = 0;
            if (a[0] == "hash") Hash(rutas);
            else if (a[0] == "orden") Orden(rutas);
            else if (a[0] == "sello") Sello(rutas);
            else { Console.Error.WriteLine("subcomando desconocido: " + a[0]); return 2; }
            Console.WriteLine((mal == 0 ? "TODO BIEN" : "HAY FALLOS") + ": " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

        private static void Hash(List<string> rutas)
        {
            int n = 0, distintos = 0; string primero = null;
            foreach (string r in rutas)
                foreach (char c in new[] { 'A', 'B', 'a', 'b' })
                {
                    n++;
                    if (RocolaOsHashOic.DeCadenaYRuta(c, r) != HashNet(c + "|" + r)) { distintos++; primero ??= c + "|" + r; }
                }
            Es(distintos == 0, "las " + rutas.Count + " rutas con A, B, a y b: " + n + " numeros, " + distintos + " distintos de .NET" + (primero != null ? " (" + primero + ")" : ""));
            // todas las letras de 16 bits, solas, en pares con ASCII delante y detras, y textos al azar de 0 a 600 letras (con sustitutos sueltos y pares)
            distintos = 0; n = 0; primero = null;
            Random rnd = new Random(55);
            for (int c = 0; c <= 0xFFFF; c++)
            {
                string[] casos = { ((char)c).ToString(), "x" + (char)c, "xy" + (char)c, "xyz" + (char)c + "w", (char)c + "/rocola/disco/musica/" + (char)c + ".mp3" };
                foreach (string s in casos) { n++; if (RocolaOsHashOic.De(s) != HashNet(s)) { distintos++; primero ??= "U+" + c.ToString("X4"); } }
            }
            for (int k = 0; k < 200000; k++)
            {
                int largo = rnd.Next(0, k % 10 == 0 ? 600 : 40);
                char[] t = new char[largo];
                for (int i = 0; i < largo; i++)
                {
                    int q = rnd.Next(10);
                    t[i] = q < 6 ? (char)rnd.Next(32, 127) : q < 8 ? (char)rnd.Next(0x80, 0x250) : q < 9 ? (char)rnd.Next(0xD800, 0xE000) : (char)rnd.Next(0, 0x10000);
                }
                string s = new string(t); n++;
                if (RocolaOsHashOic.De(s) != HashNet(s)) { distintos++; primero ??= "azar " + k; }
                foreach (char c in k % 5 == 0 ? new[] { 'B', 'a', 'é', '|' } : new[] { 'A' }) { n++; if (RocolaOsHashOic.DeCadenaYRuta(c, s) != HashNet(c + "|" + s)) { distintos++; primero ??= "azar " + c + "| " + k; } }
            }
            Es(distintos == 0, "textos de prueba (todas las letras de 16 bits y 200 000 al azar): " + n + " numeros, " + distintos + " distintos de .NET" + (primero != null ? " (" + primero + ")" : ""));
            // la igualdad: la de antes («A|ruta» sin mayusculas) y la de ahora
            int dif = 0; RocolaOsClaveMedidaIgual cmp = RocolaOsClaveMedidaIgual.Una;
            for (int k = 0; k + 1 < rutas.Count && k < 20000; k++)
            {
                string r1 = rutas[k], r2 = k % 3 == 0 ? rutas[k].ToUpperInvariant() : k % 3 == 1 ? rutas[k + 1] : rutas[k].ToLowerInvariant();
                foreach (char c1 in new[] { 'A', 'b' })
                    foreach (char c2 in new[] { 'a', 'B' })
                    {
                        bool antes = string.Equals(c1 + "|" + r1, c2 + "|" + r2, StringComparison.OrdinalIgnoreCase);
                        bool ahora = cmp.Equals(new RocolaOsClaveMedida(r1, c1), new RocolaOsClaveMedida(r2, c2));
                        if (antes != ahora) dif++;
                        if (ahora && cmp.GetHashCode(new RocolaOsClaveMedida(r1, c1)) != cmp.GetHashCode(new RocolaOsClaveMedida(r2, c2))) dif++;
                    }
            }
            Es(dif == 0, "la igualdad de las llaves es la de «A|ruta» sin mayusculas (y las iguales dan el mismo numero): " + dif + " distintas");
        }

        // las mismas operaciones que la tabla de la medida (Carga: altas y cambios en el orden del archivo; QuitaInvertidas: bajas; Pon: altas)
        private static void Orden(List<string> rutas)
        {
            ConcurrentDictionary<string, int> antes = new ConcurrentDictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            ConcurrentDictionary<RocolaOsClaveMedida, int> ahora = new ConcurrentDictionary<RocolaOsClaveMedida, int>(RocolaOsClaveMedidaIgual.Una);
            Random rnd = new Random(7); int v = 0;
            Action<string, char> pon = (r, c) => { v++; antes[c + "|" + r] = v; ahora[new RocolaOsClaveMedida(r, c)] = v; };
            for (int i = 0; i < rutas.Count; i++) { pon(rutas[i], 'B'); if (i % 3 == 0) pon(rutas[i], 'A'); }
            for (int i = 0; i < rutas.Count; i += 5) pon(rutas[i].ToUpperInvariant(), 'B');   // (cambios: la misma llave sin mayusculas)
            for (int i = 0; i < rutas.Count; i += 11) { antes.TryRemove("B|" + rutas[i], out _); ahora.TryRemove(new RocolaOsClaveMedida(rutas[i], 'B'), out _); }
            for (int i = 0; i < rutas.Count; i += 13) pon(rutas[i], 'B');
            for (int i = 0; i < 3000; i++) pon("spotify:track:" + rnd.Next(1000000).ToString("D7"), i % 2 == 0 ? 'A' : 'B');
            List<string> a = new List<string>(), b = new List<string>();
            foreach (KeyValuePair<string, int> kv in antes) a.Add(kv.Key + "=" + kv.Value);
            foreach (KeyValuePair<RocolaOsClaveMedida, int> kv in ahora) b.Add(kv.Key.Cadena + "|" + kv.Key.Ruta + "=" + kv.Value);
            int primera = -1; for (int i = 0; i < Math.Min(a.Count, b.Count); i++) if (!string.Equals(a[i], b[i], StringComparison.OrdinalIgnoreCase) || a[i].Substring(a[i].LastIndexOf('=')) != b[i].Substring(b[i].LastIndexOf('='))) { primera = i; break; }
            Es(a.Count == b.Count && primera < 0, "recorridos en el mismo orden: " + a.Count + " y " + b.Count + " llaves" + (primera >= 0 ? ", distintos desde la " + primera + ": «" + a[primera] + "» y «" + b[primera] + "»" : ""));
            List<int> va = new List<int>(antes.Values), vb = new List<int>(ahora.Values); bool igual = va.Count == vb.Count; for (int i = 0; igual && i < va.Count; i++) igual = va[i] == vb[i];
            Es(igual, "Values en el mismo orden (" + va.Count + ")");
        }

        private static void Sello(List<string> rutas)
        {
            // casos raros junto a las rutas: lo que no existe, una carpeta, enlaces (a un archivo, a una carpeta, roto), rutas que .NET normaliza
            string d = Path.Combine(Path.GetTempPath(), "rocola-sello-" + Environment.ProcessId);
            Directory.CreateDirectory(d);
            string f = Path.Combine(d, "uno.mp3"); File.WriteAllText(f, "hola");
            File.CreateSymbolicLink(Path.Combine(d, "enlace.mp3"), f);
            File.CreateSymbolicLink(Path.Combine(d, "roto.mp3"), Path.Combine(d, "no-esta.mp3"));
            Directory.CreateSymbolicLink(Path.Combine(d, "carpeta-enlace"), d);
            List<string> todas = new List<string>(rutas);
            if (rutas.Count > 0) { string r = rutas[0]; todas.Add(r.Replace("/", "//")); todas.Add(Path.GetDirectoryName(r) + "/./" + Path.GetFileName(r)); todas.Add(r + "/"); todas.Add(r + "x"); todas.Add(Path.GetDirectoryName(r)); }
            todas.Add(f); todas.Add(Path.Combine(d, "enlace.mp3")); todas.Add(Path.Combine(d, "roto.mp3")); todas.Add(Path.Combine(d, "carpeta-enlace")); todas.Add(d); todas.Add(Path.Combine(d, "no-esta.mp3"));
            todas.Add(Path.Combine(d, "uno.mp3", "dentro")); todas.Add("relativa.mp3"); todas.Add(""); todas.Add("/"); todas.Add(d + "/../" + Path.GetFileName(d) + "/uno.mp3"); todas.Add(d + "/ñandú\ud800.mp3");
            int distintas = 0, existen = 0; string primera = null;
            long r0 = RocolaOsSelloArchivo.Rapidas, l0 = RocolaOsSelloArchivo.Lentas;
            foreach (string r in todas)
            {
                bool e1; long la = 0, ca = 0, ea = 0;
                try { FileInfo fi = new FileInfo(r); e1 = fi.Exists; if (e1) { la = fi.Length; ca = fi.CreationTimeUtc.Ticks; ea = fi.LastWriteTimeUtc.Ticks; } }
                catch { e1 = false; la = ca = ea = 0; }
                long lb, cb, eb; bool e2 = RocolaOsSelloArchivo.Mira(r, out lb, out cb, out eb);
                if (e2) existen++;
                if (e1 != e2 || (e1 && (la != lb || ca != cb || ea != eb))) { distintas++; primera ??= r + " (FileInfo " + e1 + " " + la + " " + ca + " " + ea + "; ahora " + e2 + " " + lb + " " + cb + " " + eb + ")"; }
            }
            Es(distintas == 0, todas.Count + " rutas (" + rutas.Count + " de la lista y " + (todas.Count - rutas.Count) + " raras): " + existen + " existen, " + distintas + " distintas de FileInfo"
                + (primera != null ? ": " + primera : "") + "; con statx " + (RocolaOsSelloArchivo.Rapidas - r0) + ", con FileInfo " + (RocolaOsSelloArchivo.Lentas - l0));
            // lo que pide: FileInfo contra statx, todas las rutas de la lista una vez
            long b0 = GC.GetAllocatedBytesForCurrentThread(); long x;
            foreach (string r in rutas) { try { FileInfo fi = new FileInfo(r); if (fi.Exists) { x = fi.Length; x = fi.LastWriteTimeUtc.Ticks; } } catch { } }
            long b1 = GC.GetAllocatedBytesForCurrentThread();
            foreach (string r in rutas) RocolaOsSelloArchivo.Mira(r, out x, out _, out x);
            long b2 = GC.GetAllocatedBytesForCurrentThread();
            Console.WriteLine("     pide: FileInfo " + ((b1 - b0) / 1048576.0).ToString("0.0") + " MB, statx " + ((b2 - b1) / 1048576.0).ToString("0.000") + " MB (" + rutas.Count + " rutas)");
            try { Directory.Delete(d, true); } catch { }
        }
    }

    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraPruebaTablasOrden() { RocolaOsOrdenes.Si("--prueba-tablas-orden", RocolaOsTablasPruebaOrden.Corre); }
    }
}
