// LAS PRUEBAS DE LOS ARREGLOS DEL MP3 DE LA 59 (puntos 5 y 21 de planes-59/ERRORES-59.md), dos partes mas de `rocola-xp --prueba-cadena-nueva`
// (RocolaOs.CadenaNuevaPrueba.cs). Cada una dice BIEN o MAL en cada comprobacion y al final «N bien, M mal» (sale con 1 si hay alguna MAL).
//   otrafrecuencia MP3...   (punto 5) de cada MP3 (de 44,1 o 48 kHz, MPEG-1) arma aparte una copia con UN cuadro de 32 kHz (callado) a la mitad,
//                           como «You Sexy Thing» del bar, y comprueba que la cadena nueva la abre (reconstruida a una sola frecuencia), que da
//                           las mismas muestras que el original, que la medida la abre y la mide igual, que no queda como danada y que la letra
//                           sabe su duracion. Sin el arreglo, el indice de cuadros la rechazaba en las cuatro.
//   id3largo MP3...         de cada MP3 arma copias cuya etiqueta ID3 dice medir mas que el archivo (con y sin portada dentro) y comprueba que abren,
//                           dan las mismas muestras y se miden igual; y que una etiqueta cortada sin musica sigue sin abrirse.
//   salto MP3...            (punto 21) cada MP3 de corrido y despues con saltos (como al saltar un silencio largo o volver de un corte), con y sin
//                           los huecos del codificador: lo que sale despues de un salto tiene que ser lo mismo que de corrido en ese sitio (sin
//                           desfase; sin contar sus primeras 2304 muestras, el calentamiento del descompresor, que en MPEG-2 a veces deja el primer
//                           medio cuadro distinto, con o sin cabecera y tambien con el programa de antes), hasta el final; y la duracion que dice
//                           el lector, lo que de verdad sale. Sin el arreglo, un MP3 cuyo primer
//                           cuadro es una cabecera «Info» (o «VBRI») con el mismo modo de canales que la musica salia un cuadro (1152 muestras)
//                           atras despues de cada salto, y su duracion un cuadro mas larga.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using NAudio.Wave;

namespace Rocola
{
    public partial class Form1
    {
        private static class RocolaOsMp3Prueba59
        {
            private static int bien, mal;
            private static void Si(string que, bool ok) { if (ok) bien++; else mal++; Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); }
            private static string N(double v, string f = "0.000") { return v.ToString(f, CultureInfo.InvariantCulture); }
            private static int Fin() { Console.WriteLine(bien + " bien, " + mal + " mal"); return mal == 0 ? 0 : 1; }

            private static float[] LeeTodo(ISampleProvider s, long tope = long.MaxValue)
            {
                List<float> l = new List<float>(1 << 20);
                float[] b = new float[8192]; int n;
                while (l.Count < tope && (n = s.Read(b, 0, (int)Math.Min(b.Length, tope - l.Count))) > 0) for (int i = 0; i < n; i++) l.Add(b[i]);
                return l.ToArray();
            }
            private static float[] LeeArchivo(string ruta, out int tasa, out int ch, out double totalSeg)
            {
                RocolaOsFuenteFlotante f = new RocolaOsFuenteFlotante(ruta, false, false);
                try { tasa = f.WaveFormat.SampleRate; ch = f.WaveFormat.Channels; totalSeg = f.TotalTime.TotalSeconds; return LeeTodo(f); }
                finally { f.Dispose(); }
            }

