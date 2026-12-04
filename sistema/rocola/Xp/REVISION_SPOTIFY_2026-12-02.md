# Revisión de todo lo de Spotify del 2-12-2026

> **Nota del 4-12-2026 (encargo Q de sistema-49):** «Rocola en casa» (`sistema/casa`), el buzón de la rocola (`rocola-buzon`) y lo que solo existía para ellos (la orden «ajuste» y los avisos `/run/rocola-buscar-ya`, `rocola-reinicia-programa-ya` y `rocola-pide-diagnostico`) se quitaron por decisión del dueño. Lo que los sustituye: guardar la bitácora y el diagnóstico en una memoria USB (Ctrl+F3 -> Equipo), «Buscar ahora» en Ctrl+F3 -> Actualizaciones y la página del teléfono, que pide el diagnóstico completo (`RocolaOsVidaDiagnostico`). Lo que sigue y habla del buzón o de «Rocola en casa» es historia.

Petición del dueño (2-12-2026): «Busca mejoras y solucion de errores y bugs en todo lo relacionado a Spotify». Solo Rocola OS (`rocola-xp` y
los guiones del sistema). Es la cuarta pasada (las anteriores: `REVISION_SPOTIFY_2026-11-23.md`, la del 24-11 y la general del 30-11-2026).

**Cómo se hizo.** Cuatro revisores de solo lectura (R1 el núcleo: tocar; R2 la API web, el catálogo y el buscador; R3 la sustitución
invisible, la pared con el catálogo, las letras y la ventana; R4 el sistema: el vigilante de Soloist, la libpulse falsa, el buzón). Ninguno
halló nada que cobre dos veces, que suene sin pagar ni que pierda una pedida sin más: el crédito se devuelve una sola vez y por un solo
camino. Sí salieron los fallos y mejoras de abajo. La sesión decidió qué se hace y lo repartió entre cuatro programadores (N, C, P y S), cada
uno con sus archivos; cada hallazgo se comprueba en el código antes de arreglarlo, cada arreglo lleva su prueba, y la sesión revisa, prueba
y junta cada entrega. Lo que cambiaría lo que el cliente ve u oye NO se hace: va en la lista del final, para que el dueño elija.

**Estado: LOS CUATRO PAQUETES HECHOS Y JUNTADOS** (S, P, C y N; cada uno con su apartado «HECHO Y JUNTADO» abajo). Lo que cambia lo que el
cliente ve u oye sigue en la lista del final, para el dueño.

## Paquete N: el núcleo (tocar) y la sustitución invisible
- **N1 = R1-01.** Soloist que se reinicia o reconecta en menos de 10 s mata la canción sin intentar seguirla: en `Evalua`, con la pedida en
  `Suena` y `!st.Sesion`, hoy `Termina(p, SinSesion)`; debe ir por `Corta(p, SinSesion, ahora)` (que ya decide cuándo seguir y cuándo
  terminar). Mira bien qué hace `Corta` sin sesión (que el «seguir» espere a que vuelva la sesión y no mande órdenes a un Soloist sin ella) y
  que la regla del crédito no cambie (con 10 s o más sonados se intenta seguir una vez; antes de la mitad y sin poder seguir, se devuelve).
- **N2 = R1-02.** `p.Fase` se escribe sin comparar y un `Acabada` de la fuente puede quedar pisado por el hilo de Spotify (pedida zombi que
  luego pausa a la siguiente): las transiciones del hilo de Spotify (`Mandada→Suena`, `Suena→Mandada` en `Corta`, `Nueva→Mandada`) con
  `Interlocked.CompareExchange` y sin seguir si falla; `Acabada` es terminal. Revisa TODOS los `Volatile.Write(ref p.Fase` y los de la fuente.
- **N3 = R1-03 y R3-01.** La sustitución invisible con Soloist sordo, reiniciándose o sin red: 6 s de silencio por cada canción tuya
  sustituible. (a) `RocolaOsCalidadAbre`, `RocolaOsCalidadRuta` y `Elegible` deben mirar `RocolaOsSpotify.PuedePedir(out _)` (no solo
  `Listo`) y el «sin red» que ya recuerda la API del catálogo (mira cómo lo expone `RocolaOsSpotifyCatalogoApi`; solo LEERLO: ese archivo es
  de otro programador); (b) en el corte de 6 s de `RocolaOsFuenteCalidad.Read`, si la pedida no llegó a `Suena`, avisar a
  `RocolaOsSpotify.NotaNoEmpezo()` (para que el «Soloist sordo» se detecte también en un bar donde solo suenan sustituidas); (c) un freno
  global: 2 sustituciones seguidas que no empezaron en 5 min = 10 min sin sustituir (suena tu MP3 al instante), apuntado una vez en la bitácora.
  Nada de esto cambia lo que se ve; lo que se oye mejora (sin silencios).
