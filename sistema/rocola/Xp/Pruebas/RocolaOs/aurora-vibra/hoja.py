#!/usr/bin/env python3
# hoja.py CAPTURAS MAQUETA_CAPS SALIDA_DIR: la hoja de capturas que compara la maqueta G (fus_*.png, 1066x800) con la rocola (1024x768) y, de pareja,
# la aurora de XP (aurora_vibra=0) de la misma escena. Requiere pillow.
import sys, os
from PIL import Image, ImageDraw

cap, maq, out = sys.argv[1:4]
os.makedirs(out, exist_ok=True)
W, H = 512, 384


def carga(p):
    return Image.open(p).convert("RGB").resize((W, H), Image.LANCZOS) if os.path.exists(p) else None


def hoja(nombre, filas, cols):
    hh = 24
    im = Image.new("RGB", (W * len(cols), (H + hh) * len(filas)), (16, 16, 24))
    d = ImageDraw.Draw(im)
    for j, c in enumerate(cols):
        d.text((6 + W * j, 6), c, fill=(255, 255, 255))
    for i, fila in enumerate(filas):
        for j, p in enumerate(fila):
            t = carga(p)
            if t is not None:
                im.paste(t, (W * j, hh * (i + 1) + H * i))
    im.save(os.path.join(out, nombre))


def e(n):
    return os.path.join(cap, n)


def m(n):
    return os.path.join(maq, n)


hoja("hoja_aurora_g.png", [
    [m("fus_pared_noche.png"), e("pared-noche-g.png"), e("pared-noche-xp.png")],
    [m("fus_reposo_noche.png"), e("reposo-noche-g.png"), e("reposo-noche-xp.png")],
    [m("fus_esc_noche.png"), e("escaparate-esc-noche-g.png"), e("escaparate-esc-noche-xp.png")],
], ["maqueta G", "rocola con G", "rocola con la aurora de XP"])
hoja("hoja_horas.png", [
    [e("pared-noche-g.png"), e("pared-tarde-g.png"), e("pared-dia-g.png")],
    [e("reposo-noche-g.png"), e("reposo-tarde-g.png"), e("reposo-dia-g.png")],
], ["noche 21:00", "tarde 17:30", "dia 13:00"])
hoja("hoja_fiestas.png", [
    [m("fus_pared_muertos.png"), e("pared-muertos-g.png"), e("pared-muertos-xp.png")],
    [m("fus_pared_navidad.png"), e("pared-navidad-g.png"), e("pared-navidad-xp.png")],
    [e("reposo-muertos-g.png"), e("reposo-navidad-g.png"), e("escaparate-esc-navidad-g.png")],
], ["maqueta G", "rocola con G", "rocola con la aurora de XP (la ultima fila: reposo Muertos, reposo Navidad, escaparate Navidad)"])
print("hojas en", out)
