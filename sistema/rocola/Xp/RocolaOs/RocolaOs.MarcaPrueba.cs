// LA PRUEBA DE LA ETIQUETA LAME CON EL CRC MALO (1-12-2026, M3 del paquete de la medida y el billar; CADENA_NUEVA_A.md, «Retoques del 1-12-2026»):
// `rocola-xp --prueba-cadena-nueva crcmalo MP3...` corre aqui (los MP3 de LAME o de ffmpeg con su etiqueta Xing/Info). Cada comprobacion es una
// linea «BIEN ...» o «MAL ...»; sale con 0 solo si todo es BIEN. Por cada MP3: 1) el intacto, «LAME», sin huecos; 2) una copia con los dos bytes del
// CRC de la etiqueta cambiados: «LAME (CRC malo)» y sale con el MISMO numero de cuadros que el intacto; 3) otra con, ademas, la cuenta de cuadros
// de la etiqueta falseada: no cuadra con el archivo y no se usa (como antes).
using System;
using System.IO;
using NAudio.Wave;

namespace Rocola
{
    public partial class Form1
    {
        private static class RocolaOsMarcaPrueba
        {
            private static int bien, mal;
            private static void Si(string que, bool ok) { if (ok) { bien++; Console.WriteLine("BIEN  " + que); } else { mal++; Console.WriteLine("MAL   " + que); } }

            // la posicion de los 36 bytes de la etiqueta LAME dentro del archivo (el nombre «LAME»/«Lavc» y lo que sigue); -1 si no hay; 'cuadrosEn': donde dice los cuadros
            private static int BuscaLame(byte[] d, out int cuadrosEn)
            {
                cuadrosEn = -1;
                for (int x = 0; x + 120 < d.Length && x < 20000; x++)
                {
                    bool xi = (d[x] == 'X' && d[x + 1] == 'i' && d[x + 2] == 'n' && d[x + 3] == 'g') || (d[x] == 'I' && d[x + 1] == 'n' && d[x + 2] == 'f' && d[x + 3] == 'o');
                    if (!xi) continue;
                    int flags = (d[x + 4] << 24) | (d[x + 5] << 16) | (d[x + 6] << 8) | d[x + 7], p = x + 8;
                    if ((flags & 1) != 0) { cuadrosEn = p; p += 4; }
                    if ((flags & 2) != 0) p += 4;
                    if ((flags & 4) != 0) p += 100;
                    if ((flags & 8) != 0) p += 4;
                    if (p + 36 <= d.Length && d[p] == 'L' && (d[p + 1] == 'A' || d[p + 1] == 'a')) return p;
                }
                return -1;
            }
            // abre como la medida y la cadena (coma flotante, dos canales y, si la marca cuadra, sin huecos): 'como' dice que marca se uso; devuelve cuantos cuadros salen
            private static long Abre(string ruta, out string como)
            {
                IAudioSource s = ComoEstereo(new RocolaOsFuenteFlotante(ruta, false, false));
                s = RocolaOsSinHuecos(ruta, s, out como);
                long total = 0;
                try { float[] b = new float[8192]; int n; while ((n = s.Read(b, 0, b.Length)) > 0) total += n; }
                finally { s.Dispose(); }
                return total / 2;
            }

