#!/usr/bin/env python3
# mide.py ruido BASE1.png BASE2.png NUEVO.png   : el cielo de XP se mueve (nunca dos corridas dan los mismos puntos): NUEVO frente a BASE1 no debe diferir mas
#                                                 que BASE2 frente a BASE1 (la diferencia media de puntos, con un 25 % y 0,3 de margen)
# mide.py region REF.png MIO.png x0 y0 x1 y1 MIN: la diferencia media de puntos (0 a 255) de esa zona (fracciones del ancho y del alto) debe ser >= MIN
# mide.py quieta REF.png MIO.png x0 y0 x1 y1 MAX: ... debe ser <= MAX (ahi no hay nada nuevo: solo el cielo que se mueve)
import sys
import numpy as np
from PIL import Image
def carga(r): return np.asarray(Image.open(r).convert('RGB'), dtype=np.float64)
def dif(a, b, z=(0, 0, 1, 1)):
    h, w = a.shape[:2]; x0, y0, x1, y1 = int(z[0]*w), int(z[1]*h), int(z[2]*w), int(z[3]*h)
    return float(np.abs(a[y0:y1, x0:x1] - b[y0:y1, x0:x1]).mean())
o = sys.argv[1]
if o == 'ruido':
    b1, b2, n = (carga(x) for x in sys.argv[2:5])
    r, m = dif(b1, b2), dif(b1, n)
    print("ruido base-base %.2f; nuevo-base %.2f" % (r, m))
    sys.exit(0 if m <= r * 1.25 + 0.3 else 1)
a, b = carga(sys.argv[2]), carga(sys.argv[3]); z = tuple(float(x) for x in sys.argv[4:8]); lim = float(sys.argv[8])
d = dif(a, b, z); print("zona %s: diferencia %.2f (limite %s %.2f)" % (z, d, '>=' if o == 'region' else '<=', lim))
sys.exit(0 if (d >= lim if o == 'region' else d <= lim) else 1)
