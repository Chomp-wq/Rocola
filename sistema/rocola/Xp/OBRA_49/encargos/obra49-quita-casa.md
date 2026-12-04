# Encargo Q (sistema-49): quitar «Rocola en casa» y su buzón

Lee primero `sistema/rocola/Xp/OBRA_49/encargos/obra2-base.md` (las reglas comunes; lo que aquí se dice de distinto MANDA sobre ella) y, en
`AGENTS.md`, la entrada del 4-12-2026 «Petición y decisión del usuario del 4 de diciembre de 2026, para sistema-49 («en configuración pon un
apartado que diga teléfono…»)», su punto (2): «ROCOLA EN CASA» SE ELIMINA (el programa de la PC `sistema/casa`, su compilación
`.github/workflows/rocola-casa.yml`, el buzón de la rocola `rocola-buzon`, su arranque en `S99rocola`, la orden «ajuste» y lo que SOLO
existía para él); el repositorio privado del buzón lo borra el dueño. Sustituye la decisión del 7-11-2026 («Rocola en casa» y el buzón) y lo
de «la rocola a distancia» del paquete V del 2-12-2026 (`REVISION_MEJORAS_2026-12-02.md`). Lo que lo sustituye YA ESTÁ en la rama: sacar la
bitácora y el diagnóstico a una memoria USB (Ctrl+F3 -> Equipo, encargo G) y la sección «Actualizaciones» con «Buscar ahora» (encargo E).

## Lo distinto de la base para este encargo
- Tu letra: **Q**. Tu carpeta de trabajo: `/root/rocola-trabajo/obra49-Q` (compila a `.../obra49-Q/bin`; baterías en `.../obra49-Q/w`).
  El candado de las baterías pesadas: `/root/rocola-trabajo/fase11/pesado.lock` (otros programadores lo usan: espera tu turno).
- EL PROGRAMA DE REFERENCIA: el orquestador te dice en el mensaje de arranque cuál usar.
- Tus ganchos libres: ninguno (no toques `Codigo/`).
- Commits: en español (qué y por qué), terminando cada mensaje SOLO con la línea exacta
  `Claude-Session: https://claude.ai/code/session_01Vz78CueNJw13ZR418LLYtR` (ninguna «Co-Authored-By», ningún nombre de modelo de IA).

## Lo que hay que hacer
1. **PRIMERO EL INVENTARIO** (antes de borrar nada, y en el informe): busca TODO lo que nombra el buzón o «Rocola en casa» (`grep -rn`
   `buzon`, `rocola-buzon`, `rocola_buzon`, `casa`, `Rocola en casa`, `rocola-casa`, `/run/rocola-` en `sistema/`, `.github/`,
   `sistema/rocola/Xp/RocolaOs`, `Nativo`, `Plataforma`, `Pruebas`, los documentos) y, para cada cosa, di: qué hace, quién más la usa, y si
   SE VA (solo existía para el buzón), SE QUEDA (otra cosa la usa: por ejemplo `/run/rocola-vivo.txt` lo guarda la memoria USB y lo usará la
   página del teléfono; la sección «Actualizaciones» puede usar algún archivo de `/run`) o SE ADAPTA (un texto que manda a «Rocola en casa»
   pasa a decir la memoria USB o Ctrl+F3). Ojo con las órdenes que el buzón dejaba en `/run` y la rocola atiende (reiniciar el programa o el
   equipo «cuando esté libre», el diagnóstico a pedido, buscar actualización ya, apagar): si NADA más las pide, se quitan del programa y de
   los guiones; si algo las usa (la madrugada, «Reiniciar ahora», el lanzador), se quedan.
2. **QUITAR**: `sistema/casa/` entero, `.github/workflows/rocola-casa.yml`, `usr/bin/rocola-buzon` y su arranque en
   `etc/init.d/S99rocola`, lo que `rocola-instalar` hace para la llave del buzón (`rocola_buzon.txt`), lo del programa que solo existía para
   el buzón (según el inventario), y sus pruebas (las del buzón en `Pruebas/RocolaOs/vida/prueba.sh` y donde estén). La llave que ya esté
   en una rocola (`rocola_buzon.txt` en los datos): que la rocola la quite una vez al arrancar (a la Papelera de Archivos, 0600 como las
   demás llaves, o borrada: decide y dilo), y la de GitHub (`rocola_github.txt`) SE QUEDA si `rocola-actualiza` la usa.
3. **LOS TEXTOS**: todo lo que el dueño lee (en la ventana, en avisos, en la consola de mantenimiento, en los guiones) y decía «Rocola en
   casa», «el buzón», «desde casa» o «reiniciar el equipo ya desde casa», al día (por ejemplo `rocola-actualiza` escribe «entra al siguiente
   encendido (o con «reiniciar el equipo ya» desde casa)»). Los documentos del proyecto: una nota corta en cada uno que hablaba del buzón
   diciendo que se quitó el 4-12-2026 y qué lo sustituye (no reescribas la historia); `sistema/casa/LEEME.md` se va con su carpeta.
4. **LOS GUIONES SIGUEN SIENDO BusyBox ash** (sin bashismos, sin `stat`); las pruebas que lleguen a `killall`, `reboot` o `poweroff` dentro
   de `unshare -p`. La compilación RÁPIDA del sistema debe seguir sirviendo (lo borrado del `rootfs_overlay` se quita: mira `sistema/rapida.sh`
   y dilo).

## Cómo se prueba
- Compila (0 errores, los 10 avisos de siempre), `ganchos.py` TODO BIEN.
- Las pruebas de los guiones del sistema que tocan lo que cambiaste (`sistema/rocola/Pruebas/Lanzador`, `Pruebas/RocolaOs/vida/prueba.sh`
  sin lo del buzón, `sistema/rocola/Pruebas/Soloist` si tocaste `rocola-soloist`) con ash de BusyBox; y que `S99rocola` arranque sin el buzón.
- `--prueba-unica` entera; las baterías `unica` y `vida` enteras (con el candado; cada MAL comparado con la referencia).
- `grep` final: no queda nada que nombre al buzón o a «Rocola en casa» salvo las notas históricas de los documentos (lista cada una).

## El informe
Además de lo de la base: el inventario (qué se fue, qué se quedó y por qué, qué se adaptó), las pruebas con sus números, y lo que el dueño
tiene que hacer (borrar el repositorio privado del buzón en GitHub; nada más). NO toques `AGENTS.md` ni `PENDIENTE.md`.
