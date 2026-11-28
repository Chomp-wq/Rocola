// EL ECUALIZADOR DEL DUENO, LA PARTE DE LA PANTALLA (17 de noviembre de 2026; la etapa esta en EcualizadorDueno.cs).
//
// DOS MEMORIAS: una curva para el sonido normal (eq_dueno=) y otra para el modo billar (eq_dueno_billar=), cada una con diez numeros en dB
// separados por ';' (punto decimal, un decimal; de -12 a 12 en pasos de 0,5; si faltan o vienen mal, 0). La cadena arma la del modo que este
// puesto (el guardado: durante «Comparar a ciegas» el modo cambia en vivo pero el ecualizador NO, LocalAutoAGuardar) y, si el modo cambia,
// AplicaBocinas la lleva a la que suena y a la preparada con la rampa de la etapa. Se guardan siempre (SaveConfigPrefs).
//
// LO QUE USA LA VENTANA (todo en el hilo de la pantalla):
//   EqDuenoMedios(billar) / EqDuenoPuesto()      las 10 bandas en medios de dB (copia)
//   EqDuenoDb(billar, banda)                     una banda en dB
//   EqDuenoCambiaBanda(banda, db)                cambia una banda del modo puesto y se oye al momento (la que suena y la preparada)
//   EqDuenoCero(billar)                          pone en 0 todas las bandas de un modo
//   EqDuenoPreganDb(billar)                      el margen DE LA QUE SUENA (dB, 0 o negativa; sin su huella, el maximo)
//   EqDuenoPreganMaxDb(billar)                   lo maximo que sube la curva, con el signo cambiado (la preganancia sin huella)
//   EqDuenoSinCambia / EqDuenoSinTermina         «Escuchar sin el ecualizador» (15 s, no se guarda; EqDuenoSinPuesto, EqDuenoSinSegundos)
//   EqDuenoRespuesta(billar, hz)                 la curva del dueno (dB, sin preganancia) en esas frecuencias
//   EqDuenoFijoRespuesta(hz)                     LO QUE YA HACE LA ROCOLA en el modo puesto, aproximado (para dibujar de fondo)
//   EqDuenoModoBillar                            ¿el modo puesto es el billar?
using System;
using System.Drawing; using Rocola.Nativo; using SkiaSharp;   // EN LINUX: la curva del ecualizador dibuja con SkiaSharp directo y las funciones nativas (Xp/Nativo), sin GDI+; de System.Drawing quedan los tipos de valor (Color, Rectangle, PointF, SizeF)
// EN LINUX: (XP) using System.Drawing.Drawing2D;
// EN LINUX: (XP) using System.Windows.Forms;

namespace Rocola
{
    public partial class Form1
    {
        // Medios de dB de cada banda, por modo (de fabrica todo 0: la cadena sale bit a bit como antes).
        private static readonly int[] eqDuenoNormal = new int[EcualizadorDueno.Bandas];
        private static readonly int[] eqDuenoBillar = new int[EcualizadorDueno.Bandas];

        // El modo del ecualizador: el billar guardado (no el que «Comparar a ciegas» cambia en vivo).
        internal bool EqDuenoModoBillar { get { return localAuto; } }   // ROCOLA OS g603: (XP) internal bool EqDuenoModoBillar { get { return LocalAutoAGuardar; } } — el ecualizador del dueno con la cadena nueva (la etapa de la cadena de XP, su margen por cancion y lo fijo del local y del billar viejo se borraron el 28-11-2026)
        private int[] EqDuenoArreglo(bool billar) { return billar ? eqDuenoBillar : eqDuenoNormal; }

