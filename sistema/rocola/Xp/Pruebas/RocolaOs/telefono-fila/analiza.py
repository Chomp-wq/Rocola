# (la 57, telefono-fila) lo que sale de medida.sh: por vuelta y fase, el intervalo entre cuadros y el procesador; al final la mediana de las vueltas.
#   python3 analiza.py CARPETA VUELTAS
import sys, statistics
M, V = sys.argv[1], int(sys.argv[2])
MARGEN = 4000   # ms que se quitan a cada lado de la fase (la hora de mr-cuadros empieza un poco despues que la de prueba.sh)
def q(v, p): return v[min(len(v) - 1, int(round(p * (len(v) - 1))))]
def vuelta(n):
    t0 = float(open(f"{M}/{n}.t0").read().strip())
    cs = [float(l.split()[1]) for l in open(f"{M}/{n}.cuadros") if l.startswith("C ")]
    cpu = [tuple(float(x) for x in l.split()) for l in open(f"{M}/{n}.cpu") if len(l.split()) == 3]
    r = {}
    for l in open(f"{M}/{n}.fases"):
        if not l.startswith("FASE "): continue
        _, f, a, b = l.split(); a, b = float(a), float(b)
        lo, hi = a - t0 + MARGEN, b - t0 - MARGEN
        v = sorted(cs[i] - cs[i - 1] for i in range(1, len(cs)) if lo <= cs[i - 1] and cs[i] <= hi)
        s = [c for c in cpu if a + MARGEN <= c[0] <= b - MARGEN]
        pc = ph = float('nan')
        if len(s) >= 2:
            dt = (s[-1][0] - s[0][0]) / 1000.0
            pc = (s[-1][1] - s[0][1]) / dt   # ticks de 10 ms por segundo = % de un nucleo
            ph = (s[-1][2] - s[0][2]) / dt
        r[f] = dict(n=len(v), p50=q(v, .5), p95=q(v, .95), p99=q(v, .99), mx=v[-1], lentos=sum(1 for x in v if x > 33.4), fps=len(v) / ((hi - lo) / 1000.0), cpu=pc, hilo=ph) if v else None
    return r
res = {}
for e in ("antes", "nuevo"):
    for i in range(1, V + 1):
        n = f"{e}-{i}"
        try: res[n] = vuelta(n)
        except Exception as ex: print(n, "sin datos:", ex); continue
        for f, d in res[n].items():
            if d: print("%-8s %-7s n=%4d cuadros/s=%4.1f p50=%5.1f p95=%5.1f p99=%5.1f max=%6.1f >33ms=%3d  cpu=%5.1f%%  telefono=%4.1f%%" % (n, f, d['n'], d['fps'], d['p50'], d['p95'], d['p99'], d['mx'], d['lentos'], d['cpu'], d['hilo']))
print("\nMEDIANA DE LAS VUELTAS")
for f in ("quieta", "busca", "fila", "reposo"):
    for e in ("antes", "nuevo"):
        ds = [res[k][f] for k in res if k.startswith(e) and res[k].get(f)]
        if not ds: continue
        m = lambda k: statistics.median(d[k] for d in ds)
        print("%-7s %-6s cuadros/s=%4.1f p50=%5.1f p95=%5.1f p99=%5.1f max=%6.1f >33ms=%5.1f  cpu=%5.1f%%  telefono=%4.1f%%" % (f, e, m('fps'), m('p50'), m('p95'), m('p99'), m('mx'), m('lentos'), m('cpu'), m('hilo')))
