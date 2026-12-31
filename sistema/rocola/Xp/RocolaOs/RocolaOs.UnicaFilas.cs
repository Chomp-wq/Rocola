// ROCOLA OS (ventana unica de ajustes): LAS FILAS (RocolaOs.Unica.cs explica como se declaran). Cada fila sabe su alto con lo que dice ahora, arma sus
// piezas (las de Ctrl+F3: Interruptor, Deslizador, BotonPlano, Rotulo; con las medidas y las letras de la maqueta), se coloca donde el marco le dice y,
// cada 0,5 s, vuelve a LEER su valor y solo toca lo que cambio. Si su alto cambia (un texto que ahora ocupa dos renglones), lo dice y el marco vuelve a
// acomodar la hoja.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using Rocola.Nativo;

namespace Rocola
{
    public partial class Form1
    {
        // ================================================================== la base
        internal abstract class UnicaFila
        {
            public string Nombre, Clave, ClaveConfig;
            public bool Nuevo, NoDeFabrica;
            public int Separacion = 11;
            // (1-12-2026) una fila que a veces no hay (por ejemplo, el renglon y el boton que proponen otro nivel solo si hace falta): mientras esta oculta
            // no ocupa alto ni separacion y sus piezas no se ven. La entienden las que tienen su Esconde (interruptor, deslizador, texto, botones, pieza); el marco
            // la mira cada 0,5 s. Una tarjeta con todas sus filas ocultas tampoco sale.
            public Func<bool> OcultaFn;
            internal bool OcultaVista;
            internal bool Oculta { get { try { return OcultaFn != null && OcultaFn(); } catch { return false; } } }
            internal virtual void Esconde(bool si) { }
            internal UnicaCtx U;
            internal Color Acento;
            internal abstract void Crea(UnicaCtx u, Grupo padre, Color acento);
            internal abstract int AltoPara(int ancho);
            internal abstract void Coloca(int x, int y, int ancho);
            internal abstract bool Refresca();   // true si cambio su alto
            internal virtual List<string> Problemas() { return new List<string>(); }
            // La regla de todas las filas de mando: una que declara `clave:` (una clave de rocola_os.txt) NO se puede guardar sin Rocola OS (PonAjuste da
            // false): se queda en gris con este motivo. Las de variables de XP (claveConfig:) funcionan igual con o sin ella.
            internal const string SinRocolaOs = "Necesita Rocola OS encendido.";
            internal string MotivoSinRocolaOs() { return Clave != null && !RocolaOs.Activo ? SinRocolaOs : null; }
            internal virtual string Describe() { return GetType().Name; }

            // ---- ayudas
            internal static int AltoTexto(string s, Rocola.Nativo.Letra f, int ancho)
            {
                if (string.IsNullOrEmpty(s)) return 0;
                return TextoGdi.Mide(s, f, new Size(Math.Max(1, ancho), 100000), BanderasGdi.Partir | BanderasGdi.CajaTexto).Height + 1;
            }
            internal static Rotulo Rot(Grupo padre, Rocola.Nativo.Letra f, Color c)
            { Rotulo r = new Rotulo(); r.BackColor = Color.Transparent; r.ForeColor = c; r.Font = f; r.UseMnemonic = false; padre.Controls.Add(r); return r; }
            // una palabra mas ancha que su caja se parte a media palabra: se cuenta como texto cortado
            internal static void PalabrasAnchas(List<string> p, string que, string s, Rocola.Nativo.Letra f, int ancho)
            {
                if (string.IsNullOrEmpty(s)) return;
                foreach (string w in s.Split(' ', '\n'))
                    if (w.Length > 0 && TextoGdi.Mide(w, f).Width > ancho) p.Add(que + ": «" + w + "» no cabe en " + ancho + " px");
            }
        }

