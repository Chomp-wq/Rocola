// LA PARED CON EL CATALOGO (fase 11, grupo pared-generos; FASE11_pared-generos.md). Peticion del dueno del 14-11-2026 («que cada letra
// tuviera 500 paginas juntando mi musica local y la de Spotify [...] poniendo los artistas y discos mas populares») CON SU DECISION DEL
// 20-11-2026, que manda sobre el orden por genero de antes: «ya no se ordenara por genero, creo que seria malo cambiar la distribucion actual
// a la que la gente ya esta acostumbrada, mejor ahora cada disco tendra al lado la pastilla que diga de que genero es como un dato extra [...]
// se mostraran discos de Spotify siguiendo la coherencia que ya hay, y priorizando a los mejores artistas». Una parte de Form1.
//
// CON EL MODO SPOTIFY ENCENDIDO, LA LLAVE DE LA API Y EL CATALOGO PRESENTE (RocolaOs.ParedGenerosCatalogo.cs), cada letra (# y de la A a la Z)
// junta los discos de XP y los del catalogo EN EL ORDEN DE XP (Form1.Biblioteca.cs, BuildLibrary: por artista y luego por disco, con
// string.Compare(..., OrdinalIgnoreCase)), INTERCALADOS:
//   - tus discos entran todos y en el orden de XP (la lista de XP es la de siempre: solo se le meten discos en medio);
//   - del catalogo, hasta llenar 500 paginas (18 discos cada una, 9 000 por letra contando los tuyos), los primeros DEL ARCHIVO: el archivo va
//     del artista mas famoso al menos famoso, asi que si no caben todos entran primero los de los artistas mas famosos;
//   - un artista del catalogo con el mismo nombre que uno tuyo (sin acentos ni mayusculas: MotorBusqueda.Normaliza, la de XP) va con el tuyo
//     (se ordena con tu nombre), y un disco del catalogo que ya tienes (mismo nombre de disco, sin acentos ni mayusculas) no se repite;
//   - a igualdad de artista y disco, lo tuyo antes.
// La lista de una letra se arma en un hilo (nunca en la pantalla) y entra de una pieza; la eleccion se queda en el mismo disco.
// En la memoria, solo las listas de la letra que se mira y de 3 mas (las de al lado y la ultima).
//
// LA PASTILLA DEL GENERO EN CADA CASILLA (el dato extra): la de XP (la de HorneaGenero/ColorDeEtiqueta: relleno tenue del color del genero,
// borde fino, texto aclarado), horneada DENTRO del mapa de la casilla (como el palomito de XP: no cuesta nada por cuadro), abajo a la
// izquierda de la portada. En tus discos, el genero que XP ya sabe de ellos (GeneroDeCancion: la tabla de discos, la de artistas, lo que dice
// el nombre); si no lo sabe («Otros»), sin pastilla. En los del catalogo, el de tus discos de ese artista si lo tienes, si no el del catalogo.
// Ganchos g91 (la clave de la casilla), g92 (la casilla por procesador) y g94-g98 (la casilla de la tarjeta).
//
// SIN EL MODO O SIN CATALOGO, la pared de XP tal cual, sin pastillas (cada gancho devuelve lo de XP; ningun hilo ni archivo).
// La pared NO pregunta nada a la API de Spotify: solo al abrir un disco del catalogo (1 peticion con su id; sin id, 1 busqueda y el disco).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using SkiaSharp;
using Rocola.Nativo;

