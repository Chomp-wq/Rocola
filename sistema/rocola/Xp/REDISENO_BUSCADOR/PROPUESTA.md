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

## Sin comprobar
Qué tan bien ordena Spotify las canciones de cada artista; las latencias reales; lo que cuesta el índice con el catálogo entero en el A4/A10
(la maqueta corre sobre 66 artistas y 470 canciones); nada con Spotify ni Soloist reales.
