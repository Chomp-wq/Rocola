#!/usr/bin/env python3
# rampa.py SONADO.raw N PERIODO TASA FRECUENCIA: la prueba de la rampa tras un corte de la tarjeta (paquete S1 del 1-12-2026). El motor fingio un corte
# justo antes de mezclar el periodo N (ROCOLA_SN_FINGE_XRUN=N): ese periodo debe entrar con 441 cuadros de media curva de coseno. Se ajusta un seno
# puro a lo que sono ANTES del periodo y DESPUES de la rampa (el tono es constante) y se compara lo que sono en los 441 cuadros con el seno por la curva
# y con el seno solo. Dice:
#   AMP_ANTES, AMP_DESPUES   la amplitud del seno ajustada antes y despues (iguales: lo demas no cambio)
#   ERR_RAMPA, ERR_SIN       el error eficaz relativo a la amplitud contra «seno por la curva» y contra «seno sin curva»
#   PRIMERO                  el valor absoluto del primer cuadro del periodo (relativo a la amplitud: cero)
#   ERR_FUERA                el error eficaz relativo fuera de la rampa (de 20 000 a 200 cuadros antes y de 200 a 20 000 despues): ceros
import sys
import numpy as np
ruta, n, per, tasa, f = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), int(sys.argv[4]), float(sys.argv[5])
b = open(ruta, 'rb').read()
d = np.frombuffer(b[: len(b) // 8 * 8], dtype='<i4').reshape(-1, 2).astype(np.float64) / 2.0 ** 31
x = d[:, 0]
ini = n * per
R = 441
t = np.arange(len(x)) / tasa


def ajusta(a, z):
    m = np.stack([np.sin(2 * np.pi * f * t[a:z]), np.cos(2 * np.pi * f * t[a:z])], 1)
    c, *_ = np.linalg.lstsq(m, x[a:z], rcond=None)
    return c


c1 = ajusta(ini - 20000, ini - 200)
c2 = ajusta(ini + R + 200, ini + R + 20000)
print("AMP_ANTES %.6f" % np.hypot(*c1))
print("AMP_DESPUES %.6f" % np.hypot(*c2))
pred = c1[0] * np.sin(2 * np.pi * f * t) + c1[1] * np.cos(2 * np.pi * f * t)
A = np.hypot(*c1)
i = np.arange(R)
g = 0.5 * (1 - np.cos(np.pi * i / R))
seg = x[ini:ini + R]
print("ERR_RAMPA %.6f" % (np.sqrt(np.mean((seg - pred[ini:ini + R] * g) ** 2)) / A))
print("ERR_SIN %.6f" % (np.sqrt(np.mean((seg - pred[ini:ini + R]) ** 2)) / A))
print("PRIMERO %.6f" % (abs(x[ini]) / A))
fuera = np.r_[ini - 20000:ini - 200, ini + R + 200:ini + R + 20000]
print("ERR_FUERA %.6f" % (np.sqrt(np.mean((x[fuera] - pred[fuera]) ** 2)) / A))
