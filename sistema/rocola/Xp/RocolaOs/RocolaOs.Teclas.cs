// LAS TECLAS DE LA ROCOLA, LO QUE SOLO LA ROCOLA SABE (4-12-2026, encargo T de sistema-49): el lector de teclas (Plataforma/TeclasLinux.cs,
// TeclasMotor.cs) decide cuales se repiten al dejarlas apretadas y cuenta cada pulso de moneda con lo que paso con los creditos; para eso
// pregunta a la rocola cuales son sus botones. Sin ganchos: son clases parciales de Form1 que solo leen (no cambian nada de XP), salvo el
// respaldo de la moneda (la 55), que suma con el AddCoin de XP la moneda que la rocola no sumo.
//   - SOLO REPITEN las flechas y el ROJO (REGRESAR) y las teclas que no son botones de la rocola (el teclado del dueno: Retroceso en el
//     buscador, las flechas de Ctrl+F3...). NO repiten el VERDE (PONER), la MONEDA ni SALTAR (decision del dueno del 4-12-2026: el verde
//     mantenido abria el disco y su repeticion ya caia dentro y pedia la primera cancion). Los botones de volumen (rocola_teclas_volumen.txt,
//     las teclas multimedia) no son de los ocho: siguen repitiendo como siempre.
//   - Sin ROCOLA_OS vale igual: es lo que en XP hacia Windows en el origen (el bit 30 de WM_KEYDOWN); la bitacora si depende de lo del sonido.
using System;

namespace Rocola
{
    public partial class Form1
    {
        // ¿esa tecla de Windows se repite al dejarla apretada? (el hilo de las teclas; solo lee campos de configuracion)
        internal bool RocolaOsTeclaRepite(int vk)
        {
            Tecla k = (Tecla)(vk & 0xFF);
            return !(IsOK(k) || IsCoin(k) || IsSkip(k));
        }
        internal bool RocolaOsTeclaEsMoneda(int vk) { return IsCoin((Tecla)(vk & 0xFF)); }
        internal int RocolaOsCreditos() { return credits; }
        // por que una moneda que se entrego no sumo creditos (en el hilo de la pantalla, justo despues de entregarla), sin ganchos: solo lo que se puede ver
        internal string RocolaOsMotivoSinCredito()
        {
            if (arranqueEnEspera) return "la rocola aun lee las tablas del arranque: la tecla espera su turno";
            if (Hoja.Activa != null) return "hay una ventana del dueno abierta (Ctrl+F3 u otra): se queda con las teclas";
            if (configMode) return "el asistente de botones esta pidiendo teclas";
            return "la rocola la recibio y no la conto como moneda";
        }
        // (14-12-2026, la 55, LAS MONEDAS) EL RESPALDO DE LA MONEDA: «un pulso de moneda nunca se tira». La llama el lector de las teclas en el
        // hilo de la pantalla, justo despues de entregar el apretar de una moneda que no sumo creditos (TeclasLinux.EntregaReal). Suma lo de una
        // moneda con el AddCoin de XP (lo mismo que ProcessCmdKey: creditos, estadisticas, estado guardado, letrero) cuando la tecla iba a la
        // ventana de la rocola y no la sumo (PantallaRocola.LlegaTecla la tira si la rocola no tiene foco ni es la ventana activa). No la suma
        // cuando no sumarla es lo correcto: el arranque aun lee sus tablas (la tecla espera su turno y se cuenta despues), el asistente de botones
        // esta pidiendo teclas (el dueno elige el boton de la moneda) o hay una ventana del dueno abierta (las que no escuchan la moneda son a
        // proposito las de escribir -ArchivosHoja, VentanaImagen-: la moneda y la letra son la misma tecla; las demas la suman con
        // MonedaTambienAqui). true = la sumo.
        internal bool RocolaOsMonedaDeRespaldo()
        {
            if (arranqueEnEspera || configMode || Hoja.Activa != null) return false;
            AddCoin();
            return true;
        }
    }
}
