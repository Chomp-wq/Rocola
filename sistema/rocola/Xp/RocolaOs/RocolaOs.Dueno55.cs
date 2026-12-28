// LA 55, ENCARGO «DUENO» (15-12-2026; AGENTS.md, la entrada del 15-12-2026, y Pruebas/RocolaOs/maquetas-pendiente/TEXTOS.md): cuatro cosas para
// el dueno, cada una con SU CLAVE de rocola_os.txt, APAGADA DE FABRICA (con las cuatro apagadas la rocola sale igual que antes: ni la pestana
// «Respaldo» ni las filas nuevas del telefono, ni alias ni nada escondido):
//   respaldo_usb        X5: Ctrl+F3 -> Equipo -> «Respaldo»: guardar en una memoria USB lo aprendido y los ajustes (sin llaves) y traerlo de
//                       vuelta (RocolaOs.Dueno55Respaldo.cs y RocolaOs.Dueno55RespaldoTarjetas.cs)
//   telefono_semana     X8: en el telefono, «Y mas» -> «La semana»: monedas por dia de lunes a domingo contra la semana pasada y por hora
//                       (RocolaOs.Dueno55Semana.cs; una tabla de solo numeros, rocola_semana_monedas.txt)
//   revisa_biblioteca   X9: en el telefono, «Y mas» -> «Revisar la biblioteca»: artistas que parecen el mismo (juntar = un alias dentro de la
//                       rocola), canciones repetidas, discos sin portada y archivos danados; borrar = a la papelera de la musica, nunca se
//                       borra (RocolaOs.Dueno55Revisa.cs, RocolaOs.Dueno55Papelera.cs)
//   esconder            X10: en el telefono, «Esconder» junto a «Poner» en los resultados de buscar; lo escondido deja de salir en la pared,
//                       los discos y el buscador (MP3 propios y Spotify); el archivo no se toca (RocolaOs.Dueno55Esconder.cs)
// Lo del telefono corre en el hilo de la pantalla (lo manda RocolaOsTelefonoOrden: «api/dueno/...»), solo el telefono del dueno (un telefono de
// encargado, cuando exista, recibe 403: RocolaOsDueno.EsEncargado) y la bitacora apunta cada cosa con el nombre del telefono.
// La prueba: `rocola-xp --prueba-dueno55` (RocolaOs.Dueno55Prueba.cs) y Pruebas/RocolaOs/dueno55/prueba.sh.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace Rocola
{
    internal static class RocolaOsDueno
    {
        internal const string Funcion = "dueno";
        internal const string KRespaldo = "respaldo_usb", KSemana = "telefono_semana", KRevisa = "revisa_biblioteca", KEsconder = "esconder";
        internal const string Bitacora = "dueno";

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Registra()
        {
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = Funcion,
                Que = "lo del dueno de la 55: respaldo completo en una USB (X5), la semana en el telefono (X8), revisar la biblioteca con papelera (X9) y esconder canciones o discos (X10); cada una con su clave, encendidas de fabrica",
                DeFabrica = true,
                Claves = new[]
                {
                    RocolaOsClave.SiNo(KRespaldo, true, true, "Ctrl+F3 -> Equipo -> «Respaldo»: guardar lo aprendido y los ajustes en una memoria USB, sin llaves, y traerlos de vuelta (X5)"),
                    RocolaOsClave.SiNo(KSemana, true, true, "en el telefono, «La semana»: monedas por dia y por hora contra la semana pasada (X8; solo numeros)"),
                    RocolaOsClave.SiNo(KRevisa, true, true, "en el telefono, «Revisar la biblioteca»: artistas parecidos, repetidas, sin portada y danadas; borrar va a la papelera de la musica (X9)"),
                    RocolaOsClave.SiNo(KEsconder, true, true, "en el telefono, «Esconder» canciones o discos de la pared y el buscador; el archivo no se toca (X10)"),
                },
                Arranca = f => f.RocolaOsDuenoArranca(),
                Latido = f => f.RocolaOsDuenoLatido(),
                AlCerrar = (f, razon) => f.RocolaOsDuenoAlCerrar(),
                ParaAlCerrar = razon => RocolaOsRespaldoUsb.Para(),
                AlCambiar = (f, clave) => f.RocolaOsDuenoCambio(clave),
                Vivo = (f, sb) => RocolaOsDueno.Vivo(sb),
            });
        }

        // lo que vale ahora (barato: lo miran el armado de la biblioteca, el buscador y la pagina)
        private static bool Va { get { return RocolaOs.Activo && RocolaOs.Encendida(Funcion); } }
        internal static bool Respaldo { get { return Va && RocolaOs.AjusteSiNo(KRespaldo); } }
        internal static bool Semana { get { return Va && RocolaOs.AjusteSiNo(KSemana) && RocolaOs.Encendida(RocolaOsTelefono.Nombre); } }
        internal static bool Revisa { get { return Va && RocolaOs.AjusteSiNo(KRevisa); } }
        internal static bool Esconder { get { return Va && RocolaOs.AjusteSiNo(KEsconder); } }
        internal static bool RevisaTel { get { return Revisa && RocolaOs.Encendida(RocolaOsTelefono.Nombre); } }
        internal static bool EsconderTel { get { return Esconder && RocolaOs.Encendida(RocolaOsTelefono.Nombre); } }

        // ocupada: un respaldo, una revision o una papelera en marcha (RocolaOsLibre no deja reiniciar ni medir encima)
        internal static bool Ocupada { get { return RocolaOsRespaldoUsb.Corriendo || RocolaOsRevisa.Corriendo || RocolaOsPapeleraMusica.Moviendo; } }

        // SOLO EL TELEFONO DEL DUENO. En esta base todos los telefonos enlazados son del dueno; con los encargados (T2, claude/55-telefono) esto
        // dice si el telefono es de un encargado (al juntar las ramas se engancha aqui su papel). Las pruebas lo cambian.
        internal static Func<string, bool> EsEncargado = nombre => (EncargadoDePrueba != null && nombre == EncargadoDePrueba) || DeLaLista(nombre);
        // (segunda defensa, ademas de LeToca) el telefono enlazado con ese nombre esta marcado de encargado
        private static bool DeLaLista(string nombre)
        {
            try { foreach (RocolaOsTelefonoEnlazado t in RocolaOsTelefono.Lista()) if (t.Encargado && string.Equals(t.Nombre, nombre, StringComparison.OrdinalIgnoreCase)) return true; }
            catch { }
            return false;
        }
        // (solo para la bateria dueno55/prueba.sh: con ROCOLA_TELEFONO_PRUEBA=1, el telefono con este nombre hace de encargado; en la rocola, nunca)
        private static readonly string EncargadoDePrueba = LeeEncargadoDePrueba();
        private static string LeeEncargadoDePrueba()
        {
            try
            {
                if (Environment.GetEnvironmentVariable("ROCOLA_TELEFONO_PRUEBA") != "1") return null;
                string n = Environment.GetEnvironmentVariable("ROCOLA_DUENO_ENCARGADO_PRUEBA");
                return string.IsNullOrEmpty(n) ? null : n;
            }
            catch { return null; }
        }

        // LA CARPETA DE LAS TABLAS (la de datos; las pruebas ponen otra)
        internal static string CarpetaPrueba;
        internal static string Datos(string nombre) { return Path.Combine(CarpetaPrueba ?? Form1.CarpetaDatos, nombre); }

        // ---------------------------------------------------------------- comparar nombres
        // LA CLAVE DE UN ARTISTA: sin acentos ni mayusculas ni espacios, «&», «+», «y» y «and» como nada, «The» del principio fuera. Dos nombres con la
        // misma clave «parecen el mismo»; nada se junta solo: lo decide el dueno (Juntar o Son distintos).
        internal static string ClaveArtista(string s)
        {
            string n = MotorBusqueda.Normaliza(s ?? "");
            StringBuilder b = new StringBuilder(n.Length);
            string[] ps = n.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < ps.Length; i++)
            {
                string p = Limpia(ps[i]);
                if (p.Length == 0 || p == "y" || p == "and") continue;
                if (i == 0 && p == "the" && ps.Length > 1) continue;
                b.Append(p);
            }
            return b.ToString();
        }
        // la clave de un titulo: sin acentos, mayusculas, espacios ni signos
        internal static string ClaveTitulo(string s) { return Limpia(MotorBusqueda.Normaliza(s ?? "")); }
        private static string Limpia(string s)
        {
            StringBuilder b = new StringBuilder(s.Length);
            foreach (char c in s) if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || char.IsLetterOrDigit(c)) b.Append(char.ToLowerInvariant(c));
            return b.ToString();
        }

        // ---------------------------------------------------------------- utiles
        internal static string Dia(DateTime t) { return t.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
        internal static string N(long n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static readonly string[] meses = { "enero", "febrero", "marzo", "abril", "mayo", "junio", "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre" };
        internal static string Mes(int m) { return meses[Math.Max(1, Math.Min(12, m)) - 1]; }
        internal static string MesCorto(int m) { return Mes(m).Substring(0, 3); }
        // «el 15 de diciembre, a las 21:48»
        internal static string Cuando(DateTime t) { return "el " + t.Day + " de " + Mes(t.Month) + ", a las " + t.ToString("HH:mm", CultureInfo.InvariantCulture); }
        // un campo de una tabla: sin «|» ni saltos
        internal static string Campo(string s) { return (s ?? "").Replace('|', '/').Replace('\n', ' ').Replace('\r', ' ').Replace('\t', ' '); }

        // GUARDAR UNA TABLA SIN PERDERLA: a un .tmp, a disco y renombrar
        internal static void Escribe(string ruta, string texto)
        {
            string tmp = ruta + ".tmp";
            using (FileStream fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                byte[] b = new UTF8Encoding(false).GetBytes(texto);
                try { fs.Write(b, 0, b.Length); fs.Flush(true); }
                catch { try { File.Delete(tmp); } catch { } throw; }   // (la 65, I) con el disco lleno, el de paso a medias no se queda quitando sitio (solo el que se abrio aqui: si lo tiene otro hilo, no se toca)
            }
            File.Move(tmp, ruta, true);
        }
        internal static string[] Lee(string ruta)
        {
            try { return File.Exists(ruta) ? File.ReadAllLines(ruta) : new string[0]; } catch { return new string[0]; }
        }

        internal static void Vivo(StringBuilder sb)
        {
            if (!Va) return;
            sb.Append("dueno=").Append(Respaldo ? "respaldo " : "").Append(Semana ? "semana " : "").Append(Revisa ? "revisa " : "").Append(Esconder ? "esconder" : "").Append('\n');
            if (Respaldo && RocolaOsRespaldoUsb.Corriendo) sb.Append("dueno_respaldo=").Append(RocolaOsRespaldoUsb.QueHace ?? "").Append('\n');
        }
    }

    public partial class Form1
    {
        private bool duenoReleer; private string duenoReleerPorque; private long duenoReleerDesde; private int duenoReleerCambios;
        private long duenoLatidoN;

        internal void RocolaOsDuenoArranca()
        {
            if (!RocolaOs.Activo) return;
            RocolaOsUnicaRespaldoRegistra();   // la pestana «Respaldo» (sale solo con respaldo_usb encendida)
            if (RocolaOsDueno.Respaldo) RocolaOs.Hilo("dueno:respaldo-limpia", RocolaOsRespaldoUsb.LimpiaRestos);
        }

        // cada segundo, en el hilo de la pantalla: rapido
        internal void RocolaOsDuenoLatido()
        {
            try
            {
                duenoLatidoN++;
                RocolaOsDuenoSemanaLatido();
                if (RocolaOsDueno.Revisa) RocolaOsRevisaLatido(duenoLatidoN);
                RocolaOsPapeleraLatido();
                if (duenoReleer) RocolaOsDuenoReleeSiLibre();
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsDueno.Bitacora, "el latido", ex); }
        }
        internal void RocolaOsDuenoAlCerrar() { RocolaOsDuenoSemanaGuarda(); }

        internal void RocolaOsDuenoCambio(string clave)
        {
            // juntar o esconder cambian lo que se arma de la biblioteca: se vuelve a leer cuando la rocola este libre
            if (clave == RocolaOsDueno.KRespaldo) RocolaOsUnicaRespaldoRegistra();
            if (clave == RocolaOsDueno.KRevisa || clave == RocolaOsDueno.KEsconder) { RocolaOsAliasEsconder.Recarga(); RocolaOsDuenoRelee("cambio «" + clave + "»"); }
        }

        // VOLVER A LEER LA BIBLIOTECA (lo de F5) cuando la rocola este libre: alias, escondidas, papelera.
        // (cel-6, 23-12-2026) UNA SOLA VEZ, 15 s despues del ultimo cambio (o al salir de la seccion en el celular: RocolaOsDuenoReleeYa): antes, juntar
        // diez artistas seguidos la leia entera hasta diez veces. No se pierde: queda pedida hasta que se lee, un cambio que llega mientras se lee pide
        // otra, y si la rocola se cierra antes, al abrir se lee la biblioteca con los cambios ya guardados.
        internal const int DuenoReleeMs = 15000;
        internal void RocolaOsDuenoRelee(string porque) { duenoReleer = true; duenoReleerPorque = porque; duenoReleerDesde = Environment.TickCount64 + DuenoReleeMs; duenoReleerCambios++; }
        internal void RocolaOsDuenoReleeYa() { if (duenoReleer) duenoReleerDesde = Environment.TickCount64; }
        private void RocolaOsDuenoReleeSiLibre()
        {
            if (Environment.TickCount64 < duenoReleerDesde) return;
            if (IsDisposed || Disposing || startupClosing || ajustesAbiertos) return;
            if (startupReadPending || libBuilding || (scanner != null && scanner.IsBusy)) return;
            if (!RocolaOsLibre()) return;
            duenoReleer = false;
            RocolaOs.Apunta(RocolaOsDueno.Bitacora, "se vuelve a leer la biblioteca (" + duenoReleerPorque + (duenoReleerCambios > 1 ? "; " + duenoReleerCambios + " cambios, una sola vez" : "") + ")");
            duenoReleerCambios = 0;
            LoadMusicFolder();
        }
    }
}
