// ROCOLA OS (ventana unica de ajustes): LA SECCION «SPOTIFY» (la maqueta, S[3]; REDISENO_AJUSTES/PROPUESTA.md). Sale de la hoja Spotify de Ctrl+F4
// (RocolaOs.VentanaSpotify.cs: de ahi se reusan la vista, la fase del vigilante, las cuentas y la memoria) y de tres claves que hoy no tenian mando:
//   Spotify en la rocola  clave «spotify» (la funcion: se decide UNA vez por arranque, vale al REABRIR la rocola). Apagarlo no deja nada a medias: es
//                         lo mismo que la orden «spotify apagar» (escribe spotify=0; al reabrir, lo pagado de Spotify que no sono vuelve como credito).
//   Cambiar por la de Spotify tus canciones que suenan peor   clave «calidad_spotify» (la funcion: vale al REABRIR la rocola).
//   Discos de Spotify en la pared                             clave «pared» (la funcion: vale al REABRIR la rocola).
//   Paginas por letra     clave «pared_paginas» (de 10 a 1000 de 10 en 10; se relee cada 2 s y la pared se rearma sola: vale AL MOMENTO).
// Cuando lo guardado no es lo que esta en marcha, un renglon ambar bajo el interruptor lo dice («Empieza al reabrir la rocola.» / «Se quita al reabrir
// la rocola.»; RocolaOs.UnicaEquipoAviso.cs: no usa el «motivo» del interruptor porque ese lo pone en gris). «Memoria de busquedas»: lo que pesa
// rocola_spotify_cache/ y «Vaciar». La hoja interior «Spotify, con detalle» trae lo demas de la hoja de hoy. NUNCA se ensena una llave ni la cuenta.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace Rocola
{
    public partial class Form1
    {
        private static readonly Color unicaSpotifyVerde = Color.FromArgb(29, 185, 84), unicaSpAzul = Color.FromArgb(150, 190, 255), unicaSpOro = Color.FromArgb(255, 196, 120),
            unicaSpLila = Color.FromArgb(190, 160, 255);

        // la vista de Spotify se arma como mucho cada 0,3 s (la leen muchas filas cada medio segundo)
        private static RocolaOsSpotifyVista unicaSpVista; private static long unicaSpVistaMs;
        private static RocolaOsSpotifyVista UnicaSpVista()
        {
            long ahora = Environment.TickCount64;
            if (unicaSpVista == null || ahora - unicaSpVistaMs > 300 || ahora < unicaSpVistaMs) { unicaSpVista = RocolaOsSpotifyArmaVista(); unicaSpVistaMs = ahora; }
            return unicaSpVista;
        }
        private static string unicaSpMensaje; private static long unicaSpMensajeHasta;

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsUnicaRegistraSpotify()
        {
            UnicaRegistra(new UnicaSeccion
            {
                Id = "spotify", Nombre = "Spotify", Orden = 40, Color = unicaSpotifyVerde,
                Subtitulo = "La música de Spotify en la rocola, con créditos como todo lo demás.",
                Hojas = new[] { "det" },
                Tarjetas = (f, u, p) => f.UnicaSpotifyTarjetas(u),
                Hoja = (f, u, n) => f.UnicaSpotifyHoja(u, n),
            });
            RocolaOsOrdenes.Si("--prueba-unica-spotify", UnicaSpotifyPrueba);
        }

        // (2-12-2026) LA PRUEBA DE LO QUE DICE LA SECCION: rocola-xp --prueba-unica-spotify. Con una vista inventada (la que arma la ventana desde el
        // estado del vigilante y de la API), el renglon de estado no dice «Lista.» si Soloist no puede tocar, el de la API sale solo cuando va mal,
        // y los tiempos de la memoria son los de verdad
        private static int UnicaSpotifyPrueba(string[] a)
        {
            int bien = 0, mal = 0;
            Action<string, bool> si = (q, ok) => { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + q); if (ok) bien++; else mal++; };
            si("motivo: reiniciandose", UnicaSpMotivo("Soloist reiniciandose (vigilante arrancando)") == "Soloist se está reiniciando…");
            si("motivo: sordo sin contestar", UnicaSpMotivo("Soloist conectado pero sin contestar (sordo)") == "Soloist no contesta: se reinicia solo.");
            si("motivo: con sesion y sin tocar", UnicaSpMotivo("Soloist con sesion pero no toca (sordo)") == "Soloist no toca: se reinicia solo.");
            si("motivo: reinicio ya pedido", UnicaSpMotivo("Soloist sordo, con el reinicio pedido") == "Soloist no contesta: ya se pidió reiniciarlo.");
            si("motivo: congelado (N7)", UnicaSpMotivo("Soloist conectado pero se quedo sin contestar (congelado)") == "Soloist no contesta: se reinicia solo.");
            si("motivo: desconocido o nulo, nunca vacio", UnicaSpMotivo("otra cosa").Length > 0 && UnicaSpMotivo(null).Length > 0);
            RocolaOsSpotifyVista v = new RocolaOsSpotifyVista { Encendido = true, Ws = true, Sesion = true, Fase = "corriendo", Dispositivo = "Rocola", Llave = true, Cuenta = true, Api = "bien" };
            unicaSpVista = v; unicaSpVistaMs = Environment.TickCount64;
            UnicaLuz luz; string t1 = UnicaSpEstado1(out luz);
            string motivo; bool puede = RocolaOsSpotify.PuedePedir(out motivo);
            si("estado: con el WebSocket y la sesion, «Lista» solo si PuedePedir (aqui " + puede + ", motivo «" + motivo + "»): dice «" + t1 + "»",
                puede ? t1.StartsWith("Lista.", StringComparison.Ordinal) && luz == UnicaLuz.Bien : !t1.StartsWith("Lista.", StringComparison.Ordinal) && luz == UnicaLuz.Aviso);
            si("api bien: ningun renglon", UnicaSpApiAviso() == null);
            v.Api = "frena"; unicaSpVistaMs = Environment.TickCount64;
            si("api frenada: dice que Spotify frena", (UnicaSpApiAviso() ?? "").Contains("frena"));
            v.Api = "sin_red"; si("api sin red: lo dice", (UnicaSpApiAviso() ?? "").Contains("sin internet"));
            v.Api = "falla"; si("api falla: lo dice", (UnicaSpApiAviso() ?? "").Contains("falla"));
            v.Api = "sin_llave"; v.Llave = false; si("api sin llave de la app: lo dice", (UnicaSpApiAviso() ?? "").Contains("falta la llave"));
            v.Llave = true; si("api sin_llave pero con llave (aun sin preguntar): ningun renglon", UnicaSpApiAviso() == null);
            v.Api = "frena"; v.Encendido = false; si("apagado: ningun renglon", UnicaSpApiAviso() == null);
            string disco = UnicaSpTiempo(RocolaOsSpotifyMemoria.TDisco), art = UnicaSpTiempo(RocolaOsSpotifyCatalogoApi.ParedArtista), bus = UnicaSpTiempo(RocolaOsSpotifyMemoria.TBusqueda);
            si("tiempos: discos " + disco + ", artistas " + art + ", busquedas " + bus + " (los de CaducaHoras)",
                disco == "30 días" && art == "7 días" && bus == (RocolaOsBuscador2.Activa ? "7 días" : "12 h"));   // (2-12-2026, S2) artistas: de 3 a 7 días
            si("tiempos: «Lo mejor de ARTISTA» (canciones de la pared) " + UnicaSpTiempo(RocolaOsSpotifyCatalogoApi.ParedCanciones) + ", discos de un artista " + UnicaSpTiempo(RocolaOsSpotifyCatalogoApi.ParedArtista)
                + " (7 días, como las búsquedas) y «Todos los discos» sigue en 12 h",
                UnicaSpTiempo(RocolaOsSpotifyCatalogoApi.ParedCanciones) == "7 días" && UnicaSpTiempo(RocolaOsSpotifyCatalogoApi.ParedArtista) == "7 días"
                && UnicaSpTiempo(RocolaOsSpotifyCatalogoApi.ParedTodos) == "12 h" && RocolaOsSpotifyMemoria.CaducaHoras(RocolaOsSpotifyCatalogoApi.ParedCanciones) == 168);
            // (2-12-2026, S2) el interruptor «Ocultar las canciones explícitas»: la clave existe, esta apagada de fabrica y la fila lleva su nombre
            si("explícitas: la clave " + RocolaOsSpotifyExplicitas.Clave + " está declarada y de fábrica en 0", RocolaOs.ClaveDe(RocolaOsSpotifyExplicitas.Clave) != null && RocolaOs.ClaveDe(RocolaOsSpotifyExplicitas.Clave).DeFabrica == "0");
            unicaSpVista = null;
            Console.WriteLine((mal == 0 ? "TODO BIEN: " : "FALLAN: ") + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

        // ---------------------------------------------------------------- los dos renglones de estado de la tarjeta de arriba
        // 1) si esta lista (y como se llama la bocina) o QUE falta; 2) la llave de Soloist y cuando caduca
        private static string UnicaSpEstado1(out UnicaLuz luz)
        {
            luz = UnicaLuz.Aviso;
            RocolaOsSpotifyVista v = UnicaSpVista();
            if (!v.Encendido) { luz = UnicaLuz.Ninguna; return "Apagado: la rocola suena solo con tu música."; }
            switch (v.Fase)
            {
                case "sin_llave": return "Falta la llave de Soloist.";
                case "sin_programa": return "Sin el programa de Spotify: falta internet o bajarlo.";
                case "caducado": return "La llave de Soloist caducó: se baja otra.";
                case "bajando": return "Bajando una versión nueva de Soloist…";
            }
            if (RocolaOsSpotifyCatalogoApi.SinRed || RocolaOsRedVigila.SinInternet) return "Sin internet.";
            if (v.Fase == "arrancando" || v.Fase == "esperando") return "Soloist está arrancando…";
            if (!v.Ws) return "Soloist todavía no contesta.";
            if (!v.Sesion) return "Sin sesión: emparéjala desde el celular.";
            // (2-12-2026) «Lista» solo si de verdad puede tocar: con el WebSocket y la sesion dentro, Soloist aun puede estar sordo, sin tocar o
            // reiniciandose (RocolaOsSpotify.PuedePedir, lo mismo que decide si se acepta una pedida de Spotify) y antes decia «Lista.» con luz verde
            string motivo;
            if (!RocolaOsSpotify.PuedePedir(out motivo)) return UnicaSpMotivo(motivo);
            luz = UnicaLuz.Bien;
            string nombre = RocolaOsSpotifyCorta(v.Dispositivo, 28);
            if (nombre.Length == 0 || nombre == "-") { try { nombre = RocolaOs.Ajuste(RocolaOsSpotify.ClaveNombre) ?? "Rocola"; } catch { nombre = "Rocola"; } }
            return "Lista. La bocina se llama «" + nombre + "».";
        }
        // el motivo de PuedePedir (escrito para la bitacora, sin tildes) en el espanol de la ventana
        private static string UnicaSpMotivo(string m)
        {
            if (m == null) return "Soloist no puede tocar ahora.";
            if (m.IndexOf("reiniciandose", StringComparison.Ordinal) >= 0) return "Soloist se está reiniciando…";
            if (m.IndexOf("reinicio pedido", StringComparison.Ordinal) >= 0) return "Soloist no contesta: ya se pidió reiniciarlo.";
            if (m.IndexOf("no toca", StringComparison.Ordinal) >= 0) return "Soloist no toca: se reinicia solo.";
            if (m.IndexOf("sordo", StringComparison.Ordinal) >= 0 || m.IndexOf("congelado", StringComparison.Ordinal) >= 0) return "Soloist no contesta: se reinicia solo.";   // («congelado»: el motivo nuevo del nucleo, N7)
            if (m.IndexOf("sin sesion", StringComparison.Ordinal) >= 0) return "Sin sesión: emparéjala desde el celular.";
            return "Soloist no puede tocar ahora.";
        }
        // (2-12-2026) la consulta de discos y canciones (la API web): un renglon solo cuando NO va bien (si va bien, o aun no se ha preguntado, no sale)
        private static string UnicaSpApiAviso()
        {
            RocolaOsSpotifyVista v = UnicaSpVista();
            if (!v.Encendido) return null;
            switch (v.Api)
            {
                case "frena": return "Búsquedas: Spotify las frena, se prueba más tarde.";
                case "sin_red": return "Búsquedas: sin internet, se prueba sola.";
                case "falla": return "Búsquedas: Spotify falla ahora.";
                case "sin_llave": return v.Llave ? null : "Búsquedas: falta la llave de la app de Spotify.";
                default: return null;
            }
        }
        private static string UnicaSpEstado2(out UnicaLuz luz)
        {
            luz = UnicaLuz.Ninguna;
            RocolaOsSpotifyVista v = UnicaSpVista();
            if (!v.Encendido) return "Mientras esté apagado no se toca tu cuenta ni se pide nada.";
            int dias;
            if (!int.TryParse(v.Dias, NumberStyles.Integer, CultureInfo.InvariantCulture, out dias)) return "Todavía no se sabe cuándo caduca la llave.";
            if (dias < 0) { luz = UnicaLuz.Aviso; return "La llave caducó: se baja otra."; }
            if (dias < 21) { luz = UnicaLuz.Aviso; return "La llave caduca en " + dias + (dias == 1 ? " día" : " días") + ": se busca una nueva."; }
            luz = UnicaLuz.Bien;
            return "La llave caduca en " + dias + " días y se renueva sola.";
        }

        // ---------------------------------------------------------------- la pagina
        private UnicaTarjeta[] UnicaSpotifyTarjetas(UnicaCtx u)
        {
            Form1 f = this;
            Func<string> necesitaSpotify = () => RocolaOs.AjusteSiNo("spotify") ? null : "Necesita Spotify en la rocola.";
            return new[]
            {
                UnicaTarjeta.Nueva("SPOTIFY EN LA ROCOLA", unicaSpotifyVerde, 0,
                    UnicaB.Funcion("Spotify en la rocola", "Apagado, la rocola queda solo con tu música.", "spotify", nuevo: true),
                    UnicaFilas.Texto(() => { UnicaLuz l; return UnicaSpEstado1(out l); }, () => { UnicaLuz l; UnicaSpEstado1(out l); return l; }),
                    UnicaFilas.Texto(() => { UnicaLuz l; return UnicaSpEstado2(out l); }, () => { UnicaLuz l; UnicaSpEstado2(out l); return l; }),
                    UnicaAviso(UnicaSpApiAviso, () => false),
                    UnicaFilas.Botones(UnicaFilas.Boton("Ver detalles…", () => u.Abre("det")))),
                UnicaTarjeta.Nueva("MEMORIA DE BÚSQUEDAS", unicaSpOro, 0,
                    UnicaFilas.Texto(() =>
                    {
                        RocolaOsSpotifyVista v = UnicaSpVista();
                        return v.CacheDisco ? "Lo que Spotify ya contestó: " + RocolaOsSpotifyComa(RocolaOsSpotifyPeso(v.CacheBytes)) + "." : "Sin disco aparte: no se guarda nada en disco.";
                    }),
                    UnicaFilas.Botones(UnicaFilas.Boton("Vaciar", () =>
                    {
                        int n = RocolaOsSpotifyMemoria.Vacia();
                        unicaSpMensaje = n > 0 ? "Vaciada: " + n + (n == 1 ? " archivo." : " archivos.") + " Se vuelve a pedir a Spotify cuando haga falta." : "No había nada que borrar.";
                        unicaSpMensajeHasta = Environment.TickCount64 + 10000; unicaSpVista = null;
                        RocolaOs.Apunta("ventana-unica", "memoria de busquedas de Spotify vaciada: " + n);
                    }, () => { RocolaOsSpotifyVista v = UnicaSpVista(); return !v.CacheDisco || v.CacheArchivos <= 0; })),
                    UnicaAviso(() => unicaSpMensaje != null && Environment.TickCount64 < unicaSpMensajeHasta ? unicaSpMensaje : null, () => true)),
                UnicaTarjeta.Nueva("QUÉ HACE", unicaSpLila, 1,
                    UnicaB.Funcion("Cambiar por la de Spotify tus canciones que suenan peor", "No se nota en pantalla: mismo nombre, portada y crédito.", RocolaOsCalidad.Nombre, necesitaSpotify),
                    UnicaB.Funcion("Discos de Spotify en la pared", "Entre los tuyos, en su mismo orden.", RocolaOsPgFuncion, necesitaSpotify),
                    UnicaB.Funcion("Disco dorado con lo mejor de cada artista", "La primera casilla de la pared de un artista: sus canciones más conocidas según Spotify.", RocolaOsDoradoFuncion, necesitaSpotify),
                    UnicaFilas.Deslizador("Páginas por letra", "Contando tus discos.", RocolaOsPgPaginasMin, RocolaOsPgPaginasTope,
                        () => Math.Max(RocolaOsPgPaginasMin, Math.Min(RocolaOsPgPaginasTope, RocolaOs.AjusteEntero(SpotifyClavePaginas))),
                        v => RocolaOs.PonAjuste(SpotifyClavePaginas, Math.Max(RocolaOsPgPaginasMin, Math.Min(RocolaOsPgPaginasTope, v)).ToString(CultureInfo.InvariantCulture)),
                        v => v.ToString(CultureInfo.InvariantCulture), fabrica: RocolaOsPgPaginasFabrica, clave: SpotifyClavePaginas, paso: 10),
                    // (2-12-2026, S2) valen desde la siguiente busqueda o disco que se abra: lo que ya esta en pantalla no se rehace
                    UnicaB.Os("Ocultar las canciones explícitas de Spotify", "No salen en el buscador ni en los discos de Spotify. Tu música no cambia.", RocolaOsSpotifyExplicitas.Clave, necesitaSpotify, nuevo: true)),
            };
        }

        // lo que vale lo guardado de cada tipo, en la ventana: «12 h», «3 días»
        private static string UnicaSpTiempo(string tipo)
        {
            double h = RocolaOsSpotifyMemoria.CaducaHoras(tipo);
            if (h >= 24 && Math.Abs(h / 24 - Math.Round(h / 24)) < 0.001) { int d = (int)Math.Round(h / 24); return d.ToString(CultureInfo.InvariantCulture) + (d == 1 ? " día" : " días"); }
            return ((int)Math.Round(h)).ToString(CultureInfo.InvariantCulture) + " h";
        }

        // ---------------------------------------------------------------- la hoja interior: todo lo demas de la hoja de hoy
        private UnicaHoja UnicaSpotifyHoja(UnicaCtx u, string nombre)
        {
            if (nombre != "det") return null;
            return new UnicaHoja
            {
                Titulo = "Spotify, con detalle",
                Tarjetas = new[]
                {
                    UnicaTarjeta.Nueva("EL APARATO Y LA CUENTA", unicaSpotifyVerde, 0,
                        UnicaFilas.Texto(() =>
                        {
                            RocolaOsSpotifyVista v = UnicaSpVista();
                            if (!v.Encendido) return "Spotify está apagado (spotify=0).";
                            string ver = v.Version.Length > 0 ? " " + RocolaOsSpotifyCorta(v.Version, 22) : "";
                            return "Soloist" + ver + ": " + RocolaOsSpotifyFase(v.Fase) + ".";
                        }, () => { RocolaOsSpotifyVista v = UnicaSpVista(); return !v.Encendido ? UnicaLuz.Ninguna : v.Fase == "corriendo" ? UnicaLuz.Bien : UnicaLuz.Aviso; }),
                        UnicaFilas.Texto(() =>
                        {
                            RocolaOsSpotifyVista v = UnicaSpVista();
                            int dias; bool hay = int.TryParse(v.Dias, NumberStyles.Integer, CultureInfo.InvariantCulture, out dias);
                            if (!hay) return "Días que le quedan: no se sabe.";
                            return dias < 0 ? "Ya caducó." : "Le quedan " + dias + (dias == 1 ? " día" : " días") + (v.Caduca.Length > 0 ? " (caduca el " + v.Caduca + ")" : "") + (dias < 21 ? ", se busca uno nuevo." : ".");
                        }),
                        UnicaFilas.Texto(() =>
                        {
                            RocolaOsSpotifyVista v = UnicaSpVista();
                            if (!v.Encendido) return "Conectado a la rocola: no. Sesión: no.";
                            return "Conectado a la rocola: " + (v.Ws ? "sí" : "no") + ". Sesión iniciada: " + (v.Sesion ? "sí" : "no: falta emparejarlo desde la app de Spotify") + ".";
                        }, () => { RocolaOsSpotifyVista v = UnicaSpVista(); return !v.Encendido ? UnicaLuz.Ninguna : v.Ws && v.Sesion ? UnicaLuz.Bien : UnicaLuz.Aviso; }),
                        UnicaFilas.Texto(() =>
                        {
                            RocolaOsSpotifyVista v = UnicaSpVista();
                            string bocina = v.Dispositivo.Length > 0 ? "La bocina «" + RocolaOsSpotifyCorta(v.Dispositivo, 24) + "»" + (v.Activa ? " está activa" : " no está activa") : "Sin bocina todavía";
                            string que = v.Reproduce == "playing" ? "tocando" : v.Reproduce == "paused" ? "en pausa" : v.Reproduce == "buffering" ? "cargando" : v.Reproduce == "idle" ? "sin tocar" : v.Reproduce;
                            return bocina + (que.Length > 0 ? "; Soloist está " + que : "") + ".";
                        })),
                    UnicaTarjeta.Nueva("LA CONSULTA DE DISCOS", unicaSpAzul, 1,
                        UnicaFilas.Texto(() =>
                        {
                            RocolaOsSpotifyVista v = UnicaSpVista();
                            return "La consulta de discos y canciones: " + (v.Api == "sin_llave" && v.Llave ? "todavía sin preguntar" : RocolaOsSpotifyApiDice(v)) + ".";
                        }, () => { RocolaOsSpotifyVista v = UnicaSpVista(); return v.Api == "bien" ? UnicaLuz.Bien : v.Api == "-" || v.Api == "sin_llave" ? UnicaLuz.Ninguna : UnicaLuz.Aviso; }),
                        UnicaFilas.Texto(() =>
                        {
                            RocolaOsSpotifyVista v = UnicaSpVista();
                            return "Llave de la app: " + (v.Llave ? "sí" : "no") + ". Tu cuenta: " + (v.Cuenta ? "sí" : "no") + ".";   // (solo si estan: nunca se ensena ninguna)
                        }),
                        UnicaFilas.Texto(() =>
                        {
                            RocolaOsSpotifyVista v = UnicaSpVista();
                            return "Último código: " + (v.UltimoCodigo == "0" ? "-" : v.UltimoCodigo) + ". Peticiones en la última hora: " + v.Peticiones60 + ".";
                        }),
                        UnicaFilas.Texto(() =>
                        {
                            RocolaOsSpotifyVista v = UnicaSpVista();
                            return "Último éxito (UTC): " + v.UltimoExito + ". Último 429 (UTC): " + v.Ultimo429 + ".";
                        }),
                        UnicaFilas.Texto(() =>
                        {
                            string e = RocolaOsSpotify.UltimoError;
                            return "Último fallo: " + (string.IsNullOrEmpty(e) ? "ninguno hoy." : RocolaOsSpotifyCorta(e, 90));
                        })),
                    UnicaTarjeta.Nueva("LO PEDIDO", unicaSpOro, 0,
                        UnicaFilas.Texto(() => RocolaOsSpotify.Cobradas + (RocolaOsSpotify.Cobradas == 1 ? " canción pedida, " : " canciones pedidas, ") + RocolaOsSpotify.Sonadas + (RocolaOsSpotify.Sonadas == 1 ? " sonó entera." : " sonaron enteras.")),
                        UnicaFilas.Texto(() => "Créditos devueltos: " + RocolaOsSpotify.Devueltas + ". En cola: " + RocolaOsSpotify.EnCola + ". Sin crédito: " + RocolaOsSpotify.SinCredito + "."),
                        UnicaFilas.Texto(() => "Soloist tocó algo que la rocola no pidió: " + RocolaOsSpotify.NoPedidas + (RocolaOsSpotify.NoPedidas == 1 ? " vez (no se cobra)." : " veces (no se cobra).")),
                        UnicaFilas.Texto(() => RocolaOsCalidad.DesdeSpotify + (RocolaOsCalidad.DesdeSpotify == 1 ? " de tus canciones sonó desde Spotify por sonar mejor." : " de tus canciones sonaron desde Spotify por sonar mejor."))),
                    UnicaTarjeta.Nueva("LAS ÚLTIMAS DE SPOTIFY", unicaSpotifyVerde, 1,
                        UnicaFilas.Lista(5, () =>
                        {
                            List<string[]> l = new List<string[]>();
                            RocolaOsSpotifyVista v = UnicaSpVista();
                            foreach (string[] w in v.Ultimas)
                            {
                                if (l.Count >= 5) break;
                                string que = w[1] == "acabo" ? "acabó" : w[1] == "DEVUELTA" ? "DEVUELTA" : "NO PEDIDO";
                                string det = RocolaOsSpotifyDetallePantalla(w[3]);
                                int k = det.LastIndexOf(", ", StringComparison.Ordinal);
                                string der = w[1] == "acabo" ? (k >= 0 ? det.Substring(k + 2) : det) : (k >= 0 ? det.Substring(0, k) : det);
                                l.Add(new[] { w[0] + "  " + que + ": " + RocolaOsSpotifyCorta(w[2], 20), RocolaOsSpotifyCorta(der, 18) });
                            }
                            if (l.Count == 0) l.Add(new[] { "Todavía no ha sonado ninguna de Spotify.", "" });
                            return l;
                        })),
                    UnicaTarjeta.Nueva("LA MEMORIA DE BÚSQUEDAS", unicaSpLila, 0,
                        UnicaFilas.Texto(() =>
                        {
                            RocolaOsSpotifyVista v = UnicaSpVista();
                            return v.CacheDisco ? v.CacheArchivos + " archivos, " + RocolaOsSpotifyComa(RocolaOsSpotifyPeso(v.CacheBytes)) + " en el disco de la rocola (tope " + (RocolaOsSpotifyMemoria.TopeBytes / 1048576).ToString(CultureInfo.InvariantCulture) + " MB)." : "Sin disco aparte: no se guarda nada en disco.";
                        }),
                        UnicaFilas.Texto(() =>
                        {
                            RocolaOsSpotifyVista v = UnicaSpVista();
                            return "Aciertos " + v.CacheAciertos + " · vencidas servidas " + v.CacheVencidas + " · guardadas " + v.CacheGuardadas + ".";
                        }),
                        // (2-12-2026) los tiempos de verdad (RocolaOsSpotifyMemoria.CaducaHoras: con el buscador nuevo las busquedas guardan 7 dias, no 12 h)
                        UnicaFilas.Texto(() => "Búsquedas " + UnicaSpTiempo(RocolaOsSpotifyMemoria.TBusqueda) + ", discos " + UnicaSpTiempo(RocolaOsSpotifyMemoria.TDisco)
                            + ", artistas " + UnicaSpTiempo(RocolaOsSpotifyCatalogoApi.ParedArtista) + ".")),
                },
            };
        }
    }
}
