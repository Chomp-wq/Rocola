// `rocola-xp --prueba-copias-rapida [archivos]` (la 55, B17, 14-12-2026; RocolaOs.CopiasRapida.cs): que leer la tabla de las copias desde su copia
// rapida (y del texto solo lo de despues) de EXACTAMENTE lo mismo que leer el texto entero con el codigo de antes: los mismos archivos, en el mismo
// orden, con los mismos datos (la forma sin medir, la vacia y la larga, acentos, el sello o «-») y la misma cuenta de renglones. Que la copia no se use
// si no cuadra (el texto compactado, cortado o con otros bytes al principio o al final de lo que cubre; la copia cortada, cambiada, con otra marca u
// otra version o con bytes de mas; sin el texto) y que entonces salga el texto entero; que no se escriba de un texto que no acaba en un renglon entero o
// que cambio despues de leerlo, que entonces quede la de antes y que nunca quede el archivo temporal; y cuando toca rehacerla. Al final dice cuanto
// tardo cada forma de leer (solo para ver: en el A4 lo dice la bitacora). Usa una carpeta temporal propia (no necesita ROCOLA_OS ni datos) y la borra.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using Rec = Rocola.RocolaOsCopias.Rec;

namespace Rocola
{
    internal static class RocolaOsCopiasRapidaPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-copias-rapida", Corre); }

