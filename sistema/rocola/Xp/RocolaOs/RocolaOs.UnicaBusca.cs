// (la 55, encargo FV4, 14-12-2026) F8 de AGENTS.md (9-12-2026): BUSCAR UN AJUSTE EN Ctrl+F3. Con la clave ajustes_buscar (apagada de fabrica), arriba a
// la derecha de la ventana hay una caja: se escribe una palabra («noche», «volumen», «brillo») y la pagina se vuelve «Buscar» con los mandos que la
// tienen en su nombre (primero) o en su descripcion, su tarjeta o su seccion; al elegir uno, la ventana va a su seccion, pestana u hoja y le pone el foco.
// LA TECLA C ES LA MONEDA (AGENTS.md: «la moneda y la letra C son la misma tecla»): aqui la moneda sigue mandando (nunca se pierde un credito), asi que
// la C no se puede escribir y la busqueda no la usa ni en lo escrito ni en los nombres: «nohe» encuentra «noche». El pie lo explica con la caja en foco.
// Ctrl+F pone el foco en la caja; Intro o Abajo, en el primer resultado; Esc borra lo escrito y vuelve a donde estaba. Apagada: ni caja ni nada.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Text;
using Rocola.Nativo;
using SkiaSharp;

namespace Rocola
{
    public partial class Form1
    {
        internal sealed partial class UnicaVentana
        {
            private const int EspVistazo = 1, EspBusca = 2;
            private const int MaxHallados = 12;
            private const string PieBusca = "Escribe una palabra y elige con Intro. La C es la tecla de la moneda: aquí no se escribe y la búsqueda no la usa («nohe» encuentra «noche»).";
            private int especial;                    // 0: una seccion; EspVistazo: «De un vistazo» (F9); EspBusca: lo que se busco (F8)
            private Grupo rail;
            private UnicaCajaBusca caja;
            private sealed class UnicaBuscado { public string Nombre, Donde, Pieza, Hoja, EnNombre, EnTodo; public int Sec, Pest; }
            private List<UnicaBuscado> indice;
            private readonly List<UnicaBuscado> hallados = new List<UnicaBuscado>();
            private int halladosTotal;
            private string buscado = "";
            private int antesSec, antesPest, antesEspecial; private readonly List<string> antesPila = new List<string>();

            // ---------------------------------------------------------------- la caja (arriba a la derecha, junto al titulo)
            private void PonCaja(bool si)
            {
                if (si && caja == null)
                {
                    caja = new UnicaCajaBusca(fBot, fDes, this);
                    caja.SetBounds(960 - 16 - 200, YTitulo, 200, 30);
                    Dlg.Controls.Add(caja);
                }
                else if (!si && caja != null)
                {
                    if (especial == EspBusca) { buscado = ""; Restaura(); }
                    Dlg.Controls.Remove(caja); ((IPieza)caja).Caja.Desecha(null); caja = null;
                }
            }
            private int AnchoTitulo(int xt) { return caja == null ? 560 : Math.Max(120, Math.Min(560, 960 - 16 - 200 - 12 - xt)); }

            // lo que se escribio (la caja avisa en cada letra)
            internal void AlEscribir(string t)
            {
                string q = UnicaNormaliza(t);
                if (q.Trim().Length < 2)
                {
                    if (especial == EspBusca) Restaura();
                    return;
                }
                PreparaBusqueda(t, q);
                Pagina();
            }
            private void PreparaBusqueda(string t, string q)
            {
                buscado = t;
                IndiceAlDia();
                Busca(q);
                if (especial != EspBusca)
                {
                    antesSec = sec; antesPest = pest; antesEspecial = especial; antesPila.Clear(); antesPila.AddRange(pila);
                    SalirDeLaHoja(); especial = EspBusca;
                }
            }
            // Esc en la caja: si hay algo escrito, se borra y la ventana vuelve a donde estaba
            internal bool BorraBusqueda()
            {
                if (caja == null || caja.Texto.Length == 0) return false;
                caja.Pon("");
                if (especial == EspBusca) Restaura();
                return true;
            }
            private void Restaura()
            {
                especial = antesEspecial; sec = antesSec; pest = antesPest; pila.Clear(); pila.AddRange(antesPila); buscado = "";
                Pagina();
            }
            internal void AlPrimerResultado()
            {
                if (especial != EspBusca || hallados.Count == 0) return;
                IPieza p = Dlg.PiezaLlamada("Unica:Buscado:0");
                if (p != null) { Hoja.PonFoco(p, true); try { visor.AVista(p); } catch { } }
            }
            internal void AyudaCaja(bool foco) { PonAyuda(foco ? PieBusca : null); }

