// LA SEMANA DE SPOTIFY EN LA ROCOLA (encargo SV, 4-12-2026; la logica pura esta en RocolaOs.SpotifyVista.cs): leer y guardar rocola_semana_spotify.txt, apuntar lo
// que se pide a Spotify cuando ENTRA a la cola (RocolaOsSpotifyPide) y dar las candidatas de lo mas pedido de la semana (la lista mezclada del buscador,
// RocolaOs.BuscadorSugerencias.cs). Cero llamadas a la API: solo lo que ya se sabe al pedir (nombre, artista, duracion, uri y si es explicita). Sin portadas.
#if ROCOLA_GPU
using System;
using System.Collections.Generic;

namespace Rocola
{
    public partial class Form1
    {
        private readonly RocolaOsSpotifySemanaDatos spSemana = new RocolaOsSpotifySemanaDatos();
        private bool spSemanaLeida;
        private long spSemanaGuardaVer; private readonly object spSemanaLock = new object();
        private static string RocolaOsSpSemanaArchivo() { return RutaDatos("rocola_semana_spotify.txt"); }

        // leida una vez y sin los dias que ya salieron de la ventana (en el hilo de la pantalla)
        private void RocolaOsSpSemanaAsegura(DateTime ahora)
        {
            if (spSemanaLeida) return;
            spSemanaLeida = true;
            string hoy = ClaveNoche(ahora);
            try { spSemana.Carga(LeeLineasSeguro(RocolaOsSpSemanaArchivo()), hoy, RocolaOsRelojCreible(ahora)); }
            catch (Exception ex) { RocolaOs.Apunta("spotify_vista", "la memoria de la semana de Spotify no se pudo leer: " + ex.GetType().Name); }
            spSemana.Poda(hoy, RocolaOsRelojCreible(ahora));
        }
        internal int RocolaOsSpSemanaVersion() { try { RocolaOsSpSemanaAsegura(DateTime.Now); return spSemana.Version; } catch { return -1; } }

        // lo de Spotify entra a la lista de la semana solo si el modo esta encendido, Spotify puede tocar (lo que se ensena se puede pedir) y hay con que
        internal bool RocolaOsSpSemanaOfrece()
        {
            return RocolaOs.Activo && RocolaOsSpotify.Encendido && RocolaOsSpDisp.Disponible;
        }

        // las `max` mas pedidas de Spotify en la semana (sin las explicitas, ni las que no se sabe, con «Ocultar las canciones explicitas»), como filas ya armadas
        private void RocolaOsSpSemanaCandidatos(int max, List<RocolaOsSpDisp.Cand> cands, Dictionary<string, SugFila> porId)
        {
            DateTime ahora = DateTime.Now;
            RocolaOsSpSemanaAsegura(ahora);
            string hoy = spSemana.Cuentas.Efectivo(ClaveNoche(ahora), RocolaOsRelojCreible(ahora));
            Dictionary<string, int> suma = spSemana.Suma(hoy);
            bool sinExplicitas = RocolaOsSpotifyExplicitas.Encendida;
            List<RocolaOsSpDisp.Cand> propias = new List<RocolaOsSpDisp.Cand>();
            foreach (KeyValuePair<string, int> kv in suma)
            {
                RocolaOsSpotifySemanaDatos.Meta m = spSemana.DeUri(kv.Key);
                if (m == null || string.IsNullOrEmpty(m.Titulo)) continue;
                if (sinExplicitas && m.Explicita != 0) continue;   // (una explicita o una que no se sabe: no se ensena ni se pide)
                long o; spSemana.Cuentas.Orden.TryGetValue(kv.Key, out o);
                propias.Add(new RocolaOsSpDisp.Cand { Id = kv.Key, Veces = kv.Value, Orden = o, Spotify = true });
            }
            propias = RocolaOsSpDisp.Mezcla(propias, max);
            for (int i = 0; i < propias.Count; i++)
            {
                RocolaOsSpotifySemanaDatos.Meta m = spSemana.DeUri(propias[i].Id);
                RocolaOsSpotifyPista p = new RocolaOsSpotifyPista { Uri = m.Uri, Titulo = m.Titulo, Artista = m.Artista, Disco = "", DuracionMs = m.DuracionMs, Explicita = m.Explicita };
                porId[m.Uri] = new SugFila { Texto = m.Titulo, De = m.Artista ?? "", Tipo = 2, Pista = p };
                cands.Add(propias[i]);
            }
        }

        // UNA PEDIDA DE SPOTIFY ENTRO A LA COLA (RocolaOsSpotifyPide, en la pantalla): se apunta ya, no cuando suene; un credito devuelto despues no la quita (como la
        // semana de XP, que cuenta al entrar). Se guarda de fondo.
        private void RocolaOsSpSemanaApunta(RocolaOsSpotifyPista p)
        {
            if (!RocolaOs.Activo || p == null) return;
            try
            {
                DateTime ahora = DateTime.Now;
                RocolaOsSpSemanaAsegura(ahora);
                string hoy = ClaveNoche(ahora); bool creible = RocolaOsRelojCreible(ahora);
                if (!spSemana.Cuenta(p.Uri, p.Titulo, p.Artista, p.DuracionMs, p.Explicita, spSemana.Cuentas.Efectivo(hoy, creible))) return;
                if (spSemana.Cuentas.Protege(hoy, creible)) return;   // (el reloj esta atrasado: se guarda cuando la hora sea creible)
                string texto = spSemana.Texto(hoy), ruta = RocolaOsSpSemanaArchivo();
                long ver = System.Threading.Interlocked.Increment(ref spSemanaGuardaVer);
                GuardaDetras(delegate
                {
                    try
                    {
                        lock (spSemanaLock)
                        {
                            if (ver != System.Threading.Interlocked.Read(ref spSemanaGuardaVer)) return;   // ya hay una mas nueva
                            EscribeSeguro(ruta, texto);
                        }
                    }
                    catch { }
                });
            }
            catch (Exception ex) { RocolaOs.Apunta("spotify_vista", "no se pudo apuntar la pedida en la semana: " + ex.GetType().Name); }
        }
    }
}
#endif
