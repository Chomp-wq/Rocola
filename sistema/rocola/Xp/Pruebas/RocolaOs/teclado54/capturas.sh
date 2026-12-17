#!/bin/bash
# Capturas del buscador (la 57, arreglo de emergencia del teclado): la 54, la 57 sin el arreglo y la 57 con el arreglo, SIN la clave
# teclado_facil en rocola_os.txt (como en el bar: vale la de fabrica). Usa datos() y abre() de fv3/lib.sh.
#   W=TRABAJO DATOS0=CARPETA_DE_dueno55/datos.sh bash capturas.sh BIN54 BIN_SIN BIN_CON
# Salen en $W: cap-MEDIDA-{v54,antes,nuevo}-{1,2}-{vacio,una,los}.png (el buscador vacio, con «l» y con «los»).
# Se comparan con fv3/mide.py: «quieta» en la zona del teclado (0 0.15 0.5 0.5) y de las sugerencias (0 0.5 0.5 0.9).
# (Con «l», a los 0,2 s las sugerencias a veces ya salieron y a veces no, en cualquiera de los tres: es de tiempos.)
G=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
. "$G/../fv3/lib.sh"
declare -A PROG=([v54]="${1:?BIN54}" [antes]="${2:?BIN_SIN}" [nuevo]="${3:?BIN_CON}")
mkdir -p "$W"
for med in ${MEDS:-1280x1024 1024x768}; do
  for q in v54 antes nuevo; do
    for k in 1 2; do
      n="cap-$med-$q-$k"
      d=$(datos "$n") || exit 1
      sed -i '/^teclado_facil=/d' "$d/rocola_os.txt"     # de fabrica, como en el bar
      # moneda a los 7 s; el buscador (ROJO + ARRIBA) a los 8; «l» a los 10, «lo» a 10,3, «los» a 10,6
      abre "$n" "$d" "${PROG[$q]}" "7:67,8:27+38,10:76,10.3:79,10.6:83" 16 $med "9.5:$W/$n-vacio.png,10.2:$W/$n-una.png,13:$W/$n-los.png" ""
      for f in vacio una los; do [ -s "$W/$n-$f.png" ] || echo "FALTA $n-$f.png"; done
    done
  done
done
