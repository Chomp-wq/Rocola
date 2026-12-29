// ROCOLA OS (la 67): PODER PEDIR ANTES. XP lee en fila las tablas del arranque (volumen, tono, duraciones, incompatibles, estadisticas y sonoridad) y la
// biblioteca no empieza hasta que acaban. Aqui el lector lee primero lo chico que hace falta antes de contar una moneda (incompatibles y estadisticas),
// avisa a la ventana y el arranque sigue: la biblioteca se lee mientras el lector acaba con las grandes. LA PUBLICACION de la biblioteca (y con ella las
// duraciones, los creditos, la cola y lo que suena) espera a que las tablas esten publicadas. Mientras, startupReadPending sigue puesto: nada guarda
// tablas vacias ni aprende de ellas. Lo aplazado es de UNA lectura de la biblioteca: si empieza otra (F5, el disco que vuelve), se descarta.
// Los ganchos: g... en Codigo/Form1.cs, Form1.Datos.cs y Form1.Biblioteca.cs. Sin ROCOLA_OS, el orden de XP.
using System;
using System.ComponentModel;
using System.IO;
using System.Threading;

namespace Rocola
{
    public partial class Form1
    {
        private static StartupLoad rocolaOsChicasDe;   // (cambian bajo lock(load)) lo chico ya leido, y de que lectura
        private static StartupData rocolaOsChicas;
        private bool rocolaOsResto;                    // (pantalla) lo chico ya esta publicado y lo grande aun no
        private Action rocolaOsAlResto;                // (pantalla) la publicacion de la biblioteca que aguarda a las tablas

        // (el hilo lector, antes de todo lo demas) incompatibles y estadisticas, y se avisa a la ventana
        private static void RocolaOsPrimerPaso(StartupLoad load)
        {
            if (!RocolaOs.Activo) return;
            StartupData d = new StartupData();
            for (int t = 5; t <= 6; t++)
                try
                {
                    using (FileStream st = new FileStream(load.Paths[t], FileMode.Open, FileAccess.Read, FileShare.Read, 65536, FileOptions.SequentialScan))
                    using (StartupTextReader r = new StartupTextReader(new StreamReader(st), load)) ReadStartupTableRecords(r, t, d);
                }
                catch (OperationCanceledException) { return; }
                catch { }   // (ninguna tabla parcial, como ReadStartupData)
            Action aviso;
            lock (load)
            {
                rocolaOsChicasDe = load; rocolaOsChicas = d;
                aviso = load.AlTerminar; load.AlTerminar = null;   // (si la ventana ya esperaba; si no, EsperaLasTablas ve lo chico y no espera)
            }
            if (aviso != null) try { aviso(); } catch { }
        }
        private static bool RocolaOsHayChicas(StartupLoad load) { return rocolaOsChicasDe == load; }
        // (el lector) las dos chicas no se leen dos veces
        private static bool RocolaOsYaChica(StartupLoad load, int tabla, StartupData data)
        {
            if (rocolaOsChicasDe != load || tabla != 5 && tabla != 6) return false;
            data.Incompatible = rocolaOsChicas.Incompatible; data.Stats = rocolaOsChicas.Stats; return true;
        }
        // (la pantalla, al seguir el arranque) publica lo chico; lo demas, cuando acabe el lector. Falso: como XP (ya habia acabado todo, o no hay lo chico)
        private bool RocolaOsSiguePrimerPaso()
        {
            StartupLoad load = startupLoad;
            if (load == null || startupClosing) return false;
            StartupData chicas;
            lock (load)
            {
                if (rocolaOsChicasDe != load || load.Done || load.Cancelled) return false;
                chicas = rocolaOsChicas;
                load.AlTerminar = delegate { try { PantallaRocola.Encola(this, RocolaOsPublicaElResto); } catch { } };
            }
            incompatibleLogged = chicas.Incompatible; PublishStartupStats(chicas.Stats);
            rocolaOsResto = true;
            return true;
        }
        private void RocolaOsPublicaElResto()
        {
            if (!rocolaOsResto || startupClosing || IsDisposed) return;
            VigiaPantalla.Hace("el arranque: publicar las tablas");
            if (!CompleteStartupDataLoad()) { startupLoad = null; LoadLoudCache(); LoadIntegCache(); LoadEqCache(); LoadDurFast(); startupReadPending = false; }
            rocolaOsResto = false;
            Action a = rocolaOsAlResto; rocolaOsAlResto = null;
            if (a != null) a();
        }
        // (al acabar de leer la biblioteca) si las tablas aun no estan, la publicacion las espera
        private bool RocolaOsEsperaElResto(object sender, RunWorkerCompletedEventArgs e)
        {
            if (!rocolaOsResto) return false;
            rocolaOsAlResto = delegate { if (ReferenceEquals(sender, scanner)) Scanner_RunWorkerCompleted(sender, e); };   // (otra lectura empezada despues: esta se tira)
            return true;
        }
        // (al cerrar con las tablas grandes sin publicar) las estadisticas ya estaban puestas: las monedas de ese rato tambien se cuentan
        private void RocolaOsGuardaChicas()
        {
            if (!rocolaOsResto || !statsDirty) return;
            try { statsDirty = false; SaveStats(false); WaitDataWrites(5000); } catch { }
        }

