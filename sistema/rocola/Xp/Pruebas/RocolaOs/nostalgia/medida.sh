#!/bin/bash
# NOSTALGIA (la 55): los cuadros con 2 nucleos (taskset -c 0,1) y la memoria por cuadro, cada cosa apagada y encendida (como fv4/medida.sh).
#   DATOS0=<datos.sh> W=... bash medida.sh PROGRAMA [escenas]   (escenas: anio f29 f28 todo; todas si no se dicen)
#   anio: la pared a 1280x1024 con nostalgia_ficha_anio (el hilo que lee las etiquetas y la ficha con el año), de 2 a 32 s
#   f29: el buscador con los atajos por decada y la lista de los 80 (clic), de 10 a 32 s
#   f28: la atraccion con «Un dia como hoy» (ROCOLA_CIELO_FECHA el 15-12-2026: sale el de 40 años), de 45 a 64 s (corre 66 s)
#   todo: las tres claves encendidas en la pared, de 2 a 32 s
#   Dos pasadas: 1. los cuadros (mr-cuadros, una rocola a la vez en los nucleos 0 y 1); 2. memoria-cuadro (ROCOLA_OS=1), apagada y encendida a la vez.
set -u
G=$(cd "$(dirname "$0")" && pwd); C="$G/../fv4/corre.sh"; B=${1:?uso: medida.sh PROGRAMA [escenas]}; shift
escenas="${*:-anio f29 f28 todo}"
export W=${W:-/tmp/nostalgia-medida} QUIETO=0 ROCOLA_CN_SIN_REPASO=1; M=$W/medida; mkdir -p "$M"
LISTA="actualiza_sistema,archivos,bocinas_celular,buscador2,buscador_letra,sugerencias,cadena_nueva,medida_nueva,copias,calidad_spotify,caratulas-rapidas,casillas-listas,convierte,disco_dorado,ajustes_ayudas,pedidas_bar,guarda_usb,huecos_mide,letras_mp3,letra_cielo,limpieza_arranque,loop_directo,medida_rapida,medida-repaso,memoria,musica-casa,noche_23,noche-horarios,noche_video,pantalla,pared,palomito_fuera,chomps_mas1,salida_audio,salida_nueva,spotify_arranque,spotify,telefono,telefono_ideas,ventana-unica,vida,nostalgia,mr-cuadros"
SEM=$'9|Otra Banda/01 Tema 1.mp3\n5|Otra Banda/03 Tema 3.mp3\n3|Los Ejemplos - Disco Uno/02 Cancion 2.mp3'
esc() {
  export SEMANA= PEDIDAS=
  case $1 in
    anio) P=""; K='nostalgia_ficha_anio=1\n'; D=2000; H=32000; S=34 ;;
    f29)  P="7:67,8:27+38,9.5:clic:270:137"; K='nostalgia_decadas=1\n'; D=10000; H=32000; S=34; export SEMANA="$SEM" ;;
    f28)  P=""; K='nostalgia_dia_como_hoy=1\n'; D=45000; H=64000; S=66 ;;
    todo) P=""; K='nostalgia_dia_como_hoy=1\nnostalgia_decadas=1\nnostalgia_ficha_anio=1\n'; D=2000; H=32000; S=34 ;;
  esac
}
cl() { [ "$1" = encendido ] && printf '%s' "$K" || printf ''; }
for e in $escenas; do esc $e; for m in apagado encendido; do
  OS="$LISTA" NUCLEOS=0,1 bash "$C" "$B" c-$e-$m 1280x1024 "$P" "" $S "$(cl $m)" ROCOLA_MR_CUADROS="$M/$e-$m.txt" ROCOLA_CIELO_FECHA="2026-12-15 21:00" > /dev/null
  echo "$D $H" > "$M/$e-$m.desde"
done; done
for e in $escenas; do esc $e
  for m in apagado encendido; do OS=1 bash "$C" "$B" r-$e-$m 1280x1024 "$P" "" $S "$(cl $m)" ROCOLA_CIELO_FECHA="2026-12-15 21:00" > /dev/null & done; wait
  for m in apagado encendido; do grep -h "\[memoria-cuadro\] al cerrar" "$W/r-$e-$m/datos/rocola_os_bitacora.txt" | sed 's/.*al cerrar[^:]*: //' > "$M/$e-$m.mem"; done
done
for e in $escenas; do for m in apagado encendido; do
  python3 "$G/../fv4/estad.py" $(cat "$M/$e-$m.desde") "$M/$e-$m.txt"
  sed 's/^/    memoria: /' "$M/$e-$m.mem"
done; done
