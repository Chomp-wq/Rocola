// LA LETRA ALINEADA CON CANCIONES DE VERDAD (la 55, encargo L; la evaluacion que pidio el orquestador): una carpeta con el formato de
// JamendoLyrics (canciones con licencia Creative Commons y el INICIO REAL de cada verso anotado a mano; SOLO para probar: nada de eso va al
// repositorio):
//   CARPETA/JamendoLyrics.csv   URL,Filepath,Artist,Title,Genre,LicenseType,Language,...
//   CARPETA/mp3/<Filepath>      la cancion
//   CARPETA/lines/<Filepath sin .mp3>.csv   start_time,end_time,lyrics_line (un renglon por verso)
//   rocola-xp --prueba-letra-alinea real CARPETA SALIDA.tsv [PARIDAD]
// Con cada cancion arma LRC «de LRCLIB» a partir de los inicios reales (con un renglon vacio en los tramos sin voz de 3 s o mas, como las de
// LRCLIB), las pasa por el mismo lector (RocolaOsLetraSuena.DeLrc) y por la misma alineacion que el hilo (la curva del MP3 decodificado como
// suena), y escribe en SALIDA.tsv un renglon por verso: cancion, idioma, genero, caso, si quedo segura, el porque, el desfase, y el tiempo de
// verdad, el de la letra (antes) y el alineado (despues). Los casos: a (la verdad tal cual), b+1.8 y b-1.2 (desfase global), c1 y c2 (cada
// verso +-0,4 s al azar, como una LRC hecha a mano con prisa), d1 y d2 (+1,8 s y los +-0,4 juntos), e+8 y e-15 («otra version»; los versos que
// caerian antes de 0 no van), f (los versos de OTRA cancion: debe quedar sin cambios). PARIDAD: «par» o «non» (solo esa mitad de la lista, para
// ajustar con una y comprobar con la otra). El resumen lo saca Pruebas/RocolaOs/letra-alinea/real.py.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsLetraAlineaReal
    {
        private sealed class Cancion { internal string Archivo, Idioma, Genero; internal List<double> Ini = new List<double>(), Fin = new List<double>(); internal List<string> Texto = new List<string>(); }

        internal static int Corre(string dir, string salida, string paridad)
        {
            List<Cancion> cs = Lee(dir);
            if (cs.Count == 0) { Console.Error.WriteLine("no hay canciones en " + dir); return 2; }
            CultureInfo ci = CultureInfo.InvariantCulture;
            using (StreamWriter w = new StreamWriter(salida, false, new UTF8Encoding(false)))
            {
                w.WriteLine("cancion\tidioma\tgenero\tcaso\tseguro\tporque\tglobal\tmovidos\tverso\tverdad\tantes\tdespues");
                for (int i = 0; i < cs.Count; i++)
                {
                    if (paridad == "par" && (i & 1) != 0) continue;
                    if (paridad == "non" && (i & 1) == 0) continue;
                    Cancion s = cs[i];
                    string mp3 = Path.Combine(dir, "mp3", s.Archivo);
                    double total;
                    DateTime t0 = DateTime.UtcNow;
                    RocolaOsVozCurva c = Form1.RocolaOsLetraAlineaMide(mp3, null, out total);
                    if (c == null) { Console.WriteLine("NO SE PUDO: " + s.Archivo); continue; }
                    int seguras = 0;
                    foreach (string caso in new[] { "a", "b+1.8", "b-1.2", "c1", "c2", "d1", "d2", "e+8", "e-15", "f" })
                    {
                        List<double> t = new List<double>(), fin = new List<double>(); List<string> tx = new List<string>(); List<double> verdad = new List<double>();
                        if (caso == "f")
                        {   // (los versos de otra cancion, con sus tiempos: la de 7 lugares despues en la lista)
                            Cancion o = cs[(i + 7) % cs.Count];
                            t.AddRange(o.Ini); fin.AddRange(o.Fin); tx.AddRange(o.Texto);
                            for (int k = 0; k < o.Ini.Count; k++) verdad.Add(double.NaN);
                        }
                        else
                        {
                            double des = caso == "b+1.8" ? 1.8 : caso == "b-1.2" ? -1.2 : caso.StartsWith("d", StringComparison.Ordinal) ? 1.8 : caso == "e+8" ? 8 : caso == "e-15" ? -15 : 0;
                            bool prisa = caso.StartsWith("c", StringComparison.Ordinal) || caso.StartsWith("d", StringComparison.Ordinal);
                            Random az = new Random(1000 * i + (caso.EndsWith("2", StringComparison.Ordinal) ? 2 : 1));
                            double previo = double.NegativeInfinity;
                            for (int k = 0; k < s.Ini.Count; k++)
                            {
                                double x = s.Ini[k] + des + (prisa ? az.NextDouble() * 0.8 - 0.4 : 0);
                                if (x < 0) continue;
                                if (x < previo + 0.1) x = previo + 0.1;   // (en orden: una LRC no cruza sus versos)
                                previo = x;
                                t.Add(x); fin.Add(s.Fin[k] + des); tx.Add(s.Texto[k]); verdad.Add(s.Ini[k]);
                            }
                        }
                        // la LRC: cada verso y, si hasta el siguiente hay 3 s o mas sin voz, un renglon vacio al acabar (como las de LRCLIB)
                        StringBuilder lrc = new StringBuilder();
                        List<int> deVerso = new List<int>();   // (el renglon de la letra -> el verso, o -1 el vacio)
                        for (int k = 0; k < t.Count; k++)
                        {
                            lrc.Append(Marca(t[k])).Append(tx[k]).Append('\n'); deVerso.Add(k);
                            double sig = k + 1 < t.Count ? t[k + 1] : double.PositiveInfinity;
                            double f = Math.Min(Math.Max(fin[k], t[k] + 0.2), sig - 0.1);
                            if (sig - f >= 3) { lrc.Append(Marca(f)).Append('\n'); deVerso.Add(-1); }
                        }
                        RocolaOsLetra l = RocolaOsLetraSuena.DeLrc(mp3, "LRCLIB", lrc.ToString());
                        if (l == null || l.Versos.Length != deVerso.Count) { Console.WriteLine("LRC rara: " + s.Archivo + " " + caso); continue; }
                        RocolaOsAlineado r = RocolaOsAlineaCalcula.Alinea(c, l, total);
                        if (r.Seguro) seguras++;
                        double[] desp = r.Seguro && r.Tiempos != null ? r.Tiempos : l.Tiempos;
                        string porque = (r.Porque ?? "").Replace('\t', ' ');
                        for (int q = 0; q < deVerso.Count; q++)
                        {
                            int k = deVerso[q]; if (k < 0) continue;
                            w.WriteLine(s.Archivo + "\t" + s.Idioma + "\t" + s.Genero + "\t" + caso + "\t" + (r.Seguro ? 1 : 0) + "\t" + porque + "\t" + r.Global.ToString("0.000", ci) + "\t" + r.Movidos
                                + "\t" + k + "\t" + verdad[k].ToString("0.000", ci) + "\t" + l.Tiempos[q].ToString("0.000", ci) + "\t" + desp[q].ToString("0.000", ci));
                        }
                    }
                    c.Dispose();
                    Console.WriteLine((i + 1) + "/" + cs.Count + " " + s.Archivo + " (" + s.Idioma + ", " + s.Genero + "): " + s.Ini.Count + " versos, " + seguras + " de 10 casos seguros, "
                        + Math.Round((DateTime.UtcNow - t0).TotalMilliseconds) + " ms");
                }
            }
            return 0;
        }

        private static string Marca(double t)
        {
            int cs = (int)Math.Round(Math.Max(0, t) * 100);
            return "[" + (cs / 6000).ToString("00", CultureInfo.InvariantCulture) + ":" + (cs / 100 % 60).ToString("00", CultureInfo.InvariantCulture) + "." + (cs % 100).ToString("00", CultureInfo.InvariantCulture) + "]";
        }

        private static List<Cancion> Lee(string dir)
        {
            List<Cancion> r = new List<Cancion>();
            string[] meta = File.ReadAllLines(Path.Combine(dir, "JamendoLyrics.csv"), Encoding.UTF8);
            if (meta.Length < 2) return r;
            List<string> cab = Campos(meta[0]);
            int iArch = cab.IndexOf("Filepath"), iGen = cab.IndexOf("Genre"), iIdi = cab.IndexOf("Language");
            for (int k = 1; k < meta.Length; k++)
            {
                List<string> c = Campos(meta[k]);
                if (c.Count <= Math.Max(iArch, Math.Max(iGen, iIdi))) continue;
                string arch = c[iArch], lin = Path.Combine(dir, "lines", Path.GetFileNameWithoutExtension(arch) + ".csv");
                if (!File.Exists(Path.Combine(dir, "mp3", arch)) || !File.Exists(lin)) continue;
                Cancion s = new Cancion { Archivo = arch, Idioma = c[iIdi], Genero = c[iGen] };
                string[] ls = File.ReadAllLines(lin, Encoding.UTF8);
                for (int j = 1; j < ls.Length; j++)
                {
                    List<string> v = Campos(ls[j]);
                    double a, b;
                    if (v.Count < 3 || !double.TryParse(v[0], NumberStyles.Float, CultureInfo.InvariantCulture, out a) || !double.TryParse(v[1], NumberStyles.Float, CultureInfo.InvariantCulture, out b)) continue;
                    string texto = string.Join(",", v.GetRange(2, v.Count - 2)).Trim();
                    if (texto.Length == 0) continue;
                    s.Ini.Add(a); s.Fin.Add(b); s.Texto.Add(texto);
                }
                if (s.Ini.Count >= 4) r.Add(s);
            }
            return r;
        }
        // un renglon de CSV con comillas
        private static List<string> Campos(string l)
        {
            List<string> r = new List<string>(); StringBuilder sb = new StringBuilder(); bool dentro = false;
            for (int i = 0; i < l.Length; i++)
            {
                char ch = l[i];
                if (dentro) { if (ch == '"') { if (i + 1 < l.Length && l[i + 1] == '"') { sb.Append('"'); i++; } else dentro = false; } else sb.Append(ch); }
                else if (ch == '"') dentro = true;
                else if (ch == ',') { r.Add(sb.ToString()); sb.Clear(); }
                else sb.Append(ch);
            }
            r.Add(sb.ToString());
            return r;
        }
    }
}
