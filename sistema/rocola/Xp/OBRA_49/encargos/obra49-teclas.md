# Encargo T (sistema-49): LAS TECLAS desde la raíz — la moneda que se traga, el verde mantenido y la bitácora de las teclas

Lee primero `sistema/rocola/Xp/OBRA_49/encargos/obra2-base.md` (las reglas comunes; lo que aquí se dice de distinto MANDA sobre ella) y,
en `PENDIENTE.md` §1a, el renglón **«LAS TECLAS: la moneda que se traga y los botones "pegados"»** entero (puntos 1 a 4 y «EL ARREGLO
DEFINITIVO PROPUESTO»): es el análisis de la causa raíz, con archivo y línea. En `AGENTS.md`, la entrada del 4-12-2026 que empieza
«Peticiones del usuario del 4 de diciembre de 2026, para sistema-49 («busca si algo causa que la rocola se trage monedas…»)», punto (0) y (1).

## Lo distinto de la base para este encargo
- Tu letra: **T**. Tu carpeta de trabajo: `/root/rocola-trabajo/obra49-T` (compila a `/root/rocola-trabajo/obra49-T/bin`; baterías en
  `/root/rocola-trabajo/obra49-T/w`). El candado de las baterías pesadas: `/root/rocola-trabajo/fase11/pesado.lock`.
- EL PROGRAMA DE REFERENCIA (la rama sin tus cambios, commit e80bfb7) ya está compilado en `/root/rocola-trabajo/ref-e80bfb7`.
- La regla «HASTA LAS 19:30 UTC NO CORRAS NINGUNA BATERÍA» de la base NO vale aquí (era de otra máquina): puedes correr baterías, con el candado.
- Tus ganchos libres: **g710 a g719** (lo ideal: ninguno; todo cabe en `Plataforma/` y `Nativo/`).
- Commits: mensajes en español (qué y por qué). Termina cada mensaje con esta línea exacta (y NINGÚN nombre de modelo en el mensaje):
  `Claude-Session: https://claude.ai/code/session_01Vz78CueNJw13ZR418LLYtR`
- Esta máquina NO tiene `/dev/uinput` (no hay teclado fingido del núcleo): mira «Cómo se prueba».

## Lo que vio el dueño y lo que decidió
- «a veces el traga monedas se traga las monedas, pero siempre a la segunda ya funciona» (la moneda va a la MISMA placa USB que los botones;
  la marca de la placa no la recuerda).
- «se quedó presionado el verde y se puso una canción que no quería» (22-11-2026).
- Los botones que seguían mandando tras soltarlos NO le han vuelto a pasar desde sistema-43; en Windows XP nunca le pasó.
- DECIDIÓ: **el VERDE actúa UNA vez por pulsación** (no se repite al dejarlo apretado). Las flechas siguen repitiendo (correr la lista) y el
  ROJO también (la guía del rojo mantenido, borrar en el buscador).
- Su instrucción: «hay que arrancar el problema de raíz, resolverlo desde donde venga»: el arreglo va en la capa donde nace el fallo, no un
  parche encima. A ti te toca la capa del PROGRAMA y la BITÁCORA que dirá si las otras capas (Linux/USB, la placa y el monedero) fallan.

## Tus archivos
`Plataforma/TeclasLinux.cs` (el lector de evdev, la repetición, `FisicaSabida`), `Nativo/PantallaRocola.Vistas.cs` (`LlegaTecla`),
`Nativo/PantallaRocola.Teclado.cs` (`AnotaTecla`), `Nativo/Hoja.Entrada.cs` si hace falta (las ventanas del dueño reciben `repetida`),
`Plataforma/VolumenTeclas.cs` (solo si lo necesitas para que el volumen siga igual), y archivos NUEVOS tuyos (p. ej.
`RocolaOs/RocolaOs.TeclasBitacora.cs`, la orden de prueba y la batería `Pruebas/RocolaOs/teclas/`). `Codigo/` NO (mira cómo se leen las
teclas configuradas: `rocola_teclas.txt`, los campos `keyUp`… `keyCoin` de `Codigo/Form1.cs` 642-649 y quién los carga; desde
`RocolaOs/` -clases parciales de `Form1`- se pueden leer sin gancho).

