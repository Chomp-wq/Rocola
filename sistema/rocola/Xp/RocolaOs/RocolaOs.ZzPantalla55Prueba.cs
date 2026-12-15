// `rocola-xp --prueba-pantalla55` (la 55, encargo de pantalla, 15-12-2026): las pruebas de F31 (y, con sus commits, F32 y F33).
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

        internal static int RocolaOsPruebaPantalla55(string[] a)
        {
            P55Si("Rocola OS encendido (ROCOLA_OS=1)", RocolaOs.Activo);

            // ---- 0) de fabrica: todo apagado
            P55Si("de fabrica: F31 apagado", !RocolaOsPantalla55.Acaba);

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

            Console.WriteLine(p55Mal == 0 ? "TODO BIEN: " + p55Bien + " bien, 0 mal" : "HAY MAL: " + p55Bien + " bien, " + p55Mal + " mal");
            return p55Mal == 0 ? 0 : 1;
        }
    }
}
