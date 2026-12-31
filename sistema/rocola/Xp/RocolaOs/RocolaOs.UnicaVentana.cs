// ROCOLA OS (ventana unica de ajustes): LA VENTANA (RocolaOs.Unica.cs explica como se declaran las secciones). Una Hoja de 960x732 por dentro, como
// las de hoy (con su barra cabe en 1024x768), modal, con la columna de secciones a la izquierda (168 px, con las luces de estado abajo), la cabecera
// (titulo y UN renglon), las pestanas, las tarjetas en dos columnas (con visor que desplaza si no caben) y el pie con «Listo». Las hojas interiores
// cambian la zona de la derecha y vuelven de a un paso (el boton «‹ Seccion» o Escape); Escape desde una seccion cierra.
// Al abrirse y cerrarse hace lo mismo que Ctrl+F3 y Ctrl+F4 de hoy: modal, maintMode, ajustesAbiertos (no se anida), la flecha del raton, la moneda
// cuenta con ella abierta, la musica sigue, y al cerrar guarda (SaveConfigPrefs) y avisa «Ajustes guardados» si algo cambio. Los ajustes se guardan
// ademas medio segundo despues de tocarlos (GuardaAlMomento, como hoy).
using System;
using System.Collections.Generic;
using System.Drawing;
using Rocola.Nativo;

namespace Rocola
{
    // LO QUE UN DIALOGO NECESITA PARA PARECERSE A LA VENTANA: las letras, los colores y la hoja sobre la que se abre. Lo arman UnicaVentanaCtx y UnicaCtxAntiguo
    // (RocolaOs.UnicaEquipo.cs, UnicaCielo.cs) para los dialogos de siempre («¿Se ve bien?», las fechas, el editor de Archivos...), que lo piden con este nombre.
    internal sealed class RocolaOsVentanaCtx
    {
        internal Hoja Dlg;
        internal Letra FTit, FSub, FNom, FVal, FDes, FBot, FInt;
        internal Color CTexto = Color.FromArgb(222, 230, 250), CTenue = Color.FromArgb(138, 149, 182), CApagado = Color.FromArgb(96, 104, 128),
            CFondo = Color.FromArgb(11, 14, 32), CAviso = Color.FromArgb(255, 196, 96);
    }

    public partial class Form1
    {
        // «donde»: null = la primera pagina de la primera seccion; si no, «seccion», «seccion/hoja» o «seccion#pestana» (lo usa Equipo para volver a «La rocola»
        // tras medir). Con ROCOLA_VENTANA_UNICA_VA se abre ahi cuando nadie dice nada: ayuda solo para las capturas y las pruebas.
        private void AbreUnica(string donde = null)
        {
            if (ajustesAbiertos || IsDisposed || Disposing) return;   // (un atajo reenviado no anida otra ventana)
            ajustesAbiertos = true;
            if (searchOpen) CloseSearch();
            bool wasMaint = maintMode;
            maintMode = true;   // el dialogo modal necesita quedarse al frente; se devuelve en el finally (como VentanaAjustes)
            UnicaVentana v = null;
            try
            {
                PantallaRocola.EnsenaFlecha();
                v = new UnicaVentana(this, donde);
                RocolaOsRed.Arranca();   // (la prueba de internet cada 30 s: solo existe con la ventana abierta)
                EmpiezaGuardadoAlMomento();
                v.Dlg.TeclaAntes += v.AlTecla;
                v.Dlg.TeclaArribaAntes += v.AlTeclaArriba;
                MonedaTambienAqui(v.Dlg);   // y una moneda con la ventana abierta tambien cuenta
                using (Reloj tic = new Reloj("RocolaOs:ventana-unica", null))
                {
                    tic.Interval = 500;
                    tic.Tick += delegate { v.Latido(false); GuardaAlMomento(); };
                    tic.Start();
                    RocolaOs.Apunta("ventana-unica", "Ctrl+F3 (la ventana unica) abierta");
                    UnicaCompruebaClavesDeXp();
                    v.Dlg.MuestraModal(this);
                    tic.Stop();
                }
                v.AlCerrar();
                try { string tocados = v.Ctx.TocadosTexto(); if (tocados != null) RocolaOs.Apunta("ventana-unica", "cerrada; se movio: " + tocados); } catch { }
                if (v.Ctx.Hubo && !IsDisposed && !Disposing && !startupClosing) { SaveConfigPrefs(); ShowToast("Ajustes guardados", Color.FromArgb(40, 130, 90)); }
            }
            catch (Exception ex) { RocolaOs.Falla("ventana-unica", "Ctrl+F3", ex); }
            finally
            {
                try { RocolaOsRed.Para(); } catch { }
                try { if (v != null) v.Dispose(); } catch { }
                try { PantallaRocola.EscondeFlecha(); } catch { }
                maintMode = wasMaint;
                ajustesAbiertos = false;
                ForceFocus();
            }
        }