            // ---------------- otrafrecuencia (punto 5)
            internal static int OtraFrecuencia(string[] mp3s)
            {
                string dir = Directory.CreateTempSubdirectory("rocola-p59-").FullName;
                try { foreach (string m in mp3s) UnaOtraFrecuencia(m, dir); }
                finally { try { Directory.Delete(dir, true); } catch { } }
                return Fin();
            }
            // la copia con un cuadro de 32 kHz (o de 44,1 si el original ya es de 32) a la mitad: su cabecera como la del cuadro de alli con otra
            // frecuencia y sin CRC, y lo demas en ceros (un cuadro de capa III con todo en cero es silencio). null si no es un MP3 de MPEG-1 capa III.
            private static string ArmaMezcla(string ruta, string dir)
            {
                byte[] d = File.ReadAllBytes(ruta);
                int i = 0;
                if (d.Length > 10 && d[0] == 'I' && d[1] == 'D' && d[2] == '3') i = 10 + ((d[6] & 0x7F) << 21 | (d[7] & 0x7F) << 14 | (d[8] & 0x7F) << 7 | (d[9] & 0x7F)) + ((d[5] & 0x10) != 0 ? 10 : 0);
                while (i + 4 <= d.Length && !(d[i] == 0xFF && (d[i + 1] & 0xE0) == 0xE0)) i++;
                List<int> cuadros = new List<int>();
                while (i + 4 <= d.Length && d[i] == 0xFF && (d[i + 1] & 0xE0) == 0xE0)
                {
                    int largo = RocolaOsGapless.LargoDelCuadro(d, i);
                    if (largo <= 4) break;
                    cuadros.Add(i); i += largo;
                }
                if (cuadros.Count < 40) return null;
                int p = cuadros[cuadros.Count / 2];
                if (((d[p + 1] >> 3) & 3) != 3 || ((d[p + 1] >> 1) & 3) != 1) return null;   // solo MPEG-1 capa III
                int idx = (d[p + 2] >> 2) & 3, br = d[p + 2] >> 4;
                int otra = idx == 2 ? 0 : 2, tasa = otra == 2 ? 32000 : 44100;
                int[] kbps = { 0, 32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320 };
                int largo2 = 144000 * kbps[br] / tasa;
                byte[] c = new byte[largo2];
                c[0] = 0xFF; c[1] = (byte)(d[p + 1] | 1); c[2] = (byte)((br << 4) | (otra << 2)); c[3] = d[p + 3];
                string sale = Path.Combine(dir, Path.GetFileNameWithoutExtension(ruta) + " - mezcla.mp3");
                using (FileStream fs = new FileStream(sale, FileMode.Create, FileAccess.Write))
                {
                    fs.Write(d, 0, p); fs.Write(c, 0, c.Length); fs.Write(d, p, d.Length - p);
                }
                return sale;
            }
            private static void UnaOtraFrecuencia(string ruta, string dir)
            {
                string nom = Path.GetFileName(ruta);
                string mez = ArmaMezcla(ruta, dir);
                Si("otrafrecuencia " + nom + ": se armo la copia con un cuadro de otra frecuencia", mez != null);
                if (mez == null) return;
                // que la copia de verdad tenga el problema: el indice de cuadros (el de XP) no la acepta
                bool rechaza = false;
                try { using (Mp3FileReader r = new Mp3FileReader(mez, delegate (WaveFormat wf) { return new RocolaOsDescompresorFlotante(wf); })) { } }
                catch (Mp3CambiaFormatoException) { rechaza = true; }
                catch (Exception) { }
                Si("otrafrecuencia " + nom + ": el indice de cuadros de XP rechaza la copia (cambia de frecuencia a la mitad)", rechaza);
                // 1) la cadena nueva la abre (reconstruida) y da lo mismo que el original
                int t0, c0; double s0; float[] o = LeeArchivo(ruta, out t0, out c0, out s0);
                float[] x = null; bool reconstruido = false; int t1 = 0, c1 = 0; string porque = "";
                try
                {
                    RocolaOsFuenteFlotante f = new RocolaOsFuenteFlotante(mez, false, false);
                    try { reconstruido = f.Reconstruido; t1 = f.WaveFormat.SampleRate; c1 = f.WaveFormat.Channels; x = LeeTodo(f); } finally { f.Dispose(); }
                }
                catch (Exception ex) { porque = " (" + ex.GetType().Name + ": " + ex.Message + ")"; }
                Si("otrafrecuencia " + nom + ": la cadena nueva la abre en coma flotante, reconstruida a una sola frecuencia" + porque, x != null && reconstruido);
                if (x != null)
                {
                    double maxDif = 0; int n = Math.Min(o.Length, x.Length);
                    for (int k = 0; k < n; k++) maxDif = Math.Max(maxDif, Math.Abs(o[k] - x[k]));
                    Console.WriteLine("OTRAFRECUENCIA " + nom + " tasa=" + t1 + " canales=" + c1 + " muestras_original=" + o.Length + " muestras_copia=" + x.Length + " dif_max=" + N(maxDif, "0.000000"));
                    Si("otrafrecuencia " + nom + ": las mismas muestras que el original (" + x.Length + " de " + o.Length + ", diferencia " + N(maxDif, "0.000000") + ")",
                       t1 == t0 && c1 == c0 && x.Length == o.Length && maxDif < 1e-6);
                }
                // (la 65) la larga se lee del archivo saltando ese cuadro: byte a byte lo mismo que la copia en memoria, de corrido y a saltos
                using (Stream me = Mp3FileReader.SinCuadrosDeOtroFormato(mez, long.MaxValue), ar = Mp3FileReader.SinCuadrosDeOtroFormato(mez, 0))
                {
                    bool igual = me is MemoryStream && ar != null && !(ar is MemoryStream) && ar.Length == me.Length;
                    byte[] a = new byte[70000], b = new byte[70000]; Random z = new Random(65);
                    for (int k = 0; igual && k < 400; k++)
                    {
                        if (k >= 200) me.Position = ar.Position = z.NextInt64(me.Length + 10);
                        int q = k % 3 == 0 ? 4 : z.Next(1, a.Length), n = me.Read(a, 0, q);
                        igual = ar.Read(b, 0, q) == n && a.AsSpan(0, n).SequenceEqual(b.AsSpan(0, n)) && ar.Position == me.Position;
                    }
                    Si("otrafrecuencia " + nom + ": sin copiarla en memoria (las de mas de 32 MB) se leen los mismos bytes", igual);
                }
                // 2) la medida la abre, no la apunta como danada y la mide como al original
                RocolaOsDanadasMedida.Quita(mez);
                bool abre = RocolaOsMedidaAbrePrueba(mez);
                Si("otrafrecuencia " + nom + ": la medida la abre", abre);
                Si("otrafrecuencia " + nom + ": la medida no la apunta como danada", !RocolaOsDanadasMedida.Esta(mez));
                RocolaOsMedidaNueva mo = RocolaOsMideCancion(ruta, 'A', 0, null, null), mm = RocolaOsMideCancion(mez, 'A', 0, null, null);
                Console.WriteLine("OTRAFRECUENCIA " + nom + " lufs_original=" + (mo != null ? N(mo.Lufs, "0.00") : "-") + " lufs_copia=" + (mm != null ? N(mm.Lufs, "0.00") : "-")
                    + " tp_original=" + (mo != null ? N(mo.TpDb, "0.00") : "-") + " tp_copia=" + (mm != null ? N(mm.TpDb, "0.00") : "-"));
                Si("otrafrecuencia " + nom + ": se mide, con la misma sonoridad y el mismo pico real que el original",
                   mo != null && mm != null && Math.Abs(mo.Lufs - mm.Lufs) < 0.05 && Math.Abs(mo.TpDb - mm.TpDb) < 0.05 && Math.Abs(mo.Segundos - mm.Segundos) < 0.05);
                // 3) la letra (LRCLIB y la alineacion) sabe cuanto dura
                double lo = RocolaOsLetraAlineaDuracion(ruta), lm = RocolaOsLetraAlineaDuracion(mez);
                Si("otrafrecuencia " + nom + ": la letra sabe su duracion (" + N(lm, "0.00") + " s; el original " + N(lo, "0.00") + " s)", lm > 0 && Math.Abs(lm - lo) < 0.05);
            }

