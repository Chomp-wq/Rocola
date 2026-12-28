// ROCOLA OS (la 65, pedido del dueno del 28-12-2026): ENCENDER LA ROCOLA DESDE EL CELULAR (Wake on LAN). Clave `encender_celular` (rocola_os.txt;
// ENCENDIDA de fabrica; en 0 no sale nada). Apagada la rocola no hay pagina: lo que la enciende es una app de Wake on LAN en el celular; aqui solo se
// le dicen los pasos y la MAC (pagina «Encender desde el celular», solo el dueno: GET api/c59/encender).
// S99rocola deja en /run/rocola-wol lo que contesta «ethtool eth0» en «Wake-on:» (con «g», la tarjeta se queda escuchando). Se lee una vez, fuera del
// hilo de la pantalla, y se apunta en la bitacora (la MAC no va a la bitacora).
using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Rocola
{
    internal static class RocolaOsEncender
    {
        internal const string Clave = "encender_celular", Archivo = "rocola-wol";
        internal static bool Activo { get { return RocolaOs.Activo && RocolaOs.Encendida(Clave); } }

        private static volatile string dato;      // lo que dijo el sistema (null: sin dato)
        private static int pedidas;               // cuantos latidos lo buscaron (el archivo puede tardar un poco en estar)

        // lo que hay en /run/rocola-wol: solo letras («g», «d», «pumbg»...); null si no esta, esta vacio o no se entiende
        internal static string Lee()
        {
            try
            {
                string r = RocolaOs.Run(Archivo);
                if (!File.Exists(r)) return null;
                using StreamReader s = new StreamReader(r);
                string v = (s.ReadLine() ?? "").Trim();
                if (v.Length == 0 || v.Length > 16) return null;
                foreach (char c in v) if (c < 'a' || c > 'z') return null;
                return v;
            }
            catch { return null; }
        }

        // el renglon de la bitacora
        internal static string Renglon(string v)
        {
            return v.IndexOf('g') >= 0 ? "la tarjeta de red quedo lista para encender la rocola por la red" : "la tarjeta de red no quedo lista (dijo " + v + ")";
        }

        // (pruebas) como recien abierta
        internal static void Olvida() { dato = null; pedidas = 0; }
        internal static bool PorApuntar { get { return dato == null; } }   // (pruebas) el latido aun lo tiene que apuntar en la bitacora

        // los campos de la respuesta: «mac» (vacia si no hay red) y, si hay dato, «lista» (1 o 0)
        internal static string Respuesta(string mac)
        {
            string v = dato ?? Lee();   // (solo si el latido aun no lo leyo: unas letras en memoria. No se guarda aqui: si no, el latido ya no lo apuntaba en la bitacora)
            return "\"mac\":" + RocolaOsTelefonoServidor.Q((mac ?? "").ToUpperInvariant()) + (v == null ? "" : ",\"lista\":" + (v.IndexOf('g') >= 0 ? 1 : 0));
        }

        private static void Latido(Form1 f)
        {
            if (dato != null || pedidas >= 30) return;
            pedidas++;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                string v = Lee();
                if (v == null) return;
                if (Interlocked.CompareExchange(ref dato, v, null) == null) RocolaOs.Apunta(RocolaOsTelefono.Nombre, Renglon(v));
            });
        }

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Apunta()
        {
            RocolaOsC59.Estados.Add((f, b, enc) => { if (!enc && Activo) b.Append("\"encender\":1,"); });
            RocolaOsC59.Lee("encender", false, (f, p) => Activo ? Respuesta(RocolaOsTelefono.Mac) : p.No(404, "No existe."));
            RocolaOs.Registra(new RocolaOsFuncion
            {
                Nombre = Clave,
                DeFabrica = true,
                Que = "en el celular (solo el del dueno), «Encender desde el celular»: los pasos para prender la rocola con una app de Wake on LAN y su MAC; 0 = no sale",
                Latido = Latido,
            });
        }
    }
}
