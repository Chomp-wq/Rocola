// LA HOJITA «AURORA» DE CTRL+F4 (hoja Imagen): el interruptor de la aurora que vibra (aurora_vibra, RocolaOs.AuroraVibra.cs) y lo que dice de ella.
// Mismo aspecto de las demas tarjetas de la hoja Imagen. La funcion se decide una vez por arranque: el interruptor se guarda al momento y vale
// desde el SIGUIENTE ARRANQUE (como la letra en el cielo); la hoja lo dice.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;

namespace Rocola
{
    public partial class Form1
    {
        internal static readonly ImagenFila ImagenAurora = new ImagenFila("aurora_vibra", "La aurora que vibra", "La aurora de siempre con siete líneas de luz por dentro que ondulan con la música.", null);

        private Tarjeta RocolaOsAuroraVibraTarjeta(RocolaOsVentanaCtx x, Color acento, Color cBien, List<Action> alMedioSegundo, Func<bool> poniendo, Action<bool> ponPoniendo)
        {
            Tarjeta t = new Tarjeta(); t.SetBounds(16, 40, 456, 530); t.Titulo = "LA AURORA"; t.Acento = acento;
            Rotulo estado = new Rotulo(); estado.SetBounds(16, 36, 424, 18); estado.BackColor = Color.Transparent; estado.Font = x.FDes; estado.UseMnemonic = false; t.Controls.Add(estado);
            ImagenFila f = ImagenAurora;
            Interruptor s = new Interruptor(); s.SetBounds(16, 62, 424, 26); s.Font = x.FSub; s.ForeColor = x.CTexto; s.Acento = acento; s.Text = f.Nombre; s.Name = f.Clave;
            Rotulo d = new Rotulo(); d.SetBounds(16, 96, 424, 250); d.BackColor = Color.Transparent; d.ForeColor = x.CTenue; d.Font = x.FDes; d.UseMnemonic = false;
            d.Text = "La aurora de siempre, con sus ocho bandas, su forma y su filo de neón, y por dentro siete líneas de luz que van del horizonte hasta el filo y ondulan con la música: "
                + "los graves las mecen anchas y despacio, los agudos las rizan fino. Usa los mismos datos de la música que la aurora de siempre, los colores de la canción y los de las fiestas, "
                + "y se calma al 35 % mientras alguien elige.\n\nApagada, la aurora es la de XP, sin líneas.\n\nVale al siguiente arranque. Necesita el cielo vivo (la hoja «Día y noche»).";
            t.Controls.Add(s); t.Controls.Add(d);
            Rotulo vivo = new Rotulo(); vivo.SetBounds(16, 360, 424, 60); vivo.BackColor = Color.Transparent; vivo.ForeColor = x.CTenue; vivo.Font = x.FDes; vivo.UseMnemonic = false; t.Controls.Add(vivo);
            s.CheckedChanged += delegate
            {
                if (poniendo()) return;
                if (RocolaOs.PonAjuste(f.Clave, s.Checked ? "1" : "0")) RocolaOs.Apunta("ventana", "Imagen: " + f.Clave + "=" + (s.Checked ? "1" : "0"));
            };
            Action pinta = delegate
            {
                bool registrada = RocolaOs.ClaveDe(f.Clave) != null;
                int color = 2; string e = registrada ? RocolaOsImagenEstadoFuncion(f.Clave, out color) : "Esta versión no trae la aurora que vibra.";
                if (estado.Text != e) estado.Text = e;
                Color c = color == 0 ? cBien : color == 1 ? x.CAviso : x.CApagado;
                if (estado.ForeColor != c) estado.ForeColor = c;
                s.Enabled = registrada;
                if (registrada)
                {
                    bool v = RocolaOs.AjusteSiNo(f.Clave);
                    ponPoniendo(true);
                    if (s.Checked != v) s.Checked = v;
                    ponPoniendo(false);
                }
                string vv = RocolaOsAuroraVibra.Toma
                    ? "Ahora: en marcha, " + RocolaOsAuroraVibra.UltimosVertices.ToString(CultureInfo.InvariantCulture) + " vértices, armada en " + RocolaOsAuroraVibra.UltimoArmadoMs.ToString("0.00", CultureInfo.InvariantCulture) + " ms."
                    : (RocolaOsCielo.Va ? "Ahora: apagada (la aurora es la de XP)." : "Ahora: sin el cielo vivo en esta sesión (la aurora es la de XP).");
                if (vivo.Text != vv) vivo.Text = vv;
            };
            alMedioSegundo.Add(pinta);
            pinta();
            return t;
        }
    }
}
