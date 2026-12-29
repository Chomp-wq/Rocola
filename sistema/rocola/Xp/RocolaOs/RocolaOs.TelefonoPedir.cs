// ROCOLA OS (la 55, encargo TF; decision del dueno del 9-12-2026, «F12 SE HACE ASI», y la del 11-12-2026, quitar deslizando): PEDIR LA MUSICA DESDE LA APLICACION DEL TELEFONO.
// Todo detras de la clave `telefono_pedir` (rocola_os.txt; APAGADA DE FABRICA hasta que el dueno apruebe las capturas): apagada, la pagina del telefono, su estado y la rocola salen
// como hoy (ni una clave nueva en el JSON, ni una linea nueva en la pagina; los ganchos solo anotan «lo que sono antes»).
//   BUSCAR       el mismo buscador de la rocola (el motor nuevo si su indice esta listo; si no, lo escrito dentro del nombre) y, con Spotify, lo que ya contesto la API o una pregunta
//                aparte (BuscaAparte: no pisa la del buscador de la pantalla) con tope; solo canciones (los discos y los artistas se buscan en la rocola).
//   PONER UNA    la rocola se despierta si estaba en la atraccion; se CREA UN CREDITO y se GASTA AL INSTANTE en esa cancion (credits++ y AddItem en el mismo paso, en el hilo de la
//                pantalla): si no entra (la repetida, la danada, Spotify sin poder, la fila llena) el credito se quita en el mismo paso; si entra pero despues no puede sonar, XP quiere
//                devolver el credito y NO se devuelve (RocolaOsCasaDevuelve y el nucleo de Spotify lo miran): nunca queda un credito regalado. No cuenta como moneda ni en las
//                estadisticas de XP; el diario de la noche lo cuenta aparte («desde el telefono»).
//   MOVER, SALTAR, REGRESAR, QUITAR (deslizando o con el boton «Quitar») y «Quitada · Deshacer» unos 5 s.
//   EL CREDITO DE LA PEDIDA DE UN CLIENTE (con lo recomendado, a confirmar por el dueno): si se QUITA de la fila o se SALTA antes de la mitad vuelve a la rocola como credito (RocolaOsDevuelvePagada,
//                con su cuenta en las devueltas del diario); mover no lo toca (la cancion sigue pagada y suena); lo que puso el telefono no devuelve nada; regresar no cobra. Deshacer quita
//                otra vez el credito devuelto (si ya se gasto, no se puede deshacer y lo dice).
//   TOPES        30 en la fila; por minuto, el dueno sin tope (la 65: «Quita ese limite...») y un encargado 6; las ordenes siguen con su tope de 5 por segundo por telefono.
// Todo corre en el HILO DE LA PANTALLA (RocolaOsTelefonoMando.Ejecuta -> RocolaOs.Encarga) con la llave del telefono; la bitacora apunta cada cosa con el NOMBRE del telefono (nunca su llave).
// Ganchos (Codigo/; solo apuntan lo que sono justo antes, para «regresar»): g1530 (PlayNext con la fila vacia), g1531 (PlayNext al pasar a la siguiente) y g1532 (el relevo sin pausa, PasaRelevo).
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
    internal static class RocolaOsTelefonoPedir
    {
        internal const string Clave = "telefono_pedir";
        internal const int PorMinuto = 6, FilaMaxima = 30, DeshacerSeg = 5, ResultadosLocales = 20, ResultadosSpotify = 10;
        internal static bool Activa { get { return RocolaOs.Activo && RocolaOs.AjusteSiNo(Clave); } }

        // (la 59, ERRORES-59 punto 24) las de Spotify que puso un telefono ya NO se recuerdan por su uri (un diccionario por cancion): si un cliente
        // y el telefono ponian la misma, al cliente no se le devolvia lo suyo y la del telefono podia salir devuelta como credito regalado. Ahora la
        // marca va en cada lugar de la fila (TfMarca) y pasa a la fuente de Spotify de ESE lugar al armar su cadena (RocolaOsTfMarcaLector).

        // el tope por minuto de cada telefono
        private static readonly Dictionary<string, Queue<long>> recientes = new Dictionary<string, Queue<long>>(StringComparer.Ordinal);
        internal static bool PasaTope(string nombre, out int quedan, int porMinuto = PorMinuto)
        {
            long ahora = Environment.TickCount64;
            lock (recientes)
            {
                Queue<long> q; string k = nombre ?? "";
                if (!recientes.TryGetValue(k, out q)) { if (recientes.Count >= 32) recientes.Clear(); q = new Queue<long>(); recientes[k] = q; }
                while (q.Count > 0 && ahora - q.Peek() >= 60000) q.Dequeue();
                quedan = Math.Max(0, porMinuto - q.Count);
                if (q.Count >= porMinuto) return false;
                q.Enqueue(ahora); quedan--; return true;
            }
        }
        internal static void DevuelveTope(string nombre)   // (la pedida no entro: no gasta el tope)
        {
            lock (recientes) { Queue<long> q; if (recientes.TryGetValue(nombre ?? "", out q) && q.Count > 0) { long[] a = q.ToArray(); q.Clear(); for (int i = 0; i < a.Length - 1; i++) q.Enqueue(a[i]); } }
        }
    }

    public partial class Form1
    {
        // ================================================================== lo que se recuerda de cada cancion de la fila
        private sealed class TfMarca { internal long Id; internal bool Tel, NoDevuelve; internal string Quien = ""; }
        private static readonly ConditionalWeakTable<PlayItem, TfMarca> tfMarcas = new ConditionalWeakTable<PlayItem, TfMarca>();
        private static long tfIds;
        private TfMarca TfDe(PlayItem it, bool crea)
        {
            if (it == null) return null;
            TfMarca m;
            if (tfMarcas.TryGetValue(it, out m)) return m;
            if (!crea) return null;
            m = new TfMarca { Id = ++tfIds }; tfMarcas.Add(it, m); return m;
        }
        private long TfId(PlayItem it) { return TfDe(it, true).Id; }
        // lo que XP no debe devolver si falla: lo que puso un telefono o una que se repite (g832 via RocolaOsCasaDevuelve)
        private bool RocolaOsTfNoDevuelve(PlayItem it) { TfMarca m = TfDe(it, false); return m != null && (m.Tel || m.NoDevuelve); }

        // g1751 y g1752 (la 59, ERRORES-59 punto 24; Codigo/Form1.Sonido.cs, StartOpenedTrack, y Codigo/Form1.SinPausa.cs, el relevo sin pausa): al
        // armar la cadena de un lugar de la fila con su lector, si ese lugar lo puso un telefono (o no devuelve nada: regresar, el infinito) y suena
        // desde Spotify, su fuente no devuelve el credito si falla (SinDevolver, como la casa y la sustituida). Devuelve lo mismo que recibe.
        private static PlayItem RocolaOsTfMarcaLector(PlayItem it, IAudioSource lector)
        {
            TfMarca m;
            if (it != null && tfMarcas.TryGetValue(it, out m) && (m.Tel || m.NoDevuelve))
            {
                RocolaOsFuenteSpotify f = lector as RocolaOsFuenteSpotify;
                if (f != null) Volatile.Write(ref f.SinDevolver, true);
            }
            return it;
        }

        // g1750, g1747, g1753 y g1754 (la 59, ERRORES-59 punto 25; Codigo/Form1.Datos.cs, SaveState y RestoreState): LA MARCA DEL TELEFONO EN EL ESTADO
        // VIVO. Antes vivia solo en memoria: tras un apagon cada una de Spotify que puso el telefono volvia como un credito que nadie pago, y las MP3
        // perdian la marca (quitarlas o que fallaran devolvia un credito regalado). Ahora el renglon de la fila dice de quien es en su primera letra:
        // «S» la de un cliente (como siempre), «T» la que puso un telefono y «N» la que no devuelve nada (regresar); «I» la del infinito que suena; «V» un video. Un estado viejo
        // (todo «S») se lee como antes, y un programa viejo lee «T» y «N» como «S» (una cancion).
        private static char RocolaOsTfTipo(PlayItem it)
        {
            if (it == null || it.IsVideo) return 'V';
            // (la 59) sin mirar si Rocola OS esta encendido: si abrio sin el (arranque seguro), la marca que venia guardada sigue y se vuelve a guardar; si no,
            // lo del celular y lo gratis pasaba por pagado y devolvia creditos. En la de XP nada lleva marca: siempre «S»
            if (RocolaOsInfEs(it)) return 'I';   // (fiesta-9: la del infinito que suena)
            TfMarca m;
            if (!tfMarcas.TryGetValue(it, out m)) return 'S';
            return m.Tel ? 'T' : m.NoDevuelve ? 'N' : 'S';
        }
        // (RestoreState) la que ya no esta: solo la de un cliente vuelve como credito (lo del telefono y lo que no devuelve no lo pago nadie)
        private static bool RocolaOsTfDaCredito(char tipo) { return tipo != 'T' && tipo != 'N' && tipo != 'I'; }
        // (RestoreState) la marca vuelve a su lugar de la fila; devuelve lo mismo que recibe
        private PlayItem RocolaOsTfRestaura(PlayItem it, char tipo)
        {
            if (tipo == 'I') return RocolaOs.Activo ? RocolaOsInfRestaura(it) : null;
            if (it != null && (tipo == 'T' || tipo == 'N'))
            {
                TfMarca m = TfDe(it, true);
                if (tipo == 'T') m.Tel = true; else m.NoDevuelve = true;
            }
            return it;
        }

        // g1530, g1531 y g1532: lo que sono justo antes (para «regresar»); devuelve lo mismo que recibe
        private PlayItem tfAnterior;
        // (la 65) la pagada que «Saltar» del telefono corto devolviendo su credito, y lo que quedaba menos lo echado por moneda: si nadie ha gastado desde entonces, ese
        // credito sigue ahi y «Regresar» a ella lo toma otra vez (con credits > 0 nada mas, se le quitaba al que echo su moneda despues de que otro lo gasto)
        private PlayItem tfSaltadaDevuelta; private long tfSaltadaQueda;
        private PlayItem RocolaOsTfAntes(PlayItem prev)
        {
            if (prev != null && !prev.IsVideo && prev.Song != null) tfAnterior = prev;
            return prev;
        }

        private sealed class TfResultado { internal object Dato; internal bool Spotify; internal long Hasta; internal string Tel; internal long Vez; }
        private readonly Dictionary<string, TfResultado> tfRes = new Dictionary<string, TfResultado>(StringComparer.Ordinal);
        // (la 59, telefono-2) cuantas busquedas lleva cada telefono: de cada uno se guardan solo los resultados de sus dos ultimas (la pagina muestra la ultima, o la
        // de antes mientras otra va en camino). Antes, al pasar de 400 se borraban TODOS: las busquedas de un telefono dejaban al otro con «Esa búsqueda ya caducó».
        private readonly Dictionary<string, long> tfVueltas = new Dictionary<string, long>(StringComparer.Ordinal);
        private const int TfResTope = 400, TfResDeja = 300;

        // empieza una busqueda de ESE telefono: quita lo vencido y sus resultados de antes de su penultima; si aun pasa del tope, los mas viejos. Da su vuelta.
        private long TfPodaRes(string nombre, long ahora)
        {
            nombre = nombre ?? "";
            long vez; tfVueltas.TryGetValue(nombre, out vez); vez++; tfVueltas[nombre] = vez;
            if (tfVueltas.Count > 64) { tfVueltas.Clear(); tfVueltas[nombre] = vez; }   // (nombres de telefonos: 5 como mucho; por si acaso)
            List<string> fuera = new List<string>();
            foreach (KeyValuePair<string, TfResultado> kv in tfRes)
                if (kv.Value.Hasta < ahora || (kv.Value.Tel == nombre && kv.Value.Vez < vez - 1)) fuera.Add(kv.Key);
            foreach (string k in fuera) tfRes.Remove(k);
            if (tfRes.Count > TfResTope) TfPodaViejos(tfRes, TfResDeja, v => v.Hasta, v => v.Tel);
            return vez;
        }

        // pasado el tope quedan `deja`: se van los mas viejos (Hasta sigue el orden en que se crearon), repartido por telefono: quien tiene menos que
        // su parte lo conserva todo y los demas se reparten el resto. Asi lo que un telefono llena no le borra al otro lo que tiene en pantalla.
        private static void TfPodaViejos<T>(Dictionary<string, T> d, int deja, Func<T, long> hasta, Func<T, string> tel)
        {
            Dictionary<string, List<KeyValuePair<string, T>>> porTel = new Dictionary<string, List<KeyValuePair<string, T>>>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, T> kv in d)
            {
                List<KeyValuePair<string, T>> l; string t = tel(kv.Value) ?? "";
                if (!porTel.TryGetValue(t, out l)) porTel[t] = l = new List<KeyValuePair<string, T>>();
                l.Add(kv);
            }
            List<List<KeyValuePair<string, T>>> listas = new List<List<KeyValuePair<string, T>>>(porTel.Values);
            listas.Sort((a, b) => a.Count.CompareTo(b.Count));
            for (int i = 0; i < listas.Count; i++)
            {
                List<KeyValuePair<string, T>> l = listas[i];
                int queda = Math.Min(l.Count, deja / (listas.Count - i)); deja -= queda;
                if (queda == l.Count) continue;
                l.Sort((a, b) => hasta(a.Value).CompareTo(hasta(b.Value)));
                for (int j = 0; j < l.Count - queda; j++) d.Remove(l[j].Key);
            }
        }
        private sealed class TfDeshacer { internal PlayItem It; internal int Indice; internal bool Devuelto; internal long Queda, Hasta; internal string Titulo = ""; internal InfRechazo Rechazo; }
        private TfDeshacer tfDeshacer;

        // (la 59) el nombre como se lee en la rocola, sin el numero de pista del archivo («03 - Titulo»). SOLO para lo que se manda al telefono: ni el titulo guardado ni las claves cambian
        internal static string TelTitulo(string titulo, string ruta) { return RocolaOsSpotify.EsUriDeCancion(ruta) ? titulo : RocolaOsRep59SinCero(TituloSinPista(titulo) ?? ""); }   // (la 59) tambien «02 Titulo», sin guion
        private static string TelTitulo(PlayItem it, string titulo) { return it != null && !it.IsVideo && it.Song != null ? TelTitulo(titulo, it.Song.Path) : titulo; }

        private static string TfTitulo(PlayItem it)
        {
            string t = "", a = "";
            try { if (it.IsVideo) it.TituloArtista(out t, out a); else if (it.Song != null) { t = it.Song.Title ?? ""; a = it.Song.Artist ?? ""; } } catch { }
            return RocolaOsVida.Limpia(TelTitulo(it, t));
        }
        private bool TfEsSpotify(PlayItem it) { return it != null && !it.IsVideo && it.Song != null && RocolaOsSpotify.EsUriDeCancion(it.Song.Path); }
        private string TfDeQuien(PlayItem it)
        {
            TfMarca m = TfDe(it, false);
            if (m != null && m.Tel) return "telefono";
            if (RocolaOsCasaReg.Es(it)) return "casa";
            if (RocolaOsInfEs(it)) return "infinito";   // (la 59)
            return TfEsSpotify(it) ? "spotify" : "cliente";
        }
        private void TfDespierta()
        {
            lastInput = DateTime.Now; lastInputTick = Environment.TickCount;
#if ROCOLA_GPU
            if (gpuEnabled && gpuPanel != null) gpuPanel.TouchUi();
#endif
            if (attractOn) ExitAttract();
        }
        private int TfIndice(long k) { for (int i = 0; i < queue.Count; i++) { TfMarca m = TfDe(queue[i], false); if (m != null && m.Id == k) return i; } return -1; }
        // ¿la que suena esta por acabar? (ni se mueve, ni se quita lo que viene detras: el adelanto de Spotify y el relevo ya estan en marcha)
        private bool TfPorAcabar()
        {
            if (RocolaOsPausaFiesta.Quiere) return false;   // (en pausa no llega el final: la fila se puede mover; si el relevo ya entro, TfSueltaRelevo)
            try { IAudioSource r = nowPlaying != null && !nowPlaying.IsVideo ? reader : null; if (r == null) return false; double q = (r.TotalTime - r.CurrentTime).TotalSeconds; return q >= 0 && q <= 4; } catch { return false; }
        }

        // (la 59, ERRORES-59 punto 22) EL RELEVO SIN PAUSA YA ARMADO. En los ultimos 12 s (PreparaAntesSeg) la primera de la fila ya esta
        // armada para entrar sin pausa y PasaRelevo la pone aunque ya no este en la fila: quitarla devolvia el credito y sonaba gratis, y
        // mover o deshacer no cambiaba la siguiente. Antes de tocar la primera se retira lo armado, como SiguienteConElInterruptor; si ya
        // entro (Cancela da false) no se toca la fila. Lo retirado se vuelve a calentar con la que quede primera (PrecalientaSiguiente).
        private bool RocolaOsTfSueltaRelevo()
        {
            CadenaCancion p = cadenaPreparada;
            if (p == null) return true;
            Encadenado s = secuencia;
            if (s == null || !s.Cancela(p)) return false;
            cadenaPreparada = null;
            if (p.Conversion != null) p.Conversion.NoSigue();
            RocolaOsCadenaNuevaNoSigue(p);
            if (p.Lector != null) try { p.Lector.Dispose(); } catch { }
            warmSongPath = null;
            return true;
        }

        // ================================================================== el estado que ve la pagina (solo con la clave encendida)
        internal string RocolaOsTfEstado()
        {
            StringBuilder s = new StringBuilder(1800);
            s.Append("\"pedir\":{\"on\":true,\"creditos\":").Append(TelN(credits)).Append(",\"suena\":");
            PlayItem n = nowPlaying;
            if (n == null) s.Append("null");
            else
            {
                string t = "", a = "";
                try { if (n.IsVideo) n.TituloArtista(out t, out a); else if (n.Song != null) { t = n.Song.Title ?? ""; a = RocolaOsD59bArtista(n, n.Song.Artist ?? ""); } } catch { }
                s.Append("{\"t\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsVida.Limpia(TelTitulo(n, t)))).Append(",\"a\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsVida.Limpia(a)))
                    .Append(",\"de\":").Append(RocolaOsTelefonoServidor.Q(TfDeQuien(n))).Append(",\"cv\":").Append(RocolaOsTelefonoServidor.Q(IdeasPortada(n))).Append(",\"pv\":").Append(RocolaOsTelefonoServidor.Q(TfTapa(n))).Append('}');
            }
            s.Append(",\"cola\":[");
            int hay = queue.Count, mostrar = Math.Min(hay, RocolaOsFiestaFilaTotal);
            for (int i = 0; i < mostrar; i++)
            {
                PlayItem q = queue[i]; if (q == null) continue;
                string t2 = "", a2 = "";
                try { if (q.IsVideo) q.TituloArtista(out t2, out a2); else if (q.Song != null) { t2 = q.Song.Title ?? ""; a2 = RocolaOsD59bArtista(q, q.Song.Artist ?? ""); } } catch { }
                s.Append(i > 0 ? "," : "").Append("{\"k\":").Append(TelN(TfId(q))).Append(",\"t\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsVida.Limpia(TelTitulo(q, t2)))).Append(",\"a\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsVida.Limpia(a2)))
                    .Append(",\"de\":").Append(RocolaOsTelefonoServidor.Q(TfDeQuien(q))).Append(",\"cv\":").Append(RocolaOsTelefonoServidor.Q(IdeasPortada(q))).Append(",\"pv\":").Append(RocolaOsTelefonoServidor.Q(TfTapa(q))).Append('}');
            }
            s.Append("],\"mas\":").Append(TelN(Math.Max(0, hay - mostrar)));
            string noReg = TfNoRegresa(), noSal = TfNoSalta();
            s.Append(",\"regresa\":").Append(TelB(noReg == null)).Append(",\"motivoRegresa\":").Append(RocolaOsTelefonoServidor.Q(noReg ?? ""))
                .Append(",\"salta\":").Append(TelB(noSal == null)).Append(",\"motivoSalta\":").Append(RocolaOsTelefonoServidor.Q(noSal ?? ""));
            string spAviso = "";
            bool spOk = RocolaOs.Encendida("spotify") && RocolaOsSpotifyCatalogoVa && RocolaOsSpotifyCatalogoApi.HayLlave;
            if (spOk) { try { if (!RocolaOsSpDisp.Disponible) { spOk = false; spAviso = RocolaOsSpDisp.Aviso ?? ""; } } catch { } }
            s.Append(",\"spotify\":{\"ok\":").Append(TelB(spOk)).Append(",\"aviso\":").Append(RocolaOsTelefonoServidor.Q(spAviso)).Append('}');
            TfDeshacer d = tfDeshacer; long ahora = Environment.TickCount64;
            if (d != null && ahora > d.Hasta) { tfDeshacer = d = null; }
            s.Append(",\"deshacer\":{\"hay\":").Append(TelB(d != null)).Append(",\"t\":").Append(RocolaOsTelefonoServidor.Q(d != null ? TelTitulo(d.It, d.Titulo) : ""))
                .Append(",\"seg\":").Append(TelN(d != null ? Math.Max(1, (d.Hasta - ahora + 999) / 1000) : 0)).Append('}');
            s.Append(RocolaOsInfEstado());   // (la 59: el infinito; vacio con su funcion apagada)
            s.Append(",\"tope\":").Append(TelN(TfMinutoMax)).Append('}');
            return s.ToString();
        }

        // (la 57) el id de la portada de una de la fila para «Pedir música» (RocolaOs.TelefonoTapas.cs: la lee de fondo aunque la pantalla no la tenga en memoria); "" sin portada
        private static string TfTapa(PlayItem it)
        {
            try { Album d = it != null ? it.Disc : null; return d == null ? "" : RocolaOsTelefonoTapas.Apunta(d.CoverPath, null); }
            catch { return ""; }
        }

        private string TfNoRegresa()
        {
            PlayItem p = tfAnterior;
            if (p == null || p.Song == null) return "Todavía no hay una canción anterior.";
            if (TfEsSpotify(p)) return "La anterior era de Spotify: no se puede regresar a ella.";
            PlayItem c = nowPlaying;
            if (c != null && (c.IsVideo || TfEsSpotify(c) || RocolaOsCasaReg.Es(c))) return "Lo que suena ahora no se puede devolver a la fila (un video, Spotify o lo que pone la app de Spotify).";
            if (ReferenceEquals(p, c)) return "Ya suena la anterior.";
            return null;
        }
        private string TfNoSalta()
        {
            if (nowPlaying == null && queue.Count == 0) return "No hay nada que saltar.";
            if (RocolaOsCasaReg.Es(nowPlaying)) return "Esa la pone la app de Spotify: se salta desde la app.";
            return null;
        }

        // ================================================================== buscar
        // (el mismo buscador de la rocola; en el hilo de la pantalla) devuelve «"busca":{...}»
        internal string RocolaOsTfBusca(string nombre, string texto, bool otra = false)
        {
            texto = (texto ?? "").Trim(); if (texto.Length > 80) texto = texto.Substring(0, 80);
            // (la 59) sin nada escrito: el telefono abrio «Poner una cancion»; se va abriendo la conexion con Spotify (no gasta cuota; una vez cada 20 s) y no se toca nada mas
            if (texto.Length == 0)
            {
                try { if (RocolaOs.Encendida("spotify") && RocolaOsSpotifyCatalogoVa && RocolaOsSpotifyCatalogoApi.HayLlave) RocolaOsSpotifyCatalogoApi.Calienta(); } catch { }
                return "\"busca\":{\"q\":\"\",\"local\":[],\"spotify\":{\"estado\":\"corta\",\"aviso\":\"\",\"lista\":[]}}";
            }
            long ahora = Environment.TickCount64;
            long vez = TfPodaRes(nombre, ahora);
            StringBuilder s = new StringBuilder(2200);
            s.Append("\"busca\":{\"q\":").Append(RocolaOsTelefonoServidor.Q(texto)).Append(",\"local\":[");
            string norm = MotorBusqueda.Normaliza(texto);
            int nLoc = 0;
            if (norm.Length >= 2 && !libBuilding)
            {
                List<SearchItem> aciertos = TfBuscaLocal(texto, norm);
                HashSet<string> vistas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (SearchItem si in aciertos)
                {
                    if (nLoc >= RocolaOsTelefonoPedir.ResultadosLocales) break;
                    if (si.Kind != 2 || si.TrackRef == null || string.IsNullOrEmpty(si.TrackRef.Path) || !vistas.Add(si.TrackRef.Path)) continue;
                    if (EstaDanada(si.TrackRef.Path) || RocolaOsAliasEsconder.Cancion(si.TrackRef.Path) || (si.AlbumRef != null && RocolaOsAliasEsconder.Disco(si.AlbumRef.Folder))) continue;   // (la 55, X10: ni lo escondido, aunque la biblioteca aun no se vuelva a leer)
                    string id = TfToken(); tfRes[id] = new TfResultado { Dato = si, Hasta = ahora + 600000, Tel = nombre ?? "", Vez = vez }; RocolaOsTelPreLee.Cancion(id, si.TrackRef.Path);
                    s.Append(nLoc > 0 ? "," : "").Append("{\"id\":").Append(RocolaOsTelefonoServidor.Q(id)).Append(",\"t\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsVida.Limpia(TelTitulo(si.TrackRef.Title ?? "", si.TrackRef.Path))))
                        .Append(",\"a\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsVida.Limpia(RocolaOsD59bQuien(si.AlbumRef, si.TrackRef, si.TrackRef.Artist ?? "")))).Append(",\"d\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsVida.Limpia(si.TrackRef.Album ?? "")))
                        .Append(",\"pv\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsTelefonoTapas.Apunta(si.AlbumRef != null ? si.AlbumRef.CoverPath : null, null))).Append('}');   // (la 57) su portada
                    nLoc++;
                }
            }
            s.Append("],\"spotify\":{");
            string estado, aviso;
            RocolaOsSpotifyCatalogoBusqueda enc = TfSpBusca(nombre, texto, norm, otra, out estado, out aviso);
            List<RocolaOsSpotifyCatalogoCancion> sp = enc != null ? enc.Canciones : null;
            s.Append("\"estado\":").Append(RocolaOsTelefonoServidor.Q(estado)).Append(",\"aviso\":").Append(RocolaOsTelefonoServidor.Q(aviso)).Append(",\"lista\":[");
            int nSp = 0;
            if (sp != null)
                foreach (RocolaOsSpotifyCatalogoCancion c in sp)
                {
                    if (nSp >= RocolaOsTelefonoPedir.ResultadosSpotify) break;
                    if (c == null || !RocolaOsSpotify.EsUriDeCancion(c.Uri)) continue;
                    if (RocolaOsSpotifyExplicitas.Oculta(c)) continue;   // (la misma regla del buscador de la rocola; la 55, X10: y lo escondido)
                    RocolaOsSpotifyPista p = new RocolaOsSpotifyPista { Uri = c.Uri, Titulo = c.Titulo, Artista = c.Artista, Disco = c.Disco, DuracionMs = c.DuracionMs, PortadaUrl = c.PortadaUrl, DiscoUri = c.DiscoUri, Explicita = c.Explicita };
                    string id = TfToken(); tfRes[id] = new TfResultado { Dato = p, Spotify = true, Hasta = ahora + 600000, Tel = nombre ?? "", Vez = vez };
                    s.Append(nSp > 0 ? "," : "").Append("{\"id\":").Append(RocolaOsTelefonoServidor.Q(id)).Append(",\"t\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsVida.Limpia(c.Titulo ?? "")))
                        .Append(",\"a\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsVida.Limpia(c.Artista ?? ""))).Append(",\"d\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsVida.Limpia(c.Disco ?? "")))
                        .Append(",\"pv\":").Append(RocolaOsTelefonoServidor.Q(string.IsNullOrEmpty(p.PortadaUrl) ? "" : RocolaOsTelefonoTapas.Apunta(RocolaOsSpotify.RutaPortada(p), p))).Append('}');   // (la 57) su portada (se baja de Spotify cuando el telefono la pide)
                    nSp++;
                }
            s.Append("]}}");
            return s.ToString();
        }
        // LA PREGUNTA A SPOTIFY DE UNA BUSQUEDA DE TELEFONO (lo ya contestado sale al momento; si no, se pide una vez con su turno y se dice «buscando»)
        private RocolaOsSpotifyCatalogoBusqueda TfSpBusca(string nombre, string texto, string norm, bool otra, out string estado, out string aviso)
        {
            estado = "no"; aviso = "";
            try
            {
                if (!RocolaOs.Encendida("spotify") || !RocolaOsSpotifyCatalogoVa || !RocolaOsSpotifyCatalogoApi.HayLlave) { estado = "no"; aviso = "Spotify no está activo en esta rocola."; }
                else if (!RocolaOsSpDisp.Disponible) { estado = "no"; aviso = RocolaOsSpDisp.Aviso ?? "Spotify no disponible"; }
                else if (norm.Length < 3) { estado = "corta"; }
                else
                {
                    RocolaOsSpotifyCatalogoBusqueda b = RocolaOsSpotifyCatalogoApi.BuscaYa(texto);
                    if (b != null) { estado = "ok"; return b; }
                    else
                    {
                        estado = "buscando";
                        string yo = nombre ?? "";
                        tfSpQuiere[yo] = norm;   // lo ultimo que quiere ESTE telefono: lo que aun no salio y ya no quiere nadie se deja sin preguntar
                        // (la 59) si fallo, se vuelve a pedir UNA vez a los 2 s; si falla otra vez, se dice (antes: «buscando» para siempre)
                        TfSpFallo fallo; if (tfSpFallos.TryGetValue(norm, out fallo) && (otra || t_() - fallo.Cuando >= 20000)) { tfSpFallos.TryRemove(norm, out _); fallo = null; }
                        if (fallo != null && fallo.Veces >= 2) { estado = "no"; aviso = "Spotify no contesta ahora."; }
                        else if (fallo == null || t_() - fallo.Cuando >= 2000)
                        {
                            long t = t_();
                            long antes; bool ya = tfSpPedidas.TryGetValue(norm, out antes) && t - antes < 20000;
                            long mia; if (!ya && (!tfSpUltima.TryGetValue(yo, out mia) || t - mia >= 1500))   // (la 59) cada telefono con su turno: ya no se estorban entre ellos
                            {
                                tfSpPedidas[norm] = t; tfSpUltima[yo] = t; if (tfSpPedidas.Count > 100) tfSpPedidas.Clear();
                                string clave = norm;
                                RocolaOsSpotifyCatalogoApi.BuscaAparte(texto, (r, e) => TfSpContestada(clave, r != null, e), RocolaOsSpotifyCatalogoApi.NivelAbre, () => TfSpAunSeQuiere(clave));
                                RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + nombre + "» busca «" + texto + "» (tambien en Spotify)");
                            }
                        }
                    }
                }
            }
            catch (Exception ex) { estado = "no"; aviso = "Spotify no contesta ahora."; RocolaOs.Falla(RocolaOsTelefono.Nombre, "buscar en Spotify desde el telefono", ex); }
            return null;
        }
        private sealed class TfSpFallo { internal int Veces; internal long Cuando; }
        private readonly ConcurrentDictionary<string, long> tfSpPedidas = new ConcurrentDictionary<string, long>(StringComparer.Ordinal);
        private readonly Dictionary<string, long> tfSpUltima = new Dictionary<string, long>(StringComparer.Ordinal);
        // (la 59) los escribe el hilo del catalogo al contestar (o el de la pantalla): por eso son concurrentes
        private readonly ConcurrentDictionary<string, TfSpFallo> tfSpFallos = new ConcurrentDictionary<string, TfSpFallo>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, string> tfSpQuiere = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);
        private static long t_() { return Environment.TickCount64; }
        private bool TfSpAunSeQuiere(string norm) { foreach (KeyValuePair<string, string> kv in tfSpQuiere) if (kv.Value == norm) return true; return false; }
        // la respuesta de Spotify a la pregunta del telefono: si no llego, se quita la marca de «ya se pidio» y se cuenta el fallo
        private void TfSpContestada(string norm, bool llego, string error)
        {
            if (llego) { tfSpFallos.TryRemove(norm, out _); return; }
            tfSpPedidas.TryRemove(norm, out _);
            if (error == RocolaOsSpotifyCatalogoApi.Dejada) return;   // (no se pregunto: ya nadie la queria)
            if (tfSpFallos.Count > 100) tfSpFallos.Clear();
            TfSpFallo f = tfSpFallos.GetOrAdd(norm, _ => new TfSpFallo());
            f.Veces++; f.Cuando = t_();
        }
        private static string TfToken() { byte[] b = System.Security.Cryptography.RandomNumberGenerator.GetBytes(6); return Convert.ToBase64String(b).Replace('+', 'x').Replace('/', 'y').TrimEnd('='); }

        // lo que casa con lo escrito, de mejor a peor: el motor nuevo si su indice esta listo; si no, todas las palabras dentro del nombre (sin tocar el estado del buscador de la pantalla)
        private sealed class TfYaBuscado { internal string Texto; internal bool Solo; internal B2Indice Ix; internal int Gen; internal long Fama, Ms; internal bool O65, Mejor; internal object PlanRocola; internal RocolaOsPlan65 Plan; internal SearchItem[] Lista; }
        private WeakReference<TfYaBuscado> tfYaBuscado;   // (solo en el hilo de la pantalla; debil: no deja viva la biblioteca de antes)
        private List<SearchItem> TfBuscaLocal(string texto, string norm, bool soloCanciones = false)
        {
            List<SearchItem> r = new List<SearchItem>();
            try
            {
                B2Indice ix = rocolaOsB2Ix; SearchItem[] items = rocolaOsB2Items;
                if (rocolaOsB2Listo && RocolaOsBuscador2.Activa && ix != null && items != null && items.Length == searchIndex.Count
                    && (items.Length == 0 || (ReferenceEquals(items[0], searchIndex[0]) && ReferenceEquals(items[items.Length - 1], searchIndex[items.Length - 1]))))
                {
                    B2Consulta c = RocolaOsBuscador2.Prepara(texto);
                    if (!c.Vacio)
                    {
                        RocolaOsB2Fama(ix, false);
                        // (la 67) LA MISMA PREGUNTA NO SE BUSCA OTRA VEZ: la pagina repite la suya hasta 8 veces mientras Spotify contesta. Vale con el mismo indice, la misma
                        // fama, los mismos ajustes, lo mismo escrito en la rocola y el mismo catalogo y lo aprendido de Spotify (Generacion), y como mucho 20 s
                        TfYaBuscado yb = null; if (tfYaBuscado != null) tfYaBuscado.TryGetTarget(out yb); int gen67 = RocolaOsBuscador2.Generacion; bool o65 = RocolaOsO65Va, mejor65 = RocolaOsBusca65.VaMejor; long ahora67 = Environment.TickCount64;
                        if (yb != null && yb.Texto == texto && yb.Solo == soloCanciones && yb.Gen == gen67 && ReferenceEquals(yb.Ix, ix) && yb.Fama == rocolaOsB2FamaHuella && yb.O65 == o65 && yb.Mejor == mejor65
                            && ReferenceEquals(yb.PlanRocola, rocolaOsO65Plan) && ahora67 - yb.Ms < 20000) { rocolaOsO65Tel = yb.Plan; return new List<SearchItem>(yb.Lista); }
                        B2Analisis an = ix.Busca(c, RocolaOsB2Pide, true, -1, soloCanciones ? 2 : -1, RocolaOsO65PorFiltro);   // (la 67) con «Canciones», tambien las 300 mejores canciones, de una vez
                        int artista; int[] orden = RocolaOsBuscador2.ListaFinal(ix, c, an, RocolaOsB2Mostrar, out artista);
                        for (int i = 0; i < orden.Length; i++) r.Add(items[orden[i]]);
                        if (RocolaOsO65Va) RocolaOsO65Telefono(texto, ix, items, ref c, ref an, r);   // (la 65) el mismo orden que en la rocola
                        if (soloCanciones) TfSoloCanciones(ix, items, c, an, r);
                        tfYaBuscado = new WeakReference<TfYaBuscado>(new TfYaBuscado { Texto = texto, Solo = soloCanciones, Ix = ix, Gen = gen67, Fama = rocolaOsB2FamaHuella, O65 = o65, Mejor = mejor65, PlanRocola = rocolaOsO65Plan, Plan = o65 ? rocolaOsO65Tel : null, Lista = r.ToArray(), Ms = ahora67 });
                        return r;
                    }
                }
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "buscar desde el telefono con el motor nuevo", ex); r.Clear(); }
            string[] toks = norm.Split(' ');
            int tope = Math.Min(searchIndex.Count, 400000);
            for (int i = 0; i < tope && r.Count < 60; i++)
            {
                SearchItem si = searchIndex[i];
                if (si.Kind != 2 || si.Key == null) continue;
                bool todas = true;
                foreach (string t in toks) if (t.Length > 0 && si.Key.IndexOf(t, StringComparison.Ordinal) < 0) { todas = false; break; }
                if (todas) r.Add(si);
            }
            return r;
        }
        // (la 67) LA PESTANA «CANCIONES» DEL CELULAR, LLENA CON CANCIONES: de las 40 mejores cosas de TODO (discos y artistas incluidos) solo quedaban las canciones que
        // hubiera entre ellas, a veces ninguna habiendo miles. Lo de antes se queda igual y en su orden; detras van las demas canciones, en el orden del mismo buscador
        // con su filtro «Canciones» (hasta 300, como en la rocola). «Todo» y las otras pestanas no cambian.
        private void TfSoloCanciones(B2Indice ix, SearchItem[] items, B2Consulta c, B2Analisis an, List<SearchItem> r)
        {
            HashSet<SearchItem> ya = new HashSet<SearchItem>(r);
            int n = 0; foreach (SearchItem si in r) if (si.Kind == 2) n++;
            if (RocolaOsO65Va && RocolaOsBusca65.VaMejor && rocolaOsO65Tel != null)
                foreach (C65 x in RocolaOsO65Locales(rocolaOsO65Tel, ix, items, c, an, 2, null)) { if (n >= RocolaOsO65PorFiltro) break; if (ya.Add(x.It)) { r.Add(x.It); n++; } }
            else
                foreach (B2Hit h in an.Aparte ?? ix.Busca(c, RocolaOsO65PorFiltro, false, 2).Top) { if (n >= RocolaOsO65PorFiltro) break; if (items[h.It].Kind == 2 && ya.Add(items[h.It])) { r.Add(items[h.It]); n++; } }
        }

        // ================================================================== las ordenes
        // (en el hilo de la pantalla) orden: api/pedir/<buscar|poner|mover|saltar|regresar|quitar|deshacer>
        internal string RocolaOsTfOrden(string nombre, string orden, Dictionary<string, string> q, out int codigo, out string mal)
        {
            codigo = 200; mal = null; string v;
            if (!RocolaOsTelefonoPedir.Activa) { codigo = 404; mal = "Pedir música desde el teléfono está apagado en esta rocola."; return null; }
            string que = orden.Substring("api/pedir/".Length);
            if (startupReadPending || libBuilding) { if (que != "buscar") { codigo = 409; mal = "La rocola todavía está preparando la música. Prueba en un momento."; return null; } }
            switch (que)
            {
                case "buscar":
                    q.TryGetValue("q", out v);
                    return RocolaOsTfBusca(nombre, v, q.ContainsKey("otra"));
                case "poner":
                {
                    if (!q.TryGetValue("id", out v) || v == null) { codigo = 400; mal = "Falta la canción."; return null; }
                    return RocolaOsTfPoner(nombre, v, out codigo, out mal);
                }
                case "saltar": q.TryGetValue("que", out v); return RocolaOsTfSalta(nombre, v, out codigo, out mal);
                case "regresar": return RocolaOsTfRegresa(nombre, out codigo, out mal);
                case "mover":
                {
                    long k; int a;
                    if (!q.TryGetValue("k", out v) || !long.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out k) || !q.TryGetValue("a", out v) || !int.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out a)) { codigo = 400; mal = "Falta qué mover."; return null; }
                    return RocolaOsTfMueve(nombre, k, a, out codigo, out mal);
                }
                case "quitar":
                {
                    long k;
                    if (!q.TryGetValue("k", out v) || !long.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out k)) { codigo = 400; mal = "Falta qué quitar."; return null; }
                    return RocolaOsTfQuita(nombre, k, out codigo, out mal);
                }
                case "deshacer": return RocolaOsTfDeshace(nombre, out codigo, out mal);
                case "infinito": return RocolaOsInfOrden(nombre, q, out codigo, out mal);   // (la 59: solo el telefono del dueno; RocolaOs.InfinitoFila.cs)
            }
            codigo = 404; mal = "No existe."; return null;
        }

        private string TfRespuesta(string extra) { return RocolaOsTelefonoCuerpo() + (extra != null ? "," + extra : ""); }

        // (la 59, ERRORES-59 punto 28) EL CREDITO DEL TELEFONO SE CREA Y SE GASTA, A PRUEBA DE UN FALLO A MEDIAS. «agrega» es AddItem (o RocolaOsSpotifyPide,
        // que lo llama) y dice si entro; «entro» mira si de todos modos quedo en la fila o ya suena (por si algo truena DESPUES de meterla). Pase lo que
        // pase, al acabar los creditos quedan COMO ESTABAN antes de crear el del telefono: si entro, el creado ya se gasto; si no, se quita. Antes, si
        // algo tronaba despues del «credits--» de AddItem, se quitaba otro (el de un cliente) y podian quedar en negativo. true si la cancion entro.
        private bool TfCreaYGasta(Func<bool> agrega, Func<bool> entro, string que)
        {
            int antes = credits;
            bool ok = false;
            credits++;   // EL CREDITO SE CREA...
            try { ok = RocolaOsDesdeTelefono(agrega); }   // ... Y SE GASTA AL INSTANTE
            catch (Exception ex)
            {
                RocolaOs.Falla(RocolaOsTelefono.Nombre, que, ex);
                try { ok = entro(); } catch { ok = false; }   // (si ya entro, suena: cuenta como puesta)
            }
            if (credits != antes) { credits = antes; UpdateCredits(); }   // (el creado no se gasto, o algo lo dejo a medias: lo de los clientes no se toca)
            return ok;
        }
        // la que acaba de entrar a la fila (la ultima, si cambio) o la que empezo a sonar con esa ruta; null si no entro
        private PlayItem TfLaNueva(PlayItem ultimaAntes, PlayItem sonabaAntes, string ruta)
        {
            if (queue.Count > 0) { PlayItem u = queue[queue.Count - 1]; if (u != null && !ReferenceEquals(u, ultimaAntes) && u.Song != null && u.Song.Path == ruta) return u; }
            PlayItem n = nowPlaying;
            if (n != null && !ReferenceEquals(n, sonabaAntes) && n.Song != null && n.Song.Path == ruta) return n;
            return null;
        }

        // PONER UNA: el credito se crea y se gasta en el mismo paso
        private string RocolaOsTfPoner(string nombre, string id, out int codigo, out string mal)
        {
            codigo = 200; mal = null;
            TfResultado res;
            if (!tfRes.TryGetValue(id, out res) || res.Hasta < Environment.TickCount64) { codigo = 404; mal = "Esa búsqueda ya caducó. Busca otra vez."; return null; }
            if (TfFilaVa >= TfFilaMax) { codigo = 409; mal = "La fila está llena (" + TfFilaMax + "). Espera a que suene alguna."; return null; }
            if (credits >= int.MaxValue - 4) { codigo = 409; mal = "Hay demasiados créditos en la rocola."; return null; }
            int quedan = 0;
            if (TfMinutoMax > 0 && !RocolaOsTelefonoPedir.PasaTope(nombre, out quedan, TfMinutoMax)) { codigo = 429; mal = "Ya pusiste " + TfMinutoMax + " canciones en este minuto. Espera un poco."; return null; }
            string titulo, artista; PlayItem puesta;
            if (res.Spotify)
            {
                RocolaOsSpotifyPista p = (RocolaOsSpotifyPista)res.Dato; titulo = p.Titulo ?? ""; artista = p.Artista ?? "";
                if (!TfPoneSpotify(nombre, p, out puesta, out mal)) { RocolaOsTelefonoPedir.DevuelveTope(nombre); codigo = 409; return null; }
            }
            else
            {
                SearchItem si = (SearchItem)res.Dato; Track t = si.TrackRef;
                titulo = t.Title ?? ""; artista = t.Artist ?? "";
                if (!TfPoneLocal(nombre, t, si.AlbumRef, out puesta, out mal)) { RocolaOsTelefonoPedir.DevuelveTope(nombre); codigo = 409; return null; }
                ShowSongAddedToast(false);
            }
            RocolaOsDiarioNoche.DesdeTelefono();
            int puesto = 0; for (int i = 0; i < queue.Count; i++) if (queue[i] != null && queue[i].Song != null && queue[i].Song.Title == titulo) puesto = i + 1;
            RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + nombre + "» puso «" + titulo + "» de «" + artista + "»" + (res.Spotify ? " (Spotify)" : "") + ": se creo 1 credito y se gasto al instante; "
                + (puesto > 0 ? "turno " + puesto : "suena ya") + "; creditos " + credits + (TfMinutoMax > 0 ? "; le quedan " + quedan + " este minuto" : ""));
            return TfRespuesta("\"resultado\":{\"ok\":true,\"t\":" + RocolaOsTelefonoServidor.Q(res.Spotify ? titulo : TituloSinPista(titulo)) + "}" + RocolaOsC59Puesta(puesta));
        }

        // METER UNA DESDE EL TELEFONO (una de Spotify o una de la rocola; la usan «poner» y, en la 59, «poner un disco»): el credito se crea y se gasta en el mismo paso.
        // false y el motivo si no entro (los creditos quedan como estaban). El tope por minuto, el aviso de la pantalla y el diario son de quien llama.
        private bool TfPoneSpotify(string nombre, RocolaOsSpotifyPista p, out PlayItem puesta, out string mal)
        {
            puesta = null; mal = null;
            string titulo = p.Titulo ?? "", no;
            if (!RocolaOsSpotify.PuedePedir(out no)) { mal = "Spotify no está disponible ahora. Prueba en un momento."; RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + nombre + "» no puede poner «" + titulo + "» de Spotify: " + no + " (no se creo ningun credito)"); return false; }
            TfDespierta();
            // la que entre es la ultima de la fila (o la que empieza a sonar): lo de antes se apunta para no marcar la de un cliente que pidio la misma (REV55)
            PlayItem ultimaAntes = queue.Count > 0 ? queue[queue.Count - 1] : null, sonabaAntes = nowPlaying;
            // EL CREDITO SE CREA Y SE GASTA AL INSTANTE (AddItem: cobra, turno en la fila, aviso y fugaz de siempre) · (la 55, F32: desde el telefono, sin el freno de «ya esta en la cola»)
            bool ok = TfCreaYGasta(() => RocolaOsSpotifyPide(p, false), () => TfLaNueva(ultimaAntes, sonabaAntes, p.Uri) != null, "poner una de Spotify desde el telefono");
            if (!ok) { mal = "No se pudo poner: ya va seguida, o Spotify no pudo."; RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + nombre + "» no pudo poner «" + titulo + "» de Spotify (el credito que se creo se quito; creditos " + credits + ")"); return false; }
            puesta = TfLaNueva(ultimaAntes, sonabaAntes, p.Uri);
            // (AddItem ya guardo el estado vivo ANTES de esta marca y la dejo como la de un cliente: tras un apagon volvia como un credito que nadie pago; se guarda otra vez)
            if (puesta != null) { TfMarca m = TfDe(puesta, true); m.Tel = true; m.Quien = nombre; SaveState(); }
            return true;
        }
        private bool TfPoneLocal(string nombre, Track t, Album disc, out PlayItem puesta, out string mal)
        {
            puesta = null; mal = null;
            if (EstaDanada(t.Path)) { mal = AvisoDanada; return false; }
            bool existe = false; try { existe = File.Exists(t.Path); } catch { }
            if (!existe) { mal = "Esa canción ya no está en el disco de la rocola."; return false; }
            PlayItem it = new PlayItem(); it.IsVideo = false; it.Song = t; it.Disc = RocolaOsDoradoDisco(t, disc);
            TfMarca m = TfDe(it, true); m.Tel = true; m.Quien = nombre;   // (marcada ANTES: si abrir el archivo falla, XP no devuelve ese credito)
            TfDespierta();
            AddResult r = AddResult.Repeat;
            // (la 55, F32: desde el telefono, sin el freno de «ya esta en la cola»)
            if (TfCreaYGasta(() => (r = AddItem(it)) == AddResult.Added, () => queue.Contains(it) || ReferenceEquals(nowPlaying, it), "poner una cancion desde el telefono")) r = AddResult.Added;
            if (r != AddResult.Added)
            {
                mal = r == AddResult.Danada ? AvisoDanada : r == AddResult.Repeat ? "Esa ya va seguida." : "No se pudo poner.";
                RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + nombre + "» no pudo poner «" + (t.Title ?? "") + "»: " + r + " (el credito que se creo se quito; creditos " + credits + ")");
                return false;
            }
            puesta = it;
            return true;
        }

        // QUITAR (deslizando o con el boton)
        private string RocolaOsTfQuita(string nombre, long k, out int codigo, out string mal)
        {
            codigo = 200; mal = null;
            int i = TfIndice(k);
            if (i < 0) { codigo = 404; mal = "Esa canción ya no está en la fila."; return null; }
            if (i == 0 && TfPorAcabar()) { codigo = 409; mal = "La que suena está por acabar: espera un momento."; return null; }
            if (i == 0 && !RocolaOsTfSueltaRelevo()) { codigo = 409; mal = "La que suena está por acabar: espera un momento."; return null; }
            PlayItem it = queue[i]; TfMarca m = TfDe(it, false);
            InfRechazo rechazo = RocolaOsInfEs(it) ? RocolaOsInfRechaza(it, "se quito de la fila") : null;   // (la 59: el infinito aprende de lo que el dueno quita)
            bool deTel = m != null && (m.Tel || m.NoDevuelve), casa = RocolaOsCasaReg.Es(it);
            string titulo = TfTitulo(it);
            queue.RemoveAt(i);
            RefrescaCola(); PrecalientaSiguiente(); RocolaOsSpotifyPublicaSiguiente();
            bool devuelve = !deTel && !casa;
            if (devuelve) RocolaOsDevuelvePagada(); else { UpdateCredits(); SaveState(); }
            tfDeshacer = new TfDeshacer { It = it, Indice = i, Devuelto = devuelve, Queda = credits - statsCreditsAdded, Hasta = Environment.TickCount64 + RocolaOsTelefonoPedir.DeshacerSeg * 1000L, Titulo = titulo, Rechazo = rechazo };
            ShowToast("Se quitó «" + titulo + "» de la fila" + (devuelve ? ": crédito devuelto" : ""), System.Drawing.Color.FromArgb(200, 130, 35));
            RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + nombre + "» quito de la fila «" + titulo + "» (lugar " + (i + 1) + ", " + TfDeQuien(it) + "): " + (devuelve ? "el credito volvio a la rocola" : "no se devuelve nada (la puso un telefono o la casa)") + "; creditos " + credits);
            return TfRespuesta("\"resultado\":{\"ok\":true}");
        }

        private string RocolaOsTfDeshace(string nombre, out int codigo, out string mal)
        {
            codigo = 200; mal = null;
            TfDeshacer d = tfDeshacer;
            if (d == null || Environment.TickCount64 > d.Hasta) { tfDeshacer = null; codigo = 409; mal = "Ya pasó el tiempo para deshacer."; return null; }
            if (queue.Count > RocolaOsFiestaFilaTotal) { codigo = 409; mal = "La fila está llena."; return null; }
            if (d.Indice <= 0 && !RocolaOsTfSueltaRelevo()) { codigo = 409; mal = "La que suena está por acabar: espera un momento."; return null; }
            if (d.Devuelto)
            {
                // (la 65) la misma cuenta que «Regresar»: con solo mirar si habia alguno, se le quitaba al que echo su moneda despues de que otro gasto el devuelto
                if (credits <= 0 || credits - statsCreditsAdded < d.Queda) { tfDeshacer = null; codigo = 409; mal = "El crédito que se devolvió ya se usó: no se puede deshacer."; return null; }
                credits--; if (tfSaltadaDevuelta != null) tfSaltadaQueda--;   // el credito que volvio a la rocola se toma otra vez: la cancion sigue pagada una sola vez (la 65, P-1: y no lo gasto nadie; «Regresar» a la saltada aun puede tomar el suyo)
                UpdateCredits();
                RocolaOsDiarioNoche.DevueltaDeshecha();   // (la 59, ERRORES-59 punto 27) y el diario de la noche ya no la cuenta como devuelta
            }
            int idx = Math.Max(0, Math.Min(queue.Count, d.Indice));
            queue.Insert(idx, d.It);
            RocolaOsInfPerdona(d.Rechazo);   // (infinito-b8: deshecho, su artista no queda castigado)
            tfDeshacer = null;
            RefrescaCola(); PrecalientaSiguiente(); RocolaOsSpotifyPublicaSiguiente();
            if (nowPlaying == null && queue.Count == 1) PlayNext(); else SaveState();
            RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + nombre + "» deshizo quitar «" + d.Titulo + "» (vuelve al lugar " + (idx + 1) + (d.Devuelto ? "; el credito devuelto se tomo otra vez" : "") + "); creditos " + credits);
            return TfRespuesta("\"resultado\":{\"ok\":true}");
        }

        // MOVER (reordenar): la cancion sigue pagada y suena; no se devuelve nada
        private string RocolaOsTfMueve(string nombre, long k, int a, out int codigo, out string mal)
        {
            codigo = 200; mal = null;
            int i = TfIndice(k);
            if (i < 0) { codigo = 404; mal = "Esa canción ya no está en la fila."; return null; }
            a = Math.Max(0, Math.Min(queue.Count - 1, a));
            if (a == i) return TfRespuesta("\"resultado\":{\"ok\":true}");
            if ((i == 0 || a == 0) && TfPorAcabar()) { codigo = 409; mal = "La que suena está por acabar: espera un momento."; return null; }
            if ((i == 0 || a == 0) && !RocolaOsTfSueltaRelevo()) { codigo = 409; mal = "La que suena está por acabar: espera un momento."; return null; }
            PlayItem it = queue[i];
            queue.RemoveAt(i); queue.Insert(a, it);
            RefrescaCola(); PrecalientaSiguiente(); RocolaOsSpotifyPublicaSiguiente(); SaveState();
            RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + nombre + "» movio «" + TfTitulo(it) + "» del lugar " + (i + 1) + " al " + (a + 1) + " (sigue pagada: no cambia ningun credito)");
            return TfRespuesta("\"resultado\":{\"ok\":true}");
        }

        // SALTAR: como el boton de la rocola; una de un cliente saltada antes de su mitad devuelve su credito. (la 59, ERRORES-59 punto 23) Las de Spotify
        // tambien: antes se saltaba su devolucion creyendo que la hacia su nucleo, y el nucleo nunca devuelve una que corta la rocola; ahora la regla
        // la dice su fuente (SaltoDevuelve: la misma de antes de la mitad, y tambien si aun no sonaba nada), y el credito vuelve aqui como el de una MP3
        // (la 65, D-2) «que»: la cancion que la pagina ensenaba al apretar. Si ya no es la que suena (otro telefono la salto antes, o acabo sola en ese momento) no se
        // salta la nueva, que nadie quiso quitar: se contesta con el estado de ahora y el telefono la ensena. Sin «que» (una pagina de antes), como siempre
        internal static bool TfEsOtra(string que, string suena)
        {
            return !string.IsNullOrEmpty(que) && !string.IsNullOrEmpty(suena) && que != System.Text.Encoding.UTF8.GetString(System.Text.Encoding.UTF8.GetBytes(suena));
        }
        private string RocolaOsTfSalta(string nombre, string que, out int codigo, out string mal)
        {
            codigo = 200; mal = null;
            if (nowPlaying != null && TfEsOtra(que, TfTitulo(nowPlaying)))
            {
                RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + nombre + "» quiso saltar «" + RocolaOsVida.Limpia(que.Length > 80 ? que.Substring(0, 80) : que) + "», que ya no suena: no se salta «" + TfTitulo(nowPlaying) + "»");
                return TfRespuesta("\"resultado\":{\"ok\":true}");
            }
            string no = TfNoSalta(); if (no != null) { codigo = 409; mal = no; return null; }
            PlayItem c = nowPlaying;
            string titulo = c != null ? TfTitulo(c) : "";
            bool devuelve = TfSaltaDevuelve(c, reader);
            RocolaOsPausaQuita("«" + nombre + "» salta"); RocolaOsPausaFiesta.EsperaDatos(false);
            PlayNext();   // lo mismo que el boton SALTAR (PlayNext guarda el estado)
            if (devuelve) RocolaOsDevuelvePagada();
            tfSaltadaDevuelta = devuelve ? c : null; tfSaltadaQueda = credits - statsCreditsAdded;
            RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + nombre + "» salto «" + titulo + "»" + (devuelve ? ": era de un cliente y no llevaba la mitad: el credito volvio a la rocola" : "") + "; creditos " + credits);
            return TfRespuesta("\"resultado\":{\"ok\":true}");
        }

        // si saltar desde el telefono devuelve el credito de lo que suena: solo el de un cliente (no lo que puso un telefono, lo que no devuelve -regresar, el
        // infinito- ni la de la casa: esa no se cobro y su fuente aun puede no saberlo si no empezo a leerse). Una que aun se esta abriendo, si; una MP3, antes de su mitad; una de Spotify, lo
        // que diga su fuente (SaltoDevuelve: antes de su mitad o sin haber sonado, y toma el final de una vez para no devolver dos veces)
        private bool TfSaltaDevuelve(PlayItem c, IAudioSource r)
        {
            TfMarca m = TfDe(c, false);
            if (c == null || c.IsVideo || c.Song == null || (m != null && (m.Tel || m.NoDevuelve)) || RocolaOsCasaReg.Es(c)) return false;
            try
            {
                if (r == null) return RocolaOsAbriendose(c);   // (aun se esta abriendo: nada sono; si ya fallo, su credito ya volvio. MP3 y Spotify)
                if (TfEsSpotify(c)) { RocolaOsFuenteSpotify f = r as RocolaOsFuenteSpotify; return f != null && f.SaltoDevuelve(); }
                double tot = r.TotalTime.TotalSeconds, pos = r.CurrentTime.TotalSeconds;
                return tot > 0 && pos >= 0 && pos < tot / 2;
            }
            catch { return false; }
        }

        // REGRESAR: la anterior vuelve a tocar desde el principio, sin cobrar; lo que sonaba vuelve al principio de la fila (ya estaba pagado)
        private string RocolaOsTfRegresa(string nombre, out int codigo, out string mal)
        {
            codigo = 200; mal = null;
            string no = TfNoRegresa(); if (no != null) { codigo = 409; mal = no; return null; }
            PlayItem p = tfAnterior, c = nowPlaying;
            bool existe = false; try { existe = File.Exists(p.Song.Path); } catch { }
            if (!existe || EstaDanada(p.Song.Path)) { codigo = 409; mal = "Esa canción ya no se puede tocar."; return null; }
            if (c != null) { if (!TfSaltaDevuelve(c, reader)) TfDe(c, true).NoDevuelve = true; queue.Insert(0, c); }   // (la 59) la de un cliente que no llevaba la mitad sigue siendo pagada (la misma regla de SALTAR)
            // (la 65) saltarla devolvio su credito: al regresarla se toma otra vez, como «Deshacer», y sigue pagada una sola vez (antes sonaba y ademas quedaba el credito). Si ya se uso, suena sin cobrar
            bool cobra = ReferenceEquals(p, tfSaltadaDevuelta) && credits > 0 && credits - statsCreditsAdded >= tfSaltadaQueda; tfSaltadaDevuelta = null;
            if (cobra) { credits--; if (tfDeshacer != null) tfDeshacer.Queda--; UpdateCredits(); RocolaOsDiarioNoche.DevueltaDeshecha(); }   // (P-1: y «Deshacer» el suyo)
            else TfDe(p, true).NoDevuelve = true;   // (si falla al abrirse no se devuelve nada: no se cobro)
            queue.Insert(0, p);
            RefrescaCola();
            RocolaOsPausaQuita("«" + nombre + "» regresa"); RocolaOsPausaFiesta.EsperaDatos(false);
            PlayNext();
            tfAnterior = null;
            RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + nombre + "» regreso a «" + TfTitulo(p) + "» (desde el principio, " + (cobra ? "el credito que devolvio al saltarla se tomo otra vez" : "sin cobrar") + (c != null ? "; «" + TfTitulo(c) + "» vuelve al principio de la fila" : "") + ")");
            return TfRespuesta("\"resultado\":{\"ok\":true}");
        }
    }
}