        // (para las pruebas: con ROCOLA_VENTANA_UNICA_COMPRUEBA=1, la primera vez que se abre la ventana se mira, con el Form1 de verdad, que la
        // clave de rocola_config.txt que declara cada mando -claveConfig- es una de las que XP guarda; --prueba-unica no puede: su Form1 no esta
        // construido y TextoConfig no se arma. Deja un renglon en la bitacora; en el bar no se hace)
        private static bool unicaClavesMiradas;
        private void UnicaCompruebaClavesDeXp()
        {
            if (unicaClavesMiradas) return;
            unicaClavesMiradas = true;
            try
            {
                if (Environment.GetEnvironmentVariable("ROCOLA_VENTANA_UNICA_COMPRUEBA") != "1") return;
                string cfg = "\n" + TextoConfig().Replace("\r", "");
                int n = 0, con = 0; List<string> mal = new List<string>();
                foreach (UnicaFila fila in UnicaTodasLasFilas(this, new UnicaCtx { F = this }))
                {
                    UnicaMando m = fila as UnicaMando;
                    if (m == null) continue;
                    n++;
                    if (m.ClaveConfig == null) continue;
                    con++;
                    if (!cfg.Contains("\n" + m.ClaveConfig + "=")) mal.Add("«" + m.Nombre + "» -> " + m.ClaveConfig + "=");
                }
                RocolaOs.Apunta("ventana-unica", "claves de XP: " + n + " mandos, " + con + " con clave de rocola_config.txt; "
                    + (mal.Count == 0 ? "todas las guarda XP" : "NO las guarda XP: " + string.Join("; ", mal.ToArray())));
            }
            catch (Exception ex) { RocolaOs.Falla("ventana-unica", "comprobar las claves de XP", ex); }
        }

        internal sealed partial class UnicaVentana : IDisposable   // (FV4) partial: F8 y F9 en RocolaOs.UnicaBusca.cs y RocolaOs.UnicaVistazo.cs
        {
            // la maqueta (966x764 con su marco; por dentro 960x732)
            internal const int AnchoRail = 168, AltoCuerpo = 680, XPag = 188, AnchoPag = 752, AnchoCol = 369, Sep = 14, YTitulo = 12, YContenido = 72, YConTabs = 114, YFinal = 668;
            internal readonly Form1 F;
            internal readonly Hoja Dlg;
            internal readonly UnicaCtx Ctx;
            internal readonly UnicaSeccion[] Secs;
            private readonly Rocola.Nativo.Letra fTit, fSub, fNom, fVal, fDes, fBot, fMarca;
            private readonly List<UnicaBotonSeccion> botones = new List<UnicaBotonSeccion>();
            private readonly List<BotonPlano> tabs = new List<BotonPlano>();
            private readonly List<string> pila = new List<string>();
            private readonly Dictionary<string, string> titulos = new Dictionary<string, string>();
            private Rotulo lTit, lSub, lPie;
            private BotonPlano bVolver, bOk;
            private UnicaVisor visor;
            private Grupo cont;
            private UnicaLuzPieza[] luces = new UnicaLuzPieza[3];
            private Rotulo[] lucesTxt = new Rotulo[4];
            private int sec, pest, ticks;
            private UnicaHoja hojaActual;
            internal List<UnicaTarjeta> Tarjetas = new List<UnicaTarjeta>();
            internal UnicaVisor Visor { get { return visor; } }
            internal Grupo Cont { get { return cont; } }
            internal string HojaAbierta { get { return pila.Count > 0 ? pila[pila.Count - 1] : null; } }
            internal List<string> LucesTexto = new List<string>();
            internal string TituloActual { get { return lTit.Text; } }
            // lo que mide el titulo de una tarjeta (para la prueba: la letra de Tarjeta, 10,5 puntos en negrita)
            internal int AnchoTituloTarjeta(string t) { using (Rocola.Nativo.Letra l = Rocola.Nativo.Letra.EnPuntos(FamiliaUi(), 10.5f, true)) return TextoGdi.Mide(t, l).Width; }

