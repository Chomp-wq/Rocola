// LA PARED DE TU ARTISTA, SIEMPRE UNIDA CUANDO SPOTIFY LO CONOCE (la 55, encargo DORADO; el dueno, 15-12-2026, con una foto de la pared del buscador de «El
// Komander» -solo sus discos, sin el disco dorado, sin discos de Spotify y sin el icono-: «No siempre sale el disco con las mejores canciones del artista en una
// pared de discos virtual, arregla eso [...] y en esa foto tambien se veia que no aparecen discos de Spotify, busca la causa y arreglalo»).
//
// LA CAUSA: elegir en el buscador tu tarjeta de artista abria la pared UNIDA (disco dorado + tus discos + los de Spotify) SOLO si antes se habia apuntado la unida de
// ese artista (rocolaOsSpUnidas), y eso solo pasaba cuando YA habia llegado la respuesta de Spotify a lo escrito Y esa respuesta traia al artista entre sus 10 artistas
// (RocolaOs.BuscadorEspera.cs y RocolaOs.SpotifyCatalogoParedes.cs, RocolaOsSpotifyApuntaUnida). Si no (se eligio antes de que contestara Spotify, lo escrito era una
// cancion o un disco y el artista no entro en los 10, Spotify frenando o sin red), se abria una pared «tuyos»: solo tus discos, sin dorado, sin Spotify, sin el icono,
// sin pedir nada NUNCA, y no se «convertia» despues.
//
// LO QUE HACE ESTE ARCHIVO:
//   - EL ID DEL ARTISTA POR SU NOMBRE (1 peticion: search type=artist con el nombre; el primero cuya clave RocolaOsSpClaveArtista es la de tu artista), por la misma
//     cola del catalogo (su freno del 429, su espera de «sin red»); se recuerda 7 dias (1 dia si Spotify NO lo tiene) en la memoria de disco de Spotify
//     (RocolaOs.SpotifyCatalogoMemoria.cs: temporal, con fecha, solo el nombre normalizado y el id; vencido se sirve como mucho al doble si no se puede preguntar) y en
//     la memoria de la sesion.
//   - AL ELEGIR TU TARJETA SIN UNIDA APUNTADA: la pared se abre al momento con tus discos (como antes) y se pide el id; al llegar, si esa pared sigue abierta, se
//     CONVIERTE EN LA UNIDA en su sitio (el dorado primero y los discos de Spotify detras, con el icono), la eleccion se queda en el MISMO disco y, si se esta dentro
//     de un disco tuyo, al volver ya esta la unida. Si Spotify no lo conoce o no contesta, se queda con tus discos, sin aviso.
//   - EL ADELANTO: cuando el cursor se queda en tu tarjeta de artista (g52) se pide ya ese id, para que al elegirla casi siempre ya este la unida.
//   - LA CUOTA: como mucho 1 peticion de mas por artista cada 7 dias (1 por dia si no lo tiene); nada de recorrer la biblioteca de fondo.
// Sin ganchos nuevos: se cuelga de RocolaOsSpotifyArtistaTuyoElige y RocolaOsSpotifyCatalogoMiraTarjeta (g52).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Threading;

namespace Rocola
{
    // lo que contesta «el id de tu artista»: Artista null = Spotify no lo tiene; Origen: de donde salio (peticion, memoria del disco, memoria vencida, sesion)
    internal sealed class RocolaOsSpotifyArtistaIdRes
    {
        internal RocolaOsSpotifyCatalogoArtista Artista;
        internal string Origen;
    }

    internal static partial class RocolaOsSpotifyCatalogoApi
    {
        internal const string ArtistaIdQue = "artista_id";
        private sealed class ArtistaIdMem { internal RocolaOsSpotifyArtistaIdRes Res; internal long Muere; }
        private static readonly Dictionary<string, ArtistaIdMem> artistasIds = new Dictionary<string, ArtistaIdMem>(StringComparer.Ordinal);
        private static long artistaIdPeticiones;   // las que de verdad salieron a la red
        internal static long ArtistaIdPeticiones { get { return Interlocked.Read(ref artistaIdPeticiones); } }

