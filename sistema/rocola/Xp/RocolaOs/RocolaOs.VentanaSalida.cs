// ROCOLA OS: LA PREGUNTA «¿SE OYE BIEN?» al volver de un cambio de la salida de sonido (peticion del dueno del 21-11-2026; FASE11_salida-audio.md).
// El selector de salidas vive ahora en Ctrl+F3 -> Bocinas (RocolaOs.UnicaBocinas.cs); aqui queda lo que no es la ventana: al reabrirse la rocola
// con una salida a prueba (rocola_salida_prueba.txt), una hoja de dialogo propia pregunta 15 s y, sin respuesta (o con «No»), vuelve sola a la de
// antes y se reabre conservando el estado. Lo que no es dibujo: RocolaOs/RocolaOs.Salida.cs.
using System;
using System.Collections.Generic;
using System.Drawing;
using Rocola.Nativo;

namespace Rocola
{
    public partial class Form1
    {
        // ---------- al volver: «¿Se oye bien?» ----------
        private bool rocolaOsSalidaPreguntando, rocolaOsSalidaPreguntada;
        internal void RocolaOsLatidoSalida()
        {
            if (RocolaOs.SalidaReabrirYa) { RocolaOs.SalidaReabrirYa = false; RocolaOs.ReabreConservando("la salida de sonido de antes (la nueva no se confirmo)"); return; }
            if (rocolaOsSalidaPreguntando || rocolaOsSalidaPreguntada || RocolaOs.Cerrandose) return;
            if (Environment.TickCount64 - RocolaOs.SalidaArrancoMs < RocolaOs.SalidaPreguntaTrasMs) return;
            RocolaOs.PruebaSalida p = RocolaOs.LeePruebaSalida();
            if (p == null) { rocolaOsSalidaPreguntada = true; return; }
            if (!string.IsNullOrEmpty(p.Telefono)) { rocolaOsSalidaPreguntada = true; TelSalidaInicia(p); return; }   // (la 55) la pidio un telefono: la pregunta sale en el telefono
            if (Hoja.Abiertas.Length > 0 || ajustesAbiertos) return;   // (otra hoja abierta: en el siguiente latido)
            rocolaOsSalidaPreguntando = true;
            // (fuera del latido: una hoja modal dentro del latido lo dejaria parado 15 s para todas las funciones)
            Reloj r = new Reloj("RocolaOs:salida-pregunta", null); r.Interval = 10;
            r.Tick += delegate
            {
                r.Stop(); r.Dispose();
                try { RocolaOsPreguntaSalida(p); }
                catch (Exception ex) { RocolaOs.Falla(RocolaOs.NombreSalida, "«¿Se oye bien?»", ex); }
                finally { rocolaOsSalidaPreguntando = false; rocolaOsSalidaPreguntada = true; }
            };
            r.Start();
        }

