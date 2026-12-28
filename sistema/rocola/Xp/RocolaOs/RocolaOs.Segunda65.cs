// (la 65) LA SEGUNDA PREGUNTA A SPOTIFY (clave «busca_mejor»). Spotify no sabe quien escribio una cancion: «agustin lara con mijares» no trae nada de
// Mijares. Si un lado es un autor de la tabla y en la respuesta no hay nada de los dos, se pregunta UNA vez mas, «cantante titulo» («mijares maria
// bonita»), y las dos respuestas se juntan. El titulo: (a) un disco del cantante (catalogo abierto o lo tuyo) que se llama como una cancion del autor;
// (b) la cancion de ese autor que mas veces esta en la biblioteca (contada de fondo); (c) la lista corta de abajo, a mano.
#if ROCOLA_GPU
using System;
using System.Collections.Generic;

namespace Rocola
{
    public partial class Form1
    {
        // de cada autor importante, sus canciones mas conocidas (nombre como en la tabla, ya sin acentos); la primera es la que se pide
        private static readonly string[] rocolaOsO65Famosas =
        {
            "agustin lara:maria bonita;solamente una vez;noche de ronda", "consuelo velazquez:besame mucho;cachito", "alvaro carrillo:sabor a mi;la mentira",
            "roberto cantoral:el reloj;la barca", "maria grever:jurame;cuando vuelva a tu lado", "armando manzanero:somos novios;adoro;contigo aprendi",
            "alberto dominguez:perfidia;frenesi", "gonzalo curiel:vereda tropical", "vicente garrido:no me platiques mas", "jose alfredo jimenez:el rey;si nos dejan;un mundo raro",
            "cuco sanchez:fallaste corazon;la cama de piedra", "tomas mendez:cucurrucucu paloma;paloma negra", "juan gabriel:amor eterno;querida;hasta que te conoci",
            "martin urieta:mujeres divinas", "joan sebastian:tatuajes;secreto de amor", "marco antonio solis:si no te hubieras ido;mi eterno amor secreto",
            "ana gabriel:quien como tu;simplemente amigos", "manuel m ponce:estrellita", "chucho monge:mexico lindo y querido;la feria de las flores",
            "pepe guizar:guadalajara", "ruben fuentes:la bikina", "chava flores:sabado distrito federal", "ruben mendez:", "luis demetrio:la puerta",
            "gabriel ruiz:amor amor amor", "luis arcaraz:viajera;prisionero del mar", "ernesto cortazar:amor con amor se paga", "jose jose:",
            "napoleon:pajarillo;hombre", "claudio estrada:contigo", "jose antonio zorrilla:", "lorenzo barcelata:maria elena", "ricardo palmerin:peregrina",
            "guty cardenas:nunca", "rafael hernandez:capullito de aleli;silencio", "jose angel espinoza:echame a mi la culpa", "juan zaizar:cruz de olvido",
        };

        private Dictionary<int, string> rocolaOsO65DeAutor;   // autor -> su cancion mas repetida en la biblioteca (se cuenta de fondo al armar el indice)
        private void RocolaOsO65CuentaAutores(B2Indice ix)
        {
            Dictionary<string, int> veces = new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<int, string> mas = new Dictionary<int, string>(); Dictionary<int, int> cuantas = new Dictionary<int, int>();
            for (int it = 0; it < ix.N; it++)
            {
                if (ix.Tipo[it] != 2) continue;
                string t = ix.Palabras(it, 0);
                if (t.Length > 3 && char.IsAsciiDigit(t[0]) && char.IsAsciiDigit(t[1]) && t[2] == ' ') t = t.Substring(3);
                int[] a = RocolaOsAutores.De(t);
                if (a.Length == 0) continue;
                int n; veces.TryGetValue(t, out n); veces[t] = ++n;
                foreach (int au in a) { int c; cuantas.TryGetValue(au, out c); if (n > c || (n == c && RocolaOsO65Puesto2(au, t) < RocolaOsO65Puesto2(au, mas[au]))) { cuantas[au] = n; mas[au] = t; } }   // (a igualdad, la mas conocida)
            }
            rocolaOsO65DeAutor = mas;
        }

