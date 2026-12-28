// (la 66, 28-12-2026) F20 «PON TODAS TUS CANCIONES DE UNA VEZ», EN GRANDE Y PRESENTADO POR LA ESTRELLA (clave elige_todas).
// Pedido del dueno del 10-12-2026: que quien pone las canciones de una en una sepa que se forman solas, justo al acabar una cancion con creditos sin usar.
// El 28-12-2026 vio que no servia (era un letrero chico en la franja de abajo, y la atraccion lo tapaba en el mismo instante en que acababa la cancion) y pidio:
// «El mensaje debe verse, que el cliente lo lea de ahuevo».
// COMO FUNCIONA: es la pregunta del asistente (como F18, RocolaOs.Fv3.cs) con un solo boton. Mientras esta abierta, las flechas, VERDE y ROJO son suyos
// (RocolaOsFvTodasTecla, desde g1880): antes de TodasLeerMs ninguno hace nada; despues, VERDE o ROJO lo quitan y cuenta como leido; las flechas solo hacen que la
// estrella senale. La moneda, SALTAR y el volumen no pasan por aqui. Nada de esto toca creditos ni la cola.
using System;
using System.Drawing;
using SkiaSharp;
using Rocola.Nativo;

namespace Rocola
{
    public partial class Form1
    {
        private static bool rocolaOsF20;                       // la estrella esta diciendo «pon todas tus canciones de una vez»
        private int rocolaOsF20Abre, rocolaOsF20Tecla;         // Environment.TickCount de cuando salio, y del ultimo boton con el abierto (0 = ninguno)
        private bool rocolaOsF20Sono, rocolaOsF20Leido;        // sonaba en el latido de antes; con estos creditos ya lo leyo alguien
        private bool rocolaOsF20Pend; private DateTime rocolaOsF20PendDesde;   // falta que alguien lo lea: sale con un boton posterior a esa hora
        private int rocolaOsF20Latido, rocolaOsF20Cred;

        // en silencio, con creditos y sin nada en la fila (con el infinito nunca queda en silencio; en la fiesta libre los creditos no hacen falta)
        private bool RocolaOsFvTodasToca()
        { return nowPlaying == null && queue.Count == 0 && credits > 0 && !RocolaOsInfEncendido && !RocolaOsFiestaLibreVa; }

        // nada encima: sin buscador (ni sus paredes), ayuda, ajustes, atraccion, video ni la reja de las letras
        private bool RocolaOsFvTodasCabe()
        {
            return !configMode && !ajustesAbiertos && !attractOn && !videoOn && !AsistenteVisible && !rocolaOsLetrasOn && !libBuilding
                && !RocolaOsSinAsistente() && AsistentePermitido() && !RocolaOsAvisoGrande.Otro("elige_todas");
        }

        internal void RocolaOsFvTodasLatido()
        {
            bool sono = nowPlaying != null, toca = RocolaOsFvTodasToca();
            int ahora = Environment.TickCount;
            rocolaOsF20Latido = ahora;
            if (credits <= 0) { rocolaOsF20Leido = false; rocolaOsF20Pend = false; }   // la tanda acaba con el ultimo credito
            if (rocolaOsF20)
            {
                if (!asistenteVisible) RocolaOsFvTodasFin(false, "se cerro sin contestar");   // (Ctrl+F3, la despedida...)
                else if (!toca) RocolaOsFvTodasFin(false, credits <= 0 ? "ya no hay creditos" : "ya suena otra");
                else if (credits > rocolaOsF20Cred) rocolaOsF20Tecla = ahora == 0 ? 1 : ahora;   // cayo una moneda: hay alguien enfrente
                else if (rocolaOsF20Tecla != 0) { if (unchecked(ahora - rocolaOsF20Tecla) >= RocolaOsFv.TodasDejaMs) RocolaOsFvTodasFin(true, "lo tuvo enfrente y se fue"); }
                else if (unchecked(ahora - rocolaOsF20Abre) >= RocolaOsFv.TodasSolaMs) RocolaOsFvTodasFin(false, "nadie toco nada");
            }
            rocolaOsF20Cred = credits;
            if (rocolaOsF20Sono && toca && !rocolaOsF20Leido) { rocolaOsF20Pend = true; rocolaOsF20PendDesde = DateTime.MinValue; }   // acaba de terminar la ultima
            else if (!toca) rocolaOsF20Pend = false;
            rocolaOsF20Sono = sono;
            RocolaOsFvTodasSale();
        }