## Lo que hay que hacer (el arreglo definitivo, en la capa del programa)
1. **«Repetida» se decide EN EL ORIGEN.** El núcleo solo entrega valor 1 cuando la tecla pasa de arriba a abajo (y su propia repetición como
   valor 2): CADA valor 1 que se lee es una pulsación nueva. `LlegaTecla` debe recibir `repetida` de quien la llama (el lector de evdev:
   siempre false; la repetición que fabrica el programa: true; `ROCOLA_PULSA`: como hoy) en vez de deducirla de su tabla (`AnotaTecla`).
   La tabla se queda solo para lo que la usa como estado (GetKeyState, `SegunCola`). Con esto una moneda real NUNCA se tira aunque la tabla
   haya quedado vieja. Comprueba en `Codigo/Form1.cs` `ProcessCmdKey` todo lo que mira `msg.Repetida` (moneda 1962/1980, SALTAR 1983, el
   combo del buscador 2108, REGRESAR 2112/2145, Ctrl+Alt+Q 1931) y que con el cambio cada uno se porta como en XP con un teclado sano.
2. **Solo repiten las FLECHAS y el ROJO** de los botones de la rocola (las teclas configuradas en `rocola_teclas.txt` como arriba, abajo,
   izquierda, derecha y regresar). VERDE, la MONEDA, SALTAR y las demás teclas configuradas NO se repiten. Las teclas que NO son botones de la
   rocola (el teclado del dueño en Ctrl+F3, Archivos, el buscador con teclado) se repiten como hoy (la repetición de XP: 500 ms y 30/s),
   con los seguros de abajo. Los botones de volumen (`rocola_teclas_volumen.txt`, `VolumenTeclas`) siguen exactamente como hoy.
3. **El latido de la repetición es el del propio núcleo.** Mientras el núcleo cree una tecla abajo manda eventos de valor 2 (hoy `Lee` los
   tira). Úsalos como latido: si dejan de llegar (más de ~150 ms sin latido, ajústalo a lo que el núcleo de verdad manda: retraso 250 ms y
   periodo 33 ms de fábrica, `EVIOCGREP`), la tecla ya no se repite. Para un aparato SIN repetición del núcleo (sin `EV_REP` en `EVIOCGBIT`),
   pregunta con EVIOCGKEY como hoy. Y si Linux no contesta (EVIOCGKEY falla: hoy `est < 0` SIGUE REPITIENDO), **NO repetir**.
4. **`SYN_DROPPED`.** Cuando llega: tirar los eventos hasta el siguiente `SYN_REPORT` (como dice la documentación de evdev), releer el estado
   con EVIOCGKEY y entregar los «soltar» (y los «apretar», como pulsación nueva) que falten. Apuntarlo en la bitácora.
5. **Conciliación de TODAS las teclas** que la rocola cree abajo (no solo la última, `repiteVk`): mientras haya alguna, cada ~100 ms se
   comparan con EVIOCGKEY y se entrega el soltar que falte. Apuntar cada soltar corregido.
6. **Tope de 20 s**: una tecla que el núcleo da apretada más de 20 s deja de repetirse y se apunta («¿botón trabado?»); la siguiente
   pulsación de verdad la arregla.
7. **Aparatos nuevos o que vuelven: cada 250 ms** (hoy `AbreNuevos` cada 2 s; inotify sobre `/dev/input` si te sale limpio, si no un
   listado barato). Un aparato que se va: se cierra, sus teclas abajo se sueltan (como hoy en la desconexión) y se apunta.
8. **LA BITÁCORA DE LAS TECLAS** (en la bitácora de Rocola OS, `RocolaOs.Apunta("teclas", …)` o como la escriban las demás funciones; mira
   que entre en `rocola_os_bitacora.txt`, que es lo que el dueño copiará del bar). Lo que debe decir:
   - cada PULSO DE MONEDA: hora, cuánto duró apretada (con la hora del núcleo de cada evento, `input_event.time`; pon el reloj del aparato en
     MONOTONIC con `EVIOCSCLOCKID` si te sirve) y SI SE ACREDITÓ (compara los créditos antes y después de entregarla, desde `RocolaOs/`; si
     no se acreditó, por qué: repetida, buscador abierto, lo que sea que se pueda saber sin gancho);
   - cada `SYN_DROPPED`, cada soltar corregido por la conciliación o por el latido, cada tope de 20 s;
   - cada placa que aparece o se va: su ruta, NOMBRE (`EVIOCGNAME`) y su id (`EVIOCGID`: bus, fabricante:producto, versión), una vez por
     aparición (esto es lo que nos dice el modelo de la placa sin preguntarle al dueño);
   - los renglones del NÚCLEO sobre USB y HID (reinicios del aparato, desconexiones, «input irq status», `hid_io_error`, «reset … USB
     device»…) leídos de `/dev/kmsg` desde que arranca la rocola (si no se puede abrir, dilo una vez y sigue); solo los que hablan de USB,
     HID o input; con tope (p. ej. 30 por minuto y un «N renglones más» después) para que una placa ruidosa no llene el disco;
   - los botones normales NO se apuntan uno por uno (sería ruido): solo lo raro. Un renglón al arrancar con las placas abiertas y su modelo.
   Todo con tope de tamaño (mira cómo recorta su bitácora Rocola OS) y nunca en el hilo del sonido.
