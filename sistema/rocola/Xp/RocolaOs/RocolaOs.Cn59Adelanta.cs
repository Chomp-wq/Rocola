// LOS PROGRAMAS DEL CIELO NUEVO, COMPILADOS MIENTRAS SE LEEN LAS TABLAS DEL ARRANQUE (la 60, 24-12-2026). Son 20 y cada uno para la pantalla un rato: la
// Radeon del bar (r600) los compila DOS veces (al enlazar y en su primer dibujo) y su codigo de maquina no lo guarda la memoria en disco de Mesa, asi que
// pasaba en CADA arranque: 14 a 41 ms el que mas con esa memoria llena y 35 a 67 sin ella (medido con el controlador del bar en otro equipo; el del bar es
// mas lento), repartidos en los primeros minutos con la rocola ya a la vista. Pero antes hay dos o tres segundos en que la pantalla no tiene nada que hacer:
// ya se ve «Cargando música...», quieta, mientras otro hilo lee las tablas (EsperaLasTablas, Codigo/Form1.cs). Ahi se compilan, de uno en uno y en el
// mismo contexto (en otro no sirve: r600 los vuelve a compilar), dejando pasar todo lo que llegue a la pantalla; al estar las tablas se para (el arranque
// espera, si acaso, al que iba a la mitad). Lo que no alcance se compila despues como siempre (RocolaOs.Cn59Motor.cs). De paso, los datos del cielo se
// abren desde entonces en su hilo de fondo.
#if ROCOLA_GPU
using System;
using System.Globalization;
using Rocola.Pantalla;

namespace Rocola
{
    internal static unsafe partial class RocolaOsCnMotor
    {
        // el que sigue de los que faltan: primero lo que hace falta para ensenar el cielo, luego por lo que mas se usa (de noche, con y sin agua)
        private static int Adelantado(int nivel)
        {
            int f = Urgente(nivel, -1);
            if (f >= 0) return f;
            ReadOnlySpan<byte> orden = [3 + 3, 3 + 8, 3 + 7, 3 + 9, 3 + 2, 3 + 6];
            foreach (byte k in orden) if (!Hay(k)) return k;
            return Falta(-1);
        }
        // compila uno; false: ya no queda nada que adelantar
        internal static bool Adelanta(int nivel)
        {
            if (noPuede || !Sirve()) return false;
            int f = Adelantado(nivel);
            if (f < 0) return false;
            int antes = 0; GL.GetIntegerv(GL.FRAMEBUFFER_BINDING, &antes);
            CompilaUno(f);
            GL.BindFramebuffer(GL.FRAMEBUFFER, (uint)antes); GL.UseProgram(0); GL.ActiveTexture(GL.TEXTURE0);
            PantallaTarjeta.Tocada();
            libres = 0;   // (el primer cuadro del cielo no espera por estos)
            return !noPuede && Adelantado(nivel) >= 0;
        }
        internal static int Compilados { get { return compilados; } }
    }

    public partial class Form1
    {
        private Reloj relojAdelanta;
        // (RocolaOsArranquePaso «mostrarse»: la ventana ya se ve) El reloj de la pantalla vence despues de los encargos, la entrada y el pintado: lo que sigue
        // del arranque (SigueArranque, un encargo) pasa siempre antes que otro programa.
        internal void RocolaOsAdelantaElCielo()
        {
            if (relojAdelanta != null || !RocolaOs.Activo || !gpuPrefOn) return;
            RocolaOsCn.Lee();
            int nivel = RocolaOsCn.Encendido && RocolaOs.Encendida(RocolaOsCielo.Funcion) ? RocolaOsCnMide.NivelGuardado(PantallaRocola.Ancho, PantallaRocola.Alto) : -1;
            if (nivel < 0) return;   // (el estilo anterior, o el equipo no puede con el nuevo)
            long t0 = 0; int van = 0;
            relojAdelanta = new Reloj("RocolaOs:adelanta el cielo", null); relojAdelanta.Interval = 1;
            relojAdelanta.Tick += delegate
            {
                bool sigue = false;
                try
                {
                    if ((arranqueEnEspera || rocolaOsResto || libBuilding) && !startupClosing)
                    {
                        VigiaPantalla.Hace("el arranque: compilar los programas del cielo");
                        if (t0 == 0) { t0 = System.Diagnostics.Stopwatch.GetTimestamp(); RocolaOsCnDatos.Pide(); }
                        int antes = RocolaOsCnMotor.Compilados;
                        do sigue = RocolaOsCnMotor.Adelanta(nivel); while (sigue && !PantallaRocola.HayPendientes);   // (en cuanto algo espera, se le deja pasar)
                        van += RocolaOsCnMotor.Compilados - antes;
                    }
                }
                catch (Exception ex) { sigue = false; RocolaOs.Falla("cielo nuevo", "adelantar sus programas (se compilan despues)", ex); }
                if (sigue) return;
                relojAdelanta.Stop();
                if (t0 != 0) RocolaOs.Apunta("cielo", "mientras se leian las tablas se compilaron " + van + " de los " + RocolaOsCnMotor.Programas + " programas del cielo nuevo, en "
                    + System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds.ToString("0", CultureInfo.InvariantCulture) + " ms");
            };
            relojAdelanta.Start();
        }
    }
}
#endif
