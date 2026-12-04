# Fase 11, Spotify: el catálogo y las pantallas (grupo «catalogo»)

Trabajo urgente del 14-11-2026 (el cumpleaños es esta semana, en el bar). El dueño decidió: «Lo de Spotify será todo en la rocola, nada
en el celular». Este grupo hace que lo de Spotify **se busque, se vea y se pida EN LA ROCOLA**, con el aspecto de XP (regla R8), usando
la API web de Spotify con la **app propia del dueño** (I7) y pidiendo por **I6** (el núcleo, grupo «spotify-xp», va en paralelo).

Rama `fase11-catalogo` (base `fase11-andamio`). Archivos: `RocolaOs/RocolaOs.SpotifyCatalogo*.cs`, los ganchos g40-g50 en `Codigo/`,
sus líneas en `RocolaOs/GANCHOS.tsv` y `Pruebas/RocolaOs/catalogo/`.

## 1. Lo que hace

| Pantalla | Qué se ve (todo con lo que XP ya dibuja) | Peticiones a la API |
|---|---|---|
| El buscador | Debajo de las primeras 8 de XP, hasta 8 canciones, 3 discos y 2 artistas de Spotify como **tarjetas de XP** (CANCIÓN / ÁLBUM / ARTISTA, su portada, su cubo); luego el resto de XP. Elegir una canción la **pide** (I6), sin cerrar el buscador, como XP. Elegir un disco lo **abre** en la vista de disco de XP (la portada sale del cubo del buscador, como XP). Elegir un artista lleva a **sus discos** en la letra de Spotify, como XP lleva a los de un artista a su letra. | 1 por consulta, a los 300 ms de dejar de escribir; lo ya contestado sale de memoria |
| La vista de disco | La de XP: la portada en el cubo, la lista «NN Título», PONER pide por I6 | 1 (el disco con sus canciones; 2 si tiene más de 50) |
| La pared | Una letra más al final de la barra: **♫** (U+266B, del juego de símbolos de Windows XP, WGL4); la cabecera dice **SPOTIFY** (como «VIDEOS» o «LO MAS SONADO»). Lleva lo de la cuenta (si hay `refresh_token`: «Tus favoritas» como un disco, tus discos guardados y tus listas propias) y los discos abiertos o pedidos en esta sesión (hasta 40, el más reciente primero). REGRESAR+izquierda/derecha también llega a ella. | 0 (lo de la cuenta: 3 una vez por sesión) |
| Las portadas | Las de XP: se bajan al salir en pantalla a `/run/rocola-xp/spotify/portadas/<id>.jpg` (en memoria), y su miniatura a `/run/rocola-xp/spotify/miniaturas` (gancho g43); la previa de 32 px no va a `previews32-v1.bin` (g50). **Nada de Spotify al disco.** | 0 a la API (vienen del servidor de imágenes) |

Lo de Spotify **no entra en la biblioteca de XP** (`albums`, `byLetter`, `searchIndex`, `rocola_biblioteca.txt`): son `Album` y `Track`
de XP que viven en `RocolaOs.SpotifyCatalogo.cs`, con la carpeta `/::SPOTIFY::/<tipo>:<id>` (absoluta y sin palabras: XP adivina el género por el nombre de la carpeta y de la de encima) y la ruta `spotify:track:<id>` (la `Uri` de I6),
y entran a XP solo por los ganchos y por I6. Un resultado de Spotify elegido **no** pasa a los atajos «Buscaste:» de XP (no se guarda).

**Sin el modo** (`spotify=0`, de fábrica, o sin `ROCOLA_OS`) cada gancho devuelve lo de XP tal cual: ni letra, ni resultados, ni una sola
petición a la red (comprobado: escenas `apagado` y `cero`, 0 peticiones).

Si Soloist no tiene sesión (`RocolaOsSpotifyListo` falso), elegir una de Spotify **no pide ni cobra nada** y sale el aviso que XP ya tiene
«Espera un momento y vuelve a intentarlo» (y la bitácora lo dice). Si un disco o un artista no llega (sin red, 429, 5xx), el mismo aviso.

## 2. La API web: qué rutas y por qué (documentación oficial leída el 14-11-2026)

Leída con curl en developer.spotify.com/documentation/web-api (copias en `/root/rocola-trabajo/fase11/catalogo/docs`): referencia de
search, albums, artists, playlists y me; tutoriales de client credentials, PKCE y refresco; conceptos de llaves, cuotas y límites; la guía
de migración de febrero de 2026 y los cambios de marzo, mayo y julio de 2026. Lo que importa:

- **Modo desarrollo** (la app del dueño): el dueño con Premium, hasta 5 usuarios; la **cuota es por cuenta de desarrollador** (julio de
  2026: todas sus apps comparten cubeta) y al pasarse da **429** con `reason: QUOTA_EXCEEDED` (bloqueos de horas, según lo reportado).
- **Búsqueda**: `limit` máximo **10** (de fábrica 5). Se pide `type=track,album,artist&limit=10` en **una** petición.
- **Quitado en febrero de 2026**: `GET /albums?ids=`, `/tracks?ids=`, `/artists?ids=` (en lote), `/artists/{id}/top-tracks`,
  `/browse/*`, `/users/{id}/playlists`, los campos `popularity`, `followers`, `label`, `available_markets`; `/playlists/{id}/tracks` pasa a
  **`/playlists/{id}/items`** (y cada renglón trae la canción en `item`, no en `track`), y **solo para listas propias o colaborativas**
  (las de Spotify ya no dan sus canciones). `external_ids` volvió en marzo.
- `GET /artists/{id}/albums`: `limit` máximo **10**; se pide `include_groups=album,single`.
- `GET /albums/{id}` trae sus canciones (hasta 50): abrir un disco es **1** petición.
- **Client Credentials** (sin usuario): sirve para el catálogo (buscar, discos, artistas); hay que decir el país (`market=MX`).
- **PKCE** con `refresh_token` para lo del usuario (`/me/tracks`, `/me/albums`, `/me/playlists`); al renovar Spotify puede dar **otra**
  `refresh_token` (con PKCE la vieja deja de valer): se guarda encima, de un tirón y 0600. La autorización vence a los 6 meses.
- La llave de librespot (login5) da 429 a todo desde 12-2025: **no se usa**.

