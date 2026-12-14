#!/bin/bash
# EL BANCO DE MEDIDA DE LA 55 (encargo B; LEEME.md): la rocola ENTERA como en el bar, por tramos que siempre son iguales, con numeros que se
# pueden comparar entre dos programas. NO ES UNA PRUEBA DE BIEN/MAL: es una MEDIDA.
#   bash prueba.sh PROGRAMA NOMBRE        una sesion (ESCENARIOS de fabrica: «noche», con todos los tramos). PROGRAMA: carpeta con rocola-xp.dll (JIT)
#                                         o aot:CARPETA (NativeAOT), compilado con compila.sh (lleva la funcion «banco-medir» y los contadores)
#   bash prueba.sh serie A=PROG_A B=PROG_B   corre A y B INTERCALADOS (A-1 B-1 A-2 B-2 A-3 B-3; REPITE=3) y al final compara
#   bash prueba.sh compara A B            la tabla de dos series ya corridas (o de dos sesiones sueltas): la mediana de cada una y la diferencia
#   bash prueba.sh resumen NOMBRE...      la tabla de una o mas sesiones
#   bash prueba.sh prepara [PROG]         arma la base (la biblioteca de 117 934 canciones, el catalogo de 500 paginas y su paquete de portadas)
# Variables:  T (/root/rocola-trabajo/v55/B)   ESCENARIOS (noche)   REPITE (3)   CPUS (2,3)   RES (1280x1024)   ARR_S (120)   TRAMO_S (75)
#   MUESTRA: nada que ver con memoria/prueba.sh: aqui la medida va DENTRO de la rocola (Mide.cs) y escribe un renglon por tramo.
#   EXTRA_OS   renglones de mas para rocola_os.txt (con \n). De fabrica lo que el bar tenia el 5-12-2026: agudos, tono parejo, nivel -24, luna_camino
#   LLVMPIPE_CPUS  si se pone (p. ej. 0,1) los hilos de llvmpipe (lo que en el bar hace la tarjeta) van a esos nucleos y no a los de la rocola
#   GUARDA=1   no borra lo grande de la sesion      CAPTURA="SEG:archivo.png,..."  capturas de pantalla a esos segundos (para ver que hace cada tramo)
#   (la 55, PG; las revisiones R2 PANTALLA3, HUECOS y MEMORIA-R2-5, LEEME.md) LAS SESIONES CORREN SIEMPRE EN LA MISMA RUTA ($FIJO/datos y $FIJO/disco) Y
#   SALEN DE UNA BASE CALIENTE ($BASECAL): la rocola guarda por RUTA la biblioteca, las duraciones, las miniaturas, los huecos...; con la carpeta de cada
#   sesion, nada de la base valia y cada sesion arrancaba en frio (y el enlace de la musica, recreado, cambiaba la firma de la biblioteca). La base
#   caliente se arma UNA vez (prepara: la rocola quieta hasta que el calentador de miniaturas y las duraciones acaban, con la tabla de huecos ya medida)
#   y cada sesion la copia con cp -a (el enlace de la musica con su fecha) y el disco con enlaces duros. Una sesion a la vez por T (fijo.lock).
#   FIJO ($T/fijo)  BASECAL ($T/basecal)  HUECOS_SEMILLA (la tabla de huecos ya medida; de fabrica la del revisor R2-HUECOS) HUECOS_DE (el principio de
#   sus rutas, que se cambia por $FIJO/datos/musica/)  CALIENTA_MIN (minutos como mucho para la base caliente: 150)
#   MALLOC (1: las variables de glibc del lanzador, usr/bin/rocola: MALLOC_ARENA_MAX=2 MALLOC_MMAP_THRESHOLD_=262144 MALLOC_TRIM_THRESHOLD_=1048576; 0 sin)
#   RAM_MB (2442: el tope de portadas en memoria de la maquina del bar, 220, con ROCOLA_RAM_MB; 0: el de esta maquina, 1 000)
# Las sesiones quedan en $T/banco/NOMBRE: mide.tsv, carga.txt (la carga de la maquina al empezar y al acabar), salida.txt, rocola_error.txt,
# rocola_os_bitacora.txt, tramos.txt y resumen.txt.
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
export ROCOLA_PAQUETE_KBS=0
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd); SIS=$(cd "$XP/../.." && pwd)
T=${T:-/root/rocola-trabajo/v55/B}; M="$G/../memoria"; CA="$G/../catalogo"; SX="$G/../spotify-xp"
V53=${V53:-/root/rocola-trabajo/v53/M}
HUECOS_SEMILLA=${HUECOS_SEMILLA:-/root/rocola-trabajo/v55/r2-HUECOS/datos-semilla/rocola_huecos.txt}; HUECOS_DE=${HUECOS_DE:-/root/rocola-trabajo/v55/B/base/datos/musica/}
FIJO=${FIJO:-$T/fijo}; BASECAL=${BASECAL:-$T/basecal}
MV=(); [ "${MALLOC:-1}" = 1 ] && MV=(MALLOC_ARENA_MAX=2 MALLOC_MMAP_THRESHOLD_=262144 MALLOC_TRIM_THRESHOLD_=1048576)
[ "${RAM_MB:-2442}" != 0 ] && MV+=(ROCOLA_RAM_MB=${RAM_MB:-2442})
CPUS=${CPUS:-2,3}; RES=${RES:-1280x1024}; ARR_S=${ARR_S:-120}; TRAMO_S=${TRAMO_S:-75}; REPITE=${REPITE:-3}; ESCENARIOS=${ESCENARIOS:-noche}
[ -z "${EXTRA_OS+x}" ] && EXTRA_OS='agudos_mp3=1\ntono_parejo=1\nnivel_lufs=-24\nluna_camino=1\nnebulosas=0'
mkdir -p "$T/banco"