            internal UnicaVentana(Form1 f, string donde = null)
            {
                F = f;
                string ff = FamiliaUi();
                fTit = Rocola.Nativo.Letra.EnPuntos(ff, 15f, true); fSub = Rocola.Nativo.Letra.EnPuntos(ff, 9.5f); fNom = Rocola.Nativo.Letra.EnPuntos(ff, 10f, true);
                fVal = Rocola.Nativo.Letra.EnPuntos(ff, 11f, true); fDes = Rocola.Nativo.Letra.EnPuntos(ff, 8.5f); fBot = Rocola.Nativo.Letra.EnPuntos(ff, 9f, true);
                fMarca = Rocola.Nativo.Letra.EnPuntos(ff, 14.5f, true);
                Dlg = new Hoja(MarcoXp.Dialogo);
                Ctx = new UnicaCtx { F = f, Dlg = Dlg, FTit = fTit, FSub = fSub, FNom = fNom, FVal = fVal, FDes = fDes, FBot = fBot };
                Ctx.AbreFn = Abre; Ctx.ReconstruyeFn = delegate { Pagina(); }; Ctx.RefrescaFn = delegate { Latido(true); }; Ctx.VuelveFn = Vuelve; Ctx.AyudaFn = PonAyuda;
                Secs = UnicaTodas();
                Dlg.Text = "Rocola · Ajustes";
                Dlg.ClientSize = new Size(960, 732);   // como las de hoy: con su barra de titulo cabe en 1024x768
                Dlg.BackColor = Ctx.CFondo;
                Dlg.Font = fSub;
                ArmaMarco();
                // (donde abre: «donde», o, para las capturas y las pruebas, ROCOLA_VENTANA_UNICA_VA=«seccion» o «seccion/hoja» o «seccion#pestana»)
                try
                {
                    string va = donde ?? Environment.GetEnvironmentVariable("ROCOLA_VENTANA_UNICA_VA");
                    if (!string.IsNullOrEmpty(va))
                    {
                        string[] pp = va.Split('/', '#'); int k = Array.FindIndex(Secs, x => x.Id == pp[0]);
                        if (k >= 0) { sec = k; if (pp.Length > 1 && va.Contains("#")) int.TryParse(pp[1], out pest); else if (pp.Length > 1) pila.Add(pp[1]); }
                    }
                }
                catch { }
                try { EligeAlAbrir(donde, Environment.GetEnvironmentVariable("ROCOLA_VENTANA_UNICA_VA")); } catch { }   // (FV4) F9 abre en «De un vistazo»; F8, para las capturas, con algo escrito
                Pagina();
                Luces();
            }

            // (la 55, TEA) el pie dice la descripcion del mando sobre el que esta el raton (hasta dos renglones) y, sin ella, lo de siempre
            private const string PieNormal = "Todo se guarda solo al tocarlo. Esc vuelve un paso; desde una sección, cierra.";
            private void PonAyuda(string t)
            {
                if (lPie == null) return;
                if (string.IsNullOrEmpty(t)) { lPie.SetBounds(20, AltoCuerpo + 18, 700, 18); lPie.ForeColor = Ctx.CTenue; lPie.Text = PieNormal; }
                else { lPie.SetBounds(20, AltoCuerpo + 8, 700, 36); lPie.ForeColor = Ctx.CTexto; lPie.Text = t; }
            }