| Para qué | Ruta | Llave |
|---|---|---|
| La llave de la app | `POST accounts.spotify.com/api/token` `grant_type=client_credentials` (Basic id:secreto) | — |
| La llave de la cuenta | `POST .../api/token` `grant_type=refresh_token&refresh_token=..&client_id=..` **sin** `Authorization` (PKCE, como dice «Refreshing tokens»); si Spotify la rechaza, una vez con `Basic id:secreto` (por si se autorizó con «Authorization Code») | — |
| Buscar | `GET /v1/search?q=..&type=track,album,artist&limit=10&market=MX` | app |
| Abrir un disco | `GET /v1/albums/{id}?market=MX` (y `/albums/{id}/tracks?offset=50&limit=50` si tiene más de 50) | app |
| Los discos de un artista | `GET /v1/artists/{id}/albums?include_groups=album,single&limit=10&market=MX` | app |
| Tus favoritas | `GET /v1/me/tracks?limit=50&market=MX` | cuenta |
| Tus discos | `GET /v1/me/albums?limit=50&market=MX` | cuenta |
| Tus listas | `GET /v1/me/playlists?limit=50` (solo las propias o colaborativas) | cuenta |
| Abrir una lista propia | `GET /v1/playlists/{id}/items?limit=50&market=MX` | cuenta |

**La cuota se cuida así**: una petición a la vez (un hilo); lo que alguien espera (buscar, abrir) antes que lo de la cuenta; **nada de
fondo** (ni SP4, ni discógrafos, ni precargas); todo lo contestado se queda en memoria la sesión entera (buscar lo mismo otra vez: 0
peticiones); con **429** no se pregunta NADA hasta que pase su `Retry-After` (sin él, 30 s), y se dice «Spotify frena» en la bitácora y en
el estado; el plazo se guarda en `/run/rocola-xp/spotify/catalogo.frena` y vale también si rocola-xp se vuelve a abrir); con **401** se pide
otra llave y se intenta una vez más; con **5xx** o sin red, una vez más al segundo. Una llave que Spotify **rechaza** (400/401 de
`/api/token`: client_id o client_secret malos, o la autorización de la cuenta vencida) no se vuelve a pedir hasta que cambie el archivo.
Lo de la cuenta que no llegó por la red (sin red al arrancar, 5xx, 429) se vuelve a intentar solo a los 30 s (o al acabar el plazo del 429).
Lo que se repite (sin red, frenando, la llave mala) va a la bitácora como mucho una vez cada 10 minutos.

### La llave (I7)

`/rocola/datos/xp/rocola_spotify_api.txt` (0600), líneas `clave=valor`:

```
client_id=...        (la app del dueño, en su panel de desarrolladores)
client_secret=...    (SECRETO)
refresh_token=...    (opcional, SECRETO: la cuenta del dueño autorizada con PKCE desde su laptop)
mercado=MX           (opcional)
usuario=...          (opcional: el id de la cuenta, para no enseñar listas ajenas)
```

Nada de esto se apunta, ni sale en el estado, ni en la bitácora, ni en pantalla (la prueba lo busca en todo lo que escribe la rocola). Se
vuelve a leer si el archivo cambia (lo mira cada 5 s como mucho). La copia desde la memoria USB (`rocola_spotify_api.txt` en su raíz) la
hace el vigilante del grupo «soloist» (ver «Para los otros grupos»).

### Lo que se ve de fuera

- `/run/rocola-xp/spotify/catalogo` (sin secretos): `api=bien|sin_llave|frena|falla`, `llave=si|no`, `cuenta=si|no`, `peticiones`,
  `busquedas`, `discos`, `artistas`, `cuenta_peticiones`, `llaves`, `frenadas`, `frena_s` (y « cuota» si fue QUOTA_EXCEEDED), `fallos`,
  `ultimo_codigo`.
- La bitácora de Rocola OS (`rocola_os_bitacora.txt`, `[spotify_catalogo]`): el encendido, «Spotify frena (429)…», las respuestas que no
  son 200 (con la ruta sin la consulta), lo que no se pidió por falta de sesión. Nunca la consulta con la llave, ni la llave.

## 3. Los ganchos (g40-g50)

| Id | Archivo:línea | Para qué |
|---|---|---|
| g40 | `Form1.Biblioteca.cs` 3516 `searchOverlay.Results = res;` | Los resultados de Spotify en la misma lista (**es la línea de g12 del plan**: ver «Riesgos») |
| g41 | `Form1.Biblioteca.cs` 3560 `if (it == null) return;` (ChooseSearchResult) | Elegir un resultado de Spotify |
| g42 | `Form1.cs` 2278 `if (t == null) return;` (AddSong) | PONER en un disco de Spotify pide por I6 |
| g43 | `Form1.Portadas.cs` 737 (ThumbCachePath) | La miniatura de una portada de Spotify en `/run` |
| g44 | `Form1.Biblioteca.cs` 2387 (CurrentList) | Los discos de la letra de Spotify |
| g45 | `Form1.Biblioteca.cs` 623 (LetrasVisibles) | La letra ♫ al final de la barra |
| g46 | `Form1.Biblioteca.cs` 2874 (GotoLetter) | REGRESAR+izq/der llega a la letra ♫ |
| g47 | `Form1.Biblioteca.cs` 2444 (la cabecera) | «SPOTIFY» en la cabecera |
| g48 | `Form1.Vistas.cs` 2295 (Track.ToString) | «NN Título» en la lista del disco |
| g49 | `Form1.Biblioteca.cs` 2926 (EnterAlbum) | Entrar a un disco sin sus canciones las pide |
| g50 | `PreviewsIndexadosGpu.cs` 160 (IndexedSave) | La previa de 32 px de Spotify no va al disco |
| g51 | `Form1.Biblioteca.cs` 669 (RecalculaLetras: `letterBar.Counts = cuenta;`) | La letra ♫ con su número de canciones y su rayita (de la revisión, §11) |
| g52 | `PantallaVivaGpu.cs` 317 (AlbumElegidoEnPared: `return albumView.Page[i];`) | Un disco de Spotify sin canciones que se queda elegido las pide (de la revisión, §11) |

Con el núcleo juntado (sus g13, g20, g23 y g24), `ganchos.py`: TODO BIEN (24 ganchos en 11 archivos; los 109 archivos de `Codigo/`
vuelven byte a byte a fc7b667 devolviendo los ganchos). `diff-xp.py --sin-ganchos` en los 109 archivos: 5 095 líneas quitadas, 4 828
puestas y 229 sin marca, las mismas cuentas que la base (22 ganchos devueltos en 9 archivos).

**g40 es la línea de g12 del plan** (el buscador flexible y por letra de la oleada 4, que también va «debajo de lo de XP»). Cuando llegue
g12, las dos cosas tienen que ir en la MISMA línea: `searchOverlay.Results = RocolaOsSpotifyCatalogoResultados(query, <lo de g12>(query, res));`
(lo flexible debajo de lo exacto de XP, y lo de Spotify como hoy: después de las primeras 8). Lo junta el coordinador.

## 4. La junta con el núcleo (I6)

**Juntado** (merge de `fase11-spotify-xp` en 3d5e532 y después hasta 09f96f0, el 15-11-2026): I6 es el de verdad (`RocolaOs/RocolaOs.SpotifyPide.cs`) y el doble
del catálogo (`RocolaOs.SpotifyCatalogoDobleI6.cs`) **se borró**. Lo único que cambió en el catálogo: al pedir se llama
`RocolaOsSpotifyPide(p, searchOpen)` (la sobrecarga del núcleo con los avisos del buscador, los de `ChooseSearchResult` de XP, cuando se
pide desde el buscador; desde un disco, los de `AddSong`). Antes de pedir, el catálogo mira `RocolaOsSpotifyListo`: si Soloist no tiene
sesión no pide nada y sale el aviso de XP «Espera un momento y vuelve a intentarlo».

