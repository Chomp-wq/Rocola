// LA ORDEN DE PRUEBA DE PEDIR DESDE EL TELEFONO (la 55, encargo TF; RocolaOs.TelefonoPedir.cs):
//   ROCOLA_OS=1 ROCOLA_DATOS=CARPETA ROCOLA_RUN=CARPETA2 ROCOLA_PANTALLA=fuera:64x64 rocola-xp --prueba-telefono-pedir
// Cuentas sin pantalla ni red: la clave esta declarada y APAGADA de fabrica; el tope de 6 por minuto por telefono (y que una puesta que no entro no lo gasta); la cuenta de las pedidas de
// Spotify que puso un telefono (el nucleo no devuelve su credito, una sola vez por cada una); y el diario de la noche: las puestas desde el telefono se guardan aparte, sin tocar el archivo
// si no hubo ninguna (el mismo texto de antes) y se leen de vuelta.
using System;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsTelefonoPedirPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-telefono-pedir", a => Corre()); }

        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }

        private static int Corre()
        {
            Si("Rocola OS encendido (hay que correr con ROCOLA_OS=1)", RocolaOs.Activo);
            Si("ROCOLA_DATOS puesto (carpeta de prueba, no la de verdad)", !Form1.CarpetaDatos.StartsWith("/rocola", StringComparison.Ordinal));
            if (mal > 0) return Cierra();
            RocolaOsClave c = RocolaOs.ClaveDe(RocolaOsTelefonoPedir.Clave);
            Si("la clave telefono_pedir esta declarada y de fabrica en 1 (FAB2, 16-12-2026)", c != null && c.DeFabrica == "1");
            Si("sin ningun valor guardado, la funcion esta activa", RocolaOsTelefonoPedir.Activa);
            RocolaOs.PonAjuste(RocolaOsTelefonoPedir.Clave, "0");   // el resto de la prueba parte de la funcion apagada, como antes
            Tope(); Spotify(); Diario();
            return Cierra();
        }
        private static int Cierra() { Console.WriteLine(bien + " bien y " + mal + " mal"); return mal == 0 ? 0 : 1; }

        private static void Tope()
        {
            int q; bool todas = true;
            for (int i = 0; i < RocolaOsTelefonoPedir.PorMinuto; i++) todas &= RocolaOsTelefonoPedir.PasaTope("A", out q);
            Si("el tope: las primeras " + RocolaOsTelefonoPedir.PorMinuto + " del minuto de un telefono pasan", todas);
            Si("el tope: la siguiente no pasa y no quedan", !RocolaOsTelefonoPedir.PasaTope("A", out q) && q == 0);
            Si("el tope: otro telefono tiene el suyo", RocolaOsTelefonoPedir.PasaTope("B", out q) && q == RocolaOsTelefonoPedir.PorMinuto - 1);
            RocolaOsTelefonoPedir.DevuelveTope("A");
            Si("el tope: una que no entro no gasta el tope (devolverlo deja pasar una mas)", RocolaOsTelefonoPedir.PasaTope("A", out q));
        }

        private static void Spotify()
        {
            const string u = "spotify:track:abcDEF123";
            Si("Spotify: una uri que nadie puso desde un telefono no se cuenta", !RocolaOsTelefonoPedir.TomaPuestaDelTelefono(u));
            RocolaOsTelefonoPedir.SpPuesta(u, 1);
            Si("Spotify: la que puso un telefono se reconoce una vez (su credito no se devuelve)", RocolaOsTelefonoPedir.TomaPuestaDelTelefono(u));
            Si("Spotify: ... y solo una vez", !RocolaOsTelefonoPedir.TomaPuestaDelTelefono(u));
            RocolaOsTelefonoPedir.SpPuesta(u, 1); RocolaOsTelefonoPedir.SpPuesta(u, 1);
            Si("Spotify: dos puestas de la misma uri se cuentan dos veces", RocolaOsTelefonoPedir.TomaPuestaDelTelefono(u) && RocolaOsTelefonoPedir.TomaPuestaDelTelefono(u) && !RocolaOsTelefonoPedir.TomaPuestaDelTelefono(u));
            RocolaOsTelefonoPedir.SpPuesta(u, 1); RocolaOsTelefonoPedir.SpPuesta(u, -1);
            Si("Spotify: una puesta que no entro (credito quitado) se olvida y no queda nada pendiente", RocolaOsTelefonoPedir.SpPuestasPendientes == 0);
        }

        private static void Diario()
        {
            string carpeta = Path.Combine(Path.GetTempPath(), "rocola-tf-" + Environment.ProcessId.ToString(CultureInfo.InvariantCulture));
            Directory.CreateDirectory(carpeta);
            try
            {
                RocolaOsDiarioNoche.CarpetaPrueba = carpeta;
                RocolaOsDiarioNoche.Sono(DateTime.Now);
                RocolaOsDiarioNoche.Guarda(true);
                string antes = File.ReadAllText(Path.Combine(carpeta, RocolaOsDiarioNoche.Archivo));
                Si("el diario sin puestas del telefono: la linea no lleva campo nuevo (13 campos, como antes)", antes.TrimEnd().Split('\n')[1].Split('|').Length == 13);
                RocolaOsDiarioNoche.DesdeTelefono(); RocolaOsDiarioNoche.DesdeTelefono();
                RocolaOsDiarioNoche.Guarda(true);
                string desp = File.ReadAllText(Path.Combine(carpeta, RocolaOsDiarioNoche.Archivo));
                string[] c = desp.TrimEnd().Split('\n')[1].Split('|');
                Si("el diario con dos puestas: un campo mas al final con un 2 (los 13 de antes siguen igual)", c.Length == 14 && c[13] == "2" && string.Join("|", c, 0, 13) == antes.TrimEnd().Split('\n')[1]);
                RocolaOsDiarioNoche.Noche n = RocolaOsDiarioNoche.Noches()[0];
                Si("el diario: la noche de hoy cuenta 2 desde el telefono y 0 monedas", n.DesdeTel == 2 && n.Monedas == 0);
            }
            finally { RocolaOsDiarioNoche.CarpetaPrueba = null; try { Directory.Delete(carpeta, true); } catch { } }
        }
    }
}
