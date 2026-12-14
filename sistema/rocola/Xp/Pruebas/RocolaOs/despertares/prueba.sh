#!/bin/bash
# LOS DESPERTARES DE FONDO (la 55, encargo DW, B14): la rocola ENTERA como en el bar (2 nucleos, 1280x1024, la biblioteca grande, el catalogo, Spotify con la
# API falsa) en tres estados de L segundos cada uno, y de cada HILO (/proc/PID/task/*) cuantas veces despierta por segundo (vol+nonvol de status) y cuanto
# procesador gasta (utime+stime), mas el total del proceso (procesador por minuto y bytes leidos de /proc/PID/io). NO ES UNA PRUEBA DE BIEN/MAL: es una MEDIDA, para
# repetirla despues en el A4 (si se saca la bitacora de las muestras no hace falta: en el A4 basta `python3 muestrea.py PID salida.tsv` con la rocola abierta).
#   bash prueba.sh PROGRAMA NOMBRE        PROGRAMA: carpeta con rocola-xp.dll (JIT) o aot:CARPETA (NativeAOT). Deja $T/despierta/NOMBRE/{muestras.tsv,tramos.txt,resumen.txt,...}
#   bash prueba.sh compara A B            la tabla de dos sesiones: despertares por segundo y procesador, por hilo y en total
#   bash prueba.sh resumen NOMBRE
# Variables: T (/root/rocola-trabajo/v55/B: la base caliente del banco, Pruebas/RocolaOs/banco; se usa su MISMO $FIJO, por eso toma su cerrojo y espera)
#   L (180: segundos de cada estado) ARR_S (150) CPUS (2,3) RES (1280x1024) CADA (2: cada cuantos s se muestrea) EXTRA_OS (los renglones de rocola_os.txt del bar el 5-12)
# Los estados: atraccion (sin tocar nada), pared (sin musica, una pulsacion inocua cada 5 s) y reposo_musica (con una cancion sonando, sin tocar nada).
export ROCOLA_CLIMA_API="${ROCOLA_CLIMA_API:-http://127.0.0.1:7}" ROCOLA_LUGAR_API="${ROCOLA_LUGAR_API:-http://127.0.0.1:7/lugar}"
export ROCOLA_LETRA_API="${ROCOLA_LETRA_API:-http://127.0.0.1:7}" ROCOLA_GENIUS_API="${ROCOLA_GENIUS_API:-http://127.0.0.1:7}"
export ROCOLA_PAQUETE_KBS=0
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd); SIS=$(cd "$XP/../.." && pwd)
T=${T:-/root/rocola-trabajo/v55/B}; SX="$G/../spotify-xp"
FIJO=${FIJO:-$T/fijo}; BASECAL=${BASECAL:-$T/basecal}
CPUS=${CPUS:-2,3}; RES=${RES:-1280x1024}; L=${L:-180}; ARR_S=${ARR_S:-150}; CADA=${CADA:-2}
MV=(MALLOC_ARENA_MAX=2 MALLOC_MMAP_THRESHOLD_=262144 MALLOC_TRIM_THRESHOLD_=1048576 ROCOLA_RAM_MB=2442)
[ -z "${EXTRA_OS+x}" ] && EXTRA_OS='agudos_mp3=1\ntono_parejo=1\nnivel_lufs=-24\nluna_camino=1\nnebulosas=0'
mkdir -p "$T/despierta"
progx() { if [ "${1#aot:}" != "$1" ]; then echo "$(cd "${1#aot:}" && pwd)/rocola-xp"; else echo "dotnet $(cd "$1" && pwd)/rocola-xp.dll"; fi; }
caso="${1:-}"
case "$caso" in
  resumen) shift; python3 "$G/tabla.py" resumen "$T/despierta" "$@"; exit $? ;;
  compara) shift; python3 "$G/tabla.py" compara "$T/despierta" "$@"; exit $? ;;
  "") sed -n 2,13p "$0"; exit 1 ;;
