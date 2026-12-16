#!/bin/bash
# FV4: corre la rocola entera fuera de pantalla con datos inventados (la usan capturas.sh y medida.sh).
#   bash corre.sh PROGRAMA NOMBRE PANTALLA "PULSA" "CAPTURAS" SEGUNDOS "CLAVES" [VAR=valor...]
#   PROGRAMA: la carpeta con rocola-xp.dll; PANTALLA: 1280x1024 o 1024x768; PULSA: como ROCOLA_PULSA; CAPTURAS: «seg:nombre,...» (sin .png, van
#   a $SALIDA; vacio: ninguna); CLAVES: renglones extra de rocola_os.txt («ajustes_vistazo=1\n»).
#   DATOS0: la carpeta de partida de las baterias (musica/ con los seis tonos y rocola_teclas.txt); W: la de trabajo (se rehace W/NOMBRE);
#   SALIDA: donde van las capturas (por defecto W/capturas); OS: lo que va en ROCOLA_OS (por defecto 1); NUCLEOS: «0,1» la corre con taskset.
#   SEMANA="veces|ruta bajo musica/\n...": un rocola_semana.txt de hoy; PEDIDAS=juntas|hora: un rocola_pedidas.txt inventado (pedidas.py).
#   QUIETO=0: el cielo, las fiestas, el clima, el vidrio y la aurora como vienen de fabrica (si no, apagados, para que se vea lo que cambia).
set -u
G=$(cd "$(dirname "$0")" && pwd)
prog=$(cd "$1" && pwd); n=$2; res=$3; pulsa=$4; caps=$5; seg=$6; claves=$7; shift 7
W=${W:-/tmp/fv4-trabajo}; DATOS0=${DATOS0:?DATOS0: la carpeta de partida de las baterias}
SALIDA=${SALIDA:-$W/capturas}; mkdir -p "$SALIDA"
w=$W/$n; rm -rf "$w"; mkdir -p "$w/run"; cp -r "$DATOS0" "$w/datos"; d=$w/datos
quieto='cielo=0\nfiestas=0\nclima=0\nvidrio=0\naurora_vibra=0\ncola_aviso=0\ncola_fila=0\nelige_todas=0\nfestejo_pedida=0\npared_letra_grande=0\ndisco_nuevo=0\nportada_dibujada=0\nteclado_facil=0\nnecesitas_ayuda=0\najustes_buscar=0\najustes_vistazo=0\npedidas_guardar=0\npedidas_juntas=0\npedidas_semana_marca=0\npedidas_para_hora=0\nacaba_de_sonar=0\nya_en_cola=0\nportada_paquete=0\nrespaldo_usb=0\ntelefono_semana=0\nrevisa_biblioteca=0\nesconder=0\nnostalgia_dia_como_hoy=0\nnostalgia_decadas=0\nnostalgia_ficha_anio=0\nalgo_paso=0\nanuncio_bar=0\ntelefono_seguro=0\ntelefono_roles=0\ntelefono_pedir=0\nguia_atraccion=0\nfondo_capa_fabrica=1\npantalla_1024=0\n';   # (la 55: lo encendido de fabrica, en 0)
 [ "${QUIETO:-1}" = 0 ] && quieto=''
printf '%b%b' "$quieto" "$claves" > "$d/rocola_os.txt"
export TZ=${TZ:-America/Mexico_City}
if [ -n "${SEMANA:-}" ]; then
  dia=$(date -d '8 hours ago' +%F)
  { echo "semana=1"; while IFS='|' read -r v r; do echo "$dia|$v|$d/musica/$r"; done <<< "$SEMANA"; } > "$d/rocola_semana.txt"
fi
[ -n "${PEDIDAS:-}" ] && python3 "$G/pedidas.py" "$d" "$PEDIDAS" > "$d/rocola_pedidas.txt"
c=""; if [ -n "$caps" ]; then IFS=',' read -ra cs <<< "$caps"; for e in "${cs[@]}"; do c="$c,${e%%:*}:$SALIDA/${e#*:}.png"; done; fi
pre=(); [ -n "${NUCLEOS:-}" ] && pre=(taskset -c "$NUCLEOS")
( cd "$d" && exec env ROCOLA_OS="${OS:-1}" ROCOLA_DATOS="$d" ROCOLA_RUN="$w/run" ROCOLA_ALSA=null ROCOLA_RED_PRUEBA=0 \
  ROCOLA_CLIMA_API=http://127.0.0.1:7 ROCOLA_LUGAR_API=http://127.0.0.1:7/lugar ROCOLA_LETRA_API=http://127.0.0.1:7 ROCOLA_GENIUS_API=http://127.0.0.1:7 \
  ROCOLA_PANTALLA="fuera:$res" ROCOLA_PULSA="$pulsa" ROCOLA_CAPTURA="${c#,}" ROCOLA_CAPTURA_SALE=$([ -n "$c" ] && echo 1 || echo 0) "$@" \
  "${pre[@]}" timeout "$seg" dotnet "$prog/rocola-xp.dll" > "$w/salida.txt" 2>&1 )
echo "$n: salida $?"
