// LA 55, X5 (15-12-2026): la pestana «Respaldo» de Ctrl+F3 -> Equipo, junto a «Hora y reinicio» (la maqueta x5-*.png de
// Pruebas/RocolaOs/maquetas-pendiente/). SOLO con la clave respaldo_usb encendida: apagada, la seccion Equipo es la de siempre (las mismas
// tres pestanas, el mismo objeto). Izquierda, «RESPALDO COMPLETO»: para que sirve, la memoria puesta, «Guardar en la memoria USB» y «Traer de
// la memoria USB…» (en gris con el motivo si no hay memoria), y lo que paso. Derecha, «LO QUE LLEVA», «NO LLEVA» y «AL TRAER UN RESPALDO».
// Todo lo hace RocolaOs.Dueno55Respaldo.cs en un hilo de fondo; la pregunta antes de traer es la de siempre (RocolaOsConfirma).
using System;

namespace Rocola
{
    public partial class Form1
    {
        private static UnicaSeccion unicaEquipoOriginal;

        // (en el Arranca de «dueno» y al cambiar la clave) pone o quita la pestana «Respaldo»
        internal static void RocolaOsUnicaRespaldoRegistra()
        {
            try
            {
                UnicaSeccion eq = null;
                lock (unicaCerrojo) eq = unicaSecciones.Find(x => x.Id == "equipo");
                if (eq == null) return;
                if (unicaEquipoOriginal == null) unicaEquipoOriginal = eq;
                UnicaSeccion o = unicaEquipoOriginal;
                if (!RocolaOsDueno.Respaldo) { if (eq != o) UnicaRegistra(o); return; }
                if (eq != o) return;   // ya esta puesta
                string[] pes = new string[o.NumPestanas + 1];
                if (o.Pestanas != null) Array.Copy(o.Pestanas, pes, o.Pestanas.Length);
                int mia = pes.Length - 1;
                pes[mia] = "Respaldo";
                Func<Form1, UnicaCtx, int, UnicaTarjeta[]> antes = o.Tarjetas;
                UnicaRegistra(new UnicaSeccion
                {
                    Id = o.Id, Nombre = o.Nombre, NombreCorto = o.NombreCorto, Subtitulo = o.Subtitulo, Orden = o.Orden, Color = o.Color, ColorVivo = o.ColorVivo,
                    Pestanas = pes, Hojas = o.Hojas, Hoja = o.Hoja, AlCerrar = o.AlCerrar,
                    Tarjetas = (f, u, p) => p == mia ? f.UnicaRespaldoTarjetas(u) : antes(f, u, p),
                });
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsDueno.Bitacora, "la pestana «Respaldo»", ex); }
        }