La prueba ahora corre con el núcleo de verdad y **el Soloist FALSO del núcleo** (`Pruebas/RocolaOs/spotify-xp/SoloistFalso`, abierto por su
`vigilante-falso.sh`; nunca el de verdad): lo pedido se cuenta por las líneas «COBRADA» de la bitácora del núcleo (`rocola_spotify.txt`) y por
los `play` que le llegan al Soloist falso, y suena por la tarjeta de prueba con reloj (`Pruebas/Windows/alsa/reloj.c`).

Lo que el catálogo le pasa al núcleo en cada `RocolaOsSpotifyPista`: `Uri` (`spotify:track:ID`), `Titulo`, `Artista` (los artistas
separados por «, »), `Disco`, `DuracionMs`, `PortadaUrl` (la imagen de ~300 px del disco) y `DiscoUri`. El catálogo baja la portada de cada
disco a `/run/rocola-xp/spotify/portadas/<id del disco>.jpg`, y desde 0aa2ee4 (juntado) el núcleo nombra la suya igual: es el mismo
archivo, no se baja dos veces, y la canción entra en la cola con su portada (la escena `suena` lo comprueba).

## 5. Las comprobaciones (con números)

`Pruebas/RocolaOs/catalogo/prueba.sh` (rocola-xp de verdad, fuera de pantalla, teclas con `ROCOLA_PULSA`, datos inventados de `datos0`, la
API web FALSA de `ApiFalsa/` y el núcleo con el Soloist falso). Diez escenas:

| Escena | Qué hace | Comprueba |
|---|---|---|
| `apagado` | sin `ROCOLA_OS`, escribe en el buscador | 0 peticiones a la API (ni la llave), nada en /run, nada de `RocolaOs:spotify` en la traza |
| `cero` | `ROCOLA_OS=1` y `spotify=0` | lo mismo, y la traza igual a la de `apagado` quitando lo de RocolaOs (`compara_trazas.py --ignora`, con la holgura del ruido) |
| `busca` | «inventad» (XP no tiene nada), entra a las tarjetas y pide la 1.ª y la 2.ª | 1 búsqueda a la API, 1 llave de la app, ninguna otra petición; 2 COBRADAS en su orden con título y artista; el `play` de la 1.ª en el Soloist falso; portadas y miniaturas en /run y nada en los datos; el estado; ni secretos ni llaves en datos y /run; nada en `rocola_biblioteca.txt` |
| `mezcla` | «tema»: lo de XP y lo de Spotify juntos | las de XP primero (captura), 1 o 2 búsquedas, la última «tema» |
| `disco` | abre un disco desde el buscador y pide la 1.ª y la 2.ª con PONER; REGRESAR | las búsquedas y **1** petición del disco; las 2 COBRADAS son la 1.ª y la 2.ª del disco |
| `artista` | elige un artista | las búsquedas y **1** de sus discos; nada pedido |
| `fallos` | 401 de llave vencida, 503 y 429 (la API falsa cambia de humor por lo que ya contestó) | 401 → otra llave → la misma otra vez (200); 503 → otra vez al segundo (200); 429 una vez y **ninguna** petición más a /v1 (dos consultas más no preguntan); «Spotify frena (429)…» con la cuota en la bitácora; el estado dice `api=frena` y `frena_s=N cuota` |
| `cuenta` | con `refresh_token`: la letra ♫ con lo de la cuenta, abre una lista propia y pide | 3 peticiones de la cuenta, 1 de la lista propia, la ajena nunca; la llave de refresco rotada se guarda encima (0600, sin la vieja); 1 COBRADA |
| `sinsesion` | sin Soloist (el vigilante sale al momento) | nada pedido ni cobrado; la bitácora lo dice |
| `llavemala` | `client_secret` malo, 6 búsquedas; a los 16,5 s el archivo bueno | la llave mala se pide **1** vez y **0** a /v1; la bitácora no se llena; con el archivo bueno, 1 llave y la búsqueda (200) |
| `reabre` | 429 con `Retry-After` como fecha (120 s); se cierra y se abre otro rocola-xp con el mismo /run | la 2.ª vez **0** peticiones (ni la llave); «Spotify sigue frenando…» y `api=frena` con la cuota |
| `sinred` | con la cuenta y nada escuchando en el puerto de la API; la API aparece a los 12,5 s | sale con 0; «búsqueda sin respuesta: sin red» **1** vez aunque se buscó dos; lo de la cuenta se reintenta solo y llega (3 peticiones) |
| `suena` | pide una, cierra el buscador | 1 COBRADA y el Soloist la toca; el núcleo dice que suena; salió sonido por la tarjeta |

**Peticiones por acción** (contadas por la API falsa): buscar = **1** (más la llave de la app una vez por hora); abrir un disco = **1**; los
discos de un artista = **1**; lo de la cuenta = **3**, una vez por sesión; abrir una lista propia = **1**; buscar lo mismo otra vez = **0**;
las portadas no son de la API.

RESULTADOS: ver «Resultados» al final.

## 6. Para lo visual (para la presentación del final; no se hizo nada nuevo)

- La letra de Spotify en la barra es el carácter ♫ (U+266B, WGL4: está en las letras de XP) dibujado como cualquier letra de XP; no lleva
  color ni marca propia. La cabecera dice «SPOTIFY».
- Las tarjetas del buscador de Spotify son idénticas a las de XP: nada dice que son de Spotify (la línea de abajo dice el artista y el
  disco). Una marca de «Spotify» sería visual nueva (K3 del plan).
- La casilla del buscador cuenta también las de Spotify (con la cuenta de XP).
- La lista de un disco de Spotify no enseña la duración (XP solo la enseña de las canciones ya medidas, y las de Spotify no se miden: el
  dato está, `DuracionMs`).
- Avisos: con Soloist sin sesión, o un disco que no llega, sale «Espera un momento y vuelve a intentarlo» (texto de XP). Un aviso propio
  («Spotify no responde», «Spotify frena») sería nuevo.
- «Tus favoritas» y las listas propias usan la portada de su primera canción o la de la lista.
- Lo que suena con una de Spotify lo pinta el núcleo (con los datos de I6).

## 7. Para los otros grupos

- **soloist** (el vigilante): copia `rocola_spotify_api.txt` de la raíz de la memoria USB a `/rocola/datos/xp/rocola_spotify_api.txt`
  (0600), igual que la llave de Soloist (en su rama ya está: `rocola-soloist`, `importa_llaves`). El catálogo vuelve a leer el archivo si
  cambia (lo mira cada 5 s como mucho): no hace falta reiniciar la rocola.
