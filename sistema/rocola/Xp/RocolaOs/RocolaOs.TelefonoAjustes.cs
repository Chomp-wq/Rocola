// ROCOLA OS (la 55, encargo TA, 7-12-2026; maqueta APROBADA del telefono: «todo Ctrl+F3 menos tres cosas»): LOS AJUSTES DE CTRL+F3 EN EL TELEFONO, ARMADOS DE LAS MISMAS DECLARACIONES.
// La rocola saca en JSON cada seccion de la ventana unica (RocolaOs.Unica*.cs: UnicaSeccion, UnicaTarjeta y las filas de UnicaFilas.cs) con sus pestanas, tarjetas y filas (nombre,
// descripcion, el valor de ahora, limites, opciones, si esta en gris y por que, las hojas interiores) y la pagina del telefono (RocolaOs.TelefonoPagina.cs) lo dibuja con piezas
// fijas: todo lo que se anada a Ctrl+F3 sale en el telefono sin trabajo de mas. Cada cambio vuelve por la MISMA funcion que usa Ctrl+F3 (el `pon` de la fila, con sus mismos
// limites y claves) en el HILO DE LA PANTALLA (RocolaOs.Encarga, con el tope de 5 ordenes por segundo del telefono). NADA se abre en la pantalla de la rocola por lo que haga el telefono.
//
//   RUTAS (bajo /t/<llave>/):
//     GET  api/ajustes                                          las secciones (nombre, color y luz, pestanas, hojas)
//     GET  api/ajustes/ver?s=ID&p=N&h=HOJA[&fresco=1]           una seccion (pestana N) o una de sus hojas, con todas sus filas
//     POST api/ajustes/pon?s&p&h&t=TARJETA&f=FILA&n=NOMBRE&v=N  un interruptor (0/1), una eleccion (su numero) o un deslizador (su valor)
//     POST api/ajustes/papelera/vacia[?confirmo=1]   (la 57) vaciar la papelera (sin confirmo: devuelve la pregunta)
//     POST api/ajustes/boton?s&p&h&t&f&b=BOTON&l=ETIQUETA[&confirmo=1]   un boton (solo los de la lista de abajo; los demas salen en gris: «solo en la rocola»)
//     POST api/ajustes/lista?s&p&h&t&f&i=RENGLON                elegir un renglon de una lista
//     POST api/ajustes/sal?s&h  y  api/ajustes/cierra           salir de una hoja o de los ajustes (lo que la ventana hace al cerrarse)
//     POST api/ajustes/monitor?acc=si|no                        la prueba del monitor: «¿Se ve bien?» EN EL TELEFONO (15 s; si nadie contesta, vuelve sola)
//     GET  api/ajustes/papelera                                 la papelera, solo para mirar
// LA VISTA DE CADA PESTANA U HOJA SE ARMA UNA VEZ Y SE GUARDA unos minutos (las filas llevan estado en sus cierres: la lista de salidas elegida, lo que acaba de decir un boton) y se
// vuelve a armar si la pide fresca, si su `u.Reconstruye()` lo pide o si nadie la toca en 5 minutos; al salir de los ajustes (o a los 60 s sin que el telefono pregunte) se hace lo que
// hace la ventana al cerrarse (la hoja del ecualizador deja el «sin ecualizador», la del amplificador para la senal, Equipo guarda los colores).
// QUE BOTONES VALEN EN EL TELEFONO (la marca que pidio el encargo; el resto sale en gris con «Solo en la rocola»):
//   abre una hoja interior (u.Abre: se atrapa y la pagina la abre), valen sin mas (acciones que no abren nada en la pantalla), piden confirmar EN EL TELEFONO (reiniciar, reabrir, poner
//   la hora, medir el convertidor, la senal de ajuste; las preguntas de la rocola pasan al telefono por el gancho de RocolaOsConfirma) y la prueba del monitor.
//   FUERA (decision del dueno): «Dejar todo como de fabrica», enlazar y quitar telefonos, el gestor de Archivos (solo se ve la papelera y se saca la bitacora), medir el equipo y el
//   diagnostico completo (ocupan la pantalla; el diagnostico se pide desde Inicio), guardar en la USB y la hoja de corregir las bocinas con la grabacion de una USB (va despues).
//   (16-12-2026) LAS TECNICAS DE PROCESAMIENTO AVANZADAS (Billar) y las hojas Camino, Retraso, Tope y Graves (Bocinas) ya valen: los clics, las rafagas y los tonos piden confirmar
//   aqui y recuerdan bajar las perillas del amplificador; parar y guardar el valor van directo. «Leer la grabacion de la USB» sigue solo en la rocola (la regla de la USB).
//   CAMBIAR LA SALIDA DE SONIDO desde el telefono: pregunta en el telefono, la rocola se reabre y «¿Se oye bien?» sale EN EL TELEFONO (15 s; sin confirmar vuelve sola a la de antes: la
//   prueba de rocola_salida_prueba.txt lleva «telefono=NOMBRE»). LO QUE PIDE ESCRIBIR (fechas, coordenadas del bar): el campo de texto sale en el telefono, con las validaciones del dialogo
//   de hoy (RocolaOsImagenPideTexto pasa por el gancho telAjTexto).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Text;
using Rocola.Nativo;
using Rocola.Pantalla;

namespace Rocola
{
    public partial class Form1
    {
        // lo que hace RocolaOsConfirma cuando la pregunta la causa una orden del telefono (nulo: la pregunta sale en la rocola, como siempre). Solo vale en el hilo de la pantalla y mientras corre la orden.
        [ThreadStatic] private static Func<string, string, string, bool> telAjConfirma;
        // lo mismo para los campos de texto (RocolaOsImagenPideTexto): titulo, texto, inicial, boton y la validacion del dialogo de hoy; devuelve el texto o null
        [ThreadStatic] private static Func<string, string, string, string, Func<string, string>, string> telAjTexto;
        // quien (el telefono) esta haciendo lo que corre: la salida de sonido lo apunta en su prueba para que «¿Se oye bien?» salga en el telefono
        [ThreadStatic] internal static string TelAjQuien;

        private sealed class TelAjVista
        {
            public UnicaSeccion S; public int P; public string H = ""; public UnicaTarjeta[] T = new UnicaTarjeta[0]; public UnicaHoja Hoja; public UnicaCtx U;
            public long Ms; public string Abre; public bool Vuelve, Recon;
        }
        private static readonly Dictionary<string, TelAjVista> telAjCache = new Dictionary<string, TelAjVista>(StringComparer.Ordinal);
        private static long telAjUltimaMs; private static bool telAjHubo;
        private static readonly HashSet<string> telAjSecciones = new HashSet<string>(StringComparer.Ordinal);   // las que el telefono abrio (para su AlCerrar)
        private const long TelAjVigenciaMs = 300000, TelAjOciosoMs = 60000;