            internal static int Corre(string[] mp3)
            {
                string dir = Path.Combine(Path.GetTempPath(), "rocola-crcmalo-" + Environment.ProcessId); Directory.CreateDirectory(dir);
                foreach (string ruta in mp3)
                {
                    string nom = Path.GetFileName(ruta);
                    byte[] d = File.ReadAllBytes(ruta);
                    int cuadrosEn; int p = BuscaLame(d, out cuadrosEn);
                    if (p < 0 || cuadrosEn < 0) { Si(nom + ": no trae etiqueta LAME con cuadros (la prueba necesita una)", false); continue; }
                    string comoA, comoB, comoC;
                    long cuadrosA = Abre(ruta, out comoA);
                    Si(nom + ": el intacto sale con su marca «" + comoA + "» y " + cuadrosA + " cuadros", comoA == "LAME");
                    // (2-12-2026, revision) LAS DOS CUENTAS DEL CRC: la de ffmpeg (190 bytes con el campo a cero; ceros si el cuadro es mas corto) es la del intacto;
                    // la de LAME (lo de antes del campo) se le pone a una copia: las dos son «LAME», sin «CRC malo». En MPEG-1 estereo son la misma (el campo va en el 190).
                    {
                        int ini = p; while (ini > 0 && !(d[ini] == 0xFF && (d[ini + 1] & 0xE0) == 0xE0 && RocolaOsGapless.EsCabecera(d, ini, d.Length))) ini--;
                        int off = p + 34 - ini;
                        byte[] l = (byte[])d.Clone(); int crcLame = RellenoMp3.Crc16(d, ini, off); l[p + 34] = (byte)(crcLame >> 8); l[p + 35] = (byte)crcLame;
                        string rutaL = Path.Combine(dir, "comolame_" + nom); File.WriteAllBytes(rutaL, l);
                        RocolaOsMarcaGapless ml; bool leeL = RocolaOsGapless.Lee(rutaL, out ml); string comoL; long cuadrosL = Abre(rutaL, out comoL);
                        Si(nom + ": con el CRC calculado como LAME (de los " + off + " bytes de antes del campo; el cuadro mide " + RocolaOsGapless.LargoDelCuadro(d, ini) + "): «" + comoL + "», sin «CRC malo», y los mismos cuadros (" + cuadrosL + ")",
                            leeL && !ml.CrcMalo && comoL == "LAME" && cuadrosL == cuadrosA);
                    }
                    // el CRC de la etiqueta (p + 34 y p + 35) cambiado a mano
                    byte[] b = (byte[])d.Clone(); b[p + 34] ^= 0xA5; b[p + 35] ^= 0x5A;
                    string rutaB = Path.Combine(dir, "crcmalo_" + nom); File.WriteAllBytes(rutaB, b);
                    RocolaOsMarcaGapless m; bool lee = RocolaOsGapless.Lee(rutaB, out m);
                    long cuadrosB = Abre(rutaB, out comoB);
                    Si(nom + ": con el CRC de la etiqueta estropeado: «" + comoB + "» (retraso " + m.Retraso + ", relleno " + m.Relleno + ") y " + cuadrosB + " cuadros, los mismos que el intacto (" + cuadrosA + ")",
                        lee && m.CrcMalo && comoB == "LAME (CRC malo)" && cuadrosB == cuadrosA);
                    // ademas, la cuenta de cuadros de la etiqueta falseada: no cuadra con el archivo y no se usa
                    byte[] c = (byte[])b.Clone(); c[cuadrosEn + 3] = (byte)(c[cuadrosEn + 3] + 100);
                    string rutaC = Path.Combine(dir, "falsa_" + nom); File.WriteAllBytes(rutaC, c);
                    long cuadrosC = Abre(rutaC, out comoC);
                    Si(nom + ": con el CRC malo y la cuenta de cuadros falseada: «" + comoC + "», no se usa (sale con " + cuadrosC + " cuadros, de sobra " + (cuadrosC - cuadrosA) + ")",
                        comoC.Contains("no cuadra") && cuadrosC > cuadrosA);
                    // y un retraso que no es verosimil (4 000 muestras) con el CRC malo: no se acepta la marca
                    byte[] e = (byte[])b.Clone(); e[p + 21] = (byte)(4000 >> 4); e[p + 22] = (byte)(((4000 & 0x0F) << 4) | (e[p + 22] & 0x0F));
                    string rutaE = Path.Combine(dir, "retraso_" + nom); File.WriteAllBytes(rutaE, e);
                    RocolaOsMarcaGapless me; bool leeE = RocolaOsGapless.Lee(rutaE, out me);
                    Si(nom + ": con el CRC malo y un retraso de 4 000 muestras (no verosimil): la marca de LAME no se acepta" + (leeE ? " (queda «" + me.Marca + "»)" : ""), !leeE || me.Marca != "LAME");
                    // (revision) ni uno que no sea el de fabrica de LAME (1 152 en vez de 576): con el CRC mal no hay como saber que no es basura
                    byte[] g = (byte[])b.Clone(); g[p + 21] = (byte)(1152 >> 4); g[p + 22] = (byte)(((1152 & 0x0F) << 4) | (g[p + 22] & 0x0F));
                    string rutaG = Path.Combine(dir, "retraso1152_" + nom); File.WriteAllBytes(rutaG, g);
                    RocolaOsMarcaGapless mg; bool leeG = RocolaOsGapless.Lee(rutaG, out mg);
                    Si(nom + ": con el CRC malo y un retraso de 1 152 muestras (no es el de fabrica de LAME, 576): la marca de LAME no se acepta" + (leeG ? " (queda «" + mg.Marca + "»)" : ""), !leeG || mg.Marca != "LAME");
                }
                try { Directory.Delete(dir, true); } catch { }
                Console.WriteLine(mal == 0 ? "TODO BIEN (" + bien + " comprobaciones)" : mal + " MAL de " + (bien + mal));
                return mal == 0 ? 0 : 1;
            }
        }
    }
}
