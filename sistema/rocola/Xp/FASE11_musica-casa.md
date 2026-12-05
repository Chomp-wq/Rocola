# Música desde la app de Spotify (sistema-49, encargo TS)

Decisión del dueño del 4-12-2026 (`OBRA_49/encargos/obra49-musica-casa.md`): con el interruptor «Música desde la app de Spotify» ENCENDIDO
(solo lo enciende un teléfono enlazado; la rocola solo lo apaga; vive en la memoria y cada arranque empieza apagado: `RocolaOs.MusicaCasa.cs`),
lo que el dueño pone desde la APP de Spotify en el aparato «Rocola» (Soloist) suena SIN créditos como una «puesta por la casa». Apagado, todo
es como hoy: lo que Soloist toca sin que la rocola lo pidiera es un NO PEDIDO y se pausa.

## Cómo entra una canción de la casa
1. `NoPedido` (hilo de Spotify) ve que Soloist toca una `spotify:track:` que ninguna pedida viva pidió. Con el interruptor encendido NO la pausa:
   se la ofrece a la pantalla (encargo `casa-oferta`) con lo que dice Soloist (título, artista, disco, duración, portada).
2. La pantalla (`RocolaOsCasaOferta`) decide: **entra** (nada pagado suena ni espera), **ocupada** (algo pagado suena o espera), **espera** (aún suena la
   de la casa anterior) o **apagada**.
3. Entra: un `PlayItem` de Spotify a la cola de XP y `PlayNext()`, SIN `AddItem` (ni crédito, ni `RecordPlay`, ni «no repetir la última»). Su
   fuente (`RocolaOsFuenteSpotify`) toma la marca (`RocolaOsCasaReg.Toma`): `DeLaCasa = true` y `SinDevolver = true`. El núcleo no manda `play`
   (Soloist ya la toca), la pasa a «suena» y nunca devuelve ni cobra. Así funcionan igual el «Ahora suena», la portada, la letra, el modo noche y
   el volumen.
4. Al acabar no se pausa a Soloist: lo que siga en la app se ofrece solo. Un corte (la app pausa, otra bocina, red) acaba la de la casa sin
   seguirla ni devolver nada.

## La opción A (lo pagado manda)
- Una pagada nunca corta a una de la casa: espera en la cola de XP y suena detrás.
- Una de la casa nunca corta a una pagada: si Soloist toca algo de la app mientras suena o espera algo pagado, se pausa al momento y se RECUERDA.
- Cuando acaba lo pagado y el interruptor sigue encendido (1,5 s libre), la rocola devuelve la palabra a la app: `play` sin uri si Soloist sigue
  en esa canción (en pausa); `play` con la uri recordada (desde el principio) si Soloist cambió de contexto (por ejemplo tras una pagada de Spotify).
- SIN COMPROBAR con un Soloist de verdad: `play` sin uri retoma la canción en pausa; qué hace la cola de la app tras un `play uri` de la rocola;
  que Soloist mande de verdad título, artista y portada en `playback_state`. La bitácora de Spotify lo dice todo con renglones «casa: …».

## Lo que no cuenta ni se guarda
Ganchos (`Codigo/`, `GANCHOS.tsv`): g830 (`AddItem`: no repetir la última), g831 (`SaveState`: no se guarda en el estado vivo; tras un apagón se
devolvería como un crédito que nadie pagó), g832 (`RefundCredit`: no hay crédito que devolver) y g833 (la marquita en la franja del reposo).
Lo de Spotify ya no contaba para lo más sonado (g20); el diario y `sonadas` tampoco cuentan la de la casa.

## Lo que ve el cliente
- Marquita dorada «★ Puesta por la casa»: en el reposo, junto al rótulo «A H O R A   S U E N A» de la franja (g833; la textura de la franja se
  rehace con `CambioElPanelDeReposo`); en pared, disco y buscador, a la derecha del título de lo que suena (pintor del cielo vivo, antes de la interfaz).
  No usa el hueco a la derecha del nombre del artista (es del encargo SV) ni el de «Letra: LRCLIB».
- Letrerito «Música de la casa · encendida» a la izquierda de la pastilla de los créditos (pintor del cielo vivo; con el cielo vivo apagado no sale).
- Las tuyas sustituidas por Spotify (`calidad_spotify`) NO llevan marquita: no son `DeLaCasa`.

## Riesgo: Spotify Connect
Mientras el interruptor está encendido, cualquiera que pueda mandar música al aparato «Rocola» por Spotify Connect la haría sonar gratis. Hoy Soloist
está emparejado a la cuenta del dueño; no se ha comprobado qué hace Soloist con otras cuentas de la misma red (descubrimiento local). Mitigación:
el interruptor nace apagado en cada arranque, solo lo cambia un teléfono enlazado y la bitácora dice quién lo encendió. No se modifica Soloist.

## Pruebas
`Pruebas/RocolaOs/musica-casa/prueba.sh PROGRAMA [escenas]` (reusa la instalación de `spotify-xp`): apagado, casa, siguiente, pagada, ocupada, apaga,
estadistica. En pruebas el «teléfono» es `ROCOLA_MUSICA_CASA_PRUEBA=1` y el archivo `$ROCOLA_RUN/rocola-xp/spotify/casa-prueba` («enciende NOMBRE», «apaga»).