        internal int[] EqDuenoMedios(bool billar) { return (int[])EqDuenoArreglo(billar).Clone(); }
        // Con «Escuchar sin el ecualizador» puesto, lo que se pide a la cadena es todo en 0 (las memorias no se tocan).
        internal int[] EqDuenoPuesto() { return EqDuenoSinPuesto ? new int[EcualizadorDueno.Bandas] : EqDuenoMedios(EqDuenoModoBillar); }
        internal double EqDuenoDb(bool billar, int banda) { return banda < 0 || banda >= EcualizadorDueno.Bandas ? 0.0 : EqDuenoArreglo(billar)[banda] * 0.5; }

        // ---- ESCUCHAR SIN EL ECUALIZADOR (E1, 17-11-2026): una herramienta de la hoja, no se guarda ----
        // Hasta cuando esta quitado (Environment.TickCount, distinto de 0 siempre); 0 = no. La comparacion es con signo, como ProbandoNoche.
        private int eqDuenoSinHasta;
        internal const int EqDuenoSinMs = 15000;
        internal bool EqDuenoSinPuesto { get { int h = eqDuenoSinHasta; return h != 0 && unchecked(Environment.TickCount - h) < 0; } }
        internal int EqDuenoSinSegundos { get { int h = eqDuenoSinHasta; return EqDuenoSinPuesto ? Math.Max(1, unchecked(h - Environment.TickCount) / 1000 + 1) : 0; } }
        // Un toque lo quita (con la rampa normal, en la que suena y en la preparada); otro lo vuelve a poner.
        internal void EqDuenoSinCambia()
        {
            if (EqDuenoSinPuesto) { EqDuenoSinTermina(); return; }
            eqDuenoSinHasta = unchecked(Environment.TickCount + EqDuenoSinMs) | 1;
        }
        // Lo vuelve a poner (si estaba quitado o se le acabo el tiempo): no hace nada si no lo habia quitado.
        internal void EqDuenoSinTermina()
        {
            if (eqDuenoSinHasta == 0) return;
            eqDuenoSinHasta = 0;
        }

        // Cambia una banda del modo puesto (dB, a medio dB) y la lleva ya a la cancion que suena y a la preparada.
        internal void EqDuenoCambiaBanda(int banda, double db)
        {
            if (banda < 0 || banda >= EcualizadorDueno.Bandas || double.IsNaN(db) || double.IsInfinity(db)) return;
            eqDuenoSinHasta = 0;   // mover un deslizador vuelve a poner el ecualizador (AplicaEqDueno lleva la curva)
            EqDuenoArreglo(EqDuenoModoBillar)[banda] = EcualizadorDueno.Acota((int)Math.Round(db * 2.0, MidpointRounding.AwayFromZero));
        }

        // Todas las bandas de un modo en 0 (si es el puesto, se oye al momento).
        internal void EqDuenoCero(bool billar)
        {
            int[] a = EqDuenoArreglo(billar);
            for (int i = 0; i < a.Length; i++) a[i] = 0;
            eqDuenoSinHasta = 0;
        }

        // La frecuencia de muestreo con la que se calculan las curvas: la de la salida, o 44,1 kHz si aun no suena nada.
        private int EqDuenoTasa()
        {
            return 44100;   // la cadena nueva sale siempre a 44,1 kHz   // ROCOLA OS g604: (XP) return frecuenciaSalida > 0 ? frecuenciaSalida : 44100; — el ecualizador del dueno con la cadena nueva (la etapa de la cadena de XP, su margen por cancion y lo fijo del local y del billar viejo se borraron el 28-11-2026)
        }

        internal double[] EqDuenoRespuesta(bool billar, double[] hz) { return EcualizadorDueno.Respuesta(EqDuenoArreglo(billar), EqDuenoTasa(), hz); }

        internal double[] EqDuenoFijoRespuesta(double[] hz)
        {
            double[] r = new double[hz.Length];
            return r;
        }

