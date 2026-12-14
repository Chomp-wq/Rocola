// `rocola-xp --prueba-bitacora-firme` (la 55, B1, 14-12-2026; RocolaOs.BitacoraFirme.cs): que la bitacora se mande al disco cada pocos segundos y
// lo importante al momento, y que los ceros de un apagon se quiten con un renglon que lo dice. Usa una carpeta temporal propia (no necesita
// ROCOLA_OS ni datos) y la borra al acabar. No puede comprobar que el disco de verdad recibio los datos (eso solo un apagon en el A4): comprueba
// que se pidio (fsync) cuando toca.
using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsBitacoraFirmePrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-bitacora-firme", Corre); }   // (con hilos: espera al reloj)

        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }

        private static int Corre(string[] a)
        {
            string dir = Path.Combine(Path.GetTempPath(), "rocola-bitacora-firme-" + Guid.NewGuid().ToString("N"));
            int antes = RocolaOsBitacoraFirme.CadaMs;
            try { Directory.CreateDirectory(dir); Ceros(dir); Tiempos(dir); PorBitacora(dir); }
            catch (Exception ex) { Si("sin excepciones (" + ex.GetType().Name + ": " + ex.Message + ")", false); }
            finally { RocolaOsBitacoraFirme.CadaMs = antes; RocolaOsBitacoraFirme.Reinicia(); try { Directory.Delete(dir, true); } catch { } }
            Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

        private static byte[] ConCeros(string texto, int ceros)
        {
            byte[] t = Encoding.UTF8.GetBytes(texto); byte[] b = new byte[t.Length + ceros];
            Array.Copy(t, b, t.Length); return b;
        }

        private static void Ceros(string dir)
        {
            RocolaOsBitacoraFirme.Reinicia();
            // lo del bar: la bitacora acaba en 419 bytes en cero
            string r = Path.Combine(dir, "rocola_os_bitacora.txt");
            File.WriteAllBytes(r, ConCeros("2026-12-06 20:03:10  [teclas] moneda\n", 419));
            RocolaOsBitacoraFirme.Pega(r, "2026-12-06 23:44:02  [arranque] hola\n");
            string s = File.ReadAllText(r);
            Si("los 419 ceros se quitaron (" + RocolaOsBitacoraFirme.CerosQuitados + ")", s.IndexOf('\0') < 0 && RocolaOsBitacoraFirme.CerosQuitados == 419);
            Si("queda lo de antes, el renglon del apagon y lo nuevo, en ese orden", s.StartsWith("2026-12-06 20:03:10  [teclas] moneda\n(419 bytes en cero", StringComparison.Ordinal)
                && s.EndsWith("no llego al disco)\n2026-12-06 23:44:02  [arranque] hola\n", StringComparison.Ordinal));
            RocolaOsBitacoraFirme.Pega(r, "otra\n");
            Si("solo se mira la primera vez de la sesion", File.ReadAllText(r).EndsWith("hola\notra\n", StringComparison.Ordinal));
            // cortada a media linea y con los finales de rocola_diagnostico.txt
            string d = Path.Combine(dir, "rocola_diagnostico.txt");
            File.WriteAllBytes(d, ConCeros("20:03:10.123  medio renglo", 30));
            RocolaOsBitacoraFirme.Pega(d, "23:44:02.000  hola\r\n");
            Si("a media linea: el renglon del apagon empieza en su propia linea, con \\r\\n", File.ReadAllText(d) == "20:03:10.123  medio renglo\r\n(30 bytes en cero al final de esta bitacora, ya quitados: lo ultimo que se escribio antes de un apagon no llego al disco)\r\n23:44:02.000  hola\r\n");
            // todo en cero (el archivo entero se perdio)
            string z = Path.Combine(dir, "rocola_incompatibles.txt");
            File.WriteAllBytes(z, new byte[100]);
            RocolaOsBitacoraFirme.Pega(z, "x\n");
            Si("un archivo todo en cero queda con el renglon y lo nuevo", File.ReadAllText(z).StartsWith("(100 bytes en cero", StringComparison.Ordinal) && File.ReadAllText(z).EndsWith(")\nx\n", StringComparison.Ordinal));
            // sin ceros no se toca
            string l = Path.Combine(dir, "limpia.txt");
            File.WriteAllText(l, "a\n");
            RocolaOsBitacoraFirme.Pega(l, "b\n");
            Si("sin ceros no se anade nada", File.ReadAllText(l) == "a\nb\n");
            string nuevo = Path.Combine(dir, "nueva.txt");
            RocolaOsBitacoraFirme.Pega(nuevo, "c\n");
            Si("un archivo que no existe se crea, como File.AppendAllText (sin marca UTF-8)", File.ReadAllBytes(nuevo).Length == 2);
        }

        private static void Tiempos(string dir)
        {
            RocolaOsBitacoraFirme.Reinicia();
            RocolaOsBitacoraFirme.CadaMs = 400;
            string r = Path.Combine(dir, "t_bitacora.txt");
            RocolaOsBitacoraFirme.Pega(r, "1\n");
            Si("la primera vez se manda al disco en el acto", RocolaOsBitacoraFirme.Firmes == 1 && RocolaOsBitacoraFirme.Sucios == 0);
            RocolaOsBitacoraFirme.Pega(r, "2\n"); RocolaOsBitacoraFirme.Pega(r, "3\n");
            Si("lo de enseguida espera al reloj (no un fsync por renglon)", RocolaOsBitacoraFirme.Firmes == 1 && RocolaOsBitacoraFirme.Sucios == 1);
            Thread.Sleep(1200);
            Si("el reloj lo manda al disco cuando se cumple el plazo", RocolaOsBitacoraFirme.Firmes == 2 && RocolaOsBitacoraFirme.Sucios == 0);
            Thread.Sleep(600);
            Si("sin escrituras el reloj no vuelve a despertar", RocolaOsBitacoraFirme.Firmes == 2);
            RocolaOsBitacoraFirme.Pega(r, "4\n");
            Si("pasado el plazo, lo siguiente va al disco en el acto", RocolaOsBitacoraFirme.Firmes == 3 && RocolaOsBitacoraFirme.Sucios == 0);
            RocolaOsBitacoraFirme.Pega(r, "2026-12-14 04:00:00  [sonido] FALLO en salida: x\n");
            Si("un FALLO va al disco en el acto aunque no se cumpla el plazo", RocolaOsBitacoraFirme.Firmes == 4);
            string e = Path.Combine(dir, "rocola_error.txt");
            RocolaOsBitacoraFirme.Pega(e, "a\n"); RocolaOsBitacoraFirme.Pega(e, "b\n");
            Si("rocola_error.txt siempre en el acto", RocolaOsBitacoraFirme.Firmes == 6);
            Si("lo escrito esta completo", File.ReadAllText(r) == "1\n2\n3\n4\n2026-12-14 04:00:00  [sonido] FALLO en salida: x\n");
        }

        private static void PorBitacora(string dir)
        {
            // el camino de verdad: Bitacora.Apunta -> su hilo -> Pega (g1204)
            RocolaOsBitacoraFirme.Reinicia();
            RocolaOsBitacoraFirme.CadaMs = 5000;
            string r = Path.Combine(dir, "por_bitacora.txt");
            File.WriteAllBytes(r, ConCeros("viejo\n", 7));
            Bitacora.Apunta(r, 262144, "nuevo\n");
            Bitacora.Vacia(2000);
            Thread.Sleep(200);
            Si("Bitacora.Apunta pasa por aqui (ceros quitados y mandado al disco)", File.ReadAllText(r) == "viejo\n(7 bytes en cero al final de esta bitacora, ya quitados: lo ultimo que se escribio antes de un apagon no llego al disco)\nnuevo\n"
                && RocolaOsBitacoraFirme.Firmes >= 1);
        }
    }
}