            // elegir un resultado: su seccion, su pestana (o su hoja interior) y el foco en su mando
            private void VaAResultado(int k)
            {
                if (k < 0 || k >= hallados.Count) return;
                UnicaBuscado b = hallados[k];
                SalirDeLaHoja();
                especial = 0; buscado = ""; if (caja != null) caja.Pon("");
                sec = b.Sec; pest = b.Pest; pila.Clear(); focoAlAbrir.Clear();
                if (b.Hoja != null) { pila.Add(b.Hoja); focoAlAbrir.Add(""); }
                focoAlVolver = b.Pieza;   // (Pagina le pone el foco a la pieza que se llama asi en la pagina nueva)
                Pagina();
                // a la vista: el mando (si esta apagado -gris, sin foco- se ensena igual; el foco se queda en lo primero de la pagina)
                IPieza dest = PiezaDeLaPagina(b.Pieza);
                try { visor.AVista(dest ?? Hoja.Foco as IPieza); } catch { }
            }
            // la pieza que se llama asi en la pagina de ahora, aunque este apagada (Dlg.PiezaLlamada solo da las encendidas)
            private IPieza PiezaDeLaPagina(string nombre)
            {
                IPieza p = Dlg.PiezaLlamada(nombre);
                return p ?? PiezaDentro(cont as IPieza, (nombre ?? "").Replace(",", ""));
            }
            private static IPieza PiezaDentro(IPieza c, string nombre)
            {
                if (c == null || c.Caja.Hijas == null || nombre.Length == 0) return null;
                foreach (IPieza x in c.Caja.Hijas.Lista)
                {
                    if (x == null || x.Caja.IsDisposed || !x.Caja.VisiblePropio) continue;
                    if ((x.Caja.Name ?? "").Replace(",", "") == nombre) return x;
                    IPieza d = PiezaDentro(x, nombre); if (d != null) return d;
                }
                return null;
            }

            // ---------------------------------------------------------------- la pagina «Buscar»
            private UnicaTarjeta[] TarjetasBusca()
            {
                Color ac = Color.FromArgb(120, 190, 255);
                if (hallados.Count == 0)
                    return new[] { UnicaTarjeta.Nueva("NADA CON «" + buscado.Trim().ToUpperInvariant() + "»", ac, -1,
                        UnicaFilas.Texto(() => "Prueba otra palabra: «volumen», «noche», «brillo», «Spotify», «créditos»…"),
                        UnicaFilas.Texto(() => "La C es la tecla de la moneda: aquí no se escribe y la búsqueda no la usa («nohe» encuentra «noche»).")) };
                UnicaFila lista = UnicaFilas.Lista(hallados.Count, () =>
                {
                    List<string[]> l = new List<string[]>();
                    foreach (UnicaBuscado b in hallados) l.Add(new[] { b.Nombre, b.Donde });
                    return l;
                }, null, k => VaAResultado(k));
                lista.Nombre = "Buscado";
                List<UnicaFila> filas = new List<UnicaFila> { lista };
                if (halladosTotal > hallados.Count) { int mas = halladosTotal - hallados.Count; filas.Add(UnicaFilas.Texto(() => "Y " + mas + (mas == 1 ? " más" : " más") + ": escribe otra palabra para ver menos.")); }
                return new[] { UnicaTarjeta.Nueva("ELIGE Y TE LLEVA", ac, -1, filas.ToArray()) };
            }

