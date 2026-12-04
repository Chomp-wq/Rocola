# Las propuestas de cada fecha (una funcion por fecha, devuelve la imagen «Propuesta» del escaparate)
import math, random
from deco import *
from arma import *
from piezas import *

ROJO = (224, 60, 60); VERDE = (34, 160, 90); ORO = (255, 200, 60); PLATA = (216, 222, 232); BLANCO = (244, 244, 244); AZUL = (60, 120, 255)
ROSA = (255, 122, 184); MORADO = (142, 68, 200); LILA = (200, 144, 240); NARANJA = (255, 138, 42); VB = (0, 160, 90); RB = (216, 32, 46)
FERIA = [(255, 79, 110), (255, 201, 60), (60, 200, 255), (124, 217, 87), (176, 108, 255)]

def anio_nuevo(v='escaparate'):
    cols = [ORO, PLATA]
    def d(c, x, y, i):
        banderin_tri(c, x, y, 38, 46, cols[i % 2], sw=0)
        if i % 4 == 1: hilo(c, x, y + 6, 34); estrella(c, x, y + 46, 11, ORO); c.luz(x, y + 46, 26, ORO, 0.4)
        if i % 4 == 3: hilo(c, x, y + 6, 40); globo(c, x, y + 56, 12, PLATA)
    def fl(c):
        flot_conf(c, [ORO, PLATA, (255, 240, 180)], 34, 31, (5, 8)); flot_serp(c, [ORO, PLATA], 6, 32)
        esparce(c, 12, 33, lambda c, x, y, s, k, r: (chispa(c, x, y, s * 0.8, [ORO, PLATA][k % 2]), c.luz(x, y, s * 2, ORO, 0.3)), (8, 13))
    return fiesta(v, [ORO, PLATA], cuelga(d), lambda c, x, yb, i: (chispa(c, x, yb - 18, 15 + (i % 3) * 2, [ORO, PLATA][i % 2]), c.luz(x, yb - 18, 30, ORO, 0.4)), fl, [ORO, PLATA])

def reyes(v='escaparate'):
    cols = [AZUL, ORO]
    def d(c, x, y, i):
        banderin_tri(c, x, y, 38, 46, cols[i % 2])
        if i % 4 == 2: hilo(c, x, y + 6, 34); corona(c, x, y + 48, 11)
        if i % 4 == 0: hilo(c, x, y + 6, 28); estrella(c, x, y + 40, 10, ORO)
    def fl(c):
        estrella_guia(c, 868, 150, 22)
        esparce(c, 5, 41, lambda c, x, y, s, k, r: corona(c, x, y, s * 0.7), (12, 16))
        esparce(c, 14, 42, lambda c, x, y, s, k, r: (chispa(c, x, y, s * 0.7, ORO), c.luz(x, y, s * 2, ORO, 0.25)), (8, 12))
    return fiesta(v, [ORO, AZUL], cuelga(d), lambda c, x, yb, i: estrella(c, x, yb - 18, 14, ORO if i % 2 else (130, 170, 255)), fl, [ORO, AZUL])

