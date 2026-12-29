#!/usr/bin/env python3
"""SONIDO RARO, contra otro rocola-letra (el de antes de tocar las redes), sin datos de fuera. Los dos compilados con `--features pruebas` (guardan las
probabilidades). uso: python3 -I raro.py ANTES [AHORA] [semilla]  -> BIEN o MAL. Mira que las horas sean las mismas, que las probabilidades cambien muy
poco, que los dos acaben con codigo 0 y que a 128 bits AHORA (o el de aqui), corrido dos veces, de lo mismo."""
import os, sys, tempfile
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from comun import PROG, protocolo
import numpy as np

# (las probabilidades: con las cuentas en enteros de 16 bits cambian como mucho milesimas; la voz separada, menos)
PROB, VOZ = 0.01, 1e-3


def sonido(clase, n, R):
    t = np.arange(n) / 44100
    x = sum(np.sin(2 * np.pi * k * 220 * t) / k for k in (1, 2, 3, 5)) * .2 * (np.sin(2 * np.pi * 3 * t) > -.3) + R.randn(n) * .02
    if clase == 'silencio': x = x * 0
    elif clase == 'ruido': x = R.randn(n) * .3
    elif clase == 'cuadrada': x = np.sign(x)
    elif clase == 'continua': x = x * 0 + .5
    elif clase == 'impulso': x = x * 0; x[n // 2:n // 2 + 1] = 1
    elif clase == 'chico': x = x * 1e-5
    elif clase == 'enorme': x = x * 50
    return x.astype('<f4')


def corre(prog, x, versos, ancho, carpeta, mas=None):
    f = os.path.join(carpeta, 'lp')
    for s in ('', '.voz'):
        if os.path.exists(f + s):
            os.remove(f + s)
    c, cab, R, err = protocolo(x, versos, prog=prog, env={'ROCOLA_LETRA_ANCHO': ancho, 'ROCOLA_LETRA_LP_GUARDA': f, **(mas or {})})
    g = lambda s: np.fromfile(f + s, '<f4') if os.path.exists(f + s) else np.zeros(0, '<f4')
    return c, [(u, t, fin) for u, _, t, fin in R], g(''), g('.voz')


def dif(a, b, prob):
    if len(a) != len(b):
        return 9.0
    if not len(a):
        return 0.0
    # (se mira en los numeros crudos, antes del exp: exp(-inf) es 0 y el infinito desaparecia)
    # (NaN o infinito de un solo lado, o de distinta clase: restandolos salia NaN o «todo infinito» y decia BIEN)
    fin = np.isfinite(a)
    if (fin != np.isfinite(b)).any() or not np.array_equal(a[~fin], b[~fin], equal_nan=True):
        return 9.0
    a, b = a[fin].astype(float), b[fin].astype(float)
    if prob:
        a, b = np.exp(a), np.exp(b)   # (en 64 bits: en 32, 100 y 200 se desbordaban los dos y daba 0)
    d = np.abs(a - b)
    return float(d.max(initial=0.0)) if np.isfinite(d).all() else 9.0


def compara(nombre, casos, antes, ahora):
    mal, mp, mv = 0, 0.0, 0.0
    hubo_p = hubo_v = 0   # casos en que los DOS programas guardaron algun numero de verdad que comparar (los de menos de 3 cuadros no traen probabilidades)
    with tempfile.TemporaryDirectory() as tmp:
        for que, x, versos, ancho in casos:
            a, b = corre(antes, x, versos, ancho, tmp), corre(ahora, x, versos, ancho, tmp)
            otra = corre(ahora, x, versos, ancho, tmp) if ancho == '4' else b
            doble = otra[:2] == b[:2] and all(np.array_equal(otra[i], b[i], equal_nan=True) for i in (2, 3))
            dp, dv = dif(a[2], b[2], True), dif(a[3], b[3], False)
            mp, mv = max(mp, dp), max(mv, dv)
            hubo_p += bool(np.isfinite(a[2]).any() and np.isfinite(b[2]).any())
            hubo_v += bool(np.isfinite(a[3]).any() and np.isfinite(b[3]).any())
            if a[0] or b[0] or a[1] != b[1] or dp > PROB or dv > VOZ or not doble:
                mal += 1
                print('MAL ', que, 'codigo', a[0], b[0], 'horas iguales', a[1] == b[1], 'prob %.4f voz %.2g' % (dp, dv), '' if doble else 'DOS VECES DISTINTO', flush=True)
    print('%s: %d casos, prob max %.5f, voz max %.2g' % (nombre, len(casos), mp, mv))
    if not (hubo_p and hubo_v):   # (sin la marca no guardan nada: comparar dos listas vacias daba 0 y BIEN)
        print('MAL: no hubo %s que comparar (compila los dos con --features pruebas)' % ('probabilidades' if not hubo_p else 'voz'))
        return 1
    print('BIEN' if not mal else 'MAL %d' % mal)
    return 1 if mal else 0


def casos(semilla):
    R = np.random.RandomState(semilla)
    C = []
    for i, (clase, seg) in enumerate([(c, s) for c, s in zip(
            ['tono', 'silencio', 'ruido', 'cuadrada', 'continua', 'impulso', 'chico', 'enorme', 'tono', 'tono', 'tono', 'ruido'],
            [9.0, 4.0, 5.0, 3.0, 3.0, 3.0, 4.0, 4.0, 1.05, 1.7, 13.0, 27.0])]):
        x = sonido(clase, int(seg * 44100) + R.randint(0, 1500), R)
        v = [(0.05, max(seg / 2, .2), 'canta la letra de esta cancion'), (seg / 2, seg, 'and then we sing it again tonight')]
        C.append(('%s %.2f s' % (clase, seg), x, v, '48'[i % 2]))
    return C


if __name__ == '__main__':
    if len(sys.argv) < 2:
        raise SystemExit(__doc__)
    antes, ahora = sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else PROG
    sys.exit(compara('raro', casos(int(sys.argv[3]) if len(sys.argv) > 3 else 100), antes, ahora))
