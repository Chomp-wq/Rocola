// (la 68) BUSCAR DESDE EL CELULAR, FUERA DEL HILO DE LA PANTALLA. Cada letra que el dueno escribe en su celular (api/c59/buscar y api/pedir/buscar) buscaba en las 126 000
// cosas dentro del hilo de la pantalla: 20 ms en el bar, un cuadro perdido o dos por letra. Ahora la cuenta la hace el hilo del servidor del telefono, ANTES de encargarle nada a la
// pantalla, y la pantalla solo comprueba que nada cambio y arma la respuesta (lo de las canciones escondidas, danadas y sus portadas se sigue mirando alli, al momento).
//
// QUE LEE el hilo del servidor, y quien lo cambia (siempre el hilo de la pantalla, cambiando la REFERENCIA, nunca lo de dentro):
//   rocolaOsB2Ix / rocolaOsB2Items  el indice y la foto de la biblioteca (Invalida y RocolaOsB2Arma ponen otros; los arreglos de adentro no cambian)
//   ix.Fama                         la fama publicada (RocolaOsB2Fama publica OTRO arreglo; el retirado no se vuelve a escribir hasta 5 s despues)
//   rocolaOsO65Plan                 lo ultimo escrito en la rocola (su Contexto se llena antes de publicarse y ya no cambia)
//   RocolaOsBuscador2.Generacion    el catalogo abierto y lo aprendido de Spotify (Volatile)
// NO HAY CARRERA: la cuenta se guarda con TODO lo que leyo; la pantalla la toma solo si todo eso sigue siendo lo mismo (las mismas referencias y las mismas cuentas), y si no, busca ella
// como siempre. El servidor usa un GEMELO del indice (comparte lo fijo, con sus propios apuntes y su cerrojo): la tecla de la pantalla nunca espera por el celular.
#if ROCOLA_GPU
using System;
using System.Collections.Generic;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        private sealed class TfAdelanto68
        {
            internal string Texto, Consulta, Limpio; internal bool Solo, O65, Mejor, Filtros, SoloBib, Textos; internal object Limpios; internal B2Indice Ix; internal SearchItem[] Items; internal float[] FamaDe; internal long Fama; internal int Gen, Titulos;
            internal RocolaOsPlan65 PlanRocola, Plan; internal SearchItem[] Lista;
            internal object G; internal C59Norm[] Normas; internal string[] Toks; internal int[] CasaD, CasaA;   // los discos y los artistas (lugares en la lista G) que casan con lo escrito
            internal bool Vale(string texto, bool solo, B2Consulta c, B2Indice ix, SearchItem[] items, int gen, long fama, bool o65, bool mejor, RocolaOsPlan65 planRocola)
            {
                return Lista != null && Titulos == Volatile.Read(ref rocolaOsB2Titulos) && Texto == texto && Solo == solo && Consulta == c.Texto && Limpio == c.Limpio && Filtros == RocolaOsBusca65.VaFiltros && SoloBib == RocolaOsBuscador2.SoloBiblioteca && Textos == RocolaOsVista59.Textos && ReferenceEquals(Limpios, RocolaOsD59b.Limpios) && ReferenceEquals(Ix, ix) && ReferenceEquals(Items, items) && Gen == gen && Fama == fama && ReferenceEquals(FamaDe, ix.Fama)
                    && O65 == o65 && Mejor == mejor && ReferenceEquals(PlanRocola, planRocola);
            }
        }
        private static readonly bool rocolaOsAdelantoNo = Environment.GetEnvironmentVariable("ROCOLA_SIN_ADELANTO") == "1";   // (medidas y pruebas) como antes
        private TfAdelanto68 tfAdelanto68;                 // (solo el hilo de la pantalla: lo pone y lo quita la orden que corre)
        internal void TfAdelantoPon(object a) { tfAdelanto68 = a as TfAdelanto68; }
        internal static long TfAdelantosUsados, TfAdelantosNo;   // (pruebas y medidas) cuantas busquedas trajo hechas el servidor y cuantas hizo la pantalla
        private static readonly object tfGemeloCj = new object(); private B2Indice tfGemelo, tfGemeloDe;   // (con tfGemeloCj) el del celular
        private TfAdelanto68 tfAdelantoAntes;   // (con tfGemeloCj) la misma pregunta otra vez, mientras Spotify contesta
        // (la 68) lo del celular (el gemelo del indice y los nombres de los discos, ~5 MB en el bar) no se queda toda la noche: a los 5 minutos sin buscar desde un telefono, se suelta
        internal const long TfGemeloViveMs = 5 * 60000; private long tfGemeloUsadoMs;
        internal Action TfPruebaDentro;   // (pruebas) con el candado puesto, ya leido todo lo de ahora
        internal void RocolaOsGemeloLate(long ahora)   // (el latido del telefono; sin esperar a nadie)
        {
            if (tfGemelo != null && ahora - Volatile.Read(ref tfGemeloUsadoMs) >= TfGemeloViveMs) RocolaOsGemeloSuelta();
        }

        // en el hilo del servidor del telefono. null: nada que adelantar (o no se pudo): la pantalla busca como siempre
        internal object TfAdelanta68(string orden, Dictionary<string, string> q)
        {
            B2Indice visto = null;
            try
            {
                if (rocolaOsAdelantoNo) return null;
                bool c59 = orden == "GET api/c59/buscar"; string v, tipo = null;
                if ((!c59 && orden != "api/pedir/buscar") || !RocolaOsTelefonoPedir.Activa || q == null || !q.TryGetValue("q", out v) || libBuilding) return null;
                bool mejor = RocolaOsBusca65.VaMejor, o65 = RocolaOsO65Va;
                if (c59) { q.TryGetValue("tipo", out tipo); if (string.IsNullOrEmpty(tipo)) tipo = "todo"; if (tipo == "spotify" || (!mejor && tipo != "todo" && tipo != "musica")) return null; }
                string texto = (v ?? "").Trim(); if (texto.Length > 80) texto = texto.Substring(0, 80);
                if (MotorBusqueda.Normaliza(texto).Length < 2) return null;
                B2Indice ix = Volatile.Read(ref rocolaOsB2Ix); SearchItem[] items = Volatile.Read(ref rocolaOsB2Items);
                if (!rocolaOsB2Listo || !RocolaOsBuscador2.Activa || ix == null || items == null || items.Length != ix.N) return null;
                B2Consulta c = RocolaOsBuscador2.Prepara(texto); if (c.Vacio) return null;
                TfAdelanto68 sale;
                visto = ix;
                lock (tfGemeloCj)
                {
                    Volatile.Write(ref tfGemeloUsadoMs, Environment.TickCount64);
                    TfAdelanto68 a = new TfAdelanto68 { Texto = texto, Consulta = c.Texto, Limpio = c.Limpio, Filtros = RocolaOsBusca65.VaFiltros, SoloBib = RocolaOsBuscador2.SoloBiblioteca, Textos = RocolaOsVista59.Textos, Limpios = RocolaOsD59b.Limpios, Solo = c59 && tipo == "musica", O65 = o65, Mejor = mejor, Ix = ix, Items = items, Gen = RocolaOsBuscador2.Generacion, Titulos = Volatile.Read(ref rocolaOsB2Titulos),
                        Fama = Volatile.Read(ref rocolaOsB2FamaHuella), PlanRocola = Volatile.Read(ref rocolaOsO65Plan) };
                    a.FamaDe = Volatile.Read(ref ix.Fama);
                    TfPruebaDentro?.Invoke();
                    TfAdelanto68 w = tfAdelantoAntes; if (w != null && w.Vale(texto, a.Solo, c, ix, items, a.Gen, a.Fama, o65, mejor, a.PlanRocola) && ReferenceEquals(w.G, c59Guardada)) return w;
                    B2Indice g = tfGemelo; if (g == null || !ReferenceEquals(tfGemeloDe, ix)) { tfGemelo = g = ix.Gemelo(); tfGemeloDe = ix; }
                    g.Fama = a.FamaDe;
                    List<SearchItem> r = new List<SearchItem>(64); RocolaOsPlan65 plan = null;
                    TfBuscaCuentas(texto, a.Solo, g, items, c, r, ref plan, a.PlanRocola);
                    a.Plan = plan; a.Lista = r.ToArray();
                    if (c59) TfAdelantaDiscos(a, MotorBusqueda.Normaliza(texto));
                    tfAdelantoAntes = a; sale = a;
                }
                return sale;
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "adelantar la busqueda del telefono", ex); return null; }
            // por TODAS las salidas y ya fuera del candado: si la biblioteca se solto mientras se tenia (y quien la rehacia no pudo entrar), lo viejo se suelta aqui
            finally { if (visto != null && !ReferenceEquals(Volatile.Read(ref rocolaOsB2Ix), visto)) RocolaOsGemeloSuelta(); }
        }

        // los discos y artistas del celular: los nombres de los 8 400 discos, ya limpios (una vez por lista), y cuales casan. La lista la arma la pantalla (C59Albumes) y no cambia por dentro
        private C59Norm[] tfNormas; private object tfNormasDe;   // (con tfGemeloCj)
        private void TfAdelantaDiscos(TfAdelanto68 a, string norm)
        {
            C59Guardada g = c59Guardada; if (g == null) return;   // (la primera pregunta: la pantalla la arma)
            C59Norm[] n = tfNormas;
            if (!ReferenceEquals(tfNormasDe, g.Lista))
            {
                C59Norm[] antes = n; n = new C59Norm[g.Lista.Count];
                for (int i = 0; i < n.Length; i++)
                {
                    Album x = g.Lista[i];
                    n[i] = antes != null && i < antes.Length && ReferenceEquals(antes[i].Nombre, x.Name) && ReferenceEquals(antes[i].Artista, x.Artist) ? antes[i] : C59NormHaz(x);
                }
                tfNormas = n; tfNormasDe = g.Lista;
            }
            string[] toks = RocolaOsBuscaPegado.Separa(norm).Split(' '); List<int> d = new List<int>(), r = new List<int>();
            for (int i = 0; i < n.Length; i++) { if (C59Casa(n[i].DeDisco, toks)) d.Add(i); if (n[i].DeArtista.Length > 0 && C59Casa(n[i].DeArtista, toks)) r.Add(i); }
            a.CasaD = d.ToArray(); a.CasaA = r.ToArray(); a.Toks = toks; a.Normas = n; a.G = g;
        }
        private void RocolaOsGemeloSuelta()   // (al soltar la biblioteca: el gemelo, si nadie lo esta usando; si no, lo suelta quien busca al acabar)
        {
            if (Monitor.TryEnter(tfGemeloCj)) try { tfGemeloDe = null; tfGemelo = null; tfAdelantoAntes = null; tfNormas = null; tfNormasDe = null; } finally { Monitor.Exit(tfGemeloCj); }
        }
        // (el hilo de la pantalla) lo adelantado vale para ESTA lista y ESTAS palabras
        private TfAdelanto68 TfDiscosYa(string[] toks)
        {
            TfAdelanto68 a = tfAdelanto68; if (libBuilding || a == null || a.G == null || toks == null || !ReferenceEquals(a.G, c59Guardada) || toks.Length != a.Toks.Length) return null;
            for (int i = 0; i < toks.Length; i++) if (toks[i] != a.Toks[i]) return null;
            return a;
        }

        // LA BUSQUEDA ENTERA (lo que TfBuscaLocal hacia): de cualquier hilo; solo lee
        private void TfBuscaCuentas(string texto, bool soloCanciones, B2Indice ix, SearchItem[] items, B2Consulta c, List<SearchItem> r, ref RocolaOsPlan65 tel, RocolaOsPlan65 deLaRocola = null)
        {
            B2Analisis an = ix.Busca(c, RocolaOsB2Pide, true, -1, soloCanciones ? 2 : -1, RocolaOsO65PorFiltro);   // (la 67) con «Canciones», tambien las 300 mejores canciones, de una vez
            int artista; int[] orden = RocolaOsBuscador2.ListaFinal(ix, c, an, RocolaOsB2Mostrar, out artista);
            for (int i = 0; i < orden.Length; i++) r.Add(items[orden[i]]);
            if (RocolaOsO65Va) RocolaOsO65Telefono(texto, ix, items, ref c, ref an, r, ref tel, deLaRocola);   // (la 65) el mismo orden que en la rocola
            // (duo) ... y en «Todo», si entre las 40 mejores cosas quedo menos de una pagina de canciones y hay mas («amor» en una biblioteca grande: puros discos y artistas), las demas
            // canciones detras. Salian una o ninguna habiendo cientos
            if (soloCanciones || (an.NTodos > r.Count && r.FindAll(x => x.Kind == 2).Count < C59Pagina)) TfSoloCanciones(ix, items, c, an, r, tel);
        }
    }
}
#endif