progx() { if [ "${1#aot:}" != "$1" ]; then echo "$(cd "${1#aot:}" && pwd)/rocola-xp"; else echo "dotnet $(cd "$1" && pwd)/rocola-xp.dll"; fi; }

# ---------------------------------------------------------------- la base (una vez; usa la de memoria/prueba.sh)
prepara() {
  local prog="${1:-}"
  # la biblioteca y el catalogo del medidor de la memoria, reusados (enlaces duros: no ocupan sitio); mas «Otra Banda», el artista de la API falsa
  if [ ! -f "$T/bib/listo" ]; then
    [ -f "$V53/bib/listo" ] || { echo "falta la biblioteca de $V53/bib (memoria/prueba.sh la arma; o ponga V53=)"; return 1; }
    echo "(la biblioteca de $V53: enlaces duros en $T/bib)"; mkdir -p "$T/bib"; cp -al "$V53/bib/musica" "$T/bib/musica" || return 1
    mkdir -p "$T/bib/musica/Otra Banda - Primer Disco"
    ffmpeg -loglevel error -y -f lavfi -i "sine=frequency=440:duration=150" -ac 2 -ar 44100 -b:a 48k "$T/bib/musica/Otra Banda - Primer Disco/04 Cancion Lejana 2.mp3" || return 1
    touch "$T/bib/listo"
  fi
  [ -e "$T/cat" ] || ln -s "$V53/cat" "$T/cat"; [ -e "$T/maestras" ] || ln -s "$V53/maestras" "$T/maestras"
  for d in api-falsa falso alsa; do [ -d "$T/$d" ] || cp -a "$V53/$d" "$T/$d"; done
  if [ ! -f "$T/base/listo" ]; then
    [ -n "$prog" ] || { echo "falta un PROGRAMA para sembrar la base: prueba.sh prepara PROGRAMA"; return 1; }
    T="$T" SOLO_BASE=1 SEMILLA="$prog" bash "$M/prueba.sh" "$prog" base-banco 1 || return 1
  fi
  [ -f "$BASECAL/listo" ] || calienta "$prog" || return 1
}

# ---------------------------------------------------------------- (la 55, PG) la base caliente, UNA vez
# La base ($T/base) en $FIJO (la ruta de todas las sesiones) con la tabla de huecos ya medida (sus rutas cambiadas a las de $FIJO) y la rocola quieta (la
# atraccion, sin musica: el calentador de miniaturas no espera a nadie) hasta que la funcion «banco-medir» con ROCOLA_BANCO_CALIENTA escribe «listo» (el
# calentador y las duraciones acabaron: la biblioteca, las duraciones y TODAS las miniaturas guardadas con las rutas de $FIJO); las miniaturas iguales se
# juntan con enlaces duros (junta_miniaturas.py) mientras tanto. Despues $FIJO/datos y $FIJO/disco pasan (mv: el enlace de la musica conserva su fecha) a
# $BASECAL. Las copias y la medida de canciones NO se esperan (llevan horas): siguen siendo de primera vez en el banco (en el bar acabaron).
calienta() {
  local prog="$1" c="$T/banco/_calienta" i
  [ -n "$prog" ] || { echo "falta un PROGRAMA para la base caliente: prueba.sh prepara PROGRAMA"; return 1; }
  local RX=($(progx "$prog")) AL="$T/alsa"
  echo "(la base caliente en $BASECAL: la rocola quieta en $FIJO hasta que el calentador de miniaturas y las duraciones acaban, hasta ${CALIENTA_MIN:-150} min)"
  rm -rf "$c" "$FIJO/datos" "$FIJO/disco"; mkdir -p "$c/run" "$FIJO"
  cp -a "$T/base/datos" "$FIJO/datos"; mkdir -p "$FIJO/disco"; ( cd "$T/base/disco" && tar cf - --exclude=./ia-xp/rocola_miniaturas . ) | ( cd "$FIJO/disco" && tar xf - )
  local d="$FIJO/datos" dk="$FIJO/disco"; rm -f "$d/rocola_estado.txt" "$d/rocola_os_bitacora.txt" "$d/rocola_error.txt"
  if [ -f "$HUECOS_SEMILLA" ]; then sed "s|^$HUECOS_DE|$d/musica/|" "$HUECOS_SEMILLA" > "$d/rocola_huecos.txt"; echo "   la tabla de huecos ya medida: $(grep -c "^$d/musica/" "$d/rocola_huecos.txt") rutas"
  else echo "   OJO: sin la tabla de huecos ($HUECOS_SEMILLA): cada sesion mide los huecos desde cero (8-17 % de un nucleo que en el bar ya no pasa)"; fi
  printf 'banco-medir=1\n' >> "$d/rocola_os.txt"; [ -n "$EXTRA_OS" ] && printf '%b\n' "$EXTRA_OS" >> "$d/rocola_os.txt"
  printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj }\n' "$AL/libasound_module_pcm_reloj.so" > "$c/alsa.conf"
  ( cd "$d" && exec taskset -c "$CPUS" env "${MV[@]}" ROCOLA_DATOS="$d" ROCOLA_RUN="$c/run" ROCOLA_PANTALLA=fuera:${CALIENTA_RES:-640x512} TZ=America/Mexico_City ROCOLA_OS=1 LP_NUM_THREADS=2 \
      ROCOLA_ALSA=reloj ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$c/alsa.conf ROCOLA_CIELO_FECHA="2026-11-18 21:00" \
      ROCOLA_BANCO_CALIENTA="$c/listo" ROCOLA_IA_DATOS="$dk/ia-xp" ROCOLA_SPOTIFY_API="http://127.0.0.1:7/v1" ROCOLA_SPOTIFY_CUENTAS="http://127.0.0.1:7" \
      ROCOLA_CATALOGO_URL="http://127.0.0.1:7/catalogo" ROCOLA_PORTADAS_CATALOGO="http://127.0.0.1:7" ROCOLA_CATALOGO_ESPERA_S=0 ROCOLA_SOLOIST_DATOS="$c/run" \
      ROCOLA_SOLOIST_BIN="$SX/vigilante-falso.sh" SOLOIST_FALSO_BIN="$T/falso" SOLOIST_FALSO_LOG=/dev/null VIGILANTE_FALSO_LOG=/dev/null "${RX[@]}" > "$c/salida.txt" 2>&1 ) &
  local ROCOLA=$! t0; t0=$(date +%s)
  while kill -0 $ROCOLA 2>/dev/null && [ ! -f "$c/listo" ] && [ $(( $(date +%s) - t0 )) -lt $(( ${CALIENTA_MIN:-150} * 60 )) ]; do
    sleep 30; [ -d "$dk/ia-xp/rocola_miniaturas" ] && python3 "$G/junta_miniaturas.py" "$dk/ia-xp/rocola_miniaturas" > /dev/null 2>&1
  done
  kill -TERM $ROCOLA 2>/dev/null; for i in $(seq 1 60); do kill -0 $ROCOLA 2>/dev/null || break; sleep 1; done; kill -KILL $ROCOLA 2>/dev/null; wait $ROCOLA 2>/dev/null
  [ -f "$c/listo" ] || { echo "OJO: la base no quedo caliente en ${CALIENTA_MIN:-150} min (mira $c/salida.txt y $d/rocola_os_bitacora.txt)"; return 1; }
  sleep 11; python3 "$G/junta_miniaturas.py" "$dk/ia-xp/rocola_miniaturas"
  sed -i '/^banco-medir=/d' "$d/rocola_os.txt"
  [ -n "$EXTRA_OS" ] && printf '%b\n' "$EXTRA_OS" | while IFS= read -r l; do [ -n "$l" ] && sed -i "/^${l%%=*}=/d" "$d/rocola_os.txt"; done
  rm -f "$d/rocola_estado.txt" "$d/rocola_os_bitacora.txt" "$d/rocola_error.txt" "$d/rocola_diagnostico.txt"
  rm -rf "$BASECAL"; mkdir -p "$BASECAL"; mv "$d" "$BASECAL/datos"; mv "$dk" "$BASECAL/disco"
  echo "$(tr -d '\n' < "$c/listo"); $(ls "$BASECAL/disco/ia-xp/rocola_miniaturas" | wc -l) miniaturas; $(du -sh "$BASECAL" | cut -f1)" > "$BASECAL/listo"
  echo "   $(cat "$BASECAL/listo")"; rm -rf "$c"
}

# ---------------------------------------------------------------- una sesion
sesion() {   # PROGRAMA NOMBRE ESCENARIO
  local prog="$1" nombre="$2" esc="$3" i t p
  prepara "$prog" || return 1
  local RX=($(progx "$prog")) o="$T/banco/$nombre" API="$T/api-falsa" FALSO="$T/falso" AL="$T/alsa"
  rm -rf "$o"; mkdir -p "$o/run" "$o/soloist"
  # (la 55, PG) los datos y el disco SIEMPRE en $FIJO, de la base caliente: los datos con cp -a (el enlace de la musica con su fecha: la firma de la
  # biblioteca la usa) y el disco con enlaces duros (las miniaturas -la rocola las escribe a .tmp y renombra- y el paquete de portadas; lo demas se copia de
  # verdad: la rocola puede escribirlo en su sitio, como el almacen de las previas de 32x32, previews32-v1.bin, que si no cambiaria la base)
  rm -rf "$FIJO/datos" "$FIJO/disco"; mkdir -p "$FIJO"; cp -a "$BASECAL/datos" "$FIJO/datos"; cp -al "$BASECAL/disco" "$FIJO/disco"
  find "$FIJO/disco" -type f ! -name "*_v2.png" ! -name "*_v2.jpg" ! -name "*.pak" -exec sh -c 'for f; do cp -p "$f" "$f.cp$$" && mv -f "$f.cp$$" "$f"; done' sh {} +
  local d="$FIJO/datos" dk="$FIJO/disco"; rm -f "$d/rocola_os_bitacora.txt" "$d/rocola_error.txt" "$d/rocola_estado.txt"
  printf 'banco-medir=1\n' >> "$d/rocola_os.txt"; [ -n "$EXTRA_OS" ] && printf '%b\n' "$EXTRA_OS" >> "$d/rocola_os.txt"
  [ -n "${CONFIG_X:-}" ] && printf '%b\n' "$CONFIG_X" >> "$d/rocola_config.txt"   # (la 55, EXT) renglones de rocola_config.txt: la calidad de la imagen (ver calidad.sh)
  local fecha clima=""
  case "$esc" in
    noche) fecha="2026-11-18 21:00" ;;
    dia) fecha="2026-11-18 12:00" ;;
    navidad) fecha="2026-12-20 21:00" ;;
    lluvia) fecha="2026-11-18 21:00"; clima="lluvia,100,5,20,240,15" ;;
    *) echo "escenario desconocido: $esc"; return 1 ;;
  esac
  local plan; plan=$(python3 "$G/tramos.py" "$T/bib/musica" "$esc" "$ARR_S" "$TRAMO_S") || return 1
  local PULSA TRAMOS FIN; PULSA=$(echo "$plan" | sed -n 1p); TRAMOS=$(echo "$plan" | sed -n 2p); FIN=$(echo "$plan" | sed -n 3p)
  [ -n "${EXTRA_PULSA:-}" ] && PULSA="$PULSA,$EXTRA_PULSA"   # (para probar guiones nuevos: mas teclas al final de la lista)
  echo "$TRAMOS" | tr ',' '\n' > "$o/tramos.txt"
  # las dos APIs falsas: la de Spotify y el catalogo
  local P=$((30000 + ($$ * 7 + RANDOM) % 20000)); mkdir -p "$o/api"
  ( cd "$o/api" && API_CATALOGO="$T/cat" exec dotnet "$API/api-falsa.dll" $P "$o/api" id-de-prueba secreto-de-prueba refresco-1 > "$o/api/salida.txt" 2>&1 ) &
  local APIPID=$!; for i in $(seq 1 200); do [ -f "$o/api/listo" ] && break; sleep 0.1; done
  printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj  registro "%s" }\n' "$AL/libasound_module_pcm_reloj.so" "$o/registro.txt" > "$o/alsa.conf"
  mkdir -p "$dk/catalogo/portadas-pack"
  echo "== sesion $nombre: ${RX[*]}, escenario $esc ($fecha${clima:+, $clima}), nucleos $CPUS${LLVMPIPE_CPUS:+ (llvmpipe en $LLVMPIPE_CPUS)}, $RES, tramos de $TRAMO_S s, ${FIN} s en total; ${MV[*]:-sin las variables de glibc}"
  echo "carga al empezar $(cut -d' ' -f1-3 /proc/loadavg)" > "$o/carga.txt"
  echo "base caliente: $(cat "$BASECAL/listo" 2>/dev/null); ${MV[*]:-sin las variables de glibc}" >> "$o/carga.txt"
  ( cd "$d" && exec taskset -c "$CPUS" env "${MV[@]}" ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf \
      ROCOLA_PANTALLA=fuera:$RES ROCOLA_PULSA="$PULSA" ROCOLA_CAPTURA_SALE=0 TZ=America/Mexico_City ROCOLA_OS=1 LP_NUM_THREADS=2 \
      ROCOLA_CIELO_FECHA="$fecha" ${clima:+ROCOLA_CLIMA="$clima"} ${CAPTURA:+ROCOLA_CAPTURA="$CAPTURA"} ROCOLA_MIDE_GENERAL="$o/mide.tsv" ROCOLA_MIDE_TRAMOS="$TRAMOS" ROCOLA_BANCO_PETICIONES="$o/api/peticiones.txt" \
      ROCOLA_SPOTIFY_API="http://127.0.0.1:$P/v1" ROCOLA_SPOTIFY_CUENTAS="http://127.0.0.1:$P" \
      ROCOLA_CATALOGO_URL="http://127.0.0.1:$P/catalogo" ROCOLA_PORTADAS_CATALOGO="http://127.0.0.1:$P" ROCOLA_CATALOGO_ESPERA_S=0 \
      ROCOLA_IA_DATOS="$dk/ia-xp" ROCOLA_SOLOIST_DATOS="$o/soloist" ROCOLA_SOLOIST_BIN="$SX/vigilante-falso.sh" SOLOIST_FALSO_BIN="$FALSO" \
      SOLOIST_FALSO_LOG=/dev/null VIGILANTE_FALSO_LOG=/dev/null "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
  local ROCOLA=$! t0; t0=$(date +%s)
  if [ -n "${LLVMPIPE_CPUS:-}" ]; then
    ( while kill -0 $ROCOLA 2>/dev/null; do for p in $(pgrep -f "rocola-xp" | head -3); do for t in /proc/$p/task/*; do
        case "$(cat $t/comm 2>/dev/null)" in llvmpipe*) taskset -p -c "$LLVMPIPE_CPUS" "${t##*/}" > /dev/null 2>&1 ;; esac; done; done; sleep 0.5; done ) &
  fi
  while kill -0 $ROCOLA 2>/dev/null && [ $(( $(date +%s) - t0 )) -lt $(( FIN + 25 )) ]; do sleep 2; done
  local vivo=0; kill -0 $ROCOLA 2>/dev/null && vivo=1
  echo "carga al acabar $(cut -d' ' -f1-3 /proc/loadavg)" >> "$o/carga.txt"
  cp "$o/run/rocola-vivo.txt" "$o/vivo-final.txt" 2>/dev/null
  kill -TERM $ROCOLA 2>/dev/null; for i in $(seq 1 60); do kill -0 $ROCOLA 2>/dev/null || break; sleep 1; done; kill -KILL $ROCOLA 2>/dev/null; wait $ROCOLA 2>/dev/null
  kill $APIPID 2>/dev/null; wait $APIPID 2>/dev/null
  if [ $vivo = 0 ]; then   # (alguien de la maquina compartida mato a la rocola, o se cayo: la sesion no vale; se repite hasta 3 veces)
    echo "OJO: la rocola se cerro antes de tiempo (mira $o/salida.txt)"
    if [ "${INTENTO:-1}" -lt 3 ]; then echo "   se repite la sesion (intento $(( ${INTENTO:-1} + 1 )))"; mv "$o/salida.txt" "$o.murio-$(( ${INTENTO:-1} ))" 2>/dev/null; INTENTO=$(( ${INTENTO:-1} + 1 )) sesion "$prog" "$nombre" "$esc"; return; fi
  fi
  [ -f "$o/mide.tsv" ] || echo "OJO: no hay mide.tsv: la funcion «banco-medir» no corrio (¿el programa se compilo con compila.sh?)"
  cp "$d/rocola_error.txt" "$d/rocola_os_bitacora.txt" "$d/rocola_diagnostico.txt" "$o/" 2>/dev/null
  if [ "${GUARDA:-0}" = 1 ]; then mv "$d" "$o/datos"; mv "$dk" "$o/disco"; else rm -rf "$d" "$dk"; fi
  python3 "$G/tabla.py" resumen "$T/banco" "$nombre" | tee "$o/resumen.txt"
}

