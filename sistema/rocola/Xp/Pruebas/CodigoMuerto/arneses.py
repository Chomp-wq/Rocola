#!/usr/bin/env python3
# arneses.py ANTES DESPUES SALIDA QUITAR.tsv[,QUITAR2.tsv...] PROYECTO.csproj...: LO QUE UNA LIMPIEZA NO PUEDE SALTARSE. Las pruebas que se
# compilan aparte (Pruebas/**/*.csproj y ../Pruebas) meten fuentes del programa y llaman a miembros que el programa no usa: para la
# herramienta estan muertos, para esas pruebas no. Este guion compila cada PROYECTO (rutas desde sistema/rocola), lee los errores del
# compilador y devuelve al programa SOLO los miembros quitados (los de las listas QUITAR, entre los commits ANTES y DESPUES) que esos errores
# nombran; repite hasta que no cambie y al final lista los errores que quedan (los que no son de lo quitado).
import re, subprocess, os, sys, collections
AQUI = os.path.dirname(os.path.realpath(__file__))
R = os.path.abspath(os.path.join(AQUI, '../../..')) + '/'          # sistema/rocola/
antes, despues, O = sys.argv[1], sys.argv[2], sys.argv[3]
quit = []
for f in sys.argv[4].split(','):
    for l in open(f, encoding='utf-8'):
        c = l.rstrip('\n').split('\t'); ruta = c[4].split('(')[0].split('.')
        quit.append({'arch': c[0], 'clase': c[3], 'nombre': c[4], 'miembro': ruta[-1], 'tipo': ruta[-2] if len(ruta) > 1 else ''})
proyectos = sys.argv[5:]
os.makedirs(O, exist_ok=True)
devueltos = set()
for vuelta in range(6):
    pares = set(); otros = collections.Counter()
    for p in proyectos:
        n = p.replace('/', '_').replace('.csproj', '')
        r = subprocess.run(['nice', '-n', '5', 'dotnet', 'build', R + p, '-c', 'Release', '-o', O + '/bin-' + n, '--disable-build-servers'], capture_output=True, text=True)
        subprocess.run(['rm', '-rf', O + '/bin-' + n])
        errs = sorted(set(l.split(' [/')[0] for l in r.stdout.split('\n') if ' error ' in l))
        open(O + '/' + n + '.log', 'w').write('\n'.join(errs) + '\n')
        for e in errs:
            m = re.search(r"error CS(0117|1061|1929): '([^']+)' does not contain a definition for '([^']+)'", e)
            if m: pares.add((m.group(2).split('.')[-1], m.group(3))); continue
            m = re.search(r"error CS7036: .* of '([A-Za-z0-9_.]+)\.([A-Za-z0-9_]+)\(", e)
            if m: pares.add((m.group(1).split('.')[-1], m.group(2))); continue
            m = re.search(r"^(.*?)\((\d+),(\d+)\): error CS(1503|0103|1501|1729)", e)
            if m:
                try: linea = open(m.group(1), encoding='utf-8', errors='replace').read().split('\n')[int(m.group(2)) - 1]
                except Exception: linea = ''
                for t, mm in re.findall(r'([A-Za-z_][A-Za-z0-9_]*)\.([A-Za-z_][A-Za-z0-9_]*)\s*\(', linea): pares.add((t, mm))
                for t in re.findall(r'new\s+(?:[A-Za-z0-9_.]+\.)?([A-Za-z_][A-Za-z0-9_]*)\s*\(', linea): pares.add((t, t))
                mn = re.search(r"The name '([^']+)' does not exist", e)
                if mn: pares.add(('', mn.group(1)))
                continue
            otros[re.sub(r'^.*?: error ', 'error ', e)[:110]] += 1
    nuevos = 0
    for t, mm in sorted(pares):
        for q in quit:
            if q['miembro'] != mm: continue
            if t and q['tipo'] != t and q['clase'] != 'constructor' and t not in q['nombre']: continue
            k = (q['arch'], mm)
            if k in devueltos: continue
            r = subprocess.run(['python3', AQUI + '/devuelve.py', antes, despues, 'sistema/rocola/Xp/' + q['arch'], mm], capture_output=True, text=True)
            devueltos.add(k)
            if 'devuelto' in r.stdout: nuevos += 1; print('vuelta', vuelta, 'devuelto', q['nombre'][:90], '<-', t + '.' + mm, flush=True)
    print('vuelta', vuelta, ': pares pedidos', len(pares), 'devueltos nuevos', nuevos, flush=True)
    if nuevos == 0:
        print('ERRORES QUE QUEDAN (no son de lo quitado, o no se supo atar):')
        for k, v in otros.most_common(25): print('  ', v, k)
        for t, mm in sorted(pares): print('   sin atar:', t + '.' + mm)
        break
