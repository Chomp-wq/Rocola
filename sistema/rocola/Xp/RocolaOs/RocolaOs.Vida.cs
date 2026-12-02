// LA ROCOLA SE DEJA VER Y MANDAR DESDE CASA (2-12-2026, paquete V de las mejoras; lo que el grupo «1a (vida)» de FASE11_andamio.md dejo sin
// hacer al retirar el programa anterior). Una funcion de Rocola OS, «vida» (siempre encendida con ROCOLA_OS=1: su clave se ignora, para que
// ninguna orden «ajuste» desde casa pueda dejar a la rocola sin buzon), que en el latido de 1 s hace tres cosas, todas en el hilo de la
// pantalla y sin esperar a nada (solo archivos chicos de /run, que es memoria):
//
//  V1  ESCRIBE /run/rocola-vivo.txt («lo que pasa ahora»): cada 15 s y, si cambia algo gordo (empieza o acaba una cancion, cambia la cola o los
//      creditos), al momento, con 2 s como minimo entre una escritura y otra. De una pieza (archivo de paso y cambio de nombre). Lo sube el
//      buzon (rocola-buzon: estado.json -> rocola.vivo), lo lee rocola-pantalla («pantalla=») y lo ensena «Rocola en casa». El formato, uno por
//      renglon, «clave=valor» y sin saltos dentro de un valor (un titulo puede traer cualquier caracter: se limpia):
//        formato=1                      version de este formato
//        actualizado=<segundos unix>    cuando se escribio (el buzon no se fia de un archivo viejo: la rocola pudo cerrarse)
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
//        libre=1|0                      la misma regla que XP usa para cambiar de dia (CheckBusinessDayReset): sin musica, sin cola, creditos
//                                       en 0 y 10 minutos sin botones; ademas, sin la ventana de ajustes, un diagnostico ni una medida del
//                                       convertidor en marcha (2-12-2026: tambien lo mira el reinicio solo de madrugada, RocolaOs.ActualizaMadrugada.cs)
//      y detras los renglones de cada funcion encendida (RocolaOs.RenglonesVivos: «nombre=...»), que hasta hoy se calculaban y se tiraban.
//      Nada de llaves ni de la cuenta de Spotify: lo de cada funcion es contadores y estados (la prueba lo mira).
//
//  V2  ATIENDE /run/rocola-ajuste: la orden «ajuste» del buzon (decision del dueno del 14-11-2026). Una linea «CLAVE=VALOR»; se lee y se borra, se
//      le da a RocolaOs.AjusteDeFuera (solo claves declaradas, valida, aplica y guarda) y la respuesta («bien: ...» o «mal: ...») queda en
//      /run/rocola-ajuste-respuesta para que el buzon la suba. Un nombre de clave que huela a llave se rechaza aqui aunque algun dia se declarara.
//
//  V3  EL DIAGNOSTICO A PEDIDO: /run/rocola-pide-diagnostico (lo deja el buzon cuando la rocola esta libre) corre el diagnostico completo de
//      Ctrl+F3 -> Equipo (el mismo, con su cancion muda y su informe en rocola_diagnostico_FECHA.txt), pero SOLO si la rocola sigue libre; si
//      alguien llego, el pedido espera a que vuelva a estarlo (hasta 6 horas). Un toque lo corta, como siempre.
//
// Sin ROCOLA_OS no hace nada. Al cerrarse la rocola borra el archivo (el buzon lo da por viejo de todos modos si pasa de 60 s).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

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
                Que = "la rocola se deja ver y mandar desde casa: /run/rocola-vivo.txt, la orden «ajuste» y el diagnostico a pedido",
                DeFabrica = true, Siempre = true,
                Latido = RocolaOsVida.Late,
                AlCerrar = (f, razon) => RocolaOsVida.Borra(),
            });
        }

        // LA FIRMA DE LO GORDO: lo que cambia entre dos latidos si empieza o acaba una cancion o cambia la cola o los creditos (barata: el latido la mira cada segundo)
        internal string RocolaOsVidaFirma()
        {
            PlayItem n = nowPlaying;
            return (n != null ? n.PathKey() : "") + "|" + queue.Count.ToString(CultureInfo.InvariantCulture) + "|" + credits.ToString(CultureInfo.InvariantCulture);
        }

        // «libre» como XP (CheckBusinessDayReset): sin musica, sin cola, creditos en 0 y DayResetIdleMins (10) sin botones; y la rocola no esta en
        // medio de la ventana de ajustes ni de un diagnostico (reiniciarla alli le quitaria la ventana al dueno)
        internal bool RocolaOsLibre()
        {
            if (nowPlaying != null || queue.Count > 0 || credits > 0) return false;
            if (ajustesAbiertos || diagEnMarcha) return false;
            if (SalidaNuevaMide.Midiendo) return false;   // (2-12-2026) una medida del convertidor o de la placa en marcha tambien ocupa la rocola: no se reinicia (sola, de madrugada) ni se corre el diagnostico encima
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
        }

        // V3: el diagnostico completo, desde el hilo de la pantalla (un encargo, ya fuera del latido: es modal y bombea la pantalla)
        internal void RocolaOsVidaDiagnostico()
        {
            if (IsDisposed || Disposing || startupClosing || ajustesAbiertos || diagEnMarcha) return;
            ajustesAbiertos = true;   // (como el «Diagnostico completo» de la ventana: nadie abre otra ventana mientras se mide)
            try { diagCancelado = false; DiagnosticoCompletoF3(); }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsVida.Nombre, "el diagnostico completo pedido desde casa", ex); }
            finally { ajustesAbiertos = false; }
        }
    }

    internal static class RocolaOsVida
    {
        internal const string Nombre = "vida";
        internal const int CadaMs = 15000, MinimoMs = 2000, TopeAjuste = 300, TopeBytes = 65536, EsperaDiagnosticoHoras = 6;
        private static long ultimoMs = long.MinValue / 2, arranqueMs = -1;
        private static string firmaVista;
        internal static long Escrituras;   // (pruebas) cuantas veces se escribio el archivo

        internal static string ArchivoVivo { get { return RocolaOs.Run("rocola-vivo.txt"); } }
        internal static string ArchivoAjuste { get { return RocolaOs.Run("rocola-ajuste"); } }
        internal static string ArchivoRespuesta { get { return RocolaOs.Run("rocola-ajuste-respuesta"); } }
        internal static string ArchivoDiagnostico { get { return RocolaOs.Run("rocola-pide-diagnostico"); } }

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

        internal static void Late(Form1 r)
        {
            if (!RocolaOs.Activo) return;
            long ahora = Environment.TickCount64;
            if (arranqueMs < 0) arranqueMs = ahora;
            try { RocolaOsHora.Mira(r); } catch (Exception ex) { RocolaOs.Falla(Nombre, "mirar si el reloj salto", ex); }   // (2-12-2026) si la hora salto (NTP, a mano), la rocola cuenta de nuevo su inactividad y conserva creditos y cola (RocolaOs.Hora.cs)
            try { AtiendeAjuste(); } catch (Exception ex) { RocolaOs.Falla(Nombre, "la orden ajuste", ex); }
            try { AtiendeDiagnostico(r); } catch (Exception ex) { RocolaOs.Falla(Nombre, "el diagnostico pedido", ex); }
            string firma = r.RocolaOsVidaFirma();
            bool cambio = firma != firmaVista;
            if (ahora - ultimoMs >= CadaMs || (cambio && ahora - ultimoMs >= MinimoMs))
            {
                ultimoMs = ahora; firmaVista = firma;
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
            RocolaOs.RenglonesVivos(sb);
            if (sb.Length > TopeBytes) { sb.Length = TopeBytes; int k = sb.ToString().LastIndexOf('\n'); if (k > 0) sb.Length = k + 1; }
            string ruta = ArchivoVivo;
            File.WriteAllText(ruta + ".n", sb.ToString());
            File.Move(ruta + ".n", ruta, true);
            Escrituras++;
        }

        // al cerrarse la rocola: ya no hay «lo que pasa ahora»
        internal static void Borra()
        {
            try { File.Delete(ArchivoVivo); File.Delete(ArchivoVivo + ".n"); } catch { }
        }

        // ---------- V2: la orden «ajuste» ----------
        private static readonly string[] HuelenALlave = { "llave", "token", "secret", "password", "api_key", "apikey", "_key" };
        internal static string Responde(string linea)
        {
            linea = (linea ?? "").Trim('\r', '\n', ' ', '\t');
            if (linea.Length == 0) return "mal: la orden ajuste vino vacia (se espera «clave=valor»)";
            if (linea.Length > TopeAjuste) return "mal: la orden ajuste es demasiado larga (mas de " + TopeAjuste + " caracteres)";
            foreach (char c in linea) if (c < ' ' || c == '\u007f') return "mal: la orden ajuste debe ser una sola linea, sin caracteres de control";
            int p = linea.IndexOf('=');
            string clave = (p > 0 ? linea.Substring(0, p) : linea).Trim().ToLowerInvariant();
            foreach (string h in HuelenALlave)
                if (clave.IndexOf(h, StringComparison.Ordinal) >= 0) return "mal: «" + clave + "» huele a una llave: las llaves no se cambian desde casa";
            return RocolaOs.AjusteDeFuera(linea);
        }
        private static void AtiendeAjuste()
        {
            string f = ArchivoAjuste;
            if (!File.Exists(f)) return;
            string linea;
            try { linea = File.ReadAllText(f); File.Delete(f); }
            catch { return; }   // (a medio escribir o ya tomado: el siguiente latido)
            string resp = Responde(linea);
            string rf = ArchivoRespuesta;
            File.WriteAllText(rf + ".n", resp.Replace('\n', ' ').Replace('\r', ' ') + "\n");
            File.Move(rf + ".n", rf, true);
        }

        // ---------- V3: el diagnostico a pedido ----------
        private static void AtiendeDiagnostico(Form1 r)
        {
            string f = ArchivoDiagnostico;
            if (!File.Exists(f)) return;
            if ((DateTime.UtcNow - File.GetLastWriteTimeUtc(f)).TotalHours > EsperaDiagnosticoHoras) { File.Delete(f); return; }   // (un pedido que ya no vale)
            if (!r.RocolaOsLibre()) return;   // (se queda esperando: se hace cuando vuelva a estar libre)
            File.Delete(f);
            RocolaOs.Apunta(Nombre, "el diagnostico completo, pedido desde casa (la rocola esta libre)");
            RocolaOs.Encarga(Nombre + ":diagnostico", r.RocolaOsVidaDiagnostico);
        }
    }
}
