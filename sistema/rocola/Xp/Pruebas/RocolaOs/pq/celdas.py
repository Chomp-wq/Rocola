#!/usr/bin/env python3
# celdas.py XP.tsv NUEVA.tsv: las casillas horneadas (carpeta, marca, suma, medida). Con PQ (NUEVA) ninguna lleva la marca y la de cada disco es la misma que la que
# la base (XP) horneo para ese disco SIN la marca. Sale con 0 si es asi (y si hay al menos un disco que comparar).
import sys, collections
def lee(p):
    r = []
    for l in open(p, encoding="utf-8"):
        c = l.rstrip("\n").split("\t")
        if len(c) == 4:
            k = c[0].find("/musica/")   # la carpeta de datos cambia de una corrida a otra: se compara desde «musica/»
            if k >= 0: c[0] = c[0][k:]
            r.append(c)
    return r
if sys.argv[1] == "cuenta":   # cuantas veces se horneo el disco que la base horneo con marca: (base, PQ)
    xp, nu = lee(sys.argv[2]), lee(sys.argv[3])
    f = [c[0] for c in xp if c[1] == "1"]
    if not f: print("la base no horneo ningun disco con marca"); sys.exit(1)
    f = f[0]; a = sum(1 for c in xp if c[0] == f); b = sum(1 for c in nu if c[0] == f)
    print("base %d, PQ %d" % (a, b) if len(sys.argv) < 5 else "")
    sys.exit(0 if len(sys.argv) < 5 or (a == 2 and b == 1) else 1)
xp, nu = lee(sys.argv[1]), lee(sys.argv[2])
sin = collections.defaultdict(set)
for f, q, h, m in xp:
    if q == "0": sin[f].add((h, m))
bien = 0; mal = 0
for f, q, h, m in nu:
    if q != "0": print("con marca", f); mal += 1; continue
    if f not in sin: continue          # un disco que la base solo horneo con marca (o no horneo): se mira por el que si
    if (h, m) in sin[f]: bien += 1
    else: print("distinta", f, h, m, sin[f]); mal += 1
con = [f for f, q, h, m in xp if q == "1"]
for f in set(con):
    if f not in {n[0] for n in nu}: print("el disco con algo en la cola no se horneo con PQ:", f); mal += 1
print("casillas iguales:", bien, "distintas:", mal, "discos con marca en la base:", len(set(con)))
sys.exit(0 if mal == 0 and bien > 0 and con else 1)
