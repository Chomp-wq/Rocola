// (la 55, encargo FV3, 14-12-2026) PARA QUIEN NO SABE USAR LA ROCOLA NI EL BUSCADOR: F6, F18 y F14 (AGENTS.md: las decisiones del 9-12-2026; la pantalla tactil, F10 y F19, NO se hace).
// ESTO CAMBIA LO QUE SE VE: cada una es una funcion con su clave en rocola_os.txt, con su clave (vale al reabrir la rocola; su mando va en Ctrl+F3 -> Pantalla ->
// «Para quien no sabe usarla»); F6 va ENCENDIDA de fabrica desde F6B (decision del dueno, 15-12-2026); con todas apagadas la rocola sale igual que la base. Nada cambia en como se cobra ni en la cola; nada suena sin creditos.
// (la 57, 17-12-2026) F14 vuelve a ir APAGADA de fabrica: arreglo de emergencia del dueno («el teclado actual del buscador es simplificado, no me gusta, quiero que sea como
// el de la version 54 otra vez»). Sin la clave en rocola_os.txt el buscador sale con las teclas de XP y las sugerencias de siempre (desde 1 letra), como la 54.
//   F6  guia_atraccion   EN LA ATRACCION, de vez en cuando (unos 12 s despues de entrar y luego 70 s despues de que acaba la anterior, nunca encima de la lista de «lo mas pedido»), una tarjeta con una
//                        animacion de 11 pasos y 74 s (REHECHA el 15-12-2026, F6B, RocolaOs.Fv3Guia.cs): moneda, la pared por letra, flechas amarillas (de disco en disco), flechas rojas (de pagina),
//                        rojo redondo + amarilla (de letra), verde (abre el disco y pide la cancion), la cola, buscar (rojo + arriba), escribir y la ayuda (rojo + abajo). SIN abrir la estrella.
//   F18 necesitas_ayuda  si alguien echo moneda y en 20 s no ha elegido nada (ni abrio un disco ni el buscador, y sin botones desde hace 6 s) LA ESTRELLA (sin cara) aparece y
//                        en su globo, en letras grandes, «¿Necesitas ayuda?» con los dos botones dibujados: VERDE = SI y ROJO = NO. Con SI se abren EL BUSCADOR JUNTO CON EL
//                        ASISTENTE (su guia de «Escribe el nombre»: excepcion expresa del dueno a la regla de que con el buscador abierto la estrella no se abre). Con NO (o sin
//                        contestar 20 s, o tocando fuera del globo) se va y no vuelve a preguntar con esos creditos (la tanda acaba al llegar a 0). Mientras sale, avisa a
//                        «elige todas de una vez» (F20) con RocolaOsAvisoGrande para que no se encimen.
//   F14 teclado_facil    EL BUSCADOR CON UN TECLADO MAS FACIL: las letras en orden ABC (3 filas de 9, con la Ñ), mas grandes, solo las que se usan (sin los numeros: el teclado
//                        de la computadora los sigue escribiendo), y las sugerencias de abajo en GRANDE (3 renglones de letra mas grande) desde 2 letras (con 0 o 1, «lo mas pedido de la
//                        semana»). Cabe a 1024x768.
// COMO SE DIBUJA: F6 son dibujos sueltos horneados una vez (RocolaOs.Fv3Guia.cs) y movidos por la tarjeta grafica como cuadros de textura con alfa (g1452/g1453/g1454
// de FV1 llaman a las piezas de aqui); F18 es el globo del asistente de XP con otro dibujo (RocolaOs.Asistente.cs llama a RocolaOsFv3AyudaPinta); F14 cambia las teclas del
// buscador al abrirse (g1490, g1491, g1492). Lo que se guarda: nada.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using SkiaSharp;
using Rocola.Nativo;