namespace Rocola
{
    public partial class Form1
    {
        internal const string RocolaOsPgFuncion = "pared";
        // (27-11-2026, el dueno: «500 paginas por letra en la pared de discos se me hace algo excesivo, y apuesto a que las caratulas me
        // llenarian el disco» y «Que yo pueda elegir en la configuracion cuantas paginas por letra, hasta un tope de mil»): 100 paginas por
        // letra de fabrica (unos 48 000 discos del catalogo como mucho en las 27 letras, ~700 MB de portadas, dentro del paquete: al instante y
        // sin seguir llenando el disco); pared_paginas= en rocola_os.txt (de 10 a 1000; Ctrl+F3 -> Spotify la cambia) se relee cada
        // minuto y vale al rearmar las letras. Mas paginas = mas portadas de fondo (cerca de 15 KB cada una).
        internal const int RocolaOsPgPaginasFabrica = 100, RocolaOsPgPaginasMin = 10, RocolaOsPgPaginasTope = 1000;
        private static int rocolaOsPgPaginas, rocolaOsPgPaginasLeidoMs;
        internal static int RocolaOsPgPaginasMax
        {
            get
            {
                int ahora = Environment.TickCount;
                if (rocolaOsPgPaginas > 0 && unchecked(ahora - rocolaOsPgPaginasLeidoMs) < 2000) return rocolaOsPgPaginas;   // (revision 27-11: antes 60 s; leer un ajuste es una busqueda en un diccionario)
                int v = RocolaOsPgPaginasFabrica;
                try { string a = RocolaOs.Ajuste("pared_paginas"); int x; if (a != null && int.TryParse(a.Trim(), System.Globalization.NumberStyles.Integer, CultureInfo.InvariantCulture, out x)) v = Math.Max(RocolaOsPgPaginasMin, Math.Min(RocolaOsPgPaginasTope, x)); } catch { }
                rocolaOsPgPaginas = v; rocolaOsPgPaginasLeidoMs = ahora; return v;
            }
        }
        private const int RocolaOsPgListasEnMemoria = 4;
        // (revision 27-11-2026) cuantas portadas que faltan se le dan al relleno por cada vez que se arma una letra (en el orden del archivo); ROCOLA_PARED_FALTAN en las pruebas
        private static readonly int RocolaOsPgFaltanMax = RocolaOsPgFaltanLee();
        private static int RocolaOsPgFaltanLee()
        {
            string s = null; int v;
            try { s = Environment.GetEnvironmentVariable("ROCOLA_PARED_FALTAN"); } catch { }
            return !string.IsNullOrEmpty(s) && int.TryParse(s, System.Globalization.NumberStyles.Integer, CultureInfo.InvariantCulture, out v) && v > 0 ? v : 400;
        }
        private const string RocolaOsPgCarpeta = RocolaOsSpotifyCarpeta + "catalogo:";

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraParedGeneros()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsPgFuncion,
                Que = "las letras con el catalogo (solo con el modo Spotify): los discos de Spotify intercalados en el orden de XP, hasta 100 paginas por letra (pared_paginas=, de 10 a 1000), y la pastilla del genero en cada disco",
                // ENCENDIDA DE FABRICA otra vez (27-11-2026): el dueno la apago el 22-11 («cargan muy lento las caratulas») y la devuelve («voy a
                // regresar la pared de discos de spotify la proxima semana») con lo que pidio: sin bandas sonoras, videojuegos y cosas asi, sin
                // repetir lo que ya tiene y con las portadas a la mano (RocolaOs.ParedExclusiones.cs, RocolaOs.ParedNombres.cs, RocolaOs.ParedPortadas.cs).
                // pared=0 en rocola_os.txt la vuelve a apagar.
                DeFabrica = true,
                // (27-11-2026) la clave que Ctrl+F3 -> Spotify cambia (RocolaOs.UnicaSpotify.cs; sin declararla PonAjuste la rechaza): la lectura es RocolaOsPgPaginasMax
                Claves = new RocolaOsClave[] { RocolaOsClave.Entero("pared_paginas", 100, 10, 1000, true, "paginas por letra de la pared con el catalogo (10 a 1000)") },
                Arranca = f => f.RocolaOsPgArranca(),
                Latido = f => f.RocolaOsPgLatido(),
                Vivo = (f, sb) => f.RocolaOsPgVivo(sb),
            });
        }

        // UNA LETRA YA ARMADA (inmutable salvo al esconder un disco: entonces se cambia entera)
        private sealed class RocolaOsPgLetra
        {
            internal char Letra;
            internal List<Album> Lista;
            internal string[] Generos;                                  // la pastilla de cada casilla (null: sin pastilla)
            internal Dictionary<Album, string> Pastillas;               // lo mismo por disco (solo los que llevan): lo pregunta la casilla
            internal Dictionary<Album, RocolaOsPgDisco> Catalogo;       // las del catalogo
            internal int Locales, DelCatalogo;
            internal int OcultosN;                                      // (27-11-2026) cuantos discos escondidos habia al armarla: si luego se escondio otro, esta ya no vale
            internal int Excluidos, SinPortada;                         // (27-11-2026) los del catalogo que no entraron: marcados (bandas sonoras...) y sin la portada a la mano
            internal List<string> Faltan;                               // (27-11-2026) los mbid de esos ultimos, en el orden del archivo: el relleno los baja de fondo
            internal long Ms;
            internal RocolaOsPgCatalogo De;
            internal List<Album> AlbumsDeXp;
            internal int GenSig;                                        // lo que XP sabia de los generos al armarla (RocolaOsPgGenSig)
            internal long Mano;                                         // (2-12-2026) y las portadas a la mano al armarla (RocolaOsPgPortadas.ManoSig): si solo cambia esto, no se rearma mientras alguien elige
            internal int Paginas;                                       // (revision 27-11-2026) pared_paginas con que se armo: si cambia, se rearma sin esperar
            // (4-12-2026, encargo P) ARMADA SIN LEER EL CATALOGO: la letra no tenia ninguna portada del catalogo a la mano y se pasaba deprisa de letra (lo que se ve es lo
            // mismo: tus discos con su pastilla). Cuando la letra se queda quieta se pide el armado entero, solo para darle al relleno lo que falta (FaltanPedido)
            internal bool Ligera, FaltanPedido, SoloFaltan;
        }
        // lo que la pantalla le da al hilo que arma (una copia: el hilo no toca nada de XP)
        private sealed class RocolaOsPgEncargo
        {
            internal char Letra;
            internal RocolaOsPgCatalogo Cat;
            internal List<Album> Locales;
            internal string[] GenerosLocales;                           // el genero de XP de cada uno (null: XP no lo sabe)
            internal HashSet<string> Ocultos;
            internal List<Album> AlbumsDeXp;
            internal string Volcado;
            internal int Numero, GenSig, Paginas;
            internal long Mano;
            internal RocolaOsPgLetra Previa;                            // (revision) la de antes de esta letra: sus discos del catalogo se reusan
            // (4-12-2026, encargo P) UI -> el hilo: Cancelado = ya no hace falta (se dejo la letra atras o se pidio otro); Urgente = la letra que se mira (va primero y,
            // si no tiene portadas a la mano, se arma sin leer el catalogo); SoloFaltan = el armado entero solo para el relleno (no se instala si no trae discos del catalogo)
            internal volatile bool Cancelado;
            internal volatile bool Urgente;
            internal bool SoloFaltan;
        }

        private RocolaOsPgCatalogo rocolaOsPgCat;
        private List<RocolaOsPgLetra> rocolaOsPgListas;                   // la mas reciente al final
        private Dictionary<char, int> rocolaOsPgPedidas;                  // letra -> el numero del pedido en camino (el ultimo vale)
        private int rocolaOsPgPedidoN;
        private HashSet<string> rocolaOsPgOcultos;
        // (2-12-2026) UN DISCO QUE SPOTIFY NO TIENE SE RECUERDA 30 DIAS: antes se escondia solo la sesion y cada dia, al volver a salir en la pared, gastaba
        // 1 o 2 peticiones de la cuota (la busqueda y el disco) y la paciencia del cliente. Se guarda solo su clave (el mbid del catalogo o su
        // nombre normalizado: nada de Spotify) y la fecha, en rocola_pared_sin_spotify.txt de los datos
        internal const string ArchivoOcultos = "rocola_pared_sin_spotify.txt";
        internal const long OcultosDiasSeg = 30L * 24 * 3600;
        private Dictionary<string, long> rocolaOsPgOcultosFecha = new Dictionary<string, long>(StringComparer.Ordinal);
        private void RocolaOsPgCargaOcultos()
        {
            try
            {
                string[] ls = RocolaOsLeeLineas(RocolaOs.Datos(ArchivoOcultos));
                if (ls == null) return;
                long ahora = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                int n = 0;
                foreach (string l in ls)
                {
                    if (string.IsNullOrEmpty(l) || l[0] == '#') continue;
                    string[] c = l.Split('\t'); long t;
                    if (c.Length < 2 || c[0].Length == 0 || !long.TryParse(c[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out t)) continue;
                    if (t > ahora) t = ahora;   // (una fecha del futuro, el reloj mal puesto una vez: cuenta desde hoy)
                    if (ahora - t >= OcultosDiasSeg) continue;
                    rocolaOsPgOcultosFecha[c[0]] = t; rocolaOsPgOcultos.Add(c[0]); n++;
                }
                if (n > 0) RocolaOs.Apunta("pared_generos", n.ToString(CultureInfo.InvariantCulture) + " discos del catalogo que Spotify no tiene (de sesiones de antes) no se ensenan ni se vuelven a buscar");
            }
            catch (Exception ex) { RocolaOs.Falla("pared_generos", "al leer " + ArchivoOcultos, ex); }
        }
        private void RocolaOsPgGuardaOcultos()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.Append("# clave del disco del catalogo que Spotify no tiene\tfecha (unix); se olvida a los 30 dias\n");
                foreach (KeyValuePair<string, long> kv in rocolaOsPgOcultosFecha)
                    if (kv.Key.IndexOf('\t') < 0 && kv.Key.IndexOf('\n') < 0) sb.Append(kv.Key).Append('\t').Append(kv.Value.ToString(CultureInfo.InvariantCulture)).Append('\n');
                RocolaOsEscribeSeguro(RocolaOs.Datos(ArchivoOcultos), sb.ToString());
            }
            catch (Exception ex) { RocolaOs.Falla("pared_generos", "al guardar " + ArchivoOcultos, ex); }
        }
        private Dictionary<string, List<Album>> rocolaOsPgEsperan;        // mbid -> los discos que esperan su portada
        // (rapido-spotify) los de las paginas de al lado que se bajan por adelantado: mbid -> los discos y la pagina (con su letra) donde estan
        private Dictionary<string, List<KeyValuePair<Album, int>>> rocolaOsPgEsperanVecinas;
        private int rocolaOsPgVecinasPagina = -1;
        private char rocolaOsPgVecinasLetra;
        private HashSet<Album> rocolaOsPgAbriendo;
        private List<Album> rocolaOsPgAlbumsXp;                           // la biblioteca de XP con que se armaron (otra tras re-escanear)
        private char rocolaOsPgUltimaLetra;
        // (4-12-2026, encargo P) PASAR DEPRISA DE LETRA: cuando se llego a la letra que se mira, si ya se pidieron sus vecinas y lo que se armo y aun esta en camino
        private long rocolaOsPgLetraDesde;
        private bool rocolaOsPgVecinasPedidas = true;
        private Dictionary<char, RocolaOsPgEncargo> rocolaOsPgEnCamino;   // letra -> el encargo en camino (para cancelarlo)
        internal const int RocolaOsPgQuietaLetraMs = 300;                 // la letra se da por quieta a los 300 ms (como el asentamiento de las portadas)
        private string rocolaOsPgUltimaPagina;
        private bool rocolaOsPgArrancada, rocolaOsPgHayLlave, rocolaOsPgDescargando;
        private bool rocolaOsPgMideVivo;                                  // (pruebas, ROCOLA_PARED_VIVO=1: cada segundo se mide lo que SE QUEDA en la memoria tras recoger la basura, no el monton con ella)
        private long rocolaOsPgVivoMax;
        private bool rocolaOsPgSinPastillas;                              // (pruebas, ROCOLA_PARED_SIN_PASTILLAS=1: la misma pared sin pastillas, para comparar)
        private bool rocolaOsPgMideCuadros;                               // (pruebas, ROCOLA_PARED_MIDE=1 con el modo puesto: los cuadros tambien cuentan como cambio, cada 2 s)
        private bool rocolaOsPgSoloMide;                                  // (pruebas, ROCOLA_PARED_MIDE=1 con el modo apagado: solo se miden los cuadros)
        // LO QUE PREGUNTAN LAS CASILLAS (solo la pantalla): las letras armadas que valen ahora (null sin el modo, sin la llave o sin catalogo)
        private static RocolaOsPgLetra[] rocolaOsPgVistaYa; private static int rocolaOsPgVistaVer;   // (la 65, J-2) su numero sube en cada cambio: la clave guardada en cada disco compara el NUMERO (con la lista misma, cada disco tuyo dejaba vivas letras ya soltadas)
        private static RocolaOsPgLetra[] rocolaOsPgVista { get { return rocolaOsPgVistaYa; } set { rocolaOsPgVistaYa = value; rocolaOsPgVistaVer++; } }
        // lo que se mide (para el estado y las pruebas)
        private long rocolaOsPgExcluidos, rocolaOsPgSinMano;
        private long rocolaOsPgArmadas, rocolaOsPgArmadasMsMax, rocolaOsPgCambios, rocolaOsPgCambiosPagina, rocolaOsPgMemMax, rocolaOsPgGcMax;
        private long rocolaOsPgUltimoCuadro, rocolaOsPgUltimoCambio;
        private int rocolaOsPgCuadrosQuieta;   // (rapido-spotify) cuadros pintados desde que cambio la pagina (la pagina quieta: el adelanto)
        private int[] rocolaOsPgCuadros, rocolaOsPgCuadrosHojeo;
        private long rocolaOsPgApiAlEmpezar = -1;
        private static long rocolaOsPgHorneadas;                          // casillas horneadas con pastilla (estado)
        private static readonly System.Collections.Concurrent.ConcurrentQueue<Action> rocolaOsPgListos = new System.Collections.Concurrent.ConcurrentQueue<Action>();

        // ---------- si va ----------
        // (con la llave de la API: decision del dueno del 15-11-2026, «encendido sin llaves la rocola debe quedar como XP en lo que se ve y
        // suena»; sin ella tampoco se podria abrir un disco del catalogo)
        private bool RocolaOsPgVa { get { return rocolaOsPgCat != null && rocolaOsPgHayLlave && RocolaOs.Activo && RocolaOs.Encendida(RocolaOsPgFuncion) && RocolaOsSpotifyCatalogoVa; } }
        private static bool RocolaOsPgLetraSuya(char c) { return c == '#' || (c >= 'A' && c <= 'Z'); }

        private void RocolaOsPgArranca()
        {
            // (pruebas) ROCOLA_NOMBRES_PRUEBA=ARCHIVO: el parecido de nombres y las marcas de lo que no va en la pared, caso por caso (RocolaOs.ParedNombres.cs)
            try { string np = Environment.GetEnvironmentVariable("ROCOLA_NOMBRES_PRUEBA"); if (!string.IsNullOrEmpty(np)) RocolaOsPgNombres.Prueba(np); } catch { }
            // solo con el modo Spotify: sin el, ni hilos ni archivos
            if (!RocolaOs.Encendida("spotify"))
            {
                RocolaOs.Apunta("pared_generos", "el modo Spotify esta apagado: la pared es la de XP");
                string mide = null;
                try { mide = Environment.GetEnvironmentVariable("ROCOLA_PARED_MIDE"); } catch { }
                if (mide == "1") { rocolaOsPgSoloMide = true; rocolaOsPgCuadros = new int[1001]; rocolaOsPgCuadrosHojeo = new int[1001]; }
                return;
            }
            rocolaOsPgArrancada = true;
            rocolaOsPgInicioMs = Environment.TickCount64;
            try { string pp = Environment.GetEnvironmentVariable("ROCOLA_PARED_PAGINAS_PRUEBA"); if (!string.IsNullOrEmpty(pp)) rocolaOsPgPruebaPaginas = pp; } catch { }
            rocolaOsPgListas = new List<RocolaOsPgLetra>();
            rocolaOsPgPedidas = new Dictionary<char, int>();
            rocolaOsPgEnCamino = new Dictionary<char, RocolaOsPgEncargo>();
            rocolaOsPgOcultos = new HashSet<string>(StringComparer.Ordinal);
            RocolaOsPgCargaOcultos();   // (2-12-2026) los que Spotify no tiene, de las sesiones de antes (30 dias)
            rocolaOsPgEsperan = new Dictionary<string, List<Album>>(StringComparer.OrdinalIgnoreCase);
            rocolaOsPgEsperanVecinas = new Dictionary<string, List<KeyValuePair<Album, int>>>(StringComparer.OrdinalIgnoreCase);
            rocolaOsPgAbriendo = new HashSet<Album>();
            rocolaOsPgCuadros = new int[1001]; rocolaOsPgCuadrosHojeo = new int[1001];
            try { rocolaOsPgSinPastillas = Environment.GetEnvironmentVariable("ROCOLA_PARED_SIN_PASTILLAS") == "1"; rocolaOsPgMideVivo = Environment.GetEnvironmentVariable("ROCOLA_PARED_VIVO") == "1"; rocolaOsPgMideCuadros = Environment.GetEnvironmentVariable("ROCOLA_PARED_MIDE") == "1"; } catch { }
            RocolaOs.Apunta("pared_generos", "encendida: el catalogo en " + RocolaOsPgDescarga.Carpeta + " (de " + RocolaOsPgDescarga.Url + "), en cuanto haya la llave de la API");
        }

        // EL LATIDO (1 s, en la pantalla): el catalogo nuevo, lo armado que no pudo encargarse, las casillas y el estado
        private int rocolaOsPgLatidos;
        private string rocolaOsPgPruebaPaginas; private long rocolaOsPgInicioMs;
        private void RocolaOsPgLatido()
        {
            if (!rocolaOsPgArrancada && !rocolaOsPgSoloMide) return;
            // (30-11-2026, rendimiento) la memoria se mira cada 10 s (antes cada segundo: dos llamadas al sistema en el hilo de la pantalla)
            if (rocolaOsPgLatidos % 10 == 0)
            {
                long mem = RocolaOsLecturaBarata.WorkingSet(), gc = GC.GetTotalMemory(false);
                if (mem > rocolaOsPgMemMax) rocolaOsPgMemMax = mem;
                if (gc > rocolaOsPgGcMax) rocolaOsPgGcMax = gc;
            }
            if (rocolaOsPgMideVivo) { long vivo = GC.GetTotalMemory(true); if (vivo > rocolaOsPgVivoMax) rocolaOsPgVivoMax = vivo; }   // (solo pruebas: lo que no es basura; sin esto el monton fluctua con cuando corre el recolector)
            if (rocolaOsPgSoloMide) { if (++rocolaOsPgLatidos % 2 == 0) RocolaOsPgEscribeEstado(); return; }   // (30-11-2026, rendimiento: RocolaOsPgEscribeEstado solo escribe si el texto cambio)
            // (pruebas) ROCOLA_PARED_PAGINAS_PRUEBA=SEGUNDOS:N: a esos segundos de abrir, pared_paginas=N como lo cambiaria la hoja Spotify (PonAjuste)
            if (rocolaOsPgPruebaPaginas != null)
            {
                string[] pp = rocolaOsPgPruebaPaginas.Split(':'); int seg;
                if (pp.Length == 2 && int.TryParse(pp[0], System.Globalization.NumberStyles.Integer, CultureInfo.InvariantCulture, out seg) && Environment.TickCount64 - rocolaOsPgInicioMs >= seg * 1000L) { rocolaOsPgPruebaPaginas = null; RocolaOs.PonAjuste("pared_paginas", pp[1]); }
            }
            // LA LLAVE DE LA API (el archivo se lee como mucho cada 5 s): sin ella, ni se baja el catalogo ni hay pared con el catalogo
            long m0 = RocolaOsPgMide.ParteEmpieza();
            bool llave = RocolaOsSpotifyCatalogoApi.HayLlave;
            if (llave && !rocolaOsPgDescargando)
            {
                rocolaOsPgDescargando = true;
                RocolaOsPgDescarga.Arranca();
                RocolaOsPgPortadas.Arranca(RocolaOsPgDescarga.Carpeta);
            }
            if (llave != rocolaOsPgHayLlave)
            {
                rocolaOsPgHayLlave = llave;
                if (rocolaOsPgCat != null && letterBar != null && !libBuilding)
                {
                    RecalculaLetras();
                    if (llave && RocolaOsPgLetraSuya(currentLetter)) RocolaOsPgPideConVecinas(currentLetter);
                }
            }
            RocolaOsPgMide.ParteAcaba("latido_llave", m0);
            if (!RocolaOsPgVa && rocolaOsPgListas.Count > 0) RocolaOsPgSuelta();   // (revision) sin la llave, «spotify apagar», la funcion apagada
            Action a;
            long mp = RocolaOsPgMide.ParteEmpieza();
            while (rocolaOsPgListos.TryDequeue(out a)) a();
            RocolaOsPgMide.ParteAcaba("latido_listos", mp); mp = RocolaOsPgMide.ParteEmpieza();
            RocolaOsPgCatalogo c = RocolaOsPgDescarga.Actual;
            if (c != null && !ReferenceEquals(c, rocolaOsPgCat)) RocolaOsPgLlegoCatalogo(c);
            RocolaOsPgMide.ParteAcaba("latido_catalogo", mp); mp = RocolaOsPgMide.ParteEmpieza();
            RocolaOsPgPublica();   // («spotify apagar», la llave quitada...: las casillas sin pastilla al momento)
            RocolaOsPgMide.ParteAcaba("latido_publica", mp); mp = RocolaOsPgMide.ParteEmpieza();
            if (RocolaOsPgVa && RocolaOsPgLetraSuya(currentLetter)) { RocolaOsPgRearmaSiCambioPaginas(); RocolaOsPgVecinasSiQuieta(); }   // (revision 27-11-2026; 4-12-2026, encargo P: las vecinas de una letra quieta)
            RocolaOsPgMide.ParteAcaba("latido_rearma_vecinas", mp); mp = RocolaOsPgMide.ParteEmpieza();
            if (++rocolaOsPgLatidos % 2 == 0) RocolaOsPgEscribeEstado();
            RocolaOsPgMide.ParteAcaba("latido_estado", mp);
        }
        // (revision 27-11-2026) pared_paginas cambiada (Ctrl+F3 -> Spotify) mientras se mira una letra quieta: nadie pide la lista (g90), asi que el latido
        // rearma la que se mira con las paginas nuevas; las demas en memoria, cuando se visiten
        private void RocolaOsPgRearmaSiCambioPaginas()
        {
            RocolaOsPgLetra m = RocolaOsPgMirada();
            if (m != null && m.Paginas != RocolaOsPgPaginasMax && !rocolaOsPgPedidas.ContainsKey(currentLetter)) RocolaOsPgPide(currentLetter, true);
        }

        private void RocolaOsPgLlegoCatalogo(RocolaOsPgCatalogo c)
        {
            bool primero = rocolaOsPgCat == null;
            rocolaOsPgCat = c;
            if (primero) rocolaOsInfIxVer = int.MinValue;   // (la 68) publicada antes, el infinito pudo armar su indice sin catalogo: se rehace en el siguiente pedido
            RocolaOsPgSueltaLetras();   // (30-11-2026, rendimiento) lo leido de las letras del catalogo de antes ya no sirve
            RocolaOsPgOlvidaPedidas();   // (las de un catalogo de antes se siguen viendo hasta que llegue la nueva de cada una: de una pieza)
            if (rocolaOsPgApiAlEmpezar < 0) rocolaOsPgApiAlEmpezar = RocolaOsSpotifyCatalogoApi.Peticiones;
            if (!RocolaOsPgVa) return;
            if (letterBar != null && !libBuilding) RecalculaLetras();   // las letras que solo trae el catalogo
            if (primero) RocolaOsArr68PrimeraLetra();   // (la 68) la biblioteca pudo llegar antes que el catalogo
            if (RocolaOsPgLetraSuya(currentLetter)) RocolaOsPgPideConVecinas(currentLetter);
            if (!primero) RocolaOs.Apunta("pared_generos", "catalogo nuevo: las letras se arman otra vez");
        }

        // el genero de XP de un disco tuyo (lo que ya sabe: GeneroDeCancion), o null si no lo sabe; se toma cada vez que se arma su letra
        private string RocolaOsPgGeneroLocal(Album a)
        {
            string g = GeneroDeCancion(null, a);
            return string.IsNullOrEmpty(g) || g == "Otros" ? null : g;
        }

        // ================================================================= g90: la lista de la letra ===================================
        // g90 (Form1.Biblioteca.cs, CurrentList: «return list;»): LA LISTA DE UNA LETRA. Sin el modo o sin catalogo, la de XP. Con ellos, la
        // armada (si ya esta) o la de XP mientras se arma.
        private List<Album> RocolaOsParedGenerosLista(List<Album> xp)
        {
            if (!RocolaOsPgMide.Activa) return RocolaOsParedGenerosListaSin(xp);
            long m0 = RocolaOsPgMide.Empieza();
            try { return RocolaOsParedGenerosListaSin(xp); } finally { RocolaOsPgMide.Acaba(m0); }
        }
        // (solo con ROCOLA_PARED_MIDE_CPU=1) lo que ensena la pagina despues de RefreshAlbums: la letra armada o la de XP
        private void RocolaOsPgMideMostro()
        {
            RocolaOsPgLetra m = rocolaOsPgArrancada && RocolaOsPgVa ? RocolaOsPgMirada() : null;
            List<Album> xp = null;
            if (m == null && byLetter != null) byLetter.TryGetValue(currentLetter, out xp);
            RocolaOsPgMide.Mostro(m != null ? (object)m.Lista : xp, m != null);
        }
        private List<Album> RocolaOsParedGenerosListaSin(List<Album> xp)
        {
            if (!rocolaOsPgArrancada || !RocolaOsPgLetraSuya(currentLetter) || !RocolaOsPgVa) return xp;
            if (!ReferenceEquals(albums, rocolaOsPgAlbumsXp)) { rocolaOsPgListas.Clear(); RocolaOsPgOlvidaPedidas(); rocolaOsPgAlbumsXp = albums; RocolaOsPgPublica(); }
            char l = currentLetter;
            // (4-12-2026, encargo P) al llegar a otra letra solo se pide ESA (y lo de las que se dejaron atras se cancela); las vecinas, cuando la letra lleva 300 ms quieta
            if (l != rocolaOsPgUltimaLetra) { rocolaOsPgUltimaLetra = l; RocolaOsPgLlegoALaLetra(l); }
            else RocolaOsPgVecinasSiQuieta();
            RocolaOsPgLetra e = RocolaOsPgEnMemoria(l);
            if (e != null)
            {
                if (!ReferenceEquals(e.De, rocolaOsPgCat)) RocolaOsPgPide(l);   // (de un catalogo de antes: se ve hasta que llegue la nueva)
                else if ((e.GenSig != RocolaOsPgGenSig() || e.Mano != RocolaOsPgPortadas.ManoSig)
                    && (e.Paginas != RocolaOsPgPaginasMax || Environment.TickCount64 - rocolaOsPgRearmada >= 30000)
                    // (2-12-2026) si lo unico que cambio son portadas nuevas a la mano (el relleno trae 4 por segundo mientras baja el paquete), entran
                    // discos del catalogo en medio de la lista y la pagina se corre bajo los dedos de quien elige: se espera a que nadie elija. Los
                    // cambios de pared_paginas y de lo que XP sabe de los generos (pastillas) siguen como antes
                    && (e.Paginas != RocolaOsPgPaginasMax || e.GenSig != RocolaOsPgGenSig() || !RocolaOsCieloEligiendo()))
                {
                    // (revision) XP aprendio generos despues de armarla (el paseo de fondo): otra vez, para que las pastillas digan lo de ahora;
                    // como mucho cada 30 s. El orden no cambia (no depende del genero) y los discos del catalogo se reusan: la eleccion no salta.
                    // (revision 27-11-2026) un cambio de pared_paginas (Ctrl+F3 -> Spotify) no espera esos 30 s
                    rocolaOsPgRearmada = Environment.TickCount64;
                    RocolaOsPgPide(l, true);
                }
                return e.Lista;
            }
            RocolaOsPgPide(l);
            return xp;
        }
        private RocolaOsPgLetra RocolaOsPgEnMemoria(char l)
        {
            List<RocolaOsPgLetra> ls = rocolaOsPgListas;
            for (int i = ls.Count - 1; i >= 0; i--)
                if (ls[i].Letra == l)
                {
                    RocolaOsPgLetra e = ls[i];
                    if (i != ls.Count - 1) { ls.RemoveAt(i); ls.Add(e); }
                    return e;
                }
            return null;
        }
        private RocolaOsPgLetra RocolaOsPgMirada()
        {
            if (rocolaOsPgListas == null || !RocolaOsPgLetraSuya(currentLetter)) return null;
            for (int i = rocolaOsPgListas.Count - 1; i >= 0; i--) if (rocolaOsPgListas[i].Letra == currentLetter) return rocolaOsPgListas[i];
            return null;
        }
        // la letra y sus vecinas (las de REGRESAR+izq/der y las de pasar de la ultima pagina): asi casi nunca se ve la de XP mientras se arma
        // (4-12-2026, encargo P) las vecinas SOLO cuando la letra lleva quieta RocolaOsPgQuietaLetraMs: pasando deprisa de letra (REGRESAR+DERECHA cada
        // 150 ms) cada letra nueva pedia ella y sus dos vecinas (3 armados de 1 800 discos que el siguiente cambio dejaba sin uso, y todos en el mismo hilo)
        private void RocolaOsPgPideConVecinas(char l)
        {
            RocolaOsPgPide(l);
            rocolaOsPgVecinasPedidas = false;
            RocolaOsPgVecinasSiQuieta();
        }
        // las dos letras de al lado de la que se mira (con discos de la pared; '\0' si no hay)
        private void RocolaOsPgVecinasDe(char l, out char antes, out char despues)
        {
            antes = despues = '\0';
            string orden = LetrasOrden;
            int i = orden.IndexOf(l);
            if (i < 0) return;
            for (int dir = 1; dir >= -1; dir -= 2)
                for (int k = 1; k < orden.Length; k++)
                {
                    char c = orden[((i + dir * k) % orden.Length + orden.Length) % orden.Length];
                    if (letterAvailable == null || !letterAvailable.Contains(c)) continue;
                    if (RocolaOsPgLetraSuya(c) && c != l) { if (dir > 0) despues = c; else antes = c; }
                    break;
                }
        }
        // se llego a la letra l (g90): ella primero (y si no tiene ninguna portada a la mano, armada sin leer el catalogo: RocolaOsPgArma); lo pedido de letras
        // que ya no son ni ella ni sus vecinas se cancela
        private void RocolaOsPgLlegoALaLetra(char l)
        {
            rocolaOsPgLetraDesde = Environment.TickCount64;
            char antes, despues; RocolaOsPgVecinasDe(l, out antes, out despues);
            RocolaOsPgCancelaLejanas(l, antes, despues);
            RocolaOsPgEncarga(l, false, true, false);
            rocolaOsPgVecinasPedidas = false;
            RocolaOsPgVecinasSiQuieta();
        }
        // con la letra quieta (lo llaman g90 y el latido): sus vecinas y, si se armo ligera, el armado entero para el relleno de portadas
        private void RocolaOsPgVecinasSiQuieta()
        {
            if (rocolaOsPgCat == null || rocolaOsPgPedidas == null || !RocolaOsPgLetraSuya(currentLetter)) return;
            if (Environment.TickCount64 - rocolaOsPgLetraDesde < RocolaOsPgQuietaLetraMs) return;
            if (!rocolaOsPgVecinasPedidas)
            {
                rocolaOsPgVecinasPedidas = true;
                char antes, despues; RocolaOsPgVecinasDe(currentLetter, out antes, out despues);
                if (despues != '\0') RocolaOsPgPide(despues);
                if (antes != '\0') RocolaOsPgPide(antes);
            }
            RocolaOsPgLetra m = RocolaOsPgMirada();
            if (m != null && m.Ligera && !m.FaltanPedido && !rocolaOsPgPedidas.ContainsKey(currentLetter) && ReferenceEquals(m.De, rocolaOsPgCat) && RocolaOsPgVa)
            {
                m.FaltanPedido = true;
                RocolaOsPgEncarga(currentLetter, false, false, true);
            }
        }
        // lo pedido de las letras que no son l, ni su anterior ni su siguiente ya no hace falta: el hilo lo salta (o lo deja a medias)
        private void RocolaOsPgCancelaLejanas(char l, char antes, char despues)
        {
            if (rocolaOsPgEnCamino == null || rocolaOsPgEnCamino.Count == 0) return;
            List<char> fuera = null;
            foreach (KeyValuePair<char, RocolaOsPgEncargo> kv in rocolaOsPgEnCamino)
                if (kv.Key != l && kv.Key != antes && kv.Key != despues)
                {
                    kv.Value.Cancelado = true; (fuera ?? (fuera = new List<char>())).Add(kv.Key);
                    // (revision de la sesion) si lo cancelado era el armado entero para el relleno, la letra ligera lo vuelve a pedir cuando se quede quieta en ella
                    if (kv.Value.SoloFaltan) foreach (RocolaOsPgLetra m in rocolaOsPgListas) if (m.Letra == kv.Key) m.FaltanPedido = false;   // (sin RocolaOsPgEnMemoria: no la pone como recien usada)
                }
            if (fuera == null) return;
            foreach (char c in fuera) { rocolaOsPgEnCamino.Remove(c); rocolaOsPgPedidas.Remove(c); }
            rocolaOsPgCanceladas += fuera.Count;
        }
        private long rocolaOsPgCanceladas;
        // todo lo pedido, fuera (otro catalogo, otra biblioteca, la funcion apagada)
        private void RocolaOsPgOlvidaPedidas()
        {
            if (rocolaOsPgEnCamino != null) { foreach (RocolaOsPgEncargo e in rocolaOsPgEnCamino.Values) e.Cancelado = true; rocolaOsPgEnCamino.Clear(); }
            rocolaOsPgPedidas.Clear();
        }
        // (revision) lo que XP sabe de los generos de tus discos: crece cuando el paseo de fondo aprende (GeneroDeCancion: discTag y artistTag)
        private long rocolaOsPgRearmada;
        // (27-11-2026) y lo que hay a la mano de portadas (llego una parte del paquete, el relleno bajo otras): entran discos nuevos
        // (revision 27-11-2026) y las paginas por letra (pared_paginas=): al cambiarlas, las letras en memoria se arman otra vez
        private int RocolaOsPgGenSig() { return unchecked(discTag.Count * 65599 + artistTag.Count + RocolaOsPgPaginasMax * 104729); }
        private void RocolaOsPgPide(char l) { RocolaOsPgEncarga(l, false, false, false); }
        private void RocolaOsPgPide(char l, bool generos) { RocolaOsPgEncarga(l, generos, false, false); }
        private void RocolaOsPgEncarga(char l, bool generos, bool urgente, bool soloFaltan)
        {
            if (rocolaOsPgCat == null || libBuilding || albums == null) return;
            if (rocolaOsPgPedidas.ContainsKey(l))
            {
                // (4-12-2026, encargo P) ya en camino: si ahora es la letra que se mira, pasa delante de las demas
                RocolaOsPgEncargo ex;
                if (urgente && rocolaOsPgEnCamino.TryGetValue(l, out ex) && !ex.SoloFaltan) ex.Urgente = true;
                return;
            }
            RocolaOsPgLetra ya = RocolaOsPgEnMemoria(l);
            if (ya != null && ReferenceEquals(ya.De, rocolaOsPgCat) && !generos && !soloFaltan) return;
            int sig = RocolaOsPgGenSig(), paginas = RocolaOsPgPaginasMax; long mano = RocolaOsPgPortadas.ManoSig;
            List<Album> loc;
            if (!byLetter.TryGetValue(l, out loc) || loc == null) loc = new List<Album>();
            loc = new List<Album>(loc);
            string[] gen = new string[loc.Count];
            for (int i = 0; i < loc.Count; i++) gen[i] = RocolaOsPgGeneroLocal(loc[i]);
            string vol = null;
            try { vol = Environment.GetEnvironmentVariable("ROCOLA_PARED_VOLCADO"); } catch { }
            RocolaOsPgEncargo e = new RocolaOsPgEncargo
            {
                Letra = l, Cat = rocolaOsPgCat, Locales = loc, GenerosLocales = gen, GenSig = sig, Mano = mano, Paginas = paginas, Previa = ya,
                Ocultos = new HashSet<string>(rocolaOsPgOcultos, StringComparer.Ordinal), AlbumsDeXp = albums, Volcado = string.IsNullOrEmpty(vol) ? null : vol,
                Urgente = urgente, SoloFaltan = soloFaltan,
            };
            e.Numero = ++rocolaOsPgPedidoN;
            rocolaOsPgPedidas[l] = e.Numero;
            rocolaOsPgEnCamino[l] = e;
            RocolaOsPgArmador.Encola(e);
        }

        // EL HILO QUE ARMA (uno; lo que se pide se arma en orden): nada de la pantalla ni de XP, solo la copia
        private static class RocolaOsPgArmador
        {
            private static readonly object cerrojo = new object();
            private static readonly List<RocolaOsPgEncargo> cola = new List<RocolaOsPgEncargo>();
            private static Thread hilo;
            internal static void Encola(RocolaOsPgEncargo e)
            {
                lock (cerrojo)
                {
                    cola.Add(e);
                    if (hilo == null) hilo = RocolaOs.Hilo("pared_generos", Corre);
                    Monitor.PulseAll(cerrojo);
                }
            }
            private static void Corre()
            {
                while (true)
                {
                    RocolaOsPgEncargo e;
                    lock (cerrojo)
                    {
                        // (4-12-2026, encargo P) lo cancelado (se dejo la letra atras) ni se arma; y la letra que se mira va delante de las vecinas (la ultima
                        // pedida como urgente primero: pasando deprisa, la mas reciente es la que se ve); a igualdad, en el orden en que se pidieron
                        while (true)
                        {
                            cola.RemoveAll(delegate (RocolaOsPgEncargo x) { return x.Cancelado; });
                            if (cola.Count > 0) break;
                            Monitor.Wait(cerrojo);
                        }
                        int k = -1;
                        for (int i = cola.Count - 1; i >= 0; i--) if (cola[i].Urgente) { k = i; break; }
                        if (k < 0) k = 0;
                        e = cola[k]; cola.RemoveAt(k);
                    }
                    RocolaOsPgLetra r = null;
                    long mideA = RocolaOsPgMide.ArmaEmpieza(), mideT = RocolaOsPgMide.Activa ? Environment.TickCount64 : 0;   // (solo con ROCOLA_PARED_MIDE_CPU=1)
                    try { r = RocolaOsPgArma(e); }
                    catch (Exception ex) { RocolaOs.Falla("pared_generos", "al armar la letra " + e.Letra, ex); }
                    if (RocolaOsPgMide.Activa) RocolaOsPgMide.ArmaAcaba(mideA, Environment.TickCount64 - mideT, e.Cancelado || r == null);
                    if (e.Cancelado) continue;   // (dejada a medias o ya armada cuando se cancelo: nadie la espera)
                    RocolaOsPgLetra listo = r; char letra = e.Letra; int numero = e.Numero;
                    Action a = delegate { Form1 f = RocolaOs.LaRocola; if (f != null) f.RocolaOsPgLlegoLetra(letra, numero, listo); };
                    if (!RocolaOs.Encarga("pared_generos:letra", a)) rocolaOsPgListos.Enqueue(a);   // (la ventana aun sin ensenarse: el latido)
                }
            }
        }

        // un disco del catalogo que entra: con que nombre de artista se ordena (el tuyo si es el mismo artista), su pastilla y su lugar en el archivo
        private sealed class RocolaOsPgEntrada
        {
            internal RocolaOsPgDisco D;
            internal string Artista, Pastilla;
            internal int N;
        }
        // EL ORDEN DE XP (Form1.Biblioteca.cs, BuildLibrary: «albums.Sort»): artista y luego disco, string.Compare con OrdinalIgnoreCase
        private static int RocolaOsPgOrdenXp(string artA, string disA, string artB, string disB)
        {
            int c = string.Compare(artA, artB, StringComparison.OrdinalIgnoreCase);
            if (c != 0) return c;
            return string.Compare(disA, disB, StringComparison.OrdinalIgnoreCase);
        }
        // ARMAR UNA LETRA (en el hilo que arma)
        private static RocolaOsPgLetra RocolaOsPgArma(RocolaOsPgEncargo e)
        {
            Stopwatch sw = Stopwatch.StartNew();
            // (4-12-2026, encargo P) LA QUE SE MIRA, SIN NINGUNA PORTADA DEL CATALOGO A LA MANO, NO LEE EL CATALOGO: no podria poner ni un disco del catalogo (sin su portada a
            // la mano no entran), asi que lo que se ve es lo mismo (tus discos y sus pastillas) sin leer la letra entera, mirar exclusiones ni parecidos. Cuando se queda
            // quieta, RocolaOsPgVecinasSiQuieta pide el armado entero (SoloFaltan) para darle al relleno lo que falta
            bool ligera = e.Urgente && !e.SoloFaltan && !RocolaOsPgPortadas.AlgunaALaMano(e.Cat, e.Letra);
            // (5-12-2026, encargo de la 51) la letra se lee a medida que se recorre (RocolaOsPgLectura): solo lo que entra en sus paginas
            RocolaOsPgLectura lec = ligera ? null : RocolaOsPgLeeLetra(e.Cat, e.Letra);
            // tus artistas: su nombre (el primero en el orden de XP) y el genero que mas se repite entre tus discos de el (sin los que XP no sabe)
            Dictionary<string, string> nombreTuyo = new Dictionary<string, string>(StringComparer.Ordinal);
            Dictionary<string, Dictionary<string, int>> votos = new Dictionary<string, Dictionary<string, int>>(StringComparer.Ordinal);
            // (5-12-2026, encargo de la 51) tus discos POR ARTISTA (antes un solo conjunto de «artista\ndisco»: por cada disco del catalogo, la clave de parecido
            // de su nombre y una cadena nueva, aunque el artista no fuera tuyo). Lo mismo: las claves no llevan saltos de renglon (MotorBusqueda.Normaliza)
            Dictionary<string, HashSet<string>> tuyos = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            for (int i = 0; i < e.Locales.Count; i++)
            {
                Album a = e.Locales[i];
                // (27-11-2026) el PARECIDO: el artista principal y el disco sin su edicion (RocolaOs.ParedNombres.cs): «Bad» tuyo es «Bad (Deluxe)» de Spotify
                string k = RocolaOsPgNombres.ClaveArtista(a.Artist ?? "");
                if (!nombreTuyo.ContainsKey(k)) nombreTuyo[k] = a.Artist ?? "";
                HashSet<string> suyos;
                if (!tuyos.TryGetValue(k, out suyos)) { suyos = new HashSet<string>(StringComparer.Ordinal); tuyos[k] = suyos; }
                suyos.Add(RocolaOsPgNombres.ClaveDisco(a.Name ?? ""));
                // (XP: una carpeta sin « - » es un disco sin nombre de ese artista; cuenta como el disco que se llama como el)
                if (string.IsNullOrEmpty(a.Name)) suyos.Add(k);
                string g = e.GenerosLocales[i];
                if (g == null) continue;
                Dictionary<string, int> v;
                if (!votos.TryGetValue(k, out v)) { v = new Dictionary<string, int>(StringComparer.Ordinal); votos[k] = v; }
                int n; v.TryGetValue(g, out n); v[g] = n + 1;
            }
            Dictionary<string, string> generoTuyo = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, Dictionary<string, int>> kv in votos)
            {
                string mejor = null; int mejorN = 0;
                foreach (KeyValuePair<string, int> g in kv.Value) if (g.Value > mejorN || (g.Value == mejorN && string.CompareOrdinal(g.Key, mejor) < 0)) { mejor = g.Key; mejorN = g.Value; }
                generoTuyo[kv.Key] = mejor;
            }
            // LO QUE ENTRA DEL CATALOGO: los primeros del archivo (del artista mas famoso al menos) hasta llenar las paginas de la letra (pared_paginas=) con los tuyos
            int tope = e.Paginas * PageSize;
            int quedan = Math.Max(0, tope - e.Locales.Count);
            List<RocolaOsPgEntrada> entran = new List<RocolaOsPgEntrada>(Math.Min(quedan, e.Cat.Discos));
            // (27-11-2026) lo que NO va: bandas sonoras, videojuegos... (el suyo o el de su artista) y los discos sin portada; y lo que todavia no tiene su
            // portada a la mano (RocolaOs.ParedPortadas.cs): estos esperan a que llegue y no gastan un sitio de las 500 paginas
            int excluidos = 0, sinMano = 0;
            List<string> faltan = new List<string>();
            Span<char> mbBuf = stackalloc char[40];   // (la 55, PB) el mbid de cada disco, sin hacer su cadena (RocolaOsPgDisco.MbidEn)
            for (int ia = 0; lec != null; ia++)
            {
                if (quedan <= 0) break;
                if (e.Cancelado) return null;   // (4-12-2026, encargo P) ya no hace falta
                RocolaOsPgArtista ar = lec.Artista(ia);
                if (ar == null) break;   // (la letra se acabo)
                string k = ar.ClaveParecida;
                if (k.Length == 0) continue;
                string suyo, gen;
                if (!nombreTuyo.TryGetValue(k, out suyo)) suyo = ar.Nombre;
                if (!generoTuyo.TryGetValue(k, out gen) || gen == null) gen = ar.Genero == "Otros" || string.IsNullOrEmpty(ar.Genero) ? null : ar.Genero;
                HashSet<string> suyos; tuyos.TryGetValue(k, out suyos);   // (null: no tienes discos de este artista)
                foreach (RocolaOsPgDisco d in ar.Discos)
                {
                    if (quedan <= 0) break;
                    if (d.Excluido) { excluidos++; continue; }
                    // (8-12-2026, la 55, PB) la clave y el mbid de los que no entran, sin hacer ni guardar su cadena (ClaveEn, MbidEn): lo leido de la letra se
                    // queda en el catalogo y no en la memoria que copia cada limpieza al hojear. Lo mismo que Ocultos.Contains(d.Clave) y ALaMano(d.Mbid)
                    if (d.ClaveEn(e.Ocultos, mbBuf) || (suyos != null && suyos.Contains(d.ClaveParecida))   /* (30-11-2026, rendimiento) la clave se calcula una vez por disco */) continue;
                    // (revision 27-11-2026) los que ya se sabe que no tienen portada (404) o fallaron hace poco no van al relleno: antes los primeros 400
                    // del archivo, si eran 404, atascaban el relleno para siempre
                    int mbN = d.MbidEn(mbBuf);
                    bool aLaMano = mbN >= 0 ? RocolaOsPgPortadas.ALaMano(mbBuf.Slice(0, mbN)) : RocolaOsPgPortadas.ALaMano(d.Mbid);
                    if (!aLaMano) { sinMano++; if (faltan.Count < RocolaOsPgFaltanMax && !(mbN >= 0 ? RocolaOsPgPortadas.NoVale(mbBuf.Slice(0, mbN)) : RocolaOsPgPortadas.NoVale(d.Mbid))) faltan.Add(d.MbidDeUnaVez); continue; }
                    entran.Add(new RocolaOsPgEntrada { D = d, Artista = suyo, Pastilla = gen, N = entran.Count });
                    quedan--;
                }
            }
            if (e.Cancelado) return null;   // (5-12-2026, encargo de la 51) ni ordenar ni armar lo que ya nadie espera
            // en el orden de XP (a igualdad, en el del archivo)
            entran.Sort(delegate (RocolaOsPgEntrada x, RocolaOsPgEntrada y)
            {
                int c = RocolaOsPgOrdenXp(x.Artista, x.D.Nombre, y.Artista, y.D.Nombre);
                return c != 0 ? c : x.N.CompareTo(y.N);
            });
            if (e.Cancelado) return null;
            // INTERCALADOS con los tuyos (que ya vienen en el orden de XP): a igualdad, lo tuyo antes
            RocolaOsPgLetra r = new RocolaOsPgLetra { Letra = e.Letra, De = e.Cat, AlbumsDeXp = e.AlbumsDeXp, GenSig = e.GenSig, Mano = e.Mano, Paginas = e.Paginas, Ligera = ligera, SoloFaltan = e.SoloFaltan, Catalogo = new Dictionary<Album, RocolaOsPgDisco>(entran.Count) };
            // (revision) los discos del catalogo de la de antes, por su clave: el mismo objeto (sus canciones ya pedidas, su portada, la eleccion)
            Dictionary<string, Album> previos = null;
            if (e.Previa != null && e.Previa.Catalogo != null)
            {
                previos = new Dictionary<string, Album>(e.Previa.Catalogo.Count, StringComparer.Ordinal);
                foreach (KeyValuePair<Album, RocolaOsPgDisco> kv in e.Previa.Catalogo) previos[kv.Value.Clave] = kv.Key;
            }
            List<Album> lista = new List<Album>(e.Locales.Count + entran.Count);
            List<string> generos = new List<string>(lista.Capacity);
            Dictionary<Album, string> pastillas = new Dictionary<Album, string>(lista.Capacity);
            int il = 0, ic = 0;
            while (il < e.Locales.Count || ic < entran.Count)
            {
                bool tuyo;
                if (ic >= entran.Count) tuyo = true;
                else if (il >= e.Locales.Count) tuyo = false;
                else
                {
                    Album t = e.Locales[il]; RocolaOsPgEntrada c = entran[ic];
                    tuyo = RocolaOsPgOrdenXp(t.Artist, t.Name, c.Artista, c.D.Nombre) <= 0;
                }
                Album a; string g;
                if (tuyo) { a = e.Locales[il]; g = e.GenerosLocales[il]; il++; }
                else
                {
                    RocolaOsPgEntrada c = entran[ic++];
                    Album p0;
                    if (previos != null && previos.TryGetValue(c.D.Clave, out p0) && p0.Name == c.D.Nombre && p0.Artist == c.D.Art.Nombre && p0.Letter == e.Letra) a = p0;
                    else a = new Album { Folder = RocolaOsPgCarpeta + c.D.Clave, Name = c.D.Nombre, Artist = c.D.Art.Nombre, Letter = e.Letra };
                    r.Catalogo[a] = c.D;
                    g = c.Pastilla;
                }
                lista.Add(a); generos.Add(g);
                if (g != null) pastillas[a] = g;
            }
            r.Lista = lista; r.Generos = generos.ToArray(); r.Pastillas = pastillas;
            r.Locales = e.Locales.Count; r.DelCatalogo = entran.Count; r.Excluidos = excluidos; r.SinPortada = sinMano; r.Faltan = faltan; r.OcultosN = e.Ocultos.Count;
            r.Ms = sw.ElapsedMilliseconds;
            if (e.Volcado != null) RocolaOsPgVuelca(e.Volcado, r, entran);
            return r;
        }
        // (pruebas) ROCOLA_PARED_VOLCADO=CARPETA: cada letra armada, en CARPETA/letra-X.tsv (casilla, pastilla o «-», de donde, artista, disco,
        // clave, el artista con que se ordena)
        private static void RocolaOsPgVuelca(string dir, RocolaOsPgLetra r, List<RocolaOsPgEntrada> entran)
        {
            try
            {
                Dictionary<RocolaOsPgDisco, string> como = new Dictionary<RocolaOsPgDisco, string>(entran.Count);
                foreach (RocolaOsPgEntrada x in entran) como[x.D] = x.Artista;
                Directory.CreateDirectory(dir);
                StringBuilder sb = new StringBuilder(r.Lista.Count * 56);
                for (int i = 0; i < r.Lista.Count; i++)
                {
                    Album a = r.Lista[i];
                    RocolaOsPgDisco d;
                    bool cat = r.Catalogo.TryGetValue(a, out d);
                    sb.Append(i.ToString(CultureInfo.InvariantCulture)).Append('\t').Append(r.Generos[i] ?? "-").Append('\t').Append(cat ? "catalogo" : "xp").Append('\t')
                      .Append(a.Artist).Append('\t').Append(a.Name).Append('\t').Append(cat ? d.Clave : a.Folder).Append('\t').Append(cat ? como[d] : a.Artist).Append('\n');
                }
                string nombre = r.Letra == '#' ? "letra-numeral.tsv" : "letra-" + r.Letra + ".tsv";
                File.WriteAllText(Path.Combine(dir, nombre), sb.ToString());
            }
            catch { }
        }

        // LLEGO UNA LETRA ARMADA (en la pantalla): entra de una pieza; si es la que se mira, la eleccion se queda en el mismo disco
        private void RocolaOsPgLlegoLetra(char l, int numero, RocolaOsPgLetra r)
        {
            if (!RocolaOsPgMide.Activa) { RocolaOsPgLlegoLetraSin(l, numero, r); return; }
            long m0 = RocolaOsPgMide.Empieza();
            try { RocolaOsPgLlegoLetraSin(l, numero, r); } finally { RocolaOsPgMide.Acaba(m0); }
        }
        private void RocolaOsPgLlegoLetraSin(char l, int numero, RocolaOsPgLetra r)
        {
            int n;
            bool ultimo = rocolaOsPgPedidas.TryGetValue(l, out n) && n == numero;
            if (!ultimo) return;   // (hay uno mas nuevo en camino: este no vale)
            // (revision) si no se pudo armar (se apunto la falla), se queda como pedida: no se vuelve a armar en cada cuadro; otro catalogo o
            // otra biblioteca lo vuelven a intentar (rocolaOsPgPedidas.Clear)
            if (r == null) return;
            rocolaOsPgPedidas.Remove(l); rocolaOsPgEnCamino.Remove(l);
            // (27-11-2026) con los rearmados por portadas que llegan, una letra pedida antes de esconder un disco puede llegar despues: ya no vale
            if (r.OcultosN != rocolaOsPgOcultos.Count) { if (l == currentLetter && RocolaOsPgVa) RocolaOsPgPide(l); return; }
            if (!ReferenceEquals(r.De, rocolaOsPgCat) || !ReferenceEquals(r.AlbumsDeXp, albums) || libBuilding)
            {
                if (l == currentLetter && RocolaOsPgVa) RocolaOsPgPide(l);   // (de un catalogo o una biblioteca de antes: otra vez)
                return;
            }
            // (4-12-2026, encargo P) el armado entero que solo se pidio para el relleno (la letra no tenia portadas a la mano): lo que se ve ya es lo mismo
            // (tus discos), asi que no se instala ni se vuelve a pintar; si entretanto llegaron portadas y trae discos del catalogo, entra como cualquier otra
            if (r.SoloFaltan && r.DelCatalogo == 0)
            {
                rocolaOsPgExcluidos += r.Excluidos; rocolaOsPgSinMano += r.SinPortada;
                RocolaOsPgRelleno.Encarga(r.Faltan);
                RocolaOs.Apunta("pared_generos", "letra " + l + ": " + r.SinPortada.ToString(CultureInfo.InvariantCulture) + " discos del catalogo esperando su portada (leida entera para el relleno en " + r.Ms.ToString(CultureInfo.InvariantCulture) + " ms)");
                return;
            }
            long mq = RocolaOsPgMide.ParteEmpieza();
            rocolaOsPgArmadas++;
            if (r.Ms > rocolaOsPgArmadasMsMax) rocolaOsPgArmadasMsMax = r.Ms;
            rocolaOsPgExcluidos += r.Excluidos; rocolaOsPgSinMano += r.SinPortada;
            RocolaOsPgRelleno.Encarga(r.Faltan);   // (27-11-2026) las portadas que faltan, de fondo
            RocolaOs.Apunta("pared_generos", "letra " + l + ": " + r.Lista.Count.ToString(CultureInfo.InvariantCulture) + " discos (" + r.Locales.ToString(CultureInfo.InvariantCulture) + " tuyos y "
                + r.DelCatalogo.ToString(CultureInfo.InvariantCulture) + " del catalogo, " + ((r.Lista.Count + PageSize - 1) / PageSize).ToString(CultureInfo.InvariantCulture) + " paginas, "
                + r.Pastillas.Count.ToString(CultureInfo.InvariantCulture) + " con pastilla; " + r.Excluidos.ToString(CultureInfo.InvariantCulture) + " fuera por ser de cine, juegos o parecidos o no tener portada, "
                + r.SinPortada.ToString(CultureInfo.InvariantCulture) + " esperando su portada) armada en " + r.Ms.ToString(CultureInfo.InvariantCulture) + " ms"
                + (r.Ligera ? " (sin leer el catalogo: ninguna portada a la mano)" : ""));
            RocolaOsPgMide.ParteAcaba("llego_apunta_relleno", mq); mq = RocolaOsPgMide.ParteEmpieza();
            bool mirando = l == currentLetter && RocolaOsPgVa;
            // lo que se veia: la de antes de esta letra (de un catalogo de antes) o la de XP
            RocolaOsPgLetra vieja = null;
            for (int i = rocolaOsPgListas.Count - 1; i >= 0; i--) if (rocolaOsPgListas[i].Letra == l) { vieja = rocolaOsPgListas[i]; rocolaOsPgListas.RemoveAt(i); }
            List<Album> antes = vieja != null ? vieja.Lista : null;
            if (mirando && antes == null && !byLetter.TryGetValue(l, out antes)) antes = null;
            Album elegido = mirando && antes != null && (selAlbumIndex > 0 || (selAlbumIndex == 0 && panelSongs != null && panelSongs.Visible)) && selAlbumIndex < antes.Count ? antes[selAlbumIndex] : null;
            rocolaOsPgListas.Add(r);
            while (rocolaOsPgListas.Count > RocolaOsPgListasEnMemoria)
            {
                int i = 0;
                while (i < rocolaOsPgListas.Count - 1 && rocolaOsPgListas[i].Letra == currentLetter) i++;
                rocolaOsPgListas.RemoveAt(i);
            }
            RocolaOsPgMide.ParteAcaba("llego_instala", mq); mq = RocolaOsPgMide.ParteEmpieza();
            RocolaOsPgPublica();
            RocolaOsPgMide.ParteAcaba("llego_publica", mq);
            if (!mirando) { if (RocolaOsPgVa && RocolaOsPgMirada() != null) RocolaOsPgAdelantaLetra(r); return; }   // (rapido-spotify: si es de al lado, su 1a pagina)
            rocolaOsPgCambios++;
            int nuevo = elegido != null ? r.Lista.IndexOf(elegido) : 0;
            if (nuevo < 0 && elegido != null && elegido.Folder != null)   // (uno del catalogo de antes: el mismo disco del nuevo, por su clave)
                for (int i = 0; i < r.Lista.Count; i++) if (string.Equals(r.Lista[i].Folder, elegido.Folder, StringComparison.Ordinal)) { nuevo = i; break; }
            // (revision 27-11-2026) si el disco ya no esta (menos paginas por letra), la eleccion se queda en el mismo sitio o en el ultimo que queda
            if (nuevo < 0 && elegido != null) nuevo = Math.Max(0, Math.Min(selAlbumIndex, r.Lista.Count - 1));
            if (nuevo < 0) nuevo = 0;
            selAlbumIndex = nuevo; page = nuevo / PageSize;
            // (barrido 70) tambien con un disco abierto: XP no rehace la pagina al volver, y el VERDE abria un disco distinto del que se veia
            mq = RocolaOsPgMide.ParteEmpieza();
            RefreshAlbums();
            RocolaOsPgMide.ParteAcaba("llego_refreshalbums", mq);
        }

        // ================================================================= g47: la pagina que se mira ===================================
        // (desde g47, RefreshAlbums): las portadas de la pagina que se mira y lo que se mide al hojear
        private void RocolaOsPgRefresco()
        {
            if (rocolaOsPgSoloMide) { string s0 = currentLetter + "|" + page.ToString(CultureInfo.InvariantCulture); if (s0 != rocolaOsPgUltimaPagina) { rocolaOsPgUltimaPagina = s0; rocolaOsPgUltimoCambio = Stopwatch.GetTimestamp(); rocolaOsPgCambiosPagina++; } return; }
            if (!rocolaOsPgArrancada) return;
            RocolaOsPgLetra e = RocolaOsPgVa ? RocolaOsPgMirada() : null;
            string sig = currentLetter + "|" + page.ToString(CultureInfo.InvariantCulture);
            if (sig != rocolaOsPgUltimaPagina) { rocolaOsPgUltimaPagina = sig; rocolaOsPgUltimoCambio = Stopwatch.GetTimestamp(); rocolaOsPgCuadrosQuieta = 0; if (e != null) rocolaOsPgCambiosPagina++; }
            if (e == null) return;
            // (rapido-spotify) las letras de al lado (las de REGRESAR+izq/der, que llegan a su primera pagina): su primera pagina tambien se baja
            // por adelantado, detras de todo lo de esta letra (solo al disco: XP la lee al llegar)
            char vecinaAntes = '\0', vecinaDespues = '\0';
            {
                string orden = LetrasOrden;
                int li = orden.IndexOf(currentLetter);
                for (int sd = 1; li >= 0 && sd >= -1; sd -= 2)
                    for (int k = 1; k < orden.Length; k++)
                    {
                        char c = orden[((li + sd * k) % orden.Length + orden.Length) % orden.Length];
                        if (letterAvailable == null || !letterAvailable.Contains(c)) continue;
                        if (RocolaOsPgLetraSuya(c) && c != currentLetter) { if (sd > 0) vecinaDespues = c; else vecinaAntes = c; }
                        break;
                    }
            }
            int dir = RocolaOsPgPortadas.Mira(currentLetter, page, vecinaDespues, vecinaAntes);
            if (rocolaOsPgVecinasLetra != currentLetter) { rocolaOsPgEsperan.Clear(); rocolaOsPgEsperanVecinas.Clear(); rocolaOsPgVecinasLetra = currentLetter; rocolaOsPgVecinasPagina = page; }   // (otra letra: lo de la de antes ya no)
            else if (rocolaOsPgVecinasPagina != page)
            {   // (revision) otra pagina: lo que esperaba de paginas que ya no estan cerca se olvida (si llega, la ruta la pone EnDisco al volver)
                rocolaOsPgVecinasPagina = page;
                rocolaOsPgEsperan.Clear();   // (la 53, D, P3: lo que esperaba de la pagina que se dejo ya no espera; la de ahora se vuelve a anotar mas abajo, en este mismo RefreshAlbums)
                List<string> fuera = null;
                foreach (KeyValuePair<string, List<KeyValuePair<Album, int>>> kv in rocolaOsPgEsperanVecinas)
                {
                    List<KeyValuePair<Album, int>> l = kv.Value;
                    for (int i = l.Count - 1; i >= 0; i--) if (l[i].Value < page - 2 || l[i].Value > page + 2) l.RemoveAt(i);
                    if (l.Count == 0) (fuera ?? (fuera = new List<string>())).Add(kv.Key);
                }
                if (fuera != null) foreach (string k in fuera) rocolaOsPgEsperanVecinas.Remove(k);
            }
            // las portadas: las que ya estan en el disco, de esta pagina y de las de al lado (XP las lee por adelantado); las que faltan, de esta
            // (al verse) y (rapido-spotify) tambien de las de al lado y de la que sigue hacia donde se va, POR ADELANTADO: las baja el hilo de las
            // portadas cuando ya no le queda nada de la que se mira (asi, al pasar de pagina, ya estan en el disco y XP ya las leyo). Nada de la
            // API de Spotify: del Cover Art Archive, a su cache con tope
            for (int p = page - 1; p <= page + 2; p++)
            {
                int ini = p * PageSize;
                if (ini < 0) continue;
                bool lejos = p == page + 2 && dir < 0;   // (la de dos mas alla, solo hacia donde se va: hacia atras seria page-2)
                int pp = lejos ? page - 2 : p;
                ini = pp * PageSize;
                if (ini < 0) continue;
                for (int i = ini; i < ini + PageSize && i < e.Lista.Count; i++)
                {
                    Album a = e.Lista[i];
                    RocolaOsPgDisco d;
                    if (a.CoverPath != null || !e.Catalogo.TryGetValue(a, out d) || !d.Portada || d.Mbid.Length == 0) continue;
                    if (RocolaOsPgPortadas.EnDisco(d.Mbid))
                    {
                        if (pp < page - 1 || pp > page + 1) continue;   // (la de dos mas alla, solo al disco: XP la lee al llegar a la de al lado)
                        RocolaOsPgPortadas.Usada(d.Mbid);
                        a.CoverPath = RocolaOsPgPortadas.Ruta(d.Mbid);
                        RequestCover(a, pp != page, pp == page);
                    }
                    else if (pp == page)
                    {
                        List<Album> l;
                        if (!rocolaOsPgEsperan.TryGetValue(d.Mbid, out l)) { l = new List<Album>(); rocolaOsPgEsperan[d.Mbid] = l; }
                        if (!l.Contains(a)) l.Add(a);
                        RocolaOsPgPortadas.Pide(d.Mbid, currentLetter, page);
                    }
                    else
                    {
                        List<KeyValuePair<Album, int>> l;
                        if (!rocolaOsPgEsperanVecinas.TryGetValue(d.Mbid, out l)) { l = new List<KeyValuePair<Album, int>>(); rocolaOsPgEsperanVecinas[d.Mbid] = l; }
                        bool ya = false;
                        foreach (KeyValuePair<Album, int> x in l) if (ReferenceEquals(x.Key, a)) { ya = true; break; }
                        if (!ya) l.Add(new KeyValuePair<Album, int>(a, pp));
                        RocolaOsPgPortadas.Pide(d.Mbid, currentLetter, pp);
                    }
                }
            }
            foreach (char vl in new[] { vecinaDespues, vecinaAntes })
            {
                if (vl == '\0') continue;
                RocolaOsPgLetra ev = null;
                for (int i = rocolaOsPgListas.Count - 1; i >= 0; i--) if (rocolaOsPgListas[i].Letra == vl) { ev = rocolaOsPgListas[i]; break; }   // (sin moverla en la memoria)
                RocolaOsPgAdelantaLetra(ev);
            }
        }
        // (rapido-spotify) la primera pagina de una letra de al lado, al disco por adelantado (el turno lo decide el hilo de las portadas: si ya no es
        // de al lado cuando le toca, se deja)
        private void RocolaOsPgAdelantaLetra(RocolaOsPgLetra ev)
        {
            if (ev == null) return;
            for (int i = 0; i < PageSize && i < ev.Lista.Count; i++)
            {
                RocolaOsPgDisco d;
                Album a = ev.Lista[i];
                if (a.CoverPath != null || !ev.Catalogo.TryGetValue(a, out d) || !d.Portada || d.Mbid.Length == 0 || RocolaOsPgPortadas.EnDisco(d.Mbid)) continue;
                RocolaOsPgPortadas.Pide(d.Mbid, ev.Letra, 0);
            }
        }
        internal void RocolaOsPgLlegoPortada(string mbid)
        {
            List<Album> l = null;
            List<KeyValuePair<Album, int>> v = null;
            bool deAqui = rocolaOsPgEsperan != null && rocolaOsPgEsperan.TryGetValue(mbid, out l);
            bool vecina = rocolaOsPgEsperanVecinas != null && rocolaOsPgEsperanVecinas.TryGetValue(mbid, out v);
            if (!deAqui && !vecina) return;
            string ruta = RocolaOsPgPortadas.Ruta(mbid);
            if (deAqui)
            {
                rocolaOsPgEsperan.Remove(mbid);
                foreach (Album a in l) { a.CoverPath = ruta; RequestCover(a, false, true); }
            }
            if (vecina)
            {
                // (rapido-spotify) las de al lado bajadas por adelantado: su ruta y, si siguen al lado de la que se mira, XP las lee ya, como lee
                // por adelantado las de al lado que ya estaban en el disco (RequestCover con la prioridad baja); si ya no, solo la ruta
                rocolaOsPgEsperanVecinas.Remove(mbid);
                bool letra = currentLetter == rocolaOsPgVecinasLetra;
                foreach (KeyValuePair<Album, int> x in v)
                {
                    if (x.Key.CoverPath != null) continue;
                    x.Key.CoverPath = ruta;
                    RocolaOsPgPortadas.Usada(mbid);
                    if (letra && x.Value >= page - 1 && x.Value <= page + 1) RequestCover(x.Key, x.Value != page, x.Value == page);
                }
            }
            if (albumView != null && albumView.Visible) albumView.Invalidate();
        }

        // ================================================================= la pastilla de cada casilla ================================
        // LAS LETRAS QUE PREGUNTAN LAS CASILLAS: las armadas en la memoria si va (si no, ninguna: sin pastillas). Si cambian, las casillas
        // cambian de clave (g91) y la pared se repinta: las que la necesitan se hornean otra vez, con su presupuesto de cada cuadro (el de XP).
        private void RocolaOsPgPublica()
        {
            RocolaOsPgLetra[] nueva = rocolaOsPgArrancada && !rocolaOsPgSinPastillas && RocolaOsPgVa && rocolaOsPgListas.Count > 0 ? rocolaOsPgListas.ToArray() : null;
            RocolaOsPgLetra[] vieja = rocolaOsPgVista;
            bool igual = (nueva == null) == (vieja == null);
            if (igual && nueva != null)
            {
                if (nueva.Length != vieja.Length) igual = false;
                else
                    for (int i = 0; i < nueva.Length && igual; i++)
                    {
                        bool esta = false;
                        for (int j = 0; j < vieja.Length; j++) if (ReferenceEquals(nueva[i], vieja[j])) { esta = true; break; }
                        igual = esta;
                    }
            }
            if (igual) return;
            rocolaOsPgVista = nueva;
            rocolaOsPgClaves.Clear();
            if (albumView != null && albumView.Visible) albumView.Invalidate();
        }
        // la pastilla de un disco de la pared (null: ninguna)
        private static string RocolaOsPgPastillaDe(Album a)
        {
            RocolaOsPgLetra[] v = rocolaOsPgVista;
            if (v == null || a == null) return null;
            string g;
            for (int i = v.Length - 1; i >= 0; i--) if (v[i].Pastillas.TryGetValue(a, out g)) return g;
            return null;
        }
        // g91 (Form1.Pared.cs, AlbumView.ClaveCasilla: «string k = CellKey(a);»): LA CLAVE DE LA CASILLA lleva su pastilla (la pastilla va
        // horneada dentro, como el palomito: una casilla con pastilla es otro mapa). Sin pastilla, la de XP (la misma cadena). La variante se
        // arma UNA vez por disco (se pide para cada casilla en cada cuadro).
        private sealed class RocolaOsPgClave { internal string De, Pastilla, Clave; }
        private static readonly Dictionary<Album, RocolaOsPgClave> rocolaOsPgClaves = new Dictionary<Album, RocolaOsPgClave>();
        // (la 65, J-2) ... Y SE GUARDA EN EL DISCO: la pared la pide por casilla y por cuadro (18 a 36 veces cada 16 ms), y armarla son cinco busquedas en
        // tablas y dos recorridos de la ruta. Mientras no cambie nada de lo que la decide (la clave de XP, el alto del rotulo, el dia y la tabla de los
        // nuevos, los interruptores y las listas de la pared), es la misma cadena.
        internal sealed class RocolaOsClaveVista { internal string De, Carpeta, Clave; internal int Alto, Tabla, Listas; internal bool Nuevo, Cubos; }
        private static string RocolaOsParedGenerosClave(Album a, string k)
        {
            if (a == null || k == null) return RocolaOsParedGenerosClaveArma(a, k);
            int alto = RocolaOsFv2.AltoActual, tabla = System.Threading.Volatile.Read(ref RocolaOsFv2NuevoTabla.Cambio);
            bool nuevo = RocolaOsFv2.NuevoActivo, cubos = RocolaOsViva.Cubos; int listas = rocolaOsPgVistaVer;
            RocolaOsClaveVista v = a.RocolaOsVista;
            if (v != null && ReferenceEquals(v.De, k) && ReferenceEquals(v.Carpeta, a.Folder) && v.Alto == alto && v.Tabla == tabla && v.Nuevo == nuevo && v.Cubos == cubos && v.Listas == listas) return v.Clave;
            string r = RocolaOsParedGenerosClaveArma(a, k);
            if (v == null) v = a.RocolaOsVista = new RocolaOsClaveVista();
            v.De = k; v.Carpeta = a.Folder; v.Alto = alto; v.Tabla = tabla; v.Nuevo = nuevo; v.Cubos = cubos; v.Listas = listas; v.Clave = r;
            return r;
        }
        private static string RocolaOsParedGenerosClaveArma(Album a, string k)
        {
            string r = RocolaOsPgClaveDe(a, k);
            return r == null || !RocolaOsViva.Cubos ? r : RocolaOsVivaCu.ClaveAncha(r);   // (la 59, viva_cubos) la casilla con la portada cuadrada es otro mapa
        }
        private static string RocolaOsPgClaveDe(Album a, string k)
        {
            k = RocolaOsFv2ClaveCasilla(a, k);   // (la 55, FV2) lo que cambia el dibujo de la casilla con las letras grandes y el «Nuevo»: otra clave (sin ellos, la misma de siempre)
            if (k == null || rocolaOsPgVista == null) return k;
            string p = RocolaOsPgPastillaDe(a);
            if (p == null) return k;
            RocolaOsPgClave c;
            if (!rocolaOsPgClaves.TryGetValue(a, out c)) { c = new RocolaOsPgClave(); rocolaOsPgClaves[a] = c; }
            if (!ReferenceEquals(c.De, k) || !ReferenceEquals(c.Pastilla, p)) { c.De = k; c.Pastilla = p; c.Clave = k + "\u0001g:" + p; }
            return c.Clave;
        }
        // LA PASTILLA HORNEADA PARA UNA CASILLA (null: ninguna). Su letra: la familia de la casilla, en negrita como la de la lista del disco de
        // XP (fCola), con el cuerpo segun el lado de la portada (8 pt con el lado de 1024x768).
        private static SKBitmap RocolaOsParedGenerosPastillaCasilla(Album a, int side, string familia)
        {
            System.Threading.Interlocked.Increment(ref RocolaOsPalomitoFuera.Hornadas);   // (la 55, PQ) cuenta las casillas que se hornean (BakeSeparatedCell la llama una vez por casilla)
            string p = RocolaOsPgPastillaDe(a);
            SKBitmap nuevo = RocolaOsFv2PastillaNuevo(a, side, familia);   // (la 55, FV2) la marquita «NUEVO», encima de la pastilla del genero (si la hay)
            if (p == null) return nuevo;
            float pt = (float)Math.Round(Math.Max(6.5f, Math.Min(12f, side * 0.06f)) * 2f) / 2f;
            SKBitmap gen = RocolaOsPgHornea(p, familia ?? "", pt);
            return nuevo == null ? gen : RocolaOsFv2Pastilla.Apila(nuevo, gen);
        }
        // DONDE VA (en las medidas de la casilla, las de BakeCell): abajo a la izquierda de la cara del disco (la que se ve de frente: Cube.Draw
        // con angulo 0, de ancho lado/raiz de 2, el mismo calculo que BakeSeparatedCell), encima de su borde de abajo; si no cabe a lo ancho, en
        // chico (a su medida)
        private static Rectangle RocolaOsPgSitio(SKBitmap p, int cw, int side)
        {
            int left = (int)Math.Round((cw - side) / 2 + side * .5 - side * .5 / Math.Sqrt(2));
            int right = left + (int)Math.Round(side / Math.Sqrt(2));
            if (RocolaOsViva.Cubos) { left = (cw - side) / 2; right = left + side; }   // (la 59, viva_cubos) la cara completa
            int m = Math.Max(3, side / 30);
            int w = p.Width, h = p.Height, cabe = right - left - 2 * m;
            if (cabe < 8) return Rectangle.Empty;
            if (w > cabe) { h = Math.Max(1, (int)Math.Round(h * (double)cabe / w)); w = cabe; }
            return new Rectangle(left + m, side - 2 - m - h, w, h);
        }
        // g94/g95 (CaratulasSeparadasGpu.cs, BakeSeparatedCell): el trozo de la casilla que va encima de la portada (en XP, el del palomito) se
        // agranda para llevar tambien la pastilla. Sin pastilla, el de XP tal cual.
        private static Rectangle RocolaOsParedGenerosMarca(Rectangle mark, SKBitmap p, int cw, int side)
        {
            if (p == null) return mark;
            Rectangle r = RocolaOsPgSitio(p, cw, side);
            if (r.IsEmpty) return mark;
            r.Inflate(1, 1);
            if (r.X < 0) { r.Width += r.X; r.X = 0; }
            return mark.IsEmpty ? r : Rectangle.Union(mark, r);
        }
        // g92 y g98: PINTA LA PASTILLA en el lienzo de la casilla (en sus medidas; el que llama ya movio el lienzo a su sitio). Sin pastilla, nada
        private static void RocolaOsParedGenerosPinta(SKCanvas g, SKBitmap p, int cw, int side)
        {
            if (p == null || g == null) return;
            Rectangle r = RocolaOsPgSitio(p, cw, side);
            if (r.IsEmpty) return;
            Imagenes.Pinta(g, p, new SKRect(0, 0, p.Width, p.Height), new SKRect(r.Left, r.Top, r.Right, r.Bottom), r.Width == p.Width ? Filtro.DeFabrica : Filtro.Bilineal, false, false);
            Interlocked.Increment(ref rocolaOsPgHorneadas);
        }
        // LA PASTILLA DEL GENERO DE XP, horneada como la hornea XP (SongListView.HorneaGenero, Form1.Vistas.cs): el mismo relleno tenue del color
        // del genero, el mismo borde fino, el mismo texto aclarado y la misma medida (texto + 16, alto + 5, radio 7). Lo unico que se le pone
        // debajo es su misma forma en negro a medias: en XP va sobre el fondo oscuro de la lista; aqui va encima de una portada, y sin eso no se
        // leeria sobre una portada clara.
        private static readonly Dictionary<string, SKBitmap> rocolaOsPgHorno = new Dictionary<string, SKBitmap>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Rocola.Nativo.Letra> rocolaOsPgLetras = new Dictionary<string, Rocola.Nativo.Letra>(StringComparer.Ordinal);
        private static SKBitmap RocolaOsPgHornea(string etiqueta, string familia, float pt)
        {
            string clave = etiqueta + "\u0001" + familia + "\u0001" + pt.ToString(CultureInfo.InvariantCulture);
            lock (rocolaOsPgHorno)
            {
                SKBitmap b;
                if (rocolaOsPgHorno.TryGetValue(clave, out b)) return b;
                string cf = familia + "\u0001" + pt.ToString(CultureInfo.InvariantCulture);
                Rocola.Nativo.Letra f;
                if (!rocolaOsPgLetras.TryGetValue(cf, out f)) { f = Rocola.Nativo.Letra.EnPuntos(familia, pt, true); rocolaOsPgLetras[cf] = f; }
                Color c = ColorDeEtiqueta(etiqueta);
                string escrito = RocolaOsGenero.Visto(etiqueta);
                SizeF sz = TextoGdiPlus.Mide(escrito, f, AjusteLetra.DelSistema, new SizeF(999, 999999f), FormatoTexto.TipograficoCompartido);
                int w = (int)Math.Ceiling(sz.Width) + 16, h = (int)Math.Ceiling(sz.Height) + 5;
                if (w < 8) w = 8; if (h < 8) h = 8;
                b = Mapas.Nuevo(w, h);
                using (SKCanvas g = new SKCanvas(b))
                {
                    bool suave = true;
                    AjusteLetra ajuste = AjusteLetra.Suave;
                    g.Clear(Color.Transparent.Sk());
                    using (SKPath gp = ContornoRedondo(new Rectangle(0, 0, w - 1, h - 1), Math.Min(7, (h - 1) / 2)))
                    {
                        using (SKPaint fondo = new SKPaint { Color = Color.FromArgb(170, 0, 0, 0).Sk() }) Pixel.Rellena(g, gp, fondo, suave);
                        using (SKPaint sb = new SKPaint { Color = Color.FromArgb(60, c).Sk() }) Pixel.Rellena(g, gp, sb, suave);
                        using (SKPaint pn = new SKPaint { Color = Color.FromArgb(120, c).Sk(), StrokeWidth = 1f }) Pixel.Traza(g, gp, pn, suave);
                    }
                    FormatoTexto sf = new FormatoTexto(); sf.Horizontal = Alinea.Centro; sf.Vertical = Alinea.Centro;
                    sf.Banderas = BanderasTexto.SinPartir;
                    using (SKPaint sb = new SKPaint { Color = Lighten(c, 0.45).Sk() })
                        TextoGdiPlus.Escribe(g, escrito, f, ajuste, sb, new RectangleF(0, 0, w, h), sf);
                }
                rocolaOsPgHorno[clave] = b;
                return b;
            }
        }

        // g93 (Form1.Video.cs, UiSig: «sb = Mix(sb, headerView.Section)»): se llama en cada cuadro con la pared delante y devuelve la misma
        // cadena de XP (la firma no cambia): aqui solo se mide lo que tarda cada cuadro (el estado: p50/p95/p99/max, aparte los de mientras se
        // hojea).
        private string RocolaOsParedGenerosFirma(string seccion)
        {
            if (!rocolaOsPgArrancada && !rocolaOsPgSoloMide) return seccion;
            RocolaOsPgMide.Cuadro();   // (solo con ROCOLA_PARED_MIDE_CPU=1)
            long t = Stopwatch.GetTimestamp();
            if (rocolaOsPgUltimoCuadro != 0)
            {
                long ms = (t - rocolaOsPgUltimoCuadro) * 1000 / Stopwatch.Frequency;
                if (ms < 2000)
                {
                    int b = (int)Math.Min(1000, ms);
                    rocolaOsPgCuadros[b]++;
                    if ((t - rocolaOsPgUltimoCambio) * 1000 / Stopwatch.Frequency < 400 && (rocolaOsPgSoloMide || RocolaOsPgMirada() != null)) rocolaOsPgCuadrosHojeo[b]++;
                }
            }
            rocolaOsPgUltimoCuadro = t;
            // (rapido-spotify) LA PAGINA QUIETA: QuietaCuadros cuadros pintados y QuietaMs sin cambiar de pagina (en un tiron de la pantalla no se
            // pinta nada: no cuenta). Entonces el hilo de las portadas puede bajar por adelantado las de al lado (RocolaOsPgPortadas.Quieta).
            if (!rocolaOsPgSoloMide && rocolaOsPgArrancada && rocolaOsPgCuadrosQuieta >= 0 && rocolaOsPgUltimaPagina != null)
            {
                if (rocolaOsPgCuadrosQuieta < RocolaOsPgPortadas.QuietaCuadros) rocolaOsPgCuadrosQuieta++;
                if (rocolaOsPgCuadrosQuieta >= RocolaOsPgPortadas.QuietaCuadros && (t - rocolaOsPgUltimoCambio) * 1000 / Stopwatch.Frequency >= RocolaOsPgPortadas.QuietaMs
                    && RocolaOsPgVa && RocolaOsPgMirada() != null)
                {
                    RocolaOsPgPortadas.Quieta(currentLetter, page);
                    rocolaOsPgCuadrosQuieta = -1;   // (una vez por pagina: hasta que cambie)
                }
            }
            return seccion;
        }

        // ================================================================= abrir un disco del catalogo ==================================
        private string RocolaOsPgGeneroDe(Album a)
        {
            if (rocolaOsPgListas == null) return null;
            for (int i = rocolaOsPgListas.Count - 1; i >= 0; i--)
            {
                int k = rocolaOsPgListas[i].Lista.IndexOf(a);
                if (k >= 0) return rocolaOsPgListas[i].Generos[k];
            }
            return null;
        }
        private RocolaOsPgDisco RocolaOsPgDiscoDe(Album a)
        {
            if (a == null || a.Folder == null || rocolaOsPgListas == null || !a.Folder.StartsWith(RocolaOsPgCarpeta, StringComparison.Ordinal)) return null;
            RocolaOsPgDisco d;
            for (int i = rocolaOsPgListas.Count - 1; i >= 0; i--) if (rocolaOsPgListas[i].Catalogo.TryGetValue(a, out d)) return d;
            return null;
        }
        private static bool RocolaOsPgEsDelCatalogo(Album a) { return a != null && a.Folder != null && a.Folder.StartsWith(RocolaOsPgCarpeta, StringComparison.Ordinal); }
        // (desde g49, EnterAlbum) ENTRAR A UN DISCO DEL CATALOGO: sus canciones se piden (con su id, 1 peticion; sin id, 1 busqueda por nombre y
        // artista y el disco) y entran a la lista de XP al llegar, como los de Spotify del catalogo. true = era del catalogo.
        private bool RocolaOsPgEntra(Album a)
        {
            if (!RocolaOsPgEsDelCatalogo(a)) return false;
            RocolaOsPgDisco d = RocolaOsPgDiscoDe(a);
            if (d == null || a.Tracks.Count > 0 || !rocolaOsPgAbriendo.Add(a)) return true;
            Action<object, string> llego = delegate (object r, string error)
            {
                RocolaOs.Encarga("pared_generos:disco", delegate { RocolaOsPgLlegoDisco(a, d, r as RocolaOsSpotifyCatalogoDisco, error); });
            };
            if (d.IdSpotify.Length > 0) RocolaOsSpotifyCatalogoApi.AbreDisco(d.IdSpotify, llego, null, RocolaOsSpotifyCatalogoApi.NivelAbre);
            else RocolaOsPgBuscaYAbre(d, llego);
            RocolaOs.Apunta("pared_generos", "se abre un disco del catalogo: «" + d.Art.Nombre + " - " + d.Nombre + "» (" + (d.IdSpotify.Length > 0 ? "con su id" : "sin id: se busca") + ")");
            return true;
        }
        // sin id: se busca por su nombre y artista (o sale de lo guardado, spotify-12) y despues su disco. Los avisos llegan en el hilo de la API
        private static void RocolaOsPgBuscaYAbre(RocolaOsPgDisco d, Action<object, string> llego)
        {
            RocolaOsSpotifyCatalogoApi.BuscaDiscoDelCatalogo(d.Art.Nombre, d.Nombre, delegate (object r, string error)
            {
                RocolaOsSpotifyCatalogoDisco x = r as RocolaOsSpotifyCatalogoDisco;
                if (x == null) { llego(null, error); return; }
                RocolaOsSpotifyCatalogoApi.AbreDisco(x.Id, !x.Recordado ? llego : delegate (object r2, string e2)   // (detras, en la cola del catalogo)
                {
                    // el id guardado ya no esta en Spotify: se olvida y se busca como la primera vez (ya no sera «recordado»: no hay vuelta)
                    if (r2 == null && e2 != null && (e2.StartsWith("la API contesto 404", StringComparison.Ordinal) || e2.StartsWith("la API contesto 400", StringComparison.Ordinal)))
                    {
                        RocolaOsSpotifyMemoria.OlvidaDiscoId(RocolaOsSpotifyCatalogoApi.ClaveDiscoId(d.Art.Nombre, d.Nombre));
                        RocolaOsPgBuscaYAbre(d, llego);
                    }
                    else llego(r2, e2);
                }, null, RocolaOsSpotifyCatalogoApi.NivelAbre);
            }, d.Art.IdSpotify);
        }
        private void RocolaOsPgLlegoDisco(Album a, RocolaOsPgDisco d, RocolaOsSpotifyCatalogoDisco x, string error)
        {
            rocolaOsPgAbriendo.Remove(a);
            bool dentro = panelSongs != null && panelSongs.Visible && currentAlbum == a;
            if (x == null || x.Canciones == null || x.Canciones.Count == 0)
            {
                bool noEsta = (x != null && x.Canciones != null) || error == RocolaOsSpotifyCatalogoApi.NoEsta
                    || (error != null && (error.StartsWith("la API contesto 404", StringComparison.Ordinal) || error.StartsWith("la API contesto 400", StringComparison.Ordinal)));
                RocolaOs.Apunta("pared_generos", "el disco del catalogo «" + d.Art.Nombre + " - " + d.Nombre + "» no llego (" + (noEsta ? "Spotify no lo tiene: se esconde 30 dias" : error ?? "sin respuesta") + ")");
                // (2-12-2026) el aviso dice lo que paso: si Spotify ya contesto que no lo tiene, no «espera y vuelve a intentarlo» (la casilla se va)
                if (dentro) RocolaOsSpotifyCatalogoAviso(noEsta ? "Ese disco no está en Spotify" : RocolaOsSpDisp.Aviso);   // (el aviso de XP)
                if (noEsta) { RocolaOsPgEsconde(a, d); if (dentro) BackToAlbums(); }
                else if (dentro && songItems.Count == 1 && RocolaOsFichaEsFila(songItems[0] as Track)) { PonTextoFila(2); RocolaOsFichaFilaRepinta(); }   // (23-12-2026) el renglon deja el «Cargando canciones…»
                return;
            }
            rocolaOsSpDeDisco[a] = x;
            RocolaOsSpotifyCatalogoLlena(a, x);
            // sus canciones dicen el genero de la pastilla de su casilla (la pastilla de la lista del disco de XP, GeneroDeCancion: el de la
            // cancion manda); sin pastilla, lo que diga XP
            string gen = RocolaOsPgGeneroDe(a);
            if (gen != null) foreach (Track t in a.Tracks) if (string.IsNullOrEmpty(t.Genre)) t.Genre = gen;
            generoVer++; duracionesVer++;
            if (dentro)
            {
                RocolaOsDpLlena(a);
                songList.OlvidaPagina();
                if (songPager != null) songPager.PonSinAnimar(songSel / Math.Max(1, SongRowsPerPage()));
                FillSongPage();
                songList.Invalidate();
            }
        }
        // (revision) YA NO VA (sin la llave, «spotify apagar», «pared» apagada): fuera las letras armadas (la memoria) y la pared de XP al
        // momento, con la eleccion en el mismo disco si es tuyo (si era del catalogo, en el tuyo que iba despues de el). Sin esto la pantalla
        // seguia con la pagina del catalogo mientras CurrentList ya daba la de XP: PONER abria otro disco.
        private void RocolaOsPgSuelta()
        {
            RocolaOsPgLetra m = RocolaOsPgMirada();
            Album eleg = m != null && selAlbumIndex >= 0 && selAlbumIndex < m.Lista.Count ? m.Lista[selAlbumIndex] : null;
            int antes = 0;
            if (m != null) for (int i = 0; i < selAlbumIndex && i < m.Lista.Count; i++) if (!m.Catalogo.ContainsKey(m.Lista[i])) antes++;
            rocolaOsPgListas.Clear(); RocolaOsPgOlvidaPedidas(); rocolaOsPgEsperan.Clear(); rocolaOsPgEsperanVecinas.Clear(); rocolaOsPgUltimaLetra = '\0';
            RocolaOsPgPublica();
            RocolaOs.Apunta("pared_generos", "ya no va (sin la llave, el modo o la funcion): la pared de XP");
            if (letterBar == null || libBuilding) return;
            RecalculaLetras();
            if (m == null) return;
            List<Album> xp;
            if (!byLetter.TryGetValue(currentLetter, out xp) || xp == null) xp = new List<Album>();
            if (xp.Count == 0 && GotoLetter(1, true)) { page = 0; selAlbumIndex = 0; if (panelSongs != null) RefreshAlbums(); return; }   // (la 70) la letra solo tenia discos del catalogo: a la siguiente que hay
            int k = eleg != null && !m.Catalogo.ContainsKey(eleg) ? xp.IndexOf(eleg) : -1;
            if (k < 0) k = Math.Min(antes, Math.Max(0, xp.Count - 1));
            selAlbumIndex = k; page = k / PageSize;
            if (panelSongs != null) RefreshAlbums();   // (barrido 70: tambien con un disco abierto)
        }

        // ESCONDER UN DISCO (Spotify no lo tiene): se quita de las listas en memoria y no vuelve en la sesion; la eleccion no salta
        private void RocolaOsPgEsconde(Album a, RocolaOsPgDisco d)
        {
            rocolaOsPgOcultos.Add(d.Clave);
            rocolaOsPgOcultosFecha[d.Clave] = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            RocolaOsPgGuardaOcultos();
            for (int k = 0; k < rocolaOsPgListas.Count; k++)
            {
                RocolaOsPgLetra e = rocolaOsPgListas[k];
                int i = e.Lista.IndexOf(a);
                if (i < 0) continue;
                List<Album> l = new List<Album>(e.Lista); l.RemoveAt(i);
                List<string> g = new List<string>(e.Generos); g.RemoveAt(i);
                Dictionary<Album, RocolaOsPgDisco> c = new Dictionary<Album, RocolaOsPgDisco>(e.Catalogo); c.Remove(a);
                Dictionary<Album, string> ps = new Dictionary<Album, string>(e.Pastillas); ps.Remove(a);
                RocolaOsPgLetra n = new RocolaOsPgLetra { Letra = e.Letra, Lista = l, Generos = g.ToArray(), Pastillas = ps, Catalogo = c, Locales = e.Locales, DelCatalogo = e.DelCatalogo - 1, Ms = e.Ms, De = e.De, AlbumsDeXp = e.AlbumsDeXp, GenSig = e.GenSig, Mano = e.Mano, Paginas = e.Paginas, OcultosN = rocolaOsPgOcultos.Count, Excluidos = e.Excluidos, SinPortada = e.SinPortada, Faltan = e.Faltan };
                rocolaOsPgListas[k] = n;
                // (revision) el elegido sigue en el mismo disco, salvo que eso lo saque de la pagina que se ve (entonces, la misma casilla)
                if (e.Letra == currentLetter && selAlbumIndex > i && (selAlbumIndex - 1) / PageSize == page) selAlbumIndex--;
            }
            RocolaOsPgPublica();
            if (panelSongs != null && RocolaOsPgLetraSuya(currentLetter)) RefreshAlbums();   // (barrido 70: tambien con un disco abierto; el escondido suele ser ese)
        }

        // ================================================================= g45: las letras ============================================
        // (desde g45, LetrasVisibles) LAS LETRAS QUE TRAE EL CATALOGO, aunque no tengas nada en ellas, en su sitio del abecedario
        private string RocolaOsPgLetras(string deXp)
        {
            if (!rocolaOsPgArrancada || letterAvailable == null) return deXp;
            if (!RocolaOsPgVa)
            {
                // (sin la llave o sin el catalogo despues de haberlos tenido: fuera las letras que solo traia el catalogo)
                bool quitada = false;
                foreach (char c in LetrasOrden)
                {
                    List<Album> l;
                    if (RocolaOsPgLetraSuya(c) && letterAvailable.Contains(c) && (!byLetter.TryGetValue(c, out l) || l == null || l.Count == 0)) { letterAvailable.Remove(c); quitada = true; }
                }
                if (!quitada) return deXp;
                StringBuilder sq = new StringBuilder(LetrasOrden.Length);
                foreach (char c in LetrasOrden) if (letterAvailable.Contains(c)) sq.Append(c);
                return sq.Length > 0 ? sq.ToString() : "#";
            }
            bool nueva = false;
            foreach (char c in rocolaOsPgCat.Bloques.Keys) if (rocolaOsPgCat.Bloques[c][3] > 0 && letterAvailable.Add(c)) nueva = true;
            if (!nueva && deXp != "#") return deXp;
            StringBuilder sb = new StringBuilder(LetrasOrden.Length);
            foreach (char c in LetrasOrden) if (letterAvailable.Contains(c)) sb.Append(c);
            return sb.Length > 0 ? sb.ToString() : "#";
        }

        // ================================================================= el estado ===================================================
        private void RocolaOsPgVivo(StringBuilder sb)
        {
            if (!rocolaOsPgArrancada) return;
            RocolaOsPgCatalogo c = rocolaOsPgCat;
            sb.Append("pared=").Append(c == null ? "sin catalogo" : c.Discos.ToString(CultureInfo.InvariantCulture) + " discos del catalogo").Append('\n');
        }
        private static void RocolaOsPgPercentiles(StringBuilder sb, string nombre, int[] h)
        {
            long n = 0; foreach (int v in h) n += v;
            sb.Append(nombre).Append("_cuadros=").Append(n.ToString(CultureInfo.InvariantCulture)).Append('\n');
            if (n == 0) return;
            double[] ps = { 0.50, 0.95, 0.99 };
            string[] nom = { "p50", "p95", "p99" };
            for (int k = 0; k < ps.Length; k++)
            {
                long meta = (long)Math.Ceiling(n * ps[k]), acc = 0;
                for (int i = 0; i < h.Length; i++) { acc += h[i]; if (acc >= meta) { sb.Append(nombre).Append('_').Append(nom[k]).Append("_ms=").Append(i.ToString(CultureInfo.InvariantCulture)).Append('\n'); break; } }
            }
            int max = 0; for (int i = h.Length - 1; i >= 0; i--) if (h[i] > 0) { max = i; break; }
            long lentos50 = 0, lentos100 = 0; for (int i = 51; i < h.Length; i++) { lentos50 += h[i]; if (i > 100) lentos100 += h[i]; }
            sb.Append(nombre).Append("_max_ms=").Append(max.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append(nombre).Append("_de_mas_de_50ms=").Append(lentos50.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append(nombre).Append("_de_mas_de_100ms=").Append(lentos100.ToString(CultureInfo.InvariantCulture)).Append('\n');
        }
        private long rocolaOsPgUltimaEscrituraMs;
        // (la 55, B12) EL ESTADO DE LA PARED SIN MEMORIA NUEVA: el texto se arma cada 2 s en un StringBuilder que no se tira (antes: uno nuevo, sus cadenas de cada numero,
        // el texto entero, y otro texto entero sin las dos lineas que siempre cambian, para compararlos: unos 15-20 KB cada vez, la mitad de lo que pedia el latido). Las
        // dos lineas que siempre cambian (memoria_mb y gc_mb) van al FINAL (quien lo lee las busca por su nombre), asi lo estable se compara en sitio con lo ultimo escrito
        // (una copia en un arreglo que solo crece) y esas dos lineas solo se arman, con su lectura de /proc, cuando de verdad se va a escribir (como mucho cada 60 s).
        private static readonly StringBuilder rocolaOsPgSb = new StringBuilder(4096);
        private static string rocolaOsPgRuta, rocolaOsPgRutaT; private static char[] rocolaOsPgEscrito = new char[0];
        private static char[] rocolaOsPgPrevio = new char[0]; private static int rocolaOsPgPrevioLargo = -1;
        private static bool RocolaOsPgIgualAlPrevio(StringBuilder sb)
        {
            if (rocolaOsPgPrevioLargo != sb.Length) return false;
            int o = 0;
            foreach (ReadOnlyMemory<char> t in sb.GetChunks())
            {
                if (!t.Span.SequenceEqual(new ReadOnlySpan<char>(rocolaOsPgPrevio, o, t.Length))) return false;
                o += t.Length;
            }
            return true;
        }
        private void RocolaOsPgEscribeEstado()
        {
            try
            {
                lock (rocolaOsPgSb)
                {
                RocolaOsPgCatalogo c = rocolaOsPgCat;
                StringBuilder sb = rocolaOsPgSb; sb.Clear();
                sb.Append("catalogo=").Append(RocolaOsPgDescarga.Estado).Append('\n');
                if (c != null) sb.Append("catalogo_fecha=").Append(c.Fecha).Append("\ncatalogo_discos=").Append(c.Discos).Append("\ncatalogo_kb=").Append(c.Datos.Length / 1024).Append('\n');
                sb.Append("catalogo_mirados=").Append(Interlocked.Read(ref RocolaOsPgDescarga.Mirados)).Append("\ncatalogo_bajados=").Append(Interlocked.Read(ref RocolaOsPgDescarga.Bajados)).Append('\n');
                sb.Append("va=").Append(RocolaOsPgVa ? "si" : "no").Append('\n');
                sb.Append("letra=").Append(currentLetter).Append("\npagina=").Append(page).Append("\nelegido=").Append(selAlbumIndex).Append('\n');
                RocolaOsPgLetra m = RocolaOsPgMirada();
                if (m != null)
                {
                    sb.Append("paginas=").Append((m.Lista.Count + PageSize - 1) / PageSize).Append('\n');
                    Album a = selAlbumIndex >= 0 && selAlbumIndex < m.Lista.Count ? m.Lista[selAlbumIndex] : null;
                    if (a != null) sb.Append("elegido_disco=").Append(a.Artist).Append(" - ").Append(a.Name).Append('\n');
                    sb.Append("pastilla=").Append(selAlbumIndex >= 0 && selAlbumIndex < m.Generos.Length ? m.Generos[selAlbumIndex] ?? "" : "").Append('\n');
                    int conP = 0, ini = page * PageSize;
                    for (int i = ini; i < ini + PageSize && i < m.Lista.Count; i++) if (m.Generos[i] != null) conP++;
                    sb.Append("pagina_con_pastilla=").Append(conP).Append("\nletra_con_pastilla=").Append(m.Pastillas.Count).Append('\n');
                }
                else sb.Append("pastilla=\n");
                sb.Append("vista=").Append(rocolaOsPgVista == null ? 0 : rocolaOsPgVista.Length).Append("\ncasillas_con_pastilla=").Append(Interlocked.Read(ref rocolaOsPgHorneadas)).Append('\n');
                sb.Append("en_memoria=");
                if (rocolaOsPgListas != null) foreach (RocolaOsPgLetra e in rocolaOsPgListas) sb.Append(e.Letra);
                sb.Append('\n');
                sb.Append("canceladas=").Append(rocolaOsPgCanceladas).Append("\narmadas=").Append(rocolaOsPgArmadas).Append("\narmada_ms_max=").Append(rocolaOsPgArmadasMsMax).Append('\n');
                sb.Append("cambiadas_mirando=").Append(rocolaOsPgCambios).Append("\npaginas_vistas=").Append(rocolaOsPgCambiosPagina).Append('\n');
                sb.Append("ocultos=").Append(rocolaOsPgOcultos != null ? rocolaOsPgOcultos.Count : 0).Append('\n');
                sb.Append("portadas_pedidas=").Append(Interlocked.Read(ref RocolaOsPgPortadas.Pedidas))
                  .Append("\nportadas_bajadas=").Append(Interlocked.Read(ref RocolaOsPgPortadas.Bajadas))
                  .Append("\nportadas_sin=").Append(Interlocked.Read(ref RocolaOsPgPortadas.NoTienen))
                  .Append("\nportadas_fallidas=").Append(Interlocked.Read(ref RocolaOsPgPortadas.Fallidas))
                  .Append("\nportadas_dejadas=").Append(Interlocked.Read(ref RocolaOsPgPortadas.Dejadas))
                  .Append("\nportadas_borradas=").Append(Interlocked.Read(ref RocolaOsPgPortadas.Borradas))
                  .Append("\nportadas_mb=").Append(CultureInfo.InvariantCulture, $"{RocolaOsPgPortadas.BytesEnDisco / 1024.0 / 1024.0:0.0}").Append('\n');
                // (27-11-2026) lo que no entra y las portadas a la mano (el paquete, la cache y el relleno)
                sb.Append("excluidos=").Append(rocolaOsPgExcluidos).Append("\nesperando_portada=").Append(rocolaOsPgSinMano)
                  .Append("\npaquete=").Append(RocolaOsPgPaquete.Estado).Append("\npaquete_portadas=").Append(RocolaOsPgPaquete.Discos)
                  .Append("\npaquete_partes=").Append(RocolaOsPgPaquete.Partes).Append("\npaquete_bajadas=").Append(Interlocked.Read(ref RocolaOsPgPaquete.Bajados))
                  .Append("\npaquete_extraidas=").Append(Interlocked.Read(ref RocolaOsPgPaquete.Extraidas))
                  .Append("\nrelleno_encargadas=").Append(Interlocked.Read(ref RocolaOsPgRelleno.Encargadas))
                  .Append("\nrelleno_bajadas=").Append(Interlocked.Read(ref RocolaOsPgRelleno.Bajadas))
                  .Append("\nrelleno_sin_portada=").Append(Interlocked.Read(ref RocolaOsPgRelleno.Sin404)).Append('\n');
                long api = RocolaOsSpotifyCatalogoApi.Peticiones;
                sb.Append("api_peticiones=").Append(api).Append('\n');
                sb.Append("memoria_mb_max=").Append(rocolaOsPgMemMax / 1048576).Append("\ngc_mb_max=").Append(rocolaOsPgGcMax / 1048576).Append("\nvivo_mb_max=").Append(rocolaOsPgVivoMax / 1048576).Append('\n');
                if (rocolaOsPgCuadros != null) RocolaOsPgPercentiles(sb, "hojeo", rocolaOsPgCuadrosHojeo);
                RocolaOsPgMide.Escribe(sb);   // (solo con ROCOLA_PARED_MIDE_CPU=1)
                // (30-11-2026, rendimiento) solo se escribe si el texto cambio desde lo ultimo escrito (mismas claves; sigue como mucho cada 2 s)
                // (2-12-2026, F5) «memoria_mb» y «gc_mb» cambian siempre: se comparan SIN esas dos lineas y se escribe con ellas al menos cada 60 s (con las medidas de cuadros de las pruebas, todo como antes).
                // (la 60, 24-12-2026) EN EL BAR NUNCA SE CALLABA: «con las medidas de cuadros» valia siempre, porque con Spotify encendido los cuadros se cuentan siempre, y el
                // archivo se rehacia entero cada 2 s desde el hilo de la pantalla (17 veces en 35 s con la rocola quieta) solo porque habia mas cuadros contados. Ahora las medidas
                // «todos_*» son de las que siempre cambian: van al final con la memoria, y con ellas a solas se escribe cada 60 s. Las del hojeo (cambian al pasar paginas) cuentan
                // como lo demas: en cuanto alguien toca algo, sale todo al dia. Sin Spotify (ROCOLA_PARED_MIDE=1, solo pruebas), cada 2 s como antes.
                bool conCuadros = rocolaOsPgSoloMide || rocolaOsPgMideCuadros;
                int largoEstable = sb.Length;
                if (!conCuadros && RocolaOsPgIgualAlPrevio(sb) && Environment.TickCount64 - rocolaOsPgUltimaEscrituraMs < 60000) return;
                if (!conCuadros)
                {   // lo estable de esta vez, para la comparacion de la siguiente
                    if (rocolaOsPgPrevio.Length < largoEstable) rocolaOsPgPrevio = new char[largoEstable + 1024];
                    sb.CopyTo(0, rocolaOsPgPrevio, 0, largoEstable); rocolaOsPgPrevioLargo = largoEstable;
                }
                if (rocolaOsPgCuadros != null) RocolaOsPgPercentiles(sb, "todos", rocolaOsPgCuadros);
                sb.Append("memoria_mb=").Append(RocolaOsLecturaBarata.WorkingSet() / 1048576).Append("\ngc_mb=").Append(GC.GetTotalMemory(false) / 1048576).Append('\n');
                if (rocolaOsPgRuta == null)
                {
                    string dir = RocolaOs.Run("rocola-xp/pared");
                    Directory.CreateDirectory(dir);
                    rocolaOsPgRuta = Path.Combine(dir, "estado"); rocolaOsPgRutaT = rocolaOsPgRuta + ".t";
                }
                int largoTodo = sb.Length;
                if (rocolaOsPgEscrito.Length < largoTodo) rocolaOsPgEscrito = new char[largoTodo + 2048];
                sb.CopyTo(0, rocolaOsPgEscrito, 0, largoTodo);
                try { File.WriteAllText(rocolaOsPgRutaT, new ReadOnlySpan<char>(rocolaOsPgEscrito, 0, largoTodo)); }
                catch (DirectoryNotFoundException) { rocolaOsPgRuta = null; throw; }   // (si la carpeta de /run se fue, la siguiente vez se hace otra vez)
                File.Move(rocolaOsPgRutaT, rocolaOsPgRuta, true);
                rocolaOsPgUltimaEscrituraMs = Environment.TickCount64;
                }
            }
            catch (Exception ex) { RocolaOs.Falla("pared_generos", "al escribir el estado", ex); }
        }
    }
}
