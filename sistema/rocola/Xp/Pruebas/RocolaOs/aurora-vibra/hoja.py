#!/usr/bin/env python3
# hoja.py CAPTURAS MAQUETA_CAPS SALIDA_DIR: las hojas de capturas para comparar la maqueta G (fus_*.png, 1066x800) con la rocola con G (1024x768) y, de
# pareja, la aurora de XP de la misma escena. Requiere pillow. Lo que la maqueta no tiene se deja en blanco.
import sys, os
from PIL import Image, ImageDraw

cap, maq, out = sys.argv[1:4]
os.makedirs(out, exist_ok=True)
W, H = 512, 384


def carga(p):
    return Image.open(p).convert("RGB").resize((W, H), Image.LANCZOS) if p and os.path.exists(p) else None


def hoja(nombre, filas, cols):
    hh = 20
    im = Image.new("RGB", (W * len(cols), (H + hh) * len(filas)), (16, 16, 24))
    d = ImageDraw.Draw(im)
    for i, (tit, fila) in enumerate(filas):
        for j, p in enumerate(fila):
            y = (H + hh) * i
            d.text((6 + W * j, y + 4), "%s | %s" % (tit, cols[j]), fill=(255, 255, 255))
            t = carga(p)
            if t is not None:
                im.paste(t, (W * j, y + hh))
    im.save(os.path.join(out, nombre))


def e(n):
    return os.path.join(cap, n)


def m(n):
    return os.path.join(maq, n)


C = ["maqueta G", "rocola con G", "rocola con la aurora de XP"]
hoja("hoja_noche_dia.png", [
    ("pared noche (recien tocada)", [m("fus_pared_noche.png"), e("pared-noche-g.png"), e("pared-noche-xp.png")]),
    ("pared noche (quieta)", [m("fus_pared_noche.png"), e("pared2-noche-g.png"), e("pared2-noche-xp.png")]),
    ("reposo con letra noche", [m("fus_reposo_noche.png"), e("reposo-noche-g.png"), e("reposo-noche-xp.png")]),
    ("escaparate noche", [m("fus_esc_noche.png"), e("escaparate-esc-noche-g.png"), e("escaparate-esc-noche-xp.png")]),
    ("pared dia (quieta)", [None, e("pared2-dia-g.png"), e("pared2-dia-xp.png")]),
    ("reposo con letra dia", [None, e("reposo-dia-g.png"), e("reposo-dia-xp.png")]),
    ("escaparate dia", [m("fus_esc_dia.png"), e("escaparate-esc-dia-g.png"), e("escaparate-esc-dia-xp.png")]),
], C)
hoja("hoja_fiestas.png", [
    ("pared Muertos (quieta)", [m("fus_pared_muertos.png"), e("pared2-muertos-g.png"), e("pared2-muertos-xp.png")]),
    ("reposo Muertos", [None, e("reposo-muertos-g.png"), e("reposo-muertos-xp.png")]),
    ("escaparate Muertos", [None, e("escaparate-esc-muertos-g.png"), e("escaparate-esc-muertos-xp.png")]),
    ("pared Navidad (quieta)", [m("fus_pared_navidad.png"), e("pared2-navidad-g.png"), e("pared2-navidad-xp.png")]),
    ("reposo Navidad", [None, e("reposo-navidad-g.png"), e("reposo-navidad-xp.png")]),
    ("escaparate Navidad", [None, e("escaparate-esc-navidad-g.png"), e("escaparate-esc-navidad-xp.png")]),
], C)
hoja("hoja_lluvia.png", [
    ("lluvia de noche, escaparate (piso mojado)", [None, e("piso-escaparate-1.png"), e("piso-escaparate-0.png")]),
    ("lluvia de noche, reposo", [None, e("piso-reposo-1.png"), e("piso-reposo-0.png")]),
], C)
print("hojas en", out)
