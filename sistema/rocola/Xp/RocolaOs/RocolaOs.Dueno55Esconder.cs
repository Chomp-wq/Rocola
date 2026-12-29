// LA 55, X10 Y LOS ALIAS DE X9 (15-12-2026): lo que la rocola ESCONDE (canciones, discos, canciones de Spotify) y los ARTISTAS JUNTADOS. Dos tablas
// propias en la carpeta de datos, de solo rutas, ids de Spotify y nombres (nada de esto toca un archivo de musica):
//   rocola_escondidas.txt   «E|tipo|ruta o id|dia|titulo|artista»: c = una cancion (su ruta), d = un disco (su carpeta), s = una cancion de Spotify (su
//                           uri). Lo escondido deja de salir en la pared, los discos y el buscador (g1722 en BuildAlbums, el buscador del telefono y
//                           RocolaOsSpotifyExplicitas.Oculta para Spotify); lo que ya estaba en la cola sigue sonando.
//   rocola_juntados.txt     «J|clave|nombre|dia|variantes» (X9 «Juntar»: los discos de las variantes salen con el nombre que eligio el dueno: g1721 en
//                           BuildAlbums) y «D|clave|dia» (X9 «Son distintos»: ya no se proponen).
// Lo lee cualquier hilo (el armado de la biblioteca va en el suyo): una foto que no cambia; cada cambio arma otra.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Rocola
{
    internal sealed class RocolaOsEscondida
    {
        internal char Tipo; internal string Ref, Titulo = "", Artista = ""; internal string Dia = "";
    }
    internal sealed class RocolaOsJuntado
    {
        internal string Clave, Nombre, Dia = ""; internal List<string> Variantes = new List<string>();
    }

    internal static class RocolaOsAliasEsconder
    {
        internal const string ArchivoEscondidas = "rocola_escondidas.txt", ArchivoJuntados = "rocola_juntados.txt";
        private const string CabeceraE = "ROCOLA-ESCONDIDAS v1", CabeceraJ = "ROCOLA-JUNTADOS v1";

        private sealed class Foto
        {
            internal readonly List<RocolaOsEscondida> Escondidas = new List<RocolaOsEscondida>();
            internal readonly List<RocolaOsJuntado> Juntados = new List<RocolaOsJuntado>();
            internal readonly Dictionary<string, string> Alias = new Dictionary<string, string>(StringComparer.Ordinal);
            internal readonly Dictionary<string, string> Distintos = new Dictionary<string, string>(StringComparer.Ordinal);
            internal readonly HashSet<string> Canciones = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            internal readonly HashSet<string> Discos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            internal readonly HashSet<string> Spotify = new HashSet<string>(StringComparer.Ordinal);
            internal long MalaMs; internal readonly List<string> Malos = new List<string>();   // (la 65) lo que no se pudo leer (y cuando): se vuelve a leer a los 2 s
        }
        private static readonly object cj = new object();
        private static volatile Foto foto;

        internal static void Recarga() { foto = null; }
        private static Foto F()
        {
            Foto f = foto;
            if (f != null && (f.MalaMs == 0 || Environment.TickCount64 - f.MalaMs < 2000)) return f;
            lock (cj)
            {
                if (foto != null && (foto.MalaMs == 0 || Environment.TickCount64 - foto.MalaMs < 2000)) return foto;
                f = new Foto();
                try
                {
                    foreach (string l in Renglones(ArchivoEscondidas, f))
                    {
                        string[] c = l.Split('|');
                        if (c.Length < 6 || c[0] != "E" || c[1].Length != 1 || c[2].Length == 0) continue;
                        RocolaOsEscondida e = new RocolaOsEscondida { Tipo = c[1][0], Ref = c[2], Dia = c[3], Titulo = c[4], Artista = c[5] };
                        if (e.Tipo != 'c' && e.Tipo != 'd' && e.Tipo != 's') continue;
                        if (Esta(f, e.Tipo, e.Ref)) continue;
                        Pon(f, e);
                    }
                    foreach (string l in Renglones(ArchivoJuntados, f))
                    {
                        string[] c = l.Split('|');
                        if (c.Length >= 5 && c[0] == "J" && c[1].Length > 0 && c[2].Trim().Length > 0)
                        {
                            RocolaOsJuntado j = new RocolaOsJuntado { Clave = c[1], Nombre = c[2].Trim(), Dia = c[3] };
                            foreach (string v in c[4].Split('\t')) if (v.Length > 0) j.Variantes.Add(v);
                            if (f.Alias.ContainsKey(j.Clave)) continue;
                            f.Juntados.Add(j); f.Alias[j.Clave] = j.Nombre;
                        }
                        else if (c.Length >= 3 && c[0] == "D" && c[1].Length > 0) f.Distintos[c[1]] = c[2];
                    }
                }
                catch (Exception ex) { RocolaOs.Falla(RocolaOsDueno.Bitacora, "leer lo escondido y los juntados", ex); }
                foto = f;
                return f;
            }
        }
        private static string[] Renglones(string archivo, Foto f)
        {
            try { string r = RocolaOsDueno.Datos(archivo); if (File.Exists(r)) return File.ReadAllLines(r); }
            catch (Exception ex) { f.MalaMs = Math.Max(1, Environment.TickCount64); f.Malos.Add(archivo); RocolaOs.Falla(RocolaOsDueno.Bitacora, "leer " + archivo, ex); }
            return new string[0];
        }
        // (la 65; con cj) la foto para CAMBIARLA: si la lectura habia fallado, se lee otra vez
        private static Foto ParaCambiar() { if (foto != null && foto.MalaMs != 0) foto = null; return F(); }
        private static bool Esta(Foto f, char tipo, string r)
        {
            return tipo == 'c' ? f.Canciones.Contains(r) : tipo == 'd' ? f.Discos.Contains(r) : f.Spotify.Contains(r);
        }
        private static void Pon(Foto f, RocolaOsEscondida e)
        {
            f.Escondidas.Add(e);
            if (e.Tipo == 'c') f.Canciones.Add(e.Ref); else if (e.Tipo == 'd') f.Discos.Add(e.Ref); else f.Spotify.Add(e.Ref);
        }
        private static void Guarda(Foto f)
        {
            StringBuilder e = new StringBuilder(CabeceraE + "\n");
            foreach (RocolaOsEscondida x in f.Escondidas)
                e.Append("E|").Append(x.Tipo).Append('|').Append(RocolaOsDueno.Campo(x.Ref)).Append('|').Append(x.Dia).Append('|').Append(RocolaOsDueno.Campo(x.Titulo)).Append('|').Append(RocolaOsDueno.Campo(x.Artista)).Append('\n');
            StringBuilder j = new StringBuilder(CabeceraJ + "\n");
            foreach (RocolaOsJuntado x in f.Juntados)
            {
                j.Append("J|").Append(x.Clave).Append('|').Append(RocolaOsDueno.Campo(x.Nombre)).Append('|').Append(x.Dia).Append('|');
                for (int i = 0; i < x.Variantes.Count; i++) j.Append(i > 0 ? "\t" : "").Append(RocolaOsDueno.Campo(x.Variantes[i]));
                j.Append('\n');
            }
            foreach (KeyValuePair<string, string> d in f.Distintos) j.Append("D|").Append(d.Key).Append('|').Append(d.Value).Append('\n');
            // (la 65) lo de antes no se pudo leer: se aparta en vez de pisarlo (se guardaba solo lo nuevo y todo lo escondido y lo juntado se perdia)
            if (foto != null)
                foreach (string a in foto.Malos)
                    try { string r = RocolaOsDueno.Datos(a); if (File.Exists(r)) File.Move(r, r + ".no-se-lee", true); } catch { }
            RocolaOsDueno.Escribe(RocolaOsDueno.Datos(ArchivoEscondidas), e.ToString());
            RocolaOsDueno.Escribe(RocolaOsDueno.Datos(ArchivoJuntados), j.ToString());
        }
        // una foto nueva con el cambio (la vieja la pueden estar leyendo otros hilos)
        private static Foto Copia(Foto f)
        {
            Foto n = new Foto();
            foreach (RocolaOsEscondida e in f.Escondidas) Pon(n, e);
            foreach (RocolaOsJuntado j in f.Juntados) { n.Juntados.Add(j); n.Alias[j.Clave] = j.Nombre; }
            foreach (KeyValuePair<string, string> d in f.Distintos) n.Distintos[d.Key] = d.Value;
            return n;
        }

        // ================================================================== lo que preguntan el armado de la biblioteca y los buscadores
        // (cualquier hilo) el nombre con que sale el artista de un disco: el que eligio el dueno si se junto (solo con revisa_biblioteca)
        internal static string Artista(string a)
        {
            if (a == null || !RocolaOsDueno.Revisa) return a;
            Foto f = F();
            if (f.Alias.Count == 0) return a;
            string n;
            return f.Alias.TryGetValue(RocolaOsDueno.ClaveArtista(a), out n) ? n : a;
        }
        internal static bool HayEscondidas { get { return RocolaOsDueno.Esconder && F().Escondidas.Count > 0; } }
        internal static object Cual { get { return RocolaOsDueno.Esconder ? F() : null; } }   // (la 67) la lista de lo escondido que vale ahora (otra: cambio algo)
        internal static bool Cancion(string ruta) { if (ruta == null || !RocolaOsDueno.Esconder) return false; Foto f = F(); return f.Canciones.Count > 0 && f.Canciones.Contains(ruta); }
        internal static bool Disco(string carpeta) { if (carpeta == null || !RocolaOsDueno.Esconder) return false; Foto f = F(); return f.Discos.Count > 0 && f.Discos.Contains(carpeta); }
        internal static bool Spotify(string uri, string discoUri)
        {
            if (!RocolaOsDueno.Esconder) return false;
            Foto f = F();
            return f.Spotify.Count > 0 && ((uri != null && f.Spotify.Contains(uri)) || (discoUri != null && f.Spotify.Contains(discoUri)));
        }
        internal static bool EsDistinto(string clave) { return F().Distintos.ContainsKey(clave); }
        internal static bool EstaJuntado(string clave) { return F().Alias.ContainsKey(clave); }

        // ================================================================== esconder y devolver (el hilo de la pantalla)
        internal static List<RocolaOsEscondida> Escondidas() { return new List<RocolaOsEscondida>(F().Escondidas); }
        internal static bool Esconde(char tipo, string r, string titulo, string artista, DateTime ahora)
        {
            lock (cj)
            {
                Foto f = ParaCambiar();
                if (Esta(f, tipo, r)) return false;
                Foto n = Copia(f);
                Pon(n, new RocolaOsEscondida { Tipo = tipo, Ref = r, Titulo = titulo ?? "", Artista = artista ?? "", Dia = RocolaOsDueno.Dia(ahora) });
                Guarda(n); foto = n; return true;
            }
        }
        internal static RocolaOsEscondida Devuelve(char tipo, string r)
        {
            lock (cj)
            {
                Foto f = ParaCambiar();
                RocolaOsEscondida e = f.Escondidas.Find(x => x.Tipo == tipo && string.Equals(x.Ref, r, tipo == 's' ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase));
                if (e == null) return null;
                Foto n = new Foto();
                foreach (RocolaOsEscondida x in f.Escondidas) if (!ReferenceEquals(x, e)) Pon(n, x);
                foreach (RocolaOsJuntado j in f.Juntados) { n.Juntados.Add(j); n.Alias[j.Clave] = j.Nombre; }
                foreach (KeyValuePair<string, string> d in f.Distintos) n.Distintos[d.Key] = d.Value;
                Guarda(n); foto = n; return e;
            }
        }

        // ================================================================== juntar y separar artistas (X9)
        internal static List<RocolaOsJuntado> Juntados() { return new List<RocolaOsJuntado>(F().Juntados); }
        internal static bool Junta(string clave, string nombre, List<string> variantes, DateTime ahora)
        {
            if (string.IsNullOrEmpty(clave) || string.IsNullOrWhiteSpace(nombre)) return false;
            lock (cj)
            {
                Foto f = ParaCambiar();
                Foto n = new Foto();
                foreach (RocolaOsEscondida e in f.Escondidas) Pon(n, e);
                foreach (RocolaOsJuntado j in f.Juntados) if (j.Clave != clave) { n.Juntados.Add(j); n.Alias[j.Clave] = j.Nombre; }
                foreach (KeyValuePair<string, string> d in f.Distintos) if (d.Key != clave) n.Distintos[d.Key] = d.Value;
                RocolaOsJuntado nj = new RocolaOsJuntado { Clave = clave, Nombre = RocolaOsDueno.Campo(nombre.Trim()), Dia = RocolaOsDueno.Dia(ahora) };
                if (variantes != null) nj.Variantes.AddRange(variantes);
                n.Juntados.Add(nj); n.Alias[clave] = nj.Nombre;
                Guarda(n); foto = n; return true;
            }
        }
        // deshacer un juntado (vuelven a salir separados) o marcar «son distintos» (ya no se proponen)
        internal static RocolaOsJuntado Separa(string clave, bool distintos, DateTime ahora)
        {
            lock (cj)
            {
                Foto f = ParaCambiar();
                RocolaOsJuntado quitado = f.Juntados.Find(x => x.Clave == clave);
                Foto n = new Foto();
                foreach (RocolaOsEscondida e in f.Escondidas) Pon(n, e);
                foreach (RocolaOsJuntado j in f.Juntados) if (j.Clave != clave) { n.Juntados.Add(j); n.Alias[j.Clave] = j.Nombre; }
                foreach (KeyValuePair<string, string> d in f.Distintos) n.Distintos[d.Key] = d.Value;
                if (distintos) n.Distintos[clave] = RocolaOsDueno.Dia(ahora); else n.Distintos.Remove(clave);
                Guarda(n); foto = n; return quitado;
            }
        }
    }

    public partial class Form1
    {
        // (g1721, en el armado de la biblioteca, en su hilo) el artista de un disco con los juntados del dueno
        private static string RocolaOsDuenoArtista(string artista) { return RocolaOsAliasEsconder.Artista(artista); }
        // (g1722) ¿entra este disco en la biblioteca? Sin sus canciones escondidas; un disco escondido, o sin ninguna cancion a la vista, no entra
        private static bool RocolaOsDuenoMuestra(Album al)
        {
            if (!RocolaOsDueno.Esconder || al == null) return true;
            if (RocolaOsAliasEsconder.Disco(al.Folder)) return false;
            if (al.Tracks.Count > 0) al.Tracks.RemoveAll(t => t != null && RocolaOsAliasEsconder.Cancion(t.Path));
            return al.Tracks.Count > 0;
        }
    }
}