        // una fila de mando: un entero que se lee y se pone (el interruptor 0/1, la eleccion su numero, el deslizador su valor)
        internal abstract class UnicaMando : UnicaFila
        {
            public int? Fabrica;
            internal Action<int> PonFn;
            internal Func<int> LeeFn;
            internal int Valor() { return LeeFn(); }
            // lo mismo que hace el mando al tocarlo: su PON y apuntar que cambio
            internal void Establece(int v)
            {
                int antes, preguntas; bool apunta = C59Antes(this, out antes, out preguntas);   // (la 59) «Lo que moviste» del celular nuevo
                PonFn(v); if (U != null) { U.Cambio(); U.Tocado(Nombre, v); }
                if (apunta) C59Apunta(this, antes, preguntas);
            }
            internal abstract int[] ValoresDePrueba();
            internal override string Describe()
            {
                return GetType().Name.Replace("UnicaFila", "").ToLowerInvariant() + " «" + Nombre + "»" + (Clave != null ? " clave=" + Clave : "") + (ClaveConfig != null ? " config=" + ClaveConfig : "")
                    + " valor=" + SafeValor() + " fabrica=" + (Fabrica.HasValue ? Fabrica.Value.ToString(CultureInfo.InvariantCulture) : "(no declarada)") + (NoDeFabrica ? " [no entra en «todo de fabrica»]" : "");
            }
            private string SafeValor() { try { return Valor().ToString(CultureInfo.InvariantCulture); } catch (Exception ex) { return "(error " + ex.GetType().Name + ")"; } }
        }

        // ================================================================== el interruptor
        internal sealed class UnicaFilaInterruptor : UnicaMando
        {
            public string Desc, Ayuda; public Func<string> Motivo;   // (la 55, TEA) Ayuda: la descripcion larga, al pasar el raton (el pie de la ventana) o, en el telefono, bajo el interruptor
            private UnicaInterruptorPieza sw;
            private bool poniendo; private string motivoVisto; private int ancho;
            internal override void Crea(UnicaCtx u, Grupo padre, Color ac)
            {
                U = u; Acento = ac;
                sw = new UnicaInterruptorPieza(u.FNom, u.FDes); sw.Acento = ac; sw.Name = "Unica:" + Nombre;
                sw.CheckedChanged += delegate { if (poniendo) return; Establece(sw.Checked ? 1 : 0); Refresca(); };
                if (!string.IsNullOrEmpty(Ayuda)) { sw.Ayuda = Ayuda; sw.AlAyuda = delegate (string t) { u.Ayuda(t); }; }
                padre.Controls.Add(sw);
                motivoVisto = null; Lee();
            }
            private string Motiv() { string os = MotivoSinRocolaOs(); if (os != null) return os; try { return Motivo == null ? null : Motivo(); } catch { return null; } }
            private void Lee()
            {
                poniendo = true;
                try { bool v = LeeFn() != 0; if (sw.Checked != v) sw.Checked = v; } finally { poniendo = false; }
                string m = Motiv();
                bool gris = m != null;
                sw.Enabled = !gris;
                sw.Pon(Nombre, gris ? m : (Desc ?? ""), gris ? U.CApagado : U.CTexto, gris ? U.CAviso : U.CTenue, Nuevo);
                motivoVisto = m;
            }
            internal override int AltoPara(int w) { ancho = w; return OcultaVista ? 0 : sw.Mide(w); }
            internal override void Esconde(bool si) { OcultaVista = si; if (sw != null) ((IPieza)sw).Caja.Visible = !si; }
            internal override void Coloca(int x, int y, int w) { sw.SetBounds(x, y, w, AltoPara(w)); }
            internal override bool Refresca()
            {
                int antes = AltoPara(ancho);
                Lee();
                return AltoPara(ancho) != antes;
            }
            internal override int[] ValoresDePrueba() { return new[] { 0, 1 }; }
            internal override List<string> Problemas()
            {
                List<string> p = new List<string>();
                if (OcultaVista) return p;
                PalabrasAnchas(p, "«" + Nombre + "» (nombre)", Nombre, U.FNom, ancho - UnicaInterruptorPieza.Sangria);
                PalabrasAnchas(p, "«" + Nombre + "» (descripcion)", Desc, U.FDes, ancho - UnicaInterruptorPieza.Sangria);
                if (Desc != null && Desc.Contains("\n")) p.Add("«" + Nombre + "»: la descripcion debe ser UN renglon (sin saltos)");
                return p;
            }
        }

