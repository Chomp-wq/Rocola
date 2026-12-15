// `rocola-xp --prueba-pantalla55` (la 55, encargo de pantalla, 15-12-2026): las pruebas de F31, F32 (y, con su commit, F33).
//   ROCOLA_OS=1 ROCOLA_DATOS=CARPETA_NUEVA ROCOLA_PANTALLA=fuera:64x64 rocola-xp --prueba-pantalla55
// Con una carpeta de datos nueva: las claves apagadas de fabrica; F31: cuando una cuenta como «sono entera» (hasta el final, o 90 % y 30 s; saltada a la
// mitad no), la lista (la mas reciente primero, sin repetir, tope 10), el archivo (solo la hora y la ruta o el id de Spotify) y leerlo de vuelta, y
// «hace N min» sin pedir memoria al dibujar. El Form1 es uno sin construir, como --prueba-unica. La rocola entera la prueba pantalla55/prueba.sh.
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsPantalla55Prueba
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-pantalla55", Form1.RocolaOsPruebaPantalla55); }
    }

    public partial class Form1
    {
        private static int p55Bien, p55Mal;
        private static void P55Si(string que, bool ok) { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) p55Bien++; else p55Mal++; }

        private static PlayItem P55Cancion(string ruta)
        {
            Track t = new Track(); t.Path = ruta; t.Title = System.IO.Path.GetFileNameWithoutExtension(ruta); t.Artist = "";
            PlayItem it = new PlayItem(); it.IsVideo = false; it.Song = t; return it;
        }
        // el aviso sin pintarlo (la prueba no tiene pantalla)
        private bool RocolaOsYaEnColaAvisaSinPintar() { if (yaEnColaFrenada == null) return false; yaEnColaFrenada = null; return true; }

        internal static int RocolaOsPruebaPantalla55(string[] a)
        {
            P55Si("Rocola OS encendido (ROCOLA_OS=1)", RocolaOs.Activo);

            // ---- 0) de fabrica: todo apagado
            P55Si("de fabrica: F31 apagado", !RocolaOsPantalla55.Acaba);
            P55Si("de fabrica: F32 apagado", !RocolaOsPantalla55.YaEnCola);

            // ---- 1) F31: cuando sono entera
            P55Si("hasta el final (le quedaban 1 s)", RocolaOsAcabaDatos.Entera(19, 20, 1, true, 19));
            P55Si("le quedaban 3,5 s: cuenta", RocolaOsAcabaDatos.Entera(16.5, 20, 3.5, true, 16));
            P55Si("saltada a la mitad: no", !RocolaOsAcabaDatos.Entera(10, 20, 10, true, 10));
            P55Si("91 % de 4 min (le quedaban 21 s): cuenta", RocolaOsAcabaDatos.Entera(219, 240, 21, true, 200));
            P55Si("89 % de 4 min: no", !RocolaOsAcabaDatos.Entera(213, 240, 27, true, 200));
            P55Si("95 % de 25 s (menos de 30 s y le quedaban mas de 3,5 s): no", !RocolaOsAcabaDatos.Entera(23.75, 25, 1.25 + 3, true, 20));
            P55Si("un solo latido: no llego a sonar", !RocolaOsAcabaDatos.Entera(0.5, 20, 0, true, 1));
            P55Si("sin saber cuanto le queda, 95 % de 3 min: cuenta", RocolaOsAcabaDatos.Entera(171, 180, 0, false, 150));

            // la mirada latido a latido (con objetos cualquiera como cancion y lector)
            RocolaOsAcabaMirada mi = new RocolaOsAcabaMirada();
            object c1 = new object(), c2 = new object(), c3 = new object(), l1 = new object(), l2 = new object(), l3 = new object();
            object fin = null;
            for (int s = 0; s <= 19; s++) fin = mi.Paso(c1, l1, s, 20, 20 - s) ?? fin;
            P55Si("mientras suena no dice nada", fin == null);
            fin = mi.Paso(c2, l1, 19.6, 20, 0.4);   // ya cambio la cancion pero el lector aun es el de la anterior
            P55Si("al cambiar, la anterior sono entera", ReferenceEquals(fin, c1));
            for (int s = 0; s <= 8; s++) fin = mi.Paso(c2, l2, s, 20, 20 - s);
            fin = mi.Paso(c3, l3, 0, 20, 20);
            P55Si("saltada a los 8 s: no cuenta", fin == null);
            fin = mi.Paso(null, null, -1, 0, -1);
            P55Si("la que cambio a los 0 s (un latido): no cuenta", fin == null && !mi.Mirando);
            // la mirada no pide memoria (va en el latido de cada segundo)
            long antes0 = GC.GetAllocatedBytesForCurrentThread(); object z = null;
            for (int i = 0; i < 100000; i++) z = mi.Paso((i & 1023) < 1000 ? c1 : c2, l1, i & 1023, 1000, 1000 - (i & 1023)) ?? z;
            long pidio0 = GC.GetAllocatedBytesForCurrentThread() - antes0;
            P55Si("100 000 latidos de la mirada piden " + pidio0 + " B", pidio0 == 0);

            // ---- 2) F31: la lista y el archivo
            RocolaOsAcabaDatos.Carga(null);
            DateTime t0 = new DateTime(2026, 12, 12, 22, 0, 0);
            for (int i = 0; i < 12; i++) RocolaOsAcabaDatos.Apunta("/m/c" + i + ".mp3", t0.AddMinutes(i * 4));
            P55Si("tope de 10, la mas reciente primero", RocolaOsAcabaDatos.Lista.Count == 10 && RocolaOsAcabaDatos.Lista[0].Clave == "/m/c11.mp3" && RocolaOsAcabaDatos.Lista[9].Clave == "/m/c2.mp3");
            RocolaOsAcabaDatos.Apunta("/M/C5.MP3", t0.AddMinutes(60));
            int veces = 0; foreach (RocolaOsAcabaDatos.Entrada e in RocolaOsAcabaDatos.Lista) if (string.Equals(e.Clave, "/m/c5.mp3", StringComparison.OrdinalIgnoreCase)) veces++;
            P55Si("la misma otra vez: una sola, arriba y con la hora nueva", veces == 1 && RocolaOsAcabaDatos.Lista[0].Clave == "/M/C5.MP3" && RocolaOsAcabaDatos.Lista[0].Hora == t0.AddMinutes(60) && RocolaOsAcabaDatos.Lista.Count == 10);
            RocolaOsAcabaDatos.Apunta("spotify:track:4uLU6hMCjMI75M1A2tKUQC", t0.AddMinutes(61));
            RocolaOsAcabaDatos.Apunta("/m/mal\tnombre.mp3", t0.AddMinutes(62));
            P55Si("las de Spotify entran por su id; una ruta con tabulador no", RocolaOsAcabaDatos.Lista[0].Clave == "spotify:track:4uLU6hMCjMI75M1A2tKUQC");
            string texto = RocolaOsAcabaDatos.Texto();
            string[] renglones = texto.TrimEnd('\n').Split('\n');
            bool soloEso = renglones.Length == 11 && renglones[0].StartsWith("#");
            for (int i = 1; i < renglones.Length; i++) { string[] p = renglones[i].Split('\t'); soloEso &= p.Length == 2 && p[0].Length == 14 && (p[1].StartsWith("/m/") || p[1].StartsWith("/M/") || p[1].StartsWith("spotify:track:")); }
            P55Si("el archivo: un encabezado y 10 renglones de hora y ruta o id (nada mas)", soloEso);
            List<string> antesCl = new List<string>(); foreach (var e in RocolaOsAcabaDatos.Lista) antesCl.Add(e.Hora.ToString("yyyyMMddHHmmss") + e.Clave);
            RocolaOsAcabaDatos.Carga(renglones);
            List<string> despues = new List<string>(); foreach (var e in RocolaOsAcabaDatos.Lista) despues.Add(e.Hora.ToString("yyyyMMddHHmmss") + e.Clave);
            P55Si("leido de vuelta da lo mismo", string.Join("|", antesCl) == string.Join("|", despues));
            RocolaOsAcabaDatos.Carga(new[] { "basura", "20261212\t/x.mp3", "20261212220000\t", "20261212220000\t/a.mp3", "20261212210000\t/A.mp3" });
            P55Si("renglones rotos o repetidos se brincan", RocolaOsAcabaDatos.Lista.Count == 1 && RocolaOsAcabaDatos.Lista[0].Clave == "/a.mp3");
            RocolaOsAcabaDatos.Carga(null);

            // ---- 3) F31: «hace N min»
            DateTime ah = new DateTime(2026, 12, 12, 23, 0, 0);
            P55Si("hace 20 s: «" + RocolaOsAcabaDatos.Hace(RocolaOsAcabaDatos.Minutos(ah.AddSeconds(-20), ah)) + "»", RocolaOsAcabaDatos.Hace(RocolaOsAcabaDatos.Minutos(ah.AddSeconds(-20), ah)) == "hace 1 min");
            P55Si("hace 5 min: «" + RocolaOsAcabaDatos.Hace(5) + "»", RocolaOsAcabaDatos.Hace(5) == "hace 5 min");
            P55Si("hace 3 h: «" + RocolaOsAcabaDatos.Hace(185) + "»", RocolaOsAcabaDatos.Hace(185) == "hace 3 h");
            P55Si("ayer y hace 3 dias", RocolaOsAcabaDatos.Hace(1500) == "ayer" && RocolaOsAcabaDatos.Hace(3 * 1440 + 10) == "hace 3 días");
            P55Si("el reloj atrasado (hora en el futuro): «hace 1 min»", RocolaOsAcabaDatos.Hace(RocolaOsAcabaDatos.Minutos(ah.AddMinutes(30), ah)) == "hace 1 min");
            int suma = 0;
            for (int m = 0; m < 50000; m++) suma += RocolaOsAcabaDatos.Hace(m).Length;
            long antes = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100000; i++) suma += RocolaOsAcabaDatos.Hace(RocolaOsAcabaDatos.Minutos(ah.AddMinutes(-(i % 3000)), ah)).Length;
            long pidio = GC.GetAllocatedBytesForCurrentThread() - antes;
            P55Si("100 000 «hace N min» al dibujar piden " + pidio + " B", pidio == 0 && suma > 0);

            // ---- 4) F32: «Esa ya está en la cola» (el freno de AddItem; AddItem entero y los creditos, en pantalla55/prueba.sh)
            Form1 f = (Form1)RuntimeHelpers.GetUninitializedObject(typeof(Form1));
            typeof(Form1).GetField("queue", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(f, new List<PlayItem>());   // queue es readonly (XP) y el Form1 no esta construido
            PlayItem A = P55Cancion("/m/a.mp3"), B = P55Cancion("/m/b.mp3"), C = P55Cancion("/m/c.mp3");
            f.queue.Add(A); f.queue.Add(B); f.queue.Add(C);
            P55Si("apagada: pedir la que ya espera en el lugar 1 pasa como en XP", !f.RocolaOsYaEnColaFrena(P55Cancion("/m/a.mp3")) && !f.RocolaOsYaEnColaAvisa(false));
            RocolaOs.PonAjuste(RocolaOsPantalla55.KCola, "1");
            P55Si("encendida", RocolaOsPantalla55.YaEnCola);
            P55Si("una que no esta en la cola pasa", !f.RocolaOsYaEnColaFrena(P55Cancion("/m/d.mp3")));
            P55Si("la ultima de la cola no la frena (ahi sigue «Esa ya va seguida» de XP)", !f.RocolaOsYaEnColaFrena(P55Cancion("/m/c.mp3")) && !f.RocolaOsYaEnColaAvisa(false));
            P55Si("la que espera en el lugar 2 (con otra mayuscula): se frena", f.RocolaOsYaEnColaFrena(P55Cancion("/M/B.MP3")) && f.yaEnColaLugar == 2);
            P55Si("y su aviso sale una sola vez", f.RocolaOsYaEnColaAvisaSinPintar() && !f.RocolaOsYaEnColaAvisaSinPintar());
            P55Si("VERDE otra vez en 3 s sobre la misma: pasa (entra y se cobra como siempre)", !f.RocolaOsYaEnColaFrena(P55Cancion("/m/b.mp3")));
            P55Si("y una tercera ya no tiene el permiso: se frena otra vez", f.RocolaOsYaEnColaFrena(P55Cancion("/m/b.mp3")));
            f.yaEnColaTick -= YaEnColaOtraVezMs + 1;
            P55Si("pasados los 3 s: se frena otra vez", f.RocolaOsYaEnColaFrena(P55Cancion("/m/b.mp3")));
            f.RocolaOsYaEnColaFrena(P55Cancion("/m/a.mp3"));
            P55Si("VERDE sobre otra cancion que tambien espera no la deja pasar", f.RocolaOsYaEnColaFrena(P55Cancion("/m/b.mp3")) && f.yaEnColaLugar == 2);
            P55Si("desde el telefono no cambia nada", !f.RocolaOsDesdeTelefono(() => f.RocolaOsYaEnColaFrena(P55Cancion("/m/a.mp3"))));
            PlayItem v = new PlayItem(); v.IsVideo = true; v.VideoPath = "/m/a.mp3";
            P55Si("los videos no", !f.RocolaOsYaEnColaFrena(v));
            string t, d;
            YaEnColaTexto(4, 14 * 60 - 10, out t, out d);
            P55Si("el aviso: «" + t + "» / «" + d + "»", t == "Esa ya está en la cola" && d == "Lugar 4 · suena en unos 14 min · VERDE otra vez: pedirla de nuevo");
            YaEnColaTexto(1, 20, out t, out d); P55Si("menos de 1 min: «" + d + "»", d == "Lugar 1 · suena enseguida · VERDE otra vez: pedirla de nuevo");
            YaEnColaTexto(2, -1, out t, out d); P55Si("sin saber cuanto falta: «" + d + "»", d == "Lugar 2 · VERDE otra vez: pedirla de nuevo");
            RocolaOs.PonAjuste(RocolaOsPantalla55.KCola, "0");

            Console.WriteLine(p55Mal == 0 ? "TODO BIEN: " + p55Bien + " bien, 0 mal" : "HAY MAL: " + p55Bien + " bien, " + p55Mal + " mal");
            return p55Mal == 0 ? 0 : 1;
        }
    }
}
