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
            // (14-12-2026, la 55, PP) EL INDICE COMPACTO. Con el paquete completo (158 798 portadas en 25 partes, desde el 13-12-2026) el de antes, un
            // Dictionary<string, Ent> con la clave en 32 cifras hexadecimales (una cadena por portada), dejaba ~25 MB vivos y cada CargaIndice pedia ~53 MB y
            // tardaba ~105 ms (NativeAOT en la maquina de pruebas: --prueba-paquete-indice); y se rehacia ENTERO en cada parte bajada (dos veces: al ponerla y al
            // volver de BajaParte), al acabar cada mirada y una vez al dia. Ahora (lo mismo medido): ~5 MB vivos, ~5,4 MB y ~30 ms al cambiar algo, ~3 ms sin cambios:
            //   - UN ARREGLO ORDENADO por la clave en 16 BYTES (dos ulong: el MBID tal cual viene en la tabla de la parte, Hi los 8 primeros) con su parte,
            //     desplazamiento y largo: 32 bytes por portada (~5 MB con el paquete completo), y un DIRECTORIO por los 16 bits de arriba de la clave (65 537
            //     enteros) que deja cada busqueda en 1 a 3 renglones (los MBID son UUID al azar). Buscar no pide memoria: la clave se arma en la pila.
            //   - LAS MISMAS RESPUESTAS que el diccionario: las mismas partes validas en el mismo orden (por nombre, Ordinal), los mismos renglones validos, y si
            //     dos renglones traen el mismo MBID gana el primero (en el orden de las partes y, dentro de una parte, en el de su tabla: Parte y Orden).
            //   - SI NADA CAMBIO, NADA SE REHACE: CargaIndice lee las cabeceras como siempre (las mismas comprobaciones y los mismos renglones en la bitacora) y
            //     saca la huella sha256 de todo lo que leyo (los nombres, los tamanos y los bytes de cada cabecera); si es la del indice que hay, se queda (solo
            //     se rehace la lista de las partes, por si BajaParte anulo una). Si cambio, una segunda lectura llena el arreglo nuevo de una vez.
            private struct Ent { internal ulong Hi, Lo; internal uint Off, Len; internal int Parte, Orden; }
            private static readonly object cerrojo = new object();
            private static Ent[] indice = new Ent[0];       // ordenado por (Hi, Lo); los primeros indiceN valen
            private static int indiceN;
            private static int[] directorio;                // directorio[b] = el primero cuyo Hi >> 48 es b o mas (65 537); null sin indice
            private static byte[] huellaIndice;             // la huella de lo leido con que se armo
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
            internal static int Discos { get { lock (cerrojo) return indiceN; } }
            internal static int Partes { get { lock (cerrojo) return partes.Length; } }
            internal static string Carpeta { get { return Volatile.Read(ref carpeta); } }

            // LA CLAVE DE UN MBID: sus 32 cifras hexadecimales (sin guiones; A-F valen como a-f), en 16 bytes (Hi las 16 primeras cifras); false si no es un MBID.
            // (la 55, PP) La misma regla que la clave en cadena de antes: hasta 40 caracteres, sin contar los guiones exactamente 32 y todas hexadecimales
            // (con una tabla de los 128 caracteres ASCII: el valor de cada cifra, 254 el guion, 255 lo que no vale; cada caracter sin saltos que el procesador no adivina:
            // el armado de una letra pregunta por miles de discos)
            internal static bool ClaveEn(ReadOnlySpan<char> mbid, out ulong hi, out ulong lo)
            {
                hi = lo = 0;
                if (mbid.IsEmpty || mbid.Length > 40) return false;
                ReadOnlySpan<byte> t = Cifras;
                int n = 0;
                foreach (char c in mbid)
                {
                    int v = c < 128 ? t[c] : 255;
                    if (v >= 16) { if (v == 254) continue; return false; }   // (el guion no cuenta; lo demas no es un MBID)
                    if (n == 32) return false;
                    if (n < 16) hi = (hi << 4) | (uint)v; else lo = (lo << 4) | (uint)v;
                    n++;
                }
                return n == 32;
            }
            private static ReadOnlySpan<byte> Cifras => new byte[]
            {
                255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,  255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
                255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 254, 255, 255,  0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 255, 255, 255, 255, 255, 255,              // «-», «0»-«9»
                255, 10, 11, 12, 13, 14, 15, 255, 255, 255, 255, 255, 255, 255, 255, 255,  255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,  // «A»-«F»
                255, 10, 11, 12, 13, 14, 15, 255, 255, 255, 255, 255, 255, 255, 255, 255,  255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255,  // «a»-«f»
            };
            // el renglon de esa clave en el indice (-1: no esta). Bajo el cerrojo
            private static int Busca(ulong hi, ulong lo)
            {
                int[] dir = directorio;
                if (dir == null) return -1;
                int b = (int)(hi >> 48), a = dir[b], z = dir[b + 1] - 1;
                Ent[] ix = indice;
                while (a <= z)
                {
                    int m = (a + z) >>> 1;
                    ulong h = ix[m].Hi, l = ix[m].Lo;
                    if (h == hi && l == lo) return m;
                    if (h < hi || (h == hi && l < lo)) a = m + 1; else z = m - 1;
                }
                return -1;
            }
            // (30-11-2026, rendimiento; la 55, PP: con la clave en 16 bytes) sin pedir memoria
            internal static bool Tiene(string mbid) { return Tiene(mbid.AsSpan()); }   // (null: vacio, false como antes)
            // (8-12-2026, la 55, PB) con el mbid en un bufer (el armado de una letra: RocolaOsPgDisco.MbidEn): la misma cuenta
            internal static bool Tiene(ReadOnlySpan<char> mbid)
            {
                ulong hi, lo;
                if (!ClaveEn(mbid, out hi, out lo)) return false;
                lock (cerrojo) return Busca(hi, lo) >= 0;
            }
            // (14-12-2026, la 55, PP; solo las pruebas --prueba-pared-armado y --prueba-paquete-indice) la carpeta del paquete sin arrancar el hilo (ni la red)
            internal static void PruebaCarpeta(string dir) { Volatile.Write(ref carpeta, dir); }
            // (solo --prueba-paquete-indice) lo que dice el indice de un MBID, las partes, olvidar todo y lo que hace BajaParte antes de reemplazar una parte
            internal static bool PruebaBusca(ReadOnlySpan<char> mbid, out int parte, out uint off, out uint len)
            {
                parte = -1; off = len = 0; ulong hi, lo;
                if (!ClaveEn(mbid, out hi, out lo)) return false;
                lock (cerrojo) { int i = Busca(hi, lo); if (i < 0) return false; parte = indice[i].Parte; off = indice[i].Off; len = indice[i].Len; return true; }
            }
            internal static string[] PruebaPartes() { lock (cerrojo) return (string[])partes.Clone(); }
            internal static void PruebaSuelta() { lock (cerrojo) { indice = new Ent[0]; indiceN = 0; directorio = null; huellaIndice = null; partes = new string[0]; } }
            internal static void PruebaAnula(string ruta) { Anula(ruta); }
            // (BajaParte, antes de reemplazar una parte: lo de su archivo ya no se saca hasta que CargaIndice lo vuelva a leer)
            private static void Anula(string ruta)
            {
                lock (cerrojo)
                {
                    for (int i = 0; i < partes.Length; i++) if (string.Equals(partes[i], ruta, StringComparison.Ordinal)) partes[i] = null;
                }
            }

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
                int faltan = 0; long faltaBytes = 0, guardados = 0;   // (guardados: lo que se corto a medias y ya ocupa su sitio)
                foreach (Parte p in remotas) if (!EstaBien(Path.Combine(dir, p.Nombre), Path.Combine(dir, p.Nombre) + ".ok", p)) { faltan++; faltaBytes += p.Bytes; guardados += YaBajado(Path.Combine(dir, p.Nombre), p); }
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
                    if (libre >= 0 && libre + guardados < faltaBytes + DatosGrandes.ReservaBytes)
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
                        if (libre + YaBajado(ruta, p) < p.Bytes + DatosGrandes.ReservaBytes) { RocolaOs.Apunta("pared_generos", "sin sitio para el paquete de portadas (" + (libre / 1048576).ToString(CultureInfo.InvariantCulture) + " MB libres)"); Volatile.Write(ref estado, "sin sitio"); Dice("error", "No hay sitio en el disco para la siguiente parte (" + (libre / 1048576).ToString(CultureInfo.InvariantCulture) + " MB libres)."); return false; }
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
                        if ((nom.EndsWith(".pak", StringComparison.Ordinal) || nom.EndsWith(".ok", StringComparison.Ordinal) || nom.EndsWith(".parte", StringComparison.Ordinal) || RocolaOsPgDescarga.EsTemporal(nom)) && !nombres.Contains(nom) && !nom.Equals(Mirado, StringComparison.Ordinal))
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
            // (la 65, K-5) LO QUE SE CORTO A MEDIAS SE GUARDA («NOMBRE.<12 letras de su sha256>.parte») y a la hora se pide solo lo que falta (Range). Antes cada corte del
            // internet tiraba hasta 150 MB y empezaba de cero. Vale igual que siempre: el tamano y el sha256 de la parte ENTERA; si no cuadran, se tira y se baja entera
            private static string Cortada(string ruta, Parte p) { return ruta + "." + p.Sha.Substring(0, 12).ToLowerInvariant() + ".parte"; }
            private static long YaBajado(string ruta, Parte p) { try { FileInfo f = new FileInfo(Cortada(ruta, p)); return f.Exists && f.Length < p.Bytes ? f.Length : 0; } catch { return 0; } }
            private const int MinimoCortada = 1024 * 1024;   // (menos de 1 MB no vale la pena)
            private static bool BajaParte(string dir, Parte p, string ruta, string ok)
            {
                string t = ruta + ".t", cortada = Cortada(ruta, p); long desde = 0; bool escribiendo = false;
                int tope = TopeParteMs; CancellationTokenSource cts = new CancellationTokenSource(tope);
                try
                {
                    HttpRequestMessage q = new HttpRequestMessage(HttpMethod.Get, RocolaOsPgDescarga.Url + "/" + p.Nombre);
                    if ((desde = YaBajado(ruta, p)) > 0) { File.Move(cortada, t, true); q.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(desde, null); }
                    using (HttpResponseMessage r = RocolaOsPgDescarga.Http.Send(q, HttpCompletionOption.ResponseHeadersRead, cts.Token))
                    using (cts.Token.Register(delegate { try { r.Dispose(); } catch { } }))   // (al llegar el tope, la lectura que esta colgada se rompe)
                    {
                        System.Net.Http.Headers.ContentRangeHeaderValue cr = r.StatusCode == HttpStatusCode.PartialContent ? r.Content.Headers.ContentRange : null;
                        bool sigue = desde > 0 && cr != null && cr.From == desde && (cr.Length == null || cr.Length == p.Bytes);
                        if (desde > 0 && !sigue)
                        {
                            if (r.StatusCode == HttpStatusCode.PartialContent || r.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable) File.Delete(t);   // (la proxima, entera)
                            else if (r.StatusCode != HttpStatusCode.OK) File.Move(t, cortada, true);   // (el servidor no contesta bien: lo bajado espera; con 200 la manda entera y se empieza)
                            desde = 0;
                        }
                        if (r.StatusCode != HttpStatusCode.OK && !sigue) { RocolaOsSpotifyCatalogoApi.ApuntaCallado("una parte del paquete de portadas no se bajo (" + ((int)r.StatusCode).ToString(CultureInfo.InvariantCulture) + ")"); return false; }
                        using (SHA256 sha = SHA256.Create())
                        using (Stream s = r.Content.ReadAsStream())
                        using (FileStream f = new FileStream(t, sigue ? FileMode.Open : FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                        {
                            byte[] buf = new byte[65536]; int n; long suma = 0;
                            if (sigue)
                            {
                                while (suma < desde && (n = f.Read(buf, 0, (int)Math.Min(buf.Length, desde - suma))) > 0) { sha.TransformBlock(buf, 0, n, null, 0); suma += n; }
                                if (suma != desde) throw new IOException("lo guardado cambio");
                                RocolaOs.Apunta("pared_generos", "la parte " + p.Nombre + " sigue desde donde se corto (" + (desde / 1048576).ToString(CultureInfo.InvariantCulture) + " de " + (p.Bytes / 1048576).ToString(CultureInfo.InvariantCulture) + " MB)");
                            }
                            int kbs = LimiteKbs; Stopwatch reloj = Stopwatch.StartNew();
                            while ((n = s.Read(buf, 0, buf.Length)) > 0)
                            {
                                suma += n; cts.CancelAfter(tope);   // (la 65) el tope es sin que llegue NADA: con el internet lento (menos de 125 KB/s) una parte de 150 MB nunca acababa en 20 minutos, y se volvia a empezar de cero cada hora, todo el dia
                                Interlocked.Exchange(ref bytesParte, suma);
                                if (cts.IsCancellationRequested || detenerYa) throw new OperationCanceledException();
                                // el ritmo: lo bajado hasta ahora no puede ir mas deprisa que kbs KB por segundo
                                if (kbs > 0)
                                {
                                    long debeTardar = (suma - desde) * 1000 / (kbs * 1024L), tarda = reloj.ElapsedMilliseconds;
                                    if (debeTardar > tarda) Thread.Sleep((int)Math.Min(debeTardar - tarda, 2000));
                                }
                                if (suma > p.Bytes) { RocolaOsPgRechazadas.Rechaza("parte|" + p.Nombre + "|" + p.Sha.ToLowerInvariant(), "la parte " + p.Nombre + " mide de mas: no se usa"); f.Dispose(); try { File.Delete(t); } catch { } return false; }
                                escribiendo = true; f.Write(buf, 0, n); escribiendo = false; sha.TransformBlock(buf, 0, n, null, 0);
                            }
                            sha.TransformFinalBlock(buf, 0, 0);
                            escribiendo = true; f.Flush(true); escribiendo = false;
                            if (sigue && (suma != p.Bytes || !string.Equals(Convert.ToHexString(sha.Hash), p.Sha, StringComparison.OrdinalIgnoreCase)))
                            {   // (lo guardado se dano, un apagon: no es culpa de la parte. Se tira y a la hora se baja entera, sin apuntarla como rechazada)
                                RocolaOs.Apunta("pared_generos", "la parte " + p.Nombre + ", seguida desde donde se corto, no cuadra: se tira y se vuelve a bajar entera"); f.Dispose(); try { File.Delete(t); } catch { } return false;
                            }
                            if (suma != p.Bytes) { RocolaOsPgRechazadas.Rechaza("parte|" + p.Nombre + "|" + p.Sha.ToLowerInvariant(), "la parte " + p.Nombre + " no mide lo que dice (" + suma.ToString(CultureInfo.InvariantCulture) + " de " + p.Bytes.ToString(CultureInfo.InvariantCulture) + " bytes): no se usa"); f.Dispose(); try { File.Delete(t); } catch { } return false; }
                            string tiene = Convert.ToHexString(sha.Hash).ToLowerInvariant();
                            if (!string.Equals(tiene, p.Sha, StringComparison.OrdinalIgnoreCase)) { RocolaOsPgRechazadas.Rechaza("parte|" + p.Nombre + "|" + p.Sha.ToLowerInvariant(), "la parte " + p.Nombre + " no es la que dice su sha256: no se usa"); f.Dispose(); try { File.Delete(t); } catch { } return false; }
                        }
                    }
                    if (File.Exists(ok)) File.Delete(ok);
                    Anula(ruta);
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
                    // (la 65, K-5) se corto la red: lo bajado se guarda y a la hora se sigue. Si lo que fallo fue escribir (el disco), se tira
                    long hay = 0;
                    try { FileInfo f = new FileInfo(t); if (f.Exists && !escribiendo && f.Length >= MinimoCortada && f.Length < p.Bytes) { hay = f.Length; File.Move(t, cortada, true); } else { hay = 0; File.Delete(t); } } catch { try { File.Delete(t); } catch { } }
                    RocolaOsSpotifyCatalogoApi.ApuntaCallado("una parte del paquete de portadas no se bajo (" + ex.GetType().Name + ")");
                    RocolaOs.Apunta("pared_generos", "la parte " + p.Nombre + " no se bajo (" + ex.GetType().Name + (cts.IsCancellationRequested ? ", tope de tiempo" : "") + "): se vuelve a intentar a la hora" + (hay > 0 ? ", desde los " + (hay / 1048576).ToString(CultureInfo.InvariantCulture) + " MB" : ""));
                    return false;
                }
                finally { cts.Dispose(); }
            }

            // EL INDICE de las partes que hay y valen (su «.ok»): lee solo la cabecera de cada una
            // (la 55, PP) el indice compacto (arriba): la misma lectura y las mismas comprobaciones de antes; si lo leido es lo mismo que la vez pasada (su huella),
            // el indice se queda; si no, se arma otro de una vez (sin una cadena por portada)
            internal static void CargaIndice()
            {
                string dir = Carpeta;
                if (dir == null || !Directory.Exists(dir)) return;
                List<string> nombres = new List<string>();
                foreach (string f in Directory.GetFiles(dir, "rocola_portadas_*.pak")) if (File.Exists(f + ".ok")) nombres.Add(f);
                nombres.Sort(StringComparer.Ordinal);
                List<string> validas = new List<string>();
                Ent[] nuevo = null; int nuevoN = 0;
                byte[] huella = LeeCabeceras(nombres, validas, true, ref nuevo, out nuevoN);
                bool igual; lock (cerrojo) igual = huellaIndice != null && huella.AsSpan().SequenceEqual(huellaIndice);
                int[] dirNuevo = null;
                if (!igual)
                {
                    // CAMBIO: otra lectura que llena el arreglo (del tamano que dijo la primera; la bitacora ya se dijo), ordenado, sin repetidos y con su directorio
                    validas.Clear();
                    nuevo = new Ent[nuevoN];
                    huella = LeeCabeceras(nombres, validas, false, ref nuevo, out nuevoN);
                    Array.Sort(nuevo, 0, nuevoN, PorClave.Uno);
                    int w = 0;
                    for (int r = 0; r < nuevoN; r++)
                    {
                        if (w > 0 && nuevo[w - 1].Hi == nuevo[r].Hi && nuevo[w - 1].Lo == nuevo[r].Lo) continue;   // (el mismo MBID otra vez: gana el primero)
                        nuevo[w++] = nuevo[r];
                    }
                    nuevoN = w;
                    dirNuevo = new int[65537];
                    for (int b = 0, i = 0; b <= 65536; b++) { while (i < nuevoN && (int)(nuevo[i].Hi >> 48) < b) i++; dirNuevo[b] = i; }
                }
                long puestos = 0; foreach (string f in validas) { try { puestos += new FileInfo(f).Length; } catch { } }
                Interlocked.Exchange(ref puestosBytes, puestos);
                LeeManifiestoLocal();
                bool cambio; int cuantas;
                lock (cerrojo)
                {
                    cuantas = igual ? indiceN : nuevoN;
                    cambio = cuantas != indiceN || validas.Count != partes.Length;
                    if (!igual) { indice = nuevo; indiceN = nuevoN; directorio = nuevoN > 0 ? dirNuevo : null; huellaIndice = huella; }
                    partes = validas.ToArray();
                }
                if (cuantas > 0 && Estado == "sin paquete") Volatile.Write(ref estado, "guardado");
                if (cambio)
                {
                    RocolaOs.Apunta("pared_generos", "paquete de portadas: " + cuantas.ToString(CultureInfo.InvariantCulture) + " portadas en " + validas.Count.ToString(CultureInfo.InvariantCulture) + " partes");
                    Interlocked.Increment(ref RocolaOsPgPortadas.ManoSigValor);
                }
            }
            // el orden del indice: la clave y, con la misma, el primero en leerse (la parte y su lugar en la tabla)
            private sealed class PorClave : IComparer<Ent>
            {
                internal static readonly PorClave Uno = new PorClave();
                public int Compare(Ent x, Ent y)
                {
                    if (x.Hi != y.Hi) return x.Hi < y.Hi ? -1 : 1;
                    if (x.Lo != y.Lo) return x.Lo < y.Lo ? -1 : 1;
                    if (x.Parte != y.Parte) return x.Parte < y.Parte ? -1 : 1;
                    return x.Orden.CompareTo(y.Orden);
                }
            }
            // LEER LAS CABECERAS (las partes en su orden): lo de antes, parte por parte (la misma cabecera «RPK1», el mismo tope de n, la tabla entera; de cada
            // renglon, el largo de 2 bytes a 2 MB y que quepa en la parte); las que valen van a 'validas'. Con 'llena', cada renglon que vale va a 'ix' (Parte: su lugar
            // en 'validas', Orden: su lugar en la tabla); sin ella solo se cuentan ('n'). Devuelve la huella sha256 de todo lo leido. 'primera': la lectura que dice en la
            // bitacora lo que no vale (como antes, una vez por CargaIndice) y solo cuenta; la segunda (si algo cambio) llena 'ix'
            private static byte[] LeeCabeceras(List<string> nombres, List<string> validas, bool primera, ref Ent[] ix, out int n)
            {
                n = 0;
                bool llena = !primera;
                byte[] tab = null;
                Span<byte> num = stackalloc byte[8], cab = stackalloc byte[8];
                using (IncrementalHash h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
                {
                    try
                    {
                        foreach (string f in nombres)
                        {
                            System.Buffers.Binary.BinaryPrimitives.WriteInt64LittleEndian(num, f.Length); h.AppendData(num);
                            h.AppendData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(f.AsSpan()));
                            try
                            {
                                using (FileStream s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.Read, 1))   // (sin el bufer de 4 KB de cada FileStream: se lee de una)
                                {
                                    long largo = s.Length;
                                    int leidos = s.Read(cab);
                                    System.Buffers.Binary.BinaryPrimitives.WriteInt64LittleEndian(num, largo); h.AppendData(num);
                                    System.Buffers.Binary.BinaryPrimitives.WriteInt64LittleEndian(num, leidos); h.AppendData(num);
                                    h.AppendData(cab.Slice(0, Math.Max(0, leidos)));
                                    if (leidos != 8 || cab[0] != (byte)'R' || cab[1] != (byte)'P' || cab[2] != (byte)'K' || cab[3] != (byte)'1') { if (primera) RocolaOs.Apunta("pared_generos", "la parte " + Path.GetFileName(f) + " no es de portadas: no se usa"); continue; }
                                    uint cuantos = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(cab.Slice(4));
                                    if (cuantos > 4000000 || 8L + cuantos * 24 > largo) { if (primera) RocolaOs.Apunta("pared_generos", "la parte " + Path.GetFileName(f) + " trae un indice raro: no se usa"); continue; }
                                    int bytes = (int)(cuantos * 24);
                                    if (tab == null || tab.Length < bytes) { if (tab != null) System.Buffers.ArrayPool<byte>.Shared.Return(tab); tab = null; tab = System.Buffers.ArrayPool<byte>.Shared.Rent(Math.Max(bytes, 1)); }
                                    int leido = 0; while (leido < bytes) { int k = s.Read(tab, leido, bytes - leido); if (k <= 0) break; leido += k; }
                                    System.Buffers.Binary.BinaryPrimitives.WriteInt64LittleEndian(num, leido); h.AppendData(num);
                                    h.AppendData(tab, 0, leido);
                                    if (leido != bytes) continue;
                                    int parte = validas.Count;
                                    for (int i = 0; i < (int)cuantos; i++)
                                    {
                                        int o = i * 24;
                                        uint off = BitConverter.ToUInt32(tab, o + 16), len = BitConverter.ToUInt32(tab, o + 20);
                                        if (len < 2 || len > 2 * 1024 * 1024 || (long)off + len > largo) continue;
                                        if (llena)
                                        {
                                            if (n == ix.Length) Array.Resize(ref ix, Math.Max(16, ix.Length * 2));   // (una parte que crecio entre las dos lecturas)
                                            ix[n] = new Ent { Hi = System.Buffers.Binary.BinaryPrimitives.ReadUInt64BigEndian(tab.AsSpan(o, 8)), Lo = System.Buffers.Binary.BinaryPrimitives.ReadUInt64BigEndian(tab.AsSpan(o + 8, 8)), Off = off, Len = len, Parte = parte, Orden = i };
                                        }
                                        n++;
                                    }
                                    validas.Add(f);
                                }
                            }
                            catch (Exception ex)
                            {
                                h.AppendData(System.Runtime.InteropServices.MemoryMarshal.AsBytes("!error".AsSpan()));
                                RocolaOs.Falla("pared_generos", "al leer " + Path.GetFileName(f), ex);
                            }
                        }
                    }
                    finally { if (tab != null) System.Buffers.ArrayPool<byte>.Shared.Return(tab); }
                    return h.GetHashAndReset();
                }
            }

            // SACAR UNA PORTADA del paquete a un archivo (la cache de portadas): sus bytes si salio, 0 si no esta o no se pudo. Un JPEG de verdad (FF D8).
            internal static long Extrae(string mbid, string ruta)
            {
                ulong hi, lo;
                if (!ClaveEn(mbid.AsSpan(), out hi, out lo)) return 0;   // (null o no es un MBID: 0, como antes)
                Ent e; string parte;
                lock (cerrojo)
                {
                    int i = Busca(hi, lo);
                    if (i < 0) return 0;
                    e = indice[i];
                    if (e.Parte >= partes.Length) return 0;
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
                        int i2 = Busca(hi, lo);
                        if (i2 < 0) return 0;
                        Ent e2 = indice[i2];
                        if (e2.Parte != e.Parte || e2.Off != e.Off || e2.Len != e.Len || e.Parte >= partes.Length || !string.Equals(partes[e.Parte], parte, StringComparison.Ordinal)) return 0;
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
