// LA 55, X9 (15-12-2026): LA PAPELERA DE LA MUSICA. «Borrar» una copia repetida o un archivo danado desde el telefono NUNCA borra: el archivo se
// RENOMBRA (rename(2): sin copiar; si estuviera en otro disco, no se mueve) a la carpeta «.rocola-papelera» en la raiz de la carpeta de musica de
// su mismo disco, y se apunta de donde vino en «.rocola-papelera/diario.txt» («P|cuando|nombre en la papelera|ruta de antes»); despues, sync.
//   - Pide confirmar (el telefono) y deja 5 s para deshacer (no se mueve hasta pasados; «Deshacer» lo quita de la lista).
//   - Lo que esta en la cola o sonando espera a acabar.
//   - Nunca con el disco marcado «sin revisar» (/run/rocola-disco-revisar) ni en uno de solo lectura (en gris, con el motivo).
//   - Se devuelve desde el telefono o desde Ctrl+F3 -> Archivos -> Papelera (sale junto a lo de los datos, «vino de Música de la rocola»).
//   - Se vacia sola a los 30 dias (una vez al dia, con la rocola libre).
//   - Despues la biblioteca se vuelve a leer cuando la rocola este libre. La carpeta «.rocola-papelera» no se lee como musica (EsCarpetaDelSistema, g1723).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal sealed class RocolaOsPiezaMusica
    {
        internal string Raiz, Nombre, Original; internal DateTime Cuando; internal long Bytes;
        internal string Papelera { get { return Path.Combine(Raiz, RocolaOsPapeleraMusica.Carpeta); } }
        internal string Ruta { get { return Path.Combine(Papelera, Nombre); } }
        internal string Id { get { return Nombre; } }
    }

    internal static class RocolaOsPapeleraMusica
    {
        internal const string Carpeta = ".rocola-papelera", ArchivoDiario = "diario.txt";
        internal const int Dias = 30;
        internal const int DeshacerMs = 5000;
        private static readonly object cj = new object();
        private static int moviendo;
        private static DateTime ultimaHoraVista = DateTime.MinValue;   // (la hora de la ultima mirada de Vacia)
        internal static bool Moviendo { get { return Volatile.Read(ref moviendo) != 0; } }

        [DllImport("libc", EntryPoint = "rename", SetLastError = true)] private static extern int Rename(string de, string a);

        // ¿se puede escribir en el disco de esta ruta? null si si; si no, por que (en gris en el telefono)
        internal static string NoSePuede(string ruta)
        {
            try { if (File.Exists(RocolaOs.Run("rocola-disco-revisar"))) return RocolaOsMusicaUsb.MotivoSinRevisar; } catch { }
            string real = null;
            try { string d = Path.GetDirectoryName(ruta); real = RocolaOsArchivos.Real(d) ?? d; } catch { }
            string punto;
            if (real == null || !RocolaOsMusicaUsb.EscribibleEn(real, RocolaOsMusicaUsb.Montajes(), out punto))
                return "Esa música está en un disco de solo lectura: ahí no se mueve nada a la papelera.";
            return null;
        }
        // la raiz de musica de una ruta (la mas larga que la contiene) o null
        internal static string RaizDe(string ruta, IList<string> raices)
        {
            string mejor = null;
            if (ruta == null || raices == null) return null;
            foreach (string r0 in raices)
            {
                if (string.IsNullOrEmpty(r0)) continue;
                string r = r0.TrimEnd('/');
                if (ruta.StartsWith(r + "/", StringComparison.Ordinal) && (mejor == null || r.Length > mejor.Length)) mejor = r;
            }
            return mejor;
        }
        private static string Diario(string raiz) { return Path.Combine(raiz, Carpeta, ArchivoDiario); }
        internal static int Sincronias;   // (pruebas) cuantos sync se pidieron
        private static void Sync() { Interlocked.Increment(ref Sincronias); string _; RocolaOsArchivos.CorreOrden("sync", new string[0], 60000, out _); }

        // cambia: se va a escribir entero. (la 65, K-1) si no se puede leer, falla y no se toca nada: antes se tomaba por vacio y mandar una cancion borraba los
        // renglones de las demas (volvian a la raiz de la musica y no a su carpeta, y nunca se iban a los 30 dias)
        private static List<RocolaOsPiezaMusica> LeeDiario(string raiz, bool cambia = false)
        {
            List<RocolaOsPiezaMusica> l = new List<RocolaOsPiezaMusica>();
            foreach (string ln in cambia && File.Exists(Diario(raiz)) ? File.ReadAllLines(Diario(raiz)) : RocolaOsDueno.Lee(Diario(raiz)))
            {
                string[] c = ln.Split('|', 4);   // (la 65, I: lo ultimo es la ruta de antes, que puede llevar «|»)
                DateTime t;
                if (c.Length < 4 || c[0] != "P" || c[2].Length == 0 || c[2].IndexOf('/') >= 0 || c[3].Length == 0) continue;
                if (!DateTime.TryParseExact(c[1], "yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out t)) continue;
                l.Add(new RocolaOsPiezaMusica { Raiz = raiz, Cuando = t, Nombre = c[2], Original = c[3] });
            }
            return l;
        }
        private static void EscribeDiario(string raiz, List<RocolaOsPiezaMusica> l)
        {
            StringBuilder b = new StringBuilder();
            foreach (RocolaOsPiezaMusica p in l)
                b.Append("P|").Append(p.Cuando.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture)).Append('|').Append(p.Nombre).Append('|').Append(p.Original.Replace('\n', ' ').Replace('\r', ' ')).Append('\n');
            RocolaOsDueno.Escribe(Diario(raiz), b.ToString());
        }

        // ================================================================== mandar, devolver, vaciar (en un hilo de fondo: rename y sync)
        // MANDAR un archivo a la papelera de su disco. null si salio bien (y el nombre que tiene ahi); si no, por que.
        internal static string Manda(string ruta, string raiz, DateTime ahora, out RocolaOsPiezaMusica pieza)
        {
            pieza = null;
            if (ruta == null || raiz == null) return "No se sabe en qué carpeta de música está.";
            string no = NoSePuede(ruta); if (no != null) return no;
            if (!File.Exists(ruta)) return "Ese archivo ya no está.";
            Interlocked.Increment(ref moviendo);
            try
            {
                lock (cj)
                {
                    string pap = Path.Combine(raiz, Carpeta);
                    Directory.CreateDirectory(pap);
                    string baseN = ahora.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture), fn = Cabe(Path.GetFileName(ruta)), nombre = null;
                    for (int i = 0; i < 1000; i++) { string n = baseN + "-" + i + "-" + fn; if (!File.Exists(Path.Combine(pap, n))) { nombre = n; break; } }
                    if (nombre == null) return "La papelera de la música está llena de nombres iguales.";
                    // primero el renglon del diario (con sync): si algo falla, el archivo no se movio; despues se renombra y, si eso falla, se quita el renglon
                    List<RocolaOsPiezaMusica> antes = LeeDiario(raiz, true), con = new List<RocolaOsPiezaMusica>(antes);
                    RocolaOsPiezaMusica nueva = new RocolaOsPiezaMusica { Raiz = raiz, Nombre = nombre, Original = ruta, Cuando = ahora };
                    con.Add(nueva);
                    try { EscribeDiario(raiz, con); Sync(); }
                    catch (Exception ex2) { try { EscribeDiario(raiz, antes); } catch { } return "No se pudo apuntar en el diario de la papelera (" + ex2.Message + "): el archivo no se movió."; }
                    if (Rename(ruta, Path.Combine(pap, nombre)) != 0)
                    {
                        int e = Marshal.GetLastPInvokeError();
                        try { EscribeDiario(raiz, antes); Sync(); } catch { }
                        return e == 18 ? "Ese archivo está en otro disco que la carpeta de música: no se mueve (la papelera nunca copia)." : "No se pudo mover a la papelera (error " + e + ").";
                    }
                    // (la 59, ERRORES-59 punto 16) y otro sync con el archivo ya movido: el cambio de nombre deja el NTFS marcado «sucio» hasta el
                    // siguiente sync (S99rocola hace uno a los 15 s); un apagon en ese rato era una revision de varios minutos al prender
                    Sync();
                    pieza = nueva;
                    return null;
                }
            }
            catch (Exception ex) { return "No se pudo mover a la papelera (" + ex.Message + ")."; }
            finally { Interlocked.Decrement(ref moviendo); }
        }
        // (la 65, E) EL NOMBRE EN LA PAPELERA, QUE QUEPA: lleva delante la fecha (hasta 20 letras) y un nombre de mas de 235 bytes pasaba de los 255 que admite el
        // disco («No se pudo mover a la papelera (error 36)»). Se recorta sin tocar la extension; el diario guarda la ruta entera y vuelve con su nombre.
        // (la 65, I) y sin «|» ni saltos, que partian el renglon del diario: la cancion volvia a la raiz de la musica y no a su carpeta, y nunca se iba a los 30 dias.
        internal static string Cabe(string fn)
        {
            fn = fn.Replace('|', '_').Replace('\n', '_').Replace('\r', '_').Replace('\t', '_');
            if (Encoding.UTF8.GetByteCount(fn) <= 235) return fn;
            string ext = Path.GetExtension(fn); if (ext.Length > 10) ext = "";
            int n = fn.Length - ext.Length, tope = 235 - Encoding.UTF8.GetByteCount(ext);
            while (n > 0 && (Encoding.UTF8.GetByteCount(fn.AsSpan(0, n)) > tope || char.IsHighSurrogate(fn[n - 1]))) n--;
            return fn.Substring(0, n) + ext;
        }
        // DEVOLVER a donde estaba (null si salio bien)
        internal static string Devuelve(string raiz, string nombre, out string original)
        {
            original = null;
            Interlocked.Increment(ref moviendo);
            try
            {
                lock (cj)
                {
                    List<RocolaOsPiezaMusica> l = LeeDiario(raiz, true);
                    RocolaOsPiezaMusica p = l.Find(x => x.Nombre == nombre);
                    if (p == null) p = Huerfano(raiz, nombre);   // (un archivo que quedo en la papelera sin renglon: vuelve a la raiz de la musica)
                    if (p == null) return "Eso ya no está en la papelera de la música.";
                    original = p.Original;
                    try { string full = Path.GetFullPath(p.Original), rr = Path.GetFullPath(raiz).TrimEnd('/'); if (!full.StartsWith(rr + "/", StringComparison.Ordinal) || full.StartsWith(Path.Combine(rr, Carpeta) + "/", StringComparison.Ordinal)) return "Ese archivo no volvería a la carpeta de música: no se devuelve."; }
                    catch { return "Esa ruta no sirve: no se devuelve."; }
                    string no = NoSePuede(p.Original); if (no != null) return no;
                    if (File.Exists(p.Original)) return "Ya hay un archivo en «" + p.Original + "»: no se pisa.";
                    if (!File.Exists(p.Ruta)) { l.Remove(p); EscribeDiario(raiz, l); Sync(); return "Ese archivo ya no está en la papelera."; }
                    string dir = Path.GetDirectoryName(p.Original);
                    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                    if (Rename(p.Ruta, p.Original) != 0) return "No se pudo devolver (error " + Marshal.GetLastPInvokeError() + ").";
                    l.Remove(p); EscribeDiario(raiz, l);
                    Sync();
                    return null;
                }
            }
            catch (Exception ex) { return "No se pudo devolver (" + ex.Message + ")."; }
            finally { Interlocked.Decrement(ref moviendo); }
        }
        // un archivo de la papelera que no tiene renglon en el diario: se devuelve a la raiz de la musica con su nombre de antes (null si no esta o no sirve el nombre)
        private static RocolaOsPiezaMusica Huerfano(string raiz, string nombre)
        {
            if (string.IsNullOrEmpty(nombre) || nombre == ArchivoDiario || nombre.IndexOf('/') >= 0 || nombre.EndsWith(".tmp", StringComparison.Ordinal)) return null;
            string ruta = Path.Combine(raiz, Carpeta, nombre);
            if (!File.Exists(ruta)) return null;
            string fn = nombre; DateTime cu = File.GetLastWriteTime(ruta);
            string[] c = nombre.Split(new[] { '-' }, 4);
            DateTime d;
            if (c.Length == 4 && DateTime.TryParseExact(c[0] + "-" + c[1], "yyyyMMdd-HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) { cu = d; fn = c[3]; }
            return new RocolaOsPiezaMusica { Raiz = raiz, Nombre = nombre, Original = raiz.TrimEnd('/') + "/" + fn, Cuando = cu };
        }
        // lo que hay en las papeleras de todas las raices (lo que falta en el disco no sale)
        internal static List<RocolaOsPiezaMusica> Lista(IList<string> raices)
        {
            List<RocolaOsPiezaMusica> t = new List<RocolaOsPiezaMusica>();
            HashSet<string> vistas = new HashSet<string>(StringComparer.Ordinal);
            if (raices == null) return t;
            foreach (string r0 in raices)
            {
                if (string.IsNullOrEmpty(r0)) continue;
                string r = r0.TrimEnd('/');
                if (!vistas.Add(r)) continue;
                try
                {
                    List<RocolaOsPiezaMusica> dia = LeeDiario(r);
                    foreach (RocolaOsPiezaMusica p in dia)
                    {
                        FileInfo fi = new FileInfo(p.Ruta);
                        if (!fi.Exists) continue;
                        p.Bytes = fi.Length; t.Add(p);
                    }
                    string pap = Path.Combine(r, Carpeta);   // (los que estan en la papelera sin renglon se ensenan igual, para poder devolverlos)
                    if (Directory.Exists(pap))
                        foreach (string fa in Directory.GetFiles(pap))
                        {
                            string nm = Path.GetFileName(fa);
                            if (nm == ArchivoDiario || nm.EndsWith(".tmp", StringComparison.Ordinal) || dia.Exists(x => x.Nombre == nm)) continue;
                            RocolaOsPiezaMusica h = Huerfano(r, nm); if (h != null) { h.Bytes = new FileInfo(fa).Length; t.Add(h); }
                        }
                }
                catch { }
            }
            t.Sort((a, b) => b.Cuando.CompareTo(a.Cuando));
            return t;
        }
        // (cel-4, 23-12-2026) LO QUE «REVISAR LA MUSICA» ENSENA DEL DISCO: si se puede borrar en cada raiz y lo que hay en la papelera. Lo lee el hilo que
        // atiende al telefono, antes de pedirle lo demas a la pantalla; antes lo leia la pantalla cada 10 s (un vistazo al disco por cada pieza)
        internal sealed class FotoDisco { internal string[] Raices = new string[0]; internal string General; internal readonly Dictionary<string, string> No = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); internal List<RocolaOsPiezaMusica> Piezas = new List<RocolaOsPiezaMusica>(); }
        internal static volatile FotoDisco Foto; internal static volatile int FotoHilo;   // (FotoHilo: para las pruebas, el hilo que la leyo)
        internal static void TomaFoto() { string[] rs = Raices; Foto = rs.Length > 0 ? TomaFoto(rs) : null; }   // (recien prendida aun no se saben las raices: lo arma la pantalla, como antes)
        internal static FotoDisco TomaFoto(string[] raices)
        {
            FotoDisco f = new FotoDisco { Raices = raices ?? new string[0] }; FotoHilo = Environment.CurrentManagedThreadId;
            try { if (File.Exists(RocolaOs.Run("rocola-disco-revisar"))) f.General = RocolaOsMusicaUsb.MotivoSinRevisar; } catch { }
            foreach (string r in f.Raices) if (!string.IsNullOrEmpty(r)) { string k = r.TrimEnd('/'); if (!f.No.ContainsKey(k)) f.No[k] = NoSePuede(k + "/x"); }
            f.Piezas = Lista(f.Raices);
            return f;
        }
        // VACIAR lo de mas de 30 dias (cuantos se borraron); en un disco que no se puede escribir, nada
        internal static int Vacia(IList<string> raices, DateTime ahora)
        {
            int n = 0;
            if (raices == null) return 0;
            // el reloj no es creible (la rocola ya tuvo la hora mal): ni antes de 2026 ni con un salto de mas de 2 dias desde la ultima mirada se borra nada
            DateTime vista = ultimaHoraVista; ultimaHoraVista = ahora;
            if (ahora.Year < 2026 || (vista != DateTime.MinValue && (ahora - vista).TotalDays > 2)) return 0;
            Interlocked.Increment(ref moviendo);
            try
            {
                foreach (string r0 in raices)
                {
                    if (string.IsNullOrEmpty(r0)) continue;
                    string r = r0.TrimEnd('/');
                    lock (cj)
                    {
                        try
                        {
                            if (!File.Exists(Diario(r))) continue;
                            if (NoSePuede(Diario(r)) != null) continue;
                            List<RocolaOsPiezaMusica> l = LeeDiario(r, true), quedan = new List<RocolaOsPiezaMusica>();
                            bool cambio = false;
                            foreach (RocolaOsPiezaMusica p in l)
                            {
                                // (la 65, E) mandada con el reloj sin hora (la placa sin pila prende en 2000): sus 30 dias empiezan hoy; antes, en cuanto se corregia la
                                // hora parecia de hace anos y la cancion se borraba para siempre en la primera mirada
                                if (p.Cuando.Year < 2026) { p.Cuando = ahora; cambio = true; }
                                if (p.Cuando <= ahora && (ahora - p.Cuando).TotalDays >= Dias)
                                {
                                    try { if (File.Exists(p.Ruta)) File.Delete(p.Ruta); n++; cambio = true; continue; }
                                    catch { }
                                }
                                quedan.Add(p);
                            }
                            if (cambio) { EscribeDiario(r, quedan); Sync(); }
                        }
                        catch (Exception ex) { RocolaOs.Falla(RocolaOsDueno.Bitacora, "vaciar la papelera de la musica de " + r, ex); }
                    }
                }
            }
            finally { Interlocked.Decrement(ref moviendo); }
            return n;
        }

        // ================================================================== para Ctrl+F3 -> Archivos -> Papelera
        // lo de la musica, junto a lo de los datos (como «tirados»; Id «musica:<raiz>|<nombre>»). Solo con revisa_biblioteca.
        internal static void Junta(List<RocolaOsTirado> l)
        {
            if (l == null || !RocolaOsDueno.Revisa) return;
            IList<string> rs = Raices;
            foreach (RocolaOsPiezaMusica p in Lista(rs))
                l.Add(new RocolaOsTirado
                {
                    Id = "musica:" + p.Raiz + "|" + p.Nombre, Dir = p.Papelera, Cosa = p.Ruta, Nombre = Path.GetFileName(p.Original), De = "musica",
                    Ruta = p.Original.StartsWith(p.Raiz + "/", StringComparison.Ordinal) ? p.Original.Substring(p.Raiz.Length + 1) : p.Original,
                    Cuando = new DateTimeOffset(p.Cuando).ToUnixTimeMilliseconds(), Bytes = p.Bytes, Musica = p.Raiz + "|" + p.Nombre,
                });
            l.Sort((a, b) => b.Cuando.CompareTo(a.Cuando));
        }
        internal static string DevuelveTirado(RocolaOsTirado t, out string queda)
        {
            queda = null;
            int i = t.Musica.LastIndexOf('|');
            string r = Devuelve(t.Musica.Substring(0, i), t.Musica.Substring(i + 1), out queda);
            if (r == null) RocolaOs.Encarga("dueno:papelera-releer", delegate { Form1 f = RocolaOs.LaRocola; if (f != null) f.RocolaOsDuenoRelee("devuelto de la papelera de la musica"); });
            return r;
        }
        // las raices de musica de la ultima mirada (las pone el latido, en la pantalla)
        internal static volatile string[] Raices = new string[0];
        // (la 59, ERRORES-59 punto 18) LO QUE EL TELEFONO PIDE DEVOLVER, POR SU NOMBRE: la ruta de la pieza en la papelera (raiz/.rocola-papelera/nombre).
        // Antes se mandaba su lugar en una lista que todos los telefonos compartian: con dos telefonos (o dos pestanas) uno podia devolver otra cancion.
        // Solo vale una pieza que esta directo en la papelera de una de las raices de ahora (nada fuera, nada con «/» ni el diario); false si no.
        internal static bool DeRuta(string ruta, IList<string> raices, out string raiz, out string nombre)
        {
            raiz = null; nombre = null;
            if (string.IsNullOrEmpty(ruta) || raices == null || ruta.IndexOf('\0') >= 0) return false;
            string dir, nom;
            try { dir = Path.GetDirectoryName(ruta); nom = Path.GetFileName(ruta); } catch { return false; }
            if (string.IsNullOrEmpty(dir) || string.IsNullOrEmpty(nom) || nom == "." || nom == ".." || nom == ArchivoDiario || nom.EndsWith(".tmp", StringComparison.Ordinal)) return false;
            foreach (string r0 in raices)
            {
                if (string.IsNullOrEmpty(r0)) continue;
                string r = r0.TrimEnd('/');
                if (r.Length == 0 || !string.Equals(dir, Path.Combine(r, Carpeta), StringComparison.Ordinal)) continue;
                raiz = r; nombre = nom; return true;
            }
            return false;
        }
    }

    public partial class Form1
    {
        // LO QUE SE VA A MANDAR A LA PAPELERA (los 5 s para deshacer, y lo que espera a que acabe de sonar). Solo el hilo de la pantalla.
        private sealed class DuenoPendiente { internal long Token; internal string Ruta, Raiz, Telefono, Que; internal long Hasta; internal bool Avisado; }
        private readonly List<DuenoPendiente> duenoPendientes = new List<DuenoPendiente>();
        private long duenoToken = 1000;
        private string duenoVaciadoDia;

        // (en cola o sonando: RocolaOsEnColaOSonando de RocolaOs.PedidasVista.cs, por la ruta)
        // pedir: a la papelera dentro de 5 s (null y el token, o el motivo)
        internal string RocolaOsPapeleraPide(string ruta, string telefono, string que, out long token)
        {
            token = 0;
            string raiz = RocolaOsPapeleraMusica.RaizDe(ruta, AllMusicRoots());
            if (raiz == null) return "Ese archivo no está en la música de la rocola.";
            string no = RocolaOsPapeleraMusica.NoSePuede(ruta); if (no != null) return no;
            foreach (DuenoPendiente x in duenoPendientes) if (string.Equals(x.Ruta, ruta, StringComparison.OrdinalIgnoreCase)) { token = x.Token; return null; }
            token = ++duenoToken;
            duenoPendientes.Add(new DuenoPendiente { Token = token, Ruta = ruta, Raiz = raiz, Telefono = telefono, Que = que, Hasta = Environment.TickCount64 + RocolaOsPapeleraMusica.DeshacerMs });
            RocolaOs.Apunta(RocolaOsDueno.Bitacora, "el telefono «" + telefono + "» manda a la papelera de la musica «" + que + "» (" + ruta + "); 5 s para deshacer");
            return null;
        }
        internal bool RocolaOsPapeleraDeshace(long token, string telefono)
        {
            int i = duenoPendientes.FindIndex(x => x.Token == token);
            if (i < 0) return false;
            RocolaOs.Apunta(RocolaOsDueno.Bitacora, "el telefono «" + telefono + "» deshizo mandar a la papelera «" + duenoPendientes[i].Que + "»");
            duenoPendientes.RemoveAt(i); return true;
        }
        internal int RocolaOsPapeleraEsperando(string ruta) { DuenoPendiente p = duenoPendientes.Find(x => string.Equals(x.Ruta, ruta, StringComparison.OrdinalIgnoreCase)); return p == null ? 0 : p.Avisado ? 2 : 1; }

        // cada segundo: lo pendiente que ya paso sus 5 s y no suena, a la papelera (en un hilo); una vez al dia con la rocola libre, vaciar lo viejo
        private void RocolaOsPapeleraLatido()
        {
            long t = Environment.TickCount64;
            RocolaOsRaicesLatido();   // (la 70) las carpetas de musica, cada 10 s, en otro hilo (RocolaOs.RaicesDetras.cs)
            for (int i = duenoPendientes.Count - 1; i >= 0; i--)
            {
                DuenoPendiente p = duenoPendientes[i];
                if (t < p.Hasta) continue;
                if (RocolaOsEnColaOSonando(p.Ruta))
                {
                    if (!p.Avisado) { p.Avisado = true; RocolaOs.Apunta(RocolaOsDueno.Bitacora, "«" + p.Que + "» esta en la cola o sonando: va a la papelera cuando acabe"); }
                    continue;
                }
                duenoPendientes.RemoveAt(i);
                DuenoPendiente q = p;
                RocolaOs.Hilo("dueno:papelera", delegate
                {
                    RocolaOsPiezaMusica pieza;
                    string r = RocolaOsPapeleraMusica.Manda(q.Ruta, q.Raiz, DateTime.Now, out pieza);
                    if (r == null) RocolaOs.Apunta(RocolaOsDueno.Bitacora, "a la papelera de la musica (pidio «" + q.Telefono + "»): " + q.Ruta + " -> " + pieza.Ruta);
                    else RocolaOs.Apunta(RocolaOsDueno.Bitacora, "no se mando a la papelera «" + q.Ruta + "» (pidio «" + q.Telefono + "»): " + r);
                    RocolaOs.Encarga("dueno:papelera-fin", delegate
                    {
                        if (r == null) { RocolaOsRevisa.Quita(q.Ruta); RocolaOsDuenoRelee("algo fue a la papelera de la musica"); }
                        RocolaOsDuenoAviso = r;
                    });
                });
            }
            // vaciar lo de mas de 30 dias: una vez al dia, con la rocola libre
            if (duenoLatidoN % 60 == 7 && (RocolaOsDueno.Revisa || RocolaOsPapeleraMusica.Raices.Length > 0))
            {
                string hoy = RocolaOsDueno.Dia(DateTime.Now);
                if (duenoVaciadoDia != hoy && !RocolaOsPapeleraMusica.Moviendo && RocolaOsLibre())
                {
                    duenoVaciadoDia = hoy;
                    string[] rs = RocolaOsPapeleraMusica.Raices;
                    if (rs.Length > 0)
                        RocolaOs.Hilo("dueno:papelera-vacia", delegate
                        {
                            bool hay = false;   // (la 70) tambien se mira aqui, no en la pantalla
                            foreach (string r in rs) { try { if (File.Exists(Path.Combine(r.TrimEnd('/'), RocolaOsPapeleraMusica.Carpeta, RocolaOsPapeleraMusica.ArchivoDiario))) hay = true; } catch { } }
                            if (!hay) return;
                            int n = RocolaOsPapeleraMusica.Vacia(rs, DateTime.Now);
                            if (n > 0) RocolaOs.Apunta(RocolaOsDueno.Bitacora, "papelera de la musica: " + n + " de mas de " + RocolaOsPapeleraMusica.Dias + " dias borrados para siempre");
                        });
                }
            }
        }
        internal string RocolaOsDuenoAviso;   // lo ultimo que salio mal (lo ve el telefono)
    }
}
