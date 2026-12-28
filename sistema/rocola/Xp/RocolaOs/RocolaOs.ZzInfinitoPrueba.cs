// LA PRUEBA DEL INFINITO (la 59): rocola-xp --prueba-infinito
//   1. Lo puro, con una biblioteca inventada: los nombres, la lista de gustos de fabrica, el catalogo, y lo que NUNCA (corridos y banda modernos,
//      lo regional sin semilla regional, karaoke, navidenas fuera de su turno, lo que sono en 3 h, el mismo artista que las ultimas 3) en 300 elecciones;
//      que respeta la mezcla de la semilla; que una navidena sale solo cuando toca y es del estilo de «Last Christmas».
//   2. EL BANCO (con ROCOLA_INF_CATALOGO=ruta del rocola_catalogo.tsv.gz de verdad): tramos de la lista de gustos del dueno como semilla y 15 canciones
//      seguidas de cada uno, como si Spotify contestara (los artistas del catalogo con 3 canciones inventadas). Dice que puso y si se parece.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsZzInfinitoPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-infinito", Form1.RocolaOsInfPrueba); RocolaOsOrdenes.Si("--infinito-intensidad", Form1.RocolaOsInfIntensidadOrden); }
    }

    public partial class Form1
    {
        private static int infBien, infMal;
        private static void InfSi(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) infBien++; else infMal++; }

        // un artista inventado de tu musica (un disco por titulo; «hit»: la misma cancion en dos discos)
        private static InfArtista InfLocal(InfIndice ix, string nombre, string genero, int anio, string pais, params string[] titulos)
        {
            InfArtista a = new InfArtista { Nombre = nombre, Key = RocolaOsInfArtKey(nombre), Genero = GenreLabel(genero), Anio = anio, Pais = pais, Fama = 100000, Discos = new List<Album>() };
            Album d = new Album { Name = "Disco de " + nombre, Artist = nombre, Folder = "/m/" + nombre };
            Album d2 = new Album { Name = "Exitos de " + nombre, Artist = nombre, Folder = "/m/" + nombre + "/exitos" };
            foreach (string t0 in titulos)
            {
                bool hit = t0.StartsWith("*", StringComparison.Ordinal); string t = hit ? t0.Substring(1) : t0;
                d.Tracks.Add(new Track { Path = "/m/" + nombre + "/" + t + ".mp3", Artist = nombre, Title = t, Album = d.Name, Genre = genero });
                if (hit) d2.Tracks.Add(new Track { Path = "/m/" + nombre + "/exitos/" + t + ".mp3", Artist = nombre, Title = t, Album = d2.Name, Genre = genero });
            }
            a.Discos.Add(d); if (d2.Tracks.Count > 0) a.Discos.Add(d2);
            ix.Artistas[a.Key] = a; ix.ArtistasLocales++;
            return a;
        }
        private static InfSemilla InfSem(InfIndice ix, string artista, string titulo, double peso, bool manual)
        {
            InfPieza p = new InfPieza { Titulo = titulo, Artista = artista, ArtKey = RocolaOsInfArtKey(artista), TitKey = RocolaOsInfTitKey(titulo) };
            RocolaOsInfCompleta(ix, p);
            return new InfSemilla { P = p, Peso = peso, Manual = manual };
        }

        internal static int RocolaOsInfPrueba(string[] args)
        {
            infBien = infMal = 0;
            // ---------- los nombres
            InfSi("artista: «The Doors» = «Doors»", RocolaOsInfArtKey("The Doors") == RocolaOsInfArtKey("Doors"));
            InfSi("artista: «Bunbury, Fito Paez» (Spotify) es Bunbury", RocolaOsInfArtKey("Bunbury, Fito Paez") == RocolaOsInfArtKey("Bunbury"));
            InfSi("artista: «Oliver Tree & Robin Schulz» es Oliver Tree", RocolaOsInfArtKey("Oliver Tree & Robin Schulz") == RocolaOsInfArtKey("Oliver Tree"));
            InfSi("artista: «Daryl Hall & John Oates» se queda entero", RocolaOsInfArtKey("Daryl Hall & John Oates") != RocolaOsInfArtKey("Daryl Hall"));
            InfSi("titulo: «Last Christmas (Single Version)» = «Last Christmas»", RocolaOsInfTitKey("Last Christmas (Single Version)") == RocolaOsInfTitKey("Last Christmas"));
            InfSi("titulo: «03 Noche de Tormenta» = «Noche de Tormenta»; «1979» se queda", RocolaOsInfTitKey("03 Noche de Tormenta") == RocolaOsInfTitKey("Noche de Tormenta") && RocolaOsInfSinNumero("1979") == "1979" && RocolaOsInfSinNumero("12. Eclipse") == "Eclipse");
            {   // (infinito-b9) el titulo que se ve
                string[][] casos = { new[] { "17 Años", "17 Años" }, new[] { "99 Luftballons", "99 Luftballons" }, new[] { "1979", "1979" }, new[] { "01 - Noche", "Noche" },
                    new[] { "03 Noche", "Noche" }, new[] { "12. Eclipse", "Eclipse" }, new[] { "01 - Noche de Ronda", "Noche de Ronda" } };
                string mal = ""; foreach (string[] c in casos) if (RocolaOsInfTituloVisible(c[0]) != c[1]) mal += c[0] + " -> " + RocolaOsInfTituloVisible(c[0]) + "; ";
                InfSi("el titulo que se ve no pierde sus numeros y quita el de pista " + mal, mal.Length == 0);
            }
            InfSi("lo de ahora por su nombre largo: «Banda MS de Sergio Lizárraga» y «La Adictiva Banda San José de Mesillas» si; «Xavier Rudd» y «Caifanes» no",
                RocolaOsInfEsModerno(new InfPieza { ArtKey = RocolaOsInfArtKey("Banda MS de Sergio Lizárraga") }, null) && RocolaOsInfEsModerno(new InfPieza { ArtKey = RocolaOsInfArtKey("La Adictiva Banda San José de Mesillas") }, null)
                && !RocolaOsInfEsModerno(new InfPieza { ArtKey = RocolaOsInfArtKey("Xavier Rudd") }, null) && !RocolaOsInfEsModerno(new InfPieza { ArtKey = RocolaOsInfArtKey("Caifanes") }, null));
            // (bug infinito-1) LOS INVITADOS: Spotify junta los artistas («A, B») y la clave solo guarda el primero; el titulo puede traer al de la lista
            Func<string, string, bool> mod = (art, tit) => RocolaOsInfEsModerno(new InfPieza { Artista = art, ArtKey = RocolaOsInfArtKey(art), Titulo = tit, TitKey = RocolaOsInfTitKey(tit) }, null);
            InfSi("con un invitado de la lista tampoco: «CHANEL» de «Becky G, Peso Pluma», «Bizarrap, Natanael Cano», «Peso Pluma: Bzrp Music Sessions» de Bizarrap, «100 Años (Con Calibre 50)», «(with Peso Pluma)», «Otro & Junior H», «feat. Grupo Frontera»",
                mod("Becky G, Peso Pluma", "CHANEL") && mod("Bizarrap, Natanael Cano", "Natanael Cano: Bzrp Music Sessions, Vol. 59/66") && mod("Bizarrap", "Peso Pluma: Bzrp Music Sessions, Vol. 55/66")
                && mod("Carlos Rivera", "100 Años (Con Calibre 50)") && mod("Ozuna", "Algo (with Peso Pluma)") && mod("Otro & Junior H", "Una") && mod("Alguien feat. Grupo Frontera", "Otra") && mod("Alguien", "Otra feat. Natanael Cano"));
            {   // (infinito-b2) las palabras del nombre
                Func<string, bool> reg = art => RocolaOsInfEsRegional(new InfPieza { Artista = art, ArtKey = RocolaOsInfArtKey(art) }, null);
                InfSi("por su nombre son banda o regional: La Original Banda El Limón, Banda Cuisillos, Banda Los Sebastianes, Mariachi Vargas, «Los Norteños»; no lo son Banda Blanca, Caifanes, The Band ni Bandalos Chinos",
                    reg("La Original Banda El Limón") && reg("Banda Cuisillos") && reg("Banda Los Sebastianes") && reg("Mariachi Vargas de Tecalitlán") && reg("Los Norteños")
                    && !reg("Banda Blanca") && !reg("Caifanes") && !reg("The Band") && !reg("Bandalos Chinos"));
                InfSi("de ahora (lista): La Trakalosa, Banda Los Sebastianes, Grupo Codiciado, Clave Especial", mod("Edwin Luna y La Trakalosa de Monterrey", "X") && mod("Banda Los Sebastianes", "X") && mod("Grupo Codiciado", "X") && mod("Clave Especial", "X"));
            }
            InfSi("sin invitado de la lista sigue valiendo: «El Fantasma» de Árbol, «September» de «Earth, Wind & Fire», «CHANEL» de Becky G sola, «Rakata» de «Wisin & Yandel», «Quevedo: Bzrp Music Sessions»",
                !mod("Árbol", "El Fantasma") && !mod("Earth, Wind & Fire", "September") && !mod("Becky G", "CHANEL") && !mod("Wisin & Yandel", "Rakata") && !mod("Bizarrap, Quevedo", "Quevedo: Bzrp Music Sessions, Vol. 52"));
            // ---------- la lista de gustos de fabrica
            string de;
            List<InfGusto> gustos = RocolaOsInfLeeGustos(null, out de);
            int dm = 0, wham = 0; foreach (InfGusto g in gustos) { if (g.ArtKey == RocolaOsInfArtKey("Depeche Mode")) dm++; if (g.ArtKey == RocolaOsInfArtKey("Wham!") && g.TitKey == RocolaOsInfTitKey("Last Christmas")) wham++; }
            InfSi("gustos de fabrica: " + gustos.Count + " canciones (250 o mas)", gustos.Count >= 250);
            InfSi("gustos: Depeche Mode tiene " + dm + " (20 o mas) y esta «Last Christmas» de Wham!", dm >= 20 && wham == 1);
            // ---------- el catalogo
            {
                InfIndice cx = new InfIndice();
                string txt = "#rocola-catalogo\t1\t2026-11-14\t2\t3\nL\tD\t1\t2\nA\tDepeche Mode\tElectronica\t99603\t762310PdDnwsDxAQxzQkfX\tGB\tw\nD\tViolator\t1990\t\tx\t1\nD\tMusic for the Masses\t1987\t\tx\t1\nD\tSongs of Faith\t1993\t\tx\t1\n"
                    + "A\tDesconocido\tRock\t100\t\t\tw\nD\tX\t2001\t\tx\t1\n";
                RocolaOsInfLeeCatalogo(Encoding.UTF8.GetBytes(txt), cx, new HashSet<string>());
                InfArtista a; cx.Artistas.TryGetValue(RocolaOsInfArtKey("Depeche Mode"), out a);
                InfSi("catalogo: Depeche Mode, Electronica, GB, 1990, fama 99603", a != null && a.Genero == "Electronica" && a.Pais == "GB" && a.Anio == 1990 && a.Fama == 99603);
                InfSi("catalogo: un artista con poca fama (y no de gustos) no entra", !cx.Artistas.ContainsKey(RocolaOsInfArtKey("Desconocido")));
            }

            // ---------- una biblioteca inventada
            InfIndice ix = new InfIndice();
            InfLocal(ix, "Depeche Mode", "Synthpop", 1987, "GB", "*Enjoy the Silence", "Personal Jesus", "*Just Can't Get Enough", "Strangelove");
            InfLocal(ix, "Pet Shop Boys", "Synthpop", 1987, "GB", "*West End Girls", "It's a Sin", "Domino Dancing");
            InfLocal(ix, "New Order", "Synthpop", 1985, "GB", "*Blue Monday", "Bizarre Love Triangle");
            InfLocal(ix, "Heroes del Silencio", "Rock en español", 1990, "ES", "*Entre dos tierras", "La chispa adecuada", "Maldito duende");
            InfLocal(ix, "Caifanes", "Rock en español", 1990, "MX", "*La negra Tomasa", "Afuera", "No dejes que");
            InfLocal(ix, "Soda Stereo", "Rock en español", 1986, "AR", "*De musica ligera", "Persiana americana");
            InfLocal(ix, "Rammstein", "Industrial Metal", 1997, "DE", "*Du hast", "Sonne", "Engel");
            InfLocal(ix, "Peso Pluma", "Corridos tumbados", 2023, "MX", "*Ella baila sola", "La bebe");
            InfLocal(ix, "Los Tigres del Norte", "Norteño", 1988, "MX", "*Contrabando y traicion", "Jefe de jefes", "La puerta negra");
            InfLocal(ix, "Banda Nueva", "Banda", 2016, "MX", "Me gusta la fiesta", "El ultimo trago");
            InfLocal(ix, "Karaoke Hits", "Karaoke", 2010, "US", "Bohemian Rhapsody (Karaoke)", "My Way (Karaoke)");
            InfLocal(ix, "Mariah Carey", "Pop", 1994, "US", "All I Want for Christmas Is You", "Hero");
            InfLocal(ix, "Wham!", "Pop", 1984, "GB", "*Last Christmas", "Wake Me Up Before You Go-Go", "Careless Whisper");
            InfLocal(ix, "Villancicos Infantiles", "Navidad", 2000, "MX", "Campana sobre campana", "Los peces en el rio");
            RocolaOsInfCierraIndice(ix, gustos);
            // las del navideno de Mariah y Wham llevan su genero; los villancicos «Navidad»
            Random rnd = new Random(2412);
            Func<InfPedido> pedBase = delegate
            {
                InfPedido p = new InfPedido { SpotifyOk = false, Diciembre = true, TocaNavidad = false, Firma = "x" };
                p.Semillas.Add(InfSem(ix, "Depeche Mode", "Enjoy the Silence", 2, true));
                p.Semillas.Add(InfSem(ix, "Pet Shop Boys", "West End Girls", 1.5, true));
                p.Semillas.Add(InfSem(ix, "Depeche Mode", "Personal Jesus", 1.2, true));
                return p;
            };
            Dictionary<string, int> cuantos = new Dictionary<string, int>(StringComparer.Ordinal);
            int nunca = 0, regional = 0, karaoke = 0, navid = 0, nulos = 0, electro = 0, n = 300;
            for (int i = 0; i < n; i++)
            {
                InfEleccion e = RocolaOsInfElige(ix, pedBase(), rnd, null);
                if (e.Pieza == null) { nulos++; continue; }
                InfPieza p = e.Pieza;
                int c; cuantos.TryGetValue(p.Artista, out c); cuantos[p.Artista] = c + 1;
                if (p.Artista == "Peso Pluma" || p.Artista == "Banda Nueva") nunca++;
                if (p.Artista == "Los Tigres del Norte") regional++;
                if (p.Artista == "Karaoke Hits") karaoke++;
                if (RocolaOsInfEsNavidena(p)) navid++;
                if (p.Genero == "Electronica" || p.Genero == "Pop") electro++;
            }
            StringBuilder reparto = new StringBuilder(); foreach (KeyValuePair<string, int> kv in cuantos) reparto.Append(kv.Key).Append(' ').Append(kv.Value).Append("; ");
            Console.WriteLine("      semilla electronica (Depeche Mode, Pet Shop Boys): " + reparto);
            InfSi("siempre hay que poner (" + nulos + " sin nada de " + n + ")", nulos == 0);
            InfSi("nunca corridos ni banda modernos (" + nunca + ")", nunca == 0);
            InfSi("sin semilla regional, nada regional (" + regional + ")", regional == 0);
            InfSi("nunca karaoke (" + karaoke + ")", karaoke == 0);
            InfSi("sin tocar, ninguna navidena (" + navid + ")", navid == 0);
            InfSi("con semilla electronica, la mayoria electronica o pop (" + electro + " de " + n + ")", electro >= n * 0.6);
            // la mezcla: 3 de rock en espanol y 1 de electronica -> mas rock
            {
                int rock = 0, elec = 0;
                for (int i = 0; i < n; i++)
                {
                    InfPedido p = new InfPedido { Diciembre = false, Firma = "y" };
                    p.Semillas.Add(InfSem(ix, "Heroes del Silencio", "Entre dos tierras", 1.5, true));
                    p.Semillas.Add(InfSem(ix, "Caifanes", "La negra Tomasa", 1.5, true));
                    p.Semillas.Add(InfSem(ix, "Soda Stereo", "De musica ligera", 1.5, true));
                    p.Semillas.Add(InfSem(ix, "Depeche Mode", "Enjoy the Silence", 1.5, true));
                    InfEleccion e = RocolaOsInfElige(ix, p, rnd, null);
                    if (e.Pieza == null) continue;
                    if (e.Pieza.Genero == "Rock" || e.Pieza.Genero == "Latino") rock++; else if (e.Pieza.Genero == "Electronica") elec++;
                }
                InfSi("la mezcla: 3 de rock y 1 de electronica dan mas rock (" + rock + " rock, " + elec + " electronica)", rock > elec && elec > 0);
            }
            // lo que sono en 3 h y los ultimos 3 artistas
            {
                bool malo = false;
                for (int i = 0; i < 100 && !malo; i++)
                {
                    InfPedido p = pedBase();
                    p.Recientes.Add(RocolaOsInfArtKey("Pet Shop Boys") + "\n" + RocolaOsInfTitKey("It's a Sin"));
                    p.UltimosArtistas.Add(RocolaOsInfArtKey("Depeche Mode"));
                    InfEleccion e = RocolaOsInfElige(ix, p, rnd, null);
                    if (e.Pieza != null && (e.Pieza.Artista == "Depeche Mode" || e.Pieza.Titulo == "It's a Sin")) malo = true;
                }
                InfSi("no repite lo de las ultimas 3 h ni el artista de las ultimas 3", !malo);
            }
            // regional: con una de los Tigres puesta a mano, lo viejito si; lo moderno nunca
            {
                int tigres = 0, modernos = 0;
                for (int i = 0; i < n; i++)
                {
                    InfPedido p = new InfPedido { Diciembre = false, Firma = "z" };
                    p.Semillas.Add(InfSem(ix, "Los Tigres del Norte", "Jefe de jefes", 2, true));
                    p.Semillas.Add(InfSem(ix, "Caifanes", "Afuera", 1, true));
                    InfEleccion e = RocolaOsInfElige(ix, p, rnd, null);
                    if (e.Pieza == null) continue;
                    if (e.Pieza.Artista == "Los Tigres del Norte") tigres++;
                    if (e.Pieza.Artista == "Peso Pluma" || e.Pieza.Artista == "Banda Nueva") modernos++;
                }
                InfSi("con regional puesto a mano: regional viejito si (" + tigres + "), moderno nunca (" + modernos + ")", tigres > 0 && modernos == 0);
            }
            // navidad: cuando toca, una de la lista (no villancicos); fuera de diciembre no toca
            {
                int buenas = 0, malas = 0;
                for (int i = 0; i < 100; i++)
                {
                    InfPedido p = pedBase(); p.TocaNavidad = true;
                    InfEleccion e = RocolaOsInfElige(ix, p, rnd, null);
                    if (e.Pieza == null) continue;
                    if (e.Pieza.Artista == "Wham!" || e.Pieza.Artista == "Mariah Carey") buenas++; else malas++;
                }
                InfSi("cuando toca navidad: «Last Christmas» o «All I Want...» (" + buenas + "), nunca villancicos ni otra (" + malas + ")", buenas == 100 && malas == 0);
            }
            // con la fila vacia y sin nada que haya sonado: los gustos
            {
                InfPedido p = new InfPedido { Firma = "v" };
                InfEleccion e = RocolaOsInfElige(ix, p, rnd, null);
                InfSi("sin semilla y sin nada sonado en la rocola, de la lista de arranque: «" + (e.Pieza != null ? e.Pieza.Titulo + "» de " + e.Pieza.Artista : "nada»"), e.Pieza != null);
                // con lo mas sonado de la rocola: de ahi (y lo regional mas sonado no cuenta)
                string[] sonados = { "Depeche Mode", "Pet Shop Boys", "New Order", "Caifanes" };
                foreach (string sn in sonados) ix.Artistas[RocolaOsInfArtKey(sn)].Veces = 40;
                ix.Artistas[RocolaOsInfArtKey("Los Tigres del Norte")].Veces = 900; ix.Artistas[RocolaOsInfArtKey("Peso Pluma")].Veces = 900;
                int deAqui = 0, reg = 0;
                for (int i = 0; i < 100; i++)
                {
                    e = RocolaOsInfElige(ix, new InfPedido { Firma = "v" }, rnd, null);
                    if (e.Pieza == null) continue;
                    if (e.Por.Contains("lo que mas suena aqui")) deAqui++;
                    if (e.Pieza.Artista == "Los Tigres del Norte" || e.Pieza.Artista == "Peso Pluma" || e.Pieza.Artista == "Banda Nueva") reg++;
                }
                InfSi("sin semilla pero con lo mas sonado de la rocola: sale de ahi (" + deAqui + " de 100) y sin lo regional (" + reg + ")", deAqui == 100 && reg == 0);
                foreach (InfArtista a in ix.Artistas.Values) a.Veces = 0;
            }
            // «QUE SE ADAPTE A TODO»: la lista del dueno ya no da puntos (dos artistas iguales en todo; uno esta en su lista y el otro no)
            {
                InfIndice gx = new InfIndice();
                Action<string> arma2 = delegate (string nombre)
                {
                    InfArtista a = InfLocal(gx, nombre, "Rock en español", 1995, "ES", "Uno de " + nombre, "Dos de " + nombre, "Tres de " + nombre, "Cuatro de " + nombre);
                    foreach (Album d in a.Discos) foreach (Track t in d.Tracks) lock (rocolaOsInfSonidos) rocolaOsInfSonidos[t.Path] = new RocolaOsInfSonido { Intensidad = 0.6f, Vale = true };
                };
                arma2("Bunbury"); arma2("Grupo Que No Esta"); arma2("La Semilla");
                RocolaOsInfCierraIndice(gx, gustos);
                int deLista = 0, otro = 0;
                for (int i = 0; i < 400; i++)
                {
                    InfPedido p = new InfPedido { Firma = "g" };
                    InfSemilla s1 = InfSem(gx, "La Semilla", "Uno de La Semilla", 2, true); s1.P.Ruta = "/m/La Semilla/Uno de La Semilla.mp3"; p.Semillas.Add(s1);
                    p.UltimosArtistas.Add(RocolaOsInfArtKey("La Semilla"));
                    InfEleccion e = RocolaOsInfElige(gx, p, rnd, null);
                    if (e.Pieza == null) continue;
                    if (e.Pieza.Artista == "Bunbury") deLista++; else if (e.Pieza.Artista == "Grupo Que No Esta") otro++;
                }
                InfSi("la lista del dueno ya no inclina: uno de su lista " + deLista + " y uno igual que no esta " + otro + " (de 400, parejos)", deLista + otro == 400 && deLista > 140 && otro > 140);
            }
            // CUMBIA: va como cualquier genero (si alguien pone cumbia, sigue cumbia, tambien de ahora), sin abrirle la puerta a la banda ni al norteno
            {
                InfIndice cx = new InfIndice();
                InfLocal(cx, "Los Angeles Azules", "Cumbia", 2013, "MX", "*Como te voy a olvidar", "El liston de tu pelo", "17 años");
                InfLocal(cx, "Grupo Cañaveral", "Cumbia", 2016, "MX", "*Tiene espinas el rosal", "No te voy a perdonar", "Echarme al olvido");
                InfLocal(cx, "La Sonora Dinamita", "Cumbia", 1990, "CO", "*Que nadie sepa mi sufrir", "Mi cucu", "Se me perdio la cadenita");
                InfLocal(cx, "Banda Nueva", "Banda", 2016, "MX", "Me gusta la fiesta", "El ultimo trago");
                InfLocal(cx, "Los Tigres del Norte", "Norteño", 1988, "MX", "*Contrabando y traicion", "Jefe de jefes", "La puerta negra");
                RocolaOsInfCierraIndice(cx, new List<InfGusto>());
                int cumbia = 0, banda = 0, norteno = 0, nada = 0;
                for (int i = 0; i < 300; i++)
                {
                    InfPedido p = new InfPedido { Firma = "c" };
                    InfSemilla s1 = InfSem(cx, "Los Angeles Azules", "Como te voy a olvidar", 2, true); s1.P.GeneroCrudo = "Cumbia"; s1.P.Genero = GenreLabel("Cumbia"); p.Semillas.Add(s1);
                    p.UltimosArtistas.Add(RocolaOsInfArtKey("Los Angeles Azules"));
                    InfEleccion e = RocolaOsInfElige(cx, p, rnd, null);
                    if (e.Pieza == null) { nada++; continue; }
                    if (e.Pieza.Artista == "Banda Nueva") banda++; else if (e.Pieza.Artista == "Los Tigres del Norte") norteno++; else cumbia++;
                }
                InfSi("alguien pone cumbia: sigue cumbia, tambien la de ahora (" + cumbia + " de 300), sin banda (" + banda + ") ni norteno (" + norteno + ")", cumbia == 300 && banda == 0 && norteno == 0 && nada == 0);
            }
            // toca navidena y no hay ninguna que poner (sin Spotify y sin ninguna en tu musica): va una normal, no el silencio
            {
                InfIndice nx = new InfIndice();
                InfLocal(nx, "Uno", "Rock", 1990, "MX", "A de Uno", "B de Uno");
                InfLocal(nx, "Dos", "Rock", 1991, "MX", "A de Dos", "B de Dos");
                RocolaOsInfCierraIndice(nx, new List<InfGusto>());
                int hubo = 0;
                for (int i = 0; i < 50; i++)
                {
                    InfPedido p = new InfPedido { Firma = "n", Diciembre = true, TocaNavidad = true, SpotifyOk = false };
                    p.Semillas.Add(InfSem(nx, "Uno", "A de Uno", 2, true)); p.UltimosArtistas.Add(RocolaOsInfArtKey("Uno"));
                    InfEleccion e = RocolaOsInfElige(nx, p, rnd, null);
                    if (e.Pieza != null && !RocolaOsInfEsNavidena(e.Pieza)) hubo++;
                }
                InfSi("toca navidena y no hay ninguna que poner: va una normal (" + hubo + " de 50), no el silencio", hubo == 50);
            }
            // «NO SE CALLA SOLO»: con poca musica y todo ya sonado, repite lo que hace mas que sono (nunca las 2 ultimas ni lo prohibido)
            {
                InfIndice px = new InfIndice();
                InfLocal(px, "Uno", "Rock", 1990, "MX", "A de Uno", "B de Uno");
                InfLocal(px, "Dos", "Rock", 1991, "MX", "A de Dos", "B de Dos");
                InfLocal(px, "Tres", "Rock", 1992, "MX", "A de Tres", "B de Tres");
                InfLocal(px, "Peso Pluma", "Corridos tumbados", 2023, "MX", "Ella baila sola", "La bebe");
                RocolaOsInfCierraIndice(px, new List<InfGusto>());
                int hubo = 0, prohibida = 0, ultima = 0, dicho = 0;
                for (int i = 0; i < 200; i++)
                {
                    InfPedido p = new InfPedido { Firma = "p" };
                    foreach (string ar in new[] { "Uno", "Dos", "Tres" }) foreach (string ti in new[] { "A de ", "B de " }) p.Recientes.Add(RocolaOsInfArtKey(ar) + "\n" + RocolaOsInfTitKey(ti + ar));
                    p.Semillas.Add(InfSem(px, "Tres", "B de Tres", 2, true)); p.Semillas.Add(InfSem(px, "Dos", "B de Dos", 1.5, true));
                    p.MuyRecientes.Add(RocolaOsInfArtKey("Tres") + "\n" + RocolaOsInfTitKey("B de Tres")); p.MuyRecientes.Add(RocolaOsInfArtKey("Dos") + "\n" + RocolaOsInfTitKey("B de Dos"));
                    p.UltimosArtistas.Add(RocolaOsInfArtKey("Tres")); p.UltimosArtistas.Add(RocolaOsInfArtKey("Dos")); p.UltimosArtistas.Add(RocolaOsInfArtKey("Uno"));
                    InfEleccion e = RocolaOsInfElige(px, p, rnd, null);
                    if (e.Pieza == null) continue;
                    hubo++;
                    if (e.Pieza.Artista == "Peso Pluma") prohibida++;
                    if (e.Pieza.Titulo == "B de Tres" || e.Pieza.Titulo == "B de Dos") ultima++;
                    if (e.Por.Contains("aunque ya sono")) dicho++;
                }
                InfSi("no se calla solo: con todo ya sonado sigue poniendo (" + hubo + " de 200) y lo dice (" + dicho + "); nunca las 2 ultimas (" + ultima + ") ni lo prohibido (" + prohibida + ")", hubo == 200 && dicho == 200 && ultima == 0 && prohibida == 0);
            }
            // EL QUE SE ACABA DE SALTAR no vuelve mientras haya otro (con poca musica ganaban sus canciones sin tocar); si solo queda el, suena
            {
                InfIndice sx = new InfIndice();
                foreach (string ar in new[] { "Uno", "Dos", "Tres", "Cuatro", "Cinco" }) InfLocal(sx, ar, "Rock", 1990, "MX", "A de " + ar, "B de " + ar);
                RocolaOsInfCierraIndice(sx, new List<InfGusto>());
                int otro = 0, solo = 0;
                for (int i = 0; i < 400; i++)
                {
                    InfPedido p = new InfPedido { Firma = "r" };
                    foreach (string ar in new[] { "Uno", "Dos", "Tres", "Cuatro" }) foreach (string ti in new[] { "A de ", "B de " })
                    { string c = RocolaOsInfArtKey(ar) + "\n" + RocolaOsInfTitKey(ti + ar); p.Recientes.Add(c); p.Recientes3.Add(c); p.Edad[c] = 240000; }
                    p.Semillas.Add(InfSem(sx, "Tres", "B de Tres", 2, true));
                    p.UltimosArtistas.Add(RocolaOsInfArtKey("Tres")); p.UltimosArtistas.Add(RocolaOsInfArtKey("Dos")); p.UltimosArtistas.Add(RocolaOsInfArtKey("Uno"));
                    p.Rechazados.Add(RocolaOsInfArtKey("Cinco")); if (i % 2 == 1) sx.Fuera.Add(RocolaOsInfArtKey("Cuatro")); else sx.Fuera.Clear();
                    InfEleccion e = RocolaOsInfElige(sx, p, rnd, null);
                    if (i % 2 == 0 ? e.Pieza != null && e.Pieza.Artista != "Cinco" : e.Pieza != null && e.Pieza.Artista == "Cinco") { if (i % 2 == 0) otro++; else solo++; }
                }
                InfSi("el artista que se acaba de saltar no vuelve si hay otro (" + otro + " de 200), y si solo queda el, suena (" + solo + " de 200)", otro == 200 && solo == 200);
            }
            // Spotify: las de su lista que no estan en tu musica salen «por buscar»; con «lo mejor» de un artista, sus canciones con su puesto
            {
                InfIndice sx = new InfIndice();
                InfLocal(sx, "Depeche Mode", "Synthpop", 1987, "GB", "Enjoy the Silence");
                RocolaOsInfCierraIndice(sx, gustos);
                InfArtista pet; sx.Artistas.TryGetValue(RocolaOsInfArtKey("Pet Shop Boys"), out pet);
                List<RocolaOsSpotifyCatalogoCancion> top = new List<RocolaOsSpotifyCatalogoCancion>();
                top.Add(new RocolaOsSpotifyCatalogoCancion { Uri = "spotify:track:aaaaaaaaaaaaaaaaaaaaa1", Titulo = "West End Girls - 2018 Remaster", Artista = "Pet Shop Boys", DuracionMs = 280000 });
                top.Add(new RocolaOsSpotifyCatalogoCancion { Uri = "spotify:track:aaaaaaaaaaaaaaaaaaaaa2", Titulo = "West End Girls", Artista = "Pet Shop Boys", DuracionMs = 280000 });
                top.Add(new RocolaOsSpotifyCatalogoCancion { Uri = "spotify:track:aaaaaaaaaaaaaaaaaaaaa3", Titulo = "Always on My Mind", Artista = "Pet Shop Boys, Otro", DuracionMs = 240000 });
                top.Add(new RocolaOsSpotifyCatalogoCancion { Uri = "spotify:track:aaaaaaaaaaaaaaaaaaaaa4", Titulo = "Otra", Artista = "Otro Artista", DuracionMs = 240000 });
                top.Add(new RocolaOsSpotifyCatalogoCancion { Uri = "spotify:track:aaaaaaaaaaaaaaaaaaaaa5", Titulo = "Larga", Artista = "Pet Shop Boys", DuracionMs = 900000 });
                if (pet == null) { pet = new InfArtista { Nombre = "Pet Shop Boys", Key = RocolaOsInfArtKey("Pet Shop Boys") }; sx.Artistas[pet.Key] = pet; }
                pet.Genero = "Electronica"; pet.DeSpotify = RocolaOsInfDeSpotify(pet, top, sx);
                // (como en la tabla de parecidos: Pet Shop Boys se parece a Depeche Mode y tiene una conocida que no esta en su «lo mejor»)
                InfArtista dms = sx.Artistas[RocolaOsInfArtKey("Depeche Mode")];
                dms.Parecidos = new List<KeyValuePair<string, float>> { new KeyValuePair<string, float>(pet.Key, 1f) };
                pet.Conocidas = new List<InfPieza> { new InfPieza { Titulo = "It's a Sin", Artista = "Pet Shop Boys", ArtKey = pet.Key, TitKey = RocolaOsInfTitKey("It's a Sin"), DurMs = 300000, Rango = 1, PorResolver = true, Genero = "Electronica", Intens = 0.7f, Conf = 0.9f } };
                InfSi("«lo mejor» de Spotify: solo las suyas y sin repetir ediciones (" + (pet != null && pet.DeSpotify != null ? pet.DeSpotify.Count : -1) + " de 5)", pet != null && pet.DeSpotify != null && pet.DeSpotify.Count == 3 && pet.DeSpotify[0].Rango == 0);
                int porBuscar = 0, spot = 0, largas = 0;
                for (int i = 0; i < 200; i++)
                {
                    InfPedido p = new InfPedido { SpotifyOk = true, Firma = "s" };
                    p.Semillas.Add(InfSem(sx, "Depeche Mode", "Enjoy the Silence", 2, true));
                    p.Semillas[0].P.Genero = "Electronica";
                    p.UltimosArtistas.Add(RocolaOsInfArtKey("Depeche Mode"));
                    InfEleccion e = RocolaOsInfElige(sx, p, rnd, null);
                    if (e.Pieza == null) continue;
                    if (e.Pieza.PorResolver) porBuscar++; else if (e.Pieza.Uri != null) spot++;
                    if (e.Pieza.Titulo == "Larga") largas++;
                }
                // (spotify-bug-3 y fiesta-4) sin red, o si una suya de Spotify no sono, el pedido va sin Spotify; la de repuesto sale de tu musica
                int deSp = 0, deAqui = 0;
                for (int i = 0; i < 50; i++)
                {
                    InfPedido p = new InfPedido { SpotifyOk = false, Firma = "s" };
                    p.Semillas.Add(InfSem(sx, "Depeche Mode", "Enjoy the Silence", 2, true)); p.Semillas[0].P.Genero = "Electronica";
                    InfEleccion e = RocolaOsInfElige(sx, p, rnd, null);
                    if (e.Pieza == null) continue;
                    if (e.Pieza.Ruta != null) deAqui++; else deSp++;
                }
                InfSi("sin Spotify (el repuesto): solo de tu musica (" + deAqui + " de 50, " + deSp + " de Spotify)", deAqui == 50 && deSp == 0);
                RocolaOsInfSpotifyBien(); RocolaOsSpotifyCatalogoApi.SinRedPrueba(0);
                bool a0 = RocolaOsInfSinSpotify();
                RocolaOsSpotifyCatalogoApi.SinRedPrueba(60000); bool a1 = RocolaOsInfSinSpotify(); RocolaOsSpotifyCatalogoApi.SinRedPrueba(0);
                rocolaOsInfSuyaUri = "spotify:track:aaaaaaaaaaaaaaaaaaaaa1";
                RocolaOsInfSpotifyNoSono("spotify:track:aaaaaaaaaaaaaaaaaaaaa2"); bool a2 = RocolaOsInfSinSpotify();   // (una pagada que no sono: no es suya)
                RocolaOsInfSpotifyNoSono("spotify:track:aaaaaaaaaaaaaaaaaaaaa1"); bool a3 = RocolaOsInfSinSpotify();
                RocolaOsInfSpotifyBien(); bool a4 = RocolaOsInfSinSpotify();
                System.Threading.Volatile.Write(ref rocolaOsInfNoSonoMs, Math.Max(1, Environment.TickCount64 - RocolaOsInfSinSpotifyMs - 1000)); bool a5 = Environment.TickCount64 > RocolaOsInfSinSpotifyMs + 1000 && RocolaOsInfSinSpotify();
                RocolaOsInfSpotifyBien(); rocolaOsInfSuyaUri = null;
                InfSi("sin red: el infinito no usa Spotify (" + a1 + "); una suya que no sono: tu musica (" + a3 + ") hasta que Spotify suene (" + !a4 + ") o pasen 10 min (" + !a5 + "); una ajena no (" + !a2 + ")", !a0 && a1 && !a2 && a3 && !a4 && !a5);
                InfSi("con Spotify: del artista parecido, sus conocidas de la tabla por buscar (" + porBuscar + ") y las de su «lo mejor» (" + spot + "); nunca de mas de 8 min (" + largas + ")", porBuscar > 0 && spot > 0 && largas == 0);
                // (bug infinito-3) SIN PODER PREGUNTAR A SPOTIFY (las 30 de la hora gastadas, el freno del 429, sin red): las «por buscar» no entran y gana lo
                // demas; con lo ya buscado (rocola_infinito_uris.txt) si; y lo que no se pudo preguntar no se tacha para la noche, solo lo que Spotify dijo que no tiene
                Func<InfPedido> pedSp = delegate
                {
                    InfPedido p = new InfPedido { SpotifyOk = true, Firma = "s" };
                    p.Semillas.Add(InfSem(sx, "Depeche Mode", "Enjoy the Silence", 2, true)); p.Semillas[0].P.Genero = "Electronica";
                    p.UltimosArtistas.Add(RocolaOsInfArtKey("Depeche Mode"));
                    return p;
                };
                int sinCupoBuscar = 0, sinCupoNada = 0, sabidaSi = 0;
                string claveSin = pet.Key + "\n" + RocolaOsInfTitKey("It's a Sin");
                for (int i = 0; i < 200; i++)
                {
                    InfPedido p = pedSp(); p.BuscarOk = false;
                    InfEleccion e = RocolaOsInfElige(sx, p, rnd, null);
                    if (e.Pieza == null) sinCupoNada++; else if (e.Pieza.PorResolver) sinCupoBuscar++;
                    InfPedido q = pedSp(); q.BuscarOk = false; q.Sabidas = new Dictionary<string, string[]>(StringComparer.Ordinal) { { claveSin, new string[8] } };
                    InfEleccion e2 = RocolaOsInfElige(sx, q, rnd, null);
                    if (e2.Pieza != null && e2.Pieza.Clave == claveSin) sabidaSi++;
                }
                InfSi("sin poder preguntar a Spotify: ninguna «por buscar» (" + sinCupoBuscar + ") y siempre hay que poner (" + sinCupoNada + " sin nada); la ya buscada si entra (" + sabidaSi + ")", sinCupoBuscar == 0 && sinCupoNada == 0 && sabidaSi > 0);
                HashSet<string> noEst = new HashSet<string>(StringComparer.Ordinal);
                int otraGana = 0, sinNada = 0;
                for (int i = 0; i < 50; i++)
                {   // (como el hilo del cerebro: hasta 5 intentos; la busqueda de cada «por buscar» elegida contesta «no se pudo preguntar»)
                    InfPedido p = pedSp(); InfEleccion e = null;
                    for (int intento = 0; intento < 5; intento++) { e = RocolaOsInfElige(sx, p, rnd, noEst); if (e.Pieza == null || !e.Pieza.PorResolver) break; if (RocolaOsInfTrasBuscar(e.Pieza, -1, noEst, p)) break; e = null; }
                    if (e != null && e.Pieza != null && !e.Pieza.PorResolver) otraGana++; else sinNada++;
                }
                InfPieza noLaTiene = new InfPieza { ArtKey = pet.Key, TitKey = RocolaOsInfTitKey("Domino Dancing") };
                bool tachada = !RocolaOsInfTrasBuscar(noLaTiene, 0, noEst, pedSp()) && noEst.Contains(noLaTiene.Clave);
                InfSi("una busqueda que no se pudo hacer no tacha la cancion para la noche (" + (noEst.Count - (tachada ? 1 : 0)) + " tachadas) y en ese pedido gana otra (" + otraGana + " de 50, " + sinNada + " sin nada); la que Spotify dijo que no tiene, si (" + tachada + ")",
                    noEst.Count == 1 && tachada && otraGana == 50);
            }

            // ---------- (infinito-b1) TU MUSICA SIN GENERO (como en el bar): vale lo que XP ya sabe (disco, artista, nombre de la carpeta)
            {
                InfIndice bx = new InfIndice();
                bx.GenDisco = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "/m/Grupo Uno", "Regional" } };
                bx.GenArtista = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "Grupo Dos", "Regional" } };
                List<SearchItem> items = new List<SearchItem>();
                Dictionary<string, int> va = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                string[][] bib = { new[] { "Grupo Uno", "/m/Grupo Uno" }, new[] { "Grupo Dos", "/m/Grupo Dos" }, new[] { "Los Tres", "/m/Banda/Los Tres" },
                    new[] { "Cumbieros", "/m/Cumbias/Cumbieros" }, new[] { "Roqueros", "/m/Rock/Roqueros" }, new[] { "Modernos", "/m/Rock/Modernos" }, new[] { "Alternos", "/m/Rock/Alternos" },
                    new[] { "Sin Nada", "/m/Sin Nada" } };
                foreach (string[] q in bib)
                {
                    Album d = new Album { Name = "Disco de Oro", Artist = q[0], Folder = q[1] };
                    for (int i = 1; i <= 4; i++) d.Tracks.Add(new Track { Path = q[1] + "/" + i + ".mp3", Artist = q[0], Title = "Tema " + i + " de " + q[0], Album = d.Name, Genre = "" });
                    items.Add(new SearchItem { Kind = 0, Display = q[0], Albums = new List<Album> { d } });
                    va[q[0]] = 50;
                }
                RocolaOsInfPonDiscos(bx, items, va); RocolaOsInfCierraIndice(bx, new List<InfGusto>());
                Func<string, string> gen = delegate (string n) { InfArtista a = bx.Artistas[RocolaOsInfArtKey(n)]; RocolaOsInfArmaLocales(bx, a); return (a.Locales[0].Genero ?? "-") + "/" + RocolaOsInfEsRegional(a.Locales[0], a); };
                InfSi("sin genero en el archivo: disco «Regional» (" + gen("Grupo Uno") + "), artista (" + gen("Grupo Dos") + "), carpeta «Banda» (" + gen("Los Tres") + ") son regional; «Cumbias» (" + gen("Cumbieros") + ") y «Rock» (" + gen("Roqueros") + ") no; «Disco de Oro» no es musica disco",
                    gen("Grupo Uno") == "Regional/True" && gen("Grupo Dos") == "Regional/True" && gen("Los Tres") == "Regional/True" && gen("Cumbieros") == "Tropical/False" && gen("Roqueros") == "Rock/False" && gen("Sin Nada") == "-/False");
                int malas = 0, sinNada = 0;
                for (int i = 0; i < 200; i++)
                {
                    InfEleccion e = RocolaOsInfElige(bx, new InfPedido { Firma = "b" }, rnd, null);
                    if (e.Pieza == null) { sinNada++; continue; }
                    if (e.Pieza.Artista == "Grupo Uno" || e.Pieza.Artista == "Grupo Dos" || e.Pieza.Artista == "Los Tres" || e.Pieza.Artista == "Sin Nada") malas++;
                }
                InfSi("sin semilla, con banda entre lo mas pedido y sin genero en los archivos: no sale ni lo de genero desconocido (" + malas + " de 200, " + sinNada + " sin nada)", malas == 0 && sinNada == 0);
            }

            // ---------- (infinito-1, b4) TODA LA NOCHE CUENTA LO PUESTO A MANO: 8 a mano y 60 del infinito; las 8 siguen en la semilla y mandan
            {
                List<InfVisto> v = new List<InfVisto>(); long ms = 5000000000L;
                for (int i = 0; i < 70; i++)
                {
                    InfVisto x = RocolaOsInfVistoDe("T" + i, "A" + i, "/m/" + i + ".mp3", ""); x.Ms = ms + i * 225000L; x.Manual = i < 10; x.DeInf = !x.Manual;
                    RocolaOsInfRecuerda(v, x);
                }
                InfPedido p = new InfPedido(); RocolaOsInfHistoria(p, v, ms + 69 * 225000L);
                double man = 0, inf = 0; int nm = 0, ni = 0; foreach (InfSemilla s in p.Semillas) if (s.Manual) { man += s.Peso; nm++; } else { inf += s.Peso; ni++; }
                InfSi("la semilla guarda lo puesto a mano de la noche (" + nm + " a mano, " + ni + " suyas; pesos " + D2(man) + " contra " + D2(inf) + ")", nm == 8 && ni == 7 && man > 3 * inf);
                InfPedido q = new InfPedido(); RocolaOsInfHistoria(q, v, ms + 17L * 3600000);
                InfSi("pasadas 12 h ya no cuenta", q.Semillas.Count == 0 && q.Recientes.Count == 0);
            }

            // ---------- (24-12-2026) CON POCA MUSICA la que sigue nunca es una de las ya pensadas (salia dos veces en «lo que sigue» y «quitar» quitaba la otra)
            {
                Random az = new Random(5); InfIndice qx = new InfIndice(); string[] suyas = { "Uno", "Dos", "Tres", "Cuatro" };
                foreach (string ar in suyas) InfLocal(qx, ar, "Rock", 1990, "MX", "A de " + ar, "B de " + ar);
                RocolaOsInfCierraIndice(qx, new List<InfGusto>());
                int repe = 0, hubo = 0, demas = 0; long ms = 9000000000L;
                for (int i = 0; i < 200; i++)
                {
                    int van = 3 + i % 4;   // (de 3 a 6 pensadas mas la que suena, de 8 canciones)
                    List<string> todas = new List<string>(); foreach (string ar in suyas) { todas.Add("A de " + ar + "|" + ar); todas.Add("B de " + ar + "|" + ar); }
                    List<InfVisto> v = new List<InfVisto>(); HashSet<string> pensadas = new HashSet<string>();
                    for (int k = 0; k <= van; k++)
                    {
                        int c = az.Next(todas.Count); string[] t = todas[c].Split('|'); todas.RemoveAt(c);
                        InfVisto x = RocolaOsInfVistoDe(t[0], t[1], "/m/" + t[1] + "/" + t[0] + ".mp3", ""); x.Ms = ms; x.Manual = k == 0; x.DeInf = k > 0; x.Pensada = k > 0; v.Add(x);
                        if (k > 0) pensadas.Add(x.Clave);
                    }
                    InfPedido p = new InfPedido(); RocolaOsInfHistoria(p, v, ms); p.Extra = true;
                    InfEleccion e = RocolaOsInfElige(qx, p, az, null);
                    if (e.Pieza == null) continue;
                    hubo++; if (pensadas.Contains(e.Pieza.Clave)) repe++;
                    for (int k = 0; k < 8 - van - 1; k++) { InfVisto x = RocolaOsInfVistoDe(todas[k].Split('|')[0], todas[k].Split('|')[1], "", ""); x.Ms = ms; x.DeInf = x.Pensada = true; v.Add(x); }
                    p = new InfPedido(); RocolaOsInfHistoria(p, v, ms); p.Extra = true; e = RocolaOsInfElige(qx, p, az, null);
                    if (e.Pieza != null && e.Pieza.Clave != v[0].Clave) demas++;
                }
                InfSi("con poca musica no se piensa otra vez una que ya espera (" + repe + " de " + hubo + "), y con todas esperando no hay otra (" + demas + ")", hubo == 200 && repe == 0 && demas == 0);
            }

            // ---------- (infinito-2) 200 SEGUIDAS SIN REPETIR con bastante musica, y con 40 nunca callada
            {
                Func<int, int, Random, int[]> corre = delegate (int artistas, int canciones, Random az)
                {
                    InfIndice nx = new InfIndice();
                    for (int k = 0; k < artistas; k++)
                    {
                        string[] t = new string[8]; for (int i = 0; i < 8; i++) t[i] = "Cancion " + i + " de N" + k;
                        InfLocal(nx, "N" + k, "Rock", 1990 + k % 5, "MX", t);
                    }
                    RocolaOsInfCierraIndice(nx, new List<InfGusto>());
                    List<InfVisto> v = new List<InfVisto>(); long ms = 7000000000L;
                    InfVisto p0 = RocolaOsInfVistoDe("Cancion 0 de N0", "N0", "/m/N0/Cancion 0 de N0.mp3", "Rock"); p0.Ms = ms; p0.Manual = true; RocolaOsInfRecuerda(v, p0);
                    HashSet<string> ya = new HashSet<string> { p0.Clave };
                    Dictionary<string, int> porArt = new Dictionary<string, int>();
                    int rep = 0, nada = 0, max = 0;
                    for (int i = 0; i < canciones; i++)
                    {
                        ms += 200000;
                        InfPedido p = new InfPedido(); RocolaOsInfHistoria(p, v, ms);
                        InfEleccion e = RocolaOsInfElige(nx, p, az, null);
                        if (e.Pieza == null) { nada++; continue; }
                        if (!ya.Add(e.Pieza.Clave)) rep++;
                        int n; porArt.TryGetValue(e.Pieza.ArtKey, out n); porArt[e.Pieza.ArtKey] = n + 1; max = Math.Max(max, n + 1);
                        InfVisto x = RocolaOsInfVistoDe(e.Pieza.Titulo, e.Pieza.Artista, e.Pieza.Ruta, "Rock"); x.Ms = ms; x.DeInf = true; RocolaOsInfRecuerda(v, x);
                    }
                    return new[] { rep, nada, max };
                };
                // (con su azar aparte y 6 noches distintas: antes salia del azar comun y el numero cambiaba con cada comprobacion que se agregaba arriba)
                int[] grande = new int[3], chica = corre(5, 200, new Random(1)); string maximos = "";
                for (int q = 1; q <= 6; q++) { int[] g = corre(50, 200, new Random(q)); grande[0] += g[0]; grande[1] += g[1]; grande[2] = Math.Max(grande[2], g[2]); maximos += " " + g[2]; }
                InfSi("con 400 canciones, 200 seguidas sin repetir (" + grande[0] + ") y ningun artista mas de 7 veces (en 6 noches:" + maximos + "; parejo serian 4)", grande[0] == 0 && grande[1] == 0 && grande[2] <= 7);
                InfSi("con 40 canciones repite pero nunca se calla (" + chica[0] + " repetidas, " + chica[1] + " sin nada)", chica[1] == 0 && chica[0] > 0);
            }

            // ---------- (infinito-b5) UNA DE 40 s Y UNA DE 60 MIN de tu musica no entran (la duracion la da el medidor)
            {
                InfIndice dx = new InfIndice();
                InfArtista a = InfLocal(dx, "Cumbieros", "Cumbia", 2000, "MX", "Corta", "Popurri", "Normal", "Otra normal");
                foreach (Album al in a.Discos) foreach (Track t in al.Tracks)
                    lock (rocolaOsInfSonidos) rocolaOsInfSonidos[t.Path] = new RocolaOsInfSonido { Intensidad = 0.6f, Segundos = t.Title == "Corta" ? 40 : t.Title == "Popurri" ? 3600 : 200, Vale = true };
                RocolaOsInfCierraIndice(dx, new List<InfGusto>());
                int malas = 0, buenas = 0;
                for (int i = 0; i < 100; i++)
                {
                    InfPedido p = new InfPedido { Firma = "d" };
                    p.Semillas.Add(InfSem(dx, "Cumbieros", "Normal", 2, true));
                    InfEleccion e = RocolaOsInfElige(dx, p, rnd, null);
                    if (e.Pieza == null) continue;
                    if (e.Pieza.Titulo == "Corta" || e.Pieza.Titulo == "Popurri") malas++; else buenas++;
                }
                InfSi("de tu musica, ni la de 40 s ni la de 60 min (" + malas + " de " + (malas + buenas) + ")", malas == 0 && buenas > 0);
            }

            // ---------- (infinito-b6) DE UNA CANCION CON VARIAS VERSIONES, LA DE ESTUDIO, en cualquier orden de los discos
            {
                Func<bool, string> elegida = delegate (bool alReves)
                {
                    InfIndice vx = new InfIndice();
                    InfArtista a = InfLocal(vx, "Varias", "Pop", 2000, "MX", "Otra");
                    a.Discos.Clear();
                    string[][] discos = { new[] { "Karaoke", "Querida (Karaoke)" }, new[] { "En Vivo", "Querida (En Vivo)" }, new[] { "Disco normal", "Querida" }, new[] { "Pistas", "Solo pista (Instrumental)" } };
                    if (alReves) Array.Reverse(discos);
                    foreach (string[] q in discos)
                    {
                        Album d = new Album { Name = q[0], Artist = "Varias", Folder = "/m/Varias/" + q[0] };
                        d.Tracks.Add(new Track { Path = d.Folder + "/1.mp3", Artist = "Varias", Title = q[1], Album = d.Name, Genre = "Pop" });
                        a.Discos.Add(d);
                    }
                    RocolaOsInfArmaLocales(vx, a);
                    return a.Locales.Count + ":" + a.Locales[0].Titulo + ":" + a.Locales[0].Hit;
                };
                InfSi("varias versiones: la de estudio en cualquier orden y la solo instrumental no (" + elegida(false) + " / " + elegida(true) + ")", elegida(false) == "1:Querida:True" && elegida(true) == "1:Querida:True");
            }

            // ---------- (infinito-b7) LO QUE CONTESTA SPOTIFY: el titulo exacto primero, en los dos ordenes, y lo que ya sono no
            {
                InfPieza amor = new InfPieza { Titulo = "Amor", ArtKey = RocolaOsInfArtKey("Mocedades"), TitKey = RocolaOsInfTitKey("Amor") };
                Func<string, string, RocolaOsSpotifyCatalogoCancion> c = (uri, tit) => new RocolaOsSpotifyCatalogoCancion { Uri = "spotify:track:" + uri.PadLeft(22, 'a'), Titulo = tit, Artista = "Mocedades", DuracionMs = 200000 };
                RocolaOsSpotifyCatalogoCancion hombre = c("1", "Amor de Hombre"), vivo = c("2", "Amor (En Vivo)"), buena = c("3", "Amor");
                InfArtista a = new InfArtista { Conocidas = new List<InfPieza> { new InfPieza { TitKey = RocolaOsInfTitKey("Amor de Hombre") } } };
                bool ya;
                InfPedido p = new InfPedido();
                Func<RocolaOsSpotifyCatalogoCancion, string> t = x => x != null ? x.Titulo : "nada";
                RocolaOsSpotifyCatalogoCancion r1 = RocolaOsInfEscoge(amor, new[] { hombre, vivo, buena }, a, p, out ya), r2 = RocolaOsInfEscoge(amor, new[] { buena, vivo, hombre }, a, p, out ya),
                    r3 = RocolaOsInfEscoge(amor, new[] { hombre }, a, p, out ya), r4 = RocolaOsInfEscoge(amor, new[] { hombre, vivo }, a, p, out ya);
                p.Recientes.Add(buena.Uri);
                RocolaOsSpotifyCatalogoCancion r5 = RocolaOsInfEscoge(amor, new[] { buena }, a, p, out ya);
                InfSi("Spotify: la exacta sin marcas en los dos ordenes (" + t(r1) + " / " + t(r2) + "), «Amor de Hombre» no es «Amor» (" + t(r3) + "), la de en vivo si no hay otra (" + t(r4) + ") y la que ya sono no (" + t(r5) + ", " + ya + ")",
                    r1 == buena && r2 == buena && r3 == null && r4 == vivo && r5 == null && ya);
            }

            // ---------- (infinito-b3) NAVIDENAS SIN LA PALABRA
            {
                Func<string, bool> nav = t => RocolaOsInfEsNavidena(new InfPieza { Titulo = t });
                InfSi("navidenas sin la palabra (Let It Snow!, Silent Night, The First Noël, Santa Baby, El Niño del Tambor) si; «Snow (Hey Oh)», «La Santa», «Oh Santana» y la de Three Dog Night no",
                    nav("Let It Snow! Let It Snow!") && nav("Silent Night") && nav("The First Noël") && nav("Santa Baby") && nav("El Niño del Tambor")
                    && !nav("Snow (Hey Oh)") && !nav("La Santa") && !nav("Oh Santana") && !RocolaOsInfEsNavidena(new InfPieza { Titulo = "Joy to the World", ArtKey = RocolaOsInfArtKey("Three Dog Night") }));
            }

            // ---------- (infinito-8) LOS RECOPILATORIOS: cada cancion, de su artista
            {
                InfIndice rx = new InfIndice();
                InfArtista alpha = new InfArtista { Nombre = "Alphaville", Key = RocolaOsInfArtKey("Alphaville"), Genero = "Pop", Fama = 100000, Conocidas = new List<InfPieza>(), Parecidos = new List<KeyValuePair<string, float>>() };
                InfArtista uno = new InfArtista { Nombre = "Solo Recopila", Key = RocolaOsInfArtKey("Solo Recopila"), Genero = "Pop", Fama = 100000 };
                InfArtista dos = new InfArtista { Nombre = "Otro Recopila", Key = RocolaOsInfArtKey("Otro Recopila"), Genero = "Pop", Fama = 100000 };
                rx.Artistas[alpha.Key] = alpha; rx.Artistas[uno.Key] = uno; rx.Artistas[dos.Key] = dos;
                Album al = new Album { Name = "Exitos de los 80", Artist = "Varios", Folder = "/m/Varios - Exitos de los 80" };
                foreach (string q in new[] { "Alphaville|Forever Young", "Solo Recopila|Una", "Otro Recopila|Dos", "Nadie Conocido|Tres" })
                {
                    string[] c = q.Split('|');
                    al.Tracks.Add(new Track { Path = al.Folder + "/" + c[1] + ".mp3", Artist = c[0], Title = c[1], Album = al.Name, Genre = "" });
                }
                RocolaOsInfPonDiscos(rx, new List<SearchItem> { new SearchItem { Kind = 0, Display = "Varios", Albums = new List<Album> { al } } }, null);
                RocolaOsInfCierraIndice(rx, new List<InfGusto>());
                RocolaOsInfArmaLocales(rx, alpha); InfArtista varios = rx.Artistas[RocolaOsInfArtKey("Varios")]; RocolaOsInfArmaLocales(rx, varios);
                InfSi("recopilatorio: «Forever Young» es de Alphaville, «Nadie Conocido» sigue en «Varios» (" + varios.Locales.Count + "), y los dos sin tabla se parecen un poco (" + (uno.Parecidos != null ? uno.Parecidos.Count : 0) + "; Alphaville, con tabla, no: " + alpha.Parecidos.Count + ")",
                    alpha.Locales.Count == 1 && alpha.Locales[0].ArtKey == alpha.Key && varios.Locales.Count == 1 && uno.Parecidos != null && uno.Parecidos.Count == 2 && alpha.Parecidos.Count == 0 && rx.ConMusica.Contains(alpha));
            }

            // (la 65) «Nunca este artista» de una de «Varios»: fuera lo suyo de cualquier recopilatorio, no todos los recopilatorios
            {
                Func<string, string, InfPieza> v = (t, a) => new InfPieza { Titulo = t, Artista = a, ArtKey = RocolaOsInfArtKey("Varios"), TitKey = RocolaOsInfTitKey(t), Ruta = "/m/" + t + ".mp3" };
                string c1 = RocolaOsInfCanta(v("Oye Como Va", "Santana")), c2 = RocolaOsInfCanta(v("Otra", "Varios")), c3 = RocolaOsInfCanta(new InfPieza { Artista = "Santana", ArtKey = RocolaOsInfArtKey("Santana") });
                InfSi("«Nunca este artista» de un recopilatorio: la canta «" + c1 + "»; sin saberlo, «" + c2 + "»; una de su disco, su clave de siempre (" + (c3 == null) + ")", c1 == RocolaOsInfArtKey("Santana") && c2 == RocolaOsInfArtKey("Varios") && c3 == null);
            }

            // ---------- LA FILA
            // (bug infinito-2) «NO REPETIR LA ULTIMA» con lo del infinito esperando en la fila: cuenta la pagada que suena (o la pagada de la fila)
            {
                PlayItem x = new PlayItem { Song = new Track { Path = "/m/x.mp3", Title = "X" } }, m = new PlayItem { Song = new Track { Path = "/m/m.mp3", Title = "M" } };
                PlayItem y = new PlayItem { Song = new Track { Path = "/m/y.mp3", Title = "Y" } }, y2 = new PlayItem { Song = new Track { Path = "/m/y2.mp3", Title = "Y2" } };
                rocolaOsInfMarcas.AddOrUpdate(y, new InfPieza()); rocolaOsInfMarcas.AddOrUpdate(y2, new InfPieza());
                PlayItem u1 = RocolaOsCasaUltimaDe(y, new List<PlayItem> { y }, x);        // suena X pagada; el infinito ya puso Y
                PlayItem u2 = RocolaOsCasaUltimaDe(y, new List<PlayItem> { m, y }, x);     // (un momento: M pagada y despues Y)
                PlayItem u3 = RocolaOsCasaUltimaDe(y2, new List<PlayItem>(), y2);          // suena una del infinito y la fila vacia: no cuenta (la 59)
                PlayItem u4 = RocolaOsCasaUltimaDe(y, new List<PlayItem> { y }, y2);       // suena una del infinito y espera otra suya
                PlayItem u5 = RocolaOsCasaUltimaDe(m, new List<PlayItem> { m }, x);        // sin el infinito, como siempre
                InfSi("no repetir la ultima: con lo del infinito esperando en la fila cuenta la pagada que suena (" + (u1 != null ? u1.Song.Title : "nada") + ") o la pagada de la fila ("
                    + (u2 != null ? u2.Song.Title : "nada") + "); lo del infinito no cuenta (" + (u3 == null && u4 == null) + ")", ReferenceEquals(u1, x) && ReferenceEquals(u2, m) && u3 == null && u4 == null && ReferenceEquals(u5, m));
            }
            // (fiesta-9) la del infinito que suena va al estado vivo como «I»: sin credito al volver; la que espera y la de Spotify no
            if (RocolaOs.Activo)
            {
                Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
                Action<string, object> pon = (n, v) => typeof(Form1).GetField(n, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(f, v);
                pon("queue", new List<PlayItem>()); pon("stateRestored", true);
                Func<string, PlayItem> inf = ruta => { PlayItem p = new PlayItem { Song = new Track { Path = ruta, Title = "I", Artist = "Del infinito" } }; rocolaOsInfMarcas.AddOrUpdate(p, new InfPieza()); return p; };
                PlayItem suena = inf("/m/i.mp3"), espera = inf("/m/e.mp3"), sp = inf("spotify:track:aaaaaaaaaaaaaaaaaaaaa9");
                pon("nowPlaying", suena);
                bool g1 = f.RocolaOsCasaSeGuarda(suena), g2 = f.RocolaOsCasaSeGuarda(espera);
                pon("nowPlaying", sp);
                bool g3 = f.RocolaOsCasaSeGuarda(sp);
                pon("nowPlaying", suena); pon("stateRestored", false); pon("estadoAntes", new[] { "ROCOLA-ESTADO v1", "cola=S|/m/x.mp3" }); pon("estadoAntesTs", DateTime.Now);
                bool g4 = f.RocolaOsCasaSeGuarda(suena);
                InfSi("fiesta-9: se guarda la del infinito que suena (" + g1 + "); no la que espera (" + g2 + "), ni una de Spotify (" + g3 + "), ni con lo de antes sin restaurar (" + g4 + ")", g1 && !g2 && !g3 && !g4);
                InfSi("fiesta-9: va como «I» y si ya no esta al volver no da credito", RocolaOsTfTipo(suena) == 'I' && !RocolaOsTfDaCredito('I') && RocolaOsTfDaCredito('S'));
                bool onA = RocolaOs.AjusteSiNo(RocolaOsInfClaveOn), f12A = RocolaOs.AjusteSiNo(RocolaOsTelefonoPedir.Clave);
                RocolaOs.PonAjuste(RocolaOsTelefonoPedir.Clave, "1"); RocolaOs.PonAjuste(RocolaOsInfClaveOn, "1");
                PlayItem vuelve = new PlayItem { Song = new Track { Path = "/m/i.mp3", Title = "I", Artist = "Del infinito" } };
                PlayItem r1 = f.RocolaOsTfRestaura(vuelve, 'I');
                bool marcada = RocolaOsInfEs(vuelve) && f.RocolaOsTfNoDevuelve(vuelve) && RocolaOsTfTipo(vuelve) == 'I';
                RocolaOs.PonAjuste(RocolaOsInfClaveOn, "0");
                PlayItem r2 = f.RocolaOsTfRestaura(new PlayItem { Song = new Track { Path = "/m/i.mp3" } }, 'I');
                InfSi("fiesta-9: con el ∞ encendido vuelve marcada como suya y sin devolver (" + (r1 != null && marcada) + "); apagado, no sigue (" + (r2 == null) + ")", ReferenceEquals(r1, vuelve) && marcada && r2 == null);
                RocolaOs.PonAjuste(RocolaOsTelefonoPedir.Clave, f12A ? "1" : "0"); RocolaOs.PonAjuste(RocolaOsInfClaveOn, onA ? "1" : "0");
            }

            // (fiesta-12) con la rocola callada se escoge sin medir; en el pedido siguiente (ya con musica) se mide como siempre
            if (RocolaOs.Activo)
            {
                Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
                List<InfPieza> l = new List<InfPieza> { new InfPieza { Ruta = "/no/existe/fiesta12.mp3" } };
                Func<bool> mirada = delegate { lock (rocolaOsInfSonidos) return rocolaOsInfSonidos.ContainsKey(l[0].Ruta); };
                f.RocolaOsInfMideDelPedido(new InfPedido { Callada = true }, null, l, 4, 4000); bool callada = mirada();
                f.RocolaOsInfMideDelPedido(new InfPedido(), null, l, 4, 4000); bool sonando = mirada();
                lock (rocolaOsInfSonidos) rocolaOsInfSonidos.Remove(l[0].Ruta);
                InfSi("fiesta-12: callada no mide ninguna (" + !callada + "); con musica, como siempre (" + sonando + ")", !callada && sonando);
            }

            // (bug infinito-6) una del infinito que acabo antes de tiempo sin que el dueno la saltara no es un «no me gusta» (su artista no se saca 2 h)
            {
                PlayItem a = new PlayItem { Song = new Track { Path = "/m/a.mp3", Title = "A" } }, sp = new PlayItem { Song = new Track { Path = "spotify:track:aaaaaaaaaaaaaaaaaaaaa9", Title = "S" } };
                string r1 = RocolaOsInfNoFueSalto(a, 20, false, new List<PlayItem>());       // la salto a los 20 s: si cuenta
                RocolaOsInfFalloSpotify(sp.Song.Path);
                string r2 = RocolaOsInfNoFueSalto(sp, 15, false, new List<PlayItem>());      // la de Spotify que no empezo en 15 s (o que Soloist rechazo)
                string r3 = RocolaOsInfNoFueSalto(a, 1, false, new List<PlayItem>());        // menos de 2 s
                string r4 = RocolaOsInfNoFueSalto(a, 10, true, new List<PlayItem>());        // el archivo danado
                string r5 = RocolaOsInfNoFueSalto(a, 10, false, new List<PlayItem> { a });   // volvio a la fila (REGRESAR del telefono)
                RocolaOsInfFalloSpotify("spotify:track:bbbbbbbbbbbbbbbbbbbbb9");
                string r6 = RocolaOsInfNoFueSalto(sp, 15, false, new List<PlayItem>());      // la misma de Spotify sono y la saltaron (el fallo fue de otra)
                RocolaOsInfFalloSpotify(null);
                InfSi("lo que no es un salto del dueno no saca al artista: Spotify no la toco (" + (r2 != null) + "), menos de 2 s (" + (r3 != null) + "), danada (" + (r4 != null) + "), volvio a la fila (" + (r5 != null)
                    + "); saltada de verdad si (" + (r1 == null && r6 == null) + ")", r1 == null && r2 != null && r3 != null && r4 != null && r5 != null && r6 == null);
            }

            // ---------- LA INTENSIDAD
            {
                // el medidor, con senales hechas: un colchon suave y grave (tranquila), ruido lleno y apretado con bombo (movida) y silencio (no vale)
                int tasa = 44100, nm = tasa * 12; float[] b = new float[nm * 2];
                RocolaOsInfMedidor med = new RocolaOsInfMedidor();
                Random rr = new Random(7);
                for (int i = 0; i < nm; i++) { double t = i / (double)tasa; double env = 0.25 + 0.2 * Math.Sin(2 * Math.PI * 0.2 * t); float v = (float)(env * (Math.Sin(2 * Math.PI * 220 * t) + 0.5 * Math.Sin(2 * Math.PI * 330 * t)) * 0.5); if (i % 22050 == 0) v += 0.6f; b[2 * i] = b[2 * i + 1] = v; }
                med.Empieza(tasa); med.NuevoTrozo(); med.Alimenta(b, b.Length); RocolaOsInfSonido calma = med.Termina();
                for (int i = 0; i < nm; i++) { double t = i / (double)tasa; double bombo = Math.Sin(2 * Math.PI * 60 * t) * Math.Exp(-((t * 2.2) % 1.0) * 6); float v = (float)Math.Max(-0.9, Math.Min(0.9, 0.5 * (rr.NextDouble() * 2 - 1) + 0.6 * bombo)); b[2 * i] = b[2 * i + 1] = v; }
                med.Empieza(tasa); med.NuevoTrozo(); med.Alimenta(b, b.Length); RocolaOsInfSonido movida = med.Termina();
                Array.Clear(b, 0, b.Length);
                med.Empieza(tasa); med.NuevoTrozo(); med.Alimenta(b, b.Length); RocolaOsInfSonido nada = med.Termina();
                InfSi("el medidor: un colchon suave sale tranquilo (" + D2(calma.Intensidad) + ") y ruido lleno y apretado con bombo, movido (" + D2(movida.Intensidad) + ")", calma.Vale && movida.Vale && calma.Intensidad < 0.35 && movida.Intensidad > 0.7);
                InfSi("el medidor: el silencio no vale", !nada.Vale);
                InfSi("el genero cuando no hay nada medido: Metal movido, Bolero tranquilo, «(Acoustic)» baja", RocolaOsInfIntensidadDeGenero("Metal", "X") > 0.8 && RocolaOsInfIntensidadDeGenero("Bolero", "X") < 0.3 && RocolaOsInfIntensidadDeGenero("Rock", "Song (Acoustic)") < RocolaOsInfIntensidadDeGenero("Rock", "Song"));
                // el cerebro: tres artistas del mismo genero, ano y pais; solo cambia la intensidad (medida) de sus canciones
                InfIndice ii = new InfIndice();
                Action<string, double> arma = delegate (string nombre, double inten)
                {
                    InfArtista a = InfLocal(ii, nombre, "Rock", 1990, "ES", "Uno de " + nombre, "Dos de " + nombre, "Tres de " + nombre, "Cuatro de " + nombre);
                    foreach (Album d in a.Discos) foreach (Track t in d.Tracks) lock (rocolaOsInfSonidos) rocolaOsInfSonidos[t.Path] = new RocolaOsInfSonido { Intensidad = (float)inten, Vale = true };
                };
                arma("Calmados", 0.18); arma("Medios", 0.5); arma("Movidos", 0.86); arma("Semilla Calma", 0.2); arma("Semilla Movida", 0.85);
                RocolaOsInfCierraIndice(ii, new List<InfGusto>());
                Func<string, int, HashSet<string>, int[]> corre = delegate (string semilla, int animo, HashSet<string> rech)
                {
                    int[] c = new int[3];
                    for (int i = 0; i < 300; i++)
                    {
                        InfPedido p = new InfPedido { Firma = "i", Animo = animo };
                        if (rech != null) foreach (string x in rech) p.Rechazados.Add(x);
                        InfSemilla s1 = InfSem(ii, semilla, "Uno de " + semilla, 2, true), s2 = InfSem(ii, semilla, "Dos de " + semilla, 1.5, true);
                        s1.P.Ruta = "/m/" + semilla + "/Uno de " + semilla + ".mp3"; s2.P.Ruta = "/m/" + semilla + "/Dos de " + semilla + ".mp3";
                        p.Semillas.Add(s1); p.Semillas.Add(s2);
                        p.UltimosArtistas.Add(RocolaOsInfArtKey(semilla));
                        InfEleccion e = RocolaOsInfElige(ii, p, rnd, null);
                        if (e.Pieza == null) continue;
                        if (e.Pieza.Artista == "Calmados") c[0]++; else if (e.Pieza.Artista == "Medios") c[1]++; else if (e.Pieza.Artista == "Movidos") c[2]++;
                    }
                    return c;
                };
                int[] deCalma = corre("Semilla Calma", 0, null), deMovida = corre("Semilla Movida", 0, null), calmaMovido = corre("Semilla Calma", 2, null), movidaTranquilo = corre("Semilla Movida", 1, null);
                Console.WriteLine("      (tranquilas, medias, movidas) con semilla tranquila: " + string.Join(", ", deCalma) + "; con semilla movida: " + string.Join(", ", deMovida) + "; tranquila + animo movido: " + string.Join(", ", calmaMovido) + "; movida + animo tranquilo: " + string.Join(", ", movidaTranquilo));
                InfSi("sigue la intensidad: con semilla tranquila, sobre todo tranquilas; con movida, movidas", deCalma[0] > deCalma[2] * 3 && deMovida[2] > deMovida[0] * 3);
                InfSi("el boton de animo: «Movido» con semilla tranquila sube la intensidad; «Tranquilo» con semilla movida la baja", calmaMovido[2] + calmaMovido[1] > deCalma[2] + deCalma[1] && movidaTranquilo[0] + movidaTranquilo[1] > deMovida[0] + deMovida[1]);
                HashSet<string> rz = new HashSet<string>(StringComparer.Ordinal); rz.Add(RocolaOsInfArtKey("Calmados"));
                int[] sinCalmados = corre("Semilla Calma", 0, rz);
                InfSi("lo que el dueno salto: ese artista no vuelve (" + sinCalmados[0] + ")", sinCalmados[0] == 0 && sinCalmados[1] + sinCalmados[2] > 0);
            }

            // ---------- (la 59, infinito-12) lo que aqui se pide junto
            {
                InfIndice tx = new InfIndice();
                foreach (string nom in new[] { "Uno", "Dos", "Tres" }) InfLocal(tx, nom, "Rock", 1990, "MX", "A de " + nom);
                Dictionary<string, string> ruta = new Dictionary<string, string>(StringComparer.Ordinal) { { "/m/1", RocolaOsInfArtKey("Uno") }, { "/m/2", RocolaOsInfArtKey("Dos") }, { "/m/3", RocolaOsInfArtKey("Tres") } };
                RocolaOsPedidas.Limpia();
                DateTime t0 = new DateTime(2026, 12, 1, 22, 0, 0);
                // Uno y Dos, en 2 noches; Uno y Tres, 2 tandas de la misma noche (la de las 2 de la manana es de la noche anterior)
                RocolaOsPedidas.Apunta("/m/1", t0, 0); RocolaOsPedidas.Apunta("/m/2", t0.AddMinutes(2), 0); RocolaOsPedidas.Apunta("/m/1", t0.AddMinutes(60), 0); RocolaOsPedidas.Apunta("/m/3", t0.AddMinutes(61), 0);
                RocolaOsPedidas.Apunta("/m/1", t0.AddHours(4), 0); RocolaOsPedidas.Apunta("/m/3", t0.AddHours(4).AddMinutes(2), 0);
                RocolaOsPedidas.Apunta("/m/1", t0.AddDays(2), 0); RocolaOsPedidas.Apunta("/m/2", t0.AddDays(2).AddMinutes(3), 0);
                int n2 = RocolaOsInfJuntaTandas(tx, ruta);
                RocolaOsPedidas.Limpia();
                double ud = RocolaOsInfRelacion(tx, RocolaOsInfArtKey("Uno"), RocolaOsInfArtKey("Dos")), du = RocolaOsInfRelacion(tx, RocolaOsInfArtKey("Dos"), RocolaOsInfArtKey("Uno")), ut = RocolaOsInfRelacion(tx, RocolaOsInfArtKey("Uno"), RocolaOsInfArtKey("Tres"));
                InfSi("lo pedido junto en 2 noches cuenta como parecido (" + D2(ud) + ", " + D2(du) + "); en una sola noche no (" + D2(ut) + ")", n2 == 2 && Math.Abs(ud - 0.3) < 0.001 && Math.Abs(du - 0.3) < 0.001 && ut == 0);
            }

            // ---------- (la 59, infinito-7) el ∞ solo vale con «Pedir musica desde el telefono» encendido (su boton solo esta ahi)
            if (RocolaOs.Activo)
            {
                bool onAntes = RocolaOs.AjusteSiNo(RocolaOsInfClaveOn), f12Antes = RocolaOs.AjusteSiNo(RocolaOsTelefonoPedir.Clave);
                RocolaOs.PonAjuste(RocolaOsInfClaveOn, "1"); RocolaOs.PonAjuste(RocolaOsTelefonoPedir.Clave, "1");
                bool conF12 = RocolaOsInfEncendido;
                RocolaOs.PonAjuste(RocolaOsTelefonoPedir.Clave, "0");
                bool sinF12 = RocolaOsInfEncendido, guardado = RocolaOs.AjusteSiNo(RocolaOsInfClaveOn);
                InfSi("infinito-7: con «Pedir musica desde el telefono» apagado el ∞ cuenta como apagado (antes seguia poniendo sin boton para apagarlo), y lo guardado no cambia", conF12 && !sinF12 && guardado);
                RocolaOs.PonAjuste(RocolaOsTelefonoPedir.Clave, f12Antes ? "1" : "0"); RocolaOs.PonAjuste(RocolaOsInfClaveOn, onAntes ? "1" : "0");
            }

            // ---------- EL BANCO con el catalogo de verdad
            string cat = Environment.GetEnvironmentVariable("ROCOLA_INF_CATALOGO");
            if (!string.IsNullOrEmpty(cat) && File.Exists(cat)) RocolaOsInfBanco(cat, gustos);
            else Console.WriteLine("      (sin ROCOLA_INF_CATALOGO: el banco con el catalogo de verdad no se corre)");

            Console.WriteLine(infBien + " bien, " + infMal + " mal");
            return infMal == 0 ? 0 : 1;
        }

        private static void RocolaOsInfBanco(string ruta, List<InfGusto> gustos)
        {
            byte[] datos;
            using (FileStream f = File.OpenRead(ruta)) using (GZipStream z = new GZipStream(f, CompressionMode.Decompress)) using (MemoryStream m = new MemoryStream()) { z.CopyTo(m); datos = m.ToArray(); }
            long t0 = Environment.TickCount64, mem0 = GC.GetTotalMemory(true);
            InfIndice ix = new InfIndice();
            HashSet<string> deGustos = new HashSet<string>(StringComparer.Ordinal); foreach (InfGusto g in gustos) deGustos.Add(g.ArtKey);
            RocolaOsInfLeeParecidos(ix);
            RocolaOsInfLeeCatalogo(datos, ix, deGustos);
            RocolaOsInfCierraIndice(ix, gustos);
            long ms = Environment.TickCount64 - t0;
            long mb = (GC.GetTotalMemory(true) - mem0) / 1048576;
            GC.KeepAlive(ix);
            Console.WriteLine("      el banco: " + ix.ArtistasCatalogo + " artistas del catalogo (fama " + RocolaOsInfFamaMinima + " o mas, o de los gustos), indice en " + ms + " ms, " + mb + " MB");
            InfSi("el indice con el catalogo de verdad y la tabla de parecidos, en menos de 3 s (" + ms + " ms) y menos de 14 MB (" + mb + ")", ms < 3000 && mb < 14);
            // como si Spotify contestara: cada artista con 3 canciones (las de sus gustos ya salen solas, por buscar)
            int k = 0;
            foreach (InfArtista a in ix.Artistas.Values)
            {
                List<RocolaOsSpotifyCatalogoCancion> top = new List<RocolaOsSpotifyCatalogoCancion>();
                for (int i = 1; i <= 3; i++) top.Add(new RocolaOsSpotifyCatalogoCancion { Uri = "spotify:track:banco" + (k++).ToString(CultureInfo.InvariantCulture), Titulo = "Exito " + i + " de " + a.Nombre, Artista = a.Nombre, DuracionMs = 230000 });
                a.DeSpotify = RocolaOsInfDeSpotify(a, top, ix);
            }
            // (infinito-b2) EL CATALOGO ENTERO: los que son banda o regional solo por su nombre (antes pasaban por otra cosa). Para revisarlos a ojo.
            {
                List<string> nuevos = new List<string>(), tabla = new List<string>();
                foreach (string l in Encoding.UTF8.GetString(datos).Split('\n'))
                {
                    if (l.Length < 3 || l[0] != 'A' || l[1] != '\t') continue;
                    string[] c = l.TrimEnd('\r').Substring(2).Split('\t');
                    if (!RocolaOsInfNombreDeBanda(c[0]) || (c.Length > 1 && (c[1] == "Regional" || Array.IndexOf(RocolaOsInfGenerosNoBanda, c[1]) >= 0))) continue;
                    InfArtista a; ix.Artistas.TryGetValue(RocolaOsInfArtKey(c[0]), out a);
                    if (a != null && a.Clase == 'R') continue;
                    ((a != null && (a.Clase == 'T' || a.Clase == 'N')) ? tabla : nuevos).Add(c[0] + " (" + (c.Length > 1 ? c[1] : "") + ")");
                }
                Console.WriteLine("      catalogo: " + nuevos.Count + " artistas que ahora son banda o regional por su nombre: " + string.Join("; ", nuevos));
                Console.WriteLine("      catalogo: " + tabla.Count + " con esas palabras que la tabla deja fuera: " + string.Join("; ", tabla));
            }
            Random rnd = new Random(2412);
            // LA TABLA DE PARECIDOS (va dentro del programa)
            {
                InfArtista dm, laa, tig; ix.Artistas.TryGetValue(RocolaOsInfArtKey("Depeche Mode"), out dm); ix.Artistas.TryGetValue(RocolaOsInfArtKey("Los Ángeles Azules"), out laa); ix.Artistas.TryGetValue(RocolaOsInfArtKey("Los Tigres del Norte"), out tig);
                int conInt = 0; bool enjoy = false;
                if (dm != null && dm.Conocidas != null) foreach (InfPieza c in dm.Conocidas) { if (c.Intens >= 0) conInt++; if (c.TitKey == RocolaOsInfTitKey("Enjoy the Silence")) enjoy = true; }
                int modernos = 0; foreach (InfArtista a in ix.Artistas.Values) if (a.Parecidos != null && RocolaOsInfEsModerno(new InfPieza { ArtKey = a.Key }, null) && a.Clase != 'R') modernos++;
                Console.WriteLine("      la tabla: " + ix.ArtistasTabla + " artistas; Depeche Mode: " + (dm != null && dm.Parecidos != null ? dm.Parecidos.Count : -1) + " parecidos y " + (dm != null && dm.Conocidas != null ? dm.Conocidas.Count : -1) + " conocidas (" + conInt + " con intensidad)");
                InfSi("la tabla: mil artistas o mas (" + ix.ArtistasTabla + ")", ix.ArtistasTabla >= 1000);
                InfSi("la tabla: Depeche Mode con 8 parecidos o mas y 5 conocidas o mas con su intensidad, entre ellas «Enjoy the Silence»", dm != null && dm.Parecidos != null && dm.Parecidos.Count >= 8 && conInt >= 5 && enjoy);
                InfSi("la tabla: Los Ángeles Azules es tropical (" + (laa != null ? laa.Clase.ToString() : "?") + ") y Los Tigres del Norte regional (" + (tig != null ? tig.Clase.ToString() : "?") + ")", laa != null && laa.Clase == 'T' && tig != null && tig.Clase == 'R');
                InfSi("la tabla: ningun artista de corridos o banda de ahora pasa por otra cosa (" + modernos + ")", modernos == 0);
                // (la 59, infinito-b3) ninguna navidena en la tabla: muchas no dicen «navidad» ni «christmas» y sonaban cualquier dia del ano
                string[] deNavidad = { "christmas", "navidad", "xmas", "villancico", "jingle bell", "santa claus", "rudolph", "nochebuena", "let it snow", "winter wonderland", "sleigh ride",
                    "silent night", "holy night", "first noel", "santa baby", "frosty the snowman", "mistletoe", "drummer boy", "carol of the bells", "deck the halls", "cold outside", "oh santa",
                    "nino del tambor", "tamborilero", "adeste fideles", "peces en el rio", "burrito sabanero", "holly jolly", "silver bells" };
                List<string> navTabla = new List<string>();
                foreach (InfArtista a in ix.Artistas.Values) if (a.Conocidas != null) foreach (InfPieza c in a.Conocidas) if (RocolaOsInfEsNavidena(c) || RocolaOsInfTiene(c.Titulo, deNavidad)) navTabla.Add(c.Titulo + " de " + a.Nombre);
                InfSi("la tabla: ninguna navidena (" + navTabla.Count + (navTabla.Count > 0 ? ": " + string.Join("; ", navTabla) : "") + ")", navTabla.Count == 0);
                // (bug infinito-1) las conocidas de la tabla con un invitado de la lista en el titulo («100 Años (Con Calibre 50)», las Bzrp de Peso Pluma y Natanael Cano) no salen
                List<string> conInvitado = new List<string>();
                foreach (InfArtista a in ix.Artistas.Values) if (a.Conocidas != null && a.Clase != 'R') foreach (InfPieza c in a.Conocidas) if (RocolaOsInfEsModerno(c, a)) conInvitado.Add(c.Titulo + " de " + a.Nombre);
                InfSi("la tabla: las conocidas con un invitado de la lista no salen (" + conInvitado.Count + ": " + string.Join("; ", conInvitado) + ")", conInvitado.Count >= 3);
            }
            // (la 59, infinito-9) la tabla limpia: nadie es «parecido» de todos, el idioma es el que canta y no el del pais, y las fichas malas corregidas
            Dictionary<string, int> repetido = new Dictionary<string, int>(StringComparer.Ordinal);
            {
                foreach (InfArtista a in ix.Artistas.Values) if (a.Parecidos != null && a.Conocidas != null) foreach (KeyValuePair<string, float> kv in a.Parecidos) { int c; repetido.TryGetValue(kv.Key, out c); repetido[kv.Key] = c + 1; }
                int mas = 0; string quien = ""; foreach (KeyValuePair<string, int> kv in repetido) if (kv.Value > mas) { mas = kv.Value; quien = kv.Key; }
                InfSi("la tabla: nadie es parecido de mas de 100 artistas (el que mas, «" + quien + "»: " + mas + ")", mas <= 100);
                Func<string, InfArtista> de_ = nombre => { InfArtista a; ix.Artistas.TryGetValue(RocolaOsInfArtKey(nombre), out a); return a; };
                List<string> malos = new List<string>();
                foreach (string nom in new[] { "Selena", "Los Tigres del Norte", "Marc Anthony", "Romeo Santos", "Shakira", "Celia Cruz", "Soda Stereo", "Los Ángeles Azules", "Mœnia", "Daddy Yankee" })
                { InfArtista a = de_(nom); if (a == null || a.Pais == null || !RocolaOsInfHispanos.Contains(a.Pais)) malos.Add(nom); }
                foreach (string nom in new[] { "Depeche Mode", "Queen", "Rammstein", "Michael Jackson", "Daft Punk", "a-ha", "Metallica", "Santana" })
                { InfArtista a = de_(nom); if (a == null || a.Pais == null || RocolaOsInfHispanos.Contains(a.Pais)) malos.Add(nom); }
                InfSi("la tabla: el idioma de 18 artistas de control (" + (malos.Count == 0 ? "todos bien" : "mal: " + string.Join(", ", malos)) + ")", malos.Count == 0);
                int deMas = 0; Dictionary<string, int> enDeMas = new Dictionary<string, int>(StringComparer.Ordinal);
                foreach (InfArtista a in ix.Artistas.Values) if (a.Parecidos != null && a.Conocidas == null) { deMas++; foreach (KeyValuePair<string, float> kv in a.Parecidos) { int c; enDeMas.TryGetValue(kv.Key, out c); enDeMas[kv.Key] = c + 1; } }
                int masDeMas = 0; foreach (int c in enDeMas.Values) masDeMas = Math.Max(masDeMas, c);
                InfSi("la tabla: " + ix.ArtistasDeMas + " artistas mas solo con parecidos (" + deMas + " leidos; 1500 o mas), y ninguno de los 1500 sale en mas de 250 de sus listas (" + masDeMas + ")", ix.ArtistasDeMas >= 1500 && deMas >= 1500 && masDeMas <= 250);
                InfArtista jb = de_("Justin Bieber"), fs = de_("A Flock of Seagulls"), br = de_("James Brown"), la = de_("Los Ángeles Azules");
                InfSi("la tabla: fichas corregidas (Justin Bieber " + (jb != null ? jb.Genero : "?") + ", A Flock of Seagulls " + (fs != null ? fs.Genero : "?") + ", Los Ángeles Azules " + (la != null ? la.Genero : "?") + ")",
                    jb != null && jb.Genero == "Pop" && fs != null && fs.Genero == "Pop" && la != null && la.Genero == "Tropical");
                InfSi("la tabla: a James Brown le quedan canciones que no son navidenas (" + (br != null && br.Conocidas != null ? br.Conocidas.Count : -1) + ")", br != null && br.Conocidas != null && br.Conocidas.Count >= 6);
                List<InfSemilla> m = new List<InfSemilla> { InfSem(ix, "Soda Stereo", "De música ligera", 2, true), InfSem(ix, "Caifanes", "Afuera", 2, true) };
                int solo = RocolaOsInfIdiomaPuesto(m); m.Add(InfSem(ix, "Depeche Mode", "Enjoy the Silence", 2, true));
                InfSi("lo puesto a mano 8 de 10 en un idioma baja un poco lo del otro; a medias, nada (" + solo + ", " + RocolaOsInfIdiomaPuesto(m) + ")", solo == 1 && RocolaOsInfIdiomaPuesto(m) == 0);
            }
            // LAS SESIONES: lo que pone cada quien (titulo y artista) y las 15 que seguirian. No son gustos de nadie: «que se adapte a todo».
            string[][] tramos = {
                new[] { "synth de los 80", "Enjoy the Silence|Depeche Mode", "West End Girls|Pet Shop Boys", "Forever Young|Alphaville" },
                new[] { "rock en español", "Entre dos tierras|Héroes del Silencio", "La negra Tomasa|Caifanes", "De música ligera|Soda Stereo" },
                new[] { "metal", "Du hast|Rammstein", "Crazy Train|Ozzy Osbourne", "Enter Sandman|Metallica" },
                new[] { "disco y pop de antes", "Stayin' Alive|Bee Gees", "Billie Jean|Michael Jackson", "Wake Me Up Before You Go-Go|Wham!" },
                new[] { "cumbia", "Cómo te voy a olvidar|Los Ángeles Azules", "Que nadie sepa mi sufrir|La Sonora Dinamita", "Cumbia sobre el río|Celso Piña" },
                new[] { "pop y baladas en español", "La incondicional|Luis Miguel", "Querida|Juan Gabriel", "El triste|José José" },
                new[] { "reggaetón", "Gasolina|Daddy Yankee", "Danza Kuduro|Don Omar", "Rakata|Wisin & Yandel" },
                new[] { "regional de antes (puesto a mano)", "Por tu maldito amor|Vicente Fernández", "La puerta negra|Los Tigres del Norte", "Triste recuerdo|Antonio Aguilar" },
                new[] { "exitos de ahora", "Blinding Lights|The Weeknd", "Levitating|Dua Lipa", "Uptown Funk|Bruno Mars" },
                // (la 59, infinito-12) tres sesiones con artistas que solo traen sus parecidos (antes no estaban en la tabla)
                new[] { "poco comunes: rock", "Fly Away|Lenny Kravitz", "In Me|Sexy Sadie" },
                new[] { "poco comunes: en espanol", "Entra en mi vida|Noel Schajris", "Cuando seas mia|Santiago Cruz" },
                new[] { "poco comunes: de aqui", "Si no te hubieras ido|Paty Cantú", "Ruleta|Maite Perroni" },
            };
            int total = 0, deTabla = 0, regionalFuera = 0, modernosB = 0, navidad = 0, repetidas = 0, tropicalCumbia = 0, regionalEnSuTramo = 0, regionalNuevo = 0, hispanoPop = 0, urbano = 0;
            int muyRepetidos = 0, cambiosIdioma = 0, pocoMal = 0, pocoRel = 0;
            foreach (string[] tramo in tramos)
            {
                string paisAntes = null;
                List<InfSemilla> sem = new List<InfSemilla>();
                HashSet<string> artSem = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 1; i < tramo.Length; i++) { string[] ta = tramo[i].Split('|'); InfSemilla s0 = InfSem(ix, ta[1], ta[0], 2, true); sem.Add(s0); artSem.Add(s0.P.ArtKey); }
                if (tramo[0].StartsWith("poco comunes", StringComparison.Ordinal))
                    foreach (string ks in artSem) { InfArtista a; if (!ix.Artistas.TryGetValue(ks, out a) || a.Parecidos == null || a.Parecidos.Count < 2 || a.Conocidas != null) pocoMal++; }
                Console.WriteLine("      --- " + tramo[0] + ": " + string.Join(", ", tramo, 1, tramo.Length - 1).Replace("|", " de "));
                List<InfPieza> vistas = new List<InfPieza>();
                HashSet<string> claves = new HashSet<string>(StringComparer.Ordinal);
                List<string> ultimos = new List<string>();
                int desdeNav = 5, deTablaTramo = 0;
                for (int i = 0; i < 15; i++)
                {
                    InfPedido p = new InfPedido { SpotifyOk = true, Diciembre = true, TocaNavidad = desdeNav >= 10, Firma = "b" };
                    foreach (InfSemilla s in sem) p.Semillas.Add(s);
                    for (int j = vistas.Count - 1, q = 0; j >= 0 && q < 8; j--, q++) p.Semillas.Add(new InfSemilla { P = vistas[j], Peso = 0.7 * Math.Pow(0.85, q), Manual = false });
                    foreach (InfPieza v in vistas) p.Recientes.Add(v.Clave);
                    foreach (InfSemilla s in sem) p.Recientes.Add(s.P.Clave);
                    p.UltimosArtistas.AddRange(ultimos);
                    InfEleccion e = RocolaOsInfElige(ix, p, rnd, null);
                    if (e.Pieza == null) { Console.WriteLine("      " + (i + 1) + ". (nada)"); continue; }
                    InfPieza x = e.Pieza;
                    total++;
                    int cr; if (repetido.TryGetValue(x.ArtKey, out cr) && cr >= 60) muyRepetidos++;
                    if (x.Pais != null) { if (paisAntes != null && RocolaOsInfHispanos.Contains(paisAntes) != RocolaOsInfHispanos.Contains(x.Pais)) cambiosIdioma++; paisAntes = x.Pais; }
                    if (!claves.Add(x.Clave)) repetidas++;
                    InfArtista a; ix.Artistas.TryGetValue(x.ArtKey, out a);
                    bool nav = RocolaOsInfEsNavidena(x), reg = RocolaOsInfEsRegional(x, a);
                    // ¿parecido de verdad? El mismo artista que alguna puesta a mano, o con relacion en la tabla con alguna
                    bool rel = artSem.Contains(x.ArtKey);
                    if (!rel) foreach (string ks in artSem) if (RocolaOsInfRelacion(ix, ks, x.ArtKey) > 0 || RocolaOsInfRelacion(ix, x.ArtKey, ks) > 0) { rel = true; break; }
                    if (nav) { navidad++; desdeNav = 0; } else { desdeNav++; if (rel) { deTabla++; deTablaTramo++; } }
                    if (RocolaOsInfEsModerno(x, a)) modernosB++;
                    bool tramoReg = tramo[0].StartsWith("regional", StringComparison.Ordinal);
                    if (reg && !tramoReg) regionalFuera++;
                    if (reg && tramoReg) { regionalEnSuTramo++; int an = x.Anio > 0 ? x.Anio : (a != null ? a.Anio : 0); if (!artSem.Contains(x.ArtKey) && (an <= 0 || an > 2005)) regionalNuevo++; }
                    if (tramo[0] == "cumbia" && !nav && ((a != null && a.Clase == 'T') || x.Genero == "Tropical")) tropicalCumbia++;
                    if (tramo[0].StartsWith("pop y baladas", StringComparison.Ordinal) && !nav && x.Pais != null && RocolaOsInfHispanos.Contains(x.Pais)) hispanoPop++;
                    if (tramo[0] == "reggaetón" && !nav && (x.Genero == "Reggaeton" || x.Genero == "Hip-Hop" || x.Genero == "Latino" || x.Genero == "Tropical" || x.Genero == "Pop")) urbano++;
                    Console.WriteLine("      " + (i + 1).ToString(CultureInfo.InvariantCulture).PadLeft(2) + ". " + x.Titulo + " — " + x.Artista + " (" + (x.Genero ?? "?") + (x.Anio > 0 ? " " + x.Anio : "") + (x.Pais != null ? " " + x.Pais : "")
                        + (a != null && a.Clase != 0 ? " " + a.Clase : "") + (rel ? ", parecido de la tabla" : "") + (x.Intens >= 0 ? ", intensidad " + D2(x.Intens) : "") + "; " + D2(x.Puntos) + ")");
                    vistas.Add(x);
                    if (rel && !nav && tramo[0].StartsWith("poco comunes", StringComparison.Ordinal)) pocoRel++;
                    ultimos.Insert(0, x.ArtKey); if (ultimos.Count > 3) ultimos.RemoveAt(3);
                }
                Console.WriteLine("        (de 15: " + deTablaTramo + " del mismo artista o parecidos de la tabla)");
            }
            Console.WriteLine("      el banco: " + total + " canciones; del mismo artista o parecidos de verdad " + deTabla + "; navidenas " + navidad + "; regional fuera de su sesion " + regionalFuera + "; de corridos o banda de ahora " + modernosB);
            Console.WriteLine("      el banco: de artistas que son parecidos de 60 o mas " + muyRepetidos + "; cambios de idioma de una a la siguiente " + cambiosIdioma);
            InfSi("el banco: los poco comunes traen parecidos (" + pocoMal + " sin ellos) y sus 3 sesiones siguen con lo que se les parece (" + pocoRel + " de 45)", pocoMal == 0 && pocoRel >= 27);
            InfSi("el banco: siempre hay que poner y nada repetido (" + total + " de " + tramos.Length * 15 + ", repetidas " + repetidas + ")", total == tramos.Length * 15 && repetidas == 0);
            InfSi("el banco: nunca corridos ni banda de ahora (" + modernosB + "), y nada regional donde nadie lo puso (" + regionalFuera + ")", modernosB == 0 && regionalFuera == 0);
            InfSi("el banco: navidenas de vez en cuando, no muchas (" + navidad + " de " + total + ")", navidad >= 1 && navidad <= total / 6);
            InfSi("el banco: dos de cada tres o mas son del mismo artista o parecidos de verdad (" + deTabla + " de " + (total - navidad) + ")", deTabla * 3 >= (total - navidad) * 2);
            InfSi("el banco: con cumbia sigue lo tropical (" + tropicalCumbia + " de 14 o 15)", tropicalCumbia >= 10);
            InfSi("el banco: con pop y baladas en español sigue en español (" + hispanoPop + ")", hispanoPop >= 10);
            InfSi("el banco: con reggaeton sigue lo urbano o latino (" + urbano + ")", urbano >= 10);
            InfSi("el banco: con regional de antes puesto a mano sigue regional (" + regionalEnSuTramo + "), y solo de antes (" + regionalNuevo + " de despues de 2005)", regionalEnSuTramo >= 6 && regionalNuevo == 0);
        }
    }
}
