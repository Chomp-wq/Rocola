// LA 55, B2 (14-12-2026): MAS DIAS DE BITACORA, Y QUE LA MEMORIA USB Y EL TELEFONO LOS SAQUEN TODOS.
//
// POR QUE: XP borra una bitacora ENTERA en cuanto pasa de su tope (Bitacora.Pega en Codigo/MedidasBitacora.cs: rocola_os_bitacora.txt y
// rocola_error.txt a 256 KB, rocola_diagnostico.txt a 2 MB). La memoria USB que llego del bar traia un dia: lo de antes ya se habia borrado.
// Los nombres «rocola_os_bitacora.txt.1» y «rocola_error.txt.1» que buscan la memoria USB y el telefono (RocolaOs.GuardaUsb.cs) no los
// escribia nadie.
//
// QUE HACE (g1205, en Bitacora.Pega, la linea del tope; vale para todo lo que pasa por Bitacora con tope): cuando una bitacora pasa de su
// tope, la parte llena NO se borra:
//   - con el espacio de Rocola OS (lo aprendido agrandado a unos 20 GB: lo grande, ROCOLA_IA_DATOS, esta DENTRO de la raiz de los datos y
//     ese sistema de archivos mide 4 GB o mas, Form1.EspacioPropioBytes) y al menos 256 MB libres ahi (DatosGrandes.ReservaBytes), se muda a
//     <lo grande>/bitacoras/ con la fecha y la hora en el nombre (rocola_os_bitacora-2026-12-14-221503.txt). Es el mismo sistema de archivos:
//     mudarla es solo cambiarle el nombre. Ahi se quedan las de los ultimos 30 dias, como mucho 32 MB por bitacora y 96 MB entre todas: al
//     pasar de eso se borran primero las mas viejas. Nada se escribe suelto en el disco de la musica (si lo grande esta ahi, no cuenta);
//   - sin ese espacio, queda UNA parte anterior junto a la bitacora (rocola_os_bitacora.txt.1, el nombre que ya buscaban la memoria USB y el
//     telefono; la nueva pisa a la vieja);
//   - con lo aprendido apretado (DatosGrandes.ContieneA: la carpeta de datos de 512 MB que se lleno el 5-12-2026) o sin Rocola OS, se borra
//     como en XP. Si mudarla falla por lo que sea, tambien: la bitacora nunca pasa de su tope.
// La memoria USB de Ctrl+F3 -> Equipo y «Sacar la bitacora» del telefono (que usa la misma lista) sacan ademas todas las partes guardadas,
// la mas nueva primero. Nada cambia en lo que se ve ni en lo que se oye. La prueba: `rocola-xp --prueba-bitacora-dias`
// (RocolaOs.BitacoraDiasPrueba.cs).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Rocola
{
    internal static class RocolaOsBitacoraDias
    {
        internal const string Subcarpeta = "bitacoras";
        internal const string FormatoFecha = "yyyy-MM-dd-HHmmss";
        // (la prueba los baja)
        internal static int Dias = 30;
        internal static long TopePorBitacora = 32L * 1024 * 1024;
        internal static long TopeEntreTodas = 96L * 1024 * 1024;
        // (pruebas) con esto puesto las partes van y se buscan aqui, sin mirar el espacio
        internal static string CarpetaPrueba;

        internal enum Destino { Borra, Anterior, Partes }

        // Que hacer con la parte llena. Funcion pura (la prueba la recorre entera).
        internal static Destino Decide(bool rocolaOs, bool contenida, bool espacioPropio, long libre)
        {
            if (!rocolaOs) return Destino.Borra;
            if (espacioPropio && libre >= DatosGrandes.ReservaBytes) return Destino.Partes;
            if (contenida) return Destino.Borra;
            return Destino.Anterior;
        }

        // La carpeta de las partes (aunque no exista todavia): en lo grande. Para buscarlas no importa si hoy hay espacio propio.
        internal static string Carpeta()
        {
            string p = CarpetaPrueba;
            if (!string.IsNullOrEmpty(p)) return p;
            return DatosGrandes.Ruta(Subcarpeta);
        }

        // ¿'ruta' (algo de lo grande) esta dentro del espacio de Rocola OS? Lo grande en su sitio (ROCOLA_IA_DATOS), 'ruta' dentro de la raiz
        // de los datos y ese sistema de archivos de 4 GB o mas (Form1.EspacioPropioBytes). 'libre': lo que le queda. (Tambien el respaldo, B10.)
        internal static bool EnEspacioPropio(string ruta, out long libre)
        {
            libre = 0;
            try
            {
                if (!DatosGrandes.EnDiscoAparte || string.IsNullOrEmpty(ruta)) return false;
                string raiz = Path.GetFullPath(Form1.RocolaOsActualiza.DatosRaiz).TrimEnd('/') + "/";
                string g = Path.GetFullPath(ruta);
                if (!g.StartsWith(raiz, StringComparison.Ordinal)) return false;
                long total;
                if (!DatosGrandes.Ocupacion(out total, out libre)) return false;
                return total >= Form1.EspacioPropioBytes;
            }
            catch { return false; }
        }

        // (g1205) La bitacora 'fi' paso de su tope: se guarda (o se borra, como en XP). Llamada desde Bitacora.Pega, con su cerrojo del disco.
        internal static void Llena(FileInfo fi)
        {
            Destino d;
            string carpeta = null;
            try
            {
                if (!string.IsNullOrEmpty(CarpetaPrueba)) { d = Destino.Partes; carpeta = CarpetaPrueba; }
                else
                {
                    long libre = 0;
                    bool activo = RocolaOs.Activo;
                    bool propio = activo && EnEspacioPropio(DatosGrandes.Ruta(Subcarpeta), out libre);
                    d = Decide(activo, activo && DatosGrandes.ContieneA(fi.FullName), propio, libre);
                    if (d == Destino.Partes) carpeta = Carpeta();
                }
            }
            catch { d = Destino.Borra; }
            Guarda(fi.FullName, DateTime.Now, d, carpeta);
        }

        // Hace lo decidido. Si no se puede guardar, se borra (como en XP). Devuelve donde quedo (null: borrada).
        internal static string Guarda(string ruta, DateTime ahora, Destino d, string carpeta)
        {
            try
            {
                if (d == Destino.Partes && !string.IsNullOrEmpty(carpeta))
                {
                    Directory.CreateDirectory(carpeta);
                    string bas = Path.GetFileNameWithoutExtension(ruta), ext = Path.GetExtension(ruta);
                    string nombre = bas + "-" + ahora.ToString(FormatoFecha, CultureInfo.InvariantCulture);
                    string destino = Path.Combine(carpeta, nombre + ext);
                    for (int k = 2; File.Exists(destino) && k < 1000; k++) destino = Path.Combine(carpeta, nombre + "-" + k.ToString(CultureInfo.InvariantCulture) + ext);
                    File.Move(ruta, destino, false);
                    try { Poda(carpeta, ahora); } catch { }
                    return destino;
                }
                if (d == Destino.Anterior)
                {
                    string anterior = ruta + ".1";
                    File.Move(ruta, anterior, true);
                    return anterior;
                }
            }
            catch { }
            try { if (File.Exists(ruta)) File.Delete(ruta); } catch { }
            return null;
        }

        // El nombre de una parte: «<bitacora>-yyyy-MM-dd-HHmmss[-k].<ext>». false si no es una parte (lo demas de la carpeta no se toca).
        internal static bool Lee(string archivo, out string bitacora, out DateTime fecha) { int k; return Lee(archivo, out bitacora, out fecha, out k); }
        // k: 1 la primera de ese segundo, 2 la de «-2»...
        internal static bool Lee(string archivo, out string bitacora, out DateTime fecha, out int k)
        {
            bitacora = null; fecha = default(DateTime); k = 1;
            string n = Path.GetFileNameWithoutExtension(archivo ?? "");
            int g = n.LastIndexOf('-');
            if (g > 0 && n.Length - g - 1 >= 1 && n.Length - g - 1 <= 3 && SoloDigitos(n, g + 1))
            {
                string sin = n.Substring(0, g);
                if (Fecha(sin, out fecha)) { k = int.Parse(n.Substring(g + 1), CultureInfo.InvariantCulture); n = sin; }
            }
            int lf = FormatoFecha.Length;
            if (n.Length < lf + 2 || n[n.Length - lf - 1] != '-' || !Fecha(n, out fecha)) return false;
            bitacora = n.Substring(0, n.Length - lf - 1);
            return true;
        }
        private static bool SoloDigitos(string s, int desde)
        {
            for (int i = desde; i < s.Length; i++) if (s[i] < '0' || s[i] > '9') return false;
            return true;
        }
        // las ultimas 17 letras de 'n' son una fecha
        private static bool Fecha(string n, out DateTime fecha)
        {
            fecha = default(DateTime);
            int lf = FormatoFecha.Length;
            return n.Length > lf && DateTime.TryParseExact(n.Substring(n.Length - lf), FormatoFecha, CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha);
        }

        internal sealed class Parte { internal string Ruta, Nombre, Bitacora, Que; internal DateTime Fecha; internal int Orden; internal long Bytes; }

        // Las partes de una carpeta, la mas nueva primero.
        internal static List<Parte> PartesDe(string carpeta)
        {
            List<Parte> l = new List<Parte>();
            try
            {
                if (string.IsNullOrEmpty(carpeta) || !Directory.Exists(carpeta)) return l;
                foreach (string f in Directory.GetFiles(carpeta))
                {
                    string b; DateTime fe; int k;
                    if (!Lee(f, out b, out fe, out k)) continue;
                    long bytes = 0; try { bytes = new FileInfo(f).Length; } catch { }
                    l.Add(new Parte { Ruta = f, Nombre = Path.GetFileName(f), Bitacora = b, Fecha = fe, Orden = k, Bytes = bytes, Que = Que(b, fe) });
                }
            }
            catch { }
            // (en el mismo segundo, la de «-2» es mas nueva que la primera)
            l.Sort((x, y) => { int c = y.Fecha.CompareTo(x.Fecha); if (c == 0) c = y.Orden.CompareTo(x.Orden); return c != 0 ? c : string.CompareOrdinal(y.Nombre, x.Nombre); });
            return l;
        }
        // (la memoria USB y el telefono: RocolaOs.GuardaUsb.cs, Lista)
        internal static List<Parte> Partes() { return PartesDe(Carpeta()); }

        private static string Que(string bitacora, DateTime fecha)
        {
            string q;
            switch (bitacora)
            {
                case "rocola_os_bitacora": q = "la bitacora de Rocola OS"; break;
                case "rocola_error": q = "los errores del programa"; break;
                case "rocola_diagnostico": q = "el diagnostico de XP"; break;
                default: q = "la bitacora " + bitacora; break;
            }
            return q + ", una parte anterior (se lleno el " + fecha.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture) + " a las "
                + fecha.ToString("HH:mm", CultureInfo.InvariantCulture) + ")";
        }

        // Lo que se queda: los ultimos 'Dias' dias, como mucho TopePorBitacora por bitacora y TopeEntreTodas entre todas; se van las mas viejas.
        internal static int Poda(string carpeta, DateTime ahora)
        {
            List<Parte> l = PartesDe(carpeta);   // (la mas nueva primero)
            int quitadas = 0;
            DateTime limite = ahora.AddDays(-Dias);
            // (la 65) LA HORA MAL, como los respaldos (RespaldoDias.Orden) y las pedidas (Pedidas.Recorta). Adelantada (el BIOS en 2027 o 2038) hacia viejas TODAS las partes y la
            // primera bitacora que se llenaba las borraba: si por la edad se fuera la mitad o mas, esa vez no (los topes de tamano siguen valiendo). Y con la hora creible, las que
            // dicen ser de dentro de mas de 2 dias (se guardaron con ella adelantada) van detras de todas: si no, contaban como las mas nuevas para siempre
            int viejas = 0; foreach (Parte p in l) if (p.Fecha < limite) viejas++;
            if (viejas > 0 && viejas * 2 >= l.Count) limite = DateTime.MinValue;
            if (l.Count > 0 && l[0].Fecha > ahora.AddDays(2) && Form1.RocolaOsRelojCreible(ahora))
            {
                List<Parte> futuras = l.FindAll(p => p.Fecha > ahora.AddDays(2));
                l.RemoveAll(p => p.Fecha > ahora.AddDays(2)); l.AddRange(futuras);
            }
            Dictionary<string, long> porBitacora = new Dictionary<string, long>(StringComparer.Ordinal);
            long todas = 0;
            foreach (Parte p in l)
            {
                long ya; porBitacora.TryGetValue(p.Bitacora, out ya);
                bool fuera = p.Fecha < limite || ya + p.Bytes > TopePorBitacora || todas + p.Bytes > TopeEntreTodas;
                if (fuera)
                {
                    try { File.Delete(p.Ruta); quitadas++; continue; } catch { }
                }
                porBitacora[p.Bitacora] = ya + p.Bytes; todas += p.Bytes;
            }
            return quitadas;
        }
    }
}
