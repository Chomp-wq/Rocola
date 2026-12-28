// ROCOLA OS (la 59, el celular nuevo): LOS NUMEROS DE LA NOCHE, del diario que la rocola ya lleva, mas cuantas canciones salieron parejas.
//   GET api/c59/noche-hoy   (solo el dueno)
// «Pareja»: salio a 1 dB o menos de su objetivo (la ficha que el sonido ya anota de cada cancion: SalidaNueva.SalidasRecientes). Se juntan cada segundo
// y se guardan por noche en rocola_c59_parejas.txt (30 noches; de cada una, hasta 20 de las que no y por que).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraC59Noche() { RocolaOsC59.Lee("noche-hoy", false, (f, p) => f.C59NocheHoy(p)); }

        private sealed class C59Parejas { internal string Dia = ""; internal int Si, De; internal List<string[]> No = new List<string[]>(); }
        private const string C59ParejasArchivo = "rocola_c59_parejas.txt";
        private List<C59Parejas> c59Parejas; private long c59ParejasVista;
        private readonly RocolaOsNoPisa c59ParejasLectura = new RocolaOsNoPisa(RocolaOsTelefono.Nombre);   // (la 65, K-1)
        private void C59ParejasLee()
        {
            if (!c59ParejasLectura.Toca(c59Parejas != null)) return;
            c59Parejas = new List<C59Parejas>();
            foreach (string l in c59ParejasLectura.Lee(C59Ruta(C59ParejasArchivo)))
            {
                string[] c = l.Split('\t'); int a, b;
                if (c.Length == 4 && c[0] == "N" && int.TryParse(c[2], out a) && int.TryParse(c[3], out b)) c59Parejas.Add(new C59Parejas { Dia = c[1], Si = a, De = b });
                else if (c.Length == 3 && c[0] == "-" && c59Parejas.Count > 0) c59Parejas[c59Parejas.Count - 1].No.Add(new[] { c[1], c[2] });
            }
        }
        // ¿pareja? y si no, por que (null: pareja)
        internal static string C59PorQueNo(double lufs, double objetivo, char tipo)
        {
            if (Math.Abs(lufs - objetivo) <= 1.0) return null;
            if (tipo == 'b') return "esa grabación no da para más";
            if (tipo == 'd') return "va con el nivel de su disco";
            if (tipo == 'e') return "era la primera vez: aún no estaba medida";
            return "quedó " + Math.Abs(lufs - objetivo).ToString("0.0", CultureInfo.InvariantCulture) + " dB " + (lufs > objetivo ? "más fuerte" : "más baja") + " que las demás";
        }
        private void C59ParejasLate()
        {
            if (SalidaNueva.Anotadas == c59ParejasVista) return;
            C59ParejasLee();
            if (!C59Pisa(c59ParejasLectura, C59ParejasArchivo)) return;   // (la 65, K-1: sin haber leido las noches de antes no se cuenta ni se guarda; se vuelve a mirar)
            SalidaNueva.SalidaDeCancion[] l = SalidaNueva.SalidasRecientes;
            string dia = AtraccionSemanaDatos.ClaveDia(DateTime.Now); bool cambio = false;
            foreach (SalidaNueva.SalidaDeCancion s in l)
            {
                if (s.Numero <= c59ParejasVista) continue;
                c59ParejasVista = s.Numero;
                if (double.IsNaN(s.Lufs) || double.IsInfinity(s.Lufs)) continue;
                C59Parejas n = c59Parejas.Count > 0 && c59Parejas[c59Parejas.Count - 1].Dia == dia ? c59Parejas[c59Parejas.Count - 1] : null;
                if (n == null) { c59Parejas.Add(n = new C59Parejas { Dia = dia }); while (c59Parejas.Count > 30) c59Parejas.RemoveAt(0); }
                n.De++; cambio = true;
                string por = C59PorQueNo(s.Lufs, s.T, s.Tipo);
                if (por == null) n.Si++;
                else if (n.No.Count < 20 && !n.No.Exists(x => x[0] == s.Nombre)) n.No.Add(new[] { C59Plano(s.Nombre), por });
            }
            if (!cambio) return;
            StringBuilder t = new StringBuilder();
            foreach (C59Parejas n in c59Parejas)
            {
                t.Append("N\t").Append(n.Dia).Append('\t').Append(n.Si).Append('\t').Append(n.De).Append('\n');
                foreach (string[] x in n.No) t.Append("-\t").Append(x[0]).Append('\t').Append(x[1]).Append('\n');
            }
            C59Escribe(C59ParejasArchivo, t.ToString());
        }

        // la fecha de una clave de noche del diario (la forma que use AtraccionSemanaDatos.ClaveDia)
        private static bool C59FechaDe(string dia, out DateTime f)
        {
            return DateTime.TryParseExact(dia, new[] { "yyyy-MM-dd", "yyyyMMdd", "yyyy-M-d" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out f);
        }
        private static string C59HoraCorta(int h) { int x = h % 12; if (x == 0) x = 12; return x + (h % 24 < 12 ? " AM" : " PM"); }
        private string C59NocheHoy(RocolaOsC59Pide p)
        {
            DateTime ahora = DateTime.Now;
            string dia = AtraccionSemanaDatos.ClaveDia(ahora);
            List<RocolaOsDiarioNoche.Noche> l = RocolaOsDiarioNoche.Noches();
            RocolaOsDiarioNoche.Noche hoy = l.Find(x => x.Dia == dia) ?? new RocolaOsDiarioNoche.Noche { Dia = dia };
            DateTime f; if (!C59FechaDe(dia, out f)) f = ahora.Date;
            StringBuilder s = new StringBuilder(1500);
            s.Append("\"fecha\":").Append(C59Q(C59Dias[(int)f.DayOfWeek] + " " + f.Day + " de " + C59Meses[f.Month - 1]))
                .Append(",\"canciones\":").Append(hoy.Sonaron).Append(",\"monedas\":").Append(hoy.Monedas).Append(",\"celular\":").Append(hoy.DesdeTel).Append(",\"cortes\":").Append(hoy.Cortes);
            int pico = -1; for (int h = 0; h < 24; h++) if (hoy.Horas[h] > 0 && (pico < 0 || hoy.Horas[h] > hoy.Horas[pico])) pico = h;
            string picoTexto = "";
            if (pico >= 0)
            {
                int sig = (pico + 1) % 24; bool mismo = pico < 12 == sig < 12;
                picoTexto = (mismo ? (pico % 12 == 0 ? 12 : pico % 12).ToString(CultureInfo.InvariantCulture) : C59HoraCorta(pico)) + " a " + C59HoraCorta(sig);
            }
            s.Append(",\"pico\":").Append(C59Q(picoTexto)).Append(",\"horas\":[");
            // de 5 PM a 3 AM, mas cualquier otra hora en que haya sonado algo (en el orden de la noche, que cambia a las 8 AM)
            int n = 0;
            for (int k = 0; k < 24; k++)
            {
                int h = (8 + k) % 24;
                if (!(h >= 17 || h <= 3) && hoy.Horas[h] == 0) continue;
                s.Append(n++ > 0 ? "," : "").Append("[\"").Append(C59HoraCorta(h)).Append("\",").Append(hoy.Horas[h]).Append(']');
            }
            C59ParejasLee();
            C59Parejas pj = c59Parejas.Find(x => x.Dia == dia);
            s.Append("],\"parejas\":{\"si\":").Append(pj != null ? pj.Si : 0).Append(",\"de\":").Append(pj != null ? pj.De : 0).Append(",\"no\":[");
            if (pj != null) for (int i = 0; i < pj.No.Count; i++) s.Append(i > 0 ? "," : "").Append('[').Append(C59Q(pj.No[i][0])).Append(',').Append(C59Q(pj.No[i][1])).Append(']');
            s.Append("]},\"antes\":[");
            l.Sort((a, b) => string.CompareOrdinal(b.Dia, a.Dia));
            int m = 0;
            foreach (RocolaOsDiarioNoche.Noche x in l)
            {
                if (x.Dia == dia || m >= 7) continue;
                string fecha = x.Dia; DateTime d;
                if (C59FechaDe(x.Dia, out d)) fecha = C59Dias[(int)d.DayOfWeek].Substring(0, 3) + " " + d.Day;
                s.Append(m++ > 0 ? "," : "").Append("{\"fecha\":").Append(C59Q(fecha)).Append(",\"canciones\":").Append(x.Sonaron).Append(",\"monedas\":").Append(x.Monedas).Append('}');
            }
            return s.Append(']').ToString();
        }
    }
}
