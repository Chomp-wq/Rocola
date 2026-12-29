// ROCOLA OS (la 65): LA MONEDA QUE CAE MIENTRAS LA ROCOLA SE CIERRA PARA VOLVER A ABRIRSE SOLA (SIGUSR1: memoria, programa nuevo, «Reabrir la rocola ahora»).
// El lector de las teclas (su hilo) sigue oyendo hasta el ultimo momento, pero la pantalla ya no atiende la entrada: esas monedas se leian y se perdian
// (medido: de 0,4 a 1,1 s con lo guardado ya cerrado). «Un pulso de moneda nunca se tira»: las que se quedan sin atender se apuntan en rocola_monedas_cierre.txt
// y se suman al abrir con el AddCoin de siempre. Con el boton de encendido (o Alt+F4) no: ahi los creditos se borran, como en XP.
// Mientras la rocola trabaja solo son dos cuentas por moneda: nada de disco.
using System;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;

namespace Rocola
{
    internal static class RocolaOsMonedasCierre
    {
        private static readonly object cerrojo = new object();
        private static int esperan;       // apretadas de moneda en la cola de la entrada que la pantalla aun no atiende
        private static bool cerrando;     // la rocola se cierra conservando su estado: ya nadie las atendera
        private static bool sumadas;      // las de la vez pasada, ya vistas
        private static int lecturas;      // (la 65, K-1) las que no se pudieron
        private static string Archivo { get { return Path.Combine(Form1.CarpetaDatos, "rocola_monedas_cierre.txt"); } }

#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void AlCargar()
        {
            RocolaOs.Registra(new RocolaOsFuncion { Nombre = "monedas_cierre", Que = "la moneda que cae mientras la rocola se cierra para reabrirse se cuenta al abrir", DeFabrica = true, Siempre = true, Latido = Suma });
        }
        // en el hilo de las teclas, ANTES de ponerla en la cola de la entrada
        internal static void Puesta() { lock (cerrojo) { esperan++; if (cerrando) Apunta(); } }
        // en el hilo de la pantalla, al atenderla
        internal static void Atendida() { lock (cerrojo) esperan--; }
        // en el hilo de la pantalla, cuando empieza el cierre (RocolaOs.SeCierra): desde aqui la entrada ya no se atiende
        internal static void SeCierra(RazonCierre razon, int enEspera)
        {
            if (razon == RazonCierre.WindowsShutDown || razon == RazonCierre.UserClosing) { if (!sumadas) try { File.Delete(Archivo); } catch { } return; }   // (ni las de la vez pasada, si aun no se sumaban)
            lock (cerrojo) { cerrando = true; esperan += enEspera; if (!sumadas) esperan += Apuntadas(); if (esperan > 0) Apunta(); }   // (la 67) «enEspera»: las ya atendidas que aguardan las tablas del arranque (teclasEnEspera), que tampoco se van a sumar; y las de la vez pasada, si aun no se sumaban: el archivo se escribe entero
        }
        private static int Apuntadas()   // (la 67) las del archivo; 0: no hay o no se lee
        {
            int n;
            try { string[] l = File.Exists(Archivo) ? File.ReadAllLines(Archivo) : null; return l != null && l.Length >= 2 && l[1] == "fin=1" && int.TryParse(l[0], NumberStyles.None, CultureInfo.InvariantCulture, out n) && n >= 1 && n <= 200 ? n : 0; }
            catch { return 0; }
        }
        private static void Apunta()
        {
            try { RocolaOsTelefonoIdeas.EscribeAtomico(Archivo, esperan.ToString(CultureInfo.InvariantCulture) + "\nfin=1\n"); }
            catch (Exception ex) { RocolaOs.Falla("teclas", "guardar la moneda que cayo al cerrarse", ex); }
        }
        // el latido: una vez, con las tablas del arranque ya leidas (como las teclas que esperan su turno). Primero se borra el archivo y luego se suman: dos veces, nunca
        private static void Suma(Form1 f)
        {
            if (sumadas || !f.RocolaOsMonedasCierreListo) return;
            if (!File.Exists(Archivo)) { sumadas = true; return; }
            string[] l; int n;
            try { l = File.ReadAllLines(Archivo); }
            catch { if (++lecturas < 5) return; sumadas = true; throw; }   // (la 65, K-1) si no se pudo leer, en el siguiente latido otra vez: la moneda esperaba a la siguiente reapertura
            sumadas = true;
            File.Delete(Archivo);
            if (l.Length < 2 || l[1] != "fin=1" || !int.TryParse(l[0], NumberStyles.None, CultureInfo.InvariantCulture, out n) || n < 1 || n > 200) return;
            RocolaOs.Apunta("teclas", "moneda: " + n.ToString(CultureInfo.InvariantCulture) + " que cayeron mientras la rocola se cerraba para reabrirse: se suman ahora");
            f.RocolaOsMonedasCierreSuma(n);
        }
    }

    public partial class Form1
    {
        internal bool RocolaOsMonedasCierreListo { get { return !arranqueEnEspera && !startupReadPending && !startupClosing; } }
        internal int RocolaOsMonedasEnEspera()
        {
            int n = 0;
            if (teclasEnEspera != null) foreach (System.Collections.Generic.KeyValuePair<PulsoTecla, Tecla> t in teclasEnEspera) if (IsCoin(t.Value & Tecla.KeyCode) && !t.Key.Repetida) n++;   // (el mismo filtro que ProcessCmdKey)
            return n;
        }
        internal void RocolaOsMonedasCierreSuma(int n) { for (int i = 0; i < n; i++) AddCoin(); }
    }
}