            // ---------------------------------------------------------------- el marco fijo
            private void ArmaMarco()
            {
                Grupo rail = new Grupo(); rail.SetBounds(0, 0, AnchoRail, AltoCuerpo); rail.BackColor = Color.FromArgb(8, 11, 26);
                Grupo rayaV = new Grupo(); rayaV.SetBounds(AnchoRail, 0, 1, AltoCuerpo); rayaV.BackColor = Color.FromArgb(30, 38, 72);
                Grupo rayaH = new Grupo(); rayaH.SetBounds(0, AltoCuerpo, 960, 1); rayaH.BackColor = Color.FromArgb(30, 38, 72);
                lPie = new Rotulo(); lPie.SetBounds(20, AltoCuerpo + 18, 700, 18); lPie.BackColor = Color.Transparent; lPie.ForeColor = Ctx.CTenue; lPie.Font = fDes;
                lPie.Text = PieNormal;
                bOk = new BotonPlano(); bOk.SetBounds(960 - 16 - 140, AltoCuerpo + 8, 140, 36); bOk.Font = fBot; bOk.Text = "Listo"; bOk.Name = "UnicaListo";
                bOk.Relleno = Color.FromArgb(30, 96, 70); bOk.Borde = Color.FromArgb(72, 182, 132);
                bOk.Click += delegate { Dlg.Close(); };
                // la columna
                Rotulo marca = new Rotulo(); marca.SetBounds(18, 12, 140, 30); marca.BackColor = Color.Transparent; marca.ForeColor = Color.White; marca.Font = fMarca; marca.Text = "Ajustes";
                rail.Controls.Add(marca);
                for (int i = 0; i < Secs.Length; i++)
                {
                    int k = i;
                    UnicaBotonSeccion b = new UnicaBotonSeccion(Secs[i].NombreCorto ?? Secs[i].Nombre, Secs[i].Color, Secs[i].Falta, fNom);
                    b.SetBounds(10, 58 + (i + RailDesde) * 43, 148, 38);   // (FV4) RailDesde: 1 si arriba va «De un vistazo» (F9); si no, 0 y todo como antes
                    ((IPieza)b).Caja.Name = "UnicaSeccion:" + Secs[i].Id;   // (para las pruebas: ROCOLA_PULSA «toca:UnicaSeccion:cielo»)
                    b.Elige += delegate { VaASeccion(k); };
                    botones.Add(b); rail.Controls.Add(b);
                }
                Grupo sepLuces = new Grupo(); sepLuces.SetBounds(10, AltoCuerpo - 96, 148, 1); sepLuces.BackColor = Color.FromArgb(30, 38, 72); rail.Controls.Add(sepLuces);
                for (int i = 0; i < 4; i++)
                {
                    int y = AltoCuerpo - 86 + i * 19;
                    if (i < 3) { luces[i] = new UnicaLuzPieza(); luces[i].SetBounds(18, y + 5, 8, 8); rail.Controls.Add(luces[i]); }
                    lucesTxt[i] = new Rotulo(); lucesTxt[i].SetBounds(i < 3 ? 31 : 18, y, i < 3 ? 130 : 140, 17); lucesTxt[i].BackColor = Color.Transparent;
                    lucesTxt[i].ForeColor = Ctx.CTenue; lucesTxt[i].Font = fDes; rail.Controls.Add(lucesTxt[i]);
                }
                // la cabecera
                lTit = new Rotulo(); lTit.SetBounds(XPag, YTitulo, 560, 28); lTit.BackColor = Color.Transparent; lTit.ForeColor = Color.White; lTit.Font = fTit;
                lSub = new Rotulo(); lSub.SetBounds(XPag, 43, AnchoPag, 18); lSub.BackColor = Color.Transparent; lSub.ForeColor = Ctx.CTenue; lSub.Font = fSub;
                bVolver = new BotonPlano(); bVolver.SetBounds(XPag, YTitulo, 80, 28); bVolver.Font = fBot; bVolver.Name = "UnicaVolver";
                bVolver.Relleno = Color.FromArgb(28, 34, 62); bVolver.Borde = Color.FromArgb(60, 72, 118); bVolver.ForeColor = Color.FromArgb(222, 230, 250);
                bVolver.Click += delegate { Vuelve(); };
                visor = new UnicaVisor(); visor.SetBounds(XPag, YContenido, AnchoPag, YFinal - YContenido);
                // (el orden: lo que se tabula, primero; los rotulos y las rayas, despues)
                Dlg.Controls.Add(bVolver);
                Dlg.Controls.Add(visor);
                Dlg.Controls.Add(bOk);
                Dlg.Controls.Add(lTit); Dlg.Controls.Add(lSub); Dlg.Controls.Add(lPie);
                Dlg.Controls.Add(rail); Dlg.Controls.Add(rayaV); Dlg.Controls.Add(rayaH);
                this.rail = rail; ArmaExtras();   // (FV4) la caja de F8 y el boton de F9, solo si su clave esta encendida
            }

