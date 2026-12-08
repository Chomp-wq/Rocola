#!/usr/bin/env python3
# LAS TABLAS DEL BANCO (la 55, encargo B): lee los mide.tsv de las sesiones (los escribe BancoMide/Mide.cs) y los pone en tablas.
#   tabla.py resumen CARPETA NOMBRE...     una tabla por cada sesion (CARPETA/NOMBRE/mide.tsv)
#   tabla.py compara CARPETA A B           A y B son series: A-1, A-2... (o la sesion A sola): la MEDIANA de cada una, lado a lado y la diferencia
#   tabla.py pesa CARPETA NOMBRE...        «lo que mas pesa»: por tramo, los hilos que mas procesador gastan y lo que mas dibuja la tarjeta
# Cada tabla es una familia de columnas (cuadros / hilos / memoria / tarjeta); en las comparaciones, «dif» es B menos A y «%» sobre A.
import glob, os, re, statistics, sys

FAMILIAS = [
    ("LOS CUADROS (ms entre cuadros presentados; sobre2 = cuantos de mas de 2 periodos, ~33 ms; proc = ms del hilo de la pantalla por cuadro)",
     ["cuadros", "p50", "p95", "p99", "max", "sobre2", "h50", "proc_p50", "pres_p50"]),
    ("EL PROCESADOR (% de un nucleo; prog = todo el proceso menos llvmpipe, que en el bar es la tarjeta; cpu_ms_c y ui_ms_c = ms de procesador por cuadro, de todo el programa y de su hilo de la pantalla -cpu.pantalla, el del numero del proceso-; ui_todos_ms_c = el de antes: todos los hilos sin nombre, cpu.rocola-xp; OJO: aqui casi todo el hilo de la pantalla es llvmpipe sombreando vertices: NO se pasa al A4 multiplicando)",
     ["cpu_prog", "cpu_ms_c", "ui_ms_c", "ui_todos_ms_c", "cpu.llvmpipe", "cpu.pantalla", "cpu.otros-sin-nombre", "cpu.rocola-xp", "cpu.sonido-motor", "cpu.listas-fondo", "cpu.letra-hornea", "cpu..NET_Server_GC", "cpu..NET_BGC"]),
    ("LA MEMORIA, LA LIMPIEZA DE .NET Y EL DISCO (rss en MB; la limpieza: cuantas, suma y la mas larga en ms; lo pedido en MB/s; alloc_ui = el hilo de la pantalla: la media del tramo por cuadro y la MEDIANA de ventanas de 5 s, sin las rafagas de cambiar de vista; calentador = 1 si el calentador de miniaturas trabajo en el tramo)",
     ["rss_mb", "gc0", "gc1", "gc2", "gc_pausa_ms", "gc_max_ms", "alloc_mb_s", "alloc_ui_kb_c", "alloc_ui_kb_c_med5", "alloc_ui_kb_s_med5", "io_leido_kb_s", "io_lecturas_s", "api", "calentador", "mini_pendientes"]),
    ("LA TARJETA (por cuadro presentado; mpx = millones de puntos de los triangulos; grandes = dibujos de media vista o mas)",
     ["dibujos_c", "triangulos_c", "mpx_tri_c", "grandes_c", "tiras_c", "mpx_tiras_c", "limpias_c", "mpx_limpias_c", "subidas_c", "mb_subidos_c", "fbos_c"]),
    ("LAS FASES DEL HILO DE LA PANTALLA (ms por cuadro)",
     ["fase_pre", "fase_rejilla", "fase_portadas", "fase_cubos", "fase_estado", "fase_vivos", "fase_interfaz", "fase_adornos", "fase_adelanto", "fase_dibujo", "fase_presentar", "fase_fuera"]),
]

def num(s):
    try: return float(s)
    except (TypeError, ValueError): return None

def carga(carpeta):
    d = {"arranque": [], "tramos": {}, "orden": []}
    f = os.path.join(carpeta, "mide.tsv")
    if not os.path.exists(f): return d
    for l in open(f, encoding="utf-8", errors="replace"):
        p = l.rstrip("\n").split("\t")
        if p[0] == "tramo" and len(p) > 1:
            kv = {}
            for x in p[2:]:
                k, _, v = x.partition("=")
                kv[k] = v
            tot = num(kv.get("cpu_total")); llv = num(kv.get("cpu.llvmpipe")) or 0
            if tot is not None: kv["cpu_prog"] = "%.1f" % max(0.0, tot - llv)
            # lo que cuesta cada cuadro EN PROCESADOR (ms de un nucleo por cuadro presentado): no depende de lo cargada que este la maquina ni de lo que
            # tarde llvmpipe, como si el hueco entre cuadros; es lo que se compara entre programas
            # (la 55, PG) ui_ms_c es SOLO el hilo de la pantalla (cpu.pantalla); las sesiones de antes no lo tienen y usan la suma de los hilos sin nombre
            # (cpu.rocola-xp), que es ui_todos_ms_c: el calentador de miniaturas y otros hilos de fondo caian ahi
            dur = num(kv.get("dur_s")); cu = num(kv.get("cuadros")); todos = num(kv.get("cpu.rocola-xp")); pant = num(kv.get("cpu.pantalla"))
            if todos is None: todos = num(kv.get("cpu.dotnet"))   # (en JIT el proceso se llama dotnet)
            ui = pant if pant is not None else todos
            if dur and cu and tot is not None:
                kv["cpu_ms_c"] = "%.2f" % (max(0.0, tot - llv) * dur * 10.0 / cu)
                if ui is not None: kv["ui_ms_c"] = "%.2f" % (ui * dur * 10.0 / cu)
                if todos is not None: kv["ui_todos_ms_c"] = "%.2f" % (todos * dur * 10.0 / cu)
            d["tramos"][p[1]] = kv; d["orden"].append(p[1])
        elif p[0] in ("arranque", "primer", "lista", "vivo-arranque", "cierre"):
            d["arranque"].append(p)
    return d

