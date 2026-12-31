// LA 55, X9 (15-12-2026): LA REVISION DE LA BIBLIOTECA. Una vez al dia, con la rocola libre (RocolaOsLibre), se toma una foto de la biblioteca ya
// armada en el hilo de la pantalla (rutas, titulos, artistas, discos, portada si o no, duracion ya apuntada, danadas) y se revisa DE FONDO, en un
// hilo a nice 19 (RocolaOs.Hilo), SIN LEER NINGUN ARCHIVO de musica:
//   (a) ARTISTAS QUE PARECEN EL MISMO: los discos cuyo artista tiene la misma clave (RocolaOsDueno.ClaveArtista: sin acentos, mayusculas, espacios,
//       «&»/«y», «The») y se escribe distinto. Solo la misma clave exacta (nada de «se parece un poco»: dos artistas distintos no se juntan por
//       error), y nada se junta solo: «Juntar» (un alias dentro de la rocola, con el nombre que elija el dueno) o «Son distintos» (no se vuelve a
//       proponer). Juntar no toca ningun archivo; se deshace en «Artistas juntados».
//   (b) CANCIONES REPETIDAS: mismo titulo y artista (sin acentos ni signos) y la duracion a 2 s (la que ya apunto la rocola; sin duracion no se
//       propone). Boton para mandar una copia a la papelera de la musica (RocolaOs.Dueno55Papelera.cs).
//   (c) DISCOS SIN PORTADA.
//   (d) ARCHIVOS DANADOS: los que la rocola ya marco danados al abrirlos (esta sesion) o incompatibles (rocola_incompatibles.txt). Boton para la papelera.
//       (ARR55 E4) Y los que la medida de fondo no pudo abrir por el archivo (RocolaOs.DanadasMedida.cs): un MP3 roto que nadie pidio ya sale.
// El resultado queda en rocola_revision.txt (solo rutas, nombres y numeros) y lo lee el telefono.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsRevisa
    {
        internal const string Archivo = "rocola_revision.txt", Cabecera = "ROCOLA-REVISION v1";
        internal const double DuracionTolSeg = 2.0;
        internal const int TopeArtistas = 100, TopeRepetidas = 200, TopeSinPortada = 300, TopeDanados = 300;

        internal sealed class Pista { internal string Ruta, Titulo, Artista, Carpeta, Disco; internal float Seg; internal string Danada; }
        internal sealed class DiscoFoto { internal string Carpeta, Artista, Nombre; internal bool Portada; internal int Canciones; }
        internal sealed class Parecido { internal string Clave; internal List<string> Nombres = new List<string>(); internal List<int> Discos = new List<int>(); }
        internal sealed class Copia { internal string Ruta, Disco; internal float Seg; }
        internal sealed class Repetida { internal string Titulo, Artista; internal List<Copia> Copias = new List<Copia>(); }
        internal sealed class SinPortada { internal string Carpeta, Artista, Nombre; }
        // (al juntar con FAB) la portada dibujada de F5 (encendida de fabrica: rocola_portadas_dibujadas/) NO cuenta como portada: el disco sigue «sin portada»
        internal static bool PortadaPropia(string cover)
        {
            if (string.IsNullOrEmpty(cover)) return false;
            string dib = RocolaOsFv2Portadas.Carpeta;
            if (!string.IsNullOrEmpty(dib) && cover.StartsWith(dib.TrimEnd('/') + "/", StringComparison.Ordinal)) return false;
            return cover.IndexOf("/rocola_portadas_dibujadas/", StringComparison.Ordinal) < 0;
        }
        internal sealed class Danado { internal string Ruta, Titulo, Artista, Motivo; }
        internal sealed class Resultado
        {
            internal DateTime Cuando; internal int Discos, Canciones, NParecidos, NRepetidas, NSinPortada, NDanados;
            internal List<Parecido> Parecidos = new List<Parecido>(); internal List<Repetida> Repetidas = new List<Repetida>();
            internal List<SinPortada> SinPortadas = new List<SinPortada>(); internal List<Danado> Danados = new List<Danado>();
        }

        private static int corriendo;
        internal static bool Corriendo { get { return Volatile.Read(ref corriendo) != 0; } }
        private static volatile Resultado ultimo;
        private static bool leido;
        private static readonly object cj = new object();

        // ================================================================== revisar (cualquier hilo; sin leer archivos)
        internal static Resultado Analiza(List<Pista> pistas, List<DiscoFoto> discos, DateTime ahora)
        {
            Resultado r = new Resultado { Cuando = ahora, Discos = discos.Count, Canciones = pistas.Count };
            // (a) los artistas de los discos con la misma clave y distinta escritura
            Dictionary<string, Parecido> porClave = new Dictionary<string, Parecido>(StringComparer.Ordinal);
            foreach (DiscoFoto d in discos)
            {
                string a = (d.Artista ?? "").Trim(); if (a.Length == 0) continue;
                string k = RocolaOsDueno.ClaveArtista(a); if (k.Length < 2) continue;
                Parecido p; if (!porClave.TryGetValue(k, out p)) { p = new Parecido { Clave = k }; porClave[k] = p; }
                int i = p.Nombres.IndexOf(a);
                if (i < 0) { p.Nombres.Add(a); p.Discos.Add(1); } else p.Discos[i]++;
            }
            foreach (Parecido p in porClave.Values)
            {
                if (p.Nombres.Count < 2 || RocolaOsAliasEsconder.EsDistinto(p.Clave)) continue;
                r.NParecidos++;
                if (r.Parecidos.Count < TopeArtistas) r.Parecidos.Add(p);
            }
            r.Parecidos.Sort((x, y) => string.Compare(x.Nombres[0], y.Nombres[0], StringComparison.OrdinalIgnoreCase));
            // (b) las repetidas: misma clave de titulo y artista; dentro, las que duran lo mismo a 2 s
            Dictionary<string, List<Pista>> grupos = new Dictionary<string, List<Pista>>(StringComparer.Ordinal);
            foreach (Pista t in pistas)
            {
                if (t.Seg <= 0.5f) continue;
                string kt = RocolaOsDueno.ClaveTitulo(t.Titulo), ka = RocolaOsDueno.ClaveArtista(t.Artista);
                if (kt.Length == 0 || ka.Length == 0) continue;
                string k = ka + "|" + kt;
                List<Pista> g; if (!grupos.TryGetValue(k, out g)) { g = new List<Pista>(2); grupos[k] = g; }
                g.Add(t);
            }
            foreach (List<Pista> g in grupos.Values)
            {
                if (g.Count < 2) continue;
                g.Sort((x, y) => x.Seg.CompareTo(y.Seg));
                List<Pista> tanda = new List<Pista> { g[0] };
                for (int i = 1; i <= g.Count; i++)
                {
                    if (i < g.Count && g[i].Seg - tanda[0].Seg <= DuracionTolSeg) { tanda.Add(g[i]); continue; }
                    if (tanda.Count >= 2)
                    {
                        r.NRepetidas++;
                        if (r.Repetidas.Count < TopeRepetidas)
                        {
                            Repetida rp = new Repetida { Titulo = tanda[0].Titulo, Artista = tanda[0].Artista };
                            foreach (Pista t in tanda) rp.Copias.Add(new Copia { Ruta = t.Ruta, Disco = t.Disco, Seg = t.Seg });
                            r.Repetidas.Add(rp);
                        }
                    }
                    if (i < g.Count) tanda = new List<Pista> { g[i] };
                }
            }
            r.Repetidas.Sort((x, y) => string.Compare(x.Titulo, y.Titulo, StringComparison.OrdinalIgnoreCase));
            // (c) los discos sin portada
            foreach (DiscoFoto d in discos)
                if (!d.Portada && d.Canciones > 0) { r.NSinPortada++; if (r.SinPortadas.Count < TopeSinPortada) r.SinPortadas.Add(new SinPortada { Carpeta = d.Carpeta, Artista = d.Artista, Nombre = d.Nombre }); }
            // (d) los danados
            foreach (Pista t in pistas)
                if (t.Danada != null) { r.NDanados++; if (r.Danados.Count < TopeDanados) r.Danados.Add(new Danado { Ruta = t.Ruta, Titulo = t.Titulo, Artista = t.Artista, Motivo = t.Danada }); }
            return r;
        }

        // ================================================================== la tabla
        internal static Resultado Ultimo
        {
            get
            {
                if (!leido) lock (cj) { if (!leido) { leido = true; try { if (ultimo == null) ultimo = Lee(RocolaOsDueno.Datos(Archivo)); } catch { } } }
                return ultimo;
            }
        }
        private static string Seg(float s) { return ((int)Math.Round(s * 10)).ToString(CultureInfo.InvariantCulture); }
        private static float SegDe(string s) { int v; return int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out v) ? v / 10f : 0f; }
        internal static void Guarda(Resultado r, string ruta)
        {
            StringBuilder b = new StringBuilder(Cabecera + "\n");
            string C(string s) { return RocolaOsDueno.Campo(s).Replace('\u0001', ' '); }
            b.Append("R|").Append(r.Cuando.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture)).Append('|').Append(r.Discos).Append('|').Append(r.Canciones)
                .Append('|').Append(r.NParecidos).Append('|').Append(r.NRepetidas).Append('|').Append(r.NSinPortada).Append('|').Append(r.NDanados).Append('\n');
            foreach (Parecido p in r.Parecidos)
            {
                b.Append("A|").Append(p.Clave);
                for (int i = 0; i < p.Nombres.Count; i++) b.Append('|').Append(C(p.Nombres[i])).Append('\u0001').Append(p.Discos[i]);
                b.Append('\n');
            }
            foreach (Repetida rp in r.Repetidas)
            {
                b.Append("C|").Append(C(rp.Titulo)).Append('|').Append(C(rp.Artista));
                foreach (Copia c in rp.Copias) b.Append('|').Append(C(c.Ruta)).Append('\u0001').Append(Seg(c.Seg)).Append('\u0001').Append(C(c.Disco));
                b.Append('\n');
            }
            foreach (SinPortada s in r.SinPortadas) b.Append("P|").Append(C(s.Carpeta)).Append('|').Append(C(s.Artista)).Append('|').Append(C(s.Nombre)).Append('\n');
            foreach (Danado d in r.Danados) b.Append("X|").Append(C(d.Ruta)).Append('|').Append(C(d.Titulo)).Append('|').Append(C(d.Artista)).Append('|').Append(C(d.Motivo)).Append('\n');
            RocolaOsDueno.Escribe(ruta, b.ToString());
        }
        internal static Resultado Lee(string ruta)
        {
            string[] ls = RocolaOsDueno.Lee(ruta);
            if (ls.Length == 0 || ls[0] != Cabecera) return null;
            Resultado r = null;
            foreach (string l in ls)
            {
                string[] c = l.Split('|');
                if (c[0] == "R" && c.Length >= 8)
                {
                    DateTime t; if (!DateTime.TryParseExact(c[1], "yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out t)) return null;
                    r = new Resultado { Cuando = t };
                    int.TryParse(c[2], out r.Discos); int.TryParse(c[3], out r.Canciones); int.TryParse(c[4], out r.NParecidos);
                    int.TryParse(c[5], out r.NRepetidas); int.TryParse(c[6], out r.NSinPortada); int.TryParse(c[7], out r.NDanados);
                }
                if (r == null) continue;
                if (c[0] == "A" && c.Length >= 4)
                {
                    Parecido p = new Parecido { Clave = c[1] };
                    for (int i = 2; i < c.Length; i++) { string[] x = c[i].Split('\u0001'); int n; if (x.Length == 2 && int.TryParse(x[1], out n)) { p.Nombres.Add(x[0]); p.Discos.Add(n); } }
                    if (p.Nombres.Count >= 2) r.Parecidos.Add(p);
                }
                else if (c[0] == "C" && c.Length >= 5)
                {
                    Repetida rp = new Repetida { Titulo = c[1], Artista = c[2] };
                    for (int i = 3; i < c.Length; i++) { string[] x = c[i].Split('\u0001'); if (x.Length == 3) rp.Copias.Add(new Copia { Ruta = x[0], Seg = SegDe(x[1]), Disco = x[2] }); }
                    if (rp.Copias.Count >= 2) r.Repetidas.Add(rp);
                }
                else if (c[0] == "P" && c.Length >= 4) r.SinPortadas.Add(new SinPortada { Carpeta = c[1], Artista = c[2], Nombre = c[3] });
                else if (c[0] == "X" && c.Length >= 5) r.Danados.Add(new Danado { Ruta = c[1], Titulo = c[2], Artista = c[3], Motivo = c[4] });
            }
            return r;
        }
        internal static void Pon(Resultado r)
        {
            lock (cj) { ultimo = r; leido = true; }
            try { Guarda(r, RocolaOsDueno.Datos(Archivo)); } catch (Exception ex) { RocolaOs.Falla(RocolaOsDueno.Bitacora, "guardar la revision de la biblioteca", ex); }
        }
        // algo se mando a la papelera, se junto o se marco distinto: sale de la lista (sin esperar a la revision de manana)
        internal static void Quita(string ruta)
        {
            Resultado r = Ultimo; if (r == null) return;
            Resultado n = Copia0(r);
            foreach (Repetida rp in r.Repetidas)
            {
                List<Copia> cs = rp.Copias.FindAll(c => !string.Equals(c.Ruta, ruta, StringComparison.OrdinalIgnoreCase));
                if (cs.Count >= 2) n.Repetidas.Add(new Repetida { Titulo = rp.Titulo, Artista = rp.Artista, Copias = cs });
                else if (cs.Count < rp.Copias.Count) n.NRepetidas = Math.Max(0, n.NRepetidas - 1);
                else n.Repetidas.Add(rp);
            }
            n.Parecidos.AddRange(r.Parecidos); n.SinPortadas.AddRange(r.SinPortadas);
            foreach (Danado d in r.Danados) if (string.Equals(d.Ruta, ruta, StringComparison.OrdinalIgnoreCase)) n.NDanados = Math.Max(0, n.NDanados - 1); else n.Danados.Add(d);
            Pon(n);
        }
        internal static void QuitaParecido(string clave)
        {
            Resultado r = Ultimo; if (r == null) return;
            Resultado n = Copia0(r);
            foreach (Parecido p in r.Parecidos) if (p.Clave == clave) n.NParecidos = Math.Max(0, n.NParecidos - 1); else n.Parecidos.Add(p);
            n.Repetidas.AddRange(r.Repetidas); n.SinPortadas.AddRange(r.SinPortadas); n.Danados.AddRange(r.Danados);
            Pon(n);
        }
        private static Resultado Copia0(Resultado r)
        {
            return new Resultado { Cuando = r.Cuando, Discos = r.Discos, Canciones = r.Canciones, NParecidos = r.NParecidos, NRepetidas = r.NRepetidas, NSinPortada = r.NSinPortada, NDanados = r.NDanados };
        }
        internal static bool Empieza() { return Interlocked.CompareExchange(ref corriendo, 1, 0) == 0; }
        internal static void Acaba() { Volatile.Write(ref corriendo, 0); }
    }

    public partial class Form1
    {
        private string duenoRevisadoDia; private bool duenoRevisaYa;

        // cada segundo (con revisa_biblioteca): una vez al dia, con la rocola libre; o cuando el dueno la pide («Revisar ahora»)
        private void RocolaOsRevisaLatido(long n)
        {
            if (RocolaOsRevisa.Corriendo || startupReadPending || libBuilding || albums == null || albums.Count == 0) return;
            if (!duenoRevisaYa)
            {
                if (n % 30 != 11) return;
                string hoy = RocolaOsDueno.Dia(DateTime.Now);
                if (duenoRevisadoDia == null) { RocolaOsRevisa.Resultado u = RocolaOsRevisa.Ultimo; duenoRevisadoDia = u != null ? RocolaOsDueno.Dia(u.Cuando) : ""; }
                if (duenoRevisadoDia == hoy || !RocolaOsLibre()) return;
            }
            duenoRevisaYa = false;
            RocolaOsRevisaEmpieza();
        }
        internal void RocolaOsRevisaPide() { duenoRevisaYa = true; }

        // LA FOTO y la revision en su hilo a nice 19. (la 68) LA FOTO, DE POCO EN POCO: la biblioteca solo se toca en el hilo de la pantalla, y de una vez eran
        // 116 a 120 ms en el A4 (siete cuadros parados, una vez al dia o al pedir «Revisar ahora»). Ahora son trozos de milisegundo y medio, con un respiro entre uno y otro.
        private void RocolaOsRevisaEmpieza()
        {
            if (!RocolaOsRevisa.Empieza()) return;
            duenoRevisadoDia = RocolaOsDueno.Dia(DateTime.Now);
            List<Album> foto; int total = 0;
            HashSet<string> malas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                foreach (string p in new List<string>(danadas.Keys)) if (EstaDanada(p)) malas.Add(p);
                foto = new List<Album>(albums);
                foreach (Album al in foto) if (al != null && al.Tracks != null) total += al.Tracks.Count;
            }
            catch (Exception ex) { RocolaOsRevisa.Acaba(); RocolaOs.Falla(RocolaOsDueno.Bitacora, "la foto de la biblioteca para revisarla", ex); return; }
            RocolaOs.Hilo("dueno:revisa", delegate
            {
                try
                {
                    List<RocolaOsRevisa.Pista> pistas = new List<RocolaOsRevisa.Pista>(total);
                    List<RocolaOsRevisa.DiscoFoto> discos = new List<RocolaOsRevisa.DiscoFoto>(foto.Count);
                    HashSet<string> vistas = new HashSet<string>(total, StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < foto.Count; )
                    {
                        Exception mal = null; ManualResetEventSlim ya = new ManualResetEventSlim(false);
                        PantallaRocola.Encola(this, delegate { try { i = RocolaOsRevisaFoto(foto, i, malas, vistas, pistas, discos); } catch (Exception ex) { mal = ex; } finally { ya.Set(); } });
                        if (!ya.Wait(30000)) { RocolaOs.Apunta(RocolaOsDueno.Bitacora, "revision de la biblioteca: se abandona (la pantalla no contesto en 30 s)"); return; }   // (o la rocola se esta cerrando)
                        if (mal != null) throw mal;
                        Thread.Sleep(12);
                    }
                    RocolaOs.Apunta(RocolaOsDueno.Bitacora, "revision de la biblioteca: empieza (" + discos.Count + " discos, " + pistas.Count + " canciones)");
                    RocolaOsRevisa.Resultado r = RocolaOsRevisa.Analiza(pistas, discos, DateTime.Now);
                    RocolaOsRevisa.Pon(r);
                    RocolaOs.Apunta(RocolaOsDueno.Bitacora, "revision de la biblioteca: " + r.NParecidos + " artistas parecidos, " + r.NRepetidas + " repetidas, " + r.NSinPortada + " discos sin portada, " + r.NDanados + " danados");
                }
                catch (Exception ex) { RocolaOs.Falla(RocolaOsDueno.Bitacora, "revisar la biblioteca", ex); }
                finally { RocolaOsRevisa.Acaba(); }
            });
        }
        // (en la pantalla) los discos desde 'i' hasta que se acaba el rato; devuelve el que sigue. Lo mismo y en el mismo orden que de una vez
        private int RocolaOsRevisaFoto(List<Album> foto, int i, HashSet<string> malas, HashSet<string> vistas, List<RocolaOsRevisa.Pista> pistas, List<RocolaOsRevisa.DiscoFoto> discos)
        {
            long hasta = System.Diagnostics.Stopwatch.GetTimestamp() + System.Diagnostics.Stopwatch.Frequency * 3 / 2000;
            for (; i < foto.Count; i++)
            {
                if (System.Diagnostics.Stopwatch.GetTimestamp() > hasta) return i;
                Album al = foto[i];
                if (al == null || al.IsTop || al.Tracks == null || al.Tracks.Count == 0) continue;
                discos.Add(new RocolaOsRevisa.DiscoFoto { Carpeta = al.Folder, Artista = al.Artist, Nombre = al.Name, Portada = RocolaOsRevisa.PortadaPropia(al.CoverPath), Canciones = al.Tracks.Count });
                string nd = string.IsNullOrEmpty(al.Name) ? (al.Artist ?? "") : (al.Artist ?? "") + " - " + al.Name;
                foreach (Track t in al.Tracks)
                {
                    if (t == null || t.Path == null || !vistas.Add(t.Path)) continue;
                    string mal = malas.Contains(t.Path) ? "No se pudo abrir: el archivo está dañado." : incompatibleLogged.Contains(t.Path) ? "La rocola no lo puede tocar (formato incompatible)."
                        : RocolaOsDanadasMedida.Esta(t.Path) ? "No se pudo abrir al medirlo: el archivo está dañado." : null;   // (ARR55 E4: lo que la medida de fondo no pudo abrir)
                    pistas.Add(new RocolaOsRevisa.Pista { Ruta = t.Path, Titulo = TelTitulo(t.Title, t.Path) ?? "", Artista = t.Artist ?? "", Carpeta = al.Folder, Disco = nd, Seg = SegundosDe(t.Path), Danada = mal });
                }
            }
            return i;
        }
    }
}
