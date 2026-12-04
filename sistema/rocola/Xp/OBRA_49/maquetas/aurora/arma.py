#!/usr/bin/env python3
# Arma las imagenes de la pagina index.html a partir de las capturas de la parte «suave-capturas» y «suave-extra» de
# Pruebas/RocolaOs/aurora-vibra/prueba.sh (la rocola entera fuera de pantalla, de noche, con musica inventada).
#   python3 arma.py CARPETA_DE_CAPTURAS/suave
# Escribe en esta carpeta: reposo-K.jpg (1024x768 entera), recorte-K.jpg (un trozo de la aurora a 1920x1080, ampliado 2,5 veces),
# buscador-K.jpg y muertos-K.jpg (1024x768) para K = 0 (Como hoy), 1 (Suave) y 2 (Muy suave).
import os, sys
from PIL import Image

src = sys.argv[1]
aqui = os.path.dirname(os.path.abspath(__file__))
caja = (300, 420, 700, 700)  # un trozo del filo y las lineas de la aurora a 1920x1080 (400 x 280)

def guarda(im, nombre):
    im.convert("RGB").save(os.path.join(aqui, nombre), "JPEG", quality=86, optimize=True)

for k in (0, 1, 2):
    p = os.path.join(src, "reposo-1024x768-%d.png" % k)
    if os.path.exists(p):
        guarda(Image.open(p), "reposo-%d.jpg" % k)
    p = os.path.join(src, "reposo-1920x1080-%d.png" % k)
    if os.path.exists(p):
        c = Image.open(p).crop(caja)
        guarda(c.resize((int(c.width * 2.5), int(c.height * 2.5)), Image.LANCZOS), "recorte-%d.jpg" % k)
    for n in ("buscador", "muertos"):
        p = os.path.join(src, "%s-1024x768-%d.png" % (n, k))
        if os.path.exists(p):
            guarda(Image.open(p), "%s-%d.jpg" % (n, k))
print("listo")
