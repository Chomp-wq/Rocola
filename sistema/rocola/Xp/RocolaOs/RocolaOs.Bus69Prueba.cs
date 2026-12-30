// (la 67, tercera vuelta) `rocola-xp --prueba-bus69` (ROCOLA_OS=1 y ROCOLA_DATOS/RUN vacias): LO BUSCADO UNA VEZ PARA LA LISTA Y PARA «INTERPRETA» (RocolaOsBuscador2.BuscaLoTuyo). Con
// bibliotecas y un catalogo inventados: las mismas listas, filas, cuentas y sugerencias que buscando cada quien lo suyo; nadie cambia lo compartido; la fama que vuelve al mismo
// arreglo; las palabras de tipo con otro hilo interpretando; y que no quede vivo el indice de la biblioteca de antes.
#if ROCOLA_GPU
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
namespace Rocola
{
    public partial class Form1
    {
        private static string P69Huella(Form1 f, string q, bool vieja, bool antes, int filtro, out string interpreta, out string cuentas)
        {
            RocolaOsBuscador2.PruebaSinHecha = vieja;
            if (antes && !vieja) { f.RocolaOsB2Fama(f.rocolaOsB2Ix, false); RocolaOsBuscador2.Interpreta(q); }   // (el hilo, por delante)
            StringBuilder s = new StringBuilder();
            f.rocolaOsO65Plan = null; f.rocolaOsF65 = 0; f.rocolaOsO65Buscadas.Clear(); f.rocolaOsO65Antes = "";
            for (int v = 0; v < (filtro == 0 ? 1 : 2); v++)
            {
                if (v == 1) f.rocolaOsF65 = filtro;
                List<SearchItem> res = new List<SearchItem>();
                bool ok = f.RocolaOsBuscador2Calcula(q, res);
                s.Append(ok).Append('|'); if (!ok) continue;
                foreach (SearchItem it in res) { s.Append(it.Kind).Append(it.Display); B2Fila x; if (f.rocolaOsB2Filas.TryGetValue(it, out x)) s.Append(BitConverter.DoubleToInt64Bits(x.Rel)).Append(BitConverter.DoubleToInt64Bits(x.Pts)).Append(x.Faltan).Append(x.Fija).Append(x.Puesto); s.Append(';'); }
                List<SearchItem> l = f.RocolaOsBuscador2Aciertos(); long h = l.Count; foreach (SearchItem it in l) h = h * 31 + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(it);
                s.Append(h).Append('|');
            }
            cuentas = string.Join(",", f.rocolaOsF65Loc); s.Append(cuentas);
            B2Interpretacion r = RocolaOsBuscador2.Interpreta(q);
            StringBuilder i = new StringBuilder(); i.Append(r.Limpio).Append('|').Append(r.Buscado).Append('|').Append(r.Apodo).Append('|').Append(r.Artista).Append('|').Append(r.Corregido).Append('|').Append(r.ParaSpotify);
            foreach (B2Sugerencia x in r.Sugerencias) i.Append(';').Append(x.Tipo).Append(x.Texto).Append('/').Append(x.De);
            interpreta = i.ToString(); RocolaOsBuscador2.PruebaSinHecha = false;
            return s.ToString();
        }
        private static List<string> P69Consultas(List<Album> l, int n)
        {
            List<string> q = P68Consultas(l, 11, n); Random r = new Random(3);
            foreach (char c in "abcdefghijklmnñopqrstuvwxyz0123456789") q.Add(c.ToString());
            foreach (string s in new[] { "á", "corazón", "CORAZÓN", "  luna", "luna ", "luna  mar", "disco de luna", "canciones de los bukis", "album rosa", "artista mijares", "cancion luna mar", "los bukis con mijares", "bukis y selena", "juan gabriel canta rocio durcal", "amr", "corason", "mihares", "loz bukiz", "el buki", "potrillo", "chente", "xyzw", "qqqq", "!!!", "'", "chomps21", "chomps2", "losbukis", "rociodurcal", "de", "la", "y", "cd", "disco", "temas", "rolas de amor", "zz luna", "luna zz mar", "amor de la noche xx", "banda el recodo", "tigres del norte luna" }) q.Add(s);
            for (int i = 0; i < n / 6; i++) { string a = P68Art[r.Next(P68Art.Length)], b = P68Art[r.Next(P68Art.Length)]; q.Add(a + (r.Next(2) == 0 ? " con " : " ") + b.Substring(0, 3 + r.Next(b.Length - 3))); q.Add(new[] { "disco ", "cancion ", "canciones de ", "artista ", "album " }[r.Next(5)] + (r.Next(2) == 0 ? a : P68Nom[r.Next(P68Nom.Length)])); }
            return q;
        }
        private static void P69Olvida() { RocolaOsBuscador2.PonAprendido(RocolaOsBuscador2.Aprendido); }   // (sube la generacion: nada recordado)

