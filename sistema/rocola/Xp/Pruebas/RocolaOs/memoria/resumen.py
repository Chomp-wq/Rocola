#!/usr/bin/env python3
# EL RESUMEN DEL MEDIDOR DE LA MEMORIA (prueba.sh): de cada sesion (SESIONES/NOMBRE/memoria.tsv) una tabla en MB cada 5 minutos, y al final
# las paradas de la pantalla, las pausas de la limpieza de .NET y lo que hizo malloc_trim. Con varias sesiones, una al lado de otra (el RSS).
#   resumen.py SESIONES NOMBRE [NOMBRE...]
import os, re, sys

base = sys.argv[1]; nombres = sys.argv[2:]

def lee(n):
    filas = []
    try:
        for l in open(os.path.join(base, n, "memoria.tsv")):
            if l.startswith("#"): continue
            p = l.rstrip("\n").split("\t")
            if len(p) < 11: continue
            f = {"t": int(p[0])}
            for k, v in zip(["rss", "anon", "sucia", "hilos", "heap", "arenas", "grandes", "pilas", "chico", "archivos"], p[1:11]): f[k] = int(v)
            for e in p[11:]:
                k, _, v = e.partition("=")
                m = re.match(r"-?\d+", v)
                if m: f[k] = int(m.group(0))
            filas.append(f)
    except OSError: pass
    return filas

def mb(kb): return "%5d" % (kb // 1024)
def paso(filas, cada=300):
    sal = []; sig = 0
    for f in filas:
        if f["t"] >= sig: sal.append(f); sig = (f["t"] // cada + 1) * cada
    if filas and sal[-1] is not filas[-1]: sal.append(filas[-1])
    return sal

for n in nombres:
    fs = lee(n)
    print("== %s (%d muestras)" % (n, len(fs)))
    if not fs: continue
    tiene = "mem_gc_comprometida_mb" in fs[-1]
    cab = "  min    RSS   anon  [heap] arenas grandes  pilas  hilos"
    if tiene: cab += " | gc_monton gc_compr gc_frag | c_arena c_uso c_libre c_mmap | texturas"
    print(cab)
    for f in paso(fs):
        l = "  %3d  %s  %s  %s  %s  %s  %s  %5d" % (f["t"] // 60, mb(f["rss"]), mb(f["anon"]), mb(f["heap"]), mb(f["arenas"]), mb(f["grandes"]), mb(f["pilas"]), f["hilos"])
        if tiene:
            l += " | %9s %8s %7s | %7s %5s %7s %6s | %8s" % tuple(str(f.get(k, "?")) for k in ["mem_gc_monton_mb", "mem_gc_comprometida_mb", "mem_gc_fragmentada_mb", "mem_c_arena_mb", "mem_c_en_uso_mb", "mem_c_libre_mb", "mem_c_mmap_mb", "mem_texturas_mb"])
        print(l)
    rss = [f["rss"] for f in fs]
    print("  RSS: al empezar %d MB, maximo %d MB, al final %d MB" % (rss[0] // 1024, max(rss) // 1024, rss[-1] // 1024))
    d = os.path.join(base, n)
    try:
        par = [int(m) for m in re.findall(r"Pantalla parada (\d+) ms", open(os.path.join(d, "datos", "rocola_error.txt"), errors="replace").read())]
        print("  paradas de la pantalla de 500 ms o mas apuntadas: %d%s" % (len(par), (" (la mayor %d ms)" % max(par)) if par else ""))
    except OSError: pass
    try:
        b = open(os.path.join(d, "datos", "rocola_os_bitacora.txt"), errors="replace").read()
        tr = re.findall(r"malloc_trim n\.(\d+) \([^)]*\): (\d+) ms, el RSS bajo (\d+) MB", b)
        if tr: print("  malloc_trim (apuntados): %d, el mas lento %d ms, bajaron %d MB en total de los apuntados" % (len(tr), max(int(x[1]) for x in tr), sum(int(x[2]) for x in tr)))
        sp = len(re.findall(r"de Spotify no salen", b))
        print("  renglones «de Spotify no salen» en la bitacora: %d" % sp)
    except OSError: pass
    try:
        sal = open(os.path.join(d, "salida.txt"), errors="replace").read()
        i = sal.rfind("Arena 0:")
        if i >= 0:
            bl = sal[i:]
            ar = re.findall(r"Arena (\d+):\nsystem bytes\s+=\s+(\d+)\nin use bytes\s+=\s+(\d+)", bl)
            to = re.search(r"Total \(incl. mmap\):\nsystem bytes\s+=\s+(\d+)\nin use bytes\s+=\s+(\d+)", bl)
            sb = sum(int(a[1]) for a in ar); us = sum(int(a[2]) for a in ar)
            print("  malloc al final (malloc_stats): %d arenas con %d MB del sistema, %d MB en uso y %d MB libres sin devolver; con mmap %s MB del sistema y %s en uso"
                  % (len(ar), sb >> 20, us >> 20, (sb - us) >> 20, (int(to.group(1)) >> 20) if to else "?", (int(to.group(2)) >> 20) if to else "?"))
    except OSError: pass
    try:
        v = dict(l.rstrip("\n").split("=", 1) for l in open(os.path.join(d, "vivo-final.txt")) if "=" in l)
        for k in ["mem_gc_pausas_ms", "mem_gc_pausa_max_ms", "mem_gc_cuantas", "mem_trim", "hueco_max_ms", "hueco_max_gc_ms"]:
            if k in v: print("  %s=%s" % (k, v[k]))
    except OSError: pass

if len(nombres) > 1:
    print("== RSS en MB, cada 5 min")
    tablas = [paso(lee(n)) for n in nombres]
    print("  min " + " ".join("%14s" % n[:14] for n in nombres))
    for i in range(max(len(t) for t in tablas)):
        mins = next((t[i]["t"] // 60 for t in tablas if i < len(t)), 0)
        print("  %3d " % mins + " ".join("%14s" % ((t[i]["rss"] // 1024) if i < len(t) else "") for t in tablas))
