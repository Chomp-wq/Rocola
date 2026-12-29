// LA FIRMA DE LA BIBLIOTECA SIN UN OBJETO POR ARCHIVO (8-12-2026, la 55, encargo PB; MEMORIA-R2-3 de la revision R2).
// Para usar la biblioteca guardada (rocola_biblioteca.txt) XP primero comprueba que el disco no cambio: recorre TODAS las carpetas de la musica y apunta en
// una firma (RootSigCaptured y FirmaCarpeta de Codigo/Form1.Biblioteca.cs) la ruta y la fecha de cada carpeta y la ruta, el tamano y la fecha de cada archivo.
// Lo hacia con un FileInfo por archivo (y su FullName y su Name) y dos ToString: con la biblioteca del bar (8 434 carpetas, 118 000 canciones) unos 70-80 MB
// pedidos y 1,4-2,8 s del camino a «biblioteca lista» (mas de la mitad), antes de poder usar nada.
// AQUI LA MISMA FIRMA, letra por letra, sin objetos por archivo: la misma enumeracion de .NET (FileSystemEnumerator con las opciones de GetFiles() y de
// GetDirectories: las de EnumerationOptions.Compatible, sin saltar ningun atributo ni entrar en las subcarpetas), UNA vez por carpeta para los archivos y las
// subcarpetas (XP la leia dos veces: GetFiles y GetDirectories), lo de cada archivo (el nombre, el tamano y la fecha que da la misma entrada de la
// enumeracion) en bufers que se reusan, el mismo orden (el mismo Array.Sort con la misma comparacion por nombre sin mayusculas, sobre los indices: el mismo
// algoritmo con las mismas respuestas da el mismo orden, tambien en los empates), la ruta entera como la da .NET (Path.Join de la carpeta y el nombre, aqui
// en un bufer con Path.TryJoin), los numeros escritos en la pila con TryFormat en vez de ToString (las mismas cifras), las subcarpetas con la misma ruta que
// da GetDirectories (ToSpecifiedFullPath) y en su orden, y la memoria del recorrido (memo.Remember: las mismas cadenas en el mismo orden, solo cuando XP
// las guardaria) y lo que se apila, como antes.
// ANTE CUALQUIER DUDA, LO DE SIEMPRE: si algo falla (la carpeta no se puede leer, un archivo sin datos, un nombre que no cabe...) no se apunta NADA de esta
// carpeta y FirmaCarpeta la hace como siempre (con sus errores, que tambien van en la firma). Gancho g1230 (RootSigCaptured, Codigo/Form1.Biblioteca.cs).
// La prueba: --prueba-firma CARPETA... (la firma con lo de antes y con lo de ahora, y la memoria del recorrido, iguales).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Enumeration;

namespace Rocola
{
    public partial class Form1
    {
        // (las pruebas) true: la firma la hace solo lo de antes (FirmaCarpeta)
        internal static volatile bool RocolaOsFirmaDeAntes;
        // (las pruebas) cuantas carpetas hizo lo de ahora y cuantas paso a lo de antes
        internal static long RocolaOsFirmaHechas, RocolaOsFirmaDevueltas;
        internal static List<string> RocolaOsFirmaDevueltasDonde;   // (las pruebas) cuales, y por que (null: no se apunta)
        private static void RocolaOsFirmaDevuelve(string dir, string por) { RocolaOsFirmaAparte(dir); RocolaOsFirmaDevueltas++; List<string> l = RocolaOsFirmaDevueltasDonde; if (l != null) lock (l) l.Add(dir + " (" + por + ")"); }

