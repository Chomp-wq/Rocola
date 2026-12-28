// ROCOLA OS (la 55, claude/55-telefono, B29, clave algo_paso, APAGADA de fabrica): «ALGO PASO» DESDE EL TELEFONO.
// Un boton debajo de «Ahora suena» con cuatro opciones de un toque (maquetas-55/b29-*.png): «Se trago una moneda», «Se trabo», «Sono mal» y
// «Otra cosa» (sin escribir nada). Al tocar, la rocola guarda en la carpeta rocola_algo_paso/ de los datos un archivo de texto con lo de esos
// minutos: la hora, el NOMBRE del telefono y lo que se eligio; lo que el telefono veia (lo que suena, la cola y los creditos); /run/rocola-vivo.txt;
// lo ultimo del nucleo (/dev/kmsg, los ultimos 10 min, con el mismo lector de registros que Plataforma/TeclasBitacora.cs) y los ultimos
// 10 min de cada bitacora. Con «Sono mal», ademas, un WAV con los ultimos 20 s de lo que salio al convertidor (RocolaOs.SalidaNuevaAnillo.cs).
// Se guardan como mucho los ultimos 20 (se borra el mas viejo, con su WAV). Entran en lo que se saca con la USB y con el telefono
// (RocolaOsGuardaUsb.Lista). Las llaves nunca: lo que se guarda pasa por el mismo tapado de llaves que la USB y el .zip.
// La orden corre en el hilo de la pantalla (lo que suena, la cola y los creditos se leen ahi, al momento); leer y escribir los archivos va en
// un hilo aparte, para no frenar la pantalla. Uno a la vez: si llega otro mientras se guarda, se contesta que espere.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsAlgoPaso
    {
        internal const string Clave = "algo_paso", Carpeta = "rocola_algo_paso";
        internal const int Maximo = 20, MinutosAtras = 10;
        internal static bool Activa { get { return RocolaOs.Activo && RocolaOs.Encendida(RocolaOsTelefono.Nombre) && RocolaOs.AjusteSiNo(Clave); } }
        internal static string Dir { get { return RocolaOs.Datos(Carpeta); } }

        // los cuatro (la palabra de la orden -> lo que se lee)
        internal static readonly string[] Que = { "moneda", "trabo", "sono_mal", "otra" };
        internal static readonly string[] Texto = { "Se tragó una moneda", "Se trabó", "Sonó mal", "Otra cosa" };

        private static volatile bool guardando;
        private static string ultimo = "";   // «21:42» del ultimo guardado de esta sesion

        // cada latido (hilo de la pantalla): el anillo de 20 s solo existe con la clave encendida
        internal static void Late(Form1 f)
        {
            bool on = Activa;
            if (on && f != null && RocolaOsSonoMal.Activa) RocolaOsSonoMal.Marca(f.RocolaOsSonoMalCancion());   // (la 59) lo de los ultimos 20 s
            if (on && !SalidaNueva.AnilloReservado) SalidaNueva.AnilloReserva();
            else if (!on && SalidaNueva.AnilloReservado) SalidaNueva.AnilloSuelta();
        }

        // lo que se suma al estado: "algoPaso":{...},
        internal static void Estado(StringBuilder b)
        {
            b.Append("\"algoPaso\":{\"on\":true,\"guardando\":").Append(guardando ? "true" : "false").Append(",\"ultimo\":").Append(RocolaOsTelefonoServidor.Q(ultimo))
             .Append(",\"guardados\":").Append(Guardados().ToString(CultureInfo.InvariantCulture)).Append("},");
        }

        // (la 65, D-a1) la cuenta se guarda: el estado del telefono la pide cada segundo o dos en el hilo de la pantalla y leia la carpeta del disco cada vez. Solo cambia al guardar uno
        private static string cuentaDe; private static int cuenta, guardadas;
        internal static int Guardados()
        {
            string dir = Dir; if (Volatile.Read(ref cuentaDe) == dir) return cuenta;
            int v = Volatile.Read(ref guardadas);
            try { cuenta = Directory.Exists(dir) ? Directory.GetFiles(dir, "algo-paso-*.txt").Length : 0; if (v == Volatile.Read(ref guardadas)) Volatile.Write(ref cuentaDe, dir); return cuenta; } catch { return 0; }
        }

        // la orden (hilo de la pantalla). cuerpo: lo que el telefono veia (el estado sin el envoltorio). Devuelve el mensaje de error o null; hora: «21:42»
        internal static string Orden(string nombre, Dictionary<string, string> q, string cuerpo, Form1 f, out string hora)
        {
            hora = null;
            string que; q.TryGetValue("que", out que);
            int i = Array.IndexOf(Que, que ?? "");
            if (i < 0) return "No sé qué pasó: elige una de las cuatro.";
            if (guardando) return "Todavía estoy guardando lo anterior; prueba en unos segundos.";
            guardando = true;
            DateTime ahora = DateTime.Now;
            hora = ahora.ToString("HH:mm", CultureInfo.InvariantCulture);
            string vivo = null;
            try { string r = RocolaOs.Run("rocola-vivo.txt"); if (File.Exists(r)) vivo = File.ReadAllText(r); } catch (Exception ex) { vivo = "(no se pudo leer: " + ex.Message + ")"; }
            RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«Algo pasó» desde el telefono «" + nombre + "»: " + Texto[i] + " (se guarda lo de los ultimos " + MinutosAtras + " min" + (i == 2 ? " y los ultimos 20 s de sonido" : "") + ")");
            string h = hora;
            RocolaOsSonoMal.Ultimos? datos = i == 2 && RocolaOsSonoMal.Activa ? RocolaOsSonoMal.Lee(f != null ? f.RocolaOsSonoMalCancion() : null) : (RocolaOsSonoMal.Ultimos?)null;
            int vol = SalidaNueva.VolumenDb;
            Thread t = new Thread(delegate ()
            {
                try { Guarda(ahora, nombre, i, cuerpo, vivo, datos, vol); ultimo = h; }
                catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "«Algo pasó»: guardar", ex); }
                finally { guardando = false; }
            }) { IsBackground = true, Name = "algo paso: guarda", Priority = ThreadPriority.BelowNormal };
            t.Start();
            return null;
        }

        // ------------------------------------------------------------------ guardar (en su hilo)
        internal static void Guarda(DateTime ahora, string nombre, int i, string cuerpo, string vivo) { Guarda(ahora, nombre, i, cuerpo, vivo, null, 0); }
        internal static void Guarda(DateTime ahora, string nombre, int i, string cuerpo, string vivo, RocolaOsSonoMal.Ultimos? datos, int volumenDb)
        {
            string dir = Dir; Directory.CreateDirectory(dir);
            string bas = "algo-paso-" + ahora.ToString("yyyy-MM-dd-HHmmss", CultureInfo.InvariantCulture) + "-" + Que[i];
            StringBuilder sb = new StringBuilder(64 * 1024);
            sb.Append("ALGO PASO - lo apunto un telefono enlazado\n")
              .Append("Hora: ").Append(ahora.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)).Append('\n')
              .Append("Telefono: ").Append(nombre).Append('\n')
              .Append("Que paso: ").Append(Texto[i]).Append('\n');
            // el sonido primero (lo mas nuevo: el anillo sigue llenandose mientras se leen los archivos)
            if (i == 2)
            {
                short[] pcm; int n = SalidaNueva.AnilloCopia(out pcm);
                if (n > 0)
                {
                    string wav = Path.Combine(dir, bas + ".wav");
                    EscribeWav(wav, pcm, n);
                    sb.Append("Sonido: ").Append(Path.GetFileName(wav)).Append(" (los ultimos ").Append((n / 2 / (double)SalidaNueva.Tasa).ToString("0.0", CultureInfo.InvariantCulture))
                      .Append(" s de lo que salio al convertidor: 44 100 Hz, estereo, 16 bits)\n");
                }
                else sb.Append("Sonido: no hay (la salida nueva no estaba sonando por la tarjeta, o un video la tenia)\n");
                if (datos.HasValue) sb.Append('\n').Append(RocolaOsSonoMal.Titulo).Append('\n').Append(RocolaOsSonoMal.Resumen(datos.Value, pcm, n, volumenDb));
            }
            sb.Append('\n');
            sb.Append("== Lo que veia el telefono (lo que suena, la cola y los creditos)\n").Append(cuerpo ?? "").Append("\n\n");
            sb.Append("== /run/rocola-vivo.txt\n").Append(vivo ?? "(no estaba)\n").Append('\n');
            sb.Append("== El nucleo (/dev/kmsg, los ultimos ").Append(MinutosAtras).Append(" min)\n");
            Nucleo(sb, MinutosAtras * 60.0); sb.Append('\n');
            DateTime desde = ahora.AddMinutes(-MinutosAtras);
            foreach (string[] b in Bitacoras())
            {
                if (b[0] == null || !File.Exists(b[0])) continue;
                sb.Append("== ").Append(b[1]).Append(" (los ultimos ").Append(MinutosAtras).Append(" min)\n");
                Ultimos(sb, b[0], desde); sb.Append('\n');
            }
            int tap;
            byte[] todo = RocolaOsGuardaUsb.Redacta(new UTF8Encoding(false).GetBytes(sb.ToString()), RocolaOsGuardaUsb.ValoresSecretos(), out tap);
            RocolaOsTelefonoIdeas.EscribeAtomico(Path.Combine(dir, bas + ".txt"), new UTF8Encoding(false).GetString(todo));
            Recorta(dir); Interlocked.Increment(ref guardadas); Volatile.Write(ref cuentaDe, null);   // (se cuenta otra vez)
            RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«Algo pasó» guardado: " + bas + ".txt" + (i == 2 && File.Exists(Path.Combine(dir, bas + ".wav")) ? " y su .wav" : "") + (tap > 0 ? " (" + tap + " llave(s) tapadas)" : ""));
        }

        // las bitacoras: {ruta, nombre}
        private static List<string[]> Bitacoras()
        {
            List<string[]> l = new List<string[]>();
            foreach (string n in new[] { "rocola_os_bitacora.txt.1", "rocola_os_bitacora.txt", "rocola_error.txt.1", "rocola_error.txt", "rocola.txt", "rocola_actualizaciones.txt", "rocola_spotify.txt" })
            {
                string a = Path.Combine(RocolaOsGuardaUsb.DatosXp, n);
                if (n == "rocola_actualizaciones.txt") { try { a = RocolaOsGuardaUsb.BuscaDelSistema(n) ?? a; } catch { } }   // (la 59: la del sistema primero)
                else if (!File.Exists(a)) { try { string b = Path.Combine(RocolaOsGuardaUsb.DatosRaiz, n); if (File.Exists(b)) a = b; } catch { } }
                l.Add(new[] { a, n });
            }
            l.Add(new[] { RocolaOs.Run("rocola-vigilante.txt"), "rocola-vigilante.txt (/run)" });
            return l;
        }

        // los renglones con fecha («2026-12-15 21:40:03 ...») de desde en adelante, y los que les siguen sin fecha; si el archivo no lleva
        // fechas, sus ultimos 80 renglones
        internal static void Ultimos(StringBuilder sb, string ruta, DateTime desde)
        {
            string texto;
            try { texto = new UTF8Encoding(false).GetString(RocolaOsGuardaUsb.LeeFinal(ruta, 2L * 1024 * 1024)); }
            catch (Exception ex) { sb.Append("(no se pudo leer: ").Append(ex.Message).Append(")\n"); return; }
            string[] r = texto.Split('\n');
            bool alguna = false, dentro = false; int puestos = 0;
            foreach (string ln in r)
            {
                DateTime f;
                if (ln.Length >= 19 && DateTime.TryParseExact(ln.Substring(0, 19), "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out f)) { alguna = true; dentro = f >= desde; }
                if (dentro && ln.Length > 0) { sb.Append(ln).Append('\n'); puestos++; }
            }
            if (!alguna)
            {
                int ini = Math.Max(0, r.Length - 81);
                for (int k = ini; k < r.Length; k++) if (r[k].Length > 0) { sb.Append(r[k]).Append('\n'); puestos++; }
            }
            if (puestos == 0) sb.Append("(nada en esos minutos)\n");
        }

        // ------------------------------------------------------------------ el nucleo: /dev/kmsg desde el principio de lo que guarda, sin esperar
        [DllImport("libc", EntryPoint = "open", SetLastError = true)] private static extern int abre(string ruta, int banderas);
        [DllImport("libc", EntryPoint = "read", SetLastError = true)] private static extern IntPtr lee(int fd, byte[] datos, UIntPtr cuantos);
        [DllImport("libc", EntryPoint = "close")] private static extern int cierra(int fd);
        internal static string RutaKmsg = "/dev/kmsg";   // (pruebas: otro archivo con registros del mismo formato)

        internal static void Nucleo(StringBuilder sb, double segundosAtras)
        {
            double ahora = 0;
            try { string u = File.ReadAllText("/proc/uptime"); ahora = double.Parse(u.Substring(0, u.IndexOf(' ')), CultureInfo.InvariantCulture); } catch { }
            int fd = abre(RutaKmsg, 0x800);   // O_RDONLY | O_NONBLOCK: lee lo que hay y no espera lo que venga
            if (fd < 0) { sb.Append("(no se pudo abrir ").Append(RutaKmsg).Append(": error ").Append(Marshal.GetLastWin32Error().ToString(CultureInfo.InvariantCulture)).Append(")\n"); return; }
            int puestos = 0;
            try
            {
                byte[] b = new byte[8192];
                for (int vueltas = 0; vueltas < 100000; vueltas++)
                {
                    long n = (long)lee(fd, b, (UIntPtr)(uint)b.Length);
                    if (n < 0) { int err = Marshal.GetLastWin32Error(); if (err == 32 || err == 4) continue; break; }   // EPIPE (se pisaron registros), EINTR; EAGAIN: ya no hay mas
                    if (n == 0) break;
                    string reg = Encoding.UTF8.GetString(b, 0, (int)n);
                    double s;
                    string usb = TeclasBitacora.Filtra(reg, out s);   // (el lector de Plataforma/TeclasBitacora.cs: los segundos del registro y si habla de USB, HID o input)
                    if (ahora > 0 && s < ahora - segundosAtras) continue;
                    int pc = reg.IndexOf(';');
                    if (pc < 0) continue;
                    int fin = reg.IndexOf('\n', pc);
                    string msg = (fin < 0 ? reg.Substring(pc + 1) : reg.Substring(pc + 1, fin - pc - 1)).TrimEnd();
                    sb.Append('[').Append(s.ToString("0.000", CultureInfo.InvariantCulture)).Append("] ").Append(usb != null ? "(usb) " : "").Append(msg).Append('\n');
                    if (++puestos >= 4000) { sb.Append("(y mas: se corta aqui)\n"); break; }
                }
            }
            finally { cierra(fd); }
            if (puestos == 0) sb.Append("(nada en esos minutos)\n");
        }

        // ------------------------------------------------------------------ el WAV y el tope de 20
        internal static void EscribeWav(string ruta, short[] pcm, int n)
        {
            int datos = n * 2;
            byte[] b = new byte[44 + datos];
            void U32(int o, int v) { b[o] = (byte)v; b[o + 1] = (byte)(v >> 8); b[o + 2] = (byte)(v >> 16); b[o + 3] = (byte)(v >> 24); }
            void U16(int o, int v) { b[o] = (byte)v; b[o + 1] = (byte)(v >> 8); }
            Encoding.ASCII.GetBytes("RIFF").CopyTo(b, 0); U32(4, 36 + datos); Encoding.ASCII.GetBytes("WAVEfmt ").CopyTo(b, 8);
            U32(16, 16); U16(20, 1); U16(22, 2); U32(24, SalidaNueva.Tasa); U32(28, SalidaNueva.Tasa * 4); U16(32, 4); U16(34, 16);
            Encoding.ASCII.GetBytes("data").CopyTo(b, 36); U32(40, datos);
            Buffer.BlockCopy(pcm, 0, b, 44, datos);
            string tmp = ruta + ".tmp";
            using (FileStream f = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 65536)) { f.Write(b, 0, b.Length); f.Flush(true); }
            File.Move(tmp, ruta, true);
        }

        private static void Recorta(string dir)
        {
            string[] t = Directory.GetFiles(dir, "algo-paso-*.txt");
            if (t.Length <= Maximo) return;
            Array.Sort(t, StringComparer.Ordinal);   // (el nombre lleva la fecha: el menor es el mas viejo)
            for (int k = 0; k < t.Length - Maximo; k++)
            {
                try { File.Delete(t[k]); } catch { }
                try { string w = Path.ChangeExtension(t[k], ".wav"); if (File.Exists(w)) File.Delete(w); } catch { }
            }
        }

        // lo que se saca con la USB y con el telefono: lo mas nuevo primero
        internal static void PonEnLista(List<RocolaOsGuardaUsb.Item> l)
        {
            try
            {
                string dir = Dir;
                if (!Directory.Exists(dir)) return;
                string[] t = Directory.GetFiles(dir, "algo-paso-*");
                Array.Sort(t, StringComparer.Ordinal); Array.Reverse(t);
                foreach (string f in t)
                {
                    if (f.EndsWith(".tmp", StringComparison.Ordinal)) continue;
                    bool wav = f.EndsWith(".wav", StringComparison.Ordinal);
                    l.Add(new RocolaOsGuardaUsb.Item { Nombre = Path.GetFileName(f), Ruta = f, Que = wav ? "«Algo pasó» desde un telefono: los ultimos 20 s de sonido" : "«Algo pasó» desde un telefono: lo de esos minutos" });
                }
            }
            catch { }
        }
    }
}
