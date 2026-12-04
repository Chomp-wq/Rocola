# Encargo SV (sistema-49): lo que el cliente ve de Spotify (mejoras 8, 10 y 11)

Lee primero `sistema/rocola/Xp/OBRA_49/encargos/obra2-base.md` (las reglas comunes; lo que aquí se dice de distinto MANDA sobre ella) y, en
`AGENTS.md`, la entrada del 4-12-2026 «Decisiones del usuario del 4 de diciembre de 2026, para sistema-49, al ver TRES maquetas…», su punto (2).
LA MAQUETA APROBADA: `sistema/rocola/Xp/OBRA_49/maquetas/spotify/` (`index.html` con las imágenes de antes y después, y SOBRE TODO `LEEME.md`,
«Notas técnicas para quien lo programe»: dónde vive cada cosa y qué se reusa). Cómo es Spotify hoy: `sistema/rocola/Xp/FASE11_spotify-xp.md` y
`FASE11_catalogo.md`; el buscador nuevo: `sistema/rocola/Xp/REDISENO_BUSCADOR/PROPUESTA.md`.

## Lo distinto de la base para este encargo
- Tu letra: **SV**. Tu carpeta de trabajo: `/root/rocola-trabajo/obra49-SV` (compila a `.../bin`; baterías en `.../w`).
- EL PROGRAMA DE REFERENCIA: compila tú la rama principal tal como la recibes (el commit de donde parte tu worktree) en `/root/rocola-trabajo/obra49-SV/ref`
  y compara contra ella (la de `ref-7c28269` no trae «ocultar las explícitas», que ya está juntado).
- Tus ganchos libres: **g850 a g859**.
- A la vez trabajan: TS («Música desde la app de Spotify»: el núcleo `RocolaOs.Spotify.cs` y una marquita «★ Puesta por la casa» en la franja de lo
  que suena; NO usa el hueco a la derecha del artista, que es el tuyo), TE (el teléfono), L (la letra del cielo; su rótulo «Letra: LRCLIB» va en la
  fila de «AHORA SUENA» del reposo), F (las fiestas), Q (quita «Rocola en casa»). No toques sus archivos. Lo tuyo, en archivos tuyos de `RocolaOs/`.
- Commits: en español (qué y por qué), terminando cada mensaje SOLO con la línea exacta
  `Claude-Session: https://claude.ai/code/session_01Vz78CueNJw13ZR418LLYtR` (ninguna «Co-Authored-By», ningún nombre de modelo de IA).

## Lo que decidió el dueño (todo lo recomendado, con UN cambio en los textos)
**EL CAMBIO DEL DUEÑO EN LOS TEXTOS:** «los mensajes que dicen tipo, solo tu música, quítalos, que solo diga Spotify no disponible y así». En
TODO lo de este encargo el aviso dice **«Spotify no disponible»** (o «Spotify no disponible ahora» donde quepa) y nada más: ningún texto tipo «solo tu
música», «lo tuyo funciona», «elige de tu música». Revisa también los avisos que ya existen y que tu trabajo toque.

1. **«Lo más pedido de la semana» bajo el teclado, opción A (una sola lista).** Antes de escribir, el hueco de debajo del teclado (el panel V4 de
   `RocolaOs.BuscadorSugerencias*.cs`) enseña las cinco más pedidas de la semana, TUYAS Y DE SPOTIFY MEZCLADAS, de la más pedida a la menos; las de
   Spotify con la marquita verde en lugar de la notita; cinco renglones como hoy, nada cambia de tamaño ni de sitio. PONER en una de Spotify la pide con
   su crédito por `RocolaOsSpotifyPide`, como cualquier pedida de Spotify (y si Spotify no puede tocar, el punto 3). Las tuyas que suenan desde
   Spotify «por mejor calidad» cuentan como TUYAS (`EsSustituida`). Con «Ocultar las canciones explícitas» encendido, una explícita (o sin saber) no sale.
2. **Sin pedidas en la semana: NADA, como hoy** (el panel no sale).
5. **Recordar 7 días** el nombre, el artista, la duración y el uri de lo pedido de Spotify (NADA más: sin portada) en un archivo al lado de
   `rocola_semana.txt` (por ejemplo `rocola_semana_spotify.txt`, con su fecha y la misma poda de 7 días; escrito al ENTRAR la pedida, no al sonar; las
   devueltas no cuentan si hoy no cuentan en `rocola_semana.txt`: haz lo mismo que la semana de XP). Cero peticiones a la API.
