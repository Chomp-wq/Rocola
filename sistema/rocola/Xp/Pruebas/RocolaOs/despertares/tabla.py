#!/usr/bin/env python3
# tabla.py resumen DIR NOMBRE [TRAMOS...] | compara DIR A B : de cada sesion (DIR/NOMBRE/{muestras.tsv,tramos.txt}) por tramo: despertares/s (voluntarios y totales) y
# procesador (ms por segundo de un nucleo = % de un nucleo x10; y s de procesador por minuto) por hilo (nombre) y en total; y los bytes leidos del disco.
import sys, os, collections, statistics
MARGEN = 10.0   # los primeros segundos de cada tramo no cuentan (lo que viene del tramo anterior)
def lee(d):
    tr = []
    for l in open(os.path.join(d, "tramos.txt")):
        l = l.strip()
        if l: t, n = l.split(":", 1); tr.append((float(t), n))
    hil = collections.defaultdict(dict); proc = []; tick = 100
    for l in open(os.path.join(d, "muestras.tsv")):
        c = l.rstrip("\n").split("\t")
        if l.startswith("# tick"): tick = int(l.split("=")[1]); continue
        if c[0] == "P": proc.append((float(c[1]), int(c[2]), int(c[3]), int(c[4]))); continue
        hil[c[1]][float(c[0])] = (c[2], int(c[3]), int(c[4]), int(c[5]) + int(c[6]))
    return tr, hil, proc, tick
def tramo_de(tr, nombre):
    for i, (t, n) in enumerate(tr):
        if n == nombre: return t + MARGEN, tr[i + 1][0]
def cuenta(d, nombre):
    tr, hil, proc, tick = lee(d); a, b = tramo_de(tr, nombre); dur = b - a
    por = collections.defaultdict(lambda: [0, 0, 0, 0])   # comm -> vol, total, cpu ticks, hilos
    for tid, m in hil.items():
        ts = sorted(t for t in m if a <= t <= b)
        if len(ts) < 2: continue
        x, y = m[ts[0]], m[ts[-1]]
        p = por[y[0]]; p[0] += y[1] - x[1]; p[1] += (y[1] - x[1]) + (y[2] - x[2]); p[2] += y[3] - x[3]; p[3] += 1
    ps = sorted(t for t, *_ in proc if a <= t <= b); pa = [r for r in proc if r[0] == ps[0]][0]; pb = [r for r in proc if r[0] == ps[-1]][0]
    tot = (pb[1] - pa[1]) / tick; dt = pb[0] - pa[0]
    return por, dur, tot, dt, (pb[2] - pa[2]), (pb[3] - pa[3]), tick
def resumen(d, nombre, tramos):
    for tn in tramos:
        por, dur, tot, dt, rch, rb, tick = cuenta(os.path.join(d, nombre), tn)
        v = sum(p[0] for p in por.values()) / dur; w = sum(p[1] for p in por.values()) / dur
        print("== %s / %s (%.0f s): despertares %.1f/s (con los no voluntarios %.1f/s), procesador %.2f s por minuto (%.1f %% de un nucleo), leido %d KB (disco %d KB)" %
              (nombre, tn, dur, v, w, tot / dt * 60, tot / dt * 100, rch / 1024, rb / 1024))
        for c, p in sorted(por.items(), key=lambda kv: -kv[1][1])[:14]:
            print("   %-22s %2d hilo(s)  %6.2f desp/s  %6.2f/s tot  %6.1f ms/s de procesador" % (c, p[3], p[0] / dur, p[1] / dur, p[2] / tick * 1000 / dur))
def compara(d, a, b, tramos):
    for tn in tramos:
        r = []
        for n in (a, b):
            por, dur, tot, dt, rch, rb, tick = cuenta(os.path.join(d, n), tn); r.append((por, dur, tot, dt, tick, rb))
        print("== %s: %s -> %s" % (tn, a, b))
        for k, (por, dur, tot, dt, tick, rb) in zip((a, b), r):
            print("   %-28s despertares %6.1f/s   procesador %5.2f s/min   disco %d KB" % (k, sum(p[0] for p in por.values()) / dur, tot / dt * 60, rb / 1024))
        cs = set(r[0][0]) | set(r[1][0])
        for c in sorted(cs, key=lambda c: -max(r[0][0].get(c, [0, 0])[0] / r[0][1], r[1][0].get(c, [0, 0])[0] / r[1][1])):
            x = r[0][0].get(c, [0, 0, 0, 0]); y = r[1][0].get(c, [0, 0, 0, 0])
            xa, ya = x[0] / r[0][1], y[0] / r[1][1]
            if max(xa, ya) < 0.3: continue
            print("   %-22s %7.2f -> %7.2f desp/s    %6.1f -> %6.1f ms/s" % (c, xa, ya, x[2] / r[0][4] * 1000 / r[0][1], y[2] / r[1][4] * 1000 / r[1][1]))
TR = ["atraccion", "pared", "reposo_musica"]
if sys.argv[1] == "resumen": resumen(sys.argv[2], sys.argv[3], sys.argv[4:] or TR)
else: compara(sys.argv[2], sys.argv[3], sys.argv[4], sys.argv[5:] or TR)
