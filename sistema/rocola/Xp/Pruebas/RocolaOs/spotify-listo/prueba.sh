#!/bin/bash
# SPOTIFY LISTO ANTES AL PRENDER (la 55, SP, B19): cuanto tarda, del arranque de la rocola a la sesion de Spotify, con el Soloist FALSO. Corre rocola-xp N veces
# (fuera de pantalla, ROCOLA_OS=spotify, datos nuevos cada vez) y, del registro del Soloist falso (ms desde que el nacio), mide:
#   ws_a_conecta   = lo que pasa desde que Soloist escribe ws.port («ws en») hasta que rocola-xp conecta («conecta un cliente»)
#   conecta_a_auth = de ahi a la primera orden get_auth_state
# y, si el programa lo dice (la 55 con B19), «Spotify listo: ...» de la bitacora de Spotify (vigilante abierto, WebSocket y sesion, en ms desde que arranco el modo).
#   bash prueba.sh N PROGRAMA [PROGRAMA2 ...]   (N vueltas; PROGRAMA: la carpeta con rocola-xp.dll; con varios, los alterna en la misma tanda)
# Cada vuelta suma 12 s. La maquina debe estar quieta (nice); mide con la mediana. Para el A4 (taskset 2 nucleos) pasar TASKSET="taskset -c 0,1".
set -u
G=$(cd "$(dirname "$0")" && pwd); XP=$(cd "$G/../../.." && pwd); SX="$G/../spotify-xp"
N=${1:-5}; shift; progs=("$@")
prog1="${1:?uso: prueba.sh N PROGRAMA [PROGRAMA2...]}"
W=${W:-/root/rocola-trabajo/fase11/spotify-listo}; FALSO=${FALSO:-/root/rocola-trabajo/fase11/sustitucion/falso}
[ -f "$FALSO/soloist-falso.dll" ] || { echo "falta el Soloist falso en $FALSO (corre antes la prueba de sustitucion: lo compila)"; exit 1; }
rm -rf "$W"; mkdir -p "$W"
export ROCOLA_CLIMA_API=http://127.0.0.1:7 ROCOLA_LUGAR_API=http://127.0.0.1:7/lugar ROCOLA_LETRA_API=http://127.0.0.1:7 ROCOLA_GENIUS_API=http://127.0.0.1:7
mediana() { sort -n | awk '{a[NR]=$1} END {if (NR==0) print "-"; else print a[int((NR+1)/2)]}'; }
corre() {   # PROGRAMA INDICE -> deja $W/pN-vV
  local p="$1" k="$2" o="$W/p$3-v$k"; mkdir -p "$o/run" "$o/soloist" "$o/datos"
  printf 'client_id=id-de-prueba\nclient_secret=secreto-de-prueba\n' > "$o/datos/rocola_spotify_api.txt"; chmod 600 "$o/datos/rocola_spotify_api.txt"
  ( cd "$o/datos" && exec ${TASKSET:-} env ROCOLA_DATOS="$o/datos" ROCOLA_RUN="$o/run" ROCOLA_PANTALLA=fuera:1024x768 ROCOLA_OS=spotify ROCOLA_CAPTURA_SALE=0 \
      ROCOLA_SPOTIFY_API="http://127.0.0.1:7/v1" ROCOLA_SPOTIFY_CUENTAS="http://127.0.0.1:7" ROCOLA_CATALOGO_URL="http://127.0.0.1:7/catalogo" ROCOLA_PORTADAS_CATALOGO="http://127.0.0.1:7" \
      ROCOLA_SOLOIST_DATOS="$o/soloist" ROCOLA_SOLOIST_BIN="$SX/vigilante-falso.sh" SOLOIST_FALSO_BIN="$FALSO" SOLOIST_FALSO_LOG="$o/falso.txt" VIGILANTE_FALSO_LOG="$o/vigilante.txt" \
      dotnet "$(cd "$p" && pwd)/rocola-xp.dll" > "$o/salida.txt" 2>&1 ) &
  local pid=$!; sleep 12; kill -TERM $pid 2>/dev/null; sleep 3; kill -KILL $pid 2>/dev/null; pkill -f "$o/soloist" 2>/dev/null; wait $pid 2>/dev/null
  local ws cn au
  ws=$(awk -F'\t' '$3 ~ /^ws en /{print $1; exit}' "$o/falso.txt"); cn=$(awk -F'\t' '$3=="conecta un cliente"{print $1; exit}' "$o/falso.txt")
  au=$(awk -F'\t' '$3 ~ /get_auth_state/{print $1; exit}' "$o/falso.txt" 2>/dev/null); [ -z "$au" ] && au=$(awk -F'\t' '$4 ~ /get_auth_state/{print $1; exit}' "$o/falso.txt")
  echo "${ws:--} ${cn:--} ${au:--} $(grep -h 'Spotify listo' "$o/datos/rocola_spotify.txt" 2>/dev/null | sed 's/^.*Spotify listo: //')"
}
i=0; for p in "${progs[@]:-$prog1}"; do i=$((i + 1)); done; np=$i
for k in $(seq 1 "$N"); do
  i=0; for p in "${progs[@]}"; do i=$((i + 1)); r=$(corre "$p" "$k" "$i"); echo "$i $r" >> "$W/todo.txt"; echo "programa $i vuelta $k: $r"; done
done
echo
for i in $(seq 1 $np); do
  a=$(awk -v i=$i '$1==i && $2!="-" && $3!="-" {print $3-$2}' "$W/todo.txt" | mediana)
  b=$(awk -v i=$i '$1==i && $3!="-" && $4!="-" {print $4-$3}' "$W/todo.txt" | mediana)
  echo "programa $i ($(basename "${progs[$((i-1))]}")): mediana de ws.port a conectar = $a ms; de conectar a get_auth_state = $b ms"
done
