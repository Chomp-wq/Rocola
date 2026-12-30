// ROCOLA OS (la 68, arranque) LA PARED SIN ESPERAR A MIRAR TODO EL DISCO. Con la biblioteca del bar, comprobar que la guardada sigue valiendo (un lstat por cada
// uno de los 126 000 archivos) era casi todo el tiempo hasta poder pedir. Tres cosas, las tres en el hilo que lee la biblioteca:
//   1. Antes de comprobar, la tabla de archivos del disco se lee de corrido (RocolaOs.Mft68.cs).
//   2. LA PRIMERA LECTURA DE LA SESION: si las carpetas estan como la ultima vez que se comprobo todo (rocola_carpetas68.txt: ruta y fecha de cada una) y el disco
//      es de un tipo que cambia la fecha de la carpeta al entrar o salir un archivo, se publica ya la biblioteca guardada y la comprobacion de cada archivo se hace
//      despues, de fondo. Si alguna carpeta no cuadra, se comprueba antes, como siempre: la pared de ayer no se ensena. Si lo de fondo ve que solo cambio algun archivo
//      por dentro, se guarda la firma nueva sin releer; si cambiaron los nombres o el numero, se lee otra vez cuando la rocola este libre.
//   3. El dia que la musica cambio, la vuelta final del recorrido mira solo las fechas de las carpetas (la memoria del recorrido alcanza para todas, EscaneoMemo.cs).
// La pared, los creditos y poder pedir no esperan a Spotify. Solo tras prender el equipo, si lo que se reanuda es de Spotify y aun no hay sesion, ESA cancion
// conserva su turno hasta los 18 s de abrir (lo que tardaba antes en salir todo): tu musica de la fila no se le adelanta. «Sin internet» no lo suelta: recien
// prendido la red todavia no sube y el vigia lo dice antes de tiempo.
// ROCOLA_ARR68=0 quita lo de publicar antes (pruebas).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        private static readonly long rocolaOsArr68Desde = Environment.TickCount64;
        private const int RocolaOsArr68TurnoSpotifyMs = 18000, RocolaOsArr68RecienPrendidoS = 150;
        private static int rocolaOsArr68Lecturas;          // cuantas lecturas de la biblioteca se han empezado en la sesion
        private bool rocolaOsArr68Primera;                 // (hilo de la biblioteca) esta es la primera
        private string rocolaOsArr68PorVer;                // con que firma se publico, aun sin comprobar
        private List<KeyValuePair<string, long>> rocolaOsArr68Vistas;    // las fechas con que se publico
        private List<KeyValuePair<string, long>> rocolaOsCarpetasDeAntes;   // (hilo de la biblioteca) las de la firma de antes de recorrer
        private bool rocolaOsArr68Prestada;                // (hilo de la biblioteca) la firma que se compara es la guardada, no la del disco
        private volatile bool rocolaOsArr68Pronto;         // la biblioteca se publico antes de comprobarla (la primera letra; la apaga la pantalla)
        private ulong rocolaOsNombresDeAntes, rocolaOsArr68Nombres;   // el resumen de los nombres de esas dos listas
        private bool rocolaOsArr68Turno;                   // (hilo de la pantalla) la de Spotify que se reanuda conserva su turno

        private static string RocolaOsCarpetasArchivo() { return RocolaOs.Datos("rocola_carpetas68.txt"); }

        // g (ScanLibraryCore, lo primero)
        private void RocolaOsArr68Empieza(List<string> roots)
        {
            rocolaOsArr68Primera = Interlocked.Increment(ref rocolaOsArr68Lecturas) == 1;
            rocolaOsArr68PorVer = null; rocolaOsArr68Vistas = null; rocolaOsCarpetasDeAntes = null; rocolaOsArr68Prestada = false; rocolaOsArr68Pronto = false;
            if (!RocolaOs.Activo || !rocolaOsArr68Primera) return;
            RocolaOsMft.Adelanta(roots);
        }

        // g (RootsSigForScan) las carpetas que la firma va viendo (solo las de este hilo)
        private void RocolaOsCarpetasEmpieza() { if (RocolaOs.Activo) RocolaOsFirmaColecta(); }
        private void RocolaOsCarpetasAcaba()
        {
            if (!RocolaOs.Activo) return;
            rocolaOsCarpetasDeAntes = RocolaOsFirmaColectadas(out rocolaOsNombresDeAntes);
            ScanDirectoryMemo m = scanDirectoryMemo;   // (lo que ocupa la memoria del recorrido; se suelta al acabar de leer la biblioteca, Scanner_DoWork)
            if (m != null && m.Paths > 0) RocolaOs.Apunta("arr68", "memoria del recorrido: " + m.Paths + " rutas, unos " + (m.Bytes >> 20) + " MB, mientras se lee la biblioteca");
        }

        // g (TryLoadLibraryCache) la firma con la que se compara la guardada: la suya, si se puede publicar ya; si no, la del disco, como siempre
        private string RocolaOsFirmaDeArranque(string f, List<string> roots)
        {
            string sig = rocolaOsArr68Primera ? RocolaOsPublicaYa(f, roots) : null;
            bool pronto = sig != null;
            if (!pronto)
            {
                sig = RootsSigForScan(roots);
                if (RocolaOs.Activo && sig == RocolaOsFirmaEnElArchivo(f)) RocolaOsCarpetasGuarda(sig, rocolaOsCarpetasDeAntes, rocolaOsNombresDeAntes);
            }
            return sig;
        }
        // g (ScanLibraryCore) la lista guardada no sirvio (cortada): si la firma era la prestada, no es la del disco; se toma la del disco antes de recorrerlo
        private string RocolaOsFirmaPrestada(string observada)
        {
            if (!rocolaOsArr68Prestada) return observada;
            rocolaOsArr68Prestada = false; rocolaOsArr68Pronto = false; rocolaOsArr68PorVer = null; rocolaOsArr68Vistas = null;
            RocolaOs.Apunta("arr68", "la biblioteca guardada no se pudo leer: se lee el disco");
            return null;
        }
        private static string RocolaOsFirmaEnElArchivo(string f)
        {
            try
            {
                using (StreamReader sr = new StreamReader(f))
                {
                    sr.ReadLine(); sr.ReadLine(); string l = sr.ReadLine();
                    return l != null && l.StartsWith("sig=", StringComparison.Ordinal) ? l.Substring(4) : null;
                }
            }
            catch { return null; }
        }

        // Los tipos de disco que cambian la fecha de una carpeta al entrar, salir o renombrarse algo dentro. En FAT y exFAT, Windows XP no la cambia
        private static bool RocolaOsDiscoConFechas(string tipo)
        { return tipo == "ntfs3" || tipo == "ntfs" || tipo == "ext4" || tipo == "ext3" || tipo == "ext2" || tipo == "btrfs" || tipo == "xfs" || tipo == "tmpfs" || tipo == "overlay"; }
        private static bool RocolaOsDiscosConFechas(List<string> roots, out string por)
        {
            por = null;
            List<RocolaOsMft.Montaje> mt = RocolaOsMft.Montajes();
            foreach (string r in roots)
            {
                RocolaOsMft.Montaje m;
                if (!Directory.Exists(r)) { por = "no esta " + r; return false; }
                if (EsAtajo(r)) { por = r + " es un atajo (su fecha no es la de la carpeta)"; return false; }
                if (!RocolaOsMft.De(mt, r, out m) || !RocolaOsDiscoConFechas(m.Tipo)) { por = "el disco de " + r + " es " + (m.Tipo ?? "desconocido"); return false; }
            }
            return true;
        }

        // la firma guardada, si las carpetas estan como cuando se comprobo; null: comprobar antes, como siempre
        private string RocolaOsPublicaYa(string f, List<string> roots)
        {
            if (!RocolaOs.Activo) return null;
            if (Environment.GetEnvironmentVariable("ROCOLA_ARR68") == "0") { RocolaOs.Apunta("arr68", "se comprueba antes de ensenar la pared: ROCOLA_ARR68=0"); return null; }
            try
            {
                long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                string sig = RocolaOsFirmaEnElArchivo(f);
                if (sig == null) { RocolaOs.Apunta("arr68", "se comprueba antes de ensenar la pared: no hay biblioteca guardada"); return null; }
                ulong nombres; List<KeyValuePair<string, long>> l = RocolaOsCarpetasLee(sig, out nombres);
                if (l == null) { RocolaOs.Apunta("arr68", "se comprueba antes de ensenar la pared: no hay fechas de carpetas guardadas de esta biblioteca"); return null; }
                string por;
                if (!RocolaOsDiscosConFechas(roots, out por)) { RocolaOs.Apunta("arr68", "se comprueba antes de ensenar la pared: " + por); return null; }
                foreach (KeyValuePair<string, long> x in l)
                    if (Directory.GetLastWriteTimeUtc(x.Key).Ticks != x.Value) { RocolaOs.Apunta("arr68", "se comprueba antes de ensenar la pared: cambio una carpeta"); return null; }
                RocolaOs.Apunta("arr68", l.Count + " carpetas con la fecha de siempre (" + (int)RocolaOs.Ms(t0) + " ms): la biblioteca se publica ya y se comprueba despues");
                rocolaOsArr68Vistas = l; rocolaOsArr68Nombres = nombres; rocolaOsArr68Prestada = true; rocolaOsArr68Pronto = true;
                rocolaOsArr68Turno = RocolaOsArr68RecienPrendido();
                return rocolaOsArr68PorVer = sig;
            }
            catch (Exception ex) { RocolaOs.Falla("arr68", "publicar antes de comprobar", ex); return null; }
        }

        private static List<KeyValuePair<string, long>> RocolaOsCarpetasLee(string sig, out ulong nombres)
        {
            nombres = 0;
            try
            {
                string f = RocolaOsCarpetasArchivo(); if (!File.Exists(f)) return null;
                List<KeyValuePair<string, long>> l = new List<KeyValuePair<string, long>>(9000);
                using (StreamReader sr = new StreamReader(f))
                {
                    if (sr.ReadLine() != "sig=" + sig) return null;
                    string nn = sr.ReadLine();
                    if (nn == null || !nn.StartsWith("nombres=", StringComparison.Ordinal) || !ulong.TryParse(nn.AsSpan(8), NumberStyles.Integer, CultureInfo.InvariantCulture, out nombres)) return null;
                    string s; bool fin = false;
                    while ((s = sr.ReadLine()) != null)
                    {
                        if (s == "fin") { fin = true; break; }
                        int b = s.IndexOf('|'); long t;
                        if (b <= 0 || !long.TryParse(s.AsSpan(0, b), NumberStyles.Integer, CultureInfo.InvariantCulture, out t)) return null;
                        l.Add(new KeyValuePair<string, long>(s.Substring(b + 1), t));
                    }
                    if (!fin || l.Count == 0) return null;
                }
                return l;
            }
            catch { return null; }
        }

        // con la comprobacion entera hecha: las fechas de sus carpetas, y solo si cambiaron (en /rocola/datos, nunca en el disco de la musica)
        private static void RocolaOsCarpetasGuarda(string sig, List<KeyValuePair<string, long>> l, ulong nombres)
        {
            if (sig == null) return;
            string no = l == null ? "no se pudo mirar la fecha de alguna carpeta" : RocolaOsSinArchivos(sig) ? "ninguna carpeta de musica tiene archivos (el disco sin montar)" : null;
            if (no != null) { RocolaOs.Apunta("arr68", "no se guardan las fechas de las carpetas: " + no); return; }
            try
            {
                StringBuilder sb = new StringBuilder(l.Count * 100 + 64);
                sb.Append("sig=").Append(sig).Append('\n').Append("nombres=").Append(nombres.ToString(CultureInfo.InvariantCulture)).Append('\n');
                foreach (KeyValuePair<string, long> x in l)
                {
                    if (x.Key.IndexOf('\n') >= 0 || x.Key.IndexOf('\r') >= 0) { RocolaOs.Apunta("arr68", "no se guardan las fechas de las carpetas: una tiene un salto de linea en el nombre"); return; }
                    sb.Append(x.Value.ToString(CultureInfo.InvariantCulture)).Append('|').Append(x.Key).Append('\n');
                }
                sb.Append("fin\n");
                string texto = sb.ToString(), f = RocolaOsCarpetasArchivo();
                if (File.Exists(f) && File.ReadAllText(f) == texto) return;
                RocolaOsEscribeSeguro(f, texto);
                RocolaOs.Apunta("arr68", "guardadas las fechas de " + l.Count + " carpetas");
            }
            catch (Exception ex) { RocolaOs.Falla("arr68", "guardar las fechas de las carpetas", ex); }
        }

        // «carpetas:archivos:resumen» de cada carpeta de musica: true si NINGUNA tiene un archivo
        private static bool RocolaOsSinArchivos(string sig)
        {
            foreach (string x in sig.Split('|')) { string[] p = x.Split(':'); if (p.Length < 3 || p[1] != "0") return false; }
            return true;
        }

        // el equipo se acaba de prender (no es la rocola que se reabre con todo ya andando). ROCOLA_ARR68_FRIO=1 o 0 lo fuerza (pruebas)
        private static bool RocolaOsArr68RecienPrendido()
        {
            string v = Environment.GetEnvironmentVariable("ROCOLA_ARR68_FRIO"); if (v != null) return v == "1";
            try
            {
                string u = File.ReadAllText("/proc/uptime"); double s;
                return double.TryParse(u.AsSpan(0, u.IndexOf(' ')), NumberStyles.Float, CultureInfo.InvariantCulture, out s) && s < RocolaOsArr68RecienPrendidoS;
            }
            catch { return false; }
        }
        // (hilo de la pantalla) la cabeza de la fila es de Spotify, aun no puede y el turno sigue: nadie se le adelanta (RocolaOsSpEsperaPrimero)
        // Con «spotify_espera» apagada no hay turno: quien lo suelta va en su latido y la rocola se quedaba callada con lo pagado en la fila
        private bool RocolaOsArr68SuTurno()
        {
            if (!rocolaOsArr68Turno || queue.Count == 0 || !SpEsDeSpotify(queue[0])) return false;
            string no;
            if (!RocolaOs.Encendida("spotify") || !RocolaOs.Encendida(RocolaOsSpEsperaFuncion) || Environment.TickCount64 - rocolaOsArr68Desde >= RocolaOsArr68TurnoSpotifyMs || RocolaOsSpotify.PuedePedir(out no))
            { rocolaOsArr68Turno = false; return false; }
            return true;
        }
        // (cada latido) se acabo el turno: sigue la fila como siempre
        private void RocolaOsArr68TurnoMira()
        {
            if (!rocolaOsArr68Turno || !spParada) return;
            if (nowPlaying != null) { rocolaOsArr68Turno = false; return; }
            if (RocolaOsArr68SuTurno()) return;
            rocolaOsArr68Turno = false; spParada = false;
            RocolaOs.Apunta("arr68", "la de Spotify que se reanuda: sigue la fila (" + (Environment.TickCount64 - rocolaOsArr68Desde) + " ms desde que se abrio)");
            PlayNext();
        }

        // g (ScanLibraryCore, la segunda firma del disco recien recorrido) si las carpetas siguen con las fechas de la primera, nada entro ni salio: es la misma
        private string RocolaOsFirmaFinal(List<string> roots, string sigAntes)
        {
            if (!RocolaOs.Activo) return RootsSig(roots);
            rocolaOsArr68PorVer = null; rocolaOsArr68Vistas = null; rocolaOsArr68Prestada = false; rocolaOsArr68Pronto = false;   // (se recorrio el disco: nada queda por comprobar)
            List<KeyValuePair<string, long>> l = rocolaOsCarpetasDeAntes; rocolaOsCarpetasDeAntes = null;
            string sig = null; string por;
            if (sigAntes != null && l != null && RocolaOsDiscosConFechas(roots, out por))
            {
                bool igual = true;
                foreach (KeyValuePair<string, long> x in l) if (Directory.GetLastWriteTimeUtc(x.Key).Ticks != x.Value) { igual = false; break; }
                if (igual) sig = sigAntes;
            }
            ulong nombres = rocolaOsNombresDeAntes;
            if (sig == null) { RocolaOsFirmaColecta(); sig = RootsSig(roots); l = RocolaOsFirmaColectadas(out nombres); }
            if (sig == sigAntes) RocolaOsCarpetasGuarda(sig, l, nombres);
            return sig;
        }

        // (al llegar el catalogo) publicada antes de tiempo, la pared empezaba en la primera letra con musica tuya; antes el catalogo ya estaba y empezaba en la
        // primera de las dos cosas. Si nadie ha tocado un boton, se vuelve a escoger como al publicar
        private void RocolaOsArr68PrimeraLetra()
        {
            if (!rocolaOsArr68Pronto || libBuilding) return;   // (leyendo todavia: al publicar ya se escoge con el catalogo)
            rocolaOsArr68Pronto = false;
            if (lastInputTick != 0 || currentAlbum != null || searchOpen || ajustesAbiertos || startupClosing || letterBar == null) return;
            foreach (char c in LetrasOrden)
            {
                if (c == TopMark || c == VideoMark || !letterAvailable.Contains(c)) continue;
                if (c != currentLetter) { currentLetter = c; page = 0; selAlbumIndex = 0; letterBar.Current = c; RefreshAlbums(); }
                return;
            }
        }

        // g (Scanner_RunWorkerCompleted, al publicar; hilo de la pantalla) la comprobacion de fondo
        private void RocolaOsCompruebaLuego()
        {
            rocolaOsCarpetasDeAntes = null;   // (publicada: la lista ya no sirve a nadie; el hilo que la lleno ya acabo)
            string esperada = rocolaOsArr68PorVer; rocolaOsArr68PorVer = null;
            ulong vistos = rocolaOsArr68Nombres;
            List<KeyValuePair<string, long>> vistas = rocolaOsArr68Vistas; rocolaOsArr68Vistas = null;
            if (rocolaOsArr68Primera) RocolaOs.Apunta("arr68", "publicada: las listas de carpetas del arranque quedan con " + ((rocolaOsCarpetasDeAntes == null ? 0 : rocolaOsCarpetasDeAntes.Count) + (rocolaOsArr68Vistas == null ? 0 : rocolaOsArr68Vistas.Count)) + " en memoria");
            if (esperada == null || scanRoots == null) return;
            List<string> roots = new List<string>(scanRoots); object esta = scanner; string archivo = LibCacheFile();
            RocolaOs.Hilo("comprueba-musica", delegate
            {
                long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); string sig = null; List<KeyValuePair<string, long>> ahora = null; ulong nombres = 0;
                try { RocolaOsFirmaColecta(); sig = RootsSig(roots); ahora = RocolaOsFirmaColectadas(out nombres); }
                catch (Exception ex) { RocolaOs.Falla("arr68", "comprobar la musica de fondo", ex); }
                if (sig == null || startupClosing) return;
                bool mismas = ahora != null && nombres == vistos && RocolaOsMismasCarpetas(vistas, ahora) && RocolaOsMismoNumero(esperada, sig);
                string que = sig == esperada ? "vale" : mismas ? "vale: algun archivo cambio por dentro, pero son los mismos nombres" : "ya no es la del disco";
                RocolaOs.Apunta("arr68", "la biblioteca publicada " + que + ": comprobada de fondo en " + (int)RocolaOs.Ms(t0) + " ms");
                if (sig == esperada) RocolaOsCarpetasGuarda(sig, ahora, nombres);
                else if (mismas) { if (RocolaOsFirmaNueva(archivo, esperada, sig)) RocolaOsCarpetasGuarda(sig, ahora, nombres); }
                else RocolaOs.Encarga("arr68", delegate
                {
                    if (!ReferenceEquals(esta, scanner) || startupClosing) return;   // (ya se leyo otra vez)
                    RocolaOsMusicaCopia.PorEscanear = true;   // como la musica copiada: entra cuando la rocola este libre
                });
            });
        }
        private static bool RocolaOsMismasCarpetas(List<KeyValuePair<string, long>> a, List<KeyValuePair<string, long>> b)
        {
            if (a == null || b == null || a.Count != b.Count) return false;
            Dictionary<string, long> d = new Dictionary<string, long>(a.Count, StringComparer.Ordinal);
            foreach (KeyValuePair<string, long> x in a) d[x.Key] = x.Value;
            foreach (KeyValuePair<string, long> x in b) { long t; if (!d.TryGetValue(x.Key, out t) || t != x.Value) return false; }
            return true;
        }
        // «carpetas:archivos:resumen» de cada disco: las dos primeras cuentas iguales
        private static bool RocolaOsMismoNumero(string a, string b)
        {
            string[] x = a.Split('|'), y = b.Split('|');
            if (x.Length != y.Length) return false;
            for (int i = 0; i < x.Length; i++)
            {
                int p = x[i].LastIndexOf(':'), q = y[i].LastIndexOf(':');
                if (p < 0 || q < 0 || x[i].Substring(0, p) != y[i].Substring(0, q)) return false;
            }
            return true;
        }
        // la biblioteca guardada, igual letra por letra salvo su firma
        private bool RocolaOsFirmaNueva(string archivo, string esperada, string sig)
        {
            try
            {
                lock (librarySaveLock)
                {
                    if (RocolaOsFirmaEnElArchivo(archivo) != esperada) return false;   // (mientras tanto se guardo otra)
                    return EscribeFlujoSeguro(archivo, delegate (TextWriter w)
                    {
                        using (StreamReader sr = new StreamReader(archivo))
                        {
                            string s; int n = 0;
                            while ((s = sr.ReadLine()) != null) { w.Write(++n == 3 ? "sig=" + sig : s); w.Write("\r\n"); }
                        }
                        return true;
                    }, delegate { return true; });
                }
            }
            catch (Exception ex) { RocolaOs.Falla("arr68", "guardar la firma nueva", ex); return false; }
        }
    }
}
