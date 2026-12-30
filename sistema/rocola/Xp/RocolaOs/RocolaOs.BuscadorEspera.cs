// LO DE SPOTIFY EN EL BUSCADOR NUEVO (Rocola OS; rediseno del buscador del 1-12-2026, REDISENO_BUSCADOR/PROPUESTA.md: B5 un solo orden, B7 Spotify antes y
// corregido, V1 lo local al instante y lo de Spotify a casillas reservadas; encargo S). Funcion «buscador2» (la del motor, RocolaOs.Buscador2.cs): apagada, o
// sin ROCOLA_OS, o mientras el motor no manda (su indice aun no esta listo y la busqueda la hizo XP), TODO es lo de antes (RocolaOs.SpotifyCatalogo.cs:
// la tarjeta «BUSCANDO / Cargando…», lo de Spotify detras de las primeras 8, a los 220 + 650 ms).
//
// LO QUE HACE (con el motor mandando; el gancho es el de siempre, g40, que corre despues del motor y de la letra):
//   1. LO DEL DISCO SALE AL INSTANTE en cada busqueda (nada se esconde ya tras «Cargando…»).
//   2. A Spotify se le pregunta UNA vez por consulta, a los 400 ms de la ULTIMA tecla (antes 870) y con lo escrito ya completado y corregido por el
//      diccionario (RocolaOsBuscador2.Interpreta(escrito).ParaSpotify); minimo 3 letras. Sin red o frenando (429): lo del disco, sin esperas ni casillas.
//   3. CASILLAS RESERVADAS: mientras la respuesta no esta en memoria, hasta 4 tarjetas «BUSCANDO EN SPOTIFY» (borde punteado verdoso, el icono de
//      Spotify en el sitio de la portada y dos barras que brillan) van DETRAS de los aciertos fuertes del disco (relevancia >= max(0,5, la mejor - 0,2),
//      como mucho 6 seguidos) y DELANTE de los flojos. Al llegar la respuesta las mejores de Spotify ocupan ESAS casillas y el resto de lo de Spotify va
//      al final: nada de lo que ya se veia cambia de sitio; si Spotify trae menos, las que sobran desaparecen. La tarjeta elegida sigue elegida; una
//      casilla reservada no hace nada al pulsarla; la casilla de arriba dice «N resultados · y Spotify…».
//   4. SI LA RESPUESTA YA ESTA EN MEMORIA (se busco antes): todo de golpe, en UN SOLO ORDEN, sin casillas.
//   5. UN SOLO ORDEN (B5): cada cancion, disco y artista de Spotify se puntua con RocolaOsBuscador2.Puntua (su puesto en la respuesta hace de fama) y se
//      mezcla con lo del disco con la misma traza que al llegar: tus aciertos fuertes (hasta 6), lo mejor de Spotify que tambien es fuerte (hasta 4) y lo demas
//      por puntos, con LO TUYO ANTES a igual relevancia (la fama de Spotify solo ordena lo de Spotify entre si: mira el «de memoria» de RocolaOsSpotifyMezcla2);
//      lo dudoso se quita (relevancia < la mejor de todo - Dudoso, sin ser exacto, o menos de 0,5). Un artista de Spotify entra aunque su nombre no CONTENGA lo escrito; tu artista se reconoce aunque el nombre no sea igual
//      («Beatles» = «The Beatles»). Siguen como hoy: quitar la misma grabacion que ya tienes (RocolaOs.SpotifyRepetida.cs), los topes (8 canciones, 3
//      discos y 3 artistas, 40 en total), «Todos los discos de…» y lo que hace elegir cada tarjeta.
//   6. SI LO ESCRITO ES UN ARTISTA (B6) y es de Spotify: su tarjeta primero y enseguida sus canciones de esa misma respuesta (si es un artista tuyo, el
//      motor ya puso el y sus canciones delante).
//   7. LA MEMORIA DE RESPUESTAS: 7 dias (RocolaOs.SpotifyCatalogoApi.cs, ...Memoria.cs), con la clave del texto ya corregido; y al llegar cada respuesta (y al
//      leer las guardadas en el disco, al arrancar, en un hilo de fondo) los nombres van al diccionario del buscador (RocolaOsBuscador2.Aprende).
// Los tiempos son constantes con nombre (aqui y en SpotifyCatalogoApi.cs). La tarjeta de espera es un SearchItem de Kind 4 (nunca sale de aqui); su dibujo,
// con el brillo de sus barras, va en RocolaOs.BuscadorCargando.cs (la pieza 3 del buscador con portadas); ganchos propios: g680 y g681-g682 (Codigo/).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;

