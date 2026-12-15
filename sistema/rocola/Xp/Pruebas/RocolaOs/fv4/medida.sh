#!/bin/bash
# FV4: los cuadros con 2 nucleos (taskset -c 0,1) y la memoria por cuadro, cada cosa apagada y encendida, a 1280x1024.
#   DATOS0=... W=... bash medida.sh PROGRAMA [escenas]   (escenas: f9 f8 f22l f22c f21 f27; todas si no se dicen)
#   Con el cielo, las fiestas y lo demas como vienen de fabrica (QUIETO=0), para que la pantalla se mueva como en el bar. Dos pasadas:
#   1. los cuadros: una rocola a la vez en los nucleos 0 y 1, 34 s, con mr-cuadros (la hora de cada cuadro). Va SIN memoria-cuadro, porque las
#      dos se enganchan a Anfitrion.AlComponer y la ultima en arrancar le quita el sitio a la otra.
#   2. la memoria por cuadro: ROCOLA_OS=1 (memoria-cuadro va de fabrica), apagada y encendida a la vez; el renglon de memoria-cuadro al cerrar.
#   Al final: el intervalo entre cuadros (p50, p95, p99, maximo y cuantos pasan de 33,4 ms) en la ventana en que se ve lo medido, y la memoria.
set -u
G=$(cd "$(dirname "$0")" && pwd); B=${1:?uso: medida.sh PROGRAMA [escenas]}; shift
escenas="${*:-f9 f8 f22l f22c f21 f27}"
export W=${W:-/tmp/fv4-trabajo} QUIETO=0 ROCOLA_CN_SIN_REPASO=1; M=$W/medida; mkdir -p "$M"
# las funciones de fabrica (las de ROCOLA_OS=1) sin memoria-cuadro, y mr-cuadros, que solo va en la lista
LISTA="actualiza_sistema,archivos,bocinas_celular,buscador2,buscador_letra,sugerencias,cadena_nueva,medida_nueva,copias,calidad_spotify,caratulas-rapidas,casillas-listas,convierte,disco_dorado,ajustes_ayudas,pedidas_bar,guarda_usb,huecos_mide,letras_mp3,letra_cielo,limpieza_arranque,loop_directo,medida_rapida,medida-repaso,memoria,musica-casa,noche_23,noche-horarios,noche_video,pantalla,pared,palomito_fuera,chomps_mas1,salida_audio,salida_nueva,spotify_arranque,spotify,telefono,telefono_ideas,ventana-unica,vida,mr-cuadros"
SEM=$'9|Otra Banda/02 Tema 2.mp3\n4|Otra Banda/01 Tema 1.mp3\n2|Otra Banda/03 Tema 3.mp3\n5|Los Ejemplos - Disco Uno/01 Cancion 1.mp3\n3|Larga Duracion - Disco Largo/01 Larga.mp3'
TEMA="7:67,8:27+38,9.5:84,9.75:69,10:77,10.25:65"
# escena E: su PULSA, su clave, desde que ms se ve lo medido y sus variables
esc() {
  case $1 in
    f9)   P="6:17+114"; K=ajustes_vistazo; D=8000; V=() ;;
    f8)   P="6:17+114"; K=ajustes_buscar; D=8000; V=(ROCOLA_VENTANA_UNICA_VA=buscar:noche) ;;
    f22l) P="9.5:13"; K=pedidas_semana_marca; D=11000; V=() ;;
    f22c) P="$TEMA"; K=pedidas_semana_marca; D=11000; V=() ;;
    f21)  P="$TEMA,12:clic:1105:243"; K=pedidas_juntas; D=13000; V=() ;;
    f27)  P="7:67,8:27+38,9.5:clic:102:137"; K=pedidas_para_hora; D=11000; V=() ;;
  esac
  case $1 in f22l|f22c) export SEMANA="$SEM" PEDIDAS= ;; f21) export SEMANA="$SEM" PEDIDAS=juntas ;; f27) export SEMANA= PEDIDAS=hora ;; *) export SEMANA= PEDIDAS= ;; esac
}
cl() { [ "$1" = encendido ] && printf '%s=1\\n' "$K" || printf ''; }
for e in $escenas; do esc $e; for m in apagado encendido; do
  OS="$LISTA" NUCLEOS=0,1 bash "$G/corre.sh" "$B" c-$e-$m 1280x1024 "$P" "" 34 "$(cl $m)" ROCOLA_MR_CUADROS="$M/$e-$m.txt" "${V[@]}"
  echo "$D" > "$M/$e-$m.desde"
done; done
for e in $escenas; do esc $e
  for m in apagado encendido; do OS=1 bash "$G/corre.sh" "$B" r-$e-$m 1280x1024 "$P" "" 34 "$(cl $m)" "${V[@]}" & done; wait
  for m in apagado encendido; do grep -h "\[memoria-cuadro\] al cerrar" "$W/r-$e-$m/datos/rocola_os_bitacora.txt" | sed 's/.*al cerrar[^:]*: //' > "$M/$e-$m.mem"; done
done
for e in $escenas; do for m in apagado encendido; do
  python3 "$G/estad.py" "$(cat "$M/$e-$m.desde")" 32000 "$M/$e-$m.txt"
  sed 's/^/    memoria: /' "$M/$e-$m.mem"
done; done
