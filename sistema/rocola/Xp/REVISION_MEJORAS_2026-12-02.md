# Mejoras de rendimiento y de funcionalidad: la revisión del 2-12-2026

Petición del dueño (2-12-2026): «Busca mejoras en todo el programa, de rendimiento y funcionalidad, también con el modo Spotify busca
optimizaciones de rendimiento y funcionalidad.» Solo Rocola OS (`rocola-xp` y los guiones del sistema; `Rocola/` no se toca; los videos,
congelados, tampoco).

**Estado: EN CURSO.** Hecho: cuatro revisores de solo lectura (G1 dibujo y pantalla; G2 arranque, trabajo de fondo, memoria y disco; G3
funcionalidad; G4 Spotify) y la comprobación de la sesión de lo que dicen (abajo, «CIERTO» = visto en el código por la sesión). Falta:
programarlo (cuatro paquetes: R, F, V y L), revisarlo, probarlo y juntarlo. Lo que cambia lo que se VE o se OYE no se hace: va en la
lista del dueño (§3).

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
