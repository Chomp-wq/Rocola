// EL ESTADO VIVO (rocola_estado.txt: creditos, lo que suena y la fila), CUATRO CUIDADOS DE LA 59 (23 y 24-12-2026):
//  1. CORTADO A LA MITAD. Un archivo que perdio su final (un disco malo) y conserva su encabezado se leia tal cual: la fila de 4 quedaba en 1 y el
//     renglon partido volvia como un credito. Ahora lleva un renglon «con_fin=1» al principio y otro «fin=1» al final; si falta el del final, se lee la
//     copia (.bak: lo de un momento antes). Un archivo de antes (la 58) no trae ninguno de los dos y se lee como siempre; un programa de antes se salta
//     los dos renglones.
//  2. LA HORA DE 1970. Con la placa sin pila la rocola prende sin hora y lo guardado queda con esa fecha. Si al volver a leerlo ya hay hora de verdad,
//     parecia de otro dia y se tiraban los creditos y la fila: una fecha que no puede ser no dice de que dia es, y se conserva.
//  3. LOS DATOS LLENOS. El lanzador aparta 16 MB (/rocola/datos/.reserva) y los suelta en su vuelta de cada minuto: lo puesto en ese minuto no quedaba
//     guardado y un corte de luz se lo llevaba. Ahora el que se topa con «no hay sitio» al guardar los creditos y la fila los suelta EN ESE MOMENTO y
//     lo guarda otra vez ahi mismo (el lanzador los vuelve a apartar cuando sobra sitio).
//  4. ¿QUEDO LA ORDEN DEL CELULAR? Al abrir se recuerda de cuando es lo guardado: si es de ANTES de una orden que quedo a la mitad, esa orden no quedo
//     (RocolaOs.Celular59Repetida.cs).
//  5. (la 65) EL DISCO QUE VUELVE CON EL INFINITO ENCENDIDO. Si la musica de lo guardado estaba en otro disco que al abrir aun no aparecia, XP espera a que
//     vuelva y a que la rocola este callada y sin fila para recuperar los creditos y la fila. Con el infinito nunca esta callada: no volvian en toda la
//     noche. Ahora, al volver el disco, se lee la biblioteca con la cancion sonando (como F5) y el infinito le deja el hueco al acabar la que suena.
// Los ganchos: g2601 a g2604 y g2710 (Codigo/Form1.Datos.cs). Sin ROCOLA_OS, lo de XP.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Rocola
{
    public partial class Form1
    {
        private const string RocolaOsEstadoCab = "ROCOLA-ESTADO v1", RocolaOsEstadoConFin = "con_fin=1", RocolaOsEstadoFin = "fin=1";

        // (RocolaOsC59EstadoEscribe, lo ultimo antes de escribir) los dos renglones
        private static string RocolaOsEstadoMarca(string texto)
        {
            if (!RocolaOs.Activo || !texto.StartsWith(RocolaOsEstadoCab + "\r\n", StringComparison.Ordinal)) return texto;
            return RocolaOsEstadoCab + "\r\n" + RocolaOsEstadoConFin + "\r\n" + texto.Substring(RocolaOsEstadoCab.Length + 2) + RocolaOsEstadoFin + "\r\n";
        }

        // ¿esta entero? null si si; si no, que le falta
        private static string RocolaOsEstadoRoto(string[] l)
        {
            bool conFin = false, fin = false, creditos = false;
            foreach (string s in l)
            {
                if (s.IndexOf('\0') >= 0) return "trae ceros";
                if (s == RocolaOsEstadoConFin) conFin = true;
                else if (s == RocolaOsEstadoFin) fin = true;
                else if (s.StartsWith("creditos=", StringComparison.Ordinal)) creditos = true;
            }
            if (conFin) return fin ? null : "le falta el final";
            return creditos || !RocolaOs.Activo ? null : "le falta el final";   // (uno de antes: siempre trae sus creditos)
        }

        // g2710 (EncolaEstado, en el hilo que guarda): con el disco lleno y algo apartado, se suelta y se guarda otra vez; si no, el fallo de siempre
        private static void RocolaOsEstadoGuarda(string ruta, string texto)
        {
            try { EscribeSeguroYa(ruta, texto); }
            catch (Exception ex) { if (!RocolaOsEstadoSuelta(ruta, ex)) throw; EscribeSeguroYa(ruta, texto); }
        }
        // lo apartado: .reserva, en la carpeta de encima de los datos (/rocola/datos/xp -> /rocola/datos; ROCOLA_RESERVA, la misma del lanzador, para probarlo)
        private static bool RocolaOsEstadoSuelta(string ruta, Exception ex)
        {
            if (!RocolaOs.Activo || !RocolaOsDatosLlena.EsDiscoLleno(ex)) return false;
            try
            {
                string r = Environment.GetEnvironmentVariable("ROCOLA_RESERVA");
                if (string.IsNullOrEmpty(r)) r = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(ruta))) ?? "/", ".reserva");
                FileInfo f = new FileInfo(r);
                long mide = f.Exists ? f.Length : 0;
                if (mide == 0 || f.LinkTarget != null) return false;
                f.Delete();
                RocolaOs.Apunta(RocolaOsVida.Nombre, "los datos estan llenos: se suelta lo apartado (" + (mide >> 20) + " MB) para guardar los creditos y la fila ahora mismo");
                return true;
            }
            catch (Exception e2) { RocolaOs.Falla(RocolaOsVida.Nombre, "soltar lo apartado con los datos llenos", e2); return false; }
        }

        // de cuando era lo guardado al abrir (los «ticks» de su renglon ts=): 0 si aun no se lee, -1 si no habia nada o no lo dice
        private static long rocolaOsEstadoDe;
        internal static long RocolaOsEstadoDe { get { return System.Threading.Interlocked.Read(ref rocolaOsEstadoDe); } }
        internal bool RocolaOsEstadoRestaurado { get { return stateRestored; } }

        // (5) cada segundo, desde el latido del infinito (este encendido o no). Verdadero: el infinito no pone nada hasta que se recupere
        private bool rocolaOsEstadoLeida; private long rocolaOsEstadoMiraMs;
        private bool RocolaOsEstadoVuelve()
        {
            if (stateRestored) { rocolaOsEstadoLeida = false; return false; }
            if (startupReadPending || libBuilding || startupClosing || (scanner != null && scanner.IsBusy)) return false;
            List<string> faltan = stateMissingRoots;
            if (faltan != null && faltan.Count > 0)
            {
                rocolaOsEstadoLeida = true;   // (tambien si quien la lee es XP, callada: si mientras lee entra algo a sonar, ya no lo recuperaba nunca)
                if (nowPlaying == null && queue.Count == 0) return false;   // (callada: lo de XP, AnimTimer_Tick)
                if (Environment.TickCount64 - rocolaOsEstadoMiraMs < 5000) return false;
                rocolaOsEstadoMiraMs = Environment.TickCount64;
                if (searchOpen || EnDisco || configMode || maintMode || ajustesAbiertos || videoOn || (DateTime.Now - lastInput).TotalSeconds < 10) return false;   // (alguien la usa: leer la biblioteca lo sacaria de donde esta)
                bool alguna = false;
                foreach (string r in faltan) try { if (Directory.Exists(r)) { alguna = true; break; } } catch { }
                if (!alguna) return false;
                RocolaOs.Apunta(RocolaOsVida.Nombre, "volvio el disco de lo guardado: se lee la biblioteca y al acabar la que suena se recuperan los creditos y la fila");
                stateMissingRoots = null;
                StartScan(AllMusicRoots());
                return true;
            }
            if (!rocolaOsEstadoLeida) return false;
            if (nowPlaying == null && queue.Count == 0) { rocolaOsEstadoLeida = false; RestoreState(); return !stateRestored; }
            if (RocolaOsEstadoNoCalla()) { RocolaOsEstadoJunta(); return !stateRestored; }
            return true;
        }
        // (con el infinito basta dejarle el hueco al acabar la que suena) con «Repetir la lista», la musica de la casa o una noche en que siempre hay algo en la fila, la
        // rocola nunca queda callada: los creditos y la fila de antes no volvian en toda la noche. Se juntan con lo que hay, sin cortar la que suena: lo de antes
        // delante (como lo guarda SaveState) y los creditos sumados
        private bool RocolaOsEstadoNoCalla()
        {
            foreach (PlayItem q in queue) if (q != null && !RocolaOsInfEs(q)) return true;
            return RocolaOsCasaReg.Es(nowPlaying) || (c59Repetir != 0 && C59DeTelefono(nowPlaying)) || (c59Repetir == 2 && RocolaOsInfEs(nowPlaying));
        }
        private void RocolaOsEstadoJunta()
        {
            if (TfPorAcabar() || !RocolaOsTfSueltaRelevo()) return;   // (la que sigue ya esta entrando: al segundo siguiente)
            string[] antes = EstadoPorRestaurar();
            rocolaOsEstadoLeida = false;
            if (antes == null) { stateRestored = true; SaveState(); return; }   // (ya es de otro dia: no hay nada que juntar)
            StringBuilder t = new StringBuilder();
            foreach (string s in antes) t.Append(s.StartsWith("sonando=", StringComparison.Ordinal) ? "cola=" + s.Substring(8) : s).Append("\r\n");   // (lo que sonaba entonces espera su turno: nada se corta)
            List<PlayItem> mia = new List<PlayItem>(queue); int cr = credits;
            lock (estadoSolicitudLock) { System.Threading.Interlocked.Increment(ref estadoPedido); estadoUltimo = t.ToString(); }   // (RestoreState lo lee de aqui; al disco solo va lo ya junto, con SaveState)
            queue.Clear(); credits = 0;
            try { RestoreState(); }
            finally { if (!stateRestored) { queue.Clear(); credits = 0; } credits += cr; queue.AddRange(mia); }   // (si fallo a medias, solo lo de ahora: lo de antes sigue guardado aparte, y al segundo siguiente se sumaria otra vez)
            if (stateRestored) RocolaOs.Apunta(RocolaOsVida.Nombre, "se juntan los creditos y la fila de antes con lo de ahora: " + credits + " creditos y " + queue.Count + " en la fila");
            else rocolaOsEstadoLeida = true;   // (aun falta otro disco)
            UpdateCredits(); RefrescaCola(); PrecalientaSiguiente(); RocolaOsSpotifyPublicaSiguiente(); UpdateNowPlayingUI(); SaveState();
        }

        // g2601 y g2602: lo guardado, como LeeLineasSeguro; si esta cortado, la copia (si esta entera y es de la misma noche)
        private static string[] RocolaOsEstadoLee(string ruta)
        {
            string[] l = RocolaOsEstadoLeeEntero(ruta);
            if (RocolaOsEstadoDe == 0)   // (la primera vez: antes de que esta rocola guarde nada)
            {
                long t = -1, v;
                if (l != null) foreach (string s in l) if (s.StartsWith("ts=", StringComparison.Ordinal)) { if (long.TryParse(s.Substring(3), NumberStyles.None, CultureInfo.InvariantCulture, out v) && v > 0) t = v; break; }
                System.Threading.Interlocked.CompareExchange(ref rocolaOsEstadoDe, t, 0);
            }
            return l;
        }
        private static string[] RocolaOsEstadoLeeEntero(string ruta)
        {
            string[] l = LeeLineasSeguro(ruta);
            try
            {
                if (l == null || l.Length == 0 || l[0] != RocolaOsEstadoCab) return l;   // (con el encabezado malo, XP ya va a la copia)
                string roto = RocolaOsEstadoRoto(l);
                if (roto == null) return l;
                string[] b = File.Exists(ruta + ".bak") ? File.ReadAllLines(ruta + ".bak") : null;
                bool vale = b != null && b.Length > 0 && b[0] == RocolaOsEstadoCab && RocolaOsEstadoRoto(b) == null;
                if (vale)
                {
                    DateTime tl = SavedStateTime(l, ruta), tb = SavedStateTime(b, ruta + ".bak");
                    if (RocolaOsEstadoConHora(tl) && RocolaOsEstadoConHora(tb) && BusinessDay(tl) != BusinessDay(tb) && Math.Abs((tl - tb).TotalMinutes) > StateRecentMins) vale = false;   // (la copia es de otra noche)
                }
                RocolaOs.Apunta(RocolaOsVida.Nombre, "el estado guardado (creditos y fila) esta cortado (" + roto + "): " + (vale ? "se lee la copia, de un momento antes" : "no hay copia que sirva; se lee lo que quedo"));
                if (!vale) return l;
                // lo ultimo fue una moneda (4 creditos de un golpe) y su renglon llego entero: no se pierde
                int cl = RocolaOsEstadoCreditos(l, true), cb = RocolaOsEstadoCreditos(b, false);
                if (cb >= 0 && cl - cb >= 4) for (int i = 1; i < b.Length; i++) if (b[i].StartsWith("creditos=", StringComparison.Ordinal)) { b[i] = "creditos=" + cl.ToString(CultureInfo.InvariantCulture); break; }
                return b;
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsVida.Nombre, "mirar si el estado guardado esta entero", ex); return l; }
        }
        // (cortado: el ultimo renglon pudo quedar a medias y no cuenta)
        private static int RocolaOsEstadoCreditos(string[] l, bool cortado)
        {
            int n;
            for (int i = 1; i < l.Length - (cortado ? 1 : 0); i++)
                if (l[i].StartsWith("creditos=", StringComparison.Ordinal)) return int.TryParse(l[i].Substring(9), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) && n >= 0 ? n : -1;
            return -1;
        }

        // g2603 y g2604: de cuando es lo guardado. Con una fecha imposible (se guardo sin hora) y el reloj ya bueno, cuenta como de ahora
        private static DateTime RocolaOsEstadoFecha(DateTime ts)
        {
            if (!RocolaOs.Activo || RocolaOsEstadoConHora(ts)) return ts;
            DateTime ahora = DateTime.Now;
            return RocolaOsEstadoConHora(ahora) ? ahora : ts;
        }
        // (no RocolaOsRelojCreible, que compara con el dia en que se compilo: lo guardado hace dias por el programa de antes si trae hora buena)
        private static bool RocolaOsEstadoConHora(DateTime t) { return t.Year >= 2024; }
    }
}
