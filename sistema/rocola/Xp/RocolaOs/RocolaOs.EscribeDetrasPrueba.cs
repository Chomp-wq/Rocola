// `rocola-xp --prueba-escribe-detras` (la 59, rend-pantalla-1): guardar sin que la pantalla espere al disco. Con una cola de mentira: un disco que tarda 2 s no alarga el encargo; el archivo sale byte a byte igual que escrito directo; de dos guardados
// seguidos solo vale el ultimo; un texto viejo en la cola no pisa al escrito directo; y un fallo avisa (y el diario se reintenta).
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsEscribeDetrasPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-escribe-detras", Corre); }

        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }

        private static int Corre(string[] a)
        {
            string dir = Path.Combine(Path.GetTempPath(), "rocola-detras-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(dir);
                int pend = 0;
                Action<Action> cola = w => { Interlocked.Increment(ref pend); ThreadPool.QueueUserWorkItem(_ => { try { w(); } finally { Interlocked.Decrement(ref pend); } }); };
                Action espera = () => { Stopwatch s = Stopwatch.StartNew(); while (Volatile.Read(ref pend) > 0 && s.ElapsedMilliseconds < 10000) Thread.Sleep(10); };
                RocolaOsDiarioNoche.ReiniciaParaPrueba(dir);
                string ruta = Path.Combine(dir, RocolaOsDiarioNoche.Archivo);
                DateTime t = new DateTime(2026, 12, 20, 21, 0, 0);

                // el mismo archivo, byte a byte
                RocolaOsDiarioNoche.Sono(t);
                RocolaOsDiarioNoche.Guarda(true);
                byte[] directo = File.ReadAllBytes(ruta); File.Delete(ruta);
                RocolaOsDiarioNoche.ReiniciaParaPrueba(dir);
                RocolaOsDiarioNoche.Sono(t);
                Envejece();
                RocolaOsDiarioNoche.Guarda(false, cola);
                espera();
                Si("detras sale byte a byte igual que directo", File.Exists(ruta) && Convert.ToHexString(directo) == Convert.ToHexString(File.ReadAllBytes(ruta)));

                // un disco lento no alarga el encargo
                RocolaOsEscribeDetras.AntesPrueba = r => Thread.Sleep(2000);
                RocolaOsDiarioNoche.Sono(t); Envejece();
                Stopwatch sw = Stopwatch.StartNew();
                RocolaOsDiarioNoche.Guarda(false, cola);
                double ms = sw.Elapsed.TotalMilliseconds;
                Si("con el disco tardando 2 s, encargar tarda " + ms.ToString("0.0") + " ms", ms < 200);
                // al cerrar enseguida: se escribe directo lo ultimo y lo viejo de la cola no lo pisa
                RocolaOsDiarioNoche.Sono(t);
                RocolaOsDiarioNoche.Guarda(true);
                RocolaOsEscribeDetras.AntesPrueba = null;
                espera();
                Si("guardar, cerrar enseguida y volver a leer da lo ultimo", File.ReadAllText(ruta).Contains("N|2026-12-20|3|"));

                // dos encargados seguidos: solo el ultimo
                string otra = Path.Combine(dir, "dos.txt"); int escritos = 0; ManualResetEventSlim suelta = new ManualResetEventSlim(false);
                RocolaOsEscribeDetras.AntesPrueba = r => suelta.Wait(5000);
                RocolaOsEscribeDetras.Guarda(cola, otra, () => { escritos++; File.WriteAllText(otra, "1"); }, e => { });
                Thread.Sleep(200);
                RocolaOsEscribeDetras.Guarda(cola, otra, () => { escritos++; File.WriteAllText(otra, "2"); }, e => { });
                RocolaOsEscribeDetras.Guarda(cola, otra, () => { escritos++; File.WriteAllText(otra, "3"); }, e => { });
                suelta.Set(); espera(); RocolaOsEscribeDetras.AntesPrueba = null;
                Si("de tres seguidos queda el ultimo (" + File.ReadAllText(otra) + ", " + escritos + " escrituras)", File.ReadAllText(otra) == "3" && escritos <= 2);

                // un fallo: se vuelve a intentar
                File.Delete(ruta); Directory.CreateDirectory(ruta);   // no se puede escribir encima de una carpeta
                RocolaOsDiarioNoche.Sono(t); Envejece();
                RocolaOsDiarioNoche.Guarda(false, cola);
                espera();
                Directory.Delete(ruta, true);
                Envejece();
                RocolaOsDiarioNoche.Guarda(false, cola);
                espera();
                Si("si falla, al minuto siguiente se escribe", File.Exists(ruta) && File.ReadAllText(ruta).Contains("N|2026-12-20|4|"));
            }
            catch (Exception ex) { Si("sin excepciones (" + ex.GetType().Name + ": " + ex.Message + ")", false); }
            finally { RocolaOsEscribeDetras.AntesPrueba = null; RocolaOsDiarioNoche.ReiniciaParaPrueba(null); try { Directory.Delete(dir, true); } catch { } }
            Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
        private static void Envejece() { RocolaOsDiarioNoche.GuardadoEnvejece(60001); }
    }
}
