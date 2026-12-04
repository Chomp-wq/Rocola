# Encargo TS (sistema-49): «Música desde la app de Spotify» dentro de la rocola (la música de la casa)

Lee primero `sistema/rocola/Xp/OBRA_49/encargos/obra2-base.md` (las reglas comunes; lo que aquí se dice de distinto MANDA sobre ella) y, en
`AGENTS.md`, la entrada del 4-12-2026 «Decisiones del usuario del 4 de diciembre de 2026, para sistema-49, al ver TRES maquetas…»,
su punto (1) (la decisión) y la de la petición («en configuración pon un apartado que diga teléfono…», con lo ACLARADO EL MISMO DÍA). LA MAQUETA APROBADA:
`sistema/rocola/Xp/OBRA_49/maquetas/telefono/` (`index.html`, apartado 4 «Lo que ven los clientes con el modo encendido» y su opción A; y
`LEEME.md`, «NOTAS TÉCNICAS», §4 «Cómo sabría la rocola lo que suena desde la app de Spotify»). Cómo es Spotify en la rocola hoy:
`sistema/rocola/Xp/FASE11_spotify-xp.md` y el código `RocolaOs/RocolaOs.Spotify*.cs`.

ESTE ENCARGO VA A LA VEZ QUE OTRO: el encargo TE (`obra49-telefono.md`) hace el teléfono (la página, el QR, la sección «Teléfono» de Ctrl+F3)
y el interruptor. TÚ haces lo que el interruptor provoca DENTRO de la rocola. Os une `RocolaOs/RocolaOs.MusicaCasa.cs`, que los DOS escribís
IGUAL, letra por letra: cópialo tal cual de `obra49-telefono.md`, apartado «El contrato» (no le añadas nada). Tú escribes `SuenaDeLaCasa`.

## Lo distinto de la base para este encargo
- Tu letra: **TS**. Tu carpeta de trabajo: `/root/rocola-trabajo/obra49-TS` (compila a `.../bin`; baterías en `.../w`).
- EL PROGRAMA DE REFERENCIA: `/root/rocola-trabajo/ref-7c28269`.
- Tus ganchos libres: **g830 a g839** (lo esperado: los del rótulo junto a los créditos y la marquita de lo que suena, si no se pueden sin ellos).
- A la vez trabajan: el encargo S2 en el catálogo y el buscador de Spotify (`RocolaOs.SpotifyCatalogo*.cs`, `DiscoDorado*`: no los toques),
  el L en la letra del cielo (su rótulo «Letra: LRCLIB» va, chico y tenue, en la fila de «AHORA SUENA» del panel del reposo: tu marquita no debe
  chocar con él), el F en las fiestas y el TE en el teléfono.
- Commits: en español (qué y por qué), terminando cada mensaje SOLO con la línea exacta
  `Claude-Session: https://claude.ai/code/session_01Vz78CueNJw13ZR418LLYtR` (ninguna «Co-Authored-By», ningún nombre de modelo de IA).

## Lo que decidió el dueño (todo lo recomendado)
- **Con el modo APAGADO, TODO COMO HOY**: `NoPedido` (`RocolaOs.Spotify.cs` ≈ 1501) pausa lo que Soloist toque sin que la rocola lo pidiera, nada
  suena sin créditos. Sin `ROCOLA_OS` o con Spotify apagado, nada de esto existe. Comprobarlo con la batería de Spotify de siempre.
- **Con el modo ENCENDIDO** (`RocolaOsMusicaCasa.Encendida`): lo que el dueño ponga desde la APP DE SPOTIFY en el aparato de la rocola suena sin
  créditos: es una canción «PUESTA POR LA CASA». Recomendación de cómo (decide tú, con el código delante, y explícalo): que cada canción de la casa
  entre como una PEDIDA SIN CRÉDITO marcada «de la casa» (así la fuente `RocolaOs.SpotifyFuente.cs`, «Ahora suena», la portada, la letra, el modo
  noche y el volumen general funcionan como con cualquier pedida), por el camino que hoy sigue una pedida de Spotify. Una de la casa: NO cobra ni
  devuelve nada (ningún crédito, ni al cortarse), NO cuenta para lo más sonado, la semana, «Lo más pedido», el diario de Spotify como pedida (si
  quieres, un contador aparte «casa») ni para la regla de no repetir la última; SÍ puede guardar su medida por id como las pedidas que suenan
  enteras (ayuda a la siguiente vez); su volumen la primera vez, el de una de Spotify sin medir (como hoy). Cada una se apunta en la bitácora de
  Spotify («casa: …»). Mientras suena una de la casa, `RocolaOsMusicaCasa.SuenaDeLaCasa = true` (la página del teléfono lo enseña).
