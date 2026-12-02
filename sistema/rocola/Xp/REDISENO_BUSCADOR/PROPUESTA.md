# El buscador nuevo: propuesta (1-12-2026)

**Estado: PRESENTADA AL DUEÑO, ESPERA SU APROBACIÓN. Nada programado.** Solo Rocola OS (rocola-xp); `Rocola/` no se toca.

Peticiones del dueño (1-12-2026): «Quiero hacer un rediseño del motor de busquéda, desde la inclusión de Spotify, las busquedas y resultados se
sienten torpes, tienes que ser demasiado específico para encontrar lo que buscas, tenemos que mejorar el algoritmo, y todo lo relacionado al
buscador, también agregar cosas como correcion y autocompletado aprovechando el espacio de abajo del teclado» y «la forma en la que se muestra
la musica en los discos en una pared de discos virtual, haciendo que aparezca en la primera casilla un disco que pone las top canciones del
artista segun Spotify, este disco brillara en dorado».

- Maqueta que se toca (artefacto 2JMoAgUpqD2xhmx6HDPYoi): `maqueta-buscador.html` (se arma con `maqueta-fuentes/`: `datos.js` la música de
  ejemplo, `motor.js` el algoritmo propuesto y el de hoy, `maqueta.src.html` la página; `prueba.js` los compara por consola con node).
- Cómo busca hoy, con archivo y línea: `INVENTARIO.md` (revisor de solo lectura; 622 renglones).

## Por qué se siente torpe hoy (del inventario)

1. Con el buscador de portadas, desde la 3.ª letra y mientras Spotify contesta (hasta 2 s), la lista LOCAL se esconde y sale «BUSCANDO /
   Cargando…» (`RocolaOs.SpotifyCatalogo.cs:195-220`). Se hizo a petición (23-11-2026) para que lo de Spotify no moviera lo ya dibujado; el
   precio es no ver nada casi en cada tecla.
2. A Spotify se le pregunta a los 220 ms (posado) + 650 ms (espera) de la última tecla, con lo escrito tal cual (`q=` sin filtros,
   `type=track,album,artist&limit=10&market=MX`), una petición por consulta, sin reuso por prefijo.
3. El orden local es por «puntos» de subcadena; el empate lo gana la clave más corta. No intervienen lo más pedido ni la fama
   (`Form1.Biblioteca.cs:2714-2751`, `:2863-2868`).
4. Faltas: UNA errata en UNA palabra de 4 letras o más, y solo si no hubo ningún acierto literal (`MotorBusqueda.cs:85-150`). Sin fonética,
   sin palabras vacías, sin apodos, sin pegadas/separadas. El disco y el género no cuentan.
5. Lo de Spotify entra siempre detrás de las primeras 8 locales (a 1920×1080 se ven 8: queda bajo el pliegue).
6. Un artista de Spotify solo sale si su nombre CONTIENE lo escrito; el tuyo se reconoce por igualdad exacta.
7. El buscador flexible del programa retirado (`sistema/rocola/Motor/BuscadorFlexible.cs`, decisión del 7-11-2026) no pasó a rocola-xp.

## Lo que se propone

### Por dentro (el motor)
- **B1 faltas**: 1 en palabras de 4 a 6 letras, 2 en las de 7 o más (insertar, omitir, cambiar, voltear), en todas las palabras y aunque
  haya aciertos literales (puntúan menos).
- **B2 como suena**: clave fonética del español (b/v, s/c/z, ll/y, h, k/qu, g/j, n ante b/p, dobles) y clave «inglés como se oye»
  (ea/ee→i, oo/ou→u, th→t, ck→k…) para los nombres en inglés.
- **B3 a medias, en cualquier orden y pegado**: la última palabra vale como principio; palabras vacías (el, la, de, los, the…) no cuentan en
  contra; con 3 palabras o más basta con 2 de cada 3 (con rebaja); «losbukis» = «los bukis».
- **B4 apodos**: tabla de fábrica («chente», «juanga», «luismi», «el buki»…) más `rocola_apodos.txt` del dueño (Ctrl+F3 → Archivos).
- **B5 un solo orden** para lo local y lo de Spotify: relevancia (0 a 1) × 1000 + fama/pedidos (hasta 150) + «es tuyo» (25) + artista (40).
  Lo de Spotify pasa por la misma cuenta (su puesto en la respuesta de Spotify hace de «fama», porque Spotify ya no da popularidad).
