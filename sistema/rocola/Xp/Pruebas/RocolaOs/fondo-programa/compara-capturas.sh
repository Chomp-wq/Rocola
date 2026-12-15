#!/bin/bash
# fondo-programa: capturas de la base y de la rama a la vez (las mismas teclas, el mismo segundo) y cuantos pixeles cambian, junto con lo que
# cambia la base contra si misma (el cielo se mueve: ese es el ruido). Usa el corre.sh de fv4.
#   DATOS0=<datos de partida> bash compara-capturas.sh <carpeta de la base con rocola-xp.dll> <carpeta de la rama>
set -u
G=$(cd "$(dirname "$0")" && pwd); BB=${1:?base}; RB=${2:?rama}
export W=${W:-/tmp/fondo-programa-capturas} SALIDA=${SALIDA:-/tmp/fondo-programa-capturas/caps}; rm -rf "$W"
C="bash $G/../fv4/corre.sh"
TEMA="7:67,8:27+38,9.5:84,9.75:69,10:77,10.25:65"
for r in 1024x768 1280x1024; do
  for q in base:$BB rama:$RB base2:$BB; do n=${q%%:*}; p=${q#*:}
    $C "$p" $n-a-$r $r "" "5:$n-arranque-$r" 7 "" >/dev/null &
    $C "$p" $n-b-$r $r "$TEMA" "11.5:$n-buscador-$r" 13 "" >/dev/null &
    $C "$p" $n-c-$r $r "7:67,8:67,9:13" "8.5:$n-monedas-$r,12:$n-suena-$r" 14 "" >/dev/null &
    wait
  done
done
python3 -W ignore - "$SALIDA" <<'PY'
import sys, glob, os
from PIL import Image, ImageChops
def n(f, g):
    d = ImageChops.difference(Image.open(f).convert('RGB'), Image.open(g).convert('RGB'))
    return sum(1 for p in d.getdata() if p != (0, 0, 0))
os.chdir(sys.argv[1])
for f in sorted(glob.glob('base-*.png')):
    print(f[5:], 'base contra base:', n(f, f.replace('base-', 'base2-')), 'base contra rama:', n(f, f.replace('base-', 'rama-')))
PY