- **coordinador**: g40 comparte la línea de g12 (§3). La API falsa y el Soloist falso solo existen en `Pruebas/` (fuera de
  `RocolaXp.csproj`).

## 8. Riesgos

- **La cuota de Spotify** (modo desarrollo, por cuenta de desarrollador): una fiesta con muchas búsquedas. Se busca desde 3 letras, a los
  300 ms de dejar de escribir y una sola vez por consulta (luego, de memoria). Con 429 la rocola no pregunta nada hasta su `Retry-After`; los
  bloqueos reportados son de horas: entonces el buscador solo da lo de XP (y lo ya buscado, de memoria).
- **La API web cambia seguido** (febrero, marzo, mayo y julio de 2026). Si una ruta deja de valer, lo de esa pantalla queda vacío y la
  bitácora apunta el código; la música de XP sigue igual.
- **Client Credentials con `market=MX`**: si Spotify no tiene una canción en México, no sale (es lo que se puede tocar en el bar).
- **g40 y g12** en la misma línea (§3).
- Lo de la cuenta (`refresh_token`) vence a los 6 meses de autorizarla: entonces la letra ♫ solo enseña lo buscado y lo abierto.

## 9. Para el A4 (solo se puede comprobar allí, con la app del dueño y el Soloist de verdad)

1. Con `rocola_spotify_api.txt` (client_id y client_secret de la app del dueño) en la USB: que el vigilante lo copie y que
   `/run/rocola-xp/spotify/catalogo` diga `api=bien` tras la primera búsqueda.
2. Buscar un artista conocido: que salgan sus canciones de Spotify debajo de las de XP, con portada, en menos de 1-2 s con la red del bar.
3. Pedir una con PONER: que cobre 1 crédito, entre en su turno y suene por la rocola (esto ya es el núcleo con Soloist y rocola-pulso).
4. Abrir un disco y un artista de Spotify desde el buscador; volver con REGRESAR y ver el disco en la letra ♫.
5. Contar en `/run/rocola-xp/spotify/catalogo` las `peticiones` tras una hora de uso normal (para saber si la cuota alcanza en la fiesta).
6. Si el dueño autoriza su cuenta (PKCE, `refresh_token`): que la letra ♫ tenga «Tus favoritas», sus discos y sus listas.
7. Sin internet (desconectar el cable): el buscador solo con lo de XP, sin trabarse; la música de XP sigue.

## 10. Resultados

Del 15-11-2026, con el núcleo juntado hasta 09f96f0 (la rama en su último commit):

| Comprobación | Resultado |
|---|---|
| `prueba.sh` en JIT (las 10 escenas) | **55 de 55** BIEN |
| `prueba.sh` en NativeAOT (las 10 escenas) | **55 de 55** BIEN |
| `dotnet build -c Release --no-incremental` | 0 errores, **13 avisos** (los de la base, todos en `Codigo/` y `Plataforma/`; ninguno nuevo) |
| `dotnet publish` NativeAOT | sale con 0, **0 avisos IL/AOT** |
| `ganchos.py` | TODO BIEN: 24 ganchos en 11 archivos; `Codigo/` vuelve byte a byte a fc7b667 |
| `diff-xp.py --sin-ganchos` (109 archivos) | 5 095 / 4 828 / 229: las cuentas de la base |
| Nivel 0 (`nivel0.sh` del grupo nivel0, sin `ROCOLA_OS`; pasos previo, código, ganchos, escenas, aot) | previo, código (109 de 109), ganchos.py y diff-xp.py BIEN; escenas alternadas con la referencia: arranque, moneda, tab, buscador, captura y asistente **IGUAL**, sigterm **ACEPTADO** (el estado se borra: lo aceptado de siempre); NativeAOT: arranque y buscador **IGUAL**. Sale con 0 |
| Nivel 1 (`NIVEL=1`, `ROCOLA_OS=1`, `spotify` apagado de fábrica) | las mismas 7 escenas: 6 **IGUAL** y sigterm **ACEPTADO**; NativeAOT arranque y buscador **IGUAL**. Sale con 0 |

Las escenas del nivel 0 y 1 se corrieron con el programa juntado hasta 3d5e532; lo que el núcleo añadió después (0aa2ee4, 09f96f0) solo
toca `RocolaOs/` y `Pruebas/` y no hace nada sin el modo (no cambia ningún gancho de `Codigo/`). Se eligieron las escenas que pueden mover
los ganchos del catálogo (la pared y sus letras, la moneda y PONER, el buscador, Ctrl+F3, el asistente, las capturas y el cierre); la
batería entera del nivel 0 (arneses, banco, cintas, recorridos, ventanas, cierre, importa) es de la junta.

Capturas para el dueño (fuera de pantalla, 1024×768, con la API falsa y datos inventados), en `/root/rocola-trabajo/fase11/catalogo/capturas`:
`buscador-solo-spotify`, `buscador-pedidas`, `buscador-xp-y-spotify`, `buscador-disco`, `disco-de-spotify`, `pared-letra-spotify`,
`buscador-artista`, `pared-discos-del-artista`, `pared-cuenta`, `disco-lista-propia`, `buscador-spotify-no-listo`,
`buscador-sonando-spotify` y `suena-spotify` (lo que suena con una de Spotify).

## 11. Revisión (xp-intacto-y-aspecto)

Revisión independiente del 15-11-2026 (sin el modo, XP exacta; con el modo, todo lo de Spotify en los elementos y el dibujo de XP; el pedir
por I6; nada de Spotify en la biblioteca de XP). Se leyó el diff entero de la rama contra fase11-andamio, cada gancho en su sitio de
`Codigo/` y lo de XP que toca lo de Spotify (la barra de letras, la ficha y el letrero de la portada elegida, la tarjeta del buscador,
ChooseSearchResult, AddSong, CurrentList, NavigateToAlbum, EnterAlbum, las miniaturas y las previas), y se miraron todas las capturas.

**Lo que estaba bien (comprobado, sin cambios):**
- Sin el modo cada gancho devuelve lo de XP tal cual: g40/g44-g47 miran el modo antes de nada; g41/g42/g48/g49 solo actúan con rutas o
  carpetas de Spotify («spotify:track:», «/::SPOTIFY::/»), que XP nunca tiene; g43/g50 solo con la carpeta de las portadas en `/run`, que
  sin el modo no existe. El modo se decide UNA vez por sesión (`RocolaOs.Encendida`): no hay apagado en vivo que deje lo de Spotify a
  medias en las pantallas de XP.
- Elegir un resultado de Spotify sale antes de `ApuntaBusqueda` (los atajos «Buscaste:» no guardan nada de Spotify). Los avisos son textos
  y colores de XP («Espera un momento y vuelve a intentarlo», Form1.cs 1948); los de pedir, los de AddSong/ChooseSearchResult (I6 del
  núcleo). La ♫ se dibuja como ★ (un carácter de la barra; WGL4) y la cabecera dice SPOTIFY como VIDEOS o LO MAS SONADO.
