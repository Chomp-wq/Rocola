// ROCOLA OS (ventana unica de ajustes): LA SECCION «ARCHIVOS» (la maqueta, S[7]; REDISENO_AJUSTES/PROPUESTA.md). Tres pestanas, una por apartado del gestor
// de Ctrl+F4 (RocolaOs.ArchivosHoja.cs): «Datos» (los datos de la rocola), «Memoria USB» (solo lectura; se copia a los datos) y «Papelera». Es EL MISMO
// gestor: la misma logica (RocolaOsArchivos y RocolaOsPapelera: las rutas que no salen de su raiz, los enlaces, las llaves que nunca se ensenan enteras
// y se guardan 0600, la papelera de 30 dias y su tope), la misma lista (RocolaOsListaArchivos), el mismo editor de texto chico y los mismos dialogos
// (RocolaOsAbreTexto, RocolaOsPideNombre y RocolaOsConfirma, que se llaman tal cual con el contexto de la ventana unica), con las mismas acciones y
// confirmaciones. Lo de la hoja vieja que era de DIBUJO (cinco botones arriba, la lista de 928 px, los botones sueltos) aqui son filas del marco:
// un texto de donde se esta, la lista como una pieza de 720 px de ancho, una fila de botones y el texto de lo que paso. Lo que hoy hace al editar
// rocola_os.txt o rocola_pantalla.txt (se relee al momento: ArchivoDeLosDatosTocado) lo siguen haciendo esas funciones.
// (La orquestacion de la hoja vieja -que boton hace que- esta repetida aqui, en UnicaArchivosCtl, porque aquella es una sola funcion cerrada sobre
// sus botones; la hoja vieja se borra en la etapa 3 y esta queda como la unica.)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.CompilerServices;
using Rocola.Nativo;

namespace Rocola
{
    public partial class Form1
    {
        private static readonly Color unicaArOro = Color.FromArgb(255, 196, 120), unicaArAzul = Color.FromArgb(150, 190, 255), unicaArRojo = Color.FromArgb(255, 150, 140);

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsUnicaRegistraArchivos()
        {
            UnicaRegistra(new UnicaSeccion
            {
                Id = "archivos", Nombre = "Archivos", Orden = 80, Color = unicaArOro,
                Subtitulo = "Solo lo de la rocola: sus datos, las memorias USB y la papelera.",
                Pestanas = new[] { "Datos", "Memoria USB", "Papelera" },
                Tarjetas = (f, u, p) => f.UnicaArchivosTarjetas(u, p),
                AlCerrar = f => f.UnicaArchivosAlCerrar(),
            });
        }

        private static string unicaArDirDatos;   // donde se estuvo por ultima vez en los datos (lo comparten las pestanas: «Copiar a los datos» copia ahi)
        private static int unicaArUsb;           // cual de las memorias USB se mira
        private static bool unicaArMontoUsb;     // se miraron las USB con la ventana abierta (hay que desmontar al cerrar)
        private void UnicaArchivosAlCerrar()
        {
            unicaArDirDatos = null; unicaArUsb = 0;
            if (unicaArMontoUsb) { unicaArMontoUsb = false; try { RocolaOsArchivos.Desmonta(); } catch { } }
        }

