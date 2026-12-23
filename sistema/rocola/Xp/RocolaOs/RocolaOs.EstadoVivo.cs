// EL ESTADO VIVO (rocola_estado.txt: creditos, lo que suena y la fila), DOS CUIDADOS DE LA 59 (23-12-2026):
//  1. CORTADO A LA MITAD. Un archivo que perdio su final (un disco malo) y conserva su encabezado se leia tal cual: la fila de 4 quedaba en 1 y el
//     renglon partido volvia como un credito. Ahora lleva un renglon «con_fin=1» al principio y otro «fin=1» al final; si falta el del final, se lee la
//     copia (.bak: lo de un momento antes). Un archivo de antes (la 58) no trae ninguno de los dos y se lee como siempre; un programa de antes se salta
//     los dos renglones.
//  2. LA HORA DE 1970. Con la placa sin pila la rocola prende sin hora y lo guardado queda con esa fecha. Si al volver a leerlo ya hay hora de verdad,
//     parecia de otro dia y se tiraban los creditos y la fila: una fecha que no puede ser no dice de que dia es, y se conserva.
// Los ganchos: g2601 a g2604 (Codigo/Form1.Datos.cs). Sin ROCOLA_OS, lo de XP.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Rocola
{
    public partial class Form1
    {
        private const string RocolaOsEstadoCab = "ROCOLA-ESTADO v1", RocolaOsEstadoConFin = "con_fin=1", RocolaOsEstadoFin = "fin=1";

        // (RocolaOsC59EstadoEscribe, lo ultimo antes de escribir) los dos renglones
        private static string RocolaOsEstadoMarca(string texto)
        {
            if (!RocolaOs.Activo || !texto.StartsWith(RocolaOsEstadoCab + "\r\n", StringComparison.Ordinal)) return texto;
            return RocolaOsEstadoCab + "\r\n" + RocolaOsEstadoConFin + "\r\n" + texto.Substring(RocolaOsEstadoCab.Length + 2) + RocolaOsEstadoFin + "\r\n";
        }

        // ¿esta entero? null si si; si no, que le falta
        private static string RocolaOsEstadoRoto(string[] l)
        {
            bool conFin = false, fin = false, creditos = false;
            foreach (string s in l)
            {
                if (s.IndexOf('\0') >= 0) return "trae ceros";
                if (s == RocolaOsEstadoConFin) conFin = true;
                else if (s == RocolaOsEstadoFin) fin = true;
                else if (s.StartsWith("creditos=", StringComparison.Ordinal)) creditos = true;
            }
            if (conFin) return fin ? null : "le falta el final";
            return creditos || !RocolaOs.Activo ? null : "le falta el final";   // (uno de antes: siempre trae sus creditos)
        }

        // g2601 y g2602: lo guardado, como LeeLineasSeguro; si esta cortado, la copia (si esta entera y es de la misma noche)
        private static string[] RocolaOsEstadoLee(string ruta)
        {
            string[] l = LeeLineasSeguro(ruta);
            try
            {
                if (l == null || l.Length == 0 || l[0] != RocolaOsEstadoCab) return l;   // (con el encabezado malo, XP ya va a la copia)
                string roto = RocolaOsEstadoRoto(l);
                if (roto == null) return l;
                string[] b = File.Exists(ruta + ".bak") ? File.ReadAllLines(ruta + ".bak") : null;
                bool vale = b != null && b.Length > 0 && b[0] == RocolaOsEstadoCab && RocolaOsEstadoRoto(b) == null;
                if (vale)
                {
                    DateTime tl = SavedStateTime(l, ruta), tb = SavedStateTime(b, ruta + ".bak");
                    if (RocolaOsEstadoConHora(tl) && RocolaOsEstadoConHora(tb) && BusinessDay(tl) != BusinessDay(tb) && Math.Abs((tl - tb).TotalMinutes) > StateRecentMins) vale = false;   // (la copia es de otra noche)
                }
                RocolaOs.Apunta(RocolaOsVida.Nombre, "el estado guardado (creditos y fila) esta cortado (" + roto + "): " + (vale ? "se lee la copia, de un momento antes" : "no hay copia que sirva; se lee lo que quedo"));
                if (!vale) return l;
                // lo ultimo fue una moneda (4 creditos de un golpe) y su renglon llego entero: no se pierde
                int cl = RocolaOsEstadoCreditos(l, true), cb = RocolaOsEstadoCreditos(b, false);
                if (cb >= 0 && cl - cb >= 4) for (int i = 1; i < b.Length; i++) if (b[i].StartsWith("creditos=", StringComparison.Ordinal)) { b[i] = "creditos=" + cl.ToString(CultureInfo.InvariantCulture); break; }
                return b;
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsVida.Nombre, "mirar si el estado guardado esta entero", ex); return l; }
        }
        // (cortado: el ultimo renglon pudo quedar a medias y no cuenta)
        private static int RocolaOsEstadoCreditos(string[] l, bool cortado)
        {
            int n;
            for (int i = 1; i < l.Length - (cortado ? 1 : 0); i++)
                if (l[i].StartsWith("creditos=", StringComparison.Ordinal)) return int.TryParse(l[i].Substring(9), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) && n >= 0 ? n : -1;
            return -1;
        }

        // g2603 y g2604: de cuando es lo guardado. Con una fecha imposible (se guardo sin hora) y el reloj ya bueno, cuenta como de ahora
        private static DateTime RocolaOsEstadoFecha(DateTime ts)
        {
            if (!RocolaOs.Activo || RocolaOsEstadoConHora(ts)) return ts;
            DateTime ahora = DateTime.Now;
            return RocolaOsEstadoConHora(ahora) ? ahora : ts;
        }
        // (no RocolaOsRelojCreible, que compara con el dia en que se compilo: lo guardado hace dias por el programa de antes si trae hora buena)
        private static bool RocolaOsEstadoConHora(DateTime t) { return t.Year >= 2024; }
    }
}
