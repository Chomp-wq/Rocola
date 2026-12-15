// ROCOLA OS (ventana unica, seccion «Archivos»; encargo AR, 4-12-2026): EL GESTOR DE ARCHIVOS NUEVO, el que decide (las piezas, que solo pintan y avisan, estan
// en RocolaOs.ArchivosGestorPiezas.cs). Es la orquestacion de siempre del gestor (la de UnicaArchivosCtl: abrir, renombrar, a la papelera, devolver, borrar ya,
// vaciar, archivo nuevo, copiar de una USB a los datos, todo con la logica de RocolaOs.Archivos.cs y los mismos dialogos y confirmaciones) mas lo nuevo de la
// maqueta aprobada (OBRA_49/maquetas/archivos, sus 11 decisiones):
//  - LUGARES en vez de pestanas: Datos de la rocola, Musica de la rocola (SOLO PARA MIRAR: ni renombrar, ni borrar, ni editar), cada USB y la Papelera;
//  - la ruta tocable, ◀ (de donde vengo) y ▲ (subir), y las dos vistas (iconos, la de fabrica, o lista; se recuerda en `archivos_vista`);
//  - AGREGAR MUSICA DESDE UNA USB: una carpeta entera o las canciones marcadas (casillas en la lista), «Copiar a la música de la rocola» (verde) y «Copiar a los
//    datos» (gris, para llaves y archivos de la rocola); la pregunta («8 canciones, 34 MB, a Música de la rocola → «Los Cuervos del Sur»; ya están 2: se
//    saltan»), el progreso (con «Cancelar la copia» y «La música sigue sonando.») y el resumen; los motivos en gris (sin memoria, sin sitio, disco «sin
//    revisar», musica solo para mirar). El que copia es RocolaOs.ArchivosMusica.cs (un hilo de fondo de prioridad minima; nunca borra ni pisa nada).
//  - el menu del boton derecho (o Apps / Mayus+F10): las mismas acciones que los botones.
// El teclado (decision 10): ◀ ▶ o Tab pasan de una zona a otra (Lugares, Archivos, Acciones); en los iconos las flechas mueven el marco; PONER abre (en la lista
// de una USB, marca o quita la marca de una cancion); lo que se escribe salta al nombre; REGRESAR (Escape) sube una carpeta y, en la raiz, vuelve a Lugares;
// desde Lugares Escape cierra la ventana.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;
using Rocola.Nativo;

namespace Rocola
{
    public partial class Form1
    {
        internal sealed class UnicaFilaGestor : UnicaFila
        {
            internal Form1 F;
            private UnicaGestor g;
            internal override void Crea(UnicaCtx u, Grupo padre, Color acento) { U = u; Acento = acento; g = new UnicaGestor(F, u); g.Crea(padre); }
            internal override int AltoPara(int ancho) { return UnicaGestor.Alto; }
            internal override void Coloca(int x, int y, int ancho) { if (g != null) g.Coloca(x, y, ancho); }
            internal override bool Refresca() { if (g != null) g.Latido(); return false; }
            internal override string Describe() { return "el gestor de archivos"; }
        }

        // una accion (un boton y su renglon del menu)
        private sealed class GAccion
        {
            internal string Texto, TextoMenu; internal GIco Ico; internal int Estilo; internal bool Puede = true; internal Action Haz; internal bool Peligro;
        }

        internal sealed class UnicaGestor
        {
            internal const int Alto = 592, AnchoLugares = 158;
            private const int TUsb = RocolaOsArchivos.TUsb, TDatos = RocolaOsArchivos.TDatos, TPapelera = RocolaOsArchivos.TPapelera, TMusica = RocolaOsArchivos.TMusica;
            private readonly Form1 F; private readonly UnicaCtx U; private readonly bool va;
            private GLetras L;
            private GLugares lug; private GMigas mig; private GArchivos arc; private GEstado est;
            private GBoton bAtras, bSube, bIconos, bLista; private readonly GBoton[] bs = new GBoton[5];
            private int px, py, pw; private bool copiandoVisto, colocado;
            // el estado
            private RocolaOsRaiz datos, papelera, musica;
            private RocolaOsRaiz[] usbs = new RocolaOsRaiz[0];
            private List<GLugar> lugares = new List<GLugar>(); private string firmaLugares = "";
            private string lugarId = "datos", dir; private RocolaOsRaiz raiz;
            private readonly List<string[]> historia = new List<string[]>();
            private List<RocolaOsTirado> tirados = new List<RocolaOsTirado>(); private int papeleraN = -1; private long papeleraBytes;
            private string estado; private bool estadoBien, ocupado, cerrada; private int fuera, vueltas;
            private readonly HashSet<string> marcas = new HashSet<string>();
            private string motivoMusica; private long motivoTick = -100000;
            private string sitioClave, sitioMotivo; private bool sitioOcupado;
            // (revision 51, D5/D6) lo que hace E/S sin que la pantalla espere: el sitio libre, la carpeta de la musica y el motivo del destino los deja un hilo de fondo; la pantalla solo lee lo guardado
            private readonly Dictionary<string, long> libres = new Dictionary<string, long>(StringComparer.Ordinal);
            private string dmCache; private bool dmListo, fondoOcupado, leyendo; private long fondoTick = -100000;
            private string sitioPend; private long sitioQuietoMs;
            private string firmaBotones = "";

            internal UnicaGestor(Form1 f, UnicaCtx u) { F = f; U = u; va = RocolaOs.Encendida(RocolaOsArchivos.Nombre); }
            private bool Vivo { get { return !cerrada && arc != null && !((IPieza)arc).Caja.IsDisposed; } }
            private RocolaOsVentanaCtx X { get { return UnicaVentanaCtx(U); } }
            private static bool HayCopia { get { RocolaOsMusicaCopia c = RocolaOsMusicaCopia.Actual; return c != null && c.Corriendo; } }
            private int Vista { get { return RocolaOs.AjusteEntero("archivos_vista") == 1 ? 1 : 0; } }
            private bool EsUsb { get { return raiz != null && raiz.Tipo == TUsb; } }
            private bool EsPapelera { get { return lugarId == "papelera"; } }
            private bool EsMusica { get { return raiz != null && raiz.Tipo == TMusica; } }
            private bool EsDatos { get { return raiz != null && raiz.Tipo == TDatos; } }

            // ================================================================== LAS PIEZAS
            internal void Crea(Grupo padre)
            {
                L = new GLetras(FamiliaUi());
                lug = new GLugares(L); arc = new GArchivos(L); mig = new GMigas(L); est = new GEstado(L);
                bAtras = new GBoton(L, false) { Cuadrado = true }; bSube = new GBoton(L, false) { Cuadrado = true }; bIconos = new GBoton(L, false) { Cuadrado = true }; bLista = new GBoton(L, false) { Cuadrado = true };
                bAtras.Pon("", GIco.Atras, 0, "UnicaAtras"); bSube.Pon("", GIco.Sube, 0, "UnicaSube"); bIconos.Pon("", GIco.Cuadricula, 4, "UnicaVistaIconos"); bLista.Pon("", GIco.Lista, 0, "UnicaVistaLista");
                for (int i = 0; i < bs.Length; i++) { bs[i] = new GBoton(L, true); bs[i].Visible(false); }
                // el orden de las piezas es el del tabulador: lugares, archivos, acciones
                padre.Controls.Add(lug); padre.Controls.Add(arc);
                foreach (GBoton b in bs) padre.Controls.Add(b);
                padre.Controls.Add(bAtras); padre.Controls.Add(bSube); padre.Controls.Add(mig); padre.Controls.Add(bIconos); padre.Controls.Add(bLista); padre.Controls.Add(est);
                ((IPieza)arc).Caja.Disposed += delegate { cerrada = true; try { L.Dispose(); } catch { } };
                // lo que pasa
                lug.Elige += delegate (int i) { if (i >= 0 && i < lugares.Count) IrA(lugares[i].Id, null, true); };
                lug.Elige2 += delegate { IrA(lugarId, null, true); };
                lug.Entra += delegate { arc.Focus(); };
                arc.Elegido += delegate { estado = null; Actualiza(); };
                arc.Abre += Abre; arc.Marca += delegate { Marca(arc.LaElegida); }; arc.Atras += delegate { Sube(); };
                arc.EscapeFn = Escape; arc.MenuFn = Menu; arc.Tenue = Tenue;
                mig.Va += delegate (int n) { VaANivel(n); };
                bAtras.Click += Atras; bSube.Click += Sube; bIconos.Click += delegate { PonVista(0); }; bLista.Click += delegate { PonVista(1); };
                foreach (GBoton b in bs) b.EscapeFn = Escape;
                datos = RocolaOsArchivos.Datos(); papelera = RocolaOsArchivos.Papelera();
                if (va) { RocolaOsArchivos.BuscaUsbs(); unicaArMontoUsb = true; }
                MiraLugares(true); RefrescaFondo(true);
                if (unicaArDirDatos == null || !RocolaOsArchivos.Dentro(datos.Ruta, unicaArDirDatos)) unicaArDirDatos = datos.Ruta;
                IrA("datos", unicaArDirDatos, false);
                CuentaPapelera();
                MiraCopiaAcabada();
            }

