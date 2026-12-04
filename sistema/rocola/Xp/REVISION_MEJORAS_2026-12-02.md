# Mejoras de rendimiento y de funcionalidad: la revisión del 2-12-2026

> **Nota del 4-12-2026 (encargo Q de sistema-49):** «Rocola en casa» (`sistema/casa`), el buzón de la rocola (`rocola-buzon`) y lo que solo existía para ellos (la orden «ajuste» y los avisos `/run/rocola-buscar-ya`, `rocola-reinicia-programa-ya` y `rocola-pide-diagnostico`) se quitaron por decisión del dueño. Lo que los sustituye: guardar la bitácora y el diagnóstico en una memoria USB (Ctrl+F3 -> Equipo), «Buscar ahora» en Ctrl+F3 -> Actualizaciones y la página del teléfono, que pide el diagnóstico completo (`RocolaOsVidaDiagnostico`). Lo que sigue y habla del buzón o de «Rocola en casa» es historia.

Petición del dueño (2-12-2026): «Busca mejoras en todo el programa, de rendimiento y funcionalidad, también con el modo Spotify busca
optimizaciones de rendimiento y funcionalidad.» Solo Rocola OS (`rocola-xp` y los guiones del sistema; `Rocola/` no se toca; los videos,
congelados, tampoco).

**Estado: los cinco paquetes (L, V, F, D y R) HECHOS Y JUNTADOS (§1b).** Cuatro revisores de solo
lectura (G1 dibujo y pantalla; G2 arranque, trabajo de fondo, memoria y disco; G3 funcionalidad; G4 Spotify), la comprobación de la sesión de
lo que dicen (abajo, «CIERTO» = visto en el código por la sesión) y cinco programadores (R, F, V, L y D), cada entrega revisada línea por
línea, probada y juntada por la sesión. Lo que cambia lo que se VE o se OYE no se hace: va en la lista del dueño (§3).

## 1. Lo que se encontró y lo que se decidió

### El buscador nuevo (paquete R)
- **Cada tecla rehace y resube ENTERA la imagen quieta del buscador** (CIERTO: el gancho g690 mete la versión del panel de sugerencias en
  `FirmaFija` y `ZonaBuscador` devuelve «entera» cuando cambia). Antes del panel, teclear no tocaba esa imagen (5,9 ms a 1080p según el
  comentario de XP; el triple en la rocola, estimado). SE HACE: lo que no depende del panel se guarda dibujado y el panel se pinta encima
  (idéntico byte a byte); si la medida lo pide, se sube solo el rectángulo del panel.
- Un modelo de sugerencias igual al publicado estrena número y provoca otro horneado (tras cada respuesta de Spotify): SE HACE (conserva su
  número).
- El índice de lo aprendido de Spotify se rehace entero tras cada respuesta (hasta 20 000 nombres normalizados tres veces): SE HACE (cadenas
  ya normalizadas, no antes de 10 s).
- `RocolaOsB2Fama` reserva cinco arreglos grandes en cada refresco; un `Contains` lineal por tecla; `Interpreta` puede calcularse otra vez
  en el hilo de la pantalla: SE HACEN.
- Con la API de Spotify sin red o frenada, las sugerencias y el «¿Quisiste decir…?» proponen nombres del catálogo abierto que llevan a una
  lista vacía: SE HACE (sin red, solo de la biblioteca).
- Al arrancar se leen hasta 1 500 búsquedas guardadas y se tienen todas en memoria a la vez: SE HACE (de una en una).

### El trabajo de fondo y la memoria (paquete F)
- **El hilo de las copias mira TODA la biblioteca cada 15 s, para siempre** (CIERTO: en `RocolaOsCopias.Corre` la variable `algo` nunca
  vuelve a ser verdadera), y cada 2 s mientras haya una pareja por medir (todas las semanas del primer repaso). Medido por el revisor con
  `strace`: un `stat` por canción cada 15,0 s; con 30 000 canciones, 60 a 100 ms de procesador y 8 MB de basura por pasada en la máquina de
  pruebas. SE HACE: lo caro solo cuando la lista es nueva.
