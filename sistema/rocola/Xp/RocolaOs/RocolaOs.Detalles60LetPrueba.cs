// LA ORDEN --prueba-d60-let (los detalles de la letra, Spotify y el buscador; 23-12-2026). Sin la rocola entera: un servidor de mentira en 127.0.0.1 (LRCLIB, la API de Spotify y su
// servidor de llaves) y las piezas de verdad. Cada parte se puede pedir sola:
//   rocola-xp --prueba-d60-let [api|dorado|duracion|indice [COSAS]|letra UNA.mp3 OTRA.mp3]     (sin nada: api, dorado, duracion e indice)
//   api       la respuesta cortada a la mitad (se usa la copia guardada) y el 401 que no se quita (cuanto se pregunta)
//   dorado    «Lo mejor de ARTISTA» cuando sus discos no llegan
//   duracion  una de Spotify que no dice cuanto dura hasta que suena: la letra que se queda es la de su duracion
//   letra     con dos MP3 de verdad: la letra de palabras se alinea la primera vez, y la de lo que suena va antes que la de la siguiente
//   indice    el indice de tu musica leido del disco es el armado, y no se usa si cambia cualquier cosa o esta danado
// Necesita ROCOLA_DATOS y ROCOLA_RUN. La copia guardada de Spotify va en ROCOLA_IA_DATOS; sin ella, en ROCOLA_DATOS/grande (la 65: antes salia con codigo 70).
#if ROCOLA_GPU
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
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
        internal static void RocolaOsD60LetRegistra() { RocolaOsOrdenes.ConHilos("--prueba-d60-let", RocolaOsD60Let); }
        private static int rocolaOsD60Bien, rocolaOsD60Mal;
        private static void RocolaOsD60Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) rocolaOsD60Bien++; else rocolaOsD60Mal++; }

        private static int RocolaOsD60Let(string[] a)
        {
            string que = a.Length > 0 ? a[0] : "";
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ROCOLA_IA_DATOS"))) Environment.SetEnvironmentVariable("ROCOLA_IA_DATOS", RocolaOs.Datos("grande"));   // (lo de Spotify solo se guarda en «otro» disco)
            using (RocolaOsD60Servidor s = new RocolaOsD60Servidor())
            {
                Environment.SetEnvironmentVariable("ROCOLA_LETRA_API", s.Url); Environment.SetEnvironmentVariable("ROCOLA_SPOTIFY_API", s.Url + "/v1"); Environment.SetEnvironmentVariable("ROCOLA_SPOTIFY_CUENTAS", s.Url);
                Environment.SetEnvironmentVariable("ROCOLA_RED_PRUEBA", "0");
                if (que == "" || que == "api") RocolaOsD60Api(s);
                if (que == "" || que == "dorado") RocolaOsD60Dorado();
                if (que == "" || que == "duracion") RocolaOsD60Duracion(s);
                if (que == "letra") RocolaOsD60Letra(a[1], a[2]);
                if (que == "" || que == "indice") RocolaOsD60Indice(a.Length > 1 ? int.Parse(a[1], CultureInfo.InvariantCulture) : 128000);
            }
            Console.WriteLine("RESULTADO: " + rocolaOsD60Bien + " BIEN, " + rocolaOsD60Mal + " MAL");
            return rocolaOsD60Mal == 0 ? 0 : 1;
        }

        // ---------------------------------------------------------------- la API
        private static object RocolaOsD60Pide(Action<Action<object, string>> pide, out string error)
        {
            object r = null; string e = "no contesto en 20 s";
            using (ManualResetEvent ya = new ManualResetEvent(false))
            {
                pide(delegate (object x, string er) { r = x; e = er; try { ya.Set(); } catch { } });
                ya.WaitOne(20000);
            }
            error = e; return r;
        }
        private static void RocolaOsD60Api(RocolaOsD60Servidor s)
        {
            File.WriteAllText(RocolaOs.Datos("rocola_spotify_api.txt"), "client_id=IDDEPRUEBA1234567890\nclient_secret=SECRETODEPRUEBA0987654321\nrefresh_token=REFRESCODEPRUEBA\nmercado=MX\n");
            Thread.Sleep(50);
            string e; RocolaOsSpotifyCatalogoBusqueda b;
            b = RocolaOsD60Pide(l => RocolaOsSpotifyCatalogoApi.BuscaAparte("prueba uno", l), out e) as RocolaOsSpotifyCatalogoBusqueda;
            RocolaOsD60Si("api: con la respuesta entera, la busqueda sale (" + (b != null ? b.Canciones.Count : 0) + " canciones; " + (e ?? "sin error") + ")", b != null && b.Canciones.Count == 3);
            // la copia guardada, ya vieja: se escribe como la escribe la rocola y se le pone fecha de hace 3 dias
            foreach (string q in new[] { "cortada json", "cortada cuerpo" }) RocolaOsSpotifyMemoria.GuardaBusqueda(RocolaOsSpotifyCatalogoApi.ClaveCache(q), b);
            string cache = DatosGrandes.Ruta(RocolaOsSpotifyMemoria.Subcarpeta); int n = 0;
            foreach (string f in Directory.GetFiles(cache, "*", SearchOption.AllDirectories)) { File.SetLastWriteTimeUtc(f, DateTime.UtcNow.AddHours(-RocolaOsSpotifyMemoria.CaducaHoras(RocolaOsSpotifyMemoria.TBusqueda) - 1)); n++; }
            s.Modo = "json"; int v0 = s.V1;
            b = RocolaOsD60Pide(l => RocolaOsSpotifyCatalogoApi.BuscaAparte("cortada json", l), out e) as RocolaOsSpotifyCatalogoBusqueda;
            RocolaOsD60Si("api, punto 4: 200 con el JSON cortado: sale la copia guardada (" + (b != null ? b.Canciones.Count + " canciones" : "nada") + "; error: " + (e ?? "ninguno") + "; " + (s.V1 - v0) + " peticiones; " + n + " copias viejas)", b != null && b.Canciones.Count == 3);
            RocolaOsSpotifyCatalogoApi.SinRedPrueba(0); s.Modo = "bien";
            RocolaOsD60Pide(l => RocolaOsSpotifyCatalogoApi.BuscaAparte("para quitar el freno", l), out e);
            s.Modo = "cuerpo"; v0 = s.V1;
            b = RocolaOsD60Pide(l => RocolaOsSpotifyCatalogoApi.BuscaAparte("cortada cuerpo", l), out e) as RocolaOsSpotifyCatalogoBusqueda;
            RocolaOsD60Si("api, punto 4: la conexion se corta a media respuesta: sale la copia guardada (" + (b != null ? b.Canciones.Count + " canciones" : "nada") + "; error: " + (e ?? "ninguno") + "; " + (s.V1 - v0) + " peticiones)", b != null && b.Canciones.Count == 3);
            // una sola respuesta cortada: se pide otra vez y sale (sin copia guardada)
            RocolaOsSpotifyCatalogoApi.SinRedPrueba(0); s.Modo = "bien";
            RocolaOsD60Pide(l => RocolaOsSpotifyCatalogoApi.BuscaAparte("para quitar el freno 2", l), out e);
            s.Modo = "json"; s.Veces = 1; v0 = s.V1;
            b = RocolaOsD60Pide(l => RocolaOsSpotifyCatalogoApi.BuscaAparte("cortada una vez", l), out e) as RocolaOsSpotifyCatalogoBusqueda;
            RocolaOsD60Si("api, punto 4: cortada una sola vez y sin copia: se pide otra vez y sale (" + (b != null ? b.Canciones.Count + " canciones" : "nada") + "; " + (s.V1 - v0) + " peticiones)", b != null && b.Canciones.Count == 3);

            // la llave cortada (la de ahora ya no vale: 401, y la nueva llega a medias): sale la copia guardada y no se pide una llave por busqueda
            for (int i = 0; i < 6; i++) RocolaOsSpotifyMemoria.GuardaBusqueda(RocolaOsSpotifyCatalogoApi.ClaveCache("llave cortada " + i), b);
            foreach (string f in Directory.GetFiles(cache, "*", SearchOption.AllDirectories)) File.SetLastWriteTimeUtc(f, DateTime.UtcNow.AddHours(-RocolaOsSpotifyMemoria.CaducaHoras(RocolaOsSpotifyMemoria.TBusqueda) - 1));
            s.Modo = "401"; s.LlaveCorta = true; int ll0 = s.Llaves, con = 0;
            for (int i = 0; i < 6; i++) { b = RocolaOsD60Pide(l => RocolaOsSpotifyCatalogoApi.BuscaAparte("llave cortada " + i, l), out e) as RocolaOsSpotifyCatalogoBusqueda; if (b != null && b.Canciones.Count == 3) con++; }
            RocolaOsD60Si("api, punto 4: la llave llega cortada, 6 busquedas: " + con + " salen de la copia guardada y se piden " + (s.Llaves - ll0) + " llaves (ultimo error: " + (e ?? "ninguno") + ")", con == 6 && s.Llaves - ll0 <= 2);
            s.LlaveCorta = false; s.Modo = "bien"; RocolaOsSpotifyCatalogoApi.SinRedPrueba(0);
            RocolaOsD60Pide(l => RocolaOsSpotifyCatalogoApi.BuscaAparte("para quitar el freno 3", l), out e);

            // punto 6: 401 siempre
            s.Modo = "401"; v0 = s.V1; int t0 = s.Llaves;
            for (int i = 0; i < 10; i++) RocolaOsD60Pide(l => RocolaOsSpotifyCatalogoApi.BuscaAparte("cuatrocientos uno " + i, l), out e);
            RocolaOsD60Si("api, punto 6: 401 siempre, 10 busquedas: " + (s.V1 - v0) + " peticiones a la API y " + (s.Llaves - t0) + " llaves (ultimo error: " + e + ")", s.V1 - v0 <= 3 && s.Llaves - t0 <= 2);
            s.Modo = "bien"; RocolaOsSpotifyCatalogoApi.SinRedPrueba(0);
            b = RocolaOsD60Pide(l => RocolaOsSpotifyCatalogoApi.BuscaAparte("ya volvio", l), out e) as RocolaOsSpotifyCatalogoBusqueda;
            RocolaOsD60Si("api, punto 6: al acabar el plazo y con Spotify bien, vuelve sola", b != null && b.Canciones.Count == 3);
            s.Modo = "401"; v0 = s.V1; t0 = s.Llaves;
            for (int i = 0; i < 10; i++) RocolaOsD60Pide(l => RocolaOsSpotifyCatalogoApi.PideAtajo(RocolaOsSpotifyCatalogoApi.AtajoTop, l), out e);
            RocolaOsD60Si("api, punto 6: lo mismo con la llave de la cuenta, 10 veces: " + (s.V1 - v0) + " peticiones y " + (s.Llaves - t0) + " llaves (ultimo error: " + e + ")", s.V1 - v0 <= 3 && s.Llaves - t0 <= 2);
            s.Modo = "bien"; v0 = s.V1;
            b = RocolaOsD60Pide(l => RocolaOsSpotifyCatalogoApi.BuscaAparte("lo publico sigue", l), out e) as RocolaOsSpotifyCatalogoBusqueda;
            RocolaOsD60Si("api, punto 6: con la de la cuenta parada, buscar sigue", b != null && b.Canciones.Count == 3);

            // (la 65) un disco largo: entero hasta 500 canciones, con lo que cuesta (una peticion por cada 50); el de 100 o menos, lo de siempre
            foreach (int[] x in new[] { new[] { 40, 40, 1 }, new[] { 100, 100, 2 }, new[] { 250, 250, 5 }, new[] { 251, 251, 6 }, new[] { 320, 320, 7 }, new[] { 500, 500, 10 }, new[] { 640, 500, 10 } })
            {
                v0 = s.V1; RocolaOsSpotifyCatalogoDisco d = RocolaOsD60Pide(l => RocolaOsSpotifyCatalogoApi.AbreDisco("largo" + x[0], l), out e) as RocolaOsSpotifyCatalogoDisco;
                int hay = d != null ? d.Canciones.Count : 0;
                RocolaOsD60Si("un disco de " + x[0] + " canciones sale con " + hay + " y gasta " + (s.V1 - v0) + " peticiones (" + x[2] + ")", hay == x[1] && s.V1 - v0 == x[2]);
            }
        }

        // ---------------------------------------------------------------- «Lo mejor de ARTISTA»
        private static Form1 RocolaOsD60Form()
        {
            Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
            f.rocolaOsSpDiscos = new Dictionary<string, Album>(StringComparer.Ordinal);
            f.rocolaOsSpDeDisco = new Dictionary<Album, RocolaOsSpotifyCatalogoDisco>();
            f.albums = new List<Album>();
            typeof(Form1).GetField("rocolaOsSpFichaFallo", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(f, new HashSet<Album>());
            return f;
        }
        private static void RocolaOsD60Dorado()
        {
            Func<string, RocolaOsSpotifyCancionesDe> nada = null;
            Form1 f = RocolaOsD60Form(); Album a = null;
            nada = delegate (string nombre)
            {
                a = f.RocolaOsSpotifyCancionesAlbum("art-" + nombre, nombre, null);
                RocolaOsSpotifyCancionesDe x = f.rocolaOsSpCancionesDe[a];
                x.FinBusqueda = "total"; x.Siguiente = 10; x.DiscosPorAbrir = new List<string> { "d1-" + nombre }; x.DiscosTotal = 1; x.DiscoSig = 1; x.DiscosPedidos = 1; x.Pidiendo = true;   // (su unico disco, ya pedido)
                return x;
            };
            // (sin pantalla: lo ultimo que hace Acaba es repintar)
            Action<RocolaOsSpotifyCancionesDe> acaba = delegate (RocolaOsSpotifyCancionesDe x) { x.Pidiendo = false; try { f.RocolaOsDoradoAcaba(a, x); } catch (NullReferenceException) { } };
            RocolaOsSpotifyCancionesDe c = nada("Sendero");
            f.RocolaOsDoradoDiscoContesto(a, c, "d1-Sendero", null, "sin red (HttpRequestException)");
            if (!c.Pidiendo && !c.Acabado && c.DiscoSig >= 1) acaba(c);   // (quien vuelve a mirarlo)
            RocolaOsD60Si("dorado, punto 5: su unico disco no llego por la red: no se da por mirado (acabado " + c.Acabado + ", «No hay canciones» " + (c.Acabado && c.SinMasDiscos) + ", pedidos " + c.DiscosPedidos + ")", !(c.Acabado && c.SinMasDiscos) && !c.Acabado && c.DiscoSig == 0 && c.DiscosPedidos == 0);
            RocolaOsD60Si("dorado, punto 5: y la ficha dice «no disponible ahora» (no «Cargando» ni «No hay canciones»)", f.rocolaOsSpFichaFallo.Contains(a));
            c = nada("Lluvia");
            f.RocolaOsDoradoLlegoDisco(a, c, new RocolaOsSpotifyCatalogoDisco { Id = "d1-Lluvia", Nombre = "Suyo", Artista = "Lluvia", Canciones = new List<RocolaOsSpotifyCatalogoCancion>() }, "d1-Lluvia", null);
            acaba(c);
            RocolaOsD60Si("dorado: con su disco visto y sin ninguna, si dice «No hay canciones de este artista»", c.Acabado && c.SinMasDiscos);
            c = nada("Neblina");
            f.RocolaOsDoradoLlegoDisco(a, c, null, "d1-Neblina", "la API contesto 404");
            acaba(c);
            RocolaOsD60Si("dorado: un disco que ya no esta (404) si cuenta como mirado", c.Acabado && c.SinMasDiscos);
            c = nada("Bruma");
            f.RocolaOsDoradoLlegoDisco(a, c, null, "d1-Bruma", "respuesta sin canciones");
            acaba(c);
            RocolaOsD60Si("dorado: uno que no se pudo ver por otra cosa no: la ficha dice «no disponible ahora», no «No hay canciones»", c.Acabado && !c.SinMasDiscos);
        }

        // ---------------------------------------------------------------- una de Spotify que no dice cuanto dura
        private static void RocolaOsD60Duracion(RocolaOsD60Servidor s)
        {
            RocolaOs.PonAjuste("letra_alinea", "0");
            Form1 f = RocolaOsD60Form();
            typeof(Form1).GetField("queue", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(f, new List<PlayItem>());
            foreach (int caso in new[] { 0, 1 })
            {
                string uri = "spotify:track:d60prueba" + caso;
                RocolaOsFuenteSpotify sp = (RocolaOsFuenteSpotify)RuntimeHelpers.GetUninitializedObject(typeof(RocolaOsFuenteSpotify));
                RocolaOsSpotifyPeticion p = (RocolaOsSpotifyPeticion)RuntimeHelpers.GetUninitializedObject(typeof(RocolaOsSpotifyPeticion));
                typeof(RocolaOsFuenteSpotify).GetField("p", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(sp, p);
                f.reader = sp; f.nowPlaying = new PlayItem { Song = new Track { Path = uri, Title = "Prueba " + caso, Artist = "Nadie", Album = "Disco" }, Disc = new Album { Name = "Disco", Artist = "Nadie" } };
                long t0 = Environment.TickCount64; bool sono = false; string antes = "", todo = "";
                // caso 0: suena a los 2 s y dice cuanto dura; caso 1: suena a los 2 s y lo dice a los 9 (ya se habia pedido sin saberlo)
                while (Environment.TickCount64 - t0 < (caso == 0 ? 6000 : 13000))
                {
                    long t = Environment.TickCount64 - t0;
                    if (!sono && t >= 2000) { sono = true; typeof(RocolaOsFuenteSpotify).GetField("cuadrosSonido", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(sp, 44100L); }
                    if (p.DuracionMs == 0 && t >= (caso == 0 ? 2000 : 9000)) Volatile.Write(ref p.DuracionMs, 331000);
                    try { f.RocolaOsLetraLatido(); } catch (Exception ex) { if (todo.Length == 0) todo = " [" + ex.GetType().Name + "]"; }
                    RocolaOsLetra l = RocolaOsLetraSuena.Actual; string e = l == null ? "ninguna" : l.Versos.Length > 0 && l.Versos[0].StartsWith("otra", StringComparison.Ordinal) ? "la de OTRA grabacion" : "la suya";
                    if (e != antes) { todo += " " + t + " ms: " + e + ";"; antes = e; }
                    Thread.Sleep(200);
                }
                RocolaOsD60Si("duracion, punto 3: " + (caso == 0 ? "la dice al sonar" : "la dice 7 s despues de sonar") + ": se queda " + antes + " (" + todo.Trim() + ")", antes == "la suya");
                f.nowPlaying = null; f.RocolaOsLetraLatido();
            }
            string guardadas = "";
            try { foreach (string x in Directory.GetFiles(RocolaOs.Run(""), "*", SearchOption.AllDirectories)) if (new FileInfo(x).Length > 0 && File.ReadAllText(x).Contains("otra letra"))   /* (una tuberia mide 0: leerla no acaba nunca) */ guardadas += " " + Path.GetFileName(x); } catch { }
            RocolaOsD60Si("duracion, punto 3: la pedida sin saber cuanto dura no quedo guardada" + guardadas, guardadas.Length == 0);
        }

        // ---------------------------------------------------------------- la letra con dos MP3 de verdad
        private static string RocolaOsD60Medida(RocolaOsLetra l) { if (l == null) return null; l = l.Original ?? l; string k = RocolaOsLetraAlinea.ClaveDe(l.Ruta, RocolaOsAlineaCalcula.Huella(l)); return k != null ? RocolaOsLetraAlineaTabla.Lee(k) : null; }
        private static void RocolaOsD60Letra(string una, string otra)
        {
            string d = Path.Combine(Path.GetTempPath(), "d60-letra-" + Environment.ProcessId); Directory.CreateDirectory(d);
            Func<string, string, string> copia = delegate (string de, string n) { string r = Path.Combine(d, n + ".mp3"); File.Copy(de, r, true); return r; };
            Func<string, string, RocolaOsLetraSuena.Pedido> ped = (r, t) => new RocolaOsLetraSuena.Pedido { Ruta = r, Titulo = t, Artista = "Nadie", Disco = "Disco", Mp3 = r, Duracion = 331 };
            try
            {
                // punto 2: LRCLIB da primero la de versos y luego la de palabras
                string m = copia(una, "sola"); long t0 = Environment.TickCount64, listo = -1;
                RocolaOsLetraAlinea.Suena(m); RocolaOsLetraSuena.Pide(ped(m, "Prueba"));
                while (Environment.TickCount64 - t0 < 60000)
                {
                    Thread.Sleep(50); RocolaOsLetra l = RocolaOsLetraSuena.Actual;
                    if (l != null && l.Palabras != null && RocolaOsD60Medida(l) != null) { listo = Environment.TickCount64 - t0; break; }
                    if (Environment.TickCount64 - t0 > 8000 && !RocolaOsLetraAlinea.Midiendo && l != null && l.Palabras != null) { Thread.Sleep(1500); if (!RocolaOsLetraAlinea.Midiendo && RocolaOsD60Medida(RocolaOsLetraSuena.Actual) == null) break; }
                }
                RocolaOsLetra v = RocolaOsLetraSuena.Actual;
                RocolaOsD60Si("letra, punto 2: la de palabras queda medida la primera vez (" + (listo >= 0 ? listo + " ms" : "SIN MEDIR") + "; se ve " + (v == null ? "nada" : v.Palabras != null ? "la de palabras" : "la de versos") + ")", listo >= 0);
                RocolaOsLetraSuena.Quita(); RocolaOsLetraAlinea.Suena(null); Thread.Sleep(500);

                // punto 1: dos pedidas casi seguidas con la rocola callada: suena A y B es la siguiente en el mismo latido
                for (int k = 0; k < 2; k++)
                {
                    string A = copia(una, "a" + k), B = copia(otra, "b" + k);
                    t0 = Environment.TickCount64; long tA = -1, tB = -1; string primero = null;
                    if (k == 1) { RocolaOsLetraAlinea.Suena(B + "x"); RocolaOsLetraAlinea.Siguiente(ped(B, "Prueba")); while (!RocolaOsLetraAlinea.Midiendo && Environment.TickCount64 - t0 < 10000) Thread.Sleep(5); Thread.Sleep(300); t0 = Environment.TickCount64; }   // (k = 1: el hilo YA mide la siguiente cuando empieza A)
                    RocolaOsLetraSuena.Quita(); RocolaOsLetraAlinea.Suena(A);
                    RocolaOsLetraSuena.Pide(ped(A, "Prueba")); if (k == 0) RocolaOsLetraAlinea.Siguiente(ped(B, "Prueba"));
                    while (Environment.TickCount64 - t0 < 90000 && (tA < 0 || tB < 0))
                    {
                        Thread.Sleep(20);
                        string tabla = ""; try { tabla = File.ReadAllText(RocolaOsLetraAlineaTabla.Ruta); } catch { }
                        if (tB < 0 && tabla.Contains(B + "\t", StringComparison.Ordinal)) { tB = Environment.TickCount64 - t0; primero = primero ?? "la siguiente"; }
                        if (tA < 0 && RocolaOsD60Medida(RocolaOsLetraSuena.Actual) != null) { tA = Environment.TickCount64 - t0; primero = primero ?? "la que suena"; }
                        if (Environment.TickCount64 - t0 > 15000 && !RocolaOsLetraAlinea.Midiendo && tA >= 0) { Thread.Sleep(2000); if (!RocolaOsLetraAlinea.Midiendo && !tabla.Contains(B + "\t", StringComparison.Ordinal)) break; }
                    }
                    RocolaOsD60Si("letra, punto 1" + (k == 0 ? " (las dos a la vez)" : " (ya se media la siguiente)") + ": primero " + (primero ?? "ninguna") + "; la que suena a los " + tA + " ms, la siguiente a los " + tB + " ms", primero == "la que suena" && tB > 0);
                    RocolaOsLetraSuena.Quita(); RocolaOsLetraAlinea.Suena(null); RocolaOsLetraAlinea.Siguiente(null); Thread.Sleep(300);
                }
            }
            finally { try { Directory.Delete(d, true); } catch { } }
        }

        // ---------------------------------------------------------------- el servidor de mentira
        private sealed class RocolaOsD60Servidor : IDisposable
        {
            private readonly TcpListener oye; private volatile bool fin;
            internal volatile string Modo = "bien"; internal int Veces = -1, V1, Llaves; internal volatile bool LlaveCorta;
            internal string Url { get; }
            internal RocolaOsD60Servidor()
            {
                oye = new TcpListener(IPAddress.Loopback, 0); oye.Start(); Url = "http://127.0.0.1:" + ((IPEndPoint)oye.LocalEndpoint).Port;
                new Thread(delegate () { while (!fin) { try { TcpClient c = oye.AcceptTcpClient(); new Thread(delegate () { try { using (c) Atiende(c); } catch { } }) { IsBackground = true }.Start(); } catch { } } }) { IsBackground = true }.Start();
            }
            public void Dispose() { fin = true; try { oye.Stop(); } catch { } }
            private void Atiende(TcpClient c)
            {
                NetworkStream n = c.GetStream(); StringBuilder sb = new StringBuilder(); byte[] b = new byte[8192];
                while (sb.ToString().IndexOf("\r\n\r\n", StringComparison.Ordinal) < 0) { int k = n.Read(b, 0, b.Length); if (k <= 0) return; sb.Append(Encoding.ASCII.GetString(b, 0, k)); }
                string ruta = sb.ToString().Split(' ')[1]; int cod = 200; string r = "{}"; int corta = -1;
                if (ruta.StartsWith("/api/token", StringComparison.Ordinal)) { r = "{\"access_token\":\"T" + Interlocked.Increment(ref Llaves) + "\",\"token_type\":\"Bearer\",\"expires_in\":3600}"; if (LlaveCorta) r = r.Substring(0, r.Length / 2); }
                else if (ruta.StartsWith("/v1/", StringComparison.Ordinal))
                {
                    Interlocked.Increment(ref V1);
                    string modo = Modo; if (modo != "bien" && Veces >= 0 && Interlocked.Decrement(ref Veces) < 0) modo = "bien";
                    if (ruta.StartsWith("/v1/albums/largo", StringComparison.Ordinal)) r = DiscoLargo(ruta);
                    else if (modo == "401") { cod = 401; r = "{\"error\":{\"status\":401,\"message\":\"Invalid access token\"}}"; }
                    else
                    {
                        StringBuilder t = new StringBuilder("{\"tracks\":{\"total\":3,\"items\":[");
                        for (int i = 0; i < 3; i++) t.Append(i > 0 ? "," : "").Append("{\"id\":\"can" + i + "\",\"uri\":\"spotify:track:can" + i + "\",\"name\":\"Tema " + i + "\",\"duration_ms\":180000,\"track_number\":1,\"explicit\":false,\"is_playable\":true,\"artists\":[{\"id\":\"ar\",\"name\":\"Prueba\"}],\"album\":{\"id\":\"al\",\"uri\":\"spotify:album:al\",\"name\":\"Disco\",\"images\":[]}}");
                        r = t.Append("]},\"albums\":{\"items\":[]},\"artists\":{\"items\":[]}}").ToString();
                        if (modo == "json") r = r.Substring(0, r.Length / 2); else if (modo == "cuerpo") corta = r.Length / 2;
                    }
                }
                else if (ruta.StartsWith("/api/get", StringComparison.Ordinal) || ruta.StartsWith("/api/search", StringComparison.Ordinal))
                {
                    Thread.Sleep(300);
                    // sin la duracion en la pregunta, LRCLIB contesta la de otra grabacion
                    bool sinDur = ruta.StartsWith("/api/get", StringComparison.Ordinal) && !ruta.Contains("duration=331", StringComparison.Ordinal), d60 = ruta.Contains("Prueba%20", StringComparison.Ordinal);
                    string vers = Cancion(false, sinDur), pal = Cancion(true, false);
                    r = ruta.StartsWith("/api/get", StringComparison.Ordinal) ? vers : d60 ? "[" + Cancion(false, !ruta.Contains("331", StringComparison.Ordinal)) + "]" : "[" + vers + "," + pal + "]";
                }
                byte[] cu = Encoding.UTF8.GetBytes(r), ca = Encoding.ASCII.GetBytes("HTTP/1.1 " + cod + " X\r\nContent-Type: application/json\r\nContent-Length: " + cu.Length + "\r\nConnection: close\r\n\r\n");
                n.Write(ca, 0, ca.Length); n.Write(cu, 0, corta >= 0 ? corta : cu.Length); n.Flush();
                c.Client.Shutdown(SocketShutdown.Send);
            }
            // /v1/albums/largoN (con sus primeras 50) y /v1/albums/largoN/tracks?offset=…
            private static string DiscoLargo(string ruta)
            {
                string id = ruta.Substring(11).Split('/', '?')[0]; int total = int.Parse(id.Substring(5), CultureInfo.InvariantCulture), k = ruta.IndexOf("offset=", StringComparison.Ordinal), de = 0;
                if (k > 0) de = int.Parse(ruta.Substring(k + 7).Split('&')[0], CultureInfo.InvariantCulture);
                StringBuilder t = new StringBuilder("\"total\":" + total + ",\"items\":[");
                for (int i = de; i < Math.Min(total, de + 50); i++) t.Append(i > de ? "," : "").Append("{\"id\":\"l" + total + "n" + i + "\",\"uri\":\"spotify:track:l" + total + "n" + i + "\",\"name\":\"Tema " + i + "\",\"duration_ms\":180000,\"track_number\":" + (i + 1) + ",\"explicit\":false,\"is_playable\":true,\"artists\":[{\"id\":\"ar\",\"name\":\"Prueba\"}]}");
                t.Append("]");
                return ruta.Contains("/tracks", StringComparison.Ordinal) ? "{" + t + "}" : "{\"id\":\"" + id + "\",\"uri\":\"spotify:album:" + id + "\",\"name\":\"Largo\",\"album_type\":\"album\",\"total_tracks\":" + total + ",\"images\":[],\"artists\":[{\"id\":\"ar\",\"name\":\"Prueba\"}],\"tracks\":{" + t + "}}";
            }
            private static string Cancion(bool palabras, bool otra)
            {
                StringBuilder l = new StringBuilder(), y = new StringBuilder("version: 1\\nlines:\\n"); int[] pasos = { 250, 420, 700, 1100, 1500 }; int q = 5;
                for (int i = 0; i < 30; i++)
                {
                    int t = (otra ? 45 : 20) + 7 * i; string x = (otra ? "otra letra" : "palabra") + i + " corre siempre lejos contigo" + i + " amor";
                    l.Append(i > 0 ? "\\n" : "").Append("[" + (t / 60).ToString("00") + ":" + (t % 60).ToString("00") + ".00]" + x);
                    y.Append("- text: " + x + "\\n  start_ms: " + t * 1000 + "\\n  end_ms: " + (t * 1000 + 6000) + "\\n  words:\\n"); int m = t * 1000;
                    foreach (string w in x.Split(' ')) { y.Append("  - text: \\\"" + w + " \\\"\\n    start_ms: " + m + "\\n"); q = (q * 31 + 7) % 101; m += pasos[q % 5]; }
                }
                return "{\"id\":" + (palabras ? 2 : otra ? 3 : 1) + ",\"trackName\":\"Prueba\",\"artistName\":\"Nadie\",\"albumName\":\"Disco\",\"duration\":" + (otra ? 290 : 331) + ",\"instrumental\":false,\"plainLyrics\":\"x\",\"syncedLyrics\":\"" + l + "\""
                    + (palabras ? ",\"hasWordSync\":true,\"lyricsfile\":\"" + y + "\"" : "") + "}";
            }
        }
    }
}
#endif
