#!/bin/bash
# LA PARED CAMBIA CON UN DISCO ABIERTO: al regresar, el VERDE tiene que abrir el disco que se ve resaltado.
#   bash prueba.sh PROGRAMA            (PROGRAMA: la carpeta con rocola-xp.dll, o «aot:CARPETA»)
#   escondido: se abre un disco del catalogo que Spotify no tiene (404): se esconde y regresa.
#   paginas:   con un disco abierto cambia pared_paginas de 10 a 100; se regresa, una flecha y VERDE.
# W: carpeta de trabajo (se crea una nueva si falta); PUERTO (18941 y 18942); BASE: segundos que se suman (maquina cargada).
# Pide python3 con PIL y ffmpeg. Todo inventado; nada sale a la red. Menos de 2 minutos.
set -u
G=$(cd "$(dirname "$0")" && pwd)
p=${1:?uso: prueba.sh PROGRAMA}
if [ "${p#aot:}" != "$p" ]; then cmd=("$(cd "${p#aot:}" && pwd)/rocola-xp"); else cmd=(dotnet "$(cd "$p" && pwd)/rocola-xp.dll"); fi
W=${W:-$(mktemp -d /tmp/pared-disco-XXXX)}; PUERTO=${PUERTO:-18941}; B=${BASE:-0}
t() { echo $(($1 + B)); }
corre() {   # NOMBRE CODIGO_DE_LA_API PUERTO TECLAS SEG_DE_LA_FOTO [VAR=valor...]
  local n=$1 cod=$2 pu=$3 teclas=$4 foto=$5; shift 5
  local w=$W/$n d=$W/$n/datos api
  mkdir -p "$d/musica/Zeta - Disco" "$w/run" "$w/ia" "$w/tmp"
  python3 "$G/pared.py" datos "$w" || return 1
  ffmpeg -loglevel error -y -f lavfi -i anullsrc -t 2 "$d/musica/Zeta - Disco/01 Uno.mp3"
  printf 'arriba=38\r\nabajo=40\r\nizquierda=37\r\nderecha=39\r\nponer=13\r\nregresar=27\r\nmoneda=67\r\nsaltar=16\r\n' > "$d/rocola_teclas.txt"
  printf 'cielo=0\nfiestas=0\nclima=0\nvidrio=0\naurora_vibra=0\nspotify=1\npared_paginas=10\n' > "$d/rocola_os.txt"
  printf 'client_id=id-de-prueba\nclient_secret=secreto-de-prueba\n' > "$d/rocola_spotify_api.txt"; chmod 600 "$d/rocola_spotify_api.txt"
  python3 "$G/pared.py" api "$pu" "$cod" & api=$!
  local s=http://127.0.0.1:7
  ( cd "$d" && exec env ROCOLA_OS=1 ROCOLA_DATOS="$d" ROCOLA_RUN="$w/run" TMPDIR="$w/tmp" ROCOLA_ALSA=null ROCOLA_RED_PRUEBA=0 \
      ROCOLA_PANTALLA=fuera:1280x1024 ROCOLA_IA_DATOS="$w/ia" ROCOLA_ACTUALIZA_DATOS="$w" ROCOLA_CATALOGO_ESPERA_S=3600 \
      ROCOLA_CLIMA_API=$s ROCOLA_LUGAR_API=$s ROCOLA_LETRA_API=$s ROCOLA_GENIUS_API=$s ROCOLA_CATALOGO_URL=$s/c ROCOLA_PORTADAS_CATALOGO=$s \
      ROCOLA_SPOTIFY_API="http://127.0.0.1:$pu/v1" ROCOLA_SPOTIFY_CUENTAS="http://127.0.0.1:$pu" \
      ROCOLA_PULSA="$teclas" ROCOLA_ESTADO_EN="$(t $foto):$w/estado.txt" ROCOLA_CAPTURA="$(t $foto):$w/foto.png" ROCOLA_CAPTURA_SALE=0 "$@" \
      timeout "$(t $((foto + 8)))" "${cmd[@]}" > "$w/salida.txt" 2>&1 )
  kill "$api"; wait "$api" 2>/dev/null
}
corre escondido 404 "$PUERTO" "$(t 16):39,$(t 17):39,$(t 18):39,$(t 21):13,$(t 36):13" 33 &
a=$!
corre paginas 500 "$((PUERTO + 1))" "$(t 16):39,$(t 17):39,$(t 18):39,$(t 21):13,$(t 33):27~100,$(t 38):39,$(t 44):13" 41 ROCOLA_PARED_PAGINAS_PRUEBA="$(t 27):100" &
b=$!
wait $a $b
mal=0
for n in escondido paginas; do python3 "$G/pared.py" juzga "$W" "$n" "$W/$n/estado.txt" "$W/$n/foto.png" || mal=1; done
[ $mal = 0 ] && echo "TODO BIEN" || echo "HAY FALLAS (fotos y bitacoras en $W)"
exit $mal