        // ================================================================== el deslizador
        internal sealed class UnicaFilaDeslizador : UnicaMando
        {
            public string Desc; public Func<string> Motivo; public Func<int, string> Texto;
            public int Min, Max, Paso = 1; public bool Compacto; public int ValorAncho = AnchoValor; public Func<int> MinFn, MaxFn;   // (ValorAncho: un valor con palabras largas pide mas sitio)
            private Deslizador sl; private Rotulo nm, vl, ds; private UnicaEtiqueta tag;
            private bool poniendo; private int ancho, altoNm, altoDs, curMin, curMax; private string motivoVisto;
            private const int AnchoValor = 88, AnchoNombreCompacto = 68;
            private static int AnchoValorCompacto { get { return RocolaOsDudas59.Va ? 78 : 74; } }   // (dudas_59) «−12.0 dB» con punto es un poco mas ancho que con coma
            private int MinAhora() { try { return MinFn != null ? MinFn() : Min; } catch { return Min; } }
            private int MaxAhora() { try { return MaxFn != null ? MaxFn() : Max; } catch { return Max; } }
            internal override void Crea(UnicaCtx u, Grupo padre, Color ac)
            {
                U = u; Acento = ac;
                sl = new Deslizador(); sl.Acento = ac; sl.Name = "Unica:" + Nombre;
                sl.Scroll += delegate
                {
                    if (poniendo) return;
                    Establece(curMin + sl.Value * Paso);
                    Refresca();
                };
                padre.Controls.Add(sl);
                if (Nuevo && !Compacto) { tag = new UnicaEtiqueta(u.FDes); padre.Controls.Add(tag); }   // (antes que el nombre: la hoja recorta cada pieza por las de encima)
                nm = Rot(padre, u.FNom, u.CTexto); nm.Text = Nombre;
                vl = Rot(padre, u.FVal, ac); vl.TextAlign = AlineaTexto.TopRight;
                ds = Rot(padre, u.FDes, u.CTenue);
                motivoVisto = null; curMin = int.MinValue; curMax = int.MinValue; Lee();
            }
            private string Motiv() { string os = MotivoSinRocolaOs(); if (os != null) return os; try { return Motivo == null ? null : Motivo(); } catch { return null; } }
            private void Lee()
            {
                poniendo = true;
                try
                {
                    int mn = MinAhora(), mx = MaxAhora();
                    if (mx < mn) mx = mn;
                    if (mn != curMin || mx != curMax) { curMin = mn; curMax = mx; sl.Minimum = 0; sl.Maximum = Math.Max(1, (mx - mn) / Math.Max(1, Paso)); }
                    int v = LeeFn();
                    int k = (Math.Max(mn, Math.Min(mx, v)) - mn) / Math.Max(1, Paso);
                    if (sl.Value != k) sl.Value = k;
                    vl.Text = Texto != null ? Texto(v) : v.ToString(CultureInfo.InvariantCulture);
                }
                finally { poniendo = false; }
                string m = Motiv();
                bool gris = m != null;
                sl.Enabled = !gris;
                nm.ForeColor = gris ? U.CApagado : U.CTexto;
                vl.ForeColor = gris ? U.CApagado : Acento;
                ds.ForeColor = gris ? U.CAviso : U.CTenue;
                ds.Text = gris ? m : (Desc ?? "");
                motivoVisto = m;
            }
            internal override int AltoPara(int w)
            {
                ancho = w;
                if (OcultaVista) return 0;
                if (Compacto) { altoNm = 20; altoDs = 0; return 22; }
                string m = motivoVisto != null ? motivoVisto : (Desc ?? "");
                altoNm = 20; altoDs = AltoTexto(m, U.FDes, w);
                return 42 + (altoDs > 0 ? 2 + altoDs : 0);
            }
            internal override void Esconde(bool si)
            {
                OcultaVista = si;
                if (sl == null) return;
                ((IPieza)sl).Caja.Visible = !si; nm.Visible = !si; vl.Visible = !si; ds.Visible = !si;
                if (tag != null) ((IPieza)tag).Caja.Visible = !si;
            }
            internal override void Coloca(int x, int y, int w)
            {
                AltoPara(w);
                if (Compacto)
                {
                    nm.SetBounds(x, y + 2, AnchoNombreCompacto, 20);
                    sl.SetBounds(x + AnchoNombreCompacto + 8, y, w - AnchoNombreCompacto - 8 - AnchoValorCompacto - 8, 22);
                    vl.SetBounds(x + w - AnchoValorCompacto, y + 2, AnchoValorCompacto, 20);
                    ds.SetBounds(x, y + 22, w, 0);
                    return;
                }
                int nmAncho = w - ValorAncho;
                if (tag != null) nmAncho = Math.Min(nmAncho, TextoGdi.Mide(Nombre, U.FNom).Width + 6);
                nm.SetBounds(x, y, nmAncho, 20);
                vl.SetBounds(x + w - ValorAncho, y, ValorAncho, 20);
                sl.SetBounds(x, y + 20, w, 22);
                ds.SetBounds(x, y + 44, w, Math.Max(0, altoDs));
                if (tag != null)
                {
                    int tw = tag.AnchoNecesario, nw = TextoGdi.Mide(Nombre, U.FNom).Width;
                    tag.SetBounds(x + Math.Min(nw + 8, w - ValorAncho - tw - 6), y + 2, tw, 15);
                }
            }
            internal override bool Refresca()
            {
                int antes = AltoPara(ancho);
                Lee();
                return AltoPara(ancho) != antes;
            }
            internal override int[] ValoresDePrueba()
            {
                int mn = MinAhora(), mx = MaxAhora();
                int medio = mn + ((mx - mn) / 2 / Math.Max(1, Paso)) * Math.Max(1, Paso);
                List<int> l = new List<int> { mn, mx };
                if (medio != mn && medio != mx) l.Add(medio);
                return l.ToArray();
            }
            internal override List<string> Problemas()
            {
                List<string> p = new List<string>();
                if (OcultaVista) return p;
                PalabrasAnchas(p, "«" + Nombre + "» (nombre)", Nombre, U.FNom, Compacto ? AnchoNombreCompacto : ancho - ValorAncho);
                int cajaNombre = (Compacto ? AnchoNombreCompacto : ancho - ValorAncho) - (Nuevo && !Compacto ? 0 : 0);
                if (TextoGdi.Mide(Nombre, U.FNom).Width + 6 > cajaNombre) p.Add("«" + Nombre + "»: el nombre no cabe en UN renglon (" + TextoGdi.Mide(Nombre, U.FNom).Width + " px de " + cajaNombre + ")");
                if (Nuevo && !Compacto && TextoGdi.Mide(Nombre, U.FNom).Width + 6 + 8 + TextoGdi.Mide("NUEVO", U.FDes).Width > ancho - ValorAncho) p.Add("«" + Nombre + "»: no cabe con la etiqueta NUEVO");
                PalabrasAnchas(p, "«" + Nombre + "» (descripcion)", Desc, U.FDes, ancho);
                if (Texto != null)
                {
                    int cab = Compacto ? AnchoValorCompacto : ValorAncho, mn = MinAhora(), mx = MaxAhora();
                    foreach (int v in new[] { mn, mx })
                        if (TextoGdi.Mide(Texto(v), U.FVal).Width + 4 > cab) p.Add("«" + Nombre + "»: el valor «" + Texto(v) + "» no cabe en " + cab + " px");
                }
                return p;
            }
        }