- **El repaso de los huecos lee 1,15 MB de cada MP3** aunque su resultado solo lo usa el mando «Arreglar agudos y huecos de MP3 viejos»
  (apagado de fábrica) y un punto de la regla de las copias: unas 2 horas de un núcleo del A4 y 34 GB leídos con 30 000 canciones
  (estimado). SE HACE con cuidado: apagado, sin repaso (las copias se miden a demanda); al encender, primero lo que suena y la cola.
- Las cuatro listas de la biblioteca (medida, copias, letras, huecos) se rehacen en el hilo de la PANTALLA cada hora aunque nada cambie, en
  el mismo latido (30 a 50 ms medidos con 30 000 canciones; el triple en la rocola): SE HACE (la pasada de cada hora, en su hilo).
- Al arrancar, leer las tablas deja unos 150 MB de basura por tabla (`ReadAllLines` + `Split`): SE HACE (sin cadenas de paso; resultado
  idéntico).
- `pared/estado` se escribe cada 2 s desde la pantalla (CIERTO: su texto lleva la memoria y los cuadros, que siempre cambian): SE HACE.
- **La bitácora se borra entera por los renglones «ficha de …»** (CIERTO: uno por cada canción mono, con retumbe, con énfasis, falsa o
  dañada; la bitácora de 256 KB se vacía al llenarse y se pierden el arranque y los fallos de todo lo demás): SE HACE (solo dañadas y
  falsas una por una; lo demás, contado).
- Las nebulosas hacen dos veces por cuadro una cuenta de unos 90 µs (CIERTO: dos `Pico` en `Pinta`): SE HACE solo lo exacto (memorizar lo
  que no cambia). NO la rejilla más gruesa (no es bit a bit).
- Los cuatro desenfoques del vidrio caen en el mismo cuadro: SE HACE (repartidos; mismo coste medio). Y un renglón en la bitácora si el
  desenfoque se da por imposible.
- El catálogo abierto se descomprime con dos copias de más (pico de unos 70 MB): SE HACE.

### La rocola a distancia (paquete V)
- **`/run/rocola-vivo.txt` no lo escribe nadie** (CIERTO; lo escribía el programa retirado el 14-11-2026): «Rocola en casa» enseña «Lo que
  pasa ahora» en blanco, `rocola-pantalla` no sabe la medida de la pantalla, y lo que cada función cuenta de sí misma se calcula y se tira.
  SE HACE: el latido lo escribe (lo que suena, la cola, los créditos, la biblioteca, la noche, la pantalla, si está libre y lo de cada
  función).
- **La orden «ajuste» del buzón nunca se conectó** (decisión del dueño del 14-11-2026; `AjusteDeFuera` está escrita y probada y nadie la
  llama): SE HACE.
- «Cuando esté libre»: `reiniciar_programa` y `reiniciar_equipo` sin «ya» contestan «todavía no se puede»: SE HACE (esperan a que la rocola
  esté libre, con la regla de XP del cambio de día; el reinicio del programa conserva créditos y cola).
- «Rocola en casa» no avisa de lo grave (un sistema que falló y volvió al anterior, el disco de la música sin revisar, los datos casi
  llenos, los errores de las últimas 24 h, la rocola sin canciones): SE HACE (la compilación de casa NO se lanza: la pide el dueño).
- Con el reloj de la placa mal puesto se borra la semana de «Lo más pedido»: SE HACE (no se poda ni se guarda si «hoy» es anterior a lo
  guardado).
- El buzón busca llaves en cada vuelta (cada minuto) si no existe `rocola_buzon.txt`: SE HACE (cada 15 minutos).
- El diario de Spotify (`rocola_spotify_dias.txt`: por día, pedidas, enteras, devueltas por motivo, sustituidas, peticiones y 429, y el
  silencio antes del primer sonido): SE HACE.

### El arranque y los tropiezos (paquete L, solo guiones)
- Si la rocola se cae 4 veces seguidas, la siguiente apertura va SIN Rocola OS (la rocola de siempre con su sonido) y queda apuntado; una
  caída suelta o un reinicio pedido no cambian nada: SE HACE. (Es comportamiento nuevo solo cuando ya está cayéndose en bucle: se le dice al
  dueño.)
