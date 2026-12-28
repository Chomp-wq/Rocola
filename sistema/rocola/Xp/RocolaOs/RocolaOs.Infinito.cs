// EL INFINITO (la 59; PENDIENTE-59, «Aleatorio, repetir e infinito»; el dueno, 20 y 21-12-2026: «el botón infinito del celular para mi fiesta de
// Navidad [...] un modo para eventos con MIS gustos, no con lo que pide la gente del bar»; «yo pondre musica en la cola de reproducción, y al presionar
// el boton podrias deducir de las canciones que hay, que poner después [...] me gusta el rock, electrónica, etc.»; «permito corridos viejitos y banda
// viejita que no suena tan mal, pero claro solo si en verdad tiene sentido ponerla, no es necesario poner muchisimas navideñas, solo algunas de vez en
// cuando [...] el punto 5 no se calla solo, y si, solo va ese boton en mi telefono»).
//
// DESPUES (21-12-2026): «la función de infinito debe adaptarse por completo a la situación, debe poner musica también en base a la intensidad de esta,
// ya sea algo muy movido o tranquilo, artista, genero, entre otros factores [...] tenemos que hacer el mejor modo infinito de todos» y «realmente no
// importa si no usas mi playlist de apple music para el algoritmo [...] quiero que esta funcion se adapte a todo, ya que no voy a ser el unico poniendo
// canciones». POR ESO LA LISTA DEL DUENO YA NO DA PUNTOS: manda lo que suena (lo ponga quien lo ponga), lo que se le parece de verdad y lo conocido.
//
// ESTE ARCHIVO ES EL CEREBRO (lo puro: no toca la fila ni la pantalla; lo prueba --prueba-infinito). La fila, el latido y el telefono van en
// RocolaOs.InfinitoFila.cs; el medidor de la intensidad, en RocolaOs.InfinitoSonido.cs.
//   1. LA SEMILLA: lo que hay en la fila (lo puesto a mano: pagado o desde un telefono) y las ultimas que sonaron (hasta 15). Lo puesto a mano pesa mas
//      que lo que puso el propio infinito y lo reciente mas que lo viejo. Sin nada que seguir (recien prendida), lo que mas suena en esta rocola (sin lo
//      regional); y si tampoco hay, la lista de arranque (RocolaOs/Recursos/infinito_gustos.tsv; se cambia con rocola_infinito_gustos.txt en los datos).
//   2. LAS CANDIDATAS: otras canciones de los mismos artistas; LOS ARTISTAS PARECIDOS DE VERDAD (la tabla RocolaOs/Recursos/infinito_parecidos.tsv: los
//      que escucha la misma gente, de datos abiertos; unos 1 500 artistas de todos los generos de un bar, cada uno con sus parecidos y sus canciones mas
//      conocidas ya medidas); y del catalogo de la pared (genero, ano y fama) los MAS CONOCIDOS del mismo genero y epoca. Sus canciones: las de tu
//      musica (primero las mas conocidas segun la tabla, las que salen en varios discos y lo mas sonado) y, con Spotify, «lo mejor de ARTISTA» (1
//      peticion por artista, guardada) y las conocidas de la tabla que no esten en tu musica (1 busqueda, solo cuando se eligen).
//   3. LOS PUNTOS: parecido a una semilla elegida al azar segun su peso (asi se respeta la mezcla: si 6 de 10 son rock, ~6 de 10 seran rock) y a todo lo
//      que va sonando (artista, parecidos, genero, decada e idioma); LA INTENSIDAD (lo cerca que queda de lo que va sonando: tranquilo sigue tranquilo y
//      movido, movido; el boton «Animo» del telefono la sube o la baja, y lo que el dueno salta la corrige); y lo conocida que es. Se elige con un poco
//      de azar entre las 8 mejores.
//   4. LO QUE NO: la misma cancion en toda la noche (12 h; sin que poner, en 3 h); cada vez que sale un artista le cuesta un poco mas. NUNCA: el mismo artista que alguna de las ultimas 3; lo que ya esta en la fila; karaoke, infantil o hablado;
//      menos de 1:30 o mas de 8 min (si se sabe); los corridos y la banda modernos (tumbados, belicos, artistas de la lista de abajo y lo regional de
//      2008 en adelante). Lo regional de antes (ranchero, norteno, grupero y banda hasta 2005) solo si lo puesto a mano trae regional. La cumbia y lo
//      tropical van como cualquier genero. Navidenas: pocas, del estilo de «Last Christmas», una de cada `infinito_navidad_cada` (10) y solo en
//      diciembre; las demas navidenas no salen.
//   5. NO SE CALLA SOLO: si nada encaja, artistas de tu musica al azar; y con muy poca musica, se perdona lo de las 3 horas y lo de los ultimos 3
//      artistas (nunca las 2 ultimas canciones ni lo prohibido).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;

namespace Rocola
{
    public partial class Form1
    {
        // ================================================================== lo que se sabe de una cancion
        private sealed class InfPieza
        {
            internal string Titulo = "", Artista = "", ArtKey = "", TitKey = "", Disco = "", GeneroCrudo = "";
            internal string Genero;            // la etiqueta de XP (GenreLabel) o null
            internal string Pais;              // del artista en el catalogo, o null
            internal string Ruta, Uri, DiscoUri, PortadaUrl;   // tu musica (Ruta) o Spotify (Uri)
            internal int Anio, DurMs, Rango = -1, Explicita;    // Rango: su puesto en «lo mejor de ARTISTA» de Spotify
            internal int Veces;                // las veces que sono en la rocola (lo mas sonado)
            internal bool Gusto, Hit, PorResolver, Navidena;
            internal string Ancla = ""; internal bool AnclaManual;   // (el porque que se le ensena al dueno)
            internal Track T; internal Album D;
            internal double Puntos, PAncla, PPerfil, PGusto, PFama, PInt;
            internal float Intens = -1, Conf, Objetivo = -1;   // la intensidad (0 tranquila a 1 movida), lo segura que es (1 medida; 0,25 por su genero) y la que se buscaba al elegirla
            internal string Clave { get { return ArtKey + "\n" + TitKey; } }
            internal string Que { get { return Ruta != null ? "tu musica" : PorResolver ? "Spotify (por buscar)" : "Spotify"; } }
        }
        private sealed class InfSemilla { internal InfPieza P; internal double Peso; internal bool Manual; }
        private sealed class InfArtista
        {
            internal string Nombre = "", Key = "", Genero, Pais, SpotifyId;
            internal int Anio, Fama, Gustos, Veces;
            internal bool AnioDeTabla;            // su ano lo da la tabla (los regionales «de antes»: el catalogo les pone el ano de sus recopilaciones)
            internal bool GeneroDeTabla;          // su genero lo corrige la tabla (el del catalogo esta mal o no viene)
            internal string Idioma;               // lo que canta, segun la tabla: "es", "en", "ot" u (nada) lo que diga su pais
            internal char Clase;                  // de la tabla de parecidos: 'R' regional (ranchero, norteno, grupero, banda), 'T' tropical (cumbia, salsa...), 'N' ninguna de las dos, o nada (no esta en la tabla)
            internal double IntSuma; internal int IntN;   // la intensidad media de lo suyo que se sabe (medido o de la lista de gustos)
            internal List<Album> Discos;          // los suyos en tu musica (null: ninguno)
            internal List<KeyValuePair<Track, Album>> Sueltas;   // sus canciones que estan en un recopilatorio (infinito-8)
            internal List<InfPieza> Locales;      // sus canciones de tu musica (se arman al pedirlas)
            internal List<InfPieza> DeSpotify;    // «lo mejor de ARTISTA» (null: aun no se sabe)
            internal List<InfPieza> Conocidas;    // sus canciones mas conocidas, de la tabla de parecidos (con su intensidad medida; se buscan en Spotify solo si se eligen)
            internal List<KeyValuePair<string, float>> Parecidos;   // los artistas que escucha la misma gente (la tabla), con su peso de 0 a 1
            internal bool SpotifyPedido;          // ya se pidio (no se vuelve a pedir en la sesion)
            internal double PArtista;             // (de paso, al elegir)
        }
        private sealed class InfGusto { internal string Titulo = "", Artista = "", ArtKey = "", TitKey = ""; internal int Seg; internal float Intens = -1, Bpm; }
        // (la 60) lo que dice del genero el nombre de una carpeta y de su disco: lo mismo para todas sus canciones (se mira una vez, al pedirlo)
        private sealed class InfCarpeta
        {
            internal readonly string Ruta, Disco; private string genero, nombres; private int clase = -1;
            internal InfCarpeta(string ruta, string disco) { Ruta = ruta; Disco = disco; }
            internal string Genero   // «»: nada
            {
                get
                {
                    if (genero != null) return genero;
                    string arriba = Path.GetDirectoryName(Ruta), r = "";
                    foreach (string texto in new[] { Disco, Path.GetFileName(Ruta), Path.GetFileName(arriba ?? "") })
                    {   // («Disco de Oro» no es musica disco: esa palabra del nombre no cuenta)
                        string g = EnNombre(texto);
                        if (g.Length > 0 && g != "Disco") { r = g; break; }
                    }
                    return genero = r;
                }
            }
            internal string Nombres { get { return nombres ?? (nombres = Ruta.Replace('/', ' ').Replace('\\', ' ') + " " + Disco); } }
            internal int Clase { get { if (clase < 0) clase = RocolaOsInfTiene(Nombres, RocolaOsInfPalabrasDuro) ? 1 : RocolaOsInfTiene(Nombres, RocolaOsInfPalabrasTropical) ? 2 : 0; return clase; } }   // 1 regional, 2 tropical, 0 no lo dice
        }
        private sealed class InfIndice
        {
            internal readonly Dictionary<string, InfArtista> Artistas = new Dictionary<string, InfArtista>(StringComparer.Ordinal);
            internal readonly Dictionary<string, List<InfArtista>> PorGenero = new Dictionary<string, List<InfArtista>>(StringComparer.Ordinal);
            internal readonly List<InfGusto> Gustos = new List<InfGusto>();
            internal readonly HashSet<string> GustoCancion = new HashSet<string>(StringComparer.Ordinal);
            internal readonly Dictionary<string, float> GustoIntens = new Dictionary<string, float>(StringComparer.Ordinal);   // clave -> su intensidad medida de antemano
            internal Dictionary<string, int> Veces;     // ruta -> veces que sono (foto de lo mas sonado)
            internal Dictionary<string, int> Anios;     // ruta -> dato de Nostalgia (RocolaOsAnios.Publicado)
            internal HashSet<string> Fuera = new HashSet<string>(StringComparer.Ordinal);   // artistas que el dueno saco (rocola_infinito_fuera.txt)
            internal readonly List<InfArtista> ConMusica = new List<InfArtista>();          // los que tienen algo en tu musica (el ultimo recurso: nunca callada)
            internal int ArtistasCatalogo, ArtistasLocales, ArtistasTabla, ArtistasDeMas;
            // lo que XP ya sabe del genero de tu musica (copias de songGenre, discTag y artistTag) y las etiquetas ya leidas
            internal Dictionary<string, string> GenCancion, GenDisco, GenArtista;
            internal readonly HashSet<Track> Repartidas = new HashSet<Track>();   // las de un recopilatorio que ya son de su artista
            internal readonly HashSet<string> EtiquetasLeidas = new HashSet<string>(StringComparer.Ordinal);
            internal InfCarpeta Carpeta;   // (la 60) lo que dicen los nombres del ultimo disco preguntado: sus canciones van seguidas
        }
        // lo que la pantalla le pasa al cerebro (una foto: el cerebro corre en su hilo)
        private sealed class InfPedido
        {
            internal readonly List<InfSemilla> Semillas = new List<InfSemilla>();
            internal readonly HashSet<string> Recientes = new HashSet<string>(StringComparer.Ordinal);   // claves, rutas y uris de toda la noche (12 h) y de la fila
            internal readonly HashSet<string> Recientes3 = new HashSet<string>(StringComparer.Ordinal);  // lo mismo de las ultimas 3 h (si ya no hay que poner)
            internal readonly Dictionary<string, int> VecesNoche = new Dictionary<string, int>(StringComparer.Ordinal);   // cuantas veces salio cada artista hoy
            internal readonly HashSet<string> MuyRecientes = new HashSet<string>(StringComparer.Ordinal);   // lo mismo de las 2 ultimas y de la fila (lo que ni con poca musica se repite)
            internal readonly List<string> UltimosArtistas = new List<string>();
            internal readonly List<string> SonadosArt = new List<string>();   // los de las 3 ultimas que SI sonaron (sin contar las pensadas)
            internal bool SpotifyOk, TocaNavidad, Diciembre;
            internal bool NavidadForzada;                                 // (las 12 de Nochebuena: la navidena que mas pegue, sin importar cuanto)
            internal readonly HashSet<string> Prohibidos = new HashSet<string>(StringComparer.Ordinal);   // «Esta no»: claves de cancion y de artista (nunca se perdonan)
            internal readonly Dictionary<string, long> Edad = new Dictionary<string, long>(StringComparer.Ordinal);   // hace cuanto sono (ms): si hay que repetir, la mas vieja
            internal int OlaN; internal double OlaHoras, IntensAhora = -1;   // el animo Fiesta: cuantas lleva y hace cuantas horas empezo
            internal string Ambiente;                                     // «¿Con que empezamos?» (null: ninguno)
            internal bool Callada;                                        // (fiesta-12) no suena nada: esta se escoge sin medir, para que suene ya
            // (la 59, bug infinito-3) ¿se puede buscar en Spotify una que aun no tiene su cancion de Spotify? (las 30 de la hora, sin freno, con red y con
            // llave). Si no, de las «por buscar» solo entran las ya buscadas (Sabidas: rocola_infinito_uris.txt), y gana lo de tu musica y lo ya sabido.
            // Lo pone el hilo del cerebro al empezar cada pedido (las cuentas de la hora son suyas); de fabrica true (las pruebas del cerebro solo).
            internal bool BuscarOk = true;
            internal Dictionary<string, string[]> Sabidas;
            internal int Animo;                                           // 0 sigue lo que suena, 1 mas tranquilo, 2 mas movido (el boton del telefono)
            internal double Sesgo;                                        // lo aprendido de lo que el dueno salto (hacia mas tranquilo, negativo, o mas movido)
            internal readonly HashSet<string> Rechazados = new HashSet<string>(StringComparer.Ordinal);   // artistas de lo que salto o quito (2 h)
            internal string Firma = "";
            // (infinito-3) la rocola esta callada y no hay nada pensado: la primera se elige sin medir nada y de preferencia de tu musica, para que
            // empiece casi al instante (aqui y en RocolaOsInfTrabaja; si otro arreglo toca «callada», se junta en este campo)
            internal bool Prisa;
            internal bool Extra, PideSpotify;   // (hay otras pensadas delante; toca pedir «lo mejor» de un artista, una vez por cancion)
            internal int Vez; internal string Suena = "";
            internal SearchItem[] Items;                                  // la foto de la biblioteca (solo si cambio: entonces se rehace el indice)
            internal Dictionary<string, int> Veces, VecesArtista;         // la foto de lo mas sonado (con Items)
            internal Dictionary<string, string> GenCancion, GenDisco, GenArtista;   // la foto de los generos de XP (con Items)
        }
        private sealed class InfEleccion
        {
            internal InfPieza Pieza; internal string Por = ""; internal int Candidatas;
            internal readonly int Id = System.Threading.Interlocked.Increment(ref rocolaOsInfIds);   // (para quitarla o subirla desde el celular)
            internal bool Mirada;                                               // (ya se comprobo que cabe: RocolaOsInfSacaLasQueNoCaben)
            internal InfEleccion Repuesto;                                      // (fiesta-4) con una de Spotify: la mejor de tu musica
            internal double Objetivo = -1;                                       // la intensidad que se buscaba (-1: no se sabia)
            internal readonly List<InfPieza> Medir = new List<InfPieza>();       // las de tu musica mejor puestas que aun no tienen su intensidad medida
            internal readonly List<InfArtista> Pedir = new List<InfArtista>();   // artistas cuyo «lo mejor» de Spotify convendria tener
        }

