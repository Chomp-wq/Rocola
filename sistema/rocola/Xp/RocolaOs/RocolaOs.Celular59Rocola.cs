// ROCOLA OS (la 59, el celular nuevo; contrato enc59/API.md): LA ROCOLA DESDE EL CELULAR. Clave `celular_nuevo`; todo esto es solo del dueno.
//   ESTADO «c59»    volumen, silencio (y quien lo puso), avisos con su boton, el ultimo respaldo, la version, «Lo nuevo» y cuantos cambios hay.
//   apagar-que, apagar (el MISMO guion del boton de encendido: borra creditos y fila), reiniciar (el camino de «Reiniciar ahora»: conserva todo).
//   revisa?que=nosuena|spotify|semal|lenta y pitido; enterado?id=; visto y nuevo.
// Cambios y los numeros de la noche van en RocolaOs.Celular59Cambios.cs y RocolaOs.Celular59Noche.cs.
// Pruebas: ROCOLA_APAGA_GUION (un guion fingido en vez del boton) y ROCOLA_REINICIA_PRUEBA (un archivo donde se apunta en vez de reiniciar).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraC59Rocola()
        {
            RocolaOsC59.Estados.Add((f, b, enc) => { if (!enc) f.C59RocolaEstado(b); });
            RocolaOsC59.Latidos.Add(f => f.C59RocolaLate());
            RocolaOsC59.Lee("apagar-que", false, (f, p) => f.C59ApagarQue(p));
            RocolaOsC59.Orden("apagar", false, (f, p) => f.C59Apagar(p));
            RocolaOsC59.Orden("reiniciar", false, (f, p) => f.C59Reiniciar(p));
            RocolaOsC59.Lee("revisa", false, (f, p) => f.C59Revisa(p));
            RocolaOsC59.Orden("pitido", false, (f, p) => f.C59Pitido(p));
            RocolaOsC59.Orden("enterado", false, (f, p) => f.C59Enterado(p));
            RocolaOsC59.Orden("visto", false, (f, p) => f.C59Visto(p));
            RocolaOsC59.Lee("nuevo", false, (f, p) => f.C59Nuevo(p));
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = "celular_nuevo_cierre",
                Que = "apunta si la rocola se cerro bien (para el aviso «se reinicio sola» del celular)",
                DeFabrica = true,
                AlCerrar = (f, razon) => { if (RocolaOsC59.Activa) C59MarcaAbierta(false); },
            });
        }

        // ---------------------------------------------------------------- archivos chicos de datos (se escriben aparte del hilo de la pantalla)
        private static readonly object c59Disco_ = new object();
        internal static string C59Ruta(string nombre) { return RocolaOs.Datos(nombre); }
        internal static string[] C59Lee(string nombre)
        {
            try { string r = C59Ruta(nombre); if (File.Exists(r)) return File.ReadAllLines(r); } catch { }
            return new string[0];
        }
        // (la 65, K-1) antes de escribir una lista que no se habia podido leer: true si ya se puede
        private static bool C59Pisa(RocolaOsNoPisa l, string nombre) { return l.Aparta(C59Ruta(nombre)); }
        // (los hilos de fondo no salen en el orden en que se piden: se escribe siempre lo ULTIMO pedido de cada archivo, nunca uno viejo encima)
        private static readonly Dictionary<string, string> c59Pendiente = new Dictionary<string, string>(StringComparer.Ordinal);
        internal static void C59Escribe(string nombre, string texto)
        {
            string ruta = C59Ruta(nombre);
            lock (c59Pendiente) c59Pendiente[ruta] = texto;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                lock (c59Disco_)
                {
                    string t; lock (c59Pendiente) { if (!c59Pendiente.TryGetValue(ruta, out t)) return; c59Pendiente.Remove(ruta); }
                    try { RocolaOsTelefonoIdeas.EscribeAtomico(ruta, t); } catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "guardar " + nombre, ex); }
                }
            });
        }

        // ---------------------------------------------------------------- fechas en palabras
        private static readonly string[] C59Meses = { "enero", "febrero", "marzo", "abril", "mayo", "junio", "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre" };
        private static readonly string[] C59Dias = { "Domingo", "Lunes", "Martes", "Miércoles", "Jueves", "Viernes", "Sábado" };
        internal static string C59Hora(DateTime t)
        {
            int h = t.Hour % 12; if (h == 0) h = 12;
            return h.ToString(CultureInfo.InvariantCulture) + ":" + t.Minute.ToString("00", CultureInfo.InvariantCulture) + (t.Hour < 12 ? " AM" : " PM");
        }
        internal static string C59Cuando(DateTime t, DateTime ahora)
        {
            int d = (ahora.Date - t.Date).Days;
            return (d == 0 ? "Hoy " : d == 1 ? "Ayer " : t.Day + " " + C59Meses[t.Month - 1].Substring(0, 3) + " ") + C59Hora(t);
        }
        internal static string C59Hace(DateTime t, DateTime ahora)
        {
            int d = (ahora.Date - t.Date).Days;
            return d <= 0 ? "Hoy" : d == 1 ? "Ayer" : "Hace " + d + " días";
        }

        // ---------------------------------------------------------------- el estado
        private void C59RocolaEstado(StringBuilder b)
        {
            b.Append("\"volumen\":").Append(TelPorcentaje(SalidaNueva.VolumenDb)).Append(",\"silencio\":{\"on\":").Append(SalidaNueva.Mudo ? 1 : 0)
                .Append(",\"texto\":").Append(RocolaOsTelefonoServidor.Q(SalidaNueva.Mudo ? c59SilencioTexto : "")).Append("},\"avisos\":[");
            List<C59Aviso> l = C59Avisos();
            for (int i = 0; i < l.Count; i++)
            {
                C59Aviso a = l[i];
                b.Append(i > 0 ? "," : "").Append("{\"id\":").Append(RocolaOsTelefonoServidor.Q(a.Id)).Append(",\"tono\":\"").Append(a.Tono).Append("\",\"texto\":").Append(C59Q(a.Texto))
                    .Append(",\"mas\":").Append(C59Q(a.Mas));
                if (a.Boton != null) b.Append(",\"boton\":").Append(C59Q(a.Boton)).Append(",\"ruta\":").Append(RocolaOsTelefonoServidor.Q(a.Ruta));
                b.Append('}');
            }
            DateTime resp;
            b.Append("],\"respaldo\":").Append(C59Q(C59Respaldo(out resp) ? C59Hace(resp, DateTime.Now) : "Nunca")).Append(",\"version\":59,\"nuevo\":").Append(C59VistoNuevo() ? 0 : 1)
                .Append(",\"cambios\":").Append(C59CambiosCuantos()).Append(',');
        }

        // ---------------------------------------------------------------- lo que pasa cada segundo
        private bool c59Arrancado, c59MudoAntes;
        private string c59SilencioTexto = "", c59SilencioCausa;
        private long c59SilencioCausaMs, c59PitidoHasta;
        internal void C59CausaSilencio(string causa) { c59SilencioCausa = causa; c59SilencioCausaMs = Environment.TickCount64; }
        private void C59RocolaLate()
        {
            if (!c59Arrancado) { c59Arrancado = true; C59AlEmpezar(); C59VistosLee(); }
            bool mudo = SalidaNueva.Mudo;
            if (mudo && !c59MudoAntes)
            {
                bool sabe = c59SilencioCausa != null && Environment.TickCount64 - c59SilencioCausaMs < 4000;
                c59SilencioTexto = (sabe ? c59SilencioCausa : "Se puso en la rocola") + " a las " + C59Hora(DateTime.Now);
            }
            c59MudoAntes = mudo;
            // el «Enterado» del aviso «La rocola está en silencio» es de ESE silencio: al quitarlo se olvida. Antes, otro silencio en las 12 horas siguientes no avisaba
            if (!mudo && c59Enterados != null && c59Enterados.Remove("silencio")) C59VistosGuarda();
            if (c59PitidoHasta != 0 && Environment.TickCount64 >= c59PitidoHasta) { c59PitidoHasta = 0; ParaPruebaBocinas(); }
            C59ParejasLate();
        }

        // ---------------------------------------------------------------- se cerro bien la vez pasada?
        private const string C59Abierta = "rocola_c59_abierta.txt";
        private string c59CaidaTexto; private DateTime c59CaidaCuando; private long c59CaidaMs;
        private static string C59Arranque() { try { return File.ReadAllText("/proc/sys/kernel/random/boot_id").Trim(); } catch { return "?"; } }
        private static void C59MarcaAbierta(bool abierta)
        {
            try
            {
                lock (c59Disco_) RocolaOsTelefonoIdeas.EscribeAtomico(C59Ruta(C59Abierta), (abierta ? "abierta " : "cerrada ") + C59Arranque() + " " + DateTime.Now.Ticks.ToString(CultureInfo.InvariantCulture) + "\n");
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "apuntar que la rocola abrio o cerro", ex); }
        }
        private void C59AlEmpezar()
        {
            try
            {
                string[] l = C59Lee(C59Abierta);
                if (l.Length > 0)
                {
                    string[] c = l[0].Split(' ');
                    if (c.Length >= 3 && c[0] == "abierta")
                    {
                        c59CaidaCuando = DateTime.Now; c59CaidaMs = Environment.TickCount64;
                        c59CaidaTexto = c[1] == C59Arranque() ? "La rocola se cerró sola y se volvió a abrir" : "La rocola se reinició sola o se fue la luz";
                    }
                }
            }
            catch { }
            ThreadPool.QueueUserWorkItem(_ => C59MarcaAbierta(true));
        }

        // ---------------------------------------------------------------- los avisos
        private sealed class C59Aviso { internal string Id, Tono = "ojo", Texto, Mas = "", Boton, Ruta; }
        private const string C59Vistos = "rocola_c59_vistos.txt";
        private Dictionary<string, long> c59Enterados; private bool c59NuevoVisto;
        private void C59VistosLee()
        {
            if (c59Enterados != null) return;
            c59Enterados = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (string l in C59Lee(C59Vistos))
            {
                if (l == "nuevo63") { c59NuevoVisto = true; continue; }
                int i = l.IndexOf('|'); long t;
                if (i > 0 && long.TryParse(l.Substring(i + 1), NumberStyles.None, CultureInfo.InvariantCulture, out t)) c59Enterados[l.Substring(0, i)] = t;
            }
        }
        private void C59VistosGuarda()
        {
            StringBuilder s = new StringBuilder(c59NuevoVisto ? "nuevo63\n" : "");
            foreach (KeyValuePair<string, long> e in c59Enterados) if (Math.Abs(DateTime.Now.Ticks - e.Value) < TimeSpan.FromHours(12).Ticks) s.Append(e.Key).Append('|').Append(e.Value.ToString(CultureInfo.InvariantCulture)).Append('\n');
            C59Escribe(C59Vistos, s.ToString());
        }
        private bool C59VistoNuevo() { C59VistosLee(); return c59NuevoVisto; }
        private bool C59Oculto(string id) { C59VistosLee(); long t; return c59Enterados.TryGetValue(id, out t) && Math.Abs(DateTime.Now.Ticks - t) < TimeSpan.FromHours(12).Ticks; }   // (la 65: Abs) un «Enterado» con la hora adelantada, ya corregida, escondia ese aviso hasta esa fecha
        private long c59VigMs = long.MinValue / 2; private C59Aviso c59VigAviso; private bool c59SinMusica;
        // lo que dejan en /run el lanzador y el arranque (se mira cada 5 s)
        private void C59MiraRun(DateTime ahora)
        {
            if (Environment.TickCount64 - c59VigMs < 5000) return;
            c59VigMs = Environment.TickCount64; c59VigAviso = null; c59SinMusica = false;
            try
            {
                c59SinMusica = File.Exists(RocolaOs.Run("rocola-sin-musica"));
                string ruta = RocolaOs.Run("rocola-vigilante.txt");
                if (!File.Exists(ruta)) return;
                foreach (string l in File.ReadAllLines(ruta))
                {
                    if (!l.StartsWith("ultima=", StringComparison.Ordinal) || l.IndexOf("cuelgue", StringComparison.Ordinal) < 0 || l.Length < 23) continue;
                    DateTime t;
                    if (DateTime.TryParseExact(l.Substring(7, 16), "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out t) && Math.Abs((ahora - t).TotalHours) < 12)
                        c59VigAviso = new C59Aviso { Id = "cuelgue-" + t.ToString("MMddHHmm", CultureInfo.InvariantCulture), Texto = "Se congeló y se volvió a abrir sola a las " + C59Hora(t), Mas = "No hace falta hacer nada. Si pasa seguido, manda la bitácora." };
                }
            }
            catch { }
        }
        private List<C59Aviso> C59Avisos()
        {
            List<C59Aviso> r = new List<C59Aviso>();
            try
            {
                DateTime ahora = DateTime.Now;
                bool reabrir = UnicaReabrirNoSePuede() == null;
                if (SalidaNueva.Mudo) r.Add(new C59Aviso { Id = "silencio", Tono = "mal", Texto = "La rocola está en silencio", Mas = c59SilencioTexto, Boton = "Quitar el silencio", Ruta = "api/mudo?on=0" });
                List<string[]> av = new List<string[]>(); IdeasAvisos(av);
                foreach (string[] a in av)
                {
                    C59Aviso x = new C59Aviso { Id = a[0], Tono = a[0] == "sonido" || a[0] == "disco" || a[0] == "disco-errores" ? "mal" : "ojo", Texto = a[1], Mas = (a[2] + " " + a[3]).Trim() };
                    if (reabrir && (a[0] == "sonido" || a[0] == "cortes" || a[0] == "memoria" || a[0] == "spotify")) { x.Boton = "Reabrir ahora"; x.Ruta = "api/reabrir"; }
                    r.Add(x);
                }
                C59MiraRun(ahora);
                if (c59VigAviso != null) r.Add(c59VigAviso);
                if (c59SinMusica) r.Add(new C59Aviso { Id = "sin-musica", Tono = "mal", Texto = "La rocola no encontró la carpeta de música", Mas = "Apaga y prende la rocola; si sigue igual, revisa el disco." });
                if (c59CaidaTexto != null && Environment.TickCount64 - c59CaidaMs < 12 * 3600000L)   // (la 65: por el reloj que no se corrige; con la hora adelantada al abrir y luego corregida, el aviso duraba todo ese adelanto y decia otra hora)
                    r.Add(new C59Aviso { Id = "caida-" + c59CaidaCuando.ToString("MMddHHmm", CultureInfo.InvariantCulture), Texto = c59CaidaTexto + " a las " + C59Hora(ahora.AddMilliseconds(c59CaidaMs - Environment.TickCount64)), Mas = "No hace falta hacer nada. Si pasa seguido, manda la bitácora." });
                r.RemoveAll(a => C59Oculto(a.Id));
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "los avisos del celular nuevo", ex); }
            return r;
        }
        private string C59Enterado(RocolaOsC59Pide p)
        {
            string id = p.Dato("id");
            if (id.Length == 0 || id.Length > 60 || id.IndexOf('|') >= 0 || id.IndexOf('\n') >= 0) return p.No(400, "Falta qué aviso.");
            C59VistosLee();
            if (c59Enterados.Count > 50) c59Enterados.Clear();
            c59Enterados[id] = DateTime.Now.Ticks; C59VistosGuarda();
            return "\"ok\":1," + RocolaOsTelefonoCuerpo();
        }
        private string C59Visto(RocolaOsC59Pide p)
        {
            C59VistosLee(); c59NuevoVisto = true; C59VistosGuarda();
            return "\"ok\":1," + RocolaOsTelefonoCuerpo();
        }
        private static readonly string[] C59Lineas =   // (las de esta version; al cambiarlas se cambia tambien «nuevo63», para que el aviso vuelva a salir)
        {
            "Toca lo que suena —la barra de abajo o la portada— y se abre el reproductor: la fila, la letra y poner más.",
            "Al arrastrar una canción, las demás se hacen a un lado y ves dónde va a caer.",
            "En el modo fiesta ya puedes pausar y seguir.",
        };
        private string C59Nuevo(RocolaOsC59Pide p)
        {
            StringBuilder s = new StringBuilder("\"renglones\":[");
            for (int i = 0; i < C59Lineas.Length; i++) s.Append(i > 0 ? "," : "").Append(C59Q(C59Lineas[i]));
            return s.Append(']').ToString();
        }

        // ---------------------------------------------------------------- el ultimo respaldo (lo apunta el respaldo a la memoria USB al acabar bien)
        private const string C59RespaldoArchivo = "rocola_c59_respaldo.txt";
        private static long c59RespaldoTicks = -1;
        internal static void C59RespaldoHecho(DateTime t)
        {
            if (!RocolaOsC59.Activa) return;
            Interlocked.Exchange(ref c59RespaldoTicks, t.Ticks);
            C59Escribe(C59RespaldoArchivo, t.Ticks.ToString(CultureInfo.InvariantCulture) + "\n");
        }
        private static bool C59Respaldo(out DateTime t)
        {
            long v = Interlocked.Read(ref c59RespaldoTicks);
            if (v < 0)
            {
                string[] l = C59Lee(C59RespaldoArchivo); long x;
                v = l.Length > 0 && long.TryParse(l[0], NumberStyles.None, CultureInfo.InvariantCulture, out x) && x <= DateTime.MaxValue.Ticks ? x : 0;
                Interlocked.Exchange(ref c59RespaldoTicks, v);
            }
            t = new DateTime(v);
            return v > 0;
        }

        // ================================================================== apagar y reiniciar
        private string C59ApagarQue(RocolaOsC59Pide p)
        {
            return "\"suena\":" + C59Q(nowPlaying != null ? TfTitulo(nowPlaying) : "") + ",\"fila\":" + TelN(queue.Count) + ",\"creditos\":" + TelN(credits);
        }
        private const string C59Boton = "/etc/acpi/PWRF/00000080";   // el guion del boton de encendido del sistema
        private string C59Apagar(RocolaOsC59Pide p)
        {
            string guion = Environment.GetEnvironmentVariable("ROCOLA_APAGA_GUION");
            if (string.IsNullOrEmpty(guion))
            {
                guion = C59Boton;
                if (!RocolaOsActualizaMadrugada.ConLanzador || !File.Exists(guion)) return p.No(409, "Aquí no se puede apagar desde el teléfono.");
            }
            if (RocolaOsActualiza.Ocupado) return p.No(409, "La rocola está instalando un sistema nuevo. Espera a que termine.");
            string nombre = p.Nombre;
            p.Despues = () =>
            {
                try
                {
                    RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + nombre + "» apaga la rocola (como el boton de encendido: se borran creditos y fila)");
                    ProcessStartInfo psi = new ProcessStartInfo("/bin/sh") { UseShellExecute = false };
                    psi.ArgumentList.Add("-c");
                    psi.ArgumentList.Add("if command -v setsid >/dev/null 2>&1; then setsid sh \"$0\" >/dev/null 2>&1 & else sh \"$0\" >/dev/null 2>&1 & fi");   // (aparte: el guion cierra la rocola y sigue)
                    psi.ArgumentList.Add(guion);
                    psi.Environment.Remove("ROCOLA_RUN");
                    using (Process.Start(psi)) { }
                }
                catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "apagar desde el telefono", ex); }
            };
            return "\"ok\":1," + RocolaOsTelefonoCuerpo();
        }
        private string C59Reiniciar(RocolaOsC59Pide p)
        {
            string falso = Environment.GetEnvironmentVariable("ROCOLA_REINICIA_PRUEBA");
            if (string.IsNullOrEmpty(falso))
            {
                string no = UnicaReabrirNoSePuede();
                if (no != null) return p.No(409, no);
            }
            if (RocolaOsActualiza.Ocupado) return p.No(409, "La rocola está instalando un sistema nuevo. Espera a que termine.");
            string nombre = p.Nombre;
            p.Despues = () => RocolaOs.Encarga("telefono:reiniciar", () =>
            {
                if (!string.IsNullOrEmpty(falso)) { try { File.WriteAllText(falso, "reiniciar\n"); } catch { } return; }
                RocolaOsActualizaMadrugada.PideReinicio("pedido desde el teléfono «" + nombre + "»", "REINICIO DEL EQUIPO pedido desde el telefono «" + nombre + "»");
            });
            return "\"ok\":1," + RocolaOsTelefonoCuerpo();
        }

        // ================================================================== «Algo no anda»: cada paso mira algo que la rocola ya sabe
        private sealed class C59Pasos
        {
            internal readonly StringBuilder S = new StringBuilder(); internal int Malos;
            internal void Pon(bool ok, string texto) { if (!ok) Malos++; S.Append(S.Length > 0 ? "," : "").Append("{\"ok\":").Append(ok ? 1 : 0).Append(",\"texto\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsVida.Limpia(texto))).Append('}'); }
        }
        private static string C59Vigilante(string clave)
        {
            try
            {
                string r = RocolaOs.Run("rocola-vigilante.txt");
                if (File.Exists(r)) foreach (string l in File.ReadAllLines(r)) if (l.StartsWith(clave + "=", StringComparison.Ordinal)) return l.Substring(clave.Length + 1).Trim();
            }
            catch { }
            return "";
        }
        private void C59PasoMemoria(C59Pasos s)
        {
            string nivel, detalle;
            if (!RocolaOsTelefonoIdeas.Memoria(out nivel, out detalle)) { s.Pon(true, "La memoria: sin dato"); return; }
            bool alta = nivel == "alta" || nivel == "critica" || nivel == "borde";
            s.Pon(!alta, alta ? "La memoria está casi llena" : "La memoria está bien");
        }
        private void C59PasoCalor(C59Pasos s) { s.Pon(!RocolaOsTemperatura.Caliente, RocolaOsTemperatura.Caliente ? "El equipo está muy caliente: revisa que tenga aire" : "La temperatura está bien"); }
        private void C59PasoReaperturas(C59Pasos s)
        {
            int m, c; int.TryParse(C59Vigilante("reaperturas_por_memoria"), out m); int.TryParse(C59Vigilante("cortes_por_cuelgue"), out c);
            s.Pon(m + c == 0, m + c == 0 ? "Desde que se prendió no se ha tenido que reabrir sola" : "Desde que se prendió se reabrió sola " + (m + c) + (m + c == 1 ? " vez" : " veces"));
        }
        private string C59Revisa(RocolaOsC59Pide p)
        {
            string que = p.Dato("que"), final, boton = null, ruta = null;
            C59Pasos s = new C59Pasos();
            bool reabrir = UnicaReabrirNoSePuede() == null;
            bool tarjeta = !(SalidaNueva.Arrancada && (SalidaNueva.Caida || SalidaNueva.Rendida || !SalidaNueva.Abierta));
            switch (que)
            {
                case "nosuena":
                {
                    int vol = TelPorcentaje(SalidaNueva.VolumenDb);
                    s.Pon(!SalidaNueva.Mudo, SalidaNueva.Mudo ? "Está en silencio" : "No está en silencio");
                    s.Pon(vol >= 30, "El volumen va en " + vol + " %");
                    s.Pon(tarjeta, tarjeta ? "La tarjeta de sonido contesta" : "La tarjeta de sonido no contesta");
                    s.Pon(nowPlaying != null, nowPlaying != null ? "Está sonando «" + TfTitulo(nowPlaying) + "»" : "No está sonando ninguna canción");
                    if (RocolaOsPausaFiesta.Quiere) s.Pon(false, "La rocola está en pausa (modo fiesta)");
                    if (SalidaNueva.Mudo) { final = "Está en silencio: quítalo."; boton = "Quitar el silencio"; ruta = "api/mudo?on=0"; }
                    else if (RocolaOsPausaFiesta.Quiere) { final = "Está en pausa: ponla a seguir."; boton = "Seguir"; ruta = "api/c59/pausa?on=0"; }
                    else if (!tarjeta) { final = "La tarjeta de sonido no contesta: revisa su cable y reabre la rocola."; if (reabrir) { boton = "Reabrir ahora"; ruta = "api/reabrir"; } }
                    else if (vol < 30) final = "El volumen está muy bajo: súbelo.";
                    else
                    {
                        final = "De la rocola sí sale sonido: revisa que el amplificador esté prendido y sus cables.";
                        if (nowPlaying == null) { boton = "Probar un pitido"; ruta = "api/c59/pitido"; }
                    }
                    break;
                }
                case "spotify":
                {
                    bool encendido = RocolaOs.Encendida("spotify") && RocolaOsSpotify.Encendido;
                    bool llave = false, frena = false, sinRed = false; try { llave = RocolaOsSpotifyCatalogoApi.HayLlave; frena = RocolaOsSpotifyCatalogoApi.Frena; sinRed = RocolaOsSpotifyCatalogoApi.SinRed; } catch { }
                    RocolaOsRed.Dato red = RocolaOsRed.Estado();
                    bool hayRed = !sinRed && red.Luz != UnicaLuz.Aviso && red.Luz != UnicaLuz.Mal;
                    s.Pon(encendido, encendido ? "Spotify está encendido en la rocola" : "Spotify está apagado en la rocola");
                    s.Pon(hayRed, hayRed ? "Hay internet" : "No hay internet");
                    s.Pon(llave, llave ? "La llave de Spotify está puesta" : "Falta la llave de Spotify");
                    s.Pon(!frena, frena ? "Spotify pidió esperar un momento" : "Spotify no pide esperar");
                    bool va = encendido && llave && RocolaOsSpDisp.Disponible;
                    s.Pon(va, va ? "Spotify está disponible" : "Spotify no disponible");
                    if (!encendido) final = "Spotify está apagado: se enciende en Ajustes.";
                    else if (!hayRed) final = "Sin internet Spotify no puede: revisa el WiFi o el módem. Tu música sigue.";
                    else if (!llave) final = "Falta la llave de Spotify en la rocola.";
                    else if (!va) { final = "Spotify no contesta: espera unos minutos; si sigue, reabre la rocola."; if (reabrir) { boton = "Reabrir ahora"; ruta = "api/reabrir"; } }
                    else final = "Spotify se ve bien.";
                    break;
                }
                case "semal": case "lenta":
                {
                    C59PasoMemoria(s); C59PasoCalor(s); C59PasoReaperturas(s);
                    if (que == "semal") s.Pon(true, "La rocola sigue contestando al teléfono");
                    final = s.Malos > 0 ? "Reabrir la rocola suele arreglarlo: conserva los créditos y la fila."
                        : que == "semal" ? "Por dentro todo se ve bien. Si la pantalla sigue rara, reabre la rocola o revisa el cable del monitor." : "Por dentro todo se ve bien. Si sigue lenta, reabre la rocola.";
                    if (reabrir) { boton = "Reabrir ahora"; ruta = "api/reabrir"; }
                    break;
                }
                default: return p.No(400, "No sé revisar eso.");
            }
            string res = "\"pasos\":[" + s.S + "],\"final\":" + C59Q(final);
            return boton == null ? res : res + ",\"boton\":" + C59Q(boton) + ",\"ruta\":" + RocolaOsTelefonoServidor.Q(ruta);
        }
        private string C59Pitido(RocolaOsC59Pide p)
        {
            if (nowPlaying != null || videoOn || queue.Count > 0) return p.No(409, "Ahora hay música: la prueba es con la rocola callada.");
            if (SalidaNueva.Mudo) return p.No(409, "Está en silencio: quítalo primero.");
            string r = ProbarBocinas(PruebaModo.Ambas);
            if (!r.StartsWith("Sonando", StringComparison.Ordinal)) return p.No(409, r);
            c59PitidoHasta = Environment.TickCount64 + 3000;
            RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + p.Nombre + "»: probar un pitido (3 s por las dos bocinas)");
            return "\"ok\":1," + RocolaOsTelefonoCuerpo();
        }
    }
}
