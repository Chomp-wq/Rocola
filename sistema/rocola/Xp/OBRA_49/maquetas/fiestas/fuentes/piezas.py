# piezas comunes de las demas fiestas
import math, random
from deco import *
from arma import *

def confeti(c, x, y, s, col, rot=0, a=235):
    t = math.radians(rot); dx, dy = math.cos(t), math.sin(t)
    c.poly([(x - dx * s * 0.6 - dy * s * 0.3, y - dy * s * 0.6 + dx * s * 0.3), (x + dx * s * 0.6 - dy * s * 0.3, y + dy * s * 0.6 + dx * s * 0.3),
            (x + dx * s * 0.6 + dy * s * 0.3, y + dy * s * 0.6 - dx * s * 0.3), (x - dx * s * 0.6 + dy * s * 0.3, y - dy * s * 0.6 - dx * s * 0.3)], col, a)
def serpentina(c, x, y, largo, col, fase=0, a=230):
    pts = [(x + 9 * math.sin(k * 0.9 + fase), y + k * largo / 14.0) for k in range(15)]
    c.line(pts, col, 3.4, a)
def petalo(c, x, y, s, col, rot=0, a=235):
    c.ell(x, y, s, s * 0.55, col, a)
def hoja(c, x, y, s, rot=0, col=(40, 130, 70)):
    t = math.radians(rot); dx, dy = math.cos(t), math.sin(t)
    c.poly([(x - dx * s, y - dy * s), (x - dy * s * 0.4, y + dx * s * 0.4), (x + dx * s, y + dy * s), (x + dy * s * 0.4, y - dx * s * 0.4)], col, 240)
def azulejo(c, x, y, s, a=240):
    c.rect(x - s, y - s, x + s, y + s, (240, 244, 252), a); c.rect(x - s + 2, y - s + 2, x + s - 2, y + s - 2, (36, 84, 190), a)
    flor(c, x, y, s * 0.55, (240, 244, 252), 4, (255, 210, 60), a)
def hilo(c, x, y, largo): c.line([(x, y), (x, y + largo)], (232, 222, 196), 1.0, 200)
def pal(cs, i): return cs[i % len(cs)]

def esparce(c, n, seed, f, tam=(8, 16), ymax=None, cols=None, xr=(10, W - 10)):
    """pone n cosas por el cielo libre: f(c, x, y, s, k)"""
    r = random.Random(seed); k = 0; tries = 0
    while k < n and tries < n * 40:
        tries += 1; x, y = r.uniform(*xr), r.uniform(10, ymax or c.hz - 40)
        if not c.libre(x, y, 14): continue
        f(c, x, y, r.uniform(*tam), k, r); k += 1

def flot_conf(c, cols, n, seed, tam=(5, 8)):
    esparce(c, n, seed, lambda c, x, y, s, k, r: confeti(c, x, y, s, cols[k % len(cols)], r.uniform(0, 180)), tam)
def flot_serp(c, cols, n, seed):
    r = random.Random(seed); k = 0; tries = 0
    while k < n and tries < n * 30:
        tries += 1; x, y = r.uniform(30, W - 30), r.uniform(60, 330)
        if not (c.libre(x, y, 12) and c.libre(x, y + 100, 12)): continue
        serpentina(c, x, y, r.uniform(80, 130), cols[k % len(cols)], r.uniform(0, 6)); k += 1

def fiesta(vista, aur, guir=None, hor=None, flota=None, brillo=None, fuerza=1.0, base=None):
    b = cargaBase(vista) if base is None else base
    if aur: b = aurora(b, aur, fuerza=fuerza)
    c = Ctx(b); zonas(c, vista)
    if guir and vista != 'pared': guir(c)
    if hor: fila(c, hor)
    if brillo:
        for i in range(0, 19): c.luz(i * 53 + 26, c.hz - 8, 38, brillo[i % len(brillo)], 0.33)
    if flota: flota(c)
    return c.salida()

def cuelga(drawers, pitch=47, sag=46):
    def g(c): cuerdas(c, sag=sag, pitch=pitch, dibuja=lambda c, x, y, i: drawers(c, x, y, i))
    return g