        // lo de un archivo: donde esta su nombre en el bufer de letras, su tamano y su fecha (ticks UTC)
        private struct RocolaOsFirmaArchivo { internal int Ini, Largo; internal long Bytes, Ticks; }
        // los bufers de un hilo (el que arma la biblioteca; si otro firmara a la vez, los suyos)
        private sealed class RocolaOsFirmaBufer
        {
            internal char[] Letras = new char[8192];
            internal int NLetras;
            internal RocolaOsFirmaArchivo[] Arch = new RocolaOsFirmaArchivo[128];
            internal int N;
            internal int[] Orden = new int[128];
            internal char[] Ruta = new char[1024];
            internal string Raiz;        // la carpeta como la ve la enumeracion (la de cada entrada: Path.Join con el nombre da el FullName de antes)
            internal bool Mal;
            internal readonly List<string> Subs = new List<string>();   // las subcarpetas, como las da Directory.GetDirectories (ToSpecifiedFullPath)
            internal Comparison<int> Compara;
            internal RocolaOsFirmaBufer() { Compara = ComparaNombres; }
            internal ReadOnlySpan<char> Nombre(int i) { return new ReadOnlySpan<char>(Letras, Arch[i].Ini, Arch[i].Largo); }
            // la misma respuesta que StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name) (Ordinal.CompareStringIgnoreCase en los dos)
            private int ComparaNombres(int a, int b) { return a == b ? 0 : Nombre(a).CompareTo(Nombre(b), StringComparison.OrdinalIgnoreCase); }
        }
        [ThreadStatic] private static RocolaOsFirmaBufer rocolaOsFirmaBufer;

        // LA ENUMERACION de una carpeta, UNA SOLA VEZ para las dos cosas que XP leia en dos: los archivos, como DirectoryInfo.GetFiles()
        // (FileSystemEnumerableFactory.FileInfos: lo que no es carpeta, con un enlace a carpeta contado como carpeta; de cada uno se copia al bufer lo que
        // daria su FileInfo, en vez de hacerlo), y las subcarpetas, como Directory.GetDirectories (FileSystemEnumerableFactory.UserDirectories: lo que es
        // carpeta, con la ruta de ToSpecifiedFullPath; las dos cosas en el orden de la enumeracion, como antes cada una en la suya). Las dos de XP usaban
        // las mismas opciones (EnumerationOptions.Compatible) sobre la misma carpeta: la misma lista de entradas.
        private sealed class RocolaOsFirmaEnumera : FileSystemEnumerator<int>
        {
            // EnumerationOptions.Compatible, la de DirectoryInfo.GetFiles() y Directory.GetDirectories: sin saltar atributos, sin ignorar lo inaccesible, sin subcarpetas
            private static readonly EnumerationOptions Opciones = new EnumerationOptions { MatchType = MatchType.Win32, AttributesToSkip = 0, IgnoreInaccessible = false, RecurseSubdirectories = false };
            private readonly RocolaOsFirmaBufer b;
            internal RocolaOsFirmaEnumera(string dir, RocolaOsFirmaBufer buf) : base(dir, Opciones) { b = buf; }
            protected override int TransformEntry(ref FileSystemEntry entry)
            {
                if (b.Mal) return 0;
                if (entry.IsDirectory) { b.Subs.Add(entry.ToSpecifiedFullPath()); return 0; }
                if (b.Raiz == null) b.Raiz = entry.Directory.ToString();
                else if (!entry.Directory.SequenceEqual(b.Raiz)) { b.Mal = true; return 0; }
                ReadOnlySpan<char> nombre = entry.FileName;
                long bytes = entry.Length;
                DateTimeOffset fecha = entry.LastWriteTimeUtc;
                // (con un fallo al mirar el archivo -se borro, sin permiso, ruta de mas-, la enumeracion no lanza y da la fecha de la nada: lo de siempre,
                // que si lanza, decide)
                if (fecha.UtcTicks <= RocolaOsFirmaSinFecha) { b.Mal = true; return 0; }
                if (b.N == b.Arch.Length) Array.Resize(ref b.Arch, b.N * 2);
                if (b.NLetras + nombre.Length > b.Letras.Length) Array.Resize(ref b.Letras, Math.Max(b.Letras.Length * 2, b.NLetras + nombre.Length));
                nombre.CopyTo(new Span<char>(b.Letras, b.NLetras, nombre.Length));
                b.Arch[b.N++] = new RocolaOsFirmaArchivo { Ini = b.NLetras, Largo = nombre.Length, Bytes = bytes, Ticks = fecha.UtcTicks };
                b.NLetras += nombre.Length;
                return 0;
            }
        }
        // la fecha que da .NET cuando no pudo mirar el archivo (DateTime.FromFileTimeUtc(0), 1-1-1601): lo de ahi para abajo no se fia
        private static readonly long RocolaOsFirmaSinFecha = DateTime.FromFileTimeUtc(0).Ticks;

