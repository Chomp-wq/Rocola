# Encargo E (sistema-49): la sección «Actualizaciones» de Ctrl+F3, con lo que quedó a medias del paquete U1

Lee primero `sistema/rocola/Xp/OBRA_49/encargos/obra2-base.md` (las reglas comunes; lo que aquí se dice de distinto MANDA sobre ella), la
PRIMERA entrada de `AGENTS.md` (la petición del dueño del 4-12-2026 sobre las actualizaciones, ENTERA) y en `PENDIENTE.md` §1a el renglón
**«LAS ACTUALIZACIONES EN CTRL+F3»**. Después `sistema/rocola/Xp/OBRA_49/LEEME.md` y el encargo viejo
`sistema/rocola/Xp/OBRA_49/encargos/obra2-U1.md` (las mejoras 4, 7 y 3 de la lista del dueño).

## Lo distinto de la base para este encargo
- Tu letra: **E**. Tu carpeta de trabajo: `/root/rocola-trabajo/obra49-E` (compila a `.../obra49-E/bin`; baterías en `.../obra49-E/w`).
  El candado de las baterías pesadas: `/root/rocola-trabajo/fase11/pesado.lock` (otros dos programadores lo usan a la vez: espera tu turno).
- EL PROGRAMA DE REFERENCIA (la rama sin tus cambios) ya está compilado en `/root/rocola-trabajo/ref-e80bfb7`.
- La regla «HASTA LAS 19:30 UTC…» de la base NO vale aquí.
- Tus ganchos libres: **g730 a g739** (lo ideal: ninguno).
- Commits: en español (qué y por qué), terminando cada mensaje con la línea exacta
  `Claude-Session: https://claude.ai/code/session_01Vz78CueNJw13ZR418LLYtR` y sin ningún nombre de modelo de IA.
- Otros dos programadores trabajan a la vez: uno en las teclas (`Plataforma/TeclasLinux.cs`, `Nativo/PantallaRocola.Vistas.cs`,
  `Nativo/PantallaRocola.Teclado.cs`, `Nativo/Hoja.Entrada.cs`) y otro en la calma del cielo (`RocolaOs/RocolaOs.Cielo*.cs`, un gancho en
  `Codigo/Form1.cs`). NO toques esos archivos.
- **«ROCOLA EN CASA» Y SU BUZÓN SE VAN A QUITAR** (decisión del dueño del 4-12-2026; AGENTS.md): NADA de lo tuyo puede depender de
  `usr/bin/rocola-buzon`. Si el camino que hoy existe para algo (buscar ya, reiniciar el equipo cuando esté libre) pasa por el buzón,
  muévelo a un sitio que no se vaya (el lanzador `usr/bin/rocola`, `S99rocola`, el programa) y deja el buzón usándolo igual mientras exista.

## Trabajo en DOS FASES (para que el orquestador revise entre una y otra)

### FASE 1: terminar U1 (las mejoras 4, 7 y 3)
1. Aplica en tu rama el trabajo a medias: `git am -3 --keep-cr sistema/rocola/Xp/OBRA_49/a-medias/U1/*.patch` (choca solo en
   `sistema/rocola/Pruebas/Lanzador/prueba.sh`, que se puso al día después con el BusyBox del sistema: junta las dos versiones a mano).
2. REVÍSALO LÍNEA POR LÍNEA contra `obra2-U1.md` (nadie lo revisó: trátalo como código de otro que puede estar mal o a medias), arregla lo
   que esté mal y termina lo que falte. Cambio respecto a `obra2-U1.md`: el interruptor «Instalar las actualizaciones de madrugada» y el
   texto «Hay un sistema nuevo esperando…» NO van en Equipo sino en la sección nueva «Actualizaciones» de la fase 2 (en la fase 1 déjalos
   en Equipo si te es más fácil probarlos, y en la fase 2 los mueves).
