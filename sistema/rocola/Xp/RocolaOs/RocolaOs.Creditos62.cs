// ROCOLA OS (la siguiente a la 61, PENDIENTE §9b): DOS CREDITOS QUE SE PERDIAN. Sin ganchos nuevos: se llama desde RocolaOsC59Acabo (g1950 y
// g1951: la que suena dejo de sonar porque acabo sola), RocolaOsCasaDevuelve (g832: todo RefundCredit) y TfSaltaDevuelve (el «Saltar» del telefono).
//   1  «Saltar» desde el telefono una pagada cuyo archivo aun se esta ABRIENDO (sin lector): no habia sonado nada y el credito se perdia. Solo si de
//      verdad se esta abriendo: si el archivo ya fallo, su credito ya volvio; y si se esta retomando (volvio la tarjeta), ya habia sonado.
//   2  Una pagada con moneda que acaba sola casi sin sonar (un MP3 cortado a 1 KB): abre, «suena» centesimas y se cobraba. Ahora, como la que no
//      se puede tocar: vuelve el credito y queda como danada. El umbral es lo que SONO (no lo que dice el archivo), bajo a proposito: una intro
//      de 3 s entera se cobra. Las de Spotify no (tienen su regla en su fuente), ni lo que no se cobro (telefono, fiesta, infinito, la casa).
using System;
using System.IO;

namespace Rocola
{
    public partial class Form1
    {
        internal const double RocolaOsCasiNadaSeg = 1.5;
        private PlayItem rocolaOsDevueltaDe;   // la que sonaba cuando XP devolvio su credito (fallo al abrir o al tocar)

        // ¿el archivo de ese lugar, que es el que «suena» y aun no tiene lector, se esta abriendo por primera vez?
        private bool RocolaOsAbriendose(PlayItem c)
        {
            return ReferenceEquals(c, nowPlaying) && !ReferenceEquals(c, rocolaOsDevueltaDe) && !videoOn && reintentoCancion == null && !(reanudarEn > 0);
        }

        private bool RocolaOsCasiSinSonar()
        {
            PlayItem n = nowPlaying;
            if (!RocolaOs.Activo || n == null || n.IsVideo || n.Song == null || videoOn || ReferenceEquals(n, rocolaOsDevueltaDe)) return false;
            if (RocolaOsTfNoDevuelve(n) || RocolaOsCasaReg.Es(n) || RocolaOsInfEs(n) || TfEsSpotify(n)) return false;
            IAudioSource r = reader;
            if (r == null || r is RocolaOsFuenteSpotify) return false;   // (la tuya que suena desde Spotify, por su fuente)
            try
            {
                double sono = r.CurrentTime.TotalSeconds;
                if (!(sono >= 0 && sono < RocolaOsCasiNadaSeg)) return false;
                Exception ex = new InvalidDataException("acabo sola tras " + sono.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " s: el archivo esta cortado o casi vacio");
                rocolaOsDevueltaDe = n;
                RocolaOsDevuelvePagada();   // primero el dinero; lo demas no puede impedirlo
                MarcaDanada(n.Song.Path, ex);
                LogError("Cancion casi sin sonar " + Path.GetFileName(n.Song.Path), ex);
                NoteIncompatible(n.Song.Path, ex);
                ShowToast("No se pudo reproducir: credito devuelto", System.Drawing.Color.FromArgb(200, 80, 70));
                return true;
            }
            catch (Exception ex) { RocolaOs.Falla("creditos", "casi sin sonar", ex); return false; }
        }
    }
}
