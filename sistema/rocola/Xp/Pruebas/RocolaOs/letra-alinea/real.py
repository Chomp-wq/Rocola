#!/usr/bin/env python3
# real.py SALIDA.tsv [--por idioma|genero] [--peores N]: el resumen de `rocola-xp --prueba-letra-alinea real CARPETA SALIDA.tsv` (la letra alineada
# con canciones de verdad y sus versos anotados a mano). Por caso: cuantas canciones, cuantas quedaron seguras, el error de cada verso contra la
# verdad ANTES (la letra como viene) y DESPUES (alineada): mediana y p90 de todos los versos; cuantos versos EMPEORAN mas de 0,2 s y cuantos
# MEJORAN mas de 0,2 s; y las canciones que quedan PEOR EN CONJUNTO (la media del error de sus versos sube mas de 0,05 s, o su mediana sube
# mas de 0,05 s). En el caso a (la verdad tal cual) el «despues» es lo que se movio la verdad. En el caso f (la letra de otra cancion) solo
# cuenta si quedo sin cambios. Debajo de cada caso, lo mismo SOLO DE LAS QUE ALINEO (en ms) y cuantos de sus versos quedan a 0,1 s o menos
# de la verdad antes y despues. Al final, la cuenta de todos los casos con desfase (b, c, d, e): cuantas alinea, cuantas deja como venian y
# cuantas mueve mal. Con --mitades, lo mismo con la primera mitad de las canciones (las del orden de la carpeta en lugar par) y con la otra.
# Sale con 1 si alguna cancion queda peor en conjunto o alguna del caso f no quedo sin cambios.
import sys, csv, statistics
from collections import defaultdict

def pct(v, q):
    if not v: return float("nan")
    v = sorted(v); return v[min(len(v) - 1, int(q * (len(v) - 1) + 0.5))]

args = sys.argv[1:]
ruta = args[0]
por = args[args.index("--por") + 1] if "--por" in args else None
mitades = "--mitades" in args
peores_n = int(args[args.index("--peores") + 1]) if "--peores" in args else 0
filas = list(csv.DictReader(open(ruta, encoding="utf-8"), delimiter="\t"))
# (cancion, caso) -> versos
g = defaultdict(list)
for f in filas: g[(f["cancion"], f["caso"])].append(f)
casos = ["a", "b+1.8", "b-1.2", "c1", "c2", "d1", "d2", "e+8", "e-15", "f"]

total = {"alinea": 0, "deja": 0, "mal": 0, "ea": [], "ed": []}

