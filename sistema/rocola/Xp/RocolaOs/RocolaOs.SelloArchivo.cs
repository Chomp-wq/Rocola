// EL SELLO DE UN ARCHIVO SIN UN FileInfo (la 55, encargo PM; HUECOS5 a de la segunda ronda). Los repasos de fondo miran cada cancion de la
// biblioteca al arrancar y cada 24 h (los huecos, las letras de los MP3) o cada hora (las copias) y, para la medida, cada cancion al filtrar el
// repaso: con 118 000 canciones eran 118 000 FileInfo por pasada (el objeto, su ruta completa y lo que guarda: ~250 bytes cada uno, ~30 MB de
// basura por pasada) solo para saber si el archivo existe, cuanto mide y sus fechas.
// Aqui lo mismo con UNA llamada al sistema (statx sin seguir el enlace del final, como el lstat que hace .NET por dentro: FileStatus.Unix.cs,
// SystemNative_LStat) y sin reservar nada (la ruta en UTF-8 en la pila). LOS MISMOS NUMEROS que da .NET en Linux:
//   - existe: un archivo normal (S_IFREG); si no esta (ENOENT, ENOTDIR), no existe;
//   - Length: st_size; LastWriteTimeUtc.Ticks: 621 355 968 000 000 000 + segundos x 10 000 000 + nanosegundos / 100 (DateTimeOffset.FromUnixTimeSeconds
//     y AddTicks de los nanosegundos / 100, en UnixTimeToDateTimeOffset);
//   - CreationTimeUtc.Ticks: Linux no le da a .NET la fecha de creacion (sin statx, «until we use statx() instead»): la mas vieja entre la de
//     modificacion (mtime) y la del cambio de estado (ctime), comparando segundos y despues nanosegundos.
// CUALQUIER OTRA COSA (un enlace, una carpeta, otro tipo de archivo, otro error del sistema, una ruta que .NET normalizaria -relativa, con «//»,
// «/./», «/../» o «/» al final-, una letra «\0», una fecha fuera de lo que cabe en un DateTime, o statx que no conteste lo pedido) se mira como
// antes, con FileInfo: el resultado es SIEMPRE el de FileInfo. Comprobado con las 117 935 rutas de la biblioteca del banco (--prueba-tablas-orden sello).
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Rocola
{
    internal static unsafe class RocolaOsSelloArchivo
    {
        private const int AT_FDCWD = -100, AT_SYMLINK_NOFOLLOW = 0x100;
        private const uint STATX_TYPE = 0x1, STATX_MTIME = 0x40, STATX_CTIME = 0x80, STATX_SIZE = 0x200, Pide = STATX_TYPE | STATX_MTIME | STATX_CTIME | STATX_SIZE;
        private const int S_IFMT = 0xF000, S_IFREG = 0x8000;
        private const int ENOENT = 2, ENOTDIR = 20;
        private const long EpocaTicks = 621355968000000000L, MinSeg = -62135596800L, MaxSeg = 253402300799L - 1;   // (lo que acepta FromUnixTimeSeconds, con un segundo de margen para AddTicks)
        // struct statx de linux/stat.h (256 bytes, la misma en todas las arquitecturas): solo lo que se lee
        [StructLayout(LayoutKind.Explicit, Size = 256)]
        private struct Statx
        {
            [FieldOffset(0)] public uint Mascara;
            [FieldOffset(28)] public ushort Modo;
            [FieldOffset(40)] public ulong Tam;
            [FieldOffset(96)] public long CSeg; [FieldOffset(104)] public uint CNano;
            [FieldOffset(112)] public long MSeg; [FieldOffset(120)] public uint MNano;
        }
        [DllImport("libc", EntryPoint = "statx", SetLastError = true)] private static extern int statx(int dirfd, byte* ruta, int banderas, uint mascara, Statx* buf);
        private static volatile bool sinStatx;   // (un sistema sin statx: todo como antes)
        internal static long Rapidas, Lentas;    // (para las pruebas: cuantas se miraron con statx y cuantas con FileInfo)

        // COMO «new FileInfo(ruta)» con Exists, Length, CreationTimeUtc.Ticks y LastWriteTimeUtc.Ticks: false si no existe (o si FileInfo lanzaria)
        internal static bool Mira(string ruta, out long largo, out long creada, out long escrita)
        {
            largo = creada = escrita = 0;
            int r = Rapida(ruta, out largo, out creada, out escrita);
            if (r >= 0) { Rapidas++; return r == 1; }
            Lentas++;
            largo = creada = escrita = 0;
            try
            {
                FileInfo f = new FileInfo(ruta);
                if (!f.Exists) return false;
                largo = f.Length; creada = f.CreationTimeUtc.Ticks; escrita = f.LastWriteTimeUtc.Ticks;
                return true;
            }
            catch { return false; }
        }
        // 1 existe (y los numeros), 0 no existe, -1 hay que preguntarle a FileInfo
        private static int Rapida(string ruta, out long largo, out long creada, out long escrita)
        {
            largo = creada = escrita = 0;
            if (sinStatx || !Limpia(ruta)) return -1;
            int max = Encoding.UTF8.GetMaxByteCount(ruta.Length) + 1;
            if (max > 4096) return -1;
            byte* b = stackalloc byte[max];
            int n = Encoding.UTF8.GetBytes(ruta, new Span<byte>(b, max - 1));
            b[n] = 0;
            Statx st;
            if (statx(AT_FDCWD, b, AT_SYMLINK_NOFOLLOW, Pide, &st) != 0)
            {
                int e = Marshal.GetLastPInvokeError();
                if (e == ENOENT || e == ENOTDIR) return 0;
                if (e == 38 /* ENOSYS */) sinStatx = true;
                return -1;
            }
            if ((st.Mascara & Pide) != Pide || (st.Modo & S_IFMT) != S_IFREG) return -1;
            if (st.MSeg < MinSeg || st.MSeg > MaxSeg || st.CSeg < MinSeg || st.CSeg > MaxSeg || st.Tam > long.MaxValue) return -1;
            largo = (long)st.Tam;
            escrita = Ticks(st.MSeg, st.MNano);
            bool mAntes = st.MSeg < st.CSeg || (st.MSeg == st.CSeg && st.MNano < st.CNano);
            creada = mAntes ? escrita : Ticks(st.CSeg, st.CNano);
            return 1;
        }
        private static long Ticks(long seg, uint nano) { return EpocaTicks + seg * TimeSpan.TicksPerSecond + nano / 100; }
        // una ruta que .NET no cambia al hacerla completa (Path.GetFullPath, TrimEndingDirectorySeparator): absoluta, sin «//», «/./», «/../», sin «.» o
        // «..» al final, sin «/» al final y sin «\0»
        private static bool Limpia(string r)
        {
            if (string.IsNullOrEmpty(r) || r[0] != '/' || r.Length < 2 || r[r.Length - 1] == '/') return false;
            for (int i = 0; i < r.Length; i++)
            {
                char c = r[i];
                if (c == '\0') return false;
                if (c != '/') continue;
                int k = i + 1;
                if (k < r.Length && r[k] == '/') return false;
                if (k < r.Length && r[k] == '.')
                {
                    if (k + 1 == r.Length || r[k + 1] == '/') return false;
                    if (r[k + 1] == '.' && (k + 2 == r.Length || r[k + 2] == '/')) return false;
                }
            }
            return true;
        }
    }
}
