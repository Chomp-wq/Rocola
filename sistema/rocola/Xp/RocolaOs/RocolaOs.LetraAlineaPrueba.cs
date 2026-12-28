// LA PRUEBA DE LA LETRA ALINEADA CON LA VOZ (la 55, encargo L; RocolaOs.LetraAlinea.cs y RocolaOs.LetraAlineaVoz.cs). Con canciones INVENTADAS aqui
// mismo (sin IA y sin voces de verdad): una «voz» de vocales con sus formantes AL CENTRO (silabas de 0,16 a 0,30 s con una consonante de ruido
// delante), una guitarra del todo a la izquierda, unos acordes del todo a la derecha y, al centro, bajo, bombo, redoble y platillos.
//   rocola-xp --prueba-letra-alinea                         las comprobaciones (N bien y M mal; sale con 0 si no hay mal)
//   rocola-xp --prueba-letra-alinea cancion CARPETA [SEG [INTRO]]  escribe la cancion inventada (cancion.wav), la misma sin voz (sin-voz.wav), su letra
//                                                           de verdad (verdad.lrc) y la de «otra version» (otra-version.lrc: 1,8 s tarde y dos
//                                                           versos movidos 0,4 s), para el video y las capturas; SEG: lo que dura (de fabrica ~2 min); INTRO: cuando entra el primer verso (8 s)
//   rocola-xp --prueba-letra-alinea mp3 ARCHIVO.mp3 LETRA.lrc   mide un MP3 como el hilo (decodificado como suena) y dice lo que haria con esa letra,
//                                                           lo que tardo y lo que pidio de memoria
//   rocola-xp --prueba-letra-alinea barrido N [DESDE]       N canciones inventadas al azar con letras de otra version y las que no deben tocarse
//   rocola-xp --prueba-letra-alinea real CARPETA SALIDA.tsv [par|non]   con canciones de VERDAD y sus versos anotados a mano (el formato de
//                                                           JamendoLyrics; RocolaOs.LetraAlineaReal.cs; el resumen: Pruebas/RocolaOs/letra-alinea/real.py)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;

namespace Rocola
{
    // UNA CANCION INVENTADA (por trozos: nunca entera en memoria)
    internal sealed class RocolaOsCancionFalsa
    {
        internal const int Tasa = 44100;
        internal sealed class VersoF { internal double Ini; internal string Texto; internal readonly List<double> Palabras = new List<double>(); }
        private sealed class Silaba { internal double Ini, Dur, F0; internal int Vocal; internal double[] Amp; }
        private sealed class Nota { internal double Ini, Dur, F, Amp, Tau; internal int Lado, Tipo; }   // Lado: -1 izq, 0 centro, 1 der; Tipo: 0 tono, 1 bombo, 2 redoble, 3 platillo, 4 acorde
        internal readonly List<VersoF> Versos = new List<VersoF>();
        private readonly List<Silaba> silabas = new List<Silaba>();
        private readonly List<Nota> notas = new List<Nota>();
        internal double Duracion;
        private readonly bool voz, acomp, ruido, mono;
        private long pos;
        private uint azar;
        private double ruidoP1, ruidoP2, hhPrev;
        private int iSil, iNota;
        // formantes (Hz) de a, e, i, o, u
        private static readonly double[][] Formantes = { new[] { 750.0, 1250, 2550 }, new[] { 450.0, 1900, 2550 }, new[] { 300.0, 2300, 3000 }, new[] { 500.0, 900, 2500 }, new[] { 330.0, 800, 2300 } };
        private static readonly string[] Silabario = { "ma", "le", "ri", "to", "su", "na", "pe", "li", "do", "cu", "sa", "me", "vi", "ro", "nu" };
        private static readonly double[] Escala = { 196, 220, 247, 262, 294, 330, 349 };

        // semilla; conVoz/conAcomp: que lleva; soloRuido: ruido rosado al centro y nada mas; todoAlCentro: la mezcla entera en mono; segundos: lo que dura mas o menos
        internal RocolaOsCancionFalsa(int semilla, bool conVoz, bool conAcomp, bool soloRuido, bool todoAlCentro, double segundos = 120, double intro = 8, double vozDb = 0)
        {
            voz = conVoz; acomp = conAcomp; ruido = soloRuido; mono = todoAlCentro;
            azar = (uint)(semilla * 2654435761u + 12345u);
            Random r = new Random(semilla);
            // LA VOZ: versos de 3 a 6 palabras de 1 a 3 silabas; entre versos de 0,8 a 2,2 s; a la mitad, 9 s sin voz
            double t = intro; int v = 0, mitad = -1;
            while (t < segundos - 14)
            {
                VersoF ve = new VersoF { Ini = t };
                int np = 3 + r.Next(4); StringBuilder sb = new StringBuilder();
                for (int w = 0; w < np; w++)
                {
                    int ns = 1 + r.Next(3);
                    ve.Palabras.Add(t);
                    if (w > 0) sb.Append(' ');
                    for (int q = 0; q < ns; q++)
                    {
                        double dur = 0.16 + 0.14 * r.NextDouble();
                        int vocal = r.Next(5);
                        string sil = Silabario[r.Next(Silabario.Length)];
                        sil = sil.Substring(0, 1) + "aeiou"[vocal];
                        sb.Append(sil);
                        silabas.Add(new Silaba { Ini = t, Dur = dur, F0 = Escala[r.Next(Escala.Length)], Vocal = vocal });
                        t += dur + (q + 1 < ns ? 0.05 : 0.09);
                    }
                }
                ve.Texto = sb.ToString();
                Versos.Add(ve);
                t += 0.8 + 1.4 * r.NextDouble();
                v++;
                if (mitad < 0 && t > segundos * 0.45) { mitad = v; t += 9; }
            }
            Duracion = t + 8;
            foreach (Silaba s in silabas) s.Amp = Armonicos(s, 0.13 * Math.Pow(10, vozDb / 20.0));
            // EL ACOMPANAMIENTO: 120 por minuto (0,5 s por golpe)
            for (double b = 0; b < Duracion - 0.5; b += 0.5)
            {
                notas.Add(new Nota { Ini = b, Dur = 0.45, F = Escala[r.Next(Escala.Length)] * (r.Next(2) == 0 ? 1 : 2), Amp = 0.16, Tau = 0.3, Lado = -1, Tipo = 0 });     // guitarra a la izquierda
                if (r.Next(2) == 0) notas.Add(new Nota { Ini = b + 0.25, Dur = 0.22, F = Escala[r.Next(Escala.Length)] * 2, Amp = 0.10, Tau = 0.15, Lado = -1, Tipo = 0 });
                notas.Add(new Nota { Ini = b, Dur = 0.48, F = 55 * (1 + r.Next(2)), Amp = 0.22, Tau = 0.35, Lado = 0, Tipo = 0 });                                       // bajo al centro
                notas.Add(new Nota { Ini = b, Dur = 0.2, F = 90, Amp = 0.45, Tau = 0.09, Lado = 0, Tipo = 1 });                                                           // bombo
                if (((int)Math.Round(b * 2)) % 2 == 1) notas.Add(new Nota { Ini = b, Dur = 0.2, F = 0, Amp = 0.12, Tau = 0.06, Lado = 0, Tipo = 2 });                    // redoble
                notas.Add(new Nota { Ini = b, Dur = 0.1, F = 0, Amp = 0.05, Tau = 0.02, Lado = 0, Tipo = 3 }); notas.Add(new Nota { Ini = b + 0.25, Dur = 0.1, F = 0, Amp = 0.04, Tau = 0.02, Lado = 0, Tipo = 3 });
                if (((int)Math.Round(b * 2)) % 4 == 0) for (int k = 0; k < 3; k++) notas.Add(new Nota { Ini = b, Dur = 2.0, F = Escala[r.Next(Escala.Length)], Amp = 0.05, Tau = 0, Lado = 1, Tipo = 4 });   // acordes a la derecha
            }
            notas.Sort((a, b) => a.Ini.CompareTo(b.Ini));
        }
        private static double[] Armonicos(Silaba s, double nivel)
        {
            int h = Math.Max(1, (int)(4200 / s.F0));
            double[] a = new double[h]; double e = 0;
            double[] f = Formantes[s.Vocal]; double[] g = { 1.0, 0.55, 0.3 }, bw = { 90, 110, 160 };
            for (int k = 0; k < h; k++)
            {
                double fr = (k + 1) * s.F0, x = 0.02;
                for (int q = 0; q < 3; q++) { double d = (fr - f[q]) / bw[q]; x += g[q] / (1 + d * d); }
                a[k] = x; e += x * x * 0.5;
            }
            double esc = nivel / Math.Sqrt(e);
            for (int k = 0; k < h; k++) a[k] *= esc;
            return a;
        }
        private double Azar() { azar ^= azar << 13; azar ^= azar >> 17; azar ^= azar << 5; return azar / 4294967296.0 * 2 - 1; }