3. **Si Spotify no puede tocar, opción A: las tarjetas se quedan APAGADAS en su sitio.** Cuando `RocolaOsSpotify.PuedePedir` dice que no, o el
   catálogo está «sin red», frenado (429) o con la llave rechazada (403): las tarjetas de Spotify del buscador se ven atenuadas con la marquita, arriba
   el aviso corto **«Spotify no disponible ahora»**, la flecha PASA DE LARGO sobre las apagadas, con el ratón un aviso chiquito («Spotify no disponible»)
   sin quitar el turno ni cobrar; tus tarjetas, normales. Lo mismo en la pared de un artista de Spotify y en el disco dorado (el aviso, en el sitio de
   la maqueta, `pared_A`: una pastilla chica arriba a la derecha que dice «Spotify no disponible»). Las sugerencias de abajo, mientras tanto, solo
   ofrecen lo que se puede pedir. Al volver Spotify, las tarjetas se encienden EN SU MISMO LUGAR con un fundido corto y el aviso se va solo. NADA se
   mueve de sitio. Que el cambio de «puede» a «no puede» no parpadee (un margen de un par de segundos antes de apagar y de encender).
4. **«Cargando de Spotify…», SÍ**, con las reglas de la maqueta: el anillito (el de `RocolaOs.BuscadorCargando.cs`) y «Cargando de Spotify…» en el
   hueco libre a la DERECHA DEL NOMBRE DEL ARTISTA en la franja de lo que suena (pared, buscador y la franja «AHORA SUENA» del reposo); sale solo si el
   silencio del principio dura más de 0,7 s, una vez fuera se queda 1 s como mínimo, se va con el primer sonido; NUNCA con las tuyas, tampoco con las
   tuyas que suenan desde Spotify por calidad (sería delatarlas); nunca tapa lo que se está eligiendo. Si Spotify no empieza en 15 s, lo de hoy (el
   aviso y el crédito de vuelta).

Las reglas del cielo vivo y de la pantalla siguen: todo texto se lee (4,5:1), nada de lo que ya hay cambia de lugar, mientras alguien elige nada llama
la atención de más (sin parpadeos), nada suena sin créditos, nada cambia cómo se cobra ni cómo se devuelve. Sin `ROCOLA_OS` o con Spotify apagado, nada
de esto existe (XP tal cual).

## Cómo se prueba
- Compila (0 errores, los 10 avisos de siempre), `ganchos.py` TODO BIEN, `--prueba-unica` 0 mal, `--prueba-unica-spotify`, `--prueba-buscador-spotify`.
- Una orden `--prueba-spotify-vista` con las cuentas: la lista mezclada (orden por veces, empates, la sustituida cuenta como tuya, la poda de 7 días, las
  explícitas), cuándo se apaga y se enciende Spotify (el margen), los tiempos de «Cargando» (0,7 s, 1 s mínimo, primer sonido, nunca con una tuya).
- Escenas nuevas en `Pruebas/RocolaOs/catalogo/` y `buscador2/sugerencias.sh` (con la API falsa y el Soloist falso que ya hay): la lista de la semana
  con una de Spotify (PONER la pide y cobra), sin pedidas (no sale), Spotify caído (tarjetas apagadas, la flecha las salta, el clic no cobra, el texto
  es «Spotify no disponible», al volver se encienden en su sitio: compara la posición de cada tarjeta antes y después), la pared y el disco dorado
  apagados, «Cargando» con un Soloist falso que tarda en dar el primer sonido (sale) y uno que tarda poco (no sale), y una tuya sustituida (no sale).
- Las baterías `catalogo`, `buscador2` (con `sugerencias.sh`) y `spotify-xp` ENTERAS: cada MAL comparado con tu referencia (con la máquina cargada hay
  escenas que fallan igual con ella).
- Todas las baterías con `setsid nohup flock -o /root/rocola-trabajo/fase11/pesado.lock bash -c '…; touch MARCA' > LOG 2>&1 < /dev/null &` y esperando
  la marca (no con la tarea de fondo de tu herramienta). Dentro de ese candado no compiles con `flock pesado.lock`.
- CAPTURAS para el dueño a 1024x768 y 1920x1080, como las de la maqueta: la lista de la semana mezclada, el buscador con Spotify no disponible, la
  pared de un artista y el disco dorado apagados, «Cargando de Spotify…» en la pared, el buscador y el reposo. MÍRALAS TÚ y compáralas con la maqueta.

## El informe
Además de lo de la base: lo hecho de cada punto y dónde, los ganchos (antes y después), los números de cada prueba, la ruta de las capturas y lo que no
se puede probar sin Spotify y Soloist de verdad. NO toques `AGENTS.md` ni `PENDIENTE.md`.