        // si falta que alguien lo lea y ya se puede, sale. Desde el latido (1 s) y desde el reloj de XP (g1885), para que salga en cuanto alguien toca un boton.
        private void RocolaOsFvTodasSale()
        {
            if (!rocolaOsF20Pend || rocolaOsF20 || rocolaOsF20Leido || lastInput <= rocolaOsF20PendDesde || !RocolaOsFvTodasToca() || !RocolaOsFvTodasCabe()) return;
            bool acaba = rocolaOsF20PendDesde == DateTime.MinValue;
            rocolaOsF20Pend = false;
            try
            {
                rocolaOsF20 = true; rocolaOsRojo = 0;
                AbreAsistente();
                if (!asistenteVisible) { rocolaOsF20 = false; return; }
                rocolaOsF20Abre = Environment.TickCount; rocolaOsF20Tecla = 0;
                if (!acaba) { rocolaOsF20Tecla = rocolaOsF20Abre; if (rocolaOsF20Tecla == 0) rocolaOsF20Tecla = 1; }   // hay alguien enfrente
                AnimaAsistente(AsistenteGestoGpu.Explicar);
                RocolaOsAvisoGrande.Pone("elige_todas", true);
                RocolaOsFv.TodasVeces++;
                RocolaOs.Apunta("elige_todas", "la estrella dice que pongan todas de una vez (" + credits + " creditos sin usar, " + (acaba ? "acaba de terminar la cancion)" : "alguien se acerco)"));
            }
            catch (Exception ex) { rocolaOsF20 = false; RocolaOsAvisoGrande.Pone("elige_todas", false); RocolaOs.Falla("elige_todas", "sacar el mensaje", ex); }
        }

        private void RocolaOsFvTodasFin(bool leido, string como)
        {
            if (!rocolaOsF20) return;
            if (asistenteVisible) CierraAsistente();
            rocolaOsF20 = false;   // (despues de cerrar: el globo que se va es el suyo)
            RocolaOsAvisoGrande.Pone("elige_todas", false);
            if (leido) rocolaOsF20Leido = true;
            else if (RocolaOsFvTodasToca()) { rocolaOsF20Pend = true; rocolaOsF20PendDesde = lastInput; }
            RocolaOs.Apunta("elige_todas", (leido ? "leido (" : "sin leer (") + como + (leido ? "): no vuelve a salir con estos creditos" : rocolaOsF20Pend ? "): vuelve a salir con el primer boton" : ")"));
        }

        internal void RocolaOsFvTodasOlvida() { if (rocolaOsF20) { rocolaOsF20 = false; RocolaOsAvisoGrande.Pone("elige_todas", false); } }

        // (g1880, RocolaOsUsoTecla) los botones con el mensaje abierto. true = lo atendio (tambien los que no hacen nada). La moneda y SALTAR, false: lo de siempre.
        private bool RocolaOsFvTodasTecla(Tecla kc, bool repetida)
        {
            if (!rocolaOsF20 || !asistenteVisible || IsCoin(kc) || IsSkip(kc)) return false;
            bool cierra = IsOK(kc) || IsBack(kc);
            if (!cierra && !IsLeft(kc) && !IsRight(kc) && !IsUp(kc) && !IsDown(kc)) return false;
            rocolaOsRojo = 0;
            if (repetida) return true;
            int ahora = Environment.TickCount;
            rocolaOsF20Tecla = ahora == 0 ? 1 : ahora; asistenteActividadTick = ahora;
            if (cierra && unchecked(ahora - rocolaOsF20Abre) >= RocolaOsFv.TodasLeerMs) RocolaOsFvTodasFin(true, IsOK(kc) ? "VERDE" : "ROJO");
            else AnimaAsistente(AsistenteGestoGpu.Senalar);
            return true;
        }

        // (g1885, RocolaOsUsoAtraccionSecs: el reloj de XP, con la rocola en silencio) la atraccion espera a que el mensaje salga y se vaya. Con topes: si el latido
        // se parara, la atraccion entra igual.
        private bool RocolaOsFvTodasEspera()
        {
            if (!RocolaOsFvTodasToca() || !RocolaOsFv.Activa(RocolaOsFv.F20)) return false;
            RocolaOsFvTodasSale();
            if (rocolaOsF20) return asistenteVisible;
            return (rocolaOsF20Sono || rocolaOsF20Pend && lastInput > rocolaOsF20PendDesde) && !rocolaOsF20Leido && RocolaOsFvTodasCabe()
                && unchecked(Environment.TickCount - rocolaOsF20Latido) < 3000;
        }