            internal void Coloca(int x, int y, int w)
            {
                px = x; py = y; pw = w; colocado = true; copiandoVisto = HayCopia && va;
                bool c = copiandoVisto;
                ((IPieza)bAtras).Caja.SetBounds(x, y, 30, 30); ((IPieza)bSube).Caja.SetBounds(x + 36, y, 30, 30);
                ((IPieza)mig).Caja.SetBounds(x + 74, y, w - 74 - 68, 30);
                ((IPieza)bIconos).Caja.SetBounds(x + w - 60, y, 30, 30); ((IPieza)bLista).Caja.SetBounds(x + w - 28, y, 28, 30);
                int mh = c ? 437 : 475;
                ((IPieza)lug).Caja.SetBounds(x, y + 40, AnchoLugares, mh); ((IPieza)arc).Caja.SetBounds(x + AnchoLugares + 10, y + 40, w - AnchoLugares - 10, mh);
                ((IPieza)est).Caja.SetBounds(x, y + (c ? 520 : 562), w, c ? 62 : 24);
                ColocaBotones(c ? 485 : 523);
            }
            private void ColocaBotones(int y)
            {
                int x = px;
                foreach (GBoton b in bs)
                {
                    CajaPieza cj = ((IPieza)b).Caja;
                    if (!cj.VisiblePropio) continue;
                    int a = b.AnchoIdeal();
                    cj.SetBounds(x, py + y, a, b.Estilo == 5 ? 32 : 32);
                    x += a + 8;
                }
            }

            // ================================================================== LOS LUGARES
            // cada 2 s (y al abrir): las USB, la raiz de la musica y lo que dicen los lugares; si lo que se mira ya no esta, vuelve a los datos
            private void MiraLugares(bool primera)
            {
                if (va && !primera) { RocolaOsArchivos.BuscaUsbs(); unicaArMontoUsb = true; }
                usbs = va ? RocolaOsArchivos.Usbs : new RocolaOsRaiz[0];
                if (!dmListo)   // (la primera vez, una sola, aqui: sin esto el lugar «Música» saldria en gris un instante; despues lo deja el hilo de fondo)
                {
                    try { List<string> rs = F.AllMusicRoots(); dmCache = RocolaOsMusicaUsb.RaizParaMirar(rs, RocolaOsMusicaUsb.Montajes()); string d0; motivoMusica = F.RocolaOsMusicaDestinoDe(rs, out d0); motivoTick = Environment.TickCount64; } catch { }
                    dmListo = true;
                }
                string dm = dmCache;
                musica = dm == null ? null : new RocolaOsRaiz { Nombre = "Música de la rocola", Ruta = dm, Escribe = false, Tipo = TMusica, Clave = dm };
                List<GLugar> l = new List<GLugar>();
                l.Add(new GLugar { Cabecera = true, Nombre = "LUGARES" });
                l.Add(new GLugar { Id = "datos", Nombre = "Datos de la rocola", L1 = "Ajustes y llaves", Ico = GIco.Datos });
                l.Add(new GLugar { Id = "musica", Nombre = "Música de la rocola", L1 = musica != null ? "Solo para mirar" : "No hay música en este equipo", Ico = GIco.MusicaLugar, Gris = musica == null });
                l.Add(new GLugar { Cabecera = true, Nombre = "MEMORIAS USB" });
                if (usbs.Length == 0) l.Add(new GLugar { Nota = true, Nombre = va ? "Ninguna conectada" : "Sin Rocola OS no se ven" });
                foreach (RocolaOsRaiz u in usbs)
                {
                    long lib = LibreDe(u.Ruta);
                    l.Add(new GLugar { Id = "usb:" + u.Clave, Nombre = u.Nombre.StartsWith("USB ", StringComparison.Ordinal) ? u.Nombre.Substring(4) : u.Nombre, L1 = lib >= 0 ? RocolaOsArchivos.Medida(lib) + " libres" : "", Ico = GIco.Usb });
                }
                l.Add(new GLugar { Cabecera = true, Nombre = "OTROS" });
                l.Add(new GLugar { Id = "papelera", Nombre = "Papelera", L1 = papeleraN < 0 ? "Lo que se borra" : papeleraN + (papeleraN == 1 ? " cosa" : " cosas") + " · " + RocolaOsPapelera.Dias + " días", Ico = GIco.Papelera });
                string firma = "";
                foreach (GLugar x in l) firma += x.Id + "|" + x.Nombre + "|" + x.L1 + "|" + x.L2 + "|" + x.Gris + "\n";
                if (firma != firmaLugares)
                {
                    firmaLugares = firma; lugares = l;
                    lug.Pon(lugares, IndiceLugar(lugarId));
                }
                // lo que se miraba ya no esta
                if (!primera && lugarId.StartsWith("usb:", StringComparison.Ordinal) && Array.FindIndex(usbs, u => "usb:" + u.Clave == lugarId) < 0)
                { IrA("datos", unicaArDirDatos, false); Dice("La memoria USB ya no está.", false); }
                else if (!primera && lugarId == "musica" && musica == null) { IrA("datos", unicaArDirDatos, false); }
                else if (!primera && EsMusica && musica != null && musica.Ruta != raiz.Ruta) IrA("musica", null, false);
            }
            private long LibreDe(string ruta) { long v; return ruta != null && libres.TryGetValue(ruta, out v) ? v : -1; }
            // cada 2 s, en un hilo: el sitio libre de cada USB y de los datos, la carpeta de la musica y el motivo del destino; al volver a la pantalla solo se guardan
            private void RefrescaFondo(bool fuerza)
            {
                if (!va || fondoOcupado) return;
                long t = Environment.TickCount64; if (!fuerza && t - fondoTick < 1800) return;
                fondoTick = t;
                List<string> roots; try { roots = F.AllMusicRoots(); } catch { roots = new List<string>(); }
                List<string> rutas = new List<string>(); foreach (RocolaOsRaiz u in usbs) rutas.Add(u.Ruta); if (datos != null) rutas.Add(datos.Ruta);
                fondoOcupado = true;
                RocolaOs.Hilo("archivos-sitios", delegate
                {
                    Dictionary<string, long> lib = new Dictionary<string, long>(StringComparer.Ordinal); string dm = null, motivo = null;
                    foreach (string r in rutas) { try { lib[r] = RocolaOsArchivos.Libre(r); } catch { } }
                    try { dm = RocolaOsMusicaUsb.RaizParaMirar(roots, RocolaOsMusicaUsb.Montajes()); } catch { }
                    try { string d; motivo = F.RocolaOsMusicaDestinoDe(roots, out d); } catch { motivo = "No se pudo mirar dónde está la música de la rocola."; }
                    if (!RocolaOs.Encarga("archivos-sitios-fin", delegate
                    {
                        fondoOcupado = false; if (!Vivo) return;
                        libres.Clear(); foreach (KeyValuePair<string, long> k in lib) libres[k.Key] = k.Value;
                        dmCache = dm; motivoMusica = motivo; motivoTick = Environment.TickCount64;
                        MiraLugares(true); Actualiza();
                    })) fondoOcupado = false;
                });
            }
            private int IndiceLugar(string id) { for (int i = 0; i < lugares.Count; i++) if (lugares[i].Id == id) return i; return -1; }
            private RocolaOsRaiz RaizDe(string id)
            {
                if (id == "datos") return datos; if (id == "papelera") return papelera; if (id == "musica") return musica;
                foreach (RocolaOsRaiz u in usbs) if ("usb:" + u.Clave == id) return u;
                return null;
            }

