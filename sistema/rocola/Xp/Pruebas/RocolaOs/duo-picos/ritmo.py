# ritmo.py CARPETA...: con lo que apunto mide.py (sched_switch), cuanto trabajan los nucleos 0 y 1 cada ms alrededor de cada cambio de cancion: la rocola y rocola-letra (la IA), sin
# el dibujo por programa. Por cancion: el trabajo, la calma (mediana de las decimas de segundo), la decima mas cargada, cuantas veces sube de golpe (mas de 30 puntos de una decima
# a la siguiente) y el vaiven (desviacion entre ventanas de 20 ms). Todo en % de un nucleo. POST=segundos despues del cambio (40). Al final, la media de cada grupo (R-base1, R-base2 -> R-base)
import sys, re, json, subprocess, os
import numpy as np
PERF = os.environ.get('PERF', 'perf'); POST = float(os.environ.get('POST', '40'))
R = re.compile(r'\[(\d+)\]\s+([\d.]+): prev_comm=.*? next_comm=(.*?) next_pid=(\d+)')
DENTRO = ('RocolaOs:', 'Rocola:', 'rocola-letra', 'audio (', 'sonido-')   # (y los hilos que la rocola ya tenia al empezar: hilos.json)
def carga(S):
    f = S + '/carga.npz'
    if os.path.exists(f): z = np.load(f); return z['b'], float(z['t0'])
    p = subprocess.Popen([PERF, 'script', '-i', S + '/perf.data', '-F', 'cpu,time,trace'], stdout=subprocess.PIPE, stderr=subprocess.DEVNULL, text=True, errors='replace')
    va = {}; tr = []; suyos = set(json.load(open(S + '/hilos.json')))
    for l in p.stdout:
        a = R.search(l)
        if not a: continue
        c, t = int(a[1]), float(a[2])
        if c in va and (va[c][2] in suyos or va[c][1].startswith(DENTRO)) and not va[c][1].startswith('llvmpipe'): tr.append((va[c][0], t, 1 if va[c][1].startswith('rocola-letra') else 2 if va[c][1].startswith('RocolaOs:letra_') else 0))
        va[c] = (t, a[3], int(a[4]))
    if not tr: sys.exit('sin datos en ' + S + ': falta PERF=/ruta/perf?')
    t0 = min(x[0] for x in tr); b = np.zeros((3, int((max(x[1] for x in tr) - t0) * 1000) + 2))   # (0 lo demas, 1 la IA, 2 el hilo letra_alinea)
    for a, z, q in tr:
        i, j = (a - t0) * 1000, (z - t0) * 1000
        while i < j: s = min(j, int(i) + 1); b[q, int(i)] += s - i; i = s if s > i else i + 1e-6
    np.savez(f, b=b, t0=t0); return b, t0
def vent(b, w): n = len(b) // w; return b[:n * w].reshape(n, w).mean(1)
if __name__ == '__main__':
    tot = {}
    for S in sys.argv[1:]:
        b, t0 = carga(S); print(S)
        for te, q in json.load(open(S + '/ev.json')):
            i = int((te - t0) * 1000) + 1000; v = b[:, i:i + int(POST * 1000)]
            if 'None' in q or v.shape[1] < POST * 900: continue
            t = v.sum(0); v100 = vent(t, 100); calma = np.median(v100); sube = np.diff(v100)
            r = dict(trabajo=t.sum(), ia=v[1].sum(), letra=v[2].sum(), calma=calma * 100, mayor=v100.max() * 100, letra_mayor=vent(v[2], 100).max() * 100, cargados=(v100 > calma + .3).sum() * .1, golpes=int((sube > .3).sum()), vaiven=np.std(vent(t, 20)) * 100)
            tot.setdefault(re.sub(r'\d+$', '', os.path.basename(S.rstrip('/'))), []).append(r); print('  %-24s' % q[:24], ' '.join('%s %.0f' % x for x in r.items()))
    for k, l in tot.items(): print(k, len(l), 'canciones:', ' '.join('%s %.1f' % (x, float(np.mean([r[x] for r in l]))) for x in l[0]))