        // ---------------------------------------------------------------- el globo: lo mismo que «¿Necesitas ayuda?» (vidrio, letra y colores), con su dibujo
        internal static int RocolaOsFvTodasPagina { get { Form1 f = RocolaOs.LaRocola; return 100000 + (f != null ? Math.Max(0, Math.Min(9999, f.credits)) : 0); } }   // cae otra moneda: otro globo

        // la letra mas grande (de 'px' para abajo, hasta 'min') con la que 't' cabe en 'ancho'
        private static Rocola.Nativo.Letra RocolaOsFvTodasLetra(string fam, string t, float px, float min, float ancho)
        {
            while (true)
            {
                Rocola.Nativo.Letra l = Rocola.Nativo.Letra.EnPixeles(fam, px, true);
                if (px <= min || TextoGdiPlus.Mide(t, l, AjusteLetra.Suave, SizeF.Empty, null).Width <= ancho) return l;
                l.Dispose(); px -= 1f;
            }
        }

        // el boton, en el globo (lo usan el dibujo, el brillo de la tarjeta y el raton)
        internal static Rectangle RocolaOsFvTodasBoton(int x, int derecha, int w, int h)
        { return new Rectangle(x, (int)(h * .755f), Math.Max(1, w - x - derecha), Math.Max(22, (int)(h * .165f))); }