- La hora por internet se reintenta una vez por hora: SE HACE (cada 2 minutos mientras falte).
- Si `rocola-discos` no encuentra música, no hay segundo intento: SE HACE (dos intentos más antes de abrir, y queda apuntado; con música a
  la primera, ni un segundo más).
- `/rocola/datos/rocola.txt` solo se recorta al reabrir: SE HACE (también con la rocola abierta, al pasar de 8 MB).
- La espera de la tarjeta de sonido (`sleep 1`, y se elige dos veces) y el `find` de las letras de XP en cada apertura: SE HACEN.

## 1b. Lo hecho y juntado (2-12-2026)

### Paquete L: el arranque y los tropiezos (solo guiones; `sistema/ACT_sistema-activa.md`, último apartado)
- **Arranque seguro** (`usr/bin/rocola`): tras 4 caídas seguidas (las que ya contaba el lanzador: una vuelta buena, un reinicio pedido o la
  consola de mantenimiento ponen la cuenta en 0) la siguiente apertura va SIN `ROCOLA_OS` (la rocola de siempre, con su sonido; sin cielo
  vivo, Spotify ni buscador nuevo). Queda en la bitácora y en `/run/rocola-modo-seguro`. Vuelve a lo normal al siguiente encendido, o si
  aguanta 10 minutos en pie y se cierra por otra causa.
- **La hora**: mientras falte `/run/rocola-hora`, un intento de NTP cada 2 minutos (antes, uno por hora); al salir bien, la marca y el
  reloj de la placa, y el bucle se acaba.
- **Sin música**: si `rocola-discos` no encuentra ninguna carpeta, hasta 2 intentos más (10 s) antes de abrir; si sigue sin, bitácora y
  `/run/rocola-sin-musica`. Con música a la primera, ni un segundo más (comprobado que `rocola-discos` se puede correr otra vez: mira lo ya
  montado).
- **`rocola.txt`** se recorta también con la rocola abierta (cada minuto se mira; al pasar de 8 MB queda el último 1 MB).
- **La espera de la tarjeta** de sonido en vueltas de 0,2 s (con respaldo a 1 s) y una sola elección de tarjeta por apertura; y con las
  letras de XP ya copiadas (`.completo` y Tahoma) no se recorre el disco de Windows en cada apertura.
- Pruebas (`Pruebas/Lanzador`, casos nuevos `seguro registro tarjeta letras hora musica`, repetidos por la sesión con todo juntado): 38
  bien, 0 mal (con los guiones de antes fallan 21 de esas 38: sí distinguen). Comprobado en la imagen de sistema-47 que `nice`, `timeout`,
  `ntpd` y `hwclock` están (BusyBox). Sin probar: el sistema entero (QEMU), el A4, un NTFS de verdad.

### Paquete V: la rocola se deja ver y mandar desde casa (`FASE11_andamio.md`, `sistema/casa/LEEME.md`)
- **`/run/rocola-vivo.txt`** vuelve a existir (`RocolaOs/RocolaOs.Vida.cs`, función «vida», siempre encendida con Rocola OS): cada 15 s, y
  al momento si cambia lo que suena, la cola o los créditos. Dice lo que suena, la cola, los créditos, la biblioteca, la noche, la vista, la
  medida de la pantalla (lo que necesitaba `rocola-pantalla`), si la rocola está **libre** (la regla de XP para cambiar de día: sin música,
  sin cola, créditos en 0 y 10 minutos sin botones; además, sin la ventana de ajustes ni un diagnóstico en marcha) y lo que cada función
  cuenta de sí misma. Nunca llaves. Se borra al cerrarse la rocola y el buzón no se fía de uno de más de 60 s.
- **La orden «ajuste CLAVE=VALOR»** del buzón (decisión del dueño del 14-11-2026), conectada: solo las claves declaradas de `rocola_os.txt`,
  con su validación; un nombre que huela a llave se rechaza; la respuesta («bien: …» o «mal: …») sube tal cual. «Rocola en casa» tiene su
  tarjeta «Cambiar un ajuste de la rocola».
