#!/usr/bin/env python3
# tabla_pesa.py CARPETA "escenas" "vistas": la tabla de pesa.sh. Ventana (s desde el primer cuadro): extendido 34-47 (el cielo grande), pared 15-25 (antes de los 15 s acaban cosas del arranque). Solo cuadros que repintan.
import sys, os, glob, statistics as st
o, esc, vistas = sys.argv[1], sys.argv[2].split(), sys.argv[3].split()
VENT = {"extendido": (34.0, 47.0), "pared": (15.0, 25.0)}
def lee(f, v):
    a, b = VENT[v]; r = []
    for l in open(f):
        p = l.split()
        if len(p) == 5 and a <= float(p[0]) < b and int(p[1]) > 2:   # (los cuadros que solo componen, 1 dibujo, no cuentan: su numero depende de la carga)
            r.append((int(p[1]), float(p[2]), int(p[3]), float(p[4])))
    return r
def res(c, i):
    x = sorted(q[i] for q in c)
    return (sum(x) / len(x), x[min(len(x) - 1, int(len(x) * 0.99))], x[-1]) if x else (float("nan"),) * 3
def ms(et, e, v):
    fs = sorted(glob.glob("%s/t*-%s-%s-%s.cuadros" % (o, et, e, v))) or ["%s/%s-%s-%s.cuadros" % (o, et, e, v)]
    m = [res(lee(f, v), 3) for f in fs if os.path.exists(f)]
    m = [x for x in m if x[0] == x[0]]
    return (st.median(x[0] for x in m), st.median(x[1] for x in m), st.median(x[2] for x in m)) if m else (float("nan"),) * 3
print("%-15s %-9s | %-23s | %-23s | %-13s | %-17s | %-17s | cabe" % ("escena", "vista", "Mpx antes med/p99/max", "Mpx nuevo med/p99/max", "dib a>n med", "ms antes med/p99", "ms nuevo med/p99"))
for e in esc:
    for v in vistas:
        fa, fn = "%s/antes-%s-%s.cuadros" % (o, e, v), "%s/nuevo-%s-%s.cuadros" % (o, e, v)
        if not (os.path.exists(fa) and os.path.exists(fn)): continue
        a, n = lee(fa, v), lee(fn, v)
        if not a or not n: print(e, v, "SIN CUADROS", len(a), len(n)); continue
        ma, mn, da, dn = res(a, 1), res(n, 1), res(a, 0), res(n, 0)
        ta, tn = ms("antes", e, v), ms("nuevo", e, v)
        ok = mn[0] <= ma[0] * 1.005 and mn[1] <= ma[1] * 1.01 and dn[0] <= da[0] + 1.0 and dn[1] <= da[1] + 1
        print("%-15s %-9s | %7.3f %7.3f %7.3f | %7.3f %7.3f %7.3f | %5.1f>%5.1f | %7.2f %7.2f | %7.2f %7.2f | %s" % (e, v, *ma, *mn, da[0], dn[0], ta[0], ta[1], tn[0], tn[1], "SI" if ok else "NO"))