3. Pruebas de U1 como dice `obra2-U1.md` (sus órdenes, `unica`, `vida`, `sistema/rocola/Pruebas/Lanzador`, `salida-audio`), comparando
   cada MAL con la referencia.
4. **PARA AL TERMINAR LA FASE 1** y entrega un informe de la fase 1 (el de la base: qué estaba mal en lo heredado y qué arreglaste, qué
   terminaste, números, commits). El orquestador lo revisa y te manda seguir con la fase 2 por mensaje.

### FASE 2: la sección «Actualizaciones» (petición del dueño del 4-12-2026, primera entrada de AGENTS.md)
Una sección nueva en la columna de la ventana única («Actualizaciones», con su luz: verde al día, ámbar si hay algo nuevo o se está
bajando, roja si algo falló), con el aspecto de las demás (mira cómo se declaran en `RocolaOs/RocolaOs.Unica.cs` y las demás
`RocolaOs.Unica*.cs`). Sin maqueta aparte (son piezas de la ventana del dueño): al terminar, capturas.

**EL SISTEMA**
- Qué versión corre (`/usr/lib/rocola-xp/version`, `version.txt` del sistema, lo que use hoy el buzón para decirlo) y cuál es la última
  publicada (lo que pregunta `rocola-actualiza` a GitHub).
- **«Buscar ahora»**: pregunta a GitHub sin bajar nada (hoy solo lo pedía el buzón con `/run/rocola-buscar-ya`; este botón lo sustituye).
- **«Descargar»** con su PROGRESO: qué archivo, MB bajados de cuántos, %, velocidad y cuánto falta; después «Comprobando…» (sha256) y
  «Preparando…» (descomprimir y escribir la otra copia A/B) con su avance (al descomprimir, lo escrito contra el tamaño sin comprimir: los
  4 últimos bytes del `.gz`). **«Detener»** mientras baja: corta sin dejar restos y SIN marcar la versión como mala.
- Cuando está LISTA: **«Reiniciar ahora»** (pide confirmar; si hay algo sonando, créditos o cola, lo dice en la confirmación) que
  reinicia el equipo por la vía que CONSERVA créditos, cola y lo que suena (la de los reinicios propios de Rocola OS; COMPRUEBA de punta a
  punta que NO pase por el SIGTERM del botón de poder, que borra el estado: AGENTS.md, aclaración del 8-11-2026 sobre el apagado) o
  **«Más tarde»** (entra al siguiente encendido, o sola de madrugada con el interruptor «Instalar las actualizaciones de madrugada»
  -`actualiza_madrugada`, de la fase 1-, que va en esta sección).
- Después del reinicio: «Ya tienes el sistema N» o, en ROJO, que volvió a la anterior y por qué (`sistema-malas`, lo que deje el
  initramfs o el lanzador).
- Las últimas líneas de `rocola_actualizaciones.txt` (la bitácora de las actualizaciones; búscala).
- **«Actualizarse sola»**: el interruptor de `actualizar_solo=` de `/rocola/datos/rocola_config.txt` (lo lee hoy `rocola-actualiza`;
  rocola-xp nunca tuvo su mando). De fábrica ENCENDIDO (decisión del 1-11-2026; el orquestador le preguntará al dueño). Comprueba qué hace
  de verdad apagado (que siga MIRANDO si hay una nueva, para decirlo en la sección, pero que no la baje sola) y dilo en el renglón.

**POR DENTRO (lo que falta en `usr/bin/rocola-actualiza`)**: hoy baja con `curl -fsSL` sin progreso y solo deja una frase en
`/run/rocola-actualiza.txt`, que el programa no lee. Hace falta:
- Un ESTADO que el programa lea (cada 0,5 s con la sección abierta; nada con ella cerrada): un archivo de `clave=valor` en `/run`
  (fase -mirando, al_dia, hay_nueva, bajando, comprobando, preparando, lista, detenido, error-, la versión nueva, el archivo, bytes,
  total -el `size` de cada archivo en la respuesta de GitHub-, la velocidad o lo necesario para calcularla, el error en palabras
  sencillas, la hora), escrito de forma ATÓMICA (a un temporal y `mv`). El tamaño de lo bajado sin `stat` y sin leer el archivo entero cada
  medio segundo (`ls -ln`, `wc -c` NO: lee 150 MB cada vez).
