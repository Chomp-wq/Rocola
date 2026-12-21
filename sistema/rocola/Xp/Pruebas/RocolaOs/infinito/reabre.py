# (fiesta-9) Reabrir con una del infinito sonando (lo llama prueba.sh): reabre.py antes|despues|apagado ENLACE_DUENO DATOS APUNTE.json
import json, os, sys, time, urllib.request, urllib.parse
fase, D, DATOS, AP = sys.argv[1:5]
mal = 0
def si(t, c):
    global mal
    print(('BIEN  ' if c else 'MAL   ') + t); mal += 0 if c else 1
def pide(ruta, q=None, metodo='GET'):
    url = D + '/api/' + ruta + ('?' + urllib.parse.urlencode(q) if q else '')
    r = urllib.request.Request(url, method=metodo, data=b'' if metodo == 'POST' else None)
    with urllib.request.urlopen(r, timeout=20) as f: return json.loads(f.read().decode())
def estado():
    try: return pide('estado').get('pedir', {})
    except Exception: return {}
def espera(cond, seg):
    fin = time.time() + seg
    p = estado()
    while time.time() < fin and not cond(p):
        time.sleep(0.7); p = estado()
    return p
def suena(p): return p.get('suena') or {}
if fase == 'antes':
    pide('pedir/infinito', {'on': '1'}, 'POST')
    p = espera(lambda p: suena(p).get('de') == 'infinito', 90)
    a = suena(p).get('t')
    p = espera(lambda p: suena(p).get('de') == 'infinito' and suena(p).get('t') != a, 45)   # (recien empezada: que no se acabe al cerrar)
    si('antes de reabrir suena una del infinito: «%s», %s creditos' % (suena(p).get('t'), p.get('creditos')), suena(p).get('de') == 'infinito')
    time.sleep(1.5)
    json.dump({'t': suena(p).get('t'), 'c': p.get('creditos')}, open(AP, 'w'))
else:
    antes = json.load(open(AP))
    p = espera(lambda p: p.get('creditos') is not None, 120)
    if fase == 'despues':
        p = espera(lambda p: bool(suena(p)), 30)
        si('tras reabrir sigue la misma: «%s» (%s)' % (suena(p).get('t'), suena(p).get('de')), suena(p).get('t') == antes['t'] and suena(p).get('de') == 'infinito')
        si('sin creditos de mas ni de menos (%s y %s)' % (antes['c'], p.get('creditos')), p.get('creditos') == antes['c'])
        b = open(os.path.join(DATOS, 'rocola_os_bitacora.txt'), encoding='utf-8', errors='replace').read()
        si('la bitacora dice que siguio', 'tras reabrir sigue' in b)
        p = espera(lambda p: bool(suena(p)) and suena(p).get('t') != antes['t'], 60)
        si('y el infinito continua despues: «%s»' % suena(p).get('t'), suena(p).get('de') == 'infinito' and suena(p).get('t') != antes['t'])
    else:
        time.sleep(8); p = estado()
        si('con el infinito apagado no sigue la suya (suena %s), sin creditos de mas (%s y %s)' % (suena(p).get('t'), antes['c'], p.get('creditos')), not suena(p).get('t') and p.get('creditos') == antes['c'])
sys.exit(1 if mal else 0)