        // ================================================================== las listas fijas
        // corridos y banda MODERNOS (el dueno: «nunca»); el dueno amplia con rocola_infinito_fuera.txt (un artista por renglon)
        private static readonly string[] RocolaOsInfModernos = {
            "peso pluma", "natanael cano", "junior h", "fuerza regida", "grupo frontera", "eslabon armado", "gabito ballesteros", "xavi", "tito double p",
            "luis r conriquez", "oscar maydon", "chino pacas", "grupo marca registrada", "calle 24", "neton vega", "ivan cornejo", "yahritza y su esencia",
            "gerardo ortiz", "el komander", "alfredo olivas", "banda ms", "banda ms de sergio lizarraga", "la arrolladora banda el limon", "calibre 50",
            "christian nodal", "grupo firme", "carin leon", "edgardo nunez", "los dos carnales", "lenin ramirez", "el fantasma", "los alegres del barranco",
            "herencia de patrones", "legado 7", "t3r elemento", "hernan herrera", "jasiel nunez", "ulices chaidez", "marca mp", "remmy valenzuela",
            "regulo caro", "el makabelico", "luis r. conriquez", "grupo arriesgado", "banda el recodo", "julion alvarez", "banda carnaval", "la adictiva",
            "los plebes del rancho de ariel camacho", "ariel camacho", "virlan garcia", "joan sebastian y banda", "conjunto rio grande", "la septima banda",
            "la trakalosa de monterrey", "la trakalosa", "edwin luna", "banda los sebastianes", "grupo codiciado", "clave especial",
        };
        // GRUPERO, NORTENO, CUMBIA, RANCHERO Y BALADA GRUPERA que el catalogo llama «Latino» o «Pop» (Los Bukis salia en un tramo de rock en espanol): cuentan
        // como regional (solo con regional puesto a mano). Los que el catalogo ya llama «Regional» no hace falta ponerlos aqui.
        private static readonly string[] RocolaOsInfRegionalNombres = {
            "los bukis", "los temerarios", "marco antonio solis", "bronco", "los yonics", "grupo bryndis", "los acosta", "los caminantes", "los mier", "liberacion",
            "los freddys", "los tigrillos", "grupo mojado", "los rehenes", "industria del amor", "joan sebastian", "vicente fernandez", "alejandro fernandez", "pedro infante", "antonio aguilar",
            "jose alfredo jimenez", "ramon ayala", "intocable", "los tucanes de tijuana", "los rieleros del norte", "cardenales de nuevo leon", "los invasores de nuevo leon",
            "el poder del norte", "pesado", "duelo", "grupo limite", "alicia villarreal", "selena", "ana barbara", "jenni rivera", "lupillo rivera", "espinoza paz",
            "valentin elizalde", "chalino sanchez", "los tigres del norte", "los cadetes de linares", "lorenzo de monteclaro", "rocio durcal", "juan gabriel y mariachi",
            "aida cuevas", "lucha villa", "javier solis", "los panchos", "grupo pegasso", "los terricolas",
        };
        // CUMBIA Y TROPICAL (la 59, «que se adapte a todo»): no son lo que el dueno no quiere (corridos y banda): van como cualquier genero, con lo que se parezca
        private static readonly string[] RocolaOsInfTropicalNombres = {
            "los angeles azules", "la sonora dinamita", "sonora santanera", "la sonora santanera", "celso pina", "rigo tovar", "los askis", "grupo canaveral", "los socios del ritmo",
            "aniceto molina", "mike laure", "chico che", "grupo kual", "los yaguaru", "grupo sonador", "los llayras", "los telez", "tropicalisimo apache", "junior klan",
            "margarita la diosa de la cumbia", "raymix", "los mirlos", "fito olivares", "acapulco tropical", "la sonora matancera", "kumbia kings",
        };
        private static readonly HashSet<string> rocolaOsInfTropicalNombres = new HashSet<string>(StringComparer.Ordinal);
        private static readonly string[] RocolaOsInfPalabrasDuro = { "corrido", "banda", "norten", "sierren", "grupero", "duranguense", "mariachi", "ranchera", "sinaloense", "tamborazo", "huapango" };
        private static readonly string[] RocolaOsInfPalabrasTropical = { "cumbia", "tropical", "sonider", "salsa", "merengue", "bachata", "guaracha", "vallenato" };
        private static readonly HashSet<string> rocolaOsInfRegionalNombres = new HashSet<string>(StringComparer.Ordinal);
        // palabras que delatan lo regional (la etiqueta «Regional» de XP junta cumbia, ranchera, mariachi, norteno, grupero, banda y corridos)
        private static readonly string[] RocolaOsInfPalabrasRegional = { "corrido", "banda", "norten", "sierren", "grupero", "duranguense", "mariachi", "ranchera", "sinaloense", "tamborazo", "huapango" };
        private static readonly string[] RocolaOsInfPalabrasModerno = { "tumbado", "belico", "alterado", "trap corrido", "corridos tumbados", "movimiento alterado" };
        private static readonly string[] RocolaOsInfPalabrasNavidad = { "navidad", "navidena", "navideno", "christmas", "xmas", "villancico", "noche de paz", "jingle bell", "santa claus", "rudolph", "nochebuena", "noche buena", "peces en el rio", "campana sobre campana", "burrito sabanero",
            // (infinito-b3) las que no dicen «christmas»: frases completas, nunca «snow» o «santa» sueltas
            " let it snow ", " winter wonderland ", " sleigh ride ", " silent night ", " holy night ", " first noel ", " santa baby ", " frosty the snowman ", " mistletoe ",
            " drummer boy ", " joy to the world ", " carol of the bells ", " deck the halls ", " cold outside ", " oh santa ", " nino del tambor ", " tamborilero ", " adeste fideles " };
        private static readonly string[] RocolaOsInfGenerosFuera = { "Karaoke", "Infantil", "Hablado" };
        // LAS NAVIDENAS QUE SI (del estilo de «Last Christmas», con buenas letras): titulo y artista
        private static readonly string[,] RocolaOsInfNavidenasSi = {
            { "Last Christmas", "Wham!" }, { "All I Want for Christmas Is You", "Mariah Carey" }, { "Do They Know It's Christmas?", "Band Aid" },
            { "Happy Xmas (War Is Over)", "John Lennon" }, { "Wonderful Christmastime", "Paul McCartney" }, { "Driving Home for Christmas", "Chris Rea" },
            { "Fairytale of New York", "The Pogues" }, { "Merry Christmas Everyone", "Shakin' Stevens" }, { "Thank God It's Christmas", "Queen" },
            { "Feliz Navidad", "José Feliciano" }, { "Rockin' Around the Christmas Tree", "Brenda Lee" }, { "Jingle Bell Rock", "Bobby Helms" },
            { "Blue Christmas", "Elvis Presley" }, { "It Doesn't Often Snow at Christmas", "Pet Shop Boys" }, { "Christmas Lights", "Coldplay" },
            { "Merry Xmas Everybody", "Slade" }, { "Step Into Christmas", "Elton John" }, { "Run Rudolph Run", "Chuck Berry" },
            { "Christmas Time (Don't Let the Bells End)", "The Darkness" }, { "Santa Claus Is Comin' to Town", "Bruce Springsteen" },
        };
        // los paises de habla hispana (el idioma de un artista, por su pais en el catalogo)
        private static readonly HashSet<string> RocolaOsInfHispanos = new HashSet<string>(StringComparer.Ordinal)
            { "MX", "ES", "AR", "CL", "CO", "PE", "VE", "UY", "CU", "PR", "EC", "GT", "CR", "PA", "DO", "BO", "PY", "SV", "HN", "NI" };
        // EL PARECIDO DE LOS GENEROS: familias con el peso de cada etiqueta de XP; el parecido de dos es el mayor minimo dentro de una familia
        private static readonly Dictionary<string, double>[] RocolaOsInfFamilias = {
            Fam("Rock", 1, "Punk", .8, "Gotico", .7, "Metal", .6, "Pop", .6, "Latino", .6, "Industrial", .5, "Electronica", .4, "Oldies", .45, "Folk", .35, "Soul", .3),
            Fam("Metal", 1, "Industrial", .9, "Rock", .6, "Punk", .6, "Gotico", .6),
            Fam("Electronica", 1, "Disco", .7, "Pop", .6, "DnB", .6, "Chill", .6, "Gotico", .5, "Industrial", .5, "Soul", .3, "Rock", .35),
            Fam("Soul", 1, "Disco", .8, "Pop", .7, "Oldies", .7, "Jazz", .45, "Reggae", .45, "Rock", .3),
            Fam("Pop", 1, "Latino", .7, "Electronica", .6, "Soul", .6, "Rock", .6, "Disco", .6, "K-Pop", .5, "Bolero", .3),
            Fam("Regional", 1, "Tropical", .6, "Bolero", .6, "Latino", .35),
            Fam("Hip-Hop", 1, "Reggaeton", .7, "Pop", .3, "Soul", .3),
            Fam("Jazz", 1, "Soul", .5, "Clasica", .4, "Chill", .4, "Bolero", .3),
            Fam("Clasica", 1, "Soundtrack", .8, "Jazz", .4, "Chill", .4),
        };
        private static Dictionary<string, double> Fam(params object[] p)
        {
            Dictionary<string, double> d = new Dictionary<string, double>(StringComparer.Ordinal);
            for (int i = 0; i + 1 < p.Length; i += 2) d[(string)p[i]] = Convert.ToDouble(p[i + 1], CultureInfo.InvariantCulture);
            return d;
        }

