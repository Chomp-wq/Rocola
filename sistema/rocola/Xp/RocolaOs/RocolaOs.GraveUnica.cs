// ROCOLA OS (la 59): LA HOJA «EL GRAVE» de Ctrl+F3 -> Billar (boton «El grave que retumba…», RocolaOs.UnicaBillar.cs; el celular se arma de las mismas filas). Los mandos son
// los de RocolaOs.Grave.cs: «Grave limpio» con su grado y «Quitar la nota que retumba» con su nota y cuanto. Cada cambio se guarda, se apunta y vale al
// momento (como los demas del billar: UnicaBillarPon).
using System;
using System.Drawing;
using System.Globalization;

namespace Rocola
{
    public partial class Form1
    {
        private const string UnicaGraveBajoCallado = "Callado mientras «Callar el bajo virtual» está encendido.";

        private UnicaHoja UnicaBillarHojaGrave()
        {
            Func<string> billar = RocolaOsTecnicas.SoloConBillar;
            Func<string> sinLimpio = () => billar() ?? (RocolaOsGrave.Limpio ? null : RocolaOsEqAuto.Puesto ? "Lo sustituye el «Ecualizador automático»." : "Primero enciende «Grave limpio».");
            Func<string> sinNota = () => billar() ?? (RocolaOsGrave.Nota ? null : "Primero enciende «Quitar la nota que retumba».");
            string[] tres = { "Poco", "Medio", "Mucho" };
            // los avisos en ambar: solo salen cuando pasan
            UnicaFila flaca = UnicaFilas.Texto(() => "Regresa las barras de 63 y 125 a como las tenías: junto con Grave limpio quitan el grave dos veces.", () => UnicaLuz.Aviso);
            flaca.OcultaFn = () => !(RocolaOsGrave.Limpio && UnicaGraveBarrasBajas());
            UnicaFila falta = UnicaFilas.Texto(() => "Falta buscar la nota: mientras, no quita nada.", () => UnicaLuz.Aviso);
            falta.OcultaFn = () => !(RocolaOsGrave.Nota && RocolaOsGrave.NotaHz == 0);
            // lo que le hace a la que suena (para que se sepa si toca o no)
            UnicaFila ahora = UnicaFilas.Texto(() => UnicaGraveAhora());
            ahora.OcultaFn = () => !RocolaOsGrave.Limpio || UnicaGraveAhora().Length == 0;
            Color color = Color.FromArgb(196, 160, 255);
            return new UnicaHoja { Titulo = "El grave", Tarjetas = new[] {
                UnicaTarjeta.Nueva("GRAVE LIMPIO", color, 0,
                UnicaFilas.Interruptor("Grave limpio", "Baja el grave solo en las canciones que traen de más.", () => RocolaOs.AjusteSiNo(RocolaOsGrave.KLimpio),
                    v => UnicaBillarPon(RocolaOsGrave.KLimpio, v ? "1" : "0"), fabrica: false, clave: RocolaOsGrave.KLimpio, motivo: () => billar() ?? (RocolaOsEqAuto.Puesto ? "Lo sustituye el «Ecualizador automático»." : null),
                    ayuda: "La 5 y la 25 dejan de subir grave; no sube el de ninguna canción ni las vuelve a medir. Con el tope de volumen bajo, las que toca quedan cerca de 1 dB más bajitas (alguna, 3)."),
                UnicaFilas.Eleccion("Cuánto limpiar", "Se nota al momento.", tres, () => RocolaOsGrave.Grado,
                    k => UnicaBillarPon(RocolaOsGrave.KGrado, k.ToString(CultureInfo.InvariantCulture)), fabrica: 0, clave: RocolaOsGrave.KGrado, motivo: sinLimpio),
                ahora, flaca),
                UnicaTarjeta.Nueva("LA NOTA QUE RETUMBA", color, 1,
                UnicaFilas.Interruptor("Quitar la nota que retumba", "Baja una sola nota: la que hace «mmmm».", () => RocolaOs.AjusteSiNo(RocolaOsGrave.KNota),
                    v => UnicaBillarPon(RocolaOsGrave.KNota, v ? "1" : "0"), fabrica: false, clave: RocolaOsGrave.KNota, motivo: billar),
                UnicaFilas.Deslizador("¿Cuál nota retumba?", "Con una canción que retumbe, muévelo y espera 3 segundos. Déjalo donde se quite el «mmmm»; óyelo también junto a una caja del salón.", 0, RocolaOsGrave.NotasHz.Length - 1,
                    () => Math.Max(0, Array.IndexOf(RocolaOsGrave.NotasHz, RocolaOsGrave.NotaHz)),
                    v => UnicaBillarPon(RocolaOsGrave.KNotaHz, RocolaOsGrave.NotasHz[Math.Max(0, Math.Min(RocolaOsGrave.NotasHz.Length - 1, v))].ToString(CultureInfo.InvariantCulture)),
                    v => v <= 0 ? "ninguna" : RocolaOsGrave.NotasHz[Math.Min(v, RocolaOsGrave.NotasHz.Length - 1)] + " Hz", fabrica: 0, clave: RocolaOsGrave.KNotaHz, motivo: sinNota),
                falta,
                UnicaFilas.Eleccion("Cuánto bajarla", "Para buscar, ponlo en Mucho; para dejarlo, en Poco.", tres, () => RocolaOsGrave.Cuanto,
                    k => UnicaBillarPon(RocolaOsGrave.KNotaCuanto, k.ToString(CultureInfo.InvariantCulture)), fabrica: 0, clave: RocolaOsGrave.KNotaCuanto, motivo: sinNota),
                UnicaFilas.Interruptor("Callar el bajo virtual", "Para comparar al final. No vuelve a medir nada.", () => RocolaOs.AjusteSiNo(RocolaOsGrave.KCallaBajo),
                    v => UnicaBillarPon(RocolaOsGrave.KCallaBajo, v ? "1" : "0"), fabrica: false, clave: RocolaOsGrave.KCallaBajo,
                    motivo: () => billar() ?? (RocolaOs.AjusteSiNo(RocolaOsBillar2.KBajo) ? null : "El bajo virtual ya está apagado."))) } };
        }
        private string UnicaGraveAhora() { return UnicaGraveTexto(RocolaOsRecetaSonando); }
        private static string UnicaGraveTexto(RocolaOsReceta r)
        {
            if (r == null || r.Cadena != 'B') return "";
            if (r.GraveTercios == null) return "En la que suena: todavía sin medir, no baja nada.";
            double baja = RocolaOsGrave.BajaEstante(r.GraveTercios, RocolaOsGrave.Grado, r.Tasa);
            return baja > 0.05 ? "En la que suena: baja el grave " + baja.ToString("0.#", CultureInfo.InvariantCulture).Replace('.', ',') + " dB." : "En la que suena: no trae grave de más.";
        }
        // las barras de 63 o 125 Hz del ecualizador del billar mas abajo de lo que el tenia (63 en -7 o menos, o 125 en -5,5 o menos; van en medios dB)
        private bool UnicaGraveBarrasBajas()
        {
            try { int[] e = EqDuenoMedios(true); return e != null && e.Length > 2 && (e[1] <= -14 || e[2] <= -11); }
            catch { return false; }
        }
        // lo que la pieza del grave le suma a la curva dibujada del billar (la nota; el estante es de cada cancion)
        private static void UnicaGraveSumaCurva(double[] hz, double[] fijo)
        {
            if (!RocolaOsGrave.Activo) return;
            double[] g = RocolaOsGrave.CurvaDb(null, 44100, hz);
            for (int i = 0; i < fijo.Length; i++) fijo[i] += g[i];
        }
    }
}
