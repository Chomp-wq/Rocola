// ROCOLA OS (encargo D de sistema-49, 4-12-2026; CADENA_NUEVA_B.md, «Corregir las bocinas con el celular»): LA HOJA «Corregir las bocinas con el celular…»
// de Ctrl+F3 -> Billar. Cuatro tarjetas, en el orden en que se hace:
//   1 TOCAR EL BARRIDO     las instrucciones en palabras sencillas (RecForge II, WAV, 48 kHz, fuente sin procesar, 2 o 3 lugares) y el boton que toca
//                          la senal en mono con la rocola callada (se puede parar; dice cuanto va)
//   2 LEER LAS GRABACIONES el boton que lee la memoria USB (solo lee), el avance y, por cada grabacion, si sirve o que le paso y que hacer
//   3 LO QUE SE MIDIO      la grafica (cada lugar, el promedio, el objetivo y la correccion) y cuanto sube y baja
//   4 DECIDIR DE OIDO      «Escuchar con la correccion» / «sin ella» (en vivo, sin guardar), «Quedarme con la correccion» (se guarda en rocola_os.txt y se
//                          enciende), el interruptor «Usar la correccion de las bocinas» y «Quitar la correccion»
// Todo lo pesado corre en un hilo de fondo (RocolaOsBocinasCelular.LeeLaUsb); la hoja solo pinta lo que ya esta hecho y se vuelve a leer cada 0,5 s.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    public partial class Form1
    {
        // LA GRAFICA (una pieza de la hoja, como CurvaEqView: no se toca, solo se ve)
        private sealed class BocinasGrafica : IPieza
        {
            private readonly CajaPieza caja;
            CajaPieza IPieza.Caja { get { return caja; } }
            public Color BackColor { get { return caja.BackColor; } set { caja.BackColor = value; } }
            public Rocola.Nativo.Letra Font { get { return caja.Font; } set { caja.Font = value; } }
            public bool TabStop { get { return caja.TabStop; } set { caja.TabStop = value; } }
            public int Width { get { return caja.Bounds.Width; } }
            public int Height { get { return caja.Bounds.Height; } }
            public string Name { get { return caja.Name; } set { caja.Name = value; } }
            public void Invalidate() { caja.Invalidate(); }
            private RocolaOsBocinasResultado r;
            public BocinasGrafica()
            {
                caja = new CajaPieza(this, 0, 0); caja.RepintaConMedida = true; caja.Transparente = true;
                BackColor = Color.Transparent; TabStop = false;
            }
            public void Pon(RocolaOsBocinasResultado x) { r = x; Invalidate(); }
            private const double DbMax = 12.0;
            private static float X(Rectangle a, double hz)
            {
                double lo = Math.Log(RocolaOsBocinasCurva.NodoHz(0)), hi = Math.Log(RocolaOsBocinasCurva.NodoHz(RocolaOsBocinasCurva.Nodos - 1));
                return (float)(a.Left + a.Width * (Math.Log(hz) - lo) / (hi - lo));
            }
            private static float Y(Rectangle a, double db)
            {
                if (db > DbMax) db = DbMax; else if (db < -DbMax) db = -DbMax;
                return (float)(a.Top + a.Height * (DbMax - db) / (2.0 * DbMax));
            }
            private void Linea(SKCanvas g, Rectangle a, double[] hz, double[] y, Color c, float ancho)
            {
                if (y == null || hz == null || y.Length != hz.Length) return;
                PointF[] pts = new PointF[y.Length];
                for (int i = 0; i < y.Length; i++) pts[i] = new PointF(X(a, hz[i]), Y(a, y[i]));
                using (SKPaint p = PinturaXp.Pluma(c, ancho)) { p.StrokeJoin = SKStrokeJoin.Round; Pixel.Lineas(g, pts, p, true); }
            }
            void IPieza.PintaContenido(SKCanvas g)
            {
                AjusteLetra modo = AjusteLetra.DelSistema;
                Rectangle all = new Rectangle(0, 0, Width - 1, Height - 1);
                using (SKPaint fondo = PinturaXp.Pincel(Color.FromArgb(14, 18, 38))) Pixel.Rellena(g, all, fondo, true);
                using (SKPaint borde = PinturaXp.Pluma(Color.FromArgb(46, 58, 104), 1f)) Pixel.TrazaRect(g, all, borde, true);
                Rocola.Nativo.Letra f = Font ?? CajaPieza.LetraDeFabrica;
                int pie = f.AltoEntero + 8;
                Rectangle a = new Rectangle(34, 6, Width - 34 - 8, Height - pie - 6 - 14);
                if (a.Width < 20 || a.Height < 20) return;
                using (SKPaint tx = PinturaXp.Pincel(Color.FromArgb(120, 130, 160)))
                {
                    for (int db = -12; db <= 12; db += 6)
                    {
                        float y = Y(a, db);
                        using (SKPaint p = PinturaXp.Pluma(db == 0 ? Color.FromArgb(120, 130, 170) : Color.FromArgb(40, 50, 86), 1f)) Pixel.Linea(g, a.Left, y, a.Right, y, p, true);
                        if (db == 12 || db == -12) continue;
                        string t = db > 0 ? "+" + db : db < 0 ? "−" + (-db) : "0";
                        SizeF sz = TextoGdiPlus.Mide(t, f, modo, new SizeF(0, 0), FormatoTexto.SinFormato);
                        TextoGdiPlus.Escribe(g, t, f, modo, tx, new RectangleF(a.Left - sz.Width - 2, y - sz.Height / 2f, 0, 0), FormatoTexto.SinFormato);
                    }
                    double[] marcas = { 100.0, 1000.0, 10000.0 }; string[] nom = { "100", "1k", "10k" };
                    for (int i = 0; i < marcas.Length; i++)
                    {
                        float x = X(a, marcas[i]);
                        using (SKPaint p = PinturaXp.Pluma(Color.FromArgb(60, 72, 118), 1f)) Pixel.Linea(g, x, a.Top, x, a.Bottom, p, true);
                        SizeF sz = TextoGdiPlus.Mide(nom[i], f, modo, new SizeF(0, 0), FormatoTexto.SinFormato);
                        TextoGdiPlus.Escribe(g, nom[i], f, modo, tx, new RectangleF(i == 0 ? x + 2 : x - sz.Width / 2f, a.Bottom + 1, 0, 0), FormatoTexto.SinFormato);
                    }
                }
                RocolaOsBocinasResultado q = r;
                if (q == null)
                {
                    using (SKPaint tb = PinturaXp.Pincel(Color.FromArgb(150, 160, 190)))
                    {
                        string t = "Aquí saldrá lo que se midió.";
                        SizeF sz = TextoGdiPlus.Mide(t, f, modo, new SizeF(0, 0), FormatoTexto.SinFormato);
                        TextoGdiPlus.Escribe(g, t, f, modo, tb, new RectangleF(a.Left + (a.Width - sz.Width) / 2f, a.Top + (a.Height - sz.Height) / 2f, 0, 0), FormatoTexto.SinFormato);
                    }
                    return;
                }
                int recorte = g.Save(); g.ClipRect(new SKRect(a.Left, a.Top, a.Right, a.Bottom), SKClipOperation.Intersect, false);
                Color cLugar = Color.FromArgb(45, 110, 165, 255), cProm = Color.FromArgb(235, 240, 255), cObj = Color.FromArgb(255, 206, 120), cCorr = Color.FromArgb(120, 230, 165), cQuedara = Color.FromArgb(255, 150, 210);
                foreach (double[] l in q.PorLugar) Linea(g, a, q.Hz, l, cLugar, 1.25f);
                Linea(g, a, q.Hz, q.Objetivo, cObj, 1.5f);
                Linea(g, a, q.Hz, q.Respuesta, cProm, 1.5f);
                double[] quedara = new double[q.Hz.Length]; for (int i = 0; i < quedara.Length; i++) quedara[i] = q.Respuesta[i] + q.Correccion[i];
                Linea(g, a, q.Hz, quedara, cQuedara, 2.0f);
                Linea(g, a, q.Hz, q.Correccion, cCorr, 2.5f);
                g.RestoreToCount(recorte);
                string[] ley = { "suena", "objetivo", "quedará", "corrección" };
                Color[] col = { cProm, cObj, cQuedara, cCorr };
                float lx = 8, ly = Height - pie + 4 + f.AltoEntero / 2f;
                for (int i = 0; i < ley.Length; i++)
                {
                    using (SKPaint p = PinturaXp.Pluma(col[i], 2f)) Pixel.Linea(g, lx, ly, lx + 12, ly, p, true);
                    SizeF sz = TextoGdiPlus.Mide(ley[i], f, modo, new SizeF(0, 0), FormatoTexto.SinFormato);
                    using (SKPaint tb = PinturaXp.Pincel(Color.FromArgb(170, 180, 205))) TextoGdiPlus.Escribe(g, ley[i], f, modo, tb, new RectangleF(lx + 16, ly - sz.Height / 2f, 0, 0), FormatoTexto.SinFormato);
                    lx += 16 + sz.Width + 10;
                }
            }
        }

        private static string BocinasDb(double v) { return v.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',').Replace("-", "−"); }

        // la hoja interior (Ctrl+F3 -> Billar -> «Corregir las bocinas con el celular…»)
        private UnicaHoja UnicaBillarHojaBocinas(UnicaCtx u)
        {
            Form1 f = this;
            Color cTocar = Color.FromArgb(120, 200, 255), cLee = Color.FromArgb(255, 206, 120), cMide = Color.FromArgb(120, 230, 165), cOido = Color.FromArgb(190, 160, 255);
            string aviso = "";
            RocolaOsBocinasSenal.Hornea();   // (52, S6) la senal del barrido se hornea de fondo al abrir la hoja, no en el hilo de la pantalla al tocar
            Func<bool> sinOsGris = () => !RocolaOs.Activo;
            return new UnicaHoja
            {
                Titulo = "Corregir las bocinas con el celular",
                AlSalir = ff => { ff.RocolaOsBocinasPara(); RocolaOsBocinasEscucha.Termina(); },
                Tarjetas = new[]
                {
                    UnicaTarjeta.Nueva("1 · TOCAR EL BARRIDO", cTocar, 0,
                        UnicaFilas.Texto(() => "Graba con el celular donde se sientan los clientes, con una app SIN procesamiento (RecForge II: WAV, 48 kHz, fuente «sin procesar»). Toca el barrido y no te muevas hasta que acabe. Repite en 2 o 3 lugares."),
                        UnicaFilas.Botones(UnicaFilas.Boton(() => f.RocolaOsBocinasSegundos() >= 0 ? "Parar el barrido" : "Tocar el barrido",
                            () => { if (f.RocolaOsBocinasSegundos() >= 0) { f.RocolaOsBocinasPara(); aviso = ""; } else aviso = f.RocolaOsBocinasToca(); }, sinOsGris)),
                        UnicaFilas.Texto(() =>
                        {
                            double s = f.RocolaOsBocinasSegundos();
                            if (s >= 0) return "Suena: " + ((int)s) + " s de " + ((int)Math.Round(RocolaOsBocinasSenal.Total)) + ". Los dos pitidos del principio y los dos barridos son la señal: grábalos enteros.";
                            return f.rocolaOsBocinasSeCorto ? "Se cortó porque empezó una canción: esa grabación no sirve. Repite el barrido."
                                : aviso.Length > 0 ? aviso : "Suena en mono, con el volumen puesto y la rocola callada.";
                        })),
                    UnicaTarjeta.Nueva("2 · LEER LAS GRABACIONES", cLee, 1,
                        UnicaFilas.Texto(() => "Pasa las grabaciones a una memoria USB y conéctala a la rocola, que solo las lee, o súbelas desde el celular. Sirven WAV, M4A, MP3, OGG, FLAC y 3GP."),   // (la 57) o desde el celular
                        UnicaFilas.Botones(UnicaFilas.Boton(() => RocolaOsBocinasCelular.Leyendo ? "Leyendo…" : "Leer las grabaciones de la memoria USB",
                                () => { aviso = ""; RocolaOsBocinasCelular.LeeLaUsb(() => f.nowPlaying != null || f.videoOn); u.Refresca(); }, () => !RocolaOs.Activo || RocolaOsBocinasCelular.Leyendo)),
                        UnicaFilas.Botones(UnicaFilas.Boton(() => "Leer del celular (" + RocolaOsTelefonoIdeas.GrabacionesSubidas() + ")",   // (la 57)
                                () => { aviso = ""; RocolaOsBocinasCelular.LeeLasSubidas(() => f.nowPlaying != null || f.videoOn); u.Refresca(); }, () => !RocolaOs.Activo || RocolaOsBocinasCelular.Leyendo || RocolaOsTelefonoIdeas.GrabacionesSubidas() == 0),
                            UnicaFilas.Boton("Olvidar lo leído", () => { RocolaOsBocinasEscucha.Termina(); RocolaOsBocinasCelular.Olvida(); RocolaOsBocinasCelular.BorraSubidas(); }, () => !RocolaOs.Activo || RocolaOsBocinasCelular.Leyendo)),   // (la 57) y borra las subidas
                        UnicaFilas.Texto(() =>
                        {
                            if (RocolaOsBocinasCelular.Leyendo) return RocolaOsBocinasCelular.Progreso;
                            string[] rr = RocolaOsBocinasCelular.Renglones();
                            string a2 = RocolaOsBocinasCelular.Aviso ?? "";
                            if (rr.Length == 0) return a2.Length > 0 ? a2 : "Todavía no se leyó ninguna grabación.";
                            return (a2.Length > 0 ? a2 + "\n" : "") + string.Join("\n", rr);
                        })),
                    UnicaTarjeta.Nueva("3 · LO QUE SE MIDIÓ", cMide, 1,
                        UnicaFilas.Pieza(106, ancho =>
                        {
                            BocinasGrafica g = new BocinasGrafica(); g.Font = u.FDes; g.Name = "UnicaBocinasGrafica";
                            int visto = -1;
                            Action refresca = delegate
                            {
                                int v = RocolaOsBocinasCelular.Version;
                                if (v == visto) return;
                                visto = v; g.Pon(RocolaOsBocinasCelular.Resultado);
                            };
                            refresca();
                            return new UnicaPiezaViva { Pieza = g, Refresca = refresca };
                        }),
                        UnicaFilas.Texto(() =>
                        {
                            RocolaOsBocinasResultado r = RocolaOsBocinasCelular.Resultado;
                            if (r == null) return "Cuando se lean las grabaciones, aquí se ve cómo suena el lugar y qué se corregiría. Solo se toca entre 100 Hz y 10 kHz; la voz (500 Hz a 2 kHz) se queda como está.";
                            return r.Lugares + (r.Lugares == 1 ? " lugar" : " lugares") + ": baja como mucho " + BocinasDb(-r.MaxCorte) + " dB y sube como mucho " + BocinasDb(r.MaxSube) + " dB. "
                                + "Recorta lo que resuena.";
                        })),
                    UnicaTarjeta.Nueva("4 · DECIDIR DE OÍDO", cOido, 0,
                        UnicaFilas.Texto(() => localAuto ? "Compara sin cortar la música. Nada se guarda hasta «Quedarme con la corrección»."
                                                         : "Para oírla, enciende el «Modo billar» (en la página Billar): la corrección va dentro de su curva."),
                        UnicaFilas.Botones(UnicaFilas.Boton(() => RocolaOsBocinasEscucha.Activa && !RocolaOsBocinasEscucha.Sin ? "● Con la corrección" : "Escuchar con la corrección",
                                () => RocolaOsBocinasEscucha.Pide(false), () => !RocolaOs.Activo || RocolaOsBocinasEscucha.Candidata == null)),
                        UnicaFilas.Botones(UnicaFilas.Boton(() => RocolaOsBocinasEscucha.Activa && RocolaOsBocinasEscucha.Sin ? "● Sin ella" : "Escuchar sin ella",
                                () => RocolaOsBocinasEscucha.Pide(true), () => !RocolaOs.Activo || RocolaOsBocinasEscucha.Candidata == null)),
                        UnicaFilas.Botones(UnicaFilas.Boton("Dejar de comparar", () => RocolaOsBocinasEscucha.Termina(), () => !RocolaOsBocinasEscucha.Activa)),
                        UnicaFilas.Botones(UnicaFilas.Boton("Quedarme con la corrección", () =>
                            {
                                RocolaOsBocinasResultado r = RocolaOsBocinasCelular.Resultado;
                                if (r == null) return;
                                RocolaOsBocinasEscucha.Termina();
                                if (RocolaOsBocinasCelular.Guarda(r.Guardar, r.Lugares)) { aviso = ""; u.Cambio(); u.Refresca(); }
                            }, () => { RocolaOsBocinasResultado r = RocolaOsBocinasCelular.Resultado; return !RocolaOs.Activo || r == null || (RocolaOs.AjusteSiNo(RocolaOsBocinasCelular.KUsar) && RocolaOsBocinasCelular.YaGuardada(r.Guardar)); })),
                        UnicaFilas.Botones(UnicaFilas.Boton("Quitar la corrección guardada", () => { RocolaOsBocinasEscucha.Termina(); RocolaOsBocinasCelular.Quita(); u.Cambio(); u.Refresca(); },
                            () => !RocolaOs.Activo || RocolaOsBocinasCelular.LeeGuardada() == null)),
                        UnicaFilas.Texto(() =>
                        {
                            RocolaOsBocinasGuardada g = RocolaOsBocinasCelular.LeeGuardada();
                            if (g == null) return "No hay ninguna corrección guardada.";
                            return "Guardada el " + g.Fecha + " con " + g.Lugares + (g.Lugares == 1 ? " lugar" : " lugares") + (RocolaOs.AjusteSiNo(RocolaOsBocinasCelular.KUsar) ? ", en uso." : ", apagada.");
                        })),
                    UnicaTarjeta.Nueva("5 · USAR LA CORRECCIÓN", cMide, 1,
                        UnicaFilas.Interruptor("Usar la corrección de las bocinas", "Va dentro de la curva del billar, en lugar de la afinación de 8 bandas.",
                            () => RocolaOs.AjusteSiNo(RocolaOsBocinasCelular.KUsar), v => { if (RocolaOs.PonAjuste(RocolaOsBocinasCelular.KUsar, v ? "1" : "0")) { RocolaOs.Apunta(RocolaOsBocinasCelular.Nombre, "usar la correccion: " + (v ? "si" : "no")); RocolaOsBillar2.Precalienta(44100); } },
                            fabrica: true, clave: RocolaOsBocinasCelular.KUsar, noDeFabrica: true)),
                },
            };
        }
    }
}
