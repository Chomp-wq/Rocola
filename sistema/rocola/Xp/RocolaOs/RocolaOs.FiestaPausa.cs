// ROCOLA OS (la siguiente a la 62, pedido del dueno en su fiesta): PAUSAR Y SEGUIR EN EL MODO FIESTA. Solo desde su celular (POST api/c59/pausa?on=1|0).
//   - LA PAUSA ES EN LA SALIDA: la fuente de la cancion (SalidaNuevaCliente) baja en 250 ms y deja de darle al motor. Todo lo de atras (la bomba, el
//     lector, el relevo, la barra, la letra) se queda quieto solo, porque nadie lo lee: al seguir continua en el mismo cuadro. Lo nuevo que se pida
//     entra a la fila y no empieza.
//   - SPOTIFY: ademas, a Soloist se le manda «pause» y al seguir «play»; si no vuelve (sin sesion, inactivo, otra cosa), el camino de la cortada
//     (activate, play y seek a donde iba) sin gastar su unica oportunidad (abajo, en RocolaOsSpotify).
//   - SE QUITA SOLA: al acabar la fiesta, con la clave apagada o si ya no suena nada. Saltar y regresar del celular la quitan; el boton SALTAR de la
//     rocola SOLO la quita. No se guarda: tras un apagon o una reapertura la rocola suena.
//   - EN LA PANTALLA: «EN PAUSA» en lugar de «AHORA SUENA» (el texto, en RocolaOsPausaLetrero).
// Clave `fiesta_pausa` (encendida de fabrica); con 0 nada cambia.
// Ganchos (Codigo/): g2800 (el vigia de la salida muda no actua), g2801 (la aurora y la estrella sin nivel) y g2802 (SALTAR solo quita la pausa).
using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    // LO QUE MIRAN LOS OTROS HILOS (el de la tarjeta, el del sonido y el de Spotify): solo lee
    internal static class RocolaOsPausaFiesta
    {
        internal const int RampaMs = 250;
        internal static volatile bool Quiere;
        // AL SEGUIR UNA DE SPOTIFY la salida espera a que Soloist vuelva a dar sonido (como mucho EsperaDatosMs: nunca se queda muda): si no, lo primero
        // que pide la cadena sale vacio y ese hueco se oye un segundo despues
        internal const int EsperaDatosMs = RocolaOsSpotify.SigueEsperaMs;   // (lo mismo que se le da a Soloist antes de retomar: que no suelte lo guardado y vuelva a callar)
        private static long esperaDatosHasta;
        internal static void EsperaDatos(bool si) { Interlocked.Exchange(ref esperaDatosHasta, si ? Environment.TickCount64 + EsperaDatosMs : 0); }
        internal static bool Calla { get { if (Quiere) return true; long h = Interlocked.Read(ref esperaDatosHasta); return h != 0 && Environment.TickCount64 < h; } }
        private static int veces;
        private static long desdeMs;
        internal static int Veces { get { return Volatile.Read(ref veces); } }             // sube al pausar y al seguir
        internal static long DesdeMs { get { return Interlocked.Read(ref desdeMs); } }     // cuando cambio por ultima vez (TickCount64)
        internal static void Pon(bool si)
        {
            if (Quiere == si) return;
            EsperaDatos(!si && RocolaOsSpotify.PausaFiestaEnSoloist);
            Interlocked.Exchange(ref desdeMs, Environment.TickCount64);
            Quiere = si;
            Interlocked.Increment(ref veces);
        }
    }

    public partial class Form1
    {
        internal const string RocolaOsPausaClave = "fiesta_pausa";
        internal const string RocolaOsPausaLetrero = "EN PAUSA";   // (la maqueta la vera el dueno: el texto, solo aqui)
        internal const string RocolaOsPausaLetreroXp = "E N   P A U S A";   // (el mismo, para el reposo de antes: letra separada como «A H O R A   S U E N A»)
        private const int PausaBotonMs = 1500;
        private double rocolaOsPausaPos = -1;         // el segundo que ensena el celular: el de cuando se pauso
        private const bool RocolaOsPausaEncargado = false;         // (si el dueno la quiere para el encargado: true)

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsPausaRegistra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsPausaClave,
                Que = "pausar y seguir la cancion en el modo fiesta, desde el celular del dueno",
                DeFabrica = true,
                Latido = f => f.RocolaOsPausaRevisa(),
            });
            RocolaOsC59.Orden("pausa", RocolaOsPausaEncargado, (f, p) => f.RocolaOsPausaOrden(p));
        }

        internal bool RocolaOsPausaPuede
        {
            get { return RocolaOsFiestaVa && RocolaOs.Encendida(RocolaOsPausaClave) && nowPlaying != null && !videoOn && !nowPlaying.IsVideo; }
        }

        private string RocolaOsPausaOrden(RocolaOsC59Pide p)
        {
            if (!RocolaOs.Encendida(RocolaOsPausaClave)) return p.No(404, "La pausa está apagada en esta rocola.");
            string on = p.Dato("on");
            if (on != "0" && on != "1") return p.No(400, "Falta pausar o seguir.");
            if (on == "0") RocolaOsPausaQuita("«" + p.Nombre + "»");
            else if (!RocolaOsPausaFiesta.Quiere)
            {
                if (!RocolaOsFiestaVa) return p.No(409, "Solo se puede pausar en el modo fiesta.");
                if (videoOn || (nowPlaying != null && nowPlaying.IsVideo)) return p.No(409, "Los videos no se pueden pausar.");
                if (!RocolaOsPausaPuede) return p.No(409, "No hay nada sonando que pausar.");
                RocolaOsPausaPon(true, "«" + p.Nombre + "»");
            }
            return "\"ok\":1," + RocolaOsTelefonoCuerpo();
        }

        private void RocolaOsPausaPon(bool si, string quien)
        {
            RocolaOsPausaFiesta.Pon(si);
            double s = -1; try { if (reader != null) s = reader.CurrentTime.TotalSeconds; } catch { }
            RocolaOs.Apunta(RocolaOsFiestaFuncion, (si ? "en pausa" : "sigue") + " (" + quien + ", " + DateTime.Now.ToString("H:mm:ss", CultureInfo.InvariantCulture) + ")"
                + (nowPlaying != null ? ": «" + TfTitulo(nowPlaying) + "»" + (s >= 0 ? " en el s " + s.ToString("0", CultureInfo.InvariantCulture) : "") : "") + "; creditos " + credits);
            if (si) rocolaOsPausaPos = s;   // (al seguir se queda: es el que se ensena mientras Spotify vuelve a sonar)
            else { rocolaOsPausaSigueCual = nowPlaying; rocolaOsPausaSigueDe = RocolaOsPausaSegundo(); }
            vigiaQuietos = 0; vigiaLeido = -1;
            RocolaOsSpotify.PausaFiestaAvisa();
            CambioElPanelDeReposo();
        }
        internal void RocolaOsPausaQuita(string porque)
        {
            if (RocolaOsPausaFiesta.Quiere) RocolaOsPausaPon(false, porque);
        }
        // ¿hay pausa? Y la quita si ya no puede haberla (g2800, cada medio segundo con una cancion puesta; el latido; el de la fiesta)
        private bool RocolaOsPausaRevisa()
        {
            if (!RocolaOsPausaFiesta.Quiere) return false;
            string porque = !RocolaOsFiestaVa ? "se acabo la fiesta" : !RocolaOs.Encendida(RocolaOsPausaClave) ? "se apago fiesta_pausa" : nowPlaying == null || videoOn ? "ya no suena nada" : null;
            if (porque == null) return true;
            RocolaOsPausaQuita(porque);
            return false;
        }
        // g2801: sin sonido, la aurora y la estrella se calman (cuando ya se callo lo que iba en la tarjeta)
        private static bool RocolaOsPausaSinNivel { get { return RocolaOsPausaFiesta.Quiere && Environment.TickCount64 - RocolaOsPausaFiesta.DesdeMs > 600; } }
        // g2802: el boton SALTAR, en pausa, solo la quita (sigue la misma): asi nunca se queda muda si el celular del dueno se apaga
        private long rocolaOsPausaBotonHasta;   // (el segundo toque de quien no oyo nada todavia, o un rebote, no salta la pagada)
        private bool RocolaOsPausaBoton()
        {
            long ahora = Environment.TickCount64;
            if (!RocolaOsPausaRevisa()) return ahora < rocolaOsPausaBotonHasta || (ahora < rocolaOsPausaBotonHasta + PausaBotonMudaMs && RocolaOsPausaAunMuda());
            rocolaOsPausaBotonHasta = ahora + PausaBotonMs; rocolaOsPausaBotonDe = RocolaOsPausaSegundo(); rocolaOsPausaBotonCual = nowPlaying;
            RocolaOsPausaQuita("el boton SALTAR");
            return true;
        }
        // si Spotify tarda en volver (sin sesion, retomando), pasados los 1,5 s se sigue ignorando hasta 6 s MIENTRAS sea la misma y no haya avanzado 0,5 s:
        // quien aprieta otra vez porque no oye nada no pierde la pagada
        private const int PausaBotonMudaMs = 4500;
        private double rocolaOsPausaBotonDe; private PlayItem rocolaOsPausaBotonCual;
        private double RocolaOsPausaSegundo()
        {   // (en Spotify, lo que de verdad llego: CurrentTime tambien cuenta el silencio de cuando Soloist no vuelve)
            try { RocolaOsFuenteSpotify f = reader as RocolaOsFuenteSpotify; return f != null ? f.SonidoSeg : reader != null ? reader.CurrentTime.TotalSeconds : -1; } catch { return -1; }
        }
        // AL SEGUIR UNA DE SPOTIFY, ¿aun no vuelve a sonar? (el celular no hace caminar el segundo ni la letra: antes se adelantaban hasta 3 s y se regresaban)
        private const int PausaSigueTopeMs = 15000;
        private double rocolaOsPausaSigueDe; private PlayItem rocolaOsPausaSigueCual;
        private bool RocolaOsPausaEspera()
        {
            if (RocolaOsPausaFiesta.Quiere || nowPlaying == null || !ReferenceEquals(nowPlaying, rocolaOsPausaSigueCual)) return false;
            if (RocolaOsPausaFiesta.Calla) return true;
            if (Environment.TickCount64 - RocolaOsPausaFiesta.DesdeMs < PausaSigueTopeMs && reader is RocolaOsFuenteSpotify && RocolaOsPausaSegundo() < rocolaOsPausaSigueDe + 0.3) return true;
            rocolaOsPausaSigueCual = null;   // (ya volvio)
            return false;
        }
        private bool RocolaOsPausaAunMuda() { return rocolaOsPausaBotonCual != null && (nowPlaying == null || (ReferenceEquals(nowPlaying, rocolaOsPausaBotonCual) && RocolaOsPausaSegundo() < rocolaOsPausaBotonDe + 0.5)); }

        // lo que se agrega al estado de la fiesta (solo lo ve el dueno)
        private void RocolaOsPausaEstado(StringBuilder b)
        {
            if (!RocolaOs.Encendida(RocolaOsPausaClave)) return;
            bool on = RocolaOsPausaFiesta.Quiere;
            b.Append(",\"pausa\":{\"on\":").Append(on ? 1 : 0).Append(",\"desde_seg\":").Append(on ? (Environment.TickCount64 - RocolaOsPausaFiesta.DesdeMs) / 1000 : 0)
                .Append("},\"puede\":").Append(on || RocolaOsPausaPuede ? 1 : 0);
        }
    }

    // ---------------------------------------------------------------- Spotify (todo en su hilo)
    internal static partial class RocolaOsSpotify
    {
        internal const int PausaEsperaMs = RocolaOsPausaFiesta.RampaMs + 500;   // primero baja el sonido de la rocola; despues, Soloist
        private const int SigueCuadros = 4410;                                   // 0,1 s ya escrito (con la primera miga quedaba un hueco de 60 ms)
        internal const int SigueFirmeMs = 1500;                                  // y cuanto se esperan sus avisos atrasados (un «paused» de la pausa anterior no es un corte)
        internal const int SigueEsperaMs = 2500;                                 // cuanto tiene Soloist para volver a sonar con su «play»
        internal const int SigueCasaMs = 10000;                                  // y con la musica de la casa (la de la app de Spotify), que no se puede retomar: se le pide otra vez y se le espera mas
        private static volatile bool pausaFiestaPuesta; private static volatile bool pausaFiestaDatos;
        internal static bool PausaFiestaEnSoloist { get { return pausaFiestaDatos; } }   // (la que suena es de Spotify y Soloist esta en pausa)
        private static long pausaFiestaOtraMs;

        internal static void PausaFiestaAvisa() { despierta.Set(); }

        // en cada vuelta, antes de atender las pedidas
        private static void PausaFiestaVuelta(long ahora)
        {
            RocolaOsSpotifyEstado st = Estado;
            bool quiere = RocolaOsPausaFiesta.Quiere;
            if (quiere && !pausaFiestaPuesta && ahora - RocolaOsPausaFiesta.DesdeMs >= PausaEsperaMs)
            {
                pausaFiestaPuesta = true; pausaFiestaOtraMs = ahora;   // (Soloist tarda en decir «paused»: sin esto le llegaba el «pause» dos veces)
                for (int i = 0; i < vivas.Count; i++)
                {
                    RocolaOsSpotifyPeticion p = vivas[i];
                    int f = Volatile.Read(ref p.Fase);
                    p.PausaSono = false; p.SigueDesdeMs = 0;
                    if (f == RocolaOsSpotifyPeticion.Acabada || Volatile.Read(ref p.Motivo) != 0) continue;
                    if (p.Adelantada && !p.Adoptada)
                    {   // la siguiente pedida de antemano: se deja; al abrirla XP va con su play de siempre
                        if (Interlocked.CompareExchange(ref adelantada, null, p) == p) { PausaNuestra(); vivas.RemoveAt(i); i--; }
                    }
                    else if (f == RocolaOsSpotifyPeticion.Suena) { p.PausaSono = true; pausaFiestaDatos = true; PausaNuestra(); Apunta("pausa del modo fiesta: " + p.Uri + " a los " + Seg(Volatile.Read(ref p.PosicionMs)) + " s"); }
                    else if (f == RocolaOsSpotifyPeticion.Mandada && !p.DeLaCasa)
                    {   // aun no sonaba: al seguir se le pide otra vez
                        PausaNuestra();
                        if (p.Continuada) p.ContinuaMandada = false;
                        else if (Interlocked.CompareExchange(ref p.Fase, RocolaOsSpotifyPeticion.Nueva, f) == f) { p.Reintentada = false; p.UltimoIntento = false; }
                    }
                }
            }
            else if (quiere && pausaFiestaPuesta && st.Status == "playing" && ahora - pausaFiestaOtraMs > 2000)
            {   // (alguien le dio a seguir desde la app de Spotify)
                RocolaOsSpotifyPeticion a = Actual;
                if (a != null && a.PausaSono && EsLaSuya(a, st)) { pausaFiestaOtraMs = ahora; PausaNuestra(); }
            }
            else if (!quiere && pausaFiestaPuesta)
            {
                pausaFiestaPuesta = false; pausaFiestaDatos = false; fueraDesdeMs = 0;
                foreach (RocolaOsSpotifyPeticion p in vivas)
                {
                    int f = Volatile.Read(ref p.Fase);
                    if (f == RocolaOsSpotifyPeticion.Acabada || Volatile.Read(ref p.Motivo) != 0) continue;
                    p.MandadaMs = ahora; p.UltimoEscritoMs = ahora;
                    if (p.Continuada) p.ContinuaDesdeMs = ahora;
                    if (f != RocolaOsSpotifyPeticion.Suena || !p.PausaSono) continue;
                    p.PausaSono = false;
                    if (st.Ws && st.Sesion && st.Activa && EsLaSuya(p, st))
                    {   // desde donde se quedo la ROCOLA (la pausa de Soloist tira lo que ya habia escrito): seek ahi y play, y la fuente se re-ancla en lo que llegue
                        int pos = Volatile.Read(ref p.PosicionMs);
                        long e = Anillo.Escrito;
                        p.SigueDesdeMs = ahora; p.SigueOtraVez = false; p.SigueEscrito = e; p.SeekMandadoMs = 0;   // (si no deja este seek, sigue por donde iba: no desde cero)
                        Volatile.Write(ref p.AnclaPosMs, pos); Interlocked.Exchange(ref p.Ancla, e);
                        // (25-12-2026) lo que quedo escrito sin leer se suelta YA: mientras la salida espera nadie lee, y si «pause» no lo tiro Soloist no tiene donde
                        // escribir (los dos se esperaban 2,5 s, y la musica de la casa se acababa). El ancla de arriba lo iba a tirar de todos modos
                        if (RocolaOsPausaFiesta.Calla) Anillo.SaltaA(e);
                        Manda(OrdenSeek(pos)); Manda(Orden("play")); Apunta("sigue " + p.Uri + ": seek a " + Seg(pos) + " s y play");
                    }
                    else PausaFiestaRetoma(p, ahora, st.Ws && st.Sesion ? "Soloist inactivo o con otra cosa" : "Soloist sin sesion o caido");
                }
            }
        }
        // true: a esta pedida no se le hace nada en esta vuelta (en pausa, o esperando a que Soloist vuelva)
        private static bool PausaFiestaRetiene(RocolaOsSpotifyPeticion p, long ahora)
        {
            if (RocolaOsPausaFiesta.Quiere || pausaFiestaPuesta) return true;
            if (p.PorPausa && Volatile.Read(ref p.Fase) == RocolaOsSpotifyPeticion.Suena && ahora - p.ContinuaDesdeMs >= ContinuaGraciaMs) { p.PorPausa = false; p.Continuada = false; }   // (volvio de la pausa: aunque Soloist no avise nada mas)
            if (p.SigueDesdeMs == 0) return false;
            RocolaOsSpotifyEstado st = Estado;
            if (Volatile.Read(ref p.Motivo) != 0 || Volatile.Read(ref p.Fase) != RocolaOsSpotifyPeticion.Suena) { p.SigueDesdeMs = 0; RocolaOsPausaFiesta.EsperaDatos(false); return false; }
            // (que de verdad de sonido: el «playing» puede ser el de antes de la pausa)
            bool da = Anillo.Escrito - p.SigueEscrito >= SigueCuadros;
            if (da) RocolaOsPausaFiesta.EsperaDatos(false);
            if (st.Ws && st.Sesion && da && ahora - p.SigueDesdeMs >= SigueFirmeMs && (st.Status == "playing" || st.Status == "buffering") && EsLaSuya(p, st)) { p.SigueDesdeMs = 0; p.UltimoEscritoMs = ahora; return false; }
            if (ahora - p.SigueDesdeMs > SigueEsperaMs)
            {   // (25-12-2026) la de la casa se acababa aqui y el bar se quedaba callado
                if (p.DeLaCasa && !da && st.Ws && st.Sesion && EsLaSuya(p, st) && ahora - p.SigueDesdeMs < SigueCasaMs)
                {
                    if (!p.SigueOtraVez) { p.SigueOtraVez = true; Manda(Orden("play")); Apunta("la musica de la casa no volvio a sonar con su play: se le pide otra vez"); }
                    return true;
                }
                PausaFiestaRetoma(p, ahora, "no volvio a sonar con su play");
            }
            return true;
        }
        // EL CAMINO DE LA CORTADA (activate, play y seek a donde iba), prestado: al volver a sonar su oportunidad sigue siendo suya (PorPausa)
        private static void PausaFiestaRetoma(RocolaOsSpotifyPeticion p, long ahora, string porque)
        {
            p.SigueDesdeMs = 0;
            // lo de la casa no se sigue: si la app puso otra en la pausa, la rocola la toma sin mandar play
            if (p.DeLaCasa) { Termina(p, EsLaSuya(p, Estado) ? RocolaOsSpotifyPeticion.Parada : RocolaOsSpotifyPeticion.OtraCancion); return; }
            if (Interlocked.CompareExchange(ref p.Fase, RocolaOsSpotifyPeticion.Mandada, RocolaOsSpotifyPeticion.Suena) != RocolaOsSpotifyPeticion.Suena) return;
            if (!p.Continuada) p.PorPausa = true;
            p.Continuada = true; p.ContinuaMotivo = RocolaOsSpotifyPeticion.Parada; p.ContinuaDesdeMs = ahora; p.ContinuaMandada = false; p.ContinuaLarga = SoloistReiniciandose;
            Apunta("tras la pausa, " + p.Uri + " se retoma desde el s " + Seg(Volatile.Read(ref p.PosicionMs)) + " (" + porque + ")");
            MandaSeguir(p, ahora);
        }
        // al retomar tras la pausa va «play» (desde el s 0) y luego «seek»: lo primero que escribe Soloist puede ser el principio de la cancion. Se
        // tira lo que escriba en sus primeros PrincipioMs (o se espera, como mucho 2,5 s, a que empiece). false: ya puede sonar
        private const int PrincipioMs = 300;
        private static bool PausaFiestaPrincipio(RocolaOsSpotifyPeticion p, long ahora)
        {
            if (!p.PorPausa || p.SeekMandadoMs == 0 || p.SeekSonidoMs < 0) return false;   // (no viene de una pausa; Soloist no dejo el seek; ya esta)
            if (p.PrincipioDesdeMs == 0) p.PrincipioDesdeMs = ahora;   // (desde que Soloist dice que toca)
            long e = Anillo.Escrito;
            if (p.SeekSonidoMs == 0 && e > Interlocked.Read(ref p.EscritoAlPedir)) p.SeekSonidoMs = ahora;
            if (p.SeekSonidoMs == 0 ? ahora - p.PrincipioDesdeMs < SigueEsperaMs : ahora - p.SeekSonidoMs < PrincipioMs) return true;
            p.SeekSonidoMs = -1; Interlocked.Exchange(ref p.EscritoAlPedir, e);
            return false;
        }
    }
}
