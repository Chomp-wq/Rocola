// LAS ORDENES DE PRUEBA DE «Fecha y hora» Y «REINICIAR SOLA DE MADRUGADA» (2-12-2026; RocolaOs.Hora.cs y RocolaOs.ActualizaMadrugada.cs):
//   ROCOLA_OS=1 ROCOLA_DATOS=CARPETA ROCOLA_RUN=CARPETA2 ROCOLA_PANTALLA=fuera:64x64 rocola-xp --prueba-actualiza-madrugada
//   ROCOLA_OS=1 ROCOLA_DATOS=CARPETA ROCOLA_RUN=CARPETA2 ROCOLA_PANTALLA=fuera:64x64 rocola-xp --prueba-hora
// Cuentas, sin pantalla ni sonido. La de madrugada recorre la funcion pura Decide con muchos casos (3:59, 4:00, 8:59, 9:00, 29 y 30 minutos libres, apagado,
// ya reiniciado por ese sistema, reloj en 2025, ventanas que cruzan la medianoche...) y lo que lee del sistema pendiente y de la marca de los datos. La de
// la hora valida fechas (bisiestos, dias de cada mes, de 2026 a 2099), el salto del reloj, el origen de la hora y llama a un rocola-hora DE MENTIRA que la
// propia orden pone delante en el PATH (nunca se cambia la hora de la maquina): comprueba los argumentos exactos que le llegan y que lo imposible ni siquiera
// se llama. Y que, ante un salto del reloj, la rocola cuenta de nuevo su inactividad, se queda con el dia del negocio de la hora nueva y no pierde nada.
// Hace falta ROCOLA_RUN (las marcas de /run van ahi: una carpeta de pruebas).
using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        // el efecto de un salto del reloj en una rocola sin construir (Form1 vacio: lo que toca RocolaOsHoraSalto son tres campos y un guardado que aqui se salta)
        internal static string RocolaOsHoraSaltoPrueba()
        {
            Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
            DateTime ahora = DateTime.Now;
            f.lastInput = ahora.AddDays(-400); f.searchLastActivity = ahora.AddDays(-400); f.stateDay = BusinessDay(ahora.AddDays(-400));
            f.RocolaOsHoraSalto(400.0 * 86400, false);
            bool toco = (DateTime.Now - f.lastInput).TotalSeconds < 5 && (DateTime.Now - f.searchLastActivity).TotalSeconds < 5;
            bool dia = f.stateDay == BusinessDay(DateTime.Now);
            bool nueve = (DateTime.Now - f.lastInput).TotalMinutes < DayResetIdleMins;   // (cuenta de nuevo sus 10 minutos: no esta «ociosa» por el salto)
            return (toco ? "t" : "-") + (dia ? "d" : "-") + (nueve ? "n" : "-");
        }
    }

    internal static class RocolaOsActualizaMadrugadaPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOsOrdenes.Si("--prueba-actualiza-madrugada", a => Corre());
            RocolaOsOrdenes.Si("--prueba-hora", a => CorreHora());
        }

        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }
        private static int Cierra(string orden)
        {
            Console.WriteLine();
            Console.WriteLine((mal == 0 ? "TODO BIEN: " : "FALLAN: ") + bien + " bien, " + mal + " mal (" + orden + ")");
            return mal == 0 ? 0 : 1;
        }
        private static DateTime T(int h, int m) { return new DateTime(2026, 12, 5, h, m, 0); }
        private static RocolaOsActualizaMadrugada.Veredicto D(bool enc, string pend, DateTime t, double libre, string ya, int d, int h, int pide)
        { return RocolaOsActualizaMadrugada.Decide(enc, pend, t, libre, ya, d, h, pide); }
        private static string Nombre(RocolaOsActualizaMadrugada.Veredicto v) { return v.ToString(); }

        // ---- 9) (la 59, ERRORES-59 punto 29) rocola-actualiza lanzado desde la rocola (Ctrl+F3 o el telefono) recibe la carpeta de datos DEL SISTEMA, no la
        // de rocola-xp; y la bitacora que quedo suelta en la de rocola-xp se junta una vez con la del sistema
        private static void GuionConSusDatos(string run)
        {
            string bas = Path.Combine(run, "guion-datos-" + Guid.NewGuid().ToString("N")), raiz = Path.Combine(bas, "datos"), xp = Path.Combine(raiz, "xp"), bin = Path.Combine(bas, "bin");
            string antes = Environment.GetEnvironmentVariable("ROCOLA_ACTUALIZA_DATOS");
            try
            {
                Directory.CreateDirectory(xp); Directory.CreateDirectory(bin);
                Environment.SetEnvironmentVariable("ROCOLA_ACTUALIZA_DATOS", raiz);
                ProcessStartInfo psi = Form1.RocolaOsActualiza.PreparaGuion("mirar");
                Si("el guion recibe ROCOLA_DATOS = la carpeta de datos del sistema y ROCOLA_XP_DATOS = la de rocola-xp (" + psi.Environment["ROCOLA_DATOS"] + ", " + psi.Environment["ROCOLA_XP_DATOS"] + ")",
                    psi.Environment["ROCOLA_DATOS"] == raiz && psi.Environment["ROCOLA_XP_DATOS"] == Form1.CarpetaDatos && psi.ArgumentList.Count == 1 && psi.ArgumentList[0] == "mirar");
                // de punta a punta: un rocola-actualiza de mentira que dice lo que le llego
                string falso = Path.Combine(bin, "rocola-actualiza");
                File.WriteAllText(falso, "#!/bin/sh\necho \"orden=$1 datos=$ROCOLA_DATOS xp=$ROCOLA_XP_DATOS\"\n");
                File.SetUnixFileMode(falso, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                psi.FileName = falso;
                string sale = "";
                using (Process p = Process.Start(psi))
                {
                    try { p.StandardInput.Close(); } catch { }
                    sale = p.StandardOutput.ReadToEnd().Trim();
                    p.WaitForExit(10000);
                }
                Si("  y le llega asi de verdad (" + sale + ")", sale == "orden=mirar datos=" + raiz + " xp=" + Form1.CarpetaDatos);
                // la bitacora suelta
                File.WriteAllText(Path.Combine(raiz, "rocola_actualizaciones.txt"), "2026-12-18 02:10 sistema 58 puesto\n");
                File.WriteAllText(Path.Combine(xp, "rocola_actualizaciones.txt"), "2026-12-18 01:50 Bajado el sistema 58");
                string r = Form1.RocolaOsActualiza.JuntaBitacoraSuelta(xp, raiz, new DateTime(2026, 12, 21, 20, 0, 0));
                string junta = File.ReadAllText(Path.Combine(raiz, "rocola_actualizaciones.txt"));
                Si("la bitacora suelta de xp/ se junta al final de la del sistema, con un renglon que lo dice, y se borra (" + r + ")", !File.Exists(Path.Combine(xp, "rocola_actualizaciones.txt"))
                    && junta == "2026-12-18 02:10 sistema 58 puesto\n2026-12-21 20:00 (la 59) lo que habia quedado en xp/rocola_actualizaciones.txt (actualizaciones lanzadas desde el telefono o Ctrl+F3):\n2026-12-18 01:50 Bajado el sistema 58\n");
                Si("  y otra vez ya no hace nada", Form1.RocolaOsActualiza.JuntaBitacoraSuelta(xp, raiz, DateTime.Now) == null && File.ReadAllText(Path.Combine(raiz, "rocola_actualizaciones.txt")) == junta);
            }
            catch (Exception ex) { Si("el guion con sus datos: sin excepciones (" + ex.GetType().Name + ": " + ex.Message + ")", false); }
            finally { Environment.SetEnvironmentVariable("ROCOLA_ACTUALIZA_DATOS", antes); try { Directory.Delete(bas, true); } catch { } }
        }

        private static int Corre()
        {
            Si("Rocola OS encendido (hay que correr con ROCOLA_OS=1)", RocolaOs.Activo);
            RocolaOsActualizaMadrugada.Veredicto R = RocolaOsActualizaMadrugada.Veredicto.Reinicia;
            // ---- 1) la hora: de 4 a 9 (4:00 entra, 9:00 no)
            Si("3:59 no: fuera de horario", D(true, "49", T(3, 59), 1800, null, 4, 9, 1800) == RocolaOsActualizaMadrugada.Veredicto.FueraDeHorario);
            Si("4:00 si", D(true, "49", T(4, 0), 1800, null, 4, 9, 1800) == R);
            Si("6:30 si", D(true, "49", T(6, 30), 1800, null, 4, 9, 1800) == R);
            Si("8:59 si", D(true, "49", T(8, 59), 1800, null, 4, 9, 1800) == R);
            Si("9:00 no: la hora de «hasta» ya no entra", D(true, "49", T(9, 0), 1800, null, 4, 9, 1800) == RocolaOsActualizaMadrugada.Veredicto.FueraDeHorario);
            Si("12:00 y 23:30 y 0:10 no", D(true, "49", T(12, 0), 1800, null, 4, 9, 1800) == RocolaOsActualizaMadrugada.Veredicto.FueraDeHorario
                && D(true, "49", T(23, 30), 1800, null, 4, 9, 1800) == RocolaOsActualizaMadrugada.Veredicto.FueraDeHorario && D(true, "49", T(0, 10), 1800, null, 4, 9, 1800) == RocolaOsActualizaMadrugada.Veredicto.FueraDeHorario);
            // ---- 2) cuanto lleva libre (media hora)
            Si("29 min 59 s libre: todavia falta (1799 s)", D(true, "49", T(5, 0), 1799, null, 4, 9, 1800) == RocolaOsActualizaMadrugada.Veredicto.FaltaLibre);
            Si("29 minutos libre: falta", D(true, "49", T(5, 0), 29 * 60, null, 4, 9, 1800) == RocolaOsActualizaMadrugada.Veredicto.FaltaLibre);
            Si("30 minutos libre: si", D(true, "49", T(5, 0), 30 * 60, null, 4, 9, 1800) == R);
            Si("2 horas libre: si", D(true, "49", T(5, 0), 7200, null, 4, 9, 1800) == R);
            Si("no esta libre (alguien toco algo: -1): no", D(true, "49", T(5, 0), -1, null, 4, 9, 1800) == RocolaOsActualizaMadrugada.Veredicto.NoEstaLibre);
            Si("lo pedido cambia (ROCOLA_ACTUALIZA_LIBRE_S=60): con 59 s no, con 60 si", D(true, "49", T(5, 0), 59, null, 4, 9, 60) == RocolaOsActualizaMadrugada.Veredicto.FaltaLibre && D(true, "49", T(5, 0), 60, null, 4, 9, 60) == R);
            // ---- 3) el interruptor y el sistema pendiente
            Si("el interruptor apagado: nunca (aunque todo lo demas cuadre)", D(false, "49", T(5, 0), 7200, null, 4, 9, 1800) == RocolaOsActualizaMadrugada.Veredicto.Apagado);
            Si("sin sistema nuevo esperando: nada", D(true, null, T(5, 0), 7200, null, 4, 9, 1800) == RocolaOsActualizaMadrugada.Veredicto.NoHayPendiente);
            Si("apagado gana a todo (sin pendiente y fuera de hora: Apagado)", D(false, null, T(12, 0), -1, null, 4, 9, 1800) == RocolaOsActualizaMadrugada.Veredicto.Apagado);
            // ---- 4) una sola vez por sistema pendiente
            Si("ya se reinicio por ESTE sistema (49): no se repite", D(true, "49", T(5, 0), 7200, "49", 4, 9, 1800) == RocolaOsActualizaMadrugada.Veredicto.YaSeReinicioPorEste);
            Si("se reinicio por otro (48) y ahora espera el 50: si", D(true, "50", T(5, 0), 7200, "48", 4, 9, 1800) == R);
            Si("un pendiente sin numero («?») reiniciado una vez tampoco se repite", D(true, "?", T(5, 0), 7200, "?", 4, 9, 1800) == RocolaOsActualizaMadrugada.Veredicto.YaSeReinicioPorEste);
            // ---- 5) el reloj
            Si("el reloj en 2025 (la hora no se sabe): nunca", D(true, "49", new DateTime(2025, 12, 5, 5, 0, 0), 7200, null, 4, 9, 1800) == RocolaOsActualizaMadrugada.Veredicto.RelojMalo);
            Si("el reloj en 2000 (una placa sin pila): nunca", D(true, "49", new DateTime(2000, 1, 1, 5, 0, 0), 7200, null, 4, 9, 1800) == RocolaOsActualizaMadrugada.Veredicto.RelojMalo);
            Si("el reloj el 1-1-2026 a las 5: si (2026 ya vale)", D(true, "49", new DateTime(2026, 1, 1, 5, 0, 0), 7200, null, 4, 9, 1800) == R);
            // ---- 6) las horas elegidas
            Si("de 22 a 6 cruza la medianoche: 23:00, 0:30 y 5:59 si; 6:00 y 12:00 no",
                D(true, "49", T(23, 0), 1800, null, 22, 6, 1800) == R && D(true, "49", T(0, 30), 1800, null, 22, 6, 1800) == R && D(true, "49", T(5, 59), 1800, null, 22, 6, 1800) == R
                && D(true, "49", T(6, 0), 1800, null, 22, 6, 1800) != R && D(true, "49", T(12, 0), 1800, null, 22, 6, 1800) != R);
            Si("de 0 a 24: a toda hora", D(true, "49", T(0, 0), 1800, null, 0, 24, 1800) == R && D(true, "49", T(12, 0), 1800, null, 0, 24, 1800) == R && D(true, "49", T(23, 59), 1800, null, 0, 24, 1800) == R);
            Si("desde = hasta: nunca", D(true, "49", T(4, 0), 1800, null, 4, 4, 1800) == RocolaOsActualizaMadrugada.Veredicto.FueraDeHorario && D(true, "49", T(12, 0), 1800, null, 9, 9, 1800) == RocolaOsActualizaMadrugada.Veredicto.FueraDeHorario);
            Si("EnHorario a mano: 4..9", RocolaOsActualizaMadrugada.EnHorario(4, 4, 9) && RocolaOsActualizaMadrugada.EnHorario(8, 4, 9) && !RocolaOsActualizaMadrugada.EnHorario(9, 4, 9) && !RocolaOsActualizaMadrugada.EnHorario(3, 4, 9));
            // ---- 7) lo que lee del sistema: el sistema pendiente (/run/rocola-reinicio-sistema) y la marca de los datos
            string run = null; try { run = Environment.GetEnvironmentVariable("ROCOLA_RUN"); } catch { }
            if (string.IsNullOrEmpty(run) || !Directory.Exists(run)) { Si("ROCOLA_RUN no esta puesta: no se prueba lo que lee de /run", false); return Cierra("actualiza-madrugada"); }
            string pf = RocolaOsActualizaMadrugada.ArchivoPendiente;
            try { File.Delete(pf); } catch { }
            Si("sin /run/rocola-reinicio-sistema: no hay pendiente", RocolaOsActualizaMadrugada.Pendiente() == null);
            File.WriteAllText(pf, "49\n"); Si("«49» dentro: el pendiente es 49", RocolaOsActualizaMadrugada.Pendiente() == "49");
            File.WriteAllText(pf, ""); Si("archivo vacio (un rocola-actualiza viejo, que solo lo tocaba): hay pendiente, sin numero («?»)", RocolaOsActualizaMadrugada.Pendiente() == "?");
            File.WriteAllText(pf, "4;9 $(reboot)\n"); Si("lo raro se filtra a letras, cifras y . - _ (va a una marca y a la bitacora)", RocolaOsActualizaMadrugada.Pendiente() == "49reboot");
            File.WriteAllText(pf, new string('7', 100) + "\n"); Si("un numero larguisimo se corta a 24", RocolaOsActualizaMadrugada.Pendiente().Length == 24);
            File.Delete(pf);
            string marca = RocolaOs.Datos(RocolaOsActualizaMadrugada.ArchivoMarca);
            try { File.Delete(marca); } catch { }
            Si("sin marca: no se ha reiniciado por ninguno", RocolaOsActualizaMadrugada.YaReiniciadoPor() == null);
            File.WriteAllText(marca, "# algo\nversion=48\nhora=2026-12-01 05:00\n"); Si("la marca dice por que sistema ya se reinicio (48)", RocolaOsActualizaMadrugada.YaReiniciadoPor() == "48");
            File.WriteAllText(marca, "version=\n"); Si("una marca sin version no cuenta", RocolaOsActualizaMadrugada.YaReiniciadoPor() == null);
            try { File.Delete(marca); } catch { }
            // ---- 8) las claves: de fabrica y lo que valen
            RocolaOsClave act = RocolaOs.ClaveDe(RocolaOsActualizaMadrugada.ClaveActiva), de = RocolaOs.ClaveDe(RocolaOsActualizaMadrugada.ClaveDesde), ha = RocolaOs.ClaveDe(RocolaOsActualizaMadrugada.ClaveHasta);
            Si("las tres claves estan declaradas (actualiza_madrugada=1, actualiza_desde=4, actualiza_hasta=9 de fabrica)", act != null && de != null && ha != null && act.DeFabrica == "1" && de.DeFabrica == "4" && ha.DeFabrica == "9");
            Si("valen en vivo (sin reabrir) y piden 0-23 y 0-24", act.EnVivo && de.EnVivo && ha.EnVivo && de.Vale("23") && !de.Vale("24") && ha.Vale("24") && !ha.Vale("25") && !de.Vale("-1"));
            Si("de fabrica el interruptor esta encendido y las horas son las pedidas (4 y 9)", RocolaOs.AjusteSiNo(RocolaOsActualizaMadrugada.ClaveActiva) && RocolaOs.AjusteEntero(RocolaOsActualizaMadrugada.ClaveDesde) == 4 && RocolaOs.AjusteEntero(RocolaOsActualizaMadrugada.ClaveHasta) == 9);
            GuionConSusDatos(run);
            return Cierra("actualiza-madrugada");
        }

        // ------------------------------------------------------------------ --prueba-hora
        private static int CorreHora()
        {
            Si("Rocola OS encendido (hay que correr con ROCOLA_OS=1)", RocolaOs.Activo);
            // ---- 1) validar
            Si("5 de diciembre de 2026 21:40 vale", RocolaOsHora.Valida(2026, 12, 5, 21, 40) == null);
            Si("29-2-2028 vale (bisiesto) y 29-2-2026 no", RocolaOsHora.Valida(2028, 2, 29, 0, 0) == null && RocolaOsHora.Valida(2026, 2, 29, 0, 0) != null);
            Si("2100 queda fuera (hasta 2099) y 2025 tambien (desde 2026)", RocolaOsHora.Valida(2100, 1, 1, 0, 0) != null && RocolaOsHora.Valida(2025, 12, 31, 23, 59) != null && RocolaOsHora.Valida(2099, 12, 31, 23, 59) == null && RocolaOsHora.Valida(2026, 1, 1, 0, 0) == null);
            Si("abril tiene 30: el 31 no; mes 13 y mes 0 no; dia 0 no; hora 24 y minuto 60 no",
                RocolaOsHora.Valida(2026, 4, 31, 0, 0) != null && RocolaOsHora.Valida(2026, 13, 1, 0, 0) != null && RocolaOsHora.Valida(2026, 0, 1, 0, 0) != null
                && RocolaOsHora.Valida(2026, 5, 0, 0, 0) != null && RocolaOsHora.Valida(2026, 5, 1, 24, 0) != null && RocolaOsHora.Valida(2026, 5, 1, 0, 60) != null && RocolaOsHora.Valida(2026, 5, 1, -1, 0) != null);
            bool dias = true; for (int m = 1; m <= 12; m++) { int esp = m == 2 ? 28 : (m == 4 || m == 6 || m == 9 || m == 11) ? 30 : 31; dias &= RocolaOsHora.DiasDelMes(2026, m) == esp; }
            Si("los dias de cada mes de 2026 (y 29 en febrero de 2028)", dias && RocolaOsHora.DiasDelMes(2028, 2) == 29);
            Si("el texto de la pregunta: «5 de diciembre de 2026 a las 21:40»", RocolaOsHora.TextoFecha(2026, 12, 5) == "5 de diciembre de 2026" && RocolaOsHora.TextoHora(21, 40) == "21:40" && RocolaOsHora.TextoHora(7, 5) == "07:05");
            Si("los argumentos del guion: «2026-12-05» y «21:40» (con ceros)", RocolaOsHora.ArgFecha(2026, 12, 5) == "2026-12-05" && RocolaOsHora.ArgHora(21, 40) == "21:40" && RocolaOsHora.ArgFecha(2028, 2, 9) == "2028-02-09");
            // ---- 2) el salto del reloj (pura)
            DateTime u0 = new DateTime(2026, 12, 5, 12, 0, 0, DateTimeKind.Utc);
            Si("sin salto: 5 s de reloj y 5 s de pared: 0", RocolaOsHora.Salto(1000, u0, 6000, u0.AddSeconds(5)) == 0);
            Si("una correccion de 60 s (NTP fino): no cuenta (menos de 90 s)", RocolaOsHora.Salto(1000, u0, 6000, u0.AddSeconds(65)) == 0);
            double a = RocolaOsHora.Salto(1000, u0, 6000, u0.AddDays(400).AddSeconds(5));
            Si("la hora salto 400 dias hacia delante: ~34 560 000 s", Math.Abs(a - 400 * 86400.0) < 1);
            double b = RocolaOsHora.Salto(1000, u0, 6000, u0.AddDays(-3).AddSeconds(5));
            Si("la hora salto 3 dias hacia atras: ~-259 200 s", Math.Abs(b + 3 * 86400.0) < 1);
            Si("una rocola que estuvo 10 minutos sin latir (tick y pared van parejos): no es salto", RocolaOsHora.Salto(0, u0, 600000, u0.AddMinutes(10)) == 0);
            // ---- 3) lo que hace la rocola con un salto
            string e = Form1.RocolaOsHoraSaltoPrueba();
            Si("un salto de 400 dias: la inactividad se cuenta de nuevo (lastInput, searchLastActivity), el dia del negocio es el de la hora nueva y no queda «ociosa» [" + e + "]", e == "tdn");
            // ---- 4) de donde vino la hora
            string run = null; try { run = Environment.GetEnvironmentVariable("ROCOLA_RUN"); } catch { }
            if (string.IsNullOrEmpty(run) || !Directory.Exists(run)) { Si("ROCOLA_RUN no esta puesta: no se prueba lo que lee de /run ni el guion", false); return Cierra("hora"); }
            try { File.Delete(RocolaOsHora.MarcaInternet); File.Delete(RocolaOsHora.MarcaMano); } catch { }
            Form1.UnicaLuz l; string o = RocolaOsHora.Origen(out l);
            Si("sin marcas: «Todavía no se sabe…» (aviso)", o.StartsWith("Todavía no se sabe") && l == Form1.UnicaLuz.Aviso);
            File.WriteAllText(RocolaOsHora.MarcaInternet, "");
            o = RocolaOsHora.Origen(out l); Si("con la marca de internet: «La hora vino de internet.» (bien)", o == "La hora vino de internet." && l == Form1.UnicaLuz.Bien);
            File.WriteAllText(RocolaOsHora.MarcaMano, "2026-12-05 21:40\n");
            // (la 59, punto 34) las dos juntas: internet llego despues de ponerla a mano (rocola-hora poner quita la de internet); antes ganaba la de a mano
            o = RocolaOsHora.Origen(out l); Si("con la de «a mano» tambien (internet llego despues): gana la de internet [" + o + "]", o == "La hora vino de internet." && l == Form1.UnicaLuz.Bien);
            File.Delete(RocolaOsHora.MarcaInternet);
            o = RocolaOsHora.Origen(out l); Si("solo la de «a mano»: «La hora se puso a mano…» (aviso)", o.StartsWith("La hora se puso a mano") && l == Form1.UnicaLuz.Aviso);
            File.Delete(RocolaOsHora.MarcaMano);
            // ---- 5) el guion: SIN el en el PATH no se puede (boton en gris con el motivo) y lo imposible ni se intenta. Llamar al guion de verdad (de mentira, por el PATH,
            // con sus argumentos exactos y su mensaje) necesita hilos, que un inicializador del modulo no tiene (RocolaOs.Ordenes.cs): lo recorre la escena equipo-hora de
            // Pruebas/RocolaOs/unica/prueba.sh con la rocola entera.
            Si("sin guion en el PATH: «no se puede» con el motivo y el boton en gris", RocolaOsHora.NoSePuede() != null && RocolaOsHora.NoSePuede().Contains("rocola-hora") && !RocolaOsHora.PoneInternet() && !RocolaOsHora.PoneAMano(2026, 12, 5, 21, 40));
            Si("una fecha imposible (31 de abril) o de 2025 ni se intenta", !RocolaOsHora.PoneAMano(2026, 4, 31, 12, 0) && !RocolaOsHora.PoneAMano(2025, 12, 5, 12, 0));
            return Cierra("hora");
        }
    }
}
