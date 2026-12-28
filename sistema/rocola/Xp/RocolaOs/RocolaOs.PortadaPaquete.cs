// (la 55, F33, clave portada_paquete, apagada de fabrica; decision del dueno del 15-12-2026) PORTADA DE VERDAD PARA TUS DISCOS SIN PORTADA. Cada disco TUYO
// cuya carpeta no trae portada se busca en el catalogo de la pared (el que ya esta en memoria: RocolaOsPgDescarga.Actual) por su artista y su disco, con las
// claves de RocolaOs.ParedNombres.cs (sin acentos, mayusculas ni signos; el artista principal; el disco SIN la edicion: «Remastered», «Deluxe», «25th
// Anniversary»...), y SOLO si coinciden los dos y sin duda se toma su portada del paquete de portadas (RocolaOs.ParedPortadas.cs; sin internet):
//   - el catalogo no lo tiene, o no hay su portada en el paquete: nada;
//   - dos o mas del catalogo coinciden y sus portadas son distintas (dos «Grandes Exitos» del mismo artista, o dos artistas con el mismo nombre): nada
//     («una portada equivocada es peor que una dibujada»); si todas son la misma imagen, esa.
// La portada se saca UNA vez a un archivo en el espacio propio de Rocola OS (lo grande, como las casillas listas: DatosGrandes «portadas-tuyas», solo si es
// el espacio propio de 4 GB o mas y no esta contenida en datos.img), con un indice rocola_portadas_tuyas.txt (la carpeta del disco y el MBID, o «-» si ya
// se miro y no hay). El orden: la del paquete, si no la dibujada de F5 (con su clave encendida), si no la de hoy (la gris de XP).
// COMO: al armar la biblioteca (g1479, RocolaOsFv2Disco) un disco sin portada toma la del indice si ya la hay, y se apunta; al acabar el armado (g1480) y
// cuando cambia el catalogo o el paquete, si hay discos sin mirar, el latido encarga el indice a UN hilo de fondo (nice 19) que recorre el catalogo una vez,
// saca las portadas que falten, escribe el indice, pone las portadas a sus discos en el hilo de la pantalla y SE ACABA (se suelta todo lo que uso). Nada se
// hace por cuadro. Apagada (o al apagarla), los discos vuelven a la dibujada de F5 o a la de hoy. Sin el catalogo de la pared (sin la llave de Spotify) no
// hace nada: espera a que lo haya.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsPortadaPaquete
    {
        internal const string Indice = "rocola_portadas_tuyas.txt", Sub = "portadas-tuyas";

        // ---------------------------------------------------------------- el emparejado (puro: las pruebas lo ven sin la rocola)
        internal sealed class Tuyo { internal string Carpeta, Artista, Disco; internal string KArt, KDisco; internal List<string> Mbids; }
        internal sealed class Cuenta { internal int Tuyos, SinClave, SinArtista, SinDisco, SinPortada, Dudosos, Hallados; internal int ArtistasCatalogo, DiscosMirados; }

        // Lo que dice el catalogo para cada disco tuyo: los MBID (en minusculas, sin repetir) de los discos del catalogo con el mismo artista y el mismo disco.
        // datos: el catalogo descomprimido (formato I8: «A» nombre..., «D» nombre ano id mbid portada marcas)
        internal static void Busca(List<Tuyo> tuyos, byte[] datos, Cuenta c, Func<bool> sigue)
        {
            Dictionary<string, List<Tuyo>> porArtista = new Dictionary<string, List<Tuyo>>(StringComparer.Ordinal);
            foreach (Tuyo t in tuyos)
            {
                c.Tuyos++;
                t.KArt = RocolaOsPgNombres.ClaveArtista(t.Artista ?? "");
                t.KDisco = RocolaOsPgNombres.ClaveDisco(t.Disco ?? "");
                t.Mbids = null;
                if (t.KArt.Length == 0 || t.KDisco.Length == 0) { c.SinClave++; continue; }
                List<Tuyo> l; if (!porArtista.TryGetValue(t.KArt, out l)) { l = new List<Tuyo>(); porArtista[t.KArt] = l; }
                l.Add(t);
            }
            if (porArtista.Count == 0 || datos == null) return;
            HashSet<Tuyo> conArtista = new HashSet<Tuyo>();
            int[] lim = new int[16];
            List<Tuyo> actual = null;
            int pos = 0, n = datos.Length, linea = 0;
            while (pos < n)
            {
                int fin = Array.IndexOf(datos, (byte)'\n', pos);
                if (fin < 0) fin = n;
                int f = fin; if (f > pos && datos[f - 1] == (byte)'\r') f--;
                if (f - pos >= 2 && datos[pos + 1] == (byte)'\t')
                {
                    byte tipo = datos[pos];
                    if (tipo == (byte)'A')
                    {
                        int k = Campos(datos, pos, f, lim);
                        c.ArtistasCatalogo++;
                        actual = null;
                        if (k > 1) porArtista.TryGetValue(RocolaOsPgNombres.ClaveArtista(Encoding.UTF8.GetString(datos, lim[2], lim[3] - lim[2])), out actual);
                        if (actual != null) foreach (Tuyo t in actual) conArtista.Add(t);
                    }
                    else if (tipo == (byte)'D' && actual != null)
                    {
                        int k = Campos(datos, pos, f, lim);
                        if (k > 4)
                        {
                            c.DiscosMirados++;
                            string kd = RocolaOsPgNombres.ClaveDisco(Encoding.UTF8.GetString(datos, lim[2], lim[3] - lim[2]));
                            foreach (Tuyo t in actual)
                            {
                                if (!string.Equals(t.KDisco, kd, StringComparison.Ordinal)) continue;
                                string mb = Encoding.ASCII.GetString(datos, lim[8], lim[9] - lim[8]).Trim().ToLowerInvariant();
                                if (!Form1.RocolaOsPgMbidValido(mb)) continue;
                                if (t.Mbids == null) t.Mbids = new List<string>(2);
                                if (!t.Mbids.Contains(mb)) t.Mbids.Add(mb);
                            }
                        }
                    }
                    else if (tipo == (byte)'L') actual = null;
                }
                pos = fin + 1;
                if ((++linea & 4095) == 0 && sigue != null && !sigue()) return;
            }
            foreach (Tuyo t in tuyos)
                if (t.KArt.Length > 0 && t.KDisco.Length > 0 && t.Mbids == null) { if (conArtista.Contains(t)) c.SinDisco++; else c.SinArtista++; }
        }
        private static int Campos(byte[] b, int ini, int fin, int[] lim)
        {
            int n = 0, s = ini;
            for (int i = ini; i <= fin && n * 2 + 1 < lim.Length; i++)
                if (i == fin || b[i] == (byte)'\t') { lim[n * 2] = s; lim[n * 2 + 1] = i; n++; s = i + 1; }
            return n;
        }

        // De los MBID de un disco tuyo, el que se usa (null: ninguno o dudoso). 'tiene': esta su portada en el paquete; 'bytes': la portada (para ver si dos son
        // la misma imagen; null si no se pudo leer).
        internal static string Elige(List<string> mbids, Func<string, bool> tiene, Func<string, byte[]> bytes, out bool dudoso)
        {
            dudoso = false;
            if (mbids == null) return null;
            List<string> con = new List<string>(mbids.Count);
            foreach (string m in mbids) if (tiene(m)) con.Add(m);
            if (con.Count == 0) return null;
            if (mbids.Count > 1 && con.Count < mbids.Count) { dudoso = true; return null; }   // (hay mas de un disco que casa y alguno no tiene portada: es duda, no se pone la del paquete)
            if (con.Count == 1) return con[0];
            byte[] b0 = bytes(con[0]);
            if (b0 == null) { dudoso = true; return null; }
            for (int i = 1; i < con.Count; i++)
            {
                byte[] bi = bytes(con[i]);
                if (bi == null || !bi.AsSpan().SequenceEqual(b0)) { dudoso = true; return null; }
            }
            return con[0];
        }

        // ---------------------------------------------------------------- el indice (archivo)
        // «# ...», «firma=CATALOGO|PAQUETE» y renglones «carpeta<TAB>mbid» o «carpeta<TAB>-»
        internal static Dictionary<string, string> LeeIndice(string[] renglones, out string firma)
        {
            firma = "";
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (renglones == null) return d;
            foreach (string r0 in renglones)
            {
                string r = r0.TrimEnd('\r');
                if (r.Length == 0 || r[0] == '#') continue;
                if (r.StartsWith("firma=", StringComparison.Ordinal)) { firma = r.Substring(6); continue; }
                int t = r.LastIndexOf('\t');
                if (t <= 0) continue;
                string carpeta = r.Substring(0, t), m = r.Substring(t + 1).Trim();
                if (m != "-" && !Form1.RocolaOsPgMbidValido(m)) continue;
                d[carpeta] = m;
            }
            return d;
        }
        internal static string TextoIndice(Dictionary<string, string> d, string firma)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("# rocola_portadas_tuyas.txt (la 55, F33): la portada del paquete para cada disco tuyo sin portada; «-»: se miro y no hay (o hay duda)\n");
            sb.Append("firma=").Append(firma).Append('\n');
            List<string> ks = new List<string>(d.Keys); ks.Sort(StringComparer.OrdinalIgnoreCase);
            foreach (string k in ks) if (k.IndexOf('\n') < 0 && k.IndexOf('\t') < 0) sb.Append(k).Append('\t').Append(d[k]).Append('\n');
            return sb.ToString();
        }
    }

    public partial class Form1
    {
        // ---------------------------------------------------------------- el estado
        private static readonly object ppCerrojo = new object();
        private static Dictionary<string, string> ppIndice;          // carpeta -> mbid o «-» (lo leido o lo hecho)
        private static string ppFirma = "";                          // la del indice
        private static string ppCarpeta;                             // la del espacio propio (null: no hay)
        private static long ppCarpetaMirada = -60000;
        private static List<Album> ppArmando = new List<Album>(), ppSinPortada = new List<Album>();   // los discos sin portada de XP (del armado en curso y del ultimo)
        private static int ppArmadoVer, ppHechoVer = -1;
        private static object ppCatHecho; private static int ppPaqHecho = -1;
        private static volatile bool ppTrabajando;
        private static readonly HashSet<Album> ppPuestas = new HashSet<Album>();   // los discos a los que se les puso una (hilo de la pantalla)
        internal static long PpMs, PpMemoria; internal static RocolaOsPortadaPaquete.Cuenta PpCuenta;   // lo medido en la ultima vuelta
        // el hilo lee y escribe con la prioridad de disco mas baja (IOPRIO_CLASS_IDLE: con el planificador bfq, solo cuando nadie mas usa el disco;
        // mq-deadline no la mira y no estorba). Medido con 2 nucleos (INFORME.md de pantalla55): sacar las 5 125 portadas de una vez no traba la pantalla.
        [DllImport("libc", EntryPoint = "syscall")] private static extern long PpLlamada(long numero, long a, long b, long c);
        internal static void PpDiscoOcioso() { try { PpLlamada(251, 1, 0, 3L << 13); } catch { } }   // ioprio_set(IOPRIO_WHO_PROCESS, este hilo, IDLE)

        internal static string RocolaOsPpCarpeta()
        {
            string prueba = null;
            try { prueba = Environment.GetEnvironmentVariable("ROCOLA_PORTADAS_TUYAS_PRUEBA"); } catch { }
            if (!string.IsNullOrEmpty(prueba)) return prueba;
            long ahora = Environment.TickCount64;
            lock (ppCerrojo)
            {
                if (ahora - ppCarpetaMirada >= 30000)
                {
                    ppCarpetaMirada = ahora; string c = null; long libre;
                    try
                    {
                        c = DatosGrandes.Ruta(RocolaOsPortadaPaquete.Sub);
                        if (DatosGrandes.Contenida || DatosGrandes.CayoEnDatos || !RocolaOsBitacoraDias.EnEspacioPropio(c, out libre)) c = null;
                    }
                    catch { c = null; }
                    ppCarpeta = c;
                }
                return ppCarpeta;
            }
        }
        private static string RocolaOsPpRuta(string carpeta, string mbid) { return Path.Combine(carpeta, mbid + ".jpg"); }

        private static Dictionary<string, string> RocolaOsPpIndice()
        {
            lock (ppCerrojo)
            {
                if (ppIndice != null) return ppIndice;
                string c = RocolaOsPpCarpeta(); string firma = "";
                Dictionary<string, string> d;
                try { d = RocolaOsPortadaPaquete.LeeIndice(c != null && File.Exists(Path.Combine(c, RocolaOsPortadaPaquete.Indice)) ? File.ReadAllLines(Path.Combine(c, RocolaOsPortadaPaquete.Indice)) : null, out firma); }
                catch { d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); }
                ppIndice = d; ppFirma = firma;
                return d;
            }
        }

        // g1479 (por RocolaOsFv2Disco, en el hilo del armado): un disco sin portada de XP se apunta y, con la clave, toma la del paquete si ya esta sacada
        private static string RocolaOsPpDisco(Album al)
        {
            if (al == null || al.IsTop || string.IsNullOrEmpty(al.Folder)) return null;
            lock (ppCerrojo) ppArmando.Add(al);
            if (!RocolaOsPantalla55.Paquete) return null;
            return RocolaOsPpDe(al.Folder);
        }
        private static string RocolaOsPpDe(string carpetaDisco)
        {
            string m; string c = RocolaOsPpCarpeta();
            if (c == null) return null;
            Dictionary<string, string> d = RocolaOsPpIndice();
            lock (ppCerrojo) if (!d.TryGetValue(carpetaDisco, out m) || m == "-") return null;
            string r = RocolaOsPpRuta(c, m);
            try { return File.Exists(r) ? r : null; } catch { return null; }
        }
        // g1480 (por RocolaOsFv2FinEscaneo): acabo el armado
        private static void RocolaOsPpFinEscaneo()
        {
            lock (ppCerrojo) { ppSinPortada = ppArmando; ppArmando = new List<Album>(); ppArmadoVer++; }
        }

        // ---------------------------------------------------------------- el latido (cada segundo, hilo de la pantalla)
        internal void RocolaOsPpLatido()
        {
            if (!RocolaOsPantalla55.Paquete) { if (ppPuestas.Count > 0) RocolaOsPpQuita(); return; }
            if (ppTrabajando) return;
            RocolaOsPgCatalogo cat = RocolaOsPgDescarga.Actual;
            int paq = RocolaOsPgPaquete.Discos, ver;
            lock (ppCerrojo) ver = ppArmadoVer;
            if (cat == null || paq <= 0 || ver == 0) return;   // sin catalogo, sin paquete o sin biblioteca armada: espera
            if (ver == ppHechoVer && ReferenceEquals(cat, ppCatHecho) && paq == ppPaqHecho) return;
            string carpeta = RocolaOsPpCarpeta();
            if (carpeta == null) { ppHechoVer = ver; ppCatHecho = cat; ppPaqHecho = paq; RocolaOs.Apunta(RocolaOsPantalla55.F, "portadas del paquete: no hay espacio propio de Rocola OS (lo grande no esta en su disco): no se sacan"); return; }
            ppHechoVer = ver; ppCatHecho = cat; ppPaqHecho = paq;
            // (lo de mirar cuales faltan, leer el indice y ver que archivos estan, tambien de fondo: con 8 000 discos son miles de File.Exists y
            //  1-2 MB pedidos que no deben caer en el hilo de la pantalla; aqui solo se toma la lista, que el armado ya no cambia: g1480 pone otra)
            List<Album> sin; lock (ppCerrojo) sin = ppSinPortada;
            string firma = (cat.Sha ?? "") + "|" + RocolaOsPgPaquete.ManifVersion + "|" + paq.ToString(CultureInfo.InvariantCulture);
            ppTrabajando = true;
            byte[] datos = cat.Datos;
            RocolaOs.Hilo("portadas-tuyas", delegate { RocolaOsPpTrabaja(sin, datos, carpeta, firma); });
        }

        // el indice, de fondo (nice 19): una vuelta y se acaba
        private static void RocolaOsPpTrabaja(List<Album> sin, byte[] datos, string carpeta, string firma)
        {
            Stopwatch sw = Stopwatch.StartNew();
            long mem0 = GC.GetAllocatedBytesForCurrentThread();
            int sacadas = 0;
            PpDiscoOcioso();
            RocolaOsPortadaPaquete.Cuenta c = new RocolaOsPortadaPaquete.Cuenta();
            try
            {
                Dictionary<string, string> ind = RocolaOsPpIndice();
                List<RocolaOsPortadaPaquete.Tuyo> faltan = new List<RocolaOsPortadaPaquete.Tuyo>();
                bool otraFirma; lock (ppCerrojo) otraFirma = !string.Equals(ppFirma, firma, StringComparison.Ordinal);
                foreach (Album a in sin)
                {
                    string m0; bool esta; lock (ppCerrojo) esta = ind.TryGetValue(a.Folder, out m0);
                    if (otraFirma || !esta || (m0 != "-" && !File.Exists(RocolaOsPpRuta(carpeta, m0))))
                        faltan.Add(new RocolaOsPortadaPaquete.Tuyo { Carpeta = a.Folder, Artista = a.Artist, Disco = a.Name });
                }
                if (faltan.Count == 0) { RocolaOsPpEncargaPoner(sin, carpeta); return; }
                Directory.CreateDirectory(carpeta);
                RocolaOsPortadaPaquete.Busca(faltan, datos, c, delegate { return RocolaOsPantalla55.Paquete; });
                long msBusca = sw.ElapsedMilliseconds;
                if (!RocolaOsPantalla55.Paquete) { RocolaOs.Apunta(RocolaOsPantalla55.F, "portadas del paquete: se apago a medio indice; no se guarda nada"); return; }
                Dictionary<string, string> nuevo;
                lock (ppCerrojo) nuevo = otraFirma ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) : new Dictionary<string, string>(ppIndice ?? new Dictionary<string, string>(), StringComparer.OrdinalIgnoreCase);
                string tmp = Path.Combine(carpeta, "comparar.tmp");
                Func<string, byte[]> bytes = delegate (string mb)
                {
                    try { if (RocolaOsPgPaquete.Extrae(mb, tmp) <= 0) return null; return File.ReadAllBytes(tmp); }
                    catch { return null; }
                };
                foreach (RocolaOsPortadaPaquete.Tuyo t in faltan)
                {
                    bool dudoso;
                    string m = RocolaOsPortadaPaquete.Elige(t.Mbids, RocolaOsPgPaquete.Tiene, bytes, out dudoso);
                    if (dudoso) c.Dudosos++;
                    else if (m == null && t.Mbids != null) c.SinPortada++;
                    if (m != null)
                    {
                        string r = RocolaOsPpRuta(carpeta, m);
                        if (!File.Exists(r)) { if (RocolaOsPgPaquete.Extrae(m, r) > 0) sacadas++; else m = null; }
                        if (m != null) c.Hallados++;
                    }
                    nuevo[t.Carpeta] = m ?? "-";
                }
                try { File.Delete(tmp); } catch { }
                RocolaOsPgDescarga.EscribeAtomico(Path.Combine(carpeta, RocolaOsPortadaPaquete.Indice), Encoding.UTF8.GetBytes(RocolaOsPortadaPaquete.TextoIndice(nuevo, firma)));
                lock (ppCerrojo) { ppIndice = nuevo; ppFirma = firma; }
                sw.Stop();
                PpMs = sw.ElapsedMilliseconds; PpMemoria = GC.GetAllocatedBytesForCurrentThread() - mem0; PpCuenta = c;
                RocolaOs.Apunta(RocolaOsPantalla55.F, "portadas del paquete: " + c.Tuyos + " discos tuyos sin portada mirados en " + PpMs + " ms (" + msBusca + " ms en el catalogo, lo demas sacando y comparando portadas; " + (PpMemoria / 1024) + " KB pedidos); "
                    + c.Hallados + " con portada (" + sacadas + " sacadas ahora), " + c.Dudosos + " con duda, " + c.SinPortada + " sin portada en el paquete, "
                    + c.SinDisco + " sin ese disco, " + c.SinArtista + " sin el artista, " + c.SinClave + " sin artista o disco en el nombre; catalogo: "
                    + c.ArtistasCatalogo + " artistas, " + c.DiscosMirados + " discos de los tuyos mirados");
                RocolaOsPpEncargaPoner(sin, carpeta);
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsPantalla55.F, "sacar las portadas del paquete para tus discos", ex); }
            finally { ppTrabajando = false; }
        }

        // (de fondo) cuales de los discos sin portada tienen ya la suya en el espacio propio; al hilo de la pantalla solo le toca ponerlas
        private static void RocolaOsPpEncargaPoner(List<Album> sin, string carpeta)
        {
            Dictionary<string, string> ind = RocolaOsPpIndice();
            List<KeyValuePair<Album, string>> listas = new List<KeyValuePair<Album, string>>();
            foreach (Album a in sin)
            {
                string m; lock (ppCerrojo) if (!ind.TryGetValue(a.Folder, out m) || m == "-") continue;
                string r = RocolaOsPpRuta(carpeta, m);
                try { if (!File.Exists(r)) continue; } catch { continue; }
                listas.Add(new KeyValuePair<Album, string>(a, r));
            }
            RocolaOs.Encarga("portadas-tuyas", delegate { Form1 f = RocolaOs.LaRocola; if (f != null) f.RocolaOsPpPone(listas); });
        }
        // (hilo de la pantalla) pone a cada disco sin portada de XP la del paquete; la dibujada de F5 se cambia por ella
        private void RocolaOsPpPone(List<KeyValuePair<Album, string>> listas)
        {
            if (!RocolaOsPantalla55.Paquete) return;
            int puestas = 0;
            ppPuestas.Clear();   // (la 65) la lista trae todos los de ahora: sin esto se quedaban en memoria los discos (y sus canciones) de cada biblioteca anterior
            RocolaOsFv2Portadas.Carpeta = RutaDatos("rocola_portadas_dibujadas");
            foreach (KeyValuePair<Album, string> p in listas)
            {
                Album a = p.Key; string r = p.Value;
                if (string.Equals(a.CoverPath, r, StringComparison.Ordinal)) { ppPuestas.Add(a); continue; }
                bool dibujada = a.CoverPath != null && string.Equals(a.CoverPath, RocolaOsFv2Portadas.RutaDe(a.Folder), StringComparison.Ordinal);
                if (a.CoverPath != null && !dibujada) continue;   // (otra cosa ya le puso una)
                a.CoverPath = r; ppPuestas.Add(a); puestas++;
            }
            if (puestas > 0) { if (albumView != null) albumView.Invalidate(); RocolaOs.Apunta(RocolaOsPantalla55.F, "portadas del paquete: " + puestas + " discos tuyos ya tienen la suya"); }
        }
        // (hilo de la pantalla) apagada: los discos vuelven a la dibujada (F5) o a ninguna
        private void RocolaOsPpQuita()
        {
            RocolaOsFv2Portadas.Carpeta = RutaDatos("rocola_portadas_dibujadas");
            string mia = RocolaOsPpCarpeta();
            foreach (Album a in ppPuestas)
            {
                string c = a.CoverPath;
                if (c == null || mia == null || !c.EndsWith(".jpg", StringComparison.Ordinal) || !string.Equals(Path.GetDirectoryName(c), mia.TrimEnd('/'), StringComparison.Ordinal)) continue;
                a.CoverPath = RocolaOsFv2.DibujadaActiva ? RocolaOsFv2Portadas.Existente(a.Folder) : null;
            }
            ppPuestas.Clear();
            ppHechoVer = -1;   // (al volver a encenderla, otra vuelta: rapida, ya esta todo en el indice)
            if (albumView != null) albumView.Invalidate();
            RocolaOs.Apunta(RocolaOsPantalla55.F, "portadas del paquete: apagada; tus discos vuelven a la portada de antes");
        }
        internal void RocolaOsPpVivo(StringBuilder sb)
        {
            RocolaOsPortadaPaquete.Cuenta c = PpCuenta;
            sb.Append("portada_paquete=").Append(RocolaOsPantalla55.Paquete ? 1 : 0).Append(" puestas=").Append(ppPuestas.Count);
            if (c != null) sb.Append(" ultima: tuyos=").Append(c.Tuyos).Append(" halladas=").Append(c.Hallados).Append(" dudosas=").Append(c.Dudosos).Append(" ms=").Append(PpMs).Append(" kb=").Append(PpMemoria / 1024);
            sb.Append('\n');
        }
    }
}
