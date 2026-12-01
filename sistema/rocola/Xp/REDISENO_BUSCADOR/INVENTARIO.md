# INVENTARIO DEL BUSCADOR DE LA ROCOLA (rocola-xp), tal como funciona hoy

Solo lectura. Base: `/home/user/Rocola/sistema/rocola/Xp` (commit de trabajo del 1-12-2026). Rutas relativas a esa carpeta.
Todo `archivo:línea` se leyó del código; lo que no pude comprobar está marcado **(NO COMPROBADO)** o **(DUDA)**.
La geometría de la sección 1.6 la calculé transcribiendo `Reparto()` (BuscadorPortadasGpu.cs:355-374) a un script; no corrí el programa.

Abreviaturas: `FB` = `Codigo/Form1.Buscador.cs`, `FBib` = `Codigo/Form1.Biblioteca.cs`, `BPG` = `Codigo/BuscadorPortadasGpu.cs`,
`MB` = `Codigo/MotorBusqueda.cs`, `SC` = `RocolaOs/RocolaOs.SpotifyCatalogo.cs`, `SCA` = `RocolaOs/RocolaOs.SpotifyCatalogoApi.cs`,
`SCP` = `RocolaOs/RocolaOs.SpotifyCatalogoParedes.cs`.

---------------------------------------------------------------------------------------------------------------------------

## 0. EL PANORAMA EN 12 RENGLONES

1. Hay DOS buscadores en `SearchOverlay`: el de siempre (teclado del 52 % de ancho + cubo de portadas, `FB`) y el «buscador con portadas»
   (`Nuevo`, `BPG`), que es el que se usa cuando hay tarjeta gráfica y `buscador_portadas=` está encendido (`BPG:45`, `BPG:94`). En el bar
   manda el segundo; el primero solo queda sin GPU (congelado por regla del dueño).
2. La búsqueda local es una **subcadena sobre la clave «artista título»** ya sin acentos/mayúsculas/signos (`FBib:2714-2751`). Busca desde la
   1.ª letra. No hay prefijo-de-palabra obligatorio, ni fonética, ni palabras vacías; la única tolerancia a faltas es **una errata en una
   palabra de ≥4 letras y solo si no salió NADA literal** (`FBib:2819-2834`, `MB:85-150`).
3. El orden local es por puntos (10000 exacto / 6000 empieza / 4000 palabra / 2000 dentro / 800 palabras sueltas), luego tipo (artista <
   disco < canción) y luego nombre. **No usa «lo más pedido»** (el `Popular()` de `Motor/BuscadorFlexible.cs` no existe en rocola-xp). Se
   quedan 40 (`FBib:2835`, `BPG:277`).
4. El teclado es de 5 filas fijas (1234567890 / QWERTYUIOP / ASDFGHJKLÑ / ZXCVBNM / ESPACIO+BORRAR), sin signos ni acentos (`FB:562-580`);
   REGRESAR = borrar una letra (`Form1.cs:2119`).
5. Hay un hueco libre **debajo del teclado** (~454×250 px a 1024×768; ~789×258 px a 1920×1080) en el que hoy NO se dibuja nada
   (sección 1.6).
6. A Spotify se le pregunta **una sola petición** `GET /search?q=<lo escrito en minúsculas>&type=track,album,artist&limit=10&market=MX`
   (`SCA:427`), desde 3 letras (`SC:192`), 650 ms después de que el resultado local se asienta (que a su vez espera 220 ms) (`SCA:87`,
   `FBib:2603`). Sin filtros `artist:`/`track:`: texto libre.
7. De esa respuesta se meten: hasta **8 canciones**, hasta **3 discos**, la tarjeta «Todos los discos de…» y hasta **3 artistas** (estos
   solo si el nombre contiene lo escrito) (`SC:325`, `SC:337`, `SCP:112-135`). Se insertan **después de los primeros 8 locales**
   (`SC:312-363`).
8. Con el buscador de portadas, mientras se espera a Spotify (hasta 2 s) la lista local **se oculta** y sale la tarjeta «BUSCANDO / Cargando…»
   (`SC:195-220`, `RocolaOs.BuscadorCargando.cs`). Es la causa más clara de la sensación «torpe» (sección 6, H1).
9. `/artists/{id}/top-tracks` **no existe** en el programa de hoy (Spotify lo quitó en febrero de 2026: `FASE11_catalogo.md:38`); solo lo
   llamaba el programa retirado `Motor/Spotify.cs:557`. Tampoco llegan `popularity`, `followers` ni `genres` (`FASE11_catalogo.md:38`).
10. «Canciones de ARTISTA» y «LAS MEJORES CANCIONES DE» usan **la misma fuente**: `/search?q=artist:"NOMBRE"&type=track`, orden de
    relevancia de Spotify, no de popularidad (`SCA:642`, `RocolaOs.Mejores.cs:15`). Se solapan.
11. El catálogo abierto (44 014 artistas, 182 418 discos, 15,3 MB en memoria) **no se usa en el buscador**; solo en la pared por géneros.
12. Las pruebas del buscador están en `Pruebas/RocolaOs/catalogo/prueba.sh` (40 escenas) con una API falsa de Spotify; el asistente
    estrella señala el teclado y los resultados por `ZonaGuia` (`Codigo/AsistenteGuiaRocola.cs:205-219`), así que cualquier cambio del
    reparto debe tocar eso.

---------------------------------------------------------------------------------------------------------------------------

## 1. EL BUSCADOR DE XP

### 1.1 Cómo se abre, cuándo se cierra, tamaños

| Dato | Valor | Dónde |
|---|---|---|
| Se abre con | ROJO+ARRIBA (o clic en la casilla BUSCAR); `OpenSearch()` | `FBib:2634-2664` |
| Tamaño del overlay | `W = ClientSize.Width`, `H = ClientSize.Height − 14 − 68 − 4` (deja libre la franja de estado de abajo); si `h < 260` usa todo el alto | `FBib:2626-2632` |
| Cierre por inactividad | **60 s** sin actividad (`MarkSearchActivity`) → `CloseSearch()` | `Form1.cs:2488-2490`, `FBib:2590` |
| Qué cuenta como actividad | cualquier flecha/PONER/REGRESAR con el buscador abierto, cada tecla, cada `RecomputeResults`, elegir un resultado | `Form1.cs:2105-2108`, `FBib:2755`, `Form1.cs:925-927` |
| Flechas demasiado seguidas | se descartan las que llegan a < 40 ms (25 mov/s) | `Form1.cs:514`, `Form1.cs:2099-2102` |
| Posado de la consulta | **220 ms** (`PosarMs`): lo tecleado se ve al instante en la caja (`Escrito`), pero los resultados (`Query`) solo se rehacen al parar 220 ms; si ya pasaron ≥ 220 ms desde la letra anterior se posa en el acto | `FBib:2603-2621`, `FB:623-658`, `Form1.cs:720-721` |
| Teclado físico | cualquier carácter imprimible entra por `Form_KeyPress` (acentos, comillas, Ñ); `\b` borra | `Form1.cs:917-928` |
| Botones de la rocola dentro del buscador | IZQ/DER/ARRIBA/ABAJO mueven la selección, PONER (verde) pulsa, **REGRESAR (rojo) = borrar una letra** (con el prefijo «MEJORES» o el atajo puesto, lo quita) | `Form1.cs:2105-2121` (+ g57 `SpotifyTragaRegresar`) |

### 1.2 Normalización (lo escrito y los nombres)

