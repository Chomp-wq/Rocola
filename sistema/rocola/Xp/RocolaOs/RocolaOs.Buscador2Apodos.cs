// EL BUSCADOR NUEVO, LOS APODOS (B4; Rocola OS, encargo M): lo que la gente escribe por otro nombre («luismi», «juanga», «chente») se cambia por el de
// verdad antes de buscar. La tabla de fabrica (la de maqueta-fuentes/motor.js y los apodos corrientes de la musica en espanol que se saben con certeza)
// y el archivo del dueno rocola_apodos.txt, en la carpeta de datos: «apodo = nombre de verdad», uno por renglon, «#» comenta; se vuelve a leer si cambia
// (a lo mas cada 2 s); si no existe se crea uno de ejemplo, todo comentado. Lo del dueno manda sobre la tabla de fabrica.
// Cambio respecto a motor.js: un apodo que ya es el principio de lo escrito en su forma completa no se aplica otra vez («los tigres del norte» no pasa
// a «los tigres del norte del norte»; «creedence clear» queda como esta).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsBuscador2Apodos
    {
        internal const string Archivo = "rocola_apodos.txt";
        // (apodo, nombre de verdad), ya sin acentos ni signos. El orden cuenta: el primero que casa manda.
        private static readonly string[][] fabrica = new string[][]
        {
            new[] { "luismi", "luis miguel" }, new[] { "el sol de mexico", "luis miguel" },
            new[] { "juanga", "juan gabriel" }, new[] { "el divo de juarez", "juan gabriel" },
            new[] { "chente", "vicente fernandez" }, new[] { "el charro de huentitan", "vicente fernandez" },
            new[] { "el potrillo", "alejandro fernandez" },
            new[] { "el buki", "marco antonio solis" },
            new[] { "el principe de la cancion", "jose jose" },
            new[] { "maicol", "michael" }, new[] { "maikol", "michael" },
            new[] { "los tigres", "los tigres del norte" },
            new[] { "la santanera", "la sonora santanera" }, new[] { "la dinamita", "la sonora dinamita" },
            new[] { "cri cri", "cri cri" }, new[] { "creedence", "creedence clearwater revival" },
            new[] { "el idolo de guamuchil", "pedro infante" },
            new[] { "el rey del bolero ranchero", "javier solis" },
            new[] { "el charro de mexico", "antonio aguilar" },
            new[] { "la diva de la banda", "jenni rivera" },
            new[] { "el rey del pop", "michael jackson" },
            new[] { "la reina del pop", "madonna" },
            new[] { "el rey del rock", "elvis presley" },
            new[] { "la reina del tex mex", "selena" },
            new[] { "los beatles", "the beatles" }, new[] { "los rolling stones", "the rolling stones" },
        };

        private static string[][] usuario = new string[0][];
        private static long sello = long.MinValue; private static long ultimaMirada;
        private static readonly object cerrojo = new object();
        // para las pruebas: sin leer el archivo de la carpeta de datos (se ponen a mano)
        internal static bool SinArchivo;

        // el texto con el apodo aplicado (o el mismo); apodo = el nombre de verdad que se puso
        internal static string Aplica(string texto, out string apodo)
        {
            apodo = null;
            if (string.IsNullOrEmpty(texto)) return texto;
            Mira();
            string[][] u = Volatile.Read(ref usuario);
            string r = Prueba(u, texto, out apodo);
            if (apodo != null) return r;
            return Prueba(fabrica, texto, out apodo);
        }
        private static string Prueba(string[][] tabla, string texto, out string apodo)
        {
            apodo = null;
            for (int i = 0; i < tabla.Length; i++)
            {
                string k = tabla[i][0], v = tabla[i][1];
                if (!(texto == k || texto.StartsWith(k + " ", StringComparison.Ordinal))) continue;
                if (texto != k && v.StartsWith(texto, StringComparison.Ordinal)) continue;     // ya va escribiendo el nombre de verdad
                if (texto == v || texto.StartsWith(v + " ", StringComparison.Ordinal)) continue;   // o ya lo escribio entero
                apodo = v;
                return v + texto.Substring(k.Length);
            }
            return texto;
        }

        // ---------- el archivo del dueno ----------
        private static void Mira()
        {
            if (SinArchivo) return;
            long ahora = Environment.TickCount64;
            if (ahora - Interlocked.Read(ref ultimaMirada) < 2000) return;
            Interlocked.Exchange(ref ultimaMirada, ahora);
            try
            {
                string ruta = RocolaOs.Datos(Archivo);
                FileInfo fi = new FileInfo(ruta);
                long s = fi.Exists ? fi.LastWriteTimeUtc.Ticks ^ (fi.Length << 40) : -1;
                lock (cerrojo)
                {
                    if (s == sello) return;
                    sello = s;
                    string[][] t = fi.Exists ? Lee(File.ReadAllText(ruta, Encoding.UTF8)) : new string[0][];
                    Volatile.Write(ref usuario, t);
                    if (fi.Exists) RocolaOs.Apunta("buscador2", Archivo + ": " + t.Length + " apodos");
                }
            }
            catch (Exception ex) { RocolaOs.Falla("buscador2", "leer " + Archivo, ex); }
        }
        // «apodo = nombre de verdad» (el «#» y lo que sigue se ignoran; los renglones que no valen se saltan)
        internal static string[][] Lee(string texto)
        {
            List<string[]> l = new List<string[]>();
            if (texto == null) return l.ToArray();
            foreach (string r0 in texto.Split('\n'))
            {
                string r = r0; int h = r.IndexOf('#'); if (h >= 0) r = r.Substring(0, h);
                int e = r.IndexOf('=');
                if (e <= 0) continue;
                string k = MotorBusqueda.Normaliza(r.Substring(0, e)), v = MotorBusqueda.Normaliza(r.Substring(e + 1));
                if (k.Length == 0 || v.Length == 0) continue;
                l.Add(new[] { k, v });
            }
            return l.ToArray();
        }
        // para las pruebas: los apodos del dueno puestos a mano
        internal static void PonUsuario(string texto) { Volatile.Write(ref usuario, Lee(texto)); }

        // el archivo de ejemplo (todo comentado), si no hay uno: para que el dueno vea como se escribe
        internal static void CreaEjemplo()
        {
            try
            {
                string ruta = RocolaOs.Datos(Archivo);
                if (File.Exists(ruta)) return;
                Form1.RocolaOsEscribeSeguro(ruta, Ejemplo);
                RocolaOs.Apunta("buscador2", Archivo + " no existia: se creo uno de ejemplo, todo comentado");
            }
            catch (Exception ex) { RocolaOs.Falla("buscador2", "crear " + Archivo, ex); }
        }
        internal const string Ejemplo =
            "# APODOS DEL BUSCADOR: lo que la gente escribe por otro nombre.\n" +
            "# Un renglon por apodo: apodo = nombre de verdad  (sin importar mayusculas ni acentos). Lo que empieza con # no cuenta.\n" +
            "# Lo que pongas aqui manda sobre los apodos que ya trae la rocola. Se lee solo, sin reiniciar.\n" +
            "#\n" +
            "# ejemplos (quita el # del principio para que valgan):\n" +
            "# el rebelde del acordeon = celso pina\n" +
            "# la gran senora = jenni rivera\n" +
            "# los nortenos = los tigres del norte\n";
    }
}
