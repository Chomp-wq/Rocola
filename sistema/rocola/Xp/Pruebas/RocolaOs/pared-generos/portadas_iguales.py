#!/usr/bin/env python3
# (14-12-2026, la 55, PP) LAS PORTADAS DE LAS CASILLAS DE DOS CAPTURAS DE LA PARED, PUNTO POR PUNTO: la escena pubpaq de prueba.sh con dos programas.
# Una captura entera no sale igual dos veces (el cielo de detras se mueve con el reloj); lo de dentro de cada portada (la imagen y su pastilla) si.
# Solo a 1280x1024 (la rejilla de 6 x 3 casillas del monitor del bar: portadas de 136 x 190 cada 208 x 261 puntos desde 51, 148); sin la casilla
# elegida (la 0: crece y brilla) ni la fila de arriba (la estrella pasa por encima). Sale con 0 si las 12 portadas de las filas 2 y 3 son iguales.
#   portadas_iguales.py A.png B.png
import sys
from PIL import Image
a, b = (Image.open(x).convert('RGB') for x in sys.argv[1:3])
if a.size != (1280, 1024) or b.size != (1280, 1024):
    print('solo 1280x1024 (%s y %s)' % (a.size, b.size)); sys.exit(2)
malas = 0; puntos = 0
for r in (1, 2):
    for c in range(6):
        x0, y0 = 51 + 208 * c + 3, 148 + 261 * r + 3
        caja = (x0, y0, x0 + 136 - 6, y0 + 190 - 6)
        pa, pb = a.crop(caja).tobytes(), b.crop(caja).tobytes()
        d = sum(1 for i in range(0, len(pa), 3) if pa[i:i + 3] != pb[i:i + 3])
        puntos += len(pa) // 3
        if d: malas += 1; print('casilla %d,%d: %d puntos distintos' % (r, c, d))
print('portadas: %d de 12 iguales (%d puntos comparados)' % (12 - malas, puntos))
sys.exit(0 if malas == 0 else 1)