- **B6 artista**: si lo escrito es un artista, primero él y enseguida sus canciones más conocidas.
- **B7 Spotify antes y corregido**: a los 400 ms de la última tecla (hoy 870), con el texto ya completado y corregido por el diccionario
  cuando hay confianza (si no, lo escrito); sigue siendo UNA petición por consulta. La memoria de respuestas, 7 días (hoy 12 h).
- **B8 diccionario sin internet** para sugerir y corregir: la biblioteca local, el catálogo abierto (44 014 artistas, 182 418 discos; hoy no
  se usa en el buscador) y lo que Spotify contestó en los últimos días.
- **B9 (opcional, segunda vuelta)**: que el catálogo abierto traiga las canciones más escuchadas de cada artista (ListenBrainz, datos
  abiertos): corrige y completa títulos de canciones que no están en el disco sin haberlas buscado antes. Pide volver a armar el catálogo.

### A la vista (regla de la maqueta: el dueño aprueba antes)
- **V1** lo local y lo conocido salen al instante; lo de Spotify que aún no se sabe llega a casillas reservadas («Buscando en Spotify», hasta
  4, detrás de los aciertos fuertes y delante de los flojos), sin mover lo ya dibujado. Lo que está en memoria sale de golpe en un solo orden.
  Sustituye a la tarjeta «BUSCANDO / Cargando…» que tapa todo.
- **V2** sugerencias debajo del teclado (hasta 5; ABAJO desde ESPACIO/BORRAR entra; VERDE escribe la elegida).
- **V3** «¿Quisiste decir…?»: la primera sugerencia en ámbar y los resultados ya corregidos, con «Resultados de «X» (escribiste «y»)».
- **V4** antes de escribir: «Lo más pedido de la semana» (5 canciones) en ese hueco.
- **V5 el disco dorado**: primera casilla de la pared de un artista del buscador, siempre (también en la pared unida), «Lo mejor de ARTISTA»,
  numerado, con halo dorado y un destello cada pocos segundos; tres dibujos a elegir (A disco de oro, B marco dorado, C mosaico dorado).
  Las canciones que están en el disco de la rocola suenan desde el disco.
- **V6** se quitan «Canciones de ARTISTA» y el atajo «LAS MEJORES CANCIONES DE…» (misma petición y misma lista que el disco dorado).

## Límites comprobados (documentación y reglas de Spotify, leídas el 1-12-2026)
- `GET /artists/{id}/top-tracks` RETIRADO en febrero de 2026; `popularity` y `followers` retirados; `/search` da 10 como mucho (por omisión 5);
  `external_ids` sigue. Siguen: `/search`, `/artists/{id}`, `/artists/{id}/albums`, `/albums/{id}`, `/albums/{id}/tracks`, `/tracks/{id}`.
  → «Las más conocidas según Spotify» = el orden de `search q=artist:"X" type=track` (relevancia; suele poner primero las conocidas, sin
  garantía), filtrado por id de artista y sin ediciones repetidas: lo que ya hacen «Canciones de» y «Mejores». 20 canciones = 2 peticiones.
- Developer Terms: no se pueden armar bases de datos ni compilaciones del contenido de Spotify, ni guardarlo sin fecha; solo caché temporal
  de metadatos y portadas. → Nada de «aprenderse Spotify» de fondo; por eso B9 usa datos abiertos.
- Developer Policy: Spotify es para uso personal, no para ponerlo al público en un negocio (el dueño ya lo tenía decidido: 6-11-2026).

## Lo que el dueño tiene que decir
D1 sugerencias, corrección y casillas de espera como la maqueta · D2 disco dorado A, B o C (recomendado A) · D3 cuántas canciones (20) ·
D4 quitar «Canciones de» y «LAS MEJORES…» (sí) · D5 «Lo más pedido de la semana» antes de escribir (sí) · D6 B9 (sí, después) · D7 búsquedas
que le fallaron, para el banco de pruebas.

