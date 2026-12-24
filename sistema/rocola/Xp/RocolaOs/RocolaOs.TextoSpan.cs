// LEER LAS TABLAS SIN BASURA (2-12-2026, paquete F, F4; CADENA_NUEVA_A.md, «Menos trabajo de fondo»). Las tablas de Rocola OS (la medida, la
// ficha, las copias, los huecos) son archivos de texto con un renglon por cancion. Al arrancar se leian con File.ReadAllLines (una cadena por
// renglon, mas el arreglo) y cada renglon se partia con Split (una cadena por campo): con 30 000 canciones, unos 150 MB de basura por tabla,
// con recolecciones que paran TODOS los hilos (el del sonido y el de la pantalla tambien). Aqui el archivo se lee por trozos y cada renglon
// se entrega como un trozo de memoria (ReadOnlySpan<char>) sin crear ninguna cadena; los campos se parten por posiciones y solo se crean las
// cadenas que se guardan (la ruta y poco mas). El resultado es el MISMO: lo prueba --prueba-medida-mp3 (parte «texto»), que compara renglon
// por renglon con el lector de antes.
using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace Rocola
{
    internal delegate void RocolaOsRenglonTexto(ReadOnlySpan<char> renglon);

    internal static class RocolaOsTexto
    {
        // (la 60) UN StringBuilder PRESTADO por hilo, vacio, para armar un texto corto y sacarlo enseguida con ToString: los normalizadores (del buscador, de las
        // marcas de un titulo, FormaD) corren cientos de miles de veces al arrancar y al encender el infinito, y cada una pedia el suyo y su arreglo de letras.
        // Quien lo usa no llama a otro que lo use hasta haber sacado su texto.
        [ThreadStatic] private static StringBuilder prestado;
        internal static StringBuilder Prestado(int letras)
        {
            if (letras > 1024) return new StringBuilder(letras);
            StringBuilder b = prestado ?? (prestado = new StringBuilder(1024));
            if (b.Capacity > 8192) b = prestado = new StringBuilder(1024);
            return b.Clear();
        }
        // LEE UN ARCHIVO DE TEXTO RENGLON A RENGLON (los mismos renglones que File.ReadAllLines: se corta en «\n», «\r» o «\r\n» y el ultimo
        // sin terminador cuenta). Con la regla de Form1.LeeLineasSeguro: si el archivo no existe, no se pudo abrir o quedo vacio, el .bak.
        // Devuelve false si no hubo ningun renglon en ninguno de los dos (como LeeLineasSeguro devolviendo null). Un fallo de lectura a
        // media tabla corta la lectura ahi (lo leido hasta entonces ya se entrego: las tablas solo anaden renglones).
        internal static bool LeeRenglones(string ruta, RocolaOsRenglonTexto alRenglon) { bool entero, delBak; return LeeRenglones(ruta, alRenglon, out entero, out delBak); }
        // (14-12-2026, la 55, B17) lo mismo, y ademas 'entero': se leyo hasta el final sin un fallo de lectura; 'delBak': los renglones salieron del .bak
        // (la copia rapida de las copias solo se hace de una lectura entera del archivo bueno: RocolaOs.CopiasRapida.cs)
        internal static bool LeeRenglones(string ruta, RocolaOsRenglonTexto alRenglon, out bool entero, out bool delBak)
        {
            delBak = false;
            if (LeeUno(ruta, alRenglon, 0, out entero)) return true;
            delBak = true;
            return LeeUno(ruta + ".bak", alRenglon, 0, out entero);
        }
        // (la 55, B17) LO QUE SIGUE A UN PUNTO: desde el byte 'desde' (el principio de un renglon) hasta el final, sin el .bak: los renglones que la tabla
        // anadio despues de su copia rapida
        internal static bool LeeRenglonesDesde(string ruta, long desde, RocolaOsRenglonTexto alRenglon, out bool entero) { return LeeUno(ruta, alRenglon, desde, out entero); }
        private static bool LeeUno(string ruta, RocolaOsRenglonTexto alRenglon, long desde, out bool entero)
        {
            bool hubo = false, cortado = false;
            entero = false;
            FileStream fs = null;
            try
            {
                if (File.Exists(ruta)) fs = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 65536);
                if (fs != null && desde > 0) fs.Seek(desde, SeekOrigin.Begin);
            }
            catch (Exception) { if (fs != null) fs.Dispose(); fs = null; }   // (como LeeLineasSeguro: no se pudo abrir, se prueba el .bak)
            if (fs == null) return false;
            using (fs)
            using (StreamReader sr = new StreamReader(fs, Encoding.UTF8, true, 65536))
            {
                {
                    char[] b = new char[65536];
                    int n = 0;          // lo que hay en b
                    int ini = 0;        // donde empieza el renglon sin entregar
                    bool fin = false;
                    while (true)
                    {
                        // los renglones enteros que ya hay en b
                        int i = ini;
                        while (i < n)
                        {
                            int q = new ReadOnlySpan<char>(b, i, n - i).IndexOfAny('\n', '\r');   // (la 60: de un golpe, no letra por letra)
                            if (q < 0) { i = n; break; }
                            i += q; char c = b[i];
                            if (c == '\r' && i + 1 >= n && !fin) break;   // (un «\r» al final del trozo: falta ver si le sigue un «\n»)
                            alRenglon(new ReadOnlySpan<char>(b, ini, i - ini)); hubo = true;
                            if (c == '\r' && i + 1 < n && b[i + 1] == '\n') i++;
                            i++; ini = i;
                        }
                        if (fin)
                        {
                            if (ini < n) { alRenglon(new ReadOnlySpan<char>(b, ini, n - ini)); hubo = true; }   // (el ultimo, sin terminador)
                            break;
                        }
                        // mas texto: lo que falta de un renglon se pasa al principio; si el renglon ocupa todo b, b crece
                        if (ini > 0) { Array.Copy(b, ini, b, 0, n - ini); n -= ini; ini = 0; }
                        else if (n == b.Length) Array.Resize(ref b, b.Length * 2);
                        int k;
                        try { k = sr.Read(b, n, b.Length - n); } catch (IOException) { k = 0; cortado = true; }   // (un fallo de lectura corta aqui: lo leido ya se entrego)
                        if (k <= 0) fin = true; else n += k;
                    }
                }
            }
            entero = !cortado;
            return hubo;
        }

        // LOS CAMPOS DE UN RENGLON: donde empieza y acaba cada uno (separados por 'sep'); devuelve CUANTOS campos hay (como l.Split(sep).Length),
        // aunque 'ini' y 'fin' solo guarden los primeros que caben
        internal static int Campos(ReadOnlySpan<char> l, char sep, Span<int> ini, Span<int> fin)
        {
            int n = 0, desde = 0;
            for (int i = 0; i <= l.Length; i++)
            {
                if (i < l.Length && l[i] != sep) continue;
                if (n < ini.Length) { ini[n] = desde; fin[n] = i; }
                n++; desde = i + 1;
            }
            return n;
        }

        // lo de los campos de los renglones, como los L, F y D de cada tabla (0 si no es un numero)
        internal static long L(ReadOnlySpan<char> s) { long v; return long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : 0; }
        internal static float F(ReadOnlySpan<char> s) { float v; return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : 0f; }
        internal static double D(ReadOnlySpan<char> s)
        {
            if (s.SequenceEqual("-inf")) return double.NegativeInfinity;
            double v; return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : double.NaN;
        }
        // la cadena de un campo (las que se guardan); «-» y vacio sin reservar nada
        internal static string Cad(ReadOnlySpan<char> s)
        {
            if (s.Length == 0) return "";
            if (s.Length == 1 && s[0] == '-') return "-";
            return s.ToString();
        }
        // cuantos elementos tiene una lista con 'sep' (como Split(sep).Length)
        internal static int Cuantos(ReadOnlySpan<char> s, char sep)
        {
            int n = 1; foreach (char c in s) if (c == sep) n++;
            return n;
        }
        // el siguiente elemento de una lista con 'sep': devuelve el elemento y deja en 'resto' lo que sigue (vacio y false al acabar)
        internal static ReadOnlySpan<char> Siguiente(ReadOnlySpan<char> s, char sep, out ReadOnlySpan<char> resto)
        {
            int p = s.IndexOf(sep);
            if (p < 0) { resto = default; return s; }
            resto = s.Slice(p + 1); return s.Slice(0, p);
        }
    }
}