namespace Rocola
{
    // LO QUE CONTESTA SPOTIFY SE APRENDE (B8): los nombres de artistas, discos y canciones, al diccionario del buscador (sugerir y corregir sin internet)
    internal static class RocolaOsSpotifyAprendeNombres
    {
        private static int deDiscoArrancado;
        // (desde el hilo del catalogo) lo que acaba de contestar Spotify
        internal static void Llego(RocolaOsSpotifyCatalogoBusqueda b)
        {
            if (b == null || !RocolaOsBuscador2.Activa) return;
            try { RocolaOsBuscador2Dic.Aprende(Nombres(b), EdadTicks(b)); }
            catch (Exception ex) { RocolaOs.Falla("spotify_catalogo", "aprender lo de Spotify", ex); }
        }
        // (2-12-2026, C10) cuanto hace que se contesto (b.Tomada), en ticks: lo guardado en el disco aprende con su fecha, no con la de hoy
        internal static long EdadTicks(RocolaOsSpotifyCatalogoBusqueda b) { return Math.Max(0L, Environment.TickCount64 - b.Tomada) * TimeSpan.TicksPerMillisecond; }
        internal static B2Aprendido[] Nombres(RocolaOsSpotifyCatalogoBusqueda b)
        {
            List<B2Aprendido> l = new List<B2Aprendido>(b.Artistas.Count + b.Discos.Count + b.Canciones.Count);
            foreach (RocolaOsSpotifyCatalogoArtista a in b.Artistas) if (a != null && !string.IsNullOrEmpty(a.Nombre)) l.Add(new B2Aprendido { Tipo = 0, Nombre = a.Nombre });
            foreach (RocolaOsSpotifyCatalogoDisco d in b.Discos) if (d != null && !string.IsNullOrEmpty(d.Nombre)) l.Add(new B2Aprendido { Tipo = 1, Nombre = d.Nombre, De = d.Artista });
            bool sinExp = RocolaOsSpotifyExplicitas.Encendida;   // (2-12-2026, S2) lo que se sabe explicito no se sugiere si luego no va a salir (lo que no se sabe, si: solo es un nombre)
            foreach (RocolaOsSpotifyCatalogoCancion c in b.Canciones) if (c != null && !string.IsNullOrEmpty(c.Titulo) && !(sinExp && c.Explicita == 1)) l.Add(new B2Aprendido { Tipo = 2, Nombre = c.Titulo, De = c.Artista, Disco = c.Disco });
            return l.ToArray();
        }
        // AL ARRANCAR, EN UN HILO DE FONDO: lo que Spotify contesto en los ultimos 7 dias y quedo guardado en el disco, al diccionario (una sola vez). Unos
        // segundos despues de abrir (que el arranque no compita); a lo mas las 1500 mas nuevas (el diccionario guarda 20 000 nombres).
        internal static void ArrancaDeDisco()
        {
            if (!RocolaOsBuscador2.Activa || Interlocked.Exchange(ref deDiscoArrancado, 1) != 0) return;
            RocolaOs.Hilo("spotify_catalogo:aprende", delegate
            {
                try
                {
                    Thread.Sleep(5000);
                    long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    // (2-12-2026, R6) de UNA EN UNA: se lee cada busqueda guardada, se aprende y se suelta antes de leer la siguiente (antes las 1 500 estaban vivas a la vez, decenas de MB,
                    // en un A4 de dos nucleos en pleno arranque); el diccionario que queda es el mismo (todas con el mismo instante, como cuando se aprendian de golpe)
                    long ahora = RocolaOsBuscador2Dic.Reloj();
                    int n = RocolaOsSpotifyMemoria.BusquedasGuardadas(1500, delegate (RocolaOsSpotifyCatalogoBusqueda b)
                    {
                        if (b == null || !RocolaOsBuscador2.Activa) return;
                        RocolaOsBuscador2Dic.AprendeLotes(new List<KeyValuePair<B2Aprendido[], long>> { new KeyValuePair<B2Aprendido[], long>(Nombres(b), EdadTicks(b)) }, ahora);
                    });
                    if (n > 0) RocolaOs.Apunta("spotify_catalogo", "buscador: " + n + " busquedas guardadas en el disco, sus nombres al diccionario (" + (long)((System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency) + " ms)");
                }
                catch (Exception ex) { RocolaOs.Falla("spotify_catalogo", "aprender lo guardado", ex); }
            });
        }
    }

    public partial class Form1
    {
        // ---------- los tiempos y las medidas ----------
        internal const int RocolaOsSpReservadas = 4;     // casillas «Buscando en Spotify» como mucho
        internal const int RocolaOsSpFuertesMax = 6;     // aciertos fuertes del disco que van delante de ellas, como mucho
        internal const double RocolaOsSpRelMinima = 0.5; // lo de Spotify con menos relevancia que esto no entra
        internal const double RocolaOsSpMargenFuerte = 0.2;
        internal const int RocolaOsSpKindEspera = 4;     // el Kind de la tarjeta de espera (0 artista, 1 disco, 2 cancion, 3 servicio)
        private const int RocolaOsSpCancionesMax = 8, RocolaOsSpDiscosMax = 3;   // (los de siempre; los artistas, RocolaOsSpotifyArtistasMax)

        private bool rocolaOsSpNuevo;        // la busqueda de ahora la lleva el buscador nuevo (si no, todo como antes)
        private int rocolaOsSpTeclaUlt = int.MinValue, rocolaOsSpEsperaVigente = RocolaOsSpotifyCatalogoApi.EsperaBuscadorNuevoMs;   // (C12) la tecla de la busqueda anterior (tecleoUltimo de entonces; int.MinValue = ninguna: se olvida con el buscador cerrado) y la espera que se decidio para la tecla de ahora
        private bool rocolaOsSpReservando;   // lo que se ensena lleva las casillas reservadas (falta la respuesta de Spotify)
        internal static long RocolaOsSpReservasMostradas, RocolaOsSpMezclas;   // (las pruebas y el estado)

        // la tarjeta de espera: cuatro fijas (la misma en cada busqueda: la que ya estaba no vuelve a «entrar» ni cambia de sitio al teclear otra letra)
        private static readonly SearchItem[] rocolaOsEsperas = CreaEsperas();
        private static SearchItem[] CreaEsperas()
        {
            SearchItem[] a = new SearchItem[RocolaOsSpReservadas];
            for (int i = 0; i < a.Length; i++) a[i] = new SearchItem { Kind = RocolaOsSpKindEspera, Display = "Buscando en Spotify", Key = "" };
            return a;
        }
        private static bool RocolaOsEsEspera(SearchItem it) { return it != null && it.Kind == RocolaOsSpKindEspera; }

        // ================================================================= g40, con el motor nuevo =================================================
        // ¿Manda el buscador nuevo en la busqueda que acaba de hacerse? (la funcion encendida, el motor listo y con algo escrito)
        private bool RocolaOsSpBuscadorNuevoManda() { return RocolaOs.Activo && RocolaOsBuscador2.Activa && RocolaOsBuscador2Mando && searchOverlay != null; }

