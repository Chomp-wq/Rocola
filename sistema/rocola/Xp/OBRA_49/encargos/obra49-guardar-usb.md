# Encargo G (sistema-49): «Guardar el diagnóstico en una memoria USB» (Ctrl+F3 -> Equipo)

Lee primero `sistema/rocola/Xp/OBRA_49/encargos/obra2-base.md` (las reglas comunes; lo que aquí se dice de distinto MANDA sobre ella) y, en
`AGENTS.md`, la entrada del 4-12-2026 «Petición y decisión del usuario del 4 de diciembre de 2026, para sistema-49 («en configuración pon un
apartado que diga teléfono…»)», punto (2): «Rocola en casa» y su buzón SE ELIMINAN, pero ANTES tiene que existir otra forma de sacar de la
rocola la bitácora y el diagnóstico, «o “Guardar el diagnóstico en una memoria USB” en Ctrl+F3 -> Equipo». Eso es este encargo. Lee también
las reglas del gestor de archivos (entradas del 20 y 21-11-2026: las USB de solo lectura salvo copiar desde ellas; las llaves 0600 y nunca
enseñadas) y lo que el buzón sube hoy (`sistema/board/rocola/rootfs_overlay/usr/bin/rocola-buzon`: `registros`, `archivo NOMBRE`,
`diagnostico`, la lista de lo que deja sacar y lo que NUNCA: las llaves y la cuenta de Spotify).

## Lo distinto de la base para este encargo
- Tu letra: **G**. Tu carpeta de trabajo: `/root/rocola-trabajo/obra49-G` (compila a `.../obra49-G/bin`; baterías en `.../obra49-G/w`).
  El candado de las baterías pesadas: `/root/rocola-trabajo/fase11/pesado.lock` (otros programadores lo usan: espera tu turno).
- EL PROGRAMA DE REFERENCIA ya está compilado en `/root/rocola-trabajo/ref-e80bfb7`.
- La regla «HASTA LAS 19:30 UTC…» de la base NO vale aquí. Tus ganchos libres: **g790 a g799** (lo esperado: ninguno).
- Commits: en español (qué y por qué), terminando cada mensaje SOLO con la línea exacta
  `Claude-Session: https://claude.ai/code/session_01Vz78CueNJw13ZR418LLYtR` (ninguna «Co-Authored-By», ningún nombre de modelo de IA).
- Tus archivos: archivos NUEVOS tuyos (`RocolaOs.GuardaUsb*.cs` o parecido), lo mínimo en `RocolaOs.UnicaEquipo.cs` (tu tarjeta, en un bloque
  marcado «(G)»), lo que necesites de `RocolaOs.Archivos.cs` para encontrar y montar las USB (USA lo que ya hay; si hay que añadir un montaje
  con escritura, una función nueva aparte, sin cambiar las de solo lectura), y `Pruebas/RocolaOs/archivos/` o una batería nueva tuya. Otros
  programadores trabajan a la vez en el cielo, la pared, la cadena de sonido, el modo noche y la sección «Actualizaciones»: no toques lo suyo.

- OJO CON EL CANDADO: la batería `cadena-nueva` (y otras que compilan el Soloist falso o la API falsa) toma por dentro el mismo `pesado.lock`: si la corres con `flock -o` sobre él se queda trabada para siempre; exporta antes `FALSO=/root/rocola-trabajo/obra49-N/falso`. La cola del candado es LARGA (horas): junta tus baterías en un solo guion que tome el candado UNA vez, y las escenas cortas que no miden tiempos puedes correrlas sin él (con nice).
- La sección «Actualizaciones» ya está juntada (`RocolaOs.UnicaActualizaciones.cs`): no la toques.

## Lo que hay que hacer
1. En Ctrl+F3 -> Equipo -> «La rocola» (desde el 4-12-2026 Equipo tiene tres pestañas: «El monitor», «La rocola» con CALIDAD DE LA IMAGEN, EL DISCO DE LA MÚSICA y ESTADO, y «Hora y reinicio»; tu tarjeta va en «La rocola», columna derecha, debajo de EL DISCO DE LA MÚSICA, donde hay sitio; `--prueba-unica` da MAL si una página no cabe sin desplazar, a 1024x768 y a 1920x1080), una tarjeta **«SACAR LA BITÁCORA»** con el mismo aspecto de las demás: un renglón que explique para qué
   sirve («Guarda en una memoria USB lo que hace falta para revisar la rocola desde otra computadora: las bitácoras, el diagnóstico y el estado
   del equipo. Nunca guarda llaves ni contraseñas.»), el botón **«Guardar en la memoria USB»** (en gris, con el motivo, si no hay ninguna USB
   puesta o no se puede escribir en ella) y, al terminar, el aviso con lo que pasó («Listo: se guardó en la memoria USB, en la carpeta
   rocola-2026-12-04-2140. Ya puedes quitarla.» o el motivo de un fallo). Si hay varias USB, que se pueda elegir (o la primera y dilo).
