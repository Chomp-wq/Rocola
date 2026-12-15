#!/bin/bash
# La 55, pantalla: los cuadros con 2 nucleos (taskset -c 0,1) y la memoria por cuadro, cada cosa apagada y encendida, a 1280x1024 (como ../fv4/medida.sh).
#   DATOS0=... W=... [B33=... CATALOGO=...] bash medida.sh PROGRAMA [escenas]   (escenas: f31 f32 f33; todas si no se dicen)
#   Con el cielo, las fiestas y lo demas como vienen de fabrica (QUIETO=0). Dos pasadas:
#   1. los cuadros: una rocola a la vez en los nucleos 0 y 1, con mr-cuadros (la hora de cada cuadro) y SIN memoria-cuadro (las dos se enganchan
#      a Anfitrion.AlComponer y la ultima en arrancar le quita el sitio a la otra).
#   2. la memoria por cuadro: ROCOLA_OS=1 (memoria-cuadro va de fabrica), apagada y encendida a la vez; el renglon de memoria-cuadro al cerrar.
#   f31: se abre el buscador, se sube al atajo y se abre la lista. f32: se pide dos veces la misma (la segunda con VERDE otra vez).
#   f33: B33 (la biblioteca de 8 432 discos sin portada de biblioteca33.py) con el catalogo completo: la ventana cubre el indice trabajando de fondo.
set -u
G=$(cd "$(dirname "$0")" && pwd); B=${1:?uso: medida.sh PROGRAMA [escenas]}; shift
escenas="${*:-f31 f32 f33}"
export W=${W:-/tmp/p55-medida} QUIETO=0 ROCOLA_CN_SIN_REPASO=1; M=$W/medida; mkdir -p "$M"
CAT=${CATALOGO:-}; unset CATALOGO MUSICA SIGUE ACABA
# las funciones de fabrica (las de ROCOLA_OS=1) sin memoria-cuadro, con la de la 55 (pantalla_55) y mr-cuadros, que solo va en la lista
LISTA="actualiza_sistema,archivos,bocinas_celular,buscador2,buscador_letra,sugerencias,cadena_nueva,medida_nueva,copias,calidad_spotify,caratulas-rapidas,casillas-listas,convierte,disco_dorado,ajustes_ayudas,pedidas_bar,guarda_usb,huecos_mide,letras_mp3,letra_cielo,limpieza_arranque,loop_directo,medida_rapida,medida-repaso,memoria,musica-casa,noche_23,noche-horarios,noche_video,pantalla,pared,palomito_fuera,chomps_mas1,salida_audio,salida_nueva,spotify_arranque,spotify,telefono,telefono_ideas,ventana-unica,vida,pantalla_55,mr-cuadros"
ACABA31='4|Otra Banda/02 Tema 2.mp3\n12|Otra Banda/01 Tema 1.mp3\n30|Los Ejemplos - Disco Uno/02 Cancion 2.mp3'
# escena E: su PULSA, su clave, desde y hasta que ms se mide, cuantos segundos y sus variables
esc() {
  V=(); S=34; H=32000; unset ACABA MUSICA CATALOGO
  case $1 in
    f31) P="7:67,8:27+38,9.5:38,10:38,10.5:13"; K=acaba_de_sonar; D=11000; export ACABA="$ACABA31" ;;
    f32) P="7:67,8:13,9:13,9.5:27,10:39,10.5:13,11:13,11.5:40,12:13,12.5:38,13:13"; K=ya_en_cola; D=8000 ;;
    f33) P=""; K=portada_paquete; D=8000; S=64; H=62000
         export MUSICA=${B33:?B33: la biblioteca de biblioteca33.py} CATALOGO=${CAT:?CATALOGO: el catalogo y su paquete} ;;
  esac
}
cl() { [ "$1" = encendido ] && printf '%s=1\\n' "$K" || printf ''; }
for e in $escenas; do esc $e; for m in apagado encendido; do
  OS="$LISTA" NUCLEOS=0,1 bash "$G/corre.sh" "$B" c-$e-$m 1280x1024 "$P" "" $S "$(cl $m)" ROCOLA_MR_CUADROS="$M/$e-$m.txt" "${V[@]}"
  echo "$D $H" > "$M/$e-$m.desde"
done; done
for e in $escenas; do esc $e
  for m in apagado encendido; do OS=1 bash "$G/corre.sh" "$B" r-$e-$m 1280x1024 "$P" "" $S "$(cl $m)" "${V[@]}" & done; wait
  for m in apagado encendido; do grep -h "\[memoria-cuadro\] al cerrar" "$W/r-$e-$m/datos/rocola_os_bitacora.txt" | sed 's/.*al cerrar[^:]*: //' > "$M/$e-$m.mem"; done
done
for e in $escenas; do for m in apagado encendido; do
  python3 "$G/../fv4/estad.py" $(cat "$M/$e-$m.desde") "$M/$e-$m.txt"
  sed 's/^/    memoria: /' "$M/$e-$m.mem"
done; done