        private static int bien, mal, caso;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        private static int Corre(string[] a)
        {
            int n = a.Length > 0 ? int.Parse(a[0], CultureInfo.InvariantCulture) : 3000;
            if (n < 300) n = 300;
            string dir = Path.Combine(Path.GetTempPath(), "rocola-copias-rapida-" + Guid.NewGuid().ToString("N"));
            try { Directory.CreateDirectory(dir); Igualdad(dir, n); NoCuadra(dir); NoEscribe(dir); Cuando(); }
            catch (Exception ex) { Si("sin excepciones (" + ex.GetType().Name + ": " + ex.Message + ")", false); }
            finally { try { Directory.Delete(dir, true); } catch { } }
            Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

        // ---------------------------------------------------------------- lo mismo que el texto entero
        private static void Igualdad(string dir, int n)
        {
            Console.WriteLine("== lo mismo que leer el texto entero (" + n + " archivos)");
            Random rnd = new Random(55);
            string texto = Path.Combine(dir, "rocola_copias.txt"), bin = Path.Combine(dir, "tablas", RocolaOsCopias.ArchivoRapido);
            int dobles;
            File.WriteAllText(texto, TextoInventado(rnd, n, out dobles), Utf8);

            int rgAntes; Dictionary<string, Rec> antes = Antes(texto, out rgAntes);
            Dictionary<string, Rec> d0 = Nueva(); int rg0 = 0; long desde; int nuevos; bool entero, delBak;
            RocolaOsCopias.CargaTabla(texto, null, d0, ref rg0, out desde, out nuevos, out entero, out delBak);
            Si("sin copia: el texto entero, igual que el codigo de antes (" + d0.Count + " archivos, " + rg0 + " renglones)",
                Mismo(antes, d0) && rg0 == rgAntes && desde == 0 && nuevos == rgAntes && entero && !delBak);
            int sinForma = 0, vacia = 0, larga = 0, sello = 0, vbr = 0, raro = 0, guionAparte = 0;
            foreach (Rec r in d0.Values)
            {
                if (r.Forma == null) sinForma++; else if (r.Forma.Length == 0) vacia++; else if (r.Forma.Length >= 2500) larga++;
                if (r.Isrc != "-") sello++; else if (!ReferenceEquals(r.Isrc, "-")) guionAparte++;
                if (r.Vbr) vbr++;
                if (r.Ruta.IndexOf('\uD83C') >= 0) raro++;
            }
            Si("la tabla de la prueba trae de todo (sin forma " + sinForma + ", vacia " + vacia + ", larga " + larga + ", con sello " + sello + ", VBR " + vbr
                + ", con un caracter de 4 bytes " + raro + ", " + dobles + " rutas repetidas y un renglon roto)",
                sinForma > 0 && vacia > 0 && larga > 0 && sello > 0 && vbr > 0 && raro > 0 && d0.Count == n && rg0 == n + dobles + 1);

            long largo = new FileInfo(texto).Length, bytes; string motivo;
            bool ok = RocolaOsCopias.EscribeRapida(bin, texto, largo, d0, rg0, out bytes, out motivo);
            Si("se escribe la copia rapida (" + Mb(bytes) + " MB; el texto " + Mb(largo) + " MB)" + (ok ? "" : ": " + motivo), ok && File.Exists(bin) && new FileInfo(bin).Length == bytes);
            Si("sin dejar el archivo temporal", !File.Exists(bin + ".nueva"));

            Dictionary<string, Rec> d1 = Nueva(); int rg1 = 0;
            RocolaOsCopias.CargaTabla(texto, bin, d1, ref rg1, out desde, out nuevos, out entero, out delBak);
            Si("de la copia: lo mismo, en el mismo orden y con la misma cuenta de renglones", Mismo(antes, d1) && rg1 == rgAntes);
            Si("de la copia: cubre el texto entero y no se lee ningun renglon del texto", desde == largo && nuevos == 0 && entero && !delBak);
            int guionCopia = 0; foreach (Rec r in d1.Values) if (r.Isrc == "-" && !ReferenceEquals(r.Isrc, "-")) guionCopia++;
            Si("las «-» son la de siempre, sin reservar una por renglon (texto " + guionAparte + ", copia " + guionCopia + " aparte)", guionAparte == 0 && guionCopia == 0);

            // lo que la tabla anade despues de la copia: 250 nuevas, una que ya estaba con otra forma, un comentario y otro renglon roto
            StringBuilder mas = new StringBuilder();
            for (int i = n; i < n + 250; i++) RocolaOsCopias.Renglon(mas, Inventa(rnd, i));
            Rec cambia = Inventa(rnd, 7); cambia.Forma = new short[] { -999, 1, 2 }; RocolaOsCopias.Renglon(mas, cambia);
            mas.Append("# otro comentario\n").Append("otra basura\n");
            File.AppendAllText(texto, mas.ToString(), Utf8);
            antes = Antes(texto, out rgAntes);
            Dictionary<string, Rec> d2 = Nueva(); int rg2 = 0;
            RocolaOsCopias.CargaTabla(texto, bin, d2, ref rg2, out desde, out nuevos, out entero, out delBak);
            Si("con renglones nuevos: la copia y lo de despues dan lo mismo que el texto entero (" + d2.Count + " archivos)", Mismo(antes, d2) && rg2 == rgAntes);
            Si("con renglones nuevos: del texto solo se leyeron los 252 de despues", desde == largo && nuevos == 252 && entero && !delBak);
            Rec siete; Si("la que ya estaba quedo con su forma nueva y en su lugar de siempre", d2.TryGetValue(cambia.Ruta, out siete) && siete.Forma.Length == 3 && Posicion(d2, cambia.Ruta) == 7);

            // rehecha con lo nuevo, y cuanto tarda cada forma de leer
            largo = new FileInfo(texto).Length;
            ok = RocolaOsCopias.EscribeRapida(bin, texto, largo, d2, rg2, out bytes, out motivo);
            Stopwatch sw = Stopwatch.StartNew();
            Dictionary<string, Rec> dt = Nueva(); int rgt = 0;
            RocolaOsCopias.CargaTabla(texto, null, dt, ref rgt, out desde, out nuevos, out entero, out delBak);
            long msTexto = sw.ElapsedMilliseconds; sw.Restart();
            Dictionary<string, Rec> db = Nueva(); int rgb = 0;
            RocolaOsCopias.CargaTabla(texto, bin, db, ref rgb, out desde, out nuevos, out entero, out delBak);
            long msCopia = sw.ElapsedMilliseconds;
            Si("rehecha con lo nuevo: cubre todo y da lo mismo", ok && desde == largo && nuevos == 0 && Mismo(dt, db) && rgt == rgb);
            Console.WriteLine("      (solo para ver) el texto de " + Mb(largo) + " MB entero en " + msTexto + " ms; de la copia rapida de " + Mb(bytes) + " MB en " + msCopia + " ms");
        }

        // ---------------------------------------------------------------- si no cuadra
        private static void NoCuadra(string dir)
        {
            Console.WriteLine("== si la copia no cuadra con el texto, no se usa y sale el texto entero");
            Random rnd = new Random(17);
            string c = Path.Combine(dir, "base"); Directory.CreateDirectory(c);
            string texto = Path.Combine(c, "rocola_copias.txt"), bin = Path.Combine(c, RocolaOsCopias.ArchivoRapido);
            int dobles;
            File.WriteAllText(texto, TextoInventado(rnd, 600, out dobles), Utf8);
            Dictionary<string, Rec> d = Nueva(); int rg = 0; long desde; int nuevos; bool entero, delBak, ok; long bytes; string motivo;
            RocolaOsCopias.CargaTabla(texto, null, d, ref rg, out desde, out nuevos, out entero, out delBak);
            ok = RocolaOsCopias.EscribeRapida(bin, texto, new FileInfo(texto).Length, d, rg, out bytes, out motivo);
            Si("la copia de partida se escribio" + (ok ? "" : ": " + motivo), ok && dobles > 0 && new FileInfo(texto).Length > 3 * RocolaOsCopias.VentanaRapida);
            int marca = 1 + Utf8.GetByteCount(RocolaOsCopias.MarcaRapida);

            Caso(dir, texto, bin, "sin cambios (para comparar)", null, true);
            // (compactar escribe los mismos primeros renglones: el principio del texto queda igual y solo lo nota el largo o la huella del final)
            Caso(dir, texto, bin, "el texto compactado (reescrito sin repetidas: mas corto)", delegate (string t, string b)
            {
                StringBuilder sb = new StringBuilder(Principio); foreach (Rec r in Antes(t, out _).Values) RocolaOsCopias.Renglon(sb, r);
                File.WriteAllText(t, sb.ToString(), Utf8);
            }, false);
            Caso(dir, texto, bin, "el texto compactado y crecido otra vez hasta pasar lo que cubria la copia", delegate (string t, string b)
            {
                byte[] viejo = File.ReadAllBytes(t);
                StringBuilder sb = new StringBuilder(Principio); foreach (Rec r in Antes(t, out _).Values) RocolaOsCopias.Renglon(sb, r);
                Random rr = new Random(3); int i = 5000;
                while (Utf8.GetByteCount(sb.ToString()) < viejo.Length + 20000) RocolaOsCopias.Renglon(sb, Inventa(rr, i++));
                File.WriteAllText(t, sb.ToString(), Utf8);
                byte[] nuevo = File.ReadAllBytes(t);
                Si("  (el principio del texto compactado quedo igual que el de antes: la que lo nota es la huella del final)",
                    Iguales(new ReadOnlySpan<byte>(nuevo, 0, RocolaOsCopias.VentanaRapida).ToArray(), new ReadOnlySpan<byte>(viejo, 0, RocolaOsCopias.VentanaRapida).ToArray()));
            }, false);
            Caso(dir, texto, bin, "el texto cortado (sin su ultimo renglon: mas corto que lo que cubre la copia)", delegate (string t, string b)
            {
                byte[] x = File.ReadAllBytes(t); int k = x.Length - 2; while (k > 0 && x[k] != (byte)'\n') k--;
                Array.Resize(ref x, k + 1); File.WriteAllBytes(t, x);
            }, false);
            Caso(dir, texto, bin, "un byte cambiado al principio del texto", delegate (string t, string b)
            {
                byte[] x = File.ReadAllBytes(t); int k = Array.IndexOf(x, (byte)'/'); x[k + 1] = (byte)'M'; File.WriteAllBytes(t, x);
            }, false);
            Caso(dir, texto, bin, "un byte cambiado al final de lo que cubre la copia", delegate (string t, string b)
            {
                byte[] x = File.ReadAllBytes(t); int k = x.Length - 2; while (k > 0 && (x[k] < (byte)'0' || x[k] > (byte)'9')) k--;
                x[k] = x[k] == (byte)'5' ? (byte)'6' : (byte)'5'; File.WriteAllBytes(t, x);
            }, false);
            Caso(dir, texto, bin, "la copia cortada", delegate (string t, string b)
            {
                byte[] x = File.ReadAllBytes(b); Array.Resize(ref x, x.Length - 7); File.WriteAllBytes(b, x);
            }, false);
            Caso(dir, texto, bin, "la copia cortada a la mitad", delegate (string t, string b)
            {
                byte[] x = File.ReadAllBytes(b); Array.Resize(ref x, x.Length / 2); File.WriteAllBytes(b, x);
            }, false);
            Caso(dir, texto, bin, "un byte cambiado en medio de la copia", delegate (string t, string b)
            {
                byte[] x = File.ReadAllBytes(b); x[x.Length / 2] ^= 0x55; File.WriteAllBytes(b, x);
            }, false);
            Caso(dir, texto, bin, "un byte cambiado en la forma del ultimo archivo de la copia", delegate (string t, string b)
            {
                byte[] x = File.ReadAllBytes(b); x[x.Length - 13] ^= 0x01; File.WriteAllBytes(b, x);
            }, false);
            Caso(dir, texto, bin, "otra marca", delegate (string t, string b)
            {
                byte[] x = File.ReadAllBytes(b); x[1] = (byte)'X'; File.WriteAllBytes(b, x);
            }, false);
            Caso(dir, texto, bin, "otra version", delegate (string t, string b)
            {
                byte[] x = File.ReadAllBytes(b); x[marca] = (byte)(RocolaOsCopias.VersionRapida + 1); File.WriteAllBytes(b, x);
            }, false);
            Caso(dir, texto, bin, "bytes de mas al final de la copia", delegate (string t, string b)
            {
                using (FileStream fs = new FileStream(b, FileMode.Append)) { fs.Write(new byte[4], 0, 4); }
            }, false);
            Caso(dir, texto, bin, "la copia vacia", delegate (string t, string b) { File.WriteAllBytes(b, new byte[0]); }, false);
            Caso(dir, texto, bin, "sin el texto", delegate (string t, string b) { File.Delete(t); }, false);
        }
        private delegate void Dano(string texto, string bin);
        private static void Caso(string dir, string texto0, string bin0, string que, Dano dana, bool seUsa)
        {
            string c = Path.Combine(dir, "caso" + (++caso)); Directory.CreateDirectory(c);
            string t = Path.Combine(c, "rocola_copias.txt"), b = Path.Combine(c, RocolaOsCopias.ArchivoRapido);
            File.Copy(texto0, t); File.Copy(bin0, b);
            if (dana != null) dana(t, b);
            Dictionary<string, Rec> d = Nueva(); int rg = 0;
            long cubre = RocolaOsCopias.LeeRapida(b, t, d, ref rg);
            Dictionary<string, Rec> d2 = Nueva(); int rg2 = 0; long desde; int nuevos; bool entero, delBak;
            RocolaOsCopias.CargaTabla(t, b, d2, ref rg2, out desde, out nuevos, out entero, out delBak);
            int rgA = 0; Dictionary<string, Rec> a = File.Exists(t) ? Antes(t, out rgA) : Nueva();
            bool igual = Mismo(a, d2) && rg2 == rgA;
            if (seUsa) Si(que + ": la copia se usa y da lo mismo", cubre > 0 && desde == cubre && igual);
            else Si(que + ": la copia no se usa (sin tocar la tabla) y sale el texto entero", cubre == 0 && d.Count == 0 && rg == 0 && desde == 0 && igual
                && (File.Exists(t) ? entero : !entero && d2.Count == 0));
        }

        // ---------------------------------------------------------------- cuando no se escribe
        private static void NoEscribe(string dir)
        {
            Console.WriteLine("== cuando no se escribe la copia");
            string c = Path.Combine(dir, "noescribe"); Directory.CreateDirectory(c);
            string texto = Path.Combine(c, "rocola_copias.txt"), bin = Path.Combine(c, RocolaOsCopias.ArchivoRapido);
            Random rnd = new Random(9); int dobles;
            File.WriteAllText(texto, TextoInventado(rnd, 300, out dobles), Utf8);
            Dictionary<string, Rec> d = Nueva(); int rg = 0; long desde; int nuevos; bool entero, delBak, ok; long bytes; string motivo;
            RocolaOsCopias.CargaTabla(texto, null, d, ref rg, out desde, out nuevos, out entero, out delBak);
            long largo = new FileInfo(texto).Length;
            ok = RocolaOsCopias.EscribeRapida(bin, texto, largo, d, rg, out bytes, out motivo);
            byte[] buena = File.ReadAllBytes(bin);

            ok = RocolaOsCopias.EscribeRapida(bin, texto, largo - 1, d, rg, out bytes, out motivo);
            Si("si el texto ya no mide lo que media al leerlo, no (" + motivo + ")", !ok && motivo != null && Iguales(File.ReadAllBytes(bin), buena) && !File.Exists(bin + ".nueva"));

            File.AppendAllText(texto, "/musica/a medias.mp3\t12", Utf8);   // (un apagon a media escritura: el ultimo renglon sin acabar)
            largo = new FileInfo(texto).Length;
            ok = RocolaOsCopias.EscribeRapida(bin, texto, largo, d, rg, out bytes, out motivo);
            Si("si el texto no acaba en un renglon entero, no, y queda la copia de antes (" + motivo + ")", !ok && motivo != null && Iguales(File.ReadAllBytes(bin), buena) && !File.Exists(bin + ".nueva"));

            string vacio = Path.Combine(c, "vacio.txt"), otra = Path.Combine(c, "otra.bin");
            File.WriteAllText(vacio, "", Utf8);
            ok = RocolaOsCopias.EscribeRapida(otra, vacio, 0, Nueva(), 0, out bytes, out motivo);
            Si("de un texto vacio, no", !ok && !File.Exists(otra) && !File.Exists(otra + ".nueva"));
            ok = RocolaOsCopias.EscribeRapida(otra, Path.Combine(c, "no-esta.txt"), 0, Nueva(), 0, out bytes, out motivo);
            Si("sin texto, no", !ok && !File.Exists(otra) && !File.Exists(otra + ".nueva"));
        }

        // ---------------------------------------------------------------- cuando se rehace
        private static void Cuando()
        {
            Console.WriteLine("== cuando se rehace la copia despues de leer");
            const long Mb4 = 4L * 1024 * 1024;
            Si("sin copia que cuadrara, despues de leer el texto entero: si", RocolaOsCopias.RehaceRapida(0, 5000, 0, true, false));
            Si("con un fallo de lectura en el texto: no", !RocolaOsCopias.RehaceRapida(0, 5000, 0, false, false));
            Si("si los renglones salieron del .bak: no", !RocolaOsCopias.RehaceRapida(0, 5000, 0, true, true));
            Si("con copia y poco despues (1 999 renglones, menos de 4 MB): no", !RocolaOsCopias.RehaceRapida(1000, 1999, Mb4 - 1, true, false));
            Si("con copia y 2 000 renglones despues: si", RocolaOsCopias.RehaceRapida(1000, 2000, 10, true, false));
            Si("con copia y 4 MB despues: si", RocolaOsCopias.RehaceRapida(1000, 10, Mb4, true, false));
            Si("con copia y un fallo de lectura en lo de despues: no", !RocolaOsCopias.RehaceRapida(1000, 5000, Mb4 * 3, false, false));
        }

        // ---------------------------------------------------------------- ayudas
        // el codigo de ANTES (el Carga de la 54, con File.ReadAllLines, que corta los renglones igual): la referencia
        private static Dictionary<string, Rec> Antes(string texto, out int renglones)
        {
            Dictionary<string, Rec> d = Nueva(); renglones = 0;
            foreach (string l in File.ReadAllLines(texto, Encoding.UTF8))
            {
                if (l.Length == 0 || l[0] == '#' || l == RocolaOsCopias.Cabecera) continue;
                renglones++;
                Rec r = RocolaOsCopias.DeRenglon(l);
                if (r != null) d[r.Ruta] = r;
            }
            return d;
        }
        private const string Principio = RocolaOsCopias.Cabecera + "\n# un comentario\n\n";
        private static Dictionary<string, Rec> Nueva() { return new Dictionary<string, Rec>(StringComparer.Ordinal); }

        // un texto como el de la rocola: cabecera, un comentario, un renglon vacio, 'n' archivos, algunas rutas otra vez (gana la ultima) y un renglon roto
        private static string TextoInventado(Random rnd, int n, out int dobles)
        {
            StringBuilder sb = new StringBuilder(Principio);
            dobles = 0;
            for (int i = 0; i < n; i++)
            {
                RocolaOsCopias.Renglon(sb, Inventa(rnd, i));
                if (i == n / 3) sb.Append("basura\tsin los doce campos\n");
                if (i % 101 == 50) { Rec otra = Inventa(rnd, i / 2); otra.Kbps = 999; RocolaOsCopias.Renglon(sb, otra); dobles++; }
            }
            return sb.ToString();
        }
        // un archivo inventado con lo que puede traer un renglon: sin forma (-), forma vacia (x), forma larga con los extremos de 16 bits, sin pareja
        // de nombre, acentos, un caracter de 4 bytes, sello de grabacion o «-», VBR, un largo de mas de 4 GB
        private static Rec Inventa(Random rnd, int i)
        {
            Rec r = new Rec();
            r.Ruta = "/musica/Artista " + (i % 97) + "/Canción ñ " + i + (i % 13 == 0 ? " \U0001F3B5" : "") + ".mp3";
            r.Largo = 1000L + rnd.Next(1, 12000000) + (i % 50 == 0 ? 5000000000L : 0);
            r.Creada = 638000000000000000L + i; r.Escrita = r.Creada + rnd.Next(0, 1000000);
            int k = i % 6;
            if (k != 0) { r.Base = "titulo " + (i / 3); r.Marcas = k == 1 ? "en vivo" : ""; r.Artista = k == 2 ? "Los Ñandúes" : "a" + (i / 3); }
            r.Isrc = i % 4 == 0 ? "MXA" + i.ToString("D9", CultureInfo.InvariantCulture) : "-";
            r.Hz = i % 5 == 0 ? 0 : (i % 2 == 0 ? 44100 : 48000); r.Kbps = i % 7 == 0 ? 0 : 128 + (i % 3) * 64; r.Vbr = i % 3 == 0;
            int f = i % 10;
            if (f == 0) r.Forma = null;
            else if (f == 1) r.Forma = new short[0];
            else
            {
                short[] s = new short[f == 9 ? 2500 : 3 + rnd.Next(0, 600)];
                for (int t = 0; t < s.Length; t++) s[t] = (short)(-999 + rnd.Next(0, 1200));
                s[0] = -999;
                if (f == 9) { s[1] = short.MinValue; s[2] = short.MaxValue; }
                r.Forma = s;
            }
            return r;
        }
        private static bool Mismo(Dictionary<string, Rec> a, Dictionary<string, Rec> b)
        {
            if (a.Count != b.Count) return false;
            Dictionary<string, Rec>.Enumerator ea = a.GetEnumerator(), eb = b.GetEnumerator();
            while (ea.MoveNext())
            {
                if (!eb.MoveNext()) return false;
                if (!string.Equals(ea.Current.Key, eb.Current.Key, StringComparison.Ordinal) || !Igual(ea.Current.Value, eb.Current.Value)) return false;
            }
            return true;
        }
        private static bool Igual(Rec x, Rec y)
        {
            if (x.Ruta != y.Ruta || x.Base != y.Base || x.Marcas != y.Marcas || x.Artista != y.Artista || x.Isrc != y.Isrc) return false;
            if (x.Largo != y.Largo || x.Creada != y.Creada || x.Escrita != y.Escrita || x.Hz != y.Hz || x.Kbps != y.Kbps || x.Vbr != y.Vbr) return false;
            if (x.Forma == null || y.Forma == null) return x.Forma == null && y.Forma == null;
            return new ReadOnlySpan<short>(x.Forma).SequenceEqual(new ReadOnlySpan<short>(y.Forma));
        }
        private static int Posicion(Dictionary<string, Rec> d, string ruta)
        {
            int i = 0; foreach (string k in d.Keys) { if (k == ruta) return i; i++; }
            return -1;
        }
        private static bool Iguales(byte[] a, byte[] b) { return new ReadOnlySpan<byte>(a).SequenceEqual(new ReadOnlySpan<byte>(b)); }
        private static string Mb(long b) { return (b / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture); }
    }
}
