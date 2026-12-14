#!/usr/bin/env python3
# EL GUION DE LA MEDIDA DE DESPERTARES (la 55, encargo DW): tres estados de la rocola, cada uno de L segundos, siempre iguales.
#   plan.py MUSICA [ARR_S] [TRAMO_S]  -> tres lineas: ROCOLA_PULSA, los tramos («segundo:nombre») y el segundo en que acaba todo
# Tramos:  arranque | atraccion (sin tocar nada: el escaparate) | pared (sin musica; una pulsacion que no cambia nada cada 5 s: que no pase a la atraccion)
#          | reposo_musica (con una cancion sonando y sin tocar nada: el cielo entero) | fin
# Reusa las piezas de ../memoria/pulsa.py como ../banco/tramos.py.
import importlib.util, io, os, random, sys, contextlib
musica = sys.argv[1]
ARR = float(sys.argv[2]) if len(sys.argv) > 2 else 150.0
L = float(sys.argv[3]) if len(sys.argv) > 3 else 180.0
aqui = os.path.dirname(os.path.abspath(__file__))
sys.argv = ["pulsa.py", musica, "1"]
spec = importlib.util.spec_from_file_location("pulsa", os.path.join(aqui, "..", "memoria", "pulsa.py"))
P = importlib.util.module_from_spec(spec)
with contextlib.redirect_stdout(io.StringIO()):
    spec.loader.exec_module(P)
P.ev.clear(); P.r = random.Random(55)
ev = P.ev
def pon(t, vk): ev.append((t, vk))
def veces(t, n, vk, paso):
    for i in range(n): pon(t + i * paso, vk)
    return t + n * paso
tramos = []
def tramo(t, n): tramos.append((t, n))
t = ARR
tramo(0, "arranque")
tramo(t, "atraccion"); t += L
# la pared callada: se despierta con una tecla y se sigue con una pulsacion que no cambia nada cada 5 s (sin musica)
pon(t, "40"); pon(t + 1, "38"); t += 3
tramo(t, "pared")
for i in range(int(L / 5)): pon(t + 5 * i, "40" if i % 2 == 0 else "38")
t += L
# la musica: cuatro canciones de la biblioteca pedidas por el buscador (como ../banco/tramos.py)
for i in range(2): pon(t + i * 0.6, "67")
t += 1.7
pon(t, "27+38"); t += 1.5
t = P.escribe(t, "otra") + 3.5
t = veces(t, 12, "39", 0.15) + 0.4
pon(t, "39"); t += 0.6
pon(t, "13"); t += 2.5
for i in range(4):
    pon(t, "13"); t += 1.6
    if i < 3: pon(t, "40"); t += 0.8
pon(t, "27"); pon(t + 1.5, "27+38"); t += 4.0
t += 10
tramo(t, "reposo_musica"); t += L
tramo(t, "fin")
print(",".join("%.2f:%s" % (x, vk) for x, vk in sorted(ev, key=lambda e: e[0])))
print(",".join("%.1f:%s" % (x, n) for x, n in tramos))
print("%.0f" % t)
