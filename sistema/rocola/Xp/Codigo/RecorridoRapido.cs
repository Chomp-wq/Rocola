using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
namespace Rocola
{
    internal delegate ListadoCarpeta FuenteListado(string carpeta);
    internal sealed class ListadoCarpeta
    {
        public string[] Archivos;      // rutas completas, en el orden del sistema
        public long[] Largos;          // lo mismo que FileInfo.Length
        public long[] Fechas;          // lo mismo que FileInfo.LastWriteTimeUtc.Ticks
        public string[] Carpetas;      // rutas completas, en el orden del sistema
        public bool[] Atajos;          // lo mismo que (DirectoryInfo.Attributes & ReparsePoint) != 0
    }
    // EN LINUX: aqui XP tiene ListadoWin32, las llamadas de Windows (FindFirstFileW, FindNextFileW y FindClose de kernel32, con su
    // WIN32_FIND_DATA y su FILETIME) para leer una carpeta de una pasada con CLR 2. Con .NET 10 XP recorre con DirectoryInfo.GetFiles, que ya
    // trae los datos de cada entrada en el mismo recorrido (en Linux, readdir): Form1.fuenteListado queda en null (Form1.Biblioteca.cs).
        // EN LINUX: (XP) [StructLayout(LayoutKind.Sequential)]
        // EN LINUX: (XP) private struct Filetime { public uint Bajo; public uint Alto; }
        // EN LINUX: (XP) [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        // EN LINUX: (XP) private struct FindData
        // EN LINUX: (XP) {
            // EN LINUX: (XP) public uint dwFileAttributes;
            // EN LINUX: (XP) public Filetime ftCreationTime, ftLastAccessTime, ftLastWriteTime;
            // EN LINUX: (XP) public uint nFileSizeHigh, nFileSizeLow, dwReserved0, dwReserved1;
            // EN LINUX: (XP) [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string cFileName;
            // EN LINUX: (XP) [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 14)] public string cAlternateFileName;
        // EN LINUX: (XP) }
        // EN LINUX: (XP) [DllImport("kernel32.dll", EntryPoint = "FindFirstFileW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        // EN LINUX: (XP) private static extern IntPtr FindFirstFile(string patron, out FindData datos);
        // EN LINUX: (XP) [DllImport("kernel32.dll", EntryPoint = "FindNextFileW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        // EN LINUX: (XP) private static extern bool FindNextFile(IntPtr buscador, out FindData datos);
        // EN LINUX: (XP) [DllImport("kernel32.dll", SetLastError = true)]
        // EN LINUX: (XP) private static extern bool FindClose(IntPtr buscador);
        // EN LINUX: (XP) private const int ErrorNoHayMas = 18;   // ERROR_NO_MORE_FILES
// EN LINUX: (XP, en blanco)
        // EN LINUX: (XP) // Lo que mide la estructura para Windows (tiene que ser 592 bytes): la bateria firmarapida lo comprueba en cualquier sistema.
        // EN LINUX: (XP) internal static int TamanoEstructura() { return Marshal.SizeOf(typeof(FindData)); }
// EN LINUX: (XP, en blanco)
        // EN LINUX: (XP) internal static bool Disponible()
        // EN LINUX: (XP) { return Environment.OSVersion.Platform == PlatformID.Win32NT && Environment.Version.Major < 4; }
// EN LINUX: (XP, en blanco)
        // EN LINUX: (XP) internal static ListadoCarpeta Lee(string carpeta)
        // EN LINUX: (XP) {
            // EN LINUX: (XP) if (!ListadoCarpeta.RutaNormal(carpeta)) return null;   // solo rutas de unidad o de red, normales
            // EN LINUX: (XP) try { return ListadoCarpeta.Construye(carpeta, Entradas(carpeta)); }
            // EN LINUX: (XP) catch { return null; }   // cualquier fallo: lo de siempre, que lanza el error de siempre
        // EN LINUX: (XP) }
        // EN LINUX: (XP) private static IEnumerable<EntradaListado> Entradas(string carpeta)
        // EN LINUX: (XP) {
            // EN LINUX: (XP) FindData d;
            // EN LINUX: (XP) IntPtr h = FindFirstFile((carpeta[carpeta.Length - 1] == '\\' ? carpeta : carpeta + "\\") + "*", out d);
            // EN LINUX: (XP) if (h == new IntPtr(-1)) throw new IOException("FindFirstFile");   // sin permiso, desaparecida, demasiado larga...
            // EN LINUX: (XP) try
            // EN LINUX: (XP) {
                // EN LINUX: (XP) while (true)
                // EN LINUX: (XP) {
                    // EN LINUX: (XP) EntradaListado e;
                    // EN LINUX: (XP) e.Nombre = d.cFileName; e.Atributos = d.dwFileAttributes;
                    // EN LINUX: (XP) e.FechaEscritura = ((long)d.ftLastWriteTime.Alto << 32) | d.ftLastWriteTime.Bajo;
                    // EN LINUX: (XP) e.Largo = ((long)d.nFileSizeHigh << 32) | d.nFileSizeLow;
                    // EN LINUX: (XP) yield return e;
                    // EN LINUX: (XP) if (!FindNextFile(h, out d))
                    // EN LINUX: (XP) {
                        // EN LINUX: (XP) if (Marshal.GetLastWin32Error() != ErrorNoHayMas) throw new IOException("FindNextFile");
                        // EN LINUX: (XP) yield break;
                    // EN LINUX: (XP) }
                // EN LINUX: (XP) }
            // EN LINUX: (XP) }
            // EN LINUX: (XP) finally { FindClose(h); }
        // EN LINUX: (XP) }
    // EN LINUX: (XP) }
}
