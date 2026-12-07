#!/usr/bin/env python3
# QUE OCUPA LA MEMORIA DE C (la 53, encargo M): los trozos de la arena principal de malloc ([heap]) de un rocola-xp vivo, en uso y libres,
# por tamano, con los primeros bytes de unos de cada tamano. Con esto se encontro que lo que crecia sin fin eran trozos de 193 872 bytes:
# casillas de la pared horneadas (208x232 a 1280x1024) que nadie soltaba (gancho g921). Lee /proc/PID/mem con el proceso PARADO (SIGSTOP
# mientras lee: un segundo o dos; despues SIGCONT). Solo la arena principal (la del hilo de la pantalla): las demas arenas no las recorre.
#   trozos.py PID [N]        (N: cuantos tamanos ensena, 25 de fabrica)
# Para saber QUIEN pide un tamano: gdb -p PID con un punto de parada condicional en malloc/calloc (ver el informe de la 53, INFORME-M.md).
import collections, os, signal, struct, sys

pid = int(sys.argv[1]); cuantos = int(sys.argv[2]) if len(sys.argv) > 2 else 25
a = b = None
for l in open('/proc/%d/maps' % pid):
    if l.rstrip().endswith('[heap]'):
        r = l.split()[0].split('-'); a, b = int(r[0], 16), int(r[1], 16)
if a is None: sys.exit('sin [heap]')
os.kill(pid, signal.SIGSTOP)
try:
    with open('/proc/%d/mem' % pid, 'rb', 0) as m:
        m.seek(a); data = m.read(b - a)
finally:
    os.kill(pid, signal.SIGCONT)
n = len(data); off = 0
uso = collections.Counter(); usoB = collections.Counter(); lib = collections.Counter(); libB = collections.Counter(); ej = collections.defaultdict(list)
while off + 16 <= n:
    cs = struct.unpack_from('<Q', data, off + 8)[0] & ~7
    if cs < 32 or off + cs + 16 > n: break   # (el de arriba, «top»)
    enuso = struct.unpack_from('<Q', data, off + cs + 8)[0] & 1
    if enuso:
        uso[cs] += 1; usoB[cs] += cs
        if len(ej[cs]) < 2: ej[cs].append(data[off + 16: off + 40].hex())
    else:
        lib[cs] += 1; libB[cs] += cs
    off += cs
print("[heap] %.0f MB: en uso %.0f MB en %d trozos; libres %.0f MB en %d" % (n / 1048576, sum(usoB.values()) / 1048576, sum(uso.values()),
      sum(libB.values()) / 1048576, sum(lib.values())))
print("en uso, los tamanos que mas pesan (bytes del trozo, cuantos, MB, primeros bytes):")
for k, v in usoB.most_common(cuantos):
    print("  %9d  %7d  %8.1f MB   %s" % (k, uso[k], v / 1048576, ' '.join(ej[k])))
