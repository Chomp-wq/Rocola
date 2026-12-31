// LA ROCOLA DICE LO QUE PASA AHORA (2-12-2026, paquete V de las mejoras; lo que el grupo «1a (vida)» de FASE11_andamio.md dejo sin hacer al
// retirar el programa anterior). Una funcion de Rocola OS, «vida» (siempre encendida con ROCOLA_OS=1: su clave se ignora), que en el latido
// de 1 s hace una cosa, en el hilo de la pantalla y sin esperar a nada (solo un archivo chico de /run, que es memoria).
//
// (4-12-2026, encargo Q) «Rocola en casa» y su buzon se quitaron (decision del dueno), y con ellos las otras dos cosas que esta funcion hacia
// solo para el: V2, la orden «ajuste» (/run/rocola-ajuste) y el aviso /run/rocola-pide-diagnostico. Se queda
// /run/rocola-vivo.txt (V1): lo guarda la memoria USB de Ctrl+F3 -> Equipo, lo usara la pagina del telefono, y de su «libre=» se fia el reinicio
// de madrugada. El diagnostico completo lo pide la pagina del telefono (RocolaOs.TelefonoMas.cs).
//
//  V1  ESCRIBE /run/rocola-vivo.txt («lo que pasa ahora»): cada 15 s y, si cambia algo gordo (empieza o acaba una cancion, cambia la cola o los
//      creditos), al momento, con 2 s como minimo entre una escritura y otra. De una pieza (archivo de paso y cambio de nombre). Lo guarda
//      la memoria USB (RocolaOs.GuardaUsb.cs) y lo lee rocola-pantalla («pantalla=»). El formato, uno por
//      renglon, «clave=valor» y sin saltos dentro de un valor (un titulo puede traer cualquier caracter: se limpia):
//        formato=1                      version de este formato
//        actualizado=<segundos unix>    cuando se escribio (quien lo lea no debe fiarse de un archivo viejo: la rocola pudo cerrarse)
//        programa=<la linea de --version>
//        abierta_s=<n>                  segundos que lleva abierta la rocola
//        suena=1|0                      (1: una cancion o un video; 0: nada)
//        titulo= artista=               solo si suena (lo de XP: Track.Title / Track.Artist; un video, su nombre y «► Video»)
//        de=disco|spotify|video         solo si suena
//        pos_s= dur_s=                  solo si suena (segundos; un video no los da)
//        cola=<n>                       cuantas esperan detras de la que suena
//        creditos=<n>
//        canciones=<n> discos=<n>       la biblioteca (discos no sale mientras se arma; los virtuales de «lo mas sonado» y los de Spotify no cuentan)
//        biblioteca=listo|armando       «armando» mientras se escanea o se arman los discos: con 0 canciones y «listo» no hay musica
//        noche=1|0 noche_pct=<n>        si es de noche y a que % de la senal suena ahora (100 de dia)
//        vista=pared|disco|buscador|ajustes|atraccion
//        pantalla=<ancho>x<alto>        la medida de la pantalla de la rocola (la lee rocola-pantalla)
//        ultimo_boton_min=<n>           minutos desde que alguien toco algo
//        spotify_api=...                (la 53) solo con el modo Spotify y su llave: estado, peticiones_60min, ultima_ms, med_ms, max_ms, 429
//        libre=1|0                      la misma regla que XP usa para cambiar de dia (CheckBusinessDayReset): sin musica, sin cola, creditos
//                                       en 0 y 10 minutos sin botones; ademas, sin la ventana de ajustes, un diagnostico ni una medida del
//                                       convertidor en marcha (2-12-2026: tambien lo mira el reinicio solo de madrugada, RocolaOs.ActualizaMadrugada.cs)
//      y detras los renglones de cada funcion encendida (RocolaOs.RenglonesVivos: «nombre=...»), que hasta hoy se calculaban y se tiraban.
//      Nada de llaves ni de la cuenta de Spotify: lo de cada funcion es contadores y estados (la prueba lo mira).
//
// Sin ROCOLA_OS no hace nada. Al cerrarse la rocola borra el archivo.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraVida()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsVida.Nombre,
                Que = "la rocola dice lo que pasa ahora: /run/rocola-vivo.txt",
                DeFabrica = true, Siempre = true,
                Latido = RocolaOsVida.Late,
                AlCerrar = (f, razon) => RocolaOsVida.Borra(),
            });
        }

        // LA FIRMA DE LO GORDO: lo que cambia entre dos latidos si empieza o acaba una cancion o cambia la cola o los creditos (barata: el latido la mira cada segundo)
        internal void RocolaOsVidaFirmaPartes(out string cancion, out int cola, out int creditos)
        {
            PlayItem n = nowPlaying;
            cancion = n != null ? n.PathKey() : ""; cola = queue.Count; creditos = credits;
        }

        // «libre» como XP (CheckBusinessDayReset): sin musica, sin cola, creditos en 0 y DayResetIdleMins (10) sin botones; y la rocola no esta en
        // medio de la ventana de ajustes ni de un diagnostico (reiniciarla alli le quitaria la ventana al dueno)
        internal bool RocolaOsLibre()
        {
            if (nowPlaying != null || queue.Count > 0 || credits > 0) return false;
            if (ajustesAbiertos || diagEnMarcha) return false;
            if (SalidaNuevaMide.Midiendo) return false;   // (2-12-2026) una medida del convertidor o de la placa en marcha tambien ocupa la rocola: no se reinicia (sola, de madrugada) ni se corre el diagnostico encima
            // (revision 52, V2) tampoco una copia de Archivos que sigue tras cerrar la ventana, un «Guardar en la USB» ni la bajada del paquete de portadas
            RocolaOsMusicaCopia cp = RocolaOsMusicaCopia.Actual;
            if ((cp != null && cp.Corriendo) || RocolaOsGuardaUsb.Corriendo || RocolaOsPgPaquete.Fase == "bajando" || RocolaOsTelefonoIdeas.Subiendo || RocolaOsDueno.Ocupada) return false;   // (la 55, TB: tampoco con una subida de canciones desde el telefono; X5/X9: ni con un respaldo, una revision de la biblioteca o algo yendo a la papelera de la musica)
            return (DateTime.Now - lastInput).TotalMinutes >= RocolaOsVida.MinutosLibre(DayResetIdleMins);
        }

        // los renglones de lo que pasa ahora (V1), sin los de las funciones
        internal void RocolaOsVidaRenglones(StringBuilder sb)
        {
            PlayItem n = nowPlaying;
            bool suena = n != null;
            sb.Append("suena=").Append(suena ? 1 : 0).Append('\n');
            if (suena)
            {
                string titulo = "", artista = "", de = "disco";
                try
                {
                    if (n.IsVideo) { n.TituloArtista(out titulo, out artista); de = "video"; }
                    else if (n.Song != null)
                    {
                        titulo = n.Song.Title ?? ""; artista = n.Song.Artist ?? "";
                        if (RocolaOsSpotify.EsUriDeCancion(n.Song.Path)) de = "spotify";
                    }
                }
                catch { }
                sb.Append("titulo=").Append(RocolaOsVida.Limpia(titulo)).Append('\n');
                sb.Append("artista=").Append(RocolaOsVida.Limpia(artista)).Append('\n');
                sb.Append("de=").Append(de).Append('\n');
                if (!n.IsVideo)
                {
                    try
                    {
                        IAudioSource r = reader;
                        if (r != null)
                        {
                            sb.Append("pos_s=").Append(((int)r.CurrentTime.TotalSeconds).ToString(CultureInfo.InvariantCulture)).Append('\n');
                            sb.Append("dur_s=").Append(((int)r.TotalTime.TotalSeconds).ToString(CultureInfo.InvariantCulture)).Append('\n');
                        }
                    }
                    catch { }
                }
            }
            sb.Append("cola=").Append(queue.Count.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("creditos=").Append(credits.ToString(CultureInfo.InvariantCulture)).Append('\n');
            // la biblioteca
            bool armando = libBuilding || (scanner != null && scanner.IsBusy);
            sb.Append("canciones=").Append(tracks.Count.ToString(CultureInfo.InvariantCulture)).Append('\n');
            if (!libBuilding)
            {
                int discos = 0;
                try
                {
                    for (int i = 0; i < albums.Count; i++)
                    {
                        Album a = albums[i];
                        if (a == null || a.IsTop || a.Tracks.Count == 0) continue;
                        Track t0 = a.Tracks[0];
                        if (t0 != null && RocolaOsSpotify.EsUriDeCancion(t0.Path)) continue;
                        discos++;
                    }
                }
                catch { }
                sb.Append("discos=").Append(discos.ToString(CultureInfo.InvariantCulture)).Append('\n');
            }
            sb.Append("biblioteca=").Append(armando ? "armando" : "listo").Append('\n');
            // la noche
            bool noche = false; int pct = 100;
            try { noche = nocheOn && EsDeNocheAhora(); pct = (int)Math.Round(100.0 * FactorNoche()); } catch { }
            sb.Append("noche=").Append(noche ? 1 : 0).Append('\n');
            sb.Append("noche_pct=").Append(pct.ToString(CultureInfo.InvariantCulture)).Append('\n');
            string vista = attractOn ? "atraccion" : ajustesAbiertos ? "ajustes" : searchOpen ? "buscador" : (panelSongs != null && panelSongs.Visible) ? "disco" : "pared";
            sb.Append("vista=").Append(vista).Append('\n');
            sb.Append("pantalla=").Append(PantallaRocola.Ancho.ToString(CultureInfo.InvariantCulture)).Append('x').Append(PantallaRocola.Alto.ToString(CultureInfo.InvariantCulture)).Append('\n');
            double min = (DateTime.Now - lastInput).TotalMinutes;
            sb.Append("ultimo_boton_min=").Append(((int)Math.Max(0, min)).ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("libre=").Append(RocolaOsLibre() ? 1 : 0).Append('\n');
            // (la 53, A5) la API web de Spotify: cuantas peticiones la ultima hora, lo que tarda y su ultimo 429 (solo con el modo Spotify y la llave de la API; sin secretos)
            try { if (RocolaOsSpotifyCatalogoVa && RocolaOsSpotifyCatalogoApi.HayLlave) sb.Append(RocolaOsSpotifyCatalogoApi.LineaVivo()).Append('\n'); } catch { }
        }

        // el diagnostico completo lo pide la pagina del telefono (RocolaOs.TelefonoMas.cs), que espera a que la rocola este libre y llama aqui
        internal void RocolaOsVidaDiagnostico()
        {
            if (IsDisposed || Disposing || startupClosing || ajustesAbiertos || diagEnMarcha) return;
            ajustesAbiertos = true;   // (como el «Diagnostico completo» de la ventana: nadie abre otra ventana mientras se mide)
            try { diagCancelado = false; DiagnosticoCompletoF3(); }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsVida.Nombre, "el diagnostico completo pedido", ex); }
            finally { ajustesAbiertos = false; }
        }
    }

    internal static class RocolaOsVida
    {
        internal const string Nombre = "vida";
        internal const int CadaMs = 15000, MinimoMs = 2000, TopeBytes = 65536;
        private static long ultimoMs = long.MinValue / 2, arranqueMs = -1;
        internal static long Escrituras;   // (pruebas) cuantas veces se escribio el archivo

        internal static string ArchivoVivo { get { return RocolaOs.Run("rocola-vivo.txt"); } }

        // los minutos sin botones para estar libre: los de XP (10); ROCOLA_LIBRE_MIN solo lo cambia para las pruebas (un numero entero)
        private static int minutosLibre = -1;
        internal static int MinutosLibre(int deXp)
        {
            if (minutosLibre < 0)
            {
                int v = deXp;
                try { int n; string e = Environment.GetEnvironmentVariable("ROCOLA_LIBRE_MIN"); if (!string.IsNullOrEmpty(e) && int.TryParse(e.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out n) && n <= 600) v = n; } catch { }
                minutosLibre = v;
            }
            return minutosLibre;
        }

        // sin saltos de linea ni otros caracteres de control (un titulo puede traer cualquier cosa) y no muy largo
        internal static string Limpia(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder b = new StringBuilder(Math.Min(s.Length, 160));
            foreach (char c in s)
            {
                if (b.Length >= 160) break;
                b.Append(c < ' ' || c == '\u007f' || c == (char)0x2028 || c == (char)0x2029 ? ' ' : c);
            }
            return b.ToString().Trim();
        }

        private static string firmaPk = ""; private static int firmaQc = -1, firmaCr = -1;
        internal static void Late(Form1 r)
        {
            if (!RocolaOs.Activo) return;
            long ahora = Environment.TickCount64;
            if (arranqueMs < 0) arranqueMs = ahora;
            try { RocolaOsHora.Mira(r); } catch (Exception ex) { RocolaOs.Falla(Nombre, "mirar si el reloj salto", ex); }   // (2-12-2026) si la hora salto (NTP, a mano), la rocola cuenta de nuevo su inactividad y conserva creditos y cola (RocolaOs.Hora.cs)
            // (la 55, B12) la firma («suena|cola|creditos») ya no se arma como texto cada segundo: se comparan sus tres partes
            string pk; int qc, cr; r.RocolaOsVidaFirmaPartes(out pk, out qc, out cr);
            bool cambio = !string.Equals(pk, firmaPk, StringComparison.Ordinal) || qc != firmaQc || cr != firmaCr;
            if (ahora - ultimoMs >= CadaMs || (cambio && ahora - ultimoMs >= MinimoMs))
            {
                ultimoMs = ahora; firmaPk = pk; firmaQc = qc; firmaCr = cr;
                try { Escribe(r, ahora); } catch (Exception ex) { RocolaOs.Falla(Nombre, "escribir rocola-vivo.txt", ex); }
            }
        }

        private static void Escribe(Form1 r, long ahora)
        {
            StringBuilder sb = new StringBuilder(1024);
            sb.Append("formato=1\n");
            sb.Append("actualizado=").Append(DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("programa=").Append(Limpia(VersionRocolaOs.Linea)).Append('\n');
            sb.Append("abierta_s=").Append(((ahora - arranqueMs) / 1000).ToString(CultureInfo.InvariantCulture)).Append('\n');
            r.RocolaOsVidaRenglones(sb);
            RocolaOsDiagMemoria.Vivo(sb);   // (la 53, Y4) mem_libre_mb, shmem_mb y run_usado_mb
            RocolaOsArranque.Vivo(sb);   // (la 53, Q3) cuanto tardo cada paso del arranque
            RocolaOs.RenglonesVivos(sb);
            if (sb.Length > TopeBytes) { sb.Length = TopeBytes; int k = sb.ToString().LastIndexOf('\n'); if (k > 0) sb.Length = k + 1; }
            // (la 53, Q8) el texto se arma aqui (lo de la rocola solo lo lee el hilo de la pantalla) y el archivo lo escribe el hilo de fondo
            // (las listas: «listas-fondo»); si llegan dos antes de que el hilo acabe, se escribe la ultima
            string texto = sb.ToString();
            lock (cerrojoTexto) pendiente = texto;
            RocolaOsListasFondo.Encarga("vivo", EscribeArchivo);
        }
        private static readonly object cerrojoTexto = new object(), cerrojoArchivo = new object();
        private static string pendiente; private static int generacion;
        // (la 70) CUANTAS HAY EN LAS TABLAS DE LA MEDIDA Y DE LAS FICHAS: ConcurrentDictionary.Count toma todos los candados de la tabla (hasta 1 024) y espera a quien la este llenando o agrandando;
        // la pantalla deja la marca y lo cuenta este hilo, que ya iba a escribir el archivo
        internal const string MarcaMedidas = "\u0001M", MarcaFichas = "\u0001F";
        internal static string PonCuentas(string t)
        {
            if (t.IndexOf('\u0001') < 0) return t;
            return t.Replace(MarcaMedidas, RocolaOsMedidaTabla.Cuantas.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal).Replace(MarcaFichas, RocolaOsFichas.Cuantas.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        }
        private static void EscribeArchivo()
        {
            string texto; int gen;
            lock (cerrojoTexto) { texto = pendiente; pendiente = null; gen = generacion; }
            if (texto == null) return;
            texto = PonCuentas(texto);
            lock (cerrojoArchivo)
            {
                lock (cerrojoTexto) { if (gen != generacion) return; }   // (la rocola se cerro entre medias: el archivo no vuelve)
                try
                {
                    string ruta = ArchivoVivo;
                    File.WriteAllText(ruta + ".n", texto);
                    File.Move(ruta + ".n", ruta, true);
                    Interlocked.Increment(ref Escrituras);
                }
                catch (Exception ex) { RocolaOs.Falla(Nombre, "escribir rocola-vivo.txt", ex); }
            }
        }

        // al cerrarse la rocola: ya no hay «lo que pasa ahora»
        internal static void Borra()
        {
            lock (cerrojoTexto) { pendiente = null; generacion++; }
            lock (cerrojoArchivo)
            {
                try { File.Delete(ArchivoVivo); File.Delete(ArchivoVivo + ".n"); } catch { }
            }
        }
    }
}
