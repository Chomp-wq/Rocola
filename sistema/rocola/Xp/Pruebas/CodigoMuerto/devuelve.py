#!/usr/bin/env python3
# devuelve.py ANTES DESPUES ARCHIVO(desde el repositorio) TEXTO...: vuelve a poner en ARCHIVO los trozos quitados entre los commits ANTES y
# DESPUES que contienen alguno de los TEXTO (el nombre de un miembro). Para devolver lo que una limpieza quito de mas.
import subprocess, sys, re, tempfile, os
REPO = os.path.abspath(os.path.join(os.path.dirname(os.path.realpath(__file__)), '../../../../..'))
antes, despues, arch = sys.argv[1], sys.argv[2], sys.argv[3]; textos = sys.argv[4:]
d = subprocess.run(['git', '-C', REPO, 'diff', '-U3', antes, despues, '--', arch], capture_output=True).stdout
cab, *trozos = re.split(rb'(?m)^(?=@@ )', d)
elegidos = [t for t in trozos if any(any(x.encode() in l for x in textos) for l in t.split(b'\n') if l.startswith(b'-'))]
if not elegidos: print('nada que devolver en', arch, textos); sys.exit(1)
p = tempfile.NamedTemporaryFile(delete=False, suffix='.patch'); p.write(cab + b''.join(elegidos)); p.close()
r = subprocess.run(['git', '-C', REPO, 'apply', '-R', '--recount', '--whitespace=nowarn', p.name], capture_output=True)
os.unlink(p.name)
print(arch, ':', len(elegidos), 'trozo(s) devuelto(s)' if r.returncode == 0 else 'NO SE PUDO: ' + r.stderr.decode()[:300])
sys.exit(r.returncode)
