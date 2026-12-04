#!/bin/bash
# LA PRUEBA DE «LA ROCOLA SE DEJA VER Y MANDAR DESDE CASA» (paquete V, 2-12-2026): RocolaOs/RocolaOs.Vida.cs y usr/bin/rocola-buzon.
#   bash prueba.sh PROGRAMA [partes]
#   PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA (NativeAOT)
#   partes (todas de fabrica):
#     buzon     rocola-buzon (con el BusyBox de esta maquina, «busybox ash», y un GitHub de mentira: Pruebas/Lanzador/gh_falso.py, que aqui solo se
#               usa, no se toca): lo «cuando este libre» (espera, se hace al estar libre, 6 horas, cancelar), la orden «ajuste» con una rocola
#               de mentira que contesta, el diagnostico a pedido, el estado (vivo solo con la rocola abierta y fresco, modo-seguro, sin-musica,
#               datos libres, errores de 24 h) y que sin rocola_buzon.txt no busca llaves en cada vuelta (G2-07)
#     vivo      la rocola entera fuera de pantalla: /run/rocola-vivo.txt con y sin nada sonando (moneda y una cancion), libre=1 con ROCOLA_LIBRE_MIN=0,
#               la orden «ajuste» de punta a punta (una clave buena se aplica y se guarda, una que no existe, un valor malo y un nombre de llave
#               se rechazan) y que el archivo se borra al cerrarse
#     madrugada (U1, 4-12-2026) reiniciar sola de madrugada para instalar un sistema nuevo (RocolaOs.ActualizaMadrugada.cs), la rocola entera con
#               ROCOLA_LANZADOR=1: libre unos segundos (ROCOLA_ACTUALIZA_LIBRE_S), con un sistema esperando (/run/rocola-reinicio-sistema) y dentro del
#               horario: deja la marca de los datos, /run/rocola-reinicia-equipo-ya con el motivo y se cierra con 0 por la via que conserva el estado
#               (SIGUSR1: TaskManagerClosing, nunca WindowsShutDown). NO lo hace: sin el lanzador, con el interruptor apagado, fuera del horario, sin
#               sistema esperando, con un credito puesto (no esta libre) ni si ya se reinicio por ese mismo sistema. (El reinicio del equipo en si,
#               sin SIGTERM a la rocola, lo prueba Pruebas/Lanzador, caso «equipo».)
#   W: la carpeta de trabajo (por defecto /root/rocola-trabajo/mjV-w/vida); DATOS0: los datos de partida de las escenas de ventanas
# TODO DENTRO DE UN ESPACIO DE PROCESOS APARTE (unshare -p): rocola-buzon llama a killall, reboot y poweroff de BusyBox (que su shell corre como
# applets, sin pasar por el PATH) y la maquina de pruebas la comparten otros: asi solo ven los procesos de esta prueba
if [ -z "${VIDA_NS:-}" ]; then VIDA_NS=1 exec unshare -p -f --mount-proc bash "$0" "$@"; fi
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd); SIS=$(cd "$XP/../.." && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [partes]}"; shift
partes="${*:-buzon vivo madrugada}"
W=${W:-/root/rocola-trabajo/mjV-w/vida}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
BUZON="$SIS/board/rocola/rootfs_overlay/usr/bin/rocola-buzon"
FALSO="$XP/../Pruebas/Lanzador/gh_falso.py"
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
rm -rf "$W"; mkdir -p "$W"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
contiene() { grep -qF -- "$2" "$1" 2>/dev/null; }
nocontiene() { ! grep -qF -- "$2" "$1" 2>/dev/null; }
valor() { sed -n "s/^$2=//p" "$1" 2>/dev/null | tr -d '\r' | head -1; }