        // ---------------------------------------------------------------- que botones valen
        // {clase, texto con el que empieza el boton}: abre (u.Abre), vuelve (u.Vuelve), ok (corre tal cual), conf (pregunta en el telefono: la pregunta es la de la rocola),
        // aviso:TEXTO (pregunta con ese texto) y mon (la prueba del monitor). Lo que no esta aqui, no vale.
        private static readonly string[][] telAjBotones =
        {
            new[] { "abre", "Graves y madrugada" }, new[] { "abre", "Ecualizador…" }, new[] { "abre", "La biblioteca…" }, new[] { "abre", "Ver la lista" }, new[] { "abre", "Ver detalles" },
            new[] { "abre", "Afinar con el celular" }, new[] { "abre", "Medir el convertidor…" }, new[] { "abre", "Ajustar el amplificador" }, new[] { "abre", "Elegir la ciudad" },
            new[] { "abre", "Más tamaños" }, new[] { "abre", "Poner a mano" }, new[] { "vuelve", "Cancelar" },
            new[] { "conf", "Reiniciar ahora" }, new[] { "conf", "Reabrir la rocola ahora" }, new[] { "conf", "Reabrir ahora" }, new[] { "conf", "Poner esta fecha y hora" },
            new[] { "aviso:Suenan tonos de prueba por las bocinas durante 50 segundos, con el volumen puesto. Baja las perillas del amplificador antes de empezar. ¿Medir ahora?", "Medir el convertidor (50 s)" },
            new[] { "aviso:Suenan tonos de prueba por las bocinas durante unos 50 segundos, con el volumen puesto. Baja las perillas del amplificador antes de empezar. ¿Medir ahora?", "Medir la salida de la placa" },
            new[] { "aviso:Suena una señal fuerte por las bocinas hasta 3 minutos. Baja a cero las perillas del amplificador (las de la rocola y las de micrófono) antes de empezar. ¿Tocar la señal?", "Tocar la señal de ajuste" },
            new[] { "mon", "Probar 15 segundos" },
            new[] { "salida", "Usar la " },
            new[] { "texto", "Agregar cumpleaños" }, new[] { "texto", "Agregar aniversario" }, new[] { "texto", "Agregar luna de sangre" }, new[] { "texto", "Poner coordenadas" },
            new[] { "ok", "Probar ahora" }, new[] { "ok", "Quitar prueba" }, new[] { "ok", "Probar la madrugada" }, new[] { "ok", "Todo en 0" }, new[] { "ok", "Oír sin ecualizador" }, new[] { "ok", "Ponerlo (" },
            new[] { "ok", "Poner el nivel en" }, new[] { "ok", "Más parejas" }, new[] { "ok", "Probar un pitido" }, new[] { "ok", "Solo izquierda" }, new[] { "ok", "Solo derecha" }, new[] { "ok", "Las dos" },
            new[] { "ok", "Polaridad" }, new[] { "ok", "Tocar las 8 bandas" }, new[] { "ok", "Borrar lo anotado" }, new[] { "ok", "Buscar ahora" }, new[] { "ok", "Descargar" }, new[] { "ok", "Detener" },
            new[] { "ok", "Más tarde" }, new[] { "ok", "Buscar portadas nuevas" }, new[] { "ok", "Hora de internet" }, new[] { "ok", "Colores de fábrica" }, new[] { "ok", "Volver a lo automático" }, new[] { "ok", "Arreglar el parpadeo" },
            new[] { "ok", "Usar el tope propuesto" }, new[] { "ok", "Vaciar" }, new[] { "ok", "Parar la señal" }, new[] { "ok", "▲ Antes" }, new[] { "ok", "Más ▼" }, new[] { "ok", "‹ Anteriores" },
            new[] { "ok", "Siguientes ›" }, new[] { "ok", "« Fiesta anterior" }, new[] { "ok", "Fiesta siguiente »" }, new[] { "ok", "Quitar la elegida" }, new[] { "ok", "Verlo " },
            new[] { "ok", "Quitar lo que se ve" },
            // (la 55, telefono-tecnicas) las tecnicas de procesamiento avanzadas y las herramientas de las tecnicas 9, 10, 11 y 13 (Ctrl+F3 -> Billar y Bocinas): lo que suena
            // pide confirmar aqui y recuerda las perillas; parar y guardar el valor van directo. «Leer la grabacion de la USB» sigue solo en la rocola (decision del dueno, 7-12-2026).
            new[] { "abre", "Técnicas de procesamiento avanzadas" }, new[] { "abre", "Camino…" }, new[] { "abre", "Comparar de oído y quitar el ruido…" }, new[] { "ok", "Dejar este" }, new[] { "ok", "Terminar sin cambiar" }, new[] { "ok", "Empezar" }, new[] { "ok", "Anterior" }, new[] { "ok", "Siguiente" }, new[] { "abre", "Retraso…" }, new[] { "abre", "Tope…" }, new[] { "abre", "Graves…" },
            new[] { "abre", "Medir el retraso" }, new[] { "abre", "Medir el tope" }, new[] { "abre", "Medir los graves" },   // (la 57) el «Medir…» de cada tecnica
            // (la 57) «Corregir las bocinas con el celular…» desde el telefono
            new[] { "abre", "Corregir las bocinas con el celular" },
            new[] { "aviso:Suena el barrido por las bocinas, en mono y con el volumen puesto, mientras grabas con el celular. Baja las perillas del amplificador a un volumen normal de bar antes de empezar. ¿Tocar el barrido?", "Tocar el barrido" },
            new[] { "ok", "Parar el barrido" }, new[] { "ok", "Leer las grabaciones de la memoria USB" }, new[] { "ok", "Leer del celular" }, new[] { "ok", "Olvidar lo leído" },
            new[] { "ok", "Escuchar con la corrección" }, new[] { "ok", "Escuchar sin ella" }, new[] { "ok", "● Con la corrección" }, new[] { "ok", "● Sin ella" }, new[] { "ok", "Dejar de comparar" },
            new[] { "ok", "Quedarme con la corrección" },
            new[] { "aviso:Se borra la corrección guardada y el billar vuelve a la afinación de 8 bandas. ¿Quitarla?", "Quitar la corrección guardada" },
            new[] { "aviso:Suenan clics por las bocinas durante 17 segundos, primero por la izquierda y luego por la derecha, con el volumen puesto. Si ya ajustaste el amplificador, no muevas las perillas; si no, baja las perillas del amplificador antes de empezar y súbelas poco a poco. ¿Tocar los clics?", "Tocar los clics" },
            new[] { "aviso:Suenan ráfagas FUERTES de 80 Hz y 1 kHz por las bocinas durante 40 segundos, subiendo de 1 dB en 1 dB, con el volumen de la rocola en 0 (arriba del todo). Si ya ajustaste el amplificador, no muevas las perillas; si no, haz primero «Ajustar el amplificador» o baja las perillas del amplificador antes de empezar. ¿Tocar las ráfagas?", "Tocar las ráfagas" },
            new[] { "aviso:Suenan 3 tonos graves por las bocinas durante 13 segundos, con el volumen puesto. Si ya ajustaste el amplificador, no muevas las perillas; si no, baja las perillas del amplificador antes de empezar y súbelas poco a poco. ¿Tocar los tonos?", "Tocar los tonos" },
            new[] { "ok", "Parar los clics" }, new[] { "ok", "Parar las ráfagas" }, new[] { "ok", "Parar los tonos" },
            new[] { "ok", "Poner el retraso propuesto" }, new[] { "ok", "Usar este tope" }, new[] { "ok", "¡Ya raspa!" }, new[] { "ok", "Usar este paso alto" },
        };
        private static string TelAjClase(string texto)
        {
            if (texto == null) return null;
            foreach (string[] b in telAjBotones) if (texto.StartsWith(b[1], StringComparison.Ordinal)) return b[0];
            return null;
        }
        // las hojas que no van en el telefono (la lectura de la grabacion de una USB)
        private static bool TelAjHojaFuera(string sid, string h) { return false; }   // (la 57) «Corregir las bocinas con el celular…» ya va en el telefono (las grabaciones se suben desde el)
        // las filas de una lista que cambian la salida de sonido (lo que pregunta «¿Se oye bien?» y reabre) no se eligen desde el telefono: se miran
        private static bool TelAjListaSoloMirar(string sid, string tarjeta) { return false; }   // (la lista de salidas ya se elige: cambiarla pregunta «¿Se oye bien?» en el telefono)

