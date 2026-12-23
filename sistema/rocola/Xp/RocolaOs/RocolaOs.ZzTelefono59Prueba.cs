// LO DEL TELEFONO, LA FILA Y LOS CREDITOS DE LA 59 (ERRORES-59, puntos 23, 24, 25 y 28, e infinito-4): cuentas sin pantalla ni red, dentro de --prueba-telefono-pedir
// (RocolaOs.TelefonoPedirPrueba.cs la llama). Una Form1 sin construir (como RocolaOs.ZzPantalla55Prueba.cs) con su fila, sus creditos y lo que suena.
//   23  «Saltar» desde el telefono una de Spotify pagada: la fuente dice si se devuelve (antes de su mitad, o si aun no sonaba nada) y toma el final de una
//       vez: si ya habia decidido el suyo, no se devuelve dos veces; nunca lo del telefono, lo que no devuelve ni la de la casa
//   24  la marca «la puso el telefono» va por LUGAR de la fila: con la misma cancion de Spotify puesta por un cliente y por el telefono, solo la fuente del
//       telefono va sin devolver, y una pedida de un cliente que falla se devuelve aunque el telefono tenga la misma
//   infinito-4  lo mismo con lo del infinito: una pagada con la misma uri que la del infinito devuelve si falla, y la del infinito que vuelve con «Deshacer»
//       sigue sin devolver
//   25  la letra del renglon del estado vivo: «T» la del telefono, «N» la que no devuelve nada, «S» la de un cliente, «V» un video; al volver, la marca regresa
//       y solo la de un cliente da credito si ya no esta
//   28  el credito del telefono se crea y se gasta a prueba de un fallo a medias: pase lo que pase, los creditos quedan como estaban
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        private static PlayItem TfCancion(string ruta) { PlayItem it = new PlayItem(); it.IsVideo = false; it.Song = new Track { Path = ruta, Title = "Prueba", Artist = "Prueba" }; return it; }

        internal static void RocolaOsTfPrueba59(Action<string, bool> si)
        {
            Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
            typeof(Form1).GetField("queue", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(f, new List<PlayItem>());   // (readonly en XP; el Form1 no esta construido)
            PlayItem video = new PlayItem(); video.IsVideo = true; video.VideoPath = "/m/v.mp4";

            // ---------------- 24: la marca por lugar de la fila
            const string u = "spotify:track:abcDEF123";
            PlayItem deCliente = TfCancion(u), delTelefono = TfCancion(u), regresada = TfCancion(u);
            TfMarca mt = f.TfDe(delTelefono, true); mt.Tel = true; mt.Quien = "Telefono de prueba";
            f.TfDe(regresada, true).NoDevuelve = true;
            RocolaOsFuenteSpotify fc = new RocolaOsFuenteSpotify(u, "Prueba", 200000), ft = new RocolaOsFuenteSpotify(u, "Prueba", 200000), fr = new RocolaOsFuenteSpotify(u, "Prueba", 200000);
            bool mismos = ReferenceEquals(RocolaOsTfMarcaLector(deCliente, fc), deCliente) && ReferenceEquals(RocolaOsTfMarcaLector(delTelefono, ft), delTelefono) && ReferenceEquals(RocolaOsTfMarcaLector(regresada, fr), regresada);
            si("24: la misma cancion de Spotify de un cliente y del telefono: solo la fuente del telefono va sin devolver (antes, por la uri, las dos)", mismos && !fc.SinDevolver && ft.SinDevolver);
            si("24: la que no devuelve nada (regresar, el infinito) tambien va sin devolver", fr.SinDevolver);
            si("24: con un lector que no es de Spotify no pasa nada (devuelve el mismo lugar)", ReferenceEquals(RocolaOsTfMarcaLector(delTelefono, null), delTelefono) && ReferenceEquals(RocolaOsTfMarcaLector(null, fc), null) && !fc.SinDevolver);
            RocolaOsSpotify.TomaDevolucionesPendientes();   // (de cero)
            RocolaOsSpotifyPeticion falla = new RocolaOsSpotifyPeticion(u, "Prueba", 200000) { Devolver = true, FinMotivo = RocolaOsSpotifyPeticion.NoEmpezo };
            Volatile.Write(ref falla.Fase, RocolaOsSpotifyPeticion.Acabada);
            RocolaOsSpotify.Remata(falla);
            si("24: la de un cliente que falla se devuelve aunque el telefono tenga la misma cancion en la fila (queda pendiente sin ventana: " + RocolaOsSpotify.DevolucionesPendientes + ")", RocolaOsSpotify.DevolucionesPendientes == 1);
            RocolaOsSpotify.TomaDevolucionesPendientes();

            // ---------------- infinito-4: lo del infinito tambien por su lugar de la fila (antes, un conjunto de uris)
            PlayItem delInf = TfCancion(u), pagada = TfCancion(u);
            f.TfDe(delInf, true).NoDevuelve = true;   // (lo que hace RocolaOsInfPone al poner una)
            RocolaOsFuenteSpotify fi = new RocolaOsFuenteSpotify(u, "Prueba", 200000), fp = new RocolaOsFuenteSpotify(u, "Prueba", 200000);
            RocolaOsTfMarcaLector(delInf, fi); RocolaOsTfMarcaLector(pagada, fp);
            si("infinito-4 (a): con la del infinito sonando, una pagada con la MISMA uri se arma devolviendo si falla (antes, sin devolver: el cliente perdia su credito)", fi.SinDevolver && !fp.SinDevolver);
            RocolaOsFuenteSpotify fi2 = new RocolaOsFuenteSpotify(u, "Prueba", 200000);
            RocolaOsTfMarcaLector(delInf, fi2);   // (quitada y devuelta con «Deshacer»: el mismo lugar se arma otra vez, con otra fuente)
            si("infinito-4 (b): la del infinito que vuelve con «Deshacer» sigue sin devolver (antes, su uri ya no estaba en el conjunto y regalaba un credito)", fi2.SinDevolver);
            si("infinito-4: ya no hay conjunto de uris del infinito (la marca va solo por lugar de la fila)", typeof(Form1).GetField("rocolaOsInfUris", BindingFlags.NonPublic | BindingFlags.Static) == null);

            // ---------------- 23: saltar una de Spotify
            RocolaOsFuenteSpotify s0 = new RocolaOsFuenteSpotify(u, "Prueba", 200000);
            si("23: saltar una de Spotify que aun no empezo (nada sono): se devuelve", s0.SaltoDevuelve());
            RocolaOsFuenteSpotify sc = new RocolaOsFuenteSpotify(u, "Prueba", 200000); sc.SinDevolver = true;
            si("23: la que no se cobro como de Spotify (la casa, la sustituida, el telefono): no", !sc.SaltoDevuelve());
            const BindingFlags Priv = BindingFlags.NonPublic | BindingFlags.Instance;
            FieldInfo cp = typeof(RocolaOsFuenteSpotify).GetField("p", Priv), cs = typeof(RocolaOsFuenteSpotify).GetField("cuadrosSonido", Priv), cf = typeof(RocolaOsFuenteSpotify).GetField("finDecidido", Priv);
            int hz = 44100; try { hz = (int)typeof(RocolaOsFuenteSpotify).GetField("hz", Priv).GetValue(s0); } catch { }
            RocolaOsSpotifyPeticion qa = new RocolaOsSpotifyPeticion(u, "Prueba", 200000), qb = new RocolaOsSpotifyPeticion(u, "Prueba", 200000), qc = new RocolaOsSpotifyPeticion(u, "Prueba", 200000);
            RocolaOsFuenteSpotify sa = new RocolaOsFuenteSpotify(u, "Prueba", 200000), sb = new RocolaOsFuenteSpotify(u, "Prueba", 200000), sd = new RocolaOsFuenteSpotify(u, "Prueba", 200000);
            cp.SetValue(sa, qa); cs.SetValue(sa, (long)hz * 30);    // 30 s de 200
            cp.SetValue(sb, qb); cs.SetValue(sb, (long)hz * 150);   // 150 s de 200
            cp.SetValue(sd, qc); cs.SetValue(sd, (long)hz * 30); cf.SetValue(sd, 1);   // ya acabo sola (o fallo): manda su final
            bool da = sa.SaltoDevuelve();
            si("23: saltada a los 30 s de 200 (antes de la mitad): se devuelve, y la pedida queda cortada por la rocola sin devolver por el nucleo", da && Volatile.Read(ref qa.Fase) == RocolaOsSpotifyPeticion.Acabada && !qa.Devolver && qa.FinMotivo == RocolaOsSpotifyPeticion.Cortada);
            si("23: ... y una segunda pregunta ya no devuelve (el final ya se tomo)", !sa.SaltoDevuelve());
            si("23: saltada a los 150 s de 200 (pasada la mitad): no se devuelve", !sb.SaltoDevuelve() && Volatile.Read(ref qb.Fase) == RocolaOsSpotifyPeticion.Acabada);
            si("23: si la fuente ya habia decidido su final, el telefono no devuelve (nunca dos veces) y la pedida no se toca", !sd.SaltoDevuelve() && Volatile.Read(ref qc.Fase) != RocolaOsSpotifyPeticion.Acabada);
            // lo que decide «Saltar» del telefono (TfSaltaDevuelve): la de un cliente si; lo del telefono, lo que no devuelve y la de la casa nunca
            si("23: saltar la de un cliente de Spotify que aun no sonaba: se devuelve", f.TfSaltaDevuelve(deCliente, new RocolaOsFuenteSpotify(u, "Prueba", 200000)));
            si("23: la del telefono, la que no devuelve (regresar, el infinito) o un video: no", !f.TfSaltaDevuelve(delTelefono, new RocolaOsFuenteSpotify(u, "Prueba", 200000)) && !f.TfSaltaDevuelve(regresada, new RocolaOsFuenteSpotify(u, "Prueba", 200000)) && !f.TfSaltaDevuelve(video, null));
            PlayItem deLaCasa = TfCancion(u); object casaAntes = RocolaOsCasaReg.Item;
            try
            {
                RocolaOsCasaReg.Item = deLaCasa;
                si("23: la de la casa (musica desde la app de Spotify) aun sin empezar a leerse: no (no se cobro)", !f.TfSaltaDevuelve(deLaCasa, new RocolaOsFuenteSpotify(u, "Prueba", 200000)));
            }
            finally { RocolaOsCasaReg.Item = casaAntes; }
            si("23: una MP3 sin lector: no (y nada truena)", !f.TfSaltaDevuelve(TfCancion("/m/x.mp3"), null) && !f.TfSaltaDevuelve(null, null));

            // ---------------- 25: la letra del estado vivo
            si("25: la letra del renglon: cliente «S», telefono «T», no devuelve «N», video «V»", RocolaOsTfTipo(deCliente) == 'S' && RocolaOsTfTipo(delTelefono) == 'T' && RocolaOsTfTipo(regresada) == 'N' && RocolaOsTfTipo(video) == 'V');
            si("25: la que ya no esta al volver: solo la de un cliente (o un video) da credito", RocolaOsTfDaCredito('S') && RocolaOsTfDaCredito('V') && !RocolaOsTfDaCredito('T') && !RocolaOsTfDaCredito('N'));
            PlayItem vT = TfCancion("/m/t.mp3"), vN = TfCancion("/m/n.mp3"), vS = TfCancion("/m/s.mp3");
            bool igual = ReferenceEquals(f.RocolaOsTfRestaura(vT, 'T'), vT) && ReferenceEquals(f.RocolaOsTfRestaura(vN, 'N'), vN) && ReferenceEquals(f.RocolaOsTfRestaura(vS, 'S'), vS);
            si("25: al volver del apagon la marca regresa a su lugar (T: del telefono; N: no devuelve; S: sin marca)", igual && f.RocolaOsTfNoDevuelve(vT) && f.TfDe(vT, false).Tel && f.RocolaOsTfNoDevuelve(vN) && !f.TfDe(vN, false).Tel && f.TfDe(vS, false) == null);
            si("25: y vuelve a guardarse igual (T y N)", RocolaOsTfTipo(vT) == 'T' && RocolaOsTfTipo(vN) == 'N' && RocolaOsTfTipo(vS) == 'S');

            // ---------------- 28: crear y gastar el credito del telefono a prueba de un fallo a medias
            PlayItem nueva = TfCancion("/m/nueva.mp3");
            f.credits = 3; f.queue.Clear();
            bool ok = f.TfCreaYGasta(() => { f.queue.Add(nueva); f.credits--; throw new InvalidOperationException("prueba: truena despues de cobrar"); }, () => f.queue.Contains(nueva), "prueba 28");
            si("28: algo truena DESPUES de que AddItem cobro: la cancion entro y los creditos de los clientes siguen en 3 (antes, 2)", ok && f.credits == 3 && f.queue.Contains(nueva));
            f.credits = 0; f.queue.Clear();
            ok = f.TfCreaYGasta(() => { f.queue.Add(nueva); f.credits--; throw new InvalidOperationException("prueba"); }, () => f.queue.Contains(nueva), "prueba 28");
            si("28: ... sin creditos de clientes, quedan en 0 (antes, -1)", ok && f.credits == 0);
            f.credits = 3; f.queue.Clear();
            ok = f.TfCreaYGasta(() => { throw new InvalidOperationException("prueba"); }, () => f.queue.Contains(nueva), "prueba 28");
            si("28: truena ANTES de entrar: no entro y el credito creado se quita (3)", !ok && f.credits == 3 && f.queue.Count == 0);
            f.credits = 3; f.queue.Clear();
            ok = f.TfCreaYGasta(() => { f.queue.Add(nueva); throw new InvalidOperationException("prueba: truena antes de cobrar"); }, () => f.queue.Contains(nueva), "prueba 28");
            si("28: entra y truena ANTES de cobrar: la cancion queda y el credito creado no se queda regalado (3)", ok && f.credits == 3);
            f.credits = 3; f.queue.Clear();
            ok = f.TfCreaYGasta(() => { f.queue.Add(nueva); f.credits--; return true; }, () => true, "prueba 28");
            si("28: lo normal: entra y los creditos no cambian (se creo uno y se gasto uno)", ok && f.credits == 3);
            f.credits = 3; f.queue.Clear();
            ok = f.TfCreaYGasta(() => false, () => false, "prueba 28");
            si("28: no entra (ya va seguida): el credito creado se quita (3)", !ok && f.credits == 3);

            // ---------------- telefono-2: las busquedas de un telefono no borran los resultados que otro tiene en pantalla
            typeof(Form1).GetField("tfRes", Priv).SetValue(f, new Dictionary<string, TfResultado>(StringComparer.Ordinal));
            typeof(Form1).GetField("tfVueltas", Priv).SetValue(f, new Dictionary<string, long>(StringComparer.Ordinal));
            long ms = 1000000; int nTok = 0;
            Func<string, int, List<string>> busca = (tel, cuantos) =>
            {
                ms += 50; long vez = f.TfPodaRes(tel, ms); List<string> ids = new List<string>();
                for (int i = 0; i < cuantos; i++) { string id = "t" + (nTok++); f.tfRes[id] = new TfResultado { Dato = id, Hasta = ms + 600000, Tel = tel, Vez = vez }; ids.Add(id); }
                return ids;
            };
            List<string> delDueno = busca("Dueno", 8);
            List<string> ultima = null, penultima = null;
            for (int i = 0; i < 60; i++) { penultima = ultima; ultima = busca("Encargado", 30); }   // (1 800 resultados del otro telefono: antes, al pasar de 400 se borraba todo)
            si("telefono-2: tras 60 busquedas del otro telefono (1 800 resultados), los 8 que el dueno tiene en pantalla siguen", delDueno.TrueForAll(x => f.tfRes.ContainsKey(x)));
            si("telefono-2: del otro telefono quedan sus dos ultimas busquedas (" + f.tfRes.Count + " en total, tope " + TfResTope + ")", ultima.TrueForAll(x => f.tfRes.ContainsKey(x)) && penultima.TrueForAll(x => f.tfRes.ContainsKey(x)) && f.tfRes.Count == 8 + 60 && f.tfRes.Count <= TfResTope);
            List<string> d2 = busca("Dueno", 8), d3 = busca("Dueno", 8);
            si("telefono-2: con un solo telefono se guardan sus dos ultimas busquedas y la de antes se va", !delDueno.Exists(x => f.tfRes.ContainsKey(x)) && d2.TrueForAll(x => f.tfRes.ContainsKey(x)) && d3.TrueForAll(x => f.tfRes.ContainsKey(x)));
            for (int i = 0; i < 20; i++) busca("Tel " + i, 30);
            si("telefono-2: con muchos telefonos el total no pasa del tope y cada uno conserva lo suyo (" + f.tfRes.Count + ")", f.tfRes.Count <= TfResTope && f.tfRes.Count >= TfResDeja && d3.TrueForAll(x => f.tfRes.ContainsKey(x)));
            ms += 700000; busca("Otro", 1);
            si("telefono-2: lo vencido (10 min) se quita", f.tfRes.Count == 1);

            // ---------------- abrir discos y artistas (C59PonCancion) y la busqueda de esconder tampoco vacian todo
            f.tfRes.Clear();
            // (cel-3) un disco abierto en el celular: las busquedas de despues de ese mismo telefono no le quitan sus canciones; lo de una busqueda vieja si se va
            List<string> vieja = busca("Dueno", 1);
            System.Text.StringBuilder disco = new System.Text.StringBuilder(); List<C59Cancion> del = new List<C59Cancion>(), suelta = new List<C59Cancion>();
            for (int i = 0; i < 12; i++) del.Add(new C59Cancion { Spotify = new RocolaOsSpotifyPista { Uri = "spotify:track:disco" + i, Titulo = "Prueba", Artista = "Prueba", Disco = "Prueba" } });
            suelta.Add(del[3]);
            f.C59PonCanciones(disco, del, "Dueno", true);
            HashSet<string> suyas = new HashSet<string>(StringComparer.Ordinal); foreach (string k in f.tfRes.Keys) if (!vieja.Contains(k)) suyas.Add(k);
            for (int i = 0; i < 8; i++) { busca("Dueno", 3); f.C59PonCanciones(disco, suelta, "Dueno"); }   // (la lista de atras sigue preguntando, y una de ellas tambien sale ahi)
            int siguen = 0; foreach (string k in suyas) if (f.tfRes.ContainsKey(k)) siguen++;
            si("celular59: tras 8 busquedas mas del mismo telefono, las 12 del disco abierto siguen valiendo (" + siguen + ") y lo de la busqueda vieja se fue", suyas.Count == 12 && siguen == 12 && !f.tfRes.ContainsKey(vieja[0]));
            f.tfRes.Clear();
            List<string> deA = busca("Dueno", 1);
            C59Cancion cs1 = new C59Cancion { Spotify = new RocolaOsSpotifyPista { Uri = "spotify:track:abc", Titulo = "Prueba", Artista = "Prueba", Disco = "Prueba" } };
            System.Text.StringBuilder abre = new System.Text.StringBuilder();
            for (int i = 0; i < 1200; i++) { cs1.Spotify = new RocolaOsSpotifyPista { Uri = "spotify:track:abc" + i, Titulo = "Prueba", Artista = "Prueba", Disco = "Prueba" }; f.C59PonCanciones(abre, new[] { cs1 }, "Encargado"); }
            string misma = abre.ToString(); abre.Clear(); f.C59PonCanciones(abre, new[] { cs1 }, "Encargado");
            si("celular59: la misma cancion, preguntada otra vez, lleva la misma ref", misma.EndsWith(abre.ToString(), StringComparison.Ordinal));
            { TfResultado ult = null; foreach (TfResultado v in f.tfRes.Values) if (ult == null || v.Hasta > ult.Hasta) ult = v; si("celular59: la ref de una lista abierta vale toda la noche (antes 10 minutos), y la de otro telefono es otra", ult.Hasta - Environment.TickCount64 > 11L * 3600000 && C59Ref("Dueno", "x") != C59Ref("Encargado", "x") && C59Ref("Dueno", "x") == C59Ref("Dueno", "x")); }
            si("telefono-2: 1 200 canciones abiertas por el otro telefono (antes, al pasar de 800 se vaciaba todo): la del dueno sigue (" + f.tfRes.Count + " en total)", f.tfRes.ContainsKey(deA[0]) && f.tfRes.Count <= TfResTope * 2 + 1 && f.tfRes.Count >= TfResDeja);
            List<C59Cancion> muchas = new List<C59Cancion>(); for (int i = 0; i < 900; i++) muchas.Add(new C59Cancion { Spotify = new RocolaOsSpotifyPista { Uri = "spotify:track:gr" + i, Titulo = "Prueba", Artista = "Prueba", Disco = "Prueba" } });
            f.C59PonCanciones(abre, muchas, "Encargado", true); int valen = 0; foreach (C59Cancion x in muchas) if (f.tfRes.ContainsKey(C59Ref("Encargado", x.Spotify.Uri))) valen++;
            si("un disco de 900 canciones: valen las 900 (" + valen + "; antes se quitaba a si mismo las primeras) y la del dueno sigue", valen == 900 && f.tfRes.ContainsKey(deA[0]));
            typeof(Form1).GetField("duenoHallados", Priv).SetValue(f, new Dictionary<string, DuenoHallado>(StringComparer.Ordinal));
            f.duenoHallados["a"] = new DuenoHallado { Dato = "a", Hasta = ms + 600000, Tel = "Dueno" };
            for (int i = 0; i < 500; i++) f.duenoHallados["b" + i] = new DuenoHallado { Dato = i, Hasta = Environment.TickCount64 + 600000 + i, Tel = "Segundo" };
            f.duenoHallados["a"].Hasta = Environment.TickCount64 + 500000;   // (la mas vieja de todas)
            f.RocolaOsDuenoBusca("Segundo", "");
            si("telefono-2: 500 hallazgos de esconder de otro telefono: el del dueno sigue y quedan 300 (" + f.duenoHallados.Count + ")", f.duenoHallados.ContainsKey("a") && f.duenoHallados.Count == 300 && f.duenoHallados.ContainsKey("b499"));

            // ---------------- las listas de discos y de artistas de Spotify tampoco se vacian enteras
            typeof(Form1).GetField("c59SpDiscos", Priv).SetValue(f, new Dictionary<string, C59Sp<RocolaOsSpotifyCatalogoDisco>>(StringComparer.Ordinal));
            typeof(Form1).GetField("c59SpArtistas", Priv).SetValue(f, new Dictionary<string, C59Sp<RocolaOsSpotifyCatalogoArtista>>(StringComparer.Ordinal));
            System.Text.StringBuilder sp = new System.Text.StringBuilder();
            f.C59PonDiscoSp(sp, new RocolaOsSpotifyCatalogoDisco { Id = "mio" }, "Dueno");
            for (int i = 0; i < 1000; i++) f.C59PonDiscoSp(sp, new RocolaOsSpotifyCatalogoDisco { Id = "d" + i }, "Encargado");
            si("telefono-2: 1 000 discos de Spotify de otro telefono: el del dueno sigue, el ultimo tambien y no pasan del tope (" + f.c59SpDiscos.Count + ")", f.c59SpDiscos.ContainsKey("mio") && f.c59SpDiscos.ContainsKey("d999") && f.c59SpDiscos.Count >= C59SpDeja && f.c59SpDiscos.Count <= C59SpTope);
            for (int i = 0; i < 1000; i++) f.C59SpGuarda(f.c59SpArtistas, "a" + i, new RocolaOsSpotifyCatalogoArtista { Id = "a" + i }, "Dueno");
            bool recientes = true; for (int i = 850; i < 1000; i++) recientes &= f.c59SpArtistas.ContainsKey("a" + i);
            si("telefono-2: artistas de Spotify: se van los mas viejos, quedan los 150 ultimos como minimo (" + f.c59SpArtistas.Count + ")", recientes && !f.c59SpArtistas.ContainsKey("a0") && f.c59SpArtistas.Count <= C59SpTope);
        }
    }
}