- Nada de Spotify entra en la biblioteca de XP: después de buscar, pedir y sonar (escena «suena»), en los datos solo
  `rocola_spotify.txt` (la bitácora del núcleo) y la llave nombran algo de Spotify (comprobación nueva de la prueba).

**Lo encontrado y arreglado (commit c47c732):**
1. (menor) La letra ♫ salía sin su número de canciones ni su rayita, que XP pone debajo de cada letra (y de ★): se veía distinta a las
   demás. Gancho **g51** (`Form1.Biblioteca.cs` 669, RecalculaLetras: `letterBar.Counts = RocolaOsSpotifyCatalogoCuentas(cuenta)`): con el
   modo, la ♫ cuenta las canciones que se saben de sus discos; sin el modo, el mismo diccionario de XP sin tocar. Cuando cambian (llega un
   disco, la cuenta, un reciente) se cambia el diccionario entero como hace XP (`RocolaOsSpotifyCatalogoPonCuenta`).
2. (menor, a la vista) Los discos de Spotify que llegan sin canciones (los de un artista, las listas propias) salían en la pared con
   «0 canciones» en el letrero de la portada elegida y en la ficha de XP, y la ficha decía «Entrar al disco» sin canciones (captura
   `pared-discos-del-artista` de antes). Gancho **g52** (`PantallaVivaGpu.cs` 317, AlbumElegidoEnPared: `return
   RocolaOsSpotifyCatalogoElegido(albumView.Page[i])`): un disco de Spotify sin canciones que se queda elegido 0,6 s las pide (UNA
   petición por disco y sesión: alguien lo está mirando; nada de fondo); al llegar solo se llena (la letra no se reacomoda) y la ficha y el
   letrero se rehacen con lo que XP ya vigila (generoVer, duracionesVer). Ahora dice «10 canciones» y las tres primeras (captura nueva).
   Cuesta, como mucho, una petición más por disco mirado; la escena «artista» lo cuenta (búsquedas + 1 del artista + 1 del disco elegido).

**Queda (para lo visual o para la junta; no arreglado):**
- La tarjeta ARTISTA de Spotify en el buscador dice «1 disco» (XP cuenta el disco de su `AlbumRef`, que aquí es el del artista, y aún no se
  saben sus discos). Arreglarlo pide otro gancho en la tarjeta (BuscadorPortadasGpu.cs, DatosCarta) o una tarjeta nueva: para la
  presentación.
- Las portadas de los resultados de Spotify se bajan al crearse cada resultado (hasta 13 por búsqueda), no solo las que se ven; no gastan
  la cuota de la API (son del servidor de imágenes), van una a la vez y a `/run`.
- Sin `usuario=` en `rocola_spotify_api.txt`, las listas que el dueño sigue y no son suyas también salen en la letra y al abrirlas dan 404
  («Espera un momento...»). Para el A4: poner `usuario=` (el id de la cuenta) o filtrarlas por el dueño con `/me` (una petición más).

**Comprobaciones repetidas (con el programa de c47c732):**

| Comprobación | Resultado |
|---|---|
| `dotnet build -c Release --no-incremental` | 0 errores, 13 avisos (los de la base) |
| `dotnet publish` NativeAOT | sale con 0, 0 avisos IL/AOT |
| `prueba.sh` en JIT (10 escenas) | **56 de 56** BIEN (una más que antes: nada de Spotify en los datos; la de «artista» cuenta la petición de g52) |
| `prueba.sh` en NativeAOT (10 escenas) | **56 de 56** BIEN |
| `ganchos.py` | TODO BIEN: 26 ganchos en 12 archivos; `Codigo/` vuelve byte a byte a fc7b667 |
| Nivel 0 (pasos previo, código, ganchos, escenas, aot; escenas arranque, moneda, buscador y captura alternadas con la referencia; NativeAOT arranque y buscador) | **11 BIEN**, 0 MAL; diff-xp.py --sin-ganchos 5 095 / 4 828 / 229 (las de la base; 24 ganchos devueltos en 10 archivos). Sale con 0 |
| Nivel 1 (`NIVEL=1`, `ROCOLA_OS=1`, spotify apagado; las mismas escenas y las de NativeAOT) | **8 BIEN**, 0 MAL. Sale con 0 |

Las escenas son las que pueden mover g51 (la barra de letras: arranque, moneda, captura) y g52 (la pared con la tarjeta: arranque, moneda,
buscador); sin el modo los dos devuelven lo de XP sin hacer nada más. Las capturas de `/root/rocola-trabajo/fase11/catalogo/capturas` se
rehicieron con este programa (la ♫ con su número; `pared-discos-del-artista` con «10 canciones»).

## 12. Revisión (api-y-fallos)

Revisión independiente del 15-11-2026 con el enfoque «la API web y los fallos»: las rutas contra la documentación oficial de hoy, la
cuota, los secretos, los hilos y la rocola sin internet, con la API caída o con llaves malas. Se leyó el diff entero de la rama contra su
base y, otra vez con curl, la documentación de hoy (developer.spotify.com/documentation/web-api: referencias de get-an-artists-albums,
get-an-albums-tracks, get-users-saved-tracks y get-a-list-of-current-users-playlists, conceptos rate-limits y quota-modes, el tutorial de
client credentials; las copias de §2 para la migración de febrero, los cambios de marzo, mayo y julio y «Refreshing tokens»).

**Lo que estaba bien (comprobado, sin cambios):** las rutas y sus topes valen hoy (search con `limit` máximo 10; `artists/{id}/albums`
máximo 10; `albums/{id}/tracks`, `me/tracks` y `me/playlists` máximo 50; `/playlists/{id}/items` solo de las propias o colaborativas, con la
canción en `item`); Client Credentials con `Basic id:secreto` y `market` dicho; una petición a la vez en su hilo, lo que alguien espera
primero y nada de fondo; el 429 sin Retry-After espera 30 s; los secretos no salen en el estado, la bitácora (las rutas van sin la
consulta), las excepciones (solo el tipo y el mensaje de .NET, que no lleva cabeceras ni cuerpo) ni en pantalla; las respuestas raras
(JSON de otra forma) se atrapan en el hilo; los hilos son de fondo y el cierre no los espera; nada de red en el hilo de la pantalla.

**Lo encontrado y arreglado (commit 71cfb4a):**
1. (grave para la cuenta) La llave de la cuenta se renovaba con `Authorization: Basic id:secreto` **y** `client_id`: la documentación de
   hoy dice que con PKCE (lo que se pensó para el dueño) va **sin** la cabecera. Ahora va como PKCE y, si Spotify la rechaza (400/401), una
   vez como «Authorization Code» (con el secreto). La API falsa acepta las dos formas y la escena `cuenta` comprueba la de PKCE.