        private void RocolaOsPreguntaSalida(RocolaOs.PruebaSalida p)
        {
            if (searchOpen) CloseSearch();
            bool wasMaint = maintMode;
            maintMode = true;   // (como la ventana de ajustes: la hoja modal al frente)
            bool bien = false;
            try
            {
                PantallaRocola.EnsenaFlecha();
                List<RocolaOsSalida> l = RocolaOs.SalidasDeSonido();
                string nueva = p.Nueva == RocolaOs.SalidaAuto ? "la automática" : p.Nueva;
                string nuevaNum = SalidaNueva.ANumero(p.Nueva) ?? p.Nueva;
                foreach (RocolaOsSalida s in l) if (s.Clave == nuevaNum) nueva = "la salida " + s.Numero + ", " + s.Tipo + " (" + s.Clave + ")";
                if (p.Nueva == RocolaOs.PruebaSalidaNueva + "1")
                    nueva = SalidaNueva.Va && SalidaNueva.Abierta ? "la SALIDA NUEVA (" + SalidaNueva.TextoFormato() + ", por " + (SalidaNueva.TarjetaNombre.Length > 0 ? SalidaNueva.TarjetaNombre : SalidaNueva.PcmNombre) + ")"
                        : "la salida nueva, que NO abrió (" + SalidaNueva.Motivo + "): contesta «No»";
                else if (p.Nueva == RocolaOs.PruebaSalidaNueva + "0") nueva = "la salida de siempre (sin la salida nueva)";
                string ff = FamiliaUi();
                using (Rocola.Nativo.Letra fTit = Rocola.Nativo.Letra.EnPuntos(ff, 15f, true))
                using (Rocola.Nativo.Letra fSub = Rocola.Nativo.Letra.EnPuntos(ff, 9.5f))
                using (Rocola.Nativo.Letra fBot = Rocola.Nativo.Letra.EnPuntos(ff, 10f, true))
                using (Hoja q = new Hoja(MarcoXp.Dialogo))
                {
                    Color cFondo = Color.FromArgb(11, 14, 32);
                    q.Text = "Rocola OS - Sonido";
                    q.ClientSize = new Size(500, 220);
                    q.BackColor = cFondo;
                    q.Font = fSub;
                    Rotulo lT = new Rotulo(); lT.SetBounds(22, 14, 456, 28); lT.BackColor = Color.Transparent;
                    lT.ForeColor = Color.FromArgb(232, 238, 255); lT.Font = fTit; lT.Text = "¿Se oye bien?";
                    Rotulo lD = new Rotulo(); lD.SetBounds(24, 52, 456, 74); lD.BackColor = Color.Transparent;
                    lD.ForeColor = Color.FromArgb(138, 149, 182); lD.Font = fSub;
                    lD.Text = "La rocola suena ahora por " + nueva + ". Si no se oye o nadie contesta, vuelve sola a la de antes.";
                    int quedan = RocolaOs.SalidaPruebaSegundos;
                    BotonPlano bNo = new BotonPlano(); bNo.SetBounds(22, 156, 220, 40); bNo.Font = fBot; bNo.TabIndex = 0;
                    bNo.Text = "No (vuelve en " + quedan + " s)";
                    BotonPlano bSi = new BotonPlano(); bSi.SetBounds(258, 156, 220, 40); bSi.Font = fBot; bSi.TabIndex = 1;
                    bSi.Text = "Sí, se oye bien"; bSi.Relleno = Color.FromArgb(30, 96, 70); bSi.Borde = Color.FromArgb(72, 182, 132);
                    bNo.Click += delegate { bien = false; q.Close(); };
                    bSi.Click += delegate { bien = true; q.Close(); };
                    q.Controls.Add(bNo); q.Controls.Add(bSi); q.Controls.Add(lT); q.Controls.Add(lD);
                    q.TeclaAntes += delegate (PulsoTecla ke) { if (ke.KeyCode == Tecla.Escape) { bien = false; q.Close(); } };
                    MonedaTambienAqui(q);
                    long desde = Environment.TickCount64;
                    using (Reloj r = new Reloj("RocolaOs:salida-prueba", null))
                    {
                        r.Interval = 1000;
                        r.Tick += delegate
                        {
                            // (por el reloj, como la prueba de la hoja Pantalla)
                            quedan = RocolaOs.SalidaPruebaSegundos - (int)((Environment.TickCount64 - desde) / 1000);
                            if (quedan <= 0) { r.Stop(); bien = false; RocolaOs.Apunta(RocolaOs.NombreSalida, "prueba de " + p.Nueva + ": nadie contesto en " + RocolaOs.SalidaPruebaSegundos + " s"); q.Close(); return; }
                            bNo.Text = "No (vuelve en " + quedan + " s)"; bNo.Invalidate();
                        };
                        r.Start();
                        RocolaOs.Apunta(RocolaOs.NombreSalida, "prueba de " + p.Nueva + ": «¿Se oye bien?»");
                        q.MuestraModal(this);
                        r.Stop();
                    }
                }
            }
            finally
            {
                try { PantallaRocola.EscondeFlecha(); } catch { }
                maintMode = wasMaint;
                ForceFocus();
            }
            if (RocolaOs.Cerrandose) return;   // (se cierra por otra cosa: la prueba sigue en el archivo y se pregunta al volver)
            if (bien)
            {
                RocolaOs.BorraPruebaSalida();
                RocolaOs.Apunta(RocolaOs.NombreSalida, "confirmada: " + p.Nueva + ", para siempre");
                return;
            }
            string err;
            if (!RocolaOs.GuardaSalida(p.Antes, out err)) { RocolaOs.Apunta(RocolaOs.NombreSalida, "no se pudo volver a " + p.Antes + ": " + err); return; }
            RocolaOs.BorraPruebaSalida();
            RocolaOs.Apunta(RocolaOs.NombreSalida, "sin confirmar " + p.Nueva + ": vuelve a " + p.Antes);
            RocolaOs.ReabreConservando("la salida de sonido de antes (la nueva no se confirmo)");
        }
    }
}
