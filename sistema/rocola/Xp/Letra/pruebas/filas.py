#!/usr/bin/env python3
"""EL ULTIMO PEDAZO DE 0 A 7 CUADROS (ahi hubo un error: con una sola fila suelta se usaban los pares equivocados; no movia horas, pero la voz salia distinta
en el ultimo cuadro), contra otro rocola-letra, sin datos de fuera. Los dos compilados con `--features pruebas`. uso: python3 -I filas.py ANTES [AHORA]
La misma cuenta, sin otro programa, esta en `cargo test` (src/ent16.rs)."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from comun import PROG
from raro import compara, sonido
import numpy as np

if __name__ == '__main__':
    if len(sys.argv) < 2:
        raise SystemExit(__doc__)
    R = np.random.RandomState(5)
    C = []
    for base in (0, 96, 192, 384):
        for q in range(8):
            n = (base + q) * 1024 + R.randint(1, 1000)
            d = n / 44100
            C.append(('base %d + %d cuadros' % (base, q), sonido('tono', n, R), [(0.05, max(d - .05, .1), 'canta la letra de esta cancion')], '48'[q % 2]))
    sys.exit(compara('filas', C, sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else PROG))
