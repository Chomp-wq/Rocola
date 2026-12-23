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
        // De cualquier hilo: lo hace el hilo de la pantalla y espera su respuesta (4 s). Devuelve la foto nueva del estado o null con el codigo y el motivo.
        internal static string Ejecuta(string nombre, string orden, Dictionary<string, string> q, out int codigo, out string mal, out Action despues, bool cuenta = true)
        {
            codigo = 503; mal = "La rocola no contesta."; despues = null;
            Form1 f = RocolaOs.LaRocola;
            if (f == null) return null;
            if (cuenta && !Pasa(nombre)) { codigo = 429; mal = "Demasiado rápido. Espera un momento."; return null; }
            string r = null; int cod = 503; string m = "La rocola no contesta."; Action d = null;
            ManualResetEventSlim ev = new ManualResetEventSlim(false);   // (sin «using»: si se acaba la espera, el hilo de la pantalla aun lo puede tocar)
            int estado = 0;   // T6: 0 en la cola, 1 el hilo de la pantalla ya la tomo, 2 se dejo de esperar (si llega tarde, no se hace: un «on=1» viejo no corre despues del 503)
            {
                bool puesto = RocolaOs.Encarga("telefono:" + orden, delegate
                {
                    if (Interlocked.CompareExchange(ref estado, 1, 0) != 0) return;
                    try { Form1.TelCuerpoEncargado = RocolaOsDueno.EsEncargado(nombre); r = f.RocolaOsTelefonoOrden(nombre, orden, q, out cod, out m, out d); Form1.TelCuerpoEncargado = false; if (r != null && cuenta) RocolaOsTelefonoServidor.Refresca(f); }
                    catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "la orden «" + orden + "» del telefono", ex); r = null; cod = 500; m = "Algo falló en la rocola."; }
                    finally { Form1.TelCuerpoEncargado = false; ev.Set(); }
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
