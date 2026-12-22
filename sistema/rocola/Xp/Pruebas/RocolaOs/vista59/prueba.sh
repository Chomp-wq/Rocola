#!/bin/bash
# LA 59, LO QUE SE VE (textos_59, disco_59, reposo_59, buscador_59; RocolaOs.Vista59.cs y vecinos).
#   bash prueba.sh PROGRAMA REF     PROGRAMA y REF (el programa de antes): carpetas con rocola-xp.dll. Variables: W (trabajo), D0 (datos de partida), CUANTAS (a la vez),
#   RES y ESCENAS (para repetir solo algunas; con ESPERADAS = cuantas fotos salen)
#   Las que miden van por reloj: con la maquina muy cargada dan fallos falsos; correr sola (CUANTAS=1).
#   fotos   cada pantalla (pared, disco, buscador, reposo sin fila y con 1 y 3 en la fila) con lo nuevo de fabrica, a 1280x1024 y 1024x768, en $W/fotos-RES
#   igual   con TODAS las claves nuevas en 0 (claves/apaga.sh), igual que REF: se corre REF dos veces y en los puntos que REF repite igual (lo que no se mueve) el nuevo no cambia
#   cambia  con lo de fabrica SI cambia (la prueba sabe distinguir)
set -u
command -v dotnet >/dev/null || export PATH=/root/.dotnet:$PATH
G=$(cd "$(dirname "$0")" && pwd)
P=$(cd "${1:?uso: prueba.sh PROGRAMA REF}" && pwd); REF=$(cd "${2:-${REF:?falta REF}}" && pwd)
export W=${W:-/tmp/rocola-vista59}; rm -rf "$W"; mkdir -p "$W"
export D0=${D0:-/tmp/rocola-infinito/datos0}
QUIETO='cielo=0\nfiestas=0\nclima=0\nvidrio=0\naurora_vibra=0\nnecesitas_ayuda=0\nacaba_de_sonar=0\nnostalgia_dia_como_hoy=0\nanuncio_bar=0\n'
APAGADAS=$(bash "$G/../claves/apaga.sh" "$P" | awk '{printf "%s\\n",$0}')   # todo interruptor nuevo desde la 58, no solo los cuatro de aqui
[ -n "$APAGADAS" ] || { echo 'MAL   no salio la lista de claves nuevas'; exit 1; }
escena() {   # CARPETA PROGRAMA ESCENA RES CLAVES
  local o=$W/$1 p=$2 e=$3 res=$4 claves=$5 d; d=$(mktemp -d "$W/d-XXXX"); mkdir -p "$d/datos" "$d/run" "$o"; cp -r "$D0/." "$d/datos/"
  printf 'estrella_espejo=1\nnieblas=bajo\nestrellas=0\nespectro=0\npatron=bajo\nfugaces=bajo\nanimacion=bajo\n' >> "$d/datos/rocola_config.txt"
  printf 'telefono_pedir=1\r\n' > "$d/datos/rocola_os.txt"; printf "$claves" >> "$d/datos/rocola_os.txt"
  local T=14 PUL="" CAP=""
  paso() { PUL="$PUL,$T:$1"; T=$(awk -v t=$T -v x=${2:-1} 'BEGIN{printf "%.2f",t+x}'); }
  esp() { T=$(awk -v t=$T -v x=$1 'BEGIN{printf "%.2f",t+x}'); }
  foto() { CAP="$CAP,$(awk -v t=$T 'BEGIN{printf "%.2f",t-0.2}'):$o/$e-$1.png"; }
  case $e in
    pared) foto sincred; paso 67 .5; paso 67 2; foto concred; paso 39 .4; paso 39 1.2; paso 13 2.5; foto disco; paso 40 1; paso 13 1.2; foto pedida;;
    buscador) paso 67 .5; paso 67 1; paso 27+38 2; foto vacio; paso 76 .4; paso 85 1.5; foto lu;;
    fila0) esp 25; foto sincred; paso 67 1; paso 27 1; esp 20; foto concred;;
    fila1) paso 67 .4; paso 67 .4; paso 13 2; paso 13 1; paso 40 .4; paso 13 1; paso 27 1; esp 20; foto a;;
    fila3) paso 67 .4; paso 67 .4; paso 67 .4; paso 13 2; paso 13 1; paso 40 .4; paso 13 1; paso 40 .4; paso 13 1; paso 13 1; paso 40 .4; paso 13 1; paso 13 1; paso 27 1; esp 9; foto a;;
  esac
  ( cd "$d/datos" && ROCOLA_PANTALLA=fuera:$res ROCOLA_OS=1 ROCOLA_DATOS="$d/datos" ROCOLA_RUN="$d/run" ROCOLA_ALSA=null ROCOLA_RED_PRUEBA=0 \
      ROCOLA_CLIMA_API=http://127.0.0.1:7 ROCOLA_LUGAR_API=http://127.0.0.1:7/lugar ROCOLA_LETRA_API=http://127.0.0.1:7 ROCOLA_GENIUS_API=http://127.0.0.1:7 \
      ROCOLA_CATALOGO_URL=http://127.0.0.1:9/c ROCOLA_PORTADAS_CATALOGO=http://127.0.0.1:9 TZ=America/Mexico_City ROCOLA_CIELO_FECHA="2026-11-25 21:00" \
      ROCOLA_PULSA="${PUL#,}" ROCOLA_CAPTURA="${CAP#,}" ROCOLA_CAPTURA_SALE=1 timeout -s TERM 120 nice dotnet "$p/rocola-xp.dll" > "$o/$e.log" 2>&1 )
  rm -rf "$d"
}
export -f escena; export QUIETO APAGADAS
for res in ${RES:-1280x1024 1024x768}; do
  for e in ${ESCENAS:-pared buscador fila0 fila1 fila3}; do
    printf '%s\0' "fotos-$res" "$P" "$e" "$res" ""
    printf '%s\0' "antes-$res" "$REF" "$e" "$res" "$QUIETO"
    printf '%s\0' "antes2-$res" "$REF" "$e" "$res" "$QUIETO"
    printf '%s\0' "cero-$res" "$P" "$e" "$res" "$QUIETO$APAGADAS"
    printf '%s\0' "uno-$res" "$P" "$e" "$res" "$QUIETO"
  done
done | xargs -0 -n 5 -P ${CUANTAS:-1} bash -c 'escena "$0" "$1" "$2" "$3" "$4"'
python3 "$G/compara.py" "$W" ${RES:-}