        // LA PRIMERA CANCION NO EMPIEZA SIN SUS TABLAS. Lo que sonaba se reanuda en cuanto se publica la biblioteca, y las tablas de Rocola OS de las que sale como
        // suena (copias, medidas, fichas) las lee otro hilo, de fondo: si aun no estaban, una cancion YA MEDIDA empezaba con la estimacion (14 dB mas baja en el
        // banco). Pasaba a veces en la 66, y ahora que la biblioteca llega antes pasaria mas. Se espera en el hilo que ABRE la cancion (como P10,
        // RocolaOs.CadenaNuevaEspera.cs), nunca en la pantalla, y con su mismo tope; ya leidas, no cuesta nada.
        private void RocolaOsEsperaLasDelSonido(string ruta)
        {
            try
            {
                if (RocolaOs.EnLaPantalla || audioOpeningForMeasurement || RocolaOsEsperaMs <= 0 || !RocolaOsMedidaTrabajo.Trabaja || sonoAntes != null) return;
                PlayItem np = nowPlaying;
                if (np == null || np.IsVideo || np.Song == null || !string.Equals(np.Song.Path, ruta, StringComparison.Ordinal)) return;
                long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); string falta, primera = null;
                while ((falta = RocolaOsFaltaDelSonido(ruta)) != null && RocolaOs.Ms(t0) < RocolaOsEsperaMs && ReferenceEquals(nowPlaying, np) && !startupClosing)
                { if (primera == null) primera = falta; Thread.Sleep(10); }
                if (primera != null) RocolaOsCadenasNuevas.Apunta("la primera cancion espero a que se leyeran " + primera + ": " + ((int)RocolaOs.Ms(t0)).ToString(System.Globalization.CultureInfo.InvariantCulture)
                    + " ms" + (falta != null ? " (aun faltan " + falta + ": empieza con lo que hay)" : ""));
            }
            catch (Exception ex) { RocolaOs.Falla(RocolaOsCadenasNuevas.Nombre, "esperar las tablas del sonido", ex); }
        }
        private string RocolaOsFaltaDelSonido(string ruta)
        {
            if (RocolaOsCopias.Va && !RocolaOsCopias.Leida) return "las copias";
            if (!RocolaOsMedidaTabla.Cargada) return "las medidas";
            if (!RocolaOsFichas.Cargada) return "las fichas";
            char cad = localAuto ? 'B' : 'A';   // (una sin medir: lo aprendido de la biblioteca, por si no cabe medirla rapido)
            if (RocolaOsMedidaTabla.Cuantas >= RocolaOsAprendida.Minimo && RocolaOsMedidaTabla.Valida(ruta, cad) == null && RocolaOsAprendidaDe(cad) == null && Volatile.Read(ref rocolaOsAprendidaCalculando) != 0) return "lo aprendido";
            return null;
        }
    }
}
