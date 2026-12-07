#!/usr/bin/env python3
# cuenta.py CUENTA.tsv: lo que costaron las tarjetas del buscador por tecla (ROCOLA_CARTAS_CUENTA de RocolaOs.BuscadorCartasFirma.cs): un renglon por hornada
# (modo, ms del reloj, us, tarjetas pintadas, tarjetas que se veian, trozos o «entera», puntos subidos, puntos de la imagen, la consulta); las hornadas seguidas con la
# misma consulta son de la misma tecla
import sys, statistics
filas = []
for l in open(sys.argv[1], encoding="utf-8"):
    c = l.rstrip("\n").split("\t")
    if len(c) < 9: continue
    filas.append((c[0], int(c[1]), int(c[2]), int(c[3]), int(c[4]), c[5], int(c[6]), int(c[7]), c[8], int(c[9]) if len(c) > 9 else 0, int(c[10]) if len(c) > 10 else 0))
if not filas: print("(sin hornadas)"); sys.exit(0)
teclas = []
for f in filas:
    if teclas and teclas[-1][0] == f[8]: teclas[-1][1].append(f)
    else: teclas.append((f[8], [f]))
def p(xs, q):
    xs = sorted(xs); return xs[min(len(xs) - 1, int(q * len(xs)))]
us = [f[2] for f in filas]
print("%s: %d hornadas en %d teclas (consultas distintas seguidas); por hornada %.3f ms de mediana, p95 %.3f, lo peor %.3f; %d enteras" % (
    filas[0][0], len(filas), len(teclas), statistics.median(us) / 1000, p(us, .95) / 1000, max(us) / 1000, sum(1 for f in filas if f[5] == "entera")))
t_us = [sum(f[2] for f in t[1]) for t in teclas]
t_cpu = [sum(f[9] for f in t[1]) for t in teclas]
t_n = [len(t[1]) for t in teclas]
t_pint = [sum(f[3] for f in t[1]) for t in teclas]
t_cop = [sum(f[10] for f in t[1]) for t in teclas]
t_sub = [sum(f[6] for f in t[1]) for t in teclas]
area = filas[-1][7]
print("por tecla: %.2f hornadas, %.1f tarjetas pintadas (de media; lo mas %d) y %.1f copiadas de la memoria, %.2f imagenes enteras subidas (%.0f KB), %.3f ms de mediana y %.3f lo peor (de procesador del hilo: %.3f de mediana, %.3f de media, %.3f lo peor)" % (
    statistics.mean(t_n), statistics.mean(t_pint), max(t_pint), statistics.mean(t_cop), statistics.mean(t_sub) / max(1, area), statistics.mean(t_sub) * 4 / 1024, statistics.median(t_us) / 1000, max(t_us) / 1000,
    statistics.median(t_cpu) / 1000, statistics.mean(t_cpu) / 1000, max(t_cpu) / 1000))
