// `rocola-xp --prueba-detalles-uso` (23-12-2026): lo de RocolaOs.DetallesUso.cs y las demas fallas que quedaban de la pantalla: el freno de las flechas con
// pulsaciones pegadas, los generos con acento (y su color), el renglon «Cargando canciones…» que cambia, el recorte que no parte un emoji, el globo del
// «¡Lo encontramos!» que ya no se queda sin responder y las nubes del estilo «Anterior», que se sueltan.
//   ROCOLA_OS=1 ROCOLA_DATOS=CARPETA_NUEVA ROCOLA_RUN=CARPETA ROCOLA_PANTALLA=fuera:64x64 rocola-xp --prueba-detalles-uso
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsPruebaDetallesUso
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-detalles-uso", Form1.RocolaOsPruebaDu); }
    }

    public partial class Form1
    {
        // lo que hace ProcessCmdKey alrededor de g2620: true = la flecha movio
        private bool DuFlecha(Tecla k, bool repetida, long us, int ahora, bool deAntes)
        {
            TeclasLinux.HoraDeLaTecla = us;
            bool sobra = deAntes ? ahora - ultimaFlecha < MsEntreFlechas : RocolaOsFlechaSobra(k, repetida, ahora);
            TeclasLinux.HoraDeLaTecla = 0;
            if (!sobra) ultimaFlecha = ahora;
            return !sobra;
        }
        private static Form1 DuForma()
        {
            Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
            f.ultimaFlecha = 0;
            return f;
        }

        internal static int RocolaOsPruebaDu(string[] args)
        {
            int bien = 0, mal = 0;
            void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }

            // ---- las flechas: (hora del nucleo en ms, atendida en ms, repetida, tecla)
            int Cuantas(bool deAntes, params (int us, int ms, bool rep, Tecla k)[] l)
            {
                Form1 g = DuForma(); int b = 1000000, n = 0;
                foreach (var x in l) if (g.DuFlecha(x.k, x.rep, x.us < 0 ? 0 : 5000000000L + x.us * 1000L, b + x.ms, deAntes)) n++;
                return n;
            }
            var pegadas = new[] { (0, 0, false, Tecla.Right), (130, 1, false, Tecla.Right), (260, 2, false, Tecla.Right) };
            Si("tres pulsaciones a 130 ms que la pantalla atiende pegadas (1 ms): pasan " + Cuantas(false, pegadas) + " de 3 (antes, " + Cuantas(true, pegadas) + ")", Cuantas(false, pegadas) == 3 && Cuantas(true, pegadas) == 1);
            var dos = new[] { (0, 0, false, Tecla.Right), (15, 15, false, Tecla.Down) };
            Si("dos flechas distintas a 15 ms: pasan las dos (antes, " + Cuantas(true, dos) + ")", Cuantas(false, dos) == 2);
            var rebote = new[] { (0, 0, false, Tecla.Right), (6, 6, false, Tecla.Right), (13, 13, false, Tecla.Right) };
            Si("el rebote de un contacto (el mismo boton a 6 y 13 ms): cuenta una sola, como antes", Cuantas(false, rebote) == 1 && Cuantas(true, rebote) == 1);
            var tarde = new[] { (0, 0, false, Tecla.Right), (6, 90, false, Tecla.Right) };
            Si("el mismo rebote atendido con 90 ms de atraso: tampoco cuenta (antes contaba " + Cuantas(true, tarde) + ")", Cuantas(false, tarde) == 1);
            var sinHora = new[] { (-1, 0, false, Tecla.Right), (-1, 1, false, Tecla.Right) };
            Si("sin la hora del nucleo, una pulsacion nueva pasa siempre", Cuantas(false, sinHora) == 2);
            var atras = new[] { (5000, 0, false, Tecla.Right), (100, 50, false, Tecla.Right) };
            Si("si el reloj del equipo salta hacia atras, no se tira nada", Cuantas(false, atras) == 2);
            var sostenida = Enumerable.Range(0, 61).Select(i => (i == 0 ? 0 : -1, i == 0 ? 0 : 500 + (i - 1) * 16, i > 0, Tecla.Right)).ToArray();
            Si("el boton mantenido (60 repeticiones a 16 ms): " + Cuantas(false, sostenida) + " pasos, los mismos que antes", Cuantas(false, sostenida) == Cuantas(true, sostenida) && Cuantas(false, sostenida) <= 26);
            var mezcla = new[] { (0, 0, false, Tecla.Right), (-1, 20, true, Tecla.Right), (100, 25, false, Tecla.Left), (-1, 30, true, Tecla.Left) };
            Si("repeticion y pulsacion nueva mezcladas: se frena la repeticion, no la nueva", Cuantas(false, mezcla) == 2);

            // ---- el tope del menu del ROJO (el mismo de ROJO + ABAJO): 6 en 30 s y, pasado, su aviso cabe
            {
                TopeAperturas tope = new TopeAperturas(6, 30000, 700); int abre = 0;
                for (int i = 0; i < 9; i++) if (tope.Pide(100000 + i * 1800)) abre++;
                Si("el menu del ROJO: 9 veces en 15 s, abre " + abre + "; a las demas les contesta «" + RocolaOsT59.Texto("Espera un momento y vuelve a intentarlo") + "»", abre == 6 && RocolaOsT59.Texto("Espera un momento y vuelve a intentarlo") == (RocolaOsVista59.Textos ? "Espera un momento" : "Espera un momento y vuelve a intentarlo"));
            }

            // ---- los generos
            foreach (var (dentro, visto) in new[] { ("Electronica", "Electrónica"), ("Clasica", "Clásica"), ("Gotico", "Gótico") })
                Si("«" + dentro + "» se escribe «" + RocolaOsGenero.Visto(dentro) + "», con su mismo color", RocolaOsGenero.Visto(dentro) == visto && RocolaOsGenero.Interno(visto) == dentro
                    && ColorDeEtiqueta(visto) == ColorDeEtiqueta(dentro) && GenreLabel(visto) == dentro && GenreLabel(dentro) == dentro);
            // (la 65, revision del 28-12-2026: antes salian Clasica, Clasica, Hip-Hop, Reggae y Regional; las de despues, igual que siempre)
            foreach (var (crudo, es) in new[] { ("Classic Rock", "Rock"), ("Rock Cl\u00e1sico", "Rock"), ("Praise & Worship", "Cristiana"), ("Dubstep", "Electronica"), ("Banda Sonora", "Soundtrack"),
                ("Classical", "Clasica"), ("Cumbia Rap", "Hip-Hop"), ("Dub", "Reggae"), ("Banda", "Regional"), ("Hip-Hop", "Hip-Hop"), ("Musica Clasica", "Clasica"), ("Rock", "Rock") })
                Si("la etiqueta «" + crudo + "» es " + GenreLabel(crudo), GenreLabel(crudo) == es);
            // (la 65) lo YA apuntado en rocola_stats.txt: se corrige leyendo la etiqueta del MP3, y lo demas no se toca
            {
                string dir = System.IO.Path.Combine(RocolaOs.Datos(""), "du-generos"); System.IO.Directory.CreateDirectory(dir);
                string Mp3(string n, string genero)
                {
                    byte[] b = new byte[512]; b[384] = (byte)'T'; b[385] = (byte)'A'; b[386] = (byte)'G';   // ID3v1, el genero en su byte
                    var tx = System.Text.Encoding.Latin1.GetBytes(genero ?? ""); int tam = tx.Length + 1;
                    var v2 = new List<byte> { (byte)'I', (byte)'D', (byte)'3', 3, 0, 0, 0, 0, 0, (byte)(tam + 10), (byte)'T', (byte)'C', (byte)'O', (byte)'N', 0, 0, 0, (byte)tam, 0, 0, 0 };
                    v2.AddRange(tx); b[511] = 255;
                    string f = System.IO.Path.Combine(dir, n); System.IO.File.WriteAllBytes(f, genero == null ? b : v2.Concat(b).ToArray()); return f;
                }
                string pw = Mp3("a.mp3", "Praise & Worship"), cr = Mp3("b.mp3", "Classic Rock"), hh = Mp3("c.mp3", "Hip-Hop"), sin = Mp3("d.mp3", null), otra = Mp3("e.mp3", "Cumbia"), no = System.IO.Path.Combine(dir, "no.mp3");
                Form1 g = DuForma();
                g.songGenre = new Dictionary<string, string> { { pw, "Hip-Hop" }, { cr, "Clasica" }, { hh, "Hip-Hop" }, { sin, "Clasica" }, { otra, "Clasica" }, { no, "Reggae" } };
                var apuntadas = g.RocolaOsGeneros65Apuntadas();
                var cambios = RocolaOsGeneros65Lee(apuntadas, out int leidas);
                int n = g.RocolaOsGeneros65Aplica(cambios);
                Si("lo ya apuntado: «Praise & Worship» pasa a " + g.songGenre[pw] + " y «Classic Rock» a " + g.songGenre[cr] + " (" + n + " de " + apuntadas.Count + ", " + leidas + " leidas)",
                    n == 2 && leidas == 5 && g.songGenre[pw] == "Cristiana" && g.songGenre[cr] == "Rock");
                Si("lo demas apuntado no se toca (otra etiqueta, sin etiqueta, ya no esta)", g.songGenre[hh] == "Hip-Hop" && g.songGenre[sin] == "Clasica" && g.songGenre[otra] == "Clasica" && g.songGenre[no] == "Reggae");
                // los discos (rocola_letras.txt, ya deducidos): sin la marca se leen los guardados y el paseo de fondo los cuenta otra vez; con la marca, como siempre
                string letras = g.LetterTintFile(), marca = RocolaOs.Datos(RocolaOsGen65Marca); g.letterTag = new Dictionary<char, string>(); g.discTag = new Dictionary<string, string>(); g.lastFreshRootSig = "x";
                System.IO.File.Delete(marca); System.IO.File.WriteAllText(letras, "ROCOLA-LETRAS v3\r\nn=7\r\nsig=x\r\nL|Q|Clasica\r\nD|/m/q|Clasica\r\n");
                g.LeeTintes(7); bool una = g.tintesPend && g.discTag.Count == 1 && g.letterTag.Count == 1;
                System.IO.File.WriteAllText(marca, "hecho\n"); g.LeeTintes(7);
                Si("el genero de los discos y de las letras se vuelve a contar una sola vez, y mientras valen los guardados", una && !g.tintesPend && g.discTag.Count == 1);
                System.IO.File.Delete(marca); System.IO.File.Delete(letras);
                System.IO.Directory.Delete(dir, true);
            }
            foreach (var (nombre, es) in new[] { ("Exitos - Disco 1", ""), ("Disco 2", ""), ("Disco de Oro", ""), ("Disco 1 Cumbias", "Regional"), ("Disco 2 Karaoke", "Karaoke"), ("Musica Disco", "Disco"),
                ("Disco 80s", "Disco"), ("Disco 80", "Disco"), ("Disco 1 - Lo mejor de la musica disco", "Disco"), ("Discoteca", ""),
                ("Musica Disco de los 70 y 80", "Disco"), ("M\u00fasica Disco 2", "Disco"), ("Disco de los 80's", "Disco"), ("Musica - Disco 2", ""), ("Disco de los Recuerdos", "") })
                Si("un disco que se llama «" + nombre + "» es de genero «" + EnNombre(nombre) + "»", EnNombre(nombre) == es);
            string[] otros = { "Rock", "Hip-Hop", "K-Pop", "Navidad", "Otros", "", null };
            Si("los demas quedan igual", otros.All(o => ReferenceEquals(RocolaOsGenero.Visto(o), o) && ReferenceEquals(RocolaOsGenero.Interno(o), o)));
            Si("la pastilla de la pared: la de «Electronica» mide lo de «Electrónica»", RocolaOsPgHornea("Electronica", "DejaVu Sans", 8f).Width >= RocolaOsPgHornea("Pop", "DejaVu Sans", 8f).Width + 20);

            // (la 65) una carpeta que empieza con un emoji: su primera «letra» es media letra; FormaD lanzaba y no se leia ninguna carpeta
            foreach (var (artista, letra) in new[] { ("\U0001F389 Fiesta", '#'), ("\uFFFE", '#'), ("\u00c1ngeles Azules", 'A'), ("\u00d1engo Flow", 'N'), ("Mijares", 'M'), ("2 Minutos", '#') })
                Si("«" + artista + "» va en la letra " + FirstLetter(artista), FirstLetter(artista) == letra);

            // ---- el recorte
            string familia = "Los \U0001F468\u200D\U0001F469\u200D\U0001F467 de Mexico \U0001F1F2\U0001F1FD y cafe\u0301 \U0001F44B\U0001F3FD fin";
            var trozos = new List<int>(); for (int i = 0; i < familia.Length;) { trozos.Add(i); i += System.Globalization.StringInfo.GetNextTextElementLength(familia, i); }
            trozos.Add(familia.Length);
            bool sano = true, nada = true;
            for (int n = 0; n <= familia.Length + 2; n++) { int c = RocolaOsCorte.Sano(familia, n); if (!trozos.Contains(c) || c > n) sano = false; if (trozos.Contains(n) && c != n) nada = false; }
            Si("recortar por cualquier lado (familia, bandera, acento suelto y tono de piel) nunca parte un caracter", sano);
            Si("si el corte ya caia entre dos caracteres, no se mueve", nada);
            Si("con letras normales corta donde se le dice", RocolaOsCorte.Sano("La Ñoña y el Pingüino", 7) == 7 && RocolaOsCorte.Sano("abc", 9) == 3 && RocolaOsCorte.Sano(null, 3) == 0 && RocolaOsCorte.Sano("abc", 0) == 0);
            using (Rocola.Nativo.Letra le = Rocola.Nativo.Letra.EnPuntos("DejaVu Sans", 14f, true))
            {
                bool roto = false; string largo = "El Fiestón \U0001F600\U0001F601\U0001F602\U0001F603\U0001F604\U0001F605\U0001F606\U0001F607\U0001F608\U0001F609\U0001F60A\U0001F60B»";
                for (float w = 60f; w < 420f; w += 1f)
                    foreach (string r in RocolaOsDudasCorta(largo, 1, le, Rocola.Nativo.AjusteLetra.DelSistema, w))
                        for (int i = 0; i < r.Length; i++) if (char.IsHighSurrogate(r[i]) && (i + 1 >= r.Length || !char.IsLowSurrogate(r[i + 1]))) roto = true;
                Si("el aviso de una cancion con doce emojis, recortado a 360 anchos: ninguno partido", !roto);
                // (el revisor, g2670 a g2672) una sola palabra de emojis que no cabe: «Ahora suena» en dos renglones, la ficha de «En esta rocola» y su cita
                string solo = "\U0001F600\U0001F601\U0001F602\U0001F603\U0001F604\U0001F605\U0001F606\U0001F607\U0001F608\U0001F609\U0001F60A\U0001F60B"; int partidos = 0, cortados = 0;
                bool Roto(string r) { for (int i = 0; i < r.Length; i++) { if (char.IsHighSurrogate(r[i])) { if (i + 1 >= r.Length || !char.IsLowSurrogate(r[i + 1])) return true; i++; } else if (char.IsLowSurrogate(r[i])) return true; } return false; }
                for (int w = 24; w < 260; w++)
                {
                    string arriba, abajo; PartirNow(solo, le, w, 24, out arriba, out abajo);
                    if (arriba.Length > 0 && abajo.Length > 0) cortados++;
                    if (arriba + abajo != solo || Roto(arriba) || Roto(abajo)) partidos++;
                    string uno = AcortaPorPalabras(Rocola.Nativo.AjusteLetra.DelSistema, solo, le, w, null), cita = AcortaCita(Rocola.Nativo.AjusteLetra.DelSistema, "Lo mas pedido: \u00ab" + solo + "\u00bb", le, w + 60, null);
                    if (uno != solo) cortados++;
                    if (Roto(uno) || Roto(cita)) partidos++;
                }
                Si("una sola palabra de doce emojis en 236 anchos («Ahora suena», la ficha y su cita): " + cortados + " cortes y " + partidos + " partidos", cortados > 100 && partidos == 0);
            }

            // ---- lo buscado se pinta en su sitio aunque el titulo traiga los acentos sueltos (copiado de una Mac)
            foreach (var (titulo, busca, deben) in new[] { ("Jose\u0301 Luis Perales", "luis", "Luis"), ("Jose\u0301 Jose\u0301", "jose", "Jose\u0301"), ("Rau\u0301l y Mari\u0301a", "maria", "Mari\u0301a"),
                ("Jos\u00e9 Luis Perales", "luis", "Luis"), ("Coraz\u00f3n", "zon", "z\u00f3n"), ("\U0001F389 Fiesta", "fiesta", "Fiesta"), ("Luis", "luis", "Luis") })
            {
                int de, van; bool casa = BuscaTramo(titulo, busca, out de, out van); string sale = casa ? titulo.Substring(de, van) : "(nada)";
                Si("al buscar «" + busca + "» en «" + titulo + "» se pinta «" + sale + "»", sale == deben);
            }

            // ---- el renglon «Cargando canciones…»
            {
                Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
                f.songItems = new List<object>(); f.gpuEnabled = true; f.currentLetter = 'A';
                Album a = new Album { Folder = "::SP::x", Name = "Lo mejor de Alma", Artist = "Alma", Letter = 'A' };
                f.currentAlbum = a;
                Track una = new Track { Path = "spotify:track:0000000000000000000001", Title = "Volver", Artist = "Alma", Album = "x" };
                lock (RocolaOsSpotifyCatalogoNombres.PorRuta) RocolaOsSpotifyCatalogoNombres.PorRuta[una.Path] = "Volver";   // (como al llegar de Spotify)
                f.songList = PlVista(new[] { "x" }, 0, false, -1, new int[0], 0, 600, 300, 30);
                f.songList.GetCount = () => f.songItems.Count;
                f.songList.GetText = i => f.RocolaOsD59Nombre(i, ReferenceEquals(f.songItems[i], una) ? una.Title : f.songItems[i].ToString());
                f.songList.PageStart = 0; f.songList.Sel = -1;
                (string, ulong) Ve() { return (f.songList.GetText(0), f.songList.PlHuella(f.songList.BakeGpuListLayer(false))); }
                f.songItems.Add(rocolaOsFichaFila); PonTextoFila(1);
                var cargando = Ve(); string t0 = f.RocolaOsD59DatosDorado; int n0 = f.RocolaOsD59Cuantas;
                PonTextoFila(2); f.RocolaOsFichaFilaRepinta();
                var sinRed = Ve();
                f.songItems.Clear(); f.songItems.Add(una); f.songList.OlvidaPagina(); f.songList.Datos++;
                var lista = Ve(); string t1 = f.RocolaOsD59DatosDorado;
                Si("el titulo del dorado: «" + t0 + "» mientras carga y «" + t1 + "» al llegar una (antes «1 canción» las dos veces, sin rehacerse)", t0 == "Las más conocidas" && t1 == "1 canción · Las más conocidas" && n0 == 0 && f.RocolaOsD59Cuantas == 1);
                f.songItems.Clear(); f.songItems.Add(rocolaOsFichaFila); PonTextoFila(1); f.RocolaOsFichaFilaRepinta();
                var otra = Ve();
                Si("el renglon: «" + cargando.Item1 + "» -> «" + sinRed.Item1 + "» -> «" + lista.Item1 + "» -> «" + otra.Item1 + "»",
                    cargando.Item1 == "Cargando canciones…" && sinRed.Item1 == RocolaOsSpDisp.Aviso && lista.Item1 == "Volver" && otra.Item1 == cargando.Item1);
                Si("y lo pintado cambia con el (tres dibujos distintos y el primero otra vez)", cargando.Item2 != sinRed.Item2 && sinRed.Item2 != lista.Item2 && lista.Item2 != cargando.Item2 && otra.Item2 == cargando.Item2);
            }

            // ---- «¡Lo encontramos!» sin las 8 a que volver
            {
                Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
                f.startupClosing = true; f.asistenteVisible = true; f.asistenteInicioTick = 7; f.advInicio = 7; f.advOn = true; f.advP = AdvP.Acierto; f.asistenteMision = 0;
                f.asistenteAdiosTick = 1;
                bool antes = f.RocolaOsAdvAbierta;
                f.RocolaOsAdvReabre();
                Si("«¡Lo encontramos!» y no hay que abrir ni las 8 a que volver: el globo se cierra (antes, 45 s sin responder)", antes && !f.RocolaOsAdvAbierta && !f.advOn && !f.asistenteVisible);
                f.asistenteVisible = true; f.asistenteInicioTick = 7; f.advInicio = 7; f.advOn = true; f.advP = AdvP.Pregunta;
                f.RocolaOsAdvReabre();
                Si("en una pregunta no cierra nada", f.RocolaOsAdvAbierta);
            }

            // ---- y se mide y se pinta como si trajera los acentos en su letra: el mismo ancho, y las letras que caben contadas en el texto que se dio
            using (Rocola.Nativo.Letra lm = Rocola.Nativo.Letra.EnPuntos("DejaVu Sans", 14f, true))
            {
                float Ancho(string t) { return Rocola.Nativo.TextoGdiPlus.Mide(t, lm, Rocola.Nativo.AjusteLetra.DelSistema, new System.Drawing.SizeF(0, 0), null).Width; }
                foreach (var (suelto, junto) in new[] { ("Jose\u0301 Jose\u0301", "Jos\u00e9 Jos\u00e9"), ("Pre\u0301ndete A Mi\u0301", "Pr\u00e9ndete A M\u00ed"), ("El Nin\u0303o y la Cigu\u0308en\u0303a", "El Ni\u00f1o y la Cig\u00fce\u00f1a") })
                {
                    int l1, l2, r1; Rocola.Nativo.TextoGdiPlus.Mide(suelto, lm, Rocola.Nativo.AjusteLetra.DelSistema, new System.Drawing.SizeF(0, 0), null, out l1, out r1);
                    Rocola.Nativo.TextoGdiPlus.Mide(suelto, lm, Rocola.Nativo.AjusteLetra.DelSistema, new System.Drawing.SizeF(Ancho(junto) * .7f, 24f), Rocola.Nativo.FormatoTexto.TipograficoCompartido, out l2, out r1);
                    Si("«" + junto + "» con los acentos sueltos mide lo mismo (" + Ancho(suelto) + " y " + Ancho(junto) + ") y caben " + l1 + " de " + suelto.Length, Ancho(suelto) == Ancho(junto) && l1 == suelto.Length && l2 <= suelto.Length);
                }
                Si("un texto sin acentos sueltos no se toca (el mismo objeto)", ReferenceEquals(Rocola.Nativo.LetraNueva.Junta("Jos\u00e9"), Rocola.Nativo.LetraNueva.Junta("Jos\u00e9")) && Rocola.Nativo.LetraNueva.Junta("x\u0301") == "x\u0301");
            }
            // ---- un renglon pintado por pedazos (lo escrito, resaltado): con la letra del renglon entero los pedazos suman lo que mide el renglon; con la de cada uno, no
            {
                Rocola.Nativo.FormatoTexto fe = new Rocola.Nativo.FormatoTexto(Rocola.Nativo.FormatoTexto.TipograficoCompartido); fe.Banderas |= Rocola.Nativo.BanderasTexto.ContarEspacios | Rocola.Nativo.BanderasTexto.SinPartir;
                double conUna = 0, conCada = 0; int cortesP = 0;
                for (float pt = 8f; pt <= 18f; pt += 1f)
                    using (Rocola.Nativo.Letra lp = Rocola.Nativo.Letra.EnPuntos("DejaVu Sans", pt, pt > 12f))
                    {
                        float A(string x) { return Rocola.Nativo.TextoGdiPlus.Mide(x, lp, Rocola.Nativo.AjusteLetra.DelSistema, new System.Drawing.SizeF(99999, 999999f), fe).Width; }
                        foreach (string t in new[] { "Ag Jos\u00e9 Luis", "Jos\u00e9 Jos\u00e9", "Los Tigres Del Norte", "El Ni\u00f1o y la Cig\u00fce\u00f1a" })
                            for (int k = 1; k < t.Length; k++)
                            {
                                double cada = Math.Abs(A(t.Substring(0, k)) + A(t.Substring(k)) - A(t));
                                Rocola.Nativo.LetraNueva.Entero = t;
                                double una; try { una = Math.Abs(A(t.Substring(0, k)) + A(t.Substring(k)) - A(t)); } finally { Rocola.Nativo.LetraNueva.Entero = null; }
                                conUna = Math.Max(conUna, una); conCada = Math.Max(conCada, cada); cortesP++;
                            }
                    }
                Si("un renglon por pedazos, " + cortesP + " cortes: con la letra del renglon entero se corren " + conUna.ToString("0.00") + " px (con la de cada pedazo, hasta " + conCada.ToString("0.00") + ")", conUna < .02);
            }

            // ---- las nubes del estilo «Anterior»
            {
                float[] c = new float[RocolaOsNubesAtlas.Colores]; for (int i = 0; i < c.Length; i++) c[i] = .1f + i * .02f;
                RocolaOsNubesAtlas.TenirAqui(c);
                uint p = RocolaOsNubesAtlas.Punto(3, 200, 70), q = RocolaOsNubesAtlas.Punto(0, 500, 90); bool cargado = RocolaOsNubesAtlas.Cargado;
                bool solto = RocolaOsNubesAtlas.Suelta() && !RocolaOsNubesAtlas.Cargado && !RocolaOsNubesAtlas.Lista && RocolaOsNubesAtlas.Libre;
                RocolaOsNubesAtlas.TenirAqui(c);
                Si("las nubes del estilo «Anterior» se sueltan y, si hacen falta otra vez, salen iguales", cargado && solto && p == RocolaOsNubesAtlas.Punto(3, 200, 70) && q == RocolaOsNubesAtlas.Punto(0, 500, 90));
                RocolaOsNubesAtlas.Suelta();
            }

            // ---- la sombra difuminada de la ficha (con el sol o la luna detras)
            {
                SkiaSharp.SKBitmap f = HorneaFichaVitrina(new FichaVitrina { Nombre = "Disco de la lluvia", Artista = "Grupo 41", Canciones = 2 }, 500, 1024);
                RocolaOsFichaHalo.Hornea(HorneaFichaVitrina(new FichaVitrina { Nombre = "Otra ficha con un nombre bastante mas largo que ese", Artista = "Otro", Canciones = 9 }, 700, 1024)).Dispose();   // (las cuentas se guardan de una a otra: no deben ensuciar la que sigue)
                bool negra = true, orilla = true; int junto = 0;
                using (SkiaSharp.SKBitmap h = RocolaOsFichaHalo.Hornea(f))
                    for (int y = 0; y < h.Height; y++)
                        for (int x = 0; x < h.Width; x++)
                        {
                            SkiaSharp.SKColor q = h.GetPixel(x, y);
                            if (q.Red != 0 || q.Green != 0 || q.Blue != 0) negra = false;
                            if ((x == 0 || y == 0 || x == h.Width - 1 || y == h.Height - 1) && q.Alpha != 0) orilla = false;
                            int fx = x * RocolaOsFichaHalo.Paso - RocolaOsFichaHalo.Margen + 2, fy = y * RocolaOsFichaHalo.Paso - RocolaOsFichaHalo.Margen + 2;
                            if (q.Alpha > 40 && fx >= 0 && fy >= 0 && fx < f.Width && fy < f.Height / 8 && f.GetPixel(fx, fy).Alpha == 0) junto++;
                        }
                Si("la ficha lleva su sombra difuminada: negra, sin orilla y alrededor de las letras del letrero (" + junto + " puntos)", negra && orilla && junto > 30);
            }

            Console.WriteLine();
            Console.WriteLine("prueba-detalles-uso: " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }
}