## La obra (cuando apruebe; la sesión orquesta, Sonnet codifica)
1. **El motor** (`RocolaOs/RocolaOs.Buscador2*.cs`, sin dibujo): normalización, claves fonéticas, distancia con tope, índice de palabras
   distintas (prefijos, fonética, faltas), puntos como `motor.js`, apodos, diccionario (biblioteca + catálogo + memoria de Spotify),
   sugerencias y corrección; en su hilo, como hoy el posado. Orden `--prueba-buscador2` con un BANCO de búsquedas (las de `prueba.js`, las del
   dueño y las de la batería `catalogo`): cada una, lo esperado entre los N primeros; y la medida de tiempo por búsqueda con 20 000 canciones
   y el catálogo entero. Engancha en `RecomputeResults` (gancho nuevo): con la función apagada, XP tal cual.
2. **Spotify**: la consulta corregida, la espera de 400 ms, la mezcla por puntos, las casillas reservadas y la memoria de 7 días
   (`RocolaOs.SpotifyCatalogo*.cs`); se retira la espera que esconde lo local.
3. **Lo que se ve**: las sugerencias y la corrección debajo del teclado (pieza nueva del buscador de portadas; navegación ABAJO/ARRIBA), «lo
   más pedido de la semana», y el asistente (`ZonaGuia`, textos).
4. **El disco dorado**: la casilla primera de las paredes del buscador, su halo (`FillUiGlows`/`DrawGlow`), su disco; se retiran
   «Canciones de ARTISTA» y «LAS MEJORES…» (`RocolaOs.Mejores*.cs`, g400-g410).
5. **Pruebas**: batería `catalogo` (40 escenas que dan por hecho el orden de hoy), `VistasBuscadorPortadas`, `asistente`, `letras`.
6. (si se aprueba B9) el armador del catálogo con canciones y su lectura en la rocola.

Cada vista nueva lleva su interruptor en Ctrl+F3 (regla de las opciones visuales): «Sugerencias y corrección» y «Disco dorado», encendidos de
fábrica; con `ROCOLA_OS` apagado, XP tal cual.

### Cómo va la obra (1-12-2026)
- **1. El motor: HECHO y juntado** (`RocolaOs/RocolaOs.Buscador2*.cs`, función `buscador2`, ganchos g660-g664; la cabecera de
  `RocolaOs.Buscador2.cs` dice las reglas, lo que cambia respecto a `motor.js` y la API). Sobre el MISMO índice de XP, pasado a un índice de
  palabras distintas en un hilo de fondo (mientras no está listo, busca XP). Además de lo de `motor.js`: los discos puntúan como una canción
  cuyo título es su nombre; cuentan el disco (0,6) y el género (0,55); la fama sale de lo pedido (30·log2(1+veces) hasta 150, la semana pesa
  doble); un apodo ya escrito entero no se aplica dos veces; cuentan las 8 primeras palabras; el empate lo gana artista, disco, canción y
  nombre. `rocola_apodos.txt` en la carpeta de datos (se crea uno de ejemplo, todo comentado; se relee solo; se edita en Ctrl+F3 → Archivos).
  El diccionario: la biblioteca, el catálogo abierto de la pared (solo desde 3 letras; nunca es un resultado) y lo que conteste Spotify
  (`Aprende`: en memoria, 7 días y 20 000 nombres como mucho). Para la mezcla: `Puntua` (lo de Spotify con la misma cuenta) y
  `RocolaOsBuscador2Fila` (relevancia, puntos y si va fija por B6 de cada tarjeta del disco).
  Pruebas: `--prueba-buscador2` 159 bien (las cuentas contra `motor.js` con node: «suena»/«inglés» en 830 palabras, la distancia en 106 542
  parejas, «casa» en 183 310; el banco de la maqueta 79 de 79; lo nuevo 21 de 21); `Pruebas/RocolaOs/buscador2/prueba.sh` 43 bien (con la
  función apagada, y sin `ROCOLA_OS`, las mismas 40 y en el mismo orden que XP en 12 búsquedas); `letras` 88 bien.
  Medido en la máquina de pruebas (JIT, 4 núcleos; la rocola es unas 3 veces más lenta): 20 000 canciones se arman en 0,14 s y suman 5,3 MB;
  por tecla, mediana 0,6 ms y máximo de 7 a 10 ms; el catálogo entero (uno sintético del tamaño del de verdad: aquí no hay uno bajado) 0,8 s
  y 24 MB; interpretar con el catálogo, 1,4 ms de mediana y 8 ms de máximo.