        private static int RocolaOsO65Puesto2(int autor, string titulo)
        {
            string de = MotorBusqueda.Normaliza(RocolaOsAutores.Nombre(autor)) + ":";
            foreach (string r in rocolaOsO65Famosas)
                if (r.StartsWith(de, StringComparison.Ordinal)) { int i = Array.IndexOf(r.Substring(de.Length).Split(';'), titulo); return i < 0 ? 99 : i; }
            return 99;
        }
        private static string RocolaOsO65Famosa(int autor, string titulo)   // titulo != null: ¿esta en su lista?; null: la primera
        {
            string de = MotorBusqueda.Normaliza(RocolaOsAutores.Nombre(autor)) + ":";
            foreach (string r in rocolaOsO65Famosas)
            {
                if (!r.StartsWith(de, StringComparison.Ordinal)) continue;
                foreach (string s in r.Substring(de.Length).Split(';'))
                    if (s.Length > 0 && (titulo == null || s == titulo)) return s;
                break;
            }
            return null;
        }

        // el titulo que se le pide con el cantante
        private string RocolaOsO65Titulo2(int autor, string cantante)
        {
            string otro = null;
            foreach (B2Indice x in new[] { RocolaOsBuscador2.Catalogo, rocolaOsB2Ix })
            {
                if (x == null) continue;
                B2Consulta c = RocolaOsBuscador2.Prepara(cantante);
                if (c.Vacio) return null;
                foreach (B2Hit h in x.Busca(c, 300, false, 1).Top)
                {
                    if (x.Palabras(h.It, 1) != cantante) continue;
                    string t = x.Palabras(h.It, 0);
                    if (!RocolaOsAutores.Escribio(autor, t)) continue;
                    if (RocolaOsO65Famosa(autor, t) != null) return t;
                    if (otro == null) otro = t;
                }
                if (otro != null) return otro;
            }
            Dictionary<int, string> d = rocolaOsO65DeAutor; string mas;
            if (d != null && d.TryGetValue(autor, out mas)) return mas;
            return RocolaOsO65Famosa(autor, null);
        }

        // ¿la respuesta ya trae algo de los dos? (el cantante con un titulo de ese autor, o los dos juntos en el credito)
        private static bool RocolaOsO65DeLosDos(RocolaOsSpotifyCatalogoBusqueda b, string x, string y, int autor, string cantante)
        {
            foreach (RocolaOsSpotifyCatalogoCancion c in b.Canciones)
            {
                if (c == null) continue;
                string a = MotorBusqueda.Normaliza(c.Artista ?? "");
                if (RocolaOsO65Tiene(a, x) && RocolaOsO65Tiene(a, y)) return true;
                if (RocolaOsO65Tiene(a, cantante) && RocolaOsAutores.Escribio(autor, MotorBusqueda.Normaliza(RocolaOsO65Base(c.Titulo ?? "")))) return true;
            }
            foreach (RocolaOsSpotifyCatalogoDisco d in b.Discos)
            {
                if (d == null) continue;
                string a = MotorBusqueda.Normaliza(d.Artista ?? "");
                if (RocolaOsO65Tiene(a, cantante) && RocolaOsAutores.Escribio(autor, MotorBusqueda.Normaliza(RocolaOsO65Base(d.Nombre ?? "")))) return true;
            }
            return false;
        }