        private UnicaTarjeta[] UnicaRespaldoTarjetas(UnicaCtx u)
        {
            Form1 f = this;
            return new[]
            {
                UnicaTarjeta.Nueva("RESPALDO COMPLETO", unicaEqAzul, 0,
                    UnicaFilas.Texto(() => "Guarda en una memoria USB todo lo que la rocola ha aprendido y tus ajustes. Si un día se daña el disco o cambias de computadora, lo traes de vuelta y sigue igual: sin volver a medir las canciones."),
                    UnicaFilas.Texto(() =>
                    {
                        RocolaOsMemoriaUsb m = RocolaOsGuardaUsb.Elegida();
                        if (m == null) return null;
                        return "Memoria puesta: «" + m.Nombre + "», " + m.Formato + ".";
                    }, () => RocolaOsGuardaUsb.Elegida() != null && RocolaOsGuardaUsb.Elegida().Motivo == null ? UnicaLuz.Bien : UnicaLuz.Aviso),
                    UnicaFilas.Botones(UnicaFilas.Boton(() => RocolaOsRespaldoUsb.Corriendo ? "Trabajando…" : "Guardar en la memoria USB", () => { RocolaOsRespaldoUsb.EmpiezaGuardar(); },
                        () => RocolaOsRespaldoUsb.Corriendo || RocolaOsRespaldoUsb.NoSePuede() != null)),
                    UnicaFilas.ConCondicion(UnicaFilas.Botones(UnicaFilas.Boton("Traer de la memoria USB…", () => { RocolaOsRespaldoUsb.EmpiezaTraer(false); },
                        () => RocolaOsRespaldoUsb.Corriendo || RocolaOsRespaldoUsb.NoSePuede() != null)), () => RocolaOsRespaldoUsb.listo != null),
                    // con un respaldo ya comprobado y copiado: la pregunta
                    UnicaFilas.ConCondicion(UnicaFilas.Texto(() =>
                    {
                        RocolaOsRespaldoUsb.Respaldo r = RocolaOsRespaldoUsb.listo;
                        return r == null ? null : "Respaldo guardado " + RocolaOsDueno.Cuando(r.Cuando) + " (" + RocolaOsGuardaUsb.Tam(r.Bytes) + "): comprobado, archivo por archivo.";
                    }, () => UnicaLuz.Bien), () => RocolaOsRespaldoUsb.listo == null),
                    UnicaFilas.ConCondicion(UnicaFilas.Botones(UnicaFilas.Boton("Traer este respaldo…", () => f.UnicaRespaldoUsa(u), () => RocolaOsRespaldoUsb.Corriendo)), () => RocolaOsRespaldoUsb.listo == null),
                    UnicaFilas.ConCondicion(UnicaFilas.Botones(
                        UnicaFilas.Boton("Otro más viejo", () => { RocolaOsRespaldoUsb.EmpiezaTraer(true); }, () => RocolaOsRespaldoUsb.Corriendo || RocolaOsRespaldoUsb.enMemoria.Length < 2 || RocolaOsRespaldoUsb.NoSePuede() != null),
                        UnicaFilas.Boton("No traerlo", () => RocolaOsRespaldoUsb.Cancela(), () => RocolaOsRespaldoUsb.Corriendo)), () => RocolaOsRespaldoUsb.listo == null),
                    UnicaAviso(() =>
                    {
                        if (RocolaOsRespaldoUsb.Corriendo) return RocolaOsRespaldoUsb.QueHace;
                        bool b; string m = RocolaOsRespaldoUsb.Mensaje(out b);
                        if (m != null) return m;
                        if (RocolaOsRespaldoUsb.Traido != null) return RocolaOsRespaldoUsb.Traido;
                        return RocolaOsRespaldoUsb.listo != null ? null : RocolaOsRespaldoUsb.NoSePuede();
                    }, () => { bool b; string m = RocolaOsRespaldoUsb.Mensaje(out b); return !RocolaOsRespaldoUsb.Corriendo && (m != null ? b : RocolaOsRespaldoUsb.Traido != null); }),
                    UnicaFilas.Texto(() => "Nunca pisa ni borra nada de la memoria: cada respaldo va en su propia carpeta con la fecha.")),
                UnicaTarjeta.Nueva("LO QUE LLEVA", unicaEqOro, 1,
                    UnicaFilas.Texto(() => "✓  Las medidas de las canciones y sus fichas\n✓  Lo más pedido y la semana\n✓  Los perfiles de la noche y el diario\n✓  Lo que ha aprendido la rocola de tus discos\n✓  Tus ajustes (sonido, pantalla, billar, cielo…)"),
                    UnicaFilas.Texto(() => "NO LLEVA: llaves ni contraseñas (Spotify, Soloist, GitHub, la clave del WiFi) ni los códigos de los teléfonos. Tu música tampoco: eso ya está en el disco."),
                    UnicaFilas.Texto(() => "AL TRAER UN RESPALDO: pregunta antes. Lo que tenías no se borra: queda aparte, en una carpeta «antes del respaldo», y la rocola se reabre sola para usarlo.")),
            };
        }

        private void UnicaRespaldoUsa(UnicaCtx u)
        {
            RocolaOsRespaldoUsb.Respaldo r = RocolaOsRespaldoUsb.listo;
            if (r == null) return;
            if (!RocolaOsConfirma(UnicaVentanaCtx(u), "¿Traer el respaldo de la memoria USB?",
                "Se usarán las medidas, fichas y ajustes que guardó " + RocolaOsDueno.Cuando(r.Cuando) + " (" + RocolaOsGuardaUsb.Tam(r.Bytes) + "). Lo que tiene la rocola ahora NO se borra: queda aparte, en «antes del respaldo». La rocola se reabre sola; conserva los créditos, la cola y lo que suena.",
                "Sí, traer el respaldo", true)) return;
            RocolaOsRespaldoUsb.Usa();
        }
    }
}
