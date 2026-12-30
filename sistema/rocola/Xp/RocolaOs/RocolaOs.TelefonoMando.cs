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

        // (la 55, T2) true solo mientras el hilo de la pantalla corre la orden de un telefono de ENCARGADO: el estado que se le devuelve va reducido
        internal static bool TelCuerpoEncargado;

        // el estado para un ENCARGADO: lo que su pagina necesita (lo que suena, la fila para pedir, «Algo pasó», el anuncio) y nada del dueno (sin diario, avisos, perfiles,
        // sistema, bitacora, diagnostico, pantalla, recorrido ni dinero); las llaves que la pagina lee sin mirar van con valores vacios
        internal string RocolaOsTelefonoCuerpoEncargado()
        {
            StringBuilder b = new StringBuilder(900);
            PlayItem n = nowPlaying; string titulo = "", artista = "";
            if (n != null)
            {
                try
                {
                    if (n.IsVideo) n.TituloArtista(out titulo, out artista);
                    else if (n.Song != null) { titulo = n.Song.Title ?? ""; artista = RocolaOsD59bArtista(n, n.Song.Artist ?? ""); }
                }
                catch { }
            }
            b.Append("\"suena\":{\"hay\":").Append(TelB(n != null)).Append(",\"titulo\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsVida.Limpia(TelTitulo(n, titulo))))
                .Append(",\"artista\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsVida.Limpia(artista))).Append(",\"deLaCasa\":false},");
            b.Append("\"cola\":").Append(TelN(queue.Count)).Append(",\"creditos\":").Append(TelN(credits)).Append(',');
            b.Append("\"spotify\":{\"disponible\":false,\"encendida\":false,\"quien\":\"\",\"minutos\":0},");
            b.Append("\"volumen\":{\"pct\":0,\"db\":0,\"mudo\":false},");
            b.Append("\"noche\":{\"on\":false,\"desde\":0,\"textoDesde\":\"\",\"pct\":0,\"min\":0,\"max\":0,\"prueba\":0},");
            b.Append("\"sistema\":{\"resumen\":\"\",\"texto\":\"\",\"fase\":\"\",\"fraccion\":-1,\"detalle\":\"\",\"motivo\":\"\",\"trabaja\":false,\"lista\":false,\"puedeMirar\":false,\"programa\":\"\",\"progAviso\":\"\",\"progLista\":false,\"noReabre\":\"\",\"reabreTexto\":\"\",\"puedeBajar\":false,\"noReinicia\":\"\",\"reiniciaTexto\":\"\"},");
            b.Append("\"reabrir\":{\"posible\":false,\"motivo\":\"\",\"texto\":\"\"},");
            if (RocolaOsTelefonoPedir.Activa) b.Append(RocolaOsTfEstado()).Append(',');
            RocolaOsTelefono55.Estado(b); RocolaOsC59.Estado(this, b, true);   // (la 59) el celular nuevo: lo que ve un encargado
            b.Append("\"bitacora\":{\"fase\":\"\",\"texto\":\"\",\"nombre\":\"\"},\"diagnostico\":{\"fase\":\"\",\"texto\":\"\"},\"version\":\"\"");
            return b.ToString();
        }

        internal string RocolaOsTelefonoCuerpo()
        {
            if (TelCuerpoEncargado) return RocolaOsTelefonoCuerpoEncargado();
            StringBuilder b = new StringBuilder(1400);
            // lo que suena
            PlayItem n = nowPlaying; string titulo = "", artista = "";
            if (n != null)
            {
                try
                {
                    if (n.IsVideo) n.TituloArtista(out titulo, out artista);
                    else if (n.Song != null) { titulo = n.Song.Title ?? ""; artista = RocolaOsD59bArtista(n, n.Song.Artist ?? ""); }
                }
                catch { }
            }
            b.Append("\"suena\":{\"hay\":").Append(TelB(n != null)).Append(",\"titulo\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsVida.Limpia(TelTitulo(n, titulo))))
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
            // (7-12-2026, peticion del dueno: «una actualizacion rapida de rocola en el celular, que me permita forzar una actualizacion») los mismos botones y
            // las mismas reglas que Ctrl+F3 -> Actualizar: «Buscar ahora», «Descargar», «Detener» y, con el sistema listo, «Reiniciar ahora» (por la via que
            // conserva creditos, cola y lo que suena)
            string motivoAct = RocolaOsActualiza.NoSePuedeCache();
            bool ocupadoAct = RocolaOsActualiza.Ocupado, listaAct = fase == "lista", progListaAct = fase == "programa_lista";   // (la 55, B8) el programa solo: «Reabrir ahora»
            bool hayNuevaAct = fase == "hay_nueva" || fase == "detenido" || fase == "espera";
            string noReinicia = RocolaOsActualiza.NoPuedeReiniciar();
            b.Append("\"sistema\":{\"resumen\":").Append(RocolaOsTelefonoServidor.Q(resumen)).Append(",\"texto\":").Append(RocolaOsTelefonoServidor.Q(UnicaActVersiones() + " " + que))
                .Append(",\"fase\":").Append(RocolaOsTelefonoServidor.Q(fase)).Append(",\"fraccion\":").Append(baja ? RocolaOsActualiza.Fraccion(e).ToString("0.###", CultureInfo.InvariantCulture) : "-1")
                .Append(",\"detalle\":").Append(RocolaOsTelefonoServidor.Q(baja ? RocolaOsActualiza.Detalle(e) : ""))
                .Append(",\"motivo\":").Append(RocolaOsTelefonoServidor.Q(motivoAct ?? "")).Append(",\"trabaja\":").Append(TelB(baja)).Append(",\"lista\":").Append(TelB(listaAct))
                .Append(",\"puedeMirar\":").Append(TelB(motivoAct == null && !ocupadoAct && !baja && !listaAct && !progListaAct))
                .Append(",\"programa\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsPrograma.Linea())).Append(",\"progAviso\":").Append(RocolaOsTelefonoServidor.Q(RocolaOsPrograma.Aviso() ?? ""))
                .Append(",\"progLista\":").Append(TelB(progListaAct)).Append(",\"noReabre\":").Append(RocolaOsTelefonoServidor.Q(progListaAct ? RocolaOsPrograma.NoPuedeReabrir() ?? "" : ""))
                .Append(",\"reabreTexto\":").Append(RocolaOsTelefonoServidor.Q(progListaAct ? TelReabreProgramaTexto() : ""))
                .Append(",\"puedeBajar\":").Append(TelB(motivoAct == null && !ocupadoAct && !baja && hayNuevaAct))
                .Append(",\"noReinicia\":").Append(RocolaOsTelefonoServidor.Q(listaAct ? noReinicia ?? "" : ""))
                .Append(",\"reiniciaTexto\":").Append(RocolaOsTelefonoServidor.Q(listaAct ? TelReiniciaTexto(e) : "")).Append("},");
            // reabrir la rocola
            string noPuede = UnicaReabrirNoSePuede();
            string texto = (n != null ? "Ahora suena una canción" : "No suena nada") + (queue.Count > 0 ? " y hay " + queue.Count.ToString(CultureInfo.InvariantCulture) + " en la fila" : "")
                + ". Se conservan los créditos (" + credits.ToString(CultureInfo.InvariantCulture) + "), la fila y lo que suena.";
            b.Append("\"reabrir\":{\"posible\":").Append(TelB(noPuede == null)).Append(",\"motivo\":").Append(RocolaOsTelefonoServidor.Q(noPuede ?? "")).Append(",\"texto\":").Append(RocolaOsTelefonoServidor.Q(texto)).Append("},");
            if (RocolaOsTelefonoPedir.Activa) b.Append(RocolaOsTfEstado()).Append(',');   // (la 55, TF) pedir desde el telefono: la fila con sus controles (solo con telefono_pedir=1; apagada, el estado sale igual que antes)
            b.Append(TelMonJson()).Append(',');   // (la 55) la prueba del monitor que esta en marcha, para que el telefono la conteste donde este
            RocolaOsC59.Estado(this, b, false);   // (la 59) el celular nuevo
            RocolaOsTelefono55.Estado(b);   // (la 55, claude/55-telefono) F35 y B29: solo con su clave encendida (apagadas, el estado sale igual que antes)
            RocolaOsIdeasEstado(b);   // (la 55, TB) "ideas":{...},: avisos, la fila, el diario, los perfiles, subir, la pantalla y el recorrido
            RocolaOsTelefonoMas.Estado(b);
            b.Append(",\"version\":").Append(RocolaOsTelefonoServidor.Q(corre ?? ""));
            return b.ToString();
        }

        // lo que dice el telefono antes de reiniciar para instalar (lo mismo que pregunta Ctrl+F3 -> Actualizar)
        // (la 55, B8) lo que dice el telefono antes de reabrir para entrar un programa nuevo
        private string TelReabreProgramaTexto()
        {
            StringBuilder sb = new StringBuilder("La rocola se cierra y vuelve en unos segundos con el programa nuevo.");
            bool suena = nowPlaying != null; int cola = queue.Count, cr = credits;
            if (suena || cola > 0 || cr > 0)
            {
                if (suena) sb.Append(" Ahora suena una canción: se corta y sigue desde el principio al volver.");
                if (cola > 0) sb.Append(" Hay ").Append(cola.ToString(CultureInfo.InvariantCulture)).Append(cola == 1 ? " canción en la cola." : " canciones en la cola.");
                if (cr > 0) sb.Append(" Hay ").Append(cr.ToString(CultureInfo.InvariantCulture)).Append(cr == 1 ? " crédito." : " créditos.");
                sb.Append(" Nada de eso se pierde.");
            }
            else sb.Append(" No hay música, ni cola, ni créditos: es buen momento.");
            return sb.ToString();
        }
        private string TelReiniciaTexto(RocolaOsActualizaEstado e)
        {
            string v = e != null ? e.Ultima ?? "" : "";
            StringBuilder sb = new StringBuilder("La rocola se cierra y vuelve en un par de minutos con el sistema" + (v.Length > 0 ? " " + v : " nuevo") + ".");
            bool suena = nowPlaying != null; int cola = queue.Count, cr = credits;
            if (suena || cola > 0 || cr > 0)
            {
                if (suena) sb.Append(" Ahora suena una canción: se corta y sigue desde el principio al volver.");
                if (cola > 0) sb.Append(" Hay ").Append(cola.ToString(CultureInfo.InvariantCulture)).Append(cola == 1 ? " canción en la cola." : " canciones en la cola.");
                if (cr > 0) sb.Append(" Hay ").Append(cr.ToString(CultureInfo.InvariantCulture)).Append(cr == 1 ? " crédito." : " créditos.");
                sb.Append(" Nada de eso se pierde.");
            }
            else sb.Append(" No hay música, ni cola, ni créditos: es buen momento.");
            return sb.ToString();
        }

        // ================================================================== las ordenes (en el hilo de la pantalla)
        // nombre: el telefono que la manda (para la bitacora). Devuelve null y el motivo si no se puede.
        internal string RocolaOsTelefonoOrden(string nombre, string orden, Dictionary<string, string> q, out int codigo, out string mal, out Action despues)
        {
            codigo = 200; mal = null; despues = null;
            string v;
            // (la 55) los ajustes de Ctrl+F3 en el telefono (RocolaOs.TelefonoAjustes.cs) y las ideas nuevas de TB
            if (orden == "api/ajustes" || orden.StartsWith("api/ajustes/", StringComparison.Ordinal)) return RocolaOsTelefonoAjustesOrden(nombre, orden, q, out codigo, out mal, out despues);
            if (orden.StartsWith("api/t55/", StringComparison.Ordinal)) return RocolaOsT55Orden(nombre, orden, q, out codigo, out mal);   // (la 55, claude/55-telefono) F35, B29, T1 y T2
            if (orden.StartsWith("api/pedir/", StringComparison.Ordinal)) return RocolaOsTfOrden(nombre, orden, q, out codigo, out mal);   // (la 55, TF) F12: buscar, poner, mover, saltar, regresar, quitar y deshacer
            if (orden.StartsWith(RocolaOsC59.Prefijo, StringComparison.Ordinal)) return RocolaOsC59.Atiende(this, nombre, orden, q, false, out codigo, out mal, out despues);   // (la 59) el celular nuevo: sus ordenes
            if (orden.StartsWith("GET " + RocolaOsC59.Prefijo, StringComparison.Ordinal)) return RocolaOsC59.Atiende(this, nombre, orden.Substring(4), q, true, out codigo, out mal, out despues);   // (y lo que solo lee)
            if (orden.StartsWith("api/dueno/", StringComparison.Ordinal)) return RocolaOsDuenoOrden(nombre, orden, q, out codigo, out mal);   // (la 55, el dueno) X8, X9 y X10: la semana, revisar la biblioteca y esconder (RocolaOs.Dueno55Telefono.cs)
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
                    if (on) C59CausaSilencio("Se puso desde el teléfono «" + nombre + "»");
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
                    try { SaveConfigPrefsDetras(); } catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "guardar el modo noche", ex); }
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
                // (7-12-2026) FORZAR UNA ACTUALIZACION DESDE EL TELEFONO: lo mismo que los botones de Ctrl+F3 -> Actualizar, con sus mismas reglas
                case "api/sistema/mirar":
                {
                    string no = RocolaOsActualiza.NoSePuedeCache();
                    if (no != null) { codigo = 409; mal = no; return null; }
                    if (RocolaOsActualiza.Ocupado) { codigo = 409; mal = "Ya está buscando o bajando."; return null; }
                    if (!RocolaOsActualiza.Mirar()) { codigo = 409; mal = "No se pudo buscar ahora. Prueba en un momento."; return null; }
                    RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + nombre + "»: buscar un sistema nuevo ahora");
                    break;
                }
                case "api/sistema/bajar":
                {
                    string no = RocolaOsActualiza.NoSePuedeCache();
                    if (no != null) { codigo = 409; mal = no; return null; }
                    string f = RocolaOsActualiza.Fase();
                    if (RocolaOsActualiza.Ocupado) { codigo = 409; mal = "Ya está buscando o bajando."; return null; }
                    if (!(f == "hay_nueva" || f == "detenido" || f == "espera")) { codigo = 409; mal = "No hay un sistema nuevo que bajar. Toca «Buscar ahora»."; return null; }
                    if (!RocolaOsActualiza.Bajar()) { codigo = 409; mal = "No se pudo empezar a bajar. Prueba en un momento."; return null; }
                    RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + nombre + "»: bajar el sistema nuevo ahora");
                    break;
                }
                case "api/sistema/detener":
                    if (!RocolaOsActualiza.Detener()) { codigo = 409; mal = "No se está bajando nada."; return null; }
                    RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + nombre + "»: detener la bajada del sistema");
                    break;
                case "api/sistema/reiniciar":
                {
                    if (!(q.TryGetValue("confirmo", out v) && v == "1")) { codigo = 400; mal = "Falta confirmar."; return null; }
                    // (la 55, B8) con un PROGRAMA nuevo listo (sin sistema), lo mismo pero sin reiniciar el equipo: se reabre la rocola conservando creditos, cola y lo que suena
                    if (RocolaOsActualiza.Fase() == "programa_lista")
                    {
                        string noP = RocolaOsPrograma.NoPuedeReabrir();
                        if (noP != null) { codigo = 409; mal = noP; return null; }
                        RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + nombre + "» pide reabrir ahora para entrar el programa " + (RocolaOsPrograma.Pendiente() ?? "") + " (creditos " + credits.ToString(CultureInfo.InvariantCulture)
                            + ", cola " + queue.Count.ToString(CultureInfo.InvariantCulture) + ", " + (nowPlaying != null ? "suena algo" : "nada suena") + "; se conserva todo)");
                        despues = () => RocolaOs.Encarga("telefono:reabre-programa", () => RocolaOsPrograma.Reabre("Reabrir ahora para entrar el programa nuevo, desde el teléfono «" + nombre + "»"));
                        break;
                    }
                    if (RocolaOsActualiza.Fase() != "lista") { codigo = 409; mal = "El sistema nuevo todavía no está listo."; return null; }
                    string no = RocolaOsActualiza.NoPuedeReiniciar();
                    if (no != null) { codigo = 409; mal = no; return null; }
                    string ver = RocolaOsActualiza.Estado().Ultima;
                    RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + nombre + "» pide reiniciar ahora para instalar el sistema " + ver + " (creditos " + credits.ToString(CultureInfo.InvariantCulture)
                        + ", cola " + queue.Count.ToString(CultureInfo.InvariantCulture) + ", " + (nowPlaying != null ? "suena algo" : "nada suena") + "; se conserva todo)");
                    // (la respuesta sale primero: reiniciar cierra el programa)
                    despues = () => RocolaOs.Encarga("telefono:reinicia", () => RocolaOsActualiza.Reinicia("Reiniciar ahora desde el teléfono «" + nombre + "»"));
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
                default:
                {
                    // (la 55, TB) las ordenes de las ideas nuevas: perfiles, recorrido de bocinas y «mirar la pantalla»
                    int cI; string mI;
                    if (RocolaOsIdeasOrden(nombre, orden, q, out cI, out mI)) { if (mI != null) { codigo = cI; mal = mI; return null; } break; }
                    codigo = 404; mal = "No existe."; return null;
                }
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
        // UNA ORDEN QUE YA EMPEZO SE HACE UNA SOLA VEZ (cel-1 y cel-2, 23-12-2026). Antes, si la pantalla tardaba mas de 7 s en acabar una que ya habia
        // tomado, se contestaba «La rocola no contesta.» y se hacia igual: la persona la repetia y entraba dos veces. Ahora:
        //   - la que nadie tomo en 4 s se anula, y se dice que no se hizo;
        //   - la que ya empezo se espera hasta 10 s (la pagina espera 12) y, si no ha acabado, se contesta Sigue («ya lo esta haciendo») y al acabar deja
        //     su resultado en sus toques (RocolaOsC59Toque): la pagina pregunta por el mismo toque y recibe lo que de verdad paso;
        //   - la misma orden, del mismo telefono y con los mismos datos, que llega mientras la primera lleva mas de 1,5 s sin acabar es la persona que
        //     repite: no se pone otra vez en la cola, recibe el resultado de la primera. (Antes de 1,5 s la pagina ya no manda dos iguales.) Las que ponen,
        //     saltan o mueven (DeUnaVez), siempre; las demas (volumen, mudo, un ajuste), solo si ese telefono no mando otra despues: con «50, 60, 50» la
        //     ultima se juntaba con la primera y la rocola se quedaba en 60.
        internal const int Sigue = 202, EsperaMs = 4000, EsperaTodoMs = 10000, MismaMs = 1500;
        internal const string NoSeHizo = "La rocola está ocupada y no lo hizo. Prueba otra vez.", YaVa = "La rocola va lenta, pero ya lo está haciendo. Espera un momento antes de repetir.";
        private sealed class Corrida
        {
            internal string Clave; internal long Desde; internal bool HuboOtra; internal int Estado, Esperan;   // HuboOtra: ese telefono mando otra orden despues. Estado: 0 en la cola, 1 la pantalla ya la tomo, 2 anulada, 3 acabo
            internal readonly ManualResetEventSlim Ev = new ManualResetEventSlim(false);   // (sin Dispose: si se acaba la espera, el hilo de la pantalla aun lo toca)
            internal string R, M = "La rocola no contesta."; internal int Cod = 503; internal Action D;
            internal readonly List<RocolaOsC59Toque> Toques = new List<RocolaOsC59Toque>();
        }
        private static readonly Dictionary<string, Corrida> corridas = new Dictionary<string, Corrida>(StringComparer.Ordinal);   // las que no han acabado
        private static bool DeUnaVez(string clave)   // (las que la pagina manda con numero de toque: conTq de celular59.html)
        {
            string[] p = clave.Split('\n'); return EsDeLaFila(p.Length > 1 ? p[1] : "");
        }
        internal static bool EsDeLaFila(string orden)   // (todo lo que hacen queda en rocola_estado.txt)
        {
            switch (orden)
            {
                case "api/pedir/poner": case "api/pedir/saltar": case "api/pedir/regresar": case "api/pedir/mover": case "api/pedir/quitar": case "api/pedir/deshacer":
                case "api/c59/pon-disco": case "api/c59/siguiente": case "api/c59/quita-varias": return true;
            }
            return false;
        }
        // (la 68) las que esperan su turno: las de la fila y las que la revuelven o la mueven
        internal static bool ConTurno(string orden) { return EsDeLaFila(orden) || orden == "api/c59/aleatorio" || orden == "api/c59/repetir" || (orden != null && orden.StartsWith("api/c59/inf/", StringComparison.Ordinal)); }
        private static string ClaveDe(string nombre, string orden, Dictionary<string, string> q)
        {
            List<string> l = new List<string>();
            if (q != null) foreach (KeyValuePair<string, string> x in q) if (x.Key != "tq" && x.Key != "sabe" && x.Key != RocolaOsTelPreLee.Semilla) l.Add(x.Key + "=" + x.Value);
            l.Sort(StringComparer.Ordinal);
            return nombre + "\n" + orden + "\n" + string.Join("\n", l);
        }
        // De cualquier hilo: lo hace el hilo de la pantalla y espera su respuesta. Devuelve la foto nueva del estado o null con el codigo y el motivo.
        // (cuenta: es una orden; si no, solo lee: sin tope, sin toques y sin juntar)
        internal static string Ejecuta(string nombre, string orden, Dictionary<string, string> q, out int codigo, out string mal, out Action despues, bool cuenta = true, RocolaOsC59Toque toque = null)
        {
            codigo = 503; mal = "La rocola no contesta."; despues = null;
            Form1 f = RocolaOs.LaRocola;
            if (f == null) return null;
            if (cuenta || orden == "api/pedir/buscar" || orden == "GET api/c59/buscar") RocolaOsMedidaLibre.Toco();   // alguien la usa desde el celular (lo que solo lee la pagina cada rato, no): el repaso de la medida se pausa
            RocolaOsTelTurno turno = cuenta && ConTurno(orden) ? RocolaOsTelTurno.Toma() : null;   // (la 68) lo que cambia la fila entra en el orden en que llego
            try
            {
            RocolaOsTelPreLee.Antes(orden, q);   // (la 68) en este hilo (el del servidor), lo que la pantalla va a mirar del disco
            object ad68 = f.TfAdelanta68(orden, q);   // (la 68) lo pesado de buscar se hace aqui, en el hilo del servidor (RocolaOs.TelefonoAdelanta.cs)
            return Corre(ClaveDe(nombre, orden, q), que => RocolaOs.Encarga("telefono:" + orden, que), delegate (Corrida c)
            {
                try { f.TfAdelantoPon(ad68); Form1.TelCuerpoEncargado = RocolaOsDueno.EsEncargado(nombre); c.R = f.RocolaOsTelefonoOrden(nombre, orden, q, out c.Cod, out c.M, out c.D); Form1.TelCuerpoEncargado = false; if (c.R != null && cuenta) RocolaOsTelefonoServidor.Refresca(f); }
                catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "la orden «" + orden + "» del telefono", ex); c.R = null; c.Cod = 500; c.M = "Algo falló en la rocola."; }
                finally { f.TfAdelantoPon(null); Form1.TelCuerpoEncargado = false; }
            }, cuenta ? () => Pasa(nombre) : null, toque, out codigo, out mal, out despues, turno);
            }
            finally { turno?.Suelta(); }
        }
        // (para las pruebas: la cola y lo que hace la orden los da quien prueba)
        internal static string CorrePrueba(string clave, Func<Action, bool> encarga, Func<string> hace, RocolaOsC59Toque toque, out int codigo, out string mal, out Action despues, Action luego = null, RocolaOsTelTurno turno = null)
        {
            return Corre(clave, encarga, c => { c.R = hace(); c.Cod = 200; c.M = null; c.D = luego; }, () => true, toque, out codigo, out mal, out despues, turno);
        }
        private static string Corre(string clave, Func<Action, bool> encarga, Action<Corrida> hace, Func<bool> pasa, RocolaOsC59Toque toque, out int codigo, out string mal, out Action despues, RocolaOsTelTurno turno = null)
        {
            codigo = 503; mal = "La rocola no contesta."; despues = null;
            long t0 = Environment.TickCount64; bool orden = pasa != null;
            Corrida c = null; bool empezada = false;
            if (orden)
                lock (corridas)
                    if (corridas.TryGetValue(clave, out c))
                    {
                        if (t0 - c.Desde < MismaMs || (c.HuboOtra && !DeUnaVez(clave))) c = null;
                        else { c.Esperan++; if (toque != null) c.Toques.Add(toque); empezada = c.Estado == 1; }
                    }
            if (c != null) { turno?.Suelta(); if (empezada && toque != null) toque.Empieza(); }   // (la repetida no encarga nada: no hace esperar a las que siguen)
            else
            {
                if (orden && !pasa()) { codigo = 429; mal = "Demasiado rápido. Espera un momento."; return null; }
                Corrida n = c = new Corrida { Clave = clave, Desde = t0, Esperan = 1 };
                if (toque != null) c.Toques.Add(toque);
                if (orden)
                    lock (corridas)
                    {
                        string tel = clave.Substring(0, clave.IndexOf('\n') + 1);
                        foreach (Corrida x in corridas.Values) if (x.Clave != clave && x.Clave.StartsWith(tel, StringComparison.Ordinal)) x.HuboOtra = true;
                        corridas[clave] = c;
                    }   // (dos iguales antes de 1,5 s: vale la ultima; cada una acaba por su cuenta)
                turno?.Espera();
                bool puesto = encarga(delegate
                {
                    RocolaOsC59Toque[] ts;
                    lock (corridas) { if (n.Estado != 0) return; n.Estado = 1; ts = n.Toques.ToArray(); }
                    foreach (RocolaOsC59Toque x in ts) x.Empieza();   // (apuntado ANTES de hacerla: si la rocola se reabre a medias, no se hace otra vez)
                    Action solo = null;
                    try { hace(n); }
                    finally
                    {
                        lock (corridas)
                        {
                            n.Estado = 3; ts = n.Toques.ToArray();
                            Corrida v; if (corridas.TryGetValue(n.Clave, out v) && ReferenceEquals(v, n)) corridas.Remove(n.Clave);
                            if (n.Esperan == 0) { solo = n.D; n.D = null; }   // (nadie espera ya la respuesta: lo que seguia -reiniciar, apagar- se hace igual)
                        }
                        foreach (RocolaOsC59Toque x in ts) x.Acaba(n.Cod, n.M, n.R);
                        n.Ev.Set();
                    }
                    if (solo != null) ThreadPool.QueueUserWorkItem(delegate { try { solo(); } catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "lo que sigue a una orden del telefono", ex); } });
                });
                turno?.Suelta();   // (ya esta en la cola de la pantalla)
                if (!puesto) { lock (corridas) { n.Estado = 2; Corrida v; if (corridas.TryGetValue(clave, out v) && ReferenceEquals(v, n)) corridas.Remove(clave); } n.Ev.Set(); return null; }
            }
            c.Ev.Wait((int)Math.Max(0, Math.Min(EsperaMs, c.Desde + EsperaMs - Environment.TickCount64)));
            lock (corridas)
            {
                if (c.Estado == 0) { c.Estado = 2; Corrida v; if (corridas.TryGetValue(clave, out v) && ReferenceEquals(v, c)) corridas.Remove(clave); c.Ev.Set(); }   // (nadie la habia tomado: queda anulada)
                if (c.Estado == 2) { if (orden) mal = NoSeHizo; return null; }
            }
            c.Ev.Wait((int)Math.Max(0, t0 + (orden ? EsperaTodoMs : EsperaMs + 3000) - Environment.TickCount64));   // (ya corria)
            lock (corridas)
            {
                c.Esperan--;
                if (c.Estado != 3) { if (orden) { codigo = Sigue; mal = YaVa; } return null; }
                codigo = c.Cod; mal = c.M; despues = c.D; c.D = null;   // (lo que sigue a la orden, una sola vez)
                return c.R;
            }
        }
    }
}
