#!/usr/bin/env python3
# junta_miniaturas.py CARPETA: (la 55, PG; el banco) las miniaturas IGUALES byte a byte quedan como un solo archivo con varios nombres (enlaces duros).
# La biblioteca del banco tiene unos 413 contenidos distintos para 8 433 discos y la miniatura se nombra por la ruta de la portada: sin juntarlas, la base
# con todas ocupa ~1,3 GB; juntas, lo de los contenidos distintos. La rocola no lo nota (lee y escribe por nombre: escribe a «.tmp.» y renombra).
# Solo toca los .png/.jpg terminados con mas de 10 s (los que el calentador acaba de escribir se juntan en la siguiente vuelta).
import hashlib, os, sys, time
d = sys.argv[1]; ahora = time.time(); vistos = {}; juntados = 0; ahorro = 0
for n in sorted(os.listdir(d)):
    if ".tmp." in n or not (n.endswith(".png") or n.endswith(".jpg")): continue
    p = os.path.join(d, n)
    try: st = os.stat(p)
    except OSError: continue
    if ahora - st.st_mtime < 10: continue
    with open(p, "rb") as f: h = hashlib.sha1(f.read()).hexdigest() + ":%d" % st.st_size
    q = vistos.get(h)
    if q is None: vistos[h] = (p, st.st_ino); continue
    if q[1] == st.st_ino: continue
    t = p + ".junta"
    try: os.link(q[0], t); os.replace(t, p); juntados += 1; ahorro += st.st_size
    except OSError:
        try: os.unlink(t)
        except OSError: pass
print("miniaturas: %d contenidos distintos, %d juntadas ahora (%.0f MB menos)" % (len(vistos), juntados, ahorro / 1048576.0))
