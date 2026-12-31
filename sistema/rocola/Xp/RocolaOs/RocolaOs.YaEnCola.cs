// (la 55, F32, clave ya_en_cola, apagada de fabrica; opcion A del dueno, 15-12-2026) «ESA YA ESTA EN LA COLA». Al pedir una cancion que YA ESPERA en la
// cola (no la ultima: para esa sigue «Esa ya va seguida» de XP), NO se cobra y sale el aviso ambar
//   «Esa ya está en la cola» / «Lugar N · suena en unos M min · VERDE otra vez: pedirla de nuevo»   (maqueta f32-a.png)
// El lugar es el de la lista de la cola («EN COLA 4» = lugar 4); los minutos, lo que falta de la que suena mas lo que duran las de delante (como el
// aviso de FV1). Si en 3 s se aprieta VERDE otra vez sobre la MISMA cancion, se pide y se cobra como siempre (f32-a2.png: el aviso de siempre).
// Vale desde la lista del disco, la pared y el buscador (todo pasa por AddItem: g1631); una de Spotify y tu MP3 de la misma grabacion cuentan como la
// misma (las reglas de RocolaOs.SpotifyRepetida.cs, sin apuntar «ya va seguida»). Desde el telefono no cambia nada (RocolaOsDesdeTelefono). Los videos
// tampoco. El aviso se ensancha lo que pida su renglon (g1634, solo este aviso). Sin creditos sale «Inserta una moneda» como hoy (AddItem lo mira antes). Nunca se cobra sin el segundo VERDE ni dos veces: el freno vuelve
// antes de queue.Add y de credits--, y con el segundo VERDE la cancion entra una sola vez (despues ya es la ultima: «Esa ya va seguida»).
using System;
using System.Drawing;

namespace Rocola
{
    public partial class Form1
    {
        internal const int YaEnColaOtraVezMs = 3000;
        // (la 59) con avisos_arriba el aviso dura 5 s: «VERDE otra vez» vale lo mismo, para que no mienta
        private static int RocolaOsYaEnColaPlazoMs { get { return RocolaOsUso.Avisos ? RocolaOsAvisoLargoMs : YaEnColaOtraVezMs; } }
        private long yaEnColaTick; private PlayItem yaEnColaPend;   // el primer VERDE: que cancion y cuando
        private PlayItem yaEnColaFrenada; private int yaEnColaLugar; private double yaEnColaSeg;   // lo que dira el aviso (lo pinta el que llamo)
        private int yaEnColaTel;                                                                   // > 0: lo pide el telefono (no cambia nada)

        // (RocolaOs.TelefonoPedir.cs) lo que pide el telefono pasa sin el freno
        private T RocolaOsDesdeTelefono<T>(Func<T> pide)
        {
            yaEnColaTel++;
            try { return pide(); } finally { yaEnColaTel--; }
        }

        // la misma cancion: la misma ruta, otra copia tuya de la misma grabacion, o una de Spotify y tu MP3 (sin apuntar nada)
        private bool RocolaOsYaEnColaMisma(PlayItem a, PlayItem it)
        {
            if (a == null || it == null || a.IsVideo || it.IsVideo || a.Song == null || it.Song == null) return false;
            if (string.Equals(a.PathKey(), it.PathKey(), StringComparison.OrdinalIgnoreCase)) return true;
            string pa = a.Song.Path, pb = it.Song.Path;
            if (pa == null || pb == null) return false;
            if (RocolaOsCopias.MismaGrabacion(pa, pb)) return true;
            if (!RocolaOsSpotify.Encendido) return false;
            bool sa = RocolaOsSpotify.EsUriDeCancion(pa), sb = RocolaOsSpotify.EsUriDeCancion(pb);
            if (sa == sb) return false;
            string porQue;
            return RocolaOsMismaLocalSpotify(sa ? it.Song : a.Song, sa ? a.Song : it.Song, out porQue);
        }