        // ---------------------------------------------------------------- armar y guardar las vistas
        private UnicaSeccion TelAjSeccion(string sid)
        {
            foreach (UnicaSeccion s in UnicaTodas()) if (!s.Falta && s.Id == sid) return s;
            return null;
        }
        private TelAjVista TelAjVistaDe(string sid, int p, string h, bool fresco, out string mal)
        {
            mal = null; h = h ?? "";
            UnicaSeccion s = TelAjSeccion(sid);
            if (s == null) { mal = "No hay esa sección."; return null; }
            if (p < 0 || p >= s.NumPestanas) p = 0;
            if (h.Length > 0 && (s.Hoja == null || ((s.Hojas == null || Array.IndexOf(s.Hojas, h) < 0) && (s.HojasPrestadas == null || Array.IndexOf(s.HojasPrestadas, h) < 0)) || TelAjHojaFuera(sid, h))) { mal = "Esa hoja solo está en la rocola."; return null; }
            string clave = sid + "|" + (h.Length > 0 ? "h:" + h : p.ToString(CultureInfo.InvariantCulture));
            long ahora = Environment.TickCount64;
            TelAjVista v;
            if (!fresco && telAjCache.TryGetValue(clave, out v) && !v.Recon && ahora - v.Ms < TelAjVigenciaMs) { v.Ms = ahora; return v; }
            v = new TelAjVista { S = s, P = p, H = h, Ms = ahora };
            UnicaCtx u = new UnicaCtx { F = this }; v.U = u;
            TelAjVista vv = v;
            u.AbreFn = n => vv.Abre = n; u.VuelveFn = () => vv.Vuelve = true; u.ReconstruyeFn = () => vv.Recon = true; u.RefrescaFn = () => { };
            try
            {
                if (sid == "archivos") { }
                else if (h.Length == 0) { v.T = s.Tarjetas != null ? s.Tarjetas(this, u, p) ?? new UnicaTarjeta[0] : new UnicaTarjeta[0]; }
                else { v.Hoja = s.Hoja(this, u, h); v.T = v.Hoja != null && v.Hoja.Tarjetas != null ? v.Hoja.Tarjetas : new UnicaTarjeta[0]; }
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "armar la seccion «" + sid + "» para el telefono", ex); mal = "Esa sección no se pudo armar."; return null; }
            telAjCache[clave] = v; telAjSecciones.Add(sid);
            return v;
        }

        // ---------------------------------------------------------------- JSON
        private static string TelAjColor(Color c) { return "#" + c.R.ToString("x2", CultureInfo.InvariantCulture) + c.G.ToString("x2", CultureInfo.InvariantCulture) + c.B.ToString("x2", CultureInfo.InvariantCulture); }
        private static string TelAjS(string s) { return RocolaOsTelefonoServidor.Q(s ?? ""); }
        private static string TelAjNum(double d) { return double.IsNaN(d) || double.IsInfinity(d) ? "0" : d.ToString("0.###", CultureInfo.InvariantCulture); }

        private string TelAjIndice()
        {
            StringBuilder b = new StringBuilder("\"aj\":{\"secciones\":[");
            bool primera = true;
            foreach (UnicaSeccion s in UnicaTodas())
            {
                if (s.Falta) continue;
                if (!primera) b.Append(','); primera = false;
                Color luz = s.Color; try { if (s.ColorVivo != null) { Color? c = s.ColorVivo(); if (c.HasValue) luz = c.Value; } } catch { }
                b.Append("{\"id\":").Append(TelAjS(s.Id)).Append(",\"nombre\":").Append(TelAjS(s.Nombre)).Append(",\"corto\":").Append(TelAjS(s.NombreCorto ?? s.Nombre))
                    .Append(",\"sub\":").Append(TelAjS(s.Subtitulo)).Append(",\"color\":").Append(TelAjS(TelAjColor(s.Color))).Append(",\"luz\":").Append(TelAjS(TelAjColor(luz))).Append('}');
            }
            return b.Append("]}").ToString();
        }

        private string TelAjVistaJson(TelAjVista v, string extra)
        {
            StringBuilder b = new StringBuilder(4096);
            b.Append("\"aj\":{\"s\":").Append(TelAjS(v.S.Id)).Append(",\"p\":").Append(v.P).Append(",\"h\":").Append(TelAjS(v.H)).Append(",\"nombre\":").Append(TelAjS(v.S.Nombre))
                .Append(",\"color\":").Append(TelAjS(TelAjColor(v.S.Color)));
            string titulo = v.Hoja != null ? v.Hoja.Titulo : v.S.Nombre;
            string sub = v.Hoja != null ? v.Hoja.Subtitulo : v.S.Subtitulo;
            b.Append(",\"titulo\":").Append(TelAjS(titulo)).Append(",\"sub\":").Append(TelAjS(sub));
            if (v.H.Length == 0 && v.S.Pestanas != null && v.S.Pestanas.Length > 0)
            {
                b.Append(",\"pestanas\":[");
                for (int i = 0; i < v.S.Pestanas.Length; i++) { if (i > 0) b.Append(','); b.Append(TelAjS(v.S.Pestanas[i])); }
                b.Append(']');
            }
            if (v.S.Id == "archivos") b.Append(",\"nativo\":\"archivos\"");
            // las barras de avance (el sistema, las portadas) salen de la fila marcada; un `aviso` de prueba del monitor, de la prueba en marcha
            b.Append(",\"t\":[");
            for (int t = 0; t < v.T.Length; t++)
            {
                UnicaTarjeta tj = v.T[t];
                if (t > 0) b.Append(',');
                if (tj == null || tj.Filas == null) { b.Append("{\"titulo\":\"\",\"f\":[]}"); continue; }
                b.Append("{\"titulo\":").Append(TelAjS(tj.Titulo)).Append(",\"c\":").Append(TelAjS(TelAjColor(tj.Acento))).Append(",\"col\":").Append(tj.Col).Append(",\"f\":[");
                for (int f = 0; f < tj.Filas.Length; f++)
                {
                    if (f > 0) b.Append(',');
                    b.Append(TelAjFila(v, tj, tj.Filas[f]));
                }
                b.Append("]}");
            }
            b.Append(']');
            if (v.Abre != null) b.Append(",\"abre\":").Append(TelAjS(v.Abre));
            if (v.Vuelve) b.Append(",\"vuelve\":true");
            if (extra != null) b.Append(',').Append(extra);
            return b.Append('}').ToString();
        }