        // ================================================================== el parecido
        private static double RocolaOsInfGeneroSim(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b) || a == "Otros" || b == "Otros") return 0.3;
            if (a == b) return 1;
            double m = 0, wa, wb;
            foreach (Dictionary<string, double> f in RocolaOsInfFamilias)
                if (f.TryGetValue(a, out wa) && f.TryGetValue(b, out wb)) m = Math.Max(m, Math.Min(wa, wb));
            return m;
        }
        private static double RocolaOsInfAnioSim(int a, int b) { if (a <= 0 || b <= 0) return 0.5; return Math.Max(0, 1 - Math.Abs(a - b) / 25.0); }
        private static double RocolaOsInfIdiomaSim(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return 0.5;
            return RocolaOsInfHispanos.Contains(a) == RocolaOsInfHispanos.Contains(b) ? 1 : 0;
        }
        // una cancion contra una semilla: el mismo artista es lo mas parecido; despues, los artistas que escucha la misma gente (la tabla de parecidos);
        // y si no se sabe, el genero, la decada y el idioma
        private static double RocolaOsInfSim(InfIndice ix, InfPieza x, InfPieza s)
        {
            if (x.ArtKey.Length > 0 && x.ArtKey == s.ArtKey) return 0.92;   // (el mismo artista; un poco menos que 1 para que los parecidos tambien salgan)
            double b = 0.55 * RocolaOsInfGeneroSim(x.Genero, s.Genero) + 0.25 * RocolaOsInfAnioSim(x.Anio, s.Anio) + 0.20 * RocolaOsInfIdiomaSim(x.Pais, s.Pais);
            double rel = ix != null ? Math.Max(RocolaOsInfRelacion(ix, x.ArtKey, s.ArtKey), RocolaOsInfRelacion(ix, s.ArtKey, x.ArtKey)) : 0;
            // LOS PARECIDOS DE VERDAD (los escucha la misma gente: la tabla) van de 0,62 a 0,95; lo que solo comparte genero, epoca e idioma no pasa de 0,72:
            // las etiquetas del catalogo son muy anchas («Regional» junta mariachi, marchas y flauta; «Soul», disco y blues de los anos 30)
            if (rel > 0) return Math.Min(0.95, 0.88 * (0.62 + 0.30 * rel) + 0.12 * b + 0.03);
            return 0.72 * b;
        }
        private static double RocolaOsInfRelacion(InfIndice ix, string de, string con)
        {
            InfArtista a;
            if (de.Length == 0 || !ix.Artistas.TryGetValue(de, out a) || a.Parecidos == null) return 0;
            foreach (KeyValuePair<string, float> kv in a.Parecidos) if (kv.Key == con) return kv.Value;
            return 0;
        }
        private static double RocolaOsInfPerfil(InfIndice ix, InfPieza x, List<InfSemilla> sem)
        {
            double s = 0, w = 0;
            foreach (InfSemilla q in sem) { s += q.Peso * RocolaOsInfSim(ix, x, q.P); w += q.Peso; }
            return w > 0 ? s / w : 0.5;
        }

        // ================================================================== la intensidad
        // la de una cancion y lo segura que es: medida de tu musica (1), de la lista de gustos (0,9), la media de su artista (0,5 a 0,65) o lo tipico de su genero (0,25)
        private static void RocolaOsInfPonIntensidad(InfIndice ix, InfPieza p)
        {
            if (p.Conf >= 0.99f) return;
            RocolaOsInfSonido s; float g;
            if (p.Ruta != null && RocolaOsInfSonidoDe(p.Ruta, out s) && s.Vale) { p.Intens = s.Intensidad; p.Conf = 1; return; }
            if (ix.GustoIntens.TryGetValue(p.Clave, out g)) { p.Intens = g; p.Conf = 0.9f; return; }
            InfArtista a;
            if (ix.Artistas.TryGetValue(p.ArtKey, out a) && a.IntN > 0)
            {
                double m = a.IntSuma / a.IntN;
                if (RocolaOsInfTiene(p.Titulo, RocolaOsInfPalabrasCalma)) m -= 0.15;
                p.Intens = (float)Math.Max(0.05, Math.Min(0.95, m)); p.Conf = a.IntN >= 3 ? 0.65f : 0.5f; return;
            }
            p.Intens = (float)RocolaOsInfIntensidadDeGenero(p.Genero ?? (a != null ? a.Genero : null), p.Titulo); p.Conf = 0.25f;
        }
        // lo que se busca: la intensidad de lo que va sonando (lo reciente y lo puesto a mano pesan mas), movida por el boton de animo y por lo que el dueno salto
        private static double RocolaOsInfObjetivo(InfIndice ix, List<InfSemilla> sem, InfPedido ped)
        {
            double s = 0, w = 0;
            foreach (InfSemilla q in sem) { RocolaOsInfPonIntensidad(ix, q.P); double k = q.Peso * q.P.Conf; s += k * q.P.Intens; w += k; }
            if (ped.Animo == 3) return RocolaOsInfObjetivoFiesta(w >= 0.3 ? s / w : -1, ped.OlaHoras, ped.OlaN, ped.Sesgo);
            if (w < 0.3) return ped.Animo == 1 ? 0.3 : ped.Animo == 2 ? 0.8 : -1;
            double t = s / w + ped.Sesgo;
            if (ped.Animo == 1) t = Math.Min(t, 0.5) - 0.12; else if (ped.Animo == 2) t = Math.Max(t, 0.62) + 0.12;
            return Math.Max(0.08, Math.Min(0.95, t));
        }

        // ================================================================== los nombres
        internal static string RocolaOsInfArtKey(string artista)
        {
            if (string.IsNullOrEmpty(artista)) return "";
            string a = artista;
            int k = a.IndexOf(", ", StringComparison.Ordinal); if (k > 0) a = a.Substring(0, k);   // (Spotify: «A, B»)
            k = a.IndexOf(" & ", StringComparison.Ordinal); if (k > 0 && a.Length - k > 3) { string resto = a.Substring(k); if (resto.IndexOf("&", 3, StringComparison.Ordinal) < 0 && !EsDuo(a)) a = a.Substring(0, k); }
            return RocolaOsPgNombres.ClaveArtista(a);
        }
        // («Daryl Hall & John Oates», «Simon & Garfunkel», «The Mamas & The Papas» son el artista, no un invitado)
        private static bool EsDuo(string a) { string n = MotorBusqueda.Normaliza(a); return n.Contains("hall") && n.Contains("oates") || n.Contains("simon") && n.Contains("garfunkel") || n.Contains("mamas") || n.Contains("earth") && n.Contains("wind"); }
        internal static string RocolaOsInfTitKey(string titulo) { return RocolaOsCalidad.TituloBase(RocolaOsInfSinNumero(titulo)); }
        // sin el numero de pista de delante («03 Noche de Tormenta»: XP toma el nombre del archivo hasta que lee la etiqueta al sonar)
        internal static string RocolaOsInfSinNumero(string t)
        {
            if (string.IsNullOrEmpty(t)) return "";
            int i = 0; while (i < t.Length && i < 3 && char.IsDigit(t[i])) i++;
            if (i == 0 || i >= t.Length) return t;
            int j = i; if (j < t.Length && (t[j] == '.' || t[j] == '-' || t[j] == '_' || t[j] == ')')) j++;
            if (j >= t.Length || t[j] != ' ') return t;
            while (j < t.Length && t[j] == ' ') j++;
            return j < t.Length ? t.Substring(j) : t;
        }
        // (infinito-b9) PARA LO QUE SE VE: el numero se quita solo si es de pista (empieza con cero o trae punto, guion o parentesis despues), y tambien
        // el guion que queda. «17 Años», «99 Luftballons» y «1979» se quedan enteros. (La clave para comparar sigue con RocolaOsInfSinNumero.)
        internal static string RocolaOsInfTituloVisible(string t)
        {
            if (string.IsNullOrEmpty(t)) return "";
            int i = 0; while (i < t.Length && i < 3 && char.IsDigit(t[i])) i++;
            if (i == 0 || i >= t.Length) return t;
            int j = i; while (j < t.Length && t[j] == ' ') j++;
            bool marca = j < t.Length && (t[j] == '.' || t[j] == '-' || t[j] == '_' || t[j] == ')');
            if (marca) { j++; while (j < t.Length && (t[j] == ' ' || t[j] == '-')) j++; }
            else if (j == i || t[0] != '0') return t;
            return j < t.Length ? t.Substring(j) : t;
        }
        private static bool RocolaOsInfTiene(string texto, string[] palabras)
        {
            if (string.IsNullOrEmpty(texto)) return false;
            string n = " " + MotorBusqueda.Normaliza(texto) + " ";
            foreach (string p in palabras) if (n.IndexOf(p, StringComparison.Ordinal) >= 0) return true;
            return false;
        }
        private static bool RocolaOsInfEsNavidena(InfPieza x)
        {
            if (x.ArtKey == "three dog night") return x.Genero == "Navidad";   // («Joy to the World»: esa es de rock)
            return x.Navidena || x.Genero == "Navidad" || RocolaOsInfTiene(x.Titulo, RocolaOsInfPalabrasNavidad) || RocolaOsInfTiene(x.Disco, RocolaOsInfPalabrasNavidad);
        }
        // (infinito-b2) EL NOMBRE DEL ARTISTA LO DICE: «Banda Cuisillos» o «La Original Banda El Limon» no traen genero ni estan en la tabla. Por palabras
        // enteras. Las que la tabla marca tropical o «ninguna» no cuentan (se miran antes), ni las que el catalogo llama de otro genero
        // (NG La Banda, salsa; Banda de Turistas, rock: en el catalogo entero salian asi 16 que no son de banda), ni estas brasilenas y demas.
        private static readonly string[] RocolaOsInfNombreBanda = { " banda ", " norteno ", " nortena ", " nortenos ", " nortenas ", " mariachi ", " tamborazo ", " sierreno ", " sinaloense " };
        private static readonly string[] RocolaOsInfNoEsBanda = { "banda blanca", "banda black rio", "banda bassotti", "banda eva", "banda calypso", "la banda trapera del rio", "banda do mar", "banda reflexu s", "banda reflexus", "dida banda feminina" };
        private static readonly string[] RocolaOsInfGenerosNoBanda = { "Tropical", "Rock", "Pop", "Hip-Hop", "Punk", "Metal" };
        private static bool RocolaOsInfNombreDeBanda(string artista)
        {
            if (!RocolaOsInfTiene(artista, RocolaOsInfNombreBanda)) return false;
            string n = " " + MotorBusqueda.Normaliza(artista) + " ";
            foreach (string e in RocolaOsInfNoEsBanda) if (n.IndexOf(" " + e + " ", StringComparison.Ordinal) >= 0) return false;
            return true;
        }
        private static bool RocolaOsInfEsRegional(InfPieza x, InfArtista a)
        {
            // la tabla de parecidos sabe mas que la etiqueta «Regional» del catalogo, que es muy ancha (ahi caen Juan Gabriel, Lucero, La Lupita y Los Ángeles
            // Azules): 'R' es regional aunque el catalogo lo llame de otro modo; 'T' (cumbia, tropical) y 'N' no lo son, salvo el archivo que lo diga en su etiqueta
            if (a != null && a.Clase == 'R') return true;
            if (RocolaOsInfTiene(x.GeneroCrudo, RocolaOsInfPalabrasDuro)) return true;
            if (a != null && (a.Clase == 'T' || a.Clase == 'N')) return false;
            lock (rocolaOsInfTropicalNombres) { if (rocolaOsInfTropicalNombres.Count == 0) foreach (string m in RocolaOsInfTropicalNombres) rocolaOsInfTropicalNombres.Add(RocolaOsPgNombres.ClaveArtista(m)); if (rocolaOsInfTropicalNombres.Contains(x.ArtKey)) return false; }
            bool otroGenero = a != null && a.Fama > 0 && a.Genero != null && Array.IndexOf(RocolaOsInfGenerosNoBanda, a.Genero) >= 0;   // (lo dice el catalogo)
            if (!otroGenero && (RocolaOsInfNombreDeBanda(x.Artista) || (a != null && RocolaOsInfNombreDeBanda(a.Nombre)))) return true;
            if (RocolaOsInfTiene(x.GeneroCrudo, RocolaOsInfPalabrasTropical)) return false;
            if (x.Genero == "Regional" || (a != null && a.Genero == "Regional")) return true;
            lock (rocolaOsInfRegionalNombres) { if (rocolaOsInfRegionalNombres.Count == 0) foreach (string m in RocolaOsInfRegionalNombres) rocolaOsInfRegionalNombres.Add(RocolaOsPgNombres.ClaveArtista(m)); if (rocolaOsInfRegionalNombres.Contains(x.ArtKey)) return true; }
            return RocolaOsInfTiene(x.GeneroCrudo, RocolaOsInfPalabrasRegional) || RocolaOsInfTiene(x.Disco, RocolaOsInfPalabrasRegional) && RocolaOsInfTiene(x.Disco, new[] { "corrido", "banda", "norten" });
        }
        private static readonly HashSet<string> rocolaOsInfModernos = new HashSet<string>(StringComparer.Ordinal);
        private static bool RocolaOsInfEsModerno(InfPieza x, InfArtista a)
        {
            if (RocolaOsInfModernoClave(x.ArtKey)) return true;
            // (la 59, bug infinito-1) tambien los invitados: los demas artistas de la cancion y el que va en el titulo
            if (RocolaOsInfNombresModernos(x.Artista, x.Titulo)) return true;
            if (RocolaOsInfTiene(x.Titulo, RocolaOsInfPalabrasModerno) || RocolaOsInfTiene(x.Disco, RocolaOsInfPalabrasModerno) || RocolaOsInfTiene(x.GeneroCrudo, RocolaOsInfPalabrasModerno)) return true;
            int anio = x.Anio > 0 ? x.Anio : (a != null ? a.Anio : 0);
            return RocolaOsInfEsRegional(x, a) && anio >= 2008;
        }
        // ¿la clave de un artista es de la lista de corridos y banda de ahora?
        private static bool RocolaOsInfModernoClave(string k)
        {
            if (string.IsNullOrEmpty(k)) return false;
            lock (rocolaOsInfModernos) { RocolaOsInfLlenaModernos(); if (rocolaOsInfModernos.Contains(k)) return true; }
            // (tambien con el nombre largo: «Banda MS de Sergio Lizárraga», «La Adictiva Banda San José de Mesillas»; solo los nombres de dos palabras o mas)
            if (k.IndexOf(' ') > 0) foreach (string m in RocolaOsInfModernos) if (m.IndexOf(' ') > 0 && k.Length > m.Length + 1 && k[m.Length] == ' ' && k.StartsWith(m, StringComparison.Ordinal)) return true;
            return false;
        }
        private static void RocolaOsInfLlenaModernos() { if (rocolaOsInfModernos.Count == 0) foreach (string m in RocolaOsInfModernos) rocolaOsInfModernos.Add(RocolaOsPgNombres.ClaveArtista(m)); }   // (con el cerrojo puesto)
        // (la 59, bug infinito-1) LOS INVITADOS: la clave del artista solo guarda el primero, y Spotify junta los artistas («Becky G, Peso Pluma»: «CHANEL»);
        // en tu musica van como «A & B», «A feat. B» o «A con B». Asi un corrido tumbado se colaba con el de la lista de invitado. Del titulo solo se mira
        // lo de entre parentesis o corchetes, lo de antes de «:» y lo de despues de «feat.» («(with Peso Pluma)», «(Con Calibre 50)», «Natanael Cano: Bzrp
        // Music Sessions»), por palabras enteras: el titulo entero no, porque «El Fantasma» de Árbol es una cancion y no el de la lista.
        private static readonly string[] RocolaOsInfSeparaArtistas = { ", ", " & ", " feat. ", " feat ", " ft. ", " ft ", " featuring ", " con ", " with ", " x ", " vs. ", " vs ", " / ", ";" };
        private static bool RocolaOsInfNombresModernos(string artista, string titulo)
        {
            if (!string.IsNullOrEmpty(artista))
                foreach (string parte in artista.ToLowerInvariant().Split(RocolaOsInfSeparaArtistas, StringSplitOptions.RemoveEmptyEntries))
                    if (RocolaOsInfModernoClave(RocolaOsPgNombres.ClaveArtista(parte.Trim()))) return true;
            if (string.IsNullOrEmpty(titulo)) return false;
            List<string> trozos = new List<string>(3);
            int abre = -1;
            for (int i = 0; i < titulo.Length; i++)
            {
                char ch = titulo[i];
                if (ch == '(' || ch == '[') abre = i;
                else if ((ch == ')' || ch == ']') && abre >= 0) { trozos.Add(titulo.Substring(abre + 1, i - abre - 1)); abre = -1; }
            }
            if (abre >= 0) trozos.Add(titulo.Substring(abre + 1));   // (un parentesis sin cerrar: hasta el final)
            int dp = titulo.IndexOf(':'); if (dp > 0) trozos.Add(titulo.Substring(0, dp));
            string tl = titulo.ToLowerInvariant();
            foreach (string f in new[] { " feat. ", " feat ", " ft. ", " featuring " }) { int k = tl.IndexOf(f, StringComparison.Ordinal); if (k > 0) trozos.Add(titulo.Substring(k + f.Length)); }
            foreach (string t in trozos)
            {
                string n = " " + MotorBusqueda.Normaliza(t) + " ";
                if (n.Length <= 2) continue;
                lock (rocolaOsInfModernos) { RocolaOsInfLlenaModernos(); foreach (string m in rocolaOsInfModernos) if (n.IndexOf(" " + m + " ", StringComparison.Ordinal) >= 0) return true; }
            }
            return false;
        }

        // ================================================================== el genero de tu musica (lo que XP ya sabe, sin abrir archivos)
        // Las canciones de tu musica llegan sin genero hasta que suenan (Track.FromFile). Aqui se mira, como GeneroDeCancion: la etiqueta ya leida de la
        // cancion, la de su disco, la de su artista y lo que dice el nombre de la carpeta. «crudo» son las palabras (banda, cumbia...) para los filtros.
        private static string RocolaOsInfGeneroXp(InfIndice ix, string ruta, string deLaCancion, string carpeta, string disco, string artistaDisco, out string crudo)
        {
            string et = null, g;
            crudo = "";
            if (!string.IsNullOrEmpty(deLaCancion)) { g = GenreLabel(deLaCancion); if (g != "Otros") { et = g; crudo = deLaCancion; } }
            if (et == null && ruta != null && ix.GenCancion != null && ix.GenCancion.TryGetValue(ruta, out g) && g.Length > 0 && g != "Otros") et = g;
            if (et == null && carpeta != null && ix.GenDisco != null && ix.GenDisco.TryGetValue(carpeta, out g) && g.Length > 0 && g != "Otros") et = g;
            if (et == null && !string.IsNullOrEmpty(artistaDisco) && ix.GenArtista != null && ix.GenArtista.TryGetValue(artistaDisco, out g) && g.Length > 0 && g != "Otros") et = g;
            if (carpeta == null) return et;
            InfCarpeta c = ix.Carpeta;
            if (c == null || c.Ruta != carpeta || c.Disco != disco) ix.Carpeta = c = new InfCarpeta(carpeta, disco);
            if (et == null && c.Genero.Length > 0) et = c.Genero;
            if (et == "Regional" && crudo.Length == 0)
            {   // XP junta cumbia y banda en «Regional»: el nombre de la carpeta dice cual de las dos
                if (c.Clase == 1) crudo = c.Nombres;
                else if (c.Clase == 2) { crudo = "cumbia"; et = "Tropical"; }
            }
            return et;
        }
        // las etiquetas que mandan aunque el catalogo diga otro genero del artista
        private static bool RocolaOsInfGeneroManda(string g) { return g == "Regional" || g == "Navidad" || RocolaOsInfFueraGenero(g); }
        // lee la etiqueta de una de tu musica sin genero (32 KB como mucho, una vez): true si resulta ser de las que mandan (hay que volver a filtrar)
        private static bool RocolaOsInfLeeEtiqueta(InfIndice ix, InfPieza p)
        {
            if (p == null || p.Ruta == null || (p.T != null && !string.IsNullOrEmpty(p.T.Genre)) || !ix.EtiquetasLeidas.Add(p.Ruta)) return false;
            string g = Track.SoloGenero(p.Ruta);
            if (string.IsNullOrEmpty(g)) return false;
            string et = GenreLabel(g);
            if (et == "Otros") return false;
            bool antes = RocolaOsInfGeneroManda(p.Genero);
            p.GeneroCrudo = g;
            if (p.Genero == null || RocolaOsInfGeneroManda(et)) p.Genero = et;
            return !antes && RocolaOsInfGeneroManda(et);
        }
        // tu musica al indice (los discos de la biblioteca: un artista por nombre de carpeta)
        private static void RocolaOsInfPonDiscos(InfIndice ix, IEnumerable<SearchItem> items, Dictionary<string, int> vecesArt)
        {
            if (items == null) return;
            foreach (SearchItem si in items)
            {
                if (si == null || si.Kind != 0 || si.Albums == null || si.Albums.Count == 0 || string.IsNullOrEmpty(si.Display)) continue;
                string key = RocolaOsInfArtKey(si.Display);
                if (key.Length == 0) continue;
                InfArtista a;
                if (!ix.Artistas.TryGetValue(key, out a)) { a = new InfArtista { Nombre = si.Display, Key = key }; ix.Artistas[key] = a; }
                if (a.Discos == null) a.Discos = new List<Album>(); a.Discos.AddRange(si.Albums);
                ix.ArtistasLocales++;
                int v; if (vecesArt != null && vecesArt.TryGetValue(si.Display, out v)) a.Veces += v;
                if (string.IsNullOrEmpty(a.Genero))
                    foreach (Album al in si.Albums)
                    {
                        if (al == null || al.Tracks == null) continue;
                        string crudo;
                        foreach (Track t in al.Tracks) if (t != null && !string.IsNullOrEmpty(t.Genre)) { string g = GenreLabel(t.Genre); if (g != "Otros") { a.Genero = g; break; } }
                        if (string.IsNullOrEmpty(a.Genero)) a.Genero = RocolaOsInfGeneroXp(ix, null, null, al.Folder, al.Name, si.Display, out crudo);
                        if (!string.IsNullOrEmpty(a.Genero)) break;
                    }
                if (a.Anio <= 0 && ix.Anios != null)
                {
                    List<int> an = new List<int>();
                    foreach (Album al in si.Albums) { if (al == null || al.Tracks == null) continue; foreach (Track t in al.Tracks) { int dato; if (t != null && t.Path != null && ix.Anios.TryGetValue(t.Path, out dato)) an.Add(RocolaOsAnios.AnioDe(dato)); if (an.Count >= 12) break; } if (an.Count >= 12) break; }
                    if (an.Count > 0) { an.Sort(); a.Anio = an[an.Count / 2]; }
                }
            }
            RocolaOsInfReparte(ix, items);
        }
        // (infinito-8) LOS RECOPILATORIOS («Varios - Exitos de los 80»): cada cancion va a su artista de verdad (el del nombre del archivo o la etiqueta),
        // si ese artista ya se conoce (catalogo, tabla o un disco suyo). Solo de discos cuyo artista no conocen ni el catalogo ni la tabla: asi un
        // «Titulo - Subtitulo» en el disco de un artista no se lo quita. Los que comparten un recopilatorio (de menos de 60) se parecen un poco.
        private const float RocolaOsInfParecidoRecopila = 0.2f;
        private static void RocolaOsInfReparte(InfIndice ix, IEnumerable<SearchItem> items)
        {
            Dictionary<string, string> claves = new Dictionary<string, string>(StringComparer.Ordinal);
            HashSet<InfArtista> sinTabla = new HashSet<InfArtista>();
            List<InfArtista> delDisco = new List<InfArtista>();
            foreach (SearchItem si in items)
            {
                if (si == null || si.Kind != 0 || si.Albums == null || string.IsNullOrEmpty(si.Display)) continue;
                string key = RocolaOsInfArtKey(si.Display);
                InfArtista propio;
                if (!ix.Artistas.TryGetValue(key, out propio)) continue;
                if ((propio.Fama > 0 || propio.Conocidas != null) && !key.StartsWith("vario", StringComparison.Ordinal)) continue;
                foreach (Album d in si.Albums)
                {
                    if (d == null || d.Tracks == null || d.IsTop) continue;
                    delDisco.Clear();
                    foreach (Track t in d.Tracks)
                    {
                        if (t == null || string.IsNullOrEmpty(t.Artist) || string.IsNullOrEmpty(t.Path) || t.Artist == si.Display) continue;
                        string k;
                        if (!claves.TryGetValue(t.Artist, out k)) { k = RocolaOsInfArtKey(t.Artist); claves[t.Artist] = k; }
                        InfArtista a;
                        if (k.Length == 0 || k == key || !ix.Artistas.TryGetValue(k, out a)) continue;
                        if (a.Sueltas == null) a.Sueltas = new List<KeyValuePair<Track, Album>>();
                        a.Sueltas.Add(new KeyValuePair<Track, Album>(t, d));
                        ix.Repartidas.Add(t);
                        if (!delDisco.Contains(a)) delDisco.Add(a);
                    }
                    if (d.Tracks.Count >= 60) continue;
                    foreach (InfArtista a in delDisco)
                    {
                        if (a.Parecidos == null) { a.Parecidos = new List<KeyValuePair<string, float>>(); sinTabla.Add(a); }
                        else if (!sinTabla.Contains(a)) continue;
                        foreach (InfArtista b in delDisco)
                            if (b != a && a.Parecidos.Count < 8 && !a.Parecidos.Exists(x => x.Key == b.Key)) a.Parecidos.Add(new KeyValuePair<string, float>(b.Key, RocolaOsInfParecidoRecopila));
                    }
                }
            }
        }

        // ================================================================== la lista de gustos
        internal const string RocolaOsInfArchivoGustos = "rocola_infinito_gustos.txt", RocolaOsInfArchivoFuera = "rocola_infinito_fuera.txt";
        private static List<InfGusto> RocolaOsInfLeeGustos(string carpetaDatos, out string de)
        {
            List<InfGusto> l = new List<InfGusto>();
            de = "la de fabrica";
            string[] renglones = null;
            try
            {
                string propio = carpetaDatos != null ? Path.Combine(carpetaDatos, RocolaOsInfArchivoGustos) : null;
                if (propio != null && File.Exists(propio)) { renglones = File.ReadAllLines(propio, Encoding.UTF8); de = RocolaOsInfArchivoGustos; }
            }
            catch { renglones = null; }
            if (renglones == null)
            {
                try
                {
                    using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("infinito_gustos.tsv"))
                    using (StreamReader r = new StreamReader(s, Encoding.UTF8))
                    { List<string> t = new List<string>(); string x; while ((x = r.ReadLine()) != null) t.Add(x); renglones = t.ToArray(); }
                }
                catch { return l; }
            }
            HashSet<string> vistas = new HashSet<string>(StringComparer.Ordinal);
            foreach (string r0 in renglones)
            {
                string r = r0.TrimEnd('\r');
                if (r.Length == 0 || r[0] == '#') continue;
                string[] c = r.Split('\t');
                if (c.Length < 2 || c[0].Trim().Length == 0 || c[1].Trim().Length == 0) continue;
                InfGusto g = new InfGusto { Titulo = c[0].Trim(), Artista = c[1].Trim() };
                if (c.Length > 2) int.TryParse(c[2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out g.Seg);
                float fi;
                if (c.Length > 3 && float.TryParse(c[3].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out fi) && fi >= 0 && fi <= 1) g.Intens = fi;
                if (c.Length > 4) float.TryParse(c[4].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out g.Bpm);
                g.ArtKey = RocolaOsInfArtKey(g.Artista); g.TitKey = RocolaOsInfTitKey(g.Titulo);
                if (g.ArtKey.Length == 0 || g.TitKey.Length == 0 || !vistas.Add(g.ArtKey + "\n" + g.TitKey)) continue;
                l.Add(g);
            }
            return l;
        }

        // ================================================================== LA TABLA DE PARECIDOS (RocolaOs/Recursos/infinito_parecidos.tsv)
        // Armada el 21-12-2026 fuera de la rocola (Pruebas/RocolaOs/infinito/tabla/LEEME.md): de cada artista de los gustos del dueno y de los ~480 que mas
        // se les parecen, quienes escucha la misma gente (ListenBrainz, datos abiertos CC0: «similar-artists») y sus canciones mas conocidas con la intensidad
        // medida de su muestra publica de 30 s (el medidor de RocolaOs.InfinitoSonido.cs). Renglones: «A nombre», «P parecido peso(0-100)» y
        // «C titulo segundos intensidad puesto», los P y C del ultimo A. La rocola no pregunta nada a internet por esto.
        private static void RocolaOsInfLeeParecidos(InfIndice ix)
        {
            try
            {
                using (Stream st = Assembly.GetExecutingAssembly().GetManifestResourceStream("infinito_parecidos.tsv"))
                {
                    if (st == null) return;
                    using (StreamReader r = new StreamReader(st, Encoding.UTF8))
                    {
                        InfArtista a = null; string l;
                        List<InfArtista> losA = new List<InfArtista>(1600);   // en orden: las lineas S dicen el numero
                        // cada clave repetida se guarda UNA vez (un artista sale como parecido en muchas listas)
                        Dictionary<string, string> claves = new Dictionary<string, string>(StringComparer.Ordinal);
                        while ((l = r.ReadLine()) != null)
                        {
                            if (l.Length < 3 || l[1] != '\t') continue;
                            string[] c = l.Split('\t');
                            if (l[0] == 'S') { if (c.Length >= 5) RocolaOsInfLeeDeMas(ix, c, losA); continue; }
                            if (l[0] == 'A')
                            {
                                string key = RocolaOsInfArtKey(c[1]);
                                if (key.Length == 0) { a = null; continue; }
                                if (!ix.Artistas.TryGetValue(key, out a)) { a = new InfArtista { Nombre = c[1], Key = key }; ix.Artistas[key] = a; }
                                if (a.Parecidos == null) a.Parecidos = new List<KeyValuePair<string, float>>();
                                if (a.Conocidas == null) a.Conocidas = new List<InfPieza>();
                                losA.Add(a);
                                // (la 59, infinito-9) idioma y genero revisados (columnas 5 y 6; una tabla de antes no las trae)
                                if (c.Length >= 5 && c[4].Length == 2) a.Idioma = c[4];
                                if (c.Length >= 6 && c[5].Length > 0) { a.Genero = c[5]; a.GeneroDeTabla = true; }
                                if (c.Length >= 3 && c[2].Length > 0 && (c[2][0] == 'R' || c[2][0] == 'T' || c[2][0] == 'N')) a.Clase = c[2][0];
                                int anioT; if (c.Length >= 4 && int.TryParse(c[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out anioT) && anioT > 1900) { a.Anio = anioT; a.AnioDeTabla = true; }
                                ix.ArtistasTabla++;
                            }
                            else if (l[0] == 'P' && a != null && c.Length >= 3)
                            {
                                string k = RocolaOsInfArtKey(c[1]); int peso;
                                string ya; if (claves.TryGetValue(k, out ya)) k = ya; else claves[k] = k;
                                if (k.Length > 0 && k != a.Key && int.TryParse(c[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out peso)) a.Parecidos.Add(new KeyValuePair<string, float>(k, Math.Max(0, Math.Min(100, peso)) / 100f));
                            }
                            else if (l[0] == 'C' && a != null && c.Length >= 5)
                            {
                                string tk = RocolaOsInfTitKey(c[1]); int seg, puesto; float inten;
                                if (tk.Length == 0) continue;
                                int.TryParse(c[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out seg); int.TryParse(c[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out puesto);
                                InfPieza p = new InfPieza { Titulo = c[1], Artista = a.Nombre, ArtKey = a.Key, TitKey = tk, DurMs = seg * 1000, Rango = puesto, PorResolver = true };
                                if (float.TryParse(c[3], NumberStyles.Float, CultureInfo.InvariantCulture, out inten) && inten >= 0 && inten <= 1) { p.Intens = inten; p.Conf = 0.9f; a.IntSuma += inten; a.IntN++; }
                                a.Conocidas.Add(p);
                            }
                        }
                    }
                }
            }
            catch { }
        }
        // (la 59, infinito-12) LOS ARTISTAS DE MAS: «S nombre clase idioma i:peso,...», solo sus parecidos (i: el numero del renglon A, desde 0). No traen
        // canciones: las suyas salen de tu musica o de «lo mejor», como antes
        private static void RocolaOsInfLeeDeMas(InfIndice ix, string[] c, List<InfArtista> losA)
        {
            string key = RocolaOsInfArtKey(c[1]);
            if (key.Length == 0) return;
            InfArtista a;
            if (!ix.Artistas.TryGetValue(key, out a)) { a = new InfArtista { Nombre = c[1], Key = key }; ix.Artistas[key] = a; }
            if (a.Parecidos != null) return;   // (otro escrito igual ya estaba: manda el primero)
            if (c[2] == "R" || c[2] == "T") a.Clase = c[2][0];
            if (c[3].Length == 2) a.Idioma = c[3];
            string[] pares = c[4].Split(',');
            a.Parecidos = new List<KeyValuePair<string, float>>(pares.Length);
            foreach (string par in pares)
            {
                int dos = par.IndexOf(':'); int i, peso;
                if (dos > 0 && int.TryParse(par.AsSpan(0, dos), NumberStyles.Integer, CultureInfo.InvariantCulture, out i) && i >= 0 && i < losA.Count
                    && int.TryParse(par.AsSpan(dos + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out peso) && losA[i].Key != key)
                    a.Parecidos.Add(new KeyValuePair<string, float>(losA[i].Key, Math.Max(0, Math.Min(100, peso)) / 100f));
            }
            ix.ArtistasDeMas++;
        }
        // (al cerrar el indice) las conocidas toman el genero, el ano y el pais de su artista, y si son de la lista de gustos
        private static void RocolaOsInfCierraParecidos(InfIndice ix)
        {
            foreach (InfArtista a in ix.Artistas.Values)
            {
                if (a.Conocidas == null) continue;
                foreach (InfPieza p in a.Conocidas) { p.Genero = a.Genero; p.Anio = a.Anio; p.Pais = a.Pais; p.Gusto = ix.GustoCancion.Contains(p.Clave); }
            }
        }

        // ================================================================== el catalogo de la pared: genero, fama, pais y ano de cada artista
        // (lee los renglones «A» y «D» del catalogo ya descomprimido; los artistas con poca fama solo si son de la lista de gustos)
        private const int RocolaOsInfFamaMinima = 70000, RocolaOsInfPorGenero = 400;
        private static void RocolaOsInfLeeCatalogo(byte[] d, InfIndice ix, HashSet<string> deGustos)
        {
            if (d == null) return;
            int pos = 0, n = d.Length;
            InfArtista cur = null; List<int> anios = new List<int>(8);
            while (pos < n)
            {
                int fin = Array.IndexOf(d, (byte)'\n', pos); if (fin < 0) fin = n;
                int f = fin; if (f > pos && d[f - 1] == (byte)'\r') f--;
                if (f - pos > 2 && d[pos + 1] == (byte)'\t')
                {
                    if (d[pos] == (byte)'A')
                    {
                        RocolaOsInfCierraArtista(cur, anios);
                        cur = null; anios.Clear();
                        string[] c = Encoding.UTF8.GetString(d, pos + 2, f - pos - 2).Split('\t');
                        int fama = 0; if (c.Length > 2) int.TryParse(c[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out fama);
                        string key = c.Length > 0 ? RocolaOsInfArtKey(c[0]) : "";
                        InfArtista ya = null;
                        if (key.Length > 0 && ix.Artistas.TryGetValue(key, out ya) && ya.Fama > 0) ya = null;   // (ya lo lleno un renglon de antes: el primero es el mas famoso)
                        else if (key.Length > 0 && ya == null && (fama >= RocolaOsInfFamaMinima || deGustos.Contains(key)) && !ix.Artistas.ContainsKey(key))
                        { ya = new InfArtista { Nombre = c[0].Trim(), Key = key }; ix.Artistas[key] = ya; }
                        if (ya != null)
                        {   // (uno nuevo, o uno de la tabla de parecidos que aun no tenia sus datos)
                            cur = ya; if (!cur.GeneroDeTabla) cur.Genero = c.Length > 1 && c[1].Length > 0 ? c[1] : null; cur.Fama = Math.Max(1, fama);
                            cur.SpotifyId = c.Length > 3 && c[3].Length == 22 ? c[3] : null; cur.Pais = c.Length > 4 && c[4].Length == 2 ? c[4] : null;
                            ix.ArtistasCatalogo++;
                        }
                    }
                    else if (d[pos] == (byte)'D' && cur != null && anios.Count < 6)
                    {
                        int t1 = Array.IndexOf(d, (byte)'\t', pos + 2, f - pos - 2);
                        if (t1 > 0 && f - t1 > 4 && d[t1 + 1] >= (byte)'1' && d[t1 + 1] <= (byte)'2')
                        {
                            int a = (d[t1 + 1] - '0') * 1000 + (d[t1 + 2] - '0') * 100 + (d[t1 + 3] - '0') * 10 + (d[t1 + 4] - '0');
                            if (a >= 1900 && a <= 2100) anios.Add(a);
                        }
                    }
                }
                pos = fin + 1;
            }
            RocolaOsInfCierraArtista(cur, anios);
        }
        private static void RocolaOsInfCierraArtista(InfArtista a, List<int> anios)
        {
            if (a == null || anios.Count == 0 || a.AnioDeTabla) return;
            anios.Sort(); a.Anio = anios[anios.Count / 2];
        }

        // ================================================================== armar el indice (en el hilo del infinito)
        // (la tabla de parecidos, si se quiere, se lee ANTES del catalogo: RocolaOsInfLeeParecidos; asi sus artistas toman su genero, su ano y su pais de el)
        private static void RocolaOsInfCierraIndice(InfIndice ix, List<InfGusto> gustos)
        {
            ix.Gustos.AddRange(gustos);
            foreach (InfGusto g in gustos)
            {
                ix.GustoCancion.Add(g.ArtKey + "\n" + g.TitKey);
                InfArtista a;
                if (!ix.Artistas.TryGetValue(g.ArtKey, out a)) { a = new InfArtista { Nombre = g.Artista, Key = g.ArtKey }; ix.Artistas[g.ArtKey] = a; }
                a.Gustos++;
                if (g.Intens >= 0) { ix.GustoIntens[g.ArtKey + "\n" + g.TitKey] = g.Intens; a.IntSuma += g.Intens; a.IntN++; }
            }
            foreach (InfArtista a in ix.Artistas.Values)
            {
                RocolaOsInfPonIdioma(a);
                if ((a.Discos != null || a.Sueltas != null) && !ix.ConMusica.Contains(a)) ix.ConMusica.Add(a);
                if (string.IsNullOrEmpty(a.Genero) || a.Genero == "Otros") continue;
                List<InfArtista> l;
                if (!ix.PorGenero.TryGetValue(a.Genero, out l)) { l = new List<InfArtista>(); ix.PorGenero[a.Genero] = l; }
                l.Add(a);
            }
            foreach (KeyValuePair<string, List<InfArtista>> kv in ix.PorGenero)
            {
                kv.Value.Sort((x, y) => RocolaOsInfConocido(y).CompareTo(RocolaOsInfConocido(x)));
                if (kv.Value.Count > RocolaOsInfPorGenero) kv.Value.RemoveRange(RocolaOsInfPorGenero, kv.Value.Count - RocolaOsInfPorGenero);
            }
            RocolaOsInfCierraParecidos(ix);
        }
        // (la 59, infinito-9) el idioma manda sobre el pais del catalogo: Selena o Romeo Santos son de Estados Unidos y cantan en espanol. El pais solo se
        // usa para el parecido por idioma, asi que basta corregirlo
        private static void RocolaOsInfPonIdioma(InfArtista a)
        {
            if (a.Idioma == null) return;
            bool hispano = a.Pais != null && RocolaOsInfHispanos.Contains(a.Pais);
            if (a.Idioma == "es") { if (!hispano) a.Pais = "MX"; }
            else if (a.Pais == null || hispano) a.Pais = "US";
        }
        // si lo puesto a mano es casi todo de un idioma (8 de cada 10), lo del otro pesa un poco menos
        private const double RocolaOsInfOtroIdioma = 0.9;
        private static int RocolaOsInfIdiomaPuesto(List<InfSemilla> sem)
        {
            double es = 0, no = 0;
            foreach (InfSemilla s in sem) if (s.Manual && s.P.Pais != null) { if (RocolaOsInfHispanos.Contains(s.P.Pais)) es += s.Peso; else no += s.Peso; }
            if (es + no <= 0) return 0;
            return es >= 0.8 * (es + no) ? 1 : no >= 0.8 * (es + no) ? -1 : 0;
        }
        // lo conocido de un artista (0 a 1): su fama en el catalogo y lo que ha sonado en la rocola
        private static double RocolaOsInfConocido(InfArtista a)
        {
            double f = Math.Min(1.0, a.Fama / 150000.0);
            double v = a.Veces > 0 ? Math.Min(1.0, Math.Log(1 + a.Veces, 2) / 7.0) : 0;
            return Math.Max(f, v);
        }

        // las canciones de tu musica de un artista (una vez por sesion del indice): las de su lista de gustos, los exitos (salen en varios discos) y lo mas sonado
        private static void RocolaOsInfArmaLocales(InfIndice ix, InfArtista a)
        {
            if (a.Locales != null) return;
            List<InfPieza> l = new List<InfPieza>();
            a.Locales = l;
            if (a.Discos == null && a.Sueltas == null) return;
            // (infinito-b6) de cada titulo, la mejor copia: sin marcas (vivo, karaoke, instrumental, remix...) antes que con ellas, y a igualdad la del disco
            // sin marcas; las demas cuentan como «exito» y por sus veces. Si solo la hay instrumental o de karaoke, no se pone.
            Dictionary<string, InfCopia> copias = new Dictionary<string, InfCopia>(StringComparer.Ordinal);
            if (a.Discos != null)
                foreach (Album d in a.Discos)
                {
                    if (d == null || d.Tracks == null || d.IsTop) continue;
                    int delDisco = RocolaOsInfPesoMarcas(d.Name) / 10;
                    foreach (Track t in d.Tracks) if (!ix.Repartidas.Contains(t)) RocolaOsInfCopiaDe(ix, copias, t, d, delDisco);
                }
            if (a.Sueltas != null)
                foreach (KeyValuePair<Track, Album> s in a.Sueltas) RocolaOsInfCopiaDe(ix, copias, s.Key, s.Value, RocolaOsInfPesoMarcas(s.Value.Name) / 10);
            Dictionary<string, InfPieza> porTitulo = new Dictionary<string, InfPieza>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, InfCopia> kv in copias)
            {
                InfCopia c = kv.Value;
                if (c.Peso >= RocolaOsInfSoloAcompa) continue;
                Track t = c.T; Album d = c.D; string tk = kv.Key;
                InfPieza p = new InfPieza { Titulo = RocolaOsInfTituloVisible(t.Title), Artista = t.Artist ?? a.Nombre, ArtKey = a.Key, TitKey = tk, Disco = d.Name ?? "", GeneroCrudo = t.Genre ?? "", Ruta = t.Path, T = t, D = d, Hit = c.Hit, Veces = c.Veces };
                string crudo, xp = RocolaOsInfGeneroXp(ix, t.Path, t.Genre, d.Folder, d.Name, ix.Repartidas.Contains(t) ? t.Artist : d.Artist, out crudo);
                if (crudo.Length > 0) p.GeneroCrudo = crudo;
                p.Genero = !string.IsNullOrEmpty(t.Genre) && GenreLabel(t.Genre) != "Otros" || RocolaOsInfGeneroManda(xp) ? xp : a.Genero ?? xp;
                int dato;
                p.Anio = ix.Anios != null && ix.Anios.TryGetValue(t.Path, out dato) ? RocolaOsAnios.AnioDe(dato) : 0;
                if (p.Anio <= 0) p.Anio = a.Anio;
                p.Pais = a.Pais;
                p.Gusto = ix.GustoCancion.Contains(p.Clave);
                RocolaOsInfSonido ms;
                if (RocolaOsInfSonidoDe(t.Path, out ms) && ms.Vale) { p.Intens = ms.Intensidad; p.Conf = 1; a.IntSuma += ms.Intensidad; a.IntN++; p.DurMs = (int)(ms.Segundos * 1000); }
                porTitulo[tk] = p;
            }
            // sus mas conocidas (la tabla de parecidos): las que estan en tu musica toman su puesto y, si no se han medido, su intensidad
            if (a.Conocidas != null)
                foreach (InfPieza c in a.Conocidas)
                {
                    InfPieza p;
                    if (!porTitulo.TryGetValue(c.TitKey, out p)) continue;
                    if (p.Rango < 0 || c.Rango < p.Rango) p.Rango = c.Rango;
                    if (p.Conf < 0.8f && c.Intens >= 0) { p.Intens = c.Intens; p.Conf = 0.8f; }
                }
            foreach (InfPieza p in porTitulo.Values) l.Add(p);
            // los mejores primero: sus mas conocidas, los exitos (salen en varios discos) y lo mas sonado (asi se toman las primeras 8)
            l.Sort((x, y) => RocolaOsInfLocalOrden(y).CompareTo(RocolaOsInfLocalOrden(x)));
            // (solo se usan las primeras 8 -RocolaOsInfPorArtista- y, de las demas, las navidenas de la lista: el resto no se guarda. Con 118 mil canciones y una
            // noche larga eran hasta ~118 mil piezas de 224 bytes vivas)
            if (l.Count > RocolaOsInfPorArtista)
            {
                int queda = RocolaOsInfPorArtista;
                for (int i = queda; i < l.Count; i++) if (RocolaOsInfNavidenasTit.Contains(l[i].TitKey)) l[queda++] = l[i];
                l.RemoveRange(queda, l.Count - queda); l.TrimExcess();
            }
        }
        private static readonly HashSet<string> RocolaOsInfNavidenasTit = RocolaOsInfTitulosNavidenos();
        private static HashSet<string> RocolaOsInfTitulosNavidenos() { HashSet<string> h = new HashSet<string>(StringComparer.Ordinal); for (int i = 0; i < RocolaOsInfNavidenasSi.GetLength(0); i++) h.Add(RocolaOsInfTitKey(RocolaOsInfNavidenasSi[i, 0])); return h; }
        private sealed class InfCopia { internal Track T; internal Album D; internal int Peso, Veces; internal bool Hit; }
        private const int RocolaOsInfSoloAcompa = 1000;   // (instrumental o karaoke: el peso desde el que no se pone)
        private static int RocolaOsInfPesoMarcas(string texto)
        {
            string m = RocolaOsCalidad.MarcasDe(texto);
            if (m.Length == 0) return 0;
            int n = 1; foreach (char ch in m) if (ch == ',') n++;
            return n * 10 + (m.Contains("instrumental") || m.Contains("karaoke") ? RocolaOsInfSoloAcompa : 0);
        }
        private static void RocolaOsInfCopiaDe(InfIndice ix, Dictionary<string, InfCopia> copias, Track t, Album d, int delDisco)
        {
            if (t == null || string.IsNullOrEmpty(t.Path) || RocolaOsSpotify.EsUriDeCancion(t.Path)) return;
            string tk = RocolaOsInfTitKey(t.Title);
            if (tk.Length == 0) return;
            int peso = RocolaOsInfPesoMarcas(t.Title) + delDisco, v = 0;
            if (ix.Veces != null) ix.Veces.TryGetValue(t.Path, out v);
            InfCopia c;
            if (!copias.TryGetValue(tk, out c)) { copias[tk] = new InfCopia { T = t, D = d, Peso = peso, Veces = v }; return; }
            c.Hit = true; c.Veces = Math.Max(c.Veces, v);
            if (peso < c.Peso) { c.T = t; c.D = d; c.Peso = peso; }
        }
        private static double RocolaOsInfLocalOrden(InfPieza p) { return (p.Rango >= 0 ? 4 - p.Rango * 0.25 : 0) + (p.Hit ? 2 : 0) + Math.Min(2.0, Math.Log(1 + p.Veces, 2) / 3.0); }

        // «lo mejor de ARTISTA» de Spotify a candidatas (solo las de ese artista, sin repetir ediciones, con su puesto)
        private static List<InfPieza> RocolaOsInfDeSpotify(InfArtista a, List<RocolaOsSpotifyCatalogoCancion> canciones, InfIndice ix)
        {
            List<InfPieza> l = new List<InfPieza>();
            HashSet<string> vistas = new HashSet<string>(StringComparer.Ordinal);
            if (canciones == null) return l;
            foreach (RocolaOsSpotifyCatalogoCancion c in canciones)
            {
                if (c == null || string.IsNullOrEmpty(c.Uri) || RocolaOsInfArtKey(c.Artista) != a.Key) continue;
                string tk = RocolaOsInfTitKey(c.Titulo);
                if (tk.Length == 0 || !vistas.Add(tk)) continue;
                InfPieza p = new InfPieza { Titulo = c.Titulo ?? "", Artista = c.Artista ?? a.Nombre, ArtKey = a.Key, TitKey = tk, Disco = c.Disco ?? "", Uri = c.Uri, DiscoUri = c.DiscoUri,
                    PortadaUrl = c.PortadaUrl, DurMs = c.DuracionMs, Explicita = c.Explicita, Rango = l.Count, Genero = a.Genero, Anio = a.Anio, Pais = a.Pais };
                p.Gusto = ix.GustoCancion.Contains(p.Clave);
                l.Add(p);
                if (l.Count >= 10) break;
            }
            return l;
        }

        // ================================================================== ELEGIR (puro: el indice, el pedido y el azar)
        private const int RocolaOsInfArtistasMax = 45, RocolaOsInfPorArtista = 8, RocolaOsInfTopAzar = 8;
        private const int RocolaOsInfMaxMs = 8 * 60 * 1000;
        // (1:30; las pruebas con la rocola entera, que usan tonos de 25 s, la bajan con ROCOLA_INF_MIN_SEG)
        private static readonly int RocolaOsInfMinMs = RocolaOsInfMinSeg() * 1000;
        private static int RocolaOsInfMinSeg() { int s; return int.TryParse(Environment.GetEnvironmentVariable("ROCOLA_INF_MIN_SEG"), NumberStyles.Integer, CultureInfo.InvariantCulture, out s) && s >= 0 ? s : 90; }
        private const double RocolaOsInfNavidadPega = 0.36;
        private static InfEleccion RocolaOsInfElige(InfIndice ix, InfPedido ped, Random rnd, HashSet<string> noEstan)
        {
            InfEleccion r = new InfEleccion();
            // 1. LA SEMILLA, completada con lo que dice el indice (genero, ano y pais del artista); sin nada, los gustos
            List<InfSemilla> sem = new List<InfSemilla>();
            foreach (InfSemilla s in ped.Semillas) { RocolaOsInfCompleta(ix, s.P); sem.Add(s); }
            if (ped.Ambiente != null) RocolaOsInfSiembraAmbiente(ix, ped.Ambiente, sem, rnd);
            // SIN NADA QUE SEGUIR (recien prendida y con la fila vacia): lo que mas suena en esta rocola (sin lo regional); y si tampoco hay, la lista de arranque
            if (sem.Count == 0)
            {
                List<InfArtista> mas = new List<InfArtista>();
                foreach (InfArtista a in ix.ConMusica)
                    if (a.Veces > 0 && (!string.IsNullOrEmpty(a.Genero) || a.Clase != 0) && !ix.Fuera.Contains(a.Key) && !RocolaOsInfFueraGenero(a.Genero) && !RocolaOsInfEsRegional(new InfPieza { ArtKey = a.Key, Genero = a.Genero }, a)) mas.Add(a);
                mas.Sort((x, y) => y.Veces.CompareTo(x.Veces));
                if (mas.Count > 30) mas.RemoveRange(30, mas.Count - 30);
                for (int i = 0; i < 8 && mas.Count >= 3; i++)
                {
                    InfArtista a = mas[rnd.Next(mas.Count)];
                    RocolaOsInfArmaLocales(ix, a);
                    if (a.Locales.Count == 0) continue;
                    sem.Add(new InfSemilla { P = a.Locales[0], Peso = 1, Manual = false });
                }
                if (sem.Count > 0) r.Por = "sin nada que seguir: lo que mas suena aqui";
            }
            if (sem.Count == 0)
                for (int i = 0; i < 10 && ix.Gustos.Count > 0; i++)
                {
                    InfGusto g = ix.Gustos[rnd.Next(ix.Gustos.Count)];
                    InfPieza p = new InfPieza { Titulo = g.Titulo, Artista = g.Artista, ArtKey = g.ArtKey, TitKey = g.TitKey };
                    RocolaOsInfCompleta(ix, p);
                    sem.Add(new InfSemilla { P = p, Peso = 1, Manual = false });
                }
            if (sem.Count == 0) { r.Por = "sin semilla ni gustos"; return r; }
            // lo regional viejito solo si lo puesto a mano trae regional (una de cada cinco o mas)
            double wMan = 0, wReg = 0;
            foreach (InfSemilla s in sem) if (s.Manual) { wMan += s.Peso; InfArtista sa; ix.Artistas.TryGetValue(s.P.ArtKey, out sa); if (RocolaOsInfEsRegional(s.P, sa)) wReg += s.Peso; }
            bool regionalVale = wMan > 0 && wReg / wMan >= 0.2;
            int idiomaPuesto = RocolaOsInfIdiomaPuesto(sem);
            // 2. EL ANCLA: una semilla al azar segun su peso (asi se respeta la mezcla)
            double total = 0; foreach (InfSemilla s in sem) total += s.Peso;
            double t = rnd.NextDouble() * total; InfSemilla ancla = sem[sem.Count - 1];
            foreach (InfSemilla s in sem) { t -= s.Peso; if (t <= 0) { ancla = s; break; } }
            // 3. LOS ARTISTAS CANDIDATOS: los de la semilla, los de sus gustos y los mas conocidos de los generos que suenan
            Dictionary<string, InfArtista> arts = new Dictionary<string, InfArtista>(StringComparer.Ordinal);
            HashSet<string> ultimos = new HashSet<string>(ped.UltimosArtistas, StringComparer.Ordinal);
            foreach (InfSemilla s in sem)
            {
                InfArtista a; if (!ix.Artistas.TryGetValue(s.P.ArtKey, out a)) continue;
                arts[a.Key] = a;
                // los que escucha la misma gente (la tabla de parecidos): los 14 primeros de cada artista de la semilla
                if (a.Parecidos != null)
                {
                    int k = 0;
                    foreach (KeyValuePair<string, float> kv in a.Parecidos)
                    {
                        InfArtista b; if (k++ >= 14 || !ix.Artistas.TryGetValue(kv.Key, out b)) continue;
                        arts[b.Key] = b;
                        // (infinito-1) de lo puesto a mano, tambien los parecidos de los parecidos: hay de donde escoger en una noche larga
                        if (s.Manual && b.Parecidos != null) { int j = 0; foreach (KeyValuePair<string, float> k2 in b.Parecidos) { InfArtista c; if (j++ < 6 && ix.Artistas.TryGetValue(k2.Key, out c)) arts[c.Key] = c; } }
                    }
                }
            }
            Dictionary<string, double> generos = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (InfSemilla s in sem) if (!string.IsNullOrEmpty(s.P.Genero)) { double v; generos.TryGetValue(s.P.Genero, out v); generos[s.P.Genero] = v + s.Peso + (ReferenceEquals(s, ancla) ? total : 0); }
            List<KeyValuePair<string, double>> gl = new List<KeyValuePair<string, double>>(generos);
            gl.Sort((x, y) => y.Value.CompareTo(x.Value));
            List<int> aniosSem = new List<int>(); foreach (InfSemilla s in sem) if (s.P.Anio > 0) aniosSem.Add(s.P.Anio);
            aniosSem.Sort(); int anioMedio = aniosSem.Count > 0 ? aniosSem[aniosSem.Count / 2] : 0;
            for (int gi = 0; gi < gl.Count && gi < 3; gi++)
            {
                List<InfArtista> l; if (!ix.PorGenero.TryGetValue(gl[gi].Key, out l)) continue;
                int tomados = 0;
                foreach (InfArtista a in l)
                {
                    if (tomados >= 40) break;
                    if (anioMedio > 0 && a.Anio > 0 && Math.Abs(a.Anio - anioMedio) > 14) continue;
                    arts[a.Key] = a; tomados++;
                }
            }
            // los puntos de cada artista (como si fuera una cancion suya)
            List<InfArtista> lista = new List<InfArtista>();
            foreach (InfArtista a in arts.Values)
            {
                if (ultimos.Contains(a.Key) || ix.Fuera.Contains(a.Key) || ped.Rechazados.Contains(a.Key)) continue;
                InfPieza como = new InfPieza { ArtKey = a.Key, Genero = a.Genero, Anio = a.Anio, Pais = a.Pais };
                if (RocolaOsInfFueraGenero(a.Genero)) continue;
                // (la 59, «que se adapte a todo»: la lista del dueno ya no da puntos; manda lo que suena, lo que se le parece y lo conocido)
                a.PArtista = 0.50 * RocolaOsInfSim(ix, como, ancla.P) + 0.30 * RocolaOsInfPerfil(ix, como, sem) + 0.20 * RocolaOsInfConocido(a) - RocolaOsInfCansa(ped, a.Key);
                lista.Add(a);
            }
            lista.Sort((x, y) => y.PArtista.CompareTo(x.PArtista));
            if (lista.Count > RocolaOsInfArtistasMax) lista.RemoveRange(RocolaOsInfArtistasMax, lista.Count - RocolaOsInfArtistasMax);
            // 4. LAS CANCIONES de esos artistas
            List<InfPieza> cands = new List<InfPieza>();
            foreach (InfArtista a in lista)
            {
                RocolaOsInfArmaLocales(ix, a);
                int k = 0;
                HashSet<string> tits = new HashSet<string>(StringComparer.Ordinal);
                foreach (InfPieza p in a.Locales) { if (k++ >= RocolaOsInfPorArtista) break; cands.Add(p); tits.Add(p.TitKey); }
                if (ped.SpotifyOk)
                {
                    if (a.DeSpotify != null) { int j = 0; foreach (InfPieza p in a.DeSpotify) { if (j++ >= RocolaOsInfPorArtista) break; if (tits.Add(p.TitKey)) cands.Add(p); } }
                    // sus mas conocidas, de la tabla (ya con su intensidad): se buscan en Spotify solo si se eligen
                    if (a.Conocidas != null) { int j = 0; foreach (InfPieza p in a.Conocidas) { if (j++ >= RocolaOsInfPorArtista) break; if ((noEstan == null || !noEstan.Contains(p.Clave)) && RocolaOsInfSeBusca(ped, p.Clave) && tits.Add(p.TitKey)) cands.Add(p); } }
                    else if (a.DeSpotify == null && !a.SpotifyPedido && a.Locales.Count < 3) r.Pedir.Add(a);
                    // las de su lista de gustos que no estan ni en tu musica ni en su «lo mejor»: se buscan solo si se eligen
                    if (a.Gustos > 0)
                        foreach (InfGusto g in ix.Gustos)
                            if (g.ArtKey == a.Key && !tits.Contains(g.TitKey) && (noEstan == null || !noEstan.Contains(g.ArtKey + "\n" + g.TitKey)) && RocolaOsInfSeBusca(ped, g.ArtKey + "\n" + g.TitKey))
                            { tits.Add(g.TitKey); cands.Add(new InfPieza { Titulo = g.Titulo, Artista = g.Artista, ArtKey = g.ArtKey, TitKey = g.TitKey, Genero = a.Genero, Anio = a.Anio, Pais = a.Pais, DurMs = g.Seg * 1000, Gusto = true, PorResolver = true }); }
                }
            }
            // 5. LAS NAVIDENAS: solo cuando toca (y entonces solo ellas)
            // (si toca navidena y no hay ninguna que poner -sin Spotify y sin ninguna en tu musica, o ya sonaron-, va una normal: lo encontro la prueba
            // con la rocola entera, que se quedaba callada a la quinta cancion)
            List<InfPieza> normales = cands; bool navidad = false;
            if (ped.TocaNavidad)
            {
                List<InfPieza> nav = RocolaOsInfNavidenas(ix, ped, noEstan);
                if (nav.Count > 0) { cands = nav; navidad = true; r.Por = "navidena"; } else ped.TocaNavidad = false;
            }
            double objetivo = RocolaOsInfObjetivo(ix, sem, ped);
            r.Objetivo = objetivo;
            if (ped.Animo == 3 && ped.Semillas.Count > 0) { InfPieza u = ped.Semillas[0].P; RocolaOsInfPonIntensidad(ix, u); if (u.Conf >= 0.45f) ped.IntensAhora = u.Intens; }
            // 6. LOS FILTROS Y LOS PUNTOS (si nada encaja, otra vuelta con artistas de tu musica al azar: la rocola nunca se queda callada)
            List<InfPieza> buenas = new List<InfPieza>();
            // (el dueno: «no se calla solo». Vuelta 1: artistas de tu musica al azar. Vuelta 2: se repite lo de hace mas de 3 h. Vuelta 3: se perdona
            // tambien lo de las 3 horas y lo que se salto. Vuelta 4: y lo de los ultimos 3 artistas; solo no repite la ultima. Lo prohibido -corridos y
            // banda modernos, karaoke...- no se perdona nunca.)
            for (int vuelta = navidad ? -1 : 0; vuelta < 5 && buenas.Count == 0; vuelta++)
            {
            if (vuelta == 0 && navidad) { ped.TocaNavidad = false; cands = normales; r.Por = ""; }
            int perdon = vuelta < 2 ? 0 : vuelta - 1;
            if (vuelta >= 1)
            {
                List<InfPieza> azar = new List<InfPieza>();
                for (int i = 0; i < 150 && i < ix.ConMusica.Count * 2; i++)
                {
                    InfArtista a = ix.ConMusica[vuelta >= 3 && ix.ConMusica.Count <= 75 ? i % ix.ConMusica.Count : rnd.Next(ix.ConMusica.Count)];   // (con poca musica, todos: al azar podia faltar justo el que se podia poner)
                    if (ix.Fuera.Contains(a.Key) || (perdon < 3 && ultimos.Contains(a.Key)) || (perdon < 2 && ped.Rechazados.Contains(a.Key))) continue;
                    RocolaOsInfArmaLocales(ix, a);
                    for (int j = 0; j < a.Locales.Count && j < (vuelta == 1 ? 3 : 8); j++) azar.Add(a.Locales[j]);
                }
                cands = azar;
                if (vuelta == 2) cands.InsertRange(0, normales);   // (primero lo parecido, aunque sonara hace mas de 3 h)
                if (vuelta >= 3 && ix.ConMusica.Count == 0) break;
                r.Por = vuelta == 1 ? "al azar de tu musica (nada mas encajaba)" : vuelta == 2 ? "repite algo de hace mas de 3 h (no hay mas que poner)" : "de tu musica, aunque ya sono hace poco (no hay mas que poner)";
            }
            foreach (InfPieza p in cands)
            {
                InfArtista a; ix.Artistas.TryGetValue(p.ArtKey, out a);
                if (!RocolaOsInfVale(p, a, ped, regionalVale, sem, perdon)) continue;
                double famaC = p.Rango >= 0 ? 1.0 - p.Rango / 12.0 : 0;
                if (p.Hit) famaC = Math.Max(famaC, 0.8);
                if (p.Veces > 0) famaC = Math.Max(famaC, Math.Min(1.0, Math.Log(1 + p.Veces, 2) / 5.0));
                double fama = 0.6 * famaC + 0.4 * (a != null ? RocolaOsInfConocido(a) : 0.3);
                p.PAncla = RocolaOsInfSim(ix, p, ancla.P); p.PPerfil = RocolaOsInfPerfil(ix, p, sem); p.PGusto = 0; p.PFama = fama;
                // (la navidena, solo si pega con lo que suena: «Do They Know It's Christmas?» en medio de una tanda de rancheras no; se intenta en la siguiente)
                if (vuelta == -1 && !ped.NavidadForzada && 0.5 * (p.PAncla + p.PPerfil) < RocolaOsInfNavidadPega) continue;
                // LA INTENSIDAD: lo cerca que queda de lo que va sonando (a 0,45 de distancia ya no se parece); lo poco seguro tira a neutro
                RocolaOsInfPonIntensidad(ix, p);
                p.Objetivo = (float)objetivo;
                if (objetivo >= 0) { double cerca = 1 - Math.Min(1.0, Math.Abs(p.Intens - objetivo) / 0.45); p.PInt = p.Conf * cerca + (1 - p.Conf) * 0.6; } else p.PInt = 0.6;
                p.Puntos = 0.38 * p.PAncla + 0.22 * p.PPerfil + 0.20 * p.PInt + 0.16 * fama + 0.04 * rnd.NextDouble();
                if (p.PorResolver) p.Puntos -= 0.03;   // (cuesta una busqueda)
                if (idiomaPuesto != 0 && p.Pais != null && RocolaOsInfHispanos.Contains(p.Pais) != (idiomaPuesto > 0)) p.Puntos *= RocolaOsInfOtroIdioma;
                if (ped.Prisa) p.Puntos += p.Ruta != null ? 0.1 : p.PorResolver ? -0.3 : 0;
                p.Puntos -= RocolaOsInfCansa(ped, p.ArtKey);   // (infinito-2: cada vez que ya salio su artista)
                // (animo Fiesta: sin brincos de una a la siguiente)
                if (ped.Animo == 3 && ped.IntensAhora >= 0 && p.Conf >= 0.45f && Math.Abs(p.Intens - ped.IntensAhora) > 0.30) p.Puntos -= 0.15;
                // (ya no queda nada sin repetir en 12 h: entra la que sono hace mas)
                if (vuelta >= 2) { long hace; if (ped.Edad.TryGetValue(p.Clave, out hace) || (p.Ruta != null && ped.Edad.TryGetValue(p.Ruta, out hace)) || (p.Uri != null && ped.Edad.TryGetValue(p.Uri, out hace))) p.Puntos = hace / 1000.0; else p.Puntos += 1e6; }
                // (24-12-2026) el artista que el dueno acaba de saltar, al final de todos: con poca musica, sus canciones sin tocar ganaban y volvia enseguida
                if (vuelta >= 3 && !ped.Rechazados.Contains(p.ArtKey)) p.Puntos += 1e7;
                if (!buenas.Contains(p)) buenas.Add(p);
            }
            }
            r.Candidatas = buenas.Count;
            if (buenas.Count == 0) { r.Por = (r.Por.Length > 0 ? r.Por + ", " : "") + "nada encaja"; return r; }
            buenas.Sort((x, y) => y.Puntos.CompareTo(x.Puntos));
            for (int i = 0; i < buenas.Count && i < 16; i++) if (buenas[i].Ruta != null && buenas[i].Conf < 0.99f) r.Medir.Add(buenas[i]);
            int n = Math.Min(RocolaOsInfTopAzar, buenas.Count);
            double suma = 0; double[] w = new double[n];
            if (buenas[0].Puntos > 2) n = 1;   // (repetir: la mas vieja, sin azar)
            for (int i = 0; i < n; i++) { w[i] = Math.Pow(Math.Max(0.01, buenas[i].Puntos), 4); suma += w[i]; }
            double z = rnd.NextDouble() * suma; int elegida = n - 1;
            for (int i = 0; i < n; i++) { z -= w[i]; if (z <= 0) { elegida = i; break; } }
            r.Pieza = buenas[elegida];
            r.Pieza.Ancla = r.Por.Length == 0 ? ancla.P.Titulo : ""; r.Pieza.AnclaManual = ancla.Manual;
            if (r.Por.Length == 0) r.Por = "parecida a «" + ancla.P.Titulo + "» de " + ancla.P.Artista;
            return r;
        }
        // (infinito-2) lo que le cuesta a un artista cada vez que ya salio en la noche
        private const double RocolaOsInfCansancio = 0.035;
        private const int RocolaOsInfVecesMax = 5;   // (desde la quinta le cuesta mucho mas: otro antes que el)
        private static double RocolaOsInfCansa(InfPedido ped, string artKey) { int n; return ped.VecesNoche.TryGetValue(artKey, out n) ? RocolaOsInfCansancio * n + (n >= RocolaOsInfVecesMax ? 0.15 : 0) : 0; }
        private static bool RocolaOsInfFueraGenero(string g) { return g != null && Array.IndexOf(RocolaOsInfGenerosFuera, g) >= 0; }
        // (la 59, bug infinito-3) una «por buscar» solo entra si se puede preguntar a Spotify ahora, o si ya se busco antes (no gasta peticion)
        private static bool RocolaOsInfSeBusca(InfPedido ped, string clave) { return ped.BuscarOk || (ped.Sabidas != null && ped.Sabidas.ContainsKey(clave)); }
        // (la 59, bug infinito-3) LO QUE CONTESTO LA BUSQUEDA de una «por buscar» (1 encontrada, 0 Spotify contesto y no la tiene, -1 no se pudo preguntar:
        // sin cupo en la hora, frenado, sin red, sin respuesta en 8 s o con error). Solo con 0 se tacha para la sesion; con -1 ya no se busca nada en este
        // pedido (gana lo de tu musica y lo ya sabido) y la siguiente vez se vuelve a intentar. Antes las tres se tachaban para toda la noche y, si las 8
        // mejores eran por buscar, el infinito se quedaba sin que poner. true = la elegida ya tiene su cancion de Spotify.
        private static bool RocolaOsInfTrasBuscar(InfPieza p, int estado, HashSet<string> noEstan, InfPedido ped)
        {
            if (estado > 0) return true;
            if (estado == 0) noEstan.Add(p.Clave); else if (estado == -2) ped.Recientes.Add(p.Clave); else ped.BuscarOk = false;   // (-2: ya sono; en este pedido otra)
            return false;
        }
        // (la 65) quien canta una de un recopilatorio («Varios»): lo leido de su etiqueta si ya se sabe (como «Esta no»), si no lo que diga; null si no es de un recopilatorio
        private static string RocolaOsInfCanta(InfPieza p)
        {
            if (!RocolaOsD59b.Generico(p.ArtKey)) return null;
            string k = RocolaOsInfArtKey(RocolaOsD59b.SinPista(RocolaOsD59b.De(p.Ruta) ?? p.Artista));
            return k.Length > 0 ? k : null;
        }
        // ¿puede sonar? (lo que NUNCA)
        // perdon: 0 nada; 1 se repite lo de hace mas de 3 horas; 2 tambien lo de las 3 horas (menos las 2 ultimas y lo que espera en la fila); 3 tambien
        // lo de los ultimos 3 artistas
        private static bool RocolaOsInfVale(InfPieza p, InfArtista a, InfPedido ped, bool regionalVale, List<InfSemilla> sem, int perdon = 0)
        {
            if (p.ArtKey.Length == 0 || p.TitKey.Length == 0) return false;
            if (ped.Prohibidos.Count > 0 && (ped.Prohibidos.Contains(p.ArtKey) || ped.Prohibidos.Contains(p.Clave) || ped.Prohibidos.Contains(RocolaOsInfCanta(p)))) return false;
            HashSet<string> rec = perdon == 0 ? ped.Recientes : perdon == 1 ? ped.Recientes3 : ped.MuyRecientes;
            if (rec.Contains(p.Clave) || (p.Ruta != null && rec.Contains(p.Ruta)) || (p.Uri != null && rec.Contains(p.Uri))) return false;
            if (perdon < 3) foreach (string u in ped.UltimosArtistas) if (u == p.ArtKey) return false;
            if (RocolaOsInfFueraGenero(p.Genero) || RocolaOsInfTiene(p.Titulo, new[] { "karaoke" }) || RocolaOsInfTiene(p.Disco, new[] { "karaoke" })) return false;
            if (p.DurMs > 0 && (p.DurMs < RocolaOsInfMinMs || p.DurMs > RocolaOsInfMaxMs)) return false;
            if (p.Uri != null && p.Explicita != 0 && RocolaOsSpotifyExplicitas.Encendida) return false;
            if (RocolaOsInfEsNavidena(p) != ped.TocaNavidad) return false;
            if (RocolaOsInfEsModerno(p, a)) return false;
            if (RocolaOsInfEsRegional(p, a))
            {
                if (!regionalVale) return false;
                // (de Spotify, solo los que la tabla conoce como regionales: la etiqueta «Regional» del catalogo sola no basta; lo de tu musica si)
                if (p.Ruta == null && (a == null || a.Clase != 'R')) return false;
                bool deSemilla = false; foreach (InfSemilla s in sem) if (s.Manual && s.P.ArtKey == p.ArtKey) deSemilla = true;
                int anio = p.Anio > 0 ? p.Anio : (a != null ? a.Anio : 0);
                if (anio <= 0 || (!deSemilla && anio > 2005)) return false;   // (viejito: hasta 2005; sin ano no se sabe si es de ahora: ni la de quien puso un cliente)
            }
            return true;
        }
        // la semilla con lo que sabe el indice (genero, ano y pais de su artista si no los trae)
        private static void RocolaOsInfCompleta(InfIndice ix, InfPieza p)
        {
            InfArtista a; if (!ix.Artistas.TryGetValue(p.ArtKey, out a)) a = null;
            if (p.Ruta != null && string.IsNullOrEmpty(p.GeneroCrudo))
            {   // (una de tu musica que sono antes de saberse su etiqueta)
                string carpeta = Path.GetDirectoryName(p.Ruta), crudo, xp = RocolaOsInfGeneroXp(ix, p.Ruta, null, carpeta, Path.GetFileName(carpeta ?? ""), p.Artista, out crudo);
                if (crudo.Length > 0) p.GeneroCrudo = crudo;
                if (RocolaOsInfGeneroManda(xp)) p.Genero = xp; else if (string.IsNullOrEmpty(p.Genero)) p.Genero = a != null && a.Genero != null ? a.Genero : xp;
            }
            if ((string.IsNullOrEmpty(p.Genero) || p.Genero == "Otros") && a != null) p.Genero = a.Genero;
            if (p.Anio <= 0 && a != null) p.Anio = a.Anio;
            if (p.Pais == null && a != null) p.Pais = a.Pais;
        }
        // las navidenas que si: las de la lista fija que haya en tu musica o en «lo mejor» de su artista ya sabido; si no, por buscar en Spotify
        private static List<InfPieza> RocolaOsInfNavidenas(InfIndice ix, InfPedido ped, HashSet<string> noEstan)
        {
            List<InfPieza> l = new List<InfPieza>();
            for (int i = 0; i < RocolaOsInfNavidenasSi.GetLength(0); i++)
            {
                string tit = RocolaOsInfNavidenasSi[i, 0], art = RocolaOsInfNavidenasSi[i, 1];
                string ak = RocolaOsInfArtKey(art), tk = RocolaOsInfTitKey(tit);
                InfArtista a; ix.Artistas.TryGetValue(ak, out a);
                InfPieza hallada = null;
                if (a != null)
                {
                    RocolaOsInfArmaLocales(ix, a);
                    foreach (InfPieza p in a.Locales) if (p.TitKey == tk) { hallada = p; break; }
                    if (hallada == null && ped.SpotifyOk && a.DeSpotify != null) foreach (InfPieza p in a.DeSpotify) if (p.TitKey == tk) { hallada = p; break; }
                }
                if (hallada == null && ped.SpotifyOk && (noEstan == null || !noEstan.Contains(ak + "\n" + tk)) && RocolaOsInfSeBusca(ped, ak + "\n" + tk))
                    hallada = new InfPieza { Titulo = tit, Artista = art, ArtKey = ak, TitKey = tk, Genero = a != null ? a.Genero : null, Anio = a != null ? a.Anio : 0, Pais = a != null ? a.Pais : null, PorResolver = true };
                if (hallada == null) continue;
                hallada.Navidena = true;
                if (hallada.Genero == "Navidad") hallada.Genero = a != null ? a.Genero : null;
                l.Add(hallada);
            }
            return l;
        }
    }
}