- **Las pedidas pagadas con el modo encendido: la opción A** («espera su turno y suena después»): (1) una pedida pagada NUNCA corta una de la casa
  a la mitad: queda en la fila («En cola: N») y suena en cuanto acaba la de la casa; (2) una de la casa NUNCA corta una pagada: si Soloist empieza
  algo de la app mientras suena (o va a sonar) una pagada, la rocola lo pausa al momento, como hoy, pero LO RECUERDA; (3) cuando se acaba la fila
  pagada, si el modo sigue encendido, la rocola le devuelve la palabra a la app: si Soloist quedó pausado en la canción de la casa, la reanuda
  (sin `uri`, desde donde iba); si después de una pedida de Spotify pagada Soloist ya cambió de contexto, le da `play` a la canción de la casa que
  recordó. Que el cliente oiga lo suyo es lo que manda; volver a lo de la casa es «lo mejor que se pueda». LO QUE NO SE PUEDE COMPROBAR AQUÍ (Soloist
  de verdad: si deja reanudar, qué hace la cola de la app de Spotify tras un `play` de la rocola): apúntalo en la bitácora con detalle y dilo en el
  informe.
- **Lo que ven los clientes: LAS DOS** (`index.html`, apartado 4): (a) la marquita **«★ Puesta por la casa»** en «Ahora suena» mientras suena una
  de la casa (en la franja de lo que suena de la pared y el buscador y en «AHORA SUENA» del reposo, donde XP pone el nombre y el artista; chica,
  que se lea y sin mover nada de lo que XP pinta); y (b) mientras el modo está encendido, el letrerito discreto **«Música de la casa · encendida»**
  junto a la pastilla de los créditos (donde salgan los créditos). Con el aspecto de las pastillas de XP; regla 3 (todo texto a 4,5:1); a 1024x768 y
  1920x1080. Las tuyas que suenan desde Spotify «por mejor calidad» (la sustitución invisible) siguen SIN NINGUNA marca.
- **Al APAGAR el modo** (desde la rocola o el teléfono) **DECISIÓN DE LA SESIÓN, el dueño puede cambiarla**: la canción de la casa que suena se para
  como hoy se para una «NO PEDIDO» (con el fundido de corte de siempre) y la rocola vuelve a lo de hoy al momento (la fila pagada sigue). Al
  arrancar el programa, el modo está apagado (es del contrato: vive en la memoria).
- Un riesgo para el informe: con el modo encendido, CUALQUIERA que pueda mandar música al aparato de la rocola desde Spotify (si Soloist deja a otros
  del WiFi del bar, por Spotify Connect) también sonaría gratis. Mira en la documentación de Soloist si se puede saber o limitar; no modifiques
  Soloist.

## Cómo se prueba
- Compila (0 errores, los 10 avisos de siempre), `ganchos.py` TODO BIEN, `--prueba-unica` 0 mal.
- Para probar: el modo se enciende al arrancar SOLO en las pruebas: con `ROCOLA_MUSICA_CASA_PRUEBA=1` Y `ROCOLA_PULSA` puesta (las dos; en el bar
  nunca está `ROCOLA_PULSA`), tu código llama a `RocolaOsMusicaCasa.Enciende("prueba")`; y con `ROCOLA_PULSA` un paso para apagarlo a media escena.
- El Soloist falso de las pruebas (`Pruebas/RocolaOs/spotify-xp/`, el que ya finge «NO PEDIDO») aprende lo que haga falta: que «la app» ponga una
  canción, que pase sola a la siguiente, que reanude. Escenas nuevas en `spotify-xp` (o una batería nueva `Pruebas/RocolaOs/musica-casa/prueba.sh`):
  modo apagado = como hoy (pausa y bitácora «NO PEDIDO»); encendido: la de la app suena entera sin créditos (lo sonado por la tarjeta: que haya
  sonido), la siguiente de la app también; una pagada durante la de la casa espera y suena después y después vuelve la de la casa; la de la casa que
  llega durante una pagada espera; apagar a media canción la para; los créditos y lo más sonado no cambian; reabrir (SIGUSR1) deja el modo apagado.
- La batería `spotify-xp` ENTERA y `sustitucion` (cada MAL comparado con la referencia: con la referencia también hay escenas que fallan por la carga).
- Todas las baterías con `setsid nohup flock -o /root/rocola-trabajo/fase11/pesado.lock bash -c '…; touch MARCA' > LOG 2>&1 < /dev/null &` y
  esperando la marca (no con la tarea de fondo de tu herramienta). Dentro de ese candado no compiles con `flock pesado.lock`.
- CAPTURAS para el dueño a 1024x768 y 1920x1080: la marquita en la pared, en el buscador y en el reposo, y el letrerito junto a los créditos.
  MÍRALAS TÚ antes de entregar.

## El informe
Además de lo de la base: cómo entra una de la casa (qué es por dentro), la opción A paso a paso con lo que no se pudo comprobar con el Soloist de
verdad, los ganchos (antes y después), los números de cada prueba, la ruta de las capturas, el riesgo de Spotify Connect. NO toques `AGENTS.md`
ni `PENDIENTE.md`.