def milis(d, nombre, i=1):
    for p in d["arranque"]:
        if p[0] == nombre and len(p) > i: return num(p[i])
    return None

def sesiones(carpeta, nombre):
    r = sorted(glob.glob(os.path.join(carpeta, nombre + "-[0-9]*")), key=lambda x: int(re.search(r"-(\d+)$", x).group(1)) if re.search(r"-(\d+)$", x) else 0)
    r = [x for x in r if os.path.exists(os.path.join(x, "mide.tsv"))]
    if not r and os.path.exists(os.path.join(carpeta, nombre, "mide.tsv")): r = [os.path.join(carpeta, nombre)]
    return r

def fmt(v):
    if v is None: return "-"
    if v == int(v) and abs(v) < 1e6: return "%d" % v
    if abs(v) >= 1000: return "%.0f" % v
    if abs(v) >= 100: return "%.1f" % v
    if abs(v) >= 10: return "%.2f" % v
    return "%.3f" % v if abs(v) < 1 and v != 0 else "%.2f" % v

def tabla(titulo, cols, filas, anchos=None):
    print(titulo)
    w0 = max([len(f[0]) for f in filas] + [6])
    ws = [max(len(c), max([len(f[1][i]) for f in filas] + [1])) for i, c in enumerate(cols)]
    print("  " + "tramo".ljust(w0) + "  " + "  ".join(c.rjust(ws[i]) for i, c in enumerate(cols)))
    for f in filas: print("  " + f[0].ljust(w0) + "  " + "  ".join(f[1][i].rjust(ws[i]) for i in range(len(cols))))
    print()

def cabecera(carpetas):
    for c in carpetas:
        d = carga(c); a = []
        for n, et in (("arranque", "construida"), ("primer", "primer cuadro"), ("lista", "biblioteca lista")):
            v = milis(d, n)
            if v is not None: a.append("%s %.1f s" % (et, v / 1000))
        for p in d["arranque"]:
            if p[0] == "vivo-arranque" and len(p) > 1: a.append("arranque_ms " + p[1])
        try: ca = open(os.path.join(c, "carga.txt")).read().split("\n")
        except OSError: ca = []
        print("%s: %s%s" % (os.path.basename(c), "; ".join(a), ("; " + "; ".join(x for x in ca if x)) if ca else ""))

def resumen(carpeta, nombres):
    for n in nombres:
        for c in sesiones(carpeta, n):
            d = carga(c); cabecera([c]); print()
            for tit, cols in FAMILIAS:
                filas = [(t, [fmt(num(d["tramos"][t].get(k))) for k in cols]) for t in d["orden"] if t != "fin"]
                if any(v != "-" for f in filas for v in f[1]): tabla(tit, cols, filas)
            hilos = sorted({k for t in d["tramos"].values() for k in t if k.startswith("cpu.") and k not in sum([c for _, c in FAMILIAS], [])})
            if hilos:
                filas = [(t, [fmt(num(d["tramos"][t].get(k))) for k in hilos]) for t in d["orden"] if t != "fin"]
                tabla("OTROS HILOS (% de un nucleo)", [h[4:] for h in hilos], filas)
            vs = [(t, d["tramos"][t].get("vista", "-")) for t in d["orden"] if t != "fin"]
            print("  la vista de la rocola al final de cada tramo: " + ", ".join("%s=%s" % v for v in vs))
            cal = [t for t in d["orden"] if t not in ("fin", "arranque") and d["tramos"][t].get("calentador") == "1"]
            if cal: print("  el calentador de miniaturas trabajo en: %s (mini_pendientes: si la base caliente tiene todas las miniaturas, son las PREVIAS de 32x32: con 2 nucleos su almacen, previews32-v1.bin, guarda 1 024 y la biblioteca tiene 8 433 discos; asi tambien en el bar, sin confirmar)" % ", ".join(cal))
            print()

def mediana(runs, t, k):
    v = [num(r["tramos"][t].get(k)) for r in runs if t in r["tramos"]]; v = [x for x in v if x is not None]
    return statistics.median(v) if v else None

