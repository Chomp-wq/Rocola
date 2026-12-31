// ROCOLA OS (la 59, decision D1 del dueno): SI SPOTIFY SE CAE, SUS CANCIONES ESPERAN. Clave `spotify_espera` (encendida de fabrica; con 0, como antes).
//   - Una de Spotify que no empieza a sonar (sin internet, sin sesion, Soloist trabado) ya no se tira: vuelve a su lugar de la fila. Mientras Spotify no
//     pueda, pasan primero las de tu musica (las demas siguen en su orden); con solo de Spotify en la fila, el infinito entra con tu musica.
//   - Se vuelve a probar una cada tanto (1 min, 3 min y ya 10; cada minuto si no hay nada mas que tocar: ahi probar no calla a nadie) y tambien en
//     cuanto vuelve el internet o la sesion, con un minuto entre un intento adelantado y otro. Spotify solo vuelve a contar como
//     bueno cuando una cancion suya SONO de verdad (reiniciar Soloist no basta). A los 10 minutos esperando se quitan; la pagada devuelve su credito
//     (lo del telefono y lo del infinito no se cobro: nada). Mientras tanto el infinito escoge de tu musica sin preguntar a Spotify.
//   - (la 65) UNA SOLA QUE NO EMPIEZA no calla a las demas de Spotify: si nada dice que Spotify este caido, la que sigue pasa delante (a los 5 s si la
//     rocola esta callada; si no, en el siguiente intento). Si esa suena y la mala vuelve a no empezar, es la cancion: se quita y devuelve su credito.
//     Si tampoco esa empieza, es Spotify: las dos vuelven a su orden y esperan como arriba.
//   - En pantalla, solo «Spotify no disponible»: el aviso al fallar y, con 45 s de silencio juntos sin nada mas que tocar, fijo abajo mientras esperan.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        private partial class PastillaView
        {
            internal bool EnVuelo { get { return llegaTick != 0 && unchecked(Environment.TickCount - llegaTick) < 0; } }   // (el boleto aun vuela hacia «En cola»)
        }
        internal const string RocolaOsSpEsperaFuncion = "spotify_espera";
        internal const long RocolaOsSpEsperaTopeMs = 600000;

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsSpEsperaRegistra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsSpEsperaFuncion, DeFabrica = true,
                Que = "si Spotify se cae, sus canciones esperan en la fila (hasta 10 min) y suena antes tu musica",
                Latido = f => f.RocolaOsSpEsperaLatido(),
            });
        }

        private sealed class SpEspera { internal long Desde; internal int Fallos, Sonadas; }   // (la 65) Desde 0: no espera; cuantas veces no empezo esta, y cuantas de Spotify habian sonado la ultima vez
        private static readonly ConditionalWeakTable<PlayItem, SpEspera> spEsperas = new ConditionalWeakTable<PlayItem, SpEspera>();
        private static volatile bool rocolaOsSpEsperaVa;   // (la mira la fuente desde el hilo del sonido)
        private static volatile bool rocolaOsSpSono;       // una de Spotify sono: se acabo la caida
        private long spNoHastaMs; private int spFallos; private bool spCaidaAntes, spParada;
        private long spAdelantadoMs;                      // cuando fue el ultimo intento de antes de tiempo (0: ninguno en esta caida)
        internal const long RocolaOsSpAdelantoMs = 60000;
        private long spFalloMs, spLatidoMs, spCalladaMs;  // cuando fallo la ultima, el latido de antes y lo callado junto en esta caida
        internal const long RocolaOsSpAvisoFijoMs = 45000;
        private static volatile bool rocolaOsSpCaido;     // (la mira tambien el hilo del infinito) D1 sabe que Spotify no toca

        private bool RocolaOsSinCobro(PlayItem it) { return RocolaOs.Activo && it != null && (RocolaOsTfNoDevuelve(it) || RocolaOsInfEs(it)); }
        private static int spSonadas;                     // (la 65) cuantas de Spotify empezaron a sonar en la sesion
        internal static void RocolaOsSpEsperaSono() { rocolaOsSpSono = true; rocolaOsSpCaido = false; Interlocked.Increment(ref spSonadas); }
        private bool spHuboCaida;                         // (la 65) en estos fallos se vio a Spotify caido, o no empezaron dos distintas: no es la cancion
        private PlayItem spCedio;                         // la que no empezo y dejo pasar a la siguiente
        internal const long RocolaOsSpCedeMs = 5000;
        private static int SpFallosDe(PlayItem it) { SpEspera m; return spEsperas.TryGetValue(it, out m) ? m.Fallos : 0; }
        // la primera de Spotify de la fila con menos fallos que n (la que menos lleve); -1: no hay (la del infinito no cuenta: entra cuando no hay nada mas)
        private int SpMenosFallos(int n)
        {
            int cual = -1;
            for (int i = 0; i < queue.Count && n > 0; i++) if (SpEsDeSpotify(queue[i]) && !RocolaOsInfEs(queue[i]) && SpFallosDe(queue[i]) < n) { n = SpFallosDe(queue[i]); cual = i; }
            return cual;
        }
        // ya toca probar otra vez: si fallo una sola y nada dice que Spotify este caido, se prueba con la que sigue
        private void SpCede()
        {
            if (spFallos != 1 || spHuboCaida || spCedio != null || queue.Count < 2 || !SpEsDeSpotify(queue[0]) || SpFallosDe(queue[0]) == 0) return;
            int i = SpMenosFallos(1); if (i < 1) return;
            PlayItem x = queue[i]; spCedio = queue[0]; queue.RemoveAt(i); queue.Insert(0, x); RefrescaCola(); SaveState();
            RocolaOs.Apunta(RocolaOsSpEsperaFuncion, "«" + (spCedio.Song.Title ?? "") + "» no empezo: se prueba con la que sigue, «" + (x.Song.Title ?? "") + "»");
        }

        private static bool SpCaidaVista() { RocolaOsSpotifyEstado e = RocolaOsSpotify.Estado; return RocolaOsRedVigila.SinInternet || !e.Ws || !e.Sesion; }
        private static bool SpEsDeSpotify(PlayItem it) { return it != null && !it.IsVideo && it.Song != null && RocolaOsSpotify.EsUriDeCancion(it.Song.Path); }
        // ¿esta de la fila no puede sonar ahora?
        private bool RocolaOsSpEsperaBloqueada(PlayItem it)
        {
            if (!rocolaOsSpEsperaVa || !SpEsDeSpotify(it)) return false;
            string no; return Environment.TickCount64 < spNoHastaMs || !RocolaOsSpotify.PuedePedir(out no);
        }
        // g2180 (PlayNext): pone delante la primera que si puede sonar; true si ninguna puede (no se toma: esperan)
        private bool RocolaOsSpEsperaPrimero()
        {
            if (RocolaOsArr68SuTurno()) { spParada = true; return true; }   // (la 68) la que se reanuda al prender conserva su turno unos segundos
            if (queue.Count == 0 || !RocolaOsSpEsperaBloqueada(queue[0])) return false;
            for (int i = 1; i < queue.Count; i++)
            {
                if (RocolaOsSpEsperaBloqueada(queue[i])) continue;
                PlayItem x = queue[i]; queue.RemoveAt(i); queue.Insert(0, x); RefrescaCola(); SaveState();
                return false;
            }
            spParada = true;
            return true;
        }

        // acabo la que sonaba (antes de elegir la siguiente): si era de Spotify y nunca sono, vuelve a la fila a esperar
        private bool RocolaOsSpEsperaAcabo()
        {
            RocolaOsFuenteSpotify f = reader as RocolaOsFuenteSpotify;
            PlayItem it = nowPlaying;
            if (f != null && !f.Aparta && it != null) spEsperas.Remove(it);   // (la que si sono, si vuelve a la fila por «Repetir la lista», empieza de cero)
            if (f == null || !f.Aparta || !SpEsDeSpotify(it) || RocolaOsInfEs(it) || RocolaOsCasaReg.Es(it)) return false;
            long ahora = Environment.TickCount64;
            // (la 65) si ya no habia empezado y entre tanto otra de Spotify si sono, es la cancion: se quita y devuelve su credito
            SpEspera m = spEsperas.GetValue(it, k => new SpEspera());
            int sonadas = Volatile.Read(ref spSonadas);
            if (m.Fallos > 0 && m.Sonadas != sonadas && !SpCaidaVista())
            {
                bool pagada = !RocolaOsTfNoDevuelve(it);
                spEsperas.Remove(it);
                RocolaOs.Apunta(RocolaOsSpEsperaFuncion, "«" + (it.Song.Title ?? "") + "» no empieza y otras de Spotify si: se quita" + (pagada ? " y devuelve su credito" : ""));
                if (pagada) { rocolaOsSpDevueltaYa = it; RocolaOsSpotifyDevuelve(); }   // (barrido 70) devuelta: no se guarda como «sonando»
                return true;
            }
            m.Fallos++; m.Sonadas = sonadas; if (m.Desde == 0) m.Desde = ahora;
            spFallos++; spFalloMs = ahora; rocolaOsSpCaido = true;
            spNoHastaMs = ahora + (spFallos == 1 ? 60000 : spFallos == 2 ? 180000 : RocolaOsSpEsperaTopeMs);
            int lugar = 0, cedio = spCedio != null && spCedio != it ? queue.IndexOf(spCedio) : -1; spCedio = null;
            if (cedio >= 0) { lugar = cedio + 1; spHuboCaida = true; }   // tampoco la que paso delante: es Spotify, y las dos quedan en su orden
            else if (m.Fallos > 1) lugar = SpMenosFallos(m.Fallos) + 1;   // (la que falla otra vez, detras de la que menos ha fallado)
            queue.Insert(lugar, it);
            RefrescaCola();
            RocolaOs.Apunta(RocolaOsSpEsperaFuncion, "«" + (it.Song.Title ?? "") + "» no empezo: espera en la fila (fallo " + spFallos + "); creditos " + credits);
            ShowToast(RocolaOsSpDisp.AvisoCorto, System.Drawing.Color.FromArgb(200, 130, 35));
            return true;
        }

        // LOS DATOS DE LAS DE SPOTIFY DE LA FILA, para volver a armarlas tras un apagon o una reapertura (en el estado vivo solo va su direccion)
        private Dictionary<string, string> spDatos; private List<string> spDatosOrden;
        private static string SpDatosArchivo() { return Path.Combine(CarpetaDatos, "rocola_estado_spotify.txt"); }
        private readonly RocolaOsNoPisa spDatosLectura = new RocolaOsNoPisa("spotify"); private bool spDatosDebe; private int spDatosEsperas;   // (la 65, K-1)
        private void SpDatosCarga(bool ya = false)
        {
            if (!spDatosLectura.Toca(spDatos != null, ya)) return;
            // (la 65, K-1) lo apuntado mientras no se podia leer va detras de lo de antes; con una lectura fallida, las de Spotify de la fila no volvian al reabrir
            Dictionary<string, string> vivos = spDatos; List<string> vivosOrden = spDatosOrden;
            spDatos = new Dictionary<string, string>(); spDatosOrden = new List<string>();
            try
            {
                foreach (string l in spDatosLectura.Lee(SpDatosArchivo()))
                { int t = l.IndexOf('\t'); if (t > 0 && !spDatos.ContainsKey(l.Substring(0, t))) { spDatos[l.Substring(0, t)] = l; spDatosOrden.Add(l.Substring(0, t)); } }
            }
            catch { }
            if (vivos != null) foreach (string u in vivosOrden) if (!spDatos.ContainsKey(u)) { spDatos[u] = vivos[u]; spDatosOrden.Add(u); }
        }
        private bool SpDatosApunta(PlayItem it)
        {
            if (!SpEsDeSpotify(it) || spDatos.ContainsKey(it.Song.Path)) return false;
            RocolaOsSpotifyPista p; if (!RocolaOsSpotify.Pistas.TryGetValue(it.Song.Path, out p)) return false;
            spDatos[p.Uri] = string.Join("\t", p.Uri, SpUnaLinea(p.Titulo), SpUnaLinea(p.Artista), SpUnaLinea(p.Disco), p.DuracionMs.ToString(), SpUnaLinea(p.PortadaUrl), SpUnaLinea(p.DiscoUri), p.Explicita.ToString());
            spDatosOrden.Add(p.Uri);
            while (spDatosOrden.Count > 120) { spDatos.Remove(spDatosOrden[0]); spDatosOrden.RemoveAt(0); }
            return true;
        }
        private static string SpUnaLinea(string s) { return (s ?? "").Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' '); }
        private void SpDatosGuarda()
        {
            if (nowPlaying == null && queue.Count == 0) return;
            SpDatosCarga();
            bool nuevo = SpDatosApunta(nowPlaying);
            for (int i = 0; i < queue.Count; i++) nuevo |= SpDatosApunta(queue[i]);
            if (!nuevo && !spDatosDebe) return;
            if (!spDatosLectura.Aparta(SpDatosArchivo())) { spDatosDebe = true; return; }
            spDatosDebe = false;
            StringBuilder sb = new StringBuilder();
            foreach (string u in spDatosOrden) sb.Append(spDatos[u]).Append('\n');
            string texto = sb.ToString(), f = SpDatosArchivo();
            // (cel-7) por RocolaOsEscribeDetras: con el cerrojo solo, dos de Spotify seguidas podian escribirse al reves y al reabrir la ultima ya no estaba en la fila
            RocolaOsEscribeDetras.Guarda(w => ThreadPool.QueueUserWorkItem(x => w()), f, () => { File.WriteAllText(f + ".nuevo", texto); File.Move(f + ".nuevo", f, true); }, ex => { });
        }
        // g2183 (RestoreState): la de Spotify que estaba en la fila se vuelve a armar; null = no es de Spotify o no se sabe de ella (lo de antes)
        private PlayItem RocolaOsSpRestaura(string uri, bool video)
        {
            if (video || !RocolaOs.Activo || !RocolaOs.Encendida("spotify") || !RocolaOsSpotify.EsUriDeCancion(uri)) return null;
            SpDatosCarga(); if (spDatosLectura.Mala && spDatosEsperas < 5) { spDatosEsperas++; System.Threading.Thread.Sleep(100); SpDatosCarga(true); }   // (como mucho medio segundo, sean las que sean)
            string l; if (!spDatos.TryGetValue(uri, out l)) return null;
            string[] c = l.Split('\t'); if (c.Length < 8) return null;
            int ms, ex; int.TryParse(c[4], out ms); if (!int.TryParse(c[7], out ex)) ex = 0;
            RocolaOsSpotifyPista p = new RocolaOsSpotifyPista { Uri = uri, Titulo = c[1], Artista = c[2], Disco = c[3], DuracionMs = ms, PortadaUrl = c[5], DiscoUri = c[6], Explicita = ex };
            RocolaOsSpotify.Pistas[uri] = p;
            Track t = new Track(); t.Path = uri; t.Title = p.Titulo; t.Artist = p.Artista; t.Album = p.Disco; t.Genre = "";
            string portada = RocolaOsSpotify.PidePortada(p);
            PlayItem it = new PlayItem(); it.IsVideo = false; it.Song = t; it.Disc = portada != null ? RocolaOsSpotifyDiscoDePortada(p, portada) : null;
            if (portada == null) RocolaOsSpotifyPortadaPendiente(p);
            RocolaOs.Apunta(RocolaOsSpEsperaFuncion, "«" + p.Titulo + "» vuelve a la fila");
            return it;
        }

        private void RocolaOsSpEsperaLatido()
        {
            if (RocolaOs.Encendida("spotify")) SpDatosGuarda();
            RocolaOsArr68TurnoMira();
            rocolaOsSpEsperaVa = RocolaOs.Encendida(RocolaOsSpEsperaFuncion) && RocolaOsSpotify.Encendido;
            if (!rocolaOsSpEsperaVa) { rocolaOsSpCaido = false; RocolaOsSpAvisoFijo(false); return; }
            long ahora = Environment.TickCount64;
            // una ya sono: se acabo la caida. Volvio el internet o la sesion: un intento antes de tiempo, sin olvidar los fallos
            bool caida = SpCaidaVista();
            if (spFallos > 0 && caida) spHuboCaida = true;
            if (rocolaOsSpSono) { rocolaOsSpSono = false; spFallos = 0; spHuboCaida = false; spCedio = null; spNoHastaMs = 0; spAdelantadoMs = 0; spCalladaMs = 0; }
            else if (spFallos > 0 && spNoHastaMs > ahora && spCaidaAntes && !caida)
            {
                spAdelantadoMs = spAdelantadoMs == 0 ? ahora : Math.Max(ahora, spAdelantadoMs + RocolaOsSpAdelantoMs);
                spNoHastaMs = Math.Min(spNoHastaMs, spAdelantadoMs);
            }
            // callada y sin nada mas que tocar: se prueba cada minuto
            if (spFallos > 0 && spParada && nowPlaying == null) spNoHastaMs = Math.Min(spNoHastaMs, spFalloMs + (spFallos == 1 && !spHuboCaida && SpMenosFallos(1) >= 0 ? RocolaOsSpCedeMs : RocolaOsSpAdelantoMs));   // (la 65: con otra que no ha fallado, a los 5 s)
            spCaidaAntes = caida;
            // las que llevan 10 minutos sin poder sonar se quitan (la pagada devuelve su credito)
            bool quito = false;
            for (int i = queue.Count - 1; i >= 0; i--)
            {
                PlayItem it = queue[i];
                if (!SpEsDeSpotify(it)) continue;
                SpEspera m;
                if (!RocolaOsSpEsperaBloqueada(it)) { if (spFallos == 0 && spEsperas.TryGetValue(it, out m)) m.Desde = 0; continue; }
                m = spEsperas.GetValue(it, k => new SpEspera()); if (m.Desde == 0) { m.Desde = ahora; continue; }
                if (ahora - m.Desde < RocolaOsSpEsperaTopeMs) continue;
                queue.RemoveAt(i); quito = true;
                bool pagada = !RocolaOsTfNoDevuelve(it) && !RocolaOsInfEs(it);
                RocolaOs.Apunta(RocolaOsSpEsperaFuncion, "«" + (it.Song.Title ?? "") + "» espero 10 minutos: se quita" + (pagada ? " y devuelve su credito" : ""));
                if (pagada) RocolaOsSpotifyDevuelve();
            }
            if (quito) { RefrescaCola(); SaveState(); }
            // lo callado: nada sonando (o una de Spotify que aun no suena) con alguna suya esperando
            long paso = spLatidoMs == 0 ? 0 : Math.Min(5000, ahora - spLatidoMs); spLatidoMs = ahora;
            RocolaOsFuenteSpotify fu = reader as RocolaOsFuenteSpotify;
            bool parada = spFallos > 0 || (spParada && nowPlaying == null);   // (sin sesion o sin internet ni se llega a intentar: tambien esta esperando)
            bool espera = parada && queue.Exists(SpEsDeSpotify);
            if (!espera && !(fu != null && fu.CuadrosSonido == 0)) spCalladaMs = 0;
            else if (parada && (nowPlaying == null || (fu != null && fu.CuadrosSonido == 0))) spCalladaMs += paso;
            // el infinito no pregunta a Spotify mientras se sabe caido (sin nada suyo esperando, el dato caduca a los 10 minutos del ultimo fallo)
            rocolaOsSpCaido = spFallos > 0 && (espera || ahora - spFalloMs < RocolaOsSpEsperaTopeMs);
            RocolaOsSpAvisoFijo(espera && nowPlaying == null && spCalladaMs >= RocolaOsSpAvisoFijoMs);
            if (ahora >= spNoHastaMs) SpCede();
            // estaban todas esperando y ya se puede con alguna (o entro tu musica): sigue
            if (nowPlaying != null || queue.Count == 0) spParada = false;
            else if (spParada && !RocolaOsSpEsperaPrimero()) { spParada = false; PlayNext(); }
        }
        // «Spotify no disponible» fijo abajo, en lugar de «Elige tu cancion», mientras la rocola calla esperandolo
        private void RocolaOsSpAvisoFijo(bool va)
        {
            if (RocolaOsT59.SpCaido == va) return;
            RocolaOsT59.SpCaido = va;
            RocolaOs.Apunta(RocolaOsSpEsperaFuncion, va ? "45 s callada: «Spotify no disponible» queda puesto" : "se quita el aviso fijo");
            UpdateNowPlayingUI();
        }
    }
}
