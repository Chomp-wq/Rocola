// ROCOLA OS (la siguiente a la 61, PENDIENTE §9b): DOS CREDITOS QUE SE PERDIAN. Sin ganchos nuevos: se llama desde RocolaOsC59Acabo (g1950 y
// g1951: la que suena dejo de sonar porque acabo sola), RocolaOsCasaDevuelve (g832: todo RefundCredit) y TfSaltaDevuelve (el «Saltar» del telefono).
//   1  «Saltar» desde el telefono una pagada cuyo archivo aun se esta ABRIENDO (sin lector): no habia sonado nada y el credito se perdia. Solo si de
//      verdad se esta abriendo: si el archivo ya fallo, su credito ya volvio. Si espera a la tarjeta o se esta retomando, con la regla de
//      siempre: antes de su mitad (sin saber cuanto dura, solo si no habia sonado nada).
//   2  Una pagada con moneda que acaba sola casi sin sonar (un MP3 cortado a 1 KB): abre, «suena» centesimas y se cobraba. Ahora, como la que no
//      se puede tocar: vuelve el credito y queda como danada. El umbral es lo que SONO (no lo que dice el archivo), bajo a proposito: una intro
//      de 3 s entera se cobra. Si el lector es el que salta silencios (FuenteSinSilencios), vuelve el credito pero no queda como danada: puede
//      ser una cancion sana con un final mudo cortado. Las de Spotify no (tienen su regla en su fuente), ni lo que no se cobro (telefono, fiesta, infinito, la casa).
using System;
using System.IO;

namespace Rocola
{
    public partial class Form1
    {
        internal const double RocolaOsCasiNadaSeg = 1.5;
        private PlayItem rocolaOsDevueltaDe;   // la que sonaba cuando XP devolvio su credito (fallo al abrir o al tocar)

        // ¿lo de ese lugar, que es el que «suena» y aun no tiene lector (se abre, espera a la tarjeta o se retoma), devuelve su credito si se salta?
        private bool RocolaOsAbriendose(PlayItem c)
        {
            if (!ReferenceEquals(c, nowPlaying) || ReferenceEquals(c, rocolaOsDevueltaDe) || videoOn) return false;
            double desde = reintentoCancion != null ? reintentoDesde : reanudarEn;
            if (!(desde > 0)) return true;
            double dura = SegundosDe(c.Song.Path); RocolaOsSpotifyPista sp;   // (las de Spotify no estan en las tablas de duraciones de XP: la dice su ficha)
            if (!(dura > 0) && RocolaOsSpotify.Pistas.TryGetValue(c.Song.Path, out sp) && sp != null) dura = sp.DuracionMs / 1000.0;
            return desde < dura / 2;
        }

        // la fuente de Spotify ya devolvio el credito de esa cancion: si a la vez se cayo la tarjeta y la cancion se quedo esperandola (sin lector),
        // «Saltar» no lo devuelve otra vez
        internal void RocolaOsSpotifyYaDevuelta(string uri)
        {
            PlayItem n = nowPlaying;
            // (barrido 70) y ya no se guarda como «sonando»: por un segundo quedaba escrita con su credito devuelto, y un apagon ahi la tocaba otra vez, gratis
            if (n != null && n.Song != null && uri != null && string.Equals(n.Song.Path, uri, StringComparison.Ordinal)
                && !(reader is RocolaOsFuenteSpotify f && f.FinMotivo == 0 && !f.Terminada)) rocolaOsSpDevueltaYa = n;   // (la misma, pagada dos veces seguidas: si la segunda suena bien, la que volvio fue la primera)
            if (reader == null && n != null && n.Song != null && uri != null && string.Equals(n.Song.Path, uri, StringComparison.Ordinal)) rocolaOsDevueltaDe = n;
        }

        private PlayItem rocolaOsSpDevueltaYa;   // la de Spotify que suena y cuyo credito ya volvio (null en cuanto suena otra)
        private bool RocolaOsYaDevueltaNoSeGuarda(PlayItem it)
        {
            if (rocolaOsSpDevueltaYa == null) return false;
            if (!ReferenceEquals(rocolaOsSpDevueltaYa, nowPlaying)) { rocolaOsSpDevueltaYa = null; return false; }
            return ReferenceEquals(it, rocolaOsSpDevueltaYa);
        }

        private bool RocolaOsCasiSinSonar()
        {
            PlayItem n = nowPlaying;
            if (!RocolaOs.Activo || n == null || n.IsVideo || n.Song == null || videoOn || ReferenceEquals(n, rocolaOsDevueltaDe)) return false;
            if (RocolaOsTfNoDevuelve(n) || RocolaOsCasaReg.Es(n) || RocolaOsInfEs(n) || TfEsSpotify(n)) return false;
            IAudioSource r = reader;
            if (r == null || r is RocolaOsFuenteSpotify || r is RocolaOsFuenteCalidad) return false;   // (la tuya que suena desde Spotify, por su fuente)
            try
            {
                double sono = r.CurrentTime.TotalSeconds;
                if (!(sono >= 0 && sono < RocolaOsCasiNadaSeg)) return false;
                Exception ex = new InvalidDataException("acabo sola tras " + sono.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " s: el archivo esta cortado o casi vacio");
                rocolaOsDevueltaDe = n;
                RocolaOsDevuelvePagada();   // primero el dinero; lo demas no puede impedirlo
                LogError("Cancion casi sin sonar " + Path.GetFileName(n.Song.Path), ex);
                if (!(r is FuenteSinSilencios)) { MarcaDanada(n.Song.Path, ex); NoteIncompatible(n.Song.Path, ex); }
                ShowToast("No se pudo reproducir: credito devuelto", System.Drawing.Color.FromArgb(200, 80, 70));
                return true;
            }
            catch (Exception ex) { RocolaOs.Falla("creditos", "casi sin sonar", ex); return false; }
        }
    }
}