            // ---------------------------------------------------------------- la pagina de ahora
            private bool avisoNoCabe;
            // EL FOCO AL REHACER LA PAGINA (1-12-2026): la pieza con el foco se desecha con la pagina vieja y la hoja se lo pasaba a la siguiente que
            // quedara en pie, que es «Listo»: elegir un tamano con Intro dejaba el teclado en «Listo» (otro Intro cerraba la ventana) y Tab volvia a empezar.
            // Ahora, si el foco estaba en lo que se rehace (la pagina o sus pestanas), lo recibe la pieza que se LLAMA igual en la pagina nueva (el mismo
            // mando, la misma pestana; al volver de una hoja interior, el boton que la abrio) y, si no hay, la primera de la pagina.
            private readonly List<string> focoAlAbrir = new List<string>();   // (por cada hoja interior abierta, el nombre del boton que la abrio)
            private string focoAlVolver;
            private string NombreDelFoco() { try { IPieza fo = Hoja.Foco as IPieza; return fo != null && !fo.Caja.IsDisposed && fo.Caja.Hoja == Dlg ? fo.Caja.Name : null; } catch { return null; } }
            private bool FocoEnLaPagina()
            {
                try
                {
                    if (visor != null && Dlg.ContieneFoco(visor)) return true;
                    if (bVolver != null && Dlg.ContieneFoco(bVolver)) return true;   // («‹ Seccion» se esconde al volver)
                    foreach (BotonPlano t in tabs) if (Dlg.ContieneFoco(t)) return true;
                }
                catch { }
                return false;
            }
            internal void Pagina()
            {
                bool focoSeVa = FocoEnLaPagina() || focoAlVolver != null;
                string focoNombre = focoAlVolver ?? (focoSeVa ? NombreDelFoco() : null); focoAlVolver = null;
                SalirDeLaHoja();
                foreach (BotonPlano t in tabs) { Dlg.Controls.Remove(t); ((IPieza)t).Caja.Desecha(null); }
                tabs.Clear();
                UnicaSeccion s = Secs[sec];
                bool enHoja = especial == 0 && pila.Count > 0;   // (FV4) especial: «De un vistazo» (F9) o lo que se busco (F8)
                UnicaTarjeta[] ts = null; hojaActual = null;
                string padreTitulo = s.Nombre;
                try
                {
                    if (especial != 0) ts = TarjetasEspeciales();
                    else if (s.Falta) ts = new[] { UnicaTarjeta.Nueva("FALTA", s.Color, -1, UnicaFilas.Texto(() => "Esta sección todavía no está armada.")) };
                    else if (enHoja)
                    {
                        hojaActual = s.Hoja != null ? s.Hoja(F, Ctx, pila[pila.Count - 1]) : null;
                        if (hojaActual != null) { ts = hojaActual.Tarjetas; titulos[pila[pila.Count - 1]] = hojaActual.Titulo; }
                        if (pila.Count > 1) { string t; if (titulos.TryGetValue(pila[pila.Count - 2], out t)) padreTitulo = t; }
                    }
                    else ts = s.Tarjetas != null ? s.Tarjetas(F, Ctx, pest) : null;
                }
                catch (Exception ex) { RocolaOs.Falla("ventana-unica", "armar «" + s.Nombre + "»", ex); ts = null; }
                if (ts == null) ts = new[] { UnicaTarjeta.Nueva("NO SE PUDO ARMAR", Ctx.CAviso, -1, UnicaFilas.Texto(() => "Algo falló al armar esta página; quedó apuntado en la bitácora.")) };
                // la cabecera
                string titulo = especial != 0 ? TituloEspecial() : enHoja ? (hojaActual != null ? hojaActual.Titulo : pila[pila.Count - 1]) : s.Nombre;
                Dlg.Text = "Rocola · Ajustes · " + (especial != 0 ? titulo : s.Nombre + (enHoja ? " · " + titulo : ""));
                lTit.Text = titulo;
                int xt = XPag;
                if (enHoja)
                {
                    bVolver.Text = "‹ " + padreTitulo;
                    int w = TextoGdi.Mide(bVolver.Text, fBot).Width + 28;
                    // (barrido 70) si el nombre de donde se viene no deja caber el titulo, «Atras» (el nombre sigue en el renglon de abajo)
                    if (TextoGdi.Mide(titulo, lTit.Font).Width > AnchoTitulo(XPag + w + 12)) { bVolver.Text = "‹ Atrás"; w = TextoGdi.Mide(bVolver.Text, fBot).Width + 28; }
                    bVolver.SetBounds(XPag, YTitulo, w, 28); ((IPieza)bVolver).Caja.Visible = true; xt = XPag + w + 12;
                    lSub.Text = hojaActual != null && hojaActual.Subtitulo != null ? hojaActual.Subtitulo : "Esc o «‹ " + padreTitulo + "» para volver.";
                }
                else { ((IPieza)bVolver).Caja.Visible = false; lSub.Text = especial != 0 ? SubtituloEspecial() : s.Subtitulo ?? ""; }
                lTit.SetBounds(xt, YTitulo, AnchoTitulo(xt), 28);   // (FV4) 560 como siempre; con la caja de F8, lo que deja
                // las pestanas
                int y = YContenido;
                if (especial == 0 && !enHoja && s.Pestanas != null && s.Pestanas.Length > 0 && !s.Falta)
                {
                    int x = XPag;
                    for (int i = 0; i < s.Pestanas.Length; i++)
                    {
                        int k = i; bool act = i == pest;
                        BotonPlano b = new BotonPlano(); b.Font = fBot; b.Text = s.Pestanas[i]; b.Name = "UnicaPestana" + i;
                        b.Relleno = act ? Color.FromArgb(28, 62, 104) : Color.FromArgb(28, 34, 62); b.Borde = act ? Color.FromArgb(150, 205, 255) : Color.FromArgb(60, 72, 118);
                        b.ForeColor = act ? Color.White : Color.FromArgb(138, 149, 182);
                        int w = TextoGdi.Mide(s.Pestanas[i], fBot).Width + 30;
                        b.SetBounds(x, YContenido, w, 30); x += w + 8;
                        b.Click += delegate { pest = k; Pagina(); };
                        tabs.Add(b); Dlg.Controls.Add(b);
                    }
                    y = YConTabs;
                }
                visor.SetBounds(XPag, y, AnchoPag, YFinal - y);
                // las tarjetas
                cont = new Grupo(); cont.BackColor = Color.Transparent;
                Tarjetas = new List<UnicaTarjeta>(ts);
                foreach (UnicaTarjeta t in ts)
                {
                    if (t == null || t.Filas == null) continue;
                    Tarjeta p = new Tarjeta(); p.Titulo = t.Titulo; p.Acento = t.Acento; p.Plana = t.Plana; t.Pieza = p;
                    cont.Controls.Add(p);
                    foreach (UnicaFila fila in t.Filas) if (fila != null) fila.Crea(Ctx, p, t.Acento);
                }
                Tarjetas.RemoveAll(t => t == null || t.Filas == null);
                avisoNoCabe = false;
                Acomoda();
                visor.Pon(cont);
                // los botones de la columna
                for (int i = 0; i < botones.Count; i++) botones[i].Activa = especial == 0 && i == sec;
                MarcaExtras();   // (FV4) el boton de «De un vistazo», activo si es la pagina de ahora
                // si el foco se perdio con lo de antes, a lo primero de la pagina nueva
                try
                {
                    IPieza fo = Hoja.Foco as IPieza;
                    if (focoSeVa || fo == null || fo.Caja.IsDisposed || fo.Caja.Hoja != Dlg)
                    {
                        IPieza igual = Dlg.PiezaLlamada(focoNombre);
                        if (igual != null && igual.Caja.CanSelect) Hoja.PonFoco(igual, true);
                        else Hoja.SelectNextControl(visor, null, true, true, true, false);
                    }
                }
                catch { }
            }

