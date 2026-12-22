// LA PRUEBA DE LAS CASILLAS LISTAS (la 55, CL): rocola-xp --prueba-casillas-listas CARPETA_DE_MINIATURAS [N] [CARPETA_DE_TRABAJO]
// (con ROCOLA_PANTALLA=fuera:64x64). Toma N miniaturas PNG de la carpeta (las de rocola_miniaturas o las del catalogo) y, con el MISMO codigo de XP
// (DecodeCoverCore, el que usa el lector de portadas), para cada una:
//   - la descomprime como siempre (lo de XP) y la guarda ya descomprimida (EscribeArchivo, lo que hace el escritor de fondo);
//   - la vuelve a leer del archivo (LeeArchivo, lo que hace el lector) y comprueba que salen LOS MISMOS BYTES, el mismo tipo de mapa y la misma medida;
//   - lo que cuesta cada cosa en procesador del hilo (CLOCK_THREAD_CPUTIME_ID), la mediana: descomprimir el PNG, escribir, leer.
// Y los archivos que no valen, que no se usan: cortado, con ceros (un apagon), un punto cambiado, la cabecera cambiada, otro PNG (otra fecha u otra
// medida), otra huella del decodificador, y uno que no existe. Sale con 0 si todo esta bien.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using SkiaSharp;

namespace Rocola
{
    public partial class Form1
    {
        // el procesador que lleva ESTE hilo, en ns (CLOCK_THREAD_CPUTIME_ID)
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] private struct ClTiempo { public long Segundos, Nanos; }
        [System.Runtime.InteropServices.DllImport("libc", EntryPoint = "clock_gettime")] private static extern int ClReloj(int reloj, out ClTiempo t);
        private static long ClCpuHilo() { ClTiempo t; return ClReloj(3, out t) == 0 ? t.Segundos * 1000000000L + t.Nanos : 0; }

