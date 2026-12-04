import sys
from PIL import Image
from lib import *

CAP = "cap/"
OUT = sys.argv[1] if len(sys.argv) > 1 else "out/"


def cero(img):
    """la franja de abajo a 0:00 (la captura es de 0:01): barra vacia y reloj nuevo"""
    # barra: se pisa el tramo lleno con un trozo de la pista vacia (x 600..)
    parche = img.crop((620, 734, 620 + 90, 760))
    for x in range(108, 300, 90):
        img.paste(parche, (x, 734))
    img.paste(img.crop((880, 712, 990, 732)), (880, 736))     # el reloj, tapado con el fondo de arriba
    return img


def pon_reloj(img, t="0:00 / 0:31"):
    L = Lienzo(img)
    L.texto(986, 744, t, 15, (255, 255, 255), True, "rm")
    # la cabecita de la barra, apagada al principio
    L.circulo(113, 746, 4, fill=(200, 255, 220, 230))
    return L.listo()


def aviso(img, x=262, y=722, con_fondo=False):
    L = Lienzo(img)
    L.anillo(x + 8, y, 7, (120, 235, 170), 2.2, ang=35)
    L.texto(x + 22, y, "Cargando de Spotify…", 16, (150, 235, 185), False, "lm", 235)
    return L.listo()


def franja(src, dst, con_aviso):
    img = Image.open(CAP + src).convert("RGB")
    img = pon_reloj(cero(img))
    if con_aviso:
        img = aviso(img)
    guarda(img, OUT + dst)


if __name__ == "__main__":
    import os
    os.makedirs(OUT, exist_ok=True)
    franja("hoy-pedida.png", "t-buscador-sin.jpg", False)
    franja("hoy-pedida.png", "t-buscador-con.jpg", True)
    franja("hoy-pared-suena.png", "t-pared-sin.jpg", False)
    franja("hoy-pared-suena.png", "t-pared-con.jpg", True)