namespace Rocola
{
    internal static class RocolaOsFv3
    {
        internal const string F6 = "guia_atraccion", F18 = "necesitas_ayuda", F14 = "teclado_facil";
        internal static readonly RocolaOsGuiaTarjeta Guia = new RocolaOsGuiaTarjeta();
        internal static bool Activa(string f) { return RocolaOs.Activo && RocolaOs.Encendida(f); }
        // los tiempos (el dueno los puede cambiar)
        internal const int AyudaEsperaMs = 20000, AyudaQuietoMs = 6000, AyudaSinRespuestaMs = 20000, AyudaArranqueMs = 15000;
        // F14: cuantas letras hacen falta para las sugerencias de abajo y cuantos renglones llevan (grandes)
        internal const int SugMinLetrasFacil = 2, SugMaxFacil = 3;
        private static int facil = -1;
        internal static bool TecladoFacil { get { if (facil < 0) facil = Activa(F14) ? 1 : 0; return facil == 1; } }
        internal static int SugMinLetras { get { return TecladoFacil ? SugMinLetrasFacil : 1; } }
        internal static int SugMax(int deSiempre) { return TecladoFacil ? Math.Min(deSiempre, SugMaxFacil) : deSiempre; }

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = F6, DeFabrica = true,
                Que = "en la atraccion, de vez en cuando, una animacion de 11 pasos (moneda, pared, flechas amarillas y rojas, letra, verde, cola, buscador y ayuda) sin abrir la estrella (F6, 9 y 15-12-2026; encendida de fabrica desde F6B)",
                Latido = f => f.RocolaOsFv3GuiaLatido(),
                AlCerrar = (f, r) => { if (Guia.Salidas > 0) RocolaOs.Apunta(F6, "la guia salio " + Guia.Salidas + " veces en la sesion (los dibujos se hornearon " + Guia.Horneadas + ")"); },
            });
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = F18, DeFabrica = true,
                Que = "con una moneda y 20 s sin elegir nada, la estrella pregunta «¿Necesitas ayuda?» (verde = si, rojo = no); con si abre el buscador y el asistente juntos (F18, 9-12-2026)",
                Latido = f => f.RocolaOsFv3AyudaLatido(),
                AlCerrar = (f, r) => f.RocolaOsFv3AyudaCierra(),
            });
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = F14, DeFabrica = false,   // (la 57, arreglo de emergencia: el dueno quiere otra vez el teclado de la 54; el interruptor se queda en Ctrl+F3)
                Que = "el buscador con las letras en orden ABC y mas grandes, sin los numeros, y las sugerencias grandes desde 2 letras (F14, 9-12-2026; apagada de fabrica desde la 57)",
            });
        }
    }

    public partial class Form1
    {
        // ======================================================================================================
        //  F18: «¿Necesitas ayuda?» en el globo de la estrella
        // ======================================================================================================
        private static bool rocolaOsF18;                       // la estrella esta preguntando «¿Necesitas ayuda?»
        private int rocolaOsF18Base, rocolaOsF18Prev = -1, rocolaOsF18Arranque;
        private long rocolaOsF18T0; private bool rocolaOsF18Espera, rocolaOsF18Tanda;
        internal static bool RocolaOsF18Pregunta { get { return rocolaOsF18; } }
        // (g3000, la 66) el boton VERDE del «SÍ», donde lo dibuja RocolaOsFv3AyudaPinta: ahi late el brillo de la tarjeta ('r' = AsistenteOpcionRect)
        internal static Rectangle RocolaOsFv3VerdeSi(Rectangle r)
        {
            int alto = (int)Math.Round(r.Height * 1.25f), d = Math.Max(16, (int)Math.Round(alto * .66f));
            return new Rectangle(r.Left + 12, r.Top + alto / 2 - d / 2, d, d);
        }

        internal void RocolaOsFv3AyudaLatido()
        {
            int c = credits;
            if (rocolaOsF18Arranque == 0) { rocolaOsF18Arranque = Environment.TickCount; if (rocolaOsF18Arranque == 0) rocolaOsF18Arranque = 1; }
            if (rocolaOsF18)
            {
                // (resolver) cerrada sin que dijera que si (la despedida, ROJO, tocar fuera, otra ayuda): ya no pregunta
                if (!asistenteVisible && !AsistenteRegresando) { RocolaOsFv3AyudaFin("se cerro sin contestar"); return; }
                if (asistenteMision == 0 && asistenteAdiosTick == 0 && unchecked(Environment.TickCount - asistenteActividadTick) >= RocolaOsFv3.AyudaSinRespuestaMs)
                { asistenteAdiosTick = Environment.TickCount == 0 ? 1 : Environment.TickCount; AnimaAsistente(AsistenteGestoGpu.Despedir); }   // 20 s sin contestar: se despide sola
                return;
            }
            bool arrancando = unchecked(Environment.TickCount - rocolaOsF18Arranque) < RocolaOsFv3.AyudaArranqueMs;
            if (rocolaOsF18Prev < 0 || arrancando) { rocolaOsF18Prev = c; rocolaOsF18Base = asistentePedidos; if (c <= 0) rocolaOsF18Tanda = false; return; }
            if (c <= 0) { rocolaOsF18Espera = false; rocolaOsF18Tanda = false; }
            else if (c > rocolaOsF18Prev)
            {   // llego una moneda: empieza a contar (con la tanda ya preguntada no vuelve a preguntar mientras queden creditos)
                if (rocolaOsF18Prev <= 0) rocolaOsF18Tanda = false;
                rocolaOsF18T0 = Environment.TickCount64; rocolaOsF18Base = asistentePedidos; rocolaOsF18Espera = true;
            }
            rocolaOsF18Prev = c;
            if (!rocolaOsF18Espera || rocolaOsF18Tanda || c <= 0) return;
            if (asistentePedidos != rocolaOsF18Base) { rocolaOsF18Espera = false; return; }   // ya eligio algo: no hace falta
            if (Environment.TickCount64 - rocolaOsF18T0 < RocolaOsFv3.AyudaEsperaMs) return;
            // nadie elige: sin buscador, disco, ayuda, ajustes, atraccion ni video, y sin botones desde hace un rato; ni otro aviso grande (F20)
            if (searchOpen || EnDisco || configMode || ajustesAbiertos || attractOn || videoOn || AsistenteVisible || arranqueEnEspera || !AvisoClaro()) return;
            if (RocolaOsEnLoDelBuscador() || RocolaOsAvisoGrande.Otro("ayuda") || rocolaOsF20 || MotivoSinAyuda() != null) return;
            if ((DateTime.Now - lastInput).TotalMilliseconds < RocolaOsFv3.AyudaQuietoMs) return;
            try
            {
                rocolaOsF18 = true; rocolaOsF18Tanda = true; rocolaOsF18Espera = false;
                AbreAsistente();
                if (!asistenteVisible) { rocolaOsF18 = false; return; }
                RocolaOsAvisoGrande.Pone("ayuda", true);
                RocolaOs.Apunta(RocolaOsFv3.F18, "la estrella pregunta «¿Necesitas ayuda?» (" + c + " creditos, " + (Environment.TickCount64 - rocolaOsF18T0) / 1000 + " s despues de la moneda)");
            }
            catch (Exception ex) { rocolaOsF18 = false; RocolaOsAvisoGrande.Pone("ayuda", false); RocolaOs.Falla(RocolaOsFv3.F18, "preguntar", ex); }
        }

        private void RocolaOsFv3AyudaFin(string como)
        {
            rocolaOsF18 = false;
            RocolaOsAvisoGrande.Pone("ayuda", false);
            RocolaOs.Apunta(RocolaOsFv3.F18, "dijo que no (" + como + "): no vuelve a preguntar con estos creditos");
        }
        internal void RocolaOsFv3AyudaCierra() { if (rocolaOsF18) { rocolaOsF18 = false; RocolaOsAvisoGrande.Pone("ayuda", false); } }

        // VERDE en la pregunta: SI. Abre el buscador junto con el asistente (su guia de buscar). true = lo atendio
        private bool RocolaOsFv3AyudaSi()
        {
            if (!rocolaOsF18) return false;
            rocolaOsF18 = false;
            RocolaOsAvisoGrande.Pone("ayuda", false);
            RocolaOs.Apunta(RocolaOsFv3.F18, "dijo que si: el buscador y la guia de buscar");
            try
            {
                if (!searchOpen) OpenSearch();   // el buscador, junto con la estrella (excepcion expresa del dueno a «con el buscador abierto la estrella no se abre»)
                EmpiezaMision(MisionBuscar);
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsFv3.F18, "abrir el buscador con la estrella", ex); }
            return true;
        }
        // ROJO en la pregunta: NO. false = que XP guarde la estrella como siempre
        private bool RocolaOsFv3AyudaNo()
        {
            if (!rocolaOsF18) return false;
            RocolaOsFv3AyudaFin("ROJO");
            return false;
        }

        // el globo de la pregunta (RocolaOs.Asistente.cs: g80): «¿Necesitas ayuda?» en letras grandes y los dos botones dibujados
        internal static SKBitmap RocolaOsFv3AyudaPinta(int w, int h)
        {
            w = Math.Max(1, w); h = Math.Max(1, h);
            SKBitmap bmp = Mapas.Nuevo(w, h);
            string fam = Letras.Resuelve("Trebuchet MS");
            using (SKCanvas g = new SKCanvas(bmp))
            using (Rocola.Nativo.Letra pequeno = Rocola.Nativo.Letra.EnPixeles(fam, Math.Max(10, Math.Min(18, h * .034f)), true))
            using (Rocola.Nativo.Letra cuerpo = Rocola.Nativo.Letra.EnPixeles(fam, Math.Max(13, Math.Min(23, h * .046f))))
            using (SKPaint blanco = new SKPaint { Color = Color.FromArgb(246, 248, 255).Sk() })
            using (SKPaint tenue = new SKPaint { Color = Color.FromArgb(185, 206, 234).Sk() })
            using (SKPaint azul = new SKPaint { Color = Color.FromArgb(150, 215, 255).Sk() })
            {
                g.Clear(Color.Transparent.Sk()); bool suave = true, copia = false, medio = false; AjusteLetra aj = AjusteLetra.Suave;
                using (SKPath borde = AsistenteGloboCamino(w, h))
                using (SKShader degradado = DegradadoV(new Rectangle(0, 0, w, h), Color.FromArgb(252, 24, 42, 74), Color.FromArgb(248, 10, 18, 37), medio)) using (SKPaint vidrio = new SKPaint { Shader = degradado })
                using (SKPaint halo = new SKPaint { Color = Color.FromArgb(35, 101, 206, 255).Sk(), StrokeWidth = 5f })
                using (SKPaint brillo = new SKPaint { Color = Color.FromArgb(220, 142, 215, 255).Sk(), StrokeWidth = 1.8f })
                { Pixel.Traza(g, borde, halo, suave, medio, copia); Pixel.Rellena(g, borde, vidrio, suave, medio, copia); Pixel.Traza(g, borde, brillo, suave, medio, copia); }
                int x = AsistenteGloboMargen(w), tw = Math.Max(1, w - x - Math.Max(12, w / 20));
                TextoGdiPlus.Escribe(g, "¡HOLA!", pequeno, aj, azul, new RectangleF(x, h * .045f, tw, h * .06f), null, copia, medio);
                // la pregunta, en letras GRANDES: la mas grande que quepa a lo ancho (hasta el 14 % del alto del globo)
                float px = Math.Max(24f, Math.Min(66f, h * .15f));
                Rocola.Nativo.Letra fT = null;
                try
                {
                    while (true)
                    {
                        if (fT != null) fT.Dispose();
                        fT = Rocola.Nativo.Letra.EnPixeles(fam, px, true);
                        if (px <= 22f || TextoGdiPlus.Mide("¿Necesitas ayuda?", fT, aj, SizeF.Empty, null).Width <= tw) break;
                        px -= 2f;
                    }
                    TextoGdiPlus.Escribe(g, "¿Necesitas ayuda?", fT, aj, blanco, new RectangleF(x, h * .11f, tw, h * .20f), null, copia, medio);
                }
                finally { if (fT != null) fT.Dispose(); }
                TextoGdiPlus.Escribe(g, "Te explico cómo poner tu canción.", cuerpo, aj, tenue, new RectangleF(x, h * .31f, tw, h * .12f), null, copia, medio);
                // los dos botones: VERDE = SI, ROJO = NO (grandes, uno encima del otro, como las opciones de siempre)
                Color rojo = Color.FromArgb(228, 72, 72), verdeC = Color.FromArgb(70, 200, 105);
                Rectangle r0 = AsistenteOpcionRect(w, h, 0), r1 = AsistenteOpcionRect(w, h, 1);
                r0.Height = (int)Math.Round(r0.Height * 1.25f); r1.Y = r0.Bottom + Math.Max(6, h / 70); r1.Height = r0.Height;
                string[] rot = { "SÍ", "NO" }, sub = { "Abre el buscador y te guío", "Gracias, ya sé" };
                Rectangle[] rs = { r0, r1 };
                Color[] col = { verdeC, rojo };
                using (Rocola.Nativo.Letra fGrande = Rocola.Nativo.Letra.EnPixeles(fam, Math.Max(20f, Math.Min(40f, r0.Height * .62f)), true))
                using (Rocola.Nativo.Letra fSub = Rocola.Nativo.Letra.EnPixeles(fam, Math.Max(12f, Math.Min(21f, r0.Height * .30f)), false))
                {
                    FormatoTexto fc = new FormatoTexto(); fc.Vertical = Alinea.Centro; fc.Banderas = BanderasTexto.SinPartir;
                    for (int i = 0; i < 2; i++)
                    {
                        Rectangle r = rs[i];
                        bool si = i == 0;
                        using (SKPath camino = ContornoRedondo(r, Math.Min(16, r.Height / 3)))
                        using (SKPaint relleno = new SKPaint { Color = (si ? Color.FromArgb(235, 28, 78, 62) : Color.FromArgb(150, 28, 42, 68)).Sk() })
                        using (SKPaint contorno = new SKPaint { Color = (si ? Color.FromArgb(150, 235, 188) : Color.FromArgb(110, 150, 170, 210)).Sk(), StrokeWidth = si ? 2f : 1.2f })
                        { Pixel.Rellena(g, camino, relleno, suave, medio, copia); Pixel.Traza(g, camino, contorno, suave, medio, copia); }
                        int d = Math.Max(16, (int)Math.Round(r.Height * .66f));
                        float dx = r.Left + 12;
                        CtrlDot(g, suave, aj, copia, medio, dx, r.Top + r.Height / 2, d, col[i]);
                        float tx = dx + d + 14;
                        TextoGdiPlus.Escribe(g, rot[i], fGrande, aj, blanco, new RectangleF(tx, r.Top, Math.Max(1, fGrande.Tamano * 2.2f), r.Height), fc, copia, medio);
                        float tx2 = tx + fGrande.Tamano * 1.9f + 8;
                        TextoGdiPlus.Escribe(g, sub[i], fSub, aj, tenue, new RectangleF(tx2, r.Top, Math.Max(1, r.Right - tx2 - 10), r.Height), fc, copia, medio);
                    }
                }
                int ld = Math.Max(12, Math.Min(26, (int)(h * .046f))), lcy = (int)(h * .955f);
                float lx = x; Color azulC = Color.FromArgb(150, 215, 255);
                lx = CtrlDot(g, suave, aj, copia, medio, lx, lcy, ld, verdeC) + 6;
                lx = CtrlTxt(g, suave, aj, copia, medio, pequeno, "sí", lx, lcy, azulC) + ld;
                lx = CtrlDot(g, suave, aj, copia, medio, lx, lcy, ld, rojo) + 6;
                CtrlTxt(g, suave, aj, copia, medio, pequeno, "no", lx, lcy, azulC);
            }
            return bmp;
        }

        // el mando de Ctrl+F3 -> Pantalla -> «Para quien no sabe usarla» (RocolaOs.UnicaPantalla.cs)
        private UnicaTarjeta[] UnicaFv3Tarjetas()
        {
            return new[]
            {
                UnicaTarjeta.Nueva("PARA QUIEN NO SABE USARLA", unicaCVerde2, 0,
                    UnicaB.Funcion("Guía en la atracción", "Cada tanto, una animación de 11 pasos: moneda, flechas, verde, cola, buscador y ayuda.", RocolaOsFv3.F6, nuevo: true),
                    UnicaB.Funcion("«¿Necesitas ayuda?»", "La estrella lo pregunta si echan moneda y no eligen. VERDE sí, ROJO no.", RocolaOsFv3.F18, nuevo: true),
                    UnicaB.Funcion("Teclado fácil en el buscador", "Letras en orden ABC, más grandes, y sugerencias grandes.", RocolaOsFv3.F14, nuevo: true),
                    UnicaB.Os("No me acuerdo quién canta", "La estrella adivina el artista con preguntas.", RocolaOsAdivina.Nombre, nuevo: true)),
                // (la 59) como se usa con los botones (RocolaOs.UsoBotones.cs)
                UnicaTarjeta.Nueva("LOS BOTONES", unicaCAzul2, 1,
                    // (el dueno, 22-12-2026: «un seleccionador que me permita elegir entre abrir el buscador y asistente con el rojo o la version anterior»)
                    // la opcion es el valor de la clave: 0 = como en la 58 (ROJO + flecha), 1 = el menu del ROJO solo. Con el menu, ROJO + flecha sigue sirviendo.
                    UnicaFilas.Eleccion("Buscar y pedir ayuda", "Solo rojo: sale un menú. Rojo + flecha: como antes.", new[] { "Rojo + flecha", "Solo rojo" },
                        () => RocolaOs.AjusteSiNo(RocolaOsUso.KMenu) ? 1 : 0, k => RocolaOs.PonAjuste(RocolaOsUso.KMenu, k == 1 ? "1" : "0"), fabrica: 1, clave: RocolaOsUso.KMenu),
                    UnicaB.Os("Avisos arriba, sin tapar", "Salen en la esquina, sobre la letra, y duran 5 segundos.", RocolaOsUso.KAvisos, nuevo: true),
                    UnicaB.Os("Detalles al usarla", "Las flechas pasan de página, el rojo sale del buscador y más.", RocolaOsUso.KDetalles, nuevo: true)),
                // (la 65) los dos interruptores del buscador nuevo (aqui hay lugar: en «Lo que suena» ya no cabian)
                UnicaTarjeta.Nueva("AL BUSCAR", unicaCLila2, 1,
                    UnicaB.Funcion("Orden nuevo al buscar", "Primero lo que se llama como lo escrito; con dos nombres, lo de los dos.", RocolaOsBusca65.Mejor,
                        () => !RocolaOs.AjusteSiNo("buscador2") ? "Necesita el buscador nuevo (buscador2) encendido." : null, nuevo: true),
                    UnicaB.Funcion("Filtros al buscar", "Botones grandes: Todo, Canciones, Discos y Artistas.", RocolaOsFiltros65.Funcion,
                        () => !buscadorPortadas ? "Necesita «Buscador con portadas» (en «Lo que suena»)." : null, nuevo: true)),
            };
        }
    }
    // F14: las teclas del buscador (g1490: al abrirse, g1491: donde va cada una, g1492: la letra de las teclas)
    public partial class Form1
    {
        private partial class SearchOverlay
        {
            private bool tfFacil;   // las teclas de ahora son las del teclado facil

            // g1490 (ReiniciaNuevo, que corre cada vez que se abre el buscador): las teclas de XP o las del teclado facil, segun la funcion
            internal void RocolaOsTeclasRehaz()
            {
                bool quiero = nuevo && RocolaOsFv3.TecladoFacil;
                if (quiero != tfFacil)
                {
                    rows.Clear();
                    if (quiero)
                    {
                        AddRow("ABCDEFGHI"); AddRow("JKLMNÑOPQ"); AddRow("RSTUVWXYZ");
                        List<SearchKey> sp = new List<SearchKey>();
                        sp.Add(new SearchKey { Kind = KKind.Space, Label = "ESPACIO" });
                        sp.Add(new SearchKey { Kind = KKind.Back, Label = "BORRAR" });
                        rows.Add(sp);
                    }
                    else BuildKeys();
                    tfFacil = quiero;
                    fnS = -1f;   // la letra de las teclas se hace otra vez (g1492)
                    repW = -1;   // y el reparto
                    SelRow = quiero ? 0 : 1; SelCol = 0;
                }
                else if (tfFacil) { SelRow = 0; SelCol = 0; }   // (al abrir el buscador empieza en la A)
            }
            internal bool RocolaOsTeclasFacilActiva { get { return tfFacil; } }
            // g1492: el tamano de la letra de las teclas (24 px a escala 1; en el facil, mas grande)
            internal float RocolaOsTeclaPx(float deSiempre) { return tfFacil ? deSiempre * 1.35f : deSiempre; }

            // g1491 (LayoutKeysNuevo): donde va cada tecla del teclado facil: 3 filas de 9 letras y ESPACIO y BORRAR, repartidas en TODO el alto del teclado (mas altas que las de siempre).
            // false = las de XP
            private bool RocolaOsTeclasFacil(RepartoBusca r)
            {
                if (!tfFacil || rows.Count < 2) return false;
                int n = rows.Count;
                int h = Math.Max(4, (r.Teclado.Height - (n - 1) * r.Hueco) / n);
                for (int f = 0; f < n; f++)
                {
                    List<SearchKey> fila = rows[f];
                    int y = r.Teclado.Y + f * (h + r.Hueco);
                    if (f < n - 1)
                    {
                        int c = fila.Count, w = Math.Max(4, (r.Teclado.Width - (c - 1) * r.Hueco) / c);
                        int ancho = c * w + (c - 1) * r.Hueco, x0 = r.Teclado.X + (r.Teclado.Width - ancho) / 2;
                        for (int i = 0; i < c; i++) fila[i].R = new RectangleF(x0 + i * (w + r.Hueco), y, w, h);
                    }
                    else
                    {
                        int total = r.Teclado.Width - r.HuecoFila4 * (fila.Count - 1), x = r.Teclado.X;
                        int primera = (fila.Count == 2) ? (int)Math.Round(total * 340f / 562f) : total / Math.Max(1, fila.Count);
                        for (int i = 0; i < fila.Count; i++)
                        {
                            int w = (fila.Count == 2 && i == 1) ? total - primera : primera;
                            fila[i].R = new RectangleF(x, y, w, h);
                            x += w + r.HuecoFila4;
                        }
                    }
                }
                return true;
            }
        }
    }
}