        private List<SearchItem> RocolaOsSpotifyResultados2(string consulta, List<SearchItem> res)
        {
            rocolaOsSpNuevo = true;
            string q = RocolaOsSpotifyCatalogoClave(consulta);
            rocolaOsSpXp = res; rocolaOsSpEscrito = consulta; rocolaOsSpConsulta = q;
            rocolaOsSpEspera = false; rocolaOsSpGen++;
            if (rocolaOsSpReloj != null) { try { rocolaOsSpReloj.Dispose(); } catch { } rocolaOsSpReloj = null; }
            RocolaOsSpPonReservando(false);
            // (2-12-2026, C12) el ritmo con que se teclea se mide en TODAS las teclas, tambien en las dos primeras letras (que no preguntan nada): si no, la 3.a no sabria a que ritmo venia
            // y la primera pregunta de cada palabra saldria a los 400 ms de siempre
            int desdeTecla = Environment.TickCount - tecleoUltimo, ultima = tecleoUltimo;
            if (ultima != rocolaOsSpTeclaUlt)
            {   // (una tecla nueva desde la ultima vez que se pregunto; RecomputeResults puede correr dos veces por la misma tecla: la 2.a hereda la espera)
                bool suelta = desdeTecla >= 0 && (desdeTecla < 150 || RocolaOsPosaSuelta);   // (una tecla tras una pausa de 220 ms o mas pasa por Posar en el acto; la ultima de una tanda deprisa llega a los 220 ms)
                rocolaOsSpEsperaVigente = suelta && rocolaOsSpTeclaUlt != int.MinValue ? RocolaOsSpotifyCatalogoApi.EsperaTrasTeclaMs((long)unchecked(ultima - rocolaOsSpTeclaUlt)) : RocolaOsSpotifyCatalogoApi.EsperaBuscadorNuevoMs;
                rocolaOsSpTeclaUlt = ultima;
                if (rocolaOsSpEsperaVigente > RocolaOsSpotifyCatalogoApi.EsperaBuscadorNuevoMs) RocolaOsSpotifyCatalogoApi.ApuntaCallado("buscador: se teclea despacio (mas de " + RocolaOsSpotifyCatalogoApi.TeclaLentaUmbralMs + " ms entre letras): se espera " + rocolaOsSpEsperaVigente + " ms desde la ultima letra antes de preguntar a Spotify");
            }
            if (q.Length < 3 || !RocolaOsSpotifyCatalogoApi.HayLlave) { RocolaOsSpotifyCatalogoApi.OlvidaBusqueda(); return RocolaOsSpotifyCatalogoVisto(res, consulta); }
            // lo que se le pregunta a Spotify: lo escrito ya completado y corregido cuando el diccionario esta seguro (con apodos: «el buki» -> «los bukis»)
            string qs = q;
            try
            {
                B2Interpretacion ia = RocolaOsBuscador2.Interpreta(consulta);
                string para = RocolaOsSpotifyCatalogoClave(ia.ParaSpotify);
                if (para.Length >= 3) qs = para;
            }
            catch (Exception ex) { RocolaOs.Falla("spotify_catalogo", "interpretar lo escrito", ex); }
            RocolaOsPlan65 p65 = RocolaOsO65De(consulta);
            if (p65 != null && p65.ParaSpotify != null) qs = p65.ParaSpotify;   // (la 65) sin las palabras de tipo ni el relleno
            rocolaOsSpConsulta = qs;
            // ya se sabe: lo contestado para lo corregido o, si no, para lo escrito tal cual (el diccionario aprende: la 2.a vez que se teclea «quinteto» ya se completa a
            // «Quinteto ...» y lo guardado de la 1.a es de «quinteto»)
            RocolaOsSpotifyCatalogoBusqueda b = RocolaOsSpotifyCatalogoApi.BuscaYa(qs) ?? (qs != q ? RocolaOsSpotifyCatalogoApi.BuscaYa(q) : null);
            if (b != null)
            {
                // ya se sabe (se busco antes): todo de golpe, en un solo orden y sin casillas. Y no sale la pregunta que quedara pendiente de una letra de antes («tem» al
                // teclear «tema»): el buscador de antes la dejaba salir
                RocolaOsSpotifyCatalogoApi.OlvidaBusqueda();
                int nSp;
                List<SearchItem> m = RocolaOsSpotifyMezcla2Estable(res, b, consulta, false, out nSp);
                CuentaResultados(consulta, RocolaOsSpLocales() + nSp);
                RocolaOsO65PideSegunda(b);   // (la 65)
                return RocolaOsSpotifyCatalogoVisto(m, consulta);
            }
            // a los 400 ms de la ULTIMA tecla (esto corre a los 220 ms de ella, tras posarse lo escrito: faltan unos 180); sin teclear (volver de una pared), ya
            // (2-12-2026, C12) y a los 1 200 si quien teclea lo hace despacio (las dos ultimas teclas a mas de 500 ms: las flechas de la rocola, casi 1 s por letra): una pregunta por
            // letra desde la tercera era justo lo que el dueno no queria («nada de preguntar a Spotify en cada tecla»)
            int espera = rocolaOsSpEsperaVigente;
            int falta = espera - desdeTecla;
            if (falta < 0) falta = 0; else if (falta > espera) falta = espera;
            RocolaOsSpotifyCatalogoApi.Busca(qs, delegate (object r, string error)
            {
                RocolaOs.Encarga("spotify_catalogo:resultados", delegate { RocolaOsSpotifyCatalogoLlegoBusqueda(qs, r as RocolaOsSpotifyCatalogoBusqueda, error); });
            }, falta, delegate { return Environment.TickCount64 - (Environment.TickCount - tecleoUltimo); }, qs != q ? q : null, espera, delegate { return searchOpen; });   // (C7: con el buscador cerrado ya no se pregunta)
            // sin red o frenando: lo del disco, sin esperas ni casillas. Con el buscador de siempre (sin portadas) no hay donde dibujarlas: lo de Spotify entra al llegar
            // (2-12-2026, C4) y con la llave que Spotify rechaza (client_id o client_secret malos): la respuesta no va a llegar y las casillas parpadeaban 400 ms en cada busqueda
            if (RocolaOsSpotifyCatalogoApi.Frena || RocolaOsSpotifyCatalogoApi.SinRed || RocolaOsSpotifyCatalogoApi.Rechazada || !searchOverlay.Nuevo) return RocolaOsSpotifyCatalogoVisto(res, consulta);
            int sn;
            List<SearchItem> con = RocolaOsSpotifyMezcla2(res, null, consulta, false, out sn);
            RocolaOsSpPonReservando(true);
            CuentaResultados(consulta, RocolaOsSpLocales());
            return RocolaOsSpotifyCatalogoVisto(con, consulta);
        }

