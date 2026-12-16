#!/usr/bin/env python3
# ¿Sale el aviso del bar? Cuenta en cada captura los puntos del dorado del borde del aviso (233,196,106, con tolerancia) y compara la corrida
# ENCENDIDA con la APAGADA: encendida debe tener al menos una captura con bastante mas dorado que cualquiera de la apagada.
# Imprime la mejor captura de cada una (la que se copia como captura del informe).
#   python3 dorado.py CARPETA_ENCENDIDA CARPETA_APAGADA
import glob, os, sys
from PIL import Image

def dorado(ruta):
    im = Image.open(ruta).convert("RGB")
    n = 0
    for r, g, b in im.getdata():
        if abs(r - 233) < 26 and abs(g - 196) < 26 and abs(b - 106) < 34:
            n += 1
    return n

def mejor(carpeta):
    caps = sorted(glob.glob(os.path.join(carpeta, "c*.png")))
    if not caps:
        return None, 0
    v = [(dorado(c), c) for c in caps]
    n, c = max(v)
    return c, n

ce, ne = mejor(sys.argv[1])
ca, na = mejor(sys.argv[2])
print("  encendido: %s (%d puntos dorados); apagado: %s (%d)" % (ce and os.path.basename(ce), ne, ca and os.path.basename(ca), na))
with open(os.path.join(sys.argv[1], "mejor.txt"), "w") as f:
    f.write("%s\n" % ce)
sys.exit(0 if ce and ne > na + 400 else 1)