        private UnicaTarjeta[] UnicaArchivosTarjetas(UnicaCtx u, int pestana)
        {
            UnicaArchivosCtl c = new UnicaArchivosCtl(this, u, pestana);
            string[] titulos = { "DATOS DE LA ROCOLA", "MEMORIA USB", "PAPELERA" };
            Color[] colores = { unicaArOro, unicaArAzul, unicaArRojo };
            UnicaBoton[] botones;
            if (pestana == 0)
                botones = new[] {
                    UnicaFilas.Boton(() => c.TextoAbrir(), () => c.Abre(), () => !c.PuedeAbrir()), UnicaFilas.Boton("Subir", () => c.Sube(), () => !c.PuedeSubir()),
                    UnicaFilas.Boton("Renombrar", () => c.Renombra(), () => !c.PuedeRenombrar()), UnicaFilas.Boton("Borrar", () => c.Borra(), () => !c.PuedeBorrar()),
                    UnicaFilas.Boton("Archivo nuevo", () => c.Nuevo(), () => !c.PuedeNuevo()) };
            else if (pestana == 1)
                botones = new[] {
                    UnicaFilas.Boton(() => c.TextoAbrir(), () => c.Abre(), () => !c.PuedeAbrir()), UnicaFilas.Boton("Subir", () => c.Sube(), () => !c.PuedeSubir()),
                    UnicaFilas.Boton("Copiar a los datos", () => c.Copia(), () => !c.PuedeCopiar()), UnicaFilas.Boton("Otra memoria", () => c.OtraUsb(), () => !c.HayOtraUsb()) };
            else
                botones = new[] {
                    UnicaFilas.Boton("Ver", () => c.Abre(), () => !c.PuedeAbrir()), UnicaFilas.Boton("Devolver a su sitio", () => c.Devuelve(), () => !c.PuedeDevolver()),
                    UnicaFilas.Boton("Borrar ya", () => c.Borra(), () => !c.PuedeBorrar()), UnicaFilas.Boton("Vaciar la papelera", () => c.Nuevo(), () => !c.PuedeNuevo()) };
            return new[]
            {
                UnicaTarjeta.Nueva(titulos[pestana], colores[pestana], -1,
                    UnicaFilas.Texto(() => c.Donde()),
                    UnicaFilas.Pieza(UnicaArchivosCtl.AltoLista, ancho => c.CreaLista(ancho)),
                    UnicaFilas.Botones(botones),
                    UnicaFilas.Texto(() => c.TextoEstado(), () => c.LuzEstado())),
            };
        }

        // ================================================================== EL GESTOR DE UNA PESTANA
        private sealed class UnicaArchivosCtl
        {
            internal const int AltoLista = 336;
            private const int Datos = 0, Usb = 1, Papelera = 2;
            private readonly Form1 F; private readonly UnicaCtx U; private readonly int Ap;
            private readonly bool va;
            private RocolaOsListaArchivos lista;
            private Rocola.Nativo.Letra fLista, fChica;
            private RocolaOsRaiz datos, papelera, raiz;
            private string dir, estado, donde = "", libre = "";
            private bool estadoBien, ocupado, cerrada;
            private int fuera, vueltas;
            private List<RocolaOsTirado> tirados = new List<RocolaOsTirado>();

            internal UnicaArchivosCtl(Form1 f, UnicaCtx u, int ap) { F = f; U = u; Ap = ap; va = RocolaOs.Encendida(RocolaOsArchivos.Nombre); }

            private bool Vivo { get { return !cerrada && lista != null && !((IPieza)lista).Caja.IsDisposed; } }
            private RocolaOsVentanaCtx X { get { return UnicaVentanaCtx(U); } }

            // LA LISTA (la pieza; la arma la fila «Pieza» cuando se arma la pestana: antes no se toca el disco)
            internal UnicaPiezaViva CreaLista(int ancho)
            {
                datos = RocolaOsArchivos.Datos(); papelera = RocolaOsArchivos.Papelera();
                if (unicaArDirDatos == null || !RocolaOsArchivos.Dentro(datos.Ruta, unicaArDirDatos)) unicaArDirDatos = datos.Ruta;
                fLista = Rocola.Nativo.Letra.EnPuntos(FamiliaUi(), 10f); fChica = Rocola.Nativo.Letra.EnPuntos(FamiliaUi(), 8.5f, true);
                lista = new RocolaOsListaArchivos(); lista.Letra = fLista; lista.LetraChica = fChica;
                ((IPieza)lista).Caja.Name = "UnicaLista";   // (para las pruebas: ROCOLA_PULSA «toca:UnicaLista»; despues Inicio y las flechas eligen el renglon)
                ((IPieza)lista).Caja.Disposed += delegate { cerrada = true; try { fLista.Dispose(); fChica.Dispose(); } catch { } };
                lista.Elegido += delegate { estado = null; };
                lista.Abre += delegate { Abre(); };
                lista.Sube += delegate { Sube(); };
                if (Ap == Datos) { raiz = datos; Carga(unicaArDirDatos, null); }
                else if (Ap == Papelera) { raiz = papelera; Carga(null, null); }
                else { if (va) { RocolaOsArchivos.BuscaUsbs(); unicaArMontoUsb = true; } PideUsb(); }
                return new UnicaPiezaViva { Pieza = lista, Refresca = Latido };
            }

