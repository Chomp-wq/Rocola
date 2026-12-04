// (2-12-2026, S2) LAS CUENTAS DE «OCULTAR LAS CANCIONES EXPLICITAS DE SPOTIFY» y de la memoria de 7 dias de las paredes de artista: las corre `rocola-xp --prueba-buscador-spotify`
// (RocolaOs.BuscadorEsperaPrueba.cs; con ROCOLA_IA_DATOS tambien las de la memoria en disco). Lo que pasa en pantalla (el buscador, el disco, el disco dorado, lo que se pide y
// no se cobra) va en la escena «explicitas» de Pruebas/RocolaOs/catalogo/prueba.sh.
using System;
using System.Collections.Generic;
using System.IO;

namespace Rocola
{
    internal static class RocolaOsSpotifyExplicitasPrueba
    {
        internal static void Corre(Action<string, bool> Si)
        {
            // los tiempos: las paredes de artista, 7 dias (antes 2 y 3), los discos 30, «Todos los discos» 12 h
            Si("S2: «Lo mejor de ARTISTA» (canciones de la pared) y los discos de un artista guardan 7 dias (" + RocolaOsSpotifyMemoria.CaducaHoras(RocolaOsSpotifyCatalogoApi.ParedCanciones) + " y " + RocolaOsSpotifyMemoria.CaducaHoras(RocolaOsSpotifyCatalogoApi.ParedArtista) + " h)",
                RocolaOsSpotifyMemoria.CaducaHoras(RocolaOsSpotifyCatalogoApi.ParedCanciones) == 168 && RocolaOsSpotifyMemoria.CaducaHoras(RocolaOsSpotifyCatalogoApi.ParedArtista) == 168);
            Si("S2: los discos siguen en 30 dias y «Todos los discos» en 12 h", RocolaOsSpotifyMemoria.CaducaHoras(RocolaOsSpotifyMemoria.TDisco) == 720 && RocolaOsSpotifyMemoria.CaducaHoras(RocolaOsSpotifyCatalogoApi.ParedTodos) == 12);
            // el campo que da Spotify
            Func<string, int> deJson = delegate (string j) { using (System.Text.Json.JsonDocument d = System.Text.Json.JsonDocument.Parse(j)) return RocolaOsSpotifyExplicitas.DeJson(d.RootElement); };
            Si("S2: «explicit»: true se lee 1, false 0, y sin el campo (o con otra cosa) -2 (Spotify no lo dijo: no se sabe)", deJson("{\"explicit\":true}") == 1 && deJson("{\"explicit\":false}") == 0 && deJson("{\"name\":\"x\"}") == -2 && deJson("{\"explicit\":null}") == -2);
            RocolaOsSpotifyCatalogoCancion si1 = new RocolaOsSpotifyCatalogoCancion { Id = "e1", Explicita = 1 }, si0 = new RocolaOsSpotifyCatalogoCancion { Id = "e0", Explicita = 0 }, siN = new RocolaOsSpotifyCatalogoCancion { Id = "en" };
            Si("S2: una cancion hecha sin decir nada de «explicit» queda en -1 (no se sabe)", siN.Explicita == -1);
            // apagado: nada se esconde
            RocolaOsSpotifyExplicitas.ForzadaPrueba = 0;
            Si("S2: apagado, ninguna se esconde (ni la explicita ni la que no se sabe)", !RocolaOsSpotifyExplicitas.Oculta(si1) && !RocolaOsSpotifyExplicitas.Oculta(si0) && !RocolaOsSpotifyExplicitas.Oculta(siN) && !RocolaOsSpotifyExplicitas.EsExplicita(si1));
            // encendido: se esconde la explicita Y la que no se sabe; sale solo la que se sabe que no lo es
            RocolaOsSpotifyExplicitas.ForzadaPrueba = 1;
            Si("S2: encendido, se esconde la explicita y la que no se sabe; sale solo la que se sabe limpia", RocolaOsSpotifyExplicitas.Oculta(si1) && RocolaOsSpotifyExplicitas.Oculta(siN) && !RocolaOsSpotifyExplicitas.Oculta(si0) && !RocolaOsSpotifyExplicitas.Oculta(null));
            Si("S2: HayDesconocidas ve la que no se sabe y no las demas", RocolaOsSpotifyExplicitas.HayDesconocidas(new List<RocolaOsSpotifyCatalogoCancion> { si1, si0, siN }) && !RocolaOsSpotifyExplicitas.HayDesconocidas(new List<RocolaOsSpotifyCatalogoCancion> { si1, si0 }) && !RocolaOsSpotifyExplicitas.HayDesconocidas(null)
                && !RocolaOsSpotifyExplicitas.HayDesconocidas(new List<RocolaOsSpotifyCatalogoCancion> { new RocolaOsSpotifyCatalogoCancion { Explicita = -2 } }));   // -2 (Spotify no lo dijo) no se vuelve a pedir
            // los nombres que se aprenden para sugerir: lo que se sabe explicito no (encendido); apagado, todo
            RocolaOsSpotifyCatalogoBusqueda bn = new RocolaOsSpotifyCatalogoBusqueda { Consulta = "n" };
            si1.Titulo = "Tema Explicito"; si0.Titulo = "Tema Limpio"; siN.Titulo = "Tema Sin Saber"; bn.Canciones.AddRange(new[] { si1, si0, siN });
            int conEnc = RocolaOsSpotifyAprendeNombres.Nombres(bn).Length;
            RocolaOsSpotifyExplicitas.ForzadaPrueba = 0; int conApag = RocolaOsSpotifyAprendeNombres.Nombres(bn).Length;
            Si("S2: al diccionario del buscador entran 3 nombres apagado y 2 encendido (la explicita no se sugiere; la que no se sabe si: es solo un nombre): " + conApag + " y " + conEnc, conApag == 3 && conEnc == 2);
            // la memoria en disco: el 13.o campo
            if (!RocolaOsSpotifyMemoria.Activa) { Console.WriteLine("      (sin ROCOLA_IA_DATOS: se saltan las de la memoria en disco de S2)"); RocolaOsSpotifyExplicitas.ForzadaPrueba = -1; return; }
            RocolaOsSpotifyCatalogoBusqueda b = new RocolaOsSpotifyCatalogoBusqueda { Consulta = "s2a" };
            Func<string, int, RocolaOsSpotifyCatalogoCancion> nueva = (id, ex) => new RocolaOsSpotifyCatalogoCancion { Id = id, Uri = "spotify:track:" + id, Titulo = "T " + id, Artista = "A", Disco = "D", DiscoId = "d1", DiscoUri = "spotify:album:d1", DuracionMs = 1000, Numero = 1, Explicita = ex };
            b.Canciones.Add(nueva("s1", 1)); b.Canciones.Add(nueva("s0", 0)); b.Canciones.Add(nueva("sn", -1));
            RocolaOsSpotifyMemoria.GuardaBusqueda("s2a", b);
            RocolaOsSpotifyCatalogoBusqueda l = RocolaOsSpotifyMemoria.Busqueda("s2a", "s2a", false);
            Si("S2: lo guardado en el disco conserva el «explicit» de cada cancion (1, 0 y -1)", l != null && l.Canciones.Count == 3 && l.Canciones[0].Explicita == 1 && l.Canciones[1].Explicita == 0 && l.Canciones[2].Explicita == -1);
            // lo de antes de esta version (la linea de la cancion sin el 13.o campo): no se sabe
            string dir = RocolaOsSpotifyMemoria.CarpetaDePrueba, f = null; DateTime nuevo = DateTime.MinValue;
            foreach (string x in Directory.GetFiles(dir, "busqueda-*.txt")) { DateTime t = File.GetLastWriteTimeUtc(x); if (t > nuevo) { nuevo = t; f = x; } }
            Si("S2: la busqueda de prueba esta en el disco", f != null);
            if (f == null) { RocolaOsSpotifyExplicitas.ForzadaPrueba = -1; return; }
            string[] ls = File.ReadAllLines(f);
            for (int i = 0; i < ls.Length; i++) if (ls[i].StartsWith("c\t", StringComparison.Ordinal)) ls[i] = ls[i].Substring(0, ls[i].LastIndexOf('\t'));   // (12 campos, como antes)
            File.WriteAllLines(f, ls);
            RocolaOsSpotifyCatalogoBusqueda vieja = RocolaOsSpotifyMemoria.Busqueda("s2a", "s2a", false);
            Si("S2: una linea guardada ANTES (sin el campo) se lee con -1 en las tres: no se sabe", vieja != null && vieja.Canciones.Count == 3 && vieja.Canciones[0].Explicita == -1 && vieja.Canciones[1].Explicita == -1 && vieja.Canciones[2].Explicita == -1);
            RocolaOsSpotifyExplicitas.ForzadaPrueba = 1;
            Si("S2: encendido, esa busqueda guardada sin el campo NO se sirve del disco (se vuelve a pedir a Spotify)", RocolaOsSpotifyMemoria.Busqueda("s2a", "s2a", false) == null);
            Si("S2: encendido y sin red (se pide la vieja), si se sirve (y esas canciones no saldran)", RocolaOsSpotifyMemoria.Busqueda("s2a", "s2a", true) != null);
            RocolaOsSpotifyExplicitas.ForzadaPrueba = 0;
            Si("S2: apagado, la misma se sirve del disco como siempre (no se vuelve a pedir nada)", RocolaOsSpotifyMemoria.Busqueda("s2a", "s2a", false) != null);
            // lo guardado con el campo (todo sabido) si se sirve encendido
            RocolaOsSpotifyCatalogoBusqueda bs = new RocolaOsSpotifyCatalogoBusqueda { Consulta = "s2b" }; bs.Canciones.Add(nueva("k1", 1)); bs.Canciones.Add(nueva("k0", 0));
            RocolaOsSpotifyMemoria.GuardaBusqueda("s2b", bs);
            RocolaOsSpotifyExplicitas.ForzadaPrueba = 1;
            Si("S2: encendido, una busqueda guardada con el campo en todas SI se sirve del disco (sin peticion)", RocolaOsSpotifyMemoria.Busqueda("s2b", "s2b", false) != null);
            // un disco y una pagina de pared, igual
            RocolaOsSpotifyCatalogoDisco dis = new RocolaOsSpotifyCatalogoDisco { Id = "s2d", Uri = "spotify:album:s2d", Nombre = "Disco S2", Artista = "A", Tipo = "album", Canciones = new List<RocolaOsSpotifyCatalogoCancion> { nueva("d1", 0), nueva("d2", 1) } };
            RocolaOsSpotifyMemoria.GuardaDisco("s2d", dis);
            RocolaOsSpotifyCatalogoDisco dl = RocolaOsSpotifyMemoria.Disco("s2d", false);
            Si("S2: un disco guardado con el campo se sirve encendido y trae sus dos canciones con su «explicit»", dl != null && dl.Canciones.Count == 2 && dl.Canciones[1].Explicita == 1);
            RocolaOsSpotifyCatalogoDisco dv = new RocolaOsSpotifyCatalogoDisco { Id = "s2v", Uri = "spotify:album:s2v", Nombre = "Disco viejo", Artista = "A", Tipo = "album", Canciones = new List<RocolaOsSpotifyCatalogoCancion> { nueva("v1", -1) } };
            RocolaOsSpotifyMemoria.GuardaDisco("s2v", dv);
            Si("S2: un disco guardado sin el campo (-1) NO se sirve encendido del disco, y sin red si", RocolaOsSpotifyMemoria.Disco("s2v", false) == null && RocolaOsSpotifyMemoria.Disco("s2v", true) != null);
            string clavePg = RocolaOsSpotifyCatalogoApi.ParedCanciones + "\n" + RocolaOsSpotifyCatalogoApi.ClavePagina("Artista S2", 0);
            RocolaOsSpotifyCatalogoPagina pg = new RocolaOsSpotifyCatalogoPagina { Offset = 0, Total = 2, Crudos = 2 }; pg.Canciones.Add(nueva("p1", 0)); pg.Canciones.Add(nueva("p2", -1));
            RocolaOsSpotifyMemoria.GuardaPagina(clavePg, pg);
            Si("S2: una pagina de «Lo mejor de» con una sin saber NO se sirve encendido del disco, y sin red si", RocolaOsSpotifyMemoria.Pagina(clavePg, false) == null && RocolaOsSpotifyMemoria.Pagina(clavePg, true) != null);
            RocolaOsSpotifyExplicitas.ForzadaPrueba = 0;
            Si("S2: apagado, esa pagina se sirve como siempre", RocolaOsSpotifyMemoria.Pagina(clavePg, false) != null);
            // la fecha de una pared de artista: de 5 dias aun vale (antes caducaba a los 2), de 8 ya no (sin red, hasta los 14)
            string archivoPg = null; DateTime nuevoPg = DateTime.MinValue;
            foreach (string x in Directory.GetFiles(dir, RocolaOsSpotifyCatalogoApi.ParedCanciones + "-*.txt")) { DateTime t = File.GetLastWriteTimeUtc(x); if (t > nuevoPg) { nuevoPg = t; archivoPg = x; } }
            if (archivoPg != null)
            {
                File.SetLastWriteTimeUtc(archivoPg, DateTime.UtcNow.AddDays(-5));
                bool a5 = RocolaOsSpotifyMemoria.Pagina(clavePg, false) != null;
                File.SetLastWriteTimeUtc(archivoPg, DateTime.UtcNow.AddDays(-8));
                bool a8 = RocolaOsSpotifyMemoria.Pagina(clavePg, false) == null, a8v = RocolaOsSpotifyMemoria.Pagina(clavePg, true) != null;
                File.SetLastWriteTimeUtc(archivoPg, DateTime.UtcNow.AddDays(-15));
                bool a15 = RocolaOsSpotifyMemoria.Pagina(clavePg, true) == null;
                Si("S2: «Lo mejor de» guardado hace 5 dias se sirve (antes ya habia vencido a los 2); a los 8 se pide de nuevo pero sin red aun se sirve; a los 15 ya no (14 es el tope)", a5 && a8 && a8v && a15);
            }
            else Si("S2: la pagina de pared se guardo en el disco", false);
            RocolaOsSpotifyExplicitas.ForzadaPrueba = -1;
        }
    }
}