            // ---------------------------------------------------------------- el indice (son objetos sueltos, sin piezas)
            // se rearma al empezar cada busqueda (no en cada letra): con un interruptor recien movido hay filas que ahora salen o se esconden
            private void IndiceAlDia() { if (indice == null || especial != EspBusca) indice = ArmaIndice(); }
            private List<UnicaBuscado> ArmaIndice()
            {
                List<UnicaBuscado> l = new List<UnicaBuscado>();
                HashSet<string> visto = new HashSet<string>(StringComparer.Ordinal);
                UnicaCtx u = new UnicaCtx { F = F };
                for (int i = 0; i < Secs.Length; i++)
                {
                    UnicaSeccion s = Secs[i];
                    if (s.Falta) continue;
                    try
                    {
                        if (s.Tarjetas != null)
                            for (int p = 0; p < s.NumPestanas; p++)
                            {
                                string donde = s.Nombre + (s.Pestanas != null && s.Pestanas.Length > 1 ? " › " + s.Pestanas[p] : "");
                                Indexa(l, visto, s.Tarjetas(F, u, p), i, p, null, donde);
                            }
                        if (s.Hojas != null && s.Hoja != null)
                            foreach (string h in s.Hojas)
                            {
                                UnicaHoja uh = s.Hoja(F, u, h);
                                if (uh != null) Indexa(l, visto, uh.Tarjetas, i, 0, h, s.Nombre + " › " + (uh.Titulo ?? h));
                            }
                    }
                    catch (Exception ex) { RocolaOs.Falla("ventana-unica", "buscar: armar «" + s.Nombre + "»", ex); }
                }
                // Archivos es una sola pieza (el gestor), no mandos: se le ponen a mano sus entradas (la 59, dueno-f3-b7)
                for (int i = 0; i < Secs.Length; i++)
                {
                    if (Secs[i].Falta || Secs[i].Id != "archivos") continue;
                    string d = Secs[i].Nombre;
                    Mete(l, visto, "La papelera", "borradas, devolver canciones", "", d, "gestor de archivos", i, 0, null);
                    Mete(l, visto, "Agregar música desde una memoria USB", "copiar canciones", "", d, "gestor de archivos", i, 0, null);
                    Mete(l, visto, "Los archivos de la rocola", "renombrar, borrar, carpetas", "", d, "gestor de archivos", i, 0, null);
                }
                return l;
            }
            private static void Indexa(List<UnicaBuscado> l, HashSet<string> visto, UnicaTarjeta[] ts, int sec, int pest, string hoja, string donde)
            {
                if (ts == null) return;
                foreach (UnicaTarjeta t in ts)
                {
                    if (t == null || t.Filas == null) continue;
                    string tt = t.Titulo ?? "";
                    string primera = null;
                    foreach (UnicaFila fila in t.Filas)
                    {
                        if (fila == null || fila.Oculta) continue;   // (lo que hoy no se ve tampoco se encuentra)
                        if (fila is UnicaFilaBotones fb)
                        {
                            foreach (UnicaBoton b in fb.Botones)
                            {
                                string n = b.Ahora; if (string.IsNullOrEmpty(n)) continue;
                                Mete(l, visto, n, "", tt, donde, "Unica:" + n, sec, pest, hoja);
                                if (primera == null) primera = "Unica:" + n;
                            }
                            continue;
                        }
                        if (!(fila is UnicaMando) || string.IsNullOrEmpty(fila.Nombre)) continue;
                        string desc = "", pieza = "Unica:" + fila.Nombre;
                        if (fila is UnicaFilaInterruptor fi) desc = (fi.Desc ?? "") + " " + (fi.Ayuda ?? "");
                        else if (fila is UnicaFilaInterruptorAviso fa) desc = fa.Desc ?? "";
                        else if (fila is UnicaFilaDeslizador fd) desc = fd.Desc ?? "";
                        else if (fila is UnicaFilaEleccion fe) { desc = (fe.Desc ?? "") + (fe.Opciones != null ? " " + string.Join(" ", fe.Opciones) : ""); pieza = "Unica:" + fila.Nombre + ":0"; }
                        Mete(l, visto, fila.Nombre, desc, tt, donde, pieza, sec, pest, hoja);
                        if (primera == null) primera = pieza;
                    }
                    // la tarjeta misma (su titulo), para quien busca «pared» o «spotify»: lleva a su primer mando
                    if (tt.Length > 0 && primera != null)
                    {
                        string nt = tt.Length > 1 ? tt.Substring(0, 1) + tt.Substring(1).ToLowerInvariant() : tt;
                        Mete(l, visto, nt, "", "", donde, primera, sec, pest, hoja);
                    }
                }
            }
            private static void Mete(List<UnicaBuscado> l, HashSet<string> visto, string nombre, string desc, string tarjeta, string donde, string pieza, int sec, int pest, string hoja)
            {
                if (!visto.Add(nombre + "\u0001" + donde)) return;
                l.Add(new UnicaBuscado
                {
                    Nombre = nombre, Donde = donde, Pieza = pieza, Sec = sec, Pest = pest, Hoja = hoja,
                    EnNombre = " " + UnicaNormaliza(nombre) + " ", EnTodo = " " + UnicaNormaliza(nombre + " " + desc + " " + tarjeta + " " + donde) + " ",
                });
            }
            private void Busca(string q)
            {
                hallados.Clear(); halladosTotal = 0;
                string[] pal = q.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                List<UnicaBuscado> enNombre = new List<UnicaBuscado>(), enOtro = new List<UnicaBuscado>();
                foreach (UnicaBuscado b in indice)
                {
                    if (Tiene(b.EnNombre, pal)) enNombre.Add(b);
                    else if (Tiene(b.EnTodo, pal)) enOtro.Add(b);
                }
                halladosTotal = enNombre.Count + enOtro.Count;
                foreach (UnicaBuscado b in enNombre) if (hallados.Count < MaxHallados) hallados.Add(b);
                foreach (UnicaBuscado b in enOtro) if (hallados.Count < MaxHallados) hallados.Add(b);
            }
            private static bool Tiene(string en, string[] pal)
            {
                foreach (string p in pal) if (en.IndexOf(p, StringComparison.Ordinal) < 0) return false;
                return true;
            }