- **4. El disco dorado: HECHO y juntado** (`RocolaOs/RocolaOs.DiscoDorado.cs` y `RocolaOs.DiscoDoradoCubierta.cs`, función `disco_dorado`,
  ganchos g670-g679 y g665): la primera casilla de la pared de un artista que Spotify conoce (también en la unida: ahora va ANTES de tus
  discos); portada dibujada una vez (512 px, en `/run`), aura dorada que late cada 2,8 s DETRÁS de la casilla, destello tenue cada 3,6 s,
  contorno dorado si está elegida, rótulo «LO MEJOR DE ARTISTA» en dorado, ficha «Lo mejor / ARTISTA», y el disco abierto con «★ Lo mejor de
  ARTISTA», «Sus canciones más conocidas, en el orden de Spotify» y números oscuros sobre círculos de oro. Las 20 primeras de
  `search artist:"NOMBRE"` que son de ese artista y sin repetir ediciones (2 peticiones; 3 o 4 solo si el filtro lo pide); una que tienes suena
  desde tu MP3 en su sitio de la lista. Interruptor «Disco dorado con lo mejor de cada artista» en Ctrl+F3 → Spotify (vale al reabrir la
  rocola); apagado, el mismo disco con las mismas canciones pero dibujado como uno cualquiera. Se quitaron «Canciones de ARTISTA» y TODO «LAS
  MEJORES CANCIONES DE…» (`RocolaOs.Mejores*.cs` borrados, ganchos g400-g410 devueltos, el paso 60 del asistente). NO se hizo (pedía más de
  un gancho cada cosa): el borde dorado del panel de la lista y la fila elegida en dorado.
  Pruebas (con el motor y el disco dorado ya juntos): las escenas de las paredes de `catalogo` (`canciones ediciones dorado sindorado artista
  pared unida aura largo`) 72 bien; `asistente` 29 bien; `--prueba-unica` 377 bien.
- **3. Lo que se ve: HECHO y juntado** (`RocolaOs/RocolaOs.BuscadorSugerencias.cs` y `RocolaOs.BuscadorSugerenciasPinta.cs`, función
  `sugerencias`, ganchos g690-g697). El panel de debajo del teclado (454 × 246 px a 1024x768: cabecera y hasta cinco renglones): sin escribir,
  «LO MÁS PEDIDO DE LA SEMANA» (PONER la pide); al escribir, «SUGERENCIAS» (PONER la escribe entera y la elección pasa a la primera tarjeta) y,
  con una falta, «¿QUISISTE DECIR?» en ámbar; «Resultados de «Nombre» (escribiste «texto»)» encima de las tarjetas; el subrayado palabra por
  palabra. ABAJO desde ESPACIO/BORRAR entra, ARRIBA sale, DERECHA pasa a las tarjetas; un clic del ratón = PONER. Horneado en la imagen quieta
  del buscador (nada por cuadro); el motor se pregunta en un hilo de fondo. Interruptor «Sugerencias y corrección al buscar» en Ctrl+F3 →
  Pantalla (vale al reabrir). El asistente señala el teclado y el panel, y su texto lo dice. Distinto de la maqueta: los renglones llevan el
  fondo y el borde de las tarjetas del buscador real; a 1920x1080 el hueco mide casi lo mismo que a 1024 y el panel queda chico.
  Pruebas (con el motor, el disco dorado y esto juntos): `buscador2/sugerencias.sh` 32 bien; `buscador2/prueba.sh` 204 bien; `catalogo`
  entera 266 bien (dos escenas puestas al día: `siempre a` por el orden nuevo y `sinanidar` sin el aura); `asistente` 29 bien;
  `--prueba-unica` 381 bien.