2. (menor, cuota y bitácora) Con `client_id`/`client_secret` malos (o la autorización de la cuenta vencida), **cada** búsqueda volvía a pedir
   la llave a `accounts.spotify.com` y apuntaba el 400. Ahora la llave rechazada no se pide otra vez con el mismo archivo; al cambiar el
   archivo (el dueño pone la buena desde la USB) se intenta de nuevo sin reiniciar. Escena `llavemala`: 1 petición de llave en 6 búsquedas.
3. (menor, cuota) El plazo de un 429 se perdía si rocola-xp se volvía a abrir (el lanzador la reabre si se cae; un reinicio propio): la
   nueva preguntaba en seguida y alargaba el bloqueo. Ahora el plazo va a `/run/rocola-xp/spotify/catalogo.frena` («HASTA_MS_UNIX [cuota]»),
   se lee al arrancar el hilo del catálogo antes de cualquier petición, y el `Retry-After` se lee también como **fecha** (RFC 9110), no solo
   en segundos. Escena `reabre`: la 2.ª vez, 0 peticiones.
4. (menor, la letra con la cuenta) Lo de la cuenta se pedía una sola vez por sesión: si al arrancar no había red todavía (el DHCP del bar
   tarda) o Spotify contestaba 5xx o 429, la letra ♫ se quedaba sin «Tus favoritas», tus discos y tus listas hasta reiniciar. Ahora se
   reintenta solo a los 30 s (o al acabar el plazo del 429) mientras el fallo sea de la red; los errores de llave o de permiso no se reintentan.
   Escena `sinred`: llega cuando vuelve la red.
5. (menor, bitácora) Sin red, con la API caída o frenando, cada cosa escrita en el buscador dejaba un renglón («búsqueda sin respuesta…»,
   «la API no contestó…»): en una fiesta, la bitácora (256 KB) se llenaba de lo mismo. Ahora lo repetido va una vez cada 10 minutos, con
   cuántas veces se calló (como `RocolaOs.Falla`).
6. (menor, hilos) `EscribeEstado` se llamaba desde la pantalla y desde el hilo del catálogo a la vez, con el mismo temporal
   (`catalogo.t`): se podía perder o mezclar. Ahora la pantalla solo lo pide (`PideEstado`) y lo escribe el hilo del catálogo (y con candado).
7. (menor, secretos) El temporal de la llave de refresco renovada se creaba con los permisos de fábrica y se ponía 0600 después: ahora se
   crea 0600 desde el principio (`UnixCreateMode`).
8. (menor) La preparación del cliente HTTP (la usan el catálogo y las portadas) no tenía candado: dos hilos podían crear dos.

**Queda (no arreglado):**
- `HayLlave`/`HayCuenta` miran el archivo de la llave desde la pantalla (un `stat`, como mucho cada 5 s; leerlo solo si cambió): es poco,
  pero es disco en el hilo de la pantalla. Pasarlo al hilo del catálogo pide que la letra y el buscador sepan esperar a la primera lectura.
- Una portada que no se bajó (sin red) no se vuelve a pedir en la sesión: el disco se queda con la portada de fábrica de XP.
- No hay todavía cómo saca el dueño su `refresh_token` (la autorización PKCE desde su laptop): sin él, la letra ♫ solo enseña lo buscado y
  lo abierto. Si se hace, que use PKCE (como espera ahora la renovación) y una redirección `http://127.0.0.1:PUERTO`.
- Todo contra la API falsa: con la de verdad, en el A4 (§9).

**Comprobaciones repetidas (con el programa de 71cfb4a):**

| Comprobación | Resultado |
|---|---|
| `dotnet build -c Release --no-incremental` | 0 errores, 13 avisos (los de la base; ninguno en `RocolaOs/`) |
| `dotnet publish` NativeAOT | sale con 0, **0 avisos IL/AOT** |
| `prueba.sh` en JIT (13 escenas: las 10 de antes y `llavemala`, `reabre`, `sinred`) | **74 de 74** BIEN |
| `prueba.sh` en NativeAOT (13 escenas) | **74 de 74** BIEN |
| `ganchos.py` | TODO BIEN (`Codigo/` sin tocar: 109 archivos iguales a fc7b667 devolviendo los ganchos) |

Sin el modo nada de esto corre (escenas `apagado` y `cero`: 0 peticiones, nada en /run, la traza igual); los ganchos de `Codigo/` no
cambiaron, así que el nivel 0 y el nivel 1 de §11 siguen valiendo. Las capturas de `/root/rocola-trabajo/fase11/catalogo/capturas` se
rehicieron con el programa NativeAOT de 71cfb4a (14 PNG; nueva: `buscador-sin-red`, el buscador de XP sin red: «Sin resultados», sin trabarse).


## 13. Revisión del 2-12-2026 (paquete C: la API web, el catálogo en memoria y el buscador)

El dueño pidió «busca mejoras y solución de errores y bugs en todo lo relacionado a Spotify». Un revisor de solo lectura leyó la API web, el
catálogo, el buscador nuevo y el disco dorado (R2-01 a R2-15); cada hallazgo se comprobó en el código antes de arreglarlo. **No cambia nada de lo que
ve u oye el cliente**, salvo los dos casos que corrigen algo que hoy se ve mal (las respuestas tardías que pisaban la lista y las casillas «Buscando en
Spotify» que parpadeaban con la llave rechazada). Lo que sí cambiaría lo que se ve (que las casillas se quiten solas a los 4-5 s, «Cargando…» en vez de
«0 canciones» en la ficha, un aviso de la llave rechazada) **no se hizo**: va en la lista del dueño.