        internal static readonly double[] EqCurvaHz = EqCurvaPuntos(120);
        private static double[] EqCurvaPuntos(int n)
        {
            double[] r = new double[n];
            double a = Math.Log(EcualizadorDueno.CurvaMinHz), b = Math.Log(EcualizadorDueno.CurvaMaxHz);
            for (int i = 0; i < n; i++) r[i] = Math.Exp(a + (b - a) * i / (n - 1));
            return r;
        }

        // Un Control propio pintado con GDI+ (como el deslizador y las tarjetas de la ventana): de 20 Hz a 20 kHz en escala logaritmica y de
        // -15 a +15 dB. Gris tenue: lo que ya hace la rocola; de color: tu curva (con la preganancia); blanco tenue: la suma de las dos.
        private sealed partial class CurvaEqView : IPieza   // EN LINUX: no hereda de Control: es una pieza de la hoja con su caja (Nativo/Pieza.cs); lo que usaba de Control, en Nativo/PiezasAjustes.cs
        {
            public Color Acento = Color.FromArgb(120, 200, 255);
            private double[] fijo, dueno, suma;
            public CurvaEqView()
            {
                caja = new CajaPieza(this, 0, 0); caja.RepintaConMedida = true; caja.Transparente = true;   // EN LINUX: un Control mide 0x0 de fabrica (DefaultSize); SetStyle(UserPaint | AllPaintingInWmPaint | OptimizedDoubleBuffer | ResizeRedraw | SupportsTransparentBackColor): la hoja pinta cada pieza sola y en un bufer, siempre; ResizeRedraw = RepintaConMedida y SupportsTransparentBackColor = Transparente de su caja (Nativo/Pieza.cs)
                BackColor = Color.Transparent; TabStop = false;
            }
            // Las tres lineas ya calculadas (en EqCurvaHz); se copian y se repinta.
            public void Pon(double[] f, double[] d, double[] s)
            {
                fijo = f == null ? null : (double[])f.Clone(); dueno = d == null ? null : (double[])d.Clone(); suma = s == null ? null : (double[])s.Clone();
                Invalidate();
            }
            private const double DbMax = 15.0;
            private float X(Rectangle r, double hz)
            {
                double a = Math.Log(EcualizadorDueno.CurvaMinHz), b = Math.Log(EcualizadorDueno.CurvaMaxHz);
                return (float)(r.Left + r.Width * (Math.Log(hz) - a) / (b - a));
            }
            private static float Y(Rectangle r, double db)
            {
                if (db > DbMax) db = DbMax; else if (db < -DbMax) db = -DbMax;
                return (float)(r.Top + r.Height * (DbMax - db) / (2.0 * DbMax));
            }
            private void Linea(SKCanvas g, bool suave, Rectangle r, double[] y, Color c, float ancho)   // EN LINUX: Graphics -> el lienzo (SkiaSharp) y su suavizado en un parametro (PORT_DIBUJO.md)
            {
                if (y == null || y.Length != EqCurvaHz.Length) return;
                PointF[] pts = new PointF[y.Length];
                for (int i = 0; i < y.Length; i++) pts[i] = new PointF(X(r, EqCurvaHz[i]), Y(r, y[i]));
                using (SKPaint p = PinturaXp.Pluma(c, ancho)) { p.StrokeJoin = SKStrokeJoin.Round; Pixel.Lineas(g, pts, p, suave); }   // EN LINUX: new Pen(c, ancho) -> SKPaint de trazo (Nativo/PinturaXp.cs); LineJoin.Round; g.DrawLines (Nativo/Pixel.cs)
            }
            void IPieza.PintaContenido(SKCanvas e)   // EN LINUX: OnPaint -> PintaContenido: el lienzo de la hoja con el origen en la pieza y recortado a ella (Nativo/Hoja.Pinta.cs)
            {
                SKCanvas g = e;   // EN LINUX: e.Graphics -> el lienzo (SkiaSharp)
                bool suave = true; AjusteLetra modoLetra = AjusteLetra.DelSistema;   // EN LINUX: g.SmoothingMode = SmoothingMode.AntiAlias: el estado del Graphics en una variable (PORT_DIBUJO.md); el modo de letra, el de fabrica de un WM_PAINT (TextRenderingHint.SystemDefault)
                Rectangle all = new Rectangle(0, 0, Width - 1, Height - 1);
                using (SKPaint fondo = PinturaXp.Pincel(Color.FromArgb(14, 18, 38))) Pixel.Rellena(g, all, fondo, suave);   // EN LINUX: SolidBrush -> SKPaint; FillRectangle (Nativo/Pixel.cs)
                using (SKPaint borde = PinturaXp.Pluma(Color.FromArgb(46, 58, 104), 1f)) Pixel.TrazaRect(g, all, borde, suave);   // EN LINUX: new Pen(color): ancho 1 (Nativo/PinturaXp.cs); DrawRectangle (Nativo/Pixel.cs)
                Rocola.Nativo.Letra f = Font ?? CajaPieza.LetraDeFabrica;   // EN LINUX: Font -> Letra (Nativo/Letras.cs); SystemFonts.DefaultFont -> la letra de fabrica de XP (CajaPieza.LetraDeFabrica)
                int pie = f.AltoEntero + 8;   // la leyenda va abajo   // EN LINUX: Font.Height -> AltoEntero (el renglon de GDI+ redondeado hacia arriba)
                Rectangle r = new Rectangle(30, 6, Width - 30 - 8, Height - pie - 6 - 14);   // a la izquierda los dB, abajo las frecuencias
                if (r.Width < 20 || r.Height < 20) return;
                using (SKPaint tx = PinturaXp.Pincel(Color.FromArgb(120, 130, 160)))   // EN LINUX: SolidBrush -> SKPaint
                {
                    // la rejilla: cada 5 dB (el 0 dB, mas marcado) y 100 Hz, 1 kHz y 10 kHz
                    for (int db = -15; db <= 15; db += 5)
                    {
                        float y = Y(r, db);
                        using (SKPaint p = PinturaXp.Pluma(db == 0 ? Color.FromArgb(120, 130, 170) : Color.FromArgb(40, 50, 86), 1f)) Pixel.Linea(g, r.Left, y, r.Right, y, p, suave);   // EN LINUX: Pen -> SKPaint de trazo; DrawLine (Nativo/Pixel.cs)
                        string t = db > 0 ? "+" + db : db.ToString();
                        SizeF sz = TextoGdiPlus.Mide(t, f, modoLetra, new SizeF(0, 0), FormatoTexto.SinFormato);   // EN LINUX: MeasureString(s, f): sin caja y con el formato de fabrica (Nativo/TextoGdiPlus.cs)
                        TextoGdiPlus.Escribe(g, t, f, modoLetra, tx, new RectangleF(r.Left - sz.Width - 1, y - sz.Height / 2f, 0, 0), FormatoTexto.SinFormato);   // EN LINUX: DrawString(s, f, b, x, y): la caja (x, y, 0, 0) con el formato de fabrica (Nativo/TextoGdiPlus.cs)
                    }
                    double[] marcas = { 100.0, 1000.0, 10000.0 }; string[] nom = { "100", "1k", "10k" };
                    for (int i = 0; i < marcas.Length; i++)
                    {
                        float x = X(r, marcas[i]);
                        using (SKPaint p = PinturaXp.Pluma(Color.FromArgb(60, 72, 118), 1f)) Pixel.Linea(g, x, r.Top, x, r.Bottom, p, suave);   // EN LINUX: Pen -> SKPaint de trazo; DrawLine (Nativo/Pixel.cs)
                        SizeF sz = TextoGdiPlus.Mide(nom[i], f, modoLetra, new SizeF(0, 0), FormatoTexto.SinFormato);   // EN LINUX: MeasureString(s, f) (Nativo/TextoGdiPlus.cs)
                        TextoGdiPlus.Escribe(g, nom[i], f, modoLetra, tx, new RectangleF(x - sz.Width / 2f, r.Bottom + 1, 0, 0), FormatoTexto.SinFormato);   // EN LINUX: DrawString(s, f, b, x, y) (Nativo/TextoGdiPlus.cs)
                    }
                }
                int recorte = g.Save(); g.ClipRect(new SKRect(r.Left, r.Top, r.Right, r.Bottom), SKClipOperation.Intersect, false);   // EN LINUX: g.SetClip(r): reemplaza el recorte (el de la hoja ya es la pieza entera y r cae dentro: es recortar), de pixeles enteros, sin suavizar, como GDI+
                // Tres colores que no se confunden: lo de la rocola en azul, tu curva en el acento y la suma (lo que de verdad suena) en
                // blanco, encima de todo.
                Linea(g, suave, r, fijo, Color.FromArgb(110, 165, 255), 1.5f);   // EN LINUX: con el suavizado del Graphics
                Linea(g, suave, r, dueno, Acento, 2.25f);   // EN LINUX: con el suavizado del Graphics
                Linea(g, suave, r, suma, Color.FromArgb(235, 240, 255), 1.5f);   // EN LINUX: con el suavizado del Graphics
                g.RestoreToCount(recorte);   // EN LINUX: g.ResetClip(): vuelve el recorte de antes (el de la pieza, que es lo que el WM_PAINT trae)
                // la leyenda: tres rayitas con su nombre
                string[] ley = { "lo que ya hace", "tu curva", "la suma" };
                Color[] col = { Color.FromArgb(110, 165, 255), Acento, Color.FromArgb(235, 240, 255) };
                float lx = 8, ly = Height - pie + 4 + f.AltoEntero / 2f;   // EN LINUX: Font.Height -> AltoEntero
                for (int i = 0; i < 3; i++)
                {
                    using (SKPaint p = PinturaXp.Pluma(col[i], 2f)) Pixel.Linea(g, lx, ly, lx + 14, ly, p, suave);   // EN LINUX: Pen -> SKPaint de trazo; DrawLine (Nativo/Pixel.cs)
                    SizeF sz = TextoGdiPlus.Mide(ley[i], f, modoLetra, new SizeF(0, 0), FormatoTexto.SinFormato);   // EN LINUX: MeasureString(s, f) (Nativo/TextoGdiPlus.cs)
                    using (SKPaint tb = PinturaXp.Pincel(Color.FromArgb(170, 180, 205))) TextoGdiPlus.Escribe(g, ley[i], f, modoLetra, tb, new RectangleF(lx + 18, ly - sz.Height / 2f, 0, 0), FormatoTexto.SinFormato);   // EN LINUX: SolidBrush -> SKPaint; DrawString(s, f, b, x, y) (Nativo/TextoGdiPlus.cs)
                    lx += 18 + sz.Width + 14;
                }
            }
        }

        // ---- La configuracion: eq_dueno= y eq_dueno_billar= ----
        // «0.0;0.0;1.5;...» (10 numeros, punto decimal, ';'). Lo que falta o viene mal es 0; todo acotado a -12..12 dB.
        internal static void EqDuenoLee(string texto, int[] destino)
        {
            string[] p = (texto ?? "").Split(';');
            for (int i = 0; i < destino.Length; i++)
            {
                double v;
                if (i < p.Length && double.TryParse(p[i].Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)
                    && !double.IsNaN(v) && !double.IsInfinity(v))
                    destino[i] = EcualizadorDueno.Acota((int)Math.Round(Math.Max(-100.0, Math.Min(100.0, v)) * 2.0, MidpointRounding.AwayFromZero));
                else destino[i] = 0;
            }
        }
        internal static string EqDuenoTexto(int[] medios)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < medios.Length; i++)
            {
                if (i > 0) sb.Append(';');
                sb.Append((medios[i] * 0.5).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }
    }
}
