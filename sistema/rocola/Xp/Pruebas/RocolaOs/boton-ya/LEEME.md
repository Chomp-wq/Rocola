# El botón un cuadro antes (`boton_ya`, la 67)

Lo que se prueba: que al pulsar un botón la pantalla conteste un cuadro antes (unos 42 ms antes, unos 27 a 31 ahora) SIN repetir más barridos ni mover el cielo a saltos.
El código: `RocolaOs/RocolaOs.BotonYa.cs` y la espera de `Consola/Pantalla/Kms.cs`.

- `python3 reloj.py [TECLAS]` : la cuenta con reloj virtual (20 000 teclas; medio minuto). No depende de la carga de la máquina: es la que decide si algo quita cuadros. Compara la 66,
  «rehacer siempre» (lo primero que se hizo: repetía casi el doble de barridos) y lo de ahora (con el guardia y el costo de cada tecla). Si se cambia una regla del programa, se cambia aquí.
- `bash prueba.sh [SEGUNDOS]` : los dos archivos DE VERDAD contra libdrm, GBM y EGL de mentira (`falso.c`: barrido de 60 Hz, una tarjeta como la del bar, y la cuenta de los buffers), con
  `boton_ya` en 0 y en 1; teclas normales, abrir discos, muy seguidas, cesiones de pantalla, un cambio rechazado, un aviso perdido y una señal cada 3 ms (con el `Kms.cs` de la 66 sale MAL). Unos 5 minutos con 15 segundos por corrida.
  Pide gcc y, para que la carga no ensucie las cuentas, permiso para `chrt`. `BIN=CARPETA` usa el arnés ya compilado.

La pantalla de mentira reparte las imágenes como Mesa (la 69): se escoge al EMPEZAR a dibujar. Si se ve una sin pintar, si se quita la que está en pantalla o si se destruye su superficie, es una violación. La escena `renueva` prueba «Arreglar el parpadeo» (`Kms.Renueva`).

Lo que esto NO prueba: la Radeon del bar. Allí se comparan un día con `boton_ya=0` y otro con 1: `botones_latencia` y los cuadros por segundo de la bitácora y, en `rocola-vivo.txt`,
`boton_ya=1 rehechos=… guardia=… tarde=…` (`tarde` debe quedarse cerca de 0; `guardia` son teclas que tardaron y salieron como antes).