        // ¿esto es de los dos? (los dos en el credito, o uno cantando lo que escribio el otro)
        private static bool RocolaOsO65DeAmbos(RocolaOsPlan65 p, string titulo, string de)
        {
            string a = MotorBusqueda.Normaliza(de ?? "");
            bool x = RocolaOsO65Tiene(a, p.X), y = RocolaOsO65Tiene(a, p.Y);
            if (x && y) return true;
            if ((!x || p.AutorY < 0) && (!y || p.AutorX < 0)) return false;
            string t = MotorBusqueda.Normaliza(RocolaOsO65Base(titulo ?? ""));
            return (y && p.AutorX >= 0 && RocolaOsAutores.Escribio(p.AutorX, t)) || (x && p.AutorY >= 0 && RocolaOsAutores.Escribio(p.AutorY, t));
        }
        // (el celular) las canciones y los discos de los dos, delante; lo demas, en su orden
        private static RocolaOsSpotifyCatalogoBusqueda RocolaOsO65DeLosDosDelante(RocolaOsPlan65 p, RocolaOsSpotifyCatalogoBusqueda b)
        {
            Func<string, string, bool> suya = (titulo, de) => RocolaOsO65DeAmbos(p, titulo, de);
            RocolaOsSpotifyCatalogoBusqueda r = new RocolaOsSpotifyCatalogoBusqueda { Consulta = b.Consulta, Tomada = b.Tomada };
            r.Canciones.AddRange(b.Canciones.FindAll(c => c != null && suya(c.Titulo, c.Artista))); r.Canciones.AddRange(b.Canciones.FindAll(c => c != null && !suya(c.Titulo, c.Artista)));
            r.Discos.AddRange(b.Discos.FindAll(d => d != null && suya(d.Nombre, d.Artista))); r.Discos.AddRange(b.Discos.FindAll(d => d != null && !suya(d.Nombre, d.Artista)));
            r.Artistas.AddRange(b.Artistas);
            return r;
        }

        // «cantante titulo», o null si no hace falta. b: la PRIMERA respuesta. Se decide una vez por busqueda
        private string RocolaOsO65Segunda(RocolaOsPlan65 p, RocolaOsSpotifyCatalogoBusqueda b)
        {
            if (p.SegundaVista) return p.Segunda;
            p.SegundaVista = true; p.Segunda = null;
            if (!p.Mejor || !p.Dos || b == null || (p.AutorX < 0 && p.AutorY < 0)) return null;
            int autor = p.AutorX >= 0 ? p.AutorX : p.AutorY;
            string cantante = p.AutorX >= 0 ? p.Y : p.X;
            if (RocolaOsO65DeLosDos(b, p.X, p.Y, autor, cantante)) return null;
            if (p.AutorX >= 0 && p.AutorY >= 0 && RocolaOsO65DeLosDos(b, p.X, p.Y, p.AutorY, p.X)) return null;
            string t = RocolaOsO65Titulo2(autor, cantante);
            if (t != null) p.Segunda = cantante + " " + t;
            return p.Segunda;
        }

        internal Func<string, RocolaOsSpotifyCatalogoBusqueda> RocolaOsO65PruebaMemoria;   // (--prueba-busca65: la memoria de una Spotify de juguete)
        private RocolaOsSpotifyCatalogoBusqueda RocolaOsO65Ya(string q) { return RocolaOsO65PruebaMemoria != null ? RocolaOsO65PruebaMemoria(q) : RocolaOsSpotifyCatalogoApi.BuscaYa(q); }

