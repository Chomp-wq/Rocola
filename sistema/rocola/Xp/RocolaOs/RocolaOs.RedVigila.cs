// EL VIGIA DE INTERNET (spotify-3). La luz de la ventana (RocolaOs.Red.cs) solo trabaja con los ajustes abiertos; sin esto, un internet caido a media fiesta se
// sabia a golpes: la que suena esperaba hasta 30 s callada, la siguiente 15 s y otra mas, se cobraba y se devolvia y se pedian reinicios de Soloist que no sirven.
// Aqui: un hilo de baja prioridad que DUERME y solo despierta con una sospecha (una de Spotify no empezo, Soloist cargando o sin sesion mas de 3 s, la API sin
// contestar). Primero mira el enlace (solo /sys y /proc); con enlace, la misma conexion de prueba de Red.cs y (d60) que el DNS conteste. SIN INTERNET = sin enlace, o 2 pruebas fallidas
// seguidas Y ningun sonido nuevo de Spotify en el anillo en 3 s. Se quita al instante con cualquier respuesta buena de la API o sonido nuevo; mientras dura,
// se prueba cada 5 s el primer minuto y luego cada 20 s. No gasta ni una peticion de Spotify.
// Lo que cambia mientras dura: Spotify dice su aviso de siempre (PuedePedir: no se cobra; tus sustituidas y el infinito siguen con tus MP3) y no se piden
// reinicios de Soloist. Al volver, si en 20 s no hay sesion, un reinicio sin esperar 10 minutos (Sordo). Clave spotify_vigila_red (0 = como la 58).
using System;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsRedVigila
    {
        internal const string Clave = "spotify_vigila_red";
        // (las pruebas los achican)
        internal static int SinSonidoMs = 3000, PausaPruebaMs = 1000, CortoMs = 5000, LargoMs = 20000, CortoDuranteMs = 60000, PasoSonidoMs = 500;
        internal static Func<long> Sonido = SonidoDelAnillo;   // cuadros escritos por Soloist (si avanza, llega sonido nuevo)
        private static long SonidoDelAnillo() { RocolaOsSpotifyAnillo a = RocolaOsSpotify.Anillo; return a == null ? 0 : a.Escrito; }

        private static readonly AutoResetEvent despierta = new AutoResetEvent(false);
        private static readonly object cerrojo = new object();
        private static Thread hilo;
        private static int generacion;
        private static volatile bool sinInternet;
        private static int sospecha, bienes;
        private static string porque = "";
        private static long volvioMs, internetDesdeMs, internetVistoMs;

        internal static bool Va { get { return RocolaOs.AjusteSiNo(Clave); } }
        internal static bool SinInternet { get { return sinInternet && Va; } }
        // cuando volvio el internet (TickCount64; 0 = nada que atender): Sordo() espera solo 20 s la sesion, una vez
        internal static long VolvioMs { get { return Volatile.Read(ref volvioMs); } }
        internal static void VolvioAtendido() { Volatile.Write(ref volvioMs, 0); }

        // (spotify-1) INTERNET COMPROBADO: una respuesta buena (la prueba o la API) en los ultimos «fresco» ms, y la primera desde el ultimo fallo hace al menos «hace» ms
        internal static bool Comprobado(long ahora, int hace, int fresco)
        {
            long d = Volatile.Read(ref internetDesdeMs), v = Volatile.Read(ref internetVistoMs);
            return d != 0 && ahora - d >= hace && ahora - v <= fresco;
        }
        private static void NotaInternet()
        {
            long ahora = Math.Max(1, Environment.TickCount64);
            Interlocked.CompareExchange(ref internetDesdeMs, ahora, 0);
            Volatile.Write(ref internetVistoMs, ahora);
        }

        internal static void Arranca()
        {
            lock (cerrojo)
            {
                if (hilo != null) return;
                int mia = ++generacion;
                sinInternet = false; Volatile.Write(ref sospecha, 0); Volatile.Write(ref volvioMs, 0);
                hilo = RocolaOs.Hilo("red-vigila", ThreadPriority.BelowNormal, delegate { Corre(mia); });
            }
        }
        internal static void Para()
        {
            lock (cerrojo) { generacion++; hilo = null; sinInternet = false; }
            despierta.Set();
        }

        // DESDE CUALQUIER HILO, tambien el del sonido: no reserva memoria ni espera a nadie (motivo: un texto fijo)
        internal static void Sospecha(string motivo) { porque = motivo; Volatile.Write(ref sospecha, 1); despierta.Set(); }

        // SI HAY INTERNET (la API contesto, llego sonido, la prueba salio o volvio el enlace)
        internal static void Bien(string como)
        {
            Interlocked.Increment(ref bienes);
            NotaInternet();
            Volatile.Write(ref sospecha, 0);
            if (!sinInternet) return;
            lock (cerrojo)
            {
                if (!sinInternet) return;
                Volatile.Write(ref volvioMs, Math.Max(1, Environment.TickCount64));
                Volatile.Write(ref RocolaOsSpotify.NoEmpezoSeguidas, 0);   // (las que no empezaron sin internet no dicen que Soloist este sordo)
                sinInternet = false;
            }
            Form1.RocolaOsInfSpotifyBien();
            RocolaOsSpotify.Apunta("VOLVIO EL INTERNET (" + como + "): se puede pedir otra vez");
            despierta.Set();
        }

        private static void Cae(string como)
        {
            sinInternet = true;
            Volatile.Write(ref internetDesdeMs, 0);
            RocolaOsSpotify.Apunta("SIN INTERNET (" + porque + "; " + como + "): Spotify no se deja pedir y no se piden reinicios de Soloist hasta que vuelva");
        }

        private static void Corre(int mia)
        {
            long desde = 0, proxima = 0, visto = 0;
            while (mia == Volatile.Read(ref generacion))
            {
                try
                {
                    if (!sinInternet)
                    {
                        if (Interlocked.Exchange(ref sospecha, 0) == 0) { despierta.WaitOne(); continue; }
                        int b = Volatile.Read(ref bienes);
                        string enlace = RocolaOsRed.Enlace();
                        if (enlace == null)
                        {
                            bool? r = RocolaOsRed.ProbarUna();
                            if (r == true) NotaInternet();   // (spotify-1: tambien con la clave del vigia en 0)
                            if (r != false) continue;   // (hay internet, o la prueba esta apagada y solo cuenta el enlace)
                            Volatile.Write(ref internetDesdeMs, 0);
                            if (!Va) continue;
                            Thread.Sleep(PausaPruebaMs);
                            if (RocolaOsRed.ProbarUna() != false) continue;
                            long s0 = Sonido();
                            Thread.Sleep(SinSonidoMs);
                            if (Sonido() != s0 || Volatile.Read(ref bienes) != b || mia != Volatile.Read(ref generacion)) continue;
                        }
                        if (!Va) continue;
                        Cae(enlace ?? (RocolaOsRed.SinNombres ? "la red llega pero el DNS no contesta (2 pruebas) y ningun sonido nuevo" : "2 conexiones de prueba fallidas y ningun sonido nuevo"));
                        visto = Sonido(); desde = Environment.TickCount64; proxima = desde + CortoMs;
                        continue;
                    }
                    despierta.WaitOne(PasoSonidoMs);
                    if (!sinInternet) continue;
                    long ahora = Environment.TickCount64, s = Sonido();
                    if (s != visto) { visto = s; if (RocolaOsRed.Enlace() == null) { Bien("llego sonido de Spotify"); continue; } }
                    if (ahora < proxima) continue;
                    if (RocolaOsRed.Enlace() == null)
                    {
                        bool? p = RocolaOsRed.ProbarUna();
                        if (p != false) { Bien(p == null ? "volvio el enlace" : "la conexion de prueba salio"); continue; }
                    }
                    proxima = Environment.TickCount64 + (ahora - desde < CortoDuranteMs ? CortoMs : LargoMs);
                }
                catch (Exception ex) { RocolaOs.Falla(RocolaOsSpotify.Nombre, "vigia de internet", ex); Thread.Sleep(5000); }
            }
        }
    }
}
