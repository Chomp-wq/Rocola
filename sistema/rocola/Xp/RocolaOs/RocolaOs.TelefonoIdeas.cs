// ROCOLA OS (la 55, encargo TB; decision del dueno del 7-12-2026 «Como lo recomiendas me gusta» sobre la maqueta de la aplicacion del telefono): LAS SIETE IDEAS NUEVAS DEL TELEFONO,
// lo que vive DENTRO de la rocola (la pagina que las dibuja es RocolaOs.TelefonoPaginaIdeas.cs, que TA pega en su pagina por el contrato /root/rocola-trabajo/v55/CONTRATO-TELEFONO.md):
//   1. AVISOS EN ROJO arriba del Inicio cuando algo falla, cada uno con que hacer: sin sonido (la salida nueva sin tarjeta, o con cortes), Spotify caido (RocolaOsSpDisp), el espacio casi
//      lleno (el de Rocola OS y el disco de la musica), la memoria alta (lo que dice el vigilante del lanzador en /run/rocola-vigilante.txt), el disco «sin revisar» y un sistema nuevo que
//      fallo y volvio al anterior. Sin ninguna falla, ningun aviso.
//   2. LA FILA CON PORTADA (solo mirar): lo que suena y lo que sigue, cada una con su portada chica (JPEG de 96 px sacado de la cache de portadas que ya esta en memoria: no se lee nada de
//      mas), «pedida por un cliente», de Spotify o «puesta por la casa», y los creditos. Nada de saltar, quitar ni poner creditos.
//   3. EL DIARIO DE LA NOCHE: cuantas sonaron, las monedas (creditos que entraron por la tecla de moneda), las devueltas, las horas pico y los cortes del sonido, la noche de hoy y las que ya
//      quedaron guardadas (rocola_diario_noche.txt, 30 noches; la noche cambia a las 8 de la manana como la de XP), mas lo que cuenta el diario de Spotify (rocola_spotify_dias.txt). NUNCA dice
//      cuales fueron las mas pedidas. (la 55, B3) Desde la 55 tambien guarda la salud del dia (pausa, memoria, por medir y las estimadas: ver RocolaOsDiarioNoche), que la pagina aun no
//      dibuja; sale en el JSON y en lo que se saca a la memoria USB.
//   4. LOS PERFILES DE LA NOCHE: «Entre semana», «Viernes y sábado», «Evento» y «Limpieza», cada uno con volumen, silencio, modo noche (con su porcentaje) y modo billar, en
//      rocola_perfiles_noche.txt; «Poner» los aplica por las MISMAS funciones que Ctrl+F3 (SalidaNueva.UnicaPon, nocheOn, nochePct, localAuto, SaveConfigPrefs).
//   5. SUBIR CANCIONES DESDE EL TELEFONO (RocolaOsTelefonoIdeas.Sube): solo .mp3, .wav, .lrc y caratulas; hasta 200 MB por subida; pide 1 GB libre de mas; NUNCA borra ni pisa nada (lo que ya
//      esta se salta; con otro tamano entra como «(2)»); a «Musica de la rocola > Artista > Disco»; cada archivo se escribe como «.rocolaos.parte» con fsync y su diario (REUSA lo de
//      Ctrl+F3 -> Archivos: RocolaOsMusicaUsb) y un sync al acabar; nunca con el disco «sin revisar» ni de solo lectura; la musica nueva entra a la pared cuando la rocola esta libre. La
//      subida va por su propia ruta, en trozos de 256 KB y sin guardar el archivo en memoria.
//   6. VER LA PANTALLA (RocolaOsFotoPantalla): una foto chica (480 de ancho, JPEG, unos 30 KB) cada 3 s SOLO mientras el telefono tiene esa vista abierta Y la rocola esta libre; el hilo de la
//      pantalla solo lee los puntos (glReadPixels, en el compositor) y la reduccion y el JPEG van en un hilo de fondo; nunca mas de una a la vez.
//   7. EL RECORRIDO DE BOCINAS: ruido rosa suave por la izquierda o la derecha (la misma prueba de bocinas de Ctrl+F3 -> Bocinas), hasta 30 s, solo con la rocola callada; el dueno marca como
//      se oye cada zona y queda apuntado con la fecha en rocola_bocinas_recorrido.txt.
// TODO ESTO VIVE EN UNA FUNCION PROPIA («telefono_ideas», encendida de fabrica; sin ROCOLA_OS, nada). Lo que el telefono manda corre en el hilo de la pantalla (RocolaOsTelefonoOrden); lo que
// sirve el telefono por rutas aparte (la foto, las portadas, la subida) corre en el hilo de su conexion. Nada de aqui cambia lo que se ve ni lo que se oye en la rocola.
// PARA LAS PRUEBAS (solo existen en las pruebas): ROCOLA_TELEFONO_AVISO_PRUEBA=sonido,spotify,espacio,datos,memoria,sistema,disco,temperatura,disco-errores (finge esas fallas), ROCOLA_TELEFONO_SUBE_TOPE (bytes por
// subida), ROCOLA_TELEFONO_FOTO_CADA_MS, y las de Archivos (ROCOLA_ARCHIVOS_MONTAJES, ROCOLA_ARCHIVOS_MUSICA_LIBRE).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using SkiaSharp;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraTelefonoIdeas()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsTelefonoIdeas.Funcion,
                Que = "las ideas nuevas del telefono (la 55): avisos en rojo, la fila con portada, el diario de la noche, los perfiles, subir canciones, ver la pantalla y el recorrido de bocinas",
                DeFabrica = true,
                Arranca = f => RocolaOsDiarioNoche.Carga(),
                Latido = f => f.RocolaOsIdeasLate(),
                AlCerrar = (f, r) => { RocolaOsDiarioNoche.Guarda(true); RocolaOsTelefonoIdeas.Para(f); },
                ParaAlCerrar = r => RocolaOsTelefonoIdeas.ParaHilos(),
            });
        }

        // ================================================================== el latido (1 s, hilo de la pantalla)
        private object ideasUltimo;                 // el PlayItem que sono en el latido anterior
        private long ideasXruns = long.MinValue;    // SalidaNueva.Xruns la ultima vez
        private long ideasMonedas = -1;             // statsCoins (el contador de monedas de XP) en el latido anterior
        private long ideasDestinoMs = long.MinValue / 2;
        private void RocolaOsIdeasLate()
        {
            try
            {
                if (!RocolaOs.Activo) return;
                // el diario: una cancion nueva, los cortes del sonido
                PlayItem n = nowPlaying;
                if (n != null && !ReferenceEquals(n, ideasUltimo)) RocolaOsDiarioNoche.Sono(DateTime.Now);
                ideasUltimo = n;
                long x = SalidaNueva.Xruns;
                if (ideasXruns != long.MinValue && x > ideasXruns) RocolaOsDiarioNoche.Cortes((int)Math.Min(1000, x - ideasXruns));
                ideasXruns = x;
                // las monedas: las que cuenta XP en sus estadisticas (statsCoins, que solo sube en AddCoin: ni los creditos de servicio ni las devueltas
                // cuentan). Un salto de mas de 20 en un segundo no son monedas (las estadisticas que se terminan de leer al arrancar): solo se toma de base
                long mc = statsCoins;
                if (ideasMonedas >= 0 && mc > ideasMonedas && mc - ideasMonedas <= 20) RocolaOsDiarioNoche.Moneda((int)(mc - ideasMonedas));
                ideasMonedas = mc;
                RocolaOsDiarioNoche.Salud(DateTime.Now);   // (la 55, B3) la salud del dia: solo lee lo que otros ya midieron
                RocolaOsDiarioNoche.Guarda(false, RocolaOsGuardaDetras);   // (la 59) el disco, en otro hilo
                // el destino de la musica (para subir canciones): se mira cada 10 s, en la pantalla (AllMusicRoots)
                long t = Environment.TickCount64;
                if (t - ideasDestinoMs >= 10000)
                {
                    ideasDestinoMs = t;
                    string d; string motivo = RocolaOsMusicaDestinoCache(out d);   // (la 55, B12) sin leer /proc/mounts entero cada 10 s: se vuelve a calcular solo si cambio algo
                    RocolaOsTelefonoIdeas.PonDestino(d, motivo);
                }
                // la foto de la pantalla y el recorrido de bocinas
                RocolaOsFotoPantalla.Late(this);
                RocolaOsTelefonoIdeas.LateRecorrido(this);
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "el latido de las ideas del telefono", ex); }
        }

        // ================================================================== lo que la foto del estado dice (ideas:{...},)
        internal void RocolaOsIdeasEstado(StringBuilder b)
        {
            try
            {
                StringBuilder s = new StringBuilder(1500);
                // 1. los avisos
                List<string[]> av = new List<string[]>(); IdeasAvisos(av);
                s.Append("\"avisos\":[");
                for (int i = 0; i < av.Count; i++)
                    s.Append(i > 0 ? "," : "").Append("{\"id\":").Append(RocolaOsTelefonoServidor.Q(av[i][0])).Append(",\"t\":").Append(RocolaOsTelefonoServidor.Q(av[i][1]))
                        .Append(",\"d\":").Append(RocolaOsTelefonoServidor.Q(av[i][2])).Append(",\"q\":").Append(RocolaOsTelefonoServidor.Q(av[i][3])).Append('}');
                s.Append("],");
                // 2. la fila
                IdeasFila(s); s.Append(',');
                // 3. el diario
                RocolaOsDiarioNoche.Json(s); s.Append(',');
                // 4. los perfiles
                IdeasPerfilesJson(s); s.Append(',');
                // 5. subir, 6. la pantalla, 7. el recorrido
                RocolaOsTelefonoIdeas.JsonSubida(s); s.Append(',');
                RocolaOsFotoPantalla.Json(s, RocolaOsLibre()); s.Append(',');
                RocolaOsTelefonoIdeas.JsonRecorrido(s, IdeasRecorridoPuede());
                b.Append("\"ideas\":{").Append(s).Append("},");
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "las ideas en la foto del estado", ex); b.Append("\"ideas\":{},"); }
        }

        // ---------------------------------------------------------------- 1. los avisos
        private long ideasAvisoMs = long.MinValue / 2; private List<string[]> ideasAvisoCache = new List<string[]>();
        private void IdeasAvisos(List<string[]> a)
        {
            long t = Environment.TickCount64;
            if (t - ideasAvisoMs < 1500) { a.AddRange(ideasAvisoCache); return; }
            ideasAvisoMs = t;
            List<string[]> r = new List<string[]>();
            HashSet<string> finge = RocolaOsTelefonoIdeas.AvisosFingidos();
            // sin sonido
            string motivoSon = null;
            if (finge.Contains("sonido")) motivoSon = "La tarjeta de sonido dejó de contestar (aviso de prueba).";
            else if (SalidaNueva.Arrancada && (SalidaNueva.Caida || SalidaNueva.Rendida || !SalidaNueva.Abierta))
                motivoSon = string.IsNullOrEmpty(SalidaNueva.Motivo) ? "La rocola no tiene una tarjeta de sonido abierta." : SalidaNueva.Motivo.Trim();
            if (motivoSon != null) r.Add(new[] { "sonido", "No hay sonido en las bocinas", motivoSon, "Qué hacer: revisa el cable de audio y la tarjeta de sonido; si sigue, «Reabrir la rocola» o mira Ajustes → Bocinas." });
            else
            {
                int cortes = RocolaOsDiarioNoche.CortesRecientes(10);
                if (cortes >= 3 || finge.Contains("cortes"))
                    r.Add(new[] { "cortes", "El sonido se está cortando", Math.Max(cortes, 3).ToString(CultureInfo.InvariantCulture) + " cortes en los últimos 10 minutos.", "Qué hacer: si sigue, sube el colchón del sonido en la rocola o «Sacar la bitácora» para mandarla a quien te ayude." });
            }
            // Spotify caido
            try
            {
                if (finge.Contains("spotify")) r.Add(new[] { "spotify", "Spotify no disponible", "Spotify no contesta (aviso de prueba). Sus tarjetas están apagadas; tu música sigue.", "Qué hacer: espera unos minutos; si sigue, reabre la rocola." });
                else if (RocolaOs.Encendida("spotify") && RocolaOsSpotify.Encendido && RocolaOsSpotifyCatalogoApi.HayLlave && !RocolaOsSpDisp.Disponible)
                {
                    string m; string por = RocolaOsSpotify.PuedePedir(out m) ? (RocolaOsSpotifyCatalogoApi.SinRed ? "Sin internet." : RocolaOsSpotifyCatalogoApi.Frena ? "Spotify frenó las peticiones un rato." : "Spotify rechazó la llave de la app.") : RocolaOsRedVigila.SinInternet ? "Sin internet." : (m ?? "Soloist no contesta.");
                    r.Add(new[] { "spotify", "Spotify no disponible", por + " Sus tarjetas están apagadas; tu música sigue.", "Qué hacer: espera unos minutos; si sigue, revisa el internet o reabre la rocola." });
                }
            }
            catch { }
            // el espacio
            try
            {
                UnicaLuz luz; string txt = UnicaEstadoAprendido(out luz);
                if (finge.Contains("espacio")) { luz = UnicaLuz.Mal; txt = "Espacio de Rocola OS: 96 % lleno (aviso de prueba)."; }
                // (la 59, ERRORES-59 punto 2) al prender no se pudo escribir en la carpeta de datos y se siguio con ella (RocolaOs.DatosLlena.cs): mientras siga asi, en rojo
                bool sinGuardar = finge.Contains("datos") || RocolaOsDatosLlena.NoPuedeEscribir();
                if (sinGuardar) { luz = UnicaLuz.Mal; if (txt.IndexOf(RocolaOsDatosLlena.Aviso, StringComparison.Ordinal) < 0) txt = txt + " " + RocolaOsDatosLlena.Aviso; }   // (el de verdad ya viene en UnicaEstadoAprendido)
                if (RocolaOsDatosLlena.SinAprendido())
                    r.Add(new[] { "espacio", "La rocola abrió como nueva", RocolaOsDatosLlena.AvisoSinAprendido, "Qué hacer: apaga y prende la rocola; si sigue, avisa a quien la cuida. No midas la música otra vez todavía." });
                else if (luz == UnicaLuz.Aviso || luz == UnicaLuz.Mal)
                    r.Add(new[] { "espacio", sinGuardar ? "La rocola no puede guardar nada" : luz == UnicaLuz.Mal ? "El espacio de la rocola casi se acaba" : "El espacio de la rocola se está llenando", txt,
                        sinGuardar ? "Qué hacer: vacía la papelera en la rocola (Ctrl+F3 → Archivos) o avisa a quien la cuida; después «Reabrir la rocola»." : "Qué hacer: vacía la papelera en la rocola (Ctrl+F3 → Archivos) o avisa a quien la cuida." });
                string dest = RocolaOsTelefonoIdeas.Destino;
                long libre = dest != null ? RocolaOsMusicaUsb.Libre(dest) : -1;
                if (finge.Contains("musica")) libre = 500L << 20;
                if (libre >= 0 && libre < 2L << 30)
                    r.Add(new[] { "musica", "Queda poco sitio en el disco de la música", "Quedan " + RocolaOsArchivos.Medida(libre) + " libres.", "Qué hacer: no subas más canciones hasta liberar sitio en Windows XP." });
                if (finge.Contains("disco") || File.Exists(RocolaOs.Run("rocola-disco-revisar")))
                    r.Add(new[] { "disco", "El disco de la música quedó «sin revisar»", "Se apagó de golpe. La rocola sigue igual, pero no baja sistemas nuevos ni deja subir canciones.", "Qué hacer: apaga y prende la rocola; al prender lo revisa sola. No la apagues mientras." });
            }
            catch { }
            // la memoria alta (el vigilante del lanzador)
            try
            {
                string nivel, detalle;
                if (finge.Contains("memoria")) { nivel = "alta"; detalle = "120 MB libres de 2442 MB (aviso de prueba)."; }
                else if (!RocolaOsTelefonoIdeas.Memoria(out nivel, out detalle)) nivel = null;
                if (nivel != null && (nivel == "alta" || nivel == "critica" || nivel == "borde"))
                    r.Add(new[] { "memoria", nivel == "alta" ? "La memoria está casi llena" : "La memoria está al borde", detalle, "No hace falta hacer nada: la rocola se reabre sola (conserva créditos y fila) cuando esté libre. Si se traba, «Reabrir la rocola»." });
            }
            catch { }
            // un sistema nuevo que fallo y volvio al anterior
            try
            {
                bool mal; string res = UnicaActResultado(out mal);
                if (finge.Contains("sistema")) { mal = true; res = "El sistema 99 no arrancó bien tres veces y la rocola volvió sola al anterior. Ese no se vuelve a instalar. (aviso de prueba)"; }
                if (mal && res != null) r.Add(new[] { "sistema", "Un sistema nuevo falló y volvió al anterior", res, "Qué hacer: nada urgente; avisa a quien la cuida y manda la bitácora («Sacar la bitácora»)." });
            }
            catch { }
            // (la 55, B25) el disco de la musica da errores (RocolaOs.DiscoErrores.cs)
            try
            {
                string[] dv = RocolaOsDiscoErrores.Aviso();
                if (finge.Contains("disco-errores")) dv = new[] { "disco-errores", "El disco de la música da errores de lectura: respalda tu música", "Hoy hubo 12 errores; el último a las 22:14. Desde que se prendió la computadora: 12. (aviso de prueba)", "Qué hacer: copia tu música a otro disco cuanto antes y piensa en cambiar este; manda la bitácora («Sacar la bitácora») a quien la cuida." };
                if (dv != null) r.Add(dv);
            }
            catch { }
            // (la 55, B24) la computadora se calienta (RocolaOs.Temperatura.cs)
            try
            {
                string[] tv = RocolaOsTemperatura.Aviso;
                if (finge.Contains("temperatura")) tv = new[] { "temperatura", "La rocola se está calentando", "El procesador está en 68.5 °C desde las 22:14 (más de 2 minutos arriba de 65.0 °C). (aviso de prueba)", "Qué hacer: con la rocola apagada, limpia el ventilador y las rejillas de la computadora y revisa que le entre aire al mueble." };
                if (tv != null) r.Add(tv);
            }
            catch { }
            ideasAvisoCache = r;
            a.AddRange(r);
        }

        // ---------------------------------------------------------------- 2. la fila con portada
        private void IdeasFila(StringBuilder s)
        {
            PlayItem n = nowPlaying;
            RocolaOsTelefonoIdeas.PortadasNuevas();
            s.Append("\"fila\":{\"creditos\":").Append(TelN(credits)).Append(",\"suena\":");
            if (n == null) s.Append("null");
            else
            {
                string titulo = "", artista = "";
                try { if (n.IsVideo) n.TituloArtista(out titulo, out artista); else if (n.Song != null) { titulo = n.Song.Title ?? ""; artista = RocolaOsD59bArtista(n, n.Song.Artist ?? ""); } } catch { }
                double pos = -1, dur = -1;
                try { IAudioSource r = n.IsVideo ? null : reader; if (r != null) { pos = r.CurrentTime.TotalSeconds; dur = r.TotalTime.TotalSeconds; } } catch { }
                if (RocolaOsPausaFiesta.Quiere && rocolaOsPausaPos >= 0 && pos >= 0) pos = rocolaOsPausaPos;   // (el mismo numero que «c59»: en pausa no camina)
                s.Append("{\"t\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsVida.Limpia(TelTitulo(n, titulo)))).Append(",\"a\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsVida.Limpia(artista)))
                    .Append(",\"de\":").Append(RocolaOsTelefonoServidor.Q(TfDeQuien(n))).Append(",\"cv\":").Append(RocolaOsTelefonoServidor.Q(IdeasPortada(n)))
                    .Append(",\"pos\":").Append((RocolaOsC59.Activa ? Math.Max(-1, pos).ToString("0.0", CultureInfo.InvariantCulture) : ((int)Math.Max(-1, pos)).ToString(CultureInfo.InvariantCulture))).Append(",\"dur\":").Append(((int)Math.Max(-1, dur)).ToString(CultureInfo.InvariantCulture)).Append('}');
            }
            s.Append(",\"sigue\":[");
            int hay = queue.Count, mostrar = Math.Min(hay, 8);
            for (int i = 0; i < mostrar; i++)
            {
                PlayItem q = queue[i]; if (q == null) continue;
                string t2 = "", a2 = "";
                try { if (q.IsVideo) q.TituloArtista(out t2, out a2); else if (q.Song != null) { t2 = q.Song.Title ?? ""; a2 = RocolaOsD59bArtista(q, q.Song.Artist ?? ""); } } catch { }
                s.Append(i > 0 ? "," : "").Append("{\"t\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsVida.Limpia(TelTitulo(q, t2)))).Append(",\"a\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsVida.Limpia(a2)))
                    .Append(",\"de\":").Append(RocolaOsTelefonoServidor.Q(TfDeQuien(q))).Append(",\"cv\":").Append(RocolaOsTelefonoServidor.Q(IdeasPortada(q))).Append('}');
            }
            s.Append("],\"mas\":").Append(TelN(Math.Max(0, hay - mostrar))).Append('}');
        }
        // el id corto de su portada ("" si no tiene o aun no esta en la memoria de la rocola); la ruta a la que apunta queda para servirla
        private string IdeasPortada(PlayItem it)
        {
            try
            {
                Album d = it != null ? it.Disc : null;
                if (d == null || string.IsNullOrEmpty(d.CoverPath)) return "";
                return RocolaOsTelefonoIdeas.RegistraPortada(d.CoverPath, d);
            }
            catch { return ""; }
        }
        // (en el hilo de la pantalla) el JPEG de una portada que ya esta en la memoria de la rocola; null si aun no
        internal static byte[] IdeasJpegDe(object disco0)
        {
            Album disco = disco0 as Album;
            Form1 f = RocolaOs.LaRocola; if (f == null || disco == null) return null;
            SKBitmap src = f.LoadCover(disco);   // (la 59) si no esta en la memoria se encarga: antes contestaba «aun no» para siempre si ninguna pantalla la pedia
            if (src == null) return null;
            try
            {
                int w = src.Width, h = src.Height; if (w <= 0 || h <= 0) return null;
                const int lado = 96;
                using (SKBitmap sm = new SKBitmap(new SKImageInfo(lado, lado, SKColorType.Rgba8888, SKAlphaType.Opaque)))
                using (SKCanvas c = new SKCanvas(sm))
                using (SKImage im = SKImage.FromBitmap(src))
                {
                    c.Clear(new SKColor(24, 22, 36));
                    // la portada entera, sin recortar, centrada
                    float k = Math.Min((float)lado / w, (float)lado / h), dw = w * k, dh = h * k;
                    c.DrawImage(im, new SKRect(0, 0, w, h), new SKRect((lado - dw) / 2, (lado - dh) / 2, (lado + dw) / 2, (lado + dh) / 2), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear), null);
                    using (SKImage o = SKImage.FromBitmap(sm)) using (SKData d = o.Encode(SKEncodedImageFormat.Jpeg, 70)) return d.ToArray();
                }
            }
            catch { return null; }
        }

        // ---------------------------------------------------------------- 4. los perfiles
        private void IdeasPerfilesJson(StringBuilder s)
        {
            List<RocolaOsPerfil> l = RocolaOsPerfiles.Todos();
            string activo = "";
            int vol = TelPorcentaje(SalidaNueva.VolumenDb);
            foreach (RocolaOsPerfil p in l) if (p.Vol == vol && p.Mudo == SalidaNueva.Mudo && p.Noche == nocheOn && (!p.Noche || p.NochePct == nochePct) && p.Billar == localAuto) { activo = p.K; break; }
            s.Append("\"perfiles\":{\"activo\":").Append(RocolaOsTelefonoServidor.Q(activo)).Append(",\"lista\":[");
            for (int i = 0; i < l.Count; i++)
            {
                RocolaOsPerfil p = l[i];
                s.Append(i > 0 ? "," : "").Append("{\"k\":").Append(RocolaOsTelefonoServidor.Q(p.K)).Append(",\"n\":").Append(RocolaOsTelefonoServidor.Q(p.Nombre)).Append(",\"vol\":").Append(TelN(p.Vol))
                    .Append(",\"mudo\":").Append(TelB(p.Mudo)).Append(",\"noche\":").Append(TelB(p.Noche)).Append(",\"npct\":").Append(TelN(p.NochePct)).Append(",\"billar\":").Append(TelB(p.Billar)).Append('}');
            }
            s.Append("],\"min\":").Append(TelN(NochePctMin)).Append(",\"max\":").Append(TelN(NochePctMax)).Append('}');
        }
        // aplica un perfil por las mismas funciones que Ctrl+F3 (hilo de la pantalla)
        private void IdeasPonPerfil(RocolaOsPerfil p, string quien)
        {
            SalidaNueva.UnicaPon(TelDb(p.Vol), p.Mudo);
            if (p.Mudo) C59CausaSilencio("Lo puso el perfil «" + p.Nombre + "»");
            nocheOn = p.Noche;
            if (p.Noche) nochePct = Math.Max(NochePctMin, Math.Min(NochePctMax, p.NochePct));
            localAuto = p.Billar;
            UnicaAhora();
            try { SaveConfigPrefsDetras(); } catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "guardar el perfil puesto", ex); }
            RocolaOsPerfiles.Ultimo(p.K, RocolaOsGuardaDetras);
            RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + quien + "»: perfil «" + p.Nombre + "» puesto (volumen " + p.Vol + " %" + (p.Mudo ? ", en silencio" : "") + ", noche " + (p.Noche ? p.NochePct + " %" : "no") + ", billar " + (p.Billar ? "si" : "no") + ")");
        }
        private RocolaOsPerfil IdeasPerfilAhora(string k, string nombre)
        {
            RocolaOsPerfil p = new RocolaOsPerfil { K = k, Nombre = nombre, Vol = TelPorcentaje(SalidaNueva.VolumenDb), Mudo = SalidaNueva.Mudo, Noche = nocheOn, NochePct = nochePct, Billar = localAuto };
            return p;
        }

        // ---------------------------------------------------------------- 7. el recorrido
        private string IdeasRecorridoPuede()
        {
            if (nowPlaying != null || videoOn || queue.Count > 0) return "Solo con la rocola callada: ahora suena algo o hay canciones en la fila.";
            if (SalidaNuevaMide.Midiendo) return "La rocola está midiendo el sonido.";
            if (!SalidaNueva.Abierta) return "No hay sonido: la tarjeta no está abierta.";
            return null;
        }

        // ================================================================== las ordenes (hilo de la pantalla; las llama RocolaOsTelefonoOrden)
        // devuelve true si la orden es de las ideas; codigo/mal dicen como salio (mal == null: bien)
        internal bool RocolaOsIdeasOrden(string nombre, string orden, Dictionary<string, string> q, out int codigo, out string mal)
        {
            codigo = 200; mal = null; string v;
            switch (orden)
            {
                case "api/perfil/poner":
                {
                    RocolaOsPerfil p = q.TryGetValue("k", out v) ? RocolaOsPerfiles.De(v) : null;
                    if (p == null) { codigo = 404; mal = "No existe ese perfil."; return true; }
                    IdeasPonPerfil(p, nombre); return true;
                }
                case "api/perfil/guarda":   // cambia lo que mueve un perfil (lo que llega; lo demas se queda)
                {
                    RocolaOsPerfil p = q.TryGetValue("k", out v) ? RocolaOsPerfiles.De(v) : null;
                    if (p == null) { codigo = 404; mal = "No existe ese perfil."; return true; }
                    int x;
                    RocolaOsPerfil n = p.Copia();
                    if (q.TryGetValue("ahora", out v) && v == "1") { n = IdeasPerfilAhora(p.K, p.Nombre); }
                    else
                    {
                        if (q.TryGetValue("vol", out v) && int.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out x)) n.Vol = Math.Max(0, Math.Min(100, x));
                        if (q.TryGetValue("mudo", out v)) n.Mudo = v == "1";
                        if (q.TryGetValue("noche", out v)) n.Noche = v == "1";
                        if (q.TryGetValue("npct", out v) && int.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out x)) n.NochePct = Math.Max(NochePctMin, Math.Min(NochePctMax, x));
                        if (q.TryGetValue("billar", out v)) n.Billar = v == "1";
                    }
                    RocolaOsPerfiles.Guarda(n, RocolaOsGuardaDetras);
                    RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + nombre + "»: perfil «" + n.Nombre + "» guardado (volumen " + n.Vol + " %" + (n.Mudo ? ", en silencio" : "") + ", noche " + (n.Noche ? n.NochePct + " %" : "no") + ", billar " + (n.Billar ? "si" : "no") + ")");
                    return true;
                }
                case "api/recorrido/suena":
                {
                    string no = IdeasRecorridoPuede();
                    if (no != null) { codigo = 409; mal = no; return true; }
                    string lado = q.TryGetValue("lado", out v) && v == "der" ? "der" : "izq";
                    string r = ProbarBocinas(lado == "der" ? PruebaModo.Derecha : PruebaModo.Izquierda);
                    if (!r.StartsWith("Sonando", StringComparison.Ordinal)) { codigo = 409; mal = r; return true; }
                    RocolaOsTelefonoIdeas.EmpiezaRecorrido(lado);
                    RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + nombre + "»: recorrido de bocinas, ruido por " + (lado == "der" ? "la derecha" : "la izquierda"));
                    return true;
                }
                case "api/recorrido/para":
                    RocolaOsTelefonoIdeas.ParaRecorrido(this);
                    return true;
                case "api/recorrido/guarda":
                {
                    string zonas = q.TryGetValue("z", out v) ? v : "";
                    int n = RocolaOsTelefonoIdeas.GuardaRecorrido(nombre, zonas);
                    if (n <= 0) { codigo = 400; mal = "No hay nada que guardar: marca como se oye al menos una zona."; return true; }
                    RocolaOsTelefonoIdeas.ParaRecorrido(this);
                    return true;
                }
            }
            return false;
        }
    }

    // ====================================================================================================================================
    // LOS PERFILES DE LA NOCHE (rocola_perfiles_noche.txt: «perfil|k|nombre|vol|mudo|noche|npct|billar» y «ultimo|k»)
    internal sealed class RocolaOsPerfil
    {
        internal string K = "", Nombre = "";
        internal int Vol = 80, NochePct = 80;     // vol: 0 a 100 (el mismo porcentaje del volumen del telefono)
        internal bool Mudo, Noche, Billar = true;
        internal RocolaOsPerfil Copia() { return (RocolaOsPerfil)MemberwiseClone(); }
    }
    internal static class RocolaOsPerfiles
    {
        internal const string Archivo = "rocola_perfiles_noche.txt";
        private static readonly object cj = new object();
        private static List<RocolaOsPerfil> lista; private static string ultimo = "";
        private static readonly RocolaOsNoPisa lectura = new RocolaOsNoPisa(RocolaOsTelefono.Nombre);   // (la 65, K-1)
        private static RocolaOsPerfil[] DeFabrica()
        {
            return new[]
            {
                new RocolaOsPerfil { K = "entre", Nombre = "Entre semana", Vol = 80, Noche = true, NochePct = 80, Billar = true },
                new RocolaOsPerfil { K = "finde", Nombre = "Viernes y sábado", Vol = 85, Noche = true, NochePct = 85, Billar = true },
                new RocolaOsPerfil { K = "evento", Nombre = "Evento", Vol = 90, Noche = false, NochePct = 90, Billar = true },
                new RocolaOsPerfil { K = "limpieza", Nombre = "Limpieza", Vol = 0, Mudo = true, Noche = false, NochePct = 80, Billar = true },
            };
        }
        // cambia: se va a cambiar uno. (la 65, K-1) si los de antes no se habian podido leer, se leen ahora mismo; si siguen sin leerse, se apartan y no se pisan
        // (con una lectura fallida quedaban los de fabrica, y al cambiar uno se perdian los otros tres que habia puesto el dueno)
        private static void Carga(bool cambia = false)
        {
            if (!lectura.Toca(lista != null, cambia)) return;
            List<RocolaOsPerfil> l = new List<RocolaOsPerfil>(DeFabrica());
            try
            {
                string ruta = RocolaOs.Datos(Archivo);
                string[] ls = lectura.Lee(ruta);
                if (cambia && lectura.Mala) { ls = lectura.Lee(ruta); lectura.Aparta(ruta, true); }
                if (ls.Length > 0)
                    foreach (string linea in ls)
                    {
                        string[] c = linea.Split('|');
                        if (c.Length >= 2 && c[0] == "ultimo") { ultimo = c[1]; continue; }
                        if (c.Length < 8 || c[0] != "perfil") continue;
                        RocolaOsPerfil p = l.Find(x => x.K == c[1]); if (p == null) continue;   // (solo los cuatro: un nombre mas no se agrega)
                        int v, n;
                        if (int.TryParse(c[3], NumberStyles.None, CultureInfo.InvariantCulture, out v)) p.Vol = Math.Max(0, Math.Min(100, v));
                        p.Mudo = c[4] == "1"; p.Noche = c[5] == "1";
                        if (int.TryParse(c[6], NumberStyles.None, CultureInfo.InvariantCulture, out n)) p.NochePct = Math.Max(Form1.NochePctMin, Math.Min(Form1.NochePctMax, n));
                        p.Billar = c[7] == "1";
                    }
            }
            catch { }
            lista = l;
        }
        internal static List<RocolaOsPerfil> Todos() { lock (cj) { Carga(); List<RocolaOsPerfil> r = new List<RocolaOsPerfil>(); foreach (RocolaOsPerfil p in lista) r.Add(p.Copia()); return r; } }
        internal static RocolaOsPerfil De(string k) { lock (cj) { Carga(); RocolaOsPerfil p = lista.Find(x => x.K == k); return p == null ? null : p.Copia(); } }
        internal static void Guarda(RocolaOsPerfil n, Action<Action> cola = null) { lock (cj) { Carga(true); int i = lista.FindIndex(x => x.K == n.K); if (i >= 0) lista[i] = n.Copia(); Escribe(cola); } }
        internal static void Ultimo(string k, Action<Action> cola = null) { lock (cj) { Carga(true); ultimo = k; Escribe(cola); } }
        private static void Escribe(Action<Action> cola)
        {
            try
            {
                StringBuilder sb = new StringBuilder("# los perfiles de la noche del telefono (volumen 0-100, silencio, modo noche, su porcentaje, modo billar)\n");
                foreach (RocolaOsPerfil p in lista)
                    sb.Append("perfil|").Append(p.K).Append('|').Append(p.Nombre).Append('|').Append(p.Vol).Append('|').Append(p.Mudo ? 1 : 0).Append('|').Append(p.Noche ? 1 : 0).Append('|').Append(p.NochePct).Append('|').Append(p.Billar ? 1 : 0).Append('\n');
                sb.Append("ultimo|").Append(ultimo).Append('\n');
                string ruta = RocolaOs.Datos(Archivo), texto = sb.ToString();
                RocolaOsEscribeDetras.Guarda(cola, ruta, () => RocolaOsTelefonoIdeas.EscribeAtomico(ruta, texto),
                    ex => RocolaOs.Falla(RocolaOsTelefono.Nombre, "guardar los perfiles de la noche", ex));
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "guardar los perfiles de la noche", ex); }
        }
    }

    // ====================================================================================================================================
    // EL DIARIO DE LA NOCHE (rocola_diario_noche.txt: «N|AAAA-MM-DD|sonaron|monedas|devueltas|cortes|h0,h1,...,h23», 30 noches; desde la 55, B3, seis
    // campos mas al final: «|pausa_ms|memoria_mb|faltan|estimadas|suma_decimas|peor_decimas»)
    // (la 55, B3) EL RESUMEN DIARIO DE SALUD, para ver noche tras noche si la rocola va mejor (sobre todo el volumen parejo): ademas de los cortes del
    // sonido (que ya contaba), la PAUSA MAS LARGA de la limpieza de memoria de .NET que se alcanzo a ver (RocolaOsMemoria, la foto de cada 15 s), la
    // MEMORIA MAXIMA (la de trabajo, RSS, de esas mismas fotos), cuantas FALTAN POR MEDIR (lo ultimo que dijo el repaso, mirado cada minuto) y cuantas
    // sonaron enteras CON LA GANANCIA ESTIMADA (sin medir: Spotify la primera vez y los MP3 aun sin medida) y QUE TAN BAJAS SALIERON (su sonoridad de
    // salida menos el objetivo, en decimas de dB: la suma, para el promedio, y la mas baja; lo mide la salud de la salida nueva). AUTOMATICO: solo
    // cuenta; no cambia lo que se ve ni lo que se oye (la pagina del telefono no los dibuja todavia: van en el archivo, en el JSON y en lo que se saca
    // a la memoria USB). La salud de un rato sin noche (la rocola prendida sin que suene nada) espera aparte y entra a la noche cuando esta se crea
    // (asi no aparecen noches vacias en el telefono). -1: no se supo (las noches de antes de la 55, o sin la foto de la memoria).
    internal static class RocolaOsDiarioNoche
    {
        internal const string Archivo = "rocola_diario_noche.txt";
        internal sealed class Noche
        {
            internal string Dia = ""; internal int Sonaron, Monedas, Devueltas, Cortes; internal int[] Horas = new int[24];
            internal int DesdeTel;   /* (la 55, TF) las que puso el telefono: aparte de las monedas */ internal int PausaMs = -1, MemoriaMb = -1, Faltan = -1, Estimadas, EstimadasPeorDec; internal long EstimadasSumaDec;   // (la 55, B3)
            internal int TempMaxDec = -1;   // (la 55, B24) la temperatura mas alta de la noche (decimas de grado; -1: no se supo)
            internal Noche Copia() { Noche n = (Noche)MemberwiseClone(); n.Horas = (int[])Horas.Clone(); return n; }
        }
        private static readonly object cj = new object();
        private static readonly List<Noche> noches = new List<Noche>();
        private static bool cargado, sucio; private static long guardadoMs = Environment.TickCount64;
        private static readonly RocolaOsNoPisa lectura = new RocolaOsNoPisa(RocolaOsTelefono.Nombre);   // (la 65, K-1)
        private static readonly Queue<long> cortesRecientes = new Queue<long>();
        private static Noche pendiente;   // (la 55, B3) la salud de una noche que aun no existe (fuera de la lista)
        internal static string CarpetaPrueba;   // (solo pruebas) en vez de la carpeta de datos
        private static string RutaArchivo { get { return CarpetaPrueba != null ? Path.Combine(CarpetaPrueba, Archivo) : RocolaOs.Datos(Archivo); } }

        internal static void Carga()
        {
            lock (cj)
            {
                if (!lectura.Toca(cargado)) return; cargado = true;
                // (la 65, K-1) lo contado mientras no se podia leer se junta con lo de antes: antes las 30 noches se borraban con lo siguiente que se guardara
                List<Noche> vivas = noches.Count > 0 ? new List<Noche>(noches) : null; noches.Clear();
                try
                {
                    string[] ls = lectura.Lee(RutaArchivo);
                    if (ls.Length > 0)
                        foreach (string linea in ls)
                        {
                            string[] c = linea.Split('|'); int a, b, d, e;
                            if (c.Length < 7 || c[0] != "N") continue;
                            Noche n = new Noche { Dia = c[1] };
                            if (!int.TryParse(c[2], NumberStyles.None, CultureInfo.InvariantCulture, out a) || !int.TryParse(c[3], NumberStyles.None, CultureInfo.InvariantCulture, out b)
                                || !int.TryParse(c[4], NumberStyles.None, CultureInfo.InvariantCulture, out d) || !int.TryParse(c[5], NumberStyles.None, CultureInfo.InvariantCulture, out e)) continue;
                            n.Sonaron = a; n.Monedas = b; n.Devueltas = d; n.Cortes = e;
                            string[] h = c[6].Split(','); for (int i = 0; i < 24 && i < h.Length; i++) { int x; if (int.TryParse(h[i], NumberStyles.None, CultureInfo.InvariantCulture, out x)) n.Horas[i] = x; }
                            if (c.Length >= 13)   // (la 55, B3) la salud; un campo que no se lee se queda como «no se supo»
                            {
                                n.PausaMs = Num(c[7], -1); n.MemoriaMb = Num(c[8], -1); n.Faltan = Num(c[9], -1);
                                n.Estimadas = Math.Max(0, Num(c[10], 0)); n.EstimadasPeorDec = Num(c[12], 0);
                                long sd; n.EstimadasSumaDec = long.TryParse(c[11], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out sd) ? sd : 0;
                                if (n.Estimadas == 0) { n.EstimadasSumaDec = 0; n.EstimadasPeorDec = 0; }
                            }
                            if (c.Length >= 14) n.DesdeTel = Math.Max(0, Num(c[13], 0));   // (la 55, TF)
                            if (c.Length >= 15) n.TempMaxDec = Math.Max(-1, Num(c[14], -1));   // (la 55, B24)
                            noches.Add(n);
                        }
                }
                catch { }
                if (vivas == null) return;
                foreach (Noche v in vivas)
                {
                    Noche n = noches.Find(x => x.Dia == v.Dia);
                    if (n == null) { noches.Add(v); continue; }
                    n.Sonaron += v.Sonaron; n.Monedas += v.Monedas; n.Devueltas += v.Devueltas; n.Cortes += v.Cortes; n.DesdeTel += v.DesdeTel;
                    for (int i = 0; i < 24; i++) n.Horas[i] += v.Horas[i];
                    Junta(n, v);
                }
                noches.Sort((a, b) => string.CompareOrdinal(a.Dia, b.Dia));
                while (noches.Count > 30) noches.RemoveAt(0);
            }
        }
        // la noche de ahora (se crea); null con el reloj mal puesto (no se pisa lo guardado)
        private static Noche Hoy(DateTime t, bool crea)
        {
            if (t.Year < 2026) return null;
            string dia = AtraccionSemanaDatos.ClaveDia(t);
            Noche n = null;   // (la 55, B12) sin la funcion anonima de Find (armaba un cierre en cada llamada)
            for (int i = 0; i < noches.Count; i++) if (noches[i].Dia == dia) { n = noches[i]; break; }
            if (n == null && crea)
            {
                n = new Noche { Dia = dia };
                // la primera cancion de una noche sin diario: lo que XP ya llevaba contado hoy (rocola_noche.txt) entra como punto de partida de «sonaron»
                try
                {
                    string xp = Path.Combine(CarpetaPrueba ?? Form1.CarpetaDatos, "rocola_noche.txt");
                    if (File.Exists(xp) && noches.Count == 0 && !lectura.Mala)
                    {
                        string[] ls = File.ReadAllLines(xp); int suma = 0; bool esHoy = false;
                        foreach (string l in ls)
                        {
                            if (l.StartsWith("noche=", StringComparison.Ordinal)) { esHoy = l.Substring(6).Trim() == dia; continue; }
                            int bar = l.IndexOf('|'); int v;
                            if (esHoy && bar > 0 && int.TryParse(l.Substring(0, bar), NumberStyles.None, CultureInfo.InvariantCulture, out v)) suma += Math.Min(v, 1000);
                        }
                        if (esHoy && suma > 0) n.Sonaron = Math.Max(0, suma - 1);   // (la que acaba de empezar se cuenta aparte)
                    }
                }
                catch { }
                if (pendiente != null) { if (pendiente.Dia == dia) Junta(n, pendiente); pendiente = null; }   // (la 55, B3)
                noches.Add(n);
                noches.Sort((a, b) => string.CompareOrdinal(a.Dia, b.Dia));
                while (noches.Count > 30) noches.RemoveAt(0);
            }
            return n;
        }
        internal static void Sono(DateTime t) { Carga(); lock (cj) { Noche n = Hoy(t, true); if (n == null) return; n.Sonaron++; n.Horas[t.Hour]++; sucio = true; } }
        internal static void Moneda(int monedas) { Carga(); lock (cj) { Noche n = Hoy(DateTime.Now, true); if (n == null) return; n.Monedas += Math.Max(1, monedas); sucio = true; } }
        internal static void DesdeTelefono() { Carga(); lock (cj) { Noche n = Hoy(DateTime.Now, true); if (n == null) return; n.DesdeTel++; sucio = true; } }   // (la 55, TF) una puesta desde el telefono (credito creado y gastado al instante): no es una moneda
        internal static void Devuelta() { Carga(); lock (cj) { Noche n = Hoy(DateTime.Now, true); if (n == null) return; n.Devueltas++; sucio = true; } }
        // (la 59, ERRORES-59 punto 27) «Deshacer» un quitar desde el telefono toma otra vez el credito devuelto: esa devuelta ya no cuenta (nunca baja de 0)
        internal static void DevueltaDeshecha() { Carga(); lock (cj) { Noche n = Hoy(DateTime.Now, false); if (n == null || n.Devueltas <= 0) return; n.Devueltas--; sucio = true; } }
        internal static void Cortes(int k)
        {
            Carga();
            lock (cj)
            {
                long t = Environment.TickCount64;
                for (int i = 0; i < k && i < 50; i++) cortesRecientes.Enqueue(t);
                Noche n = Hoy(DateTime.Now, true); if (n == null) return; n.Cortes += k; sucio = true;
            }
        }
        internal static int CortesRecientes(int minutos)
        {
            lock (cj) { long t = Environment.TickCount64; while (cortesRecientes.Count > 0 && t - cortesRecientes.Peek() > minutos * 60000L) cortesRecientes.Dequeue(); return cortesRecientes.Count; }
        }

        // ---------------------------------------------------------------- (la 55, B3) la salud del dia
        private static int Num(string s, int porDefecto) { int x; return int.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out x) ? x : porDefecto; }
        // lo de 'b' entra en 'a' (la pausa y la memoria, la mayor; lo que falta por medir, lo de 'b' si se supo; las estimadas se suman); true si algo cambio
        private static bool Junta(Noche a, Noche b)
        {
            bool c = false;
            if (b.PausaMs > a.PausaMs) { a.PausaMs = b.PausaMs; c = true; }
            if (b.MemoriaMb > a.MemoriaMb) { a.MemoriaMb = b.MemoriaMb; c = true; }
            if (b.Faltan >= 0 && b.Faltan != a.Faltan) { a.Faltan = b.Faltan; c = true; }
            if (b.TempMaxDec > a.TempMaxDec) { a.TempMaxDec = b.TempMaxDec; c = true; }   // (la 55, B24)
            if (b.Estimadas > 0)
            {
                a.EstimadasPeorDec = a.Estimadas > 0 ? Math.Min(a.EstimadasPeorDec, b.EstimadasPeorDec) : b.EstimadasPeorDec;
                a.Estimadas += b.Estimadas; a.EstimadasSumaDec += b.EstimadasSumaDec; c = true;
            }
            return c;
        }
        // lo que se vio de la salud a la hora 't' (pausaMs y memoriaMb: -1 si no se vio nada nuevo; faltan: -1 si no se supo; estimadasDb: cuanto
        // salio cada estimada respecto al objetivo, en dB, o null). Va a la noche de 't' si ya existe; si no, espera aparte hasta que se cree (Hoy).
        internal static void ApuntaSalud(DateTime t, long pausaMs, int memoriaMb, int faltan, List<double> estimadasDb)
        {
            Noche b = new Noche { PausaMs = pausaMs < 0 ? -1 : (int)Math.Min(int.MaxValue, pausaMs), MemoriaMb = memoriaMb < 0 ? -1 : memoriaMb, Faltan = faltan < 0 ? -1 : faltan };
            if (estimadasDb != null)
                foreach (double x in estimadasDb)
                {
                    if (double.IsNaN(x) || double.IsInfinity(x)) continue;
                    int d = (int)Math.Round(Math.Max(-999.9, Math.Min(999.9, x)) * 10.0, MidpointRounding.AwayFromZero);
                    b.EstimadasPeorDec = b.Estimadas == 0 ? d : Math.Min(b.EstimadasPeorDec, d);
                    b.Estimadas++; b.EstimadasSumaDec += d;
                }
            Carga();
            lock (cj)
            {
                if (t.Year < 2026) return;
                string dia = AtraccionSemanaDatos.ClaveDia(t);
                Noche n = Hoy(t, false);
                if (n != null) { if (Junta(n, b)) sucio = true; return; }
                if (pendiente == null || pendiente.Dia != dia) pendiente = new Noche { Dia = dia };
                Junta(pendiente, b);
            }
        }
        // (la 55, B24) una lectura de la temperatura (decimas de grado): si es la mas alta, a la noche de 't' (o a la que espera a que se cree, como la salud)
        internal static void ApuntaTemperatura(DateTime t, int decimas)
        {
            if (decimas < 0) return;
            Carga();
            lock (cj)
            {
                if (t.Year < 2026) return;
                Noche b = new Noche { TempMaxDec = decimas };
                Noche n = Hoy(t, false);
                if (n != null) { if (Junta(n, b)) sucio = true; return; }
                string dia = AtraccionSemanaDatos.ClaveDia(t);
                if (pendiente == null || pendiente.Dia != dia) pendiente = new Noche { Dia = dia };
                Junta(pendiente, b);
            }
        }
        // EL LATIDO DE LA SALUD (cada segundo, en el hilo de la pantalla, desde RocolaOsIdeasLate): lee lo que otros ya midieron, sin medir nada aqui.
        // Lo de la memoria lo deja la foto de su hilo (cada 15 s); lo que falta por medir se mira cada minuto (toma un cerrojo del repaso un instante);
        // las estimadas, solo las que se anotaron desde la vez anterior (la lista se copia solo cuando hay una nueva: una vez por cancion). Sin nada nuevo
        // no hace nada (ni reserva memoria): la memoria solo se pasa si cambio o empezo otra noche.
        private static long estimadasVistas, faltanMs = long.MinValue / 2;
        private static DateTime ultimaNoche; private static int ultimaMemoria = -1;
        internal static void Salud(DateTime t)
        {
            long pausaMs = -1; int memoria = -1, faltan = -1; List<double> est = null;
            try
            {
                long tk = RocolaOsMemoria.TomaPausaNocheTicks();
                if (tk >= 0) pausaMs = (tk + TimeSpan.TicksPerMillisecond / 2) / TimeSpan.TicksPerMillisecond;
                RocolaOsMemoria.Foto f = RocolaOsMemoria.Ultima;
                if (f != null && f.RssKb > 0) memoria = (int)Math.Min(int.MaxValue, (f.RssKb + 512) / 1024);
                DateTime noche = t.AddHours(-8).Date;
                bool otraNoche = noche != ultimaNoche; ultimaNoche = noche;
                if (memoria == ultimaMemoria && !otraNoche) memoria = -1; else ultimaMemoria = memoria;
                long ahora = Environment.TickCount64;
                if (ahora - faltanMs >= 60000) { faltanMs = ahora; faltan = RocolaOsMedidaTrabajo.FaltanPorMedir; }
                long a = SalidaNueva.Anotadas;
                if (a > estimadasVistas)
                {
                    foreach (SalidaNueva.SalidaDeCancion s in SalidaNueva.SalidasRecientes)
                        if (s.Numero > estimadasVistas && s.Numero <= a && s.Tipo == 'e') (est ??= new List<double>()).Add(s.Lufs - s.T);
                    estimadasVistas = a;
                }
            }
            catch { }
            if (pausaMs < 0 && memoria < 0 && faltan < 0 && est == null) return;
            ApuntaSalud(t, pausaMs, memoria, faltan, est);
        }
        // (solo pruebas) el diario como recien abierto, en 'carpeta' (null: la de datos)
        internal static void ReiniciaParaPrueba(string carpeta)
        {
            lock (cj) { CarpetaPrueba = carpeta; noches.Clear(); cargado = false; lectura.Reinicia(); sucio = false; pendiente = null; cortesRecientes.Clear(); guardadoMs = Environment.TickCount64; }
            Volatile.Write(ref sp, null); spMs = long.MinValue / 2;
            estimadasVistas = SalidaNueva.Anotadas; faltanMs = long.MinValue / 2; ultimaNoche = default(DateTime); ultimaMemoria = -1;
        }
                // como mucho una escritura por minuto (y al cerrar); atomica
        // con la cola de la rocola la escritura va detras; sin ella (al cerrar) se escribe aqui mismo, como siempre
        internal static void Guarda(bool ya, Action<Action> cola = null)
        {
            string texto;
            lock (cj)
            {
                if (!sucio || (!ya && Environment.TickCount64 - guardadoMs < 60000)) return;
                if (lectura.Mala) { Carga(); if (!lectura.Aparta(RutaArchivo)) return; }   // (la 65, K-1: sin haber leido las noches de antes no se guarda encima)
                StringBuilder sb = new StringBuilder("# el diario de la noche (la noche cambia a las 8 de la manana): N|dia|sonaron|monedas|devueltas|cortes|canciones por hora de 0 a 23"
                    + "|la pausa mas larga de la limpieza de memoria (ms)|la memoria maxima (MB)|las que faltaban por medir|las que sonaron con la ganancia estimada|la suma y la mas baja"
                    + " de lo que salieron respecto al objetivo (decimas de dB); -1: no se supo; detras, si las hubo: las que puso el telefono y la temperatura mas alta (decimas de grado)\n");
                foreach (Noche n in noches)
                {
                    sb.Append("N|").Append(n.Dia).Append('|').Append(n.Sonaron).Append('|').Append(n.Monedas).Append('|').Append(n.Devueltas).Append('|').Append(n.Cortes).Append('|').Append(string.Join(",", n.Horas));
                    foreach (long v in new long[] { n.PausaMs, n.MemoriaMb, n.Faltan, n.Estimadas, n.EstimadasSumaDec, n.EstimadasPeorDec }) sb.Append('|').Append(v.ToString(CultureInfo.InvariantCulture));
                    if (n.DesdeTel > 0 || n.TempMaxDec >= 0) sb.Append('|').Append(n.DesdeTel.ToString(CultureInfo.InvariantCulture));   // (la 55, TF) solo si hubo (o va la temperatura detras); sin ellas el archivo sale como antes
                    if (n.TempMaxDec >= 0) sb.Append('|').Append(n.TempMaxDec.ToString(CultureInfo.InvariantCulture));   // (la 55, B24) al final: la version de antes no lo lee
                    sb.Append('\n');
                }
                texto = sb.ToString(); sucio = false; guardadoMs = Environment.TickCount64;
            }
            string ruta = RutaArchivo;
            RocolaOsEscribeDetras.Guarda(ya ? null : cola, ruta, () => RocolaOsTelefonoIdeas.EscribeAtomico(ruta, texto),
                ex => { lock (cj) sucio = true; RocolaOs.Falla(RocolaOsTelefono.Nombre, "guardar el diario de la noche", ex); });
        }
        // lo del diario de Spotify de un dia: pedidas, enteras, devueltas (rocola_spotify_dias.txt, se lee cada minuto)
        // (la 59, rend-pantalla-1) la primera vez se lee aqui; despues, en otro hilo y mientras tanto vale lo de antes
        private static long spMs = long.MinValue / 2; private static Dictionary<string, int[]> sp;
        private static int[] Spotify(string dia)
        {
            long t = Environment.TickCount64;
            Dictionary<string, int[]> tabla = Volatile.Read(ref sp);
            if (tabla == null) { spMs = t; Volatile.Write(ref sp, tabla = LeeSpotify(RocolaOsSpotifyDiario.Ruta)); }
            else if (t - spMs >= 60000)
            {
                spMs = t; string ruta = RocolaOsSpotifyDiario.Ruta;
                RocolaOs.Hilo("diario:spotify", () => Volatile.Write(ref sp, LeeSpotify(ruta)));
            }
            int[] r; return tabla.TryGetValue(dia, out r) ? r : null;
        }
        private static Dictionary<string, int[]> LeeSpotify(string ruta)
        {
            Dictionary<string, int[]> m = new Dictionary<string, int[]>();
            try
            {
                if (File.Exists(ruta))
                    foreach (string l in File.ReadAllLines(ruta))
                    {
                        if (l.StartsWith("#", StringComparison.Ordinal)) continue;
                        string[] c = l.Split('\t'); int a, e, d;
                        if (c.Length < 5 || !int.TryParse(c[1], NumberStyles.None, CultureInfo.InvariantCulture, out a) || !int.TryParse(c[2], NumberStyles.None, CultureInfo.InvariantCulture, out e)
                            || !int.TryParse(c[4], NumberStyles.None, CultureInfo.InvariantCulture, out d)) continue;
                        m[c[0]] = new[] { a, e, d };
                    }
            }
            catch { }
            return m;
        }
        internal static void GuardadoEnvejece(long ms) { lock (cj) guardadoMs -= ms; }
        internal static void Json(StringBuilder s)
        {
            List<Noche> l; string hoy;
            Carga(); lock (cj) { l = new List<Noche>(); for (int i = Math.Max(0, noches.Count - 7); i < noches.Count; i++) l.Add(noches[i].Copia()); hoy = DateTime.Now.Year >= 2026 ? AtraccionSemanaDatos.ClaveDia(DateTime.Now) : ""; }
            s.Append("\"diario\":{\"hoy\":").Append(RocolaOsTelefonoServidor.Q(hoy)).Append(",\"noches\":[");
            for (int i = l.Count - 1; i >= 0; i--)   // la mas nueva primero
            {
                Noche n = l[i]; int pico = 0; for (int h = 1; h < 24; h++) if (n.Horas[h] > n.Horas[pico]) pico = h;
                int[] su = Spotify(n.Dia);
                s.Append(i < l.Count - 1 ? "," : "").Append("{\"dia\":").Append(RocolaOsTelefonoServidor.Q(n.Dia)).Append(",\"sonaron\":").Append(n.Sonaron).Append(",\"monedas\":").Append(n.Monedas)
                    .Append(",\"devueltas\":").Append(n.Devueltas).Append(",\"cortes\":").Append(n.Cortes).Append(",\"pico\":").Append(n.Horas[pico] > 0 ? pico : -1).Append(",\"horas\":[").Append(string.Join(",", n.Horas)).Append(']');
                if (su != null) s.Append(",\"spotify\":{\"pedidas\":").Append(su[0]).Append(",\"enteras\":").Append(su[1]).Append(",\"devueltas\":").Append(su[2]).Append('}');
                if (n.DesdeTel > 0) s.Append(",\"desdeTelefono\":").Append(n.DesdeTel);   // (la 55, TF)
                SaludJson(s, n);
                s.Append('}');
            }
            s.Append("]}");
        }
        // (la 55, B3) «"salud":{...}» de una noche (solo lo que se supo): la pausa mas larga en ms, la memoria maxima en MB, las que faltaban por medir y las
        // estimadas con su promedio y la mas baja respecto al objetivo, en dB. Sin nada que decir, nada.
        private static void SaludJson(StringBuilder s, Noche n)
        {
            if (n.PausaMs < 0 && n.MemoriaMb < 0 && n.Faltan < 0 && n.Estimadas == 0 && n.TempMaxDec < 0) return;
            s.Append(",\"salud\":{\"pausa_ms\":").Append(n.PausaMs.ToString(CultureInfo.InvariantCulture)).Append(",\"memoria_mb\":").Append(n.MemoriaMb.ToString(CultureInfo.InvariantCulture))
                .Append(",\"faltan\":").Append(n.Faltan.ToString(CultureInfo.InvariantCulture)).Append(",\"estimadas\":").Append(n.Estimadas.ToString(CultureInfo.InvariantCulture));
            if (n.Estimadas > 0)
                s.Append(",\"estimadas_db\":").Append((n.EstimadasSumaDec / 10.0 / n.Estimadas).ToString("0.0", CultureInfo.InvariantCulture))
                    .Append(",\"estimadas_peor_db\":").Append((n.EstimadasPeorDec / 10.0).ToString("0.0", CultureInfo.InvariantCulture));
            if (n.TempMaxDec >= 0) s.Append(",\"temp_max\":").Append((n.TempMaxDec / 10.0).ToString("0.0", CultureInfo.InvariantCulture));   // (la 55, B24)
            s.Append('}');
        }
        // (pruebas) las noches tal cual
        internal static List<Noche> Noches() { Carga(); lock (cj) { List<Noche> l = new List<Noche>(); foreach (Noche n in noches) l.Add(n.Copia()); return l; } }
        // (pruebas) la salud que espera a que se cree su noche (una copia), o null
        internal static Noche Pendiente() { lock (cj) return pendiente != null ? pendiente.Copia() : null; }
    }

    // ====================================================================================================================================
    // LO DEL SERVIDOR: las portadas de la fila, la subida de canciones y el recorrido de bocinas
    internal sealed class RocolaOsIdeasRespuesta
    {
        internal int Codigo = 200; internal string Tipo = "application/json; charset=utf-8"; internal byte[] Cuerpo = new byte[0]; internal string Extra;
        internal static RocolaOsIdeasRespuesta Json(int codigo, string json) { return new RocolaOsIdeasRespuesta { Codigo = codigo, Cuerpo = new UTF8Encoding(false).GetBytes(json) }; }
    }

    internal static partial class RocolaOsTelefonoIdeas   // (la 57: partial, por RocolaOs.BocinasCelularTelefono.cs)
    {
        internal const string Funcion = "telefono_ideas";
        private const string Nombre = RocolaOsTelefono.Nombre;
        internal const long TopeSubida = 200L << 20, Margen = 1L << 30;
        [DllImport("libc", EntryPoint = "sync")] private static extern void SyncLibc();

        internal static void EscribeAtomico(string ruta, string texto)
        {
            string tmp = ruta + ".tmp";
            byte[] b = new UTF8Encoding(false).GetBytes(texto);
            using (FileStream f = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 4096)) { f.Write(b, 0, b.Length); f.Flush(true); }
            File.Move(tmp, ruta, true);
        }

        // ---------------------------------------------------------------- los avisos fingidos y la memoria
        internal static HashSet<string> AvisosFingidos()
        {
            HashSet<string> h = new HashSet<string>(StringComparer.Ordinal);
            try { string e = Environment.GetEnvironmentVariable("ROCOLA_TELEFONO_AVISO_PRUEBA"); if (!string.IsNullOrEmpty(e)) foreach (string x in e.Split(',')) h.Add(x.Trim()); } catch { }
            return h;
        }
        private static long memMs = long.MinValue / 2; private static string memNivel, memDetalle;
        // lo que dice el vigilante del lanzador (/run/rocola-vigilante.txt); false si no hay
        internal static bool Memoria(out string nivel, out string detalle)
        {
            long t = Environment.TickCount64;
            if (t - memMs >= 5000)
            {
                memMs = t; memNivel = null; memDetalle = "";
                try
                {
                    string ruta = RocolaOs.Run("rocola-vigilante.txt");
                    if (File.Exists(ruta))
                    {
                        string libre = "", total = "", xp = "", niv = "";
                        foreach (string l in File.ReadAllLines(ruta))
                        {
                            int i = l.IndexOf('='); if (i <= 0) continue; string k = l.Substring(0, i), v = l.Substring(i + 1).Trim();
                            if (k == "nivel") niv = v; else if (k == "memoria_libre_mb") libre = v; else if (k == "memoria_total_mb") total = v; else if (k == "rocola_xp_mb") xp = v;
                        }
                        if (niv.Length > 0) { memNivel = niv; memDetalle = libre + " MB libres de " + total + " MB; la rocola usa " + xp + " MB."; }
                    }
                }
                catch { }
            }
            nivel = memNivel; detalle = memDetalle; return nivel != null;
        }

        // ---------------------------------------------------------------- las portadas de la fila
        private static readonly Dictionary<string, object> portadaRutas = new Dictionary<string, object>(StringComparer.Ordinal);
        private static readonly Dictionary<string, byte[]> portadaJpeg = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        private static readonly object cjPortadas = new object();
        // (hilo de la pantalla) cada foto del estado empieza con la tabla de los ids de ahora vacia
        internal static void PortadasNuevas() { lock (cjPortadas) portadaRutas.Clear(); }
        internal static string RegistraPortada(string ruta, object d)
        {
            string id = ((uint)ruta.GetHashCode()).ToString("x8", CultureInfo.InvariantCulture);
            // (GetHashCode de string cambia entre arranques, y no importa: el id vale mientras dure la sesion)
            lock (cjPortadas) { portadaRutas[id] = d; }
            return id;
        }
        // (hilo de la pantalla) el JPEG de un id; null si aun no esta en la memoria
        private static byte[] PortadaDe(string id)
        {
            object d; lock (cjPortadas) { byte[] j; if (portadaJpeg.TryGetValue(id, out j)) return j; if (!portadaRutas.TryGetValue(id, out d)) return null; }
            byte[] nuevo = Form1.IdeasJpegDe(d);
            if (nuevo != null) lock (cjPortadas) { if (portadaJpeg.Count >= 40) portadaJpeg.Clear(); portadaJpeg[id] = nuevo; }
            return nuevo;
        }

        // ---------------------------------------------------------------- las rutas que no son ordenes (conexion del telefono)
        // devuelve null si no es una de las ideas (el servidor sigue con lo suyo)
        internal static RocolaOsIdeasRespuesta Ruta(string metodo, string resto, Dictionary<string, string> q, string nombre, Stream cuerpo, long largo, byte[] inicial)
        {
            try
            {
                if (metodo == "GET" && resto == "api/pantalla.jpg")
                {
                    RocolaOsFotoPantalla.Mira();
                    byte[] j = RocolaOsFotoPantalla.Foto();
                    if (j == null) return new RocolaOsIdeasRespuesta { Codigo = 204, Tipo = "image/jpeg" };
                    return new RocolaOsIdeasRespuesta { Tipo = "image/jpeg", Cuerpo = j };
                }
                if (metodo == "GET" && resto == "api/portada")
                {
                    string id; if (!q.TryGetValue("id", out id) || id.Length == 0 || id.Length > 16) return RocolaOsIdeasRespuesta.Json(404, "{\"error\":\"no\"}");
                    byte[] j = null; Form1 f = RocolaOs.LaRocola;
                    if (f != null)
                        using (ManualResetEventSlim ev = new ManualResetEventSlim(false))
                        {
                            RocolaOs.Encarga(Nombre + ":portada", delegate { try { j = PortadaDe(id); } catch { } finally { try { ev.Set(); } catch (ObjectDisposedException) { } } });
                            ev.Wait(1500);
                        }
                    if (j == null) return RocolaOsIdeasRespuesta.Json(404, "{\"error\":\"aun no\"}");
                    return new RocolaOsIdeasRespuesta { Tipo = "image/jpeg", Cuerpo = j, Extra = "Cache-Control: private, max-age=600\r\n" };
                }
                if (metodo == "GET" && resto == "api/pedir/portada") return RocolaOsTelefonoTapas.Ruta(q);   // (la 57) las portadas de la fila y de buscar en «Pedir música» (RocolaOs.TelefonoTapas.cs)
                if (metodo == "POST" && resto == "api/subir") return Sube(q, nombre, cuerpo, largo, inicial);
                if (metodo == "POST" && resto == "api/bocinas/grabacion") return SubeGrabacion(q, nombre, cuerpo, largo, inicial);   // (la 57) las grabaciones del barrido, desde el celular
            }
            catch (Exception ex) { RocolaOs.Falla(Nombre, "una ruta de las ideas del telefono", ex); return RocolaOsIdeasRespuesta.Json(500, "{\"error\":\"Algo falló en la rocola.\"}"); }
            return null;
        }

        // ---------------------------------------------------------------- 5. subir canciones
        private static volatile string destino, motivoDestino = "Aún no se sabe donde va la música.";
        internal static string Destino { get { return destino; } }
        internal static void PonDestino(string d, string motivo) { destino = d; motivoDestino = motivo; }
        private static int subiendo; private static volatile bool paraTodo;
        private static string subUltimo = ""; private static long subUltimoMs; private static int subCopiadas, subYaEstaban, subFallos; private static long subBytes;
        private static readonly Dictionary<string, long> lotes = new Dictionary<string, long>(StringComparer.Ordinal);
        internal static bool Subiendo { get { return Volatile.Read(ref subiendo) != 0; } }
        private static long TopeLote()
        {
            try { string e = Environment.GetEnvironmentVariable("ROCOLA_TELEFONO_SUBE_TOPE"); long v; if (!string.IsNullOrEmpty(e) && long.TryParse(e, NumberStyles.None, CultureInfo.InvariantCulture, out v) && v > 0) return v; } catch { }
            return TopeSubida;
        }
        private static string MotivoNoSube()
        {
            if (!RocolaOs.Encendida(Funcion)) return "Subir canciones no está activo.";
            if (destino == null) return motivoDestino ?? "La rocola no tiene dónde guardar la música.";
            try { if (File.Exists(RocolaOs.Run("rocola-disco-revisar"))) return RocolaOsMusicaUsb.MotivoSinRevisar; } catch { }
            RocolaOsMusicaCopia c = RocolaOsMusicaCopia.Actual;
            if (c != null && c.Corriendo) return "Hay una copia desde una memoria USB en marcha. Espera a que acabe.";
            return null;
        }
        internal static void JsonSubida(StringBuilder s)
        {
            string no = MotivoNoSube();
            s.Append("\"subida\":{\"puede\":").Append(no == null ? "true" : "false").Append(",\"motivo\":").Append(RocolaOsTelefonoServidor.Q(no ?? "")).Append(",\"subiendo\":").Append(Subiendo ? "true" : "false")
                .Append(",\"tope\":").Append(TopeLote()).Append(",\"ultimo\":").Append(RocolaOsTelefonoServidor.Q(subUltimo)).Append('}');
        }
        private static RocolaOsIdeasRespuesta Sube(Dictionary<string, string> q, string quien, Stream cuerpo, long largo, byte[] inicial)
        {
            string v;
            string no = MotivoNoSube();
            if (no != null) return Error(409, no, cuerpo, largo, inicial);
            string archivo = q.TryGetValue("nombre", out v) ? v : "";
            string artista = q.TryGetValue("artista", out v) ? v.Trim() : "", disco = q.TryGetValue("disco", out v) ? v.Trim() : "";
            string lote = q.TryGetValue("lote", out v) ? v : "";
            // el nombre del archivo, sin carpetas ni cosas raras
            archivo = (archivo ?? "").Replace('\\', '/'); archivo = archivo.Substring(archivo.LastIndexOf('/') + 1);
            string nombreLimpio = RocolaOsMusicaUsb.Sanea(archivo);
            if (archivo.Length == 0 || archivo.StartsWith(".", StringComparison.Ordinal)) return Error(400, "El archivo no tiene un nombre que sirva.", cuerpo, largo, inicial);
            int tipo = RocolaOsMusicaUsb.Tipo(nombreLimpio);
            if (tipo == 0) return Error(415, "Solo se suben canciones (.mp3 y .wav), carátulas (.jpg, .png) y letras (.lrc).", cuerpo, largo, inicial);
            if (artista.Length == 0 || disco.Length == 0) return Error(400, "Falta el artista o el disco.", cuerpo, largo, inicial);
            if (largo <= 0) return Error(400, "El archivo está vacío.", cuerpo, largo, inicial);
            if (largo > TopeLote()) return Error(413, "Ese archivo pasa del tope de " + RocolaOsArchivos.Medida(TopeLote()) + " por subida.", cuerpo, largo, inicial);
            // el tope de la subida (el lote: lo que se sube de una vez)
            long yaLote;
            lock (lotes) { if (lote.Length > 40) lote = lote.Substring(0, 40); lotes.TryGetValue(lote, out yaLote); if (lotes.Count > 16) lotes.Clear(); }
            if (yaLote + largo > TopeLote()) return Error(413, "Esta subida pasaría del tope de " + RocolaOsArchivos.Medida(TopeLote()) + ". Sube el resto en otra tanda.", cuerpo, largo, inicial);
            string dir0 = destino;
            long libre = RocolaOsMusicaUsb.Libre(dir0);
            if (libre >= 0 && libre < largo + RocolaOsMusicaUsb.Margen) return Error(507, "No hay sitio: se deja 1 GB libre de más y quedan " + RocolaOsArchivos.Medida(Math.Max(0, libre)) + ".", cuerpo, largo, inicial);
            if (Interlocked.CompareExchange(ref subiendo, 1, 0) != 0) return Error(409, "Ya hay otra subida en marcha. Espera a que acabe.", cuerpo, largo, inicial);
            string parte = null; bool escrito = false;
            try
            {
                NetworkStream ns = cuerpo as NetworkStream; if (ns != null) ns.ReadTimeout = 20000;
                RocolaOsMusicaUsb.Caminante cam = new RocolaOsMusicaUsb.Caminante(dir0, true);
                string rel = SinPunto(RocolaOsMusicaUsb.Sanea(artista)) + "/" + SinPunto(RocolaOsMusicaUsb.Sanea(disco)), err;
                string dir = cam.Carpeta(rel, out err);
                if (dir == null) return Error(500, err ?? "No se pudo crear la carpeta.", cuerpo, largo, inicial);
                RocolaOsMusicaListado lista = cam.De(dir);
                bool ya; string final = RocolaOsMusicaUsb.NombreLibre(lista.Tam, nombreLimpio, largo, out ya);
                if (final == null) return Error(409, "Ya hay demasiadas con ese nombre.", cuerpo, largo, inicial);
                if (ya)
                {
                    Drena(cuerpo, largo, inicial);
                    subYaEstaban++; ResumeSub("«" + nombreLimpio + "» ya estaba: se saltó.");
                    return RocolaOsIdeasRespuesta.Json(200, "{\"estado\":\"ya\",\"nombre\":" + RocolaOsTelefonoServidor.Q(final) + "}");
                }
                string ruta = Path.Combine(dir, final); parte = ruta + RocolaOsMusicaUsb.Parte;
                RocolaOsMusicaUsb.ApuntaParte(parte);
                long recibidos = 0, trozos = 0; long sinSync = 0, ultimoSync = Environment.TickCount64;
                using (Stream src = new CuerpoLimitado(cuerpo, largo, inicial))
                using (FileStream dst = new FileStream(parte, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1 << 16))
                {
                    byte[] buf = new byte[RocolaOsMusicaUsb.Trozo];
                    while (true)
                    {
                        if (paraTodo) throw new IOException("la rocola se cierra");
                        int n = src.Read(buf, 0, buf.Length);
                        if (n <= 0) break;
                        if ((++trozos & 31) == 0) { long libreAhora = RocolaOsMusicaUsb.Libre(dir0); if (libreAhora >= 0 && libreAhora < RocolaOsMusicaUsb.MargenDurante + n) throw new IOException("No space left on device"); }
                        dst.Write(buf, 0, n); recibidos += n; sinSync += n;
                        if (sinSync >= (64L << 20) || Environment.TickCount64 - ultimoSync >= 5000) { try { dst.Flush(true); SyncLibc(); } catch { } sinSync = 0; ultimoSync = Environment.TickCount64; }
                        Thread.Sleep(1);   // (cediendo: la pantalla y la musica primero)
                    }
                    dst.Flush(true);
                    if (recibidos != largo) throw new IOException("el archivo llegó incompleto (" + recibidos + " de " + largo + " bytes)");
                }
                try { File.Move(parte, ruta, false); }
                catch (IOException) when (File.Exists(ruta)) { try { File.Delete(parte); } catch { } parte = null; RocolaOsMusicaUsb.OlvidaParte(); subYaEstaban++; return RocolaOsIdeasRespuesta.Json(200, "{\"estado\":\"ya\",\"nombre\":" + RocolaOsTelefonoServidor.Q(final) + "}"); }
                parte = null; escrito = true;
                try { SyncLibc(); } catch { }
                RocolaOsMusicaUsb.OlvidaParte();
                lock (lotes) { long x; lotes.TryGetValue(lote, out x); lotes[lote] = x + largo; }
                subBytes += largo; subCopiadas++;
                RocolaOsMusicaCopia.PorEscanear = true;   // la musica nueva entra a la pared cuando la rocola este libre (RocolaOsMusicaLatido)
                ResumeSub("Subida «" + final + "» (" + RocolaOsArchivos.Medida(largo) + ").");
                RocolaOs.Apunta(Nombre, "«" + quien + "» subio «" + final + "» a «" + rel + "» (" + RocolaOsArchivos.Medida(largo) + ")");
                return RocolaOsIdeasRespuesta.Json(200, "{\"estado\":\"ok\",\"nombre\":" + RocolaOsTelefonoServidor.Q(final) + "}");
            }
            catch (Exception ex)
            {
                if (parte != null) { try { File.Delete(parte); } catch { } RocolaOsMusicaUsb.OlvidaParte(); }
                subFallos++;
                string msg = ex.Message.IndexOf("No space", StringComparison.OrdinalIgnoreCase) >= 0 ? "El disco de la música se está llenando: se paró." : "No se pudo subir: " + ex.Message;
                ResumeSub(msg);
                if (!escrito) RocolaOs.Apunta(Nombre, "«" + quien + "»: una subida no acabo (" + ex.GetType().Name + "): " + ex.Message);
                return RocolaOsIdeasRespuesta.Json(507, "{\"error\":" + RocolaOsTelefonoServidor.Q(msg) + "}");
            }
            finally { Volatile.Write(ref subiendo, 0); }
        }
        // una carpeta que empieza por punto seria oculta (y «..» no puede salir de Sanea, pero por si acaso): se le pone un guion bajo
        private static string SinPunto(string n) { return n.StartsWith(".", StringComparison.Ordinal) ? "_" + n : n; }
        private static void ResumeSub(string t) { subUltimo = t; subUltimoMs = Environment.TickCount64; }
        // un error ANTES de empezar a escribir: el cuerpo se tira (hasta un tope) para que el telefono reciba la respuesta
        private static RocolaOsIdeasRespuesta Error(int codigo, string mensaje, Stream cuerpo, long largo, byte[] inicial)
        {
            Drena(cuerpo, Math.Min(largo, 4L << 20), inicial);
            return RocolaOsIdeasRespuesta.Json(codigo, "{\"error\":" + RocolaOsTelefonoServidor.Q(mensaje) + "}");
        }
        private static void Drena(Stream cuerpo, long largo, byte[] inicial)
        {
            try
            {
                if (cuerpo == null) return;
                using (Stream s = new CuerpoLimitado(cuerpo, largo, inicial)) { byte[] b = new byte[16384]; while (s.Read(b, 0, b.Length) > 0) { } }
            }
            catch { }
        }
        // lo que queda del cuerpo de una peticion: primero lo que ya se habia leido junto a la cabecera, luego la conexion, hasta `largo` bytes
        private sealed class CuerpoLimitado : Stream
        {
            private readonly Stream s; private long falta; private byte[] ini; private int pos;
            internal CuerpoLimitado(Stream s, long largo, byte[] inicial) { this.s = s; falta = largo; ini = inicial; if (ini != null && ini.Length > largo) { byte[] r = new byte[largo]; Array.Copy(ini, r, largo); ini = r; } }
            public override int Read(byte[] b, int o, int n)
            {
                if (falta <= 0) return 0;
                int k;
                if (ini != null && pos < ini.Length) { k = Math.Min(n, ini.Length - pos); Array.Copy(ini, pos, b, o, k); pos += k; }
                else k = s.Read(b, o, (int)Math.Min(n, falta));
                if (k > 0) falta -= k;
                return k;
            }
            public override bool CanRead { get { return true; } } public override bool CanSeek { get { return false; } } public override bool CanWrite { get { return false; } }
            public override long Length { get { throw new NotSupportedException(); } } public override long Position { get { throw new NotSupportedException(); } set { throw new NotSupportedException(); } }
            public override void Flush() { } public override long Seek(long o, SeekOrigin d) { throw new NotSupportedException(); } public override void SetLength(long v) { throw new NotSupportedException(); }
            public override void Write(byte[] b, int o, int n) { throw new NotSupportedException(); }
        }

        // ---------------------------------------------------------------- 7. el recorrido de bocinas
        private static readonly object cjRecorrido = new object();
        private static long recHastaMs; private static string recLado = "";
        private const long RecorridoMs = 30000;
        internal static string ArchivoRecorrido { get { return RocolaOs.Datos("rocola_bocinas_recorrido.txt"); } }
        internal static bool RecorridoSuena { get { return Interlocked.Read(ref recHastaMs) > Environment.TickCount64; } }
        internal static void EmpiezaRecorrido(string lado) { recLado = lado; recHastaMs = Environment.TickCount64 + RecorridoMs; }
        internal static void ParaRecorrido(Form1 f) { recHastaMs = 0; recLado = ""; try { f.ParaPruebaBocinas(); } catch { } }
        // (hilo de la pantalla, cada segundo) el ruido sigue hasta los 30 s; si empieza algo de musica, se corta
        internal static void LateRecorrido(Form1 f)
        {
            if (recHastaMs == 0) return;
            long t = Environment.TickCount64;
            if (t >= recHastaMs || f.RocolaOsIdeasHaySonido()) { ParaRecorrido(f); return; }
            if (f.EstadoPrueba().Length == 0) { string r = f.ProbarBocinas(recLado == "der" ? Form1.PruebaModo.Derecha : Form1.PruebaModo.Izquierda); if (!r.StartsWith("Sonando", StringComparison.Ordinal)) ParaRecorrido(f); }
        }
        // marcas: «zona~nota|zona~nota» con nota no_se_oye, bajo, bien o fuerte
        internal static int GuardaRecorrido(string quien, string zonas)
        {
            if (string.IsNullOrEmpty(zonas)) return 0;
            string[] cuales = { "no_se_oye", "bajo", "bien", "fuerte" };
            StringBuilder sb = new StringBuilder(); int n = 0;
            string cuando = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            foreach (string par in zonas.Split('|'))
            {
                int i = par.LastIndexOf('~'); if (i <= 0) continue;
                string z = Limpia(par.Substring(0, i)), nota = par.Substring(i + 1).Trim();
                if (z.Length == 0 || Array.IndexOf(cuales, nota) < 0) continue;
                sb.Append(cuando).Append('\t').Append(z).Append('\t').Append(nota).Append('\n'); n++;
                if (n >= 20) break;
            }
            if (n == 0) return 0;
            try
            {
                lock (cjRecorrido)
                {
                    string ruta = ArchivoRecorrido; string viejo = File.Exists(ruta) ? File.ReadAllText(ruta) : "";
                    string[] ls = viejo.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    if (ls.Length > 400) viejo = string.Join("\n", ls, ls.Length - 400, 400) + "\n";
                    EscribeAtomico(ruta, viejo + sb);
                }
                RocolaOs.Apunta(Nombre, "«" + quien + "»: recorrido de bocinas guardado (" + n + " zonas)");
            }
            catch (Exception ex) { RocolaOs.Falla(Nombre, "guardar el recorrido de bocinas", ex); return 0; }
            return n;
        }
        private static string Limpia(string z)
        {
            StringBuilder b = new StringBuilder();
            foreach (char c in (z ?? "").Trim()) { if (c < ' ' || c == '|' || c == '~' || c == '\t') continue; b.Append(c); if (b.Length >= 40) break; }
            return b.ToString().Trim();
        }
        internal static void JsonRecorrido(StringBuilder s, string noPuede)
        {
            long t = Environment.TickCount64; bool suena = recHastaMs != 0 && t < recHastaMs;
            s.Append("\"recorrido\":{\"puede\":").Append(noPuede == null ? "true" : "false").Append(",\"motivo\":").Append(RocolaOsTelefonoServidor.Q(noPuede ?? "")).Append(",\"suena\":").Append(suena ? "true" : "false")
                .Append(",\"lado\":").Append(RocolaOsTelefonoServidor.Q(suena ? recLado : "")).Append(",\"restan\":").Append(suena ? (int)((recHastaMs - t) / 1000) : 0).Append(",\"ultimos\":[");
            try
            {
                // los dos ultimos recorridos (por su fecha y hora)
                string ruta = ArchivoRecorrido;
                if (File.Exists(ruta))
                {
                    string[] ls = File.ReadAllLines(ruta); List<string> cuandos = new List<string>(); Dictionary<string, List<string[]>> por = new Dictionary<string, List<string[]>>();
                    foreach (string l in ls)
                    {
                        string[] c = l.Split('\t'); if (c.Length < 3) continue;
                        List<string[]> g; if (!por.TryGetValue(c[0], out g)) { g = new List<string[]>(); por[c[0]] = g; cuandos.Add(c[0]); }
                        g.Add(c);
                    }
                    int primero = Math.Max(0, cuandos.Count - 2), k = 0;
                    for (int i = cuandos.Count - 1; i >= primero; i--)
                    {
                        s.Append(k++ > 0 ? "," : "").Append("{\"cuando\":").Append(RocolaOsTelefonoServidor.Q(cuandos[i])).Append(",\"zonas\":[");
                        List<string[]> g = por[cuandos[i]];
                        for (int j = 0; j < g.Count; j++) s.Append(j > 0 ? "," : "").Append("{\"z\":").Append(RocolaOsTelefonoServidor.Q(g[j][1])).Append(",\"n\":").Append(RocolaOsTelefonoServidor.Q(g[j][2])).Append('}');
                        s.Append("]}");
                    }
                }
            }
            catch { }
            s.Append("]}");
        }

        // ---------------------------------------------------------------- al cerrar
        internal static void Para(Form1 f) { try { ParaRecorrido(f); } catch { } RocolaOsFotoPantalla.Limpia(); }
        internal static void ParaHilos() { paraTodo = true; }
    }

    public partial class Form1
    {
        // ¿suena algo, hay fila o un video? (el recorrido se corta)
        internal bool RocolaOsIdeasHaySonido() { return nowPlaying != null || videoOn || queue.Count > 0; }
    }

    // ====================================================================================================================================
    // 6. VER LA PANTALLA: la foto chica de lo que ven los clientes. El compositor (Nativo/CompositorPantalla.cs) lee los puntos SOLO cuando se le pide (Pedida) y se los entrega
    // a Entrega, que los reduce y los comprime en un hilo de fondo.
    internal static class RocolaOsFotoPantalla
    {
        internal const int Ancho = 480, Calidad = 55;
        private const long MiranMs = 8000;
        private static long mirada = long.MinValue / 2, ultimaToma = long.MinValue / 2, fotoMs = long.MinValue / 2;
        private static volatile bool pedida; private static int comprimiendo;
        private static byte[] jpg; private static readonly object cj = new object();
        internal static long Tomadas;    // (pruebas) cuantas se han leido de la pantalla
        internal static bool Pedida { get { return pedida; } }
        private static long Cada { get { try { string e = Environment.GetEnvironmentVariable("ROCOLA_TELEFONO_FOTO_CADA_MS"); long v; if (!string.IsNullOrEmpty(e) && long.TryParse(e, NumberStyles.None, CultureInfo.InvariantCulture, out v) && v >= 100) return v; } catch { } return 3000; } }
        internal static void Mira() { Interlocked.Exchange(ref mirada, Environment.TickCount64); }
        // (hilo de la pantalla, cada segundo) ¿hay que pedir una foto? Solo si alguien mira, la rocola esta libre, pasaron 3 s y no hay otra en camino
        internal static void Late(Form1 f)
        {
            long t = Environment.TickCount64;
            if (pedida || Volatile.Read(ref comprimiendo) != 0) return;
            if (t - Interlocked.Read(ref mirada) > MiranMs) return;
            if (t - Interlocked.Read(ref ultimaToma) < Cada) return;
            if (!f.RocolaOsLibre()) return;
            pedida = true;
        }
        // (el compositor, en el hilo de la pantalla) la pantalla entera en un SKBitmap RGBA, fila 0 abajo (como la lee OpenGL); se queda con el
        internal static void Entrega(SKBitmap grande)
        {
            pedida = false;
            Interlocked.Exchange(ref ultimaToma, Environment.TickCount64); Interlocked.Increment(ref Tomadas);
            if (Interlocked.CompareExchange(ref comprimiendo, 1, 0) != 0) { grande.Dispose(); return; }
            try { RocolaOs.Hilo("telefono:foto", () => { try { Comprime(grande); } catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "comprimir la foto de la pantalla", ex); } finally { grande.Dispose(); Volatile.Write(ref comprimiendo, 0); } }); }
            catch { grande.Dispose(); Volatile.Write(ref comprimiendo, 0); }
        }
        private static void Comprime(SKBitmap grande)
        {
            int w = grande.Width, h = grande.Height;
            if (w <= 0 || h <= 0) return;
            int ow = Math.Min(Ancho, w), oh = Math.Max(1, (int)Math.Round(h * (double)ow / w));
            {
                using (SKBitmap chica = new SKBitmap(new SKImageInfo(ow, oh, SKColorType.Rgba8888, SKAlphaType.Opaque)))
                using (SKCanvas c = new SKCanvas(chica))
                using (SKImage im = SKImage.FromBitmap(grande))
                {
                    c.Translate(0, oh); c.Scale(1, -1);   // (OpenGL lee de abajo arriba: se voltea al reducir)
                    c.DrawImage(im, new SKRect(0, 0, w, h), new SKRect(0, 0, ow, oh), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear), null);
                    using (SKImage o = SKImage.FromBitmap(chica)) using (SKData d = o.Encode(SKEncodedImageFormat.Jpeg, Calidad))
                    {
                        byte[] r = d.ToArray();
                        lock (cj) { jpg = r; fotoMs = Environment.TickCount64; }
                    }
                }
            }
        }
        // la ultima foto si es fresca (menos de 12 s)
        internal static byte[] Foto() { lock (cj) { return jpg != null && Environment.TickCount64 - fotoMs < 12000 ? jpg : null; } }
        internal static void Limpia() { lock (cj) jpg = null; pedida = false; }
        internal static void Json(StringBuilder s, bool libre)
        {
            long edad; bool hay; lock (cj) { hay = jpg != null; edad = hay ? Environment.TickCount64 - fotoMs : -1; }
            bool mira = Environment.TickCount64 - Interlocked.Read(ref mirada) <= MiranMs;
            s.Append("\"pantalla\":{\"libre\":").Append(libre ? "true" : "false").Append(",\"hay\":").Append(hay && edad < 12000 ? "true" : "false").Append(",\"edad\":").Append(edad < 0 ? -1 : edad).Append(",\"tomadas\":").Append(Interlocked.Read(ref Tomadas))
                .Append(",\"motivo\":").Append(RocolaOsTelefonoServidor.Q(libre ? "" : "Solo se ve cuando la rocola está libre: sin música, sin fila, sin créditos y sin botones tocados hace unos minutos."))
                .Append(",\"mira\":").Append(mira ? "true" : "false").Append('}');
        }
    }
}