        internal static unsafe int PruebaCasillas(string[] a)
        {
            if (a.Length < 1) { Console.Error.WriteLine("uso: rocola-xp --prueba-casillas-listas CARPETA_DE_MINIATURAS [N] [CARPETA_DE_TRABAJO]"); return 2; }
            int n = a.Length > 1 ? int.Parse(a[1], CultureInfo.InvariantCulture) : 200;
            string w = a.Length > 2 ? a[2] : Path.Combine(Path.GetTempPath(), "prueba-casillas-" + Environment.ProcessId);
            Directory.CreateDirectory(w);
            int bien = 0, mal = 0;
            void Si(string que, bool ok) { if (ok) bien++; else mal++; Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); }
            List<string> pngs = new List<string>(Directory.GetFiles(a[0], "*_256_v2.png"));
            pngs.Sort(StringComparer.Ordinal);
            if (pngs.Count > n) pngs.RemoveRange(n, pngs.Count - n);
            Console.WriteLine("miniaturas: " + pngs.Count + " de " + a[0]);
            List<double> tDeco = new List<double>(), tEsc = new List<double>(), tLee = new List<double>();
            int iguales = 0, distintos = 0, sinMini = 0;
            string ultima = null; long ultLargo = 0, ultFecha = 0;
            foreach (string png in pngs)
            {
                long largo, fecha;
                if (!RocolaOsPortadasListas.EstadoPng(png, out largo, out fecha)) { sinMini++; continue; }
                long c0 = ClCpuHilo();
                SKBitmap pend; SKBitmap xp = DecodeCoverCore(png, png, true, false, out pend);   // lo de XP: el lector de portadas con su miniatura (DecodeCoverForPublication)
                long c1 = ClCpuHilo();
                if (xp == null || pend != null) { sinMini++; if (xp != null) xp.Dispose(); if (pend != null) pend.Dispose(); continue; }
                string ruta = Path.Combine(w, Path.GetFileNameWithoutExtension(png) + ".rc1");
                bool escrito = RocolaOsPortadasListas.EscribeArchivo(ruta, largo, fecha, false, (byte*)xp.GetPixels());
                long c2 = ClCpuHilo();
                SKBitmap leido = escrito ? RocolaOsPortadasListas.LeeArchivo(ruta, largo, fecha, false) : null;
                long c3 = ClCpuHilo();
                tDeco.Add((c1 - c0) / 1e6); tEsc.Add((c2 - c1) / 1e6); tLee.Add((c3 - c2) / 1e6);
                bool igual = leido != null && leido.Width == xp.Width && leido.Height == xp.Height && leido.RowBytes == xp.RowBytes && leido.ColorType == xp.ColorType
                    && leido.AlphaType == xp.AlphaType && leido.Info.ColorSpace == xp.Info.ColorSpace
                    && new ReadOnlySpan<byte>((void*)leido.GetPixels(), xp.RowBytes * xp.Height).SequenceEqual(new ReadOnlySpan<byte>((void*)xp.GetPixels(), xp.RowBytes * xp.Height));
                if (igual) iguales++; else { distintos++; Console.WriteLine("   distinta: " + Path.GetFileName(png)); }
                xp.Dispose(); if (leido != null) leido.Dispose();
                ultima = ruta; ultLargo = largo; ultFecha = fecha;
            }
            Si("las " + iguales + " miniaturas leidas del archivo salen con LOS MISMOS BYTES que descomprimiendo el PNG (distintas: " + distintos + "; sin miniatura: " + sinMini + ")", distintos == 0 && iguales > 0);
            Console.WriteLine("   procesador por portada (mediana / p95): descomprimir el PNG " + Mediana(tDeco) + " / " + Pct(tDeco, .95) + " ms; escribir " + Mediana(tEsc) + " / " + Pct(tEsc, .95)
                + " ms; leer " + Mediana(tLee) + " / " + Pct(tLee, .95) + " ms");
            if (ultima != null)
            {
                byte[] buena = File.ReadAllBytes(ultima);
                string x = Path.Combine(w, "x.rc1");
                Func<SKBitmap> lee = delegate { return RocolaOsPortadasListas.LeeArchivo(x, ultLargo, ultFecha, false); };
                bool NoVale(string que, byte[] contenido)
                {
                    File.WriteAllBytes(x, contenido);
                    SKBitmap b = lee(); bool ok = b == null; if (b != null) b.Dispose();
                    Si("no vale: " + que, ok);
                    return ok;
                }
                File.WriteAllBytes(x, buena); { SKBitmap b = lee(); Si("vale: la copia buena", b != null); if (b != null) b.Dispose(); }
                NoVale("cortado a la mitad", buena.AsSpan(0, buena.Length / 2).ToArray());
                NoVale("con un byte de menos", buena.AsSpan(0, buena.Length - 1).ToArray());
                NoVale("todo en ceros (un apagon)", new byte[buena.Length]);
                byte[] y = (byte[])buena.Clone(); Array.Clear(y, 64 + 100000, 4096); NoVale("4 KB de ceros en medio de los puntos", y);
                y = (byte[])buena.Clone(); y[64 + 12345] ^= 1; NoVale("un bit de un punto cambiado", y);
                y = (byte[])buena.Clone(); y[16] ^= 1; NoVale("la medida del PNG de la cabecera cambiada (y su CRC)", y);
                y = (byte[])buena.Clone(); y[8] ^= 1; NoVale("otra huella del decodificador", y);
                y = (byte[])buena.Clone(); y[0] ^= 1; NoVale("otra marca", y);
                y = (byte[])buena.Clone(); y[4] = 2; NoVale("otra version del formato", y);
                File.WriteAllBytes(x, buena);
                { SKBitmap b = RocolaOsPortadasListas.LeeArchivo(x, ultLargo + 1, ultFecha, false); Si("no vale: el PNG con otra medida", b == null); if (b != null) b.Dispose(); }
                { SKBitmap b = RocolaOsPortadasListas.LeeArchivo(x, ultLargo, ultFecha + 1, false); Si("no vale: el PNG con otra fecha", b == null); if (b != null) b.Dispose(); }
                { SKBitmap b = RocolaOsPortadasListas.LeeArchivo(x, ultLargo, ultFecha, true); Si("no vale: pedido como de la original (lo guardado es de la miniatura)", b == null); if (b != null) b.Dispose(); }
                y = (byte[])buena.Clone(); y[48] = 1; NoVale("marcado como de la original sin rehacer sus CRC", y);
                { SKBitmap b = RocolaOsPortadasListas.LeeArchivo(Path.Combine(w, "no-esta.rc1"), ultLargo, ultFecha, false); Si("no vale: un archivo que no esta", b == null); if (b != null) b.Dispose(); }
                File.Delete(x);
            }
            // LAS DEL CATALOGO (desde la 53 sin miniatura): la portada original (la JPEG de su cache) descomprimida y achicada como siempre, guardada y leida
            if (a.Length > 3)
            {
                List<string> jpgs = new List<string>(Directory.GetFiles(a[3], "*.jpg")); jpgs.Sort(StringComparer.Ordinal);
                if (jpgs.Count > n) jpgs.RemoveRange(n, jpgs.Count - n);
                List<double> d2 = new List<double>(), l2 = new List<double>();
                int ig = 0, dis = 0;
                foreach (string jpg in jpgs)
                {
                    long largo, fecha;
                    if (!RocolaOsPortadasListas.EstadoPng(jpg, out largo, out fecha)) continue;
                    string ident = Path.Combine(w, "no-hay-miniatura", Path.GetFileNameWithoutExtension(jpg) + "_256_v2.png");
                    long c0 = ClCpuHilo();
                    SKBitmap pend; SKBitmap xp = DecodeCoverCore(jpg, ident, true, false, out pend);
                    long c1 = ClCpuHilo();
                    if (pend != null) pend.Dispose();
                    if (xp == null) continue;
                    string ruta = Path.Combine(w, Path.GetFileNameWithoutExtension(jpg) + ".rc1");
                    RocolaOsPortadasListas.EscribeArchivo(ruta, largo, fecha, true, (byte*)xp.GetPixels());
                    long c2 = ClCpuHilo();
                    SKBitmap leido = RocolaOsPortadasListas.LeeArchivo(ruta, largo, fecha, true);
                    long c3 = ClCpuHilo();
                    d2.Add((c1 - c0) / 1e6); l2.Add((c3 - c2) / 1e6);
                    bool igual = leido != null && leido.RowBytes == xp.RowBytes && leido.Height == xp.Height && leido.ColorType == xp.ColorType && leido.AlphaType == xp.AlphaType
                        && new ReadOnlySpan<byte>((void*)leido.GetPixels(), xp.RowBytes * xp.Height).SequenceEqual(new ReadOnlySpan<byte>((void*)xp.GetPixels(), xp.RowBytes * xp.Height));
                    if (igual) ig++; else dis++;
                    { SKBitmap otra = RocolaOsPortadasListas.LeeArchivo(ruta, largo, fecha, false); if (otra != null) { dis++; otra.Dispose(); } }   // (pedida como de la miniatura: no vale)
                    xp.Dispose(); if (leido != null) leido.Dispose(); File.Delete(ruta);
                }
                Si("del catalogo: las " + ig + " portadas originales achicadas y leidas del archivo salen con LOS MISMOS BYTES (distintas: " + dis + ")", dis == 0 && ig > 0);
                Console.WriteLine("   procesador por portada del catalogo (mediana / p95): descomprimir y achicar la original " + Mediana(d2) + " / " + Pct(d2, .95) + " ms; leer " + Mediana(l2) + " / " + Pct(l2, .95) + " ms");
            }
            // (e) EL TOPE DE PORTADAS EN MEMORIA (la cuenta, sin la RAM de verdad)
            Si("tope: 2 442 MB (el bar hoy) -> 220, como XP", RocolaOsTopePortadasCuenta(2442, true) == 220);
            Si("tope: 2 560 MB -> 220", RocolaOsTopePortadasCuenta(2560, true) == 220);
            Si("tope: 3 300 MB -> 834", RocolaOsTopePortadasCuenta(3300, true) == 834);
            Si("tope: 3 400 MB -> 917", RocolaOsTopePortadasCuenta(3400, true) == 917);
            Si("tope: 3 500 MB -> 1 000, como XP", RocolaOsTopePortadasCuenta(3500, true) == 1000);
            Si("tope: 16 GB -> 1 000, como XP", RocolaOsTopePortadasCuenta(16384, true) == 1000);
            Si("tope: en 32 bits -> 220, como XP", RocolaOsTopePortadasCuenta(16384, false) == 220);
            bool sube = true; int ant = 0;
            for (ulong mb = 1000; mb <= 5000; mb += 7) { int t = RocolaOsTopePortadasCuenta(mb, true); if (t < ant || t < 220 || t > 1000) sube = false; ant = t; }
            Si("tope: nunca baja al subir la memoria y siempre entre 220 y 1 000", sube);
            // (c) LAS TEXTURAS QUE SE REUSAN (con la tarjeta de la prueba)
            if (TexturasGl.Nueva(4, 4) is uint t4 && t4 != 0)
            {
                TexturasGl.Borra(t4);
                uint t1 = TexturasGl.NuevaReusable(256, 256);
                Si("textura: una de portada nueva", t1 != 0 && TexturasGl.Existe(t1));
                long vivas = TexturasGl.Bytes;
                TexturasGl.Borra(t1);
                Si("textura: soltada, ya no existe para nadie (Existe) y no cuenta en Bytes", !TexturasGl.Existe(t1) && TexturasGl.Bytes == vivas - 256 * 256 * 4);
                Si("textura: guardada para reusar", TexturasGl.BytesGuardadas == 256 * 256 * 4);
                uint t2 = TexturasGl.NuevaReusable(256, 256);
                Si("textura: recien soltada (menos de 2 cuadros) no se reusa todavia", t2 != t1 && t2 != 0);
                for (int k = 0; k < 4; k++) TexturasGl.BorraPendientes();
                int ru = TexturasGl.Reusadas;
                uint t3 = TexturasGl.NuevaReusable(256, 256);
                int ancho, alto;
                Si("textura: despues de 2 cuadros se reusa la misma, con su medida, y vuelve a existir", t3 == t1 && TexturasGl.Reusadas == ru + 1 && TexturasGl.Existe(t3) && TexturasGl.Medida(t3, out ancho, out alto) && ancho == 256 && alto == 256);
                uint t5 = TexturasGl.NuevaReusable(128, 64);
                TexturasGl.Borra(t5); for (int k = 0; k < 4; k++) TexturasGl.BorraPendientes();
                uint t6 = TexturasGl.NuevaReusable(256, 64);
                Si("textura: otra medida no se reusa", t6 != t5);
                for (int k = 0; k < 250; k++) TexturasGl.BorraPendientes();
                Si("textura: la que pasa 2 s guardada se borra de verdad", TexturasGl.BytesGuardadas == 0);
                List<uint> muchas = new List<uint>(); for (int k = 0; k < 12; k++) muchas.Add(TexturasGl.NuevaReusable(64, 64));
                foreach (uint m in muchas) TexturasGl.Borra(m);
                Si("textura: como mucho 8 de la misma medida guardadas", TexturasGl.BytesGuardadas == 8 * 64 * 64 * 4);
                uint vieja = TexturasGl.Nueva(32, 32); TexturasGl.Borra(vieja); for (int k = 0; k < 4; k++) TexturasGl.BorraPendientes();
                Si("textura: una que no es de portada (Nueva) no se guarda", TexturasGl.BytesGuardadas == 8 * 64 * 64 * 4);
                foreach (uint x2 in new uint[] { t2, t3, t6 }) TexturasGl.Borra(x2);
                for (int k = 0; k < 250; k++) TexturasGl.BorraPendientes();
            }
            else Console.WriteLine("(sin tarjeta: no se prueban las texturas)");
            Console.WriteLine("huella del decodificador: " + RocolaOsPortadasListas.Huella.ToString("x16"));
            Console.WriteLine(mal == 0 ? "TODO BIEN (" + bien + ")" : "MAL: " + mal + " (bien " + bien + ")");
            if (a.Length <= 2) try { Directory.Delete(w, true); } catch { }
            return mal == 0 ? 0 : 1;
        }
        private static string Mediana(List<double> l) { return Pct(l, .5); }
        private static string Pct(List<double> l, double q)
        {
            if (l.Count == 0) return "-";
            double[] c = l.ToArray(); Array.Sort(c);
            int i = (int)Math.Ceiling(c.Length * q) - 1; if (i < 0) i = 0; if (i >= c.Length) i = c.Length - 1;
            return c[i].ToString("0.000", CultureInfo.InvariantCulture);
        }
    }
}