        // cuantos resultados del disco hay (los aciertos de la busqueda y las tarjetas de la letra, g114): lo que dice la casilla sin lo de Spotify
        private int RocolaOsSpLocales() { return (lastMatches != null ? lastMatches.Count : 0) + rocolaOsLetrasMetidas; }

        private void RocolaOsSpPonReservando(bool si)
        {
            rocolaOsSpReservando = si;
            if (searchOverlay != null) searchOverlay.RocolaOsReservando = si;
            if (si) RocolaOsSpReservasMostradas++;
        }

        // llego la respuesta (o fallo) de la busqueda de la consulta que se esperaba; true = es del buscador nuevo y ya se atendio
        private bool RocolaOsSpLlego2(string q, RocolaOsSpotifyCatalogoBusqueda b, string error)
        {
            if (!rocolaOsSpNuevo) return false;
            if (!searchOpen || rocolaOsSpConsulta != q || rocolaOsSpXp == null) return true;   // ya se escribio otra cosa (o se cerro)
            // (2-12-2026, C2) tampoco si lo escrito ya no es lo que se esperaba: con un atajo puesto («Lo mas pedido hoy»: no pasa por RecomputeResults y la consulta sigue siendo la
            // de antes) o con el buscador vacio (cerrado y vuelto a abrir antes de que llegara) lo que llega tarde pisaba la lista y dejaba las casillas en la bandera
            if (searchOverlay == null || string.IsNullOrEmpty(searchOverlay.Escrito) || searchOverlay.ModoAtajo != null)
            {
                RocolaOsSpPonReservando(false);
                RocolaOsSpotifyCatalogoApi.ApuntaCallado("buscador: llego tarde lo de Spotify (el buscador ya muestra otra cosa: un atajo o esta vacio): no se mezcla");
                return true;
            }
            try { return RocolaOsSpLlego2Pone(q, b); }
            catch (Exception ex)
            {   // (2-12-2026, C8) una excepcion dentro de la mezcla ya no deja las casillas reservadas puestas (el pedido ya se dio por contestado): se van y queda lo del disco
                RocolaOs.Falla("spotify_catalogo", "mezclar lo de Spotify", ex);
                try { RocolaOsSpPonReservando(false); RocolaOsSpotifyCatalogoPoneResultados(rocolaOsSpXp, RocolaOsSpLocales()); } catch (Exception ex2) { RocolaOs.Falla("spotify_catalogo", "volver a lo del disco", ex2); }
                return true;
            }
        }
        private bool RocolaOsSpLlego2Pone(string q, RocolaOsSpotifyCatalogoBusqueda b)
        {
            if (b == null)
            {   // fallo: las casillas se van y lo flojo sube (lo del disco, tal cual)
                if (rocolaOsSpReservando) { RocolaOsSpPonReservando(false); RocolaOsSpotifyCatalogoPoneResultados(rocolaOsSpXp, RocolaOsSpLocales()); }
                return true;
            }
            bool habiaCasillas = rocolaOsSpReservando;
            int nSp;
            List<SearchItem> m = RocolaOsSpotifyMezcla2Estable(rocolaOsSpXp, b, rocolaOsSpEscrito, habiaCasillas, out nSp);
            RocolaOsSpPonReservando(false);
            RocolaOsSpotifyCatalogoPoneResultados(m, RocolaOsSpLocales() + nSp);
            RocolaOsSpotifyCatalogoApi.PideEstado();
            RocolaOsO65PideSegunda(b);   // (la 65) si no trajo nada de los dos, UNA pregunta mas
            return true;
        }

        // LA MISMA LISTA SI NADA CAMBIO: al volver al buscador de una pared o de un disco (REGRESAR) se vuelve a buscar lo escrito, y lo aprendido entre tanto (un artista de Spotify
        // ya conocido va primero, B6) podria reordenar las tarjetas: «la misma eleccion» ya no seria la misma tarjeta. Con lo escrito, lo del disco y la respuesta de Spotify
        // iguales, se da la lista que ya se ensenaba (y su cuenta).
        private string rocolaOsSpEstEscrito; private RocolaOsSpotifyCatalogoBusqueda rocolaOsSpEstB; private SearchItem[] rocolaOsSpEstXp; private List<SearchItem> rocolaOsSpEstM; private int rocolaOsSpEstN; private int[] rocolaOsSpEstF65;
        private List<SearchItem> RocolaOsSpotifyMezcla2Estable(List<SearchItem> xp, RocolaOsSpotifyCatalogoBusqueda b, string escrito, bool llegada, out int nSp)
        {
            string claveEst = rocolaOsF65 == 0 ? escrito : escrito + "\t" + rocolaOsF65;   // (la 65: cada filtro, su lista)
            if (!llegada && b != null && rocolaOsSpEstM != null && ReferenceEquals(rocolaOsSpEstB, b) && rocolaOsSpEstEscrito == claveEst && rocolaOsSpEstXp.Length == xp.Count)
            {
                bool igual = true;
                for (int i = 0; i < xp.Count && igual; i++) igual = ReferenceEquals(rocolaOsSpEstXp[i], xp[i]);
                if (igual) { nSp = rocolaOsSpEstN; rocolaOsSpEstF65.CopyTo(rocolaOsF65Sp, 0); return new List<SearchItem>(rocolaOsSpEstM); }
            }
            List<SearchItem> m = RocolaOsSpotifyMezcla2(xp, b, escrito, llegada, out nSp);
            if (b != null) { rocolaOsSpEstB = b; rocolaOsSpEstEscrito = claveEst; rocolaOsSpEstXp = xp.ToArray(); rocolaOsSpEstM = new List<SearchItem>(m); rocolaOsSpEstN = nSp; if (rocolaOsSpEstF65 == null) rocolaOsSpEstF65 = new int[4]; if (rocolaOsF65Sp != null) rocolaOsF65Sp.CopyTo(rocolaOsSpEstF65, 0); }
            return m;
        }

