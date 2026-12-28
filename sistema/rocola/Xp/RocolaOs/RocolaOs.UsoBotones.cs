// (la 59, encargo USO) COMO SE USA LA ROCOLA CON LOS BOTONES. Lo que aprobo el dueno (21-12-2026), cada cosa con su clave en rocola_os.txt
// (encendidas de fabrica; con la clave en 0 la rocola queda como antes):
//   menu_rojo       ROJO apretado y soltado solo, en la pared, abre el globo de la estrella con tres opciones: buscar por nombre, ir a una
//                   letra (RocolaOs.UsoLetras.cs) y aprender a moverse. ROJO + flecha sigue igual.
//   avisos_arriba   los avisos de la pared salen arriba a la derecha, sobre la letra, sin tapar la barra ni el buscador, y duran 5 s
//                   (RocolaOs.UsoAvisos.cs).
//   uso_59          seis detalles: derecha en el ultimo disco pasa de pagina; ROJO cierra el buscador vacio; la pared regresa sola a
//                   «Lo mas sonado»; 75 s dentro de un disco con creditos; en la ayuda «Buscar» abre el buscador; en el teclado la
//                   izquierda da la vuelta.
// Ganchos: g1880 (ProcessCmdKey, al apretar), g1881 (OnKeyUp), g1882 (MoveInPage), g1883 (MoveSelNuevo), g1884 (tiempo del disco),
// g1885 (tiempo de la atraccion), g1886 y g1887 (avisos).
using System;
using System.Drawing;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    public partial class Form1
    {
        internal static bool rocolaOsRepetida;                  // la ultima tecla apretada fue una repeticion (boton mantenido)
        private int rocolaOsRojo;                               // ROJO apretado solo: 0 nada, 1 abriria el menu, 2 cerraria el buscador
        private int rocolaOsRojoDesde;
        private long rocolaOsBorradoMs = long.MinValue / 2;     // cuando se borro la ultima letra en el buscador
        private bool rocolaOsRojoDesperto;                      // este ROJO fue el que desperto la atraccion

        // el ROJO que despierta la atraccion tambien abre el menu al soltarlo (asi «aprieta el rojo» es cierto desde la atraccion). Lo llama
        // RocolaOsTeclaVolumen (RocolaOs.TeclasVolumen.cs), que ve la tecla antes de que la atraccion se la quede.
        private void RocolaOsUsoDespierta(Tecla kc, bool repetida)
        {
            if (repetida || !IsBack(kc) || !RocolaOsUso.Menu) return;
            rocolaOsRojo = 1; rocolaOsRojoDesde = Environment.TickCount; rocolaOsRojoDesperto = true;
        }

        // ================================================================ g1880 y g1881: las teclas
        // Cada tecla apretada (tambien sus repeticiones). true = la atendio el panel de letras.
        private bool RocolaOsUsoTecla(Tecla kc, bool repetida)
        {
            if (RocolaOsFvTodasTecla(kc, repetida)) return true;   // (la 66) el mensaje de los creditos: solo se quita con VERDE o ROJO
            rocolaOsRepetida = repetida; if (RocolaOsRecienAbierto(kc)) { rocolaOsRojo = 0; return true; }
            if (RocolaOsLetrasTecla(kc, repetida)) return true;
            if (!IsBack(kc)) { rocolaOsRojo = 0; return false; }   // cualquier otra tecla: era una combinacion
            if (searchOpen && searchOverlay != null && searchOverlay.Escrito.Length > 0) rocolaOsBorradoMs = Environment.TickCount64;
            if (repetida) return false;
            if (rocolaOsMrMenu && asistenteVisible && unchecked(Environment.TickCount - rocolaOsMrTick) < rocolaOsMrRebote) return true;
            rocolaOsRojoDesperto = false;
            rocolaOsRojo = 0; rocolaOsRojoDesde = Environment.TickCount;
            if (KeyHeld(keyUp) || KeyHeld(keyDown) || KeyHeld(keyLeft) || KeyHeld(keyRight) || KeyHeld(keyOK)) return false;
            if (searchOpen)
            {
                if (RocolaOsUso.Detalles && searchOverlay != null && searchOverlay.Escrito.Length == 0 && searchOverlay.RocolaOsSinAtajo
                    && !AsistenteCapturaEntrada && Environment.TickCount64 - rocolaOsBorradoMs >= RocolaOsUso.BorradoEsperaMs) rocolaOsRojo = 2;
            }
            else if (RocolaOsUso.Menu && RocolaOsMenuSePuede()) rocolaOsRojo = 1;
            return false;
        }

        private void RocolaOsUsoSuelta(Tecla kc)
        {
            int que = rocolaOsRojo;
            if (que == 0 || !IsBack(kc & Tecla.KeyCode)) return;
            rocolaOsRojo = 0;
            int ms = unchecked(Environment.TickCount - rocolaOsRojoDesde);
            if (ms >= (que == 1 ? RocolaOsUso.MenuToqueMs : RocolaOsUso.ToqueMs) || configMode || attractOn) return;
            try
            {
                if (que == 2) { if (searchOpen && searchOverlay.Escrito.Length == 0) CloseSearch(); return; }
                if (!RocolaOsMenuSePuede()) return;
                if (!topeAyuda.Pide(Environment.TickCount)) { AvisaTopeCombo(); return; }   // (el mismo tope y el mismo aviso que ROJO + ABAJO: antes no pasaba nada)
                // recien despierta, un segundo toque (quien aprieta «dos veces») no debe cerrar el menu
                rocolaOsMrRebote = rocolaOsRojoDesperto ? RocolaOsUso.ReboteDespiertaMs : RocolaOsUso.ReboteMs;
                RocolaOsMenuAbre();
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsUso.F, "el toque del boton rojo", ex); }
        }

        // solo en la pared normal, a la vista y sin nada encima
        private bool RocolaOsParedSola()
        {
            return !searchOpen && !videoFull && !attractOn && !configMode && !libBuilding
                && panelSongs != null && !panelSongs.Visible && albumView != null && albumView.Visible && !RocolaOsEnLoDelBuscador();
        }
        // tambien con la estrella guiando: es la forma a la vista de guardarla (rojo: menu; rojo: salir)
        private bool RocolaOsGuiando() { return asistenteVisible && asistenteMision != 0; }
        private bool RocolaOsMenuSePuede() { return RocolaOsParedSola() && (!AsistenteVisible || RocolaOsGuiando()) && MotivoSinAyuda() == null; }

        // (encargo ROJ) la estrella esta guiando y el paso pide abrir el buscador o ir a una letra: elegida esa opcion, la guia sigue
        private bool RocolaOsGuiaPideMenu()
        {
            if (!RocolaOsGuiando() || asistenteLogroTick != 0 || asistenteAdiosTick != 0) return false;
            int p = asistentePaso;
            return p == PasoAbreBuscador || p == PasoLetra || p == RocolaOsPasoAbre || p == RocolaOsPasoAbreArtista || p == RocolaOsPasoSinLetra || p == RocolaOsPasoLetra;
        }
        private int rocolaOsMrGuia, rocolaOsMrGuiaPaso;   // la guia que se dejo para abrir el menu (0 = ninguna)

        // elegida una opcion en el menu abierto desde un paso que la pedia: la guia sigue donde iba
        private bool RocolaOsMenuVuelveAGuia()
        {
            if (!rocolaOsMrMenu || rocolaOsMrGuia == 0) return false;
            asistenteMision = rocolaOsMrGuia; asistentePaso = rocolaOsMrGuiaPaso; asistenteSeleccion = 0;
            rocolaOsMrGuia = 0; rocolaOsMrMenu = false;
            asistenteActividadTick = Environment.TickCount;
            AnimaAsistente(AsistenteGestoGpu.Senalar);
            return true;
        }

        // ================================================================ el menu en el globo de la estrella
        private static bool rocolaOsMrMenu;        // la pregunta abierta es la del boton rojo
        private int rocolaOsMrTick, rocolaOsMrRebote = RocolaOsUso.ReboteMs;

        internal static bool RocolaOsMenuRojoAbierto { get { return rocolaOsMrMenu; } }

        private void RocolaOsMenuAbre()
        {
            bool guiando = RocolaOsGuiando(), pide = RocolaOsGuiaPideMenu();
            rocolaOsMrGuia = 0;
            rocolaOsMrMenu = true;
            if (guiando)
            {
                if (pide) { rocolaOsMrGuia = asistenteMision; rocolaOsMrGuiaPaso = asistentePaso; }
                asistenteSeleccion = pide && (asistentePaso == PasoLetra || asistentePaso == RocolaOsPasoLetra) ? 1 : 0;   // marcada la que pide el paso
                asistenteMision = 0; asistenteBienTick = 0; asistenteLogroTick = 0; asistenteAdiosTick = 0;
                asistenteInicioTick = asistenteActividadTick = Environment.TickCount;
                AnimaAsistente(AsistenteGestoGpu.Senalar);
            }
            else AbreAsistente();
            if (!asistenteVisible) { rocolaOsMrMenu = false; return; }
            advEnMenu = RocolaOsAdvOfrece();
            rocolaOsMrTick = asistenteInicioTick;
            RocolaOs.Apunta(RocolaOsUso.F, "ROJO solo: el menu «¿Qué quieres hacer?»");
        }

        // VERDE en una opcion del menu (llamado desde RocolaOsAsistenteElige)
        private void RocolaOsMenuElige(int cual)
        {
            if (cual == 3) { RocolaOs.Apunta(RocolaOsUso.F, "menu: no me acuerdo quien canta"); rocolaOsMrGuia = 0; RocolaOsAdvEmpieza(true); return; }
            if (cual != 2 && RocolaOsMenuVuelveAGuia())
            {
                RocolaOs.Apunta(RocolaOsUso.F, cual == 0 ? "menu (guiando): buscar por nombre" : "menu (guiando): ir a una letra");
                if (cual == 0) OpenSearch(); else RocolaOsLetrasAbre();
                return;
            }
            if (cual == 2) { RocolaOs.Apunta(RocolaOsUso.F, "menu: aprender a moverme"); rocolaOsMrMenu = false; EmpiezaMision(MisionAprender); return; }
            RocolaOs.Apunta(RocolaOsUso.F, cual == 0 ? "menu: buscar por nombre" : "menu: ir a una letra");
            CierraAsistente();
            asistenteRegresando = false;   // los botones son de lo que se abre, ya (la estrella vuelve a su sitio sola)
            if (cual == 0) OpenSearch(); else RocolaOsLetrasAbre();
        }

        // ================================================================ g1882: la derecha en el ultimo disco pasa de pagina
        // true = ya lo atendio. Con el boton mantenido se para en la orilla.
        private bool RocolaOsUsoPagina(int delta, int cuantos)
        {
            if (!RocolaOsUso.Detalles) return false;
            int local = selAlbumIndex - page * PageSize;
            if (delta > 0 ? local < cuantos - 1 : local > 0) return false;
            int total = CurrentList().Count;
            int paginas = Math.Max(1, (total + PageSize - 1) / PageSize);
            // en una pared del buscador no se sale de ella: con una sola pagina, la vuelta de siempre
            if (RocolaOsEnLoDelBuscador() && (delta > 0 ? page >= paginas - 1 : page <= 0)) return false;
            if (rocolaOsRepetida) return true;
            if (delta > 0) { NextPage(); return true; }
            PrevPage();
            int n = PageDiscCount();
            if (n > 0) { selAlbumIndex = page * PageSize + n - 1; SetSelectedLocal(n - 1, -1); }
            return true;
        }

        // ================================================================ g1884 y g1885: el disco abierto de quien ya pago
        private int RocolaOsUsoDiscoSecs(int deSiempre)
        { return RocolaOsCredVe > 0 && RocolaOsUso.Detalles ? RocolaOsUso.DiscoConCreditosSecs : deSiempre; }
        // la atraccion espera a que el disco se cierre, y (la 66) a que salga y se vaya el mensaje de los creditos (RocolaOs.FvTodas.cs)
        private int RocolaOsUsoAtraccionSecs(int deSiempre)
        {
            if (RocolaOsFvTodasEspera()) return int.MaxValue;
            if (RocolaOsCredVe <= 0 || panelSongs == null || !panelSongs.Visible || !RocolaOsUso.Detalles) return deSiempre;
            return RocolaOsUso.DiscoConCreditosSecs + 5;
        }

        // para las pruebas (ROCOLA_ESTADO_EN): que hay abierto
        internal void RocolaOsUsoEstado(System.Text.StringBuilder sb)
        {
            sb.Append("uso=menu:").Append(rocolaOsMrMenu && asistenteVisible ? 1 : 0).Append(" letras:").Append(rocolaOsLetrasOn ? 1 : 0)
              .Append(" abierto:").Append(panelSongs != null && panelSongs.Visible ? 1 : 0)
              .Append(" ayuda:").Append(asistenteVisible && !rocolaOsMrMenu ? 1 : 0).Append(" mision:").Append(asistenteMision).Append(" paso:").Append(asistentePaso).Append('\n');
            RocolaOsAdvEstado(sb);
        }

        // ================================================================ «Buscar y pedir ayuda» se cambio con la rocola abierta
        private int rocolaOsMenuAntes = -1;
        // las casillas, la leyenda, la barra del buscador y el globo de la estrella se vuelven a dibujar al momento
        private void RocolaOsRojoSoloLatido()
        {
            int ahora = (RocolaOsRojoSolo.Va ? 1 : 0) | (RocolaOsRojoSolo.Busca ? 2 : 0);
            if (ahora == rocolaOsMenuAntes) return;
            bool primera = rocolaOsMenuAntes < 0;
            rocolaOsMenuAntes = ahora;
            if (primera) return;
            UpdateCredits(); UpdateNowPlayingUI(); LayoutControls();
            asistentePanelLeccion = -1; asistentePanelPagina = -1;
#if ROCOLA_GPU
            uiOverlaySig = SigNada; uiBotLastSig = SigNada;
#endif
        }

        // ================================================================ cada segundo
        private long rocolaOsSinCreditosDesde;
        internal void RocolaOsUsoLatido()
        {
            RocolaOsRojoSoloLatido();
            RocolaOsAdvLimpia();
            RocolaOsRejaLatido();
            // la pared regresa a «Lo mas sonado» (o a la primera letra) 60 s despues de quedar sola y sin creditos
            if (RocolaOsCredVe > 0 || !RocolaOsUso.Detalles) { rocolaOsSinCreditosDesde = 0; return; }
            long ahora = Environment.TickCount64;
            if (rocolaOsSinCreditosDesde == 0) rocolaOsSinCreditosDesde = ahora;
            if (ahora - rocolaOsSinCreditosDesde < RocolaOsUso.ParedRegresaMs || (DateTime.Now - lastInput).TotalMilliseconds < RocolaOsUso.ParedRegresaMs) return;
            if (searchOpen || configMode || maintMode || libBuilding || videoOn || ajustesAbiertos || AsistenteVisible
                || panelSongs == null || panelSongs.Visible || albumView == null) return;
            char meta = letterAvailable.Contains(TopMark) ? TopMark : (char)0;
            if (meta == 0) foreach (char c in LetrasOrden) if (letterAvailable.Contains(c)) { meta = c; break; }
            if (meta == 0 || (currentLetter == meta && page == 0 && selAlbumIndex == 0)) return;
            currentLetter = meta; page = 0; selAlbumIndex = 0;
            RefreshAlbums();
            RocolaOs.Apunta(RocolaOsUso.F, "la pared quedo sola y sin creditos: vuelve a «" + meta + "»");
        }

        // ================================================================ g1883: en el teclado, la izquierda da la vuelta
        private partial class SearchOverlay
        {
            internal bool RocolaOsSinAtajo
            {
                get
                {
#if ROCOLA_GPU
                    return ModoAtajo == null;
#else
                    return true;
#endif
                }
            }
#if ROCOLA_GPU
            // los renglones de letras y numeros (no el de ESPACIO y BORRAR); con el boton mantenido se para en la orilla
            private int RocolaOsUsoVuelta(int col, int dx)
            {
                int ultima = rows[SelRow].Count - 1;
                if (dx < 0 && col == 0 && !Form1.rocolaOsRepetida && RocolaOsUso.Detalles && rows[SelRow][0].Kind == KKind.Char) return ultima;
                return Math.Max(0, Math.Min(ultima, col + dx));
            }
#endif
        }

        // ================================================================ el globo del menu (maqueta r-menu)
        internal static Rectangle RocolaOsMenuOpcion(int x, int derecha, int w, int h, int i)
        {
            return new Rectangle(x, (int)(h * (.25f + i * .155f)), Math.Max(1, w - x - derecha), Math.Max(22, (int)(h * .13f)));
        }

        internal static SKBitmap RocolaOsMenuPinta(int w, int h, int seleccion)
        {
            w = Math.Max(1, w); h = Math.Max(1, h);
            SKBitmap bmp = Mapas.Nuevo(w, h);
            string fam = Letras.Resuelve("Trebuchet MS");
            using (SKCanvas g = new SKCanvas(bmp))
            using (Rocola.Nativo.Letra pequeno = Rocola.Nativo.Letra.EnPixeles(fam, Math.Max(12, Math.Min(20, h * .028f)), true))
            using (Rocola.Nativo.Letra titulo = Rocola.Nativo.Letra.EnPixeles(fam, Math.Max(22, Math.Min(46, h * .065f)), true))
            using (Rocola.Nativo.Letra opcion = Rocola.Nativo.Letra.EnPixeles(fam, Math.Max(15, Math.Min(27, h * .040f)), true))
            using (SKPaint blanco = new SKPaint { Color = Color.FromArgb(246, 248, 255).Sk() })
            using (SKPaint azul = new SKPaint { Color = Color.FromArgb(150, 215, 255).Sk() })
            {
                g.Clear(Color.Transparent.Sk()); bool suave = true, copia = false, medio = false; AjusteLetra aj = AjusteLetra.Suave;
                using (SKPath borde = AsistenteGloboCamino(w, h))
                using (SKShader degradado = DegradadoV(new Rectangle(0, 0, w, h), Color.FromArgb(252, 24, 42, 74), Color.FromArgb(248, 10, 18, 37), medio)) using (SKPaint vidrio = new SKPaint { Shader = degradado })
                using (SKPaint halo = new SKPaint { Color = Color.FromArgb(35, 101, 206, 255).Sk(), StrokeWidth = 5f })
                using (SKPaint brillo = new SKPaint { Color = Color.FromArgb(220, 142, 215, 255).Sk(), StrokeWidth = 1.8f })
                { Pixel.Traza(g, borde, halo, suave, medio, copia); Pixel.Rellena(g, borde, vidrio, suave, medio, copia); Pixel.Traza(g, borde, brillo, suave, medio, copia); }
                int x = AsistenteGloboMargen(w), tw = Math.Max(1, w - x - Math.Max(12, w / 20));
                TextoGdiPlus.Escribe(g, "APRETASTE EL BOTÓN ROJO", pequeno, aj, azul, new RectangleF(x, h * .045f, tw, h * .06f), null, copia, medio);
                TextoGdiPlus.Escribe(g, "¿Qué quieres hacer?", titulo, aj, blanco, new RectangleF(x, h * .115f, tw, h * .11f), null, copia, medio);
                string[] nombres = advEnMenu ? new[] { "Buscar una canción por su nombre", "Ir a una letra", "Aprender a moverme", "No me acuerdo quién canta" }
                    : new[] { "Buscar una canción por su nombre", "Ir a una letra", "Aprender a moverme" };
                FormatoTexto fc = new FormatoTexto(); fc.Vertical = Alinea.Centro; fc.Banderas = BanderasTexto.SinPartir;
                Rectangle r0 = AsistenteOpcionRect(w, h, 0);
                float libre = Math.Max(1, r0.Width - 24 - AsistenteAnchoControles(r0));
                Rocola.Nativo.Letra fOpc = opcion, propia = null;
                float mas = 0; foreach (string n in nombres) mas = Math.Max(mas, TextoGdiPlus.Mide(n, opcion, aj, SizeF.Empty, fc).Width);
                if (mas > libre) fOpc = propia = Rocola.Nativo.Letra.EnPixeles(fam, Math.Max(11f, opcion.Tamano * libre / mas * .97f), true);
                try
                {
                    for (int i = 0; i < nombres.Length; i++)
                    {
                        Rectangle r = AsistenteOpcionRect(w, h, i);
                        bool elegida = i == seleccion;
                        using (SKPath camino = ContornoRedondo(r, Math.Min(14, r.Height / 3)))
                        using (SKPaint relleno = new SKPaint { Color = (elegida ? Color.FromArgb(235, 42, 87, 130) : Color.FromArgb(150, 28, 42, 68)).Sk() })
                        using (SKPaint contorno = new SKPaint { Color = (elegida ? Color.FromArgb(150, 235, 188) : Color.FromArgb(90, 113, 150)).Sk(), StrokeWidth = elegida ? 2f : 1f })
                        { Pixel.Rellena(g, camino, relleno, suave, medio, copia); Pixel.Traza(g, camino, contorno, suave, medio, copia); }
                        TextoGdiPlus.Escribe(g, nombres[i], fOpc, aj, blanco, new RectangleF(r.Left + 16, r.Top, Math.Max(1, r.Width - 28), r.Height), fc, copia, medio);
                        if (!elegida) continue;
                        Rectangle ka, kb, kv; AsistenteControlesOpcion(r, out ka, out kb, out kv);
                        CtrlDot(g, suave, aj, copia, medio, kv.X, kv.Y + kv.Height / 2, kv.Width, Color.FromArgb(70, 200, 105));
                    }
                }
                finally { if (propia != null) propia.Dispose(); }
                int ld = Math.Max(14, Math.Min(30, (int)(h * .045f))), cy = (int)(h * .91f);
                Color azulC = Color.FromArgb(150, 215, 255);
                float lx = x;
                RocolaOsCruz(g, lx, cy, ld * 1.2f); lx += ld * 1.2f + 8;
                lx = CtrlTxt(g, suave, aj, copia, medio, pequeno, "moverte", lx, cy, azulC) + ld;
                lx = CtrlDot(g, suave, aj, copia, medio, lx, cy, ld, Color.FromArgb(70, 200, 105)) + 6;
                lx = CtrlTxt(g, suave, aj, copia, medio, pequeno, "elegir", lx, cy, azulC) + ld;
                lx = CtrlDot(g, suave, aj, copia, medio, lx, cy, ld, Color.FromArgb(228, 72, 72)) + 6;
                CtrlTxt(g, suave, aj, copia, medio, pequeno, "salir", lx, cy, azulC);
            }
            return bmp;
        }

        // las cuatro flechas de la cruceta: rojas arriba y abajo, amarillas a los lados
        internal static void RocolaOsCruz(SKCanvas g, float x, float cy, float d)
        {
            float cx = x + d / 2f, a = d * .22f, r = d * .5f, k = d * .14f;
            using (SKPaint rojo = new SKPaint { Color = Color.FromArgb(228, 72, 72).Sk(), IsAntialias = true })
            using (SKPaint oro = new SKPaint { Color = Color.FromArgb(255, 212, 66).Sk(), IsAntialias = true })
            using (SKPath p = new SKPath())
            {
                p.MoveTo(cx, cy - r); p.LineTo(cx + a, cy - k); p.LineTo(cx - a, cy - k); p.Close();
                p.MoveTo(cx, cy + r); p.LineTo(cx + a, cy + k); p.LineTo(cx - a, cy + k); p.Close();
                g.DrawPath(p, rojo);
                p.Reset();
                p.MoveTo(cx - r, cy); p.LineTo(cx - k, cy - a); p.LineTo(cx - k, cy + a); p.Close();
                p.MoveTo(cx + r, cy); p.LineTo(cx + k, cy - a); p.LineTo(cx + k, cy + a); p.Close();
                g.DrawPath(p, oro);
            }
        }
    }
}
