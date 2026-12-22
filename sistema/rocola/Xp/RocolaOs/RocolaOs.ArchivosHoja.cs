// ROCOLA OS: LOS DIALOGOS DEL GESTOR DE ARCHIVOS (peticion del dueno del 20-11-2026; FASE11_navegador-archivos.md). La hoja «Archivos» de la antigua
// ventana de Ctrl+F4 se fue con ella: el gestor vive ahora en Ctrl+F3 -> Archivos (RocolaOs.UnicaArchivos.cs: Datos, Memoria USB y Papelera). Aqui quedan los
// dialogos que ese gestor abre: pedir un nombre (renombrar, archivo nuevo), abrir un texto en su editor (hasta 64 KB: se escribe con el teclado;
// «Guardar» -o Ctrl+S- lo guarda de un tiron; las llaves, tapadas salvo con «Mostrar», que pide confirmar, y guardadas 0600; Escape cierra y, si hay
// cambios sin guardar, pregunta) y confirmar. Lo de fuera de los dialogos (las raices, la regla de no salir, las llaves, copiar, guardar...) esta en
// RocolaOs.Archivos.cs; la lista y el editor, en RocolaOs.ArchivosPiezas.cs.
using System;
using System.Drawing;
using System.IO;
using System.Runtime.CompilerServices;
using Rocola.Nativo;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraArchivos()
        {
            int latidos = 0;
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = RocolaOsArchivos.Nombre, Que = "el gestor de archivos de Ctrl+F3 -> Archivos (los datos de la rocola, la papelera y las USB)", DeFabrica = true,
                Claves = new RocolaOsClave[] {
                    RocolaOsClave.Entero("archivos_vista", 0, 0, 1, true, "como se ven los archivos en Ctrl+F3 -> Archivos: 0 iconos (la de fabrica), 1 lista (con casillas para marcar canciones en una USB); los botones ▦ y ☰ de la ventana la cambian y se recuerda"),
                    RocolaOsClave.Entero(RocolaOsPapelera.ClaveTope, 64, 16, 256, true, "el tope de la papelera de Archivos (MB; va en lo aprendido, datos.img, de 512 MB): si lo pasa, se borra lo mas viejo primero; lo de mas de 30 dias, siempre"),
                },
                // (la papelera se vacia sola: al arrancar y cada hora, en un hilo)
                Arranca = f => { RocolaOsPapelera.PurgaDeFondo("al arrancar"); RocolaOsMusicaUsb.QuitaPartesViejasDeFondo(f.AllMusicRoots()); },
                ParaAlCerrar = razon => RocolaOsMusicaUsb.ParaLaCopia(),
                Latido = f => { if (++latidos % 3600 == 0) RocolaOsPapelera.PurgaDeFondo("cada hora"); f.RocolaOsMusicaLatido(); f.RocolaOsArchivosSueltaUsb(); },   // (A, 2-12-2026) y la musica copiada de una USB entra en la pared cuando la rocola esta libre
            });
        }

        // (el boton plano de XP no tiene Visible: se lo pone su caja)
        private static void RocolaOsVe(BotonPlano b, bool si) { CajaPieza c = ((IPieza)b).Caja; if (c.Visible != si) c.Visible = si; }

        // PEDIR UN NOMBRE (renombrar, archivo nuevo): una hoja chica con un renglon que se escribe; null si se cancela o no vale
        private string RocolaOsPideNombre(RocolaOsVentanaCtx x, string titulo, string texto, string inicial, string si)
        {
            string res = null;
            using (Hoja q = new Hoja(MarcoXp.Dialogo))
            using (Rocola.Nativo.Letra fm = Rocola.Nativo.Letra.EnPuntos(Letras.AnchoFijo, 11f))
            {
                q.Text = "Rocola OS - " + titulo;
                q.ClientSize = new Size(600, 230);
                q.BackColor = x.CFondo; q.Font = x.FSub;
                Rotulo lT = new Rotulo(); lT.SetBounds(22, 14, 556, 28); lT.BackColor = Color.Transparent; lT.ForeColor = Color.FromArgb(232, 238, 255); lT.Font = x.FTit; lT.Text = titulo;
                Rotulo lD = new Rotulo(); lD.SetBounds(24, 48, 556, 20); lD.BackColor = Color.Transparent; lD.ForeColor = x.CTenue; lD.Font = x.FSub; lD.Text = texto; lD.UseMnemonic = false;
                RocolaOsEditor ed = new RocolaOsEditor(); ed.UnRenglon = true; ed.Tope = 255; ed.Letra = fm; ed.SetBounds(22, 76, 556, 40); ed.TabIndex = 0;
                ed.Texto = inicial; ed.AlFinal();
                Rotulo lE = new Rotulo(); lE.SetBounds(24, 122, 556, 34); lE.BackColor = Color.Transparent; lE.ForeColor = x.CAviso; lE.Font = x.FDes; lE.UseMnemonic = false;
                BotonPlano bNo = new BotonPlano(); bNo.SetBounds(22, 168, 270, 40); bNo.Font = x.FBot; bNo.TabIndex = 2; bNo.Text = "Cancelar";
                BotonPlano bSi = new BotonPlano(); bSi.SetBounds(308, 168, 270, 40); bSi.Font = x.FBot; bSi.TabIndex = 1; bSi.Text = si;
                bSi.Relleno = Color.FromArgb(30, 96, 70); bSi.Borde = Color.FromArgb(72, 182, 132);
                Action acepta = delegate
                {
                    string n = ed.Texto; string e = RocolaOsArchivos.NombreNoVale(n);
                    if (e != null) { lE.Text = e; ed.Focus(); return; }
                    res = n; q.Close();
                };
                ed.Intro += acepta;
                bSi.Click += delegate { acepta(); };
                bNo.Click += delegate { res = null; q.Close(); };
                q.Controls.Add(ed); q.Controls.Add(bSi); q.Controls.Add(bNo); q.Controls.Add(lT); q.Controls.Add(lD); q.Controls.Add(lE);
                q.TeclaAntes += delegate (PulsoTecla ke) { if (ke.KeyCode == Tecla.Escape) { res = null; q.Close(); } };
                // (SIN MonedaTambienAqui: aqui se escribe, y el monedero y el teclado son la misma tecla para la rocola: cada moneda seria una
                // letra perdida -y un credito-. Con este dialogo abierto las monedas no cuentan; con la ventana de ajustes si)
                q.MuestraModal(x.Dlg);
            }
            return res;
        }

        // ABRIR UN TEXTO (o uno nuevo) en su hoja; devuelve lo que paso (o null si no se hizo nada). llaveFija: es una llave aunque su nombre de
        // ahora no lo diga (en la papelera: por su ruta de antes)
        private string RocolaOsAbreTexto(RocolaOsVentanaCtx x, RocolaOsRaiz raiz, string ruta, bool nuevo, bool llaveFija)
        {
            RocolaOsArchivos.Texto t;
            if (nuevo) t = new RocolaOsArchivos.Texto { Contenido = "", FinalConSalto = true };
            else
            {
                if (!RocolaOsArchivos.Dentro(raiz.Ruta, ruta)) return "Ese archivo no es de la rocola.";
                if (raiz.Escribe && RocolaOsArchivos.EsEnlace(ruta)) return "Es un enlace: no se abre aquí.";
                string err; t = RocolaOsArchivos.LeeTexto(ruta, out err);
                if (t == null) return err;
            }
            bool llave = llaveFija || RocolaOsArchivos.EsLlave(ruta, raiz.Ruta);
            bool enPapelera = raiz.Tipo == RocolaOsArchivos.TPapelera;
            bool solo = !raiz.Escribe || t.SoloLeer;
            string res = null;
            using (Hoja q = new Hoja(MarcoXp.Dialogo))
            using (Rocola.Nativo.Letra fm = Rocola.Nativo.Letra.EnPuntos(Letras.AnchoFijo, 10f))
            {
                string nom = Path.GetFileName(ruta);
                q.Text = "Rocola OS - " + nom;
                q.ClientSize = new Size(960, 732);   // del tamano de la hoja madre (la ventana de ajustes): la tapa entera; lo de dentro, en un grupo en el mismo sitio de antes (20, 36)
                q.BackColor = x.CFondo; q.Font = x.FSub;
                Grupo g = new Grupo(); g.SetBounds(20, 36, 920, 660); g.BackColor = x.CFondo; q.Controls.Add(g);
                Rotulo lT = new Rotulo(); lT.SetBounds(22, 10, 876, 28); lT.BackColor = Color.Transparent; lT.ForeColor = Color.FromArgb(232, 238, 255); lT.Font = x.FTit; lT.Text = nom; lT.UseMnemonic = false;
                Rotulo lD = new Rotulo(); lD.SetBounds(24, 42, 876, 36); lD.BackColor = Color.Transparent; lD.ForeColor = x.CTenue; lD.Font = x.FDes; lD.UseMnemonic = false;
                lD.Text = ruta + (nuevo ? " (nuevo)" : "") + "\n" + (enPapelera ? "Está en la papelera: solo se ve" + (llave ? " (es una llave: siempre tapada, aquí no se muestra)." : ".") : solo ? (t.Aviso ?? "Solo se ve (memoria USB).") : llave ? "Es una llave: se ve tapada (de cada renglón, los 3 primeros y los 3 últimos; los cortos, enteros) y se guarda con permisos 0600." : "Texto. Guardar (o Ctrl+S) lo guarda; Escape cierra.");
                RocolaOsEditor ed = new RocolaOsEditor(); ed.SetBounds(22, 84, 876, 486); ed.Letra = fm; ed.TabIndex = 0;
                ed.SoloLeer = solo; ed.Tapado = llave; ed.Texto = t.Contenido;
                Rotulo lE = new Rotulo(); lE.SetBounds(24, 576, 600, 22); lE.BackColor = Color.Transparent; lE.ForeColor = x.CTenue; lE.Font = x.FDes; lE.UseMnemonic = false;
                BotonPlano bGuarda = new BotonPlano(); bGuarda.SetBounds(22, 604, 220, 40); bGuarda.Font = x.FBot; bGuarda.TabIndex = 1; bGuarda.Text = "Guardar";
                bGuarda.Relleno = Color.FromArgb(30, 96, 70); bGuarda.Borde = Color.FromArgb(72, 182, 132);
                BotonPlano bMuestra = new BotonPlano(); bMuestra.SetBounds(258, 604, 220, 40); bMuestra.Font = x.FBot; bMuestra.TabIndex = 2; bMuestra.Text = "Mostrar";
                BotonPlano bCierra = new BotonPlano(); bCierra.SetBounds(678, 604, 220, 40); bCierra.Font = x.FBot; bCierra.TabIndex = 3; bCierra.Text = "Cerrar";
                bGuarda.Name = "EditorGuarda"; bMuestra.Name = "EditorMuestra"; bCierra.Name = "EditorCierra";   // (para las pruebas)
                RocolaOsVe(bGuarda, !solo); RocolaOsVe(bMuestra, llave && !enPapelera);   // (en la papelera una llave nunca se ve entera)
                Action info = delegate
                {
                    lE.Text = "Renglón " + (ed.Fila + 1) + " de " + ed.Renglones + ", columna " + (ed.Columna + 1) + (ed.Cambiado ? " · con cambios sin guardar" : "") + (llave ? (ed.Tapado ? " · tapada" : " · A LA VISTA") : "");
                };
                bool guardado = false;
                Action guarda = delegate
                {
                    if (solo) return;
                    string e = RocolaOsArchivos.GuardaTexto(raiz, ruta, ed.Texto, t.Crlf, t.Bom, t.FinalConSalto || nuevo || llave, llave);
                    RocolaOs.ArchivoDeLosDatosTocado(ruta);   // (30-11-2026, revision)
                    if (e != null) { lE.Text = e; lE.ForeColor = x.CAviso; return; }
                    ed.Cambiado = false; guardado = true; nuevo = false;
                    RocolaOs.Apunta(RocolaOsArchivos.Nombre, "guardado: " + nom + (llave ? " (llave, 0600)" : ""));   // (nunca lo de dentro)
                    lE.ForeColor = Color.FromArgb(120, 230, 165); info(); lE.Text = "Guardado. " + lE.Text;
                };
                Func<bool> puedeCerrar = delegate
                {
                    if (!ed.Cambiado || solo) return true;
                    return RocolaOsConfirma(new RocolaOsVentanaCtx { Dlg = q, FTit = x.FTit, FSub = x.FSub, FNom = x.FNom, FVal = x.FVal, FDes = x.FDes, FBot = x.FBot, FInt = x.FInt },
                        "¿Cerrar sin guardar?", "Lo que cambiaste en «" + nom + "» se pierde.", "Sí, cerrar");
                };
                ed.Cambia += delegate { lE.ForeColor = x.CTenue; };
                ed.Guarda += delegate { guarda(); };
                bGuarda.Click += delegate { guarda(); ed.Focus(); };
                bMuestra.Click += delegate
                {
                    if (!ed.Tapado) { ed.Tapado = true; bMuestra.Text = "Mostrar"; ((IPieza)ed).Caja.Invalidate(); info(); ed.Focus(); return; }
                    if (RocolaOsConfirma(new RocolaOsVentanaCtx { Dlg = q, FTit = x.FTit, FSub = x.FSub, FNom = x.FNom, FVal = x.FVal, FDes = x.FDes, FBot = x.FBot, FInt = x.FInt },
                        "¿Mostrar la llave?", "Se verá entera en la pantalla: cualquiera que la mire la puede copiar.", "Sí, mostrar"))
                    { ed.Tapado = false; bMuestra.Text = "Tapar"; ((IPieza)ed).Caja.Invalidate(); RocolaOs.Apunta(RocolaOsArchivos.Nombre, "llave a la vista: " + nom); }
                    info(); ed.Focus();
                };
                bCierra.Click += delegate { if (puedeCerrar()) q.Close(); };
                g.Controls.Add(ed); g.Controls.Add(bGuarda); g.Controls.Add(bMuestra); g.Controls.Add(bCierra); g.Controls.Add(lT); g.Controls.Add(lD); g.Controls.Add(lE);
                q.TeclaAntes += delegate (PulsoTecla ke) { if (ke.KeyCode == Tecla.Escape) { if (puedeCerrar()) q.Close(); } };
                using (Reloj r = new Reloj("RocolaOs:archivos-editor", null))
                {
                    r.Interval = 250; r.Tick += delegate { if (!lE.Text.StartsWith("Guardado", StringComparison.Ordinal) && !lE.Text.StartsWith("No ", StringComparison.Ordinal) && !lE.Text.StartsWith("Pasa", StringComparison.Ordinal)) info(); };
                    info(); r.Start();
                    // (SIN MonedaTambienAqui: aqui se escribe, y el monedero y el teclado son la misma tecla para la rocola: cada moneda seria una
                    // letra perdida -y un credito-. Con este dialogo abierto las monedas no cuentan; con la ventana de ajustes si)
                    q.MuestraModal(x.Dlg);
                    r.Stop();
                }
                if (guardado) res = "Guardado: " + ruta + (llave ? " (llave, permisos 0600)." : ".");
            }
            return res;
        }

        // UNA CONFIRMACION como «¿Se ve bien?» de la hoja Pantalla: «No» con el foco (Intro o Escape sin mirar: no) y el boton de si.
        internal bool RocolaOsConfirma(RocolaOsVentanaCtx x, string titulo, string texto, string si, bool verde = false)
        {
            // (la 55) si lo pide una orden del telefono, la pregunta va EN EL TELEFONO: nada se abre en la pantalla de la rocola (RocolaOs.TelefonoAjustes.cs)
            C59Preguntas++;   // (la 59) lo que pregunta no se regresa solo desde «Lo que moviste»
            Func<string, string, string, bool> deTelefono = telAjConfirma;
            if (deTelefono != null) return deTelefono(titulo, texto, si);
            bool ok = false;
            using (Hoja q = new Hoja(MarcoXp.Dialogo))
            {
                q.Text = "Rocola OS";
                q.ClientSize = new Size(520, 200);
                q.BackColor = x.CFondo; q.Font = x.FSub;
                Rotulo lT = new Rotulo(); lT.SetBounds(22, 14, 476, 28); lT.BackColor = Color.Transparent; lT.ForeColor = Color.FromArgb(232, 238, 255); lT.Font = x.FTit; lT.Text = titulo; lT.UseMnemonic = false;
                Rotulo lD = new Rotulo(); lD.SetBounds(24, 52, 476, 70); lD.BackColor = Color.Transparent; lD.ForeColor = x.CTenue; lD.Font = x.FSub; lD.Text = texto; lD.UseMnemonic = false;
                BotonPlano bNo = new BotonPlano(); bNo.SetBounds(22, 138, 230, 40); bNo.Font = x.FBot; bNo.TabIndex = 0; bNo.Text = "No";
                BotonPlano bSi = new BotonPlano(); bSi.SetBounds(268, 138, 230, 40); bSi.Font = x.FBot; bSi.TabIndex = 1; bSi.Text = si;
                bSi.Relleno = Color.FromArgb(110, 40, 46); bSi.Borde = Color.FromArgb(220, 96, 96);
                if (verde) { bSi.Relleno = Color.FromArgb(34, 104, 74); bSi.Borde = Color.FromArgb(70, 170, 122); }   // (el mismo verde del boton «Copiar a la música de la rocola»: ArchivosGestorPiezas, Estilo 1)
                bNo.Name = "ConfirmaNo"; bSi.Name = "ConfirmaSi";   // (para las pruebas: ROCOLA_PULSA «toca:ConfirmaSi»)
                bNo.Click += delegate { ok = false; q.Close(); };
                bSi.Click += delegate { ok = true; q.Close(); };
                q.Controls.Add(bNo); q.Controls.Add(bSi); q.Controls.Add(lT); q.Controls.Add(lD);
                q.TeclaAntes += delegate (PulsoTecla ke) { if (ke.KeyCode == Tecla.Escape) { ok = false; q.Close(); } };
                MonedaTambienAqui(q);
                q.MuestraModal(x.Dlg);
            }
            return ok;
        }
    }
}
