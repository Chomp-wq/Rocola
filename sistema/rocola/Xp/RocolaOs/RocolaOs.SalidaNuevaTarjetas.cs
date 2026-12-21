// ROCOLA OS (cadena de audio nueva; CADENA_NUEVA.md §4; CADENA_NUEVA_salida.md): CUAL TARJETA USA LA SALIDA NUEVA, POR SU NOMBRE.
// En XP la tarjeta es «la predeterminada de Windows»; en Rocola OS el lanzador le pasa a rocola-xp ROCOLA_ALSA=$(rocola-tarjeta), con el
// NUMERO de la tarjeta (plughw:N,M). Un aparato USB (el SMSL PO100 del dueno) puede salir con otro numero de un arranque a otro, asi que la
// salida nueva la elige por su NOMBRE de ALSA (el «id» de /proc/asound/cardN/id: «PO100», «Generic»...) y la abre como hw:CARD=id,DEV=n:
//   - la guardada en rocola_tarjeta.txt (la de rocola-tarjeta y rocola-sonido: «plughw:CARD=id,DEV=n», o la de antes, «plughw:N,M», que
//     sigue valiendo: se busca su id con el numero de ahora);
//   - si no hay nada guardado, la AUTOMATICA: la primera USB (que no sea HDMI) y, si no hay, la primera que no sea HDMI (lo de siempre);
//   - si la guardada no esta conectada, se avisa (bitacora y hoja Sonido) y se usa la mejor que haya; el motor mira cada 2 s si volvio (o
//     si aparecio una USB, en la automatica) y se cambia a ella.
// Su control de volumen por hardware, si tiene, se pone UNA vez al 100 % (0 dB) y sin silencio, y no se vuelve a tocar (el volumen del dueno
// es digital: RocolaOs.SalidaNuevaMotor.cs).
using System;
using System.Threading;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Rocola
{
    internal static partial class SalidaNueva
    {
        internal sealed class Eleccion
        {
            internal int Tarjeta = -1, Dispositivo, Numero;
            internal string Id = "", Nombre = "", Porque = "", Aviso = "";
            internal bool Usb, Hdmi;
            internal string Pcm { get { return Id.Length > 0 ? "hw:CARD=" + Id + ",DEV=" + Dispositivo.ToString(CultureInfo.InvariantCulture) : "hw:" + Tarjeta.ToString(CultureInfo.InvariantCulture) + "," + Dispositivo.ToString(CultureInfo.InvariantCulture); } }
            internal string ClaveNombre { get { return Id.Length > 0 ? "plughw:CARD=" + Id + ",DEV=" + Dispositivo.ToString(CultureInfo.InvariantCulture) : "plughw:" + Tarjeta.ToString(CultureInfo.InvariantCulture) + "," + Dispositivo.ToString(CultureInfo.InvariantCulture); } }
        }

        private static readonly Regex reNumero = new Regex(@"^(?:plug)?hw:([0-9]+),([0-9]+)$", RegexOptions.CultureInvariant);
        private static readonly Regex reNombre = new Regex(@"^(?:plug)?hw:CARD=([A-Za-z0-9_\-]+),DEV=([0-9]+)$", RegexOptions.CultureInvariant);
        internal static bool EsClaveDeTarjeta(string s) { return s != null && (reNumero.IsMatch(s) || reNombre.IsMatch(s)); }

        // el id de ALSA de la tarjeta N («» si no se sabe)
        internal static string IdDe(int tarjeta)
        {
            try
            {
                string f = Path.Combine(RocolaOsAsound, "card" + tarjeta.ToString(CultureInfo.InvariantCulture), "id");
                return File.Exists(f) ? File.ReadAllText(f).Trim() : "";
            }
            catch { return ""; }
        }
        private static string RocolaOsAsound
        {
            get { string v = null; try { v = Environment.GetEnvironmentVariable("ROCOLA_ASOUND"); } catch { } return string.IsNullOrEmpty(v) ? "/proc/asound" : v; }
        }
        // EL NUMERO DE AHORA de una clave guardada («plughw:N,M» tal cual; «plughw:CARD=id,DEV=M»: el de la tarjeta con ese id). null si no esta.
        internal static string ANumero(string clave)
        {
            if (clave == null) return null;
            Match m = reNumero.Match(clave);
            if (m.Success) return "plughw:" + m.Groups[1].Value + "," + m.Groups[2].Value;
            m = reNombre.Match(clave);
            if (!m.Success) return null;
            foreach (RocolaOsSalida s in RocolaOs.SalidasDeSonido())
                if (IdDe(s.Tarjeta) == m.Groups[1].Value && s.Dispositivo.ToString(CultureInfo.InvariantCulture) == m.Groups[2].Value) return s.Clave;
            return null;
        }
        // LA CLAVE CON NOMBRE de una salida de la lista («plughw:CARD=id,DEV=M»; sin id, la del numero)
        internal static string ANombre(string claveNumero)
        {
            Match m = reNumero.Match(claveNumero ?? "");
            if (!m.Success) return claveNumero;
            int t = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            string id = IdDe(t);
            return id.Length > 0 && Regex.IsMatch(id, "^[A-Za-z0-9_\\-]+$") ? "plughw:CARD=" + id + ",DEV=" + m.Groups[2].Value : claveNumero;
        }

        // LA TARJETA QUE TOCA AHORA (la guardada, o la automatica con la USB primero). null si no hay ninguna salida.
        internal static Eleccion Elige()
        {
            List<RocolaOsSalida> l = RocolaOs.SalidasDeSonido();
            if (l.Count == 0) return null;
            Func<RocolaOsSalida, Eleccion> de = s => new Eleccion { Tarjeta = s.Tarjeta, Dispositivo = s.Dispositivo, Numero = s.Numero, Id = IdDe(s.Tarjeta), Nombre = s.NombreTarjeta, Usb = s.Usb, Hdmi = s.Hdmi };
            string g = RocolaOs.SalidaGuardadaCruda();
            string aviso = "";
            if (g != null)
            {
                Match m = reNombre.Match(g);
                if (m.Success)
                {
                    foreach (RocolaOsSalida s in l)
                        if (IdDe(s.Tarjeta) == m.Groups[1].Value && s.Dispositivo.ToString(CultureInfo.InvariantCulture) == m.Groups[2].Value)
                        { Eleccion e = de(s); e.Porque = "la guardada (" + m.Groups[1].Value + ")"; return e; }
                    aviso = "La tarjeta guardada «" + m.Groups[1].Value + "» no está conectada";
                }
                else
                {
                    m = reNumero.Match(g);
                    if (m.Success)
                    {
                        foreach (RocolaOsSalida s in l)
                            if (s.Tarjeta.ToString(CultureInfo.InvariantCulture) == m.Groups[1].Value && s.Dispositivo.ToString(CultureInfo.InvariantCulture) == m.Groups[2].Value)
                            { Eleccion e = de(s); e.Porque = "la guardada (" + g + ")"; return e; }
                        aviso = "La salida guardada (" + g + ") no está";
                    }
                }
            }
            Eleccion r = null;
            foreach (RocolaOsSalida s in l) if (s.Usb && !s.Hdmi) { r = de(s); r.Porque = "automática: la USB"; break; }
            if (r == null) foreach (RocolaOsSalida s in l) if (!s.Hdmi) { r = de(s); r.Porque = "automática: la primera que no es HDMI"; break; }
            if (r == null) { r = de(l[0]); r.Porque = "la única que hay (HDMI)"; }
            if (aviso.Length > 0) r.Aviso = aviso + ": se usa " + (r.Nombre.Length > 0 ? r.Nombre : r.Pcm) + " (" + r.Pcm + ").";
            return r;
        }
        // (30-11-2026, rendimiento) LA REVISION FUERA DEL HILO DEL MOTOR. Cada 2 s listar /proc/asound (archivos, Regex, cadenas) y hasta abrir una
        // tarjeta de prueba no se hace en el hilo que le da el sonido a la tarjeta: lo hace este hilo de fondo (la prioridad mas baja) y deja el
        // resultado en cambioPedido («hay que cambiar a la de ahora, por este motivo»). El motor, que sigue siendo el UNICO que abre y cierra su
        // tarjeta, solo mira ese campo en su bucle y hace el cierre con fundido como antes. El pedido lleva la generacion de la tarjeta con la que se
        // decidio (Cierra la sube): si entre tanto el motor ya la cerro o la cambio por su cuenta, el pedido viejo se tira.
        private sealed class PedidoCambio { internal int Generacion; internal string Motivo; }
        private static volatile PedidoCambio cambioPedido;
        private static volatile int generacion;
        private static void Revisa()
        {
            while (!parar)
            {
                pararSenal.Wait(2000);   // (la 55, DW) antes 20 esperas de 100 ms (10 despertares por segundo): ahora una de 2 s que Para corta al momento
                if (parar) break;
                try
                {
                    if (SoltadaParaVideo || !Abierta || cambioPedido != null) continue;
                    int gen = generacion;
                    long ahora = Environment.TickCount64;
                    string motivo = null;
                    if (Aviso.Length > 0 && PcmFijo == null && VolvioLaDeseada()) { RocolaOs.Apunta(NombreFuncion, "volvio la tarjeta guardada: se cambia a ella"); motivo = "volvio la guardada"; }
                    // en automatico (sin Aviso) tambien: una USB que aparece o vuelve se retoma; y la elegida que no abrio, con un respaldo de otra tarjeta, se reintenta
                    else if (PcmFijo == null && Aviso.Length == 0 && RevisaCambioDeTarjeta(ahora)) motivo = "cambia la automatica";
                    else if (PcmFijo == null && Respaldo.Length > 0 && ahora - ultimoReintentoElegida >= 5000) { ultimoReintentoElegida = ahora; if (ReintentaLaElegida()) motivo = "vuelve la elegida"; }
                    if (motivo != null) cambioPedido = new PedidoCambio { Generacion = gen, Motivo = motivo };
                }
                catch (Exception ex) { RocolaOs.Falla(NombreFuncion, "la revision de la tarjeta", ex); }
            }
        }
        // ¿Ya esta la que se quiere (la guardada que faltaba, o la USB en la automatica) y no es la que suena?
        private static bool VolvioLaDeseada()
        {
            Eleccion e = Elige();
            return e != null && e.Aviso.Length == 0 && e.Pcm != PcmNombre;
        }

        // (30-11-2026, revision) EN AUTOMATICO (sin tarjeta guardada, sin respaldo) una USB que aparece o vuelve se retoma: la que tocaria ahora
        // (por su NOMBRE, no su numero) tiene que verse igual en dos miradas seguidas (cada 2 s) y no mas de un cambio cada 10 s.
        private static string candidatoVisto = "";
        private static long ultimoCambioAuto = long.MinValue / 2, ultimoReintentoElegida = long.MinValue / 2;
        private static string ClaveDeCard(Eleccion e) { return (e.Id.Length > 0 ? e.Id : e.Pcm) + "," + e.Dispositivo.ToString(CultureInfo.InvariantCulture); }
        private static bool RevisaCambioDeTarjeta(long ahora)
        {
            if (Respaldo.Length > 0 || RocolaOs.SalidaGuardadaCruda() != null) { candidatoVisto = ""; return false; }
            Eleccion e = Elige();
            if (e == null) { candidatoVisto = ""; return false; }
            string abierta = (TarjetaId.Length > 0 ? TarjetaId : PcmNombre) + "," + Dispositivo.ToString(CultureInfo.InvariantCulture);
            string k = ClaveDeCard(e);
            if (k == abierta) { candidatoVisto = ""; return false; }
            if (candidatoVisto != k) { candidatoVisto = k; return false; }   // (la primera mirada: se espera a la segunda)
            if (ahora - ultimoCambioAuto < 10000) return false;
            ultimoCambioAuto = ahora; candidatoVisto = "";
            RocolaOs.Apunta(NombreFuncion, "automatica: ahora toca " + (e.Nombre.Length > 0 ? e.Nombre : e.Pcm) + " (" + e.Pcm + "; " + e.Porque + ") y suena " + PcmNombre + ": se cambia a ella");
            return true;   // (30-11-2026, rendimiento) el cierre con fundido lo hace el motor (Revisa pide el cambio en cambioPedido)
        }
        // La tarjeta de «pcmN» (hw:CARD=id,DEV=n, hw:N,M, plughw:...) es la misma que la elegida
        private static bool MismaTarjeta(string pcmN, Eleccion e)
        {
            if (string.IsNullOrEmpty(pcmN) || e == null) return false;
            Match m = reNombre.Match(pcmN);
            if (m.Success) return e.Id.Length > 0 && m.Groups[1].Value == e.Id && m.Groups[2].Value == e.Dispositivo.ToString(CultureInfo.InvariantCulture);
            m = reNumero.Match(pcmN);
            return m.Success && m.Groups[1].Value == e.Tarjeta.ToString(CultureInfo.InvariantCulture) && m.Groups[2].Value == e.Dispositivo.ToString(CultureInfo.InvariantCulture);
        }
        // (30-11-2026, revision) suena un RESPALDO de otra tarjeta (la del lanzador o default que cayo en otra): cada 5 s se prueba abrir la
        // elegida SIN cerrar el respaldo; si abre, se cierra la prueba y el respaldo (con fundido) y el bucle la abre de verdad; si no, se cierra
        // la prueba y todo sigue igual. Si el respaldo es la MISMA tarjeta por plughw, suena igual: nada.
        private static bool ReintentaLaElegida()
        {
            Eleccion e = Elige();
            if (e == null || MismaTarjeta(PcmNombre, e)) return false;
            int periodo = Math.Max(64, Tasa * PeriodoMs / 1000), bufer = Math.Max(periodo * 3, Tasa * BuferMs / 1000);
            int err; string paso;
            SalidaNuevaPcm p = SalidaNuevaPcm.Abre(e.Pcm, false, Formatos, Tasa, Canales, periodo, bufer, false, out err, out paso);
            if (p == null) return false;
            try { p.Dispose(); } catch { }
            RocolaOs.Apunta(NombreFuncion, "la elegida " + e.Pcm + " ya abre: se deja el respaldo (" + PcmNombre + ") y se pasa a ella");
            return true;   // (30-11-2026, rendimiento) el cierre con fundido lo hace el motor
        }

        // ================================================================== ABRIR
        private static readonly int[] Formatos = { SalidaNuevaPcm.S32_LE, SalidaNuevaPcm.S24_3LE, SalidaNuevaPcm.S16_LE };
        private static string avisoApuntado = "";
        private static readonly HashSet<string> mezcladorPuesto = new HashSet<string>();
        // (28-11-2026, «La cadena vieja borrada», CADENA_NUEVA.md) LA SALIDA SE RESPALDA SOLA: ya no se rinde al camino de XP. Si la elegida no abre
        // por hw: (no acepta 44,1 kHz ni ninguno de los tres formatos, o no esta), se prueba en este orden: la misma por plughw: (ALSA convierte),
        // la del lanzador (ROCOLA_ALSA: el plughw de rocola-tarjeta; en las pruebas, la tarjeta con reloj o «null») y «default»; siempre con este
        // motor, su sinc, su volumen y su proteccion. Lo que abra por un respaldo se dice en la bitacora y en la hoja (Respaldo). Si nada abre, se
        // espera y se vuelve a intentar (como XP con el aparato que falla), sin ningun camino viejo.
        internal static string Respaldo = "";
        private static string respaldoApuntado = "";
        private static bool AbreLaTarjeta(bool primera)
        {
            Eleccion e = null;
            List<KeyValuePair<string, string>> candidatas = new List<KeyValuePair<string, string>>();
            Action<string, string> pon = delegate (string pcmN, string porque)
            {
                if (string.IsNullOrEmpty(pcmN)) return;
                foreach (KeyValuePair<string, string> c in candidatas) if (c.Key == pcmN) return;
                candidatas.Add(new KeyValuePair<string, string>(pcmN, porque));
            };
            if (PcmFijo != null) { pon(PcmFijo, ""); pon("plug:" + PcmFijo, "respaldo: por plug (ALSA convierte)"); }
            else
            {
                e = Elige();
                if (e != null)
                {
                    Aviso = e.Aviso;
                    if (Aviso != avisoApuntado) { avisoApuntado = Aviso; if (Aviso.Length > 0) RocolaOs.Apunta(NombreFuncion, "AVISO: " + Aviso); }
                    pon(e.Pcm, "");
                    pon(e.ClaveNombre, "respaldo: la misma por plughw (ALSA convierte)");
                }
                string alsa = null; try { alsa = Environment.GetEnvironmentVariable("ROCOLA_ALSA"); } catch { }
                pon(alsa, "respaldo: la del lanzador (ROCOLA_ALSA)");
                pon("default", "respaldo: la de fabrica de ALSA (default)");
            }
            int periodo = Math.Max(64, Tasa * PeriodoMs / 1000), bufer = Math.Max(periodo * 3, Tasa * BuferMs / 1000);
            SalidaNuevaPcm p = null;
            string nombre = null, porQue = "", primerMotivo = null;
            for (int k = 0; k < candidatas.Count && p == null; k++)
            {
                int err = 0; string paso = "";
                string n = candidatas[k].Key;
                for (int i = 0; i < (k == 0 ? 15 : 1); i++)
                {
                    p = SalidaNuevaPcm.Abre(n, false, Formatos, Tasa, Canales, periodo, bufer, k > 0, out err, out paso);   // (los respaldos, con el remuestreo de ALSA: por plug convierte)
                    if (p != null || err != -SalidaNuevaPcm.EBUSY) break;
                    System.Threading.Thread.Sleep(100);   // (otro la suelta: mpv de un video que acaba, speaker-test)
                }
                if (p != null) { nombre = n; porQue = candidatas[k].Value; break; }
                string m = n + ": " + (err == int.MinValue ? "no esta ALSA (libasound.so.2)" : SalidaNuevaPcm.Texto(err)) + " en " + paso;
                if (primerMotivo == null) primerMotivo = (e == null && PcmFijo == null ? "Linux no ve ninguna tarjeta de sonido; " : "") + m;
            }
            if (p == null)
            {
                Motivo = primerMotivo ?? "Linux no ve ninguna tarjeta de sonido";
                if (primera) RocolaOs.Apunta(NombreFuncion, "aun no abre ninguna salida (" + Motivo + "): se vuelve a intentar cada segundo");
                Caida = true;
                return false;
            }
            Respaldo = porQue.Length > 0 ? porQue + " (" + nombre + "; " + (primerMotivo != null ? "la elegida no abrio: " + primerMotivo : "Linux no ve ninguna tarjeta de sonido") + ")" : "";
            if (Respaldo != respaldoApuntado) { respaldoApuntado = Respaldo; if (Respaldo.Length > 0) RocolaOs.Apunta(NombreFuncion, "RESPALDO: " + Respaldo); }
            if (porQue.Length > 0 && e != null && nombre != e.ClaveNombre) e = null;   // (lo del lanzador o default: no se sabe de que tarjeta es)
            pcm = p;
            SinRelojAbierto = SinReloj(nombre);   // (30-11-2026, revision) AlRitmo solo frena una salida sin reloj
            PcmNombre = nombre; FormatoAbierto = p.Formato; TasaAbierta = p.Tasa; PeriodoAbierto = p.Periodo; BuferAbierto = p.Bufer;
            if (e != null) { TarjetaNumero = e.Tarjeta; Dispositivo = e.Dispositivo; TarjetaId = e.Id; TarjetaNombre = e.Nombre; TarjetaUsb = e.Usb; }
            else
            {
                TarjetaNumero = TarjetaFija; Dispositivo = 0; TarjetaId = nombre; TarjetaNombre = nombre; TarjetaUsb = false;
                if (TarjetaFija >= 0) foreach (RocolaOsSalida s in RocolaOs.SalidasDeSonido()) if (s.Tarjeta == TarjetaFija && s.Usb) TarjetaUsb = true;   // (pruebas: la USB que dice su numero)
            }
            cerosQuedan = Tasa;   // 1 s de ceros antes de la musica (P11 del 28-11-2026: el convertidor en frio tarda en asentarse; antes 0,5 s)
            RocolaOsRetardoCanal.Vacia();   // (la 59, sonido-2) la tecnica 9: sin lo que guardo de antes de cerrar (apagada, no hace nada)
            if (mezcla.Length < periodo * 2) mezcla = new float[periodo * 2];
            Aperturas++;
            Abierta = true; Caida = false; Motivo = "";
            RocolaOs.Apunta(NombreFuncion, "abierta " + nombre + (e != null ? " (" + e.Nombre + "; " + e.Porque + ")" : "") + ": " + SalidaNuevaPcm.NombreFormato(p.Formato)
                + " (" + SalidaNuevaPcm.BitsUtiles(p.Formato) + " bits) a " + p.Tasa + " Hz, bufer " + p.Bufer + " cuadros (" + (p.Bufer * 1000 / Tasa) + " ms), periodo " + p.Periodo
                + "; apertura " + Aperturas);
            int t = TarjetaNumero; string clave = PcmNombre;
            if (t >= 0) lock (mezcladorPuesto) if (mezcladorPuesto.Add(clave)) RocolaOs.Hilo("salida-nueva-mezclador", delegate { PonMezclador(t, TarjetaUsb); });
            return true;
        }

        // EL CONTROL DE VOLUMEN DE LA TARJETA, UNA VEZ AL 100 % (0 dB) Y SIN SILENCIO (en su hilo; por amixer). En una USB, los de volumen de
        // reproduccion que tenga (no los de captura ni microfono); en las demas, los de salida de siempre (los del lanzador).
        private static readonly string[] SalidasDeSiempre = { "Master", "PCM", "Speaker", "Headphone", "Front", "Line Out", "Surround", "Center", "LFE", "Side" };
        private static void PonMezclador(int tarjeta, bool usb)
        {
            ControlHw = PonMezcladorTexto(tarjeta, usb);
            RocolaOs.Apunta(NombreFuncion, "control de volumen de la tarjeta " + tarjeta.ToString(CultureInfo.InvariantCulture) + ": " + ControlHw);
        }
        // lo que pone y lo que dice (tambien para --prueba-salida-nueva control). (La 59, ERRORES-59 punto 20) «no se pudo preguntar» solo si amixer
        // de verdad fallo (no arranco, no acabo o salio con error); si salio bien y sin ningun control, la tarjeta no tiene ninguno (el SMSL del bar)
        internal static string PonMezcladorTexto(int tarjeta, bool usb)
        {
            string t = tarjeta.ToString(CultureInfo.InvariantCulture);
            int codigo;
            string lista = AmixerConCodigo("-c " + t + " scontents", out codigo);
            bool pregunto = lista != null && codigo == 0;
            if (lista == null) lista = "";
            List<string> puestos = new List<string>();
            string nombre = null, idx = "0";
            foreach (string l0 in lista.Split('\n'))
            {
                string l = l0.TrimEnd();
                Match m = Regex.Match(l, @"^Simple mixer control '([^']*)',([0-9]+)");
                if (m.Success) { nombre = m.Groups[1].Value; idx = m.Groups[2].Value; continue; }
                if (nombre == null || !l.TrimStart().StartsWith("Capabilities:", StringComparison.Ordinal)) continue;
                bool volumen = Regex.IsMatch(l, @"\bpvolume\b") || Regex.IsMatch(l, @"\bvolume\b");
                string n = nombre; nombre = null;
                if (!volumen) continue;
                bool vale = usb ? !Regex.IsMatch(n, "Capture|Mic|Input|Boost|Line In|Loopback|Monitor", RegexOptions.IgnoreCase) : Array.IndexOf(SalidasDeSiempre, n) >= 0;
                if (!vale) continue;
                Amixer("-c " + t + " -q sset '" + n.Replace("'", "") + "'," + idx + " 100% unmute");
                puestos.Add(n);
            }
            return puestos.Count > 0 ? string.Join(", ", puestos) + " (al 100 %, una vez)" : (pregunto || lista.Length > 0 ? "ninguno (la tarjeta no tiene control de volumen)" : "no se pudo preguntar (amixer)");
        }
        internal static string Amixer(string args) { int codigo; return AmixerConCodigo(args, out codigo); }
        // lo que escribio amixer (null si no arranco o no acabo en 3 s) y con que salio (-1 si no se sabe)
        internal static string AmixerConCodigo(string args, out int codigo)
        {
            codigo = -1;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("/bin/sh", "-c \"amixer " + args.Replace("\"", "") + "\"") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
                using (Process p = Process.Start(psi))
                {
                    System.Threading.Tasks.Task<string> lee = p.StandardOutput.ReadToEndAsync();
                    p.StandardError.ReadToEndAsync();
                    if (!p.WaitForExit(3000)) { try { p.Kill(true); } catch { } return null; }
                    if (!lee.Wait(1000)) return null;
                    try { codigo = p.ExitCode; } catch { }
                    return lee.Result;
                }
            }
            catch { return null; }
        }
    }
}