            // para las pruebas (--prueba-fv4): buscar sin ventana y ver que sale
            internal List<string> PruebaBusca(string t)
            {
                IndiceAlDia();
                Busca(UnicaNormaliza(t));
                List<string> l = new List<string>();
                foreach (UnicaBuscado b in hallados) l.Add(b.Nombre + " | " + b.Donde + " | " + b.Pieza + (b.Hoja != null ? " | hoja " + b.Hoja : ""));
                return l;
            }
            internal int PruebaIndice() { if (indice == null) indice = ArmaIndice(); return indice.Count; }
            // (--prueba-fv4) elegir el resultado k de la busqueda t: la barra de la ventana y la pieza, si esta en la pagina nueva (el foco se lo pone Pagina; sin mostrar la hoja no hay foco)
            internal string PruebaVa(string t, int k) { PruebaBusca(t); if (k >= hallados.Count) return ""; string pz = hallados[k].Pieza; VaAResultado(k); IPieza d = PiezaDeLaPagina(pz); return Dlg.Text + " | " + (d != null ? (d.Caja.Enabled ? "" : "(apagado) ") + pz : "(no esta en la pagina)"); }
        }

        // minusculas, sin acentos, la ñ como n, solo letras, numeros y espacios, y SIN LA C (es la tecla de la moneda: no se puede escribir)
        private static char UnicaSinAcento(char c)
        {
            switch (c)
            {
                case '\u00e1': case '\u00e0': case '\u00e4': case '\u00e2': case '\u00e3': return 'a';
                case '\u00e9': case '\u00e8': case '\u00eb': case '\u00ea': return 'e';
                case '\u00ed': case '\u00ec': case '\u00ef': case '\u00ee': return 'i';
                case '\u00f3': case '\u00f2': case '\u00f6': case '\u00f4': case '\u00f5': return 'o';
                case '\u00fa': case '\u00f9': case '\u00fc': case '\u00fb': return 'u';
                case '\u00f1': return 'n';
                case '\u00e7': return 'c';
                default: return c;
            }
        }
        internal static string UnicaNormaliza(string t)
        {
            // (sin Normalize: el programa va con la globalizacion invariante, donde no quita los acentos) a mano, letra por letra
            if (string.IsNullOrEmpty(t)) return "";
            string d = t.ToLowerInvariant();
            StringBuilder sb = new StringBuilder(d.Length);
            bool esp = false;
            foreach (char ch0 in d)
            {
                char ch = UnicaSinAcento(ch0);
                if (ch == 'c') continue;
                if (char.IsLetterOrDigit(ch)) { sb.Append(ch); esp = false; }
                else if (!esp && sb.Length > 0) { sb.Append(' '); esp = true; }
            }
            return sb.ToString().TrimEnd();
        }

