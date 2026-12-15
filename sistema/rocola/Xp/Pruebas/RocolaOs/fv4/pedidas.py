# pedidas.py DATOS MODO: un rocola_pedidas.txt de prueba (solo rutas y numeros)
import sys, datetime
d, modo = sys.argv[1], sys.argv[2]
M = d + "/musica/"
S = {"t1": M+"Otra Banda/01 Tema 1.mp3", "t2": M+"Otra Banda/02 Tema 2.mp3", "t3": M+"Otra Banda/03 Tema 3.mp3",
     "c1": M+"Los Ejemplos - Disco Uno/01 Cancion 1.mp3", "c2": M+"Los Ejemplos - Disco Uno/02 Cancion 2.mp3", "l": M+"Larga Duracion - Disco Largo/01 Larga.mp3"}
ahora = datetime.datetime.now()
ped = []  # (fecha, tanda, clave)
tanda = 0
if "juntas" in modo:
    base = ahora - datetime.timedelta(days=3)
    for k, grupo in enumerate([["t1","t2","c1"],["t1","t2","t3"],["c1","t1","t3"],["t1","c1","t2"],["l","c2"]]):
        tanda += 1
        for i, s in enumerate(grupo): ped.append((base + datetime.timedelta(hours=k*2, minutes=i*3), tanda, s))
if "hora" in modo:
    orden = ["t2","l","c1","t3","c2","t1"]
    for sem in range(1, 4):
        dia = ahora - datetime.timedelta(days=7*sem)
        for i, s in enumerate(orden):
            for r in range(6 - i):
                tanda += 1; ped.append((dia + datetime.timedelta(minutes=i*5+r), tanda, s))
ped.sort()
claves = []
for _, _, s in ped:
    if S[s] not in claves: claves.append(S[s])
print("pedidas=1")
for i, c in enumerate(claves): print("c|%d|%s" % (i, c))
for f, t, s in ped: print("p|%s|%d|%d" % (f.strftime("%Y%m%d%H%M"), t, claves.index(S[s])))
