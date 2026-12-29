// ROCOLA OS (la 68, arranque) LA TABLA DE ARCHIVOS DEL DISCO, LEIDA DE CORRIDO. Comprobar la musica pregunta al disco NTFS por cada archivo y cada carpeta, y sus
// fichas estan en la tabla de archivos ($MFT): ntfs3 las leia de 4 KB en 4 KB y en desorden. Antes de la primera comprobacion de la sesion se lee la tabla entera,
// en orden, del dispositivo: se queda en la memoria del nucleo (la misma que usa ntfs3) y casi todas esas lecturas sueltas sobran. SOLO LEE (el dispositivo se abre
// de lectura), con prioridad baja de disco, con tope de tamano, de tiempo y de memoria libre; si algo no cuadra, no se lee nada mas y todo sigue como antes.
// ROCOLA_MFT=0 la quita; ROCOLA_MFT=archivo lee esa imagen (pruebas).
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Rocola
{
    internal static class RocolaOsMft
    {
        internal const long TopeBytes = 768L << 20;
        internal const int TopeMs = 5000;
        private const long MemoriaDeSobra = 256L << 20;

        // una tira de la lista de montajes (/proc/self/mountinfo)
        internal struct Montaje { internal string Punto, Tipo, Origen; }
        internal static List<Montaje> Montajes()
        {
            List<Montaje> r = new List<Montaje>();
            try
            {
                foreach (string l in File.ReadAllLines("/proc/self/mountinfo"))
                {
                    int g = l.IndexOf(" - ", StringComparison.Ordinal); if (g < 0) continue;
                    string[] a = l.Substring(0, g).Split(' '), b = l.Substring(g + 3).Split(' ');
                    if (a.Length < 5 || b.Length < 2) continue;
                    r.Add(new Montaje { Punto = Des(a[4]), Tipo = b[0], Origen = Des(b[1]) });
                }
            }
            catch { }
            return r;
        }
        private static string Des(string s) { return s.Replace("\\040", " ").Replace("\\011", "\t").Replace("\\012", "\n").Replace("\\134", "\\"); }
        // el montaje donde vive la ruta (el de punto mas largo; el ultimo montado si empatan)
        internal static bool De(List<Montaje> l, string ruta, out Montaje m)
        {
            m = default(Montaje); int largo = -1;
            string r = Path.GetFullPath(ruta);
            foreach (Montaje x in l)
            {
                string p = x.Punto;
                if (p != "/" && !(r == p || (r.StartsWith(p, StringComparison.Ordinal) && r.Length > p.Length && r[p.Length] == '/'))) continue;
                if (p.Length >= largo) { largo = p.Length; m = x; }
            }
            return largo >= 0;
        }

        // (el hilo de la biblioteca, antes de comprobarla) las tablas de los discos NTFS de estas carpetas
        internal static void Adelanta(List<string> raices)
        {
            string env = Environment.GetEnvironmentVariable("ROCOLA_MFT");
            if (env == "0") return;
            try
            {
                List<string> discos = new List<string>();
                if (!string.IsNullOrEmpty(env)) discos.Add(env);
                else
                {
                    List<Montaje> mt = Montajes();
                    foreach (string r in raices)
                    {
                        Montaje m;
                        if (De(mt, r, out m) && (m.Tipo == "ntfs3" || m.Tipo == "ntfs" || m.Tipo == "fuseblk") && m.Origen.StartsWith("/dev/", StringComparison.Ordinal) && !discos.Contains(m.Origen))
                            discos.Add(m.Origen);
                    }
                }
                long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                foreach (string d in discos)
                {
                    int queda = TopeMs - (int)RocolaOs.Ms(t0); if (queda <= 0) break;
                    Lee(d, TopeBytes, queda);
                }
            }
            catch (Exception ex) { RocolaOs.Apunta("arr68", "la tabla de archivos del disco no se pudo leer de corrido (" + ex.GetType().Name + "): se comprueba como siempre"); }
        }

        [DllImport("libc", EntryPoint = "syscall", SetLastError = true)] private static extern long Llamada(long numero, long a, long b, long c);
        private const long IoprioSet = 251, IoprioGet = 252;

        private static long Disponible()
        {
            try
            {
                foreach (string l in File.ReadLines("/proc/meminfo"))
                    if (l.StartsWith("MemAvailable:", StringComparison.Ordinal)) return long.Parse(l.Substring(13).Trim().Split(' ')[0], System.Globalization.CultureInfo.InvariantCulture) << 10;
            }
            catch { }
            return 0;
        }

        internal struct Resultado { internal long Bytes, Total; internal int Trozos; internal bool Entera; internal string Motivo; }

        internal static Resultado Lee(string disco, long topeBytes, int topeMs)
        {
            Resultado res = default(Resultado);
            long antes = -1;
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            try
            {
                using (SafeFileHandle h = File.OpenHandle(disco, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    try { antes = Llamada(IoprioGet, 1, 0, 0); Llamada(IoprioSet, 1, 0, (2L << 13) | 7); } catch { antes = -1; }   // (la mas baja de las normales, solo este hilo)
                    List<KeyValuePair<long, long>> tiras = Tiras(h, out res.Motivo);
                    if (tiras == null) return res;
                    foreach (KeyValuePair<long, long> x in tiras) res.Total += x.Value;
                    if (res.Total <= 0 || res.Total > topeBytes) { res.Motivo = "la tabla mide " + (res.Total >> 20) + " MB, mas del tope"; return res; }
                    long libre = Disponible();
                    if (libre < res.Total + MemoriaDeSobra) { res.Motivo = "poca memoria libre (" + (libre >> 20) + " MB) para " + (res.Total >> 20) + " MB"; return res; }
                    byte[] b = GC.AllocateUninitializedArray<byte>(1 << 20);
                    foreach (KeyValuePair<long, long> x in tiras)
                    {
                        res.Trozos++;
                        for (long p = 0; p < x.Value;)
                        {
                            if (RocolaOs.Ms(t0) > topeMs) { res.Motivo = "se acabo el tiempo"; return res; }
                            int n = (int)Math.Min(b.Length, x.Value - p);
                            int leidos = RandomAccess.Read(h, b.AsSpan(0, n), x.Key + p);
                            if (leidos <= 0) { res.Motivo = "el disco corto la lectura"; return res; }
                            p += leidos; res.Bytes += leidos;
                        }
                    }
                    res.Entera = true;
                    return res;
                }
            }
            catch (Exception ex) { res.Motivo = ex.GetType().Name; return res; }
            finally
            {
                if (antes >= 0) try { Llamada(IoprioSet, 1, 0, antes); } catch { }
                RocolaOs.Apunta("arr68", "tabla de archivos del disco: " + (res.Bytes >> 10) + " de " + (res.Total >> 10) + " KB leidos de corrido en " + res.Trozos + " trozos, " + (int)RocolaOs.Ms(t0) + " ms"
                    + (res.Entera ? "" : " (" + (res.Motivo ?? "no se leyo") + ")"));
            }
        }

        // las tiras (donde y cuanto, en bytes) del $DATA sin nombre de la ficha 0: la propia tabla. null: no es un NTFS que se entienda
        internal static List<KeyValuePair<long, long>> Tiras(SafeFileHandle h, out string motivo)
        {
            motivo = "no es NTFS";
            byte[] b = new byte[512];
            if (RandomAccess.Read(h, b, 0) != b.Length || !b.AsSpan(3, 8).SequenceEqual("NTFS    "u8)) return null;
            int bps = BitConverter.ToUInt16(b, 11), spc = b[13] > 0x80 ? 1 << (256 - b[13]) : b[13];
            long cl = (long)bps * spc;
            if (bps < 512 || bps > 4096 || spc <= 0 || cl <= 0 || cl > (2 << 20)) return null;
            long lcn = BitConverter.ToInt64(b, 0x30);
            int v = (sbyte)b[0x40]; long rs = v < 0 ? (v < -16 ? 0 : 1L << -v) : v * cl;
            if (rs < 512 || rs > 65536 || lcn <= 0 || lcn > long.MaxValue / cl) return null;
            byte[] r = new byte[rs];
            motivo = "la ficha de la tabla no se entiende";
            if (RandomAccess.Read(h, r, lcn * cl) != r.Length || r[0] != 'F' || r[1] != 'I' || r[2] != 'L' || r[3] != 'E') return null;
            int usa = BitConverter.ToUInt16(r, 4), un = BitConverter.ToUInt16(r, 6);
            if (un < 1 || usa + 2 * un > rs) return null;
            for (int i = 1; i < un; i++)   // (la correccion de sectores: cada 512 bytes)
            {
                int p = i * 512 - 2;
                if (p + 2 > rs || r[p] != r[usa] || r[p + 1] != r[usa + 1]) return null;
                r[p] = r[usa + 2 * i]; r[p + 1] = r[usa + 2 * i + 1];
            }
            List<KeyValuePair<long, long>> tiras = new List<KeyValuePair<long, long>>();
            long o = BitConverter.ToUInt16(r, 20);
            while (o + 24 <= rs)
            {
                uint tipo = BitConverter.ToUInt32(r, (int)o); if (tipo == 0xffffffff) break;
                long largo = BitConverter.ToUInt32(r, (int)o + 4);
                if (largo < 24 || o + largo > rs) return null;
                if (tipo == 0x80 && r[o + 8] != 0 && r[o + 9] == 0 && largo >= 0x40)
                {
                    long q = o + BitConverter.ToUInt16(r, (int)o + 0x20), fin = o + largo, donde = 0;
                    while (q < fin && r[q] != 0)
                    {
                        int nl = r[q] & 15, no = r[q] >> 4; q++;
                        if (nl == 0 || nl > 8 || no > 8 || q + nl + no > fin) return null;
                        long n = 0; for (int i = 0; i < nl; i++) n |= (long)r[q + i] << (8 * i);
                        q += nl;
                        long d = 0; for (int i = 0; i < no; i++) d |= (long)r[q + i] << (8 * i);
                        if (no > 0 && no < 8 && (r[q + no - 1] & 0x80) != 0) d |= -1L << (8 * no);
                        q += no;
                        if (n <= 0 || n > long.MaxValue / cl) return null;
                        if (no == 0) continue;   // (un hueco: nada en el disco)
                        donde += d;
                        if (donde < 0 || donde > long.MaxValue / cl) return null;
                        tiras.Add(new KeyValuePair<long, long>(donde * cl, n * cl));
                    }
                }
                o += largo;
            }
            motivo = "la tabla no dice donde esta";
            return tiras.Count > 0 ? tiras : null;
        }
    }
}
