// ROCOLA OS (ventana unica de ajustes, encargo G de sistema-49, 4-12-2026): la tarjeta «SACAR LA BITACORA» de Ctrl+F3 -> Equipo -> «La rocola» (columna derecha, bajo
// EL DISCO DE LA MUSICA). Un renglon que dice para que sirve, la memoria USB que se va a usar (con «Otra memoria» si hay varias), el boton «Guardar en la memoria
// USB» (en gris, con el motivo, si no hay ninguna puesta o no se puede escribir en ella) y el aviso de lo que paso. Todo lo hace RocolaOs.GuardaUsb.cs en un hilo de fondo.
using System;

namespace Rocola
{
    public partial class Form1
    {
        // (G) la tarjeta
        private UnicaTarjeta UnicaTarjetaSacaBitacora(UnicaCtx u)
        {
            return UnicaTarjeta.Nueva("SACAR LA BITÁCORA", unicaEqAzul, 1,
                UnicaFilas.Texto(() => "Guarda en una memoria USB lo que hace falta para revisar la rocola desde otra computadora: las bitácoras, el diagnóstico y el estado del equipo. Nunca guarda llaves ni contraseñas."),
                UnicaFilas.Texto(() =>
                {
                    RocolaOsMemoriaUsb m = RocolaOsGuardaUsb.Elegida();
                    return m == null ? null : "Se guarda en: " + m.Nombre + ", " + m.Formato + ".";
                }),
                // (cada boton en su renglon: «Guardar en la memoria USB» no cabe junto a otro en una columna de 337 px)
                UnicaFilas.Botones(
                    UnicaFilas.Boton(() => RocolaOsGuardaUsb.Corriendo ? "Guardando…" : "Guardar en la memoria USB", () => { RocolaOsGuardaUsb.Guarda(); },
                        () => RocolaOsGuardaUsb.Corriendo || RocolaOsGuardaUsb.NoSePuede() != null)),
                UnicaFilas.Botones(
                    UnicaFilas.Boton("Otra memoria", () => RocolaOsGuardaUsb.OtraMemoria(), () => RocolaOsGuardaUsb.Corriendo || RocolaOsGuardaUsb.Memorias().Length < 2)),
                UnicaAviso(() =>
                {
                    if (RocolaOsGuardaUsb.Corriendo) return RocolaOsGuardaUsb.QueHace;
                    bool b; string m = RocolaOsGuardaUsb.Mensaje(out b);
                    return m ?? RocolaOsGuardaUsb.NoSePuede();
                }, () => { bool b; RocolaOsGuardaUsb.Mensaje(out b); return b && !RocolaOsGuardaUsb.Corriendo; }));
        }
    }
}
