// LA LETRA A TIEMPO CON IA (la 64, 26-12-2026; decision del dueno: usar la IA de licencia MIT que ya se probo fuera). La IA es un programa aparte,
// `rocola-letra` (en Rust: sistema/rocola/Xp/Letra/), que va DENTRO de rocola-xp como recurso: se saca a la carpeta de RUN (RAM) para cada cancion que
// se mide, se abre como PROCESO APARTE y se borra en cuanto corre (la 68: Linux lo guarda mientras corre y despues suelta sus 14 MB) (asi su memoria y sus fallos no tocan a la rocola). Recibe la letra y el sonido por la entrada (su unico archivo: lo ya oido, en RUN)
// y contesta donde empieza cada palabra. Con la clave `letra_ia` (encendida de fabrica; necesita «Alinear la letra con la voz») apagada no se hace nada.
//
// EL PROTOCOLO
//   rocola-letra --version   «rocola-letra N» (N sube cuando cambian los resultados: va en la tabla como algoritmo «3N»)
//   rocola-letra --mide      ENTRADA: «LETRA1 TASA MUESTRAS RENGLONES USO», RENGLONES renglones «INI FIN TAB VERSO» y el sonido en float32 mono
//                            SALIDA: «OK idioma= usa= seguridad= desfase= renglones=U/T cpu= memoria= mult= porque=» y «I U SEG T0 ... Tn-1 FIN» por verso
// Aqui: los topes (deja de hacer falta, 5 minutos, se cierra la rocola: se mata; 3 fallos seguidos: ya no se intenta hasta reabrir), la comprobacion de
// lo que contesta (si algo no cuadra, como si no fuera seguro) y como se arma la letra con ello. El orden de lo que se mide y lo que se publica esta en
// RocolaOs.LetraAlinea.cs (su hilo «letra_alinea»: todo esto corre en el).
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsLetraIa
    {
        internal const string Nombre = "letra_ia", Clave = "letra_ia", Recurso = "rocola-letra";
        internal const int TopeS = 300, FallasMax = 3, MemoriaMinMb = 500, SalidaMax = 1 << 18;
        internal const double MoverMaxS = 5;   // (ningun verso se mueve mas que el desfase de la cancion y esto)

        // ¿PEDIDA? (con la alineacion encendida)  ¿VA? (y se puede: procesador, programa y sin 3 fallos seguidos)
        internal static bool Pedida { get { return RocolaOsLetraAlinea.Va && RocolaOs.AjusteSiNo(Clave); } }
        internal static bool Va { get { return !imposible && !rendida && Pedida; } }

        private static volatile bool imposible, rendida, cerrado;
        private static string programa;          // el que se abre
        // (la 68) apagada la letra: lo oido (unos MB de RUN, que es memoria) se quita en cuanto el proceso ya salio
        internal static void SueltaOido()
        {
            if (programa == null) return;
            RocolaOs.Hilo("letra_ia:oido", delegate
            {
                Thread.Sleep(2000);
                if (!Pedida) foreach (string f in new[] { ".oido", ".oido.t" }) try { File.Delete(programa + f); } catch { }
            });
        }
        private static bool propio;              // lo sacamos nosotros (en RUN): se borra en cuanto corre (el de las pruebas, no)
        private static bool sinXop;              // se murio por una instruccion que no existe (132): hasta reabrir va sin XOP
        private static int version = -1;         // lo que dice --version
        private static int fallasSeguidas;
        // LAS QUE YA FALLARON (hasta reabrir): una cancion que tumba el programa o pasa del tope no se vuelve a intentar cada vez que suena, ni apaga la IA
        // para las demas (solo en el hilo «letra_alinea»)
        private static readonly HashSet<string> malas = new HashSet<string>(StringComparer.Ordinal);
        internal static int Hechas, NoSeguras, Fallas;   // (rocola-vivo y la prueba)
        // LA IA ESTA TRABAJANDO: el repaso de medidas no empieza otra cancion (RocolaOs.MedidaTabla.cs): en el bar son 2 nucleos y los dos trabajos a la vez los
        // llenarian; el repaso puede esperar, la letra de la que va a sonar no
        internal static volatile bool Trabajando;
        private static readonly object cerrojo = new object();
        private static Process abierto;          // el que corre ahora (para cerrarlo al salir)

        // (pruebas) otro programa, otro /proc/cpuinfo, otro tope y otra memoria minima
        private static string Entorno(string n) { string v = Environment.GetEnvironmentVariable(n); return string.IsNullOrEmpty(v) ? null : v; }
        private static int EntornoN(string n, int def) { int v; return int.TryParse(Entorno(n), NumberStyles.None, CultureInfo.InvariantCulture, out v) ? v : def; }

        // el algoritmo de la tabla: «3» y la version del programa
        internal static string Algoritmo { get { return "3" + version.ToString(CultureInfo.InvariantCulture); } }

        private static void Apunta(string que) { RocolaOs.Apunta(Nombre, que); }
        private static void Imposible(string por) { imposible = true; Apunta("no se usa: " + por + ". La letra se alinea como siempre."); }
        internal static void Falla(string que)
        {
            Fallas++;
            Apunta(que);
            if (++fallasSeguidas >= FallasMax && !rendida) { rendida = true; Apunta("fallo " + FallasMax + " veces seguidas: no se intenta mas hasta reabrir la rocola"); }
        }

        // el procesador tiene AVX y FMA (el programa se compila con ellas: sin ellas se cerraria de golpe)
        internal static bool Procesador(string cpuinfo)
        {
            try
            {
                foreach (string l in File.ReadLines(cpuinfo))
                    if (l.StartsWith("flags", StringComparison.Ordinal))
                    {
                        string f = " " + l.Substring(l.IndexOf(':') + 1).Trim() + " ";
                        return f.Contains(" avx ", StringComparison.Ordinal) && f.Contains(" fma ", StringComparison.Ordinal);
                    }
            }
            catch { }
            return false;
        }

        internal static Func<string, string> PruebaVersion;   // (pruebas: en lugar de preguntarle su version al programa)

        // LISTO PARA USARSE (la primera vez: procesador, sacar el programa y preguntarle su version). En el hilo «letra_alinea»
        internal static bool Prepara()
        {
            if (!Va) return false;
            if (programa != null && version >= 0) return true;
            string p = null;
            bool listo = false;
            try
            {
                if (!Procesador(Entorno("ROCOLA_LETRA_IA_CPUINFO") ?? "/proc/cpuinfo")) { Imposible("este procesador no tiene AVX y FMA"); return false; }
                p = Entorno("ROCOLA_LETRA_IA_PROGRAMA");
                propio = p == null;
                if (p == null)
                {
                    // (con RUN llena no es una falla de la IA: esta cancion se queda sin ella y la siguiente lo vuelve a intentar)
                    try { p = Saca(RocolaOs.Run("rocola-xp")); }
                    catch (Exception ex) { Apunta("no se pudo sacar rocola-letra (" + ex.Message + "): esta cancion va sin IA"); return false; }
                    if (p == null) { Imposible("este programa se compilo sin rocola-letra"); return false; }
                }
                string v = PruebaVersion != null ? PruebaVersion(p) : Version(p);
                int n;
                if (v == null || !v.StartsWith("rocola-letra ", StringComparison.Ordinal) || !int.TryParse(v.Substring(13).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out n))
                { Falla("rocola-letra --version no contesto (" + (v ?? "nada") + ")"); return false; }
                programa = p; version = n;
                return listo = true;
            }
            catch (Exception ex) { Falla("no se pudo preparar rocola-letra: " + ex.Message); return false; }
            // (sacado pero no quedo listo: no se queda en RUN, que Suelta() aun no sabe de el)
            finally { if (!listo && propio && p != null) try { File.Delete(p); } catch { } }
        }

        // LA FECHA DEL PROGRAMA SACADO SALE DE LO QUE TRAE (la 68): rocola-letra mete la suya en la clave de lo ya oido (oido.rs). Con la fecha de cuando
        // se saco, cada cancion volveria a oirse entera; con una igual para todos, un programa nuevo del mismo tamano usaria lo que oyo el de antes
        private static DateTime fecha;
        private static DateTime Fecha(Stream r, byte[] a)
        {
            if (fecha != default(DateTime)) return fecha;
            ulong h = 0xcbf29ce484222325UL;
            int n;
            r.Position = 0;
            while ((n = r.ReadAtLeast(a.AsSpan(0, 1 << 16), 1 << 16, false)) > 0)
            {
                foreach (ulong x in MemoryMarshal.Cast<byte, ulong>(a.AsSpan(0, n))) h = System.Numerics.BitOperations.RotateLeft((h ^ x) * 0x100000001b3UL, 29);
                for (int i = n & ~7; i < n; i++) h = System.Numerics.BitOperations.RotateLeft((h ^ a[i]) * 0x100000001b3UL, 29);
            }
            r.Position = 0;
            return fecha = new DateTime(2001, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddTicks((long)(h % (ulong)(TimeSpan.TicksPerDay * 3650)));
        }

        // EL PROGRAMA DE DENTRO A RUN (0700, por un temporal; si ya esta y es igual, no se copia). Por pedazos de la vista mapeada del recurso: sus
        // megas no pasan por el monton de .NET. null: compilado sin el
        private static readonly object cerrojoSaca = new object();   // (la 69: tambien lo saca el relleno, RocolaOs.Relleno.cs)
        internal static string Saca(string carpeta) { lock (cerrojoSaca) return SacaYa(carpeta); }
        private static string SacaYa(string carpeta)
        {
            using (Stream r = typeof(RocolaOsLetraIa).Assembly.GetManifestResourceStream(Recurso))
            {
                if (r == null) return null;
                Directory.CreateDirectory(carpeta);
                string d = Path.Combine(carpeta, Recurso), t = d + ".t";
                const UnixFileMode Modo = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
                byte[] a = ArrayPool<byte>.Shared.Rent(1 << 16), b = ArrayPool<byte>.Shared.Rent(1 << 16);
                try
                {
                    bool igual = false;
                    DateTime suya = Fecha(r, a);
                    try
                    {
                        if (File.Exists(d) && new FileInfo(d).Length == r.Length)
                            using (FileStream f = new FileStream(d, FileMode.Open, FileAccess.Read, FileShare.Read, 1))
                            {
                                int n; igual = true;
                                while (igual && (n = r.Read(a, 0, 1 << 16)) > 0)
                                { f.ReadExactly(b, 0, n); igual = a.AsSpan(0, n).SequenceEqual(b.AsSpan(0, n)); }
                            }
                    }
                    catch { igual = false; }
                    if (!igual)
                    {
                        r.Position = 0;
                        try
                        {
                            using (FileStream f = new FileStream(t, FileMode.Create, FileAccess.Write, FileShare.None, 1))
                            { int n; while ((n = r.Read(a, 0, 1 << 16)) > 0) f.Write(a, 0, n); }
                            File.SetUnixFileMode(t, Modo);
                            File.SetLastWriteTimeUtc(t, suya);
                            File.Move(t, d, true);
                        }
                        catch { try { File.Delete(t); } catch { } throw; }   // (con RUN llena, lo copiado a medias no se queda ocupandola)
                    }
                    else
                    {
                        File.SetUnixFileMode(d, Modo);
                        if (File.GetLastWriteTimeUtc(d) != suya) File.SetLastWriteTimeUtc(d, suya);
                    }
                    return d;
                }
                finally { ArrayPool<byte>.Shared.Return(a); ArrayPool<byte>.Shared.Return(b); }
            }
        }

        private static Process Nuevo(string p, string orden)
        {
            Process x = new Process();
            x.StartInfo = new ProcessStartInfo(p) { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
            x.StartInfo.ArgumentList.Add(orden);
            return x;
        }
        // EL PROGRAMA SACADO YA NO HACE FALTA EN RUN (lo que corre sigue corriendo)
        internal static void Suelta()
        {
            if (propio && programa != null) try { File.Delete(programa); } catch { }
        }
        // (recien escrito, otro hilo que este abriendo un programa a la vez puede tenerlo aun abierto para escribir: «Text file busy», 26)
        private static void Abre(Process x)
        {
            for (int n = 0; ; n++)
                try { x.Start(); return; }
                catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 26 && n < 5) { Thread.Sleep(50); }
        }
        private static void Mata(Process x) { try { if (!x.HasExited) x.Kill(); } catch { } }
        private static string Version(string p)
        {
            using (Process x = Nuevo(p, "--version"))
            {
                Abre(x);
                lock (cerrojo) { abierto = x; if (cerrado) Mata(x); }
                try
                {
                    using (Timer guarda = new Timer(_ => Mata(x), null, 20000, Timeout.Infinite))
                    {
                        x.StandardInput.Close();
                        string s = x.StandardOutput.ReadLine();
                        x.StandardOutput.ReadToEnd();
                        x.WaitForExit();
                        return x.ExitCode == 0 ? s : null;
                    }
                }
                finally { lock (cerrojo) abierto = null; }
            }
        }

        // AL CERRAR LA ROCOLA: el que corre se mata ya (si la rocola muere de otro modo, lo mata el nucleo: PR_SET_PDEATHSIG en rocola-letra)
        internal static void Para()
        {
            lock (cerrojo)
            {
                cerrado = true;
                if (abierto != null) { Mata(abierto); try { abierto.WaitForExit(1000); } catch { } }
                if (programa != null) foreach (string f in new[] { ".oido", ".oido.t" }) try { File.Delete(programa + f); } catch { }   // (la 67: lo oido no se queda ocupando memoria)
                Suelta();
            }
        }

        // ---------------------------------------------------------------- lo que se le pide y lo que contesta
        internal sealed class Respuesta
        {
            internal string Texto;                      // para la tabla: «S|desfase ms|seguridad x100|verso;verso;...» (cada uno «t0,t1,...,fin» en ms, o «0») o «N|porque»
            internal bool Segura;
            internal string Resumen = "";               // (la bitacora)
        }

        // MIDE la cancion: 'sigue' (cada 250 ms, desde otro hilo) dice si aun hace falta; 'entre' (entre pedazos de sonido y antes de esperar) deja hacer
        // otra cosa en este hilo. null: se dejo (no hace falta, se cierra) o fallo (ya apuntado). uso: el tope de por ciento de un nucleo
        internal static Respuesta Mide(string mp3, RocolaOsLetra l, int uso, Func<bool> sigue, Action entre)
        {
            bool otraVez;
            Respuesta r = MideUna(mp3, l, uso, sigue, entre, out otraVez);
            // (la 68) se murio por una instruccion que no existe: la unica que puede no estar es XOP. Se abre otra vez sin ella, y no cuenta como falla
            if (otraVez)
            {
                Apunta(Path.GetFileName(mp3) + ": rocola-letra salio con 132 (instruccion desconocida): se abre otra vez sin XOP, y asi hasta reabrir la rocola");
                r = MideUna(mp3, l, uso, sigue, entre, out otraVez);
            }
            return r;
        }
        private static Respuesta MideUna(string mp3, RocolaOsLetra l, int uso, Func<bool> sigue, Action entre, out bool otraVez)
        {
            otraVez = false;
            if (cerrado || malas.Contains(mp3) || !Prepara()) return null;
            double libre = MemoriaLibreMb();
            // (una larga pide mas: medido, unos 22 MB por minuto; que a la rocola le queden siempre 300)
            int minima = Math.Max(EntornoN("ROCOLA_LETRA_IA_MEM_MB", MemoriaMinMb), MinimaDe(l.Tiempos.Length > 0 ? l.Tiempos[l.Tiempos.Length - 1] : 0));
            if (libre >= 0 && libre < minima) { Apunta(Path.GetFileName(mp3) + ": sin memoria de sobra (" + libre.ToString("0", CultureInfo.InvariantCulture) + " MB libres): no se abre"); return null; }
            List<int> con = new List<int>();
            for (int i = 0; i < l.Versos.Length; i++) if (RocolaOsLetraPalabras.Tokens(l.Versos[i]).Length > 0) con.Add(i);
            if (con.Count == 0 || !Cabe(l, con)) return null;
            // (la 68: se saca para cada cancion. Si no se puede, esta va sin IA y no cuenta como falla)
            if (propio)
            {
                try { if (Saca(Path.GetDirectoryName(programa)) == null) return null; }
                catch (Exception ex) { Apunta(Path.GetFileName(mp3) + ": no se pudo sacar rocola-letra (" + ex.Message + "): va sin IA"); return null; }
            }
            long t0 = Stopwatch.GetTimestamp();
            int tope = EntornoN("ROCOLA_LETRA_IA_TOPE_S", TopeS);
            string error = null, pasado = null, fallo = null;
            bool dejado = false;
            IDisposable s = null; Process x = null; float[] buf = null, mono = null; byte[] sale = null;
            try
            {
                double total; int tasa, ch; Func<float[], int, int> lectura;
                s = Form1.RocolaOsLetraIaAbre(mp3, out total, out tasa, out ch, out lectura);
                StringBuilder cab = new StringBuilder();
                cab.Append("LETRA1 ").Append(tasa.ToString(CultureInfo.InvariantCulture)).Append(' ')
                   .Append(Math.Max(0L, (long)(total * tasa)).ToString(CultureInfo.InvariantCulture)).Append(' ')
                   .Append(con.Count.ToString(CultureInfo.InvariantCulture)).Append(' ').Append(uso.ToString(CultureInfo.InvariantCulture)).Append('\n');
                for (int k = 0; k < con.Count; k++)
                {
                    int i = con[k];
                    double ini = l.Tiempos[i], fin = i + 1 < l.Versos.Length ? l.Tiempos[i + 1] : Math.Max(ini + 1, Math.Min(total > 0 ? total : ini + 10, ini + 10));
                    cab.Append(ini.ToString("0.000", CultureInfo.InvariantCulture)).Append(' ').Append(fin.ToString("0.000", CultureInfo.InvariantCulture)).Append('\t')
                       .Append(Palabras(l.Versos[i])).Append('\n');
                }
                x = Nuevo(programa, "--mide"); Trabajando = true;
                // (la 67) lo que oye se queda en RUN (memoria) hasta la siguiente cancion: otra version de la letra de la misma no se vuelve a oir (oido.rs)
                x.StartInfo.Environment["ROCOLA_LETRA_OIDO"] = programa + ".oido";
                if (sinXop) x.StartInfo.Environment["ROCOLA_LETRA_SIN_XOP"] = "1";
                StringBuilder err = new StringBuilder();
                x.ErrorDataReceived += (o, e) => { if (e.Data != null) lock (err) if (err.Length < 300) err.Append(e.Data).Append(' '); };
                Abre(x);
                Suelta();
                lock (cerrojo) { abierto = x; if (cerrado) Mata(x); }
                x.BeginErrorReadLine();
                Process suyo = x;
                // (la guarda: deja de hacer falta, se pasa del tope o se cierra: se mata; asi ninguna escritura ni lectura se queda colgada)
                using (Timer guarda = new Timer(_ =>
                    {
                        if (dejado) return;
                        try
                        {
                            if (cerrado || !Pedida || !sigue()) { dejado = true; Mata(suyo); }
                            else if ((Stopwatch.GetTimestamp() - t0) / Stopwatch.Frequency >= tope) { pasado = "paso de " + tope + " s: se corta"; Mata(suyo); }
                        }
                        catch { }
                    }, null, 250, 250))
                {
                    try
                    {
                        Stream entrada = x.StandardInput.BaseStream;
                        byte[] c = Encoding.UTF8.GetBytes(cab.ToString());
                        entrada.Write(c, 0, c.Length);
                        buf = ArrayPool<float>.Shared.Rent(8192 * ch);
                        mono = ArrayPool<float>.Shared.Rent(8192);
                        int lote = 8192 * ch, k; long leidas = 0;
                        while (!dejado && pasado == null && (k = lectura(buf, lote)) > 0)
                        {
                            int m = k / ch;
                            if (ch == 1) Array.Copy(buf, mono, m);
                            else for (int i = 0; i < m; i++) mono[i] = (buf[i * ch] + buf[i * ch + 1]) * 0.5f;
                            entrada.Write(MemoryMarshal.AsBytes(mono.AsSpan(0, m)));
                            leidas += m;
                            if (leidas > (long)RocolaOsVozCurva.MaxSegundos * tasa) break;
                            if (entre != null) entre();
                        }
                        entrada.Flush();
                    }
                    catch (IOException) { }   // (el programa se cerro a medias: lo dice su codigo de salida)
                    try { x.StandardInput.Close(); } catch { }
                    s.Dispose(); s = null;
                    if (entre != null) entre();
                    sale = ArrayPool<byte>.Shared.Rent(SalidaMax);
                    int n = 0;
                    Stream salida = x.StandardOutput.BaseStream;
                    // (lee hasta que se cierra; con entre() a ratos: la rocola puede querer otra cosa mientras)
                    System.Threading.Tasks.Task<int> lee = salida.ReadAsync(sale, 0, SalidaMax);
                    while (true)
                    {
                        while (!lee.Wait(500)) if (entre != null) entre();
                        if (lee.Result <= 0) break;
                        n += lee.Result;
                        if (n >= SalidaMax) { pasado = "contesto demasiado"; Mata(x); break; }
                        lee = salida.ReadAsync(sale, n, SalidaMax - n);
                    }
                    if (!x.WaitForExit(10000)) { pasado = pasado ?? "no se cerro"; Mata(x); x.WaitForExit(2000); }
                    x.WaitForExit(2000);
                    int codigo = x.HasExited ? x.ExitCode : -1;
                    lock (err) error = err.ToString().Trim();
                    if (dejado || cerrado || !Pedida) return null;
                    if (pasado == null && codigo == 132 && !sinXop) { sinXop = true; otraVez = true; return null; }
                    if (pasado != null) fallo = pasado;
                    else if (codigo != 0) fallo = "salio con " + codigo + (error.Length > 0 ? ": " + error : "");
                    else
                    {
                        Respuesta r = Lee(Encoding.UTF8.GetString(sale, 0, n), l, con, total);
                        if (r == null) fallo = "contesto algo que no se entiende";
                        else
                        {
                            fallasSeguidas = 0;
                            if (r.Segura) Hechas++; else NoSeguras++;
                            r.Resumen += ", " + ((Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency).ToString("0", CultureInfo.InvariantCulture) + " ms de reloj, uso " + uso;
                            return r;
                        }
                    }
                }
            }
            catch (Exception ex) { if (dejado || cerrado) return null; fallo = ex.Message; }
            finally
            {
                Trabajando = false;
                Suelta();
                if (x != null)
                {
                    Mata(x);
                    try { x.WaitForExit(2000); } catch { }
                    lock (cerrojo) abierto = null;
                    x.Dispose();
                }
                if (s != null) { try { s.Dispose(); } catch { } }
                if (buf != null) ArrayPool<float>.Shared.Return(buf);
                if (mono != null) ArrayPool<float>.Shared.Return(mono);
                if (sale != null) ArrayPool<byte>.Shared.Return(sale);
            }
            malas.Add(mp3);
            Falla(Path.GetFileName(mp3) + ": " + fallo + " (no se vuelve a intentar con esta hasta reabrir)");
            return null;
        }
        // (la 65) una letra mas grande de lo que el programa acepta (Letra/src/entrada.rs: 2000 renglones, 4000 bytes uno, 60 000 en total) se queda con la alineacion
        // de siempre sin abrirlo: contaba como falla, y tres seguidas apagaban la IA para todas hasta reabrir la rocola
        internal static bool Cabe(RocolaOsLetra l, List<int> con)
        {
            int total = 0;
            foreach (int i in con) { int b = Encoding.UTF8.GetByteCount(Palabras(l.Versos[i])); total += b; if (b > 3900 || total > 60000) return false; }
            return con.Count <= 2000;
        }
        // LA MEMORIA LIBRE QUE PIDE UNA CANCION: 350 MB mas 25 por cada minuto hasta su ultimo verso (con el tope de 20 minutos)
        internal static int MinimaDe(double ultimoVerso) { return 350 + (int)(25 * Math.Min(ultimoVerso, RocolaOsVozCurva.MaxSegundos) / 60); }

        // el verso como lo parte el dibujo (por espacios): otro blanco dentro de una palabra (tabulador, espacio duro) no puede partirla alla
        internal static string Palabras(string verso)
        {
            char[] c = string.Join(" ", RocolaOsLetraPalabras.Tokens(verso)).ToCharArray();
            for (int i = 0; i < c.Length; i++) if (c[i] != ' ' && char.IsWhiteSpace(c[i])) c[i] = '_';
            return new string(c);
        }

        private static double MemoriaLibreMb()
        {
            try
            {
                foreach (string l in File.ReadLines("/proc/meminfo"))
                    if (l.StartsWith("MemAvailable:", StringComparison.Ordinal))
                        return long.Parse(l.Substring(13).Replace("kB", "").Trim(), CultureInfo.InvariantCulture) / 1024.0;
            }
            catch { }
            return -1;
        }

        private static bool Num(string s, out double v)
        { return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !double.IsNaN(v) && !double.IsInfinity(v); }

        // LO QUE CONTESTO, COMPROBADO. con: los numeros en l.Versos de los versos que se mandaron; total: lo que dura (s, 0: no se sabe). null: ni se
        // entiende la primera linea (fallo); si la entiende pero algo no cuadra, «no segura» con el porque
        internal static Respuesta Lee(string salida, RocolaOsLetra l, List<int> con, double total)
        {
            if (salida == null || !salida.StartsWith("OK ", StringComparison.Ordinal)) return null;
            string[] lin = salida.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string p in lin[0].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            { int q = p.IndexOf('='); if (q > 0) d[p.Substring(0, q)] = p.Substring(q + 1).TrimEnd('\r'); }
            string usa, des, seg;
            double desfase, seguridad;
            if (!d.TryGetValue("usa", out usa) || !d.TryGetValue("desfase", out des) || !Num(des, out desfase) || !d.TryGetValue("seguridad", out seg) || !Num(seg, out seguridad)) return null;
            string Dice(string k) { string v; return d.TryGetValue(k, out v) ? v : "?"; }
            Respuesta r = new Respuesta();
            r.Resumen = "idioma " + Dice("idioma") + ", seguridad " + seg + ", desfase " + des + " s, renglones " + Dice("renglones") + ", procesador " + Dice("cpu") + " s, memoria " + Dice("memoria") + " MB" + (d.ContainsKey("mult") ? ", cuentas " + d["mult"] : "");
            if (usa != "1") return No(r, "no la usa: " + Dice("porque"));
            if (lin.Length - 1 != con.Count) return No(r, "contesto " + (lin.Length - 1) + " renglones de " + con.Count);
            if (Math.Abs(desfase) > 60) return No(r, "desfase de " + des + " s");
            double fin0 = (total > 0 ? total : RocolaOsVozCurva.MaxSegundos) + 2, antes = 0;
            int base0 = -1, usados = 0;
            StringBuilder sb = new StringBuilder("S|").Append(((long)Math.Round(desfase * 1000)).ToString(CultureInfo.InvariantCulture))
                .Append('|').Append(((long)Math.Round(seguridad * 100)).ToString(CultureInfo.InvariantCulture)).Append('|');
            for (int k = 0; k < con.Count; k++)
            {
                int i = con[k], n = RocolaOsLetraPalabras.Tokens(l.Versos[i]).Length, num, u;
                string[] c = lin[k + 1].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (c.Length != n + 4 || !int.TryParse(c[0], NumberStyles.None, CultureInfo.InvariantCulture, out num) || !int.TryParse(c[1], NumberStyles.None, CultureInfo.InvariantCulture, out u) || u > 1)
                    return No(r, "el renglon " + k + " no cuadra");
                if (base0 < 0) base0 = num;   // (numerados desde 0 o desde 1)
                if (base0 > 1 || num != base0 + k) return No(r, "el renglon " + k + " viene con otro numero");
                if (u == 0) { sb.Append("0;"); continue; }
                double antesPal = -1, t = 0;
                for (int q = 0; q <= n; q++)
                {
                    if (!Num(c[3 + q], out t) || t < 0 || t > fin0 || t < antesPal) return No(r, "los tiempos del renglon " + k + " no cuadran");
                    if (q == 0)
                    {
                        if (Math.Abs(t - l.Tiempos[i]) > Math.Abs(desfase) + MoverMaxS) return No(r, "movio demasiado el renglon " + k);
                        if (t < antes) return No(r, "el renglon " + k + " empieza antes que el de antes");
                        antes = t;
                    }
                    antesPal = t;
                    sb.Append(((long)Math.Round(t * 1000)).ToString(CultureInfo.InvariantCulture)).Append(q < n ? ',' : ';');
                }
                usados++;
            }
            if (usados == 0) return No(r, "ningun renglon se puede usar");
            r.Segura = true; r.Texto = sb.ToString();
            return r;
        }
        private static Respuesta No(Respuesta r, string porque)
        {
            r.Segura = false;
            r.Texto = "N|" + porque.Replace('|', '/').Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' ');
            return r;
        }

        // LA LETRA CON LO DE LA IA sobre la de LRCLIB l. Un verso que la IA no da por bueno (o vacio) se queda como lo deja la de siempre (deSiempre, o l
        // si no hay); si la cancion lleva desfase, como venia mas el desfase. null si el texto no se entiende
        internal static RocolaOsLetra Aplica(RocolaOsLetra l, RocolaOsLetra deSiempre, string texto)
        {
            try
            {
                if (l == null || l.Tiempos == null || texto == null || !texto.StartsWith("S|", StringComparison.Ordinal)) return null;
                string[] c = texto.Split('|');
                if (c.Length < 4) return null;
                double desfase = long.Parse(c[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) / 1000.0;
                RocolaOsLetra bas = Math.Abs(desfase) >= 0.05 ? l : deSiempre ?? l;
                double mueve = Math.Abs(desfase) >= 0.05 ? desfase : 0;
                string[] v = c[3].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                int m = l.Versos.Length, k = 0;
                double[] tt = new double[m];
                RocolaOsLetraPal[] pals = new RocolaOsLetraPal[m];
                bool[] deIa = new bool[m];
                for (int i = 0; i < m; i++)
                {
                    int n = RocolaOsLetraPalabras.Tokens(l.Versos[i]).Length;
                    if (n == 0) continue;
                    if (k >= v.Length) return null;
                    string que = v[k++];
                    if (que == "0") continue;
                    string[] x = que.Split(',');
                    if (x.Length != n + 1) return null;
                    double[] a = new double[n], b = new double[n];
                    for (int q = 0; q < n; q++) a[q] = long.Parse(x[q], CultureInfo.InvariantCulture) / 1000.0;
                    for (int q = 0; q + 1 < n; q++) b[q] = a[q + 1];
                    b[n - 1] = Math.Max(a[n - 1] + 0.05, long.Parse(x[n], CultureInfo.InvariantCulture) / 1000.0);
                    tt[i] = a[0]; pals[i] = new RocolaOsLetraPal(a, b); deIa[i] = true;
                }
                if (k != v.Length) return null;
                // LOS DEMAS, a ojo: como venian mas el desfase y (la 65) lo que ademas se corrieron los de alrededor: en una letra que se va corriendo, o de otra
                // version, el que la IA no dio se quedaba segundos antes o despues que sus vecinos. Y no empiezan mientras se canta el de antes (lo cortaban)
                double finAntes = 0, finIa = 0, tarde = 0;   // (tarde: lo que se hizo esperar al verso de antes; el vacio que lo cierra espera lo mismo)
                for (int i = 0; i < m; i++)
                {
                    if (!deIa[i])
                    {
                        double c1 = Vecinos(l, tt, deIa, i, mueve);
                        RocolaOsLetra de = c1 != 0 ? l : bas;   // (corridos de verdad: la de siempre, que creia la letra buena, no sirve)
                        tt[i] = Math.Max(0, de.Tiempos[i] + mueve + c1);
                        RocolaOsLetraPal p = de.Palabras != null && i < de.Palabras.Length ? de.Palabras[i] : null;
                        if (p != null) pals[i] = Movidas(p, mueve + c1);
                        if (RocolaOsLetraPalabras.Tokens(l.Versos[i]).Length == 0) tt[i] = Math.Max(tt[i] + tarde, finAntes);   // (el renglon vacio, al acabar lo cantado)
                        else { tarde = Math.Max(0, finIa - tt[i]); tt[i] += tarde; }
                    }
                    if (pals[i] != null) finAntes = pals[i].Fin[pals[i].Fin.Length - 1];
                    if (deIa[i]) { finIa = finAntes = Math.Max(finAntes, pals[i].Ini[pals[i].Ini.Length - 1] + 0.3); tarde = 0; }   // (que se vea su ultima palabra)
                }
                // (en orden, que el dibujo las busca por mitades: primero mandan los versos que dio la IA; lo demas se acomoda entre ellos)
                double tope = double.MaxValue;
                for (int i = m - 1; i >= 0; i--)
                {
                    if (deIa[i]) { tope = tt[i]; continue; }
                    if (i + 1 < m && RocolaOsLetraPalabras.Tokens(l.Versos[i]).Length == 0) tt[i] = Math.Min(tt[i], tt[i + 1]);   // (el vacio que espero no atrasa al que sigue)
                    if (tt[i] > tope) tt[i] = tope;
                }
                for (int i = 1; i < m; i++) if (tt[i] < tt[i - 1]) tt[i] = tt[i - 1];
                // (la 65) dos o mas sin dar que quedaron empezando a la vez (venian a la misma hora) se reparten el hueco hasta el que sigue, segun sus silabas:
                // si no, el ultimo (o el vacio que los cierra) tapaba a los demas. Al final de la letra no hay quien siga: a 0,3 s por silaba
                for (int i = 0, j; i < m; i = j)
                {
                    double todo = 0; bool solos = true;
                    for (j = i; j < m && tt[j] - tt[i] < 0.05; j++) { double w = RocolaOsLetraPalabras.Peso(RocolaOsLetraPalabras.Tokens(l.Versos[j])); todo += w; if (deIa[j]) solos = false; }
                    if (!solos || j == i + 1 || todo == 0) continue;
                    double t = tt[i], fin = j < m ? tt[j] : t + 0.3 * todo, hueco = fin - t;
                    for (int q = i; q + 1 < j; q++)
                    { double w = RocolaOsLetraPalabras.Peso(RocolaOsLetraPalabras.Tokens(l.Versos[q])); if (w > 0) t = Math.Min(fin, t + Math.Min(hueco * w / todo, 0.6 * w)); tt[q + 1] = t; }
                }
                for (int i = 0; i < m; i++)
                {
                    RocolaOsLetraPal p = pals[i];
                    if (p != null && p.Ini[0] < tt[i]) pals[i] = Movidas(p, tt[i] - p.Ini[0]);
                }
                RocolaOsLetra r = new RocolaOsLetra(l.Ruta, l.Proveedor, true, tt, l.Versos);
                r.Palabras = pals; r.Original = l; r.DeIa = true;
                return r;
            }
            catch { return null; }
        }
        // LO QUE SE CORRIERON, ademas del desfase, los versos de la IA de alrededor de i: el de antes y el de despues si los dos se fueron para el mismo lado
        // (en medio, lo que le toque); al principio o al final de la letra, el de en medio de los tres mas cercanos. 0,3 s o menos no cuenta. Y nunca hasta
        // quedar encima del que sigue (lo tapaba: dos a la misma hora y la IA solo dio el segundo): que quepan antes sus silabas, a 0,3 s
        private const double VecinosMinS = 0.3;
        private static double Vecinos(RocolaOsLetra l, double[] tt, bool[] deIa, int i, double mueve)
        {
            double[] t = l.Tiempos;
            int a = i - 1, b = i + 1, m = t.Length;
            while (a >= 0 && !deIa[a]) a--;
            while (b < m && !deIa[b]) b++;
            double cabe = b < m ? Math.Max(0, tt[b] - 0.3 * RocolaOsLetraPalabras.Peso(RocolaOsLetraPalabras.Tokens(l.Versos[i])) - t[i] - mueve) : double.MaxValue;
            if (a >= 0 && b < m)
            {
                double x = tt[a] - t[a] - mueve, y = tt[b] - t[b] - mueve;
                if (x * y <= 0 || Math.Min(Math.Abs(x), Math.Abs(y)) <= VecinosMinS) return 0;
                return Math.Min(cabe, t[b] > t[a] ? x + (y - x) * (t[i] - t[a]) / (t[b] - t[a]) : (x + y) / 2);
            }
            int de = a >= 0 ? a : b, paso = a >= 0 ? -1 : 1, n = 0;
            double p = 0, q = 0, r = 0;
            for (; de >= 0 && de < m && n < 3; de += paso) if (deIa[de]) { r = q; q = p; p = tt[de] - t[de] - mueve; n++; }
            double c = n == 3 ? Math.Max(Math.Min(p, q), Math.Min(Math.Max(p, q), r)) : n == 2 && p * q > 0 ? (Math.Abs(p) < Math.Abs(q) ? p : q) : 0;   // (uno solo no basta)
            return Math.Abs(c) > VecinosMinS ? Math.Min(cabe, c) : 0;
        }
        private static RocolaOsLetraPal Movidas(RocolaOsLetraPal p, double d)
        {
            if (d == 0) return p;
            double[] a = new double[p.Ini.Length], b = new double[p.Fin.Length];
            for (int q = 0; q < a.Length; q++) a[q] = Math.Max(0, p.Ini[q] + d);
            for (int q = 0; q < b.Length; q++) b[q] = Math.Max(0, p.Fin[q] + d);
            return new RocolaOsLetraPal(a, b);
        }

        // EL CAMBIO A MEDIA CANCION SIN BRINCOS: la letra que se ve (vista) y la de la IA (ia), con los mismos versos: hasta el verso que se canta en pos,
        // los tiempos de la que se ve; desde el siguiente, los de la IA (la 65: sus palabras siempre en su hora, aunque el verso entre tarde: sale con lo ya
        // cantado lleno; corridas con el, ese verso iba atrasado hasta acabar)
        internal static RocolaOsLetra Cambia(RocolaOsLetra vista, RocolaOsLetra ia, double pos)
        {
            if (vista == null || ia == null || !ReferenceEquals(vista.Versos, ia.Versos) || vista.Tiempos == null) return ia;
            int i0 = vista.En(pos, out _);
            if (i0 < 0 || (i0 == 0 && vista.Versos[0].Length == 0)) return ia;
            int m = ia.Versos.Length;
            double[] tt = new double[m];
            RocolaOsLetraPal[] pals = new RocolaOsLetraPal[m];
            for (int i = 0; i < m; i++)
            {
                RocolaOsLetra de = i <= i0 ? vista : ia;
                tt[i] = i <= i0 ? de.Tiempos[i] : Math.Max(de.Tiempos[i], tt[i - 1] + 0.01);
                pals[i] = de.Palabras != null && i < de.Palabras.Length ? de.Palabras[i] : null;
            }
            RocolaOsLetra r = new RocolaOsLetra(ia.Ruta, ia.Proveedor, true, tt, ia.Versos);
            r.Palabras = pals; r.Original = ia.Original; r.DeIa = true; r.Entera = ia;
            return r;
        }

        // (la prueba) como recien abierta
        internal static void Olvida()
        {
            imposible = rendida = cerrado = false; programa = null; propio = sinXop = false; version = -1; fallasSeguidas = 0; malas.Clear(); Hechas = NoSeguras = Fallas = 0;
        }
        internal static bool Rendida { get { return rendida; } }
    }

    public partial class Form1
    {
        // EL MP3 COMO SUENA (coma flotante, sin los huecos del codificador): lo mismo que mide la alineacion de siempre. lee: trozos entrelazados
        internal static IDisposable RocolaOsLetraIaAbre(string mp3, out double total, out int tasa, out int canales, out Func<float[], int, int> lee)
        {
            IAudioSource s = ComoEstereo(new RocolaOsFuenteFlotante(mp3, false, false));
            string como; s = RocolaOsSinHuecos(mp3, s, out como);
            total = s.TotalTime.TotalSeconds; tasa = s.WaveFormat.SampleRate; canales = s.WaveFormat.Channels;
            IAudioSource de = s; lee = (b, n) => de.Read(b, 0, n);
            return s;
        }
    }
}
