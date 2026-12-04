# Maqueta de Spotify (encargo MS, sistema-49)

`index.html` es la página para el dueño (teléfono y computadora; las imágenes van al lado). No se programó nada del programa.
Tres mejoras de la lista del 2-12-2026 que ve el cliente: 8 (lo más pedido de Spotify bajo el teclado), 10 (no ofrecer Spotify si no puede tocar) y 11 («Cargando de Spotify…»).

## De dónde sale cada imagen
- `hoy-*`: capturas REALES de la rocola de referencia (`/root/rocola-trabajo/ref-e80bfb7`, JIT, 1024x768 fuera de pantalla), con la API de Spotify FALSA y el Soloist FALSO de las baterías
  (`Pruebas/RocolaOs/catalogo` y `buscador2/sugerencias.sh`, datos inventados). `fuentes/escenas-fin.sh` (se pega tras la cabecera de `catalogo/prueba.sh`) saca las de Spotify;
  `sugerencias.sh semana vacia` saca `S-semana-0` y `S-vacia-0` (el panel de lo más pedido y el hueco vacío).
- `prop-*`: la captura sin lo propuesto con lo propuesto dibujado encima en Python (Pillow, fuente DejaVu como las capturas): `fuentes/lib.py`, `f8.py`, `f10.py`, `f11.py`
  (rutas de trabajo en `/root/rocola-trabajo/obra49-MS`: `cap/` y `cap2/` con las capturas).
- Es una IMITACIÓN. Retoques que NO son del programa: el aviso «Espera un momento…» de `hoy-10-pedir` está dibujado (la captura no lo cazó); en `hoy-10-buscador` y las propuestas 10 tres tarjetas
  se repintaron como canciones «tuyas» para tener una mezcla (la biblioteca de prueba no trae nada que case con la búsqueda de Spotify falsa); la franja de abajo de las capturas
  de la 11 estaba en 0:01 o 0:05 y se retocó a 0:00 (barra y reloj); la propuesta B de la 10 (solo lo tuyo) se armó sobre el hueco de otra captura, con restos de cielo ligeramente distintos.
- No pude: capturar el reposo con música («AHORA SUENA») con una de Spotify (la prueba no lo alcanzó); el aviso de la 11 va dibujado solo en la franja de abajo, que es la misma del reposo en su parte baja. Tampoco vi el momento real de silencio (el Soloist falso empieza al instante).
- La API falsa y el Soloist falso usados se copiaron de las carpetas compartidas de `fase11/catalogo` (compilados de otra rama; solo se les puso encima el `Program.cs` de esta).

## Notas técnicas para quien lo programe
**8. Lo más pedido de Spotify de la semana.** `rocola_semana.txt` (`RocolaOs.AtraccionSemana*.cs`, líneas `AAAA-MM-DD|veces|ruta`, ventana móvil de 7 días) guarda solo rutas de archivo; para Spotify haría falta un archivo
al lado (p. ej. `rocola_semana_spotify.txt`: fecha, veces, uri, título, artista, duración; nada más) con la misma poda de 7 días, escrito al ENTRAR una pedida de Spotify (`RocolaOsSpotifyPide`) y no al sonar. Es lo permitido por sus términos:
datos mínimos, con fecha, que caducan (como la memoria temporal de `RocolaOs.SpotifyCatalogoMemoria.cs`); sin portada (los renglones del panel `BuscadorSugerencias*` no llevan portada, solo la notita; la marquita se dibuja como la de la cabecera de pared `RocolaOs.ParedIcono.cs`/`ParedLetrero.cs`).
PONER debe pasar por `RocolaOsSpotifyPide` (como el resto de pedidas de Spotify) con `Pistas[uri]`. Cero peticiones a la API. Se reusan: el panel V4 y su `Renglon`, el orden por veces, la marquita de Spotify. Las sustituidas (tuyas que suenan de Spotify) no se cuentan como de Spotify (`EsSustituida`).

**10. Si Spotify no puede tocar.** `RocolaOsSpotify.PuedePedir(out motivo)` (`RocolaOs.Spotify.cs`): Soloist sin WebSocket, sin sesión, sordo, congelado, reiniciándose o con reinicio pedido; además el catálogo ya tiene «sin red» y 429/403 recordados (`api=` del estado del catálogo). El dibujo del buscador y las paredes tendría que preguntarlo al pintar (son banderas, barato) y apagar la tarjeta; la selección con flechas debe saltar las apagadas. Se reusan `RocolaOs.BuscadorEspera.cs` (casillas de Spotify) y `ShowSearchToast`. Ojo: con la opción B las tarjetas se reordenan; con la A no.

**11. Cargando.** `RocolaOsSpotifyFuente.CuadrosSonido` (== 0 hasta que llega el primer sonido de Soloist) y `FasePedida` (Mandada/Suena) dicen cuándo; la pantalla puede preguntarlo en la franja (lo que suena es un `Track.Path` con «spotify:» y sin `EsSustituida`). Los 0,7 s y el mínimo de 1 s van en la propia pantalla (reloj). Se reusa el anillo de `RocolaOs.BuscadorCargando.cs`.

**No comprobado:** nada con Soloist ni Spotify reales ni el silencio verdadero; las medidas (35 px por renglón en la variante B) son de la imagen, no del programa.
