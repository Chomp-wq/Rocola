// «Fechas60 mide»: lo que gasta una fecha en cada pantalla (puntos que se pintan de verdad con la malla recortada, vertices, microsegundos de procesador y memoria
// pedida), y «Fechas60 vertices»: los vertices de unos cuadros en archivos, para pintarlos y verlos junto a la maqueta (foto.js).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using D = Rocola.RocolaOsF6;

namespace Rocola
{
    internal static partial class Programa
    {
        // los puntos que un triangulo pinta de verdad: su area ya recortada a la pantalla
        private static readonly double[] px = new double[16], py = new double[16], qx = new double[16], qy = new double[16];
        private static double Area(in RocolaOsF6Vtx A, in RocolaOsF6Vtx B, in RocolaOsF6Vtx C)
        {
            if (Math.Min(A.X, Math.Min(B.X, C.X)) >= 0 && Math.Max(A.X, Math.Max(B.X, C.X)) <= 1280 && Math.Min(A.Y, Math.Min(B.Y, C.Y)) >= 0 && Math.Max(A.Y, Math.Max(B.Y, C.Y)) <= 1024) return Math.Abs((double)(B.X - A.X) * (C.Y - A.Y) - (double)(B.Y - A.Y) * (C.X - A.X)) / 2;
            int n = 3; px[0] = A.X; py[0] = A.Y; px[1] = B.X; py[1] = B.Y; px[2] = C.X; py[2] = C.Y;
            for (int l = 0; l < 4 && n > 0; l++)
            {
                int m = 0;
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n; double di = l == 0 ? px[i] : l == 1 ? 1280 - px[i] : l == 2 ? py[i] : 1024 - py[i], dj = l == 0 ? px[j] : l == 1 ? 1280 - px[j] : l == 2 ? py[j] : 1024 - py[j];
                    if (di >= 0) { qx[m] = px[i]; qy[m++] = py[i]; }
                    if (di >= 0 != dj >= 0) { double f = di / (di - dj); qx[m] = px[i] + (px[j] - px[i]) * f; qy[m++] = py[i] + (py[j] - py[i]) * f; }
                }
                n = m; Array.Copy(qx, px, n); Array.Copy(qy, py, n);
            }
            double s = 0; for (int i = 0; i < n; i++) { int j = (i + 1) % n; s += px[i] * py[j] - px[j] * py[i]; }
            return Math.Abs(s) / 2;
        }
        private sealed class Gasto { internal List<double> px = new List<double>(), us = new List<double>(); internal double vt, dib; internal int n, vmax; internal long mem; }
        private static double Pc(List<double> l, double p) { l.Sort(); return l.Count == 0 ? 0 : l[Math.Min(l.Count - 1, (int)(l.Count * p))]; }
        // lo que se corre varias veces: los cuadros de la escena, ya leidos (para que el tiempo sea solo el del motor)
        private struct Paso { internal int c, na, i; }
        private static int Mide(string k, RocolaOsF6Fecha f, RocolaOsF6Hoja h)
        {
            Gasto[] G = new Gasto[7]; for (int i = 0; i < 7; i++) G[i] = new Gasto();
            List<Paso> P = new List<Paso>(); List<double> N = new List<double>(); int c;
            while ((c = Sigue()) != 9) { if (c == 5 || c == 6) continue; P.Add(new Paso { c = c, na = na, i = N.Count }); for (int i = 0; i < na; i++) N.Add(a[i]); }
            Paso[] ps = P.ToArray(); double[] ns = N.ToArray(); double[] us = new double[ps.Length]; Array.Fill(us, 1e9); long[] mem = new long[ps.Length];
            for (int vuelta = 0; vuelta < 6; vuelta++)
            {
                int ini = 0; double tot = 0; long m0 = 0; bool abierto = false;
                for (int i = 0; i <= ps.Length; i++)
                {
                    c = i < ps.Length ? ps[i].c : 1;
                    if (abierto && c != 4)
                    {   // se acabo el cuadro
                        abierto = false; us[ini] = Math.Min(us[ini], tot); if (vuelta == 5) mem[ini] = GC.GetAllocatedBytesForCurrentThread() - m0;
                        if (vuelta == 0)
                        {
                            double pts = 0; for (int j = 0; j < D.nI; j += 3) pts += Area(D.V[D.I[j]], D.V[D.I[j + 1]], D.V[D.I[j + 2]]);
                            Gasto g = G[D.modo == D.atraccion && D.lis >= 1 ? 6 : D.modo]; g.px.Add(pts); g.vt += D.nV; g.vmax = Math.Max(g.vmax, D.nV); g.n++; g.dib += D.nI / 3.0;
                        }
                    }
                    if (i == ps.Length) break;
                    na = ps[i].na; Array.Copy(ns, ps[i].i, a, 0, na);
                    if (c == 1) { D.PonFecha(f, h); D.Olvida(); }
                    else if (c == 3) D.Pasa((int)a[0]);
                    else if (c == 2) { RocolaOsF6Estado o = Estado(); ini = i; m0 = GC.GetAllocatedBytesForCurrentThread(); long t0 = Stopwatch.GetTimestamp(); D.Cuadro(a[0], o, bandas); tot = Stopwatch.GetElapsedTime(t0).TotalMicroseconds; abierto = true; }
                    else if (c == 4) { long t0 = Stopwatch.GetTimestamp(); Pinta(); tot += Stopwatch.GetElapsedTime(t0).TotalMicroseconds; }
                }
            }
            for (int i = 0; i < ps.Length; i++) if (ps[i].c == 2) { int m = (int)ns[ps[i].i + 1]; G[m].us.Add(us[i]); G[m].mem += mem[i]; }
            long memoria = 0; Console.WriteLine(k + ": hoja " + h.Ancho + "x" + h.Alto + " (" + F(h.Ancho * h.Alto * 4 / 1048576.0) + " MB en la tarjeta)");
            Console.WriteLine("  pantalla      cuadros   miles de puntos (mitad / 95 de 100 / maximo)   vertices (medio / maximo)   triangulos   microsegundos (mitad / 95 / 99)   bytes pedidos");
            string[] nom = { "atraccion", "extendido", "normal", "disco", "buscador", "ayuda", "con la lista" };
            for (int i = 0; i < 7; i++)
            {
                Gasto g = G[i]; if (g.n == 0) continue; memoria += g.mem;
                Console.WriteLine("  " + nom[i].PadRight(13) + g.n.ToString().PadLeft(6) + (F(Math.Round(Pc(g.px, .5) / 1000)) + " / " + F(Math.Round(Pc(g.px, .95) / 1000)) + " / " + F(Math.Round(Pc(g.px, 1) / 1000))).PadLeft(32) + (F(Math.Round(g.vt / g.n)) + " / " + g.vmax).PadLeft(32) + F(Math.Round(g.dib / g.n)).PadLeft(13) + (i == 6 ? "(en atraccion)" : F(Math.Round(Pc(g.us, .5))) + " / " + F(Math.Round(Pc(g.us, .95))) + " / " + F(Math.Round(Pc(g.us, .99)))).PadLeft(28) + g.mem.ToString().PadLeft(16));
            }
            Console.WriteLine(memoria == 0 ? "  CERO bytes pedidos en todos los cuadros" : "  PIDE MEMORIA: " + memoria + " bytes en total"); if (D.Perdidos > 0) Console.WriteLine("  NO CUPIERON " + D.Perdidos + " dibujos");
            return memoria == 0 && D.Perdidos == 0 ? 0 : 1;
        }