# ---------------------------------------------------------------- el buzon
if [[ " $partes " == *" buzon "* ]]; then
  echo "== buzon"
  B="$W/buzon"; mkdir -p "$B/gh/repo" "$B/run" "$B/datos/xp" "$B/disco/rocola-os" "$B/bin"
  python3 -I "$FALSO" "$B/gh" "$B/puerto" > /dev/null 2>&1 &
  FP=$!
  for i in $(seq 1 50); do [ -s "$B/puerto" ] && break; sleep 0.1; done
  API="http://127.0.0.1:$(cat "$B/puerto")"
  # una «rocola-xp» de mentira para pidof (un sleep con ese nombre) y una que contesta a la orden ajuste
  cp "$(command -v sleep)" "$B/bin/rocola-xp"
  printf 'llave-de-prueba\nprueba/buzon\n' > "$B/datos/rocola_buzon.txt"; chmod 600 "$B/datos/rocola_buzon.txt"
  corre() { env ROCOLA_API="$API" ROCOLA_DATOS="$B/datos" ROCOLA_XP_DATOS="$B/datos/xp" ROCOLA_RUN="$B/run" ROCOLA_DISCO="$B/disco" ROCOLA_XP_BIN="$B/bin/rocola-xp" busybox ash "$BUZON" una > "$B/salida.txt" 2>&1; }
  respuestas() { jq -r '.[] | .id + ":" + .orden + ":" + .respuesta' "$B/gh/repo/rocola/respuestas.json" 2>/dev/null; }
  vivo() { printf 'formato=1\nsuena=0\nlibre=%s\n' "$1" > "$B/run/rocola-vivo.txt"; }   # (fresco: acaba de escribirse)
  ( cd "$B/bin" && exec -a rocola-xp ./rocola-xp 600 ) & RP=$!; echo $RP > "$B/rp"
  sleep 0.3

  # 1. sin «ya»: espera (libre=0), y no se hace nada
  vivo 0
  echo '[{"id":"1","orden":"reiniciar_programa","arg":""},{"id":"2","orden":"apagar","arg":""},{"id":"3","orden":"reiniciar_equipo","arg":""}]' > "$B/gh/ordenes.json"
  corre
  si "sin «ya» y la rocola ocupada: las tres esperan (pendientes)" test "$(grep -c '' "$B/run/rocola-buzon.d/pendientes" 2>/dev/null)" = 3
  si "no se hizo nada: ni aviso de reinicio ni orden de apagar/reiniciar el equipo" bash -c "[ ! -e '$B/run/rocola-reinicia-programa-ya' ] && [ ! -e '$B/run/rocola-buzon.d/reiniciar' ]"
  si "y la respuesta dice que espera a que este libre" contiene <(respuestas) "esperando a que la rocola este libre"
  # 2. la rocola queda libre: se hacen (el programa, y el equipo; «apagar» y «reiniciar_equipo» ponen su marca: gana la ultima)
  vivo 1
  corre
  si "libre=1: reiniciar_programa deja su aviso «ya» (lo atiende el lanzador, conserva creditos y cola)" test -e "$B/run/rocola-reinicia-programa-ya"
  si "libre=1: las ordenes de equipo se hicieron (pendientes vacio)" bash -c "[ ! -s '$B/run/rocola-buzon.d/pendientes' ]"
  si "libre=1: las respuestas dicen «ahora»" bash -c "r=\$(jq -r '.[] | .id + \":\" + .respuesta' '$B/gh/repo/rocola/respuestas.json'); echo \"\$r\" | grep -q '^1:el programa se reinicia ahora' && echo \"\$r\" | grep -q '^3:reiniciando el equipo ahora'"
  si "el apagado o reinicio del equipo se apunta en rocola_actualizaciones.txt" contiene "$B/datos/rocola_actualizaciones.txt" "pedido desde casa (ya)"
  wait $RP 2>/dev/null; st=$?
  si "el reinicio del equipo cierra la rocola con SIGUSR1 (sale 138: conserva creditos y cola), nunca con SIGTERM (143) ni cortada (137)" test $st = 138
  # 3. un archivo de vivo viejo (60 s) o ninguno no vale: con la rocola abierta y sin archivo fresco, sigue esperando
  ( cd "$B/bin" && exec -a rocola-xp ./rocola-xp 600 ) & RP=$!; echo $RP > "$B/rp"; sleep 0.3
  rm -f "$B/run/rocola-reinicia-programa-ya" "$B/run/rocola-buzon.d/reiniciar"; : > "$B/datos/rocola_buzon_hechas.txt"
  vivo 1; touch -d '@'"$(( $(date +%s) - 300 ))" "$B/run/rocola-vivo.txt"
  echo '[{"id":"21","orden":"reiniciar_programa","arg":""}]' > "$B/gh/ordenes.json"
  corre
  si "con vivo.txt de hace 5 minutos no se da por libre (la rocola pudo cerrarse o trabarse)" bash -c "[ ! -e '$B/run/rocola-reinicia-programa-ya' ] && [ -s '$B/run/rocola-buzon.d/pendientes' ]"
  # 4. 6 horas
  printf '21\treiniciar_programa\t%s\n' "$(( $(date +%s) - 21700 ))" > "$B/run/rocola-buzon.d/pendientes"
  corre
  si "a las 6 horas sin momento libre lo dice y no hace nada" bash -c "[ ! -e '$B/run/rocola-reinicia-programa-ya' ] && [ ! -s '$B/run/rocola-buzon.d/pendientes' ] && jq -r '.[].respuesta' '$B/gh/repo/rocola/respuestas.json' | grep -q 'en 6 horas la rocola no estuvo libre'"
  # 5. cancelar
  vivo 0
  echo '[{"id":"31","orden":"apagar","arg":""},{"id":"32","orden":"cancelar","arg":""}]' > "$B/gh/ordenes.json"
  corre
  si "«cancelar» quita lo que esperaba (nada pendiente, y lo dice)" bash -c "[ ! -s '$B/run/rocola-buzon.d/pendientes' ] && jq -r '.[].respuesta' '$B/gh/repo/rocola/respuestas.json' | grep -q 'quitado lo que esperaba'"
  # 6. con «ya», al momento aunque este ocupada
  echo '[{"id":"41","orden":"reiniciar_programa","arg":"ya"}]' > "$B/gh/ordenes.json"
  rm -f "$B/run/rocola-reinicia-programa-ya"; corre
  si "con «ya»: al momento, con la rocola ocupada" test -e "$B/run/rocola-reinicia-programa-ya"
  # 7. el diagnostico: pendiente y, al estar libre, el pedido para el programa
  rm -f "$B/run/rocola-reinicia-programa-ya"; vivo 0
  echo '[{"id":"51","orden":"diagnostico","arg":""}]' > "$B/gh/ordenes.json"; corre
  si "diagnostico sin «ya»: espera y no deja el pedido todavia" bash -c "[ ! -e '$B/run/rocola-pide-diagnostico' ] && grep -q diagnostico '$B/run/rocola-buzon.d/pendientes'"
  vivo 1; corre
  si "diagnostico con la rocola libre: deja /run/rocola-pide-diagnostico y apunta el pedido" bash -c "[ -e '$B/run/rocola-pide-diagnostico' ] && [ -s '$B/run/rocola-buzon.d/diag_pedido' ]"
  sleep 1; printf 'informe\n' > "$B/datos/xp/rocola_diagnostico_2026-12-02_1200.txt"
  corre
  si "cuando el programa deja su informe (rocola_diagnostico_FECHA.txt), el buzon lo sube" test -s "$B/gh/repo/rocola/archivos/rocola_diagnostico.txt"
  # 8. la orden ajuste: una rocola de mentira que contesta (el latido de 1 s)
  : > "$B/datos/rocola_buzon_hechas.txt"
  ( while :; do if [ -f "$B/run/rocola-ajuste" ]; then l=$(cat "$B/run/rocola-ajuste"); rm -f "$B/run/rocola-ajuste"; echo "recibido: $l" > "$B/run/ajuste-visto.txt"; echo "bien: $l" > "$B/run/rocola-ajuste-respuesta.n"; mv "$B/run/rocola-ajuste-respuesta.n" "$B/run/rocola-ajuste-respuesta"; fi; sleep 0.2; done ) & AP=$!
  echo '[{"id":"61","orden":"ajuste","arg":"pared_paginas=50"}]' > "$B/gh/ordenes.json"; corre
  si "ajuste: la orden llega a la rocola como «clave=valor» y su respuesta sube tal cual" bash -c "[ \"\$(cat '$B/run/ajuste-visto.txt')\" = 'recibido: pared_paginas=50' ] && jq -r '.[] | select(.id==\"61\") | .respuesta' '$B/gh/repo/rocola/respuestas.json' | grep -qx 'bien: pared_paginas=50'"
  rm -f "$B/run/ajuste-visto.txt"
  printf '[{"id":"62","orden":"ajuste","arg":"sin igual"},{"id":"63","orden":"ajuste","arg":""},{"id":"64","orden":"ajuste","arg":"MAYUS=1"}]' > "$B/gh/ordenes.json"; corre
  si "ajuste mal escrito (sin «=», vacio, clave en mayusculas): se rechaza en el buzon, sin molestar a la rocola" bash -c "[ ! -e '$B/run/ajuste-visto.txt' ] && [ \$(jq -r '.[] | select(.id==\"62\" or .id==\"63\" or .id==\"64\") | .respuesta' '$B/gh/repo/rocola/respuestas.json' | grep -c '^ajuste') = 3 ]"
  largo=$(head -c 400 /dev/zero | tr '\0' 'a')
  printf '[{"id":"65","orden":"ajuste","arg":"%s=1"},{"id":"66","orden":"ajuste","arg":"a=1\\u0001"}]' "$largo" > "$B/gh/ordenes.json"; corre
  si "ajuste demasiado largo o con un caracter de control: rechazado" bash -c "[ ! -e '$B/run/ajuste-visto.txt' ] && jq -r '.[] | select(.id==\"65\") | .respuesta' '$B/gh/repo/rocola/respuestas.json' | grep -q demasiado && jq -r '.[] | select(.id==\"66\") | .respuesta' '$B/gh/repo/rocola/respuestas.json' | grep -q 'caracteres de control'"
  kill $AP 2>/dev/null; wait $AP 2>/dev/null
  echo '[{"id":"67","orden":"ajuste","arg":"pared_paginas=60"}]' > "$B/gh/ordenes.json"; corre
  si "ajuste sin que la rocola conteste en 8 s: lo dice y no deja el pedido colgado" bash -c "jq -r '.[] | select(.id==\"67\") | .respuesta' '$B/gh/repo/rocola/respuestas.json' | grep -q 'no contesto' && [ ! -e '$B/run/rocola-ajuste' ]"
  si "ninguna llave en las respuestas ni en lo que dijo el buzon" bash -c "! grep -rq 'llave-de-prueba' '$B/gh/repo' '$B/run/rocola-buzon.txt' '$B/salida.txt'"
  # 9. el estado
  vivo 1; printf 'suena=1\ntitulo=Una\n' > "$B/run/rocola-vivo.txt"; printf 'la rocola se cayo 4 veces\n' > "$B/run/rocola-modo-seguro"; printf 'sin carpetas\n' > "$B/run/rocola-sin-musica"
  hoy=$(date '+%Y-%m-%d'); viejo=$(date -d "@$(( $(date +%s) - 200000 ))" '+%Y-%m-%d')
  printf '%s 10:00:00  [uno]\r\nboom\r\n\r\n%s 10:00:00  [dos]\r\n%s 09:00:00  [tres]\r\n' "$viejo" "$hoy" "$hoy" > "$B/datos/xp/rocola_error.txt"
  rm -f "$B/run/rocola-buzon.d/ultimo"; corre
  E="$B/gh/repo/rocola/estado.json"
  si "estado: rocola.vivo lleva lo de la rocola abierta" bash -c "jq -r .rocola.vivo '$E' | grep -q '^titulo=Una'"
  si "estado: modo_seguro y sin_musica (V8)" bash -c "jq -r .rocola.modo_seguro '$E' | grep -q 'se cayo 4 veces' && jq -r .rocola.sin_musica '$E' | grep -q 'sin carpetas'"
  si "estado: errores de las ultimas 24 h = 2 (el de ayer no cuenta; el total sigue siendo de todo el archivo)" bash -c "[ \"\$(jq .errores.ultimas_24h '$E')\" = 2 ] && [ \"\$(jq .errores.total_lineas '$E')\" -ge 5 ]"
  si "estado: datos_libres_mb es un numero" bash -c "[ \"\$(jq -r '.equipo.datos_libres_mb|type' '$E')\" = number ]"
  kill $RP 2>/dev/null; wait $RP 2>/dev/null
  rm -f "$B/run/rocola-buzon.d/ultimo"; corre
  si "estado con la rocola cerrada: vivo vacio (un archivo viejo no se sube como si fuera de ahora)" bash -c "[ -z \"\$(jq -r .rocola.vivo '$E')\" ]"
  # 10. G2-07: sin rocola_buzon.txt (la llave prestada) la busqueda de llaves no corre en cada vuelta
  rm -f "$B/datos/rocola_buzon.txt"; printf 'llave-prestada\n' > "$B/datos/rocola_github.txt"; chmod 600 "$B/datos/rocola_github.txt"
  rm -f "$B/run/rocola-buzon.d/busco_llave"; corre
  m1=$(cat "$B/run/rocola-buzon.d/busco_llave" 2>/dev/null)
  si "G2-07: la primera vuelta busca (y apunta cuando)" test -n "$m1"
  echo "$(( $(date +%s) - 20 ))" > "$B/run/rocola-buzon.d/busco_llave"; corre
  si "G2-07: la segunda, 20 s despues y sin rocola_buzon.txt, NO vuelve a buscar (la marca queda como estaba)" test "$(cat "$B/run/rocola-buzon.d/busco_llave")" = "$(( $(date +%s) - 20 ))" -o "$(( $(date +%s) - $(cat "$B/run/rocola-buzon.d/busco_llave") ))" -ge 20 -a "$(( $(date +%s) - $(cat "$B/run/rocola-buzon.d/busco_llave") ))" -le 25
  echo "$(( $(date +%s) - 1000 ))" > "$B/run/rocola-buzon.d/busco_llave"; corre
  si "G2-07: a los 15 minutos si busca otra vez" test "$(( $(date +%s) - $(cat "$B/run/rocola-buzon.d/busco_llave") ))" -le 5
  kill $FP 2>/dev/null; wait $FP 2>/dev/null
