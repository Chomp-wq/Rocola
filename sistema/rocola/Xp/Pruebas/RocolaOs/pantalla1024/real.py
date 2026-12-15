#!/usr/bin/env python3
# real.py CARPETA_A CARPETA_C: la suma, en las capturas de cada carpeta (pared-con-cola, buscador, ayuda) y en las zonas que tocan los arreglos de 1024x768 (los botones de
# arriba, las tarjetas del buscador, el globo de la ayuda, la franja de abajo), de los pixeles BLANCOS (letras y rayas claras: minimo de R, G y B sobre 215) que estan en una captura
# y no en la otra. El cielo de XP y el cubo de la portada se mueven de una corrida a otra (la pantalla entera no se puede comparar byte a byte), pero el texto no depende de ellos.
# Dos corridas del mismo programa dan menos de 100; los arreglos de 1024x768 dan miles.
import sys, numpy as np
from PIL import Image
def blanco(p): return np.array(Image.open(p).convert('RGB')).astype(int).min(axis=2) > 215
ROIS = {'pared-con-cola': [(0, 0, .40, .07), (.28, .85, .65, 1.0)], 'buscador': [(0, .0, 1, .12), (.5, .19, 1, .82), (0, .82, .65, 1.0)], 'ayuda': [(.44, .1, 1, .8), (0, 0, .40, .07)]}
tot = 0
for f, zonas in ROIS.items():
    a, c = blanco('%s/%s.png' % (sys.argv[1], f)), blanco('%s/%s.png' % (sys.argv[2], f))
    h, w = a.shape
    for (x0, y0, x1, y1) in zonas:
        s = (slice(int(y0 * h), int(y1 * h)), slice(int(x0 * w), int(x1 * w)))
        tot += int((a[s] ^ c[s]).sum())
print(tot)
