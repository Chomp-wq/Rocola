// SPOTIFY EN LA ROCOLA (fase 11, grupo spotify-xp): UN DOBLE DEL CATALOGO, SOLO PARA LAS PRUEBAS (Pruebas/RocolaOs/spotify-xp/). No hace
// nada en la rocola: es una funcion de Rocola OS de mentira, «spotify-prueba», que solo va con ROCOLA_OS=lista que la nombre (SoloEnLaLista:
// con «1» nunca, diga lo que diga rocola_os.txt). En su latido (hilo de la pantalla) lee $ROCOLA_RUN/rocola-xp/spotify/prueba-pide, un
// renglon por pedido, y lo hace con I6 como lo haria el catalogo:
//   pide URI|TITULO|ARTISTA|DISCO|MS[|PORTADA_URL[|DISCO_URI]]    RocolaOsSpotifyPide (como PONER en un disco)
//   busca URI|TITULO|ARTISTA|DISCO|MS[|PORTADA_URL[|DISCO_URI[|EXPLICITA]]]   RocolaOsSpotifyPide(p, true) (como desde el buscador; EXPLICITA: 1, 0 o -1, S2)
//   portada URI|TITULO|ARTISTA|DISCO|MS|PORTADA_URL[|DISCO_URI]   RocolaOsSpotifyPortada (como el catalogo al ensenarla)
//   noche-probar                                                   el boton «Probar» del modo noche de XP (Ctrl+F3 -> Sonido: PruebaNoche),
//                                                                  para comparar con una de XP que una de Spotify baja igual (la junta)
// y apunta lo que paso en prueba-pide.log (con RocolaOsSpotifyListo y los creditos de XP antes y despues; y, al final, «t=» los ms de Unix en
// que se atendio: rapido-spotify mide desde ahi hasta que se oye).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraSpotifyPrueba()
        {
            RocolaOsOrdenes.Si("--prueba-spotify-nucleo", RocolaOsSpotify.PruebaNucleo);
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = "spotify-prueba",
                Que = "el doble del catalogo de Spotify, solo para las pruebas (ROCOLA_OS=...,spotify-prueba)",
                DeFabrica = false,
                SoloEnLaLista = true,
                Latido = f => f.RocolaOsLatidoSpotifyPrueba(),
            });
        }
        // (la 59, punto 10) para --prueba-spotify-nucleo: la cuenta de lo que dura una de Spotify (la fuente es privada de Form1)
        internal static double RocolaOsSpotifyDuraSegPrueba(int durMs, long silencioAntes, long recortados, int hz) { return RocolaOsFuenteSpotify.DuraSeg(durMs, silencioAntes, recortados, hz); }
        private void RocolaOsLatidoSpotifyPrueba()
        {
            string ruta = RocolaOsSpotify.RunSpotify("prueba-pide");
            if (!File.Exists(ruta)) return;
            string[] ls;
            try { ls = File.ReadAllLines(ruta); File.Delete(ruta); } catch { return; }
            StringBuilder log = new StringBuilder();
            foreach (string l0 in ls)
            {
                string l = l0.Trim();
                if (l.Length == 0) continue;
                if (l == "noche-probar")
                {
                    PruebaNoche();
                    log.Append("noche-probar ").Append(SegundosPruebaNoche.ToString(CultureInfo.InvariantCulture)).Append(" s\n");
                    continue;
                }
                int sp = l.IndexOf(' ');
                string que = sp > 0 ? l.Substring(0, sp) : l, resto = sp > 0 ? l.Substring(sp + 1) : "";
                string[] c = resto.Split('|');
                if ((que != "pide" && que != "busca" && que != "portada") || c.Length < 5) { log.Append("no entiendo: ").Append(l).Append('\n'); continue; }
                int ms; int.TryParse(c[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out ms);
                RocolaOsSpotifyPista p = new RocolaOsSpotifyPista { Uri = c[0], Titulo = c[1], Artista = c[2], Disco = c[3], DuracionMs = ms, PortadaUrl = c.Length > 5 && c[5].Length > 0 ? c[5] : null, DiscoUri = c.Length > 6 ? c[6] : null };
                int ex; if (c.Length > 7 && int.TryParse(c[7], NumberStyles.Integer, CultureInfo.InvariantCulture, out ex)) p.Explicita = ex;   // (2-12-2026, S2) el 8.o campo, opcional: 1 explicita, 0 no, -1 no se sabe
                if (que == "portada")
                {
                    string r = RocolaOsSpotifyPortada(p);
                    log.Append("portada ").Append(p.Uri).Append(' ').Append(r ?? "(pedida)").Append('\n');
                    continue;
                }
                int antes = credits;
                bool listo = RocolaOsSpotifyListo;
                bool entro = RocolaOsSpotifyPide(p, que == "busca");
                log.Append(que).Append(' ').Append(p.Uri).Append(" listo=").Append(listo ? 1 : 0).Append(" entro=").Append(entro ? 1 : 0)
                   .Append(" creditos ").Append(antes.ToString(CultureInfo.InvariantCulture)).Append("->").Append(credits.ToString(CultureInfo.InvariantCulture))
                   .Append(" cola=").Append(queue.Count.ToString(CultureInfo.InvariantCulture))
                   .Append(" t=").Append(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture)).Append('\n');   // (rapido-spotify: cuando se atendio, para medir del pedido al sonido)
            }
            try { File.AppendAllText(ruta + ".log", log.ToString()); } catch { }
        }
    }

    // (2-12-2026, revision de Spotify: N2, N4, N5, N6) LA ORDEN --prueba-spotify-nucleo: cuentas del nucleo sin rocola ni Soloist (la pantalla no existe:
    // RocolaOs.Encarga da false). Lo que necesita un Soloist (el rebote, el play rechazado, el congelado) lo prueban las escenas de
    // Pruebas/RocolaOs/spotify-xp/prueba.sh.
    internal static partial class RocolaOsSpotify
    {
        internal static int PruebaNucleo(string[] args)
        {
            int mal = 0;
            Action<bool, string> ok = (c, que) => { Console.WriteLine((c ? "BIEN  " : "MAL   ") + que); if (!c) mal++; };
            // N2: Acabada es terminal: Corta (Suena -> Mandada) no la pisa; con Suena si pasa a Mandada
            RocolaOsSpotifyPeticion a = new RocolaOsSpotifyPeticion("spotify:track:f440d030aa", "Prueba", 100000);
            Volatile.Write(ref a.Fase, RocolaOsSpotifyPeticion.Acabada);
            Volatile.Write(ref a.PosicionMs, 20000);
            Corta(a, RocolaOsSpotifyPeticion.WsCaido, Environment.TickCount64);
            ok(Volatile.Read(ref a.Fase) == RocolaOsSpotifyPeticion.Acabada && !a.Continuada, "N2: una pedida Acabada no la pisa Corta (sigue Acabada y no queda «continuada»)");
            RocolaOsSpotifyPeticion b = new RocolaOsSpotifyPeticion("spotify:track:f440d030bb", "Prueba", 100000);
            Volatile.Write(ref b.Fase, RocolaOsSpotifyPeticion.Suena);
            Volatile.Write(ref b.PosicionMs, 20000);
            Corta(b, RocolaOsSpotifyPeticion.WsCaido, Environment.TickCount64);
            ok(Volatile.Read(ref b.Fase) == RocolaOsSpotifyPeticion.Mandada && b.Continuada && b.ContinuaMotivo == RocolaOsSpotifyPeticion.WsCaido, "N2: una que Suena con 20 s sonados pasa a Mandada y se intenta seguir");
            // N2: la carrera de verdad: dos hilos, uno escribe Acabada (la fuente) y otro hace la transicion del hilo de Spotify
            int zombis = 0;
            for (int i = 0; i < 20000; i++)
            {
                RocolaOsSpotifyPeticion c = new RocolaOsSpotifyPeticion("spotify:track:f440d030cc", "Prueba", 100000);
                Volatile.Write(ref c.Fase, RocolaOsSpotifyPeticion.Mandada);
                using (System.Threading.ManualResetEventSlim sale = new System.Threading.ManualResetEventSlim(false))
                {
                    Thread t = new Thread(() => { sale.Wait(); Volatile.Write(ref c.Fase, RocolaOsSpotifyPeticion.Acabada); });
                    t.Start(); sale.Set();
                    Interlocked.CompareExchange(ref c.Fase, RocolaOsSpotifyPeticion.Suena, RocolaOsSpotifyPeticion.Mandada);   // (lo que ahora hace Evalua)
                    t.Join();
                }
                if (Volatile.Read(ref c.Fase) != RocolaOsSpotifyPeticion.Acabada) zombis++;
            }
            ok(zombis == 0, "N2: en 20 000 carreras Mandada->Suena contra Acabada, ninguna pedida zombi (" + zombis + ")");
            // N5: el credito que el encargo no pudo devolver (sin ventana) queda pendiente, una sola vez, y se toma una sola vez
            Volatile.Write(ref devolucionesPendientes, 0);
            RocolaOsSpotifyPeticion d = new RocolaOsSpotifyPeticion("spotify:track:f440d030dd", "Prueba", 100000) { Devolver = true, FinMotivo = RocolaOsSpotifyPeticion.NoEmpezo };
            Volatile.Write(ref d.Fase, RocolaOsSpotifyPeticion.Acabada);
            Remata(d); Remata(d);
            ok(DevolucionesPendientes == 1, "N5: con la rocola sin ventana el credito devuelto queda pendiente, una sola vez aunque se remate dos veces (" + DevolucionesPendientes + ")");
            ok(TomaDevolucionesPendientes() == 1 && TomaDevolucionesPendientes() == 0 && DevolucionesPendientes == 0, "N5: quien los toma los toma una sola vez (la segunda toma da 0)");
            RocolaOsSpotifyPeticion e2 = new RocolaOsSpotifyPeticion("spotify:track:f440d030ee", "Prueba", 100000) { Devolver = false, FinMotivo = RocolaOsSpotifyPeticion.Termino };
            Volatile.Write(ref e2.Fase, RocolaOsSpotifyPeticion.Acabada);
            Remata(e2);
            ok(DevolucionesPendientes == 0, "N5: una que acabo bien no deja nada pendiente");
            // N6: la poda deja lo vivo y quita el resto; portadasPedidas se vacia pasado el tope
            Pistas.Clear();
            for (int i = 0; i < TopePistas + 500; i++) Pistas["spotify:track:p" + i.ToString(CultureInfo.InvariantCulture)] = new RocolaOsSpotifyPista { Uri = "spotify:track:p" + i.ToString(CultureInfo.InvariantCulture) };
            for (int i = 0; i < TopePistas + 10; i++) portadasPedidas["/run/x" + i.ToString(CultureInfo.InvariantCulture) + ".jpg"] = 0;
            HashSet<string> vivas = new HashSet<string>(StringComparer.Ordinal) { "spotify:track:p3", "spotify:track:p2400" };
            PodaEstaticos(vivas);
            ok(Pistas.Count == 2 && Pistas.ContainsKey("spotify:track:p3") && Pistas.ContainsKey("spotify:track:p2400"), "N6: pasado el tope Pistas se poda y solo quedan las de la cola y la que suena (" + Pistas.Count + ")");
            ok(portadasPedidas.Count == 0, "N6: portadasPedidas se vacia pasado el tope");
            for (int i = 0; i < 100; i++) Pistas["spotify:track:q" + i.ToString(CultureInfo.InvariantCulture)] = new RocolaOsSpotifyPista { Uri = "x" };
            PodaEstaticos(vivas);
            ok(Pistas.Count == 102, "N6: bajo el tope no se poda nada (" + Pistas.Count + ")");
            Pistas.Clear();
            mal += PruebaLa59(ok);
            Console.WriteLine(mal == 0 ? "TODO BIEN" : mal + " MAL");
            return mal == 0 ? 0 : 1;
        }

        // (la 59, ERRORES-59: puntos 7, 9, 10, 11 y 12) lo del nucleo de Spotify que se arreglo para la 59. Los MAL ya van contados por «ok» (devuelve 0)
        private static int PruebaLa59(Action<bool, string> ok)
        {
            string dir = Path.Combine(Path.GetTempPath(), "rocola-prueba-nucleo-" + Environment.ProcessId.ToString(CultureInfo.InvariantCulture));
            int encAntes = Volatile.Read(ref encendido);
            try
            {
                Directory.CreateDirectory(dir);
                Volatile.Write(ref encendido, 1);
                string l0; while (porApuntar.TryDequeue(out l0)) { }
                // PUNTO 12: lo que no se pudo escribir en la bitacora de Spotify va delante la siguiente vez (antes se perdia)
                string buena = Path.Combine(dir, "rocola_spotify.txt");
                RutaBitacoraPrueba = Path.Combine(dir, "no-existe", "rocola_spotify.txt");
                Apunta("COBRADA spotify:track:prueba59 (renglon uno)");
                VaciaBitacora();
                ok(pendienteBitacora != null && pendienteBitacora.Contains("renglon uno"), "12: con la escritura fallando, el renglon se queda pendiente (no se pierde)");
                RutaBitacoraPrueba = buena;
                Apunta("DEVUELTA spotify:track:prueba59 (renglon dos)");
                VaciaBitacora();
                string t = File.Exists(buena) ? File.ReadAllText(buena) : "";
                ok(t.IndexOf("renglon uno", StringComparison.Ordinal) >= 0 && t.IndexOf("renglon uno", StringComparison.Ordinal) < t.IndexOf("renglon dos", StringComparison.Ordinal) && pendienteBitacora == null,
                    "12: al volver a poderse, se escribe lo pendiente y despues lo nuevo, en su orden");
                RutaBitacoraPrueba = Path.Combine(dir, "no-existe", "rocola_spotify.txt");
                for (int i = 0; i < 400; i++) Apunta("relleno " + i.ToString(CultureInfo.InvariantCulture) + " " + new string('x', 1000));
                VaciaBitacora(); VaciaBitacora();
                ok(pendienteBitacora != null && pendienteBitacora.Length <= TopePendiente && pendienteBitacora.Contains("relleno 399") && !pendienteBitacora.Contains("relleno 0 ") && perdidoBitacora > 0,
                    "12: lo pendiente tiene tope (" + (pendienteBitacora ?? "").Length + " de " + TopePendiente + "): se tira lo mas viejo, por renglones");
                RutaBitacoraPrueba = buena;
                VaciaBitacora();
                t = File.ReadAllText(buena);
                ok(t.Contains("se perdieron") && t.Contains("relleno 399") && pendienteBitacora == null && perdidoBitacora == 0, "12: al escribir, un renglon dice cuanto se perdio");

                // PUNTO 11: el tope de 6 reinicios de Soloist al dia cuenta tambien los de antes de reabrir la rocola (del diario de Spotify)
                string rutaDiario = RocolaOsSpotifyDiario.RutaPrueba;
                try
                {
                    RocolaOsSpotifyDiario.Reinicia(); RocolaOsSpotifyDiario.RutaPrueba = Path.Combine(dir, "rocola_spotify_dias.txt");
                    RocolaOsSpotifyDiario.Carga();
                    for (int i = 0; i < SordoPorDia; i++) RocolaOsSpotifyDiario.Reinicio();
                    RocolaOsSpotifyDiario.Guarda();
                    RocolaOsSpotifyDiario.Reinicia();   // (como reabrir la rocola: la memoria vacia)
                    reiniciosHoy = 0; reiniciosDia = null;
                    ok(ReiniciosDeHoy() == 0 || DateTime.Now.Year < 2026, "11: sin leer el diario, la sesion no lleva ninguno (" + ReiniciosDeHoy() + ")");
                    RocolaOsSpotifyDiario.Carga();
                    ok(DateTime.Now.Year < 2026 || ReiniciosDeHoy() == SordoPorDia, "11: reabierta la rocola, los " + SordoPorDia + " de hoy siguen contando (" + ReiniciosDeHoy() + "): el tope se respeta");
                }
                finally { RocolaOsSpotifyDiario.Reinicia(); RocolaOsSpotifyDiario.RutaPrueba = rutaDiario; reiniciosHoy = 0; reiniciosDia = null; }

                // PUNTO 9: una pedida en sus ultimos 5 s acabo sola (lo que Soloist ponga es su autoplay); a media cancion, no
                RocolaOsSpotifyPeticion f = new RocolaOsSpotifyPeticion("spotify:track:f440d030ff", "Prueba", 200000);
                Volatile.Write(ref f.PosicionMs, 197500);
                ok(AcaboSola(f), "9: a 2,5 s del final, acabo sola (no es un NO PEDIDO)");
                Volatile.Write(ref f.PosicionMs, 120000);
                ok(!AcaboSola(f), "9: a media cancion, lo que entre si es un NO PEDIDO");
                Volatile.Write(ref f.PosicionMs, 0);
                ok(!AcaboSola(new RocolaOsSpotifyPeticion("spotify:track:f440d030fe", "Prueba", 0)), "9: sin duracion, no se supone nada");

                // PUNTO 10: lo que dura para XP suma la espera y no resta los ceros del arranque recortados (el final llega ese rato despues)
                double d1 = Form1.RocolaOsSpotifyDuraSegPrueba(200000, 22050, 52920, 44100);
                ok(Math.Abs(d1 - 200.5) < 1e-6, "10: 200 s de cancion, 0,5 s de espera y 1,2 s recortados: dura 200,5 s (" + d1.ToString("0.000", CultureInfo.InvariantCulture) + "; antes 199,3)");
                double d2 = Form1.RocolaOsSpotifyDuraSegPrueba(200000, 0, 0, 44100);
                ok(Math.Abs(d2 - 200.0) < 1e-6, "10: sin espera ni recorte, la duracion tal cual");

                // PUNTO 7: Soloist no dejo adelantar: el ancla vuelve al s 0 (antes de sonar y ya sonando), solo en los 5 s siguientes al seek
                long ahora = Environment.TickCount64;
                RocolaOsSpotifyPeticion g1 = new RocolaOsSpotifyPeticion("spotify:track:f440d030g1", "Prueba", 200000) { SeekMandadoMs = ahora - 300, AnclaPendienteMs = 122000 };
                Volatile.Write(ref g1.Fase, RocolaOsSpotifyPeticion.Mandada);
                RocolaOsSpotifyPeticion g2 = new RocolaOsSpotifyPeticion("spotify:track:f440d030g2", "Prueba", 200000) { SeekMandadoMs = ahora - 300 };
                Volatile.Write(ref g2.Fase, RocolaOsSpotifyPeticion.Suena); Volatile.Write(ref g2.AnclaPosMs, 122000);
                RocolaOsSpotifyPeticion g3 = new RocolaOsSpotifyPeticion("spotify:track:f440d030g3", "Prueba", 200000) { SeekMandadoMs = ahora - 6000, AnclaPendienteMs = 90000 };
                Volatile.Write(ref g3.Fase, RocolaOsSpotifyPeticion.Mandada);
                vivas.Add(g1); vivas.Add(g2); vivas.Add(g3);
                try { SeekRechazado("seek failed: seek_to_restricted", ahora); }
                finally { vivas.Remove(g1); vivas.Remove(g2); vivas.Remove(g3); }
                ok(g1.AnclaPendienteMs == 0 && g1.SeekMandadoMs == 0, "7: aun sin sonar, el ancla pendiente pasa del s 122 al s 0");
                ok(Volatile.Read(ref g2.AnclaPosMs) == 0 && Volatile.Read(ref g2.AnclaCorregida) == 1, "7: ya sonando, el ancla de la fuente pasa al s 0 y se le avisa (una correccion)");
                ok(g3.AnclaPendienteMs == 90000 && Volatile.Read(ref g3.AnclaCorregida) == 0, "7: un seek de hace mas de 5 s no se toca");
            }
            finally
            {
                RutaBitacoraPrueba = null; pendienteBitacora = null; perdidoBitacora = 0;
                string l1; while (porApuntar.TryDequeue(out l1)) { }
                Volatile.Write(ref encendido, encAntes);
                try { Directory.Delete(dir, true); } catch { }
            }
            return 0;
        }
    }
}