fi

# ---------------------------------------------------------------- la rocola entera
if [[ " $partes " == *" vivo "* ]]; then
  echo "== vivo"
  abre() {   # abre NOMBRE PULSA SEGUNDOS [VAR=valor...]: la rocola fuera de pantalla; se queda corriendo hasta que se le manda TERM
    local n="$1" pulsa="$2"; shift 2
    local o="$W/$n"; rm -rf "$o"; mkdir -p "$o/run" "$o/datos"; cp -r "$DATOS0"/. "$o/datos"/
    printf 'spotify=0\n%s' "${OS_EXTRA:-}" > "$o/datos/rocola_os.txt"
    [ -n "${ANTES_RUN:-}" ] && ( cd "$o/run" && eval "$ANTES_RUN" )         # (U1) lo que hace falta en /run o en los datos antes de abrir
    [ -n "${ANTES_DATOS:-}" ] && ( cd "$o/datos" && eval "$ANTES_DATOS" )
    ( cd "$o/datos" && exec env ROCOLA_CATALOGO_URL=http://127.0.0.1:9/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 ROCOLA_CLIMA_API=http://127.0.0.1:7 \
        ROCOLA_LUGAR_API=http://127.0.0.1:7/lugar ROCOLA_LETRA_API=http://127.0.0.1:7 ROCOLA_GENIUS_API=http://127.0.0.1:7 ROCOLA_OS=1 ROCOLA_DATOS="$o/datos" ROCOLA_RUN="$o/run" \
        ROCOLA_ALSA=null ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_PULSA="$pulsa" "$@" timeout 90 "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
    echo $! > "$o/pid"
  }
  espera() {   # espera ARCHIVO CLAVE VALOR SEGUNDOS: hasta que el archivo tenga CLAVE=VALOR
    local i; for i in $(seq 1 $(( $4 * 5 ))); do [ "$(valor "$1" "$2")" = "$3" ] && return 0; sleep 0.2; done; return 1
  }
  # 1. con una cancion puesta
  abre cancion "7:67,9:13,10.5:13" ROCOLA_LIBRE_MIN=0
  V="$W/cancion/run/rocola-vivo.txt"
  espera "$V" libre 1 25
  si "libre=1 con la rocola quieta (ROCOLA_LIBRE_MIN=0 acorta los 10 minutos para la prueba)" test "$(valor "$V" libre)" = 1
  si "al arrancar el archivo ya existe con su formato y la pantalla" bash -c "grep -qx 'formato=1' '$V' && grep -qx 'pantalla=1024x768' '$V' && grep -q '^actualizado=[0-9]' '$V'"
  si "con libre=1 lo de antes es cierto: suena=0, cola=0 y creditos=0" bash -c "grep -qx 'suena=0' '$V' && grep -qx 'cola=0' '$V' && grep -qx 'creditos=0' '$V'"
  espera "$V" suena 1 25
  si "con una cancion puesta: suena=1, su titulo y su artista, de=disco y la posicion y la duracion" bash -c "grep -qx 'suena=1' '$V' && grep -q '^titulo=.' '$V' && grep -q '^artista=.' '$V' && grep -qx 'de=disco' '$V' && grep -q '^pos_s=[0-9]' '$V' && grep -q '^dur_s=[0-9]' '$V'"
  si "con la cancion sonando: libre=0 y los creditos que dejo la moneda" bash -c "grep -qx 'libre=0' '$V' && [ \"\$(sed -n 's/^creditos=//p' '$V' | tail -1)\" -ge 1 ]"
  si "la biblioteca: canciones y discos de los datos de prueba (6 y 3) y biblioteca=listo" bash -c "grep -qx 'canciones=6' '$V' && grep -qx 'discos=3' '$V' && grep -qx 'biblioteca=listo' '$V'"
  si "lo de cada funcion va detras (los renglones de RenglonesVivos)" bash -c "grep -q '^cadena_nueva=' '$V' && grep -q '^salida_nueva=' '$V'"
  si "ni una llave ni la cuenta en el archivo" bash -c "! grep -qiE 'llave=|token|password|secret' '$V'"
  si "no queda ningun archivo de paso (.n)" test ! -e "$V.n"
  # 2. la orden ajuste de punta a punta
  R="$W/cancion/run"; D="$W/cancion/datos"
  pide() {   # pide LINEA: lo que haria rocola-buzon (el archivo de paso y el cambio de nombre) y la respuesta del programa
    rm -f "$R/rocola-ajuste-respuesta"; printf '%s\n' "$1" > "$R/rocola-ajuste.n"; mv "$R/rocola-ajuste.n" "$R/rocola-ajuste"
    local i; for i in $(seq 1 40); do [ -f "$R/rocola-ajuste-respuesta" ] && break; sleep 0.2; done; cat "$R/rocola-ajuste-respuesta" 2>/dev/null
  }
  a=$(pide "pared_paginas=50"); si "ajuste de una clave buena: «bien: pared_paginas=50»" test "$a" = "bien: pared_paginas=50"
  sleep 1.5
  si "y se guardo en rocola_os.txt (al medio segundo)" test "$(valor "$D/rocola_os.txt" pared_paginas)" = 50
  a=$(pide "pared_paginas="); si "valor vacio: el de fabrica (100)" bash -c "echo '$a' | grep -q '^bien: pared_paginas=100 (el de fabrica)'"
  a=$(pide "no_existe=1"); si "una clave que no existe: mal, y dice cuales hay" bash -c "echo '$a' | grep -q '^mal: «no_existe» no es un ajuste de Rocola OS'"
  a=$(pide "pared_paginas=abc"); si "un valor que no vale: mal" bash -c "echo '$a' | grep -q '^mal: «abc» no vale para «pared_paginas»'"
  a=$(pide "spotify_llave=abc"); si "un nombre de llave: rechazado, sin tocar nada" bash -c "echo '$a' | grep -q '^mal: «spotify_llave» huele a una llave'"
  a=$(pide "TOKEN=abc"); si "la misma regla con mayusculas" bash -c "echo '$a' | grep -q 'huele a una llave'"
  a=$(pide "sin igual"); si "sin «=»: mal" bash -c "echo '$a' | grep -q '^mal: se espera'"
  si "nada de lo rechazado quedo escrito: rocola_os.txt solo lleva spotify, la marca de la luna y lo bueno" bash -c "! grep -qiE 'llave|token|no_existe|abc' '$D/rocola_os.txt'"
  si "el pedido se consume (no queda /run/rocola-ajuste)" test ! -e "$R/rocola-ajuste"
  # 3. al cerrarse, el archivo se va
  kill -TERM "$(pgrep -f "rocola-xp.dll" | head -1)" 2>/dev/null; sleep 4
  si "al cerrarse la rocola, /run/rocola-vivo.txt se borra" test ! -e "$V"
  pkill -f "$W/cancion" 2>/dev/null; true
fi

# ---------------------------------------------------------------- reiniciar sola de madrugada (U1)
if [[ " $partes " == *" madrugada "* ]]; then
  echo "== madrugada"
  abre() {   # abre NOMBRE PULSA [VAR=valor...]: la rocola fuera de pantalla (como la de la parte «vivo», con OS_EXTRA, ANTES_RUN y ANTES_DATOS)
    local n="$1" pulsa="$2"; shift 2
    local o="$W/$n"; rm -rf "$o"; mkdir -p "$o/run" "$o/datos"; cp -r "$DATOS0"/. "$o/datos"/
    printf 'spotify=0\n%s' "${OS_EXTRA:-}" > "$o/datos/rocola_os.txt"
    [ -n "${ANTES_RUN:-}" ] && ( cd "$o/run" && eval "$ANTES_RUN" )
    [ -n "${ANTES_DATOS:-}" ] && ( cd "$o/datos" && eval "$ANTES_DATOS" )
    ( cd "$o/datos" && exec env ROCOLA_CATALOGO_URL=http://127.0.0.1:9/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 ROCOLA_CLIMA_API=http://127.0.0.1:7 \
        ROCOLA_LUGAR_API=http://127.0.0.1:7/lugar ROCOLA_LETRA_API=http://127.0.0.1:7 ROCOLA_GENIUS_API=http://127.0.0.1:7 ROCOLA_OS=1 ROCOLA_DATOS="$o/datos" ROCOLA_RUN="$o/run" \
        ROCOLA_ALSA=null ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_PULSA="$pulsa" ROCOLA_LIBRE_MIN=0 ROCOLA_ACTUALIZA_LIBRE_S=3 ROCOLA_TRAZA_VENTANAS="$o/traza.txt" \
        "$@" timeout 90 "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
    echo $! > "$o/pid"
  }
  hasta() {   # hasta SEGUNDOS COMANDO...: espera a que el comando salga bien
    local i n="$1"; shift; for i in $(seq 1 $(( n * 5 ))); do "$@" && return 0; sleep 0.2; done; return 1
  }
  vivo_libre() { [ "$(valor "$W/$1/run/rocola-vivo.txt" libre)" = 1 ]; }
  acabo() { ! kill -0 "$(cat "$W/$1/pid")" 2>/dev/null; }
  cierra() { kill -TERM "$(pgrep -f "rocola-xp.dll" | head -1)" 2>/dev/null; sleep 3; pkill -f "$W/$1" 2>/dev/null; true; }
  # 1. todo en orden: sistema esperando, libre, dentro del horario (0 a 24) y con el lanzador: se reinicia sola
  OS_EXTRA=$'actualiza_desde=0\nactualiza_hasta=24\n' ANTES_RUN='echo 49 > rocola-reinicio-sistema' abre si "600:67" ROCOLA_LANZADOR=1
  R="$W/si/run"; D="$W/si/datos"
  hasta 60 test -f "$R/rocola-reinicia-equipo-ya"
  si "todo en orden: deja /run/rocola-reinicia-equipo-ya con el motivo («sistema nuevo 49 (de madrugada...)»)" bash -c "grep -q '^sistema nuevo 49 (de madrugada' '$R/rocola-reinicia-equipo-ya'"
  si "deja la marca en los datos ANTES (rocola_actualiza_madrugada.txt: version=49)" bash -c "grep -qx 'version=49' '$D/rocola_actualiza_madrugada.txt' && grep -q '^hora=20' '$D/rocola_actualiza_madrugada.txt'"
  hasta 25 acabo si
  si "la rocola se cierra SOLA (SIGUSR1 a si misma)" bash -c "[ ! -d /proc/$(cat "$W/si/pid") ]"
  si "por la via que conserva el estado: TaskManagerClosing y nunca WindowsShutDown (el SIGTERM del boton de poder borra creditos y cola)" bash -c "grep -qF \"closed Form1'Rocola' TaskManagerClosing\" '$W/si/traza.txt' && ! grep -qF WindowsShutDown '$W/si/traza.txt'"
  si "la bitacora de Rocola OS dice el REINICIO con su motivo" bash -c "grep -q 'REINICIO DEL EQUIPO para instalar el sistema nuevo 49' '$D/rocola_os_bitacora.txt'"
  si "no queda ningun archivo de paso (.n)" bash -c "[ ! -e '$R/rocola-reinicia-equipo-ya.n' ] && [ ! -e '$D/rocola_actualiza_madrugada.txt.n' ]"
  # 2. los casos en que NO reinicia: se espera a que la rocola este libre mas 8 s (con ROCOLA_ACTUALIZA_LIBRE_S=3 ya lo habria hecho)
  no() {   # no NOMBRE DESCRIPCION MOTIVO-EN-LA-BITACORA(vacio: ninguno): la rocola sigue abierta y no dejo el pedido
    local n="$1"
    hasta 40 vivo_libre "$n"; sleep 9
    si "$n: $2: no deja el pedido de reinicio" test ! -e "$W/$n/run/rocola-reinicia-equipo-ya"
    si "$n: y la rocola sigue abierta" bash -c "kill -0 $(cat "$W/$n/pid")"
    [ -n "$3" ] && si "$n: la bitacora dice por que no ($3)" bash -c "grep -qF '$3' '$W/$n/datos/rocola_os_bitacora.txt'"
    cierra "$n"
  }
  OS_EXTRA=$'actualiza_desde=0\nactualiza_hasta=24\n' ANTES_RUN='echo 49 > rocola-reinicio-sistema' abre sinlanzador "600:67" ROCOLA_LANZADOR=
  no sinlanzador "sin el lanzador (nadie reiniciaria el equipo)" "no corre bajo el lanzador"
  si "sinlanzador: y tampoco escribio la marca (reiniciar una vez por sistema solo cuenta si se reinicia)" test ! -e "$W/sinlanzador/datos/rocola_actualiza_madrugada.txt"
  OS_EXTRA=$'actualiza_madrugada=0\nactualiza_desde=0\nactualiza_hasta=24\n' ANTES_RUN='echo 49 > rocola-reinicio-sistema' abre apagado "600:67" ROCOLA_LANZADOR=1
  no apagado "con el interruptor «Instalar las actualizaciones de madrugada» apagado" ""
  OS_EXTRA=$'actualiza_desde=5\nactualiza_hasta=5\n' ANTES_RUN='echo 49 > rocola-reinicio-sistema' abre fuera "600:67" ROCOLA_LANZADOR=1
  no fuera "fuera del horario (desde = hasta: nunca)" "fuera del horario"
  OS_EXTRA=$'actualiza_desde=0\nactualiza_hasta=24\n' abre sinpendiente "600:67" ROCOLA_LANZADOR=1
  no sinpendiente "sin ningun sistema nuevo esperando" ""
  OS_EXTRA=$'actualiza_desde=0\nactualiza_hasta=24\n' ANTES_RUN='echo 49 > rocola-reinicio-sistema' ANTES_DATOS='printf "version=49\nhora=2026-12-01 05:00\n" > rocola_actualiza_madrugada.txt' abre yahecho "600:67" ROCOLA_LANZADOR=1
  no yahecho "ya se reinicio por ESTE sistema (49) y sigue pendiente" "ya se reinicio sola por el sistema 49"
  OS_EXTRA=$'actualiza_desde=0\nactualiza_hasta=24\n' ANTES_RUN='echo 50 > rocola-reinicio-sistema' ANTES_DATOS='printf "version=49\nhora=2026-12-01 05:00\n" > rocola_actualiza_madrugada.txt' abre otro "600:67" ROCOLA_LANZADOR=1
  hasta 60 test -f "$W/otro/run/rocola-reinicia-equipo-ya"
  si "otro: se reinicio por el 49 y ahora espera el 50: SI se reinicia (la marca es por sistema) y la marca pasa a 50" bash -c "grep -qx 'version=50' '$W/otro/datos/rocola_actualiza_madrugada.txt'"
  cierra otro
  # un credito puesto al segundo 6: la rocola NO esta libre y la media hora (aqui 3 s) empieza de nuevo
  OS_EXTRA=$'actualiza_desde=0\nactualiza_hasta=24\n' ANTES_RUN='echo 49 > rocola-reinicio-sistema' abre ocupada "6:67" ROCOLA_LANZADOR=1 ROCOLA_ACTUALIZA_LIBRE_S=7200
  sleep 25
  si "ocupada: con un credito y 7200 s pedidos de libre no se reinicia (el credito sigue en el estado)" bash -c "[ ! -e '$W/ocupada/run/rocola-reinicia-equipo-ya' ] && kill -0 $(cat "$W/ocupada/pid")"
  cierra ocupada
fi
echo
[ $mal = 0 ] && echo "TODO BIEN ($bien comprobaciones)" || echo "$mal MAL de $((bien + mal))"
[ $mal = 0 ]
