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

        // LA TARJETA «NEBULOSAS» de la misma hojita (1-12-2026; RocolaOs.CieloNebulosas.cs): el interruptor de las nebulosas que siguen la musica, cuanto reaccionan
        // (suave, media, fuerte) y su fuerza. Las tres claves valen en vivo y se guardan al momento (los ajustes se escriben medio segundo despues del ultimo cambio).
        private Tarjeta RocolaOsNebulosasTarjeta(RocolaOsVentanaCtx x, Color acento, Color cBien, List<Action> alMedioSegundo, Func<bool> poniendo, Action<bool> ponPoniendo)
        {
            Tarjeta t = new Tarjeta(); t.SetBounds(488, 40, 456, 530); t.Titulo = "NEBULOSAS"; t.Acento = acento;
            Rotulo estado = new Rotulo(); estado.SetBounds(16, 36, 424, 18); estado.BackColor = Color.Transparent; estado.Font = x.FDes; estado.UseMnemonic = false; t.Controls.Add(estado);
            Interruptor s = new Interruptor(); s.SetBounds(16, 62, 424, 26); s.Font = x.FSub; s.ForeColor = x.CTexto; s.Acento = acento; s.Text = "Nebulosas que siguen la música"; s.Name = RocolaOsNebulosas.Clave;
            Rotulo d = new Rotulo(); d.SetBounds(16, 96, 424, 48); d.BackColor = Color.Transparent; d.ForeColor = x.CTenue; d.Font = x.FDes; d.UseMnemonic = false;
            d.Text = "Una franja y nubes de gas que toman el color y la fuerza de la canción. Solo de noche.";
            t.Controls.Add(s); t.Controls.Add(d);
            Rotulo lr = new Rotulo(); lr.SetBounds(16, 150, 424, 22); lr.BackColor = Color.Transparent; lr.ForeColor = x.CTexto; lr.Font = x.FSub; lr.UseMnemonic = false; lr.Text = "Cuánto reaccionan a la música"; t.Controls.Add(lr);
            string[] nombres = { "Suave", "Media", "Fuerte" };
            List<BotonPlano> bs = new List<BotonPlano>();
            for (int i = 0; i < 3; i++)
            {
                BotonPlano b = new BotonPlano(); b.SetBounds(16 + i * 145, 176, 134, 34); b.Font = x.FBot; b.Text = nombres[i];
                bs.Add(b); t.Controls.Add(b);
            }
            Rotulo lf = new Rotulo(); lf.SetBounds(16, 228, 424, 22); lf.BackColor = Color.Transparent; lf.ForeColor = x.CTexto; lf.Font = x.FSub; lf.UseMnemonic = false; t.Controls.Add(lf);
            Deslizador barra = new Deslizador(); barra.SetBounds(16, 256, 424, 22); barra.Minimum = 40; barra.Maximum = 160; barra.Value = 100; barra.Acento = acento; t.Controls.Add(barra);
            Rotulo nota = new Rotulo(); nota.SetBounds(16, 290, 424, 84); nota.BackColor = Color.Transparent; nota.ForeColor = x.CTenue; nota.Font = x.FDes; nota.UseMnemonic = false;
            nota.Text = "Sin música quedan quietas, tenues y con sus colores naturales; con música toman los colores del género y de la carátula y laten con los graves. "
                + "Se calman mientras alguien elige y nunca tapan la letra. Con ellas puestas, las nebulosas de XP no se dibujan.\n\nNecesita el cielo vivo (la hoja «Día y noche»).";
            t.Controls.Add(nota);
            Rotulo vivo = new Rotulo(); vivo.SetBounds(16, 392, 424, 60); vivo.BackColor = Color.Transparent; vivo.ForeColor = x.CTenue; vivo.Font = x.FDes; vivo.UseMnemonic = false; t.Controls.Add(vivo);
            s.CheckedChanged += delegate
            {
                if (poniendo()) return;
                if (RocolaOs.PonAjuste(RocolaOsNebulosas.Clave, s.Checked ? "1" : "0")) RocolaOs.Apunta("ventana", "Imagen: " + RocolaOsNebulosas.Clave + "=" + (s.Checked ? "1" : "0"));
            };
            for (int i = 0; i < 3; i++)
            {
                int ii = i;
                bs[i].Click += delegate
                {
                    if (RocolaOs.PonAjuste(RocolaOsNebulosas.ClaveReaccion, ii.ToString(CultureInfo.InvariantCulture))) RocolaOs.Apunta("ventana", "Imagen: " + RocolaOsNebulosas.ClaveReaccion + "=" + ii);
                };
            }
            bool arrastrando = false;
            barra.Scroll += delegate
            {
                arrastrando = true;
                lf.Text = "Fuerza: " + barra.Value.ToString(CultureInfo.InvariantCulture) + " %";
                if (!poniendo()) RocolaOs.PonAjuste(RocolaOsNebulosas.ClaveFuerza, barra.Value.ToString(CultureInfo.InvariantCulture));
            };
            Action pinta = delegate
            {
                bool registrada = RocolaOs.ClaveDe(RocolaOsNebulosas.Clave) != null;
                bool va = registrada && RocolaOsNebulosas.Toma;
                string e = !registrada ? "Esta versión no trae las nebulosas nuevas."
                    : !RocolaOsCielo.Va ? "Sin el cielo vivo en esta sesión: las nebulosas son las de XP."
                    : va ? "En marcha." : "Apagadas (las nebulosas son las de XP, si están puestas en nebulosas=1).";
                if (estado.Text != e) estado.Text = e;
                Color c = va ? cBien : x.CApagado;
                if (estado.ForeColor != c) estado.ForeColor = c;
                s.Enabled = registrada;
                bool v = registrada && RocolaOs.AjusteSiNo(RocolaOsNebulosas.Clave);
                int reac = RocolaOs.AjusteEntero(RocolaOsNebulosas.ClaveReaccion); if (reac < 0 || reac > 2) reac = 2;
                int fu = RocolaOs.AjusteEntero(RocolaOsNebulosas.ClaveFuerza); if (fu < 40 || fu > 160) fu = 100;
                ponPoniendo(true);
                if (s.Checked != v) s.Checked = v;
                if (!arrastrando && barra.Value != fu) barra.Value = fu;
                ponPoniendo(false);
                arrastrando = false;
                lf.Text = "Fuerza: " + barra.Value.ToString(CultureInfo.InvariantCulture) + " %";
                for (int i = 0; i < 3; i++)
                {
                    bool act = i == reac;
                    bs[i].Enabled = registrada && v;
                    bs[i].Relleno = act ? Color.FromArgb(28, 62, 104) : Color.FromArgb(28, 34, 62);
                    bs[i].Borde = act ? Color.FromArgb(150, 205, 255) : Color.FromArgb(60, 72, 118);
                    bs[i].ForeColor = act ? Color.FromArgb(226, 240, 255) : x.CApagado;
                    bs[i].Invalidate();
                }
                barra.Enabled = registrada && v;
                string vv = va ? "Ahora: " + RocolaOsCieloNebulosas.UltimoEstado + "." : "";
                if (vivo.Text != vv) vivo.Text = vv;
            };
            alMedioSegundo.Add(pinta);
            pinta();
            return t;
        }
    }
}
