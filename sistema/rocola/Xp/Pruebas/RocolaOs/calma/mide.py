#!/usr/bin/env python3
# mide.py zona REF.png MIO.png          : la luz del cielo (franja alta y franja de la raya) de dos capturas; MIO debe ser mas tenue que REF
# mide.py calma REFC.png MIOC.png REFR.png MIOR.png : REFC/MIOC calmados, REFR/MIOR en reposo; en reposo iguales (luz a +-3 %), y MIO calmado mas tenue que su reposo
# mide.py sangre REF.png MIO.png       : cuanto rojo lleva el cielo (G/R y B/R medios de la franja alta); MIO debe llevar menos rojo que REF
# mide.py aurora REF.png MIO.png       : la luz de las lineas de la aurora (percentil 99 de la luminancia de la franja de 0,58 a 0,84 del alto y de la mitad derecha); MIO debe bajar al menos 25 %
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
    ok = all(m[n] <= r[n] * 1.05 + 0.003 for n in r) and any(m[n] < r[n] * 0.985 for n in r)   # (la aurora respira: +-5 % de ruido entre corridas)
    print(f"antes {fmt(r)} | ahora {fmt(m)}")
    sys.exit(0 if ok else 1)
if orden == 'calma':
    rc, mc, rr, mr = (zonas(x) for x in sys.argv[2:6])
    igual = all(abs(mr[n] - rr[n]) <= 0.03 * max(rr[n], 0.02) + 0.003 for n in rr)
    mas_tenue = any(mc[n] < mr[n] * 0.985 for n in mc) and all(mc[n] <= mr[n] + 0.004 for n in mc)
    ref_igual = all(abs(rc[n] - rr[n]) <= 0.03 * max(rr[n], 0.02) + 0.003 for n in rr)   # (el programa de antes no cambia con la calma de Rocola OS en esta escena? solo informa)
    print(f"antes: calmado {fmt(rc)} reposo {fmt(rr)} | ahora: calmado {fmt(mc)} reposo {fmt(mr)} | reposo igual: {igual}; calmado mas tenue: {mas_tenue}")
    sys.exit(0 if igual and mas_tenue else 1)
if orden == 'sangre':
    def rojo(ruta):
        a = cargar(ruta); h = a.shape[0]
        z = a[int(0.12 * h):int(0.62 * h)].reshape(-1, 3).mean(0)
        return z, z[1] / z[0], z[2] / z[0]
    zr, gr, br = rojo(sys.argv[2]); zm, gm, bm = rojo(sys.argv[3])
    print(f"antes R,G,B = {zr.round(3).tolist()} G/R={gr:.3f} B/R={br:.3f} | ahora R,G,B = {zm.round(3).tolist()} G/R={gm:.3f} B/R={bm:.3f}")
    sys.exit(0 if gm > gr * 1.01 and bm > br * 1.01 else 1)
if orden == 'aurora':
    def p99(ruta):
        L = lum(cargar(ruta)); h = L.shape[0]
        w = L.shape[1]; z = L[int(0.58 * h):int(0.84 * h), int(0.50 * w):]
        return float(np.percentile(z, 99)), float(np.percentile(z, 99.9)), float(z.mean())
    r, m = p99(sys.argv[2]), p99(sys.argv[3])
    print(f"antes p99={r[0]:.3f} p99.9={r[1]:.3f} media={r[2]:.3f} | ahora p99={m[0]:.3f} p99.9={m[1]:.3f} media={m[2]:.3f} | p99 baja {100 * (1 - m[0] / r[0]):.0f} %")
    sys.exit(0 if m[0] <= r[0] * 0.75 else 1)
if orden == 'igual':
    a, b = cargar(sys.argv[2]), cargar(sys.argv[3])
    za, zb = zonas(sys.argv[2]), zonas(sys.argv[3])
    dif = float(np.abs(a - b).mean())
    ok = all(abs(za[n] - zb[n]) <= 0.03 * max(za[n], 0.02) + 0.003 for n in za)
    print(f"antes {fmt(za)} | ahora {fmt(zb)} | diferencia media por punto {dif:.4f}")
    sys.exit(0 if ok else 1)
sys.exit(2)
