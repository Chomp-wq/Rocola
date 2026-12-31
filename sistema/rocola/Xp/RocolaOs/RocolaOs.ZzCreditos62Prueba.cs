// LA ORDEN DE PRUEBA DE LOS DOS CREDITOS DE RocolaOs.Creditos62.cs (sin pantalla ni tarjeta; MP3 de mentira hechos aqui mismo):
//   ROCOLA_OS=1 ROCOLA_DATOS=CARPETA ROCOLA_RUN=CARPETA2 ROCOLA_PANTALLA=fuera:64x64 rocola-xp --prueba-creditos62
// Una Form1 sin construir (como RocolaOs.ZzTelefono59Prueba.cs). Usa solo lo que ya habia antes del arreglo: sin el, sale MAL.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsCreditos62Prueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-creditos62", a => Form1.RocolaOsPruebaCreditos62()); }
    }

    public partial class Form1
    {
        internal static int RocolaOsPruebaCreditos62()
        {
            int bien = 0, mal = 0;
            Action<string, bool> si = (que, ok) => { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; };
            si("Rocola OS encendido (hay que correr con ROCOLA_OS=1)", RocolaOs.Activo);
            si("ROCOLA_DATOS puesto (carpeta de prueba, no la de verdad)", !CarpetaDatos.StartsWith("/rocola", StringComparison.Ordinal));
            if (mal > 0) { Console.WriteLine(bien + " bien y " + mal + " mal"); return 1; }
            string carpeta = Path.Combine(Path.GetTempPath(), "rocola-cr62-" + Environment.ProcessId);
            Directory.CreateDirectory(carpeta);
            object casaAntes = RocolaOsCasaReg.Item;
            try
            {
                RocolaOsDiarioNoche.CarpetaPrueba = carpeta;
                const BindingFlags Priv = BindingFlags.NonPublic | BindingFlags.Instance;
                Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
                typeof(Form1).GetField("queue", Priv).SetValue(f, new List<PlayItem>());
                typeof(Form1).GetField("danadas", Priv).SetValue(f, new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase));
                Dictionary<string, float> duran = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
                typeof(Form1).GetField("durCache", Priv).SetValue(f, duran);
                typeof(Form1).GetField("durFast", Priv).SetValue(f, new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase));

                // cuadros MPEG1 capa III de 128 kbps y 44,1 kHz en silencio (417 bytes, 26 ms): 2 cuadros = 0,05 s (~1 KB); 115 = 3 s; 40 = 1,04 s
                Func<string, int, PlayItem> mp3 = (nombre, cuadros) =>
                {
                    byte[] b = new byte[417 * cuadros];
                    for (int i = 0; i < cuadros; i++) { b[417 * i] = 0xFF; b[417 * i + 1] = 0xFB; b[417 * i + 2] = 0x90; b[417 * i + 3] = 0x00; }
                    string ruta = Path.Combine(carpeta, nombre + ".mp3"); File.WriteAllBytes(ruta, b);
                    return TfCancion(ruta);
                };
                // suena entera y acaba sola (lo que hacen g1950 y g1951 antes de pasar a la siguiente); devuelve los creditos que volvieron
                Func<PlayItem, int> acaba = it =>
                {
                    using (IAudioSource s = new FileAudioSource(it.Song.Path))
                    {
                        float[] buf = new float[4096]; while (s.Read(buf, 0, buf.Length) > 0) { }
                        f.nowPlaying = it; f.reader = s; f.credits = 0;
                        f.RocolaOsC59Acabo();
                        f.reader = null; f.nowPlaying = null;
                        return f.credits;
                    }
                };

                Func<PlayItem> sinNada = () => mp3("saltar", 2);

                PlayItem cortada = mp3("cortada", 2);
                si("una pagada de 1 KB que acaba sola: vuelve su credito", acaba(cortada) == 1);
                si("... y queda como danada (no se vuelve a cobrar)", f.EstaDanada(cortada.Song.Path));
                PlayItem mudo = mp3("final-mudo", 115);
                using (IAudioSource s = new FuenteSinSilencios(new FileAudioSource(mudo.Song.Path), new PlanSilencios { Fin = 44100 / 2 }))
                {
                    float[] buf = new float[4096]; while (s.Read(buf, 0, buf.Length) > 0) { }
                    f.nowPlaying = mudo; f.reader = s; f.credits = 0;
                    f.RocolaOsC59Acabo();
                    f.reader = null; f.nowPlaying = null;
                    si("con el final mudo saltado y casi sin sonar: vuelve el credito pero no queda como danada", f.credits == 1 && !f.EstaDanada(mudo.Song.Path));
                }
                PlayItem intro = mp3("intro", 115);
                si("una intro de verdad de 3 s que suena entera se cobra", acaba(intro) == 0 && !f.EstaDanada(intro.Song.Path));
                PlayItem deTel = mp3("telefono", 2); f.TfDe(deTel, true).Tel = true;
                PlayItem noDev = mp3("infinito", 2); f.TfDe(noDev, true).NoDevuelve = true;
                PlayItem casa = mp3("casa", 2); RocolaOsCasaReg.Item = casa;
                si("la de la casa cortada no devuelve", acaba(casa) == 0);
                RocolaOsCasaReg.Item = casaAntes;
                si("la del telefono y la del infinito (no devuelven) cortadas no devuelven", acaba(deTel) == 0 && acaba(noDev) == 0);

                // ---------------- (la 65) SALTAR dos veces seguidas en la ultima: los creditos siguen
                {
                    ((List<PlayItem>)typeof(Form1).GetField("queue", Priv).GetValue(f)).Clear();
                    f.nowPlaying = sinNada(); f.RocolaOsSalVacia(); f.nowPlaying = null;   // (como g1530: se queda sin nada)
                    foreach (int ms in new int[] { 0, 1000, 1900 })
                    {
                        f.rocolaOsSalVaciaMs = Environment.TickCount64 - ms; f.credits = 48;
                        try { f.SkipSong(); } catch { }
                        si("SALTAR a los " + ms + " ms de quedarse sin nada: los 48 creditos siguen", f.credits == 48);
                    }
                    // (barrido 70) mientras carga (lo guardado aun no vuelve) no esta vacia: las monedas recien echadas no se borran
                    f.stateRestored = false; f.rocolaOsSalVaciaMs = 0; f.credits = 8;
                    try { f.SkipSong(); } catch { }
                    si("SALTAR mientras carga: las 2 monedas recien echadas siguen (8 creditos)", f.credits == 8);
                    f.stateRestored = true;
                    f.rocolaOsSalVaciaMs = Environment.TickCount64 - 2200; f.credits = 48;
                    try { f.SkipSong(); } catch { }
                    si("a los 2,2 s SALTAR borra como siempre (cerrar el negocio)", f.credits == 0);
                    f.rocolaOsSalVaciaMs = 0; f.credits = 48;
                    try { f.SkipSong(); } catch { }
                    si("recien abierta, sin haber sonado nada: borra como siempre", f.credits == 0);
                }

                // ---------------- «Repetir» no repite la que casi no sono
                bool repite = RocolaOs.Encendida("celular_nuevo");
                Func<PlayItem, int, int> repetida = (it, modo) =>
                {
                    List<PlayItem> fila = (List<PlayItem>)typeof(Form1).GetField("queue", Priv).GetValue(f);
                    fila.Clear(); f.c59ModosLeidos = true; f.c59Repetir = modo; f.TfDe(it, true).Tel = true;
                    acaba(it);
                    int n = fila.Count; fila.Clear(); f.c59Repetir = 0;
                    return n;
                };
                if (repite)
                {
                    PlayItem rota = mp3("repite-cortada", 2), sana = mp3("repite-sana", 115);
                    si("repetir: una entera de telefono vuelve a la fila", repetida(sana, 1) == 1 && repetida(sana, 2) == 1);
                    si("repetir: una cortada que casi no sono no vuelve (se repetia sin fin, callada)", repetida(rota, 1) == 0 && repetida(rota, 2) == 0);
                    // ---------------- (la 65) «la que suena» tambien repite la del infinito y la de la casa
                    List<PlayItem> cola = (List<PlayItem>)typeof(Form1).GetField("queue", Priv).GetValue(f);
                    // suena `it` tres veces seguidas; devuelve la ultima copia (null: no volvio) y cuantas veces volvio
                    Func<PlayItem, int, Tuple<PlayItem, int>> tres = (it, modo) =>
                    {
                        f.c59ModosLeidos = true; f.c59Repetir = modo; PlayItem va = it; int veces = 0;
                        for (int k = 0; k < 3; k++)
                        {
                            cola.Clear(); if (acaba(va) != 0 || cola.Count != 1) break;
                            veces++; va = cola[0];
                        }
                        cola.Clear();
                        return Tuple.Create(veces > 0 ? va : null, veces);
                    };
                    PlayItem inf = mp3("repite-inf", 115); f.TfDe(inf, true).NoDevuelve = true; rocolaOsInfMarcas.AddOrUpdate(inf, new InfPieza());
                    var r = tres(inf, 2);
                    si("repetir: una del infinito vuelve tres veces seguidas y sigue siendo del infinito (ni de telefono ni pagada)",
                        r.Item2 == 3 && !ReferenceEquals(r.Item1, inf) && RocolaOsInfEs(r.Item1) && f.TfDe(r.Item1, false).NoDevuelve && !f.TfDe(r.Item1, false).Tel && !f.C59Pagada(r.Item1));
                    f.c59Repetir = 2; f.nowPlaying = inf;
                    si("... no arma la que sigue, el infinito espera y la rocola no queda callada para lo de antes", f.RocolaOsC59NoArma() && f.RocolaOsC59Repitiendo() && f.RocolaOsEstadoNoCalla());
                    cola.Add(cortada);
                    si("... con una pagada esperando ya no se repite", !f.RocolaOsC59NoArma() && !f.RocolaOsC59Repitiendo());
                    cola.Clear(); f.nowPlaying = null;
                    si("repetir la lista: la del infinito no vuelve", tres(inf, 1).Item2 == 0);
                    PlayItem deCasa = mp3("repite-casa", 115); RocolaOsCasaReg.Item = deCasa;
                    si("repetir: con la musica desde la app apagada, la de la casa no se repite", tres(deCasa, 2).Item2 == 0);
                    RocolaOsMusicaCasa.Enciende("prueba");
                    r = tres(deCasa, 2);
                    si("repetir: la de la casa vuelve y sigue siendo de la casa (sin credito)", r.Item2 == 3 && RocolaOsCasaReg.Es(r.Item1) && !f.C59Pagada(r.Item1) && f.TfDe(r.Item1, false).NoDevuelve);
                    RocolaOsMusicaCasa.Apaga("prueba"); RocolaOsCasaReg.Item = casaAntes;
                    si("repetir: la de un cliente no se repite", tres(mp3("repite-cliente", 115), 2).Item2 == 0);
                    f.c59Repetir = 0;
                }

                // ---------------- «Saltar» desde el telefono mientras el archivo se abre (sin lector)
                PlayItem abre = mp3("abre", 115), otra = mp3("otra", 115);
                f.nowPlaying = abre;
                si("saltar una pagada que aun se esta abriendo: se devuelve", f.TfSaltaDevuelve(abre, null));
                si("... no la que no es la que suena", !f.TfSaltaDevuelve(otra, null));
                // esperando a la tarjeta o retomando: la regla de la mitad (dura 3 s)
                Func<double, bool> espera = d => { f.reintentoCancion = abre.Song; f.reintentoDesde = d; bool r = f.TfSaltaDevuelve(abre, null); f.reintentoCancion = null; f.reintentoDesde = 0; return r; };
                Func<double, bool> retoma = d => { f.reanudarEn = d; bool r = f.TfSaltaDevuelve(abre, null); f.reanudarEn = 0; return r; };
                si("espera a la tarjeta sin haber sonado nada: se devuelve", espera(0));
                si("sin saber cuanto dura y ya habia sonado: no", !espera(1) && !retoma(1));
                duran[abre.Song.Path] = 3f;
                si("espera o se retoma antes de su mitad: se devuelve", espera(1) && retoma(1));
                si("... despues de su mitad: no", !espera(2) && !retoma(2));
                f.reanudarEn = 2; f.CancelaReintentoSalida();
                si("al saltar la que se retomaba, la siguiente empieza desde el principio", f.reanudarEn == 0);
                PlayItem sp = TfCancion("spotify:track:abcDEF123"); f.nowPlaying = sp;
                si("una de Spotify pagada que aun se abre: se devuelve", f.TfSaltaDevuelve(sp, null));
                RocolaOsSpotify.Pistas[sp.Song.Path] = new RocolaOsSpotifyPista { DuracionMs = 200000 };
                Func<double, bool> esperaSp = d => { f.reintentoCancion = sp.Song; f.reintentoDesde = d; bool r = f.TfSaltaDevuelve(sp, null); f.reintentoCancion = null; f.reintentoDesde = 0; return r; };
                si("una de Spotify que espera a la tarjeta: antes de su mitad se devuelve, despues no", esperaSp(20) && !esperaSp(120));
                f.RocolaOsSpotifyYaDevuelta("spotify:track:otra");
                si("(la 70) la de Spotify que suena se guarda en el estado mientras su credito no ha vuelto", f.RocolaOsCasaSeGuarda(sp));
                si("... la devolucion de otra cancion no le quita la suya", esperaSp(20));
                f.RocolaOsSpotifyYaDevuelta(sp.Song.Path);
                si("... y si su fuente ya devolvio el credito, saltar no lo devuelve otra vez", !esperaSp(20) && !esperaSp(0));
                si("(la 70) ... ni se guarda como «sonando» (un apagon ahi la tocaba otra vez, gratis)", !f.RocolaOsCasaSeGuarda(sp) && f.RocolaOsCasaSeGuarda(abre));
                f.nowPlaying = abre; bool otra70 = f.RocolaOsCasaSeGuarda(abre); f.nowPlaying = sp;
                si("(la 70) ... y en cuanto suena otra, la marca se quita", otra70 && f.RocolaOsCasaSeGuarda(sp));
                {   // (la 70) la misma pagada dos veces seguidas: la devolucion de la primera llega cuando la segunda ya suena bien (su lector vive)
                    IAudioSource lectorAntes = f.reader; f.rocolaOsSpDevueltaYa = null;
                    f.reader = (IAudioSource)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(RocolaOsFuenteSpotify));
                    f.RocolaOsSpotifyYaDevuelta(sp.Song.Path); bool sigue = f.RocolaOsCasaSeGuarda(sp); f.reader = lectorAntes;
                    f.RocolaOsSpotifyYaDevuelta(sp.Song.Path); bool sinLector = f.RocolaOsCasaSeGuarda(sp); f.rocolaOsSpDevueltaYa = null; f.rocolaOsDevueltaDe = null;
                    si("(la 70) ... la misma otra vez, sonando bien: esa si se guarda", sigue && !sinLector);
                }
                RocolaOsSpotifyPista quita; RocolaOsSpotify.Pistas.TryRemove(sp.Song.Path, out quita);
                f.nowPlaying = deTel; bool t1 = f.TfSaltaDevuelve(deTel, null);
                f.nowPlaying = noDev; bool t2 = f.TfSaltaDevuelve(noDev, null);
                si("la del telefono y la que no devuelve, abriendose: no", !t1 && !t2);
                f.nowPlaying = abre; f.credits = 0;
                f.RefundCredit();   // lo que hace XP cuando el archivo falla (AudioStartFailed), antes de pasar a la siguiente
                si("si el archivo ya fallo (su credito ya volvio), saltar no devuelve otra vez", f.credits == 1 && !f.TfSaltaDevuelve(abre, null));
            }
            catch (Exception ex) { si("sin excepciones: " + ex, false); }
            finally { RocolaOsCasaReg.Item = casaAntes; RocolaOsDiarioNoche.CarpetaPrueba = null; try { Directory.Delete(carpeta, true); } catch { } }
            Console.WriteLine(bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }
}