        private static void P69Igual(Form1 f, List<string> q, string que, bool famaCambia)
        {
            int mal = 0, malI = 0, n = 0; Random r = new Random(9);
            foreach (string s in q)
            {
                int filtro = n % 5 == 4 ? 1 + n % 3 : 0; n++;
                if (famaCambia && n % 4 == 0) { f.songCounts[f.albums[r.Next(f.albums.Count)].Tracks[0].Path] = r.Next(60); f.rocolaOsB2FamaCuentas = -1; f.rocolaOsB2FamaMs = 0; }
                string ia, ib, ca, cb; P69Olvida();
                string b = P69Huella(f, s, false, true, filtro, out ib, out cb);
                P69Olvida(); string a = P69Huella(f, s, true, false, filtro, out ia, out ca);
                if (a != b) { if (mal++ < 2) Console.WriteLine("   lista distinta «" + s + "» f" + filtro + "\n    " + ca + " / " + cb); }
                if (ia != ib) { if (malI++ < 3) Console.WriteLine("   interpreta distinta «" + s + "»\n    " + ia + "\n    " + ib); }
            }
            P68Si(que + ": " + n + " consultas, listas distintas " + mal + ", sugerencias distintas " + malI, mal == 0 && malI == 0);
        }

        internal static int RocolaOsBus69Probar(string[] a)
        {
            p68Bien = p68Mal = 0; RocolaOsBusca65.PruebaMejor = true; RocolaOsBusca65.PruebaFiltros = true;
            Form1 f = P68Forma(); List<Album> l = P68Discos(1, 1500); P68Arma(f, l); List<string> q = P69Consultas(l, 900);
            P69Igual(f, q, "sin catalogo", false);
            P69Igual(f, q, "sin catalogo, la fama cambiando", true);
            { Form1 g = P68Forma(); P68Arma(g, P68Discos(77, 4000)); B2Indice cat = g.rocolaOsB2Ix; f.rocolaOsB2Listo = false; P68Arma(f, l); RocolaOsBuscador2.PonCatalogo(cat); }
            P69Igual(f, q, "con catalogo", false); P69Igual(f, q, "con catalogo y fama cambiando", true);
            f.rocolaOsB2Listo = false; l = P68Discos(5, 1700); P68Arma(f, l); q = P69Consultas(l, 500); P69Igual(f, q, "biblioteca rehecha", true);
            // 1) nadie modifica lo compartido
            {
                int cambiadas = 0, vistas = 0; int[] filtros = { 0, 1, 2, 3 };
                foreach (string s in q)
                {
                    P69Olvida(); RocolaOsBuscador2.Interpreta(s); RocolaOsBuscador2.B2Hecha h0 = RocolaOsBuscador2.PruebaHecha; if (h0 == null) continue; B2Analisis an = h0.An; string antes = P68Analisis(an);
                    f.rocolaOsO65Plan = null; foreach (int fi in filtros) { f.rocolaOsF65 = fi; List<SearchItem> res = new List<SearchItem>(); f.RocolaOsBuscador2Calcula(s, res); f.RocolaOsBuscador2Aciertos(); }
                    RocolaOsBuscador2.Interpreta(s); vistas++; if (P68Analisis(an) != antes) { if (cambiadas++ == 0) Console.WriteLine("   cambiada «" + s + "»"); }
                }
                P68Si("lo compartido no lo cambia nadie: " + vistas + " vistas, " + cambiadas + " cambiadas", cambiadas == 0 && vistas > 300);
            }
            // 3) la fama vuelve al mismo arreglo (dos cambios sin que nadie escriba en la rocola: el celular)
            {
                Track t = l[40].Tracks[2]; string s = null; foreach (string x in new[] { "amor", "luna", "noche" }) { s = x; break; }
                List<SearchItem> r0 = new List<SearchItem>(), r1 = new List<SearchItem>(), r2 = new List<SearchItem>();
                f.rocolaOsO65Plan = null; f.rocolaOsF65 = 0; f.RocolaOsB2Fama(f.rocolaOsB2Ix, true); P69Olvida(); f.RocolaOsBuscador2Calcula(s, r0); float[] fa = f.rocolaOsB2Ix.Fama;
                for (int v = 0; v < 2; v++)
                {
                    for (int i = 0; i < 30; i++) { Track x = l[(i * 37 + v) % l.Count].Tracks[1]; f.songCounts[x.Path] = 50 + v * 3 + i; f.artistCounts[x.Artist] = 40 + i + v; }
                    f.rocolaOsB2FamaRetiroMs = 0; f.RocolaOsB2Fama(f.rocolaOsB2Ix, true);
                }
                bool mismo = ReferenceEquals(fa, f.rocolaOsB2Ix.Fama);
                f.rocolaOsO65Plan = null; f.RocolaOsBuscador2Calcula(s, r1);
                RocolaOsBuscador2.PruebaSinHecha = true; f.rocolaOsO65Plan = null; f.RocolaOsBuscador2Calcula(s, r2); RocolaOsBuscador2.PruebaSinHecha = false;
                bool igual = r1.Count == r2.Count; int primera = -1; for (int i = 0; igual && i < r1.Count; i++) if (!ReferenceEquals(r1[i], r2[i])) { igual = false; primera = i; }
                P68Si("la fama cambio dos veces (celular) y vuelve el mismo arreglo (" + mismo + "): la lista es la de ahora" + (igual ? "" : "; distinta desde la " + primera + ": " + r1[Math.Max(0, primera)].Display + " / " + r2[Math.Max(0, primera)].Display), igual);
            }
            // 4) el arreglo «Todos» del indice: la pantalla con palabras de tipo mientras otro hilo interpreta otra cosa
            foreach (bool vieja in new[] { true, false })
            {
                bool fin = false; int malas = 0, n = 0, caidas = 0; Dictionary<string, string> bien = new Dictionary<string, string>(); string[] tipos = { "disco de luna", "cancion de amor", "canciones de los bukis", "album noche", "artista mijares", "luna zzqq", "temas de amor" };
                RocolaOsBuscador2.PruebaSinHecha = vieja; Func<string, string> una = s => { f.rocolaOsO65Buscadas.Clear(); f.rocolaOsO65Antes = ""; f.rocolaOsO65Plan = null; f.rocolaOsF65 = 0; List<SearchItem> res = new List<SearchItem>(); if (!f.RocolaOsBuscador2Calcula(s, res)) return "FALLO"; List<SearchItem> li = f.RocolaOsBuscador2Aciertos(); long h = li.Count; foreach (SearchItem it in li) h = h * 31 + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(it); StringBuilder b = new StringBuilder(); foreach (SearchItem it in res) b.Append(it.Display).Append(';'); return h + "|" + b + string.Join(",", f.rocolaOsF65Loc); };
                f.RocolaOsB2Fama(f.rocolaOsB2Ix, true); foreach (string s in tipos) bien[s] = una(s);
                Thread h1 = new Thread(() => { Random r = new Random(4); while (!Volatile.Read(ref fin)) { P69Olvida(); RocolaOsBuscador2.Interpreta(q[r.Next(q.Count)]); } }); h1.Start();
                long hasta = Environment.TickCount64 + 6000; while (Environment.TickCount64 < hasta) { string s = tipos[n++ % tipos.Length]; string x = una(s); if (x == "FALLO") caidas++; else if (x != bien[s]) { if (malas++ == 0) Console.WriteLine("   «" + s + "» " + bien[s].Substring(0, 24) + " / " + x.Substring(0, 24)); } }
                Volatile.Write(ref fin, true); h1.Join(); RocolaOsBuscador2.PruebaSinHecha = false;
                P68Si((vieja ? "sin compartir: " : "compartiendo: ") + "palabras de tipo con otro hilo interpretando: " + n + " busquedas, " + malas + " con los aciertos de otra, " + caidas + " caidas", malas + caidas == 0);
            }
            // 5) lo que se pide de memoria por tecla
            foreach (bool vieja in new[] { true, false })
            {
                string[] ls = { "a", "l", "s", "am", "lu", "no", "amor", "luna mar" }; long b0 = 0; List<SearchItem> res = new List<SearchItem>(100); RocolaOsBuscador2.PruebaSinHecha = vieja;
                foreach (string s in ls) { P69Olvida(); f.rocolaOsO65Plan = null; f.RocolaOsBuscador2Calcula(s, res); }
                b0 = GC.GetAllocatedBytesForCurrentThread(); foreach (string s in ls) { P69Olvida(); f.rocolaOsO65Plan = null; res.Clear(); f.RocolaOsBuscador2Calcula(s, res); }
                Console.WriteLine("      " + (vieja ? "sin compartir" : "compartiendo") + ": " + (GC.GetAllocatedBytesForCurrentThread() - b0) / ls.Length / 1024 + " KB por tecla con " + f.rocolaOsB2Ix.N + " cosas"); RocolaOsBuscador2.PruebaSinHecha = false;
            }
            // 6) el espacio del final no busca otra vez, y rehacer la biblioteca mientras otro hilo busca no deja vivo el indice viejo
            {
                P69Olvida(); RocolaOsBuscador2.Interpreta("luna"); object h0 = RocolaOsBuscador2.PruebaHecha; f.rocolaOsO65Plan = null; f.RocolaOsB2Fama(f.rocolaOsB2Ix, false); RocolaOsBuscador2.Interpreta("luna"); h0 = RocolaOsBuscador2.PruebaHecha;
                f.RocolaOsBuscador2Calcula("luna ", new List<SearchItem>()); P68Si("«luna » toma lo buscado para «luna»", h0 != null && ReferenceEquals(h0, RocolaOsBuscador2.PruebaHecha));
                bool fin = false; int viejas = 0, vueltas = 0; Thread h1 = new Thread(() => { Random r = new Random(8); while (!Volatile.Read(ref fin)) { P69Olvida(); RocolaOsBuscador2.Interpreta(P68Nom[r.Next(P68Nom.Length)]); } }); h1.Start();
                B2Indice i1 = f.rocolaOsB2Ix; Form1 g = P68Forma(); f.rocolaOsB2Listo = false; P68Arma(g, P68Discos(21, 1200)); B2Indice i2 = g.rocolaOsB2Ix;
                for (long hasta = Environment.TickCount64 + 3000; Environment.TickCount64 < hasta; vueltas++) { B2Indice x = vueltas % 2 == 0 ? i1 : i2; RocolaOsBuscador2.PonLocal(x); Thread.Sleep(4); RocolaOsBuscador2.PonLocal(null); Thread.Sleep(3); if (RocolaOsBuscador2.PruebaHecha != null) viejas++; }
                Volatile.Write(ref fin, true); h1.Join();
                P68Si("rehacer la biblioteca " + vueltas + " veces mientras se busca: el indice viejo quedo guardado " + viejas + " veces", viejas == 0);
            }
            Console.WriteLine(p68Bien + " bien, " + p68Mal + " mal"); return p68Mal == 0 ? 0 : 1;
        }
    }
}
#endif
