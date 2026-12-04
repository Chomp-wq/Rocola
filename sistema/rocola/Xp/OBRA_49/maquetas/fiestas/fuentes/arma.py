# Arma las imagenes «Propuesta» de la maqueta de las fiestas. Uso: python3 arma.py [nombres...]
import math, random, sys, os
import numpy as np
from PIL import Image
from deco import *

CAP = '/root/rocola-trabajo/obra49-MF/capturas'
OUT = '/root/rocola-trabajo/obra49-MF/salida'
os.makedirs(OUT, exist_ok=True)
W, H = 1024, 768

VISTA = ['escaparate']
def cargaBase(vista):
    VISTA[0] = vista   # el cielo de XP sin fiesta, en la misma escena
    return Image.open(f'{CAP}/{vista}-sinfiesta.png').convert('RGB')

def zonas(c, vista):
    if vista == 'escaparate':
        c.zonas = [(361, 200, 664, 507), (250, 515, 780, 600), (0, 0, 0, 0)]
    elif vista == 'reposo':
        c.zonas = [(175, 65, 1015, 410), (0, 530, 1024, 768)]
    else:
        c.zonas = [(0, 0, 1024, 100), (0, 540, 1024, 768), (20, 90, 180, 280)]

# ------------------------------------------------------------------ la aurora con los colores de la fecha
def aurora(img, cols, y0=440, y1=674, fuerza=1.0, excluye=((361, 200, 664, 507),), texto=(360, 560, 662, 596)):
    if VISTA[0] != 'escaparate': excluye, texto, y0 = (), None, 420
    a = np.asarray(img).astype(np.float32) / 255.0
    z = a[y0:y1]
    mx = z.max(axis=2); mn = z.min(axis=2)
    s = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-4), 0)
    w = np.clip((mx - 0.55) / 0.25, 0, 1) * np.clip(s / 0.28, 0, 1) * fuerza
    w *= np.clip((np.arange(y0, y1)[:, None] - y0) / 22.0, 0, 1)
    for (x0, yy0, x1, yy1) in excluye:
        a0, a1 = max(yy0, y0) - y0, min(yy1, y1) - y0
        if a1 > a0: w[a0:a1, x0:x1] = 0
    if texto:
        x0, yy0, x1, yy1 = texto
        sub = w[yy0 - y0:yy1 - y0, x0:x1]; m2 = mx[yy0 - y0:yy1 - y0, x0:x1]; s2 = s[yy0 - y0:yy1 - y0, x0:x1]
        sub[(m2 > 0.72) & (s2 > 0.4)] = 0
    n = len(cols); h, wd = z.shape[:2]
    xs = np.linspace(0, 1, wd)
    tn = np.zeros((wd, 3), np.float32)
    for i, x in enumerate(xs):
        p = x * n; k = min(int(p), n - 1); f = p - k
        t = np.array(cols[k], np.float32)
        if f > 0.78 and k + 1 < n: t = t + (np.array(cols[k + 1], np.float32) - t) * ((f - 0.78) / 0.44)
        elif f < 0.22 and k > 0: t = t + (np.array(cols[k - 1], np.float32) - t) * ((0.22 - f) / 0.44)
        tn[i] = t / max(t.max(), 1)
    tgt = tn[None, :, :] * mx[:, :, None]
    out = z * (1 - w[:, :, None]) + tgt * w[:, :, None]
    a[y0:y1] = out
    return Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8))

# ------------------------------------------------------------------ guirnaldas
def cuerdas(c, sag=46, y0=-2, pitch=47, wk=1.0, dibuja=None, rope=(232, 216, 184), pk=1.0, grosor=1.5):
    """dos guirnaldas que cuelgan en curva, como las del programa; dibuja(c, x, y, i) pinta lo que cuelga de cada punto"""
    for g in range(2):
        xs = -10 if g == 0 else W * 0.5; span = W * 0.5 + 10
        n = max(4, int(span / pitch)); xa, ya = xs, y0
        for i in range(n + 1):
            u = (i + 0.5) / n if i < n else 1.0
            x = xs + span * u; ys = y0 + sag * 4 * u * (1 - u)
            if grosor: c.line([(xa, ya), (x, ys)], rope, grosor, 190)
            xa, ya = x, ys
            if i == n: break
            if dibuja: dibuja(c, x, ys, g * 40 + i)
