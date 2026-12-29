// LA PARED POR GENEROS: EL CATALOGO Y SUS PORTADAS (fase 11, grupo pared-generos; PLAN_PARED_GENEROS.md; FASE11_pared-generos.md).
// Lo que no toca la pantalla: bajar el catalogo de la rocola (la version «catalogo» de GitHub del repositorio publico, sin llave), leerlo
// y guardarlo en el DISCO de la rocola (nunca en datos.img), y bajar las portadas del Cover Art Archive al verse. Nada de esto pregunta a la
// API de Spotify. La pantalla (RocolaOs.ParedGeneros.cs) solo lee lo que dejan aqui.
//
// EL FORMATO «I8» (contrato con el grupo catalogo-datos): texto UTF-8 en gzip, campos separados por tabuladores:
//   #rocola-catalogo	1	fecha	artistas	discos
//   L	letra	artistas	discos                                   (las letras: # y de la A a la Z)
//   A	nombre	genero	fama	id_spotify	pais	w|m          (los artistas de la letra, del mas al menos famoso)
//   D	nombre	ano	id_spotify	mbid_grupo	portada(1|0)	[marcas]   (tras cada A, sus discos, del mas al menos escuchado; la columna 7, desde el
//                                                              27-11-2026, dice por que no va en la pared: letras de RocolaOs.ParedExclusiones.cs; un
//                                                              rocola-xp viejo la ignora, y este lee tambien el catalogo sin ella)
// Y a su lado rocola_catalogo.txt, con su sha256 y sus bytes («sha256=HEX» y «bytes=N»; vale tambien la salida de sha256sum).
// En memoria: los bytes sin comprimir y un indice por letra (donde empieza y acaba); los discos de una letra se leen al armarla.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        // (8-12-2026, la 55, encargo PB, MEMORIA-R2-2) LO LEIDO DE UNA LETRA VIVE EN MENOS OBJETOS: cada letra leida dejaba ~3 MB vivos (unos 9 000 discos,
        // cada uno con su nombre, su id de Spotify, su mbid y su clave como cadenas: ~300 bytes por disco) y eso es lo que copiaba cada limpieza de la memoria
        // al hojear la pared (las de 60-70 ms: «se traba un poco al pasar rapido de letra»). Ahora esos textos se quedan DONDE ESTAN, en el catalogo ya
        // descomprimido (RocolaOsPgCatalogo.Datos, que vive mientras la letra: Datos del artista), y se hacen cadena SOLO AL PEDIRLOS: casi todos los discos de
        // una letra no entran en la pared (no tienen la portada a la mano, o son de cine o de juegos) y de ellos solo se miran las marcas, la portada y el mbid,
        // y el mbid se mira sin hacer la cadena (MbidEn). Lo pedido es letra por letra lo que se leia antes: el mismo texto del archivo con el mismo Trim (si
        // trae algo que recortar o no es ASCII, se guarda la cadena como antes) y el mismo mbid validado. Se demuestra con --prueba-pared-armado (la lectura
        // campo por campo y el armado casilla por casilla contra el codigo de antes) y los volcados de la pared.
        internal sealed class RocolaOsPgArtista
        {
            internal string Nombre = "", Genero = "Otros";
            internal string Marcas = "";                     // (27-11-2026) lo que saca de la pared a todos sus discos (genero o nombre: RocolaOs.ParedExclusiones.cs)
            internal int Fama;
            internal readonly List<RocolaOsPgDisco> Discos = new List<RocolaOsPgDisco>();
            // (5-12-2026, encargo de la 51) LA CLAVE DEL ARTISTA PRINCIPAL (RocolaOsPgNombres.ClaveArtista), una sola vez como la ClaveParecida del disco
            // (antes, en cada armado de la letra); dos hilos que la calculen a la vez guardan la misma cadena
            private string claveParecida;
            internal string ClaveParecida { get { string k = claveParecida; if (k == null) { k = RocolaOsPgNombres.ClaveArtista(Nombre); claveParecida = k; } return k; } }
            // (la 55, PB) el catalogo descomprimido de donde se leyo (null: los textos van guardados como cadenas, como en la prueba del armado)
            internal byte[] Datos;
            // el id de Spotify del artista (nadie lo usa en la pared: solo la prueba), sacado del catalogo al pedirlo
            private string idSpotify; private int idIni, idLen;
            internal string IdSpotify { get { return idSpotify ?? RocolaOsPgTrozo(Datos, idIni, idLen); } set { idSpotify = value ?? ""; } }
            internal void IdEnCatalogo(int ini, int largo) { idSpotify = null; idIni = ini; idLen = largo; }
        }
        // (la 55, PB) un texto del catalogo, tal cual (ASCII o UTF-8: lo mismo que Encoding.UTF8.GetString de antes)
        internal static string RocolaOsPgTrozo(byte[] d, int ini, int largo) { return largo <= 0 || d == null ? "" : Encoding.UTF8.GetString(d, ini, largo); }
        // ¿el campo [ini, fin) se puede guardar donde esta? Solo ASCII y sin nada que Trim quitaria a los lados (ni espacios ni controles: lo que sea de
        // 0x20 o menos manda a guardar la cadena recortada, como antes). Vacio, si (es «»).
        internal static bool RocolaOsPgTalCual(byte[] d, int ini, int fin)
        {
            if (fin <= ini) return true;
            if (d[ini] <= 0x20 || d[fin - 1] <= 0x20) return false;
            for (int i = ini; i < fin; i++) if (d[i] >= 0x80) return false;
            return true;
        }
        internal sealed class RocolaOsPgDisco
        {
            internal RocolaOsPgArtista Art;
            internal string Marcas = "";                     // (27-11-2026) s j m k i d h: la columna 7 del archivo y lo que dice su nombre (RocolaOs.ParedExclusiones.cs)
            internal bool Portada;
            // (5-12-2026, encargo de la 51) sin el ano (columna 3): nadie lo usaba y era una cadena mas por disco al leer la letra
            // (la 55, PB) EL NOMBRE, EL ID DE SPOTIFY, EL MBID Y LA CLAVE: la cadena si ya se pidio (o si se guardo asi al leer); si no, donde estan en el
            // catalogo (Art.Datos). Dos hilos que las pidan a la vez guardan la misma cadena (como ClaveParecida)
            private string nombre, idSpotify, mbid, clave;
            private int nomIni, nomLen, idIni, mbIni;
            private byte idLen, mbLen;
            // EL NOMBRE: se guarda al pedirlo (lo piden los que entran en la pared: va al Album y se ordena con el)
            internal string Nombre { get { string s = nombre; if (s == null) { s = RocolaOsPgTrozo(Art.Datos, nomIni, nomLen); nombre = s; } return s; } set { nombre = value ?? ""; } }
            // sin guardarlo (para lo que solo se mira una vez: la clave de parecido)
            private string NombreDeUnaVez { get { return nombre ?? RocolaOsPgTrozo(Art.Datos, nomIni, nomLen); } }
            // EL ID DE SPOTIFY: solo al abrir el disco (y en la clave de los que no traen mbid): no se guarda
            internal string IdSpotify { get { return idSpotify ?? RocolaOsPgTrozo(Art.Datos, idIni, idLen); } set { idSpotify = value ?? ""; } }
            // EL MBID: se guarda al pedirlo (lo piden la portada de los que entran y la clave)
            internal string Mbid { get { string s = mbid; if (s == null) { s = RocolaOsPgTrozo(Art.Datos, mbIni, mbLen); mbid = s; } return s; } set { mbid = value ?? ""; } }
            // sin guardarlo (lo que falta y se le da al relleno)
            internal string MbidDeUnaVez { get { return mbid ?? RocolaOsPgTrozo(Art.Datos, mbIni, mbLen); } }
            // LA CLAVE (la misma cuenta que se hacia al leer): el mbid; sin el, «sp-» y el id; sin los dos, «n-» y los nombres
            internal string Clave
            {
                get
                {
                    string k = clave;
                    if (k == null)
                    {
                        string m = Mbid;
                        if (m.Length > 0) k = m;
                        else { string id = IdSpotify; k = id.Length > 0 ? "sp-" + id : "n-" + MotorBusqueda.Normaliza(Art.Nombre) + "|" + MotorBusqueda.Normaliza(NombreDeUnaVez); }
                        clave = k;
                    }
                    return k;
                }
                set { clave = value ?? ""; }
            }
            // (la lectura) donde estan en el catalogo: el nombre (si no cabe en el largo, la cadena), el id y el mbid (ASCII de 255 letras o menos)
            internal void NombreEnCatalogo(int ini, int largo) { nombre = null; nomIni = ini; nomLen = largo; }
            // (la 55, NOSTALGIA, F30) EL AÑO, sin guardarlo: en el catalogo va justo despues del nombre («D TAB nombre TAB año TAB ...»). Solo si el nombre
            // se quedo donde esta en el catalogo (si se recorto, 0); de 1900 a 2100, si no 0. Cero bytes mas por disco
            internal int AnioCatalogo
            {
                get
                {
                    byte[] d = Art != null ? Art.Datos : null;
                    int i = nomIni + nomLen;
                    if (d == null || nomLen <= 0 || i + 5 > d.Length || d[i] != (byte)'\t') return 0;
                    int a = 0;
                    for (int j = 1; j <= 4; j++) { byte c = d[i + j]; if (c < (byte)'0' || c > (byte)'9') return 0; a = a * 10 + (c - '0'); }
                    if (i + 5 < d.Length && d[i + 5] >= (byte)'0' && d[i + 5] <= (byte)'9') return 0;
                    return a >= 1900 && a <= 2100 ? a : 0;
                }
            }
            internal void IdEnCatalogo(int ini, int largo) { idSpotify = null; idIni = ini; idLen = (byte)largo; }
            internal void MbidEnCatalogo(int ini, int largo) { mbid = null; mbIni = ini; mbLen = (byte)largo; }
            // EL MBID EN UN BUFER, sin hacer la cadena: cuantas letras (0 = sin mbid); -1 si no cabe (entonces, Mbid)
            internal int MbidEn(Span<char> buf)
            {
                string m = mbid;
                if (m != null) { if (m.Length > buf.Length) return -1; m.AsSpan().CopyTo(buf); return m.Length; }
                int n = mbLen;
                if (n > buf.Length) return -1;
                byte[] d = Art.Datos;
                for (int i = 0; i < n; i++) buf[i] = (char)d[mbIni + i];   // (ASCII: hexadecimal y guiones, comprobado al leer)
                return n;
            }
            // ¿SU CLAVE ESTA EN conj? Lo mismo que conj.Contains(Clave), sin hacer ni guardar la cadena cuando la clave es el mbid que sigue en el catalogo
            internal bool ClaveEn(HashSet<string> conj, Span<char> buf)
            {
                if (conj.Count == 0) return false;
                if (clave == null && mbid == null && mbLen > 0)
                {
                    HashSet<string>.AlternateLookup<ReadOnlySpan<char>> alt;
                    int n = MbidEn(buf);
                    if (n > 0 && conj.TryGetAlternateLookup<ReadOnlySpan<char>>(out alt)) return alt.Contains(buf.Slice(0, n));
                }
                return conj.Contains(Clave);
            }
            // (30-11-2026, rendimiento) LA CLAVE DE PARECIDO del nombre (RocolaOsPgNombres.ClaveDisco), calculada una sola vez (Nombre no cambia despues de leerse);
            // dos hilos que la calculen a la vez guardan la misma cadena
            private string claveParecida;
            internal string ClaveParecida { get { string k = claveParecida; if (k == null) { k = RocolaOsPgNombres.ClaveDisco(NombreDeUnaVez); claveParecida = k; } return k; } }
            // (27-11-2026) NO VA EN LA PARED: bandas sonoras, videojuegos y cosas asi (el suyo o el de su artista) y los discos sin portada; solo el buscador
            internal bool Excluido { get { return Marcas.Length > 0 || Art.Marcas.Length > 0 || !Portada; } }
        }
        internal sealed class RocolaOsPgCatalogo
        {
            internal byte[] Datos;
            internal string Fecha = "", Sha = "";
            internal int Artistas, Discos;
            internal readonly Dictionary<char, int[]> Bloques = new Dictionary<char, int[]>();          // letra -> {inicio, fin, artistas, discos}
            internal readonly Dictionary<string, int> PorGenero = new Dictionary<string, int>(StringComparer.Ordinal);   // etiqueta de XP -> discos
        }

        // ================================================================= leer =========================================================
        private static bool RocolaOsPgLetraValida(char c) { return c == '#' || (c >= 'A' && c <= 'Z'); }

        // los campos de un renglon [ini, fin): sus limites, sin copiar
        private static int RocolaOsPgCampos(byte[] b, int ini, int fin, int[] lim)
        {
            int n = 0, s = ini;
            for (int i = ini; i <= fin && n * 2 + 1 < lim.Length; i++)
                if (i == fin || b[i] == (byte)'\t') { lim[n * 2] = s; lim[n * 2 + 1] = i; n++; s = i + 1; }
            return n;
        }
        private static string RocolaOsPgTexto(byte[] b, int[] lim, int k, int n) { return k < n ? Encoding.UTF8.GetString(b, lim[k * 2], lim[k * 2 + 1] - lim[k * 2]) : ""; }

        // EL INDICE: valida la cabecera y apunta donde empieza y acaba cada letra; cuenta los discos de cada genero (para el orden). null si no vale.
        internal static RocolaOsPgCatalogo RocolaOsPgIndexa(byte[] datos, out string error)
        {
            error = null;
            RocolaOsPgCatalogo c = new RocolaOsPgCatalogo { Datos = datos };
            int[] lim = new int[16];
            Dictionary<string, string> etiquetas = new Dictionary<string, string>(StringComparer.Ordinal);
            int pos = 0, n = datos.Length;
            bool cabecera = false;
            char letra = '\0'; int inicio = 0, nA = 0, nD = 0;
            string genero = "Otros";
            Action cierra = delegate { if (letra != '\0') c.Bloques[letra] = new int[] { inicio, pos, nA, nD }; };
            while (pos < n)
            {
                int fin = Array.IndexOf(datos, (byte)'\n', pos);
                if (fin < 0) fin = n;
                int f = fin;
                if (f > pos && datos[f - 1] == (byte)'\r') f--;
                if (f > pos)
                {
                    int k = RocolaOsPgCampos(datos, pos, f, lim);
                    if (!cabecera)
                    {
                        if (RocolaOsPgTexto(datos, lim, 0, k) != "#rocola-catalogo" || RocolaOsPgTexto(datos, lim, 1, k) != "1") { error = "la cabecera no es la de un catalogo de la version 1"; return null; }
                        c.Fecha = RocolaOsPgTexto(datos, lim, 2, k);
                        cabecera = true;
                    }
                    else if (lim[1] - lim[0] == 1)
                    {
                        byte t = datos[pos];
                        if (t == (byte)'L')
                        {
                            cierra();
                            string l = RocolaOsPgTexto(datos, lim, 1, k);
                            letra = l.Length == 1 && RocolaOsPgLetraValida(l[0]) ? l[0] : '\0';
                            inicio = fin + 1; nA = 0; nD = 0;
                        }
                        else if (t == (byte)'A' && letra != '\0')
                        {
                            string g = RocolaOsPgTexto(datos, lim, 2, k), et;
                            if (!etiquetas.TryGetValue(g, out et)) { et = GenreLabel(g); etiquetas[g] = et; }
                            genero = et; nA++; c.Artistas++;
                        }
                        else if (t == (byte)'D' && letra != '\0' && nA > 0)
                        {
                            nD++; c.Discos++;
                            int ya; c.PorGenero.TryGetValue(genero, out ya); c.PorGenero[genero] = ya + 1;
                        }
                    }
                }
                pos = fin + 1;
            }
            if (pos > n) pos = n;
            cierra();
            if (!cabecera) { error = "vacio"; return null; }
            return c;
        }

        // (30-11-2026, rendimiento) LO LEIDO DE UNA LETRA se guarda por (catalogo, letra): solo depende del catalogo, y antes cada rearmado (al visitar la
        // letra y sus vecinas, y cada 30 s la que se mira mientras cambie lo que XP sabe de generos) volvia a leer y a parsear las 7 000 a 20 000 filas.
        // Tope de 3 letras (la que se mira y sus dos vecinas; sale la menos usada). Lo devuelto se comparte y NADIE lo cambia despues de leerse (el armado
        // solo lo recorre; sus ClaveParecida se calculan perezosas y sin dano al repetirse). Un catalogo nuevo suelta todo.
        // (5-12-2026, encargo de la 51: pasar deprisa de letra con 500 paginas por letra) Y SE LEE POCO A POCO (RocolaOsPgLectura): el armado solo usa los
        // artistas del principio de la letra (los mas famosos) hasta llenar sus paginas, y antes se leia la letra ENTERA aunque se usara una parte (con 100
        // paginas por letra, ~2 000 discos de hasta 20 000) y aunque la letra se dejara atras a media lectura (no se podia cancelar)
        private static readonly object cerrojoLetras = new object();
        private static RocolaOsPgCatalogo letrasDe;
        private static readonly List<KeyValuePair<char, RocolaOsPgLectura>> letrasLeidas = new List<KeyValuePair<char, RocolaOsPgLectura>>(4);   // la mas reciente, al final
        internal static void RocolaOsPgSueltaLetras() { lock (cerrojoLetras) { letrasLeidas.Clear(); letrasDe = null; } }
        internal static RocolaOsPgLectura RocolaOsPgLeeLetra(RocolaOsPgCatalogo c, char letra)
        {
            if (c == null) return new RocolaOsPgLectura(null, letra);
            lock (cerrojoLetras)
            {
                if (!ReferenceEquals(letrasDe, c)) { letrasLeidas.Clear(); letrasDe = c; }
                for (int i = 0; i < letrasLeidas.Count; i++)
                    if (letrasLeidas[i].Key == letra) { KeyValuePair<char, RocolaOsPgLectura> hit = letrasLeidas[i]; letrasLeidas.RemoveAt(i); letrasLeidas.Add(hit); return hit.Value; }
                RocolaOsPgLectura nueva = new RocolaOsPgLectura(c, letra);   // (no lee nada todavia: crearla es gratis, asi que se crea aqui dentro y todos comparten la misma)
                letrasLeidas.Add(new KeyValuePair<char, RocolaOsPgLectura>(letra, nueva));
                while (letrasLeidas.Count > 3) letrasLeidas.RemoveAt(0);
                return nueva;
            }
        }
        // LOS ARTISTAS Y DISCOS DE UNA LETRA, en el orden del archivo, leidos A MEDIDA QUE SE PIDEN (desde cualquier hilo: un cerrojo por lectura). Cada
        // artista sale ENTERO (con todos sus discos): se da por leido al llegar al siguiente renglon «A» o al final de la letra. Lo mismo, renglon por
        // renglon, que leia antes la letra entera de una vez.
        internal sealed class RocolaOsPgLectura
        {
            private readonly byte[] d;
            private readonly int fin;
            private int pos;
            private bool acabada;
            private RocolaOsPgArtista abierto;   // el que se esta leyendo (le pueden faltar discos)
            private readonly List<RocolaOsPgArtista> hechos = new List<RocolaOsPgArtista>();
            private readonly int[] lim = new int[16];
            private readonly Dictionary<string, string> etiquetas = new Dictionary<string, string>(StringComparer.Ordinal);
            internal RocolaOsPgLectura(RocolaOsPgCatalogo c, char letra)
            {
                int[] b;
                if (c == null || c.Datos == null || !c.Bloques.TryGetValue(letra, out b)) { acabada = true; return; }
                d = c.Datos; pos = b[0]; fin = Math.Min(b[1], d.Length);
            }
            // el artista i de la letra (leyendo hasta el, si hace falta); null si la letra tiene menos
            internal RocolaOsPgArtista Artista(int i)
            {
                lock (hechos)
                {
                    while (hechos.Count <= i && !acabada) Renglon();
                    return i < hechos.Count ? hechos[i] : null;
                }
            }
            // la letra entera (las pruebas)
            internal List<RocolaOsPgArtista> Todos()
            {
                lock (hechos)
                {
                    while (!acabada) Renglon();
                    return new List<RocolaOsPgArtista>(hechos);
                }
            }
            // cuantos artistas van leidos (las pruebas)
            internal int Leidos { get { lock (hechos) return hechos.Count; } }
            // UN RENGLON (con el cerrojo puesto)
            private void Renglon()
            {
                if (pos >= fin) { if (abierto != null) { hechos.Add(abierto); abierto = null; } acabada = true; return; }
                int f0 = Array.IndexOf(d, (byte)'\n', pos, fin - pos);
                if (f0 < 0) f0 = fin;
                int f = f0;
                if (f > pos && d[f - 1] == (byte)'\r') f--;
                if (f > pos + 1 && d[pos + 1] == (byte)'\t')
                {
                    int k = RocolaOsPgCampos(d, pos, f, lim);
                    if (d[pos] == (byte)'A')
                    {
                        if (abierto != null) { hechos.Add(abierto); abierto = null; }
                        string g = RocolaOsPgTexto(d, lim, 2, k), et;
                        if (!etiquetas.TryGetValue(g, out et)) { et = GenreLabel(g); etiquetas[g] = et; }
                        int fama; int.TryParse(RocolaOsPgTexto(d, lim, 3, k), NumberStyles.Integer, CultureInfo.InvariantCulture, out fama);
                        RocolaOsPgArtista ar = new RocolaOsPgArtista { Nombre = RocolaOsPgTexto(d, lim, 1, k).Trim(), Genero = et, Fama = fama, Datos = d };
                        // (la 55, PB) el id de Spotify, donde esta en el catalogo (con algo que recortar o fuera de ASCII, la cadena recortada como antes)
                        if (k > 4 && RocolaOsPgTalCual(d, lim[8], lim[9])) ar.IdEnCatalogo(lim[8], lim[9] - lim[8]); else ar.IdSpotify = RocolaOsPgTexto(d, lim, 4, k).Trim();
                        if (ar.Nombre.Length > 0) { ar.Marcas = RocolaOsPgExclusiones.MarcasArtista(ar.Nombre, et); abierto = ar; }
                    }
                    else if (d[pos] == (byte)'D' && abierto != null)
                    {
                        RocolaOsPgArtista ar = abierto;
                        string leido = RocolaOsPgTexto(d, lim, 1, k), nombre = leido.Trim();
                        if (nombre.Length > 0)
                        {
                            // (la portada: «1» con o sin espacios; el caso de siempre, un byte, sin hacer la cadena)
                            RocolaOsPgDisco x = new RocolaOsPgDisco { Art = ar, Portada = k > 5 && lim[11] - lim[10] == 1 ? d[lim[10]] == (byte)'1' : RocolaOsPgTexto(d, lim, 5, k).Trim() == "1" };
                            // (la 55, PB) EL NOMBRE: hace falta aqui para las marcas, pero no se guarda: se queda donde esta en el catalogo (sin nada que recortar,
                            // los mismos bytes dan la misma cadena; si Trim quito algo, la cadena recortada como antes)
                            if (nombre.Length == leido.Length) x.NombreEnCatalogo(lim[2], lim[3] - lim[2]); else x.Nombre = nombre;
                            // EL ID DE SPOTIFY Y EL MBID, igual (ASCII sin nada que recortar y de 255 letras o menos: donde estan; si no, la cadena recortada)
                            if (k > 3 && lim[7] - lim[6] <= 255 && RocolaOsPgTalCual(d, lim[6], lim[7])) x.IdEnCatalogo(lim[6], lim[7] - lim[6]); else x.IdSpotify = RocolaOsPgTexto(d, lim, 3, k).Trim();
                            if (k > 4 && lim[9] - lim[8] <= 40 && RocolaOsPgTalCual(d, lim[8], lim[9]))
                            {
                                // (RocolaOsPgMbidValido sobre los bytes: de 1 a 40, hexadecimal y guiones)
                                bool vale = lim[9] > lim[8];
                                for (int i = lim[8]; vale && i < lim[9]; i++) { byte c = d[i]; vale = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F') || c == '-'; }
                                if (vale) x.MbidEnCatalogo(lim[8], lim[9] - lim[8]); else { x.Mbid = ""; x.Portada = false; }
                            }
                            else
                            {
                                x.Mbid = RocolaOsPgTexto(d, lim, 4, k).Trim();
                                if (!RocolaOsPgMbidValido(x.Mbid)) { x.Mbid = ""; x.Portada = false; }
                            }
                            // las marcas: las de la columna 7 del archivo y las del nombre (Junta de «» y unas ya en orden y sin repetir es lo mismo)
                            string col = RocolaOsPgTexto(d, lim, 6, k), aqui = RocolaOsPgExclusiones.MarcasDisco(nombre);
                            x.Marcas = col.Length == 0 ? aqui : RocolaOsPgExclusiones.Junta(col, aqui);
                            // (la 55, PB) la clave ya no se hace aqui: al pedirla (Clave), con la misma cuenta
                            ar.Discos.Add(x);
                        }
                    }
                }
                pos = f0 + 1;
            }
        }
        // un mbid se usa como nombre de archivo y en la direccion: solo hexadecimal y guiones
        internal static bool RocolaOsPgMbidValido(string m)
        {
            if (string.IsNullOrEmpty(m) || m.Length > 40) return false;
            foreach (char ch in m) if (!((ch >= '0' && ch <= '9') || (ch >= 'a' && ch <= 'f') || (ch >= 'A' && ch <= 'F') || ch == '-')) return false;
            return true;
        }

        // (2-12-2026) LO QUE SE BAJO Y SE RECHAZO NO SE VUELVE A BAJAR: un catalogo (o una parte del paquete de portadas) que la comprobacion
        // rechaza (cabecera de otra version, gzip roto, tamano o sha256 que no cuadran) se bajaba otra vez CADA HORA para rechazarlo igual (10 MB por
        // hora el catalogo, hasta 150 MB por hora una parte del paquete, a la vez que Soloist usa la red del bar). Se recuerda su sha256 (el que
        // dice la publicacion) y no se vuelve a pedir hasta que la publicacion cambie (otro sha256) o pasen 24 horas. Solo en memoria: al
        // reiniciar la rocola se intenta una vez mas
        internal static class RocolaOsPgRechazadas
        {
            private static readonly Dictionary<string, long> hasta = new Dictionary<string, long>(StringComparer.Ordinal);
            internal static long Dura
            {
                get
                {
                    string s = null; int v;
                    try { s = Environment.GetEnvironmentVariable("ROCOLA_RECHAZO_S"); } catch { }
                    return !string.IsNullOrEmpty(s) && int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) && v >= 0 ? v * 1000L : 24L * 3600 * 1000;
                }
            }
            // clave: «catalogo|SHA» o «parte|NOMBRE|SHA»
            internal static bool Esta(string clave)
            {
                lock (hasta)
                {
                    long h;
                    if (!hasta.TryGetValue(clave, out h)) return false;
                    if (Environment.TickCount64 < h) return true;
                    hasta.Remove(clave);
                    return false;
                }
            }
            internal static void Rechaza(string clave, string que)
            {
                lock (hasta) hasta[clave] = Environment.TickCount64 + Dura;
                RocolaOs.Apunta("pared_generos", que + "; no se vuelve a bajar hasta que la publicacion cambie o pasen 24 h");
            }
            // la espera entre una vuelta y otra (una hora; ROCOLA_PARED_VUELTA_S en las pruebas)
            internal static int VueltaMs
            {
                get
                {
                    string s = null; int v;
                    try { s = Environment.GetEnvironmentVariable("ROCOLA_PARED_VUELTA_S"); } catch { }
                    return !string.IsNullOrEmpty(s) && int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) && v > 0 ? v * 1000 : 3600 * 1000;
                }
            }
        }

        // ================================================================= bajar el catalogo ============================================
        internal static class RocolaOsPgDescarga
        {
            internal const string Gz = "rocola_catalogo.tsv.gz", Txt = "rocola_catalogo.txt", Mirado = "rocola_catalogo_mirado.txt";
            internal const string UrlDeFabrica = "https://github.com/Chomp-wq/Rocola/releases/download/catalogo";
            private const long TopeBytes = 256L * 1024 * 1024;   // un catalogo de mas, no se baja (el de 234 000 discos son unos 10 MB)
            private static RocolaOsPgCatalogo actual;
            private static Thread hilo;
            private static string estado = "sin catalogo";
            internal static long Mirados, Bajados, Fallidos;
            internal static RocolaOsPgCatalogo Actual { get { return Volatile.Read(ref actual); } }
            internal static string Estado { get { return Volatile.Read(ref estado); } }

            // LA CARPETA: junto a lo grande de la IA (ROCOLA_IA_DATOS/../catalogo: en la rocola, /rocola/disco/rocola-os/catalogo); sin la variable,
            // en la de lo grande de XP (DatosGrandes)
            private static string carpeta;
            internal static string Carpeta
            {
                get
                {
                    string c = Volatile.Read(ref carpeta);
                    if (c != null) return c;
                    string d = null;
                    try { d = Environment.GetEnvironmentVariable("ROCOLA_IA_DATOS"); } catch { }
                    if (!string.IsNullOrEmpty(d) && d.Trim().Length > 0)
                    {
                        string padre = Path.GetDirectoryName(Path.GetFullPath(d.Trim()).TrimEnd('/'));
                        if (!string.IsNullOrEmpty(padre)) c = Path.Combine(padre, "catalogo");
                    }
                    if (c == null) c = RocolaOs.Grande("catalogo");
                    Volatile.Write(ref carpeta, c);
                    return c;
                }
            }
            internal static string Url
            {
                get
                {
                    string u = null;
                    try { u = Environment.GetEnvironmentVariable("ROCOLA_CATALOGO_URL"); } catch { }
                    return string.IsNullOrEmpty(u) ? UrlDeFabrica : u.TrimEnd('/');
                }
            }
            private static int EsperaMs
            {
                get
                {
                    string s = null; int v;
                    try { s = Environment.GetEnvironmentVariable("ROCOLA_CATALOGO_ESPERA_S"); } catch { }
                    return !string.IsNullOrEmpty(s) && int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) && v >= 0 ? v * 1000 : 45000;
                }
            }

            internal static void Arranca()
            {
                lock (typeof(RocolaOsPgDescarga))
                {
                    if (hilo != null) return;
                    hilo = RocolaOs.Hilo("pared_catalogo", Corre);
                }
            }

            private static void Corre()
            {
                string dir = Carpeta;
                // (la 48.1) con lo grande contenido en datos.img (el disco sin revisar): lo que ya haya se lee, pero no se crea nada ni se baja nada
                bool contenida = DatosGrandes.Contenida;
                try { if (!contenida) Directory.CreateDirectory(dir); }
                catch (Exception ex) { RocolaOs.Apunta("pared_generos", "no se pudo crear la carpeta del catalogo (" + ex.GetType().Name + "): sin catalogo"); Volatile.Write(ref estado, "sin carpeta"); return; }
                // (2-12-2026) los temporales que un corte dejo en esta carpeta («x.t.<hilo>», unos 10 MB cada uno): los de mas de 10 minutos (otro hilo
                // puede estar escribiendo uno ahora, como el del manifiesto del paquete de portadas)
                try
                {
                    foreach (string f in Directory.GetFiles(dir))
                        if (EsTemporal(Path.GetFileName(f)) && (DateTime.UtcNow - File.GetLastWriteTimeUtc(f)).TotalMinutes > 10) try { File.Delete(f); } catch { }
                }
                catch { }
                // 1) EL QUE YA HAY (sin red)
                string sha = "";
                try
                {
                    string gz = Path.Combine(dir, Gz);
                    if (File.Exists(gz))
                    {
                        byte[] b = File.ReadAllBytes(gz);
                        string esperado, err; long bytes;
                        LeeTxt(Path.Combine(dir, Txt), out esperado, out bytes);
                        string tiene = Sha(b);
                        // (2-12-2026) el par .gz/.txt no se escribe de una pieza: un apagon entre los dos deja el .gz nuevo con el .txt viejo (o sin
                        // .txt) y antes «no se usa» dejaba la pared sin catalogo si no habia internet. Se prueba el .gz: si descomprime y se indexa, vale
                        // (lo escribio un cambio de nombre atomico, no puede estar a medias) y el .txt se arregla
                        bool txtDistinto = esperado == null || !string.Equals(esperado, tiene, StringComparison.OrdinalIgnoreCase);
                        if (txtDistinto && esperado != null) RocolaOs.Apunta("pared_generos", "el catalogo guardado no es el que dice su " + Txt + " (un corte entre los dos?): se prueba el " + Gz);
                        RocolaOsPgCatalogo c = Abre(b, tiene, out err);
                        if (c != null)
                        {
                            Publica(c, "guardado"); sha = tiene;
                            if (txtDistinto && !contenida) { try { EscribeTxt(dir, tiene, b.Length); } catch { } }
                        }
                        else RocolaOs.Apunta("pared_generos", "el catalogo guardado no se pudo leer (" + err + ")");
                    }
                }
                catch (Exception ex) { RocolaOs.Falla("pared_generos", "al leer el catalogo guardado", ex); }
                if (sha.Length == 0) Volatile.Write(ref estado, "sin catalogo");
                if (contenida)
                {
                    RocolaOs.Apunta("pared_generos", "el catalogo no se baja ni se guarda: lo grande esta en la carpeta de datos y no debe crecer (" + DatosGrandes.ContenidaMotivo + ")");
                    if (sha.Length == 0) Volatile.Write(ref estado, "sin sitio (disco sin revisar)");
                    return;
                }
                // 2) EL DE LA RED: una vez al dia como mucho; sin red, a la hora
                Thread.Sleep(EsperaMs);
                while (true)
                {
                    long ahora = DateTimeOffset.UtcNow.ToUnixTimeSeconds(), mirado = LeeMirado(Path.Combine(dir, Mirado));
                    long falta = mirado + 86400 - ahora;
                    if (mirado > 0 && falta > 0 && mirado <= ahora) { Thread.Sleep((int)Math.Min(3600, falta) * 1000); continue; }
                    bool bien = false;
                    try { bien = Mira(dir, ref sha); }
                    catch (Exception ex) { RocolaOs.Falla("pared_generos", "al mirar el catalogo de la red", ex); }
                    Interlocked.Increment(ref Mirados);
                    if (bien) { try { EscribeAtomico(Path.Combine(dir, Mirado), Encoding.ASCII.GetBytes(ahora.ToString(CultureInfo.InvariantCulture) + "\n")); } catch { } }
                    else Interlocked.Increment(ref Fallidos);
                    Thread.Sleep(RocolaOsPgRechazadas.VueltaMs);
                }
            }
            // (2-12-2026) el catalogo bajado que no se pudo escribir al disco (lleno, de solo lectura): se sigue usando de memoria y se intenta guardar en cada vuelta
            private static byte[] porGuardar;
            private static bool Guarda(string dir, byte[] gz, string tiene)
            {
                try
                {
                    EscribeAtomico(Path.Combine(dir, Gz), gz);
                    EscribeTxt(dir, tiene, gz.Length);
                    porGuardar = null;
                    return true;
                }
                catch (Exception ex)
                {
                    porGuardar = gz;
                    RocolaOsSpotifyCatalogoApi.ApuntaCallado("el catalogo bajado no se pudo guardar en el disco (" + ex.GetType().Name + "): se usa de memoria y se intenta otra vez en la siguiente vuelta");
                    return false;
                }
            }
            private static void EscribeTxt(string dir, string tiene, long bytes)
            {
                EscribeAtomico(Path.Combine(dir, Txt), Encoding.ASCII.GetBytes("sha256=" + tiene + "\nbytes=" + bytes.ToString(CultureInfo.InvariantCulture) + "\n"));
            }

            // MIRAR: el .txt de la version (unos bytes); si su sha256 es otro, el .tsv.gz, comprobado, y se cambia de una pieza
            private static bool Mira(string dir, ref string sha)
            {
                string esperado; long bytes;
                byte[] txt = Baja(Url + "/" + Txt, 64 * 1024);
                if (txt == null) return false;
                LeeTexto(Encoding.UTF8.GetString(txt), out esperado, out bytes);
                if (esperado == null) { RocolaOs.Apunta("pared_generos", "el " + Txt + " de la red no dice su sha256"); return false; }
                if (string.Equals(esperado, sha, StringComparison.OrdinalIgnoreCase))
                {
                    // (2-12-2026) al dia, salvo que el que se usa no se haya podido guardar: otro intento (sin bajar nada)
                    byte[] pendiente = porGuardar;
                    if (pendiente != null) { if (!Guarda(dir, pendiente, sha)) return false; }
                    Volatile.Write(ref estado, "al dia"); return true;
                }
                string clave = "catalogo|" + esperado.ToLowerInvariant();
                if (RocolaOsPgRechazadas.Esta(clave)) return false;   // (2-12-2026) ya se bajo y se rechazo: no otra vez
                byte[] gz = Baja(Url + "/" + Gz, bytes > 0 && bytes < TopeBytes ? bytes + 1 : TopeBytes);
                if (gz == null) return false;
                if (bytes > 0 && gz.Length != bytes) { RocolaOsPgRechazadas.Rechaza(clave, "el catalogo bajado no mide lo que dice (" + gz.Length + " de " + bytes + " bytes): no se usa"); return false; }
                string tiene = Sha(gz);
                if (!string.Equals(tiene, esperado, StringComparison.OrdinalIgnoreCase)) { RocolaOsPgRechazadas.Rechaza(clave, "el catalogo bajado no es el que dice su sha256: no se usa"); return false; }
                string err;
                RocolaOsPgCatalogo c = Abre(gz, tiene, out err);
                if (c == null) { RocolaOsPgRechazadas.Rechaza(clave, "el catalogo bajado no se pudo leer (" + err + "): no se usa"); return false; }
                // (2-12-2026) PRIMERO se da por bueno (en memoria) y DESPUES se guarda: con el disco lleno o de solo lectura antes se tiraba un catalogo
                // verificado (y se bajaba otra vez cada hora). Si no se puede guardar, se sigue con el de memoria
                Interlocked.Increment(ref Bajados);
                sha = tiene;
                Publica(c, "bajado");
                return Guarda(dir, gz, tiene);
            }
            private static void Publica(RocolaOsPgCatalogo c, string de)
            {
                Volatile.Write(ref actual, c);
                Volatile.Write(ref estado, de);
                List<char> l = new List<char>(c.Bloques.Keys); l.Sort();
                RocolaOs.Apunta("pared_generos", "catalogo " + de + " (" + c.Fecha + "): " + c.Artistas.ToString(CultureInfo.InvariantCulture) + " artistas, "
                    + c.Discos.ToString(CultureInfo.InvariantCulture) + " discos, letras " + new string(l.ToArray()) + ", " + (c.Datos.Length / 1024).ToString(CultureInfo.InvariantCulture) + " KB en memoria");
            }
            // (2-12-2026, F8) la descompresion sola (la usa tambien la prueba --prueba-trabajo-fondo catalogo); null y el motivo en 'error' si no se pudo
            internal static byte[] Descomprime(byte[] gz, out string error)
            {
                error = null;
                byte[] datos = null;
                try
                {
                    // (2-12-2026, F8) SIN DOS COPIAS DE MAS: el final de un gzip dice cuanto mide lo descomprimido (ISIZE: los ultimos 4 bytes, modulo 2^32). Con ese
                    // tamano (si es sensato) se reserva el arreglo exacto y se lee directo; el camino de antes (un MemoryStream que crece y un ToArray: con 24 MB, ~70 MB de
                    // pico y dos copias de 24 MB de basura en el monton de objetos grandes) queda de respaldo si el tamano no cuadra (varios miembros, mas de 4 GB, truncado).
                    if (gz.Length >= 18)
                    {
                        long isize = BitConverter.ToUInt32(gz, gz.Length - 4);
                        if (isize > 0 && isize <= TopeBytes && isize <= (long)gz.Length * 1100)   // (deflate no pasa de ~1032:1: un tamano mayor es basura, no se reserva)
                        {
                            using (MemoryStream m = new MemoryStream(gz))
                            using (GZipStream z = new GZipStream(m, CompressionMode.Decompress))
                            {
                                byte[] exacto = new byte[isize]; int hecho = 0, k;
                                while (hecho < exacto.Length && (k = z.Read(exacto, hecho, exacto.Length - hecho)) > 0) hecho += k;
                                if (hecho == exacto.Length && z.ReadByte() < 0) datos = exacto;   // (justo ese tamano y ni un byte mas)
                            }
                        }
                    }
                    if (datos == null)
                    using (MemoryStream m = new MemoryStream(gz))
                    using (GZipStream z = new GZipStream(m, CompressionMode.Decompress))
                    using (MemoryStream o = new MemoryStream(gz.Length * 4))
                    {
                        byte[] buf = new byte[65536]; int n;
                        while ((n = z.Read(buf, 0, buf.Length)) > 0) { o.Write(buf, 0, n); if (o.Length > TopeBytes) { error = "de mas de 256 MB"; return null; } }
                        datos = o.ToArray();
                    }
                }
                catch (Exception ex) { error = "gzip: " + ex.GetType().Name; return null; }
                return datos;
            }
            private static RocolaOsPgCatalogo Abre(byte[] gz, string sha, out string error)
            {
                byte[] datos = Descomprime(gz, out error);
                if (datos == null) return null;
                RocolaOsPgCatalogo c = RocolaOsPgIndexa(datos, out error);
                if (c != null) c.Sha = sha;
                return c;
            }
            private static HttpClient http;
            internal static HttpClient Http
            {
                get
                {
                    HttpClient h = Volatile.Read(ref http);
                    if (h != null) return h;
                    h = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = true, MaxAutomaticRedirections = 8, ConnectTimeout = TimeSpan.FromSeconds(15), MaxConnectionsPerServer = RocolaOsPgPortadas.Hilos }) { Timeout = TimeSpan.FromMinutes(5) };
                    h.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "rocola-xp");
                    HttpClient otro = Interlocked.CompareExchange(ref http, h, null);
                    if (otro != null) { h.Dispose(); return otro; }
                    return h;
                }
            }
            // UN ARCHIVO de la red, con tope; null si no llega (se apunta, como mucho una vez cada 10 min)
            internal static byte[] Baja(string url, long tope)
            {
                try
                {
                    using (HttpResponseMessage r = Http.Send(new HttpRequestMessage(HttpMethod.Get, url), HttpCompletionOption.ResponseHeadersRead))
                    {
                        if (r.StatusCode != HttpStatusCode.OK) { RocolaOsSpotifyCatalogoApi.ApuntaCallado("el catalogo no se bajo (" + ((int)r.StatusCode).ToString(CultureInfo.InvariantCulture) + ")"); return null; }
                        using (Stream s = r.Content.ReadAsStream())
                        using (MemoryStream m = new MemoryStream())
                        {
                            byte[] buf = new byte[65536]; int n;
                            while ((n = s.Read(buf, 0, buf.Length)) > 0) { m.Write(buf, 0, n); if (m.Length > tope) { RocolaOs.Apunta("pared_generos", "el catalogo de la red mide de mas: no se baja"); return null; } }
                            return m.ToArray();
                        }
                    }
                }
                catch (Exception ex) { RocolaOsSpotifyCatalogoApi.ApuntaCallado("el catalogo no se bajo (" + ex.GetType().Name + ")"); return null; }
            }
            internal static string Sha(byte[] b) { return Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant(); }
            private static void LeeTxt(string ruta, out string sha, out long bytes)
            {
                sha = null; bytes = 0;
                try { if (File.Exists(ruta)) LeeTexto(File.ReadAllText(ruta), out sha, out bytes); } catch { }
            }
            // «sha256=HEX», «bytes=N» (o «HEX  rocola_catalogo.tsv.gz», la salida de sha256sum)
            internal static void LeeTexto(string t, out string sha, out long bytes)
            {
                sha = null; bytes = 0;
                foreach (string r in t.Split('\n'))
                {
                    string l = r.Trim();
                    string bajo = l.ToLowerInvariant();
                    if (bajo.StartsWith("bytes", StringComparison.Ordinal))
                    {
                        string v = l.Substring(5).TrimStart('=', ':', ' ', '\t');
                        long n; if (long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) bytes = n;
                        continue;
                    }
                    foreach (string p in l.Split(new[] { ' ', '\t', '=', ':' }, StringSplitOptions.RemoveEmptyEntries))
                        if (sha == null && p.Length == 64 && EsHex(p)) sha = p.ToLowerInvariant();
                }
            }
            private static bool EsHex(string s) { foreach (char c in s) if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F'))) return false; return true; }
            private static long LeeMirado(string ruta)
            {
                try { long v; if (File.Exists(ruta) && long.TryParse(File.ReadAllText(ruta).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) return v; } catch { }
                return 0;
            }
            // (30-11-2026, revision de sistema-48) un temporal huerfano: «x.t» o «x.t.<hilo>» (solo digitos); no salta un «x.tsv» ni un «.t» a medio nombre.
            internal static bool EsTemporal(string nombre)
            {
                if (nombre.EndsWith(".t", StringComparison.Ordinal)) return true;
                int i = nombre.LastIndexOf(".t.", StringComparison.Ordinal);
                if (i < 0 || i + 3 >= nombre.Length) return false;
                for (int k = i + 3; k < nombre.Length; k++) if (nombre[k] < '0' || nombre[k] > '9') return false;
                return true;
            }
            internal static void EscribeAtomico(string ruta, byte[] b) { EscribeAtomico(ruta, b, b.Length, true); }
            // (revision 52, P3 y P5) con el largo (el arreglo puede ser mas grande: el de un hilo que se reusa) y, si es regenerable y esta en el espacio propio
            // (ext4 con diario), sin fsync por archivo
            internal static void EscribeAtomico(string ruta, byte[] b, int largo, bool sincroniza)
            {
                string t = ruta + ".t." + Environment.CurrentManagedThreadId.ToString(CultureInfo.InvariantCulture);
                try
                {
                    using (FileStream f = new FileStream(t, FileMode.Create, FileAccess.Write, FileShare.None)) { f.Write(b, 0, largo); if (sincroniza) f.Flush(true); }
                    File.Move(t, ruta, true);
                }
                catch { try { File.Delete(t); } catch { } throw; }
            }
        }

        // ================================================================= las portadas del catalogo ======================================
        // Del Cover Art Archive (la de 250 px del disco de MusicBrainz), AL VERSE: primero las de la pagina que se mira y (rapido-spotify) despues,
        // por adelantado, las de las de al lado y la que sigue hacia donde se va (lo de otra pagina se deja sin pedir), 12 a la vez (antes 4: una
        // pagina de 18 tardaba 5 vueltas de la red; el Cover Art Archive hace dos redirecciones por portada), a su cache en el disco de la rocola
        // con tope (300 MB de fabrica; las que no se usaron en la sesion y son mas viejas se borran primero). Sin portada (404), la casilla de XP
        // sin caratula. Nada de esto es de Spotify ni gasta su cuota.
        internal static class RocolaOsPgPortadas
        {
            private sealed class Pedido { internal string Mbid; internal char Letra; internal int Pagina; internal bool Pack; }
            private static readonly object cerrojo = new object();
            private static readonly List<Pedido> cola = new List<Pedido>();
            private static readonly HashSet<string> enCola = new HashSet<string>(StringComparer.Ordinal);
            private static readonly HashSet<string> enDisco = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            private static readonly HashSet<string> sinPortada = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            private static readonly HashSet<string> usadas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            private static readonly Dictionary<string, long> fallo = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            private static char visLetra; private static int visPagina = -1; private static long visDesde;
            private static int visDir = 1;                 // (rapido-spotify) hacia donde se va: +1 (ARRIBA, la siguiente) o -1
            private static char visVecinaDespues, visVecinaAntes;   // (rapido-spotify) las letras de al lado (su primera pagina, al final)
            // (rapido-spotify; antes 4) esperan a la red, con nice 19. (6-12-2026, la 53, A7) con menos de 4 nucleos (el A4: 2), 4: los 12 hilos (con sus pilas, sus
            // conexiones y lo que cada uno decodifica y escribe) pesaban en la memoria y el procesador de la maquina chica; con 4 o mas, 12 como antes
            internal static readonly int Hilos = Environment.ProcessorCount >= 4 ? 12 : 4;
            // (27-11-2026) LO QUE YA ESTA A LA MANO (RocolaOs.ParedPortadas.cs): una portada del paquete solo hay que sacarla de el (un archivo
            // chico del disco): su pagina espera 40 ms (que no sea un tiron al hojear), no los 300 de las que van a la red
            internal const int AsientaPaqueteMs = 40;
            internal static long ManoSigValor;
            // (27-11-2026) ¿se cambio de pagina hace menos de 3 s? (el relleno espera: hojear no compite con la red de fondo)
            internal static bool Hojeando { get { lock (cerrojo) return Environment.TickCount64 - visDesde < 3000; } }
            // lo que cambia cuando hay mas portadas a la mano (llego una parte del paquete, el relleno bajo otras): la pared rearma sus letras
            internal static long ManoSig { get { return Interlocked.Read(ref ManoSigValor); } }
            // ¿LA PORTADA ESTA A LA MANO? En la cache del disco o en el paquete. Solo con esto un disco del catalogo entra en la pared.
            internal static bool ALaMano(string mbid)
            {
                if (string.IsNullOrEmpty(mbid)) return false;
                lock (cerrojo) { if (enDisco.Contains(mbid)) return true; }
                return RocolaOsPgPaquete.Tiene(mbid);
            }
            // (8-12-2026, la 55, PB) lo mismo con el mbid en un bufer (el armado de una letra lo pregunta por cada disco sin hacer su cadena: RocolaOsPgDisco.MbidEn)
            internal static bool ALaMano(ReadOnlySpan<char> mbid)
            {
                if (mbid.IsEmpty) return false;
                lock (cerrojo) { if (enDisco.GetAlternateLookup<ReadOnlySpan<char>>().Contains(mbid)) return true; }
                return RocolaOsPgPaquete.Tiene(mbid);
            }
            // (4-12-2026, encargo P de sistema-49) ¿ALGUN disco de esa letra del catalogo tiene su portada a la mano? Sin ninguno la letra no puede ensenar ni un disco del
            // catalogo, y armarla (leer la letra entera, exclusiones, parecidos) era trabajo tirado: asi lo sabe la pared sin leerla (un barrido de los renglones
            // «D» que solo mira la portada y el mbid, sin crear objetos; con la primera que encuentra, para). Se recuerda por (catalogo, letra) mientras
            // ManoSig no cambie (llego una parte del paquete o el relleno bajo otras); sin nada en el disco ni en el paquete, ni se barre. Con la duda, true.
            private static readonly object cerrojoMano = new object();
            private static RocolaOsPgCatalogo manoDeCat;
            private static readonly Dictionary<char, KeyValuePair<long, bool>> manoDeLetra = new Dictionary<char, KeyValuePair<long, bool>>();
            internal static bool AlgunaALaMano(RocolaOsPgCatalogo c, char letra)
            {
                if (c == null) return false;
                long sig = ManoSig;
                lock (cerrojoMano)
                {
                    if (!ReferenceEquals(manoDeCat, c)) { manoDeLetra.Clear(); manoDeCat = c; }
                    KeyValuePair<long, bool> kv;
                    if (manoDeLetra.TryGetValue(letra, out kv) && kv.Key == sig) return kv.Value;
                }
                bool hay = BarreMano(c, letra);
                lock (cerrojoMano)
                {
                    if (ReferenceEquals(manoDeCat, c)) manoDeLetra[letra] = new KeyValuePair<long, bool>(sig, hay);
                }
                return hay;
            }
            private static bool BarreMano(RocolaOsPgCatalogo c, char letra)
            {
                int[] b;
                if (!c.Bloques.TryGetValue(letra, out b)) return false;
                bool algo; lock (cerrojo) algo = enDisco.Count > 0;
                if (!algo && RocolaOsPgPaquete.Discos == 0) return false;   // (nada a la mano en ningun lado: ni se barre)
                byte[] d = c.Datos;
                int[] lim = new int[16];
                int pos = b[0], n = Math.Min(b[1], d.Length);
                while (pos < n)
                {
                    int fin = Array.IndexOf(d, (byte)'\n', pos, n - pos);
                    if (fin < 0) fin = n;
                    int f = fin;
                    if (f > pos && d[f - 1] == (byte)'\r') f--;
                    if (f > pos + 1 && d[pos] == (byte)'D' && d[pos + 1] == (byte)'\t')
                    {
                        int k = RocolaOsPgCampos(d, pos, f, lim);
                        // la columna 6 es la portada («1») y la 5 el mbid: los mismos que lee RocolaOsPgLeeLetraSinGuardar
                        if (k > 5 && lim[11] - lim[10] == 1 && d[lim[10]] == (byte)'1')
                        {
                            string mbid = RocolaOsPgTexto(d, lim, 4, k).Trim();
                            if (RocolaOsPgMbidValido(mbid) && ALaMano(mbid)) return true;
                        }
                    }
                    pos = fin + 1;
                }
                return false;
            }
            // AL VERSE: una pagina se pide cuando lleva 300 ms a la vista (como el asentamiento de las portadas de XP); al hojear deprisa
            // (mantener ARRIBA: unas 15-30 paginas por segundo) no se pide ninguna de las que pasan
            internal const int AsientaMs = 300;
            // (rapido-spotify, revision) EL ADELANTO (las paginas de al lado y la primera de las letras de al lado) solo con la pagina QUIETA de
            // verdad: la pantalla la dio por quieta (Quieta: QuietaCuadros cuadros pintados seguidos y QuietaMs sin cambiar de pagina). Al hojear,
            // un tiron de la pantalla (armar la letra siguiente al pasar de la ultima pagina, o la maquina cargada) deja la pagina mas de 300 ms
            // sin cambiar sin que nadie la mire: la de la pagina se pide como antes (como XP), pero el adelanto (4 paginas mas) no, porque en un
            // tiron no se pinta ningun cuadro. Lo de las de al lado espera en la cola (no se deja) hasta que la pagina este quieta o cambie.
            internal const int QuietaMs = 600, QuietaCuadros = 6;
            private static char quietaLetra; private static int quietaPagina = -1;
            internal static void Quieta(char letra, int pagina)
            {
                lock (cerrojo)
                {
                    if (letra == quietaLetra && pagina == quietaPagina) return;
                    quietaLetra = letra; quietaPagina = pagina;
                    Monitor.PulseAll(cerrojo);
                }
            }
            private static bool arrancado;
            private static string carpeta, carpetaBarra;
            private static long bytesEnDisco, desdeQueSeMidio;
            internal static long Bajadas, NoTienen, Fallidas, Dejadas, Borradas, Pedidas;
            internal static long BytesEnDisco { get { return Interlocked.Read(ref bytesEnDisco); } }
            internal static string Carpeta { get { return Volatile.Read(ref carpeta); } }
            // con «/» al final (g43 y g50 comparan rutas): null hasta arrancar
            internal static string CarpetaConBarra { get { return Volatile.Read(ref carpetaBarra); } }
            // (revision 52, P2) EL TOPE. De fabrica 300 MB: lo de siempre, con el disco de la musica (NTFS), con el disco marcado y sin el espacio propio. Con el
            // ESPACIO PROPIO de Rocola OS (datos.img agrandada a 20 GB, en el mismo montaje que la carpeta de datos y de 4 GB o mas, y sin lo grande contenido)
            // sube hasta 2 GB, pero sin dejar menos de 4 GB libres. ROCOLA_PARED_PORTADAS_MB manda sobre todo (pruebas).
            internal const long TopeFabrica = 300L * 1024 * 1024, TopeEspacio = 2048L * 1024 * 1024, LibreMinimo = 4096L * 1024 * 1024;
            internal static long TopeParaEspacio(bool espacioPropio, long libre, long enDisco)
            {
                if (!espacioPropio) return TopeFabrica;
                long t = enDisco + libre - LibreMinimo;   // (lo que ya ocupa la cache es suyo: se puede quedar con ello)
                return t < TopeFabrica ? TopeFabrica : (t > TopeEspacio ? TopeEspacio : t);
            }
            private static long topeMirado = long.MinValue / 2, topeValor = TopeFabrica; private static bool propioValor;
            // ¿esta cache esta en el espacio propio? (cada 30 s como mucho)
            internal static bool EspacioPropio
            {
                get
                {
                    long ahora = Environment.TickCount64;
                    if (ahora - Interlocked.Read(ref topeMirado) >= 30000) MideTope(ahora);
                    return Volatile.Read(ref propioValor);
                }
            }
            // (revision 52, P2) EL PUNTO DE MONTAJE de una ruta: el mas largo de la lista (con «/» al final para no confundir /rocola/disco con /rocola/discos).
            // En Linux DriveInfo.Name no lo da (devuelve la ruta que se le pasa), asi que se lee /proc/self/mounts. Funcion pura: recibe los puntos de montaje.
            internal static string MontajeDe(string ruta, IEnumerable<string> montajes)
            {
                if (string.IsNullOrEmpty(ruta)) return null;
                string r = ruta.TrimEnd('/') + "/", mejor = null;
                foreach (string m in montajes)
                {
                    if (string.IsNullOrEmpty(m)) continue;
                    string mm = m.TrimEnd('/') + "/";
                    if (r.StartsWith(mm, StringComparison.Ordinal) && (mejor == null || mm.Length > mejor.Length)) mejor = mm;
                }
                return mejor;
            }
            // «propio»: la carpeta de las portadas y la de los datos estan en el MISMO montaje y ese no es la raiz (la raiz es la memoria del arranque)
            internal static bool MismoMontajePropio(string carpetaPortadas, string carpetaDatos, IEnumerable<string> montajes)
            {
                string a = MontajeDe(carpetaPortadas, montajes), b = MontajeDe(carpetaDatos, montajes);
                return a != null && a == b && a != "/";
            }
            private static List<string> LeeMontajes()
            {
                List<string> l = new List<string>();
                try
                {
                    string f = Environment.GetEnvironmentVariable("ROCOLA_MOUNTS"); if (string.IsNullOrEmpty(f)) f = "/proc/self/mounts";
                    foreach (string linea in File.ReadLines(f))
                    {
                        string[] c = linea.Split(' ');
                        if (c.Length < 2) continue;
                        l.Add(c[1].Replace("\\040", " ").Replace("\\011", "\t").Replace("\\134", "\\"));
                    }
                }
                catch { }
                return l;
            }
            private static string topeMotivo = "";
            private static void MideTope(long ahora)
            {
                bool propio = false; long libre = 0; string motivo;
                try
                {
                    string c = Volatile.Read(ref carpeta);
                    long total;
                    if (c == null) motivo = "sin carpeta";
                    else if (!RocolaOs.Activo) motivo = "sin Rocola OS";
                    else if (DatosGrandes.Contenida) motivo = "lo grande contenido (" + DatosGrandes.ContenidaMotivo + ")";
                    else if (!DatosGrandes.Ocupacion(out total, out libre)) motivo = "no se pudo medir el espacio";
                    else if (total < LibreMinimo) motivo = "el espacio de los datos mide menos de 4 GB";
                    else if (!MismoMontajePropio(Path.GetFullPath(c), Path.GetFullPath(Form1.CarpetaDatos), LeeMontajes())) motivo = "la cache no esta en el mismo montaje que los datos (disco de la musica)";
                    else { propio = true; motivo = "en el espacio propio, " + (libre / 1048576) + " MB libres"; }
                }
                catch (Exception ex) { propio = false; motivo = "error " + ex.GetType().Name; }
                if (!propio) libre = 0;
                long tope = TopeParaEspacio(propio, libre, BytesEnDisco);
                Volatile.Write(ref propioValor, propio);
                Interlocked.Exchange(ref topeValor, tope);
                Interlocked.Exchange(ref topeMirado, ahora);
                string nuevo = (tope / 1048576) + " MB: " + motivo;
                string antes = Volatile.Read(ref topeMotivo);
                // una vez, o cuando cambia el tope o el motivo (sin contar los MB libres, que cambian siempre)
                string clave = (tope / 1048576 / 100) + "|" + (propio ? "propio" : motivo);
                if (clave != antes) { Volatile.Write(ref topeMotivo, clave); try { RocolaOs.Apunta("pared_generos", "tope de la cache de portadas: " + nuevo); } catch { } }
            }
            internal static long TopeBytes
            {
                get
                {
                    string s = null; long v;
                    try { s = Environment.GetEnvironmentVariable("ROCOLA_PARED_PORTADAS_MB"); } catch { }
                    if (!string.IsNullOrEmpty(s) && long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) && v > 0) return v * 1024 * 1024;
                    long ahora = Environment.TickCount64;
                    if (ahora - Interlocked.Read(ref topeMirado) >= 30000) MideTope(ahora);
                    return Interlocked.Read(ref topeValor);
                }
            }
            internal static string Base
            {
                get
                {
                    string u = null;
                    try { u = Environment.GetEnvironmentVariable("ROCOLA_PORTADAS_CATALOGO"); } catch { }
                    return string.IsNullOrEmpty(u) ? "https://coverartarchive.org" : u.TrimEnd('/');
                }
            }

            internal static void Arranca(string dir)
            {
                lock (cerrojo)
                {
                    if (arrancado) return;
                    arrancado = true;
                    carpeta = Path.Combine(dir, "portadas");
                    Volatile.Write(ref carpetaBarra, carpeta.TrimEnd('/') + "/");
                }
                RocolaOs.Hilo("pared_portadas_indice", Indexa);
                RocolaOsPgPaquete.Arranca(dir);
                if (DatosGrandes.Contenida) return;   // (la 48.1) lo grande contenido en datos.img: nadie baja portadas; las que ya estan se leen
                for (int i = 0; i < Hilos; i++) RocolaOs.Hilo("pared_portadas_" + i.ToString(CultureInfo.InvariantCulture), Corre);
            }
            // LO QUE YA HAY EN EL DISCO (en su hilo, al arrancar): sus nombres y cuanto ocupan, con las miniaturas
            private static void Indexa()
            {
                try
                {
                    if (DatosGrandes.Contenida && !Directory.Exists(carpeta)) return;   // (la 48.1) sin crear nada
                    if (!DatosGrandes.Contenida) Directory.CreateDirectory(Path.Combine(carpeta, "miniaturas"));
                    long total = 0;
                    List<string> nombres = new List<string>();
                    {
                        // (la 67) lo mismo con la entrada que ya da el sistema: sin un FileInfo ni tres textos por archivo
                        string raiz = carpeta; List<string> quitar = new List<string>();
                        var e = new System.IO.Enumeration.FileSystemEnumerable<long>(raiz, (ref System.IO.Enumeration.FileSystemEntry x) =>
                        {
                            if (RocolaOsPgDescarga.EsTemporal(x.FileName.ToString())) { quitar.Add(x.ToFullPath()); return 0; }
                            long len = x.Length; bool portada = x.Directory.SequenceEqual(raiz) && x.FileName.EndsWith(".jpg", StringComparison.Ordinal);
                            if (portada && (len < 4 || (len < 4096 && !RocolaOsPortadaBytes.ArchivoEsImagen(x.ToFullPath())))) { quitar.Add(x.ToFullPath()); return 0; }
                            if (portada) nombres.Add(x.FileName.Slice(0, x.FileName.Length - 4).ToString());
                            return len;
                        }, new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = false, AttributesToSkip = 0, MatchType = MatchType.Win32 })
                        { ShouldIncludePredicate = (ref System.IO.Enumeration.FileSystemEntry x) => !x.IsDirectory };
                        foreach (long n in e) total += n;
                        foreach (string f in quitar) { try { File.Delete(f); } catch { } }
                    }
                    lock (cerrojo) { foreach (string n in nombres) enDisco.Add(n); }
                    Interlocked.Exchange(ref bytesEnDisco, total);
                    if (nombres.Count > 0) Interlocked.Increment(ref ManoSigValor);   // (27-11-2026) las de la cache ya cuentan como a la mano: la pared se rearma
                    if (total > TopeBytes) Recorta();
                }
                catch (Exception ex) { RocolaOs.Falla("pared_generos", "al mirar la cache de portadas", ex); }
                // y despues, cada 15 s, lo que ocupa de verdad (con las miniaturas que XP va haciendo de estas portadas: unos 140 KB cada una,
                // mas que la portada) y, si pasa del tope, se recorta
                // (30-11-2026, rendimiento) cada 15 s SOLO si hubo movimiento en el ultimo minuto (portada bajada o sacada del paquete, o XP pidio la ruta de
                // una miniatura de estas portadas: Actividad); sin movimiento, una vez cada 5 min por si algo cambio sin que lo supieramos. Antes recorria toda
                // la carpeta (hasta 20 mil archivos) cada 15 s para siempre. Recorta sigue en cada vuelta (solo mira el contador).
                long ultimaMedida = Environment.TickCount64;
                while (true)
                {
                    Thread.Sleep(15000);
                    long ahora = Environment.TickCount64;
                    if (TocaMedir(ahora - ultimaMedida)) { Mide(); ultimaMedida = ahora; }
                    if (BytesEnDisco > TopeBytes) Recorta();
                }
            }
            internal static void Actividad() { Interlocked.Increment(ref movimientos); }
            // (la 67) RECORRER LA CARPETA SOLO CUANDO PUEDE CAMBIAR ALGO. Medirla es mirar cada archivo (en el bar, decenas de miles), y con alguien hojeando o con el
            // relleno bajando portadas se hacia cada 15 s y otra vez cada 64 bajadas. Las portadas que llegan ya se suman al llegar; lo unico que se suma solo al
            // medir son las miniaturas de XP, y de esas se sabe cuantas pudo hacer como mucho (una por movimiento) y lo mas que ocupa una (256x256 a 4 bytes, mas la
            // orilla del PNG). Asi que se mide si con ese tope PODRIA pasarse del limite; si no, cada 5 min si hubo movimiento y cada hora si no lo hubo.
            internal const long MiniaturaMax = 272L * 1024;
            private static long movimientos, movimientosAlMedir; internal static long Medidas67;
            internal static bool PodriaPasarse(long bytes, long nuevos, long tope) { return bytes + nuevos * MiniaturaMax > tope; }
            private static bool TocaMedir(long desdeMs)
            {
                long nuevos = Interlocked.Read(ref movimientos) - Interlocked.Read(ref movimientosAlMedir);
                return (nuevos > 0 && PodriaPasarse(BytesEnDisco, nuevos, TopeBytes)) || desdeMs >= (nuevos > 0 ? 300000 : 3600000);
            }
            // (solo la prueba --prueba-pared-armado, sin pantalla ni carpeta) esas portadas cuentan como a la mano
            internal static void PruebaALaMano(IEnumerable<string> mbids) { lock (cerrojo) foreach (string m in mbids) enDisco.Add(m); Interlocked.Increment(ref ManoSigValor); }
            internal static string Ruta(string mbid) { return Path.Combine(carpeta, mbid + ".jpg"); }
            internal static bool EnDisco(string mbid) { lock (cerrojo) return enDisco.Contains(mbid); }
            internal static void Usada(string mbid) { lock (cerrojo) usadas.Add(mbid); }
            // LA PAGINA QUE SE MIRA (la pantalla, en cada RefreshAlbums): lo pedido de otra se deja (salvo, desde rapido-spotify, lo de las de al
            // lado y la que sigue hacia donde se va, que se baja por adelantado). Devuelve hacia donde se va (+1 o -1).
            internal static int Mira(char letra, int pagina, char vecinaDespues = '\0', char vecinaAntes = '\0')
            {
                lock (cerrojo)
                {
                    visVecinaDespues = vecinaDespues; visVecinaAntes = vecinaAntes;
                    if (letra == visLetra && pagina == visPagina) return visDir;
                    visDir = letra == visLetra && pagina < visPagina ? -1 : 1;
                    visLetra = letra; visPagina = pagina; visDesde = Environment.TickCount64;
                    quietaPagina = -1;   // (revision: al volver a una pagina que ya estuvo quieta, el adelanto vuelve a esperar los 6 cuadros y 600 ms)
                    Monitor.PulseAll(cerrojo);
                    return visDir;
                }
            }
            // (rapido-spotify) EL TURNO de una pagina: 0 la que se mira; 1 la siguiente hacia donde se va, 2 la de atras, 3 la de dos mas alla; 4 y 5 la
            // primera de la letra de despues y la de antes; -1 las demas (ya no se miran: se dejan). Bajo el cerrojo.
            private static int Turno(Pedido q)
            {
                if (q.Letra != visLetra)
                {
                    if (q.Pagina != 0 || q.Letra == '\0') return -1;
                    return q.Letra == visVecinaDespues ? 4 : q.Letra == visVecinaAntes ? 5 : -1;
                }
                int d = (q.Pagina - visPagina) * visDir;
                return d == 0 ? 0 : d == 1 ? 1 : d == -1 ? 2 : d == 2 ? 3 : -1;
            }
            internal static void Pide(string mbid, char letra, int pagina)
            {
                if (DatosGrandes.Contenida) return;   // (la 48.1) nadie la bajaria: la cola no crece
                lock (cerrojo)
                {
                    if (carpeta == null || enDisco.Contains(mbid) || sinPortada.Contains(mbid) || enCola.Contains(mbid)) return;
                    long hasta;
                    if (fallo.TryGetValue(mbid, out hasta) && Environment.TickCount64 < hasta) return;
                    cola.Add(new Pedido { Mbid = mbid, Letra = letra, Pagina = pagina, Pack = RocolaOsPgPaquete.Tiene(mbid) });
                    enCola.Add(mbid);
                    Monitor.PulseAll(cerrojo);
                }
            }
            private static void Corre()
            {
                while (true)
                {
                    Pedido p = null;
                    lock (cerrojo)
                    {
                        while (p == null)
                        {
                            bool hayPaquete = false;
                            for (int i = 0; i < cola.Count && !hayPaquete; i++) hayPaquete = cola[i].Pack;
                            long falta = visDesde + (hayPaquete ? AsientaPaqueteMs : AsientaMs) - Environment.TickCount64;
                            if (falta > 0 && cola.Count > 0) { Monitor.Wait(cerrojo, (int)falta + 1); continue; }
                            // la de la pagina que se mira primero y, si no queda ninguna de ella, la de su turno (rapido-spotify: las de al lado, por
                            // adelantado); en cada turno, en el orden en que se pidieron
                            int mejor = -1, mejorTurno = int.MaxValue;
                            bool quieta = quietaLetra == visLetra && quietaPagina == visPagina;   // (el adelanto, solo con la pagina quieta)
                            for (int i = 0; i < cola.Count; i++)
                            {
                                int tu = Turno(cola[i]);
                                if (tu > 0 && !quieta) continue;
                                if (tu >= 0 && tu < mejorTurno) { mejor = i; mejorTurno = tu; if (tu == 0) break; }
                            }
                            if (mejor >= 0) { p = cola[mejor]; cola.RemoveAt(mejor); }
                            // lo de las paginas que ya pasaron (hojear deprisa): se deja sin preguntar a la red
                            for (int i = cola.Count - 1; i >= 0; i--)
                                if (Turno(cola[i]) < 0) { enCola.Remove(cola[i].Mbid); cola.RemoveAt(i); Dejadas++; }
                            if (p == null) Monitor.Wait(cerrojo, 10000);
                        }
                    }
                    Baja(p);
                }
            }
            // (revision 27-11-2026) ¿SE SABE YA QUE NO VALE LA PENA PEDIRLA? El Cover Art Archive dijo 404 o fallo hace menos de un minuto: ni entra en lo que
            // el relleno espera (RocolaOs.ParedGeneros.cs, «faltan») ni gasta su tope
            internal static bool NoVale(string mbid)
            {
                if (string.IsNullOrEmpty(mbid)) return true;
                lock (cerrojo) { long hasta; return sinPortada.Contains(mbid) || (fallo.TryGetValue(mbid, out hasta) && Environment.TickCount64 < hasta); }
            }
            // (la 55, PB) lo mismo con el mbid en un bufer
            internal static bool NoVale(ReadOnlySpan<char> mbid)
            {
                if (mbid.IsEmpty) return true;
                lock (cerrojo) { long hasta; return sinPortada.GetAlternateLookup<ReadOnlySpan<char>>().Contains(mbid) || (fallo.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(mbid, out hasta) && Environment.TickCount64 < hasta); }
            }
            internal static bool SinPortada(string mbid) { lock (cerrojo) return sinPortada.Contains(mbid); }
            // (27-11-2026) EL RELLENO (RocolaOs.ParedPortadas.cs): bajar una portada a la cache sin que nadie la espere; true si quedo a la mano.
            // fueALaRed: hubo una peticion de verdad (si no, no hace falta esperar entre una y otra)
            internal static bool BajaRelleno(string mbid, out bool fueALaRed)
            {
                fueALaRed = false;
                if (carpeta == null || RocolaOsPgPaquete.Tiene(mbid)) return false;
                if (BytesEnDisco > TopeBytes * 9 / 10) return false;   // (la cache ya esta casi llena: no se rellena para que Recorta la vacie)
                lock (cerrojo)
                {
                    if (enDisco.Contains(mbid) || enCola.Contains(mbid) || sinPortada.Contains(mbid)) return false;
                    long hasta;
                    if (fallo.TryGetValue(mbid, out hasta) && Environment.TickCount64 < hasta) return false;
                    enCola.Add(mbid);
                }
                fueALaRed = true;
                Baja(new Pedido { Mbid = mbid });
                return EnDisco(mbid);
            }
            private static void Baja(Pedido p)
            {
                string ruta = Ruta(p.Mbid);
                bool bien = false;
                try
                {
                    long delPaquete;
                    if (File.Exists(ruta)) bien = true;
                    else if ((delPaquete = RocolaOsPgPaquete.Extrae(p.Mbid, ruta)) > 0) { Interlocked.Add(ref bytesEnDisco, delPaquete); bien = true; Actividad(); }   // (27-11-2026) sacada del paquete: sin red
                    else
                    {
                        Interlocked.Increment(ref Pedidas);
                        // (rapido-spotify) una portada que se atasca suelta su hilo a los 20 s (el cliente es el del catalogo, con 5 min para el archivo
                        // grande): con 12 a la vez, una red que se cuelga no deja a la pagina sin hilos
                        using (CancellationTokenSource cts = new CancellationTokenSource(20000))
                        using (HttpResponseMessage r = RocolaOsPgDescarga.Http.Send(new HttpRequestMessage(HttpMethod.Get, Base + "/release-group/" + p.Mbid + "/front-250"), HttpCompletionOption.ResponseHeadersRead, cts.Token))
                        using (cts.Token.Register(delegate { try { r.Dispose(); } catch { } }))
                        {
                            int cod = (int)r.StatusCode;
                            if (cod == 200)
                            {
                                byte[] b;
                                using (Stream s = r.Content.ReadAsStream())
                                using (MemoryStream m = new MemoryStream())
                                {
                                    byte[] buf = new byte[16384]; int n;
                                    while ((n = s.Read(buf, 0, buf.Length)) > 0) { m.Write(buf, 0, n); if (m.Length > 2 * 1024 * 1024) throw new InvalidDataException("portada de mas de 2 MB"); }
                                    b = m.ToArray();
                                }
                                if (!RocolaOsPortadaBytes.EsImagen(b, b.Length)) throw new RocolaOsNoEsImagen();   // (la 53, L2) no es una imagen: no se guarda; se vuelve a pedir a los 60 s
                                RocolaOsPgDescarga.EscribeAtomico(ruta, b);
                                Interlocked.Add(ref bytesEnDisco, b.Length);
                                Interlocked.Increment(ref Bajadas);
                                Actividad();   // (30-11-2026, rendimiento)
                                bien = true;
                            }
                            else if (cod == 404) { lock (cerrojo) sinPortada.Add(p.Mbid); Interlocked.Increment(ref NoTienen); }
                            else
                            {
                                lock (cerrojo) fallo[p.Mbid] = Environment.TickCount64 + 60000;
                                Interlocked.Increment(ref Fallidas);
                                RocolaOsSpotifyCatalogoApi.ApuntaCallado("una portada del catalogo no se bajo (" + cod.ToString(CultureInfo.InvariantCulture) + ")");
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    lock (cerrojo) { if (ex is InvalidDataException) sinPortada.Add(p.Mbid); else fallo[p.Mbid] = Environment.TickCount64 + 60000; }
                    Interlocked.Increment(ref Fallidas);
                    RocolaOsSpotifyCatalogoApi.ApuntaCallado("una portada del catalogo no se bajo (" + ex.GetType().Name + ")");
                }
                lock (cerrojo) { enCola.Remove(p.Mbid); if (bien) { enDisco.Add(p.Mbid); usadas.Add(p.Mbid); } }
                if (bien)
                {
                    string mbid = p.Mbid;
                    RocolaOs.Encarga("pared_generos:portada", delegate { Form1 f = RocolaOs.LaRocola; if (f != null) f.RocolaOsPgLlegoPortada(mbid); });
                    // el tope: con las miniaturas de XP (g43 las trae aqui), se vuelve a medir cada 64 bajadas
                    if (Interlocked.Increment(ref desdeQueSeMidio) % 64 == 0 && TocaMedir(0)) Mide();
                    if (BytesEnDisco > TopeBytes) Recorta();
                }
            }
            // (revision 52, P1) UNA ENTRADA DE LA CACHE sin FileInfo: la enumeracion de .NET da el tamano y la fecha de cada entrada sin otra llamada al disco
            internal struct Arch { public string Ruta, Nombre; public long Len, Fecha; public bool EnRaiz; }
            private static bool EsTemp(ReadOnlySpan<char> n)
            {
                if (n.EndsWith(".t", StringComparison.Ordinal)) return true;
                int i = n.LastIndexOf(".t.");
                if (i < 0 || i + 3 >= n.Length) return false;
                for (int k = i + 3; k < n.Length; k++) if (n[k] < '0' || n[k] > '9') return false;
                return true;
            }
            private static EnumerationOptions Opciones() { return new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.System }; }
            private static long SumaCarpeta(string dir)
            {
                long t = 0;
                var e = new System.IO.Enumeration.FileSystemEnumerable<long>(dir, (ref System.IO.Enumeration.FileSystemEntry x) => x.Length, Opciones())
                { ShouldIncludePredicate = (ref System.IO.Enumeration.FileSystemEntry x) => !x.IsDirectory && !EsTemp(x.FileName) };
                foreach (long n in e) t += n;
                return t;
            }
            // un solo medidor a la vez: si ya hay uno midiendo (otra portada que acabo de bajarse), este no recorre la carpeta otra vez
            private static int midiendo;
            internal static void Mide()
            {
                if (Interlocked.CompareExchange(ref midiendo, 1, 0) != 0) return;
                try { long m = Interlocked.Read(ref movimientos); Interlocked.Exchange(ref bytesEnDisco, SumaCarpeta(carpeta)); Interlocked.Exchange(ref movimientosAlMedir, m); Interlocked.Increment(ref Medidas67); }
                catch { }
                finally { Volatile.Write(ref midiendo, 0); }
            }
            // (revision 52, P2) el nombre de la miniatura que XP hace de una portada: el mismo calculo que Form1.ThumbCachePath (hash del camino en
            // minusculas, el tamano y la fecha del archivo), para saber cuales son de portadas en uso
            internal static string NombreMiniatura(string ruta, long len, long fechaTicks)
            {
                string identidad = ruta.ToLowerInvariant() + "|" + len.ToString(CultureInfo.InvariantCulture) + "|" + fechaTicks.ToString(CultureInfo.InvariantCulture);
                return Fnv64(identidad).ToString("x16") + "_" + ThumbPx + "_v2.png";
            }
            // EL TOPE: se borran primero las que no se usaron en esta sesion, de la mas vieja a la mas nueva, hasta quedar en el 85 %. Las miniaturas de
            // las portadas que SI se usaron cuentan como usadas (antes, con otro nombre que el mbid, contaban como «no usadas» y se iban primero)
            private static readonly object cerrojoRecorta = new object();
            internal static void Recorta()
            {
                lock (cerrojoRecorta)
                {
                    try
                    {
                        string raiz = carpeta;
                        List<Arch> l = new List<Arch>();
                        long total = 0;
                        var e = new System.IO.Enumeration.FileSystemEnumerable<Arch>(raiz, (ref System.IO.Enumeration.FileSystemEntry x) =>
                            new Arch { Ruta = x.ToFullPath(), Nombre = x.FileName.ToString(), Len = x.Length, Fecha = x.LastWriteTimeUtc.UtcTicks, EnRaiz = string.Equals(x.Directory.ToString(), raiz, StringComparison.Ordinal) }, Opciones())
                        { ShouldIncludePredicate = (ref System.IO.Enumeration.FileSystemEntry x) => !x.IsDirectory && !EsTemp(x.FileName) };
                        foreach (Arch a in e) { total += a.Len; l.Add(a); }
                        long tope = TopeBytes, meta = tope * 85 / 100;
                        if (total <= tope) { Interlocked.Exchange(ref bytesEnDisco, total); return; }
                        HashSet<string> u; lock (cerrojo) u = new HashSet<string>(usadas, StringComparer.OrdinalIgnoreCase);
                        HashSet<string> minisEnUso = new HashSet<string>(StringComparer.Ordinal);
                        foreach (Arch a in l)
                            if (a.EnRaiz && a.Nombre.EndsWith(".jpg", StringComparison.Ordinal) && u.Contains(a.Nombre.Substring(0, a.Nombre.Length - 4)))
                                minisEnUso.Add(NombreMiniatura(a.Ruta, a.Len, a.Fecha));
                        l.Sort(delegate (Arch a, Arch b)
                        {
                            bool ua = a.EnRaiz ? u.Contains(Path.GetFileNameWithoutExtension(a.Nombre)) : minisEnUso.Contains(a.Nombre);
                            bool ub = b.EnRaiz ? u.Contains(Path.GetFileNameWithoutExtension(b.Nombre)) : minisEnUso.Contains(b.Nombre);
                            if (ua != ub) return ua ? 1 : -1;
                            return a.Fecha.CompareTo(b.Fecha);
                        });
                        foreach (Arch a in l)
                        {
                            if (total <= meta) break;
                            try
                            {
                                File.Delete(a.Ruta); total -= a.Len; Interlocked.Increment(ref Borradas);
                                if (a.EnRaiz) lock (cerrojo) enDisco.Remove(Path.GetFileNameWithoutExtension(a.Nombre));
                            }
                            catch { }
                        }
                        Interlocked.Exchange(ref bytesEnDisco, total);
                    }
                    catch (Exception ex) { RocolaOs.Falla("pared_generos", "al recortar la cache de portadas", ex); }
                }
            }
            // (solo la prueba --prueba-pared-cache) la carpeta de la cache sin arrancar los hilos
            internal static void PruebaCarpeta(string dir) { Volatile.Write(ref carpeta, dir); Volatile.Write(ref carpetaBarra, dir.TrimEnd('/') + "/"); Interlocked.Exchange(ref topeMirado, long.MinValue / 2); }
            // (la 67, prueba) una vuelta del hilo que cuida el tope, sin esperar: medir si toca y recortar si se paso
            internal static void PruebaVuelta(long desdeMs) { if (TocaMedir(desdeMs)) Mide(); if (BytesEnDisco > TopeBytes) Recorta(); }
            internal static void PruebaUsada(string mbid) { lock (cerrojo) { usadas.Add(mbid); enDisco.Add(mbid); } }
            internal static bool PruebaEnDisco(string mbid) { lock (cerrojo) return enDisco.Contains(mbid); }
        }
    }
}