            // ---------------- id3largo: la etiqueta dice medir mas que el archivo
            internal static int Id3Largo(string[] mp3s)
            {
                string dir = Directory.CreateTempSubdirectory("rocola-p59i-").FullName;
                try { foreach (string m in mp3s) UnId3Largo(m, dir); }
                finally { try { Directory.Delete(dir, true); } catch { } }
                return Fin();
            }
            private static byte[] ConEtiqueta(byte[] audio, int desde, int dentro, long dice)
            {   // una etiqueta 2.3 que dice medir 'dice', con 'dentro' bytes de portada (azar, con sincronias falsas) y detras el audio
                byte[] d = new byte[10 + dentro + audio.Length - desde]; new Random(3).NextBytes(d.AsSpan(10, dentro));
                for (int i = 10; i + 3 < 10 + dentro; i += 701) { d[i] = 0xFF; d[i + 1] = 0xFB; d[i + 2] = 0x90; d[i + 3] = 0x44; }
                d[0] = (byte)'I'; d[1] = (byte)'D'; d[2] = (byte)'3'; d[3] = 3;
                d[6] = (byte)(dice >> 21 & 0x7F); d[7] = (byte)(dice >> 14 & 0x7F); d[8] = (byte)(dice >> 7 & 0x7F); d[9] = (byte)(dice & 0x7F);
                Array.Copy(audio, desde, d, 10 + dentro, audio.Length - desde);
                return d;
            }
            private static void UnId3Largo(string ruta, string dir)
            {
                string nom = Path.GetFileName(ruta); byte[] o = File.ReadAllBytes(ruta); int i0 = 0;
                if (o[0] == 'I' && o[1] == 'D' && o[2] == '3') i0 = 10 + ((o[6] & 0x7F) << 21 | (o[7] & 0x7F) << 14 | (o[8] & 0x7F) << 7 | (o[9] & 0x7F));
                string bien1 = Path.Combine(dir, "buena.mp3"); File.WriteAllBytes(bien1, ConEtiqueta(o, i0, 60000, 60000));
                int t0, c0; double s0; float[] a = LeeArchivo(bien1, out t0, out c0, out s0);
                RocolaOsMedidaNueva m0 = RocolaOsMideCancion(bien1, 'B', 0, null, null);
                foreach (long dice in new[] { o.Length + 60000L + 500, 200000000L })
                    foreach (int dentro in new[] { 0, 60000 })
                    {
                        string mal1 = Path.Combine(dir, "miente-" + dice + "-" + dentro + ".mp3"); File.WriteAllBytes(mal1, ConEtiqueta(o, i0, dentro, dice));
                        string cual = "id3largo " + nom + " (dice " + dice + " de " + new FileInfo(mal1).Length + " bytes, portada de " + dentro + ")";
                        float[] x = null; string porque = ""; int t1 = 0, c1 = 0; double s1 = 0;
                        try { x = LeeArchivo(mal1, out t1, out c1, out s1); } catch (Exception ex) { porque = " (" + ex.GetType().Name + ": " + ex.Message + ")"; }
                        Si(cual + ": abre y da las mismas muestras que con la etiqueta buena (" + (x == null ? 0 : x.Length) + " de " + a.Length + ")" + porque,
                            x != null && t1 == t0 && c1 == c0 && Math.Abs(s1 - s0) < 0.03 && System.Runtime.InteropServices.MemoryMarshal.AsBytes(x.AsSpan()).SequenceEqual(System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan())));
                        RocolaOsMedidaNueva m1 = RocolaOsMideCancion(mal1, 'B', 0, null, null);
                        Si(cual + ": se mide igual (" + (m1 == null ? "no se mide" : N(m1.Lufs, "0.00") + " LUFS, " + N(m1.TpDb, "0.00") + " dBTP") + ") y no queda danada",
                            m0 != null && m1 != null && Math.Abs(m1.Lufs - m0.Lufs) < 0.01 && Math.Abs(m1.TpDb - m0.TpDb) < 0.01 && !RocolaOsDanadasMedida.Esta(mal1));
                    }
                // una etiqueta cortada de verdad (solo portada, sin musica): sigue sin abrirse, no suena ruido
                byte[] solo = ConEtiqueta(o, o.Length, 90000, 4000000); string sin = Path.Combine(dir, "sin-musica.mp3"); File.WriteAllBytes(sin, solo);
                bool abre = true; try { int t; int c; double s; abre = LeeArchivo(sin, out t, out c, out s).Length > 0; } catch { abre = false; }
                Si("id3largo: una etiqueta cortada, sin musica dentro, sigue sin abrirse (no suena ruido)", !abre);
            }

