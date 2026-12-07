// ROCOLA OS: LO QUE QUEDA DE LA ANTIGUA HOJA «IMAGEN» DE CTRL+F4 (PLAN_CIELO_VIVO.md; FASE11_hoja-imagen.md). La hoja y sus tablas de interruptores
// se fueron con la ventana de Ctrl+F4: el cielo, las fiestas, el clima y el vidrio se mandan ahora desde Ctrl+F3 (secciones «Cielo» y «Pantalla»:
// RocolaOs.UnicaCielo.cs y RocolaOs.UnicaPantalla.cs). Aqui quedan los nombres de los meses y de los climas que usan «Ver como se veria» y las fechas, y
// el dialogo de un renglon que piden las latitudes y las fechas propias.
using System;
using System.Drawing;
using Rocola.Nativo;

namespace Rocola
{
    public partial class Form1
    {
        private static readonly string[] ImagenMeses = { "enero", "febrero", "marzo", "abril", "mayo", "junio", "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre" };
        private static readonly string[] ImagenClimas = { "despejado", "poco nublado", "nublado", "neblina", "llovizna", "lluvia", "aguacero", "tormenta", "nieve" };
        private static readonly string[] ImagenClimasClave = { "despejado", "poco", "nublado", "neblina", "llovizna", "lluvia", "aguacero", "tormenta", "nieve" };

        // PEDIR UN TEXTO (como RocolaOsPideNombre de Archivos, con su propia regla): una hoja chica con un renglon; null si se cancela
        private string RocolaOsImagenPideTexto(RocolaOsVentanaCtx x, string titulo, string texto, string inicial, string si, Func<string, string> noVale)
        {
            // (la 55) si lo pide una orden del telefono, el campo de texto sale EN EL TELEFONO (con estas mismas validaciones): nada se abre en la pantalla de la rocola
            Func<string, string, string, string, Func<string, string>, string> deTelefono = telAjTexto;
            if (deTelefono != null) return deTelefono(titulo, texto, inicial, si, noVale);
            string res = null;
            using (Hoja q = new Hoja(MarcoXp.Dialogo))
            using (Rocola.Nativo.Letra fm = Rocola.Nativo.Letra.EnPuntos(Letras.AnchoFijo, 11f))
            {
                q.Text = "Rocola OS - " + titulo;
                // (1-12-2026) la pregunta puede ocupar dos renglones (la de la luna de sangre y las de las coordenadas se cortaban): el dialogo crece lo que pida
                int mas = Math.Max(0, TextoGdi.Mide(texto ?? "", x.FSub, new Size(556, 100000), BanderasGdi.Partir | BanderasGdi.CajaTexto).Height + 1 - 20);
                q.ClientSize = new Size(600, 230 + mas);
                q.BackColor = x.CFondo; q.Font = x.FSub;
                Rotulo lT = new Rotulo(); lT.SetBounds(22, 14, 556, 28); lT.BackColor = Color.Transparent; lT.ForeColor = Color.FromArgb(232, 238, 255); lT.Font = x.FTit; lT.Text = titulo;
                Rotulo lD = new Rotulo(); lD.SetBounds(24, 48, 556, 20 + mas); lD.BackColor = Color.Transparent; lD.ForeColor = x.CTenue; lD.Font = x.FSub; lD.Text = texto; lD.UseMnemonic = false;
                RocolaOsEditor ed = new RocolaOsEditor(); ed.UnRenglon = true; ed.Tope = 120; ed.Letra = fm; ed.SetBounds(22, 76 + mas, 556, 40); ed.TabIndex = 0;
                ed.Texto = inicial; ed.AlFinal();
                Rotulo lE = new Rotulo(); lE.SetBounds(24, 122 + mas, 556, 34); lE.BackColor = Color.Transparent; lE.ForeColor = x.CAviso; lE.Font = x.FDes; lE.UseMnemonic = false;
                BotonPlano bNo = new BotonPlano(); bNo.SetBounds(22, 168 + mas, 270, 40); bNo.Font = x.FBot; bNo.TabIndex = 2; bNo.Text = "Cancelar";
                BotonPlano bSi = new BotonPlano(); bSi.SetBounds(308, 168 + mas, 270, 40); bSi.Font = x.FBot; bSi.TabIndex = 1; bSi.Text = si;
                bSi.Relleno = Color.FromArgb(30, 96, 70); bSi.Borde = Color.FromArgb(72, 182, 132);
                Action acepta = delegate
                {
                    string n = ed.Texto; string e = noVale(n);
                    if (e != null) { lE.Text = e; ed.Focus(); return; }
                    res = n.Trim(); q.Close();
                };
                ed.Intro += acepta;
                bSi.Click += delegate { acepta(); };
                bNo.Click += delegate { res = null; q.Close(); };
                q.Controls.Add(ed); q.Controls.Add(bSi); q.Controls.Add(bNo); q.Controls.Add(lT); q.Controls.Add(lD); q.Controls.Add(lE);
                q.TeclaAntes += delegate (PulsoTecla ke) { if (ke.KeyCode == Tecla.Escape) { res = null; q.Close(); } };
                // (SIN MonedaTambienAqui, como RocolaOsPideNombre: aqui se escribe y una moneda es una tecla)
                q.MuestraModal(x.Dlg);
            }
            return res;
        }
    }
}