            // ================================================================== IR A UN SITIO
            private void IrA(string id, string carpeta, bool apunta)
            {
                if (ocupado) return;
                RocolaOsRaiz r = RaizDe(id);
                if (r == null) { Dice(id == "musica" ? "No hay una carpeta de música a la vista." : "Ese lugar ya no está.", false); lug.PonSel(IndiceLugar(lugarId)); return; }
                if (apunta && raiz != null && (id != lugarId || carpeta != null && carpeta != dir)) { historia.Add(new[] { lugarId, dir }); if (historia.Count > 40) historia.RemoveAt(0); }
                bool otro = id != lugarId; lugarId = id; raiz = r; marcas.Clear(); estado = otro ? null : estado;
                lug.PonSel(IndiceLugar(id));
                if (id == "papelera") { dir = r.Ruta; CargaPapelera(); }
                else Carga(carpeta ?? r.Ruta, null);
                Actualiza();
            }
            // (revision 51, D5) una carpeta de una USB o de la musica se lee en un hilo (una USB lenta o con miles de archivos congelaba la pantalla); la de los datos, al momento
            private int cargaGen;
            private void Carga(string carpeta, string elegir)
            {
                if (EsPapelera) { CargaPapelera(); return; }
                if (raiz == null) return;
                RocolaOsRaiz r = raiz;
                if (EsDatos) { string e0, d0; int f0; List<RocolaOsEntrada> l0 = LeeCarpeta(r, carpeta, out d0, out f0, out e0); AplicaCarga(d0, elegir, l0, f0, e0); return; }
                List<RocolaOsEntrada> l = null; string err = null, dd = carpeta; int ff = 0;
                int mi = ++cargaGen;   // (revision 52, R2) solo vale la ultima lectura pedida: una USB lenta no pisa a la que se pidio despues
                leyendo = true;
                EnHilo("lista", delegate { l = LeeCarpeta(r, carpeta, out dd, out ff, out err); return null; }, delegate (string _)
                {
                    if (mi != cargaGen) return;
                    leyendo = false;
                    if (raiz != r) return;
                    if (l == null) { estado = "No se pudo leer la carpeta."; estadoBien = false; Actualiza(); return; }
                    AplicaCarga(dd, elegir, l, ff, err); Actualiza();
                });
            }
            private static List<RocolaOsEntrada> LeeCarpeta(RocolaOsRaiz r, string carpeta, out string dd, out int fuera, out string err)
            {
                List<RocolaOsEntrada> l = RocolaOsArchivos.Lista(r, carpeta, out fuera, out err);
                string e1 = err; dd = carpeta;
                if (err != null && carpeta != r.Ruta) { dd = r.Ruta; l = RocolaOsArchivos.Lista(r, dd, out fuera, out err); }
                err = e1;
                return l;
            }
            private void AplicaCarga(string carpeta, string elegir, List<RocolaOsEntrada> l, int fuera0, string err)
            {
                if (err != null) { estado = err; estadoBien = false; }
                fuera = fuera0;
                dir = carpeta;
                if (EsDatos) unicaArDirDatos = carpeta;
                l.RemoveAll(x => x.Subir);   // (el «..» ya no es un renglon: es el boton ▲)
                int e = -1;
                if (elegir != null) for (int i = 0; i < l.Count; i++) if (l[i].Nombre == elegir) e = i;
                if (e < 0 && l.Count > 0) e = 0;
                arc.TituloFecha = "Fecha"; arc.Vacia = "(vacía)";
                arc.Vista = Vista; arc.Marcas = EsUsb ? marcas : null;
                arc.Pon(l, e);
                mig.Pon(Migas());
            }
            private List<string> Migas()
            {
                List<string> p = new List<string>();
                RocolaOsLugarNombre(p);
                if (!EsPapelera && raiz != null && dir != null && dir.Length > raiz.Ruta.Length)
                    foreach (string s in dir.Substring(raiz.Ruta.Length).Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries)) p.Add(s);
                return p;
            }
            private void RocolaOsLugarNombre(List<string> p) { int i = IndiceLugar(lugarId); p.Add(i >= 0 ? lugares[i].Nombre : raiz != null ? raiz.Nombre : "?"); }
            private void VaANivel(int n)
            {
                if (raiz == null || EsPapelera || ocupado) return;
                string[] ps = (dir.Length > raiz.Ruta.Length ? dir.Substring(raiz.Ruta.Length) : "").Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
                string d = raiz.Ruta; for (int i = 0; i < n && i < ps.Length; i++) d = Path.Combine(d, ps[i]);
                if (d == dir) return;
                historia.Add(new[] { lugarId, dir }); estado = null; marcas.Clear();
                Carga(d, n < ps.Length ? ps[n] : null); Actualiza();
            }
            private void Atras()
            {
                if (ocupado || historia.Count == 0) return;
                string[] h = historia[historia.Count - 1]; historia.RemoveAt(historia.Count - 1);
                RocolaOsRaiz r = RaizDe(h[0]);
                if (r == null) return;
                estado = null; marcas.Clear();
                bool otro = h[0] != lugarId; lugarId = h[0]; raiz = r; lug.PonSel(IndiceLugar(lugarId));
                if (EsPapelera) { dir = r.Ruta; CargaPapelera(); } else Carga(Directory.Exists(h[1]) ? h[1] : r.Ruta, null);
                Actualiza(); arc.Focus();
            }
            private void Sube()
            {
                if (raiz == null || ocupado || EsPapelera || dir == null || dir.TrimEnd('/') == raiz.Ruta.TrimEnd('/')) return;
                string antes = Path.GetFileName(dir.TrimEnd('/'));
                historia.Add(new[] { lugarId, dir }); estado = null; marcas.Clear();
                Carga(Path.GetDirectoryName(dir.TrimEnd('/')), antes); Actualiza();
                arc.Focus();
            }
            private bool PuedeSubir { get { return va && !ocupado && raiz != null && !EsPapelera && dir != null && dir.TrimEnd('/') != raiz.Ruta.TrimEnd('/'); } }
            // Escape / REGRESAR: sube una carpeta; en la raiz, vuelve a los lugares
            private bool Escape()
            {
                if (ocupado) return true;
                if (PuedeSubir) { Sube(); return true; }
                lug.Focus(); return true;
            }
            private void PonVista(int v)
            {
                if (Vista == v) return;
                RocolaOs.PonAjuste("archivos_vista", v.ToString());
                arc.Vista = v; arc.Pon(arc.Items, arc.Elegida); Actualiza(); arc.Focus();
            }
            private bool Tenue(RocolaOsEntrada e) { return EsUsb && !e.Carpeta && RocolaOsMusicaUsb.Tipo(e.Nombre) == 0; }