`MotorBusqueda.Normaliza` (`MB:28-68`): minúsculas; si hay caracteres > 127, `ToLowerInvariant` + `UnicodeXp.FormaD` y se quitan las marcas
(sin ICU, por una tabla propia: `FBib:1716`); los apóstrofos (`' ’ ‘ ʼ`) se **eliminan** («don't» = «dont»); todo carácter que no es letra
o dígito se vuelve UN espacio separador; espacios al borde descartados. Resultado: palabras separadas por un espacio.

- Camino rápido: si el texto ya es `[a-z0-9 ]` sin dobles espacios se devuelve tal cual (`MB:30-39`).
- Clave de cada entrada del índice: `Key = norm(artista) + " " + norm(título)` (artista solo si es tarjeta de artista; disco: artista +
  nombre del disco; canción: artista + título) (`FBib:1685-1708`). **El nombre del disco no entra en la clave de una canción** (solo
  el artista y el título); el género tampoco.
- `TitleAt/TitleLength` marcan dónde empieza el título dentro de la clave; para canciones se salta el prefijo de pista «03 - » para la
  prioridad del título exacto (`MB:11-26`, `FBib:1698-1705`). El número de pista SÍ queda en `Key` (se puede buscar «03»).
- `Mask` = bitmask de 28 bits (a–z, «alguna cifra», «cualquier otro») para descartar sin leer texto (`FBib:2696-2708`).
- El subrayado de lo tecleado en la tarjeta usa `BuscaTramo`: busca la CONSULTA ENTERA como subcadena del texto mostrado (`FB:104-117`);
  si la consulta son varias palabras no contiguas, no se resalta nada.

### 1.3 El algoritmo de coincidencia (qué es un acierto)

`RecomputeResults(query)` (`FBib:2753-2859`):

1. `q = Normaliza(query)`; `toks = q.Split(' ')` si hay espacios; `qMask = MarcaLetras(q)` (`FBib:2765-2772`).
2. Fuente: si `q` empieza con la consulta anterior (y la anterior no fue aproximada) se re-evalúa solo `lastMatches`; si no, el índice entero
   (o una lista de «postings» por letra rara: `SearchCandidates`, `FBib:2775-2777`, `FB:148-158`).
3. Descarte por máscara: `(si.Mask & qMask) != qMask → fuera` (`FBib:2811`).
4. `Score(si.Key, q, toks)` (`FBib:2714-2751`), en este orden y el primero que casa gana:

| Caso | Puntos | Línea |
|---|---|---|
| clave == consulta | 10000 | 2717 |
| la clave EMPIEZA por la consulta | 6000 − min(longitud de la clave, 2000) | 2718 |
| la consulta aparece justo tras un espacio (empieza una palabra) | max(1, 4000 − posición) | 2729 |
| la consulta aparece en cualquier punto | 2000 − min(posición, 1500) | 2732 |
| varias palabras: TODAS aparecen como subcadena, en cualquier orden y sitio (≥ 2 palabras reales) | 800 + Σ(300 si empieza palabra, si no 150; − min(pos,100)) | 2735-2748 |
| si falta una sola palabra | 0 (fuera) | 2744 |

5. `Relevancia` (`MB:72-82`): si el **título** (sin artista) es exactamente la consulta → 12000; si la consulta (≥ 3 letras) es prefijo del
   título → `max(original, 7000 − min(longitudTítulo, 500))`.
6. **Errata**, solo si `matches.Count == 0` (cero aciertos literales) y `PermiteErrata` (consulta ≤ 128 chars, ≤ 8 palabras, alguna palabra de
   4 a 64 letras) (`FBib:2819`, `MB:104-111`): `LetrasImprescindibles` + descarte de entradas a las que les falten ≥ 2 clases de letra
   (`FBib:2821-2828`); `Aproximado` (`MB:135-150`): cada palabra debe aparecer literal salvo UNA que puede tener UNA errata (insertar,
   omitir, sustituir o intercambiar dos vecinas: `UnaErrata`, `MB:85-102`) contra una palabra entera de la clave; esa palabra debe medir ≥ 4.
   Puntos: 500 − min(posición, 200), y 750 para una consulta de una palabra con una errata (`MB:113-118`).
7. Se guardan las 40 mejores (`TomaMejores`, `FBib:2870-2897`) y la lista completa de aciertos para acotar la siguiente tecla.

**Memorias:** consultas de 1 letra → `bolsaLetra` (16 letras, 262 144 refs; `FB:58-90`); consultas de ≥ 2 → `recentQueries` (8 consultas, 65 536
items; `FB:22-56`). Se vacían al reconstruir el índice (`FBib:1601`). Con `libBuilding` (la biblioteca se está leyendo) el buscador
devuelve una lista vacía (`FBib:2757-2764`).

**Qué se compara contra qué:** artista y título a la vez (clave concatenada). No se compara contra disco ni género. Las tarjetas de
artista llevan solo el nombre del artista; las de disco, «artista nombre-del-disco» (`FBib:1620-1636`).

**Desde cuántas letras busca:** 1 (la primera letra cuesta poco por la caché de letras: `FBib:2779-2790`). La errata nunca se intenta con
consultas de < 4 letras en ninguna palabra.

Índice: se arma en segundo plano al reescanear (`FBib:92`, `FBib:116`, `FBib:1599-1643`); las claves se reparten entre núcleos desde 8 000
entradas (`FBib:1656-1683`); «postings» por letra solo con ≥ 16 000 entradas y listas ≤ n/8 (máx. 8192) (`FB:119-146`).

### 1.4 El orden de los resultados y cuántos salen

- `ComparaHit` (`FBib:2863-2868`): 1.º puntos (mayor primero); 2.º `Kind` (0 artista, 1 disco, 2 canción); 3.º `Display` sin distinguir
  mayúsculas.
- Tope: **40** (`TomaMejores(matches, res, 40)`, `FBib:2835`; `CartasMax = 40`, `BPG:277`; `AtajoResultadosMax = 40`, `BPG:126`).
- La casilla de arriba dice cuántos aciertos hay EN TOTAL (no 40): `TotalResultados`, `CuentaResultados` (`BPG:56-61`, `BPG:868-877`).
- «Lo más pedido» NO interviene en el orden. `songCounts`/`artistCounts` existen (`Form1.cs:239`, `FBib:27`) pero ni `Score` ni
  `ComparaHit` los leen. **Consecuencia:** al escribir «metallica», el orden entre 200 canciones que empiezan por la clave «metallica …» lo
  decide la LONGITUD de la clave (6000 − longitud), es decir, las de título más corto primero, no las famosas.

### 1.5 Tipos de tarjeta (`SearchItem.Kind`) y qué hace elegir cada una

`SearchItem` (`FB:1570-1581`): `Kind` 0 artista, 1 disco, 2 canción, 3 «servicio» (la tarjeta secreta de créditos), con `AlbumRef`,
`TrackRef`, `Albums` (los discos del artista).

| Kind | Rótulo/color | Al elegirla (`ChooseSearchResult`, `FBib:2899-2923`) |
|---|---|---|
| 2 canción | «CANCIÓN», verde (`BPG:1265`) | `AddItem` (cobra 1 crédito); NO cierra el buscador; avisos «Inserta una moneda» / «Esa cancion ya va seguida» / danada |
| 1 disco | «ÁLBUM», ámbar (`BPG:1253`) | con Rocola OS+Spotify: abre el disco **dentro** del buscador (REGRESAR vuelve) (`SCP:225-237`); sin ello: `CloseSearch(); NavigateToAlbum; EnterAlbum` |
| 0 artista | «ARTISTA», azul (`BPG:1243`) | con Rocola OS+Spotify: abre SIEMPRE una pared del buscador (`SCP:208-220`); sin ello: `CloseSearch(); NavigateToAlbum` (la pared de verdad) |
| 3 servicio | «SERVICIO» | `GrantSecretCredits` (clave secreta de servicio; no es un resultado real) |

Tarjeta de artista: subtítulo «N discos · M canciones» (`BPG:1241-1250`); de disco: «Artista · N canciones» (`BPG:1251-1262`); de canción:
«Artista · duración» (o el disco si aún no se sabe la duración) (`BPG:1263-1273`). Marcas «► SONANDO» y «EN COLA n» (`BPG:1229-1235`).
La portada de una tarjeta de artista es la del primer disco que tenga portada (`BPG:1393-1399`); sin portada, iniciales sobre un degradado del
color del género (`BPG:1378-1389`).

Hay además **atajos** (fila de chips bajo la casilla), cada uno es una lista pre-armada (`BPG:125-149`, `BPG:186-200`):
«Lo más pedido hoy» (`PedidasHoy`: las más pedidas desde las 8:00, `BPG:204-224`), «Videos» (lleva a la sección de videos), «Karaoke»
(discos del género Karaoke, `BPG:229-245`), «Buscaste: …» (las 2 últimas búsquedas con las que alguien eligió algo esta noche, `BPG:156-183`,
`BuscadasMax = 2`), y con Rocola OS «LAS MEJORES CANCIONES DE…», «Tus más escuchadas», «Escuchado hace poco».

### 1.6 El teclado en pantalla y la GEOMETRÍA (buscador con portadas, el que se usa)

**Filas y teclas** (`FB:562-580`): `1234567890` (10) · `QWERTYUIOP` (10) · `ASDFGHJKLÑ` (10) · `ZXCVBNM` (7, centradas) · fila de 2 teclas: `ESPACIO`
(340/562 del ancho) y `BORRAR` (222/562) (`BPG:397-408`). No hay signos (apóstrofo, guion, punto, «&»), ni acentos. `KKind.Choose` existe pero
nunca se añade a las filas (`FB:310`, `FB:781`).

**Movimiento con los botones** (`MoveSelNuevo`, `BPG:1501-1585`):
- Teclado: ARRIBA/ABAJO cambian de fila (la tecla más cercana por el centro X: `TeclaMasCerca`), IZQ/DER de tecla (sin dar la vuelta). DER en la
  última tecla de la fila (cualquier fila) → pasa a las **tarjetas** si hay (`CartaMasCerca`: la fila de tarjetas más cercana en Y).
- ARRIBA en la fila 0 → pasa a los **atajos** (`AtajoMasCerca`); ABAJO en un atajo → vuelve al teclado (fila 0, tecla más cercana).
- Tarjetas: cuadrícula de **2 columnas**, ARRIBA/ABAJO por fila de 2, DER/IZQ entre las dos; IZQ en la columna 0 → vuelve al teclado (la fila
  de teclas más cercana en Y, **su última tecla**). El scroll sigue a la selección (`AjustaScroll`, `BPG:439-448`).
- PONER: pulsa la tecla / el atajo / elige la tarjeta (`PressNuevo`, `BPG:1633-1648`). Si lo escrito aún no se «posó» (220 ms), el primer
  PONER sobre una tarjeta solo publica los resultados nuevos y no cobra nada (`PuedeElegirConsulta`, `FB:660-669`).
- Ratón: clic en tecla / atajo / tarjeta (`ClickNuevo`, `BPG:1649-1684`).

**El reparto** (`Reparto(W,H)`, `BPG:355-374`), con `s = min(W/1280, H/720)` acotado a [0,6 ; 2]:

```
M = 30·s ; Caja = (M, 26·s, W−2M, 70·s) ; Atajos = (M, Caja.Bottom+24·s, W−2M, 34·s)
Tecla = 50·s ; Hueco = max(3, 8·s) ; Teclado = (M, Atajos.Bottom+36·s, 10·Tecla+9·Hueco, 5·Tecla+4·Hueco)
Ayudas = (M, H−48·s, W−2M, 22·s)
x = Teclado.Right + 58·s ; tope = Ayudas.Top − 18·s
CartaHueco = 12·s ; CartaH = 106·s ; CartaW = (W−M−x−CartaHueco)/2
Filas = (tope − Teclado.Top + CartaHueco)/(CartaH+CartaHueco) ; Resultados = (x, Teclado.Top, 2·CartaW+CartaHueco, Filas·CartaH+(Filas−1)·CartaHueco)
Barra (scroll) = (Resultados.Right+8·s, Resultados.Top, 4·s, Resultados.Height)
```

Valores calculados (redondeo como `Math.Round`; overlay = `ClientSize` con `H−86`):

| | 1024×768 (overlay 1024×682, s = 0,80) | 1920×1080 (overlay 1920×994, s = 1,381) |
|---|---|---|
| M | 24 | 41 |
| Caja (casilla de lo escrito) | x24 y21 976×56 | x41 y36 1838×97 |
| Atajos | x24 y96 976×27 | x41 y166 1838×47 |
| Tecla / Hueco | 40 / 6 | 69 / 11 |
| **Teclado** | x24 y152, **454×224** (baja hasta y=376) | x41 y263, **789×389** (baja hasta y=652) |
| Ayudas («Mover / Poner-Elegir / Cerrar») | x24 y644, alto 18 (a lo ancho) | x41 y928, alto 30 |
| Tarjetas: x, ancho de una, alto | x524, 233 × 85, hueco 10 | x910, 476 × 146, hueco 17 |
| Filas visibles / tarjetas visibles | **5 filas / 10** | **4 filas / 8** |
| Zona de resultados | x524 y152, 478×465 (hasta y=617) | x910 y263, 971×635 (hasta y=898) |

**QUÉ HAY DEBAJO DEL TECLADO.** Hoy, **nada** dibujado: `RenderNuevo` pinta solo atajos, teclas y la barra de ayudas (`BPG:697-708`), y las
piezas vivas son tecla/atajo elegido (0), casilla (1), tarjeta elegida (2), anillo de carga (3) y tarjetas (4) (`BPG:788-826`).
Entre el borde inferior del teclado y la franja de ayudas queda un rectángulo **libre** del ancho del teclado:

| | 1024×768 | 1920×1080 |
|---|---|---|
| Rectángulo libre (coords del overlay) | x24..478 (454 px), y376..626 → **~250 px de alto** | x41..830 (789 px), y652..910 → **~258 px de alto** |
| Separación teclado→ayudas | 268 px | 276 px |
| Hasta la columna de tarjetas | 46 px de pasillo (a la derecha del teclado) | 80 px |

(y=626 / 910 es `Ayudas.Top − 18·s`, el mismo «tope» que usan las tarjetas.) A la derecha de ese hueco las tarjetas ocupan hasta su fila final
(617 / 898). **Detalles a tener en cuenta:** (a) por debajo del overlay vive la franja de estado de XP (canción/progreso/créditos/cola); (b) el
aviso flotante (`DrawToast`) se pinta en `y=104` centrado (`FB:1044-1055`) y el «aviso claro» (`AvisoEnBuscador`, `SuenaVivoGpu.cs:60-69`) va
«encima de todo» por otra vía **(NO COMPROBADO dónde cae)**; (c) la GPU compone el buscador con una imagen grande «quieta» (atajos+teclas+ayudas)
más imágenes pequeñas; la firma de la imagen grande solo depende de tamaño, acento y atajos (`BPG:710-717`), así que dibujar ahí algo que
cambie con lo tecleado exigiría una pieza viva nueva (hoy hay 5: `NumPiezas`; la 3 la ocupa el anillo con Rocola OS) o ampliar `PiezaEscrito`.
(d) `ZonaGuia(1)` devuelve `r.Teclado` para que la estrella señale el teclado (`AsistenteGuiaRocola.cs:205-219`).

**El buscador de siempre (sin portadas)**, por si hace falta: `M=30`, caja `(30,30,W−60,70)` (`FB:896`), teclado en `contentY = M+70+28 = 128`, 52 %
de ancho (`FB:902-906`), cubo de portadas en esa región (`FB:909-917`), tarjetas en la mitad derecha; solo se usa sin GPU o con
`buscador_portadas=0`.

### 1.7 Tiempos y esperas (resumen)

| Qué | Valor | Dónde |
|---|---|---|
| Posado de lo tecleado | 220 ms (inmediato si pasó ≥ 220 desde la letra anterior) | `FBib:2603-2621` |
| Entrada de tarjetas | 240 ms, escalonadas 60 ms (máx. 8 escalones) | `BPG:278-279` |
| Portadas de las tarjetas visibles | se piden con la vista quieta 250 ms; se juntan cada 120 ms | `BPG:278` (`EsperaPedirMs`, `JuntaPortadasMs`), `BPG:1069` |
| Cierre por inactividad | 60 s | `Form1.cs:2490` |
| Spotify: espera tras el posado | 650 ms | `SCA:87`, `SCA:218` |
| Spotify: tope de espera con la lista oculta | 2000 ms | `SC:56`, `SC:218` |
| Anillo de carga | sale a los 150 ms de espera, fundido 150 ms | `RocolaOs.BuscadorCargando.cs` (constantes) |
| Disco abierto desde el buscador | 30 s → cierra todo; pared del buscador 60 s | `RocolaOs.BuscadorMas.cs:1-12` |

---------------------------------------------------------------------------------------------------------------------------

## 2. LO DE SPOTIFY EN EL BUSCADOR

### 2.1 Qué se le pregunta a Spotify EXACTAMENTE

| Para qué | Petición | Peticiones | Dónde |
|---|---|---|---|
| El buscador | `GET /v1/search?q=<Uri.EscapeDataString(clave)>&type=track,album,artist&limit=10&market=MX` | **1** por consulta | `SCA:427` |
| Abrir un disco | `GET /v1/albums/{id}?market=MX` (+ `/albums/{id}/tracks?limit=50&offset=N` si > 50) | 1 (o más) | `SCA:447`, `SCA:623` |
| Disco de un artista (pared) | `GET /v1/artists/{id}/albums?include_groups=album,single&limit=10&offset=N&market=MX` | 1 por 10 | `SCA:20`, `SCA:639` |
| «Todos los discos de…» | `GET /v1/search?q=<escrito>&type=album&limit=10&offset=N&market=MX` (hasta offset 1000) | 1 por 10 | `SCA:641`, `SCA:90` |
| «Canciones de ARTISTA» y «LAS MEJORES…» | `GET /v1/search?q=artist:"NOMBRE"&type=track&limit=10&offset=N&market=MX` | hasta 5 (50) / 3 (30) | `SCA:642`, `SCA:91`, `Mejores.cs:34` |
| Disco del catálogo sin id | `GET /v1/search?q=…&type=album&limit=5&market=MX` | 1 | `SCA:474` |
| Con cuenta | `/me/tracks`, `/me/albums`, `/me/playlists`, `/me/top/tracks?limit=40`, `/me/player/recently-played?limit=40` | por sesión | `SCA:494-552` |

- **`q=` es lo escrito tal cual**, solo `RocolaOsSpotifyCatalogoClave`: recorta, colapsa espacios y pasa a minúsculas; **conserva acentos**
  (`SC:253-265`). No usa `artist:`/`track:`/`album:` para el buscador libre.
- `limit=10` es el tope de Spotify en modo desarrollo (`FASE11_catalogo.md:34-36`); `market=MX` (configurable `mercado=`, `SCA:9-10`).
- **Mínimo 3 letras** (`SC:192`: `q.Length < 3`) y llave de la API presente. Con menos, no se pregunta y se muestra lo local.
- **Debounce:** `NoAntesDe = ahora + 650 ms` (`SCA:87`, `SCA:218`); una sola búsqueda pendiente (la última reemplaza a la anterior:
  `busquedaPendiente`, `SCA:219`). Si lo escrito ya está en el disco (`rocola_spotify_cache/`), el hilo del catálogo le quita la espera
  (`Perezosa`, `SCA:217`, `SCA:420-422`). Ojo: la cuenta de 650 ms empieza en `RecomputeResults`, o sea **después** de los 220 ms del posado.
- Llave: client credentials (app del dueño, `client_id`/`client_secret`), renovada 60 s antes de vencer (`SCA:13-14`, `SCA:871-872`); 401 →
  otra llave y 1 reintento; 5xx/sin red → 1 reintento al segundo (`SCA:34-37`).

### 2.2 Cachés

| Capa | Clave | Caducidad / topes | Dónde |
|---|---|---|---|
| Memoria, búsquedas | `MotorBusqueda.Normaliza(q)` (sin acentos ni signos; «Beyoncé»=«beyonce») | tope **300** búsquedas, 500 discos, 500 páginas; sin caducidad en la sesión | `SCA:122-126` |
| Disco `rocola_spotify_cache/` (en `ROCOLA_IA_DATOS`, nunca en datos.img) | un archivo por clave (hash), primera línea lleva la clave exacta | búsqueda **12 h**, «todos» 12 h, «canciones» 48 h, discos-de-artista 72 h, disco **30 días**; tope **48 MB** y **6000** archivos; sirve vencido hasta 7× si no hay red o hay 429 | `RocolaOs.SpotifyCatalogoMemoria.cs:36-58` |
| Reuso | solo coincidencia **exacta** de la clave normalizada (no hay reuso por prefijo: «met» y «meta» son dos peticiones) | | `SCA:210-213` (`BuscaYa`) |

### 2.3 Sin red, 429, sin llave

- 429 → `Frena` hasta el `Retry-After` (se guarda en /run y vale tras reabrir) (`SCA:26-33`, `SCA:150`). Sin pedir NADA mientras dura.
- Sin red: tras una excepción de red o timeout se recuerda 15 s, 30, 60… hasta 5 min; pide al instante «sin red» (`SCA:151-181`);
  `TopeEsperaMs = 6000`.
- En ambos casos el buscador muestra **solo lo local, sin esperar** (`SC:206-209`).
- Sin llave (`HayLlave` false) o `q.Length < 3`: `OlvidaBusqueda()` y lo local tal cual (`SC:192`).

### 2.4 Cómo se MEZCLA lo local con lo de Spotify (`SC:185-221`, `SC:312-363`)

Entrada: `res` = las ≤ 40 locales ya ordenadas (más lo de letras L1/L3 si aplica: g114). Salida = lista nueva `m`:

1. **Artistas de Spotify** (`SCP:112-135`, `RocolaOsSpotifyParedesArtistas`): de los artistas que Spotify devolvió (hasta 10), se descarta el
   que ya es TUYO (el mismo nombre normalizado, igualdad exacta `tuyos.Contains(nn)`, `SCP:122`) — ese se apunta como «pared unida» y no sale
   otra tarjeta — y entran **como máximo 3** de los demás, con esta regla (`SCP:130`):
   `casa = nn.Contains(q) || (esPrimero && (q.Contains(nn) || Distancia(nn, q, 2) <= 2))` donde `nn`=nombre del artista y `q`=lo escrito,
   ambos normalizados. O sea: el nombre del artista debe **contener lo escrito completo**; solo el PRIMER artista que devuelve Spotify
   tiene además tolerancia (que lo escrito lo contenga o esté a ≤ 2 ediciones, y la distancia exige longitudes de ≤ 64 y diferencia ≤ 2).
2. **Canciones de Spotify**: de las 10 devueltas se toman **hasta 8** en el orden de Spotify, saltando (a) las que ya estén en la lista
   (tarjetas de letras) y (b) las que son **la misma grabación que una canción TUYA que ya está en `res`** (`SC:286-310`,
   `RocolaOs.SpotifyRepetida.cs`: pareja de la sustitución o título base + marcas de versión + artista principal + duración a 3 s)
   (`SC:325-332`). **No hay ningún filtro que exija que lo escrito aparezca en el título/artista de la canción de Spotify**; solo se confía
   en la relevancia de Spotify y se quitan repetidas.
3. **Discos de Spotify**: hasta **3**, en el orden de Spotify, sin filtro de texto (`SC:335-341`).
4. **«Todos los discos de «lo escrito»»**: una tarjeta de disco más, si Spotify devolvió algún disco (`SC:343-345`, `SCP:244-262`).
5. **Colocación** (`SC:346-362`): `lideres` = cuántas tarjetas de ARTISTA tuyo van al principio de `res`; `arriba = min(8, res.Count)`.
   - Los artistas de Spotify van **justo después de tus artistas líderes** (si no hay, arriba del todo).
   - Canciones + discos + «Todos» de Spotify entran **detrás de las primeras 8 locales** (índices 8, 9, 10…); el resto de lo local queda después.
   - Al final se recorta a 40 al dibujar (`CartasMax`, `BPG:277`, `BPG:437`): lo local sobrante (peor puntuado) es lo que se cae.

**Consecuencia geométrica (1.6):** la tarjeta del índice 8 es la primera de Spotify. A 1024×768 hay 5 filas (índices 0-9 visibles: Spotify
asoma en la 5.ª fila). A **1920×1080 hay 4 filas (0-7): la primera tarjeta de Spotify queda por debajo del pliegue** y hay que bajar para verla
(salvo que se hayan insertado artistas de Spotify antes).

**Selección mientras llega Spotify:** `RocolaOsSpotifyCatalogoPoneResultados` conserva la tarjeta elegida si sigue en la lista nueva
(`SC:238-251`).

### 2.5 La tarjeta «BUSCANDO / Cargando…» y las esperas

- Con el buscador de portadas (`searchOverlay.Nuevo`), si no hay 429 ni «sin red»: `rocolaOsSpEspera = true` y `Results` pasa a una lista
  **vacía** propia (`RocolaOsListaEspera`), sin enseñar «Sin resultados» (g269) y con la casilla diciendo «Buscando…» (g270)
  (`SC:195-220`, `BPG:1146`, `BPG:870`). Con el buscador de siempre se sigue viendo lo de antes (`SC:204`, `!anillo`).
- Un reloj de 2000 ms (`RocolaOsSpEsperaMs`) suelta lo local si Spotify no contestó (`SC:56`, `SC:211-220`); si falla antes, lo local al
  instante (`SC:268-276`). Si Spotify llega después de los 2 s, se vuelve a mezclar (`RocolaOsSpotifyCatalogoLlegoBusqueda`, `SC:267-282`).
- Tarjeta de carga (pieza 3): aparece a los 150 ms (fundido 150 ms), 30 cuadros/s, 30 % más ancha que una tarjeta, centrada en la 1.ª fila,
  anillo + «BUSCANDO» / «Cargando…» / «En tu música y en Spotify» (`RocolaOs.BuscadorCargando.cs`).
- Resultado práctico de los tiempos (lo escrito → resultado visible): `220 ms (posado) + 650 ms (debounce) + latencia de red`, con la lista
  local OCULTA todo ese rato; con red lenta hasta 2 s.

### 2.6 Qué campos devuelve hoy la API y cuáles el programa lee

Leídos (`SCA:1043-1110`): pista → `id`, `uri`, `name`, `artists[].name/id`, `duration_ms`, `track_number`, `is_playable` (false = se descarta),
`is_local` (true = se descarta), `type` (debe ser track), `album{name,id,uri,images}`; disco → `id`, `uri`, `name`, `artists`, `images`,
`total_tracks`, `album_type` **no se lee**; artista → `id`, `uri`, `name`, `images`. Portada: la imagen más cercana a 300 px (`SCA:1030-1042`).

**No se leen/no existen hoy:** `popularity`, `followers`, `genres`, `label`, `available_markets` (quitados por Spotify en feb-2026,
`FASE11_catalogo.md:38`), `explicit` y `external_ids.isrc` (el ISRC solo se busca aparte con `isrc:` para la sustitución, `RocolaOs.CalidadApi.cs`;
la búsqueda libre no lo parsea), `preview_url`, `release_date`.
`/artists/{id}/top-tracks`: **eliminado de la API** (feb-2026) y **no hay ninguna llamada en rocola-xp** (`grep top-tracks|top_tracks` en
`Codigo/` y `RocolaOs/` → 0 coincidencias; solo `Motor/Spotify.cs:557`, el programa retirado, y la doc `FASE11_catalogo.md:38`).

### 2.7 Archivos de Spotify en el buscador (qué hace cada uno)

| Archivo | Para qué | Líneas clave |
|---|---|---|
| `SC` (1088 l.) | mezcla, espera, elegir, portadas, letra ♫, miniaturas | g40 `:185`, g41 `:364`, mezcla `:312`, repetidas `:286` |
| `SCA` (1177 l.) | cliente web: cola de 1 petición, llaves, 429, sin red, parseo | `:87`, `:214-225`, `:410-440`, `:1043-1110` |
| `SCP` (832 l.) | paredes del buscador (artista, unida, todos), REGRESAR | `:112`, `:208`, `:346`, `:518`, `:593-660` |
| `RocolaOs.SpotifyCatalogoMemoria.cs` (367 l.) | caché en disco | `:36-58` |
| `RocolaOs.SpotifyEdiciones.cs` (145 l.) | ediciones repetidas («Remastered», «Deluxe») y filtro de «Canciones de» | `:129-145` |
| `RocolaOs.SpotifyRepetida.cs` (78 l.) | misma grabación tuya/Spotify | |
| `RocolaOs.BuscadorCargando.cs` (115 l.) | anillo de carga | |
| `RocolaOs.BuscadorMas.cs` (80 l.), `BuscadorSinAnidar.cs` (26 l.) | cierres por inactividad; ni buscador ni asistente dentro del buscador | g248-g249, g279-g280 |
| `RocolaOs.Mejores.cs` (318), `MejoresCaja.cs` (93) | «LAS MEJORES CANCIONES DE…» | g400-g410 |
| `RocolaOs.ParedLetrero.cs` (155) | quita BUSCAR/AYUDA de las paredes del buscador y pone «REGRESAR AL BUSCADOR» | g240-g245, g262-g263 |

Ganchos del buscador (de `RocolaOs/GANCHOS.tsv`): g40 `FBib:2857`, g41 `FBib:2901`, g114/g115 `FBib:2856/2902` (letras), g55/g56 `BPG:146/198`
(atajos Spotify), g266-g270 `BPG:793/833/863/1146/870` (anillo), g400-g410 `BPG:134/190/885/907/861/1253/759/760` y `FB:636/780` (mejores),
g44/g45/g46/g47/g49/g51 `FBib` (letra ♫ y paredes), g57 `Form1.cs:2119`.

---------------------------------------------------------------------------------------------------------------------------

## 3. LAS PAREDES DEL BUSCADOR («pared de discos virtual/temporal»)

### 3.1 Qué casillas y en qué orden (`RocolaOsSpotifyRecompone`, `SCP:518-571`)

La pared es la rejilla de XP (18 casillas por página) sobre una «letra» interna `♪` que no está en la barra (`SCP:41`). Orden:

| Pared | Orden de casillas |
|---|---|
| **Artista solo de Spotify** (`ParedArtista`) | 1.ª «Canciones de ARTISTA» → sus discos y sencillos de Spotify (bloques de 10, `include_groups=album,single`), sin ediciones repetidas |
| **Pared unida** (tu artista que Spotify también tiene) | **tus discos primero** (orden de XP) → «Canciones de ARTISTA» → los discos de Spotify que NO tienes (se excluyen por nombre de disco y por «clave de edición») (`SCP:520-522`) |
| **Artista tuyo que Spotify no conoce** | solo tus discos, sin pedir nada, sin icono de Spotify (`SCP:213-218`, `RocolaOsSpotifyParedTuyos`) |
| **«Todos los discos de «x»»** (`ParedTodos`) | los discos de `search type=album` de 10 en 10 (hasta 1000), sin la casilla de canciones |

Importante para la idea del disco dorado: en la pared unida «Canciones de ARTISTA» **no es la primera casilla** (van tus discos antes);
solo lo es en la pared de un artista solo de Spotify.

### 3.2 De dónde salen las canciones de «Canciones de ARTISTA»

- `RocolaOsSpotifyCancionesAlbum` (`SCP:597-610`): crea un `Album` de XP con `Name = "Canciones de " + nombre`, `Artist = nombre`,
  carpeta `/::SPOTIFY::/canciones:<idArtista>`, `Letter = ♫`; su portada es **la foto del artista** (`PortadaUrl` del artista en la búsqueda),
  guardada como `artista-<id>` (`SCP:604`). Rótulo en la pared: el de XP `AlbumLabel` = «Artista - Nombre» (`FBib:1589-1593`) → «Nombre - Canciones de Nombre».
- Petición: `GET /v1/search?q=artist:"NOMBRE"&type=track&limit=10&offset=N&market=MX` (`SCA:642`), **en el orden de relevancia que da Spotify**
  (no hay orden por popularidad: el campo ya no existe). Se piden al **entrar** a la casilla, de 10 en 10, hasta **50** (5 peticiones),
  mientras se esté dentro (`SCP:617-632`, `TopeCanciones = 50`, `SCA:91`). Si la casilla se queda elegida 1-2 s en la pared se adelanta solo la 1.ª
  página (g52, `SCP:612-615`).
- Filtro «solo las de ese artista» (`SpotifyEdiciones.cs:129-145`, `EsDeArtista`): por **id de artista** entre los `artists[].id` de la pista; si
  no hay ids, por nombre normalizado igual a uno de los artistas o como palabra completa. Las filtradas se apuntan en la bitácora
  (`SCP:661-662`). Cada canción entra con ruta `spotify:track:ID#idArtista` para numerarla «NN Título» en la lista (`SCP:653-657`).
- Al elegir la casilla (`RocolaOsSpotifyParedesEntra`, `SCP:575-590`) se abre un **disco normal de XP** (panel de canciones) con esa lista;
  PONER una canción la pide a Spotify con crédito como cualquier canción de Spotify (`RocolaOsSpotifyCatalogoPide`, `SC:554`).

### 3.3 «LAS MEJORES CANCIONES DE…» (`RocolaOs.Mejores.cs`, `MejoresCaja.cs`, g400-g410)

- **Qué es** (`Mejores.cs:1-31`): el PRIMER chip de la fila de atajos del buscador (ámbar), «LAS MEJORES CANCIONES DE…»; al pulsarlo pone una
  **pastilla fija** delante de lo escrito en la casilla; el cliente teclea el artista. Con el prefijo y ≥ 2 letras, los resultados llevan de
  PRIMERA una tarjeta grande «LO MEJOR» («LAS MEJORES CANCIONES DE ARTISTA») con la portada del artista (`BPG:1253`, g408).
- **De dónde saca «las mejores»:** la misma petición `artist:"…" type=track` que «Canciones de ARTISTA», **hasta 30 canciones (3 peticiones)**
  (`Mejores.cs:34`, `Mejores.cs:223`), sin repetir la misma canción en otra edición. No son «las más populares»: son las primeras 30 que
  Spotify da para esa búsqueda por texto.
- **Qué abre:** un disco de XP dentro del buscador con TUS canciones de ese artista que estén entre las 30 PRIMERO (suenan desde tu MP3) y
  después las de Spotify; con créditos como todo (`Mejores.cs:21-24`). Tope de 200 tarjetas guardadas (`:36`).
- **Solapamiento:** sí. Misma petición, mismo orden y mismo filtro que «Canciones de ARTISTA»; difieren en (a) 30 vs 50 canciones, (b) entra
  por el buscador (chip + prefijo) vs por la pared del artista, (c) mezcla tus canciones primero. Comparten caché de página
  (`Mejores.cs:27`: «la misma de “Canciones de ARTISTA”… y de su memoria»).

### 3.4 Cómo se dibuja una casilla de la pared y qué brillo se podría reutilizar

- Casilla = cubo de portada + etiqueta horneados una vez en una textura por casilla: `PeekGpuCell` / `BakeSeparatedCell` (`Form1.Pared.cs:430-470`,
  `:490-505`); caché por `ClaveCasilla(a)` (`Pared.cs:494`, `:718`, `:795`). La pastilla del género la añade Rocola OS en la pared por géneros
  (`RocolaOs.ParedGeneros*.cs`) **(NO LEÍDO a fondo)**. El contorno de la casilla elegida: `contourSprite` (`Pared.cs:~505-515`).
- Brillos/halos existentes que se pueden reutilizar:
  1. **Halos de GPU como quads aditivos** `GpuPanel.UiGlow {Cx, Cy, R, Argb}` rellenados en `FillUiGlows` (`Form1.Video.cs:1398-1500`) y dibujados
     por `D3D9Star.DrawGlow(cx, cy, r, argb)` (`D3D9Star.cs:1064`). Ejemplos dorados ya existentes: el marcador TOP pulsante `Color.FromArgb(22+50p,
     255, 205, 90)` (`Form1.Video.cs:1483-1488`, `Form1.Vistas.cs:547-575`, `:677-710`), el letrero «MEJORADA» (dorado que respira,
     `Form1.Video.cs:~1497`), el aviso de atracción `(255,220,120)` (`Form1.Video.cs:1455-1463`). No hay hoy un halo por casilla de disco; habría
     que añadir uno en `FillUiGlows` con la posición de la casilla (la rejilla expone `BuildCubeState()`/`SelectedDiscRect`, `Form1.Sonido.cs:637-647`).
  2. **Resplandor por capas** `Resplandor(...)` del buscador (`BPG:555-575`, usado en tarjeta/tecla/caja elegidas, `BPG:639-672`) y `PegaQuieto`.
  3. Colores: ámbar `SonAmbar = (255,198,104)` (`Form1.Fondo.cs:878`), dorado del TOP `(255,200,40)`/`(255,228,130)` (`Form1.Vistas.cs:695-696`),
     fugaz dorada de festejo `RocolaOsColorFestejo` (`D3D9Star.cs:1395-1405`, solo cielo).
  4. Ya existe el concepto de **disco virtual «lo más sonado»** `Album.IsTop` (`FB:1592`), y su pastilla dorada es de la barra de letras, no de la casilla.
- La casilla «Canciones de ARTISTA» es un `Album` común: para distinguirla basta `rocolaOsSpCancionesDe.ContainsKey(a)` (`SCP:95`, `SCP:581`).

---------------------------------------------------------------------------------------------------------------------------

## 4. OTRAS FUENTES QUE EL BUSCADOR PODRÍA APROVECHAR

### 4.1 Catálogo abierto de la pared (`RocolaOs.ParedGenerosCatalogo.cs`, `sistema/catalogo/`)

- Formato (`ParedGenerosCatalogo.cs:6-14`, `sistema/catalogo/LEEME.md:18-26`): TSV en gzip; `A <nombre> <género> <fama 0..1 000 000> <id_spotify> <país> <w|m>` y,
  tras cada A, sus discos `D <nombre> <año> <id_spotify> <mbid_grupo> <portada 1|0> [marcas]`. **Solo artistas y discos: NO trae canciones.**
- Tamaño (`FASE11_pared-generos.md:73-75`, `:148`): 44 014 artistas y 182 418 discos (versión 20261114.3), **15,3 MB** sin comprimir en memoria
  (RSS 335 MB con el real frente a 206 MB sin la función); en disco `/rocola/disco/rocola-os/catalogo`. Se lee por letra (4 letras en memoria).
- ¿Se usa en el buscador? **No.** Ni `searchIndex` ni `RecomputeResults` lo leen. El único uso cercano es `RocolaOsSpotifyEnLaParedReal`
  (`SCP:242`) y está sin uso desde el 23-11 (comentario `SCP:224-228`).
- Dato aprovechable: `fama` (orden de relevancia por artista), `genero` (etiqueta de XP), `id_spotify` del artista (saltar la búsqueda
  de artista) y los discos con su `mbid`. **Por qué no sirve para «top canciones»:** no hay canciones ni popularidad por canción.

### 4.2 Lo más pedido

- **De hoy** (`rocola_noche.txt`): `nocheCuenta` por ruta (`AtraccionGpu.cs:222-246`), día de 8:00 a 8:00 (`ClaveNoche`); atajo «Lo más pedido hoy»
  usa `MasPedidasNoche` (`AtraccionGpu.cs:306-318`, `BPG:204-224`).
- **De la semana** (`rocola_semana.txt`, `RocolaOs.AtraccionSemana*.cs`): ventana móvil de 7 días, tope de 400 por día, solo para la atracción
  (`AtraccionSemana.cs:1-14`). El buscador NO la usa.
- **Histórico por canción/artista:** `songCounts` (ruta → veces) y `artistCounts` (`Form1.cs:239`, `FBib:27`, se suman en `Form1.Datos.cs:2031`).
  Existen en memoria y XP los guarda, pero el buscador no los lee (el `Popular()` del programa retirado hacía exactamente eso: ver 4.4).

### 4.3 Búsqueda por la letra y parejas de sustitución

- **L3** (`RocolaOs.Letras.cs:1-25`): repaso de fondo (nice 19, ~20 ms por archivo) del marco USLT de cada MP3; guarda **solo las palabras sueltas**
  normalizadas, distintas y ordenadas, sin vacías ni de 1 letra, en `rocola_letras_mp3.txt`. Índice palabra → rutas. En el buscador: **solo con
  frases de ≥ 4 palabras** (`PalabrasDeFrase = 4`) y acierto si ≥ 3 de ellas (no vacías) están en la letra; los metidos van **al final** de
  la lista de XP (`Letras.cs:387-426`, g114), hasta `RocolaOsLetrasMaxL3` = 20 (`Letras.cs:314`), sin repetir lo que XP ya dio. Como la lista local ya trae 40, estos
  casi nunca se ven cuando XP encontró 40 **(DUDA: depende de si `TomaMejores` ya llenó los 40; las de letras se añaden a `res` ANTES del corte de pantalla pero
  DESPUÉS de `TomaMejores`, así que la pantalla corta a 40 los últimos)**.
- **L1 Genius**: apagado de fábrica (`busca_letra=0`), decisión del dueño; sus tarjetas «NO ESTÁ EN LA ROCOLA» van delante (`Letras.cs:395-399`).
- **Parejas** (`rocola_spotify_pares.txt`, `RocolaOs.Calidad.cs:18`, `:46`): ruta del MP3 + tamaño + fecha + id de Spotify + ISRC + números, de la
  sustitución invisible por calidad; solo existen para canciones tuyas que suenan peor. Sirven para quitar repetidas (`SC:286-310`) pero cubren pocas canciones.

### 4.4 `sistema/rocola/Motor/` (programa retirado, solo referencia)

Existen `Motor/BuscadorFlexible.cs` (306 l.), `Motor/Acentos.cs` (31 l.), `Motor/Buscador.cs` y `Motor/BuscaLetras.cs`. Qué hacía `BuscadorFlexible.cs`
(petición del dueño del 7-11-2026, `BuscadorFlexible.cs:1-16`), una **segunda pasada** que rellenaba DEBAJO de lo exacto cuando este daba < 40:
1. Clave fonética del español (`Fonetica.De`, líneas ~36-100): b/v, s/c/z, ll/y, h muda, qu/k, ge/je, gue/gui, ch/sh→x, ph/f, ck, ps-, w→u, letras dobles.
2. Faltas por palabra: 1 letra en palabras de 4-6, 2 en las de ≥ 7; también contra el PRINCIPIO de una palabra (a medio escribir) (`ValorPalabra`, `Tolerancia`).
3. Palabras vacías que no se exigen (el, la, de, the, feat, remix, live… y su forma fonética) (`Vacias`).
4. Con ≥ 3 palabras bastan 2 de cada 3 (`hacen = (sig*2+2)/3`).
5. Pegadas o separadas («lacucaracha» = «La Cucaracha») por la clave sin espacios (`SinEspacios`).
6. El disco y el género de cada canción cuentan al 60 % (`palabrasMas`).
7. Índice de palabras fonéticas DISTINTAS (`IndicePalabras`, `palabrasDistintas`) con memoria por palabra buscada (`valoresDePalabra`, 256 máx.).
8. Precisión: con ≥ 2 palabras una debe casar bien (≥ 85) o todas ≥ 55; si lo exacto ya dio ≥ 5, solo lo ≥ 85 (sin faltas).
9. Puntos 100 a 700 (`sc = 100 + suma*5/sig − (sig−casan)*60`), siempre bajo lo exacto (800 +).
10. `Popular(si)`: a igualdad, hasta +150 puntos por `30·log2(1+veces pedida)` desde `songCounts`/`artistCounts` (artistas: pedidas del artista; discos: la mitad).
11. `Distancia(a,b,max)` Damerau con tope, usada también para «a dos letras» (`Distancia`, `ValorPalabra`).
12. `Acentos.cs`: tabla Latin-1/Latin extendido-A a letra base (para el modo sin ICU).

**¿Está algo de eso hoy en rocola-xp?** Búsqueda `Fonetica|Flexible|Levenshtein|BuscaFlexible|ValorPalabra|Popular(` en `Codigo/` y `RocolaOs/`:
solo hay (a) `RocolaOsSpotifyDistancia` (copia de `Distancia`, `SCP:278-307`, usada para el primer artista de Spotify y en Genius `RocolaOs.LetrasGenius.cs:310`),
(b) la «una errata» de `MotorBusqueda` (`MB:85-150`, que SOLO se intenta con 0 aciertos y palabras ≥ 4) y (c) los acentos por `UnicodeXp.FormaD`
(`FBib:1716`, `MB:49`). **Fonética, vacías, 2 de 3, pegadas/separadas, índice de palabras, disco/género y «lo más pedido» NO están.**

---------------------------------------------------------------------------------------------------------------------------

## 5. LAS PRUEBAS Y EL ASISTENTE

### 5.1 `Pruebas/RocolaOs/catalogo/prueba.sh` (885 líneas) — la rocola entera fuera de pantalla

- Corre con datos inventados (`DATOS0`, los de las ventanas) y la **API de Spotify FALSA** (`ApiFalsa/Program.cs`, `127.0.0.1`: artistas/discos/canciones
  de mentira, `limit` ≤ 10 como la real, `search` con `offset` y con `artist:"..."`, `album:"..." artist:"..."`, artistas que «contienen lo escrito
  o están a dos letras y detrás uno sin relación», «Orquesta Interminable» con 60 canciones, «Banda Interminable» con 40 discos, «Otra Banda»
  presente en los datos de XP) y el **Soloist falso** (`Pruebas/RocolaOs/spotify-xp/SoloistFalso`).
- Cómo escribe: `ROCOLA_PULSA="seg:codigo,seg:codigo"` con códigos de Windows (`prueba.sh:~121-124`): `BASE="7:67,8:27+38"` (moneda a los 7 s, abre el buscador
  con REGRESAR+ARRIBA a los 8 s); `escribe S palabra` manda una letra cada 0,25 s (letras = ASCII − 32); `escribe2` admite espacios y cifras;
  `derechas S N` manda N flechas DER cada 0,15 s. Arriba=38, abajo=40, izq=37, der=39, poner=13, regresar=27, moneda=67. Capturas con
  `ROCOLA_CAPTURA="seg:ruta.png"`.
- Escenas (líneas de `case`): `apagado|cero` `:~154`, `busca` `:165`, `mezcla` `:186`, `disco` `:194`, `artista` `:207`, `fallos` `:218`, `cuenta` `:235`, `suena` `:247`,
  `llavemala` `:260`, `reabre` `:274`, `sinred` `:290`, `colgada` `:306`, `sinsesion` `:327`, `pared` `:335`, `canciones` `:366`, `todos` `:378`, `unida` `:391`,
  `siempre` `:408`, `atajos` `:455`, `mantenido` `:490`, `tiempo` `:505`, `hojea` `:521`, `sinllave` `:558`, `ayuda` `:575`, `miente` `:592`, `portadas` `:606`,
  `inactivo` `:621`, `cargando` `:648`, `recorte` `:664`, `sinanidar` `:681`, `repetidas` `:708`, `ediciones` `:728`, `teclea` `:746`, `memoria` `:755`,
  `hoja` `:783`, `mejores` `:797`, `mejoresn` `:830`, `mejoresteclas` `:845`, `sinmejores` `:866`. Lista por defecto: `prueba.sh:42`.
- Datos: «inventad» (da el artista falso «Los Inventados» y «Tema Tema de Mentira»), «tema» (XP tiene «Tema 1..3» de «Otra Banda»), «mentira».
  Cuentan peticiones a la API falsa y miran la bitácora de cobros (`COBRADA`).
- Nota del propio script (`prueba.sh:~97-99`): `inactivo` y `sinanidar` corren con `cielo=0 fiestas=0 clima=0 vidrio=0 aurora_vibra=0` porque las nubes/copos
  hacen distintas las dos capturas.
- Las escenas dependen de que el buscador devuelva en ORDEN las tarjetas (p. ej. «las canciones son la 2.ª y la 3.ª»): un rediseño del orden
  rompe `busca`, `mezcla`, `disco`, `artista`, `mejores*`, `siempre`, `unida`, `todos`.

### 5.2 Otras pruebas que tocan el buscador

| Prueba | Qué toca |
|---|---|
| `Pruebas/VistasBuscadorPortadas/` (`BuscadorPortadas.cs`, `banco.sh`, `control.sh`) | arnés byte a byte de `BuscadorPortadasGpu.cs`: casilla vacía/llena, atajos, teclado con tecla elegida/BORRAR, tarjetas de los 4 tipos con y sin portada, resaltado, SONANDO/EN COLA, barrita de scroll (`BuscadorPortadas.cs:1-12`). **Cualquier cambio de dibujo exige actualizar la referencia** (la regla: «Codigo/ solo con ganchos»). |
| `Pruebas/VistasBuscador/` | el buscador de siempre |
| `Pruebas/RocolaOs/asistente/prueba.sh` | las guías de la estrella (incluye el buscador de Spotify) |
| `Pruebas/RocolaOs/letras/prueba.sh` | L1/L3: escenas `orden :104`, `l3 :167`, `tres :189`, `apagado|cero :198`, `genius|choque :215`, `sinllave :251`, `suena :260`; datos `datos.json`, `hazmp3.py`, `falso.py` |
| `Pruebas/RocolaOs/spotify-xp/prueba.sh` | núcleo de pedidas (no el buscador, pero `catalogo` lo usa) |
| `Pruebas/RocolaOs/atraccion-semana` | lo más pedido de la semana |
| `Pruebas/RocolaOs/ganchos.py` | verifica los ganchos g1-g6xx (si se tocan líneas de `Codigo/` hay que mover/añadir ganchos) |

### 5.3 El asistente estrella y el buscador

- XP (`Codigo/AsistenteGuiaRocola.cs`): pasos `PasoAbreBuscador` («Mantén el botón ROJO y pulsa la flecha de ARRIBA»), `PasoEscribe` («Elige cada letra con las
  flechas y VERDE (o escribe con el teclado). Luego ve con las flechas hasta tu canción»), `PasoResultado`, `PasoCierraBuscador` (`:232-240`). La estrella
  **señala** zonas del buscador con `ZonaGuia(0|1|2)` = caja, teclado, tarjeta elegida o zona de resultados (`:194-219`).
- Rocola OS (`RocolaOs/RocolaOs.Asistente.cs`, `AsistentePinta.cs`): la cuarta opción «Canciones de Spotify» y tres guías (`:5-8`, pasos 40-47
  `:32-33`) que explican: buscar y pedir una canción de Spotify, lo que hace cada tarjeta (disco, artista solo de Spotify, tu artista con pared unida,
  «Todos los discos de»), y «Canciones de» en la primera casilla de la pared (`:12`). **Si se añaden autocompletado/corrección debajo del teclado o
  se cambian las tarjetas, hay que poner al día: el texto del paso «Escribe el nombre», `ZonaGuia(1)` (que señalaría el teclado entero) y las guías de Spotify.**
- El asistente no se abre dentro del buscador ni de sus paredes (g279/g280, `RocolaOs.BuscadorSinAnidar.cs`).

---------------------------------------------------------------------------------------------------------------------------

## 6. POR QUÉ SE SIENTE TORPE (hipótesis con pruebas en el código)

Ordenadas de más a menos probable de afectar al dueño. Cada una cita la regla; lo marcado **(DUDA)** necesita medirse.

**H1. Con el buscador de portadas, lo LOCAL desaparece mientras se espera a Spotify.**
`SC:195-220`: si hay llave, ≥ 3 letras, no hay 429 ni «sin red» y lo escrito no está en memoria, `Results` se cambia por una lista **vacía** (el anillo
de `RocolaOs.BuscadorCargando.cs`) hasta que llega Spotify o pasan 2000 ms (`SC:56`). Tiempo muerto típico: 220 ms (posado) + 650 ms (debounce) +
latencia HTTP, o sea **≈ 0,9 s a 2 s sin ver nada**, **en cada letra** que se asienta (con los botones el cliente tarda ~1 s entre letras, así que
casi cada letra vuelve a vaciar la lista). Con la casilla de siempre (no `Nuevo`) se sigue viendo lo de antes (`SC:204`).

**H2. El debounce se suma al del posado.** La cuenta de 650 ms (`SCA:87`, `SCA:218`) empieza cuando `RecomputeResults` ya corrió (220 ms después de
la última tecla, `FBib:2603`). Con teclado en pantalla casi siempre se posa en el acto (≥ 220 ms entre letras), así que el total es ~650 ms + red.

**H3. Spotify recibe lo escrito tal cual y la respuesta solo se usa de a 8/3 sin reordenar.** `q=` libre (`SCA:427`), `limit=10` por tipo (`SCA:427`); se toman 8
canciones y 3 discos en el orden de Spotify (`SC:325`, `SC:337`). No hay `artist:`/`track:` para frases con dos intenciones («frank sinatra my way»),
no se pide una segunda página, y lo de Spotify no se re-puntúa con el mismo criterio que lo local (no hay ninguna comparación de lo escrito con su título/artista).

**H4. Lo de Spotify va DEBAJO de 8 locales aunque sean irrelevantes (y a 1920 queda bajo el pliegue).** `SC:346-362`: Spotify entra tras el índice 8; a 1920×1080
se ven 8 tarjetas (4 filas × 2) (sección 1.6), así que **la 1.ª de Spotify solo se ve bajando**. Los locales que ocupan 0-7 pueden ser coincidencias flojas (p. ej.
«2000 − pos» de una subcadena dentro del título).

**H5. La coincidencia local es subcadena en la clave «artista título», sin prefijo de palabra ni jerarquía.** `FBib:2714-2751`: «ana» puntúa igual de bien dentro de «Banana»
(2000) que como palabra (4000−pos, solo algo más). Con una letra o dos casi todo el índice casa (la máscara no descarta nada, `FBib:2779-2783`); el orden entre empates de puntos es
**la longitud de la clave** (`6000 − len`, `FBib:2718`) y luego tipo y nombre (`FBib:2863-2868`): ganan títulos cortos, no los pedidos.

**H6. Sin «lo más pedido» en el orden.** `ComparaHit` no mira `songCounts` (`FBib:2863-2868`); el programa retirado sí (`Motor/BuscadorFlexible.cs`, `Popular`). Un hit conocido y un tema
raro con el mismo prefijo empatan en puntos y gana el de clave más corta.

**H7. La tolerancia a errores es mínima y solo si NO hay nada literal.** `FBib:2819`: `matches.Count == 0`; una sola errata, palabra de ≥ 4 letras, y de UNA sola palabra
(`MB:135-150`, `corrected`). Si algo casa literalmente (aunque sea basura) nunca se intenta corregir; «bicente» (b/v), «shakira»/«chakira», «yorar»/«llorar», «kiero» no se encuentran
(sin fonética). Dos erratas o dos palabras mal escritas: 0 resultados.

**H8. Palabras de relleno SÍ se exigen.** `FBib:2735-2748`: con ≥ 2 palabras TODAS deben aparecer; «la», «de», «the», «feat» cuentan. «cucaracha la» da lo mismo, pero «los tigres del
norte» no encuentra «Tigres del Norte» si falta «los» en la clave. Tampoco hay «2 de cada 3».

**H9. Pegadas/separadas no se unifican.** La clave conserva espacios (`FBib:1695`), así que «lacucaracha» no encuentra «La Cucaracha» (y «ac dc» no encuentra «ACDC»; los signos pasan
a espacio: «AC/DC» = «ac dc»).

**H10. El nombre del disco y el género no cuentan para las canciones.** `FBib:1690-1695`: la clave de una canción es solo artista + título. «cumbia» no trae las cumbias; escribir el
disco no trae sus canciones (sí trae el disco).

**H11. Los artistas de Spotify solo salen si su nombre CONTIENE lo escrito.** `SCP:130`: `nn.Contains(q)`; solo el primero que da Spotify tiene tolerancia (a ≤ 2 ediciones, longitud ≤ 64).
«frnk sinatra» no muestra «Frank Sinatra»; «sinatra frank» tampoco. Además tu artista solo se reconoce por **igualdad exacta normalizada** (`SCP:122`): tu «Beatles» y el «The Beatles»
de Spotify serían dos tarjetas distintas (hipótesis; no probada).

**H12. Mínimo de 3 letras y una petición por consulta exacta.** `SC:192`, `SCA:210-213`: con 1-2 letras Spotify no se consulta; «met»→«meta»→«metal» son tres búsquedas independientes; no se
reaprovecha la respuesta de un prefijo (aunque la API devuelve ya hits completos para «met»).

**H13. El tope de 40 y el de 10 por tipo.** `FBib:2835`, `BPG:277`, `SCA:427`: Spotify solo da 10 por tipo (límite del modo desarrollo). De esos 10 se pueden meter 8+3, y los
tuyos ya ocupan 40: lo que llega queda entre las posiciones 9 y ~20, con lo más local lejos por detrás.

**H14. Spotify se pide con `market=MX` y texto libre, pero los resultados no se filtran por «de verdad es lo que escribió».** Solo se descartan las repetidas con tu música
(`SC:286-310`); si Spotify devuelve «relacionados» (como hace con artistas, `Pruebas/.../ApiFalsa/Program.cs:14`), las 8 canciones pueden no tener que ver con lo escrito
y desplazan lo local relevante (se ven antes que locales del índice ≥ 8).

**H15. El teclado sin signos ni acentos y sin atajos de edición.** `FB:562-580`: no hay `'`, `-`, `.`, `&`, `,`, ni acentos; REGRESAR borra de uno en uno (`Form1.cs:2119`); para pasar de «A» a
«P» con los botones hay que recorrer filas/columnas (cada flecha ≥ 40 ms, `Form1.cs:514`). Esto justifica el autocompletado/corrección, pero hoy no hay sugerencias: lo único que reduce
pulsaciones es el atajo «Buscaste: …» (2 últimas búsquedas, `BPG:156-183`).

**H16. Varias fuentes mezclan sus propios orden y topes sin una puntuación común.** Local por puntos (`FBib`), Spotify por orden de la API (`SC:325-341`), artistas de Spotify por
regla propia (`SCP:130`), letras L3 al final (`Letras.cs:402-426`), mejores arriba (`Mejores.cs:1-31`). No existe una función única de «relevancia» comparable entre ellas.

**H17. La pared del artista y «LAS MEJORES» dependen del orden por relevancia de `artist:"…"` y no de popularidad (que ya no existe).** `SCA:642`: «Canciones de ARTISTA» y
«LAS MEJORES CANCIONES DE» (`Mejores.cs:15`) son las primeras 50/30 de una búsqueda por texto filtradas por `artists[].id`; no son «las top». Para un artista con mucho catálogo la primera
página puede traer remixes, versiones o tributos (los filtros por id dejan pasar solo las suyas, pero no las ordenan por fama). **El campo `popularity` y `top-tracks` ya no se pueden pedir**
(`FASE11_catalogo.md:38`), así que el disco «top canciones del artista según Spotify» no se puede construir con la API actual; habría que usar `rocola_semana.txt`/`songCounts`
(lo que la ROCOLA ha oído), `fama` del catálogo (por artista, no por canción), o aceptar el orden de relevancia de `search`.

**H18. Debounce y caché por clave exacta + 2 s de tope fijo, pero no hay streaming.** La lista se rehace entera al llegar Spotify (`SC:238-251`): todas las tarjetas «entran» otra vez
(animación escalonada de 240 ms/60 ms, `BPG:278-279`), lo que se percibe como que «se mueve todo»; el 23-11-2026 el dueño ya lo pidió y la respuesta fue ocultar lo local (H1).

---------------------------------------------------------------------------------------------------------------------------

## APÉNDICE A. Mapa de funciones (para localizar rápido)

| Función | Archivo:línea |
|---|---|
| `RecomputeResults` | `FBib:2753` |
| `Score` | `FBib:2714` |
| `MarcaLetras` | `FBib:2696` |
| `ComparaHit`, `TomaMejores` | `FBib:2863`, `FBib:2873` |
| `ChooseSearchResult` | `FBib:2899` |
| `BuildSearchIndex`, `TramoDeClaves` | `FBib:1599`, `FBib:1685` |
| `OpenSearch`, `CloseSearch`, `SearchOverlayRect` | `FBib:2634`, `2666`, `2626` |
| `AlTeclearBusqueda`, `PosarMs` | `FBib:2612`, `2603` |
| `SearchOverlay.MoveSel` (siempre) / `MoveSelNuevo` (portadas) | `FB:711` / `BPG:1501` |
| `Reparto` (geometría) | `BPG:355` |
| `LayoutKeysNuevo`, `MideAtajos`, `CartaRect`, `AjustaScroll` | `BPG:385`, `411`, `429`, `439` |
| `RenderNuevo`, `DibujaAyudasNuevas` | `BPG:697`, `765` |
| `PiezaVivaNueva` (piezas chicas 0-4) | `BPG:788` |
| `DatosCarta` (qué dice cada tarjeta) | `BPG:1238` |
| `ArmaAtajos`, `UsaAtajo` | `BPG:132`, `186` |
| `RocolaOsSpotifyCatalogoResultados` (g40), `…Mezcla`, `…Elige` (g41) | `SC:185`, `312`, `364` |
| `RocolaOsSpotifyCatalogoApi.Busca`, `Atiende` | `SCA:214`, `~410` |
| `RocolaOsSpotifyParedesArtistas` | `SCP:112` |
| `RocolaOsSpotifyRecompone` | `SCP:518` |
| `RocolaOsSpotifyCancionesAlbum`, `…CancionesSigue`, `…LlegaronCanciones` | `SCP:597`, `617`, `632` |
| `RocolaOsSpotifyEdiciones.EsDeArtista` | `RocolaOs.SpotifyEdiciones.cs:129` |
| `RocolaOsMejoresAtajo`, `…Alterna`, `…Latido` | `Mejores.cs:57`, `:68`, `:89` |

## APÉNDICE B. Lo que NO pude comprobar

- Dónde cae exactamente el «aviso claro» (`AvisoEnBuscador` → `HorneaAviso`) respecto al hueco bajo el teclado; si pisa esa zona (sección 1.6, b).
- Cómo se dibuja el contorno de la casilla seleccionada de la pared y la pastilla del género (se leyeron solo las rutas de caché y de hornos: `Form1.Pared.cs:430-515`).
- Latencias reales de la API (red del bar): los números de H1/H2 son los de las constantes del código, no medidos.
- No ejecuté la rocola ni las pruebas; la geometría de 1.6 es una transcripción de `Reparto()`.
- El detalle de `RocolaOsMejoresPrimera` (`Mejores.cs:118`) y del cuerpo de `Mejores.cs` posterior a la línea 110 no los leí; lo que digo de «LAS MEJORES» sale de su cabecera (`Mejores.cs:1-31`) y de las líneas leídas.
- Lo marcado con `~` en `SCP`/`Form1.Pared.cs` es aproximado.
