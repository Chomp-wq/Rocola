#!/usr/bin/env python3
# creditos.py PRUEBA-XP.LOG: la escena copiase (P3): la otra copia de la misma grabacion no entra (los creditos no cambian) y la «(En vivo)» si
# (cobra uno). Sale con 0 si las dos cosas pasaron.
import re, sys
c = {}
for l in open(sys.argv[1], encoding='utf-8', errors='replace'):
    m = re.match(r'pon (.*) creditos (\d+)->(\d+) ', l)
    if m: c[m.group(1)] = int(m.group(2)) - int(m.group(3))
ok = c.get('Lo Mejor/07 cielito.mp3') == 0 and c.get('En Vivo/03 cielito.mp3') == 1
sys.exit(0 if ok else 1)