- **«Cuando esté libre»**: `reiniciar_programa`, `reiniciar_equipo`, `apagar` y `diagnostico` sin «ya» esperan (hasta 6 horas) a que la
  rocola diga `libre=1`; «cancelar» los quita; con «ya», al momento como siempre. El **diagnóstico a pedido** corre el mismo de Ctrl+F3 →
  Equipo cuando la rocola está libre (ocupa la pantalla unos minutos; un toque lo corta) y su informe se sube solo.
- **«Rocola en casa» avisa en rojo** de: un sistema que falló y volvió al anterior, el disco de la música sin revisar, los datos casi llenos
  (menos de 64 MB), el arranque seguro, la rocola sin música; y cuenta los errores de las últimas 24 horas, no el archivo entero. (Su
  compilación de GitHub NO se lanzó: la pide el dueño.)
- **La semana de «Lo más pedido»** no se borra con el reloj de la placa mal puesto (un «hoy» anterior a lo guardado y anterior a la fecha
  del programa: no se poda ni se guarda, y se cuenta en el día más nuevo del archivo).
- El buzón busca su llave cada 15 minutos (antes cada minuto mientras faltaba) y sube `modo-seguro` y `sin-musica`.
- Al juntar (la sesión): la espera de la respuesta de «ajuste» no depende de que `sleep` sepa de decimales; `andamio/prueba.sh` con la base
  de los ganchos de hoy.
- Pruebas: `vida/prueba.sh` (nueva; corre en un espacio de procesos aparte porque el buzón llama a `killall`, `reboot` y `poweroff`),
  `atraccion-semana` (36, eran 22) y `casa.sh`. **Sin probar:** correr el diagnóstico completo desde el pedido (fuera de pantalla no hay
  tarjeta que medir), nada con GitHub de verdad, ni en el A4.

### Paquete F: el trabajo de fondo y la memoria (`CADENA_NUEVA_A.md`, «Menos trabajo de fondo»)
- **Las copias** ya no miran toda la biblioteca cada 15 s (ni cada 2 s con parejas por medir): la pasada completa solo con una lista nueva
  (la biblioteca cambió, la de cada hora, o al abrir «Copias repetidas»); entre tanto solo se mira si la medida cambió. Medido en la máquina
  de pruebas con 2 100 archivos, un minuto de reposo: de 9 549 consultas de archivo a 383.
- **El repaso de los huecos** solo corre si sirve (el mando «Arreglar agudos y huecos de MP3 viejos» o `relleno_huecos`); apagado, la regla
  de las copias mide a demanda el archivo que pregunta. Al encender el mando, primero lo que suena y la cola. `rocola_huecos.txt` se
  conserva.
- **Las cuatro listas de la biblioteca** (medida, copias, letras, huecos) solo se rehacen en la pantalla si la biblioteca cambió, y de una
  en una; la pasada de cada hora la hace el hilo de fondo con la lista que ya tenía.
- **Leer las tablas al arrancar sin basura** (`RocolaOs.TextoSpan.cs`): comprobado igual al lector de antes en 36 006 renglones de cada
  tabla; reservado de 118,8 a 19,6 MB (medida), de 76,9 a 19,2 (ficha) y de 340,6 a 20,8 (copias). El tiempo, parecido.
- **`pared/estado`** ya no se reescribe cada 2 s; **la bitácora** ya no se llena con los renglones «ficha de …» (uno por canción solo para
  dañadas y falsas; mono, retumbe y énfasis, contados y en un resumen).
- **Nebulosas**: las dos cuentas por cuadro, con memoria (idénticas bit a bit con y sin ella en 2 400 cuadros; de 105 a 46 µs). Al juntar,
  la memoria del golpe fuerte va por sus cuatro pesos (lo mismo por construcción).
- **Vidrio**: los cuatro desenfoques ya no caen en el mismo cuadro, y si el desenfoque se da por imposible queda un renglón con el motivo.
- **El catálogo abierto** se descomprime sin dos copias de más (de 53 a 24 MB reservados; idéntico).
- Las 26 huellas del sonido y las 3 del cielo, IGUALES a las de antes (repetido por la sesión con todo juntado).
- **A sabiendas:** el orden «lo más pedido primero» del repaso de la medida se pone al día al cambiar la biblioteca o al reabrir, no cada
  hora; un archivo cambiado en su sitio (misma cuenta de canciones) lo notan las copias en la pasada de cada hora, no a los 15 s.
