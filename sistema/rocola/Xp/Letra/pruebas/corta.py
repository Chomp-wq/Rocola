#!/usr/bin/env python3
"""Prueba corta sin datos de fuera (sonido hecho aqui mismo): el protocolo y el aguante. uso: python3 -I corta.py  -> BIEN o MAL"""
import os, subprocess, sys, tempfile, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from comun import PROG, protocolo
import numpy as np

MAL = []


def mira(nombre, ok, mas=''):
    print('%s %s %s' % ('bien' if ok else 'MAL ', nombre, mas), flush=True)
    if not ok:
        MAL.append(nombre)


def crudo(e, args=('--mide',)):
    r = subprocess.run([PROG, *args], input=e, capture_output=True, timeout=300)
    return r.returncode, r.stdout, r.stderr


def tono(seg, tasa=44100):
    """notas con armonicos y un poco de ruido: suena, pero no es voz"""
    t = np.arange(int(seg * tasa)) / tasa
    f = 220 * 2 ** ((t.astype(int) * 5 % 12) / 12)
    x = sum(np.sin(2 * np.pi * k * f * t) / k for k in (1, 2, 3))
    return (x * .15 + np.random.RandomState(1).randn(len(t)) * .01).astype('<f4')


V = [(1.0, 4.0, 'esta es la letra de una canción'), (4.0, 7.0, 'que no suena en ningún lado (Coro)'), (7.0, 9.5, 'x2 ♪ 20 de abril, ¡ay amor!')]
P = [len(v[2].split()) for v in V]


def forma(nombre, res, versos, usa=None):
    rc, cab, R, err = res
    ok = rc == 0 and cab is not None and len(R) == len(versos)
    ok = ok and all(k in cab for k in ('idioma', 'usa', 'seguridad', 'desfase', 'renglones', 'cpu', 'memoria', 'porque'))
    if ok:
        for (u, seg, t, fin), v in zip(R, versos):
            ok = ok and len(t) == len(v[2].split()) and all(b > a for a, b in zip(t, t[1:])) and (not t or fin > t[-1]) and all(np.isfinite(t + [fin]))
        if usa is not None:
            ok = ok and cab['usa'] == usa
    mira(nombre, ok, str(cab) if cab else '%d %s' % (rc, err.strip()[:200]))


rc, o, e = crudo(b'', ('--version',))
mira('version', rc == 0 and o.split()[0] == b'rocola-letra' and int(o.split()[1]) >= 1, o.decode().strip())
mira('sin argumentos sale con 2', crudo(b'', ())[0] == 2)
for tasa in (44100, 48000, 32000, 22050, 8000, 192000):
    forma('tono a %d Hz no se toca' % tasa, protocolo(tono(10, tasa), V, tasa=tasa), V, usa='0')
forma('MUESTRAS 0', protocolo(tono(10), V, muestras=0), V, usa='0')
forma('MUESTRAS de mas', protocolo(tono(10), V, muestras=10 ** 12), V)
forma('silencio', protocolo(np.zeros(441000), V), V, usa='0')
forma('sonido vacio', protocolo(np.zeros(0), V), V, usa='0')
forma('un segundo', protocolo(tono(1), V), V, usa='0')
x = tono(10)
x[::7] = np.nan
x[::11] = np.inf
forma('NaN e infinito', protocolo(x, V), V)
forma('ruido fuerte', protocolo(np.random.RandomState(2).randn(441000), V), V, usa='0')
forma('cero renglones', protocolo(tono(3), []), [], usa='0')
W = [(5.0, 2.0, 'fin antes del inicio'), (5.0, 2.0, 'fin antes del inicio'), (5.0, 9999.0, '♪'), (900.0, 901.0, 'fuera de la canción')]
forma('tiempos raros', protocolo(tono(12), W), W)
# dos o tres renglones a la misma hora se reparten el hueco sin empujar a los de despues
W = [(1.0, 1.0, 'que bonito es el cielo cuando sale la luna'), (1.0, 1.0, 'y las estrellas que caminan despacio'), (1.0, 3.0, 'por la orilla del mar'),
     (3.0, 4.5, 'dime que me quieres todavia corazon'), (4.5, 6.0, 'dime que no te vas a ir nunca'), (6.0, 7.5, 'porque sin ti no puedo vivir ni cantar')]