        // (la 68) LAS CARPETAS QUE VE UNA FIRMA, con su fecha, y UN RESUMEN SOLO DE LOS NOMBRES (carpetas y archivos), para quien las pida en su hilo
        // (RocolaOs.Arranque68.cs). El resumen es una suma: no depende del orden. Una carpeta que pasa a FirmaCarpeta se apunta igual (RocolaOsFirmaAparte)
        [ThreadStatic] private static List<KeyValuePair<string, long>> rocolaOsFirmaCarpetas;
        [ThreadStatic] private static bool rocolaOsFirmaCarpetasMal;
        [ThreadStatic] private static ulong rocolaOsFirmaNombres;
        private static void RocolaOsFirmaColecta() { rocolaOsFirmaCarpetas = new List<KeyValuePair<string, long>>(9000); rocolaOsFirmaCarpetasMal = false; rocolaOsFirmaNombres = 0; }
        private static List<KeyValuePair<string, long>> RocolaOsFirmaColectadas(out ulong nombres)
        {
            List<KeyValuePair<string, long>> l = rocolaOsFirmaCarpetas; rocolaOsFirmaCarpetas = null; nombres = rocolaOsFirmaNombres;
            return rocolaOsFirmaCarpetasMal || l == null || l.Count == 0 ? null : l;
        }
        // el resumen de un nombre dentro de su carpeta (letra por letra: cambiar solo una mayuscula tambien es otro nombre)
        private static ulong RocolaOsFirmaNombre(ulong carpeta, ReadOnlySpan<char> nombre)
        {
            ulong h = carpeta;
            for (int i = 0; i < nombre.Length; i++) { h ^= nombre[i]; h *= 1099511628211UL; }
            h ^= 0xff; return h * 1099511628211UL;
        }
        // una carpeta que hace FirmaCarpeta: su fecha y sus nombres tambien van (lo que no se deja listar, sin nombres: igual las dos veces)
        private static void RocolaOsFirmaAparte(string dir)
        {
            if (rocolaOsFirmaCarpetas == null) return;
            try
            {
                long stamp = Directory.GetLastWriteTimeUtc(dir).Ticks;
                ulong c = RocolaOsFirmaNombre(1469598103934665603UL, dir), suma = c;
                try { foreach (string x in Directory.GetFiles(dir)) suma += RocolaOsFirmaNombre(c, Path.GetFileName(x.AsSpan())); }
                catch (Exception) { }
                rocolaOsFirmaNombres += suma;
                rocolaOsFirmaCarpetas.Add(new KeyValuePair<string, long>(dir, stamp));
            }
            catch { rocolaOsFirmaCarpetasMal = true; }
        }

