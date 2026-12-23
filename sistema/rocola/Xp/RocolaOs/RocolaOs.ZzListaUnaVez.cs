// `rocola-xp --prueba-lista-una`: la pagina y la fila elegida del disco, horneadas como antes y como ahora: los mismos puntos y las mismas
// cintas, y lo que tarda cada una (RocolaOs.ListaUnaVez.cs).
using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.CompilerServices;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsPruebaListaUna
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-lista-una", Form1.RocolaOsPruebaLista); }
    }

    public partial class Form1
    {
        private partial class SongListView
        {
            internal ulong PlHuella(SKBitmap b)
            {
                if (b == null) return 1; ulong h = 14695981039346656037UL;
                foreach (byte x in b.GetPixelSpan()) h = (h ^ x) * 1099511628211UL;
                return h ^ (ulong)(b.Width * 65536 + b.Height);
            }
            internal string PlTodo(int fila, CintasTexto pag, CintasTexto una, bool previa)
            {
                Sel = fila; var s = new System.Text.StringBuilder();
                SKBitmap a, b, c = null; hornoSig = long.MinValue;
                using (new CapturaCintas(pag)) a = BakeGpuListLayer(false);
                s.Append(PlHuella(a)).Append(' ').Append(PlHuella(hornoPag)).Append(" eq ").Append(eqIdx); if (eqIdx >= 0) s.Append(',').Append(eqX).Append(',').Append(eqW).Append(',').Append(eqH);   // (sin nadie sonando a la vista no valen)
                using (new CapturaCintas(una)) b = BakeGpuListLayer(true);
                s.Append(" | ").Append(PlHuella(b)).Append(' ').Append(PlHuella(hornoPag)).Append(' ').Append(PlHuella(gpuSnapshotRow));
                if (eqIdx >= PageStart && eqIdx < PageStart + RowsPerPage) s.Append(" eq ").Append(eqIdx).Append(',').Append(eqX).Append(',').Append(eqW);
                foreach (CintasTexto z in new[] { pag, una }) if (z != null)
                    foreach (CintaTexto t in z.Items) { s.Append(" [").Append(t.Key).Append(' ').Append(t.Rect).Append(' ').Append(t.Width); foreach (SKBitmap m in t.Tiles) s.Append(' ').Append(PlHuella(m)); s.Append(']'); }
                if (previa) { c = BakeGpuPrevious(); s.Append(" previa ").Append(PlHuella(c)); }
                a.Dispose(); b.Dispose(); if (c != null) c.Dispose();
                return s.ToString();
            }
            internal double[] PlTiempo(int fila, CintasTexto pag, CintasTexto una, int veces)
            {
                var p = new double[veces]; var q = new double[veces]; Sel = fila;
                for (int i = 0; i < veces; i++)
                {
                    hornoSig = long.MinValue;
                    long t0 = Stopwatch.GetTimestamp(); using (new CapturaCintas(pag)) BakeGpuListLayer(false).Dispose();
                    long t1 = Stopwatch.GetTimestamp(); using (new CapturaCintas(una)) BakeGpuListLayer(true).Dispose();
                    long t2 = Stopwatch.GetTimestamp(); p[i] = (t1 - t0) * 1000.0 / Stopwatch.Frequency; q[i] = (t2 - t1) * 1000.0 / Stopwatch.Frequency;
                }
                Array.Sort(p); Array.Sort(q);
                return new[] { p[0], p[veces / 2], q[0], q[veces / 2] };
            }
        }

        private static SongListView PlVista(string[] nombres, int medallas, bool letreros, int suena, int[] cola, int vivo, int w, int h, int fila)
        {
            var v = new SongListView();
            v.BackColor = Shade(DefaultAccent, 0.76); v.Font = Rocola.Nativo.Letra.EnPuntos("DejaVu Sans", fila > 40 ? CuerpoGrande(FilaGrande(h)) : 13f, true); v.RowH = fila; v.Bounds = new Rectangle(0, 0, w, h); v.Vivo = vivo;
            v.GetCount = () => nombres.Length; v.GetText = i => nombres[i]; v.GetRight = i => (2 + i % 4) + ":" + (10 + i * 7 % 50);
            v.GetGenero = i => i % 3 == 0 ? "Boleros" : "Rancheras"; v.GetSonando = i => i == suena; v.GetEspera = p => p * 4;
            v.GetQueuePos = i => { int k = Array.IndexOf(cola, i); return k + 1; };
            v.dpLetreros = letreros; v.dpMedallas = medallas;
            return v;
        }
        private static void PlMundo(Form1 f, int mundo, string[] nombres)
        {
            string[] quien = { "Los Ángeles Negros", "José José", "La Sonora Santanera de Carlos Colorado con todos sus invitados de siempre", "Rocío" };
            f.songItems.Clear(); f.currentAlbum = null; RocolaOsSemanaMarcaPrueba(null); if (mundo == 0) return;
            var veces = new System.Collections.Generic.Dictionary<string, int>(); var top = new Album { Name = "TOP 100", Artist = "", Folder = "::TOP::", IsTop = true };
            top.TrackAlbums = new System.Collections.Generic.List<Album>();
            for (int i = 0; i < nombres.Length; i++)
            {
                var t = new Track { Path = "/m/" + i + ".ogg", Title = nombres[i], Artist = quien[i % 4], Album = "x", Genre = "" }; f.songItems.Add(t); top.Tracks.Add(t);
                var de = new Album { Name = "d" + i, Artist = quien[i % 4], Folder = "/m/d" + i }; de.Tracks.Add(t); top.TrackAlbums.Add(de);
                veces[t.Path] = i % 5 == 0 ? 12 : i % 5;
            }
            if (mundo == 1) f.currentAlbum = top; else RocolaOsSemanaMarcaPrueba(veces);
        }
        internal static int RocolaOsPruebaLista(string[] args)
        {
            int mal = 0, bien = 0;
            Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1)); f.songItems = new System.Collections.Generic.List<object>(); typeof(Form1).GetField("rocolaOsD59bPedidos", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(f, new System.Collections.Generic.HashSet<Album>());
            typeof(RocolaOs).GetField("rocola", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).SetValue(null, f);
            var cortos = new string[23]; for (int i = 0; i < cortos.Length; i++) cortos[i] = "Canción número " + (i * 37 % 100) + " de la noche";
            var largos = (string[])cortos.Clone(); largos[1] = "Un título larguísimo que no cabe en su renglón ni achicando la letra porque sigue, sigue y sigue hasta el final de la lista (en vivo desde el salón grande)"; largos[4] = largos[1] + " otra vez";
            bool soloTiempos = args != null && Array.IndexOf(args, "tiempos") >= 0;   // `--prueba-lista-una tiempos`: solo lo que tarda
            int parte = 0, partes = 1, vez = 0; if (args != null) foreach (string x in args) { string[] q = x.Split('/'); if (q.Length == 2) { parte = int.Parse(q[0]); partes = int.Parse(q[1]); } }   // «0/4»: uno de cada cuatro casos (son 576: unos 4 minutos)
            foreach (string[] n in soloTiempos ? new string[0][] : new[] { cortos, largos })
            foreach (int fila in new[] { 30, 70 })
            foreach (int vivo in new[] { 0, 7 })
            foreach (bool letreros in new[] { false, true })
            foreach (int suena in new[] { -1, 2, 14 })
            foreach (int arranque in new[] { 0, 10 })
            foreach (bool transparente in new[] { true, false })   // «Lista transparente» (la de fabrica: los tintes y las medallas van debajo de la pagina)
            foreach (int mundo in new[] { 0, 1, 2 })   // 1: un «TOP 100» con quien canta en cada renglon; 2: con la marca de la semana
            {
                if (vez++ % partes != parte) continue;
                PlMundo(f, mundo, n); f.cancionesTransparentes = transparente;
                int w = 1180, h = 700, med = letreros ? 3 : 0; int[] cola = { 3, 5, 12 };
                var r = new string[2];
                for (int k = 0; k < 2; k++)
                {
                    RocolaOsListaUna.Va = k == 1;
                    SongListView v = PlVista(n, med, letreros, suena, cola, vivo, w, h, fila); var pag = new CintasTexto(); var una = new CintasTexto();
                    v.PageStart = arranque; int caben = Math.Min(v.RowsPerPage, n.Length - arranque);
                    foreach (int s in new[] { 0, 1, 4, caben - 1 }) r[k] += v.PlTodo(arranque + s, pag, una, false) + "\n";
                    r[k] += v.PlTodo(arranque + 2, null, null, false) + "\n";   // (sin textos que se desplazan)
                    v.StartSlide(1); v.PageStart = arranque == 0 ? 10 : 0; r[k] += v.PlTodo(v.PageStart, pag, una, true) + "\n";
                    foreach (CintasTexto z in new[] { pag, una }) z.Dispose(); ((IDisposable)v).Dispose();
                }
                if (r[0] == r[1]) bien++;
                else { mal++; string[] x = r[0].Split('\n'), y = r[1].Split('\n'); for (int i = 0; i < x.Length; i++) if (x[i] != y[i]) { Console.WriteLine("MAL largos=" + (n == largos) + " fila=" + fila + " vivo=" + vivo + " letreros=" + letreros + " suena=" + suena + " arranque=" + arranque + " mundo=" + mundo + " transparente=" + transparente + " paso=" + i); Console.WriteLine("  antes " + x[i].Substring(0, Math.Min(160, x[i].Length))); Console.WriteLine("  ahora " + y[i].Substring(0, Math.Min(160, y[i].Length))); break; } }
            }
            Console.WriteLine("identidad: " + bien + " casos iguales, " + mal + " distintos");
            if (partes > 1) { RocolaOsListaUna.Va = true; return mal == 0 ? 0 : 1; }
            f.cancionesTransparentes = true;
            foreach (string[] n in new[] { cortos, largos })
            {
                // alternadas (una como antes, una como ahora), 24 vueltas de 5: la carga de la maquina cae igual en las dos
                var r = new double[2, 4][]; for (int k = 0; k < 2; k++) for (int c = 0; c < 4; c++) r[k, c] = new double[24];
                var v = new SongListView[2]; var pag = new CintasTexto[2]; var una = new CintasTexto[2];
                for (int k = 0; k < 2; k++) { v[k] = PlVista(n, 3, true, 2, new[] { 3, 5, 12 }, 7, 1180, 700, 70); pag[k] = new CintasTexto(); una[k] = new CintasTexto(); }
                for (int i = -3; i < 24; i++)
                    for (int k = 0; k < 2; k++)
                    {
                        RocolaOsListaUna.Va = k == 1; double[] t = v[k].PlTiempo(1, pag[k], una[k], 5);
                        if (i >= 0) for (int c = 0; c < 4; c++) r[k, c][i] = t[c];
                    }
                for (int k = 0; k < 2; k++)
                {
                    for (int c = 0; c < 4; c++) Array.Sort(r[k, c]);
                    Console.WriteLine((n == cortos ? "cortos " : "largos ") + (k == 1 ? "una vez    " : "dos veces  ") + string.Format("  pagina min {0:0.00} mediana {1:0.00} ms   fila min {2:0.00} mediana {3:0.00} ms", r[k, 0][0], r[k, 1][12], r[k, 2][0], r[k, 3][12]));
                }
            }
            RocolaOsListaUna.Va = true;
            return mal == 0 ? 0 : 1;
        }
    }
}
