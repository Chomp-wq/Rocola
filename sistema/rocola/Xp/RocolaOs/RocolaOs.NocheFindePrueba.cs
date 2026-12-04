// LA PRUEBA DEL OTRO HORARIO DE VIERNES Y SABADO (U2, 2-12-2026): `ROCOLA_OS=1 ROCOLA_DATOS=... ROCOLA_PANTALLA=fuera:64x64 rocola-xp --prueba-noche-finde`.
// La cuenta es pura (la fecha y las horas entran como datos: no se toca el reloj de la maquina). Comprueba: los casos del encargo (jueves 23:00, viernes
// 22:45 y 23:45, sabado 01:30 y 12:01, domingo 00:30, 01:30 y 23:00, lunes 02:00...), que con el horario apagado sale EXACTAMENTE la cuenta de antes
// en cada minuto de una semana, que a mediodia no hay escalon con ninguna hora de la ventana, que un cambio de horario «raro» va por el avance de
// siempre (sin saltos), y el camino de verdad (rocola_os.txt, EsDeNoche/EsMadrugada por los ganchos g235 y g710).
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Rocola
{
    internal static class RocolaOsNocheFindePrueba
    {
        private static int bien, mal;
        private static void Es(bool ok, string que, string dato = "") { if (ok) bien++; else mal++; Console.WriteLine((ok ? "BIEN " : "MAL  ") + que + (dato.Length > 0 ? "  (" + dato + ")" : "")); }

        // la cuenta de ANTES (la de XP + g235: noche_desde y sus minutos; madrugada desde noche_madrugada_desde), copiada aqui para comparar
        private static bool NocheDeAntes(DateTime t, int desde, int min, int hasta)
        {
            int a = desde * 60 + min, b = hasta * 60, h = t.Hour * 60 + t.Minute;
            if (a == b) return false;
            if (a < b) return h >= a && h < b;
            return h >= a || h < b;
        }
        private static bool HoraEn(int h, int a, int b) { if (a == b) return false; if (a < b) return h >= a && h < b; return h >= a || h < b; }
        private static bool MadrugadaDeAntes(DateTime t, int desde, int min, int hasta, int mad) { return NocheDeAntes(t, desde, min, hasta) && HoraEn(t.Hour, mad, hasta); }

        // (22:30 de noche de siempre, madrugada 1; 23:30 y madrugada 2 de viernes y sabado; acaba a las 7)
        private static bool N(DateTime t, bool finde) { return RocolaOsNocheHorario.EnNoche(t, finde, 22, 30, 23, 30, 7); }
        private static bool M(DateTime t, bool finde) { return RocolaOsNocheHorario.EnMadrugada(t, finde, 22, 30, 23, 30, 7, 1, 2); }
        private static DateTime T(int dia, int h, int m) { return new DateTime(2026, 12, dia, h, m, 0); }   // el 2-12-2026 es miercoles: 3 jueves, 4 viernes, 5 sabado, 6 domingo, 7 lunes

        private static void Caso(string nombre, DateTime t, bool nocheCon, bool madCon, bool nocheSin, bool madSin)
        {
            Es(N(t, true) == nocheCon && M(t, true) == madCon && N(t, false) == nocheSin && M(t, false) == madSin,
                nombre + " (" + t.ToString("ddd HH:mm", CultureInfo.InvariantCulture) + "): con el otro horario noche " + (nocheCon ? "si" : "no") + ", madrugada " + (madCon ? "si" : "no") + "; sin el, noche " + (nocheSin ? "si" : "no") + ", madrugada " + (madSin ? "si" : "no"),
                "da noche " + N(t, true) + "/" + M(t, true) + " y sin el " + N(t, false) + "/" + M(t, false));
        }

        internal static int Corre(string[] a)
        {
            bien = mal = 0;
            try { Cuentas(); Semana(); Mediodia(); Escalones(); DeVerdad(); }
            catch (Exception ex) { Console.WriteLine("ERROR " + ex.GetType().Name + ": " + ex.Message + "\n" + ex.StackTrace); return 1; }
            Console.WriteLine((mal == 0 ? "TODO BIEN" : "HAY FALLOS") + ": " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }

        private static void Cuentas()
        {
            Console.WriteLine("== los casos (noche con el otro horario, madrugada con el otro horario, noche y madrugada de siempre)");
            //   nombre                                   cuando       noche  mad    noche0 mad0
            Caso("jueves 23:00 (noche de entre semana)",   T(3, 23, 0),  true,  false, true,  false);
            Caso("jueves 22:15 (aun de dia)",              T(3, 22, 15), false, false, false, false);
            Caso("viernes 00:30 (noche del jueves)",       T(4, 0, 30),  true,  false, true,  false);
            Caso("viernes 01:30 (noche del jueves)",       T(4, 1, 30),  true,  true,  true,  true);
            Caso("viernes 22:45 (aun no: empieza 23:30)",  T(4, 22, 45), false, false, true,  false);
            Caso("viernes 23:15",                          T(4, 23, 15), false, false, true,  false);
            Caso("viernes 23:45 (noche del viernes)",      T(4, 23, 45), true,  false, true,  false);
            Caso("sabado 00:45",                           T(5, 0, 45),  true,  false, true,  false);
            Caso("sabado 01:30 (aun no es madrugada)",     T(5, 1, 30),  true,  false, true,  true);
            Caso("sabado 02:00 (madrugada del viernes)",   T(5, 2, 0),   true,  true,  true,  true);
            Caso("sabado 06:59",                           T(5, 6, 59),  true,  true,  true,  true);
            Caso("sabado 07:00 (acaba)",                   T(5, 7, 0),   false, false, false, false);
            Caso("sabado 12:01 (de dia)",                  T(5, 12, 1),  false, false, false, false);
            Caso("sabado 22:45 (aun no: empieza 23:30)",   T(5, 22, 45), false, false, true,  false);
            Caso("sabado 23:45 (noche del sabado)",        T(5, 23, 45), true,  false, true,  false);
            Caso("domingo 00:30",                          T(6, 0, 30),  true,  false, true,  false);
            Caso("domingo 01:30",                          T(6, 1, 30),  true,  false, true,  true);
            Caso("domingo 02:30 (madrugada del sabado)",   T(6, 2, 30),  true,  true,  true,  true);
            Caso("domingo 12:00",                          T(6, 12, 0),  false, false, false, false);
            Caso("domingo 22:20 (aun de dia)",             T(6, 22, 20), false, false, false, false);
            Caso("domingo 23:00 (noche de entre semana)",  T(6, 23, 0),  true,  false, true,  false);
            Caso("lunes 01:30 (noche del domingo)",        T(7, 1, 30),  true,  true,  true,  true);
            Caso("lunes 02:00 (noche del domingo)",        T(7, 2, 0),   true,  true,  true,  true);
            Es(RocolaOsNocheHorario.EsNocheDeFinde(T(4, 11, 59)) == false && RocolaOsNocheHorario.EsNocheDeFinde(T(4, 12, 0)) == true
               && RocolaOsNocheHorario.EsNocheDeFinde(T(6, 11, 59)) == true && RocolaOsNocheHorario.EsNocheDeFinde(T(6, 12, 0)) == false,
               "la noche del viernes va del viernes a mediodia al sabado a mediodia, la del sabado hasta el domingo a mediodia");
            Es(!RocolaOsNocheHorario.EsNocheDeFinde(DateTime.MinValue) && RocolaOsNocheHorario.EsNocheDeFinde(DateTime.MaxValue) == (DateTime.MaxValue.DayOfWeek == DayOfWeek.Friday || DateTime.MaxValue.DayOfWeek == DayOfWeek.Saturday),
               "los extremos del calendario no truenan");
        }

        // con el horario apagado, cada minuto de dos semanas sale IGUAL que la cuenta de antes (con varias horas de noche y de madrugada)
        private static void Semana()
        {
            Console.WriteLine("== el horario apagado es la cuenta de siempre (cada minuto de 14 dias)");
            int[][] combos = { new[] { 22, 30, 7, 1 }, new[] { 22, 0, 7, 1 }, new[] { 23, 30, 7, 2 }, new[] { 20, 0, 7, 22 }, new[] { 1, 0, 7, 3 }, new[] { 22, 30, 6, 23 } };
            DateTime ini = new DateTime(2026, 12, 3, 0, 0, 0);
            foreach (int[] c in combos)
            {
                long distintos = 0, minutos = 0;
                for (DateTime t = ini; t < ini.AddDays(14); t = t.AddMinutes(1))
                {
                    minutos++;
                    bool n = RocolaOsNocheHorario.EnNoche(t, false, c[0], c[1], 17, 7, c[2]) , n0 = NocheDeAntes(t, c[0], c[1], c[2]);
                    bool m = RocolaOsNocheHorario.EnMadrugada(t, false, c[0], c[1], 17, 7, c[2], c[3], 5), m0 = MadrugadaDeAntes(t, c[0], c[1], c[2], c[3]);
                    if (n != n0 || m != m0) distintos++;
                }
                Es(distintos == 0, "con noche " + c[0] + ":" + c[1].ToString("00") + " a las " + c[2] + " y madrugada " + c[3] + ": " + minutos + " minutos iguales a la cuenta de antes", distintos + " distintos");
            }
            // con el horario encendido, las noches que no son de viernes ni sabado salen igual que sin el
            long fuera = 0, dentro = 0;
            for (DateTime t = ini; t < ini.AddDays(14); t = t.AddMinutes(1))
            {
                bool de = RocolaOsNocheHorario.EsNocheDeFinde(t);
                bool igual = N(t, true) == N(t, false) && M(t, true) == M(t, false);
                if (!de && !igual) fuera++;
                if (de && !igual) dentro++;
            }
            Es(fuera == 0, "con el otro horario, las demas noches (domingo a jueves) salen como siempre", fuera + " minutos distintos");
            Es(dentro > 0, "con el otro horario, las de viernes y sabado SI cambian", dentro + " minutos distintos en 14 dias");
            // y cada noche de viernes/sabado empieza a las 23:30 y su madrugada a las 2
            bool ok = true; string malo = "";
            for (int dia = 4; dia <= 18; dia++)
            {
                DateTime d = new DateTime(2026, 12, dia);
                bool finde = d.DayOfWeek == DayOfWeek.Friday || d.DayOfWeek == DayOfWeek.Saturday;
                DateTime n1 = d.AddHours(23).AddMinutes(29), n2 = d.AddHours(23).AddMinutes(30), m1 = d.AddDays(1).AddHours(1).AddMinutes(59), m2 = d.AddDays(1).AddHours(2);
                bool sale = finde ? (!N(n1, true) && N(n2, true) && N(m1, true) && !M(m1, true) && M(m2, true))
                                  : (N(n1, true) && N(n2, true) && M(m1, true) && M(m2, true));   // (entre semana ya es de noche a las 23:29 y madrugada a la 1:59)
                if (!sale) { ok = false; malo += " " + d.ToString("ddd d", CultureInfo.InvariantCulture); }
            }
            Es(ok, "cada viernes y sabado de dos semanas: la noche empieza a las 23:30 (23:29 no) y la madrugada a las 2:00 (1:59 no); los demas dias, como siempre", malo);
        }

        // a mediodia (de dia) no hay escalon con ninguna hora de la ventana (noche de las 20:00 a la 1:00 en media hora, madrugada de las 22 a las 6)
        private static void Mediodia()
        {
            Console.WriteLine("== el cambio de un horario al otro (mediodia) no da escalon");
            long cambios = 0, probados = 0;
            for (int hn = 20; hn <= 25; hn++)
                for (int mn = 0; mn <= 30; mn += 30)
                {
                    if (hn == 25 && mn == 30) continue;
                    for (int hf = 20; hf <= 25; hf++)
                        for (int mf = 0; mf <= 30; mf += 30)
                        {
                            if (hf == 25 && mf == 30) continue;
                            probados++;
                            for (int dia = 3; dia <= 9; dia++)
                                for (int h = 11; h <= 12; h++)
                                    for (int m = 0; m < 60; m++)
                                    {
                                        DateTime t = new DateTime(2026, 12, dia, h, m, 0);
                                        if (RocolaOsNocheHorario.EnNoche(t, true, hn % 24, mn, hf % 24, mf, 7)) cambios++;
                                    }
                        }
                }
            Es(cambios == 0, "con " + probados + " parejas de horarios de la ventana (noche 20:00 a 1:00 los dos), entre las 11:00 y las 12:59 de cualquier dia nunca es de noche: el cambio de horario cae de dia", cambios + " minutos de noche");
        }

        // un horario RARO (a mano en el archivo: la noche del fin de semana empieza a las 10:00): «es de noche» cambia a mediodia; el avance de la noche (el que
        // mueve el volumen) lo sigue por AvanzaAvance: baja en una hora y sube en 20 s, nunca de golpe
        private static void Escalones()
        {
            Console.WriteLine("== un horario raro no da escalon de volumen (el avance de siempre)");
            DateTime ini = new DateTime(2026, 12, 3, 0, 0, 0);
            double av = 0, ant = 0, maxSube = 0, maxBaja = 0; int vueltas = 0, flips = 0; bool antes = false;
            for (DateTime t = ini; t < ini.AddDays(8); t = t.AddSeconds(1))
            {
                bool n = RocolaOsNocheHorario.EnNoche(t, true, 22, 30, 10, 0, 7);
                if (n != antes && t != ini) flips++;
                antes = n;
                av = Form1.AvanzaAvance(av, n, 1000); vueltas++;
                double d = av - ant; ant = av;
                if (d > maxSube) maxSube = d; if (-d > maxBaja) maxBaja = -d;
            }
            double topeSube = 1000.0 / Form1.NocheBajadaMs + 1e-9, topeBaja = 1000.0 / 20000 /* NocheRampaMs de Form1.Sonido.cs, privada */ + 1e-9;
            Es(flips > 0, "el horario raro SI cambia «es de noche» a mediodia (" + flips + " cambios en 8 dias)");
            Es(maxSube <= topeSube && maxBaja <= topeBaja, "el avance de la noche (" + vueltas + " segundos de 8 dias) sube a lo mas " + (maxSube * 100).ToString("0.0000", CultureInfo.InvariantCulture) + " % por segundo (la bajada de una hora) y baja a lo mas " + (maxBaja * 100).ToString("0.00", CultureInfo.InvariantCulture) + " % (la rampa de 20 s): sin escalon");
        }

        // el camino de verdad: rocola_os.txt -> RocolaOsNocheEnRango (g235) y RocolaOsMadrugadaDesde (g710)
        private static void DeVerdad()
        {
            Console.WriteLine("== el camino de verdad (rocola_os.txt, g235 y g710)");
            if (!RocolaOs.Activo) { Es(false, "esta prueba necesita ROCOLA_OS=1"); return; }
            Es(RocolaOs.ClaveDe("noche_finde") != null && RocolaOs.ClaveDe("noche_finde_desde") != null && RocolaOs.ClaveDe("noche_finde_desde_min") != null && RocolaOs.ClaveDe("noche_finde_madrugada") != null,
                "las cuatro claves estan declaradas");
            Es(RocolaOs.Ajuste("noche_finde") == "0" && RocolaOs.Ajuste("noche_finde_desde") == "23" && RocolaOs.Ajuste("noche_finde_desde_min") == "30" && RocolaOs.Ajuste("noche_finde_madrugada") == "2",
                "de fabrica: apagado, 23:30 y las 2");
            // de fabrica = la cuenta de siempre (22:30, madrugada a la 1)
            Form1.RocolaOsNocheCfgOlvida();
            bool? v2245 = Form1.RocolaOsNocheEnRango(T(4, 22, 45), 22, 7), v2200 = Form1.RocolaOsNocheEnRango(T(4, 22, 0), 22, 7);
            Es(v2245 == true && v2200 == false && Form1.RocolaOsMadrugadaDesde(T(5, 1, 30), 1) == 1, "apagado: el viernes a las 22:45 ya es de noche, a las 22:00 no, y la madrugada es la de siempre (la 1)");
            // encendido
            Es(RocolaOs.PonAjuste("noche_finde", "1"), "se enciende con PonAjuste");
            Form1.RocolaOsNocheCfgOlvida();
            Es(Form1.RocolaOsNocheEnRango(T(4, 22, 45), 22, 7) == false && Form1.RocolaOsNocheEnRango(T(4, 23, 45), 22, 7) == true && Form1.RocolaOsNocheEnRango(T(5, 1, 30), 22, 7) == true,
                "encendido: el viernes 22:45 no es de noche, 23:45 si, y el sabado a la 1:30 sigue la noche del viernes");
            Es(Form1.RocolaOsMadrugadaDesde(T(5, 1, 30), 1) == 2 && Form1.RocolaOsMadrugadaDesde(T(3, 23, 0), 1) == 1 && Form1.RocolaOsMadrugadaDesde(T(7, 1, 30), 1) == 1,
                "encendido: la madrugada de la noche del viernes empieza a las 2; la de una noche de entre semana, a la 1");
            Es(Form1.RocolaOsNocheEnRango(T(3, 22, 45), 22, 7) == true, "encendido: el jueves a las 22:45 ya es de noche (22:30 de siempre)");
            // el horario del dueno cambiado: 0:00 de noche y madrugada a las 4
            RocolaOs.PonAjuste("noche_finde_desde", "0"); RocolaOs.PonAjuste("noche_finde_desde_min", "0"); RocolaOs.PonAjuste("noche_finde_madrugada", "4");
            Form1.RocolaOsNocheCfgOlvida();
            Es(Form1.RocolaOsNocheEnRango(T(4, 23, 59), 22, 7) == false && Form1.RocolaOsNocheEnRango(T(5, 0, 0), 22, 7) == true && Form1.RocolaOsMadrugadaDesde(T(5, 3, 0), 1) == 4,
                "con noche_finde_desde=0 y madrugada=4: la noche del viernes empieza a las 0:00 y su madrugada a las 4");
            // un valor que no vale se ignora: la madrugada a las 12 (no es de 22 a 6)
            RocolaOs.PonAjuste("noche_finde_madrugada", "2");
            RocolaOs.PonAjuste("noche_finde", "0");
            Form1.RocolaOsNocheCfgOlvida();
            Es(Form1.RocolaOsNocheEnRango(T(4, 22, 45), 22, 7) == true && Form1.RocolaOsMadrugadaDesde(T(5, 1, 30), 1) == 1, "apagado otra vez: la cuenta de siempre");
        }
    }
}