        // LO QUE SIGUE: n cuadros estereo entrelazados en x (devuelve los escritos; 0 al acabar)
        internal int Lee(float[] x, int n)
        {
            long fin = (long)(Duracion * Tasa);
            int m = (int)Math.Min(n, fin - pos);
            if (m <= 0) return 0;
            Array.Clear(x, 0, 2 * m);
            double t0 = pos / (double)Tasa;
            if (ruido)
            {
                for (int i = 0; i < m; i++)
                {   // (rosado a ojo: dos polos; al centro)
                    double w = Azar(); ruidoP1 = 0.997 * ruidoP1 + 0.03 * w; ruidoP2 = 0.9 * ruidoP2 + 0.1 * w;
                    float y = (float)(0.6 * ruidoP1 + 0.25 * ruidoP2 + 0.05 * w);
                    x[2 * i] = y; x[2 * i + 1] = y;
                }
                pos += m; return m;
            }
            if (acomp)
            {
                while (iNota < notas.Count && notas[iNota].Ini + notas[iNota].Dur + 0.5 < t0) iNota++;
                for (int q = iNota; q < notas.Count && notas[q].Ini < t0 + m / (double)Tasa; q++) PintaNota(notas[q], x, m, t0);
            }
            if (voz)
            {
                while (iSil < silabas.Count && silabas[iSil].Ini + silabas[iSil].Dur + 0.1 < t0) iSil++;
                for (int q = iSil; q < silabas.Count && silabas[q].Ini - 0.05 < t0 + m / (double)Tasa; q++) PintaSilaba(silabas[q], x, m, t0);
            }
            if (mono) for (int i = 0; i < m; i++) { float y = 0.5f * (x[2 * i] + x[2 * i + 1]); x[2 * i] = y; x[2 * i + 1] = y; }
            pos += m;
            return m;
        }
        private void PintaNota(Nota nt, float[] x, int m, double t0)
        {
            int i0 = Math.Max(0, (int)Math.Ceiling((nt.Ini - t0) * Tasa)), i1 = Math.Min(m, (int)Math.Ceiling((nt.Ini + nt.Dur - t0) * Tasa));
            for (int i = i0; i < i1; i++)
            {
                double t = t0 + i / (double)Tasa - nt.Ini, y;
                switch (nt.Tipo)
                {
                    case 1: y = nt.Amp * Math.Exp(-t / nt.Tau) * Math.Sin(2 * Math.PI * (90 * t - 200 * t * t)); break;
                    case 2: y = nt.Amp * Math.Exp(-t / nt.Tau) * Azar(); break;
                    case 3: { double w = Azar(); y = nt.Amp * Math.Exp(-t / nt.Tau) * (w - hhPrev); hhPrev = w; } break;
                    case 4:
                        {
                            double env = Math.Min(1, t / 0.25) * Math.Min(1, (nt.Dur - t) / 0.1);
                            y = nt.Amp * env * (Math.Sin(2 * Math.PI * nt.F * t) + 0.4 * Math.Sin(4 * Math.PI * nt.F * t));
                        }
                        break;
                    default:
                        {
                            double env = Math.Exp(-t / nt.Tau) * Math.Min(1, t / 0.004) * Math.Min(1, (nt.Dur - t) / 0.02), s = 0;
                            for (int h = 1; h <= 5; h++) s += Math.Sin(2 * Math.PI * h * nt.F * t) / h;
                            y = nt.Amp * env * s;
                        }
                        break;
                }
                float f = (float)y;
                if (nt.Lado <= 0) x[2 * i] += f;
                if (nt.Lado >= 0) x[2 * i + 1] += f;
            }
        }
        private void PintaSilaba(Silaba s, float[] x, int m, double t0)
        {
            // la consonante: 30 ms de ruido flojo justo antes
            int c0 = Math.Max(0, (int)Math.Ceiling((s.Ini - 0.03 - t0) * Tasa)), c1 = Math.Min(m, (int)Math.Ceiling((s.Ini - t0) * Tasa));
            for (int i = c0; i < c1; i++) { float y = (float)(0.025 * Azar()); x[2 * i] += y; x[2 * i + 1] += y; }
            int i0 = Math.Max(0, (int)Math.Ceiling((s.Ini - t0) * Tasa)), i1 = Math.Min(m, (int)Math.Ceiling((s.Ini + s.Dur - t0) * Tasa));
            for (int i = i0; i < i1; i++)
            {
                double t = t0 + i / (double)Tasa - s.Ini;
                double env = 0.5 - 0.5 * Math.Cos(Math.PI * Math.Min(1, t / 0.02));
                double rel = s.Dur - t; if (rel < 0.04) env *= 0.5 - 0.5 * Math.Cos(Math.PI * Math.Max(0, rel) / 0.04);
                // (un vibrato de 5,5 Hz y +-1,5 % desde los 80 ms: la fase es la integral de la frecuencia)
                double fase = 2 * Math.PI * s.F0 * (t + (t > 0.08 ? 0.015 / (2 * Math.PI * 5.5) * (1 - Math.Cos(2 * Math.PI * 5.5 * (t - 0.08))) : 0));
                double cr = Math.Cos(fase), ci = Math.Sin(fase), zr = cr, zi = ci, y = 0;
                for (int h = 0; h < s.Amp.Length; h++) { y += s.Amp[h] * zi; double nr = zr * cr - zi * ci; zi = zr * ci + zi * cr; zr = nr; }
                float f = (float)(env * y);
                x[2 * i] += f; x[2 * i + 1] += f;
            }
        }
        internal void Reinicia() { pos = 0; iSil = 0; iNota = 0; azar = 0x9E3779B9u; ruidoP1 = ruidoP2 = hhPrev = 0; }