def resumen(claves, titulo, cuenta=False):
    malas = 0
    print("== " + titulo)
    print("%-7s %4s %6s | %-15s | %-15s | %8s %8s | %s" % ("caso", "canc", "seguras", "antes med/p90", "despues med/p90", "peor>0.2", "mejor>0.2", "canciones peor en conjunto"))
    for caso in casos:
        cs = [k for k in claves if k[1] == caso]
        if not cs: continue
        seg = sum(1 for k in cs if g[k][0]["seguro"] == "1")
        if caso == "f":
            print("%-7s %4d %6d | debe quedar sin cambios: %d de %d sin cambios" % (caso, len(cs), seg, len(cs) - seg, len(cs)))
            if seg: malas += seg; print("        SEGURAS CON LA LETRA DE OTRA CANCION: " + ", ".join(k[0] for k in cs if g[k][0]["seguro"] == "1"))
            continue
        ea, ed, peor, mejor, pc = [], [], 0, 0, []
        for k in cs:
            va = [abs(float(x["antes"]) - float(x["verdad"])) for x in g[k]]
            vd = [abs(float(x["despues"]) - float(x["verdad"])) for x in g[k]]
            ea += va; ed += vd
            peor += sum(1 for a, d in zip(va, vd) if d > a + 0.2)
            mejor += sum(1 for a, d in zip(va, vd) if d < a - 0.2)
            if statistics.mean(vd) > statistics.mean(va) + 0.05 or statistics.median(vd) > statistics.median(va) + 0.05:
                pc.append("%s (media %.2f->%.2f, mediana %.2f->%.2f)" % (k[0], statistics.mean(va), statistics.mean(vd), statistics.median(va), statistics.median(vd)))
        print("%-7s %4d %6d | %6.3f / %6.3f | %6.3f / %6.3f | %8d %8d | %d%s" % (caso, len(cs), seg, pct(ea, .5), pct(ea, .9), pct(ed, .5), pct(ed, .9), peor, mejor, len(pc), (": " + "; ".join(pc)) if pc and caso != "a" else ""))
        sa = [abs(float(x["antes"]) - float(x["verdad"])) for k in cs if g[k][0]["seguro"] == "1" for x in g[k]]
        sd = [abs(float(x["despues"]) - float(x["verdad"])) for k in cs if g[k][0]["seguro"] == "1" for x in g[k]]
        if sa:
            print("        solo las que alineo (%d, %d versos): antes %4.0f / %4.0f ms, despues %4.0f / %4.0f ms; a 0,1 s o menos de la verdad: %d%% antes, %d%% despues"
                  % (seg, len(sa), 1000 * pct(sa, .5), 1000 * pct(sa, .9), 1000 * pct(sd, .5), 1000 * pct(sd, .9),
                     round(100 * sum(1 for v in sa if v <= 0.1) / len(sa)), round(100 * sum(1 for v in sd if v <= 0.1) / len(sd))))
        if cuenta and caso != "a":
            total["alinea"] += seg; total["deja"] += len(cs) - seg; total["mal"] += len(pc); total["ea"] += ea; total["ed"] += ed
        if caso != "a": malas += len(pc)
        else:
            mov = [abs(float(x["despues"]) - float(x["antes"])) for k in cs for x in g[k]]
            print("        la verdad se movio: mediana %.3f s, p90 %.3f s, el maximo %.3f s; versos movidos mas de 0,1 s: %d de %d; canciones que se mueven en conjunto mas de 0,05 s: %d"
                  % (pct(mov, .5), pct(mov, .9), max(mov), sum(1 for m in mov if m > 0.1), len(mov), len(pc)))
    return malas

claves = sorted(g.keys())
malas = resumen(claves, "TODAS (%d canciones)" % len(set(k[0] for k in claves)), True)
print("== LA CUENTA (los %d casos con desfase: b, c, d y e de cada cancion)" % (total["alinea"] + total["deja"]))
print("   alinea %d, deja como venian (no esta segura) %d, mueve mal (la cancion queda peor en conjunto) %d" % (total["alinea"], total["deja"], total["mal"]))
print("   el error de cada verso, todos: antes %.0f / %.0f ms, despues %.0f / %.0f ms (mediana / p90)"
      % (1000 * pct(total["ea"], .5), 1000 * pct(total["ea"], .9), 1000 * pct(total["ed"], .5), 1000 * pct(total["ed"], .9)))
if mitades:
    orden = []
    for f in filas:
        if f["cancion"] not in orden: orden.append(f["cancion"])
    for nombre, resto in (("primera mitad (lugar par)", 0), ("segunda mitad (lugar non)", 1)):
        es = set(c for i, c in enumerate(orden) if i % 2 == resto)
        malas += resumen([k for k in claves if k[0] in es], "%s (%d canciones)" % (nombre, len(es)))
if por:
    campo = {"idioma": "idioma", "genero": "genero"}[por]
    valores = sorted(set(g[k][0][campo] for k in claves))
    for v in valores:
        resumen([k for k in claves if g[k][0][campo] == v], "%s = %s (%d canciones)" % (por, v, len(set(k[0] for k in claves if g[k][0][campo] == v))))
if peores_n:
    print("== los versos que mas empeoran")
    xs = []
    for k in claves:
        if k[1] == "f": continue
        for x in g[k]:
            a = abs(float(x["antes"]) - float(x["verdad"])); d = abs(float(x["despues"]) - float(x["verdad"]))
            if d > a + 0.2: xs.append((d - a, k[0], k[1], x["verso"], x["verdad"], x["antes"], x["despues"]))
    for e in sorted(xs, reverse=True)[:peores_n]: print("   +%.2f s  %s  %s  verso %s: verdad %s, letra %s, alineado %s" % e)
print("RESULTADO:", "BIEN (ninguna peor en conjunto; la de otra cancion sin cambios)" if malas == 0 else "MAL: %d" % malas)
sys.exit(1 if malas else 0)
