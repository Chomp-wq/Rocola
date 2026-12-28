// LA PRUEBA DEL MODO FIESTA Y LAS 12 (la 59): rocola-xp --prueba-fiesta. Cuentas sin pantalla; los creditos con la rocola entera, en
// Pruebas/RocolaOs/fiesta/prueba.sh.
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsFiestaPruebaRegistra() { RocolaOsOrdenes.ConHilos("--prueba-fiesta", RocolaOsFiestaPrueba); }

        private static int RocolaOsFiestaPrueba(string[] args)
        {
            int mal = 0;
            Action<string, bool> si = (que, v) => { Console.WriteLine((v ? "BIEN  " : "MAL   ") + que); if (!v) mal++; };
            DateTime d(int dia, int h, int m) => new DateTime(2026, 12, dia, h, m, 0);
            si("hasta: empieza el 24 a las 21 -> el 25 a las 8", RocolaOsFiestaHastaDe(d(24, 21, 0)) == d(25, 8, 0));
            si("hasta: empieza el 25 a las 2 (mismo dia del negocio) -> el 25 a las 8", RocolaOsFiestaHastaDe(d(25, 2, 0)) == d(25, 8, 0));
            si("hasta: empieza a las 7:30 -> la manana siguiente", RocolaOsFiestaHastaDe(d(25, 7, 30)) == d(26, 8, 0));
            // un apagon o un reinicio a media fiesta: sigue; prenderla otro dia: ya no
            si("apagon el 24 a las 21:10, 23:59 y el 25 a las 0:05, 3:30 y 6:59: la fiesta del 24 sigue", Array.TrueForAll(new[] { d(24, 21, 10), d(24, 23, 59), d(25, 0, 5), d(25, 3, 30), d(25, 6, 59) }, x => RocolaOsFiestaDeEsteDia(x, RocolaOsFiestaHastaDe(d(24, 21, 0)))));
            si("y si empezo pasada la medianoche (el 25 a la 1), un apagon a las 2 tampoco la quita", RocolaOsFiestaDeEsteDia(d(25, 2, 0), RocolaOsFiestaHastaDe(d(25, 1, 0))));
            si("prendida el 25 a las 7:30 o a las 19:00: la del 24 ya no", !RocolaOsFiestaDeEsteDia(d(25, 7, 30), d(25, 8, 0)) && !RocolaOsFiestaDeEsteDia(d(25, 19, 0), d(25, 8, 0)));

            string antes = RocolaOs.Ajuste(RocolaOsFiestaClaveHasta) ?? "";
            RocolaOs.PonAjuste(RocolaOsFiestaClaveHasta, "");
            si("sin fiesta: la noche de las 23:45 es de noche", RocolaOsNocheEnRango(d(21, 23, 45), 22, 7) == true && !RocolaOsFiestaVa);
            RocolaOs.PonAjuste(RocolaOsFiestaClaveHasta, DateTime.Now.AddHours(3).ToString("yyyy-MM-dd HH:mm"));
            si("con fiesta: ni a las 23:45 ni a la 1:30 es de noche", RocolaOsFiestaVa && RocolaOsNocheEnRango(d(21, 23, 45), 22, 7) == false && RocolaOsNocheEnRango(d(22, 1, 30), 22, 7) == false);
            RocolaOs.PonAjuste(RocolaOsFiestaClaveHasta, DateTime.Now.AddMinutes(-2).ToString("yyyy-MM-dd HH:mm"));
            si("con la hora pasada ya no hay fiesta", !RocolaOsFiestaVa && RocolaOsNocheEnRango(d(21, 23, 45), 22, 7) == true);
            RocolaOs.PonAjuste(RocolaOsFiestaClaveHasta, antes);

            // prender sin hora con el infinito encendido y apagada con el boton otro dia: empieza apagado y la marca se borra; la fiesta no se toca
            string infAntes = RocolaOs.Ajuste(RocolaOsInfClaveOn) ?? "", marca = RocolaOs.Datos(RocolaOsFiestaArchivoApagada);
            RocolaOs.PonAjuste(RocolaOsInfClaveOn, "1"); RocolaOs.PonAjuste(RocolaOsFiestaClaveHasta, "2026-12-25 08:00");
            System.IO.File.WriteAllText(marca, "2026-12-24\n"); RocolaOsFiestaAlPrenderSinHora(new DateTime(2000, 1, 1, 0, 1, 0));
            si("sin hora y apagada con el boton: el infinito empieza apagado, la marca se borra y la fiesta sigue pendiente", !RocolaOs.AjusteSiNo(RocolaOsInfClaveOn) && !System.IO.File.Exists(marca) && RocolaOs.Ajuste(RocolaOsFiestaClaveHasta) == "2026-12-25 08:00");
            RocolaOs.PonAjuste(RocolaOsInfClaveOn, "1"); RocolaOsFiestaAlPrenderSinHora(new DateTime(2000, 1, 1, 0, 1, 0));
            si("sin hora y sin marca (un corte de luz): el infinito sigue", RocolaOs.AjusteSiNo(RocolaOsInfClaveOn));
            RocolaOs.PonAjuste(RocolaOsInfClaveOn, infAntes); RocolaOs.PonAjuste(RocolaOsFiestaClaveHasta, antes);

            // el animo Fiesta: sube dos horas y despues va por olas, sin salirse
            double[] sube = new double[5]; for (int i = 0; i < 5; i++) sube[i] = RocolaOsInfObjetivoFiesta(0.5, i * 0.5, 0, 0);
            si("animo Fiesta: sube en las primeras 2 horas (" + string.Join(" ", Array.ConvertAll(sube, x => x.ToString("0.00"))) + ")", sube[4] > sube[2] && sube[2] > sube[0] && sube[4] - sube[0] > 0.1);
            double[] ola = new double[12]; for (int i = 0; i < 12; i++) ola[i] = RocolaOsInfObjetivoFiesta(0.5, 3, i, 0);
            bool olas = true; for (int i = 0; i < 12; i += 6) olas &= ola[i] < ola[i + 1] && ola[i + 1] < ola[i + 2] && ola[i + 2] < ola[i + 3] && ola[i + 4] < ola[i + 3] - 0.15 && ola[i + 4] < ola[i];
            si("animo Fiesta: olas de 4 subiendo y 2 de descanso (" + string.Join(" ", Array.ConvertAll(ola, x => x.ToString("0.00"))) + ")", olas);
            bool dentro = true; foreach (double b in new[] { -1.0, 0.05, 0.95 }) for (int i = 0; i < 12; i++) { double t = RocolaOsInfObjetivoFiesta(b, 5, i, 0.25); dentro &= t >= 0.35 && t <= 0.92; }
            si("animo Fiesta: siempre entre 0.35 y 0.92", dentro);

            // las 12 de Nochebuena
            DateTime doce = new DateTime(2026, 12, 25, 0, 0, 0); int cuenta;
            si("las 12: los fuegos del 25-12 a las 00:00 duran 40 s; los de Ano Nuevo, 4 min", RocolaOsDoce.Dura(doce) == 40 && RocolaOsDoce.Dura(new DateTime(2027, 1, 1)) == 240);
            si("las 12: el 24 a las 23:59:50 ya estan anunciados", RocolaOsCalendario.ProximosFuegos(new DateTime(2026, 12, 24, 23, 59, 50), null, out cuenta) == doce && cuenta == 0);
            si("las 12: pueden salir hasta las 00:10 (si alguien elegia a las 12); a las 00:10:41 ya no", RocolaOsCalendario.ProximosFuegos(doce.AddMinutes(9), null, out cuenta) == doce && RocolaOsCalendario.ProximosFuegos(doce.AddSeconds(641), null, out cuenta) != doce);
            si("las 12: la navidena solo de 00:00 a 03:00 del 25", RocolaOsDoceHora(doce) && RocolaOsDoceHora(doce.AddHours(2.9)) && !RocolaOsDoceHora(doce.AddMinutes(-1)) && !RocolaOsDoceHora(doce.AddHours(3)));

            // los topes del celular del dueno
            bool eraEnc = TelCuerpoEncargado;
            TelCuerpoEncargado = false; int td = TfMinutoMax; TelCuerpoEncargado = true; int te = TfMinutoMax; TelCuerpoEncargado = eraEnc;
            si("tope por minuto: el dueno ninguno y un encargado " + RocolaOsTelefonoPedir.PorMinuto, td == 0 && te == RocolaOsTelefonoPedir.PorMinuto);
            Console.WriteLine(mal == 0 ? "PRUEBA FIESTA: TODO BIEN" : "PRUEBA FIESTA: " + mal + " MAL");
            return mal;
        }
    }
}
