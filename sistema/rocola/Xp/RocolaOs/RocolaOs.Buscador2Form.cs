// EL BUSCADOR NUEVO, LO QUE TOCA EL INDICE DE XP (Rocola OS; rediseno del buscador del 1-12-2026, encargo M; RocolaOs.Buscador2.cs dice que es y como se usa).
// Este archivo pone el motor encima de lo que XP ya tiene: el MISMO indice del buscador (searchIndex: un SearchItem por artista, disco y cancion, con sus
// AlbumRef y TrackRef) se pasa a un B2Indice en un hilo de fondo (nice 19) cuando XP rehace el suyo, y RecomputeResults, con la funcion «buscador2»
// encendida, lo usa en vez de Score. Ganchos (Codigo/):
//   g660 RecomputeResults (if (q.Length > 0)): si el motor nuevo puede, calcula las 40 mejores en res y el resto de XP no corre;
//   g661 RecomputeResults (el else que deja las memorias de XP): con el motor nuevo, lastMatches queda con TODOS los aciertos (su Count es el total que
//        dice la casilla y que leen las mezclas con Spotify y la letra) y lastQuery en null, asi que la tecla siguiente no acota por lo anterior (el
//        motor no lo necesita) y XP, si la funcion se apagara, empieza de cero;
//   g662 BuildSearchIndex (el principio): el indice del motor ya no vale (se rehace XP el suyo);
//   g663 BuildSearchIndex (el final): se arma el del motor en un hilo de fondo; mientras no esta listo, RecomputeResults es la de XP;
//   g664 RecomputeResults (el ultimo renglon, Invalidate): solo para las pruebas, con ROCOLA_BUSCADOR2_VUELCA=archivo apunta la lista que quedo de cada busqueda.
// Lo que supone XP y como se cuida: recentQueries y bolsaLetra (las memorias de lo ya buscado) no se tocan: solo las llena el camino de XP y se vacian
// al rehacer el indice, asi que nunca guardan nada del motor; lastQuery/lastMatches/lastMatchesApproximate quedan como acaba de decir (null, la lista,
// false) y nadie mas las lee; res y SearchItem.Score: el motor no los usa (la tarjeta no los lee). Mientras XP lee la biblioteca (libBuilding) devuelve
// la lista vacia antes de llegar aqui. Lo pedido: songCounts, artistCounts y la semana (rocola_semana.txt), cada 15 s o al cambiar sus cuentas.
#if ROCOLA_GPU
using System;
using System.Collections.Generic;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        private B2Indice rocolaOsB2Ix; private SearchItem[] rocolaOsB2Items; private volatile bool rocolaOsB2Listo; private int rocolaOsB2Ver;
        private Dictionary<string, int> rocolaOsB2PorRuta, rocolaOsB2PorArtista;
        private readonly List<SearchItem> rocolaOsB2Lista = new List<SearchItem>();
        // lo que el motor dijo de cada tarjeta que dejo en la lista (para quien mezcla lo de Spotify en un solo orden: RocolaOsBuscador2Fila)
        private readonly Dictionary<SearchItem, B2Fila> rocolaOsB2Filas = new Dictionary<SearchItem, B2Fila>();
        private bool rocolaOsB2Mando;
        // si la ULTIMA busqueda (RecomputeResults) la hizo el motor nuevo (false: la hizo XP, o no habia nada escrito)
        private bool RocolaOsBuscador2Mando { get { return rocolaOsB2Mando; } }
        // lo que el motor dijo de esa tarjeta en la ultima busqueda; false si no es suya
        private bool RocolaOsBuscador2Fila(SearchItem si, out B2Fila f)
        {
            f = default(B2Fila);
            return rocolaOsB2Mando && si != null && rocolaOsB2Filas.TryGetValue(si, out f);
        }
        private bool rocolaOsB2Hizo; private long rocolaOsB2FamaMs; private int rocolaOsB2FamaCuentas = -1, rocolaOsB2FamaSemana = -1;
        internal const int RocolaOsB2Mostrar = 40, RocolaOsB2Pide = 64;

        // g662: el indice de XP se esta rehaciendo
        private void RocolaOsBuscador2Invalida()
        {
            RocolaOsBuscadorPerezosoMira();   // (la 68) se llama al empezar BuildSearchIndex: de aqui a su final, con textos al pedirlos o no (RocolaOs.BuscadorPerezoso.cs)
            lock (rocolaOsB2Lista)   // (el mismo cerrojo con el que el hilo de fondo publica el suyo: uno viejo no puede caer despues de esto)
            {
                Interlocked.Increment(ref rocolaOsB2Ver);
                rocolaOsB2Listo = false;
                if (RocolaOs.Activo) RocolaOsBuscador2.PonLocal(null);
                // LA 53 (B3): lo viejo se suelta YA, para que no convivan el viejo y el nuevo mientras se arma (quien lo lea lo tiene en una variable local)
                rocolaOsB2Ix = null; rocolaOsB2Items = null; rocolaOsB2PorRuta = null; rocolaOsB2PorArtista = null; rocolaOsB2FamaOtro = null; rocolaOsB2FamaDe = null; rocolaOsB2FamaHechaIx = null;
                tfYaBuscado = null; c59Guardada = null; RocolaOsGemeloSuelta();   // (la 68) lo recordado del celular se va con la biblioteca vieja (DESPUES de quitar el indice: quien buscaba de fondo lo mira al acabar)
                Volatile.Write(ref rocolaOsB2LugaresYa, null);   // (la 68) el orden por nombre de la biblioteca vieja, tambien
                RocolaOsVsSuelta();   // (la 68) y lo contado para el genero de cada artista (RocolaOs.VotosSolo.cs)
            }
        }

        // g663: el indice de XP esta hecho: se arma el del motor (en un hilo de fondo; con la funcion apagada o sin ROCOLA_OS, nada)
        private void RocolaOsBuscador2Arma()
        {
            if (!RocolaOs.Activo || !RocolaOsBuscador2.Activa) return;
            SearchItem[] foto = searchIndex.ToArray();
            int ver = Volatile.Read(ref rocolaOsB2Ver);
            List<Album> tusDiscos = albums; Album[] fotoDiscos = tusDiscos == null ? null : tusDiscos.ToArray();   // (la 68) para contar tus artistas de fondo (aqui la lista es de este hilo: al prender libBuilding sigue puesto)
            // (la 68) la clave se hace AQUI, en el hilo que lee la biblioteca y antes de publicarla: en el otro hilo corria a la vez que la cancion reanudada leia su
            // etiqueta, salia otra clave, se armaba el indice otra vez (y el del arranque siguiente tambien). Y si el guardado no es de esta clave, AQUI MISMO se
            // copian los textos: el indice se arma de la copia, que es la de la clave, y se puede guardar aunque la que suena cambie los suyos mientras
            string guardado = RocolaOsBuscador2.Sincrono ? null : RocolaOsBuscador2Musica.Archivo(); byte[] clave = null;
            bool claveHecha = false; RocolaOsB2Textos[] textos = null;
            if (!RocolaOs.EnLaPantalla)
            {
                claveHecha = true;
                try
                {
                    if (guardado != null)
                    {
                        RocolaOsB2Textos[] copia = new RocolaOsB2Textos[foto.Length];
                        clave = RocolaOsB2Clave(foto, copia);
                        if (!RocolaOsBuscador2Musica.EsDe(guardado, clave)) textos = copia;   // (si el guardado sirve, la copia se suelta ya)
                    }
                }
                catch (Exception ex) { RocolaOs.Falla(RocolaOsBuscador2.Funcion, "la clave del indice guardado (se arma)", ex); }
            }
            RocolaOs.Hilo("buscador2-indice", delegate
            {
                long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                Dictionary<string, int> porRuta, porArtista;
                // (d60) el ya armado de ESTA biblioteca se lee del disco de la rocola (RocolaOs.Buscador2Musica.cs); si no hay o no es de lo mismo, se arma como siempre
                if (!claveHecha) try { if (guardado != null) clave = RocolaOsB2Clave(foto, null); } catch (Exception ex) { RocolaOs.Falla(RocolaOsBuscador2.Funcion, "la clave del indice guardado (se arma)", ex); }
                B2Indice ix = RocolaOsBuscador2Musica.Lee(guardado, clave, foto.Length); bool leido = ix != null;
                if (leido) RocolaOsB2Nombres(ix, foto, out porRuta, out porArtista);
                else ix = RocolaOsB2Construye(foto, textos, out porRuta, out porArtista);
                ix.ArmaSuyas();   // (la 59, rend-pantalla-3) aqui y no en la primera tecla
                if (RocolaOsO65Va) { ix.Artista65("a", false); RocolaOsO65CuentaAutores(ix); }   // (la 65) los artistas por nombre, y la cancion de cada autor que mas hay
                int[] marca = new int[foto.Length];
                lock (rocolaOsB2Lista)   // (comprobar la version y publicar, de una vez: mira RocolaOsBuscador2Invalida)
                {
                    if (ver != Volatile.Read(ref rocolaOsB2Ver)) return;   // (XP rehizo el suyo otra vez mientras tanto: este ya no vale)
                    rocolaOsB2Items = foto; rocolaOsB2Ix = ix; rocolaOsB2PorRuta = porRuta; rocolaOsB2PorArtista = porArtista;
                    rocolaOsB2FamaMs = 0; rocolaOsB2FamaCuentas = -1; rocolaOsB2FamaOtro = null; rocolaOsB2FamaDe = null; rocolaOsB2FamaHechaIx = null;
                    rocolaOsB2Marca = marca; rocolaOsB2Sello = 0;
                    rocolaOsB2Listo = true;
                    RocolaOsBuscador2.PonLocal(ix);
                }
                long ms = (long)((System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency);
                RocolaOs.Apunta(RocolaOsBuscador2.Funcion, "el indice del buscador nuevo: " + ix.N + " cosas, " + ix.NPal + " palabras, " + ms + " ms" + (leido ? " (leido ya armado del disco)" : "") + ", unos "
                    + (ix.Bytes() / 1048576.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " MB");
                RocolaOsBuscador2Dic.Mira();   // (y de paso el catalogo, para que sugerir no espere al primer uso)
                // (la 59, rend-pantalla-3) la fama, hecha antes de que alguien escriba (en la pantalla: es la que tiene las cuentas)
                RocolaOs.Encarga("buscador2-fama", delegate { if (rocolaOsB2Listo && ReferenceEquals(rocolaOsB2Ix, ix)) RocolaOsB2Fama(ix, false); });
                // (d60) y se guarda para la proxima vez (al final: ya se puede buscar). Armado de la copia, es el de su clave; armado de la biblioteca viva, solo si no cambio
                bool copiado = textos != null; textos = null;
                if (!leido && clave != null && ver == Volatile.Read(ref rocolaOsB2Ver) && (copiado || RocolaOsB2Clave(foto, null).AsSpan().SequenceEqual(clave))) RocolaOsBuscador2Musica.Guarda(guardado, clave, ix);
                // (la 68) tus artistas para lo de Spotify, ya contados (con el indice listo y sin retrasarlo); la pantalla los toma cuando las listas ya estan publicadas
                try { if (fotoDiscos != null && RocolaOsB2EsperaListas(ver)) RocolaOsSpTuyosAdelanta(fotoDiscos, tusDiscos); } catch (Exception ex) { RocolaOs.Falla(RocolaOsBuscador2.Funcion, "contar tus artistas de antemano (se cuentan al pedirlos)", ex); }
                // (la 68) y al final de todo, el desempate por nombre ya ordenado (mientras tanto se comparan los nombres, como antes)
                try { RocolaOsB2Ordena(ix, foto, porRuta, ver); } catch (Exception ex) { RocolaOs.Falla(RocolaOsBuscador2.Funcion, "ordenar los nombres (se comparan al buscar)", ex); }
            });
        }

        // el indice del motor de XP (la foto de searchIndex): artistas, discos y canciones con su artista, su disco y su genero
        private static B2Indice RocolaOsB2Construye(SearchItem[] foto, out Dictionary<string, int> porRuta, out Dictionary<string, int> porArtista)
        { return RocolaOsB2Construye(foto, null, out porRuta, out porArtista); }
        private static B2Indice RocolaOsB2Construye(SearchItem[] foto, RocolaOsB2Textos[] copia, out Dictionary<string, int> porRuta, out Dictionary<string, int> porArtista)
        {
            B2Indice.Armador a = new B2Indice.Armador();
            // (la 55, P2) lo normalizado de un genero, un artista y un disco se recuerda: sale una vez por nombre y no una por cancion (Normaliza da siempre lo mismo para el
            // mismo texto). (d60) los textos salen de RocolaOsB2Crudas, de donde sale tambien la clave del indice guardado
            Dictionary<string, string> normGen = new Dictionary<string, string>(StringComparer.Ordinal), normArt = new Dictionary<string, string>(StringComparer.Ordinal), normDisco = new Dictionary<string, string>(StringComparer.Ordinal);
            Func<Dictionary<string, string>, string, string> memo = delegate (Dictionary<string, string> m, string t)
            {
                if (t == null) return null;
                string r; if (!m.TryGetValue(t, out r)) { r = MotorBusqueda.Normaliza(t); m[t] = r; }
                return r;
            };
            RocolaOsB2Crudas c = new RocolaOsB2Crudas(); int n = foto.Length; string[] duenos = new string[n];
            Dictionary<string, int> artistas = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            // las cosas, en el orden del indice de XP (su numero es el de la cosa); el dueno (el artista) de cada disco y cancion se pone despues
            for (int i = 0; i < n; i++)
            {
                if (copia == null) c.De(foto[i]); else c.Pon(copia[i]);
                int k = c.Clase;
                string f0 = c.F0 == null ? null : k == 1 ? memo(normDisco, c.F0) : MotorBusqueda.Normaliza(k == 2 ? RocolaOsB2QuitaPista(c.F0) : c.F0);
                a.Agrega(k < 0 || k > 2 ? 2 : k, 0f, true, f0, memo(normArt, c.F1), memo(normDisco, c.F2), memo(normGen, c.F3));
                duenos[i] = c.F1;
                if (k == 0 && !string.IsNullOrEmpty(c.F0) && !artistas.ContainsKey(c.F0)) artistas[c.F0] = i;
            }
            for (int i = 0; i < n; i++) { int d; if (!string.IsNullOrEmpty(duenos[i]) && artistas.TryGetValue(duenos[i], out d)) a.PonDueno(i, d); }
            B2Indice ix = a.Cierra();
            RocolaOsB2Nombres(ix, foto, out porRuta, out porArtista);
            return ix;
        }
        // (d60: aparte, para el indice armado y para el leido) lo que sale siempre de la biblioteca de ahora: donde esta cada cancion y cada artista, y los nombres que se ven
        private static void RocolaOsB2Nombres(B2Indice ix, SearchItem[] foto, out Dictionary<string, int> porRuta, out Dictionary<string, int> porArtista)
        {
            porRuta = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            porArtista = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < foto.Length; i++)
            {
                SearchItem si = foto[i]; int k = si.Kind;
                if (k == 0 && !string.IsNullOrEmpty(si.Display) && !porArtista.ContainsKey(si.Display)) porArtista[si.Display] = i;
                if (k == 2 && si.TrackRef != null && !string.IsNullOrEmpty(si.TrackRef.Path) && !porRuta.ContainsKey(si.TrackRef.Path)) porRuta[si.TrackRef.Path] = i;
            }
            ix.NombreDe = delegate (int i) { return RocolaOsB2Nombre(foto[i]); };
            ix.DeDe = delegate (int i)
            {
                SearchItem si = foto[i];
                // (la 59) en un disco de varios, quien canta lo que diga su archivo (ya leido al abrir: RocolaOs.Dudas59b.cs), no «Varios»
                return si.Kind == 1 && si.AlbumRef != null ? si.AlbumRef.Artist : si.Kind == 2 && si.TrackRef != null ? (RocolaOsD59b.Va ? RocolaOsD59b.De(si.TrackRef.Path) : null) ?? si.TrackRef.Artist : null;
            };
        }
        // el nombre de una cosa como se muestra: el artista, el disco o el titulo de la cancion (sin su numero de pista)
        private static string RocolaOsB2Nombre(SearchItem si)
        {
            if (si.Kind == 0) return si.Display;
            if (si.Kind == 1) return si.AlbumRef != null ? si.AlbumRef.Name : si.Display;
            if (si.TrackRef == null) return si.Display;
            string n = RocolaOsB2QuitaPista(si.TrackRef.Title ?? "").Trim(); RocolaOsT59SinCero(ref n);   // (la 59) tambien «08 Titulo», sin guion, como en las tarjetas
            return n;
        }
        // «03 - Titulo» -> «Titulo» (lo mismo que hace XP con el numero de pista al buscar: MotorBusqueda.PrefijoPista)
        internal static string RocolaOsB2QuitaPista(string t)
        {
            if (!MotorBusqueda.PrefijoPista(t)) return t;
            int i = 0;
            while (i < t.Length && char.IsWhiteSpace(t[i])) i++;
            if (i < t.Length && t[i] == '-') i++;
            while (i < t.Length && t[i] >= '0' && t[i] <= '9') i++;
            while (i < t.Length && char.IsWhiteSpace(t[i])) i++;
            if (i < t.Length) i++;          // el signo de despues del numero
            while (i < t.Length && char.IsWhiteSpace(t[i])) i++;
            return i < t.Length ? t.Substring(i) : t;
        }

        // LO PEDIDO, llevado a la fama de cada cosa (0 a 150): 30 x log2(1 + veces), como lo hacia Popular() del buscador flexible del programa retirado.
        // Una cancion: sus veces (y las de la semana, doble) mas un cuarto de lo de su artista; un artista: sus veces y las de la semana de sus canciones;
        // un disco: la mitad de lo de su artista.
        private static float RocolaOsB2Pop(int n) { return n <= 0 ? 0f : Math.Min(150f, 30f * (float)Math.Log(1.0 + n, 2.0)); }
        private int[] rocolaOsB2ApoyoC, rocolaOsB2ApoyoS, rocolaOsB2ApoyoA, rocolaOsB2ApoyoAS;   // (R4) apoyo de RocolaOsB2Fama
        private int[] rocolaOsB2Marca; private int rocolaOsB2Sello;                              // (R4) cuales cosas ya van en la lista de aciertos (sin recorrerla)
        // (6-12-2026, la 53, A5) el buscador abierto o una de sus paredes: el indice de lo aprendido de Spotify espera a que se cierre (lo lee otro hilo)
        internal bool RocolaOsBuscadorEnUso { get { return System.Threading.Volatile.Read(ref searchOpen) || System.Threading.Volatile.Read(ref rocolaOsSpPared) != null; } }
        // (6-12-2026, la 53, A4) LA FAMA SIN UN ARREGLO NUEVO POR RECALCULO: con las 128 000 cosas del bar eran 512 KB del monton de objetos grandes en plena tecla. Ahora dos
        // arreglos se turnan: se escribe en el que se retiro la vez anterior y se publica en ix.Fama. Quien lee la fama (la busqueda de la tecla y la de las sugerencias, en
        // otro hilo, bajo el cerrojo del indice) lee siempre el publicado; por si una busqueda larga guardo el de antes, el retirado solo se reusa si lleva 5 s o mas fuera
        // (si no, uno nuevo, como antes) y solo del mismo indice. Los numeros son los mismos (cada casilla se escribe entera).
        // (la 59, rend-pantalla-3) con que cuentas se hizo la ultima fama: si a los 15 s nada cambio, no se rehace
        private long rocolaOsB2FamaHuella; private B2Indice rocolaOsB2FamaHechaIx;
        private static long RocolaOsB2Huella(Dictionary<string, int> d)
        {
            if (d == null) return 0;
            long h = d.Count;
            foreach (KeyValuePair<string, int> kv in d) unchecked { h += (((long)kv.Key.GetHashCode() << 32) ^ (uint)kv.Value) * -7046029254386353131L; }
            return h;
        }
        private float[] rocolaOsB2FamaOtro; private B2Indice rocolaOsB2FamaDe; private long rocolaOsB2FamaRetiroMs;
        internal const long RocolaOsB2FamaRetiroMinMs = 5000;
        internal static long RocolaOsB2FamaNuevos, RocolaOsB2FamaReusados;   // (pruebas y medidas)
        private void RocolaOsB2Fama(B2Indice ix, bool fuerza)
        {
            long ahora = Environment.TickCount64;
            Dictionary<string, int> porRuta = rocolaOsB2PorRuta, porArtista = rocolaOsB2PorArtista;   // (la 53, B3: locales; Invalida puede soltar los campos)
            if (porRuta == null || porArtista == null) return;
            int cuentas = songCounts.Count * 31 + artistCounts.Count;
            if (!fuerza && ahora - rocolaOsB2FamaMs < 15000 && cuentas == rocolaOsB2FamaCuentas) return;
            rocolaOsB2FamaMs = ahora; rocolaOsB2FamaCuentas = cuentas;
            Dictionary<string, int> sem = null;
            try { sem = RocolaOs.Activo ? RocolaOsCuentaTop(songCounts) : null; } catch { sem = null; }
            long huella = unchecked(RocolaOsB2Huella(songCounts) + 3 * RocolaOsB2Huella(artistCounts) + 7 * RocolaOsB2Huella(ReferenceEquals(sem, songCounts) ? null : sem));
            if (!fuerza && ReferenceEquals(rocolaOsB2FamaHechaIx, ix) && huella == rocolaOsB2FamaHuella) return;
            rocolaOsB2FamaHechaIx = null;
            int N = ix.N;
            // (2-12-2026, R4) los cuatro arreglos de apoyo se reusan (con mas de 21 250 cosas cada uno pasa de 85 000 bytes y caia en el monton de objetos grandes en cada refresco, cada
            // 15 s al teclear); `f`, que se publica en ix.Fama y otro hilo lee, se turna con el de antes (la 53, A4: ver rocolaOsB2FamaOtro)
            if (rocolaOsB2ApoyoC == null || rocolaOsB2ApoyoC.Length < N)
            { rocolaOsB2ApoyoC = new int[N]; rocolaOsB2ApoyoS = new int[N]; rocolaOsB2ApoyoA = new int[N]; rocolaOsB2ApoyoAS = new int[N]; }
            else { Array.Clear(rocolaOsB2ApoyoC, 0, N); Array.Clear(rocolaOsB2ApoyoS, 0, N); Array.Clear(rocolaOsB2ApoyoA, 0, N); Array.Clear(rocolaOsB2ApoyoAS, 0, N); }
            int[] cancion = rocolaOsB2ApoyoC, semanaC = rocolaOsB2ApoyoS, artistaN = rocolaOsB2ApoyoA, artistaSem = rocolaOsB2ApoyoAS;
            foreach (KeyValuePair<string, int> kv in songCounts) { int i; if (porRuta.TryGetValue(kv.Key, out i)) cancion[i] = kv.Value; }
            foreach (KeyValuePair<string, int> kv in artistCounts) { int i; if (porArtista.TryGetValue(kv.Key, out i)) artistaN[i] = kv.Value; }
            if (sem != null && !ReferenceEquals(sem, songCounts))
                foreach (KeyValuePair<string, int> kv in sem)
                {
                    int i; if (!porRuta.TryGetValue(kv.Key, out i)) continue;
                    semanaC[i] = kv.Value;
                    int d = ix.Dueno[i]; if (d >= 0) artistaSem[d] += kv.Value;
                }
            float[] f = rocolaOsB2FamaOtro;
            if (f == null || f.Length != N || !ReferenceEquals(rocolaOsB2FamaDe, ix) || ahora - rocolaOsB2FamaRetiroMs < RocolaOsB2FamaRetiroMinMs) { f = new float[N]; RocolaOsB2FamaNuevos++; }
            else RocolaOsB2FamaReusados++;
            rocolaOsB2FamaOtro = null;
            for (int i = 0; i < N; i++)
            {
                int d = ix.Dueno[i];
                if (ix.Tipo[i] == 0) f[i] = RocolaOsB2Pop(artistaN[i] + 2 * artistaSem[i]);
                else if (ix.Tipo[i] == 2)
                {
                    float de = d >= 0 ? RocolaOsB2Pop(artistaN[d] + 2 * artistaSem[d]) : 0f;
                    f[i] = Math.Min(150f, RocolaOsB2Pop(cancion[i] + 2 * semanaC[i]) + 0.25f * de);
                }
                else f[i] = d >= 0 ? RocolaOsB2Pop(artistaN[d] / 2 + artistaSem[d]) : 0f;
            }
            float[] retirado = ix.Fama;
            Interlocked.Increment(ref ix.FamaVer); ix.Fama = f; Interlocked.Increment(ref ix.FamaVer);   // (antes y despues: lo buscado a media fama no se guarda, RocolaOsBuscador2.BuscaLoTuyo)
            rocolaOsB2FamaHuella = huella; rocolaOsB2FamaHechaIx = ix;
            if (retirado != null && !ReferenceEquals(retirado, f)) { rocolaOsB2FamaOtro = retirado; rocolaOsB2FamaDe = ix; rocolaOsB2FamaRetiroMs = ahora; }
        }

        // g660: las 40 mejores de lo escrito en res. false si el motor nuevo no manda (apagado, sin ROCOLA_OS, el indice sin listo o ya viejo): XP hace lo suyo
        private bool RocolaOsBuscador2Calcula(string query, List<SearchItem> res)
        {
            rocolaOsB2Hizo = false; rocolaOsB2Mando = false;
            if (!RocolaOs.Activo || !rocolaOsB2Listo) return false;
            B2Indice ix = rocolaOsB2Ix; SearchItem[] items = rocolaOsB2Items;
            if (ix == null || items == null || items.Length != searchIndex.Count || (items.Length > 0 && (!ReferenceEquals(items[0], searchIndex[0]) || !ReferenceEquals(items[items.Length - 1], searchIndex[items.Length - 1])))) return false;
            if (!RocolaOsBuscador2.Activa) return false;
            try
            {
                long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                B2Consulta c = RocolaOsBuscador2.Prepara(query);
                if (c.Vacio) return false;
                RocolaOsB2Fama(ix, false);
                B2Analisis an = RocolaOsBuscador2.BuscaLoTuyo(ix, c, RocolaOsB2Pide);   // (la 67, tercera vuelta) si el hilo «buscador-interpreta» ya lo busco, eso mismo
                RocolaOsPlan65 plan = null;
                if (RocolaOsO65Va) plan = RocolaOsO65Planea(query, ix, ref c, ref an);   // (la 65) palabras de tipo y dos nombres (RocolaOs.Orden65.cs)
                rocolaOsO65Plan = plan;
                // el orden: lo que casa mejor (B5); si lo escrito es un artista, primero el y enseguida sus canciones mas pedidas (B6)
                int artista, fijas; int[] orden = RocolaOsBuscador2.ListaFinal(ix, c, an, RocolaOsB2Mostrar, out artista, out fijas);
                rocolaOsB2Filas.Clear();
                for (int i = 0; i < orden.Length; i++)
                {
                    SearchItem si = items[orden[i]]; res.Add(si);
                    // sus puntos: los de la lista de las mejores; una fija que no caso con lo escrito (una cancion del artista) lleva los de su artista
                    B2Fila f = new B2Fila { Fija = i < fijas, Puesto = i };
                    bool tiene = false;
                    for (int k = 0; k < an.Top.Length; k++) if (an.Top[k].It == orden[i]) { f.Rel = an.Top[k].Rel; f.Pts = an.Top[k].Pts; tiene = true; break; }
                    if (!tiene && an.HayArtistaCerca && an.ArtistaCerca.It == orden[i]) { f.Rel = an.ArtistaCerca.Rel; f.Pts = an.ArtistaCerca.Pts; tiene = true; }
                    if (!tiene && i > 0 && i < fijas) { B2Fila a0; if (rocolaOsB2Filas.TryGetValue(items[orden[0]], out a0)) { f.Rel = a0.Rel; f.Pts = a0.Pts; } }
                    for (int k = 0; k < an.Top.Length; k++) if (an.Top[k].It == orden[i]) { f.Faltan = an.Top[k].Faltan; break; }
                    rocolaOsB2Filas[si] = f;
                }
                // todos los aciertos: lo que dice la casilla («N resultados») y lo que leen las mezclas (lastMatches.Count)
                rocolaOsB2Lista.Clear();
                if (rocolaOsB2Lista.Capacity < an.NTodos) rocolaOsB2Lista.Capacity = an.NTodos;
                for (int i = 0; i < an.NTodos; i++) rocolaOsB2Lista.Add(items[an.Todos[i]]);
                if (artista >= 0)   // (sus canciones y el van aunque no casaran con lo escrito: el total las cuenta)
                {
                    // (2-12-2026, R4) antes: Contains en la lista de aciertos por cada una de las 40 (hasta ~1-2 ms por tecla con miles de aciertos); ahora, una marca por cosa con el
                    // numero de esta busqueda (la lista lleva cada cosa una sola vez, asi que «estar en la lista» es «estar marcada»)
                    if (rocolaOsB2Marca == null || rocolaOsB2Marca.Length < items.Length) { rocolaOsB2Marca = new int[items.Length]; rocolaOsB2Sello = 0; }
                    if (++rocolaOsB2Sello == int.MaxValue) { Array.Clear(rocolaOsB2Marca, 0, rocolaOsB2Marca.Length); rocolaOsB2Sello = 1; }
                    int sello = rocolaOsB2Sello;
                    for (int i = 0; i < an.NTodos; i++) rocolaOsB2Marca[an.Todos[i]] = sello;
                    for (int i = 0; i < orden.Length; i++) if (rocolaOsB2Marca[orden[i]] != sello) { rocolaOsB2Marca[orden[i]] = sello; rocolaOsB2Lista.Add(items[orden[i]]); }
                }
                if (plan != null) RocolaOsO65Aplica(plan, ix, items, c, an, res, orden, fijas);   // (la 65) el orden nuevo y el filtro
                rocolaOsB2Hizo = true; rocolaOsB2Mando = true;
                RocolaOsBuscador2.Midio((System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency, c.Texto, an.Total);
                return true;
            }
            catch (Exception ex)
            {
                RocolaOs.Falla(RocolaOsBuscador2.Funcion, "buscar", ex);
                res.Clear(); rocolaOsB2Hizo = false; rocolaOsB2Mando = false; rocolaOsB2Filas.Clear();
                return false;   // (lo de XP, con res vacia como la dejo antes de llamar)
            }
        }

        // g664: PARA LAS PRUEBAS. Con ROCOLA_BUSCADOR2_VUELCA=archivo, apunta (una linea por busqueda: «consulta<TAB>cuantas<TAB>Tipo:Nombre;;Tipo:Nombre...») la lista de
        // resultados que quedo, con la funcion encendida o apagada y tambien sin ROCOLA_OS: asi la bateria compara «las mismas 40 y en el mismo orden» de XP y del buscador
        // apagado. Sin la variable (lo de siempre) no hace nada: se lee una sola vez.
        private static string rocolaOsB2VuelcaRuta; private static bool rocolaOsB2VuelcaLeida;
        private void RocolaOsBuscador2Vuelca(string query)
        {
            if (!rocolaOsB2VuelcaLeida) { rocolaOsB2VuelcaLeida = true; try { rocolaOsB2VuelcaRuta = Environment.GetEnvironmentVariable("ROCOLA_BUSCADOR2_VUELCA"); } catch { } }
            if (string.IsNullOrEmpty(rocolaOsB2VuelcaRuta)) return;
            try
            {
                List<SearchItem> r = searchOverlay.Results;
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                sb.Append(query).Append('\t').Append(r == null ? 0 : r.Count).Append('\t');
                if (r != null) for (int i = 0; i < r.Count; i++) { if (i > 0) sb.Append(";;"); sb.Append(r[i].Kind).Append(':').Append(r[i].Display); }
                sb.Append('\n');
                System.IO.File.AppendAllText(rocolaOsB2VuelcaRuta, sb.ToString());
            }
            catch { }
        }

        // g661: lo que queda en lastMatches (null si el motor nuevo no hizo la busqueda)
        private List<SearchItem> RocolaOsBuscador2Aciertos()
        {
            if (!rocolaOsB2Hizo) { rocolaOsB2Mando = false; rocolaOsF65 = F65Todo; return null; }   // (nada escrito: tampoco mando el motor)
            rocolaOsB2Hizo = false;
            return rocolaOsB2Lista;
        }
    }
}
#endif