        // LA LETRA de esta cancion con un desfase (s) y los versos que se muevan aparte (indice -> s); escala: el tempo de otra version (1 = el mismo)
        internal RocolaOsLetra Letra(double desfase, Dictionary<int, double> mueve = null, double escala = 1, string ruta = "prueba:alinea")
        {
            List<double> ts = new List<double>(); List<string> vs = new List<string>();
            double t0 = Versos.Count > 0 ? Versos[0].Ini : 0;
            for (int i = 0; i < Versos.Count; i++)
            {
                double t = t0 + (Versos[i].Ini - t0) * escala + desfase;
                double d; if (mueve != null && mueve.TryGetValue(i, out d)) t += d;
                ts.Add(Math.Round(Math.Max(0, t) * 100) / 100.0); vs.Add(Versos[i].Texto);
            }
            return new RocolaOsLetra(ruta, "LRCLIB", true, ts.ToArray(), vs.ToArray());
        }
        // la letra en LRC
        internal static string Lrc(RocolaOsLetra l)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < l.Versos.Length; i++)
            {
                long cs = (long)Math.Round(l.Tiempos[i] * 100);
                sb.Append('[').Append((cs / 6000).ToString("00", CultureInfo.InvariantCulture)).Append(':').Append((cs % 6000 / 100).ToString("00", CultureInfo.InvariantCulture))
                  .Append('.').Append((cs % 100).ToString("00", CultureInfo.InvariantCulture)).Append(']').Append(l.Versos[i]).Append('\n');
            }
            return sb.ToString();
        }
    }

    internal static class RocolaOsLetraAlineaPrueba
    {
        private static int bien, mal;
        private static void Si(string que, bool ok) { if (ok) bien++; else mal++; Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); }
        private static string S(double x) { return x.ToString("0.000", CultureInfo.InvariantCulture); }
        private static string Ms(double x) { return Math.Round(x * 1000).ToString("0", CultureInfo.InvariantCulture); }

        internal static int Corre(string[] a)
        {
            if (a.Length >= 2 && a[0] == "cancion") return Cancion(a[1], a.Length >= 3 ? double.Parse(a[2], CultureInfo.InvariantCulture) : 120, a.Length >= 4 ? double.Parse(a[3], CultureInfo.InvariantCulture) : 8);
            if (a.Length >= 3 && a[0] == "mp3")
            {
                if (Environment.GetEnvironmentVariable("ROCOLA_ALINEA_DEPURA") == "1") RocolaOsAlineaCalcula.Depura = s => Console.WriteLine("      · " + s);
                return Mp3(a[1], a[2]);
            }
            if (a.Length >= 3 && a[0] == "real")
            {
                if (Environment.GetEnvironmentVariable("ROCOLA_ALINEA_DEPURA") == "1") RocolaOsAlineaCalcula.Depura = s => Console.WriteLine("      · " + s);
                return RocolaOsLetraAlineaReal.Corre(a[1], a[2], a.Length >= 4 ? a[3] : null);
            }
            if (a.Length >= 1 && a[0] == "barrido") return Barrido(a.Length >= 2 ? int.Parse(a[1], CultureInfo.InvariantCulture) : 12, a.Length >= 3 ? int.Parse(a[2], CultureInfo.InvariantCulture) : 0);
            Console.WriteLine("LA LETRA ALINEADA CON LA VOZ (sin IA): canciones inventadas, voz de vocales al centro, instrumentos a los lados y al centro");
            // LA CANCION CON VOZ: su curva, una vez
            RocolaOsCancionFalsa can = new RocolaOsCancionFalsa(7, true, true, false, false, 150, 22);
            long mem0 = GC.GetAllocatedBytesForCurrentThread();
            Stopwatch sw = Stopwatch.StartNew();
            RocolaOsVozCurva c = Curva(can);
            sw.Stop();
            long pidio = GC.GetAllocatedBytesForCurrentThread() - mem0;
            Console.WriteLine("   la curva de " + S(can.Duracion) + " s de audio: " + c.N + " cuadros (" + (c.N / can.Duracion).ToString("0.0", CultureInfo.InvariantCulture) + " por segundo) en "
                + sw.ElapsedMilliseconds + " ms; pidio " + (pidio / 1024) + " KB; " + can.Versos.Count + " versos");
            Si("la curva sale a ~100 cuadros por segundo", Math.Abs(c.N / can.Duracion - 100) < 2);
            RocolaOsLetra verdad = can.Letra(0);
            if (Environment.GetEnvironmentVariable("ROCOLA_ALINEA_DEPURA") == "1")
            {   // (para ver lo que va decidiendo: la verdad y cada paso)
                RocolaOsAlineaCalcula.Depura = s => Console.WriteLine("      · " + s);
                for (int v = 0; v < can.Versos.Count; v++)
                {
                    StringBuilder sb = new StringBuilder("      verdad " + v + ": " + S(can.Versos[v].Ini) + " «" + can.Versos[v].Texto + "» palabras");
                    foreach (double p in can.Versos[v].Palabras) sb.Append(' ').Append(S(p));
                    Console.WriteLine(sb.ToString());
                }
            }
            // LOS DESFASES: la letra de otra version (y dos versos movidos 0,4 s en la primera)
            var casos = new List<KeyValuePair<double, Dictionary<int, double>>>
            {
                new KeyValuePair<double, Dictionary<int, double>>(1.8, new Dictionary<int, double> { { 2, 0.4 }, { 6, -0.4 } }),
                new KeyValuePair<double, Dictionary<int, double>>(-1.25, null),
                new KeyValuePair<double, Dictionary<int, double>>(20.0, null),
                new KeyValuePair<double, Dictionary<int, double>>(-20.0, null),
                new KeyValuePair<double, Dictionary<int, double>>(0.33, null),
                new KeyValuePair<double, Dictionary<int, double>>(-0.6, new Dictionary<int, double> { { 4, 0.35 } }),
                new KeyValuePair<double, Dictionary<int, double>>(7.5, null),
            };
            foreach (var cs in casos)
            {
                RocolaOsLetra l = can.Letra(cs.Key, cs.Value);
                Stopwatch s2 = Stopwatch.StartNew();
                RocolaOsAlineado r = RocolaOsAlineaCalcula.Alinea(c, l, can.Duracion);
                s2.Stop();
                string que = "desfase " + S(cs.Key) + " s" + (cs.Value != null ? " y " + cs.Value.Count + " versos movidos" : "");
                Console.WriteLine("   " + que + ": " + (r.Seguro ? "seguro" : "NO SEGURO (" + r.Porque + ")") + ", pico " + S(r.Pico) + " (" + r.Z.ToString("0.0", CultureInfo.InvariantCulture)
                    + " desviaciones, " + r.Rel.ToString("0.00", CultureInfo.InvariantCulture) + " veces el siguiente), global " + S(r.Global) + ", " + r.Movidos + " movidos, " + r.ConPalabras + " con palabras, confianza "
                    + r.Confianza + " (" + s2.ElapsedMilliseconds + " ms)");
                if (Math.Abs(cs.Key) < RocolaOsAlineaCalcula.MuertaS)
                {   // (la zona muerta: un desfase chico no se corrige)
                    Si(que + ": en la zona muerta (menos de " + Ms(RocolaOsAlineaCalcula.MuertaS) + " ms) el desfase no se corrige (global " + Ms(r.Global) + " ms)", r.Global == 0);
                    continue;
                }
                Si(que + ": seguro y el desfase global recuperado a menos de 50 ms (" + Ms(r.Global + cs.Key) + " ms)", r.Seguro && Math.Abs(r.Global + cs.Key) < 0.05);
                double peor = 0; int lejos = 0, peores = 0;
                for (int i = 0; i < l.Versos.Length && r.Seguro; i++)
                {
                    double d = Math.Abs(r.Tiempos[i] - verdad.Tiempos[i]);
                    if (d > peor) peor = d;
                    if (d > 0.06) lejos++;
                    if (d > Math.Abs(l.Tiempos[i] + r.Global - verdad.Tiempos[i]) + 0.02) peores++;
                }
                int movidos = cs.Value != null ? cs.Value.Count : 0;
                Si(que + ": cada verso a su entrada de la voz (a 60 ms o menos: " + (l.Versos.Length - lejos) + " de " + l.Versos.Length + "; el peor a " + Ms(peor) + " ms) salvo los movidos a mano, y ninguno peor que con el desfase (" + peores + ")",
                    r.Seguro && lejos <= movidos && peores == 0);
                if (cs.Value != null)
                    foreach (var mv in cs.Value)
                    {
                        bool quieto = r.Seguro && Math.Abs(r.Tiempos[mv.Key] - (l.Tiempos[mv.Key] + r.Global)) < 0.001;
                        Si(que + ": el verso " + mv.Key + " (movido " + S(mv.Value) + " s) vuelve a su entrada o se queda donde venia, nunca a otro sitio (" + Ms(r.Seguro ? r.Tiempos[mv.Key] - verdad.Tiempos[mv.Key] : double.NaN) + " ms"
                            + (quieto ? ", se quedo: la voz no es tan clara en esta mezcla" : "") + ")", r.Seguro && (quieto || Math.Abs(r.Tiempos[mv.Key] - verdad.Tiempos[mv.Key]) < 0.06));
                    }
                // las palabras
                int conP = 0, pBien = 0, pTot = 0; double pPeor = 0;
                if (r.Seguro && r.Palabras != null)
                    for (int v = 0; v < r.Palabras.Length; v++)
                    {
                        RocolaOsLetraPal p = r.Palabras[v]; if (p == null) continue; conP++;
                        List<double> pw = can.Versos[v].Palabras;
                        if (p.Ini.Length != pw.Count) { pTot += pw.Count; continue; }
                        for (int k = 0; k < pw.Count; k++) { double d = Math.Abs(p.Ini[k] - pw[k]); pTot++; if (d < 0.05) pBien++; if (d > pPeor) pPeor = d; }
                    }
                Si(que + ": las palabras que se llevaron a sus silabas, a menos de 50 ms (" + conP + " de " + l.Versos.Length + " versos; " + pBien + " de " + pTot + " palabras, la peor a " + Ms(pPeor) + " ms)",
                    r.Seguro && pBien == pTot);
            }
            // UNA LETRA HECHA A MANO CON PRISA: cada verso +-0,25 s al azar y 0,8 s tarde: el desfase si, ningun verso suelto (y ninguno peor)
            {
                Random az = new Random(5); Dictionary<int, double> prisa = new Dictionary<int, double>();
                for (int i = 0; i < can.Versos.Count; i++) prisa[i] = Math.Round((az.NextDouble() * 0.5 - 0.25) * 100) / 100.0;
                RocolaOsLetra l = can.Letra(0.8, prisa);
                RocolaOsAlineado r = RocolaOsAlineaCalcula.Alinea(c, l, can.Duracion);
                int cerca = 0, peores = 0, movMal = 0, cercaAntes = 0;
                for (int i = 0; i < l.Versos.Length && r.Seguro; i++)
                {
                    double d = Math.Abs(r.Tiempos[i] - verdad.Tiempos[i]), antes = Math.Abs(l.Tiempos[i] - verdad.Tiempos[i]);
                    if (d <= 0.06) cerca++;
                    if (Math.Abs(l.Tiempos[i] + r.Global - verdad.Tiempos[i]) <= 0.06) cercaAntes++;
                    if (d > antes + 0.02) peores++;                                                         // (quedo peor que como venia)
                    if (Math.Abs(r.Tiempos[i] - (l.Tiempos[i] + r.Global)) > 0.001 && d > 0.06) movMal++;  // (se movio y no a su entrada)
                }
                // (el mejor desfase posible para una letra asi: menos la mediana de lo que lleva cada verso)
                List<double> lleva = new List<double>(); for (int i = 0; i < l.Versos.Length; i++) lleva.Add(l.Tiempos[i] - verdad.Tiempos[i]);
                double ideal = -RocolaOsAlineaCalcula.Mediana(lleva);
                Console.WriteLine("   hecha con prisa: " + (r.Seguro ? "seguro" : "NO SEGURO (" + r.Porque + ")") + ", global " + S(r.Global) + " (el mejor posible " + S(ideal) + "), " + r.Movidos + " movidos, confianza " + r.Confianza);
                Si("una letra hecha con prisa (+-0,25 s por verso y 0,8 s tarde): seguro, el desfase a menos de 0,15 s del mejor posible (" + Ms(r.Global - ideal) + " ms), ningun verso movido suelto (" + r.Movidos + ") y ninguno peor que como venia (" + peores + ")",
                    r.Seguro && Math.Abs(r.Global - ideal) < 0.15 && r.Movidos == 0 && movMal == 0 && peores == 0);
            }
            // LA VOZ MAS BAJA EN LA MEZCLA (-8 dB): o bien o sin cambios, nunca mal
            {
                RocolaOsCancionFalsa baja = new RocolaOsCancionFalsa(7, true, true, false, false, 150, 22, -8);
                RocolaOsVozCurva cb = Curva(baja);
                RocolaOsLetra l = baja.Letra(1.8);
                RocolaOsAlineado r = RocolaOsAlineaCalcula.Alinea(cb, l, baja.Duracion); cb.Dispose();
                double peor = 0; for (int i = 0; i < l.Versos.Length && r.Seguro; i++) peor = Math.Max(peor, Math.Abs(r.Tiempos[i] - verdad.Tiempos[i]));
                Si("la voz 8 dB mas baja: o bien (cada verso a 60 ms o menos) o sin cambios, nunca mal (" + (r.Seguro ? "global " + Ms(r.Global) + " ms, el peor verso a " + Ms(peor) + " ms" : r.Porque) + ")",
                    !r.Seguro || (Math.Abs(r.Global + 1.8) < 0.05 && peor <= 0.06));
            }
            // YA BIEN: la de verdad no se mueve
            {
                RocolaOsAlineado r = RocolaOsAlineaCalcula.Alinea(c, verdad, can.Duracion);
                double peor = 0; for (int i = 0; i < verdad.Versos.Length && r.Seguro; i++) peor = Math.Max(peor, Math.Abs(r.Tiempos[i] - verdad.Tiempos[i]));
                Si("la letra ya alineada: desfase 0 y ningun verso se mueve mas de 30 ms (" + (r.Seguro ? "global " + Ms(r.Global) + " ms, el que mas " + Ms(peor) + " ms" : r.Porque) + ")",
                    !r.Seguro || (r.Global == 0 && peor <= 0.03));
                // la tabla: el renglon y de vuelta
                string tx = RocolaOsAlineaCalcula.Texto(verdad, r);
                RocolaOsAlineado r2 = RocolaOsAlineaCalcula.DeTexto(verdad, tx);
                bool igual = r2 != null && r2.Seguro == r.Seguro;
                for (int i = 0; igual && r.Seguro && i < r.Tiempos.Length; i++) igual = Math.Abs(r.Tiempos[i] - r2.Tiempos[i]) < 0.0015;
                Si("el renglon de la tabla y de vuelta da lo mismo (" + tx.Length + " letras)", igual);
            }
            {   // de una con desfase: el renglon con las palabras
                RocolaOsLetra l = can.Letra(1.8, new Dictionary<int, double> { { 2, 0.4 } });
                RocolaOsAlineado r = RocolaOsAlineaCalcula.Alinea(c, l, can.Duracion);
                string tx = RocolaOsAlineaCalcula.Texto(l, r);
                RocolaOsLetra a1 = RocolaOsAlineaCalcula.Aplica(l, r), a2 = RocolaOsAlineaCalcula.Aplica(l, RocolaOsAlineaCalcula.DeTexto(l, tx));
                bool igual = a1 != null && a2 != null && ReferenceEquals(a2.Versos, l.Versos);
                for (int i = 0; igual && i < a1.Tiempos.Length; i++) igual = Math.Abs(a1.Tiempos[i] - a2.Tiempos[i]) < 0.0015;
                int np = 0;
                for (int v = 0; igual && a1.Palabras != null && v < a1.Palabras.Length; v++)
                {
                    RocolaOsLetraPal p1 = a1.Palabras[v], p2 = a2.Palabras != null ? a2.Palabras[v] : null;
                    if (p1 == null) { igual = p2 == null; continue; }
                    igual = p2 != null && p1.Ini.Length == p2.Ini.Length; np++;
                    for (int k = 0; igual && k < p1.Ini.Length; k++) igual = Math.Abs(p1.Ini[k] - p2.Ini[k]) < 0.0015;
                    if (igual) igual = Math.Abs(p1.Fin[p1.Fin.Length - 1] - p2.Fin[p2.Fin.Length - 1]) < 0.0015;
                }
                Si("con desfase: el renglon de la tabla (" + tx.Length + " letras) y de vuelta da la misma letra alineada, con sus palabras (" + np + " versos) y los MISMOS versos", igual && np > 0);
                Si("la huella cambia si cambia la letra", RocolaOsAlineaCalcula.Huella(l) != RocolaOsAlineaCalcula.Huella(can.Letra(1.81)) && RocolaOsAlineaCalcula.Huella(l) == RocolaOsAlineaCalcula.Huella(can.Letra(1.8, new Dictionary<int, double> { { 2, 0.4 } })));
            }
            // LO QUE NO ESTA SEGURO SE QUEDA COMO VIENE
            {
                RocolaOsLetra l = can.Letra(1.8);
                RocolaOsCancionFalsa sinVoz = new RocolaOsCancionFalsa(7, false, true, false, false, 150, 22);
                RocolaOsVozCurva cs = Curva(sinVoz);
                RocolaOsAlineado r = RocolaOsAlineaCalcula.Alinea(cs, l, can.Duracion); cs.Dispose();
                Si("sin voz (los mismos instrumentos): SIN CAMBIOS (" + r.Porque + ")", !r.Seguro && RocolaOsAlineaCalcula.Aplica(l, r) == null);
                RocolaOsCancionFalsa rui = new RocolaOsCancionFalsa(7, false, false, true, false, 150, 22);
                cs = Curva(rui);
                r = RocolaOsAlineaCalcula.Alinea(cs, l, can.Duracion); cs.Dispose();
                Si("solo ruido: SIN CAMBIOS (" + r.Porque + ")", !r.Seguro);
                foreach (double esc in new[] { 1.06, 0.97, 1.03 })
                {
                    RocolaOsLetra lt = can.Letra(0.5, null, esc);
                    r = RocolaOsAlineaCalcula.Alinea(c, lt, can.Duracion);
                    Si("la letra de otra version con otro tempo (x" + esc.ToString("0.00", CultureInfo.InvariantCulture) + "): SIN CAMBIOS (" + r.Porque + ")", !r.Seguro);
                }
                // la letra de OTRA cancion (los tiempos de otra cancion inventada)
                RocolaOsCancionFalsa otra = new RocolaOsCancionFalsa(99, true, true, false, false, 150, 22);
                RocolaOsLetra lo = otra.Letra(0);
                r = RocolaOsAlineaCalcula.Alinea(c, lo, can.Duracion);
                Si("la letra de otra cancion: SIN CAMBIOS (" + r.Porque + ")", !r.Seguro);
                // todo al centro (mono): o la alinea bien o la deja
                RocolaOsCancionFalsa mono = new RocolaOsCancionFalsa(7, true, true, false, true, 150, 22);
                cs = Curva(mono);
                r = RocolaOsAlineaCalcula.Alinea(cs, l, can.Duracion); cs.Dispose();
                Si("la mezcla en mono (todo al centro): o bien o sin cambios, nunca mal (" + (r.Seguro ? "global " + Ms(r.Global) + " ms" : r.Porque) + ")", !r.Seguro || Math.Abs(r.Global + 1.8) < 0.05);
                // pocas lineas
                RocolaOsLetra corta = new RocolaOsLetra("prueba:corta", "LRCLIB", true, new[] { l.Tiempos[0], l.Tiempos[1], l.Tiempos[2] }, new[] { l.Versos[0], l.Versos[1], l.Versos[2] });
                r = RocolaOsAlineaCalcula.Alinea(c, corta, can.Duracion);
                Si("una letra de 3 versos: SIN CAMBIOS (" + r.Porque + ")", !r.Seguro);
                RocolaOsLetra sinT = new RocolaOsLetra("prueba:sin", "el MP3", false, null, l.Versos);
                r = RocolaOsAlineaCalcula.Alinea(c, sinT, can.Duracion);
                Si("una letra sin tiempos: SIN CAMBIOS", !r.Seguro);
            }
            c.Dispose();
            // LA TABLA
            Tabla();
            // LO QUE SE VE: la letra alineada tiene la misma forma (el dibujo cambia los tiempos sin rehornear)
            {
                RocolaOsLetra l = can.Letra(1.8);
                RocolaOsLetra al = new RocolaOsLetra(l.Ruta, l.Proveedor, true, can.Letra(0).Tiempos, l.Versos);
                Si("la alineada tiene la misma columna (los mismos versos y tramos sin voz)", RocolaOsLetraModelo.MismaForma(RocolaOsLetraModelo.Arma(l, can.Duracion), RocolaOsLetraModelo.Arma(al, can.Duracion)));
            }
            Console.WriteLine(bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

        private static RocolaOsVozCurva Curva(RocolaOsCancionFalsa can)
        {
            can.Reinicia();
            RocolaOsVozCurva c = new RocolaOsVozCurva(RocolaOsCancionFalsa.Tasa, 2, can.Duracion);
            float[] buf = new float[2 * 4096]; int k;
            while ((k = can.Lee(buf, 4096)) > 0) c.Procesa(buf, 0, 2 * k);
            return c;
        }

        private static void Tabla()
        {
            string d = Path.Combine(Path.GetTempPath(), "rocola-letra-alinea-" + Environment.ProcessId.ToString(CultureInfo.InvariantCulture));
            Directory.CreateDirectory(d);
            string f = Path.Combine(d, "rocola_letra_alineada.txt");
            try
            {
                RocolaOsLetraAlineaTabla.RutaOverride = f; RocolaOsLetraAlineaTabla.Olvida();
                RocolaOsLetraAlineaTabla.Pon("/musica/a.mp3\t1\t2\t00000000000000aa\t1", "S|-1800|90||");
                RocolaOsLetraAlineaTabla.Pon("/musica/b.mp3\t1\t2\t00000000000000bb\t1", "N|sin voz");
                RocolaOsLetraAlineaTabla.Pon("/musica/a.mp3\t1\t2\t00000000000000aa\t1", "S|-1700|91||");
                RocolaOsLetraAlineaTabla.Olvida();
                Si("la tabla: lo ultimo de cada clave, tambien leyendo el archivo de nuevo", RocolaOsLetraAlineaTabla.Lee("/musica/a.mp3\t1\t2\t00000000000000aa\t1") == "S|-1700|91||"
                    && RocolaOsLetraAlineaTabla.Lee("/musica/b.mp3\t1\t2\t00000000000000bb\t1") == "N|sin voz" && RocolaOsLetraAlineaTabla.Lee("/musica/c.mp3\t1\t2\t00000000000000cc\t1") == null);
                // (la 65, I) un nombre con retorno de carro (se puede en NTFS desde Linux): partia el renglon y al reabrir no se hallaba, se alineaba en cada arranque
                string raro = Path.Combine(d, "a\rb.mp3"); File.WriteAllBytes(raro, new byte[5]);
                RocolaOsLetraAlineaTabla.Pon(RocolaOsLetraAlinea.ClaveDe(raro, 77UL), "N|raro"); RocolaOsLetraAlineaTabla.Olvida();
                Si("la tabla: un nombre con retorno de carro tambien se halla al reabrir", RocolaOsLetraAlineaTabla.Lee(RocolaOsLetraAlinea.ClaveDe(raro, 77UL)) == "N|raro");
                for (int i = 0; i < RocolaOsLetraAlineaTabla.Tope + RocolaOsLetraAlineaTabla.Holgura + 10; i++)
                    RocolaOsLetraAlineaTabla.Pon("/musica/m" + i.ToString(CultureInfo.InvariantCulture) + ".mp3\t1\t2\t0\t1", "N|x");
                int n = RocolaOsLetraAlineaTabla.Renglones;
                long bytes = new FileInfo(f).Length;
                Si("la tabla con tope: " + n + " renglones (" + (bytes / 1024) + " KB) tras " + (RocolaOsLetraAlineaTabla.Tope + RocolaOsLetraAlineaTabla.Holgura + 13) + " escritos, y lo ultimo sigue",
                    n <= RocolaOsLetraAlineaTabla.Tope + RocolaOsLetraAlineaTabla.Holgura && RocolaOsLetraAlineaTabla.Lee("/musica/m" + (RocolaOsLetraAlineaTabla.Tope + RocolaOsLetraAlineaTabla.Holgura + 9).ToString(CultureInfo.InvariantCulture) + ".mp3\t1\t2\t0\t1") == "N|x");
            }
            finally
            {
                RocolaOsLetraAlineaTabla.RutaOverride = null; RocolaOsLetraAlineaTabla.Olvida();
                try { Directory.Delete(d, true); } catch { }
            }
        }

        // ---------- EL BARRIDO: muchas canciones inventadas distintas (semilla, voz mas alta o mas baja, mezcla en mono o no) con letras de otra
        // version (desfase al azar de -25 a +25 s, dos versos movidos, a veces hecha con prisa) y las que NO deben tocarse (sin voz, otro tempo,
        // la letra de otra cancion). Cuenta las bien, las sin cambios y las MAL (seguras y algun verso peor que como venia, o el desfase mal) ----------
        private static void Est(string que, RocolaOsAlineado r)
        {
            if (Environment.GetEnvironmentVariable("ROCOLA_ALINEA_DEPURA") != "2") return;
            Console.WriteLine("   EST " + que + ": " + (r.Seguro ? "SEGURO" : "no") + " pico=" + S(r.Pico) + " z=" + r.Z.ToString("0.0", CultureInfo.InvariantCulture)
                + " rel=" + r.Rel.ToString("0.00", CultureInfo.InvariantCulture) + " versos=" + r.Versos + " cuadran=" + r.Cuadran + " porque=" + r.Porque);
        }
        private static int Barrido(int n, int desde)
        {
            int bienB = 0, igual = 0, malB = 0, noTocar = 0, tocadas = 0;
            if (Environment.GetEnvironmentVariable("ROCOLA_ALINEA_DEPURA") == "1") RocolaOsAlineaCalcula.Depura = x => Console.WriteLine("      · " + x);
            for (int s = desde; s < desde + n; s++)
            {
                Random az = new Random(2026 + s);
                double vozDb = -10 + 12 * az.NextDouble();
                bool mono = az.Next(4) == 0;
                RocolaOsCancionFalsa can = new RocolaOsCancionFalsa(100 + s, true, true, false, mono, 140 + 40 * az.NextDouble(), 26, vozDb);
                RocolaOsVozCurva c = Curva(can);
                RocolaOsLetra verdad = can.Letra(0);
                for (int k = 0; k < 4; k++)
                {
                    double des = Math.Round((az.NextDouble() * 50 - 25) * 100) / 100.0;
                    Dictionary<int, double> mv = new Dictionary<int, double>();
                    if (k == 3) for (int i = 0; i < can.Versos.Count; i++) mv[i] = Math.Round((az.NextDouble() * 0.5 - 0.25) * 100) / 100.0;   // (con prisa)
                    else { mv[az.Next(can.Versos.Count)] = 0.4; mv[az.Next(can.Versos.Count)] = -0.35; }
                    RocolaOsLetra l = can.Letra(des, mv);
                    RocolaOsAlineado r = RocolaOsAlineaCalcula.Alinea(c, l, can.Duracion);
                    Est("buena " + (k == 3 ? "con prisa" : "movida"), r);
                    if (!r.Seguro) { igual++; continue; }
                    bool mal = false; int cerca = 0;
                    for (int i = 0; i < l.Versos.Length; i++)
                    {
                        double d = Math.Abs(r.Tiempos[i] - verdad.Tiempos[i]), antes = Math.Abs(l.Tiempos[i] + r.Global - verdad.Tiempos[i]);
                        if (d > antes + 0.02) { mal = true; Console.WriteLine("      verso " + i + ": verdad " + S(verdad.Tiempos[i]) + " letra " + S(l.Tiempos[i]) + " con el global " + S(l.Tiempos[i] + r.Global) + " y quedo en " + S(r.Tiempos[i])); }
                        if (d <= 0.06) cerca++;
                    }
                    double eg = Math.Abs(r.Global + des);
                    if (r.Global == 0 && Math.Abs(des) < RocolaOsAlineaCalcula.MuertaS + 0.05) eg = 0;   // (la zona muerta: un desfase chico no se corrige)
                    if (k != 3 && eg > 0.05) mal = true;
                    if (Environment.GetEnvironmentVariable("ROCOLA_ALINEA_DEPURA") == "2") Console.WriteLine("   PREC " + r.Clara.ToString("0.00", CultureInfo.InvariantCulture) + " " + r.Versos + " " + (r.Precisos / (double)Math.Max(1, r.Versos)).ToString("0.00", CultureInfo.InvariantCulture) + " movidos=" + r.Movidos + (mal ? " MAL" : " bien") + (mono ? " mono" : "") + " voz=" + vozDb.ToString("0.0", CultureInfo.InvariantCulture));
                    if (mal) { malB++; Console.WriteLine("   MAL: semilla " + (100 + s) + " voz " + vozDb.ToString("0.0", CultureInfo.InvariantCulture) + " dB" + (mono ? " mono" : "") + " desfase " + S(des) + (k == 3 ? " con prisa" : "") + ": global " + S(r.Global)); }
                    else bienB++;
                }
                // lo que NO debe tocarse
                foreach (double esc in new[] { 1.03, 0.97 })
                {
                    RocolaOsAlineado r = RocolaOsAlineaCalcula.Alinea(c, can.Letra(0.7, null, esc), can.Duracion);
                    Est("no tocar: tempo", r); noTocar++; if (r.Seguro) { tocadas++; Console.WriteLine("   TOCADA: semilla " + (100 + s) + " otro tempo x" + esc.ToString("0.00", CultureInfo.InvariantCulture)); }
                }
                {
                    RocolaOsCancionFalsa otra = new RocolaOsCancionFalsa(900 + s, true, true, false, false, 160, 26);
                    RocolaOsAlineado r = RocolaOsAlineaCalcula.Alinea(c, otra.Letra(0), can.Duracion);
                    Est("no tocar: otra cancion", r); noTocar++; if (r.Seguro) { tocadas++; Console.WriteLine("   TOCADA: semilla " + (100 + s) + " letra de otra cancion"); }
                }
                c.Dispose();
                RocolaOsCancionFalsa sin = new RocolaOsCancionFalsa(100 + s, false, true, false, mono, 140, 26);
                RocolaOsVozCurva cs = Curva(sin);
                {
                    RocolaOsAlineado r = RocolaOsAlineaCalcula.Alinea(cs, can.Letra(1.0), can.Duracion);
                    Est("no tocar: sin voz", r); noTocar++; if (r.Seguro) { tocadas++; Console.WriteLine("   TOCADA: semilla " + (100 + s) + " sin voz"); }
                }
                cs.Dispose();
            }
            Console.WriteLine("BARRIDO: " + n + " canciones; con letra de otra version: " + bienB + " bien, " + igual + " sin cambios, " + malB + " MAL; las que no deben tocarse: "
                + (noTocar - tocadas) + " de " + noTocar + " sin tocar");
            return malB == 0 && tocadas == 0 ? 0 : 1;
        }

        // ---------- la cancion para el video y las capturas ----------
        private static int Cancion(string carpeta, double segundos, double intro)
        {
            Directory.CreateDirectory(carpeta);
            RocolaOsCancionFalsa can = new RocolaOsCancionFalsa(7, true, true, false, false, segundos, intro);
            Wav(can, Path.Combine(carpeta, "cancion.wav"));
            Wav(new RocolaOsCancionFalsa(7, false, true, false, false, segundos, intro), Path.Combine(carpeta, "sin-voz.wav"));
            File.WriteAllText(Path.Combine(carpeta, "verdad.lrc"), RocolaOsCancionFalsa.Lrc(can.Letra(0)));
            File.WriteAllText(Path.Combine(carpeta, "otra-version.lrc"), RocolaOsCancionFalsa.Lrc(can.Letra(1.8, new Dictionary<int, double> { { 2, 0.4 }, { 6, -0.4 } })));
            StringBuilder sb = new StringBuilder();
            for (int v = 0; v < can.Versos.Count; v++)
            {
                sb.Append(v).Append('\t').Append(S(can.Versos[v].Ini)).Append('\t');
                foreach (double p in can.Versos[v].Palabras) sb.Append(S(p)).Append(' ');
                sb.Append('\t').Append(can.Versos[v].Texto).Append('\n');
            }
            File.WriteAllText(Path.Combine(carpeta, "verdad.txt"), sb.ToString());
            Console.WriteLine("duracion=" + S(can.Duracion) + " versos=" + can.Versos.Count);
            return 0;
        }
        private static void Wav(RocolaOsCancionFalsa can, string ruta)
        {
            can.Reinicia();
            long n = (long)(can.Duracion * RocolaOsCancionFalsa.Tasa);
            using (FileStream f = new FileStream(ruta, FileMode.Create))
            using (BinaryWriter w = new BinaryWriter(f))
            {
                w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write((int)(36 + n * 4)); w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(RocolaOsCancionFalsa.Tasa); w.Write(RocolaOsCancionFalsa.Tasa * 4); w.Write((short)4); w.Write((short)16);
                w.Write(Encoding.ASCII.GetBytes("data")); w.Write((int)(n * 4));
                float[] buf = new float[2 * 4096]; int k;
                while ((k = can.Lee(buf, 4096)) > 0)
                    for (int i = 0; i < 2 * k; i++) w.Write((short)Math.Max(-32768, Math.Min(32767, Math.Round(buf[i] * 0.7 * 32767))));
            }
        }

        // ---------- un MP3 como lo mide el hilo ----------
        private static int Mp3(string mp3, string lrc)
        {
            RocolaOsLetra l = RocolaOsLetraSuena.DeLrc(mp3, "LRCLIB", File.ReadAllText(lrc));
            if (l == null) { Console.Error.WriteLine("la letra no tiene tiempos"); return 2; }
            long mem0 = GC.GetAllocatedBytesForCurrentThread();
            TimeSpan cpu0 = Process.GetCurrentProcess().TotalProcessorTime;
            int gc0 = GC.CollectionCount(0), gc2 = GC.CollectionCount(2);
            TimeSpan pausa0 = GC.GetTotalPauseDuration();
            long ws0 = Environment.WorkingSet;
            Stopwatch sw = Stopwatch.StartNew();
            double total;
            RocolaOsVozCurva c = Form1.RocolaOsLetraAlineaMide(mp3, null, out total);
            if (c == null) { Console.Error.WriteLine("no se pudo decodificar"); return 2; }
            long tCurva = sw.ElapsedMilliseconds;
            RocolaOsAlineado r = RocolaOsAlineaCalcula.Alinea(c, l, total);
            sw.Stop();
            TimeSpan cpu = Process.GetCurrentProcess().TotalProcessorTime - cpu0;
            long pidio = GC.GetAllocatedBytesForCurrentThread() - mem0;
            Console.WriteLine("mp3=" + Path.GetFileName(mp3) + " duracion=" + S(total) + " cuadros=" + c.N + " seguro=" + (r.Seguro ? 1 : 0) + " porque=«" + r.Porque + "» global_ms=" + Ms(r.Global)
                + " pico=" + S(r.Pico) + " z=" + r.Z.ToString("0.0", CultureInfo.InvariantCulture) + " rel=" + r.Rel.ToString("0.00", CultureInfo.InvariantCulture)
                + " movidos=" + r.Movidos + " con_palabras=" + r.ConPalabras + " cuadran=" + r.Cuadran + "/" + r.Versos + " confianza=" + r.Confianza);
            Console.WriteLine("ms_total=" + sw.ElapsedMilliseconds + " ms_curva=" + tCurva + " ms_cpu=" + Math.Round(cpu.TotalMilliseconds) + " kb_pedidos=" + (pidio / 1024)
                + " gc0=" + (GC.CollectionCount(0) - gc0) + " gc2=" + (GC.CollectionCount(2) - gc2) + " pausa_gc_ms=" + Math.Round((GC.GetTotalPauseDuration() - pausa0).TotalMilliseconds, 1).ToString(CultureInfo.InvariantCulture)
                + " gc_servidor=" + (System.Runtime.GCSettings.IsServerGC ? 1 : 0) + " memoria_mb=" + (ws0 >> 20) + "->" + (Environment.WorkingSet >> 20) + " tabla=«" + RocolaOsAlineaCalcula.Texto(l, r) + "»");
            if (r.Seguro) for (int i = 0; i < l.Versos.Length; i++) Console.WriteLine("verso " + i + " " + S(l.Tiempos[i]) + " -> " + S(r.Tiempos[i]));
            c.Dispose();
            return 0;
        }
    }
}