| # | Qué pasaba | Qué se hizo |
|---|---|---|
| C1 | En una pared del buscador cada disco que se quedaba elegido 0,6 s pedía `/albums/{id}` (g52), sin espacio ni tope: recorrerla era una petición por segundo | `RocolaOsSpotifyCatalogoElegido`: 3 s entre una y otra y 6 por pared abierta (el mismo freno que `MiraTarjeta`), nada con 429, sin red o sin llave; PONER sigue pidiendo al momento |
| C2 | Una respuesta tardía de Spotify pisaba la lista del atajo elegido, salía como resultados fantasma tras cerrar y reabrir el buscador y dejaba `RocolaOsReservando` en `true` (el atajo de después decía «N resultados · y Spotify…») | Se ignora si `Escrito` está vacío o hay un atajo (`BuscadorEspera.cs` y el camino viejo); con el buscador cerrado el latido olvida la consulta y baja las banderas; la bitácora lo dice («llegó tarde») |
| C3 | El cuerpo de una portada se leía sin tiempo límite: un corte a medio cuerpo colgaba uno de los 6 hilos para siempre | Tiempo para la bajada ENTERA (15 s; `ROCOLA_SPOTIFY_PORTADA_TOPE_MS` en las pruebas) con la señal en `ReadAsync` y el flujo soltado al vencer; cuenta como fallo de red (otra vez a los 15 y 60 s) |
| C4 | Solo había espera para «sin red» y 429: con 5xx o un 403 fijo cada letra mandaba otras peticiones; con la llave rechazada las casillas parpadeaban 400 ms; `rechazada*` no caducaba | Tras 2 respuestas 5xx seguidas (sin reintento, ya no se manda dos veces) o un 403 de `/search`, `/albums` o `/artists` con la llave de la app: el mismo freno que «sin red» (15 s a 5 min, una sonda por plazo; el estado dice `api=falla`); con `Rechazada` no se enseñan las casillas; la rechazada caduca a los 10 min (`ROCOLA_SPOTIFY_RECHAZADA_MS` en las pruebas) |
| C5 | Un `Retry-After` enorme callaba la API hasta 24 días en memoria | Tope de 24 h (el de `LeeFrena`); con más de 1 h, un aviso en la bitácora |
| C6 | Un disco de más de 50 canciones con la 2.ª página caída quedaba en memoria como completo toda la sesión | No se guarda en memoria ni en disco; se marca `Incompleto` y la pantalla lo vuelve a pedir al abrirlo (si falla otra vez, se abre con las que tiene, sin aviso) |
| C7 | Al cerrar el buscador la búsqueda pendiente salía igual (cuota que nadie mira) | `Busca(..., sigue)`: con el buscador cerrado se deja sin preguntar (`Dejada`); y el latido la olvida |
| C8 | (a) una excepción en la mezcla dejaba las casillas puestas; (c) la primera búsqueda tras abrir con un 429 guardado enseñaba casillas que no se llenaban | (a) `try/catch` que las baja y deja lo del disco; (c) el plazo guardado se lee una vez (`LeePlazo`) al encender el modo, antes de la primera búsqueda. (b) el tope visual de las casillas no se hizo (cambia lo que se ve) |
| C9 | Los diccionarios de `Form1` y `callados` crecían sin tope | `callados` a 200; al cerrarse el buscador, y solo si se pasa de 1 500 discos o 8 000 canciones, se sueltan los más viejos hasta el 80 %, sin tocar lo que está a la vista, en la cola, sonando ni lo de la cuenta |
| C10 | Lo leído del disco estrenaba vida (una búsqueda de 6,9 días vivía otros 7), lo aprendido rejuvenecía en cada arranque y lo vencido se servía hasta 7 veces su caducidad (49 y 210 días) | `Tomada` y los `Ticks` del diccionario salen de la fecha del archivo; `VencidoVecesMax` de 7 a 2 (búsquedas 14 días, discos 60). Es la regla del dueño: la memoria de Spotify es temporal |
| C11 | Con más de 20 000 nombres cada `Aprende` copiaba y ordenaba el diccionario entero (y el arranque lo llama hasta 1 500 veces) | Se poda solo al pasar de 22 000 y el arranque aprende todas las búsquedas guardadas en una sola pasada |
| C12 | Se escribe con las flechas (casi 1 s por letra): con 400 ms fijos salía una pregunta POR LETRA desde la tercera | Si las dos últimas teclas distan más de 500 ms se espera 1 200 ms desde la última (si no, los 400 ms de siempre); lo local sigue al instante; el estado cuenta `busquedas_ahorradas_teclas` |
| C13 | Cada fallo de escritura de la memoria era un renglón de bitácora; `Limpia()` corría antes de la primera petición; con el reloj mal se borraba la caché | `ApuntaCallado`; la limpieza va en su hilo 60 s después de abrir; con el año del reloj antes de 2026 no limpia (y no gasta su plazo de 6 h) |
| C14 | Las fusiones de pedidos iguales no tenían tope (un delegado dentro de otro) | Tope de 8 por pedido; el siguiente va aparte y sale de la memoria |

**Pruebas** (`Pruebas/RocolaOs/catalogo/prueba.sh`; la API falsa ganó `/control/prohibido`, `/token400`, `/tracks503` e `/imgcalla`): `unidades` (la orden
`--prueba-buscador-spotify`, ahora con 26 comprobaciones: C5, C10, C11, C12, C13 y C14), `lenta` (C12), `tardia`, `tardia2` y `tardia3` (C2 y C7), `fallos2`
(**401, 503 y 429 con el motor nuevo**, lo que estaba anotado como sin probar), `prohibido` y `llaverechazada` (C4), `discolargo` (C6), `portadacalla` (C3) y
`paredrapida` (C1). Sin probar: nada con Spotify ni Soloist reales, ni en el A4 ni en el A10. Ojo: con la máquina muy cargada las teclas de `ROCOLA_PULSA`
se atrasan y alguna pregunta sale con una letra menos («tem» y no «tema»): las escenas de fallos comparan la pregunta que dio el error con la que se repite.

## 14. Las mejoras que eligió el dueño (2-12-2026, segunda obra, paquete S2): la memoria de «Lo mejor de» a 7 días y ocultar las explícitas

De la lista de 13 cosas que cambian lo que se ve o se oye (`REVISION_MEJORAS_2026-12-02.md` §3) el dueño contestó «haz todo excepto el 12». Aquí van el **2** y el **9**.
Archivos: `RocolaOs.SpotifyCatalogoMemoria.cs`, `RocolaOs.SpotifyCatalogoApi.cs`, `RocolaOs.SpotifyCatalogo.cs`, `RocolaOs.DiscoDorado.cs`, `RocolaOs.BuscadorEspera.cs`,
`RocolaOs.SpotifyPide.cs`, `RocolaOs.UnicaSpotify.cs` (la fila de la ventana) y el nuevo `RocolaOs.SpotifyExplicitas.cs`; sin ganchos nuevos en `Codigo/`.

### 14.1 La memoria de las paredes de artista, a 7 días (el 2)
`RocolaOsSpotifyMemoria.CaducaHoras`: `pared_canciones` (las canciones de «Lo mejor de ARTISTA») pasa de 48 h a 168 h y `pared_artista` (los discos de un artista) de 72 h a
168 h, como las búsquedas del buscador nuevo. Los discos siguen en 30 días y «Todos los discos de…» en 12 h. **No cambia ninguna otra regla**: sigue siendo memoria
temporal con fecha (los términos de Spotify): lo leído del disco no estrena vida (la edad es la fecha del archivo) y lo vencido solo se sirve, sin red o con Spotify
frenando, hasta 2 veces su vida (14 días). Ctrl+F3 → Spotify → «Spotify, con detalle» muestra los tiempos desde `CaducaHoras`, así que ya dice «artistas 7 días»; la orden
`--prueba-unica-spotify` y la escena `memoria` están al día.

