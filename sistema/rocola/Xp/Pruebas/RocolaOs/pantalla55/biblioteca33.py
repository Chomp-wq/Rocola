#!/usr/bin/env python3
# La 55, F33 (portada_paquete): una biblioteca INVENTADA del tamano de la del bar (8 432 discos) SIN PORTADAS, cuyos nombres salen en buena parte del
# catalogo de verdad, para medir cuanto tarda y cuanta memoria pide el indice de las portadas del paquete. Ocupa poco: cada disco tiene UNA cancion
# (un enlace duro a la misma maestra). Lo mismo cada vez (semilla fija).
#   biblioteca33.py CATALOGO.tsv.gz MAESTRA.mp3 DESTINO [DISCOS]
#   De los discos: 55 % «Artista - Disco» tal cual el catalogo, 10 % con una marca de edicion («(Deluxe Edition)», «[Remastered 2011]»...),
#   5 % sin acentos y en mayusculas, 30 % inventados (no estan en el catalogo).
import gzip, os, random, shutil, sys, unicodedata

cat, maestra, destino = sys.argv[1], sys.argv[2], sys.argv[3]
nd = int(sys.argv[4]) if len(sys.argv) > 4 else 8432
pares = []
art = None
with gzip.open(cat, "rt", encoding="utf-8") as f:
    for r in f:
        c = r.rstrip("\n").split("\t")
        if c[0] == "A" and len(c) > 1: art = c[1]
        elif c[0] == "D" and art and len(c) > 1: pares.append((art, c[1]))
        elif c[0] == "L": pass
r = random.Random(55)
MARCAS = [" (Deluxe Edition)", " [Remastered 2011]", " (Edición Especial)", " (25th Anniversary Edition)", " (Expanded Edition)", " [Bonus Track Version]"]
SIL = ["ra", "mo", "li", "ta", "ve", "su", "no", "ca", "pe", "di", "lu", "ro", "sa", "mi", "te", "ga", "bel", "dor", "man", "quin"]
def inventado():
    a = "".join(r.choice(SIL) for _ in range(r.randrange(2, 4))).capitalize() + " " + "".join(r.choice(SIL) for _ in range(3)).capitalize()
    return a, " ".join("".join(r.choice(SIL) for _ in range(r.randrange(2, 4))) for _ in range(r.randrange(1, 4))).capitalize()
def sinacentos(s):
    return "".join(ch for ch in unicodedata.normalize("NFD", s) if unicodedata.category(ch) != "Mn").upper()
def limpio(s):
    return "".join(ch for ch in s if ch not in '/\\:*?"<>|\t\n').strip().rstrip(".")
base = os.path.join(destino, "musica")
shutil.rmtree(base, ignore_errors=True); os.makedirs(base)
hechos = {"tal cual": 0, "con edicion": 0, "sin acentos": 0, "inventado": 0}
d = 0
while d < nd:
    k = r.random()
    if k < 0.70 and pares:
        a, n = pares[r.randrange(len(pares))]
        if k < 0.55: tipo = "tal cual"
        elif k < 0.65: tipo = "con edicion"; n = n + r.choice(MARCAS)
        else: tipo = "sin acentos"; a, n = sinacentos(a), sinacentos(n)
    else:
        tipo = "inventado"; a, n = inventado()
    a, n = limpio(a), limpio(n)
    if not a or not n or " - " in a: continue
    c = os.path.join(base, (a + " - " + n)[:200])
    if os.path.exists(c): continue
    os.makedirs(c)
    os.link(maestra, os.path.join(c, "01 Cancion.mp3"))
    hechos[tipo] += 1; d += 1
print("%d discos en %s: %s (del catalogo de %d discos)" % (d, base, ", ".join("%d %s" % (v, k) for k, v in hechos.items()), len(pares)))
