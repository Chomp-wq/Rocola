#!/usr/bin/env python3
# compara.py W: por cada foto, cuantos puntos cambian (mas de 40 de 255 en algun color) contra las dos corridas del programa de antes.
# El cielo y la portada giran, asi que «igual» es: no cambiar mas de lo que cambia el programa de antes contra si mismo (y un margen).
import sys, os, numpy as np
from PIL import Image
W = sys.argv[1]; bien = mal = 0
def lee(p): return np.array(Image.open(p).convert('RGB')).astype(np.int16)
def si(que, ok):
    global bien, mal
    print(('BIEN  ' if ok else 'MAL   ') + que); bien += ok; mal += not ok
ESPERADAS = int(os.environ.get('ESPERADAS', '10'))
for res in (sys.argv[2:] or ('1280x1024', '1024x768')):
    fotos = sorted(f for f in os.listdir(f'{W}/antes-{res}') if f.endswith('.png'))
    si(f'{res}: estan las {ESPERADAS} fotos del programa de antes ({len(fotos)})', len(fotos) == ESPERADAS)
    for f in fotos:
        try: a, b, c, u = (lee(f'{W}/{d}-{res}/{f}') for d in ('antes', 'antes2', 'cero', 'uno'))
        except FileNotFoundError as e: si(f'{res} {f}: falta {e.filename}', False); continue
        def n(x, y): return int((np.abs(x - y).max(axis=2) > 40).sum())
        ruido = n(a, b); n0 = min(n(a, c), n(b, c)); n1 = min(n(a, u), n(b, u))
        si(f'{res} {f}: claves en 0 = como antes ({n0} puntos distintos; antes contra antes {ruido}; de fabrica {n1})', n0 <= 2 * ruido + 3000)
        si(f'{res} {f}: de fabrica si cambia', n1 > n0 + 3000)
print(f'BIEN {bien}  MAL {mal}'); sys.exit(1 if mal else 0)
