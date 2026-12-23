// ROCOLA OS (la 59, clave sono_mal_datos, encendida de fabrica; 0 = «Sono mal» como antes): LO QUE SE JUNTA CON «SONO MAL».
// El boton ya guardaba los ultimos 20 s de sonido (RocolaOs.Telefono55AlgoPaso.cs). Ademas apunta, en palabras sencillas y SIN decir de quien es la culpa: la
// cancion, lo mas fuerte que salio, cuanto recorto la rocola y si actuo la proteccion del tope. El dueno puede oir esa grabacion en su celular (al
// encargado: 403, porque api/sonomal y descarga/sonomal.wav no estan en lo que le toca).
// Para saber lo de los ultimos 20 s, cada segundo (el latido) se apuntan los contadores y lo que suena: nada en el hilo del sonido.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Rocola
{
    public partial class Form1
    {
        private PlayItem sonoMalDe; private string sonoMalNombre = "";
        // lo que suena, en una linea (se arma solo al cambiar de cancion)
        internal string RocolaOsSonoMalCancion()
        {
            PlayItem n = nowPlaying;
            if (ReferenceEquals(n, sonoMalDe)) return sonoMalNombre;
            sonoMalDe = n; sonoMalNombre = "";
            if (n != null)
            {
                string titulo = "", artista = "";
                try
                {
                    if (n.IsVideo) n.TituloArtista(out titulo, out artista);
                    else if (n.Song != null) { titulo = n.Song.Title ?? ""; artista = n.Song.Artist ?? ""; }
                }
                catch { }
                titulo = RocolaOsVida.Limpia(titulo); artista = RocolaOsVida.Limpia(artista);
                if (titulo.Length > 0) sonoMalNombre = "«" + titulo + "»" + (artista.Length > 0 ? " de " + artista : "");
            }
            return sonoMalNombre;
        }
    }

    internal static class RocolaOsSonoMal
    {
        internal const string Clave = "sono_mal_datos";
        internal const string Titulo = "== Sonido, en palabras sencillas";
        internal const string Consejo = "Escúchalo con audífonos: si aquí también raspa, es la canción o la rocola; si no, es el amplificador o la bocina.";
        internal static bool Activa { get { return RocolaOsAlgoPaso.Activa && RocolaOs.AjusteSiNo(Clave); } }
        internal const string ClaveLista = "sono_mal_lista";   // APAGADA hasta que el dueno vea las fotos: las ultimas 5 en «¿Que paso?»

        // una marca por segundo: 21 bastan para «los ultimos 20 s»
        private const int Marcas = 21;
        private static readonly long[] mProt = new long[Marcas], mRec = new long[Marcas], mGol = new long[Marcas];
        private static readonly string[] mCancion = new string[Marcas];
        private static int cuantas;
        internal static void Marca(string cancion)
        {
            int i = cuantas % Marcas;
            mProt[i] = SalidaNueva.ProteccionMuestras; mRec[i] = System.Threading.Interlocked.Read(ref RocolaOsRadio.RecortadasDeTodas); mGol[i] = System.Threading.Interlocked.Read(ref RocolaOsGolpes.RedondeadasDeTodas); mCancion[i] = cancion;
            cuantas++;
        }
        internal static void Borra() { cuantas = 0; Array.Clear(mCancion, 0, Marcas); }

        internal struct Ultimos
        {
            internal long Protegidas, Redondeadas, Golpes;     // muestras en los ultimos 20 s (Redondeadas: la tecnica 1; Golpes: «Golpes sueltos»)
            internal List<string> Canciones;           // de la mas vieja a la de ahora, sin repetir seguidas
        }
        // (hilo de la pantalla, al tocar «Sono mal»)
        internal static Ultimos Lee(string deAhora)
        {
            Ultimos u = new Ultimos { Canciones = new List<string>() };
            int desde = Math.Max(0, cuantas - Marcas);
            if (cuantas > 0)
            {
                u.Protegidas = Math.Max(0, SalidaNueva.ProteccionMuestras - mProt[desde % Marcas]);
                u.Redondeadas = Math.Max(0, System.Threading.Interlocked.Read(ref RocolaOsRadio.RecortadasDeTodas) - mRec[desde % Marcas]);
                u.Golpes = Math.Max(0, System.Threading.Interlocked.Read(ref RocolaOsGolpes.RedondeadasDeTodas) - mGol[desde % Marcas]);
            }
            for (int k = desde; k < cuantas; k++) Suma(u.Canciones, mCancion[k % Marcas]);
            Suma(u.Canciones, deAhora);
            return u;
        }
        private static void Suma(List<string> l, string c) { if (!string.IsNullOrEmpty(c) && (l.Count == 0 || l[l.Count - 1] != c)) l.Add(c); }

        // los renglones que van en el archivo de «Algo pasó» y que el celular ensena. pcm: la grabacion (estereo, 16 bits), n muestras
        internal static string Resumen(Ultimos u, short[] pcm, int n, int volumenDb)
        {
            CultureInfo ci = CultureInfo.InvariantCulture;
            StringBuilder b = new StringBuilder();
            if (u.Canciones == null || u.Canciones.Count == 0) b.Append("Canción: no sonaba ninguna.\n");
            else
            {
                b.Append("Canción: ").Append(u.Canciones[u.Canciones.Count - 1]).Append('\n');
                for (int i = u.Canciones.Count - 2; i >= 0; i--) b.Append("Un poco antes: ").Append(u.Canciones[i]).Append('\n');
            }
            int pico = 0;
            for (int i = 0; pcm != null && i < n; i++) { int a = Math.Abs((int)pcm[i]); if (a > pico) pico = a; }
            if (n <= 0) b.Append("Grabación: no hay (no estaba saliendo sonido).\n");
            else if (pico == 0) b.Append("Lo más fuerte que salió: silencio.\n");
            else b.Append("Lo más fuerte que salió: ").Append((20.0 * Math.Log10(Math.Min(1.0, pico / 32767.0))).ToString("0.0", ci))
                  .Append(" dB (0 es el tope), con el volumen de la rocola en ").Append(volumenDb.ToString(ci)).Append(" dB.\n");
            if (u.Redondeadas == 0 && u.Golpes == 0) b.Append("La rocola no recortó picos.\n");
            if (u.Golpes != 0) b.Append("La rocola redondeó picos («Golpes sueltos»): ").Append(Cuanto(u.Golpes, 1)).Append('\n');
            if (u.Redondeadas != 0) b.Append("La rocola redondeó picos (el recorte suave de «Procesamiento tipo radio»): ").Append(Cuanto(u.Redondeadas, 1)).Append('\n');
            if (u.Protegidas == 0) b.Append("La protección del tope no actuó.\n");
            else b.Append("La protección del tope SÍ actuó: ").Append(Cuanto(u.Protegidas, 2)).Append('\n');
            b.Append(Consejo).Append('\n');
            return b.ToString();
        }
        // muestras (canales: 2 si se contaron las de los dos) -> «en total N milésimas de segundo»
        private static string Cuanto(long muestras, int canales)
        {
            double ms = muestras * 1000.0 / canales / SalidaNueva.Tasa;
            return (ms < 1 ? "menos de una milésima de segundo" : ms.ToString("0", CultureInfo.InvariantCulture) + " milésimas de segundo") + " en total.";
        }

        // ------------------------------------------------------------------ para el celular del dueno (en el hilo del servidor: leer disco)
        internal static bool NombreDeGrabacion(string nombre)
        {
            if (nombre == null || !nombre.StartsWith("algo-paso-", StringComparison.Ordinal) || !nombre.EndsWith("-sono_mal.wav", StringComparison.Ordinal)) return false;
            for (int i = 10; i < nombre.Length - 13; i++) if (!char.IsAsciiDigit(nombre[i]) && nombre[i] != '-') return false;
            return true;
        }
        internal static string Ruta(string nombre)
        {
            if (!NombreDeGrabacion(nombre)) return null;
            string r = Path.Combine(RocolaOsAlgoPaso.Dir, nombre);
            return File.Exists(r) ? r : null;
        }
        // {"lista":[{"f":"...wav","cuando":"22/12 21:42","texto":"..."}]}: las ultimas 5 con grabacion ("todas":1 = la pagina las ensena tambien sin haber apretado)
        internal static string ListaJson()
        {
            StringBuilder b = new StringBuilder("{\"lista\":[");
            try
            {
                string dir = RocolaOsAlgoPaso.Dir;
                string[] t = Directory.Exists(dir) ? Directory.GetFiles(dir, "algo-paso-*-sono_mal.wav") : new string[0];
                Array.Sort(t, StringComparer.Ordinal); Array.Reverse(t);
                int puestas = 0;
                foreach (string w in t)
                {
                    string nombre = Path.GetFileName(w);
                    if (!NombreDeGrabacion(nombre)) continue;
                    if (!File.Exists(Path.ChangeExtension(w, ".txt"))) continue;   // el .txt se escribe al final: sin el todavia se esta guardando
                    DateTime f;
                    string cuando = nombre.Length >= 27 && DateTime.TryParseExact(nombre.Substring(10, 17), "yyyy-MM-dd-HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out f)
                        ? f.ToString("dd/MM HH:mm", CultureInfo.InvariantCulture) : "";
                    if (puestas > 0) b.Append(',');
                    b.Append("{\"f\":").Append(RocolaOsTelefonoServidor.Q(nombre)).Append(",\"cuando\":").Append(RocolaOsTelefonoServidor.Q(cuando))
                     .Append(",\"texto\":").Append(RocolaOsTelefonoServidor.Q(Seccion(Path.ChangeExtension(w, ".txt")))).Append('}');
                    if (++puestas == 5) break;
                }
            }
            catch { }
            return b.Append(RocolaOs.AjusteSiNo(ClaveLista) ? "],\"todas\":1}" : "]}").ToString();
        }
        // los renglones de la seccion «Sonido» del .txt ("" si no la tiene: se guardo con la clave apagada)
        internal static string Seccion(string txt)
        {
            try
            {
                if (!File.Exists(txt)) return "";
                string todo = File.ReadAllText(txt);
                int i = todo.IndexOf(Titulo + "\n", StringComparison.Ordinal);
                if (i < 0) return "";
                i += Titulo.Length + 1;
                int fin = todo.IndexOf("\n\n", i, StringComparison.Ordinal);
                return (fin < 0 ? todo.Substring(i) : todo.Substring(i, fin - i)).TrimEnd();
            }
            catch { return ""; }
        }
    }
}
