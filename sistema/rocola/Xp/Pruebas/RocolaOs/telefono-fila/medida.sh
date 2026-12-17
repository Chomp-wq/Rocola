#!/bin/bash
# (la 57, telefono-fila) ¿LAS PORTADAS DEL TELEFONO LE QUITAN CUADROS A LA PANTALLA? La rocola entera fuera de pantalla a 1280x1024 en 2 nucleos (taskset -c 0,1),
# con 60 discos mas de musica inventada (MUCHOS=60 en datos.sh, portadas de 1000 px), y un «telefono» (carga.mjs, Chromium en los nucleos 2 y 3) que hace lo MISMO
# con el programa de antes y con el nuevo: el Inicio quieto, luego busca palabra tras palabra y pone de vez en cuando, luego «La fila» abierta.
#   bash medida.sh ANTES NUEVO [VUELTAS]    (carpetas con rocola-xp.dll, o aot:CARPETA; VUELTAS 3: antes-1 nuevo-1 antes-2 nuevo-2 ...)
#   M (donde quedan los resultados), D0 (los datos; si no, datos.sh con MUCHOS=60), PUERTO, CARGA («QUIETA BUSCA FILA» en segundos; 35 60 30)
# Por fase: el intervalo entre cuadros (mr-cuadros: p50, p95, p99, maximo y cuantos pasan de 33,4 ms) y el procesador de la rocola (% de UN nucleo; y del hilo
# del telefono: los hilos «RocolaOs:telefo…», el servidor y, en el nuevo, el de las portadas). Sin lo de la primera vez de cada sesion (huecos_mide=0, copias=0,
# medida_nueva=0, como dice AGENTS.md para comparar dos programas en el banco). Al final, la mediana de las vueltas de cada uno.
set -u
G=$(cd "$(dirname "$0")" && pwd)
A=${1:?uso: medida.sh ANTES NUEVO [VUELTAS]}; N=${2:?uso: medida.sh ANTES NUEVO [VUELTAS]}; V=${3:-3}
M=${M:-/tmp/fila-medida}; mkdir -p "$M"
if [ -z "${D0:-}" ]; then MUCHOS=60 bash "$G/datos.sh" "$M/datos0" > /dev/null || exit 1; D0=$M/datos0; fi
# las funciones de fabrica (las de ROCOLA_OS=1 de la 56) sin memoria-cuadro (se engancha al mismo sitio) y con mr-cuadros
LISTA="actualiza_sistema,archivos,aurora_vibra,bocinas_celular,buscador2,buscador_letra,sugerencias,cadena_nueva,medida_nueva,copias,calidad_spotify,caratulas-rapidas,casillas-listas,vidrio,convierte,disco_dorado,disco-errores,dueno,fondo_capa_de_fabrica,pared_letra_grande,disco_nuevo,portada_dibujada,fv2,guia_atraccion,necesitas_ayuda,teclado_facil,ajustes_ayudas,pedidas_bar,cola_aviso,cola_fila,elige_todas,festejo_pedida,guarda_usb,huecos_mide,latencia-botones,letras_mp3,letra_cielo,limpieza_arranque,loop_directo,medida_rapida,medida-repaso,memoria,musica-casa,noche_23,noche-horarios,noche_video,nostalgia,pantalla,pantalla_1024,pantalla_55,pared,palomito_fuera,chomps_mas1,salida_audio,salida_nueva,spotify_arranque,spotify,tablas-rapidas,tecnicas_equipo,telefono,telefono_ideas,temperatura,ventana-unica,vida,mr-cuadros"
[ -n "${LISTA_DE:-}" ] && LISTA=$(cat "$LISTA_DE")
una() { # PROGRAMA NOMBRE
  local w=/tmp/fm-$2; rm -rf "$w" "$M/$2".*
  OS="$LISTA" EXTRA_OS="${EXTRA_OS:-huecos_mide=0 copias=0 medida_nueva=0}" NUCLEOS=0,1 PANTALLA=1280x1024 SEGUNDOS=400 DATOS0="$D0" W="$w" PUERTO=${PUERTO:-18851} EXTRA_ENV="ROCOLA_MR_CUADROS=$M/$2.cuadros" SOLO_CORRE=1 \
    bash "$G/prueba.sh" "$1" > "$M/$2.enlaces" 2>&1 &
  local pp=$! i rp=""
  for i in $(seq 1 400); do [ "$(grep -c '^http' "$M/$2.enlaces")" -ge 2 ] && break; sleep 0.5; done
  cp "$w/t0" "$M/$2.t0"
  rp=$(cat "$w/pid" 2>/dev/null); if [ -z "$rp" ] || ! grep -q rocola-xp "/proc/$rp/cmdline" 2>/dev/null; then echo "$2: no encuentro la rocola"; kill $pp; return; fi
  ( while kill -0 "$rp" 2>/dev/null; do
      l="$(date +%s%3N) $(awk '{print $14+$15}' "/proc/$rp/stat" 2>/dev/null)"; h=0
      for t in /proc/$rp/task/*; do [ "$(cat "$t/comm" 2>/dev/null)" = "RocolaOs:telefo" ] && h=$((h + $(awk '{print $14+$15}' "$t/stat" 2>/dev/null || echo 0))); done
      echo "$l $h"; sleep 1; done ) > "$M/$2.cpu" &
  local sp=$!
  taskset -c 2,3 "${NODE:-node}" "$G/carga.mjs" "$(head -1 "$M/$2.enlaces" | grep '^http')" ${CARGA:-} > "$M/$2.fases" 2>&1
  kill -TERM "$rp" 2>/dev/null; wait $pp 2>/dev/null; kill $sp 2>/dev/null
  echo "$2: $(grep -c '^C ' "$M/$2.cuadros" 2>/dev/null) cuadros; $(grep BUSQUEDAS "$M/$2.fases")"
}
# (INVIERTE=1: el nuevo primero en cada vuelta; DESDE: el numero de la primera vuelta, para sumar vueltas a las de antes en la misma M)
D=${DESDE:-1}
for v in $(seq "$D" $((D + V - 1))); do if [ -n "${INVIERTE:-}" ]; then una "$N" nuevo-$v; una "$A" antes-$v; else una "$A" antes-$v; una "$N" nuevo-$v; fi; done
python3 "$G/analiza.py" "$M" $((D + V - 1))
