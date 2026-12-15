// ROCOLA OS (ventana unica de ajustes, 4-12-2026): LA SECCION «ACTUALIZACIONES» (peticion del dueno; OBRA_49/encargos/obra49-actualizaciones.md, fase 2).
// Va en la columna entre «Equipo» y «Archivos» y su barrita lleva la luz de su estado: verde al dia, ambar si hay algo nuevo o se esta bajando, roja si
// algo fallo (RocolaOsActualiza.Luz). Dos pestanas:
//   EL SISTEMA   la version que corre y la ultima publicada; «Buscar ahora»; «Descargar» con su avance (MB de MB, %, velocidad y lo que falta; despues
//                «Comprobando» y «Preparando» con su avance) y «Detener»; ya lista, «Reiniciar ahora» (pregunta antes, y dice si hay algo sonando, creditos o cola;
//                reinicia por la via que CONSERVA todo: RocolaOsActualizaMadrugada.PideReinicio) o «Mas tarde»; despues del reinicio, «Ya tienes el sistema N» o, en
//                rojo, que se volvio al anterior; el interruptor «Actualizarse sola» (actualizar_solo), el de «Instalar las actualizaciones de madrugada» y lo
//                ultimo de rocola_actualizaciones.txt. Todo lo dice el estado que escribe rocola-actualiza (/run/rocola-actualiza-estado; RocolaOs.Actualiza.cs).
//   LAS PORTADAS el paquete de portadas (RocolaOsPgPaquete): la version puesta, cuantas portadas trae, las partes bajadas de las que hay, los MB y cuando se
//                miro por ultima vez; «Buscar portadas nuevas»; «Descargar» con su avance (parte N de M, MB, %, velocidad), «Detener» (lo ya bajado y comprobado
//                se queda) y el sitio libre en el disco de la musica; y, aparte, la version del catalogo abierto.
// Todo lo que corre es de fondo (nice 19) y no toca lo que ve el cliente.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Runtime.CompilerServices;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    public partial class Form1
    {
        private static readonly Color unicaActColor = Color.FromArgb(206, 226, 120), unicaActRojo = Color.FromArgb(255, 120, 120);

        // LA BARRA DE AVANCE: una pista y su relleno; sin dato (-1) un tramo que se pasea
        internal sealed class UnicaBarraPieza : IPieza
        {
            private readonly CajaPieza caja;
            CajaPieza IPieza.Caja { get { return caja; } }
            private double valor = -2; private Color color = Color.FromArgb(206, 226, 120);
            internal UnicaBarraPieza() { caja = new CajaPieza(this, 0, 0); caja.Seleccionable = false; caja.Transparente = true; caja.TabStop = false; caja.BackColor = Color.Transparent; }
            internal void Pon(double v, Color c)
            {
                if (v >= 0) v = Math.Min(1, v);
                bool pasea = v < 0;
                if (!pasea && Math.Abs(v - valor) < 0.0005 && c == color) return;
                valor = v; color = c; caja.Invalidate();
            }
            void IPieza.PintaContenido(SKCanvas g)
            {
                int w = caja.Bounds.Width, h = caja.Bounds.Height;
                using (SKPath pa = ContornoRedondo(new Rectangle(0, 0, w, h), h / 2))
                using (SKPaint b = PinturaXp.Pincel(Color.FromArgb(30, 38, 72))) Pixel.Rellena(g, pa, b, true);
                int x0 = 0, ancho;
                if (valor >= 0) ancho = (int)Math.Round(w * valor);
                else { ancho = w / 4; x0 = (int)((Environment.TickCount64 / 12) % (w - ancho)); }
                if (ancho < 1) return;
                if (ancho < h) ancho = Math.Min(w, h);
                using (SKPath pa = ContornoRedondo(new Rectangle(x0, 0, ancho, h), h / 2))
                using (SKPaint b = PinturaXp.Pincel(color)) Pixel.Rellena(g, pa, b, true);
            }
        }
        private static UnicaFila UnicaBarra(Func<double> valor, Func<Color> color)
        {
            return UnicaFilas.Marca(UnicaFilas.Pieza(12, ancho =>
            {
                UnicaBarraPieza b = new UnicaBarraPieza();
                Action sube = () => { double v = -1; Color c = unicaActColor; try { v = valor(); c = color(); } catch { } b.Pon(v, c); };
                return new UnicaPiezaViva { Pieza = b, Refresca = sube };
            }, 9), valor);
        }

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsUnicaRegistraActualizaciones()
        {
            UnicaRegistra(new UnicaSeccion
            {
                Id = "actualizaciones", Nombre = "Actualizaciones", NombreCorto = "Actualizar", Orden = 75, Color = unicaActColor,
                Subtitulo = "El sistema de la rocola y el paquete de portadas: buscar, bajar y ver el avance.",
                Pestanas = new[] { "El sistema", "Las portadas" },
                ColorVivo = () => { int l = RocolaOsActualiza.Luz(); return l == 2 ? unicaActRojo : l == 1 ? Color.FromArgb(255, 196, 96) : Color.FromArgb(120, 230, 165); },
                Tarjetas = (f, u, p) => p == 0 ? f.UnicaActSistemaTarjetas(u) : f.UnicaActPortadasTarjetas(u),
            });
        }

        // ================================================================== EL SISTEMA
        private static bool unicaActMasTarde; private static string unicaActMasTardeDe = "";
        private static RocolaOsActualiza.Suceso unicaActSuceso; private static long unicaActSucesoMs = -100000; private static string unicaActSucesoDe;
        // (revision 51, A7) «Más tarde» vale solo para el sistema por el que se toco: con otro sistema nuevo listo, la pregunta vuelve
        private static bool UnicaActMasTardeVale() { return unicaActMasTarde && unicaActMasTardeDe == RocolaOsActualiza.Estado().Ultima; }

        private static string UnicaActVersionCorre(RocolaOsActualizaEstado e)
        {
            string c = e.Corre; if (string.IsNullOrEmpty(c)) { try { c = VersionRocolaOs.Numero; } catch { } }
            return string.IsNullOrEmpty(c) || c == "0" ? null : c;
        }
        // la linea de arriba: que version corre y cual es la ultima publicada
        private static string UnicaActVersiones()
        {
            RocolaOsActualizaEstado e = RocolaOsActualiza.Estado();
            string corre = UnicaActVersionCorre(e);
            string t = corre != null ? "Tu rocola tiene el sistema " + corre + "." : "Este sistema no trae número de versión.";
            if (e.Hay && e.Ultima.Length > 0) t += " La última publicada es la " + e.Ultima + ".";
            else t += " Aún no se ha mirado cuál es la última publicada.";
            return t;
        }
        // lo que dice de lo que pasa ahora (el mensaje del guion, que ya viene en palabras sencillas)
        private static string UnicaActQueHace(out UnicaLuz luz, out bool mal)
        {
            RocolaOsActualizaEstado e = RocolaOsActualiza.Estado(); string f = RocolaOsActualiza.Fase(e);
            luz = UnicaLuz.Bien; mal = false;
            string noPuede = RocolaOsActualiza.NoSePuedeCache();
            if (noPuede != null && f == "sin_estado") { luz = UnicaLuz.Aviso; return noPuede; }
            switch (f)
            {
                case "sin_estado": luz = UnicaLuz.Ninguna; return "Aún no se ha mirado si hay un sistema nuevo.";
                case "mirando": luz = UnicaLuz.Aviso; return "Mirando si hay un sistema nuevo…";
                case "al_dia": return "Estás al día: no hay un sistema más nuevo.";
                case "hay_nueva": luz = UnicaLuz.Aviso; return e.Mensaje.Length > 0 ? e.Mensaje : "Hay un sistema nuevo.";
                case "bajando": luz = UnicaLuz.Aviso; return e.Mensaje.Length > 0 ? e.Mensaje : "Bajando el sistema nuevo…";
                case "comprobando": luz = UnicaLuz.Aviso; return "Comprobando que lo bajado está completo…";
                case "preparando": luz = UnicaLuz.Aviso; return e.Mensaje.Length > 0 ? e.Mensaje : "Preparando el sistema nuevo…";
                case "lista": luz = UnicaLuz.Aviso; return e.Mensaje.Length > 0 ? e.Mensaje : "El sistema nuevo está listo.";
                case "programa_lista": luz = UnicaLuz.Aviso; return e.Mensaje.Length > 0 ? e.Mensaje : "El programa nuevo está listo: entra al reabrir la rocola.";   // (la 55, B8)
                case "probando": luz = UnicaLuz.Aviso; return e.Mensaje.Length > 0 ? e.Mensaje : "Probando el sistema nuevo.";
                case "detenido": luz = UnicaLuz.Aviso; return e.Mensaje.Length > 0 ? e.Mensaje : "Descarga detenida.";
                case "espera": luz = UnicaLuz.Aviso; return e.Mensaje.Length > 0 ? e.Mensaje : "Hay un sistema nuevo, pero ahora no se puede instalar.";
                case "sin_disco": luz = UnicaLuz.Aviso; return e.Mensaje.Length > 0 ? e.Mensaje : "Aquí no se actualiza.";
                case "error": luz = UnicaLuz.Aviso; mal = true; return e.Error.Length > 0 ? e.Error : (e.Mensaje.Length > 0 ? e.Mensaje : "Algo falló.");
                case "interrumpida": luz = UnicaLuz.Aviso; mal = true; return "La búsqueda se interrumpió antes de terminar. Prueba otra vez.";
            }
            return "";
        }
        private static UnicaFila UnicaActVisible(UnicaFila fila, Func<bool> si) { return UnicaFilas.ConCondicion(fila, () => !si()); }

        // lo que dejo el ultimo reinicio: «Ya tienes el sistema N» o, en rojo, que se volvio al anterior
        private static string UnicaActResultado(out bool mal)
        {
            mal = false;
            RocolaOsActualizaEstado e = RocolaOsActualiza.Estado();
            // (revision 51, A8) sistema.txt se lee entero: no mas de una vez cada 2 s (la tarjeta lo pregunta tres veces por vuelta)
            string corre = UnicaActVersionCorre(e); long t = Environment.TickCount64;
            if (t - unicaActSucesoMs > 2000 || unicaActSucesoDe != corre) { unicaActSuceso = RocolaOsActualiza.UltimoSuceso(corre); unicaActSucesoMs = t; unicaActSucesoDe = corre; }
            RocolaOsActualiza.Suceso s = unicaActSuceso;
            if (s == null) return null;
            if (s.Bien) return "Ya tienes el sistema " + (s.Version.Length > 0 ? s.Version : "nuevo") + ".";
            mal = true;
            return "El sistema " + (s.Version.Length > 0 ? s.Version : "nuevo") + " no arrancó bien tres veces y la rocola volvió sola al anterior"
                + (s.Anterior.Length > 0 ? " (el " + s.Anterior + ")" : "") + ". Ese no se vuelve a instalar.";
        }

        private UnicaTarjeta[] UnicaActSistemaTarjetas(UnicaCtx u)
        {
            Func<string> motivo = () => RocolaOsActualiza.NoSePuedeCache();
            Func<string> fase = () => RocolaOsActualiza.Fase();
            Func<bool> trabaja = () => RocolaOsActualiza.Descargando;
            Func<bool> ocupado = () => RocolaOsActualiza.Ocupado;
            Func<bool> lista = () => fase() == "lista";
            Func<bool> programaLista = () => fase() == "programa_lista";   // (la 55, B8) un programa nuevo bajado aparte: entra reabriendo la rocola, sin reiniciar el equipo
            Func<bool> hayNueva = () => { string f = fase(); return f == "hay_nueva" || f == "detenido" || f == "espera"; };
            Func<bool> sinNada = () => !trabaja() && !lista() && !programaLista();
            int desde = RocolaOs.AjusteEntero(RocolaOsActualizaMadrugada.ClaveDesde), hasta = RocolaOs.AjusteEntero(RocolaOsActualizaMadrugada.ClaveHasta);
            return new[]
            {
                UnicaTarjeta.Nueva("EL SISTEMA", unicaActColor, 0,
                    UnicaFilas.Texto(() => UnicaActVersiones()),
                    UnicaActVisible(UnicaFilas.Texto(() => RocolaOsPrograma.Linea()), () => RocolaOsPrograma.Linea().Length > 0),   // (la 55, B8) que programa corre y de donde
                    UnicaAviso(() => RocolaOsPrograma.Aviso(), null, () => true),
                    UnicaFilas.Texto(() => { UnicaLuz l; bool m; return UnicaActQueHace(out l, out m); }, () => { UnicaLuz l; bool m; UnicaActQueHace(out l, out m); return l; }),
                    UnicaActVisible(UnicaBarra(() => RocolaOsActualiza.Fraccion(RocolaOsActualiza.Estado()), () => unicaActColor), trabaja),
                    UnicaActVisible(UnicaFilas.Texto(() => RocolaOsActualiza.Detalle(RocolaOsActualiza.Estado())), trabaja),
                    UnicaAviso(() => { UnicaLuz l; bool m; string t = UnicaActQueHace(out l, out m); return m ? "No se pudo: " + t : null; }, null, () => true),
                    UnicaAviso(() => { bool m; return UnicaActResultado(out m); }, () => { bool m; UnicaActResultado(out m); return !m; }, () => { bool m; UnicaActResultado(out m); return m; }),
                    UnicaActVisible(UnicaFilas.Botones(
                        UnicaFilas.Boton("Buscar ahora", () => { RocolaOsActualiza.Mirar(); }, () => motivo() != null || ocupado()),
                        UnicaFilas.Boton("Descargar", () => { RocolaOsActualiza.Bajar(); }, () => motivo() != null || ocupado() || !hayNueva())), sinNada),
                    UnicaActVisible(UnicaFilas.Botones(
                        UnicaFilas.Boton("Detener", () => { RocolaOsActualiza.Detener(); }, () => !trabaja())), trabaja),
                    UnicaActVisible(UnicaFilas.Botones(
                        UnicaFilas.Boton("Reiniciar ahora", () => UnicaActReinicia(u), () => RocolaOsActualiza.NoPuedeReiniciar() != null),
                        UnicaFilas.Boton("Más tarde", () => { unicaActMasTardeDe = RocolaOsActualiza.Estado().Ultima; unicaActMasTarde = true; }, () => UnicaActMasTardeVale())), lista),
                    UnicaActVisible(UnicaAviso(() => RocolaOsActualiza.NoPuedeReiniciar()), lista),
                    // (la 55, B8) el programa nuevo: «Reabrir ahora» (la via que conserva creditos, cola y lo que suena; no reinicia el equipo) o «Más tarde»
                    UnicaActVisible(UnicaFilas.Botones(
                        UnicaFilas.Boton("Reabrir ahora", () => UnicaActReabrePrograma(u), () => RocolaOsPrograma.NoPuedeReabrir() != null),
                        UnicaFilas.Boton("Más tarde", () => { unicaActMasTardeDe = RocolaOsActualiza.Estado().Ultima; unicaActMasTarde = true; }, () => UnicaActMasTardeVale())), programaLista),
                    UnicaActVisible(UnicaAviso(() => RocolaOsPrograma.NoPuedeReabrir()), programaLista),
                    UnicaActVisible(UnicaFilas.Texto(() => "Reabrir ahora la cierra y la vuelve a abrir en unos segundos, con el programa nuevo. Si no, entra la próxima vez que se abra la rocola"
                        + (RocolaOsActualizaMadrugada.Encendido ? ", o sola de madrugada (entre las " + desde + " y las " + hasta + ", si está libre)." : ".")), programaLista),
                    UnicaActVisible(UnicaFilas.Texto(() =>
                    {
                        if (!UnicaActMasTardeVale()) return "Reiniciar ahora la instala; si no, entra solo la próxima vez que se prenda la rocola.";
                        return "Queda para después: entra la próxima vez que se prenda la rocola"
                            + (RocolaOsActualizaMadrugada.Encendido ? ", o sola de madrugada (entre las " + desde + " y las " + hasta + ", si la rocola está libre)." : ".");
                    }), lista)),
                UnicaTarjeta.Nueva("CUÁNDO SE ACTUALIZA", unicaActColor, 1,
                    UnicaFilas.Interruptor("Actualizarse sola",
                        "Baja el sistema nuevo sola, de fondo. Apagado, sigue mirando pero lo bajas tú.",
                        () => RocolaOsActualiza.Solo(), v => { RocolaOs.PonAjuste(RocolaOsActualiza.ClaveSolo, v ? "1" : "0"); RocolaOsActualiza.SoloOlvida(); },
                        fabrica: UnicaB.Fab(RocolaOsActualiza.ClaveSolo), clave: RocolaOsActualiza.ClaveSolo, nuevo: true),
                    UnicaAviso(() => RocolaOsActualiza.Solo() ? null : "Apagado: la rocola sigue buscando, pero no baja nada sola. Cuando haya algo nuevo, usa «Descargar»."),
                    UnicaFilas.Interruptor("Instalar las actualizaciones de madrugada",
                        "Si hay un sistema nuevo y la rocola lleva media hora libre, se reinicia sola entre las " + desde + " y las " + hasta + ".",
                        () => RocolaOs.AjusteSiNo(RocolaOsActualizaMadrugada.ClaveActiva), v => RocolaOs.PonAjuste(RocolaOsActualizaMadrugada.ClaveActiva, v ? "1" : "0"),
                        fabrica: UnicaB.Fab(RocolaOsActualizaMadrugada.ClaveActiva), clave: RocolaOsActualizaMadrugada.ClaveActiva, nuevo: true),
                    UnicaAviso(() => RocolaOsActualizaMadrugada.Pendiente() == null ? null
                        : RocolaOsActualizaMadrugada.YaReiniciadoPor() == RocolaOsActualizaMadrugada.Pendiente()
                            ? "Hay un sistema nuevo esperando: entra al reiniciar. Ya se reinició sola por él y no se repite."
                            : "Hay un sistema nuevo esperando: entra al reiniciar."),
                    UnicaFilas.Texto(() => RocolaOsActualizaMadrugada.Pendiente() == null ? "No hay ningún sistema nuevo esperando." : "Si no se reinicia sola, entra la próxima vez que se prenda.")),
                UnicaTarjeta.Nueva("LO ÚLTIMO", unicaActColor, 1,
                    UnicaActVisible(UnicaFilas.Texto(() => "Aún no hay nada apuntado."), () => UnicaActBitacora(1).Count == 0),
                    UnicaActLinea(0), UnicaActLinea(1), UnicaActLinea(2), UnicaActLinea(3)),
            };
        }
        // el renglon k (de arriba abajo) de lo ultimo de la bitacora; sin esa linea no ocupa sitio
        private static List<string[]> unicaActBit = new List<string[]>(); private static long unicaActBitMs = -100000;
        private static List<string[]> UnicaActBitacora(int cuantas)
        {
            long t = Environment.TickCount64;
            if (t - unicaActBitMs > 2000) { unicaActBit = RocolaOsActualiza.Bitacora(4); unicaActBitMs = t; }
            return unicaActBit;
        }
        private static UnicaFila UnicaActLinea(int k)
        {
            Func<string> txt = () =>
            {
                List<string[]> l = UnicaActBitacora(4); int i = l.Count - 4 + k; if (i < 0 || i >= l.Count) return "";
                string[] r = l[i]; string s = r[0].Length > 0 ? r[0] + "  " + r[1] : r[1];
                return s.Length > 96 ? s.Substring(0, 95) + "…" : s;
            };
            return UnicaActVisible(UnicaFilas.Texto(txt), () => txt().Length > 0);
        }

        // «Reiniciar ahora»: pregunta antes (y dice lo que hay), y reinicia por la via que conserva creditos, cola y lo que suena
        private void UnicaActReinicia(UnicaCtx u)
        {
            if (RocolaOsActualiza.NoPuedeReiniciar() != null || RocolaOsActualiza.Fase() != "lista") return;
            string v = RocolaOsActualiza.Estado().Ultima;
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.Append("La rocola se cierra y vuelve en un par de minutos con el sistema nuevo.");
            bool suena = nowPlaying != null; int cola = queue.Count, cr = credits;
            if (suena || cola > 0 || cr > 0)
            {
                sb.Append("\n");
                if (suena) sb.Append("\nAhora suena una canción: se corta y sigue desde el principio al volver.");
                if (cola > 0) sb.Append("\nHay ").Append(cola).Append(cola == 1 ? " canción en la cola." : " canciones en la cola.");
                if (cr > 0) sb.Append("\nHay ").Append(cr).Append(cr == 1 ? " crédito." : " créditos.");
                sb.Append("\nNada de eso se pierde.");
            }
            else sb.Append("\nNo hay música, ni cola, ni créditos: es buen momento.");
            if (!RocolaOsConfirma(UnicaVentanaCtx(u), "¿Reiniciar ahora para instalar el sistema" + (v.Length > 0 ? " " + v : " nuevo") + "?", sb.ToString(), "Sí, reiniciar")) return;
            RocolaOs.Apunta("ventana-unica", "«Reiniciar ahora» (Ctrl+F3 -> Actualizaciones): se reinicia el equipo para instalar el sistema " + v + " (creditos " + cr + ", cola " + cola + ", " + (suena ? "suena algo" : "nada suena") + ")");
            try { if (u.Dlg != null) u.Dlg.Close(); } catch { }
            RocolaOsActualiza.Reinicia("Reiniciar ahora (Ctrl+F3 -> Actualizaciones)");
        }

        // (la 55, B8) «Reabrir ahora» con un programa nuevo: pregunta antes (y dice lo que hay) y reabre conservando creditos, cola y lo que suena
        private void UnicaActReabrePrograma(UnicaCtx u)
        {
            if (RocolaOsPrograma.NoPuedeReabrir() != null || RocolaOsActualiza.Fase() != "programa_lista") return;
            string v = RocolaOsPrograma.Pendiente() ?? "";
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.Append("La rocola se cierra y vuelve en unos segundos con el programa nuevo.\nConserva los créditos, la cola y lo que suena.");
            bool suena = nowPlaying != null; int cola = queue.Count, cr = credits;
            if (suena || cola > 0 || cr > 0)
            {
                sb.Append("\n");
                if (suena) sb.Append("\nAhora suena una canción: se corta y sigue desde el principio al volver.");
                if (cola > 0) sb.Append("\nHay ").Append(cola).Append(cola == 1 ? " canción en la cola." : " canciones en la cola.");
                if (cr > 0) sb.Append("\nHay ").Append(cr).Append(cr == 1 ? " crédito." : " créditos.");
            }
            else sb.Append("\nNo hay música, ni cola, ni créditos: es buen momento.");
            if (!RocolaOsConfirma(UnicaVentanaCtx(u), "¿Reabrir ahora para entrar el programa" + (v.Length > 0 ? " " + v : " nuevo") + "?", sb.ToString(), "Sí, reabrir")) return;
            RocolaOs.Apunta("ventana-unica", "«Reabrir ahora» (Ctrl+F3 -> Actualizaciones): se reabre la rocola para entrar el programa " + v + " (creditos " + cr + ", cola " + cola + ", " + (suena ? "suena algo" : "nada suena") + ")");
            try { if (u.Dlg != null) u.Dlg.Close(); } catch { }
            RocolaOsPrograma.Reabre("Reabrir ahora para entrar el programa nuevo (Ctrl+F3 -> Actualizaciones)");
        }

        // ================================================================== LAS PORTADAS
        private static string UnicaActHace(long utc)
        {
            if (utc <= 0) return "todavía no";
            long s = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - utc;
            if (s < 90) return "hace un momento";
            if (s < 3600) return "hace " + (s / 60) + " min";
            if (s < 172800) return "hace " + (s / 3600) + " h";
            return "hace " + (s / 86400) + " días";
        }
        private static string UnicaActGb(long bytes) { return bytes >= 1073741824L ? (bytes / 1073741824.0).ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',') + " GB" : RocolaOsActualiza.Mb(bytes) + " MB"; }
        private static double UnicaActPorFraccion()
        {
            long todo = RocolaOsPgPaquete.BytesTodo; if (todo <= 0) return -1;
            return Math.Max(0, Math.Min(1, (RocolaOsPgPaquete.BytesHechos + RocolaOsPgPaquete.BytesParte) / (double)todo));
        }
        // la velocidad de la descarga del paquete (se toma de lo bajado entre una mirada y otra)
        private static long unicaActPorMs, unicaActPorBytes; private static double unicaActPorVel;
        private static double UnicaActPorVelocidad()
        {
            long ahora = Environment.TickCount64, b = RocolaOsPgPaquete.BytesHechos + RocolaOsPgPaquete.BytesParte;
            if (RocolaOsPgPaquete.Fase != "bajando") { unicaActPorMs = 0; unicaActPorVel = 0; return 0; }
            if (unicaActPorMs == 0 || b < unicaActPorBytes) { unicaActPorMs = ahora; unicaActPorBytes = b; unicaActPorVel = 0; }
            else if (ahora - unicaActPorMs >= 2000) { unicaActPorVel = (b - unicaActPorBytes) * 1000.0 / (ahora - unicaActPorMs); unicaActPorMs = ahora; unicaActPorBytes = b; }
            return unicaActPorVel;
        }
        private static string UnicaActPorDetalle()
        {
            long todo = RocolaOsPgPaquete.BytesTodo, hecho = RocolaOsPgPaquete.BytesHechos + RocolaOsPgPaquete.BytesParte; double f = UnicaActPorFraccion();
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            int de = RocolaOsPgPaquete.PartesDeLaRed;
            if (de > 0) sb.Append("Parte ").Append(Math.Max(1, RocolaOsPgPaquete.ParteN)).Append(" de ").Append(de).Append(" · ");
            sb.Append(RocolaOsActualiza.Mb(hecho)).Append(" de ").Append(todo > 0 ? RocolaOsActualiza.Mb(todo) : "?").Append(" MB");
            if (f >= 0) sb.Append(" · ").Append(RocolaOsActualiza.Porcentaje(f));
            double v = UnicaActPorVelocidad();
            if (v > 0) { sb.Append(" · ").Append(RocolaOsActualiza.Velocidades(v)); if (todo > hecho) sb.Append(" · faltan ").Append(RocolaOsActualiza.Duracion((todo - hecho) / v)); }
            return sb.ToString();
        }

        private UnicaTarjeta[] UnicaActPortadasTarjetas(UnicaCtx u)
        {
            Func<bool> bajando = () => RocolaOsPgPaquete.Fase == "bajando";
            Func<bool> ocupado = () => RocolaOsPgPaquete.Ocupado;
            Func<bool> sinCarpeta = () => RocolaOsPgPaquete.Carpeta == null;
            Func<string> motivo = () => !RocolaOs.Activo ? "Necesita Rocola OS encendido." : sinCarpeta() ? "El paquete de portadas es para la pared con Spotify: se activa con la llave de la API de Spotify (Ctrl+F3 → Spotify)." : null;
            return new[]
            {
                UnicaTarjeta.Nueva("EL PAQUETE DE PORTADAS", unicaActColor, 0,
                    UnicaFilas.Texto(() =>
                    {
                        string v = RocolaOsPgPaquete.ManifVersion;
                        if (string.IsNullOrEmpty(v) && RocolaOsPgPaquete.Partes == 0) return "Aún no hay un paquete de portadas puesto.";
                        return "Puesto: catálogo " + (string.IsNullOrEmpty(v) ? "sin fecha" : v) + (RocolaOsPgPaquete.ManifDiscos > 0 ? ", " + RocolaOsPgPaquete.ManifDiscos.ToString("N0", CultureInfo.InvariantCulture).Replace(',', ' ') + " portadas" : "")
                            + (RocolaOsPgPaquete.Discos > 0 ? " (" + RocolaOsPgPaquete.Discos.ToString("N0", CultureInfo.InvariantCulture).Replace(',', ' ') + " listas para la pared)" : "") + ".";
                    }),
                    UnicaFilas.Texto(() =>
                    {
                        int red = RocolaOsPgPaquete.PartesDeLaRed, mias = RocolaOsPgPaquete.Partes;
                        string t = red > 0 ? "Partes bajadas: " + Math.Max(0, red - RocolaOsPgPaquete.PartesFaltan) + " de " + red : "Partes puestas: " + mias;
                        long mb = RocolaOsPgPaquete.PuestosBytes; if (mb > 0) t += " · " + RocolaOsActualiza.Mb(mb) + " MB";
                        return t + ". Mirado por última vez: " + UnicaActHace(RocolaOsPgPaquete.MiradoUtc) + ".";
                    }),
                    UnicaFilas.Texto(() => { long l = RocolaOsPgPaquete.LibreBytesMemoria; return l < 0 ? "Sitio libre en el disco de la música: sin dato." : "Sitio libre en el disco de la música: " + UnicaActGb(l) + "."; }),
                    UnicaFilas.Texto(() =>
                    {
                        string f = RocolaOsPgPaquete.Fase, m = RocolaOsPgPaquete.Mensaje ?? "";
                        if (f == "mirando") return m.Length > 0 ? m : "Mirando si hay portadas nuevas…";
                        if (f == "bajando") return m.Length > 0 ? m : "Bajando portadas nuevas…";
                        if (f == "detenido") return m.Length > 0 ? m : "Descarga detenida.";
                        if (f == "error") return "";
                        return m.Length > 0 ? m : "Se mira sola una vez al día; aquí puedes mirar ahora.";
                    }, () => RocolaOsPgPaquete.Ocupado ? UnicaLuz.Aviso : RocolaOsPgPaquete.Fase == "error" ? UnicaLuz.Aviso : UnicaLuz.Bien),
                    UnicaActVisible(UnicaBarra(() => UnicaActPorFraccion(), () => unicaActColor), bajando),
                    UnicaActVisible(UnicaFilas.Texto(() => UnicaActPorDetalle()), bajando),
                    UnicaAviso(() => RocolaOsPgPaquete.Fase == "error" ? "No se pudo: " + RocolaOsPgPaquete.Mensaje : null, null, () => true),
                    UnicaActVisible(UnicaFilas.Botones(
                        UnicaFilas.Boton("Buscar portadas nuevas", () => { RocolaOsPgPaquete.PideMirar(); }, () => motivo() != null || ocupado()),
                        UnicaFilas.Boton("Descargar", () => { RocolaOsPgPaquete.PideBajar(); }, () => motivo() != null || ocupado())), () => !bajando()),
                    UnicaActVisible(UnicaFilas.Botones(UnicaFilas.Boton("Detener", () => { RocolaOsPgPaquete.Detiene(); })), bajando),
                    UnicaAviso(() => motivo())),
                UnicaTarjeta.Nueva("EL CATÁLOGO ABIERTO", unicaActColor, 1,
                    UnicaFilas.Texto(() =>
                    {
                        RocolaOsPgCatalogo c = RocolaOsPgDescarga.Actual;
                        if (c == null || string.IsNullOrEmpty(c.Fecha)) return "Aún no se ha bajado el catálogo abierto.";
                        return "Versión " + c.Fecha + ": " + c.Artistas.ToString("N0", CultureInfo.InvariantCulture).Replace(',', ' ') + " artistas y "
                            + c.Discos.ToString("N0", CultureInfo.InvariantCulture).Replace(',', ' ') + " discos.";
                    }),
                    UnicaFilas.Texto(() => "Con él se arma la pared de discos. Se baja solo, una vez al día, sin llave y sin molestar a nadie."),
                    UnicaFilas.Texto(() => "Las portadas del paquete son las que dejan que un disco de Spotify salga en la pared: sin su portada a la mano no entra.")),
            };
        }
    }
}