        // ---------- vertices: los de unos cuadros, a archivos (nV, nI, V, I) para pintarlos y verlos junto a la maqueta
        private static int Vertices(string k, RocolaOsF6Fecha f, RocolaOsF6Hoja h, string[] g)
        {
            HashSet<(int, int)> q = new HashSet<(int, int)>(); for (int i = 3; i + 1 < g.Length; i += 2) q.Add((int.Parse(g[i]), int.Parse(g[i + 1]))); int esc = 0, cu = -1, c; bool ab = false;
            do
            {
                c = Sigue();
                if (ab && c != 4 && c != 5 && c != 6)
                {
                    ab = false; if (q.Contains((esc, cu)))
                        using (BinaryWriter w = new BinaryWriter(File.Create(Path.Combine(g[2], k + "-" + esc + "-" + cu + ".vtx")))) { w.Write(D.nV); w.Write(D.nI); for (int i = 0; i < D.nV; i++) { w.Write(D.V[i].X); w.Write(D.V[i].Y); w.Write(D.V[i].U); w.Write(D.V[i].V); w.Write(D.V[i].C); } for (int i = 0; i < D.nI; i++) w.Write(D.I[i]); }
                }
                if (c == 1) { esc = (int)a[0]; cu = -1; D.PonFecha(f, h); D.Olvida(); } else if (c == 3) D.Pasa((int)a[0]); else if (c == 2) { cu++; RocolaOsF6Estado o = Estado(); D.Cuadro(a[0], o, bandas); ab = true; } else if (c == 4) Pinta();
            } while (c != 9);
            return 0;
        }
    }
}
