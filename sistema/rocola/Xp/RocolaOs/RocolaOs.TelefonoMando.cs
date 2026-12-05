// ROCOLA OS (sistema-49, encargo TE, 4-12-2026): LO QUE LA PAGINA DEL TELEFONO VE Y MANDA DENTRO DEL PROGRAMA. Todo esto corre en el HILO DE LA PANTALLA (el servidor le encarga cada
// cosa con RocolaOs.Encarga y espera la respuesta): ni el volumen, ni la noche, ni el interruptor, ni los campos de Form1 se tocan desde el hilo del servidor.
//   RocolaOsTelefonoCuerpo   la FOTO del estado (lo que suena, el interruptor, el volumen, la noche, el sistema, la bitacora, el diagnostico): el latido la hace cada segundo
//   RocolaOsTelefonoMando    las ordenes: spotify, volumen, mudo, noche, noche/probar, reabrir, bitacora/preparar, diagnostico/pedir y /cancelar
// El volumen es el mismo de los botones de volumen de la rocola (SalidaNueva, de -60 a 0 dB: la pagina lo ensena de 0 a 100 %, lineal en dB); el modo noche, los MISMOS ajustes de
// Ctrl+F3 -> Sonido con sus mismos limites (noche=, «Empieza a las» de 20:00 a 1:00 en medias horas, noche_pct= de 50 a 90) y guardados igual (SaveConfigPrefs). Lo que cambia un
// telefono se apunta en la bitacora con el NOMBRE del telefono (nunca su llave). La rocola NO deja que un telefono quite telefonos ni enlace otros: eso solo desde Ctrl+F3.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        // ================================================================== la foto del estado
        private static string TelB(bool b) { return b ? "true" : "false"; }
        private static string TelN(long n) { return n.ToString(CultureInfo.InvariantCulture); }
        internal static int TelPorcentaje(int db) { return (int)Math.Round((db - SalidaNueva.VolumenMinDb) * 100.0 / (SalidaNueva.VolumenMaxDb - SalidaNueva.VolumenMinDb)); }
        internal static int TelDb(int pct) { pct = Math.Max(0, Math.Min(100, pct)); return SalidaNueva.VolumenMinDb + (int)Math.Round(pct * (SalidaNueva.VolumenMaxDb - SalidaNueva.VolumenMinDb) / 100.0); }

        internal string RocolaOsTelefonoCuerpo()
        {
            StringBuilder b = new StringBuilder(1400);
            // lo que suena
            PlayItem n = nowPlaying; string titulo = "", artista = "";
            if (n != null)
            {
                try
                {
                    if (n.IsVideo) n.TituloArtista(out titulo, out artista);
                    else if (n.Song != null) { titulo = n.Song.Title ?? ""; artista = n.Song.Artist ?? ""; }
                }
                catch { }
            }
            b.Append("\"suena\":{\"hay\":").Append(TelB(n != null)).Append(",\"titulo\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsVida.Limpia(titulo)))
                .Append(",\"artista\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsVida.Limpia(artista))).Append(",\"deLaCasa\":").Append(TelB(n != null && RocolaOsMusicaCasa.SuenaDeLaCasa)).Append("},");
            b.Append("\"cola\":").Append(TelN(queue.Count)).Append(",\"creditos\":").Append(TelN(credits)).Append(',');
            // el interruptor «Musica desde la app de Spotify»
            long desde = RocolaOsMusicaCasa.Encendida ? Math.Max(0, (Environment.TickCount64 - RocolaOsMusicaCasa.DesdeMs) / 60000) : 0;
            b.Append("\"spotify\":{\"disponible\":").Append(TelB(RocolaOs.Encendida("spotify"))).Append(",\"encendida\":").Append(TelB(RocolaOsMusicaCasa.Encendida))
                .Append(",\"quien\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsMusicaCasa.Quien)).Append(",\"minutos\":").Append(TelN(desde)).Append("},");
            // el volumen
            b.Append("\"volumen\":{\"pct\":").Append(TelN(TelPorcentaje(SalidaNueva.VolumenDb))).Append(",\"db\":").Append(TelN(SalidaNueva.VolumenDb)).Append(",\"mudo\":").Append(TelB(SalidaNueva.Mudo)).Append("},");
            // el modo noche: los ajustes de Ctrl+F3 -> Sonido
            int ini = UnicaNocheInicio();
            b.Append("\"noche\":{\"on\":").Append(TelB(nocheOn)).Append(",\"desde\":").Append(TelN(ini)).Append(",\"textoDesde\":").Append(RocolaOsTelefonoServidor.Q(UnicaHora(ini)))
                .Append(",\"pct\":").Append(TelN(nochePct)).Append(",\"min\":").Append(TelN(NochePctMin)).Append(",\"max\":").Append(TelN(NochePctMax)).Append(",\"prueba\":").Append(TelN(SegundosPruebaNoche)).Append("},");
            // el sistema (solo mirar): lo mismo que dice la seccion «Actualizaciones»
            RocolaOsActualizaEstado e = RocolaOsActualiza.Estado();
            UnicaLuz luz; bool mal; string que = UnicaActQueHace(out luz, out mal);
            string corre = UnicaActVersionCorre(e);
            string fase = RocolaOsActualiza.Fase(e);
            string resumen = fase == "al_dia" ? "Todo al día" + (corre != null ? " · sistema " + corre : "") : que;
            bool baja = RocolaOsActualiza.Descargando;
            b.Append("\"sistema\":{\"resumen\":").Append(RocolaOsTelefonoServidor.Q(resumen)).Append(",\"texto\":").Append(RocolaOsTelefonoServidor.Q(UnicaActVersiones() + " " + que))
                .Append(",\"fase\":").Append(RocolaOsTelefonoServidor.Q(fase)).Append(",\"fraccion\":").Append(baja ? RocolaOsActualiza.Fraccion(e).ToString("0.###", CultureInfo.InvariantCulture) : "-1")
                .Append(",\"detalle\":").Append(RocolaOsTelefonoServidor.Q(baja ? RocolaOsActualiza.Detalle(e) : "")).Append("},");
            // reabrir la rocola
            string noPuede = UnicaReabrirNoSePuede();
            string texto = (n != null ? "Ahora suena una canción" : "No suena nada") + (queue.Count > 0 ? " y hay " + queue.Count.ToString(CultureInfo.InvariantCulture) + " en la fila" : "")
                + ". Se conservan los créditos (" + credits.ToString(CultureInfo.InvariantCulture) + "), la fila y lo que suena.";
            b.Append("\"reabrir\":{\"posible\":").Append(TelB(noPuede == null)).Append(",\"motivo\":").Append(RocolaOsTelefonoServidor.Q(noPuede ?? "")).Append(",\"texto\":").Append(RocolaOsTelefonoServidor.Q(texto)).Append("},");
            RocolaOsTelefonoMas.Estado(b);
            b.Append(",\"version\":").Append(RocolaOsTelefonoServidor.Q(corre ?? ""));
            return b.ToString();
        }

        // ================================================================== las ordenes (en el hilo de la pantalla)
        // nombre: el telefono que la manda (para la bitacora). Devuelve null y el motivo si no se puede.
        internal string RocolaOsTelefonoOrden(string nombre, string orden, Dictionary<string, string> q, out int codigo, out string mal, out Action despues)
        {
            codigo = 200; mal = null; despues = null;
            string v;
            switch (orden)
            {
                case "api/spotify":
                {
                    bool on = q.TryGetValue("on", out v) && v == "1";
                    if (on)
                    {
                        if (!RocolaOs.Encendida("spotify")) { codigo = 409; mal = "Spotify no está activo en esta rocola."; return null; }
                        RocolaOsMusicaCasa.Enciende(nombre);
                    }
                    else RocolaOsMusicaCasa.Apaga("desde el teléfono «" + nombre + "»");
                    break;
                }
                case "api/volumen":
                {
                    int db = SalidaNueva.VolumenDb; int x;
                    if (q.TryGetValue("pct", out v) && int.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out x)) db = TelDb(x);
                    else if (q.TryGetValue("paso", out v) && int.TryParse(v, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out x)) db = TelDb(Math.Max(0, Math.Min(100, TelPorcentaje(db) + Math.Max(-20, Math.Min(20, x)))));
                    else { codigo = 400; mal = "Falta el volumen."; return null; }
                    SalidaNueva.UnicaPon(db, SalidaNueva.Mudo);
                    RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + nombre + "»: volumen " + TelPorcentaje(SalidaNueva.VolumenDb) + " % (" + SalidaNueva.VolumenDb + " dB)");
                    break;
                }
                case "api/mudo":
                {
                    bool on = q.TryGetValue("on", out v) && v == "1";
                    SalidaNueva.UnicaPon(SalidaNueva.VolumenDb, on);
                    RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + nombre + "»: silencio " + (on ? "puesto" : "quitado"));
                    break;
                }
                case "api/noche":
                {
                    int x; string cambio = "";
                    if (q.TryGetValue("on", out v)) { nocheOn = v == "1"; cambio += " noche=" + (nocheOn ? 1 : 0); }
                    if (q.TryGetValue("desde", out v) && int.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out x)) { UnicaNochePonInicio(x); cambio += " empieza a las " + UnicaHora(UnicaNocheInicio()); }
                    if (q.TryGetValue("pct", out v) && int.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out x)) { nochePct = Math.Max(NochePctMin, Math.Min(NochePctMax, x)); cambio += " noche_pct=" + nochePct; }
                    if (cambio.Length == 0) { codigo = 400; mal = "Falta lo que cambiar."; return null; }
                    UnicaAhora();
                    try { SaveConfigPrefs(); } catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "guardar el modo noche", ex); }
                    RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + nombre + "»: modo noche:" + cambio);
                    break;
                }
                case "api/noche/probar":
                    PruebaNoche();
                    RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + nombre + "»: probar el modo noche (" + (SegundosPruebaNoche > 0 ? "puesto" : "quitado") + ")");
                    break;
                case "api/reabrir":
                {
                    if (!(q.TryGetValue("confirmo", out v) && v == "1")) { codigo = 400; mal = "Falta confirmar."; return null; }
                    string no = UnicaReabrirNoSePuede();
                    if (no != null) { codigo = 409; mal = no; return null; }
                    RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + nombre + "» pide reabrir la rocola (conserva creditos, cola y lo que suena)");
                    // (la respuesta sale primero: reabrir cierra el programa)
                    despues = () => RocolaOs.Encarga("telefono:reabrir", () => RocolaOs.ReabreConservando("Reabrir la rocola desde el teléfono «" + nombre + "»"));
                    break;
                }
                case "api/bitacora/preparar":
                    if (!RocolaOsTelefonoMas.PreparaBitacora(nombre)) { codigo = 409; mal = "Ya se está preparando."; return null; }
                    break;
                case "api/diagnostico/pedir":
                    if (!RocolaOsTelefonoMas.PideDiagnostico(nombre)) { codigo = 409; mal = "Ya hay un diagnóstico pedido."; return null; }
                    break;
                case "api/diagnostico/cancelar":
                    RocolaOsTelefonoMas.CancelaDiagnostico(nombre);
                    break;
                default: codigo = 404; mal = "No existe."; return null;
            }
            return RocolaOsTelefonoCuerpo();
        }
    }

    internal static class RocolaOsTelefonoMando
    {
        // T9: como mucho ~5 ordenes por segundo por telefono (la de la noche guarda con dirsync EN EL HILO DE LA PANTALLA); leer el estado no cuenta (es un GET, no pasa por aqui)
        private const int OrdenesPorSegundo = 5;
        private static readonly Dictionary<string, Queue<long>> recientes = new Dictionary<string, Queue<long>>(StringComparer.Ordinal);
        internal static bool Pasa(string nombre)
        {
            long ahora = Environment.TickCount64;
            lock (recientes)
            {
                Queue<long> q; string k = nombre ?? "";
                if (!recientes.TryGetValue(k, out q))
                {
                    if (recientes.Count >= 32) recientes.Clear();   // (con tope: hasta 5 telefonos, pero un nombre cambiado no llena la memoria)
                    q = new Queue<long>(); recientes[k] = q;
                }
                while (q.Count > 0 && ahora - q.Peek() >= 1000) q.Dequeue();
                if (q.Count >= OrdenesPorSegundo) return false;
                q.Enqueue(ahora); return true;
            }
        }
        // De cualquier hilo: lo hace el hilo de la pantalla y espera su respuesta (4 s). Devuelve la foto nueva del estado o null con el codigo y el motivo.
        internal static string Ejecuta(string nombre, string orden, Dictionary<string, string> q, out int codigo, out string mal, out Action despues)
        {
            codigo = 503; mal = "La rocola no contesta."; despues = null;
            Form1 f = RocolaOs.LaRocola;
            if (f == null) return null;
            if (!Pasa(nombre)) { codigo = 429; mal = "Demasiado rápido. Espera un momento."; return null; }
            string r = null; int cod = 503; string m = "La rocola no contesta."; Action d = null;
            ManualResetEventSlim ev = new ManualResetEventSlim(false);   // (sin «using»: si se acaba la espera, el hilo de la pantalla aun lo puede tocar)
            int estado = 0;   // T6: 0 en la cola, 1 el hilo de la pantalla ya la tomo, 2 se dejo de esperar (si llega tarde, no se hace: un «on=1» viejo no corre despues del 503)
            {
                bool puesto = RocolaOs.Encarga("telefono:" + orden, delegate
                {
                    if (Interlocked.CompareExchange(ref estado, 1, 0) != 0) return;
                    try { r = f.RocolaOsTelefonoOrden(nombre, orden, q, out cod, out m, out d); if (r != null) RocolaOsTelefonoServidor.Refresca(f); }
                    catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "la orden «" + orden + "» del telefono", ex); r = null; cod = 500; m = "Algo falló en la rocola."; }
                    finally { ev.Set(); }
                });
                if (!puesto) { Interlocked.Exchange(ref estado, 2); return null; }
                if (!ev.Wait(4000))
                {
                    if (Interlocked.CompareExchange(ref estado, 2, 0) == 0) return null;   // (nadie la habia tomado: queda anulada)
                    if (!ev.Wait(3000)) return null;                                          // (ya corria: se le da un poco mas)
                }
            }
            codigo = cod; mal = m; despues = d;
            return r;
        }
    }
}