        // ================================================================= la mezcla =================================================
        private sealed class RocolaOsSpCand
        {
            internal SearchItem It; internal int Tipo, Orden; internal double Rel, Pts, Mezcla; internal string Id, Nombre; internal string[] ArtistaIds;
            internal bool Faltan, SinFoto, Conocido; internal int Puesto;   // (la 65)
        }
        // LOS PUNTOS DE UNA COSA DE SPOTIFY FRENTE A LO TUYO (el orden de memoria): su relevancia entera y su «fama» (el puesto en la respuesta, hasta 150) llevada a 20
        // como mucho, por debajo de los 25 de lo tuyo; un artista conserva sus 40 de artista (los mismos que lleva un artista tuyo)
        private const double RocolaOsSpFamaFrenteALoTuyo = 20.0 / 150.0;
        private static double RocolaOsSpPuntosDeMezcla(RocolaOsSpCand c)
        {
            double deArtista = c.Tipo == 0 ? 40.0 : 0.0;
            double fama = Math.Max(0.0, c.Pts - c.Rel * 1000.0 - deArtista);
            return c.Rel * 1000.0 + deArtista + fama * RocolaOsSpFamaFrenteALoTuyo;
        }

        // «The Beatles» y «Beatles», «Los Bukis» y «Bukis»: el nombre sin sus articulos de delante ni espacios (para reconocer a tu artista)
        private static readonly HashSet<string> rocolaOsSpArticulos = new HashSet<string>(StringComparer.Ordinal) { "the", "el", "la", "los", "las", "un", "una" };
        internal static string RocolaOsSpClaveArtista(string nombre)
        {
            string n = MotorBusqueda.Normaliza(nombre ?? "");
            if (n.Length == 0) return n;
            string[] p = n.Split(' ');
            int d = 0;
            while (d < p.Length - 1 && rocolaOsSpArticulos.Contains(p[d])) d++;
            return string.Join("", p, d, p.Length - d);
        }
        // tus artistas por esa clave (a su nombre normalizado); se rehace si cambia la biblioteca (RocolaOsSpotifyTuyos da el mismo conjunto mientras vale)
        private Dictionary<string, string> rocolaOsSpTuyosClaves; private HashSet<string> rocolaOsSpTuyosClavesDe;
        private Dictionary<string, string> RocolaOsSpTuyosPorClave()
        {
            HashSet<string> tuyos = RocolaOsSpotifyTuyos();
            if (rocolaOsSpTuyosClaves != null && ReferenceEquals(rocolaOsSpTuyosClavesDe, tuyos)) return rocolaOsSpTuyosClaves;
            Dictionary<string, string> d = RocolaOsSpClavesDe(tuyos);
            rocolaOsSpTuyosClaves = d; rocolaOsSpTuyosClavesDe = tuyos;
            return d;
        }
        private static Dictionary<string, string> RocolaOsSpClavesDe(HashSet<string> tuyos)
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string nn in tuyos) { string k = RocolaOsSpClaveArtista(nn); if (k.Length > 0 && !d.ContainsKey(k)) d[k] = nn; }
            return d;
        }