        // lo que ya se sabe en memoria (la sesion), sin tocar el disco ni la red: null = no se sabe. Lo llama la pantalla: barato (un cerrojo y un diccionario)
        internal static RocolaOsSpotifyArtistaIdRes ArtistaIdYa(string nombre)
        {
            lock (artistasIds)
            {
                if (artistasIds.Count == 0) return null;
                string k = Form1.RocolaOsSpClaveArtista(nombre);
                ArtistaIdMem m;
                if (!artistasIds.TryGetValue(k, out m)) return null;
                if (Environment.TickCount64 >= m.Muere) { artistasIds.Remove(k); return null; }
                return m.Res;
            }
        }
        private static RocolaOsSpotifyArtistaIdRes PonArtistaId(string clave, RocolaOsSpotifyCatalogoArtista a, double horasDeVida, bool vencida, string origen)
        {
            RocolaOsSpotifyArtistaIdRes r = new RocolaOsSpotifyArtistaIdRes { Artista = a, Origen = origen };
            // lo leido del disco no estrena vida: dura lo que le quedaba (7 dias si lo tiene, 1 si no); lo vencido que se sirvio por no poder preguntar, 1 minuto
            double vale = RocolaOsSpotifyMemoria.CaducaHoras(a != null ? RocolaOsSpotifyMemoria.TArtistaId : RocolaOsSpotifyMemoria.TArtistaNo);
            long ms = vencida ? 60000L : (long)Math.Max(60000.0, (vale - horasDeVida) * 3600000.0);
            lock (artistasIds)
            {
                if (artistasIds.Count > 500) artistasIds.Clear();   // (sin crecer toda la sesion)
                artistasIds[clave] = new ArtistaIdMem { Res = r, Muere = Environment.TickCount64 + ms };
            }
            return r;
        }
        // (la prueba) olvidar lo de la sesion
        internal static void OlvidaArtistasIds() { lock (artistasIds) artistasIds.Clear(); }

        // EL PEDIDO: el id de Spotify de un artista por su nombre. Lo espera alguien (va antes que lo de la cuenta); si no hay respuesta, Listo(null, error)
        internal static void PideArtistaId(string nombre, Action<object, string> listo) { Encola(new Pedido { Que = ArtistaIdQue, Clave = nombre ?? "", Alguien = true, Listo = listo }); }

        // en el hilo del catalogo (desde Atiende): memoria de la sesion, memoria del disco y, si no, UNA peticion
        private static object AtiendeArtistaId(Config c, string m, Pedido p, out string error)
        {
            error = null;
            string clave = Form1.RocolaOsSpClaveArtista(p.Clave);
            if (clave.Length == 0) { error = "artista sin nombre"; return null; }
            RocolaOsSpotifyArtistaIdRes ya = ArtistaIdYa(p.Clave);
            if (ya != null) return ya;
            RocolaOsSpotifyCatalogoArtista a; double h;
            if (RocolaOsSpotifyMemoria.ArtistaId(clave, false, out a, out h) >= 0) return PonArtistaId(clave, a, h, false, "memoria");
            Interlocked.Increment(ref artistaIdPeticiones);
            JsonDocument d = Pide(c, false, "/search?q=" + Uri.EscapeDataString(p.Clave) + "&type=artist&limit=5&market=" + m, ref peticionesBusqueda, true, out error);
            if (d == null)
            {
                // Spotify frenando o sin red: lo vencido (hasta el doble de su vida) vale mas que nada
                if (Pasajero(error) && RocolaOsSpotifyMemoria.ArtistaId(clave, true, out a, out h) >= 0) { error = null; return PonArtistaId(clave, a, h, true, "memoria vencida"); }
                return null;
            }
            RocolaOsSpotifyCatalogoArtista hallado = null;
            using (d)
            {
                RocolaOsSpotifyCatalogoBusqueda b = LeeBusqueda(p.Clave, d.RootElement);
                foreach (RocolaOsSpotifyCatalogoArtista x in b.Artistas)
                    if (x != null && !string.IsNullOrEmpty(x.Id) && Form1.RocolaOsSpClaveArtista(x.Nombre) == clave) { hallado = x; break; }   // (el primero que es ESE artista: el mas conocido)
            }
            RocolaOsSpotifyMemoria.GuardaArtistaId(clave, hallado);
            return PonArtistaId(clave, hallado, 0, false, "peticion");
        }
    }