            // LA PAPELERA (en un hilo: puede tener cosas grandes)
            private void CargaPapelera()
            {
                List<RocolaOsTirado> l = null;
                EnHilo("papelera-lista", delegate { l = RocolaOsPapelera.Lista(); RocolaOsPapeleraMusica.Junta(l); return null; }, delegate (string r)
                {
                    tirados = l ?? new List<RocolaOsTirado>();
                    List<RocolaOsEntrada> en = new List<RocolaOsEntrada>();
                    foreach (RocolaOsTirado t in tirados)
                        en.Add(new RocolaOsEntrada { Nombre = t.Nombre, Ruta = t.Cosa, Carpeta = t.Carpeta, Llave = t.Llave, Tamano = t.Bytes, Fecha = DateTimeOffset.FromUnixTimeMilliseconds(t.Cuando).LocalDateTime, Tirado = t });
                    int i = Math.Max(0, arc.Elegida);
                    arc.TituloFecha = "Se tiró el"; arc.Vacia = "La papelera está vacía.";
                    arc.Vista = Vista; arc.Marcas = null;
                    arc.Pon(en, en.Count > 0 ? Math.Min(i, en.Count - 1) : -1);
                    dir = raiz.Ruta; fuera = 0; papeleraN = tirados.Count; papeleraBytes = 0; foreach (RocolaOsTirado t in tirados) papeleraBytes += t.Bytes;
                    mig.Pon(Migas()); MiraLugares(true); Actualiza();
                });
            }
            private void CuentaPapelera()
            {
                if (!va) return;
                int n = -1;
                RocolaOs.Hilo("archivos-papelera-cuenta", delegate
                {
                    try { List<RocolaOsTirado> lt = RocolaOsPapelera.Lista(); RocolaOsPapeleraMusica.Junta(lt); n = lt.Count; } catch { }   // (la 55, X9: con lo de la musica)
                    RocolaOs.Encarga("archivos-papelera-n", delegate { if (!Vivo) return; if (n >= 0) papeleraN = n; MiraLugares(true); });
                });
            }

            // LO QUE TARDA (la papelera, copiar): en un hilo, nunca en el de la pantalla; al acabar, un encargo a la pantalla
            private void EnHilo(string nombre, Func<string> trabajo, Action<string> alAcabar)
            {
                ocupado = true; estado = null;
                RocolaOs.Hilo("archivos-" + nombre, delegate
                {
                    string r;
                    try { r = trabajo(); } catch (Exception ex) { r = "No se pudo: " + ex.Message; RocolaOs.Falla(RocolaOsArchivos.Nombre, nombre, ex); }
                    if (!RocolaOs.Encarga("archivos-hecho", delegate { ocupado = false; if (!Vivo) return; alAcabar(r); }))
                        ocupado = false;
                });
            }
            private void Dice(string s, bool bien) { estado = s; estadoBien = bien; Actualiza(); }

            // ================================================================== CADA 0,5 s
            internal void Latido()
            {
                if (!Vivo) return;
                if (++vueltas % 4 == 0) { try { RefrescaFondo(false); MiraLugares(false); } catch (Exception ex) { RocolaOs.Falla(RocolaOsArchivos.Nombre, "mirar los lugares", ex); } }
                MiraCopiaAcabada();
                MiraSitio();
                Actualiza();
            }

            // ================================================================== LO QUE DICEN LOS BOTONES Y LA LINEA DE ESTADO
            private RocolaOsEntrada Sel { get { return arc != null ? arc.LaElegida : null; } }
            private bool Libre { get { return va && !ocupado; } }
            private string MotivoMusica()
            {
                return motivoMusica;   // (lo deja al dia RefrescaFondo, en un hilo)
            }
            private List<string> Marcadas() { List<string> l = new List<string>(); foreach (string m in marcas) l.Add(m); l.Sort(StringComparer.OrdinalIgnoreCase); return l; }
            // lo que se copiaria a la musica: lo marcado; si no, lo elegido; si no, la carpeta en la que se esta (null: nada)
            private bool PuedeCopiarMusica()
            {
                if (!Libre || !EsUsb || HayCopia || MotivoMusica() != null || sitioMotivo != null && sitioClave == ClaveSel()) return false;
                RocolaOsEntrada e = Sel;
                if (marcas.Count > 0) return true;
                if (e != null) return !e.Enlace;
                return raiz != null && dir != raiz.Ruta;
            }
            private string ClaveSel() { RocolaOsEntrada e = Sel; return marcas.Count > 0 ? "m" + string.Join("|", Marcadas()) : e != null ? e.Ruta : dir; }
            private bool PuedeCopiarDatos() { RocolaOsEntrada e = Sel; return Libre && EsUsb && e != null && !e.Carpeta && !e.Enlace; }
            private bool PuedeAbrir()
            {
                RocolaOsEntrada e = Sel; if (!Libre || e == null) return false;
                if (EsPapelera) return !e.Carpeta && e.Tirado != null && e.Tirado.Musica == null;   // (la 55, X9: una cancion no se abre como texto)
                if (EsMusica) return e.Carpeta;
                return true;
            }
            private bool PuedeRenombrar() { RocolaOsEntrada e = Sel; return Libre && EsDatos && raiz.Escribe && e != null; }
            private bool PuedeBorrar() { RocolaOsEntrada e = Sel; return Libre && e != null && (EsPapelera ? e.Tirado != null && e.Tirado.Musica == null : EsDatos && raiz.Escribe); }   // (la 55, X9: lo de la musica no se borra a mano)
            private bool PuedeNuevo() { return Libre && EsDatos; }
            private bool PuedeVaciar() { return Libre && EsPapelera && tirados.Exists(x => x.Musica == null); }
            private bool PuedeDevolver() { RocolaOsEntrada e = Sel; return Libre && EsPapelera && e != null && e.Tirado != null; }
            private string TextoAbrir() { RocolaOsEntrada e = Sel; return EsPapelera ? "Ver" : e != null && e.Llave ? "Ver (tapada)" : "Abrir"; }