        // ================================================================== la eleccion
        internal sealed class UnicaFilaEleccion : UnicaMando
        {
            public string Desc; public Func<string> Motivo; public string[] Opciones;
            private Rotulo nm, ds; private BotonPlano[] bs; private int ancho, altoDs; private string motivoVisto;
            internal override void Crea(UnicaCtx u, Grupo padre, Color ac)
            {
                U = u; Acento = ac;
                bs = new BotonPlano[Opciones.Length];
                for (int i = 0; i < bs.Length; i++)
                {
                    int k = i;
                    BotonPlano b = new BotonPlano(); b.Font = u.FBot; b.Text = Opciones[i]; b.Name = "Unica:" + Nombre + ":" + i;
                    b.Click += delegate { Establece(k); Refresca(); };
                    bs[i] = b; padre.Controls.Add(b);
                }
                nm = Rot(padre, u.FNom, u.CTexto); nm.Text = Nombre;
                ds = Rot(padre, u.FDes, u.CTenue);
                motivoVisto = null; Lee();
            }
            private string Motiv() { string os = MotivoSinRocolaOs(); if (os != null) return os; try { return Motivo == null ? null : Motivo(); } catch { return null; } }
            private void Lee()
            {
                int v = LeeFn();
                string m = Motiv(); bool gris = m != null;
                for (int i = 0; i < bs.Length; i++)
                {
                    bool on = i == v;
                    bs[i].Relleno = on ? Color.FromArgb(28, 62, 104) : Color.FromArgb(28, 34, 62);
                    bs[i].Borde = on ? Color.FromArgb(150, 205, 255) : Color.FromArgb(60, 72, 118);
                    bs[i].ForeColor = on ? Color.White : Color.FromArgb(138, 149, 182);
                    bs[i].Enabled = !gris;
                    bs[i].Invalidate();
                }
                nm.ForeColor = gris ? U.CApagado : U.CTexto;
                ds.ForeColor = gris ? U.CAviso : U.CTenue;
                ds.Text = gris ? m : (Desc ?? "");
                motivoVisto = m;
            }
            internal override int AltoPara(int w)
            {
                ancho = w;
                string m = motivoVisto != null ? motivoVisto : (Desc ?? "");
                altoDs = AltoTexto(m, U.FDes, w);
                return 20 + 6 + 28 + (altoDs > 0 ? 6 + altoDs : 0);
            }
            internal override void Coloca(int x, int y, int w)
            {
                AltoPara(w);
                nm.SetBounds(x, y, w, 20);
                int n = bs.Length, bw = (w - (n - 1) * 6) / n;
                for (int i = 0; i < n; i++) bs[i].SetBounds(x + i * (bw + 6), y + 26, i == n - 1 ? w - (n - 1) * (bw + 6) : bw, 28);
                ds.SetBounds(x, y + 60, w, Math.Max(0, altoDs));
            }
            internal override bool Refresca() { int antes = AltoPara(ancho); Lee(); return AltoPara(ancho) != antes; }
            internal override int[] ValoresDePrueba() { int[] r = new int[Opciones.Length]; for (int i = 0; i < r.Length; i++) r[i] = i; return r; }
            internal override List<string> Problemas()
            {
                List<string> p = new List<string>();
                int n = Opciones.Length, bw = (ancho - (n - 1) * 6) / n;
                foreach (string o in Opciones) if (TextoGdi.Mide(o, U.FBot).Width + 12 > bw) p.Add("«" + Nombre + "»: la opcion «" + o + "» no cabe en su boton (" + bw + " px)");
                PalabrasAnchas(p, "«" + Nombre + "» (descripcion)", Desc, U.FDes, ancho);
                return p;
            }
        }

