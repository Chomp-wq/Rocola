// LA 55, B18 (14-12-2026): CON LA ROCOLA CALLADA, LA CANCION EN LA QUE SE QUEDA EL CURSOR SE LEE DE ANTEMANO.
//
// POR QUE: la siguiente de la cola ya se lee por adelantado desde XP (PrecalientaSiguiente, Codigo/Form1.Portadas.cs) y suena desde
// la memoria (Codigo/CancionEnMemoria.cs). Pero la primera despues del silencio no tiene «siguiente»: se pide con la rocola callada y
// en ese momento se lee entera del disco (LeeEnteraEnMemoria), su etiqueta se lee en el hilo de la pantalla (PlayNext: EnsureTags) y,
// si no esta medida, la medida la lee otra vez. Con un disco duro, y mas si se habia dormido, esa es la espera.
//
// QUE HACE: con la rocola callada (nada sonando ni en la cola), si el cursor se queda quieto 1,2 s en una cancion del disco abierto,
// esa cancion se lee de fondo, a la prioridad mas baja y cediendo el disco a las caratulas (como la lectura por adelantado de XP), y
// los bytes se tiran: se quedan en la memoria del sistema (Linux los guarda mientras tenga sitio). Si la piden, abrirla, leer su
// etiqueta y medirla ya no esperan al disco. Si el cursor se mueve o empieza a sonar algo, se deja a medias. Solo un MP3 que cabria en
// memoria (el mismo tope de CancionEnMemoria: 32 MB y un octavo de la memoria libre), y la misma no se vuelve a leer en 10 minutos.
// Nada cambia en lo que se ve ni en lo que se oye: los mismos bytes y el mismo lector.
//
// Y PARA COMPROBARLO EN EL A4 (lo que AGENTS pide de B18: ver que la lectura por adelantado de XP funciona en Linux): cada cancion
// que arranca despues del silencio o de un salto deja un renglon en rocola_os_bitacora.txt con lo que tardo en abrirse, si el cursor
// la habia leido de antemano, y cuantas se abrieron hasta ahora desde la lectura por adelantado y cuantas leyendolas al abrir (gancho
// g1208 en ApuntaCancion; antes eso solo salia con diagnostico=1). Las que siguen sin pausa no pasan por ahi: se abrieron antes.
// El cursor llega por el gancho g1207 en FillSongPage (Codigo/Form1.Biblioteca.cs). Solo con Rocola OS.
// La prueba: `rocola-xp --prueba-adelanta-cursor` (RocolaOs.AdelantaCursorPrueba.cs).
using System;
using System.Globalization;
using System.IO;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsAdelantaCursor
    {
        internal static int QuietoMs = 1200;                 // cuanto se queda el cursor en la misma cancion
        internal static int RepiteMs = 10 * 60 * 1000;      // la misma no se vuelve a leer antes
        internal const int Trozo = 64 * 1024;               // por debajo del monton de objetos grandes

        private static readonly object cerrojo = new object();
        private static int gen;                              // sube con cada cancion nueva bajo el cursor
        private static string pedida;                        // la que espera sus 1,2 s
        private static Action<string, int> alQuedarse;
        private static Timer reloj;
        private static string leidaRuta; private static int leidaTick;   // la ultima que se leyo entera
        internal static int Leidas, Dejadas;                 // pruebas y diagnostico

        // ¿Se lee? Con Rocola OS, callada, y un MP3.
        internal static bool Toca(bool activo, bool callada, string ruta)
        {
            return activo && callada && !string.IsNullOrEmpty(ruta) && ruta.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase);
        }
        // ¿Se leyo entera hace menos de 10 minutos?
        internal static bool LeidaHacePoco(string ruta)
        {
            if (string.IsNullOrEmpty(ruta)) return false;
            lock (cerrojo)
            {
                if (leidaRuta == null || !string.Equals(ruta, leidaRuta, StringComparison.OrdinalIgnoreCase)) return false;
                int ms = unchecked(Environment.TickCount - leidaTick);
                return ms >= 0 && ms < RepiteMs;
            }
        }
        internal static int Gen { get { return Volatile.Read(ref gen); } }
        internal static bool Sigue(int mio) { return Volatile.Read(ref gen) == mio; }

        // (hilo de la pantalla) la cancion bajo el cursor: la misma de antes sigue contando; otra empieza de cero; null lo deja.
        internal static void Cursor(string ruta, Action<string, int> accion)
        {
            lock (cerrojo)
            {
                if (ruta != null && string.Equals(ruta, pedida, StringComparison.OrdinalIgnoreCase)) return;
                unchecked { gen++; }
                pedida = ruta;
                alQuedarse = accion;
                if (ruta == null) { if (reloj != null) reloj.Change(Timeout.Infinite, Timeout.Infinite); return; }
                if (reloj == null) reloj = new Timer(Dispara, null, Timeout.Infinite, Timeout.Infinite);
                reloj.Change(QuietoMs, Timeout.Infinite);
            }
        }
        private static void Dispara(object o)
        {
            string r; int mio; Action<string, int> a;
            lock (cerrojo) { r = pedida; mio = gen; a = alQuedarse; }
            if (r == null || a == null) return;
            try { a(r, mio); } catch { }
        }

        // La lee entera y tira los bytes. Para en cuanto deja de ser la suya ('mio'), deja de estar callada o las caratulas no sueltan el
        // disco. Devuelve los bytes leidos, o -1 si no tocaba o se dejo a medias.
        internal static long Lee(string ruta, int mio, Func<string, long, bool> cabe, bool lento, Func<bool> callada, Func<Func<bool>, bool> cedeDisco)
        {
            Func<bool> fuera = delegate { return !Sigue(mio) || (callada != null && !callada()); };
            if (fuera()) return -1;
            using (FileStream fs = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 4096, FileOptions.SequentialScan))
            {
                if (cabe != null && !cabe(ruta, fs.Length)) return -1;
                byte[] buf = new byte[Trozo];
                long hecho = 0;
                while (true)
                {
                    if (fuera() || (cedeDisco != null && !cedeDisco(fuera))) { Interlocked.Increment(ref Dejadas); return -1; }
                    int n = fs.Read(buf, 0, buf.Length);
                    if (n <= 0) break;
                    hecho += n;
                    Thread.Sleep(lento ? 8 : 1);
                }
                lock (cerrojo) { leidaRuta = ruta; leidaTick = Environment.TickCount; }
                Interlocked.Increment(ref Leidas);
                return hecho;
            }
        }

        // El renglon de la bitacora de Rocola OS al arrancar una cancion (g1208).
        internal static string Renglon(int abiertaMs, string ruta, int delAdelanto, int leidasAlAbrir)
        {
            return "cancion: abierta en " + abiertaMs.ToString(CultureInfo.InvariantCulture) + " ms"
                 + (LeidaHacePoco(ruta) ? " (el cursor la habia leido de antemano)" : "")
                 + "; en memoria hasta ahora: " + delAdelanto.ToString(CultureInfo.InvariantCulture) + " de la lectura por adelantado y "
                 + leidasAlAbrir.ToString(CultureInfo.InvariantCulture) + " leidas al abrir";
        }

        // (pruebas) todo como al arrancar
        internal static void Reinicia()
        {
            lock (cerrojo)
            {
                unchecked { gen++; }
                pedida = null; alQuedarse = null; leidaRuta = null; leidaTick = 0;
                if (reloj != null) reloj.Change(Timeout.Infinite, Timeout.Infinite);
            }
            QuietoMs = 1200; RepiteMs = 10 * 60 * 1000;
        }
    }

    public partial class Form1
    {
        // (g1207, FillSongPage) la cancion bajo el cursor del disco abierto. Con algo sonando o en la cola no se lee nada: la siguiente ya
        // la lee PrecalientaSiguiente.
        private void RocolaOsCursorEnCancion()
        {
            if (!RocolaOs.Activo) return;
            string ruta = null;
            try
            {
                Track t = (songSel >= 0 && songSel < songItems.Count) ? songItems[songSel] as Track : null;
                if (t != null && RocolaOsAdelantaCursor.Toca(true, nowPlaying == null && queue.Count == 0, t.Path)) ruta = t.Path;
            }
            catch { }
            RocolaOsAdelantaCursor.Cursor(ruta, RocolaOsLeeBajoCursor);
        }
        // (del reloj, a los 1,2 s quieto) su propio hilo, a la prioridad mas baja, como el calentador de XP
        private void RocolaOsLeeBajoCursor(string ruta, int mio)
        {
            if (!RocolaOsAdelantaCursor.Sigue(mio) || Volatile.Read(ref nowPlaying) != null || RocolaOsAdelantaCursor.LeidaHacePoco(ruta)) return;
            Thread t = new Thread(delegate ()
            {
                PrioridadHilo.AlArrancar();
                HilosRocola.Nombra("lectura de la cancion bajo el cursor");
                try
                {
                    RocolaOsAdelantaCursor.Lee(ruta, mio, CabeEnMemoria, DiscoLento(ruta),
                        delegate { return Volatile.Read(ref nowPlaying) == null; },
                        delegate (Func<bool> fuera) { return EsperaPortadas(UnidadDe(ruta), CargaTrabajo.Procesadores <= 2, fuera); });
                }
                catch { }
            });
            t.IsBackground = true;
            PrioridadHilo.Pon(t, ThreadPriority.Lowest);
            t.Start();
        }
        // (g1208, ApuntaCancion) cada cancion que arranca despues del silencio o de un salto: un renglon en la bitacora de Rocola OS
        private void RocolaOsCancionAbierta(int abiertaMs)
        {
            if (!RocolaOs.Activo) return;
            try
            {
                string ruta = (nowPlaying != null && !nowPlaying.IsVideo && nowPlaying.Song != null) ? nowPlaying.Song.Path : null;
                RocolaOs.Apunta("sonido", RocolaOsAdelantaCursor.Renglon(abiertaMs, ruta, EnMemoriaDelAdelanto, EnMemoriaLeidas));
            }
            catch { }
        }
    }
}