            // cada 0,5 s: las USB (cada 2 s, solo la pestana de las USB)
            private void Latido()
            {
                if (!va || !Vivo) return;
                if (Ap == Usb)
                {
                    if (++vueltas % 4 == 0) { RocolaOsArchivos.BuscaUsbs(); unicaArMontoUsb = true; }
                    PideUsb();
                }
            }
            private void PideUsb()
            {
                RocolaOsRaiz[] us = RocolaOsArchivos.Usbs;
                if (unicaArUsb >= us.Length) unicaArUsb = 0;
                RocolaOsRaiz nueva = us.Length > 0 ? us[unicaArUsb] : null;
                string antes = raiz != null ? raiz.Clave : null, ahora = nueva != null ? nueva.Clave : null;
                if (antes == ahora) return;
                if (ocupado) return;
                bool seFue = antes != null && ahora == null;
                raiz = nueva;
                if (raiz == null) { lista.Pon(new List<RocolaOsEntrada>(), -1); dir = null; donde = ""; estado = antes != null ? "La memoria USB ya no está." : null; estadoBien = false; return; }
                Carga(raiz.Ruta, null);
                if (seFue) estado = null;
            }
            internal bool HayOtraUsb() { return Ap == Usb && RocolaOsArchivos.Usbs.Length > 1; }
            internal void OtraUsb()
            {
                RocolaOsRaiz[] us = RocolaOsArchivos.Usbs;
                if (us.Length < 2 || ocupado) return;
                unicaArUsb = (unicaArUsb + 1) % us.Length;
                estado = null; PideUsb(); lista.Focus();
            }