        // ================================================================== los botones
        internal sealed class UnicaBoton
        {
            public string Texto; public Func<string> TextoFn; public Action Accion; public Func<bool> Gris;
            public Color? Relleno, Borde;   // (por si un boton ha de resaltar; de fabrica el de siempre)
            internal string Ahora { get { try { return TextoFn != null ? TextoFn() : Texto; } catch { return Texto ?? ""; } } }
        }
        internal sealed class UnicaFilaBotones : UnicaFila
        {
            public UnicaBoton[] Botones;
            private BotonPlano[] bs; private int ancho;
            internal override void Crea(UnicaCtx u, Grupo padre, Color ac)
            {
                U = u; Acento = ac;
                bs = new BotonPlano[Botones.Length];
                for (int i = 0; i < bs.Length; i++)
                {
                    UnicaBoton d = Botones[i];
                    BotonPlano b = new BotonPlano(); b.Font = u.FBot; b.Name = "Unica:" + d.Ahora;
                    b.Relleno = d.Relleno ?? Color.FromArgb(40, 48, 90); b.Borde = d.Borde ?? Color.FromArgb(70, 82, 138); b.ForeColor = Color.White;
                    b.Click += delegate
                    {
                        try { if (d.Gris != null && d.Gris()) return; } catch { }
                        try { if (d.Accion != null) d.Accion(); }
                        catch (Exception ex) { RocolaOs.Falla("ventana-unica", "el boton «" + d.Ahora + "»", ex); }
                        if (U != null) U.Refresca();
                    };
                    bs[i] = b; padre.Controls.Add(b);
                }
                Lee();
            }
            private void Lee()
            {
                for (int i = 0; i < bs.Length; i++)
                {
                    string t = Botones[i].Ahora ?? "";
                    bool gris = false; try { gris = Botones[i].Gris != null && Botones[i].Gris(); } catch { }
                    if (bs[i].Text != t) { bs[i].Text = t; bs[i].Name = "Unica:" + t; bs[i].Invalidate(); }   // (el nombre sigue al texto: «toca:Unica:<lo que dice el boton>»)
                    // (barrido 70) el que se apaga con el foco puesto (se acaba de pulsar) no se deshabilita todavia: el foco saltaba al mando de al lado y otro Enter
                    // lo cambiaba («Leer la grabacion» encendia «Usar el retraso»). Se ve apagado y no hace nada; al irse el foco se deshabilita
                    bool conFoco = gris && bs[i].Focused && bs[i].Enabled;
                    Color letra = conFoco ? Color.FromArgb(96, 104, 128) : Color.White;
                    if (bs[i].ForeColor != letra) { bs[i].ForeColor = letra; bs[i].Invalidate(); }
                    if (bs[i].Enabled == gris && !conFoco) bs[i].Enabled = !gris;
                }
            }
            internal override int AltoPara(int w) { ancho = w; return OcultaVista ? 0 : 32; }
            internal override void Esconde(bool si) { OcultaVista = si; if (bs != null) foreach (BotonPlano b in bs) ((IPieza)b).Caja.Visible = !si; }
            // anchos: cada boton lo que pide su texto, y lo que sobra, repartido igual (si no alcanza, todos iguales)
            private int[] Anchos(int w)
            {
                int n = Botones.Length; int[] a = new int[n]; int libre = w - (n - 1) * 8, suma = 0;
                for (int i = 0; i < n; i++) { a[i] = TextoGdi.Mide(Botones[i].Ahora ?? "", U.FBot).Width + 20; suma += a[i]; }
                if (suma > libre) { for (int i = 0; i < n; i++) a[i] = libre / n; }
                else { int extra = (libre - suma) / n; for (int i = 0; i < n; i++) a[i] += extra; }
                a[n - 1] += libre - Sum(a);
                return a;
            }
            private static int Sum(int[] a) { int s = 0; foreach (int x in a) s += x; return s; }
            internal override void Coloca(int x, int y, int w)
            {
                ancho = w; int[] a = Anchos(w); int px = x;
                if (OcultaVista) return;
                for (int i = 0; i < a.Length; i++) { bs[i].SetBounds(px, y, a[i], 32); px += a[i] + 8; }
            }
            internal override bool Refresca() { Lee(); return false; }
            internal override string Describe() { return "botones [" + string.Join(" | ", Array.ConvertAll(Botones, b => b.Ahora)) + "]"; }
            internal override List<string> Problemas()
            {
                List<string> p = new List<string>();
                if (OcultaVista) return p;
                int[] a = Anchos(ancho);
                for (int i = 0; i < Botones.Length; i++)
                    if (TextoGdi.Mide(Botones[i].Ahora ?? "", U.FBot).Width + 12 > a[i]) p.Add("el boton «" + Botones[i].Ahora + "» no cabe (" + a[i] + " px)");
                return p;
            }
        }