            private List<GAccion> Acciones()
            {
                List<GAccion> l = new List<GAccion>();
                if (!va) return l;
                if (EsPapelera)
                {
                    l.Add(new GAccion { Texto = "Ver", Ico = GIco.Ver, Puede = PuedeAbrir(), Haz = Abre });
                    l.Add(new GAccion { Texto = "Devolver a su sitio", Ico = GIco.Devolver, Puede = PuedeDevolver(), Haz = Devuelve });
                    l.Add(new GAccion { Texto = "Borrar ya", Ico = GIco.Borrar, Estilo = 3, Puede = PuedeBorrar(), Haz = Borra, Peligro = true });
                    l.Add(new GAccion { Texto = "Vaciar la papelera", Ico = GIco.Papelera, Estilo = 3, Puede = PuedeVaciar(), Haz = Vacia, Peligro = true });
                }
                else if (EsUsb)
                {
                    if (HayCopia)
                    {
                        l.Add(new GAccion { Texto = "Copiar a la música de la rocola", Ico = GIco.Copiar, Estilo = 1, Puede = false });
                        l.Add(new GAccion { Texto = "Cancelar la copia", Ico = GIco.Cancelar, Estilo = 2, Puede = !RocolaOsMusicaCopia.Actual.Cancela, Haz = CancelaMusica });
                        l.Add(new GAccion { Texto = "La música sigue sonando.", Estilo = 5 });
                    }
                    else
                    {
                        l.Add(new GAccion { Texto = "Copiar a la música de la rocola", Ico = GIco.Copiar, Estilo = 1, Puede = PuedeCopiarMusica(), Haz = CopiaMusica });
                        if (Vista == 1)
                        {
                            l.Add(new GAccion { Texto = "Marcar todo", Ico = GIco.Marcar, Puede = Libre && arc.Items.Exists(x => !x.Carpeta && RocolaOsMusicaUsb.Tipo(x.Nombre) == 1), Haz = MarcaTodo });
                            l.Add(new GAccion { Texto = "Quitar marcas", Ico = GIco.Desmarcar, Puede = Libre && marcas.Count > 0, Haz = QuitaMarcas });
                            l.Add(new GAccion { Texto = "Copiar a los datos", Ico = GIco.Copiar, Puede = PuedeCopiarDatos(), Haz = CopiaDatos });
                        }
                        else
                        {
                            l.Add(new GAccion { Texto = "Copiar a los datos", Ico = GIco.Copiar, Puede = PuedeCopiarDatos(), Haz = CopiaDatos });
                            l.Add(new GAccion { Texto = TextoAbrir(), Ico = GIco.Abrir, Puede = PuedeAbrir(), Haz = Abre });
                        }
                    }
                }
                else if (EsMusica) l.Add(new GAccion { Texto = "Abrir", Ico = GIco.Abrir, Puede = PuedeAbrir(), Haz = Abre });
                else
                {
                    l.Add(new GAccion { Texto = TextoAbrir(), Ico = GIco.Abrir, Puede = PuedeAbrir(), Haz = Abre });
                    l.Add(new GAccion { Texto = "Renombrar", Ico = GIco.Renombrar, Puede = PuedeRenombrar(), Haz = Renombra });
                    l.Add(new GAccion { Texto = "A la papelera", Ico = GIco.Papelera, Estilo = 3, Puede = PuedeBorrar(), Haz = Borra, Peligro = true });
                    l.Add(new GAccion { Texto = "Archivo nuevo", Ico = GIco.Nuevo, Puede = PuedeNuevo(), Haz = Nuevo });
                }
                return l;
            }
            // el menu del boton derecho (las mismas acciones; el menu de los datos lleva ademas «Archivo nuevo aquí» y la que solo es de la USB, en gris)
            private List<GMenuItem> Menu(RocolaOsEntrada e)
            {
                if (!va || ocupado) return null;
                List<GMenuItem> m = new List<GMenuItem>();
                Func<string, GIco, bool, Action, bool, GMenuItem> it = (t, i, p, a, pe) => new GMenuItem { Texto = t, Ico = i, Habilitado = p, Accion = a, Peligro = pe };
                if (EsPapelera)
                {
                    if (e != null) { m.Add(it("Ver", GIco.Ver, PuedeAbrir(), Abre, false)); m.Add(it("Devolver a su sitio", GIco.Devolver, PuedeDevolver(), Devuelve, false)); m.Add(it("Borrar ya", GIco.Borrar, PuedeBorrar(), Borra, true)); m.Add(GMenuItem.Linea()); }
                    m.Add(it("Vaciar la papelera", GIco.Papelera, PuedeVaciar(), Vacia, true));
                }
                else if (EsUsb)
                {
                    if (e != null) m.Add(it(TextoAbrir(), GIco.Abrir, PuedeAbrir(), Abre, false));
                    m.Add(it("Copiar a la música de la rocola", GIco.Copiar, PuedeCopiarMusica(), CopiaMusica, false));
                    m.Add(it("Copiar a los datos", GIco.Copiar, PuedeCopiarDatos(), CopiaDatos, false));
                    if (Vista == 1 && e != null && !e.Carpeta && RocolaOsMusicaUsb.Tipo(e.Nombre) != 0) { m.Add(GMenuItem.Linea()); m.Add(it(marcas.Contains(e.Ruta) ? "Quitar la marca" : "Marcar", marcas.Contains(e.Ruta) ? GIco.Desmarcar : GIco.Marcar, Libre, delegate { Marca(e); }, false)); }
                }
                else if (EsMusica) { if (e != null) m.Add(it("Abrir", GIco.Abrir, PuedeAbrir(), Abre, false)); }
                else
                {
                    if (e != null)
                    {
                        m.Add(it(TextoAbrir(), GIco.Abrir, PuedeAbrir(), Abre, false)); m.Add(it("Renombrar", GIco.Renombrar, PuedeRenombrar(), Renombra, false)); m.Add(it("Mandar a la papelera", GIco.Papelera, PuedeBorrar(), Borra, true));
                        m.Add(GMenuItem.Linea());
                    }
                    m.Add(it("Archivo nuevo aquí", GIco.Nuevo, PuedeNuevo(), Nuevo, false));
                    m.Add(GMenuItem.Linea());
                    m.Add(it("Copiar a la música (solo en la USB)", GIco.Copiar, false, null, false));
                }
                return m.Count > 0 ? m : null;
            }

