#!/usr/bin/env python3
# registro.py ARCHIVO "COLUMNA DESDE HASTA MIN MAX"...: lee el registro de la calma (ROCOLA_CIELO_CALMA + ROCOLA_CIELO_CALMA_XP=1, una linea cada
# 0,1 s: «segundos calma [elige] dim=D dimxp=X») y comprueba que, entre DESDE y HASTA segundos, la columna (calma, dim o dimxp) este siempre entre MIN y MAX.
# Sale con 0 si todo esta bien y dice en una linea lo que vio (el menor y el mayor de cada rango).
import sys

def lee(ruta):
    filas = []
    for l in open(ruta):
        p = l.split()
        if len(p) < 2:
            continue
        d = {'t': float(p[0]), 'calma': float(p[1])}
        for x in p[2:]:
            if '=' in x:
                k, v = x.split('=')
                d[k] = float(v)
        filas.append(d)
    return filas

filas = lee(sys.argv[1])
ok = bool(filas)
partes = []
for r in sys.argv[2:]:
    col, desde, hasta, lo, hi = r.split()
    desde, hasta, lo, hi = float(desde), float(hasta), float(lo), float(hi)
    v = [f[col] for f in filas if desde <= f['t'] <= hasta and col in f]
    if not v:
        ok = False
        partes.append(f"{col} {desde:g}-{hasta:g} s: sin datos")
        continue
    bien = min(v) >= lo and max(v) <= hi
    ok = ok and bien
    partes.append(f"{col} {desde:g}-{hasta:g} s: {min(v):.3f}..{max(v):.3f}" + ("" if bien else f" (debia estar en {lo:g}..{hi:g})"))
print("; ".join(partes) if filas else "registro vacio")
sys.exit(0 if ok else 1)
