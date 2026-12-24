#!/usr/bin/env python3
# niveles.py TABLA [MAXIMO]: los LUFS de cada cancion de una rocola_medida_nueva.txt. Con MAXIMO, sale con 0 solo si estan las seis de la prueba
# convierte y entre la mas alta y la mas baja hay MAXIMO LU o menos (todas son el mismo tono, a la misma altura).
import sys
v = {}
for l in open(sys.argv[1], encoding="utf-8"):
    c = l.rstrip("\n").split("\t")
    if len(c) > 9 and c[0] in ("A", "B"): v[c[1].split("/")[-1]] = float(c[8])
if len(sys.argv) < 3:
    print("  ".join("%s %.2f LUFS" % x for x in sorted(v.items())))
else:
    sys.exit(0 if len(v) == 6 and max(v.values()) - min(v.values()) <= float(sys.argv[2]) else 1)
