#!/usr/bin/env python3
"""Que filas.py y raro.py no digan BIEN sin haber comparado nada, con un rocola-letra de mentira (no hace falta compilar). uso: python3 -I marca.py"""
import io, os, subprocess, sys, tempfile
from contextlib import redirect_stdout
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from raro import compara
import numpy as np

# contesta el protocolo y guarda lo que se le diga: GUARDA = que archivos (lp, voz, los dos o ninguno), LP y VOZ = sus numeros
# (n = las veces que ya se corrio), RC = el codigo con que sale
MENTIRA = '''#!%s
import os, sys, array
sys.stdin.buffer.read()
nan, inf = float('nan'), float('inf')
cuenta = sys.argv[0] + '.veces'
n = os.path.getsize(cuenta) if os.path.exists(cuenta) else 0
open(cuenta, 'ab').write(b'.')
f = os.environ['ROCOLA_LETRA_LP_GUARDA']
for que, s, v in (('lp', '', [%s]), ('voz', '.voz', [%s])):
    if que in '%s':
        array.array('f', v).tofile(open(f + s, 'wb'))
print('OK usa=0')
sys.exit(%d)
'''


def mentira(d, nombre, guarda, lp='-1.0, -2.0', voz='0.5, 0.25', rc=0):
    f = os.path.join(d, nombre)
    with open(f, 'w') as h:
        h.write(MENTIRA % (sys.executable, lp, voz, guarda, rc))
    os.chmod(f, 0o755)
    return f


MAL = []
with tempfile.TemporaryDirectory() as d:
    con, sin = mentira(d, 'con', 'lp voz'), mentira(d, 'sin', '')
    caso = [('corto', np.zeros(100, '<f4'), [], '4')]
    for nombre, a, b, sale in (
            ('los dos guardan lo mismo: BIEN', con, con, 0),
            ('ninguno guarda (sin --features pruebas)', sin, sin, 1),
            ('solo guarda uno', con, sin, 1),
            ('sin probabilidades', mentira(d, 'v', 'voz'), mentira(d, 'v2', 'voz'), 1),
            ('sin voz', mentira(d, 'p', 'lp'), mentira(d, 'p2', 'lp'), 1),
            ('NaN de un solo lado', con, mentira(d, 'nan', 'lp voz', '-1.0, nan'), 1),
            ('infinito en toda la voz de un lado', con, mentira(d, 'iv', 'lp voz', voz='inf, inf'), 1),
            ('infinito en todas las probabilidades de un lado', con, mentira(d, 'il', 'lp voz', 'inf, inf'), 1),
            ('infinito en el de antes', mentira(d, 'ia', 'lp voz', voz='inf, inf'), con, 1),
            ('+inf contra -inf', mentira(d, 'mas', 'lp voz', voz='inf, inf'), mentira(d, 'menos', 'lp voz', voz='-inf, -inf'), 1),
            ('-inf en las probabilidades de un lado', mentira(d, 'pf', 'lp voz', '-5.0, -1.0'), mentira(d, 'pm', 'lp voz', '-inf, -1.0'), 1),
            ('probabilidades 100 contra 200', mentira(d, 'c1', 'lp voz', '100.0, -1.0'), mentira(d, 'c2', 'lp voz', '200.0, -1.0'), 1),
            ('los dos salen con codigo 3', mentira(d, 'r', 'lp voz', rc=3), mentira(d, 'r2', 'lp voz', rc=3), 1),
            ('a 128 bits no da lo mismo dos veces', con, mentira(d, 'dos', 'lp voz', '-1.0 - n * 1e-3, -2.0'), 1)):
        o = io.StringIO()
        with redirect_stdout(o):
            r = compara(nombre, caso, a, b)
        print('%s %s -> %s' % ('bien' if r == sale else 'MAL ', nombre, o.getvalue().strip().splitlines()[-1]))
        if r != sale:
            MAL.append(nombre)
# instrucciones.py sin ejecutable: tampoco puede decir «NINGUNA»
r = subprocess.run([sys.executable, '-I', os.path.join(os.path.dirname(os.path.abspath(__file__)), 'instrucciones.py'), '/no/existe'], capture_output=True, text=True)
ok = r.returncode == 1 and 'NINGUNA' not in r.stdout and r.stdout.startswith('MAL')
print('%s instrucciones.py sin ejecutable -> %s' % ('bien' if ok else 'MAL ', r.stdout.strip()))
if not ok:
    MAL.append('instrucciones sin ejecutable')
print('MAL: ' + ', '.join(MAL) if MAL else 'BIEN')
sys.exit(1 if MAL else 0)
