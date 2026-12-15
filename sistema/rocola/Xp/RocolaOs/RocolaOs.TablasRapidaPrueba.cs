// `rocola-xp --prueba-tablas-rapidas [renglones]` (la 55, B28, 15-12-2026; RocolaOs.TablasRapida.cs): que leer la medida, las fichas y los huecos
// desde su copia rapida (y del texto solo lo de despues) deje EN MEMORIA EXACTAMENTE LO MISMO que leer el texto entero: cada tabla se vuelca campo
// por campo (todos los campos de cada objeto, tambien los privados, los numeros bit a bit) y EN EL ORDEN en que se recorre su diccionario, y se
// comparan los volcados. Con tablas inventadas de 'renglones' renglones (20 000 de fabrica) con lo que trae una de verdad: medidas repetidas (la
// misma cancion medida otra vez), rutas que solo cambian en mayusculas, renglones de antes (19, 21 y 23 campos; fichas de 34), renglones rotos,
// fichas con el mismo contenido en dos rutas (un archivo movido), tramos rotos, Spotify, la cadena B con sus huellas. Y lo de despues de la copia
// (renglones anadidos), la copia rehecha desde ahi, que no se use si no cuadra (cambiada, cortada, con bytes de mas, de otra tabla, el texto con otros
// bytes o mas corto) y que no se escriba si no toca (el texto sin renglon entero, cambiado despues de leerlo, la tabla cambiada mientras se leia).
// Al final, la medida y las fichas de la rocola de verdad (Carga, con la copia en una carpeta de la prueba): que la copia se escribe sola.
// Otras ordenes (para medir y para comparar con el programa de antes con --prueba-tablas):
//   inventa CARPETA [renglones]   escribe en CARPETA las tres tablas inventadas (118 000 renglones de fabrica)
//   mide medida|ficha|huecos texto|copia CARPETA [COPIAS]   lee esa tabla como al arrancar (del texto entero o de la copia de COPIAS, que se hace si
//                                  no esta) y dice los ms, el procesador y lo que pidio (en un programa recien abierto: como al prender)
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using Entrada = Rocola.RocolaOsHuecos.Entrada;

