# estad.py DESDE_MS HASTA_MS ARCHIVO...: el intervalo entre cuadros (ms) en la ventana: n, p50, p95, p99, max, >33,4 ms
import sys
a, b = float(sys.argv[1]), float(sys.argv[2])
for f in sys.argv[3:]:
    cs = [float(l.split()[1]) for l in open(f) if l.startswith("C ")]
    v = sorted(cs[i] - cs[i-1] for i in range(1, len(cs)) if a <= cs[i] <= b)
    if not v: print(f.rsplit('/',1)[-1], "sin cuadros"); continue
    q = lambda p: v[min(len(v)-1, int(round(p*(len(v)-1))))]
    print("%-28s n=%4d p50=%5.1f p95=%5.1f p99=%5.1f max=%6.1f >33ms=%d" % (f.rsplit('/',1)[-1][:-4], len(v), q(.5), q(.95), q(.99), v[-1], sum(1 for x in v if x > 33.4)))