- **N4 = R1-04.** Un `play` que Soloist RECHAZA (`command_result` con error) no se usa: la pedida espera 15 s en silencio y encima cuenta
  como «sordo». Si llega un `command_result` con error que es de un `play` reciente (mira en `sistema/SPOTIFY_SOLOIST.md` si la respuesta
  trae el id o el nombre de la orden; si no se puede atar con seguridad al `play` de ESA pedida, usa una ventana corta y explícalo), acabar ya
  esa pedida con un motivo nuevo (crédito devuelto como en `NoEmpezo`, SIN sumar a `NoEmpezoSeguidas`), y apuntar la uri y el mensaje limpio.
  Añade al Soloist falso `SOLOIST_FALSO_RECHAZA=URI`.
- **N5 = R1-05.** En `Remata`, si `RocolaOs.Encarga("spotify-devuelve", …)` devuelve false, el crédito se pierde en silencio: que quede
  pendiente (un contador que descuente el latido de la pantalla o el cierre antes de `SaveState`) y, si de verdad no se pudo, que la bitácora
  diga «NO SE PUDO DEVOLVER». Nunca devolver dos veces.
- **N6 = R1-06.** Poda de los estáticos que viven toda la sesión (`Pistas`, `portadasPedidas`): tope o caducidad de 24 h, sin tocar lo vivo.
- **N7 = R1-07.** Un Soloist que se congela después de contestar una vez no se detecta hasta la segunda pedida fallida. SOLO si el protocolo
  documentado (`sistema/SPOTIFY_SOLOIST.md`) tiene una orden de consulta inofensiva (p. ej. pedir el estado de la sesión): cada 30 s con el
  WebSocket abierto y sin pedida viva, mandarla; sin respuesta en 10 s, contarlo por el camino de «sordo» que ya existe. Si el protocolo no
  la tiene, NO inventes nada: dilo.
- **N8 = R1-08.** Bitácora: contar las repeticiones de un mismo error («×N») y, en `Termina`, apuntar siempre la posición, la duración y el
  estado de Soloist (como ya hace `Corta`).
- **N9 = R3-06.** Una pareja que ya no suena en Spotify gasta 6 s de silencio dos veces EN CADA ARRANQUE (`Fallos` es solo de memoria): un
  contador que se guarde con la pareja (`rocola_spotify_pares.txt`; cuida el formato: que un programa de antes lea el archivo nuevo sin
  romperse y al revés) y, con 3 sesiones con fallo, no sustituirla y volver a preguntar por su pareja pasados 30 días.
- **N10 = R3-13.** `ArtistaPrincipal` corta en «&» y «,»: «Simon & Garfunkel» busca `artist:"Simon"` y queda «sin pareja» 30 días. Probar el
  nombre completo como segunda consulta SOLO cuando el nombre lleva «&» o «,» y la primera no dio pareja (una petición más solo en esos casos).
- **N11 = R3-14.** La regla 2 de `Elige` mira las marcas de versión (en vivo, unplugged, remix…) solo en el título: mirarlas también en el
  nombre del DISCO del candidato (`MarcasDe(c.Disco)`): más estricta = menos sustituciones equivocadas.
- **N12 = R3-16.** Cada reproducción con `Verif == 0` lanza un hilo que decodifica el MP3 entero, para siempre si la medida falla: un tope de
  intentos guardado en la pareja.
- **N13 = R3-17 y dudas D-2/D-3 de R3.** Comentarios y documentos atrasados (`g62`, `RocolaOsCalidadGanancia`, lo que `FASE11_sustitucion.md`
  dice y ya no es); las columnas muertas de la bitácora «sin medir». Y comprueba D-2: `sombraDe[uri]` guarda UNA ruta por uri: dos MP3 tuyos
  con la misma pareja a la vez ¿pueden leer el uno lo del otro? Si es real, arréglalo; si no, dilo.

**HECHO Y JUNTADO el 2-12-2026 (`FASE11_spotify-xp.md` y `FASE11_sustitucion.md`, «Revisión del 2-12-2026»):** los trece, tal como se
describen; ninguno resultó falso. Lo que hay que saber:
- **N4** el resultado de `play` de Soloist no trae la uri ni un id: se ata al `play` por orden y por tiempo (5 s) y solo se actúa si hay UNO
  en camino. Motivo nuevo «Soloist rechazó el play»: crédito devuelto al momento, sin contar como «sordo».
