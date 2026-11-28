#!/usr/bin/env python3
# medir.py ARCHIVO ORDEN...: corre la orden y escribe en ARCHIVO los segundos de CPU (usuario+sistema) de ella y de todo lo que lanzo (no hay /usr/bin/time).
import resource
import subprocess
import sys

r = subprocess.call(sys.argv[2:])
u = resource.getrusage(resource.RUSAGE_CHILDREN)
open(sys.argv[1], "w").write("%.2f\n" % (u.ru_utime + u.ru_stime))
sys.exit(r)
