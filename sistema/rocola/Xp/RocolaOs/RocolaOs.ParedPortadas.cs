// LAS PORTADAS DE LA PARED, A LA MANO (Rocola OS, la pared con el catalogo; peticion del dueno del 27-11-2026: la pared de Spotify se quito el 22-11
// porque «cargan muy lento las caratulas»; al devolverla, «un disco del catalogo solo entra en la pared cuando su portada ya esta a la mano»).
//
// A LA MANO quiere decir una de dos cosas:
//   1. EL PAQUETE: la compilacion del catalogo (sistema/catalogo/arma_portadas.py, en .github/workflows/rocola-catalogo.yml) baja de antemano las
//      miniaturas del Cover Art Archive de los discos que van a la pared, empezando por los de los artistas mas famosos (unos 60 000, 600-900 MB),
//      y las publica junto al catalogo en la version «catalogo» de GitHub, en PARTES de unos 150 MB (el limite de GitHub es por archivo y por
//      publicacion): rocola_portadas.txt (el manifiesto: sha256 y bytes de cada parte) y rocola_portadas_NN.pak. La rocola las baja UNA VEZ, sin
//      llave y comprobadas por tamano y sha256 como el catalogo, al DISCO de la musica (ROCOLA_IA_DATOS/../catalogo/portadas-pack: nunca a los
//      512 MB de datos) y lee de ahi. Cada parte es independiente, asi que la que ya esta sirve aunque falten otras.
//   2. LA CACHE: una portada que ya se habia bajado (portadas/MBID.jpg junto al catalogo; sale del paquete al verse o del relleno de abajo).
// RocolaOsPgPortadas.ALaMano(mbid) lo dice y RocolaOsPgArma (RocolaOs.ParedGeneros.cs) solo mete en una letra los discos del catalogo que la
// tengan: nunca una casilla vacia esperando a la red.
//
// EL RELLENO: lo que el paquete no trae (o antes de que llegue) se baja de fondo, poco a poco (2 hilos con nice 19, con un tope por sesion; las
// primeras de cada letra, que son las de los artistas mas famosos) para que entre en la pared la proxima vez que se arme la letra (sube
// ManoSig y la pared se rearma, como mucho cada 30 s). Sin red, sin paquete ni cache, la pared es la de XP con lo tuyo y con nada del catalogo.
//
// EL FORMATO DE UNA PARTE (.pak, enteros de 32 bits little-endian):
//   «RPK1», cuantos, y por cada portada 16 bytes del MBID (sus 32 cifras hexadecimales), desplazamiento y largo (desde el principio de la
//   parte); despues, los JPEG uno tras otro. El MBID se compara en minusculas y sin guiones.
// EL MANIFIESTO (rocola_portadas.txt, claves=valor): formato=1, catalogo=VERSION (la del catalogo con que se armo), discos=N, bytes=N, partes=K y
//   parteN=NOMBRE,SHA256,BYTES (N desde 1).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        internal static class RocolaOsPgPaquete
        {
            internal const string Txt = "rocola_portadas.txt", Mirado = "rocola_portadas_mirado.txt";
            private struct Ent { internal int Parte; internal uint Off, Len; }
            private static readonly object cerrojo = new object();
            private static Dictionary<string, Ent> indice = new Dictionary<string, Ent>(StringComparer.Ordinal);
            private static string[] partes = new string[0];
            private static string carpeta;
            private static Thread hilo;
            private static string estado = "sin paquete";
            internal static long Bajados, Fallidos, Extraidas;
            internal static string Estado { get { return Volatile.Read(ref estado); } }

            // ================================================================== LO QUE SE VE Y SE PIDE DESDE CTRL+F3 -> ACTUALIZACIONES (4-12-2026)
            // Lo mismo de siempre (mirar una vez al dia y bajar lo que falte), pero ahora el dueno puede MIRAR a la hora que quiera, BAJAR con su progreso
            // (la parte N de M, los bytes) y DETENER (sin dejar restos: lo ya bajado y comprobado se queda). Todo en el hilo de fondo de siempre
            // (pared_paquete, nice 19); la ventana solo lee estos campos y deja una orden (PideMirar, PideBajar, Detiene).
            internal static string Fase { get { return Volatile.Read(ref fase); } }     // quieto | mirando | bajando | detenido | error
            internal static string Mensaje { get { return Volatile.Read(ref mensaje); } }
            internal static int ParteN { get { return Volatile.Read(ref parteN); } }      // la que se baja ahora (de PartesDeLaRed)
            internal static int PartesDeLaRed { get { return Volatile.Read(ref partesRed); } }
            internal static int PartesFaltan { get { return Volatile.Read(ref partesFaltan); } }
            internal static long BytesParte { get { return Interlocked.Read(ref bytesParte); } }
            internal static long BytesHechos { get { return Interlocked.Read(ref bytesHechos); } }   // de las partes que faltaban: ya bajadas y comprobadas
            internal static long BytesTodo { get { return Interlocked.Read(ref bytesTodo); } }       // de las partes que faltaban: la suma de lo que hay que bajar
            internal static string NombreParte { get { return Volatile.Read(ref nombreParte); } }
            internal static string ManifVersion { get { return Volatile.Read(ref manifVersion); } }  // la version del catalogo con que se armo el paquete que hay puesto
            internal static long ManifDiscos { get { return Interlocked.Read(ref manifDiscos); } }
            internal static int ManifPartes { get { return Volatile.Read(ref manifPartes); } }
            internal static long ManifBytes { get { return Interlocked.Read(ref manifBytes); } }
            internal static long PuestosBytes { get { return Interlocked.Read(ref puestosBytes); } }
            // (revision 51, E3) solo de la memoria: el hilo «pared_paquete» lee el archivo al arrancar y lo apunta al mirar; Ctrl+F3 lo pregunta cada 0,5 s en el hilo de la pantalla
            internal static long MiradoUtc { get { return Interlocked.Read(ref miradoMemoria); } }
            internal static bool Ocupado { get { string f = Fase; return f == "mirando" || f == "bajando"; } }
            private static string fase = "quieto", mensaje = "", nombreParte = "", manifVersion = "";
            private static int parteN, partesRed, partesFaltan, manifPartes;
            private static long bytesParte, bytesHechos, bytesTodo, manifDiscos, manifBytes, puestosBytes, miradoMemoria, libreMemoria = -1;
            private static volatile int orden;        // 0 nada, 1 mirar, 2 bajar
            private static volatile bool detenerYa, detenidoPorElDueno;
            private static readonly AutoResetEvent despierta = new AutoResetEvent(false);
            internal static bool PideMirar() { if (Ocupado || Carpeta == null) return false; orden = 1; despierta.Set(); return true; }
            internal static bool PideBajar() { if (Ocupado || Carpeta == null) return false; detenidoPorElDueno = false; orden = 2; despierta.Set(); return true; }
            internal static void Detiene() { if (Fase == "bajando") { detenerYa = true; detenidoPorElDueno = true; } }
            // el sitio libre en el disco del paquete (-1 si no se sabe)
            internal static long LibreBytes() { long l; try { string d = Carpeta; l = d == null || !Directory.Exists(d) ? -1 : new DriveInfo(d).AvailableFreeSpace; } catch { l = -1; } Interlocked.Exchange(ref libreMemoria, l); return l; }
            // (revision 51, E3) lo ultimo que dijo LibreBytes (lo refresca el hilo «pared_paquete»): lo que lee Ctrl+F3 en el hilo de la pantalla, sin tocar el disco
            internal static long LibreBytesMemoria { get { return Interlocked.Read(ref libreMemoria); } }
            private static void Dice(string f, string m) { Volatile.Write(ref mensaje, m ?? ""); Volatile.Write(ref fase, f); }
            internal static int Discos { get { lock (cerrojo) return indice.Count; } }
            internal static int Partes { get { lock (cerrojo) return partes.Length; } }
            internal static string Carpeta { get { return Volatile.Read(ref carpeta); } }

            // la clave de un MBID: 32 cifras hexadecimales en minusculas, sin guiones; null si no es un MBID
            internal static string Clave(string mbid)
            {
                if (string.IsNullOrEmpty(mbid) || mbid.Length > 40) return null;
                StringBuilder sb = new StringBuilder(32);
                foreach (char c in mbid)
                {
                    if (c == '-') continue;
                    char m = c >= 'A' && c <= 'F' ? (char)(c + 32) : c;
                    if (!((m >= '0' && m <= '9') || (m >= 'a' && m <= 'f'))) return null;
                    sb.Append(m);
                }
                return sb.Length == 32 ? sb.ToString() : null;
            }
            // (30-11-2026, rendimiento) la misma cuenta que Clave, pero sin StringBuilder ni cadena: la clave se arma en la pila y se busca con la busqueda
            // alterna del diccionario (su comparador es StringComparer.Ordinal: la misma igualdad que ContainsKey con la cadena)
            internal static bool Tiene(string mbid) { return Tiene(mbid.AsSpan()); }   // (null: vacio, false como antes)
            // (8-12-2026, la 55, PB) con el mbid en un bufer (el armado de una letra: RocolaOsPgDisco.MbidEn): la misma cuenta
            internal static bool Tiene(ReadOnlySpan<char> mbid)
            {
                if (mbid.IsEmpty || mbid.Length > 40) return false;
                Span<char> k = stackalloc char[32];
                int n = 0;
                foreach (char c in mbid)
                {
                    if (c == '-') continue;
                    char m = c >= 'A' && c <= 'F' ? (char)(c + 32) : c;
                    if (!((m >= '0' && m <= '9') || (m >= 'a' && m <= 'f')) || n == 32) return false;
                    k[n++] = m;
                }
                if (n != 32) return false;
                lock (cerrojo) return indice.GetAlternateLookup<ReadOnlySpan<char>>().ContainsKey(k);
            }
            // (14-12-2026, la 55, PP; solo las pruebas --prueba-pared-armado y --prueba-paquete-indice) la carpeta del paquete sin arrancar el hilo (ni la red)
            internal static void PruebaCarpeta(string dir) { Volatile.Write(ref carpeta, dir); }

            internal static void Arranca(string dir)
            {
                lock (typeof(RocolaOsPgPaquete))
                {
                    if (hilo != null) return;
                    Volatile.Write(ref carpeta, Path.Combine(dir, "portadas-pack"));
                    hilo = RocolaOs.Hilo("pared_paquete", Corre);
                }
            }
            private static int EsperaMs
            {
                get
                {
                    string s = null; int v;
                    try { s = Environment.GetEnvironmentVariable("ROCOLA_CATALOGO_ESPERA_S"); } catch { }
                    return !string.IsNullOrEmpty(s) && int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) && v >= 0 ? v * 1000 : 45000;
                }
            }

            private static void Corre()
            {
                string dir = Carpeta;
                // (la 48.1) con lo grande contenido en datos.img (el disco sin revisar): lo que ya haya se lee, pero no se crea nada ni se baja nada
                bool contenida = DatosGrandes.Contenida;
                try { long m0 = LeeMirado(Path.Combine(dir, Mirado)); if (m0 > Interlocked.Read(ref miradoMemoria)) Interlocked.Exchange(ref miradoMemoria, m0); } catch { }
                try { if (!contenida) Directory.CreateDirectory(dir); }
                catch (Exception ex) { RocolaOs.Apunta("pared_generos", "no se pudo crear la carpeta del paquete de portadas (" + ex.GetType().Name + ")"); Volatile.Write(ref estado, "sin carpeta"); return; }
                LibreBytes();
                // 1) LO QUE YA HAY (sin red): las partes comprobadas al bajarlas
                try { CargaIndice(); }
                catch (Exception ex) { RocolaOs.Falla("pared_generos", "al leer el paquete de portadas", ex); }
                if (contenida)
                {
                    RocolaOs.Apunta("pared_generos", "el paquete de portadas no se baja: lo grande esta en la carpeta de datos y no debe crecer (" + DatosGrandes.ContenidaMotivo + ")");
                    Dice("error", "El paquete de portadas no se baja: falta sitio para lo grande (el disco quedó marcado por un apagón).");
                    return;
                }
                // 2) EL DE LA RED: una vez al dia como mucho (con el catalogo, despues de el); sin red, a la hora. Lo que pida el dueno desde Ctrl+F3 (mirar,
                // bajar) despierta al hilo en el momento
                despierta.WaitOne(EsperaMs + 5000);
                while (true)
                {
                    int o = Interlocked.Exchange(ref orden, 0);
                    bool manual = o != 0;
                    LibreBytes();
                    long ahora = DateTimeOffset.UtcNow.ToUnixTimeSeconds(), mirado = LeeMirado(Path.Combine(dir, Mirado));
                    if (!manual)
                    {
                        long falta = mirado + 86400 - ahora;
                        if (mirado > 0 && falta > 0 && mirado <= ahora) { despierta.WaitOne((int)Math.Min(3600, falta) * 1000); continue; }
                        if (detenidoPorElDueno) { despierta.WaitOne(RocolaOsPgRechazadas.VueltaMs); continue; }   // (lo detuvo el dueno: sola no, hasta que lo pida o se reabra)
                    }
                    detenerYa = false;
                    bool bien = false;
                    try { bien = Mira(dir, o != 1, o == 2); }
                    catch (Exception ex) { RocolaOs.Falla("pared_generos", "al mirar el paquete de portadas de la red", ex); Dice("error", "No se pudo mirar el paquete de portadas."); }
                    if (Fase == "mirando" || Fase == "bajando") Dice("quieto", Estado == "al dia" ? "El paquete de portadas está al día." : "");   // (Mira siempre deja su fase; por si salio por una excepcion)
                    if (bien) { Interlocked.Exchange(ref miradoMemoria, ahora); if (o != 1 || partesFaltan == 0) { try { RocolaOsPgDescarga.EscribeAtomico(Path.Combine(dir, Mirado), Encoding.ASCII.GetBytes(ahora.ToString(CultureInfo.InvariantCulture) + "\n")); } catch { } } }
                    // (revision 51, E4) una mirada a mano que solo dice «faltan partes» no es un fallo: Mira da false, pero su fase queda «quieto»
                    else if (!detenerYa && Fase != "detenido" && !(o == 1 && Fase == "quieto")) Interlocked.Increment(ref Fallidos);
                    LibreBytes();
                    despierta.WaitOne(RocolaOsPgRechazadas.VueltaMs);
                }
            }
            private static long LeeMirado(string ruta)
            {
                try { long v; if (File.Exists(ruta) && long.TryParse(File.ReadAllText(ruta).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) return v; } catch { }
                return 0;
            }

            internal sealed class Parte { internal string Nombre = "", Sha = ""; internal long Bytes; }
            // el manifiesto: las partes que dice (vacio si no es uno)
            internal static List<Parte> LeeManifiesto(string texto)
            {
                List<Parte> l = new List<Parte>();
                bool formato = false;
                foreach (string r in texto.Split('\n'))
                {
                    string s = r.Trim();
                    int i = s.IndexOf('=');
                    if (i <= 0) continue;
                    string k = s.Substring(0, i).Trim().ToLowerInvariant(), v = s.Substring(i + 1).Trim();
                    if (k == "formato") formato = v == "1";
                    else if (k.StartsWith("parte", StringComparison.Ordinal) && k.Length > 5)
                    {
                        string[] c = v.Split(',');
                        long b;
                        // (el nombre es un archivo de la carpeta del paquete: sin rutas)
                        if (c.Length == 3 && c[0].Length > 0 && c[0].IndexOfAny(new[] { '/', '\\' }) < 0 && !c[0].StartsWith(".", StringComparison.Ordinal) && c[1].Trim().Length == 64
                            && long.TryParse(c[2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out b) && b > 16)
                            l.Add(new Parte { Nombre = c[0].Trim(), Sha = c[1].Trim().ToLowerInvariant(), Bytes = b });
                    }
                }
                if (!formato) l.Clear();
                return l;
            }

            // LA RED: el manifiesto (unos bytes) y cada parte que falte, comprobada por tamano y sha256 y puesta de una pieza
            private static bool Mira(string dir, bool baja, bool manual)
            {
                Dice("mirando", "Mirando si hay portadas nuevas…");
                byte[] txt = RocolaOsPgDescarga.Baja(RocolaOsPgDescarga.Url + "/" + Txt, 256 * 1024);
                if (txt == null) { if (Estado == "sin paquete") Volatile.Write(ref estado, "no esta en la red"); Dice("error", "No se pudo mirar: sin internet o GitHub no contesta."); return false; }
                List<Parte> remotas = LeeManifiesto(Encoding.UTF8.GetString(txt));
                if (remotas.Count == 0) { RocolaOs.Apunta("pared_generos", "el " + Txt + " de la red no vale"); Dice("error", "El paquete de portadas de la red no es válido."); return false; }
                long total = 0; foreach (Parte p in remotas) total += p.Bytes;
                // lo que falta (las partes que no estan bien) y cuanto pesa: lo que se ve en Ctrl+F3 antes de empezar
                int faltan = 0; long faltaBytes = 0;
                foreach (Parte p in remotas) if (!EstaBien(Path.Combine(dir, p.Nombre), Path.Combine(dir, p.Nombre) + ".ok", p)) { faltan++; faltaBytes += p.Bytes; }
                Volatile.Write(ref partesRed, remotas.Count); Volatile.Write(ref partesFaltan, faltan); Interlocked.Exchange(ref bytesTodo, faltaBytes);
                Interlocked.Exchange(ref bytesHechos, 0); Interlocked.Exchange(ref bytesParte, 0); Volatile.Write(ref parteN, 0);
                if (!baja)
                {
                    if (faltan == 0) { Volatile.Write(ref estado, "al dia"); Dice("quieto", "El paquete de portadas está al día."); }
                    else Dice("quieto", "Hay portadas nuevas: faltan " + faltan.ToString(CultureInfo.InvariantCulture) + " de " + remotas.Count.ToString(CultureInfo.InvariantCulture) + " partes.");
                    return faltan == 0;
                }
                // el sitio, ANTES de empezar (solo si se pidio a mano: lo de cada dia sigue pidiendo sitio parte por parte): si no caben todas, se dice y no se empieza
                if (manual && faltan > 0)
                {
                    long libre = LibreBytes();
                    if (libre >= 0 && libre < faltaBytes + DatosGrandes.ReservaBytes)
                    {
                        RocolaOs.Apunta("pared_generos", "sin sitio para el paquete de portadas (" + (libre / 1048576).ToString(CultureInfo.InvariantCulture) + " MB libres, hacen falta " + ((faltaBytes + DatosGrandes.ReservaBytes) / 1048576).ToString(CultureInfo.InvariantCulture) + ")");
                        Volatile.Write(ref estado, "sin sitio");
                        Dice("error", "No hay sitio en el disco: hacen falta " + ((faltaBytes + DatosGrandes.ReservaBytes) / 1048576).ToString(CultureInfo.InvariantCulture) + " MB libres y hay " + (libre / 1048576).ToString(CultureInfo.InvariantCulture) + ".");
                        return false;
                    }
                }
                if (faltan > 0) Dice("bajando", "Bajando portadas nuevas…");
                bool todo = true;
                int n = 0;
                foreach (Parte p in remotas)
                {
                    n++;
                    string ruta = Path.Combine(dir, p.Nombre), ok = ruta + ".ok";
                    if (EstaBien(ruta, ok, p)) continue;
                    if (detenerYa) break;
                    if (RocolaOsPgRechazadas.Esta("parte|" + p.Nombre + "|" + p.Sha.ToLowerInvariant())) { todo = false; continue; }   // (2-12-2026) ya se bajo y se rechazo: no otra vez (hasta 150 MB por hora)
                    // el sitio: la parte mas 256 MB de reserva (como la cosecha de la IA)
                    try
                    {
                        long libre = new DriveInfo(dir).AvailableFreeSpace;
                        if (libre < p.Bytes + DatosGrandes.ReservaBytes) { RocolaOs.Apunta("pared_generos", "sin sitio para el paquete de portadas (" + (libre / 1048576).ToString(CultureInfo.InvariantCulture) + " MB libres)"); Volatile.Write(ref estado, "sin sitio"); Dice("error", "No hay sitio en el disco para la siguiente parte (" + (libre / 1048576).ToString(CultureInfo.InvariantCulture) + " MB libres)."); return false; }
                    }
                    catch { }
                    Volatile.Write(ref parteN, n); Volatile.Write(ref nombreParte, p.Nombre); Interlocked.Exchange(ref bytesParte, 0);
                    if (!BajaParte(dir, p, ruta, ok)) { if (detenerYa) break; todo = false; continue; }   // (una parte mala no deja sin las demas: se vuelve a intentar en una hora)
                    Interlocked.Add(ref bytesHechos, p.Bytes); Interlocked.Exchange(ref bytesParte, 0); Volatile.Write(ref partesFaltan, Math.Max(0, PartesFaltan - 1));
                    Interlocked.Increment(ref Bajados);
                    CargaIndice();   // (cada parte ya sirve: no se espera a las demas)
                }
                if (detenerYa)
                {
                    // lo paro el dueno: BajaParte ya borro la parte a medias; lo ya bajado y comprobado se queda y sirve
                    Interlocked.Exchange(ref bytesParte, 0);
                    Dice("detenido", "Descarga detenida. Lo ya bajado se queda; se puede continuar cuando quieras.");
                    RocolaOs.Apunta("pared_generos", "descarga del paquete de portadas detenida a mano (lo ya bajado se queda)");
                    return false;
                }
                if (!todo) { if (Fase == "bajando") Dice("error", "Alguna parte no se pudo bajar: se vuelve a intentar dentro de una hora."); return false; }
                // las partes de un paquete de antes que el manifiesto ya no nombra
                try
                {
                    HashSet<string> nombres = new HashSet<string>(StringComparer.Ordinal);
                    foreach (Parte p in remotas) { nombres.Add(p.Nombre); nombres.Add(p.Nombre + ".ok"); }
                    foreach (string f in Directory.GetFiles(dir, "rocola_portadas_*"))
                    {
                        string nom = Path.GetFileName(f);
                        if ((nom.EndsWith(".pak", StringComparison.Ordinal) || nom.EndsWith(".ok", StringComparison.Ordinal) || RocolaOsPgDescarga.EsTemporal(nom)) && !nombres.Contains(nom) && !nom.Equals(Mirado, StringComparison.Ordinal))
                            try { File.Delete(f); } catch { }
                    }
                }
                catch { }
                CargaIndice();
                try { RocolaOsPgDescarga.EscribeAtomico(Path.Combine(dir, Txt), txt); LeeManifiestoLocal(); } catch { }   // (la version y los discos del paquete que hay puesto, para Ctrl+F3)
                Volatile.Write(ref estado, "al dia"); Dice("quieto", "El paquete de portadas está al día."); Volatile.Write(ref partesFaltan, 0);
                return true;
            }
            // lo que dice el manifiesto guardado junto a las partes (la version del catalogo, los discos, las partes y los bytes)
            private static void LeeManifiestoLocal()
            {
                string dir = Carpeta;
                if (dir == null) return;
                try
                {
                    string f = Path.Combine(dir, Txt);
                    if (!File.Exists(f)) return;
                    string v = ""; long d = 0, b = 0; int partes = 0;
                    foreach (string r in File.ReadAllText(f).Split('\n'))
                    {
                        string t = r.Trim(); int i = t.IndexOf('=');
                        if (i <= 0) continue;
                        string k = t.Substring(0, i).Trim().ToLowerInvariant(), val = t.Substring(i + 1).Trim();
                        long n;
                        if (k == "catalogo" && val.Length <= 40) { StringBuilder sb = new StringBuilder(); foreach (char c in val) if (char.IsLetterOrDigit(c) || c == '.' || c == '-' || c == '_') sb.Append(c); v = sb.ToString(); }
                        else if (k == "discos" && long.TryParse(val, NumberStyles.None, CultureInfo.InvariantCulture, out n)) d = n;
                        else if (k == "bytes" && long.TryParse(val, NumberStyles.None, CultureInfo.InvariantCulture, out n)) b = n;
                        else if (k == "partes" && long.TryParse(val, NumberStyles.None, CultureInfo.InvariantCulture, out n) && n < 1000) partes = (int)n;
                    }
                    Volatile.Write(ref manifVersion, v); Interlocked.Exchange(ref manifDiscos, d); Interlocked.Exchange(ref manifBytes, b); Volatile.Write(ref manifPartes, partes);
                }
                catch { }
            }
            // una parte ya bajada: su archivo del tamano que dice el manifiesto y su «.ok» con el sha256 que dice
            private static bool EstaBien(string ruta, string ok, Parte p)
            {
                try
                {
                    FileInfo f = new FileInfo(ruta);
                    return f.Exists && f.Length == p.Bytes && File.Exists(ok) && string.Equals(File.ReadAllText(ok).Trim(), p.Sha, StringComparison.OrdinalIgnoreCase);
                }
                catch { return false; }
            }
            // (revision 27-11-2026) EL TOPE DE UNA PARTE: el Timeout del cliente (5 min) con ResponseHeadersRead solo cubre hasta las cabeceras, no la lectura:
            // una conexion colgada a media parte dejaria el hilo para siempre. Aqui, 20 minutos para cada parte (ROCOLA_PAQUETE_TOPE_S en las pruebas);
            // pasado el tope se corta la conexion, se borra lo bajado a medias y se vuelve a intentar a la hora, como los demas fallos
            internal static int TopeParteMs
            {
                get
                {
                    string s = null; int v;
                    try { s = Environment.GetEnvironmentVariable("ROCOLA_PAQUETE_TOPE_S"); } catch { }
                    return !string.IsNullOrEmpty(s) && int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) && v > 0 ? v * 1000 : 20 * 60 * 1000;
                }
            }
            // (revision 27-11-2026) EL RITMO: unos 1 MB/s (1024 KB/s; los ~900 MB del paquete tardan unos 15 minutos), para no competir con el streaming de
            // Soloist por la red del bar (ROCOLA_PAQUETE_KBS en las pruebas; 0 = sin limite)
            internal static int LimiteKbs
            {
                get
                {
                    string s = null; int v;
                    try { s = Environment.GetEnvironmentVariable("ROCOLA_PAQUETE_KBS"); } catch { }
                    return !string.IsNullOrEmpty(s) && int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) && v >= 0 ? v : 1024;
                }
            }
            private static bool BajaParte(string dir, Parte p, string ruta, string ok)
            {
                string t = ruta + ".t";
                CancellationTokenSource cts = new CancellationTokenSource(TopeParteMs);
                try
                {
                    using (HttpResponseMessage r = RocolaOsPgDescarga.Http.Send(new HttpRequestMessage(HttpMethod.Get, RocolaOsPgDescarga.Url + "/" + p.Nombre), HttpCompletionOption.ResponseHeadersRead, cts.Token))
                    using (cts.Token.Register(delegate { try { r.Dispose(); } catch { } }))   // (al llegar el tope, la lectura que esta colgada se rompe)
                    {
                        if (r.StatusCode != HttpStatusCode.OK) { RocolaOsSpotifyCatalogoApi.ApuntaCallado("una parte del paquete de portadas no se bajo (" + ((int)r.StatusCode).ToString(CultureInfo.InvariantCulture) + ")"); return false; }
                        using (SHA256 sha = SHA256.Create())
                        using (Stream s = r.Content.ReadAsStream())
                        using (FileStream f = new FileStream(t, FileMode.Create, FileAccess.Write, FileShare.None))
                        {
                            byte[] buf = new byte[65536]; int n; long suma = 0;
                            int kbs = LimiteKbs; Stopwatch reloj = Stopwatch.StartNew();
                            while ((n = s.Read(buf, 0, buf.Length)) > 0)
                            {
                                suma += n;
                                Interlocked.Exchange(ref bytesParte, suma);
                                if (cts.IsCancellationRequested || detenerYa) throw new OperationCanceledException();
                                // el ritmo: lo bajado hasta ahora no puede ir mas deprisa que kbs KB por segundo
                                if (kbs > 0)
                                {
                                    long debeTardar = suma * 1000 / (kbs * 1024L), tarda = reloj.ElapsedMilliseconds;
                                    if (debeTardar > tarda) Thread.Sleep((int)Math.Min(debeTardar - tarda, 2000));
                                }
                                if (suma > p.Bytes) { RocolaOsPgRechazadas.Rechaza("parte|" + p.Nombre + "|" + p.Sha.ToLowerInvariant(), "la parte " + p.Nombre + " mide de mas: no se usa"); f.Dispose(); try { File.Delete(t); } catch { } return false; }
                                f.Write(buf, 0, n); sha.TransformBlock(buf, 0, n, null, 0);
                            }
                            sha.TransformFinalBlock(buf, 0, 0);
                            f.Flush(true);
                            if (suma != p.Bytes) { RocolaOsPgRechazadas.Rechaza("parte|" + p.Nombre + "|" + p.Sha.ToLowerInvariant(), "la parte " + p.Nombre + " no mide lo que dice (" + suma.ToString(CultureInfo.InvariantCulture) + " de " + p.Bytes.ToString(CultureInfo.InvariantCulture) + " bytes): no se usa"); f.Dispose(); try { File.Delete(t); } catch { } return false; }
                            string tiene = Convert.ToHexString(sha.Hash).ToLowerInvariant();
                            if (!string.Equals(tiene, p.Sha, StringComparison.OrdinalIgnoreCase)) { RocolaOsPgRechazadas.Rechaza("parte|" + p.Nombre + "|" + p.Sha.ToLowerInvariant(), "la parte " + p.Nombre + " no es la que dice su sha256: no se usa"); f.Dispose(); try { File.Delete(t); } catch { } return false; }
                        }
                    }
                    if (File.Exists(ok)) File.Delete(ok);
                    lock (cerrojo)
                    {
                        for (int i = 0; i < partes.Length; i++) if (string.Equals(partes[i], ruta, StringComparison.Ordinal)) partes[i] = null;
                    }
                    try
                    {
                        File.Move(t, ruta, true);
                        RocolaOsPgDescarga.EscribeAtomico(ok, Encoding.ASCII.GetBytes(p.Sha + "\n"));
                    }
                    catch { CargaIndice(); throw; }   // (revision 52, P4) si no se pudo reemplazar, el indice vuelve a lo que de verdad hay (no se queda la parte anulada)
                    CargaIndice();   // (revision 52, P4) y el indice nuevo entra junto con el archivo nuevo, no cuando el que llama llegue a ello
                    return true;
                }
                catch (OperationCanceledException) when (detenerYa)
                {
                    try { File.Delete(t); } catch { }   // (la detuvo el dueno: sin restos y sin contar como fallo)
                    return false;
                }
                catch (Exception ex)
                {
                    try { File.Delete(t); } catch { }
                    RocolaOsSpotifyCatalogoApi.ApuntaCallado("una parte del paquete de portadas no se bajo (" + ex.GetType().Name + ")");
                    RocolaOs.Apunta("pared_generos", "la parte " + p.Nombre + " no se bajo (" + ex.GetType().Name + (cts.IsCancellationRequested ? ", tope de tiempo" : "") + "): se vuelve a intentar a la hora");
                    return false;
                }
                finally { cts.Dispose(); }
            }

            // EL INDICE de las partes que hay y valen (su «.ok»): lee solo la cabecera de cada una
            internal static void CargaIndice()
            {
                string dir = Carpeta;
                if (dir == null || !Directory.Exists(dir)) return;
                List<string> nombres = new List<string>();
                foreach (string f in Directory.GetFiles(dir, "rocola_portadas_*.pak")) if (File.Exists(f + ".ok")) nombres.Add(f);
                nombres.Sort(StringComparer.Ordinal);
                Dictionary<string, Ent> nuevo = new Dictionary<string, Ent>(StringComparer.Ordinal);
                List<string> validas = new List<string>();
                foreach (string f in nombres)
                {
                    try
                    {
                        using (FileStream s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.Read))
                        {
                            byte[] cab = new byte[8];
                            if (s.Read(cab, 0, 8) != 8 || cab[0] != (byte)'R' || cab[1] != (byte)'P' || cab[2] != (byte)'K' || cab[3] != (byte)'1') { RocolaOs.Apunta("pared_generos", "la parte " + Path.GetFileName(f) + " no es de portadas: no se usa"); continue; }
                            uint n = BitConverter.ToUInt32(cab, 4);
                            if (n > 4000000 || 8L + n * 24 > s.Length) { RocolaOs.Apunta("pared_generos", "la parte " + Path.GetFileName(f) + " trae un indice raro: no se usa"); continue; }
                            byte[] tab = new byte[n * 24];
                            int leido = 0; while (leido < tab.Length) { int k = s.Read(tab, leido, tab.Length - leido); if (k <= 0) break; leido += k; }
                            if (leido != tab.Length) continue;
                            int parte = validas.Count;
                            for (int i = 0; i < n; i++)
                            {
                                int o = i * 24;
                                string clave = Convert.ToHexString(tab, o, 16).ToLowerInvariant();
                                uint off = BitConverter.ToUInt32(tab, o + 16), len = BitConverter.ToUInt32(tab, o + 20);
                                if (len < 2 || len > 2 * 1024 * 1024 || (long)off + len > s.Length) continue;
                                if (!nuevo.ContainsKey(clave)) nuevo[clave] = new Ent { Parte = parte, Off = off, Len = len };
                            }
                            validas.Add(f);
                        }
                    }
                    catch (Exception ex) { RocolaOs.Falla("pared_generos", "al leer " + Path.GetFileName(f), ex); }
                }
                long puestos = 0; foreach (string f in validas) { try { puestos += new FileInfo(f).Length; } catch { } }
                Interlocked.Exchange(ref puestosBytes, puestos);
                LeeManifiestoLocal();
                bool cambio;
                lock (cerrojo)
                {
                    cambio = nuevo.Count != indice.Count || validas.Count != partes.Length;
                    indice = nuevo; partes = validas.ToArray();
                }
                if (nuevo.Count > 0 && Estado == "sin paquete") Volatile.Write(ref estado, "guardado");
                if (cambio)
                {
                    RocolaOs.Apunta("pared_generos", "paquete de portadas: " + nuevo.Count.ToString(CultureInfo.InvariantCulture) + " portadas en " + validas.Count.ToString(CultureInfo.InvariantCulture) + " partes");
                    Interlocked.Increment(ref RocolaOsPgPortadas.ManoSigValor);
                }
            }

            // SACAR UNA PORTADA del paquete a un archivo (la cache de portadas): sus bytes si salio, 0 si no esta o no se pudo. Un JPEG de verdad (FF D8).
            internal static long Extrae(string mbid, string ruta)
            {
                string k = Clave(mbid);
                if (k == null) return 0;
                Ent e; string parte;
                lock (cerrojo)
                {
                    if (!indice.TryGetValue(k, out e) || e.Parte >= partes.Length) return 0;
                    parte = partes[e.Parte];
                }
                if (parte == null) return 0;
                byte[] b = null;
                try
                {
                    int largo = (int)e.Len;
                    b = System.Buffers.ArrayPool<byte>.Shared.Rent(largo);   // (P5) prestado y devuelto: ninguna portada pide memoria nueva
                    using (FileStream s = new FileStream(parte, FileMode.Open, FileAccess.Read, FileShare.Read))
                    {
                        if ((long)e.Off + e.Len > s.Length) return 0;   // (P4) la parte se cambio por otra mas chica
                        s.Seek(e.Off, SeekOrigin.Begin);
                        int leido = 0; while (leido < largo) { int n = s.Read(b, leido, largo - leido); if (n <= 0) break; leido += n; }
                        if (leido != largo) return 0;
                    }
                    // (P4) por si la parte se reemplazo mientras se leia: lo leido vale solo si el indice sigue siendo el mismo
                    lock (cerrojo)
                    {
                        Ent e2;
                        if (!indice.TryGetValue(k, out e2) || e2.Parte != e.Parte || e2.Off != e.Off || e2.Len != e.Len || e.Parte >= partes.Length || !string.Equals(partes[e.Parte], parte, StringComparison.Ordinal)) return 0;
                    }
                    if (b[0] != 0xFF || b[1] != 0xD8) return 0;
                    // (P3) regenerable (se saca otra vez del paquete): en el espacio propio (ext4 con diario) sin fsync por portada; en el NTFS, con el
                    RocolaOsPgDescarga.EscribeAtomico(ruta, b, largo, !RocolaOsPgPortadas.EspacioPropio);
                    Interlocked.Increment(ref Extraidas);
                    return largo;
                }
                catch (Exception ex) { RocolaOsSpotifyCatalogoApi.ApuntaCallado("una portada del paquete no se pudo sacar (" + ex.GetType().Name + ")"); return 0; }
                finally { if (b != null) System.Buffers.ArrayPool<byte>.Shared.Return(b); }
            }
        }

        // EL RELLENO: las portadas del catalogo que el paquete no trae, bajadas de fondo a la cache para que sus discos entren en la pared
        internal static class RocolaOsPgRelleno
        {
            private static readonly object cerrojo = new object();
            private static readonly Queue<string> cola = new Queue<string>();
            private static readonly HashSet<string> vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            private static bool arrancado;
            internal static long Bajadas, Encargadas, Sin404;
            private static int desdeElAviso, nuevos404;
            internal static int Tope
            {
                get
                {
                    string s = null; int v;
                    try { s = Environment.GetEnvironmentVariable("ROCOLA_PARED_RELLENO"); } catch { }
                    return !string.IsNullOrEmpty(s) && int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) && v >= 0 ? v : 3000;
                }
            }
            internal const int Hilos = 2, CadaCuantas = 25;

            // las que faltan de una letra recien armada (en el orden del archivo: las de los artistas mas famosos primero); lo ya pedido no se repite
            internal static void Encarga(List<string> mbids)
            {
                if (mbids == null || mbids.Count == 0 || RocolaOsPgPortadas.Carpeta == null) return;
                lock (cerrojo)
                {
                    foreach (string m in mbids)
                    {
                        if (Encargadas >= Tope || Interlocked.Read(ref Sin404) >= Tope) break;
                        // (revision 27-11-2026) lo que ya se sabe que no tiene portada (404) o fallo hace poco no entra ni gasta el tope; y lo que no se pudo
                        // bajar se descuenta al terminar (Corre): el tope cuenta lo que SI avanza
                        if (RocolaOsPgPortadas.NoVale(m) || !vistos.Add(m)) continue;
                        cola.Enqueue(m); Encargadas++;
                    }
                    if (!arrancado && cola.Count > 0)
                    {
                        arrancado = true;
                        for (int i = 0; i < Hilos; i++) RocolaOs.Hilo("pared_relleno_" + i.ToString(CultureInfo.InvariantCulture), Corre);
                    }
                    Monitor.PulseAll(cerrojo);
                }
            }
            private static void Corre()
            {
                while (true)
                {
                    string m;
                    while (RocolaOsPgPortadas.Hojeando) Thread.Sleep(500);   // (no mientras alguien hojea: la pagina que se mira va primero)
                    lock (cerrojo) { while (cola.Count == 0) Monitor.Wait(cerrojo); m = cola.Dequeue(); }
                    bool bien = false, fueALaRed = false;
                    try { bien = RocolaOsPgPortadas.BajaRelleno(m, out fueALaRed); } catch (Exception ex) { RocolaOs.Falla("pared_generos", "en el relleno de portadas", ex); }
                    if (!bien)
                    {
                        // (revision 27-11-2026) un 404 o un fallo no cuentan para el tope de la sesion; si fue un fallo pasajero (no un 404), podra volver a
                        // encargarse cuando se arme otra letra
                        bool es404 = RocolaOsPgPortadas.SinPortada(m);
                        lock (cerrojo) { if (Encargadas > 0) Encargadas--; if (!es404) vistos.Remove(m); }
                        if (es404) { Interlocked.Increment(ref Sin404); Interlocked.Increment(ref nuevos404); }   // (tienen su propio tope: Tope de 404 por sesion)
                    }
                    if (bien)
                    {
                        Interlocked.Increment(ref Bajadas);
                        // (la pared se rearma por tandas: cada 25 que llegan, y al vaciarse la cola)
                        if (Interlocked.Increment(ref desdeElAviso) >= CadaCuantas) { Interlocked.Exchange(ref desdeElAviso, 0); Interlocked.Increment(ref RocolaOsPgPortadas.ManoSigValor); }
                    }
                    bool vacia; lock (cerrojo) vacia = cola.Count == 0;
                    // al vaciarse la cola, la pared se rearma si llego alguna portada o si se supo de unos 404: asi su siguiente tanda del archivo
                    // (los que estaban despues de esos 404) entra al relleno y no se queda atascado
                    if (vacia)
                    {
                        int nb = Interlocked.Exchange(ref desdeElAviso, 0), n4 = Interlocked.Exchange(ref nuevos404, 0);
                        if (nb > 0 || n4 > 0) Interlocked.Increment(ref RocolaOsPgPortadas.ManoSigValor);
                    }
                    if (fueALaRed || bien) Thread.Sleep(500);   // (sin prisa: 2 hilos, como mucho 4 por segundo; la red y la maquina son de la musica y de la pantalla primero)
                }
            }
        }
    }
}
