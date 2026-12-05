#!/usr/bin/env python3
# biblioteca.py DATOS0 DESTINO N: copia los datos de partida y arma N discos, cada uno con sus MP3 y su portada (folder.jpg de 500x500 con formas al azar)
import os, random, shutil, sys
from PIL import Image, ImageDraw
d0, dst, n = sys.argv[1], sys.argv[2], int(sys.argv[3])
shutil.copytree(d0, dst)
src = os.path.join(d0, "musica", "Los Ejemplos", "Disco Uno")
mp3 = [f for f in os.listdir(src) if f.endswith(".mp3")]
r = random.Random(49)
for i in range(n):
    carpeta = os.path.join(dst, "musica", "Artista %02d - Disco %02d" % (i, i)); os.makedirs(carpeta)
    for f in mp3: shutil.copy(os.path.join(src, f), carpeta)
    im = Image.new("RGB", (500, 500), tuple(r.randrange(256) for _ in range(3))); g = ImageDraw.Draw(im)
    for _ in range(40):
        x0, x1 = sorted((r.randrange(500), r.randrange(500))); y0, y1 = sorted((r.randrange(500), r.randrange(500)))
        g.ellipse([x0, y0, x1, y1], fill=tuple(r.randrange(256) for _ in range(3)))
    im.save(os.path.join(carpeta, "folder.jpg"), quality=80)
