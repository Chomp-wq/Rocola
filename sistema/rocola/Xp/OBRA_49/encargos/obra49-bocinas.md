# Encargo D (sistema-49): corregir las bocinas con una grabación del celular

Lee primero `sistema/rocola/Xp/OBRA_49/encargos/obra2-base.md` (las reglas comunes; lo que aquí se dice de distinto MANDA sobre ella) y, en
`AGENTS.md`, la entrada del 3-12-2026 «Decisión del usuario del 3 de diciembre de 2026 («La opción 2 si me gusta»…)» ENTERA (es tu encargo),
la del 3-12-2026 «Corrección … (el dueño al conectar el SU-1…)» (su equipo: el SU-1 por USB, el amplificador; NO supongas equipo), las del
modo billar nuevo (27 y 28-11-2026: la cadena B en mono, «nada que mueva el volumen a media canción», sin IA) y la del 1-12-2026 de la
revisión de la cadena (M2: la afinación con el celular en dBA/dBC). Cómo es hoy: `sistema/rocola/Xp/CADENA_NUEVA_B.md`,
`RocolaOs/RocolaOs.Billar2Curva.cs` (la curva del billar C = T + A + V; A es la afinación de 8 bandas con el celular, `RocolaOsBillar2Afinacion`),
`RocolaOs.Billar2*.cs` (la etapa B, el FIR de fase lineal), `RocolaOs.UnicaBillar.cs` (la hoja «Afinar con el celular…», «Tocar las 8 bandas»).

## Lo distinto de la base para este encargo
- Tu letra: **D**. Tu carpeta de trabajo: `/root/rocola-trabajo/obra49-D` (compila a `.../obra49-D/bin`; baterías en `.../obra49-D/w`).
  El candado de las baterías pesadas: `/root/rocola-trabajo/fase11/pesado.lock` (otros programadores lo usan: espera tu turno).
- EL PROGRAMA DE REFERENCIA: el orquestador te dice en el mensaje de arranque cuál usar.
- Tus ganchos libres: **g810 a g819** (lo esperado: ninguno; todo vive en `RocolaOs/`).
- Commits: en español (qué y por qué), terminando cada mensaje SOLO con la línea exacta
  `Claude-Session: https://claude.ai/code/session_01Vz78CueNJw13ZR418LLYtR` (ninguna «Co-Authored-By», ningún nombre de modelo de IA).
- Tus archivos: archivos NUEVOS tuyos (`RocolaOs.BocinasCelular*.cs`), lo mínimo en `RocolaOs.Billar2Curva.cs` y `RocolaOs.Billar2.cs` (el
  término nuevo de la curva y su clave, en bloques marcados «(D)»), tu hoja en `RocolaOs.UnicaBillar.cs` (bloque «(D)»), lo mínimo en
  `RocolaOs.UnicaVentanaPrueba.cs`, y las pruebas (`Pruebas/RocolaOs/billar-nuevo/` o una batería nueva tuya). Para leer la memoria USB,
  USA lo que ya hay en `RocolaOs.Archivos.cs` (solo lectura; no lo cambies). Otros programadores trabajan a la vez en la cadena A (la
  estimación de las no medidas), el modo noche y el repaso, la ventana Ctrl+F3 y el cielo: no toques lo suyo.

## Lo que hay que hacer (el plan que aprobó el dueño; tú decides los números y los justificas)
1. **TOCAR EL BARRIDO**: en Ctrl+F3 -> Billar, una hoja nueva «Corregir las bocinas con el celular…» (con el aspecto de las demás). Un botón
   toca, con la rocola en pausa y por la cadena B en MONO (como «Tocar las 8 bandas»), la señal de medida: una marca para encontrarla en la
   grabación y un barrido de tonos (seno exponencial, de grave a agudo; tú decides la duración, cuántas veces y el nivel, que no asuste en
   el bar ni recorte), con la parte que suena a la vista y lo que tiene que hacer el dueño en palabras sencillas: «Graba con el celular
   donde se sientan los clientes, en 2 o 3 lugares, un lugar por cada vez que tocas el barrido. App: RecForge II, en WAV, 48 kHz, fuente sin
   procesar». Que se pueda parar.
2. **LEER LAS GRABACIONES DE UNA MEMORIA USB**: el dueño copia las grabaciones a una USB y la conecta; un botón busca los archivos de sonido
   (WAV y lo que grabe un teléfono: M4A, MP3, OGG, FLAC, 3GP, AMR…) y los lee con ffmpeg (mono, en coma flotante). En cada grabación:
   encontrar el barrido por la marca, sacar la respuesta del local (deconvolución del seno exponencial: la de Farina), y COMPROBAR SOLA que
   la grabación sirve: que el celular NO metió ganancia automática ni quitaruido (escalones de nivel al empezar el barrido, el silencio entre
   barridos convertido en cero digital, el ruido de fondo que sube y baja), que no está saturada, que el barrido está entero y que hay
   bastante señal sobre el ruido en cada banda. Si algo falla, dilo en palabras sencillas y qué hacer («Tu celular bajó solo el volumen al
   grabar: en RecForge II elige la fuente "sin procesar" y vuelve a grabar»). Nunca escribe en la USB.
