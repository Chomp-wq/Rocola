#!/bin/bash
# La 55, pantalla (F31, F32, F33): corre la rocola entera fuera de pantalla con datos inventados (la usan prueba.sh, capturas.sh y medida.sh).
#   bash corre.sh PROGRAMA NOMBRE PANTALLA "PULSA" "CAPTURAS" SEGUNDOS "CLAVES" [VAR=valor...]
#   Como ../fv4/corre.sh (PROGRAMA: la carpeta con rocola-xp.dll, o «aot:CARPETA» con el rocola-xp de NativeAOT; PANTALLA: 1280x1024 o 1024x768;
#   PULSA: como ROCOLA_PULSA; CAPTURAS: «seg:nombre,...», sin .png, van a $SALIDA; CLAVES: renglones extra de rocola_os.txt), y ademas:
#   ACABA="minutos|ruta bajo musica/\n...": un rocola_acaba_de_sonar.txt (F31) con esas, la primera la mas reciente.
#   SINPORTADA=1: los discos de musica/ sin folder.jpg (F33). MUSICA=CARPETA: esa biblioteca en lugar de la de DATOS0 (copiada con enlaces duros).
#   CATALOGO=CARPETA (F33): el catalogo de la pared (rocola_catalogo.tsv.gz y .txt) y su paquete de portadas (CARPETA/pack) ya bajados: se ponen
#   (enlazados) en W/NOMBRE/catalogo, con lo grande en W/NOMBRE/ia y el espacio propio en W/NOMBRE, la llave de Spotify inventada y spotify=1; toda
#   la red al sumidero 127.0.0.1:7 (no se baja nada). SALE=0: no se cierra al tomar la ultima captura (de fabrica si, si hay capturas). DATOS0: la carpeta de partida (musica/ con los seis tonos y rocola_teclas.txt);
#   W: la de trabajo (se rehace W/NOMBRE); SALIDA: donde van las capturas (por defecto W/capturas); NUCLEOS: «0,1» la corre con taskset.
#   QUIETO=0: sin apagar el cielo, las fiestas, el clima, el vidrio ni la aurora (para medir los cuadros como en el bar).
set -u
G=$(cd "$(dirname "$0")" && pwd)
p=$1; n=$2; res=$3; pulsa=$4; caps=$5; seg=$6; claves=$7; shift 7
if [ "${p#aot:}" != "$p" ]; then prog=(); exe="$(cd "${p#aot:}" && pwd)/rocola-xp"; else exe=""; prog=("$(cd "$p" && pwd)/rocola-xp.dll"); fi
W=${W:-/tmp/p55-trabajo}; DATOS0=${DATOS0:?DATOS0: la carpeta de partida de las baterias}
SALIDA=${SALIDA:-$W/capturas}; mkdir -p "$SALIDA"
w=$W/$n; d=$w/datos
Q='cielo=0\nfiestas=0\nclima=0\nvidrio=0\naurora_vibra=0\n'; [ "${QUIETO:-1}" = 0 ] && Q=''   # QUIETO=0: el cielo y lo demas como de fabrica
if [ "${SIGUE:-0}" = 1 ] && [ -d "$d" ]; then   # SIGUE=1: la misma carpeta de la corrida anterior (como un segundo arranque), sin rehacer nada
  [ -n "$claves" ] && printf "$Q%b" "$( [ -n "${CATALOGO:-}" ] && echo 'spotify=1\n')$claves" > "$d/rocola_os.txt"
  cat_env=(); [ -n "${CATALOGO:-}" ] && cat_env=(ROCOLA_IA_DATOS="$w/ia" ROCOLA_ACTUALIZA_DATOS="$w" ROCOLA_CATALOGO_URL=http://127.0.0.1:7/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:7
           ROCOLA_SPOTIFY_API=http://127.0.0.1:7/v1 ROCOLA_SPOTIFY_CUENTAS=http://127.0.0.1:7 ROCOLA_CATALOGO_ESPERA_S=3600)
else
rm -rf "$w"; mkdir -p "$w"; cp -r "$DATOS0" "$w/datos"
# /run en la rocola es tmpfs (memoria; board/rocola/rootfs_overlay/etc/acpi): aqui tambien, para que el estado que escriben las funciones cada
# pocos segundos no caiga en el disco de la prueba y se forme detras de lo que otro hilo escribe ahi. RUN_EN_DISCO=1: como antes, en $w/run.
if [ "${RUN_EN_DISCO:-0}" = 1 ] || [ ! -d /dev/shm ]; then mkdir -p "$w/run"
else rr="/dev/shm/rocola-p55-$(echo "$w" | md5sum | cut -c1-12)"; rm -rf "$rr"; mkdir -p "$rr"; ln -s "$rr" "$w/run"; fi
if [ -n "${MUSICA:-}" ]; then rm -rf "$d/musica"; cp -al "$MUSICA" "$d/musica"; fi
[ "${SINPORTADA:-0}" = 1 ] && find "$d/musica" -iname 'folder.jpg' -delete
cat_env=()
if [ -n "${CATALOGO:-}" ]; then
  mkdir -p "$w/ia" "$w/catalogo/portadas-pack"
  for f in rocola_catalogo.tsv.gz rocola_catalogo.txt; do ln -s "$CATALOGO/$f" "$w/catalogo/$f"; done
  for f in "$CATALOGO"/pack/*; do ln -s "$f" "$w/catalogo/portadas-pack/$(basename "$f")"; done
  printf 'client_id=id-de-prueba\nclient_secret=secreto-de-prueba\n' > "$d/rocola_spotify_api.txt"; chmod 600 "$d/rocola_spotify_api.txt"
  claves="spotify=1\n$claves"
  cat_env=(ROCOLA_IA_DATOS="$w/ia" ROCOLA_ACTUALIZA_DATOS="$w" ROCOLA_CATALOGO_URL=http://127.0.0.1:7/catalogo ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:7
           ROCOLA_SPOTIFY_API=http://127.0.0.1:7/v1 ROCOLA_SPOTIFY_CUENTAS=http://127.0.0.1:7 ROCOLA_CATALOGO_ESPERA_S=3600)
fi
printf "$Q%b" "$claves" > "$d/rocola_os.txt"
fi
export TZ=${TZ:-America/Mexico_City}
if [ -n "${ACABA:-}" ]; then
  { echo "# prueba"; printf '%b\n' "$ACABA" | while IFS='|' read -r m r; do [ -n "$r" ] && echo "$(date -d "$m minutes ago" +%Y%m%d%H%M%S)	$d/musica/$r"; done; } > "$d/rocola_acaba_de_sonar.txt"
fi
c=""; if [ -n "$caps" ]; then IFS=',' read -ra cs <<< "$caps"; for e in "${cs[@]}"; do c="$c,${e%%:*}:$SALIDA/${e#*:}.png"; done; fi
pre=(); [ -n "${NUCLEOS:-}" ] && pre=(taskset -c "$NUCLEOS")
if [ -n "$exe" ]; then cmd=("$exe"); else cmd=(dotnet "${prog[0]}"); fi
( cd "$d" && exec env ROCOLA_OS="${OS:-1}" ROCOLA_DATOS="$d" ROCOLA_RUN="$w/run" ROCOLA_ALSA=null ROCOLA_RED_PRUEBA=0 \
  ROCOLA_CLIMA_API=http://127.0.0.1:7 ROCOLA_LUGAR_API=http://127.0.0.1:7/lugar ROCOLA_LETRA_API=http://127.0.0.1:7 ROCOLA_GENIUS_API=http://127.0.0.1:7 \
  ROCOLA_PANTALLA="fuera:$res" ROCOLA_PULSA="$pulsa" ROCOLA_CAPTURA="${c#,}" ROCOLA_CAPTURA_SALE=${SALE:-$([ -n "$c" ] && echo 1 || echo 0)} "${cat_env[@]}" "$@" \
  "${pre[@]}" timeout "$seg" "${cmd[@]}" > "$w/salida.txt" 2>&1 )
echo "$n: salida $?"
