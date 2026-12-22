#!/usr/bin/env python3
# entera.sh: abre la rocola de prueba (la de telefono59-nuevo/api.py) y el navegador (entera.mjs). El navegador pide por su salida lo que solo se hace
# desde fuera («PIDE que»): reabrir, quitar el telefono, mirar el apagado fingido; se le contesta por su entrada.
import atexit, hashlib, os, signal, subprocess, sys, time
G = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(G, '..', 'telefono59-nuevo'))
os.environ.setdefault('ESCENAS', 'principal')
import api as A

FOTOS, PW = os.environ['FOTOS'], os.environ['PW_DIR']
urls = lambda: ('%s/t/%s' % (A.B, A.KD), '%s/t/%s' % (A.B, A.KE))

def navega(r, fase, *mas, pide=None):
    n = subprocess.Popen(['node', os.path.join(G, 'entera.mjs'), fase, *urls(), FOTOS, PW, *mas], stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True)
    vio = False
    for l in n.stdout:
        l = l.rstrip('\n')
        if l.startswith('PIDE '):
            resp = 'ok'
            try: resp = pide(l[5:])
            except Exception as ex: A.si('atender «%s»' % l[5:], False, ex); resp = 'mal'
            n.stdin.write(str(resp) + '\n'); n.stdin.flush()
        elif l.startswith('BIEN  '): A.bien += 1; print(l, flush=True)
        elif l.startswith('MAL   '): A.mal += 1; print(l, flush=True)
        else: print('      ' + l[:300], flush=True)
        vio = vio or l.startswith('FIN')
    A.si('el navegador de «%s» termina' % fase, n.wait() == 0 and vio, n.returncode)

def llaves(r, f):   # cambia el archivo de telefonos con la rocola cerrada
    p = os.path.join(r.d, 'rocola_telefonos_llave.txt')
    t = f(open(p, encoding='utf-8').read().splitlines(True))
    open(p, 'w', encoding='utf-8').write(''.join(t))

def pide_de(r):
    def atiende(q):
        if q == 'reabre':           # como «Reiniciar» o una caida: SIGUSR1 conserva creditos y fila
            r.cierra(signal.SIGUSR1); return 'ok' if r.arranca() else 'mal'
        if q == 'apagon':           # como el boton de encendido (lo que hace el guion de verdad): SIGTERM borra
            r.cierra(signal.SIGTERM); return 'ok' if r.arranca() else 'mal'
        if q == 'quita':            # el telefono del dueno deja de estar enlazado
            r.cierra(signal.SIGUSR1)
            h = hashlib.sha256(A.KD.encode()).hexdigest()
            llaves(r, lambda ls: [l for l in ls if not l.startswith(h)])
            return 'ok' if subprocess_arranca(r) else 'mal'
        if q == 'apagado': return 'si' if A.espera(lambda: os.path.exists(os.path.join(r.dir, 'apagado.txt')), 15) else 'no'
        if q == 'reiniciado': return 'si' if A.espera(lambda: os.path.exists(os.path.join(r.dir, 'reinicio.txt')), 15) else 'no'
        if q == 'vivo': return 'si' if r.p.poll() is None else 'no'
        return 'mal'
    return atiende

def subprocess_arranca(r):   # sin el telefono del dueno, se espera con el del encargado
    k, A.KD = A.KD, A.KE
    try: return r.arranca()
    finally: A.KD = k

def extra_letra():
    A.lrclib()
    return {'ROCOLA_LETRA_API': 'http://127.0.0.1:%d' % (A.PUERTO + 9), 'ROCOLA_RED_PRUEBA': '1'}

def escena_principal():
    print('== principal (la pagina entera: dueno y encargado, reabrir, telefono quitado, reiniciar y apagar)')
    r = A.Rocola('principal', extra=extra_letra())
    if not r.arranca(A.pagadas(3)): return
    A.espera(lambda: A.estado().get('creditos') is not None and len(A.fila()) >= 2, 40)
    time.sleep(3)
    navega(r, 'principal', pide=pide_de(r))
    r.cierra()
    b = r.bitacora()
    A.si('ninguna llave en la bitacora ni en la salida', A.KD not in b and A.KE not in b and A.KD not in open(r.dir + '/salida.txt', errors='replace').read())
    m = [l for l in b.splitlines() if 'Exception' in l and 'HttpRequestException' not in l]   # (sin internet en la prueba)
    A.si('sin excepciones en la bitacora', not m, m[:3])