- **2. Spotify: HECHO y juntado el 2-12-2026** (`RocolaOs/RocolaOs.BuscadorEspera.cs`, ganchos g680-g682; solo con el motor nuevo mandando:
  con `buscador2=0`, sin `ROCOLA_OS` o mientras su índice no está listo, lo de antes). Lo del disco sale al instante; a Spotify se le pregunta
  UNA vez por consulta, a los 400 ms de la ÚLTIMA tecla y con lo escrito ya completado y corregido (la pregunta pendiente de una letra anterior
  se cancela); mientras contesta, hasta 4 casillas reservadas «BUSCANDO EN SPOTIFY» detrás de tus aciertos fuertes (relevancia ≥ la mejor − 0,2 y
  ≥ 0,5; hasta 6) y «N resultados · y Spotify…» arriba; al llegar, lo mejor de Spotify ocupa ESAS casillas y nada de lo que se veía se mueve;
  si falla, las casillas se van. Un solo orden con `RocolaOsBuscador2.Puntua` (el puesto en la respuesta hace de fama), sin lo dudoso; un
  artista de Spotify entra aunque su nombre no contenga lo escrito y, si lo escrito es un artista de Spotify, van él y enseguida sus canciones.
  La memoria de respuestas dura 7 días y lo contestado va al diccionario. Decisión al juntar: con la respuesta ya en memoria el orden sigue la
  misma traza que al llegar (tus aciertos fuertes, lo mejor de Spotify y lo demás por puntos con LO TUYO ANTES a igual relevancia: una canción
  tuya nunca pedida, de fama 0, ya no queda detrás de las diez de Spotify), y al volver de una pared o de un disco se da la misma lista.
- **5. Pruebas: HECHAS** con las cuatro partes juntas (JIT, 4 núcleos): `--prueba-buscador-spotify` 10 bien; `catalogo` entera 298 bien
  (escenas nuevas `espera`, `espera1080`, `viejo`, `artistaspot`; `fallos` y `cargando` van con `buscador2=0`); `buscador2/prueba.sh` 204;
  `sugerencias.sh` 32; `asistente` 29 (`pide` y `sinletra` puestas al día: una búsqueda solo de Spotify ya no empieza por una canción sino por
  el artista y su disco); `--prueba-unica` 381. En NativeAOT (16,5 MB, sin avisos de IL ni de AOT): `--prueba-unica` 381 y
  `--prueba-buscador-spotify` 10. Ojo: con la máquina muy cargada las escenas que comparan capturas dan fallos falsos (el cielo animado de
  detrás cae en otro instante). Sin probar: un fallo de Spotify (401, 503, 429) con el motor nuevo en una escena propia; nada con Spotify ni
  Soloist reales; nada en el A4 ni en el A10.
- **Revisión del 2-12-2026 (paquete C de la revisión de Spotify; detalle en `FASE11_catalogo.md`, §13), sin cambiar lo que se ve**: (C12) con el motor nuevo, a
  Spotify se le pregunta a los 400 ms de la última tecla **si se teclea deprisa** y a los **1 200 ms si las dos últimas teclas distan más de 500 ms** (en la
  rocola las letras se eligen con las flechas, casi 1 s cada una: antes salía una pregunta por letra desde la tercera); lo local sigue al instante y el estado
  cuenta las preguntas que se ahorró (`busquedas_ahorradas_teclas`). (C2) una respuesta de Spotify que llega tarde ya no pisa un atajo elegido ni un buscador
  cerrado y vuelto a abrir, y las casillas «Buscando en Spotify» no se quedan puestas en la bandera. (C7) al cerrar el buscador la pregunta que faltaba por salir
  no sale. (C4b) con la llave rechazada (o 5xx o un 403 fijo, que ponen un freno corto) no se enseñan las casillas. (C8) el plazo de un 429 guardado se lee antes de
  la primera búsqueda y una excepción en la mezcla no deja las casillas. Probado: 401, 503 y 429 con el motor nuevo (escena `fallos2`), y `lenta`, `tardia`,
  `tardia2`, `tardia3`, `prohibido` y `llaverechazada`. Sigue sin probarse con Spotify ni Soloist reales, ni en el A4 ni en el A10.
- **Queda para una segunda vuelta** (solo si el dueño lo pide): B9, el catálogo con las canciones más escuchadas de cada artista; y del disco
  dorado, el borde dorado del panel de la lista y la fila elegida en dorado.

