// ARREGLOS DE LA GRABACION (S1 y S2, 13-10-2026; peticion: «Haz S1, S2, S3, S4 y S5»).
//
// Dos defectos de algunas copias que en el bar se oyen, y que esta etapa arregla solo en las canciones que los traen. En
// las demas no toca ni un bit: sale exactamente lo que entro.
//
// S1. UN CANAL MUDO, POR LOS DOS. Hay copias viejas (de cassette, de vinilo o mal convertidas) con un canal vacio. Con
//     las bocinas repartidas por zonas, en media sala esa cancion no se oye. Si un canal pasa 1,5 s mas de 30 dB por
//     debajo del otro mientras el otro suena, los dos dan el que suena, cada uno a -3 dB: la suma de potencias es la
//     misma, asi que el nivelado (que midio el original) sigue valiendo. Entra en medio segundo; en cuanto el canal mudo
//     vuelve a sonar (a menos de 20 dB del otro) se quita en medio segundo. En un silencio de los dos no cambia nada.
//     Un instrumento grabado a un lado con su eco en el otro no llega a 30 dB de diferencia: no lo toma por mudo.
//
// S2. QUITAR LA CORRIENTE CONTINUA. Una grabacion con continua (la onda entera corrida hacia arriba o hacia abajo) gasta
//     margen del limitador, que baja la cancion de mas, y empuja los conos sin sonar. Se sigue la media de cada canal
//     (constante de 2 s, unos 0,08 Hz). Si pasa de -50 dBFS durante 3 s, se resta, entrando en un segundo; si baja de
//     -56 dBFS durante 5 s, se deja de restar. Restar la media lenta es un paso-alto por debajo de 0,1 Hz: no se oye.
//
// PASO DIRECTO (S4, «Escuchar sin mejoras»): con Pasa, los dos arreglos salen en su rampa y la etapa queda en pase.
//
// DISCO CONTINUO: la pista siguiente del mismo disco sigue con lo medido por la anterior (Sigue), asi no hay un salto en
// el cambio: si la anterior restaba la continua, la siguiente tambien, desde la primera muestra.
//
// Cuesta unas sumas y productos por muestra. Mono: solo S2. Mas de dos canales: pasa tal cual.
using System;
using System.Collections.Generic;
using NAudio.Wave;

namespace Rocola
{
    public partial class Form1
    {
        // El zumbido medido de una cancion (50 o 60 Hz), o 0 si no lo trae o aun no se sabe (T6, algoritmo 6 del repaso).
        private int ZumbidoDe(string ruta)
        {
            SonoridadIntegrada s;
            Dictionary<string, SonoridadIntegrada> t = integCache;
            if (ruta == null || t == null || !t.TryGetValue(ruta, out s) || !s.ConZumbido) return 0;
            return s.ZumbidoHz;
        }
    }
}
