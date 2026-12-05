// ROCOLA OS (sistema-49, encargo TE, 4-12-2026): LAS FUNCIONES EXTRA DE LA PAGINA DEL TELEFONO que SACAN COSAS de la rocola (decision del dueno, la maqueta: las tres recomendadas).
//   SACAR LA BITACORA   prepara un .zip con LO MISMO que guarda la memoria USB (RocolaOs.GuardaUsb.cs: su Lista(), su regla de nunca llaves -NoSeCopia- y su Redacta, que tapa con
//                       «[llave]» el valor de cualquier llave que se hubiera colado en una bitacora; no se copia nada de eso) y el telefono lo descarga. El .zip se arma en un hilo de
//                       fondo (nice 19) en /run (memoria: no gasta el disco), se borra a la media hora o al pedir otro, y las llaves NO van (ni las de los telefonos: esa lista no esta en Lista()).
//   SACAR EL DIAGNOSTICO pide el «Diagnostico completo» de Ctrl+F3 -> Equipo (RocolaOs.Vida.cs, V3: RocolaOsVidaDiagnostico) y empieza cuando la rocola esta LIBRE (sin musica, cola ni
//                       creditos y sin botones tocados: RocolaOsLibre), hasta 6 horas de espera; cuando acaba, deja bajar el informe (rocola_diagnostico_FECHA.txt, tambien sin llaves).
// El estado de las dos cosas va en la foto que lee la pagina (Estado).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsTelefonoMas
    {
        private const string Nombre = RocolaOsTelefono.Nombre;
        internal const long TopeZip = 48L * 1024 * 1024;   // el .zip no pasa de esto
        private const int EsperaDiagnosticoHoras = 6, ViveZipMin = 30;

        // ================================================================== la bitacora
        private static readonly object cerrojo = new object();
        private static int preparando;
        private static string bitFase = "nada", bitTexto = "", bitNombre, bitRuta; private static long bitHechoMs;
        internal static string BitFase { get { lock (cerrojo) return bitFase; } }
        private static string DirZip { get { return RocolaOs.Run("rocola-telefono"); } }

        internal static bool PreparaBitacora(string quien)
        {
            if (Interlocked.Exchange(ref preparando, 1) != 0) return false;
            lock (cerrojo) { bitFase = "preparando"; bitTexto = "Preparando el archivo… (unos segundos)"; }
            QuitaZip();
            RocolaOs.Apunta(Nombre, "«" + quien + "» pide sacar la bitacora (un .zip)");
            RocolaOs.Hilo("telefono:bitacora", () =>
            {
                try { Arma(); }
                catch (Exception ex)
                {
                    RocolaOs.Falla(Nombre, "armar el .zip de la bitacora", ex);
                    try { foreach (string n in Directory.GetFiles(DirZip, "rocola-*.zip.n")) File.Delete(n); } catch { }   // (T8: el temporal a medias no se queda en /run)
                    lock (cerrojo) { bitFase = "error"; bitTexto = "No se pudo preparar el archivo: " + ex.Message; }
                }
                finally { Volatile.Write(ref preparando, 0); }
            });
            return true;
        }

        private static void Arma()
        {
            DateTime ahora = DateTime.Now;
            string nombre = "rocola-" + ahora.ToString("yyyy-MM-dd-HHmm", CultureInfo.InvariantCulture) + ".zip";
            string dir = DirZip; Directory.CreateDirectory(dir);
            string ruta = Path.Combine(dir, nombre), tmp = ruta + ".n";
            List<string> secretos = RocolaOsGuardaUsb.ValoresSecretos();
            List<RocolaOsGuardaUsb.Item> lista = RocolaOsGuardaUsb.Lista();
            int n = 0, saltados = 0, tapados = 0; long bytes = 0;
            StringBuilder leeme = new StringBuilder();
            leeme.Append("Esto es lo que la rocola saco de si misma el ").Append(ahora.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)).Append(" a pedido de un telefono enlazado.\n")
                .Append("Son los mismos archivos que guarda «Sacar la bitacora» en una memoria USB (Ctrl+F3 -> Equipo). NUNCA lleva llaves ni cuentas: los archivos de llave no se copian y,\n")
                .Append("si una llave se hubiera colado dentro de una bitacora, su contenido se tapa con «[llave]». De un archivo de mas de 16 MB solo va el final.\n\nArchivos:\n");
            using (FileStream fs = new FileStream(tmp, FileMode.Create, FileAccess.Write))
            using (ZipArchive z = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                foreach (RocolaOsGuardaUsb.Item it in lista)
                {
                    if (it.Ruta != null && RocolaOsGuardaUsb.NoSeCopia(it.Ruta) != null) { saltados++; continue; }
                    if (fs.Length > TopeZip) { saltados++; continue; }
                    byte[] b;
                    try { b = it.Ruta != null ? RocolaOsGuardaUsb.LeeFinal(it.Ruta, it.Tope) : it.Genera(); }
                    catch (Exception ex) { RocolaOs.Apunta(Nombre, "el .zip de la bitacora: no se pudo leer " + it.Nombre + " (" + ex.GetType().Name + ")"); saltados++; continue; }
                    int tap; b = RocolaOsGuardaUsb.Redacta(b, secretos, out tap); tapados += tap;
                    ZipArchiveEntry e = z.CreateEntry(it.Nombre, CompressionLevel.Optimal);
                    e.LastWriteTime = ahora;
                    using (Stream s = e.Open()) s.Write(b, 0, b.Length);
                    n++; bytes += b.Length;
                    leeme.Append("  ").Append(it.Nombre).Append(" - ").Append(RocolaOsGuardaUsb.Tam(b.Length)).Append(" - ").Append(it.Que).Append('\n');
                }
                ZipArchiveEntry l = z.CreateEntry("LEEME.txt", CompressionLevel.Optimal);
                using (Stream s = l.Open()) { byte[] lb = new UTF8Encoding(false).GetBytes(leeme.ToString()); s.Write(lb, 0, lb.Length); }
            }
            File.Move(tmp, ruta, true);
            long tam = new FileInfo(ruta).Length;
            lock (cerrojo)
            {
                bitRuta = ruta; bitNombre = nombre; bitHechoMs = Environment.TickCount64; bitFase = "lista";
                bitTexto = "Archivo listo: " + nombre + " (" + RocolaOsGuardaUsb.Tam(tam) + ", " + n + " archivos)";
            }
            RocolaOs.Apunta(Nombre, "bitacora para el telefono lista: " + n + " archivos, " + RocolaOsGuardaUsb.Tam(tam) + " en el .zip" + (saltados > 0 ? ", " + saltados + " sin copiar" : "") + (tapados > 0 ? ", " + tapados + " llave(s) tapadas" : ""));
        }

        // el .zip listo (null si no hay)
        internal static string RutaBitacora(out string ruta)
        {
            lock (cerrojo) { ruta = bitRuta; return bitFase == "lista" && bitRuta != null && File.Exists(bitRuta) ? bitNombre : null; }
        }
        private static void QuitaZip()
        {
            string r; lock (cerrojo) { r = bitRuta; bitRuta = null; bitNombre = null; if (bitFase == "lista") { bitFase = "nada"; bitTexto = ""; } }
            try { if (r != null && File.Exists(r)) File.Delete(r); } catch { }
        }
        // al cerrarse la rocola: no se deja ningun .zip en /run
        internal static void Limpia()
        {
            QuitaZip();
            try { string d = DirZip; if (Directory.Exists(d)) Directory.Delete(d, true); } catch { }
        }

        // ================================================================== el diagnostico
        private static string diaFase = "nada", diaTexto = "", diaRuta, diaNombre, diaQuien = "";
        private static long diaDesdeMs; private static DateTime diaInicioUtc;
        internal static string DiaFase { get { lock (cerrojo) return diaFase; } }

        internal static bool PideDiagnostico(string quien)
        {
            lock (cerrojo)
            {
                if (diaFase == "esperando" || diaFase == "corriendo") return false;
                diaFase = "esperando"; diaQuien = quien; diaDesdeMs = Environment.TickCount64; diaRuta = null; diaNombre = null;
                diaTexto = "Esperando a que la rocola esté libre (hasta " + EsperaDiagnosticoHoras + " horas)…";
            }
            RocolaOs.Apunta(Nombre, "«" + quien + "» pide el diagnostico completo (empieza cuando la rocola este libre)");
            return true;
        }
        internal static void CancelaDiagnostico(string quien)
        {
            lock (cerrojo) { if (diaFase != "esperando") return; diaFase = "nada"; diaTexto = ""; }
            RocolaOs.Apunta(Nombre, "«" + quien + "» cancela el diagnostico pedido");
        }

        // el latido (hilo de la pantalla): el pedido espera a que la rocola este libre y entonces corre el diagnostico completo; tambien quita el .zip viejo
        internal static void Late(Form1 f)
        {
            long ahora = Environment.TickCount64;
            string fase; lock (cerrojo) fase = diaFase;
            if (fase == "esperando")
            {
                if (ahora - diaDesdeMs > EsperaDiagnosticoHoras * 3600L * 1000L) { lock (cerrojo) { diaFase = "error"; diaTexto = "Pasaron " + EsperaDiagnosticoHoras + " horas sin que la rocola estuviera libre. Pídelo otra vez."; } }
                else if (f.RocolaOsLibre())
                {
                    lock (cerrojo) { diaFase = "corriendo"; diaTexto = "Midiendo… la pantalla de la rocola está ocupada unos minutos."; diaInicioUtc = DateTime.UtcNow.AddSeconds(-2); }
                    RocolaOs.Apunta(Nombre, "la rocola esta libre: corre el diagnostico completo pedido desde el telefono «" + diaQuien + "»");
                    bool puesto = RocolaOs.Encarga("telefono:diagnostico", () =>
                    {
                        // (T7: entre el latido y el encargo pudo tocarse un boton o entrar un credito: se vuelve a mirar y, si ya no esta libre, vuelve a esperar)
                        if (!f.RocolaOsLibre())
                        {
                            lock (cerrojo) { if (diaFase == "corriendo") { diaFase = "esperando"; diaTexto = "Esperando a que la rocola esté libre (hasta " + EsperaDiagnosticoHoras + " horas)…"; } }
                            return;
                        }
                        try { f.RocolaOsVidaDiagnostico(); }
                        catch (Exception ex) { RocolaOs.Falla(Nombre, "el diagnostico pedido desde el telefono", ex); }
                        Termina();
                    });
                    // (T7: si el encargo no se pudo poner, no queda «corriendo» para siempre -409 en cada nuevo pedido-: vuelve a esperar)
                    if (!puesto) lock (cerrojo) { if (diaFase == "corriendo") { diaFase = "esperando"; diaTexto = "Esperando a que la rocola esté libre (hasta " + EsperaDiagnosticoHoras + " horas)…"; } }
                }
            }
            if (fase == "esperando" || fase == "corriendo") { /* (el texto ya dice lo que pasa) */ }
            bool viejo; lock (cerrojo) viejo = bitFase == "lista" && ahora - bitHechoMs > ViveZipMin * 60000L;
            if (viejo) QuitaZip();
        }
        private static void Termina()
        {
            string mejor = null; DateTime mt = DateTime.MinValue;
            try
            {
                foreach (string d in new[] { RocolaOsGuardaUsb.DatosXp, RocolaOsGuardaUsb.DatosRaiz })
                {
                    if (!Directory.Exists(d)) continue;
                    foreach (string f in Directory.GetFiles(d, "rocola_diagnostico_*.txt"))
                    {
                        DateTime t = File.GetLastWriteTimeUtc(f);
                        if (t >= diaInicioUtc && t > mt) { mt = t; mejor = f; }
                    }
                }
            }
            catch { }
            lock (cerrojo)
            {
                if (mejor == null) { diaFase = "error"; diaTexto = "El diagnóstico no salió (la rocola estaba ocupada). Pídelo otra vez."; }
                else
                {
                    diaFase = "listo"; diaRuta = mejor; diaNombre = Path.GetFileName(mejor);
                    long tam = 0; try { tam = new FileInfo(mejor).Length; } catch { }
                    diaTexto = "Listo: " + diaNombre + " (" + RocolaOsGuardaUsb.Tam(tam) + ")";
                }
            }
            RocolaOs.Apunta(Nombre, mejor == null ? "el diagnostico pedido desde el telefono no dejo informe" : "el diagnostico pedido desde el telefono termino: " + Path.GetFileName(mejor));
        }

        // el informe del diagnostico, sin llaves (null si no hay)
        internal static string InformeDiagnostico(out byte[] contenido)
        {
            contenido = null; string ruta, nombre;
            lock (cerrojo) { if (diaFase != "listo") return null; ruta = diaRuta; nombre = diaNombre; }
            try
            {
                if (ruta == null || !File.Exists(ruta) || RocolaOsGuardaUsb.NoSeCopia(ruta) != null) return null;
                int tap; contenido = RocolaOsGuardaUsb.Redacta(RocolaOsGuardaUsb.LeeFinal(ruta, RocolaOsGuardaUsb.TopeArchivo), RocolaOsGuardaUsb.ValoresSecretos(), out tap);
                return nombre;
            }
            catch { return null; }
        }

        // lo que la foto del estado dice de las dos
        internal static void Estado(StringBuilder b)
        {
            lock (cerrojo)
            {
                b.Append("\"bitacora\":{\"fase\":").Append(RocolaOsTelefonoServidor.Q(bitFase)).Append(",\"texto\":").Append(RocolaOsTelefonoServidor.Q(bitTexto)).Append(",\"nombre\":").Append(RocolaOsTelefonoServidor.Q(bitNombre ?? "")).Append("},");
                b.Append("\"diagnostico\":{\"fase\":").Append(RocolaOsTelefonoServidor.Q(diaFase)).Append(",\"texto\":").Append(RocolaOsTelefonoServidor.Q(diaTexto)).Append('}');
            }
        }
    }
}
