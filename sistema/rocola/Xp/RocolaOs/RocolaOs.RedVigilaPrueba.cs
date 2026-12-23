// LA ORDEN --prueba-red-vigila (spotify-3): el vigia de internet con un «internet» de mentira: las rutas y la tarjeta son archivos (ROCOLA_RED_SYS y
// ROCOLA_RED_RUTAS), la conexion de prueba va a un puerto de este equipo que se abre y se cierra, y el sonido del anillo es un contador de la prueba.
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsRedVigilaPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-red-vigila", Corre); }   // (con hilos: espera al reloj)

        private static int Corre(string[] args)
        {
            int bien = 0, mal = 0;
            Action<bool, string> ok = (c, que) => { Console.WriteLine((c ? "BIEN  " : "MAL   ") + que); if (c) bien++; else mal++; };
            string d = Path.Combine(Path.GetTempPath(), "rocola-red-" + Environment.ProcessId);
            Directory.CreateDirectory(Path.Combine(d, "sys", "eth0"));
            File.WriteAllText(Path.Combine(d, "sys", "eth0", "carrier"), "1\n");
            string rutas = Path.Combine(d, "rutas");
            const string Ruta = "Iface\tDestination\tGateway\tFlags\tRefCnt\tUse\tMetric\tMask\neth0\t00000000\t010200C0\t0003\t0\t0\t0\t00000000\n";
            File.WriteAllText(rutas, Ruta);
            TcpListener oye = new TcpListener(IPAddress.Loopback, 0); oye.Start();
            int puerto = ((IPEndPoint)oye.LocalEndpoint).Port;
            Action abre = () => { oye = new TcpListener(IPAddress.Loopback, puerto); oye.Server.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true); oye.Start(); };
            Environment.SetEnvironmentVariable("ROCOLA_RED_SYS", Path.Combine(d, "sys"));
            Environment.SetEnvironmentVariable("ROCOLA_RED_RUTAS", rutas);
            Environment.SetEnvironmentVariable("ROCOLA_RED_PRUEBA", "127.0.0.1:" + puerto);
            long sonido = 0; bool suena = false;
            RocolaOsRedVigila.Sonido = () => suena ? Interlocked.Increment(ref sonido) : Volatile.Read(ref sonido);
            RocolaOsRedVigila.SinSonidoMs = 300; RocolaOsRedVigila.PausaPruebaMs = 50; RocolaOsRedVigila.CortoMs = 200; RocolaOsRedVigila.LargoMs = 200; RocolaOsRedVigila.PasoSonidoMs = 50;
            Func<bool, int, bool> espera = (quiero, ms) => { Stopwatch s = Stopwatch.StartNew(); while (s.ElapsedMilliseconds < ms) { if (RocolaOsRedVigila.SinInternet == quiero) return true; Thread.Sleep(10); } return RocolaOsRedVigila.SinInternet == quiero; };
            Func<bool> nunca = () => !espera(true, 1500);
            try
            {
                RocolaOsRedVigila.Arranca();
                ok(RocolaOsRedVigila.Va && !RocolaOsRedVigila.SinInternet, "de fabrica encendido y sin sospecha no hay «sin internet»");
                RocolaOsRedVigila.Sospecha("prueba");
                ok(nunca(), "con la conexion de prueba bien, una sospecha no corta nada");

                oye.Stop(); suena = true;
                RocolaOsRedVigila.Sospecha("prueba");
                ok(nunca(), "pruebas fallidas pero LLEGA sonido nuevo de Spotify: no es «sin internet»");

                suena = false;
                Stopwatch reloj = Stopwatch.StartNew();
                RocolaOsRedVigila.Sospecha("prueba");
                ok(espera(true, 3000), "pruebas fallidas y sin sonido: SIN INTERNET (" + reloj.ElapsedMilliseconds + " ms)");
                ok(RocolaOsRedVigila.VolvioMs == 0, "mientras no vuelve no hay nada que atender");
                abre();
                ok(espera(false, 2000) && RocolaOsRedVigila.VolvioMs != 0, "la prueba vuelve a salir: se quita solo y avisa a Sordo (volvio)");
                RocolaOsRedVigila.VolvioAtendido();

                oye.Stop(); RocolaOsRedVigila.Sospecha("prueba"); espera(true, 3000);
                Volatile.Write(ref RocolaOsSpotify.NoEmpezoSeguidas, 2);
                RocolaOsRedVigila.Bien("la API");
                ok(!RocolaOsRedVigila.SinInternet && RocolaOsSpotify.NoEmpezoSeguidas == 0, "una respuesta buena de la API lo quita al instante y borra las «no empezo»");

                RocolaOsRedVigila.Sospecha("prueba"); espera(true, 3000);
                File.WriteAllText(rutas, "Iface\n");   // (sin ruta: el sonido que quede en Soloist no cuenta como internet)
                suena = true; Thread.Sleep(400);
                ok(RocolaOsRedVigila.SinInternet, "sin ruta, el sonido que quede no lo quita");
                File.WriteAllText(rutas, Ruta);
                ok(espera(false, 2000), "con ruta y sonido nuevo se quita");
                suena = false;

                File.WriteAllText(rutas, "Iface\n");
                abre();
                reloj.Restart(); RocolaOsRedVigila.Sospecha("prueba");
                ok(espera(true, 1000), "sin ruta: SIN INTERNET al momento, sin probar (" + reloj.ElapsedMilliseconds + " ms)");
                File.WriteAllText(rutas, Ruta);
                ok(espera(false, 2000), "vuelve la ruta y la prueba sale: se quita");

                oye.Stop();
                Environment.SetEnvironmentVariable("ROCOLA_RED_PRUEBA", "0");
                RocolaOsRedVigila.Sospecha("prueba");
                ok(nunca(), "con ROCOLA_RED_PRUEBA=0 solo cuenta el enlace: con ruta no hay «sin internet»");
                File.WriteAllText(rutas, "Iface\n");
                RocolaOsRedVigila.Sospecha("prueba");
                ok(espera(true, 1000), "y sin ruta si");
                File.WriteAllText(rutas, Ruta);
                ok(espera(false, 2000), "vuelve la ruta (sin prueba): se quita");

                // (d60) EL DNS: la conexion por numero sale, pero no se sabe el numero de ningun nombre (Soloist no puede entrar)
                abre();
                Environment.SetEnvironmentVariable("ROCOLA_RED_PRUEBA", "127.0.0.1:" + puerto);
                Environment.SetEnvironmentVariable("ROCOLA_RED_NOMBRES", "no-hay.invalid,tampoco.invalid");
                reloj.Restart(); RocolaOsRedVigila.Sospecha("prueba");
                ok(espera(true, 20000), "la red llega por numero pero el DNS no contesta: SIN INTERNET (" + reloj.ElapsedMilliseconds + " ms)");
                suena = true;
                ok(espera(false, 3000), "con el DNS caido, si llega sonido nuevo de Spotify se quita");
                RocolaOsRedVigila.Sospecha("prueba");
                ok(!espera(true, 4000), "y mientras llegue sonido no se vuelve a poner");
                suena = false;
                RocolaOsRedVigila.Sospecha("prueba"); espera(true, 20000);
                Environment.SetEnvironmentVariable("ROCOLA_RED_NOMBRES", "no-hay.invalid,localhost");
                ok(espera(false, 20000) && RocolaOsRedVigila.VolvioMs != 0, "vuelve a contestar el DNS (con un nombre basta): se quita solo");
                Environment.SetEnvironmentVariable("ROCOLA_RED_NOMBRES", null);
            }
            finally
            {
                RocolaOsRedVigila.Para();
                try { oye.Stop(); } catch { }
                try { Directory.Delete(d, true); } catch { }
            }
            Console.WriteLine(mal == 0 ? "TODO BIEN (" + bien + " comprobaciones)" : "FALLAN " + mal + " (" + bien + " bien)");
            return mal == 0 ? 0 : 1;
        }
    }
}
