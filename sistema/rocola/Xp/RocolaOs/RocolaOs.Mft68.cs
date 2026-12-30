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
        private const int TopeTiras = 100000, TopeLista = 1 << 20;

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
                    long mide; List<KeyValuePair<long, long>> tiras = Tiras(h, out mide, out res.Motivo);
                    if (tiras == null) return res;
                    long hallado = 0; foreach (KeyValuePair<long, long> x in tiras) hallado += x.Value;
                    res.Total = Math.Max(mide, hallado);   // (lo que la propia ficha dice que mide, aunque no se sepa donde esta todo)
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
                    res.Entera = res.Bytes >= res.Total;
                    if (!res.Entera) res.Motivo = "la tabla esta muy partida y no se sabe donde esta toda";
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

        // las tiras (donde y cuanto, en bytes) del $DATA sin nombre de la ficha 0 (la propia tabla) y cuanto dice que mide. Con la tabla muy partida, el resto de sus
        // tiras esta en otras fichas, que nombra la lista de atributos (0x20). null: no es un NTFS que se entienda
        internal static List<KeyValuePair<long, long>> Tiras(SafeFileHandle h, out long mide, out string motivo)
        {
            mide = 0;
            motivo = "no es NTFS";
            byte[] b = new byte[512];
            if (RandomAccess.Read(h, b, 0) != b.Length || !b.AsSpan(3, 8).SequenceEqual("NTFS    "u8)) return null;
            int bps = BitConverter.ToUInt16(b, 11), spc = b[13] > 0x80 ? 1 << (256 - b[13]) : b[13];
            long cl = (long)bps * spc;
            if (bps < 512 || bps > 4096 || spc <= 0 || cl <= 0 || cl > (2 << 20)) return null;
            long lcn = BitConverter.ToInt64(b, 0x30);
            int v = (sbyte)b[0x40]; long rs = v < 0 ? (v < -16 ? 0 : 1L << -v) : v * cl;
            if (rs < 512 || rs > 65536 || lcn <= 0 || lcn > long.MaxValue / cl) return null;
            motivo = "la ficha de la tabla no se entiende";
            byte[] r = Ficha(h, lcn * cl, (int)rs); if (r == null) return null;
            List<KeyValuePair<long, long>> tiras = new List<KeyValuePair<long, long>>();
            byte[] lista = null;
            long o = BitConverter.ToUInt16(r, 20);
            while (o + 24 <= rs)
            {
                uint tipo = BitConverter.ToUInt32(r, (int)o); if (tipo == 0xffffffff) break;
                long largo = BitConverter.ToUInt32(r, (int)o + 4);
                if (largo < 24 || o + largo > rs) return null;
                if (tipo == 0x80 && r[o + 8] != 0 && r[o + 9] == 0 && largo >= 0x40)
                {
                    if (BitConverter.ToInt64(r, (int)o + 0x10) == 0) mide = BitConverter.ToInt64(r, (int)o + 0x30);
                    if (!Pares(r, o, largo, cl, tiras)) return null;
                }
                else if (tipo == 0x20) lista = Lista(h, r, o, largo, cl);
                o += largo;
            }
            motivo = "la tabla no dice donde esta";
            if (tiras.Count == 0) return null;
            // las demas partes, en el orden de la tabla (la lista ya viene asi): cada ficha cae en lo que ya se sabe donde esta
            for (int p = 0; lista != null && p + 0x1a <= lista.Length;)
            {
                int largo = BitConverter.ToUInt16(lista, p + 4); if (largo < 0x1a) break;
                long vcn = BitConverter.ToInt64(lista, p + 8), ficha = BitConverter.ToInt64(lista, p + 0x10) & 0xffffffffffffL;
                if (BitConverter.ToUInt32(lista, p) == 0x80 && lista[p + 6] == 0 && vcn > 0 && ficha > 0 && ficha < (long.MaxValue / rs))
                {
                    long donde = Donde(tiras, ficha * rs, rs); if (donde < 0) break;
                    byte[] x = Ficha(h, donde, (int)rs); if (x == null) break;
                    long q = BitConverter.ToUInt16(x, 20);
                    while (q + 24 <= rs)
                    {
                        uint tipo = BitConverter.ToUInt32(x, (int)q); if (tipo == 0xffffffff) break;
                        long l = BitConverter.ToUInt32(x, (int)q + 4);
                        if (l < 24 || q + l > rs) break;
                        if (tipo == 0x80 && x[q + 8] != 0 && x[q + 9] == 0 && l >= 0x40 && BitConverter.ToInt64(x, (int)q + 0x10) == vcn)
                        { if (!Pares(x, q, l, cl, tiras)) return null; break; }
                        q += l;
                    }
                }
                p += largo;
            }
            return tiras;
        }
        // una ficha, con su correccion de sectores (cada 512 bytes); null si no es una ficha
        private static byte[] Ficha(SafeFileHandle h, long donde, int rs)
        {
            byte[] r = new byte[rs];
            if (RandomAccess.Read(h, r, donde) != r.Length || r[0] != 'F' || r[1] != 'I' || r[2] != 'L' || r[3] != 'E') return null;
            int usa = BitConverter.ToUInt16(r, 4), un = BitConverter.ToUInt16(r, 6);
            if (un < 1 || usa + 2 * un > rs) return null;
            for (int i = 1; i < un; i++)
            {
                int p = i * 512 - 2;
                if (p + 2 > rs || r[p] != r[usa] || r[p + 1] != r[usa + 1]) return null;
                r[p] = r[usa + 2 * i]; r[p + 1] = r[usa + 2 * i + 1];
            }
            return r;
        }
        // los pares (largo, donde) de un atributo no residente; el donde de cada atributo empieza de cero
        private static bool Pares(byte[] r, long o, long largo, long cl, List<KeyValuePair<long, long>> tiras)
        {
            long q = o + BitConverter.ToUInt16(r, (int)o + 0x20), fin = o + largo, donde = 0;
            while (q < fin && r[q] != 0)
            {
                int nl = r[q] & 15, no = r[q] >> 4; q++;
                if (nl == 0 || nl > 8 || no > 8 || q + nl + no > fin) return false;
                long n = 0; for (int i = 0; i < nl; i++) n |= (long)r[q + i] << (8 * i);
                q += nl;
                long d = 0; for (int i = 0; i < no; i++) d |= (long)r[q + i] << (8 * i);
                if (no > 0 && no < 8 && (r[q + no - 1] & 0x80) != 0) d |= -1L << (8 * no);
                q += no;
                if (n <= 0 || n > long.MaxValue / cl) return false;
                if (no == 0) continue;   // (un hueco: nada en el disco)
                donde += d;
                if (donde < 0 || donde > long.MaxValue / cl || tiras.Count >= TopeTiras) return false;
                tiras.Add(new KeyValuePair<long, long>(donde * cl, n * cl));
            }
            return true;
        }
        // lo de dentro de la lista de atributos (dentro de la ficha o fuera de ella); null si no se entiende
        private static byte[] Lista(SafeFileHandle h, byte[] r, long o, long largo, long cl)
        {
            if (r[o + 8] == 0)
            {
                long n = BitConverter.ToUInt32(r, (int)o + 0x10), d = BitConverter.ToUInt16(r, (int)o + 0x14);
                return d + n <= largo ? r.AsSpan((int)(o + d), (int)n).ToArray() : null;
            }
            if (largo < 0x40) return null;
            long mide = BitConverter.ToInt64(r, (int)o + 0x30);
            List<KeyValuePair<long, long>> t = new List<KeyValuePair<long, long>>();
            if (mide <= 0 || mide > TopeLista || !Pares(r, o, largo, cl, t)) return null;
            long hay = 0; foreach (KeyValuePair<long, long> x in t) hay += x.Value;
            if (hay < mide || hay > TopeLista * 2L) return null;
            byte[] b = new byte[hay]; long p = 0;
            foreach (KeyValuePair<long, long> x in t)
            {
                if (RandomAccess.Read(h, b.AsSpan((int)p, (int)x.Value), x.Key) != x.Value) return null;
                p += x.Value;
            }
            return b.AsSpan(0, (int)mide).ToArray();
        }
        // donde cae en el disco el byte «dentro» de la tabla (n bytes seguidos); -1 si aun no se sabe
        private static long Donde(List<KeyValuePair<long, long>> tiras, long dentro, long n)
        {
            foreach (KeyValuePair<long, long> x in tiras)
            {
                if (dentro + n <= x.Value) return x.Key + dentro;
                if (dentro < x.Value) return -1;
                dentro -= x.Value;
            }
            return -1;
        }
    }
}