            // ---------------- salto (punto 21)
            internal static int Salto(string[] mp3s)
            {
                foreach (string m in mp3s) UnSalto(m);
                return Fin();
            }
            // desde donde, en 'todo' (de corrido), queda mejor lo de 'seg' (canal 0): el desfase en muestras de -tope a +tope y su error en dB
            // (lo que sobra contra lo que hay); 'desde' = donde deberia empezar. 'omite': las primeras muestras de 'seg' que no cuentan (lo que el
            // descompresor da mientras se calienta despues de un salto: en MPEG-2, con cuadros de 576 muestras, los 3 cuadros de calentamiento
            // de NAudio 1.9 a veces no bastan y el primer cuadro sale distinto; pasa igual sin ninguna cabecera y con el programa de antes, no es
            // de este arreglo)
            private static int Desfase(float[] todo, float[] seg, int ch, long desde, int tope, out double errDb, int omite = 0)
            {
                int n = Math.Min(seg.Length / ch - omite, 8192);
                if (n <= 0) { errDb = 0; return int.MinValue; }
                int mejor = 0; double mejorE = double.MaxValue, energia = 0;
                for (int i = omite; i < omite + n; i++) energia += seg[i * ch] * (double)seg[i * ch];
                for (int k = -tope; k <= tope; k++)
                {
                    long a = desde + k;
                    if (a < 0 || (a + omite + n) * ch > todo.Length) continue;
                    double e = 0;
                    for (int i = omite; i < omite + n && e < mejorE; i++) { double q = seg[i * ch] - todo[(a + i) * ch]; e += q * q; }
                    if (e < mejorE) { mejorE = e; mejor = k; }
                }
                errDb = 10 * Math.Log10(Math.Max(1e-30, mejorE) / Math.Max(1e-30, energia));
                return mejor;
            }
            private static void UnSalto(string ruta)
            {
                string nom = Path.GetFileName(ruta);
                RocolaOsMarcaGapless marca; RocolaOsGapless.Lee(ruta, out marca);
                for (int conHuecos = 0; conHuecos < 2; conHuecos++)
                {
                    string como = conHuecos == 0 ? "de corrido" : "sin huecos";
                    Func<IAudioSource> abre = delegate
                    {
                        IAudioSource s = ComoEstereo(new RocolaOsFuenteFlotante(ruta, false, false));
                        if (conHuecos == 1) { string c; s = RocolaOsSinHuecos(ruta, s, out c); }
                        return s;
                    };
                    float[] todo; int tasa, ch; double totalSeg;
                    IAudioSource f = abre();
                    try { tasa = f.WaveFormat.SampleRate; ch = f.WaveFormat.Channels; totalSeg = f.TotalTime.TotalSeconds; todo = LeeTodo(f); }
                    finally { f.Dispose(); }
                    long salen = todo.Length / ch, dice = (long)Math.Round(totalSeg * tasa);
                    Console.WriteLine("SALTO " + nom + " (" + como + ") marca=" + (marca.Marca ?? "ninguna") + " dice=" + dice + " salen=" + salen);
                    Si("salto " + nom + " (" + como + "): la duracion que dice el lector (" + dice + " muestras) es lo que sale (" + salen + ")", Math.Abs(dice - salen) <= 1);
                    foreach (double frac in new double[] { 0.23, 0.51, 0.77 })
                    {
                        long p = (long)(salen * frac);
                        TimeSpan t = TimeSpan.FromTicks((long)Math.Round(p * (double)TimeSpan.TicksPerSecond / tasa));
                        float[] seg;
                        IAudioSource g = abre();
                        try { g.Salta(t); seg = LeeTodo(g); } finally { g.Dispose(); }
                        double err, errFin, errIni;
                        int k = Desfase(todo, seg, ch, p, 1500, out err, 2304);   // (sin los 2304 primeros: el calentamiento; ver Desfase)
                        Desfase(todo, seg, ch, p, 0, out errIni);   // (solo para la bitacora de la prueba: con el calentamiento)
                        // el final: los ultimos 4096 de lo que salio despues del salto, contra los ultimos de corrido
                        int nf = Math.Min(4096, seg.Length / ch);
                        float[] cola = new float[nf * ch]; Array.Copy(seg, seg.Length - nf * ch, cola, 0, nf * ch);
                        int kf = Desfase(todo, cola, ch, salen - nf, 1500, out errFin);
                        Console.WriteLine("SALTO " + nom + " (" + como + ") a=" + p + " desfase=" + k + " error_db=" + N(err, "0.0") + " error_con_calentamiento_db=" + N(errIni, "0.0") + " largo=" + seg.Length / ch + " esperado=" + (salen - p)
                            + " desfase_final=" + kf + " error_final_db=" + N(errFin, "0.0"));
                        Si("salto " + nom + " (" + como + ") a la muestra " + p + ": sigue justo donde va de corrido (desfase " + k + ", error " + N(err, "0.0") + " dB)", k == 0 && err < -60);
                        Si("salto " + nom + " (" + como + ") a la muestra " + p + ": llega entero hasta el final (" + seg.Length / ch + " de " + (salen - p) + " muestras; al final desfase " + kf + ")",
                           Math.Abs(seg.Length / ch - (salen - p)) <= 1 && kf == 0 && errFin < -60);
                    }
                }
            }
        }
    }
}