def compara(carpeta, a, b):
    ra = [carga(c) for c in sesiones(carpeta, a)]; rb = [carga(c) for c in sesiones(carpeta, b)]
    if not ra or not rb: print("no hay sesiones de %s (%d) o de %s (%d) en %s" % (a, len(ra), b, len(rb), carpeta)); return 1
    print("=== %s (%d corridas) contra %s (%d corridas): la MEDIANA de cada una; dif = %s - %s; %% sobre %s" % (a, len(ra), b, len(rb), b, a, a))
    cabecera(sesiones(carpeta, a) + sesiones(carpeta, b)); print()
    orden = [t for t in ra[0]["orden"] if t != "fin"]
    for tit, cols in FAMILIAS:
        filas = []
        for t in orden:
            fila = []
            for k in cols:
                x, y = mediana(ra, t, k), mediana(rb, t, k)
                if x is None and y is None: fila.append("-"); continue
                if x is None or y is None: fila.append("%s | %s" % (fmt(x), fmt(y))); continue
                dif = y - x; pc = (100.0 * dif / x) if abs(x) > 1e-9 else 0.0
                fila.append("%s>%s %+.1f%%" % (fmt(x), fmt(y), pc) if abs(x) > 1e-9 else "%s>%s" % (fmt(x), fmt(y)))
            filas.append((t, fila))
        if any(v != "-" for f in filas for v in f[1]): tabla(tit + "  [A>B +%]", cols, filas)
    # (el arranque)
    for n, et in (("primer", "primer cuadro"), ("lista", "biblioteca lista")):
        xa = [milis(r, n) for r in ra]; xb = [milis(r, n) for r in rb]
        xa = [x for x in xa if x is not None]; xb = [x for x in xb if x is not None]
        if xa and xb: print("  %s: %s %.0f ms, %s %.0f ms (%+.1f%%)" % (et, a, statistics.median(xa), b, statistics.median(xb), 100.0 * (statistics.median(xb) - statistics.median(xa)) / statistics.median(xa)))
    # cuanto varian las corridas de una misma serie (el p50 y el procesador del programa de cada tramo)
    print("\n  LO QUE VARIAN LAS CORRIDAS DE UNA MISMA SERIE (maximo menos minimo / mediana, en %):")
    for nom, rs in ((a, ra), (b, rb)):
        if len(rs) < 2: continue
        v = []
        for t in orden:
            for k in ("p50", "p95", "cpu_prog", "rss_mb", "mpx_tri_c"):
                xs = [num(r["tramos"][t].get(k)) for r in rs if t in r["tramos"]]; xs = [x for x in xs if x is not None]
                if len(xs) >= 2 and statistics.median(xs) > 0: v.append((100.0 * (max(xs) - min(xs)) / statistics.median(xs), k))
        for k in ("p50", "p95", "cpu_prog", "rss_mb", "mpx_tri_c"):
            z = sorted(x for x, kk in v if kk == k)
            if z: print("    %s %-9s mediana %.1f%%, peor %.1f%%" % (nom, k, statistics.median(z), z[-1]))
    return 0

def pesa(carpeta, nombres):
    for n in nombres:
        rs = [carga(c) for c in sesiones(carpeta, n)]
        if not rs: continue
        print("=== LO QUE MAS PESA (%s, mediana de %d corridas)" % (n, len(rs)))
        orden = [t for t in rs[0]["orden"] if t != "fin"]
        print("  por tramo: p95 / max del cuadro, procesador del programa (% de un nucleo), sus tres hilos que mas gastan, y la tarjeta (Mpx de triangulos y tiras por cuadro, pasadas grandes)")
        for t in orden:
            hilos = {}
            for r in rs:
                for k, v in r["tramos"].get(t, {}).items():
                    if k.startswith("cpu.") and k != "cpu.llvmpipe" and not k.startswith("cpu.otros:") and not (k in ("cpu.rocola-xp", "cpu.dotnet") and "cpu.pantalla" in r["tramos"].get(t, {})):   # (otros: son parte de otros-sin-nombre; rocola-xp -dotnet en JIT-, la suma de pantalla y otros)
                        x = num(v)
                        if x is not None: hilos.setdefault(k[4:], []).append(x)
            top = sorted(((statistics.median(v), k) for k, v in hilos.items()), reverse=True)[:3]
            print("  %-14s p95 %s max %s  cpu %s  [%s]  tarjeta %s+%s Mpx, %s grandes, %s subidas MB/c" % (t, fmt(mediana(rs, t, "p95")), fmt(mediana(rs, t, "max")), fmt(mediana(rs, t, "cpu_prog")),
                  ", ".join("%s %.0f" % (k, v) for v, k in top), fmt(mediana(rs, t, "mpx_tri_c")), fmt(mediana(rs, t, "mpx_tiras_c")), fmt(mediana(rs, t, "grandes_c")), fmt(mediana(rs, t, "mb_subidos_c"))))
        print()

if __name__ == "__main__":
    if len(sys.argv) < 3: print(__doc__); sys.exit(1)
    if sys.argv[1] == "resumen": resumen(sys.argv[2], sys.argv[3:])
    elif sys.argv[1] == "compara": sys.exit(compara(sys.argv[2], sys.argv[3], sys.argv[4]))
    elif sys.argv[1] == "pesa": pesa(sys.argv[2], sys.argv[3:])