def curva(sag=46, y0=-2):
    pts = []
    for g in range(2):
        xs = -10 if g == 0 else W * 0.5; span = W * 0.5 + 10
        for k in range(0, 81):
            u = k / 80.0; pts.append((g, xs + span * u, y0 + sag * 4 * u * (1 - u)))
    return pts

def guirnalda_pino(c, luces=1.0, seed=3, colgantes=True, sag=40, y0=10):
    r = random.Random(seed)
    verdes = [(14, 78, 40), (22, 108, 54), (34, 134, 68), (52, 158, 84)]
    pts = curva(sag, y0)
    # el cuerpo: una cinta gruesa verde oscura y despues las agujas
    for g in range(2):
        seg = [(x, y) for gg, x, y in pts if gg == g]
        c.line(seg, verdes[0], 15, 255)
    for g, x, y in pts:
        for _ in range(7):
            t = r.uniform(0, 2 * math.pi); l = r.uniform(7, 15); dy = r.uniform(-6, 7)
            c.line([(x, y + dy), (x + l * math.cos(t), y + dy + l * math.sin(t) * 0.8)], verdes[r.randrange(1, 4)], 2.2, 255)
    # esferas rojas y doradas, pegadas a la guirnalda
    cols = [(214, 40, 52), (255, 200, 70), (230, 230, 240), (214, 40, 52), (255, 200, 70)]
    marks = [(g, x, y) for k, (g, x, y) in enumerate(pts) if k % 9 == 4]
    for i, (g, x, y) in enumerate(marks):
        col = cols[i % len(cols)]; rr = 6.5 if i % 3 else 8.5
        c.circ(x, y + 3, rr, osc(col, 0.72)); c.circ(x - 0.5, y + 2.5, rr * 0.88, col); c.circ(x - rr * 0.3, y + 3 - rr * 0.32, rr * 0.26, clara(col, 0.75), 200)
    # foquitos calidos
    paso = max(1, int(round(5 / luces)))
    cc = [(255, 208, 120), (255, 240, 200), (255, 180, 80)]
    for k, (g, x, y) in enumerate(pts):
        if k % paso == 0 and k % 9 != 4:
            col = cc[(k // paso) % 3]; c.circ(x + 1, y + 8, 2.6, col); c.luz(x + 1, y + 8, 12, col, 0.45 * luces ** 0.5)
    # moños rojos: en los extremos y en el medio de cada una
    for g in range(2):
        for u in (0.0, 0.5, 1.0):
            k = int(u * 80); gg, x, y = [p for p in pts if p[0] == g][k]; mono(c, x, y + 4, 9)
    if colgantes:
        cols2 = [(214, 40, 52), (255, 200, 70), (24, 130, 70), (255, 255, 255)]
        for i, (g, x, y) in enumerate([p for k, p in enumerate(pts) if k % 11 == 7]):
            largo = 26 + (i * 37 % 40)
            cl = cols2[i % 4]; c.line([(x, y + 6), (x, y + 6 + largo)], (230, 220, 190), 1.0, 200)
            if i % 3 == 0: estrella(c, x, y + 6 + largo + 8, 9, (255, 208, 80)); c.luz(x, y + largo + 14, 18, (255, 200, 80), 0.5)
            elif i % 3 == 1: esfera(c, x, y + 6 + largo + 9, 9, cl)
            else: copo(c, x, y + 6 + largo + 9, 10)

def flotan(c, fn, n, seed, tam=(10, 20), col=None, evita=True, rot=True, a=1.0, **kw):
    r = random.Random(seed); k = 0
    tries = 0
    while k < n and tries < n * 30:
        tries += 1
        x, y = r.uniform(10, W - 10), r.uniform(10, c.hz - 40)
        if not c.libre(x, y, 14): continue
        s = r.uniform(*tam); k += 1
        cc = col(k) if callable(col) else col
        args = {}
        fn(c, x, y, s, cc, **kw) if cc is not None else fn(c, x, y, s, **kw)

def foquitos_fila(c, cols, y=None, glowk=0.6, paso=18, sag=6, cable=(40, 60, 40)):
    y = y or c.hz - 12
    pts = []
    for x in range(-5, W + 20, paso):
        yy = y + sag * abs(math.sin(x / paso * 0.5)); pts.append((x, yy))
    c.line(pts, cable, 1.2, 230)
    for i, (x, yy) in enumerate(pts):
        foquito(c, x, yy + 5, 3.4, cols[i % len(cols)], 255, glowk)

def fila(c, fn, paso=53, yb=None, **kw):
    yb = yb or c.hz - 1
    n = int(W / paso) + 2
    for i in range(n):
        x = (i + 0.5) * paso + (((i * 2654435761) % 1000) / 1000.0 - 0.5) * 6
        fn(c, x, yb, i)

def brillo_horizonte(c, cols, a=0.5):
    for i in range(0, 20, 1):
        c.luz(i * 53 + 20, c.hz - 5, 40, cols[i % len(cols)], a * 0.8)

def resalta(c, ancho=140, col=(255, 255, 255)): pass

def guarda(im, nombre, q=85):
    im.save(f'{OUT}/{nombre}.jpg', quality=q); return f'{nombre}.jpg'

# ====================================================================== LAS FIESTAS
ROJO = (224, 60, 60); VERDE = (34, 160, 90); ORO = (255, 200, 60); BLANCO = (244, 244, 244); AZUL = (60, 120, 255)

def navidad(vista, variante='A'):
    base = cargaBase(vista)
    if vista != 'reposo': base = aurora(base, [(224, 60, 60), (34, 170, 90), (255, 200, 60), (244, 244, 244)], fuerza=1.0)
    c = Ctx(base, horizonte=522 if vista == 'reposo' else 662); zonas(c, vista)
    luces = {'A': 1.0, 'B': 0.45, 'C': 1.9}[variante]
    if vista != 'pared':
        guirnalda_pino(c, luces=luces)
    # arbolitos con foquitos en la fila del horizonte
    s = 34 if vista != 'pared' else 19
    def it(c, x, yb, i):
        if i % 4 == 3: regalo(c, x, yb, s * 0.5, [ROJO, VERDE, ORO][(i // 4) % 3])
        elif i % 4 == 1 or i % 4 == 0: pino(c, x, yb, s * 1.0, seed=i)
        else: pino(c, x, yb, s * 0.78, seed=i + 9)
    fila(c, it)
    # luz calida sobre la raya
    for i in range(0, 19): c.luz(i * 53 + 26, c.hz - 8, 36, (255, 190, 90) if i % 2 else (255, 230, 170), 0.35)
    n = {'escaparate': 1.0, 'reposo': 0.8, 'pared': 0.5}[vista]
    # copos de nieve y estrellas doradas flotando
    def cop(c, x, y, s, **k): copo(c, x, y, s, a=int(225 * (0.6 if vista == 'pared' else 1)))
    flotan(c, cop, int(26 * n), 21, (7, 15))
    flotan(c, lambda c, x, y, s: (chispa(c, x, y, s * 0.9, (255, 214, 100), 230), c.luz(x, y, s * 2.2, (255, 200, 80), 0.35)), int(10 * n), 22, (6, 11))
    flotan(c, lambda c, x, y, s: estrella(c, x, y, s * 0.8, (255, 208, 80), a=235), int(4 * n), 23, (8, 12))
    flotan(c, lambda c, x, y, s: c.circ(x, y, s * 0.12, (240, 246, 255), 220), int(34 * n), 24, (3, 7))
    return c.salida()