- **N7** el protocolo sí tiene una orden inofensiva (`get_auth_state`): cada 30 s sin pedida viva; sin respuesta en 10 s, «congelado».
- **N13 / D-2:** `sombraDe` solo se escribe (nadie lo lee): dos MP3 con la misma pareja no se leen entre sí; no era real.
- **TRES SEGUROS QUE PUSO LA SESIÓN AL JUNTAR**, porque nada de esto se ha probado con el Soloist de verdad y equivocarse dejaría la rocola
  sin Spotify o devolviendo créditos de más:
  1. *La pregunta de vida solo vale si Soloist ya la contestó* en esa conexión (al conectar manda `auth_state` por su cuenta, y eso no prueba
     que conteste a la orden). Si nunca la contestó: se apunta, no se bloquea nada y a las 3 ya no se pregunta. Y el reinicio al vigilante solo
     se pide si tampoco contesta una segunda pregunta.
  2. *El rechazo se comprueba solo*: un campo `error` vacío no es un error; y si después de un «rechazo» Soloist toca esa misma canción, se
     apunta un «OJO» y en el resto de la sesión un error al `play` ya no acaba ninguna pedida (se devuelve UNA de más, no todas).
  3. *La red lenta no es un Soloist sordo*: si a los 6 s de una sustitución Soloist ya tiene puesta esa canción y la está cargando, vuelve tu
     MP3 igual, pero no cuenta para «sordo» (no se reinicia a Soloist) ni contra la pareja (no deja de sustituirse a las 3 sesiones).
  Escenas nuevas `congelado` c, `errortoca` (spotify-xp) y `redlenta` (sustitucion); el Soloist falso aprendió `SOLOIST_FALSO_SIN_GET_AUTH`,
  `SOLOIST_FALSO_ERROR_Y_TOCA` y `SOLOIST_FALSO_SOLO_CARGA`.
- **Sin verificar (D-3):** dónde guarda la cadena nueva la medida en vivo de una «sombra»; se verá al sonar una de verdad.

## Paquete C: la API web, el catálogo en memoria y el buscador
- **C1 = R2-01.** En una pared del buscador, cada disco que se queda elegido 600 ms pide `/albums/{id}` (gancho g52,
  `RocolaOsSpotifyCatalogoElegido`) sin espacio mínimo ni tope: recorrer la pared son unas 60 peticiones por minuto. Ponle el mismo freno que
  ya tiene el buscador (3 s entre una y otra y un tope por pared abierta) o un presupuesto con `PeticionesUltimaHora()`. Abrir el disco de
  verdad (PONER) sigue pidiéndolo al momento.
- **C2 = R2-02.** Una respuesta tardía de Spotify pisa lo que se ve: (a) se escribe, se sube a un atajo y la respuesta pisa la lista del
  atajo; (b) se cierra y reabre el buscador y salen resultados fantasma; (c) con el buscador cerrado se quedan en `true` las banderas de las
  casillas reservadas y un atajo posterior dice «N resultados · y Spotify…». Ignorar la respuesta si `Escrito` está vacío o hay un atajo
  puesto, y bajar las banderas en el latido cuando `!searchOpen`.
- **C3 = R2-03.** El cuerpo de una portada se lee sin tiempo límite (`ResponseHeadersRead`): un corte a medio cuerpo cuelga uno de los 6 hilos
  para siempre. Un `CancellationTokenSource` de 15 s que suelte el flujo, contado como fallo para reintentar.
- **C4 = R2-04.** Solo hay espera para «sin red» y 429. (a) Tras 2 respuestas 5xx seguidas o un 403 de `/v1`, un freno corto con espera
  creciente (y no mandar dos veces cada búsqueda); (b) con la llave ya rechazada NO se enseñan las casillas «BUSCANDO EN SPOTIFY» (hoy
  parpadean 400 ms en cada búsqueda); (c) que `rechazada*` caduque a los 10 min (un 400/401 pasajero del servidor de llaves no puede dejar
  Spotify muerto hasta reiniciar).
- **C5 = R2-05.** `Frenada`: un `Retry-After` enorme calla la API hasta 24 días en memoria: topar a 24 h como ya hace `LeeFrena`.
- **C6 = R2-06.** Un disco de más de 50 canciones con la 2.ª página caída queda en memoria como completo toda la sesión: no guardarlo como
  completo (o marcarlo incompleto y volver a pedir la página que falta al abrirlo).
- **C7 = R2-07.** Al cerrar el buscador la búsqueda pendiente no se cancela y sale igual (gasta cuota): cancelarla.
- **C8 = R2-08 (a) y (c).** (a) Un `try/catch` en `RocolaOsSpLlego2` para que una excepción no deje las casillas reservadas puestas;
  (c) leer el plazo guardado del 429 (`LeeFrena`) ANTES de la primera búsqueda, para no enseñar casillas que no se van a llenar.
