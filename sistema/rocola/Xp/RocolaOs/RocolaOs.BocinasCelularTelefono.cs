// ROCOLA OS (la 57, 16-12-2026, pedido del dueno: «lo de corregir las bocinas con el celular también debería poder usarse desde el celular»):
// SUBIR LAS GRABACIONES DEL BARRIDO DESDE EL TELEFONO.
//   POST api/bocinas/grabacion?nombre=ARCHIVO   el archivo en el cuerpo (como api/subir: no se guarda en memoria, se escribe a su ritmo)
//   Va a la carpeta de datos (rocola_bocinas_grabaciones), nunca al disco de la musica. Hasta 8 grabaciones de hasta 200 MB, y queda 1 GB libre de mas.
//   Luego «Leer del celular» (la hoja «Corregir las bocinas con el celular…», en la rocola y en el telefono) las mide como las de la USB;
//   «Olvidar lo leído» tambien las borra. Solo el telefono del dueno (el encargado recibe 403: RocolaOsTelSeguro.LeToca no la deja).
using System;
using System.Globalization;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static partial class RocolaOsTelefonoIdeas
    {
        internal const int GrabacionesMax = 8;
        internal const long GrabacionTope = 200L << 20;
        private static int subiendoGrabacion;
        private static RocolaOsIdeasRespuesta SubeGrabacion(System.Collections.Generic.Dictionary<string, string> q, string quien, Stream cuerpo, long largo, byte[] inicial)
        {
            string v;
            string archivo = q.TryGetValue("nombre", out v) ? v : "";
            archivo = (archivo ?? "").Replace('\\', '/'); archivo = archivo.Substring(archivo.LastIndexOf('/') + 1);
            string ext = Path.GetExtension(archivo).ToLowerInvariant();
            if (Array.IndexOf(RocolaOsBocinasCelular.Extensiones, ext) < 0) return Error(415, "Eso no parece una grabación (sirven WAV, M4A, MP3, OGG, FLAC, 3GP…).", cuerpo, largo, inicial);
            if (largo <= 0) return Error(400, "El archivo está vacío.", cuerpo, largo, inicial);
            if (largo > GrabacionTope) return Error(413, "Esa grabación pesa demasiado (el tope es de " + RocolaOsArchivos.Medida(GrabacionTope) + ").", cuerpo, largo, inicial);
            if (RocolaOsBocinasCelular.Leyendo) return Error(409, "Se están leyendo grabaciones. Espera a que acabe.", cuerpo, largo, inicial);
            // el nombre: solo letras, numeros, punto, guion y guion bajo (lo demas, «_»), corto, con un numero delante para que no se pisen
            StringBuilder b = new StringBuilder();
            foreach (char c in Path.GetFileNameWithoutExtension(archivo)) { if (b.Length >= 40) break; b.Append(char.IsLetterOrDigit(c) && c < 128 || c == '-' || c == '_' ? c : '_'); }
            string limpio = b.Length == 0 ? "grabacion" : b.ToString();
            string dir = RocolaOsBocinasCelular.CarpetaSubidas;
            if (Interlocked.CompareExchange(ref subiendoGrabacion, 1, 0) != 0) return Error(409, "Ya se está subiendo otra grabación. Espera a que acabe.", cuerpo, largo, inicial);
            string parte = null;
            try
            {
                Directory.CreateDirectory(dir);
                int n = 0; foreach (string a in Directory.GetFiles(dir)) if (!a.EndsWith(".parte", StringComparison.Ordinal)) n++; else try { File.Delete(a); } catch { }
                if (n >= GrabacionesMax) return Error(409, "Ya subiste " + GrabacionesMax + " grabaciones. Toca «Olvidar lo leído» para empezar de nuevo.", cuerpo, largo, inicial);
                long libre = RocolaOsArchivos.Libre(dir);
                if (libre >= 0 && libre < largo + (1L << 30)) return Error(507, "No hay sitio en el disco de datos para la grabación.", cuerpo, largo, inicial);
                string final = Path.Combine(dir, (n + 1).ToString("00", CultureInfo.InvariantCulture) + "-" + limpio + ext);
                parte = final + ".parte";
                NetworkStream ns = cuerpo as NetworkStream; if (ns != null) ns.ReadTimeout = 20000;
                long recibidos = 0;
                using (Stream src = new CuerpoLimitado(cuerpo, largo, inicial))
                using (FileStream dst = new FileStream(parte, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16))
                {
                    byte[] buf = new byte[1 << 16];
                    while (true)
                    {
                        int k = src.Read(buf, 0, buf.Length);
                        if (k <= 0) break;
                        dst.Write(buf, 0, k); recibidos += k;
                        Thread.Sleep(0);   // (cediendo: la pantalla y la musica primero)
                    }
                    dst.Flush(true);
                }
                if (recibidos != largo) throw new IOException("la grabación llegó incompleta (" + recibidos + " de " + largo + " bytes)");
                File.Move(parte, final, true); parte = null;
                RocolaOs.Apunta(RocolaOsBocinasCelular.Nombre, "«" + quien + "» subio una grabacion del barrido: " + Path.GetFileName(final) + " (" + RocolaOsArchivos.Medida(largo) + ")");
                return RocolaOsIdeasRespuesta.Json(200, "{\"estado\":\"ok\",\"nombre\":" + RocolaOsTelefonoServidor.Q(Path.GetFileName(final)) + ",\"van\":" + (n + 1) + "}");
            }
            catch (Exception ex)
            {
                RocolaOs.Apunta(RocolaOsBocinasCelular.Nombre, "no se pudo subir una grabacion: " + ex.Message);
                return RocolaOsIdeasRespuesta.Json(500, "{\"error\":" + RocolaOsTelefonoServidor.Q("No se pudo guardar la grabación: " + ex.Message) + "}");
            }
            finally
            {
                if (parte != null) try { File.Delete(parte); } catch { }
                Interlocked.Exchange(ref subiendoGrabacion, 0);
            }
        }
        // cuantas hay subidas (para el texto de la hoja)
        internal static int GrabacionesSubidas()
        {
            try { string d = RocolaOsBocinasCelular.CarpetaSubidas; if (!Directory.Exists(d)) return 0; int n = 0; foreach (string a in Directory.GetFiles(d)) if (!a.EndsWith(".parte", StringComparison.Ordinal)) n++; return n; } catch { return 0; }
        }
    }
}
