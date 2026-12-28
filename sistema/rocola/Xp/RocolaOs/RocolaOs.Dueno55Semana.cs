// LA 55, X8 (15-12-2026): «LA SEMANA» EN EL TELEFONO (Y mas -> La semana; la maqueta x8-semana*.png): las monedas de la semana, de LUNES A
// DOMINGO, contra la semana pasada; por dia (barras pareadas) y por hora (la hora pico). Sin lo mas pedido: solo conteos de monedas.
//   - POR DIA: las monedas del diario de la noche (RocolaOsDiarioNoche, rocola_diario_noche.txt: las de statsCoins de XP, las mismas del corte
//     de caja). El «dia» es el de la noche (ClaveDia: las 2 de la manana del sabado son del viernes), como el diario.
//   - POR HORA: el diario no las guarda por hora (sus horas son canciones), asi que hay una tabla propia de SOLO NUMEROS, rocola_semana_monedas.txt
//     («D|AAAA-MM-DD|h0,...,h23», 35 noches), que se llena con la misma regla que el diario (el aumento de statsCoins cada segundo; un salto de
//     mas de 20 no son monedas). Se llena solo con «telefono_semana» encendida.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsSemanaMonedas
    {
        internal const string Archivo = "rocola_semana_monedas.txt", Cabecera = "ROCOLA-SEMANA-MONEDAS v1";
        internal const int Noches = 35;
        private static readonly object cj = new object();
        private static readonly SortedDictionary<string, int[]> dias = new SortedDictionary<string, int[]>(StringComparer.Ordinal);
        private static bool cargado, sucio;
        private static readonly RocolaOsNoPisa lectura = new RocolaOsNoPisa(RocolaOsDueno.Bitacora);   // (la 65, K-1)
        internal static string CarpetaPrueba;
        private static string Ruta { get { return CarpetaPrueba != null ? Path.Combine(CarpetaPrueba, Archivo) : RocolaOsDueno.Datos(Archivo); } }

        private static void Carga()
        {
            if (!lectura.Toca(cargado)) return; cargado = true;
            try
            {
                string[] ls = lectura.Lee(Ruta);
                if (ls.Length == 0 || ls[0] != Cabecera) return;
                foreach (string l in ls)
                {
                    string[] c = l.Split('|'); DateTime d;
                    if (c.Length < 3 || c[0] != "D" || !DateTime.TryParseExact(c[1], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) continue;
                    int[] h = new int[24]; string[] p = c[2].Split(',');
                    for (int i = 0; i < 24 && i < p.Length; i++) { int x; if (int.TryParse(p[i], NumberStyles.None, CultureInfo.InvariantCulture, out x)) h[i] = Math.Min(x, 100000); }
                    int[] v; if (dias.TryGetValue(c[1], out v)) for (int i = 0; i < 24; i++) h[i] += v[i];   // (la 65, K-1: lo contado mientras no se podia leer)
                    dias[c[1]] = h;
                }
            }
            catch { }
        }
        internal static void ReiniciaParaPrueba(string carpeta) { lock (cj) { CarpetaPrueba = carpeta; dias.Clear(); cargado = false; sucio = false; lectura.Reinicia(); } }

        internal static void Moneda(DateTime t, int n)
        {
            if (t.Year < 2026 || n <= 0) return;
            lock (cj)
            {
                Carga();
                string k = AtraccionSemanaDatos.ClaveDia(t);
                int[] h; if (!dias.TryGetValue(k, out h)) { h = new int[24]; dias[k] = h; while (dias.Count > Noches) { foreach (string v in dias.Keys) { dias.Remove(v); break; } } }
                h[t.Hour] += n; sucio = true;
            }
        }
        // con la cola de la rocola la escritura va detras; sin ella (al cerrar) se escribe aqui mismo, como siempre
        internal static void Guarda(bool ya, Action<Action> cola = null)
        {
            string texto;
            lock (cj)
            {
                if (!sucio) return;
                if (lectura.Mala) { Carga(); if (!lectura.Aparta(Ruta)) return; }   // (la 65, K-1: sin haber leido lo de antes no se guarda encima; se perdian 35 noches)
                sucio = false;
                StringBuilder b = new StringBuilder(Cabecera + "\n");
                foreach (KeyValuePair<string, int[]> kv in dias)
                {
                    b.Append("D|").Append(kv.Key).Append('|');
                    for (int i = 0; i < 24; i++) b.Append(i > 0 ? "," : "").Append(kv.Value[i].ToString(CultureInfo.InvariantCulture));
                    b.Append('\n');
                }
                texto = b.ToString();
            }
            string ruta = Ruta;
            RocolaOsEscribeDetras.Guarda(ya ? null : cola, ruta, () => RocolaOsDueno.Escribe(ruta, texto),
                ex => { lock (cj) sucio = true; RocolaOs.Falla(RocolaOsDueno.Bitacora, "guardar las monedas por hora", ex); });
        }
        internal static int[] Horas(string dia) { lock (cj) { Carga(); int[] h; return dias.TryGetValue(dia, out h) ? (int[])h.Clone() : null; } }

        private static readonly string[] nombreDia = { "lunes", "martes", "miércoles", "jueves", "viernes", "sábado", "domingo" };
        private static readonly string[] letra = { "L", "M", "X", "J", "V", "S", "D" };

        // EL RESUMEN para la pagina (JSON): 'porDia' (noche -> monedas, del diario) y 'horas' (de la tabla propia)
        internal static string Json(DateTime ahora, Dictionary<string, int> porDia)
        {
            DateTime hoy = DateTime.ParseExact(AtraccionSemanaDatos.ClaveDia(ahora), "yyyy-MM-dd", CultureInfo.InvariantCulture);
            int dow = ((int)hoy.DayOfWeek + 6) % 7;   // lunes = 0
            DateTime lunes = hoy.AddDays(-dow), lunesPasado = lunes.AddDays(-7);
            int[] esta = new int[7], pasada = new int[7]; int[] horas = new int[24];
            for (int i = 0; i < 7; i++)
            {
                int v;
                if (porDia.TryGetValue(RocolaOsDueno.Dia(lunes.AddDays(i)), out v)) esta[i] = v;
                if (porDia.TryGetValue(RocolaOsDueno.Dia(lunesPasado.AddDays(i)), out v)) pasada[i] = v;
                int[] h = Horas(RocolaOsDueno.Dia(lunes.AddDays(i)));
                if (h != null) for (int j = 0; j < 24; j++) horas[j] += h[j];
            }
            int te = 0, tp = 0, fuerte = -1;
            for (int i = 0; i < 7; i++) { te += esta[i]; tp += pasada[i]; if (esta[i] > 0 && (fuerte < 0 || esta[i] > esta[fuerte])) fuerte = i; }
            DateTime domingo = lunes.AddDays(6);
            string rango = "Del lunes " + lunes.Day + (lunes.Month != domingo.Month ? " de " + RocolaOsDueno.Mes(lunes.Month) : "") + " al domingo " + domingo.Day + " de " + RocolaOsDueno.Mes(domingo.Month) + ", contra la semana de antes.";
            StringBuilder b = new StringBuilder(800);
            b.Append("{\"rango\":").Append(RocolaOsTelefonoServidor.Q(rango)).Append(",\"total\":").Append(te).Append(",\"pasada\":").Append(tp);
            string dif = "";
            if (tp > 0 || te > 0) { int d = te - tp; dif = (d >= 0 ? "+" : "−") + Math.Abs(d) + (tp > 0 ? " · " + (d >= 0 ? "+" : "−") + Math.Abs((int)Math.Round(d * 100.0 / tp)) + " %" : ""); }
            b.Append(",\"dif\":").Append(RocolaOsTelefonoServidor.Q(dif)).Append(",\"sube\":").Append(te >= tp ? "true" : "false");
            b.Append(",\"dias\":[");
            for (int i = 0; i < 7; i++) b.Append(i > 0 ? "," : "").Append("{\"l\":\"").Append(letra[i]).Append("\",\"a\":").Append(esta[i]).Append(",\"p\":").Append(pasada[i]).Append(",\"hoy\":").Append(i == dow ? "true" : "false").Append('}');
            b.Append("],\"fuerte\":").Append(RocolaOsTelefonoServidor.Q(fuerte < 0 ? "" : nombreDia[fuerte] + " (" + esta[fuerte] + ")"));
            // las horas en el orden de la noche (de las 8 de la manana a las 7), solo de la primera a la ultima con monedas
            int[] orden = new int[24]; for (int i = 0; i < 24; i++) orden[i] = (i + 8) % 24;
            int ini = -1, fin = -1, pico = -1;
            for (int i = 0; i < 24; i++) if (horas[orden[i]] > 0) { if (ini < 0) ini = i; fin = i; if (pico < 0 || horas[orden[i]] > horas[pico]) pico = orden[i]; }
            b.Append(",\"horas\":[");
            if (ini >= 0) for (int i = ini; i <= fin; i++) b.Append(i > ini ? "," : "").Append("{\"h\":").Append(orden[i]).Append(",\"n\":").Append(horas[orden[i]]).Append(",\"pico\":").Append(orden[i] == pico ? "true" : "false").Append('}');
            b.Append("],\"pico\":").Append(RocolaOsTelefonoServidor.Q(pico < 0 ? "" : pico.ToString("00", CultureInfo.InvariantCulture) + ":00 a " + ((pico + 1) % 24).ToString("00", CultureInfo.InvariantCulture) + ":00"))
             .Append(",\"picoN\":").Append(pico < 0 ? 0 : horas[pico]).Append('}');
            return b.ToString();
        }
        internal static Dictionary<string, int> DelDiario()
        {
            Dictionary<string, int> d = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (RocolaOsDiarioNoche.Noche n in RocolaOsDiarioNoche.Noches()) d[n.Dia] = n.Monedas;
            return d;
        }
    }

    public partial class Form1
    {
        private long duenoMonedas = -1; private long duenoSemanaGuardadoMs;
        private void RocolaOsDuenoSemanaLatido()
        {
            long mc = statsCoins;
            if (RocolaOsDueno.Semana && duenoMonedas >= 0 && mc > duenoMonedas && mc - duenoMonedas <= 20) RocolaOsSemanaMonedas.Moneda(DateTime.Now, (int)(mc - duenoMonedas));
            duenoMonedas = mc;
            long t = Environment.TickCount64;
            if (t - duenoSemanaGuardadoMs > 60000) { duenoSemanaGuardadoMs = t; RocolaOsSemanaMonedas.Guarda(false, RocolaOsGuardaDetras); }
        }
        private void RocolaOsDuenoSemanaGuarda() { RocolaOsSemanaMonedas.Guarda(true); }
    }
}
