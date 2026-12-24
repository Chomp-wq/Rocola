// EL INFINITO CUANDO SE CAE SPOTIFY: rocola-xp --prueba-infinito-caida [semillas] (con ROCOLA_INF_CATALOGO, como --prueba-infinito-noche). Noches de 8 h con
// las 5 pensadas y sus repuestos de verdad; Spotify se cae cada 10 a 18 canciones y vuelve 3 a 6 despues. Cuenta las que se repiten.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsZzInfinitoCaida
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-infinito-caida", Form1.RocolaOsInfCaida); }
    }

    public partial class Form1
    {
        // (una rocola sin abrir: solo las listas del infinito)
        private static void InfCaidaCampos(Form1 f)
        {
            Action<string, object> pon = (k, v) => typeof(Form1).GetField(k, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(f, v);
            pon("rocolaOsInfCerrojo", new object()); pon("rocolaOsInfPensadas", new List<InfEleccion>()); pon("rocolaOsInfVistos", new List<InfVisto>());
            pon("rocolaOsInfRechazados", new Dictionary<string, long>(StringComparer.Ordinal)); pon("rocolaOsInfNoEstan", new HashSet<string>(StringComparer.Ordinal)); pon("rocolaOsInfTachadas", new HashSet<string>(StringComparer.Ordinal)); pon("queue", new List<PlayItem>());
        }
        internal static int RocolaOsInfCaida(string[] args)
        {
            string cat = Environment.GetEnvironmentVariable("ROCOLA_INF_CATALOGO");
            if (string.IsNullOrEmpty(cat) || !File.Exists(cat)) { Console.WriteLine("MAL falta ROCOLA_INF_CATALOGO"); return 1; }
            int semillas = 3; if (args.Length > 0) int.TryParse(args[0], out semillas);
            byte[] datos;
            using (FileStream a = File.OpenRead(cat)) using (GZipStream z = new GZipStream(a, CompressionMode.Decompress)) using (MemoryStream m = new MemoryStream()) { z.CopyTo(m); datos = m.ToArray(); }
            string de; List<InfGusto> gustos = RocolaOsInfLeeGustos(null, out de);
            int puestas = 0, caidas = 0, repetidas = 0, seguidas = 0, sinNada = 0, trampas = 0, conRepe = 0, dichas = 0;
            HashSet<string> malos = new HashSet<string>(StringComparer.Ordinal); foreach (string t in InfNocheTrampas) malos.Add(RocolaOsInfArtKey(t));
            for (int s = 0; s < semillas; s++)
            {
                InfIndice ix = InfNocheIndice(datos, gustos, 100 + s);
                foreach (string[] est in InfNocheEstilos)
                {
                    Random rnd = new Random(1000 + s);
                    Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1)); InfCaidaCampos(f);
                    long ms = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - 8L * 3600000;   // (la noche acaba ahora: las 12 h se cuentan con el reloj)
                    long fin = ms + 8L * 3600000;
                    Action<InfPieza, bool> suena = delegate (InfPieza p, bool manual)
                    {
                        InfVisto v = RocolaOsInfVistoDe(p.Titulo, p.Artista, p.Ruta ?? p.Uri ?? "", ""); v.Ms = ms; v.Manual = manual; v.DeInf = !manual;
                        RocolaOsInfRecuerda(f.rocolaOsInfVistos, v); ms += InfNocheDuraMs;
                    };
                    for (int i = 1; i < est.Length; i++) { string[] c = est[i].Split('|'); suena(new InfPieza { Titulo = c[0], Artista = c[1] }, true); }
                    int faltan = 10 + rnd.Next(9), dura = 0; bool caido = false, sinSesion = false; int repeEsta = 0, vacias = 0;
                    while (ms < fin)
                    {
                        while (f.rocolaOsInfPensadas.Count < RocolaOsInfPensadasMax)   // (como RocolaOsInfPide y el hilo del cerebro)
                        {
                            List<InfVisto> vistos = new List<InfVisto>(f.rocolaOsInfVistos);
                            foreach (InfEleccion pe in f.rocolaOsInfPensadas) { InfPieza x = pe.Pieza; InfVisto v = RocolaOsInfVistoDe(x.Titulo, x.Artista, x.Ruta ?? x.Uri ?? "", ""); v.ArtKey = x.ArtKey; v.TitKey = x.TitKey; v.Clave = x.Clave; v.DeInf = true; v.Pensada = true; v.Ms = ms; vistos.Add(v); }
                            InfPedido ped = new InfPedido(); RocolaOsInfHistoria(ped, vistos, ms); ped.SpotifyOk = !caido; ped.Extra = f.rocolaOsInfPensadas.Count > 0;
                            InfEleccion e = RocolaOsInfElige(ix, ped, rnd, f.rocolaOsInfNoEstan);
                            if (e.Pieza == null) break;
                            if (e.Pieza.PorResolver) { e.Pieza.Uri = "spotify:track:b" + e.Pieza.Clave.GetHashCode().ToString("x"); e.Pieza.PorResolver = false; }
                            if (e.Pieza.Ruta == null) f.RocolaOsInfPonRepuesto(ix, ped, rnd, e);
                            f.rocolaOsInfPensadas.Add(e);
                        }
                        InfEleccion l = caido && !sinSesion ? f.RocolaOsInfTomaDeLaTuya() : f.RocolaOsInfTomaLista(null);
                        if (sinSesion && l != null && l.Pieza.Ruta == null) l = f.RocolaOsInfTomaRepuesto(l);   // (no se puede pedir a Spotify: RocolaOsInfPone dice que no)
                        if (l == null) { sinNada++; if (++vacias > 20) break; ms += 1000; continue; }
                        vacias = 0; InfPieza y = l.Pieza; puestas++;
                        f.rocolaOsInfRepuesto = l.Repuesto;
                        int donde = -1; for (int i = f.rocolaOsInfVistos.Count - 1; i >= 0; i--) if (f.rocolaOsInfVistos[i].Clave == y.Clave || (y.Ruta != null && f.rocolaOsInfVistos[i].Llave == y.Ruta)) { donde = f.rocolaOsInfVistos.Count - i; break; }
                        if (donde > 0)
                        {
                            repetidas++; repeEsta++; if (donde == 1) seguidas++;
                            if (dichas++ < 12) Console.WriteLine("  repetida (" + est[0] + "): «" + y.Titulo + "» de «" + y.Artista + "», ya sono hace " + donde + (caido ? "; sin Spotify" : ""));
                        }
                        if (malos.Contains(y.ArtKey)) trampas++;
                        suena(y, false);
                        // Spotify se cae y vuelve; la primera de Spotify despues de caerse no suena (12 s) y entra la de repuesto
                        if (!caido && --faltan <= 0 && y.Ruta == null) { caido = true; caidas++; sinSesion = rnd.Next(2) == 0; dura = 3 + rnd.Next(4); ms -= InfNocheDuraMs - 12000; }
                        else if (caido && --dura <= 0) { caido = sinSesion = false; faltan = 10 + rnd.Next(9); }
                    }
                    if (repeEsta > 0) conRepe++;
                }
            }
            // las 5 pensadas son todas de Spotify (poca musica tuya de ese estilo): ¿alguna de repuesto sale dos veces? Con la cuenta de antes (sin mirar las otras) y la de ahora
            int[] dobles = new int[2]; int grupos = 0, bandaDeAhora = 0;
            {
                InfIndice ix = InfNocheIndice(datos, gustos, 100);
                foreach (string[] est in InfNocheEstilos)
                    for (int g = 0; g < 10; g++, grupos++)
                        for (int modo = 0; modo < 2; modo++)
                        {
                            Random rnd = new Random(300 + g); long ms = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                            Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1)); InfCaidaCampos(f);
                            List<InfVisto> vistos = new List<InfVisto>();
                            for (int i = 1; i < est.Length; i++) { string[] c = est[i].Split('|'); InfVisto v = RocolaOsInfVistoDe(c[0], c[1], "", ""); v.Ms = ms - (est.Length - i) * InfNocheDuraMs; v.Manual = true; vistos.Add(v); }
                            HashSet<string> van = new HashSet<string>(StringComparer.Ordinal); bool doble = false;
                            for (int i = 0, vez = 0; i < RocolaOsInfPensadasMax && vez < 400; vez++)
                            {
                                InfPedido ped = new InfPedido(); RocolaOsInfHistoria(ped, vistos, ms); ped.SpotifyOk = true; ped.Extra = i > 0;
                                InfEleccion e = RocolaOsInfElige(ix, ped, rnd, f.rocolaOsInfNoEstan);
                                if (e.Pieza == null) break;
                                if (e.Pieza.Ruta != null) continue;
                                f.RocolaOsInfPonRepuesto(ix, ped, rnd, e); i++;
                                InfVisto v = RocolaOsInfVistoDe(e.Pieza.Titulo, e.Pieza.Artista, e.Pieza.Uri ?? "", ""); v.Ms = ms; v.DeInf = true; vistos.Add(v);
                                if (e.Repuesto != null && !van.Add(e.Repuesto.Pieza.Clave)) doble = true;
                                if (modo == 1) f.rocolaOsInfPensadas.Add(e);
                            }
                            if (doble) dobles[modo]++;
                        }
                Console.WriteLine("  las 5 pensadas todas de Spotify: la misma de repuesto en dos, " + dobles[0] + " de " + grupos + " veces con la cuenta de antes y " + dobles[1] + " con la de ahora");
            }
            // un cliente pone una de banda de las que no deben salir (sin genero ni ano en la biblioteca): ¿sigue el infinito con ella?
            {
                InfIndice ix = InfNocheIndice(datos, gustos, 100); List<string> nombres = new List<string>(InfNocheTrampas) { "Banda Machos", "Banda Nueva del Pueblo" };
                foreach (string t in nombres)
                {
                    Random rnd = new Random(5); List<InfVisto> vistos = new List<InfVisto>(); long ms = 1000000000L; int suyas = 0, otras = 0; string cuales = "";
                    InfVisto v0 = RocolaOsInfVistoDe("Exito 1 de " + t, t, "/m/" + t + "/02 - Exito 1 de " + t + ".mp3", ""); v0.Ms = ms; v0.Manual = true; vistos.Add(v0);
                    for (int i = 0; i < 60; i++)
                    {
                        ms += InfNocheDuraMs; InfPedido ped = new InfPedido(); RocolaOsInfHistoria(ped, vistos, ms); ped.SpotifyOk = false;
                        InfEleccion e = RocolaOsInfElige(ix, ped, rnd, null); if (e.Pieza == null) break;
                        InfPieza x = e.Pieza; InfArtista xa; ix.Artistas.TryGetValue(x.ArtKey, out xa);
                        if (x.ArtKey == v0.ArtKey) suyas++; else if (RocolaOsInfEsRegional(x, xa)) { otras++; if (otras < 4) cuales += " " + x.Artista + " (" + x.Anio + ");"; }
                        InfVisto v = RocolaOsInfVistoDe(x.Titulo, x.Artista, x.Ruta ?? x.Uri ?? "", ""); v.Ms = ms; v.DeInf = true; vistos.Add(v);
                    }
                    if (malos.Contains(v0.ArtKey)) bandaDeAhora += suyas;
                    Console.WriteLine("  un cliente pone «" + t + "»: en 60 canciones el infinito pone " + suyas + " de el y " + otras + " regionales de otros" + cuales);
                }
            }
            Console.WriteLine(semillas * InfNocheEstilos.Length + " noches de 8 h, " + puestas + " canciones, Spotify se cayo " + caidas + " veces: " + repetidas + " repetidas (" + seguidas + " pegadas, la misma dos veces seguidas) en " + conRepe + " noches; de las que no deben salir " + trampas + "; sin nada que poner " + sinNada);
            bool bien = repetidas == 0 && trampas == 0 && dobles[1] == 0 && bandaDeAhora == 0;
            Console.WriteLine(bien ? "PRUEBA CAIDA: TODO BIEN" : "PRUEBA CAIDA: MAL");
            return bien ? 0 : 1;
        }
    }
}
