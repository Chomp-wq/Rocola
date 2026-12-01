// ROCOLA OS: LO QUE QUEDA DE LA ANTIGUA HOJA «PANTALLA» DE CTRL+F4 (peticion del dueno del 15-11-2026; FASE11_pantalla.md). La hoja se fue con la
// ventana de Ctrl+F4: la resolucion, los hercios y los colores del monitor se mandan ahora desde Ctrl+F3 -> Equipo -> El monitor
// (RocolaOs.UnicaEquipo.cs). Aqui quedan dos piezas que esa seccion usa:
//   RocolaOsModosAgrupados   los modos del monitor que se ofrecen (de 1024x768 para arriba y siempre el que esta puesto), por resolucion y hercios.
//   RocolaOsPreguntaSeVeBien «¿Se ve bien?» al probar un modo: 15 s y, sin respuesta, vuelve solo al de antes.
using System;
using System.Collections.Generic;
using System.Drawing;
using Rocola.Nativo;
using Rocola.Pantalla;

namespace Rocola
{
    public partial class Form1
    {

        // los modos que se ofrecen: los del monitor de 1024x768 para arriba (y siempre el que esta puesto), sin repetir; por resolucion, de
        // la mas grande a la mas chica, y en cada una los hercios de mas a menos
        private static List<List<ModoPantalla>> RocolaOsModosAgrupados(IModosPantalla m)
        {
            ModoPantalla act = m.Actual;
            List<ModoPantalla> l = new List<ModoPantalla>();
            HashSet<string> ya = new HashSet<string>(StringComparer.Ordinal);
            foreach (ModoPantalla p in m.Modos)
                if ((p.Ancho >= 1024 && p.Alto >= 768) || p.Clave == act.Clave)
                    if (ya.Add(p.Clave)) l.Add(p);
            l.Sort((a, b) =>
            {
                int c = ((long)b.Ancho * b.Alto).CompareTo((long)a.Ancho * a.Alto); if (c != 0) return c;
                c = b.Ancho.CompareTo(a.Ancho); if (c != 0) return c;
                c = a.Entrelazado.CompareTo(b.Entrelazado); if (c != 0) return c;
                return b.Hz.CompareTo(a.Hz);
            });
            List<List<ModoPantalla>> g = new List<List<ModoPantalla>>();
            foreach (ModoPantalla p in l)
            {
                if (g.Count == 0 || g[g.Count - 1][0].Ancho != p.Ancho || g[g.Count - 1][0].Alto != p.Alto) g.Add(new List<ModoPantalla>());
                g[g.Count - 1].Add(p);
            }
            return g;
        }

        // LA PRUEBA DE UN MODO: «¿Se ve bien?» con «No (vuelve en N s)» y «Si, se ve bien». Una hoja de dialogo encima de la ventana de ajustes,
        // con el foco en «No» (Intro o Escape sin mirar: vuelve), la moneda contando y un reloj de 1 s; a los 15 s sin respuesta, No. Devuelve
        // si se confirmo.
        private bool RocolaOsPreguntaSeVeBien(RocolaOsVentanaCtx x, ModoPantalla nuevo)
        {
            bool bien = false;
            using (Hoja q = new Hoja(MarcoXp.Dialogo))
            {
                q.Text = "Rocola OS - Pantalla";
                q.ClientSize = new Size(500, 200);
                q.BackColor = x.CFondo;
                q.Font = x.FSub;
                Rotulo lT = new Rotulo(); lT.SetBounds(22, 14, 456, 28); lT.BackColor = Color.Transparent;
                lT.ForeColor = Color.FromArgb(232, 238, 255); lT.Font = x.FTit; lT.Text = "¿Se ve bien?";
                Rotulo lD = new Rotulo(); lD.SetBounds(24, 52, 456, 54); lD.BackColor = Color.Transparent;
                lD.ForeColor = x.CTenue; lD.Font = x.FSub;
                lD.Text = "La pantalla está en " + nuevo.Ancho + " x " + nuevo.Alto + " a " + nuevo.Hz + " Hz.\nSi no se ve bien o nadie contesta, vuelve sola a la de antes.";
                int quedan = RocolaOs.PantallaPruebaSegundos;
                BotonPlano bNo = new BotonPlano(); bNo.SetBounds(22, 136, 220, 40); bNo.Font = x.FBot; bNo.TabIndex = 0;
                bNo.Text = "No (vuelve en " + quedan + " s)";
                BotonPlano bSi = new BotonPlano(); bSi.SetBounds(258, 136, 220, 40); bSi.Font = x.FBot; bSi.TabIndex = 1;
                bNo.Name = "SeVeBienNo"; bSi.Name = "SeVeBienSi";   // (para las pruebas: ROCOLA_PULSA «toca:SeVeBienSi»)
                bSi.Text = "Sí, se ve bien"; bSi.Relleno = Color.FromArgb(30, 96, 70); bSi.Borde = Color.FromArgb(72, 182, 132);
                bNo.Click += delegate { bien = false; q.Close(); };
                bSi.Click += delegate { bien = true; q.Close(); };
                q.Controls.Add(bNo); q.Controls.Add(bSi); q.Controls.Add(lT); q.Controls.Add(lD);
                q.TeclaAntes += delegate (PulsoTecla ke) { if (ke.KeyCode == Tecla.Escape) { bien = false; q.Close(); } };
                MonedaTambienAqui(q);
                long desde = Environment.TickCount64;
                using (Reloj r = new Reloj("RocolaOs:pantalla-prueba", null))
                {
                    r.Interval = 1000;
                    r.Tick += delegate
                    {
                        // POR EL RELOJ, no por la cuenta de avisos: si con el modo nuevo la rocola pinta a tirones (un cuadro de segundos), los avisos de
                        // 1 s llegan tarde y la vuelta sola tardaria mucho mas de 15 s
                        quedan = RocolaOs.PantallaPruebaSegundos - (int)((Environment.TickCount64 - desde) / 1000);
                        if (quedan <= 0) { r.Stop(); bien = false; RocolaOs.Apunta(RocolaOs.NombrePantalla, "prueba de " + nuevo.Clave + ": nadie contesto en " + RocolaOs.PantallaPruebaSegundos + " s"); q.Close(); return; }
                        bNo.Text = "No (vuelve en " + quedan + " s)"; bNo.Invalidate();
                    };
                    r.Start();
                    RocolaOs.Apunta(RocolaOs.NombrePantalla, "prueba de " + nuevo.Clave + ": «¿Se ve bien?»");
                    q.MuestraModal(x.Dlg);
                    r.Stop();
                }
            }
            return bien;
        }
    }
}
