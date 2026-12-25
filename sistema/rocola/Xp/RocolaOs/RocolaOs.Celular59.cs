// ROCOLA OS (la 59, decision del dueno del 21-12-2026 sobre las maquetas): EL CELULAR NUEVO. LO COMUN.
// Clave `celular_nuevo` (rocola_os.txt; ENCENDIDA de fabrica): con 0, la pagina, el estado, las rutas y el icono salen EXACTAMENTE como antes.
//   - LA PAGINA es RocolaOs/Recursos/celular59.html (embebida); la da RocolaOsC59.Pagina (la pone RocolaOs.Celular59Pagina.cs).
//   - LAS RUTAS van todas por «api/c59/...». Cada pieza apunta las suyas con RocolaOsC59.Lee (GET) o RocolaOsC59.Orden (POST) en su
//     ModuleInitializer: aqui no hay que tocar nada. Corren en el hilo de la pantalla, como las demas (RocolaOsTelefonoMando.Ejecuta), con la llave
//     del telefono. ENCARGADO: solo las que lo dicen al apuntarse; las demas le contestan 403 (se comprueba en el servidor).
//   - EL ESTADO (GET api/estado) suma un objeto "c59" con lo que agregue cada pieza (RocolaOsC59.Estados), sabiendo si el telefono es de encargado.
// Una ruta devuelve los campos JSON de su respuesta SIN las llaves ("ok":1,...), o null con el codigo y el motivo en palabras para la persona.
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;

namespace Rocola
{
    internal delegate string RocolaOsC59Ruta(Form1 f, RocolaOsC59Pide p);

    // lo que llega a una ruta y lo que ella dice si no se puede
    internal sealed class RocolaOsC59Pide
    {
        internal string Nombre = "", Orden = "";        // el nombre del telefono (para la bitacora) y la ruta sin «api/c59/»
        internal Dictionary<string, string> Q;
        internal bool Encargado;
        internal int Codigo = 200; internal string Mal; internal Action Despues;   // Despues: corre con la respuesta ya enviada (reiniciar, apagar)
        internal string Dato(string k) { string v; return Q != null && Q.TryGetValue(k, out v) ? v ?? "" : ""; }
        internal string No(int codigo, string mal) { Codigo = codigo; Mal = mal; return null; }
    }

    internal static class RocolaOsC59
    {
        internal const string Clave = "celular_nuevo", Prefijo = "api/c59/";
        internal static bool Activa { get { return RocolaOs.Activo && RocolaOs.Encendida(Clave); } }
        internal static Func<string> Pagina;            // la pagina entera (null: aun no hay; sale la de antes)
        internal static Func<int, byte[]> Icono;        // el icono nuevo (null: el de antes)

        private sealed class R { internal bool Lee, Encargado; internal RocolaOsC59Ruta Va; }
        private static readonly Dictionary<string, R> rutas = new Dictionary<string, R>(StringComparer.Ordinal);
        internal static readonly List<Action<Form1>> Latidos = new List<Action<Form1>>();   // cada latido (1 s, hilo de la pantalla), con la clave encendida
        internal static void Late(Form1 f) { if (!Activa) return; foreach (Action<Form1> a in Latidos) { try { a(f); } catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "el latido del celular nuevo", ex); } } }
        internal static readonly List<Action<Form1, StringBuilder, bool>> Estados = new List<Action<Form1, StringBuilder, bool>>();   // (forma, b, es encargado): cada una agrega «"clave":valor,»

        internal static void Lee(string ruta, bool encargado, RocolaOsC59Ruta va) { lock (rutas) rutas[ruta] = new R { Lee = true, Encargado = encargado, Va = va }; }
        internal static void Orden(string ruta, bool encargado, RocolaOsC59Ruta va) { lock (rutas) rutas["!" + ruta] = new R { Encargado = encargado, Va = va }; }

        private static R De(string metodo, string resto)
        {
            if (resto == null || !resto.StartsWith(Prefijo, StringComparison.Ordinal)) return null;
            R r; lock (rutas) return rutas.TryGetValue((metodo == "POST" ? "!" : "") + resto.Substring(Prefijo.Length), out r) ? r : null;
        }
        internal static bool EsLeer(string resto) { return Activa && De("GET", resto) != null; }
        internal static bool LeTocaAlEncargado(string metodo, string resto) { R r = Activa ? De(metodo, resto) : null; return r != null && r.Encargado; }

        // en el hilo de la pantalla (desde RocolaOsTelefonoOrden). lee: la peticion era GET (no gasta el tope de ordenes)
        internal static string Atiende(Form1 f, string nombre, string resto, Dictionary<string, string> q, bool lee, out int codigo, out string mal, out Action despues)
        {
            codigo = 404; mal = "No existe."; despues = null;
            R r = Activa ? De(lee ? "GET" : "POST", resto) : null;
            if (r == null) return null;
            RocolaOsC59Pide p = new RocolaOsC59Pide { Nombre = nombre ?? "", Orden = resto.Substring(Prefijo.Length), Q = q, Encargado = Form1.TelCuerpoEncargado };
            string c = r.Va(f, p);
            codigo = p.Codigo; mal = p.Mal; despues = p.Despues;
            return c;
        }

        // "c59":{...}, (con la coma, como las demas piezas del estado); nada si la clave esta apagada
        internal static void Estado(Form1 f, StringBuilder b, bool encargado)
        {
            if (!Activa) return;
            b.Append("\"c59\":{");
            foreach (Action<Form1, StringBuilder, bool> a in Estados) { int antes = b.Length; try { a(f, b, encargado); } catch { b.Length = antes; } }
            if (b[b.Length - 1] == ',') b.Length--;
            b.Append("},");
        }

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Apunta()
        {
            RocolaOs.Registra(new RocolaOsFuncion { Nombre = Clave, DeFabrica = true, Que = "el celular nuevo (la 59): la pagina con Inicio, La fila, Ajustes y Mas; 0 = la pagina de antes" });
            RocolaOs.Registra(new RocolaOsFuncion { Nombre = RocolaOsC59Pagina.Reproductor, DeFabrica = true, Que = "en el celular, tocar lo que suena abre el reproductor grande: la fila, la letra y poner mas (como en Apple Music)" });
        }
    }
}