            // Pone cada fila y cada tarjeta en su sitio (la maqueta: 14 px entre tarjetas, 369 de ancho cada columna, 752 la ancha)
            internal void Acomoda()
            {
                int y0 = 0, y1 = 0;
                foreach (UnicaTarjeta t in Tarjetas)
                {
                    int ancho = t.Col < 0 ? AnchoPag : AnchoCol, inner = t.Plana ? ancho : ancho - 32, y = t.Plana ? 0 : 40;
                    bool primera = true, todasOcultas = false;
                    foreach (UnicaFila fila in t.Filas)
                    {
                        if (fila == null) continue;
                        bool oculta = fila.Oculta; if (oculta != fila.OcultaVista) fila.Esconde(oculta);   // (1-12-2026) una fila condicional que hoy no hay: sin alto ni separacion
                        if (oculta) { todasOcultas = primera; continue; }
                        todasOcultas = false;
                        if (!primera) y += fila.Separacion;
                        primera = false;
                        int h = fila.AltoPara(inner);
                        fila.Coloca(t.Plana ? 0 : 16, y, inner);
                        y += h;
                    }
                    t.Pieza.Visible = !todasOcultas;
                    if (todasOcultas) { t.Alto = 0; continue; }   // (una tarjeta sin ninguna fila a la vista no sale, ni su titulo)
                    t.Alto = y + (t.Plana ? 0 : 14);
                    int x, ty;
                    if (t.Col < 0) { ty = Math.Max(y0, y1); x = 0; y0 = y1 = ty + t.Alto + Sep; }
                    else if (t.Col == 0) { x = 0; ty = y0; y0 += t.Alto + Sep; }
                    else { x = AnchoCol + Sep; ty = y1; y1 += t.Alto + Sep; }
                    t.Pieza.SetBounds(x, ty, ancho, t.Alto);
                }
                int total = Math.Max(0, Math.Max(y0, y1) - Sep);
                cont.SetBounds(0, -visor.Desp, AnchoPag, total);
                visor.Va(visor.Desp);
                if (total > visor.Height && !avisoNoCabe)
                {
                    avisoNoCabe = true;
                    RocolaOs.Apunta("ventana-unica", "«" + Secs[sec].Nombre + (HojaAbierta != null ? " · " + HojaAbierta : "") + "» no cabe: pide " + total + " px y hay " + visor.Height + " (se desplaza)");
                }
            }

