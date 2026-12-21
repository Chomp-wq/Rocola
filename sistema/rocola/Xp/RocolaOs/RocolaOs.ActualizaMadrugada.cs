// REINICIAR SOLA DE MADRUGADA PARA INSTALAR UN SISTEMA NUEVO (2-12-2026; decision del dueno, tercera de las mejoras elegidas de la revision del
// 2-12-2026 §3: «Reiniciar sola de madrugada para instalar un sistema nuevo»). Hoy rocola-actualiza baja el sistema nuevo a la otra copia del
// disco y deja /run/rocola-reinicio-sistema (ahora con el numero del sistema dentro), pero el sistema nuevo solo entraba «al siguiente encendido»:
// en un bar que casi nunca se apaga, tardaba dias. Ahora, con un sistema nuevo esperando, la rocola se reinicia SOLA cuando:
//   (1) el interruptor «actualiza_madrugada» esta encendido (de fabrica si: el dueno lo aprobo);
//   (2) lleva LIBRE media hora seguida (la misma regla «libre» de RocolaOs.Vida.cs, la que escribe libre=1 en /run/rocola-vivo.txt: sin musica,
//       sin cola, sin creditos, sin botones en 10 minutos, sin la ventana de ajustes, sin un diagnostico ni una medida del convertidor);
//   (3) es entre las actualiza_desde (4) y las actualiza_hasta (9) de la manana, hora de la rocola (desde incluida, hasta no: a las 4:00 si, a las
//       8:59 si, a las 9:00 no; con desde mayor que hasta cruza la medianoche; iguales: nunca);
//   (4) el reloj no esta claramente mal (anos menores de 2026: una placa sin pila arranca en 2000 y las 4 de la manana serian cualquier hora);
//   (5) no se reinicio ya por ESTE mismo sistema pendiente: si tras reiniciar sigue pendiente (la instalacion fallo, o el sistema volvio al
//       anterior) NO se vuelve a reiniciar sola por el. La marca va en los datos (rocola_actualiza_madrugada.txt: la version y la hora), y se
//       escribe ANTES de pedir el reinicio.
// Fuera de ese horario, o si alguien toca algo (la media hora empieza de nuevo), no hace nada: el sistema nuevo entra al siguiente encendido
// como siempre. Queda en la bitacora de Rocola OS (hora y motivo) y, por el lanzador, en rocola_actualizaciones.txt.
//
// COMO REINICIA (el camino que ya existia en el lanzador, el mismo del codigo de salida 46 y de «Reiniciar ahora» de Ctrl+F3 -> Actualizaciones): deja
// /run/rocola-reinicia-equipo-ya (una linea: el motivo) y se cierra con SIGUSR1 (el cierre en orden que CONSERVA creditos y cola: ninguno hay
// con la rocola libre, pero es la via de todos los reinicios propios de Rocola OS). El lanzador (/usr/bin/rocola) la ve cerrada y reinicia el
// equipo SIN rocola-xp abierta: asi el apagado del sistema no le manda SIGTERM, que es el boton de encendido y borra el estado. Solo con el
// lanzador (ROCOLA_LANZADOR=1: sin el nadie reinicia el equipo, y la rocola se quedaria cerrada).
//
// LA DECISION ES UNA FUNCION PURA (Decide): el sistema pendiente, la hora, cuanto lleva libre, por que sistema ya se reinicio y los ajustes; la
// orden --prueba-actualiza-madrugada la recorre con muchos casos (3:59, 4:00, 8:59, 9:00, 29 min libre, 30 min, apagado, ya reiniciado, reloj
// en 2025...). El latido (1 s) solo lleva la cuenta de «libre desde» con el reloj de milisegundos (Environment.TickCount64: no el de la pared,
// que puede saltar: RocolaOsHora) y llama a Decide.
// Para probarlo: ROCOLA_ACTUALIZA_LIBRE_S (los segundos libres que se piden; 1800 de fabrica) y, como siempre, ROCOLA_LIBRE_MIN (los 10 minutos
// sin botones de «libre»); las horas se cambian con actualiza_desde= y actualiza_hasta= (de 0 a 24 es siempre).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraActualizaMadrugada()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsActualizaMadrugada.Nombre,
                Que = "reinicia sola de madrugada para instalar un sistema nuevo (rocola libre media hora, entre las 4 y las 9)",
                DeFabrica = true, Siempre = true,
                Claves = new[]
                {
                    RocolaOsClave.SiNo(RocolaOsActualizaMadrugada.ClaveActiva, true, true,
                        "si hay un sistema nuevo esperando y la rocola lleva media hora libre dentro del horario, se reinicia sola para instalarlo (1) o espera al siguiente encendido (0)"),
                    RocolaOsClave.SiNo(RocolaOsActualiza.ClaveSolo, true, true,
                        "el sistema nuevo se baja solo, de fondo (1) o solo cuando el dueno pulsa «Descargar» en Ctrl+F3 -> Actualizaciones (0; sigue mirando si hay uno)"),
                    RocolaOsClave.Entero(RocolaOsActualizaMadrugada.ClaveDesde, 4, 0, 23, true, "la hora (de 0 a 23) desde la que puede reiniciarse sola para instalar un sistema nuevo"),
                    RocolaOsClave.Entero(RocolaOsActualizaMadrugada.ClaveHasta, 9, 0, 24, true, "la hora (de 0 a 24) hasta la que puede hacerlo (esa hora ya no entra: 9 es hasta las 8:59)"),
                },
                Latido = RocolaOsActualizaMadrugada.Late,
                Arranca = f => Form1.RocolaOsActualiza.JuntaBitacoraSueltaDeFondo(),   // (la 59, ERRORES-59 punto 29: una vez)
                Vivo = (f, sb) => RocolaOsActualizaMadrugada.Renglones(sb),
            });
        }
    }

    internal static class RocolaOsActualizaMadrugada
    {
        internal const string Nombre = "actualiza_sistema";
        internal const string ClaveActiva = "actualiza_madrugada", ClaveDesde = "actualiza_desde", ClaveHasta = "actualiza_hasta";
        internal const string ArchivoMarca = "rocola_actualiza_madrugada.txt";
        internal const int SegundosLibresDeFabrica = 1800, AnoMinimo = 2026;

        // ================================================================== la decision (pura)
        internal enum Veredicto { Reinicia, Apagado, NoHayPendiente, RelojMalo, YaSeReinicioPorEste, NoEstaLibre, FaltaLibre, FueraDeHorario }

        // ¿es hora? (hora de la rocola, entera): desde incluida y hasta no; si desde > hasta cruza la medianoche; si son iguales, nunca
        internal static bool EnHorario(int hora, int desde, int hasta)
        {
            if (desde == hasta) return false;
            if (desde < hasta) return hora >= desde && hora < hasta;
            return hora >= desde || hora < hasta;
        }

        // pendiente: la version del sistema que espera (null = ninguno); libreSeg: los segundos que lleva LIBRE sin parar (menos de 0: no esta libre);
        // yaReiniciadoPor: el sistema por el que ya se reinicio sola alguna vez (null = ninguno); segundosPedidos: cuanto tiene que llevar libre
        internal static Veredicto Decide(bool encendido, string pendiente, DateTime ahora, double libreSeg, string yaReiniciadoPor, int desde, int hasta, int segundosPedidos)
        {
            if (!encendido) return Veredicto.Apagado;
            if (pendiente == null) return Veredicto.NoHayPendiente;
            if (ahora.Year < AnoMinimo) return Veredicto.RelojMalo;
            if (yaReiniciadoPor != null && yaReiniciadoPor == pendiente) return Veredicto.YaSeReinicioPorEste;
            if (libreSeg < 0) return Veredicto.NoEstaLibre;
            if (libreSeg < segundosPedidos) return Veredicto.FaltaLibre;
            if (!EnHorario(ahora.Hour, desde, hasta)) return Veredicto.FueraDeHorario;
            return Veredicto.Reinicia;
        }

        // ================================================================== lo que mira del sistema
        internal static string ArchivoPendiente { get { return RocolaOs.Run("rocola-reinicio-sistema"); } }
        internal static string ArchivoReinicio { get { return RocolaOs.Run("rocola-reinicia-equipo-ya"); } }

        // el sistema nuevo que espera: null si no hay ninguno; si hay y no dice cual (un rocola-actualiza viejo), «?»; si no, su numero (solo cifras
        // y letras: va a una marca y a la bitacora)
        internal static string Pendiente()
        {
            try
            {
                string f = ArchivoPendiente;
                if (!File.Exists(f)) return null;
                string v = "";
                try { using (StreamReader r = new StreamReader(f)) v = (r.ReadLine() ?? "").Trim(); } catch { }
                StringBuilder b = new StringBuilder();
                foreach (char c in v) { if (b.Length >= 24) break; if ((c >= '0' && c <= '9') || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '.' || c == '-' || c == '_') b.Append(c); }
                return b.Length == 0 ? "?" : b.ToString();
            }
            catch { return null; }
        }

        // el sistema por el que ya se reinicio sola (la marca de los datos: «version=N»), o null
        internal static string YaReiniciadoPor()
        {
            try
            {
                string f = RocolaOs.Datos(ArchivoMarca);
                if (!File.Exists(f)) return null;
                foreach (string l in File.ReadAllLines(f))
                    if (l.StartsWith("version=", StringComparison.Ordinal)) { string v = l.Substring(8).Trim(); return v.Length == 0 ? null : v; }
            }
            catch { }
            return null;
        }
        // la marca se escribe ANTES de pedir el reinicio y de una pieza (archivo de paso y cambio de nombre: un apagon no la deja a medias); false si no se pudo
        private static bool PonMarca(string version, DateTime ahora)
        {
            try
            {
                string f = RocolaOs.Datos(ArchivoMarca), n = f + ".n";
                File.WriteAllText(n, "# reiniciada sola de madrugada para instalar un sistema nuevo: por cada sistema pendiente, UNA vez (si sigue pendiente, no se repite)\nversion=" + version
                    + "\nhora=" + ahora.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + "\n");
                File.Move(n, f, true);
                return true;
            }
            catch (Exception ex) { RocolaOs.Falla(Nombre, "escribir la marca del reinicio", ex); return false; }
        }

        // ================================================================== el latido
        private static long libreDesdeMs = -1;       // (Environment.TickCount64 de cuando empezo a estar libre; -1: no lo esta)
        private static string ultimoMotivo;          // (lo que dijo la ultima vez: para apuntarlo una vez, no cada segundo)
        private static bool avisoSinLanzador;
        internal static string UltimaDecision { get; private set; }
        internal static int Reinicios;               // (pruebas) cuantas veces pidio reiniciar

        internal static bool ConLanzador { get { try { return Environment.GetEnvironmentVariable("ROCOLA_LANZADOR") == "1"; } catch { return false; } } }
        internal static int SegundosLibres
        {
            get
            {
                try { int n; string e = Environment.GetEnvironmentVariable("ROCOLA_ACTUALIZA_LIBRE_S"); if (!string.IsNullOrEmpty(e) && int.TryParse(e.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out n) && n <= 7200) return n; } catch { }
                return SegundosLibresDeFabrica;
            }
        }
        internal static double LibreSegundos(long ahoraMs) { return libreDesdeMs < 0 ? -1 : Math.Max(0, (ahoraMs - libreDesdeMs) / 1000.0); }
        internal static bool Encendido { get { return RocolaOs.AjusteSiNo(ClaveActiva); } }
        // lo ultimo que se leyo del sistema pendiente y de la marca (Late), y cuando; cada cuanto se vuelve a leer
        internal const long LecturaCadaMs = 30000;
        private static long leidoMs = -1; private static string leidoPendiente, leidoYa, leidoPrograma; private static bool leidoEnHorario;
        internal static int Lecturas;   // (pruebas) cuantas veces leyo de verdad

        internal static void Late(Form1 r)
        {
            if (!RocolaOs.Activo) return;
            long ahora = Environment.TickCount64;
            // la cuenta de «libre sin parar» corre siempre (con el interruptor apagado tambien: se puede encender con la rocola ya libre)
            bool libre = false;
            try { libre = r.RocolaOsLibre(); } catch { }
            if (!libre) libreDesdeMs = -1; else if (libreDesdeMs < 0) libreDesdeMs = ahora;
            if (!Encendido) return;   // (sin leer nada mas: apagado no gasta ni un archivo)
            // lo barato primero: mientras no lleve libre lo pedido, no se mira ni el archivo del sistema pendiente
            int desde = RocolaOs.AjusteEntero(ClaveDesde), hasta = RocolaOs.AjusteEntero(ClaveHasta);
            double libreSeg = LibreSegundos(ahora);
            if (libreSeg < SegundosLibres) return;
            DateTime hora = DateTime.Now;
            // (4-12-2026) lo que dicen el archivo del sistema pendiente y la marca se lee como mucho cada 30 s (guardando lo ultimo leido), y justo al
            // entrar en el horario: antes, con un sistema pendiente y la rocola libre fuera de horario, eran dos lecturas de archivo CADA SEGUNDO
            bool enHorario = EnHorario(hora.Hour, desde, hasta);
            if (leidoMs < 0 || ahora - leidoMs >= LecturaCadaMs || ahora < leidoMs || (enHorario && !leidoEnHorario))
            {
                leidoMs = ahora; Lecturas++; leidoPendiente = Pendiente(); leidoYa = leidoPendiente == null ? null : YaReiniciadoPor();
                leidoPrograma = leidoPendiente == null ? RocolaOsPrograma.Pendiente() : null;   // (la 55, B8) un programa nuevo (sin sistema) que espera la reapertura
            }
            leidoEnHorario = enHorario;
            string pendiente = leidoPendiente;
            if (pendiente == null)
            {
                UltimaDecision = Veredicto.NoHayPendiente.ToString();
                // (la 55, B8) un programa nuevo bajado aparte entra igual (con las mismas reglas), reabriendo la rocola conservando el estado, sin reiniciar el equipo
                if (leidoPrograma != null) RocolaOsPrograma.Madrugada(leidoPrograma, hora, libreSeg, desde, hasta);
                return;
            }
            string ya = leidoYa;
            Veredicto v = Decide(true, pendiente, hora, libreSeg, ya, desde, hasta, SegundosLibres);
            if (v != Veredicto.Reinicia) { Motivo(v, pendiente, hora, desde, hasta); return; }
            Reinicia(pendiente, hora, libreSeg, desde, hasta);
        }

        private static void Motivo(Veredicto v, string pendiente, DateTime hora, int desde, int hasta)
        {
            // (se apunta una vez por cambio de motivo, y solo lo que vale la pena: con un sistema pendiente que no se reinicio por algo)
            if (v == Veredicto.NoHayPendiente || v == Veredicto.Apagado) { UltimaDecision = v.ToString(); return; }
            string m = v + "|" + pendiente;
            UltimaDecision = v.ToString();
            if (m == ultimoMotivo) return;
            ultimoMotivo = m;
            string texto = v == Veredicto.RelojMalo ? "el reloj dice " + hora.Year + ": no se reinicia hasta que tenga la hora buena"
                : v == Veredicto.YaSeReinicioPorEste ? "ya se reinicio sola por el sistema " + pendiente + " y sigue pendiente: no se vuelve a intentar sola"
                : v == Veredicto.FueraDeHorario ? "son las " + hora.ToString("HH:mm", CultureInfo.InvariantCulture) + ", fuera del horario (de las " + desde + " a las " + hasta + ")"
                : v.ToString();
            RocolaOs.Apunta(Nombre, "el sistema " + pendiente + " espera y la rocola esta libre, pero no se reinicia: " + texto);
        }

        [DllImport("libc", EntryPoint = "kill", SetLastError = true)] private static extern int Mata(int pid, int senal);
        private static void Reinicia(string pendiente, DateTime hora, double libreSeg, int desde, int hasta)
        {
            string motivo = "sistema nuevo " + pendiente + " (de madrugada: libre " + (int)(libreSeg / 60) + " min, son las " + hora.ToString("HH:mm", CultureInfo.InvariantCulture) + ")";
            if (!ConLanzador)
            {
                if (!avisoSinLanzador) { avisoSinLanzador = true; RocolaOs.Apunta(Nombre, "el sistema " + pendiente + " esperaba y era la hora, pero la rocola no corre bajo el lanzador (ROCOLA_LANZADOR): nadie reiniciaria el equipo"); }
                UltimaDecision = "SinLanzador";
                return;
            }
            // (1) la marca PRIMERO: si no se puede escribir, no se reinicia (sin ella, un sistema que no entra reiniciaria cada noche)
            if (!PonMarca(pendiente, hora)) { UltimaDecision = "SinMarca"; return; }
            // (2) y (3): el pedido para el lanzador y el cierre en orden (PideReinicio)
            if (!PideReinicio(motivo, "REINICIO DEL EQUIPO para instalar el " + motivo)) { UltimaDecision = "SinPedido"; return; }
            Reinicios++; UltimaDecision = "Reinicia";
            libreDesdeMs = -1; ultimoMotivo = null;
        }

        // EL REINICIO DEL EQUIPO POR LA VIA QUE CONSERVA EL ESTADO (el de la madrugada y el boton «Reiniciar ahora» de Ctrl+F3 -> Actualizaciones): deja
        // /run/rocola-reinicia-equipo-ya (una linea: el motivo; de una pieza) y se cierra con SIGUSR1 (TaskManagerClosing: creditos, cola y lo que suena se
        // guardan; el SIGTERM del apagado es el boton de poder y los borra). El lanzador reinicia el equipo cuando rocola-xp ya se cerro. false si no se pudo
        // dejar el pedido (entonces no se cierra nada). Quien llama comprueba antes ConLanzador (sin lanzador, nadie volveria a abrir la rocola).
        internal static bool PideReinicio(string motivo, string apunte)
        {
            try { string f = ArchivoReinicio; File.WriteAllText(f + ".n", motivo + "\n"); File.Move(f + ".n", f, true); }
            catch (Exception ex) { RocolaOs.Falla(Nombre, "dejar el pedido de reinicio", ex); return false; }
            RocolaOs.Apunta(Nombre, apunte + ": se cierra la rocola en orden y el lanzador reinicia");
            try { Mata(Environment.ProcessId, 10); } catch (Exception ex) { RocolaOs.Falla(Nombre, "SIGUSR1", ex); }
            return true;
        }

        // lo que va a /run/rocola-vivo.txt (la memoria USB lo guarda): si hay un sistema esperando y si la rocola va a reiniciarse sola
        internal static void Renglones(StringBuilder sb)
        {
            string p = Pendiente();
            sb.Append("sistema_pendiente=").Append(p ?? "").Append('\n');
            sb.Append("reinicio_madrugada=").Append(Encendido ? 1 : 0).Append('\n');
            if (p != null) sb.Append("reinicio_madrugada_ya_hecho=").Append(YaReiniciadoPor() == p ? 1 : 0).Append('\n');
        }
    }
}
