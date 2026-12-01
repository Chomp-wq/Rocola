#!/usr/bin/env python3
# biblioteca.py DATOS0 DESTINO: una biblioteca de prueba para la rocola entera con la musica de ejemplo (musica.tsv): la carpeta de datos de partida
# (DATOS0, con musica/ y rocola_teclas.txt) y, en musica/, una carpeta «Artista - Disco» por cada artista que esta en el disco, con las canciones
# marcadas «+» como MP3 (un mismo archivo inventado, con enlaces duros: no pesan). Nada de musica de verdad.
import os, shutil, sys

datos0, destino = sys.argv[1], sys.argv[2]
aqui = os.path.dirname(os.path.realpath(__file__))
shutil.rmtree(destino, ignore_errors=True)
shutil.copytree(datos0, destino, ignore=shutil.ignore_patterns("musica"))
mp3 = None
for raiz, _, archivos in os.walk(os.path.join(datos0, "musica")):
    for a in archivos:
        if a.endswith(".mp3"): mp3 = os.path.join(raiz, a); break
    if mp3: break
base = os.path.join(destino, "musica"); os.makedirs(base)
n = 0
def limpio(s):   # nombres de archivo seguros
    return "".join(c for c in s if c not in '/\\:*?"<>|').strip().rstrip(".")
for linea in open(os.path.join(aqui, "musica.tsv"), encoding="utf-8"):
    f = linea.rstrip("\n").split("\t")
    if len(f) < 5 or f[3] != "1": continue
    carpeta = os.path.join(base, limpio(f[0]) + " - Grandes Exitos")
    os.makedirs(carpeta, exist_ok=True)
    k = 0
    for t in f[4].split("|"):
        if t[0] != "+": continue
        k += 1
        os.link(mp3, os.path.join(carpeta, "%02d %s.mp3" % (k, limpio(t[1:]))))
        n += 1
print("%d canciones en %s" % (n, base))