        // ================================================================== el texto (con luz)
        internal sealed class UnicaFilaTexto : UnicaFila
        {
            public Func<string> Texto; public Func<UnicaLuz> Luz;
            public bool Grande;   // (la 53) un renglon grande (la letra de los titulos): «Ahora: Ligera (lo más fluido)» de Equipo
            private Letra Fte { get { return Grande ? U.FTit : U.FDes; } }
            private Rotulo r; private UnicaLuzPieza luz; private int ancho, alto, x, y; private string visto;
            private int Sangria { get { return Luz != null ? 14 : 0; } }
            internal override void Crea(UnicaCtx u, Grupo padre, Color ac)
            {
                U = u; Acento = ac;
                if (Luz != null) { luz = new UnicaLuzPieza(); padre.Controls.Add(luz); }
                r = Rot(padre, Fte, Grande ? u.CTexto : u.CCorrido);
                Lee();
            }
            private string Ahora() { try { return Texto() ?? ""; } catch { return ""; } }
            private void Lee()
            {
                string t = Ahora(); visto = t;
                if (r.Text != t) r.Text = t;
                if (luz != null) { UnicaLuz l = UnicaLuz.Ninguna; try { l = Luz(); } catch { } luz.Luz = l; r.ForeColor = l == UnicaLuz.Mal ? Color.FromArgb(255, 132, 124) : l == UnicaLuz.Aviso ? U.CAviso : U.CCorrido; }
            }
            internal override int AltoPara(int w) { ancho = w; alto = OcultaVista ? 0 : Math.Max(16, AltoTexto(visto ?? Ahora(), Fte, w - Sangria)); return alto; }
            internal override void Esconde(bool si) { OcultaVista = si; if (r != null) r.Visible = !si; if (luz != null) ((IPieza)luz).Caja.Visible = !si; }
            internal override void Coloca(int x0, int y0, int w)
            {
                x = x0; y = y0; AltoPara(w);
                if (OcultaVista) return;
                if (luz != null) luz.SetBounds(x, y + 4, 8, 8);
                r.SetBounds(x + Sangria, y, w - Sangria, alto);
            }
            internal override bool Refresca()
            {
                int antes = alto; Lee(); int despues = AltoPara(ancho);
                if (despues != antes) return true;
                r.SetBounds(x + Sangria, y, ancho - Sangria, alto);
                return false;
            }
            internal override string Describe() { return "texto «" + (visto ?? "").Replace("\n", " / ") + "»" + (Luz != null ? " (con luz)" : ""); }
            internal override List<string> Problemas()
            {
                List<string> p = new List<string>();
                if (!OcultaVista) PalabrasAnchas(p, "texto", visto, Fte, ancho - Sangria);
                return p;
            }
        }