### Más ligero (2-12-2026, paquete R de las mejoras de rendimiento)
Todo da LO MISMO que antes (lo que se ve, el orden de los resultados y lo que se sugiere y corrige); solo cuesta menos por tecla. Medido en la máquina de pruebas
(4 núcleos, JIT, cargada con otros trabajos: tiempos de CPU del hilo con `ROCOLA_SUG_CPU=1`; la rocola es unas 3 veces más lenta; la subida a la tarjeta NO está medida: aquí no hay).
- **R1, la imagen quieta del buscador (g698 y g699 en `Codigo/Form1.Video.cs`; `RocolaOs.BuscadorSugerenciasQuieto.cs`).** El panel de sugerencias entra en la firma de la
  imagen quieta (g690): cada tecla que cambiaba el panel borraba la imagen entera, dibujaba otra vez atajos, teclas y ayudas y subía toda la imagen (2,7 MB a 1024x768, 7,4 MB a
  1920x1080). Ahora, si lo único que cambió desde la hornada anterior es el panel (misma medida, color y atajos; sin aviso flotante, sin la línea «Resultados de…» y sin un
  renglón elegido), `EnsureUiOverlay` recorta el lienzo al trozo del panel (g698), borra solo ese y `RenderContent` dibuja lo de siempre sin pintar nada fuera del recorte; y a
  la tarjeta se le dice que solo cambió ese trozo (g699, el mecanismo de `BuscadorLigeroGpu.cs`). Cualquier otra cosa rehace todo como siempre. **Mismos bytes**:
  con `ROCOLA_SUG_COMPARA=1` cada hornada se compara con la imagen entera de siempre (otro mapa, la entera de verdad) en la hornada siguiente: 0 bytes distintos en 42 y en 42
  comparaciones (34 parciales cada una) a 1024x768 y a 1920x1080, tecleando una frase, entrando al panel, moviéndose por él y saliendo, con y sin la línea de la corrección
  (escena `quieto` de `buscador2/sugerencias.sh`). Costo por tecla: rehacer la imagen entera 1,27 ms (1024x768) y 1,87 ms (1920x1080); solo el panel 0,55 y 0,63 ms; y se
  suben el 16 % y el 10 % de los puntos (un 32 % y un 27 % contando las hornadas enteras de esa escena). **Lo que se probó y no sirvió**: guardar atajos, teclas y ayudas en un mapa
  y pegarlo (la idea del informe) costaba más (1,2 ms pegar 3 MB) que dibujarlas (0,6 ms): se descartó. **Lo que descubrió la prueba**: un recorte que corta una tecla
  redondeada deja sus bordes suavizados apenas distintos (50 puntos de diferencia): por eso el trozo es el panel con 2 puntos de respiro y NO pasa por ninguna tecla ni
  ayuda, y un renglón elegido (cuyo resplandor sí pasa por encima de las teclas de abajo) hace la hornada entera, y la siguiente también para quitarlo.
- **R2, el modelo de sugerencias.** Uno que dice lo mismo que el publicado (misma consulta, cabecera, línea de la corrección y renglones) conserva su número y la
  firma no cambia: tras cada respuesta de Spotify (sube la generación del diccionario) ya no se rehace la imagen sin que se vea nada distinto.
- **R3, lo aprendido de Spotify (`RocolaOs.Buscador2Dic.cs`).** Cada ficha guarda ya normalizados su nombre, su «de» y su disco: la reconstrucción del índice
  (hasta 20 000 nombres, ~5 normalizaciones cada uno) no los vuelve a normalizar; no se rehace antes de 10 s del anterior (la última petición pendiente sí se atiende al
  vencer); las fichas no cambian (se pone otra en su sitio) y una sola foto de referencias arma el índice fuera del cerrojo; la tabla «cuáles» solo existe si algún nombre normalizó a
  vacío. Ordenar y podar ahora desempatan por orden de llegada (antes, a igual edad, el desempate era arbitrario). El índice sale con las mismas cosas, en el mismo orden (54 búsquedas
  dan el mismo total y la misma lista sobre el de antes y el de ahora). **Medido** con 20 000 nombres como los de Spotify (con mayúsculas y acentos), mediana de 7: rehacer el índice
  242 ms y 30,5 MB reservados antes (normalizar todo otra vez), 151 ms y 16,0 MB ahora (máquina de pruebas, cargada); con nombres ya en minúsculas y sin acentos casi no cambia (135 y 116 ms).