            // ---------------------------------------------------------------- moverse
            internal void VaASeccion(int i)
            {
                if (i < 0 || i >= Secs.Length) return;
                if (i == sec && pila.Count == 0 && especial == 0) return;
                SalirDeLaHoja();
                sec = i; pest = 0; pila.Clear(); focoAlAbrir.Clear(); DejaEspecial();
                Pagina();
            }
            internal void VaAPestana(int i) { pest = i; pila.Clear(); focoAlAbrir.Clear(); DejaEspecial(); Pagina(); }
            internal void Abre(string hoja) { if (string.IsNullOrEmpty(hoja)) return; focoAlAbrir.Add(FocoEnLaPagina() ? NombreDelFoco() ?? "" : ""); pila.Add(hoja); Pagina(); }
            internal void Vuelve()
            {
                if (pila.Count == 0) return;
                SalirDeLaHoja(); pila.RemoveAt(pila.Count - 1);
                if (focoAlAbrir.Count > 0) { string n = focoAlAbrir[focoAlAbrir.Count - 1]; focoAlAbrir.RemoveAt(focoAlAbrir.Count - 1); focoAlVolver = n.Length > 0 ? n : null; }
                Pagina();
            }
            private void SalirDeLaHoja()
            {
                UnicaHoja h = hojaActual; hojaActual = null;
                if (h != null && h.AlSalir != null) try { h.AlSalir(F); } catch (Exception ex) { RocolaOs.Falla("ventana-unica", "al salir de la hoja", ex); }
            }
            internal void AlCerrar()
            {
                SalirDeLaHoja();
                foreach (UnicaSeccion s in Secs) if (s.AlCerrar != null) try { s.AlCerrar(F); } catch (Exception ex) { RocolaOs.Falla("ventana-unica", "al cerrar «" + s.Nombre + "»", ex); }
            }

            // ---------------------------------------------------------------- el teclado
            internal void AlTecla(PulsoTecla ke)
            {
                // (AR, 4-12-2026) el gestor de archivos usa Escape para subir una carpeta: la pieza con el foco que lo pide se lo queda
                if (ke.KeyCode == Tecla.Escape && ke.KeyData == Tecla.Escape && Hoja.Foco is IUnicaAtiendeEscape ae && ae.AtiendeEscape()) { ke.Handled = true; return; }
                if (AlTeclaExtra(ke)) { ke.Handled = true; return; }   // (FV4) Esc desde lo buscado, Ctrl+F a la caja, Ctrl+RePag/AvPag con «De un vistazo»
                if (ke.KeyCode == Tecla.Escape) { ke.Handled = true; if (pila.Count > 0) Vuelve(); else Dlg.Close(); return; }
                if (ke.KeyData == (Tecla.Control | Tecla.PageDown)) { ke.Handled = true; VaASeccion(Math.Min(Secs.Length - 1, sec + 1)); return; }
                if (ke.KeyData == (Tecla.Control | Tecla.PageUp)) { ke.Handled = true; VaASeccion(Math.Max(0, sec - 1)); return; }
                if ((ke.KeyData == Tecla.PageDown || ke.KeyData == Tecla.PageUp) && visor.Maximo > 0 && !(Hoja.Foco is Deslizador))
                {
                    ke.Handled = true; visor.Mueve((ke.KeyData == Tecla.PageDown ? 1 : -1) * (visor.Height - 40));
                }
            }
            internal void AlTeclaArriba(PulsoTecla ke)
            {
                if (ke.KeyCode == Tecla.Tab || ke.KeyCode == Tecla.Left || ke.KeyCode == Tecla.Right || ke.KeyCode == Tecla.Up || ke.KeyCode == Tecla.Down)
                { try { visor.AVista(Hoja.Foco as IPieza); } catch { } }
            }

