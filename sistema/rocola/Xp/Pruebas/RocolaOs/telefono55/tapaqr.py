#!/usr/bin/env python3
# Tapa el QR de enlazar en una captura de Ctrl+F3 antes de copiarla al informe: el QR lleva una llave (de prueba, pero las llaves no van a las capturas).
# Busca el cuadro blanco del QR (el mayor bloque de puntos blancos puros en la ventana) y lo cubre con gris con la leyenda «QR tapado».
#   python3 tapaqr.py ENTRADA.png SALIDA.png      (sale 0 si encontro y tapo un QR o si no habia ninguno; 1 si no pudo leer)
import sys
from PIL import Image, ImageDraw

im = Image.open(sys.argv[1]).convert("RGB")
w, h = im.size
px = im.load()
# filas y columnas con mucho blanco puro (el QR tiene borde blanco y mas de 150 px de lado; las estrellas y letras no llegan a 60 puntos en un renglon)
cols = [x for x in range(w) if sum(1 for y in range(h) if px[x, y] == (255, 255, 255)) >= 60]
filas = []
if cols:
    a, b = min(cols), max(cols)
    filas = [y for y in range(h) if sum(1 for x in range(a, b + 1) if px[x, y] == (255, 255, 255)) >= (b - a) * 0.3]
if filas and cols:
    x0, x1, y0, y1 = min(cols), max(cols), min(filas), max(filas)
    m = 6
    d = ImageDraw.Draw(im)
    d.rectangle([x0 - m, y0 - m, x1 + m, y1 + m], fill=(70, 76, 96))
    d.text((x0 + 8, (y0 + y1) // 2 - 6), "QR tapado (llave de prueba)", fill=(230, 230, 240))
im.save(sys.argv[2])