def candelaria(v='escaparate'):
    cols = [ROJO, BLANCO]
    def d(c, x, y, i):
        hilo(c, x, y, 18 + (i % 3) * 8); farolito(c, x, y + 30 + (i % 3) * 8, 11, cols[i % 2])
    def fl(c):
        esparce(c, 12, 51, lambda c, x, y, s, k, r: farolito(c, x, y, s * 0.8, cols[k % 2]), (10, 15))
        esparce(c, 7, 52, lambda c, x, y, s, k, r: (chispa(c, x, y, s * 0.6, (255, 230, 150)), c.luz(x, y, s * 2, ORO, 0.25)), (6, 9))
    return fiesta(v, [ROJO, BLANCO], cuelga(d), lambda c, x, yb, i: vela(c, x, yb, 30) if i % 2 else farolito(c, x, yb - 17, 12, cols[(i // 2) % 2]), fl, [ROJO, (255, 200, 120)])

def amor(v='escaparate'):
    cols = [ROSA, ROJO]
    def d(c, x, y, i):
        hilo(c, x, y, 12 + (i % 3) * 7); corazon(c, x, y + 26 + (i % 3) * 7, 12, cols[i % 2])
    def fl(c):
        esparce(c, 16, 61, lambda c, x, y, s, k, r: (corazon(c, x, y, s * 1.1, cols[k % 2], 235), c.luz(x, y, s * 2.4, cols[k % 2], 0.25)), (11, 22))
        esparce(c, 12, 62, lambda c, x, y, s, k, r: petalo(c, x, y, s * 0.7, [ROSA, (255, 190, 214)][k % 2], r.uniform(0, 90)), (7, 11))
    return fiesta(v, [ROSA, ROJO], cuelga(d), lambda c, x, yb, i: corazon(c, x, yb - 15, 15 + (i % 2) * 2, cols[i % 2]), fl, [ROSA, ROJO])

def bandera_chica(c, x, y, w, h, fase=0):
    pts = []
    for k in range(3):
        for j in range(13):
            pass
    ncol = 24
    for i in range(3):
        for k in range(ncol):
            x0 = x + w * (i + k / ncol) / 3; x1 = x + w * (i + (k + 1) / ncol) / 3
            y0 = y + 3 * math.sin((x0 - x) / 12 + fase); y1 = y + 3 * math.sin((x1 - x) / 12 + fase)
            c.poly([(x0, y0), (x1, y1), (x1, y1 + h), (x0, y0 + h)], [VB, BLANCO, RB][i])
    c.circ(x + w / 2, y + h / 2, h * 0.14, (150, 110, 40))
    c.rect(x - 3, y - 4, x, y + h * 2.4, (120, 100, 80))

def bandera(v='escaparate'):
    def d(c, x, y, i): banderita(c, x, y, 20, 14, [VB, BLANCO, RB])
    def fl(c):
        bandera_chica(c, 72, 150, 120, 78, 0.6)
        flot_conf(c, [VB, BLANCO, RB], 26, 71, (5, 8))
    return fiesta(v, [VB, BLANCO, RB], cuelga(d, pitch=40), lambda c, x, yb, i: banderita(c, x, yb - 28, 20, 14, [VB, BLANCO, RB]), fl, [VB, RB])

def flores_col(c, x, y, i, cols, largo=16):
    hilo(c, x, y, largo); flor(c, x, y + largo + 10, 10, cols[i % len(cols)])
def mujer(v='escaparate'):
    cols = [MORADO, LILA, (170, 100, 220)]
    def fl(c):
        esparce(c, 13, 91, lambda c, x, y, s, k, r: flor(c, x, y, s, cols[k % 3]), (11, 18))
        esparce(c, 12, 92, lambda c, x, y, s, k, r: petalo(c, x, y, s * 0.7, cols[k % 3], r.uniform(0, 90)), (7, 11))
    def h(c, x, yb, i): c.line([(x, yb), (x, yb - 14)], (46, 139, 74), 2); flor(c, x, yb - 22, 11 + (i % 2) * 2, cols[i % 3])
    return fiesta(v, [MORADO, LILA], cuelga(lambda c, x, y, i: (flores_col(c, x, y, i, cols, 10 + (i % 3) * 6), hoja(c, x + 8, y + 3, 7, 30))), h, fl, [MORADO, LILA])

def nino(v='escaparate'):
    def d(c, x, y, i):
        banderin_tri(c, x, y, 38, 46, FERIA[i % 5])
        if i % 4 == 2: hilo(c, x, y + 6, 22); globo(c, x, y + 38, 11, FERIA[(i // 2) % 5])
    def fl(c):
        esparce(c, 12, 101, lambda c, x, y, s, k, r: globo(c, x, y, s * 0.85, FERIA[k % 5]), (14, 20))
        flot_conf(c, FERIA, 30, 102, (5, 8)); flot_serp(c, FERIA, 4, 103)
    return fiesta(v, FERIA[:4], cuelga(d), lambda c, x, yb, i: globo(c, x, yb - 22, 11, FERIA[i % 5]), fl, FERIA[:3])

def madres(v='escaparate'):
    cols = [ROSA, (255, 158, 200), BLANCO]
    def d(c, x, y, i):
        hilo(c, x, y, 10); flor(c, x, y + 20, 11, cols[i % 3], 6); hoja(c, x - 9, y + 12, 7, -30); hoja(c, x + 9, y + 12, 7, 30)
    def fl(c): esparce(c, 34, 111, lambda c, x, y, s, k, r: petalo(c, x, y, s * 0.8, cols[k % 3], r.uniform(0, 90)), (8, 14)); esparce(c, 5, 112, lambda c, x, y, s, k, r: flor(c, x, y, s, ROSA, 6), (14, 18))
    def h(c, x, yb, i): c.line([(x, yb), (x, yb - 14)], (46, 139, 74), 2); hoja(c, x + 6, yb - 7, 6, -30); flor(c, x, yb - 22, 11, cols[i % 3], 6)
    return fiesta(v, [ROSA, BLANCO], cuelga(d), h, fl, [ROSA, BLANCO])

def padre(v='escaparate'):
    cols = [AZUL, ORO]
    def d(c, x, y, i):
        banderin_tri(c, x, y, 38, 46, cols[i % 2])
        if i % 4 == 2: hilo(c, x, y + 6, 24); globo(c, x, y + 38, 11, cols[(i // 4) % 2])
    def fl(c):
        esparce(c, 12, 121, lambda c, x, y, s, k, r: globo(c, x, y, s * 0.85, cols[k % 2]), (14, 20)); flot_conf(c, [AZUL, ORO, (140, 180, 255)], 20, 122)
    return fiesta(v, [AZUL, ORO], cuelga(d), lambda c, x, yb, i: estrella(c, x, yb - 18, 13, cols[i % 2]), fl, [AZUL, ORO])

def santa_cecilia(v='escaparate'):
    cols = [ORO, ROJO]
    def d(c, x, y, i):
        hilo(c, x, y, 14 + (i % 3) * 8); nota(c, x - 4, y + 38 + (i % 3) * 8, 15, cols[i % 2], doble=(i % 2 == 0))
    def fl(c): esparce(c, 14, 131, lambda c, x, y, s, k, r: (nota(c, x, y, s, cols[k % 2], 235, doble=(k % 3 == 0)), c.luz(x, y, s * 2, cols[k % 2], 0.2)), (12, 20))
    return fiesta(v, [ORO, ROJO], cuelga(d), lambda c, x, yb, i: nota(c, x - 5, yb - 5, 17, cols[i % 2], doble=(i % 3 == 0)), fl, [ORO, ROJO])

def guadalupana(v='escaparate'):
    cols = [ROSA, (255, 190, 214), BLANCO]
    def d(c, x, y, i):
        hilo(c, x, y, 10 + (i % 2) * 7); flor(c, x, y + 20 + (i % 2) * 7, 11, cols[i % 3], 6); hoja(c, x - 9, y + 12, 7, -30); hoja(c, x + 9, y + 12, 7, 30)
        if i % 4 == 0: chispa(c, x + 20, y + 22, 8, (255, 224, 140))
    def fl(c):
        esparce(c, 16, 141, lambda c, x, y, s, k, r: petalo(c, x, y, s * 0.8, [ROSA, (110, 160, 255), BLANCO][k % 3], r.uniform(0, 90)), (8, 13))
        esparce(c, 12, 142, lambda c, x, y, s, k, r: (chispa(c, x, y, s * 0.7, (255, 224, 140)), c.luz(x, y, s * 2, ORO, 0.25)), (6, 10))
    def h(c, x, yb, i): c.line([(x, yb), (x, yb - 14)], (46, 139, 74), 2); hoja(c, x + 6, yb - 7, 6, -30); flor(c, x, yb - 22, 11, cols[i % 3], 6)
    return fiesta(v, [AZUL, ROSA, BLANCO], cuelga(d), h, fl, [AZUL, ROSA])

# ---- las que se quedan como hoy: Independencia, Revolucion, Muertos y Posadas (se enseña la captura de hoy)
# ---- Halloween
def halloween(v='escaparate'):
    col = [(246, 130, 22), (140, 70, 200), (28, 22, 38)]
    def d(c, x, y, i):
        if i % 3 == 0: banderin_tri(c, x, y, 38, 46, (246, 130, 22))
        elif i % 3 == 1: banderin_tri(c, x, y, 38, 46, (120, 60, 180))
        else: banderin_tri(c, x, y, 38, 46, (120, 200, 40))
        if i % 4 == 1: hilo(c, x, y + 6, 26); murcielago(c, x, y + 38, 14, (70, 50, 100))
        if i % 4 == 3: hilo(c, x, y + 6, 18); arana(c, x, y + 36, 7)
    def g(c):
        cuerdas(c, dibuja=d, rope=(120, 100, 150))
        telarana(c, 0, 0, 110, 210); telarana(c, 1024, 0, 110, 210, esp=-1)   # (la esquina derecha, espejo abajo: se dibuja mirando a la izquierda)
    def fl(c):
        esparce(c, 8, 151, lambda c, x, y, s, k, r: murcielago(c, x, y, s * 0.75, (80, 60, 115)), (12, 18), ymax=420)
        esparce(c, 5, 152, lambda c, x, y, s, k, r: fantasma(c, x, y, s * 0.9), (14, 20), ymax=480)
        esparce(c, 16, 153, lambda c, x, y, s, k, r: (chispa(c, x, y, s * 0.5, (190, 255, 60)), c.luz(x, y, s * 1.6, (170, 255, 60), 0.2)), (6, 9))
    def h(c, x, yb, i):
        if i % 3 == 1: lapida(c, x, yb, 30)
        else: calabaza(c, x, yb - 14, 13 + (i % 2) * 2, cara=(i % 2 == 0))
    return fiesta(v, [(255, 138, 20), (150, 70, 220), (160, 255, 60)], g, h, fl, [(255, 150, 30), (150, 80, 230)])

# ---- candidatas
def maestro(v='escaparate'):
    cols = [(255, 200, 40), (60, 140, 255), (224, 60, 60), (60, 190, 110)]
    def d(c, x, y, i):
        banderin_tri(c, x, y, 38, 46, cols[i % 4])
        if i % 4 == 1: hilo(c, x, y + 6, 22); lapiz(c, x, y + 44, 40, cols[(i // 4) % 4])
        if i % 4 == 3: hilo(c, x, y + 6, 20); libro(c, x, y + 36, 24, 20, cols[(i // 2) % 4])
    def fl(c):
        esparce(c, 8, 161, lambda c, x, y, s, k, r: lapiz(c, x, y, s * 2.4, cols[k % 4], r.uniform(-50, 50)), (12, 16))
        esparce(c, 4, 162, lambda c, x, y, s, k, r: manzana(c, x, y, s * 0.7), (12, 16))
        esparce(c, 10, 163, lambda c, x, y, s, k, r: (chispa(c, x, y, s * 0.6, ORO), c.luz(x, y, s * 2, ORO, 0.2)), (7, 10))
    return fiesta(v, [(60, 140, 255), (255, 200, 40)], cuelga(d), lambda c, x, yb, i: lapiz(c, x, yb - 18, 34, cols[i % 4], 0) if i % 2 else libro(c, x, yb - 10, 24, 20, cols[i % 4]), fl, [(255, 200, 60), (60, 140, 255)])

def cinco_mayo(v='escaparate'):
    def d(c, x, y, i): banderita(c, x, y, 20, 14, [VB, BLANCO, RB]) if i % 2 == 0 else azulejo(c, x, y + 12, 11)
    def fl(c):
        esparce(c, 8, 171, lambda c, x, y, s, k, r: azulejo(c, x, y, s * 0.6), (12, 17))
        flot_conf(c, [VB, BLANCO, RB, (60, 110, 220)], 26, 172)
    return fiesta(v, [VB, BLANCO, RB], cuelga(d, pitch=40), lambda c, x, yb, i: azulejo(c, x, yb - 14, 12) if i % 2 else banderita(c, x, yb - 28, 20, 14, [VB, BLANCO, RB]), fl, [VB, RB])

def santa_cruz(v='escaparate'):
    cols = [(255, 120, 160), (255, 200, 60), (80, 190, 255), (255, 255, 255), (120, 210, 110)]
    def d(c, x, y, i):
        banderin_tri(c, x, y, 36, 42, cols[i % 5])
        if i % 6 == 3: hilo(c, x, y + 6, 24); cruz_flores(c, x, y + 52, 52)
    def fl(c):
        esparce(c, 6, 181, lambda c, x, y, s, k, r: (cohete(c, x, y, s * 1.4, cols[k % 3], r.uniform(10, 40)), c.luz(x, y, s * 1.6, ORO, 0.2)), (10, 14))
        esparce(c, 10, 182, lambda c, x, y, s, k, r: flor(c, x, y, s * 0.7, cols[k % 4]), (10, 15))
        flot_conf(c, cols, 18, 183)
    return fiesta(v, [ROSA, ORO, (80, 190, 255), BLANCO], cuelga(d), lambda c, x, yb, i: cruz_flores(c, x, yb - 18, 36) if i % 2 else flor(c, x, yb - 15, 12, cols[i % 5]), fl, [ROSA, ORO])

def estudiante(v='escaparate'):
    cols = [(60, 100, 220), (255, 200, 40)]
    def d(c, x, y, i):
        banderin_tri(c, x, y, 38, 46, cols[i % 2])
        if i % 4 == 2: hilo(c, x, y + 6, 24); birrete(c, x, y + 38, 15)
        if i % 4 == 0: hilo(c, x, y + 6, 20); libro(c, x, y + 36, 24, 20, cols[(i // 4) % 2])
    def fl(c):
        esparce(c, 8, 191, lambda c, x, y, s, k, r: birrete(c, x, y, s * 0.9), (14, 18))
        esparce(c, 6, 192, lambda c, x, y, s, k, r: lapiz(c, x, y, s * 2.2, cols[k % 2], r.uniform(-50, 50)), (12, 16))
        esparce(c, 12, 193, lambda c, x, y, s, k, r: (chispa(c, x, y, s * 0.6, ORO), c.luz(x, y, s * 2, ORO, 0.2)), (7, 10))
    return fiesta(v, [(60, 100, 220), ORO], cuelga(d), lambda c, x, yb, i: birrete(c, x, yb - 14, 16) if i % 2 else libro(c, x, yb - 10, 24, 20, cols[i % 2]), fl, [(60, 100, 220), ORO])

def semana_santa(v='escaparate'):
    def fl(c):
        esparce(c, 5, 201, lambda c, x, y, s, k, r: palma(c, x, y + 30, s * 4.5), (12, 16), ymax=380)
        esparce(c, 7, 202, lambda c, x, y, s, k, r: petalo(c, x, y, s * 0.7, [(236, 224, 250), (190, 150, 230)][k % 2], r.uniform(0, 90)), (8, 12))
    return fiesta(v, [(150, 100, 210), (236, 224, 250)], None, lambda c, x, yb, i: vela(c, x, yb, 30) if i % 2 else cruz_morada(c, x, yb - 18, 34), fl, [(150, 100, 210)], fuerza=0.8)

def carnaval(v='escaparate'):
    cols = [(255, 60, 160), (60, 220, 120), (255, 200, 40), (60, 140, 255), (176, 108, 255)]
    def d(c, x, y, i):
        banderin_tri(c, x, y, 38, 46, cols[i % 5])
        if i % 4 == 2: hilo(c, x, y + 6, 20); antifaz(c, x, y + 36, 15, cols[(i // 2) % 5])
    def fl(c):
        esparce(c, 10, 211, lambda c, x, y, s, k, r: pluma(c, x, y, s * 1.2, cols[k % 5], r.uniform(-60, 60)), (10, 14))
        esparce(c, 4, 212, lambda c, x, y, s, k, r: antifaz(c, x, y, s, cols[k % 5]), (15, 20))
        flot_conf(c, cols, 32, 213); flot_serp(c, cols, 5, 214)
    return fiesta(v, [cols[0], cols[1], cols[2], cols[3]], cuelga(d), lambda c, x, yb, i: pluma(c, x, yb - 14, 17, cols[i % 5], -80), fl, cols[:3])

def primavera(v='escaparate'):
    cols = [(255, 160, 200), (255, 225, 90), (255, 255, 255), (170, 120, 230)]
    def d(c, x, y, i):
        hilo(c, x, y, 10 + (i % 3) * 6)
        if i % 3 == 2: rama_jacaranda(c, x, y + 28, 14)
        else: flor(c, x, y + 20 + (i % 3) * 6, 11, cols[i % 4]); hoja(c, x - 9, y + 12, 7, -30)
    def fl(c):
        esparce(c, 7, 221, lambda c, x, y, s, k, r: mariposa(c, x, y, s * 0.8, (255, 140, 30)), (11, 15), ymax=520)
        esparce(c, 22, 222, lambda c, x, y, s, k, r: petalo(c, x, y, s * 0.7, [(170, 120, 230), (255, 160, 200)][k % 2], r.uniform(0, 90)), (7, 11))
    def h(c, x, yb, i): c.line([(x, yb), (x, yb - 14)], (46, 139, 74), 2); flor(c, x, yb - 22, 11, cols[i % 4])
    return fiesta(v, [(120, 220, 120), (255, 160, 200), (255, 225, 90), (170, 120, 230)], cuelga(d), h, fl, [(255, 160, 200), (170, 120, 230)])

def san_judas(v='escaparate'):
    cols = [(40, 160, 90), BLANCO]
    def d(c, x, y, i):
        banderin_tri(c, x, y, 38, 46, cols[i % 2])
        if i % 4 == 2: hilo(c, x, y + 6, 24); flor(c, x, y + 36, 10, BLANCO, 6, (255, 220, 80))
    def fl(c):
        esparce(c, 24, 231, lambda c, x, y, s, k, r: petalo(c, x, y, s * 0.75, [BLANCO, (140, 220, 160)][k % 2], r.uniform(0, 90)), (8, 13))
        esparce(c, 8, 232, lambda c, x, y, s, k, r: (chispa(c, x, y, s * 0.6, (255, 224, 140)), c.luz(x, y, s * 2, ORO, 0.25)), (7, 10))
    return fiesta(v, [(40, 170, 100), BLANCO], cuelga(d), lambda c, x, yb, i: vela(c, x, yb, 30), fl, [(60, 190, 110)])

def navidad_v(v, var='A'): return navidad(v, var)
