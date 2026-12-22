// LAS CASILLAS LISTAS (la 55, encargo CL; peticion y decision del dueno del 11-12-2026: «Quiero que busques una forma más eficiente de cargar las
// carátulas [...] para que al pasar de pagina y hacer otras cosas sea instantaneo» y «solo lo aprobare si encuentras la forma de que aparte de ser más
// rapido, también consume menos procesador, o es más eficiente en general»). Solo Rocola OS, AUTOMATICO (no cambia lo que se ve: los mismos puntos).
//
// LO QUE HACE (la parte (a) del encargo: LA PORTADA YA DESCOMPRIMIDA EN EL DISCO). Cada vez que un disco sale en una pagina y su portada no esta en
// la memoria (220 en el bar: unas 12 paginas), el lector de portadas (CoverPump, g224) la DESCOMPRIME: la de tus discos de su miniatura PNG de 256x256
// (rocola_miniaturas, ~160 KB: zlib y los filtros de PNG, ~1,6 ms aqui) y la de un disco del catalogo de su portada JPEG original de la cache de
// portadas (desde la 53 sin miniatura: decodificarla y achicarla a 256x256, ~1,4-1,8 ms aqui). Aqui, la primera vez, los MISMOS puntos que salieron
// (BGRA premultiplicado, 256x256, filas de 1 024 bytes) se guardan aparte, en el espacio de Rocola OS (una escritura de fondo a nice 19); la siguiente
// vez, en lugar de leer el PNG o la JPEG y descomprimirla, se leen esos puntos tal cual a su mapa: UNA lectura de 256 KB, sin descomprimir (~0,1-0,2 ms
// aqui). El mapa que sale es del mismo tipo (SKBitmap Bgra8888 premultiplicado de 256x256) y con los mismos bytes, asi que todo lo que se hace despues
// con el (la textura, la previa, los colores del disco) es lo mismo.
//
// CUANDO SE USA (si no, lo de XP tal cual): con la funcion encendida (casillas-listas, de fabrica), en el ESPACIO PROPIO de Rocola OS (datos.img de 4 GB
// o mas, la misma regla que la copia rapida de las copias y las bitacoras: RocolaOsBitacoraDias.EnEspacioPropio), con la miniatura (tus discos) o la portada
// original (el catalogo) en el disco (las de Spotify van a /run y nunca al disco) y sin el disco marcado ni lo grande contenido.
//
// CUANDO VALE LO GUARDADO (si no, lo de XP como siempre y se vuelve a guardar): cada archivo («<identidad>.rc1» en «tuyas/» o «catalogo/»)
// lleva en su cabecera la medida y la fecha del archivo de donde salio (la miniatura PNG, o la JPEG original del catalogo: si se rehace, ya no vale) y
// de cual de los dos salio, la HUELLA DEL DECODIFICADOR (la version de SkiaSharp y de este formato: otra version que pudiera dar otros puntos no lo
// usa), la medida (256x256) y el CRC32C de los puntos y de la cabecera: un archivo cortado, con ceros de un apagon o tocado no vale. Se escribe aparte
// («.t») y se cambia de nombre: un apagon a medias deja el de antes o uno que no pasa el CRC (y se rehace). Y POR SI ACASO (un cambio del programa que diera otros puntos sin cambiar la huella): en cada sesion las
// 2 primeras lecturas y despues 1 de cada 256 se COMPRUEBAN de fondo (nice 19) contra lo de XP descomprimido como siempre (DecodeCoverCore); si
// alguna no da los mismos bytes, se dejan de usar en la sesion, se borran y se apunta en la bitacora.
//
// EL SITIO (lo que pide el encargo): «tuyas» (tus discos) con un tope de 4 GB (para 8 432 discos son 2,2 GB) y «catalogo» (los del catalogo de la pared:
// solo los que ya salieron en una pagina) con un tope de 4 GB; al pasarse, se tiran los que hace mas que no se usan (se anota el uso al leer, y en el
// archivo una vez al dia como mucho). Antes de cada escritura: que queden libres los 4 GB que la cache de portadas del catalogo deja siempre, mas lo que
// a esa cache le falte para su tope (2 GB), mas 256 MB: asi nunca se le quita sitio a la cache de portadas ni al paquete (que pide lo suyo mas 256 MB). Si
// el disco baja de eso (el paquete crecio), se tiran primero los del catalogo y despues los tuyos hasta volver.
//
// LO QUE NO SE GUARDA (decision de CL, medido: INFORME-CL.md): la CASILLA ya dibujada (parte (b) del encargo): hornearla cuesta ~0,07 ms aqui (el nombre
// y la pastilla, de lo ya hecho), menos de lo que cuesta abrir, leer y comprobar un archivo; no gasta menos procesador.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;
using System.Threading;
using Microsoft.Win32.SafeHandles;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    public partial class Form1
    {
        internal const string RocolaOsCasillasNombre = "casillas-listas";

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraCasillas()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsCasillasNombre,
                Que = "las portadas de la pared ya descomprimidas en el espacio de Rocola OS: pasar de pagina lee sus puntos en vez de descomprimir la miniatura o la original (los mismos puntos)",
                DeFabrica = true,
                Vivo = delegate (Form1 f, System.Text.StringBuilder sb) { RocolaOsPortadasListas.Vivo(sb); },
                AlCerrar = delegate (Form1 f, RazonCierre r) { RocolaOsPortadasListas.Resumen(); },
            });
            RocolaOsOrdenes.Si("--prueba-casillas-listas", RocolaOsPortadasListas.Prueba);
            RocolaOsOrdenes.Si("--prueba-casillas-recorte", RocolaOsPortadasListas.PruebaRecorte);
        }

        // g224 (CoverPump, antes de lo de XP): la portada ya descomprimida, o null (entonces lo de XP)
        private static SKBitmap RocolaOsPortadaLista(string portada, string identidad, out RocolaOsPortadasListas.Pendiente apuntar)
        {
            apuntar = null;
            if (!RocolaOs.Encendida(RocolaOsCasillasNombre)) return null;
            return RocolaOsPortadasListas.Lee(portada, identidad, out apuntar);
        }

        internal static class RocolaOsPortadasListas
        {
            internal const uint Magia = 0x314C4352;   // «RCL1»
            internal const int Lado = ThumbPx, Fila = Lado * 4, Puntos = Fila * Lado, Cabecera = 64;
            internal const long TopeTuyas = 4096L << 20, TopeCatalogo = 4096L << 20;
            internal const long LibreCache = 4096L << 20, TopeCache = 2048L << 20;
            internal const int VersionFormato = 1;
            // LA HUELLA DEL DECODIFICADOR: lo que podria hacer que el mismo PNG diera otros puntos (la version de Skia, la nativa y la de este formato)
            internal static readonly ulong Huella = CalculaHuella();
            private static ulong CalculaHuella()
            {
                string s = "rcl|" + VersionFormato + "|" + Lado + "|Bgra8888|Premul|";
                try { s += typeof(SKBitmap).Assembly.GetName().Version; } catch { }
                try { s += "|" + SkiaSharpVersion.Native; } catch { }
                return Fnv64(s);
            }

            // ---------- la carpeta ----------
            // ROCOLA_CASILLAS_CARPETA=CARPETA (pruebas): ahi, sin mirar el espacio de Rocola OS (y del sitio solo que queden 1 GB libres)
            private static readonly string carpetaPrueba = LeeVariable("ROCOLA_CASILLAS_CARPETA");
            private static string LeeVariable(string n) { try { string v = Environment.GetEnvironmentVariable(n); return string.IsNullOrEmpty(v) ? null : v; } catch { return null; } }
            private static string carpeta; private static long carpetaMirada = long.MinValue / 2; private static readonly object cerrojoCarpeta = new object();
            internal static string Carpeta
            {
                get
                {
                    if (carpetaPrueba != null) return carpetaPrueba;
                    long ahora = Environment.TickCount64;
                    lock (cerrojoCarpeta)
                    {
                        if (ahora - carpetaMirada >= 30000)
                        {
                            carpetaMirada = ahora; long libre;
                            string c = null;
                            try
                            {
                                c = DatosGrandes.Ruta("casillas-listas");
                                if (DatosGrandes.Contenida || DatosGrandes.CayoEnDatos || !RocolaOsBitacoraDias.EnEspacioPropio(c, out libre)) c = null;
                            }
                            catch { c = null; }
                            carpeta = c;
                        }
                        return carpeta;
                    }
                }
            }
            // la parte (tuyas o catalogo) de una miniatura, o -1 si no es de las que se guardan (las de Spotify, en /run)
            internal static int ParteDe(string identidad)
            {
                if (string.IsNullOrEmpty(identidad)) return -1;
                try
                {
                    string dir = Path.GetDirectoryName(identidad);
                    if (dir == null) return -1;
                    string mia = CarpetaMiniaturas();
                    if (mia != null && string.Equals(dir.TrimEnd('/'), mia.TrimEnd('/'), StringComparison.Ordinal)) return 0;
                    string pg = RocolaOsPgPortadas.CarpetaConBarra;
                    if (pg != null && string.Equals(dir.TrimEnd('/') + "/", pg + "miniaturas/", StringComparison.Ordinal)) return 1;
                }
                catch { }
                return -1;
            }
            private static readonly string[] partes = { "tuyas", "catalogo" };
            internal static string Ruta(string c, int parte, string identidad)
            {
                string n = Path.GetFileNameWithoutExtension(identidad);
                return Path.Combine(c, partes[parte], n + ".rc1");
            }

            // ---------- lo que se cuenta (la bitacora, rocola-vivo.txt y las pruebas) ----------
            internal static long Leidas, Escritas, NoValian, Comprobadas, FallaronComprobacion, Tiradas, BytesTuyas, BytesCatalogo, SinSitio;
            internal static volatile bool Apagada;   // una comprobacion no dio los mismos puntos: en esta sesion, nada
            internal static void Vivo(System.Text.StringBuilder sb)
            {
                sb.Append("casillas_listas_leidas=").Append(Interlocked.Read(ref Leidas)).Append('\n');
                sb.Append("casillas_listas_escritas=").Append(Interlocked.Read(ref Escritas)).Append('\n');
                sb.Append("casillas_listas_mb=").Append((Interlocked.Read(ref BytesTuyas) + Interlocked.Read(ref BytesCatalogo)) >> 20).Append('\n');
            }

            // al cerrar, un renglon en la bitacora (para mirar en el A4 que se usan): cuantas se leyeron del disco, cuantas se escribieron, las comprobadas
            internal static void Resumen()
            {
                long l = Interlocked.Read(ref Leidas), e = Interlocked.Read(ref Escritas), nv = Interlocked.Read(ref NoValian), cp = Interlocked.Read(ref Comprobadas);
                if (l + e + nv == 0 && !Apagada) return;
                RocolaOs.Apunta(RocolaOsCasillasNombre, "al cerrar: " + l + " portadas leidas ya descomprimidas, " + e + " guardadas, " + cp + " comprobadas ("
                    + Interlocked.Read(ref FallaronComprobacion) + " no dieron lo mismo), " + nv + " que no valian, " + Interlocked.Read(ref SinSitio) + " sin sitio, "
                    + Interlocked.Read(ref Tiradas) + " tiradas; en el disco " + ((Interlocked.Read(ref BytesTuyas) + Interlocked.Read(ref BytesCatalogo)) >> 20) + " MB"
                    + (Apagada ? " (APAGADAS en esta sesion)" : ""));
            }

            // ---------- leer (el lector de portadas) ----------
            // LO QUE SE GUARDA, de donde sale: de la MINIATURA PNG (la de tus discos; y la de un disco del catalogo si quedo una de antes de la 53), o, de un
            // disco del catalogo sin miniatura (desde la 53 no se guarda: L1), de la PORTADA ORIGINAL (la JPEG de su cache, que XP descomprime y achica
            // cada vez). 'Largo' y 'Fecha' son los de ese archivo: si cambia, lo guardado ya no vale.
            internal sealed class Pendiente { internal string Identidad, Portada; internal int Parte; internal bool DeOriginal; internal long Largo, Fecha; }
            internal static SKBitmap Lee(string portada, string identidad, out Pendiente apuntar)
            {
                apuntar = null;
                if (Apagada) return null;
                int parte = ParteDe(identidad);
                if (parte < 0) return null;
                string c = Carpeta;
                if (c == null) return null;
                long largo, fecha; bool deOriginal = false;
                if (!EstadoPng(identidad, out largo, out fecha))
                {
                    // sin miniatura: la de tus discos la hace XP (y la siguiente vez se guarda); la del catalogo no se hace nunca: de la original
                    if (parte != 1 || portada == null || !EstadoPng(portada, out largo, out fecha)) return null;
                    deOriginal = true;
                }
                string ruta = Ruta(c, parte, identidad);
                long m0 = RocolaOsClMide.Empieza();
                SKBitmap b = LeeArchivo(ruta, largo, fecha, deOriginal);
                if (b != null)
                {
                    RocolaOsClMide.Suma(ref RocolaOsClMide.CrudaN, ref RocolaOsClMide.CrudaNs, m0);
                    long n = Interlocked.Increment(ref Leidas);
                    Escritor.Usada(parte, ruta);
                    if (n <= 2 || (n & 255) == 0) Escritor.Comprueba(portada, identidad, deOriginal, ruta, b);
                    return b;
                }
                apuntar = new Pendiente { Identidad = identidad, Portada = portada, Parte = parte, DeOriginal = deOriginal, Largo = largo, Fecha = fecha };
                return null;
            }
            internal static bool EstadoPng(string png, out long largo, out long fecha)
            {
                largo = fecha = 0;
                try
                {
                    FileInfo fi = new FileInfo(png);
                    if (!fi.Exists) return false;
                    largo = fi.Length; fecha = fi.LastWriteTimeUtc.Ticks;
                    return largo > 0;
                }
                catch { return false; }
            }
            [DllImport("libc", SetLastError = true)] private static extern int posix_fadvise(int fd, long desde, long largo, int consejo);
            private const int NoLoNecesito = 4;   // POSIX_FADV_DONTNEED: lo leido no se queda en la memoria del sistema (el mapa ya lo tiene)
            internal static unsafe SKBitmap LeeArchivo(string ruta, long pngLargo, long pngFecha, bool deOriginal)
            {
                SafeFileHandle h;
                try { h = File.OpenHandle(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete); }
                catch { return null; }   // (no esta: lo normal la primera vez)
                SKBitmap b = null;
                using (h)
                {
                    try
                    {
                        if (RandomAccess.GetLength(h) != Cabecera + Puntos) { Interlocked.Increment(ref NoValian); return null; }
                        byte* cab = stackalloc byte[Cabecera];
                        if (RandomAccess.Read(h, new Span<byte>(cab, Cabecera), 0) != Cabecera || !CabeceraVale(cab, pngLargo, pngFecha, deOriginal)) { Interlocked.Increment(ref NoValian); return null; }
                        b = new SKBitmap(new SKImageInfo(Lado, Lado, SKColorType.Bgra8888, SKAlphaType.Premul));
                        IntPtr p = b.GetPixels();
                        if (p == IntPtr.Zero || b.RowBytes != Fila) { b.Dispose(); return null; }
                        int hecho = 0;
                        while (hecho < Puntos)
                        {
                            int r = RandomAccess.Read(h, new Span<byte>((byte*)p + hecho, Puntos - hecho), Cabecera + hecho);
                            if (r <= 0) break;
                            hecho += r;
                        }
                        if (hecho != Puntos || Crc((byte*)p, Puntos) != *(uint*)(cab + 40)) { b.Dispose(); Interlocked.Increment(ref NoValian); return null; }
                        b.NotifyPixelsChanged();
                        try { posix_fadvise((int)h.DangerousGetHandle(), 0, 0, NoLoNecesito); } catch { }
                        SKBitmap listo = b; b = null; return listo;
                    }
                    catch { if (b != null) b.Dispose(); return null; }
                }
            }
            // la cabecera (64 bytes): «RCL1», la version, la huella del decodificador, la medida y la fecha del archivo de donde salio, 256 y 256, el CRC32C de
            // los puntos, el CRC32C de lo de antes, y si salio de la original (1) o de la miniatura (0)
            private static unsafe bool CabeceraVale(byte* c, long largo, long fecha, bool deOriginal)
            {
                return *(uint*)c == Magia && *(int*)(c + 4) == VersionFormato && *(ulong*)(c + 8) == Huella && *(long*)(c + 16) == largo && *(long*)(c + 24) == fecha
                    && *(int*)(c + 32) == Lado && *(int*)(c + 36) == Lado && c[48] == (deOriginal ? 1 : 0) && *(uint*)(c + 44) == Crc(c, 44) && *(uint*)(c + 52) == Crc(c + 48, 4);
            }
            internal static unsafe void LlenaCabecera(byte* c, long largo, long fecha, bool deOriginal, uint crcPuntos)
            {
                new Span<byte>(c, Cabecera).Clear();
                *(uint*)c = Magia; *(int*)(c + 4) = VersionFormato; *(ulong*)(c + 8) = Huella; *(long*)(c + 16) = largo; *(long*)(c + 24) = fecha;
                *(int*)(c + 32) = Lado; *(int*)(c + 36) = Lado; *(uint*)(c + 40) = crcPuntos; *(uint*)(c + 44) = Crc(c, 44);
                c[48] = (byte)(deOriginal ? 1 : 0); *(uint*)(c + 52) = Crc(c + 48, 4);
            }
            // CRC32C (con la instruccion del procesador: el A4 la tiene; si no, la de .NET por tabla)
            internal static unsafe uint Crc(byte* p, int n)
            {
                uint c = 0xFFFFFFFFu; int i = 0;
                if (Sse42.X64.IsSupported) { ulong x = c; for (; i + 8 <= n; i += 8) x = Sse42.X64.Crc32(x, *(ulong*)(p + i)); c = (uint)x; }
                for (; i + 8 <= n; i += 8) c = System.Numerics.BitOperations.Crc32C(c, *(ulong*)(p + i));
                for (; i < n; i++) c = System.Numerics.BitOperations.Crc32C(c, p[i]);
                return ~c;
            }

            // EL ARCHIVO: la cabecera y los puntos, escrito aparte («.t») y cambiado de nombre (sin esperar al disco: un apagon deja uno que no pasa el CRC)
            internal static unsafe bool EscribeArchivo(string ruta, long largo, long fecha, bool deOriginal, byte* puntos)
            {
                byte* cab = stackalloc byte[Cabecera];
                LlenaCabecera(cab, largo, fecha, deOriginal, Crc(puntos, Puntos));
                string tmp = ruta + ".t";
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(ruta));
                    using (SafeFileHandle h = File.OpenHandle(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        RandomAccess.Write(h, new ReadOnlySpan<byte>(cab, Cabecera), 0);
                        RandomAccess.Write(h, new ReadOnlySpan<byte>(puntos, Puntos), Cabecera);
                    }
                    File.Move(tmp, ruta, true);
                    return true;
                }
                catch { try { File.Delete(tmp); } catch { } return false; }
            }

            // g224 (despues de lo de XP): la portada recien descomprimida, a guardar de fondo. De la miniatura: solo si salio de ella (pendiente null: XP no
            // tuvo que hacer una miniatura nueva desde la original). De la original (el catalogo): solo si sigue sin miniatura (XP no guardo una: lo que salio
            // es la original achicada, como siempre). Y el archivo de donde salio, sin cambiar mientras se leia.
            internal static unsafe void Apunta(Pendiente a, SKBitmap thumb, SKBitmap pendienteXp)
            {
                if (a == null || thumb == null || Apagada) return;
                try
                {
                    if (!a.DeOriginal && pendienteXp != null) return;
                    if (thumb.Width != Lado || thumb.Height != Lado || thumb.ColorType != SKColorType.Bgra8888 || thumb.AlphaType != SKAlphaType.Premul || thumb.RowBytes != Fila) return;
                    long largo, fecha, l2, f2;
                    if (!EstadoPng(a.DeOriginal ? a.Portada : a.Identidad, out largo, out fecha) || largo != a.Largo || fecha != a.Fecha) return;
                    if (a.DeOriginal && EstadoPng(a.Identidad, out l2, out f2)) return;
                    IntPtr p = thumb.GetPixels();
                    if (p == IntPtr.Zero) return;
                    Escritor.Encola(a, (byte*)p);
                }
                catch { }
            }

            // ---------- el escritor (un hilo de fondo, nice 19) ----------
            internal static class Escritor
            {
                private sealed class Trabajo { internal Pendiente A; internal IntPtr Puntos; internal string Comprueba, Portada, Ruta; internal bool DeOriginal; }
                private static readonly Queue<Trabajo> cola = new Queue<Trabajo>();
                private static readonly Stack<IntPtr> libres = new Stack<IntPtr>();
                private static readonly object cerrojo = new object();
                private static Thread hilo;
                private const int MaxTocados = 20000;   // (los archivos cuyo uso se apunta en el disco, por sesion: unos 2 MB como mucho)
                private const int MaxCola = 16, MaxLibres = 4;   // 4 MB de puntos esperando como mucho (y 1 MB de repuesto); si no cabe, esa no se guarda (la siguiente vez se guardara)
                // lo que hay en cada parte: nombre -> (bytes, ultimo uso)
                private static readonly Dictionary<string, long>[] bytes = { new Dictionary<string, long>(StringComparer.Ordinal), new Dictionary<string, long>(StringComparer.Ordinal) };
                private static readonly Dictionary<string, long>[] uso = { new Dictionary<string, long>(StringComparer.Ordinal), new Dictionary<string, long>(StringComparer.Ordinal) };
                private static readonly HashSet<string> tocadosHoy = new HashSet<string>(StringComparer.Ordinal);
                private static bool contado;   // ya se recorrio lo que habia
                private static long[] total = new long[2];

                internal static unsafe void Encola(Pendiente a, byte* origen)
                {
                    IntPtr m;
                    lock (cerrojo)
                    {
                        if (cola.Count >= MaxCola) return;
                        m = libres.Count > 0 ? libres.Pop() : (IntPtr)NativeMemory.Alloc((nuint)Puntos);
                    }
                    Buffer.MemoryCopy(origen, (void*)m, Puntos, Puntos);
                    lock (cerrojo) { cola.Enqueue(new Trabajo { A = a, Puntos = m }); Arranca(); Monitor.Pulse(cerrojo); }
                }
                internal static unsafe void Comprueba(string portada, string identidad, bool deOriginal, string ruta, SKBitmap leido)
                {
                    IntPtr m;
                    lock (cerrojo)
                    {
                        if (cola.Count >= MaxCola) return;
                        m = libres.Count > 0 ? libres.Pop() : (IntPtr)NativeMemory.Alloc((nuint)Puntos);
                    }
                    Buffer.MemoryCopy((void*)leido.GetPixels(), (void*)m, Puntos, Puntos);
                    lock (cerrojo) { cola.Enqueue(new Trabajo { Comprueba = identidad, Portada = portada, DeOriginal = deOriginal, Ruta = ruta, Puntos = m }); Arranca(); Monitor.Pulse(cerrojo); }
                }
                internal static void Usada(int parte, string ruta)
                {
                    lock (cerrojo)
                    {
                        string n = Path.GetFileName(ruta);
                        if (uso[parte].ContainsKey(n)) uso[parte][n] = DateTime.UtcNow.Ticks;
                        if (tocadosHoy.Count < MaxTocados && tocadosHoy.Add(ruta)) { cola.Enqueue(new Trabajo { Ruta = ruta }); Arranca(); Monitor.Pulse(cerrojo); }   // (el uso, al archivo: una vez por sesion como mucho, y solo si tiene mas de un dia)
                    }
                }
                private static void Arranca()
                {
                    if (hilo != null) return;
                    hilo = RocolaOs.Hilo("casillas-listas", Bucle);
                }
                private static void Bucle()
                {
                    while (true)
                    {
                        Trabajo t;
                        lock (cerrojo)
                        {
                            while (cola.Count == 0) Monitor.Wait(cerrojo);
                            t = cola.Dequeue();
                        }
                        try
                        {
                            string c = Carpeta;
                            if (!contado && c != null) { Cuenta(c); contado = true; }
                            if (t.Comprueba != null) HazComprobacion(t);
                            else if (t.A != null) { if (c != null && !Apagada) Escribe(c, t); }
                            else if (t.Ruta != null) Toca(t.Ruta);
                        }
                        catch (Exception ex) { RocolaOs.Falla(RocolaOsCasillasNombre, "escribir", ex); }
                        finally { if (t.Puntos != IntPtr.Zero) lock (cerrojo) { if (libres.Count < MaxLibres) libres.Push(t.Puntos); else unsafe { NativeMemory.Free((void*)t.Puntos); } } }
                    }
                }
                private static void Toca(string ruta)
                {
                    try { FileInfo fi = new FileInfo(ruta); if (fi.Exists && DateTime.UtcNow - fi.LastWriteTimeUtc > TimeSpan.FromDays(1)) fi.LastWriteTimeUtc = DateTime.UtcNow; } catch { }
                }
                // lo que ya hay (una vez por sesion, de fondo): los tamanos y la fecha de cada archivo, y se quitan los «.t» de un apagon
                private static void Cuenta(string c)
                {
                    long ta = 0;
                    for (int p = 0; p < 2; p++)
                    {
                        string d = Path.Combine(c, partes[p]);
                        long s = 0;
                        try
                        {
                            Directory.CreateDirectory(d);
                            foreach (FileInfo fi in new DirectoryInfo(d).EnumerateFiles())
                            {
                                if (fi.Name.EndsWith(".t", StringComparison.Ordinal)) { try { fi.Delete(); } catch { } continue; }
                                if (!fi.Name.EndsWith(".rc1", StringComparison.Ordinal)) continue;
                                lock (cerrojo) { bytes[p][fi.Name] = fi.Length; uso[p][fi.Name] = fi.LastWriteTimeUtc.Ticks; }
                                s += fi.Length;
                            }
                        }
                        catch { }
                        total[p] = s; ta += s;
                    }
                    Interlocked.Exchange(ref BytesTuyas, total[0]); Interlocked.Exchange(ref BytesCatalogo, total[1]);
                    RocolaOs.Apunta(RocolaOsCasillasNombre, "portadas listas en el disco: " + bytes[0].Count + " tuyas y " + bytes[1].Count + " del catalogo, " + (ta >> 20) + " MB");
                }
                private static unsafe void Escribe(string c, Trabajo t)
                {
                    int p = t.A.Parte; long tam = Cabecera + Puntos;
                    string ruta = Ruta(c, p, t.A.Identidad), n = Path.GetFileName(ruta);
                    long ya; lock (cerrojo) bytes[p].TryGetValue(n, out ya);
                    if (!HaySitio(c, tam - ya)) { Interlocked.Increment(ref SinSitio); return; }
                    HazSitioEnParte(c, p, tam - ya, p == 0 ? TopeTuyas : TopeCatalogo);
                    long m0 = RocolaOsClMide.Empieza();
                    if (!EscribeArchivo(ruta, t.A.Largo, t.A.Fecha, t.A.DeOriginal, (byte*)t.Puntos)) return;
                    RocolaOsClMide.Suma(ref RocolaOsClMide.EscN, ref RocolaOsClMide.EscNs, m0);
                    if (RocolaOsClMide.Activa) Interlocked.Add(ref RocolaOsClMide.EscBytes, tam);
                    lock (cerrojo) { bytes[p][n] = tam; uso[p][n] = DateTime.UtcNow.Ticks; }
                    total[p] += tam - ya;
                    Interlocked.Exchange(ref BytesTuyas, total[0]); Interlocked.Exchange(ref BytesCatalogo, total[1]);
                    Interlocked.Increment(ref Escritas);
                }
                // QUE NO SE LE QUITE SITIO A NADIE: libres la reserva de la cache de portadas del catalogo (4 GB), lo que a esa cache le falta para su tope
                // (2 GB) y 256 MB. Si no hay, se tiran de lo nuestro (primero lo del catalogo) hasta volver; si aun asi no, no se escribe.
                private static long sitioMirado = long.MinValue / 2; private static long libreMirado;
                private static bool HaySitio(string c, long falta)
                {
                    long ahora = Environment.TickCount64;
                    if (carpetaPrueba != null)
                    {
                        // (pruebas, ROCOLA_CASILLAS_CARPETA) sin la reserva de la cache de portadas, pero sin llenar nunca el disco: 1 GB libre
                        if (ahora - sitioMirado >= 5000) { sitioMirado = ahora; try { libreMirado = new DriveInfo(c).AvailableFreeSpace; } catch { libreMirado = -1; } }
                        if (libreMirado - falta >= (1L << 30)) { libreMirado -= falta; return true; }
                        return false;
                    }
                    if (ahora - sitioMirado >= 5000)
                    {
                        sitioMirado = ahora; long tot, lib;
                        libreMirado = DatosGrandes.Ocupacion(out tot, out lib) ? lib : -1;
                    }
                    if (libreMirado < 0) return false;
                    long cache = RocolaOsPgPortadas.BytesEnDisco;
                    long pide = LibreCache + Math.Max(0, TopeCache - cache) + DatosGrandes.ReservaBytes;
                    if (libreMirado - falta >= pide) { libreMirado -= falta; return true; }
                    long tirar = pide - (libreMirado - falta);
                    long t1 = Recorta(c, 1, tirar); if (t1 < tirar) t1 += Recorta(c, 0, tirar - t1);
                    libreMirado += t1;
                    if (libreMirado - falta >= pide) { libreMirado -= falta; return true; }
                    return false;
                }
                private static void HazSitioEnParte(string c, int p, long falta, long tope)
                {
                    if (total[p] + falta > tope) Recorta(c, p, total[p] + falta - tope);
                }
                // tira de la parte 'p' los que hace mas que no se usan hasta 'cuanto' bytes; devuelve lo tirado
                // (la 59, rend-pantalla-2) POR TANDAS: se tiran hasta TandaDeMas de mas (sin pasar de la cuarta parte de lo que hay), asi la
                // lista entera se ordena una vez cada tantas portadas y no en cada una. La lista se reusa (no pide memoria en cada vez)
                private const long TandaDeMas = 64L << 20;
                private static readonly List<KeyValuePair<string, long>> porUso = new List<KeyValuePair<string, long>>();
                private static readonly Comparison<KeyValuePair<string, long>> masViejo = delegate (KeyValuePair<string, long> x, KeyValuePair<string, long> y) { return x.Value.CompareTo(y.Value); };
                internal static long Ordenaciones;
                private static long Recorta(string c, int p, long cuanto)
                {
                    if (cuanto <= 0) return 0;
                    cuanto = Math.Max(cuanto, Math.Min(cuanto + TandaDeMas, total[p] / 4));
                    porUso.Clear();
                    lock (cerrojo) porUso.AddRange(uso[p]);
                    porUso.Sort(masViejo);
                    Ordenaciones++;
                    long hecho = 0;
                    foreach (KeyValuePair<string, long> e in porUso)
                    {
                        if (hecho >= cuanto) break;
                        long b; lock (cerrojo) { if (!bytes[p].TryGetValue(e.Key, out b)) continue; }
                        try { File.Delete(Path.Combine(c, partes[p], e.Key)); } catch { continue; }
                        lock (cerrojo) { bytes[p].Remove(e.Key); uso[p].Remove(e.Key); }
                        total[p] -= b; hecho += b; Interlocked.Increment(ref Tiradas);
                    }
                    porUso.Clear();
                    Interlocked.Exchange(ref BytesTuyas, total[0]); Interlocked.Exchange(ref BytesCatalogo, total[1]);
                    return hecho;
                }
                // (solo pruebas, sin el hilo que escribe) mete un archivo de 'tam' bytes con el ultimo uso 'ticks', con un tope de mentira
                internal static void PruebaMete(string c, string nombre, int tam, long ticks, long tope)
                {
                    HazSitioEnParte(c, 0, tam, tope);
                    string d = Path.Combine(c, partes[0]); Directory.CreateDirectory(d);
                    File.WriteAllBytes(Path.Combine(d, nombre), new byte[tam]);
                    lock (cerrojo) { bytes[0][nombre] = tam; uso[0][nombre] = ticks; }
                    total[0] += tam;
                }
                internal static long PruebaTotal { get { return total[0]; } }
                internal static void PruebaVacia() { lock (cerrojo) { bytes[0].Clear(); uso[0].Clear(); } total[0] = 0; Ordenaciones = 0; }
                // POR SI ACASO: la portada descomprimida como siempre (lo de XP, DecodeCoverCore como el lector) contra lo leido. Si no es igual, se apaga y se
                // borra todo.
                private static unsafe void HazComprobacion(Trabajo t)
                {
                    SKBitmap pend;
                    SKBitmap x = DecodeCoverCore(t.Portada ?? t.Comprueba, t.Comprueba, true, false, out pend);
                    try
                    {
                        if (x == null || (!t.DeOriginal && pend != null)) return;   // (la miniatura ya no se pudo leer como tal: nada que comparar)
                        Interlocked.Increment(ref Comprobadas);
                        bool igual = x != null && x.Width == Lado && x.Height == Lado && x.RowBytes == Fila && x.ColorType == SKColorType.Bgra8888 && x.AlphaType == SKAlphaType.Premul
                            && new ReadOnlySpan<byte>((void*)x.GetPixels(), Puntos).SequenceEqual(new ReadOnlySpan<byte>((void*)t.Puntos, Puntos));
                        if (!igual)
                        {
                            Interlocked.Increment(ref FallaronComprobacion);
                            Apagada = true;
                            RocolaOs.Apunta(RocolaOsCasillasNombre, "OJO: una portada guardada no dio los mismos puntos que su PNG (" + Path.GetFileName(t.Ruta) + "): se dejan de usar en esta sesion y se borran");
                            string c = Carpeta;
                            if (c != null) for (int p = 0; p < 2; p++) { try { Directory.Delete(Path.Combine(c, partes[p]), true); } catch { } lock (cerrojo) { bytes[p].Clear(); uso[p].Clear(); } total[p] = 0; }
                            Interlocked.Exchange(ref BytesTuyas, 0); Interlocked.Exchange(ref BytesCatalogo, 0);
                        }
                    }
                    finally { if (x != null) x.Dispose(); if (pend != null) pend.Dispose(); }
                }
            }

            private static ulong Fnv64(string s)
            {
                ulong h = 14695981039346656037UL;
                foreach (char ch in s) { h ^= ch; h *= 1099511628211UL; }
                return h;
            }

            // ---------- la prueba: rocola-xp --prueba-casillas-listas CARPETA_DE_MINIATURAS [N] ----------
            internal static int Prueba(string[] a)
            {
                return PruebaCasillas(a);
            }
            // (la 59) rocola-xp --prueba-casillas-recorte: con un tope de mentira de 100 portadas se meten 1000; se cuentan las veces que se
            // ordena, quedan las ultimas usadas y los bytes apuntados son la suma de los archivos
            internal static int PruebaRecorte(string[] a)
            {
                int bien = 0, mal = 0;
                Action<string, bool> si = (que, ok) => { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; };
                string c = Path.Combine(Path.GetTempPath(), "rocola-recorte-" + Guid.NewGuid().ToString("N"));
                try
                {
                    const int tam = 1000; const long tope = 100L * tam;
                    Escritor.PruebaVacia();
                    long mayor = 0;
                    for (int i = 0; i < 1000; i++) { Escritor.PruebaMete(c, "p" + i.ToString("0000") + ".rc1", tam, i + 1, tope); mayor = Math.Max(mayor, Escritor.PruebaTotal); }
                    long suma = 0; int quedan = 0, viejas = 0;
                    foreach (FileInfo fi in new DirectoryInfo(Path.Combine(c, partes[0])).EnumerateFiles()) { suma += fi.Length; quedan++; }
                    for (int i = 1000 - quedan; i < 1000; i++) if (!File.Exists(Path.Combine(c, partes[0], "p" + i.ToString("0000") + ".rc1"))) viejas++;
                    si("se ordeno " + Escritor.Ordenaciones + " veces para 1000 portadas (antes, 900)", Escritor.Ordenaciones > 0 && Escritor.Ordenaciones <= 45);
                    si("nunca pasa del tope (" + mayor + " de " + tope + " bytes)", mayor <= tope);
                    si("quedan las usadas hace menos (" + quedan + ")", quedan >= 74 && quedan <= 100 && viejas == 0);
                    si("los bytes apuntados son los de los archivos (" + suma + ")", suma == Escritor.PruebaTotal);
                }
                finally { Escritor.PruebaVacia(); try { Directory.Delete(c, true); } catch { } }
                Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal");
                return mal == 0 ? 0 : 1;
            }
        }
    }
}