- Las órdenes que el programa necesita (mirar sin bajar, bajar ahora, detener, reiniciar para instalar), llamadas por su nombre sin
  intérprete de por medio y sin texto del usuario en la línea; que dos a la vez no choquen (el cerrojo que ya tiene).
- Que NADA cambie en lo que hace hoy cuando nadie toca la sección (la búsqueda de cada hora de `S99rocola`, el `/run/rocola-disco-revisar`,
  la prueba del sistema nuevo, `sistema-malas`).
- BusyBox ash (sin bashismos y sin `stat`); probado con `busybox ash`; cualquier prueba que llegue a `reboot` o `killall`, dentro de
  `unshare -p` con órdenes falsas delante en el `PATH` (como `sistema/rocola/Pruebas/Lanzador`). NUNCA reinicies ni cambies la hora de esta
  máquina.

**EL PAQUETE DE PORTADAS** (`RocolaOsPgPaquete`, `RocolaOs/RocolaOs.ParedPortadas.cs`; el paquete de verdad ya está publicado: 39 260
portadas, 6 partes de ~150 MB, manifiesto `rocola_portadas.txt` en la publicación «catalogo»)
- La versión del paquete puesto, cuántas portadas trae, cuántas partes van bajadas de cuántas, los MB, y cuándo se miró por última vez.
- **«Buscar portadas nuevas»** (hoy se mira sola una vez al día, `rocola_portadas_mirado.txt`) y **«Descargar»** con su PROGRESO (parte N
  de M, MB, %, velocidad), **«Detener»** (sin dejar restos; lo ya bajado y comprobado se queda) y el sitio libre en el disco antes de
  empezar (si no cabe, dilo y no empieces). Hoy ya baja solo las partes que faltan o cambiaron (sha256): falta contar los bytes.
- De paso, la versión del catálogo abierto.
- Todo de fondo (nice 19 / hilos de fondo), sin tocar lo que ve el cliente.

**PRUEBAS**
- Con el GitHub falso de las pruebas (`ROCOLA_API`, `ROCOLA_DATOS`, `ROCOLA_DISCO`, `ROCOLA_RUN`; mira `sistema/rocola/Pruebas/Lanzador/gh_falso.py`
  y las baterías que ya lo usan) y una DESCARGA LENTA para ver el progreso moverse: buscar (al día / hay nueva), descargar con su avance,
  detener a medias (sin restos, la versión no queda como mala), descargar otra vez, lista, «Más tarde», «Reiniciar ahora» con `reboot`
  falso (que conserve créditos y cola: compruébalo con la rocola entera fuera de pantalla), y el error sin red. Lo mismo con el paquete de
  portadas (un manifiesto y dos partes chicas falsas, una lenta).
- Escenas nuevas en `Pruebas/RocolaOs/unica/prueba.sh` (al final, nombres que empiecen por `actualiza`) y lo que haga falta en
  `sistema/rocola/Pruebas/Lanzador`.
- `--prueba-unica` entera bien con la sección nueva dentro; ganchos TODO BIEN; 0 errores y 10 avisos.
- CAPTURAS a 1024x768 de la sección: al día, hay una nueva, bajando (a medias), comprobando, lista (con la confirmación de «Reiniciar
  ahora» con créditos y cola), volvió a la anterior (rojo), y el paquete de portadas bajando. Míralas tú (nada cortado ni montado) y deja
  la lista con su ruta en el informe.
- Documenta en `sistema/ACT_sistema-activa.md` (apartado nuevo al final) y en `sistema/rocola/Xp/REDISENO_AJUSTES/PROPUESTA.md` («Dónde
  quedó cada cosa»). NO toques `AGENTS.md` ni `PENDIENTE.md`.