            // ---------------------------------------------------------------- cada 0,5 s
            internal void Latido(bool soloFilas)
            {
                bool relayout = false;
                foreach (UnicaTarjeta t in Tarjetas)
                    foreach (UnicaFila fila in t.Filas)
                    {
                        if (fila == null) continue;
                        try { if (fila.Refresca() || fila.Oculta != fila.OcultaVista) relayout = true; }
                        catch (Exception ex) { RocolaOs.Falla("ventana-unica", "refrescar «" + fila.Nombre + "»", ex); }
                    }
                if (relayout) Acomoda();
                if (!soloFilas) LatidoExtras();   // (FV4) si se encendio o apago F8 o F9 con la ventana abierta
                if (!soloFilas && (ticks++ & 3) == 0) Luces();
            }

            // ---------------------------------------------------------------- las luces de estado (cada 2 s)
            // Sonido: la salida nueva con tarjeta abierta y sin caida. Internet: RocolaOsRed.Estado() (el enlace y la ruta, lo que ya saben el clima y Spotify
            // y, con la ventana abierta, una prueba de conexion cada 30 s). Spotify: encendido y con Soloist emparejado.
            // Sistema: el numero del programa (VersionRocolaOs).
            internal void Luces()
            {
                LucesTexto.Clear();
                UnicaLuz ls = UnicaLuz.Aviso; string ts = "Sonido: revisar";
                try
                {
                    if (SalidaNueva.Va && SalidaNueva.Abierta && !SalidaNueva.Caida) { ls = UnicaLuz.Bien; ts = "Sonido: bien"; }
                    else if (SalidaNueva.Caida) ts = "Sonido: sin tarjeta";
                    else if (!SalidaNueva.Abierta) ts = "Sonido: abriendo";
                }
                catch { }
                UnicaLuz li = UnicaLuz.Ninguna; string ti = "Internet: sin dato";
                try { RocolaOsRed.Dato di = RocolaOsRed.Estado(); li = di.Luz; ti = di.Texto; if (TextoGdi.Mide(ti, fDes).Width > 128) { ti = ti.Replace("Internet: ", ""); ti = char.ToUpperInvariant(ti[0]) + ti.Substring(1); } /* (en la columna no cabe: «Sin conexión») */ }   // (RocolaOs.Red.cs: el enlace, lo que saben los clientes y, con la ventana abierta, una prueba cada 30 s)
                catch { }
                UnicaLuz lp = UnicaLuz.Ninguna; string tp = "Spotify: apagado";
                try
                {
                    if (RocolaOsSpotify.Encendido)
                    {
                        RocolaOsSpotifyEstado e = RocolaOsSpotify.Estado;
                        if (e.Ws && e.Sesion) { lp = UnicaLuz.Bien; tp = "Spotify: lista"; } else { lp = UnicaLuz.Aviso; tp = "Spotify: no lista"; }
                    }
                }
                catch { }
                string sis = "Sistema";
                try { string n = VersionRocolaOs.Numero; sis = n == "0" || n.Length == 0 ? "Sistema local" : "Sistema " + n; } catch { }
                luces[0].Luz = ls; luces[1].Luz = li; luces[2].Luz = lp;
                for (int i = 0; i < Secs.Length && i < botones.Count; i++)   // (3-12-2026) la luz propia de una seccion (Actualizaciones)
                    if (Secs[i].ColorVivo != null) { Color? cv = null; try { cv = Secs[i].ColorVivo(); } catch { } botones[i].Barrita = cv ?? Secs[i].Color; }
                lucesTxt[0].Text = ts; lucesTxt[1].Text = ti; lucesTxt[2].Text = tp; lucesTxt[3].Text = sis;
                LucesTexto.Add(ts); LucesTexto.Add(ti); LucesTexto.Add(tp); LucesTexto.Add(sis);
            }

            public void Dispose()
            {
                try { Dlg.Dispose(); } catch { }
                foreach (Rocola.Nativo.Letra l in new[] { fTit, fSub, fNom, fVal, fDes, fBot, fMarca }) try { l.Dispose(); } catch { }
            }
        }
    }
}