        // g1631 (AddItem, justo antes de queue.Add): true = no entra y no se cobra (el aviso lo pone el que llamo con RocolaOsYaEnColaAvisa)
        private bool RocolaOsYaEnColaFrena(PlayItem it)
        {
            yaEnColaFrenada = null;
            try
            {
                if (!RocolaOsPantalla55.YaEnCola || yaEnColaTel > 0 || it == null || it.IsVideo || it.Song == null) return false;
                int lugar = -1;
                for (int i = 0; i < queue.Count - 1 && lugar < 0; i++) if (RocolaOsYaEnColaMisma(queue[i], it)) lugar = i;   // la ultima ya la vio XP
                long ahora = Environment.TickCount64;
                if (lugar < 0) { yaEnColaPend = null; return false; }
                if (yaEnColaPend != null && ahora - yaEnColaTick <= RocolaOsYaEnColaPlazoMs && RocolaOsYaEnColaMisma(yaEnColaPend, it))
                {   // el segundo VERDE: se pide y se cobra como siempre
                    yaEnColaPend = null;
                    RocolaOs.Apunta(RocolaOsPantalla55.F, "«" + (it.Song.Title ?? "") + "» ya estaba en la cola (lugar " + (lugar + 1) + ") y la pidieron otra vez: entra y se cobra");
                    return false;
                }
                double seg = -1;   // cuanto falta: como el aviso de FV1 (sin saberlo, el aviso no dice minutos; el freno no depende de esto)
                try
                {
                    double[] antes = new double[lugar];
                    for (int i = 0; i < lugar; i++) antes[i] = SegundosQueSuenan(queue[i].PathKey());
                    seg = EsperaSegundos(antes, RestanDeLaQueSuena());
                }
                catch { seg = -1; }
                yaEnColaPend = it; yaEnColaTick = ahora;
                yaEnColaFrenada = it; yaEnColaLugar = lugar + 1; yaEnColaSeg = seg;
                RocolaOs.Apunta(RocolaOsPantalla55.F, "«" + (it.Song.Title ?? "") + "» ya esta en la cola (lugar " + yaEnColaLugar + "): no se cobra; VERDE otra vez en 3 s la pide");
                return true;
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsPantalla55.F, "ver si ya esta en la cola", ex); yaEnColaFrenada = null; return false; }
        }

        internal static void YaEnColaTexto(int lugar, double seg, out string t, out string d)
        {
            t = "Esa ya está en la cola";
            string cuando = seg < 0 ? "" : (seg < 60 ? " · suena enseguida" : (" · suena en unos " + Math.Max(1, (int)((seg + 30) / 60)) + " min"));
            d = "Lugar " + lugar + cuando + " · VERDE otra vez: pedirla de nuevo";
        }

        // g1632 y g1633 (AddSong y ChooseSearchResult), y RocolaOs.SpotifyPide.cs: si el freno paro la cancion, su aviso en vez de «Esa ya va seguida»
        private bool RocolaOsYaEnColaAvisa(bool buscador)
        {
            if (RocolaOsFiestaAvisaLlena(buscador)) return true;
            if (yaEnColaFrenada == null) return RocolaOsYaSuenaAvisa(buscador);
            yaEnColaFrenada = null;
            string t, d; YaEnColaTexto(yaEnColaLugar, yaEnColaSeg, out t, out d);
            Color ambar = Color.FromArgb(200, 130, 35);
            PlayItem it = yaEnColaPend;
            if (AvisoClaro())   // (la 70) tambien en el buscador: en un solo renglon se partia por «otra vez: » y se perdia que boton apretar
            {   // el aviso de dos renglones con la portada del disco en el sitio del icono (f32-a.png; la portada, como el aviso de FV1)
                PreparaAvisoPropio(TipoAviso.Cuidado, t, d);
                try { rocolaOsFvPortada = (it != null && it.Disc != null) ? LoadCoverAsync(it.Disc) : null; rocolaOsFvPortadaTit = rocolaOsFvPortada != null ? t : null; } catch { rocolaOsFvPortada = null; rocolaOsFvPortadaTit = null; }
                avisoAnchoLibre = true;
                try { if (buscador) ShowSearchToast(t, false); else ShowToast(t, ambar); } finally { avisoAnchoLibre = false; }
            }
            else if (buscador) ShowSearchToast(t + " · " + d, false);   // el letrero del buscador, de un renglon
            else ShowToast(t + " · " + d, ambar);                       // sin avisos claros, el letrero de un renglon de XP
            return true;
        }

        // (la 59, cliente-diseno-bug-2) AddItem contesta «repetida» contra la ultima de la cola o, sin cola, contra la que suena: ahi «ya va seguida»
        // era falso. Con la cola vacia sale «Esa ya está sonando»; con cola, false (el aviso de siempre). No cobra ni cambia nada: solo el texto.
        internal const string YaSuena = "Esa ya está sonando";
        private bool RocolaOsYaSuenaAvisa(bool buscador)
        {
            if (!RocolaOs.Activo || queue.Count > 0 || nowPlaying == null) return false;
            if (buscador) ShowSearchToast(YaSuena, false);
            else ShowToast(YaSuena, Color.FromArgb(200, 130, 35));
            return true;
        }

        // g1634 (TamanoAviso de SuenaVivoGpu.cs, que se llama al hornear el aviso dentro de ShowToast): solo para este aviso, el ancho que pida su texto
        [ThreadStatic] private static bool avisoAnchoLibre;
        internal static int RocolaOsAvisoAnchoMax(int anchoPantalla, int max, int pide)
        {
            if (!avisoAnchoLibre) return max;
            return Math.Max(max, Math.Min(pide, anchoPantalla - 40));
        }
    }
}
