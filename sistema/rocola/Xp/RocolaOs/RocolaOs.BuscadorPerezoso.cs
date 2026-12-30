// (la 68) EL BUSCADOR DE XP, SIN ARMAR LO QUE NADIE PIDE. Con el buscador nuevo encendido, el indice de XP (un SearchItem por artista, disco y cancion) solo sirve para alimentarlo y
// para los primeros segundos, mientras el nuevo se arma. Sus textos y claves (258 000 textos, ~21 MB, y ~95 ms de arranque antes de la pared) se quedaban toda la noche sin leerse. Ahora
// cada cosa guarda las dos cadenas que YA tiene la cancion o el disco (dos referencias) y arma su texto y su clave la primera vez que se piden, con la misma cuenta. Se guardan las de
// cuando se armo el indice porque la cancion cambia de titulo al sonar (su etiqueta) y la cosa debe seguir diciendo lo que decia. Con el buscador nuevo apagado, sin Rocola OS o con
// ROCOLA_SIN_PEREZA=1, todo como antes.
using System;

namespace Rocola
{
    public partial class Form1
    {
        private static bool rocolaOsPerezoso;   // lo decide cada vez que XP rehace su indice (RocolaOsBuscadorPerezosoMira); lo lee el mismo hilo
        private static readonly bool rocolaOsPerezosoNo = Environment.GetEnvironmentVariable("ROCOLA_SIN_PEREZA") == "1";   // (medidas y pruebas) como antes
        private static void RocolaOsBuscadorPerezosoMira() { rocolaOsPerezoso = RocolaOs.Activo && RocolaOsBuscador2.Activa && !rocolaOsPerezosoNo; }

        private partial class SearchItem
        {
            private string dis, clave, quien, que; private int taAt, taLen, mk;
            internal bool RocolaOsPerezoso(string artista, string titulo) { if (!rocolaOsPerezoso) return false; quien = artista; que = titulo; return true; }
            public string Display { get { return dis ?? (quien == null && que == null ? null : (dis = quien + " - " + que)); } set { dis = value; } }
            public string Key { get { if (clave == null) ArmaClave(); return clave; } set { clave = value; } }
            public int TitleAt { get { if (clave == null) ArmaClave(); return taAt; } set { taAt = value; } }
            public int TitleLength { get { if (clave == null) ArmaClave(); return taLen; } set { taLen = value; } }
            public int Mask { get { if (clave == null) ArmaClave(); return mk; } set { mk = value; } }
            // la misma cuenta que TramoDeClaves. `clave` se pone AL FINAL: quien lo vea puesto ya ve lo demas
            private void ArmaClave()
            {
                string artist = Kind == 0 ? Display : quien != null || que != null ? quien : Kind == 2 && TrackRef != null ? TrackRef.Artist : AlbumRef == null ? "" : AlbumRef.Artist;
                string title = Kind == 0 ? "" : quien != null || que != null ? que : Kind == 2 && TrackRef != null ? TrackRef.Title : AlbumRef == null ? Display : AlbumRef.Name;
                string artistKey = MotorBusqueda.Normaliza(artist), titleKey = MotorBusqueda.Normaliza(title);
                string k = artistKey.Length == 0 ? titleKey : titleKey.Length == 0 ? artistKey : artistKey + " " + titleKey;
                int at = Kind == 0 || artistKey.Length == 0 || titleKey.Length == 0 ? 0 : artistKey.Length + 1, len = k.Length - at;
                if (Kind == 2 && MotorBusqueda.PrefijoPista(title))
                {
                    int firstSpace = titleKey.IndexOf(' ');
                    if (firstSpace >= 0 && firstSpace + 1 < titleKey.Length) { at += firstSpace + 1; len -= firstSpace + 1; }
                }
                taAt = at; taLen = len; mk = MarcaLetras(k); clave = k;
            }
        }
    }
}