- **C9 = R2-09.** Los diccionarios de `Form1` sin tope (`rocolaOsSpDiscos`, `rocolaOsSpCanciones`, `rocolaOsSpDeDisco`, `rocolaOsSpDeArtista`,
  `PorRuta`, `rocolaOsSpPortadaDe`, `rocolaOsSpPrevistos`) y `callados` en la API: un recorte por antigüedad (cada hora, sin tocar lo que
  está a la vista, en la cola o sonando) y un tope.
- **C10 = R2-10.** La caché de Spotify es TEMPORAL (regla del dueño, por los términos de Spotify): (a) lo leído del disco NO renueva su vida
  (hoy una búsqueda de 6,9 días vive hasta 14): usar la fecha con la que se guardó; (b) `VencidoVecesMax` de 7 a 2 (hoy lo vencido se sirve
  sin red hasta 49 y 210 días; sin red Spotify tampoco puede tocar).
- **C11 = R2-11.** Con más de 20 000 nombres, cada `Aprende` copia y ordena el diccionario entero (y el arranque lo llama hasta 1 500 veces):
  podar solo al pasar del tope + 2 000 y juntar lo del arranque en una sola pasada.
- **C12 = R2-12.** LA REGLA DEL DUEÑO es «nada de preguntar a Spotify en cada tecla». En la rocola se escribe con las flechas (casi 1 s por
  letra): con la espera fija de 400 ms sale una petición POR LETRA desde la tercera. Espera adaptativa: si las dos últimas teclas distan más
  de ~500 ms (alguien escribiendo despacio), esperar ~1 200 ms desde la última antes de preguntar; si se escribe deprisa, los 400 ms de hoy.
  Lo local no cambia (sale al instante). Que la bitácora o el estado digan cuántas peticiones se ahorran.
- **C13 = R2-13.** Los errores de escritura de la memoria, con `ApuntaCallado` (hoy un renglón por búsqueda); `Limpia()` no antes de la
  primera petición (enumera hasta 6 000 archivos); y con el reloj del equipo mal al arrancar (año anterior a 2026) NO borrar la caché.
- **C14 = R2-14.** Un tope (unas 8) a las fusiones de pedidos iguales en `Encola`.

**HECHO Y JUNTADO el 2-12-2026 (`FASE11_catalogo.md` §13 y `REDISENO_BUSCADOR/PROPUESTA.md`):** los catorce. Lo que hay que saber:
- **C12, decisión de la sesión (el dueño puede cambiarla):** si las dos últimas teclas distan más de 500 ms (alguien escribiendo con las
  flechas), a Spotify se le pregunta a los 1 200 ms de la última; tecleando deprisa, a los 400 ms de siempre. Lo del disco sale al instante
  en los dos casos. El estado cuenta las preguntas ahorradas (`busquedas_ahorradas_teclas`).
- **C4:** el freno por fallos (2 respuestas 5xx seguidas o un 403 de la app) es el mismo de «sin red»: de 15 s a 5 min, con una sonda por
  plazo; la llave rechazada caduca a los 10 min y mientras tanto no se enseñan las casillas «BUSCANDO EN SPOTIFY».
- **C9, corregido por la sesión al juntar:** la poda de la memoria (al cerrarse el buscador, solo si pasa de 1 500 discos u 8 000 canciones)
  no guardaba las canciones de los discos del catálogo abiertos desde la pared ni las del disco dorado; podadas, pedir una ya no hacía nada.
  Ahora las canciones de todo disco que sigue conocido se quedan, y pedir una canción sin registro da el aviso de XP y queda apuntado.
- **C10:** la memoria de Spotify es temporal de verdad: lo leído del disco ya no estrena vida y lo vencido solo se sirve hasta 2 veces su
  caducidad (búsquedas 14 días, discos 60), no 7.
- Probados por fin los fallos de Spotify con el motor nuevo (401, 503 y 429: escena `fallos2`).
- **No hecho (lista del dueño):** quitar solas las casillas a los 4-5 s, «Cargando…» en la ficha, el aviso de la llave rechazada.
- **La poda de la memoria** no tiene escena propia; comprobada por la sesión corriendo las escenas `pared dorado unida siempre espera` de
  `catalogo` con los topes bajados (`ROCOLA_SPOTIFY_TOPE_MEMORIA=4`): la poda corrió dos veces (soltó 42 discos y 5 canciones) y las 60
  comprobaciones siguieron bien, sin ninguna canción «sin registro».

