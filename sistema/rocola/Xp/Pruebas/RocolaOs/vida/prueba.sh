#!/bin/bash
# LA PRUEBA DE /run/rocola-vivo.txt (paquete V, 2-12-2026) Y DEL REINICIO SOLO DE MADRUGADA: RocolaOs/RocolaOs.Vida.cs. (4-12-2026, encargo Q: «Rocola en
# casa» y su buzon se quitaron; la parte «buzon» de esta prueba -rocola-buzon con un GitHub de mentira- se fue con ellos.)
#   bash prueba.sh PROGRAMA [partes]
#   PROGRAMA: la carpeta con rocola-xp.dll (JIT) o aot:CARPETA (NativeAOT)
#   partes (todas de fabrica):
#     vivo      la rocola entera fuera de pantalla: /run/rocola-vivo.txt con y sin nada sonando (moneda y una cancion), libre=1 con ROCOLA_LIBRE_MIN=0,
#               que YA NO atiende los avisos del buzon (/run/rocola-ajuste y /run/rocola-pide-diagnostico: se quedan donde estan, sin respuesta
#               y sin diagnostico) y que el archivo se borra al cerrarse
#     madrugada (U1, 4-12-2026) reiniciar sola de madrugada para instalar un sistema nuevo (RocolaOs.ActualizaMadrugada.cs), la rocola entera con
#               ROCOLA_LANZADOR=1: libre unos segundos (ROCOLA_ACTUALIZA_LIBRE_S), con un sistema esperando (/run/rocola-reinicio-sistema) y dentro del
#               horario: deja la marca de los datos, /run/rocola-reinicia-equipo-ya con el motivo y se cierra con 0 por la via que conserva el estado
#               (SIGUSR1: TaskManagerClosing, nunca WindowsShutDown). NO lo hace: sin el lanzador, con el interruptor apagado, fuera del horario, sin
#               sistema esperando, con un credito puesto (no esta libre) ni si ya se reinicio por ese mismo sistema. (El reinicio del equipo en si,
#               sin SIGTERM a la rocola, lo prueba Pruebas/Lanzador, caso «equipo».)
#   W: la carpeta de trabajo (por defecto /root/rocola-trabajo/mjV-w/vida); DATOS0: los datos de partida de las escenas de ventanas
# TODO DENTRO DE UN ESPACIO DE PROCESOS APARTE (unshare -p): la maquina de pruebas la comparten otros y esta prueba mata procesos con pkill/kill:
# asi solo ve los suyos
if [ -z "${VIDA_NS:-}" ]; then VIDA_NS=1 exec unshare -p -f --mount-proc bash "$0" "$@"; fi
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd); SIS=$(cd "$XP/../.." && pwd)
prog="${1:?uso: prueba.sh PROGRAMA [partes]}"; shift
partes="${*:-vivo madrugada}"
W=${W:-/root/rocola-trabajo/mjV-w/vida}
DATOS0=${DATOS0:-/root/rocola-trabajo/port/ventanas/datos0}
if [ "${prog#aot:}" != "$prog" ]; then RX=("$(cd "${prog#aot:}" && pwd)/rocola-xp"); else RX=(dotnet "$(cd "$prog" && pwd)/rocola-xp.dll"); fi
rm -rf "$W"; mkdir -p "$W"
bien=0; mal=0
si() { local d="$1"; shift; if "$@"; then echo "BIEN  $d"; bien=$((bien + 1)); else echo "MAL   $d"; mal=$((mal + 1)); fi; }
contiene() { grep -qF -- "$2" "$1" 2>/dev/null; }
nocontiene() { ! grep -qF -- "$2" "$1" 2>/dev/null; }
valor() { sed -n "s/^$2=//p" "$1" 2>/dev/null | tr -d '\r' | head -1; }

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
  si "(la 53, Y4) memoria: mem_libre_mb, shmem_mb y run_usado_mb son numeros ($(valor "$V" mem_libre_mb), $(valor "$V" shmem_mb), $(valor "$V" run_usado_mb))" bash -c "for k in mem_libre_mb shmem_mb run_usado_mb; do v=\$(sed -n \"s/^\$k=//p\" '$V' | tail -1); case \"\$v\" in ''|*[!0-9]*) exit 1;; esac; done"
  si "con libre=1 lo de antes es cierto: suena=0, cola=0 y creditos=0" bash -c "grep -qx 'suena=0' '$V' && grep -qx 'cola=0' '$V' && grep -qx 'creditos=0' '$V'"
  espera "$V" suena 1 25
  si "con una cancion puesta: suena=1, su titulo y su artista, de=disco y la posicion y la duracion" bash -c "grep -qx 'suena=1' '$V' && grep -q '^titulo=.' '$V' && grep -q '^artista=.' '$V' && grep -qx 'de=disco' '$V' && grep -q '^pos_s=[0-9]' '$V' && grep -q '^dur_s=[0-9]' '$V'"
  si "con la cancion sonando: libre=0 y los creditos que dejo la moneda" bash -c "grep -qx 'libre=0' '$V' && [ \"\$(sed -n 's/^creditos=//p' '$V' | tail -1)\" -ge 1 ]"
  # (24-12-2026) cuantas son se cuenta en los datos de partida que se usen (antes pedia 6 y 3, los de una maquina que ya no existe)
  NC=$(find "$DATOS0/musica" -iname '*.mp3' | wc -l); ND=$(find "$DATOS0/musica" -iname '*.mp3' -printf '%h\n' | sort -u | wc -l)
  si "la biblioteca: canciones y discos de los datos de prueba ($NC y $ND; dice $(valor "$V" canciones) y $(valor "$V" discos)) y biblioteca=listo" bash -c "grep -qx 'canciones=$NC' '$V' && grep -qx 'discos=$ND' '$V' && grep -qx 'biblioteca=listo' '$V'"
  si "lo de cada funcion va detras (los renglones de RenglonesVivos)" bash -c "grep -q '^cadena_nueva=' '$V' && grep -q '^salida_nueva=' '$V'"
  si "ni una llave ni la cuenta en el archivo" bash -c "! grep -qiE 'llave=|token|password|secret' '$V'"
  si "no queda ningun archivo de paso (.n)" test ! -e "$V.n"
  # 2. (4-12-2026) los avisos del buzon ya no se atienden: se dejan como los dejaria rocola-buzon y la rocola no los toca
  R="$W/cancion/run"; D="$W/cancion/datos"
  printf 'pared_paginas=50\n' > "$R/rocola-ajuste.n"; mv "$R/rocola-ajuste.n" "$R/rocola-ajuste"
  : > "$R/rocola-pide-diagnostico"
  sleep 4
  si "la orden «ajuste» no se atiende: el aviso sigue ahi, sin respuesta, y rocola_os.txt no cambia" bash -c "[ -e '$R/rocola-ajuste' ] && [ ! -e '$R/rocola-ajuste-respuesta' ] && ! grep -q '^pared_paginas=50' '$D/rocola_os.txt'"
  si "el diagnostico a pedido tampoco: el aviso sigue ahi y la rocola no empezo ningun diagnostico" bash -c "[ -e '$R/rocola-pide-diagnostico' ] && ! ls '$D'/rocola_diagnostico_*.txt >/dev/null 2>&1 && ! grep -q 'diagnostico completo, pedido' '$D/rocola_os_bitacora.txt'"
  si "y el archivo de lo que pasa ahora sigue escribiendose (sin avisos de fallo de la funcion «vida»)" bash -c "[ \"\$(sed -n 's/^actualizado=//p' '$V')\" -gt 0 ] && ! grep -qi 'vida.*orden ajuste\|vida.*diagnostico pedido' '$D/rocola_os_bitacora.txt'"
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