            // se repinta solo lo que cambio
            private void Actualiza()
            {
                if (!Vivo) return;
                bool c = HayCopia && va;
                if (c != copiandoVisto && colocado) Coloca(px, py, pw);
                // los botones
                List<GAccion> ac = Acciones();
                string firma = c + "|" + Vista;
                foreach (GAccion a in ac) firma += "|" + a.Texto + a.Puede + a.Estilo;
                if (firma != firmaBotones)
                {
                    firmaBotones = firma;
                    for (int i = 0; i < bs.Length; i++)
                    {
                        GBoton b = bs[i];
                        if (i >= ac.Count) { b.Visible(false); continue; }
                        GAccion a = ac[i];
                        b.Pon(a.Texto, a.Ico, a.Estilo, a.Estilo == 5 ? "UnicaNota" : "Unica:" + a.Texto);
                        b.Enabled = a.Puede || a.Estilo == 5; b.Visible(true);
                        Action haz = a.Haz; b.ClickHaz = haz;
                    }
                    if (colocado) ColocaBotones(c ? 485 : 523);
                }
                // las vistas
                int v = Vista;
                bIconos.Pon("", GIco.Cuadricula, v == 0 ? 4 : 0, null); bLista.Pon("", GIco.Lista, v == 1 ? 4 : 0, null);
                bAtras.Enabled = va && historia.Count > 0 && !ocupado; bSube.Enabled = PuedeSubir;
                if (arc.Vista != v && !EsPapelera || arc.Vista != v) { arc.Vista = v; arc.Repinta(); }
                // la linea de estado o el progreso
                RocolaOsMusicaCopia cm = RocolaOsMusicaCopia.Actual;
                if (c && cm != null) { Progreso(cm); }
                else Linea();
            }
            private void Progreso(RocolaOsMusicaCopia cm)
            {
                string t = cm.TextoProgreso(), nombre = "";
                int k = t.IndexOf('\n'); if (k >= 0) { nombre = t.Substring(k + 1); t = t.Substring(0, k); }
                string titulo = t, detalle = "";
                int s = t.IndexOf(" · ", StringComparison.Ordinal);
                if (s > 0) { titulo = t.Substring(0, s); detalle = t.Substring(s + 3); }
                if (nombre.Length > 0) detalle += (detalle.Length > 0 ? " · " : "") + nombre;
                est.PonProgreso(titulo, detalle, cm.Fraccion, unicaArAzul);
            }
            private void Linea()
            {
                string suj = "", resto = ""; Color punto = GDib.Tenue, cr = GDib.Tenue;
                RocolaOsEntrada e = Sel;
                if (!va) { suj = ""; resto = RocolaOs.Activo ? "Necesita la función «archivos» (archivos=1 en rocola_os.txt)." : UnicaFila.SinRocolaOs; punto = GDib.Ambar; cr = GDib.Ambar; }
                else if (ocupado) { resto = leyendo ? "Leyendo…" : "Un momento..."; }
                else if (estado != null) { resto = estado; punto = estadoBien ? GDib.Verde : GDib.Ambar; cr = estadoBien ? GDib.Normal : GDib.Ambar; }
                else if (EsUsb && !HayCopia && MotivoMusica() != null) { resto = MotivoMusica(); punto = GDib.Ambar; cr = GDib.Ambar; }
                else if (EsUsb && sitioMotivo != null && sitioClave == ClaveSel()) { resto = sitioMotivo; punto = GDib.Ambar; cr = GDib.Ambar; }
                else if (EsPapelera) { Papelera(e, out suj, out resto); }
                else if (EsUsb)
                {
                    if (marcas.Count > 0)
                    {
                        long b = 0; foreach (RocolaOsEntrada x in arc.Items) if (marcas.Contains(x.Ruta)) b += x.Tamano;
                        suj = RocolaOsMusicaUsb.Texto(marcas.Count, "canción marcada", "canciones marcadas"); resto = RocolaOsArchivos.Medida(b) + " · PONER marca o quita la marca"; punto = GDib.Verde;
                    }
                    else if (e != null) { suj = e.Nombre; resto = Describe(e) + (Vista == 1 && !e.Carpeta && RocolaOsMusicaUsb.Tipo(e.Nombre) != 0 ? " · PONER marca o quita la marca" : ""); }
                    else resto = raiz != null && dir != raiz.Ruta ? "Esta carpeta se puede copiar entera." : "Elige una carpeta o marca canciones, y «Copiar a la música de la rocola».";
                    if (e == null || marcas.Count == 0) { long lb = LibreDe(raiz.Ruta); if (lb >= 0 && e == null) resto += "  ·  En la memoria quedan " + RocolaOsArchivos.Medida(lb); }
                }
                else if (EsMusica)
                {
                    suj = "Música de la rocola"; resto = "Solo para mirar: aquí no se renombra, no se borra y no se edita nada. Para agregar, copia desde una memoria USB.";
                    if (e != null) { suj = e.Nombre; resto = Describe(e) + " · solo para mirar"; }
                }
                else
                {
                    if (e != null) { suj = e.Nombre; resto = Describe(e) + (e.Llave ? " · es una llave: se ve tapada y se guarda 0600" : ""); }
                    else resto = "Aquí están los ajustes y las llaves de la rocola.";
                    long lb = LibreDe(datos.Ruta);
                    if (lb >= 0) resto += "  ·  En los datos quedan " + RocolaOsArchivos.Medida(lb);
                }
                if (fuera > 0 && !EsPapelera && estado == null && va) resto += " " + fuera + (fuera == 1 ? " enlace sale" : " enlaces salen") + " de la carpeta: no se muestra" + (fuera == 1 ? "." : "n.");
                est.Pon(punto, suj, resto, cr);
            }
            private static string Fecha(long ms) { return DateTimeOffset.FromUnixTimeMilliseconds(ms).LocalDateTime.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture); }
            private static string Describe(RocolaOsEntrada e) { return e.Carpeta ? "Carpeta" : RocolaOsArchivos.Medida(e.Tamano) + " · " + e.Fecha.ToString("dd-MM-yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture); }
            private void Papelera(RocolaOsEntrada e, out string suj, out string resto)
            {
                long tope = RocolaOsPapelera.TopeBytes; suj = ""; resto = "";
                if (e != null && e.Tirado != null)
                {
                    RocolaOsTirado t = e.Tirado;
                    suj = "«" + t.Nombre + "»";
                    resto = "vino de " + t.DeNombre + "/" + t.Ruta + " · se tiró el " + Fecha(t.Cuando) + ". Se borra sola el " + Fecha(t.Cuando + RocolaOsPapelera.Dias * RocolaOsPapelera.DiaMs).Substring(0, 10) + (t.Llave ? ". Es una llave: se ve tapada." : ".");
                }
                else if (tirados.Count == 0) resto = "Vacía. Lo borrado se queda aquí " + RocolaOsPapelera.Dias + " días (o hasta el tope de " + RocolaOsArchivos.Medida(tope) + "; lo más viejo, primero).";
                else { suj = tirados.Count + (tirados.Count == 1 ? " cosa" : " cosas"); resto = RocolaOsArchivos.Medida(papeleraBytes) + " de " + RocolaOsArchivos.Medida(tope) + " · se vacía sola a los " + RocolaOsPapelera.Dias + " días. «Devolver a su sitio» lo pone donde estaba, sin pisar nada."; }
            }

            // lo que se vera en la prueba: el texto de la linea de estado (o del progreso) y el de cada boton
            internal string TextoEstado { get { return est != null ? est.Texto : ""; } }

            // ================================================================== LAS ACCIONES (las de siempre)
            private void Abre()
            {
                RocolaOsEntrada e = Sel;
                if (e == null || !va || ocupado) return;
                if (EsPapelera)
                {
                    if (e.Carpeta || e.Tirado == null) return;
                    string rp = F.RocolaOsAbreTexto(X, raiz, e.Ruta, false, e.Tirado.Llave);   // (en la papelera solo se ve; las llaves, siempre tapadas)
                    if (rp != null) Dice(rp, false);
                    arc.Focus(); return;
                }
                if (raiz == null) return;
                if (e.Carpeta) { historia.Add(new[] { lugarId, dir }); estado = null; marcas.Clear(); Carga(e.Ruta, null); Actualiza(); return; }
                if (EsMusica) return;
                if (EsUsb && Vista == 1 && RocolaOsMusicaUsb.Tipo(e.Nombre) != 0) { Marca(e); return; }   // (en la lista de una USB, PONER marca la cancion)
                string r = F.RocolaOsAbreTexto(X, raiz, e.Ruta, false, false);
                if (r != null) Dice(r, r.StartsWith("Guardado", StringComparison.Ordinal));
                Carga(dir, e.Nombre); Actualiza();
                arc.Focus();
            }
            private void Marca(RocolaOsEntrada e)
            {
                if (e == null || !EsUsb || e.Carpeta || RocolaOsMusicaUsb.Tipo(e.Nombre) == 0 || HayCopia) return;
                if (!marcas.Remove(e.Ruta)) marcas.Add(e.Ruta);
                estado = null; arc.Repinta(); Actualiza();
            }
            private void MarcaTodo()
            {
                foreach (RocolaOsEntrada e in arc.Items) if (!e.Carpeta && RocolaOsMusicaUsb.Tipo(e.Nombre) == 1) marcas.Add(e.Ruta);
                estado = null; arc.Repinta(); Actualiza(); arc.Focus();
            }
            private void QuitaMarcas() { marcas.Clear(); estado = null; arc.Repinta(); Actualiza(); arc.Focus(); }

            // COPIAR A LOS DATOS (de una USB; en un hilo: puede ser grande). Si ya hay uno, pregunta; el de antes va a la papelera
            private void CopiaDatos()
            {
                RocolaOsEntrada e = Sel;
                if (e == null || e.Carpeta || ocupado || raiz == null || !EsUsb) return;
                RocolaOsRaiz origen = raiz;
                string dDest = unicaArDirDatos ?? datos.Ruta, nom = e.Nombre, ruta = e.Ruta;
                string destino = Path.Combine(dDest, RocolaOsArchivos.NombreAlCopiar(nom));
                bool reemplaza = false;
                if (File.Exists(destino) || Directory.Exists(destino) || RocolaOsArchivos.EsEnlace(destino))
                {
                    if (!File.Exists(destino) || RocolaOsArchivos.EsEnlace(destino) || Directory.Exists(destino)) { Dice(Directory.Exists(destino) ? "En los datos hay una carpeta con ese nombre." : "En los datos hay un enlace con ese nombre: no se escribe.", false); arc.Focus(); return; }
                    if (!F.RocolaOsConfirma(X, "¿Reemplazar?", "En los datos ya hay un «" + Path.GetFileName(destino) + "».\nSe cambia por el de la memoria USB (el de antes va a la papelera).", "Sí, reemplazar")) { arc.Focus(); return; }
                    reemplaza = true;
                }
                string dest = null; bool aPapelera = false;
                EnHilo("copia", delegate
                {
                    RocolaOsTirado t = null;
                    if (reemplaza && File.Exists(destino) && !RocolaOsArchivos.EsEnlace(destino))
                    {
                        string rp = RocolaOsPapelera.Manda(datos, destino, out t);
                        if (rp != null) return "El de antes no se pudo mandar a la papelera: " + rp;
                        aPapelera = true;
                    }
                    string r = RocolaOsArchivos.Copia(origen, ruta, datos, dDest, false, out dest);
                    RocolaOs.ArchivoDeLosDatosTocado(dest); if (reemplaza) RocolaOs.ArchivoDeLosDatosTocado(destino);
                    if (r != null)
                    {
                        if (t != null) { string rq; bool ro; RocolaOsPapelera.Devuelve(t, out rq, out ro); aPapelera = false; }
                        return r;
                    }
                    if (aPapelera) { int v, p; RocolaOsPapelera.Purga(RocolaOsPapelera.AhoraMs, RocolaOsPapelera.TopeBytes, out v, out p); }
                    return r;
                }, delegate (string r)
                {
                    if (r == null)
                    {
                        string n = Path.GetFileName(dest);
                        bool llave = RocolaOsArchivos.EsLlave(dest, datos.Ruta);
                        RocolaOs.Apunta(RocolaOsArchivos.Nombre, "copiado de la USB a los datos: " + n + (llave ? " (llave, 0600)" : "") + (aPapelera ? " (el de antes, a la papelera)" : ""));
                        Dice("Copiado a " + dest + (n != nom ? " (como " + n + ")" : "") + (llave ? ": es una llave, queda con permisos 0600." : ".") + (aPapelera ? " El de antes está en la papelera." : ""), true);
                    }
                    else Dice(r == "YA_HAY" ? "En los datos ya hay uno con ese nombre." : r, false);
                    arc.Focus();
                });
            }

            // ---------------------------------------------------------------- AGREGAR MUSICA: de la memoria USB a la musica de la rocola
            private void CancelaMusica()
            {
                RocolaOsMusicaCopia c = RocolaOsMusicaCopia.Actual;
                if (c != null && c.Corriendo) { c.Cancela = true; RocolaOs.Apunta(RocolaOsArchivos.Nombre, "copia de musica: se pidio cancelar"); }
                Actualiza();
            }
            // lo que dice una copia que acabo (una vez)
            private void MiraCopiaAcabada()
            {
                RocolaOsMusicaCopia c = RocolaOsMusicaCopia.Actual;
                if (!va || c == null || !c.Termino || c.SeVio) return;
                c.SeVio = true;
                bool algo = c.Copiadas + c.OtrosCopiados > 0;
                bool bien = c.Fallos.Count == 0 && c.Parada == null && !c.Cancelada;
                marcas.Clear(); arc.Repinta();
                Dice(c.Resumen + (algo ? (RocolaOsMusicaCopia.PorEscanear ? " Entran a la pared al cerrar la ventana." : " Ya están en la pared.") : ""), bien);
                if (lugarId == "musica") Carga(dir, null);
            }
            // el plan de lo elegido, mirado en un hilo (sin preguntar): si falta sitio, el boton se pone en gris con la razon
            private void MiraSitio()
            {
                if (!va || !EsUsb || HayCopia || sitioOcupado || ocupado || MotivoMusica() != null) return;
                string clave = ClaveSel(); if (clave == sitioClave) return;
                // (revision 51, D6) con la eleccion en movimiento (flechas) no se arma el plan de cada paso: se espera ~300 ms con la eleccion quieta
                long ahora = Environment.TickCount64;
                if (clave != sitioPend) { sitioPend = clave; sitioQuietoMs = ahora; return; }
                if (ahora - sitioQuietoMs < 300) return;
                sitioClave = clave; sitioMotivo = null;
                string destino; if (F.RocolaOsMusicaDestino(out destino) != null) return;
                RocolaOsRaiz origen = raiz; RocolaOsEntrada e = Sel; List<string> ms = marcas.Count > 0 ? Marcadas() : null; string d0 = dir;
                if (ms == null && e == null && (raiz == null || d0 == raiz.Ruta)) return;
                bool carp = e == null || e.Carpeta; string ruta = e != null ? e.Ruta : d0;
                sitioOcupado = true; string motivo = null;
                RocolaOs.Hilo("archivos-musica-sitio", delegate
                {
                    try
                    {
                        string error;
                        RocolaOsMusicaPlan p = ms != null ? RocolaOsMusicaUsb.ArmaPlanMarcadas(origen, ms, destino, out error) : RocolaOsMusicaUsb.ArmaPlan(origen, ruta, carp, destino, out error);
                        if (p != null)
                        {
                            RocolaOsMusicaUsb.Contra(p);
                            long libre = RocolaOsMusicaUsb.Libre(p.Raiz), falta = p.BytesPorCopiar + RocolaOsMusicaUsb.Margen;
                            if (p.CancionesPorCopiar + p.OtrosPorCopiar > 0 && libre >= 0 && libre < falta) motivo = TextoSinSitio(falta, libre);
                        }
                    }
                    catch { }
                    RocolaOs.Encarga("archivos-sitio", delegate { sitioOcupado = false; if (!Vivo) return; if (sitioClave == clave) { sitioMotivo = motivo; Actualiza(); } });
                });
            }
            private static string TextoSinSitio(long falta, long libre)
            { return "No hay sitio: hacen falta " + RocolaOsArchivos.Medida(falta) + " libres (lo que pesa más 1 GB de margen) y hay " + RocolaOsArchivos.Medida(libre) + " en el disco de la música."; }

            // «Copiar a la música de la rocola»: lo marcado, o la carpeta o la cancion elegida (se mira en un hilo), se PREGUNTA diciendo cuanto es y a donde,
            // y se copia en otro hilo
            private void CopiaMusica()
            {
                RocolaOsEntrada e = Sel;
                if (ocupado || raiz == null || HayCopia || !EsUsb) return;
                string destino; string motivo = F.RocolaOsMusicaDestino(out destino);
                if (motivo != null) { Dice(motivo, false); arc.Focus(); return; }
                RocolaOsRaiz origen = raiz; List<string> ms = marcas.Count > 0 ? Marcadas() : null;
                bool esCarpeta = e == null || e.Carpeta; string ruta = e != null ? e.Ruta : dir;
                if (ms == null && e == null && dir == raiz.Ruta) return;
                RocolaOsMusicaPlan plan = null; string error = null;
                EnHilo("musica-plan", delegate
                {
                    plan = ms != null ? RocolaOsMusicaUsb.ArmaPlanMarcadas(origen, ms, destino, out error) : RocolaOsMusicaUsb.ArmaPlan(origen, ruta, esCarpeta, destino, out error);
                    if (plan != null) RocolaOsMusicaUsb.Contra(plan);
                    return error;
                }, delegate (string r)
                {
                    if (r != null || plan == null) { Dice(r ?? "No se pudo mirar eso.", false); arc.Focus(); return; }
                    if (plan.Items.Count == 0) { Dice("Ahí no hay música que copiar: solo se copian canciones (.mp3 y .wav), carátulas y letras (.lrc).", false); arc.Focus(); return; }
                    if (plan.CancionesPorCopiar + plan.OtrosPorCopiar == 0) { Dice("Todo eso ya está en la música de la rocola (" + RocolaOsMusicaUsb.Texto(plan.YaEstan, "canción", "canciones") + ").", true); arc.Focus(); return; }
                    long libre = RocolaOsMusicaUsb.Libre(plan.Raiz), falta = plan.BytesPorCopiar + RocolaOsMusicaUsb.Margen;
                    if (libre >= 0 && libre < falta) { Dice(TextoSinSitio(falta, libre), false); arc.Focus(); return; }
                    string q = (plan.CancionesPorCopiar > 0 ? RocolaOsMusicaUsb.Texto(plan.CancionesPorCopiar, "canción", "canciones") : "Solo carátulas y letras") + ", " + RocolaOsArchivos.Medida(plan.BytesPorCopiar)
                        + ", a Música de la rocola → «" + plan.Nombre + "»."
                        + (plan.YaEstan > 0 ? "\nYa están " + RocolaOsMusicaUsb.Texto(plan.YaEstan, "canción", "canciones") + ": se saltan." : "")
                        + (plan.CancionesPorCopiar > 0 && plan.OtrosPorCopiar > 0 ? "\nMás " + RocolaOsMusicaUsb.Texto(plan.OtrosPorCopiar, "carátula o letra", "carátulas y letras") + "." : "");
                    if (!F.RocolaOsConfirma(X, "¿Copiar a la música de la rocola?", q, "Sí, copiar", true)) { arc.Focus(); return; }
                    if (HayCopia) return;
                    RocolaOs.Apunta(RocolaOsArchivos.Nombre, "copia de musica a «" + plan.Nombre + "»: " + plan.CancionesPorCopiar + " canciones y " + plan.OtrosPorCopiar + " de caratulas o letras, " + RocolaOsArchivos.Medida(plan.BytesPorCopiar) + ", " + plan.YaEstan + " ya estaban");
                    estado = null;
                    new RocolaOsMusicaCopia(plan).Empieza();
                    Actualiza(); arc.Focus();
                });
            }

            // ---------------------------------------------------------------- los datos y la papelera
            private void Devuelve()
            {
                RocolaOsEntrada e = Sel;
                if (e == null || e.Tirado == null || ocupado) return;
                RocolaOsTirado t = e.Tirado;
                string queda = null; bool otra = false;
                EnHilo("papelera-devuelve", delegate { string rd = RocolaOsPapelera.Devuelve(t, out queda, out otra); RocolaOs.ArchivoDeLosDatosTocado(queda); return rd; }, delegate (string r)
                {
                    string gtxt; bool gb;
                    if (r == null)
                    {
                        string n = Path.GetFileName(queda);
                        RocolaOs.Apunta(RocolaOsArchivos.Nombre, "devuelto de la papelera: " + t.Nombre + (n != t.Nombre ? " (como " + n + ")" : ""));
                        gtxt = "Devuelto a " + queda + (n != t.Nombre ? " (ya había un «" + t.Nombre + "»: no se pisó)" : "") + (otra ? ". Su carpeta ya no estaba: quedó en la de " + t.DeNombre.ToLowerInvariant().Replace("datos de la rocola", "los datos") + "." : "."); gb = true;
                    }
                    else { gtxt = r; gb = false; }
                    CargaPapelera();
                    Dice(gtxt, gb);
                    arc.Focus();
                });
            }
            private void Renombra()
            {
                RocolaOsEntrada e = Sel;
                if (e == null || raiz == null || !raiz.Escribe || ocupado || !EsDatos) return;
                string nuevo = F.RocolaOsPideNombre(X, "Renombrar", "El nombre nuevo de «" + e.Nombre + "»:", e.Nombre, "Renombrar");
                if (nuevo != null && nuevo != e.Nombre)
                {
                    string r = RocolaOsArchivos.Renombra(raiz, e.Ruta, nuevo);
                    RocolaOs.ArchivoDeLosDatosTocado(e.Ruta); RocolaOs.ArchivoDeLosDatosTocado(Path.Combine(Path.GetDirectoryName(e.Ruta.TrimEnd('/')) ?? "", nuevo));
                    if (r == null) { RocolaOs.Apunta(RocolaOsArchivos.Nombre, "renombrado: " + e.Nombre + " -> " + nuevo); Carga(dir, nuevo); Dice("Renombrado a «" + nuevo + "».", true); }
                    else Dice(r, false);
                }
                arc.Focus();
            }
            private void Borra()
            {
                RocolaOsEntrada e = Sel;
                if (e == null || ocupado) return;
                if (EsPapelera)
                {
                    RocolaOsTirado t = e.Tirado;
                    if (t == null) return;
                    if (!F.RocolaOsConfirma(X, "¿Borrar para siempre?", "Se borra «" + t.Nombre + "» de la papelera.\nNo se puede deshacer.", "Sí, borrar")) { arc.Focus(); return; }
                    EnHilo("papelera-borra", delegate { return RocolaOsPapelera.BorraYa(t); }, delegate (string r)
                    {
                        if (r == null) RocolaOs.Apunta(RocolaOsArchivos.Nombre, "borrado de la papelera: " + t.Nombre);
                        string gtxt = r ?? "Borrado para siempre «" + t.Nombre + "».";
                        CargaPapelera(); Dice(gtxt, r == null);
                        arc.Focus();
                    });
                    return;
                }
                if (raiz == null || !raiz.Escribe || !EsDatos) return;
                long tope = RocolaOsPapelera.TopeBytes;
                long mide = e.Carpeta ? 0 : e.Tamano;
                bool grande = mide > tope;
                string q = grande
                    ? "«" + e.Nombre + "» mide " + RocolaOsArchivos.Medida(mide) + ": más que el tope de la papelera\n(" + RocolaOsArchivos.Medida(tope) + "), así que se borra para siempre. No se puede deshacer."
                    : "Se manda a la papelera " + (e.Carpeta ? "la carpeta (vacía)" : "el archivo") + " «" + e.Nombre + "».\nSe puede devolver durante " + RocolaOsPapelera.Dias + " días (Papelera, «Devolver a su sitio»).";
                if (!F.RocolaOsConfirma(X, grande ? "¿Borrar?" : "¿A la papelera?", q, grande ? "Sí, borrar" : "Sí, a la papelera")) { arc.Focus(); return; }
                RocolaOsRaiz rz = raiz; string ruta = e.Ruta, nom = e.Nombre;
                int antes = arc.Elegida;
                RocolaOsTirado tt = null; bool sola = false;
                EnHilo("papelera-manda", delegate
                {
                    string r = RocolaOsPapelera.Manda(rz, ruta, out tt);
                    RocolaOs.ArchivoDeLosDatosTocado(ruta);
                    if (r != null) return r;
                    int v, p; RocolaOsPapelera.Purga(RocolaOsPapelera.AhoraMs, tope, out v, out p);
                    sola = !Directory.Exists(tt.Dir);
                    if (v + p > 0) RocolaOs.Apunta(RocolaOsArchivos.Nombre, "la papelera se vacio sola (al tirar): " + v + " de mas de " + RocolaOsPapelera.Dias + " dias, " + p + " por el tope de " + (tope / 1048576) + " MB");
                    return null;
                }, delegate (string r)
                {
                    if (r == null)
                    {
                        RocolaOs.Apunta(RocolaOsArchivos.Nombre, (sola ? "borrado (mas que el tope de la papelera): " : "a la papelera: ") + nom);
                        Carga(dir, null); arc.Elegida = Math.Min(antes, arc.Items.Count - 1);
                        CuentaPapelera();
                        Dice(sola ? "Borrado «" + nom + "» (medía más que el tope de la papelera)." : "«" + nom + "» está en la papelera (se puede devolver).", true);
                    }
                    else Dice(r, false);
                    arc.Focus();
                });
            }
            // «Archivo nuevo» en los datos
            private void Nuevo()
            {
                if (ocupado || !EsDatos || raiz == null) return;
                string nn = F.RocolaOsPideNombre(X, "Archivo nuevo", "El nombre del archivo nuevo (por ejemplo rocola_genius.txt):", "", "Crear");
                if (nn != null)
                {
                    string ruta = Path.Combine(dir, nn);
                    if (File.Exists(ruta) || Directory.Exists(ruta) || RocolaOsArchivos.EsEnlace(ruta)) Dice("Ya hay algo que se llama «" + nn + "».", false);
                    else
                    {
                        string r = F.RocolaOsAbreTexto(X, raiz, ruta, true, false);
                        Carga(dir, nn);
                        if (r != null) Dice(r, r.StartsWith("Guardado", StringComparison.Ordinal)); else Actualiza();
                    }
                }
                arc.Focus();
            }
            // «Vaciar la papelera»
            private void Vacia()
            {
                List<RocolaOsTirado> deDatos = tirados.FindAll(x => x.Musica == null);   // (la 55, X9) lo de la musica no se vacia a mano: se va solo a los 30 dias
                if (ocupado || !EsPapelera || deDatos.Count == 0) return;
                long b = 0; foreach (RocolaOsTirado t in deDatos) b += t.Bytes;
                if (!F.RocolaOsConfirma(X, "¿Vaciar la papelera?", "Se borra todo lo de la papelera (" + deDatos.Count + (deDatos.Count == 1 ? " cosa, " : " cosas, ") + RocolaOsArchivos.Medida(b) + ").\nNo se puede deshacer.", "Sí, vaciar")) { arc.Focus(); return; }
                int n = 0; string err = null;
                EnHilo("papelera-vacia", delegate { n = RocolaOsPapelera.Vacia(out err); return err; }, delegate (string r)
                {
                    RocolaOs.Apunta(RocolaOsArchivos.Nombre, "papelera vaciada: " + n);
                    string gtxt = r ?? "Papelera vacía (" + n + (n == 1 ? " cosa borrada)." : " cosas borradas).");
                    CargaPapelera(); Dice(gtxt, r == null);
                    arc.Focus();
                });
            }
        }
    }
}
