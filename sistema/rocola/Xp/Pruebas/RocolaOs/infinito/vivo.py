# El infinito por la API del telefono (lo llama prueba.sh): vivo.py ENLACE_DUENO ENLACE_ENCARGADO CARPETA_DE_DATOS
import json, os, sys, time, urllib.request, urllib.error, urllib.parse
D, E, DATOS = sys.argv[1], sys.argv[2], sys.argv[3]
nb = nm = 0
def si(t, c):
    global nb, nm
    print(('BIEN  ' if c else 'MAL   ') + t); nb += 1 if c else 0; nm += 0 if c else 1
def pide(T, ruta, q=None, metodo='GET'):
    url = T + '/api/' + ruta + ('?' + urllib.parse.urlencode(q) if q else '')
    time.sleep(0.25)
    r = urllib.request.Request(url, method=metodo, data=b'' if metodo == 'POST' else None)
    try:
        with urllib.request.urlopen(r, timeout=20) as f: return f.status, json.loads(f.read().decode())
    except urllib.error.HTTPError as e:
        try: return e.code, json.loads(e.read().decode())
        except Exception: return e.code, {}
def estado(): return pide(D, 'estado')[1].get('pedir', {})
def bitacora():
    try: return open(os.path.join(DATOS, 'rocola_os_bitacora.txt'), encoding='utf-8', errors='replace').read()
    except Exception: return ''
def espera(cond, seg):
    fin = time.time() + seg
    while time.time() < fin:
        p = estado()
        if cond(p): return p
        time.sleep(0.7)
    return estado()

p0 = estado()
si('el estado trae «inf» (la funcion de fabrica) y arranca apagado: ' + json.dumps(p0.get('inf')), p0.get('inf') is not None and p0['inf'].get('on') is False)
c0 = p0.get('creditos')
cod, _ = pide(E, 'pedir/infinito', {'on': '1'}, 'POST')
si('el encargado no puede encender el infinito (' + str(cod) + ')', cod == 403)
# una a mano primero (la semilla): desde el telefono del dueno
cod, j = pide(D, 'pedir/buscar', {'q': 'cometas'})
loc = j.get('busca', {}).get('local', []) if cod == 200 else []
if loc:
    cod, j = pide(D, 'pedir/poner', {'id': loc[0]['id']}, 'POST')
si('se puso una a mano (' + str(cod) + ')', cod == 200)
cod, j = pide(D, 'pedir/infinito', {'on': '1'}, 'POST')
si('el dueno enciende el infinito (' + str(cod) + ')', cod == 200 and j.get('pedir', {}).get('inf', {}).get('on') is True)
time.sleep(1.5)
try: txt = open(os.path.join(DATOS, 'rocola_os.txt'), encoding='utf-8').read()
except Exception: txt = ''
si('se recuerda: infinito_on=1 en rocola_os.txt', 'infinito_on=1' in txt)
# que suene lo del infinito, sin cobrar (la de a mano dura 25 s)
p = espera(lambda p: (p.get('suena') or {}).get('de') == 'infinito' or any(x.get('de') == 'infinito' for x in p.get('cola', [])), 60)
si('el infinito puso una (suena o en la fila): ' + json.dumps(p.get('inf')), (p.get('suena') or {}).get('de') == 'infinito' or any(x.get('de') == 'infinito' for x in p.get('cola', [])))
p = espera(lambda p: (p.get('suena') or {}).get('de') == 'infinito', 60)
si('suena una del infinito: «' + str((p.get('suena') or {}).get('t')) + '»', (p.get('suena') or {}).get('de') == 'infinito')
si('sin cobrar: los creditos no cambiaron (' + str(c0) + ' y ' + str(p.get('creditos')) + ')', p.get('creditos') == c0)
# varias seguidas: no se calla, no repite y nunca los corridos
vistas = []
fin = time.time() + 150
while time.time() < fin:
    p = estado(); s = p.get('suena') or {}
    if s.get('de') == 'infinito' and (not vistas or vistas[-1] != (s.get('t'), s.get('a'))): vistas.append((s.get('t'), s.get('a')))
    if len(vistas) >= 5: break
    time.sleep(1)