## Paquete P: la pared con el catálogo, las letras y la ventana
- **P1 = R3-02.** La letra de una canción de Spotify casi nunca se encuentra (`RocolaOsLetraLatido`, `DeLrclib`): (a) la duración que se
  manda a LRCLIB sale de `reader.TotalTime`, que en Spotify incluye la espera de Soloist (LRCLIB solo admite ±2 s): usar la duración del
  catálogo de Spotify de esa canción (y, si es una tuya sustituida, la de la pareja); (b) con disco y duración, un 404 NO cae a
  `/api/search` y la canción queda «sin letra» toda la sesión: buscar siempre con `/api/search` tras un 404; (c) `Track.Artist` es «A, B, C»
  y el título trae « - Remastered 2011»: solo el primer artista y el título sin esos sufijos (hay funciones parecidas en
  `RocolaOs.SpotifyRepetida.cs` y `RocolaOs.CalidadReglas.cs`: úsalas sin modificarlas). Son peticiones a LRCLIB, no a Spotify; respeta su
  freno de 2 min ante 429/5xx. Esto mejora lo que se ve (sale la letra que hoy no sale): es el arreglo de un fallo, está aprobado.
- **P2 = R3-04.** Un catálogo (o una parte del paquete de portadas) que la comprobación rechaza se vuelve a bajar CADA HORA para siempre
  (10 MB/h y 150 MB/h): recordar el sha rechazado y no reintentarlo hasta que cambie el `.txt` de la publicación o pasen 24 h.
- **P3 = R3-05.** `Mira` escribe el `.gz` y el `.txt` del catálogo ANTES de darlo por bueno (con el disco lleno o de solo lectura se tira el
  catálogo válido que ya se tenía), el par no es atómico (un apagón entre los dos deja la pared sin catálogo si no hay internet) y los
  temporales `.t.<hilo>` de esa carpeta no se limpian. Publicar primero en memoria, aceptar al arrancar un `.gz` que descomprime e indexa
  aunque falte su `.txt`, escribir de forma atómica y limpiar los temporales.
- **P4 = R3-07.** La pared se rearma sola (cada 30 s o más) mientras llegan portadas del relleno AUNQUE ALGUIEN ESTÉ ELIGIENDO: entran
  discos en medio y la página se mueve bajo el cliente. Si lo único que cambió son portadas nuevas a la mano, esperar a que nadie esté
  eligiendo (`RocolaOsCieloEligiendo()` o lo que ya use el programa para saberlo).
- **P5 = R3-08.** La ventana (Ctrl+F3 → Spotify, `UnicaSpEstado1`) dice «Lista.» con luz verde aunque Spotify no pueda tocar (Soloist sordo o
  reiniciándose, la API frenada por 429, sin la llave de la app, sin red): que diga la verdad con `RocolaOsSpotify.PuedePedir(out motivo)` y
  un renglón corto de la API. Español sencillo; que quepa (`--prueba-unica` comprueba que nada se sale ni se corta).
- **P6 = R3-10 (lo que no se ve).** Un disco del catálogo que Spotify no tiene: se «olvida» solo durante la sesión y cada día vuelve a gastar
  1 o 2 peticiones (y la paciencia del cliente): recordarlo 30 días en un archivo chico de los datos (solo la clave del disco y la fecha).
  Y que el aviso diga la verdad (hoy «Espera un momento y vuelve a intentarlo» aunque Spotify ya contestó que no lo tiene): un texto corto
  del mismo tamaño, p. ej. «Ese disco no está en Spotify». La casilla sigue desapareciendo como hoy (dejarla con un velo es una propuesta
  para el dueño: NO la hagas).
- **P7 = R3-11.** El texto fijo «Búsquedas 12 h, discos 30 días, artistas 3 días» de la ventana ya no es verdad (el buscador nuevo guarda 7
  días): armarlo con los valores de verdad (`CaducaHoras` o lo que corresponda; solo leerlos).
- **P8 = R3-12.** `TituloSinPista` se aplica también a títulos de Spotify y corta «1-800-273-8255»: no aplicarlo a rutas `spotify:`.
- **P9 = R3-15.** `rocola_letras_mp3.txt`: tras un apagón a media escritura la última línea queda cortada y se da por buena: descartarla si
  el archivo no acaba en salto de línea.

**HECHO Y JUNTADO el 2-12-2026 (`FASE11_letras.md`, `FASE11_pared-generos.md`, `REDISENO_AJUSTES/PROPUESTA.md`):** los nueve. Lo que hay
que saber:
- **P1:** la letra de una de Spotify se pide a LRCLIB con la duración del catálogo (no la del lector, que lleva el silencio del arranque), el
  primer artista y el título sin la cola de edición ni los invitados; tras cualquier 404, siempre la búsqueda. Al juntar (la sesión): las
  colas de edición cuentan por palabras enteras («(Meditación)» llevaba «edit» y se quitaba).
- **P5:** la ventana (Ctrl+F3 → Spotify) solo dice «Lista.» si de verdad puede tocar; si no, el motivo en español sencillo (también el
  nuevo «congelado») y, cuando la consulta de discos va mal, un renglón ámbar.
