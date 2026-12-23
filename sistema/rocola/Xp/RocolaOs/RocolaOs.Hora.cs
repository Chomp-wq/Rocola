// LA FECHA Y LA HORA DE LA ROCOLA (2-12-2026; mejora elegida por el dueno: «Poner la fecha y la hora a mano», REVISION_MEJORAS_2026-12-02.md §3 n.o 7).
// Sin internet y con el reloj de la placa mal puesto (una placa sin pila arranca en el 2000) no habia forma de corregirlo, y de la hora cuelgan el modo
// noche, las fiestas del cielo, la semana de «Lo mas pedido» y las caducidades. Ctrl+F3 -> Equipo -> «El sistema» -> «Fecha y hora» (RocolaOs.UnicaEquipoHora.cs)
// dice la fecha y la hora de ahora y de donde vino, trae la hora de internet o la pone a mano. El cambio lo hace un guion del sistema,
// /usr/bin/rocola-hora (BusyBox ash; ver su cabecera): «rocola-hora internet» y «rocola-hora poner AAAA-MM-DD HH:MM». Aqui se valida (la misma regla del guion,
// que vuelve a validar: no se fia de nadie), se llama al guion POR SU NOMBRE (Process.Start busca en el PATH; sin interprete de ordenes de por medio, con
// las cifras ya validadas como unicos argumentos) en un hilo de fondo (la hora de internet puede tardar 30 s) y se dice lo que paso.
//
// LO QUE PASA EN EL PROGRAMA CUANDO LA HORA SALTA (comprobado en el codigo de XP, Codigo/Form1.Datos.cs y Form1.Sonido.cs, 2-12-2026):
//  - EL CAMBIO DE DIA DE XP (CheckBusinessDayReset, a las 7): compara BusinessDay(DateTime.Now) con stateDay y, si la rocola esta ociosa (sin musica ni cola y
//    sin botones hace DayResetIdleMins = 10 minutos: DateTime.Now - lastInput), pone los CREDITOS en 0 y borra el estado. Un salto hacia adelante (el reloj
//    de 2009 que se corrige a 2026) deja a DateTime.Now - lastInput en anos: la rocola «lleva ociosa» desde siempre y, si el dia del negocio cambio, se
//    llevaba los creditos de inmediato aunque el dueno acabara de tocarla; hacia atras, lastInput > ahora lo arregla RelojAtras, pero stateDay seguia
//    siendo el de «mañana». Tambien la restauracion tras un cierre (RestoreState) descarta el estado si el dia del negocio cambio y su «ts» tiene mas de 30
//    minutos: tras un salto adelante, un reinicio de la rocola lo tiraria. La COLA no corre peligro (con cola no hay cambio de dia).
//  - EL MODO NOCHE (AvanzaModoNoche): su avance y su rampa van por milisegundos de reloj (Environment.TickCount), no por la hora de la pared; solo la META
//    sale de la hora (EsDeNocheAhora). Un salto hacia la noche arranca la bajada de una hora desde donde estaba; hacia el dia, la subida de 20 s. Nunca queda
//    una rampa «a medias» sin avanzar: sigue sola hasta la meta de la hora nueva.
//  - LA SEMANA DE «LO MAS PEDIDO» (RocolaOs.AtraccionSemanaLogica.cs): no borra dias por un reloj atrasado (paquete V, 2-12-2026) y la hora buena la deja como estaba.
//  - LAS CADUCIDADES (clima, Spotify, caches): por antiguedad de archivo o de dato con el reloj; un salto las acorta o las alarga una vez, sin dejar nada roto.
// LO QUE SE HACE (RocolaOsHoraSalto, desde el latido de RocolaOs.Vida.cs, con CUALQUIER salto del reloj de mas de 90 s: lo haga este mando, el NTP del
// arranque o un cambio a mano desde la consola): lastInput y searchLastActivity pasan a «ahora» (la rocola cuenta de nuevo sus 10 minutos ociosa, y el cierre
// por inactividad del buscador y de los discos tambien), stateDay se pone al dia del negocio de la hora nueva (un reloj corregido no es un dia nuevo: los
// creditos que hay siguen siendo de esta noche; el cambio de dia de XP corre cuando se cruce de verdad el siguiente corte) y se escribe el estado de
// creditos y cola otra vez (su «ts» ya es de la hora nueva: un cierre en orden y la rocola que vuelve lo restauran). No se toca nada mas.
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        // el salto del reloj: lo que cuenta la rocola para que nada se rompa (ver arriba). Desde el hilo de la pantalla.
        internal void RocolaOsHoraSalto(double segundos, bool guardaEstado = true)
        {
            DateTime ahora = DateTime.Now;
            lastInput = ahora; searchLastActivity = ahora;
            stateDay = BusinessDay(ahora);
            RocolaOs.Apunta(RocolaOsHora.Nombre, "el reloj salto " + (segundos >= 0 ? "+" : "") + ((long)segundos).ToString(CultureInfo.InvariantCulture) + " s: ahora son las "
                + ahora.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " (la rocola cuenta de nuevo su inactividad y conserva creditos y cola)");
            if (guardaEstado) { try { SaveState(); } catch { } }
        }
    }

    internal static class RocolaOsHora
    {
        internal const string Nombre = "hora";
        internal const string Guion = "rocola-hora";
        internal const int AnoMin = 2026, AnoMax = 2099;
        internal const double UmbralSaltoSegundos = 90;

        private static readonly string[] meses = { "enero", "febrero", "marzo", "abril", "mayo", "junio", "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre" };
        internal static string NombreMes(int m) { return m >= 1 && m <= 12 ? meses[m - 1] : "?"; }
        internal static int DiasDelMes(int a, int m)
        {
            if (m < 1 || m > 12) return 31;
            return DateTime.DaysInMonth(Math.Max(1, Math.Min(9999, a)), m);
        }

        // null si la fecha y la hora valen; si no, por que (lo que dice el guion rocola-hora, en palabras del dueno)
        internal static string Valida(int a, int m, int d, int h, int mi)
        {
            if (a < AnoMin || a > AnoMax) return "El año tiene que estar entre " + AnoMin + " y " + AnoMax + ".";
            if (m < 1 || m > 12) return "El mes tiene que estar entre 1 y 12.";
            int dm = DiasDelMes(a, m);
            if (d < 1 || d > dm) return NombreMes(m).Substring(0, 1).ToUpperInvariant() + NombreMes(m).Substring(1) + " de " + a + " tiene " + dm + " días como mucho.";
            if (h < 0 || h > 23) return "La hora tiene que estar entre 0 y 23.";
            if (mi < 0 || mi > 59) return "Los minutos tienen que estar entre 0 y 59.";
            return null;
        }
        // «5 de diciembre de 2026»
        internal static string TextoFecha(int a, int m, int d) { return d.ToString(CultureInfo.InvariantCulture) + " de " + NombreMes(m) + " de " + a.ToString(CultureInfo.InvariantCulture); }
        internal static string TextoHora(int h, int mi) { return h.ToString("00", CultureInfo.InvariantCulture) + ":" + mi.ToString("00", CultureInfo.InvariantCulture); }
        internal static string TextoAhora(DateTime t) { return TextoFecha(t.Year, t.Month, t.Day) + ", " + TextoHora(t.Hour, t.Minute); }
        // lo que le toca al guion: dos argumentos, AAAA-MM-DD y HH:MM (solo cifras: ya validadas)
        internal static string ArgFecha(int a, int m, int d) { return a.ToString("0000", CultureInfo.InvariantCulture) + "-" + m.ToString("00", CultureInfo.InvariantCulture) + "-" + d.ToString("00", CultureInfo.InvariantCulture); }
        internal static string ArgHora(int h, int mi) { return TextoHora(h, mi); }

        // ================================================================== de donde vino la hora
        internal static string MarcaInternet { get { return RocolaOs.Run("rocola-hora"); } }
        internal static string MarcaMano { get { return RocolaOs.Run("rocola-hora-mano"); } }
        // el renglon de «de donde vino» y su luz: la marca que deja el guion (y S99rocola y rocola-actualiza para internet)
        // (la 59, punto 34) CON LAS DOS MARCAS, LA DE INTERNET: S99rocola y rocola-actualiza ponian la de internet al traer la hora y no quitaban la de «a mano»
        // (desde la 59 la quitan), y aqui ganaba siempre la de «a mano»: Ctrl+F3 seguia diciendo «La hora se puso a mano» con la hora ya corregida. Con un
        // sistema de antes de la 59 (un programa nuevo bajado solo, programa-xp-N) siguen quedando las dos. Las dos juntas solo quieren decir que internet
        // llego DESPUES: «rocola-hora poner» quita la de internet al poner la suya (solo estan juntas el instante entre las dos cosas). No se comparan las
        // horas de los archivos: una hora puesta a mano de mas (en 2027) dejaria su marca «despues» de la de internet que la corrigio.
        internal static string Origen(out Form1.UnicaLuz luz)
        {
            luz = Form1.UnicaLuz.Aviso;
            try
            {
                if (File.Exists(MarcaInternet)) { luz = Form1.UnicaLuz.Bien; return "La hora vino de internet."; }
                if (File.Exists(MarcaMano)) return "La hora se puso a mano. Si llega internet, se corrige sola.";
            }
            catch { }
            return "Todavía no se sabe si la hora es buena: viene del reloj de la placa.";
        }

        // ================================================================== llamar al guion
        // ¿esta el guion en el PATH? (las pruebas ponen uno de mentira delante en el PATH)
        internal static string RutaDelGuion()
        {
            try
            {
                string path = Environment.GetEnvironmentVariable("PATH") ?? "";
                foreach (string d in path.Split(':'))
                {
                    if (d.Length == 0) continue;
                    string f = Path.Combine(d, Guion);
                    if (File.Exists(f)) return f;
                }
            }
            catch { }
            return null;
        }
        internal static bool Hay { get { return RutaDelGuion() != null; } }
        private static int corriendo;
        internal static bool Corriendo { get { return Volatile.Read(ref corriendo) != 0; } }
        private static string mensaje; private static bool mensajeBien; private static long mensajeHastaMs;
        internal static string Mensaje(out bool bien)
        {
            bien = mensajeBien;
            return mensaje != null && Environment.TickCount64 < mensajeHastaMs ? mensaje : null;
        }
        internal static string QueHace { get; private set; }   // «Buscando la hora en internet…» mientras corre el guion
        // por que no se puede usar (en gris), o null
        internal static string NoSePuede()
        {
            if (!RocolaOs.Activo) return "Necesita Rocola OS encendido.";
            if (!Hay) return "Falta el guion «rocola-hora» del sistema (hace falta una actualización del sistema).";
            return null;
        }

        // «internet» o «poner» en un hilo de fondo; false si ya hay uno corriendo o no se puede. alTerminar (en ese hilo): lo que hay que decir y si salio bien.
        internal static bool Corre(string[] args, string quehace, Func<bool, string, string> mensajeFinal, int topeMs)
        {
            string ruta = RutaDelGuion();
            if (ruta == null || Interlocked.Exchange(ref corriendo, 1) != 0) return false;
            QueHace = quehace; mensaje = null;
            Thread h = new Thread(delegate ()
            {
                bool ok = false; string sale = "";
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo(Guion) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };   // (por su nombre, por el PATH)
                    foreach (string a in args) psi.ArgumentList.Add(a);
                    using (Process p = Process.Start(psi))
                    {
                        if (p == null) sale = "no arranco";
                        else
                        {
                            StringBuilder o = new StringBuilder();
                            p.OutputDataReceived += delegate (object s, DataReceivedEventArgs e) { if (e.Data != null) lock (o) if (o.Length < 2000) o.AppendLine(e.Data); };
                            p.ErrorDataReceived += delegate (object s, DataReceivedEventArgs e) { };
                            p.BeginOutputReadLine(); p.BeginErrorReadLine();
                            if (!p.WaitForExit(topeMs)) { try { p.Kill(true); } catch { } sale = "mal: no acabo a tiempo"; }
                            else
                            {
                                p.WaitForExit();
                                string t; lock (o) t = o.ToString();
                                string ultima = "";
                                foreach (string l in t.Split('\n')) if (l.Trim().Length > 0) ultima = l.Trim();
                                sale = ultima;
                                ok = p.ExitCode == 0 && ultima.StartsWith("bien:", StringComparison.Ordinal);
                            }
                        }
                    }
                }
                catch (Exception ex) { sale = "mal: " + ex.Message; RocolaOs.Falla(Nombre, "llamar a rocola-hora", ex); }
                RocolaOs.Apunta(Nombre, "rocola-hora " + args[0] + (args.Length > 1 ? " " + args[1] + " " + args[2] : "") + ": " + (sale.Length > 160 ? sale.Substring(0, 160) : sale));
                mensajeBien = ok; mensaje = mensajeFinal(ok, sale); mensajeHastaMs = Environment.TickCount64 + 20000;
                QueHace = null;
                Volatile.Write(ref corriendo, 0);
            });
            h.IsBackground = true; h.Name = "rocola-hora";
            h.Start();
            return true;
        }

        internal static bool PoneInternet()
        {
            return Corre(new[] { "internet" }, "Buscando la hora en internet…", (ok, sale) => ok
                ? "Listo: la hora salió de internet (" + TextoAhora(DateTime.Now) + ")."
                : "No se pudo traer la hora de internet. Revisa el cable o inténtalo más tarde.", 45000);
        }
        internal static bool PoneAMano(int a, int m, int d, int h, int mi)
        {
            if (Valida(a, m, d, h, mi) != null) return false;
            return Corre(new[] { "poner", ArgFecha(a, m, d), ArgHora(h, mi) }, "Poniendo la hora…", (ok, sale) => ok
                ? "Listo: ahora son las " + TextoHora(h, mi) + " del " + TextoFecha(a, m, d) + "."
                : sale.StartsWith("mal: ", StringComparison.Ordinal) && sale.Length > 5 ? "No se pudo poner la hora (" + sale.Substring(5).TrimEnd('.') + ")." : "No se pudo poner la hora.", 20000);
        }

        // ================================================================== el salto del reloj (pura)
        // los segundos que se movio la hora de la pared entre dos miradas, sacando lo que paso de verdad (el reloj de milisegundos no salta); 0 si menos de 90 s
        internal static double Salto(long tickAntesMs, DateTime utcAntes, long tickAhoraMs, DateTime utcAhora)
        {
            double paso = (tickAhoraMs - tickAntesMs) / 1000.0;
            double s = (utcAhora - utcAntes).TotalSeconds - paso;
            return Math.Abs(s) >= UmbralSaltoSegundos ? s : 0;
        }
        private static long vistoTick = -1; private static DateTime vistoUtc;
        // (la 59) la hora con la que empezo el programa: si la de internet llega mientras se leen las tablas, el salto tambien se ve
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void Empieza() { vistoTick = Environment.TickCount64; vistoUtc = DateTime.UtcNow; }
        // desde el latido de 1 s y, antes de mirar si es otro dia, en cada vuelta de la pantalla (g2605): si el reloj de la pared salto, avisa a la rocola
        // (una vez por salto). Con la rocola callada, el cambio de dia de XP corria antes que el latido y se llevaba los creditos
        internal static void Mira(Form1 r)
        {
            long t = Environment.TickCount64; DateTime u = DateTime.UtcNow;
            long t0 = vistoTick; DateTime u0 = vistoUtc;
            vistoTick = t; vistoUtc = u;
            if (t0 < 0) return;
            double s = Salto(t0, u0, t, u);
            if (s != 0) r.RocolaOsHoraSalto(s);
        }
    }
}