print('      sonaron: ' + '; '.join('%s — %s' % v for v in vistas))
si('siguio sola: %d del infinito seguidas' % len(vistas), len(vistas) >= 4)
si('no repitio ninguna', len(set(vistas)) == len(vistas))
si('nunca «Banda Relámpago» (corridos)', all('Relámpago' not in (a or '') for t, a in vistas))
si('la bitacora dice lo que puso y por que', '[infinito]' in bitacora() and 'puntos' in bitacora())
# nada del infinito en el estado vivo
try: est = open(os.path.join(DATOS, 'rocola_estado.txt'), encoding='utf-8', errors='replace').read()
except Exception: est = ''
s = estado().get('suena') or {}
inf = [l for l in est.splitlines() if l.startswith(('sonando=I', 'cola=I'))]
si('del infinito, en el estado vivo solo la que suena (sonando=I; fiesta-9): ' + str(len(inf)), len(inf) <= 1 and all(l.startswith('sonando=I') for l in inf))
# el animo (Auto, Tranquilo, Movido): solo el dueno; se recuerda
cod, _ = pide(E, 'pedir/infinito', {'animo': '2'}, 'POST')
si('el encargado no puede cambiar el animo (' + str(cod) + ')', cod == 403)
# (bug infinito-5) cambiar el animo no saca de la fila la del infinito que ya espera (entro a 25 s o menos del final): vale desde la siguiente. Antes la quitaba
# (y si el cerebro tardaba en pensar otra, la que sonaba acababa sin siguiente) y la bitacora decia «se apago el infinito». Recien empezada una, con la suya en la fila:
p = espera(lambda p: (p.get('suena') or {}).get('de') == 'infinito', 40)
ya = (p.get('suena') or {}).get('t')
p = espera(lambda p: (p.get('suena') or {}).get('t') not in (None, ya) and any(x.get('de') == 'infinito' for x in p.get('cola', [])), 45)
esperaba = [x.get('t') for x in p.get('cola', []) if x.get('de') == 'infinito']
sale0 = bitacora().count('sale de la fila')
cod, j = pide(D, 'pedir/infinito', {'animo': '2'}, 'POST')
si('el dueno pone el animo en «Movido» (' + str(cod) + '): ' + str(j.get('pedir', {}).get('inf', {}).get('animo')), cod == 200 and j.get('pedir', {}).get('inf', {}).get('animo') == 2)
time.sleep(1.5)
p = estado(); sigue = [x.get('t') for x in p.get('cola', []) if x.get('de') == 'infinito']
si('cambiar el animo no saca de la fila la que ya esperaba (' + str(esperaba) + ' y despues ' + str(sigue) + ') y la bitacora no dice «se apago el infinito»',
   bool(esperaba) and (sigue[:1] == esperaba[:1] or (p.get('suena') or {}).get('t') == esperaba[0]) and bitacora().count('sale de la fila') == sale0 and 'se apago el infinito' not in bitacora())
cod, j = pide(D, 'pedir/infinito', {'animo': '7'}, 'POST')
si('un animo que no existe se rechaza (' + str(cod) + ')', cod == 400)
cod, j = pide(D, 'pedir/infinito', {'animo': '0'}, 'POST')
si('la bitacora dice su intensidad (medida de tu musica)', 'su intensidad' in bitacora() and 'medida' in bitacora())
si('lo medido se guarda en rocola_infinito_sonido.txt', os.path.exists(os.path.join(DATOS, 'rocola_infinito_sonido.txt')))
# saltar una del infinito al poco de empezar: sin devolver nada, y ese artista no vuelve
p = espera(lambda p: (p.get('suena') or {}).get('de') == 'infinito', 40)
saltada = (p.get('suena') or {}).get('a')
time.sleep(2)
cod, j = pide(D, 'pedir/saltar', None, 'POST')
time.sleep(3)
p = estado()
si('saltar una del infinito (' + str(cod) + ') no devuelve creditos (' + str(p.get('creditos')) + ')', cod == 200 and p.get('creditos') == c0)
si('la bitacora apunta el salto y que ese artista no vuelve en 2 h', 'ese artista no vuelve en 2 h' in bitacora())
despues = []
fin = time.time() + 70
while time.time() < fin:
    q = estado(); s = q.get('suena') or {}
    if s.get('de') == 'infinito' and (not despues or despues[-1][1] != s.get('t')): despues.append((s.get('a'), s.get('t')))   # (canciones, no artistas: con esta musica tan corta pueden tocar tres seguidas del mismo)
    if len(despues) >= 3: break
    time.sleep(1)
si('despues del salto sigue sola y sin ese artista: ' + str(despues), len(despues) >= 2 and saltada not in [a for a, t in despues])
# (infinito-3) saltar 5 seguidas: cuanto tarda en sonar la siguiente (hay pensadas de antes)
huecos = []
for i in range(5):
    p = espera(lambda p: (p.get('suena') or {}).get('de') == 'infinito', 40)
    ya = (p.get('suena') or {}).get('t')
    time.sleep(2.5)
    t0 = time.time(); pide(D, 'pedir/saltar', None, 'POST')
    while time.time() - t0 < 20:
        s = estado().get('suena') or {}
        if s.get('de') == 'infinito' and s.get('t') != ya: break
        time.sleep(0.2)
    huecos.append(round(time.time() - t0, 1))
