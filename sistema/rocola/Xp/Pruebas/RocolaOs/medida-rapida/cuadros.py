#!/usr/bin/env python3
# cuadros.py ARCHIVO...: los tiempos de los cuadros que apunta ROCOLA_MR_CUADROS (RocolaOs.MedidaRapidaCuadros.cs): «C ms» por cuadro y «R ms_inicio ms_fin»
# por cada espera de una cancion sin medir. De cada archivo: el intervalo entre cuadros (ms) DURANTE la espera (de su inicio a su fin) y en los 3 s de
# antes (la pantalla igual, sin medir nada): cuantos cuadros, p50, p95, p99 y el maximo, y cuantos pasan de 33,4 ms (un cuadro perdido a 60 Hz).
import sys

def stats(v):
    if not v:
        return "sin cuadros"
    s = sorted(v)
    q = lambda p: s[min(len(s) - 1, int(round(p * (len(s) - 1))))]
    return "n=%d p50=%.1f p95=%.1f p99=%.1f max=%.1f >33ms=%d" % (len(s), q(.5), q(.95), q(.99), s[-1], sum(1 for x in s if x > 33.4))

VENTANA = None
for f in sys.argv[1:]:
    cs, rs = [], []
    for l in open(f):
        p = l.split()
        if not p: continue
        if p[0] == "C": cs.append(float(p[1]))
        elif p[0] == "R": rs.append((float(p[1]), float(p[2])))
    nombre = f.rsplit("/", 1)[-1]
    if not rs:   # (la ya medida: no espera; la misma ventana que la rapida -de cuando se pide a 4 s despues-, desde el primer cuadro que se atrasa por la pedida)
        a, b = (VENTANA if VENTANA else (16000.0, 20000.0))
        dur = [cs[i] - cs[i - 1] for i in range(1, len(cs)) if a <= cs[i] <= b]
        antes = [cs[i] - cs[i - 1] for i in range(1, len(cs)) if a - 3000 <= cs[i] < a]
        print("%s: sin espera (la ventana de %.0f a %.0f ms) | durante: %s | antes: %s" % (nombre, a, b, stats(dur), stats(antes))); continue
    a, b = rs[0]
    VENTANA = (a, b)
    dur = [cs[i] - cs[i - 1] for i in range(1, len(cs)) if a <= cs[i] <= b + 16.7]
    antes = [cs[i] - cs[i - 1] for i in range(1, len(cs)) if a - 3000 <= cs[i] < a]
    print("%s: espera %.0f ms | durante: %s | antes: %s" % (nombre, b - a, stats(dur), stats(antes)))
