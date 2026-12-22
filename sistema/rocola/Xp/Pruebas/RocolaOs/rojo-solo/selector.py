#!/usr/bin/env python3
# (la 59) lo usa selector.sh: el celular enlaza y mueve «Buscar y pedir ayuda» con la rocola en la pared.  selector.py URL PROVISIONAL DATOS SEGUNDO...
import json, os, sys, time, urllib.error, urllib.parse, urllib.request
B, P, D = sys.argv[1], sys.argv[2], sys.argv[3]
T0 = float(sys.argv[4]); veces = [(float(x.split(':')[0]), int(x.split(':')[1])) for x in sys.argv[5:]]
def pide(url, post=False):
    r = urllib.request.Request(url, method='POST' if post else 'GET', data=b'' if post else None)
    with urllib.request.urlopen(r, timeout=20) as f: return json.loads(f.read().decode())
for _ in range(100):   # la rocola tarda en abrir el puerto
    try: urllib.request.urlopen(B + '/', timeout=3); break
    except urllib.error.HTTPError: break
    except Exception: time.sleep(0.2)
K = pide(B + '/e/' + P + '/enlaza?nombre=Telefono%20del%20Dueno', True)['llave']; T = B + '/t/' + K + '/api/ajustes'
def busca():
    for p in range(8):
        try: j = pide(T + '/ver?' + urllib.parse.urlencode({'s': 'pantalla', 'p': p, 'h': '', 'fresco': 1}))
        except Exception: continue
        for ti, t in enumerate(j['aj']['t']):
            for fi, f in enumerate(t['f']):
                if f.get('n') == 'Buscar y pedir ayuda': return p, ti, fi, f
    return None
b = busca()
if not b: print('NO el celular tiene «Buscar y pedir ayuda»'); sys.exit(1)
p, ti, fi, f = b; print('OK el celular tiene «Buscar y pedir ayuda»: ' + json.dumps(f, ensure_ascii=False)[:260])
for seg, v in veces:
    time.sleep(max(0, T0 + seg - time.time()))
    pide(T + '/pon?' + urllib.parse.urlencode({'s': 'pantalla', 'p': p, 'h': '', 't': ti, 'f': fi, 'n': 'Buscar y pedir ayuda', 'v': v}), True)
    time.sleep(1.2)
    os_ = open(os.path.join(D, 'rocola_os.txt'), encoding='utf-8', errors='replace').read()
    print(('OK' if 'menu_rojo=%d' % v in os_ else 'NO') + ' desde el celular queda menu_rojo=%d' % v)