        // ya con la primera respuesta en la mano: se pide la segunda (una por busqueda escrita; la memoria, el freno del 429 y «ya se escribio otra cosa» como las demas)
        private string rocolaOsO65Pedida;
        private void RocolaOsO65PideSegunda(RocolaOsSpotifyCatalogoBusqueda b)
        {
            string escrito = rocolaOsSpEscrito;
            RocolaOsPlan65 p = RocolaOsO65De(escrito);
            if (p == null || b == null) return;
            string q = RocolaOsO65Segunda(p, b);
            if (q == null || rocolaOsO65Pedida == q || RocolaOsSpotifyCatalogoApi.BuscaYa(q) != null) return;
            if (!p.Flojo) { RocolaOsO65Manda(escrito, q, b); return; }
            // un nombre que nadie conoce puede ir a medio teclear: se le da segundo y medio; si se sigue escribiendo, no se pide
            if (rocolaOsO65Reloj != null) rocolaOsO65Reloj.Dispose();
            rocolaOsO65Reloj = new System.Threading.Timer(delegate
            {
                RocolaOs.Encarga("spotify_catalogo:segunda_espera", delegate { if (searchOpen && rocolaOsSpEscrito == escrito && rocolaOsO65Pedida != q) RocolaOsO65Manda(escrito, q, b); });
            }, null, 1500, System.Threading.Timeout.Infinite);
        }
        private System.Threading.Timer rocolaOsO65Reloj;
        private void RocolaOsO65Manda(string escrito, string q, RocolaOsSpotifyCatalogoBusqueda b)
        {
            if (RocolaOsSpotifyCatalogoApi.Frena || RocolaOsSpotifyCatalogoApi.SinRed || !RocolaOsSpotifyCatalogoApi.HayLlave) return;
            rocolaOsO65Pedida = q;
            RocolaOs.Apunta("spotify_catalogo", "buscador: nada de los dos en la respuesta; se pregunta una vez mas por «" + q + "»");
            RocolaOsSpotifyCatalogoApi.BuscaAparte(q, delegate (object r, string error)
            {
                RocolaOs.Encarga("spotify_catalogo:segunda", delegate { RocolaOsO65LlegoSegunda(escrito, b, r as RocolaOsSpotifyCatalogoBusqueda); });
            }, RocolaOsSpotifyCatalogoApi.NivelAbre, delegate { return searchOpen && rocolaOsSpEscrito == escrito; });
        }

        private void RocolaOsO65LlegoSegunda(string escrito, RocolaOsSpotifyCatalogoBusqueda primera, RocolaOsSpotifyCatalogoBusqueda segunda)
        {
            try
            {
                if (rocolaOsO65Pedida != null && segunda == null) rocolaOsO65Pedida = null;   // (fallo o se dejo: otra vez si se vuelve a escribir)
                if (segunda == null || !searchOpen || rocolaOsSpEscrito != escrito || rocolaOsSpXp == null || searchOverlay == null || string.IsNullOrEmpty(searchOverlay.Escrito)
                    || searchOverlay.ModoAtajo != null || rocolaOsSpReservando) return;
                rocolaOsO65Pedida = null;
                List<SearchItem> antes = searchOverlay.Results;
                rocolaOsSpEstM = null;   // (la lista guardada era sin la segunda)
                int nSp;
                List<SearchItem> m = RocolaOsSpotifyMezcla2Estable(rocolaOsSpXp, primera, escrito, false, out nSp);
                // quien ya anda entre las tarjetas: lo que ve no se mueve; lo nuevo, al final
                if (searchOverlay.FocusResults && antes != null)
                {
                    m = RocolaOsO65SinMover(antes, m);
                    rocolaOsSpEstM = new List<SearchItem>(m);
                }
                RocolaOsSpotifyCatalogoPoneResultados(m, RocolaOsSpLocales() + nSp);
            }
            catch (Exception ex) { RocolaOs.Falla("spotify_catalogo", "la segunda respuesta", ex); }
        }
        private static List<SearchItem> RocolaOsO65SinMover(List<SearchItem> antes, List<SearchItem> nueva)
        {
            List<SearchItem> m = new List<SearchItem>(antes);
            HashSet<string> ya = new HashSet<string>(StringComparer.Ordinal);
            foreach (SearchItem it in antes) ya.Add(it.Kind + "|" + it.Display);
            foreach (SearchItem it in nueva) if (ya.Add(it.Kind + "|" + it.Display)) m.Add(it);
            return m;
        }
    }
}
#endif
