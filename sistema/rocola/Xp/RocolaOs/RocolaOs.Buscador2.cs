// EL BUSCADOR NUEVO, EL MOTOR (Rocola OS; rediseno del buscador del 1-12-2026, sistema/rocola/Xp/REDISENO_BUSCADOR/PROPUESTA.md, B1-B8; encargo M):
// el algoritmo aprobado de maqueta-fuentes/motor.js hecho codigo de la rocola, sin dibujo. Funcion «buscador2» (rocola_os.txt, buscador2=, ENCENDIDA de
// fabrica, sin mando en Ctrl+F3: no es una opcion visual; vale al siguiente arranque). Apagada, o sin ROCOLA_OS, la busqueda del disco es la de XP bit
// a bit (RecomputeResults).
//
// LAS REGLAS (las de motor.js, con sus pesos): B1 faltas (1 en palabras de 4 a 6 letras, 2 en las de 7 o mas; cambiar, de mas, de menos, voltear dos
// vecinas; aunque haya aciertos literales), B2 como suena (la clave del espanol y la del «ingles como se oye»), B3 la ultima palabra vale como
// principio, las palabras vacias no cuentan en contra, con 3 o mas palabras importantes bastan 2 de cada 3 (rebaja 0,72), pegadas («losbukis»), B4
// apodos (RocolaOs.Buscador2Apodos.cs), B5 el orden: relevancia x 1000 + fama/pedidos (0 a 150) + 25 si es tuyo + 40 si es artista, B6 si lo escrito
// es un artista: primero su tarjeta y sus canciones mas pedidas. Ademas cuentan el DISCO (0,6) y el GENERO (0,55) de una cancion, y el genero de un
// artista o un disco. Los pesos de cada campo: nombre 1, artista 0,9, disco 0,6, genero 0,55.
//
// LO QUE CAMBIA RESPECTO A motor.js (y por que):
//   - Los discos puntuan como una cancion cuyo titulo es el nombre del disco (motor.js solo tiene artistas y canciones).
//   - Los campos disco y genero (motor.js: solo el genero de un artista, y nada para las canciones).
//   - La fama de una cosa del disco sale de lo pedido (RocolaOs.Buscador2Form.cs), no de un dato fijo.
//   - Un apodo que ya va escrito en su forma completa no se aplica dos veces (los tigres del norte).
//   - Mas de 8 palabras escritas: solo cuentan las 8 primeras. Mas de 60 palabras en una cosa: solo las primeras de cada campo.
//   - El empate de puntos lo gana el artista, luego el disco, luego la cancion y luego el nombre (motor.js: el orden de la lista).
//
// COMO SE USA (la API, para el buscador de portadas y lo de Spotify; todo en la clase RocolaOsBuscador2):
//   Interpreta(string escrito) -> B2Interpretacion
//       Limpio       lo escrito sin acentos, signos ni mayusculas;
//       Buscado      lo que se busco (Limpio con el apodo aplicado);   Apodo   el nombre de verdad que puso un apodo, o null;
//       Corregido    el nombre de verdad si lo escrito no casa tal cual con nada pero se parece a algo conocido, si no, null;
//       Artista      el nombre del artista (con sus mayusculas y acentos) si lo escrito es un artista conocido, si no, null;
//       ParaSpotify  lo que conviene mandarle a Spotify: el artista o lo corregido cuando hay confianza (la regla de «correccion» de motor.js), y si no,
//                    lo escrito con su apodo;
//       Sugerencias  hasta 5 {Texto, Tipo (0 artista, 1 disco, 2 cancion), De}: artistas primero (3 como mucho) y una cancion o disco solo si lo
//                    escrito caso con su NOMBRE. Siempre un arreglo (vacio si no hay).
//     Se contesta en el momento con lo ultimo que se calculo para ese texto (guarda las ultimas 16); si no, se calcula: la biblioteca del disco y lo
//     aprendido en unos 0,1 a 1 ms y el catalogo abierto en unos pocos ms (mira RocolaOs.Buscador2Prueba.cs: «interpreta ... ms» en la salida de la
//     orden de prueba). Desde cualquier hilo (cada indice se cierra mientras busca: lo mas que espera es lo que tarda la otra busqueda). Nunca lanza.
//   Puntua(string escrito, B2Cosa[] cosas) -> B2Puntos[]     (y la de una sola cosa)
//       Para lo de fuera del indice (lo que contesta Spotify): B2Cosa {Tipo 0 artista/1 disco/2 cancion, Titulo (el nombre del artista si Tipo 0),
//       Artista, Disco, Genero, Puesto (0 es el primero de la respuesta de Spotify: hace de fama, que Spotify ya no da), Tuyo}. Devuelve para cada una
//       {Casa, Relevancia (0 a 1,x), Puntos, Exacto} con LA MISMA cuenta que lo del disco (los mismos puntos: relevancia x 1000 + fama + 25 si Tuyo + 40
//       si es artista; la fama de una de Spotify es max(30, 150 - 12 x Puesto)). Lo dudoso lo quita quien mezcla: Relevancia < la de la mejor - B2.Dudoso
//       y no Exacto. Los puntos de lo del disco son los de la lista de resultados (RocolaOs.Buscador2Form.cs), asi que se pueden ordenar juntos.
//   Aprende(B2Aprendido[] nombres)
//       Lo que Spotify contesto (artistas, discos y canciones con su artista) para que el diccionario sugiera y corrija con ello: EN MEMORIA, como
//       mucho 7 dias y 20 000 nombres (lo mas viejo sale primero); nada se escribe al disco (de eso se ocupa quien llame). Vale a los pocos segundos.
//   Form1.RocolaOsBuscador2Fila(SearchItem, out B2Fila) (RocolaOs.Buscador2Form.cs)
//       Lo que el motor dijo de cada tarjeta del disco de la ULTIMA busqueda (las que dejo en la lista de resultados): {Rel, Pts, Fija, Puesto}. Fija: va
//       delante por B6 (lo escrito es un artista: el y sus canciones mas pedidas), sin mirar sus puntos; Puesto: su lugar en la lista del motor. Con
//       esto quien mezcla lo de Spotify (Puntua) pone todo en un solo orden: las fijas delante en su orden y lo demas por Pts. false si esa tarjeta no
//       es de la ultima busqueda del motor (la puso otro: la letra, un atajo) o si la busqueda la hizo XP (Form1.RocolaOsBuscador2Mando dice cual).
//   Dudoso = 0,42 (el margen de motor.js: una cosa con relevancia menor que la mejor menos esto no cuenta si no casa literal).
//   Fuentes del diccionario: la biblioteca del disco (el mismo indice de los resultados), el CATALOGO ABIERTO de la pared (RocolaOsPgDescarga.Actual:
//   solo sugiere y corrige, nunca es un resultado; se indexa en un hilo de fondo, sin copiar sus nombres: leen del mismo byte[] del catalogo) y lo
//   aprendido. Si el catalogo no esta bajado, sin el.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal struct B2Cosa
    {
        internal int Tipo; internal string Titulo, Artista, Disco, Genero; internal int Puesto; internal bool Tuyo;
    }
    internal struct B2Puntos { internal bool Casa; internal double Relevancia, Puntos; internal bool Exacto; internal bool Faltan; }
    internal struct B2Aprendido { internal int Tipo; internal string Nombre, De, Disco; }
    internal struct B2Sugerencia { internal string Texto, De; internal int Tipo; }
    internal struct B2Fila { internal double Rel, Pts; internal bool Fija; internal int Puesto; internal bool Faltan; }
    internal sealed class B2Interpretacion
    {
        internal string Limpio = "", Buscado = "", Apodo, Corregido, Artista, ParaSpotify = "";
        internal B2Sugerencia[] Sugerencias = new B2Sugerencia[0];
    }

    internal static class RocolaOsBuscador2
    {
        internal const string Funcion = "buscador2";
        internal const double Dudoso = 0.42;
        internal const int MaxSugerencias = 5;
        internal const int MinCatalogo = 3;   // el catalogo abierto solo ayuda a sugerir y corregir desde 3 letras

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = Funcion,
                Que = "el buscador nuevo: faltas, como suena, apodos, el orden por lo pedido y el diccionario para sugerir y corregir (rediseno del 1-12-2026)",
                DeFabrica = true,
                Arranca = f => RocolaOsBuscador2Apodos.CreaEjemplo(),
                Vivo = (f, sb) => Vivo(sb),
                AlCerrar = (f, razon) => { if (Interlocked.Read(ref Busquedas) > 0) RocolaOs.Apunta(Funcion, "hizo " + Interlocked.Read(ref Busquedas) + " busquedas; la ultima «" + UltimaConsulta + "» con " + UltimoTotal + " aciertos en " + F3(UltimaMs) + " ms; la mas lenta " + F3(Interlocked.Read(ref BusquedasMax) / 1000.0) + " ms"); },
            });
            RocolaOsOrdenes.Si("--prueba-buscador2", RocolaOsBuscador2Prueba.Prueba);
        }
        // Si el buscador nuevo manda en esta sesion (la funcion encendida con ROCOLA_OS). Barato y desde cualquier hilo.
        internal static bool Activa { get { return RocolaOs.Activo && RocolaOs.Encendida(Funcion); } }

        // ---------- los indices ----------
        // LOS DE LAS PRUEBAS (que corren dentro de un inicializador, sin otros hilos): se arma todo en el momento
        internal static bool Sincrono;
        private static B2Indice local, cat, apr;
        internal static B2Indice Local { get { return Volatile.Read(ref local); } }
        internal static B2Indice Catalogo { get { return Volatile.Read(ref cat); } }
        internal static B2Indice Aprendido { get { return Volatile.Read(ref apr); } }
        private static int generacion;       // sube cada vez que cambia algun indice: lo recordado de Interpreta ya no vale
        internal static void PonLocal(B2Indice ix) { Volatile.Write(ref local, ix); Interlocked.Increment(ref generacion); Volatile.Write(ref hecha, null); RocolaOsBuscaPegado.Olvida(ix); }
        internal static void PonCatalogo(B2Indice ix) { Volatile.Write(ref cat, ix); Interlocked.Increment(ref generacion); }
        internal static void PonAprendido(B2Indice ix) { Volatile.Write(ref apr, ix); Interlocked.Increment(ref generacion); }
        // (2-12-2026, R5) la generacion lleva ademas «lo de Spotify no va a contestar» (sin red o frenada): al cambiar, lo recordado de Interpreta y los paneles de sugerencias ya no valen
        internal static int Generacion { get { return (Volatile.Read(ref generacion) << 1) | (SoloBiblioteca ? 1 : 0); } }
        // (2-12-2026, R5) CON LA API DE SPOTIFY SIN RED O FRENADA (el 429), o con la llave rechazada, sugerir y corregir salen SOLO de la biblioteca: el catalogo abierto y lo aprendido de
        // Spotify llevan a artistas y discos que no se van a poder abrir («¿Quisiste decir? Bronco» y una lista vacia). Con la API bien, como siempre.
        internal static bool? SoloBibliotecaPrueba;   // (las pruebas: fuerza el estado sin tocar la API)
        internal static bool SoloBiblioteca
        {
            get
            {
                bool? f = SoloBibliotecaPrueba; if (f.HasValue) return f.Value;
                return RocolaOsSpotifyCatalogoApi.SinRed || RocolaOsSpotifyCatalogoApi.Frena || RocolaOsSpotifyCatalogoApi.Rechazada
                    || !RocolaOsSpDisp.Disponible;   // (4-12-2026, SV) y con Spotify no disponible (Soloist sordo o sin sesion), con su margen de 2 s: sugerir solo lo que se puede pedir
            }
        }

        // lo escrito, ya preparado (limpio y con apodo)
        internal static B2Consulta Prepara(string escrito)
        {
            string limpio = MotorBusqueda.Normaliza(escrito ?? "");
            string apodo; string texto = RocolaOsBuscador2Apodos.Aplica(limpio, out apodo);
            // lo escrito todo junto («losbukis»), separado como el nombre de verdad (RocolaOs.BuscaPegado.cs)
            bool entero = true; string escritoAsi = texto; if (apodo == null) texto = RocolaOsBuscaPegado.Separa(texto, out entero);
            B2Consulta c = B2Indice.Prepara(limpio, texto, apodo);
            if (!entero) c.ParaSpotify = escritoAsi;
            return c;
        }

        // ---------- lo que se ve en /run/rocola-vivo.txt ----------
        internal static long Busquedas, BusquedasMax; internal static double UltimaMs;
        private static void Vivo(StringBuilder sb)
        {
            B2Indice l = Local, c = Catalogo;
            sb.Append("buscador2=1 local=").Append(l != null ? l.N : 0).Append(" palabras=").Append(l != null ? l.NPal : 0).Append(" catalogo=").Append(c != null ? c.N : 0)
              .Append(" busquedas=").Append(Interlocked.Read(ref Busquedas)).Append(" ultima=«").Append(UltimaConsulta ?? "").Append("» ultimo_total=").Append(UltimoTotal)
              .Append(" ultima_ms=").Append(UltimaMs.ToString("0.000", CultureInfo.InvariantCulture)).Append(" max_ms=").Append((Interlocked.Read(ref BusquedasMax) / 1000.0).ToString("0.000", CultureInfo.InvariantCulture)).Append('\n');
        }
        private static string F3(double d) { return d.ToString("0.000", CultureInfo.InvariantCulture); }
        // una busqueda de los resultados midio estos microsegundos
        internal static string UltimaConsulta; internal static int UltimoTotal;
        internal static void Midio(double ms, string consulta, int total)
        {
            UltimaConsulta = consulta; UltimoTotal = total;
            UltimaMs = ms; Interlocked.Increment(ref Busquedas);
            long us = (long)(ms * 1000);
            long m;
            while (us > (m = Interlocked.Read(ref BusquedasMax))) if (Interlocked.CompareExchange(ref BusquedasMax, us, m) == m) break;
        }

        // =========================================================== Interpreta ===========================================================
        private static readonly object cerrojoI = new object();
        private static readonly List<KeyValuePair<string, B2Interpretacion>> recientes = new List<KeyValuePair<string, B2Interpretacion>>();
        private static int recientesGen = -1;
        // (2-12-2026, R4) LO QUE SE ESTA CALCULANDO AHORA: si el hilo de las sugerencias y el de la pantalla piden lo mismo a la vez, el segundo espera (unos ms como mucho) en vez de
        // calcularlo otra vez; y la clave es el texto recortado en los dos sitios (el hilo recorta lo escrito y el de la pantalla llegaba con el texto tal cual)
        private sealed class EnCurso { internal int Gen; internal readonly ManualResetEventSlim Fin = new ManualResetEventSlim(false); }
        private static readonly Dictionary<string, EnCurso> enCurso = new Dictionary<string, EnCurso>(StringComparer.Ordinal);
        internal const int EsperaMaxMs = 10;   // lo que se espera a que otro hilo acabe lo que se iba a calcular: lo que tardaria en calcularlo (de 0,3 a 8 ms aqui; mas en la rocola)
        internal static long Esperas, Compartidas, Calculadas;   // (las pruebas y el estado) cuantas veces se espero a otro hilo, cuantas de ellas valio y cuantas consultas se calcularon de verdad
        // (las pruebas: las ordenes corren dentro del inicializador del modulo y ahi no se pueden lanzar hilos) hace como si otro hilo estuviera calculando esa consulta ahora
        internal static void PruebaPonEnCurso(string texto, bool terminada)
        {
            string clave = (texto ?? "").Trim(); int gen = Generacion;
            lock (cerrojoI)
            {
                if (recientesGen != gen) { recientes.Clear(); enCurso.Clear(); recientesGen = gen; }
                EnCurso e = new EnCurso { Gen = gen }; if (terminada) e.Fin.Set();
                enCurso[clave] = e;
            }
        }
        internal static void PruebaQuitaEnCurso(string texto) { lock (cerrojoI) enCurso.Remove((texto ?? "").Trim()); }
        internal static B2Interpretacion Interpreta(string escrito)
        {
            if (escrito == null) escrito = "";
            string clave = escrito.Trim();
            int gen = Generacion;
            EnCurso mia = null, ajena = null;
            lock (cerrojoI)
            {
                if (recientesGen != gen) { recientes.Clear(); enCurso.Clear(); recientesGen = gen; }
                for (int i = recientes.Count - 1; i >= 0; i--) if (recientes[i].Key == clave) return recientes[i].Value;
                EnCurso otro;
                if (enCurso.TryGetValue(clave, out otro) && otro.Gen == gen) ajena = otro;
                else { mia = new EnCurso { Gen = gen }; enCurso[clave] = mia; }
            }
            if (ajena != null)
            {
                Interlocked.Increment(ref Esperas);
                if (ajena.Fin.Wait(EsperaMaxMs))
                {
                    lock (cerrojoI) for (int i = recientes.Count - 1; i >= 0; i--) if (recientes[i].Key == clave) { Interlocked.Increment(ref Compartidas); return recientes[i].Value; }
                }
                // (no acabo a tiempo, o ya cambio la generacion: se calcula aqui, como siempre)
            }
            B2Interpretacion r; bool fallo = false; // LA 53 (B2): lo degradado por un fallo no se guarda en recientes
            try
            {
                Interlocked.Increment(ref Calculadas);
                try { RocolaOsBuscador2Dic.Mira(); r = InterpretaYa(clave); }
                catch (Exception ex) { fallo = true; RocolaOs.Falla(Funcion, "interpretar", ex); r = new B2Interpretacion { Limpio = MotorBusqueda.Normaliza(escrito), Buscado = MotorBusqueda.Normaliza(escrito), ParaSpotify = MotorBusqueda.Normaliza(escrito) }; }
                lock (cerrojoI)
                {
                    if (recientesGen == gen && !fallo)
                    {
                        recientes.Add(new KeyValuePair<string, B2Interpretacion>(clave, r));
                        while (recientes.Count > 16) recientes.RemoveAt(0);
                    }
                }
            }
            finally
            {
                if (mia != null)
                {
                    lock (cerrojoI) { EnCurso x; if (enCurso.TryGetValue(clave, out x) && ReferenceEquals(x, mia)) enCurso.Remove(clave); }
                    mia.Fin.Set();
                }
            }
            return r;
        }

        // LO TUYO, YA BUSCADO (la 67, tercera vuelta): la lista del buscador (RocolaOsBuscador2Calcula) e Interpreta buscan lo MISMO escrito en el MISMO indice. El primero de los
        // dos que lo hace lo deja aqui y el otro lo toma: vale solo con el mismo indice, la misma fama (su NUMERO: el arreglo se reusa y vuelve a ser el mismo con otras cuentas), la
        // misma generacion y lo mismo escrito ya limpio y con apodo (es todo lo que mira la busqueda: el espacio del final no busca otra vez). La copia de «Todos» es suya (el arreglo
        // del indice se reusa en la busqueda siguiente).
        internal sealed class B2Hecha { internal B2Indice Ix; internal int Fama, Gen; internal string Limpio, Texto; internal B2Analisis An; }
        internal static bool PruebaSinHecha; internal static B2Hecha PruebaHecha { get { return Volatile.Read(ref hecha); } }   // (--prueba-bus69: como la 67, cada quien busca lo suyo)
        private static B2Hecha hecha; private static readonly object cerrojoHecha = new object();
        internal static B2Analisis BuscaLoTuyo(B2Indice ix, B2Consulta c, int pide)
        {
            if (PruebaSinHecha) return ix.Busca(c, pide, true, -1, -1, 0, true);
            lock (cerrojoHecha)   // (dos hilos con lo mismo a la vez: el segundo espera al primero y toma lo suyo, en vez de buscarlo detras)
            {
                int gen = Generacion, fama = Volatile.Read(ref ix.FamaVer);
                B2Hecha y = Volatile.Read(ref hecha);
                if (y != null && ReferenceEquals(y.Ix, ix) && y.Fama == fama && y.Gen == gen && y.Limpio == c.Limpio && y.Texto == c.Texto) return y.An;
                B2Analisis a = ix.Busca(c, pide, true, -1, -1, 0, true);
                if (Volatile.Read(ref ix.FamaVer) == fama) Volatile.Write(ref hecha, new B2Hecha { Ix = ix, Fama = fama, Limpio = c.Limpio, Texto = c.Texto, Gen = gen, An = a });
                if (!ReferenceEquals(Local, ix)) Volatile.Write(ref hecha, null);   // (la biblioteca se rehizo mientras buscaba: que lo guardado no deje vivo el indice viejo)
                return a;
            }
        }
        private static B2Interpretacion InterpretaYa(string escrito)
        {
            B2Consulta c = Prepara(escrito);
            B2Interpretacion r = new B2Interpretacion { Limpio = c.Limpio, Buscado = c.Texto, Apodo = c.Apodo, ParaSpotify = c.ParaSpotify ?? c.Texto };
            if (c.Vacio) return r;
            List<B2Analisis> an = new List<B2Analisis>(3);
            B2Indice[] ixs = { Local, Catalogo, Volatile.Read(ref apr) };
            bool soloBiblioteca = SoloBiblioteca;   // (R5)
            for (int i = 0; i < ixs.Length; i++)
            {
                if (ixs[i] == null) continue;
                if (i > 0 && soloBiblioteca) continue;   // (R5) sin la API de Spotify, ni el catalogo abierto ni lo aprendido de Spotify: llevarian a algo que no se puede abrir
                if (i == 1 && c.Texto.Length < MinCatalogo) continue;   // (una o dos letras en el catalogo entero casan con decenas de miles: no sirve para sugerir y tarda)
                B2Analisis a = i == 0 && !PruebaSinHecha ? BuscaLoTuyo(ixs[0], c, Form1.RocolaOsB2Pide) : ixs[i].Busca(c, 0, false);
                if (a.HayMejor) an.Add(a);
            }
            if (an.Count == 0) return r;
            // --- lo mejor y el margen de lo dudoso ---
            B2Hit mejor = an[0].Mejor; bool algunExacto = false;
            foreach (B2Analisis a in an) { if (B2Indice.Mejor(a.Mejor, mejor)) mejor = a.Mejor; if (a.AlgunExacto) algunExacto = true; }
            double tope = mejor.Rel;
            // --- el artista que se esta buscando ---
            B2Hit art = default(B2Hit); bool hayArt = false;
            if (mejor.Tipo == 0 && mejor.Rel >= 0.8) { art = mejor; hayArt = true; }
            else if (mejor.Tipo != 0)
            {
                foreach (B2Analisis a in an)
                    if (a.HayArtistaCerca && a.ArtistaCerca.Pts > mejor.Pts - 120 && (!hayArt || B2Indice.Mejor(a.ArtistaCerca, art))) { art = a.ArtistaCerca; hayArt = true; }
            }
            if (hayArt && !NombreCasaTodo(art, c)) hayArt = false;
            if (hayArt) r.Artista = NombreDe(art);
            // --- la correccion: nada casa tal cual, pero algo conocido se parece ---
            if (!algunExacto && mejor.Rel >= 0.5)
            {
                string n = NombreDe(mejor);
                if (n != null && MotorBusqueda.Normaliza(n) != c.Texto) r.Corregido = n;
            }
            // --- que mandarle a Spotify ---
            if (r.Corregido != null)
            {
                r.ParaSpotify = mejor.Tipo == 0 ? r.Corregido : (DeDe(mejor) != null && DeDe(mejor).Length > 0 ? r.Corregido + " " + DeDe(mejor) : r.Corregido);
            }
            else if (r.Artista != null) r.ParaSpotify = r.Artista;   // «jose j» -> «José José»
            // --- las sugerencias: nombres enteros que completan o corrigen lo escrito ---
            List<B2Hit> arts = new List<B2Hit>(), otros = new List<B2Hit>();
            foreach (B2Analisis a in an)
            {
                foreach (B2Hit h in a.Artistas) if (h.Rel >= tope - Dudoso || h.Exacto) arts.Add(h);
                foreach (B2Hit h in a.Otros) if (h.Rel >= tope - Dudoso || h.Exacto) otros.Add(h);
            }
            arts.Sort(Compara); otros.Sort(Compara);
            HashSet<string> vistos = new HashSet<string>(StringComparer.Ordinal);
            List<B2Sugerencia> sug = new List<B2Sugerencia>(MaxSugerencias);
            int nArt = 0;
            foreach (B2Hit h in arts)
            {
                if (++nArt > 3) continue;
                string n = NombreDe(h); if (n == null) continue;
                string k = MotorBusqueda.Normaliza(n);
                if (vistos.Contains(k) || k == c.Texto) continue;
                vistos.Add(k); sug.Add(new B2Sugerencia { Texto = n, Tipo = 0 });
                if (sug.Count >= MaxSugerencias) break;
            }
            foreach (B2Hit h in otros)
            {
                if (sug.Count >= MaxSugerencias) break;
                string n = NombreDe(h); if (n == null) continue;
                string de = DeDe(h) ?? "";
                string kn = MotorBusqueda.Normaliza(n), k = kn + "|" + MotorBusqueda.Normaliza(de);
                if (vistos.Contains(k) || kn == c.Texto) continue;
                vistos.Add(k); sug.Add(new B2Sugerencia { Texto = n, Tipo = h.Tipo, De = de.Length > 0 ? de : null });
            }
            r.Sugerencias = sug.ToArray();
            return r;
        }
        private static int Compara(B2Hit a, B2Hit b) { return B2Indice.Mejor(a, b) ? -1 : B2Indice.Mejor(b, a) ? 1 : 0; }
        internal static string NombreDe(B2Hit h) { Func<int, string> f = h.Ix.NombreDe; return f != null ? f(h.It) : h.Ix.Palabras(h.It, 0); }
        internal static string DeDe(B2Hit h) { Func<int, string> f = h.Ix.DeDe; return f != null ? f(h.It) : (h.Tipo == 0 ? null : h.Ix.Palabras(h.It, 1)); }
        // cada palabra escrita casa con alguna palabra del nombre del artista (a medio escribir, como la ultima)
        internal static bool NombreCasaTodo(B2Hit h, B2Consulta c)
        {
            int desde; int n = h.Ix.Palabras0(h.It, out desde);
            for (int j = 0; j < c.Qs.Length; j++)
            {
                RocolaOsBuscador2Texto.Palabra p = new RocolaOsBuscador2Texto.Palabra(c.Qs[j], true);
                bool ok = false;
                for (int k = 0; k < n && !ok; k++) { int w = h.Ix.Pal[desde + k]; ok = RocolaOsBuscador2Texto.Casa(p, h.Ix.Txt[w], h.Ix.Son[w], h.Ix.Ing[w]) != 0; }
                if (!ok) return false;
            }
            return true;
        }

        // =========================================================== la lista de resultados ===========================================================
        // LA LISTA EN SU ORDEN FINAL (hasta `mostrar` cosas): lo que casa mejor (B5); si lo escrito es un artista (B6), primero el y enseguida sus canciones mas
        // pedidas (hasta 7), y despues lo demas. `artista`: la cosa de ese artista o -1.
        internal static int[] ListaFinal(B2Indice ix, B2Consulta c, B2Analisis an, int mostrar, out int artista) { int fijas; return ListaFinal(ix, c, an, mostrar, out artista, out fijas); }
        // `fijas`: cuantas de las primeras van fijas delante por B6 (el artista y sus canciones), sin mirar sus puntos; 0 si lo escrito no es un artista
        internal static int[] ListaFinal(B2Indice ix, B2Consulta c, B2Analisis an, int mostrar, out int artista, out int fijas)
        {
            artista = -1; fijas = 0;
            if (an == null || !an.HayMejor) return new int[0];
            int[] suyas = null;
            B2Hit m = an.Mejor, art = default(B2Hit); bool hay = false;
            if (m.Tipo == 0 && m.Rel >= 0.8) { art = m; hay = true; }
            else if (m.Tipo != 0 && an.HayArtistaCerca && an.ArtistaCerca.Pts > m.Pts - 120) { art = an.ArtistaCerca; hay = true; }
            if (hay && NombreCasaTodo(art, c)) { artista = art.It; suyas = ix.SuyasTop(artista, 7); }
            List<int> r = new List<int>(mostrar);
            if (artista >= 0)
            {
                r.Add(artista);
                for (int i = 0; i < suyas.Length && r.Count < mostrar; i++) r.Add(suyas[i]);
                fijas = r.Count;
            }
            for (int i = 0; i < an.Top.Length && r.Count < mostrar; i++)
            {
                int it = an.Top[i].It;
                if (it == artista) continue;
                if (suyas != null && Array.IndexOf(suyas, it) >= 0) continue;
                r.Add(it);
            }
            return r.ToArray();
        }

        // =========================================================== Puntua ===========================================================
        internal static B2Puntos Puntua(string escrito, B2Cosa cosa) { return Puntua(escrito, new[] { cosa })[0]; }
        internal static B2Puntos[] Puntua(string escrito, B2Cosa[] cosas)
        {
            B2Puntos[] r = new B2Puntos[cosas == null ? 0 : cosas.Length];
            if (r.Length == 0) return r;
            try
            {
                B2Consulta c = Prepara(escrito);
                if (c.Vacio) return r;
                B2Indice.Armador a = new B2Indice.Armador();
                int[] cual = new int[r.Length];
                for (int i = 0; i < r.Length; i++)
                {
                    B2Cosa x = cosas[i];
                    string f0 = MotorBusqueda.Normaliza(x.Titulo ?? "");
                    if (f0.Length == 0) { cual[i] = -1; continue; }
                    int tipo = x.Tipo < 0 ? 0 : x.Tipo > 2 ? 2 : x.Tipo;
                    float fama = (float)Math.Max(30, 150 - 12 * Math.Max(0, x.Puesto));
                    cual[i] = a.Agrega(tipo, fama, x.Tuyo, f0, tipo == 0 ? null : MotorBusqueda.Normaliza(x.Artista ?? ""), tipo == 2 ? MotorBusqueda.Normaliza(x.Disco ?? "") : null, MotorBusqueda.Normaliza(x.Genero ?? ""));
                }
                B2Indice ix = a.Cierra();
                double[] rel = new double[ix.N], pts = new double[ix.N]; bool[] casa = new bool[ix.N], exacto = new bool[ix.N], faltan = new bool[ix.N];
                ix.PuntuaCada(c, rel, pts, casa, exacto, faltan);
                for (int i = 0; i < r.Length; i++)
                    if (cual[i] >= 0 && casa[cual[i]]) r[i] = new B2Puntos { Casa = true, Relevancia = rel[cual[i]], Puntos = pts[cual[i]], Exacto = exacto[cual[i]], Faltan = faltan[cual[i]] };
            }
            catch (Exception ex) { RocolaOs.Falla(Funcion, "puntuar", ex); }
            return r;
        }

        // =========================================================== Aprende ===========================================================
        internal static void Aprende(IList<B2Aprendido> nombres)
        {
            if (nombres == null) return;
            B2Aprendido[] a = new B2Aprendido[nombres.Count]; nombres.CopyTo(a, 0);
            RocolaOsBuscador2Dic.Aprende(a);
        }
    }
}
