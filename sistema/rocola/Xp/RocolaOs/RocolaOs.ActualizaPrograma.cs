// EL PROGRAMA SOLO, VISTO DESDE LA ROCOLA (B8 de la version 55; PROPUESTA-B8.md; decision del dueno del 9-12-2026 y del 15-12-2026). El guion
// rocola-actualiza (parte 3) baja programa-xp-N de GitHub, lo comprueba, lo corre una vez con --version y lo pone en /rocola/datos/programa-xp/actual; el
// lanzador (/usr/bin/rocola) lo elige al abrir rocola-xp y lo da por bueno a los 120 s en pie (o vuelve atras). Esta clase solo LEE y dice, y reabre:
//   /run/rocola-programa-xp      lo que dejo el lanzador al abrir la rocola: de=sistema|bajado, numero=, compilado=, estrenando=0|1, version=, aviso=
//   /run/rocola-reinicio-programa  (una linea: el numero) hay un programa nuevo puesto que espera a que se reabra la rocola; el lanzador la borra al abrirla
// «Reabrir ahora» (Ctrl+F3 -> Actualizaciones y el telefono) cierra la rocola por la via que CONSERVA creditos, cola y lo que suena
// (RocolaOs.ReabreConservando: la marca del lanzador y SIGUSR1) y el lanzador abre el programa nuevo: sin reiniciar el equipo. Y SOLA DE MADRUGADA, con
// las mismas reglas del sistema nuevo (RocolaOsActualizaMadrugada: libre media hora, en el horario, el mismo interruptor), UNA vez por programa.
// Sin ganchos: nada de esto toca Codigo/.
using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsPrograma
    {
        internal const string Nombre = "actualiza_programa";
        internal const string ArchivoMarca = "rocola_actualiza_madrugada_programa.txt";

        internal sealed class Corre
        {
            internal bool Hay; internal string De = "", Numero = "", Version = "", Aviso = ""; internal long Compilado; internal bool Estrenando;
        }

        internal static string ArchivoCorre { get { return RocolaOs.Run("rocola-programa-xp"); } }
        internal static string ArchivoListo { get { return RocolaOs.Run("rocola-reinicio-programa"); } }

        // lo que dejo el lanzador (se vuelve a leer como mucho cada 0,5 s)
        private static Corre cache; private static long cacheMs = -1000;
        internal static Corre Lee()
        {
            long ahora = Environment.TickCount64;
            Corre c = cache;
            if (c != null && ahora - cacheMs < 500) return c;
            c = new Corre();
            try
            {
                string f = ArchivoCorre;
                if (File.Exists(f))
                {
                    c.Hay = true;
                    foreach (string r in File.ReadAllLines(f))
                    {
                        int i = r.IndexOf('='); if (i <= 0) continue;
                        string k = r.Substring(0, i).Trim(), v = r.Substring(i + 1).Trim(); if (v.Length > 300) v = v.Substring(0, 300);
                        long n;
                        switch (k)
                        {
                            case "de": c.De = v; break;
                            case "numero": c.Numero = Limpia(v); break;
                            case "version": c.Version = v; break;
                            case "aviso": c.Aviso = v; break;
                            case "compilado": if (long.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out n)) c.Compilado = n; break;
                            case "estrenando": c.Estrenando = v == "1"; break;
                        }
                    }
                }
            }
            catch { c = new Corre(); }
            cache = c; cacheMs = ahora;
            return c;
        }
        internal static void Olvida() { cache = null; cacheMs = -1000; }
        private static string Limpia(string v)
        {
            StringBuilder b = new StringBuilder();
            foreach (char c in v) { if (b.Length >= 24) break; if (char.IsLetterOrDigit(c) || c == '.' || c == '-' || c == '_') b.Append(c); }
            return b.ToString();
        }

        // la linea de Ctrl+F3 -> Actualizaciones y del telefono: que programa corre y de donde ("" si el lanzador aun no lo dijo, o no hay lanzador)
        internal static string Linea()
        {
            Corre c = Lee();
            if (!c.Hay || c.De.Length == 0) return "";
            string n = c.Numero.Length > 0 ? c.Numero : "?";
            if (c.De == "bajado")
                return "Programa de la rocola: el " + n + ", bajado aparte (sin cambiar el sistema)" + (c.Estrenando ? "; está a prueba: se da por bueno cuando lleva 2 minutos abierto sin caerse." : ".");
            return "Programa de la rocola: el " + n + ", el que llegó con el sistema.";
        }
        // lo que paso la ultima vez que un programa bajado no se quedo en pie: «fecha|N|motivo|a donde volvio» (null si no hay, o es de hace mas de 7 dias)
        internal static string Aviso()
        {
            string a = Lee().Aviso;
            if (string.IsNullOrEmpty(a)) return null;
            string[] p = a.Split('|');
            if (p.Length < 4) return null;
            DateTime t;
            if (DateTime.TryParseExact(p[0], "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out t) && (DateTime.Now - t).TotalDays > 7 && (DateTime.Now - t).TotalDays < 3650) return null;
            return "El programa " + Limpia(p[1]) + " no se quedó en pie (" + p[2] + ") y la rocola volvió al programa " + (p[3] == "sistema" ? "del sistema" : "anterior") + ". Ese no se vuelve a bajar.";
        }

        // el programa nuevo que espera la reapertura: null si no hay ninguno, y si no dice cual, «?»
        internal static string Pendiente()
        {
            try
            {
                string f = ArchivoListo;
                if (!File.Exists(f)) return null;
                string v = ""; try { using (StreamReader r = new StreamReader(f)) v = (r.ReadLine() ?? "").Trim(); } catch { }
                v = Limpia(v);
                return v.Length == 0 ? "?" : v;
            }
            catch { return null; }
        }

        // «Reabrir ahora»: false (con el motivo en «no») si no se puede
        internal static string NoPuedeReabrir()
        {
            if (!RocolaOs.Activo) return "Necesita Rocola OS encendido.";
            if (!RocolaOsActualizaMadrugada.ConLanzador) return "Solo con el lanzador de Rocola OS: aquí nadie volvería a abrir la rocola.";
            return null;
        }
        internal static bool Reabre(string motivo)
        {
            if (NoPuedeReabrir() != null) return false;
            RocolaOs.ReabreConservando(motivo);
            return true;
        }

        // ================================================================== de madrugada (la misma decision pura del sistema)
        internal static string YaReabiertoPor()
        {
            try
            {
                string f = RocolaOs.Datos(ArchivoMarca);
                if (!File.Exists(f)) return null;
                foreach (string l in File.ReadAllLines(f)) if (l.StartsWith("version=", StringComparison.Ordinal)) { string v = l.Substring(8).Trim(); return v.Length == 0 ? null : v; }
            }
            catch { }
            return null;
        }
        private static bool PonMarca(string version, DateTime ahora)
        {
            try
            {
                string f = RocolaOs.Datos(ArchivoMarca), n = f + ".n";
                File.WriteAllText(n, "# reabierta sola de madrugada para entrar un programa nuevo: por cada programa pendiente, UNA vez\nversion=" + version
                    + "\nhora=" + ahora.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + "\n");
                File.Move(n, f, true);
                return true;
            }
            catch (Exception ex) { RocolaOs.Falla(Nombre, "escribir la marca de la reapertura", ex); return false; }
        }
        private static string ultimoMotivo;
        internal static int Reaperturas;      // (pruebas)
        internal static string UltimaDecision { get; private set; }
        // lo llama el latido de RocolaOsActualizaMadrugada cuando no hay un sistema nuevo esperando, la rocola lleva libre lo pedido y el interruptor esta encendido
        internal static void Madrugada(string pendiente, DateTime hora, double libreSeg, int desde, int hasta)
        {
            if (pendiente == null) { UltimaDecision = "NoHayPendiente"; return; }
            RocolaOsActualizaMadrugada.Veredicto v = RocolaOsActualizaMadrugada.Decide(true, pendiente, hora, libreSeg, YaReabiertoPor(), desde, hasta, RocolaOsActualizaMadrugada.SegundosLibres);
            UltimaDecision = v.ToString();
            if (v != RocolaOsActualizaMadrugada.Veredicto.Reinicia)
            {
                string m = v + "|" + pendiente;
                if (m != ultimoMotivo && v != RocolaOsActualizaMadrugada.Veredicto.NoHayPendiente)
                {
                    ultimoMotivo = m;
                    RocolaOs.Apunta(Nombre, "el programa " + pendiente + " espera y la rocola esta libre, pero no se reabre: " + v);
                }
                return;
            }
            if (!RocolaOsActualizaMadrugada.ConLanzador) { UltimaDecision = "SinLanzador"; return; }
            if (!PonMarca(pendiente, hora)) { UltimaDecision = "SinMarca"; return; }   // (la marca PRIMERO: sin ella no se reabre)
            ultimoMotivo = null; Reaperturas++;
            Reabre("programa nuevo " + pendiente + " (de madrugada: libre " + (int)(libreSeg / 60) + " min, son las " + hora.ToString("HH:mm", CultureInfo.InvariantCulture) + ")");
        }
    }
}
