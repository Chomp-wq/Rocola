// ROCOLA OS (cadena de audio nueva; CADENA_NUEVA_salida.md): LAS HOJAS DE LA SALIDA NUEVA DESDE «Más y medir el DAC...» (la hoja Sonido de
// Ctrl+F4, RocolaOs.SalidaNuevaHoja.cs). Tres hojas modales, con el aspecto de las de Ctrl+F3/Ctrl+F4:
//   LA SALIDA NUEVA     lo abierto (con lo que Linux dice del aparato) y el volumen del dueno a mano; LA SALUD (P11 del 28-11-2026: lo que paso
//                       del techo, la proteccion, los cortes de una fuente, los xruns, la sonoridad de salida de las ultimas canciones y su
//                       dispersion, y la prueba de ganancia constante, RocolaOs.SalidaNuevaSalud.cs); y los botones de las otras dos.
//   MEDIR EL CONVERTIDOR (P7) las instrucciones, «Medir el convertidor» y «Medir la salida verde de la placa», lo que dio (el techo propuesto y
//                       por que tono, lo limpio, el recorte de un solo lado, el ruido y el zumbido, la respuesta, el retraso) y «Guardar el
//                       techo», que pone el nivel con el (P8, RocolaOs.SalidaNuevaTecho.cs) y dice cuantas canciones caben.
//   AJUSTAR EL AMPLIFICADOR (P7) los pasos en palabras sencillas y la senal (RocolaOs.SalidaNuevaAjuste.cs): tocar, parar y lo que suena.
using System;
using System.Drawing;
using System.Globalization;
using System.Text;
using Rocola.Nativo;

