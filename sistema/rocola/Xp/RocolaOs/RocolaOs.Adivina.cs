// ADIVINAR QUIEN CANTA (la 59; el dueno, 22-12-2026): la estrella adivina el ARTISTA con preguntas de botones, como Akinator. SIN IA: una tabla
// (RocolaOs/Recursos/adivina.tsv) y cuentas. AQUI SOLO LA LOGICA (nada de pantalla ni ganchos): la prueba --prueba-adivina (RocolaOs.ZzAdivinaPrueba.cs).
//
// COMO LO USA LA PANTALLA:
//   1. Al abrir el menu: RocolaOsAdivina.Prepara() (lee la tabla en un hilo de fondo, una vez).
//   2. Al elegir «Adivinar»: en el hilo de la pantalla RocolaOsAdivinaFoto() y, en uno de fondo, foto.Cuentas(); luego
//      new RocolaOsAdivinaPartida(RocolaOsAdivina.Tabla, cuentas, spotifyListo, tope).
//   3. Segun partida.Estado: Pregunta -> Pregunta() y Contesta(codigo o null = «No se»); Ocho -> Ocho() y Ninguno() o el elegido; Rendida.
//      Atras() deshace un paso (false = ya no hay mas: se sale).
//   4. Para aprender: RocolaOsAdivina.Confirmo(partida, artista) al confirmar, o Rindio(partida) al rendirse, y Puso(nombre del artista) cada vez
//      que se cobre una cancion (eso falta engancharlo: va con la pantalla).
//
// LAS CUENTAS: cada artista pesa (peso de la tabla, x1,5 si esta en tu musica, un poco mas si se ha pedido o adivinado). Cada respuesta
// multiplica por lo que ese artista haria contestar (12 % de error: una mala resta, no descarta; un dato vacio reparte parejo; con varias
// letras vale cualquiera). La pregunta que sigue es la que mas separa (la informacion que da la respuesta sobre quien es).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    // LAS PREGUNTAS y sus respuestas (los codigos de la tabla). El orden no se cambia: en rocola_adivina.txt van por su nombre.
    internal static class RocolaOsAdivinaQ
    {
        internal const int Quien = 0, Musica = 1, Epoca = 2, Pais = 3, Lugar = 4, Vive = 5, Actua = 6, Sonido = 7, Nombre = 8, Cuantos = 9, Voz = 10, Familia = 11, Sombrero = 12, PaisFuera = 13;
        internal static readonly string[] Claves = { "quien", "musica", "epoca", "pais", "lugar", "vive", "actua", "sonido", "nombre", "cuantos", "voz", "familia", "sombrero", "paisfuera" };
        internal static readonly string[][] Codigos =
        {
            new[] { "h", "m", "g" },                               // hombre, mujer, grupo o duo
            new[] { "r", "n", "b", "c", "k", "p", "u" },           // ranchera, nortena y banda, balada, cumbia y tropical, rock, pop, reggaeton y rap
            new[] { "1", "2", "3", "4" },                          // antes de 1980, 80 y 90, 2000 a 2015, de 2016 para aca
            new[] { "mx", "es", "ot" },                            // Mexico, otro donde hablan espanol, los demas
            new[] { "no", "si", "ja", "ce", "su" },                // el norte, Sinaloa, Jalisco y alrededor, el centro, el sur (solo Mexico)
            new[] { "v", "m" },                                    // vive, murio
            new[] { "s", "n" },                                    // salio en peliculas o novelas
            new[] { "m", "a", "b", "g", "q", "o", "l", "t" },      // mariachi, acordeon, banda, guitarras electricas, guitarra tranquila, piano u orquesta, timbales, teclados
            new[] { "1", "l", "b", "n", "o" },                     // el nombre: una palabra, Los/Las/The, lleva Banda/Grupo/Sonora/Conjunto, nombre y apellido, otro
            new[] { "2", "3", "4", "5" },                          // cuantos son (5 = cinco o mas)
            new[] { "h", "m", "a" },                               // la voz del grupo: hombre, mujer, los dos
            new[] { "s", "n" },                                    // hijo, padre, hermano o pareja de otro cantante
            new[] { "s", "n" },                                    // sombrero
            new[] { "ES", "CO", "PR", "AR", "XX" },                // de que pais (solo si ya dijo «otro donde hablan espanol»)
        };
        internal const int Cuantas = 14;
        internal static int Indice(int q, string codigo)
        {
            string[] c = Codigos[q];
            for (int i = 0; i < c.Length; i++) if (c[i] == codigo) return i;
            return -1;
        }
    }

    internal sealed class RocolaOsAdivinaArtista
    {
        internal string Nombre, Id, Clave, Cancion;
        internal int Peso;
        internal readonly int[] Dato = new int[RocolaOsAdivinaQ.Cuantas];   // por pregunta: un bit por respuesta que le vale (0 = no se sabe)
    }

    // ---------------------------------------------------------------- LO APRENDIDO (rocola_adivina.txt): cuantas veces se contesto que, por artista y pregunta.
    // Solo cuentas: nada de quien jugo. Topes: 3 partidas por artista al dia (un cliente solo no lo echa a perder), 20 cuentas por pregunta (al pasar se
    // parten a la mitad: lo nuevo puede mas) y 1500 artistas.
    //     adivina=1
    //     artista|partidas|aaaammdd|partidas de ese dia|quien.g=3,musica.n=2
    internal sealed class RocolaOsAdivinaMemoria
    {
        internal const int PorDia = 3, TopeCuentas = 20, TopeArtistas = 1500, TopeLetras = 256 * 1024;
        internal sealed class Uno
        {
            internal int Partidas, Dia, Hoy;
            internal readonly Dictionary<int, int> N = new Dictionary<int, int>();   // pregunta * 16 + respuesta -> cuantas
        }
        internal readonly Dictionary<string, Uno> Artistas = new Dictionary<string, Uno>(StringComparer.Ordinal);

        internal Uno De(string clave) { Uno u; return clave != null && Artistas.TryGetValue(clave, out u) ? u : null; }

        // una partida confirmada. respuestas[q] = la respuesta (< 0: no se pregunto o «No se»). false: ya se llego al tope de hoy
        internal bool Apunta(string clave, int[] respuestas, DateTime ahora)
        {
            if (string.IsNullOrEmpty(clave) || clave.IndexOf('|') >= 0 || clave.IndexOf('\n') >= 0 || respuestas == null) return false;
            DateTime d = ahora.AddHours(-7);   // (el dia del negocio)
            int dia = d.Year * 10000 + d.Month * 100 + d.Day;
            Uno u;
            if (!Artistas.TryGetValue(clave, out u))
            {
                if (Artistas.Count >= TopeArtistas) QuitaElMenosJugado();
                Artistas[clave] = u = new Uno();
            }
            if (u.Dia != dia) { u.Dia = dia; u.Hoy = 0; }
            if (u.Hoy >= PorDia) return false;
            u.Hoy++; u.Partidas++;
            for (int q = 0; q < respuestas.Length && q < RocolaOsAdivinaQ.Cuantas; q++)
            {
                int o = respuestas[q];
                if (o < 0 || o >= RocolaOsAdivinaQ.Codigos[q].Length) continue;
                int k = q * 16 + o, n;
                u.N.TryGetValue(k, out n); u.N[k] = n + 1;
                Recorta(u, q);
            }
            return true;
        }
        private static void Recorta(Uno u, int q)
        {
            int total = 0, n;
            for (int o = 0; o < 16; o++) if (u.N.TryGetValue(q * 16 + o, out n)) total += n;
            if (total <= TopeCuentas) return;
            for (int o = 0; o < 16; o++) if (u.N.TryGetValue(q * 16 + o, out n)) { if (n / 2 > 0) u.N[q * 16 + o] = n / 2; else u.N.Remove(q * 16 + o); }
        }
        private void QuitaElMenosJugado()
        {
            string peor = null; Uno p = null;
            foreach (KeyValuePair<string, Uno> kv in Artistas)
                if (p == null || kv.Value.Partidas < p.Partidas || kv.Value.Partidas == p.Partidas && kv.Value.Dia < p.Dia) { peor = kv.Key; p = kv.Value; }
            if (peor != null) Artistas.Remove(peor);
        }

        internal string Texto()
        {
            List<KeyValuePair<string, Uno>> l = new List<KeyValuePair<string, Uno>>(Artistas);
            l.Sort((a, b) => { int c = b.Value.Partidas.CompareTo(a.Value.Partidas); return c != 0 ? c : string.CompareOrdinal(a.Key, b.Key); });
            StringBuilder sb = new StringBuilder("adivina=1\n"), r = new StringBuilder();
            foreach (KeyValuePair<string, Uno> kv in l)
            {
                Uno u = kv.Value;
                r.Length = 0;
                r.Append(kv.Key).Append('|').Append(u.Partidas).Append('|').Append(u.Dia).Append('|').Append(u.Hoy).Append('|');
                bool primero = true;
                List<int> ks = new List<int>(u.N.Keys); ks.Sort();
                foreach (int k in ks)
                {
                    if (!primero) r.Append(',');
                    primero = false;
                    r.Append(RocolaOsAdivinaQ.Claves[k / 16]).Append('.').Append(RocolaOsAdivinaQ.Codigos[k / 16][k % 16]).Append('=').Append(u.N[k]);
                }
                if (sb.Length + r.Length + 1 > TopeLetras) break;   // (se quedan fuera los menos jugados)
                sb.Append(r).Append('\n');
            }
            return sb.ToString();
        }

        internal static RocolaOsAdivinaMemoria Lee(string[] lineas)
        {
            RocolaOsAdivinaMemoria m = new RocolaOsAdivinaMemoria();
            if (lineas == null || lineas.Length == 0 || lineas[0].Trim() != "adivina=1") return m;
            for (int i = 1; i < lineas.Length && m.Artistas.Count < TopeArtistas; i++)
            {
                string[] c = lineas[i].Split('|');
                Uno u = new Uno();
                if (c.Length < 5 || c[0].Length == 0 || !Numero(c[1], out u.Partidas) || !Numero(c[2], out u.Dia) || !Numero(c[3], out u.Hoy)) continue;
                u.Partidas = Math.Min(u.Partidas, 100000);   // (un numero absurdo descompone las cuentas de todos)
                foreach (string par in c[4].Split(','))
                {
                    int p = par.IndexOf('.'), e = par.IndexOf('='), n;
                    if (p <= 0 || e <= p || !Numero(par.Substring(e + 1), out n) || n <= 0) continue;
                    int q = Array.IndexOf(RocolaOsAdivinaQ.Claves, par.Substring(0, p));
                    if (q < 0) continue;
                    int o = RocolaOsAdivinaQ.Indice(q, par.Substring(p + 1, e - p - 1));
                    if (o >= 0) u.N[q * 16 + o] = Math.Min(n, TopeCuentas);
                }
                m.Artistas[c[0]] = u;
            }
            return m;
        }
        private static bool Numero(string s, out int n) { return int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out n); }
    }

    // ---------------------------------------------------------------- LA TABLA: los artistas y, hechas de antemano, las probabilidades de cada respuesta
    internal sealed class RocolaOsAdivinaTabla
    {
        internal const float Error = 0.12f;   // lo que se equivoca un cliente
        // en «¿Quien canta?» casi nadie se equivoca (con 12 % salian mujeres entre las 8 de «Un hombre»)
        internal const float ErrorQuien = 0.03f;
        internal const int ValeLaTabla = 4;   // la tabla cuenta como 4 partidas frente a lo aprendido

        internal readonly List<RocolaOsAdivinaArtista> Artistas = new List<RocolaOsAdivinaArtista>();
        internal int Malos; internal string PrimerMalo = "";
        internal RocolaOsAdivinaMemoria Memoria = new RocolaOsAdivinaMemoria();
        internal float[][] Vale;     // [q][i * K + o]: lo que pesa la respuesta o si el artista es i
        internal float[][] Dice;     // lo mismo repartido entre 1: con que probabilidad contestaria o
        internal float[][] Duda;     // [q][i]: la entropia de esa reparticion
        internal int[][] Cabe;       // [q][i]: el bit de cada respuesta que la tabla (o 2 partidas o mas) le dan

        internal static RocolaOsAdivinaTabla Lee(TextReader r, RocolaOsAdivinaMemoria memoria)
        {
            RocolaOsAdivinaTabla t = new RocolaOsAdivinaTabla();
            if (memoria != null) t.Memoria = memoria;
            HashSet<string> vistos = new HashSet<string>(StringComparer.Ordinal);
            string l; int num = 0;
            while (r != null && (l = r.ReadLine()) != null)
            {
                num++;
                l = l.TrimEnd('\r');
                if (l.Length == 0 || l[0] == '#') continue;
                RocolaOsAdivinaArtista a = null;
                try { a = Renglon(l); } catch { }
                if (a == null || !vistos.Add(a.Clave)) { t.Malos++; if (t.PrimerMalo.Length == 0) t.PrimerMalo = "renglon " + num.ToString(CultureInfo.InvariantCulture); continue; }
                t.Artistas.Add(a);
            }
            t.Prepara();
            return t;
        }

        // artista, id, quien, musica, epoca, pais, vive, actua, sonido, peso, lugar, cuantos, voz, familia, sombrero, cancion (separados por tabulador)
        private static RocolaOsAdivinaArtista Renglon(string l)
        {
            string[] c = l.Split('\t');
            if (c.Length < 10) return null;
            RocolaOsAdivinaArtista a = new RocolaOsAdivinaArtista { Nombre = c[0].Trim(), Id = c[1].Trim() };
            a.Clave = Form1.RocolaOsInfArtKey(a.Nombre).Replace("|", " ");
            if (a.Clave.Length == 0 || !int.TryParse(c[9].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out a.Peso) || a.Peso < 1 || a.Peso > 100) return null;
            a.Dato[RocolaOsAdivinaQ.Quien] = Bits(RocolaOsAdivinaQ.Quien, c[2]);
            a.Dato[RocolaOsAdivinaQ.Musica] = Bits(RocolaOsAdivinaQ.Musica, c[3]);
            a.Dato[RocolaOsAdivinaQ.Epoca] = Bits(RocolaOsAdivinaQ.Epoca, c[4]);
            a.Dato[RocolaOsAdivinaQ.Pais] = Bits(RocolaOsAdivinaQ.Pais, c[5]);
            a.Dato[RocolaOsAdivinaQ.Vive] = Bits(RocolaOsAdivinaQ.Vive, c[6]);
            a.Dato[RocolaOsAdivinaQ.Actua] = Bits(RocolaOsAdivinaQ.Actua, c[7]);
            a.Dato[RocolaOsAdivinaQ.Sonido] = Bits(RocolaOsAdivinaQ.Sonido, c[8]);
            if (c.Length > 10) a.Dato[RocolaOsAdivinaQ.Lugar] = Bits(RocolaOsAdivinaQ.Lugar, c[10]);
            if (c.Length > 10) a.Dato[RocolaOsAdivinaQ.PaisFuera] = PaisDeFuera(c[10].Trim());
            if (c.Length > 11) a.Dato[RocolaOsAdivinaQ.Cuantos] = Bits(RocolaOsAdivinaQ.Cuantos, c[11]);
            if (c.Length > 12) a.Dato[RocolaOsAdivinaQ.Voz] = Bits(RocolaOsAdivinaQ.Voz, c[12]);
            if (c.Length > 13) a.Dato[RocolaOsAdivinaQ.Familia] = Bits(RocolaOsAdivinaQ.Familia, c[13]);
            if (c.Length > 14) a.Dato[RocolaOsAdivinaQ.Sombrero] = Bits(RocolaOsAdivinaQ.Sombrero, c[14]);
            a.Cancion = c.Length > 15 ? c[15].Trim() : "";
            a.Dato[RocolaOsAdivinaQ.Nombre] = FormaDelNombre(a.Nombre, a.Dato[RocolaOsAdivinaQ.Quien]);
            return a;
        }

        // «rb» -> r y b; «mxot» -> mx y ot; «nosi» (lugar) -> el norte y Sinaloa. Lo que no se conoce se deja (sin dato)
        private static int Bits(int q, string v)
        {
            v = v.Trim();
            string[] c = RocolaOsAdivinaQ.Codigos[q];
            int bits = 0;
            for (int p = 0; p < v.Length;)
            {
                int cual = -1;
                for (int o = 0; o < c.Length && cual < 0; o++) if (string.CompareOrdinal(v, p, c[o], 0, c[o].Length) == 0) cual = o;
                if (cual < 0) { p++; continue; }
                bits |= 1 << cual; p += c[cual].Length;
            }
            return bits;
        }

        // el pais ISO de los de fuera: ES, CO, PR, AR; cualquier otro, XX («De otro»)
        private static int PaisDeFuera(string v)
        {
            if (v.Length != 2 || !char.IsUpper(v[0]) || !char.IsUpper(v[1])) return 0;
            int o = RocolaOsAdivinaQ.Indice(RocolaOsAdivinaQ.PaisFuera, v);
            return 1 << (o >= 0 ? o : RocolaOsAdivinaQ.Indice(RocolaOsAdivinaQ.PaisFuera, "XX"));
        }

        internal static int FormaDelNombre(string nombre, int quien)
        {
            string[] p = MotorBusqueda.Normaliza(nombre).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (p.Length == 0) return 0;
            string[] c = RocolaOsAdivinaQ.Codigos[RocolaOsAdivinaQ.Nombre];
            int bits = 0;
            if (p[0] == "los" || p[0] == "las" || p[0] == "la" || p[0] == "the") bits |= 1 << Array.IndexOf(c, "l");
            foreach (string x in p) if (x == "banda" || x == "grupo" || x == "sonora" || x == "conjunto") bits |= 1 << Array.IndexOf(c, "b");
            if (bits != 0) return bits;
            return 1 << Array.IndexOf(c, p.Length == 1 ? "1" : "n");   // («otro» se junta con «Dos palabras o mas»)
        }

        private void Prepara()
        {
            int n = Artistas.Count;
            Vale = new float[RocolaOsAdivinaQ.Cuantas][]; Dice = new float[RocolaOsAdivinaQ.Cuantas][];
            Duda = new float[RocolaOsAdivinaQ.Cuantas][]; Cabe = new int[RocolaOsAdivinaQ.Cuantas][];
            for (int q = 0; q < RocolaOsAdivinaQ.Cuantas; q++)
            {
                int k = RocolaOsAdivinaQ.Codigos[q].Length;
                Vale[q] = new float[n * k]; Dice[q] = new float[n * k]; Duda[q] = new float[n]; Cabe[q] = new int[n];
            }
            for (int i = 0; i < n; i++) Recalcula(i);
        }

        // las probabilidades de un artista (al cargar, y otra vez al aprender de el)
        internal void Recalcula(int i)
        {
            RocolaOsAdivinaArtista a = Artistas[i];
            RocolaOsAdivinaMemoria.Uno u = Memoria.De(a.Clave);
            for (int q = 0; q < RocolaOsAdivinaQ.Cuantas; q++)
            {
                int k = RocolaOsAdivinaQ.Codigos[q].Length, dato = a.Dato[q], total = 0, n;
                if (u != null) for (int o = 0; o < k; o++) if (u.N.TryGetValue(q * 16 + o, out n)) total += n;
                int cabe = dato; float suma = 0;
                float err = q == RocolaOsAdivinaQ.Quien ? ErrorQuien : Error;
                for (int o = 0; o < k; o++)
                {
                    float v = dato == 0 ? 1f / k : (dato & (1 << o)) != 0 ? 1 - err : err / (k - 1);
                    if (total > 0)
                    {
                        u.N.TryGetValue(q * 16 + o, out n);
                        v = (ValeLaTabla * v + n) / (ValeLaTabla + total);
                        if (n >= 2) cabe |= 1 << o;
                    }
                    Vale[q][i * k + o] = v; suma += v;
                }
                double h = 0;
                for (int o = 0; o < k; o++)
                {
                    float d = Vale[q][i * k + o] / suma;
                    Dice[q][i * k + o] = d;
                    if (d > 0) h -= d * Math.Log(d);
                }
                Duda[q][i] = (float)h; Cabe[q][i] = cabe;
            }
        }

        internal int Busca(string clave)
        {
            for (int i = 0; i < Artistas.Count; i++) if (Artistas[i].Clave == clave) return i;
            return -1;
        }
    }

    // lo que la rocola sabe de cada artista: si esta en tu musica y cuantas veces se ha pedido (por su clave)
    internal sealed class RocolaOsAdivinaCuentas
    {
        internal readonly Dictionary<string, int> Veces = new Dictionary<string, int>(StringComparer.Ordinal);   // esta = esta en tu musica
    }

    internal enum RocolaOsAdivinaEstado { Pregunta, Ocho, Rendida }

    internal sealed class RocolaOsAdivinaPregunta
    {
        internal int Q;                 // RocolaOsAdivinaQ
        internal string Clave;          // «quien», «musica»...
        internal string[] Respuestas;   // los codigos que todavia caben (como mucho 7); «No se» lo pone la pantalla y se contesta con null
    }

    // ---------------------------------------------------------------- UNA PARTIDA
    internal sealed class RocolaOsAdivinaPartida
    {
        internal const int TopeDeFabrica = 8;   // preguntas antes de las primeras 8 portadas (--prueba-adivina dice cuanto acierta cada tope)
        internal const float Seguro = 0.85f, Cabe = 0.03f;
        internal const int MasRespuestas = 7, Portadas = 8, Rondas = 3;

        internal readonly RocolaOsAdivinaTabla Tabla;
        private readonly int tope;
        private readonly long sinPreguntas;          // (para las pruebas) preguntas que no se hacen
        private double[] p;                          // la probabilidad de cada artista (0 = fuera)
        private int[] respuesta;                     // por pregunta: -2 sin hacer, -1 «No se», o la respuesta
        private int hechas, ronda; private bool extraHecha;
        private readonly double[] masa = new double[16], cabe = new double[16];
        private sealed class Paso { internal double[] P; internal int[] R; internal int Hechas, Ronda; internal bool Extra; }
        private readonly Stack<Paso> pasos = new Stack<Paso>();
        private RocolaOsAdivinaPregunta ahora;
        private int[] ocho;

        internal RocolaOsAdivinaEstado Estado { get; private set; }
        internal int Preguntas { get { return hechas; } }
        internal int Ronda { get { return ronda; } }
        // que tan cerca va: lo que juntan las 8 mejores (0 a 1)
        internal double Cerca
        {
            get { double s = 0; foreach (int i in Mejores()) s += p[i]; return Math.Min(1, s); }
        }
        internal int[] Respuestas { get { return (int[])respuesta.Clone(); } }
        internal double Probabilidad(int i) { return p[i]; }

        internal RocolaOsAdivinaPartida(RocolaOsAdivinaTabla tabla, RocolaOsAdivinaCuentas cuentas, bool spotifyListo, int tope = TopeDeFabrica, long sinPreguntas = 0, bool exigeId = false)
        {
            Tabla = tabla; this.tope = tope; this.sinPreguntas = sinPreguntas;
            int n = tabla == null ? 0 : tabla.Artistas.Count;
            p = new double[n];
            respuesta = new int[RocolaOsAdivinaQ.Cuantas];
            for (int q = 0; q < respuesta.Length; q++) respuesta[q] = -2;
            double suma = 0;
            for (int i = 0; i < n; i++)
            {
                RocolaOsAdivinaArtista a = tabla.Artistas[i];
                int veces = 0;
                bool tuya = cuentas != null && cuentas.Veces.TryGetValue(a.Clave, out veces);
                if (!tuya && (!spotifyListo || exigeId && a.Id.Length == 0)) continue;   // no hay nada que poner de el
                RocolaOsAdivinaMemoria.Uno u = tabla.Memoria.De(a.Clave);
                double w = a.Peso * (tuya ? 1.5 : 1.0);
                if (veces > 0) w *= 1 + Math.Min(0.5, 0.1 * Math.Log(1 + veces, 2));
                if (u != null) w *= 1 + Math.Min(0.5, 0.1 * Math.Log(1 + u.Partidas, 2));
                p[i] = w; suma += w;
            }
            if (suma > 0) for (int i = 0; i < n; i++) p[i] /= suma;
            Sigue();
        }

        // la pregunta de ahora (null si toca otra cosa). No pide memoria: ya esta hecha.
        internal RocolaOsAdivinaPregunta Pregunta() { return Estado == RocolaOsAdivinaEstado.Pregunta ? ahora : null; }

        // los artistas de las portadas, el mas probable primero (indices de Tabla.Artistas)
        internal int[] Ocho() { return Estado == RocolaOsAdivinaEstado.Ocho ? ocho : null; }

        // codigo de una de las respuestas ofrecidas, o null («No se»: no cambia nada)
        internal bool Contesta(string codigo)
        {
            if (Estado != RocolaOsAdivinaEstado.Pregunta) return false;
            int q = ahora.Q, o = -1;
            if (codigo != null)
            {
                o = RocolaOsAdivinaQ.Indice(q, codigo);
                if (o < 0 || Array.IndexOf(ahora.Respuestas, codigo) < 0) return false;
            }
            Guarda();
            respuesta[q] = o; hechas++;
            if (ronda > 0) extraHecha = true;
            if (o >= 0)
            {
                int k = RocolaOsAdivinaQ.Codigos[q].Length;
                float[] v = Tabla.Vale[q];
                double suma = 0;
                for (int i = 0; i < p.Length; i++) { p[i] *= v[i * k + o]; suma += p[i]; }
                if (suma > 0) for (int i = 0; i < p.Length; i++) p[i] /= suma;
            }
            Sigue();
            return true;
        }

        // ninguna de las 8: se quitan, una pregunta mas y otras 8; a la tercera, se rinde
        internal bool Ninguno()
        {
            if (Estado != RocolaOsAdivinaEstado.Ocho) return false;
            Guarda();
            foreach (int i in ocho) p[i] = 0;
            double suma = 0;
            for (int i = 0; i < p.Length; i++) suma += p[i];
            if (suma > 0) for (int i = 0; i < p.Length; i++) p[i] /= suma;
            ronda++; extraHecha = false;
            Sigue();
            return true;
        }

        internal bool Atras()
        {
            if (pasos.Count == 0) return false;
            Paso x = pasos.Pop();
            p = x.P; respuesta = x.R; hechas = x.Hechas; ronda = x.Ronda; extraHecha = x.Extra;
            Sigue();
            return true;
        }

        private void Guarda() { pasos.Push(new Paso { P = (double[])p.Clone(), R = (int[])respuesta.Clone(), Hechas = hechas, Ronda = ronda, Extra = extraHecha }); }

        // que toca ahora (sale solo de p y de lo contestado: por eso Atras queda exacto)
        private void Sigue()
        {
            ahora = null; ocho = null;
            int[] mejores = Mejores();
            if (ronda >= Rondas || mejores.Length == 0) { Estado = RocolaOsAdivinaEstado.Rendida; return; }
            double juntas = 0;
            foreach (int i in mejores) juntas += p[i];
            bool ya = ronda > 0 ? extraHecha : hechas >= tope || hechas > 0 && juntas >= Seguro;
            if (!ya) ahora = Elige();
            if (ahora != null) { Estado = RocolaOsAdivinaEstado.Pregunta; return; }
            ocho = mejores; Estado = RocolaOsAdivinaEstado.Ocho;
        }

        // las 8 mas probables. Quien contradice «hombre», «mujer» o «grupo» solo entra si de los otros no alcanzan
        private int[] Mejores()
        {
            int[] m = new int[Portadas];
            int quien = respuesta[RocolaOsAdivinaQ.Quien], n = 0;
            for (int vuelta = 0; vuelta < 2 && n < Portadas; vuelta++)
            {
                int ya = n;   // (lo de la primera vuelta no se mueve)
                for (int i = 0; i < p.Length; i++)
                {
                    int dato = quien < 0 ? 0 : Tabla.Cabe[RocolaOsAdivinaQ.Quien][i];
                    if ((dato != 0 && (dato & (1 << quien)) == 0) != (vuelta == 1)) continue;
                    if (p[i] <= 0 || n == Portadas && p[i] <= p[m[n - 1]]) continue;
                    if (n < Portadas) n++;
                    int j = n - 1;
                    while (j > ya && p[m[j - 1]] < p[i]) { m[j] = m[j - 1]; j--; }
                    m[j] = i;
                }
            }
            if (n < Portadas) Array.Resize(ref m, n);
            return m;
        }

        // si una pregunta viene al caso con lo ya contestado
        internal bool VieneAlCaso(int q)
        {
            if (respuesta[q] != -2 || (sinPreguntas & (1L << q)) != 0) return false;
            int quien = respuesta[RocolaOsAdivinaQ.Quien], musica = respuesta[RocolaOsAdivinaQ.Musica];
            bool grupo = quien == 2;
            switch (q)
            {
                case RocolaOsAdivinaQ.Lugar: return respuesta[RocolaOsAdivinaQ.Pais] == 0;   // solo si ya dijo Mexico
                case RocolaOsAdivinaQ.PaisFuera: return respuesta[RocolaOsAdivinaQ.Pais] == 1;   // solo si dijo otro donde hablan espanol
                case RocolaOsAdivinaQ.Sonido: return musica != -2;                            // despues de preguntar la musica
                case RocolaOsAdivinaQ.Vive:
                case RocolaOsAdivinaQ.Actua: return !grupo;
                case RocolaOsAdivinaQ.Cuantos:
                case RocolaOsAdivinaQ.Voz: return grupo;
                case RocolaOsAdivinaQ.Sombrero: return musica == 0 || musica == 1;           // ranchera o nortena y banda
                default: return true;
            }
        }

        // LO QUE SEPARA una pregunta: cuanto dice la respuesta sobre quien es (la duda de la respuesta menos la que quedaria sabiendo el artista).
        // En masa[] queda con que probabilidad se contesta cada una.
        internal double Separa(int q)
        {
            int k = RocolaOsAdivinaQ.Codigos[q].Length;
            float[] d = Tabla.Dice[q], duda = Tabla.Duda[q];
            double dentro = 0;
            Array.Clear(masa, 0, masa.Length);
            for (int i = 0; i < p.Length; i++)
            {
                double x = p[i];
                if (x <= 0) continue;
                dentro += x * duda[i];
                for (int o = 0, j = i * k; o < k; o++, j++) masa[o] += x * d[j];
            }
            double h = 0;
            for (int o = 0; o < k; o++) if (masa[o] > 0) h -= masa[o] * Math.Log(masa[o]);
            return h - dentro;
        }

        // las respuestas que todavia caben: mas del 3 % de la probabilidad la tienen en sus datos; como mucho 7 (las de mas)
        private string[] Caben(int q)
        {
            int k = RocolaOsAdivinaQ.Codigos[q].Length;
            int[] bits = Tabla.Cabe[q];
            Array.Clear(cabe, 0, cabe.Length);
            for (int i = 0; i < p.Length; i++)
            {
                if (p[i] <= 0) continue;
                for (int o = 0; o < k; o++) if ((bits[i] & (1 << o)) != 0) cabe[o] += p[i];
            }
            int n = 0;
            // (a un hombre o una mujer no se le ofrecen «Los, La o The» ni «Banda, Grupo o Sonora»)
            int quien = respuesta[RocolaOsAdivinaQ.Quien];
            if (q == RocolaOsAdivinaQ.Nombre && (quien == 0 || quien == 1))
            { cabe[RocolaOsAdivinaQ.Indice(q, "l")] = 0; cabe[RocolaOsAdivinaQ.Indice(q, "b")] = 0; }
            // (de donde es y que se oye: tambien las poco probables, si caben, para que la verdadera este)
            double minimo = q == RocolaOsAdivinaQ.Lugar || q == RocolaOsAdivinaQ.Sonido ? 0.005 : Cabe;
            for (int o = 0; o < k; o++) if (cabe[o] > minimo) n++; else cabe[o] = 0;
            while (n > MasRespuestas)
            {
                int peor = -1;
                for (int o = 0; o < k; o++) if (cabe[o] > 0 && (peor < 0 || cabe[o] < cabe[peor])) peor = o;
                cabe[peor] = 0; n--;
            }
            string[] r = new string[n];
            for (int o = 0, j = 0; o < k; o++) if (cabe[o] > 0) r[j++] = RocolaOsAdivinaQ.Codigos[q][o];
            return r;
        }

        // que parte de los que quedan tiene ese dato en la tabla
        internal double SeSabe(int q)
        {
            double s = 0;
            for (int i = 0; i < p.Length; i++) if (Tabla.Artistas[i].Dato[q] != 0) s += p[i];
            return s;
        }

        private RocolaOsAdivinaPregunta Elige()
        {
            // la primera siempre es «quien canta»
            if (hechas == 0 && respuesta[RocolaOsAdivinaQ.Quien] == -2 && (sinPreguntas & 1) == 0)
            {
                string[] r = Caben(RocolaOsAdivinaQ.Quien);
                if (r.Length > 1) return new RocolaOsAdivinaPregunta { Q = RocolaOsAdivinaQ.Quien, Clave = RocolaOsAdivinaQ.Claves[0], Respuestas = r };
            }
            int mejor = -1; double mas = 0.005; string[] suyas = null;
            for (int q = 0; q < RocolaOsAdivinaQ.Cuantas; q++)
            {
                if (!VieneAlCaso(q)) continue;
                // (el sombrero la tabla lo sabe de pocos: solo si lo sabe de la mitad de los que quedan)
                if (q == RocolaOsAdivinaQ.Sombrero && SeSabe(q) < 0.5) continue;
                double s = Separa(q);
                if (s <= mas) continue;
                string[] r = Caben(q);
                if (r.Length < 2) continue;
                mejor = q; mas = s; suyas = r;
            }
            return mejor < 0 ? null : new RocolaOsAdivinaPregunta { Q = mejor, Clave = RocolaOsAdivinaQ.Claves[mejor], Respuestas = suyas };
        }
    }

    // ---------------------------------------------------------------- LA FUNCION: su clave, la carga y el aprender
    internal static class RocolaOsAdivina
    {
        internal const string Nombre = "adivina", Archivo = "rocola_adivina.txt", Recurso = "adivina.tsv";
        internal const int RendidaMs = 3 * 60 * 1000, ConfirmaMs = 5 * 60 * 1000;

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            // (sin interruptor en Ctrl+F3 todavia: va con la pantalla)
            RocolaOs.Registra(new RocolaOsFuncion { Nombre = Nombre, Que = "«Adivinar quién canta»: la estrella adivina el artista con preguntas de botones (la 59)", DeFabrica = true });
        }
        // (su clave se lee cada vez: el interruptor vale al momento)
        internal static bool Encendida { get { return RocolaOs.Activo && RocolaOs.AjusteSiNo(Nombre); } }

        private static RocolaOsAdivinaTabla tabla;
        internal static volatile bool Fallo;   // no se pudo leer la tabla
        private static int cargando;
        internal static RocolaOsAdivinaTabla Tabla { get { return Volatile.Read(ref tabla); } }   // null mientras no este

        internal static void Prepara()
        {
            if (Tabla != null || Interlocked.Exchange(ref cargando, 1) != 0) return;
            RocolaOs.Hilo("adivina-carga", delegate
            {
                try
                {
                    RocolaOsAdivinaTabla t = Carga(RocolaOs.Datos(Archivo));
                    if (t.Malos > 0) RocolaOs.Apunta(Nombre, "la tabla trae " + t.Malos.ToString(CultureInfo.InvariantCulture) + " renglones malos o repetidos (se saltan; el primero, " + t.PrimerMalo + ")");
                    Fallo = t.Artistas.Count == 0;
                    Volatile.Write(ref tabla, t);
                }
                catch (Exception ex) { Fallo = true; RocolaOs.Falla(Nombre, "cargar la tabla", ex); }
                finally { Volatile.Write(ref cargando, 0); }
            });
        }

        internal static RocolaOsAdivinaTabla Carga(string rutaMemoria)
        {
            string[] m = null;
            try
            {
                m = Form1.RocolaOsLeeLineas(rutaMemoria);   // (la 65, K-1: con su .bak si no se puede leer; antes, una lectura fallida y lo aprendido se borraba con lo siguiente)
                // (si falta o no trae ni un renglon bueno -basura tras un apagon-, el respaldo)
                if (RocolaOsAdivinaMemoria.Lee(m).Artistas.Count == 0 && File.Exists(rutaMemoria + ".bak"))
                {
                    string[] b = File.ReadAllLines(rutaMemoria + ".bak");
                    if (RocolaOsAdivinaMemoria.Lee(b).Artistas.Count > 0) m = b;
                }
            }
            catch (Exception ex) { RocolaOs.Falla(Nombre, "leer " + Archivo, ex); }
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(Recurso))
            using (StreamReader r = s == null ? null : new StreamReader(s, Encoding.UTF8))
                return RocolaOsAdivinaTabla.Lee(r, RocolaOsAdivinaMemoria.Lee(m));
        }

        // ---------- aprender ----------
        private static string esperaClave;   // lo confirmado («» = se rindio: el que ponga)
        private static int[] esperaRespuestas;
        private static long esperaHasta;

        // el cliente confirmo a este artista: se aprende cuando ponga una cancion suya
        internal static void Confirmo(RocolaOsAdivinaPartida p, int artista, long ahoraMs)
        {
            esperaClave = p.Tabla.Artistas[artista].Clave; esperaRespuestas = p.Respuestas; esperaHasta = ahoraMs + ConfirmaMs;
        }
        // la estrella se rindio: si pone a alguien antes de 3 minutos, era ese
        internal static void Rindio(RocolaOsAdivinaPartida p, long ahoraMs)
        {
            esperaClave = ""; esperaRespuestas = p.Respuestas; esperaHasta = ahoraMs + RendidaMs;
        }
        // ya no se espera nada (se cerro el buscador al que se fue tras rendirse)
        internal static void Olvida() { esperaRespuestas = null; }
        // se cobro una cancion de este artista. true si se aprendio. Lo llama el hilo de la pantalla.
        internal static bool Puso(RocolaOsAdivinaTabla t, string artista, long ahoraMs, DateTime ahora)
        {
            if (t == null || esperaRespuestas == null) return false;
            if (ahoraMs > esperaHasta) { esperaRespuestas = null; return false; }
            string clave = Form1.RocolaOsInfArtKey(artista).Replace("|", " ");
            if (esperaClave.Length > 0 && clave != esperaClave) return false;
            int i = t.Busca(clave);
            if (i < 0) return false;
            int[] r = esperaRespuestas; esperaRespuestas = null;
            if (!t.Memoria.Apunta(clave, r, ahora)) return false;
            t.Recalcula(i);
            return true;
        }
        internal static void Guarda(RocolaOsAdivinaTabla t)
        {
            string texto = t.Memoria.Texto(), ruta = RocolaOs.Datos(Archivo);
            Form1 r = RocolaOs.LaRocola;
            // (cel-7) por RocolaOsEscribeDetras: solo vale el ultimo guardado (dos seguidos podian escribirse al reves y se perdia lo ultimo aprendido)
            RocolaOsEscribeDetras.Guarda(r != null ? r.RocolaOsGuardaDetras : null, ruta, () => Form1.RocolaOsEscribeSeguro(ruta, texto), ex => RocolaOs.Falla(Nombre, "guardar " + Archivo, ex));
        }
    }

    internal static partial class RocolaOsPedidas
    {
        // cuantas veces esta cada cancion en lo guardado
        internal static Dictionary<string, int> PorCancion()
        {
            Dictionary<string, int> r = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            lock (cerrojo) foreach (Pedida x in pedidas) { int n; r.TryGetValue(claves[x.Id], out n); r[claves[x.Id]] = n + 1; }
            return r;
        }
    }

    public partial class Form1
    {
        // LA FOTO de tu musica y lo pedido: se toma en el hilo de la pantalla (barata: copiar el indice y las cuentas) y Cuentas() se hace en uno de fondo
        internal sealed class RocolaOsAdivinaFotoMusica
        {
            // (la copia del indice y de las cuentas solo sirve hasta que Cuentas() termina: ahi se suelta)
            private SearchItem[] indice; private Dictionary<string, int> cuentas;
            internal volatile bool Hecha;   // Cuentas() ya termino: Tuyos ya no se toca desde el hilo de fondo
            // (salen de Cuentas) tus discos y tu nombre de carpeta, por la clave de la tabla; y los otros nombres de tu biblioteca (clave tuya -> clave de la tabla)
            internal readonly Dictionary<string, List<object>> Tuyos = new Dictionary<string, List<object>>(StringComparer.Ordinal);
            internal readonly Dictionary<string, string> Nombres = new Dictionary<string, string>(StringComparer.Ordinal);
            internal readonly Dictionary<string, string> Alias = new Dictionary<string, string>(StringComparer.Ordinal);
            private RocolaOsAdivinaFotoMusica(SearchItem[] i, Dictionary<string, int> c) { indice = i; cuentas = c; }
            internal static RocolaOsAdivinaFotoMusica De(Form1 f) { return new RocolaOsAdivinaFotoMusica(f.searchIndex.ToArray(), new Dictionary<string, int>(f.songCounts, f.songCounts.Comparer)); }

            internal static string Clave(string nombre) { return RocolaOsInfArtKey(nombre).Replace("|", " "); }

            // tabla y catalogo (el de la pared, ya en memoria; null vale) sirven para reconocer tu carpeta con otro nombre («Banda MS de Sergio Lizarraga»)
            internal RocolaOsAdivinaCuentas Cuentas(RocolaOsAdivinaTabla t = null, byte[] catalogo = null)
            {
                Dictionary<string, string> otros = OtrosNombres(t, catalogo);
                HashSet<string> enTabla = new HashSet<string>(StringComparer.Ordinal);
                if (t != null) foreach (RocolaOsAdivinaArtista a in t.Artistas) enTabla.Add(a.Clave);
                RocolaOsAdivinaCuentas r = new RocolaOsAdivinaCuentas();
                Dictionary<string, int> pedidas = RocolaOsPedidas.PorCancion();
                foreach (SearchItem si in indice)
                {
                    if (si == null || si.Kind != 0 || si.Albums == null || si.Albums.Count == 0) continue;
                    string suya = Clave(si.Display), clave = suya, o;
                    if (clave.Length == 0) continue;
                    if (t != null && !enTabla.Contains(clave))
                    {
                        if (otros.TryGetValue(clave, out o) && o != null) clave = o;
                        else if ((o = Corto(si.Display)) != null && enTabla.Contains(o)) clave = o;
                    }
                    if (clave != suya) Alias[suya] = clave;
                    int veces; r.Veces.TryGetValue(clave, out veces);
                    List<object> l;
                    if (!Tuyos.TryGetValue(clave, out l)) { Tuyos[clave] = l = new List<object>(); Nombres[clave] = si.Display; }
                    foreach (Album al in si.Albums)
                    {
                        if (al == null || al.Tracks == null) continue;
                        if (!l.Contains(al)) l.Add(al);
                        foreach (Track tr in al.Tracks)
                        {
                            if (tr == null || tr.Path == null) continue;
                            int a, b; cuentas.TryGetValue(tr.Path, out a); pedidas.TryGetValue(tr.Path, out b);
                            veces += Math.Max(a, b);   // (las dos cuentan las mismas pedidas: no se suman)
                        }
                    }
                    r.Veces[clave] = veces;
                }
                // tambien los nombres del catalogo de quien no esta en tu musica: para aprender de lo de Spotify
                foreach (KeyValuePair<string, string> kv in otros)
                    if (kv.Value != null && !enTabla.Contains(kv.Key) && !Alias.ContainsKey(kv.Key)) Alias[kv.Key] = kv.Value;
                indice = null; cuentas = null; Hecha = true;
                return r;
            }

            // «Banda MS de Sergio Lizarraga» -> la clave de «Banda MS». Solo grupos que empiezan asi y con dos palabras o mas antes del « de »: si duda, no
            private static string Corto(string nombre)
            {
                string n = MotorBusqueda.Normaliza(nombre);
                if (!(n.StartsWith("banda ", StringComparison.Ordinal) || n.StartsWith("grupo ", StringComparison.Ordinal) || n.StartsWith("conjunto ", StringComparison.Ordinal))) return null;
                int i = n.IndexOf(" de ", StringComparison.Ordinal);
                if (i < 0 || n.Substring(0, i).IndexOf(' ') < 0) return null;
                return Clave(n.Substring(0, i));
            }

            // por el id de Spotify: el nombre que da el catalogo a ese artista -> su clave en la tabla (null: dos de la tabla caen en el mismo nombre)
            private static Dictionary<string, string> OtrosNombres(RocolaOsAdivinaTabla t, byte[] d)
            {
                Dictionary<string, string> r = new Dictionary<string, string>(StringComparer.Ordinal);
                if (t == null || d == null) return r;
                Dictionary<string, string> porId = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (RocolaOsAdivinaArtista a in t.Artistas) if (a.Id.Length > 0) porId[a.Id] = a.Clave;
                if (porId.Count == 0) return r;
                int[] lim = new int[16];
                for (int pos = 0; pos < d.Length;)
                {
                    int fin = Array.IndexOf(d, (byte)'\n', pos);
                    if (fin < 0) fin = d.Length;
                    if (fin - pos >= 2 && d[pos] == (byte)'A' && d[pos + 1] == (byte)'\t')
                    {
                        int f = d[fin - 1] == (byte)'\r' ? fin - 1 : fin, n = RocolaOsPgCampos(d, pos, f, lim);
                        string clave;
                        if (n > 4 && porId.TryGetValue(RocolaOsPgTexto(d, lim, 4, n).Trim(), out clave))
                        {
                            string otro = Clave(RocolaOsPgTexto(d, lim, 1, n));
                            string ya;
                            if (otro.Length > 0 && otro != clave) r[otro] = r.TryGetValue(otro, out ya) && ya != clave ? null : clave;
                        }
                    }
                    pos = fin + 1;
                }
                return r;
            }
        }
        internal RocolaOsAdivinaFotoMusica RocolaOsAdivinaFoto() { return RocolaOsAdivinaFotoMusica.De(this); }
    }
}
