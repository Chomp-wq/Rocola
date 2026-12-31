// ROCOLA OS (la 59, el celular nuevo; contrato enc59/API.md, «## Estado» y «## d59-api»): LA FILA. Clave `celular_nuevo` (RocolaOs.Celular59.cs).
//   ESTADO «c59»   fila (cuanto dura cada una, en cuantos minutos empieza y quien la puso), lo que le resta a la que suena, aleatorio y repetir.
//   POST api/c59/siguiente?id=       (tambien el encargado) la pone la siguiente sin tocar su credito ni su marca.
//   POST api/c59/pon-disco, quita-varias   (solo el dueno): cada cancion crea y gasta su credito en el mismo paso, igual que «poner» una.
//   POST api/c59/aleatorio?on=        revuelve SOLO lo que puso un telefono; las pagadas no se mueven; apagarlo regresa el orden que quedaba.
//   POST api/c59/repetir?modo=0|1|2  1: al acabar ENTERA una de telefono vuelve al final de la fila; 2: repite la que suena (de telefono, del infinito o de la casa) hasta que alguien pague.
// Nada de aleatorio o repetir crea ni devuelve creditos ni cuenta en lo mas pedido (la copia entra derecho a la fila, sin AddItem). Con repetir
// encendido el infinito espera. Los dos se apagan al apagar la rocola; una reapertura que conserva el estado los deja (archivo en /run).
// Ganchos (Codigo/): g1950 (PlaybackStopped, al acabar bien una cancion), g1951 (PasaRelevo, igual en el relevo sin pausa) y g1952 (no armar el relevo si
// se va a repetir la que suena).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraC59Fila()
        {
            RocolaOsC59.Estados.Add((f, b, enc) => f.C59FilaEstado(b, enc));
            RocolaOsC59.Latidos.Add(f => f.C59ModosLate());
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = "celular_nuevo_modos",
                Que = "apaga aleatorio y repetir al cerrar la rocola (una reapertura que conserva el estado los deja)",
                DeFabrica = true,
                AlCerrar = (f, razon) => { if (razon != RazonCierre.TaskManagerClosing) { try { File.Delete(C59ModosArchivo); } catch { } } },
            });
            RocolaOsC59.Orden("siguiente", true, (f, p) => f.C59Siguiente(p));
            RocolaOsC59.Orden("pon-disco", false, (f, p) => f.C59PonDisco(p));
            RocolaOsC59.Orden("quita-varias", false, (f, p) => f.C59QuitaVarias(p));
            RocolaOsC59.Orden("aleatorio", false, (f, p) => f.C59Aleatorio(p));
            RocolaOsC59.Orden("repetir", false, (f, p) => f.C59Repetir(p));
        }

        // ================================================================== cuanto dura y quien la puso
        private const double C59SegSiNoSeSabe = 210;   // (una cancion de la que aun no se sabe la duracion, para los minutos)
        private double C59Seg(PlayItem it)
        {
            if (it == null || it.IsVideo || it.Song == null) return C59SegSiNoSeSabe;
            double d = 0; try { d = SegundosQueSuenan(it.PathKey()); } catch { }
            return d > 0 ? d : C59SegSiNoSeSabe;
        }
        private double C59Resta()
        {
            if (nowPlaying == null) return 0;
            double r = RestanDeLaQueSuena();
            if (r >= 0) return r;
            try { if (reader != null) return Math.Max(0, (reader.TotalTime - reader.CurrentTime).TotalSeconds); } catch { }
            return C59SegSiNoSeSabe;
        }
        private static int C59Min(double seg) { return (int)((seg + 30) / 60); }
        private string C59Por(PlayItem it)
        {
            TfMarca m = TfDe(it, false);
            if (m != null && m.Tel) return RocolaOsDueno.EsEncargado(m.Quien) ? "encargado" : "celular";
            if ((m != null && m.NoDevuelve) || RocolaOsCasaReg.Es(it) || RocolaOsInfEs(it)) return "nada";
            return "moneda";
        }
        // la de un cliente (manda sobre «repetir la que suena»): la pagada, la LIBRE de un invitado en la fiesta y la pagada que volvio con «regresar»
        private bool C59Pagada(PlayItem it) { return it != null && !C59DeTelefono(it) && !RocolaOsInfEs(it) && !RocolaOsCasaReg.Es(it); }
        private bool C59DeTelefono(PlayItem it) { TfMarca m = TfDe(it, false); return it != null && !it.IsVideo && it.Song != null && m != null && m.Tel; }
        private bool C59HayPagada() { foreach (PlayItem q in queue) if (C59Pagada(q)) return true; return false; }

        internal object RocolaOsSuenaYa { get { return System.Threading.Volatile.Read(ref nowPlaying); } }   // (el servidor del celular: ¿sigue sonando la de la foto?)
        private void C59FilaEstado(StringBuilder b, bool encargado)
        {
            C59ModosLee();   // (tras una reapertura la primera foto sale antes del primer latido)
            double resta = C59Resta(), seg = resta;
            b.Append("\"fila\":[");
            int mostrar = Math.Min(queue.Count, RocolaOsFiestaFilaTotal), n = 0;   // (110: lo que entra en la fiesta, con las de los invitados, se sigue viendo al acabar)
            for (int i = 0; i < mostrar; i++)
            {
                PlayItem q = queue[i]; if (q == null) continue;
                double d = C59Seg(q);
                b.Append(n++ > 0 ? "," : "").Append("{\"id\":").Append(TelN(TfId(q))).Append(",\"seg\":").Append(TelN((long)Math.Round(d)))
                    .Append(",\"min\":").Append(TelN(C59Min(seg))).Append(",\"por\":\"").Append(C59Por(q)).Append("\"}");
                seg += d;
            }
            b.Append("],\"resta\":").Append(TelN((long)Math.Round(resta))).Append(',');
            // donde va la que suena (la letra la sigue tambien el encargado, que no ve las ideas del dueno)
            double va = -1, todo = -1;
            try { if (nowPlaying != null && reader != null) { va = reader.CurrentTime.TotalSeconds; todo = reader.TotalTime.TotalSeconds; } } catch { }
            bool espera = RocolaOsPausaEspera();   // (al seguir, Spotify tarda unos segundos en volver a sonar)
            if ((RocolaOsPausaFiesta.Quiere || espera) && rocolaOsPausaPos >= 0 && va >= 0) va = rocolaOsPausaPos;   // (en pausa el numero no camina)
            if (todo > 0 && va >= 0) b.Append("\"pos\":").Append(va.ToString("0.0", CultureInfo.InvariantCulture)).Append(",\"dur\":").Append(TelN((long)Math.Round(todo))).Append(',');
            // lo que SE OYE (con esto va la letra, como la de la pantalla): «pos» es lo ya leido, mas de un segundo adelante
            double oye = -1; try { if (va >= 0 && todo > 0 && !videoOn && !nowPlaying.IsVideo) oye = RocolaOsLetraPos(); } catch { }
            if (oye >= 0) b.Append("\"oye\":").Append(oye.ToString("0.00", CultureInfo.InvariantCulture)).Append(',');
            b.Append("\"lv\":").Append(TelN(RocolaOsLetraSuena.Cambios)).Append(',');   // (la 64: la letra cambio: el telefono la vuelve a pedir)
            if (espera) b.Append("\"espera\":1,");
            if (RocolaOsPausaFiesta.Quiere) b.Append("\"quieta\":1,");   // (el encargado no ve la fiesta: sin esto no sabe que esta en pausa)
            if (encargado) return;
            b.Append("\"aleatorio\":").Append(c59Aleatorio).Append(",\"repetir\":").Append(c59Repetir).Append(",\"rep1\":").Append(C59HayPagada() ? 0 : 1).Append(',');   // (rep1: si se puede repetir solo la que suena)
        }

        // lo que la respuesta de «poner» agrega (nada con la clave apagada)
        private string RocolaOsC59Puesta(PlayItem it)
        {
            if (!RocolaOsC59.Activa || it == null) return "";
            int i = queue.IndexOf(it);
            double seg = i < 0 ? 0 : C59Resta();
            for (int k = 0; k < i; k++) seg += C59Seg(queue[k]);
            return ",\"id\":" + TelN(TfId(it)) + ",\"lugar\":" + TelN(i + 1) + ",\"min\":" + TelN(C59Min(seg));
        }

        // ================================================================== que sea la siguiente
        private static bool C59Num(RocolaOsC59Pide p, string k, out long v) { return long.TryParse(p.Dato(k), NumberStyles.None, CultureInfo.InvariantCulture, out v); }
        private string C59Siguiente(RocolaOsC59Pide p)
        {
            long k;
            if (!RocolaOsTelefonoPedir.Activa) return p.No(404, "Pedir música desde el teléfono está apagado en esta rocola.");
            if (!C59Num(p, "id", out k)) return p.No(400, "Falta qué canción.");
            int codigo; string mal;
            string r = RocolaOsTfMueve(p.Nombre, k, 0, out codigo, out mal);
            if (r == null) return p.No(codigo, mal);
            return "\"ok\":1," + r;
        }

        // ================================================================== un disco entero
        private readonly Dictionary<string, Queue<long>> c59Discos = new Dictionary<string, Queue<long>>(StringComparer.Ordinal);
        private const int C59DiscosPorMinuto = 2;
        private Queue<long> C59DiscosDe(string nombre)
        {
            Queue<long> q; if (!c59Discos.TryGetValue(nombre, out q)) { if (c59Discos.Count > 16) c59Discos.Clear(); c59Discos[nombre] = q = new Queue<long>(); }
            while (q.Count > 0 && Environment.TickCount64 - q.Peek() >= 60000) q.Dequeue();
            return q;
        }
        private static void C59Revuelve<T>(IList<T> l)
        {
            for (int i = l.Count - 1; i > 0; i--) { int j = Random.Shared.Next(i + 1); T t = l[i]; l[i] = l[j]; l[j] = t; }
        }
        private string C59PonDisco(RocolaOsC59Pide p)
        {
            if (!RocolaOsTelefonoPedir.Activa) return p.No(404, "Pedir música desde el teléfono está apagado en esta rocola.");
            if (startupReadPending || libBuilding) return p.No(409, "La rocola todavía está preparando la música. Prueba en un momento.");
            Queue<long> veces = TfMinutoMax > 0 ? C59DiscosDe(p.Nombre) : null;   // (la 65: el dueno, sin tope por minuto)
            if (veces != null && veces.Count >= C59DiscosPorMinuto) return p.No(429, "Ya pusiste " + C59DiscosPorMinuto + " discos en este minuto. Espera un poco.");
            C59Disco d; string no;
            if (!C59DiscoDe(p.Dato("clave"), out d, out no)) return p.No(404, no);
            if (d.Buscando) return p.No(409, "Ese disco todavía está llegando de Spotify. Prueba en un momento.");
            if (d.Canciones.Count == 0) return p.No(409, "Ese disco no tiene canciones que se puedan poner.");
            if (p.Dato("revuelto") == "1") { int sem; if (int.TryParse(p.Dato(RocolaOsTelPreLee.Semilla), NumberStyles.None, CultureInfo.InvariantCulture, out sem)) RocolaOsTelPreLee.Revuelve(d.Canciones, sem); else C59Revuelve(d.Canciones); }   // (la 68) el mismo orden que ya miro el hilo del servidor
            int entraron = 0; List<long> ids = new List<long>(); PlayItem primera = null; string porque = null;
            foreach (C59Cancion c in d.Canciones)
            {
                if (TfFilaVa >= TfFilaMax) { porque = "La fila está llena."; break; }
                if (credits >= int.MaxValue - 4) { porque = "Hay demasiados créditos en la rocola."; break; }
                PlayItem it; string m;
                bool ok = c.Spotify != null ? TfPoneSpotify(p.Nombre, c.Spotify, out it, out m) : TfPoneLocal(p.Nombre, c.Pista, d.Album, out it, out m);
                if (!ok) { porque = m; continue; }
                entraron++; RocolaOsDiarioNoche.DesdeTelefono();
                if (it != null) { ids.Add(TfId(it)); if (primera == null) primera = it; }
            }
            if (entraron == 0) return p.No(409, porque ?? "No se pudo poner.");
            if (veces != null) veces.Enqueue(Environment.TickCount64);
            ShowSongAddedToast(false);
            RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + p.Nombre + "» puso el disco «" + d.Nombre + "»: " + entraron + " de " + d.Canciones.Count + " (cada una con su credito creado y gastado); creditos " + credits);
            int i = primera != null ? queue.IndexOf(primera) : -1;
            double seg = i < 0 ? 0 : C59Resta();
            for (int k = 0; k < i; k++) seg += C59Seg(queue[k]);
            StringBuilder s = new StringBuilder("\"ok\":1,\"entraron\":").Append(entraron).Append(",\"fuera\":").Append(d.Canciones.Count - entraron)
                .Append(",\"min\":").Append(C59Min(seg)).Append(",\"ids\":[");
            for (int k = 0; k < ids.Count; k++) s.Append(k > 0 ? "," : "").Append(TelN(ids[k]));
            return s.Append("],").Append(RocolaOsTelefonoCuerpo()).ToString();
        }

        // «Deshacer» de lo anterior: quita solo las de un telefono (lo de un cliente no se toca por aqui); no cambia ningun credito
        private string C59QuitaVarias(RocolaOsC59Pide p)
        {
            string[] ids = p.Dato("ids").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (ids.Length == 0 || ids.Length > 100) return p.No(400, "Falta qué quitar.");
            int quitadas = 0;
            foreach (string s in ids)
            {
                long k; if (!long.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out k)) continue;
                int i = TfIndice(k);
                if (i < 0 || !C59DeTelefono(queue[i])) continue;
                if (i == 0 && (TfPorAcabar() || !RocolaOsTfSueltaRelevo())) continue;
                queue.RemoveAt(i); quitadas++;
            }
            if (quitadas > 0)
            {
                RefrescaCola(); PrecalientaSiguiente(); RocolaOsSpotifyPublicaSiguiente(); SaveState();
                RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + p.Nombre + "» quito " + quitadas + " de las que habia puesto un telefono (no cambia ningun credito)");
            }
            return "\"ok\":1,\"quitadas\":" + quitadas + "," + RocolaOsTelefonoCuerpo();
        }

        // ================================================================== aleatorio y repetir
        private int c59Aleatorio, c59Repetir;
        private bool c59ModosLeidos;
        private List<PlayItem> c59Orden;   // el orden de lo del telefono antes de revolver
        private static string C59ModosArchivo { get { return RocolaOs.Run("rocola-c59-modos"); } }
        private void C59ModosLee()
        {
            if (c59ModosLeidos) return;
            c59ModosLeidos = true;
            try
            {
                if (!File.Exists(C59ModosArchivo)) return;
                string[] m = File.ReadAllText(C59ModosArchivo).Trim().Split(' ');
                if (m.Length >= 2) { c59Aleatorio = m[0] == "1" ? 1 : 0; c59Repetir = m[1] == "1" ? 1 : m[1] == "2" ? 2 : 0; }
            }
            catch { }
        }
        private void C59ModosGuarda()
        {
            try { File.WriteAllText(C59ModosArchivo, c59Aleatorio + " " + c59Repetir + "\n"); }   // (/run es memoria: no toca el disco)
            catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "guardar aleatorio y repetir", ex); }
        }
        private void C59ModosLate()
        {
            C59ModosLee();
            if (c59Repetir == 2 && C59HayPagada()) { c59Repetir = 0; C59ModosGuarda(); RocolaOsSpotifyPublicaSiguiente(); RocolaOs.Apunta(RocolaOsTelefono.Nombre, "alguien pago: se deja de repetir la que suena"); }
        }

        private string C59Aleatorio(RocolaOsC59Pide p)
        {
            C59ModosLee();
            string on = p.Dato("on");
            if (on != "0" && on != "1") return p.No(400, "Falta encender o apagar.");
            int quiere = on == "1" ? 1 : 0;
            if (quiere != c59Aleatorio)
            {
                c59Aleatorio = quiere; C59ModosGuarda();
                // (la primera ya armada para entrar, o la que esta por entrar, no se mueve)
                bool fija = queue.Count > 0 && (TfPorAcabar() || !RocolaOsTfSueltaRelevo());
                List<int> lugares = new List<int>(); List<PlayItem> suyas = new List<PlayItem>();
                for (int i = fija ? 1 : 0; i < queue.Count; i++) if (C59DeTelefono(queue[i])) { lugares.Add(i); suyas.Add(queue[i]); }
                if (quiere == 1)
                {
                    c59Orden = new List<PlayItem>(suyas);
                    for (int k = 0; k < 4 && suyas.Count > 1; k++) { C59Revuelve(suyas); bool igual = true; for (int i = 0; i < suyas.Count; i++) igual &= ReferenceEquals(suyas[i], c59Orden[i]); if (!igual) break; }
                }
                else if (c59Orden != null)
                {
                    // las que quedan, en el orden de antes; las que entraron despues, al final como estaban
                    List<PlayItem> antes = new List<PlayItem>();
                    foreach (PlayItem it in c59Orden) if (suyas.Contains(it)) antes.Add(it);
                    foreach (PlayItem it in suyas) if (!antes.Contains(it)) antes.Add(it);
                    suyas = antes; c59Orden = null;
                }
                for (int i = 0; i < lugares.Count; i++) queue[lugares[i]] = suyas[i];
                RefrescaCola(); PrecalientaSiguiente(); RocolaOsSpotifyPublicaSiguiente(); SaveState();
                RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + p.Nombre + "»: aleatorio " + (quiere == 1 ? "encendido" : "apagado") + " (" + suyas.Count + " de un telefono; lo pagado no se mueve)");
            }
            return "\"ok\":1," + RocolaOsTelefonoCuerpo();
        }

        private string C59Repetir(RocolaOsC59Pide p)
        {
            C59ModosLee();
            string m = p.Dato("modo");
            if (m != "0" && m != "1" && m != "2") return p.No(400, "Falta qué repetir.");
            int quiere = m[0] - '0';
            // (24-12-2026, en la fiesta del dueno) con canciones de clientes o invitados esperando no hay «la que suena»: se APAGA. Antes contestaba que no y el
            // boton del celular (lista -> la que suena -> apagado) se quedaba atorado en «lista»
            if (quiere == 2 && C59HayPagada()) quiere = 0;
            c59Repetir = quiere; C59ModosGuarda(); SaveState();   // (va tambien con la fila: un corte de luz no apaga «Repetir la lista» ni la revive ya apagada)
            if (quiere == 2 && C59Repite()) RocolaOsTfSueltaRelevo();
            RocolaOsSpotifyPublicaSiguiente();   // (la 65) mientras se repite no hay siguiente que adelantar
            RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + p.Nombre + "»: repetir " + (quiere == 0 ? "apagado" : quiere == 1 ? "la lista" : "la que suena"));
            return "\"ok\":1," + RocolaOsTelefonoCuerpo();
        }

        // ¿al acabar la que suena va otra vez ella? (g1952: entonces no se arma el relevo sin pausa con la de atras)
        private bool C59Repite() { return RocolaOsC59.Activa && c59Repetir == 2 && C59Repetible(nowPlaying) && !C59HayPagada(); }
        // (la 65) «la que suena» es cualquiera que no sea de un cliente: de telefono, del infinito o de la casa («la lista», solo lo del telefono)
        // (la de la casa, solo mientras la musica desde la app de Spotify este encendida: apagada, seguia repitiendose sin fin)
        private bool C59Repetible(PlayItem it) { return it != null && !it.IsVideo && it.Song != null && !C59Pagada(it) && (!RocolaOsCasaReg.Es(it) || RocolaOsMusicaCasa.Encendida); }
        // se apago la musica desde la app: la repeticion se corta ahora, como la que toca la app (esa la corta su hilo: RocolaOsSpotify.CasaVuelta)
        private void RocolaOsC59CasaApagada()
        {
            if (RocolaOsMusicaCasa.Encendida || !RocolaOsCasaReg.Es(nowPlaying) || !RocolaOsTfNoDevuelve(nowPlaying)) return;
            RocolaOs.Apunta(RocolaOsTelefono.Nombre, "se apago la musica desde la app de Spotify: se corta la repeticion de «" + TfTitulo(nowPlaying) + "» (sin credito)");
            PlayNext();
        }
        private PlayItem c59CopiaInf;   // la ultima repeticion de una del infinito (no es otra eleccion suya: RocolaOsInfMiraLoQueSuena)
        private bool RocolaOsC59NoArma() { return C59Repite() || RocolaOsEsperaSuMedida(); }
        // (barrido 70) LA SIGUIENTE AUN SIN MEDIR NO SE ARMA TODAVIA. El relevo la arma cuando a la que suena le quedan 12 s; si su medida llegaba despues (se
        // pidio al final, o la rocola iba ocupada) sonaba con lo supuesto, de 4 a 9 dB mas baja. Se espera hasta que falten 4 s. Sin mirar el disco (es la pantalla)
        private bool RocolaOsEsperaSuMedida()
        {
            int q = quedanMs - 1;
            if (q <= RocolaOsEsperaMedidaMs || q > (int)(PreparaAntesSeg * 1000) + 1000 || queue.Count == 0 || !RocolaOs.Encendida("medida_nueva")) return false;
            string r = queue[0]?.Song?.Path;
            return r != null && !r.StartsWith("spotify:", StringComparison.Ordinal) && RocolaOsMedidaTabla.Busca(r, localAuto ? 'B' : 'A') == null;
        }
        internal const int RocolaOsEsperaMedidaMs = 4000;
        // con repetir encendido y algo que repetir, el infinito espera
        private bool RocolaOsC59Repitiendo()
        {
            if (!RocolaOsC59.Activa || c59Repetir == 0) return false;
            if (C59DeTelefono(nowPlaying) || C59Repite()) return true;
            foreach (PlayItem q in queue) if (C59DeTelefono(q) && !RocolaOsSpEsperaBloqueada(q)) return true;   // (D1: las de Spotify que esperan no detienen al infinito)
            return false;
        }

        // g1950 y g1951: la que suena esta por dejar de sonar porque acabo (no por saltarla ni por fallar)
        private void RocolaOsC59Acabo()
        {
            if (RocolaOsSpEsperaAcabo()) return;   // (D1: la de Spotify que no empezo vuelve a la fila; no se «repite»)
            if (RocolaOsCasiSinSonar()) return;   // (la pagada que casi no sono devuelve su credito: RocolaOs/RocolaOs.Creditos62.cs)
            if (!RocolaOsC59.Activa || c59Repetir == 0) return;
            try
            {
                PlayItem n = nowPlaying;
                bool deTel = C59DeTelefono(n);
                if (!deTel && (c59Repetir != 2 || !C59Repetible(n))) return;
                int delTelefono = 0; foreach (PlayItem q in queue) if (C59DeTelefono(q)) delTelefono++;   // (lo de los clientes y los invitados no cuenta: con la fila llena de ellos, la lista perdia una cancion cada vez)
                if (delTelefono > (RocolaOsFiestaVa ? RocolaOsFiestaFilaDueno : RocolaOsTelefonoPedir.FilaMaxima)) return;   // (la 59) el tope de la fila que el dueno pudo cargar (en la fiesta, 80); la primera sale enseguida a sonar
                IAudioSource r = reader; if (r == null) return;
                double tot = r.TotalTime.TotalSeconds, va = r.CurrentTime.TotalSeconds;
                if (!(tot > 0) || tot - va > Math.Max(10, tot * 0.1)) return;   // (cortada a medias: no se repite)
                if (va < RocolaOsCasiNadaSeg) return;   // (un archivo cortado que casi no sono: repetido sin fin dejaba la rocola callada, con el infinito esperando)
                if (c59Repetir == 2 && C59HayPagada()) return;
                PlayItem c = new PlayItem(); c.IsVideo = false; c.Song = n.Song; c.Disc = n.Disc;
                TfMarca m = TfDe(c, true);
                if (deTel) { m.Tel = true; m.Quien = TfDe(n, false).Quien; }   // (de telefono: nunca devuelve credito)
                else
                {   // (la 65) la copia sigue siendo de quien era: del infinito o de la casa; no devuelve ni crea credito
                    m.NoDevuelve = true;
                    if (RocolaOsSpEsperaBloqueada(c)) return;   // (sin Spotify no se queda esperando en la fila: callaba al infinito)
                    InfPieza x;
                    if (rocolaOsInfMarcas.TryGetValue(n, out x)) { rocolaOsInfMarcas.AddOrUpdate(c, x); c59CopiaInf = c; }
                    if (RocolaOsCasaReg.Es(n)) RocolaOsCasaReg.Item = c;   // (sin Prepara: ahora la pide la rocola, no la esta tocando la app)
                }
                if (c59Repetir == 2) queue.Insert(0, c); else queue.Add(c);
                RefrescaCola();
                RocolaOs.Apunta(RocolaOsTelefono.Nombre, "repetir: «" + TfTitulo(n) + "» vuelve " + (c59Repetir == 2 ? "a sonar" : "al final de la fila") + " (sin credito)");
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "repetir", ex); }
        }
    }
}