- **P6:** un disco del catálogo que Spotify no tiene se recuerda 30 días (`rocola_pared_sin_spotify.txt`: solo la clave y la fecha) y el
  aviso dice «Ese disco no está en Spotify».
- **P4:** la pared no se rearma por portadas nuevas mientras alguien elige.
- **Sin probar:** nada con LRCLIB ni Spotify de verdad.

## Paquete S: el sistema (el vigilante de Soloist, el buzón, Rocola en casa)
- **S1 = R4-01 (el más importante).** La guarda del «estreno» de una build nueva de Soloist (3 arranques sin WebSocket en 10 min → vuelve a
  la anterior) vive solo en `/run` (se borra al apagar): si la build nueva se bajó y quedó pendiente, y la rocola se apaga antes de
  estrenarla, al prender se usa sin guarda; si no abre su WebSocket, Spotify queda muerto para siempre. La marca del estreno, EN DISCO junto
  a la tar (creada donde hoy se crea `recien`), con los fallos contados también entre arranques; se borra al portarse bien o al volver a la
  anterior.
- **S2 = R4-02.** `version_de` no reconoce la fecha como la da Soloist («soloist 1.3.10.86 build 20261119 …»: 8 dígitos pegados): añadir ese
  formato (→ AAAA-MM-DD, `fuente=version`), sin quitar los que ya hay.
- **S3 = R4-03.** La bajada de la build nueva BLOQUEA el bucle de vigilancia hasta 45 min (si Soloist se cae no se reinicia, no se atiende el
  archivo `reinicia` ni el cambio de llave, y el estado dice `fase=bajando` con Soloist vivo, con lo que `rocola-xp` tampoco pide el
  reinicio): con Soloist en marcha, bajar en segundo plano (o con un tiempo máximo corto por intento) y SIN escribir `fase=bajando`; el
  bucle sigue vigilando.
- **S4 = R4-04.** El candado del vigilante (fd 9) lo heredan `curl` y `sleep`: si el vigilante muere con una bajada en curso, el `curl`
  huérfano sujeta el candado y el vigilante nuevo espera sin Soloist. En `corta`, cerrar los descriptores heredados (`9>&- 8>&-`).
- **S5 = R4-05 y R4-06.** El cambio de build es `mv actual anterior` y después `mv nueva actual`: un apagón entre los dos (o un `mv` que
  falla) deja solo la anterior y `tar_actual` dice «no hay programa»: que `tar_actual` caiga a `soloist.anterior.tar.gz` si no hay otra (con
  su comprobación de caducidad) y que `baja_ya` compruebe el `mv` (si falla, devolver la anterior a su sitio y llamar a `falla`, no apuntar
  «bajado»).
- **S6 = R4-07 (1 y 2).** Una build futura de Soloist puede pedir una función de PulseAudio que la libpulse falsa de la rocola no tiene, y
  quedar «sorda» abriendo bien su WebSocket. Dejar la lista de funciones que la rocola sí da en un archivo del sistema (una copia de
  `package/rocola-pulso/funciones.txt` en `rootfs_overlay/usr/share/rocola/pulso-funciones.txt`, con una prueba que falle si las dos listas
  dejan de ser iguales) y, al sacar una build nueva, comparar las cadenas `pa_[a-z_0-9]*` de su binario (`grep -a -o`) con esa lista: si
  falta alguna, apuntarlo en la bitácora y en `error=` del estado (el buzón lo manda) y tratarlo como fallo de estreno (volver a la anterior
  si no está caducada). Cuida los falsos positivos (cadenas que empiezan por `pa_` y no son funciones): compara solo contra lo que la build
  ACTUAL (la que funciona) ya usaba: lo NUEVO que pide la build nueva y que la lista no tiene.
- **S7 = R4-09.** `registra` solo quita de la bitácora de Soloist las líneas con la llave: descartar también las que lleven
  `token|bearer|authorization|password|secret|cookie` (sin distinguir mayúsculas), porque esa bitácora puede subirse al buzón.
- **S8 = R4-10.** La bajada de Soloist (un binario que luego corre como root): `curl` con `--proto '=https' --proto-redir '=https'` y un
  tamaño máximo (`--max-filesize`). Comprueba que el `curl` del sistema acepta esas opciones (son de curl normal, no de BusyBox).
- **S9 = R4-11.** Dos importadores de la llave de Soloist con reglas distintas: el buzón, cada 15 min, la cambia si la USB conectada trae
  otra (quien cambia la llave con `spotify llave` y deja puesta la USB vieja la ve volver a la vieja), y un cambio de llave reinicia a Soloist
  AL MOMENTO aunque esté sonando una canción pagada. Que el buzón no toque las llaves de Spotify (el vigilante ya las trae, solo si faltan) y
  que el reinicio por cambio de llave espere el hueco sin Spotify sonando (`hueco_spotify`).
