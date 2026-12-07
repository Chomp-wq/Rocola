// LA ORDEN --prueba-spotify-diario (2-12-2026, paquete D): las cuentas del diario de Spotify (RocolaOs.SpotifyDiario.cs) sin rocola, sin pantalla
// ni Soloist: el dia que cambia a las 8, sumar y volver a leer, 31 dias -> 30, un archivo de antes con menos columnas, una linea rota, el reloj
// malo, la mediana y el maximo entre reinicios, el archivo de verdad en una carpeta aparte y el estado de hoy.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraSpotifyDiarioPrueba()
        {
            RocolaOsOrdenes.Si("--prueba-spotify-diario", RocolaOsSpotifyDiarioPrueba.Corre);
        }
    }

    internal static class RocolaOsSpotifyDiarioPrueba
    {
        internal static int Corre(string[] args)
        {
            int mal = 0;
            Action<bool, string> ok = (c, que) => { Console.WriteLine((c ? "BIEN  " : "MAL   ") + que); if (!c) mal++; };
            string carpeta = Path.Combine(Path.GetTempPath(), "rocola-diario-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(carpeta);
            string ruta = Path.Combine(carpeta, RocolaOsSpotifyDiario.Archivo);
            DateTime ahora = new DateTime(2026, 12, 2, 20, 0, 0);
            RocolaOsSpotifyDiario.RutaPrueba = ruta;
            RocolaOsSpotifyDiario.Ahora = delegate { return ahora; };
            try
            {
                // los nombres de motivo cubren a todos los motivos del nucleo (un motivo nuevo sin nombre saldria «mN», sin romper nada)
                ok(RocolaOsSpotifyDiario.Nombres.Length == RocolaOsSpotifyPeticion.Motivos.Length, "los nombres de motivo del diario son tantos como los del nucleo (" + RocolaOsSpotifyDiario.Nombres.Length + " y " + RocolaOsSpotifyPeticion.Motivos.Length + ")");
                ok(RocolaOsSpotifyDiario.Nombre(RocolaOsSpotifyPeticion.Rechazada) == "rechazada" && RocolaOsSpotifyDiario.Nombre(99) == "m99", "el nombre del motivo Rechazada y uno nuevo desconocido (m99)");

                // el dia cambia a las 8 de la manana
                RocolaOsSpotifyDiario.Reinicia(); RocolaOsSpotifyDiario.CargaTexto("");
                ahora = new DateTime(2026, 12, 3, 7, 59, 0); RocolaOsSpotifyDiario.Pedida();
                ahora = new DateTime(2026, 12, 3, 8, 0, 0); RocolaOsSpotifyDiario.Pedida(); RocolaOsSpotifyDiario.Pedida();
                string t = RocolaOsSpotifyDiario.Texto();
                ok(t.Contains("2026-12-02\t1\t") && t.Contains("2026-12-03\t2\t"), "una pedida de las 7:59 es del dia anterior y las de las 8:00 del nuevo");

                // sumar y volver a leer: lo escrito se lee igual
                RocolaOsSpotifyDiario.Reinicia(); RocolaOsSpotifyDiario.CargaTexto("");
                ahora = new DateTime(2026, 12, 2, 21, 0, 0);
                for (int i = 0; i < 5; i++) RocolaOsSpotifyDiario.Pedida();
                RocolaOsSpotifyDiario.Remata(false, RocolaOsSpotifyPeticion.Termino, true, 300, 1800);
                RocolaOsSpotifyDiario.Remata(false, RocolaOsSpotifyPeticion.Termino, true, 100, 900);
                RocolaOsSpotifyDiario.Remata(false, RocolaOsSpotifyPeticion.Cortada, false, 200, 1000);
                RocolaOsSpotifyDiario.Remata(true, RocolaOsSpotifyPeticion.Rechazada, false, -1, -1);
                RocolaOsSpotifyDiario.Remata(true, RocolaOsSpotifyPeticion.NoEmpezo, false, -1, -1);
                RocolaOsSpotifyDiario.Remata(true, RocolaOsSpotifyPeticion.Rechazada, false, -1, -1);
                RocolaOsSpotifyDiario.NoPedida(); RocolaOsSpotifyDiario.Sustituida(); RocolaOsSpotifyDiario.Sustituida(); RocolaOsSpotifyDiario.AlMp3();
                for (int i = 0; i < 7; i++) RocolaOsSpotifyDiario.Api();
                RocolaOsSpotifyDiario.Api429(); RocolaOsSpotifyDiario.Reinicio();
                // (la 53, A5) la latencia de la API (10 peticiones: 100 a 1000 ms) y de la llave (2: 300 y 500 ms)
                for (int i = 1; i <= 10; i++) RocolaOsSpotifyDiario.Latencia(i * 100, false);
                RocolaOsSpotifyDiario.Latencia(300, true); RocolaOsSpotifyDiario.Latencia(500, true);
                string t1 = RocolaOsSpotifyDiario.Texto();
                string linea = null; foreach (string l in t1.Split('\n')) if (l.StartsWith("2026-12-02\t", StringComparison.Ordinal)) linea = l;
                ok(linea != null && linea == "2026-12-02\t5\t2\t1\t3\tno_empezo=1,rechazada=2\t1\t2\t1\t7\t1\t3\t200\t300\t3\t1000\t1800\t1\t10\t550\t1000\t1000\t2\t400\t500", "la linea del dia con todo lo contado: " + linea);
                RocolaOsSpotifyDiario.Reinicia(); RocolaOsSpotifyDiario.CargaTexto(t1);
                ok(RocolaOsSpotifyDiario.Texto() == t1, "lo que se escribio se lee igual (escribir, leer y volver a escribir da el mismo texto)");

                // 31 dias: quedan 30 (los mas viejos se quitan)
                RocolaOsSpotifyDiario.Reinicia(); RocolaOsSpotifyDiario.CargaTexto("");
                for (int d = 0; d < 31; d++) { ahora = new DateTime(2026, 10, 1, 20, 0, 0).AddDays(d); RocolaOsSpotifyDiario.Pedida(); }
                string t31 = RocolaOsSpotifyDiario.Texto();
                int dias = 0; foreach (string l in t31.Split('\n')) if (l.StartsWith("2026-", StringComparison.Ordinal)) dias++;
                ok(dias == 30 && !t31.Contains("2026-10-01\t") && t31.Contains("2026-10-31\t"), "31 dias: quedan 30 y se quita el mas viejo (" + dias + ")");

                // un archivo de antes con menos columnas, una linea rota, columnas de mas de una version futura y un dia repetido
                string viejo = "# algo\n2026-11-01\t5\t4\n\nesto no es una linea\n2026-11-02\t3\t2\t0\t1\trechazada=1\t0\t0\t0\t0\t0\t0\t0\t0\t0\t0\t0\t0\t0\t0\t0\t0\t0\t0\t0\tFUTURA1\tFUTURA2\n2026-11-03\tx\ty\n";
                RocolaOsSpotifyDiario.Reinicia(); RocolaOsSpotifyDiario.CargaTexto(viejo);
                string tv = RocolaOsSpotifyDiario.Texto();
                ok(RocolaOsSpotifyDiario.Lineas_malas == 1, "una linea rota se salta y se cuenta (" + RocolaOsSpotifyDiario.Lineas_malas + ")");
                ok(tv.Contains("2026-11-01\t5\t4\t0\t0\t-\t"), "una linea con menos columnas: las que faltan valen 0");
                ok(tv.Contains("\tFUTURA1\tFUTURA2\n"), "las columnas de mas de una version futura se conservan tal cual");
                ok(tv.Contains("2026-11-03\t0\t0\t"), "los numeros que no se entienden valen 0 y la linea sigue");
                ahora = new DateTime(2026, 11, 1, 20, 0, 0); RocolaOsSpotifyDiario.Pedida();
                ok(RocolaOsSpotifyDiario.Texto().Contains("2026-11-01\t6\t4\t"), "se suma a un dia que ya estaba en el archivo (5 + 1)");

                // la mediana y el maximo entre reinicios
                RocolaOsSpotifyDiario.Reinicia(); RocolaOsSpotifyDiario.CargaTexto("");
                ahora = new DateTime(2026, 12, 2, 22, 0, 0);
                foreach (int ms in new[] { 100, 900, 200 }) RocolaOsSpotifyDiario.Remata(false, RocolaOsSpotifyPeticion.Termino, true, ms, ms * 10);
                string[] c1 = Columnas(RocolaOsSpotifyDiario.Texto(), "2026-12-02");
                ok(c1[11] == "3" && c1[12] == "200" && c1[13] == "900" && c1[14] == "3" && c1[15] == "2000" && c1[16] == "9000", "mediana y maximo de 3 muestras (silencio 200 y 900; suena 2000 y 9000)");
                string guardado = RocolaOsSpotifyDiario.Texto();
                RocolaOsSpotifyDiario.Reinicia(); RocolaOsSpotifyDiario.CargaTexto(guardado);
                RocolaOsSpotifyDiario.Remata(false, RocolaOsSpotifyPeticion.Termino, true, 5000, 20000);
                string[] c2 = Columnas(RocolaOsSpotifyDiario.Texto(), "2026-12-02");
                ok(c2[11] == "4" && c2[13] == "5000" && c2[16] == "20000", "al reabrir el mismo dia el maximo y el numero de muestras son exactos (4 y 5000)");
                ok(c2[12] == "200", "la mediana sigue siendo la guardada mientras tenga mas muestras que la sesion (200)");
                for (int i = 0; i < 6; i++) RocolaOsSpotifyDiario.Remata(false, RocolaOsSpotifyPeticion.Termino, true, 400, 800);
                string[] c3 = Columnas(RocolaOsSpotifyDiario.Texto(), "2026-12-02");
                ok(c3[11] == "10" && c3[12] == "400", "con mas muestras en la sesion que en lo guardado manda la mediana de la sesion (400 con 7 contra 3)");
                // el tope de muestras en memoria
                RocolaOsSpotifyDiario.Reinicia(); RocolaOsSpotifyDiario.CargaTexto("");
                for (int i = 1; i <= 700; i++) RocolaOsSpotifyDiario.Remata(false, RocolaOsSpotifyPeticion.Termino, true, i, i);
                string[] c4 = Columnas(RocolaOsSpotifyDiario.Texto(), "2026-12-02");
                ok(c4[11] == "700" && c4[13] == "700", "700 muestras: se cuentan todas y el maximo es exacto aunque en memoria solo queden 500");

                // el reloj mal puesto: no se cuenta ni se escribe
                RocolaOsSpotifyDiario.Reinicia(); RocolaOsSpotifyDiario.CargaTexto("2026-11-01\t5\t4\n");
                ahora = new DateTime(1970, 1, 1, 0, 5, 0);
                RocolaOsSpotifyDiario.Pedida(); RocolaOsSpotifyDiario.Remata(false, RocolaOsSpotifyPeticion.Termino, true, 1, 1);
                RocolaOsSpotifyDiario.Guarda();
                ok(!File.Exists(ruta) && RocolaOsSpotifyDiario.Texto().Contains("2026-11-01\t5\t4\t") && !RocolaOsSpotifyDiario.Texto().Contains("1970") && RocolaOsSpotifyDiario.EstadoHoy() == "dia=-\n",
                    "con el reloj en 1970 no se cuenta, no se escribe nada y lo guardado no se toca");

                // el archivo de verdad: sin cuentas no se crea; se escribe solo lo que cambio; se lee con lo de antes
                ahora = new DateTime(2026, 12, 2, 23, 0, 0);
                RocolaOsSpotifyDiario.Reinicia(); RocolaOsSpotifyDiario.Carga(); RocolaOsSpotifyDiario.Guarda();
                ok(!File.Exists(ruta) && RocolaOsSpotifyDiario.Escrituras == 0, "sin nada contado el archivo ni se crea");
                RocolaOsSpotifyDiario.Pedida(); RocolaOsSpotifyDiario.Guarda();
                ok(File.Exists(ruta) && RocolaOsSpotifyDiario.Escrituras == 1 && File.ReadAllText(ruta).Contains("2026-12-02\t1\t"), "con una pedida contada el archivo se crea y trae su linea");
                RocolaOsSpotifyDiario.Guarda();
                ok(RocolaOsSpotifyDiario.Escrituras == 1, "sin cambios no se vuelve a escribir");
                string texto = File.ReadAllText(ruta);
                ok(texto.StartsWith("#", StringComparison.Ordinal) && !texto.Contains("spotify:") && !texto.Contains("http"), "cabecera comentada y solo numeros y nombres de motivo (nada de uris ni direcciones)");
                RocolaOsSpotifyDiario.Reinicia(); RocolaOsSpotifyDiario.Carga(); RocolaOsSpotifyDiario.Pedida(); RocolaOsSpotifyDiario.Guarda();
                ok(File.ReadAllText(ruta).Contains("2026-12-02\t2\t"), "tras reabrir, lo contado se suma a lo guardado (1 + 1)");
                // antes de leer lo de antes no se escribe nunca (se perderian los dias guardados)
                RocolaOsSpotifyDiario.Reinicia(); RocolaOsSpotifyDiario.Pedida(); RocolaOsSpotifyDiario.Guarda();
                ok(RocolaOsSpotifyDiario.Escrituras == 0 && File.ReadAllText(ruta).Contains("2026-12-02\t2\t"), "sin haber leido el archivo no se escribe (no se pisan los dias de antes)");
                RocolaOsSpotifyDiario.Carga(); RocolaOsSpotifyDiario.Guarda();
                ok(File.ReadAllText(ruta).Contains("2026-12-02\t3\t"), "lo contado antes de leer se junta con lo guardado cuando se lee (2 + 1)");

                // el estado de hoy
                string eh = RocolaOsSpotifyDiario.EstadoHoy();
                ok(eh.StartsWith("dia=2026-12-02\n", StringComparison.Ordinal) && eh.Contains("dia_pedidas=3\n") && eh.Contains("dia_motivos=-\n") && eh.Contains("dia_api_429=0\n"), "el estado de hoy lleva «dia=» y las «dia_*»");
                ahora = new DateTime(2026, 12, 3, 9, 0, 0);
                ok(RocolaOsSpotifyDiario.EstadoHoy() == "dia=2026-12-03\n", "al cambiar el dia sin contar nada el estado de hoy sale vacio de cuentas");
            }
            finally
            {
                RocolaOsSpotifyDiario.RutaPrueba = null; RocolaOsSpotifyDiario.Ahora = delegate { return DateTime.Now; }; RocolaOsSpotifyDiario.Reinicia();
                try { Directory.Delete(carpeta, true); } catch { }
            }
            Console.WriteLine(mal == 0 ? "TODO BIEN" : mal + " MAL");
            return mal == 0 ? 0 : 1;
        }
        private static string[] Columnas(string texto, string dia)
        {
            foreach (string l in texto.Split('\n')) if (l.StartsWith(dia + "\t", StringComparison.Ordinal)) return l.Split('\t');
            return new string[20];
        }
    }
}
