#!/usr/bin/env python3
# compara.py MEDIDA REF REF2 NUEVA SEGUNDO: los puntos distintos (y los que difieren mas de 24) de la 52 contra si misma (la base: el cielo de detras se mueve) y de la 52 contra
# la nueva, en toda la pantalla y en la mitad derecha (las tarjetas)
import sys
from PIL import Image, ImageChops
med, a, b, c, t = sys.argv[1:6]
try:
    A = Image.open(a).convert("RGB"); B = Image.open(b).convert("RGB"); C = Image.open(c).convert("RGB")
except Exception as e:
    print("   %s s: falta una captura (%s)" % (t, e)); sys.exit(0)
w, h = A.size
def cuenta(x, y, zona):
    d = list(ImageChops.difference(x.crop(zona), y.crop(zona)).get_flattened_data() if hasattr(Image.Image, "get_flattened_data") else ImageChops.difference(x.crop(zona), y.crop(zona)).getdata())
    n = 0; m = 0
    for p in d:
        mx = max(p)
        if mx: n += 1
        if mx > 24: m += 1
    return n, m
tot = (0, 0, w, h); der = (w // 2, 0, w, h)
print("   %5s s: 52 contra 52: %s toda, %s derecha;  52 contra la nueva: %s toda, %s derecha  (distintos, >24)" % (t, cuenta(A, B, tot), cuenta(A, B, der), cuenta(A, C, tot), cuenta(A, C, der)))