caso="${1:-}"
# (la 55, PG) una sesion a la vez por T: todas usan $FIJO
if [ -n "$caso" ] && [ "$caso" != resumen ] && [ "$caso" != compara ]; then
  mkdir -p "$T"; exec 9> "$T/fijo.lock"; flock -n 9 || { echo "otra sesion del banco esta usando $FIJO (mira $T/fijo.lock): una a la vez"; exit 1; }
fi
case "$caso" in
  prepara) prepara "${2:-}"; exit $? ;;
  resumen) shift; python3 "$G/tabla.py" resumen "$T/banco" "$@"; exit $? ;;
  compara) shift; python3 "$G/tabla.py" compara "$T/banco" "$@"; exit $? ;;
  serie)
    shift; a="${1:?uso: serie A=PROG_A B=PROG_B}"; b="${2:?uso: serie A=PROG_A B=PROG_B}"; na="${a%%=*}"; pa="${a#*=}"; nb="${b%%=*}"; pb="${b#*=}"
    prepara "$pa" || exit 1
    for esc in $ESCENARIOS; do
      for vuelta in $(seq 1 "$REPITE"); do
        sesion "$pa" "$na-$esc-$vuelta" "$esc"; sesion "$pb" "$nb-$esc-$vuelta" "$esc"
      done
      python3 "$G/tabla.py" compara "$T/banco" "$na-$esc" "$nb-$esc"
    done; exit 0 ;;
  "") sed -n 2,22p "$0"; exit 1 ;;
esac
prog="$1"; nombre="${2:?falta el NOMBRE de la sesion}"
for esc in $ESCENARIOS; do sesion "$prog" "$([ "$ESCENARIOS" = "$esc" ] && echo "$nombre" || echo "$nombre-$esc")" "$esc"; done