        // ================================================================== la lista
        internal sealed class UnicaFilaLista : UnicaFila
        {
            public int Filas; public Func<List<string[]>> Items; public Func<int> Lee; public Action<int> Pon;
            private UnicaRenglon[] rs; private int ancho; private List<string[]> visto = new List<string[]>();
            internal override void Crea(UnicaCtx u, Grupo padre, Color ac)
            {
                U = u; Acento = ac;
                rs = new UnicaRenglon[Filas];
                bool elegible = Pon != null;
                for (int i = 0; i < Filas; i++)
                {
                    int k = i;
                    UnicaRenglon r = new UnicaRenglon(u.FDes, u.FDes, elegible);
                    ((IPieza)r).Caja.Name = "Unica:" + Nombre + ":" + k;   // (para las pruebas: ROCOLA_PULSA «toca:Unica:lista:2» elige el tercer renglon visible)
                    if (elegible) r.Elige += delegate { try { Pon(k); if (U != null) U.Cambio(); } catch (Exception ex) { RocolaOs.Falla("ventana-unica", "la lista «" + Nombre + "»", ex); } Refresca(); };
                    rs[i] = r; padre.Controls.Add(r);
                }
                Relee();
            }
            private void Relee()
            {
                List<string[]> l = null; try { l = Items(); } catch { }
                if (l == null) l = new List<string[]>();
                visto = l;
                int sel = -1; try { if (Lee != null) sel = Lee(); } catch { }
                for (int i = 0; i < rs.Length; i++)
                {
                    if (i < l.Count) { rs[i].Visible = true; rs[i].Pon(l[i][0], l[i].Length > 1 ? l[i][1] : "", i == sel); }
                    else { rs[i].Pon("", "", false); rs[i].Visible = false; }
                }
            }
            internal override int AltoPara(int w) { ancho = w; return Filas * 28 + (Filas - 1) * 4; }
            internal override void Coloca(int x, int y, int w)
            { ancho = w; for (int i = 0; i < rs.Length; i++) rs[i].SetBounds(x, y + i * 32, w, 28); }
            internal override bool Refresca() { Relee(); return false; }
            internal override string Describe() { return "lista de " + Filas + " renglones (" + visto.Count + " ahora)" + (Pon != null ? ", elegible" : ", solo se ve"); }
        }

        // ================================================================== una pieza cualquiera
        internal sealed class UnicaPiezaViva { public IPieza Pieza; public Action Refresca; }
        internal sealed class UnicaFilaPieza : UnicaFila
        {
            public int Alto; public Func<int, UnicaPiezaViva> CreaFn;
            public Func<double> BarraValor;     // (la 55) una barra de avance: el telefono la dibuja con este valor (0 a 1; menos de 0: sin barra)
            public Func<double[][]> CurvaDatos; // (la 55) una curva del ecualizador: {hz, fijo, tuya (o null), suma}; el telefono la dibuja con esto
            private UnicaPiezaViva viva; private int ancho;
            internal override void Crea(UnicaCtx u, Grupo padre, Color ac)
            {
                U = u; Acento = ac;
                viva = CreaFn(Math.Max(1, ancho));
                if (viva != null && viva.Pieza != null) padre.Controls.Add(viva.Pieza);
                if (viva != null && viva.Refresca != null) viva.Refresca();
            }
            internal override int AltoPara(int w) { ancho = w; return OcultaVista ? 0 : Alto; }
            // (3-12-2026) una pieza que a veces no hay (la barra de progreso de Actualizaciones): oculta no ocupa sitio ni se ve
            internal override void Esconde(bool si) { OcultaVista = si; if (viva != null && viva.Pieza != null) viva.Pieza.Caja.Visible = !si; }
            internal override void Coloca(int x, int y, int w)
            { ancho = w; if (viva != null && viva.Pieza != null && !OcultaVista) viva.Pieza.Caja.SetBounds(x, y, w, Alto); }
            internal override bool Refresca() { if (viva != null && viva.Refresca != null) viva.Refresca(); return false; }
            internal override string Describe() { return "pieza de " + Alto + " px"; }
        }

