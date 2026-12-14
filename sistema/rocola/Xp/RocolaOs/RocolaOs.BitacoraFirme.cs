// LA 55, B1 (14-12-2026): LA BITACORA NO PIERDE LO ULTIMO EN UN APAGON.
//
// POR QUE: en la bitacora del bar del 6-12-2026 (sacada el 7-12) despues de las 20:03 hay 419 bytes en cero y nada hasta las 23:44: lo escrito
// se quedo en la memoria del sistema y un apagon se lo llevo (el archivo ya decia que media mas, pero sus datos no habian llegado al disco). Eran
// casi 4 horas perdidas, justo lo que hacia falta para saber que paso (tambien con las monedas que se traga: AGENTS.md, la pista (d)).
//
// QUE HACE (g1204, en Bitacora.Pega de Codigo/MedidasBitacora.cs; vale para rocola_os_bitacora.txt, rocola_diagnostico.txt, rocola_error.txt y
// rocola_incompatibles.txt, todo lo que pasa por Bitacora):
//   - pega el texto como File.AppendAllText (UTF-8 sin marca, el archivo se crea si falta, lanza lo mismo: Pega reintenta si esta ocupado);
//   - lo manda al disco (fsync) como mucho cada CadaMs (5 s) por archivo, y en el acto lo importante (todo rocola_error.txt y los «FALLO» de la
//     bitacora). Lo que se escribe antes de cumplirse los 5 s queda apuntado y un reloj de un solo disparo lo manda al disco cuando se cumplen:
//     en un apagon se pierden como mucho unos 5 s, no horas. Sin escrituras, el reloj no despierta (B14: menos despertares de fondo);
//   - la primera vez de cada sesion que escribe en un archivo mira si acaba en ceros (el rastro de un apagon de antes): los quita y deja un
//     renglon que lo dice, para que al leerla no haya un hueco de ceros y se sepa que ahi hubo un apagon.
// Nada cambia en lo que se ve ni en lo que se oye. La prueba: `rocola-xp --prueba-bitacora-firme` (RocolaOs.BitacoraFirmePrueba.cs).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsBitacoraFirme
    {
        internal static int CadaMs = 5000;   // (la prueba lo baja)
        internal const int MiraCerosBytes = 65536;
        private static readonly object cerrojo = new object();
        private static readonly Dictionary<string, long> ultimoFirme = new Dictionary<string, long>(StringComparer.Ordinal);
        private static readonly HashSet<string> sucios = new HashSet<string>(StringComparer.Ordinal);
        private static readonly HashSet<string> revisados = new HashSet<string>(StringComparer.Ordinal);
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);
        private static Timer reloj;
        private static bool relojPuesto;
        internal static int Firmes, CerosQuitados;   // (para la prueba) cuantas veces se mando al disco y cuantos bytes en cero se quitaron

        // g1204: en vez de File.AppendAllText(ruta, texto).
        internal static void Pega(string ruta, string texto)
        {
            string antes = MiraCeros(ruta, texto);
            byte[] b = Utf8.GetBytes(antes + texto);
            bool ahora = Importante(ruta, texto) || Vencido(ruta);
            using (FileStream fs = new FileStream(ruta, FileMode.Append, FileAccess.Write, FileShare.Read))
            {
                fs.Write(b, 0, b.Length);
                if (ahora) fs.Flush(true);   // (en Linux: fsync)
            }
            if (ahora) Firmado(ruta, true); else Pendiente(ruta);
        }

        private static bool Importante(string ruta, string texto)
        {
            return ruta.EndsWith("rocola_error.txt", StringComparison.OrdinalIgnoreCase) || texto.IndexOf("FALLO", StringComparison.Ordinal) >= 0;
        }

        private static bool Vencido(string ruta)
        {
            lock (cerrojo)
            {
                long t;
                return !ultimoFirme.TryGetValue(ruta, out t) || Environment.TickCount64 - t >= CadaMs;
            }
        }

        // quitarSucio: solo desde Pega (tiene el archivo y acaba de escribir); el reloj no lo quita, por si se escribio otra vez mientras mandaba
        private static void Firmado(string ruta, bool quitarSucio)
        {
            lock (cerrojo) { ultimoFirme[ruta] = Environment.TickCount64; if (quitarSucio) sucios.Remove(ruta); Firmes++; }
        }

        private static void Pendiente(string ruta)
        {
            lock (cerrojo)
            {
                sucios.Add(ruta);
                if (relojPuesto) return;
                relojPuesto = true;
                long t; int falta = CadaMs;
                if (ultimoFirme.TryGetValue(ruta, out t)) falta = (int)Math.Max(50, Math.Min(CadaMs, CadaMs - (Environment.TickCount64 - t)));
                if (reloj == null) reloj = new Timer(Dispara, null, falta, Timeout.Infinite);
                else reloj.Change(falta, Timeout.Infinite);
            }
        }

        // El reloj (un disparo): manda al disco lo que quedo escrito sin mandar.
        private static void Dispara(object nada)
        {
            string[] lista;
            lock (cerrojo) { lista = new string[sucios.Count]; sucios.CopyTo(lista); sucios.Clear(); relojPuesto = false; }
            foreach (string ruta in lista)
            {
                try
                {
                    using (FileStream fs = new FileStream(ruta, FileMode.Open, FileAccess.Write, FileShare.ReadWrite)) fs.Flush(true);
                    Firmado(ruta, false);
                }
                catch { }   // (el archivo se borro por su tope o el disco fallo: lo siguiente que se escriba lo intenta otra vez)
            }
        }

        // La primera vez de la sesion en cada archivo: si acaba en ceros, se cortan y se dice. Devuelve el renglon que va antes del texto ("" si nada).
        private static string MiraCeros(string ruta, string texto)
        {
            lock (cerrojo) { if (!revisados.Add(ruta)) return ""; }
            try
            {
                long ceros = 0, largo; bool saltoAntes;
                using (FileStream fs = new FileStream(ruta, FileMode.Open, FileAccess.ReadWrite, FileShare.Read))
                {
                    largo = fs.Length;
                    if (largo == 0) return "";
                    int n = (int)Math.Min(MiraCerosBytes, largo);
                    byte[] cola = new byte[n];
                    fs.Position = largo - n;
                    int leidos = 0, r;
                    while (leidos < n && (r = fs.Read(cola, leidos, n - leidos)) > 0) leidos += r;
                    if (leidos != n) return "";
                    for (int i = n - 1; i >= 0 && cola[i] == 0; i--) ceros++;
                    if (ceros == 0) return "";
                    long queda = n - ceros - 1;   // el ultimo byte bueno dentro de lo leido (-1: no cupo)
                    saltoAntes = largo - ceros == 0 || (queda >= 0 && cola[queda] == (byte)'\n');
                    fs.SetLength(largo - ceros);
                    fs.Flush(true);
                }
                lock (cerrojo) CerosQuitados += (int)ceros;
                string fin = texto.EndsWith("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
                return (saltoAntes ? "" : fin) + "(" + ceros + " bytes en cero al final de esta bitacora, ya quitados: lo ultimo que se escribio antes de un apagon no llego al disco"
                    + (ceros >= MiraCerosBytes ? "; quiza habia mas antes" : "") + ")" + fin;
            }
            catch (FileNotFoundException) { return ""; }
            catch (DirectoryNotFoundException) { return ""; }
            catch { return ""; }
        }

        // (para la prueba) olvida lo de la sesion
        internal static void Reinicia()
        {
            lock (cerrojo)
            {
                ultimoFirme.Clear(); sucios.Clear(); revisados.Clear(); Firmes = 0; CerosQuitados = 0;
                if (reloj != null) reloj.Change(Timeout.Infinite, Timeout.Infinite);
                relojPuesto = false;
            }
        }
        internal static int Sucios { get { lock (cerrojo) return sucios.Count; } }
    }
}
