// LA PRUEBA DE «CUANTO LE FALTA AL REPASO» (U2, 2-12-2026): `ROCOLA_OS=1 ROCOLA_DATOS=... ROCOLA_PANTALLA=fuera:64x64 rocola-xp --prueba-medida-repaso`.
// Pura sobre los milisegundos que se le dan (no mira el reloj de la maquina): el ritmo de las ultimas 6 horas, la frase que lee el dueno y la clave del
// mando. «Medir solo con la rocola libre» de verdad (con la rocola entera, la musica sonando y la cola) lo prueba la escena `repaso` de
// Pruebas/RocolaOs/cadena-nueva/prueba.sh.
using System;
using System.Globalization;

namespace Rocola
{
    internal static class RocolaOsMedidaRepasoPrueba
    {
        private static int bien, mal;
        private static void Es(bool ok, string que, string dato = "") { if (ok) bien++; else mal++; Console.WriteLine((ok ? "BIEN " : "MAL  ") + que + (dato.Length > 0 ? "  (" + dato + ")" : "")); }

        [System.Runtime.CompilerServices.ModuleInitializer]
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-medida-repaso", Corre); }

        private static int Corre(string[] a)
        {
            bien = mal = 0;
            try { Frases(); Ritmo(); DeUnDiaAOtro(); Libre(); Clave(); }
            catch (Exception ex) { Console.WriteLine("ERROR " + ex.GetType().Name + ": " + ex.Message + "\n" + ex.StackTrace); return 1; }
            Console.WriteLine((mal == 0 ? "TODO BIEN" : "HAY FALLOS") + ": " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

        // lo guardado al prender: el ultimo rato de ayer y el primero de hoy caen en el mismo cubo y pasan de 10 minutos; no se tira
        private static void DeUnDiaAOtro()
        {
            Console.WriteLine("== lo aprendido de un dia para otro");
            int m, m2; long a1, a2; string g = "";
            RocolaOsRepasoRitmo.Reinicia();
            long t = 600000L * 3;
            for (int i = 0; i < 590; i++) RocolaOsRepasoRitmo.Latido(t + i * 1000L, true);
            for (int i = 0; i < 100; i++) RocolaOsRepasoRitmo.Mide(t + 1000);
            g = RocolaOsRepasoRitmo.Guarda(t + 590000);
            RocolaOsRepasoRitmo.Reinicia(); RocolaOsRepasoRitmo.Carga(g, 20000);
            for (int i = 0; i < 570; i++) RocolaOsRepasoRitmo.Latido(20000 + i * 1000L, true);
            for (int i = 0; i < 50; i++) RocolaOsRepasoRitmo.Mide(21000);
            RocolaOsRepasoRitmo.Suma(590000, out m, out a1); g = RocolaOsRepasoRitmo.Guarda(590000);
            RocolaOsRepasoRitmo.Reinicia(); RocolaOsRepasoRitmo.Carga(g, 20000); RocolaOsRepasoRitmo.Suma(20000, out m2, out a2);
            Es(a1 > 605000 && m2 == m && a2 == a1 && m == 150, "un cubo con mas de 10 minutos se vuelve a leer entero", m2 + " medidas y " + a2 + " ms de " + m + " y " + a1);
            g = "";
            for (int d = 0; d < 14; d++)
            {
                RocolaOsRepasoRitmo.Reinicia(); RocolaOsRepasoRitmo.Carga(g, 20000);
                for (int i = 0; i < 3300; i++) RocolaOsRepasoRitmo.Latido(20000 + i * 1000L, true);
                g = RocolaOsRepasoRitmo.Guarda(20000 + 3300000L);
            }
            RocolaOsRepasoRitmo.Suma(20000 + 3300000L, out m, out a1);
            Es(a1 >= 6L * 3600000 - 600000 && RocolaOsRepasoRitmo.Vale(a1, true), "14 prendidas de 55 minutos juntan casi las 6 horas y ya dice cuanto falta", (a1 / 3600000.0).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " h");
            RocolaOsRepasoRitmo.Reinicia();
        }

        private static void Frases()
        {
            Console.WriteLine("== lo que lee el dueno");
            string[][] d =
            {
                new[] { "0.01", "un minuto" }, new[] { "0.05", "unos 3 minutos" }, new[] { "0.1", "unos 6 minutos" }, new[] { "0.2", "unos 10 minutos" }, new[] { "0.5", "unos 30 minutos" },
                new[] { "0.8", "unos 50 minutos" }, new[] { "0.9", "una hora" }, new[] { "1", "una hora" }, new[] { "1.4", "una hora" }, new[] { "1.6", "unas 2 horas" },
                new[] { "5", "unas 5 horas" }, new[] { "5.4", "unas 5 horas" }, new[] { "35", "unas 35 horas" }, new[] { "36", "unos 2 días" }, new[] { "47", "unos 2 días" },
                new[] { "48", "unos 2 días" }, new[] { "72", "unos 3 días" }, new[] { "24", "unas 24 horas" }, new[] { "480", "unos 20 días" }, new[] { "1440", "unos 60 días" }, new[] { "2000", "más de dos meses" },
            };
            foreach (string[] c in d)
                Es(RocolaOsRepasoRitmo.Dura(double.Parse(c[0], CultureInfo.InvariantCulture)) == c[1], "«" + c[0] + " h» se dice «" + c[1] + "»", "dice «" + RocolaOsRepasoRitmo.Dura(double.Parse(c[0], CultureInfo.InvariantCulture)) + "»");
            Es(RocolaOsRepasoRitmo.Texto(3120, 62.0, false, false) == "Faltan 3 120 canciones por medir: unos 2 días con la rocola como va hoy.", "3 120 canciones a 62 por hora: la frase del encargo", RocolaOsRepasoRitmo.Texto(3120, 62.0, false, false));
            Es(RocolaOsRepasoRitmo.Texto(3120, 600.0, false, false) == "Faltan 3 120 canciones por medir: unas 5 horas con la rocola como va hoy.", "3 120 a 600 por hora: «unas 5 horas»", RocolaOsRepasoRitmo.Texto(3120, 600.0, false, false));
            Es(RocolaOsRepasoRitmo.Texto(0, 0, false, false) == "Todas medidas.", "nada por medir: «Todas medidas.»");
            Es(RocolaOsRepasoRitmo.Texto(0, 100, true, false) == "Todas medidas.", "nada por medir (con ritmo): «Todas medidas.»");
            Es(RocolaOsRepasoRitmo.Texto(-1, 0, false, false) == "Aún no se sabe cuánto falta por medir.", "la lista aun se arma: no se dice cuanto falta");
            Es(RocolaOsRepasoRitmo.Texto(1, 0, false, false) == "Falta 1 canción por medir. Aún no se sabe cuánto tardará.", "una sola: en singular y sin ritmo, «Aún no se sabe cuánto tardará.»");
            Es(RocolaOsRepasoRitmo.Texto(500, 0, false, false) == "Faltan 500 canciones por medir. Aún no se sabe cuánto tardará.", "sin ritmo conocido no se inventa un tiempo");
            Es(RocolaOsRepasoRitmo.Texto(500, 0, true, true) == "Faltan 500 canciones por medir: esperan a que la rocola esté libre.", "con «solo libre», trabajo y ni una medida: lo dice");
            Es(RocolaOsRepasoRitmo.Texto(500, 0, false, true) == "Faltan 500 canciones por medir. Aún no se sabe cuánto tardará.", "sin «solo callada» y sin avance: no se echa la culpa a la musica");
        }

        private static void Libre()
        {
            Console.WriteLine("== con «solo libre», el tiempo no se dice antes de 5 horas prendida");
            Es(!RocolaOsRepasoRitmo.Vale(5 * 3600000 - 1000, true) && RocolaOsRepasoRitmo.Vale(5 * 3600000, true), "solo libre: desde las 5 horas");
            // media hora libre midiendo a 1 370 por hora y despues musica (nada): lo de la primera media hora solo, no se dice
            long t0 = 70L * 3600000, h = 3600000, t; int med; long act; double ph;
            RocolaOsRepasoRitmo.Reinicia();
            for (t = t0; t < t0 + h / 2; t += 1000) { RocolaOsRepasoRitmo.Latido(t, true); for (int i = 0; i < ((t - t0) / 1000 % 3 == 0 ? 2 : 0); i++) RocolaOsRepasoRitmo.Mide(t); }
            RocolaOsRepasoRitmo.Suma(t, out med, out act);
            Es(med == 1200 && !RocolaOsRepasoRitmo.Vale(act, true), "tras media hora libre no se dice tiempo (saldria «unos 2 dias» y es como un mes)", med + " medidas en " + act / 60000 + " min");
            for (; t < t0 + 4 * h; t += 1000) RocolaOsRepasoRitmo.Latido(t, true);
            RocolaOsRepasoRitmo.Suma(t, out med, out act);
            Es(!RocolaOsRepasoRitmo.Vale(act, true), "con 4 horas prendida, todavia no", act / 60000 + " min");
            // se guarda, se cierra, se prende al otro dia (otro reloj) y sigue la cuenta
            string guardado = RocolaOsRepasoRitmo.Guarda(t);
            RocolaOsRepasoRitmo.Reinicia();
            long t1 = 40000;   // recien prendido
            RocolaOsRepasoRitmo.Carga(guardado + "basura\n99\t1\t1\n-1\t5\t5\n", t1);
            int med2; long act2;
            RocolaOsRepasoRitmo.Suma(t1, out med2, out act2);
            Es(med2 == med && act2 == act, "lo guardado se lee igual al volver a prender (los renglones raros se saltan)", med2 + " medidas, " + act2 / 1000 + " s");
            for (t = t1; t < t1 + h + 600000; t += 1000) RocolaOsRepasoRitmo.Latido(t, true);
            RocolaOsRepasoRitmo.Suma(t, out med, out act);
            bool hay = RocolaOsRepasoRitmo.Ritmo(med, act, out ph) && RocolaOsRepasoRitmo.Vale(act, true);
            Es(hay && ph > 180 && ph < 280, "al otro dia ya se dice, contando la musica: unas 230 por hora y no 1 370", ph.ToString("0", CultureInfo.InvariantCulture) + " por hora, " + act / 60000 + " min");
            string frase = RocolaOsRepasoRitmo.Texto(81923, 229, true, false);
            Es(frase == "Faltan 81 923 canciones por medir: unas 360 horas de rocola prendida, como va hoy.", "se dice en horas prendida, no en dias de 24 h", frase);
            Es(RocolaOsRepasoRitmo.DuraPrendida(0.5) == "unos 30 minutos" && RocolaOsRepasoRitmo.DuraPrendida(9) == "unas 9 horas" && RocolaOsRepasoRitmo.DuraPrendida(9000) == "más de 2 000 horas", "horas prendida: poco, horas y muchisimo");
            RocolaOsRepasoRitmo.Reinicia();
            Es(RocolaOsRepasoRitmo.Vale(3 * 60000, false), "sin solo libre, como antes (3 minutos)");
            Es(RocolaOsMedidaTrabajo.HilosLibreDe(null, 2, 1) == 2 && RocolaOsMedidaTrabajo.HilosLibreDe("1", 2, 1) == 1 && RocolaOsMedidaTrabajo.HilosLibreDe(null, 4, 3) == 4 && RocolaOsMedidaTrabajo.HilosLibreDe("9", 2, 1) == 2, "libre: un hilo por nucleo (ROCOLA_CN_HILOS_LIBRE para las pruebas)");
        }
        private static void Ritmo()
        {
            Console.WriteLine("== el ritmo de las ultimas 6 horas");
            long t0 = 50L * 3600000, h = 3600000;
            RocolaOsRepasoRitmo.Reinicia();
            int med; long act; double ph;
            RocolaOsRepasoRitmo.Suma(t0, out med, out act);
            Es(med == 0 && act == 0 && !RocolaOsRepasoRitmo.Ritmo(med, act, out ph), "sin datos no hay ritmo");
            // una hora de trabajo con 30 canciones medidas (latidos de 1 s)
            for (long t = t0; t < t0 + h; t += 1000) { RocolaOsRepasoRitmo.Latido(t, true); if (((t - t0) / 1000) % 120 == 60) RocolaOsRepasoRitmo.Mide(t); }
            RocolaOsRepasoRitmo.Suma(t0 + h, out med, out act);
            bool hay = RocolaOsRepasoRitmo.Ritmo(med, act, out ph);
            Es(hay && med == 30 && Math.Abs(ph - 30.0) < 0.2, "una hora de trabajo con 30 medidas: 30 por hora", "medidas " + med + ", activo " + act / 1000 + " s, " + ph.ToString("0.00", CultureInfo.InvariantCulture) + " por hora");
            Es(RocolaOsRepasoRitmo.Texto(300, ph, false, false) == "Faltan 300 canciones por medir: unas 10 horas con la rocola como va hoy.", "300 por medir a 30 por hora: unas 10 horas", RocolaOsRepasoRitmo.Texto(300, ph, false, false));
            // dos horas sin trabajo pendiente (la rocola sin nada por medir o apagada) no bajan el ritmo; una hora CON trabajo y ninguna medida SI
            for (long t = t0 + h; t < t0 + 3 * h; t += 1000) RocolaOsRepasoRitmo.Latido(t, false);
            RocolaOsRepasoRitmo.Suma(t0 + 3 * h, out med, out act); RocolaOsRepasoRitmo.Ritmo(med, act, out ph);
            Es(Math.Abs(ph - 30.0) < 0.2, "dos horas SIN nada por medir no cambian el ritmo", ph.ToString("0.00", CultureInfo.InvariantCulture));
            for (long t = t0 + 3 * h; t < t0 + 4 * h; t += 1000) RocolaOsRepasoRitmo.Latido(t, true);   // una hora con trabajo y ninguna medida (esperando la rocola libre)
            RocolaOsRepasoRitmo.Suma(t0 + 4 * h, out med, out act); RocolaOsRepasoRitmo.Ritmo(med, act, out ph);
            Es(Math.Abs(ph - 15.0) < 0.2, "una hora CON trabajo y sin medir ninguna baja el ritmo a la mitad (15 por hora): asi cuenta la espera de «solo libre»", ph.ToString("0.00", CultureInfo.InvariantCulture));
            // pasadas 6 horas lo viejo sale de la cuenta
            RocolaOsRepasoRitmo.Suma(t0 + 12 * h, out med, out act);
            Es(med == 0 && act == 0 && !RocolaOsRepasoRitmo.Ritmo(med, act, out ph), "doce horas despues, lo de hace mas de 6 horas ya no cuenta: sin datos");
            // un latido atrasado no cuenta como trabajo (equipo dormido)
            RocolaOsRepasoRitmo.Reinicia();
            RocolaOsRepasoRitmo.Latido(t0, true); RocolaOsRepasoRitmo.Latido(t0 + 3 * h, true);
            RocolaOsRepasoRitmo.Suma(t0 + 3 * h, out med, out act);
            Es(act == 5000, "un latido que llega 3 horas tarde (equipo dormido) suma 5 s, no 3 horas", "suma " + act + " ms");
            // pocos datos: ni 5 medidas ni 3 minutos
            RocolaOsRepasoRitmo.Reinicia();
            for (long t = t0; t < t0 + 120000; t += 1000) { RocolaOsRepasoRitmo.Latido(t, true); }
            for (int i = 0; i < 9; i++) RocolaOsRepasoRitmo.Mide(t0 + 120000);
            RocolaOsRepasoRitmo.Suma(t0 + 120000, out med, out act);
            Es(!RocolaOsRepasoRitmo.Ritmo(med, act, out ph), "9 medidas en 2 minutos: aun no (hacen falta 3 minutos de trabajo)", med + " medidas, " + act / 1000 + " s");
            for (long t = t0 + 120000; t < t0 + 240000; t += 1000) { RocolaOsRepasoRitmo.Latido(t, true); }
            RocolaOsRepasoRitmo.Suma(t0 + 240000, out med, out act);
            Es(RocolaOsRepasoRitmo.Ritmo(med, act, out ph) && Math.Abs(ph - 135.0) < 1.5, "9 medidas en 4 minutos: 135 por hora", ph.ToString("0.0", CultureInfo.InvariantCulture));
            RocolaOsRepasoRitmo.Reinicia();
            for (long t = t0; t < t0 + 3600000; t += 1000) RocolaOsRepasoRitmo.Latido(t, true);
            RocolaOsRepasoRitmo.Mide(t0 + 1); RocolaOsRepasoRitmo.Mide(t0 + 2);
            RocolaOsRepasoRitmo.Suma(t0 + 3600000, out med, out act);
            Es(!RocolaOsRepasoRitmo.Ritmo(med, act, out ph), "2 medidas en una hora: aun no se dice nada (hacen falta 5)");
            RocolaOsRepasoRitmo.Reinicia();
        }

        private static void Clave()
        {
            Console.WriteLine("== la clave del mando");
            RocolaOsClave c = RocolaOs.ClaveDe("medida_solo_callada");
            Es(c != null && c.DeFabrica == "1" && c.EnVivo, "medida_solo_callada esta declarada, de fabrica 1 (decision del 29-12-2026) y vale en vivo");
            RocolaOsClave d = RocolaOs.ClaveDe("medida_hilos_libre");
            Es(d != null && d.DeFabrica == "2" && d.EnVivo && d.Vale("1") && !d.Vale("3") && !d.Vale("0"), "medida_hilos_libre: 1 o 2, de fabrica 2, vale en vivo");
            if (!RocolaOs.Activo) { Es(false, "esta parte necesita ROCOLA_OS=1"); return; }
            Es(RocolaOs.AjusteSiNo("medida_solo_callada"), "de fabrica el repaso espera a la rocola libre");
            Es(RocolaOs.PonAjuste("medida_solo_callada", "0") && !RocolaOs.AjusteSiNo("medida_solo_callada"), "se apaga con PonAjuste");
            RocolaOs.PonAjuste("medida_solo_callada", "1");
            Es(RocolaOs.AjusteSiNo("medida_solo_callada") && !RocolaOs.PonAjuste("medida_solo_callada", "2"), "se enciende, y un valor que no es 1 ni 0 no vale");
        }
    }
}