**Cuánto ahorra, según el código.** Abrir la pared de un artista que alguien mira son 4 peticiones: 2 páginas de sus discos y 2 del disco dorado. Con 48 y 72 h esas
respuestas se volvían a pedir cada 2 o 3 días; con 7 días, una vez por semana (y, con la copia que se queda 14 días para cuando no hay red, la mayoría de las veces ni eso).
Cuenta (código, un artista que se mira todos los días de la semana): antes las canciones se volvían a pedir cada 2 días (3,5 veces por semana, 2 páginas cada vez) y los discos cada
3 (2,3 veces, 2 páginas): ≈ 7 + 4,7 = **11,7 peticiones por artista y semana**; ahora una ronda por semana: **4**, o sea unas 3 veces menos (el revisor lo contó en ~4 contra ~1,7
por artista y semana: el mismo orden). Además la pared y el dorado de un artista ya pedido se abren desde el disco (milisegundos) en vez de 4 viajes a Spotify. Lo que de verdad
ahorre dependerá del repertorio del bar: no se midió allí.

### 14.2 Ocultar las canciones explícitas de Spotify (el 9)
- **El mando**: clave `spotify_sin_explicitas` de `rocola_os.txt` (declarada por la función `spotify`; **0 de fábrica: la rocola hace exactamente lo de hoy**) e interruptor en
  Ctrl+F3 → Spotify → «Qué hace», al final: «Ocultar las canciones explícitas de Spotify» / «No salen en el buscador ni en los discos de Spotify. Tu música no cambia.».
  Vale al momento: la siguiente búsqueda, el siguiente disco que se abre y la siguiente pared ya salen sin ellas. **Lo que ya está en pantalla no se rehace** (una lista que se
  veía antes de encenderlo puede traer todavía una explícita; por eso el segundo seguro de abajo).
- **Dónde se lee `explicit`**: en `LeeCancion` de la API (la búsqueda, las canciones de un disco, las páginas de «Lo mejor de», los atajos y las listas de la cuenta pasan todos por
  ahí): la canción guarda `Explicita` = 1, 0, −1 («no se sabe»: lo guardado en el disco de antes, que no traía el dato) o −2 («Spotify no lo dijo en esta respuesta»). La memoria de la pantalla ya lo lleva (es el mismo objeto) y la memoria de disco lo guarda como **un 13.º campo al
  final de la línea de la canción** (vacío = no se sabe; el lector de antes ignora campos de más y el de ahora lee las líneas viejas como «no se sabe»).
- **Lo guardado de antes no trae el dato → se vuelve a pedir, no se enseña ni se esconde a ciegas.** La memoria de disco guardaba un resumen sin `explicit`. Con el interruptor
  **encendido**, una búsqueda, un disco o una página guardados con alguna canción «sin saber» **no se sirven ni del disco ni de la memoria de la pantalla** (se vuelven a pedir:
  una petición más, una sola vez por cosa; la respuesta nueva ya lo trae y se guarda así). Sin red o con Spotify frenando se sirve la vieja y esas canciones **no salen** (una
  canción −1 nunca sale con el interruptor encendido). **Apagado no se mira nada de esto**: ni se compara ni se vuelve a pedir. Si Spotify dejara de mandar el campo, con el
  interruptor encendido no saldría ninguna canción de Spotify (lo seguro; se apunta una vez en la bitácora). **−1 y −2 se esconden los dos, pero solo −1 se vuelve a pedir**: el
  primer arreglo de esta entrega (revisando el parche a medias) distinguió los dos casos, porque con un solo «no se sabe» una respuesta de Spotify sin el campo se habría vuelto a
  pedir en cada búsqueda para siempre (la respuesta nueva tampoco lo trae).
- **Qué se esconde**: (a) el buscador, en sus dos caminos (`RocolaOsSpotifyMezcla2` del buscador nuevo y la mezcla de antes), **antes de puntuar y de contar el tope**: lo que entra en
  el sitio de una escondida es lo siguiente de la lista de siempre y el orden de lo demás no cambia; (b) la lista de un disco o lista de Spotify (`RocolaOsSpotifyCatalogoLlena`): el
  disco sale con las demás; **si todas son explícitas el disco no se abre** y avisa «Este disco solo tiene canciones explícitas» (desde el buscador no se entra; desde una pared entra
  vacío, con el aviso); un disco abierto antes de cambiar el interruptor se rehace de la memoria al volver a abrirlo; (c) el disco dorado: se arma sin ellas (con el interruptor
  encendido es otro disco, clave `…:sinexp`) y una explícita escondida **no gasta el título**: si su otra edición es la limpia, esa sí entra; **una explícita que tienes tú en MP3
  se queda en su sitio** (suena desde tu archivo: tu música no cambia); (d) «Tus más escuchadas» y «Escuchado hace poco»; (e) las tarjetas de Genius (apagado de fábrica); (f) el
  diccionario de sugerencias no aprende los títulos que se saben explícitos (no se sugiere lo que luego no sale).
- **NUNCA se pide ni se cobra** (`RocolaOsSpotifyCatalogoPide`, y otra vez en `RocolaOsSpotifyPide`, por donde pasa TODA pedida de Spotify): con el interruptor encendido una canción
  explícita o «sin saber» no entra a la cola, no cobra y dice «Esa canción no está disponible» (bitácora: «no se pidio …: es explicita»). La sustitución invisible (tu MP3 sonando desde
  su misma grabación de Spotify) no se toca.
- **Decisiones**: el disco con todas explícitas no se abre (un disco vacío sin explicación confunde); lo «sin saber» se esconde (lo seguro); la explícita tuya del dorado se queda;
  el interruptor no rehace lo ya dibujado.

### 14.3 Pruebas
`--prueba-buscador-spotify` (con su carpeta de memoria: 20 comprobaciones `S2:` nuevas: los tiempos, el campo con sus tres valores 1/0/−1/−2, la memoria de disco con y sin él, apagado y
encendido, con y sin red, la fecha de 5, 8 y 15 días de una pared; con el programa final 50 bien y 0 mal) y `--prueba-unica-spotify` (los tiempos y la clave; 17 bien y 0 mal).
La API falsa de `catalogo` dice `explicit=true` en las pistas pares de «Los Inventados», en «Tonada del Eco N» con N múltiplo de 3, en el dueto de «Duetos» (disco explícito
entero) y en la «Cancion Lejana 1» de la primera edición de «Otra Banda»; escribe `explicitas.txt` con sus ids y `/control/sinexplicit` quita el campo. Escenas nuevas de
`catalogo/prueba.sh` (todas dos arranques, apagado y encendido, con captura): `explicitas` (el buscador), `explicitasdisco` (la lista de un disco), `explicitasdorado` (el disco
dorado: la explícita no gasta el título; en la escena se baja a la 3.ª, la edición limpia, porque la 1.ª es tu MP3) y `explicitaspide` (la guarda: ni entra ni cobra la explícita ni
la «sin saber»; la limpia cobra 1). Con el interruptor apagado, las mismas escenas dan lo de siempre. Con el programa final: `explicitas` 7 bien, `explicitasdisco` 4,
`explicitasdorado` 5, `explicitaspide` y `unidades` bien, `memoria` bien (cuatro arranques: 4, 0, 1 y 4 peticiones).
