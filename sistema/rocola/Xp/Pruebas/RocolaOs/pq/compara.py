#!/usr/bin/env python3
# compara.py cmp A.png B.png: sale con 0 si son iguales byte a byte (en pixeles)
# compara.py caja A.png B.png: dice el rectangulo donde difieren y cuantos puntos
import sys
from PIL import Image, ImageChops
a = Image.open(sys.argv[2]).convert("RGB"); b = Image.open(sys.argv[3]).convert("RGB")
if a.size != b.size: print("tamanos distintos", a.size, b.size); sys.exit(1)
d = ImageChops.difference(a, b); bb = d.getbbox()
if sys.argv[1] == "cmp":
    if bb: print("distintas en", bb); sys.exit(1)
    sys.exit(0)
if bb is None: print("iguales"); sys.exit(0)
n = sum(1 for p in d.getdata() if p != (0, 0, 0))
print("distintas en", bb, "puntos", n); sys.exit(0)
