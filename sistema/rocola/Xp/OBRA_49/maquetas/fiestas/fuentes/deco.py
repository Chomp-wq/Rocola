# Motor de dibujo de la maqueta de las fiestas: pinta lo PROPUESTO encima de una captura real, en el estilo plano del programa
# (formas pintadas, sin texturas), con resplandores sumados. Uso: ver arma.py
import math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops

SS = 2
def hexc(h):
    h = h.lstrip('#'); return tuple(int(h[i:i+2], 16) for i in (0, 2, 4))
def mix(a, b, t): return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))
def osc(c, k=0.55): return tuple(int(v * k) for v in c)
def clara(c, k=0.5): return mix(c, (255, 255, 255), k)

class Ctx:
    def __init__(s, base, W=1024, H=768, horizonte=662):
        s.base = base.convert('RGB'); s.W, s.H, s.hz = W, H, horizonte
        s.lay = Image.new('RGBA', (W * SS, H * SS), (0, 0, 0, 0)); s.d = ImageDraw.Draw(s.lay)
        s.glow = Image.new('RGB', (W * SS // 2, H * SS // 2), (0, 0, 0)); s.gd = ImageDraw.Draw(s.glow)
        s.zonas = []   # rectángulos con texto: nada flota ahí
    # ---- primitivas (coordenadas en px de la pantalla)
    def P(s, pts): return [(x * SS, y * SS) for x, y in pts]
    def poly(s, pts, col, a=255): s.d.polygon(s.P(pts), fill=col + (a,))
    def circ(s, x, y, r, col, a=255): s.d.ellipse([(x - r) * SS, (y - r) * SS, (x + r) * SS, (y + r) * SS], fill=col + (a,))
    def ell(s, x, y, rx, ry, col, a=255): s.d.ellipse([(x - rx) * SS, (y - ry) * SS, (x + rx) * SS, (y + ry) * SS], fill=col + (a,))
    def line(s, pts, col, w=1.5, a=255):
        s.d.line(s.P(pts), fill=col + (a,), width=max(1, int(w * SS)), joint='curve')
    def rect(s, x0, y0, x1, y1, col, a=255): s.d.rectangle([x0 * SS, y0 * SS, x1 * SS, y1 * SS], fill=col + (a,))
    def luz(s, x, y, r, col, a=1.0):
        k = SS / 2.0
        c = tuple(int(v * a * 0.7) for v in col)
        s.gd.ellipse([(x - r) * k, (y - r) * k, (x + r) * k, (y + r) * k], fill=c)
    def libre(s, x, y, m=0):
        for (a, b, c, d) in s.zonas:
            if a - m <= x <= c + m and b - m <= y <= d + m: return False
        return y < s.hz - 22
    def salida(s):
        g = s.glow.filter(ImageFilter.GaussianBlur(7)).resize((s.W, s.H), Image.BILINEAR)
        lay = s.lay.resize((s.W, s.H), Image.LANCZOS)
        out = s.base.copy()
        out = ImageChops.add(out, g)
        out = Image.alpha_composite(out.convert('RGBA'), lay).convert('RGB')
        return out

# ======================================================================= formas
def estrella(c, x, y, r, col, rot=-90, puntas=5, hondo=0.45, a=255):
    pts = []
    for i in range(puntas * 2):
        rr = r if i % 2 == 0 else r * hondo
        t = math.radians(rot + i * 180.0 / puntas); pts.append((x + rr * math.cos(t), y + rr * math.sin(t)))
    c.poly(pts, osc(col, 0.8), a);
    pts2 = [(x + (px - x) * 0.72, y + (py - y) * 0.72) for px, py in pts]
    c.poly(pts2, col, a)
def chispa(c, x, y, r, col, a=255):   # estrella de cuatro puntas
    c.poly([(x, y - r), (x + r * 0.22, y - r * 0.22), (x + r, y), (x + r * 0.22, y + r * 0.22), (x, y + r), (x - r * 0.22, y + r * 0.22), (x - r, y), (x - r * 0.22, y - r * 0.22)], col, a)
def copo(c, x, y, r, col=(245, 250, 255), a=235, rot=0):
    for k in range(6):
        t = math.radians(rot + k * 60); ex, ey = x + r * math.cos(t), y + r * math.sin(t)
        c.line([(x, y), (ex, ey)], col, max(1.2, r * 0.13), a)
        for f in (0.5, 0.78):
            bx, by = x + r * f * math.cos(t), y + r * f * math.sin(t)
            for sg in (-1, 1):
                tt = t + sg * math.radians(50); l = r * (0.36 if f < 0.6 else 0.24)
                c.line([(bx, by), (bx + l * math.cos(tt), by + l * math.sin(tt))], col, max(1.0, r * 0.1), a)
    c.circ(x, y, r * 0.12, col, a)
def esfera(c, x, y, r, col, a=250):
    c.circ(x, y, r, osc(col, 0.7), a); c.circ(x - r * 0.05, y - r * 0.05, r * 0.88, col, a)
    c.circ(x - r * 0.3, y - r * 0.32, r * 0.28, clara(col, 0.7), 200)
    c.rect(x - r * 0.22, y - r * 1.25, x + r * 0.22, y - r * 0.85, (214, 176, 70), a)
def corazon(c, x, y, r, col, a=250):
    pts = []
    for i in range(41):
        t = i / 40.0 * 2 * math.pi
        pts.append((x + r * 0.062 * 16 * math.sin(t) ** 3, y - r * 0.062 * (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) + r * 0.1))
    c.poly(pts, osc(col, 0.75), a); c.poly([(x + (px - x) * 0.84, y + (py - y) * 0.84) for px, py in pts], col, a)
def flor(c, x, y, r, col, n=5, centro=(255, 210, 60), a=250):
    for i in range(n):
        t = math.radians(-90 + i * 360.0 / n); c.ell(x + r * 0.55 * math.cos(t), y + r * 0.55 * math.sin(t), r * 0.48, r * 0.48, col, a)
    c.circ(x, y, r * 0.3, centro, a)
def nota(c, x, y, s, col, a=250, doble=False):
    c.ell(x, y, s * 0.42, s * 0.3, col, a); c.rect(x + s * 0.32, y - s * 1.3, x + s * 0.46, y, col, a)
    if doble:
        c.ell(x + s * 0.9, y - s * 0.18, s * 0.42, s * 0.3, col, a); c.rect(x + s * 1.22, y - s * 1.5, x + s * 1.36, y - s * 0.18, col, a)
        c.poly([(x + s * 0.32, y - s * 1.3), (x + s * 1.36, y - s * 1.5), (x + s * 1.36, y - s * 1.2), (x + s * 0.32, y - s * 1.0)], col, a)
    else:
        c.poly([(x + s * 0.46, y - s * 1.3), (x + s * 0.95, y - s * 0.85), (x + s * 0.8, y - s * 0.55), (x + s * 0.46, y - s * 0.95)], col, a)
def farolito(c, x, y, r, col, a=250, glow=True):
    c.rect(x - r * 0.5, y - r * 1.05, x + r * 0.5, y - r * 0.8, osc(col, 0.5), a)
    c.ell(x, y, r * 0.85, r * 1.05, osc(col, 0.8), a); c.ell(x, y, r * 0.66, r * 0.9, clara(col, 0.35), a)
    c.ell(x, y, r * 0.3, r * 0.55, (255, 240, 190), a)
    c.rect(x - r * 0.4, y + r * 0.95, x + r * 0.4, y + r * 1.12, osc(col, 0.5), a)
    if glow: c.luz(x, y, r * 2.2, col, 0.5)
def foquito(c, x, y, r, col, a=255, glow=0.7):
    c.rect(x - r * 0.45, y - r * 1.2, x + r * 0.45, y - r * 0.5, (70, 70, 70), a)
    c.ell(x, y, r * 0.7, r, col, a); c.circ(x - r * 0.2, y - r * 0.3, r * 0.22, clara(col, 0.8), 220)
    if glow: c.luz(x, y, r * 3.2, col, glow)
def globo(c, x, y, r, col, a=250):
    c.ell(x, y, r * 0.78, r, osc(col, 0.8), a); c.ell(x - r * 0.04, y - r * 0.04, r * 0.7, r * 0.93, col, a)
    c.ell(x - r * 0.28, y - r * 0.4, r * 0.16, r * 0.26, clara(col, 0.75), 190)
    c.poly([(x - r * 0.1, y + r), (x + r * 0.1, y + r), (x, y + r * 1.15)], osc(col, 0.7), a)
    c.line([(x, y + r * 1.1), (x + r * 0.15, y + r * 1.9), (x - r * 0.1, y + r * 2.6)], (225, 225, 225), 1.0, 180)
def pino(c, x, yb, h, a=255, luces=True, estrellita=True, nieve=True, seed=0):
    r = random.Random(seed); w = h * 0.62
    c.rect(x - w * 0.07, yb - h * 0.12, x + w * 0.07, yb, (110, 70, 40), a)
    verdes = [(18, 96, 52), (24, 120, 62), (34, 140, 72)]
    for i in range(3):
        top = yb - h * (0.14 + 0.28 * (2 - i) * 0.0)
    # tres pisos
    pisos = [(0.12, 0.50, 1.0), (0.34, 0.72, 0.78), (0.56, 0.94, 0.54)]
    for k, (y0, y1, ww) in enumerate(pisos):
        c.poly([(x, yb - h * y1), (x + w * 0.5 * ww, yb - h * y0), (x - w * 0.5 * ww, yb - h * y0)], verdes[k % 3] , a)
    if nieve:
        c.poly([(x, yb - h * 0.94), (x + w * 0.1, yb - h * 0.8), (x - w * 0.1, yb - h * 0.8)], (240, 246, 255), 230)
    if luces:
        cols = [(255, 214, 120), (255, 90, 70), (255, 240, 200), (110, 200, 255)]
        for i in range(7):
            yy = yb - h * (0.2 + 0.1 * i); xx = x + (r.random() - 0.5) * w * 0.55 * (1.0 - i / 9.0)
            c.circ(xx, yy, max(1.2, h * 0.035), cols[i % 4], 255); c.luz(xx, yy, h * 0.18, cols[i % 4], 0.55)
    if estrellita: chispa(c, x, yb - h * 1.0, h * 0.14, (255, 214, 90))
def regalo(c, x, yb, s, col, cinta=(255, 220, 110)):
    c.rect(x - s * 0.5, yb - s, x + s * 0.5, yb, osc(col, 0.8)); c.rect(x - s * 0.46, yb - s * 0.96, x + s * 0.46, yb - s * 0.04, col)
    c.rect(x - s * 0.08, yb - s, x + s * 0.08, yb, cinta); c.rect(x - s * 0.5, yb - s * 0.58, x + s * 0.5, yb - s * 0.42, cinta)
def mono(c, x, y, s, col=(214, 38, 52), a=255):
    c.poly([(x, y), (x - s * 1.0, y - s * 0.55), (x - s * 0.9, y + s * 0.5)], col, a)
    c.poly([(x, y), (x + s * 1.0, y - s * 0.55), (x + s * 0.9, y + s * 0.5)], col, a)
    c.poly([(x, y), (x - s * 0.25, y + s * 1.1), (x - s * 0.55, y + s * 1.5), (x - s * 0.2, y + s * 0.35)], osc(col, 0.8), a)
    c.poly([(x, y), (x + s * 0.25, y + s * 1.1), (x + s * 0.55, y + s * 1.5), (x + s * 0.2, y + s * 0.35)], osc(col, 0.8), a)
    c.circ(x, y, s * 0.3, osc(col, 0.7), a)
def banderin_papel(c, x, y, w, h, col, motivo=0, sw=0, a=245):
    xl, xr = x - w / 2 + sw * 0.2, x + w / 2 + sw * 0.2
    pts = [(x - w / 2, y), (x + w / 2, y), (xr, y + h * 0.88)]
    n = 6
    for i in range(n * 2):
        t = 1 - i / (n * 2 - 1); px = xl + (xr - xl) * t; py = y + h * (0.88 if i % 2 == 0 else 1.0); pts.append((px, py))
    pts.append((xl, y + h * 0.88))
    c.poly(pts, osc(col, 0.78), a); c.rect(x - w / 2 + 2, y + 2, x + w / 2 - 2, y + h * 0.86, col, a)
    hue = osc(col, 0.35); cx, cy = x + sw * 0.1, y + h * 0.44
    if motivo == 1:
        c.ell(cx, cy - 2, w * 0.2, w * 0.22, hue); c.rect(cx - w * 0.1, cy + 5, cx + w * 0.1, cy + 12, hue)
        c.circ(cx - 4, cy - 3, 2.2, col); c.circ(cx + 4, cy - 3, 2.2, col)
    else:
        for k in range(4):
            t = math.radians(k * 90 + 45); c.ell(cx + w * 0.17 * math.cos(t), cy + w * 0.17 * math.sin(t), w * 0.11, w * 0.11, hue)
        c.circ(cx, cy, w * 0.07, col)
    for dx in (-0.3, 0.3):
        c.poly([(x + dx * w, y + h * 0.14), (x + dx * w + 3, y + h * 0.2), (x + dx * w, y + h * 0.26), (x + dx * w - 3, y + h * 0.2)], hue)
        c.poly([(x + dx * w, y + h * 0.62), (x + dx * w + 3, y + h * 0.68), (x + dx * w, y + h * 0.74), (x + dx * w - 3, y + h * 0.68)], hue)
def banderin_tri(c, x, y, w, h, col, a=245, sw=0):
    c.poly([(x - w / 2, y), (x + w / 2, y), (x + sw * 0.3, y + h)], osc(col, 0.78), a)
    c.poly([(x - w / 2 + 3, y + 1), (x + w / 2 - 3, y + 1), (x + sw * 0.3, y + h - 6)], col, a)
def banderita(c, x, y, w, h, cols, a=245):   # banderita mexicana tricolor en palito (de cuerda)
    c.line([(x, y), (x, y + h * 1.25)], (200, 190, 170), 1.2, a)
    for i, cc in enumerate(cols): c.rect(x - w / 2 + i * w / 3, y, x - w / 2 + (i + 1) * w / 3, y + h, cc, a)
    c.circ(x, y + h / 2, w * 0.07, (150, 110, 40), a)

# ---- Halloween
def calabaza(c, x, y, r, a=255, cara=True, luz=True):
    c.rect(x - r * 0.08, y - r * 1.15, x + r * 0.12, y - r * 0.7, (70, 110, 40), a)
    for dx, rx in ((-0.55, 0.55), (0.55, 0.55), (-0.25, 0.6), (0.25, 0.6)):
        c.ell(x + dx * r, y, r * rx, r * 0.9, (214, 100, 14), a)
    c.ell(x, y, r * 0.5, r * 0.9, (246, 130, 22), a)
    if cara:
        yel = (255, 226, 120)
        c.poly([(x - r * 0.5, y - r * 0.2), (x - r * 0.2, y - r * 0.2), (x - r * 0.35, y - r * 0.5)], yel)
        c.poly([(x + r * 0.5, y - r * 0.2), (x + r * 0.2, y - r * 0.2), (x + r * 0.35, y - r * 0.5)], yel)
        c.poly([(x - r * 0.5, y + r * 0.18), (x - r * 0.25, y + r * 0.42), (x - r * 0.1, y + r * 0.2), (x, y + r * 0.45), (x + r * 0.1, y + r * 0.2), (x + r * 0.25, y + r * 0.42), (x + r * 0.5, y + r * 0.18), (x + r * 0.3, y + r * 0.62), (x - r * 0.3, y + r * 0.62)], yel)
    if luz: c.luz(x, y, r * 2.0, (255, 150, 30), 0.5)
def murcielago(c, x, y, s, col=(20, 14, 30), a=255):
    c.poly([(x, y - s * 0.1), (x - s * 0.5, y - s * 0.55), (x - s * 1.1, y - s * 0.25), (x - s * 1.5, y - s * 0.45), (x - s * 1.35, y + s * 0.1), (x - s * 0.9, y + s * 0.0), (x - s * 0.6, y + s * 0.3), (x - s * 0.2, y + s * 0.1)], col, a)
    c.poly([(x, y - s * 0.1), (x + s * 0.5, y - s * 0.55), (x + s * 1.1, y - s * 0.25), (x + s * 1.5, y - s * 0.45), (x + s * 1.35, y + s * 0.1), (x + s * 0.9, y + s * 0.0), (x + s * 0.6, y + s * 0.3), (x + s * 0.2, y + s * 0.1)], col, a)
    c.ell(x, y, s * 0.28, s * 0.38, col, a); c.poly([(x - s * 0.22, y - s * 0.3), (x - s * 0.1, y - s * 0.7), (x, y - s * 0.3)], col, a); c.poly([(x + s * 0.22, y - s * 0.3), (x + s * 0.1, y - s * 0.7), (x, y - s * 0.3)], col, a)
    c.circ(x - s * 0.1, y - s * 0.08, s * 0.05, (190, 255, 60)); c.circ(x + s * 0.1, y - s * 0.08, s * 0.05, (190, 255, 60))
def fantasma(c, x, y, s, a=235):
    c.ell(x, y - s * 0.1, s * 0.6, s * 0.6, (240, 244, 255), a)
    pts = [(x - s * 0.6, y - s * 0.1)]
    n = 4
    for i in range(n * 2 + 1):
        pts.append((x - s * 0.6 + s * 1.2 * i / (n * 2), y + s * (0.75 if i % 2 == 0 else 1.0)))
    pts.append((x + s * 0.6, y - s * 0.1)); c.poly(pts, (240, 244, 255), a)
    c.ell(x - s * 0.2, y - s * 0.15, s * 0.1, s * 0.15, (40, 30, 70)); c.ell(x + s * 0.2, y - s * 0.15, s * 0.1, s * 0.15, (40, 30, 70)); c.ell(x, y + s * 0.2, s * 0.1, s * 0.14, (40, 30, 70))
    c.luz(x, y, s * 1.6, (170, 255, 150), 0.25)
def telarana(c, x, y, r, a=210, col=(232, 236, 244), esp=1):   # esquina de arriba (esp=-1: la derecha)
    for k in range(0, 7):
        t = math.radians(k * 15); c.line([(x, y), (x + esp * r * math.cos(t), y + r * math.sin(t))], col, 1.1, a)
    for f in (0.3, 0.55, 0.8, 1.0):
        pts = [(x + esp * r * f * math.cos(math.radians(k * 15)), y + r * f * math.sin(math.radians(k * 15))) for k in range(0, 7)]
        mid = []
        for i in range(len(pts) - 1):
            mid.append(pts[i]); mid.append(((pts[i][0] + pts[i + 1][0]) / 2 - r * 0.03, (pts[i][1] + pts[i + 1][1]) / 2 - r * 0.03))
        mid.append(pts[-1]); c.line(mid, col, 1.0, a)
def arana(c, x, y, s, a=255):
    for sg in (-1, 1):
        for k in range(4):
            c.line([(x, y), (x + sg * s * (0.6 + 0.1 * k), y - s * 0.5 + k * s * 0.3), (x + sg * s * (1.2 + 0.1 * k), y + s * (0.1 + 0.3 * k))], (26, 18, 36), 1.6, a)
    c.ell(x, y, s * 0.42, s * 0.5, (30, 20, 44), a); c.circ(x - s * 0.12, y - s * 0.4, s * 0.1, (190, 255, 60)); c.circ(x + s * 0.12, y - s * 0.4, s * 0.1, (190, 255, 60))
def lapida(c, x, yb, h, a=255):
    c.rect(x - h * 0.35, yb - h * 0.7, x + h * 0.35, yb, (70, 70, 88), a); c.ell(x, yb - h * 0.7, h * 0.35, h * 0.3, (70, 70, 88), a)
    c.rect(x - h * 0.05, yb - h * 0.9, x + h * 0.05, yb - h * 0.45, (200, 200, 215), a); c.rect(x - h * 0.17, yb - h * 0.78, x + h * 0.17, yb - h * 0.68, (200, 200, 215), a)
def vela(c, x, yb, h, a=255):
    c.rect(x - h * 0.13, yb - h * 0.8, x + h * 0.13, yb, (244, 240, 226), a); c.ell(x, yb - h * 0.95, h * 0.1, h * 0.2, (255, 190, 60), a); c.luz(x, yb - h * 0.95, h * 0.9, (255, 170, 50), 0.6)
def cempasuchil(c, x, y, r, a=255):
    for k in range(10):
        t = math.radians(k * 36); c.ell(x + r * 0.55 * math.cos(t), y + r * 0.55 * math.sin(t), r * 0.4, r * 0.4, (255, 150, 20) if k % 2 else (255, 178, 40), a)
    c.circ(x, y, r * 0.4, (255, 120, 10), a)
def calavera_azucar(c, x, y, r, col=(250, 246, 236), a=250):
    c.ell(x, y - r * 0.1, r * 0.8, r * 0.85, col, a); c.rect(x - r * 0.45, y + r * 0.45, x + r * 0.45, y + r * 0.95, col, a)
    c.circ(x - r * 0.33, y - r * 0.1, r * 0.25, (60, 30, 80)); c.circ(x + r * 0.33, y - r * 0.1, r * 0.25, (60, 30, 80))
    c.poly([(x, y + r * 0.1), (x - r * 0.1, y + r * 0.3), (x + r * 0.1, y + r * 0.3)], (60, 30, 80))
    flor(c, x - r * 0.33, y - r * 0.1, r * 0.2, (255, 110, 160), 5, (255, 210, 60)); flor(c, x + r * 0.33, y - r * 0.1, r * 0.2, (110, 200, 255), 5, (255, 210, 60))

# ---- candidatas
def lapiz(c, x, y, s, col=(255, 200, 40), rot=0, a=255):   # lapiz vertical de largo s (centro x, y)
    t = math.radians(rot); dx, dy = math.sin(t), -math.cos(t); px, py = -dy, dx; L = s / 2; w = s * 0.07
    def p(u, v): return (x + dx * u + px * v, y + dy * u + py * v)
    c.poly([p(-L, -w), p(L * 0.6, -w), p(L * 0.6, w), p(-L, w)], col, a)
    c.poly([p(L * 0.6, -w), p(L, 0), p(L * 0.6, w)], (240, 210, 170), a); c.poly([p(L * 0.88, -w * 0.3), p(L, 0), p(L * 0.88, w * 0.3)], (60, 50, 50), a)
    c.poly([p(-L, -w), p(-L * 0.85, -w), p(-L * 0.85, w), p(-L, w)], (240, 120, 150), a)
def libro(c, x, y, w, h, col, a=255):
    c.rect(x - w / 2, y - h / 2, x + w / 2, y + h / 2, osc(col, 0.7), a); c.rect(x - w / 2 + 2, y - h / 2 + 2, x + w / 2 - 2, y + h / 2 - 2, col, a)
    c.rect(x - w / 2 + w * 0.18, y - h * 0.22, x + w / 2 - w * 0.18, y - h * 0.1, (250, 240, 200), a)
def manzana(c, x, y, r, a=255):
    c.circ(x - r * 0.3, y, r * 0.7, (214, 40, 48), a); c.circ(x + r * 0.3, y, r * 0.7, (214, 40, 48), a)
    c.poly([(x, y - r * 0.6), (x + r * 0.5, y - r * 1.1), (x + r * 0.2, y - r * 0.5)], (60, 160, 70), a); c.rect(x - 1, y - r * 0.9, x + 1.2, y - r * 0.5, (90, 60, 30), a)
def birrete(c, x, y, s, a=255):
    c.poly([(x, y - s * 0.4), (x + s * 0.9, y - s * 0.05), (x, y + s * 0.3), (x - s * 0.9, y - s * 0.05)], (30, 30, 46), a)
    c.rect(x - s * 0.45, y + s * 0.15, x + s * 0.45, y + s * 0.5, (46, 46, 66), a); c.line([(x + s * 0.8, y - s * 0.02), (x + s * 0.8, y + s * 0.5)], (255, 200, 60), 1.4, a); c.circ(x + s * 0.8, y + s * 0.55, s * 0.08, (255, 200, 60), a)
def cruz_flores(c, x, y, h, a=255):
    c.rect(x - h * 0.06, y - h * 0.5, x + h * 0.06, y + h * 0.5, (120, 84, 52), a); c.rect(x - h * 0.3, y - h * 0.25, x + h * 0.3, y - h * 0.13, (120, 84, 52), a)
    cols = [(255, 120, 160), (255, 200, 60), (120, 200, 255), (250, 250, 250)]
    for i, (px, py) in enumerate([(0, -0.48), (0, -0.2), (0, 0.1), (0, 0.4), (-0.28, -0.19), (0.28, -0.19), (-0.15, -0.19), (0.15, -0.19)]):
        flor(c, x + px * h, y + py * h, h * 0.1, cols[i % 4], 5, (255, 220, 80), a)
def cohete(c, x, y, s, col=(255, 90, 80), rot=20, a=255):
    t = math.radians(rot); dx, dy = math.sin(t), -math.cos(t); px, py = -dy, dx
    def p(u, v): return (x + dx * u + px * v, y + dy * u + py * v)
    c.poly([p(-s * 0.5, -s * 0.1), p(s * 0.3, -s * 0.1), p(s * 0.3, s * 0.1), p(-s * 0.5, s * 0.1)], col, a)
    c.poly([p(s * 0.3, -s * 0.1), p(s * 0.55, 0), p(s * 0.3, s * 0.1)], (255, 230, 150), a)
    c.line([p(-s * 0.5, 0), p(-s * 0.9, 0)], (255, 200, 80), 1.5, 200)
def mariposa(c, x, y, s, col, a=240, rot=0):
    for sg in (-1, 1):
        c.ell(x + sg * s * 0.55, y - s * 0.3, s * 0.55, s * 0.42, col, a); c.ell(x + sg * s * 0.4, y + s * 0.35, s * 0.38, s * 0.3, osc(col, 0.85), a)
        c.circ(x + sg * s * 0.62, y - s * 0.32, s * 0.12, osc(col, 0.35), a)
    c.ell(x, y, s * 0.1, s * 0.45, (40, 28, 20), a)
def pluma(c, x, y, s, col, rot=0, a=240):
    t = math.radians(rot); dx, dy = math.sin(t), -math.cos(t); px, py = -dy, dx
    def p(u, v): return (x + dx * u + px * v, y + dy * u + py * v)
    c.poly([p(-s, 0), p(-s * 0.3, -s * 0.28), p(s * 0.5, -s * 0.2), p(s, 0), p(s * 0.5, s * 0.2), p(-s * 0.3, s * 0.28)], col, a)
    c.line([p(-s, 0), p(s * 0.9, 0)], clara(col, 0.5), 1.2, a)
def antifaz(c, x, y, s, col, a=250):
    c.poly([(x - s, y - s * 0.2), (x - s * 0.4, y - s * 0.45), (x, y - s * 0.3), (x + s * 0.4, y - s * 0.45), (x + s, y - s * 0.2), (x + s * 0.8, y + s * 0.3), (x + s * 0.3, y + s * 0.2), (x, y + s * 0.3), (x - s * 0.3, y + s * 0.2), (x - s * 0.8, y + s * 0.3)], col, a)
    c.ell(x - s * 0.45, y - s * 0.02, s * 0.2, s * 0.13, (20, 14, 30)); c.ell(x + s * 0.45, y - s * 0.02, s * 0.2, s * 0.13, (20, 14, 30))
    chispa(c, x, y - s * 0.55, s * 0.25, (255, 230, 120))
def palma(c, x, yb, h, a=255):
    c.line([(x, yb), (x - h * 0.05, yb - h * 0.45)], (110, 90, 40), 2.2, a)
    for k in range(-3, 4):
        t = math.radians(-90 + k * 22); l = h * 0.55
        c.line([(x - h * 0.05, yb - h * 0.45), (x - h * 0.05 + l * math.cos(t) * 0.5, yb - h * 0.45 + l * math.sin(t))], (96, 150, 70), 2.4, a)
def cruz_morada(c, x, y, h, a=255):
    c.rect(x - h * 0.07, y - h * 0.5, x + h * 0.07, y + h * 0.5, (112, 70, 150), a); c.rect(x - h * 0.3, y - h * 0.28, x + h * 0.3, y - h * 0.14, (112, 70, 150), a)
def flor_primavera(c, x, y, r, col, a=250): flor(c, x, y, r, col, 5, (255, 225, 90), a)
def rama_jacaranda(c, x, y, r, a=240):
    for k in range(6):
        t = math.radians(k * 60 + 20); c.circ(x + r * 0.5 * math.cos(t), y + r * 0.5 * math.sin(t), r * 0.28, (160, 110, 220), a)
    c.circ(x, y, r * 0.3, (190, 140, 240), a)
def cirio(c, x, yb, h, a=255): vela(c, x, yb, h, a)
def sombrero_charro(c, x, y, s, a=255):
    c.ell(x, y + s * 0.1, s * 1.0, s * 0.22, (60, 40, 30), a); c.poly([(x - s * 0.35, y + s * 0.05), (x - s * 0.25, y - s * 0.55), (x + s * 0.25, y - s * 0.55), (x + s * 0.35, y + s * 0.05)], (70, 48, 34), a)
    c.rect(x - s * 0.35, y - s * 0.1, x + s * 0.35, y + s * 0.02, (255, 210, 70), a)
def estrella_guia(c, x, y, r, col=(255, 214, 90)):
    for k in range(8):
        t = math.radians(-90 + k * 45); c.line([(x, y), (x + r * 1.6 * math.cos(t), y + r * 1.6 * math.sin(t))], col, 2.0, 200)
    c.luz(x, y, r * 3, col, 0.7); estrella(c, x, y, r, col, hondo=0.42)
def corona(c, x, y, s, col=(255, 210, 70), a=250):
    c.poly([(x - s, y + s * 0.5), (x - s, y - s * 0.4), (x - s * 0.5, y), (x, y - s * 0.6), (x + s * 0.5, y), (x + s, y - s * 0.4), (x + s, y + s * 0.5)], col, a)
    c.rect(x - s, y + s * 0.4, x + s, y + s * 0.6, osc(col, 0.8), a)
    for dx, cc in ((-0.6, (220, 50, 60)), (0, (60, 140, 255)), (0.6, (220, 50, 60))): c.circ(x + dx * s, y + s * 0.5, s * 0.1, cc, a)
