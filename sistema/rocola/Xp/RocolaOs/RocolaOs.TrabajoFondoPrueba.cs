// LA PRUEBA DEL TRABAJO DE FONDO Y LA MEMORIA (2-12-2026, paquete F: Pruebas/RocolaOs/cadena-nueva/fondo.sh; CADENA_NUEVA_A.md, «Menos trabajo de fondo»).
// `rocola-xp --prueba-trabajo-fondo PARTE` corre aqui y acaba el programa; cada renglon dice BIEN o MAL.
//   texto           F4: leer las tablas sin basura. Compara el lector de antes (File.ReadAllLines + Split, copiado aqui) con el de ahora (RocolaOsTexto.LeeRenglones +
//                   campos por posiciones) renglon por renglon, con 30 000 renglones de cada tabla y con renglones raros (campos de mas, de menos, vacios, formato
//                   viejo, «-inf», NaN), con los fines de linea de todo tipo y con renglones que cruzan el trozo de lectura; mide el tiempo y lo reservado
//   catalogo        F8: el catalogo abierto descomprimido con el tamano del final del gzip da los mismos bytes que el camino de antes (y el respaldo si no cuadra)
//   huecos MP3      F2: sin el repaso, «¿trae huecos?» a demanda da el veredicto del repaso, y lo mide una sola vez
//   fichas          F5: el resumen de las fichas con aviso menor (un renglon cada 500)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsTrabajoFondoPrueba
    {
        private static int bien, mal;
        private static void Es(bool ok, string que, string dato = "") { if (ok) bien++; else mal++; Console.WriteLine((ok ? "BIEN " : "MAL  ") + que + (dato.Length > 0 ? "  (" + dato + ")" : "")); }

        internal static int Corre(string[] a)
        {
            bien = mal = 0;
            string parte = a.Length > 0 ? a[0] : "texto";
            try
            {
                if (parte == "texto") Texto();
                else if (parte == "catalogo") Catalogo();
                else if (parte == "huecos" && a.Length > 1) Huecos(a[1]);
                else { Console.Error.WriteLine("uso: rocola-xp --prueba-trabajo-fondo texto | catalogo | huecos MP3"); return 2; }
            }
            catch (Exception ex) { Console.WriteLine("ERROR " + ex.GetType().Name + ": " + ex.Message + "\n" + ex.StackTrace); return 1; }
            Console.WriteLine((mal == 0 ? "TODO BIEN" : "HAY FALLOS") + ": " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

        // ---------------------------------------------------------------- LOS LECTORES DE ANTES (copiados tal cual de antes del 2-12-2026)
        private static class ViejoMedida
        {
        private static double D(string s) { if (s == "-inf") return double.NegativeInfinity; double v; return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : double.NaN; }
        private static long L(string s) { long v; return long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : 0; }
        internal static RocolaOsMedidaNueva Medida(string l)
        {
            string[] c = l.Split('\t');
            if (c.Length < 19 || c[0].Length != 1 || (c[0][0] != 'A' && c[0][0] != 'B') || c[1].Length == 0) return null;
            RocolaOsMedidaNueva m = new RocolaOsMedidaNueva();
            m.Cadena = c[0][0]; m.Ruta = c[1]; m.Largo = L(c[2]); m.Creada = L(c[3]); m.Escrita = L(c[4]); m.Alg = (int)L(c[5]); m.HuellaB = c[6];
            m.Segundos = D(c[7]); m.Lufs = D(c[8]); m.TpDb = D(c[9]); m.PicoDb = D(c[10]); m.Lra = D(c[11]);
            m.CanalMudo = (int)L(c[12]); m.Invertido = c[13] == "1"; m.ContinuaL = (float)D(c[14]); m.ContinuaR = (float)D(c[15]); m.ZumbidoHz = (int)L(c[16]);
            if (c[17] != "-")
            {
                string[] t = c[17].Split(';');
                if (t.Length == RocolaOsMedidaNueva.Bandas) { m.Tercios = new float[t.Length]; for (int b = 0; b < t.Length; b++) m.Tercios[b] = L(t[b]) / 10f; }
            }
            m.Unix = L(c[18]);
            if (c.Length >= 21)
            {   // (28-11-2026) los picos de las sondas del EQ del dueno y el corte de agudos; un renglon de antes (19 campos) va sin ellos
                if (c[19] != "-") { string[] t = c[19].Split(';'); if (t.Length == EcualizadorDueno.Bandas) { m.PicosEq = new float[t.Length]; for (int b = 0; b < t.Length; b++) m.PicosEq[b] = L(t[b]) / 10f; } }
                m.CorteHz = Math.Max(0f, (float)L(c[20]));
            }
            if (c.Length >= 23)
            {   // (28-11-2026) el mapa de silencios y el zumbido de la medida nueva; uno de antes (21 campos): sin mapa y el zumbido de XP
                m.ConSilencios = RocolaOsMedidaNueva.LeeSilencios(c[21], out m.Silencios);
                long z = L(c[22]); m.ZumbidoMedido = z == 0 || z == 50 || z == 60 ? (int)z : -1;
            }
            if (c.Length >= 24 && c[23] != "-")
            {
                string[] u = c[23].Split(';');
                double ui, uf;
                if (u.Length == 2 && !double.IsNaN(ui = D(u[0])) && !double.IsNaN(uf = D(u[1])) && ui >= 0 && uf > ui && uf < 36000) { m.InicioUtil = (float)ui; m.FinUtil = (float)uf; }
            }
            if (double.IsNaN(m.Lufs) || double.IsNaN(m.TpDb) || float.IsNaN(m.ContinuaL) || float.IsNaN(m.ContinuaR)) return null;
            if (m.CanalMudo < -1 || m.CanalMudo > 1) m.CanalMudo = -1;
            return m;
        }
        }
        private static class ViejoFicha
        {
        private static long L(string s) { long v; return long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : 0; }
        private static float F(string s) { float v; return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : 0f; }
        internal static RocolaOsFicha Ficha(string l)
        {
            string[] c = l.Split('\t');
            if (c.Length < RocolaOsFicha.Campos || c[0].Length == 0) return null;
            RocolaOsFicha f = new RocolaOsFicha();
            int i = 0;
            f.Ruta = c[i++]; f.Largo = L(c[i++]); f.Creada = L(c[i++]); f.Escrita = L(c[i++]); f.Alg = (int)L(c[i++]); f.Clave = c[i++];
            f.Codificador = c[i++]; f.Ajuste = c[i++]; f.Version = (int)L(c[i++]); f.Tasa = (int)L(c[i++]); f.Kbps = (int)L(c[i++]); f.Canales = (int)L(c[i++]);
            long b = L(c[i++]);
            f.Vbr = (b & 1) != 0; f.SinCortos = (b & 2) != 0; f.SinMarcas = (b & 4) != 0; f.Mp3 = (b & 8) != 0; f.Falso = (b & 16) != 0; f.PreEco = (b & 32) != 0;
            f.Cortada = (b & 64) != 0; f.Mono = (b & 128) != 0; f.Subsonico = (b & 256) != 0; f.Invertido = (b & 512) != 0; f.ConAna = (b & 1024) != 0;
            f.Modos = (int)L(c[i++]); f.CorteHz = F(c[i++]); f.CorteMp3Hz = F(c[i++]); f.ParpadeoPct = F(c[i++]); f.HuecosPct = F(c[i++]); f.HuecosDb = F(c[i++]); f.PreEcoMs = F(c[i++]);
            f.CuadrosMalos = (int)L(c[i++]); f.CrcCon = (int)L(c[i++]); f.CrcMal = (int)L(c[i++]); f.CrcMusica = (int)L(c[i++]); f.Enfasis = (int)L(c[i++]);
            f.LadoDb = F(c[i++]); f.SubDb = F(c[i++]); f.Plr = F(c[i++]);
            f.CanalMudo = (int)L(c[i++]); f.ContinuaL = F(c[i++]); f.ContinuaR = F(c[i++]); f.Fin = L(c[i++]);
            string t = c[i++];
            if (t != "-")
                foreach (string par in t.Split(';'))
                {
                    int g = par.IndexOf('-'); if (g <= 0) continue;
                    long a = L(par.Substring(0, g)), z = L(par.Substring(g + 1));
                    if (z > a && a >= 0) { f.Tramos.Add(a); f.Tramos.Add(z); }
                }
            f.Unix = L(c[i++]);
            if (c.Length >= RocolaOsFicha.Campos + 2)
            {
                f.ConSilencios = RocolaOsMedidaNueva.LeeSilencios(c[i++], out f.Silencios);
                long z = L(c[i++]); f.ZumbidoHz = z == 0 || z == 50 || z == 60 ? (int)z : -1;
            }
            if (f.CanalMudo < -1 || f.CanalMudo > 1) f.CanalMudo = -1;
            if (!f.ConAna && f.Mp3 && (f.CorteHz > 0 || f.SubDb > -98f || f.PreEcoMs >= 0 || f.HuecosPct >= 0)) f.ConAna = true;   // (un renglon de antes del bit: su analisis dejo algo)
            return f;
        }
        }
        private static class ViejoCopias
        {
        internal static RocolaOsCopias.Rec Copia(string l)
        {
            string[] c = l.Split('\t');
            if (c.Length != 12 || c[0].Length == 0) return null;
            RocolaOsCopias.Rec r = new RocolaOsCopias.Rec { Ruta = c[0], Base = c[4], Marcas = c[5], Artista = c[6], Isrc = c[7] };
            long v;
            if (!long.TryParse(c[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) return null; r.Largo = v;
            if (!long.TryParse(c[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) return null; r.Creada = v;
            if (!long.TryParse(c[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) return null; r.Escrita = v;
            int n;
            if (int.TryParse(c[8], NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) r.Hz = n;
            if (int.TryParse(c[9], NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) r.Kbps = n;
            r.Vbr = c[10] == "1";
            if (c[11] == "x") r.Forma = new short[0];
            else if (c[11] != "-")
            {
                string[] t = c[11].Split(';'); short[] f = new short[t.Length];
                for (int i = 0; i < t.Length; i++) { short s; if (!short.TryParse(t[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out s)) return null; f[i] = s; }
                r.Forma = f;
            }
            return r;
        }
        }

        // ---------------------------------------------------------------- las tablas inventadas
        private static List<string> RenglonesMedida(int n, Random r)
        {
            List<string> l = new List<string>(n);
            for (int i = 0; i < n; i++)
            {
                RocolaOsMedidaNueva m = new RocolaOsMedidaNueva();
                m.Cadena = r.Next(8) == 0 ? 'B' : 'A'; m.Ruta = "/rocola/musica/Artista " + (i % 977) + "/Disco " + (i % 91) + "/" + (i % 13 == 0 ? "Cañón " : "") + "pista " + i + ".mp3";
                m.HuellaB = m.Cadena == 'B' ? "h" + r.Next(1000) : "-"; m.Largo = 3000000 + r.Next(9000000); m.Creada = 639000000000000000L + r.Next(100000); m.Escrita = m.Creada + r.Next(1000);
                m.Segundos = 120 + r.NextDouble() * 300; m.Lufs = r.Next(40) == 0 ? double.NegativeInfinity : -30 + r.NextDouble() * 20; m.TpDb = -6 + r.NextDouble() * 6; m.PicoDb = m.TpDb - r.NextDouble();
                m.Lra = r.Next(10) == 0 ? -1 : r.NextDouble() * 20; m.CanalMudo = r.Next(30) == 0 ? r.Next(2) : -1; m.Invertido = r.Next(50) == 0;
                m.ContinuaL = (float)(r.NextDouble() * 0.001); m.ContinuaR = (float)(r.NextDouble() * 0.001); m.ZumbidoHz = r.Next(4) == 0 ? 50 : 0;
                if (r.Next(6) != 0) { m.Tercios = new float[RocolaOsMedidaNueva.Bandas]; for (int b = 0; b < m.Tercios.Length; b++) m.Tercios[b] = (float)Math.Round(-60 + r.NextDouble() * 50, 1); }
                m.Unix = 1790000000 + r.Next(10000000);
                if (r.Next(4) != 0) { m.PicosEq = new float[EcualizadorDueno.Bandas]; for (int b = 0; b < m.PicosEq.Length; b++) m.PicosEq[b] = (float)Math.Round(-20 + r.NextDouble() * 20, 1); }
                m.CorteHz = r.Next(5) == 0 ? 0 : 14000 + r.Next(8000);
                if (r.Next(3) != 0) { m.ConSilencios = true; m.Silencios = new MapaSilencios { Desde = 0.3f, Hasta = (float)(m.Segundos - 1), HuecoDesde = -1f, HuecoHasta = -1f, Dura = (float)m.Segundos }; }
                m.ZumbidoMedido = r.Next(4) == 0 ? -1 : (r.Next(3) == 0 ? 50 : 0);
                if (r.Next(3) != 0) { m.InicioUtil = (float)Math.Round(r.NextDouble() * 3, 1); m.FinUtil = (float)Math.Round(m.Segundos - r.NextDouble() * 5, 1); }
                StringBuilder sb = new StringBuilder(); RocolaOsMedidaTabla.Renglon(sb, m);
                l.Add(sb.ToString().TrimEnd('\n'));
            }
            return l;
        }
        private static List<string> RenglonesFicha(int n, Random r)
        {
            List<string> l = new List<string>(n);
            for (int i = 0; i < n; i++)
            {
                RocolaOsFicha f = new RocolaOsFicha();
                f.Ruta = "/rocola/musica/Artista " + (i % 977) + "/pista " + i + ".mp3"; f.Largo = 3000000 + r.Next(9000000); f.Creada = 639000000000000000L + r.Next(100000); f.Escrita = f.Creada + r.Next(1000);
                f.Clave = r.Next(5) == 0 ? "-" : "k" + r.Next(1 << 30).ToString("x"); f.Codificador = r.Next(3) == 0 ? "-" : "LAME3.99r"; f.Ajuste = r.Next(3) == 0 ? "-" : "VBR V2";
                f.Version = 1; f.Tasa = 44100; f.Kbps = 128 + r.Next(4) * 64; f.Canales = 2; f.Vbr = r.Next(2) == 0; f.SinCortos = r.Next(2) == 0; f.SinMarcas = r.Next(2) == 0; f.Mp3 = r.Next(10) != 0;
                f.Falso = r.Next(20) == 0; f.PreEco = r.Next(10) == 0; f.Cortada = r.Next(40) == 0; f.Mono = r.Next(8) == 0; f.Subsonico = r.Next(8) == 0; f.Invertido = r.Next(50) == 0; f.ConAna = r.Next(2) == 0;
                f.Modos = r.Next(16); f.CorteHz = 15000 + r.Next(6000); f.CorteMp3Hz = f.CorteHz + r.Next(100); f.ParpadeoPct = (float)Math.Round(r.NextDouble() * 30, 1); f.HuecosPct = (float)Math.Round(r.NextDouble() * 5, 2); f.HuecosDb = (float)Math.Round(-60 + r.NextDouble() * 40, 1); f.PreEcoMs = (float)Math.Round(r.NextDouble() * 12, 0);
                f.CuadrosMalos = r.Next(5) == 0 ? r.Next(20) : 0; f.CrcCon = r.Next(100); f.CrcMal = r.Next(5); f.CrcMusica = r.Next(3) - 1; f.Enfasis = r.Next(2) * 1;
                f.LadoDb = (float)Math.Round(-40 + r.NextDouble() * 40, 1); f.SubDb = (float)Math.Round(-60 + r.NextDouble() * 40, 1); f.Plr = (float)Math.Round(r.NextDouble() * 20, 1);
                f.CanalMudo = r.Next(30) == 0 ? r.Next(2) : -1; f.ContinuaL = (float)(r.NextDouble() * 0.001); f.ContinuaR = (float)(r.NextDouble() * 0.001); f.Fin = r.Next(3) == 0 ? r.Next(10000000) : -1;
                int tr = r.Next(4) == 0 ? r.Next(1, 6) : 0; long p = 1000; for (int t = 0; t < tr; t++) { f.Tramos.Add(p); p += 1 + r.Next(5000); f.Tramos.Add(p); p += r.Next(100000); }
                f.Unix = 1790000000 + r.Next(10000000);
                if (r.Next(3) != 0) { f.ConSilencios = true; f.Silencios = new MapaSilencios { Desde = 0.3f, Hasta = 200f, HuecoDesde = -1f, HuecoHasta = -1f, Dura = 201f }; }
                f.ZumbidoHz = r.Next(4) == 0 ? -1 : (r.Next(3) == 0 ? 50 : 0);
                StringBuilder sb = new StringBuilder(); f.Renglon(sb);
                l.Add(sb.ToString().TrimEnd('\n'));
            }
            return l;
        }
        private static List<string> RenglonesCopias(int n, Random r)
        {
            List<string> l = new List<string>(n);
            for (int i = 0; i < n; i++)
            {
                RocolaOsCopias.Rec c = new RocolaOsCopias.Rec { Ruta = "/rocola/musica/Artista " + (i % 977) + "/pista " + i + ".mp3", Largo = 3000000 + r.Next(9000000), Creada = 639000000000000000L + r.Next(100000), Escrita = 639000000000000000L + r.Next(100000) };
                c.Base = r.Next(4) == 0 ? "" : "titulo " + (i % 500); c.Marcas = r.Next(3) == 0 ? "" : "en vivo"; c.Artista = r.Next(5) == 0 ? "" : "artista " + (i % 977); c.Isrc = r.Next(3) == 0 ? "-" : "MXA" + (100000000 + r.Next(800000000));
                c.Hz = 44100; c.Kbps = 128 + r.Next(4) * 64; c.Vbr = r.Next(2) == 0;
                int k = r.Next(4); if (k == 0) c.Forma = null; else if (k == 1) c.Forma = new short[0]; else { c.Forma = new short[r.Next(1, 700)]; for (int j = 0; j < c.Forma.Length; j++) c.Forma[j] = (short)(r.Next(10) == 0 ? -999 : -r.Next(900)); }
                StringBuilder sb = new StringBuilder(); RocolaOsCopias.Renglon(sb, c);
                l.Add(sb.ToString().TrimEnd('\n'));
            }
            return l;
        }
        // renglones raros a partir de uno bueno: campos de menos, de mas, vacios, basura, -inf y NaN
        private static List<string> Raros(List<string> buenos, Random r, int n)
        {
            List<string> l = new List<string>();
            for (int i = 0; i < n; i++)
            {
                string b = buenos[r.Next(buenos.Count)]; string[] c = b.Split('\t');
                switch (r.Next(9))
                {
                    case 0: l.Add(string.Join("\t", c, 0, Math.Max(0, c.Length - 1 - r.Next(c.Length)))); break;
                    case 1: l.Add(b + "\textra\t" + r.Next()); break;
                    case 2: { int k = r.Next(c.Length); c[k] = ""; l.Add(string.Join("\t", c)); break; }
                    case 3: { int k = r.Next(c.Length); c[k] = "xyz"; l.Add(string.Join("\t", c)); break; }
                    case 4: { int k = r.Next(c.Length); c[k] = "-"; l.Add(string.Join("\t", c)); break; }
                    case 5: { int k = r.Next(c.Length); c[k] = "nan"; l.Add(string.Join("\t", c)); break; }
                    case 6: { int k = r.Next(c.Length); c[k] = "-inf"; l.Add(string.Join("\t", c)); break; }
                    case 7: { int k = r.Next(c.Length); c[k] = c[k] + ";" + c[k] + ";"; l.Add(string.Join("\t", c)); break; }
                    default: l.Add(b.Replace("\t", "\t\t")); break;
                }
            }
            l.Add(""); l.Add("\t"); l.Add("\t\t\t"); l.Add("A"); l.Add("A\t"); l.Add("#comentario");
            return l;
        }

        private static string Sal(RocolaOsMedidaNueva m) { if (m == null) return "null"; StringBuilder sb = new StringBuilder(); RocolaOsMedidaTabla.Renglon(sb, m); return sb.ToString() + "|" + m.HuellaB + "|" + m.Tasa; }
        private static string Sal(RocolaOsFicha f) { if (f == null) return "null"; StringBuilder sb = new StringBuilder(); f.Renglon(sb); return sb.ToString() + "|" + f.Tramos.Count + "|" + f.Silencios.Dura; }
        private static string Sal(RocolaOsCopias.Rec c) { if (c == null) return "null"; StringBuilder sb = new StringBuilder(); RocolaOsCopias.Renglon(sb, c); return sb.ToString() + "|" + (c.Forma == null ? "N" : c.Forma.Length.ToString()); }

        private static void Texto()
        {
            Random r = new Random(20261202);
            List<string> med = RenglonesMedida(30000, r), fic = RenglonesFicha(30000, r), cop = RenglonesCopias(30000, r);
            // (1) los tres lectores: el de antes y el de ahora dan lo mismo en cada renglon (bueno o raro)
            List<string> todos; int malos, nulos;
            todos = new List<string>(med); todos.AddRange(Raros(med, r, 6000)); malos = 0; nulos = 0;
            foreach (string l in todos) { string x = Sal(ViejoMedida.Medida(l)), y = Sal(RocolaOsMedidaTabla.DeRenglon(l.AsSpan())); if (x != y) { if (malos++ < 3) Console.WriteLine("   distinto: " + l + "\n     antes: " + x + "\n     ahora: " + y); } if (x == "null") nulos++; }
            Es(malos == 0 && nulos > 10 && nulos < todos.Count / 2, "F4 medida: el renglon leido igual que antes en " + todos.Count + " renglones (" + nulos + " nulos entre ellos, 6 000 raros)", malos + " distintos");
            todos = new List<string>(fic); todos.AddRange(Raros(fic, r, 6000)); malos = 0; nulos = 0;
            foreach (string l in todos) { string x = Sal(ViejoFicha.Ficha(l)), y = Sal(RocolaOsFicha.DeRenglon(l.AsSpan())); if (x != y) { if (malos++ < 3) Console.WriteLine("   distinto: " + l + "\n     antes: " + x + "\n     ahora: " + y); } if (x == "null") nulos++; }
            Es(malos == 0 && nulos > 10 && nulos < todos.Count / 2, "F4 ficha: el renglon leido igual que antes en " + todos.Count + " renglones (" + nulos + " nulos)", malos + " distintos");
            todos = new List<string>(cop); todos.AddRange(Raros(cop, r, 6000)); malos = 0; nulos = 0;
            foreach (string l in todos) { string x = Sal(ViejoCopias.Copia(l)), y = Sal(RocolaOsCopias.DeRenglon(l.AsSpan())); if (x != y) { if (malos++ < 3) Console.WriteLine("   distinto: " + l + "\n     antes: " + x + "\n     ahora: " + y); } if (x == "null") nulos++; }
            Es(malos == 0 && nulos > 10 && nulos < todos.Count / 2, "F4 copias: el renglon leido igual que antes en " + todos.Count + " renglones (" + nulos + " nulos)", malos + " distintos");
            Es(Sal(RocolaOsMedidaTabla.DeRenglon(med[5])) == Sal(RocolaOsMedidaTabla.DeRenglon(med[5].AsSpan())) && Sal(RocolaOsFicha.DeRenglon(fic[5])) == Sal(RocolaOsFicha.DeRenglon(fic[5].AsSpan())) && Sal(RocolaOsCopias.DeRenglon(cop[5])) == Sal(RocolaOsCopias.DeRenglon(cop[5].AsSpan())), "F4 las versiones con string dan lo mismo que las de span");

            // (2) el lector de archivos: los mismos renglones que File.ReadAllLines, con todos los fines de linea y los trozos
            string dir = Path.Combine(Path.GetTempPath(), "rocola-prueba-texto-" + Environment.ProcessId); Directory.CreateDirectory(dir);
            try
            {
                string[] casos = {
                    "a\nb\nc", "a\nb\nc\n", "a\r\nb\r\nc\r\n", "a\rb\rc\r", "a\r\n\r\nb\n\n\nc", "", "\n", "\r\n", "\r", "solo", "a\n\r\nb\r\r\nc",
                    new string('x', 70000) + "\nfin", "ini\n" + new string('y', 200000) + "\r\n" + new string('z', 65535) + "\n" + new string('w', 65536) + "\r\nultimo",
                    "ñandú\ncañón\n€uro\n"
                };
                int distintos = 0; int k = 0;
                foreach (string c in casos)
                {
                    string ruta = Path.Combine(dir, "c" + (k++) + ".txt"); File.WriteAllText(ruta, c, new UTF8Encoding(false));
                    string[] antes = File.ReadAllLines(ruta); List<string> ahora = new List<string>();
                    bool hubo = RocolaOsTexto.LeeRenglones(ruta, delegate (ReadOnlySpan<char> l) { ahora.Add(l.ToString()); });
                    bool igual = antes.Length == ahora.Count && hubo == (antes.Length > 0); for (int i = 0; igual && i < antes.Length; i++) if (antes[i] != ahora[i]) igual = false;
                    if (!igual) { distintos++; Console.WriteLine("   distinto en el caso " + (k - 1) + ": antes " + antes.Length + " renglones, ahora " + ahora.Count); }
                }
                Es(distintos == 0, "F4 el lector de archivos da los mismos renglones que File.ReadAllLines en " + casos.Length + " casos (\\n, \\r\\n, \\r, vacios, sin final, renglones de 200 000 caracteres, acentos)", distintos + " distintos");
                int dist2 = 0;
                for (int desfase = 65530; desfase <= 65540; desfase++)
                {
                    string c = new string('q', desfase) + "\r\nsiguiente\r\n" + new string('r', 65536) + "\r\nz";
                    string ruta = Path.Combine(dir, "t" + desfase + ".txt"); File.WriteAllText(ruta, c, new UTF8Encoding(false));
                    string[] antes = File.ReadAllLines(ruta); List<string> ahora = new List<string>(); RocolaOsTexto.LeeRenglones(ruta, delegate (ReadOnlySpan<char> l) { ahora.Add(l.ToString()); });
                    bool igual = antes.Length == ahora.Count; for (int i = 0; igual && i < antes.Length; i++) if (antes[i] != ahora[i]) igual = false;
                    if (!igual) dist2++;
                }
                Es(dist2 == 0, "F4 un «\\r\\n» partido justo en el limite del trozo de lectura (11 posiciones) se lee igual", dist2 + " distintos");
                string bom = Path.Combine(dir, "bom.txt"); File.WriteAllBytes(bom, new byte[] { 0xEF, 0xBB, 0xBF, (byte)'h', (byte)'o', (byte)'l', (byte)'a', (byte)'\n', (byte)'2' });
                List<string> lb = new List<string>(); RocolaOsTexto.LeeRenglones(bom, delegate (ReadOnlySpan<char> l) { lb.Add(l.ToString()); });
                Es(lb.Count == 2 && lb[0] == "hola" && lb[1] == "2" && File.ReadAllLines(bom)[0] == "hola", "F4 el BOM se quita como en File.ReadAllLines");
                string vacio = Path.Combine(dir, "vacio.txt"); File.WriteAllText(vacio, ""); File.WriteAllText(vacio + ".bak", "de\nrespaldo\n");
                List<string> lv = new List<string>(); bool okv = RocolaOsTexto.LeeRenglones(vacio, delegate (ReadOnlySpan<char> l) { lv.Add(l.ToString()); });
                string falta = Path.Combine(dir, "falta.txt"); File.WriteAllText(falta + ".bak", "solo\nbak\n");
                List<string> lf = new List<string>(); bool okf = RocolaOsTexto.LeeRenglones(falta, delegate (ReadOnlySpan<char> l) { lf.Add(l.ToString()); });
                bool okn = RocolaOsTexto.LeeRenglones(Path.Combine(dir, "ni.txt"), delegate (ReadOnlySpan<char> l) { });
                Es(okv && lv.Count == 2 && lv[1] == "respaldo" && okf && lf.Count == 2 && !okn, "F4 como LeeLineasSeguro: el .bak si el bueno falta o quedo vacio; nada si no hay ninguno");

                // (3) una tabla grande de verdad: leer el archivo entero con el lector de antes y con el de ahora (tiempo y bytes reservados)
                string[] nombres = { "medida", "ficha", "copias" }; List<string>[] tablas = { med, fic, cop };
                for (int t = 0; t < 3; t++)
                {
                    int tt = t;
                    string ruta = Path.Combine(dir, nombres[t] + ".txt"); File.WriteAllText(ruta, "CABECERA\n" + string.Join("\n", tablas[t]) + "\n", new UTF8Encoding(false));
                    long mb = new FileInfo(ruta).Length;
                    int viejos = 0, nuevos = 0; long hs = 0, hs2 = 0, bAntes = 0, bAhora = 0; double msAntes = 0, msAhora = 0;
                    for (int rep = 0; rep < 2; rep++)   // (la primera vuelta calienta el JIT; cuenta la segunda)
                    {
                    GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                    long b0 = GC.GetAllocatedBytesForCurrentThread(); Stopwatch sw = Stopwatch.StartNew(); viejos = 0; hs = 0;
                    foreach (string l in File.ReadAllLines(ruta))
                    {
                        if (string.IsNullOrEmpty(l) || l[0] == '#' || l == "CABECERA") continue;
                        if (t == 0) { var m = ViejoMedida.Medida(l); if (m != null) { viejos++; hs += m.Ruta.Length; } }
                        else if (t == 1) { var f = ViejoFicha.Ficha(l); if (f != null) { viejos++; hs += f.Ruta.Length; } }
                        else { var c = ViejoCopias.Copia(l); if (c != null) { viejos++; hs += c.Ruta.Length; } }
                    }
                    msAntes = sw.Elapsed.TotalMilliseconds; bAntes = GC.GetAllocatedBytesForCurrentThread() - b0;
                    GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                    b0 = GC.GetAllocatedBytesForCurrentThread(); sw.Restart(); nuevos = 0; hs2 = 0;
                    RocolaOsTexto.LeeRenglones(ruta, delegate (ReadOnlySpan<char> l)
                    {
                        if (l.Length == 0 || l[0] == '#' || l.SequenceEqual("CABECERA")) return;
                        if (tt == 0) { var m = RocolaOsMedidaTabla.DeRenglon(l); if (m != null) { nuevos++; hs2 += m.Ruta.Length; } }
                        else if (tt == 1) { var f = RocolaOsFicha.DeRenglon(l); if (f != null) { nuevos++; hs2 += f.Ruta.Length; } }
                        else { var c = RocolaOsCopias.DeRenglon(l); if (c != null) { nuevos++; hs2 += c.Ruta.Length; } }
                    });
                    msAhora = sw.Elapsed.TotalMilliseconds; bAhora = GC.GetAllocatedBytesForCurrentThread() - b0;
                    }
                    Console.WriteLine("     " + nombres[t] + ": archivo de " + (mb / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB, " + viejos + " renglones; antes " + msAntes.ToString("0", CultureInfo.InvariantCulture) + " ms y "
                        + (bAntes / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB reservados; ahora " + msAhora.ToString("0", CultureInfo.InvariantCulture) + " ms y " + (bAhora / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB reservados");
                    Es(viejos == nuevos && hs == hs2 && bAhora < bAntes / 2, "F4 " + nombres[t] + ": la tabla entera lee los mismos renglones con menos de la mitad de lo reservado", (bAntes / 1048576) + " MB -> " + (bAhora / 1048576) + " MB");
                }
            }
            finally { try { Directory.Delete(dir, true); } catch { } }
        }

        // ---------------------------------------------------------------- F8
        private static byte[] DescomprimeAntes(byte[] gz)
        {
            using (MemoryStream m = new MemoryStream(gz))
            using (GZipStream z = new GZipStream(m, CompressionMode.Decompress))
            using (MemoryStream o = new MemoryStream(gz.Length * 4))
            {
                byte[] buf = new byte[65536]; int n;
                while ((n = z.Read(buf, 0, buf.Length)) > 0) o.Write(buf, 0, n);
                return o.ToArray();
            }
        }
        private static bool Truena(byte[] gz) { try { DescomprimeAntes(gz); return false; } catch (InvalidDataException) { return true; } }
        private static void Catalogo()
        {
            Random r = new Random(7);
            StringBuilder sb = new StringBuilder(); int i = 0;
            while (sb.Length < 24 * 1024 * 1024) { sb.Append("A\t").Append(r.Next(1000000)).Append("\tArtista ").Append(i % 40000).Append('\t').Append(r.Next(100)).Append('\n'); i++; }
            byte[] crudo = Encoding.UTF8.GetBytes(sb.ToString()); sb = null;
            byte[] gz; using (MemoryStream o = new MemoryStream()) { using (GZipStream z = new GZipStream(o, CompressionLevel.Optimal, true)) z.Write(crudo, 0, crudo.Length); gz = o.ToArray(); }
            string e1; byte[] n1 = Form1.RocolaOsPgDescarga.Descomprime(gz, out e1); byte[] n2 = DescomprimeAntes(gz);
            Es(n1 != null && n1.Length == crudo.Length && n1.AsSpan().SequenceEqual(crudo) && n2.AsSpan().SequenceEqual(crudo), "F8 el catalogo descomprimido con el tamano del final del gzip es identico al de antes (" + (crudo.Length / 1048576) + " MB)", e1 ?? "");
            byte[] g2; using (MemoryStream o = new MemoryStream()) { foreach (byte[] parte in new[] { Encoding.UTF8.GetBytes("primero\n"), Encoding.UTF8.GetBytes("segundo\n") }) using (GZipStream z = new GZipStream(o, CompressionLevel.Optimal, true)) z.Write(parte, 0, parte.Length); g2 = o.ToArray(); }
            string e2; byte[] d2 = Form1.RocolaOsPgDescarga.Descomprime(g2, out e2);
            Es(d2 != null && Encoding.UTF8.GetString(d2) == "primero\nsegundo\n", "F8 un gzip de dos miembros (el tamano del final no cuadra) cae al camino de antes y da todo", e2 ?? "");
            byte[] g3 = (byte[])gz.Clone(); BitConverter.GetBytes((uint)(crudo.Length / 2)).CopyTo(g3, g3.Length - 4);
            string e3; byte[] d3 = Form1.RocolaOsPgDescarga.Descomprime(g3, out e3);
            byte[] g4 = (byte[])gz.Clone(); BitConverter.GetBytes((uint)(crudo.Length + 1000)).CopyTo(g4, g4.Length - 4);
            string e4; byte[] d4 = Form1.RocolaOsPgDescarga.Descomprime(g4, out e4);
            Es(d3 == null && d4 == null && Truena(g3) && Truena(g4), "F8 con el tamano del final mentiroso (mas chico o mas grande) pasa lo de antes: el gzip se rechaza (.NET comprueba ese tamano al acabar)", (e3 ?? "") + " / " + (e4 ?? ""));
            byte[] g5 = (byte[])gz.Clone(); BitConverter.GetBytes(0xFFFFFFF0u).CopyTo(g5, g5.Length - 4);
            string e5; byte[] d5 = Form1.RocolaOsPgDescarga.Descomprime(g5, out e5);
            Es(d5 == null && Truena(g5), "F8 con un tamano de 4 GB (basura) no reserva nada y pasa lo de antes: el gzip se rechaza", e5 ?? "");
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            long b0 = GC.GetAllocatedBytesForCurrentThread(); Stopwatch sw = Stopwatch.StartNew(); DescomprimeAntes(gz); double msA = sw.Elapsed.TotalMilliseconds; long bA = GC.GetAllocatedBytesForCurrentThread() - b0;
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            b0 = GC.GetAllocatedBytesForCurrentThread(); sw.Restart(); string e6; Form1.RocolaOsPgDescarga.Descomprime(gz, out e6); double msN = sw.Elapsed.TotalMilliseconds; long bN = GC.GetAllocatedBytesForCurrentThread() - b0;
            Console.WriteLine("     descomprimir " + (crudo.Length / 1048576) + " MB (gz de " + (gz.Length / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB): antes " + msA.ToString("0", CultureInfo.InvariantCulture) + " ms y " + (bA / 1048576) + " MB reservados; ahora " + msN.ToString("0", CultureInfo.InvariantCulture) + " ms y " + (bN / 1048576) + " MB reservados");
            Es(bN < bA / 2, "F8 reserva menos de la mitad (el arreglo exacto, sin el flujo que crece ni el ToArray)", (bA / 1048576) + " MB -> " + (bN / 1048576) + " MB");
        }

        // ---------------------------------------------------------------- F2
        private static void Huecos(string mp3)
        {
            RocolaOsHuecosMp3 m = RocolaOsHuecos.MideArchivo(mp3);
            bool esperado = RocolaOsHuecos.Veredicto(m.Candidatas, RocolaOsHuecos.Decimas(m.RellenoDb) / 10.0);
            RocolaOsHuecos.Repaso = false;
            long antes = Interlocked.Read(ref RocolaOsHuecos.MedidasAlMomento);
            bool v1 = RocolaOsHuecos.TraeHuecosParaCopias(mp3), v2 = RocolaOsHuecos.TraeHuecosParaCopias(mp3);
            long medidas = Interlocked.Read(ref RocolaOsHuecos.MedidasAlMomento) - antes;
            Es(v1 == esperado && v2 == esperado, "F2 sin el repaso, «¿trae huecos?» a demanda da el veredicto del repaso (" + (esperado ? "trae" : "no trae") + ")");
            Es(medidas == 1, "F2 y mide ese archivo una sola vez (la segunda pregunta sale de la memoria)", medidas + " medidas");
            RocolaOsHuecos.Repaso = true;
            long a2 = Interlocked.Read(ref RocolaOsHuecos.MedidasAlMomento); bool v3 = RocolaOsHuecos.TraeHuecosParaCopias(mp3);
            Es(Interlocked.Read(ref RocolaOsHuecos.MedidasAlMomento) == a2 && v3 == RocolaOsHuecos.TraeHuecos(mp3), "F2 con el repaso en marcha no mide nada a demanda: lo de siempre (lo publicado)");
            RocolaOsHuecos.Repaso = false;
            bool ninguno = RocolaOsHuecos.TraeHuecosParaCopias(Path.Combine(Path.GetTempPath(), "no-existe-" + Environment.ProcessId + ".mp3"));
            Es(!ninguno, "F2 un archivo que no existe no truena y no trae huecos");
        }
    }

    public partial class Form1
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraPruebaTrabajoFondo() { RocolaOsOrdenes.Si("--prueba-trabajo-fondo", RocolaOsTrabajoFondoPrueba.Corre); }
    }
}
