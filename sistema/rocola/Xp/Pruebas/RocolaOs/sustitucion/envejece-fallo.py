#!/usr/bin/env python3
# (2-12-2026, N9) Pone el ultimo fallo de una pareja (columna 16 de rocola_spotify_pares.txt) 31 dias atras: la escena «fallo3» de prueba.sh lo usa para
# ver que, pasados 30 dias, se vuelve a preguntar por su pareja.
#   envejece-fallo.py TABLA ID_DE_SPOTIFY
import sys, time
f, id_ = sys.argv[1], sys.argv[2]
out = []
for l in open(f).read().split('\n'):
    c = l.split('\t')
    if len(c) >= 17 and c[3] == id_:
        c[15] = str(int(time.time()) - 31 * 86400)
    out.append('\t'.join(c))
open(f, 'w').write('\n'.join(out))
