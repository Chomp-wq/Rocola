// (la 68) LA CONFIGURACION DE XP, ESCRITA DE DETRAS. SaveConfigPrefs escribe rocola_config.txt en el hilo de la pantalla y espera al disco (el archivo nuevo hasta el disco y los cambios de
// nombre, cada uno esperado en datos.img por «dirsync»): 44 a 59 ms en el bar por cada ajuste desde el celular. Ctrl+F3 ya lo hace de detras (GuardaAlMomento): lo mismo aqui. El texto y el
// turno se toman en la pantalla; el escritor es el de siempre, un turno viejo nunca pisa a uno nuevo y el cierre lo espera (WaitDataWrites).
#if ROCOLA_GPU
using System;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        private static readonly bool configDetrasNo = Environment.GetEnvironmentVariable("ROCOLA_CONFIG_AQUI") == "1";   // (medidas) como antes
        internal void SaveConfigPrefsDetras()
        {
            if (!RocolaOs.Activo || configDetrasNo) { SaveConfigPrefs(); return; }
            try   // (como SaveConfigPrefs: guardar nunca tira la orden del celular)
            {
                string t = TextoConfig(); long turno = Interlocked.Increment(ref configTurno);
                GuardaDetras(delegate { try { EscribeConfigEnTurno(t, turno); } catch (Exception ex) { RocolaOs.Falla("ajustes", "guardar la configuracion", ex); } });
            }
            catch (Exception ex) { RocolaOs.Falla("ajustes", "guardar la configuracion", ex); }
        }
    }
}
#endif