        // LO DE UNA CARPETA EN LA FIRMA, como FirmaCarpeta. true: hecho (h, filesN, la memoria y lo que se apila, al dia); false: no se toco nada (hazlo
        // con FirmaCarpeta)
        private static bool RocolaOsFirmaCarpeta(string dir, ScanDirectoryMemo memo, bool metadataEnumerada, Stack<string> pendientes, ref ulong h, ref long filesN)
        {
            if (!metadataEnumerada || RocolaOsFirmaDeAntes) { RocolaOsFirmaAparte(dir); return false; }
            RocolaOsFirmaBufer b = rocolaOsFirmaBufer ?? (rocolaOsFirmaBufer = new RocolaOsFirmaBufer());
            b.N = 0; b.NLetras = 0; b.Raiz = null; b.Mal = false; b.Subs.Clear();
            try
            {
                long stamp = Directory.GetLastWriteTimeUtc(dir).Ticks;
                ulong hl = h; long fl = filesN;
                RocolaOsFirmaHash(ref hl, dir); RocolaOsFirmaHashNumero(ref hl, stamp);
                using (RocolaOsFirmaEnumera en = new RocolaOsFirmaEnumera(dir, b)) { while (en.MoveNext()) { } }
                if (b.Mal) { RocolaOsFirmaDevuelve(dir, "un archivo sin datos"); return false; }
                int n = b.N;
                // la memoria del recorrido: las rutas en el orden de la enumeracion, solo si XP las guardaria (las mismas cadenas: FileInfo.FullName)
                string[] captured = null;
                if (memo != null && memo.CanCapture(n))
                {
                    captured = new string[n];
                    for (int i = 0; i < n; i++) captured[i] = Path.Join(b.Raiz, b.Nombre(i));
                }
                if (b.Orden.Length < n) b.Orden = new int[Math.Max(n, b.Orden.Length * 2)];
                int[] orden = b.Orden;
                for (int i = 0; i < n; i++) orden[i] = i;
                // (Array.Sort(T[], Comparison) y Span.Sort(Comparison) son el mismo ArraySortHelper<T>.Sort sobre los n primeros)
                new Span<int>(orden, 0, n).Sort(b.Compara);
                for (int k = 0; k < n; k++)
                {
                    int i = orden[k]; fl++;
                    ReadOnlySpan<char> nombre = b.Nombre(i);
                    int largo;
                    while (!Path.TryJoin(b.Raiz, nombre, b.Ruta, out largo)) b.Ruta = new char[b.Ruta.Length * 2];
                    RocolaOsFirmaHash(ref hl, new ReadOnlySpan<char>(b.Ruta, 0, largo));
                    RocolaOsFirmaHashNumero(ref hl, b.Arch[i].Bytes);
                    RocolaOsFirmaHashNumero(ref hl, b.Arch[i].Ticks);
                }
                string[] subs = b.Subs.ToArray(); b.Subs.Clear();
                // (todo bien: se apunta)
                h = hl; filesN = fl;
                if (memo != null && captured != null) memo.Remember(dir, stamp, captured, subs);
                OrdenaRutasDeCarpeta(subs);
                for (int i = subs.Length - 1; i >= 0; i--)
                    if (!EsAtajo(subs[i]) && !EsCarpetaDelSistema(subs[i])) pendientes.Push(subs[i]);
                RocolaOsFirmaHechas++;
                if (rocolaOsFirmaCarpetas != null)
                {
                    rocolaOsFirmaCarpetas.Add(new KeyValuePair<string, long>(dir, stamp));
                    ulong c = RocolaOsFirmaNombre(1469598103934665603UL, dir), suma = c;
                    for (int i = 0; i < n; i++) suma += RocolaOsFirmaNombre(c, b.Nombre(i));
                    rocolaOsFirmaNombres += suma;
                }
                return true;
            }
            catch (Exception ex) { RocolaOsFirmaDevuelve(dir, ex.GetType().Name); return false; }
        }
        // RootHash de un texto (Codigo/Form1.Biblioteca.cs), la misma cuenta letra por letra, sobre un trozo de bufer
        private static void RocolaOsFirmaHash(ref ulong h, ReadOnlySpan<char> s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c < 0x80) { if (c >= 'A' && c <= 'Z') c = (char)(c + 32); }
                else c = char.ToLowerInvariant(c);
                h ^= c; h *= 1099511628211UL;
            }
            h ^= 0xff; h *= 1099511628211UL;
        }
        // RootHash(n.ToString(CultureInfo.InvariantCulture)): las mismas cifras (y el «-»), escritas en la pila
        private static void RocolaOsFirmaHashNumero(ref ulong h, long n)
        {
            Span<char> t = stackalloc char[24];
            int k;
            if (!n.TryFormat(t, out k, default, CultureInfo.InvariantCulture)) { RocolaOsFirmaHash(ref h, n.ToString(CultureInfo.InvariantCulture)); return; }
            RocolaOsFirmaHash(ref h, t.Slice(0, k));
        }
    }
}