3. **LA CURVA FIJA**: de las grabaciones buenas, la respuesta suavizada (por ejemplo a sexto u octavo de octava; tú decides y lo dices),
   promediada entre lugares, SOLO en la banda que el micrófono de un celular mide bien (decide los límites, por ejemplo de 100 Hz a 10 kHz,
   y fuera de ella la corrección se va a 0 suave), normalizada para que NO cambie el nivel de la voz (la parte media en 0). La corrección:
   sobre todo RECORTA resonancias (hasta unos -8 dB; tú decides), sube POCO (un tope de +2 o +3 dB: propón el número), nada en un hueco
   estrecho del local (un hueco no se arregla subiendo), y suave entre bandas. Va DENTRO de la curva del billar como un término más
   (sustituye a la afinación de 8 bandas A(f) cuando se usa: las dos a la vez, nunca), con el mismo FIR de fase lineal y el mismo tope de
   la curva. Es un ecualizador FIJO: nunca se mueve a media canción.
4. **ENSEÑAR Y DECIDIR DE OÍDO**: en la hoja, un dibujo chico con lo medido (cada lugar y el promedio), lo que la rocola quiere (la curva
   objetivo) y la corrección; «Escuchar con la corrección / sin ella» (con lo que suena, cambio suave, como el «Sin ecualizador» del
   ecualizador del dueño: una herramienta que no se guarda) y **«Quedarme con la corrección»**, que la guarda en `rocola_os.txt` (una clave
   nueva declarada como las demás, con los puntos de la curva y la fecha) y la enciende; y un interruptor «Usar la corrección de las bocinas»
   para quitarla y ponerla. Lo que haga falta para que las canciones ya medidas con la B suenen a su nivel con la curva nueva (mira qué hace
   hoy la rocola cuando cambia la afinación de 8 bandas o la curva del billar y haz lo mismo; dilo).
5. Todo pesado (leer con ffmpeg, la deconvolución) en un hilo de fondo a prioridad baja, sin tocar el hilo del sonido ni la pantalla; si la
   rocola se cierra a media lectura, no queda nada a medias. Queda apuntado en la bitácora (qué grabaciones, qué se midió, la curva
   guardada).
6. Lo que NO: nada de IA; nada que mueva el volumen a media canción; sin el modo billar, nada cambia (la cadena A no se toca); con la
   corrección sin guardar o apagada, la cadena B BIT A BIT como hoy.

## Cómo se prueba
- Una orden `--prueba-bocinas-celular` con cuentas puras: el barrido y su inverso (la deconvolución de un sistema conocido devuelve su
  respuesta a ±0,5 dB), el suavizado, el promedio, los topes, la banda de confianza, la normalización, y la curva que entra en
  `RocolaOsBillar2Curva` (el FIR resultante contra lo pedido, como mide hoy `--prueba-billar2`).
- GRABACIONES FINGIDAS de punta a punta: el barrido de la rocola pasado por un «local» inventado (unas resonancias y huecos conocidos, eco,
  ruido de bar) y por un «micrófono de celular» inventado (sin grave, un poco de agudo de más), guardado como WAV y como M4A con ffmpeg, en
  una carpeta que hace de USB: la curva que sale encuentra lo inventado (en la banda de confianza, a ±1,5 dB); una grabación con ganancia
  automática simulada, otra con quitaruido simulado, otra saturada, otra cortada: cada una avisada con su motivo; tres lugares se promedian.
- La rocola entera fuera de pantalla con `ROCOLA_PULSA` (como `unica/prueba.sh`): abrir la hoja, tocar el barrido (que suene por la B en
  mono: mídelo en lo que sale), leer la USB falsa, ver el dibujo, «Quedarme con la corrección», y una canción que suena con la curva nueva
  (la ficha de la B dice la curva). Capturas a 1024x768 de cada paso.
- Lo de siempre: `--prueba-billar2` entera, `--prueba-cadena-nueva hashcadena` (las 26 huellas IGUALES a la referencia), la batería
  `billar-nuevo` entera y `cadena-nueva` (con el candado; cada MAL comparado con la referencia), `--prueba-unica`, ganchos TODO BIEN, 0
  errores y 10 avisos.

## El informe
Además de lo de la base: los números que elegiste (duración y nivel del barrido, suavizado, banda de confianza, topes) y por qué; la tabla de
lo que la curva recuperó contra lo inventado; cómo detecta cada problema de la grabación; las capturas; y LO QUE NO SE PUEDE SABER SIN EL
BAR (el micrófono del Poco X8 Pro Max de verdad, el local, el SU-1). Documenta en `CADENA_NUEVA_B.md` (un apartado nuevo al final) y en
`REDISENO_AJUSTES/PROPUESTA.md` («Dónde quedó cada cosa»). NO toques `AGENTS.md` ni `PENDIENTE.md`.
