// `rocola-xp --prueba-disco-pedidas` (la 59): el disco como un top (RocolaOs.DiscoPedidas.cs). Con un Form1 sin arrancar y solo lo que
// usa la lista: el orden y los empates, ninguna pedida, una sola cancion, que no toca a.Tracks, volver a entrar con otro orden (el
// nombre del renglon es de la cancion que ese renglon pide), pedir con el disco abierto, Spotify, los discos que no llevan y la ficha.
//   ROCOLA_OS=1 ROCOLA_DATOS=CARPETA_NUEVA ROCOLA_RUN=CARPETA ROCOLA_PANTALLA=fuera:64x64 rocola-xp --prueba-disco-pedidas
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsPruebaDiscoPedidas
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-disco-pedidas", Form1.RocolaOsPruebaDp); }
    }

    public partial class Form1
    {
        [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "spSemana")]
        private static extern ref RocolaOsSpotifySemanaDatos DpSemana(Form1 f);
        [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "colaPos")]
        private static extern ref Dictionary<string, int> DpColaPos(Form1 f);

        private static int dpBien, dpMal;
        private static void DpSi(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) dpBien++; else dpMal++; }

        private static Album DpDisco(string nombre, params string[] rutas)
        {
            Album a = new Album { Folder = "/m/" + nombre, Name = nombre, Artist = "Alma", Letter = 'A' };
            foreach (string r in rutas) a.Tracks.Add(new Track { Path = r, Title = System.IO.Path.GetFileNameWithoutExtension(r), Artist = "Alma", Album = nombre });
            return a;
        }
        // lo que hace EnterAlbum hasta g913: las canciones del disco en songItems y el renglon de la ficha (que ordena)
        private void DpEntra(Album a)
        {
            currentAlbum = a; songItems.Clear();
            foreach (Track t in a.Tracks) songItems.Add(t);
            RocolaOsFichaFilaCarga(a);
        }
        private string DpOrden() { return string.Join(" ", songItems.Select(o => ((Track)o).Title)); }
        private string DpNombres() { return string.Join("|", Enumerable.Range(0, songItems.Count).Select(i => RocolaOsD59Nombre(i, "(XP)"))); }

        internal static int RocolaOsPruebaDp(string[] args)
        {
            Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
            f.songItems = new List<object>();
            f.songCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            f.songList = new SongListView();
            f.gpuEnabled = true; f.currentLetter = 'A';
            DpColaPos(f) = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            DpSemana(f) = new RocolaOsSpotifySemanaDatos();

            Album a = DpDisco("Uno", "/m/01 A.mp3", "/m/02 B.mp3", "/m/03 C.mp3", "/m/04 D.mp3", "/m/05 E.mp3");
            string tracks = string.Join(" ", a.Tracks.Select(t => t.Path));
            f.DpEntra(a);
            DpSi("ninguna pedida: el orden del disco, sin medallas, con circulos y letreros", f.DpOrden() == "01 A 02 B 03 C 04 D 05 E" && f.songList.dpMedallas == 0 && f.songList.dpLetreros);
            DpSi("ninguna pedida: los nombres sin numero", f.DpNombres() == "A|B|C|D|E");

            f.songCounts["/m/04 D.mp3"] = 9; f.songCounts["/m/02 B.mp3"] = 3; f.songCounts["/m/05 E.mp3"] = 3;
            string antes = f.DpNombres();
            int datos = f.songList.Datos;
            DpSi("pedir con el disco abierto no mueve nada (ni los nombres ni las medallas)", f.DpOrden() == "01 A 02 B 03 C 04 D 05 E" && antes == "A|B|C|D|E" && f.songList.dpMedallas == 0 && f.songList.Datos == datos);
            f.DpEntra(a);
            DpSi("al volver a entrar: de mas a menos, empates y sin pedir en el orden del disco", f.DpOrden() == "04 D 02 B 05 E 01 A 03 C" && f.songList.dpMedallas == 3);
            DpSi("el mismo disco y las mismas canciones con otro orden: cada renglon dice el nombre de SU cancion (lo que pide es songItems[i])", f.DpNombres() == "D|B|E|A|C");
            DpSi("la pagina horneada se rehace (cambia su firma)", f.songList.Datos != datos);
            DpSi("a.Tracks no se toca", string.Join(" ", a.Tracks.Select(t => t.Path)) == tracks);
            DpColaPos(f)["/m/05 E.mp3"] = 1;
            DpSi("«EN COLA» va con su cancion (se mira por la ruta del renglon)", Enumerable.Range(0, 5).Count(i => DpColaPos(f).ContainsKey(((Track)f.songItems[i]).Path)) == 1 && ((Track)f.songItems[2]).Title == "05 E" && f.RocolaOsD59Nombre(2, "") == "E");

            f.songCounts.Clear(); f.songCounts["/m/03 C.mp3"] = 1;
            f.DpEntra(a);
            DpSi("una sola pedida: sube y lleva una sola medalla", f.DpOrden() == "03 C 01 A 02 B 04 D 05 E" && f.songList.dpMedallas == 1 && f.DpNombres() == "C|A|B|D|E");

            // numeros solo en algunas: se quitan por su lugar en el disco, no por el de la lista
            Album m = DpDisco("Mezcla", "/m/01 Alba.mp3", "/m/02 Brisa.mp3", "/m/1979.mp3");
            f.songCounts["/m/1979.mp3"] = 5;
            f.DpEntra(m);
            DpSi("numeros de pista: se limpian por el lugar en el disco («1979» se queda)", f.DpNombres() == "1979|Alba|Brisa");

            Album solo = DpDisco("Solo", "/m/01 Unica.mp3");
            f.songCounts["/m/01 Unica.mp3"] = 4;
            f.DpEntra(solo);
            DpSi("una sola cancion: sin medalla", f.songList.dpMedallas == 0 && f.songList.dpLetreros);

            // Spotify: sus ultimos 7 dias (songCounts no las cuenta); la ruta puede llevar «#artista»
            Album s = DpDisco("Sp", "spotify:track:uno", "spotify:track:dos#art", "spotify:track:tres", "/m/09 Mia.mp3");
            f.RocolaOsSpSemanaAsegura(DateTime.Now);
            string hoy = ClaveNoche(DateTime.Now);
            for (int i = 0; i < 4; i++) DpSemana(f).Cuenta("spotify:track:dos", "Dos", "Alma", 1000, 0, hoy);
            DpSemana(f).Cuenta("spotify:track:tres", "Tres", "Alma", 1000, 0, hoy);
            f.songCounts["spotify:track:uno"] = 50;   // (no vale: las de Spotify cuentan sus 7 dias)
            f.songCounts["/m/09 Mia.mp3"] = 2;
            f.DpEntra(s);
            DpSi("Spotify: ordena por sus veces de 7 dias, junto a las tuyas por sus cuentas", string.Join(" ", f.songItems.Select(o => ((Track)o).Path)) == "spotify:track:dos#art /m/09 Mia.mp3 spotify:track:tres spotify:track:uno" && f.songList.dpMedallas == 3);

            // la ficha rapida: las mismas cuentas y las mismas 3 que la lista
            foreach (Album x in new[] { a, s, m })
            {
                var rutas = x.Tracks.Select(t => t.Path).ToList();
                bool pedidas; List<int> top = MasPedidas(rutas, f.RocolaOsDpCuentasFicha(x, rutas), out pedidas);
                f.DpEntra(x);
                DpSi("la ficha de «" + x.Name + "»: sus 3 son las 3 de la lista", pedidas && rocolaOsDpFichaMetal
                    && top.Select((i, k) => ReferenceEquals(x.Tracks[i], f.songItems[k])).All(v => v));
            }

            // los que no llevan
            Album top10 = DpDisco("Top", "/m/a.mp3", "/m/b.mp3"); top10.IsTop = true; f.songCounts["/m/b.mp3"] = 7;
            f.DpEntra(top10);
            DpSi("«Lo mas sonado»: como estaba", !f.songList.dpLetreros && f.songList.dpMedallas == 0 && f.DpOrden() == "a b");
            f.currentLetter = VideoMark; f.DpEntra(DpDisco("Video", "/m/a.mp3", "/m/b.mp3"));
            DpSi("videos: como estaba", !f.songList.dpLetreros && f.DpOrden() == "a b");
            f.currentLetter = 'A';
            Album oro = DpDisco("Oro", "/m/a.mp3", "/m/b.mp3");
            lock (RocolaOsDoradoAlbumes) RocolaOsDoradoAlbumes.Add(oro, "Alma");
            f.DpEntra(oro);
            var rOro = oro.Tracks.Select(t => t.Path).ToList();
            DpSi("el disco dorado: su orden, sin medallas, con los circulos y letreros; su ficha como estaba", f.DpOrden() == "a b" && f.songList.dpMedallas == 0 && f.songList.dpLetreros
                && ReferenceEquals(f.RocolaOsDpCuentasFicha(oro, rOro), f.songCounts) && !rocolaOsDpFichaMetal);

            // el disco que llego incompleto: con el ya abierto y el cursor dentro, llegan mas (una de ellas, la mas pedida)
            f.songCounts.Clear(); f.songCounts["/m/02 B.mp3"] = 2; f.songCounts["/m/05 E.mp3"] = 9;
            Album medio = DpDisco("Medio", "/m/01 A.mp3", "/m/02 B.mp3", "/m/03 C.mp3");
            f.DpEntra(medio);
            f.songSel = 1;   // sobre «01 A»
            var llegan = DpDisco("Medio", "/m/01 A.mp3", "/m/02 B.mp3", "/m/03 C.mp3", "/m/04 D.mp3", "/m/05 E.mp3");
            medio.Tracks.Clear(); medio.Tracks.AddRange(llegan.Tracks);   // objetos nuevos, como al volver a pedirlo
            f.songCounts["/m/03 C.mp3"] = 30;   // (se pidio con el disco abierto)
            f.RocolaOsDpLlena(medio);
            DpSi("llegan mas con el disco abierto: las que estaban, en su sitio; las nuevas, al final", f.DpOrden() == "02 B 01 A 03 C 04 D 05 E" && f.songList.dpMedallas == 1);
            DpSi("el cursor sigue en su cancion", ((Track)f.songItems[f.songSel]).Title == "01 A");
            DpSi("cada renglon dice el nombre de SU cancion y son las del disco nuevo", f.DpNombres() == "B|A|C|D|E" && f.songItems.All(o => medio.Tracks.Contains((Track)o)));
            f.songItems.Clear(); f.songItems.Add(rocolaOsFichaFila); f.songSel = 0;
            f.RocolaOsDpLlena(medio);
            DpSi("si solo estaba «Cargando canciones…», salen como al entrar", f.DpOrden() == "03 C 05 E 02 B 01 A 04 D" && f.songList.dpMedallas == 3 && f.songSel == 0);

            // «Lo mejor de ARTISTA» con el disco dorado apagado: se sigue completando, no se ordena
            Album mejor = DpDisco("Mejor", "/m/01 A.mp3", "/m/02 B.mp3", "/m/03 C.mp3");
            f.rocolaOsSpCancionesDe = new Dictionary<Album, RocolaOsSpotifyCancionesDe> { { mejor, new RocolaOsSpotifyCancionesDe() } };
            f.DpEntra(mejor);
            DpSi("«Lo mejor» sin dorado: su orden, sin medallas, con circulos y letreros", f.DpOrden() == "01 A 02 B 03 C" && f.songList.dpMedallas == 0 && f.songList.dpLetreros
                && ReferenceEquals(f.RocolaOsDpCuentasFicha(mejor, mejor.Tracks.Select(t => t.Path).ToList()), f.songCounts));
            f.songSel = 2; mejor.Tracks.Add(DpDisco("x", "/m/05 E.mp3").Tracks[0]);
            f.RocolaOsDpLlena(mejor);
            DpSi("y al llegar mas, nada se mueve", f.DpOrden() == "01 A 02 B 03 C 05 E" && f.songSel == 2);

            // apagada: como antes
            RocolaOs.PonAjuste(RocolaOsDp.K, "0");
            f.songCounts.Clear(); f.songCounts["/m/04 D.mp3"] = 9;
            f.DpEntra(a);
            var rA = a.Tracks.Select(t => t.Path).ToList();
            DpSi("con disco_pedidas=0: el orden del disco, nada nuevo y la ficha con sus cuentas de siempre", f.DpOrden() == "01 A 02 B 03 C 04 D 05 E" && !f.songList.dpLetreros && f.songList.dpMedallas == 0
                && f.DpNombres() == "A|B|C|D|E" && ReferenceEquals(f.RocolaOsDpCuentasFicha(a, rA), f.songCounts) && !rocolaOsDpFichaMetal);
            RocolaOs.PonAjuste(RocolaOsDp.K, "1");

            // (la 59) los numeros de pista que se colaban, y los nombres que de verdad empiezan con numero
            Func<string[], string> limpia = x => string.Join("|", RocolaOsD59.Limpia(x));
            DpSi("un disco de una cancion pierde su «01»", limpia(new[] { "01 Una Noche" }) == "Una Noche");
            DpSi("«19 Días y 500 Noches» y «99 Problemas» no se tocan", limpia(new[] { "19 Días y 500 Noches" }) == "19 Días y 500 Noches" && limpia(new[] { "99 Problemas", "Otra" }) == "99 Problemas|Otra");
            DpSi("pistas 01, 08 y 10 de un disco: sin numero", limpia(new[] { "01 Alba", "08 Brisa", "10 El Rey" }) == "Alba|Brisa|El Rey");
            string ocho = "08 Hotel California", diez = "10 El Rey";
            bool o = RocolaOsT59SinCero(ref ocho), d = RocolaOsT59SinCero(ref diez);
            DpSi("en el buscador: «08 Hotel California» pierde el numero", !RocolaOsVista59.Textos || (o && ocho == "Hotel California" && !d));
            Album pistas = DpDisco("Pistas", "/m/01 Alba.mp3", "/m/19 Días y 500 Noches.mp3", "/m/10 El Rey.mp3");
            Func<int, string> fila = i => RocolaOsNombreFila(new PlayItem { Disc = pistas, Song = pistas.Tracks[i] }, pistas.Tracks[i].Title);
            DpSi("en la fila: con todas numeradas y distintas se quita el numero de cada una", !RocolaOsVista59.Textos || (fila(0) == "Alba" && fila(2) == "El Rey"));
            Album suelto = DpDisco("Suelto", "/m/99 Problemas.mp3", "/m/Otra.mp3");
            DpSi("en la fila: «99 Problemas» se queda", RocolaOsNombreFila(new PlayItem { Disc = suelto, Song = suelto.Tracks[0] }, "99 Problemas") == "99 Problemas");

            // (la 59) la ficha de la pared siempre con tres renglones, sin inventar
            bool ped = true; var tres = RocolaOsFichaCompleta(new List<int> { 4 }, 10, ref ped);
            DpSi("ficha: una pedida y 10 canciones: 3 renglones y ya no dice «las mas pedidas»", !RocolaOs.Activo || (string.Join(" ", tres) == "4 0 1" && !ped));
            bool ped2 = true; var dos = RocolaOsFichaCompleta(new List<int> { 1 }, 2, ref ped2);
            DpSi("ficha: un disco de 2 no inventa renglones", !RocolaOs.Activo || (dos.Count == 2 && !ped2));

            DpSi("el renglon del titulo", RocolaOsDp.Renglon == "Las más pedidas van primero");

            f.DpEntra(a); long m0 = GC.GetTotalMemory(true);
            for (int i = 0; i < 2000; i++) f.DpEntra(a);
            long crece = GC.GetTotalMemory(true) - m0;
            DpSi("memoria: 2000 entradas al disco no dejan nada guardado (" + crece / 1024 + " KB)", crece < 256 * 1024);

            Console.WriteLine(dpMal == 0 ? "TODO BIEN (" + dpBien + ")" : "FALLAN " + dpMal + " de " + (dpBien + dpMal));
            return dpMal == 0 ? 0 : 1;
        }
    }
}
