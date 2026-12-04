#!/usr/bin/env python3
# mide.py zona REF.png MIO.png          : la luz del cielo (franja alta y franja de la raya) de dos capturas; MIO debe ser mas tenue que REF
# mide.py calma REFC.png MIOC.png REFR.png MIOR.png : REFC/MIOC calmados, REFR/MIOR en reposo; en reposo iguales (luz a +-3 %), y MIO calmado mas tenue que su reposo
# mide.py igual REF.png MIO.png         : luz y diferencia media de las dos capturas (debe ser casi igual: el cielo se mueve)
# La luz es la luminancia media (0 a 1) de cada zona. Sale con 0 si cumple.
import sys
import numpy as np
from PIL import Image

def cargar(ruta):
    return np.asarray(Image.open(ruta).convert('RGB'), dtype=np.float64) / 255.0

def lum(im):
    return 0.2126 * im[..., 0] + 0.7152 * im[..., 1] + 0.0722 * im[..., 2]

# las zonas: (nombre, y0, y1) como fraccion del alto; todo el ancho
ZONAS = [('alta', 0.00, 0.40), ('media', 0.40, 0.70), ('raya', 0.70, 0.88)]

def zonas(ruta):
    L = lum(cargar(ruta)); h = L.shape[0]
    return {n: float(L[int(a * h):int(b * h)].mean()) for (n, a, b) in ZONAS}

def fmt(z):
    return ' '.join(f"{n}={v:.3f}" for n, v in z.items())

orden = sys.argv[1]
if orden == 'zona':
    r, m = zonas(sys.argv[2]), zonas(sys.argv[3])
    ok = all(m[n] <= r[n] + 1e-6 for n in r) and any(m[n] < r[n] * 0.985 for n in r)
    print(f"antes {fmt(r)} | ahora {fmt(m)}")
    sys.exit(0 if ok else 1)
if orden == 'calma':
    rc, mc, rr, mr = (zonas(x) for x in sys.argv[2:6])
    igual = all(abs(mr[n] - rr[n]) <= 0.03 * max(rr[n], 0.02) + 0.003 for n in rr)
    mas_tenue = any(mc[n] < mr[n] * 0.985 for n in mc) and all(mc[n] <= mr[n] + 0.004 for n in mc)
    ref_igual = all(abs(rc[n] - rr[n]) <= 0.03 * max(rr[n], 0.02) + 0.003 for n in rr)   # (el programa de antes no cambia con la calma de Rocola OS en esta escena? solo informa)
    print(f"antes: calmado {fmt(rc)} reposo {fmt(rr)} | ahora: calmado {fmt(mc)} reposo {fmt(mr)} | reposo igual: {igual}; calmado mas tenue: {mas_tenue}")
    sys.exit(0 if igual and mas_tenue else 1)
if orden == 'igual':
    a, b = cargar(sys.argv[2]), cargar(sys.argv[3])
    za, zb = zonas(sys.argv[2]), zonas(sys.argv[3])
    dif = float(np.abs(a - b).mean())
    ok = all(abs(za[n] - zb[n]) <= 0.03 * max(za[n], 0.02) + 0.003 for n in za)
    print(f"antes {fmt(za)} | ahora {fmt(zb)} | diferencia media por punto {dif:.4f}")
    sys.exit(0 if ok else 1)
sys.exit(2)
