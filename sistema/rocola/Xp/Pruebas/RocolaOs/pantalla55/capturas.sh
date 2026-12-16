#!/bin/bash
# La 55, pantalla: las capturas de capturas/ (del programa de verdad, fuera de pantalla), en PNG de 256 colores.
#   DATOS0=... CATALOGO=... W=... bash capturas.sh PROGRAMA
#   1. Ctrl+F3 > Pantalla > «La cola a la vista» con las tres claves apagadas y encendidas (la tarjeta «SONÓ, LA COLA Y PORTADAS»).
#   2. F31, F32 y F33 apagadas y encendidas: las saca la bateria (prueba.sh f31 f32 f33, con CAP), que comprueba lo que se ve en ellas.
set -u
G=$(cd "$(dirname "$0")" && pwd); B=${1:?uso: capturas.sh PROGRAMA}
export W=${W:-/tmp/p55-capturas}; export SALIDA=$W/cap; T=$W/tal-cual; D=$G/capturas; mkdir -p "$SALIDA" "$T" "$D"
for r in 1280x1024 1024x768; do p=${r%%x*}
  for m in apagado encendido; do cl=''; [ $m = encendido ] && cl='acaba_de_sonar=1\nya_en_cola=1\nportada_paquete=1\n'
    ROCOLA_VENTANA_UNICA_VA='pantalla#2' bash "$G/corre.sh" "$B" ctrlf3-$p-$m $r "6:17+114" "9:ctrlf3-$p-$m" 11 "$cl" &
  done
done; wait
for f in "$SALIDA"/ctrlf3-*.png; do cp "$f" "$T/"; done
CAP=$T REF=${REF:-} bash "$G/prueba.sh" "$B" f31 f32 f33 > "$W/prueba.txt" 2>&1; tail -1 "$W/prueba.txt"
# a 256 colores (los contrastes de la bateria se miden en las de tal cual, sin reducir)
python3 - "$T" "$D" <<'E'
import sys, os
from PIL import Image
t, d = sys.argv[1], sys.argv[2]
for f in sorted(os.listdir(t)):
    if f.endswith('.png'):
        n = f[:-4]
        if n.startswith('ctrlf3-'): p = n.split('-'); n = 'Ctrl+F3-%s-%s' % (p[1], p[2])
        Image.open(os.path.join(t, f)).convert('RGB').quantize(256).save(os.path.join(d, n + '.png'), optimize=True)
        print(n)
E
