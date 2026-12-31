// ROCOLA OS (la 59, el celular nuevo): «LO QUE MOVISTE». Todo mando de Ctrl+F3 pasa por UnicaMando.Establece (la ventana y el telefono): ahi se apunta que
// cambio, de cuanto a cuanto. Un arrastre es un solo cambio (el mismo mando en 10 s), se guardan los 20 ultimos en rocola_c59_cambios.txt.
// No entran el volumen ni el silencio, ni lo que hacen solos los perfiles o el modo noche (no pasan por un mando).
//   GET api/c59/cambios      POST api/c59/cambio?id=   (regresa ese con el mismo PonFn; lo que pide confirmar no se regresa: «puede»:0)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace Rocola
{
    public partial class Form1
    {
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void RocolaOsRegistraC59Cambios()
        {
            RocolaOsC59.Lee("cambios", false, (f, p) => f.C59VerCambios(p));
            RocolaOsC59.Orden("cambio", false, (f, p) => f.C59Regresa(p));
        }

        private sealed class C59Cambio { internal long Id, Cuando; internal string Mando = "", Que = "", De = "", A = ""; internal int Antes, Ahora; internal bool Puede = true; }
        private const string C59CambiosArchivo = "rocola_c59_cambios.txt";
        private const int C59CambiosMax = 20;
        private static readonly List<C59Cambio> c59Cambios = new List<C59Cambio>();
        private static bool c59CambiosLeidos, c59Regresando;
        internal static int C59Preguntas;   // cuantas veces se ha pedido confirmar algo (RocolaOsConfirma): lo que pregunta no se regresa solo

        private static string C59Mando(UnicaMando m) { return (m.ClaveConfig ?? "") + "/" + (m.Clave ?? "") + "/" + (m.Nombre ?? ""); }
        private static bool C59NoSeApunta(UnicaMando m) { return m.Nombre == "Volumen de la rocola" || m.Nombre == "Silencio"; }
        private static string C59Valor(UnicaMando m, int v)
        {
            try
            {
                if (m is UnicaFilaDeslizador d && d.Texto != null) return d.Texto(v).Trim();
                if (m is UnicaFilaEleccion e && e.Opciones != null && v >= 0 && v < e.Opciones.Length) return e.Opciones[v];
                if (m is UnicaFilaInterruptor || m is UnicaFilaInterruptorAviso) return v != 0 ? "Sí" : "No";
            }
            catch { }
            return v.ToString(CultureInfo.InvariantCulture);
        }
        private static void C59CambiosLee()
        {
            if (!c59CambiosLectura.Toca(c59CambiosLeidos)) return;
            c59CambiosLeidos = true;
            List<C59Cambio> vivos = c59Cambios.Count > 0 ? new List<C59Cambio>(c59Cambios) : null; c59Cambios.Clear();   // (la 65, K-1: lo movido mientras no se podia leer va detras de lo de antes)
            foreach (string l in c59CambiosLectura.Lee(C59Ruta(C59CambiosArchivo)))
            {
                string[] c = l.Split('\t'); long id, t; int a, b;
                if (c.Length != 9 || !long.TryParse(c[0], out id) || !long.TryParse(c[1], out t) || t < 0 || t > DateTime.MaxValue.Ticks || !int.TryParse(c[6], out a) || !int.TryParse(c[7], out b)) continue;
                c59Cambios.Add(new C59Cambio { Id = id, Cuando = t, Mando = c[2], Que = c[3], De = c[4], A = c[5], Antes = a, Ahora = b, Puede = c[8] == "1" });
            }
            if (vivos == null) return;
            foreach (C59Cambio v in vivos) { v.Id = c59Cambios.Count > 0 ? c59Cambios[c59Cambios.Count - 1].Id + 1 : v.Id; c59Cambios.Add(v); }
            while (c59Cambios.Count > C59CambiosMax) c59Cambios.RemoveAt(0);
        }
        private static readonly RocolaOsNoPisa c59CambiosLectura = new RocolaOsNoPisa(RocolaOsTelefono.Nombre);
        private static void C59CambiosGuarda()
        {
            if (c59CambiosLectura.Mala) { C59CambiosLee(); if (!C59Pisa(c59CambiosLectura, C59CambiosArchivo)) return; }   // (la 65, K-1)
            StringBuilder s = new StringBuilder();
            foreach (C59Cambio c in c59Cambios)
                s.Append(c.Id).Append('\t').Append(c.Cuando).Append('\t').Append(C59Plano(c.Mando)).Append('\t').Append(C59Plano(c.Que)).Append('\t').Append(C59Plano(c.De)).Append('\t').Append(C59Plano(c.A))
                    .Append('\t').Append(c.Antes).Append('\t').Append(c.Ahora).Append('\t').Append(c.Puede ? 1 : 0).Append('\n');
            C59Escribe(C59CambiosArchivo, s.ToString());
        }
        private static string C59Plano(string s) { return (s ?? "").Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' '); }
        private static int C59CambiosCuantos() { C59CambiosLee(); return c59Cambios.Count; }

        // lo llama UnicaMando.Establece: antes de poner (false: no se apunta)
        internal static bool C59Antes(UnicaMando m, out int antes, out int preguntas)
        {
            antes = 0; preguntas = C59Preguntas;
            if (!RocolaOsC59.Activa || c59Regresando || C59NoSeApunta(m)) return false;
            try { antes = m.Valor(); return true; } catch { return false; }
        }
        internal static void C59Apunta(UnicaMando m, int antes, int preguntas)
        {
            try
            {
                int ahora = m.Valor();
                bool pregunto = preguntas != C59Preguntas;
                if (ahora == antes) return;
                C59CambiosLee();
                string mando = C59Mando(m); long t = DateTime.Now.Ticks;
                C59Cambio u = c59Cambios.Count > 0 ? c59Cambios[c59Cambios.Count - 1] : null;
                if (u != null && u.Mando == mando && t - u.Cuando < TimeSpan.FromSeconds(10).Ticks)
                {
                    u.Ahora = ahora; u.A = C59Valor(m, ahora); u.Cuando = t; u.Puede &= !pregunto;
                    if (u.Ahora == u.Antes) c59Cambios.Remove(u);   // (volvio a donde estaba: no hubo cambio)
                }
                else
                {
                    c59Cambios.Add(new C59Cambio { Id = u == null ? 1 : u.Id + 1, Cuando = t, Mando = mando, Que = m.Nombre ?? "", De = C59Valor(m, antes), A = C59Valor(m, ahora), Antes = antes, Ahora = ahora, Puede = !pregunto });
                    while (c59Cambios.Count > C59CambiosMax) c59Cambios.RemoveAt(0);
                }
                C59CambiosGuarda();
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsTelefono.Nombre, "apuntar lo que se movio", ex); }
        }

        private string C59VerCambios(RocolaOsC59Pide p)
        {
            C59CambiosLee();
            StringBuilder s = new StringBuilder("\"cambios\":["); DateTime ahora = DateTime.Now;
            for (int i = c59Cambios.Count - 1; i >= 0; i--)   // lo ultimo primero
            {
                C59Cambio c = c59Cambios[i];
                s.Append(i < c59Cambios.Count - 1 ? "," : "").Append("{\"id\":").Append(TelN(c.Id)).Append(",\"cuando\":").Append(C59Q(C59Cuando(new DateTime(c.Cuando), ahora)))
                    .Append(",\"que\":").Append(C59Q(c.Que)).Append(",\"de\":").Append(C59Q(c.De)).Append(",\"a\":").Append(C59Q(c.A)).Append(",\"puede\":").Append(c.Puede ? 1 : 0).Append('}');
            }
            return s.Append(']').ToString();
        }

        private string C59Regresa(RocolaOsC59Pide p)
        {
            C59CambiosLee();
            long id; if (!C59Num(p, "id", out id)) return p.No(400, "Falta qué cambio.");
            C59Cambio c = c59Cambios.Find(x => x.Id == id);
            if (c == null) return p.No(404, "Ese cambio ya no está en la lista.");
            if (!c.Puede) return p.No(409, "Ese cambio pide confirmar: hazlo desde Ajustes.");
            UnicaMando m = null;
            foreach (UnicaFila f in UnicaTodasLasFilas(this, new UnicaCtx { F = this })) if (f is UnicaMando x && C59Mando(x) == c.Mando) { m = x; break; }
            if (m == null) return p.No(409, "Ese ajuste ya no está aquí.");
            string motivo = TelAjMotivoDe(m); if (motivo != null) return p.No(409, motivo);   // (barrido 70: en gris, como al ponerlo)
            int preguntas = C59Preguntas; bool quiso = false;
            telAjConfirma = (a, b2, c2) => { quiso = true; return false; };   // (nada se abre en la pantalla de la rocola)
            c59Regresando = true;
            try { m.Establece(c.Antes); if (m.ClaveConfig != null) SaveConfigPrefsDetras(); }
            finally { telAjConfirma = null; c59Regresando = false; }
            if (quiso || preguntas != C59Preguntas || m.Valor() != c.Antes) { c.Puede = false; C59CambiosGuarda(); return p.No(409, "No se pudo regresar solo: hazlo desde Ajustes."); }
            c59Cambios.Remove(c); C59CambiosGuarda();
            RocolaOs.Apunta(RocolaOsTelefono.Nombre, "«" + p.Nombre + "» regresa «" + c.Que + "» a " + c.De);
            return "\"ok\":1," + RocolaOsTelefonoCuerpo();
        }
    }
}