        // LA LISTA DEL BUSCADOR con lo de Spotify. xp: lo del disco (y las tarjetas de la letra), tal como las dejo el motor. b == null: faltan las casillas
        // reservadas (la respuesta aun no esta). llegada: la respuesta acaba de llegar y habia casillas reservadas (las mejores de Spotify ocupan ESAS casillas y lo
        // demas va al final); si no, todo en un solo orden. nSp: cuantas tarjetas de Spotify entraron (la casilla las cuenta).
        private List<SearchItem> RocolaOsSpotifyMezcla2(List<SearchItem> xp, RocolaOsSpotifyCatalogoBusqueda b, string escrito, bool llegada, out int nSp)
        {
            nSp = 0;
            RocolaOsSpMezclas++;
            int N = xp.Count;
            // --- lo que el motor dijo de cada tarjeta del disco ---
            B2Fila[] fs = new B2Fila[N]; bool[] tiene = new bool[N];
            double mejor = 0; int fijas = 0; bool prefijo = true;
            for (int i = 0; i < N; i++)
            {
                tiene[i] = RocolaOsBuscador2Fila(xp[i], out fs[i]);
                if (tiene[i] && fs[i].Rel > mejor) mejor = fs[i].Rel;
                if (prefijo && tiene[i] && fs[i].Fija) fijas = i + 1; else prefijo = false;
            }
            // los aciertos fuertes seguidos del principio (con las tarjetas que el motor no puntuo -la letra-, que no se mueven)
            double umbral = Math.Max(RocolaOsSpRelMinima, mejor - RocolaOsSpMargenFuerte);
            int k = 0;
            while (k < N && k < RocolaOsSpFuertesMax && (!tiene[k] || fs[k].Fija || fs[k].Rel >= umbral)) k++;
            if (b == null)
            {
                List<SearchItem> con = new List<SearchItem>(N + rocolaOsEsperas.Length);
                for (int i = 0; i < k; i++) con.Add(xp[i]);
                for (int i = 0; i < rocolaOsEsperas.Length; i++) con.Add(rocolaOsEsperas[i]);
                for (int i = k; i < N; i++) con.Add(xp[i]);
                return con;
            }
            RocolaOsPlan65 p65 = RocolaOsO65De(escrito);   // (la 65) el plan de esta busqueda (null con la clave apagada: todo como la 64)
            // (la 65) con dos nombres, tambien lo que ya se tenga EN MEMORIA de cada uno por separado (sin pedir nada)
            RocolaOsSpotifyCatalogoBusqueda b0 = b;
            if (p65 != null) { p65 = RocolaOsO65UnSolo(p65, b); b = RocolaOsO65Junta(p65, b); }
            // --- lo de Spotify: lo que ya esta, las repetidas con lo tuyo y los artistas que son tuyos no entran ---
            HashSet<string> yaVan = null;
            foreach (SearchItem it in xp)
                if (it != null && it.Kind == 2 && it.TrackRef != null && it.TrackRef.Path != null && it.TrackRef.Path.StartsWith("spotify:", StringComparison.Ordinal))
                    (yaVan ?? (yaVan = new HashSet<string>(StringComparer.Ordinal))).Add(it.TrackRef.Path);
            int repetidas = 0, ocultas = 0; StringBuilder nombresRep = new StringBuilder();
            bool sinExp = RocolaOsSpotifyExplicitas.Encendida;   // (2-12-2026, S2) «Ocultar las canciones explicitas de Spotify»
            List<RocolaOsSpotifyCatalogoCancion> cs = new List<RocolaOsSpotifyCatalogoCancion>(); List<int> csPuesto = new List<int>();
            for (int i = 0; i < b.Canciones.Count; i++)
            {
                RocolaOsSpotifyCatalogoCancion c = b.Canciones[i];
                if (c == null) continue;
                if (RocolaOsSpotifyExplicitas.Oculta(c, sinExp)) { ocultas++; continue; }   // (antes de puntuar: lo que entra en su sitio es lo siguiente de la lista de siempre; su puesto en la respuesta, «la fama», no cambia)
                if (yaVan != null && c.Uri != null && yaVan.Contains(c.Uri)) continue;
                if (RocolaOsSpotifyYaEstaEnLocal(xp, c)) { repetidas++; if (nombresRep.Length < 300) nombresRep.Append(nombresRep.Length > 0 ? ", " : "").Append('«').Append(c.Titulo).Append("» de ").Append(c.Artista); continue; }   // (27-11-2026) la misma grabacion ya sale, la tuya: una sola vez
                cs.Add(c); csPuesto.Add(i);
            }
            // (la 53, A8) una vez por consulta: se volvia a apuntar en cada tecla que mezclaba otra vez la misma respuesta y se comia la bitacora (RocolaOs.Memoria.cs, UnaVez)
            if (repetidas > 0 && RocolaOsMemoria.UnaVez("sp_repetidas", b.Consulta, nombresRep.ToString())) RocolaOs.Apunta("spotify_catalogo", "buscador: " + repetidas.ToString(CultureInfo.InvariantCulture) + " cancion(es) de Spotify no salen: " + nombresRep + " (ya estan en tu musica)");
            if (ocultas > 0 && RocolaOsMemoria.UnaVez("sp_ocultas", b.Consulta, ocultas.ToString(CultureInfo.InvariantCulture))) RocolaOs.Apunta("spotify_catalogo", "buscador: " + ocultas.ToString(CultureInfo.InvariantCulture) + " cancion(es) de Spotify no salen (explicitas o sin saber si lo son)");
            Dictionary<string, string> tuyos = RocolaOsSpTuyosPorClave();
            List<RocolaOsSpotifyCatalogoArtista> ars = new List<RocolaOsSpotifyCatalogoArtista>(); List<int> arsPuesto = new List<int>();
            for (int i = 0; i < b.Artistas.Count; i++)
            {
                RocolaOsSpotifyCatalogoArtista ar = b.Artistas[i];
                if (ar == null || string.IsNullOrEmpty(ar.Nombre)) continue;
                string nnTuyo;
                if (tuyos.TryGetValue(RocolaOsSpClaveArtista(ar.Nombre), out nnTuyo)) { RocolaOsSpotifyApuntaUnida(ar, nnTuyo); continue; }   // (23-11-2026) tu artista que Spotify tambien tiene: su tarjeta abre la pared unida, sin otra tarjeta
                ars.Add(ar); arsPuesto.Add(i);
            }
            // --- los puntos de cada una (la misma cuenta que lo del disco) ---
            int nc = cs.Count, nd = b.Discos.Count, na = ars.Count;
            B2Cosa[] cosas = new B2Cosa[nc + nd + na];
            for (int i = 0; i < nc; i++) cosas[i] = new B2Cosa { Tipo = 2, Titulo = cs[i].Titulo, Artista = cs[i].Artista, Disco = cs[i].Disco, Puesto = csPuesto[i] };
            for (int i = 0; i < nd; i++) cosas[nc + i] = new B2Cosa { Tipo = 1, Titulo = b.Discos[i].Nombre, Artista = b.Discos[i].Artista, Puesto = i };
            for (int i = 0; i < na; i++) cosas[nc + nd + i] = new B2Cosa { Tipo = 0, Titulo = ars[i].Nombre, Puesto = arsPuesto[i] };
            B2Puntos[] pt = RocolaOsBuscador2.Puntua(p65 != null && (p65.Dos || p65.Pref >= 0) ? p65.Q : escrito, cosas);
            if (p65 != null && p65.Dos) RocolaOsO65PuntosDos(p65, cosas, pt);   // (la 65) lo que es de uno de los dos nombres entra
            int f65 = p65 != null ? rocolaOsF65 : 0;
            int maxCan = p65 != null && (p65.Dos || f65 != 0) ? 10 : RocolaOsSpCancionesMax, maxDis = p65 != null && (p65.Dos || f65 != 0) ? 10 : RocolaOsSpDiscosMax, maxArt = f65 != 0 ? 10 : RocolaOsSpotifyArtistasMax;
            if (p65 != null && p65.Mejor) RocolaOsO65SinRepetidas(cosas, pt);   // (la 65: lo repetido sale una vez, el tuyo)
            double mejorTodo = mejor;
            for (int i = 0; i < pt.Length; i++) if (pt[i].Casa && pt[i].Relevancia > mejorTodo) mejorTodo = pt[i].Relevancia;
            // entra lo que casa y tiene relevancia (la de siempre: 0,5; y no mas de «Dudoso» bajo la mejor de todo, lo del disco incluido) o es exacto
            Func<int, bool> entra = delegate (int j)
            {
                return pt[j].Casa && (pt[j].Exacto || (pt[j].Relevancia >= RocolaOsSpRelMinima && pt[j].Relevancia >= mejorTodo - RocolaOsBuscador2.Dudoso));
            };
            List<RocolaOsSpCand> sp = new List<RocolaOsSpCand>();
            int orden = 0, nCan = 0, nDis = 0, nArt = 0;
            for (int i = 0; i < nc && nCan < maxCan; i++)
            {
                if (!entra(i)) continue;
                RocolaOsSpotifyCatalogoCancion c = cs[i];
                Album a = RocolaOsSpotifyCatalogoDiscoDe(c); Track t = RocolaOsSpotifyCatalogoPista(c);
                sp.Add(new RocolaOsSpCand { Tipo = 2, Orden = orden++, Faltan = pt[i].Faltan, Puesto = csPuesto[i], Conocido = p65 != null && RocolaOsO65Conocido(b, c.ArtistaIds), Rel = pt[i].Relevancia, Pts = pt[i].Puntos, Id = c.Uri, ArtistaIds = c.ArtistaIds,
                    It = new SearchItem { Kind = 2, Display = (c.Artista.Length > 0 ? c.Artista + " - " : "") + c.Titulo, Key = "", AlbumRef = a, TrackRef = t } });
                nCan++;
            }
            HashSet<SearchItem> discosSp = new HashSet<SearchItem>();
            for (int i = 0; i < nd && nDis < maxDis; i++)
            {
                if (!entra(nc + i)) continue;
                RocolaOsSpotifyCatalogoDisco d = b.Discos[i];
                Album a = RocolaOsSpotifyCatalogoAlbum(d);
                SearchItem it = new SearchItem { Kind = 1, Display = (d.Artista.Length > 0 ? d.Artista + " - " : "") + d.Nombre, Key = "", AlbumRef = a };
                discosSp.Add(it);
                sp.Add(new RocolaOsSpCand { Tipo = 1, Orden = orden++, Faltan = pt[nc + i].Faltan, Puesto = i, Conocido = p65 != null && RocolaOsO65ConocidoNombre(b, d.Artista), Rel = pt[nc + i].Relevancia, Pts = pt[nc + i].Puntos, Id = d.Id, It = it });
                nDis++;
            }
            for (int i = 0; i < na && nArt < maxArt; i++)
            {
                if (!entra(nc + nd + i)) continue;
                RocolaOsSpotifyCatalogoArtista ar = ars[i];
                Album a = RocolaOsSpotifyCatalogoArtistaAlbum(ar);
                bool cono = p65 != null && RocolaOsO65Conocido(b, new[] { ar.Id });
                sp.Add(new RocolaOsSpCand { Tipo = 0, Orden = orden++, Faltan = pt[nc + nd + i].Faltan, Puesto = arsPuesto[i], Conocido = cono, SinFoto = p65 != null && !cono && string.IsNullOrEmpty(ar.PortadaUrl), Rel = pt[nc + nd + i].Relevancia, Pts = pt[nc + nd + i].Puntos, Id = ar.Id, Nombre = ar.Nombre,
                    It = new SearchItem { Kind = 0, Display = ar.Nombre, Key = "", AlbumRef = a, Albums = new List<Album> { a } } });
                nArt++;
            }
            // lo de Spotify, en su orden: por puntos (a igualdad, el de Spotify primero)
            sp.Sort(delegate (RocolaOsSpCand x, RocolaOsSpCand y) { int c = y.Pts.CompareTo(x.Pts); return c != 0 ? c : x.Orden.CompareTo(y.Orden); });
            // B6: lo escrito es un artista de Spotify (y no uno tuyo, a quien el motor ya puso delante): su tarjeta primero y enseguida sus canciones de esta respuesta
            int bloqueB6 = 0;   // (cuantas de las primeras de Spotify son el artista de lo escrito y sus canciones: van juntas)
            if (fijas == 0 && sp.Count > 1)
            {
                try
                {
                    string a0 = RocolaOsBuscador2.Interpreta(escrito).Artista;
                    if (a0 != null)
                    {
                        string ka = RocolaOsSpClaveArtista(a0);
                        int ia = sp.FindIndex(delegate (RocolaOsSpCand c) { return c.Tipo == 0 && RocolaOsSpClaveArtista(c.Nombre) == ka; });
                        if (ia >= 0)
                        {
                            RocolaOsSpCand art = sp[ia]; sp.RemoveAt(ia);
                            List<RocolaOsSpCand> suyas = new List<RocolaOsSpCand>(), resto = new List<RocolaOsSpCand>();
                            foreach (RocolaOsSpCand c in sp)
                                if (c.Tipo == 2 && suyas.Count < 7 && c.ArtistaIds != null && Array.IndexOf(c.ArtistaIds, art.Id) >= 0) suyas.Add(c); else resto.Add(c);
                            sp.Clear(); sp.Add(art); sp.AddRange(suyas); sp.AddRange(resto);
                            bloqueB6 = 1 + suyas.Count;
                        }
                    }
                }
                catch (Exception ex) { RocolaOs.Falla("spotify_catalogo", "el artista de lo escrito", ex); }
            }
            // «Todos los discos de «lo escrito»» (la pared con todos los discos de la busqueda): solo si algun disco de Spotify entro; va al final de lo de Spotify
            SearchItem todos = discosSp.Count > 0 ? RocolaOsSpotifyParedesTodosTarjeta(b0) : null;
            List<SearchItem> m = new List<SearchItem>(N + sp.Count + 1);
            if (llegada)
            {   // las mejores en las casillas reservadas (detras de los fuertes), lo flojo del disco, y el resto de Spotify al final
                int n = Math.Min(rocolaOsEsperas.Length, sp.Count);
                for (int i = 0; i < k; i++) m.Add(xp[i]);
                for (int i = 0; i < n; i++) m.Add(sp[i].It);
                for (int i = k; i < N; i++) m.Add(xp[i]);
                for (int i = n; i < sp.Count; i++) m.Add(sp[i].It);
                if (todos != null) m.Add(todos);
            }
            else
            {   // DE MEMORIA (todo se sabe antes de ensenar nada): UN SOLO ORDEN con la misma traza que al llegar, para que la lista sea la misma la 1.a vez y las demas:
                //   1. tus aciertos FUERTES del principio (las fijas del motor -tu artista y sus canciones- y lo que casa a 0,2 de LO MEJOR DE TODO, lo de Spotify
                //      incluido: si Spotify trae justo lo escrito y lo tuyo solo se parece, lo tuyo ya no va delante), como mucho 6;
                //   2. lo MEJOR de Spotify que tambien es fuerte (y el artista de lo escrito con sus canciones, B6), como mucho 4: el sitio de las casillas reservadas;
                //   3. lo demas, tuyo y de Spotify, por puntos, y A IGUAL RELEVANCIA LO TUYO ANTES: el puesto en la respuesta de Spotify (su «fama», hasta 150 puntos)
                //      solo ordena lo de Spotify entre si y frente a lo tuyo pesa como mucho 20 (lo tuyo lleva 25 por serlo). Una cancion tuya que nadie ha pedido
                //      aun no tiene fama; sin esto quedaba detras de las diez de Spotify que casan igual (revision del 1-12-2026).
                double umbralTodo = Math.Max(RocolaOsSpRelMinima, mejorTodo - RocolaOsSpMargenFuerte);
                int k2 = 0;
                while (k2 < N && k2 < RocolaOsSpFuertesMax && (!tiene[k2] || fs[k2].Fija || fs[k2].Rel >= umbralTodo)) k2++;
                int n2 = 0;
                while (n2 < sp.Count && n2 < rocolaOsEsperas.Length && (n2 < bloqueB6 || sp[n2].Rel >= umbralTodo)) n2++;
                for (int i = 0; i < k2; i++) m.Add(xp[i]);
                for (int i = 0; i < n2; i++) m.Add(sp[i].It);
                List<RocolaOsSpCand> cola = sp.GetRange(n2, sp.Count - n2);
                foreach (RocolaOsSpCand c in cola) c.Mezcla = RocolaOsSpPuntosDeMezcla(c);
                for (int i = 0; i < cola.Count; i++) cola[i].Orden = i;   // (su orden de ahora desempata: el de Spotify)
                cola.Sort(delegate (RocolaOsSpCand x, RocolaOsSpCand y) { int c = y.Mezcla.CompareTo(x.Mezcla); return c != 0 ? c : x.Orden.CompareTo(y.Orden); });
                int j = 0; double ultima = double.MaxValue;
                for (int i = k2; i < N; i++)
                {
                    if (tiene[i]) ultima = fs[i].Pts;   // (las que el motor no puntuo, la letra, heredan los de la de antes: no se mueven)
                    while (j < cola.Count && cola[j].Mezcla > ultima) m.Add(cola[j++].It);
                    m.Add(xp[i]);
                }
                while (j < cola.Count) m.Add(cola[j++].It);
                if (todos != null)
                {
                    int u = -1;
                    for (int i = m.Count - 1; i >= 0 && u < 0; i--) if (discosSp.Contains(m[i])) u = i;
                    m.Insert(u + 1, todos);
                }
            }
            nSp = sp.Count + (todos != null ? 1 : 0);
            if (p65 != null)
            {
                int nCuenta = p65.Filtros ? RocolaOsO65CuentaSp(nc, b.Discos, ars, entra) : 0;   // («Todos los discos de...» no es un disco: no cuenta)
                // (la 65) UN SOLO ORDEN NUEVO, salvo cuando llega la respuesta y alguien ya esta en las tarjetas: entonces nada de lo que ve cambia de sitio (como hoy)
                if (p65.Mejor && !(llegada && searchOverlay != null && searchOverlay.FocusResults))
                    m = RocolaOsO65Mezcla(p65, xp, sp, todos, out nSp);
                else
                {
                    if (p65.Mejor) m = RocolaOsO65Casillas(p65, xp, sp, todos, k);   // (lo que se ve no se mueve; las casillas reservadas, con el orden nuevo)
                    if (f65 != 0) m.RemoveAll(delegate (SearchItem it) { return it != null && it.Kind != RocolaOsF65Kind(f65); });
                }
                if (p65.Filtros) nSp = nCuenta;   // (la casilla y «Todo»: la suma de los botones)
            }
            return m;
        }
    }
}
