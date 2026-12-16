// `rocola-xp --prueba-nostalgia` (la 55, encargo NOSTALGIA, 15-12-2026): las pruebas del año de cada cancion, F28, F29 y F30.
//   ROCOLA_OS=1 ROCOLA_DATOS=CARPETA_NUEVA ROCOLA_PANTALLA=fuera:64x64 rocola-xp --prueba-nostalgia
// Con una carpeta de datos nueva: las tres claves apagadas de fabrica (y con ellas el latido no hace nada ni crea archivos); el año y la fecha de los
// textos de TYER, TDRC, TDOR, TORY y TDAT; MP3 de verdad (ID3v2.3 y 2.4, con portada antes, UTF-16, el escape de la 2.4, sin etiqueta); la tabla
// rocola_anios.txt (se escribe, se lee de vuelta sin volver a abrir los MP3, un MP3 cambiado se vuelve a leer, una linea a medias); lo de cada
// disco (el año que mas se repite, empate sin año, la fecha del mismo año); los aniversarios redondos; el aviso de F28 y su textura; el orden de
// las decadas de F29; la ficha de F30 con y sin año (y el del catalogo); la memoria de la tabla con 118 000 canciones. El Form1 es uno sin construir.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    internal static class RocolaOsNostalgiaPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-nostalgia", Form1.RocolaOsPruebaNostalgia); }
    }

    public partial class Form1
    {
        private static int nosBien, nosMal;
        private static void NosSi(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) nosBien++; else nosMal++; }

        // un MP3 de prueba: la etiqueta ID3v2 (2.3 o 2.4) con esos marcos de texto y unos bytes de «audio»
        private static byte[] NosMp3(int major, bool escape24, params string[] marcos)
        {
            MemoryStream cuerpo = new MemoryStream();
            for (int i = 0; i + 1 < marcos.Length; i += 2)
            {
                string id = marcos[i], txt = marcos[i + 1];
                byte[] datos;
                if (id == "APIC") { datos = new byte[3000]; for (int j = 0; j < datos.Length; j++) datos[j] = (byte)(j % 251); }
                else if (txt.StartsWith("U16:", StringComparison.Ordinal)) { byte[] t = Encoding.Unicode.GetBytes(txt.Substring(4)); datos = new byte[3 + t.Length]; datos[0] = 1; datos[1] = 0xFF; datos[2] = 0xFE; Array.Copy(t, 0, datos, 3, t.Length); }
                else if (txt.StartsWith("U8:", StringComparison.Ordinal)) { byte[] t = Encoding.UTF8.GetBytes(txt.Substring(3)); datos = new byte[1 + t.Length]; datos[0] = 3; Array.Copy(t, 0, datos, 1, t.Length); }
                else { byte[] t = Encoding.Latin1.GetBytes(txt); datos = new byte[1 + t.Length]; Array.Copy(t, 0, datos, 1, t.Length); }
                if (escape24) { List<byte> e = new List<byte>(); foreach (byte b in datos) { e.Add(b); if (b == 0xFF) e.Add(0); } datos = e.ToArray(); }
                byte[] cab = new byte[10];
                Encoding.ASCII.GetBytes(id, 0, 4, cab, 0);
                int n = datos.Length;
                if (major >= 4) { cab[4] = (byte)((n >> 21) & 0x7f); cab[5] = (byte)((n >> 14) & 0x7f); cab[6] = (byte)((n >> 7) & 0x7f); cab[7] = (byte)(n & 0x7f); if (escape24) cab[9] = 0x02; }
                else { cab[4] = (byte)(n >> 24); cab[5] = (byte)(n >> 16); cab[6] = (byte)(n >> 8); cab[7] = (byte)n; }
                cuerpo.Write(cab, 0, 10); cuerpo.Write(datos, 0, datos.Length);
            }
            byte[] c = cuerpo.ToArray();
            int tam = c.Length + 64;   // con relleno de ceros
            byte[] r = new byte[10 + tam + 2000];
            r[0] = (byte)'I'; r[1] = (byte)'D'; r[2] = (byte)'3'; r[3] = (byte)major;
            r[6] = (byte)((tam >> 21) & 0x7f); r[7] = (byte)((tam >> 14) & 0x7f); r[8] = (byte)((tam >> 7) & 0x7f); r[9] = (byte)(tam & 0x7f);
            Array.Copy(c, 0, r, 10, c.Length);
            for (int i = 10 + tam; i < r.Length; i++) r[i] = (byte)(i * 7);
            r[10 + tam] = 0xFF; r[11 + tam] = 0xFB;
            return r;
        }
        private static string NosDato(int d) { return RocolaOsAnios.AnioDe(d) + "/" + RocolaOsAnios.FechaDe(d); }

        internal static int RocolaOsPruebaNostalgia(string[] args)
        {
            NosSi("Rocola OS encendido (ROCOLA_OS=1)", RocolaOs.Activo);
            Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));

            // ---- 0) de fabrica (FAB2, 16-12-2026): todo ENCENDIDO; despues se ponen en 0 y se comprueba que apagado no hace nada
            NosSi("de fabrica: F28, F29 y F30 encendidos", RocolaOsNostalgia.Dia && RocolaOsNostalgia.Decadas && RocolaOsNostalgia.Ficha);
            RocolaOs.PonAjuste(RocolaOsNostalgia.KDia, "0"); RocolaOs.PonAjuste(RocolaOsNostalgia.KDecadas, "0"); RocolaOs.PonAjuste(RocolaOsNostalgia.KFicha, "0");
            NosSi("con las claves en 0: F28, F29 y F30 apagados", !RocolaOsNostalgia.Dia && !RocolaOsNostalgia.Decadas && !RocolaOsNostalgia.Ficha && !RocolaOsNostalgia.Alguna);
            f.RocolaOsNostLatido();
            NosSi("apagado: el latido no lee nada ni crea rocola_anios.txt", !File.Exists(RocolaOs.Datos(RocolaOsAnios.Archivo)) && RocolaOsAnios.Publicado == null);
            NosSi("apagado: la ficha no cambia (RocolaOsNostFocoCambio = false, alto de XP)", !f.RocolaOsNostFocoCambio(null) && f.RocolaOsNostAltoFoco(null, 160) == AltoFoco(160));
            List<string> sinF28 = new List<string> { "¡Elige tu canción!", "Lo más pedido" };
            List<string> l0 = new List<string>(sinF28); f.RocolaOsNostMensaje(l0);
            NosSi("apagado: ningun aviso nuevo en la atraccion", l0.Count == 2);

            // ---- 1) el año y la fecha de los textos de las etiquetas
            NosSi("TYER «1985» -> año 1985 sin fecha (" + NosDato(RocolaOsAnios.DatoDe("1985", null, null, null, null)) + ")", NosDato(RocolaOsAnios.DatoDe("1985", null, null, null, null)) == "1985/0");
            NosSi("TDRC «1986-12-15» -> 1986 y la fecha 19861215", NosDato(RocolaOsAnios.DatoDe(null, "1986-12-15", null, null, null)) == "1986/19861215");
            NosSi("TDRC «1986-12-15T20:30» -> igual", NosDato(RocolaOsAnios.DatoDe(null, "1986-12-15T20:30", null, null, null)) == "1986/19861215");
            NosSi("TDRC «1986-12» (sin dia) -> solo el año", NosDato(RocolaOsAnios.DatoDe(null, "1986-12", null, null, null)) == "1986/0");
            NosSi("TDRC «1990» y TDOR «1989-05-02» -> año 1990, fecha de la salida original 19890502", NosDato(RocolaOsAnios.DatoDe(null, "1990", "1989-05-02", null, null)) == "1990/19890502");
            NosSi("solo TDOR «1977-03-04» -> año y fecha de ahi", NosDato(RocolaOsAnios.DatoDe(null, null, "1977-03-04", null, null)) == "1977/19770304");
            NosSi("solo TORY «1975» -> 1975", NosDato(RocolaOsAnios.DatoDe(null, null, null, "1975", null)) == "1975/0");
            NosSi("2.3: TYER «1985» y TDAT «2103» (DDMM) -> 19850321", NosDato(RocolaOsAnios.DatoDe("1985", null, null, null, "2103")) == "1985/19850321");
            NosSi("2.3: TDAT «3102» (31 de febrero) -> solo el año", NosDato(RocolaOsAnios.DatoDe("1985", null, null, null, "3102")) == "1985/0");
            NosSi("«1985-02-30» (no existe) -> solo el año", NosDato(RocolaOsAnios.DatoDe(null, "1985-02-30", null, null, null)) == "1985/0");
            NosSi("«1850» y «2150» (fuera de 1900..2100) -> nada", RocolaOsAnios.DatoDe("1850", null, null, null, null) == 0 && RocolaOsAnios.DatoDe(null, "2150", null, null, null) == 0);
            NosSi("«19851», «85», «abcd», vacio -> nada", RocolaOsAnios.DatoDe("19851", null, null, null, null) == 0 && RocolaOsAnios.DatoDe("85", null, null, null, null) == 0
                && RocolaOsAnios.DatoDe("abcd", null, null, null, null) == 0 && RocolaOsAnios.DatoDe("", null, null, null, null) == 0);
            NosSi("el 29 de febrero de un bisiesto si vale (1984-02-29)", NosDato(RocolaOsAnios.DatoDe(null, "1984-02-29", null, null, null)) == "1984/19840229");

            // ---- 2) MP3 de verdad (la etiqueta escrita aqui)
            string dir = Path.Combine(Path.GetTempPath(), "nostalgia-" + Environment.ProcessId.ToString(CultureInfo.InvariantCulture));
            Directory.CreateDirectory(dir);
            string m1 = Path.Combine(dir, "a.mp3"), m2 = Path.Combine(dir, "b.mp3"), m3 = Path.Combine(dir, "c.mp3"), m4 = Path.Combine(dir, "d.mp3"), m5 = Path.Combine(dir, "e.mp3"), m6 = Path.Combine(dir, "f.mp3");
            File.WriteAllBytes(m1, NosMp3(3, false, "TIT2", "Una", "APIC", "", "TYER", "1987"));
            File.WriteAllBytes(m2, NosMp3(4, false, "TIT2", "Dos", "TDRC", "1986-12-15"));
            File.WriteAllBytes(m3, NosMp3(4, false, "TDRC", "U16:1979-06-01"));
            File.WriteAllBytes(m4, NosMp3(4, true, "TDRC", "U8:1992-02-29"));   // (1992 si fue bisiesto)
            File.WriteAllBytes(m5, NosMp3(3, false, "TIT2", "Sin año"));
            byte[] sin = new byte[3000]; sin[0] = 0xFF; sin[1] = 0xFB; File.WriteAllBytes(m6, sin);
            NosSi("2.3 con portada antes y TYER 1987 -> " + NosDato(RocolaOsAnios.DatoDelMp3(m1)), NosDato(RocolaOsAnios.DatoDelMp3(m1)) == "1987/0");
            NosSi("2.4 TDRC 1986-12-15 -> " + NosDato(RocolaOsAnios.DatoDelMp3(m2)), NosDato(RocolaOsAnios.DatoDelMp3(m2)) == "1986/19861215");
            NosSi("2.4 en UTF-16 -> " + NosDato(RocolaOsAnios.DatoDelMp3(m3)), NosDato(RocolaOsAnios.DatoDelMp3(m3)) == "1979/19790601");
            NosSi("2.4 en UTF-8 con el escape (unsync) del marco -> " + NosDato(RocolaOsAnios.DatoDelMp3(m4)), NosDato(RocolaOsAnios.DatoDelMp3(m4)) == "1992/19920229");
            NosSi("con etiqueta pero sin año -> 0", RocolaOsAnios.DatoDelMp3(m5) == 0);
            NosSi("sin etiqueta -> 0", RocolaOsAnios.DatoDelMp3(m6) == 0);

            // ---- 3) la tabla: se escribe, se lee de vuelta sin abrir los MP3, lo cambiado se vuelve a leer
            List<string> rutas = new List<string> { m1, m2, m3, m4, m5, m6 };
            RocolaOsAnios.PruebaOlvida(); int mirados0 = RocolaOsAnios.Mirados;
            RocolaOsAnios.PruebaRepasaYa(rutas);
            string tabla = RocolaOs.Datos(RocolaOsAnios.Archivo);
            string[] renglones = File.Exists(tabla) ? File.ReadAllLines(tabla) : new string[0];
            NosSi("el repaso mira los 6 y escribe " + renglones.Length + " renglones", RocolaOsAnios.Mirados - mirados0 == 6 && renglones.Length == 6);
            bool soloNumeros = true;
            foreach (string r in renglones) { string[] c = r.Split('\t'); if (c.Length != 4) soloNumeros = false; else for (int k = 1; k < 4; k++) foreach (char ch in c[k]) if (ch < '0' || ch > '9') soloNumeros = false; }
            NosSi("cada renglon: la ruta y tres numeros (tamano, fecha, dato)", soloNumeros);
            Dictionary<string, int> pub = RocolaOsAnios.Publicado;
            NosSi("publicadas las 4 con año (" + (pub == null ? 0 : pub.Count) + ")", pub != null && pub.Count == 4 && pub.ContainsKey(m2) && !pub.ContainsKey(m5));
            RocolaOsAnios.PruebaOlvida(); mirados0 = RocolaOsAnios.Mirados;
            RocolaOsAnios.PruebaRepasaYa(rutas);
            NosSi("otra vez (de la tabla): 0 MP3 abiertos, las mismas 4", RocolaOsAnios.Mirados == mirados0 && RocolaOsAnios.Publicado.Count == 4);
            File.WriteAllBytes(m5, NosMp3(3, false, "TIT2", "Sin año", "TYER", "1999"));
            File.SetLastWriteTimeUtc(m5, DateTime.UtcNow.AddMinutes(1));
            RocolaOsAnios.PruebaRepasaYa(rutas);
            NosSi("un MP3 cambiado se vuelve a leer (1 abierto, ya 5 con año)", RocolaOsAnios.Mirados == mirados0 + 1 && RocolaOsAnios.Publicado.Count == 5);
            File.AppendAllText(tabla, "/x/medio.mp3\t12");   // un corte de luz a media escritura
            RocolaOsAnios.PruebaOlvida(); int cortadas = RocolaOsAnios.Cortadas;
            RocolaOsAnios.PruebaRepasaYa(rutas);
            NosSi("una linea a medias se descarta y no truena", RocolaOsAnios.Cortadas == cortadas + 1 && !File.ReadAllText(tabla).Contains("medio.mp3") && RocolaOsAnios.Publicado.Count == 5);

            // ---- 4) lo puro: moda, decadas, aniversarios
            NosSi("moda de 1985,1985,1990 = 1985", RocolaOsNostalgia.Moda(new List<int> { 1985, 1990, 1985 }) == 1985);
            NosSi("moda con empate (1985,1990) = 0 (sin año)", RocolaOsNostalgia.Moda(new List<int> { 1985, 1990 }) == 0);
            NosSi("decadas: 1979 -> 70, 1980 -> 80, 1999 -> 90, 2000 y 1969 -> ninguna", RocolaOsNostalgia.Decada(1979) == 0 && RocolaOsNostalgia.Decada(1980) == 1 && RocolaOsNostalgia.Decada(1999) == 2
                && RocolaOsNostalgia.Decada(2000) == -1 && RocolaOsNostalgia.Decada(1969) == -1);
            DateTime hoy = new DateTime(2026, 12, 15);
            NosSi("15-12-1986 el 15-12-2026: 40 años", RocolaOsNostalgia.Aniversario(19861215, hoy) == 40);
            NosSi("15-12-2001: 25 años; 15-12-2016: 10", RocolaOsNostalgia.Aniversario(20011215, hoy) == 25 && RocolaOsNostalgia.Aniversario(20161215, hoy) == 10);
            NosSi("15-12-1987 (39 años) y 15-12-2021 (5): no son redondos", RocolaOsNostalgia.Aniversario(19871215, hoy) == 0 && RocolaOsNostalgia.Aniversario(20211215, hoy) == 0);
            NosSi("16-12-1986 (otro dia) y 15-11-1986 (otro mes): no", RocolaOsNostalgia.Aniversario(19861216, hoy) == 0 && RocolaOsNostalgia.Aniversario(19861115, hoy) == 0);
            NosSi("29-02-1984: el 29-02-2024 si (40), el 28-02 y el 1-03 de 2025 no", RocolaOsNostalgia.Aniversario(19840229, new DateTime(2024, 2, 29)) == 40
                && RocolaOsNostalgia.Aniversario(19840229, new DateTime(2025, 2, 28)) == 0 && RocolaOsNostalgia.Aniversario(19840229, new DateTime(2025, 3, 1)) == 0);
            NosSi("sin fecha (0): no", RocolaOsNostalgia.Aniversario(0, hoy) == 0);

            // ---- 5) lo de cada disco
            Album rey = new Album { Name = "El Rey", Artist = "José Alfredo Jiménez" }, mezcla = new Album { Name = "Recopilado", Artist = "Varios" },
                  empate = new Album { Name = "Empate", Artist = "X" }, sinFecha = new Album { Name = "Solo Año", Artist = "Y" }, top = new Album { Name = "Lo Mas", IsTop = true };
            List<SearchItem> foto = new List<SearchItem>();
            Dictionary<string, int> pubP = new Dictionary<string, int>(StringComparer.Ordinal);
            Action<Album, string, int> pon = delegate (Album a, string ruta, int dato)
            {
                Track t = new Track { Path = ruta, Title = Path.GetFileNameWithoutExtension(ruta), Artist = a.Artist };
                a.Tracks.Add(t);
                foto.Add(new SearchItem { Kind = 2, TrackRef = t, AlbumRef = a, Display = t.Title });
                if (dato != 0) pubP[ruta] = dato;
            };
            pon(rey, "/m/rey1.mp3", RocolaOsAnios.Empaca(1986, 1986, 12, 15)); pon(rey, "/m/rey2.mp3", RocolaOsAnios.Empaca(1986, 0, 0, 0)); pon(rey, "/m/rey3.mp3", RocolaOsAnios.Empaca(1986, 1986, 12, 15));
            pon(mezcla, "/m/mez1.mp3", RocolaOsAnios.Empaca(1985, 0, 0, 0)); pon(mezcla, "/m/mez2.mp3", RocolaOsAnios.Empaca(1985, 0, 0, 0)); pon(mezcla, "/m/mez3.mp3", RocolaOsAnios.Empaca(1970, 1970, 12, 15));
            pon(empate, "/m/emp1.mp3", RocolaOsAnios.Empaca(1976, 1976, 12, 15)); pon(empate, "/m/emp2.mp3", RocolaOsAnios.Empaca(1977, 1977, 12, 15));
            pon(sinFecha, "/m/sf1.mp3", RocolaOsAnios.Empaca(1996, 0, 0, 0)); pon(sinFecha, "/m/sf2.mp3", 0);
            pon(top, "/m/rey1.mp3", RocolaOsAnios.Empaca(1986, 1986, 12, 15));
            RocolaOsNostDiscos d = RocolaOsNostArmaDe(foto.ToArray(), pubP);
            int dd;
            NosSi("«El Rey»: año 1986 y fecha 15-12-1986", d.Dato.TryGetValue(rey, out dd) && NosDato(dd) == "1986/19861215");
            NosSi("«Recopilado» (1985, 1985, 1970-12-15): año 1985 y SIN fecha (la de 1970 no es del año del disco)", d.Dato.TryGetValue(mezcla, out dd) && NosDato(dd) == "1985/0");
            NosSi("«Empate» (1976 y 1977): sin año", !d.Dato.ContainsKey(empate));
            NosSi("«Solo Año» (1996 y una sin año): 1996 sin fecha", d.Dato.TryGetValue(sinFecha, out dd) && NosDato(dd) == "1996/0");
            NosSi("el disco virtual de lo mas sonado no cuenta", !d.Dato.ContainsKey(top));
            NosSi("con fecha exacta solo «El Rey»", d.ConFecha.Count == 1 && d.ConFecha[0] == rey);
            NosSi("canciones con año, sin repetir: " + d.Canciones, d.Canciones == 9);
            NosSi("decadas: 70 = " + d.Decadas[0].Length + ", 80 = " + d.Decadas[1].Length + ", 90 = " + d.Decadas[2].Length, d.Decadas[0].Length == 3 && d.Decadas[1].Length == 5 && d.Decadas[2].Length == 1);

            // ---- 6) F28: el aviso
            f.rocolaOsNostDiscos = d;
            RocolaOs.PonAjuste(RocolaOsNostalgia.KDia, "1");
            string aviso = f.RocolaOsNostDiaTexto(hoy);
            NosSi("el 15-12-2026: «" + (aviso ?? "").Replace(RocolaOsNostalgia.Marca, '|') + "»", aviso == RocolaOsNostalgia.Marca + "Hace 40 años salió «El Rey»" + RocolaOsNostalgia.Marca + "de José Alfredo Jiménez");
            NosSi("el 16-12-2026 (ningun aniversario): nada", f.RocolaOsNostDiaTexto(hoy.AddDays(1)) == null);
            NosSi("el 15-12-2025 (39 años, no redondo): nada", f.RocolaOsNostDiaTexto(new DateTime(2025, 12, 15)) == null);
            NosSi("el 15-12-2036 (50): si", (f.RocolaOsNostDiaTexto(new DateTime(2036, 12, 15)) ?? "").Contains("Hace 50 años"));
            NosSi("«Recopilado» (solo año) nunca sale: su fecha no cuenta", f.RocolaOsNostDiaTexto(new DateTime(2020, 12, 15)) == null);
            List<string> l1 = new List<string>(sinF28);
            string viejo = Environment.GetEnvironmentVariable("ROCOLA_CIELO_FECHA");
            Environment.SetEnvironmentVariable("ROCOLA_CIELO_FECHA", "2026-12-15T21:00");
            f.RocolaOsNostMensaje(l1);
            Environment.SetEnvironmentVariable("ROCOLA_CIELO_FECHA", viejo);
            NosSi("encendido, con ROCOLA_CIELO_FECHA del 15-12-2026: el aviso entra a la lista", l1.Count == 3 && RocolaOsNostEsDia(l1[2]));
            // la textura: sin F28, del alto de XP; con F28, renglones mas altos y el de F28 con tinta en sus tres partes
            float[] an0; SKBitmap t0 = HorneaMensajes(sinF28, 600, 1024, out an0);
            NosSi("sin F28 la textura es la de XP: " + t0.Height + " = 2 x " + AltoMensaje(1024), t0.Height == 2 * AltoMensaje(1024) && RocolaOsNostAltoFila(sinF28, 1024) == AltoMensaje(1024));
            float[] an1; SKBitmap t1 = HorneaMensajes(l1, 600, 1024, out an1);
            int fila = RocolaOsNostAltoFila(l1, 1024);
            NosSi("con F28 cada renglon mide " + fila + " (> " + AltoMensaje(1024) + ")", fila > AltoMensaje(1024) && t1.Height == 3 * fila);
            int x0, y0, x1, y1;
            using (SKBitmap r2 = new SKBitmap(600, fila)) { using (SKCanvas c = new SKCanvas(r2)) { c.Clear(); c.DrawBitmap(t1, 0, -2 * fila); } Tinta(r2, out x0, out y0, out x1, out y1); }
            NosSi("el renglon de F28 tiene tinta de arriba (" + y0 + ") a abajo (" + y1 + ") de " + fila, y0 < fila * .25f && y1 > fila * .75f && an1[2] > 100f);
            using (SKBitmap r2 = new SKBitmap(600, fila)) { using (SKCanvas c = new SKCanvas(r2)) { c.Clear(); c.DrawBitmap(t1, 0, 0); } Tinta(r2, out x0, out y0, out x1, out y1); }
            int am = AltoMensaje(1024), pad = (fila - am) / 2;
            NosSi("los demas se escriben centrados en su renglon (tinta entre " + y0 + " y " + y1 + ", el de XP entre " + pad + " y " + (pad + am) + ")", y0 >= pad && y1 < pad + am);
            NosSi("el ancho del de XP es el mismo con o sin F28 (" + an0[0] + ")", Math.Abs(an0[0] - an1[0]) < .01f);
            t0.Dispose(); t1.Dispose();
            // el reloj: atrasado (la placa sin hora) no sale «Un dia como hoy»; los atajos van detras de los de XP si no hay «Lo mas pedido hoy» ni «Para esta hora»
            NosSi("reloj: el de 2000 no es creible y una fecha fingida si", !Form1.RocolaOsRelojCreible(new DateTime(2000, 1, 1)) && Form1.RocolaOsRelojCreible(DateTime.Now.AddYears(1)));
            {
                string v2 = Environment.GetEnvironmentVariable("ROCOLA_CIELO_FECHA");
                Environment.SetEnvironmentVariable("ROCOLA_CIELO_FECHA", "2026-12-15T21:00");
                NosSi("reloj: con la fecha fingida HoyCreible es cierto", RocolaOsNostalgia.HoyCreible());
                Environment.SetEnvironmentVariable("ROCOLA_CIELO_FECHA", v2);
            }
            RocolaOs.PonAjuste(RocolaOsNostalgia.KDecadas, "1");
            typeof(Form1).GetField("atajosBusca", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(f, new List<AtajoBusca>());
            f.atajosBusca.Add(new AtajoBusca { Tipo = 1, Texto = "Videos" }); f.atajosBusca.Add(new AtajoBusca { Tipo = 2, Texto = "Karaoke" });
            f.RocolaOsNostAtajos();
            NosSi("atajos: sin los dos de «pedidas», las decadas van DETRAS de Videos y Karaoke", f.atajosBusca.Count > 2 && f.atajosBusca[0].Texto == "Videos" && f.atajosBusca[1].Texto == "Karaoke");
            f.atajosBusca.Clear();
            RocolaOs.PonAjuste(RocolaOsNostalgia.KDecadas, "0");
            RocolaOs.PonAjuste(RocolaOsNostalgia.KDia, "0");
            List<string> l2 = new List<string>(sinF28); f.RocolaOsNostMensaje(l2);
            NosSi("apagado otra vez: sin aviso", l2.Count == 2);

            // ---- 7) F29: el orden de una decada
            SearchItem[] dec = d.Decadas[1];   // los 80, en el orden de la biblioteca: rey1 rey2 rey3 mez1 mez2
            Dictionary<string, int> semana = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { { "/m/mez2.mp3", 5 }, { "/m/rey3.mp3", 2 } };
            Dictionary<string, int> sonadas = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { { "/m/rey1.mp3", 40 }, { "/m/rey3.mp3", 1 }, { "/m/mez1.mp3", 3 } };
            List<SearchItem> ord = RocolaOsNostOrdena(dec, semana, sonadas, 40);
            string orden = string.Join(" ", ord.ConvertAll(x => Path.GetFileNameWithoutExtension(x.TrackRef.Path)));
            NosSi("los 80: lo pedido esta semana, luego lo sonado de XP, luego el resto: " + orden, orden == "mez2 rey3 rey1 mez1 rey2");
            NosSi("con tope 2: solo las dos primeras", RocolaOsNostOrdena(dec, semana, sonadas, 2).Count == 2);
            NosSi("sin datos de lo pedido: el orden de la biblioteca", string.Join(" ", RocolaOsNostOrdena(dec, null, null, 40).ConvertAll(x => Path.GetFileNameWithoutExtension(x.TrackRef.Path))) == "rey1 rey2 rey3 mez1 mez2");
            NosSi("lo que no tiene año no esta en ninguna decada (sf2)", Array.Find(d.Decadas[2], x => x.TrackRef.Path == "/m/sf2.mp3") == null);
            NosSi("los textos de los atajos: " + string.Join(", ", RocolaOsNostalgia.DecadaTexto), RocolaOsNostalgia.DecadaTexto[1] == "Éxitos de los 80");

            // ---- 8) F30: la ficha con y sin año
            RocolaOs.PonAjuste(RocolaOsNostalgia.KFicha, "1");
            int h0 = AltoFoco(160);
            NosSi("con la clave: «El Rey» lleva año (alto " + f.RocolaOsNostAltoFoco(rey, 160) + " > " + h0 + ")", f.RocolaOsNostAltoFoco(rey, 160) == h0 + RocolaOsNostExtraFoco(h0) && f.rocolaOsNostFocoAnio == 1986);
            NosSi("«Empate» (sin año): la de XP", f.RocolaOsNostAltoFoco(empate, 160) == h0 && f.rocolaOsNostFocoAnio == 0);
            f.RocolaOsNostAltoFoco(rey, 160);
            NosSi("despues de hornear «El Rey», el mismo disco no se rehace", !f.RocolaOsNostFocoCambio(rey));
            NosSi("otro disco con otro año si se rehace", f.RocolaOsNostFocoCambio(sinFecha));
            using (SKBitmap fb = Mapas.Nuevo(AnchoFoco(160, 200), h0 + RocolaOsNostExtraFoco(h0)))
            {
                string escrito = PintaFocoAnio(fb, "3 canciones · 9 min", "3 · 9 min", FamiliaUi(), "1986", h0);
                Tinta(fb, out x0, out y0, out x1, out y1);
                NosSi("la pastilla de dos renglones (" + fb.Width + "x" + fb.Height + ") escribe «" + escrito + "» y ocupa todo su alto", escrito == "3 canciones · 9 min" && y0 <= 1 && y1 >= fb.Height - 2);
            }
            RocolaOs.PonAjuste(RocolaOsNostalgia.KFicha, "0");
            NosSi("con la clave apagada: la de XP otra vez (y se rehace para quitar el año)", f.RocolaOsNostFocoCambio(rey) && f.RocolaOsNostAltoFoco(rey, 160) == h0 && !f.RocolaOsNostFocoCambio(rey));
            // el año del catalogo de Spotify de la pared: justo despues del nombre
            byte[] cat = Encoding.UTF8.GetBytes("D\tLa Luz\t1978\tabc\t\t1\t\nD\tSin Año\t\tdef\nD\tRaro\t19x8\t\n");
            RocolaOsPgArtista art = new RocolaOsPgArtista { Nombre = "Alguien", Datos = cat };
            RocolaOsPgDisco c1 = new RocolaOsPgDisco { Art = art }, c2 = new RocolaOsPgDisco { Art = art }, c3 = new RocolaOsPgDisco { Art = art }, c4 = new RocolaOsPgDisco { Art = art };
            string catTxt = Encoding.UTF8.GetString(cat);
            Func<string, int> en = delegate (string n) { return Encoding.UTF8.GetByteCount(catTxt.Substring(0, catTxt.IndexOf("\t" + n + "\t", StringComparison.Ordinal) + 1)); };
            c1.NombreEnCatalogo(en("La Luz"), 6); c2.NombreEnCatalogo(en("Sin Año"), Encoding.UTF8.GetByteCount("Sin Año")); c3.NombreEnCatalogo(en("Raro"), 4); c4.Nombre = "Recortado";
            NosSi("catalogo: «La Luz» 1978; sin año, «19x8» y un nombre recortado: 0 (" + c1.AnioCatalogo + " " + c2.AnioCatalogo + " " + c3.AnioCatalogo + " " + c4.AnioCatalogo + ")",
                c1.AnioCatalogo == 1978 && c2.AnioCatalogo == 0 && c3.AnioCatalogo == 0 && c4.AnioCatalogo == 0 && c1.Nombre == "La Luz" && c2.Nombre == "Sin Año" && c3.Nombre == "Raro");

            // ---- 9) la memoria de la tabla con 118 000 canciones (las rutas son las de la biblioteca: se hacen antes)
            const int N = 118000;
            List<string> muchas = new List<string>(N);
            for (int i = 0; i < N; i++) muchas.Add("/musica/Artista " + (i / 12).ToString(CultureInfo.InvariantCulture) + "/" + (i % 12 + 1).ToString("00", CultureInfo.InvariantCulture) + " Cancion.mp3");
            RocolaOsAnios.PruebaOlvida();
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            long antes = GC.GetTotalMemory(true);
            for (int i = 0; i < N; i++) RocolaOsAnios.PruebaPon(muchas[i], RocolaOsAnios.Empaca(1960 + i % 60, 0, 0, 0));
            RocolaOsAnios.PruebaPublica(muchas);
            long despues = GC.GetTotalMemory(true);
            double mb = (despues - antes) / 1048576.0;
            Console.WriteLine("MEDIDA tabla del año con " + N + " canciones (tabla + publicada): " + mb.ToString("0.0", CultureInfo.InvariantCulture) + " MB");
            NosSi("la tabla del año con 118 000 canciones pesa " + mb.ToString("0.0", CultureInfo.InvariantCulture) + " MB (tope 10 MB)", mb < 10 && RocolaOsAnios.PruebaEnMemoria == N && RocolaOsAnios.Publicado.Count == N);
            RocolaOsAnios.PruebaOlvida();
            // lo que se mira en cada cuadro no pide memoria (con la clave de la ficha y la de las decadas encendidas)
            RocolaOs.PonAjuste(RocolaOsNostalgia.KFicha, "1");
            f.RocolaOsNostAltoFoco(rey, 160);
            int suma = 0;
            for (int i = 0; i < 1000; i++) suma += f.RocolaOsNostFocoCambio(rey) ? 1 : 0;
            long pedido0 = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100000; i++) suma += (f.RocolaOsNostFocoCambio(rey) ? 1 : 0) + RocolaOsNostAltoFila(sinF28, 1024);
            long pedido = GC.GetAllocatedBytesForCurrentThread() - pedido0;
            NosSi("100 000 vueltas de lo que se mira en cada cuadro piden " + pedido + " B", pedido == 0 && suma > 0);
            RocolaOs.PonAjuste(RocolaOsNostalgia.KFicha, "0");

            try { Directory.Delete(dir, true); } catch { }
            try { File.Delete(tabla); } catch { }
            Console.WriteLine(nosMal == 0 ? "TODO BIEN: " + nosBien + " bien, 0 mal" : "HAY MAL: " + nosBien + " bien, " + nosMal + " mal");
            return nosMal == 0 ? 0 : 1;
        }
    }
}