9. Sin `ROCOLA_OS`, la parte nueva que cambia el comportamiento (1-7) ¿debe ir igual? SÍ: es un arreglo de la capa que imita a Windows (en
   XP el «repetida» lo decidía Windows en el origen); sin `ROCOLA_OS` solo no se escribe la bitácora de Rocola OS si esa bitácora no existe
   sin él (decídelo mirando el código y dilo).

## Cómo se prueba (sin `/dev/uinput`)
- Separa el lector de lo que lee: que el lector pueda trabajar sobre un «aparato» fingido (los eventos de `input_event` de 24 bytes que le
  das tú y un estado de teclas fingido para EVIOCGKEY/EV_REP), por ejemplo con una variable SOLO de pruebas (`ROCOLA_TECLAS_FALSAS=CARPETA`:
  cada aparato fingido es un FIFO con sus eventos y un archivo con su estado de teclas, su nombre y su id). Lo de verdad
  (`/dev/input/event*`) sigue igual cuando la variable no está.
- Una orden `--prueba-teclas` (rápida, sin pantalla) con escenas que FALLEN con el código de hoy (compruébalo con la referencia o con tu
  primer commit) y pasen con el tuyo: un soltar perdido seguido de una moneda (debe acreditar a la primera); `SYN_DROPPED` con un soltar
  dentro; una placa que se desconecta con una tecla abajo y vuelve; pulsos de moneda de 20 ms seguidos; el latido del núcleo que se corta
  con la tecla «abajo»; EVIOCGKEY que falla (no se repite); el tope de 20 s; VERDE y la MONEDA nunca repetidos; flechas y ROJO sí; un
  teclado normal sí; el renglón de la bitácora de cada pulso con su duración.
- Una batería `Pruebas/RocolaOs/teclas/prueba.sh` que abra la rocola ENTERA fuera de pantalla con aparatos fingidos (que pase por `Lee` de
  verdad) y compruebe por lo que se ve o se guarda: (a) VERDE mantenido 1,5 s sobre un disco de la pared: abre el disco y NO pide canción
  ni gasta crédito; (b) moneda tras un soltar perdido: acredita a la primera; (c) la flecha mantenida sigue corriendo la lista; (d) el
  ROJO mantenido sigue haciendo lo de hoy (la guía del rojo); (e) la bitácora trae el nombre e id de la placa fingida y la duración de
  cada pulso. Mira cómo abren la rocola y leen los créditos y la cola otras baterías (`unica`, `apagones`, `asistente`).
- Corre también, con el candado y comparando cada MAL con la referencia: `asistente` (usa mucho `ROCOLA_PULSA` y el rojo mantenido),
  `catalogo` (sus partes de paredes y del buscador), `buscador2`, `unica` y `volumen`. Todo lo que pasaba debe seguir pasando.
- `python3 Pruebas/RocolaOs/ganchos.py` TODO BIEN y la compilación con 0 errores y los 10 avisos de siempre.
- Al final, dime EXACTAMENTE qué comprobar en la rocola de verdad con un teclado y la placa (que aquí no se puede): pasos sencillos para
  la consola de mantenimiento (Ctrl+Alt+F2) si hacen falta.

## Lo que NO es tuyo
- Nada de la placa, el monedero ni el núcleo (la línea del núcleo, `usbhid.kbpoll`, quirks): solo si la bitácora lo pide, y eso lo decide
  el orquestador con los datos del bar.
- Nada visual (el cliente no debe ver ningún cambio salvo que el verde ya no pide canciones al dejarlo apretado).
