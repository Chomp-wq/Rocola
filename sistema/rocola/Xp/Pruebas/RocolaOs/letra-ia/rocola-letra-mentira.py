#!/usr/bin/env python3
# UN rocola-letra DE MENTIRA para --prueba-letra-ia: habla el mismo protocolo (--version y --mide) y hace lo que diga $ROCOLA_MENTIRA_DIR/modo:
#   bien (desfase -1,8 s; el tercer renglon con U=0), bien0 (sin desfase), nosegura, muere (a medias), nunca, basura, nocuadra, tarda (6 s y bien),
#   ilegal (se mata con SIGILL mientras no venga ROCOLA_LETRA_SIN_XOP=1; con el, bien), ilegal-siempre
# En $ROCOLA_MENTIRA_DIR/veces apunta un renglon por cada vez: «PID CABECERA».
import os, signal, sys, time
if sys.argv[1:] == ["--version"]:
    v = os.path.join(os.environ["ROCOLA_MENTIRA_DIR"], "version")   # (la 65: un programa mas nuevo; sin el archivo, el 1)
    print("rocola-letra " + (open(v).read().strip() if os.path.exists(v) else "1"))
    sys.exit(0)
if sys.argv[1:] != ["--mide"]:
    sys.exit(2)
d = os.environ["ROCOLA_MENTIRA_DIR"]
modo = open(os.path.join(d, "modo")).read().strip()
e = sys.stdin.buffer
cab = e.readline().decode("ascii").split()
assert cab[0] == "LETRA1" and len(cab) == 5, cab
with open(os.path.join(d, "veces"), "a") as f:
    f.write("%d %s\n" % (os.getpid(), " ".join(cab)))
if modo == "ilegal-siempre" or (modo == "ilegal" and os.environ.get("ROCOLA_LETRA_SIN_XOP") != "1"):
    signal.signal(signal.SIGILL, signal.SIG_DFL)
    os.kill(os.getpid(), signal.SIGILL)
versos = []
for _ in range(int(cab[3])):
    t, texto = e.readline().decode("utf-8").rstrip("\n").split("\t", 1)
    ini, fin = map(float, t.split())
    versos.append((ini, fin, texto.split()))
if modo == "muere":
    e.read(100000)
    sys.stderr.write("me muero a medias\n")
    sys.exit(3)
n = 0
while True:
    b = e.read(65536)
    if not b:
        break
    n += len(b)
assert n % 4 == 0 and n > 4 * 8000
if modo == "nunca":
    time.sleep(1000)
if modo == "basura":
    print("esto no es")
    sys.exit(0)
if modo == "tarda":
    time.sleep(6)
if modo == "nosegura":
    print("OK idioma=otro usa=0 seguridad=0.1 desfase=0 renglones=0/%d cpu=1 memoria=200 porque=otro-idioma" % len(versos))
    for i, (ini, fin, pal) in enumerate(versos):
        print(i, 0, "0.0", " ".join("%.3f" % (ini + q * 0.3) for q in range(len(pal))), "%.3f" % (ini + len(pal) * 0.3))
    sys.exit(0)
des = 0.0 if modo == "bien0" else -1.8
print("OK idioma=es usa=1 seguridad=0.9 desfase=%.2f renglones=%d/%d cpu=2.5 memoria=210 porque=bien" % (des, len(versos) - 1, len(versos)))
for i, (ini, fin, pal) in enumerate(versos):
    base = max(0.0, ini + des + (25.0 if modo == "nocuadra" else 0.1))
    print(i, 0 if i == 2 else 1, "0.8", " ".join("%.3f" % (base + q * 0.25) for q in range(len(pal))), "%.3f" % (base + len(pal) * 0.25))