        // ================================================================== las fabricas de filas (lo que usan las secciones)
        internal static class UnicaFilas
        {
            public static UnicaFila Interruptor(string nombre, string descripcion, Func<bool> lee, Action<bool> pon, bool? fabrica = null, string clave = null, string claveConfig = null,
                Func<string> motivo = null, bool nuevo = false, bool noDeFabrica = false, string ayuda = null)
            {
                return new UnicaFilaInterruptor
                {
                    Nombre = nombre, Desc = descripcion, Ayuda = ayuda, Clave = clave, ClaveConfig = claveConfig, Motivo = motivo, Nuevo = nuevo, NoDeFabrica = noDeFabrica,
                    Fabrica = fabrica.HasValue ? (int?)(fabrica.Value ? 1 : 0) : null, LeeFn = () => lee() ? 1 : 0, PonFn = v => pon(v != 0),
                };
            }
            public static UnicaFila Deslizador(string nombre, string descripcion, int min, int max, Func<int> lee, Action<int> pon, Func<int, string> texto, int? fabrica = null,
                string clave = null, string claveConfig = null, Func<string> motivo = null, bool nuevo = false, bool noDeFabrica = false, int paso = 1, bool compacto = false,
                Func<int> minFn = null, Func<int> maxFn = null, int separacion = 11, int anchoValor = 88)
            {
                return new UnicaFilaDeslizador
                {
                    Nombre = nombre, Desc = descripcion, Min = min, Max = max, Paso = paso, Texto = texto, Clave = clave, ClaveConfig = claveConfig, Motivo = motivo, Nuevo = nuevo,
                    NoDeFabrica = noDeFabrica, Compacto = compacto, MinFn = minFn, MaxFn = maxFn, Separacion = separacion, ValorAncho = anchoValor, Fabrica = fabrica, LeeFn = lee, PonFn = pon,
                };
            }
            public static UnicaFila Eleccion(string nombre, string descripcion, string[] opciones, Func<int> lee, Action<int> pon, int? fabrica = null, string clave = null,
                string claveConfig = null, Func<string> motivo = null, bool noDeFabrica = false)
            {
                return new UnicaFilaEleccion
                {
                    Nombre = nombre, Desc = descripcion, Opciones = opciones, Clave = clave, ClaveConfig = claveConfig, Motivo = motivo, NoDeFabrica = noDeFabrica, Fabrica = fabrica,
                    LeeFn = lee, PonFn = pon,
                };
            }
            public static UnicaBoton Boton(string texto, Action accion, Func<bool> gris = null) { return new UnicaBoton { Texto = texto, Accion = accion, Gris = gris }; }
            public static UnicaBoton Boton(Func<string> texto, Action accion, Func<bool> gris = null) { return new UnicaBoton { TextoFn = texto, Texto = texto(), Accion = accion, Gris = gris }; }
            public static UnicaFila Botones(params UnicaBoton[] botones) { return new UnicaFilaBotones { Nombre = botones.Length > 0 ? botones[0].Texto : "", Botones = botones }; }
            public static UnicaFila Texto(Func<string> texto, Func<UnicaLuz> luz = null) { return new UnicaFilaTexto { Nombre = "texto", Texto = texto, Luz = luz }; }
            // (la 53) el mismo renglon, grande (con la letra de los titulos)
            public static UnicaFila TextoGrande(Func<string> texto) { return new UnicaFilaTexto { Nombre = "texto-grande", Texto = texto, Grande = true }; }
            // (1-12-2026) la misma fila, pero que solo se ve mientras «oculta» da false (no ocupa sitio cuando no se ve)
            public static UnicaFila ConCondicion(UnicaFila fila, Func<bool> oculta) { fila.OcultaFn = oculta; return fila; }
            public static UnicaFila Lista(int filas, Func<List<string[]>> items, Func<int> lee = null, Action<int> pon = null)
            { return new UnicaFilaLista { Nombre = "lista", Filas = filas, Items = items, Lee = lee, Pon = pon }; }
            // (la 55) lo que el telefono necesita saber de una pieza que dibuja la rocola: una barra de avance o una curva
            public static UnicaFila Marca(UnicaFila pieza, Func<double> barra, Func<double[][]> curva = null)
            { UnicaFilaPieza p = pieza as UnicaFilaPieza; if (p != null) { p.BarraValor = barra; p.CurvaDatos = curva; } return pieza; }
            public static UnicaFila Pieza(int alto, Func<int, UnicaPiezaViva> crea, int separacion = 11)
            { return new UnicaFilaPieza { Nombre = "pieza", Alto = alto, CreaFn = crea, Separacion = separacion }; }
        }
    }
}
