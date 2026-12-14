#!/usr/bin/env python3
# EL GUION DE UN MONEDERO DE VERDAD (la 55, SP; paso 3 de las monedas): para evdev.py. Una placa de botones (el aparato 0) donde pasa todo a la vez:
#   - pulsos de MONEDA (KEY_C 46) de 20 a 100 ms, una moneda cada 150 a 400 ms (con rachas de 3 a 6 seguidas y pausas de 1 a 3 s entre ellas),
#   - flechas (KEY_DOWN 108, KEY_UP 103, KEY_RIGHT 106, KEY_LEFT 105) mantenidas de 0,3 a 2 s CON la repeticion del nucleo (a los 250 ms y cada 33 ms)
#     mientras caen las monedas, y toques del ROJO (KEY_ESC 1) de 40 a 120 ms,
#   - y, cada tanto, un aparato aparte (@1, el teclado del dueno) con teclas sueltas.
# Los eventos van todos con su hora en una sola lista ordenada (evdev.py manda cada accion en su hora), asi se solapan como en la placa.
# Escribe el guion en la salida estandar y, en la salida de errores, las monedas que puso («monedas=N»).
#   monedero.py SEGUNDOS [SEMILLA] [EMPIEZA]
import random, sys
dur = float(sys.argv[1]); semilla = int(sys.argv[2]) if len(sys.argv) > 2 else 55; t0 = float(sys.argv[3]) if len(sys.argv) > 3 else 7.0
r = random.Random(semilla)
ev = []   # (segundos, texto)
def add(t, txt): ev.append((round(t, 4), txt))
COIN, ROJO = 46, 1
flechas = [108, 103, 106, 105]
# las monedas
t = t0; monedas = 0
while t < t0 + dur - 3:
    for _ in range(r.randint(3, 6)):
        d = r.uniform(0.020, 0.100)
        add(t, 'down %d' % COIN); add(t + d, 'up %d' % COIN); monedas += 1
        t += d + r.uniform(0.150, 0.400)
    t += r.uniform(1.0, 3.0)
# las flechas mantenidas con la repeticion del nucleo, y el rojo
t = t0 + 0.5
while t < t0 + dur - 3:
    k = r.choice(flechas); mant = r.uniform(0.3, 2.0)
    add(t, 'down %d' % k)
    x = t + 0.25
    while x < t + mant: add(x, 'rep %d' % k); x += 0.033
    add(t + mant, 'up %d' % k)
    t += mant + r.uniform(0.2, 1.0)
    if r.random() < 0.4:
        d = r.uniform(0.040, 0.120); add(t, 'down %d' % ROJO); add(t + d, 'up %d' % ROJO); t += d + r.uniform(0.2, 0.6)
# el teclado del dueno (aparato 1): una letra suelta de vez en cuando
t = t0 + 1.0
while t < t0 + dur - 3:
    k = r.choice([30, 48, 32, 18]); d = r.uniform(0.05, 0.12)
    add(t, 'down %d @1' % k); add(t + d, 'up %d @1' % k); t += r.uniform(2.0, 5.0)
ev.sort(key=lambda e: e[0])
for s, txt in ev: print('%.4f %s' % (s, txt))
sys.stderr.write('monedas=%d\n' % monedas)