        internal static SKBitmap RocolaOsFvTodasPinta(int w, int h, int cuantos)
        {
            w = Math.Max(1, w); h = Math.Max(1, h);
            bool uno = cuantos <= 1;
            string titulo = uno ? "Te queda 1 crédito" : "Te quedan " + cuantos + " créditos";
            string l1 = uno ? "Elige otra canción" : "Pon todas tus canciones", l2 = uno ? "La próxima vez, ponlas todas juntas" : "¡de una vez!";
            const string pie = "Se forman solas y suenan una tras otra";
            SKBitmap bmp = Mapas.Nuevo(w, h);
            string fam = Letras.Resuelve("Trebuchet MS");
            bool suave = true, copia = false, medio = false; AjusteLetra aj = AjusteLetra.Suave;
            int x = AsistenteGloboMargen(w), tw = Math.Max(1, w - x - Math.Max(12, w / 20));
            using (SKCanvas g = new SKCanvas(bmp))
            using (Rocola.Nativo.Letra fT = RocolaOsFvTodasLetra(fam, titulo, Math.Max(24f, Math.Min(64f, h * .12f)), 20f, tw))
            using (Rocola.Nativo.Letra f1 = RocolaOsFvTodasLetra(fam, l1, Math.Max(20f, Math.Min(50f, h * .088f)), 16f, tw))
            using (Rocola.Nativo.Letra f2 = RocolaOsFvTodasLetra(fam, l2, Math.Max(20f, Math.Min(50f, h * .088f)), 14f, tw))
            using (Rocola.Nativo.Letra fP = RocolaOsFvTodasLetra(fam, pie, Math.Max(14f, Math.Min(28f, h * .050f)), 12f, tw))
            using (SKPaint blanco = new SKPaint { Color = Color.FromArgb(246, 248, 255).Sk() })
            using (SKPaint dorado = new SKPaint { Color = Color.FromArgb(255, 214, 102).Sk() })
            using (SKPaint claro = new SKPaint { Color = Color.FromArgb(214, 226, 246).Sk() })
            {
                g.Clear(Color.Transparent.Sk());
                using (SKPath borde = AsistenteGloboCamino(w, h))
                using (SKShader degradado = DegradadoV(new Rectangle(0, 0, w, h), Color.FromArgb(252, 24, 42, 74), Color.FromArgb(248, 10, 18, 37), medio)) using (SKPaint vidrio = new SKPaint { Shader = degradado })
                using (SKPaint halo = new SKPaint { Color = Color.FromArgb(35, 101, 206, 255).Sk(), StrokeWidth = 5f })
                using (SKPaint brillo = new SKPaint { Color = Color.FromArgb(220, 142, 215, 255).Sk(), StrokeWidth = 1.8f })
                { Pixel.Traza(g, borde, halo, suave, medio, copia); Pixel.Rellena(g, borde, vidrio, suave, medio, copia); Pixel.Traza(g, borde, brillo, suave, medio, copia); }
                FormatoTexto fi = new FormatoTexto(); fi.Vertical = Alinea.Centro; fi.Banderas = BanderasTexto.SinPartir;
                TextoGdiPlus.Escribe(g, titulo, fT, aj, blanco, new RectangleF(x, h * .045f, tw + 4, h * .145f), fi, copia, medio);
                TextoGdiPlus.Escribe(g, l1, f1, aj, dorado, new RectangleF(x, h * .205f, tw + 4, h * .105f), fi, copia, medio);
                TextoGdiPlus.Escribe(g, l2, f2, aj, uno ? claro : dorado, new RectangleF(x, h * .305f, tw + 4, h * .105f), fi, copia, medio);
                // el dibujo: las canciones formadas, 1 > 2 > 3 (la primera, sonando, en verde)
                int n = uno ? 3 : Math.Min(4, cuantos);
                float lado = Math.Min(h * .17f, tw / (4 * 1.42f)), paso = lado * 1.42f, y = h * .445f;
                Color verdeC = Color.FromArgb(70, 200, 105), azulC = Color.FromArgb(150, 215, 255);
                FormatoTexto fc = new FormatoTexto(); fc.Horizontal = Alinea.Centro; fc.Vertical = Alinea.Centro; fc.Banderas = BanderasTexto.SinPartir;
                using (Rocola.Nativo.Letra fN = Rocola.Nativo.Letra.EnPixeles(fam, Math.Max(16f, lado * .56f), true))
                    for (int i = 0; i < n; i++)
                    {
                        RectangleF c = new RectangleF(x + 2 + i * paso, y, lado, lado);
                        bool pri = i == 0;
                        using (SKPath camino = ContornoRedondo(Rectangle.Round(c), (int)(lado * .22f)))
                        using (SKPaint relleno = new SKPaint { Color = (pri ? Color.FromArgb(255, 30, 104, 70) : Color.FromArgb(235, 34, 54, 96)).Sk() })
                        using (SKPaint contorno = new SKPaint { Color = (pri ? Color.FromArgb(150, 235, 188) : Color.FromArgb(150, 180, 215, 255)).Sk(), StrokeWidth = 2.2f })
                        { Pixel.Rellena(g, camino, relleno, suave, medio, copia); Pixel.Traza(g, camino, contorno, suave, medio, copia); }
                        TextoGdiPlus.Escribe(g, (i + 1).ToString(), fN, aj, blanco, c, fc, copia, medio);
                        if (i == n - 1) break;
                        float fx = c.Right + (paso - lado) * .22f, fw = (paso - lado) * .56f, cy = c.Top + lado * .5f, fh = fw * .62f;
                        using (SKPath flecha = new SKPath())
                        using (SKPaint pf = new SKPaint { Color = azulC.Sk() })
                        { flecha.MoveTo(fx, cy - fh); flecha.LineTo(fx + fw, cy); flecha.LineTo(fx, cy + fh); flecha.Close(); Pixel.Rellena(g, flecha, pf, suave, medio, copia); }
                    }
                TextoGdiPlus.Escribe(g, pie, fP, aj, claro, new RectangleF(x, h * .635f, tw + 4, h * .085f), fi, copia, medio);
                // el unico boton: VERDE
                Rectangle b = RocolaOsFvTodasBoton(x, Math.Max(12, w / 20), w, h), ka, kb, kv;
                AsistenteControlesOpcion(b, out ka, out kb, out kv);
                using (SKPath camino = ContornoRedondo(b, Math.Min(18, b.Height / 3)))
                using (SKPaint relleno = new SKPaint { Color = Color.FromArgb(240, 28, 96, 66).Sk() })
                using (SKPaint contorno = new SKPaint { Color = Color.FromArgb(150, 235, 188).Sk(), StrokeWidth = 2.4f })
                { Pixel.Rellena(g, camino, relleno, suave, medio, copia); Pixel.Traza(g, camino, contorno, suave, medio, copia); }
                CtrlDot(g, suave, aj, copia, medio, kv.Left, kv.Top + kv.Height / 2, kv.Width, verdeC);   // (donde late el brillo de la tarjeta: AsistenteVerdeEn)
                const string rot = "Aprieta el botón verde";
                float bx = b.Left + 22, ba = kv.Left - 14 - bx;
                using (Rocola.Nativo.Letra fB = RocolaOsFvTodasLetra(fam, rot, Math.Max(16f, Math.Min(38f, b.Height * .46f)), 13f, ba))
                    TextoGdiPlus.Escribe(g, rot, fB, aj, blanco, new RectangleF(bx, b.Top, ba + 6, b.Height), fi, copia, medio);
            }
            return bmp;
        }
    }
}
