// EL INFINITO, LA PARTE DE LA FILA, EL LATIDO Y EL TELEFONO (la 59; el cerebro, RocolaOs.Infinito.cs).
//   - LA FUNCION «infinito» (encendida de fabrica: solo pone el boton ∞ en el telefono del dueno; el modo arranca apagado). La clave «infinito_on» es el
//     modo (lo enciende y lo apaga el boton; se recuerda tras un reinicio). Con la funcion apagada (infinito=0 en rocola_os.txt) la rocola queda como la 58.
//   - CUANDO ENTRA: con ∞ encendido y nada puesto a mano esperando en la fila (pagado o desde un telefono). El cerebro elige en su hilo (nice 19) en cuanto
//     empieza una cancion; la elegida se mete en la fila cuando a la que suena le quedan 25 s (asi el relevo sin pausa y el adelanto de Spotify ya la tienen
//     lista) o al momento si nada suena. Lo pagado manda: una del infinito que espera delante de algo puesto a mano se quita de la fila (si su relevo aun
//     no entro); la que ya suena acaba entera (la recomendacion que eligio el dueno el 21-12-2026). No se calla solo: solo con otro toque a ∞.
//   - COMO ENTRA: como la musica de la casa (sin AddItem): sin credito, sin lo mas sonado, sin el estado vivo (g1747 y g831: tras un apagon no vuelve) y
//     sin «no repetir la ultima» (g830). Marcada NoDevuelve (RocolaOs.TelefonoPedir.cs): si falla, si se salta o se quita, no se devuelve nada; la de
//     Spotify va con SinDevolver (RocolaOsSpotifyAbre).
//   - EL TELEFONO: el boton ∞ y «Sigue: ...» en «Pedir música» (solo el del dueno: el encargado recibe 403, RocolaOs.Telefono55Seguro.cs); la orden
//     POST api/pedir/infinito con on=1 u on=0; el estado «inf» en «pedir».
//   - SPOTIFY: «lo mejor de ARTISTA» (1 peticion por artista, guardada por el catalogo) y la busqueda de una de su lista (solo si se elige); como mucho 30
//     por hora y una cada 3 s; nada con el freno del 429, sin red o sin llave (entonces solo tu musica). infinito_spotify=0: solo tu musica.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        internal const string RocolaOsInfFuncion = "infinito", RocolaOsInfClaveOn = "infinito_on", RocolaOsInfClaveNavidad = "infinito_navidad_cada", RocolaOsInfClaveSpotify = "infinito_spotify", RocolaOsInfClaveAnimo = "infinito_animo";
        internal const string RocolaOsInfArchivoHistorial = "rocola_infinito_historial.txt";
        private const int RocolaOsInfEntraSeg = 25, RocolaOsInfHistorialMs = 12 * 3600 * 1000, RocolaOsInfHistorialMax = 400, RocolaOsInfRecientesMs = 3 * 3600 * 1000, RocolaOsInfIndiceVidaMs = 6 * 3600 * 1000;
        private const int RocolaOsInfSpotifyHora = 30, RocolaOsInfSpotifyEntreMs = 3000, RocolaOsInfEsperaMs = 8000;

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsInfRegistra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsInfFuncion,
                Que = "el infinito (la 59): con el boton ∞ del telefono del dueno, la rocola sigue sola con canciones parecidas a las que el puso en la fila y a sus gustos (sin creditos; lo pagado manda)",
                DeFabrica = true,
                Claves = new RocolaOsClave[]
                {
                    RocolaOsClave.SiNo(RocolaOsInfClaveOn, false, true, "el modo infinito encendido (lo cambia el boton ∞ del telefono del dueno; se recuerda tras un reinicio)"),
                    RocolaOsClave.Entero(RocolaOsInfClaveNavidad, 10, 0, 100, true, "en diciembre, una navidena del estilo de «Last Christmas» cada tantas canciones del infinito (0 = ninguna)"),
                    RocolaOsClave.SiNo(RocolaOsInfClaveSpotify, true, true, "el infinito tambien con canciones de Spotify (con su tope por hora); 0 = solo tu musica"),
                    RocolaOsClave.Entero(RocolaOsInfClaveAnimo, 0, 0, 3, true, "el animo del infinito (el boton del telefono): 0 sigue la intensidad de lo que suena, 1 mas tranquilo, 2 mas movido, 3 fiesta (sube y descansa)"),
                    RocolaOsClave.Texto(RocolaOsInfClaveRumbo, "", null, true, "el rumbo que escogio el dueno («¿Con que empezamos?»): ambiente|hora"),
                },
                Latido = f => f.RocolaOsInfLatido(),
                Vivo = (f, sb) => f.RocolaOsInfVivo(sb),
                ParaAlCerrar = r => { rocolaOsInfParar = true; Form1 f = RocolaOs.LaRocola; if (f != null) f.rocolaOsInfDespierta.Set(); },
            });
        }

        private static bool RocolaOsInfVa { get { return RocolaOs.Activo && RocolaOs.Encendida(RocolaOsInfFuncion); } }
        internal static bool RocolaOsInfEncendido { get { return RocolaOsInfVa && RocolaOsInfOnConF12; } }
        // (la 59, infinito-7) EL ∞ SOLO VALE CON «PEDIR MUSICA DESDE EL TELEFONO» (F12) ENCENDIDO: su unico boton esta en la pagina de pedir del telefono.
        // Con F12 apagado en Ctrl+F3 -> Telefono la pagina ya no lo ensena y la orden da 404, y antes el ∞ seguia poniendo canciones sin creditos para
        // siempre (tambien tras un reinicio, porque infinito_on se recuerda). Ahora cuenta como apagado (lo suyo sale de la fila); infinito_on no se toca:
        // al volver a prender F12 sigue como lo dejo el dueno.
        private static bool RocolaOsInfOnConF12 { get { return RocolaOsInfOn && RocolaOsTelefonoPedir.Activa; } }
        private bool rocolaOsInfSinF12Dicho;

        // ================================================================== las marcas
        private static readonly ConditionalWeakTable<PlayItem, InfPieza> rocolaOsInfMarcas = new ConditionalWeakTable<PlayItem, InfPieza>();
        private static bool RocolaOsInfEs(PlayItem it) { InfPieza p; return it != null && rocolaOsInfMarcas.TryGetValue(it, out p); }
        // (la 59, fiesta-9) SI LA ROCOLA SE REABRE (memoria, cuelgue) SIGUE LA MISMA CANCION. De lo del infinito se guarda en el estado vivo SOLO la MP3 que
        // suena, con la letra «I»: al volver sigue (desde el principio, como todo), marcada otra vez como suya, sin devolver nada y sin crear credito. Lo que
        // espera en la fila no se guarda. Una de Spotify tampoco (al volver no se puede armar): el infinito escoge otra. Con el ∞ apagado al volver, no sigue.
        private bool RocolaOsInfSeGuarda(PlayItem it)
        {
            return ReferenceEquals(it, nowPlaying) && !it.IsVideo && it.Song != null && !RocolaOsSpotify.EsUriDeCancion(it.Song.Path)
                && !queue.Contains(it) && EstadoPorRestaurar() == null;   // (con lo de antes sin restaurar iria como «cola=»: no)
        }
        // (RestoreState, por RocolaOsTfRestaura) null: el ∞ esta apagado y no sigue
        private PlayItem RocolaOsInfRestaura(PlayItem it)
        {
            if (it == null || it.Song == null || !RocolaOsInfEncendido) return null;
            Track t = it.Song;
            InfPieza x = new InfPieza { Titulo = t.Title ?? "", Artista = t.Artist ?? "", ArtKey = RocolaOsInfArtKey(t.Artist ?? ""), TitKey = RocolaOsInfTitKey(t.Title ?? ""), GeneroCrudo = t.Genre ?? "", Ruta = t.Path, T = t };
            TfDe(it, true).NoDevuelve = true;
            rocolaOsInfMarcas.AddOrUpdate(it, x);
            RocolaOs.Apunta(RocolaOsInfFuncion, "tras reabrir sigue «" + x.Titulo + "» de «" + x.Artista + "» (sin creditos)");
            return it;
        }

        // (la 59, infinito-4) LO QUE PUSO EL INFINITO NO DEVUELVE NADA SI FALLA, POR SU LUGAR DE LA FILA: su marca (TfDe(it, true).NoDevuelve, al ponerla)
        // pasa a su fuente de Spotify cuando se arma su cadena (RocolaOsTfMarcaLector, g1751 y g1752). Antes era un conjunto de uris: una pagada con la
        // misma uri que la del infinito que sonaba se abria sin devolver (el cliente perdia su credito si fallaba) y una del infinito que se quitaba y
        // volvia con «Deshacer» ya no estaba en el conjunto (si fallaba, regalaba un credito).

        // ================================================================== lo que sono (las ultimas 12 h; se guarda para un reinicio a media fiesta)
        private sealed class InfVisto { internal string Clave = "", Llave = "", ArtKey = "", TitKey = "", Titulo = "", Artista = "", GeneroCrudo = ""; internal long Ms; internal bool Manual, DeInf, Spotify, Pensada; }
        private readonly List<InfVisto> rocolaOsInfVistos = new List<InfVisto>();
        private PlayItem rocolaOsInfVisto;
        private long rocolaOsInfVistoMs; private double rocolaOsInfVistoDura;
        private bool rocolaOsInfHistLeido;
        // LO QUE EL DUENO SALTO O QUITO (como el «no me gusta» de las plataformas): su artista no vuelve en 2 h y el animo se corre un poco al otro lado
        private readonly Dictionary<string, long> rocolaOsInfRechazados = new Dictionary<string, long>(StringComparer.Ordinal);
        private double rocolaOsInfSesgo;
        private const int RocolaOsInfSaltoSeg = 45, RocolaOsInfRechazoMs = 2 * 3600 * 1000;
        private int rocolaOsInfDesdeNavidena = -1;
        private int rocolaOsInfPuestas, rocolaOsInfQuitadas;

        // ================================================================== lo compartido con el hilo del cerebro
        private readonly object rocolaOsInfCerrojo = new object();
        private InfPedido rocolaOsInfPedido;           // lo que espera el hilo
        // (infinito-3) LAS PENSADAS: hasta 5, en orden. La primera ya trae su cancion de Spotify; las demas se buscan cuando les toca ser la primera
        // (una busqueda por cancion que suena, como antes). Saltar una no deja la rocola callada: entra la siguiente. Se vuelven a pensar si alguien
        // pone algo o cambia el animo.
        private const int RocolaOsInfPensadasMax = 5;
        private readonly List<InfEleccion> rocolaOsInfPensadas = new List<InfEleccion>();
        private string rocolaOsInfPensadasFirma = "";
        private int rocolaOsInfPensadasVez;            // cambia cada vez que se tiran (lo que se pensaba antes ya no entra)
        private bool rocolaOsInfDebePedir = true;      // una vez por cancion: «lo mejor de ARTISTA» de Spotify
        private readonly HashSet<string> rocolaOsInfTachadas = new HashSet<string>(StringComparer.Ordinal);   // quitadas de la lista o que no pudieron entrar
        private bool rocolaOsInfPensando;
        private string rocolaOsInfAviso = "";
        private Thread rocolaOsInfHilo;
        private readonly AutoResetEvent rocolaOsInfDespierta = new AutoResetEvent(false);
        private static volatile bool rocolaOsInfParar;
        private bool rocolaOsInfSinBib;   // (la 68) lo ultimo se encargo antes de que tu musica estuviera en el indice del buscador
        private int rocolaOsInfIxVer = int.MinValue; private long rocolaOsInfIxMs;
        private volatile int rocolaOsInfIxAnios = -1;   // (la 68) con que años se armo el indice (RocolaOsAnios.Cambios); -1 = no hay
        private static long rocolaOsInfPedidasSpotify, rocolaOsInfBuscadas;

        // ================================================================== EL LATIDO (cada segundo, en el hilo de la pantalla)
        private void RocolaOsInfLatido()
        {
            bool volver = RocolaOsEstadoVuelve();   // (la 65, A-1: RocolaOs.EstadoVivo.cs)
            if (!RocolaOsInfVa) return;
            if (!rocolaOsInfHistLeido) { rocolaOsInfHistLeido = true; RocolaOsInfLeeHistorial(); }
            RocolaOsInfMiraLoQueSuena();
            bool on = RocolaOsInfOnConF12;
            bool sinF12 = RocolaOsInfOn && !RocolaOsTelefonoPedir.Activa;
            if (sinF12 != rocolaOsInfSinF12Dicho)
            {
                rocolaOsInfSinF12Dicho = sinF12;
                if (sinF12) RocolaOs.Apunta(RocolaOsInfFuncion, "el ∞ esta encendido pero «Pedir musica desde el telefono» esta apagado (Ctrl+F3 -> Telefono): no pone nada hasta que se vuelva a prender");
                else if (RocolaOsTelefonoPedir.Activa) RocolaOs.Apunta(RocolaOsInfFuncion, "«Pedir musica desde el telefono» otra vez encendido: el ∞ sigue como lo dejo el dueno");
            }
            if (!on) { RocolaOsInfQuitaDeLaFila(false, sinF12 ? "«Pedir musica desde el telefono» esta apagado" : "se apago el infinito"); RocolaOsInfTiraPensadas(true); rocolaOsInfIxVer = int.MinValue; rocolaOsInfIxAnios = -1; return; }
            // (la 68) el indice se armo sin los años (aun se leian) o con los de antes de copiar musica: al llegar los buenos se rehace UNA vez, de fondo, y lo
            // pensado con el viejo se tira (una banda de despues de 2008 podia pasar por el año de su artista). La fila y los creditos no se tocan
            int anios = RocolaOsAnios.Cambios;
            if (rocolaOsInfIxAnios >= 0 && rocolaOsInfIxAnios != anios)
            {
                rocolaOsInfIxAnios = anios; rocolaOsInfIxVer = int.MinValue; rocolaOsInfRepuesto = null; RocolaOsInfTiraPensadas(false);
                rocolaOsInfFalloFirma = ""; rocolaOsInfFalloHasta = 0;   // (si no habia mas que pensar, no se espera el reintento: se encarga ya)
                RocolaOs.Apunta(RocolaOsInfFuncion, "ya se leyeron los años: el indice se rehace");
            }
            if (startupReadPending || libBuilding) return;
            if (volver) { RocolaOsInfQuitaDeLaFila(false, "faltan de recuperar los creditos y la fila de antes"); return; }
            // 1. LO PAGADO MANDA: lo del infinito que espera delante de algo puesto a mano sale de la fila
            bool hayManual = false, hayInf = false;
            foreach (PlayItem q in queue) { if (q == null) continue; if (RocolaOsInfEs(q)) hayInf = true; else if (!RocolaOsSpEsperaBloqueada(q)) hayManual = true; }   // (D1: las de Spotify que esperan no detienen al infinito)
            if (hayManual && hayInf) { RocolaOsInfQuitaDeLaFila(true, "lo puesto a mano va antes"); hayInf = false; foreach (PlayItem q in queue) if (RocolaOsInfEs(q)) hayInf = true; }
            // (desde cuando esta callada: el cerebro le da poco tiempo a Spotify)
            if (nowPlaying != null || hayManual || hayInf) Volatile.Write(ref rocolaOsInfCalladaMs, 0L);
            else if (Volatile.Read(ref rocolaOsInfCalladaMs) == 0) Volatile.Write(ref rocolaOsInfCalladaMs, Environment.TickCount64);
            if (hayManual || hayInf) return;
            // (la 59) con repetir encendido el infinito espera. (la 65) Repitiendo una suya no mete otra, pero la sigue pensando: al saltarla o quitar «Repetir» ya la tiene
            bool repite = RocolaOsC59Repitiendo();
            if (repite && !RocolaOsInfEs(nowPlaying)) return;
            // 2. CUANTO LE FALTA A LA QUE SUENA
            double resta = RocolaOsInfResta();
            PlayItem n = nowPlaying;
            string firma = RocolaOsInfFirma();
            bool tiempo = n == null || (resta >= 0 && resta <= RocolaOsInfEntraSeg) || (n.IsVideo == false && resta < 0);
            bool pensando, viejas, hay; InfEleccion lista = null; int cuantas; bool falta;
            lock (rocolaOsInfCerrojo)
            {
                pensando = rocolaOsInfPensando; hay = rocolaOsInfPensadas.Count > 0;
                viejas = hay && rocolaOsInfPensadasFirma != firma;
            }
            // (ya no va con lo que se puso: se piensan otra vez, si queda tiempo)
            // (la 59) sin nada sonando tambien, aunque ya este pensando otra (esa ya no sirve y la suelta): antes tomaba la primera de la lista vieja
            if (viejas && (n == null || (resta < 0 || resta > 12) && !pensando)) { RocolaOsInfTiraPensadas(false); RocolaOsInfPide(firma); return; }
            RocolaOsInfSacaLasQueNoCaben();   // (despues de soltar las viejas: si las viejas se quedaran sin ninguna, nadie soltaria lo que se esta pensando y esperaria callada)
            // (fiesta-4) si la suya de Spotify no sono, o ya no hay red: de tu musica
            if (tiempo && !repite) lista = RocolaOsInfSinSpotify() ? RocolaOsInfTomaDeLaTuya() : RocolaOsInfTomaLista(null);
            if (lista != null)
            {
                InfEleccion rep;
                if (RocolaOsInfPone(lista)) rocolaOsInfRepuesto = lista.Repuesto;
                else if ((rep = RocolaOsInfTomaRepuesto(lista)) == null || !RocolaOsInfPone(rep)) { if (lista.Pieza.Ruta != null) rocolaOsInfTachadas.Add(lista.Pieza.Clave); }
                return;
            }
            // (lo que se piensa ya no sirve -al saltarla se tiran las pensadas- y la rocola esta callada: antes se esperaba a que acabara para encargar la buena.
            // Se encarga ya, una sola vez: el cerebro suelta la vieja en cuanto ve el pedido nuevo)
            bool deMas; lock (rocolaOsInfCerrojo) deMas = pensando && rocolaOsInfPedido == null && rocolaOsInfVezPensando != rocolaOsInfPensadasVez;
            if (n == null && deMas) { RocolaOsInfPide(firma); return; }
            bool sinBuscar;   // (la primera aun no tiene su cancion de Spotify: se busca ya, sin esperar al reintento)
            lock (rocolaOsInfCerrojo) { cuantas = rocolaOsInfPensadas.Count; falta = cuantas < RocolaOsInfPensadasMax; sinBuscar = cuantas > 0 && rocolaOsInfPensadas[0].Pieza.PorResolver; }
            // (si la ultima vez no hubo que poner, se vuelve a intentar cada 10 s -o al cambiar lo que suena-, no cada segundo)
            // (la 68) lo ultimo se penso sin tu musica (el indice del buscador aun se armaba): ya esta, no se espera el reintento
            if (!pensando && rocolaOsInfSinBib && rocolaOsB2Items != null) { rocolaOsInfSinBib = false; rocolaOsInfFalloFirma = ""; rocolaOsInfFalloHasta = 0; }
            string fallo = firma + "|" + (n != null ? n.PathKey() : "-");
            if (!pensando && (sinBuscar || falta && (fallo != rocolaOsInfFalloFirma || Environment.TickCount64 >= rocolaOsInfFalloHasta))) RocolaOsInfPide(firma);
        }
        // saca la primera pensada que ya puede sonar (o la de esa clave, aunque no sea la primera)
        private InfEleccion RocolaOsInfTomaLista(string clave)
        {
            lock (rocolaOsInfCerrojo)
                for (int i = 0; i < rocolaOsInfPensadas.Count; i++)
                {
                    InfEleccion e = rocolaOsInfPensadas[i];
                    if (e.Pieza.PorResolver || (clave != null && e.Pieza.Clave != clave)) continue;
                    rocolaOsInfPensadas.RemoveAt(i);
                    return e;
                }
            return null;
        }
        // (fiesta-4) SIN SPOTIFY: la de repuesto de la que no sono, si no la primera pensada de tu musica, si no el repuesto de una de Spotify pensada; si no hay
        // ninguna, se tiran las pensadas y se piensan otra vez (el pedido ya va sin Spotify). La que sale no se queda tambien entre las pensadas.
        private InfEleccion RocolaOsInfTomaDeLaTuya()
        {
            InfEleccion e = rocolaOsInfRepuesto; rocolaOsInfRepuesto = null; bool hay;
            if (RocolaOsInfYaNo(e)) e = null;
            lock (rocolaOsInfCerrojo)
            {
                for (int i = 0; e == null && i < rocolaOsInfPensadas.Count; i++) if (rocolaOsInfPensadas[i].Pieza.Ruta != null) { e = rocolaOsInfPensadas[i]; rocolaOsInfPensadas.RemoveAt(i); }
                for (int i = 0; e == null && i < rocolaOsInfPensadas.Count; i++) if (!RocolaOsInfYaNo(rocolaOsInfPensadas[i].Repuesto)) { e = rocolaOsInfPensadas[i].Repuesto; rocolaOsInfPensadas.RemoveAt(i); }
                if (e != null) for (int i = rocolaOsInfPensadas.Count - 1; i >= 0; i--) if (rocolaOsInfPensadas[i].Pieza.Clave == e.Pieza.Clave) rocolaOsInfPensadas.RemoveAt(i);
                if (e != null) rocolaOsInfPensadasVez++;   // (lo que se este pensando no sabe de esta: podia escogerla otra vez y sonar dos veces seguidas)
                hay = rocolaOsInfPensadas.Count > 0;
            }
            if (e == null && hay) RocolaOsInfTiraPensadas(false);
            return e;
        }
        // (la 59) la de repuesto de una de Spotify que no pudo entrar: null si ya no vale; si entra, deja de estar tambien entre las pensadas
        private InfEleccion RocolaOsInfTomaRepuesto(InfEleccion de)
        {
            InfEleccion e = de.Repuesto; if (RocolaOsInfYaNo(e)) return null;
            lock (rocolaOsInfCerrojo) { rocolaOsInfPensadas.RemoveAll(p => p.Pieza.Clave == e.Pieza.Clave); rocolaOsInfPensadasVez++; }
            return e;
        }
        // (la 59) una de repuesto se penso hace rato: ya no vale si sono desde entonces (12 h) o si el dueno la quito de la lista, rechazo a su artista o dijo «Esta no»
        private bool RocolaOsInfYaNo(InfEleccion e)
        {
            if (e == null || rocolaOsInfTachadas.Contains(e.Pieza.Clave)) return true;
            string canta = RocolaOsInfCanta(e.Pieza);
            foreach (InfNo n in RocolaOsInfNoLista()) if ((n.Clave == e.Pieza.ArtKey || n.Clave == e.Pieza.Clave || n.Clave == canta) && (n.Que != "hoy" || n.Dia == RocolaOsInfHoy)) return true;
            long hasta; if (rocolaOsInfRechazados.TryGetValue(e.Pieza.ArtKey, out hasta) && Environment.TickCount64 < hasta) return true;
            long corte = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - RocolaOsInfHistorialMs;
            foreach (InfVisto v in rocolaOsInfVistos) if (v.Ms >= corte && (v.Clave == e.Pieza.Clave || v.Llave == e.Pieza.Ruta)) return true;
            return false;
        }
        private void RocolaOsInfTiraPensadas(bool tambienElPedido)
        {
            lock (rocolaOsInfCerrojo) { rocolaOsInfPensadas.Clear(); rocolaOsInfPensadasVez++; if (tambienElPedido) rocolaOsInfPedido = null; }
        }

        // (infinito-3) para el celular: quitar una de las pensadas y tomar una (subirla a la fila)
        internal bool RocolaOsInfSiguienteQuita(string clave)
        {
            lock (rocolaOsInfCerrojo)
            {
                if (rocolaOsInfPensadas.RemoveAll(p => p.Pieza.Clave == clave) == 0) return false;
                rocolaOsInfTachadas.Add(clave); return true;
            }
        }
        // las pensadas de tu musica que RocolaOsInfPone no dejaria entrar (danada, o fuera de 1:30 a 8 min) salen de la lista al verlas, no cuando les toca: el celular
        // las ensenaba y al subirlas decia «Esa no se pudo poner». En el hilo de la pantalla (la duracion es la que XP ya sabe); cada una se mira una vez
        private void RocolaOsInfSacaLasQueNoCaben()
        {
            lock (rocolaOsInfCerrojo)
                for (int i = rocolaOsInfPensadas.Count - 1; i >= 0; i--)
                {
                    InfEleccion e = rocolaOsInfPensadas[i];
                    if (e.Mirada) continue;
                    e.Mirada = true;
                    if (e.Pieza.Ruta == null || (e.Pieza.T != null && !EstaDanada(e.Pieza.T.Path) && !RocolaOsInfFueraDeTiempo(e.Pieza.T.Path))) continue;
                    rocolaOsInfPensadas.RemoveAt(i); rocolaOsInfTachadas.Add(e.Pieza.Clave);
                }
        }
        private bool RocolaOsInfFueraDeTiempo(string ruta) { double ms = SegundosDe(ruta) * 1000.0; return ms > 0 && (ms < RocolaOsInfMinMs || ms > RocolaOsInfMaxMs); }
        internal bool RocolaOsInfSiguienteToma(string clave)
        {
            InfEleccion e = RocolaOsInfTomaLista(clave);
            if (e != null) return RocolaOsInfPone(e);
            lock (rocolaOsInfCerrojo)   // (aun sin su cancion de Spotify: pasa a ser la primera y entra en cuanto se encuentre)
                for (int i = 0; i < rocolaOsInfPensadas.Count; i++)
                    if (rocolaOsInfPensadas[i].Pieza.Clave == clave) { e = rocolaOsInfPensadas[i]; rocolaOsInfPensadas.RemoveAt(i); rocolaOsInfPensadas.Insert(0, e); return true; }
            return false;
        }
        private string rocolaOsInfFalloFirma = ""; private long rocolaOsInfFalloHasta; private string rocolaOsInfFalloDicho = ""; private long rocolaOsInfFalloDichoMs;
        // cuanto le falta a la que suena, en segundos (-1: nada suena, es un video o no se sabe)
        private double RocolaOsInfResta()
        {
            PlayItem n = nowPlaying;
            if (n == null || n.IsVideo) return -1;
            try { IAudioSource r = reader; if (r != null && r.TotalTime.TotalSeconds > 1) return Math.Max(0, (r.TotalTime - r.CurrentTime).TotalSeconds); } catch { }
            return -1;
        }

        // la firma de lo puesto a mano (si cambia, las pensadas ya no van). No entra la que suena: si no, al empezar cada una del infinito se tirarian
        private string RocolaOsInfFirma()
        {
            long manual = 0;
            for (int i = rocolaOsInfVistos.Count - 1; i >= 0; i--) if (rocolaOsInfVistos[i].Manual) { manual = rocolaOsInfVistos[i].Ms; break; }
            return manual + "|" + RocolaOsInfAnimo + "|" + RocolaOs.Ajuste(RocolaOsInfClaveRumbo) + "|" + DateTime.Now.Month;
        }

        // ================================================================== lo que suena: al historial
        private void RocolaOsInfMiraLoQueSuena()
        {
            PlayItem n = nowPlaying;
            if (ReferenceEquals(n, rocolaOsInfVisto))
            {   // (su duracion, en cuanto se sabe: para distinguir un salto de un final)
                if (n != null && rocolaOsInfVistoDura <= 0 && !n.IsVideo) { try { IAudioSource r = reader; if (r != null) rocolaOsInfVistoDura = r.TotalTime.TotalSeconds; } catch { } }
                return;
            }
            // la de antes: ¿se salto una del infinito al poco de empezar?
            PlayItem antes = rocolaOsInfVisto;
            long ahoraMs = Environment.TickCount64;
            if (antes != null && RocolaOsInfEs(antes) && rocolaOsInfVistoMs != 0)
            {
                double sono = (ahoraMs - rocolaOsInfVistoMs) / 1000.0;
                if (sono < RocolaOsInfSaltoSeg && (rocolaOsInfVistoDura <= 0 || sono < rocolaOsInfVistoDura * 0.6))
                {
                    string noFue = RocolaOsInfNoFueSalto(antes, sono, antes.Song != null && EstaDanada(antes.Song.Path), queue);
                    if (noFue == null) RocolaOsInfRechaza(antes, "se salto a los " + sono.ToString("0", CultureInfo.InvariantCulture) + " s");
                    else RocolaOs.Apunta(RocolaOsInfFuncion, "«" + (antes.Song != null ? antes.Song.Title : "") + "» acabo a los " + sono.ToString("0", CultureInfo.InvariantCulture) + " s: " + noFue + " (no cuenta como un salto del dueno)");
                }
                else rocolaOsInfSesgo *= 0.85;   // (sono: lo aprendido de los saltos se va olvidando)
            }
            rocolaOsInfVisto = n; rocolaOsInfVistoMs = ahoraMs; rocolaOsInfVistoDura = 0;
            // (la 65) la repeticion de una suya no es otra cancion: no entra a lo que sono ni, si se salta, saca a su artista (ya sono entera)
            if (n != null && ReferenceEquals(n, c59CopiaInf)) { rocolaOsInfVistoMs = 0; return; }
            if (n == null || n.IsVideo || n.Song == null || string.IsNullOrEmpty(n.Song.Path)) return;
            if (RocolaOsCasaReg.Es(n)) return;
            InfVisto v = RocolaOsInfVistoDe(n.Song.Title, n.Song.Artist, n.Song.Path, n.Song.Genre);
            v.DeInf = RocolaOsInfEs(n); v.Manual = !v.DeInf;
            v.Ms = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            bool otraVez = rocolaOsInfVistos.Count > 0 && rocolaOsInfVistos[rocolaOsInfVistos.Count - 1].Llave == v.Llave;   // (al reabrir sigue la misma: ya se conto)
            RocolaOsInfRecuerda(rocolaOsInfVistos, v);
            // las navidenas: una puesta a mano tambien cuenta (la siguiente del infinito espera su turno)
            InfPieza comoPieza = new InfPieza { Titulo = v.Titulo, Disco = n.Song.Album ?? "", GeneroCrudo = v.GeneroCrudo, Genero = string.IsNullOrEmpty(v.GeneroCrudo) ? null : GenreLabel(v.GeneroCrudo) };
            if (RocolaOsInfEsNavidena(comoPieza)) rocolaOsInfDesdeNavidena = 0;
            else if (v.DeInf && rocolaOsInfDesdeNavidena >= 0 && !otraVez) rocolaOsInfDesdeNavidena++;
            if (RocolaOsInfEncendido) RocolaOsInfGuardaHistorial();
        }
        // (la 59, bug infinito-6) ¿la del infinito que acabo antes de tiempo NO la salto el dueno? Un fallo no es un «no me gusta»: un archivo que no abre, una de
        // Spotify que no empezo, que Soloist rechazo o que se corto (la apunta su fuente al acabar sola: RocolaOsInfFalloSpotify), menos de 2 s, o la que vuelve
        // a la fila (REGRESAR del telefono la pone otra vez al principio). Antes todas sacaban a su artista 2 h y movian el animo. null: si fue un salto.
        // (fiesta-4) SI UNA DE SPOTIFY DEL INFINITO NO SUENA, las siguientes son de tu musica hasta que una de Spotify suene (o vuelva el internet) o pasen
        // 10 minutos; y con cada eleccion de Spotify queda guardada la mejor de tu musica, para que entre al momento. SinRed: ya se sabe que no hay red (spotify-bug-3).
        internal const long RocolaOsInfSinSpotifyMs = 600000;
        private static long rocolaOsInfNoSonoMs;
        private static volatile string rocolaOsInfSuyaUri;
        private InfEleccion rocolaOsInfRepuesto;          // (solo el hilo de la pantalla)
        internal static void RocolaOsInfSpotifyNoSono(string uri)
        {
            string s = rocolaOsInfSuyaUri;
            if (s != null && uri == s) Volatile.Write(ref rocolaOsInfNoSonoMs, Math.Max(1, Environment.TickCount64));
        }
        internal static void RocolaOsInfSpotifyBien() { Volatile.Write(ref rocolaOsInfNoSonoMs, 0); }
        private static bool RocolaOsInfSinSpotify()
        {
            long t = Volatile.Read(ref rocolaOsInfNoSonoMs);
            return rocolaOsSpCaido || RocolaOsSpotifyCatalogoApi.SinRed || (t != 0 && Environment.TickCount64 - t < RocolaOsInfSinSpotifyMs);
        }
        private static volatile string rocolaOsInfFalloUri;
        internal static void RocolaOsInfFalloSpotify(string uri) { rocolaOsInfFalloUri = uri; }
        private static string RocolaOsInfNoFueSalto(PlayItem antes, double sono, bool danada, List<PlayItem> fila)
        {
            if (sono < 2) return "duro menos de 2 s";
            if (danada) return "el archivo esta danado";
            string ruta = antes.Song != null ? antes.Song.Path : null, f = rocolaOsInfFalloUri;
            if (ruta != null && f != null && ruta == f) { rocolaOsInfFalloUri = null; return "Spotify no la toco hasta el final (no empezo, la rechazo o se corto)"; }
            foreach (PlayItem q in fila) if (ReferenceEquals(q, antes)) return "volvio a la fila";
            return null;
        }
        // una del infinito que el dueno salto al poco de empezar o quito de la fila
        private InfRechazo RocolaOsInfRechaza(PlayItem it, string como)
        {
            InfPieza x;
            if (it == null || !rocolaOsInfMarcas.TryGetValue(it, out x) || x == null) return null;
            // (la 65) «Artistas Varios» no es un artista: saltar una de un recopilatorio sacaba 2 h a TODOS los recopilatorios. De esas solo se quita esa cancion
            bool varios = RocolaOsD59b.Generico(x.ArtKey);
            InfRechazo rz = new InfRechazo { ArtKey = varios ? "" : x.ArtKey };
            rz.Habia = rocolaOsInfRechazados.TryGetValue(x.ArtKey, out rz.Antes);
            if (varios && rocolaOsInfTachadas.Add(x.Clave)) rz.Tachada = x.Clave;
            double sesgoAntes = rocolaOsInfSesgo;
            if (x.ArtKey.Length > 0 && !varios) rocolaOsInfRechazados[x.ArtKey] = Environment.TickCount64 + RocolaOsInfRechazoMs;
            if (x.Conf >= 0.5f && x.Objetivo >= 0)
            {   // mas movida de lo que se buscaba y no gusto: un poco mas tranquilo (y al reves)
                if (x.Intens > x.Objetivo + 0.05f) rocolaOsInfSesgo -= 0.06; else if (x.Intens < x.Objetivo - 0.05f) rocolaOsInfSesgo += 0.06;
                rocolaOsInfSesgo = Math.Max(-0.25, Math.Min(0.25, rocolaOsInfSesgo));
            }
            RocolaOs.Apunta(RocolaOsInfFuncion, "«" + x.Titulo + "» de «" + x.Artista + "» " + como + (varios ? ": de un disco de varios; solo esa no vuelve" : ": ese artista no vuelve en 2 h") + (Math.Abs(rocolaOsInfSesgo) > 0.001 ? "; el animo se corre " + D2(rocolaOsInfSesgo) : ""));
            if (!varios) lock (rocolaOsInfCerrojo) { rocolaOsInfPensadas.RemoveAll(p => p.Pieza.ArtKey == x.ArtKey); rocolaOsInfPensadasVez++; }   // (solo las suyas)
            rz.Sesgo = rocolaOsInfSesgo - sesgoAntes;
            return rz;
        }
        // (infinito-b8) lo que cambio un «quitar», para que «Deshacer» lo regrese
        private sealed class InfRechazo { internal string ArtKey = "", Tachada; internal bool Habia; internal long Antes; internal double Sesgo; }
        private void RocolaOsInfPerdona(InfRechazo rz)
        {
            if (rz == null) return;
            if (rz.ArtKey.Length > 0) { if (rz.Habia) rocolaOsInfRechazados[rz.ArtKey] = rz.Antes; else rocolaOsInfRechazados.Remove(rz.ArtKey); }
            if (rz.Tachada != null) rocolaOsInfTachadas.Remove(rz.Tachada);
            rocolaOsInfSesgo -= rz.Sesgo;
            RocolaOs.Apunta(RocolaOsInfFuncion, "se deshizo quitarla: ese artista vuelve a valer");
        }
        private static InfVisto RocolaOsInfVistoDe(string titulo, string artista, string llave, string genero)
        {
            InfVisto v = new InfVisto { Titulo = titulo ?? "", Artista = artista ?? "", Llave = llave ?? "", GeneroCrudo = genero ?? "" };
            v.ArtKey = RocolaOsInfArtKey(v.Artista); v.TitKey = RocolaOsInfTitKey(v.Titulo); v.Clave = v.ArtKey + "\n" + v.TitKey;
            v.Spotify = RocolaOsSpotify.EsUriDeCancion(v.Llave);
            return v;
        }
        // anade lo que sono y olvida lo de mas de 12 h (o lo que pase de 400)
        private static void RocolaOsInfRecuerda(List<InfVisto> vistos, InfVisto v)
        {
            vistos.Add(v);
            long corte = v.Ms - RocolaOsInfHistorialMs;
            while (vistos.Count > 0 && (vistos[0].Ms < corte || vistos.Count > RocolaOsInfHistorialMax)) vistos.RemoveAt(0);
        }
        private void RocolaOsInfGuardaHistorial()
        {
            StringBuilder sb = new StringBuilder(4096);
            sb.Append("# el infinito: lo que sono en las ultimas 12 h (ms, a mano, del infinito, ruta o uri, titulo, artista, genero)\n");
            // (la 59) cuantas van desde la ultima navidena: sin esto cada corte de luz empezaba la cuenta otra vez, a media vuelta
            sb.Append(RocolaOsInfDesdeNavidadTxt).Append(rocolaOsInfDesdeNavidena.ToString(CultureInfo.InvariantCulture)).Append('\n');
            foreach (InfVisto v in rocolaOsInfVistos)
                sb.Append(v.Ms.ToString(CultureInfo.InvariantCulture)).Append('\t').Append(v.Manual ? '1' : '0').Append('\t').Append(v.DeInf ? '1' : '0').Append('\t')
                  .Append(Limpio(v.Llave)).Append('\t').Append(Limpio(v.Titulo)).Append('\t').Append(Limpio(v.Artista)).Append('\t').Append(Limpio(v.GeneroCrudo)).Append('\n');
            string texto = sb.ToString(), ruta = RocolaOs.Datos(RocolaOsInfArchivoHistorial);
            // (cel-7) por RocolaOsEscribeDetras: vale siempre el ultimo. Antes, si aun se escribia el de antes, el nuevo no se guardaba (se perdia lo ultimo hasta la siguiente cancion)
            RocolaOsEscribeDetras.Guarda(RocolaOsGuardaDetras, ruta, () => RocolaOsEscribeSeguro(ruta, texto), ex => RocolaOs.Falla(RocolaOsInfFuncion, "guardar lo que sono", ex));
        }
        private const string RocolaOsInfDesdeNavidadTxt = "#desde_navidena=";
        private static string Limpio(string s) { return (s ?? "").Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' '); }
        private void RocolaOsInfLeeHistorial()
        {
            try
            {
                string ruta = RocolaOs.Datos(RocolaOsInfArchivoHistorial);
                if (!File.Exists(ruta)) return;
                long corte = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - RocolaOsInfHistorialMs;
                int desde = -1;
                foreach (string r in RocolaOsLeeLineas(ruta) ?? new string[0])   // (la 65, K-1: con su .bak si no se puede leer; si no, el infinito repetia lo de las ultimas 12 h)
                {
                    if (r.StartsWith(RocolaOsInfDesdeNavidadTxt, StringComparison.Ordinal)) { if (!int.TryParse(r.Substring(RocolaOsInfDesdeNavidadTxt.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out desde)) desde = -1; continue; }
                    if (r.Length == 0 || r[0] == '#') continue;
                    string[] c = r.Split('\t');
                    long ms; if (c.Length < 7 || !long.TryParse(c[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out ms) || ms < corte) continue;
                    InfVisto v = RocolaOsInfVistoDe(c[4], c[5], c[3], c[6]); v.Ms = ms; v.Manual = c[1] == "1"; v.DeInf = c[2] == "1";
                    rocolaOsInfVistos.Add(v);
                }
                if (desde >= 0 && rocolaOsInfVistos.Count > 0) rocolaOsInfDesdeNavidena = desde;   // (solo la misma noche; si no, la primera a media vuelta)
                if (rocolaOsInfVistos.Count > 0) RocolaOs.Apunta(RocolaOsInfFuncion, "lo que sono en las ultimas 12 h: " + rocolaOsInfVistos.Count + " canciones (de " + RocolaOsInfArchivoHistorial + ")");
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsInfFuncion, "leer lo que sono", ex); }
        }

        // ================================================================== quitar de la fila lo del infinito (lo pagado manda, o se apago)
        // («por»: lo que dice la bitacora; bug infinito-5: antes decia «se apago el infinito» tambien al cambiar el animo)
        private void RocolaOsInfQuitaDeLaFila(bool soloDelanteDeManual, string por)
        {
            bool cambio = false;
            for (int i = 0; i < queue.Count; i++)
            {
                PlayItem q = queue[i];
                if (!RocolaOsInfEs(q)) continue;
                if (soloDelanteDeManual)
                {
                    bool manualDetras = false;
                    for (int j = i + 1; j < queue.Count; j++) if (queue[j] != null && !RocolaOsInfEs(queue[j])) { manualDetras = true; break; }
                    if (!manualDetras) continue;
                }
                if (i == 0 && (TfPorAcabar() || !RocolaOsTfSueltaRelevo())) continue;   // (su relevo ya entro: se queda)
                queue.RemoveAt(i); i--; cambio = true; rocolaOsInfQuitadas++;
                RocolaOs.Apunta(RocolaOsInfFuncion, "sale de la fila «" + (q.Song != null ? q.Song.Title : "") + "»: " + por);
            }
            if (cambio) { RefrescaCola(); PrecalientaSiguiente(); RocolaOsSpotifyPublicaSiguiente(); UpdateNowPlayingUI(); }
        }

        // g2600 (AddItem, antes de contar el lugar): lo puesto a mano va antes que lo del infinito que ya esperaba (en los ultimos 25 s). El latido lo sacaba
        // un segundo despues y el aviso ya habia dicho «lugar 2». La que ya entro a su relevo se queda, y entonces si cuenta
        private void RocolaOsInfCede(PlayItem it)
        {
            if (!RocolaOs.Activo || queue.Count < 2 || RocolaOsInfEs(it) || RocolaOsSpEsperaBloqueada(it)) return;
            for (int i = 0; i < queue.Count; i++) if (RocolaOsInfEs(queue[i])) { RocolaOsInfQuitaDeLaFila(true, "lo puesto a mano va antes"); return; }
        }

        // ================================================================== pedir al cerebro (con la foto de lo que suena)
        private void RocolaOsInfPide(string firma)
        {
            InfPedido ped = new InfPedido { Firma = firma, Callada = nowPlaying == null };
            rocolaOsInfSinBib = rocolaOsB2Items == null;
            List<InfEleccion> pensadas; lock (rocolaOsInfCerrojo) { pensadas = new List<InfEleccion>(rocolaOsInfPensadas); ped.Vez = rocolaOsInfPensadasVez; }
            ped.Extra = pensadas.Count > 0;
            ped.Suena = nowPlaying != null ? nowPlaying.PathKey() : "-";
            ped.Prisa = nowPlaying == null && pensadas.Count == 0;
            for (int i = rocolaOsInfVistos.Count - 1; i >= 0 && ped.SonadosArt.Count < 3; i--) ped.SonadosArt.Add(rocolaOsInfVistos[i].ArtKey);
            long ahoraUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            List<InfVisto> vistos = rocolaOsInfVistos;
            if (pensadas.Count > 0)
            {   // (como si las pensadas ya hubieran sonado: la siguiente sigue a la ultima y no las repite)
                vistos = new List<InfVisto>(rocolaOsInfVistos);
                foreach (InfEleccion pe in pensadas)
                {
                    InfPieza x = pe.Pieza;
                    InfVisto v = RocolaOsInfVistoDe(x.Titulo, x.Artista, x.Ruta ?? x.Uri ?? "", x.GeneroCrudo);
                    v.ArtKey = x.ArtKey; v.TitKey = x.TitKey; v.Clave = x.Clave; v.DeInf = true; v.Pensada = true; v.Ms = ahoraUtc;
                    vistos.Add(v);
                }
            }
            RocolaOsInfHistoria(ped, vistos, ahoraUtc);
            foreach (string t in rocolaOsInfTachadas) { ped.Recientes.Add(t); ped.Recientes3.Add(t); ped.MuyRecientes.Add(t); }
            if (rocolaOsInfDebePedir || pensadas.Count == 0) { ped.PideSpotify = true; rocolaOsInfDebePedir = false; }
            foreach (PlayItem q in queue) if (q != null && q.Song != null)
            {
                string qc = RocolaOsInfArtKey(q.Song.Artist) + "\n" + RocolaOsInfTitKey(q.Song.Title);
                ped.Recientes.Add(q.Song.Path ?? ""); ped.Recientes.Add(qc); ped.Recientes3.Add(q.Song.Path ?? ""); ped.Recientes3.Add(qc); ped.MuyRecientes.Add(q.Song.Path ?? ""); ped.MuyRecientes.Add(qc);
            }
            string no;
            ped.SpotifyOk = RocolaOs.AjusteSiNo(RocolaOsInfClaveSpotify) && RocolaOsSpotify.Encendido && RocolaOsSpotify.PuedePedir(out no) && !RocolaOsInfSinSpotify();
            ped.Diciembre = DateTime.Now.Month == 12 && DateTime.Now.Day <= 26;   // (la 59, F6: navidenas solo del 1 al 26)
            ped.Animo = RocolaOsInfAnimo; ped.Sesgo = rocolaOsInfSesgo;
            ped.OlaN = rocolaOsInfOlaN + pensadas.Count; ped.OlaHoras = (Environment.TickCount64 - rocolaOsInfOlaDesde) / 3600000.0;
            RocolaOsInfProhibe(ped);
            if (rocolaOsInfRechazados.Count > 0)
            {
                long ya = Environment.TickCount64; List<string> caducos = null;
                foreach (KeyValuePair<string, long> kv in rocolaOsInfRechazados) { if (kv.Value < ya) (caducos ?? (caducos = new List<string>())).Add(kv.Key); else ped.Rechazados.Add(kv.Key); }
                if (caducos != null) foreach (string c in caducos) rocolaOsInfRechazados.Remove(c);
            }
            int cada = RocolaOs.AjusteEntero(RocolaOsInfClaveNavidad);
            if (rocolaOsInfDesdeNavidena < 0) rocolaOsInfDesdeNavidena = Math.Max(0, cada / 2);   // (la primera, a media vuelta)
            int desde = rocolaOsInfDesdeNavidena;
            foreach (InfEleccion pe in pensadas) desde = pe.Pieza.Navidena ? 0 : desde + 1;
            ped.TocaNavidad = ped.Diciembre && cada > 0 && desde >= cada;
            RocolaOsDocePide(ped, pensadas);
            // la foto de la biblioteca y de lo mas sonado (solo si cambio la biblioteca o cada 6 h)
            SearchItem[] items = rocolaOsB2Items; int ver = Volatile.Read(ref rocolaOsB2Ver);
            long ahora = Environment.TickCount64;
            if (items != null && (ver != rocolaOsInfIxVer || ahora - rocolaOsInfIxMs > RocolaOsInfIndiceVidaMs))
            {
                rocolaOsInfIxVer = ver; rocolaOsInfIxMs = ahora;
                ped.Items = items;
                ped.Veces = new Dictionary<string, int>(songCounts, StringComparer.OrdinalIgnoreCase);
                ped.VecesArtista = new Dictionary<string, int>(artistCounts, StringComparer.OrdinalIgnoreCase);
                ped.GenCancion = new Dictionary<string, string>(songGenre, StringComparer.OrdinalIgnoreCase);
                ped.GenDisco = new Dictionary<string, string>(discTag, StringComparer.OrdinalIgnoreCase);
                ped.GenArtista = new Dictionary<string, string>(artistTag, StringComparer.OrdinalIgnoreCase);
            }
            lock (rocolaOsInfCerrojo) { rocolaOsInfPedido = ped; rocolaOsInfPensando = true; }
            if (rocolaOsInfHilo == null) { rocolaOsInfParar = false; rocolaOsInfHilo = RocolaOs.Hilo("infinito", RocolaOsInfTrabaja); }
            rocolaOsInfDespierta.Set();
        }

        // LA SEMILLA Y LO QUE NO SE REPITE, DE LO QUE SONO (infinito-1): lo puesto a mano de TODA la noche (las 8 ultimas de 12 h) manda siempre sobre lo
        // que puso el infinito; antes solo se miraban las 15 ultimas canciones, y a la hora ya no quedaba nada de la gente. Lo mas nuevo pesa mas.
        private const int RocolaOsInfManualMax = 8, RocolaOsInfSuyasMax = 7;
        private static void RocolaOsInfHistoria(InfPedido ped, List<InfVisto> vistos, long ahora)
        {
            Dictionary<string, int> anios = RocolaOsAnios.Publicado;
            int manuales = 0, suyas = 0;
            // («¿Con que empezamos?»: lo de antes del rumbo ya no guia, solo lo que se puso despues)
            long desdeRumbo; if (RocolaOsInfRumboDe(out ped.Ambiente, out desdeRumbo) && ped.Ambiente == "aqui") ped.Ambiente = null;
            for (int i = vistos.Count - 1; i >= 0 && (manuales < RocolaOsInfManualMax || suyas < RocolaOsInfSuyasMax); i--)
            {
                InfVisto v = vistos[i];
                if (ahora - v.Ms > RocolaOsInfHistorialMs || v.Ms < desdeRumbo) break;
                if (v.Manual ? manuales >= RocolaOsInfManualMax : suyas >= RocolaOsInfSuyasMax) continue;
                InfPieza p = new InfPieza { Titulo = v.Titulo, Artista = v.Artista, ArtKey = v.ArtKey, TitKey = v.TitKey, GeneroCrudo = v.GeneroCrudo };
                if (v.Spotify) p.Uri = v.Llave; else if (v.Llave.Length > 0) p.Ruta = v.Llave;
                p.Genero = string.IsNullOrEmpty(v.GeneroCrudo) ? null : GenreLabel(v.GeneroCrudo);
                if (!v.Spotify && v.Llave.Length > 0) { int dato; if (anios != null && anios.TryGetValue(v.Llave, out dato)) p.Anio = RocolaOsAnios.AnioDe(dato); }
                double peso = v.Manual ? 2.0 * Math.Max(0.5, Math.Pow(0.85, manuales++)) : 0.45 * Math.Pow(0.85, suyas++);
                ped.Semillas.Add(new InfSemilla { P = p, Peso = peso, Manual = v.Manual });
            }
            foreach (InfVisto v in vistos)
            {
                if (ahora - v.Ms > RocolaOsInfHistorialMs) continue;
                ped.Recientes.Add(v.Clave); if (v.Llave.Length > 0) ped.Recientes.Add(v.Llave);
                ped.Edad[v.Clave] = ahora - v.Ms; if (v.Llave.Length > 0) ped.Edad[v.Llave] = ahora - v.Ms;
                if (ahora - v.Ms <= RocolaOsInfRecientesMs) { ped.Recientes3.Add(v.Clave); if (v.Llave.Length > 0) ped.Recientes3.Add(v.Llave); }
                int n; if (v.ArtKey.Length > 0) { ped.VecesNoche.TryGetValue(v.ArtKey, out n); ped.VecesNoche[v.ArtKey] = n + 1; }
            }
            for (int i = vistos.Count - 1; i >= 0 && ped.UltimosArtistas.Count < 3; i--) if (vistos[i].ArtKey.Length > 0) ped.UltimosArtistas.Add(vistos[i].ArtKey);
            // (y las cinco pensadas, todas: con poca musica se volvia a pensar una que ya estaba en la lista, salia repetida y «quitar» quitaba la otra)
            for (int i = vistos.Count - 1, m = 0; i >= 0 && (m < 2 || vistos[i].Pensada); i--, m++) { ped.MuyRecientes.Add(vistos[i].Clave); if (vistos[i].Llave.Length > 0) ped.MuyRecientes.Add(vistos[i].Llave); }
        }

        // ================================================================== meterla en la fila (en el hilo de la pantalla)
        private bool RocolaOsInfPone(InfEleccion e)
        {
            InfPieza x = e.Pieza;
            PlayItem it;
            if (x.Ruta != null)
            {
                if (x.T == null || EstaDanada(x.T.Path)) return false;
                // (infinito-b5) el limite de 1:30 a 8 min tambien en tu musica: la duracion que XP ya sabe (un popurri de una hora no entra)
                double dura = SegundosDe(x.T.Path) * 1000.0;
                if (RocolaOsInfFueraDeTiempo(x.T.Path)) { RocolaOs.Apunta(RocolaOsInfFuncion, "«" + x.Titulo + "» dura " + (dura / 1000).ToString("0", CultureInfo.InvariantCulture) + " s: no entra"); return false; }
                it = new PlayItem(); it.IsVideo = false; it.Song = x.T; it.Disc = RocolaOsDoradoDisco(x.T, x.D);
            }
            else
            {
                string no;
                if (x.Uri == null || !RocolaOsSpotify.Encendido || !RocolaOsSpotify.EsUriDeCancion(x.Uri) || !RocolaOsSpotify.PuedePedir(out no) || RocolaOsInfSinSpotify()) return false;
                rocolaOsInfSuyaUri = x.Uri;
                RocolaOsSpotifyPista p = new RocolaOsSpotifyPista { Uri = x.Uri, Titulo = x.Titulo, Artista = x.Artista, Disco = x.Disco, DuracionMs = x.DurMs, PortadaUrl = x.PortadaUrl, DiscoUri = x.DiscoUri, Explicita = x.Explicita };
                RocolaOsSpotify.Pistas[p.Uri] = p;
                Track t = new Track(); t.Path = p.Uri; t.Title = p.Titulo ?? ""; t.Artist = p.Artista ?? ""; t.Album = p.Disco ?? ""; t.Genre = "";
                string portada = RocolaOsSpotify.PidePortada(p);
                Album disco = null;
                if (portada != null) disco = RocolaOsSpotifyDiscoDePortada(p, portada); else RocolaOsSpotifyPortadaPendiente(p);
                it = new PlayItem(); it.IsVideo = false; it.Song = t; it.Disc = disco;
            }
            TfDe(it, true).NoDevuelve = true;   // (si falla, se salta o se quita: nada se devuelve; una de Spotify, por su fuente: RocolaOsTfMarcaLector)
            rocolaOsInfMarcas.AddOrUpdate(it, x);
            if (attractOn) ExitAttract();
            queue.Add(it);
            rocolaOsInfPuestas++;
            rocolaOsInfDebePedir = true;
            if (x.Navidena) { rocolaOsInfDesdeNavidena = 0; RocolaOsDocePuso(); }
            rocolaOsInfOlaN++;
            bool callada = nowPlaying == null;
            if (callada) PlayNext();
            else { RefrescaCola(); PrecalientaSiguiente(); RocolaOsSpotifyPublicaSiguiente(); UpdateNowPlayingUI(); }
            RocolaOs.Apunta(RocolaOsInfFuncion, (callada ? "suena ya" : "a la fila") + ": «" + x.Titulo + "» de «" + x.Artista + "» (" + x.Que + (x.Genero != null ? ", " + x.Genero : "") + (x.Anio > 0 ? ", " + x.Anio : "")
                + "; " + e.Por + "; puntos " + D2(x.Puntos) + " = ancla " + D2(x.PAncla) + ", lo que suena " + D2(x.PPerfil) + ", intensidad " + D2(x.PInt) + ", conocida " + D2(x.PFama)
                + "; su intensidad " + D2(x.Intens) + (x.Conf >= 0.99f ? " medida" : x.Conf >= 0.85f ? " de la lista" : x.Conf >= 0.45f ? " por su artista" : " por su genero") + (e.Objetivo >= 0 ? ", se buscaba " + D2(e.Objetivo) : "") + "; de " + e.Candidatas + " candidatas)");
            return true;
        }
        private static string D2(double v) { return v.ToString("0.00", CultureInfo.InvariantCulture); }

        // ================================================================== el boton del telefono
        internal string RocolaOsInfOrden(string nombre, Dictionary<string, string> q, out int codigo, out string mal)
        {
            codigo = 200; mal = null;
            if (!RocolaOsInfVa) { codigo = 404; mal = "El infinito está apagado en esta rocola."; return null; }
            string v, an;
            if (q.TryGetValue("animo", out an) && an != null)
            {   // EL ANIMO (como el «afinar» de las radios de las plataformas): 0 sigue lo que suena, 1 mas tranquilo, 2 mas movido
                if (an != "0" && an != "1" && an != "2" && an != "3") { codigo = 400; mal = "Ese ánimo no existe."; return null; }
                RocolaOs.PonAjuste(RocolaOsFiestaVa ? RocolaOsFiestaClaveAnimo : RocolaOsInfClaveAnimo, an);
                RocolaOs.Apunta(RocolaOsInfFuncion, "«" + nombre + "» puso el animo del infinito en " + (an == "1" ? "mas tranquilo" : an == "2" ? "mas movido" : an == "3" ? "fiesta" : "seguir lo que suena"));
                RocolaOsInfAnimoCambio();
                if (!RocolaOsInfQuitaLaElegida()) { }
                RocolaOsInfLatido();
                return TfRespuesta("\"resultado\":{\"ok\":true}");
            }
            q.TryGetValue("on", out v);
            if (v != "1" && v != "0") { codigo = 400; mal = "Falta si se enciende o se apaga."; return null; }
            bool on = v == "1";
            RocolaOs.PonAjuste(RocolaOsFiestaVa ? RocolaOsFiestaClaveInf : RocolaOsInfClaveOn, on ? "1" : "0");
            if (!on) RocolaOs.PonAjuste(RocolaOsInfClaveRumbo, "");
            RocolaOs.Apunta(RocolaOsInfFuncion, "«" + nombre + "» " + (on ? "encendio" : "apago") + " el infinito");
            if (!on) { RocolaOsInfQuitaDeLaFila(false, "se apago el infinito"); RocolaOsInfTiraPensadas(true); }
            else { RocolaOsInfDespierta(); RocolaOsInfLatido(); }
            return TfRespuesta("\"resultado\":{\"ok\":true}");
        }
        private void RocolaOsInfDespierta() { lastInput = DateTime.Now; lastInputTick = Environment.TickCount; }
        // (al cambiar el animo) la del infinito que ya esperaba en la fila se cambia por otra, si su relevo aun no entro
        // (la 59, bug infinito-5) NO si a la que suena le quedan 25 s o menos (o no se sabe) ni con el relevo sin pausa ya armado: la del infinito entra a la
        // fila justo a 25 s del final, y pensar otra (a nice 19: medir, buscar en Spotify) puede tardar mas de lo que le queda a la que suena: se quedaba
        // callada y sin relevo. Entonces el animo vale desde la siguiente (la que ya espera se queda).
        private bool RocolaOsInfQuitaLaElegida()
        {
            bool manual = false; foreach (PlayItem q in queue) if (q != null && !RocolaOsInfEs(q)) manual = true;
            if (manual) return false;
            if (nowPlaying != null) { double resta = RocolaOsInfResta(); if (resta < 0 || resta <= RocolaOsInfEntraSeg || cadenaPreparada != null) return false; }
            int antes = queue.Count; RocolaOsInfQuitaDeLaFila(false, "cambio el animo");
            return queue.Count != antes;
        }
        // lo de «pedir» del estado: vacio con la funcion apagada (asi el estado sale como en la 58)
        private string RocolaOsInfEstado()
        {
            if (!RocolaOsInfVa) return "";
            bool on = RocolaOsInfOn;
            string sigue = "", de = "";
            foreach (PlayItem q in queue) if (RocolaOsInfEs(q) && q.Song != null) { sigue = RocolaOsVida.Limpia(TelTitulo(q.Song.Title, q.Song.Path)) + " · " + RocolaOsVida.Limpia(RocolaOsD59bArtista(q, q.Song.Artist)); de = RocolaOsSpotify.EsUriDeCancion(q.Song.Path) ? "spotify" : "local"; break; }
            if (sigue.Length == 0)
            {
                InfEleccion l; lock (rocolaOsInfCerrojo) l = rocolaOsInfPensadas.Count > 0 ? rocolaOsInfPensadas[0] : null;
                if (l != null && l.Pieza != null) { sigue = RocolaOsVida.Limpia(l.Pieza.Titulo) + " · " + RocolaOsVida.Limpia(l.Pieza.Artista); de = l.Pieza.Ruta != null ? "local" : "spotify"; }
            }
            string aviso; lock (rocolaOsInfCerrojo) aviso = rocolaOsInfAviso ?? "";
            bool manual = false; foreach (PlayItem q in queue) if (q != null && !RocolaOsInfEs(q)) { manual = true; break; }
            if (on && manual) aviso = "Primero suena lo que está en la fila; después sigue el infinito.";
            return ",\"inf\":{\"on\":" + TelB(on) + ",\"animo\":" + TelN(RocolaOsInfAnimo) + ",\"sigue\":" + RocolaOsTelefonoServidor.Q(sigue) + ",\"de\":" + RocolaOsTelefonoServidor.Q(de) + ",\"aviso\":" + RocolaOsTelefonoServidor.Q(aviso) + "}";
        }
        private void RocolaOsInfVivo(StringBuilder sb)
        {
            if (!RocolaOsInfVa) return;
            sb.Append("infinito_on=").Append(RocolaOsInfOn ? 1 : 0).Append('\n');
            sb.Append("infinito_puestas=").Append(rocolaOsInfPuestas).Append('\n');
            sb.Append("infinito_quitadas=").Append(rocolaOsInfQuitadas).Append('\n');
            sb.Append("infinito_spotify_pedidas=").Append(Interlocked.Read(ref rocolaOsInfPedidasSpotify)).Append('\n');
        }

        // ================================================================== EL HILO DEL CEREBRO (nice 19)
        private InfIndice rocolaOsInfIx;
        private readonly ConcurrentQueue<KeyValuePair<InfArtista, object>> rocolaOsInfLlegadas = new ConcurrentQueue<KeyValuePair<InfArtista, object>>();
        private readonly Queue<long> rocolaOsInfPeticiones = new Queue<long>();
        private long rocolaOsInfUltimaPeticionMs;
        private int rocolaOsInfVezPensando;
        // (la 61+) CALLADA, SPOTIFY TIENE POCO TIEMPO. Antes, si la rocola se callaba mientras se pensaba (se salto la que sonaba), se esperaba todo lo de
        // Spotify (4 busquedas con pausas de 3 s): hasta 18 s de silencio. Ahora, pasados unos 2 s callada sin ninguna que ya pueda sonar, ese mismo pedido
        // (no se encarga otro) deja a Spotify y escoge de tu musica con las reglas de siempre. Lo que faltaba por buscar se queda y se busca despues.
        private const int RocolaOsInfSpotifyCalladaMs = 1800, RocolaOsInfEntreCalladaMs = 1000;
        private long rocolaOsInfCalladaMs;       // desde cuando no suena nada ni hay nada esperando (0: suena); lo pone el latido
        private long rocolaOsInfPensandoMs;      // (hilo del cerebro) desde cuando se piensa este pedido, ya con el indice; 0: sin pedido
        private bool RocolaOsInfHayLista() { lock (rocolaOsInfCerrojo) return rocolaOsInfPensadas.Exists(p => !p.Pieza.PorResolver); }
        private bool RocolaOsInfUrge { get { return Volatile.Read(ref rocolaOsInfCalladaMs) != 0 && !RocolaOsInfHayLista(); } }
        private bool RocolaOsInfSinTiempo
        {
            get
            {
                long desde = Volatile.Read(ref rocolaOsInfCalladaMs), pienso = rocolaOsInfPensandoMs;
                return desde != 0 && pienso != 0 && Environment.TickCount64 - Math.Max(desde, pienso) >= RocolaOsInfSpotifyCalladaMs
                    && rocolaOsInfIx != null && rocolaOsInfIx.ConMusica.Count > 0 && !RocolaOsInfHayLista() && RocolaOsInfHayDeLaTuya();
            }
        }
        // ¿la tuya tiene algo que poner en este pedido? Si no (solo corridos, banda de ahora o todo recien sonado) a Spotify no se le quita el tiempo: se
        // tiraba su busqueda, no habia nada y se empezaba otra vez, con mas silencio que esperandola. Se mira una vez por pedido y solo si ya apura
        private InfPedido rocolaOsInfPensandoPed, rocolaOsInfTuyaPed;   // (hilo del cerebro)
        private bool rocolaOsInfTuya;
        private bool RocolaOsInfHayDeLaTuya()
        {
            InfPedido ped = rocolaOsInfPensandoPed; InfIndice ix = rocolaOsInfIx;
            if (ped == null || ped == rocolaOsInfTuyaPed) return rocolaOsInfTuya;
            rocolaOsInfTuyaPed = ped; rocolaOsInfTuya = false;
            bool antes = ped.SpotifyOk, nav = ped.TocaNavidad; int n = ped.UltimosArtistas.Count;
            ped.SpotifyOk = false;
            foreach (string a in ped.SonadosArt) if (!ped.UltimosArtistas.Contains(a)) ped.UltimosArtistas.Add(a);
            Random azar = new Random();
            for (int i = 0; i < 20; i++)
            {
                InfEleccion e = RocolaOsInfElige(ix, ped, azar, rocolaOsInfNoEstan);
                if (e.Pieza == null || e.Pieza.Ruta == null || ped.Recientes.Contains(e.Pieza.Clave) || ped.Recientes.Contains(e.Pieza.Ruta)) break;
                if (!RocolaOsInfLeeEtiqueta(ix, e.Pieza)) { rocolaOsInfTuya = true; break; }
            }
            ped.SpotifyOk = antes; ped.TocaNavidad = nav; ped.UltimosArtistas.RemoveRange(n, ped.UltimosArtistas.Count - n);
            return rocolaOsInfTuya;
        }
        // (la 59) hay otro pedido esperando y lo que se piensa ya no vale (cambio lo puesto): se suelta, para no hacer esperar a la rocola callada
        private bool RocolaOsInfSuelta { get { InfPedido p = Volatile.Read(ref rocolaOsInfPedido); return p != null && p.Vez != rocolaOsInfVezPensando; } }
        private readonly HashSet<string> rocolaOsInfNoEstan = new HashSet<string>(StringComparer.Ordinal);
        private List<InfArtista> rocolaOsInfPorPedir = new List<InfArtista>();
        // (la 59) el hilo recoge lo pedido. «Pensando» va con lo que se recoge: al soltar uno para seguir con el nuevo quedaba apagado mientras se pensaba el
        // nuevo, y el latido encargaba otro igual, que no sabia que iba a salir de este (la misma cancion o el mismo artista dos veces). Y sin nada que recoger
        // no se queda encendido (un pedido retirado justo antes de recogerlo dejaba al infinito esperando para siempre)
        private InfPedido RocolaOsInfRecoge()
        {
            lock (rocolaOsInfCerrojo)
            {
                InfPedido ped = rocolaOsInfPedido; rocolaOsInfPedido = null;
                if (ped != null) rocolaOsInfVezPensando = ped.Vez;
                rocolaOsInfPensando = ped != null;
                return ped;
            }
        }
        private void RocolaOsInfTrabaja()
        {
            Random rnd = new Random();
            RocolaOsInfLeeSonidos();
            while (!rocolaOsInfParar)
            {
                rocolaOsInfDespierta.WaitOne(2000);
                if (rocolaOsInfParar) break;
                RocolaOsInfRecibe();
                InfPedido ped = RocolaOsInfRecoge();
                if (ped == null && !RocolaOsInfEncendido && rocolaOsInfIx != null) { rocolaOsInfIx = null; rocolaOsInfPorPedir = new List<InfArtista>(); }   // (apagado: el indice se suelta; ~7 MB)
                if (ped == null)
                {   // sin pedido: con el infinito encendido, se adelanta «lo mejor» de un artista que convendria tener (despacio)
                    if (RocolaOsInfEncendido && rocolaOsInfPorPedir.Count > 0 && !RocolaOsInfSinSpotify() && RocolaOsInfPuedePedir(8)) { InfArtista a = rocolaOsInfPorPedir[0]; rocolaOsInfPorPedir.RemoveAt(0); RocolaOsInfPideArtista(a); }
                    continue;
                }
                try
                {
                    long t0 = Environment.TickCount64;
                    // (la 59, bug infinito-3) ¿se puede buscar en Spotify en este pedido? (sin dormir: las cuentas de la hora son de este hilo) y lo ya buscado
                    if (rocolaOsInfUrisSabidas == null) RocolaOsInfLeeUris();
                    ped.Sabidas = rocolaOsInfUrisSabidas; ped.BuscarOk = RocolaOsInfHayCupo(0);
                    if (ped.Items != null || rocolaOsInfIx == null) rocolaOsInfIx = RocolaOsInfConstruye(ped);
                    InfIndice ix = rocolaOsInfIx;
                    InfEleccion e = null;
                    rocolaOsInfPensandoMs = Environment.TickCount64; rocolaOsInfPensandoPed = ped;
                    RocolaOsInfResuelvePrimera(ped);
                    bool falta; lock (rocolaOsInfCerrojo) falta = rocolaOsInfPensadas.Count < RocolaOsInfPensadasMax;
                    if (!falta && !RocolaOsInfUrge) { lock (rocolaOsInfCerrojo) rocolaOsInfPensando = false; continue; }
                    // la intensidad de lo que va sonando (las de tu musica que aun no se midieron: las 4 mas recientes)
                    { List<InfPieza> sm = new List<InfPieza>(); foreach (InfSemilla s in ped.Semillas) if (s.P.Ruta != null && sm.Count < 4) sm.Add(s.P); RocolaOsInfMideDelPedido(ped, ix, sm, 4, 4000); }
                    bool medidas = ped.Prisa;
                    bool sinTiempo = false, spotifyAntes = ped.SpotifyOk;
                    for (int intento = 0; intento < 8 && !rocolaOsInfParar && !RocolaOsInfSuelta; intento++)
                    {
                        RocolaOsInfRecibe();
                        // (callada y se acabo el rato de Spotify: de tu musica; y sin el artista de las ultimas 3 que SI sonaron, no solo de las pensadas)
                        if (!sinTiempo && ped.SpotifyOk && RocolaOsInfSinTiempo)
                        {
                            sinTiempo = true; ped.SpotifyOk = false;
                            foreach (string a in ped.SonadosArt) if (!ped.UltimosArtistas.Contains(a)) ped.UltimosArtistas.Add(a);
                            RocolaOs.Apunta(RocolaOsInfFuncion, "callada y Spotify no contesto a tiempo: ahora de tu musica");
                        }
                        e = RocolaOsInfElige(ix, ped, rnd, rocolaOsInfNoEstan);
                        // las mejores de tu musica sin su intensidad medida: se miden (una vez por cancion) y se vuelve a elegir con lo medido
                        if (!medidas && e.Medir.Count > 0) { medidas = true; if (RocolaOsInfMideDelPedido(ped, ix, e.Medir, ped.Extra ? 3 : 10, ped.Extra ? 3000 : 8000) > 0) continue; }
                        // lo que convendria tener de Spotify: los primeros de una vez si no hay nada que poner; si no, poco a poco
                        if (ped.SpotifyOk && RocolaOsInfSinSpotify()) { ped.SpotifyOk = false; continue; }   // (D1: se supo caido mientras se pensaba: de tu musica, sin preguntar)
                        if (ped.SpotifyOk && e.Pedir.Count > 0 && (ped.PideSpotify || e.Pieza == null))
                        {
                            rocolaOsInfPorPedir = new List<InfArtista>(e.Pedir);
                            int rafaga = e.Pieza == null ? 3 : 1;
                            int pedidas = 0;
                            while (rocolaOsInfPorPedir.Count > 0 && pedidas < rafaga && RocolaOsInfPuedePedir(e.Pieza == null ? 0 : 6)) { InfArtista a = rocolaOsInfPorPedir[0]; rocolaOsInfPorPedir.RemoveAt(0); if (RocolaOsInfPideArtista(a)) pedidas++; }
                            if (e.Pieza == null && pedidas > 0) { RocolaOsInfEspera(); continue; }
                        }
                        // (sin tiempo y de tu musica no hay nada: se vuelve a lo de Spotify, sin prisa)
                        if (e.Pieza == null && sinTiempo && spotifyAntes) { rocolaOsInfPensandoMs = 0; ped.SpotifyOk = true; ped.BuscarOk = true; spotifyAntes = false; continue; }
                        if (e.Pieza == null) break;
                        // (tu musica sin genero: se lee su etiqueta; si resulta banda, karaoke o navidena, se elige otra vez)
                        if (RocolaOsInfLeeEtiqueta(ix, e.Pieza)) { e = null; continue; }
                        if (!e.Pieza.PorResolver || (ped.Extra && !RocolaOsInfUrge)) break;   // (las de atras se buscan cuando les toque)
                        if (RocolaOsInfTrasBuscar(e.Pieza, RocolaOsInfResuelve(e.Pieza, ped), rocolaOsInfNoEstan, ped)) break;
                        // (la 59, barrido 2) Spotify contesta pero no la tiene: con la rocola callada (o a la cuarta) ya no se busca mas en este pedido y va la mejor de lo
                        // que ya se tiene. Antes se gastaban las 8 vueltas buscando (22 s) y salia «no se encontro que poner» con tu musica ahi
                        if (ix.ConMusica.Count > 0 && (ped.Callada || RocolaOsInfUrge || intento >= 3)) ped.BuscarOk = false;
                        e = null;
                    }
                    // (fiesta-4) la elegida es de Spotify: se guarda con ella la mejor de tu musica
                    if (e != null && e.Pieza != null && e.Pieza.Ruta == null) RocolaOsInfPonRepuesto(ix, ped, rnd, e);
                    long ms = Environment.TickCount64 - t0;
                    if (ped.Callada && e != null && e.Pieza != null) RocolaOs.Apunta(RocolaOsInfFuncion, "sin nada sonando: escogida sin medir, en " + ms + " ms");
                    lock (rocolaOsInfCerrojo)
                    {
                        rocolaOsInfPensando = false;
                        if (ped.Vez != rocolaOsInfPensadasVez) continue;   // (mientras se pensaba cambio lo puesto, el animo o se salto una)
                        if (e != null && e.Pieza != null)
                        {
                            rocolaOsInfPensadas.Add(e); rocolaOsInfPensadasFirma = ped.Firma;
                            rocolaOsInfAviso = ped.SpotifyOk || sinTiempo || !RocolaOs.AjusteSiNo(RocolaOsInfClaveSpotify) ? "" : "Spotify no está disponible ahora: solo tu música.";
                        }
                        else if (!ped.Extra) rocolaOsInfAviso = "No encontré nada que encaje: pon una canción en la fila.";
                    }
                    if (e == null || e.Pieza == null)
                    {
                        string por = e != null ? e.Por : "sin respuesta de Spotify";
                        rocolaOsInfFalloFirma = ped.Firma + "|" + ped.Suena; rocolaOsInfFalloHasta = Environment.TickCount64 + (ped.Extra ? 60000 : 10000);
                        // (una vez por motivo, y de nuevo a los 5 min: no un renglon por segundo)
                        if (por != rocolaOsInfFalloDicho || Environment.TickCount64 - rocolaOsInfFalloDichoMs > 300000)
                        { rocolaOsInfFalloDicho = por; rocolaOsInfFalloDichoMs = Environment.TickCount64; RocolaOs.Apunta(RocolaOsInfFuncion, (ped.Extra ? "no hay otra que pensar, ademas de las que ya estan (" + por + ", " + ms + " ms); se vuelve a intentar cada minuto" : "no se encontro que poner (" + por + ", " + ms + " ms); se vuelve a intentar cada 10 s")); }
                    }
                    else rocolaOsInfFalloDicho = "";
                }
                catch (Exception ex) { RocolaOs.Falla(RocolaOsInfFuncion, "elegir la siguiente", ex); lock (rocolaOsInfCerrojo) rocolaOsInfPensando = false; }
                finally { rocolaOsInfPensandoMs = 0; rocolaOsInfPensandoPed = null; rocolaOsInfTuyaPed = null; }
            }
        }
        private void RocolaOsInfPonRepuesto(InfIndice ix, InfPedido ped, Random rnd, InfEleccion e)
        {
            lock (rocolaOsInfCerrojo)   // (la 59) la de repuesto de otra pensada no: si se cae Spotify sonaria dos veces seguidas
                foreach (InfEleccion o in rocolaOsInfPensadas)
                    if (o.Repuesto != null) foreach (HashSet<string> h in new[] { ped.Recientes, ped.Recientes3, ped.MuyRecientes }) { h.Add(o.Repuesto.Pieza.Clave); h.Add(o.Repuesto.Pieza.Ruta); }
            ped.SpotifyOk = false;
            InfEleccion r = RocolaOsInfElige(ix, ped, rnd, rocolaOsInfNoEstan);
            ped.SpotifyOk = true;
            if (r != null && r.Pieza != null && r.Pieza.Ruta != null) e.Repuesto = r;
        }
        // (la 59, fiesta-12) CON LA ROCOLA CALLADA no se mide antes de escoger (eran hasta 4 s mas 8 s de silencio): la intensidad sale del artista o del
        // genero, y en el siguiente pedido, ya con musica, se mide como siempre
        private int RocolaOsInfMideDelPedido(InfPedido ped, InfIndice ix, List<InfPieza> l, int tope, int ms) { return ped.Callada ? 0 : RocolaOsInfMideVarias(ix, l, tope, ms); }
        // (infinito-3) la primera de las pensadas, sin su cancion de Spotify: se busca ahora (sin llave o sin respuesta sale de la lista, sin tacharla)
        private void RocolaOsInfResuelvePrimera(InfPedido ped)
        {
            for (int i = 0; i < RocolaOsInfPensadasMax && !rocolaOsInfParar && !RocolaOsInfSuelta; i++)
            {
                InfEleccion e; lock (rocolaOsInfCerrojo) e = rocolaOsInfPensadas.Count > 0 ? rocolaOsInfPensadas[0] : null;
                if (e == null || !e.Pieza.PorResolver) return;
                if (RocolaOsInfSinTiempo) return;
                if (RocolaOsInfTrasBuscar(e.Pieza, RocolaOsInfResuelve(e.Pieza, ped), rocolaOsInfNoEstan, ped)) return;
                if (RocolaOsInfSinTiempo || RocolaOsInfSuelta) return;   // (no dio tiempo: se queda en la lista y se busca cuando ya suene algo)
                lock (rocolaOsInfCerrojo) rocolaOsInfPensadas.Remove(e);
            }
        }
        // medir la intensidad de varias de tu musica (hasta 'tope' o 'ms'): cuantas se midieron
        private int rocolaOsInfMedidasHoy;
        private int RocolaOsInfMideVarias(InfIndice ix, List<InfPieza> l, int tope, int ms)
        {
            int n = 0; long hasta = Environment.TickCount64 + ms;
            foreach (InfPieza p in l)
            {
                if (n >= tope || Environment.TickCount64 > hasta || rocolaOsInfParar || RocolaOsInfSuelta || RocolaOsInfUrge) break;
                RocolaOsInfSonido s;
                if (p.Ruta == null) continue;
                if (ix != null) RocolaOsInfLeeEtiqueta(ix, p);
                if (p.Conf >= 0.99f) continue;
                if (RocolaOsInfSonidoDe(p.Ruta, out s)) { if (s.Vale) { p.Intens = s.Intensidad; p.Conf = 1; p.DurMs = (int)(s.Segundos * 1000); } continue; }
                bool ok = false;
                try { ok = File.Exists(p.Ruta) && RocolaOsInfMide(p.Ruta, out s); } catch { ok = false; }
                if (!ok) { s = new RocolaOsInfSonido(); lock (rocolaOsInfSonidos) rocolaOsInfSonidos[p.Ruta] = s; continue; }   // (no se pudo: no se reintenta en la sesion)
                RocolaOsInfGuardaSonido(p.Ruta, s);
                p.Intens = s.Intensidad; p.Conf = 1; p.DurMs = (int)(s.Segundos * 1000); n++; rocolaOsInfMedidasHoy++;
                InfArtista a; if (ix != null && ix.Artistas.TryGetValue(p.ArtKey, out a)) { a.IntSuma += s.Intensidad; a.IntN++; }
                Thread.Sleep(30);   // (que respire el disco)
            }
            return n;
        }
        // las respuestas de Spotify que llegaron (las aplica ESTE hilo: el indice es suyo)
        private void RocolaOsInfRecibe()
        {
            KeyValuePair<InfArtista, object> kv;
            while (rocolaOsInfLlegadas.TryDequeue(out kv))
            {
                RocolaOsSpotifyCatalogoPagina pg = kv.Value as RocolaOsSpotifyCatalogoPagina;
                kv.Key.DeSpotify = RocolaOsInfDeSpotify(kv.Key, pg != null ? pg.Canciones : null, rocolaOsInfIx ?? new InfIndice());
            }
        }
        private void RocolaOsInfEspera()
        {
            long hasta = Environment.TickCount64 + RocolaOsInfEsperaMs;
            while (!rocolaOsInfParar && !RocolaOsInfSuelta && !RocolaOsInfSinTiempo && Environment.TickCount64 < hasta && rocolaOsInfLlegadas.IsEmpty) Thread.Sleep(100);
        }
        // ¿se puede preguntar a Spotify? (reserva: cuantas dejar libres en la hora para elegir)
        private bool RocolaOsInfPuedePedir(int reserva)
        {
            if (!RocolaOsInfHayCupo(reserva)) return false;
            // (callada: basta 1 s entre una y otra -el tope de la hora es el mismo-; y si se acaba el rato, no se pregunta)
            while (Environment.TickCount64 - rocolaOsInfUltimaPeticionMs < (RocolaOsInfUrge ? RocolaOsInfEntreCalladaMs : RocolaOsInfSpotifyEntreMs))
            {
                if (rocolaOsInfParar || RocolaOsInfSuelta || RocolaOsInfSinTiempo) return false;
                Thread.Sleep(100);
            }
            return !RocolaOsInfSinTiempo && !RocolaOsInfSuelta;
        }
        // lo mismo sin esperar la pausa de 3 s entre una y otra (la llave, el freno, la red y el cupo de la hora)
        private bool RocolaOsInfHayCupo(int reserva)
        {
            if (!RocolaOsSpotifyCatalogoApi.HayLlave || RocolaOsSpotifyCatalogoApi.Frena || RocolaOsSpotifyCatalogoApi.SinRed || RocolaOsSpotifyCatalogoApi.Rechazada) return false;
            long ahora = Environment.TickCount64;
            while (rocolaOsInfPeticiones.Count > 0 && ahora - rocolaOsInfPeticiones.Peek() > 3600000) rocolaOsInfPeticiones.Dequeue();
            return rocolaOsInfPeticiones.Count < RocolaOsInfSpotifyHora - reserva;
        }
        private void RocolaOsInfCuenta() { long ahora = Environment.TickCount64; rocolaOsInfPeticiones.Enqueue(ahora); rocolaOsInfUltimaPeticionMs = ahora; Interlocked.Increment(ref rocolaOsInfPedidasSpotify); }
        // «lo mejor de ARTISTA»: de lo guardado si ya esta (sin peticion); si no, se pide (true = se pidio)
        private bool RocolaOsInfPideArtista(InfArtista a)
        {
            if (a == null || a.SpotifyPedido || a.DeSpotify != null) return false;
            a.SpotifyPedido = true;
            RocolaOsSpotifyCatalogoPagina ya = RocolaOsSpotifyCatalogoApi.PaginaYa(RocolaOsSpotifyCatalogoApi.ParedCanciones, a.Nombre, 0);
            if (ya != null) { a.DeSpotify = RocolaOsInfDeSpotify(a, ya.Canciones, rocolaOsInfIx); return false; }
            RocolaOsInfCuenta();
            RocolaOs.Apunta(RocolaOsInfFuncion, "Spotify: lo mejor de «" + a.Nombre + "»");
            RocolaOsSpotifyCatalogoApi.PidePagina(RocolaOsSpotifyCatalogoApi.ParedCanciones, a.Nombre, 0, delegate (object r, string error)
            {
                rocolaOsInfLlegadas.Enqueue(new KeyValuePair<InfArtista, object>(a, r));
                rocolaOsInfDespierta.Set();
            }, null, RocolaOsSpotifyCatalogoApi.NivelFondo);
            return true;
        }
        // LO YA BUSCADO (clave -> su cancion de Spotify): rocola_infinito_uris.txt, para no preguntar dos veces por la misma (solo ids, nombres y numeros)
        internal const string RocolaOsInfArchivoUris = "rocola_infinito_uris.txt";
        private Dictionary<string, string[]> rocolaOsInfUrisSabidas;
        private void RocolaOsInfLeeUris()
        {
            rocolaOsInfUrisSabidas = new Dictionary<string, string[]>(StringComparer.Ordinal);
            try
            {
                string f = RocolaOs.Datos(RocolaOsInfArchivoUris);
                if (!File.Exists(f)) return;
                foreach (string l in File.ReadLines(f, Encoding.UTF8))
                {
                    string[] c = l.Split('\t');
                    if (c.Length >= 8 && c[0].Length > 0 && RocolaOsSpotify.EsUriDeCancion(c[2])) rocolaOsInfUrisSabidas[c[0] + "\n" + c[1]] = c;
                }
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsInfFuncion, "leer lo ya buscado en Spotify", ex); }
        }
        private static bool RocolaOsInfPonSabida(InfPieza p, string[] c)
        {
            int dur; int.TryParse(c[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out dur);
            if (dur > 0 && (dur < RocolaOsInfMinMs || dur > RocolaOsInfMaxMs)) return false;
            p.Uri = c[2]; p.DurMs = dur; p.DiscoUri = c[4].Length > 0 ? c[4] : null; p.PortadaUrl = c[5].Length > 0 ? c[5] : null; if (c[6].Length > 0) p.Titulo = c[6]; p.Disco = c[7]; p.PorResolver = false;
            return true;
        }
        // una de su lista o de las conocidas de la tabla que no esta en tu musica: una busqueda (solo cuando se elige; una vez por cancion)
        // (la 59, bug infinito-3) 1 encontrada; 0 Spotify contesto y no la tiene (o no sirve); -1 no se pudo preguntar; -2 lo que trajo ya sono
        // (RocolaOsInfTrasBuscar)
        private int RocolaOsInfResuelve(InfPieza p, InfPedido ped)
        {
            if (rocolaOsInfUrisSabidas == null) RocolaOsInfLeeUris();
            string[] sabida;
            if (rocolaOsInfUrisSabidas.TryGetValue(p.Clave, out sabida))
            {
                if (RocolaOsInfYaSono(ped, p, sabida[2], sabida[6])) return -2;
                return RocolaOsInfPonSabida(p, sabida) ? 1 : 0;
            }
            string q = "track:\"" + RocolaOsInfParaBuscar(p.Titulo) + "\" artist:\"" + p.Artista.Replace('"', ' ') + "\"";
            RocolaOsSpotifyCatalogoBusqueda b = RocolaOsSpotifyCatalogoApi.BuscaYa(q);
            if (b == null)
            {
                if (!RocolaOsInfPuedePedir(0)) return -1;
                RocolaOsInfCuenta(); Interlocked.Increment(ref rocolaOsInfBuscadas);
                ManualResetEventSlim listo = new ManualResetEventSlim(false);
                object res = null;
                RocolaOsSpotifyCatalogoApi.BuscaAparte(q, delegate (object r, string error) { res = r; listo.Set(); });
                for (long hasta = Environment.TickCount64 + RocolaOsInfEsperaMs; !listo.Wait(100); ) if (rocolaOsInfParar || RocolaOsInfSuelta || RocolaOsInfSinTiempo || Environment.TickCount64 >= hasta) return -1;
                b = res as RocolaOsSpotifyCatalogoBusqueda;
            }
            if (b == null) return -1;
            InfArtista delArtista = null; if (rocolaOsInfIx != null) rocolaOsInfIx.Artistas.TryGetValue(p.ArtKey, out delArtista);
            bool yaSono;
            RocolaOsSpotifyCatalogoCancion c = RocolaOsInfEscoge(p, b.Canciones, delArtista, ped, out yaSono);
            if (c == null) return yaSono ? -2 : 0;
            p.Uri = c.Uri; p.DurMs = c.DuracionMs; p.Disco = c.Disco ?? ""; p.DiscoUri = c.DiscoUri; p.PortadaUrl = c.PortadaUrl; p.Explicita = c.Explicita; p.PorResolver = false;
            if (!string.IsNullOrEmpty(c.Titulo)) p.Titulo = c.Titulo;
            string[] fila = { p.ArtKey, p.TitKey, p.Uri, p.DurMs.ToString(CultureInfo.InvariantCulture), p.DiscoUri ?? "", p.PortadaUrl ?? "", Limpio(p.Titulo), Limpio(p.Disco) };
            rocolaOsInfUrisSabidas[p.Clave] = fila;
            try { File.AppendAllText(RocolaOs.Datos(RocolaOsInfArchivoUris), string.Join("\t", fila) + "\n", new UTF8Encoding(false)); } catch { }
            return 1;
        }
        // (infinito-b7) ¿ya sono esta version (su cancion de Spotify o su titulo de verdad)? Su propia clave no cuenta: es la que se esta buscando
        private static bool RocolaOsInfYaSono(InfPedido ped, InfPieza p, string uri, string titulo)
        {
            if (uri != null && ped.Recientes.Contains(uri)) return true;
            string clave = p.ArtKey + "\n" + RocolaOsInfTitKey(titulo);
            return clave != p.Clave && ped.Recientes.Contains(clave);
        }
        // (infinito-b7) DE LO QUE CONTESTO SPOTIFY: primero el titulo exacto y sin marcas (en vivo, remix...) que no se pidieron; luego el exacto; solo si
        // no hay, el que empieza igual (y nunca uno que es otra cancion conocida del artista: «Amor» no es «Amor de Hombre»). Lo que ya sono, no.
        private static RocolaOsSpotifyCatalogoCancion RocolaOsInfEscoge(InfPieza p, IEnumerable<RocolaOsSpotifyCatalogoCancion> canciones, InfArtista a, InfPedido ped, out bool yaSono)
        {
            yaSono = false;
            string pedidas = "," + RocolaOsCalidad.MarcasDe(p.Titulo) + ",";
            RocolaOsSpotifyCatalogoCancion mejor = null; int rango = 4;
            foreach (RocolaOsSpotifyCatalogoCancion c in canciones)
            {
                if (c == null || string.IsNullOrEmpty(c.Uri) || RocolaOsInfArtKey(c.Artista) != p.ArtKey) continue;
                // (la 59, bug infinito-1) con un invitado de la lista de corridos y banda de ahora no («CHANEL»: la tabla solo dice «Becky G»; Spotify, «Becky G, Peso Pluma»)
                if (RocolaOsInfNombresModernos(c.Artista, c.Titulo)) continue;
                string tk = RocolaOsInfTitKey(c.Titulo);
                bool exacto = tk == p.TitKey;
                if (!exacto)
                {
                    if (tk.Length == 0 || (!tk.StartsWith(p.TitKey, StringComparison.Ordinal) && !p.TitKey.StartsWith(tk, StringComparison.Ordinal))) continue;
                    if (a != null && a.Conocidas != null && a.Conocidas.Exists(x => x.TitKey == tk)) continue;
                }
                if (c.DuracionMs > 0 && (c.DuracionMs < RocolaOsInfMinMs || c.DuracionMs > RocolaOsInfMaxMs)) continue;
                if (c.Explicita != 0 && RocolaOsSpotifyExplicitas.Encendida) continue;
                bool limpio = true;
                string marcas = RocolaOsCalidad.MarcasDe(c.Titulo);
                if (marcas.Length > 0) foreach (string m in marcas.Split(',')) if (pedidas.IndexOf("," + m + ",", StringComparison.Ordinal) < 0) limpio = false;
                if (!limpio && (marcas.Contains("karaoke") || marcas.Contains("instrumental"))) continue;
                if (RocolaOsInfYaSono(ped, p, c.Uri, c.Titulo)) { yaSono = true; continue; }
                int r = (exacto ? 0 : 2) + (limpio ? 0 : 1);
                if (r < rango) { mejor = c; rango = r; }
            }
            return mejor;
        }
        // el titulo para la consulta: sin lo de entre parentesis ni la cola « - Remastered...» (Spotify lo encuentra mejor asi)
        private static string RocolaOsInfParaBuscar(string t)
        {
            StringBuilder b = new StringBuilder(t.Length); int prof = 0;
            foreach (char ch in t) { if (ch == '(' || ch == '[') { prof++; continue; } if (ch == ')' || ch == ']') { if (prof > 0) prof--; continue; } if (prof == 0 && ch != '"') b.Append(ch); }
            string s = b.ToString(); int g = s.IndexOf(" - ", StringComparison.Ordinal); if (g > 0) s = s.Substring(0, g);
            s = s.Trim();
            return s.Length > 0 ? s : t.Replace('"', ' ');
        }

        // ================================================================== el indice (tu musica, el catalogo y los gustos)
        private InfIndice RocolaOsInfConstruye(InfPedido ped)
        {
            long t0 = Environment.TickCount64;
            InfIndice ix = new InfIndice();
            string de;
            List<InfGusto> gustos = RocolaOsInfLeeGustos(CarpetaDatos, out de);
            HashSet<string> deGustos = new HashSet<string>(StringComparer.Ordinal); foreach (InfGusto g in gustos) deGustos.Add(g.ArtKey);
            try { string fuera = RocolaOs.Datos(RocolaOsInfArchivoFuera); if (File.Exists(fuera)) foreach (string r in File.ReadAllLines(fuera, Encoding.UTF8)) { string k = RocolaOsInfArtKey(r.Trim()); if (k.Length > 0 && !r.TrimStart().StartsWith("#", StringComparison.Ordinal)) ix.Fuera.Add(k); } } catch { }
            RocolaOsInfLeeParecidos(ix);   // (antes del catalogo: sus artistas toman de el su genero, su ano y su pais)
            RocolaOsPgCatalogo cat = RocolaOsPgDescarga.Actual;
            if (cat != null) RocolaOsInfLeeCatalogo(cat.Datos, ix, deGustos);
            int deAnios = RocolaOsAnios.Cambios;   // (antes de leer la tabla)
            ix.Anios = RocolaOsAnios.Publicado; rocolaOsInfIxAnios = deAnios;
            InfIndice viejo = rocolaOsInfIx;
            ix.Veces = ped.Veces ?? (viejo != null ? viejo.Veces : null);
            ix.GenCancion = ped.GenCancion ?? (viejo != null ? viejo.GenCancion : null);
            ix.GenDisco = ped.GenDisco ?? (viejo != null ? viejo.GenDisco : null);
            ix.GenArtista = ped.GenArtista ?? (viejo != null ? viejo.GenArtista : null);
            RocolaOsInfPonDiscos(ix, ped.Items ?? rocolaOsB2Items, ped.VecesArtista);
            // lo de Spotify que ya se sabia sigue valiendo
            if (viejo != null) foreach (InfArtista va in viejo.Artistas.Values) { InfArtista a; if (va.DeSpotify != null && ix.Artistas.TryGetValue(va.Key, out a)) { a.DeSpotify = va.DeSpotify; a.SpotifyPedido = true; } }
            RocolaOsInfCierraIndice(ix, gustos);
            // (la 59, infinito-12) lo que aqui se pide junto: artistas de tu musica pedidos en la misma tanda en 2 noches o mas
            int juntas = 0;
            if ((ped.Items ?? rocolaOsB2Items) != null && RocolaOsPedidas.Cargado)
            {
                Dictionary<string, string> rutaArtista = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (InfArtista a in ix.ConMusica)
                {
                    if (a.Discos != null) foreach (Album d in a.Discos) if (d != null && d.Tracks != null) foreach (Track t in d.Tracks) if (t != null && t.Path != null) rutaArtista[t.Path] = a.Key;
                    if (a.Sueltas != null) foreach (KeyValuePair<Track, Album> x in a.Sueltas) if (x.Key != null && x.Key.Path != null) rutaArtista[x.Key.Path] = a.Key;   // (las de un disco de varios artistas, a nombre del suyo)
                }
                juntas = RocolaOsInfJuntaTandas(ix, rutaArtista);
            }
            RocolaOs.Apunta(RocolaOsInfFuncion, "el indice: " + ix.ArtistasLocales + " artistas de tu musica, " + ix.ArtistasCatalogo + " del catalogo" + (cat == null ? " (sin catalogo)" : "") + ", " + ix.ArtistasTabla + " de la tabla de parecidos y " + ix.ArtistasDeMas + " solo con parecidos, " + juntas + " por lo que aqui se pide junto, " + gustos.Count + " canciones de gustos (" + de + "), "
                + ix.Fuera.Count + " artistas fuera; " + (Environment.TickCount64 - t0) + " ms");
            return ix;
        }
    }
}