esac
prog="$1"; nombre="${2:?falta el NOMBRE}"
[ -f "$BASECAL/listo" ] || { echo "falta la base caliente del banco ($BASECAL): bash ../banco/prueba.sh prepara PROGRAMA"; exit 1; }
mkdir -p "$T"; exec 9> "$T/fijo.lock"; flock 9   # (una sesion a la vez por $FIJO, como el banco: espera su turno)
RX=($(progx "$prog")); o="$T/despierta/$nombre"; API="$T/api-falsa"; FALSO="$T/falso"; AL="$T/alsa"
rm -rf "$o"; mkdir -p "$o/run" "$o/soloist" "$o/api"
rm -rf "$FIJO/datos" "$FIJO/disco"; mkdir -p "$FIJO"; cp -a "$BASECAL/datos" "$FIJO/datos"; cp -al "$BASECAL/disco" "$FIJO/disco"
find "$FIJO/disco" -type f ! -name "*_v2.png" ! -name "*_v2.jpg" ! -name "*.pak" -exec sh -c 'for f; do cp -p "$f" "$f.cp$$" && mv -f "$f.cp$$" "$f"; done' sh {} +
d="$FIJO/datos"; dk="$FIJO/disco"; rm -f "$d/rocola_os_bitacora.txt" "$d/rocola_error.txt" "$d/rocola_estado.txt"
[ -n "$EXTRA_OS" ] && printf '%b\n' "$EXTRA_OS" >> "$d/rocola_os.txt"
plan=$(python3 "$G/plan.py" "$T/bib/musica" "$ARR_S" "$L") || exit 1
PULSA=$(echo "$plan" | sed -n 1p); TRAMOS=$(echo "$plan" | sed -n 2p); FIN=$(echo "$plan" | sed -n 3p)
echo "$TRAMOS" | tr ',' '\n' > "$o/tramos.txt"
P=$((30000 + ($$ * 7 + RANDOM) % 20000))
( cd "$o/api" && API_CATALOGO="$T/cat" exec dotnet "$API/api-falsa.dll" $P "$o/api" id-de-prueba secreto-de-prueba refresco-1 > "$o/api/salida.txt" 2>&1 ) &
APIPID=$!; for i in $(seq 1 200); do [ -f "$o/api/listo" ] && break; sleep 0.1; done
printf 'pcm_type.reloj { lib "%s" }\npcm.reloj { type reloj  registro "%s" }\n' "$AL/libasound_module_pcm_reloj.so" "$o/registro.txt" > "$o/alsa.conf"
mkdir -p "$dk/catalogo/portadas-pack"
echo "== sesion $nombre: ${RX[*]}, nucleos $CPUS, $RES, estados de $L s, $FIN s en total"
echo "carga al empezar $(cut -d' ' -f1-3 /proc/loadavg)" > "$o/carga.txt"
( cd "$d" && exec taskset -c "$CPUS" env "${MV[@]}" ROCOLA_DATOS="$d" ROCOLA_RUN="$o/run" ROCOLA_ALSA=reloj ALSA_CONFIG_PATH=/usr/share/alsa/alsa.conf:$o/alsa.conf \
    ROCOLA_PANTALLA=fuera:$RES ROCOLA_PULSA="$PULSA" ROCOLA_CAPTURA_SALE=0 TZ=America/Mexico_City ROCOLA_OS=1 LP_NUM_THREADS=2 \
    ROCOLA_CIELO_FECHA="2026-11-18 21:00" \
    ROCOLA_SPOTIFY_API="http://127.0.0.1:$P/v1" ROCOLA_SPOTIFY_CUENTAS="http://127.0.0.1:$P" \
    ROCOLA_CATALOGO_URL="http://127.0.0.1:$P/catalogo" ROCOLA_PORTADAS_CATALOGO="http://127.0.0.1:$P" ROCOLA_CATALOGO_ESPERA_S=0 \
    ROCOLA_IA_DATOS="$dk/ia-xp" ROCOLA_SOLOIST_DATOS="$o/soloist" ROCOLA_SOLOIST_BIN="$SX/vigilante-falso.sh" SOLOIST_FALSO_BIN="$FALSO" \
    SOLOIST_FALSO_LOG=/dev/null VIGILANTE_FALSO_LOG=/dev/null "${RX[@]}" > "$o/salida.txt" 2>&1 ) &
ROCOLA=$!
sleep 1
# (el muestreador va en los nucleos que NO usa la rocola, si los hay)
python3 "$G/muestrea.py" $ROCOLA "$o/muestras.tsv" "$CADA" & MU=$!
t0=$(date +%s)
while kill -0 $ROCOLA 2>/dev/null && [ $(( $(date +%s) - t0 )) -lt $(( FIN + 5 )) ]; do sleep 2; done
vivo=0; kill -0 $ROCOLA 2>/dev/null && vivo=1
echo "carga al acabar $(cut -d' ' -f1-3 /proc/loadavg)" >> "$o/carga.txt"
cp "$o/run/rocola-vivo.txt" "$o/vivo-final.txt" 2>/dev/null
kill -TERM $ROCOLA 2>/dev/null; for i in $(seq 1 60); do kill -0 $ROCOLA 2>/dev/null || break; sleep 1; done; kill -KILL $ROCOLA 2>/dev/null; wait $ROCOLA 2>/dev/null
wait $MU 2>/dev/null; kill $APIPID 2>/dev/null; wait $APIPID 2>/dev/null
[ $vivo = 1 ] || echo "OJO: la rocola se cerro antes de tiempo (mira $o/salida.txt)"
cp "$d/rocola_error.txt" "$d/rocola_os_bitacora.txt" "$o/" 2>/dev/null
rm -rf "$d" "$dk"
python3 "$G/tabla.py" resumen "$T/despierta" "$nombre" | tee "$o/resumen.txt"
