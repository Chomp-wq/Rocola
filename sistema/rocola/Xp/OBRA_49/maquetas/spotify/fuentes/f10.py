import sys, os
from PIL import Image
from lib import *

CAP = "cap/"
OUT = sys.argv[1] if len(sys.argv) > 1 else "out/"
XS = (524, 767)
YS = (152, 247, 342, 437, 532)
CW, CH = 234, 86
AMBAR = (255, 206, 120)


def caja(col, fila):
    return (XS[col], YS[fila], CW, CH)


def encabezado(img, texto, quita_cuenta=True):
    """la linea de arriba a la derecha del buscador (donde dice «13 resultados»): se repinta con el aviso"""
    if quita_cuenta:
        # se tapa «N resultados» con un trozo de la barra sin texto (a su izquierda)
        img.paste(img.crop((560, 33, 800, 63)), (760, 33))
    L = Lienzo(img)
    L.texto(978, 48, texto, 14, AMBAR, True, "rm")
    return L.listo()


def spotify_apagadas(img, cartas):
    """A: las tarjetas de Spotify se quedan en su sitio, atenuadas y con la marquita; no se pueden elegir"""
    for (c, f) in cartas:
        apaga(img, caja(c, f), 0.40, 0.75)
    L = Lienzo(img)
    for (c, f) in cartas:
        x, y, w, h = caja(c, f)
        L.spotify(x + w - 20, y + 20, 9)
        L.circulo(x + w - 20, y + 20, 9, fill=(10, 14, 28, 120))   # velo sobre la marquita: tambien apagada
        L.spotify(x + w - 20, y + 20, 7)
    return L.listo()


def aviso_chico(img, x, y, w, texto="Spotify no está disponible ahora"):
    """la tira de aviso (sobre fondo oscuro), con la marquita atenuada"""
    L = Lienzo(img)
    L.rect(x, y, w, 26, fill=(60, 40, 12, 215), outline=(210, 150, 60, 255), r=13, ancho=1)
    L.texto(x + 14, y + 13, "⚠", 14, AMBAR, True, "lm")
    L.texto(x + 34, y + 13, texto, 13, (255, 232, 190), True, "lm")
    return L.listo()


def portada_tuya(L, x, y):
    """la portada de una cancion tuya sin caratula (como las de XP): cuadro azul violeta con disco claro"""
    L.rect(x + 8, y + 10, 66, 66, fill=(58, 66, 150, 255), r=4)
    L.circulo(x + 41, y + 43, 26, fill=(222, 226, 245, 255))
    L.circulo(x + 41, y + 43, 4, fill=(58, 66, 150, 255))


def tarjeta_tuya_encima(img, c, f, titulo, sub):
    """repinta una tarjeta como CANCION tuya (para el ejemplo con musica mezclada)"""
    x, y, w, h = caja(c, f)
    L = Lienzo(img)
    L.rect(x, y, w, h, fill=(17, 24, 56, 255), outline=(40, 56, 120, 255), r=8)
    portada_tuya(L, x, y)
    L.texto(x + 86, y + 26, "CANCIÓN", 10, (130, 235, 175), True, "lm")
    L.texto(x + 86, y + 46, titulo, 14, (255, 255, 255), True, "lm")
    L.texto(x + 86, y + 66, sub, 10, (170, 182, 220), False, "lm")
    return L.listo()


TUYAS = [(0, 1, "Cancion 1", "Los Ejemplos · Tu musica"), (1, 3, "Cancion 2", "Los Ejemplos · Tu musica"), (0, 4, "Cancion 3", "Los Ejemplos · Tu musica")]


def mezcla(img):
    for c, f, t, s in TUYAS:
        img = tarjeta_tuya_encima(img, c, f, t, s)
    return img


def toast_hoy(img):
    L = Lienzo(img)
    L.rect(596, 83, 404, 62, fill=(46, 30, 10, 235), outline=(215, 150, 55, 255), r=10, ancho=2)
    L.circulo(630, 114, 17, outline=(240, 170, 70, 255), ancho=2)
    L.texto(630, 114, "!", 22, (240, 170, 70), True, "mm")
    L.texto(662, 104, "Espera un momento y", 17, (255, 236, 205), True, "lm")
    L.texto(662, 126, "vuelve a intentarlo", 17, (255, 236, 205), True, "lm")
    return L.listo()


def buscador_A(img):
    todas = [(c, f) for c in (0, 1) for f in range(5) if not any(c == t[0] and f == t[1] for t in TUYAS)]
    img = spotify_apagadas(img, todas)
    return encabezado(img, "Spotify no disponible ahora", True)


