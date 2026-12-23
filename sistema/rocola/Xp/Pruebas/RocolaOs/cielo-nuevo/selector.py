#!/usr/bin/env python3
# lo usa selector.sh: el celular mueve «Estilo del cielo» con la rocola abierta.  selector.py URL PROVISIONAL DATOS T0 SEGUNDO:VALOR...
import json, os, sys, time, urllib.error, urllib.parse, urllib.request
B, P, D = sys.argv[1], sys.argv[2], sys.argv[3]
T0 = float(sys.argv[4]); veces = [(float(x.split(':')[0]), int(x.split(':')[1])) for x in sys.argv[5:]]
N = 'Estilo del cielo'
def pide(url, post=False):
    r = urllib.request.Request(url, method='POST' if post else 'GET', data=b'' if post else None)
    with urllib.request.urlopen(r, timeout=30) as f: return json.loads(f.read().decode())
for _ in range(150):   # la rocola tarda en abrir el puerto
    try: urllib.request.urlopen(B + '/', timeout=3); break
    except urllib.error.HTTPError: break
    except Exception: time.sleep(0.2)
K = pide(B + '/e/' + P + '/enlaza?nombre=' + urllib.parse.quote('Teléfono del Dueño'), True)['llave']; T = B + '/t/' + K + '/api/ajustes'
def filas():
    j = pide(T + '/ver?' + urllib.parse.urlencode({'s': 'cielo', 'p': 5, 'h': '', 'fresco': 1}))
    for ti, t in enumerate(j['aj']['t']):
        for fi, f in enumerate(t['f']): yield ti, fi, f
b = next(((ti, fi, f) for ti, fi, f in filas() if f.get('n') == N), None)
if not b: print('NO el celular tiene «Estilo del cielo»'); sys.exit(1)
ti, fi, f = b; print('OK el celular tiene «Estilo del cielo»: ' + json.dumps(f, ensure_ascii=False)[:200])
for seg, v in veces:
    time.sleep(max(0, T0 + seg - time.time()))
    pide(T + '/pon?' + urllib.parse.urlencode({'s': 'cielo', 'p': 5, 'h': '', 't': ti, 'f': fi, 'n': N, 'v': v}), True)
    time.sleep(1.5)
    os_ = open(os.path.join(D, 'rocola_os.txt'), encoding='utf-8', errors='replace').read()
    print(('OK' if 'cielo_nuevo=%d' % v in os_ else 'NO') + ' desde el celular queda cielo_nuevo=%d' % v)
    luz = next((f for _, _, f in filas() if f.get('n', '').startswith('Su luz')), {})
    gris = 'Solo con el estilo' in json.dumps(luz, ensure_ascii=False)
    print(('OK' if gris == (v == 0) else 'NO') + ' la fila de la luz ' + ('apagada con su motivo' if gris else 'encendida'))
