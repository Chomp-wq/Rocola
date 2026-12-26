#!/usr/bin/env python3
"""Con letra de verdad. uso: python3 -I lrclib.py LETRAS.json   ({cancion: [{d: segundos, s: letra sincronizada}]}, como la da
lrclib.net/api/search?track_name=..&artist_name=..; las letras no se guardan en el repositorio).
Se mide contra las palabras marcadas a mano, casando las de la letra con las de las marcas."""
import difflib, json, os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from comun import *


def renglones(s):
    R = []
    for l in s.splitlines():
        m = re.match(r'((?:\[\d+:\d+(?:\.\d+)?\])+)(.*)', l)
        if m:
            for a, b in re.findall(r'\[(\d+):(\d+(?:\.\d+)?)\]', m[1]):
                R.append((int(a) * 60 + float(b), m[2].strip()))
    R.sort()
    return [(t, R[i + 1][0] if i + 1 < len(R) else t + 8, x) for i, (t, x) in enumerate(R) if x]


D = json.load(open(sys.argv[1]))
limpia = lambda w: re.sub(r'\W', '', w.lower())
for b, idi, LL, _ in canciones():
    if not D.get(b):
        continue
    x = audio(b)
    L = min(D[b], key=lambda q: abs((q['d'] or 0) - len(x) / 44100))
    V = renglones(L['s'])
    rc, cab, R, err = protocolo(x, V)
    ref = [(limpia(w), t) for l, a, _ in LL for w, t in zip(l, a)]
    mias = [(limpia(w), t, r[0], lr) for r, (ini, fin, s) in zip(R, V) for lr, (w, t) in enumerate(zip(s.split(), r[2]))]
    hoy = []
    for ini, fin, s in V:
        n = len(s.split())
        hoy += [ini + (min(fin, ini + .5 * n + 2) - ini) * k / n for k in range(n)]
    ok = oh = tot = 0
    dif = []
    for a, m, n in difflib.SequenceMatcher(None, [r[0] for r in ref], [m[0] for m in mias], autojunk=False).get_matching_blocks():
        for k in range(n):
            t = ref[a + k][1]
            w = mias[m + k]
            tot += 1
            ok += abs((w[1] if w[2] else hoy[m + k]) - t) <= .3
            oh += abs(hoy[m + k] - t) <= .3
            dif.append(hoy[m + k] - t)
    print('%-34s %s dur %.0f/%.0f | palabras casadas %d de %d | a 0,3 s: a ojo %.1f, ahora %.1f | la letra iba %+.2f s | %s' % (
        b[:34], idi, L['d'], len(x) / 44100, tot, len(ref), 100 * oh / max(tot, 1), 100 * ok / max(tot, 1), np.median(dif) if dif else 0,
        ' '.join('%s=%s' % (k, cab[k]) for k in ('usa', 'desfase', 'renglones', 'porque'))))