namespace Rocola
{
    public partial class Form1
    {
        // LA SALUD, en palabras (la hoja; tambien la orden «salud» del doble de pruebas)
        internal string RocolaOsSalidaNuevaSaludTexto()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("Sobre el techo (").Append(SalidaNuevaMide.D(SalidaNueva.TechoDb).Replace(",0", "")).Append(" dBTP, antes del volumen): ")
              .Append(SalidaNueva.SobreTechoMuestras == 0 ? "ninguna muestra (bien: la meta es cero)" : SalidaNueva.SobreTechoMuestras + " muestras en " + SalidaNueva.SobreTechoVeces + " veces (MAL: la meta es cero)").Append('\n');
            sb.Append("Lo más alto que dieron las fuentes: ").Append(SalidaNueva.PicoMusicaMax > 0 ? SalidaNuevaMide.D(20 * Math.Log10(SalidaNueva.PicoMusicaMax)) + " dBFS" : "— (aún no sonó nada)").Append('\n');
            sb.Append("Protección de 0 dBFS: ").Append(SalidaNueva.ProteccionVeces == 0 ? "no ha actuado" : "ACTUÓ " + SalidaNueva.ProteccionVeces + " veces").Append('\n');
            sb.Append("Cortes de una fuente (no llegó a tiempo): ").Append(SalidaNueva.CortesFuente);
            if (SalidaNueva.CortesFuente > 0) sb.Append(" (").Append(SalidaNueva.Ms(SalidaNueva.CortesCuadros)).Append(" ms en total; el último, ").Append(SalidaNueva.CorteUltimoNombre).Append(", ").Append(SalidaNueva.Ms(SalidaNueva.CorteUltimoCuadros)).Append(" ms)");
            sb.Append(" · xruns: ").Append(SalidaNueva.Xruns).Append(" · caídas: ").Append(SalidaNueva.Caidas).Append('\n');
            string st = SalidaNueva.TarjetaUsb ? SalidaNueva.Stream0(SalidaNueva.TarjetaNumero) : "";
            sb.Append("Linux dice del aparato: ").Append(st.Length > 0 ? st : SalidaNueva.TarjetaUsb ? "(no se pudo leer stream0)" : "(no es USB: no hay stream0)").Append('\n');
            int n; double media;
            double disp = SalidaNueva.Dispersion(out n, out media);
            SalidaNueva.SalidaDeCancion[] ss = SalidaNueva.SalidasRecientes;
            int d = 0, b = 0, e = 0; double bMax = 0;
            foreach (SalidaNueva.SalidaDeCancion s in ss) { if (s.Tipo == 'd') d++; else if (s.Tipo == 'b') { b++; bMax = Math.Max(bMax, s.MasBajaDb); } else if (s.Tipo == 'e') e++; }
            sb.Append("Las últimas canciones (lo que sale de la cadena, sin la noche ni el volumen):\n");
            if (ss.Length == 0) sb.Append("  aún ninguna sonó entera con la cadena nueva.\n");
            else
            {
                sb.Append("  ").Append(n).Append(" medidas que cabían");
                if (n >= 2) sb.Append(": ").Append(SalidaNuevaMide.D(media)).Append(" LU de su objetivo de media, dispersión ").Append(disp.ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ','))
                    .Append(" LU — ").Append(disp <= 0.5 ? "bien (meta 0,5 o menos)" : "MAL (meta 0,5 o menos)");
                sb.Append('\n');
                if (d + b + e > 0) sb.Append("  aparte: ").Append(d).Append(" del disco en racha, ").Append(b).Append(" más bajas por el techo").Append(b > 0 ? " (hasta " + SalidaNuevaMide.D1(bMax) + " dB)" : "").Append(", ").Append(e).Append(" estimadas\n");
                SalidaNueva.SalidaDeCancion u = ss[ss.Length - 1];
                sb.Append("  la última: ").Append(u.Nombre).Append(", ").Append(u.Lufs.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',')).Append(" LUFS\n");
            }
            return sb.ToString();
        }

        // ================================================================== LA HOJA «SALIDA NUEVA» (encima de Ctrl+F4)
        private void RocolaOsSalidaNuevaHoja(RocolaOsVentanaCtx x)
        {
            using (Hoja q = new Hoja(MarcoXp.Dialogo))
            {
                q.Text = "Rocola OS - Salida nueva";
                q.ClientSize = new Size(960, 732);   // del tamano de la hoja madre (Ctrl+F4): la tapa entera; lo de dentro, en un grupo en el mismo sitio de antes (10, 36)
                q.BackColor = x.CFondo;
                q.Font = x.FSub;
                Grupo g = new Grupo(); g.SetBounds(10, 36, 940, 660); g.BackColor = x.CFondo; q.Controls.Add(g);
                Rotulo lT = new Rotulo(); lT.SetBounds(22, 10, 600, 28); lT.BackColor = Color.Transparent; lT.ForeColor = Color.FromArgb(232, 238, 255); lT.Font = x.FTit; lT.Text = "La salida nueva";
                Tarjeta tA = new Tarjeta(); tA.SetBounds(16, 48, 440, 500); tA.Titulo = "LO QUE ESTÁ ABIERTO"; tA.Acento = Color.FromArgb(150, 190, 255);
                Tarjeta tS = new Tarjeta(); tS.SetBounds(472, 48, 452, 500); tS.Titulo = "LA SALUD"; tS.Acento = Color.FromArgb(150, 230, 180);
                g.Controls.Add(lT); g.Controls.Add(tA); g.Controls.Add(tS);
                // ---- lo abierto y el volumen
                Rotulo lD = new Rotulo(); lD.SetBounds(16, 40, 408, 190); lD.BackColor = Color.Transparent; lD.ForeColor = x.CTexto; lD.Font = x.FDes;
                Rotulo lV = new Rotulo(); lV.SetBounds(16, 240, 408, 20); lV.BackColor = Color.Transparent; lV.ForeColor = x.CTexto; lV.Font = x.FNom;
                BotonPlano bMenos = new BotonPlano(); bMenos.SetBounds(16, 266, 128, 34); bMenos.Font = x.FBot; bMenos.Text = "−1 dB";
                BotonPlano bMas = new BotonPlano(); bMas.SetBounds(152, 266, 128, 34); bMas.Font = x.FBot; bMas.Text = "+1 dB";
                BotonPlano bMudo = new BotonPlano(); bMudo.SetBounds(288, 266, 136, 34); bMudo.Font = x.FBot;
                Rotulo lVi = new Rotulo(); lVi.SetBounds(16, 308, 408, 120); lVi.BackColor = Color.Transparent; lVi.ForeColor = x.CTenue; lVi.Font = x.FDes;
                lVi.Text = "El volumen del dueño es el de los botones de atrás de la rocola: 1 dB por toque (apretado, unos 10 por segundo); el silencio con su tecla. "
                    + "Es digital, en coma flotante, antes de la única cuantización a 24 bits; se guarda y vale al volver a arrancar. El control de la tarjeta se "
                    + "puso una vez al 100 % y no se toca. La protección de 0 dBFS no debería actuar nunca: si actúa, se apunta (bitácora de Rocola OS).";
                tA.Controls.Add(lD); tA.Controls.Add(lV); tA.Controls.Add(bMenos); tA.Controls.Add(bMas); tA.Controls.Add(bMudo); tA.Controls.Add(lVi);
                // ---- la salud
                Rotulo lS = new Rotulo(); lS.SetBounds(16, 40, 420, 330); lS.BackColor = Color.Transparent; lS.ForeColor = x.CTexto; lS.Font = x.FDes;
                BotonPlano bConst = new BotonPlano(); bConst.SetBounds(16, 380, 420, 36); bConst.Font = x.FBot;
                Rotulo lC = new Rotulo(); lC.SetBounds(16, 422, 420, 70); lC.BackColor = Color.Transparent; lC.ForeColor = x.CTenue; lC.Font = x.FDes;
                tS.Controls.Add(lS); tS.Controls.Add(bConst); tS.Controls.Add(lC);
                // ---- abajo: las otras dos hojas y Listo
                BotonPlano bMide = new BotonPlano(); bMide.SetBounds(16, 560, 300, 40); bMide.Font = x.FBot; bMide.Text = "Medir el convertidor...";
                bMide.Relleno = Color.FromArgb(96, 70, 30); bMide.Borde = Color.FromArgb(200, 150, 72);
                BotonPlano bAjuste = new BotonPlano(); bAjuste.SetBounds(328, 560, 300, 40); bAjuste.Font = x.FBot; bAjuste.Text = "Ajustar el amplificador...";
                bAjuste.Relleno = Color.FromArgb(96, 70, 30); bAjuste.Borde = Color.FromArgb(200, 150, 72);
                BotonPlano bOk = new BotonPlano(); bOk.SetBounds(784, 560, 140, 40); bOk.Font = x.FBot; bOk.Text = "Listo";
                bOk.Relleno = Color.FromArgb(30, 96, 70); bOk.Borde = Color.FromArgb(72, 182, 132);
                Rotulo lPie = new Rotulo(); lPie.SetBounds(16, 610, 900, 40); lPie.BackColor = Color.Transparent; lPie.ForeColor = x.CTenue; lPie.Font = x.FDes;
                lPie.Text = "Medir el convertidor: su techo, ruido, zumbido, respuesta y retraso (con un cable a la entrada azul). Ajustar el amplificador: una señal y los pasos para su ganancia y su master.";
                g.Controls.Add(bMide); g.Controls.Add(bAjuste); g.Controls.Add(bOk); g.Controls.Add(lPie);
                bOk.Click += delegate { q.Close(); };
                Action pinta = delegate
                {
                    lD.Text = RocolaOsSalidaNuevaTexto(true);
                    lV.Text = "Volumen del dueño: " + SalidaNueva.VolumenDb.ToString(CultureInfo.InvariantCulture) + " dB" + (SalidaNueva.Mudo ? " (en silencio)" : "");
                    bool va = SalidaNueva.Va;
                    bMenos.Enabled = va && SalidaNueva.VolumenDb > SalidaNueva.VolumenMinDb; bMas.Enabled = va && SalidaNueva.VolumenDb < SalidaNueva.VolumenMaxDb;
                    bMudo.Text = SalidaNueva.Mudo ? "Quitar silencio" : "Silencio"; bMudo.Enabled = va;
                    lS.Text = RocolaOsSalidaNuevaSaludTexto();
                    bConst.Text = SalidaNueva.ConstanteCorre ? "Probando la ganancia constante..." : "Probar que la ganancia es constante";
                    bConst.Enabled = !SalidaNueva.ConstanteCorre;
                    lC.Text = SalidaNueva.ConstanteTexto.Length > 0 ? SalidaNueva.ConstanteTexto
                        : "El mismo ruido por la cadena de ahora, tal cual y con escalones de +10 y -10 dB: si nada mueve el nivel, sale igual de 10 ms en 10 ms (no suena: es una cuenta).";
                    bMide.Enabled = va; bAjuste.Enabled = va;
                    foreach (BotonPlano b in new[] { bMenos, bMas, bMudo, bConst, bMide, bAjuste }) b.Invalidate();
                };
                bMenos.Click += delegate { SalidaNueva.CambiaVolumen(-1, false); pinta(); };
                bMas.Click += delegate { SalidaNueva.CambiaVolumen(1, false); pinta(); };
                bMudo.Click += delegate { SalidaNueva.CambiaVolumen(0, true); pinta(); };
                bConst.Click += delegate { RocolaOsSaludPruebaConstante(); pinta(); };
                bMide.Click += delegate { try { RocolaOsSalidaNuevaHojaMide(x); } catch (Exception ex) { RocolaOs.Falla(SalidaNueva.NombreFuncion, "la hoja de medir el convertidor", ex); } pinta(); };
                bAjuste.Click += delegate { try { RocolaOsSalidaNuevaHojaAjuste(x); } catch (Exception ex) { RocolaOs.Falla(SalidaNueva.NombreFuncion, "la hoja de ajustar el amplificador", ex); } pinta(); };
                q.TeclaAntes += delegate (PulsoTecla ke) { if (ke.KeyCode == Tecla.Escape) q.Close(); };
                MonedaTambienAqui(q);
                using (Reloj r = new Reloj("RocolaOs:salida-nueva-hoja", null))
                {
                    r.Interval = 500;
                    r.Tick += delegate { try { pinta(); } catch { } };
                    r.Start();
                    pinta();
                    q.MuestraModal(this);
                    r.Stop();
                }
            }
        }

        // ================================================================== MEDIR EL CONVERTIDOR (P7)
        private void RocolaOsSalidaNuevaHojaMide(RocolaOsVentanaCtx x)
        {
            using (Hoja q = new Hoja(MarcoXp.Dialogo))
            {
                q.Text = "Rocola OS - Medir el convertidor";
                q.ClientSize = new Size(960, 732);   // del tamano de la hoja madre (Ctrl+F4): la tapa entera; lo de dentro, en un grupo en el mismo sitio de antes (10, 36)
                q.BackColor = x.CFondo;
                q.Font = x.FSub;
                Grupo g = new Grupo(); g.SetBounds(10, 36, 940, 660); g.BackColor = x.CFondo; q.Controls.Add(g);
                Rotulo lT = new Rotulo(); lT.SetBounds(22, 10, 600, 28); lT.BackColor = Color.Transparent; lT.ForeColor = Color.FromArgb(232, 238, 255); lT.Font = x.FTit; lT.Text = "Medir el convertidor";
                Tarjeta tI = new Tarjeta(); tI.SetBounds(16, 48, 440, 548); tI.Titulo = "CÓMO SE MIDE"; tI.Acento = Color.FromArgb(255, 196, 120);
                Tarjeta tR = new Tarjeta(); tR.SetBounds(472, 48, 452, 548); tR.Titulo = "LO QUE DIO EL CONVERTIDOR"; tR.Acento = Color.FromArgb(150, 190, 255);
                g.Controls.Add(lT); g.Controls.Add(tI); g.Controls.Add(tR);
                Rotulo lI = new Rotulo(); lI.SetBounds(16, 40, 408, 214); lI.BackColor = Color.Transparent; lI.ForeColor = x.CTenue; lI.Font = x.FDes;
                lI.Text = "1. Un cable RCA de la SALIDA del convertidor (el SMSL SU-1) a la entrada de línea AZUL de la placa (izquierdo y derecho, o solo uno).\n"
                    + "2. Apaga el amplificador o bájalo al mínimo: suenan tonos hasta 0 dBFS (unos 50 s).\n"
                    + "3. Con la rocola callada: mientras mide, lo que suene sigue su curso en silencio.\n"
                    + "4. «Medir»: silencio (ruido y zumbido de 60, 120 y 180 Hz), un chasquido (el retraso real, para los videos), tonos de 1 kHz, 100 Hz y 6 kHz de 0 a -14 dBFS de 1 en 1 dB y a -20 (desde dónde recorta, y si de un solo lado) y un barrido de 15 Hz a 22 kHz (la respuesta). "
                    + "Propone el techo de la cadena nueva: el nivel más alto limpio menos 1 dB, del tono que peor salga.\n"
                    + "La salida verde de la placa se mide igual, con el cable desde ella. (En la consola: rocola-mide-dac.)";
                BotonPlano bMide = new BotonPlano(); bMide.SetBounds(16, 262, 408, 38); bMide.Font = x.FBot; bMide.Relleno = Color.FromArgb(96, 70, 30); bMide.Borde = Color.FromArgb(200, 150, 72);
                BotonPlano bVerde = new BotonPlano(); bVerde.SetBounds(16, 306, 408, 34); bVerde.Font = x.FBot;
                Rotulo lE = new Rotulo(); lE.SetBounds(16, 346, 408, 44); lE.BackColor = Color.Transparent; lE.ForeColor = x.CAviso; lE.Font = x.FDes;
                Rotulo lVt = new Rotulo(); lVt.SetBounds(16, 394, 408, 20); lVt.BackColor = Color.Transparent; lVt.ForeColor = x.CTexto; lVt.Font = x.FNom; lVt.Text = "La salida verde de la placa";
                Rotulo lV = new Rotulo(); lV.SetBounds(16, 416, 408, 124); lV.BackColor = Color.Transparent; lV.ForeColor = x.CTenue; lV.Font = x.FDes;
                tI.Controls.Add(lI); tI.Controls.Add(bMide); tI.Controls.Add(bVerde); tI.Controls.Add(lE); tI.Controls.Add(lVt); tI.Controls.Add(lV);
                Rotulo lR = new Rotulo(); lR.SetBounds(16, 40, 420, 330); lR.BackColor = Color.Transparent; lR.ForeColor = x.CTexto; lR.Font = x.FDes;
                Rotulo lCab = new Rotulo(); lCab.SetBounds(16, 376, 420, 106); lCab.BackColor = Color.Transparent; lCab.ForeColor = x.CTenue; lCab.Font = x.FDes;
                BotonPlano bTecho = new BotonPlano(); bTecho.SetBounds(16, 492, 420, 40); bTecho.Font = x.FBot;
                tR.Controls.Add(lR); tR.Controls.Add(lCab); tR.Controls.Add(bTecho);
                BotonPlano bOk = new BotonPlano(); bOk.SetBounds(784, 608, 140, 38); bOk.Font = x.FBot; bOk.Text = "Listo";
                bOk.Relleno = Color.FromArgb(30, 96, 70); bOk.Borde = Color.FromArgb(72, 182, 132);
                bOk.Click += delegate { q.Close(); };
                g.Controls.Add(bOk);
                string guardado = null;
                bool verdeEsLaSalida = SalidaNuevaMide.SalidaVerde() == SalidaNueva.PcmNombre;
                Action pinta = delegate
                {
                    bool va = SalidaNueva.Va, mide = SalidaNuevaMide.Midiendo;
                    string av = ((int)(SalidaNuevaMide.Avance * 100)).ToString(CultureInfo.InvariantCulture) + " %";
                    bMide.Text = mide && SalidaNuevaMide.QueMide == "convertidor" ? "Midiendo el convertidor... " + av : "Medir el convertidor (unos 50 s)";
                    bVerde.Text = mide && SalidaNuevaMide.QueMide == "verde" ? "Midiendo la verde... " + av : verdeEsLaSalida ? "La verde ya es la salida de la rocola" : "Medir la salida verde de la placa";
                    bMide.Enabled = va && SalidaNueva.Abierta && !mide; bVerde.Enabled = va && !mide && !verdeEsLaSalida;
                    lE.Text = !va ? "Necesita la salida nueva abierta (o «rocola-mide-dac» desde la consola de mantenimiento)." : mide ? SalidaNuevaMide.Estado : SalidaNuevaMide.Estado == "Listo." ? "" : SalidaNuevaMide.Estado;
                    SalidaNuevaMide.Informe v = SalidaNuevaMide.DeLaVerde();
                    lV.Text = v == null ? "Sin medir. Con un adaptador de 3,5 mm a RCA desde la salida verde a la entrada azul, «Medir la salida verde»: para saber cómo sale la placa, por si se usa." : v.Resumen();
                    SalidaNuevaMide.Informe inf = SalidaNuevaMide.DeLaSalida();
                    lR.Text = inf == null ? "Aún sin medir." : inf.Resumen();
                    lCab.Text = RocolaOsTechoTexto();
                    bool hayTecho = inf != null && !double.IsNaN(inf.Techo);
                    bool clave = RocolaOs.ClaveDe(RocolaOsCadenasNuevas.ClaveTecho) != null;
                    string ts = hayTecho ? inf.Techo.ToString("0", CultureInfo.InvariantCulture) : "";
                    bTecho.Text = guardado ?? (hayTecho ? (clave ? "Guardar techo " + ts + " dBTP (y el nivel con él)" : "techo_dbtp=" + ts + " (la cadena nueva aún no lo lee)") : "Guardar el techo (después de medir)");
                    bTecho.Enabled = hayTecho && clave && guardado == null && (int)RocolaOsCadenasNuevas.C != (int)inf.Techo;
                    foreach (BotonPlano b in new[] { bMide, bVerde, bTecho }) b.Invalidate();
                };
                bMide.Click += delegate { guardado = null; SalidaNuevaMide.EmpiezaEnLaRocola("convertidor"); pinta(); };
                bVerde.Click += delegate { SalidaNuevaMide.EmpiezaEnLaRocola("verde"); pinta(); };
                bTecho.Click += delegate
                {
                    SalidaNuevaMide.Informe inf = SalidaNuevaMide.DeLaSalida();
                    if (inf == null || double.IsNaN(inf.Techo)) return;
                    guardado = RocolaOsPonTecho((int)inf.Techo);
                    RocolaOs.Apunta(SalidaNueva.NombreFuncion, guardado + " (de la medida del convertidor)");
                    pinta();
                };
                q.TeclaAntes += delegate (PulsoTecla ke) { if (ke.KeyCode == Tecla.Escape) q.Close(); };
                MonedaTambienAqui(q);
                using (Reloj r = new Reloj("RocolaOs:salida-nueva-mide", null))
                {
                    r.Interval = 500;
                    r.Tick += delegate { try { pinta(); } catch { } };
                    r.Start();
                    pinta();
                    q.MuestraModal(this);
                    r.Stop();
                }
            }
        }

        // ================================================================== AJUSTAR EL AMPLIFICADOR (P7)
        internal static readonly string RocolaOsAjustePasos =
            "1. Antes: baja a cero las perillas de micrófono del amplificador (aunque no haya micrófonos conectados) y apaga lo que mueva el volumen solo: "
            + "limitador, compresor, «loudness» o prioridad de micrófono (la que baja la música cuando alguien habla), si los tiene.\n"
            + "2. Con la rocola callada, toca la señal (abajo). Suena un ruido parejo, así de fuerte suena una canción, y cada 4 segundos una ráfaga corta "
            + "de bajo (80 Hz) o de tono (1 kHz): lo más fuerte que la rocola puede mandar. Va con el volumen de la rocola en 0 dB, aunque los botones estén más abajo.\n"
            + "3. El master: con el ruido sonando, ponlo en lo más fuerte que el bar necesite en una noche llena.\n"
            + "4. La ganancia del canal de la rocola (A o B): súbela poco a poco hasta que el foquito de recorte (clip o peak) apenas parpadee con las ráfagas; "
            + "luego bájala un poco, hasta que ya no parpadee.\n"
            + "5. Listo: la ganancia ya no se toca. El día a día, con los botones de volumen de la rocola (1 dB por toque).";
        private void RocolaOsSalidaNuevaHojaAjuste(RocolaOsVentanaCtx x)
        {
            using (Hoja q = new Hoja(MarcoXp.Dialogo))
            {
                q.Text = "Rocola OS - Ajustar el amplificador";
                q.ClientSize = new Size(960, 732);   // del tamano de la hoja madre (Ctrl+F4): la tapa entera; lo de dentro, en un grupo en el mismo sitio de antes (10, 36)
                q.BackColor = x.CFondo;
                q.Font = x.FSub;
                Grupo g = new Grupo(); g.SetBounds(10, 36, 940, 660); g.BackColor = x.CFondo; q.Controls.Add(g);
                Rotulo lT = new Rotulo(); lT.SetBounds(22, 10, 600, 28); lT.BackColor = Color.Transparent; lT.ForeColor = Color.FromArgb(232, 238, 255); lT.Font = x.FTit; lT.Text = "Ajustar el amplificador";
                Tarjeta tP = new Tarjeta(); tP.SetBounds(16, 48, 440, 548); tP.Titulo = "LOS PASOS"; tP.Acento = Color.FromArgb(255, 196, 120);
                Tarjeta tS = new Tarjeta(); tS.SetBounds(472, 48, 452, 548); tS.Titulo = "LA SEÑAL"; tS.Acento = Color.FromArgb(150, 230, 180);
                g.Controls.Add(lT); g.Controls.Add(tP); g.Controls.Add(tS);
                Rotulo lP = new Rotulo(); lP.SetBounds(16, 40, 408, 490); lP.BackColor = Color.Transparent; lP.ForeColor = x.CTexto; lP.Font = x.FDes; lP.Text = RocolaOsAjustePasos;
                tP.Controls.Add(lP);
                Rotulo lQue = new Rotulo(); lQue.SetBounds(16, 40, 420, 150); lQue.BackColor = Color.Transparent; lQue.ForeColor = x.CTenue; lQue.Font = x.FDes;
                BotonPlano bToca = new BotonPlano(); bToca.SetBounds(16, 200, 420, 44); bToca.Font = x.FBot;
                Rotulo lEst = new Rotulo(); lEst.SetBounds(16, 256, 420, 90); lEst.BackColor = Color.Transparent; lEst.ForeColor = x.CTexto; lEst.Font = x.FNom;
                Rotulo lAv = new Rotulo(); lAv.SetBounds(16, 350, 420, 180); lAv.BackColor = Color.Transparent; lAv.ForeColor = x.CTenue; lAv.Font = x.FDes;
                tS.Controls.Add(lQue); tS.Controls.Add(bToca); tS.Controls.Add(lEst); tS.Controls.Add(lAv);
                BotonPlano bOk = new BotonPlano(); bOk.SetBounds(784, 608, 140, 38); bOk.Font = x.FBot; bOk.Text = "Listo";
                bOk.Relleno = Color.FromArgb(30, 96, 70); bOk.Borde = Color.FromArgb(72, 182, 132);
                bOk.Click += delegate { q.Close(); };
                g.Controls.Add(bOk);
                string dice = "";
                Action pinta = delegate
                {
                    bool billar = localAuto, suena = RocolaOsAjusteSonando;
                    lQue.Text = "Ruido rosa en mono a " + SalidaNuevaMide.D(RocolaOsCadenasNuevas.T).Replace(",0", "") + " LUFS (el nivel de cada canción)"
                        + (billar ? ", con la curva del billar (el modo billar está puesto)" : "")
                        + ", y ráfagas de 80 Hz y de 1 kHz con el pico en " + SalidaNuevaMide.D(RocolaOsCadenasNuevas.C).Replace(",0", "") + " dBFS (el techo). Dura 3 minutos; "
                        + "si alguien pide una canción, se corta sola.";
                    bToca.Text = suena ? "Parar la señal" : "Tocar la señal de ajuste (3 min)";
                    bToca.Relleno = suena ? Color.FromArgb(98, 40, 40) : Color.FromArgb(30, 96, 70);
                    bToca.Borde = suena ? Color.FromArgb(200, 90, 90) : Color.FromArgb(72, 182, 132);
                    bToca.Enabled = SalidaNueva.Va && SalidaNueva.Abierta;
                    string e = RocolaOsAjusteEstado();
                    lEst.Text = e.Length > 0 ? e : dice;
                    lAv.Text = "Con el ruido sonando, la app del celular marca lo que marcará una canción. El techo y el nivel salen de la hoja Cadena (y de la medida del convertidor); "
                        + "si cambian, vuelve a ajustar la ganancia.";
                    bToca.Invalidate();
                };
                bToca.Click += delegate
                {
                    if (RocolaOsAjusteSonando) { RocolaOsAjustePara(); dice = "Parada."; }
                    else dice = RocolaOsAjusteEmpieza();
                    pinta();
                };
                q.TeclaAntes += delegate (PulsoTecla ke) { if (ke.KeyCode == Tecla.Escape) q.Close(); };
                MonedaTambienAqui(q);
                using (Reloj r = new Reloj("RocolaOs:salida-nueva-ajuste", null))
                {
                    r.Interval = 250;
                    r.Tick += delegate { try { pinta(); } catch { } };
                    r.Start();
                    pinta();
                    try { q.MuestraModal(this); }
                    finally { r.Stop(); RocolaOsAjustePara(); }   // (cerrar la hoja para la senal)
                }
            }
        }
    }
}
