#!/bin/bash
# NOSTALGIA (la 55): las capturas de capturas/ (LEEME.md): cada cosa encendida y apagada, a 1280x1024 y 1024x768.
#   DATOS0=<datos.sh> W=... SALIDA=... bash capturas.sh PROGRAMA      (CUANTIZA=1 las deja en 256 colores, como van en el repo)
#   Hoy fingido: 15-12-2026 (ROCOLA_CIELO_FECHA): «Disco Uno» (15-12-1986) cumple 40 años.
set -u
G=$(cd "$(dirname "$0")" && pwd); B=${1:?uso: capturas.sh PROGRAMA}
export W=${W:-/tmp/nostalgia-capturas} SALIDA=${SALIDA:-/tmp/nostalgia-capturas/capturas}
SEM=$'9|Otra Banda/01 Tema 1.mp3\n5|Otra Banda/03 Tema 3.mp3\n3|Los Ejemplos - Disco Uno/02 Cancion 2.mp3'
C="bash $G/../fv4/corre.sh"; F="ROCOLA_CIELO_FECHA=2026-12-15 21:00"
uno() { # PANTALLA PREFIJO
  r=$1; p=$2
  if [ "$r" = 1280x1024 ]; then CH="270:137"; else CH="216:110"; fi   # el atajo «Éxitos de los 80»
  for m in apagado encendido; do
    e() { [ $m = encendido ] && printf '%s' "$1" || printf ''; }
    $C "$B" $p-f28-$m $r "" "57:$p-f28-atraccion-a-$m,62:$p-f28-atraccion-b-$m" 66 "$(e 'nostalgia_dia_como_hoy=1\n')" "$F" > /dev/null &
    SEMANA="$SEM" $C "$B" $p-f29-$m $r "7:67,8:27+38,9.5:clic:$CH" "9.2:$p-f29-atajos-$m,11.5:$p-f29-exitos-80-$m" 13 "$(e 'nostalgia_decadas=1\n')" "$F" > /dev/null &
    $C "$B" $p-f30-$m $r "" "10:$p-f30-ficha-$m" 12 "$(e 'nostalgia_ficha_anio=1\n')" "$F" > /dev/null &
    wait
  done
  # con «Lo más pedido hoy» (se pide una canción y se vuelve al buscador): los atajos de década junto a él
  $C "$B" $p-f29-hoy $r "7:67,8:13,9.5:13,11:27,13:27+38" "15:$p-f29-con-lo-mas-pedido-hoy-encendido" 17 'nostalgia_decadas=1\n' "$F" > /dev/null
}
uno 1280x1024 1280
uno 1024x768 1024
if [ "${CUANTIZA:-0}" = 1 ]; then
  python3 -W ignore -c "import sys,glob;from PIL import Image
for f in glob.glob(sys.argv[1]+'/*.png'): Image.open(f).convert('RGB').quantize(256).save(f, optimize=True)" "$SALIDA"
fi
ls "$SALIDA" | wc -l
