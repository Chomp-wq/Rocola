// LOS GENEROS QUE SE CONFUNDIAN (revision del 28-12-2026). GenreLabel (Codigo/Form1.Fondo.cs) busca pedacitos de palabra en orden, y cuatro etiquetas muy comunes
// caian antes en otra: «Classic Rock» (el genero 1 de los MP3) en Clasica, «Worship» en Hip-Hop por el «hip» de adentro, «Dubstep» en Reggae por el «dub» y «Banda
// sonora» en Regional por «banda». Aqui se cambian por la palabra que esa misma tabla ya entiende. Lo demas pasa tal cual (el mismo texto, sin pedir memoria).
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        private static readonly string[,] RocolaOsGeneroDice = {
            { "classic rock", "rock" }, { "classic-rock", "rock" }, { "rock clasico", "rock" }, { "rock cl\u00e1sico", "rock" },
            { "worship", "gospel" }, { "dubstep", "electro" }, { "banda sonora", "soundtrack" }, { "bandas sonoras", "soundtrack" },
        };
        // g: ya en minusculas
        internal static string RocolaOsGeneroFalsos(string g)
        {
            if (!RocolaOs.Activo) return g;
            for (int i = 0; i < RocolaOsGeneroDice.GetLength(0); i++)
                if (g.Contains(RocolaOsGeneroDice[i, 0], StringComparison.Ordinal)) g = g.Replace(RocolaOsGeneroDice[i, 0], RocolaOsGeneroDice[i, 1], StringComparison.Ordinal);
            return g;
        }
        // «Musica Disco 2» o «Musica Disco de los 70», y «Disco de los 80»: ahi si es la musica disco. p y f: donde empieza y donde acaba la palabra
        private static readonly string[] RocolaOsDiscoEpoca = { " de los 70", " de los 80", " de los 90", " de los a\u00f1os 70", " de los a\u00f1os 80", " de los setenta", " de los ochenta" };
        private static bool RocolaOsDiscoSiEsGenero(string t, int p, int f)
        {
            if (p >= 7 && (string.CompareOrdinal(t, p - 7, "musica ", 0, 7) == 0 || string.CompareOrdinal(t, p - 7, "m\u00fasica ", 0, 7) == 0) && (p == 7 || !char.IsLetterOrDigit(t[p - 8]))) return true;
            foreach (string e in RocolaOsDiscoEpoca) if (string.CompareOrdinal(t, f, e, 0, e.Length) == 0) return true;
            return false;
        }
        // (Codigo/Form1.Biblioteca.cs, EnNombre) «Exitos - Disco 1», «Disco de Oro»: ahi «disco» es el disco y no la musica disco (el infinito ya no lo creia; la pastilla si).
        // t: ya en minusculas. «Musica Disco», «Disco 80s» o «Disco Hits» siguen siendo Disco
        internal static bool RocolaOsDiscoNoEsGenero(string t, string pal)
        {
            if (pal != "disco" || !RocolaOs.Activo) return false;
            for (int p = t.IndexOf(pal, StringComparison.Ordinal); p >= 0; p = t.IndexOf(pal, p + 1, StringComparison.Ordinal))
            {
                int f = p + pal.Length;
                if ((p > 0 && char.IsLetterOrDigit(t[p - 1])) || (f < t.Length && char.IsLetterOrDigit(t[f]))) continue;    // «discoteca»: esa no es la palabra
                if (RocolaOsDiscoSiEsGenero(t, p, f)) return false;
                while (f < t.Length && !char.IsLetterOrDigit(t[f])) f++;
                int g = f; while (g < t.Length && char.IsLetterOrDigit(t[g])) g++;
                string sigue = t.Substring(f, g - f); int n;
                if (sigue == "de" || sigue == "del" || sigue == "uno" || sigue == "dos" || sigue == "tres" || sigue == "completo" || (sigue.Length <= 2 && int.TryParse(sigue, out n) && n > 0 && n <= 30)) continue;
                return false;
            }
            return true;
        }
    }

    // (la 65) LO YA APUNTADO. rocola_stats.txt guarda el genero deducido (songGenre: «Lo mas sonado», la pastilla, el infinito) y no la etiqueta: esa sigue en el MP3. Una sola
    // vez, con la biblioteca ya abierta: las canciones apuntadas como Clasica, Hip-Hop, Reggae o Regional se vuelven a leer de fondo y, si su etiqueta es de las que se
    // confundian, toman su genero bueno. No hay generos puestos a mano; lo de otra etiqueta, lo que no tiene etiqueta y lo que ya no esta, se queda como esta.
    // Y LO DE LOS DISCOS: rocola_letras.txt guarda ya deducido el genero de cada disco (la pastilla de la pared, el infinito) y el color de cada letra, y solo se rehace si
    // cambia la biblioteca. g2981 (LeeTintes): sin la marca se leen los guardados, pero el paseo de fondo de XP los vuelve a contar una vez.
    public partial class Form1
    {
        internal const string RocolaOsGen65Marca = "rocola_generos65.txt";
        private static int rocolaOsGen65Paso;   // 0 sin mirar, 1 leyendo, 2 leido, 3 aplicado (falta la marca), 4 nada mas que hacer
        private static List<(string Ruta, string Era, string Es)> rocolaOsGen65Cambios;

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraGeneros65()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = "generos_apuntados",
                Que = "los generos ya apuntados que se confundian («Praise & Worship» como Hip-Hop, «Classic Rock» como Clasica) se corrigen UNA vez, leyendo de fondo la etiqueta del MP3",
                DeFabrica = true,
                Latido = f => f.RocolaOsGeneros65Latido(),
            });
        }

        private void RocolaOsGeneros65Latido()
        {
            if (rocolaOsGen65Paso == 4 || rocolaOsGen65Paso == 1 || !RocolaOsConfigLeida || libBuilding || albums.Count == 0) return;
            string marca = RocolaOs.Datos(RocolaOsGen65Marca), una = null;
            if (rocolaOsGen65Paso == 0)
            {
                if (System.IO.File.Exists(marca)) { rocolaOsGen65Paso = 4; return; }
                List<(string, string)> l = RocolaOsGeneros65Apuntadas();
                for (int i = 0; i < albums.Count && una == null; i++) if (albums[i] != null && albums[i].Tracks != null && albums[i].Tracks.Count > 0) una = albums[i].Tracks[0].Path;
                rocolaOsGen65Paso = 1;
                RocolaOs.Hilo("generos-apuntados", () =>
                {
                    int leidas;
                    List<(string, string, string)> c = RocolaOsGeneros65Lee(l, out leidas);
                    Volatile.Write(ref rocolaOsGen65Cambios, c);
                    Volatile.Write(ref rocolaOsGen65Paso, l.Count > 0 && leidas == 0 && !System.IO.File.Exists(una) ? 4 : 2);   // (ninguna se pudo abrir, ni una de la biblioteca: el disco no esta; la siguiente vez)
                });
            }
            else if (rocolaOsGen65Paso == 2)
            {
                int n = RocolaOsGeneros65Aplica(rocolaOsGen65Cambios);
                if (n > 0) RocolaOs.Apunta("generos_apuntados", n + " cancion(es) toman su genero bueno en lo ya apuntado");
                rocolaOsGen65Paso = 3;
            }
            else if (!statsDirty && !tintesPend)   // (ya se mando guardar, y los discos ya se contaron otra vez: ahora la marca)
            {
                rocolaOsGen65Paso = 4;
                RocolaOs.Hilo("generos-apuntados", () => System.IO.File.WriteAllText(marca, "hecho\n"));
            }
        }

        private static bool RocolaOsGeneros65Faltan() { return RocolaOs.Activo && RocolaOs.Encendida("generos_apuntados") && !System.IO.File.Exists(RocolaOs.Datos(RocolaOsGen65Marca)); }

        // (hilo de la pantalla: solo copia; como mucho las 2000 de XP)
        private List<(string, string)> RocolaOsGeneros65Apuntadas()
        {
            List<(string, string)> l = new List<(string, string)>();
            foreach (KeyValuePair<string, string> kv in songGenre)
                if (kv.Value == "Clasica" || kv.Value == "Hip-Hop" || kv.Value == "Reggae" || kv.Value == "Regional") l.Add((kv.Key, kv.Value));
            return l;
        }
        // (de fondo) lee la etiqueta sobre una cancion aparte: no toca la biblioteca
        private static List<(string, string, string)> RocolaOsGeneros65Lee(List<(string, string)> l, out int leidas)
        {
            List<(string, string, string)> r = new List<(string, string, string)>(); leidas = 0;
            foreach ((string ruta, string era) in l)
            {
                if (!System.IO.File.Exists(ruta)) continue;
                leidas++;
                string g = (Track.LeeEtiquetaAparte(new Track { Path = ruta, Artist = "", Title = "", Album = "", Genre = "" }, null).Genre ?? "").ToLowerInvariant();
                if (g.Length == 0 || RocolaOsGeneroFalsos(g) == g) continue;   // sin etiqueta, o no es de las que se confundian
                string es = GenreLabel(g);
                if (es != era) r.Add((ruta, era, es));
            }
            return r;
        }
        private int RocolaOsGeneros65Aplica(List<(string Ruta, string Era, string Es)> c)
        {
            int n = 0;
            foreach ((string ruta, string era, string es) in c)
            {
                string a;
                if (!songGenre.TryGetValue(ruta, out a) || a != era) continue;   // (sono mientras tanto: ya tiene la suya)
                songGenre[ruta] = es; n++;
            }
            if (n > 0) { statsDirty = true; topDirty = true; }
            return n;
        }
    }
}
