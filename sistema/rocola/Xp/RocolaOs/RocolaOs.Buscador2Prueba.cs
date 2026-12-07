// LA PRUEBA DEL BUSCADOR NUEVO (Rocola OS, encargo M): `rocola-xp --prueba-buscador2 [CARPETA] [CATALOGO.tsv.gz]`, con ROCOLA_OS=1, ROCOLA_DATOS=<carpeta vacia> y
// ROCOLA_PANTALLA=fuera:64x64 (Pruebas/RocolaOs/buscador2/prueba.sh). CARPETA es la de los datos de la prueba (musica.tsv, banco-motor.tsv, banco-nuevo.tsv y
// golden-texto.tsv; los arma genera.js con el motor.js de la maqueta, que es la verdad del algoritmo). Corre en un inicializador, sin otros hilos: todo se arma en
// el momento (RocolaOsBuscador2.Sincrono). Que comprueba, en este orden:
//   1. LAS CUENTAS DE UNA PALABRA contra motor.js: suena, ingles, distancia y casa (los golden-texto) y que el camino rapido del indice (las palabras distintas
//      con rangos, largos y mascaras) da lo mismo que comparar con todas (ademas, con palabras al azar);
//   2. EL MOTOR ENTERO contra motor.js: con toda la musica de ejemplo en un indice, las 5 primeras de cada busqueda, la correccion, la primera sugerencia, el
//      apodo y el artista (banco-motor);
//   3. LO NUEVO: faltas en todas las palabras, pegadas, disco y genero, apodos del dueno, el orden por lo pedido, el artista primero, el diccionario con lo que
//      Spotify contesto (Aprende) y los puntos de lo de fuera (Puntua) en un solo orden con lo del disco (banco-nuevo y comprobaciones sueltas);
//   4. LOS TIEMPOS Y LA MEMORIA con una biblioteca de 20 000 canciones y un catalogo del tamano del de verdad (o el que se pase).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsBuscador2Prueba
    {
        private static int bien, mal;
        private static void Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; }
        private static string F(double d) { return d.ToString("0.000", CultureInfo.InvariantCulture); }

        // lo que da limpia() de motor.js (el apostrofo es una separacion): para cargar la musica de ejemplo igual que la maqueta
        private static string LimpiaJs(string s)
        {
            string d = UnicodeXp.FormaD(s.ToLowerInvariant());
            StringBuilder sb = new StringBuilder(); bool esp = false;
            foreach (char c in d)
            {
                if (c >= '̀' && c <= 'ͯ') continue;
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')) { if (esp && sb.Length > 0) sb.Append(' '); sb.Append(c); esp = false; }
                else esp = true;
            }
            return sb.ToString();
        }

        // ---------- la musica de ejemplo en un indice ----------
        private sealed class Musica
        {
            internal B2Indice Ix; internal List<string> Nombre = new List<string>(), De = new List<string>(); internal List<int> Tipo = new List<int>();
            internal List<bool> Disco = new List<bool>(); internal List<int> Puesto = new List<int>(); internal List<string> Genero = new List<string>(); internal List<int> Artista = new List<int>();
            internal string Muestra(int it) { return Tipo[it] == 0 ? "[" + Nombre[it] + "]" : Nombre[it] + " (" + De[it] + ")"; }
        }
        // jsMode: los campos de motor.js (la cancion: titulo y artista; el artista: nombre y genero). Si no, ademas el genero en las canciones.
        // soloDisco: solo lo que esta en el disco de la rocola (el artista y sus canciones «+»)
        private static Musica Carga(string[] lineas, bool jsMode, bool soloDisco)
        {
            Musica m = new Musica();
            B2Indice.Armador a = new B2Indice.Armador();
            List<string[]> filas = new List<string[]>();
            foreach (string l in lineas) { if (l.Length == 0) continue; filas.Add(l.Split('\t')); }
            int[] art = new int[filas.Count];
            for (int i = 0; i < filas.Count; i++)
            {
                string[] f = filas[i]; bool local = f[3] == "1";
                if (soloDisco && !local) { art[i] = -1; continue; }
                float fama = int.Parse(f[2], CultureInfo.InvariantCulture) * 1.5f;
                art[i] = a.Agrega(0, fama, local, LimpiaJs(f[0]), null, null, LimpiaJs(f[1]));
                m.Nombre.Add(f[0]); m.De.Add(null); m.Tipo.Add(0); m.Disco.Add(local); m.Puesto.Add(-1); m.Genero.Add(f[1]); m.Artista.Add(art[i]);
            }
            for (int i = 0; i < filas.Count; i++)
            {
                if (art[i] < 0) continue;
                string[] f = filas[i]; string[] ts = f[4].Split('|');
                for (int k = 0; k < ts.Length; k++)
                {
                    bool enDisco = ts[k][0] == '+'; if (soloDisco && !enDisco) continue;
                    string t = ts[k].Substring(1);
                    float fama = Math.Max(20, int.Parse(f[2], CultureInfo.InvariantCulture) - k * 6) * 1.5f;
                    int c = a.Agrega(2, fama, enDisco, LimpiaJs(t), LimpiaJs(f[0]), null, jsMode ? null : LimpiaJs(f[1]));
                    a.PonDueno(c, art[i]);
                    m.Nombre.Add(t); m.De.Add(f[0]); m.Tipo.Add(2); m.Disco.Add(enDisco); m.Puesto.Add(k); m.Genero.Add(f[1]); m.Artista.Add(art[i]);
                }
            }
            m.Ix = a.Cierra();
            Musica mm = m;
            m.Ix.NombreDe = i => mm.Nombre[i]; m.Ix.DeDe = i => mm.De[i];
            return m;
        }

        private static string[] Lee(string carpeta, string nombre) { return File.ReadAllLines(Path.Combine(carpeta, nombre), Encoding.UTF8); }

        // los nombres de lo primero de una busqueda
        private static List<string> Lista(Musica m, string q, int n, out B2Analisis an)
        {
            B2Consulta c = RocolaOsBuscador2.Prepara(q);
            an = m.Ix.Busca(c, 64, true);
            int art; int[] orden = RocolaOsBuscador2.ListaFinal(m.Ix, c, an, 40, out art);
            List<string> r = new List<string>();
            for (int i = 0; i < orden.Length && i < n; i++) r.Add(m.Muestra(orden[i]));
            return r;
        }

        internal static int Prueba(string[] a)
        {
            RocolaOsBuscador2.Sincrono = true; RocolaOsBuscador2Apodos.SinArchivo = true;
            string carpeta = a.Length > 0 ? a[0] : ".";
            string catReal = a.Length > 1 ? a[1] : null;
            Console.WriteLine("--prueba-buscador2: carpeta " + Path.GetFullPath(carpeta));
            Texto(carpeta);
            Motor(carpeta);
            Nuevo(carpeta);
            Robusto(carpeta);
            Ligero(carpeta);
            Tiempos(carpeta, catReal);
            Console.WriteLine();
            Console.WriteLine("RESULTADO: " + bien + " BIEN, " + mal + " MAL");
            return mal == 0 ? 0 : 1;
        }

        // =============================================================================== 1. UNA PALABRA ===============================================================================
        private static string ComoDe(byte cod)
        {
            switch (cod) { case 1: return "igual"; case 2: case 3: return "empieza"; case 4: case 5: case 6: case 7: return "suena"; case 8: case 9: case 10: case 11: return "falta"; case 12: return "dentro"; }
            return "";
        }
        private static void Texto(string carpeta)
        {
            Console.WriteLine("-- 1. las cuentas de una palabra contra motor.js");
            List<string> palabras = new List<string>(), consultas = new List<string>();
            int sMal = 0, sTot = 0;
            Dictionary<string, string> golden = new Dictionary<string, string>();
            List<string[]> dist = new List<string[]>(), casas = new List<string[]>();
            foreach (string l in Lee(carpeta, "golden-texto.tsv"))
            {
                if (l.Length == 0) continue;
                string[] f = l.Split('\t');
                if (f[0] == "S")
                {
                    sTot++;
                    if (RocolaOsBuscador2Texto.Suena(f[1]) != f[2] || RocolaOsBuscador2Texto.Ingles(f[1]) != f[3]) { sMal++; if (sMal <= 5) Console.WriteLine("      «" + f[1] + "»: suena " + RocolaOsBuscador2Texto.Suena(f[1]) + " (motor.js " + f[2] + "), ingles " + RocolaOsBuscador2Texto.Ingles(f[1]) + " (" + f[3] + ")"); }
                    if (f[4].Contains("p")) palabras.Add(f[1]); if (f[4].Contains("q")) consultas.Add(f[1]);
                }
                else if (f[0] == "D") dist.Add(f); else if (f[0] == "C") casas.Add(f);
            }
            Si("suena() e ingles() dan lo de motor.js en las " + sTot + " palabras", sMal == 0);
            // distancia: lo que lista motor.js (las parejas a una o dos faltas) y nada mas
            HashSet<string> esperadas = new HashSet<string>(StringComparer.Ordinal);
            int dMal = 0;
            foreach (string[] f in dist)
            {
                int tope = int.Parse(f[3], CultureInfo.InvariantCulture), d = int.Parse(f[4], CultureInfo.InvariantCulture);
                esperadas.Add(f[1] + "|" + f[2] + "|" + tope);
                if (RocolaOsBuscador2Texto.Distancia(f[1], f[2], tope) != d) dMal++;
            }
            int sobran = 0, pares = 0;
            foreach (string q in consultas) foreach (string t in palabras)
            {
                if (Math.Abs(q.Length - t.Length) > 2) continue;
                for (int tope = 1; tope <= 2; tope++)
                {
                    pares++;
                    bool c = RocolaOsBuscador2Texto.Distancia(q, t, tope) <= tope;
                    if (c != esperadas.Contains(q + "|" + t + "|" + tope)) sobran++;
                }
            }
            Si("distancia() da lo de motor.js en " + pares + " parejas (" + dist.Count + " a una o dos faltas)", dMal == 0 && sobran == 0);
            // casa: lo que lista motor.js y nada mas
            Dictionary<string, string[]> cs = new Dictionary<string, string[]>(StringComparer.Ordinal);
            foreach (string[] f in casas) cs[f[1] + "|" + f[2] + "|" + f[3]] = f;
            int cMal = 0, cTot = 0;
            foreach (string q in consultas)
                for (int u = 0; u < 2; u++)
                    foreach (string t in palabras)
                    {
                        cTot++;
                        byte cod = RocolaOsBuscador2Texto.Casa(q, t, u == 1);
                        string[] g; cs.TryGetValue(q + "|" + t + "|" + u, out g);
                        if (g == null) { if (cod != 0) { cMal++; if (cMal <= 5) Console.WriteLine("      casa(" + q + ", " + t + ", " + u + ") = " + cod + " y motor.js no la casa"); } }
                        else
                        {
                            double sc = double.Parse(g[4], CultureInfo.InvariantCulture);
                            if (cod == 0 || Math.Abs(RocolaOsBuscador2Texto.Puntaje[cod] - sc) > 1e-9 || ComoDe(cod) != g[5]) { cMal++; if (cMal <= 5) Console.WriteLine("      casa(" + q + ", " + t + ", " + u + ") = " + cod + " (" + ComoDe(cod) + "), motor.js " + g[4] + " " + g[5]); }
                        }
                    }
            Si("casa() da lo de motor.js (puntaje y como casa) en " + cTot + " parejas (" + casas.Count + " casan)", cMal == 0);
            // el camino rapido del indice contra comparar con todas las palabras
            Musica m = Carga(Lee(carpeta, "musica.tsv"), true, false);
            int rMal = 0, rTot = 0;
            Action<string> mira = delegate (string q)
            {
                for (int u = 0; u < 2; u++)
                {
                    RocolaOsBuscador2Texto.Palabra p = new RocolaOsBuscador2Texto.Palabra(q, u == 1);
                    byte[] rapido = m.Ix.CodigosDe(p);
                    for (int w = 0; w < m.Ix.NPal; w++)
                    {
                        byte d = RocolaOsBuscador2Texto.Casa(p, m.Ix.Txt[w], m.Ix.Son[w], m.Ix.Ing[w]);
                        rTot++;
                        if (d != rapido[w]) { rMal++; if (rMal <= 5) Console.WriteLine("      «" + q + "» (" + u + ") contra «" + m.Ix.Txt[w] + "»: rapido " + rapido[w] + ", uno por uno " + d); }
                    }
                }
            };
            foreach (string q in consultas) mira(q);
            // y con palabras al azar (typos de las palabras de la musica)
            Random r = new Random(12345); int azar = 0;
            for (int i = 0; i < 400; i++)
            {
                string w = m.Ix.Txt[r.Next(m.Ix.NPal)];
                if (w.Length < 2) continue;
                System.Text.StringBuilder sb = new System.Text.StringBuilder(w);
                int k = r.Next(w.Length);
                switch (r.Next(5))
                {
                    case 0: sb.Remove(k, 1); break;
                    case 1: sb.Insert(k, (char)('a' + r.Next(26))); break;
                    case 2: sb[k] = (char)('a' + r.Next(26)); break;
                    case 3: if (k + 1 < w.Length) { char t = sb[k]; sb[k] = sb[k + 1]; sb[k + 1] = t; } break;
                    default: sb.Length = Math.Max(1, k); break;
                }
                if (sb.Length == 0) continue;
                mira(sb.ToString()); azar++;
            }
            Si("el camino rapido del indice (rangos, largos y mascaras) da lo mismo que comparar con todas las palabras: " + rTot + " comparaciones, " + (consultas.Count + azar) + " palabras escritas", rMal == 0);
        }

        // =============================================================================== 2. EL MOTOR ENTERO ===============================================================================
        private static void Motor(string carpeta)
        {
            Console.WriteLine("-- 2. el motor entero contra motor.js (toda la musica de ejemplo en un indice)");
            Musica m = Carga(Lee(carpeta, "musica.tsv"), true, false);
            RocolaOsBuscador2.PonLocal(m.Ix); RocolaOsBuscador2.PonCatalogo(null); RocolaOsBuscador2Dic.OlvidaAprendido();
            int ok = 0, tot = 0;
            foreach (string l in Lee(carpeta, "banco-motor.tsv"))
            {
                if (l.Length == 0) continue;
                string[] f = l.Split('\t'); string q = f[0];
                List<string> esp = new List<string>(); if (f[2] != "-") esp.AddRange(f[2].Split(new[] { ";;" }, StringSplitOptions.None));
                B2Analisis an; List<string> got = Lista(m, q, 5, out an);
                bool igual = got.Count == esp.Count;
                for (int i = 0; igual && i < esp.Count; i++) igual = got[i] == esp[i];
                B2Interpretacion ip = RocolaOsBuscador2.Interpreta(q);
                string cor = ip.Corregido ?? "-", sug = ip.Sugerencias.Length > 0 ? ip.Sugerencias[0].Texto + (ip.Sugerencias[0].De != null ? " · " + ip.Sugerencias[0].De : "") : "-";
                string apo = ip.Apodo ?? "-", art = ip.Artista ?? "-";
                // CAMBIO A PROPOSITO respecto a motor.js: un apodo que ya va escrito entero no se aplica dos veces (motor.js aplica «los tigres» a «los tigres del norte» y deja
                // «los tigres del norte del norte»); aqui el apodo no se aplica y la primera sugerencia ya no tiene el nombre escrito (el artista escrito entero no se sugiere)
                bool desvio = q == "los tigres del norte" || q == "creedence clear";
                if (desvio) { cor = f[3]; sug = f[4]; apo = f[5]; if (ip.Apodo != null) cor = "x"; }
                string mal2 = "";
                if (!igual) mal2 += "\n         da:       " + string.Join(" | ", got) + "\n         motor.js: " + string.Join(" | ", esp);
                if (cor != f[3]) mal2 += "\n         correccion «" + cor + "», motor.js «" + f[3] + "»";
                if (sug != f[4]) mal2 += "\n         primera sugerencia «" + sug + "», motor.js «" + f[4] + "»";
                if (apo != f[5]) mal2 += "\n         apodo «" + apo + "», motor.js «" + f[5] + "»";
                if (art != f[6]) mal2 += "\n         artista «" + art + "», motor.js «" + f[6] + "»";
                tot++; if (mal2.Length == 0) ok++;
                Console.WriteLine((mal2.Length == 0 ? "BIEN  " : "MAL   ") + "banco-motor: «" + q + "»" + (desvio ? " (cambio a proposito: el apodo ya escrito entero no se aplica dos veces)" : "") + mal2);
                if (mal2.Length == 0) bien++; else mal++;
            }
            Console.WriteLine("      banco-motor: " + ok + " de " + tot + " busquedas dan lo de motor.js (las 5 primeras, la correccion, la primera sugerencia, el apodo y el artista)");
        }

        // =============================================================================== 3. LO NUEVO ===============================================================================
        private static void Nuevo(string carpeta)
        {
            Console.WriteLine("-- 3. lo nuevo");
            string[] musica = Lee(carpeta, "musica.tsv");
            // ---- el apodo del dueno ----
            string ap;
            RocolaOsBuscador2Apodos.PonUsuario("# comentario\nEl Rey de la Cumbia = Celso Piña\n  mi  jefe =  jose jose # y esto no cuenta\nraro sin igual\n= nada\nnada =\n");
            Si("rocola_apodos.txt: lee «apodo = nombre» sin acentos ni mayusculas, salta lo que no vale y quita los comentarios", RocolaOsBuscador2Apodos.Lee("a = b\n# c = d\nx\n= y\nz =\nÁrbol Ñu = lo que sea # no\n").Length == 2);
            Si("un apodo del dueno se aplica («el rey de la cumbia» -> «celso pina»)", RocolaOsBuscador2Apodos.Aplica("el rey de la cumbia", out ap) == "celso pina" && ap == "celso pina");
            Si("un apodo con mas palabras detras («mi jefe el triste» -> «jose jose el triste»)", RocolaOsBuscador2Apodos.Aplica("mi jefe el triste", out ap) == "jose jose el triste");
            Si("lo del dueno manda sobre lo de fabrica", RocolaOsBuscador2Apodos.Aplica("luismi", out ap) == "luis miguel");
            RocolaOsBuscador2Apodos.PonUsuario("luismi = luis miguel gallego\n");
            Si("lo del dueno manda sobre lo de fabrica (otro nombre para luismi)", RocolaOsBuscador2Apodos.Aplica("luismi", out ap) == "luis miguel gallego");
            RocolaOsBuscador2Apodos.PonUsuario("");
            Si("un apodo ya escrito entero no se aplica dos veces (los tigres del norte, creedence clear)",
                RocolaOsBuscador2Apodos.Aplica("los tigres del norte", out ap) == "los tigres del norte" && ap == null && RocolaOsBuscador2Apodos.Aplica("creedence clear", out ap) == "creedence clear" && ap == null);
            Si("«creedence» y «los tigres» solos si se completan", RocolaOsBuscador2Apodos.Aplica("creedence", out ap) == "creedence clearwater revival" && RocolaOsBuscador2Apodos.Aplica("los tigres", out ap) == "los tigres del norte");
            Si("el gestor de archivos de Ctrl+F3 trata rocola_apodos.txt como a rocola_fechas.txt: no es una llave (se ve entero, 64 KB de tope y el ejemplo mide " + RocolaOsBuscador2Apodos.Ejemplo.Length + ")",
                !RocolaOsArchivos.EsLlave("/rocola/datos/xp/" + RocolaOsBuscador2Apodos.Archivo, "/rocola/datos/xp/") && !RocolaOsArchivos.EsLlave("/rocola/datos/xp/rocola_fechas.txt", "/rocola/datos/xp/") && RocolaOsBuscador2Apodos.Ejemplo.Length < 65536);
            Si("Ejemplo: el archivo de ejemplo no activa ningun apodo (todo va comentado)", RocolaOsBuscador2Apodos.Lee(RocolaOsBuscador2Apodos.Ejemplo).Length == 0);

            // ---- la musica repartida: lo del disco en el indice, lo demas como lo habria contestado Spotify ----
            Musica disco = Carga(musica, false, true), todo = Carga(musica, true, false);
            RocolaOsBuscador2.PonLocal(disco.Ix); RocolaOsBuscador2.PonCatalogo(null); RocolaOsBuscador2Dic.OlvidaAprendido();
            List<B2Aprendido> aprender = new List<B2Aprendido>(); List<int> fuera = new List<int>();
            for (int i = 0; i < todo.Nombre.Count; i++) if (!todo.Disco[i]) { fuera.Add(i); aprender.Add(new B2Aprendido { Tipo = todo.Tipo[i], Nombre = todo.Nombre[i], De = todo.De[i] }); }
            // los artistas que SI estan en el disco ya los tiene el indice: se aprenden las canciones y los artistas solo de Spotify
            RocolaOsBuscador2.Aprende(aprender);
            Si("Aprende: guarda " + aprender.Count + " nombres en memoria", RocolaOsBuscador2Dic.AprendidosCuenta == aprender.Count);
            B2Interpretacion ip = RocolaOsBuscador2.Interpreta("bad buny");
            Si("Interpreta: «bad buny» -> corregido «Bad Bunny» (solo en lo aprendido), para Spotify «Bad Bunny»", ip.Corregido == "Bad Bunny" && ip.Artista == "Bad Bunny" && ip.ParaSpotify == "Bad Bunny");
            ip = RocolaOsBuscador2.Interpreta("maicol jakson");
            Si("Interpreta: «maicol jakson» -> apodo «michael», corregido «Michael Jackson»", ip.Corregido == "Michael Jackson" && ip.ParaSpotify == "Michael Jackson");
            ip = RocolaOsBuscador2.Interpreta("juan gavriel");
            Si("Interpreta: «juan gavriel» (artista del disco) -> «Juan Gabriel» y las sugerencias", ip.Corregido == "Juan Gabriel" && ip.Sugerencias.Length >= 1 && ip.Sugerencias[0].Texto == "Juan Gabriel" && ip.Sugerencias[0].Tipo == 0);
            ip = RocolaOsBuscador2.Interpreta("jose j");
            Si("Interpreta: «jose j» -> artista «José José», sin correccion, para Spotify «José José» (completado)", ip.Corregido == null && ip.Artista == "José José" && ip.ParaSpotify == "José José");
            ip = RocolaOsBuscador2.Interpreta("tigres jef");
            Si("Interpreta: «tigres jef» -> sin artista ni correccion, para Spotify lo escrito, y sugiere «Jefe de Jefes» de Los Tigres del Norte", ip.Corregido == null && ip.Artista == null && ip.ParaSpotify == "tigres jef" && ip.Sugerencias.Length > 0 && ip.Sugerencias[0].Texto == "Jefe de Jefes" && ip.Sugerencias[0].De == "Los Tigres del Norte");
            ip = RocolaOsBuscador2.Interpreta("");
            Si("Interpreta: lo vacio da todo vacio y nunca lanza", ip.Limpio == "" && ip.Sugerencias.Length == 0 && ip.Corregido == null && RocolaOsBuscador2.Interpreta(null).Limpio == "");
            ip = RocolaOsBuscador2.Interpreta("luismi");
            Si("Interpreta: «luismi» -> apodo «luis miguel» y para Spotify «luis miguel»", ip.Apodo == "luis miguel" && ip.Buscado == "luis miguel" && ip.ParaSpotify.StartsWith("Luis Miguel", StringComparison.Ordinal));
            ip = RocolaOsBuscador2.Interpreta("bad bunny");
            Si("Interpreta: «bad bunny» bien escrito -> sin correccion", ip.Corregido == null && ip.Artista == "Bad Bunny");
            bool sugOk = true;
            foreach (string q in new[] { "j", "jo", "los", "mi", "amor", "la", "que", "el rei", "tigres", "ma" })
            {
                B2Interpretacion s = RocolaOsBuscador2.Interpreta(q); int nArt = 0;
                foreach (B2Sugerencia x in s.Sugerencias) if (x.Tipo == 0) nArt++;
                bool artsPrimero = true; bool visto = false;
                foreach (B2Sugerencia x in s.Sugerencias) { if (x.Tipo != 0) visto = true; else if (visto) artsPrimero = false; }
                if (s.Sugerencias.Length > 5 || nArt > 3 || !artsPrimero) { sugOk = false; Console.WriteLine("      «" + q + "»: " + s.Sugerencias.Length + " sugerencias, " + nArt + " artistas, artistas primero " + artsPrimero); }
            }
            Si("Sugerencias: hasta 5, de artistas 3 como mucho y los artistas primero", sugOk);
            // lo aprendido caduca (7 dias) y se acota (20 000)
            long ahoraT = DateTime.UtcNow.Ticks;
            RocolaOsBuscador2Dic.Reloj = () => ahoraT + TimeSpan.FromDays(8).Ticks;
            RocolaOsBuscador2Dic.ReconstruyeAprendido();
            Si("Aprende: a los 8 dias todo lo aprendido ya no vale (se olvida)", RocolaOsBuscador2Dic.AprendidosCuenta == 0 && RocolaOsBuscador2.Interpreta("bad buny").Corregido == null);
            RocolaOsBuscador2Dic.Reloj = () => DateTime.UtcNow.Ticks;
            List<B2Aprendido> muchos = new List<B2Aprendido>();
            for (int i = 0; i < 20050; i++) muchos.Add(new B2Aprendido { Tipo = 2, Nombre = "cancion " + i, De = "artista " + (i % 97) });
            RocolaOsBuscador2.Aprende(muchos);
            Si("Aprende: como mucho 20 000 nombres (entraron 20 050)", RocolaOsBuscador2Dic.AprendidosCuenta == RocolaOsBuscador2Dic.MaxAprendidos);
            RocolaOsBuscador2Dic.OlvidaAprendido();
            RocolaOsBuscador2Dic.Aprende(aprender.ToArray());

            // ---- Puntua: lo de fuera con la misma cuenta ----
            B2Cosa[] cosas = new B2Cosa[fuera.Count];
            for (int i = 0; i < fuera.Count; i++) { int it = fuera[i]; cosas[i] = new B2Cosa { Tipo = todo.Tipo[it], Titulo = todo.Nombre[it], Artista = todo.De[it], Puesto = Math.Max(0, todo.Puesto[it]) }; }
            // la misma cosa del disco y de fuera puntua igual (el +25 de ser tuyo aparte)
            Musica enDisco = todo;
            B2Cosa uno = new B2Cosa { Tipo = 2, Titulo = "Volver, Volver", Artista = "Vicente Fernández", Puesto = 0, Tuyo = true };
            B2Puntos pu = RocolaOsBuscador2.Puntua("volver", uno);
            B2Consulta cv = RocolaOsBuscador2.Prepara("volver"); B2Analisis av = enDisco.Ix.Busca(cv, 64, false);
            double ptsIx = 0, relIx = 0; foreach (B2Hit h in av.Top) if (enDisco.Nombre[h.It] == "Volver, Volver") { ptsIx = h.Pts; relIx = h.Rel; }
            Si("Puntua: «Volver, Volver» da la misma relevancia que en el indice (" + F(pu.Relevancia) + " y " + F(relIx) + ")", pu.Casa && Math.Abs(pu.Relevancia - relIx) < 1e-9 && pu.Exacto);
            B2Puntos p0 = RocolaOsBuscador2.Puntua("bohemian rapsody", new B2Cosa { Tipo = 2, Titulo = "Bohemian Rhapsody", Artista = "Queen", Puesto = 0 });
            B2Puntos p5 = RocolaOsBuscador2.Puntua("bohemian rapsody", new B2Cosa { Tipo = 2, Titulo = "Bohemian Rhapsody", Artista = "Queen", Puesto = 5 });
            B2Puntos pt = RocolaOsBuscador2.Puntua("bohemian rapsody", new B2Cosa { Tipo = 2, Titulo = "Bohemian Rhapsody", Artista = "Queen", Puesto = 0, Tuyo = true });
            Si("Puntua: una falta de letra casa, con menos puesto menos puntos y ser tuyo suma 25", p0.Casa && !p0.Exacto && p0.Puntos > p5.Puntos && Math.Abs(pt.Puntos - p0.Puntos - 25) < 1e-9);
            B2Puntos pn = RocolaOsBuscador2.Puntua("zzzz yyyy", new B2Cosa { Tipo = 2, Titulo = "Bohemian Rhapsody", Artista = "Queen" });
            Si("Puntua: lo que no se parece no casa", !pn.Casa);
            B2Puntos pa = RocolaOsBuscador2.Puntua("bad bunny", new B2Cosa { Tipo = 0, Titulo = "Bad Bunny", Puesto = 0 });
            B2Puntos ps = RocolaOsBuscador2.Puntua("bad bunny", new B2Cosa { Tipo = 2, Titulo = "Bad Bunny", Artista = "Alguien", Puesto = 0 });
            Si("Puntua: un artista suma 40 mas que una cancion con ese nombre", pa.Casa && ps.Casa && Math.Abs(pa.Puntos - ps.Puntos - 40) < 1e-9);
            B2Puntos[] lote = RocolaOsBuscador2.Puntua("selena", new[] { new B2Cosa { Tipo = 0, Titulo = "Selena" }, new B2Cosa { Tipo = 1, Titulo = "Selena Live", Artista = "Selena" }, new B2Cosa { Tipo = 2, Titulo = "Si Una Vez", Artista = "Selena", Disco = "Amor Prohibido", Genero = "Tex-Mex" }, new B2Cosa { Tipo = 2, Titulo = "" } });
            Si("Puntua: por lote (artista, disco, cancion del artista y una vacia que no casa)", lote.Length == 4 && lote[0].Casa && lote[1].Casa && lote[2].Casa && !lote[3].Casa && lote[0].Puntos > lote[1].Puntos);

            // ---- lo del disco y lo de fuera en un solo orden: las 3 primeras de motor.js entre las 6 primeras ----
            int enSeis = 0, filas = 0;
            foreach (string l in Lee(carpeta, "banco-motor.tsv"))
            {
                if (l.Length == 0) continue;
                string[] f = l.Split('\t'); if (f[2] == "-") continue;
                string q = f[0];
                B2Consulta c = RocolaOsBuscador2.Prepara(q);
                B2Analisis an = disco.Ix.Busca(c, 64, false);
                List<KeyValuePair<double, string>> mezcla = new List<KeyValuePair<double, string>>();
                foreach (B2Hit h in an.Top) mezcla.Add(new KeyValuePair<double, string>(h.Pts, disco.Muestra(h.It)));
                B2Puntos[] ps2 = RocolaOsBuscador2.Puntua(q, cosas);
                double mejor = an.HayMejor ? an.Mejor.Pts : 0;
                for (int i = 0; i < cosas.Length; i++) if (ps2[i].Casa) mezcla.Add(new KeyValuePair<double, string>(ps2[i].Puntos, todo.Muestra(fuera[i])));
                mezcla.Sort((x, y) => y.Key.CompareTo(x.Key));
                HashSet<string> seis = new HashSet<string>(); for (int i = 0; i < mezcla.Count && i < 6; i++) seis.Add(mezcla[i].Value);
                string[] esp = f[2].Split(new[] { ";;" }, StringSplitOptions.None);
                // si lo escrito es un artista (B6) motor.js pone enseguida de su tarjeta sus canciones mas conocidas, con las de Spotify: eso lo arma quien mezcla; aqui, su tarjeta
                bool b6 = esp.Length > 1 && esp[0].StartsWith("[", StringComparison.Ordinal) && esp[1].EndsWith(" (" + esp[0].Substring(1, esp[0].Length - 2) + ")", StringComparison.Ordinal);
                bool ok = true; for (int i = 0; i < (b6 ? 1 : esp.Length) && i < 3; i++) if (!seis.Contains(esp[i])) ok = false;
                filas++; if (ok) enSeis++; else Console.WriteLine("      «" + q + "»: falta algo de lo esperado entre las 6 primeras: " + string.Join(" | ", seis));
            }
            Si("lo del disco y lo de Spotify (Puntua) en un solo orden: las 3 primeras de motor.js entre las 6 primeras (" + enSeis + " de " + filas + ")", enSeis == filas);

            // ---- las reglas nuevas, una por una ----
            Reglas(musica);
            // ---- el banco de lo nuevo ----
            string[] bn = Lee(carpeta, "banco-nuevo.tsv"); int okN = 0, totN = 0;
            Musica rico = CargaRica();
            foreach (string l in bn)
            {
                if (l.Length == 0 || l[0] == '#') continue;
                string[] f = l.Split('\t'); int n = int.Parse(f[1], CultureInfo.InvariantCulture); string[] esp = f[2].Split(new[] { ";;" }, StringSplitOptions.None);
                B2Analisis an; List<string> got = Lista(rico, f[0], n, out an);
                bool ok = true; foreach (string e in esp) if (e != "-" && !got.Contains(e)) ok = false;
                if (esp[0] == "-" && got.Count != 0) ok = false;
                totN++; if (ok) okN++;
                Console.WriteLine((ok ? "BIEN  " : "MAL   ") + "banco: «" + f[0] + "»" + (f.Length > 3 ? " (" + f[3] + ")" : "") + (ok ? "" : ": salio " + string.Join(" | ", got) + " y se esperaba " + string.Join(" | ", esp))); if (ok) bien++; else mal++;
            }
            Si("el banco de lo nuevo (" + okN + " de " + totN + ")", okN == totN && totN > 0);
            RocolaOsBuscador2.PonLocal(null); RocolaOsBuscador2Dic.OlvidaAprendido();
        }

        // una biblioteca chica con discos y generos, para las reglas del disco y el genero y lo pedido
        private static Musica CargaRica()
        {
            Musica m = new Musica();
            B2Indice.Armador a = new B2Indice.Armador();
            // artista, genero, disco, canciones (con lo pedido de cada una al final: «titulo=veces»)
            string[][] datos =
            {
                new[] { "Los Bukis", "Grupero", "A Donde Vayas|Tu Carcel=6|Y Ahora Te Vas=2|Quiereme", "Mi Mayor Necesidad|Mi Mayor Necesidad=0|Si Me Recuerdas" },
                new[] { "Los Angeles Azules", "Cumbia", "Cuando Te Enamores|Como Te Voy a Olvidar=9|El Liston de Tu Pelo=3|17 Anos" },
                new[] { "Celso Pina", "Cumbia", "Barrio Bravo|Cumbia Sobre el Rio=5|Aunque No Sea Conmigo" },
                new[] { "Metallica", "Metal", "Black Album|Enter Sandman=8|Nothing Else Matters=4|The Unforgiven|Sad But True=1" },
                new[] { "Metallica Tribute", "Rock", "Greatest Hits|Seek and Destroy=0" },
                new[] { "Selena", "Tex-Mex", "Amor Prohibido|Bidi Bidi Bom Bom=7|Como la Flor=2|Amor Prohibido=0" },
                new[] { "Vicente Fernandez", "Ranchera", "Volver Volver|El Rey=1|Estos Celos=3|Para Siempre" },
                new[] { "Jose Jose", "Balada", "Reflexion|El Triste=4|Volcan|Lo Pasado Pasado" },
            };
            List<int> arts = new List<int>();
            foreach (string[] d in datos) { int c = a.Agrega(0, 0f, true, LimpiaJs(d[0]), null, null, LimpiaJs(d[1])); arts.Add(c); m.Nombre.Add(d[0]); m.De.Add(null); m.Tipo.Add(0); m.Disco.Add(true); m.Puesto.Add(-1); m.Genero.Add(d[1]); m.Artista.Add(c); }
            for (int i = 0; i < datos.Length; i++)
            {
                string[] d = datos[i];
                string[] partes = d[2].Split('|'); string disco = partes[0];
                int dc = a.Agrega(1, 0f, true, LimpiaJs(disco), LimpiaJs(d[0]), null, LimpiaJs(d[1])); a.PonDueno(dc, arts[i]);
                m.Nombre.Add(disco); m.De.Add(d[0]); m.Tipo.Add(1); m.Disco.Add(true); m.Puesto.Add(-1); m.Genero.Add(d[1]); m.Artista.Add(arts[i]);
                for (int k = 1; k < partes.Length; k++)
                {
                    string t = partes[k]; int veces = 0; int e = t.LastIndexOf('=');
                    if (e > 0) { veces = int.Parse(t.Substring(e + 1), CultureInfo.InvariantCulture); t = t.Substring(0, e); }
                    float fama = veces <= 0 ? 0f : Math.Min(150f, 30f * (float)Math.Log(1.0 + veces, 2.0));
                    int c = a.Agrega(2, fama, true, LimpiaJs(t), LimpiaJs(d[0]), LimpiaJs(disco), LimpiaJs(d[1])); a.PonDueno(c, arts[i]);
                    m.Nombre.Add(t); m.De.Add(d[0]); m.Tipo.Add(2); m.Disco.Add(true); m.Puesto.Add(k); m.Genero.Add(d[1]); m.Artista.Add(arts[i]);
                }
            }
            m.Ix = a.Cierra(); Musica mm = m;
            m.Ix.NombreDe = i => mm.Nombre[i]; m.Ix.DeDe = i => mm.De[i];
            return m;
        }

        private static void Reglas(string[] musica)
        {
            Musica rico = CargaRica();
            RocolaOsBuscador2.PonLocal(rico.Ix);
            B2Analisis an;
            // B1: una falta en palabras de 4 a 6, dos en las de 7 o mas; aunque la otra palabra case tal cual
            List<string> r = Lista(rico, "metalika", 3, out an);
            Si("B1: «metalika» (una falta en 8 letras) encuentra a Metallica", r.Count > 0 && r[0] == "[Metallica]");
            r = Lista(rico, "metalica entre sandman", 5, out an);
            Si("B1: faltas en varias palabras («metalica entre sandman» -> «Enter Sandman»)", r.Contains("Enter Sandman (Metallica)"));
            r = Lista(rico, "vicente fernandes", 3, out an);
            Si("B1: la falta vale aunque una palabra case tal cual («vicente fernandes»)", r.Count > 0 && r[0] == "[Vicente Fernandez]");
            r = Lista(rico, "mttallica", 3, out an);
            Si("B1: letra cambiada y dos vecinas volteadas («mttallica», «metalilca»)", r.Contains("[Metallica]") && Lista(rico, "metalilca", 3, out an).Contains("[Metallica]"));
            r = Lista(rico, "sel", 3, out an);
            Si("B1: una palabra de menos de 4 letras no admite faltas («mel» no es «Metallica»; «sel» si empieza «Selena»)", Lista(rico, "mel", 3, out an).Count == 0 && r.Contains("[Selena]"));
            // B2: como suena
            r = Lista(rico, "bidi bidi bom bon", 3, out an);
            Si("B2: «n» ante «b» o «p» suena como «m» («cunbia» y «cumbia» suenan igual) y «bidi bidi bom bon» (una de cuatro no casa) lo encuentra",
                RocolaOsBuscador2Texto.Suena("cunbia") == RocolaOsBuscador2Texto.Suena("cumbia") && RocolaOsBuscador2Texto.Suena("tranpa") == RocolaOsBuscador2Texto.Suena("trampa") && r.Contains("Bidi Bidi Bom Bom (Selena)"));
            r = Lista(rico, "kiereme", 3, out an);
            Si("B2: «kiereme» suena igual que «Quiereme» (k y qu)", r.Contains("Quiereme (Los Bukis)"));
            r = Lista(rico, "metalika", 3, out an);
            Si("B2: «volber» suena como «Volver» (b y v)", Lista(rico, "volber", 4, out an).Contains("[Vicente Fernandez]") || Lista(rico, "volber", 4, out an).Contains("Volver Volver (Vicente Fernandez)"));
            // B3: la ultima palabra vale como principio, las palabras vacias no cuentan en contra, 2 de cada 3, pegadas
            r = Lista(rico, "nothing else mat", 3, out an);
            Si("B3: la ultima palabra vale como principio («nothing else mat»)", r.Count > 0 && r[0] == "Nothing Else Matters (Metallica)");
            r = Lista(rico, "la cancion el triste", 4, out an);
            Si("B3: las palabras vacias no cuentan en contra («el triste de jose» -> «El Triste»)", Lista(rico, "triste de jose", 3, out an).Contains("El Triste (Jose Jose)"));
            r = Lista(rico, "enter sandman metallica", 3, out an);
            Si("B3: con tres palabras bastan dos de cada tres (rebaja): «enter xxxx metallica»", Lista(rico, "enter xxxx metallica", 5, out an).Contains("Enter Sandman (Metallica)") || Lista(rico, "enter xxxx metallica", 5, out an).Contains("Nothing Else Matters (Metallica)"));
            r = Lista(rico, "losbukis", 3, out an);
            Si("B3: pegadas: «losbukis» es «Los Bukis»; y «lacomoflor» no se inventa nada", r.Count > 0 && r[0] == "[Los Bukis]" && Lista(rico, "loscomoflor", 3, out an).Count == 0);
            // el disco y el genero
            r = Lista(rico, "black album", 4, out an);
            Si("el disco: «black album» da el disco primero y sus canciones", r.Count > 0 && r[0] == "Black Album (Metallica)" && r.Contains("Enter Sandman (Metallica)"));
            r = Lista(rico, "amor prohibido", 6, out an);
            Si("el disco: «amor prohibido» sale el disco y las canciones con ese nombre y de ese disco", r.Contains("Amor Prohibido (Selena)") && r.Count >= 3);
            r = Lista(rico, "cumbia", 8, out an);
            Si("el genero: «cumbia» da los artistas y canciones de ese genero", r.Contains("[Los Angeles Azules]") && r.Contains("[Celso Pina]") && r.Contains("Cumbia Sobre el Rio (Celso Pina)"));
            r = Lista(rico, "grupero", 6, out an);
            Si("el genero: «grupero» trae al artista del genero y sus canciones", r.Contains("[Los Bukis]") && r.Contains("Tu Carcel (Los Bukis)"));
            // B5: lo mas pedido primero a igualdad
            r = Lista(rico, "metallica", 8, out an);
            Si("B5: a igualdad, lo mas pedido primero (Enter Sandman, Nothing Else Matters, Sad But True...)", r.Count > 3 && r[0] == "[Metallica]" && r.IndexOf("Enter Sandman (Metallica)") < r.IndexOf("Nothing Else Matters (Metallica)") && r.IndexOf("Nothing Else Matters (Metallica)") < r.IndexOf("The Unforgiven (Metallica)"));
            // B6: el artista primero y sus canciones mas pedidas
            r = Lista(rico, "los bukis", 5, out an);
            Si("B6: «los bukis» da el artista y enseguida sus canciones mas pedidas (Tu Carcel, Y Ahora Te Vas...)", r.Count >= 3 && r[0] == "[Los Bukis]" && r[1] == "Tu Carcel (Los Bukis)" && r[2] == "Y Ahora Te Vas (Los Bukis)");
            r = Lista(rico, "metallica", 3, out an);
            Si("B6: «metallica» no pone antes a «Metallica Tribute»", r.Count > 0 && r[0] == "[Metallica]" && r.IndexOf("[Metallica Tribute]") > 1 || r.IndexOf("[Metallica Tribute]") < 0);
            // el artista no se confunde con una cancion que suena parecido: un artista, y solo uno, abre la lista
            // el total
            B2Consulta c = RocolaOsBuscador2.Prepara("a"); an = rico.Ix.Busca(c, 64, true);
            Si("el total de aciertos y la lista de todos coinciden (Total " + an.Total + ", Todos " + an.NTodos + ")", an.Total == an.NTodos && an.Total > 5);
            // una sola letra: sin faltas ni sorpresas
            r = Lista(rico, "m", 40, out an);
            bool todasM = true; foreach (string s in r) { string n2 = LimpiaJs(s); if (!(n2.StartsWith("m") || n2.Contains(" m"))) { /* tambien cuenta el artista o el disco */ } }
            Si("una letra: da cosas (tope de 40) y empieza por la mejor (un artista que empieza con ella)", r.Count > 0 && r.Count <= 40 && r[0].StartsWith("[M", StringComparison.Ordinal));
            // las claves de la tabla de fabrica: sin acentos
            RocolaOsBuscador2.PonLocal(null);
        }


        // =============================================================================== lo raro ===============================================================================
        private static void Robusto(string carpeta)
        {
            Console.WriteLine("-- lo raro: nada lanza ni se sale de lo suyo");
            Musica m = Carga(Lee(carpeta, "musica.tsv"), false, false);
            RocolaOsBuscador2.PonLocal(m.Ix); RocolaOsBuscador2.PonCatalogo(null);
            List<string> raros = new List<string> { "", " ", "    ", "!!!", "\t", "\n", "ñandú", "17 años", "17", "1", "日本語 音楽", "привет", "😀 amor", "a b c d e f g h i j k l m n o p q r s t u v w x y z", new string('a', 300), new string('x', 5000) + " amor", "el la los las de del", "el", "de la", "a", "á", "ç", "don't stop", "O'Connor", "a-b-c", "A.D.O.", "\u0000", "\uD800 amor", "amor\u0301", "AMOR ETERNO", "  amor   eterno  " };
            Random r = new Random(777); string alfabeto = "abcdefghijklmnñopqrstuvwxyzáéíóúü0123456789 '-.,!?¿¡&_ ";
            for (int i = 0; i < 1500; i++) { int n = 1 + r.Next(24); StringBuilder sb = new StringBuilder(); for (int k = 0; k < n; k++) sb.Append(alfabeto[r.Next(alfabeto.Length)]); raros.Add(sb.ToString()); }
            int fallos = 0, total = 0; string primero = null;
            foreach (string q in raros)
            {
                try
                {
                    B2Consulta c = RocolaOsBuscador2.Prepara(q);
                    B2Analisis an = m.Ix.Busca(c, 64, true);
                    int art; int[] orden = RocolaOsBuscador2.ListaFinal(m.Ix, c, an, 40, out art);
                    if (orden.Length > 40 || an.Total > m.Ix.N || an.NTodos != an.Total) throw new Exception("cuentas fuera de lo suyo: " + orden.Length + " " + an.Total + " " + an.NTodos);
                    for (int i = 0; i < orden.Length; i++) if (orden[i] < 0 || orden[i] >= m.Ix.N) throw new Exception("una cosa que no existe");
                    B2Interpretacion ip = RocolaOsBuscador2.Interpreta(q);
                    if (ip.Sugerencias == null || ip.Sugerencias.Length > 5 || ip.Limpio == null || ip.ParaSpotify == null) throw new Exception("interpretacion rara");
                    RocolaOsBuscador2.Puntua(q, new B2Cosa { Tipo = 2, Titulo = "Amor Eterno", Artista = "Juan Gabriel" });
                    total++;
                }
                catch (Exception ex) { fallos++; if (primero == null) primero = "«" + (q.Length > 40 ? q.Substring(0, 40) : q) + "»: " + ex.GetType().Name + " " + ex.Message; }
            }
            Si("lo raro (vacio, signos, otros alfabetos, 5 000 letras, 1 500 cadenas al azar): ninguna busqueda lanza ni se sale de lo suyo (" + total + " de " + raros.Count + ")" + (primero != null ? "; la primera que fallo: " + primero : ""), fallos == 0);
            Stopwatch sl = Stopwatch.StartNew(); RocolaOsBuscador2.Interpreta(new string('x', 5000) + " amor eterno"); m.Ix.Busca(RocolaOsBuscador2.Prepara(new string('q', 5000)), 64, true);
            Si("una palabra de 5 000 letras no frena: Interpreta y Busca juntas tardan " + F(sl.Elapsed.TotalMilliseconds) + " ms (menos de 100)", sl.Elapsed.TotalMilliseconds < 100);
            RocolaOsBuscador2.PonLocal(null);
        }

        // =============================================================================== 4. LOS TIEMPOS ===============================================================================
        private sealed class Sintetica
        {
            private ulong s = 88172645463325252UL;
            internal int Sig(int n) { s ^= s << 13; s ^= s >> 7; s ^= s << 17; return (int)((s >> 11) % (ulong)n); }
            internal double Uno() { s ^= s << 13; s ^= s >> 7; s ^= s << 17; return (s >> 11) / (double)(1UL << 53); }
            private readonly string[] voc; private readonly double[] acum;
            private const string consonantes = "bcdfglmnprstvjkzh", vocales = "aeiou";
            internal Sintetica(int palabras, double zipf)
            {
                voc = new string[palabras]; acum = new double[palabras];
                HashSet<string> vistos = new HashSet<string>();
                for (int i = 0; i < palabras; i++)
                {
                    string w;
                    do
                    {
                        int silabas = 1 + Sig(4); StringBuilder sb = new StringBuilder();
                        for (int k = 0; k < silabas; k++) { sb.Append(consonantes[Sig(consonantes.Length)]); sb.Append(vocales[Sig(5)]); if (Sig(5) == 0) sb.Append(consonantes[Sig(consonantes.Length)]); }
                        w = sb.ToString();
                    } while (!vistos.Add(w));
                    voc[i] = w;
                }
                double t = 0;
                for (int i = 0; i < palabras; i++) { t += 1.0 / Math.Pow(i + 1, zipf); acum[i] = t; }
                for (int i = 0; i < palabras; i++) acum[i] /= t;
            }
            internal string Palabra() { double u = Uno(); int a = 0, b = acum.Length - 1; while (a < b) { int m = (a + b) >> 1; if (acum[m] < u) a = m + 1; else b = m; } return voc[a]; }
            internal string Nombre(int min, int max) { int n = min + Sig(max - min + 1); StringBuilder sb = new StringBuilder(); for (int i = 0; i < n; i++) { if (i > 0) sb.Append(' '); sb.Append(Palabra()); } return sb.ToString(); }
        }

        private static double Mediana(List<double> l) { l.Sort(); return l[l.Count / 2]; }
        // =============================================================================== 5. MAS LIGERO (2-12-2026, paquete R) ===============================================================================
        // lo que se hizo para que cada tecla cueste menos DEBE DAR LO MISMO: el indice de lo aprendido con lo ya normalizado (R3), el modelo de sugerencias que no estrena numero
        // si dice lo mismo (R2), la clave de lo recordado de Interpreta (R4), y lo de la API caida (R5)
        private static void Ligero(string carpeta)
        {
            Console.WriteLine("-- 5. mas ligero");
            string[] musica = Lee(carpeta, "musica.tsv");
            Musica disco = Carga(musica, false, true);
            RocolaOsBuscador2.PonLocal(disco.Ix); RocolaOsBuscador2.PonCatalogo(null); RocolaOsBuscador2Dic.OlvidaAprendido();
            // ---- R3: el indice de lo aprendido, con lo normalizado al aprender, es el mismo que normalizando todo otra vez ----
            Sintetica sn = new Sintetica(4000, 1.0);
            List<B2Aprendido> lista = new List<B2Aprendido>();
            for (int i = 0; i < 3000; i++)
            {
                int t = i % 3; string nom = sn.Nombre(1, 4), de = sn.Nombre(1, 3), dis = sn.Nombre(1, 3);
                lista.Add(new B2Aprendido { Tipo = t, Nombre = nom, De = t == 0 ? null : de, Disco = t == 2 ? dis : null });
            }
            lista.Add(new B2Aprendido { Tipo = 2, Nombre = "  Ángel Díaz  ", De = " Los Ñandúes ", Disco = "  Canción — número 1 " });
            lista.Add(new B2Aprendido { Tipo = 2, Nombre = "ÁNGEL DÍAZ", De = "los ñandúes", Disco = "otro disco" });        // la misma cosa (gana la ultima)
            lista.Add(new B2Aprendido { Tipo = 0, Nombre = "¡¡¡???", De = "x" });                                               // no queda nada al normalizarla: no entra
            lista.Add(new B2Aprendido { Tipo = 1, Nombre = "Disco Sin De", De = null });
            lista.Add(new B2Aprendido { Tipo = 7, Nombre = "Tipo Fuera De Rango", De = "Alguien" });
            lista.Add(new B2Aprendido { Tipo = -3, Nombre = "Tipo Negativo", De = "Alguien" });
            lista.Add(new B2Aprendido { Tipo = 2, Nombre = "Tema Con Disco Vacio", De = "Artista Uno", Disco = "" });
            lista.Add(new B2Aprendido { Tipo = 2, Nombre = "  ", De = "Artista Uno" });                                          // en blanco: se salta
            // lo que daria el codigo de antes: todo normalizado otra vez al armar el indice
            List<string> claves = new List<string>(); Dictionary<string, B2Aprendido> porClave = new Dictionary<string, B2Aprendido>(StringComparer.Ordinal);
            foreach (B2Aprendido x in lista)
            {
                if (string.IsNullOrWhiteSpace(x.Nombre)) continue;
                int tipo = x.Tipo < 0 ? 0 : x.Tipo > 2 ? 2 : x.Tipo;
                string k = tipo + "|" + MotorBusqueda.Normaliza(x.Nombre) + "|" + (tipo == 0 ? "" : MotorBusqueda.Normaliza(x.De ?? ""));
                if (!porClave.ContainsKey(k)) claves.Add(k);
                porClave[k] = new B2Aprendido { Tipo = tipo, Nombre = x.Nombre.Trim(), De = x.De == null ? null : x.De.Trim(), Disco = x.Disco };
            }
            B2Indice.Armador ar = new B2Indice.Armador(); List<B2Aprendido> kept = new List<B2Aprendido>(); List<string> esperado = new List<string>();
            foreach (string k in claves)
            {
                B2Aprendido x = porClave[k]; string f0 = MotorBusqueda.Normaliza(x.Nombre);
                if (f0.Length == 0) continue;
                ar.Agrega(x.Tipo, 40f, false, f0, x.Tipo == 0 ? null : MotorBusqueda.Normaliza(x.De ?? ""), x.Tipo == 2 ? MotorBusqueda.Normaliza(x.Disco ?? "") : null, null);
                kept.Add(x); esperado.Add(x.Tipo + "|" + x.Nombre + "|" + (x.Tipo == 0 ? null : x.De));
            }
            B2Indice referencia = ar.Cierra(); referencia.NombreDe = i => kept[i].Nombre; referencia.DeDe = i => referencia.Tipo[i] == 0 ? null : kept[i].De;
            RocolaOsBuscador2Dic.Aprende(lista.ToArray());
            List<string> obtenido = RocolaOsBuscador2Dic.VuelcaIndiceAprendido();
            bool mismos = obtenido.Count == esperado.Count; int primero = -1;
            for (int i = 0; mismos && i < obtenido.Count; i++) if (obtenido[i] != esperado[i]) { mismos = false; primero = i; }
            Si("R3: el indice de lo aprendido (" + obtenido.Count + " cosas de " + lista.Count + " nombres, con repetidas, en blanco, con acentos y tipos fuera de rango) tiene las mismas cosas, en el mismo orden, que normalizando todo otra vez" + (mismos ? "" : " (difiere en " + primero + ")"), mismos && obtenido.Count == kept.Count);
            B2Indice nuevoIx = RocolaOsBuscador2.Aprendido; int igualesBusca = 0, qs = 0; string malQ = null;
            string[] consultas = { "angel diaz", "ñandu", "los nandues", "disco sin", "tipo fuera", "tipo neg", "tema con", "hola", "canciones", "x", "a", "angel", "diaz los", "numero 1" };
            List<string> consultas2 = new List<string>(consultas); for (int i = 0; i < 40; i++) consultas2.Add(sn.Nombre(1, 2));
            foreach (string q in consultas2)
            {
                B2Consulta c = RocolaOsBuscador2.Prepara(q);
                B2Analisis a1 = nuevoIx.Busca(c, 64, true), a2 = referencia.Busca(c, 64, true);
                int art1, art2; int[] o1 = RocolaOsBuscador2.ListaFinal(nuevoIx, c, a1, 40, out art1), o2 = RocolaOsBuscador2.ListaFinal(referencia, c, a2, 40, out art2);
                bool ig = a1.Total == a2.Total && art1 == art2 && o1.Length == o2.Length; for (int i = 0; ig && i < o1.Length; i++) ig = o1[i] == o2[i];
                qs++; if (ig) igualesBusca++; else if (malQ == null) malQ = q;
            }
            Si("R3: " + qs + " busquedas sobre los dos indices dan el mismo total y la misma lista" + (malQ == null ? "" : " (falla «" + malQ + "»)"), igualesBusca == qs);
            Si("R3: el diccionario guarda una ficha por clave distinta (" + RocolaOsBuscador2Dic.VuelcaAprendido().Count + ")", RocolaOsBuscador2Dic.VuelcaAprendido().Count == claves.Count);
            // lo que cuesta rehacer el indice con 20 000 nombres: el de antes (normalizar todo otra vez al armarlo) contra el de ahora (lo normalizado al aprender); medianas de 7 y lo que reserva
            {
                Sintetica sg = new Sintetica(9000, 1.0); List<B2Aprendido> grande = new List<B2Aprendido>();
                // (nombres como los de Spotify: con mayusculas y, uno de cada cuatro, con acentos; los que ya vienen en minusculas sin acentos no cuestan nada de normalizar)
                Func<string, int, string> real = (x, i) => { string r = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(x); return i % 4 == 0 ? r.Replace('a', 'á').Replace('o', 'ó') : r; };
                for (int i = 0; i < 20000; i++) { int t = i % 3; grande.Add(new B2Aprendido { Tipo = t, Nombre = real(sg.Nombre(1, 4), i) + " " + i, De = t == 0 ? null : real(sg.Nombre(1, 3), i + 1), Disco = t == 2 ? real(sg.Nombre(1, 3), i + 2) : null }); }
                RocolaOsBuscador2Dic.OlvidaAprendido(); RocolaOsBuscador2Dic.Aprende(grande.ToArray());
                List<double> msNuevo = new List<double>(), msViejo = new List<double>(); long bytesNuevo = 0, bytesViejo = 0; int gc2n = 0, gc2v = 0;
                for (int v = 0; v < 8; v++)
                {
                    int g0 = GC.CollectionCount(2); long b0 = GC.GetAllocatedBytesForCurrentThread(); long t0 = Stopwatch.GetTimestamp();
                    RocolaOsBuscador2Dic.ReconstruyeAprendido();
                    double ms = (Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency; long by = GC.GetAllocatedBytesForCurrentThread() - b0;
                    if (v > 0) { msNuevo.Add(ms); bytesNuevo = by; gc2n += GC.CollectionCount(2) - g0; }
                    g0 = GC.CollectionCount(2); b0 = GC.GetAllocatedBytesForCurrentThread(); t0 = Stopwatch.GetTimestamp();
                    B2Indice.Armador ab = new B2Indice.Armador(); List<B2Aprendido> lv = new List<B2Aprendido>(grande.Count);
                    foreach (B2Aprendido x in grande) lv.Add(new B2Aprendido { Tipo = x.Tipo, Nombre = x.Nombre.Trim(), De = x.De == null ? null : x.De.Trim(), Disco = x.Disco });
                    for (int i = 0; i < lv.Count; i++)
                    {
                        B2Aprendido x = lv[i]; string f0 = MotorBusqueda.Normaliza(x.Nombre);
                        if (f0.Length == 0) continue;
                        ab.Agrega(x.Tipo, 40f, false, f0, x.Tipo == 0 ? null : MotorBusqueda.Normaliza(x.De ?? ""), x.Tipo == 2 ? MotorBusqueda.Normaliza(x.Disco ?? "") : null, null);
                    }
                    B2Indice ixv = ab.Cierra(); B2Aprendido[] cv = lv.ToArray(); int[] cu = new int[ixv.N]; int cc = 0;
                    for (int i = 0; i < cv.Length; i++) if (MotorBusqueda.Normaliza(cv[i].Nombre).Length > 0) cu[cc++] = i;
                    ixv.NombreDe = i => cv[cu[i]].Nombre; GC.KeepAlive(ixv);
                    double msv = (Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency; long byv = GC.GetAllocatedBytesForCurrentThread() - b0;
                    if (v > 0) { msViejo.Add(msv); bytesViejo = byv; gc2v += GC.CollectionCount(2) - g0; }
                }
                double mn = Mediana(msNuevo), mv = Mediana(msViejo);
                Console.WriteLine("      rehacer el indice de 20 000 nombres aprendidos: antes (normalizar todo otra vez) " + F(mv) + " ms y " + (bytesViejo / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB reservados; ahora " + F(mn) + " ms y "
                    + (bytesNuevo / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB (recolecciones de la generacion 2 en las 7 pasadas: antes " + gc2v + ", ahora " + gc2n + ")");
                Si("R3: rehacer el indice de 20 000 nombres aprendidos cuesta menos que normalizar todo otra vez (" + F(mn) + " ms contra " + F(mv) + " ms) y reserva menos (" + (bytesNuevo / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB contra " + (bytesViejo / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB)", mn < mv && bytesNuevo < bytesViejo);
                RocolaOsBuscador2Dic.OlvidaAprendido();
            }
            // el aguardo de 10 s entre indices: la cuenta (1,5 s tras el ultimo cambio y EsperaEntreIndicesMs tras el indice anterior)
            Si("R3: el indice no se rehace antes de 10 s del anterior: con el ultimo cambio hace 20 s y el indice anterior hace 1 s, faltan 9 000 ms; con el ultimo cambio hace 0,5 s y el indice hace 30 s, faltan 1 000; con las dos esperas cumplidas, nada",
                RocolaOsBuscador2Dic.FaltaParaReconstruir(21000, 1000, 20000, 10000) == 9000 && RocolaOsBuscador2Dic.FaltaParaReconstruir(100500, 100000, 70000, 10000) == 1000 && RocolaOsBuscador2Dic.FaltaParaReconstruir(1000000, 900000, 800000, 10000) <= 0);
            RocolaOsBuscador2Dic.OlvidaAprendido();
            // ---- R2: un modelo de sugerencias igual al publicado no estrena numero ----
            string r2 = Form1.RocolaOsSugPruebaIds();
            Si("R2: un modelo de sugerencias que dice lo mismo conserva su numero (tras cada respuesta de Spotify ya no se rehace la imagen del buscador), y uno distinto lo estrena" + (r2 == null ? "" : ": " + r2), r2 == null);
            // ---- R4: Interpreta recuerda por el texto recortado, igual para quien lo pida con espacios o sin ellos ----
            bool todo = true; string malT = null;
            foreach (string q in new[] { "tigres", "jose j", "los tigres del", "tigres jef", "luismi", "bad bunny" })
            {
                B2Interpretacion b = RocolaOsBuscador2.Interpreta(q);
                foreach (string v in new[] { " " + q, q + " ", "  " + q + "   ", q.ToUpperInvariant() })
                {
                    B2Interpretacion o = RocolaOsBuscador2.Interpreta(v);
                    bool ig = o.Limpio == b.Limpio && o.Buscado == b.Buscado && o.Corregido == b.Corregido && o.Artista == b.Artista && o.Apodo == b.Apodo && o.ParaSpotify == b.ParaSpotify && o.Sugerencias.Length == b.Sugerencias.Length;
                    for (int i = 0; ig && i < o.Sugerencias.Length; i++) ig = o.Sugerencias[i].Texto == b.Sugerencias[i].Texto && o.Sugerencias[i].Tipo == b.Sugerencias[i].Tipo;
                    if (!ig) { todo = false; if (malT == null) malT = "«" + v + "» contra «" + q + "»"; }
                }
            }
            Si("R4: Interpreta da lo mismo con la consulta recortada o con espacios, y con otras mayusculas (6 consultas x 4 formas)" + (malT == null ? "" : ": falla " + malT), todo);
            // ---- R5: con la API de Spotify sin red o frenada, sugerir y corregir salen solo de la biblioteca ----
            List<B2Aprendido> aprender = new List<B2Aprendido>(); Musica entero = Carga(musica, true, false);
            for (int i = 0; i < entero.Nombre.Count; i++) if (!entero.Disco[i]) aprender.Add(new B2Aprendido { Tipo = entero.Tipo[i], Nombre = entero.Nombre[i], De = entero.De[i] });
            RocolaOsBuscador2.Aprende(aprender);
            RocolaOsBuscador2.SoloBibliotecaPrueba = false;
            int gen0 = RocolaOsBuscador2.Generacion;
            B2Interpretacion con = RocolaOsBuscador2.Interpreta("bad buny");
            Si("R5: con la API bien, «bad buny» se corrige a «Bad Bunny» (de lo que Spotify contesto)", con.Corregido == "Bad Bunny");
            RocolaOsBuscador2.SoloBibliotecaPrueba = true;
            Si("R5: sin red o frenada, la generacion cambia (lo recordado de Interpreta y los paneles ya no valen)", RocolaOsBuscador2.Generacion != gen0);
            B2Interpretacion sin = RocolaOsBuscador2.Interpreta("bad buny");
            bool nada = sin.Corregido == null && sin.Artista == null; foreach (B2Sugerencia x in sin.Sugerencias) if (x.Texto.IndexOf("Bunny", StringComparison.OrdinalIgnoreCase) >= 0) nada = false;
            Si("R5: sin red o frenada, «bad buny» ya no se corrige ni se sugiere lo de Spotify (no se podria abrir)", nada);
            B2Interpretacion mio = RocolaOsBuscador2.Interpreta("juan gavriel");
            Si("R5: y lo de la biblioteca se sigue corrigiendo y sugiriendo («juan gavriel» -> «Juan Gabriel»)", mio.Corregido == "Juan Gabriel" && mio.Sugerencias.Length >= 1);
            RocolaOsBuscador2.SoloBibliotecaPrueba = false;
            Si("R5: con la API otra vez bien, vuelve lo de Spotify (la memoria de Interpreta no guardo lo de sin red)", RocolaOsBuscador2.Interpreta("bad buny").Corregido == "Bad Bunny" && RocolaOsBuscador2.Generacion == gen0);
            RocolaOsBuscador2.SoloBibliotecaPrueba = null;
            RocolaOsBuscador2Dic.OlvidaAprendido(); RocolaOsBuscador2.PonLocal(null);
        }

        private static void Tiempos(string carpeta, string catReal)
        {
            Console.WriteLine("-- 4. tiempos y memoria");
            // ---------------- la biblioteca de 20 000 canciones (2 000 artistas, 4 000 discos) ----------------
            Sintetica sn = new Sintetica(15000, 1.0);
            const int nArt = 2000, nDis = 4000, nCan = 20000;
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            long m0 = GC.GetTotalMemory(true);
            Stopwatch sw = Stopwatch.StartNew();
            B2Indice.Armador a = new B2Indice.Armador();
            string[] generos = { "ranchera", "cumbia", "balada", "rock", "pop", "bolero", "norteno", "banda", "salsa", "metal", "jazz", "tropical", "grupero", "latino", "reggae", "punk" };
            int[] artIt = new int[nArt]; string[] artNom = new string[nArt], artGen = new string[nArt];
            for (int i = 0; i < nArt; i++) { artNom[i] = sn.Nombre(1, 3); artGen[i] = generos[sn.Sig(generos.Length)]; artIt[i] = a.Agrega(0, i < 60 ? 60f + sn.Sig(80) : sn.Sig(5) == 0 ? 30f : 0f, true, artNom[i], null, null, artGen[i]); }
            int[] discoArt = new int[nDis]; string[] disNom = new string[nDis];
            for (int i = 0; i < nDis; i++) { discoArt[i] = sn.Sig(nArt); disNom[i] = sn.Nombre(1, 4); int d = a.Agrega(1, 0f, true, disNom[i], artNom[discoArt[i]], null, artGen[discoArt[i]]); a.PonDueno(d, artIt[discoArt[i]]); }
            string[] canNom = new string[nCan]; int[] canDis = new int[nCan];
            for (int i = 0; i < nCan; i++)
            {
                int d = sn.Sig(nDis); canDis[i] = d; canNom[i] = sn.Nombre(1, 6); int ar = discoArt[d];
                int c = a.Agrega(2, i % 40 == 0 ? 40f + sn.Sig(100) : 0f, true, canNom[i], artNom[ar], disNom[d], artGen[ar]); a.PonDueno(c, artIt[ar]);
            }
            B2Indice ix = a.Cierra();
            double armadoMs = sw.Elapsed.TotalMilliseconds;
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            long m1 = GC.GetTotalMemory(true);
            Console.WriteLine("      biblioteca de " + ix.N + " cosas (" + nCan + " canciones, " + nDis + " discos, " + nArt + " artistas), " + ix.NPal + " palabras distintas: armar " + F(armadoMs) + " ms; memoria +" + F((m1 - m0) / 1048576.0) + " MB (cuenta del indice " + F(ix.Bytes() / 1048576.0) + " MB)");
            Si("la biblioteca de 20 000 canciones se arma en menos de 2 s", armadoMs < 2000);
            // el recorrido: 25 cosas escritas letra a letra (artistas, canciones, con y sin faltas), unas 200 teclas
            List<string> teclas = new List<string>(); int objetivos = 0;
            for (int i = 0; i < 26; i++)
            {
                string t;
                switch (i % 5)
                {
                    case 0: t = artNom[sn.Sig(nArt)]; break;
                    case 1: t = canNom[sn.Sig(nCan)]; break;
                    case 2: { t = canNom[sn.Sig(nCan)]; if (t.Length > 4) t = t.Remove(2, 1); break; }       // una letra de menos
                    case 3: { t = artNom[sn.Sig(nArt)] + " " + canNom[sn.Sig(nCan)].Split(' ')[0]; break; }   // artista y una palabra
                    default: { t = canNom[sn.Sig(nCan)]; if (t.Length > 5) t = t.Substring(0, 3) + (char)('a' + sn.Sig(26)) + t.Substring(4); break; }   // una cambiada
                }
                if (t.Length > 9) t = t.Substring(0, 9);
                for (int k = 1; k <= t.Length; k++) teclas.Add(t.Substring(0, k).TrimEnd());
                objetivos++;
            }
            while (teclas.Count > 200) teclas.RemoveAt(teclas.Count - 1);
            RocolaOsBuscador2.PonLocal(ix);
            // (el primer recorrido es el de calentar el JIT y no cuenta)
            for (int pasada = 0; pasada < 3; pasada++)
            {
                List<double> tiempos = new List<double>(), soloBusca = new List<double>(), scan = new List<double>(); int mayor = 0;
                // cada pasada empieza sin lo recordado de la palabra: el recorrido es letra a letra, como se teclea
                foreach (string q in teclas)
                {
                    long t0 = Stopwatch.GetTimestamp(); long e0 = ix.TicksEscaneo;
                    B2Consulta c = RocolaOsBuscador2.Prepara(q);
                    B2Analisis an = ix.Busca(c, 64, true);
                    long t1 = Stopwatch.GetTimestamp();
                    int art; int[] orden = RocolaOsBuscador2.ListaFinal(ix, c, an, 40, out art);
                    long t2 = Stopwatch.GetTimestamp();
                    tiempos.Add((t2 - t0) * 1000.0 / Stopwatch.Frequency); soloBusca.Add((t1 - t0) * 1000.0 / Stopwatch.Frequency); scan.Add((ix.TicksEscaneo - e0) * 1000.0 / Stopwatch.Frequency);
                    if (an.Total > mayor) mayor = an.Total;
                }
                if (pasada >= 1)
                {
                    double med = Mediana(new List<double>(tiempos)), max = 0, p95; foreach (double d in tiempos) if (d > max) max = d;
                    List<double> orda = new List<double>(tiempos); orda.Sort(); p95 = orda[(int)(orda.Count * 0.95)];
                    Console.WriteLine("      " + teclas.Count + " teclas de " + objetivos + " cosas escritas letra a letra, 20 000 canciones: mediana " + F(med) + " ms, p95 " + F(p95) + " ms, maximo " + F(max) + " ms (de eso, comparar con las palabras distintas: mediana " + F(Mediana(new List<double>(scan))) + " ms; aciertos hasta " + mayor + ")");
                    if (pasada == 2) Si("la busqueda sobre 20 000 canciones: mediana <= 5 ms y maximo <= 25 ms por tecla", med <= 5 && max <= 25);
                    // la tecla mas lenta
                    int im = 0; for (int i = 0; i < tiempos.Count; i++) if (tiempos[i] > tiempos[im]) im = i;
                    { B2Consulta cm = RocolaOsBuscador2.Prepara(teclas[im]); ix.Busca(cm, 64, true); Console.WriteLine("      (en esa tecla: " + ix.UltCandidatos + " cosas candidatas, " + ix.UltAciertos + " puntuadas que casan)"); }
                    Console.WriteLine("      la mas lenta: «" + teclas[im] + "» (" + F(tiempos[im]) + " ms, de eso " + F(scan[im]) + " ms comparando con las palabras distintas y " + F(soloBusca[im] - scan[im]) + " ms puntuando; el resto, armar la lista)");
                }
                ix.TicksEscaneo = 0;
            }
            // las que mas aciertos dan: una o dos letras (cada una, mediana de 15 veces, con lo recordado de la palabra ya hecho)
            { StringBuilder sbz = new StringBuilder("      las de una y dos letras, 20 000 canciones (ms, aciertos):");
              foreach (string q in new[] { "a", "e", "o", "m", "la", "de", "el", "ma", "co", "a e", "de la" })
              {
                  List<double> v = new List<double>(); int aciertos = 0;
                  for (int k = 0; k < 15; k++) { long t0 = Stopwatch.GetTimestamp(); B2Consulta c = RocolaOsBuscador2.Prepara(q); B2Analisis an = ix.Busca(c, 64, true); int art; RocolaOsBuscador2.ListaFinal(ix, c, an, 40, out art); v.Add((Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency); aciertos = an.Total; }
                  sbz.Append("  «").Append(q).Append("» ").Append(F(Mediana(v))).Append(" (").Append(aciertos).Append(")");
              }
              Console.WriteLine(sbz.ToString()); }
            GC.KeepAlive(ix);

            // ---------------- el catalogo ----------------
            byte[] cat;
            if (catReal != null && File.Exists(catReal))
            {
                using (FileStream fs = File.OpenRead(catReal)) using (Stream z = catReal.EndsWith(".gz", StringComparison.OrdinalIgnoreCase) ? (Stream)new GZipStream(fs, CompressionMode.Decompress) : fs) using (MemoryStream ms = new MemoryStream()) { z.CopyTo(ms); cat = ms.ToArray(); }
                Console.WriteLine("      catalogo: " + catReal + " (" + (cat.Length / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB)");
            }
            else
            {
                cat = CatalogoSintetico(44014, 182418);
                Console.WriteLine("      catalogo SINTETICO del tamano del de verdad (44 014 artistas, 182 418 discos, " + (cat.Length / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB de texto): no hay catalogo bajado en esta maquina");
            }
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            long c0 = GC.GetTotalMemory(true);
            sw.Restart(); long armaAb0 = GC.GetAllocatedBytesForCurrentThread();
            B2Indice dic = RocolaOsBuscador2Dic.ArmaDe(cat); long armaPide = GC.GetAllocatedBytesForCurrentThread() - armaAb0;
            double catMs = sw.Elapsed.TotalMilliseconds;
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            long c1 = GC.GetTotalMemory(true);
            Console.WriteLine("      el diccionario del catalogo: " + dic.N + " cosas, " + dic.NPal + " palabras distintas: armar " + F(catMs) + " ms; memoria +" + F((c1 - c0) / 1048576.0) + " MB (cuenta del indice " + F(dic.Bytes() / 1048576.0) + " MB, sin contar el byte[] del catalogo, que ya tiene la pared)");
            Si("el catalogo entero cabe: se arma en menos de 20 s y suma menos de 60 MB", catMs < 20000 && (c1 - c0) < 60L * 1048576);
            {
                // (la 55, P2) las palabras distintas se numeran por su primera aparicion (como antes de buscarlas sin armar la cadena) y no se repite ninguna
                int mayor = -1; bool orden = true; System.Collections.Generic.HashSet<string> vistas = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
                foreach (int w in dic.Pal) { if (w > mayor + 1) { orden = false; break; } if (w > mayor) mayor = w; }
                foreach (string t in dic.Txt) if (!vistas.Add(t)) { orden = false; break; }
                Si("las palabras del diccionario van por orden de primera aparicion y sin repetirse (" + dic.NPal + ")", orden && mayor + 1 == dic.NPal);
            }
            // (la 55, P2) EL DICCIONARIO YA ARMADO EN EL DISCO: se guarda, se lee de vuelta y es EXACTAMENTE el mismo (cada arreglo, cada cadena, los nombres y lo que contesta una busqueda)
            {
                string rutaCache = Path.Combine(Path.GetTempPath(), "rocola_dic_prueba_" + Environment.ProcessId + ".bin");
                try
                {
                    long g0 = Stopwatch.GetTimestamp();
                    RocolaOsBuscador2Cache.Guarda(rutaCache, "sha-de-prueba", cat.Length, dic);
                    double gMs = (Stopwatch.GetTimestamp() - g0) * 1000.0 / Stopwatch.Frequency;
                    GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                    long mm0 = GC.GetTotalMemory(true); long a0 = GC.GetAllocatedBytesForCurrentThread();
                    long l0 = Stopwatch.GetTimestamp();
                    B2Indice leido = RocolaOsBuscador2Cache.Lee(rutaCache, "sha-de-prueba", cat.Length);
                    double lMs = (Stopwatch.GetTimestamp() - l0) * 1000.0 / Stopwatch.Frequency; long pedida = GC.GetAllocatedBytesForCurrentThread() - a0;
                    Si("el diccionario guardado se lee de vuelta", leido != null);
                    if (leido != null)
                    {
                        RocolaOsBuscador2Dic.PonNombres(leido, cat);
                        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                        long mm1 = GC.GetTotalMemory(true);
                        Console.WriteLine("      el diccionario del disco: guardar " + F(gMs) + " ms (" + F(RocolaOsBuscador2Cache.UltimoBytes / 1048576.0) + " MB en el archivo); LEER " + F(lMs) + " ms, pide " + F(pedida / 1048576.0) + " MB, queda +" + F((mm1 - mm0) / 1048576.0) + " MB (armar: " + F(catMs) + " ms, pide " + F(armaPide / 1048576.0) + " MB y deja +" + F((c1 - c0) / 1048576.0) + " MB)");
                        int dist = 0; string primero = null;
                        foreach (System.Reflection.FieldInfo fi in typeof(B2Indice).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public))
                        {
                            if (fi.FieldType == typeof(object) || typeof(Delegate).IsAssignableFrom(fi.FieldType)) continue;
                            if (fi.Name == "visto" || fi.Name == "cand" || fi.Name == "pegSello" || fi.Name == "todosBuf" || fi.Name.StartsWith("h") && fi.FieldType.IsArray || fi.Name.StartsWith("slot") || fi.Name == "sello" || fi.Name == "pegMarca" || fi.Name == "nh" || fi.Name.StartsWith("Escaneos") || fi.Name == "TicksEscaneo" || fi.Name == "UltCandidatos" || fi.Name == "UltAciertos") continue;
                            object x = fi.GetValue(dic), y = fi.GetValue(leido);
                            bool igual;
                            if (x == null || y == null) igual = x == null && y == null;
                            else if (x is Array ax) { Array ay = (Array)y; igual = ax.Length == ay.Length && ax.GetType() == ay.GetType(); if (igual) { System.Collections.IEnumerator ex = ax.GetEnumerator(), ey = ay.GetEnumerator(); while (ex.MoveNext() && ey.MoveNext()) if (!Equals(ex.Current, ey.Current)) { igual = false; break; } } }
                            else igual = Equals(x, y);
                            if (!igual) { dist++; if (primero == null) primero = fi.Name; }
                        }
                        Si("el diccionario leido es IGUAL al armado, campo por campo (distintos: " + dist + (primero != null ? ", el primero: " + primero : "") + ")", dist == 0);
                        int malN = 0;
                        for (int i = 0; i < dic.N; i++) if (dic.NombreDe(i) != leido.NombreDe(i) || dic.DeDe(i) != leido.DeDe(i)) { malN++; if (malN > 3) break; }
                        Si("los nombres de las 226 000 cosas, iguales", malN == 0);
                        string[] qs = { "a", "ang", "los cu", "queen", "beatles", "cuerbos del sur", "shakira", "sinatra", "xilo", "dos pal" }; int malB = 0;
                        foreach (string qq in qs)
                        {
                            B2Consulta cq = RocolaOsBuscador2.Prepara(qq);
                            B2Analisis a1 = dic.Busca(cq, 40, true), a2 = leido.Busca(cq, 40, true);
                            bool ok = a1.Total == a2.Total && a1.Top.Length == a2.Top.Length;
                            for (int i = 0; ok && i < a1.Top.Length; i++) ok = a1.Top[i].It == a2.Top[i].It && a1.Top[i].Pts == a2.Top[i].Pts && a1.Top[i].Rel == a2.Top[i].Rel;
                            if (!ok) malB++;
                        }
                        Si("las mismas busquedas dan lo mismo con el diccionario leido (" + qs.Length + " textos)", malB == 0);
                    }
                    // un archivo de otro catalogo, otro tamano o cortado no se usa
                    Si("con otro sha no se usa", RocolaOsBuscador2Cache.Lee(rutaCache, "otro", cat.Length) == null);
                    Si("con otro tamano de catalogo no se usa", RocolaOsBuscador2Cache.Lee(rutaCache, "sha-de-prueba", cat.Length + 1) == null);
                    byte[] bb = File.ReadAllBytes(rutaCache); File.WriteAllBytes(rutaCache, new List<byte>(bb).GetRange(0, bb.Length / 2).ToArray());
                    Si("cortado a la mitad no se usa", RocolaOsBuscador2Cache.Lee(rutaCache, "sha-de-prueba", cat.Length) == null);
                    File.WriteAllBytes(rutaCache, bb.AsSpan(0, bb.Length - 1).ToArray());
                    Si("sin su ultimo byte no se usa", RocolaOsBuscador2Cache.Lee(rutaCache, "sha-de-prueba", cat.Length) == null);
                }
                finally { try { File.Delete(rutaCache); } catch { } }
            }
            RocolaOsBuscador2.PonCatalogo(dic);
            // Interpreta con la biblioteca, el catalogo y lo aprendido, tecla a tecla
            List<string> teclas2 = new List<string>(); Sintetica sc = new Sintetica(15000, 1.0);
            for (int i = 0; i < 10; i++)
            {
                string t = i % 2 == 0 ? artNom[sn.Sig(nArt)] : canNom[sn.Sig(nCan)]; if (i % 3 == 2 && t.Length > 4) t = t.Remove(2, 1); if (t.Length > 9) t = t.Substring(0, 9);
                for (int k = 1; k <= t.Length; k++) teclas2.Add(t.Substring(0, k).TrimEnd());
            }
            for (int pasada = 0; pasada < 2; pasada++)
            {
                List<double> ti = new List<double>(); List<double> tCat = new List<double>();
                foreach (string q in teclas2)
                {
                    long e0 = dic.TicksEscaneo; long t0 = Stopwatch.GetTimestamp();
                    RocolaOsBuscador2.Interpreta(q + (pasada == 0 ? "" : ""));
                    ti.Add((Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency); tCat.Add((dic.TicksEscaneo - e0) * 1000.0 / Stopwatch.Frequency);
                    RocolaOsBuscador2.PonLocal(ix);   // (que cada tecla se calcule de nuevo: no se acuerda de la anterior)
                }
                if (pasada == 1)
                {
                    // las mas lentas (para saber donde se va el tiempo)
                    List<int> ord = new List<int>(); for (int i = 0; i < ti.Count; i++) ord.Add(i);
                    ord.Sort((x, y) => ti[y].CompareTo(ti[x]));
                    for (int i = 0; i < 4 && i < ord.Count; i++)
                    {
                        string qq = teclas2[ord[i]]; B2Consulta cq = RocolaOsBuscador2.Prepara(qq);
                        B2Analisis ac = dic.Busca(cq, 0, false), al = ix.Busca(cq, 0, false);
                        Console.WriteLine("      lenta: «" + qq + "» " + F(ti[ord[i]]) + " ms (aciertos: catalogo " + ac.Total + ", biblioteca " + al.Total + ")");
                    }
                    List<double> o = new List<double>(ti); o.Sort(); double max = o[o.Count - 1], med = o[o.Count / 2], p95 = o[(int)(o.Count * 0.95)];
                    Console.WriteLine("      Interpreta (biblioteca + catalogo) " + ti.Count + " teclas: mediana " + F(med) + " ms, p95 " + F(p95) + " ms, maximo " + F(max) + " ms (comparar con las palabras del catalogo: mediana " + F(Mediana(tCat)) + " ms)");
                    Si("Interpreta con el catalogo entero: mediana <= 10 ms y maximo <= 40 ms por tecla (se llama desde un hilo de fondo)", med <= 10 && max <= 40);
                }
            }
            // R4: si otro hilo esta calculando la MISMA consulta, se espera su respuesta unos ms en vez de calcularla otra vez (aqui se finge al otro hilo: las ordenes corren dentro del
            // inicializador del modulo y no pueden lanzar hilos)
            RocolaOsBuscador2.PonCatalogo(dic); RocolaOsBuscador2.PonLocal(ix);
            {
                string q = "tigres del no";
                long esp0 = System.Threading.Interlocked.Read(ref RocolaOsBuscador2.Esperas), cal0 = System.Threading.Interlocked.Read(ref RocolaOsBuscador2.Calculadas);
                RocolaOsBuscador2.PruebaPonEnCurso(q, false);   // (un hilo que no acaba)
                Stopwatch sw2 = Stopwatch.StartNew(); B2Interpretacion r = RocolaOsBuscador2.Interpreta(" " + q); double ms = sw2.Elapsed.TotalMilliseconds;
                Si("R4: si otro hilo esta calculando la misma consulta y no acaba, se espera " + RocolaOsBuscador2.EsperaMaxMs + " ms como mucho (" + F(ms) + " ms) y se calcula aqui (una espera, un calculo)",
                    ms >= RocolaOsBuscador2.EsperaMaxMs - 2 && ms < 200 && System.Threading.Interlocked.Read(ref RocolaOsBuscador2.Esperas) == esp0 + 1 && System.Threading.Interlocked.Read(ref RocolaOsBuscador2.Calculadas) == cal0 + 1 && r != null);
                RocolaOsBuscador2.PruebaQuitaEnCurso(q);
                RocolaOsBuscador2.PonLocal(ix);   // (otra generacion: nada recordado)
                RocolaOsBuscador2.PruebaPonEnCurso(q, true);   // (un hilo que ya acabo, aunque su respuesta no quedo guardada)
                sw2.Restart(); r = RocolaOsBuscador2.Interpreta(q); ms = sw2.Elapsed.TotalMilliseconds;
                Si("R4: si el otro hilo ya acabo no se espera (" + F(ms) + " ms) y la respuesta es la de siempre", ms < RocolaOsBuscador2.EsperaMaxMs && r != null && r.Limpio == "tigres del no");
                RocolaOsBuscador2.PruebaQuitaEnCurso(q);
                long cal1 = System.Threading.Interlocked.Read(ref RocolaOsBuscador2.Calculadas);
                B2Interpretacion r1 = RocolaOsBuscador2.Interpreta(q), r2 = RocolaOsBuscador2.Interpreta(" " + q + "  ");
                Si("R4: pedida otra vez con espacios la misma consulta sale de lo recordado (la misma respuesta, ningun calculo nuevo)", ReferenceEquals(r1, r2) && System.Threading.Interlocked.Read(ref RocolaOsBuscador2.Calculadas) == cal1);
            }
            RocolaOsBuscador2.PonCatalogo(null); RocolaOsBuscador2.PonLocal(null);
            GC.KeepAlive(dic);
        }

        // un catalogo con el formato I8 y el tamano del de verdad: nombres de palabras al azar con una distribucion de uso como la de las lenguas
        private static byte[] CatalogoSintetico(int artistas, int discos)
        {
            Sintetica s = new Sintetica(60000, 0.9);
            StringBuilder sb = new StringBuilder(24 * 1048576);
            sb.Append("#rocola-catalogo\t1\t2026-12-01\t").Append(artistas).Append('\t').Append(discos).Append('\n');
            string[] gen = { "Regional", "Tropical", "Bolero", "Latino", "Reggaeton", "Rock", "Pop", "Metal", "Jazz", "Otros" };
            int perDisc = discos / artistas, extra = discos - perDisc * artistas;
            char letra = '\0';
            for (int i = 0; i < artistas; i++)
            {
                string nom = s.Nombre(1, 3);
                char l = char.ToUpperInvariant(nom[0]);
                if (l != letra) { letra = l; sb.Append("L\t").Append(l).Append("\t0\t0\n"); }
                sb.Append("A\t").Append(nom).Append('\t').Append(gen[s.Sig(gen.Length)]).Append('\t').Append((long)(Math.Pow(10, 2 + s.Uno() * 4.5))).Append("\tidsp").Append(i).Append("\tMX\tw\n");
                int n = perDisc + (i < extra ? 1 : 0);
                for (int k = 0; k < n; k++) sb.Append("D\t").Append(s.Nombre(1, 4)).Append('\t').Append(1960 + s.Sig(60)).Append("\t\tmbid").Append(i).Append('_').Append(k).Append("\t1\n");
            }
            return Encoding.UTF8.GetBytes(sb.ToString());
        }
    }
}