- **Sin probar:** el cambio del mando de agudos en vivo de punta a punta; lo que gana el vidrio en una tarjeta de verdad; NativeAOT.

### Paquete D: el diario de Spotify (`FASE11_spotify-xp.md`, «El diario (2-12-2026)»)
- **`rocola_spotify_dias.txt`** en los datos: una línea por día (el día cambia a las 8 de la mañana, como la noche de XP), los últimos 30:
  pedidas, las que sonaron enteras, las devueltas en total y POR MOTIVO, las que Soloist puso solo y se pausaron, las tuyas que sonaron
  desde Spotify y las que volvieron a tu MP3, las peticiones a la API y sus 429, el silencio antes del primer sonido y lo que tardó en sonar
  (cuántas, mediana y máximo) y los reinicios de Soloist pedidos. Solo números y nombres de motivo.
- **Solo cuenta:** nada cambia lo que se ve, lo que se oye ni cómo se toca, se cobra o se devuelve. En el hilo del sonido, dos números por
  canción; el archivo lo escribe el hilo de Spotify como mucho una vez por minuto y al cerrarse. Con el reloj mal (antes de 2026) no cuenta
  ni escribe. Lo de hoy sale también en el estado de `/run` (`dia=`, `dia_*`), que el buzón ya sube sin cambiarlo.
- Al juntar (la sesión): un play ADELANTADO que ninguna fuente llegó a tomar (cancelado, o rechazado antes de que la canción se abriera) no
  se cuenta como el final de una pedida (salía como «otra» y descuadraba la línea).
- **Lo que mide de verdad:** el «silencio» es el que la fuente entregó antes del primer sonido (con el Soloist falso, 1 331 ms: el arranque
  de 1,3 s); no incluye la latencia de la tarjeta. «Suena» va desde que la rocola abre la canción hasta su primer sonido.
- **Para verlo cómodo en «Rocola en casa»** haría falta una tarjeta «Spotify hoy» (no hecha: su compilación la pide el dueño); mientras,
  se ve en el estado de Spotify que sube el buzón o pidiendo el archivo.
- Pruebas: `--prueba-spotify-diario` 26 bien; escena nueva `diario` de `spotify-xp`. **Sin probar:** las cuentas de la API, de las
  sustituidas y de los reinicios en una escena de punta a punta (solo en las cuentas); nada con Soloist de verdad.

### Paquete R: el buscador nuevo, más ligero (`REDISENO_BUSCADOR/PROPUESTA.md`, «Más ligero»)
Todo da LO MISMO que antes (lo que se ve, el orden de los resultados, lo que se sugiere y se corrige); solo cuesta menos por tecla.
- **R1, la imagen quieta del buscador** (ganchos g698 y g699 en `Codigo/Form1.Video.cs`; `RocolaOs.BuscadorSugerenciasQuieto.cs`): si lo
  único que cambió desde la hornada anterior es el panel de sugerencias, se borra, se dibuja y se sube a la tarjeta SOLO el trozo del panel
  (con 2 puntos de respiro; no pasa por ninguna tecla). Con cualquier otra cosa (otra medida, un aviso, la línea «Resultados de…», un
  renglón elegido), la imagen entera como siempre. **Mismos bytes:** con `ROCOLA_SUG_COMPARA=1` cada hornada se compara con la entera de
  siempre: 0 bytes distintos en 84 comparaciones (1024x768 y 1920x1080). En la máquina de pruebas, por tecla: de 1,27 a 0,55 ms a
  1024x768 y de 1,87 a 0,63 ms a 1920x1080, y se sube el 16 % y el 10 % de los puntos. Lo que ahorra la subida en una tarjeta de verdad
  NO está medido (aquí no hay tarjeta).
- **R2:** un modelo de sugerencias que dice lo mismo que el publicado conserva su número: tras cada respuesta de Spotify ya no se rehace la
  imagen sin que se vea nada distinto.