    public partial class Form1
    {
        private HashSet<string> rocolaOsSpIdNoDicho;
        private Dictionary<string, long> rocolaOsSpIdIntentos;   // (la clave del artista) cuando se pidio su id por ultima vez: no se vuelve a pedir antes de un minuto si no llego

        // tu artista que Spotify tiene, ya sabido en la sesion (RocolaOsSpotifyUnidaDe lo consulta): se apunta su unida y se da
        private RocolaOsSpotifyParedQue RocolaOsSpotifyUnidaDeSesion(SearchItem it)
        {
            RocolaOsSpotifyArtistaIdRes r = RocolaOsSpotifyCatalogoApi.ArtistaIdYa(it.Display ?? "");
            if (r == null || r.Artista == null) return null;
            string nn = MotorBusqueda.Normaliza(it.Display ?? "");
            if (!RocolaOsSpotifyTuyos().Contains(nn)) return null;
            RocolaOsSpotifyApuntaUnida(r.Artista, nn);
            RocolaOsSpotifyParedQue q;
            return rocolaOsSpUnidas != null && rocolaOsSpUnidas.TryGetValue(nn, out q) ? q : null;
        }

        // PIDE el id de Spotify de tu artista (al elegir su tarjeta o al quedarse el cursor en ella). false = no se pidio (sin modo, sin llave, ya se sabe o se pidio hace menos de un minuto)
        private bool RocolaOsSpotifyArtistaIdPide(SearchItem it, bool alElegir)
        {
            if (it == null || it.Kind != 0 || string.IsNullOrEmpty(it.Display) || !RocolaOsSpotifyCatalogoVa || !RocolaOsSpotifyCatalogoApi.HayLlave) return false;
            string nn = MotorBusqueda.Normaliza(it.Display);
            string clave = RocolaOsSpClaveArtista(it.Display);
            if (clave.Length == 0 || (rocolaOsSpUnidas != null && rocolaOsSpUnidas.ContainsKey(nn))) return false;
            RocolaOsSpotifyArtistaIdRes ya = RocolaOsSpotifyCatalogoApi.ArtistaIdYa(it.Display);
            if (ya != null && ya.Artista == null) return false;   // (Spotify no lo tiene: ya se sabe, 1 dia)
            long ahora = Environment.TickCount64;
            if (rocolaOsSpIdIntentos == null) rocolaOsSpIdIntentos = new Dictionary<string, long>(StringComparer.Ordinal);
            long antes;
            if (!alElegir && rocolaOsSpIdIntentos.TryGetValue(clave, out antes) && ahora - antes < 60000) return false;
            if (rocolaOsSpIdIntentos.Count > 200) rocolaOsSpIdIntentos.Clear();
            rocolaOsSpIdIntentos[clave] = ahora;
            string nombre = it.Display;
            RocolaOsSpotifyCatalogoApi.PideArtistaId(nombre, delegate (object r, string error)
            {
                RocolaOs.Encarga("spotify_catalogo:artista_id", delegate { RocolaOsSpotifyLlegoArtistaId(nombre, nn, clave, r as RocolaOsSpotifyArtistaIdRes, error); });
            });
            return true;
        }

