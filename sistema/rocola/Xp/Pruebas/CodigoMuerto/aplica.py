#!/usr/bin/env python3
# aplica.py QUITAR.tsv [clases...]: quita del programa las lineas de quitar.tsv (solo lineas enteras; los demas bytes no se tocan) y pone al dia
# RocolaOs/GANCHOS.tsv (los ganchos que se van con su codigo se borran; los demas, a su linea nueva). Sin clases: todas.
import sys, os, re, collections
XP = os.path.abspath(os.path.join(os.path.dirname(os.path.realpath(__file__)), '../..'))   # sistema/rocola/Xp
filas = [l.rstrip('\n').split('\t') for l in open(sys.argv[1], encoding='utf-8')]
clases = set(sys.argv[2:])
por = collections.defaultdict(list)
for f in filas:
    if clases and f[3] not in clases: continue
    por[f[0]].append((int(f[1]), int(f[2]), f[3], f[4]))
def partes(b):
    ls = b.split(b'\n'); out = []
    for i, l in enumerate(ls):
        if i == len(ls) - 1:
            if l != b'': out.append(l)
        else: out.append(l + b'\n')
    return out
mapa = {}          # archivo -> {linea vieja: linea nueva o None}
quitadas_tot = 0; simb = 0
for rel, rs in sorted(por.items()):
    p = os.path.join(XP, rel); ls = partes(open(p, 'rb').read())
    fuera = [False] * len(ls)
    for a, b, _, _ in rs:
        for k in range(a - 1, b): fuera[k] = True
    simb += len(rs)
    # los renglones en blanco que quedarian dobles
    def blanca(k): return ls[k].strip() == b''
    k = 0
    while k < len(ls):
        if fuera[k]:
            a = k
            while k < len(ls) and fuera[k]: k += 1
            p0 = a - 1
            while p0 >= 0 and fuera[p0]: p0 -= 1
            n0 = k
            if p0 >= 0 and n0 < len(ls):
                if blanca(p0) and (blanca(n0) or ls[n0].strip().startswith(b'}')): fuera[p0] = True
                elif blanca(n0) and ls[p0].strip().endswith(b'{'): fuera[n0] = True
        else: k += 1
    m = {}; n = 0
    for i in range(len(ls)):
        if fuera[i]: m[i + 1] = None
        else: n += 1; m[i + 1] = n
    mapa[rel] = m
    quitadas_tot += sum(fuera)
    open(p, 'wb').write(b''.join(l for i, l in enumerate(ls) if not fuera[i]))
# el manifiesto de los ganchos
man = os.path.join(XP, 'RocolaOs', 'GANCHOS.tsv')
sal = []; idos = []; movidos = 0
for l in open(man, encoding='utf-8', newline=''):
    t = l[:-1] if l.endswith('\n') else l
    if not t or t.startswith('#'): sal.append(l); continue
    c = t.split('\t')
    if len(c) == 5 and c[1] in mapa:
        nueva = mapa[c[1]].get(int(c[2]), int(c[2]))
        if nueva is None: idos.append(c[0]); continue
        if nueva != int(c[2]): movidos += 1; c[2] = str(nueva); l = '\t'.join(c) + '\n'
    sal.append(l)
open(man, 'w', encoding='utf-8', newline='').write(''.join(sal))
print('archivos %d, simbolos %d, lineas quitadas %d; ganchos que se fueron con su codigo: %s; ganchos que cambiaron de linea: %d' % (len(por), simb, quitadas_tot, idos or 'ninguno', movidos))
