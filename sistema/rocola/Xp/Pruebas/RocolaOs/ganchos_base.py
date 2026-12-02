#!/usr/bin/env python3
# ganchos_base.py lineas | quita CARPETA | pon CARPETA: lo que hace falta para MOVER LA BASE de los ganchos (ganchos.py, punto 5) cuando en
# Codigo/ se quitan o se devuelven lineas de verdad (el borrado de la cadena vieja del 28-11-2026, el derribo de la ventana de ajustes de XP
# del 1-12-2026, la limpieza del codigo muerto del 2-12-2026). La base es un commit con Codigo/ SIN los ganchos. Los pasos:
#   1. deja el programa como debe quedar (compila, pruebas) y corre «ganchos_base.py lineas»: pone en GANCHOS.tsv la linea de cada gancho
#      (lo busca por su linea «ahora», que lleva su marca gNN y esta una sola vez en su archivo);
#   2. «ganchos_base.py quita CARPETA»: guarda en CARPETA los archivos con ganchos tal como estan y pone en ellos las lineas de antes;
#   3. haz el commit: ESE es la base nueva (no compila sola: no lleva los ganchos). Apunta su hash;
#   4. «ganchos_base.py pon CARPETA»: vuelve a poner los archivos guardados;
#   5. pon el hash en ganchos.py (la variable «base» de main y el comentario de arriba) y en la cabecera de GANCHOS.tsv, corre ganchos.py
#      (TODO BIEN) y haz el segundo commit.
# No toca nada mas que los archivos del manifiesto y, con «lineas», el manifiesto. Los finales de linea (CRLF o LF) no cambian.
import os, sys, shutil

AQUI = os.path.dirname(os.path.realpath(__file__))
XP = os.path.abspath(os.path.join(AQUI, "../.."))
MAN = os.path.join(XP, "RocolaOs", "GANCHOS.tsv")


def filas():
    out = []
    for l in open(MAN, encoding="utf-8", newline=""):
        t = l[:-1] if l.endswith("\n") else l
        if not t or t.startswith("#"): continue
        c = t.split("\t")
        if len(c) == 5: out.append(c)
    return out


def lineas_de(ruta):
    b = open(ruta, "rb").read()
    return b.split(b"\n")


def sin_cr(l): return l[:-1] if l.endswith(b"\r") else l


def donde(ls, texto):
    t = texto.encode("utf-8")
    return [i for i, l in enumerate(ls) if sin_cr(l) == t or (i == 0 and sin_cr(l[3:]) == t and l.startswith(b"\xef\xbb\xbf"))]


def cmd_lineas():
    cache = {}; cambios = 0; mal = 0; sal = []
    for l in open(MAN, encoding="utf-8", newline=""):
        t = l[:-1] if l.endswith("\n") else l
        c = t.split("\t")
        if not t or t.startswith("#") or len(c) != 5: sal.append(l); continue
        ruta = os.path.join(XP, c[1])
        if ruta not in cache: cache[ruta] = lineas_de(ruta)
        d = donde(cache[ruta], c[4])
        if len(d) != 1:
            print("MAL %s: su linea de ahora esta %d veces en %s" % (c[0], len(d), c[1])); mal += 1; sal.append(l); continue
        if d[0] + 1 != int(c[2]): cambios += 1; c[2] = str(d[0] + 1); l = "\t".join(c) + "\n"
        sal.append(l)
    open(MAN, "w", encoding="utf-8", newline="").write("".join(sal))
    print("ganchos que cambiaron de linea: %d; sin encontrar: %d" % (cambios, mal))
    return 1 if mal else 0


def cmd_quita(carpeta):
    fs = filas(); archivos = sorted(set(c[1] for c in fs))
    if os.path.exists(carpeta) and os.listdir(carpeta): print("la carpeta %s no esta vacia" % carpeta); return 1
    for a in archivos:
        d = os.path.join(carpeta, a); os.makedirs(os.path.dirname(d), exist_ok=True); shutil.copy2(os.path.join(XP, a), d)
    n = 0
    for a in archivos:
        ruta = os.path.join(XP, a); ls = lineas_de(ruta)
        for c in fs:
            if c[1] != a: continue
            d = donde(ls, c[4])
            if len(d) != 1: print("MAL %s: su linea de ahora esta %d veces en %s (corre antes «lineas»)" % (c[0], len(d), a)); return 1
            i = d[0]; cr = b"\r" if ls[i].endswith(b"\r") else b""
            bom = b"\xef\xbb\xbf" if i == 0 and ls[i].startswith(b"\xef\xbb\xbf") else b""
            ls[i] = bom + c[3].encode("utf-8") + cr; n += 1
        open(ruta, "wb").write(b"\n".join(ls))
    print("%d ganchos devueltos en %d archivos; los de verdad, guardados en %s" % (n, len(archivos), carpeta))
    return 0


def cmd_pon(carpeta):
    n = 0
    for raiz, _, nombres in os.walk(carpeta):
        for nombre in nombres:
            o = os.path.join(raiz, nombre); rel = os.path.relpath(o, carpeta)
            shutil.copy2(o, os.path.join(XP, rel)); n += 1
    print("%d archivos vueltos a poner" % n)
    return 0


def main():
    a = sys.argv[1:]
    if a[:1] == ["lineas"] and len(a) == 1: return cmd_lineas()
    if a[:1] == ["quita"] and len(a) == 2: return cmd_quita(a[1])
    if a[:1] == ["pon"] and len(a) == 2: return cmd_pon(a[1])
    print("uso: ganchos_base.py lineas | quita CARPETA | pon CARPETA"); return 2


if __name__ == "__main__":
    sys.exit(main())