        private void RocolaOsSpotifyLlegoArtistaId(string nombre, string nn, string clave, RocolaOsSpotifyArtistaIdRes r, string error)
        {
            if (r == null)
            {
                RocolaOsSpotifyCatalogoApi.ApuntaCallado("el id de Spotify de «" + nombre + "» no llego: " + (error ?? "sin respuesta") + " (se queda con lo que tienes)");
                return;   // (rocolaOsSpIdIntentos lo deja para dentro de un minuto)
            }
            if (rocolaOsSpIdIntentos != null) rocolaOsSpIdIntentos.Remove(clave);
            if (r.Artista == null)
            {
                if (rocolaOsSpIdNoDicho == null) rocolaOsSpIdNoDicho = new HashSet<string>(StringComparer.Ordinal);
                if (rocolaOsSpIdNoDicho.Count > 200) rocolaOsSpIdNoDicho.Clear();
                if (rocolaOsSpIdNoDicho.Add(clave + "|" + r.Origen)) RocolaOs.Apunta("spotify_catalogo", "pared de «" + nombre + "»: Spotify no lo tiene (" + r.Origen + "): se queda con tus discos");   // (una vez por artista y origen)
                return;
            }
            if (!RocolaOsSpotifyTuyos().Contains(nn)) return;   // (la biblioteca cambio mientras tanto)
            RocolaOsSpotifyApuntaUnida(r.Artista, nn);
            RocolaOsSpotifyPared p = rocolaOsSpPared;
            if (p != null && p.Tipo == RocolaOsSpotifyParedTuyos && p.Nn == nn && !searchOpen)
            {
                RocolaOsSpotifyConvierteEnUnida(p, nn, r);
                return;
            }
            RocolaOs.Apunta("spotify_catalogo", "«" + nombre + "»: Spotify lo tiene (id " + r.Artista.Id + ", de " + r.Origen + "): su pared sera la unida");
        }

        // LA PARED «TUYOS» ABIERTA SE CONVIERTE EN LA UNIDA, en su sitio: el disco dorado primero, tus discos y, al llegar, los de Spotify que no tienes. La eleccion no salta (se
        // queda en el mismo disco aunque entre el dorado delante o cambie de pagina) y, dentro de un disco tuyo, al volver con REGRESAR ya esta la unida
        private void RocolaOsSpotifyConvierteEnUnida(RocolaOsSpotifyPared p, string nn, RocolaOsSpotifyArtistaIdRes r)
        {
            RocolaOsSpotifyParedQue q;
            if (rocolaOsSpUnidas == null || !rocolaOsSpUnidas.TryGetValue(nn, out q)) return;
            bool mirando = currentLetter == RocolaOsSpotifyParedMarca;
            Album elegido = mirando && selAlbumIndex >= 0 && selAlbumIndex < p.Lista.Count ? p.Lista[selAlbumIndex] : null;
            p.Tipo = RocolaOsSpotifyCatalogoApi.ParedArtista; p.De = q.De; p.Excluir = q.Excluir; p.ExcluirClaves = null;
            p.Total = -1; p.Bloques.Clear(); p.Huecos.Clear(); p.HuecoDe.Clear(); p.Pedidos.Clear(); p.Fallados.Clear(); p.Inicio.Clear(); p.Fin.Clear(); p.FinCrudo.Clear(); p.EdicionesDichas.Clear();
            p.Canciones = RocolaOsSpotifyCancionesAlbum(q.De, q.Nombre, q.PortadaUrl);
            RocolaOsSpotifyRecompone(p);
            if (elegido != null)
            {
                int k = p.Lista.IndexOf(elegido);
                if (k >= 0) { selAlbumIndex = k; page = k / PageSize; }
            }
            p.PaginaMirada = -1;   // (ParedMira pide lo que falta de la pagina que se mira)
            RocolaOs.Apunta("spotify_catalogo", "pared de «" + (q.Nombre ?? "") + "»: Spotify si lo tiene (id " + q.De + ", de " + r.Origen + "), ahora unida (el disco dorado, tus discos y los de Spotify)");
            if (mirando && !libBuilding) RefreshAlbums();   // (tambien con un disco tuyo abierto: al volver, la pagina ya esta al dia, como cuando llega un bloque)
        }
    }
}
