// LA PRUEBA DE LOS FILTROS DEL BUSCADOR (la 65): `rocola-xp --prueba-filtros65` (con ROCOLA_OS=1). Sin la rocola entera: un Form1 sin construir y su buscador,
// con resultados inventados, a 1280x1024 y 1024x768. Flechas y VERDE, el de cero, lo que vuelve a «Todo», la guarda contra cobrar otra cancion, la clave
// apagada, los titulos cortados por en medio (que quepan y no partan una letra) y que cada cuadro no pida memoria.
#if ROCOLA_GPU
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Runtime.CompilerServices;
using Rocola.Nativo;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraPruebaFiltros65() { RocolaOsOrdenes.Si("--prueba-filtros65", delegate (string[] a) { return SearchOverlay.RocolaOsPruebaFiltros65(); }); }

        private partial class SearchOverlay
        {
            private static int f65Bien, f65Mal;
            private static void F65Si(string que, bool ok) { if (ok) f65Bien++; else f65Mal++; Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); }
            private static void F65Clave(bool v)
            {
                RocolaOs.Encendida(RocolaOsFiltros65.Funcion);   // (que ya este decidida)
                ((Dictionary<string, bool>)typeof(RocolaOs).GetField("decididas", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null))[RocolaOsFiltros65.Funcion] = v;
            }
            private static SearchItem F65It(int kind, string nombre) { return new SearchItem { Kind = kind, Display = nombre }; }
            private static List<SearchItem> F65Lista(int canciones, int discos, int artistas)
            {
                List<SearchItem> l = new List<SearchItem>();
                for (int i = 0; i < Math.Max(canciones, Math.Max(discos, artistas)); i++)
                {
                    if (i < canciones) l.Add(F65It(2, "Cancion " + i));
                    if (i < discos) l.Add(F65It(1, "Disco " + i));
                    if (i < artistas) l.Add(F65It(0, "Artista " + i));
                }
                return l;
            }
            // lo que en la rocola hace el motor: las cuentas de cada tipo y la lista de cada filtro
            private static void F65Motor(Form1 f, List<SearchItem> l)
            {
                f.rocolaOsB2Mando = true;
                Array.Clear(f.rocolaOsF65Loc, 0, 4); Array.Clear(f.rocolaOsF65Sp, 0, 4);
                foreach (SearchItem it in l) if (!RocolaOsF65EsTodos(it)) f.rocolaOsF65Loc[it.Kind == 2 ? F65Canciones : it.Kind == 1 ? F65Discos : F65Artistas]++;
                f.rocolaOsF65PruebaLista = k => k == F65Todo ? l : l.FindAll(x => x.Kind == RocolaOsF65Kind(k));
            }
            private void F65Llega(string consulta, List<SearchItem> l)
            {
                Form1 f = RocolaOs.LaRocola;
                if (consulta != Query) f.rocolaOsF65 = F65Todo;
                F65Motor(f, l);
                Query = consulta; Results = l; TotalResultados = l.Count; TotalDe = consulta; DatosVer++;
                AseguraReparto();
            }

            internal static int RocolaOsPruebaFiltros65()
            {
                Console.WriteLine("--prueba-filtros65");
                f65Bien = f65Mal = 0;
                if (!RocolaOs.Activo) { Console.WriteLine("MAL   hace falta ROCOLA_OS=1"); return 1; }
                Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
                BindingFlags priv = BindingFlags.NonPublic | BindingFlags.Instance;
                typeof(Form1).GetField("rocolaOsF65Cuenta", priv).SetValue(f, new int[4]);
                typeof(Form1).GetField("rocolaOsF65Loc", priv).SetValue(f, new int[4]); typeof(Form1).GetField("rocolaOsF65Sp", priv).SetValue(f, new int[4]);
                typeof(RocolaOs).GetField("rocola", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, f);
                SearchOverlay so = new SearchOverlay();
                f.searchOverlay = so; so.nuevo = true;
                // ocho atajos como los de una rocola en uso, en el orden en que XP los arma
                string[] textos = { "Lo m\u00e1s pedido hoy", "Para esta hora", "Lo que acaba de sonar", "\u00c9xitos de los 70", "\u00c9xitos de los 80", "\u00c9xitos de los 90", "Buscaste: Agust\u00edn Lara Con\u2026", "Buscaste: Agu" };
                int[] tipos = { AtajoPedidas, RocolaOsAtajoParaHora, RocolaOsAtajoAcaba, RocolaOsNostalgia.AtajoDecada, RocolaOsNostalgia.AtajoDecada + 10, RocolaOsNostalgia.AtajoDecada + 20, AtajoBuscaste, AtajoBuscaste };
                List<AtajoBusca> ab = new List<AtajoBusca>();
                for (int i = 0; i < textos.Length; i++) ab.Add(new AtajoBusca { Tipo = tipos[i], Texto = textos[i] });
                typeof(Form1).GetField("atajosBusca", priv).SetValue(f, ab);
                List<int> usados = new List<int>(); so.OnAtajo = delegate (int k) { usados.Add(k); };
                so.PonAtajos(new List<string>(textos));
                foreach (Size medida in new[] { new Size(1280, 1024), new Size(1024, 768) })
                {
                    string m = medida.Width + "x" + medida.Height + " ";
                    so.SetBounds(0, 0, medida.Width, medida.Height);
                    F65Clave(true);
                    so.EnChips = false; so.FocusResults = false; so.SelRow = 1; so.SelResult = 0;
                    so.F65Llega("", F65Lista(0, 0, 0));
                    F65Si(m + "sin nada escrito no hay botones", !so.RocolaOsF65Puestos);
                    so.F65Llega("maria bonita", F65Lista(22, 8, 6));
                    int[] c = f.rocolaOsF65Cuenta;
                    F65Si(m + "con resultados salen los cuatro, con sus cuentas " + c[0] + "/" + c[1] + "/" + c[2] + "/" + c[3], so.RocolaOsF65Puestos && c[0] == 36 && c[1] == 22 && c[2] == 8 && c[3] == 6);
                    bool dentro = true;
                    for (int i = 0; i < 4; i++)
                    {
                        Rectangle r = so.RocolaOsF65Boton(i);
                        dentro &= r.Left >= 0 && r.Right <= medida.Width && r.Top >= so.rep.Caja.Bottom && r.Height >= 36 && r.Width >= 90;
                        for (int k = 0; k < i; k++) dentro &= !r.IntersectsWith(so.RocolaOsF65Boton(k));
                        dentro &= !r.IntersectsWith(so.rep.Resultados);
                    }
                    F65Si(m + "los botones caben, no se enciman y no tapan las tarjetas (" + so.RocolaOsF65Boton(0).Width + "x" + so.RocolaOsF65Boton(0).Height + ")", dentro);
                    // un renglon con sitio para la palomita, y cuentas de una a cuatro cifras: caben en su boton
                    foreach (int cu in new int[] { 7, 88, 888, 8888 })
                    {
                        int[] eran = (int[])f.rocolaOsF65Cuenta.Clone();
                        for (int i = 0; i < 4; i++) f.rocolaOsF65Cuenta[i] = cu;
                        so.RocolaOsF65Letras(so.rep.S);
                        bool cabe = true;
                        for (int i = 0; i < 4; i++)
                            cabe &= so.Mide(AjusteLetra.Suave, RocolaOsFiltros65.Nombres[i] + " " + cu, so.f65Fn) + SearchOverlay.RocolaOsF65Marca(so.f65Fn) * 1.25f <= so.RocolaOsF65Boton(i).Width - 8;
                        F65Si(m + "los textos caben en su boton con " + cu + " (letra " + so.f65Fn.AltoRenglon.ToString("0") + " de renglon)", cabe);
                        for (int i = 0; i < 4; i++) f.rocolaOsF65Cuenta[i] = eran[i];
                    }

                    // los atajos de la izquierda: tres fijos, enteros, en el orden de utilidad; VERDE y clic usan el de la lista
                    int na = so.RocolaOsF65Primero;
                    bool enteros = na == 3 && so.f65Mapa[0] == 0 && so.f65Mapa[1] == 2 && so.f65Mapa[2] == 1;
                    for (int i = 0; i < na; i++)
                    {
                        Rectangle r = so.atajoRects[i];
                        enteros &= r.Left >= so.rep.Atajos.X && r.Right < so.RocolaOsF65Boton(0).Left && so.Mide(AjusteLetra.Suave, textos[so.f65Mapa[i]], so.fnAtajo) + 8 <= r.Width;
                        for (int k = 0; k < i; k++) enteros &= !r.IntersectsWith(so.atajoRects[k]);
                    }
                    F65Si(m + "a la izquierda " + na + " atajos enteros, sin encimarse: " + string.Join(" / ", so.f65Mapa.ConvertAll(x => textos[x])), enteros);
                    so.EnChips = false; so.FocusResults = false; so.SelRow = 0; so.SelCol = 0; so.MoveSelNuevo(0, -1);
                    F65Si(m + "arriba desde el teclado: al atajo mas cercano", so.EnChips && so.SelChip == 0);
                    List<int> ida = new List<int>(); usados.Clear();
                    for (int i = 0; i < 3; i++) { ida.Add(so.SelChip); so.PressNuevo(); if (i < 2) so.MoveSelNuevo(1, 0); }
                    F65Si(m + "VERDE en cada atajo usa el suyo (" + string.Join(",", usados) + ")", string.Join(",", usados) == "0,2,1");
                    so.MoveSelNuevo(1, 0);
                    F65Si(m + "derecha despues del ultimo atajo: al filtro puesto («Todo»)", so.SelChip == so.RocolaOsF65Primero + F65Todo);
                    so.MoveSelNuevo(-1, 0);
                    bool vuelta = so.SelChip == 2; so.MoveSelNuevo(-1, 0); so.MoveSelNuevo(-1, 0); vuelta &= so.SelChip == 0; so.MoveSelNuevo(-1, 0); vuelta &= so.SelChip == 0;
                    F65Si(m + "izquierda desde «Todo»: al ultimo atajo, y de ahi hasta el primero, donde se queda", vuelta);
                    usados.Clear(); so.MoveSelNuevo(1, 0);
                    Rectangle rc = so.atajoRects[1]; so.ClickNuevo(new Point(rc.X + rc.Width / 2, rc.Y + rc.Height / 2));
                    F65Si(m + "clic en el segundo atajo usa el suyo", usados.Count == 1 && usados[0] == 2);
                    so.MoveSelNuevo(0, 1);
                    F65Si(m + "abajo desde un atajo: al teclado", !so.EnChips && !so.FocusResults && so.SelRow == 0);
                    so.EnChips = true; so.SelChip = 1; so.F65Llega("", F65Lista(0, 0, 0));
                    F65Si(m + "al borrar lo escrito vuelve la fila de siempre, con el cursor en el mismo atajo", !so.RocolaOsF65Puestos && so.SelChip == 2 && so.atajoRects.Count > 3);
                    so.EnChips = false; so.F65Llega("maria bonita", F65Lista(22, 8, 6));
                    List<SearchItem> con = F65Lista(3, 5, 0); con.Add(new SearchItem { Kind = 1, Display = "Todos los discos de \u00abx\u00bb", AlbumRef = new Album { Folder = RocolaOsSpotifyCarpeta + "todos:1" } });
                    so.F65Llega("otra", con);
                    F65Si(m + "\u00abTodos los discos de\u00bb no cuenta como disco (" + c[F65Discos] + ")", c[F65Discos] == 5);
                    so.F65Llega("maria bonita", F65Lista(22, 8, 6));

                    // flechas
                    so.FocusResults = true; so.SelResult = 1;
                    so.MoveSelNuevo(0, -1);
                    F65Si(m + "arriba desde la primera fila de tarjetas: al boton puesto", so.EnChips && so.SelChip == so.RocolaOsF65Primero + F65Todo && !so.FocusResults);
                    so.MoveSelNuevo(1, 0);
                    F65Si(m + "derecha: Canciones, y la lista cambia al momento", f.rocolaOsF65 == F65Canciones && so.Results.Count == 22 && so.Results.TrueForAll(x => x.Kind == 2));
                    so.MoveSelNuevo(1, 0); so.MoveSelNuevo(1, 0); so.MoveSelNuevo(1, 0);
                    F65Si(m + "derecha hasta el final: Artistas, y ahi se queda", f.rocolaOsF65 == F65Artistas && so.Results.Count == 6 && so.EnChips);
                    so.MoveSelNuevo(-1, 0);
                    F65Si(m + "izquierda: Discos", f.rocolaOsF65 == F65Discos && so.Results.Count == 8);
                    so.MoveSelNuevo(0, 1);
                    F65Si(m + "abajo: a la primera tarjeta", so.FocusResults && !so.EnChips && so.SelResult == 0);
                    so.MoveSelNuevo(0, -1);
                    F65Si(m + "arriba otra vez: al boton puesto (Discos)", so.EnChips && so.SelChip == so.RocolaOsF65Primero + F65Discos);
                    so.PressNuevo();
                    F65Si(m + "VERDE en el boton: a la primera tarjeta, sin pedir", so.FocusResults && !so.EnChips && so.SelResult == 0);
                    F65Si(m + "un VERDE enseguida de cambiar la lista se ignora (no pide)", so.RocolaOsF65Pone());
                    so.f65Cambio -= RocolaOsFiltros65.GuardaMs + 1;
                    F65Si(m + "pasado " + RocolaOsFiltros65.GuardaMs + " ms, VERDE ya pide", !so.RocolaOsF65Pone());
                    so.RocolaOsF65Mira();
                    so.Results = F65Lista(0, 3, 0); so.DatosVer++; so.RocolaOsF65Mira();
                    F65Si(m + "si la tarjeta bajo el cursor cambia sola, el VERDE enseguida se ignora", so.RocolaOsF65Pone());

                    // un VERDE doble en el boton (sin cambiar de filtro) no pide la primera; moverse si deja pedir
                    so.F65Llega("maria bonita", F65Lista(22, 8, 6)); so.f65Cambio = -1e9;
                    so.FocusResults = false; so.EnChips = true; so.SelChip = so.RocolaOsF65Primero + F65Todo; so.PressNuevo();
                    F65Si(m + "VERDE dos veces seguidas en el boton: la segunda no pide", so.FocusResults && so.RocolaOsF65Pone());
                    so.RocolaOsF65Mira(); so.MoveSelNuevo(1, 0); so.RocolaOsF65Mira();
                    F65Si(m + "movido el cursor a otra tarjeta, VERDE ya pide", so.SelResult == 1 && !so.RocolaOsF65Pone());
                    // llega la lista de Spotify con el cursor abajo y la elegida sube (venian menos que las casillas): queda a la vista
                    List<SearchItem> l0 = F65Lista(30, 0, 0); l0.InsertRange(2, F65Lista(4, 0, 0)); so.F65Llega("otra mas", l0);
                    so.FocusResults = true; so.EnChips = false; so.SelResult = 20; so.AjustaScroll(); so.resScroll = 10; so.f65Cambio = -1e9;
                    SearchItem vista = l0[20]; List<SearchItem> l1 = new List<SearchItem>(l0); l1.RemoveRange(2, 4);
                    f.RocolaOsSpotifyCatalogoPoneResultados(l1, l1.Count);
                    F65Si(m + "llega Spotify: la misma tarjeta elegida y a la vista, y VERDE la pide", so.Results[so.SelResult] == vista && !so.CartaRect(so.SelResult).IsEmpty && !so.RocolaOsF65Pone());
                    // una casilla de espera que se va: el cursor cae en otra, y el VERDE de ese instante no pide
                    l0 = F65Lista(4, 0, 0); so.F65Llega("otra", l0); so.FocusResults = true; so.SelResult = 3; so.f65Cambio = -1e9; so.RocolaOsF65Mira();
                    l1 = l0.GetRange(0, 2); f.RocolaOsSpotifyCatalogoPoneResultados(l1, 2); so.RocolaOsF65Mira();
                    F65Si(m + "se va la elegida y el cursor cae en otra: ese VERDE no pide", so.SelResult == 1 && so.RocolaOsF65Pone());
                    // CHOMPS21: lo que Spotify contesta tarde a lo que se iba escribiendo no borra las tarjetas de servicio
                    List<SearchItem> sc = new List<SearchItem> { new SearchItem { Kind = 3, Display = "+4", Key = "" }, new SearchItem { Kind = 3, Display = "+1", Key = "" } };
                    so.F65Llega("CHOMPS21", sc); so.Escrito = "chomps21"; f.RocolaOsSpotifyCatalogoPoneResultados(F65Lista(6, 0, 0), 6);
                    F65Si(m + "CHOMPS21: llega Spotify tarde y las tarjetas de creditos siguen", so.Results == sc);
                    so.F65Llega("otra", l0); so.Escrito = "otra"; f.RocolaOsSpotifyCatalogoPoneResultados(l1, 2); so.Escrito = "";
                    F65Si(m + "con otra cosa escrita, lo de Spotify entra como siempre", so.Results == l1);

                    // el de cero se salta
                    so.FocusResults = false; so.EnChips = false;
                    so.F65Llega("lara", F65Lista(5, 0, 2));
                    F65Si(m + "otra consulta: vuelve a «Todo»", f.rocolaOsF65 == F65Todo && so.Results.Count == 7);
                    so.SelRow = 0; so.MoveSelNuevo(0, -1);
                    F65Si(m + "arriba desde el teclado: al atajo de encima", so.EnChips && so.SelChip < so.RocolaOsF65Primero);
                    so.SelChip = so.RocolaOsF65Primero;
                    so.MoveSelNuevo(1, 0); so.MoveSelNuevo(1, 0);
                    F65Si(m + "el que tiene cero (Discos) se salta", f.rocolaOsF65 == F65Artistas && so.Results.Count == 2);
                    // cerrar (la consulta se vacia) y volver a escribir lo mismo
                    so.EnChips = false; so.F65Llega("", F65Lista(0, 0, 0)); so.F65Llega("lara", F65Lista(5, 0, 2));
                    F65Si(m + "cerrar y volver a escribir: «Todo»", f.rocolaOsF65 == F65Todo && so.Results.Count == 7);
                    // la imagen quieta (los atajos, el teclado y las sugerencias): entera cuando aparecen o se quitan los botones, y como esta al cambiar de filtro
                    {
                        long con1, sin, con2; Rectangle z1, z2; bool li, el; int W = medida.Width, H = medida.Height - 100;
                        so.RocolaOsQuietoDatos(W, H, out con1, out z1, out li, out el, out z2);
                        so.F65Llega("zzz", F65Lista(0, 0, 0)); bool sinBotones = !so.RocolaOsF65Puestos; so.RocolaOsQuietoDatos(W, H, out sin, out z1, out li, out el, out z2);
                        so.F65Llega("lara", F65Lista(5, 0, 2)); so.RocolaOsQuietoDatos(W, H, out con2, out z1, out li, out el, out z2);
                        F65Si(m + "sin resultados se van los botones: la fila de atajos se rehace entera, y al volver tambien", sinBotones && so.RocolaOsF65Puestos && con1 != sin && con2 == con1);
                        long f0 = so.FirmaFija(), b0 = so.FirmaPieza(PiezaEscrito);
                        f.RocolaOsF65Pon(F65Canciones); long f1 = so.FirmaFija(), b1 = so.FirmaPieza(PiezaEscrito); f.RocolaOsF65Pon(F65Todo);
                        F65Si(m + "cambiar de filtro rehace los botones y no el teclado", f0 == f1 && b0 != b1);
                    }
                    // el filtro puesto se queda sin nada al llegar la lista nueva
                    f.RocolaOsF65Pon(F65Canciones);
                    F65Motor(f, F65Lista(0, 4, 0)); so.Results = f.rocolaOsF65PruebaLista(F65Canciones); so.TotalResultados = 4; so.DatosVer++; so.AseguraReparto();
                    F65Si(m + "llega lista sin canciones con «Canciones» puesto: los botones siguen (y sale el aviso)", so.RocolaOsF65Puestos && so.Results.Count == 0 && f.rocolaOsF65 == F65Canciones);
                    so.FocusResults = false; so.EnChips = true; so.SelChip = so.RocolaOsF65Primero + F65Canciones; so.PressNuevo();
                    F65Si(m + "VERDE en el boton sin tarjetas: al teclado", !so.EnChips && !so.FocusResults);

                    // sin pedir memoria por cuadro
                    so.F65Llega("maria bonita", F65Lista(22, 8, 6));
                    so.FocusResults = true; so.SelResult = 0;
                    for (int i = 0; i < 4; i++) F65Cuadro(so);
                    long antes = GC.GetAllocatedBytesForCurrentThread(); Stopwatch t = Stopwatch.StartNew();
                    for (int i = 0; i < 2000; i++) F65Cuadro(so);
                    t.Stop(); long pide = GC.GetAllocatedBytesForCurrentThread() - antes; double us = t.Elapsed.TotalMilliseconds / 2.0;
                    F65Clave(false);
                    so.AseguraReparto();
                    for (int i = 0; i < 4; i++) F65Cuadro(so);
                    antes = GC.GetAllocatedBytesForCurrentThread(); t = Stopwatch.StartNew();
                    for (int i = 0; i < 2000; i++) F65Cuadro(so);
                    t.Stop(); long pide0 = GC.GetAllocatedBytesForCurrentThread() - antes; double us0 = t.Elapsed.TotalMilliseconds / 2.0;
                    F65Si(m + "las firmas de cada cuadro: " + pide + " bytes en 2000 cuadros (apagada " + pide0 + "), " + us.ToString("0.00") + " us por cuadro (apagada " + us0.ToString("0.00") + ")", pide <= pide0 + 256 && us < us0 + 20);
                    F65Si(m + "apagada: no hay botones", !so.RocolaOsF65Puestos);
                    so.FocusResults = true; so.SelResult = 0; so.EnChips = false; so.MoveSelNuevo(0, -1);
                    F65Si(m + "apagada: arriba desde las tarjetas hace lo de la 64 (no entra a ningun filtro)", f.rocolaOsF65 == F65Todo && !(so.EnChips && so.atajoRects.Count > 0 && so.RocolaOsF65Puestos));
                    so.f65Cambio = 1e18;
                    F65Si(m + "apagada: el VERDE no se detiene", !so.RocolaOsF65Pone());
                    so.f65Cambio = -1e9;

                    // los titulos que se verian iguales al cortarse
                    F65Clave(true);
                    so.AseguraReparto(); so.AseguraFuentes(so.rep.S);
                    string[] largos = {
                        "Los Mejores Interpretes De Agustin Lara Vol. 1", "Los Mejores Interpretes De Agustin Lara Vol. 2", "Los Mejores Interpretes De Agustin Lara Vol. 12",
                        "Mujer Divina Homenaje a Agustin Lara En Vivo", "Mujer Divina Homenaje a Agustin Lara Edicion Especial",
                        "Supercalifragilisticoespialidosisimamente parte uno", "Supercalifragilisticoespialidosisimamente parte dos",
                        "Canciones para enamorados \uD83C\uDFB5\uD83C\uDFB5\uD83C\uDFB5\uD83C\uDFB5\uD83C\uDFB5\uD83C\uDFB5\uD83C\uDFB5\uD83C\uDFB5 A", "Canciones para enamorados \uD83C\uDFB5\uD83C\uDFB5\uD83C\uDFB5\uD83C\uDFB5\uD83C\uDFB5\uD83C\uDFB5\uD83C\uDFB5\uD83C\uDFB5 B",
                        "Maria Bonita", "Maria Bonita Y Otras" };
                    List<SearchItem> l = new List<SearchItem>(); foreach (string s in largos) l.Add(F65It(1, s));
                    so.Results = l; so.TotalResultados = l.Count;
                    int casos = 0, cortados = 0, fuera = 0, partidos = 0, iguales = 0;
                    for (int ancho = 90; ancho <= 340; ancho += 3)
                    {
                        Dictionary<string, string> visto = new Dictionary<string, string>();
                        foreach (SearchItem it in l)
                        {
                            string tit = it.Display, g = so.RocolaOsF65Gemela(it, tit), a1, a2;
                            so.RocolaOsDosRenglones(AjusteLetra.Suave, tit, so.fnCaja, ancho, out a1, out a2);
                            string med = so.RocolaOsF65CorteMedio(AjusteLetra.Suave, so.fnCaja, ancho, tit, g, a1, a2);
                            casos++;
                            if (med == null) continue;
                            cortados++;
                            if (so.Mide(AjusteLetra.Suave, med, so.fnCaja) > ancho + .5f) { fuera++; if (fuera < 4) Console.WriteLine("      ancho " + ancho + " mide " + so.Mide(AjusteLetra.Suave, med, so.fnCaja) + " «" + med + "» de «" + tit + "» [" + a1 + "|" + a2 + "]"); }
                            for (int i = 0; i < med.Length; i++)
                                if (char.IsHighSurrogate(med[i]) ? i + 1 >= med.Length || !char.IsLowSurrogate(med[i + 1]) : char.IsLowSurrogate(med[i]) && (i == 0 || !char.IsHighSurrogate(med[i - 1]))) partidos++;
                            string ve = (a2.Length > 0 ? a1 + "|" : "") + med, otro;
                            if (ancho >= 200 && visto.TryGetValue(ve, out otro) && otro != tit) { iguales++; if (iguales < 4) Console.WriteLine("      iguales a " + ancho + ": «" + ve + "» " + tit + " / " + otro); }
                            visto[ve] = tit;
                        }
                    }
                    F65Si(m + "titulos: " + casos + " casos, " + cortados + " cortados por en medio, " + fuera + " mas anchos que su lugar, " + partidos + " letras partidas, " + iguales + " que aun se ven iguales (desde 200 puntos)", cortados > 0 && fuera == 0 && partidos == 0 && iguales == 0);
                }
                {   // las sugerencias gemelas, cortadas por en medio
                    SugModelo sm = new SugModelo { Filas = new SugFila[3] };
                    for (int i = 0; i < 3; i++) sm.Filas[i] = new SugFila { Texto = "Los Mejores Interpretes De Agustin Lara Vol. " + (i + 1) };
                    so.SugFuentes(1f);
                    HashSet<string> vistos = new HashSet<string>(); bool caben = true;
                    foreach (SugFila sf in sm.Filas) { string t = so.RocolaOsF65SugTexto(AjusteLetra.Suave, sm, sf.Texto, 300f); vistos.Add(t); caben &= so.Mide(AjusteLetra.Suave, t, so.sgTxt) <= 300.5f; }
                    F65Si("tres sugerencias gemelas se ven distintas: " + string.Join(" | ", vistos), vistos.Count == 3 && caben);
                }
                Console.WriteLine("--prueba-filtros65: " + f65Bien + " bien, " + f65Mal + " mal");
                return f65Mal == 0 ? 0 : 1;
            }
            // lo que se pregunta en cada cuadro
            private static void F65Cuadro(SearchOverlay so) { so.FirmaPieza(0); so.FirmaPieza(PiezaEscrito); so.FirmaPieza(2); so.FirmaFija(); }
        }
    }
}
#endif