        private static string TelAjMotivoDe(UnicaMando mando)
        {
            return TelAjMotivo(mando, mando is UnicaFilaInterruptor ? ((UnicaFilaInterruptor)mando).Motivo : mando is UnicaFilaInterruptorAviso ? ((UnicaFilaInterruptorAviso)mando).Motivo : mando is UnicaFilaDeslizador ? ((UnicaFilaDeslizador)mando).Motivo : mando is UnicaFilaEleccion ? ((UnicaFilaEleccion)mando).Motivo : null);
        }
        private static string TelAjMotivo(UnicaFila f, Func<string> motivo)
        {
            string m = null;
            try { m = f.MotivoSinRocolaOs(); } catch { }
            if (m == null && motivo != null) { try { m = motivo(); } catch { } }
            return m;
        }
        private string TelAjFila(TelAjVista vista, UnicaTarjeta tj, UnicaFila fila)
        {
            try
            {
                if (fila == null || fila.Oculta) return "{\"k\":\"x\"}";
                UnicaFilaInterruptor fi = fila as UnicaFilaInterruptor;
                if (fi != null)
                    return "{\"k\":\"i\",\"n\":" + TelAjS(fi.Nombre) + ",\"d\":" + TelAjS(fi.Desc) + (string.IsNullOrEmpty(fi.Ayuda) ? "" : ",\"a\":" + TelAjS(fi.Ayuda)) + ",\"v\":" + fi.Valor() + ",\"g\":" + (TelAjMotivo(fi, fi.Motivo) is string mi ? TelAjS(mi) : "null") + ",\"nuevo\":" + TelB(fi.Nuevo) + "}";
                // (la 59, tel-59) los que empiezan al reabrir (Spotify en la rocola, Cielo vivo, el vidrio...) son otra clase: sin este caso no salian en el telefono
                UnicaFilaInterruptorAviso fn = fila as UnicaFilaInterruptorAviso;
                if (fn != null)
                {
                    string mn = TelAjMotivo(fn, fn.Motivo), av = null;
                    if (mn == null && fn.Aviso != null) { try { av = fn.Aviso(); } catch { } }
                    return "{\"k\":\"i\",\"n\":" + TelAjS(fn.Nombre) + ",\"d\":" + TelAjS(fn.Desc) + ",\"v\":" + fn.Valor() + ",\"g\":" + (mn != null ? TelAjS(mn) : "null") + (av != null ? ",\"av\":" + TelAjS(av) : "") + ",\"nuevo\":" + TelB(fn.Nuevo) + "}";
                }
                UnicaFilaDeslizador fd = fila as UnicaFilaDeslizador;
                if (fd != null)
                {
                    int min = fd.Min, max = fd.Max;
                    try { if (fd.MinFn != null) min = fd.MinFn(); } catch { }
                    try { if (fd.MaxFn != null) max = fd.MaxFn(); } catch { }
                    int paso = Math.Max(1, fd.Paso), val = fd.Valor();
                    StringBuilder b = new StringBuilder("{\"k\":\"d\",\"n\":").Append(TelAjS(fd.Nombre)).Append(",\"d\":").Append(TelAjS(fd.Desc)).Append(",\"v\":").Append(val).Append(",\"min\":").Append(min)
                        .Append(",\"max\":").Append(max).Append(",\"paso\":").Append(paso).Append(",\"g\":").Append(TelAjMotivo(fd, fd.Motivo) is string md ? TelAjS(md) : "null");
                    string ahora = ""; try { ahora = fd.Texto != null ? fd.Texto(val) : val.ToString(CultureInfo.InvariantCulture); } catch { }
                    b.Append(",\"tv\":").Append(TelAjS(ahora)).Append(",\"nuevo\":").Append(TelB(fd.Nuevo));
                    if (fd.Texto != null && (max - min) / paso <= 400)
                    {
                        b.Append(",\"tx\":[");
                        for (int x = min, i = 0; x <= max; x += paso, i++) { if (i > 0) b.Append(','); string tt = ""; try { tt = fd.Texto(x); } catch { } b.Append(TelAjS(tt)); }
                        b.Append(']');
                    }
                    return b.Append('}').ToString();
                }
                UnicaFilaEleccion fe = fila as UnicaFilaEleccion;
                if (fe != null)
                {
                    StringBuilder b = new StringBuilder("{\"k\":\"e\",\"n\":").Append(TelAjS(fe.Nombre)).Append(",\"d\":").Append(TelAjS(fe.Desc)).Append(",\"v\":").Append(fe.Valor()).Append(",\"o\":[");
                    for (int i = 0; i < fe.Opciones.Length; i++) { if (i > 0) b.Append(','); b.Append(TelAjS(fe.Opciones[i])); }
                    return b.Append("],\"g\":").Append(TelAjMotivo(fe, fe.Motivo) is string me ? TelAjS(me) : "null").Append('}').ToString();
                }
                UnicaFilaBotones fb = fila as UnicaFilaBotones;
                if (fb != null)
                {
                    StringBuilder b = new StringBuilder("{\"k\":\"b\",\"b\":[");
                    for (int i = 0; i < fb.Botones.Length; i++)
                    {
                        UnicaBoton bt = fb.Botones[i]; string tx = bt.Ahora; string clase = TelAjClase(tx);
                        bool gris = false; try { gris = bt.Gris != null && bt.Gris(); } catch { }
                        if (i > 0) b.Append(',');
                        b.Append("{\"t\":").Append(TelAjS(tx)).Append(",\"g\":").Append(TelB(gris || clase == null)).Append(",\"fuera\":").Append(TelB(clase == null)).Append('}');
                    }
                    return b.Append("]}").ToString();
                }
                UnicaFilaTexto ft = fila as UnicaFilaTexto;
                if (ft != null)
                {
                    string tx = ""; try { tx = ft.Texto() ?? ""; } catch { }
                    // (la 59, tel-59) el QR no sale en el telefono: sus letreros mandan a la rocola en vez de pedir que se escanee
                    if (vista.S.Id == "telefono" && (tx.StartsWith("Escanéalo", StringComparison.Ordinal) || tx.StartsWith("El QR caducó", StringComparison.Ordinal) || tx.StartsWith("Toca «Enlazar otro teléfono»", StringComparison.Ordinal)))
                        tx = "Para enlazar otro teléfono, abre esto en la rocola.";
                    int luz = 0; try { if (ft.Luz != null) luz = (int)ft.Luz(); } catch { }
                    return "{\"k\":\"t\",\"t\":" + TelAjS(tx) + ",\"luz\":" + luz + ",\"grande\":" + TelB(ft.Grande) + "}";
                }
                UnicaFilaAviso fa = fila as UnicaFilaAviso;
                if (fa != null)
                {
                    string tx = ""; try { tx = fa.Texto() ?? ""; } catch { }
                    bool bien = false, mal = false; try { bien = fa.Bien != null && fa.Bien(); } catch { } try { mal = fa.Mal != null && fa.Mal(); } catch { }
                    return "{\"k\":\"t\",\"t\":" + TelAjS(tx) + ",\"luz\":" + (mal ? 3 : bien ? 1 : 2) + ",\"grande\":false}";
                }
                UnicaFilaLista fl = fila as UnicaFilaLista;
                if (fl != null)
                {
                    List<string[]> items = null; try { items = fl.Items(); } catch { }
                    int sel = -1; try { if (fl.Lee != null) sel = fl.Lee(); } catch { }
                    StringBuilder b = new StringBuilder("{\"k\":\"l\",\"el\":").Append(TelB(fl.Pon != null && !TelAjListaSoloMirar(vista.S.Id, tj.Titulo))).Append(",\"sel\":").Append(sel).Append(",\"i\":[");
                    if (items != null)
                        for (int i = 0; i < items.Count && i < Math.Max(1, fl.Filas); i++)
                        {
                            if (i > 0) b.Append(',');
                            b.Append('[').Append(TelAjS(items[i].Length > 0 ? items[i][0] : "")).Append(',').Append(TelAjS(items[i].Length > 1 ? items[i][1] : "")).Append(']');
                        }
                    return b.Append("]}").ToString();
                }
                // (la 59, tel-59) la lista de dos renglones de los telefonos (con roles o llave segura): en el telefono solo se mira
                UnicaFilaLista2 f2 = fila as UnicaFilaLista2;
                if (f2 != null)
                {
                    RocolaOsTelefonoEnlazado[] l2 = RocolaOsTelefono.Lista();
                    bool s1 = RocolaOsTelSeguro.Encendida || RocolaOsTelefono.HayCon('s'), r2 = RocolaOsTelSeguro.RolesActiva || RocolaOsTelefono.HayCon('e');
                    StringBuilder b = new StringBuilder("{\"k\":\"l\",\"el\":false,\"sel\":-1,\"i\":[");
                    for (int i = 0; i < l2.Length && i < Math.Max(1, f2.Filas); i++)
                    {
                        RocolaOsTelefonoEnlazado t = l2[i];
                        string nom = t.Nombre + (r2 ? (t.Encargado ? " · Encargado" : " · Dueño") : "") + (s1 && !t.Seguro ? " · enlazar otra vez" : "");
                        b.Append(i > 0 ? "," : "").Append('[').Append(TelAjS(nom)).Append(',').Append(TelAjS(UnicaTelCuando(t.Ultima))).Append(']');
                    }
                    return b.Append("]}").ToString();
                }
                UnicaFilaPieza fp = fila as UnicaFilaPieza;
                if (fp != null)
                {
                    if (fp.BarraValor != null) { double v = -1; try { v = fp.BarraValor(); } catch { } return "{\"k\":\"barra\",\"f\":" + TelAjNum(v) + "}"; }
                    if (fp.CurvaDatos != null)
                    {
                        double[][] d = null; try { d = fp.CurvaDatos(); } catch { }
                        if (d != null && d.Length >= 4)
                        {
                            StringBuilder b = new StringBuilder("{\"k\":\"curva\"");
                            string[] nom = { "hz", "fijo", "tuya", "suma" };
                            for (int a = 0; a < 4; a++)
                            {
                                if (d[a] == null) continue;
                                b.Append(",\"").Append(nom[a]).Append("\":[");
                                for (int i = 0; i < d[a].Length; i++) { if (i > 0) b.Append(','); b.Append(TelAjNum(d[a][i])); }
                                b.Append(']');
                            }
                            return b.Append('}').ToString();
                        }
                    }
                }
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "una fila de los ajustes para el telefono", ex); }
            return "{\"k\":\"x\"}";
        }

        // ---------------------------------------------------------------- la prueba del monitor, EN EL TELEFONO
        private sealed class TelMon { public ModoPantalla Nuevo, Antes; public long Hasta; public string Quien; }
        private static TelMon telMon;
        internal static string TelMonJson()
        {
            TelMon m = telMon;
            if (m != null)
            {
                int seg = Math.Max(0, (int)((m.Hasta - Environment.TickCount64 + 999) / 1000));
                return "\"mon\":{\"on\":true,\"que\":\"monitor\",\"titulo\":\"¿Se ve bien?\",\"seg\":" + seg + ",\"texto\":" + TelAjS("La pantalla de la rocola está en " + m.Nuevo.Ancho + " × " + m.Nuevo.Alto + " a " + m.Nuevo.Hz + " Hz. Si se ve bien, confírmalo; si no o nadie contesta, vuelve sola a la de antes.") + "}";
            }
            TelSal ts = telSal;
            if (ts != null)
            {
                int seg = Math.Max(0, (int)((ts.Hasta - Environment.TickCount64 + 999) / 1000));
                return "\"mon\":{\"on\":true,\"que\":\"salida\",\"titulo\":\"¿Se oye bien?\",\"seg\":" + seg + ",\"texto\":" + TelAjS("La rocola ya suena por la salida nueva. Si se oye bien, confírmalo; si no o nadie contesta, vuelve sola a la de antes (y se reabre otra vez).") + "}";
            }
            return "\"mon\":{\"on\":false}";
        }
        // ---------------------------------------------------------------- la prueba de una SALIDA DE SONIDO, EN EL TELEFONO
        // El telefono pide el cambio (RocolaOs.EligeSalida deja la prueba en rocola_salida_prueba.txt con «telefono=NOMBRE» y la rocola se reabre conservando el estado). Al volver
        // (RocolaOsLatidoSalida) la pregunta NO sale en la pantalla de la rocola: sale aqui, 15 s; «Si» la confirma, «No» o nadie vuelve a la de antes y reabre (las mismas
        // protecciones de hoy: ademas, a los 3 arranques sin contestar vuelve sola).
        private sealed class TelSal { public RocolaOs.PruebaSalida P; public long Hasta; }
        private static TelSal telSal;
        internal void TelSalidaInicia(RocolaOs.PruebaSalida p)
        {
            telSal = new TelSal { P = p, Hasta = Environment.TickCount64 + RocolaOs.SalidaPruebaSegundos * 1000L };
            RocolaOs.Apunta(RocolaOs.NombreSalida, "prueba de " + p.Nueva + " pedida desde el telefono «" + p.Telefono + "»: «¿Se oye bien?» en el telefono, " + RocolaOs.SalidaPruebaSegundos + " s");
        }
        private void TelSalResuelve(bool bien)
        {
            TelSal t = telSal; if (t == null) return;
            telSal = null;
            if (RocolaOs.Cerrandose) return;
            if (bien)
            {
                RocolaOs.BorraPruebaSalida();
                RocolaOs.Apunta(RocolaOs.NombreSalida, "confirmada desde el telefono: " + t.P.Nueva + ", para siempre");
                return;
            }
            string err;
            if (!RocolaOs.GuardaSalida(t.P.Antes, out err)) { RocolaOs.Apunta(RocolaOs.NombreSalida, "no se pudo volver a " + t.P.Antes + ": " + err); return; }
            RocolaOs.BorraPruebaSalida();
            RocolaOs.Apunta(RocolaOs.NombreSalida, "sin confirmar " + t.P.Nueva + " (desde el telefono): vuelve a " + t.P.Antes);
            RocolaOs.ReabreConservando("la salida de sonido de antes (la nueva no se confirmo en el telefono)");
        }
        private string TelMonProbar(string quien)
        {
            if (telMon != null) return "Ya hay una prueba en marcha.";
            IModosPantalla m = UnicaMonM(); List<List<ModoPantalla>> grupos = UnicaMonGrupos();
            if (m == null || grupos.Count == 0) return UnicaMonNoVa() ?? "No hay modos que probar.";
            int g, h; UnicaMonSel(grupos, out g, out h);
            ModoPantalla nuevo = grupos[g][h], antes = m.Actual;
            if (nuevo.Clave == antes.Clave) return "Ese modo ya está puesto.";
            string err;
            if (!RocolaOs.CambiaModoPantalla(nuevo.Indice, out err)) { unicaMonEstado = "No se pudo poner " + nuevo.Clave + ": " + err; UnicaMonEligeActual(UnicaMonGrupos()); return unicaMonEstado; }
            UnicaMonEligeActual(UnicaMonGrupos());
            telMon = new TelMon { Nuevo = nuevo, Antes = antes, Hasta = Environment.TickCount64 + RocolaOs.PantallaPruebaSegundos * 1000L, Quien = quien };
            RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + quien + "»: prueba de " + nuevo.Clave + " (15 s; si nadie confirma, vuelve a " + antes.Clave + ")");
            return null;
        }
        private void TelMonResuelve(bool bien, string porque)
        {
            TelMon m = telMon; if (m == null) return;
            telMon = null;
            if (bien && !RocolaOs.Cerrandose)
            {
                RocolaOs.GuardaModoPantalla(m.Nuevo.Clave);
                unicaMonEstado = "Guardado: " + m.Nuevo.Ancho + " × " + m.Nuevo.Alto + " a " + m.Nuevo.Hz + " Hz, para siempre.";
                RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + m.Quien + "» confirmo " + m.Nuevo.Clave);
            }
            else
            {
                string e2;
                if (RocolaOs.CambiaModoPantalla(m.Antes.Indice, out e2)) unicaMonEstado = (porque ?? "Nadie confirmó") + ": se volvió a " + m.Antes.Ancho + " × " + m.Antes.Alto + " a " + m.Antes.Hz + " Hz.";
                else unicaMonEstado = "No se pudo volver a " + m.Antes.Clave + ": " + e2;
                RocolaOs.Apunta(RocolaOs.NombrePantalla, "prueba de " + m.Nuevo.Clave + " desde el telefono sin confirmar: vuelve a " + m.Antes.Clave);
            }
            UnicaMonEligeActual(UnicaMonGrupos());
        }

        // el latido (1 s, hilo de la pantalla): la prueba del monitor vence por RELOJ; los ajustes que el telefono dejo abiertos se cierran a los 60 s sin que pregunte
        internal static void RocolaOsTelefonoAjustesLate(Form1 f)
        {
            TelMon m = telMon;
            if (m != null && Environment.TickCount64 >= m.Hasta) { try { f.TelMonResuelve(false, "Nadie confirmó"); } catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "vencer la prueba del monitor", ex); } }
            TelSal ts = telSal;
            if (ts != null && Environment.TickCount64 >= ts.Hasta) { try { f.TelSalResuelve(false); } catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "vencer la prueba de la salida", ex); } }
            if (telAjCache.Count > 0 && Environment.TickCount64 - telAjUltimaMs > TelAjOciosoMs) { try { f.TelAjCierra(); } catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "cerrar los ajustes del telefono", ex); } }
        }

        // lo que hace la ventana al cerrarse con cada seccion y hoja que el telefono abrio
        private void TelAjSale(string sid, string h)
        {
            TelAjVista v;
            if (telAjCache.TryGetValue(sid + "|h:" + h, out v) && v.Hoja != null && v.Hoja.AlSalir != null) { try { v.Hoja.AlSalir(this); } catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "salir de la hoja «" + h + "»", ex); } }
            telAjCache.Remove(sid + "|h:" + h);
        }
        private void TelAjCierra()
        {
            List<TelAjVista> hojas = new List<TelAjVista>(telAjCache.Values);
            foreach (TelAjVista v in hojas) if (v.Hoja != null && v.Hoja.AlSalir != null) { try { v.Hoja.AlSalir(this); } catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "salir de una hoja", ex); } }
            foreach (string sid in new List<string>(telAjSecciones))
            {
                UnicaSeccion s = TelAjSeccion(sid);
                if (s != null && s.AlCerrar != null) { try { s.AlCerrar(this); } catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "cerrar la seccion «" + sid + "»", ex); } }
            }
            telAjCache.Clear(); telAjSecciones.Clear();
            if (telAjHubo) { telAjHubo = false; try { SaveConfigPrefsDetras(); } catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "guardar los ajustes del telefono", ex); } }
        }

        // ---------------------------------------------------------------- las ordenes (hilo de la pantalla)
        private static int TelAjInt(Dictionary<string, string> q, string k, int pordefecto)
        {
            string v; int x;
            return q.TryGetValue(k, out v) && int.TryParse(v, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out x) ? x : pordefecto;
        }
        private static string TelAjTx(Dictionary<string, string> q, string k) { string v; return q.TryGetValue(k, out v) ? v : ""; }

        // «api/ajustes/...»: devuelve el pedazo de JSON de la respuesta, o null con el codigo y el motivo
        internal string RocolaOsTelefonoAjustesOrden(string nombre, string orden, Dictionary<string, string> q, out int codigo, out string mal, out Action despues)
        {
            codigo = 200; mal = null; despues = null;
            telAjUltimaMs = Environment.TickCount64;
            string que = orden.Length > 11 ? orden.Substring(11) : "";   // despues de «api/ajustes»
            if (que.StartsWith("/", StringComparison.Ordinal)) que = que.Substring(1);
            string sid = TelAjTx(q, "s"), h = TelAjTx(q, "h"); int p = TelAjInt(q, "p", 0);
            if (que.Length == 0) return TelAjIndice();
            if (que == "papelera") return TelAjPapelera();
            if (que == "papelera/vacia") return TelAjPapeleraVacia(TelAjInt(q, "confirmo", 0) == 1, out codigo, out mal);   // (la 57) vaciarla desde el telefono, con la misma pregunta de la rocola
            if (que == "cierra") { TelAjCierra(); return "\"aj\":{\"cerrado\":true}"; }
            if (que == "monitor")
            {
                string acc = TelAjTx(q, "acc");
                if (telMon == null && telSal == null) { codigo = 409; mal = "No hay ninguna prueba en marcha."; return null; }
                if (telMon != null) TelMonResuelve(acc == "si", acc == "si" ? null : "No se veía bien"); else TelSalResuelve(acc == "si");
                return "\"aj\":{\"monitor\":true}";
            }
            if (que == "sal") { TelAjSale(sid, h); return "\"aj\":{\"salio\":true}"; }

            string m;
            TelAjVista v = TelAjVistaDe(sid, p, h, que == "ver" && TelAjInt(q, "fresco", 0) == 1, out m);
            if (v == null) { codigo = 404; mal = m; return null; }
            if (que == "ver") return TelAjVistaJson(v, TelMonJson());

            int t = TelAjInt(q, "t", -1), f = TelAjInt(q, "f", -1);
            if (t < 0 || t >= v.T.Length || v.T[t] == null || v.T[t].Filas == null || f < 0 || f >= v.T[t].Filas.Length) { codigo = 409; mal = "Esa pantalla cambió. Vuelve a mirar."; return null; }
            UnicaFila fila = v.T[t].Filas[f];
            string quien = "«" + nombre + "»: ajuste " + v.S.Nombre + (v.H.Length > 0 ? " › " + (v.Hoja != null ? v.Hoja.Titulo : v.H) : "");

            if (que == "pon")
            {
                UnicaMando mando = fila as UnicaMando;
                if (mando == null || fila.Oculta || mando.Nombre != TelAjTx(q, "n")) { codigo = 409; mal = "Ese mando cambió. Vuelve a mirar."; return null; }
                bool interruptor = mando is UnicaFilaInterruptor || mando is UnicaFilaInterruptorAviso;
                string motivo = TelAjMotivoDe(mando);
                if (motivo != null) { codigo = 409; mal = motivo; return null; }
                int val = TelAjInt(q, "v", int.MinValue);
                if (val == int.MinValue) { codigo = 400; mal = "Falta el valor."; return null; }
                if (interruptor) val = val != 0 ? 1 : 0;
                else if (mando is UnicaFilaEleccion) { int n = ((UnicaFilaEleccion)mando).Opciones.Length; if (val < 0 || val >= n) { codigo = 400; mal = "Esa opción no existe."; return null; } }
                else
                {
                    UnicaFilaDeslizador d = (UnicaFilaDeslizador)mando; int min = d.Min, max = d.Max;
                    try { if (d.MinFn != null) min = d.MinFn(); } catch { }
                    try { if (d.MaxFn != null) max = d.MaxFn(); } catch { }
                    int paso = Math.Max(1, d.Paso);
                    val = Math.Max(min, Math.Min(max, min + (int)Math.Round((val - min) / (double)paso) * paso));
                }
                telAjConfirma = (a, b2, c2) => false;
                try { mando.Establece(val); telAjHubo = true; if (mando.ClaveConfig != null) SaveConfigPrefsDetras(); }   // (lo de rocola_config.txt lo guarda la ventana al cerrarse: aqui, al momento)
                finally { telAjConfirma = null; }
                RocolaOs.Apunta(RocolaOsTelefono.Nombre, quien + " › " + mando.Nombre + " = " + val);
                if (v.Recon) v = TelAjVistaDe(sid, p, h, true, out m) ?? v;
                return TelAjVistaJson(v, TelMonJson());
            }
            if (que == "lista")
            {
                UnicaFilaLista fl = fila as UnicaFilaLista;
                if (fl == null || fl.Pon == null || TelAjListaSoloMirar(sid, v.T[t].Titulo)) { codigo = 409; mal = "Esa lista solo se mira desde el teléfono."; return null; }
                int i = TelAjInt(q, "i", -1);
                if (i < 0 || i >= Math.Max(1, fl.Filas)) { codigo = 400; mal = "Ese renglón no existe."; return null; }
                telAjConfirma = (a, b2, c2) => false;
                try { fl.Pon(i); telAjHubo = true; }
                finally { telAjConfirma = null; }
                RocolaOs.Apunta(RocolaOsTelefono.Nombre, quien + " › lista, renglon " + (i + 1));
                if (v.Recon) v = TelAjVistaDe(sid, p, h, true, out m) ?? v;
                return TelAjVistaJson(v, TelMonJson());
            }
            if (que == "boton")
            {
                UnicaFilaBotones fb = fila as UnicaFilaBotones;
                int bi = TelAjInt(q, "b", -1);
                if (fb == null || fila.Oculta || bi < 0 || bi >= fb.Botones.Length) { codigo = 409; mal = "Ese botón cambió. Vuelve a mirar."; return null; }
                UnicaBoton bt = fb.Botones[bi]; string tx = bt.Ahora;
                if (tx != TelAjTx(q, "l")) { codigo = 409; mal = "Ese botón cambió. Vuelve a mirar."; return null; }
                string clase = TelAjClase(tx);
                if (clase == null) { codigo = 403; mal = "Eso solo se hace en la rocola."; return null; }
                bool gris = false; try { gris = bt.Gris != null && bt.Gris(); } catch { }
                if (gris) { codigo = 409; mal = "Ahora no se puede."; return null; }
                bool confirmo = TelAjInt(q, "confirmo", 0) == 1;

                if (clase == "mon")
                {
                    string e = TelMonProbar(nombre);
                    if (e != null) { codigo = 409; mal = e; return null; }
                    return TelAjVistaJson(v, TelMonJson());
                }
                if (clase == "abre" || clase == "vuelve") { telAjConfirma = (a, b2, c2) => false; try { bt.Accion(); } finally { telAjConfirma = null; } }
                else if (clase == "ok")
                {
                    telAjConfirma = (a, b2, c2) => false;
                    try { bt.Accion(); telAjHubo = true; } finally { telAjConfirma = null; }
                    RocolaOs.Apunta(RocolaOsTelefono.Nombre, quien + " › «" + tx + "»");
                }
                else if (clase.StartsWith("aviso:", StringComparison.Ordinal))
                {
                    if (!confirmo) return TelAjVistaJson(v, "\"pregunta\":{\"t\":" + TelAjS(tx) + ",\"x\":" + TelAjS(clase.Substring(6)) + ",\"si\":\"Sí\"}");
                    telAjConfirma = (a, b2, c2) => false;
                    try { bt.Accion(); } finally { telAjConfirma = null; }
                    RocolaOs.Apunta(RocolaOsTelefono.Nombre, quien + " › «" + tx + "» (confirmado en el telefono)");
                }
                else if (clase == "salida")
                {
                    if (!confirmo) return TelAjVistaJson(v, "\"pregunta\":{\"t\":" + TelAjS("¿Cambiar la salida de sonido?") + ",\"x\":" + TelAjS("La rocola se cierra y vuelve en unos segundos por la otra salida (conserva créditos, cola y lo que suena). Cuando vuelva te pregunto aquí «¿Se oye bien?»: si no confirmas en " + RocolaOs.SalidaPruebaSegundos + " s, vuelve sola a la de antes.") + ",\"si\":\"Sí, cambiar\"}");
                    UnicaBoton b4 = bt; string quien4 = quien + " › «" + tx + "» (confirmado en el telefono)", nom4 = nombre;
                    despues = () => RocolaOs.Encarga("telefono:salida", () =>
                    {
                        RocolaOs.Apunta(RocolaOsTelefono.Nombre, quien4);
                        TelAjQuien = nom4; telAjConfirma = (a, b2, c2) => false;
                        try { b4.Accion(); }
                        catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "cambiar la salida desde el telefono", ex); }
                        finally { telAjConfirma = null; TelAjQuien = null; }
                    });
                    return TelAjVistaJson(v, "\"hecho\":true");
                }
                else if (clase == "texto")
                {
                    // los campos de texto de la rocola salen en el telefono: se corre la accion una vez por pregunta; cada respuesta (x0, x1...) se valida con lo del dialogo de hoy
                    List<string> resp = new List<string>();
                    for (int xi = 0; xi < 4; xi++) { string rx; if (q.TryGetValue("x" + xi, out rx)) resp.Add(rx); else break; }
                    int n = 0; string[] pend = null; string errT = null;
                    telAjTexto = (ti, tx2, ini, si, noVale) =>
                    {
                        if (n < resp.Count)
                        {
                            string e = null; try { e = noVale(resp[n]); } catch { }
                            if (e == null) return resp[n++].Trim();
                            errT = e;
                        }
                        pend = new[] { ti, tx2, ini, si, n.ToString(CultureInfo.InvariantCulture) };
                        return null;
                    };
                    telAjConfirma = (a, b2, c2) => false;
                    try { bt.Accion(); }
                    finally { telAjTexto = null; telAjConfirma = null; }
                    if (pend != null)
                        return TelAjVistaJson(v, "\"pregunta\":{\"campo\":true,\"t\":" + TelAjS(pend[0]) + ",\"x\":" + TelAjS(pend[1]) + ",\"ini\":" + TelAjS(pend[2]) + ",\"si\":" + TelAjS(pend[3]) + ",\"n\":" + pend[4] + ",\"err\":" + TelAjS(errT) + "}");
                    telAjHubo = true;
                    RocolaOs.Apunta(RocolaOsTelefono.Nombre, quien + " › «" + tx + "»");
                }
                else if (clase == "conf")
                {
                    if (!confirmo)
                    {
                        // la rocola pregunta lo que pregunta en Ctrl+F3; aqui la pregunta sale en el telefono y la accion no se hace todavia
                        string[] pre = null;
                        telAjConfirma = (a, b2, c2) => { pre = new[] { a, b2, c2 }; return false; };
                        try { bt.Accion(); } finally { telAjConfirma = null; }
                        if (pre == null) { codigo = 409; mal = "Ahora no se puede."; return null; }
                        return TelAjVistaJson(v, "\"pregunta\":{\"t\":" + TelAjS(pre[0]) + ",\"x\":" + TelAjS(pre[1]) + ",\"si\":" + TelAjS(pre[2]) + "}");
                    }
                    // confirmada: se hace DESPUES de contestar (reabrir y reiniciar cierran el programa)
                    UnicaBoton b3 = bt; string quien2 = quien + " › «" + tx + "» (confirmado en el telefono)";
                    despues = () => RocolaOs.Encarga("telefono:ajuste-confirmado", () =>
                    {
                        RocolaOs.Apunta(RocolaOsTelefono.Nombre, quien2);
                        telAjConfirma = (a, b2, c2) => true;
                        try { b3.Accion(); }
                        catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "lo confirmado en el telefono", ex); }
                        finally { telAjConfirma = null; }
                    });
                    return TelAjVistaJson(v, "\"hecho\":true");
                }
                if (v.Recon) v = TelAjVistaDe(sid, p, h, true, out m) ?? v;
                return TelAjVistaJson(v, TelMonJson());
            }
            codigo = 404; mal = "No existe."; return null;
        }

        // (la 57) «Vaciar la papelera» desde el telefono: lo mismo que el boton del gestor de Archivos (solo lo de los datos; lo de la
        // musica se va solo a los 30 dias) y la misma pregunta. Sin confirmo=1 solo devuelve la pregunta; con confirmo=1 borra en otro hilo.
        private static volatile bool telPapVaciando;
        private string TelAjPapeleraVacia(bool confirmo, out int codigo, out string mal)
        {
            codigo = 200; mal = null;
            if (telPapVaciando) { codigo = 409; mal = "Ya se está vaciando."; return null; }
            List<RocolaOsTirado> todo, deDatos;
            try { todo = RocolaOsPapelera.Lista(); deDatos = todo.FindAll(x => x.Musica == null); }
            catch { codigo = 409; mal = "No se pudo leer la papelera."; return null; }
            if (deDatos.Count == 0) { codigo = 409; mal = todo.Count == 0 ? "La papelera ya está vacía." : "Lo que queda es música: se borra sola a los " + RocolaOsPapelera.Dias + " días."; return null; }
            long b = 0; foreach (RocolaOsTirado t in deDatos) b += t.Bytes;
            if (!confirmo)
                return "\"aj\":{\"pregunta\":{\"t\":" + TelAjS("¿Vaciar la papelera?") + ",\"x\":" + TelAjS("Se borra todo lo de la papelera (" + deDatos.Count + (deDatos.Count == 1 ? " cosa, " : " cosas, ") + RocolaOsArchivos.Medida(b) + ").\nNo se puede deshacer.") + ",\"si\":\"Sí, vaciar\"}}";
            telPapVaciando = true;
            RocolaOs.Hilo("papelera-vacia-tel", delegate
            {
                try
                {
                    string err; int n = RocolaOsPapelera.Vacia(out err);
                    RocolaOs.Apunta(RocolaOsArchivos.Nombre, "papelera vaciada desde el teléfono: " + n + (err != null ? " (" + err + ")" : ""));
                }
                catch (Exception ex) { RocolaOs.Apunta(RocolaOsArchivos.Nombre, "papelera: no se pudo vaciar desde el teléfono: " + ex.Message); }
                finally { telPapVaciando = false; }
            });
            return "\"aj\":{\"vaciando\":true}";
        }

        private string TelAjPapelera()
        {
            StringBuilder b = new StringBuilder("\"aj\":{\"papelera\":[");
            try
            {
                List<RocolaOsTirado> l = RocolaOsPapelera.Lista();
                int n = 0;
                foreach (RocolaOsTirado t in l)
                {
                    if (n >= 60) break;
                    if (n++ > 0) b.Append(',');
                    b.Append("{\"n\":").Append(TelAjS(t.Llave ? "(un archivo de llave)" : t.Nombre)).Append(",\"carpeta\":").Append(TelB(t.Carpeta)).Append(",\"mb\":").Append(TelAjNum(t.Bytes / 1048576.0))
                        .Append(",\"cuando\":").Append(TelN(t.Cuando)).Append('}');
                }
                b.Append("],\"total\":").Append(l.Count).Append(",\"dias\":").Append(RocolaOsPapelera.Dias);
            }
            catch { b.Append("],\"total\":0,\"dias\":").Append(RocolaOsPapelera.Dias); }
            // (la 70) las canciones borradas desde el celular van en OTRA papelera: decir «vacia» parecia que se habian perdido
            RocolaOsPapeleraMusica.FotoDisco fd = RocolaOsDueno.RevisaTel ? RocolaOsPapeleraMusica.Foto : null;
            b.Append(",\"musica\":").Append(fd != null && fd.Piezas != null ? fd.Piezas.Count : 0);
            return b.Append('}').ToString();
        }
    }
}