2. **QUÉ SE GUARDA** (en una carpeta nueva `rocola-AAAA-MM-DD-HHMM` en la raíz de la USB; nunca se pisa ni se borra nada de lo que ya tiene):
   las bitácoras de la rocola (`rocola_os_bitacora.txt` y sus `.1`, `rocola_error.txt`, `rocola.txt` del lanzador, `rocola_actualizaciones.txt`,
   `sistema.txt` del disco, `rocola-arranque.txt`, `rocola-discos.txt`), las tablas que sirven para revisar el sonido y Spotify
   (`rocola_medida_nueva.txt`, `rocola_spotify_dias.txt`, la ficha de la biblioteca si existe), el último informe de «Diagnóstico completo» si lo
   hay, `/run/rocola-vivo.txt`, `dmesg`, `/proc/bus/input/devices` (LAS PLACAS DE LOS BOTONES Y EL MONEDERO: lo que falta para las teclas),
   `/proc/asound/cards`, la versión del sistema y del programa, y un `LEEME.txt` con la fecha, la versión y la lista de lo que se guardó. Toma
   como base la lista que el buzón deja sacar (`archivo NOMBRE` y `registros`); si algo de esa lista no lo pones, di por qué.
   **NUNCA**: ninguna llave (`rocola_github.txt`, `rocola_buzon.txt`, `rocola_genius.txt`, las de Spotify y Soloist, cualquier archivo 0600),
   la cuenta de Spotify, ni los datos de Soloist. Compruébalo con una prueba que busque en lo guardado los nombres y el contenido de las llaves
   de prueba.
3. **ESCRIBIR EN LA USB SIN ROMPER LAS REGLAS**: hoy las USB se montan de solo lectura (salvo para copiar DESDE ellas). Para esto se monta con
   escritura SOLO lo que dura el guardado, en un punto aparte, se escribe, se hace `sync` y se desmonta (o se vuelve a solo lectura); si algo
   falla a medias, lo escrito a medias se quita y se dice. Qué sistemas de archivos se aceptan (FAT32 y exFAT seguro; NTFS solo si `ntfs3` lo
   deja montar limpio con escritura, sin forzar nunca: mira lo que hace el instalador con un NTFS «sucio») y qué se dice con uno que no.
   Que no deje la USB montada con escritura si la rocola se cierra a la mitad. Todo de fondo (un hilo, nice), sin congelar la ventana ni tocar
   lo que ve el cliente; con la memoria casi llena, lo que quepa y dilo. Si hace falta un guion del sistema para montar (por permisos),
   en BusyBox ash, sin `stat`, y dilo.
4. Que también se pueda pedir sin teclado ni ratón (los botones de la rocola mueven la ventana como siempre) y que quede apuntado en la
   bitácora («[equipo] guardado en la USB: N archivos, X MB»).

## Cómo se prueba
- Una orden `--prueba-guarda-usb` con una carpeta que hace de USB (sin montar nada: lo de montar, con un falso que se pueda cambiar por
  variable de entorno): qué se guarda, que NINGUNA llave sale (ni por nombre ni por contenido), que no pisa una carpeta que ya está, que con la
  memoria llena dice lo que pasó, que un fallo a medias no deja nada a medias.
- La rocola entera fuera de pantalla con `ROCOLA_PULSA` (como `unica/prueba.sh`: `S:toca:Unica:<nombre del mando>`): abrir Equipo, pulsar el
  botón, ver el aviso de «Listo» y lo guardado en la carpeta falsa. Capturas a 1024x768 de la tarjeta (sin USB, con USB, al terminar).
- Lo de montar de verdad (FAT32 en un archivo con `mkfs.vfat` y `mount -o loop`, si esta máquina lo deja; si no, dilo).
- `--prueba-unica` entera, `unica/prueba.sh` (las escenas de Equipo) y `archivos/prueba.sh`, comparando cada MAL con la referencia; ganchos
  TODO BIEN; 0 errores y 10 avisos.

## El informe
Además de lo de la base: la lista de lo que se guarda (y lo que no, y por qué), cómo se monta y desmonta, los sistemas de archivos
aceptados, las rutas de las capturas. Documenta en `REDISENO_AJUSTES/PROPUESTA.md` («Dónde quedó cada cosa») y en el documento del gestor de
archivos que corresponda. NO toques `AGENTS.md` ni `PENDIENTE.md`.
