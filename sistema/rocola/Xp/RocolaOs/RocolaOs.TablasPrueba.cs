// LA PRUEBA DE LAS TABLAS (la 55, encargo PM): rocola-xp --prueba-tablas ... (con ROCOLA_DATOS: la carpeta con las tablas). Sirve igual con el programa
// de antes y con el de ahora (lo de dentro de cada tabla se mira por reflexion: los nombres de siempre), para comparar LO ESCRITO byte a byte:
//   carga SALIDA [LISTA]   lee las cinco tablas como al arrancar (la medida y las fichas con Carga; los huecos con Lee y Publica; las copias con Carga
//                          y Compacta; las letras con Lee: si los archivos vienen con renglones repetidos, cada una se compacta como en la rocola) y
//                          escribe en SALIDA lo que queda en memoria, EN SU ORDEN: cada renglon como lo escribiria la tabla (medida-orden.txt,
//                          ficha-orden.txt, huecos.txt, copias.txt, letras.txt), lo que da buscar cada ruta del archivo (medida-busca.txt con la A y
//                          la B, ficha-busca.txt) y lo que se publica de los huecos (huecos-publicado.txt). LISTA: las rutas de la biblioteca (se
//                          comparten antes de leer, como hace la biblioteca al arrancar).
//   mide TABLA [LISTA]     lee SOLO esa tabla (medida, ficha, huecos, copias o letras) y dice lo que pide y lo que queda vivo (con LISTA: las rutas
//                          de la biblioteca ya en memoria, como en la rocola: lo que la tabla comparte con ellas no cuenta como suyo) y lo que pide
//                          buscar cada ruta una vez (la medida y las fichas).
//   pasa LISTA             los huecos: Lee y una pasada de esas rutas (lo que hace el repaso al arrancar y cada 24 h): cuantas mide, lo que pide y tarda.
//   pasaletras LISTA       lo mismo con las letras de los MP3.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsTablasPrueba
    {
        private const DynamicallyAccessedMemberTypes Miembros = DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.NonPublicMethods | DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.NonPublicFields;
        private const BindingFlags Todo = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        [StructLayout(LayoutKind.Sequential)] private struct Ts { public long S; public long N; }
        [DllImport("libc", EntryPoint = "clock_gettime")] private static extern int Cg(int c, out Ts t);
        private static double Cpu() { Ts t; Cg(3, out t); return t.S * 1000.0 + t.N / 1e6; }   // (el procesador de este hilo, ms)
        private static string N(double v, string f) { return v.ToString(f, CultureInfo.InvariantCulture); }
        // LO QUE SALE de cada cosa: su huella sha256 (y el archivo, con ROCOLA_TABLAS_ESCRIBE=1), sin guardarlo entero en memoria
        private sealed class Sal : IDisposable
        {
            private readonly System.Security.Cryptography.IncrementalHash h = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256);
            private readonly StreamWriter w; private readonly string nombre; private long chars;
            internal readonly StringBuilder Sb = new StringBuilder();
            internal Sal(string carpeta, string nombre) { this.nombre = nombre; if (Environment.GetEnvironmentVariable("ROCOLA_TABLAS_ESCRIBE") == "1") w = new StreamWriter(Path.Combine(carpeta, nombre), false, new UTF8Encoding(false)); }
            internal void Suelta(bool siempre = false)
            {
                if (!siempre && Sb.Length < 1 << 20) return;
                string t = Sb.ToString(); Sb.Clear(); chars += t.Length;
                h.AppendData(Encoding.UTF8.GetBytes(t)); if (w != null) w.Write(t);
            }
            public void Dispose()
            {
                Suelta(true); if (w != null) w.Dispose();
                Console.WriteLine("SAL " + nombre + " letras=" + chars + " sha256=" + Convert.ToHexString(h.GetHashAndReset()).ToLowerInvariant());
            }
        }
        private static object Llama([DynamicallyAccessedMembers(Miembros)] Type t, string metodo, params object[] a) { return t.GetMethod(metodo, Todo).Invoke(null, a); }
        private static object Campo([DynamicallyAccessedMembers(Miembros)] Type t, string campo) { return t.GetField(campo, Todo).GetValue(null); }

        internal static int Corre(string[] a)
        {
            if (a.Length >= 2 && a[0] == "carga") return Carga(a[1], a.Length >= 3 ? a[2] : null);
            if (a.Length >= 2 && a[0] == "mide") return Mide(a[1], a.Length >= 3 ? a[2] : null);
            if (a.Length >= 2 && a[0] == "pasa") return Pasa(typeof(RocolaOsHuecos), a[1]);
            if (a.Length >= 2 && a[0] == "pasaletras") return Pasa(typeof(RocolaOsLetrasMp3), a[1]);
            Console.Error.WriteLine("uso: --prueba-tablas carga SALIDA [LISTA] | mide medida|ficha|huecos|copias|letras [LISTA] | pasa LISTA | pasaletras LISTA");
            return 2;
        }

        // las rutas de la biblioteca, como las tiene la rocola (el programa de ahora: por el almacen de rutas, como Track.Path; el de antes, tal cual)
        private static List<string> biblioteca;
        private static void Biblioteca(string lista)
        {
            if (lista == null) return;
            MethodInfo comparte = typeof(Form1).GetMethod("RocolaOsRutaCompartida", Todo);
            biblioteca = new List<string>();
            foreach (string r in File.ReadLines(lista)) biblioteca.Add(comparte != null ? (string)comparte.Invoke(null, new object[] { r }) : r);
        }
        private static List<string> RutasDe(string archivo, int columna)
        {
            List<string> l = new List<string>();
            if (!File.Exists(archivo)) return l;
            foreach (string r in File.ReadLines(archivo))
            {
                string[] c = r.Split('\t');
                if (c.Length > columna && c[columna].Length > 0) l.Add(c[columna]);
            }
            return l;
        }

        private static int Carga(string salida, string lista)
        {
            Directory.CreateDirectory(salida);
            Biblioteca(lista);
            string dm = RocolaOs.Datos("rocola_medida_nueva.txt"), df = RocolaOs.Datos("rocola_ficha.txt");
            List<string> rm = RutasDe(dm, 1), rf = RutasDe(df, 0);   // (antes de leer: la carga puede compactarlas)
            RocolaOsMedidaTabla.Carga();
            RocolaOsFichas.Carga();
            Llama(typeof(RocolaOsHuecos), "Lee"); Llama(typeof(RocolaOsHuecos), "Publica");
            Llama(typeof(RocolaOsCopias), "Carga");
            int renglones = (int)Campo(typeof(RocolaOsCopias), "renglones");
            IDictionary recs = (IDictionary)Campo(typeof(RocolaOsCopias), "recs");
            if (renglones > 200 && renglones > recs.Count * 3 / 2) Llama(typeof(RocolaOsCopias), "Compacta");   // (la regla de Corre, sin esperar a una pasada)
            Llama(typeof(RocolaOsLetrasMp3), "Lee");

            // LA MEDIDA: todas en el orden del diccionario (Todas A, Todas B, las de Spotify, las tuyas) y lo que da buscar cada ruta del archivo
            using (Sal o = new Sal(salida, "medida-orden.txt"))
            {
                foreach (char c in new[] { 'A', 'B' })
                {
                    o.Sb.Append("== Todas ").Append(c).Append('\n'); foreach (RocolaOsMedidaNueva m in RocolaOsMedidaTabla.Todas(c)) { RocolaOsMedidaTabla.Renglon(o.Sb, m); o.Suelta(); }
                    o.Sb.Append("== DeSpotify ").Append(c).Append('\n'); foreach (RocolaOsMedidaNueva m in RocolaOsMedidaTabla.DeSpotify(c)) { RocolaOsMedidaTabla.Renglon(o.Sb, m); o.Suelta(); }
                    o.Sb.Append("== Tuyas ").Append(c).Append('\n'); foreach (RocolaOsMedidaNueva m in RocolaOsMedidaTabla.Tuyas(c)) { RocolaOsMedidaTabla.Renglon(o.Sb, m); o.Suelta(); }
                }
                o.Sb.Append("== Cuantas ").Append(RocolaOsMedidaTabla.Cuantas).Append('\n');
            }
            using (Sal o = new Sal(salida, "medida-busca.txt"))
                foreach (string r in rm)
                    foreach (char c in new[] { 'A', 'B' }) { RocolaOsMedidaNueva m = RocolaOsMedidaTabla.Busca(r, c); if (m == null) o.Sb.Append(c).Append(" null ").Append(r).Append('\n'); else RocolaOsMedidaTabla.Renglon(o.Sb, m); o.Suelta(); }
            // LAS FICHAS
            using (Sal o = new Sal(salida, "ficha-orden.txt"))
            {
                foreach (RocolaOsFicha f in RocolaOsFichas.Todas) { f.Renglon(o.Sb); o.Sb.Append("  tramos=").Append(f.TramosN).Append(" danada=").Append(f.Danada).Append(" defecto=").Append(N(f.Defecto, "0.0")).Append('\n'); o.Suelta(); }
                o.Sb.Append("== Cuantas ").Append(RocolaOsFichas.Cuantas).Append('\n');
            }
            using (Sal o = new Sal(salida, "ficha-busca.txt"))
                foreach (string r in rf) { RocolaOsFicha f = RocolaOsFichas.Busca(r); if (f == null) o.Sb.Append("null ").Append(r).Append('\n'); else f.Renglon(o.Sb); o.Suelta(); }
            // LOS HUECOS, LAS COPIAS Y LAS LETRAS: lo de su diccionario, en su orden, con su Renglon
            Dicc(typeof(RocolaOsHuecos), "porRuta", salida, "huecos.txt");
            using (Sal o = new Sal(salida, "huecos-publicado.txt"))
            {
                foreach (string r in RutasDe(RocolaOs.Datos("rocola_huecos.txt"), 0)) o.Sb.Append(RocolaOsHuecos.TraeHuecos(r) ? '1' : '0');
                o.Sb.Append('\n').Append("medidas=").Append(RocolaOsHuecos.Medidas).Append(" con=").Append(RocolaOsHuecos.ConHuecosN).Append('\n');
            }
            using (Sal o = new Sal(salida, "copias.txt"))
                foreach (DictionaryEntry e in recs) { RocolaOsCopias.Renglon(o.Sb, (RocolaOsCopias.Rec)e.Value); o.Suelta(); }
            Dicc(typeof(RocolaOsLetrasMp3), "porRuta", salida, "letras.txt");
            Console.WriteLine("CARGA medida=" + RocolaOsMedidaTabla.Cuantas + " fichas=" + RocolaOsFichas.Cuantas + " huecos=" + ((IDictionary)Campo(typeof(RocolaOsHuecos), "porRuta")).Count
                + " copias=" + recs.Count + " letras=" + ((IDictionary)Campo(typeof(RocolaOsLetrasMp3), "porRuta")).Count);
            GC.KeepAlive(biblioteca);
            return 0;
        }
        // un diccionario privado (ruta -> Entrada) escrito con el Renglon(sb, ruta, entrada) de su clase, en el orden en que se recorre
        private static void Dicc([DynamicallyAccessedMembers(Miembros)] Type t, string campo, string salida, string nombre)
        {
            IDictionary d = (IDictionary)Campo(t, campo);
            MethodInfo renglon = null;
            foreach (MethodInfo m in t.GetMethods(Todo)) if (m.Name == "Renglon" && m.GetParameters().Length == 3) renglon = m;
            using (Sal o = new Sal(salida, nombre))
                foreach (DictionaryEntry e in d) { renglon.Invoke(null, new object[] { o.Sb, (string)e.Key, e.Value }); o.Suelta(); }
        }

        // ---------------------------------------------------------------- lo que cuesta leer una tabla
        private static long Vivo() { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); return GC.GetTotalMemory(true); }
        private static int Mide(string tabla, string lista)
        {
            Biblioteca(lista);
            long m0 = Vivo(), a0 = GC.GetTotalAllocatedBytes(true); int g0 = GC.CollectionCount(0);
            double c0 = Cpu(); Stopwatch sw = Stopwatch.StartNew();
            int n;
            switch (tabla)
            {
                case "medida": RocolaOsMedidaTabla.Carga(); n = RocolaOsMedidaTabla.Cuantas; break;
                case "ficha": RocolaOsFichas.Carga(); n = RocolaOsFichas.Cuantas; break;
                case "huecos": Llama(typeof(RocolaOsHuecos), "Lee"); Llama(typeof(RocolaOsHuecos), "Publica"); n = ((IDictionary)Campo(typeof(RocolaOsHuecos), "porRuta")).Count; break;
                case "copias": Llama(typeof(RocolaOsCopias), "Carga"); n = ((IDictionary)Campo(typeof(RocolaOsCopias), "recs")).Count; break;
                case "letras": Llama(typeof(RocolaOsLetrasMp3), "Lee"); n = ((IDictionary)Campo(typeof(RocolaOsLetrasMp3), "porRuta")).Count; break;
                default: Console.Error.WriteLine("tabla desconocida: " + tabla); return 2;
            }
            double cpu = Cpu() - c0, reloj = sw.Elapsed.TotalMilliseconds;
            long a1 = GC.GetTotalAllocatedBytes(true); int g1 = GC.CollectionCount(0);
            long m1 = Vivo();
            string busca = "";
            if (tabla == "medida" || tabla == "ficha")
            {
                List<string> rutas = RutasDe(RocolaOs.Datos(tabla == "medida" ? "rocola_medida_nueva.txt" : "rocola_ficha.txt"), tabla == "medida" ? 1 : 0);
                long b0 = GC.GetTotalAllocatedBytes(true); double cb = Cpu(); int hay = 0;
                foreach (string r in rutas)
                {
                    if (tabla == "medida") { if (RocolaOsMedidaTabla.Busca(r, 'A') != null) hay++; if (RocolaOsMedidaTabla.Busca(r, 'B') != null) hay++; }
                    else if (RocolaOsFichas.Busca(r) != null) hay++;
                }
                busca = " | busca " + rutas.Count + (tabla == "medida" ? " rutas en A y B" : " rutas") + " (halladas " + hay + "): cpu_ms=" + N(Cpu() - cb, "0") + " pide_mb=" + N((GC.GetTotalAllocatedBytes(true) - b0) / 1048576.0, "0.0");
            }
            Console.WriteLine("MIDE " + tabla + " renglones=" + n + " cpu_ms=" + N(cpu, "0") + " reloj_ms=" + N(reloj, "0") + " pide_mb=" + N((a1 - a0) / 1048576.0, "0.0")
                + " vivo_mb=" + N((m1 - m0) / 1048576.0, "0.0") + " bytes_por_renglon=" + N(n > 0 ? (m1 - m0) / (double)n : 0, "0") + " gc0=" + (g1 - g0) + busca);
            GC.KeepAlive(biblioteca);
            return 0;
        }

        // ---------------------------------------------------------------- una pasada del repaso (huecos o letras), con todo ya medido
        private static int Pasa([DynamicallyAccessedMembers(Miembros)] Type t, string lista)
        {
            List<string> rutas = new List<string>(File.ReadLines(lista));
            Biblioteca(lista);
            if (biblioteca != null) rutas = biblioteca;
            Llama(t, "Lee");
            if (t == typeof(RocolaOsHuecos)) Llama(t, "Publica");
            long m0 = Vivo(), a0 = GC.GetTotalAllocatedBytes(true); double c0 = Cpu(); Stopwatch sw = Stopwatch.StartNew();
            int nuevas = (int)Llama(t, "Pasa", rutas);
            double cpu = Cpu() - c0, reloj = sw.Elapsed.TotalMilliseconds; long a1 = GC.GetTotalAllocatedBytes(true);
            Console.WriteLine("PASA " + t.Name + " rutas=" + rutas.Count + " nuevas=" + nuevas + " cpu_ms=" + N(cpu, "0") + " reloj_ms=" + N(reloj, "0") + " pide_mb=" + N((a1 - a0) / 1048576.0, "0.0")
                + " entradas=" + ((IDictionary)Campo(t, "porRuta")).Count);
            GC.KeepAlive(m0);
            return 0;
        }
    }

    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraPruebaTablas() { RocolaOsOrdenes.Si("--prueba-tablas", RocolaOsTablasPrueba.Corre); }
    }
}