def buscador_B(img, vacio):
    out = vacio.copy()
    cel = [(0, 0), (1, 0), (0, 1)]
    for (c, f, t, s), (c2, f2) in zip(TUYAS, cel):
        x, y, w, h = caja(c, f)
        out.paste(img.crop((x, y, x + w, y + h)), caja(c2, f2)[:2])
    # el borde de la barra de desplazamiento y el resto del fondo ya son los de la captura vacia
    L = Lienzo(out)
    L.rect(44, 28, 700, 40, fill=(17, 24, 56, 255))
    L.texto(80, 49, "inventad", 26, (255, 255, 255), True, "lm"); L.rect(213, 36, 2, 26, fill=(120, 150, 255, 255))
    out = L.listo()
    return encabezado(out, "Solo tu música · Spotify no disponible ahora", True)


def aviso_pared(img, x=800, y=62):
    L = Lienzo(img)
    L.rect(x, y, 214, 28, fill=(60, 40, 12, 225), outline=(210, 150, 60, 255), r=14)
    L.texto(x + 14, y + 14, "⚠", 14, AMBAR, True, "lm")
    L.texto(x + 34, y + 14, "Spotify no disponible", 13, (255, 232, 190), True, "lm")
    return L.listo()


def pared_A(img):
    """A: la casilla dorada y los discos de Spotify se quedan en su sitio, apagados"""
    img = img.copy()
    apaga(img, (18, 92, 162, 192), 0.45, 0.8)
    apaga(img, (180, 112, 310, 247), 0.5, 0.7)
    apaga(img, (540, 106, 140, 175), 0.45, 0.8)
    return aviso_pared(img)


def pared_B(img):
    """B: solo tus discos: sin dorado ni discos de Spotify (aqui, el disco tuyo del artista); el aviso es chico"""
    img = img.copy()
    L = Lienzo(img)
    # la casilla de arriba a la izquierda: tu disco (sin dorado); se repinta encima de la dorada
    L.rect(14, 88, 170, 190, fill=(14, 22, 52, 255), r=8)
    L.rect(20, 94, 158, 158, fill=(58, 66, 150, 255), r=4, outline=(255, 255, 255, 255), ancho=3)
    L.circulo(99, 173, 52, fill=(222, 226, 245, 255)); L.circulo(99, 173, 7, fill=(58, 66, 150, 255))
    L.rect(40, 214, 118, 28, fill=(10, 16, 40, 235), r=14); L.texto(99, 228, "1 cancion", 14, (255, 255, 255), True, "mm")
    L.texto(99, 266, "Primer Disco", 13, (205, 215, 245), True, "mm")
    L.rect(182, 112, 308, 247, fill=(14, 22, 52, 255), outline=(120, 140, 200, 255), r=12)
    L.rect(196, 126, 70, 70, fill=(58, 66, 150, 255), r=4)
    L.texto(284, 140, "Primer Disco", 20, (255, 255, 255), True, "lm")
    L.texto(284, 164, "Otra Banda", 14, (190, 200, 235), False, "lm")
    L.texto(284, 182, "1 cancion · 2:30", 12, (150, 162, 205), False, "lm")
    L.texto(198, 218, "ALGUNAS DE ESTE DISCO", 11, (150, 162, 205), True, "lm")
    L.texto(198, 243, "1", 12, (120, 235, 170), True, "lm"); L.texto(226, 243, "04 Cancion Lejana 2", 16, (255, 255, 255), True, "lm")
    L.circulo(206, 335, 8, fill=(80, 215, 130, 255)); L.texto(226, 335, "Entrar para ver la 1", 14, (200, 215, 245), True, "lm")
    img = L.listo()
    # el disco de Spotify de la derecha se quita (el cielo de la captura sin el, copiado de al lado)
    img.paste(Image.open(CAP + "hoy-pared-artista.png").convert("RGB").crop((505, 106, 690, 290)), (505, 106))
    L = Lienzo(img)
    L.rect(800, 62, 214, 28, fill=(60, 40, 12, 225), outline=(210, 150, 60, 255), r=14)
    L.texto(814, 76, "Solo tu música", 13, (255, 232, 190), True, "lm")
    return L.listo()


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    sp = Image.open(CAP + "hoy-buscador-spotify.png").convert("RGB")
    vacio = Image.open("cap2/S-vacia-0.png").convert("RGB")
    mz = mezcla(sp.copy())
    guarda(mz, OUT + "hoy-10-buscador.jpg")
    guarda(toast_hoy(Image.open(CAP + "hoy-sinsoloist-aviso.png").convert("RGB")), OUT + "hoy-10-pedir.jpg")
    guarda(buscador_A(mz.copy()), OUT + "prop-10A-buscador.jpg")
    guarda(buscador_B(mz, vacio), OUT + "prop-10B-buscador.jpg")
    pw = Image.open(CAP + "hoy-dorado-pared.png").convert("RGB")
    guarda(pw, OUT + "hoy-10-pared.jpg")
    guarda(pared_A(pw), OUT + "prop-10A-pared.jpg")
    guarda(pared_B(pw), OUT + "prop-10B-pared.jpg")
