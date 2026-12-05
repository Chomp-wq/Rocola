#!/usr/bin/env python3
# dia-mide.py CARPETA_FRAMES: mide las capturas de dia.sh / dia-lote.sh (1280x1024; varias por corrida: se promedian) y escribe la tabla. Luminancia relativa
# (sRGB lineal, la de la regla 3). Las corridas «sinletra» (sin la letra ni su velo) dan el fondo detras del texto (conservador); las demas, la aurora.
#   aurora   la zona de las lineas y el cuerpo, sin la estrella ni los arbolitos: x 0-.75, y .45-.62 (bajo el ultimo renglon de la letra): p50, p90, p99
#   fondo    detras de la letra: x .20-.52, y .30-.52 (a la izquierda de la luna): p95 y p99, y el contraste del blanco con el p99 (1,05/(L+0,05); regla 3: 4,5:1)
#   franja   el borde de arriba de la franja «AHORA SUENA» (y .700-.745): p90 del fondo
import sys, glob, os, re, collections
import numpy as np
from PIL import Image
d = sys.argv[1]
def lum(p):
    a = np.asarray(Image.open(p).convert('RGB'), dtype=np.float64) / 255.0
    lin = np.where(a <= 0.04045, a / 12.92, ((a + 0.055) / 1.055) ** 2.4)
    return 0.2126 * lin[..., 0] + 0.7152 * lin[..., 1] + 0.0722 * lin[..., 2]
def zona(L, x0, x1, y0, y1):
    h, w = L.shape
    return L[int(y0 * h):int(y1 * h), int(x0 * w):int(x1 * w)]
grupos = collections.OrderedDict()
for p in sorted(glob.glob(os.path.join(d, 'h*-*.png'))):
    grupos.setdefault(re.sub(r'-\d+\.png$', '', os.path.basename(p)), []).append(p)
print("%-20s %2s | aurora: %6s %6s %6s | fondo detras de la letra: %6s %6s %7s | franja" % ("corrida", "n", "p50", "p90", "p99", "p95", "p99", "cont"))
for n, ps in grupos.items():
    f = []
    for p in ps:
        L = lum(p); a = zona(L, 0, .75, .45, .62); c = zona(L, .20, .52, .30, .52); b = zona(L, 0, 1, .70, .745)
        f.append([np.percentile(a, 50), np.percentile(a, 90), np.percentile(a, 99), np.percentile(c, 95), np.percentile(c, 99), np.percentile(b, 90)])
    m = np.mean(f, axis=0)
    if n.endswith('sinletra'): print("%-20s %2d | %6s %6.3f %6.3f | %6.3f %6.3f %6.1f: | %6.3f" % (n, len(ps), "", m[1], m[2], m[3], m[4], 1.05 / (m[4] + .05), m[5]))
    else: print("%-20s %2d | %6.3f %6.3f %6.3f |" % (n, len(ps), m[0], m[1], m[2]))
