#!/usr/bin/env python3
# LA MUESTRA DE LA MEMORIA de un rocola-xp vivo (la 53, encargo M, PLAN_53_MEMORIA.md A1): cada SEG segundos un renglon con lo que dice
# Linux de su memoria y, si la rocola lo escribe (la 53, A8), lo que dice ella de .NET y de C (/run/rocola-vivo.txt, renglones «mem_*»).
#   muestra.py PID SALIDA.tsv SEG [VIVO.txt]     (sale sola cuando el proceso acaba)
# Columnas (kB salvo t y hilos):
#   t (s desde la primera muestra)  rss  anon  privada_sucia  hilos
#   heap      el [heap] de glibc (la arena principal de malloc)
#   arenas    las arenas secundarias de malloc: mapeos anonimos rw alineados a 64 MB y de 64 MB o menos, seguidos de su resto sin permisos
#   grandes   lo demas anonimo rw de 128 kB o mas que no es pila de hilo (los mmap de malloc de lo grande -portadas, capas- y el monton de .NET)
#   pilas     anonimo rw de las pilas de los hilos (los de 8 MB con su guarda) -solo lo tocado-
#   chico     el resto anonimo
#   archivos  lo que viene de archivos (bibliotecas, mapas de archivos)
#   y detras, tal cual, los mem_* de vivo.txt (si estan): gc_*, c_*, etc.
import os, sys, time

pid, salida, seg = sys.argv[1], sys.argv[2], float(sys.argv[3])
vivo = sys.argv[4] if len(sys.argv) > 4 else None
MB64 = 64 * 1024 * 1024

def lee_smaps():
    regiones = []
    cur = None
    with open("/proc/%s/smaps" % pid) as f:
        for l in f:
            p = l.split()
            if not p: continue
            if "-" in p[0] and len(p) >= 5 and not p[0].endswith(":"):
                a, b = p[0].split("-")
                cur = {"a": int(a, 16), "b": int(b, 16), "perm": p[1], "ino": p[4], "nombre": p[5] if len(p) > 5 else "", "rss": 0, "anon": 0}
                regiones.append(cur)
            elif cur is not None and p[0] == "Rss:":
                cur["rss"] = int(p[1])
            elif cur is not None and p[0] == "Anonymous:":
                cur["anon"] = int(p[1])
    return regiones

def clasifica(rs):
    c = {"heap": 0, "arenas": 0, "grandes": 0, "pilas": 0, "chico": 0, "archivos": 0}
    for i, r in enumerate(rs):
        tam = r["b"] - r["a"]
        if r["nombre"] == "[heap]": c["heap"] += r["rss"]; continue
        if r["ino"] != "0" or (r["nombre"] and not r["nombre"].startswith("[")):
            c["archivos"] += r["rss"]; continue
        if r["nombre"].startswith("[stack"): c["pilas"] += r["rss"]; continue
        if r["nombre"]: c["chico"] += r["rss"]; continue
        if "w" not in r["perm"]: continue
        sig = rs[i + 1] if i + 1 < len(rs) else None
        prev = rs[i - 1] if i > 0 else None
        if r["a"] % MB64 == 0 and tam <= MB64 and (tam == MB64 or (sig and sig["a"] == r["b"] and sig["perm"].startswith("---") and (sig["b"] - r["a"]) == MB64)):
            c["arenas"] += r["rss"]; continue
        # pila de hilo: rw de 8 MB (o 1-16 MB) justo despues de una guarda sin permisos de 4 kB
        if prev and prev["b"] == r["a"] and prev["perm"].startswith("---") and (prev["b"] - prev["a"]) <= 65536 and 512 * 1024 <= tam <= 16 * 1024 * 1024:
            c["pilas"] += r["rss"]; continue
        if tam >= 128 * 1024: c["grandes"] += r["rss"]
        else: c["chico"] += r["rss"]
    return c

def status():
    d = {}
    with open("/proc/%s/status" % pid) as f:
        for l in f:
            k, _, v = l.partition(":")
            d[k] = v.strip()
    return d

def rollup():
    d = {}
    with open("/proc/%s/smaps_rollup" % pid) as f:
        for l in f:
            p = l.split()
            if len(p) >= 2 and p[0].endswith(":") and p[1].isdigit(): d[p[0][:-1]] = int(p[1])
    return d

t0 = None
cab = False
with open(salida, "a") as out:
    while os.path.exists("/proc/%s" % pid):
        try:
            ru = rollup(); st = status(); c = clasifica(lee_smaps())
        except (OSError, ValueError):
            break
        ahora = time.time()
        if t0 is None: t0 = ahora
        extra = {}
        if vivo:
            try:
                for l in open(vivo, encoding="utf-8", errors="replace"):
                    k, _, v = l.rstrip("\n").partition("=")
                    if k.startswith("mem_"): extra[k] = v
            except OSError: pass
        claves = sorted(extra)
        if not cab:
            out.write("# t\trss\tanon\tprivada_sucia\thilos\theap\tarenas\tgrandes\tpilas\tchico\tarchivos\t(mem_* de vivo.txt)\n"); cab = True
        fila = ["%d" % (ahora - t0), str(ru.get("Rss", 0)), str(ru.get("Anonymous", 0)), str(ru.get("Private_Dirty", 0)), st.get("Threads", "0"),
                str(c["heap"]), str(c["arenas"]), str(c["grandes"]), str(c["pilas"]), str(c["chico"]), str(c["archivos"])]
        fila += ["%s=%s" % (k, extra[k]) for k in claves]
        out.write("\t".join(fila) + "\n"); out.flush()
        # (dormir en trozos: si el proceso acaba, salir pronto)
        fin = ahora + seg
        while time.time() < fin and os.path.exists("/proc/%s" % pid): time.sleep(1)
