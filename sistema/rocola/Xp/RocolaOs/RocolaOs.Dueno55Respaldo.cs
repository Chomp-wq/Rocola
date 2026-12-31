// LA 55, X5 (15-12-2026): EL RESPALDO COMPLETO EN UNA MEMORIA USB (Ctrl+F3 -> Equipo -> «Respaldo», RocolaOs.Dueno55RespaldoTarjetas.cs).
//
// GUARDAR: lo aprendido (las medidas, las fichas, las copias, los huecos, lo mas pedido, la semana, los perfiles, el diario...) y los ajustes
// (rocola_os.txt, rocola_config.txt, rocola_pantalla.txt...) van a una carpeta NUEVA de la memoria, rocola-respaldo-AAAA-MM-DD-HHMM, con un
// MANIFIESTO.txt (cada archivo con su tamano y su sha256) y un LEEME.txt. Solo los archivos de una LISTA (Permitidos, abajo): nunca la cola ni
// los creditos (rocola_estado.txt), ni bitacoras, ni la musica. SIN LLAVES, con la misma regla que «Sacar la bitacora» (RocolaOs.GuardaUsb.cs):
// ningun archivo que RocolaOsArchivos.EsLlave diga que es llave, ninguno privado (0600), nada de soloist/ ni spotify/ (no estan en la lista); y
// si un renglon de un ajuste lleva el valor de una llave (RocolaOsGuardaUsb.ValoresSecretos), ese renglon NO se guarda (al traerlo, se quedan
// los renglones con llave que tenga la rocola en ese momento). Se escribe como «Sacar la bitacora»: montada nosuid,nodev,noexec (nunca con
// force), en una carpeta provisional «.guardando-rocola-respaldo-...» que se renombra al final, sync y se desmonta. Nunca pisa ni borra nada de
// la memoria (solo sus propias carpetas provisionales que un apagon dejo).
// Si una tabla de XP esta en ceros (un apagon) se lleva la copia sana mas nueva del respaldo de cada dia (B10, RocolaOs.RespaldoDias.cs, en lo
// grande: DatosGrandes.Ruta("respaldo")), que con el espacio propio de Rocola OS esta en ese disco.
//
// TRAER: con la memoria puesta se busca la carpeta de respaldo mas nueva (y las demas, para elegir), se comprueba el manifiesto y la suma de
// cada archivo (un respaldo tocado o incompleto se rechaza: nada se copia), se copia a datos/.respaldo-por-traer-tmp, se vuelve a comprobar y
// se suelta la memoria (montada de SOLO LECTURA). Luego se pregunta. Con el «Si»: la carpeta queda como datos/.respaldo-por-traer y la rocola
// se reabre por la via que CONSERVA creditos, cola y lo que suena (RocolaOs.ReabreConservando: SIGUSR1 con la marca del lanzador). La rocola
// nueva, al empezar el Main y antes de leer nada (gancho g1720, TraePendiente), aparta lo de ahora en datos/antes-del-respaldo-FECHA (NO se
// borra) y pone el respaldo en su sitio. Sin memoria, los botones en gris con el motivo.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsRespaldoUsb
    {
        internal const string Prefijo = "rocola-respaldo-", Manifiesto = "MANIFIESTO.txt", Cabecera = "ROCOLA-RESPALDO v1";
        internal const string Pendiente = ".respaldo-por-traer", PendienteTmp = ".respaldo-por-traer-tmp", Antes = "antes-del-respaldo-";
        internal const long TopeArchivo = 512L * 1024 * 1024;   // ninguna tabla llega a esto; lo que pase no se lleva (y se dice)

        // LO QUE LLEVA: lo aprendido y los ajustes, archivo por archivo (los que no existan no van). Nada mas entra ni sale de un respaldo.
        internal static readonly string[] Aprendido =
        {
            "rocola_medida_nueva.txt", "rocola_medida_salida.txt", "rocola_medida_verde.txt", "rocola_ficha.txt", "rocola_copias.txt", "rocola_huecos.txt",
            "rocola_calidad.txt", "rocola_fechas.txt", "rocola_apodos.txt", "rocola_letras.txt", "rocola_letra_alineada.txt", "rocola_letra_ajuste.txt", "rocola_letras_mp3.txt",
            "rocola_duracion.txt", "rocola_incompatibles.txt", "rocola_volumen.txt", "rocola_volumenes.txt", "rocola_sonoridad.txt", "rocola_eq.txt",
            "rocola_tono_nuevo.txt", "rocola_stats.txt", "rocola_pedidas.txt", "rocola_semana.txt", "rocola_semana_spotify.txt", "rocola_noche.txt",
            "rocola_perfiles_noche.txt", "rocola_diario_noche.txt", "rocola_discos_nuevos.txt", "rocola_bocinas_recorrido.txt", "rocola_billar_nivel.txt",
            "rocola_videos_nivel.txt", "rocola_spotify_niveles.txt", "rocola_spotify_eq.txt", "rocola_spotify_pares.txt", "rocola_spotify_sin_adelanto.txt",
            "rocola_pared_sin_spotify.txt", "rocola_musica_parte.txt", "rocola_portadas.txt",
            "rocola_juntados.txt", "rocola_escondidas.txt", "rocola_semana_monedas.txt", "rocola_revision.txt",
            "rocola_anuncio_bar.txt", "rocola_infinito_no.txt", "rocola_infinito_fuera.txt", "rocola_infinito_gustos.txt", "rocola_adivina.txt",   // (la 65: no iban) el anuncio que el dueno escribio, sus «nunca» del infinito y lo aprendido por la adivinanza
        };
        internal static readonly string[] Ajustes =
        {
            "rocola_os.txt", "rocola_config.txt", "rocola_pantalla.txt", "rocola_tarjeta.txt", "rocola_teclas.txt", "rocola_teclas_volumen.txt",
            "rocola_sonido.txt", "rocola_clima_lugar.txt", "rocola_clima_estacion.txt",
        };
        internal static bool Permitido(string n)
        {
            if (string.IsNullOrEmpty(n) || n.IndexOf('/') >= 0 || n.IndexOf('\\') >= 0 || n.StartsWith(".", StringComparison.Ordinal)) return false;
            return Array.IndexOf(Aprendido, n) >= 0 || Array.IndexOf(Ajustes, n) >= 0;
        }

        internal sealed class Pieza
        {
            internal string Nombre, Origen, Ruta, Sha;   // Origen: «xp» (la carpeta de datos) o «raiz» (la de Rocola OS)
            internal long Bytes; internal int Quitados; internal bool DelRespaldoDiario;
        }
        internal sealed class Respaldo
        {
            internal string Carpeta, Ruta; internal DateTime Cuando; internal long Bytes; internal string Programa;
            internal List<Pieza> Piezas = new List<Pieza>(); internal string Malo;
        }

        // las carpetas de los datos (las pruebas ponen otras)
        internal static string PruebaXp, PruebaRaiz, PruebaGrande;
        internal static string DatosXp { get { return PruebaXp ?? Form1.CarpetaDatos; } }
        internal static string DatosRaiz { get { if (PruebaRaiz != null) return PruebaRaiz; try { return Form1.RocolaOsActualiza.DatosRaiz; } catch { return DatosXp; } } }
        private static string RespaldoDiario { get { if (PruebaGrande != null) return PruebaGrande; try { return DatosGrandes.Ruta("respaldo"); } catch { return null; } } }
        private static string DirDe(string origen) { return origen == "raiz" && Directory.Exists(DatosRaiz) ? DatosRaiz : DatosXp; }

        internal static string Sha(string ruta)
        {
            using (FileStream f = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (SHA256 h = SHA256.Create()) return Convert.ToHexString(h.ComputeHash(f)).ToLowerInvariant();
        }
        internal static string Sha(byte[] b) { return Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant(); }

        // ================================================================== guardar
        // LO QUE SE GUARDARIA AHORA (los que existen y se pueden copiar). 'saltados': los que no van, y por que.
        internal static List<Pieza> Lista(List<string> saltados)
        {
            List<Pieza> l = new List<Pieza>();
            string diario = RespaldoDiario;
            foreach (string[] grupo in new[] { Aprendido, Ajustes })
                foreach (string n in grupo)
                {
                    string ruta = null, origen = null;
                    string a = Path.Combine(DatosXp, n), b = Path.Combine(DatosRaiz, n);
                    if (File.Exists(a)) { ruta = a; origen = "xp"; } else if (File.Exists(b)) { ruta = b; origen = "raiz"; }
                    if (ruta == null) continue;
                    bool deDiario = false;
                    if (RocolaOsRespaldoDias.EnCeros(ruta))
                    {
                        string sana = null;
                        if (RocolaOsRespaldoDias.Sana(ruta + ".bak")) sana = ruta + ".bak";
                        else foreach (RocolaOsRespaldoDias.Copia c in RocolaOsRespaldoDias.Validas(diario)) { string f = Path.Combine(c.Ruta, n); if (RocolaOsRespaldoDias.Sana(f)) { sana = f; break; } }
                        if (sana == null) { saltados.Add(n + ": está en ceros (un apagón) y no hay copia sana"); continue; }
                        ruta = sana; deDiario = true;
                    }
                    string no = RocolaOsGuardaUsb.NoSeCopia(ruta);
                    if (no != null) { saltados.Add(n + ": " + no); continue; }
                    long len = 0; try { len = new FileInfo(ruta).Length; } catch { }
                    if (len > TopeArchivo) { saltados.Add(n + ": es demasiado grande (" + RocolaOsGuardaUsb.Tam(len) + ")"); continue; }
                    l.Add(new Pieza { Nombre = n, Origen = origen, Ruta = ruta, Bytes = len, DelRespaldoDiario = deDiario });
                }
            return l;
        }

        // los renglones que llevan el valor de una llave no se guardan
        internal static byte[] SinLlaves(byte[] b, List<string> secretos, out int quitados)
        {
            quitados = 0;
            if (secretos == null || secretos.Count == 0 || b.Length == 0) return b;
            int tap; RocolaOsGuardaUsb.Redacta(b, secretos, out tap);
            if (tap == 0) return b;
            string t = Encoding.UTF8.GetString(b);
            StringBuilder s = new StringBuilder(t.Length);
            string[] ls = t.Split('\n');
            for (int i = 0; i < ls.Length; i++)
            {
                bool lleva = false;
                foreach (string x in secretos) if (x.Length > 0 && ls[i].IndexOf(x, StringComparison.Ordinal) >= 0) { lleva = true; break; }
                if (lleva) { quitados++; continue; }
                s.Append(ls[i]);
                if (i < ls.Length - 1) s.Append('\n');
            }
            return Encoding.UTF8.GetBytes(s.ToString());
        }

        internal sealed class Hecho { internal string Carpeta, Error; internal int Archivos; internal long Bytes; internal List<string> Saltados = new List<string>(); internal int Quitados; }

        // ESCRIBIR UN RESPALDO en la raiz de una memoria ya montada con escritura (cualquier hilo; las pruebas lo llaman directo)
        internal static Hecho Escribe(string raiz, DateTime ahora)
        {
            Hecho h = new Hecho();
            string baseNombre = Prefijo + ahora.ToString("yyyy-MM-dd-HHmm", CultureInfo.InvariantCulture);
            string final = baseNombre; int k = 2;
            while ((Directory.Exists(Path.Combine(raiz, final)) || File.Exists(Path.Combine(raiz, final))) && k < 100) { final = baseNombre + "-" + k.ToString(CultureInfo.InvariantCulture); k++; }
            string provisional = Path.Combine(raiz, ".guardando-" + final), destino = Path.Combine(raiz, final);
            try
            {
                QuitaProvisionalesViejos(raiz);
                List<Pieza> lista = Lista(h.Saltados);
                if (lista.Count == 0) { h.Error = "no hay nada aprendido que guardar."; return h; }
                long hace = 64 * 1024; foreach (Pieza p in lista) hace += p.Bytes;
                long libre = RocolaOsGuardaUsb.Libre(raiz);
                if (libre < hace) { h.Error = "no cabe: hacen falta " + RocolaOsGuardaUsb.Tam(hace) + " y la memoria tiene " + RocolaOsGuardaUsb.Tam(Math.Max(0, libre)) + " libres."; return h; }
                if (Directory.Exists(provisional)) Directory.Delete(provisional, true);
                Directory.CreateDirectory(provisional);
                List<string> secretos = RocolaOsGuardaUsb.ValoresSecretos();
                StringBuilder man = new StringBuilder(Cabecera + "\n");
                man.Append("guardado|").Append(ahora.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture)).Append('\n');
                string prog = ""; try { prog = VersionRocolaOs.Linea; } catch { }
                man.Append("programa|").Append(RocolaOsDueno.Campo(prog)).Append('\n');
                int n = 0;
                foreach (Pieza p in lista)
                {
                    if (cierre) throw new OperationCanceledException();
                    queHace = "Guardando en la memoria… " + (++n) + " de " + lista.Count;
                    byte[] b;
                    using (FileStream f = new FileStream(p.Ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) { MemoryStream ms = new MemoryStream(); f.CopyTo(ms); b = ms.ToArray(); }
                    int q; b = SinLlaves(b, secretos, out q); h.Quitados += q;
                    EscribeArchivo(Path.Combine(provisional, p.Nombre), b);
                    man.Append("archivo|").Append(p.Nombre).Append('|').Append(p.Origen).Append('|').Append(b.Length.ToString(CultureInfo.InvariantCulture)).Append('|').Append(Sha(b)).Append('|').Append(q.ToString(CultureInfo.InvariantCulture)).Append('\n');
                    h.Archivos++; h.Bytes += b.Length;
                }
                byte[] mb = Encoding.UTF8.GetBytes(man.ToString());
                EscribeArchivo(Path.Combine(provisional, Manifiesto), mb);
                byte[] lee = Encoding.UTF8.GetBytes(Leeme(ahora, h));
                EscribeArchivo(Path.Combine(provisional, "LEEME.txt"), lee);
                h.Bytes += mb.Length + lee.Length;
                if (cierre) throw new OperationCanceledException();
                Directory.Move(provisional, destino);
                h.Carpeta = final;
                return h;
            }
            catch (Exception ex)
            {
                try { if (Directory.Exists(provisional)) Directory.Delete(provisional, true); } catch { }
                h.Error = ex is OperationCanceledException ? "la rocola se estaba cerrando; lo que se había escrito se quitó." : ex.Message + " Lo que se había escrito se quitó.";
                return h;
            }
        }
        private static void EscribeArchivo(string ruta, byte[] b)
        {
            using (FileStream f = new FileStream(ruta, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { f.Write(b, 0, b.Length); f.Flush(true); }
        }
        private static readonly Regex nombreProvisional = new Regex(@"^\.guardando-rocola-respaldo-\d{4}-\d{2}-\d{2}-\d{4}(-\d{1,3})?$", RegexOptions.CultureInvariant);
        private static void QuitaProvisionalesViejos(string raiz)
        {
            try
            {
                foreach (string d in Directory.GetDirectories(raiz))
                {
                    if (!nombreProvisional.IsMatch(Path.GetFileName(d)) || (File.GetAttributes(d) & FileAttributes.ReparsePoint) != 0) continue;
                    try { Directory.Delete(d, true); RocolaOs.Apunta(RocolaOsDueno.Bitacora, "se quito un respaldo a medias que un apagon dejo en la memoria USB: " + Path.GetFileName(d)); } catch { }
                }
            }
            catch { }
        }
        private static string Leeme(DateTime ahora, Hecho h)
        {
            StringBuilder s = new StringBuilder("﻿");
            s.Append("RESPALDO DE LA ROCOLA\r\n=====================\r\n");
            s.Append("Guardado: ").Append(ahora.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)).Append(" (hora de la rocola)\r\n\r\n");
            s.Append("Aquí está lo que la rocola ha aprendido (las medidas de las canciones, sus fichas, lo más pedido, la semana, los perfiles de la noche...)\r\n");
            s.Append("y sus ajustes. Para usarlo: ponle esta memoria a la rocola, Ctrl+F3 -> Equipo -> Respaldo -> «Traer de la memoria USB».\r\n\r\n");
            s.Append("No lleva llaves ni contraseñas (Spotify, Soloist, GitHub, la clave del WiFi) ni los códigos de los teléfonos. Tampoco la música.\r\n");
            if (h.Quitados > 0) s.Append("De los ajustes se quitaron ").Append(h.Quitados).Append(" renglones que llevaban una llave.\r\n");
            if (h.Saltados.Count > 0) { s.Append("\r\nNo se guardaron:\r\n"); foreach (string x in h.Saltados) s.Append("  ").Append(x).Append("\r\n"); }
            s.Append("\r\nNo cambies nada de esta carpeta: MANIFIESTO.txt tiene la suma (sha256) de cada archivo y un respaldo tocado no se trae.\r\n");
            return s.ToString();
        }

        // ================================================================== comprobar y traer
        // LOS RESPALDOS DE UNA MEMORIA (el mas nuevo primero), sin comprobarlos todavia
        internal static List<string> Carpetas(string raiz)
        {
            List<string> l = new List<string>();
            try
            {
                foreach (string d in Directory.GetDirectories(raiz))
                {
                    string n = Path.GetFileName(d);
                    if (!n.StartsWith(Prefijo, StringComparison.Ordinal) || (File.GetAttributes(d) & FileAttributes.ReparsePoint) != 0) continue;
                    if (File.Exists(Path.Combine(d, Manifiesto))) l.Add(n);
                }
            }
            catch { }
            l.Sort((a, b) => string.CompareOrdinal(b, a));
            return l;
        }
        // COMPROBAR UNA CARPETA DE RESPALDO: el manifiesto, que cada archivo este en la lista, y su tamano y su suma. 'Malo': por que no sirve.
        // (la 59, bug sistema-4) con 'soloManifiesto' solo se lee el manifiesto (un respaldo que se quedo a medias de poner: lo ya puesto ya no esta ahi)
        internal static Respaldo Comprueba(string carpeta, bool soloManifiesto = false)
        {
            Respaldo r = new Respaldo { Ruta = carpeta, Carpeta = Path.GetFileName(carpeta) };
            try
            {
                string mp = Path.Combine(carpeta, Manifiesto);
                if (!File.Exists(mp)) { r.Malo = "no tiene su manifiesto."; return r; }
                if (new FileInfo(mp).Length > 1024 * 1024) { r.Malo = "el manifiesto no es de un respaldo."; return r; }
                string[] ls = File.ReadAllLines(mp);
                if (ls.Length < 2 || ls[0] != Cabecera) { r.Malo = "el manifiesto no es de un respaldo de esta rocola."; return r; }
                HashSet<string> vistos = new HashSet<string>(StringComparer.Ordinal);
                bool fecha = false;
                foreach (string l in ls)
                {
                    string[] c = l.Split('|');
                    if (c[0] == "guardado" && c.Length >= 2) fecha = DateTime.TryParseExact(c[1], "yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out r.Cuando);
                    else if (c[0] == "programa" && c.Length >= 2) r.Programa = c[1];
                    else if (c[0] == "archivo")
                    {
                        long len; int q;
                        if (c.Length < 6 || !Permitido(c[1]) || (c[2] != "xp" && c[2] != "raiz") || !long.TryParse(c[3], NumberStyles.None, CultureInfo.InvariantCulture, out len) || c[4].Length != 64 || !int.TryParse(c[5], out q) || !vistos.Add(c[1]))
                        { r.Malo = "el manifiesto tiene un renglón que no se entiende."; return r; }
                        r.Piezas.Add(new Pieza { Nombre = c[1], Origen = c[2], Bytes = len, Sha = c[4], Quitados = q, Ruta = Path.Combine(carpeta, c[1]) });
                        r.Bytes += len;
                    }
                }
                if (!fecha) { r.Malo = "el manifiesto no dice cuándo se guardó."; return r; }
                if (r.Piezas.Count == 0) { r.Malo = "está vacío."; return r; }
                if (soloManifiesto) return r;
                foreach (Pieza p in r.Piezas)
                {
                    if (!RocolaOsArchivos.EsArchivoNormal(p.Ruta)) { r.Malo = "le falta " + p.Nombre + "."; return r; }
                    if (new FileInfo(p.Ruta).Length != p.Bytes) { r.Malo = p.Nombre + " no mide lo que dice el manifiesto (se tocó o se cortó)."; return r; }
                    if (Sha(p.Ruta) != p.Sha) { r.Malo = p.Nombre + " no es el que se guardó (su suma no cuadra)."; return r; }
                }
            }
            catch (Exception ex) { r.Malo = "no se pudo leer (" + ex.Message + ")."; }
            return r;
        }

        // COPIARLO A LA CARPETA DE DATOS (datos/.respaldo-por-traer-tmp) y comprobarlo otra vez ahi. null: listo; si no, el motivo.
        internal static string Prepara(Respaldo r)
        {
            string tmp = Path.Combine(DatosXp, PendienteTmp);
            try
            {
                Quita(tmp); Quita(Path.Combine(DatosXp, Pendiente));
                long libre = long.MaxValue / 4;
                try { libre = new DriveInfo(DatosXp).AvailableFreeSpace; } catch { }
                if (libre < r.Bytes * 2 + 1024 * 1024) return "no hay sitio en la rocola para traerlo (hacen falta " + RocolaOsGuardaUsb.Tam(r.Bytes * 2) + ").";
                Directory.CreateDirectory(tmp);
                int n = 0;
                foreach (Pieza p in r.Piezas)
                {
                    if (cierre) throw new OperationCanceledException();
                    queHace = "Leyendo el respaldo… " + (++n) + " de " + r.Piezas.Count;
                    using (FileStream o = new FileStream(p.Ruta, FileMode.Open, FileAccess.Read, FileShare.Read))
                    using (FileStream d = new FileStream(Path.Combine(tmp, p.Nombre), FileMode.CreateNew, FileAccess.Write, FileShare.None)) { o.CopyTo(d); d.Flush(true); }
                }
                File.Copy(Path.Combine(r.Ruta, Manifiesto), Path.Combine(tmp, Manifiesto));
                Respaldo otra = Comprueba(tmp);
                if (otra.Malo != null) { Quita(tmp); return "se copió mal a la rocola: " + otra.Malo; }
                return null;
            }
            catch (Exception ex) { Quita(tmp); return ex is OperationCanceledException ? "la rocola se estaba cerrando." : ex.Message; }
        }
        // EL «SI»: el respaldo copiado queda pendiente para la rocola que viene (la reapertura la pide quien llama)
        internal static string Confirma()
        {
            string tmp = Path.Combine(DatosXp, PendienteTmp), pen = Path.Combine(DatosXp, Pendiente);
            try
            {
                if (!Directory.Exists(tmp)) return "El respaldo ya no está listo: vuelve a traerlo de la memoria.";
                Respaldo r = Comprueba(tmp);
                if (r.Malo != null) { Quita(tmp); return "El respaldo copiado no cuadra: " + r.Malo; }
                Quita(pen);
                Directory.Move(tmp, pen);
                string _; RocolaOsArchivos.CorreOrden("sync", new string[0], 60000, out _);
                return null;
            }
            catch (Exception ex) { return "No se pudo dejar listo: " + ex.Message; }
        }
        internal static void Cancela() { Quita(Path.Combine(DatosXp, PendienteTmp)); listo = null; }
        private static void Quita(string d) { try { if (Directory.Exists(d)) Directory.Delete(d, true); } catch { } }

        // AL EMPEZAR LA ROCOLA (gancho g1720, Main de Program.cs, antes de leer nada): si hay un respaldo pendiente, lo de ahora se aparta en
        // datos/antes-del-respaldo-FECHA y el respaldo se pone en su sitio. Sin Rocola OS o sin respaldo pendiente, nada.
        internal static string Traido;   // para la ventana: «se trajo el respaldo del ...»
        internal static void TraePendiente()
        {
            try
            {
                if (!RocolaOs.Activo) return;
                Instala(DateTime.Now);
            }
            catch (Exception ex) { try { RocolaOs.Falla(RocolaOsDueno.Bitacora, "poner el respaldo traido de la USB", ex); } catch { } }
        }
        // (las pruebas lo llaman con sus carpetas) devuelve la carpeta «antes del respaldo» o null si no habia nada pendiente.
        // (La 59, bug sistema-4) QUE AGUANTE UN CORTE A MEDIAS: antes de mover nada se deja en la carpeta pendiente la marca INSTALANDO (con el nombre
        // de la carpeta «antes», bajada al disco). Si se va la luz (o algo truena) a la mitad, la siguiente vez que abre la rocola ve la marca y TERMINA
        // de poner lo que falta en vez de comprobar los archivos (lo ya puesto ya no esta en la pendiente y antes eso la hacia «mala»: se apartaba y se
        // decia «todo sigue como estaba» con la mitad de las tablas del respaldo y una sin archivo). Cada pieza se puede repetir sin perder nada: lo de
        // antes que ya esta aparte no se vuelve a apartar (lo que haya en su sitio es nuestro y se quita), y la mezcla de los renglones con llave se
        // hace en un archivo aparte, no sobre el del respaldo.
        internal const string Instalando = "INSTALANDO", Puesto = ".respaldo-puesto";
        internal static int PruebaCortaEn = -1;   // (solo las pruebas) «se va la luz» en esa pieza (0 la primera), con lo de ahora ya apartado
        internal static string Instala(DateTime ahora)
        {
            Quita(Path.Combine(DatosXp, Puesto));   // (lo que quedo de uno ya puesto si se fue la luz al quitarlo)
            string pen = Path.Combine(DatosXp, Pendiente);
            if (!Directory.Exists(pen)) return null;
            string marca = Path.Combine(pen, Instalando);
            string antes = LeeMarca(marca);
            bool sigue = antes != null;   // se habia quedado a medias: se termina
            Respaldo r = Comprueba(pen, sigue);
            if (r.Malo != null)
            {
                string malo = Path.Combine(DatosXp, ".respaldo-malo-" + ahora.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture));
                try { Directory.Move(pen, malo); } catch { Quita(pen); }
                RocolaOs.Apunta(RocolaOsDueno.Bitacora, sigue
                    ? "el respaldo que se estaba poniendo se quedo a medias y no se pudo terminar: " + r.Malo + " (lo de antes esta aparte en " + antes + ")"
                    : "el respaldo pendiente NO se puso: " + r.Malo + " (todo sigue como estaba)");
                return null;
            }
            if (!sigue)
            {
                string nombre = Antes + ahora.ToString("yyyy-MM-dd-HHmmss", CultureInfo.InvariantCulture), n0 = nombre;
                for (int k = 2; Directory.Exists(Path.Combine(DatosXp, nombre)); k++) nombre = n0 + "-" + k.ToString(CultureInfo.InvariantCulture);   // (nunca una que ya tenga algo)
                antes = Path.Combine(DatosXp, nombre);
                AlDisco(marca, nombre + "\n");   // (primero la marca: si se va la luz antes de crear la carpeta, la siguiente vez la crea)
                Directory.CreateDirectory(antes);
            }
            List<string> secretos = RocolaOsGuardaUsb.ValoresSecretos();
            int puestos = 0, i = -1;
            foreach (Pieza p in r.Piezas)
            {
                i++;
                string nuevo = Path.Combine(pen, p.Nombre);
                if (!File.Exists(nuevo)) { puestos++; continue; }   // (ya se puso la vez que se corto)
                string dir = DirDe(p.Origen), dest = Path.Combine(dir, p.Nombre);
                string aparte = Path.Combine(antes, p.Origen);
                Directory.CreateDirectory(aparte);
                foreach (string suf in new[] { "", ".bak", ".tmp" })
                {
                    string a = dest + suf;
                    if (!File.Exists(a)) continue;
                    string b = Path.Combine(aparte, p.Nombre + suf);
                    // si lo de antes ya esta aparte (se corto despues de apartarlo), lo que hay en su sitio es nuestro: se quita (nunca se pisa lo apartado)
                    if (File.Exists(b)) File.Delete(a); else File.Move(a, b);
                }
                if (i == PruebaCortaEn) throw new IOException("se fue la luz a la mitad (prueba)");
                string viejo = Path.Combine(aparte, p.Nombre), poner = nuevo;
                // los renglones con llave que no viajaron: se quedan los de ahora (en un archivo aparte: el del respaldo no se toca hasta que se puso)
                if (p.Quitados > 0 && File.Exists(viejo) && secretos.Count > 0)
                {
                    StringBuilder extra = new StringBuilder();
                    foreach (string ln in File.ReadAllLines(viejo))
                        foreach (string x in secretos) if (x.Length > 0 && ln.IndexOf(x, StringComparison.Ordinal) >= 0) { extra.Append(ln).Append('\n'); break; }
                    if (extra.Length > 0)
                    {
                        string t = File.ReadAllText(nuevo);
                        poner = Path.Combine(pen, "." + p.Nombre + ".con-llaves");
                        AlDisco(poner, t + (t.Length > 0 && !t.EndsWith("\n", StringComparison.Ordinal) ? "\n" : "") + extra);
                    }
                }
                File.Move(poner, dest);
                if (poner != nuevo) File.Delete(nuevo);
                puestos++;
            }
            // ya todo en su sitio: la pendiente se quita de una vez (cambio de nombre y despues se borra; si se va la luz ahi, ya no queda nada pendiente)
            string puesto = Path.Combine(DatosXp, Puesto);
            try { Directory.Move(pen, puesto); } catch { }
            Quita(puesto); Quita(pen);
            string _; RocolaOsArchivos.CorreOrden("sync", new string[0], 60000, out _);
            Traido = "Se trajo el respaldo " + RocolaOsDueno.Cuando(r.Cuando) + " (" + puestos + " archivos). Lo de antes quedó en «" + Path.GetFileName(antes) + "».";
            RocolaOs.Apunta(RocolaOsDueno.Bitacora, (sigue ? "se termino de poner el respaldo de la USB que se habia quedado a medias (un corte), guardado " : "se puso el respaldo de la USB guardado ")
                + r.Cuando.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + ": " + puestos + " archivos; lo de antes, aparte en " + antes);
            return antes;
        }
        // la marca de «se esta poniendo»: la carpeta «antes» (solo un nombre suyo, dentro de los datos), o null si no hay marca o no se entiende
        private static string LeeMarca(string marca)
        {
            try
            {
                if (!File.Exists(marca)) return null;
                string n = File.ReadAllText(marca).Trim();
                if (!n.StartsWith(Antes, StringComparison.Ordinal) || n.IndexOf('/') >= 0 || n.IndexOf('\\') >= 0 || n.Length > 80) return null;
                string a = Path.Combine(DatosXp, n);
                Directory.CreateDirectory(a);
                return a;
            }
            catch { return null; }
        }
        // escribir un archivo chico y bajarlo al disco antes de seguir
        private static void AlDisco(string ruta, string texto)
        {
            byte[] b = new UTF8Encoding(false).GetBytes(texto);
            using (FileStream f = new FileStream(ruta, FileMode.Create, FileAccess.Write, FileShare.None)) { f.Write(b, 0, b.Length); f.Flush(true); }
        }

        // ================================================================== el estado que ve la ventana
        private static int corriendo;
        private static volatile bool cierre;
        private static volatile string queHace, mensaje; private static volatile bool mensajeBien; private static long mensajeHastaMs;
        internal static bool Corriendo { get { return Volatile.Read(ref corriendo) != 0; } }
        internal static string QueHace { get { return queHace; } }
        internal static string Mensaje(out bool bien) { bien = mensajeBien; return mensaje != null && Environment.TickCount64 < Interlocked.Read(ref mensajeHastaMs) ? mensaje : null; }
        private static void Dice(string t, bool bien, int segundos) { mensajeBien = bien; mensaje = t; Interlocked.Exchange(ref mensajeHastaMs, Environment.TickCount64 + segundos * 1000L); }
        internal static void Para() { cierre = true; }

        // el respaldo ya copiado a la rocola, esperando el «Si» (null: ninguno), y los que hay en la memoria para elegir otro
        internal static volatile Respaldo listo;
        internal static volatile string[] enMemoria = new string[0];
        private static int elegido;

        // por que no se puede ahora (null: se puede)
        internal static string NoSePuede()
        {
            if (!RocolaOsDueno.Respaldo) return "Necesita Rocola OS y «respaldo_usb» encendida.";
            if (RocolaOsGuardaUsb.Corriendo) return "Se está sacando la bitácora a la memoria: espera a que acabe.";
            RocolaOsMemoriaUsb m = RocolaOsGuardaUsb.Elegida();
            if (m == null) return "No hay ninguna memoria USB puesta. Conéctala y espera unos segundos.";
            if (m.Motivo != null) return m.Motivo;
            return null;
        }

        internal static bool EmpiezaGuardar()
        {
            RocolaOsMemoriaUsb m = RocolaOsGuardaUsb.Elegida();
            if (NoSePuede() != null || m == null || Interlocked.CompareExchange(ref corriendo, 1, 0) != 0) return false;
            cierre = false; queHace = "Abriendo la memoria…"; Dice(null, false, 0);
            RocolaOs.Hilo("dueno:respaldo-guarda", delegate { TrabajaGuardar(m); });
            return true;
        }
        internal static void TrabajaGuardar(RocolaOsMemoriaUsb m)
        {
            RocolaOsGuardaUsb.Montaje mo = null;
            try
            {
                string motivo;
                mo = RocolaOsGuardaUsb.Monta(m, out motivo);
                if (mo == null) { Dice(motivo, false, 300); RocolaOs.Apunta(RocolaOsDueno.Bitacora, "respaldo en la USB " + m.Dev + ": no se pudo abrir: " + motivo); return; }
                Hecho h = Escribe(mo.Raiz, DateTime.Now);
                queHace = "Soltando la memoria…";
                string suelto = RocolaOsGuardaUsb.Suelta(mo); mo = null;
                if (h.Error != null) { Dice("No se guardó: " + h.Error + (suelto != null ? " Además, " + suelto + "." : ""), false, 300); RocolaOs.Apunta(RocolaOsDueno.Bitacora, "respaldo en la USB " + m.Dev + ": no se guardo: " + h.Error); return; }
                Form1.C59RespaldoHecho(DateTime.Now);   // (la 59) el celular nuevo dice de cuando es el ultimo respaldo
                RocolaOs.Apunta(RocolaOsDueno.Bitacora, "respaldo en la USB " + m.Dev + ": " + h.Archivos + " archivos, " + RocolaOsGuardaUsb.Tam(h.Bytes) + " (carpeta " + h.Carpeta + ")"
                    + (h.Saltados.Count > 0 ? "; no van " + string.Join(", ", h.Saltados) : "") + (h.Quitados > 0 ? "; " + h.Quitados + " renglones con llave fuera" : "") + (suelto != null ? "; " + suelto : ""));
                Dice(suelto != null
                    ? "Guardado en «" + h.Carpeta + "», pero " + suelto + ". No la quites todavía."
                    : "Guardado a las " + DateTime.Now.ToString("HH:mm", CultureInfo.InvariantCulture) + ": " + (h.Archivos + 2) + " archivos, " + RocolaOsGuardaUsb.Tam(h.Bytes) + ".\nCarpeta «" + h.Carpeta + "». Se puede sacar la memoria.", suelto == null, 900);
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsDueno.Bitacora, "guardar el respaldo en la USB", ex); Dice("No se guardó: " + ex.Message, false, 300); }
            finally { if (mo != null) { try { RocolaOsGuardaUsb.Suelta(mo); } catch { } } queHace = null; Volatile.Write(ref corriendo, 0); }
        }

        // TRAER: 'otro' = el siguiente mas viejo de la misma memoria
        internal static bool EmpiezaTraer(bool otro)
        {
            RocolaOsMemoriaUsb m = RocolaOsGuardaUsb.Elegida();
            if (NoSePuede() != null || m == null || Interlocked.CompareExchange(ref corriendo, 1, 0) != 0) return false;
            if (otro) elegido++; else elegido = 0;
            cierre = false; queHace = "Abriendo la memoria…"; Dice(null, false, 0); listo = null;
            int cual = elegido;
            RocolaOs.Hilo("dueno:respaldo-trae", delegate { TrabajaTraer(m, cual); });
            return true;
        }
        internal static void TrabajaTraer(RocolaOsMemoriaUsb m, int cual)
        {
            RocolaOsGuardaUsb.Montaje mo = null;
            try
            {
                string motivo;
                mo = MontaSoloLectura(m, out motivo);
                if (mo == null) { Dice(motivo, false, 300); return; }
                List<string> cs = Carpetas(mo.Raiz);
                enMemoria = cs.ToArray();
                if (cs.Count == 0) { Dice("En esa memoria no hay ningún respaldo de la rocola (carpetas «rocola-respaldo-…»).", false, 300); return; }
                if (cual >= cs.Count) { cual = 0; elegido = 0; }
                queHace = "Comprobando el respaldo…";
                Respaldo r = Comprueba(Path.Combine(mo.Raiz, cs[cual]));
                if (r.Malo != null)
                {
                    RocolaOs.Apunta(RocolaOsDueno.Bitacora, "respaldo de la USB " + cs[cual] + " rechazado: " + r.Malo);
                    Dice("El respaldo «" + cs[cual] + "» no se puede usar: " + r.Malo + " No se tocó nada." + (cs.Count > 1 ? " Prueba con otro." : ""), false, 600);
                    return;
                }
                string mal = Prepara(r);
                if (mal != null) { Dice("No se pudo traer: " + mal, false, 300); return; }
                r.Ruta = null;
                listo = r;
                RocolaOs.Apunta(RocolaOsDueno.Bitacora, "respaldo de la USB " + r.Carpeta + " comprobado y copiado a la rocola (" + r.Piezas.Count + " archivos); espera el si del dueno");
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsDueno.Bitacora, "traer el respaldo de la USB", ex); Dice("No se pudo traer: " + ex.Message, false, 300); }
            finally { if (mo != null) { try { RocolaOsGuardaUsb.Suelta(mo); } catch { } } queHace = null; Volatile.Write(ref corriendo, 0); }
        }
        // para LEER no se escribe nada: si ya esta montada se usa como esta; si no, de solo lectura (nunca con force)
        private static RocolaOsGuardaUsb.Montaje MontaSoloLectura(RocolaOsMemoriaUsb m, out string motivo)
        {
            motivo = null;
            if (m.Falsa != null) return new RocolaOsGuardaUsb.Montaje { Raiz = m.Falsa };
            string ya = RocolaOsGuardaUsb.MontajeDe(m);
            if (ya != null) return new RocolaOsGuardaUsb.Montaje { Raiz = ya.Split('\t')[0] };
            string donde = RocolaOsGuardaUsb.DirMontaje(m), sal;
            try { Directory.CreateDirectory(donde); } catch (Exception ex) { motivo = "No se pudo preparar el sitio donde montar la memoria (" + ex.Message + ")."; return null; }
            string tipo = m.Tipo == "ntfs" ? "ntfs3" : m.Tipo;
            int r = RocolaOsArchivos.CorreOrden("mount", new[] { "-t", tipo, "-o", "ro,nosuid,nodev,noexec", m.Aparato, donde }, 30000, out sal);
            if (r != 0) { try { Directory.Delete(donde); } catch { } motivo = "No se pudo abrir la memoria" + (RocolaOsGuardaUsb.Ultimo(sal).Length > 0 ? " (" + RocolaOsGuardaUsb.Ultimo(sal) + ")" : "") + "."; return null; }
            return new RocolaOsGuardaUsb.Montaje { Raiz = donde, Punto = donde, LoMonteYo = true };
        }

        // EL «SI» DESDE LA VENTANA: deja el respaldo pendiente y reabre la rocola conservando creditos, cola y lo que suena
        internal static string Usa()
        {
            Respaldo r = listo;
            if (r == null) return "No hay ningún respaldo listo.";
            string mal = Confirma();
            if (mal != null) { Dice(mal, false, 300); return mal; }
            listo = null;
            RocolaOs.Apunta(RocolaOsDueno.Bitacora, "el dueno dijo que si al respaldo " + r.Carpeta + ": la rocola se reabre para ponerlo");
            RocolaOs.ReabreConservando("poner el respaldo de la memoria USB");
            return null;
        }

        // al arrancar: memorias que quedaron montadas (lo mismo que «Sacar la bitacora») y un respaldo copiado sin el «Si»
        internal static void LimpiaRestos()
        {
            RocolaOsGuardaUsb.LimpiaRestos();
            Quita(Path.Combine(DatosXp, PendienteTmp));
        }
    }
}