namespace Rocola
{
    internal static class RocolaOsTablasRapidaPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-tablas-rapidas", Corre); }

        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);
        private const BindingFlags Campos = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static int Corre(string[] a)
        {
            if (a.Length >= 2 && a[0] == "inventa") return Inventa(a[1], a.Length >= 3 ? int.Parse(a[2], CultureInfo.InvariantCulture) : 118000);
            if (a.Length >= 4 && a[0] == "mide") return Mide(a[1], a[2], a[3], a.Length >= 5 ? a[4] : Path.Combine(a[3], "tablas"));
            int n = a.Length > 0 ? int.Parse(a[0], CultureInfo.InvariantCulture) : 20000;
            if (n < 2000) n = 2000;
            string dir = Path.Combine(Path.GetTempPath(), "rocola-tablas-rapidas-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(dir);
                Medida(dir, n); Ficha(dir, n); Huecos(dir, n); NoEscribe(dir); DeVerdad(dir, n);
            }
            catch (Exception ex) { Si("sin excepciones (" + ex.GetType().Name + ": " + ex.Message + ")", false); }
            finally { try { Directory.Delete(dir, true); } catch { } }
            Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

        // ================================================================ las tablas inventadas
        private static readonly string[] Huellas = { "b1f0c3", "b2aa71", "b39d0e" };
        private static readonly string[] Codif = { "LAME3.100", "LAME3.99r", "-", "Xing", "Lavf58.76" };
        private static readonly string[] Ajustes = { "-", "V0", "V2", "CBR 320", "" };
        private static string RutaInventada(Random r, int i)
        {
            if (i % 53 == 7) return "spotify:track:" + i.ToString("x8", CultureInfo.InvariantCulture) + "Zq";
            int art = i / 140, disco = i / 14;
            string tit = (i % 31 == 3) ? "Canción de la Peña " : (i % 47 == 5) ? "Ñandú y Corazón " : "Cancion ";
            return "/media/musica/Artista " + art + "/Disco " + disco + " - Grandes Éxitos/" + (i % 14 + 1).ToString("00", CultureInfo.InvariantCulture) + " " + tit + i + ".mp3";
        }
        private static string Mayus(string ruta) { int p = ruta.LastIndexOf('/'); return ruta.Substring(0, p + 1) + ruta.Substring(p + 1).ToUpperInvariant(); }
        private static string CortaCampos(string renglon, int campos)
        {
            string[] p = renglon.TrimEnd('\n').Split('\t');
            return campos >= p.Length ? renglon : string.Join("\t", p, 0, campos) + "\n";
        }

        private static RocolaOsMedidaNueva InventaMedida(Random r, string ruta, char cadena)
        {
            RocolaOsMedidaNueva m = new RocolaOsMedidaNueva();
            m.Ruta = ruta; m.Cadena = cadena; m.HuellaB = cadena == 'B' ? Huellas[r.Next(Huellas.Length)] : "-";
            bool spot = ruta.StartsWith("spotify:", StringComparison.Ordinal);
            m.Largo = spot ? 0 : 2000000 + r.Next(10000000); m.Creada = spot ? 0 : 638000000000000000L + r.Next(); m.Escrita = spot ? 0 : m.Creada + r.Next(1000000);
            m.Alg = r.Next(25) == 0 ? 0 : RocolaOsMedidaNueva.Algoritmo;
            m.Segundos = 60 + r.NextDouble() * 400; m.Lufs = r.Next(150) == 0 ? double.NegativeInfinity : -30 + r.NextDouble() * 24;
            m.TpDb = -6 + r.NextDouble() * 6.5; m.PicoDb = m.TpDb - r.NextDouble(); m.Lra = r.Next(40) == 0 ? -1.0 : 1 + r.NextDouble() * 15;
            if (r.Next(10) != 0) { m.Tercios = new float[RocolaOsMedidaNueva.Bandas]; for (int b = 0; b < m.Tercios.Length; b++) m.Tercios[b] = r.Next(-900, 0) / 10f; }
            m.CanalMudo = r.Next(30) == 0 ? r.Next(2) : -1; m.Invertido = r.Next(40) == 0;
            m.ContinuaL = (float)(r.NextDouble() * 0.01 - 0.005); m.ContinuaR = (float)(r.NextDouble() * 0.01 - 0.005);
            m.ZumbidoHz = r.Next(20) == 0 ? (r.Next(2) == 0 ? 50 : 60) : 0; m.Unix = 1760000000L + r.Next(20000000);
            if (r.Next(5) != 0) { m.PicosEq = new float[EcualizadorDueno.Bandas]; for (int b = 0; b < m.PicosEq.Length; b++) m.PicosEq[b] = r.Next(-400, 0) / 10f; }
            m.CorteHz = r.Next(3) == 0 ? 0f : 15000 + r.Next(6000);
            if (r.Next(10) < 7)
            {
                MapaSilencios s; float dura = (float)Math.Round(m.Segundos, 2);
                if (r.Next(20) == 0) s = MapaSilencios.Mudo(dura);
                else
                {
                    s.Dura = dura; s.Desde = (float)Math.Round(r.NextDouble() * 3, 2); s.Hasta = (float)Math.Round(dura - r.NextDouble() * 3, 2);
                    if (r.Next(5) == 0) { s.HuecoDesde = (float)Math.Round(s.Desde + (s.Hasta - s.Desde) * 0.4, 2); s.HuecoHasta = (float)Math.Round(s.Desde + (s.Hasta - s.Desde) * 0.6, 2); }
                    else { s.HuecoDesde = -1f; s.HuecoHasta = -1f; }
                }
                m.ConSilencios = true; m.Silencios = s;
            }
            int z = r.Next(10); m.ZumbidoMedido = z < 2 ? -1 : z < 8 ? 0 : z == 8 ? 50 : 60;
            if (r.Next(5) != 0) { m.InicioUtil = (float)(r.NextDouble() * 4); m.FinUtil = (float)(m.Segundos - r.NextDouble() * 4); }
            return m;
        }
        private static RocolaOsFicha InventaFicha(Random r, string ruta, string clave)
        {
            RocolaOsFicha f = new RocolaOsFicha();
            f.Ruta = ruta; f.Largo = 2000000 + r.Next(10000000); f.Creada = 638000000000000000L + r.Next(); f.Escrita = f.Creada + r.Next(1000000);
            f.Alg = r.Next(30) == 0 ? 0 : RocolaOsFicha.Algoritmo; f.Clave = clave;
            f.Codificador = Codif[r.Next(Codif.Length)]; f.Ajuste = Ajustes[r.Next(Ajustes.Length)];
            f.Version = r.Next(3); f.Tasa = r.Next(8) == 0 ? 48000 : 44100; f.Kbps = new[] { 128, 192, 256, 320, 160 }[r.Next(5)]; f.Canales = r.Next(30) == 0 ? 1 : 2;
            f.Vbr = r.Next(3) == 0; f.SinCortos = r.Next(2) == 0; f.SinMarcas = r.Next(4) == 0; f.Mp3 = r.Next(20) != 0; f.Falso = r.Next(40) == 0; f.PreEco = r.Next(50) == 0;
            f.Cortada = r.Next(60) == 0; f.Mono = r.Next(50) == 0; f.Subsonico = r.Next(50) == 0; f.Invertido = r.Next(80) == 0; f.ConAna = r.Next(4) != 0;
            f.Modos = 1 << r.Next(5); f.CorteHz = r.Next(4) == 0 ? 0 : 15000 + r.Next(6000); f.CorteMp3Hz = 16000 + r.Next(4000);
            f.ParpadeoPct = r.Next(3) == 0 ? -1 : (float)Math.Round(r.NextDouble() * 5, 1); f.HuecosPct = r.Next(3) == 0 ? -1 : (float)Math.Round(r.NextDouble() * 3, 2);
            f.HuecosDb = r.Next(3) == 0 ? -99 : (float)Math.Round(-40 + r.NextDouble() * 20, 1); f.PreEcoMs = r.Next(3) == 0 ? -1 : r.Next(30);
            f.CuadrosMalos = r.Next(10) == 0 ? r.Next(40) : 0; f.CrcCon = r.Next(9000); f.CrcMal = r.Next(20) == 0 ? r.Next(5) : 0; f.CrcMusica = r.Next(3) - 1; f.Enfasis = r.Next(30) == 0 ? 1 : 0;
            f.LadoDb = (float)Math.Round(-50 + r.NextDouble() * 40, 1); f.SubDb = r.Next(3) == 0 ? -99 : (float)Math.Round(-40 + r.NextDouble() * 20, 1); f.Plr = (float)Math.Round(r.NextDouble() * 15, 1);
            f.CanalMudo = r.Next(30) == 0 ? r.Next(2) : -1; f.ContinuaL = (float)Math.Round(r.NextDouble() * 0.01, 6); f.ContinuaR = (float)Math.Round(r.NextDouble() * 0.01, 6);
            f.Fin = f.Cortada ? r.Next(10000000) : -1;
            if (r.Next(10) == 0) { long p = r.Next(100000); int k = 1 + r.Next(6); for (int i = 0; i < k; i++) { f.Tramos.Add(p); p += 1 + r.Next(5000); f.Tramos.Add(p); p += 1 + r.Next(90000); } }
            f.Unix = 1760000000L + r.Next(20000000);
            if (r.Next(10) < 7)
            {
                MapaSilencios s; s.Dura = (float)Math.Round(120 + r.NextDouble() * 300, 2); s.Desde = (float)Math.Round(r.NextDouble() * 3, 2); s.Hasta = (float)Math.Round(s.Dura - r.NextDouble() * 3, 2);
                s.HuecoDesde = -1f; s.HuecoHasta = -1f; f.ConSilencios = true; f.Silencios = s;
            }
            f.ZumbidoHz = r.Next(10) < 3 ? -1 : r.Next(10) == 0 ? 50 : 0;
            return f;
        }

        // renglones de cada tabla: 'n' en total (con la cabecera), con lo raro de una de verdad. 'desde': el numero de la primera ruta nueva (para
        // anadir despues renglones con rutas nuevas y viejas)
        private static string TextoMedida(Random r, int n, int primera, int rutasViejas, bool cabecera)
        {
            StringBuilder sb = new StringBuilder(n * 330);
            if (cabecera) sb.Append(RocolaOsMedidaTabla.Cabecera).Append("\n# (inventada por --prueba-tablas-rapidas)\n");
            List<KeyValuePair<string, char>> hechas = new List<KeyValuePair<string, char>>();
            int sig = primera;
            for (int i = 0; i < n; i++)
            {
                int q = r.Next(1000);
                if (q < 2) { sb.Append(q == 0 ? "X\tmal renglon\n" : "A\t\t1\t2\n"); continue; }
                string ruta; char cad;
                if (q < 20 && (hechas.Count > 0 || rutasViejas > 0))
                {   // la misma cancion medida otra vez (o una de las viejas, en lo anadido); algunas con la ruta en mayusculas
                    if (rutasViejas > 0 && (hechas.Count == 0 || r.Next(2) == 0)) { int k = r.Next(rutasViejas); ruta = RutaInventada(r, k); cad = k % 5 == 0 ? 'B' : 'A'; }
                    else { KeyValuePair<string, char> kv = hechas[r.Next(hechas.Count)]; ruta = kv.Key; cad = kv.Value; }
                    if (q < 5 && !ruta.StartsWith("spotify:", StringComparison.Ordinal)) ruta = Mayus(ruta);
                }
                else { ruta = RutaInventada(r, sig); cad = sig % 5 == 0 ? 'B' : 'A'; sig++; hechas.Add(new KeyValuePair<string, char>(ruta, cad)); }
                StringBuilder u = new StringBuilder(400);
                RocolaOsMedidaTabla.Renglon(u, InventaMedida(r, ruta, cad));
                string l = u.ToString();
                int v = r.Next(100);
                if (v < 3) l = CortaCampos(l, 19); else if (v < 6) l = CortaCampos(l, 21); else if (v < 8) l = CortaCampos(l, 23);
                sb.Append(l);
            }
            return sb.ToString();
        }
        private static string TextoFicha(Random r, int n, int primera, int rutasViejas, bool cabecera)
        {
            StringBuilder sb = new StringBuilder(n * 260);
            if (cabecera) sb.Append(RocolaOsFichas.Cabecera).Append('\n');
            List<string> hechas = new List<string>(), claves = new List<string>();
            int sig = primera;
            for (int i = 0; i < n; i++)
            {
                int q = r.Next(1000);
                if (q < 2) { sb.Append("/roto\t12\n"); continue; }
                string ruta;
                if (q < 20 && (hechas.Count > 0 || rutasViejas > 0))
                {
                    ruta = rutasViejas > 0 && (hechas.Count == 0 || r.Next(2) == 0) ? RutaInventada(r, r.Next(rutasViejas)) : hechas[r.Next(hechas.Count)];
                    if (q < 5) ruta = Mayus(ruta);
                }
                else { ruta = RutaInventada(r, sig++); hechas.Add(ruta); }
                string clave;
                int c = r.Next(100);
                if (c < 10) clave = "-";
                else if (c < 15 && claves.Count > 0) clave = claves[r.Next(claves.Count)];   // (el mismo contenido en otra ruta: un archivo movido)
                else { clave = "c" + r.Next().ToString("x8", CultureInfo.InvariantCulture) + r.Next().ToString("x8", CultureInfo.InvariantCulture); claves.Add(clave); }
                StringBuilder u = new StringBuilder(300);
                InventaFicha(r, ruta, clave).Renglon(u);
                string l = u.ToString();
                if (r.Next(100) < 3) l = CortaCampos(l, RocolaOsFicha.Campos);
                sb.Append(l);
            }
            return sb.ToString();
        }
        private static string TextoHuecos(Random r, int n, int primera, int rutasViejas)
        {
            StringBuilder sb = new StringBuilder(n * 120);
            List<string> hechas = new List<string>();
            int sig = primera;
            for (int i = 0; i < n; i++)
            {
                int q = r.Next(1000);
                if (q < 2) { sb.Append("/roto\t1\t2\n"); continue; }
                string ruta;
                if (q < 20 && (hechas.Count > 0 || rutasViejas > 0))
                    ruta = rutasViejas > 0 && (hechas.Count == 0 || r.Next(2) == 0) ? RutaInventada(r, r.Next(rutasViejas)) : hechas[r.Next(hechas.Count)];
                else { ruta = RutaInventada(r, sig++); hechas.Add(ruta); }
                if (ruta.StartsWith("spotify:", StringComparison.Ordinal)) { ruta = "/media/musica/suelta " + i + ".mp3"; }
                string dec = q == 999 ? "x" : (r.Next(-990, 200)).ToString(CultureInfo.InvariantCulture);
                sb.Append(ruta).Append('\t').Append(2000000 + r.Next(10000000)).Append('\t').Append(638000000000000000L + r.Next()).Append('\t')
                  .Append(r.Next(3)).Append('\t').Append(r.Next(20000)).Append('\t').Append(r.Next(50)).Append('\t').Append(r.Next(40)).Append('\t').Append(dec).Append('\n');
            }
            return sb.ToString();
        }

        // ================================================================ los volcados (todo lo que queda en memoria, en el orden del diccionario)
        private static string Valor(object v)
        {
            if (v == null) return "null";
            switch (v)
            {
                case string s: return "\"" + s + "\"";
                case float f: return "f" + BitConverter.SingleToInt32Bits(f).ToString("x8", CultureInfo.InvariantCulture);
                case double d: return "d" + BitConverter.DoubleToInt64Bits(d).ToString("x16", CultureInfo.InvariantCulture);
                case float[] a: { StringBuilder sb = new StringBuilder("["); foreach (float x in a) sb.Append(Valor(x)).Append(','); return sb.Append(']').ToString(); }
                case List<long> l: { StringBuilder sb = new StringBuilder("L["); foreach (long x in l) sb.Append(x).Append(','); return sb.Append(']').ToString(); }
                case MapaSilencios m: return "S(" + Valor(m.Desde) + Valor(m.Hasta) + Valor(m.HuecoDesde) + Valor(m.HuecoHasta) + Valor(m.Dura) + ")";
                case bool b: return b ? "1" : "0";
                case char c: return "'" + c + "'";
                case int i: return i.ToString(CultureInfo.InvariantCulture);
                case long g: return g.ToString(CultureInfo.InvariantCulture);
                default: desconocidos++; return "?" + v.GetType().Name;
            }
        }
        private static int desconocidos;
        private static readonly FieldInfo[] CamposMedida = Ordena(typeof(RocolaOsMedidaNueva).GetFields(Campos));
        private static readonly FieldInfo[] CamposFicha = Ordena(typeof(RocolaOsFicha).GetFields(Campos));
        private static readonly FieldInfo[] CamposHueco = Ordena(typeof(Entrada).GetFields(Campos));
        private static FieldInfo[] Ordena(FieldInfo[] f) { Array.Sort(f, (a, b) => string.CompareOrdinal(a.Name, b.Name)); return f; }
        private static void Objeto(StringBuilder sb, FieldInfo[] campos, object o)
        {
            foreach (FieldInfo f in campos) sb.Append(f.Name).Append('=').Append(Valor(f.GetValue(o))).Append(' ');
            sb.Append('\n');
        }
        private static string VuelcaMedida(ConcurrentDictionary<RocolaOsClaveMedida, RocolaOsMedidaNueva> t, int lineas)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("renglones ").Append(lineas).Append(" medidas ").Append(t.Count).Append('\n');
            foreach (KeyValuePair<RocolaOsClaveMedida, RocolaOsMedidaNueva> kv in t) { sb.Append(kv.Key.Cadena).Append('|').Append(kv.Key.Ruta).Append(" => "); Objeto(sb, CamposMedida, kv.Value); }
            return sb.ToString();
        }
        private static string VuelcaFicha(ConcurrentDictionary<string, RocolaOsFicha> t, ConcurrentDictionary<string, RocolaOsFicha> pc, int lineas)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("renglones ").Append(lineas).Append(" fichas ").Append(t.Count).Append(" claves ").Append(pc.Count).Append('\n');
            Dictionary<RocolaOsFicha, string> quien = new Dictionary<RocolaOsFicha, string>(ReferenceEqualityComparer.Instance);
            foreach (KeyValuePair<string, RocolaOsFicha> kv in t) { quien[kv.Value] = "T:" + kv.Key; sb.Append(kv.Key).Append(" => "); Objeto(sb, CamposFicha, kv.Value); }
            foreach (KeyValuePair<string, RocolaOsFicha> kv in pc)
            {
                string q; sb.Append("clave ").Append(kv.Key).Append(" => ");
                if (quien.TryGetValue(kv.Value, out q)) sb.Append("la misma de ").Append(q).Append('\n'); else Objeto(sb, CamposFicha, kv.Value);
            }
            return sb.ToString();
        }
        private static string VuelcaHuecos(Dictionary<string, Entrada> d, int lineas)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("renglones ").Append(lineas).Append(" archivos ").Append(d.Count).Append('\n');
            foreach (KeyValuePair<string, Entrada> kv in d) { sb.Append(kv.Key).Append(" => "); Objeto(sb, CamposHueco, kv.Value); }
            return sb.ToString();
        }
        private static string Corto(string s) { return s.Length.ToString(CultureInfo.InvariantCulture) + " caracteres"; }

        // ================================================================ cada tabla: lo mismo leyendo de la copia que del texto
        // Una tabla para la prueba: como se lee (con o sin copia), su volcado y como se escribe su copia
        private abstract class Tabla
        {
            internal string Nombre, Texto, Bin;
            internal long Desde, Largo; internal int Nuevos, Lineas; internal bool Entero, DelBak;
            internal abstract string Lee(bool conCopia);                 // lee en tablas nuevas; devuelve el volcado
            internal abstract bool Escribe(Func<bool> sigueIgual, out string motivo);   // la copia de lo ultimo leido
            internal abstract string Anade(Random r);                      // renglones para anadir al texto
            internal abstract string Inventa(Random r, int n);
        }
        private sealed class TMedida : Tabla
        {
            ConcurrentDictionary<RocolaOsClaveMedida, RocolaOsMedidaNueva> t; List<RocolaOsClaveMedida> orden; int n0;
            internal override string Lee(bool conCopia)
            {
                t = new ConcurrentDictionary<RocolaOsClaveMedida, RocolaOsMedidaNueva>(RocolaOsClaveMedidaIgual.Una);
                orden = conCopia ? new List<RocolaOsClaveMedida>() : null;
                Largo = new FileInfo(Texto).Length;
                RocolaOsMedidaTabla.CargaTabla(Texto, conCopia ? Bin : null, t, orden, out Lineas, out Desde, out Nuevos, out Entero, out DelBak);
                return VuelcaMedida(t, Lineas);
            }
            internal override bool Escribe(Func<bool> s, out string motivo) { long b; return RocolaOsMedidaTabla.EscribeRapida(Bin, Texto, Largo, t, orden, Lineas, s, out b, out motivo); }
            internal override string Inventa(Random r, int n) { n0 = n; return TextoMedida(r, n, 0, 0, true); }
            internal override string Anade(Random r) { return TextoMedida(r, 1500, n0 + 100000, n0, false); }
        }
        private sealed class TFicha : Tabla
        {
            ConcurrentDictionary<string, RocolaOsFicha> t, pc; List<string> ot, oc; int n0;
            internal override string Lee(bool conCopia)
            {
                t = new ConcurrentDictionary<string, RocolaOsFicha>(StringComparer.OrdinalIgnoreCase); pc = new ConcurrentDictionary<string, RocolaOsFicha>(StringComparer.Ordinal);
                ot = conCopia ? new List<string>() : null; oc = conCopia ? new List<string>() : null;
                Largo = new FileInfo(Texto).Length;
                RocolaOsFichas.CargaTabla(Texto, conCopia ? Bin : null, t, pc, ot, oc, out Lineas, out Desde, out Nuevos, out Entero, out DelBak);
                return VuelcaFicha(t, pc, Lineas);
            }
            internal override bool Escribe(Func<bool> s, out string motivo) { long b; return RocolaOsFichas.EscribeRapida(Bin, Texto, Largo, t, pc, ot, oc, Lineas, s, out b, out motivo); }
            internal override string Inventa(Random r, int n) { n0 = n; return TextoFicha(r, n, 0, 0, true); }
            internal override string Anade(Random r) { return TextoFicha(r, 1500, n0 + 100000, n0, false); }
        }
        private sealed class THuecos : Tabla
        {
            Dictionary<string, Entrada> d; int n0;
            internal override string Lee(bool conCopia)
            {
                d = new Dictionary<string, Entrada>(StringComparer.Ordinal);
                Largo = new FileInfo(Texto).Length;
                RocolaOsHuecos.CargaTabla(Texto, conCopia ? Bin : null, d, out Lineas, out Desde, out Nuevos, out Entero, out DelBak);
                return VuelcaHuecos(d, Lineas);
            }
            internal override bool Escribe(Func<bool> s, out string motivo)
            {
                long b;
                if (s != null && !s()) { motivo = "la tabla cambio"; return false; }   // (los huecos no tienen quien los cambie mientras se leen: solo su hilo)
                return RocolaOsHuecos.EscribeRapida(Bin, Texto, Largo, d, Lineas, out b, out motivo);
            }
            internal override string Inventa(Random r, int n) { n0 = n; return TextoHuecos(r, n, 0, 0); }
            internal override string Anade(Random r) { return TextoHuecos(r, 1500, n0 + 100000, n0); }
        }

        private static void Medida(string dir, int n) { Una(new TMedida { Nombre = "la medida", Texto = Path.Combine(dir, RocolaOsMedidaTabla.Archivo), Bin = Path.Combine(dir, "tablas", RocolaOsTablaRapida.Medida.Archivo) }, n, 55); }
        private static void Ficha(string dir, int n) { Una(new TFicha { Nombre = "las fichas", Texto = Path.Combine(dir, RocolaOsFichas.Archivo), Bin = Path.Combine(dir, "tablas", RocolaOsTablaRapida.Ficha.Archivo) }, n, 56); }
        private static void Huecos(string dir, int n) { Una(new THuecos { Nombre = "los huecos", Texto = Path.Combine(dir, RocolaOsHuecos.Archivo), Bin = Path.Combine(dir, "tablas", RocolaOsTablaRapida.Huecos.Archivo) }, n, 57); }

        private static void Una(Tabla t, int n, int semilla)
        {
            Console.WriteLine("== " + t.Nombre + " (" + n + " renglones)");
            Random r = new Random(semilla);
            File.WriteAllText(t.Texto, t.Inventa(r, n), Utf8);
            desconocidos = 0;
            string d0 = t.Lee(false); int l0 = t.Lineas;
            Si(t.Nombre + ": el texto entero sin copia (" + l0 + " renglones; volcado de " + Corto(d0) + ")", t.Desde == 0 && t.Nuevos == l0 && t.Entero && !t.DelBak && l0 >= n);
            Si(t.Nombre + ": el volcado reconoce todos los campos", desconocidos == 0);
            string d1 = t.Lee(true);
            Si(t.Nombre + ": sin copia todavia, con la copia pedida: el texto entero y lo mismo", t.Desde == 0 && d1 == d0 && t.Lineas == l0);
            string motivo;
            Si(t.Nombre + ": la copia se escribe de lo recien leido", t.Escribe(null, out motivo) && File.Exists(t.Bin) && !File.Exists(t.Bin + ".nueva"));
            long largo = new FileInfo(t.Texto).Length;
            string d2 = t.Lee(true);
            Si(t.Nombre + ": de la copia: cubre todo el texto y no lee ningun renglon de el", t.Desde == largo && t.Nuevos == 0 && t.Entero);
            Si(t.Nombre + ": de la copia: EXACTAMENTE lo mismo (cada campo, el orden del diccionario y la cuenta de renglones)", d2 == d0 && t.Lineas == l0);

            // lo de despues: renglones anadidos (rutas nuevas, medidas otra vez de las de antes, en mayusculas, rotos)
            File.AppendAllText(t.Texto, t.Anade(r), Utf8);
            string d3 = t.Lee(false); int l3 = t.Lineas;
            string d4 = t.Lee(true);
            Si(t.Nombre + ": con renglones anadidos: la copia y del texto solo esos (" + t.Nuevos + ")", t.Desde == largo && t.Nuevos == l3 - l0 && t.Nuevos > 0);
            Si(t.Nombre + ": con renglones anadidos: EXACTAMENTE lo mismo que el texto entero", d4 == d3 && t.Lineas == l3 && d3 != d0);
            Si(t.Nombre + ": la copia rehecha desde la copia y lo de despues", t.Escribe(null, out motivo));
            string d5 = t.Lee(true);
            Si(t.Nombre + ": la copia rehecha cubre todo y da lo mismo", t.Desde == new FileInfo(t.Texto).Length && t.Nuevos == 0 && d5 == d3 && t.Lineas == l3);

            // la copia que no cuadra: no se usa, sale el texto entero
            byte[] bueno = File.ReadAllBytes(t.Bin);
            Action<string, byte[]> noCuadra = delegate (string que, byte[] b)
            {
                File.WriteAllBytes(t.Bin, b);
                string d = t.Lee(true);
                Si(t.Nombre + ": " + que + ": no se usa y sale lo del texto entero", t.Desde == 0 && d == d3 && t.Lineas == l3);
            };
            byte[] x = (byte[])bueno.Clone(); x[x.Length / 2] ^= 0x20; noCuadra("la copia con un byte cambiado", x);
            noCuadra("la copia cortada", bueno.AsSpan(0, bueno.Length - 9).ToArray());
            byte[] mas = new byte[bueno.Length + 1]; bueno.CopyTo(mas, 0); noCuadra("la copia con un byte de mas", mas);
            byte[] ver = (byte[])bueno.Clone(); int pv = 1 + ver[0]; ver[pv] ^= 0x01; noCuadra("la copia de otra version", ver);
            string otra = t is TMedida ? Path.Combine(Path.GetDirectoryName(t.Bin), RocolaOsTablaRapida.Ficha.Archivo) : Path.Combine(Path.GetDirectoryName(t.Bin), RocolaOsTablaRapida.Medida.Archivo);
            if (File.Exists(otra)) noCuadra("la copia de otra tabla", File.ReadAllBytes(otra));
            File.WriteAllBytes(t.Bin, bueno);
            byte[] texto = File.ReadAllBytes(t.Texto);
            Action<string, byte[]> otroTexto = delegate (string que, byte[] b)
            {
                File.WriteAllBytes(t.Texto, b);
                string dt = t.Lee(false);
                string d = t.Lee(true);
                Si(t.Nombre + ": " + que + ": la copia no se usa y sale lo del texto entero", t.Desde == 0 && d == dt);
            };
            byte[] y = (byte[])texto.Clone(); y[200] = (byte)(y[200] == (byte)'7' ? '8' : '7'); otroTexto("el texto con otro byte al principio", y);
            byte[] z = (byte[])texto.Clone(); int pz = z.Length - 300; while (z[pz] < (byte)'0' || z[pz] > (byte)'9') pz--; z[pz] = (byte)(z[pz] == (byte)'7' ? '8' : '7'); otroTexto("el texto con otro byte al final de lo que cubre", z);
            otroTexto("el texto mas corto que lo que cubre (compactado o cortado)", texto.AsSpan(0, texto.Length / 2).ToArray());
            File.WriteAllBytes(t.Texto, texto);
            string d6 = t.Lee(true);
            Si(t.Nombre + ": con el texto de vuelta la copia vuelve a valer", t.Desde == texto.Length && d6 == d3);
        }

        // ================================================================ cuando no se escribe
        private static void NoEscribe(string dir)
        {
            Console.WriteLine("== cuando no se escribe la copia");
            TMedida t = new TMedida { Nombre = "la medida", Texto = Path.Combine(dir, RocolaOsMedidaTabla.Archivo), Bin = Path.Combine(dir, "tablas", RocolaOsTablaRapida.Medida.Archivo) };
            byte[] antes = File.ReadAllBytes(t.Bin);
            t.Lee(true);
            string motivo;
            Si("la tabla cambio mientras se leia (alguien guardo una medida): no se escribe y queda la de antes", !t.Escribe(() => false, out motivo) && motivo.Contains("cambio") && Igual(File.ReadAllBytes(t.Bin), antes) && !File.Exists(t.Bin + ".nueva"));
            File.AppendAllText(t.Texto, "A\t/media/musica/cortada a medias.mp3\t1\t2", Utf8);
            Si("el texto cambio despues de leerlo: no se escribe y queda la de antes", !t.Escribe(null, out motivo) && motivo.Contains("cambio") && Igual(File.ReadAllBytes(t.Bin), antes));
            t.Lee(true);
            Si("el texto no acaba en un renglon entero: no se escribe y queda la de antes", !t.Escribe(null, out motivo) && motivo.Contains("renglon") && Igual(File.ReadAllBytes(t.Bin), antes) && !File.Exists(t.Bin + ".nueva"));
            Si("cuando se rehace (la regla de las copias): sin copia que cuadrara si; con copia, con 2 000 renglones nuevos o 4 MB; del .bak o leyendo a medias nunca",
                RocolaOsCopias.RehaceRapida(0, 0, 0, true, false) && !RocolaOsCopias.RehaceRapida(100, 1999, 1000, true, false) && RocolaOsCopias.RehaceRapida(100, 2000, 1000, true, false)
                && RocolaOsCopias.RehaceRapida(100, 1, 4L * 1024 * 1024, true, false) && !RocolaOsCopias.RehaceRapida(0, 0, 0, true, true) && !RocolaOsCopias.RehaceRapida(0, 0, 0, false, false));
        }
        private static bool Igual(byte[] a, byte[] b) { return a.AsSpan().SequenceEqual(b); }

        // ================================================================ la rocola de verdad: Carga con la copia en una carpeta de la prueba
        private static void DeVerdad(string dir, int n)
        {
            Console.WriteLine("== la medida y las fichas de la rocola (Carga)");
            if (RocolaOsMedidaTabla.Cargada || RocolaOsFichas.Cargada) { Si("las tablas de la rocola aun sin leer", false); return; }
            string copias = Path.Combine(dir, "deverdad");
            string viejo = RocolaOsTablaRapida.CarpetaPrueba;
            RocolaOsTablaRapida.CarpetaPrueba = copias;
            try
            {
                Random r = new Random(58);
                File.WriteAllText(RocolaOsMedidaTabla.Ruta, TextoMedida(r, n, 0, 0, true), Utf8);
                File.WriteAllText(RocolaOsFichas.Ruta, TextoFicha(r, n, 0, 0, true), Utf8);
                RocolaOsMedidaTabla.Carga(); RocolaOsFichas.Carga();
                string um = RocolaOsTablaRapida.Medida.UltimaCarga, uf = RocolaOsTablaRapida.Ficha.UltimaCarga;
                Console.WriteLine("      " + um); Console.WriteLine("      " + uf);
                Si("la medida: del texto entero y la copia hecha sola (" + RocolaOsMedidaTabla.Cuantas + " medidas)", um.Contains("del texto entero") && um.Contains("copia rapida rehecha") && File.Exists(Path.Combine(copias, RocolaOsTablaRapida.Medida.Archivo)));
                Si("las fichas: del texto entero y la copia hecha sola (" + RocolaOsFichas.Cuantas + " fichas)", uf.Contains("del texto entero") && uf.Contains("copia rapida rehecha") && File.Exists(Path.Combine(copias, RocolaOsTablaRapida.Ficha.Archivo)));
                // lo que dejo Carga es lo mismo que leer el texto entero en otra tabla
                TMedida tm = new TMedida { Texto = RocolaOsMedidaTabla.Ruta, Bin = Path.Combine(copias, RocolaOsTablaRapida.Medida.Archivo) };
                tm.Lee(true);
                Si("la copia que hizo Carga cubre el texto entero", tm.Desde == new FileInfo(RocolaOsMedidaTabla.Ruta).Length && tm.Nuevos == 0);
            }
            finally { RocolaOsTablaRapida.CarpetaPrueba = viejo; }
        }

        // ================================================================ inventa y mide
        private static int Inventa(string dir, int n)
        {
            Directory.CreateDirectory(dir);
            Random r = new Random(118);
            File.WriteAllText(Path.Combine(dir, RocolaOsMedidaTabla.Archivo), TextoMedida(r, n, 0, 0, true), Utf8);
            File.WriteAllText(Path.Combine(dir, RocolaOsFichas.Archivo), TextoFicha(r, n, 0, 0, true), Utf8);
            File.WriteAllText(Path.Combine(dir, RocolaOsHuecos.Archivo), TextoHuecos(r, n, 0, 0), Utf8);
            foreach (string a in new[] { RocolaOsMedidaTabla.Archivo, RocolaOsFichas.Archivo, RocolaOsHuecos.Archivo })
                Console.WriteLine(a + ": " + (new FileInfo(Path.Combine(dir, a)).Length / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB, " + n + " renglones");
            return 0;
        }

        [StructLayout(LayoutKind.Sequential)] private struct Ts { public long S, Ns; }
        [DllImport("libc", EntryPoint = "clock_gettime")] private static extern int Cg(int c, out Ts t);
        private static double CpuMs() { Ts t; return Cg(3, out t) == 0 ? t.S * 1000.0 + t.Ns / 1e6 : 0; }   // (CLOCK_THREAD_CPUTIME_ID)
        private static int Mide(string tabla, string modo, string dir, string copias)
        {
            Tabla t;
            if (tabla == "medida") t = new TMedida { Texto = Path.Combine(dir, RocolaOsMedidaTabla.Archivo), Bin = Path.Combine(copias, RocolaOsTablaRapida.Medida.Archivo) };
            else if (tabla == "ficha") t = new TFicha { Texto = Path.Combine(dir, RocolaOsFichas.Archivo), Bin = Path.Combine(copias, RocolaOsTablaRapida.Ficha.Archivo) };
            else if (tabla == "huecos") t = new THuecos { Texto = Path.Combine(dir, RocolaOsHuecos.Archivo), Bin = Path.Combine(copias, RocolaOsTablaRapida.Huecos.Archivo) };
            else { Console.Error.WriteLine("tabla: medida, ficha o huecos"); return 2; }
            bool copia = modo == "copia";
            if (copia && !File.Exists(t.Bin)) { t.Lee(true); string m; if (!t.Escribe(null, out m)) { Console.Error.WriteLine("no se pudo hacer la copia: " + m); return 1; } Console.WriteLine("(copia hecha: " + (new FileInfo(t.Bin).Length / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB)"); return 0; }
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            long a0 = GC.GetAllocatedBytesForCurrentThread(); double c0 = CpuMs(); Stopwatch sw = Stopwatch.StartNew();
            MideLee(t, copia);
            sw.Stop(); double c1 = CpuMs(); long a1 = GC.GetAllocatedBytesForCurrentThread();
            Console.WriteLine("mide " + tabla + " " + modo + ": " + t.Lineas + " renglones" + (copia ? " (de la copia " + t.Desde + " bytes, " + t.Nuevos + " del texto)" : "")
                + ", reloj_ms " + sw.Elapsed.TotalMilliseconds.ToString("0", CultureInfo.InvariantCulture) + ", cpu_ms " + (c1 - c0).ToString("0", CultureInfo.InvariantCulture)
                + ", pide_mb " + ((a1 - a0) / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture));
            return copia && t.Desde == 0 ? 1 : 0;
        }
        // (solo la lectura, sin el volcado: lo que hace la rocola al arrancar)
        private static void MideLee(Tabla t, bool copia)
        {
            if (t is TMedida)
            {
                var d = new ConcurrentDictionary<RocolaOsClaveMedida, RocolaOsMedidaNueva>(RocolaOsClaveMedidaIgual.Una);
                RocolaOsMedidaTabla.CargaTabla(t.Texto, copia ? t.Bin : null, d, copia ? new List<RocolaOsClaveMedida>() : null, out t.Lineas, out t.Desde, out t.Nuevos, out t.Entero, out t.DelBak);
            }
            else if (t is TFicha)
            {
                var d = new ConcurrentDictionary<string, RocolaOsFicha>(StringComparer.OrdinalIgnoreCase); var pc = new ConcurrentDictionary<string, RocolaOsFicha>(StringComparer.Ordinal);
                RocolaOsFichas.CargaTabla(t.Texto, copia ? t.Bin : null, d, pc, copia ? new List<string>() : null, copia ? new List<string>() : null, out t.Lineas, out t.Desde, out t.Nuevos, out t.Entero, out t.DelBak);
            }
            else
            {
                var d = new Dictionary<string, Entrada>(StringComparer.Ordinal);
                RocolaOsHuecos.CargaTabla(t.Texto, copia ? t.Bin : null, d, out t.Lineas, out t.Desde, out t.Nuevos, out t.Entero, out t.DelBak);
            }
        }
    }
}