        // LA CAJA DE BUSCAR: una lupa, lo escrito (o «Buscar un ajuste» en tenue) y la rayita donde va la siguiente letra si tiene el foco
        internal sealed class UnicaCajaBusca : IPieza, IUnicaAtiendeEscape
        {
            private readonly CajaPieza caja;
            CajaPieza IPieza.Caja { get { return caja; } }
            private readonly Rocola.Nativo.Letra letra, chica;
            private readonly UnicaVentana v;
            private string texto = "";
            internal string Texto { get { return texto; } }
            internal UnicaCajaBusca(Rocola.Nativo.Letra l, Rocola.Nativo.Letra c, UnicaVentana v)
            {
                letra = l; chica = c; this.v = v;
                caja = new CajaPieza(this, 0, 0); caja.Transparente = true; caja.RepintaConMedida = true; caja.BackColor = Color.Transparent;
                caja.Seleccionable = true; caja.TabStop = true; caja.Mano = true; caja.Name = "UnicaBuscar";
            }
            internal void SetBounds(int x, int y, int w, int h) { caja.SetBounds(x, y, w, h); }
            internal void Pon(string t) { t = t ?? ""; if (t == texto) return; texto = t; caja.Invalidate(); }
            bool IUnicaAtiendeEscape.AtiendeEscape() { return v.BorraBusqueda(); }
            void IPieza.RatonAbajo(Raton e) { caja.Focus(); }
            bool IPieza.QuiereTecla(Tecla k) { return k == Tecla.Enter || k == Tecla.Down || k == Tecla.Back || k == Tecla.Space; }
            void IPieza.TeclaAbajo(PulsoTecla e)
            {
                if (e.KeyData == Tecla.Enter || e.KeyData == Tecla.Down) { e.Handled = true; v.AlPrimerResultado(); }
            }
            void IPieza.Caracter(PulsoCaracter e)
            {
                char ch = e.KeyChar; string t = texto;
                if (ch == '\b') { if (t.Length > 0) t = t.Substring(0, t.Length - 1); }
                else if (ch == (char)127) t = "";
                else if (ch >= ' ' && t.Length < 30) t += ch;
                else return;
                e.Handled = true;
                if (t == texto) return;
                texto = t; caja.Invalidate();
                v.AlEscribir(texto);
            }
            void IPieza.AlRecibirFoco() { caja.Invalidate(); v.AyudaCaja(true); }
            void IPieza.AlPerderFoco() { caja.Invalidate(); v.AyudaCaja(false); }
            void IPieza.PintaContenido(SKCanvas g)
            {
                int w = caja.Bounds.Width, h = caja.Bounds.Height;
                bool foco = caja.Focused;
                using (SKPath pa = ContornoRedondo(new Rectangle(0, 0, w - 1, h - 1), 8))
                using (SKPaint b = PinturaXp.Pincel(Color.FromArgb(18, 23, 47)))
                using (SKPaint pn = PinturaXp.Pluma(foco ? Color.FromArgb(150, 205, 255) : Color.FromArgb(60, 72, 118), foco ? 2f : 1f))
                { Pixel.Rellena(g, pa, b, true); Pixel.Traza(g, pa, pn, true); }
                // la lupa
                Color cl = Color.FromArgb(138, 149, 182);
                using (SKPaint pn = PinturaXp.Pluma(cl, 1.6f))
                {
                    pn.IsAntialias = true;
                    float cx = 14, cy = h / 2f - 1;
                    g.DrawCircle(cx, cy, 5f, pn);
                    g.DrawLine(cx + 3.6f, cy + 3.6f, cx + 7.5f, cy + 7.5f, pn);
                }
                Rectangle r = new Rectangle(28, 0, Math.Max(1, w - 36), h);
                if (texto.Length == 0)
                    TextoGdi.Escribe(g, g.TotalMatrix, "Buscar un ajuste", chica, r, cl, BanderasGdi.EnMedio | BanderasGdi.UnRenglon | BanderasGdi.SinPrefijo | BanderasGdi.PuntosAlFinal, false);
                else
                    TextoGdi.Escribe(g, g.TotalMatrix, texto, letra, r, Color.FromArgb(222, 230, 250), BanderasGdi.EnMedio | BanderasGdi.UnRenglon | BanderasGdi.SinPrefijo | BanderasGdi.PuntosAlFinal, false);
                if (foco)
                {
                    int x = 28 + (texto.Length == 0 ? 0 : Math.Min(r.Width, TextoGdi.Mide(texto, letra).Width)) + 1;
                    using (SKPaint pn = PinturaXp.Pluma(Color.FromArgb(222, 230, 250), 1.5f)) g.DrawLine(x, 8, x, h - 8, pn);
                }
            }
        }
    }
}
