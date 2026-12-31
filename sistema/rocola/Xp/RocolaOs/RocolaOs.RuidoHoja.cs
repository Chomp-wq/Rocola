// LA HOJA «COMPARAR DE OIDO» (la 69; Bocinas, en Ctrl+F3 y en el celular): el dueno oye cada mezcla de RocolaOs.Ruido.cs y deja la que menos ruido haga.
using System;
using System.Drawing;
using System.Globalization;

namespace Rocola
{
    public partial class Form1
    {
        // la pantalla pinta lo que puede (sin video, que la limita a proposito, y sin la ventana de ajustes)
        internal bool RocolaOsPintaAlTope() { return gpuPanel != null && gpuMode != 0 && gpuPanel.ThrottleMs == 0 && !videoOn && !(lblConfig != null && lblConfig.Visible); }
        private UnicaHoja UnicaHojaRuido(UnicaCtx u)
        {
            Color cNaranja = Color.FromArgb(255, 196, 120), cAzul = Color.FromArgb(120, 190, 255);
            string quedo = null; int n = RocolaOsRuido.Pasos.Length;
            Func<string, string, string[], UnicaFila> fila = (nombre, desc, op) =>
            {
                string k = nombre == "Tarjeta de video" ? RocolaOsRuido.ClaveTarjeta : RocolaOsRuido.ClaveFijo;
                return UnicaFilas.Eleccion(nombre, desc, op, () => RocolaOs.AjusteEntero(k), v => RocolaOs.PonAjuste(k, v.ToString(CultureInfo.InvariantCulture)), fabrica: 0, clave: k,
                    motivo: () => RocolaOsRuido.Comparando ? "Primero termina de comparar." : null);
            };
            return new UnicaHoja
            {
                Titulo = "Quitar el ruido eléctrico",
                AlSalir = ff => RocolaOsRuido.Compara(-1),   // (salir sin «Dejar este»: queda lo que estaba guardado)
                Tarjetas = new[]
                {
                    UnicaTarjeta.Nueva("COMPARAR DE OÍDO", cNaranja, 0,
                        UnicaFilas.Texto(() => "Sin música y con el amplificador como siempre. Oye cada paso unos 10 segundos y deja el que menos ruido haga."),
                        UnicaFilas.Texto(() =>
                        {
                            int k = RocolaOsRuido.PasoAhora;
                            if (k >= 0) return "Paso " + (k + 1) + " de " + n + ": " + RocolaOsRuido.Pasos[k].Nombre + ".";
                            if (quedo != null) return quedo;
                            k = RocolaOsRuido.PasoGuardado();
                            return "Ahora está puesto: " + (k >= 0 ? RocolaOsRuido.Pasos[k].Nombre + " (paso " + (k + 1) + ")." : "una mezcla tuya.");
                        }, () => RocolaOsRuido.Comparando ? UnicaLuz.Bien : UnicaLuz.Ninguna),
                        UnicaFilas.Botones(
                            UnicaFilas.Boton("Anterior", () => RocolaOsRuido.Compara(RocolaOsRuido.PasoAhora - 1), () => RocolaOsRuido.PasoAhora < 1),
                            UnicaFilas.Boton(() => RocolaOsRuido.Comparando ? "Siguiente" : "Empezar", () => { quedo = null; RocolaOsRuido.Compara(RocolaOsRuido.PasoAhora + 1); }, () => RocolaOsRuido.PasoAhora >= n - 1)),
                        UnicaFilas.Botones(
                            UnicaFilas.Boton("Dejar este", () => { int k = RocolaOsRuido.PasoAhora; RocolaOsRuido.Guarda(); quedo = "Listo, quedó el paso " + (k + 1) + ": " + RocolaOsRuido.Pasos[k].Nombre + "."; }, () => !RocolaOsRuido.Comparando),
                            UnicaFilas.Boton("Terminar sin cambiar", () => RocolaOsRuido.Compara(-1), () => !RocolaOsRuido.Comparando)),
                        UnicaFilas.Texto(() => RocolaOsRuido.TarjetaNoPuede ? "Así la pantalla iba lenta: se soltó sola lo que la frenaba." : RocolaOsRelleno.NoSePudo ? "No se pudo ocupar el procesador en este equipo."
                            : RocolaOsRuido.Problema.Length > 0 ? RocolaOsRuido.Problema : RocolaOsRuido.Reposando ? "El equipo se calentó: descansa 20 minutos y vuelve solo." : "Comparar no guarda nada hasta «Dejar este».",
                            () => RocolaOsRuido.TarjetaNoPuede || RocolaOsRelleno.NoSePudo || RocolaOsRuido.Problema.Length > 0 || RocolaOsRuido.Reposando ? UnicaLuz.Aviso : UnicaLuz.Ninguna)),
                    UnicaTarjeta.Nueva("LO DEMÁS QUE SUBE Y BAJA", cAzul, 1,
                        fila("Tarjeta de video", "Su velocidad cambia sola; fija hace menos ruido.", new[] { "Sola", "Lenta", "Rápida" }),
                        fila("Velocidad del procesador", "Más lento gasta menos corriente.", new[] { "Con turbo", "Sin turbo", "Más lento" })),
                },
            };
        }
    }
}
