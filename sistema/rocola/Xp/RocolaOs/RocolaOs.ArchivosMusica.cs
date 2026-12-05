// ROCOLA OS (2-12-2026, la segunda obra de mejoras; peticion del dueno: «agregar musica desde una USB»; revisado y terminado el 4-12-2026 para el gestor nuevo,
// encargo AR): COPIAR MUSICA DE UNA MEMORIA USB A LA MUSICA DE LA
// ROCOLA, desde Ctrl+F3 -> Archivos -> una memoria USB -> «Copiar a la música de la rocola» (RocolaOs.ArchivosGestor.cs es el gestor; REVISION_MEJORAS_2026-12-02.md
// C-01; FASE11_navegador-archivos.md, el apartado del final). Hasta hoy, para meter canciones nuevas habia que arrancar Windows XP.
//
// DONDE VIVE LA MUSICA (lo averiguado): rocola-discos busca carpetas «musica» en cada disco y las apunta en /run/rocola-musica; el lanzador (usr/bin/rocola)
// las pone como lineas «dir=» en rocola_config.txt; el programa las junta con la «musica» de junto a sus datos (Form1.AllMusicRoots). El disco donde va
// instalado Rocola OS (el NTFS de Windows XP) lo monta el initramfs CON escritura en /rocola/disco; los demas discos (rocola-discos) y las USB, siempre
// de solo lectura. Asi que el destino es la primera raiz de musica de AllMusicRoots que cuelga de un montaje con «rw» (si ninguna, el mando sale en gris
// con el motivo). Si esa raiz es la del disco entero (un punto de montaje), se usa su carpeta «musica» (se crea) para no soltar artistas en la raiz de C:.
//
// LO QUE COPIA, Y NADA MAS: la musica que reconoce la biblioteca de XP (.mp3 y .wav), las caratulas (.jpg, .jpeg, .png y .bmp) y las letras (.lrc). Los
// videos no reciben soporte: no se copian. Nada oculto (los que empiezan por «.»: ._cancion.mp3 de un Mac, .Trashes...), ni carpetas del sistema, ni
// enlaces, ni archivos vacios.
//
// NUNCA SE BORRA NI SE PISA NADA DEL DISCO DE LA MUSICA: una carpeta que ya existe se JUNTA (se busca sin mirar mayusculas, como Windows); un archivo que
// ya esta (mismo nombre y mismo tamano) se salta; uno con el mismo nombre y otro tamano se copia como «nombre (2).mp3» (y si ese ya esta igual, se
// salta: repetir la copia no duplica). Cada archivo se escribe a «nombre.rocolaos.parte» y se renombra al acabar SIN pisar (File.Move sin reemplazar):
// un apagon no deja una cancion cortada con nombre bueno; lo unico que se borra es ese «.parte» propio (el que queda de una copia cortada, y al
// cancelar). Los nombres se limpian para NTFS (sin < > : " / \ | ? *, sin punto ni espacio al final, sin nombres reservados como CON o NUL, de hasta
// 120 letras: Windows XP no pasa de 260 en la ruta entera).
//
// LA COPIA va en un hilo de fondo (nice y, donde se puede, prioridad de disco baja), en trozos de 256 KB cediendo el procesador, con su progreso a la
// vista y un «Cancelar». Se para sola, sin romper nada y diciendolo, si se quita la USB, si el disco se llena (se deja 1 GB libre al empezar y 16 MB
// durante) o si falla todo seguido. Al acabar: fsync de cada archivo y un sync, para que el NTFS no quede marcado «sucio».
//
// PARA LAS PRUEBAS (solo existen en las pruebas; sin ellas el programa no las lee a otra cosa): ROCOLA_ARCHIVOS_MONTAJES (un archivo con el formato de
// /proc/mounts), ROCOLA_ARCHIVOS_MUSICA_LIBRE (los bytes que dice haber libres), ROCOLA_ARCHIVOS_MUSICA_LLENA (tras esos bytes escritos, el disco «se llena») y
// ROCOLA_ARCHIVOS_MUSICA_PAUSA (ms que se espera por trozo, para poder cancelar a la mitad).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    // UN ARCHIVO POR COPIAR
    internal sealed class RocolaOsMusicaItem
    {
        internal string Origen;    // la ruta en la USB
        internal string Rel;       // donde va, desde la carpeta de la musica, con «/» y ya limpio: «Los Bukis/Disco/01 Tema.mp3»
        internal long Tamano;
        internal int Tipo;         // 1 cancion, 2 caratula, 3 letra
    }
    // LO QUE SE VA A COPIAR (se arma en un hilo, antes de preguntar)
    internal sealed class RocolaOsMusicaPlan
    {
        internal List<RocolaOsMusicaItem> Items = new List<RocolaOsMusicaItem>();
        internal string UsbRaiz;          // la raiz de la USB (para saber si se quito)
        internal string Raiz;             // la carpeta de la musica de la rocola donde cae (ya resuelta)
        internal string Nombre;           // lo que se ve: la carpeta que se copia, o «Música de la USB»
        internal int Canciones, Otros, Ignorados, Enlaces;
        internal long Bytes;
        // despues de mirar lo que ya esta en el destino (Contra)
        internal int YaEstan, CancionesPorCopiar, OtrosPorCopiar;
        internal long BytesPorCopiar;
        internal bool Recortado;          // paso del tope de archivos
    }

    // LA LISTA DE UNA CARPETA DEL DESTINO (sin mirar mayusculas, como Windows): nombre -> tamano (>= 0 un archivo; -1 una carpeta; -2 un enlace u otra cosa)
    internal sealed class RocolaOsMusicaListado
    {
        internal readonly Dictionary<string, long> Tam = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        internal readonly Dictionary<string, string> Real = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        internal void Pon(string nombre, long tam) { Tam[nombre] = tam; Real[nombre] = nombre; }
    }

    internal static class RocolaOsMusicaUsb
    {
        internal const long Margen = 1L << 30;             // lo que queda libre al empezar (ademas de lo que pesa)
        internal const long MargenDurante = 16L << 20;     // y durante la copia, por archivo
        internal const int Trozo = 256 * 1024;
        internal const int LargoMax = 120;                 // letras por nombre de carpeta o archivo
        internal const int Niveles = 10;
        internal const int TopeArchivos = 100000;
        internal const string Parte = ".rocolaos.parte";
        // EL DIARIO DEL «.parte» (5-12-2026, revision del encargo AR): si la rocola se cierra o se va la luz a media copia, el «nombre.rocolaos.parte» se quedaba
        // en la musica para siempre. Antes de crear cada uno se apunta su ruta en un archivo chico de los datos (solo uno a la vez) y se olvida al acabar; al
        // arrancar, lo que diga se quita (solo un archivo que acabe en «.rocolaos.parte»; si el disco de la musica aun no esta, se espera al siguiente arranque).
        // Asi no hace falta recorrer toda la musica para buscarlos.
        internal static string Diario { get { return Path.Combine(Form1.CarpetaDatos, "rocola_musica_parte.txt"); } }
        [System.Runtime.InteropServices.DllImport("libc", EntryPoint = "sync")] private static extern void SyncLibc();
        // (revision 51, D1) el diario se escribe a un temporal con fsync y cambio de nombre (un apagon lo deja entero o como estaba, nunca vacio o cortado) y todo
        // lo que lo toca va bajo UN cerrojo: la limpieza del arranque solo lo borra si sigue diciendo lo mismo que ella leyo (una copia nueva pudo reescribirlo)
        private static readonly object cerrojoDiario = new object();
        internal static void ApuntaParte(string parte)
        {
            lock (cerrojoDiario)
            {
                try
                {
                    string d = Diario, t = d + ".tmp";
                    byte[] b = new UTF8Encoding(false).GetBytes(parte + "\n");
                    using (FileStream f = new FileStream(t, FileMode.Create, FileAccess.Write, FileShare.None, 4096)) { f.Write(b, 0, b.Length); f.Flush(true); }
                    File.Move(t, d, true);
                }
                catch { }
            }
        }
        internal static void OlvidaParte() { lock (cerrojoDiario) { try { File.Delete(Diario); } catch { } } }
        internal static void QuitaPartesViejasDeFondo(IList<string> raices)
        {
            string[] rs = raices == null ? new string[0] : new List<string>(raices).ToArray();
            Thread h = new Thread(delegate () { try { Thread.CurrentThread.Priority = ThreadPriority.BelowNormal; QuitaPartesViejas(rs); } catch { } });
            h.IsBackground = true; h.Name = "archivos-partes"; h.Start();
        }
        // (revision 51, D8) una ruta del diario solo vale si, ya normalizada (sin «..»), cuelga de una raiz de musica (tal cual o resuelta)
        internal static bool RutaDeParteValida(string r, IList<string> raices, out string completa)
        {
            completa = null;
            try
            {
                if (string.IsNullOrEmpty(r) || !r.EndsWith(Parte, StringComparison.Ordinal) || !Path.IsPathRooted(r)) return false;
                string f = Path.GetFullPath(r);
                if (!f.EndsWith(Parte, StringComparison.Ordinal) || f.Length == Parte.Length) return false;
                if (raices != null)
                    foreach (string ra in raices)
                    {
                        if (string.IsNullOrEmpty(ra)) continue;
                        string[] cand = { ra, RocolaOsArchivos.Real(ra) };
                        foreach (string c in cand)
                        {
                            if (string.IsNullOrEmpty(c)) continue;
                            string cc = Path.GetFullPath(c).TrimEnd('/');
                            if (cc.Length > 0 && f.StartsWith(cc + "/", StringComparison.Ordinal)) { completa = f; return true; }
                        }
                    }
            }
            catch { }
            return false;
        }
        private static readonly HashSet<string> avisadas = new HashSet<string>(StringComparer.Ordinal);
        internal static void QuitaPartesViejas(IList<string> raices)
        {
            try
            {
                string d = Diario;
                string texto;
                lock (cerrojoDiario)
                {
                    if (!File.Exists(d)) return;
                    texto = File.ReadAllText(d);
                }
                // la regla de la 49: nunca se escribe en un NTFS marcado «sin revisar» (un apagon lo dejo sucio): ni siquiera para borrar; el diario espera a un arranque limpio
                if (File.Exists(RocolaOs.Run("rocola-disco-revisar")))
                {
                    RocolaOs.Apunta(RocolaOsArchivos.Nombre, "el disco de la musica esta «sin revisar»: no se quita el «.parte» de una copia cortada hasta que se revise (queda anotado)");
                    return;
                }
                string[] ls = texto.Split('\n');
                bool todo = true, quito = false;
                for (int i = 0; i < ls.Length; i++)
                {
                    string r = ls[i].Trim();
                    if (r.Length == 0) continue;
                    string full;
                    if (!RutaDeParteValida(r, raices, out full))
                    {
                        todo = false;   // (una linea que no vale se deja: nunca se borra algo que no sea un «.parte» de la musica)
                        // (revision 52, R6) el aviso sale una vez por linea y sesion, no en cada llamada
                        bool nueva; lock (avisadas) nueva = avisadas.Add(r);
                        if (nueva) RocolaOs.Apunta(RocolaOsArchivos.Nombre, "el diario de «.parte» trae una linea que no vale (no acaba en «.rocolaos.parte» o no esta bajo una carpeta de musica): se deja: " + r);
                        continue;
                    }
                    string dir = Path.GetDirectoryName(full);
                    if (dir == null || !Directory.Exists(dir)) { todo = false; continue; }   // (el disco aun no esta: otro arranque)
                    try
                    {
                        bool habia = File.Exists(full); File.Delete(full);   // (File.Delete borra un enlace, no a donde apunta)
                        if (habia) quito = true;
                        if (habia) RocolaOs.Apunta(RocolaOsArchivos.Nombre, "quitado el «.parte» que dejo una copia cortada: " + Path.GetFileName(full));
                    }
                    catch { todo = false; }
                }
                if (quito) { try { SyncLibc(); } catch { } }   // (lo borrado va al disco: ntfs3 marca el NTFS «sucio» al borrar y lo limpia con un sync)
                if (todo)
                    lock (cerrojoDiario)
                    {
                        // solo si sigue diciendo lo mismo que se leyo: una copia nueva pudo apuntar otro «.parte» mientras tanto
                        if (File.Exists(d) && File.ReadAllText(d) == texto) File.Delete(d);
                    }
            }
            catch { }
        }
        // al cerrarse la rocola con una copia en marcha: se cancela (quita su «.parte») y se le da un momento para acabar
        internal static void ParaLaCopia()
        {
            RocolaOsMusicaCopia c = RocolaOsMusicaCopia.Actual;
            if (c == null || c.Termino) return;
            c.Cancela = true;
            for (int i = 0; i < 30 && !c.Termino; i++) Thread.Sleep(50);
        }

        // ------------------------------------------------------------------ los nombres
        private static readonly string[] reservados = { "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9", "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9" };
        // UN NOMBRE (de carpeta o de archivo) que NTFS y Windows XP aceptan: lo que no vale pasa a «_»; sin punto, espacio ni letras sueltas de un par al final
        internal static string Sanea(string n)
        {
            if (string.IsNullOrEmpty(n)) return "_";
            StringBuilder sb = new StringBuilder(n.Length);
            for (int i = 0; i < n.Length; i++)
            {
                char c = n[i];
                if (char.IsHighSurrogate(c) && i + 1 < n.Length && char.IsLowSurrogate(n[i + 1])) { sb.Append(c).Append(n[i + 1]); i++; continue; }
                if (char.IsSurrogate(c) || c < ' ' || c == (char)127 || "<>:\"/\\|?*".IndexOf(c) >= 0) sb.Append('_'); else sb.Append(c);
            }
            string s = sb.ToString().Trim(' ').TrimEnd('.', ' ');
            if (s.Length == 0) return "_";
            // el nombre reservado de Windows (con o sin extension): CON, con.txt, Nul.mp3
            int p = s.IndexOf('.'); string baseN = (p < 0 ? s : s.Substring(0, p)).TrimEnd(' ');
            foreach (string r in reservados) if (string.Equals(baseN, r, StringComparison.OrdinalIgnoreCase)) { s = "_" + s; break; }
            if (s.Length > LargoMax)
            {
                string ext = Path.GetExtension(s);
                if (ext.Length > 10 || ext.Length == s.Length) ext = "";
                int resto = LargoMax - ext.Length;
                if (resto > 0 && resto < s.Length - ext.Length && char.IsHighSurrogate(s[resto - 1])) resto--;
                s = s.Substring(0, resto).TrimEnd(' ', '.') + ext;
                if (s.Length == 0) s = "_";
            }
            return s;
        }
        // «cancion.mp3» -> «cancion (2).mp3»
        internal static string ConNumero(string nombre, int n)
        {
            string ext = Path.GetExtension(nombre);
            if (ext.Length == nombre.Length) ext = "";
            return nombre.Substring(0, nombre.Length - ext.Length) + " (" + n.ToString(CultureInfo.InvariantCulture) + ")" + ext;
        }
        // EL NOMBRE CON QUE QUEDA UN ARCHIVO EN UNA CARPETA: «existentes» (sin mirar mayusculas) dice lo que hay. Libre: ese nombre; ya esta (mismo nombre y
        // tamano; yaEsta = true): el que ya esta; mismo nombre y otro tamano: «(2)», «(3)»...; sin nombre libre en 99 intentos: null
        internal static string NombreLibre(IDictionary<string, long> existentes, string nombre, long tam, out bool yaEsta)
        {
            yaEsta = false;
            for (int n = 1; n <= 99; n++)
            {
                string c = n == 1 ? nombre : ConNumero(nombre, n);
                long t;
                if (!existentes.TryGetValue(c, out t)) return c;
                if (t == tam && t >= 0) { yaEsta = true; return c; }
            }
            return null;
        }
        // 1 cancion, 2 caratula, 3 letra, 0 nada de eso
        internal static int Tipo(string nombre)
        {
            string e = Path.GetExtension(nombre).ToLowerInvariant();
            if (e == ".mp3" || e == ".wav") return 1;
            if (e == ".jpg" || e == ".jpeg" || e == ".png" || e == ".bmp") return 2;
            if (e == ".lrc") return 3;
            return 0;
        }
        private static readonly string[] delSistema = { "system volume information", "$recycle.bin", "recycler", "found.000", "lost+found", "windows", "program files", "program files (x86)", "perflogs", "msocache" };
        internal static bool EsDelSistema(string carpeta)
        {
            foreach (string s in delSistema) if (string.Equals(carpeta, s, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        // ------------------------------------------------------------------ armar lo que se copia (en un hilo)
        // elegida: una carpeta de la USB (con todo lo de dentro, con su forma) o una cancion sola (cae en una carpeta con el nombre de la que la tenia)
        internal static RocolaOsMusicaPlan ArmaPlan(RocolaOsRaiz usb, string elegida, bool esCarpeta, string raizDestino, out string error)
        {
            error = null;
            if (usb == null || usb.Tipo != RocolaOsArchivos.TUsb || !RocolaOsArchivos.Dentro(usb.Ruta, elegida)) { error = "Eso no es de la memoria USB."; return null; }
            RocolaOsMusicaPlan p = new RocolaOsMusicaPlan { UsbRaiz = usb.Ruta, Raiz = raizDestino };
            string real = RocolaOsArchivos.Real(elegida);
            if (real == null) { error = "No se puede leer."; return null; }
            try
            {
                if (esCarpeta)
                {
                    if (real.TrimEnd('/') == usb.Ruta.TrimEnd('/')) { error = "Elige una carpeta de la memoria, no la memoria entera."; return null; }
                    string n = Sanea(Path.GetFileName(real.TrimEnd('/')));
                    p.Nombre = n;
                    Camina(real, n, p, 1);
                }
                else
                {
                    string dir = Path.GetDirectoryName(real);
                    string n = dir == null || dir.TrimEnd('/') == usb.Ruta.TrimEnd('/') ? "Música de la USB" : Sanea(Path.GetFileName(dir.TrimEnd('/')));
                    p.Nombre = n;
                    string nom = Path.GetFileName(real); int t = Tipo(nom);
                    long tam = new FileInfo(real).Length;
                    if (t == 0 || tam <= 0 || nom.StartsWith(".", StringComparison.Ordinal) || !RocolaOsArchivos.EsArchivoNormal(real)) p.Ignorados++;
                    else Agrega(p, real, n + "/" + Sanea(nom), tam, t);
                }
            }
            catch (Exception ex) { error = "No se pudo leer la memoria: " + ex.Message; return null; }
            return p;
        }
        // varias canciones MARCADAS (con casillas, en la vista de lista de una carpeta de la USB): todas caen en una carpeta con el nombre de la que las tenia
        // (como una cancion sola); «Música de la USB» si estaban en la raiz de la memoria. (AR, 4-12-2026)
        internal static RocolaOsMusicaPlan ArmaPlanMarcadas(RocolaOsRaiz usb, IList<string> archivos, string raizDestino, out string error)
        {
            error = null;
            if (usb == null || usb.Tipo != RocolaOsArchivos.TUsb) { error = "Eso no es de la memoria USB."; return null; }
            RocolaOsMusicaPlan p = new RocolaOsMusicaPlan { UsbRaiz = usb.Ruta, Raiz = raizDestino };
            try
            {
                foreach (string a in archivos)
                {
                    if (!RocolaOsArchivos.Dentro(usb.Ruta, a)) { p.Ignorados++; continue; }
                    string real = RocolaOsArchivos.Real(a);
                    if (real == null) { p.Ignorados++; continue; }
                    string dir = Path.GetDirectoryName(real);
                    string n = dir == null || dir.TrimEnd('/') == usb.Ruta.TrimEnd('/') ? "Música de la USB" : Sanea(Path.GetFileName(dir.TrimEnd('/')));
                    if (p.Nombre == null) p.Nombre = n;
                    string nom = Path.GetFileName(real); int t = Tipo(nom);
                    if (RocolaOsArchivos.EsEnlace(a)) { p.Enlaces++; continue; }
                    long tam = new FileInfo(real).Length;
                    if (t == 0 || tam <= 0 || nom.StartsWith(".", StringComparison.Ordinal) || !RocolaOsArchivos.EsArchivoNormal(real)) { p.Ignorados++; continue; }
                    Agrega(p, real, n + "/" + Sanea(nom), tam, t);
                }
                if (p.Nombre == null) p.Nombre = "Música de la USB";
            }
            catch (Exception ex) { error = "No se pudo leer la memoria: " + ex.Message; return null; }
            return p;
        }
        private static void Agrega(RocolaOsMusicaPlan p, string origen, string rel, long tam, int tipo)
        {
            if (p.Items.Count >= TopeArchivos) { p.Recortado = true; return; }
            p.Items.Add(new RocolaOsMusicaItem { Origen = origen, Rel = rel, Tamano = tam, Tipo = tipo });
            p.Bytes += tam;
            if (tipo == 1) p.Canciones++; else p.Otros++;
        }
        private static void Camina(string dir, string rel, RocolaOsMusicaPlan p, int nivel)
        {
            string[] es;
            try { es = Directory.GetFileSystemEntries(dir); } catch { return; }   // (una carpeta que no se lee se salta)
            Array.Sort(es, StringComparer.OrdinalIgnoreCase);
            foreach (string e in es)
            {
                string nom = Path.GetFileName(e);
                if (nom.Length == 0) continue;
                if (nom[0] == '.') { p.Ignorados++; continue; }
                try
                {
                    if (RocolaOsArchivos.EsEnlace(e)) { p.Enlaces++; continue; }   // (un enlace puede salir de la USB o dar vueltas: no se sigue)
                    if (Directory.Exists(e))
                    {
                        if (EsDelSistema(nom) || nivel >= Niveles) { p.Ignorados++; continue; }
                        Camina(e, rel + "/" + Sanea(nom), p, nivel + 1);
                        continue;
                    }
                    int t = Tipo(nom);
                    if (t == 0 || !RocolaOsArchivos.EsArchivoNormal(e)) { p.Ignorados++; continue; }
                    long tam = new FileInfo(e).Length;
                    if (tam <= 0) { p.Ignorados++; continue; }
                    Agrega(p, e, rel + "/" + Sanea(nom), tam, t);
                }
                catch { p.Ignorados++; }
            }
        }

        // ------------------------------------------------------------------ mirar el destino
        // la lista de una carpeta del destino
        internal static RocolaOsMusicaListado Lista(string dir)
        {
            RocolaOsMusicaListado l = new RocolaOsMusicaListado();
            try
            {
                foreach (string e in Directory.EnumerateFileSystemEntries(dir))
                {
                    string n = Path.GetFileName(e);
                    long t = -2;
                    try
                    {
                        if (RocolaOsArchivos.EsEnlace(e)) t = -2;
                        else if (Directory.Exists(e)) t = -1;
                        else if (RocolaOsArchivos.EsArchivoNormal(e)) t = new FileInfo(e).Length;
                    }
                    catch { }
                    l.Pon(n, t);
                }
            }
            catch { }
            return l;
        }
        // Va por las carpetas del destino de una en una, sin mirar mayusculas. crear = false: solo mira (null si alguna aun no existe, o hay algo que
        // no es carpeta con ese nombre: error dice cual). crear = true: las que faltan las crea.
        internal sealed class Caminante
        {
            private readonly string raiz;
            private readonly bool crear;
            private readonly Dictionary<string, RocolaOsMusicaListado> listas = new Dictionary<string, RocolaOsMusicaListado>(StringComparer.Ordinal);
            private readonly Dictionary<string, string> dirs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            internal Caminante(string raiz, bool crear) { this.raiz = raiz; this.crear = crear; }
            internal RocolaOsMusicaListado De(string abs)
            {
                RocolaOsMusicaListado l;
                if (!listas.TryGetValue(abs, out l)) { l = Lista(abs); listas[abs] = l; }
                return l;
            }
            // la carpeta (absoluta) de una ruta relativa de carpetas con «/»; null si no esta (y no se crea)
            internal string Carpeta(string relDir, out string error)
            {
                error = null;
                if (dirs.TryGetValue(relDir, out string ya)) return ya;
                string cur = raiz;
                string[] cs = relDir.Length == 0 ? new string[0] : relDir.Split('/');
                string acumulada = "";
                foreach (string c in cs)
                {
                    acumulada = acumulada.Length == 0 ? c : acumulada + "/" + c;
                    string conocida;
                    if (dirs.TryGetValue(acumulada, out conocida)) { cur = conocida; continue; }
                    RocolaOsMusicaListado l = De(cur);
                    long t;
                    if (l.Tam.TryGetValue(c, out t))
                    {
                        if (t != -1) { error = "En la música ya hay " + (t == -2 ? "un enlace" : "un archivo") + " que se llama «" + l.Real[c] + "»."; return null; }
                        cur = Path.Combine(cur, l.Real[c]);
                    }
                    else
                    {
                        if (!crear) return null;
                        string nueva = Path.Combine(cur, c);
                        try { Directory.CreateDirectory(nueva); }
                        catch (Exception ex) { error = "No se pudo crear la carpeta «" + c + "»: " + ex.Message; return null; }
                        l.Pon(c, -1);
                        cur = nueva;
                    }
                    dirs[acumulada] = cur;
                }
                dirs[relDir] = cur;
                return cur;
            }
        }
        // LO QUE YA ESTA EN EL DESTINO: cuenta lo que ya esta y lo que falta copiar
        internal static void Contra(RocolaOsMusicaPlan p)
        {
            Caminante c = new Caminante(p.Raiz, false);
            p.YaEstan = 0; p.CancionesPorCopiar = 0; p.OtrosPorCopiar = 0; p.BytesPorCopiar = 0;
            foreach (RocolaOsMusicaItem it in p.Items)
            {
                string err;
                int cut = it.Rel.LastIndexOf('/');
                string relDir = cut < 0 ? "" : it.Rel.Substring(0, cut), nombre = it.Rel.Substring(cut + 1);
                string dir = c.Carpeta(relDir, out err);
                bool ya = false;
                if (dir != null) { string n = NombreLibre(c.De(dir).Tam, nombre, it.Tamano, out ya); if (n == null) ya = false; }
                if (ya) { if (it.Tipo == 1) p.YaEstan++; continue; }
                if (it.Tipo == 1) p.CancionesPorCopiar++; else p.OtrosPorCopiar++;
                p.BytesPorCopiar += it.Tamano;
            }
        }

        // ------------------------------------------------------------------ DONDE SE COPIA
        // los montajes (como /proc/mounts); la prueba pone otro archivo
        internal static string[] Montajes()
        {
            try
            {
                string f = Environment.GetEnvironmentVariable("ROCOLA_ARCHIVOS_MONTAJES");
                return File.ReadAllLines(string.IsNullOrEmpty(f) ? "/proc/mounts" : f);
            }
            catch { return new string[0]; }
        }
        // el montaje al que pertenece una ruta (el de punto mas largo): su punto y si es de escritura; sin datos de montajes, se supone que si
        internal static bool EscribibleEn(string ruta, string[] montajes, out string punto)
        {
            punto = null; bool rw = true; int largo = -1;
            foreach (string ln in montajes)
            {
                string[] c = ln.Split(' ');
                if (c.Length < 4) continue;
                string m = c[1].Replace("\\040", " ").Replace("\\011", "\t");
                string mm = m.TrimEnd('/');
                bool cuelga = m == "/" || ruta == mm || ruta.StartsWith(mm + "/", StringComparison.Ordinal);
                if (!cuelga || m.Length < largo) continue;
                largo = m.Length; punto = m;
                bool ro = false, w = false;
                foreach (string o in c[3].Split(',')) { if (o == "ro") ro = true; else if (o == "rw") w = true; }
                rw = w && !ro;
            }
            return rw;
        }
        // EL DESTINO: la primera raiz de musica (en el orden en que la rocola las usa) que esta en un disco con escritura. Sin ninguna: null y el motivo.
        internal static string Destino(IList<string> raices, string[] montajes, out string motivo)
        {
            motivo = null;
            bool hubo = false;
            foreach (string r in raices)
            {
                string real = RocolaOsArchivos.Real(r);
                if (real == null) continue;
                hubo = true;
                string punto;
                if (!EscribibleEn(real, montajes, out punto)) continue;
                // la raiz de un disco entero: su carpeta «musica»
                if (punto != null && real.TrimEnd('/') == punto.TrimEnd('/')) return Path.Combine(real, CarpetaMusica(real));
                return real;
            }
            motivo = hubo ? "La música de la rocola está en un disco de solo lectura: ahí no se puede copiar."
                : "La rocola no tiene ninguna carpeta de música a la vista: pon una en Windows XP (Ctrl+F2).";
            return null;
        }
        // (revision 51, D7) «musica» de un disco entero: la que ya haya sin mirar mayusculas («Musica», «MUSICA»: en NTFS serian gemelas); si no, «musica»
        internal static string CarpetaMusica(string raiz)
        {
            try { foreach (string d in Directory.EnumerateDirectories(raiz)) { string n = Path.GetFileName(d); if (string.Equals(n, "musica", StringComparison.OrdinalIgnoreCase)) return n; } } catch { }
            return "musica";
        }
        // LA RAIZ QUE ENSENA EL LUGAR «Música de la rocola» (solo para mirar; AR, 4-12-2026): la misma donde se copiaria; si ninguna se puede escribir, la primera
        // que haya (para ver que hay); sin ninguna, null. Resuelta (realpath).
        internal static string RaizParaMirar(IList<string> raices, string[] montajes)
        {
            string motivo;
            string d = Destino(raices, montajes, out motivo);
            if (d != null && Directory.Exists(d)) return RocolaOsArchivos.Real(d);
            foreach (string r in raices) { string real = RocolaOsArchivos.Real(r); if (real != null && Directory.Exists(real)) return real; }
            return null;
        }
        internal const string MotivoSinRevisar = "El disco de la rocola quedó «sin revisar» (se apagó de golpe). Para copiarle música, prende la rocola en Windows XP (ESC al prender), deja que lo revise y no toques ningún botón mientras tanto.";
        internal static long Libre(string dir)
        {
            try { string f = Environment.GetEnvironmentVariable("ROCOLA_ARCHIVOS_MUSICA_LIBRE"); long v; if (!string.IsNullOrEmpty(f) && long.TryParse(f, NumberStyles.None, CultureInfo.InvariantCulture, out v)) return v; } catch { }
            // (la carpeta puede no existir aun: se mide la primera que si)
            string d = dir; while (!string.IsNullOrEmpty(d) && !Directory.Exists(d)) d = Path.GetDirectoryName(d);
            return RocolaOsArchivos.Libre(string.IsNullOrEmpty(d) ? dir : d);
        }
        // ¿la memoria sigue ahi? (quitada, su carpeta de montaje contesta con error o no esta)
        internal static bool UsbVive(string raiz)
        {
            try { using (IEnumerator<string> e = Directory.EnumerateFileSystemEntries(raiz).GetEnumerator()) { e.MoveNext(); } return true; }
            catch { return false; }
        }
        internal static string Texto(int n, string uno, string varios) { return n.ToString(CultureInfo.InvariantCulture) + " " + (n == 1 ? uno : varios); }
    }

    // ============================================================================ LA COPIA
    internal sealed class RocolaOsMusicaCopia
    {
        // La ultima copia (corriendo o ya acabada) y si hay musica copiada que la biblioteca aun no ha visto
        internal static volatile RocolaOsMusicaCopia Actual;
        internal static volatile bool PorEscanear;

        internal readonly RocolaOsMusicaPlan Plan;
        private long bytesHechos;
        private int cancionesListas, archivosListos;
        internal volatile bool Cancela, Termino, SeVio;
        internal volatile string Parada, Resumen, ActualNombre;
        internal int Copiadas, OtrosCopiados, YaEstaban, Syncs;
        internal readonly List<string> Fallos = new List<string>();
        internal Action<RocolaOsMusicaCopia> PruebaTrozo;   // (solo las pruebas: se llama tras escribir cada trozo; en ellas los hilos de fondo no pueden usar RocolaOs, la orden corre dentro del inicializador del modulo)
        internal bool Cancelada;
        private readonly long inicioMs = Environment.TickCount64;
        private long finMs;
        private Thread hilo;
        private long bytesSinSync, ultimoSyncMs = Environment.TickCount64;   // (revision 51, D3) un sync cada ~64 MB o ~5 s dentro del hilo de la copia

        internal RocolaOsMusicaCopia(RocolaOsMusicaPlan plan) { Plan = plan; }
        internal long BytesHechos { get { return Interlocked.Read(ref bytesHechos); } }
        internal int CancionesListas { get { return Volatile.Read(ref cancionesListas); } }
        internal bool Corriendo { get { return !Termino; } }

        internal void Empieza()
        {
            Actual = this;
            hilo = RocolaOs.Hilo("archivos-musica", delegate { Corre(); });
        }
        internal void Espera() { Thread t = hilo; if (t != null) t.Join(); }

        // «Copiando canción 12 de 310 · 45 MB de 1,4 GB · faltan unos 3 min»
        internal string TextoProgreso()
        {
            long hechos = BytesHechos, total = Math.Max(1, Plan.BytesPorCopiar);
            string s = "Copiando " + (Plan.CancionesPorCopiar > 0 ? "canción " + Math.Min(CancionesListas + 1, Plan.CancionesPorCopiar) + " de " + Plan.CancionesPorCopiar + " · " : "")
                + RocolaOsArchivos.Medida(Math.Min(hechos, total)) + " de " + RocolaOsArchivos.Medida(total);
            long ms = Environment.TickCount64 - inicioMs;
            if (ms > 3000 && hechos > (1 << 20) && hechos < total)
            {
                double seg = (total - hechos) / (hechos / (ms / 1000.0));
                s += " · faltan " + (seg < 60 ? "menos de 1 min" : "unos " + Math.Max(1, (int)Math.Round(seg / 60)).ToString(CultureInfo.InvariantCulture) + " min");
            }
            string a = ActualNombre;
            return s + (Cancela ? " · cancelando..." : a != null ? "\n" + a : "");
        }
        internal double Fraccion { get { return Math.Max(0.0, Math.Min(1.0, BytesHechos / (double)Math.Max(1, Plan.BytesPorCopiar))); } }

        [DllImport("libc", EntryPoint = "syscall")] private static extern long Llamada3(long numero, long a, long b, long c);
        [DllImport("libc", EntryPoint = "sync")] private static extern void Sync();

        // EL TRABAJO (en su hilo; las pruebas lo llaman directo): copia, resume, apunta y avisa a la pantalla
        internal void Corre()
        {
            try
            {
                // (prioridad de disco baja: «mejor esfuerzo», la mas baja; solo x86-64, el numero de la llamada es el de ahi; si no se puede, no pasa nada)
                try { if (RuntimeInformation.ProcessArchitecture == Architecture.X64) Llamada3(251, 1, 0, (2L << 13) | 7); } catch { }
                Copia();
            }
            catch (Exception ex) { Parada = "Falló algo inesperado: " + ex.Message; RocolaOs.Falla(RocolaOsArchivos.Nombre, "copiar musica", ex); }
            finally
            {
                try { Sync(); } catch { }   // (que quede escrito en el disco de verdad: ntfs3 marca el NTFS «sucio» al escribir y lo limpia con un sync)
                finMs = Environment.TickCount64;
                Resumen = ArmaResumen();
                if (Copiadas + OtrosCopiados > 0) PorEscanear = true;
                RocolaOs.Apunta(RocolaOsArchivos.Nombre, "musica copiada de la USB a «" + Plan.Nombre + "»: " + Copiadas + " canciones y " + OtrosCopiados + " de caratulas o letras ("
                    + RocolaOsArchivos.Medida(BytesHechos) + "), " + YaEstaban + " ya estaban, " + Fallos.Count + " fallos" + (Cancelada ? ", cancelada" : "") + (Parada != null ? ", se paro: " + Parada : ""));
                Termino = true;
                try { RocolaOs.Encarga("archivos-musica-fin", delegate { Form1 f = RocolaOs.LaRocola; if (f != null) f.RocolaOsMusicaAlTerminar(); }); } catch { }
            }
        }

        private void Copia()
        {
            RocolaOsMusicaUsb.Caminante cam = new RocolaOsMusicaUsb.Caminante(Plan.Raiz, true);
            try { Directory.CreateDirectory(Plan.Raiz); } catch (Exception ex) { Parada = "No se pudo crear la carpeta de la música: " + ex.Message; return; }
            string pausaTxt = Environment.GetEnvironmentVariable("ROCOLA_ARCHIVOS_MUSICA_PAUSA"); int pausa = 0; int.TryParse(pausaTxt, NumberStyles.None, CultureInfo.InvariantCulture, out pausa);
            string llenaTxt = Environment.GetEnvironmentVariable("ROCOLA_ARCHIVOS_MUSICA_LLENA"); long llena = -1; long.TryParse(llenaTxt, NumberStyles.None, CultureInfo.InvariantCulture, out llena); if (string.IsNullOrEmpty(llenaTxt)) llena = -1;
            int seguidos = 0;
            byte[] buf = new byte[RocolaOsMusicaUsb.Trozo];
            foreach (RocolaOsMusicaItem it in Plan.Items)
            {
                if (Cancela) { Cancelada = true; return; }
                string nombre0 = it.Rel.Substring(it.Rel.LastIndexOf('/') + 1);
                ActualNombre = nombre0;
                // el sitio, antes de crear nada (para no dejar carpetas vacias si ya no cabe)
                long libre = RocolaOsMusicaUsb.Libre(Plan.Raiz);
                if (libre >= 0 && libre < it.Tamano + RocolaOsMusicaUsb.MargenDurante) { Parada = "El disco de la música se está llenando (quedan " + RocolaOsArchivos.Medida(libre) + ")."; return; }
                string err;
                int cut = it.Rel.LastIndexOf('/');
                string dir = cam.Carpeta(it.Rel.Substring(0, cut), out err);
                if (dir == null) { Falla(nombre0, err ?? "no se pudo crear su carpeta"); if (++seguidos >= 8) { Parada = "Fallaron ocho seguidas."; return; } continue; }
                RocolaOsMusicaListado lista = cam.De(dir);
                bool ya;
                string nombre = RocolaOsMusicaUsb.NombreLibre(lista.Tam, nombre0, it.Tamano, out ya);
                if (nombre == null) { Falla(nombre0, "ya hay demasiadas con ese nombre"); continue; }
                if (ya) { YaEstaban += it.Tipo == 1 ? 1 : 0; if (it.Tipo == 1) Interlocked.Increment(ref cancionesListas); seguidos = 0; continue; }
                string final = Path.Combine(dir, nombre), parte = final + RocolaOsMusicaUsb.Parte;
                RocolaOsMusicaUsb.ApuntaParte(parte);
                int fin = EscribeUno(it, final, parte, buf, pausa, llena, out string motivo);
                RocolaOsMusicaUsb.OlvidaParte();
                if (fin == 0)
                {
                    lista.Pon(nombre, it.Tamano);
                    if (it.Tipo == 1) { Copiadas++; Interlocked.Increment(ref cancionesListas); } else OtrosCopiados++;
                    Interlocked.Increment(ref archivosListos);
                    seguidos = 0;
                }
                else if (fin == 1) { Cancelada = true; return; }                       // cancelada a medias: el .parte ya se quito
                else if (fin == 3) { Parada = motivo; return; }                        // la USB o el disco: se para
                else if (fin == 4) { YaEstaban += it.Tipo == 1 ? 1 : 0; seguidos = 0; }  // alguien lo puso mientras tanto: no se pisa
                else
                {
                    Falla(nombre0, motivo);
                    if (++seguidos >= 8) { Parada = "Fallaron ocho seguidas."; return; }
                }
            }
        }
        private void Falla(string nombre, string motivo) { lock (Fallos) Fallos.Add("«" + nombre + "» (" + motivo + ")"); }

        // 0 bien, 1 cancelada, 2 fallo de este archivo (motivo), 3 hay que parar (motivo), 4 ya estaba (apareció mientras tanto)
        private int EscribeUno(RocolaOsMusicaItem it, string final, string parte, byte[] buf, int pausa, long llena, out string motivo)
        {
            motivo = null;
            bool escribiendo = false;
            long escrito = 0;
            try
            {
                using (FileStream src = new FileStream(it.Origen, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1 << 16, FileOptions.SequentialScan))
                using (FileStream dst = AbreParte(parte))
                {
                    while (true)
                    {
                        if (Cancela) { dst.Dispose(); QuitaParte(parte); return 1; }
                        escribiendo = false;
                        int n = src.Read(buf, 0, buf.Length);
                        if (n <= 0) break;
                        escribiendo = true;
                        if (llena >= 0 && BytesHechos + n > llena) throw new IOException("No space left on device");
                        dst.Write(buf, 0, n);
                        escrito += n;
                        Interlocked.Add(ref bytesHechos, n);
                        bytesSinSync += n;
                        if (bytesSinSync >= (64L << 20) || Environment.TickCount64 - ultimoSyncMs >= 5000)
                        {
                            // (el NTFS marcado «sucio» dura lo que tarde el siguiente sync: en una copia larga, minutos; asi, como mucho unos segundos)
                            try { dst.Flush(true); Sync(); } catch { }
                            bytesSinSync = 0; ultimoSyncMs = Environment.TickCount64; Syncs++;
                        }
                        if (PruebaTrozo != null) PruebaTrozo(this);
                        if (pausa > 0) Thread.Sleep(pausa); else Thread.Sleep(1);   // (cediendo: la musica que suena y la pantalla primero)
                    }
                    escribiendo = true;
                    dst.Flush(true);
                }
                if (new FileInfo(parte).Length != escrito) { QuitaParte(parte); motivo = "quedó incompleto"; return 2; }
                try { File.Move(parte, final, false); }
                catch (IOException) when (File.Exists(final)) { QuitaParte(parte); return 4; }
                return 0;
            }
            catch (Exception ex)
            {
                QuitaParte(parte);
                if (!RocolaOsMusicaUsb.UsbVive(Plan.UsbRaiz)) { motivo = "La memoria USB se quitó o dejó de leerse."; return 3; }
                if (escribiendo)
                {
                    long libre = RocolaOsMusicaUsb.Libre(Path.GetDirectoryName(final));
                    if (ex.Message.IndexOf("No space", StringComparison.OrdinalIgnoreCase) >= 0 || (libre >= 0 && libre < 4L << 20)) { motivo = "El disco de la música se llenó."; return 3; }
                    motivo = "no se pudo escribir: " + ex.Message; return 2;
                }
                motivo = "no se pudo leer: " + ex.Message; return 2;
            }
        }
        // el «.parte» es siempre NUEVO (4-12-2026, revision del parche a medias: con FileMode.Create un «.parte» que fuera un enlace habria escrito a traves de el): el que
        // haya de una copia cortada se quita antes (File.Delete borra el enlace, no a donde apunta) y se crea con CreateNew
        private static FileStream AbreParte(string parte)
        {
            try { File.Delete(parte); } catch { }
            return new FileStream(parte, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1 << 16);
        }
        private static void QuitaParte(string parte) { try { File.Delete(parte); } catch { } }

        internal string ArmaResumen()
        {
            StringBuilder sb = new StringBuilder();
            if (Cancelada) sb.Append("Cancelada. ");
            if (Copiadas == 0 && OtrosCopiados == 0 && YaEstaban == 0 && Fallos.Count == 0 && Parada == null && !Cancelada) sb.Append("No había nada que copiar.");
            else
            {
                sb.Append(Copiadas == 1 ? "Copiada 1 canción" : "Copiadas " + Copiadas.ToString(CultureInfo.InvariantCulture) + " canciones");
                if (OtrosCopiados > 0) sb.Append(" (y ").Append(RocolaOsMusicaUsb.Texto(OtrosCopiados, "carátula o letra", "carátulas y letras")).Append(')');
                sb.Append('.');
                if (YaEstaban > 0) sb.Append(' ').Append(YaEstaban == 1 ? "1 ya estaba." : YaEstaban.ToString(CultureInfo.InvariantCulture) + " ya estaban.");
            }
            if (Parada != null) sb.Append(" Se paró: ").Append(Parada.TrimEnd('.')).Append('.');
            lock (Fallos)
                if (Fallos.Count > 0)
                {
                    sb.Append(" No se pudo copiar ").Append(Fallos.Count == 1 ? "1" : Fallos.Count.ToString(CultureInfo.InvariantCulture)).Append(": ");
                    for (int i = 0; i < Fallos.Count && i < 3; i++) sb.Append(i > 0 ? ", " : "").Append(Fallos[i]);
                    if (Fallos.Count > 3) sb.Append(" y ").Append(Fallos.Count - 3).Append(" más");
                    sb.Append('.');
                }
            return sb.ToString();
        }
    }

    // LA BARRA DE LO QUE LLEVA LA COPIA (una pieza de 10 px bajo los botones; sin copia en marcha no pinta nada)
    internal sealed class RocolaOsBarraCopia : IPieza
    {
        private readonly CajaPieza caja;
        CajaPieza IPieza.Caja { get { return caja; } }
        internal Color Acento = Color.FromArgb(150, 190, 255);
        private int pintada = -2;
        internal RocolaOsBarraCopia() { caja = new CajaPieza(this, 0, 0); caja.RepintaConMedida = true; caja.Transparente = true; caja.BackColor = Color.Transparent; }
        // lo que pinta ahora: -1 nada (sin copia), 0 a 1000 la parte hecha
        private static int Ahora()
        {
            RocolaOsMusicaCopia c = RocolaOsMusicaCopia.Actual;
            return c != null && c.Corriendo ? (int)Math.Round(c.Fraccion * 1000) : -1;
        }
        internal void Mira() { int a = Ahora(); if (a != pintada) caja.Invalidate(); }
        void IPieza.PintaContenido(SKCanvas g)
        {
            pintada = Ahora();
            if (pintada < 0) return;
            Rectangle b = caja.Bounds; int w = b.Width, h = b.Height;
            RocolaOsPinta.Caja(g, new Rectangle(0, 0, w - 1, h - 1), Color.FromArgb(22, 28, 56), Color.FromArgb(46, 58, 104), 1f);
            int ancho = (int)((w - 4) * (pintada / 1000.0));
            if (ancho > 0) PinturaXp.Rellena(g, new Rectangle(2, 2, ancho, h - 4), Acento);
        }
    }

    public partial class Form1
    {
        // EL DESTINO DE HOY y por que no se puede, si no se puede (null = se puede)
        internal string RocolaOsMusicaDestino(out string destino) { return RocolaOsMusicaDestinoDe(AllMusicRoots(), out destino); }
        // (revision 51, D5) lo mismo con las raices ya a la mano: el gestor lo mira en un hilo de fondo (AllMusicRoots se pide en la pantalla)
        internal string RocolaOsMusicaDestinoDe(IList<string> raices, out string destino)
        {
            destino = null;
            try { if (File.Exists(RocolaOs.Run("rocola-disco-revisar"))) return RocolaOsMusicaUsb.MotivoSinRevisar; } catch { }
            string motivo;
            destino = RocolaOsMusicaUsb.Destino(raices, RocolaOsMusicaUsb.Montajes(), out motivo);
            return destino == null ? motivo : null;
        }

        // LA BIBLIOTECA AL DIA: lo copiado entra en la pared leyendo las carpetas otra vez (lo de F5 y de Ctrl+F2: la firma de las carpetas cambio, asi que
        // no hace falta borrar el cache). Con la ventana de ajustes abierta no (se hace al cerrarla); si no esta libre la rocola (musica, cola, creditos o
        // botones hace poco) tampoco: se espera. Se llama cada segundo desde el latido de la funcion «archivos», al cerrar la ventana y al acabar la copia.
        internal void RocolaOsMusicaLatido()
        {
            if (!RocolaOsMusicaCopia.PorEscanear || IsDisposed || Disposing || startupClosing) return;
            if (ajustesAbiertos) return;
            if (!RocolaOsLibre()) return;
            RocolaOsMusicaEscanea("rocola libre");
        }
        internal void RocolaOsMusicaEscanea(string cuando)
        {
            if (!RocolaOsMusicaCopia.PorEscanear || IsDisposed || Disposing || startupClosing) return;
            if (scanner != null && scanner.IsBusy) return;   // (otra lectura en curso: se vuelve a mirar)
            RocolaOsMusicaCopia.PorEscanear = false;
            RocolaOs.Apunta(RocolaOsArchivos.Nombre, "biblioteca al dia con la musica copiada (" + cuando + ")");
            ShowToast("Música nueva: buscando canciones...");
            LoadMusicFolder();
        }
    }
}
