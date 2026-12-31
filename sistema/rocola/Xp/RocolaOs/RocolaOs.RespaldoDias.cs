// LA 55, B10 (14-12-2026): UN RESPALDO DE LO APRENDIDO POR DIA, LOS ULTIMOS 7, Y UNA TABLA QUE UN APAGON DEJO EN CEROS VUELVE SOLA.
//
// POR QUE: el respaldo de XP (BackupLearnedData, Codigo/Form1.Datos.cs: las medidas, la ecualizacion, lo mas sonado, la biblioteca, los
// ajustes, las teclas...) se hace en CADA arranque y al cerrar el dia, y se quedan las 3 copias mas nuevas (PruneBackups). Con dos o tres
// arranques en un dia (un apagon, un reinicio) las tres son de ese mismo dia: si lo aprendido se estropeo ese dia, no hay nada de antes.
// Y nadie lo usaba solo: si una tabla quedaba en ceros, la rocola la leia asi (LeeLineasSeguro solo mira la copia .bak si la tabla esta
// VACIA) y el primer guardado entero de la sesion se llevaba tambien la copia.
//
// QUE HACE:
//   - EL RESPALDO (en RocolaOsRespaldoCuantos, RocolaOs.DatosContenida.cs; lo llama el gancho g890 despues de cada respaldo): en el espacio
//     de Rocola OS (el mismo que B2: RocolaOsBitacoraDias.EnEspacioPropio) y con al menos 256 MB libres, se quedan las 3 copias mas nuevas,
//     como XP, Y ADEMAS la mas nueva de cada uno de los ultimos 7 dias en que hubo respaldo (los dias que el bar no abrio no cuentan). Fuera
//     de ese espacio, todo como antes (una con lo grande contenido, tres si no). Las copias son las mismas carpetas de XP: solo cambia cuales
//     se borran.
//   - LA TABLA EN CEROS (g1206, al arrancar, justo despues de RecuperaGuardadosCortados de XP y antes de leer nada): si una de las tablas que
//     se respaldan existe pero es todo ceros (lo que deja un apagon cuando el tamano llego al disco y los datos no), vuelve de su copia .bak si
//     esta sana, y si no, de la copia sana mas nueva del respaldo. Queda dicho en rocola_error.txt (donde mira el dueno). Una tabla que FALTA
//     no se toca aqui (XP ya la trae de su .bak; si tampoco hay .bak puede ser que se borro a proposito), ni una vacia (XP ya lee la .bak).
// Solo con Rocola OS. Nada cambia en lo que se ve ni en lo que se oye. La prueba: `rocola-xp --prueba-respaldo-dias` (RocolaOs.RespaldoDiasPrueba.cs).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Rocola
{
    internal static class RocolaOsRespaldoDias
    {
        internal const int Recientes = 3;   // como XP
        internal const int Dias = 7, SinHoraMax = 20;

        internal sealed class Copia { internal string Ruta; internal DateTime Dia, Escrita; }

        // Las carpetas de respaldo que XP cuenta (PruneBackups): el nombre empieza por la fecha (yyyy-MM-dd, sola o seguida de «_»), no es un
        // enlace y tiene algun archivo. La mas nueva primero (como XP: por la fecha de la carpeta).
        internal static List<Copia> Validas(string raiz)
        {
            List<Copia> l = new List<Copia>();
            try
            {
                DirectoryInfo bd = new DirectoryInfo(raiz ?? "");
                if (string.IsNullOrEmpty(raiz) || !bd.Exists) return l;
                foreach (DirectoryInfo d in bd.GetDirectories())
                {
                    DateTime fecha;
                    if ((d.Attributes & FileAttributes.ReparsePoint) != 0 || d.Name.Length < 10 ||
                        !DateTime.TryParseExact(d.Name.Substring(0, 10), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha) ||
                        (d.Name.Length != 10 && d.Name[10] != '_')) continue;
                    if (d.GetFiles().Length == 0) continue;
                    l.Add(new Copia { Ruta = d.FullName, Dia = fecha.Date, Escrita = Orden(d) });
                }
            }
            catch { }
            l.Sort((a, b) => { int c = b.Escrita.CompareTo(a.Escrita); return c != 0 ? c : string.CompareOrdinal(b.Ruta, a.Ruta); });
            return l;
        }

        // (la 65, I) LA FECHA CON LA QUE SE ORDENA UNA COPIA. Si la rocola prendio alguna vez con la hora ADELANTADA (el BIOS en 2038), sus copias quedaban como
        // «las mas nuevas» para siempre: con el tope de 3 (o de 1) cada copia buena se borraba recien hecha, y una tabla en ceros volvia de la del futuro. Con la
        // hora creible, la que dice ser de dentro de mas de 2 dias va detras de todas. Sin Rocola OS, o con la hora atrasada, como XP.
        internal static Func<DateTime> Ahora = () => DateTime.Now;   // (las pruebas)
        internal static DateTime Orden(DirectoryInfo d) { DateTime e = d.LastWriteTime, h = DateTime.Now; return RocolaOs.Activo && e > h.AddDays(2) && Form1.RocolaOsRelojCreible(h) ? DateTime.MinValue.AddTicks(e.Ticks / 10000) : e; }

        // Se quedan las 'Recientes' mas nuevas y la mas nueva de cada uno de los ultimos 'Dias' dias con respaldo; las demas se borran.
        // Devuelve cuantas se borraron.
        internal static int Poda(string raiz)
        {
            // (barrido 70) con el reloj sin hora (la pila muerta: el ano 2000) la copia recien hecha es «la mas vieja» y se borraba: no se borra nada hasta que haya hora
            DateTime hoy = Ahora(); bool sinHora = RocolaOs.Activo && !Form1.RocolaOsRelojCreible(hoy);
            List<Copia> l = Validas(raiz);
            if (sinHora)
            {   // ... salvo si ya son muchas (una por arranque, meses sin hora): sobran las mas viejas de las hechas SIN hora; las 3 ultimas de esas y todas las que tienen fecha buena se quedan
                List<Copia> sin = l.FindAll(c => !Form1.RocolaOsRelojCreible(c.Escrita)); int fuera = 0;
                for (int i = sin.Count - 1; i >= Recientes && l.Count - fuera > SinHoraMax; i--) try { Directory.Delete(sin[i].Ruta, true); fuera++; } catch { }
                return fuera;
            }
            HashSet<DateTime> dias = new HashSet<DateTime>();
            int quitadas = 0;
            for (int i = 0; i < l.Count; i++)
            {
                bool queda = i < Recientes;
                if (!dias.Contains(l[i].Dia) && dias.Count < Dias) { dias.Add(l[i].Dia); queda = true; }
                if (queda) continue;
                try { Directory.Delete(l[i].Ruta, true); quitadas++; } catch { }
            }
            return quitadas;
        }

        // Todo ceros (y no vacia). Para en el primer byte que no es cero: una tabla sana se lee un solo trozo.
        internal static bool EnCeros(string ruta)
        {
            try
            {
                using (FileStream f = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    if (f.Length == 0) return false;
                    byte[] b = new byte[65536]; int n;
                    while ((n = f.Read(b, 0, b.Length)) > 0)
                        for (int i = 0; i < n; i++) if (b[i] != 0) return false;
                    return true;
                }
            }
            catch { return false; }
        }
        // Sirve para volver: existe, no esta vacia y no es todo ceros.
        internal static bool Sana(string ruta)
        {
            try { return File.Exists(ruta) && new FileInfo(ruta).Length > 0 && !EnCeros(ruta); }
            catch { return false; }
        }

        internal enum Vuelta { Nada, DeSuCopia, DelRespaldo, SinNadaSano }

        // La tabla 'ruta', si esta en ceros, vuelve de su .bak o del respaldo (la copia sana mas nueva). 'desde': de donde volvio.
        internal static Vuelta RecuperaTabla(string ruta, string raizRespaldo, out string desde)
        {
            desde = null;
            if (string.IsNullOrEmpty(ruta) || !File.Exists(ruta) || !EnCeros(ruta)) return Vuelta.Nada;
            string bak = ruta + ".bak";
            if (Sana(bak)) { Pon(bak, ruta); desde = bak; return Vuelta.DeSuCopia; }
            foreach (Copia c in Validas(raizRespaldo))
            {
                string f = Path.Combine(c.Ruta, Path.GetFileName(ruta));
                if (Sana(f)) { Pon(f, ruta); desde = c.Ruta; return Vuelta.DelRespaldo; }
            }
            return Vuelta.SinNadaSano;
        }
        // copiada a un temporal, al disco (fsync) y en su sitio de un tiron (el respaldo y la .bak se quedan como estaban)
        private static void Pon(string origen, string ruta)
        {
            string tmp = ruta + ".rocola-os-vuelve";
            using (FileStream o = new FileStream(origen, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (FileStream d = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                o.CopyTo(d);
                d.Flush(true);
            }
            File.Move(tmp, ruta, true);
        }
    }

    public partial class Form1
    {
        // (g1206) Al arrancar, antes de leer nada: las tablas que se respaldan que un apagon dejo en ceros vuelven (RocolaOsRespaldoDias). Las
        // mismas de RecuperaGuardadosCortados (Codigo/Form1.Datos.cs).
        private void RocolaOsTablasEnCeros()
        {
            if (!RocolaOs.Activo) return;
            string raiz = null;
            try { raiz = BackupBaseDir(); } catch { }
            string[] rutas = { ConfigFile, KeysFile(), LoudFile(), EqFile(), IntegFile(), LibStatsFile(), LibCacheFile(),
                               LetterTintFile(), DurFastFile(), RutaDatos("rocola_incompatibles.txt") };
            for (int i = 0; i < rutas.Length; i++)
            {
                try
                {
                    string desde;
                    RocolaOsRespaldoDias.Vuelta v = RocolaOsRespaldoDias.RecuperaTabla(rutas[i], raiz, out desde);
                    string n = Path.GetFileName(rutas[i]);
                    if (v == RocolaOsRespaldoDias.Vuelta.DeSuCopia) LogError("Tabla en ceros (un apagon): " + n + " recuperada de su copia", null);
                    else if (v == RocolaOsRespaldoDias.Vuelta.DelRespaldo) LogError("Tabla en ceros (un apagon): " + n + " recuperada del respaldo " + Path.GetFileName(desde), null);
                    else if (v == RocolaOsRespaldoDias.Vuelta.SinNadaSano) LogError("Tabla en ceros (un apagon): " + n + " sin copia ni respaldo sanos; se arranca como antes", null);
                }
                catch (Exception ex) { LogError("Tabla en ceros (un apagon): no se pudo recuperar " + Path.GetFileName(rutas[i]), ex); }
            }
        }
    }
}
