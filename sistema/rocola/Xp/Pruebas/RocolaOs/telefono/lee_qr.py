#!/usr/bin/env python3
# lee_qr.py ARCHIVO: lee con OpenCV (un lector que no es el nuestro) los QR que escribe `--prueba-telefono` en ROCOLA_TELEFONO_QR
# (por cada texto: su base64 en una linea y despues el dibujo, una linea por fila con «#» para lo oscuro y «.» para lo claro) y escribe «LEIDOS MAL».
import sys, base64
import cv2, numpy as np

OSCURO = set("#")
bloques = []
actual = None
for l in open(sys.argv[1], encoding="utf-8").read().split("\n"):
    if l == "":
        continue
    if set(l) <= set(".#") and actual is not None:
        actual.append(l)
    else:
        try:
            texto = base64.b64decode(l, validate=True).decode()
        except Exception:
            continue
        actual = []
        bloques.append((texto, actual))
ok = mal = 0
det = cv2.QRCodeDetector()
for texto, filas in bloques:
    if not filas:
        continue
    w = max(len(f) for f in filas)
    m = np.full((len(filas), w), 255, np.uint8)
    for y, f in enumerate(filas):
        for x, c in enumerate(f):
            if c in OSCURO:
                m[y, x] = 0
    img = cv2.resize(m, (w * 8, len(filas) * 8), interpolation=cv2.INTER_NEAREST)
    t, _, _ = det.detectAndDecode(img)
    if t == texto:
        ok += 1
    else:
        mal += 1
print(ok, mal)
