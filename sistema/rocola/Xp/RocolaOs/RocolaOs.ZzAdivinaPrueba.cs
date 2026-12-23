// LA PRUEBA DE «ADIVINAR QUIEN CANTA»: rocola-xp --prueba-adivina [tabla.tsv [partidas]]
// Sin argumentos usa la tabla de dentro. Con una tabla de fuera, la simulacion se hace con esa (las demas pruebas, siempre con lo de dentro).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsZzAdivinaPrueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.ConHilos("--prueba-adivina", Corre); }   // (con hilos: la carga de fondo)

        private static int mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "  BIEN " : "  MAL  ") + que); if (!ok) mal++; }

        private const long NuevasPreguntas = 1L << RocolaOsAdivinaQ.Lugar | 1L << RocolaOsAdivinaQ.Cuantos | 1L << RocolaOsAdivinaQ.Voz | 1L << RocolaOsAdivinaQ.Familia | 1L << RocolaOsAdivinaQ.Sombrero | 1L << RocolaOsAdivinaQ.PaisFuera;

        private static RocolaOsAdivinaTabla DeTexto(string s, RocolaOsAdivinaMemoria m = null) { return RocolaOsAdivinaTabla.Lee(new StringReader(s), m); }

        // una tabla inventada de n artistas, con todas las columnas llenas (solo para probar y medir; no son datos de nadie)
        private static string Inventada(int n, int semilla)
        {
            Random r = new Random(semilla);
            StringBuilder sb = new StringBuilder();
            string Uno(params string[] o) { return o[r.Next(o.Length)]; }
            for (int i = 0; i < n; i++)
            {
                string quien = Uno("h", "h", "m", "g", "g"), musica = Uno("r", "n", "b", "c", "k", "p", "u", "rb", "nc", "kp"), pais = Uno("mx", "mx", "mx", "es", "ot");
                bool g = quien == "g";
                sb.Append(Uno("", "Los ", "Grupo ") + "Artista" + i.ToString(CultureInfo.InvariantCulture)).Append("\tid").Append(i.ToString(CultureInfo.InvariantCulture)).Append('\t').Append(quien).Append('\t').Append(musica).Append('\t')
                  .Append(Uno("1", "2", "3", "4", "23")).Append('\t').Append(pais).Append('\t').Append(g ? "" : Uno("v", "v", "v", "m")).Append('\t').Append(g ? "" : Uno("s", "n", "n")).Append('\t')
                  .Append(Uno("m", "a", "b", "g", "q", "o", "l", "t")).Append('\t').Append((1 + r.Next(100)).ToString(CultureInfo.InvariantCulture)).Append('\t')
                  .Append(pais == "mx" ? Uno("no", "si", "ja", "ce", "su") : pais == "es" ? Uno("ES", "ES", "CO", "PR", "AR", "CL") : "US").Append('\t').Append(g ? Uno("2", "3", "4", "5", "5") : "").Append('\t').Append(g ? Uno("h", "h", "m", "a") : "").Append('\t')
                  .Append(Uno("s", "n", "n", "n")).Append('\t').Append(musica.IndexOf('r') >= 0 || musica.IndexOf('n') >= 0 ? Uno("s", "n") : "").Append("\tCancion\n");
            }
            return sb.ToString();
        }

        private static string Foto(RocolaOsAdivinaPartida a)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(a.Estado).Append('|').Append(a.Preguntas).Append('|').Append(string.Join(",", a.Respuestas)).Append('|');
            RocolaOsAdivinaPregunta q = a.Pregunta();
            if (q != null) sb.Append(q.Clave).Append(':').Append(string.Join(",", q.Respuestas));
            int[] o = a.Ocho();
            if (o != null) sb.Append(string.Join(",", o));
            sb.Append('|');
            for (int i = 0; i < a.Tabla.Artistas.Count; i++) sb.Append(BitConverter.DoubleToInt64Bits(a.Probabilidad(i))).Append(',');
            return sb.ToString();
        }

        // lo que separa, hecho a la larga: la duda de ahora menos la que se espera despues de cada respuesta
        private static double SeparaLargo(RocolaOsAdivinaPartida a, int q)
        {
            RocolaOsAdivinaTabla t = a.Tabla;
            int k = RocolaOsAdivinaQ.Codigos[q].Length, n = t.Artistas.Count;
            double H(double[] c) { double s = 0, h = 0; foreach (double x in c) s += x; foreach (double x in c) if (x > 0) h -= x / s * Math.Log(x / s); return h; }
            double[] p = new double[n];
            for (int i = 0; i < n; i++) p[i] = a.Probabilidad(i);
            double antes = H(p), despues = 0;
            for (int o = 0; o < k; o++)
            {
                double[] c = new double[n]; double so = 0;
                for (int i = 0; i < n; i++) { c[i] = p[i] * t.Dice[q][i * k + o]; so += c[i]; }
                if (so > 0) despues += so * H(c);
            }
            return antes - despues;
        }

        private static bool Cabe(RocolaOsAdivinaPartida a, int q)
        {
            int k = RocolaOsAdivinaQ.Codigos[q].Length, n = 0;
            // (las mismas reglas que la partida: el sombrero si se sabe de la mitad; a un hombre o mujer, sin «Los» ni «Banda»)
            if (q == RocolaOsAdivinaQ.Sombrero && a.SeSabe(q) < 0.5) return false;
            int quien = a.Respuestas[RocolaOsAdivinaQ.Quien];
            for (int o = 0; o < k; o++)
            {
                if (q == RocolaOsAdivinaQ.Nombre && (quien == 0 || quien == 1) && (RocolaOsAdivinaQ.Codigos[q][o] == "l" || RocolaOsAdivinaQ.Codigos[q][o] == "b")) continue;
                double s = 0;
                for (int i = 0; i < a.Tabla.Artistas.Count; i++) if ((a.Tabla.Cabe[q][i] & (1 << o)) != 0) s += a.Probabilidad(i);
                if (s > RocolaOsAdivinaPartida.Cabe) n++;
            }
            return n >= 2;
        }

        // ---------- la simulacion ----------
        // el cliente piensa en alguien (los conocidos, mas), dice «No se» 1 de cada 8 y se equivoca 1 de cada 10; si de su artista no se sabe el dato,
        // contesta cualquiera. Con varias letras dice una al azar. Si la suya no se ofrece, «No se».
        private static string Simula(RocolaOsAdivinaTabla t, int partidas, int tope, long sin)
        {
            Random r = new Random(5);
            RocolaOsAdivinaCuentas nada = new RocolaOsAdivinaCuentas();
            double[] acumulado = new double[t.Artistas.Count]; double total = 0;
            for (int i = 0; i < acumulado.Length; i++) { total += t.Artistas[i].Peso; acumulado[i] = total; }
            int[] enPantalla = new int[4]; int primera = 0; long preguntas = 0, hastaPrimera = 0;
            for (int n = 0; n < partidas; n++)
            {
                double x = r.NextDouble() * total; int real = Array.BinarySearch(acumulado, x); if (real < 0) real = ~real;
                RocolaOsAdivinaPartida a = new RocolaOsAdivinaPartida(t, nada, true, tope, sin);
                int pantalla = 0;
                while (a.Estado != RocolaOsAdivinaEstado.Rendida)
                {
                    RocolaOsAdivinaPregunta q = a.Pregunta();
                    if (q != null)
                    {
                        string dice = null;
                        if (r.Next(8) != 0)
                        {
                            int dato = t.Artistas[real].Dato[q.Q];
                            List<string> suyas = new List<string>();
                            foreach (string c in q.Respuestas) if ((dato & (1 << RocolaOsAdivinaQ.Indice(q.Q, c))) != 0) suyas.Add(c);
                            if (dato == 0) dice = q.Respuestas[r.Next(q.Respuestas.Length)];
                            else if (suyas.Count > 0) dice = suyas[r.Next(suyas.Count)];
                            if (dice != null && dato != 0 && r.Next(10) == 0)
                            {
                                List<string> otras = new List<string>(q.Respuestas); otras.Remove(dice);
                                if (otras.Count > 0) dice = otras[r.Next(otras.Count)];
                            }
                        }
                        a.Contesta(dice);
                        continue;
                    }
                    pantalla++;
                    if (pantalla == 1) hastaPrimera += a.Preguntas;
                    int lugar = Array.IndexOf(a.Ocho(), real);
                    if (lugar >= 0) { enPantalla[pantalla]++; if (pantalla == 1 && lugar == 0) primera++; break; }
                    a.Ninguno();
                }
                preguntas += a.Preguntas;
            }
            double P(int v) { return 100.0 * v / partidas; }
            return string.Format(CultureInfo.InvariantCulture, "en las primeras 8: {0:0}% | en 2 pantallas: {1:0}% | en 3: {2:0}% | de primera: {3:0}% | preguntas hasta las 8: {4:0.0} (todas: {5:0.0})",
                P(enPantalla[1]), P(enPantalla[1] + enPantalla[2]), P(enPantalla[1] + enPantalla[2] + enPantalla[3]), P(primera), (double)hastaPrimera / partidas, (double)preguntas / partidas);
        }

        internal static int Corre(string[] args)
        {
            mal = 0;
            Console.WriteLine("ADIVINAR QUIEN CANTA");
            // ---- la carga de fondo y la tabla de dentro
            RocolaOsAdivina.Prepara(); RocolaOsAdivina.Prepara();
            for (int i = 0; i < 1000 && RocolaOsAdivina.Tabla == null; i++) Thread.Sleep(10);
            RocolaOsAdivinaTabla t = RocolaOsAdivina.Tabla;
            Si("la tabla se carga en un hilo de fondo", t != null);
            if (t == null) return 1;
            Si("la de dentro: " + t.Artistas.Count + " artistas, sin renglones malos " + t.PrimerMalo, t.Artistas.Count > 100 && t.Malos == 0);
            Si("la clave «adivina» esta registrada y encendida de fabrica", RocolaOs.AjusteSiNo("adivina"));
            RocolaOsAdivinaCuentas nada = new RocolaOsAdivinaCuentas();

            // ---- tabla rota
            RocolaOsAdivinaTabla rota = DeTexto("# nota\n\nbasura\nA\t\th\tr\t1\tmx\t\t\t\t\nB\t\th\tr\t1\tmx\t\t\t\t500\nC\t\th\tzz9r\t1\tmx\t\t\t\t10\nC\t\tm\tr\t1\tmx\t\t\t\t10\n\t\th\tr\t1\tmx\t\t\t\t10\nD\tid\tg\tnc\t23\tmxot\t\t\tab\t20\tsi\t5\ta\tn\ts\tSu cancion\r\n");
            Si("renglones malos: se saltan y se cuentan (quedan C y D; 5 malos)", rota.Artistas.Count == 2 && rota.Malos == 5);
            RocolaOsAdivinaArtista d = rota.Artistas[1];
            Si("varias letras y columnas nuevas: nc, 23, mxot, ab, sinaloa, 5, su cancion", d.Dato[1] == (2 | 8) && d.Dato[2] == (2 | 4) && d.Dato[3] == (1 | 4) && d.Dato[7] == (2 | 4)
                && d.Dato[4] == 2 && d.Dato[9] == 8 && d.Cancion == "Su cancion");
            Si("las letras que no existen se dejan", rota.Artistas[0].Dato[1] == 1);
            // (las portadas del catalogo: por id o por nombre, en el orden del catalogo, y recorrido una sola vez)
            byte[] cat = Encoding.UTF8.GetBytes("A\tOtro nombre\tg\t9\tid1\tmx\tw\nD\tx\ty\tz\t11111111-1111-1111-1111-111111111111\nA\tDos\tg\t9\t\tmx\tw\nD\tx\ty\tz\t22222222-2222-2222-2222-222222222222\nD\tx\ty\tz\t33333333-3333-3333-3333-333333333333\n");
            RocolaOsAdivinaTabla tc = DeTexto("Uno\tid1\th\tr\t1\tmx\t\t\t\t50\nDos\t\th\tr\t1\tmx\t\t\t\t50\n");
            Dictionary<string, List<string>> mb = Form1.RocolaOsAdvMbids(tc, cat);
            Si("las portadas del catalogo: por id y por nombre, en orden, y una sola vez", mb.Count == 2 && mb[tc.Artistas[0].Clave][0].StartsWith("1111", StringComparison.Ordinal)
                && mb[tc.Artistas[1].Clave].Count == 2 && ReferenceEquals(mb, Form1.RocolaOsAdvMbids(tc, cat)));
            // (dos lugares y dos musicas: lo que pidio el juez para Los Tigres del Norte y Mana)
            RocolaOsAdivinaArtista tigres = t.Artistas[t.Busca(RocolaOsAdivinaTabla.Lee(new StringReader("Los Tigres del Norte\t\tg\tn\t1\tmx\t\t\t\t1\n"), null).Artistas[0].Clave)];
            RocolaOsAdivinaArtista mana = t.Artistas[t.Busca(RocolaOsAdivinaTabla.Lee(new StringReader("Maná\t\tg\tk\t1\tmx\t\t\t\t1\n"), null).Artistas[0].Clave)];
            Si("Los Tigres valen «Del norte» y «De Sinaloa»; Mana, «Rock» y «Pop»", tigres.Dato[RocolaOsAdivinaQ.Lugar] == (1 | 2) && mana.Dato[RocolaOsAdivinaQ.Musica] == (16 | 32));
            Si("tabla vacia o sin nadie que poner: se rinde sin preguntar", new RocolaOsAdivinaPartida(DeTexto(""), nada, true).Estado == RocolaOsAdivinaEstado.Rendida
                && new RocolaOsAdivinaPartida(t, nada, false).Estado == RocolaOsAdivinaEstado.Rendida);

            // ---- solo lo que hay que poner; lo tuyo y lo pedido pesan mas
            RocolaOsAdivinaCuentas tuyos = new RocolaOsAdivinaCuentas();
            for (int i = 0; i < 20; i++) tuyos.Veces[t.Artistas[i].Clave] = i == 3 ? 30 : 0;
            RocolaOsAdivinaPartida sp = new RocolaOsAdivinaPartida(t, tuyos, false);
            Si("sin Spotify solo salen los de tu musica", sp.Probabilidad(25) == 0 && sp.Probabilidad(0) > 0);
            Si("el mas pedido pesa mas", sp.Probabilidad(3) > sp.Probabilidad(2) * 1.3);
            RocolaOsAdivinaPartida cs = new RocolaOsAdivinaPartida(t, tuyos, true);
            Si("con Spotify salen todos y lo tuyo pesa 1,5", cs.Probabilidad(25) > 0 && Math.Abs(cs.Probabilidad(0) / cs.Probabilidad(25) - 1.5 * t.Artistas[0].Peso / t.Artistas[25].Peso) < 1e-9);

            RocolaOsAdivinaTabla ids = DeTexto("Con\tid1\th\tr\t1\tmx\t\t\t\t50\nSin\t\th\tr\t1\tmx\t\t\t\t50\n");
            RocolaOsAdivinaPartida si = new RocolaOsAdivinaPartida(ids, nada, true, exigeId: true);
            Si("en la rocola, el que no es tuyo y no trae id de Spotify no sale", si.Probabilidad(0) > 0 && si.Probabilidad(1) == 0);

            // ---- lo que se anadio para la pantalla: de que pais, el sonido despues de la musica, el nombre
            RocolaOsAdivinaTabla pa = DeTexto("A\t\th\tr\t1\tes\t\t\t\t50\t\t\t\t\t\t\nB\t\th\tr\t1\tes\t\t\t\t50\tCO\nC\t\th\tr\t1\tes\t\t\t\t50\tCL\n");
            int pf = RocolaOsAdivinaQ.PaisFuera;
            Si("de que pais: ES, CO, PR, AR y «De otro»", pa.Artistas[1].Dato[pf] == 1 << RocolaOsAdivinaQ.Indice(pf, "CO") && pa.Artistas[2].Dato[pf] == 1 << RocolaOsAdivinaQ.Indice(pf, "XX"));
            int antesSonido = 0, antesPais = 0, paises = 0, nombreOtro = 0;
            RocolaOsAdivinaTabla inv2 = DeTexto(Inventada(400, 9));
            Random r2 = new Random(4);
            for (int n = 0; n < 200; n++)
            {
                RocolaOsAdivinaPartida a = new RocolaOsAdivinaPartida(inv2, nada, true);
                while (a.Estado != RocolaOsAdivinaEstado.Rendida)
                {
                    RocolaOsAdivinaPregunta q = a.Pregunta();
                    if (q == null) { a.Ninguno(); continue; }
                    int[] ya = a.Respuestas;
                    if (q.Q == RocolaOsAdivinaQ.Sonido && ya[RocolaOsAdivinaQ.Musica] == -2) antesSonido++;
                    if (q.Q == pf) { paises++; if (ya[RocolaOsAdivinaQ.Pais] != 1) antesPais++; }
                    a.Contesta(q.Respuestas[r2.Next(q.Respuestas.Length)]);
                }
            }
            foreach (RocolaOsAdivinaArtista a in inv2.Artistas) if ((a.Dato[RocolaOsAdivinaQ.Nombre] & (1 << RocolaOsAdivinaQ.Indice(RocolaOsAdivinaQ.Nombre, "o"))) != 0) nombreOtro++;
            Si("el sonido no se pregunta antes que la musica", antesSonido == 0);
            Si("de que pais solo si ya dijo «otro donde hablan espanol» (" + paises + " veces)", antesPais == 0 && paises > 0);
            Si("el nombre no usa la forma «otro»", nombreOtro == 0);

            // ---- la primera pregunta y que cada una sea la mejor
            RocolaOsAdivinaTabla inv = DeTexto(Inventada(300, 3));
            Random r = new Random(11);
            int miradas = 0, peores = 0, fueraDeCaso = 0, sobran = 0; bool primeraQuien = true, vio8 = false, grupoVive = false;
            for (int n = 0; n < 60; n++)
            {
                RocolaOsAdivinaPartida a = new RocolaOsAdivinaPartida(n % 2 == 0 ? t : inv, nada, true);
                primeraQuien &= a.Pregunta() != null && a.Pregunta().Clave == "quien";
                while (a.Estado != RocolaOsAdivinaEstado.Rendida)
                {
                    RocolaOsAdivinaPregunta q = a.Pregunta();
                    if (q == null) { vio8 = true; if (a.Ocho().Length > 8) sobran++; a.Ninguno(); continue; }
                    if (q.Respuestas.Length > 7 || q.Respuestas.Length < 2) sobran++;
                    if (!a.VieneAlCaso(q.Q)) fueraDeCaso++;
                    int[] ya = a.Respuestas;
                    if (ya[0] == 2 && (q.Q == RocolaOsAdivinaQ.Vive || q.Q == RocolaOsAdivinaQ.Actua)) grupoVive = true;
                    if (a.Preguntas > 0)
                    {
                        miradas++;
                        double suya = SeparaLargo(a, q.Q);
                        for (int x = 0; x < RocolaOsAdivinaQ.Cuantas; x++)
                            if (x != q.Q && a.VieneAlCaso(x) && Cabe(a, x) && SeparaLargo(a, x) > suya + 1e-4) { peores++; break; }
                    }
                    a.Contesta(r.Next(6) == 0 ? null : q.Respuestas[r.Next(q.Respuestas.Length)]);
                }
            }
            Si("la primera pregunta siempre es «quien canta»", primeraQuien);
            Si("cada pregunta es la que mas separa (" + miradas + " miradas, " + peores + " peores)", miradas > 100 && peores == 0);
            Si("solo preguntas que vienen al caso, de 2 a 7 respuestas y como mucho 8 portadas", fueraDeCaso == 0 && sobran == 0 && vio8);
            Si("vive y actua no se preguntan a un grupo", !grupoVive);

            // ---- cuando para
            RocolaOsAdivinaTabla pocos = DeTexto("Uno\t\th\tr\t1\tmx\t\t\t\t90\nDos\t\tm\tk\t2\tot\t\t\t\t5\nTres\t\tg\tc\t3\tes\t\t\t\t5\n");
            RocolaOsAdivinaPartida c1 = new RocolaOsAdivinaPartida(pocos, nada, true);
            c1.Contesta("h");
            Si("con las 8 primeras ya en el 85 % no pregunta mas", c1.Estado == RocolaOsAdivinaEstado.Ocho && c1.Preguntas == 1 && c1.Ocho()[0] == 0);
            RocolaOsAdivinaPartida c2 = new RocolaOsAdivinaPartida(inv, nada, true, 5);
            while (c2.Pregunta() != null) c2.Contesta(null);
            Si("«No se» siempre: para en el tope (5) sin repetir preguntas", c2.Preguntas == 5 && c2.Estado == RocolaOsAdivinaEstado.Ocho);

            // ---- quien contradice «hombre» o «mujer» no sale entre las 8 (salvo que no alcancen), y el nombre solo ofrece lo que cabe
            int fuera = 0, grupos = 0, vistas = 0, nombres = 0;
            for (int n = 0; n < 60; n++)
            {
                RocolaOsAdivinaPartida a = new RocolaOsAdivinaPartida(inv, nada, true);
                int quien = n % 2;
                a.Contesta(quien == 0 ? "h" : "m");
                while (a.Estado != RocolaOsAdivinaEstado.Rendida)
                {
                    RocolaOsAdivinaPregunta q = a.Pregunta();
                    if (q != null)
                    {
                        if (q.Q == RocolaOsAdivinaQ.Nombre) { nombres++; if (Array.IndexOf(q.Respuestas, "l") >= 0 || Array.IndexOf(q.Respuestas, "b") >= 0) grupos++; }
                        a.Contesta(q.Respuestas[r.Next(q.Respuestas.Length)]); continue;
                    }
                    foreach (int i in a.Ocho()) { vistas++; int dato = inv.Cabe[0][i]; if (dato != 0 && (dato & (1 << quien)) == 0) fuera++; }
                    a.Ninguno();
                }
            }
            Si("tras «hombre» o «mujer», entre las 8 solo quien cabe (" + vistas + " tarjetas)", vistas > 500 && fuera == 0);
            Si("a un hombre o una mujer no se le ofrece «Los…» ni «Banda…» (" + nombres + " veces)", grupos == 0);
            RocolaOsAdivinaPartida pm = new RocolaOsAdivinaPartida(DeTexto("Ana\t\tm\tr\t1\tmx\t\t\t\t5\nBeto\t\th\tr\t1\tmx\t\t\t\t90\n"), nada, true);
            pm.Contesta("m");
            while (pm.Pregunta() != null) pm.Contesta(null);
            Si("si no alcanzan, se completa con los demas, al final", pm.Ocho() != null && pm.Ocho().Length == 2 && pm.Ocho()[0] == 0);

            // ---- «No se» no cambia nada; una respuesta mala resta pero no descarta; el dato vacio reparte parejo
            RocolaOsAdivinaPartida e = new RocolaOsAdivinaPartida(inv, nada, true);
            double[] antes = new double[inv.Artistas.Count];
            for (int i = 0; i < antes.Length; i++) antes[i] = e.Probabilidad(i);
            e.Contesta(null);
            bool igual = true;
            for (int i = 0; i < antes.Length; i++) igual &= antes[i] == e.Probabilidad(i);
            Si("«No se» no cambia ninguna probabilidad y gasta la pregunta", igual && e.Preguntas == 1 && (e.Pregunta() == null || e.Pregunta().Clave != "quien"));
            Si("una respuesta que no se ofrece no vale", !e.Contesta("zz"));
            RocolaOsAdivinaTabla dos = DeTexto("Si\t\th\tr\t1\tmx\t\t\t\t50\nNo\t\tm\tr\t1\tmx\t\t\t\t50\nVacio\t\t\tr\t1\tmx\t\t\t\t50\nVarias\t\th\trb\t1\tmx\t\t\t\t50\n");
            RocolaOsAdivinaPartida f = new RocolaOsAdivinaPartida(dos, nada, true);
            f.Contesta("h");
            Si("la mala resta sin descartar", f.Probabilidad(1) > 0 && Math.Abs(f.Probabilidad(1) / f.Probabilidad(0) - 0.015 / 0.97) < 1e-6);
            Si("el dato vacio reparte parejo (1 de 3)", Math.Abs(f.Probabilidad(2) / f.Probabilidad(0) - (1.0 / 3) / 0.97) < 1e-6);
            int m1 = RocolaOsAdivinaQ.Musica;
            Si("con varias letras vale cualquiera de ellas", dos.Vale[m1][3 * 7 + 0] == dos.Vale[m1][0] && dos.Vale[m1][3 * 7 + 2] == dos.Vale[m1][0]);

            // ---- deshacer exacto (con «Ninguno» y todo) y rendirse
            int distintos = 0, rendidas = 0, ningunos = 0;
            for (int n = 0; n < 40; n++)
            {
                RocolaOsAdivinaPartida a = new RocolaOsAdivinaPartida(inv, nada, true);
                List<string> fotos = new List<string>();
                HashSet<int> quitados = new HashSet<int>(); int veces = 0;
                while (a.Estado != RocolaOsAdivinaEstado.Rendida)
                {
                    fotos.Add(Foto(a));
                    RocolaOsAdivinaPregunta q = a.Pregunta();
                    if (q != null) a.Contesta(r.Next(5) == 0 ? null : q.Respuestas[r.Next(q.Respuestas.Length)]);
                    else
                    {
                        foreach (int i in a.Ocho()) if (!quitados.Add(i)) distintos++;
                        a.Ninguno(); veces++;
                    }
                }
                if (veces == 3) rendidas++;
                ningunos += veces;
                for (int i = fotos.Count - 1; i >= 0; i--) if (!a.Atras() || Foto(a) != fotos[i]) distintos++;
                if (a.Atras()) distintos++;
            }
            Si("«Atras» deshace cada paso exacto, tambien el de las 8 (y no repite portadas)", distintos == 0 && ningunos > 0);
            Si("se rinde tras el tercer «Ninguno»", rendidas == 40);

            // ---- aprender
            RocolaOsAdivinaTabla ap = DeTexto("Alfa\t\th\tr\t1\tmx\t\t\t\t50\nBeta\t\th\tr\t1\tmx\t\t\t\t50\n");
            int[] resp = new int[RocolaOsAdivinaQ.Cuantas];
            for (int i = 0; i < resp.Length; i++) resp[i] = -2;
            resp[m1] = 2;   // siempre contesta «balada»
            DateTime hoy = new DateTime(2026, 12, 22, 22, 0, 0);
            int apuntadas = 0;
            for (int i = 0; i < 10; i++) if (ap.Memoria.Apunta(ap.Artistas[0].Clave, resp, hoy.AddMinutes(i))) apuntadas++;
            ap.Recalcula(0);
            float esperado = (4 * 0.02f + 3) / (4 + 3);
            Si("tope por dia: 3 partidas por artista", apuntadas == 3);
            Si("la tabla vale 4 partidas: balada queda en " + ap.Vale[m1][2].ToString("0.000", CultureInfo.InvariantCulture), Math.Abs(ap.Vale[m1][2] - esperado) < 1e-5 && (ap.Cabe[m1][0] & 4) != 0);
            Si("otro dia vuelve a contar (el dia cambia a las 7)", !ap.Memoria.Apunta(ap.Artistas[0].Clave, resp, hoy.AddHours(8)) && ap.Memoria.Apunta(ap.Artistas[0].Clave, resp, hoy.AddDays(1)));
            RocolaOsAdivinaPartida g = new RocolaOsAdivinaPartida(ap, nada, true);
            Si("el adivinado sube un poco de peso", g.Probabilidad(0) > g.Probabilidad(1) && g.Probabilidad(0) < 0.6);
            for (int i = 2; i < 40; i++) ap.Memoria.Apunta("alfa2", resp, hoy.AddDays(i));
            Si("las cuentas no crecen sin fin (se parten a la mitad)", ap.Memoria.De("alfa2").N[m1 * 16 + 2] <= RocolaOsAdivinaMemoria.TopeCuentas);
            string texto = ap.Memoria.Texto();
            RocolaOsAdivinaMemoria leida = RocolaOsAdivinaMemoria.Lee(texto.TrimEnd('\n').Split('\n'));
            Si("se guarda y se lee igual", leida.Texto() == texto && leida.Artistas.Count == 2);
            Si("archivo roto: se salta lo malo", RocolaOsAdivinaMemoria.Lee(new[] { "adivina=1", "x|y", "a|1|2|3|nada.z=1,musica.r=abc,musica.b=2", "" }).Artistas.Count == 1
                && RocolaOsAdivinaMemoria.Lee(new[] { "otra cosa" }).Artistas.Count == 0);
            for (int i = 0; i < 1700; i++) leida.Apunta("artista" + i, resp, hoy);
            Si("tope de artistas y de tamano", leida.Artistas.Count <= RocolaOsAdivinaMemoria.TopeArtistas && leida.Texto().Length <= RocolaOsAdivinaMemoria.TopeLetras);
            // ---- memoria rota: basura en el archivo -> el respaldo; un numero absurdo no descompone las cuentas
            string rota0 = Path.Combine(Path.GetTempPath(), "adivina-rota-" + Environment.ProcessId.ToString(CultureInfo.InvariantCulture) + ".txt");
            File.WriteAllBytes(rota0, new byte[64]);
            File.WriteAllText(rota0 + ".bak", "adivina=1\njuan gabriel|2|20260101|1|musica.b=2\n");
            Si("archivo lleno de ceros: se usa el respaldo", RocolaOsAdivina.Carga(rota0).Memoria.De("juan gabriel") != null);
            File.Delete(rota0); File.Delete(rota0 + ".bak");
            Si("un numero de partidas absurdo se recorta", RocolaOsAdivinaMemoria.Lee(new[] { "adivina=1", "a|2147483647|1|1|musica.r=1" }).De("a").Partidas == 100000);
            // ---- el interruptor vale al momento
            bool antesOn = RocolaOsAdivina.Encendida;
            RocolaOs.PonAjuste(RocolaOsAdivina.Nombre, "0"); bool apagada = !RocolaOsAdivina.Encendida;
            RocolaOs.PonAjuste(RocolaOsAdivina.Nombre, "");
            Si("el interruptor `adivina` vale al momento", antesOn && apagada && RocolaOsAdivina.Encendida);
            // confirmar o rendirse, y despues poner
            ap = DeTexto("Alfa\t\th\tr\t1\tmx\t\t\t\t50\nBeta\t\th\tr\t1\tmx\t\t\t\t50\n");
            RocolaOsAdivinaPartida h = new RocolaOsAdivinaPartida(ap, nada, true);
            h.Contesta("h");
            RocolaOsAdivina.Confirmo(h, 0, 1000);
            RocolaOsAdivina.Olvida();
            Si("olvidado (se cerro el buscador): no se aprende", !RocolaOsAdivina.Puso(ap, "Alfa", 1500, hoy));
            RocolaOsAdivina.Confirmo(h, 0, 1000);
            Si("confirmado: otro artista no ensena nada", !RocolaOsAdivina.Puso(ap, "Beta", 2000, hoy));
            Si("confirmado y puesta una suya: se aprende, una vez", RocolaOsAdivina.Puso(ap, "ALFA", 3000, hoy) && !RocolaOsAdivina.Puso(ap, "Alfa", 4000, hoy) && ap.Memoria.De(ap.Artistas[0].Clave).Partidas == 1);
            RocolaOsAdivina.Rindio(h, 1000);
            Si("rendida: despues de 3 minutos ya no", !RocolaOsAdivina.Puso(ap, "Beta", 1000 + RocolaOsAdivina.RendidaMs + 1, hoy) && ap.Memoria.De(ap.Artistas[1].Clave) == null);
            RocolaOsAdivina.Rindio(h, 1000);
            Si("rendida: el que ponga antes de 3 minutos, era ese", RocolaOsAdivina.Puso(ap, "Beta", 60000, hoy) && ap.Memoria.De(ap.Artistas[1].Clave).Partidas == 1);
            RocolaOsAdivina.Guarda(ap);
            string ruta = RocolaOs.Datos(RocolaOsAdivina.Archivo);
            for (int i = 0; i < 300 && !File.Exists(ruta); i++) Thread.Sleep(10);
            Si("rocola_adivina.txt escrito con lo de XP y leido al cargar", File.Exists(ruta) && RocolaOsAdivina.Carga(ruta).Memoria.Artistas.Count == 2);
            try { File.Delete(ruta); File.Delete(ruta + ".bak"); } catch { }

            // ---- tiempos con 1 200
            RocolaOsAdivinaTabla grande = DeTexto(Inventada(1200, 7));
            List<double> ms = new List<double>(), mc = new List<double>();
            Stopwatch sw = new Stopwatch();
            for (int n = 0; n < 200; n++)
            {
                sw.Restart(); RocolaOsAdivinaPartida a = new RocolaOsAdivinaPartida(grande, nada, true); mc.Add(sw.Elapsed.TotalMilliseconds);
                while (a.Estado != RocolaOsAdivinaEstado.Rendida)
                {
                    RocolaOsAdivinaPregunta q = a.Pregunta();
                    string c = q == null ? null : q.Respuestas[r.Next(q.Respuestas.Length)];
                    sw.Restart(); if (q == null) a.Ninguno(); else a.Contesta(c); ms.Add(sw.Elapsed.TotalMilliseconds);
                }
            }
            ms.Sort(); mc.Sort();
            string Pc(List<double> l) { return string.Format(CultureInfo.InvariantCulture, "p50 {0:0.000} p95 {1:0.000} p99 {2:0.000} max {3:0.000} ms", l[l.Count / 2], l[l.Count * 95 / 100], l[l.Count * 99 / 100], l[l.Count - 1]); }
            Console.WriteLine("  1 200 artistas, aqui (no el A4): empezar " + Pc(mc) + " | cada paso " + Pc(ms));
            Si("cada paso baja de 1 ms aqui (p95)", ms[ms.Count * 95 / 100] < 1 && mc[mc.Count * 95 / 100] < 1);
            RocolaOsAdivinaPartida z = new RocolaOsAdivinaPartida(grande, nada, true);
            long mem = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) { z.Pregunta(); z.Ocho(); }
            Si("mirar la pregunta en cada cuadro no pide memoria", GC.GetAllocatedBytesForCurrentThread() - mem == 0);

            // ---- la foto de la biblioteca (lo unico que corre en el hilo de la pantalla): copiar el indice y las cuentas con los tamanos del bar
            List<object> indice = new List<object>(); Dictionary<string, int> cuentasF = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < 130000; i++) indice.Add(sw);
            for (int i = 0; i < 118000; i++) cuentasF["/musica/disco" + (i / 14).ToString(CultureInfo.InvariantCulture) + "/" + i.ToString(CultureInfo.InvariantCulture) + ".mp3"] = 1;
            List<double> mf = new List<double>();
            for (int n = 0; n < 20; n++) { sw.Restart(); object[] ci = indice.ToArray(); Dictionary<string, int> cv = new Dictionary<string, int>(cuentasF, cuentasF.Comparer); mf.Add(sw.Elapsed.TotalMilliseconds); GC.KeepAlive(ci); GC.KeepAlive(cv); }
            mf.Sort();
            Console.WriteLine("  la foto (130 000 renglones y 118 000 cuentas, el peor caso), aqui: " + Pc(mf));

            // ---- la simulacion
            int partidas = args.Length > 1 ? int.Parse(args[1], CultureInfo.InvariantCulture) : 1000;
            List<KeyValuePair<string, RocolaOsAdivinaTabla>> tablas = new List<KeyValuePair<string, RocolaOsAdivinaTabla>>();
            if (args.Length > 0)
                using (StreamReader sr = new StreamReader(args[0], Encoding.UTF8)) tablas.Add(new KeyValuePair<string, RocolaOsAdivinaTabla>(Path.GetFileName(args[0]), RocolaOsAdivinaTabla.Lee(sr, null)));
            else
            {
                tablas.Add(new KeyValuePair<string, RocolaOsAdivinaTabla>("la de dentro", RocolaOsAdivina.Carga(RocolaOs.Datos("no-hay"))));
                tablas.Add(new KeyValuePair<string, RocolaOsAdivinaTabla>("INVENTADA de 1200 (columnas al azar, no son datos)", DeTexto(Inventada(1200, 7))));
            }
            foreach (KeyValuePair<string, RocolaOsAdivinaTabla> x in tablas)
            {
                Console.WriteLine("  SIMULACION con " + x.Key + ": " + x.Value.Artistas.Count + " artistas, " + x.Value.Malos + " renglones malos, " + partidas + " partidas");
                for (int tope = 5; tope <= 8; tope++)
                {
                    Console.WriteLine("    tope " + tope + " con las columnas nuevas: " + Simula(x.Value, partidas, tope, 0));
                    Console.WriteLine("    tope " + tope + " sin ellas:              " + Simula(x.Value, partidas, tope, NuevasPreguntas));
                }
            }

            Console.WriteLine(mal == 0 ? "ADIVINA: TODO BIEN" : "ADIVINA: " + mal + " MAL");
            return mal == 0 ? 0 : 1;
        }
    }
}
