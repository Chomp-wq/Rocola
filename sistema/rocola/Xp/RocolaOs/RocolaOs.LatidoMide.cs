// (la 59, rend-pantalla-8) QUE ATORA LA PANTALLA, CON NOMBRE. Cada funcion del latido lleva su peor tiempo y las veces que paso de 8 ms (las 5
// peores van a /run/rocola-vivo.txt: «latido_peor=»), y un encargo a la pantalla que tarda mas de 16 ms o pide mas de 1 MB se apunta con su
// nombre en la bitacora (como mucho uno por minuto). Solo mide: el orden del latido no cambia. Todo en el hilo de la pantalla.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsLatidoMide
    {
        internal const double LargoMs = 8, EncargoMs = 16;
        internal const long EncargoBytes = 1L << 20;
        private sealed class De { internal string Nombre; internal double Max; internal long Largas; }
        private static readonly Dictionary<string, De> todas = new Dictionary<string, De>(StringComparer.Ordinal);
        private static long encargoMs = long.MinValue / 2, ordenMs = long.MinValue / 2;

        internal static void Funcion(string nombre, double ms)
        {
            De d;
            lock (todas)
            {
                if (!todas.TryGetValue(nombre, out d)) todas[nombre] = d = new De { Nombre = nombre };
                if (ms > d.Max) d.Max = ms;
                if (ms > LargoMs) d.Largas++;
            }
        }
        // el renglon de la bitacora de un encargo pesado, o null
        // (la 68) con el procesador del hilo y las limpiezas de memoria que cayeron dentro, como «armar la cancion tardo»: un encargo lento con poco procesador fue ESPERA (disco, memoria, una
        // limpieza). Las ordenes del celular, una cada 5 s como mucho y con su propio turno (con el minuto de los demas casi ninguna salia)
        internal static string Encargo(string nombre, double ms, long bytes, long ahora, long procesadorNs = -1, int limpiezas = -1)
        {
            if (ms <= EncargoMs && bytes <= EncargoBytes) return null;
            bool orden = nombre.StartsWith("telefono:", StringComparison.Ordinal);
            if (ahora - (orden ? ordenMs : encargoMs) < (orden ? 5000 : 60000)) return null;
            if (orden) ordenMs = ahora; else encargoMs = ahora;
            return "encargo pesado en la pantalla: " + nombre + ", " + ms.ToString("0", CultureInfo.InvariantCulture) + " ms, pidio " + (bytes >> 10).ToString(CultureInfo.InvariantCulture) + " KB"
                + (procesadorNs < 0 ? "" : "; procesador " + (procesadorNs / 1000000).ToString(CultureInfo.InvariantCulture) + " ms, limpiezas dentro " + limpiezas.ToString(CultureInfo.InvariantCulture));
        }
        // «latido_peor=nombre:peor_ms:veces_de_mas_de_8ms,...» (las 5 peores)
        internal static void Renglon(StringBuilder sb)
        {
            List<De> l;
            lock (todas) l = new List<De>(todas.Values);
            if (l.Count == 0) return;
            l.Sort((x, y) => y.Max.CompareTo(x.Max));
            sb.Append("latido_peor=");
            for (int i = 0; i < l.Count && i < 5; i++)
                sb.Append(i > 0 ? "," : "").Append(l[i].Nombre).Append(':').Append(l[i].Max.ToString("0.0", CultureInfo.InvariantCulture)).Append(':').Append(l[i].Largas.ToString(CultureInfo.InvariantCulture));
            sb.Append('\n');
        }
        internal static void Reinicia() { lock (todas) todas.Clear(); encargoMs = ordenMs = long.MinValue / 2; }
    }

    // rocola-xp --prueba-latido-mide
    internal static class RocolaOsLatidoMidePrueba
    {
#pragma warning disable CA2255
        [System.Runtime.CompilerServices.ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra() { RocolaOsOrdenes.Si("--prueba-latido-mide", Corre); }
        private static int Corre(string[] a)
        {
            int bien = 0, mal = 0;
            Action<string, bool> si = (que, ok) => { Console.WriteLine((ok ? "BIEN  " : "MAL   ") + que); if (ok) bien++; else mal++; };
            RocolaOsLatidoMide.Reinicia();
            for (int i = 1; i <= 7; i++) RocolaOsLatidoMide.Funcion("f" + i, i * 2);
            RocolaOsLatidoMide.Funcion("f7", 1);
            StringBuilder sb = new StringBuilder(); RocolaOsLatidoMide.Renglon(sb);
            si("las 5 peores, la peor primero: " + sb.ToString().TrimEnd(), sb.ToString() == "latido_peor=f7:14.0:1,f6:12.0:1,f5:10.0:1,f4:8.0:0,f3:6.0:0\n");
            si("un encargo corto y chico no se apunta", RocolaOsLatidoMide.Encargo("x", 16, 1 << 20, 100000) == null);
            string r = RocolaOsLatidoMide.Encargo("lista", 30, 100, 100000);
            si("uno de 30 ms si: " + r, r != null && r.Contains("lista") && r.Contains("30 ms"));
            si("otro antes del minuto no", RocolaOsLatidoMide.Encargo("y", 100, 0, 159999) == null);
            si("pasado el minuto, el que pide mas de 1 MB", RocolaOsLatidoMide.Encargo("z", 1, 2 << 20, 160000) != null);
            r = RocolaOsLatidoMide.Encargo("telefono:api/noche", 45, 100, 160001, 1500000, 2);
            si("una orden del celular lenta, con su propio turno, el procesador y las limpiezas: " + r, r != null && r.EndsWith("; procesador 1 ms, limpiezas dentro 2", StringComparison.Ordinal));
            si("otra orden antes de 5 s no", RocolaOsLatidoMide.Encargo("telefono:api/estado", 45, 100, 165000, 0, 0) == null);
            si("a los 5 s si", RocolaOsLatidoMide.Encargo("telefono:api/estado", 45, 100, 165001, 0, 0) != null);
            RocolaOsLatidoMide.Reinicia();
            Console.WriteLine("\nresumen: " + bien + " bien y " + mal + " mal");
            return mal == 0 ? 0 : 1;
        }
    }
}
