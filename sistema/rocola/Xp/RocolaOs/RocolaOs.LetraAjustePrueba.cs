// --prueba-letra-ajuste: las cuentas de adelantar y atrasar la letra, lo que se guarda y lo que pasa cuando la rocola la pone a tiempo sola. Letra escrita aqui.
#if ROCOLA_GPU
using System;
using System.Collections.Generic;

namespace Rocola
{
    internal static class RocolaOsLetraAjustePrueba
    {
        private static RocolaOsLetra Hecha(string ruta, double mueve, params string[] versos)
        {
            double[] t = new double[versos.Length]; RocolaOsLetraPal[] pals = new RocolaOsLetraPal[versos.Length];
            for (int i = 0; i < t.Length; i++) { t[i] = 10 + i * 4 + mueve; pals[i] = versos[i].Length == 0 ? null : new RocolaOsLetraPal(new[] { t[i], t[i] + 1 }, new[] { t[i] + 0.9, t[i] + 2 }); }
            return new RocolaOsLetra(ruta, "LRCLIB", true, t, versos) { Palabras = pals };
        }
        internal static int Prueba(string[] a)
        {
            int bien = 0, mal = 0; Action<string, bool> Si = (que, si) => { if (si) bien++; else mal++; Console.WriteLine((si ? "BIEN  " : "MAL   ") + que); };
            RocolaOsLetraAjuste.PruebaVa = true; RocolaOsLetraAjuste.Lee(null);
            string[] v = { "Cae la tarde y prenden la luz", "suena el taco, rueda la azul", "", "Mesa numero siete", "guardame otra cancion", "Mesa numero siete", "te pido la que te gusta" };
            RocolaOsLetra l = Hecha("/m/uno.mp3", 0, v), otra = Hecha("/m/dos.mp3", 0, v);
            Si("sin ajuste, la misma letra (ni una copia)", ReferenceEquals(RocolaOsLetraAjuste.Aplica(l), l));
            int ver = RocolaOsLetraAjuste.Version; Si("adelantarla 1.5 s", RocolaOsLetraAjuste.Pon(l, 1500) && RocolaOsLetraAjuste.De(l) == 1500 && RocolaOsLetraAjuste.Version != ver);
            RocolaOsLetra m = RocolaOsLetraAjuste.Aplica(l);
            Si("... cada verso y cada palabra 1.5 s antes, con los mismos versos", m.Tiempos[0] == 8.5 && m.Tiempos[6] == 32.5 && m.Palabras[1].Ini[1] == 13.5 && m.Palabras[1].Fin[0] == 13.4 && m.Palabras[2] == null && ReferenceEquals(m.Versos, l.Versos));
            Si("... la de verdad no se toco", l.Tiempos[0] == 10 && l.Palabras[0].Ini[0] == 10);
            Si("... y la siguiente vez que se pregunta es la misma copia", ReferenceEquals(RocolaOsLetraAjuste.Aplica(l), m));
            Si("otra cancion no se mueve", ReferenceEquals(RocolaOsLetraAjuste.Aplica(otra), otra));
            string texto = RocolaOsLetraAjuste.Texto(); RocolaOsLetraAjuste.Lee(null); Si("olvidado todo, 0", RocolaOsLetraAjuste.De(l) == 0);
            RocolaOsLetraAjuste.Lee(texto.Split('\n')); Si("leido del archivo, otra vez 1.5 s", RocolaOsLetraAjuste.De(l) == 1500 && RocolaOsLetraAjuste.Texto() == texto);
            // la rocola la pone a tiempo sola: los versos ya estan donde el dueno los dejo
            RocolaOsLetra ia = Hecha("/m/uno.mp3", -1.45, v); ia.DeIa = true; ia.Original = l;
            Si("llega la puesta a tiempo por la IA (los versos ya 1.45 s antes): no se mueve otra vez", RocolaOsLetraAjuste.De(ia) == 0 && ReferenceEquals(RocolaOsLetraAjuste.Aplica(ia), ia));
            Si("... y si la de internet vuelve, su 1.5 s sigue ahi", RocolaOsLetraAjuste.De(l) == 1500);
            RocolaOsLetra media = Hecha("/m/uno.mp3", -0.5, v); Si("otra que viene 0.5 s mejor: solo falta 1 s", RocolaOsLetraAjuste.De(media) == 1000);
            Si("otra letra (ningun verso igual): tal cual", RocolaOsLetraAjuste.De(Hecha("/m/uno.mp3", 0, "uno", "dos", "tres")) == 0);
            string[] v2 = { "intro nueva", "Cae la tarde y prenden la luz", "suena el taco, rueda la azul", "Mesa numero siete", "guardame otra cancion", "Mesa numero siete", "te pido la que te gusta" };
            Si("la misma con un verso de mas: se reconoce por sus versos", Math.Abs(RocolaOsLetraAjuste.De(Hecha("/m/uno.mp3", -4, v2)) - 1500) <= 4000 && RocolaOsLetraAjuste.De(Hecha("/m/uno.mp3", -4, v2)) != 0);
            // atrasar, el tope y normal
            RocolaOsLetraAjuste.Pon(l, -2000); m = RocolaOsLetraAjuste.Aplica(l); Si("atrasarla 2 s", m.Tiempos[0] == 12 && RocolaOsLetraAjuste.De(l) == -2000);
            RocolaOsLetraAjuste.Pon(l, 99999); Si("no pasa de 10 s y nada queda antes del principio", RocolaOsLetraAjuste.De(l) == 10000 && RocolaOsLetraAjuste.Aplica(l).Tiempos[0] == 0);
            RocolaOsLetraAjuste.Pon(l, 0); Si("regresar a normal: la de verdad, y no queda nada guardado", ReferenceEquals(RocolaOsLetraAjuste.Aplica(l), l) && RocolaOsLetraAjuste.Cuantas == 0 && RocolaOsLetraAjuste.Texto() == "");
            // apagada la clave
            RocolaOsLetraAjuste.Pon(l, 1000); RocolaOsLetraAjuste.Aplica(l); RocolaOsLetraAjuste.PruebaVa = false; Si("con letra_ajuste=0, tal como llega (al momento)", ReferenceEquals(RocolaOsLetraAjuste.Aplica(l), l));
            RocolaOsLetraAjuste.PruebaVa = true; Si("... y encendida otra vez, su ajuste", RocolaOsLetraAjuste.Aplica(l).Tiempos[0] == 9);
            // sin tiempos, y un archivo roto
            Si("una letra sin tiempos no se mueve", !RocolaOsLetraAjuste.Pon(new RocolaOsLetra("/m/x.mp3", "el MP3", false, null, v), 500));
            RocolaOsLetraAjuste.Lee(new[] { "", "basura", "500\t\t/m/a", "500\tzz:1\t/m/b", "99999\t0a:1\t/m/c", "0\t0a:1\t/m/d", "500\t0a:1", "-500\t0000000a:1200\t/m/con espacios y acentos ñ.mp3" }); Si("un archivo roto: solo lo sano", RocolaOsLetraAjuste.Cuantas == 2);
            // (revision de la 70) la mezcla de la IA a media cancion
            RocolaOsLetraAjuste.Lee(null); RocolaOsLetra tarde = Hecha("/m/uno.mp3", 3, v), sola = new RocolaOsLetra("/m/uno.mp3", "LRCLIB", true, Hecha("/m/uno.mp3", 0, v).Tiempos, tarde.Versos) { DeIa = true, Original = tarde };
            RocolaOsLetra mez = RocolaOsLetraIa.Cambia(tarde, sola, 26), antesDe = RocolaOsLetraIa.Cambia(tarde, sola, 1);
            Si("la IA a media cancion, sin mover nada: entra mezclada; antes del primer verso, entera", mez.Entera != null && antesDe.Entera == null && RocolaOsLetraAlinea.SiNoMovida(tarde, mez) == mez);
            RocolaOsLetraAjuste.Pon(tarde, 3000); Si("... ya movida a mano: a media cancion se queda como el dueno la dejo; desde el principio si entra, y no se mueve otra vez", RocolaOsLetraAlinea.SiNoMovida(tarde, mez) == null && RocolaOsLetraAlinea.SiNoMovida(tarde, antesDe) == antesDe && RocolaOsLetraAjuste.De(antesDe) == 0);
            RocolaOsLetraAjuste.Pon(tarde, 0); RocolaOsLetraAjuste.Pon(mez, 500); Si("... movida DESPUES de la mezcla: la proxima vez, la de la IA sola lleva justo ese medio segundo", RocolaOsLetraAjuste.De(mez) == 500 && RocolaOsLetraAjuste.De(sola) == 500);
            // lo guardado no se pierde con un ajuste chico sobre la ya puesta a tiempo
            RocolaOsLetra l5 = Hecha("/m/uno.mp3", 4.7, v), al = Hecha("/m/uno.mp3", 0, v); al.Original = l5; RocolaOsLetraAjuste.Pon(l5, 5000);
            RocolaOsLetraAjuste.Pon(al, RocolaOsLetraAjuste.De(al) - 500, false); Si("+5 s guardados, llega alineada y se atrasa un toque: la de internet sigue movida, 4.5 s", RocolaOsLetraAjuste.De(l5) == 4500);
            RocolaOsLetraAjuste.Pon(al, 500, false); RocolaOsLetraAjuste.Pon(al, 0, false); Si("... un toque y su contrario: tampoco se olvida", RocolaOsLetraAjuste.De(al) == 0 && RocolaOsLetraAjuste.De(l5) == 4700);
            string t0 = RocolaOsLetraAjuste.Texto(); RocolaOsLetraAjuste.Lee(t0.Split('\n')); Si("... y asi queda en el archivo", RocolaOsLetraAjuste.De(l5) == 4700 && RocolaOsLetraAjuste.Texto() == t0);
            RocolaOsLetraAjuste.Pon(al, 0); Si("... con «Regresar a normal», si", RocolaOsLetraAjuste.Cuantas == 0);
            // tu MP3 y la misma desde Spotify (sustituida): cada grabacion, su ajuste
            RocolaOsLetraAjuste.Pon(l, 1500); RocolaOsLetraAjuste.Aplica(l); RocolaOsLetraAjuste.Suena("/m/uno.mp3", true); Si("la misma sonando desde Spotify no lleva el ajuste de tu MP3", RocolaOsLetraAjuste.De(l) == 0 && ReferenceEquals(RocolaOsLetraAjuste.Aplica(l), l));
            RocolaOsLetraAjuste.Pon(l, -2000); RocolaOsLetraAjuste.Suena("/m/dos.mp3", false); Si("... y el suyo no toca al del MP3", RocolaOsLetraAjuste.De(l) == 1500 && RocolaOsLetraAjuste.Aplica(l).Tiempos[0] == 8.5);
            RocolaOsLetraAjuste.Suena("/m/uno.mp3", true); Si("... y se recuerda", RocolaOsLetraAjuste.De(l) == -2000); RocolaOsLetraAjuste.Suena(null, false);
            // el archivo que no se pudo leer al abrir: lo de antes se junta con lo movido mientras
            t0 = RocolaOsLetraAjuste.Texto(); RocolaOsLetraAjuste.Lee(null); RocolaOsLetraAjuste.Pon(l, 500); RocolaOsLetraAjuste.Pon(otra, 500); RocolaOsLetraAjuste.Lee(t0.Split('\n'), true);
            Si("lo que se leyo tarde se junta: lo nuevo manda y lo de antes no se pierde", RocolaOsLetraAjuste.Cuantas == 3 && RocolaOsLetraAjuste.De(l) == 500 && RocolaOsLetraAjuste.De(otra) == 500);
            RocolaOsLetraAjuste.Lee(null); for (int i = 0; i < RocolaOsLetraAjuste.MaxCanciones + 5; i++) RocolaOsLetraAjuste.Pon(Hecha("/m/" + i, 0, v), 500);
            Si("con mas de " + RocolaOsLetraAjuste.MaxCanciones + " canciones se van las mas viejas", RocolaOsLetraAjuste.Cuantas == RocolaOsLetraAjuste.MaxCanciones && RocolaOsLetraAjuste.De(Hecha("/m/0", 0, v)) == 0 && RocolaOsLetraAjuste.De(Hecha("/m/" + (RocolaOsLetraAjuste.MaxCanciones + 4), 0, v)) == 500);
            long tx = System.Diagnostics.Stopwatch.GetTimestamp(); int lx = RocolaOsLetraAjuste.Texto().Length; Console.WriteLine("      armar el archivo con " + RocolaOsLetraAjuste.MaxCanciones + " canciones: " + System.Diagnostics.Stopwatch.GetElapsedTime(tx).TotalMilliseconds.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " ms, " + lx / 1024 + " KB");
            // lo que cuesta preguntarla en cada cuadro
            RocolaOsLetraAjuste.Pon(l, 500); RocolaOsLetraAjuste.Aplica(l); long g0 = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 100000; i++) RocolaOsLetraAjuste.Aplica(l);
            Si("preguntarla en cada cuadro no reserva memoria", GC.GetAllocatedBytesForCurrentThread() - g0 == 0);
            RocolaOsLetraAjuste.Lee(null); RocolaOsLetraAjuste.PruebaVa = null;
            Console.WriteLine("--prueba-letra-ajuste: " + bien + " bien, " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }
}
#endif