- **R4.** `RocolaOsB2Fama`: los cuatro arreglos de apoyo en campos (solo `f`, el que se publica y otro hilo lee, es nuevo); la lista de aciertos del artista con una marca por
  cosa en vez de `Contains` (hasta 40 búsquedas lineales por tecla); `Interpreta` recuerda por el texto recortado en los dos sitios que lo piden (el hilo de las
  sugerencias y la pantalla a los 220 ms) y, si el otro hilo la está calculando, se espera hasta 10 ms a su respuesta en vez de calcularla otra vez. G1-09 no se tocó (esas
  funciones no se tocaron).
- **R5, sin red no se sugiere lo que no se va a encontrar.** Con la API de Spotify sin red, frenada (429) o con la llave rechazada, sugerir y corregir salen solo de la
  biblioteca (no del catálogo abierto ni de lo aprendido de Spotify); la generación de los índices lleva ese estado, así que lo recordado y el panel se rehacen al cambiar.
  Con la API bien, como siempre. Escena `sugsinred` (catálogo): con la API arriba el panel corrige «los imbentados»; se cae la API y ya no.
- **R6, las búsquedas guardadas al arrancar.** Se leen, se aprenden y se sueltan de una en una (`BusquedasGuardadas(max, cada)`): de las 1 500 (17,3 MB vivos
  si se leían todas) solo hay una viva a la vez. El índice que queda es el mismo; el diccionario puede guardar de una en una hasta su holgura (2 000) más de lo más viejo antes de podarse.
- En NativeAOT (16,7 MB, sin avisos de IL ni de AOT): `--prueba-buscador2` 174 y `--prueba-buscador-spotify` 30 (con su carpeta de memoria) bien, y la escena `quieto` da los mismos bytes
  (0 diferencias en 42 y 39 comparaciones) con la imagen entera en 1,15 ms (1024x768) y 1,60 ms (1920x1080) contra el panel solo en 0,49 y 0,51 ms.
- Baterías con el programa final (JIT, 4 núcleos, máquina cargada): `sugerencias.sh` 40 bien (32 de antes y 8 de `quieto`), `buscador2/prueba.sh` 219 (174 de la orden y 45 de las escenas),
  `catalogo` `espera espera1080 viejo artistaspot` 30, `sugsinred` 4 (con el programa de antes falla la última: sigue corrigiendo con la API caída), `asistente` 29, `--prueba-unica` 398.
  `catalogo cargando`: 6 de 7; la que falla (`tarjetas`, puntos oscuros de la espera por 6 contra los de los resultados) cae por 100 puntos de 105 000 y también falla 2 de 3
  veces con el programa de antes. Capturas de las escenas semana, completa, corrige, ratón y grande comparadas con las del programa de antes: lo que difiere (el cielo animado y la
  pieza de la tecla elegida, que respira) es del mismo tamaño que entre dos corridas del programa de antes. Sin probar: la subida a la tarjeta (el tiempo que ahorra), el arnés
  `VistasBuscadorPortadas` (necesita la referencia congelada, que no está en esta máquina; con el código de antes y el de ahora salen las mismas 62 líneas antes de que falle igual),
  nada en el A4 ni en el A10.
- Pruebas: `--prueba-buscador2` 174 bien (159 + 15 nuevas: R2, R3, R4, R5), `--prueba-buscador-spotify` con su carpeta de memoria (R6), escena `quieto` de
  `sugerencias.sh` (los bytes, a las dos medidas) y escena `sugsinred` de `catalogo`. Sin probar: la subida a la tarjeta (el tiempo ahorrado ahí), nada en el A4 ni en el A10.

## Sin comprobar
Qué tan bien ordena Spotify las canciones de cada artista; las latencias reales; lo que cuesta el índice con el catálogo entero en el A4/A10
(la maqueta corre sobre 66 artistas y 470 canciones); nada con Spotify ni Soloist reales.
