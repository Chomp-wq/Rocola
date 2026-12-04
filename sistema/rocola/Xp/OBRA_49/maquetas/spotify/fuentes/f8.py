import sys, os
from PIL import Image
from lib import *

CAP = "cap2/"
OUT = sys.argv[1] if len(sys.argv) > 1 else "out/"
FILA = (22, 28, 62)
BORDE = (44, 58, 118)
VERDE = (29, 185, 84)
TEAL = (42, 94, 92)
TIT = (255, 255, 255)
ART = (170, 182, 220)
CAB = (150, 162, 205)


def fila(L, x, y, w, h, titulo, artista, spot, px=15, veces=None):
    L.rect(x, y, w, h, fill=FILA + (255,), outline=BORDE + (255,), r=7)
    s = h - 18
    ix, iy = x + 12, y + 9
    if spot:
        L.rect(ix, iy, s, s, fill=(20, 60, 36, 255), r=5)
        L.spotify(ix + s / 2, iy + s / 2, s / 2 - 2)
    else:
        L.rect(ix, iy, s, s, fill=TEAL + (255,), r=5)
        L.texto(ix + s / 2, iy + s / 2, "♪", int(s * 0.85), (235, 245, 245), True, "mm")
    L.texto(x + 44, y + h / 2, titulo, px, TIT, True, "lm")
    L.texto(x + w - 12, y + h / 2, artista, px - 3, ART, True, "rm")


def tapa_cuerpo(img):
    """quita los cinco renglones de hoy (se repintan): se deja la cabecera"""
    L = Lienzo(img)
    L.rect(20, 410, 464, 232, fill=None)
    return L


def base_vacia(img):
    # el hueco bajo el teclado sin renglones: un trozo del cielo de la misma captura vacia, no hace falta (se pintan encima)
    return img


def cabecera(L):
    L.texto(24, 400, "LO MÁS PEDIDO DE LA SEMANA", 11, CAB, True, "lm")
    L.linea([(250, 400), (478, 400)], BORDE + (255,), 1)


def semana_A(img):
    """A: una sola lista; las de Spotify llevan la marquita en el lugar de la notita"""
    L = Lienzo(img); cabecera(L)
    datos = [("05 Navidad Sin Ti", "Los Bukis", 0), ("Cancion Inventada 6", "Los Inventados", 1), ("02 Amor Eterno", "Juan Gabriel", 0),
             ("Otra Tonada 2", "Los Inventados", 1), ("01 La Puerta Negra", "Los Tigres del Norte", 0)]
    for k, (t, a, s) in enumerate(datos):
        fila(L, 24, 416 + 44 * k, 454, 40, t, a, s)
    return L.listo()


def semana_B(img):
    """B: tus canciones y, aparte, una division «EN SPOTIFY» con las de Spotify (renglones un poco mas bajos para que quepan)"""
    L = Lienzo(img); cabecera(L)
    tu = [("05 Navidad Sin Ti", "Los Bukis"), ("02 Amor Eterno", "Juan Gabriel"), ("01 La Puerta Negra", "Los Tigres del Norte")]
    for k, (t, a) in enumerate(tu):
        fila(L, 24, 414 + 38 * k, 454, 35, t, a, False, 14)
    y = 414 + 38 * 3
    L.texto(26, y + 10, "EN SPOTIFY", 11, CAB, True, "lm")
    L.linea([(100, y + 10), (478, y + 10)], BORDE + (255,), 1)
    sp = [("Cancion Inventada 6", "Los Inventados"), ("Otra Tonada 2", "Los Inventados")]
    for k, (t, a) in enumerate(sp):
        fila(L, 24, y + 21 + 38 * k, 454, 35, t, a, True, 14)
    return L.listo()


def vacia_frase(img):
    L = Lienzo(img)
    L.texto(24, 400, "LO MÁS PEDIDO DE LA SEMANA", 11, CAB, True, "lm")
    L.linea([(250, 400), (478, 400)], BORDE + (255,), 1)
    L.texto(24, 430, "Todavía nadie ha pedido canciones esta semana.", 14, (127, 141, 189), False, "lm")
    L.texto(24, 454, "Escribe arriba lo que quieras escuchar.", 14, (127, 141, 189), False, "lm")
    return L.listo()


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    h = Image.open(CAP + "S-semana-0.png").convert("RGB")
    guarda(h, OUT + "hoy-semana.jpg")
    guarda(semana_A(Image.open(CAP + "S-vacia-0.png").convert("RGB")), OUT + "prop-semana-A.jpg")
    guarda(semana_B(Image.open(CAP + "S-vacia-0.png").convert("RGB")), OUT + "prop-semana-B.jpg")
    v = Image.open(CAP + "S-vacia-0.png").convert("RGB")
    guarda(v, OUT + "hoy-semana-vacia.jpg")
    guarda(vacia_frase(v.copy()), OUT + "prop-semana-vacia-frase.jpg")