- **S10 = R4-12.** «client expires in 3 weeks» o «2 months» da `DIAS=0` («caduca hoy»): semanas × 7, meses × 30; una unidad desconocida,
  ignorar el aviso en vez de escribir 0.
- **S11 = R4-13.** Lo que dicen el buzón y Rocola en casa: `sp_modo` vacío cuando `spotify=` no está en `rocola_os.txt` (de fábrica es
  encendido: mandar «1 (de fabrica)»); si el vigilante murió, mandar `fase=muerto` (mirar `/proc/<pid>`), no el `estado` viejo; en
  `casa/Resumen.cs`, los veredictos de Spotify que faltan («Soloist caduca en N días», «CADUCADO», «sin llave», «sin programa», «sin
  cuenta») y en el tablero el mismo umbral que el vigilante (21 días). (`casa/` tiene su propia compilación, que NO se lanza: solo deja el
  código listo y compila en local si puedes: `dotnet build sistema/casa/RocolaCasa.csproj`.)
- **S12 = R4-15.** `spotify nombre 'Rocola\nX'` mete un salto de línea de verdad en `rocola_os.txt` (`awk -v` interpreta los escapes): pasar
  el valor por `ENVIRON` (o rechazar la barra invertida).
- **S13 = R4-16.** `rocola-buzon` pone la llave de GitHub en la línea de órdenes de `curl` (visible con `ps`): usar `-H @archivo` como ya
  hace con otro encabezado; y `rocola_buzon.txt` escrito con `umask 077` y cambio de nombre atómico (hoy hay una ventana antes del `chmod`).
- **S14 = R4-08 (solo el comentario).** La cabecera de `rocola-soloist` dice que `/proc/PID/cmdline` «solo lo ve root»: no es verdad (es
  legible; hoy no importa porque solo corren procesos de root). Corrige el comentario; NO montes `/proc` con `hidepid` (no está probado).

**HECHO Y JUNTADO el 2-12-2026 (commits 6046d7fe a 8157e306; `sistema/SPOTIFY_SOLOIST.md`, «Revisión del 2-12-2026»):** los catorce, tal como
se describen arriba; ninguno resultó falso. Además de lo pedido:
- **S6, parte 2:** si `rocola-xp` pide reiniciar a Soloist porque «pedidas seguidas no empezaron a sonar» a menos de 24 h de haber puesto una
  build nueva, y hay una anterior sin caducar, el vigilante VUELVE A LA ANTERIOR (`soloist.desde` guarda la hora del cambio).
- **Una carrera que ya estaba:** al arrancar, el vigilante leía la tubería de la bitácora cuando el proceso recién lanzado aún tenía la
  entrada del propio vigilante, y al cerrar «lo que siguiera escribiendo en esa tubería» podía cerrar sus propios procesos (también la
  bajada en segundo plano). Ahora espera hasta 1 s a que la tubería sea la del proceso de la bitácora.
- `rocola_genius.txt` se escribe igual que la del buzón (con permisos desde el primer byte y cambio de nombre de una pieza).
- **A sabiendas:** con solo la build anterior disponible el vigilante arranca con ella hasta que caduque; el aviso `error=` de las
  funciones de libpulse o de «sordo» dura hasta sacar otra build o reiniciar el vigilante; una cadena nueva `pa_…` que no sea una función
  haría volver a la anterior cada 24 h hasta que caduque (queda dicho en `error=`, que el buzón sube).
- **Pruebas** (`sistema/rocola/Pruebas/Soloist/prueba.sh`, con el BusyBox de esta máquina, que NO es el del sistema; repetida por la sesión con
  todo juntado): 155 bien y 9 mal. Los 13 casos nuevos pasan todos (con los guiones de antes dan 36 mal: sí distinguen). Los 9 mal son de
  casos viejos (`caidas`, `dos`, `lento`, `sindisco`, `entorno`, `lanzador`) y fallan IGUAL con los guiones de antes: con este BusyBox el
  Soloist de mentira deja un proceso hijo y se cuenta dos veces, y no llega a «caerse». **Falta correr esta batería con el BusyBox del
  sistema** (la compilación del sistema o QEMU). «Rocola en casa» compila (su compilación de GitHub no se lanzó).
- **Sin probar:** nada con el Soloist ni el Spotify de verdad, ni con el `curl` del sistema (`--proto`, `--max-filesize`, `-H @archivo`), ni
  en el A4.

## Al correr las baterías con todo junto (2-12-2026, por la tarde)

Con la máquina libre y el programa final. Lo que salió, mirado fallo por fallo:

