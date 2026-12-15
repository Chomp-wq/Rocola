#!/bin/bash
# FV4: las capturas de capturas/ (LEEME.md): cada cosa encendida y apagada, a 1280x1024 y 1024x768.
#   DATOS0=... W=... SALIDA=... bash capturas.sh PROGRAMA
#   Corre tres rocolas a la vez. Las capturas salen en PNG de color completo; las del repo van reducidas a 256 colores
#   (CUANTIZA=1 las reduce aqui mismo con Pillow). Los contrastes se miden en las de color completo (contraste.py).
set -u
G=$(cd "$(dirname "$0")" && pwd); B=${1:?uso: capturas.sh PROGRAMA}
export W=${W:-/tmp/fv4-trabajo} SALIDA=${SALIDA:-/tmp/fv4-trabajo/capturas}
SEM=$'9|Otra Banda/02 Tema 2.mp3\n4|Otra Banda/01 Tema 1.mp3\n2|Otra Banda/03 Tema 3.mp3\n5|Los Ejemplos - Disco Uno/01 Cancion 1.mp3\n3|Larga Duracion - Disco Largo/01 Larga.mp3'
# moneda (C=67), regresar+arriba abre el buscador, y «tema»
TEMA="7:67,8:27+38,9.5:84,9.75:69,10:77,10.25:65"
C="bash $G/corre.sh"
uno() { # PANTALLA PREFIJO
  r=$1; p=$2
  # T1: la tarjeta de «01 Tema 1» en el buscador; CH: el atajo «Para esta hora»
  if [ "$r" = 1280x1024 ]; then T1="1105:243"; CH="102:137"; else T1="880:195"; CH="82:109"; fi
  for m in apagado encendido; do
    e() { [ $m = encendido ] && printf '%s' "$1" || printf ''; }
    $C "$B" $p-f9-$m $r "6:17+114" "9:$p-f9f8-ctrlf3-$m" 11 "$(e 'ajustes_vistazo=1\n')" &
    [ $m = encendido ] && ROCOLA_VENTANA_UNICA_VA=buscar:noche $C "$B" $p-f8 $r "6:17+114,10:13" "9:$p-f8-busca-noche-encendido,12:$p-f8-elegido-encendido" 14 'ajustes_buscar=1\n' &
    SEMANA="$SEM" $C "$B" $p-f22l-$m $r "8:27+39,9.5:13" "12:$p-f22-lista-disco-$m" 14 "$(e 'pedidas_semana_marca=1\n')" &
    wait
    SEMANA="$SEM" $C "$B" $p-f22g-$m $r "9.5:13" "12:$p-f22-lista-disco-larga-$m" 14 "$(e 'pedidas_semana_marca=1\n')" &
    SEMANA="$SEM" $C "$B" $p-f22c-$m $r "$TEMA" "11.5:$p-f22-tarjetas-buscador-$m" 13 "$(e 'pedidas_semana_marca=1\n')" &
    SEMANA="$SEM" PEDIDAS=juntas $C "$B" $p-f21-$m $r "$TEMA,12:clic:$T1" "14:$p-f21-al-pedir-$m" 16 "$(e 'pedidas_juntas=1\n')" &
    wait
    PEDIDAS=hora $C "$B" $p-f27-$m $r "7:67,8:27+38,9.5:clic:$CH" "9:$p-f27-atajos-$m,11.5:$p-f27-para-esta-hora-$m" 13 "$(e 'pedidas_para_hora=1\n')"
  done
}
uno 1280x1024 1280
uno 1024x768 1024
if [ "${CUANTIZA:-0}" = 1 ]; then
  python3 -W ignore -c "import sys,glob;from PIL import Image
for f in glob.glob(sys.argv[1]+'/*.png'): Image.open(f).convert('RGB').quantize(256).save(f, optimize=True)" "$SALIDA"
fi
ls "$SALIDA" | wc -l