- **R3, lo aprendido de Spotify** (`RocolaOs.Buscador2Dic.cs`): cada nombre se guarda ya normalizado y el índice no se rehace antes de
  10 s del anterior: con 20 000 nombres, de 242 ms y 30,5 MB a 151 ms y 16 MB. El índice sale con lo mismo y en el mismo orden.
- **R4:** `RocolaOsB2Fama` sin cinco arreglos nuevos por refresco; la lista de aciertos del artista con marcas en vez de búsquedas
  lineales; `Interpreta` no se calcula dos veces (el hilo de la pantalla espera hasta 10 ms a la respuesta del otro).
- **R5, sin red no se sugiere lo que no se va a encontrar:** con la API de Spotify sin red, frenada o con la llave rechazada, las
  sugerencias y el «¿Quisiste decir…?» salen solo de la biblioteca. Con la API bien, como siempre. Escena nueva `sugsinred`.
- **R6:** las búsquedas guardadas se leen al arrancar de una en una (antes hasta 1 500 a la vez, 17,3 MB vivos).
- **No se hizo:** G1-09 (esas funciones no se tocaron). **Se probó y se descartó:** guardar atajos, teclas y ayudas en un mapa y pegarlo
  (costaba más que dibujarlos).
- Ganchos: 215 (213 y los dos nuevos), `ganchos.py` TODO BIEN. Pruebas: `--prueba-buscador2` 174 bien (159 y 15 nuevas),
  `--prueba-buscador-spotify` 30 con su carpeta de memoria, escena `quieto` de `buscador2/sugerencias.sh` y `sugsinred` de `catalogo`.
  Los números de las baterías enteras con todo junto: `PENDIENTE.md` §3.

### Al correr las baterías con todo junto (2-12-2026, por la tarde)
- **Un seguro nuevo en la salida de sonido** (`RocolaOs.SalidaNuevaMotor.cs`; `CADENA_NUEVA_salida.md`, «Retoque del 2-12-2026: la tarjeta
  atascada»): una tarjeta que DICE que hay sitio y no da ninguno dejaba el hilo del sonido dando vueltas con un núcleo entero y la rocola
  muda para siempre. Ahora, a los 3 s así, se da por perdida y se vuelve a abrir, y la canción sigue. Con una tarjeta sana no actúa
  nunca (las 26 huellas del sonido, iguales). Escena nueva `atascada` de `salida-nueva` (8 de 8; con el programa de antes, 6 mal de 8).
- **La tarjeta de las pruebas se tragaba un corte** (`Pruebas/Windows/alsa/reloj.c`): de ahí salió lo de arriba y muchos «0.00 s» de las
  baterías corridas con la máquina cargada. Arreglada (hay que borrar las `.so` viejas de las carpetas de trabajo).
- **NativeAOT con el árbol final:** 16,9 MB, sin avisos de IL ni de AOT; las 26 huellas del sonido y las 3 del cielo iguales a las de
  antes de las mejoras y a las de JIT; las órdenes de prueba, bien en los dos.
- **Las baterías** (lo que dio cada una y cada fallo mirado): `PENDIENTE.md` §3, «Corrido el 2-12-2026».

## 2. Lo que se miró y NO se hace (con el motivo)
- Abrir el lanzador sin esperar a `rocola-discos`, poner el volumen una sola vez, repasar los discos solo cada día, no esperar los 2 s de
  la salida de sonido: ganan de 0,3 a 1 s de arranque y arriesgan dejar la rocola sin música o sin sonido.
- La rejilla más gruesa de las nebulosas: no da lo mismo bit a bit.
- Los sondeos de los guiones (2 por segundo el vigilante de Soloist): 0,2 a 0,5 % de un núcleo; no vale tocar los guiones de Spotify.
- Una caché de sellos de archivo: solo si tras lo de arriba el arranque sigue pesado.
- Dos trabajadores para la API de Spotify (una búsqueda no esperaría a un adelanto en vuelo): 0,2 a 0,6 s estimados a cambio de ráfagas
  contra una cuota que ya frena; se vuelve a mirar con Spotify de verdad.