def escena_apaga():
    print('== apaga (reiniciar y apagar desde la hoja; ejecutores falsos)')
    r = A.Rocola('apaga')
    if not r.arranca(A.pagadas(3)): return
    time.sleep(18)
    navega(r, 'apaga', pide=pide_de(r))
    r.cierra()

def escena_enlazar():
    for segura in (0, 1):
        print('== enlazar (%s)' % ('la llave que no viaja: /e/ y /s/' if segura else 'normal: /e/ y /t/'))
        r = A.Rocola('enlazar%d' % segura, ajustes='telefono_seguro=%d\n' % segura)
        prov = os.path.join(r.dir, 'prov.txt')
        r.extra = {'ROCOLA_TELEFONO_PROV_ARCHIVO': prov}
        F3 = '17+114'
        if not r.arranca('6:%s,8.5:toca:UnicaSeccion:telefono' % F3): continue   # (la ventana del QR se queda abierta: al cerrarla el QR ya no vale)
        if not A.espera(lambda: os.path.exists(prov) and os.path.getsize(prov) > 0, 60):
            A.si('la rocola ensena el QR de enlazar', False); r.cierra(); continue
        p = open(prov).read().strip()
        navega(r, 'enlazar', A.B + ('/e/#' if segura else '/e/') + p, str(segura), pide=pide_de(r))
        r.cierra()

def escena_spotify():
    print('== spotify (API web y Soloist FALSOS: poner, disco, artista, frenado)')
    api, falso = os.environ.get('API', '/tmp/g1tel-api'), os.environ.get('FALSO', '/tmp/g1tel-falso')
    sx = os.path.join(G, '..', 'spotify-xp')
    r = A.Rocola('spotify', ajustes='spotify=1\n')
    with open(os.path.join(r.d, 'rocola_spotify_api.txt'), 'w') as f: f.write('client_id=id-de-prueba\nclient_secret=secreto-de-prueba\n')
    os.chmod(os.path.join(r.d, 'rocola_spotify_api.txt'), 0o600)
    puerto = A.PUERTO + 8; od = os.path.join(r.dir, 'api'); os.makedirs(od); os.makedirs(os.path.join(r.dir, 'soloist'))
    ap = subprocess.Popen(['dotnet', api + '/api-falsa.dll', str(puerto), od, 'id-de-prueba', 'secreto-de-prueba', 'refresco-1'], stdout=open(od + '/salida.txt', 'w'), stderr=subprocess.STDOUT)
    atexit.register(ap.kill)
    A.espera(lambda: os.path.exists(od + '/listo'), 20)
    B2 = 'http://127.0.0.1:%d' % puerto
    r.extra = {'ROCOLA_SPOTIFY_API': B2 + '/v1', 'ROCOLA_SPOTIFY_CUENTAS': B2, 'ROCOLA_CATALOGO_URL': B2 + '/catalogo', 'ROCOLA_PORTADAS_CATALOGO': B2, 'ROCOLA_SOLOIST_DATOS': os.path.join(r.dir, 'soloist'),
               'ROCOLA_SOLOIST_BIN': sx + '/vigilante-falso.sh', 'SOLOIST_FALSO_BIN': falso, 'SOLOIST_FALSO_LOG': r.dir + '/falso.txt', 'VIGILANTE_FALSO_LOG': r.dir + '/vigilante.txt'}
    if not r.arranca(): return
    A.espera(lambda: A.get('api/c59/buscar', q='inventad').get('spotify'), 60)
    def atiende(q):
        if q == 'frena':
            import urllib.request
            urllib.request.urlopen(B2 + '/control/429?seg=60', timeout=10).read(); return 'ok'
        return pide_de(r)(q)
    navega(r, 'spotify', pide=atiende)
    r.cierra(); ap.kill()

for e in A.ESCENAS:
    try: globals()['escena_' + e]()
    except Exception as ex:
        import traceback; traceback.print_exc(); A.si('la escena %s termina' % e, False, ex)
print('\n%d bien, %d mal' % (A.bien, A.mal))
sys.exit(1 if A.mal else 0)