            // CARGAR UNA CARPETA (o la papelera)
            private void Carga(string carpeta, string elegir)
            {
                if (Ap == Papelera) { CargaPapelera(); return; }
                if (raiz == null) return;
                lista.TituloFecha = "Fecha";
                string err;
                List<RocolaOsEntrada> l = RocolaOsArchivos.Lista(raiz, carpeta, out fuera, out err);
                if (err != null) { estado = err; estadoBien = false; if (carpeta != raiz.Ruta) { carpeta = raiz.Ruta; l = RocolaOsArchivos.Lista(raiz, carpeta, out fuera, out err); } }
                dir = carpeta;
                if (raiz.Tipo == RocolaOsArchivos.TDatos) unicaArDirDatos = carpeta;
                int e = 0;
                if (elegir != null) for (int i = 0; i < l.Count; i++) if (l[i].Nombre == elegir) e = i;
                if (elegir == null && l.Count > 0 && l[0].Subir && l.Count > 1) e = 1;
                lista.Pon(l, l.Count > 0 ? e : -1);
                string rel = dir.Length > raiz.Ruta.Length ? dir.Substring(raiz.Ruta.Length) : "";
                donde = raiz.Tipo == RocolaOsArchivos.TUsb ? raiz.Nombre + " (solo lectura)" + (rel.Length == 0 ? "" : " " + rel) : raiz.Ruta + rel;
                long lib = RocolaOsArchivos.Libre(datos.Ruta);
                libre = lib >= 0 ? "En los datos quedan " + RocolaOsArchivos.Medida(lib) : "";
            }
            private static string Fecha(long ms) { return DateTimeOffset.FromUnixTimeMilliseconds(ms).LocalDateTime.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture); }
            private void CargaPapelera()
            {
                List<RocolaOsTirado> l = null;
                EnHilo("papelera-lista", delegate { l = RocolaOsPapelera.Lista(); return null; }, delegate (string r)
                {
                    tirados = l ?? new List<RocolaOsTirado>();
                    List<RocolaOsEntrada> en = new List<RocolaOsEntrada>();
                    foreach (RocolaOsTirado t in tirados)
                        en.Add(new RocolaOsEntrada { Nombre = t.Nombre, Ruta = t.Cosa, Carpeta = t.Carpeta, Llave = t.Llave, Tamano = t.Bytes, Fecha = DateTimeOffset.FromUnixTimeMilliseconds(t.Cuando).LocalDateTime, Tirado = t });
                    int i = Math.Max(0, lista.Elegida);
                    lista.TituloFecha = "Se tiró el";
                    lista.Pon(en, en.Count > 0 ? Math.Min(i, en.Count - 1) : -1);
                    dir = raiz.Ruta; fuera = 0;
                    long b = 0; foreach (RocolaOsTirado t in tirados) b += t.Bytes;
                    donde = "Papelera: " + tirados.Count + (tirados.Count == 1 ? " cosa, " : " cosas, ") + RocolaOsArchivos.Medida(b) + " de " + RocolaOsArchivos.Medida(RocolaOsPapelera.TopeBytes);
                    libre = "";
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
            private void Dice(string s, bool bien) { estado = s; estadoBien = bien; }

            // ---------------------------------------------------------------- lo que dicen las filas de texto
            internal string Donde()
            {
                if (Ap == Usb && raiz == null) return RocolaOsArchivos.Usbs.Length == 0 ? "No hay ninguna memoria conectada." : "";
                string s = donde ?? "";
                // (si no cabe, se corta por la izquierda: lo que importa es donde se esta)
                while (s.Length > 8 && TextoGdi.Mide(s, U.FDes).Width > 690) s = "..." + s.Substring(Math.Min(s.Length - 4, 8));
                return s + (libre.Length > 0 && Ap == Datos ? "  ·  " + libre : "");
            }
            internal string TextoEstado()
            {
                RocolaOsEntrada e = lista != null ? lista.LaElegida : null;
                bool hay = e != null && !e.Subir;
                string s = estado;
                if (s == null)
                {
                    long tope = RocolaOsPapelera.TopeBytes;
                    if (!va) s = RocolaOs.Activo ? "Necesita la función «archivos» (archivos=1 en rocola_os.txt)." : UnicaFila.SinRocolaOs;
                    else if (ocupado) s = "Un momento...";
                    else if (Ap == Papelera)
                    {
                        if (hay && e.Tirado != null)
                        {
                            RocolaOsTirado t = e.Tirado;
                            s = "«" + t.Nombre + "» vino de " + t.DeNombre + "/" + t.Ruta + " · se tiró el " + Fecha(t.Cuando) + ". Se borra sola el " + Fecha(t.Cuando + RocolaOsPapelera.Dias * RocolaOsPapelera.DiaMs).Substring(0, 10)
                                + " (o antes, lo más viejo primero, si la papelera pasa su tope de " + RocolaOsArchivos.Medida(tope) + ")." + (t.Llave ? " Es una llave: se ve tapada." : "");
                        }
                        else s = tirados.Count == 0 ? "Vacía. Lo borrado se queda aquí " + RocolaOsPapelera.Dias + " días (o hasta el tope de " + RocolaOsArchivos.Medida(tope) + "; lo más viejo, primero)."
                            : "Lo que se borra en los datos. Se vacía sola a los " + RocolaOsPapelera.Dias + " días o al pasar su tope de " + RocolaOsArchivos.Medida(tope) + ". «Devolver a su sitio» lo pone donde estaba, sin pisar nada.";
                    }
                    else if (Ap == Usb)
                    {
                        string rd = unicaArDirDatos != null && datos != null && unicaArDirDatos.Length > datos.Ruta.Length ? unicaArDirDatos.Substring(datos.Ruta.Length + 1) + "/" : "";
                        s = raiz == null ? "Pon una memoria USB: solo se ve y se copia a los datos de la rocola."
                            : "Solo se ve y se copia a los datos (a " + (rd.Length == 0 ? "la carpeta de los datos" : rd) + ", donde estuviste por última vez).";
                    }
                    else s = "Las llaves (llave, key, api, token, secret...) se ven tapadas y se guardan 0600. «Borrar» manda a la papelera.";
                    if (fuera > 0 && Ap != Papelera) s += " " + fuera + (fuera == 1 ? " enlace sale" : " enlaces salen") + " de la carpeta: no se muestra" + (fuera == 1 ? "." : "n.");
                }
                return s;
            }
            internal UnicaLuz LuzEstado() { return estado != null ? (estadoBien ? UnicaLuz.Bien : UnicaLuz.Aviso) : UnicaLuz.Ninguna; }

            // ---------------------------------------------------------------- los botones: su texto y cuando valen
            private bool Libre { get { return va && !ocupado && lista != null; } }
            internal string TextoAbrir()
            {
                RocolaOsEntrada e = lista != null ? lista.LaElegida : null;
                return Ap == Papelera ? "Ver" : e != null && e.Carpeta ? "Entrar" : Ap == Usb ? "Ver" : "Abrir";
            }
            internal bool PuedeAbrir() { RocolaOsEntrada e = lista != null ? lista.LaElegida : null; return Libre && e != null && !(Ap == Papelera && e.Carpeta); }
            internal bool PuedeSubir() { return Libre && Ap != Papelera && raiz != null && dir != raiz.Ruta; }
            internal bool PuedeCopiar() { RocolaOsEntrada e = lista != null ? lista.LaElegida : null; return Libre && Ap == Usb && e != null && !e.Subir && !e.Carpeta; }
            internal bool PuedeRenombrar() { RocolaOsEntrada e = lista != null ? lista.LaElegida : null; return Libre && Ap == Datos && raiz != null && raiz.Escribe && e != null && !e.Subir; }
            internal bool PuedeBorrar() { RocolaOsEntrada e = lista != null ? lista.LaElegida : null; return Libre && e != null && !e.Subir && (Ap == Papelera || (raiz != null && raiz.Escribe)); }
            internal bool PuedeNuevo() { return Libre && (Ap == Papelera ? tirados.Count > 0 : Ap == Datos); }
            internal bool PuedeDevolver() { RocolaOsEntrada e = lista != null ? lista.LaElegida : null; return Libre && Ap == Papelera && e != null && !e.Subir; }

            // ---------------------------------------------------------------- las acciones (las de la hoja de Ctrl+F4)
            internal void Sube()
            {
                if (raiz == null || dir == raiz.Ruta || ocupado || Ap == Papelera) return;
                string antes = Path.GetFileName(dir);
                estado = null; Carga(Path.GetDirectoryName(dir), antes);
                lista.Focus();
            }
            internal void Abre()
            {
                RocolaOsEntrada e = lista.LaElegida;
                if (e == null || !va || ocupado) return;
                if (e.Subir) { Sube(); return; }
                if (Ap == Papelera)
                {
                    if (e.Carpeta || e.Tirado == null) return;
                    // (en la papelera solo se ve; las llaves, siempre tapadas)
                    string rp = F.RocolaOsAbreTexto(X, raiz, e.Ruta, false, e.Tirado.Llave);
                    if (rp != null) Dice(rp, false);
                    lista.Focus();
                    return;
                }
                if (raiz == null) return;
                if (e.Carpeta) { estado = null; Carga(e.Ruta, null); return; }
                string r = F.RocolaOsAbreTexto(X, raiz, e.Ruta, false, false);
                if (r != null) Dice(r, r.StartsWith("Guardado", StringComparison.Ordinal));
                Carga(dir, e.Nombre);
                lista.Focus();
            }
            // COPIAR A LOS DATOS (de una USB; en un hilo: puede ser grande). Si ya hay uno, pregunta; el de antes va a la papelera
            internal void Copia()
            {
                RocolaOsEntrada e = lista.LaElegida;
                if (e == null || e.Carpeta || e.Subir || ocupado || raiz == null) return;
                RocolaOsRaiz origen = raiz;
                string dDest = unicaArDirDatos ?? datos.Ruta, nom = e.Nombre, ruta = e.Ruta;
                string destino = Path.Combine(dDest, RocolaOsArchivos.NombreAlCopiar(nom));
                bool reemplaza = false;
                if (File.Exists(destino) || Directory.Exists(destino) || RocolaOsArchivos.EsEnlace(destino))
                {
                    if (!File.Exists(destino) || RocolaOsArchivos.EsEnlace(destino) || Directory.Exists(destino)) { Dice(Directory.Exists(destino) ? "En los datos hay una carpeta con ese nombre." : "En los datos hay un enlace con ese nombre: no se escribe.", false); lista.Focus(); return; }
                    if (!F.RocolaOsConfirma(X, "¿Reemplazar?", "En los datos ya hay un «" + Path.GetFileName(destino) + "».\nSe cambia por el de la memoria USB (el de antes va a la papelera).", "Sí, reemplazar")) { lista.Focus(); return; }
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
                    lista.Focus();
                });
            }
            internal void Devuelve()
            {
                RocolaOsEntrada e = lista.LaElegida;
                if (e == null || e.Tirado == null || ocupado) return;
                RocolaOsTirado t = e.Tirado;
                string queda = null; bool otra = false;
                EnHilo("papelera-devuelve", delegate { string rd = RocolaOsPapelera.Devuelve(t, out queda, out otra); RocolaOs.ArchivoDeLosDatosTocado(queda); return rd; }, delegate (string r)
                {
                    string g; bool gb;
                    if (r == null)
                    {
                        string n = Path.GetFileName(queda);
                        RocolaOs.Apunta(RocolaOsArchivos.Nombre, "devuelto de la papelera: " + t.Nombre + (n != t.Nombre ? " (como " + n + ")" : ""));
                        g = "Devuelto a " + queda + (n != t.Nombre ? " (ya había un «" + t.Nombre + "»: no se pisó)" : "") + (otra ? ". Su carpeta ya no estaba: quedó en la de " + t.DeNombre.ToLowerInvariant().Replace("datos de la rocola", "los datos") + "." : "."); gb = true;
                    }
                    else { g = r; gb = false; }
                    CargaPapelera();
                    Dice(g, gb);
                    lista.Focus();
                });
            }
            internal void Renombra()
            {
                RocolaOsEntrada e = lista.LaElegida;
                if (e == null || e.Subir || raiz == null || !raiz.Escribe || ocupado) return;
                string nuevo = F.RocolaOsPideNombre(X, "Renombrar", "El nombre nuevo de «" + e.Nombre + "»:", e.Nombre, "Renombrar");
                if (nuevo != null && nuevo != e.Nombre)
                {
                    string r = RocolaOsArchivos.Renombra(raiz, e.Ruta, nuevo);
                    RocolaOs.ArchivoDeLosDatosTocado(e.Ruta); RocolaOs.ArchivoDeLosDatosTocado(Path.Combine(Path.GetDirectoryName(e.Ruta.TrimEnd('/')) ?? "", nuevo));
                    if (r == null) { RocolaOs.Apunta(RocolaOsArchivos.Nombre, "renombrado: " + e.Nombre + " -> " + nuevo); Carga(dir, nuevo); Dice("Renombrado a «" + nuevo + "».", true); }
                    else Dice(r, false);
                }
                lista.Focus();
            }
            internal void Borra()
            {
                RocolaOsEntrada e = lista.LaElegida;
                if (e == null || e.Subir || ocupado) return;
                if (Ap == Papelera)
                {
                    RocolaOsTirado t = e.Tirado;
                    if (t == null) return;
                    if (!F.RocolaOsConfirma(X, "¿Borrar para siempre?", "Se borra «" + t.Nombre + "» de la papelera.\nNo se puede deshacer.", "Sí, borrar")) { lista.Focus(); return; }
                    EnHilo("papelera-borra", delegate { return RocolaOsPapelera.BorraYa(t); }, delegate (string r)
                    {
                        if (r == null) RocolaOs.Apunta(RocolaOsArchivos.Nombre, "borrado de la papelera: " + t.Nombre);
                        string g = r ?? "Borrado para siempre «" + t.Nombre + "».";
                        CargaPapelera(); Dice(g, r == null);
                        lista.Focus();
                    });
                    return;
                }
                if (raiz == null || !raiz.Escribe) return;
                long tope = RocolaOsPapelera.TopeBytes;
                long mide = e.Carpeta ? 0 : e.Tamano;
                bool grande = mide > tope;
                string q = grande
                    ? "«" + e.Nombre + "» mide " + RocolaOsArchivos.Medida(mide) + ": más que el tope de la papelera\n(" + RocolaOsArchivos.Medida(tope) + "), así que se borra para siempre. No se puede deshacer."
                    : "Se manda a la papelera " + (e.Carpeta ? "la carpeta (vacía)" : "el archivo") + " «" + e.Nombre + "».\nSe puede devolver durante " + RocolaOsPapelera.Dias + " días (Papelera, «Devolver a su sitio»).";
                if (!F.RocolaOsConfirma(X, grande ? "¿Borrar?" : "¿A la papelera?", q, grande ? "Sí, borrar" : "Sí, a la papelera")) { lista.Focus(); return; }
                RocolaOsRaiz rz = raiz; string ruta = e.Ruta, nom = e.Nombre;
                int antes = lista.Elegida;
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
                        Carga(dir, null); lista.Elegida = Math.Min(antes, lista.Renglones.Count - 1);
                        Dice(sola ? "Borrado «" + nom + "» (medía más que el tope de la papelera)." : "«" + nom + "» está en la papelera (se puede devolver).", true);
                    }
                    else Dice(r, false);
                    lista.Focus();
                });
            }
            // «Archivo nuevo» en los datos; en la papelera, «Vaciar la papelera»
            internal void Nuevo()
            {
                if (ocupado) return;
                if (Ap == Papelera)
                {
                    if (tirados.Count == 0) return;
                    long b = 0; foreach (RocolaOsTirado t in tirados) b += t.Bytes;
                    if (!F.RocolaOsConfirma(X, "¿Vaciar la papelera?", "Se borra todo lo de la papelera (" + tirados.Count + (tirados.Count == 1 ? " cosa, " : " cosas, ") + RocolaOsArchivos.Medida(b) + ").\nNo se puede deshacer.", "Sí, vaciar")) { lista.Focus(); return; }
                    int n = 0; string err = null;
                    EnHilo("papelera-vacia", delegate { n = RocolaOsPapelera.Vacia(out err); return err; }, delegate (string r)
                    {
                        RocolaOs.Apunta(RocolaOsArchivos.Nombre, "papelera vaciada: " + n);
                        string g = r ?? "Papelera vacía (" + n + (n == 1 ? " cosa borrada)." : " cosas borradas).");
                        CargaPapelera(); Dice(g, r == null);
                        lista.Focus();
                    });
                    return;
                }
                if (Ap != Datos || raiz == null) return;
                string nn = F.RocolaOsPideNombre(X, "Archivo nuevo", "El nombre del archivo nuevo (por ejemplo rocola_genius.txt):", "", "Crear");
                if (nn != null)
                {
                    string ruta = Path.Combine(dir, nn);
                    if (File.Exists(ruta) || Directory.Exists(ruta) || RocolaOsArchivos.EsEnlace(ruta)) Dice("Ya hay algo que se llama «" + nn + "».", false);
                    else
                    {
                        string r = F.RocolaOsAbreTexto(X, raiz, ruta, true, false);
                        Carga(dir, nn);
                        if (r != null) Dice(r, r.StartsWith("Guardado", StringComparison.Ordinal));
                    }
                }
                lista.Focus();
            }
        }
    }
}