- Mandar el `play` antes que las opciones en un arranque en frío: sin medir en el A4 no se toca.
- **Para probar en el A4 con el diagnóstico completo** (no se puede decidir aquí): el recolector de memoria con
  `DOTNET_gcConcurrent=0` y `DOTNET_GCgen0size=0x2000000` en `/usr/bin/rocola` (variables, sin recompilar).

## 3. La lista del dueño (cambian lo que se ve o se oye: él elige; lo visual, con maqueta)
**EL DUEÑO ELIGIÓ (2-12-2026): «Haz todo excepto el 12, porque dices que ya no es necesario».** Se hacen las doce; las que no cambian la
pantalla del cliente (1 a 7, 9, el silencio del final de la 11 y la 13) se programan ya; las tres que se ven (8, 10 y el «Cargando de
Spotify…» de la 11) van primero en maqueta. La 12 no se hace. Cómo va: la primera entrada de `AGENTS.md`.

1. **El silencio al empezar cada canción de Spotify** (hoy 1,3 s a propósito, para que no haya un hueco dentro de la canción): se podría
   bajar a casi nada cambiando la pieza del sistema por la que entra el sonido de Soloist (`rocola-pulso`). Pide la compilación COMPLETA y
   probarlo con Soloist de verdad. Recomendado, pero solo con la rocola delante.
2. **La memoria de «Lo mejor de ARTISTA» y de las paredes de artista, de 2 y 3 días a 7** (como las búsquedas): menos esperas y menos
   cuota. Recomendado.
3. **Reiniciar sola de madrugada para instalar un sistema nuevo** (hoy entra al siguiente encendido): solo con la rocola libre media hora y
   entre las 4 y las 9. A elegir.
4. **«Reabrir la rocola ahora» en Ctrl+F3 → Equipo** (conservando créditos y cola): muchos mandos «valen al reabrir» y hoy no hay botón.
   Recomendado.
5. **Agregar música desde una memoria USB** (Ctrl+F3 → Archivos): hoy hay que arrancar Windows XP. A elegir (trabajo medio).
6. **Horario del modo noche distinto viernes y sábado.** A elegir.
7. **Poner la fecha y la hora a mano** (sin internet y con el reloj mal no hay forma). A elegir; antes, saber si la placa tiene pila.
8. **«Lo más pedido de Spotify de la semana»** debajo del teclado, y qué enseñar ahí cuando aún no hay pedidas. Con maqueta.
9. **Ocultar las canciones explícitas de Spotify** (un interruptor, apagado de fábrica).
10. **Si Spotify no puede tocar, no ofrecerlo** (hoy salen sus resultados y al pedirlos dice «Espera un momento…»). Con maqueta.
11. **Quitar el silencio del final de las de Spotify** y **«Cargando de Spotify…»** mientras empieza. A elegir.
12. **Las sugerencias 0,15 s después de la última tecla** (un horneado por ráfaga en vez de uno por letra) y **el vidrio a 10 veces por
    segundo en equipos de 2 núcleos**. Solo si lo de §1 no basta.
13. **Cuánto le falta al repaso de la biblioteca** («quedan unos 3 días») en «La biblioteca», y **un mando «repasar solo con la rocola
    callada»**. A elegir.

## 4. Lo que los revisores vieron bien y no hay que tocar
El coste del sonido (2 ms de procesador por segundo de música con la cadena nueva; el billar 3 a 8), la medida (ya vectorizada), el reposo
del modo Spotify, la API (llave en memoria, conexión caliente, compresión, memoria de 7 y 30 días), las portadas, el play adelantado, los
créditos y la cola ante un apagón, los topes de todo lo que crece, el lanzador y la vuelta atrás del sistema, el motor del buscador (0,6 ms
por tecla), las nebulosas y las lunas (nada por cuadro que reserve memoria), y la ventana única (nada corre con ella cerrada).

## 5. Sin medir
Todo lo «medido» es de la máquina de pruebas (4 núcleos, más rápida que la rocola); lo del A4 y el A10 son estimaciones. Nada de esto se ha
probado en la rocola.