si('saltar 5 seguidas: la siguiente suena en menos de 2,5 s: ' + str(huecos) + ' s', max(huecos) < 2.5)
# (bug infinito-6) REGRESAR desde el telefono no es «no me gusta»: la del infinito que sonaba vuelve al principio de la fila y su artista no se saca 2 h
p = espera(lambda p: (p.get('suena') or {}).get('de') == 'infinito', 40)
ya = (p.get('suena') or {}).get('t')
p = espera(lambda p: (p.get('suena') or {}).get('t') not in (None, ya) and (p.get('suena') or {}).get('de') == 'infinito' and p.get('regresa') is True, 45)   # (recien empezada)
time.sleep(4)   # (mas de 2 s sonando: no es un fallo al abrir)
s = estado().get('suena') or {}
n0 = bitacora().count('no vuelve en 2 h')
cod, j = pide(D, 'pedir/regresar', None, 'POST')
time.sleep(3)
p = estado()
si('regresar a la anterior (' + str(cod) + ') no saca al artista de la del infinito que sonaba («' + str(s.get('t')) + '» vuelve a la fila: ' + str([x.get('t') for x in p.get('cola', [])]) + ')',
   cod == 200 and bitacora().count('no vuelve en 2 h') == n0 and any(x.get('t') == s.get('t') for x in p.get('cola', [])))
# lo pagado manda: una a mano mientras suena el infinito -> la del infinito que espera sale de la fila; la a mano va primero
cod, j = pide(D, 'pedir/buscar', {'q': 'boleros'})
loc = j.get('busca', {}).get('local', []) if cod == 200 else []
if loc: cod, j = pide(D, 'pedir/poner', {'id': loc[0]['id']}, 'POST')
time.sleep(2.5)
p = estado(); cola = p.get('cola', [])
prim = [x.get('de') for x in cola]
si('lo puesto a mano va antes que lo del infinito: ' + str(prim), cola and (prim[0] != 'infinito' or len(prim) == 1 or 'infinito' not in prim[1:]) and any(d != 'infinito' for d in prim))
# (bug infinito-2) NO REPETIR LA ULTIMA con lo del infinito esperando: suena la pagada y el infinito ya puso la suya en la fila; pagar otra vez la que suena
# no se deja («Esa ya va seguida»). Antes entraba, lo del infinito salia de la fila (lo pagado manda) y la misma sonaba dos veces seguidas.
p = espera(lambda p: (p.get('suena') or {}).get('de') == 'telefono' and any(x.get('de') == 'infinito' for x in p.get('cola', [])), 70)
s = p.get('suena') or {}
otra, tit = None, None
if s.get('de') == 'telefono':
    cod, j = pide(D, 'pedir/buscar', {'q': 'boleros'})
    loc = j.get('busca', {}).get('local', []) if cod == 200 else []
    if loc: tit = loc[0].get('t'); otra, _ = pide(D, 'pedir/poner', {'id': loc[0]['id']}, 'POST')
time.sleep(1.5)
p = estado()
si('pagar otra vez la que suena con lo del infinito en la fila no se deja (' + str(otra) + '; suena «' + str(s.get('t')) + '», se pidio «' + str(tit) + '»; fila ' + str([x.get('de') for x in p.get('cola', [])]) + ')',
   s.get('de') == 'telefono' and tit == s.get('t') and otra == 409 and all(x.get('t') != s.get('t') for x in p.get('cola', [])))
# (infinito-b8) quitar una del infinito y «Deshacer»: la cancion vuelve y su artista no queda castigado
p = espera(lambda p: any(x.get('de') == 'infinito' for x in p.get('cola', [])), 70)
x = next((x for x in p.get('cola', []) if x.get('de') == 'infinito'), None)
cod = cod2 = None
if x:
    cod, _ = pide(D, 'pedir/quitar', {'k': x.get('k')}, 'POST')
    cod2, _ = pide(D, 'pedir/deshacer', None, 'POST')
time.sleep(1.5)
si('quitar una del infinito y deshacer (' + str(cod) + ' y ' + str(cod2) + '): la bitacora dice que su artista vuelve a valer', cod == 200 and cod2 == 200 and 'vuelve a valer' in bitacora())
# apagar: lo suyo sale de la fila
cod, j = pide(D, 'pedir/infinito', {'on': '0'}, 'POST')
time.sleep(1.5)
p = estado()
si('el dueno lo apaga (' + str(cod) + ') y lo suyo sale de la fila: ' + str([x.get('de') for x in p.get('cola', [])]), cod == 200 and p.get('inf', {}).get('on') is False and all(x.get('de') != 'infinito' for x in p.get('cola', [])[1:]))
si('los creditos siguen igual al final (' + str(c0) + ' y ' + str(p.get('creditos')) + ')', p.get('creditos') == c0)
print('%d bien y %d mal' % (nb, nm))
sys.exit(0 if nm == 0 else 1)
