using System;
using System.Collections.Generic;
using System.IO;
namespace Rocola
{
    public partial class Form1
    {
        // Solo durante el worker de biblioteca; nunca persiste entre escaneos.
        private ScanDirectoryMemo scanDirectoryMemo;
        private sealed class ScanDirectoryMemo
        {
            internal static readonly int MaxDirectories = RocolaOs.Activo ? 65536 : 2048, MaxPaths = RocolaOs.Activo ? 600000 : 32768;   // ROCOLA OS g3984: (XP) internal const int MaxDirectories = 2048, MaxPaths = 32768; — (la 68) la memoria del recorrido alcanza para toda la biblioteca: el dia que cambia la musica no se lista el disco otra vez (se suelta al acabar)
            internal static readonly long MaxBytes = (RocolaOs.Activo ? 96L : 8L) * 1024 * 1024;   // ROCOLA OS g3985: (XP) internal const long MaxBytes = 8L * 1024 * 1024; — (la 68) idem, su tope en bytes
            private sealed class Entry
            {
                internal long Stamp, Bytes;
                internal string[] Files, Subdirs;
            }
            private readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
            internal long Bytes;
            internal int Paths, Hits, Misses;
            internal bool CanCapture(int files)
            { return entries.Count < MaxDirectories && files <= MaxPaths - Paths && Bytes < MaxBytes; }
            internal void Remember(string dir, long stamp, string[] files, string[] subdirs)
            {
                if (!CanCapture(files.Length + subdirs.Length) || entries.ContainsKey(dir)) return;
                long bytes = 192L + dir.Length * 2L;
                for (int i = 0; i < files.Length; i++) bytes += 40L + files[i].Length * 2L;
                for (int i = 0; i < subdirs.Length; i++) bytes += 40L + subdirs[i].Length * 2L;
                if (bytes > MaxBytes - Bytes) return;
                // Files ya es una copia privada. Subdirs se ordenara para la firma: conservar orden original.
                entries.Add(dir, new Entry { Stamp = stamp, Bytes = bytes, Files = files, Subdirs = (string[])subdirs.Clone() });
                Bytes += bytes; Paths += files.Length + subdirs.Length;
            }
            internal bool Take(string dir, out string[] files, out string[] subdirs)
            {
                files = subdirs = null;
                Entry entry;
                string full;
                try { full = Path.GetFullPath(dir); } catch { Misses++; return false; }
                if (!entries.TryGetValue(full, out entry)) { Misses++; return false; }
                entries.Remove(full); Bytes -= entry.Bytes; Paths -= entry.Files.Length + entry.Subdirs.Length;
                // No reutilizar nombres si hubo altas/bajas/renombres desde la enumeracion.
                try { if (Directory.GetLastWriteTimeUtc(full).Ticks != entry.Stamp) { Misses++; return false; } }
                catch { Misses++; return false; }
                files = entry.Files; subdirs = entry.Subdirs; Hits++; return true;
            }
            internal void Clear() { entries.Clear(); Bytes = 0; Paths = 0; }
        }

        private string RootsSigForScan(List<string> roots)
        {
            RocolaOsCarpetasEmpieza(); System.Text.StringBuilder value = new System.Text.StringBuilder();   // ROCOLA OS g3986: (XP) System.Text.StringBuilder value = new System.Text.StringBuilder(); — (la 68) las carpetas que la firma va viendo, con su fecha (RocolaOs/RocolaOs.Arranque68.cs)
            for (int i = 0; i < roots.Count; i++)
            {
                if (i > 0) value.Append('|');
                value.Append(RootSigCaptured(roots[i], scanDirectoryMemo));
            }
            RocolaOsCarpetasAcaba(); return value.ToString();   // ROCOLA OS g3987: (XP) return value.ToString(); — (la 68) idem, al acabar
        }
    }
}