- **Un arreglo más en el programa: el freno con la red lenta** (`RocolaOs.CalidadFuente.cs`; `FASE11_sustitucion.md`, «Al correr las baterías»): si
  Soloist tiene la canción puesta y «cargando» pero no llega a sonar, el corte de 6 s no contaba para el freno de las sustituciones y cada canción
  sustituible esperaba sus 6 s de silencio. Ahora, tras 2 seguidas así, tus MP3 suenan al instante 10 minutos.
- **La medida de la sustituida, comprobada** (escena nueva `medida` de `sustitucion`): la primera vez con la medida de tu MP3; al sonar entera se
  guarda la suya por su id; la segunda, con su medida.
- **Las escenas viejas de `spotify-xp`, al día** (fallaban desde que se rehicieron los datos de partida, el 23-11-2026, y desde que la salida nueva es la
  única, el 28-11-2026; ninguna por el programa): `saltos.py` y la medida del chasquido de `arranque` leían lo sonado como 16 bits (va en S32_LE: una
  fallaba siempre y la otra daba «bien» sin ver nada); `adelantoxp`, `adelantoreloj`, `adelantosilencio` y `mezcla` pedían con los botones una canción de
  XP de 3,24 s que ya no existe (`datoscorta` pone delante un disco con dos cortas); `repetida` y `repetidad` (la regla de no repetir una de Spotify y tu
  MP3 de la misma grabación) apuntaban a una carpeta, una duración y un sitio en la pared que cambiaron; `noche` usaba un molde de carpetas de dos niveles
  (la mitad «xp» salía vacía) y pedía una de Spotify de 75 s con un id de 50 (su final caía dentro del tramo medido y parecía un «escalón»: la bajada de
  las 22 h es suave y va a −0,054 dB por minuto, como debe); `diag` contaba dos veces el aviso de «una vez por sesión» por el resumen que N8 escribe al
  cerrar. Con ellas: `dos frecuencia adelantoxp adelantoreloj mezcla noche repetida repetidad arranque diag fabrica`, 165 comprobaciones bien.
- **La tarjeta de sonido de las pruebas se tragaba un corte** (no es de Spotify, pero de ahí salían muchos «0.00 s» de estas baterías con la máquina
  cargada): `CADENA_NUEVA_salida.md`, «Retoque del 2-12-2026: la tarjeta atascada».
- **Números** (JIT, 4 núcleos): `spotify-xp` entera, antes de poner al día las escenas, 328 bien y 44 mal (las 44, de las escenas de arriba);
  `sustitucion` entera 167 y 13 (10 de escenas viejas y 3 del freno). Las dos enteras con todo ya corregido: `PENDIENTE.md` §3.

## Lo que NO se hace sin que el dueño lo elija (cambia lo que se ve o se oye)
1. **El asistente todavía ofrece «La letra ♫ de Spotify»**, que ya no existe (R3-09): quitar esa opción de su menú (de 3 a 2).
2. **Un disco del catálogo que Spotify no tiene** (R3-10): hoy la casilla desaparece tras el aviso; dejarla con un velo «No disponible».
3. **Las casillas «BUSCANDO EN SPOTIFY»** pueden quedarse de 12 a 19 s con mala red (R2-08b): quitarlas solas a los 4-5 s.
4. **«Cargando…» en vez de «0 canciones»** en la ficha mientras llegan las canciones de un disco de la pared (R2, C-2).
5. **Un aviso en Ctrl+F3 → Spotify** cuando la llave de la app está rechazada o Soloist va a caducar sin poder bajar otro (R2 C-4, R4).
6. **La primera vez que suena una canción tuya sustituida** se nivela con la medida de tu MP3 y puede sonar de 3 a 6 dB distinta (R3-03):
   nivelarla esa vez con la mediana de las de Spotify. Cambia lo que se oye; hay que oírlo con el Soloist de verdad.
7. **No «activar» Soloist si nadie ha pedido nada** (R1-11): hoy la rocola se pone como aparato activo de la cuenta al conectar, y eso puede
   quitarle la música al dueño si la está oyendo en su teléfono. Depende de cómo se porte el Soloist de verdad.
8. **El último cuarto de segundo de una canción de Spotify** puede cortarse (R1-12): esperar a que Soloist acabe de escribirlo.

## Lo que queda aparte
- **El paquete viejo `rocola-spotify` (librespot)** sigue en el sistema (`BR2_PACKAGE_ROCOLA_SPOTIFY=y`) y nada lo usa desde que la música
  la toca Soloist (R4-14): quitarlo ahorra tiempo de compilación y sitio, pero obliga a la compilación COMPLETA. Lo decide el dueño.
- Montar `/proc` con `hidepid` (R4-08): sin probar; hoy solo corren procesos de root.