r = protocolo(np.zeros(441000), W)
forma('a la misma hora', r, W, usa='0')
H = [x[2][0] for x in r[2]]
mira('a la misma hora: en orden, dentro de su hueco y los demas en su hora', 1 == H[0] < H[1] < H[2] < 3 and H[3:] == [3.0, 4.5, 6.0], str(H))
forma('otro idioma', protocolo(tono(10), [(1, 5, 'je ne sais pas pourquoi tu es parti avec mon coeur'), (5, 9, 'dans la nuit je pense à toi mais tu ne reviens pas')]),
      [(1, 5, 'je ne sais pas pourquoi tu es parti avec mon coeur'), (5, 9, 'dans la nuit je pense à toi mais tu ne reviens pas')], usa='0')
for texto, idioma in (('CORAZON PARTIDO QUE NO PUEDO OLVIDAR', 'es'), ('(Coro) x2 ♪ 20 de abril', 'es'), ('I wanna know what love is', 'en'),
                      ('eu não sei porque você foi embora do meu coração', 'otro'), ('ich weiß nicht was soll es bedeuten', 'otro')):
    rc, cab, R, err = protocolo(tono(2), [(0.5, 1.5, texto)])
    mira('idioma ' + texto, rc == 0 and cab['idioma'] == idioma and len(R[0][2]) == len(texto.split()), cab and cab['idioma'])
forma('mas de 20 minutos', protocolo(np.zeros(8000 * 1201), V, tasa=8000), V, usa='0')
for nombre, e in (('encabezado malo', b'HOLA\n'), ('entrada vacia', b''), ('tasa imposible', b'LETRA1 5 0 0 100\n'),
                  ('letra cortada', b'LETRA1 44100 0 3 100\n1 2\thola\n'), ('renglon sin tabulador', b'LETRA1 44100 0 1 100\nhola\n'),
                  ('basura', bytes(range(256)) * 100)):
    rc, o, err = crudo(e)
    mira(nombre, rc not in (0, 2) and rc > 0 and o == b'' and err.count(b'\n') == 1, '%d %s' % (rc, err.decode(errors='replace').strip()[:80]))
# cortada a la mitad de una muestra
rc, o, err = crudo(b'LETRA1 44100 0 1 100\n1 2\thola\n' + tono(3).tobytes()[:100001])
mira('sonido cortado', rc == 0 and o.startswith(b'OK '))
# mult= dice con que se hicieron las cuentas; con lo ya oido no se hace ninguna: «-»
with tempfile.TemporaryDirectory() as d:
    env = {'ROCOLA_LETRA_OIDO': os.path.join(d, 'oido')}
    a, b = protocolo(tono(10), V, env=env), protocolo(tono(10), V, env=env)
    mira('mult con cuentas y sin ellas', a[1]['mult'] in ('dos', 'xop') and b[1]['mult'] == '-' and a[2] == b[2],
         '%s, %s' % (a[1]['mult'], b[1]['mult']))
# el tope de uso: el reloj de pared tiene que ser cerca del doble del procesador con USO 50
t = time.time()
rc, cab, R, err = protocolo(tono(20), [(1.0, 18.0, 'una canción que no está')], uso=50)
t = time.time() - t
mira('uso 50', rc == 0 and t > 1.6 * float(cab['cpu']), 'pared %.2f s, procesador %s s' % (t, cab and cab['cpu']))
print('MAL: ' + ', '.join(MAL) if MAL else 'BIEN')
sys.exit(1 if MAL else 0)
