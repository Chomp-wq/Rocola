// ROCOLA OS (ventana unica de ajustes, encargo TE de sistema-49, 4-12-2026): LA SECCION «TELEFONO» DE CTRL+F3 (peticion del dueno: «en configuracion pon un apartado que diga telefono,
// ahi apareceran un QR...»; la maqueta aprobada OBRA_49/maquetas/telefono/). Va en la columna entre «Equipo» y «Actualizaciones»; su luz: verde con al menos un telefono enlazado y la pagina
// disponible, ambar sin ninguno (o con «Musica desde la app de Spotify» encendida: es lo que el dueno quiere ver), roja si no se pudo abrir el puerto. Dos pestanas:
//   TELEFONOS   a la izquierda el QR grande («Escanealo con la camara de tu telefono», cuanto le queda: 10 min) y «Enlazar otro telefono»; a la derecha la lista de los telefonos enlazados
//               (hasta 5) con su ultima conexion y «Quitar» (pide confirmar), y el estado de «Musica desde la app de Spotify» con «Apagar» (la rocola solo la APAGA: la enciende un telefono)
//   LA DIRECCION la direccion de la rocola en la red del bar y su MAC, si la pagina esta disponible, y para que sirve pedir en el router que a esa MAC le de siempre la misma direccion
//               (si la direccion cambia, el QR nuevo la lleva y volver a enlazar con el MISMO nombre reemplaza el enlace)
// El QR es el de RocolaOs.Qr.cs (puerto de Project Nayuki), dibujado aqui con SkiaSharp: negro sobre blanco con su margen. Sin Rocola OS o con la funcion apagada, la seccion lo dice.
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
        private static readonly Color unicaTelColor = Color.FromArgb(120, 222, 206);
        private static int unicaTelSel;             // el renglon elegido de la lista de telefonos
        private static string unicaTelAviso; private static long unicaTelAvisoHasta;

        // EL QR: un cuadrado blanco con el codigo negro; sin texto no dibuja nada
        internal sealed class UnicaQrPieza : IPieza
        {
            private readonly CajaPieza caja;
            CajaPieza IPieza.Caja { get { return caja; } }
            private string texto; private bool[,] m;
            internal UnicaQrPieza() { caja = new CajaPieza(this, 0, 0); caja.Seleccionable = false; caja.Transparente = true; caja.TabStop = false; caja.BackColor = Color.Transparent; }
            internal string Texto { get { return texto; } }
            internal void Pon(string t)
            {
                if (t == texto) return;
                texto = t; m = null;
                if (!string.IsNullOrEmpty(t)) { try { m = RocolaOsQr.Codifica(t, RocolaOsQr.M); } catch (Exception ex) { RocolaOs.Falla("telefono", "armar el QR", ex); } }
                caja.Invalidate();
            }
            void IPieza.PintaContenido(SKCanvas g)
            {
                if (m == null) return;
                int w = caja.Bounds.Width, h = caja.Bounds.Height, n = m.GetLength(0), margen = 3;
                int mod = Math.Max(1, Math.Min(w, h) / (n + 2 * margen)), lado = mod * (n + 2 * margen);
                int x0 = (w - lado) / 2, y0 = (h - lado) / 2;
                using (SKPaint b = PinturaXp.Pincel(Color.White)) g.DrawRect(new SKRect(x0, y0, x0 + lado, y0 + lado), b);
                using (SKPaint o = PinturaXp.Pincel(Color.Black))
                    for (int y = 0; y < n; y++)
                        for (int x = 0; x < n; x++)
                            if (m[y, x]) g.DrawRect(new SKRect(x0 + (x + margen) * mod, y0 + (y + margen) * mod, x0 + (x + margen + 1) * mod, y0 + (y + margen + 1) * mod), o);
            }
        }

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsUnicaRegistraTelefono()
        {
            UnicaRegistra(new UnicaSeccion
            {
                Id = "telefono", Nombre = "Teléfono", Orden = 72, Color = unicaTelColor,
                Subtitulo = "Enlaza tu teléfono para poner música desde la app de Spotify, subir el volumen y más.",
                Pestanas = new[] { "Teléfonos", "La dirección", "Pedir música", "Más funciones" },   // (la 55, claude/55-telefono) la cuarta: F35, B29, T1 y T2
                ColorVivo = () => UnicaTelLuz() == 2 ? Color.FromArgb(255, 120, 120) : UnicaTelLuz() == 1 ? Color.FromArgb(255, 196, 96) : Color.FromArgb(120, 230, 165),
                Tarjetas = (f, u, p) => f.UnicaTelTarjetas(u, p),
                AlCerrar = f => RocolaOsTelefono.AnulaProvisionalDeLaRocola(),   // (T12b: el QR no sigue vigente con la ventana cerrada: nadie lo esta viendo; la 55, T2: el que pidio un telefono sigue)
            });
        }

        // (la 65) cinco renglones; si por una lectura fallida quedaron mas enlazados (RocolaOsTelefono.Carga), los que haya: que se vean y se puedan quitar
        internal static int UnicaTelRenglones { get { return Math.Max(RocolaOsTelefono.Maximo, RocolaOsTelefono.Cuantos); } }
        private static bool UnicaTelFunciona { get { return RocolaOs.Activo && RocolaOs.Encendida(RocolaOsTelefono.Nombre); } }
        // 0 verde, 1 ambar, 2 rojo
        private static int UnicaTelLuz()
        {
            if (!UnicaTelFunciona) return 1;
            if (RocolaOsTelefonoServidor.Error != null) return 2;
            if (RocolaOsMusicaCasa.Encendida || RocolaOsTelefono.Cuantos == 0) return 1;
            return 0;
        }

        private static string UnicaTelCuando(long unix)
        {
            if (unix <= 0) return "nunca";
            DateTime t = DateTimeOffset.FromUnixTimeSeconds(unix).LocalDateTime, hoy = DateTime.Now.Date;
            string hora = t.ToString("HH:mm", CultureInfo.InvariantCulture);
            if (t.Date == hoy) return "hoy " + hora;
            if (t.Date == hoy.AddDays(-1)) return "ayer " + hora;
            string[] mes = { "ene", "feb", "mar", "abr", "may", "jun", "jul", "ago", "sep", "oct", "nov", "dic" };
            return t.Day.ToString(CultureInfo.InvariantCulture) + " " + mes[t.Month - 1] + " " + hora;
        }
        private static string UnicaTelMinSeg(int seg) { return (seg / 60).ToString(CultureInfo.InvariantCulture) + ":" + (seg % 60).ToString("00", CultureInfo.InvariantCulture); }

        private UnicaTarjeta[] UnicaTelTarjetas(UnicaCtx u, int pestana)
        {
            if (!UnicaTelFunciona)
                return new[] { UnicaTarjeta.Nueva("EL TELÉFONO", unicaTelColor, -1, UnicaFilas.Texto(() => RocolaOs.Activo ? "La función del teléfono está apagada (telefono=0 en rocola_os.txt)." : "El teléfono necesita Rocola OS encendido.", () => UnicaLuz.Aviso)) };
            if (pestana == 1) return UnicaTelTarjetasDireccion(u);
            if (pestana == 3) return UnicaTel55Tarjetas(u);   // (la 55, claude/55-telefono) RocolaOs.UnicaTelefono55.cs
            if (pestana == 2)
                return new[]
                {
                // (la 55, TF) F12: pedir la musica desde el telefono (apagado de fabrica hasta que el dueno apruebe las capturas)
                    UnicaTarjeta.Nueva("PEDIR MÚSICA DESDE EL TELÉFONO", unicaTelColor, 0,
                        UnicaB.Os("Pedir música desde el teléfono", "Buscar, poner (se crea un crédito y se gasta al instante), mover, saltar, regresar y quitar canciones de la fila. Vale al momento.", RocolaOsTelefonoPedir.Clave, nuevo: true),
                        UnicaFilas.Texto(() => "Lo que se quita de la fila o se salta antes de su mitad vuelve a la rocola como crédito si lo pidió un cliente; lo que puso el teléfono no devuelve nada. El de un encargado pone hasta " + RocolaOsTelefonoPedir.PorMinuto + " canciones por minuto."))
                };
            bool lista55 = RocolaOsTelSeguro.ListaNueva;
            Func<string> urlQr = () => { string pv = RocolaOsTelefono.ProvisionalPlana; return pv == null ? null : RocolaOsTelefono.UrlDeEnlace(pv); };
            return new[]
            {
                UnicaTarjeta.Nueva("ENLAZAR UN TELÉFONO", unicaTelColor, 0,
                    UnicaTel55Quien(),   // (la 55, T2: solo con telefono_roles; si no, no ocupa sitio)
                    UnicaFilas.ConCondicion(UnicaFilas.Pieza(188, ancho =>
                    {
                        // la primera vez que se ENSENA la seccion en esta sesion ya hay un QR esperando (con menos de 5 telefonos y con red). Aqui, y no al
                        // armar las tarjetas: la busqueda, el celular y «de fabrica» tambien las arman y nadie ve ese QR (la 59, dueno-f3-b5)
                        if (!RocolaOsTelefono.HuboQr && RocolaOsTelefono.Cuantos < RocolaOsTelefono.Maximo && RocolaOsTelefono.Direccion != null) { string m; RocolaOsTelefono.NuevaProvisional(out m); }
                        UnicaQrPieza q = new UnicaQrPieza();
                        Action sube = () => { string t = null; try { t = urlQr(); } catch { } bool ve = t != null; q.Pon(t); ((IPieza)q).Caja.Visible = ve; };
                        return new UnicaPiezaViva { Pieza = q, Refresca = sube };
                    }, 8), () => urlQr() == null),
                    UnicaFilas.Texto(() =>
                    {
                        if (urlQr() != null) return "Escanéalo con la cámara de tu teléfono (la del teléfono, no una app). Caduca en " + UnicaTelMinSeg(RocolaOsTelefono.SegundosProvisional) + " y sirve una sola vez.";
                        if (RocolaOsTelefono.Direccion == null) return "La rocola no tiene red: sin ella no se puede enlazar un teléfono.";
                        int van = RocolaOsTelefono.Cuantos, caben = RocolaOsTelefono.Maximo;
                        if (van >= caben) return "Ya hay " + van + " teléfonos enlazados. Quita " + (van == caben ? "uno" : (van - caben + 1).ToString()) + " para enlazar otro.";
                        return RocolaOsTelefono.HuboQr ? "El QR caducó. Toca «Enlazar otro teléfono» para uno nuevo." : "Toca «Enlazar otro teléfono» para ver el QR.";
                    }, () => urlQr() != null ? UnicaLuz.Ninguna : UnicaLuz.Aviso),
                    UnicaFilas.Botones(UnicaFilas.Boton("Enlazar otro teléfono", () =>
                    {
                        string motivo; string k = RocolaOsTelefono.NuevaProvisional(out motivo);
                        unicaTelAviso = k == null ? motivo : null; unicaTelAvisoHasta = Environment.TickCount64 + 8000;
                        if (k != null) RocolaOs.Apunta("telefono", "un QR nuevo para enlazar un telefono (dura 10 minutos y sirve una vez)");
                    }, () => !UnicaTelFunciona || RocolaOsTelefono.Direccion == null || RocolaOsTelefono.Cuantos >= RocolaOsTelefono.Maximo)),
                    UnicaAviso(() => unicaTelAviso != null && Environment.TickCount64 < unicaTelAvisoHasta ? unicaTelAviso : null)),
                UnicaTarjeta.Nueva("TELÉFONOS ENLAZADOS", unicaTelColor, 1,
                    lista55 ? UnicaTel55Lista() : UnicaFilas.Lista(UnicaTelRenglones, () =>
                    {
                        List<string[]> l = new List<string[]>();
                        foreach (RocolaOsTelefonoEnlazado t in RocolaOsTelefono.Lista()) l.Add(new[] { t.Nombre, UnicaTelCuando(t.Ultima) });
                        return l;
                    }, () => unicaTelSel, i => unicaTelSel = i),   // (la 55, T1 y T2: la de dos renglones solo si estan en uso)
                    UnicaFilas.Texto(() => lista55 ? UnicaTel55Nota() : RocolaOsTelefono.Cuantos == 0 ? "Ninguno todavía. Escanea el QR con tu teléfono." : "A la derecha, su última conexión. Para volver a enlazar un teléfono, usa el mismo nombre."),
                    UnicaFilas.Botones(UnicaFilas.Boton("Quitar el teléfono elegido…", () => UnicaTelQuita(u), () => RocolaOsTelefono.Cuantos == 0))),
                UnicaTarjeta.Nueva("MÚSICA DESDE LA APP DE SPOTIFY", unicaTelColor, 1,
                    UnicaFilas.Texto(() =>
                    {
                        if (!RocolaOsMusicaCasa.Encendida) return "Apagada. Solo un teléfono enlazado la enciende (desde su página). Cada vez que se abre la rocola empieza apagada.";
                        long min = Math.Max(0, (Environment.TickCount64 - RocolaOsMusicaCasa.DesdeMs) / 60000);
                        return "ENCENDIDA desde «" + RocolaOsMusicaCasa.Quien + "» hace " + (min < 1 ? "menos de 1 min" : min + " min") + ". Lo que se ponga desde la app de Spotify suena sin créditos.";
                    }, () => RocolaOsMusicaCasa.Encendida ? UnicaLuz.Aviso : UnicaLuz.Ninguna),
                    UnicaFilas.Botones(UnicaFilas.Boton("Apagar", () => RocolaOsMusicaCasa.Apaga("desde la rocola (Ctrl+F3 -> Teléfono)"), () => !RocolaOsMusicaCasa.Encendida))),
            };
        }

        private void UnicaTelQuita(UnicaCtx u)
        {
            RocolaOsTelefonoEnlazado[] l = RocolaOsTelefono.Lista();
            if (l.Length == 0) return;
            int i = Math.Max(0, Math.Min(l.Length - 1, unicaTelSel));
            RocolaOsTelefonoEnlazado t = l[i];
            if (!RocolaOsConfirma(UnicaVentanaCtx(u), "¿Quitar el teléfono «" + t.Nombre + "»?",
                "Dejará de poder mandar la rocola.\nPara volver a enlazarlo hará falta escanear un QR nuevo.", "Sí, quitar")) return;
            if (RocolaOsTelefono.Quita(t.Hash)) { unicaTelSel = 0; u.Cambio(); }
        }

        private UnicaTarjeta[] UnicaTelTarjetasDireccion(UnicaCtx u)
        {
            return new[]
            {
                UnicaTarjeta.Nueva("LA DIRECCIÓN DE LA ROCOLA", unicaTelColor, 0,
                    UnicaFilas.Texto(() => { string d = RocolaOsTelefono.Direccion; return d == null ? "La rocola no tiene red (cable)." : "Dirección: " + RocolaOsTelefono.Base; }, () => RocolaOsTelefono.Direccion == null ? UnicaLuz.Aviso : UnicaLuz.Ninguna),
                    UnicaFilas.Texto(() => { string m = RocolaOsTelefono.Mac; return m == null ? null : "MAC: " + m; }),
                    UnicaFilas.Texto(() => "Para que el icono del teléfono no deje de funcionar, pide en el router que a esta MAC le dé siempre la misma dirección."),
                    UnicaFilas.Texto(() => "Si la dirección cambia, el icono deja de abrir: escanea un QR nuevo y enlaza el teléfono con el mismo nombre (reemplaza el enlace anterior).")),
                UnicaTarjeta.Nueva("LA PÁGINA", unicaTelColor, 1,
                    UnicaFilas.Texto(() =>
                    {
                        if (RocolaOsTelefonoServidor.Error != null) return "No se pudo abrir el puerto " + RocolaOsTelefono.Puerto + ": " + RocolaOsTelefonoServidor.Error;
                        if (RocolaOsTelefonoServidor.Escuchando) return "Disponible en el puerto " + RocolaOsTelefono.Puerto + ", solo para la red del bar.";
                        return "Cerrada: se abre sola cuando hay un teléfono enlazado o un QR a la vista.";
                    }, () => RocolaOsTelefonoServidor.Error != null ? UnicaLuz.Aviso : RocolaOsTelefonoServidor.Escuchando ? UnicaLuz.Bien : UnicaLuz.Ninguna),
                    UnicaFilas.Texto(() => "Con «http://» lo que viaja por el WiFi del bar no va cifrado: quien escuche esa red podría ver la llave de tu teléfono. Cuida la clave del WiFi."),
                    UnicaFilas.Texto(() => RocolaOsTelSeguro.RolesActiva
                        ? "El teléfono del dueño hace casi todo lo de esta ventana, pide música y sube canciones. El de un encargado solo pone canciones. Quitar teléfonos se hace en la rocola."
                        : "Un teléfono enlazado hace casi todo lo de esta ventana, pide música y sube canciones. Enlazar y quitar teléfonos se hace en la rocola.")),
            };
        }
    }
}
