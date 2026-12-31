#!/usr/bin/env python3
# El «telefono» de prueba.sh (ver alli). Cada renglon sale BIEN o MAL.
import atexit, base64, hashlib, http.server, json, threading, os, secrets, shutil, signal, subprocess, sys, time, urllib.parse, urllib.request

W, D0, PUERTO, RX = os.environ['W'], os.environ['D0'], int(os.environ['PUERTO']), os.environ['RX'].split(' ', 1)
ESCENAS = os.environ['ESCENAS'].split()
B = 'http://127.0.0.1:%d' % PUERTO
bien = mal = 0

def si(que, v, detalle=''):
    global bien, mal
    if v: bien += 1; print('BIEN  ' + que, flush=True)
    else: mal += 1; print('MAL   ' + que + ('   [%s]' % str(detalle)[:600] if detalle != '' else ''), flush=True)

def llave(): return base64.urlsafe_b64encode(secrets.token_bytes(32)).decode().rstrip('=')
KD, KE = llave(), llave()

vivas = []
atexit.register(lambda: [v.cierra(signal.SIGKILL) for v in vivas])

class Rocola:
    def __init__(s, nombre, extra=None, ajustes=''):
        vivas.append(s)
        s.dir = os.path.join(W, nombre); s.d = os.path.join(s.dir, 'datos'); s.run = os.path.join(s.dir, 'run')
        shutil.rmtree(s.dir, ignore_errors=True); os.makedirs(s.run); shutil.copytree(D0, s.d)
        larga = os.path.join(s.d, 'musica', 'Tonos Largos - Para Medir'); os.makedirs(larga)   # (una de 40 s: solo las de 30 s o mas se miden al sonar)
        subprocess.run(['ffmpeg', '-v', 'error', '-f', 'lavfi', '-i', 'sine=frequency=330:duration=40', '-b:a', '128k', '-metadata', 'title=Tono de Cuarenta Segundos', '-metadata', 'artist=Tonos Largos',
                        os.path.join(larga, '01 Tono de Cuarenta Segundos.mp3')], check=True)
        ahora = int(time.time())
        with open(os.path.join(s.d, 'rocola_telefonos_llave.txt'), 'w') as f:
            f.write('%s\t%s\t%d\t%d\n' % (hashlib.sha256(KD.encode()).hexdigest(), 'Teléfono del Dueño', ahora, ahora))
            f.write('%s\t%s\t%d\t%d\te\n' % (hashlib.sha256(KE.encode()).hexdigest(), 'Teléfono del Encargado', ahora, ahora))
        with open(os.path.join(s.d, 'rocola_os.txt'), 'w') as f: f.write(ajustes)
        s.extra = extra or {}; s.p = None
    def arranca(s, pulsa=''):
        with open(os.path.join(s.dir, 'alsa.conf'), 'w') as f:
            f.write('pcm_type.reloj { lib "%s/alsa/libasound_module_pcm_reloj.so" }\npcm.reloj { type reloj  file "%s/sonado.raw"  registro "%s/registro.txt" }\n' % (W, s.dir, s.dir))
        env = dict(os.environ)
        env.update(ROCOLA_OS='1', ROCOLA_PANTALLA='fuera:1024x768', ROCOLA_DATOS=s.d, ROCOLA_RUN=s.run, ROCOLA_ALSA='reloj',
                   ALSA_CONFIG_PATH='/usr/share/alsa/alsa.conf:%s/alsa.conf' % s.dir, ROCOLA_RED_PRUEBA='0', ROCOLA_CATALOGO_URL='http://127.0.0.1:9/catalogo',
                   ROCOLA_PORTADAS_CATALOGO='http://127.0.0.1:9', ROCOLA_CLIMA_API='http://127.0.0.1:7', ROCOLA_LUGAR_API='http://127.0.0.1:7/lugar',
                   ROCOLA_LETRA_API='http://127.0.0.1:7', ROCOLA_GENIUS_API='http://127.0.0.1:7', ROCOLA_TELEFONO_PRUEBA='1', ROCOLA_TELEFONO_PUERTO=str(PUERTO),
                   ROCOLA_TELEFONO_IP='127.0.0.1', ROCOLA_TELEFONO_MAC='aa:bb:cc:dd:ee:ff', ROCOLA_PULSA=pulsa, ROCOLA_CAPTURA_SALE='0',
                   ROCOLA_APAGA_GUION=os.path.join(s.dir, 'apaga-fingido.sh'), ROCOLA_REINICIA_PRUEBA=os.path.join(s.dir, 'reinicio.txt'))
        env.update(s.extra)
        with open(os.path.join(s.dir, 'apaga-fingido.sh'), 'w') as f: f.write('echo apagar > "%s/apagado.txt"\n' % s.dir)
        if pide('GET', 'api/estado')[0] != 0:
            si('el puerto %d esta libre antes de abrir' % PUERTO, False); return False
        s.salida = open(os.path.join(s.dir, 'salida.txt'), 'a')
        s.p = subprocess.Popen(RX, cwd=s.d, env=env, stdout=s.salida, stderr=s.salida)
        for _ in range(600):
            if s.p.poll() is not None: break
            if pide('GET', 'api/estado')[0] == 200: return True
            time.sleep(0.2)
        si('la rocola de «%s» contesta' % s.dir, False); return False
    def cierra(s, señal=signal.SIGTERM):
        if s.p is None or s.p.poll() is not None: return
        s.p.send_signal(señal)
        try: s.p.wait(40)
        except subprocess.TimeoutExpired: s.p.kill(); s.p.wait()
    def bitacora(s):
        try: return open(os.path.join(s.d, 'rocola_os_bitacora.txt'), encoding='utf-8', errors='replace').read()
        except OSError: return ''

def objeto(cuerpo):
    try:
        j = json.loads(cuerpo)
        return j if isinstance(j, dict) else {'_crudo': str(j)}
    except ValueError: return {'_crudo': cuerpo[:200].decode('utf-8', 'replace')}

ultima = [0.0]
def pide(metodo, ruta, k=None, **q):
    k = k or KD
    if metodo == 'POST':   # (el tope de 5 ordenes por segundo por telefono)
        falta = 0.25 - (time.time() - ultima[0])
        if falta > 0: time.sleep(falta)
        ultima[0] = time.time()
    url = '%s/t/%s/%s' % (B, k, ruta)
    if q: url += ('&' if '?' in url else '?') + urllib.parse.urlencode(q)
    try:
        r = urllib.request.urlopen(urllib.request.Request(url, method=metodo, data=b'' if metodo == 'POST' else None), timeout=20)
        cuerpo = r.read()
        return r.status, objeto(cuerpo)
    except urllib.error.HTTPError as e:
        return e.code, objeto(e.read())
    except Exception as ex:
        return 0, {'_error': str(ex)}

def get(ruta, **q): return pide('GET', ruta, **q)[1]
def post(ruta, **q): return pide('POST', ruta, **q)[1]
def estado(k=None): return pide('GET', 'api/estado', k=k)[1]
def c59(): return estado().get('c59') or {}
def creditos(): return estado().get('creditos')
def fila(): return c59().get('fila', [])
def titulos(): return [x.get('t') for x in estado().get('pedir', {}).get('cola', [])]
def espera(f, seg=30):
    fin = time.time() + seg
    while time.time() < fin:
        try:
            if f(): return True
        except Exception: pass
        time.sleep(0.4)
    return False

def pagadas(b):   # cuatro monedas (16 creditos) y tres canciones de cliente: la 1 suena y la 2 y la 3 esperan
    t = [(0, '67'), (0.4, '67'), (0.8, '67'), (1.2, '67'), (2.0, '39'), (3.0, '13'), (4.5, '13'), (5.5, '40'), (6.0, '13'), (7.0, '27'), (7.6, '39'), (8.6, '13'), (10.0, '13')]
    return ','.join('%g:%s' % (b + x, k) for x, k in t)

def locales(q): return get('api/c59/buscar', q=q, tipo='musica').get('local', [])
def pon(q, k=None):
    l = locales(q)
    if not l: return 0, {'error': 'sin resultado de ' + q}
    return pide('POST', 'api/pedir/poner', k=k, id=l[0]['ref'])

SOLO_DUENO_GET = ['api/c59/apagar-que', 'api/c59/cambios', 'api/c59/revisa?que=nosuena', 'api/c59/nuevo', 'api/c59/noche-hoy']
SOLO_DUENO_POST = ['api/c59/pon-disco?clave=x', 'api/c59/quita-varias?ids=1', 'api/c59/aleatorio?on=1', 'api/c59/repetir?modo=1', 'api/c59/apagar',
                   'api/c59/reiniciar', 'api/c59/cambio?id=1', 'api/c59/pitido', 'api/c59/enterado?id=x', 'api/c59/visto']
DE_ENCARGADO = ['api/c59/buscar?q=noche', 'api/c59/disco?clave=x', 'api/c59/artista?clave=x', 'api/c59/letra']

def escena_fila():
    print('== fila (3 pagadas de cliente y las del telefono; credito por credito)')
    r = Rocola('fila')
    if not r.arranca(pagadas(3)): return
    si('las 3 del cliente: una suena y dos esperan', espera(lambda: len(fila()) == 2, 60), c59())
    c = c59(); e = estado()
    si('c59 del dueño: fila, resta, aleatorio, repetir, volumen, silencio, avisos, respaldo «Nunca», version 59, nuevo 1, cambios 0',
       all(k in c for k in ('fila', 'resta', 'aleatorio', 'repetir', 'volumen', 'silencio', 'avisos', 'respaldo', 'version', 'nuevo', 'cambios')) and c['respaldo'] == 'Nunca' and c['version'] == 59 and c['nuevo'] == 1 and c['cambios'] == 0, c)
    si('las de cliente dicen «moneda», con segundos y minutos', all(x['por'] == 'moneda' and x['seg'] > 0 and x['min'] >= 0 for x in c['fila']) and c['resta'] > 0, c)
    ee = estado(KE)
    si('encargado: c59 solo trae fila, resta y por donde va y si cambió la letra', sorted((ee.get('c59') or {}).keys()) == ['dur', 'fila', 'lv', 'oye', 'pos', 'resta'], ee.get('c59'))
    cr0 = creditos()
    cod = [(x, pide('GET', x, k=KE)[0]) for x in SOLO_DUENO_GET] + [(x, pide('POST', x, k=KE)[0]) for x in SOLO_DUENO_POST]
    si('encargado: 403 en las %d rutas que son solo del dueño' % len(cod), all(v == 403 for _, v in cod), [x for x in cod if x[1] != 403])
    cod = [(x, pide('GET', x, k=KE)[0]) for x in DE_ENCARGADO]
    si('encargado: buscar, disco, artista y letra le contestan (no 401 ni 403)', all(v not in (401, 403, 0) for _, v in cod) and cod[0][1] == 200 and cod[3][1] == 200, cod)
    si('y nada de eso cambio creditos ni fila ni apago nada', creditos() == cr0 and len(fila()) == 2 and not os.path.exists(r.dir + '/apagado.txt') and not os.path.exists(r.dir + '/reinicio.txt'))

    # cinco del telefono
    ids = []
    for q in ('Amanecer Contigo', 'Ruido de Fondo', 'Mirando la Luna', 'Noche de Tormenta', 'Sin Portada'):
        s, j = pon(q)
        si('poner «%s»: 200 con id, lugar y min' % q, s == 200 and 'id' in j and j.get('lugar') == len(ids) + 3 and j.get('min', -1) >= 0, (s, {k: j.get(k) for k in ('id', 'lugar', 'min', 'error')}))
        ids.append(j.get('id'))
        time.sleep(0.2)
    si('cada una creo y gasto su credito: los creditos no cambian', creditos() == cr0, (cr0, creditos()))
    f = fila()
    si('fila: 2 pagadas y 5 «celular», minutos en orden', [x['por'] for x in f] == ['moneda'] * 2 + ['celular'] * 5 and [x['min'] for x in f] == sorted(x['min'] for x in f), f)
    orden = [x['id'] for x in f]

    # la misma orden repetida (mismo numero de toque): no se hace dos veces
    n0 = len(fila()); ref = locales('Amanecer Contigo')
    r1 = pide('POST', 'api/pedir/poner', id=ref[0]['ref'], tq='toque-1') if ref else (0, {})
    r2 = pide('POST', 'api/pedir/poner', id=ref[0]['ref'], tq='toque-1') if ref else (0, {})
    time.sleep(1.2)
    si('poner repetido con el mismo numero: contesta lo mismo y entra UNA vez', r1[0] == r2[0] == 200 and r1[1].get('id') == r2[1].get('id') and len(fila()) == n0 + 1 and creditos() == cr0, (r1[0], r2[0], r1[1].get('error'), n0, len(fila())))
    q1 = pide('POST', 'api/c59/quita-varias', ids=str(r1[1].get('id')), tq='toque-2'); q2 = pide('POST', 'api/c59/quita-varias', ids=str(r1[1].get('id')), tq='toque-2')
    time.sleep(1.2)
    si('quitar repetido: lo mismo las dos veces y se quita una sola', q1[0] == q2[0] == 200 and len(fila()) == n0, (q1[0], q2[0], len(fila()), n0))

    s, j = pide('POST', 'api/c59/aleatorio', on=1); f = fila()
    si('aleatorio: las pagadas en su lugar exacto, las 5 del telefono revueltas', s == 200 and [x['id'] for x in f[:2]] == orden[:2] and sorted(x['id'] for x in f[2:]) == sorted(orden[2:]) and [x['id'] for x in f[2:]] != orden[2:] and j.get('c59', {}).get('aleatorio') == 1, (orden, [x['id'] for x in f]))
    post('api/c59/quita-varias', ids=str(ids[1]))
    post('api/c59/aleatorio', on=0); f = fila()
    si('aleatorio apagado: vuelve el orden que quedaba (sin la quitada)', [x['id'] for x in f] == [i for i in orden if i != ids[1]], ([x['id'] for x in f], orden))

    s, j = pide('POST', 'api/c59/siguiente', k=KE, id=ids[4])
    si('siguiente (encargado): pasa a ser la primera de la fila; creditos igual y sigue «celular»', s == 200 and fila()[0]['id'] == ids[4] and fila()[0]['por'] == 'celular' and creditos() == cr0, (s, j.get('error'), fila()[:2]))
    s, j = pide('POST', 'api/c59/siguiente', id=999999)
    si('siguiente de una que no esta: no 200, con texto', s != 200 and j.get('error'), (s, j))

    n = len(fila())
    s, j = pide('POST', 'api/c59/quita-varias', ids='%d,%d' % (orden[0], orden[1]))
    si('quita-varias no toca las pagadas', j.get('quitadas') == 0 and len(fila()) == n and creditos() == cr0, j.get('quitadas'))
    s, j = pide('POST', 'api/c59/quita-varias', ids=','.join(str(i) for i in ids))
    si('quita-varias de las del telefono: quedan las 2 pagadas, sin devolver creditos', j.get('quitadas') == 4 and [x['por'] for x in fila()] == ['moneda'] * 2 and creditos() == cr0, (j.get('quitadas'), fila()))

    # un disco entero
    d = get('api/c59/buscar', q='Cartas', tipo='discos').get('discos', [])
    si('buscar discos: «Cartas» con 3 canciones', bool(d) and d[0]['canciones'] == 3 and d[0]['seg'] > 0 and d[0]['clave'], d)
    clave = d[0]['clave'] if d else 'x'
    t0 = time.time(); s, j = pide('POST', 'api/c59/pon-disco', clave=clave); ms = int((time.time() - t0) * 1000)
    si('pon-disco: entran 3, fuera 0, creditos iguales (%d ms con la espera del tope)' % ms, s == 200 and j.get('entraron') == 3 and j.get('fuera') == 0 and len(j.get('ids', [])) == 3 and creditos() == cr0 and len(fila()) == 5, (s, {k: j.get(k) for k in ('entraron', 'fuera', 'min', 'error')}))
    disco_ids = j.get('ids', [])
    s, j = pide('POST', 'api/c59/pon-disco', clave=clave, revuelto=1)
    si('pon-disco otra vez (revuelto): entra (desde el telefono «ya esta en la fila» no frena)', s == 200 and j.get('entraron') >= 2 and creditos() == cr0, (s, j.get('entraron'), j.get('error')))
    s, j = pide('POST', 'api/c59/pon-disco', clave=clave)
    si('pon-disco: el tercero en el mismo minuto tambien entra (la 65: sin tope por minuto)', s == 200 and j.get('entraron') >= 2 and creditos() == cr0, (s, j.get('entraron'), j.get('error')))
    s, j = pide('POST', 'api/c59/pon-disco', clave='dffffffffffffffff')
    si('pon-disco de una clave que no existe: 4xx con texto', s in (404, 429) and j.get('error'), (s, j))

    # el apagon: matar de golpe y volver a abrir
    antes = [(x['por']) for x in fila()]; time.sleep(3); cr1 = creditos()
    r.cierra(signal.SIGKILL)
    if not r.arranca(): return
    si('apagon: vuelve la fila con sus marcas (moneda y celular) y los mismos creditos', espera(lambda: len(fila()) >= len(antes) - 1, 40) and creditos() == cr1 and sorted(set(x['por'] for x in fila())) == ['celular', 'moneda'], (antes, [x['por'] for x in fila()], cr1, creditos()))
    si('apagon: aviso de que se reinicio o se cerro sola', espera(lambda: any(a['id'].startswith('caida-') for a in c59().get('avisos', [])), 20), c59().get('avisos'))
    mios = [x['id'] for x in fila() if x['por'] == 'celular']
    s, j = pide('POST', 'api/c59/quita-varias', ids=','.join(str(i) for i in mios))
    si('tras el apagon, quitar las del telefono no devuelve ningun credito', j.get('quitadas') == len(mios) and creditos() == cr1, (j.get('quitadas'), len(mios), creditos(), cr1))

    # repetir: la lista (al acabar entera vuelve al final), la que suena (hasta que alguien pague)
    for _ in range(4):
        if titulos(): post('api/pedir/saltar')
    estaba = fila()
    pide('POST', 'api/pedir/saltar'); time.sleep(1)
    cr2 = creditos()
    si('para repetir: la rocola callada', espera(lambda: estado().get('suena') in (None, {}) or c59()['resta'] == 0, 15), (estado().get('suena'), estaba))
    pon('Mirando la Luna'); pon('Amanecer Contigo')
    s, j = pide('POST', 'api/c59/repetir', modo=1)
    si('repetir 1 encendido', s == 200 and j.get('c59', {}).get('repetir') == 1, j.get('error'))
    ok = espera(lambda: 'vuelve al final de la fila' in r.bitacora(), 150)   # (con D0 de canciones de 100 s, 60 no alcanzaban y daba un MAL falso)
    si('repetir 1: al acabar entera vuelve al final, «celular», sin credito', ok and [x['por'] for x in fila()] == ['celular'] and creditos() == cr2, (fila(), creditos(), cr2))
    s, j = pide('POST', 'api/c59/repetir', modo=2)
    ok = espera(lambda: 'vuelve a sonar' in r.bitacora(), 150)
    si('repetir 2: repite la que suena, sin credito', s == 200 and ok and creditos() == cr2, (s, j.get('error'), creditos(), cr2))
    n0 = r.bitacora().count('vuelve ')
    s, j = pide('POST', 'api/c59/repetir', modo=0)
    si('repetir 0 lo apaga', s == 200 and j.get('c59', {}).get('repetir') == 0, j.get('error'))
    time.sleep(1)
    post('api/pedir/saltar'); post('api/pedir/saltar')
    si('saltar no repite', r.bitacora().count('vuelve ') == n0, r.bitacora().count('vuelve '))
    cr3 = creditos()
    mala = llave()   # (al final: tras varias llaves malas el servidor frena un rato a esa direccion, 429)
    cod = [pide('GET', x, k=mala)[0] for x in SOLO_DUENO_GET + DE_ENCARGADO] + [pide('POST', x, k=mala)[0] for x in SOLO_DUENO_POST]
    si('llave mala: 401 las primeras y despues 429; ninguna de las %d pasa' % len(cod), cod[0] == 401 and all(v in (401, 429) for v in cod) and not os.path.exists(r.dir + '/apagado.txt'), cod)
    r.cierra()

def escena_tope():   # (28-12-2026, el dueno: «Quita ese limite...») su celular, sin tope por minuto; el de un encargado sigue con 6
    print('== tope (el dueno pone seguidas las que quiera hasta llenar la fila; el encargado, 6 por minuto)')
    r = Rocola('tope')
    if not r.arranca(pagadas(3)): return
    si('las 3 del cliente: una suena y dos esperan', espera(lambda: len(fila()) == 2, 60), c59())
    cr0 = creditos(); t0 = time.time(); q = ('Amanecer Contigo', 'Mirando la Luna')
    cod = [pon(q[i % 2])[0] for i in range(12)]; seg = time.time() - t0
    si('el dueno: 12 seguidas en %.0f s, todas entran y los creditos no cambian' % seg, seg < 60 and cod == [200] * 12 and creditos() == cr0 and len(fila()) >= 13, (cod, cr0, creditos(), len(fila())))
    clave = next(d['clave'] for d in get('api/c59/buscar', q='Cartas', tipo='discos')['discos'] if 'Cartas' in d['disco'])
    d = [pide('POST', 'api/c59/pon-disco', clave=clave) for _ in range(4)]
    si('el dueno: 4 discos seguidos entran', [x[0] for x in d] == [200] * 4 and all(x[1].get('entraron') for x in d) and creditos() == cr0, [(x[0], x[1].get('entraron'), x[1].get('error')) for x in d])
    si('al dueno no se le dice ningun tope', estado().get('pedir', {}).get('tope') == 0, estado().get('pedir', {}).get('tope'))
    post('api/c59/quita-varias', ids=','.join(str(x['id']) for x in fila() if x['por'] == 'celular'))
    s = [pon(q[i % 2], KE) for i in range(8)]
    si('el encargado: entran 6 y la 7 y la 8 dicen que espere', [x[0] for x in s] == [200] * 6 + [429] * 2 and '6 canciones en este minuto' in s[6][1].get('error', '') and creditos() == cr0, [(x[0], x[1].get('error')) for x in s])
    si('... y el dueno sigue poniendo', pon('Sin Portada')[0] == 200)
    cod = []
    while len(cod) < 40 and (not cod or cod[-1][0] == 200): cod.append(pon(q[len(cod) % 2]))
    si('con la fila llena (30) avisa y no cobra', cod[-1][0] == 409 and 'llena (30)' in cod[-1][1].get('error', '') and len(fila()) >= 29 and creditos() == cr0, (len(cod), cod[-1][0], cod[-1][1].get('error'), len(fila()), cr0, creditos()))
    r.cierra()

def escena_poda():
    print('== poda (lo que abre un telefono no le borra al otro lo que esta viendo)')
    r = Rocola('poda')
    if not r.arranca(): return
    dk = get('api/c59/buscar', q='Cartas', tipo='discos').get('discos', [{}])[0].get('clave', 'x')
    mia = locales('Sin Portada')[0]['ref']
    abiertas = 0
    for _ in range(400):
        abiertas += len(pide('GET', 'api/c59/disco', k=KE, clave=dk)[1].get('canciones', []))
        if abiertas > 900: break
    pon('Tono de Cuarenta'); time.sleep(1)
    cr0, n0 = creditos(), len(fila())
    s1, j1 = pide('POST', 'api/pedir/poner', id=mia, tq='toque-0'); s2, j2 = pide('POST', 'api/pedir/poner', id=mia, tq='toque-0')
    time.sleep(1.2)
    si('tras %d canciones abiertas por el encargado, la del dueño aun se puede poner: un credito creado y gastado, y el mismo envio no cobra otro' % abiertas,
       abiertas > 800 and s1 == s2 == 200 and j1.get('id') == j2.get('id') and len(fila()) == n0 + 1 and creditos() == cr0, (abiertas, s1, j1.get('error'), s2, n0, len(fila()), cr0, creditos()))
    r.cierra()

def lrclib():   # un LRCLIB falso: a todo contesta la misma letra con tiempos (inventada)
    class H(http.server.BaseHTTPRequestHandler):
        def do_GET(h):
            c = json.dumps({'syncedLyrics': '[00:01.00] Renglon uno\n[00:03.50] Renglon dos\n[00:05.00] Renglon tres', 'plainLyrics': 'Renglon uno'}).encode()
            h.send_response(200); h.send_header('Content-Type', 'application/json'); h.send_header('Content-Length', str(len(c))); h.end_headers(); h.wfile.write(c)
        def log_message(h, *a): pass
    srv = http.server.ThreadingHTTPServer(('127.0.0.1', PUERTO + 9), H)
    threading.Thread(target=srv.serve_forever, daemon=True).start()
    return srv

def escena_busca():
    print('== busca (canciones, discos, artistas y la letra)')
    srv = lrclib()
    r = Rocola('busca', extra={'ROCOLA_LETRA_API': 'http://127.0.0.1:%d' % (PUERTO + 9), 'ROCOLA_RED_PRUEBA': '1'})
    if not r.arranca(): return
    si('las duraciones se saben (la rocola las mira de fondo)', espera(lambda: all(x['seg'] > 0 for x in get('api/c59/buscar', q='noche')['local']), 90), get('api/c59/buscar', q='noche').get('local'))
    j = get('api/c59/buscar', q='noche')
    si('buscar «noche»: canciones con ref, titulo, artista, seg y tapa', j.get('localTotal', 0) >= 3 and all(x['ref'] and x['titulo'] and x['seg'] > 0 and x['spotify'] == 0 and x['apagada'] == 0 for x in j['local']), j)
    si('... sin Spotify en esta prueba: lista vacia, frenado 0, buscando 0', j.get('spotify') == [] and j.get('frenado') == 0 and j.get('buscando') == 0, j)
    j2 = get('api/c59/buscar', q='noche', desde=2)
    si('desde=2 salta las dos primeras', j2.get('localTotal') == j.get('localTotal') and len(j2.get('local', [])) == min(20, j['localTotal'] - 2), (j2.get('localTotal'), len(j2.get('local', []))))
    a = get('api/c59/buscar', q='Faroles', tipo='artistas').get('artistas', [])
    si('buscar artistas: «Los Faroles del Puerto», 1 disco, 3 canciones', len(a) == 1 and a[0]['discos'] == 1 and a[0]['canciones'] == 3, a)
    d = get('api/c59/buscar', q='Faroles', tipo='discos').get('discos', [])
    v = get('api/c59/disco', clave=d[0]['clave']) if d else {}
    si('ver el disco: nombre, artista, anio, genero, seg, tapa y 3 canciones con ref', len(v.get('canciones', [])) == 3 and all(k in v for k in ('disco', 'artista', 'anio', 'genero', 'seg', 'tapa')) and v['seg'] > 0, v)
    v = get('api/c59/artista', clave=a[0]['clave']) if a else {}
    si('ver el artista: mejores y discos', len(v.get('mejores', [])) == 3 and len(v.get('discos', [])) == 1, v)
    if v.get('mejores'):
        tapa = v['mejores'][0]['tapa']
        # (con la maquina cargada la rocola contesta «aun no» a los 300 ms, y la pagina la vuelve a pedir: aqui igual, hasta 5 s)
        if tapa: si('la tapa sale por api/pedir/portada', espera(lambda: pide('GET', 'api/pedir/portada', id=tapa)[0] == 200, 5))
        s, j = pide('POST', 'api/pedir/poner', id=v['mejores'][0]['ref'])
        si('una ref de «artista» sirve para poner (suena ya: lugar 0, min 0)', s == 200 and j.get('lugar') == 0 and j.get('min') == 0, (s, j.get('error'), j.get('lugar')))
    si('letra: llega la que la rocola bajo para el cielo, con tiempos', espera(lambda: get('api/c59/letra').get('estado') == 'si', 40), get('api/c59/letra'))
    l = get('api/c59/letra')
    si('letra: sincronizada, renglones [segundo, texto], titulo y ref', l.get('sincronizada') == 1 and l.get('renglones')[:2] == [[1.0, 'Renglon uno'], [3.5, 'Renglon dos']] and l.get('titulo') and l.get('ref'), l)
    si('letra: al encargado tambien', pide('GET', 'api/c59/letra', k=KE)[1].get('estado') == 'si')
    post('api/pedir/saltar'); time.sleep(1.5)
    l = get('api/c59/letra')
    si('letra sin nada sonando: «no», vacia', l.get('estado') == 'no' and l.get('renglones') == [] and l.get('ref') == '', l)
    srv.shutdown()
    for mala in ('api/c59/disco?clave=nada', 'api/c59/artista?clave=nada', 'api/c59/disco?clave=sd.x'):
        s, j = pide('GET', mala)
        si('%s: 404 con texto' % mala, s == 404 and j.get('error'), (s, j))
    s, j = pide('GET', 'api/c59/buscar', q='x', tipo='raro')
    si('buscar con un tipo raro: 400', s == 400, (s, j))
    r.cierra()

def interruptores():
    # los interruptores de Ajustes que se dejan mover, por las mismas rutas del telefono
    for sec in [x['id'] for x in get('api/ajustes').get('aj', {}).get('secciones', [])]:
        for p in range(4):
            s, j = pide('GET', 'api/ajustes/ver', s=sec, p=p)
            if s != 200: continue
            for t, tar in enumerate(j.get('aj', {}).get('t', [])):
                for f, fi in enumerate(tar.get('f', [])):
                    if fi.get('k') == 'i' and fi.get('g') is None and fi.get('n') != 'Silencio': yield sec, p, t, f, fi

def escena_cambios():
    print('== cambios («Lo que moviste»)')
    r = Rocola('cambios')
    if not r.arranca(): return
    si('al empezar: ninguno', get('api/c59/cambios').get('cambios') == [])
    elegido = None
    for sec, p, t, f, fi in interruptores():
        pide('POST', 'api/ajustes/pon', s=sec, p=p, t=t, f=f, n=fi['n'], v=0 if fi.get('v') else 1)
        if get('api/c59/cambios').get('cambios'): elegido = (sec, p, t, f, fi); break
    si('mover un interruptor de Ajustes lo apunta', elegido is not None, str(get('api/ajustes'))[:300])
    if elegido:
        sec, p, t, f, fi = elegido
        c = get('api/c59/cambios')['cambios']
        si('... con que, de, a, cuando «Hoy …» y puede 1', len(c) == 1 and c[0]['que'] == fi['n'] and {c[0]['de'], c[0]['a']} == {'Sí', 'No'} and c[0]['cuando'].startswith('Hoy ') and c[0]['puede'] == 1, c)
        si('el estado dice cambios 1', c59().get('cambios') == 1, c59().get('cambios'))
        s, j = pide('POST', 'api/c59/cambio', id=c[0]['id'])
        si('regresarlo: 200, la lista queda vacia', s == 200 and get('api/c59/cambios')['cambios'] == [], (s, j.get('error'), get('api/c59/cambios')))
        s, j = pide('GET', 'api/ajustes/ver', s=sec, p=p)
        si('... y el mando quedo como estaba', j.get('aj', {}).get('t', [])[t]['f'][f].get('v') == fi.get('v'), (j.get('aj', {}).get('t', [])[t]['f'][f], fi))
        pide('POST', 'api/ajustes/pon', s=sec, p=p, t=t, f=f, n=fi['n'], v=0 if fi.get('v') else 1)
        pide('POST', 'api/ajustes/pon', s=sec, p=p, t=t, f=f, n=fi['n'], v=1 if fi.get('v') else 0)
        si('moverlo y devolverlo en menos de 10 s no deja cambio', get('api/c59/cambios')['cambios'] == [], get('api/c59/cambios'))
        pide('POST', 'api/ajustes/pon', s=sec, p=p, t=t, f=f, n=fi['n'], v=0 if fi.get('v') else 1)
        time.sleep(1.5)
        r.cierra(); r.arranca()
        si('los cambios siguen tras cerrar y abrir', len(get('api/c59/cambios').get('cambios', [])) == 1, get('api/c59/cambios'))
    s, j = pide('POST', 'api/volumen', pct=55); post('api/mudo', on=1); time.sleep(1.5)
    si('volumen y silencio no entran en los cambios', len(get('api/c59/cambios')['cambios']) <= 1, get('api/c59/cambios'))
    si('silencio: on 1 y dice quien lo puso', c59().get('silencio', {}).get('on') == 1 and 'Teléfono del Dueño' in c59()['silencio'].get('texto', ''), c59().get('silencio'))
    post('api/mudo', on=0)
    r.cierra()

def escena_rocola():
    print('== rocola (avisos, revisa, pitido, nuevo, noche, apagar y reiniciar FINGIDOS)')
    r = Rocola('rocola', extra={'ROCOLA_TELEFONO_AVISO_PRUEBA': 'memoria'})
    with open(os.path.join(r.run, 'rocola-sin-musica'), 'w') as f: f.write('x\n')
    with open(os.path.join(r.run, 'rocola-vigilante.txt'), 'w') as f:
        f.write('nivel=normal\ncortes_por_cuelgue=1\nreaperturas_por_memoria=0\nultima=%s cortada por cuelgue (la pantalla no dibuja)\n' % time.strftime('%Y-%m-%d %H:%M'))
    if not r.arranca(): return
    av = c59().get('avisos', [])
    ids = [a['id'] for a in av]
    si('avisos: memoria, cuelgue y sin musica', 'memoria' in ids and any(i.startswith('cuelgue-') for i in ids) and 'sin-musica' in ids, av)
    si('cada aviso con tono y texto', all(a['tono'] in ('info', 'ojo', 'mal') and a['texto'] for a in av), av)
    s, j = pide('POST', 'api/c59/enterado', id='memoria')
    si('enterado: se quita ese y siguen los demas', s == 200 and [a['id'] for a in j['c59']['avisos']] == [i for i in ids if i != 'memoria'], [a['id'] for a in j.get('c59', {}).get('avisos', [])])
    post('api/mudo', on=1); time.sleep(1.5)
    a = [x for x in c59()['avisos'] if x['id'] == 'silencio']
    si('en silencio: aviso con «Quitar el silencio» y su ruta', bool(a) and a[0]['ruta'] == 'api/mudo?on=0', a)
    j = get('api/c59/revisa', que='nosuena')
    si('revisa nosuena en silencio: lo dice y ofrece quitarlo', j.get('pasos') and j['pasos'][0]['ok'] == 0 and j.get('ruta') == 'api/mudo?on=0', j)
    s, j = pide('POST', 'api/c59/pitido')
    si('pitido en silencio: 409', s == 409, (s, j))
    s, j = pide('POST', 'api/mudo?on=0')
    si('la ruta del boton (api/mudo?on=0) quita el silencio', s == 200 and c59()['silencio']['on'] == 0, (s, j.get('error')))
    for que in ('nosuena', 'spotify', 'semal', 'lenta'):
        t0 = time.time(); j = get('api/c59/revisa', que=que); ms = int((time.time() - t0) * 1000)
        si('revisa %s: pasos y final en %d ms' % (que, ms), j.get('pasos') and j.get('final') and ms < 1000, j)
    s, j = pide('GET', 'api/c59/revisa', que='otra')
    si('revisa otra cosa: 400', s == 400, (s, j))
    s, j = pide('POST', 'api/c59/pitido')
    si('pitido con la rocola callada: 200', s == 200, (s, j.get('error')))
    time.sleep(4)
    s, j = pide('POST', 'api/c59/pitido')
    si('a los 4 s el pitido ya paro (se puede pedir otra vez)', s == 200, (s, j.get('error')))
    time.sleep(4)
    n = get('api/c59/nuevo')
    si('nuevo: renglones', len(n.get('renglones', [])) >= 3, n)
    s, j = pide('POST', 'api/c59/visto')
    si('visto: nuevo pasa a 0', s == 200 and j['c59']['nuevo'] == 0, j.get('c59', {}).get('nuevo'))
    pon('Tono de Cuarenta')
    s, j = pide('POST', 'api/c59/pitido')
    si('pitido con musica: 409 y la cancion sigue', s == 409 and c59()['resta'] > 0, (s, j))
    espera(lambda: get('api/c59/noche-hoy')['canciones'] >= 1, 40)
    d = get('api/c59/noche-hoy')
    si('noche-hoy: fecha en palabras, numeros, horas, parejas y antes', d.get('fecha') and ' de ' in d['fecha'] and d.get('canciones') >= 1 and d.get('celular') >= 1 and len(d.get('horas', [])) >= 11 and set(d.get('parejas', {})) == {'si', 'de', 'no'} and d.get('antes') == [], d)
    si('... al acabar, la de 40 s se cuenta en parejas', espera(lambda: get('api/c59/noche-hoy')['parejas']['de'] >= 1, 90), get('api/c59/noche-hoy').get('parejas'))
    pon('Amanecer Contigo'); time.sleep(1)
    q = get('api/c59/apagar-que')
    si('apagar-que: que suena, fila y creditos', q.get('suena') and q.get('fila') == 0 and q.get('creditos') == creditos(), q)
    s, j = pide('POST', 'api/c59/reiniciar')
    si('reiniciar: 200 y despues corre (FINGIDO)', s == 200 and espera(lambda: os.path.exists(r.dir + '/reinicio.txt'), 10), (s, j.get('error')))
    si('... y la rocola sigue (es fingido)', pide('GET', 'api/estado')[0] == 200)
    s, j = pide('POST', 'api/c59/apagar')
    si('apagar: 200 y despues corre el guion (FINGIDO)', s == 200 and espera(lambda: os.path.exists(r.dir + '/apagado.txt'), 10), (s, j.get('error')))
    r.cierra()

def escena_reabre():
    print('== reabre (SIGUSR1: aleatorio, repetir, «enterado» y la fila siguen; con SIGTERM se apagan)')
    r = Rocola('reabre')
    if not r.arranca(): return
    for q in ('Amanecer Contigo', 'Ruido de Fondo', 'Mirando la Luna', 'Noche de Tormenta'): pon(q)
    l = locales('Sin Portada'); pide('POST', 'api/pedir/poner', k=KE, id=l[0]['ref'])
    time.sleep(1.2)
    orden0 = titulos(); por0 = dict(zip(titulos(), [x['por'] for x in fila()]))
    pide('POST', 'api/c59/aleatorio', on=1); pide('POST', 'api/c59/repetir', modo=1); pide('POST', 'api/c59/visto')
    time.sleep(2)
    n = len(fila())
    r.cierra(signal.SIGUSR1)
    if not r.arranca(): return
    c = c59()
    si('reapertura: siguen aleatorio 1, repetir 1, la fila «celular» y «nuevo» visto', c.get('aleatorio') == 1 and c.get('repetir') == 1 and c.get('nuevo') == 0 and espera(lambda: len(fila()) >= n - 1, 20) and all(x['por'] in ('celular', 'encargado') for x in fila()), c)
    por1 = dict(zip(titulos(), [x['por'] for x in fila()]))
    si('reapertura: se conserva quien puso cada una (el encargado sigue «encargado»)', 'encargado' in por0.values() and all(por0.get(t) == v for t, v in por1.items()), (por0, por1))
    pide('POST', 'api/c59/aleatorio', on=0); time.sleep(1.2)
    ord1 = titulos()
    si('reapertura y apagar el aleatorio: vuelve el orden de antes', ord1 == [t for t in orden0 if t in ord1] and len(ord1) >= 3, (orden0, ord1))
    pide('POST', 'api/c59/aleatorio', on=1); time.sleep(2)
    # como un apagon: se mata y /run (memoria) se pierde; lo guardado en datos queda
    r.cierra(signal.SIGKILL)
    for f in os.listdir(r.run):
        ruta = os.path.join(r.run, f)
        if os.path.isdir(ruta): shutil.rmtree(ruta, ignore_errors=True)
        else: os.remove(ruta)
    if not r.arranca(): return
    hay = espera(lambda: len(fila()) >= n - 1, 30); ca = c59()
    pide('POST', 'api/c59/aleatorio', on=0); time.sleep(1.2)
    ord2 = titulos()
    si('apagon (/run vacio): el aleatorio vuelve encendido y al apagarlo regresa el orden de antes', hay and ca.get('aleatorio') == 1 and ord2 == [t for t in orden0 if t in ord2] and len(ord2) >= 3, (ca.get('aleatorio'), orden0, ord2))
    pide('POST', 'api/c59/aleatorio', on=1)
    si('reapertura: sin aviso de caida', not any(a['id'].startswith('caida-') for a in c.get('avisos', [])), c.get('avisos'))
    r.cierra(signal.SIGTERM)
    if not r.arranca(): return
    c = c59()
    si('boton de encendido (SIGTERM): sin fila, sin aleatorio ni repetir', c.get('fila') == [] and c.get('aleatorio') == 0 and c.get('repetir') == 0, c)
    r.cierra()

def escena_lenta():
    print('== lenta (la pantalla tarda a media orden, y la rocola se reabre a media orden: nada se hace dos veces)')
    so, ctl = os.path.join(W, 'lento.so'), os.path.join(W, 'lento.txt')
    r = Rocola('lenta', extra={'LD_PRELOAD': so, 'ROCOLA_LENTO': ctl})
    def tarda(marca, ms):   # la primera vez que la pantalla pregunte por un archivo con esa marca, el disco tarda eso (lento.c)
        with open(ctl + '.n', 'w') as f: f.write('%s\t%d' % (marca, ms))
        os.rename(ctl + '.n', ctl)
    def toque(ruta, tq, **q):
        t = time.time(); s, j = pide('POST', ruta, tq=tq, **q); return s, j, time.time() - t
    def veces(que): return sum(1 for x in r.bitacora().splitlines() if 'Teléfono del Dueño' in x and que in x)   # (lo que de verdad se hizo: la fila se mueve sola mientras suena)
    if not r.arranca(): return
    si('la biblioteca esta', espera(lambda: locales('Amanecer Contigo'), 40))
    pon('Tono de Cuarenta'); time.sleep(1.5)
    # 1. «Poner las 3» ya empezo y tarda 9 s: la persona, si no le dicen que quedo, lo repite con otro toque
    clave = next(d['clave'] for d in get('api/c59/buscar', q='Cartas', tipo='discos')['discos'] if 'Cartas' in d['disco'])
    tarda('Cartas que Nunca', 9000)
    s, j, seg = toque('api/c59/pon-disco', 'a1', clave=clave, revuelto=0); s2 = None
    if s != 200 and not j.get('sigue'): s2 = toque('api/c59/pon-disco', 'a2', clave=clave, revuelto=0)[0]
    espera(lambda: veces('puso el disco') > 0, 10); time.sleep(3); v = veces('puso el disco')
    si('un disco que tarda 9 s en entrar: entra UNA vez (contesto %s a los %.1f s «%s»; repetido: %s; entro %d)' % (s, seg, j.get('error') or 'bien', s2, v), not os.path.exists(ctl) and v == 1)
    # 2. tarda 14 s: dice que ya la esta haciendo, la repetida se junta con ella y el primer toque sabe como acabo
    ref = locales('Ruido de Fondo')[0]['ref']
    tarda('Ruido', 14000)
    s, j, seg = toque('api/pedir/poner', 'b1', id=ref)
    s2, j2, seg2 = toque('api/pedir/poner', 'b2', id=ref)
    s3, j3, _ = toque('api/pedir/poner', 'b1', id=ref, sabe=1)
    si('una de 14 s: contesta «sigue» (%s a los %.1f s, «%s»)' % (s, seg, j.get('error')), s == 503 and j.get('sigue') == 1, (s, j.get('error')))
    si('repetirla con otro toque recibe la misma (id %s y %s)' % (j2.get('id'), j3.get('id')), s2 == 200 and s3 == 200 and j2.get('id') is not None and j2.get('id') == j3.get('id'), (s2, s3, j2.get('error'), j3.get('error')))
    si('y entro UNA vez (%d)' % veces('puso «01 Ruido'), veces('puso «01 Ruido') == 1)
    s, j, _ = toque('api/pedir/poner', 'nunca-mandado', id=ref, sabe=1)
    si('preguntar por un toque que la rocola no conoce no hace nada (%s «%s»)' % (s, j.get('error')), s == 409 and 'No se sabe' in (j.get('error') or '') and veces('puso «01 Ruido') == 1)
    # 3. el disco entero y «saltar»: la respuesta se pierde porque la rocola se reabre; la pagina manda otra vez el MISMO toque
    clave = next(d['clave'] for d in get('api/c59/buscar', q='Faroles', tipo='discos')['discos'])
    a = veces('puso el disco'); s, j, _ = toque('api/c59/pon-disco', 'd1', clave=clave, revuelto=0); time.sleep(1.5); en = j.get('entraron')
    r.cierra(signal.SIGUSR1)
    if not r.arranca(): return
    s2, j2, _ = toque('api/c59/pon-disco', 'd1', clave=clave, revuelto=0); time.sleep(1.5); b = veces('puso el disco') - a
    si('«Poner las %s» y reabrir: el mismo toque no lo mete otra vez (entro %d vez; contesto %s y trae el estado)' % (en, b, s2), s == 200 and s2 == 200 and b == 1 and 'suena' in j2, (s, s2, j2.get('error'), j.get('error')))
    espera(lambda: estado().get('suena', {}).get('hay'), 20); a = veces('salto')
    s, j, _ = toque('api/pedir/saltar', 's1'); time.sleep(1.5)
    r.cierra(signal.SIGUSR1)
    if not r.arranca(): return
    espera(lambda: estado().get('suena', {}).get('hay'), 20); time.sleep(1)
    s2, j2, _ = toque('api/pedir/saltar', 's1'); time.sleep(2); b = veces('salto') - a
    si('«Saltar» y reabrir: el mismo toque no salta otra (salto %d; contesto %s)' % (b, s2), s == 200 and s2 == 200 and b == 1, (s, s2))
    # 4. la rocola se cae A LA MITAD de la orden
    l = locales('Satélites')
    if not l: espera(lambda: locales('Satélites'), 40); l = locales('Satélites')
    ref = l[0]['ref']; tarda('Sat', 12000); res = {}
    h = threading.Thread(target=lambda: res.update(r=pide('POST', 'api/pedir/poner', id=ref, tq='m1'))); h.start()
    espera(lambda: not os.path.exists(ctl), 10); time.sleep(0.5)
    r.cierra(signal.SIGKILL); h.join()
    if not r.arranca(): return
    s, j, _ = toque('api/pedir/poner', 'm1', id=ref); time.sleep(1.5)
    si('se cayo a media orden: no se repite a ciegas, y lo dice (%s «%s»)' % (s, j.get('error')), s == 409 and 'reabri' in (j.get('error') or '') and veces('puso «02 Sat') == 0)
    si('... y como lo guardado es de antes de esa orden, dice que no quedo (24-12-2026)', 'no quedó' in (j.get('error') or ''), j.get('error'))
    s, j, _ = toque('api/pedir/poner', 'm1', id=ref, sabe=1); si('lo mismo si solo pregunta (%s)' % s, s == 409 and 'no quedó' in (j.get('error') or ''), j.get('error'))
    s, j, _ = toque('api/pedir/poner', 'm2', id=espera(lambda: locales('Satélites'), 40) and locales('Satélites')[0]['ref']); time.sleep(1)
    si('... y repetirla (otro toque) la pone una vez (%s)' % s, s == 200 and veces('puso «02 Sat') == 1, j.get('error'))
    t = open(os.path.join(r.run, 'rocola-c59-toques'), encoding='utf-8').read() if os.path.exists(os.path.join(r.run, 'rocola-c59-toques')) else ''
    si('lo apuntado en /run no lleva la llave, el telefono ni la cancion (%d renglones)' % t.count('\n'), t != '' and KD not in t and hashlib.sha256(KD.encode()).hexdigest() not in t.lower() and 'Dueño' not in t and ref not in t)
    r.cierra()

def escena_abierto():
    print('== abierto (un disco abierto en el celular mientras la lista de atras sigue buscando; y tras reabrir)')
    r = Rocola('abierto'); g = os.path.join(r.d, 'musica', 'Varios - Carpetona'); os.makedirs(g)
    una = os.path.join(r.dir, 'sin-ficha.mp3')   # (sin etiquetas: cada una se llama como su archivo)
    subprocess.run(['ffmpeg', '-v', 'error', '-i', os.path.join(r.d, 'musica', 'Tonos Largos - Para Medir', '01 Tono de Cuarenta Segundos.mp3'), '-c', 'copy', '-map_metadata', '-1', '-id3v2_version', '0', una], check=True)
    for i in range(900): os.link(una, os.path.join(g, '%03d Suelta numero %03d.mp3' % (i + 1, i + 1)))
    if not r.arranca(): return
    si('la biblioteca esta', espera(lambda: locales('Amanecer Contigo'), 40))
    pon('Tono de Cuarenta'); time.sleep(1)
    dis = get('api/c59/buscar', q='Cartas', tipo='discos').get('discos', [])
    cl = dis[0]['clave']; ca = get('api/c59/disco', clave=cl).get('canciones', [])
    for q in ('Amanecer', 'Ruido', 'Luna', 'Amanecer', 'Ruido', 'Luna', 'Amanecer', 'Ruido'): get('api/c59/buscar', q=q, tipo='musica')
    n = len(fila()); s, j = pide('POST', 'api/pedir/poner', id=ca[0]['ref'])
    si('tras 8 busquedas mas de ese telefono, una cancion del disco abierto se pone (%s «%s»)' % (s, j.get('error')), s == 200 and len(fila()) == n + 1, (s, j.get('error')))
    # (revision) una carpeta suelta de 900 canciones: la primera y la ultima valen (antes, al pasar de 800, la lista se quitaba a si misma las primeras)
    gr = get('api/c59/buscar', q='Carpetona', tipo='discos').get('discos', []); gc = get('api/c59/disco', clave=gr[0]['clave']).get('canciones', []) if gr else []
    n = len(fila()); s, j = pide('POST', 'api/pedir/poner', id=gc[0]['ref']) if gc else (0, {}); s2, j2 = pide('POST', 'api/pedir/poner', id=gc[-1]['ref']) if gc else (0, {})
    si('un disco de %d canciones: la primera y la ultima se ponen (%s «%s» y %s)' % (len(gc), s, j.get('error'), s2), len(gc) == 900 and s == 200 and s2 == 200 and len(fila()) == n + 2, (s, s2, j2.get('error')))
    r.cierra(signal.SIGUSR1)
    if not r.arranca(): return
    s, j = pide('GET', 'api/c59/disco', clave=cl); leyendo = s == 404 and 'leyendo' in (j.get('error') or '')
    print('      (recien reabierta, el disco contesta %s «%s»)' % (s, j.get('error')))
    si('recien reabierta no dice que el disco ya no esta', s == 200 or leyendo, (s, j.get('error')))
    espera(lambda: locales('Amanecer Contigo'), 40)
    s, j = pide('POST', 'api/pedir/poner', id=ca[-1]['ref']); nu = get('api/c59/disco', clave=cl).get('canciones', [])
    s2, j2 = pide('POST', 'api/pedir/poner', id=nu[-1]['ref']) if nu else (0, {})
    si('tras reabrir, la clave del disco sigue valiendo: se pide otra vez y la misma cancion se pone (%s y %s)' % (s, s2), s == 404 and s2 == 200 and nu[-1]['titulo'] == ca[-1]['titulo'], (s, s2, j2.get('error')))
    r.cierra()

def escena_revisar():
    print('== revisar (la papelera se lee fuera del hilo de la pantalla; muchos cambios seguidos, una sola relectura)')
    so, ctl = os.path.join(W, 'lento.so'), os.path.join(W, 'lento.txt')
    r = Rocola('revisar', extra={'LD_PRELOAD': so, 'ROCOLA_LENTO': ctl, 'ROCOLA_LIBRE_MIN': '0'}, ajustes='revisa_biblioteca=1\nesconder=1\n')
    pap = os.path.join(r.d, 'musica', '.rocola-papelera'); os.makedirs(pap)
    otras = os.path.join(r.d, 'musica'); dia = time.strftime('%Y-%m-%dT%H:%M:%S')
    with open(os.path.join(pap, 'diario.txt'), 'w') as f:
        for i in range(300):
            open(os.path.join(pap, 'pieza-%03d.mp3' % i), 'wb').write(b'x' * 100); f.write('P|%s|pieza-%03d.mp3|%s/quitada %03d.mp3\n' % (dia, i, otras, i))
    if not r.arranca(): return
    si('la biblioteca esta', espera(lambda: locales('Amanecer Contigo'), 40)); time.sleep(11)   # (las raices se saben a los 10 s)
    v = get('api/dueno/revision').get('revision', {})
    with open(ctl, 'w') as f: f.write('.rocola-papelera\t4000')
    t = time.time(); v = get('api/dueno/revision').get('revision', {}); seg = time.time() - t; toco = not os.path.exists(ctl)
    if not toco: os.remove(ctl)
    si('«Revisar la música» con 300 en la papelera: la pantalla no toca la papelera (%s; tardo %.2f s y vio %d)' % ('la toco' if toco else 'no la toco', seg, len(v.get('pap', []))), not toco and len(v.get('pap', [])) == 200)   # (la pagina ensena las 200 mas nuevas)
    ids = [x['id'] for x in get('api/dueno/buscar', q='Contigo').get('halla', {}).get('lista', [])] + [x['id'] for x in get('api/dueno/buscar', q='Ruido').get('halla', {}).get('lista', [])] + [x['id'] for x in get('api/dueno/buscar', q='Luna').get('halla', {}).get('lista', [])]
    def veces(): return r.bitacora().count('se vuelve a leer la biblioteca (')
    a = veces(); hechos = 0
    for i in ids[:4]:
        s, j = pide('POST', 'api/dueno/esconder', id=i); hechos += s == 200; time.sleep(3)
    b = veces() - a; time.sleep(25); c = veces() - a
    si('%d cambios, uno cada 3 s: UNA relectura (durante los cambios %d, en total %d)' % (hechos, b, c), hechos >= 3 and c == 1)
    lis = [x for x in get('api/dueno/escondidas').get('escondidas', {}).get('lista', [])]
    if lis:
        s, j = pide('POST', 'api/dueno/devolver', t=lis[0]['t'], r=lis[0]['r']); s2, _ = pide('POST', 'api/dueno/listo'); t = time.time(); ya = espera(lambda: veces() - a == 2, 8)
        si('al salir de la seccion se lee ya, sin esperar los 15 s (%s, a los %.1f s)' % (s2, time.time() - t), s == 200 and s2 == 200 and ya)
    si('y el encargado no puede pedirlo (403)', pide('POST', 'api/dueno/listo', k=KE)[0] == 403)
    r.cierra()

def escena_spotify():
    print('== spotify (la API web FALSA y el Soloist FALSO: nunca los de verdad)')
    api, falso, sx = os.environ.get('API', '/tmp/g1tel-api'), os.environ.get('FALSO', '/tmp/g1tel-falso'), os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'spotify-xp')
    if not (os.path.exists(api + '/api-falsa.dll') and os.path.exists(falso + '/soloist-falso.dll')):
        si('estan la API falsa y el Soloist falso compilados', False, (api, falso)); return
    r = Rocola('spotify', ajustes='spotify=1\n')
    with open(os.path.join(r.d, 'rocola_spotify_api.txt'), 'w') as f: f.write('client_id=id-de-prueba\nclient_secret=secreto-de-prueba\n')
    os.chmod(os.path.join(r.d, 'rocola_spotify_api.txt'), 0o600)
    puerto = PUERTO + 8; od = os.path.join(r.dir, 'api'); os.makedirs(od); os.makedirs(os.path.join(r.dir, 'soloist'))
    ap = subprocess.Popen([RX[0] if RX[0].endswith('dotnet') else 'dotnet', api + '/api-falsa.dll', str(puerto), od, 'id-de-prueba', 'secreto-de-prueba', 'refresco-1'], stdout=open(od + '/salida.txt', 'w'), stderr=subprocess.STDOUT)
    atexit.register(ap.kill)
    espera(lambda: os.path.exists(od + '/listo'), 20)
    B2 = 'http://127.0.0.1:%d' % puerto
    r.extra = {'ROCOLA_SPOTIFY_API': B2 + '/v1', 'ROCOLA_SPOTIFY_CUENTAS': B2, 'ROCOLA_CATALOGO_URL': B2 + '/catalogo', 'ROCOLA_PORTADAS_CATALOGO': B2, 'ROCOLA_SOLOIST_DATOS': os.path.join(r.dir, 'soloist'),
               'ROCOLA_SOLOIST_BIN': sx + '/vigilante-falso.sh', 'SOLOIST_FALSO_BIN': falso, 'SOLOIST_FALSO_LOG': r.dir + '/falso.txt', 'VIGILANTE_FALSO_LOG': r.dir + '/vigilante.txt'}
    if not r.arranca(): return
    j = {}
    def busca():
        j.clear(); j.update(get('api/c59/buscar', q='inventad')); return bool(j.get('spotify'))
    si('buscar «inventad»: canciones de Spotify', espera(busca, 60), j)
    cr = creditos()
    si('... con ref, seg, spotify 1, sin apagar, y al terminar buscando 0', all(x['ref'] and x['seg'] > 0 and x['spotify'] == 1 and x['apagada'] == 0 for x in j.get('spotify', [])) and j.get('buscando') == 0, j.get('spotify'))
    print('      discos de Spotify: %d, artistas: %d' % (len([d for d in j.get('discos', []) if d['spotify']]), len([a for a in j.get('artistas', []) if a['spotify']])))
    n0 = len(open(od + '/peticiones.txt').read().splitlines())
    busca(); busca()
    si('repetir la busqueda no le pide nada mas a Spotify', len(open(od + '/peticiones.txt').read().splitlines()) == n0, (n0, len(open(od + '/peticiones.txt').read().splitlines())))
    if j.get('spotify'):
        s, p = pide('POST', 'api/pedir/poner', id=j['spotify'][0]['ref'])
        si('poner una de Spotify: id, lugar, min; creditos igual', s == 200 and 'id' in p and creditos() == cr, (s, p.get('error'), p.get('lugar')))
    sd = [d for d in j.get('discos', []) if d['spotify']]
    if sd:
        v = {}
        def abre():
            v.clear(); v.update(get('api/c59/disco', clave=sd[0]['clave'])); return v.get('buscando') == 0 and len(v.get('canciones', [])) > 0
        si('abrir un disco de Spotify: llegan sus canciones', espera(abre, 40), v)
        s, p = pide('POST', 'api/c59/pon-disco', clave=sd[0]['clave'])
        si('pon-disco de Spotify: entran, creditos igual', s == 200 and p.get('entraron', 0) >= 1 and creditos() == cr, (s, p.get('error'), p.get('entraron'), p.get('fuera')))
        si('... y quedan de telefono (celular), no como de un cliente', all(x['por'] in ('celular', 'encargado') for x in fila()), fila())
    sa = [a for a in j.get('artistas', []) if a['spotify']]
    if sa:
        v = {}
        def art():
            v.clear(); v.update(get('api/c59/artista', clave=sa[0]['clave'])); return v.get('buscando') == 0
        si('abrir un artista de Spotify', espera(art, 40) and 'mejores' in v and 'discos' in v, v)
    a0 = dict(v) if sa else {}
    if sd:   # (cel-3) la rocola se reabre con el disco de Spotify abierto en el celular: se recupera por su id, aunque tampoco quede en su memoria de disco
        v0 = dict(get('api/c59/disco', clave=sd[0]['clave'])); r.cierra(signal.SIGUSR1)
        for raiz, _, fs in os.walk(r.d):
            for f in fs:
                if sd[0]['clave'][3:] in f: os.remove(os.path.join(raiz, f))
        if not r.arranca(): return
        espera(lambda: get('api/estado').get('pedir', {}).get('spotify', {}).get('ok'), 30)
        if sa:   # (24-12-2026) y con un ARTISTA de Spotify abierto: la pagina manda como se llama (n) y se busca otra vez por su nombre
            cl = sa[0]['clave']; s, p = pide('GET', 'api/c59/artista', clave=cl)
            si('tras reabrir, el artista sin su nombre (la pagina de antes) sigue diciendo que ya no esta (%s)' % s, s == 404)
            def artn():
                v.clear(); v.update(get('api/c59/artista', clave=cl, n=sa[0]['artista'])); return v.get('buscando') == 0
            si('... y con su nombre se recupera: las mismas canciones y discos (%d y %d)' % (len(a0.get('mejores', [])), len(a0.get('discos', []))), espera(artn, 40) and [x['titulo'] for x in v['mejores']] == [x['titulo'] for x in a0['mejores']]
               and [x['clave'] for x in v['discos']] == [x['clave'] for x in a0['discos']] and v['artista'] == a0['artista'], (v, a0))
            if v.get('mejores'):
                s, p = pide('POST', 'api/pedir/poner', id=v['mejores'][-1]['ref']); si('... y una de sus canciones se pone (%s «%s»)' % (s, p.get('error')), s == 200)
            si('una clave de artista que no es un id, o un nombre vacio, no valen', pide('GET', 'api/c59/artista', clave='sa.../x', n='x')[0] == 404 and pide('GET', 'api/c59/artista', clave='sa.nadie', n=' ')[0] == 404)
        si('tras reabrir, el disco de Spotify abierto se recupera por su id (%d canciones)' % len(v0.get('canciones', [])), espera(abre, 40) and [x['titulo'] for x in v['canciones']] == [x['titulo'] for x in v0['canciones']], (sd[0]['clave'], v))
        if v.get('canciones'):
            s, p = pide('POST', 'api/pedir/poner', id=v['canciones'][0]['ref'])   # (la ultima del disco es la ultima de la fila: esa no se puede repetir)
            si('... y una de sus canciones se pone (%s «%s»)' % (s, p.get('error')), s == 200)
        si('una clave de Spotify que no es un id no vale', pide('GET', 'api/c59/disco', clave='sd.../../x')[0] == 404)
    r.cierra(); ap.kill()

def escena_letra():
    print('== letra (la 68: «Letra de las canciones» vale al momento y apaga tambien la IA)')
    pet = []
    class H(http.server.BaseHTTPRequestHandler):
        def do_GET(h):
            pet.append(h.path)
            j = {'id': 1, 'trackName': 'x', 'artistName': 'y', 'duration': 40.0, 'instrumental': False, 'plainLyrics': 'Renglon uno',
                 'syncedLyrics': ''.join('[00:%02d.00] Renglon numero %d de la cancion\n' % (i * 3 + 1, i) for i in range(12))}
            c = json.dumps([j] if 'search' in h.path else j).encode()
            h.send_response(200); h.send_header('Content-Type', 'application/json'); h.send_header('Content-Length', str(len(c))); h.end_headers(); h.wfile.write(c)
        def log_message(h, *a): pass
    srv = http.server.ThreadingHTTPServer(('127.0.0.1', PUERTO + 9), H)
    threading.Thread(target=srv.serve_forever, daemon=True).start()
    ment = os.path.join(W, 'mentira'); os.makedirs(ment, exist_ok=True)
    with open(os.path.join(ment, 'modo'), 'w') as f: f.write('nunca')   # (una IA que no acaba: solo se va si la rocola la corta)
    prog = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'letra-ia', 'rocola-letra-mentira.py')
    r = Rocola('letra', extra={'ROCOLA_LETRA_API': 'http://127.0.0.1:%d' % (PUERTO + 9), 'ROCOLA_RED_PRUEBA': '1', 'ROCOLA_LETRA_IA_PROGRAMA': prog, 'ROCOLA_MENTIRA_DIR': ment, 'ROCOLA_CPU_LATENCIA': os.path.join(W, 'latencia')})
    open(os.path.join(W, 'latencia'), 'wb').close()
    if not r.arranca(): return
    def veces():
        try: return [int(l.split()[0]) for l in open(os.path.join(ment, 'veces'))]
        except OSError: return []
    def vivo(p):
        try: return open('/proc/%d/stat' % p).read().rsplit(')', 1)[1].split()[0] != 'Z'
        except OSError: return False
    def busca():
        for sec in [x['id'] for x in get('api/ajustes').get('aj', {}).get('secciones', [])]:
            for p in range(6):
                s, j = pide('GET', 'api/ajustes/ver', s=sec, p=p)
                if s != 200: continue
                for t, tar in enumerate(j.get('aj', {}).get('t', [])):
                    for f, fi in enumerate(tar.get('f', [])):
                        if fi.get('n') == 'Letra de las canciones': return sec, p, t, f, tar
    d = busca()
    si('el interruptor esta en los ajustes del celular', d is not None, d)
    if not d: srv.shutdown(); r.cierra(); return
    def mueve(v): return pide('POST', 'api/ajustes/pon', s=d[0], p=d[1], t=d[2], f=d[3], n='Letra de las canciones', v=v)[0]
    letra = lambda: get('api/c59/letra').get('estado')
    def suena(q):
        l = locales(q); return pide('POST', 'api/pedir/poner', id=l[0]['ref'])[0] if l else 0
    espera(lambda: locales('Cuarenta'), 40)
    si('suena una de 40 s', suena('Cuarenta') == 200)
    si('encendida: llega la letra', espera(lambda: letra() == 'si', 25), get('api/c59/letra'))
    si('encendida: la IA trabaja', espera(lambda: veces() and vivo(veces()[-1]), 30), veces())
    ia = veces()[-1] if veces() else 0
    t0 = time.time()
    si('se apaga desde el celular', mueve(0) == 200)
    si('apagada: la IA se corta en menos de 3 s', espera(lambda: not vivo(ia), 3), time.time() - t0)
    si('apagada: el celular ya no tiene letra y dice que esta apagada', espera(lambda: letra() == 'apagada' and get('api/c59/letra').get('renglones') == [], 3), get('api/c59/letra'))
    si('apagada: queda guardado', espera(lambda: 'letra_cielo=0' in open(os.path.join(r.d, 'rocola_os.txt')).read(), 5))
    time.sleep(1.5); n, v = len(pet), len(veces())
    post('api/pedir/saltar'); time.sleep(1)
    otras = [x for x in locales('noche')][:2]
    for x in otras: pide('POST', 'api/pedir/poner', id=x['ref'])
    time.sleep(10)
    si('apagada, con otras dos canciones y 10 s: ni una peticion a LRCLIB ni una vez la IA', len(pet) == n and len(veces()) == v, (len(pet) - n, len(veces()) - v))
    si('apagada: las demas filas de la letra dicen que la necesitan', any('Letra de las canciones' in json.dumps(f, ensure_ascii=False) for f in get('api/ajustes/ver', s=d[0], p=d[1])['aj']['t'][d[2]]['f'][d[3] + 1:]), '')
    si('se enciende', mueve(1) == 200)
    si('encendida con la cancion ya sonando: vuelve sin reabrir', espera(lambda: letra() == 'si', 25), get('api/c59/letra'))
    espera(lambda: veces() and vivo(veces()[-1]), 25); ult = len(veces()); mueve(0); mueve(1)
    si('apagar y encender en menos de un segundo con la IA a medias: la IA vuelve a trabajar', espera(lambda: len(veces()) > ult and vivo(veces()[-1]), 25), veces())
    for i in range(6): mueve(i % 2)
    si('apagar y encender seis veces seguidas: queda encendida y con letra', espera(lambda: letra() == 'si', 25), get('api/c59/letra'))
    mueve(0); time.sleep(2)
    si('apagada: ninguna IA viva', not [p for p in veces() if vivo(p)], veces())
    r.cierra(); n, v = len(pet), len(veces())
    if not r.arranca(): return
    espera(lambda: locales('Cuarenta'), 40); post('api/pedir/saltar'); suena('Cuarenta'); time.sleep(8)
    hilos = [open('/proc/%d/task/%s/comm' % (r.p.pid, t)).read().strip() for t in os.listdir('/proc/%d/task' % r.p.pid)]
    si('reabierta apagada: ni peticiones, ni IA, ni hilos de la letra', len(pet) == n and len(veces()) == v and not [h for h in hilos if 'letra_' in h or h.endswith(':letra')], (len(pet) - n, [h for h in hilos if 'letra' in h]))
    si('reabierta apagada: el celular lo dice', letra() == 'apagada', letra())
    mueve(1)
    si('y se enciende sin volver a reabrir', espera(lambda: letra() == 'si', 25), get('api/c59/letra'))
    b = r.bitacora()
    # (la 68) «Procesador despierto», desde el celular y al momento, con el archivo del nucleo de mentira
    q = [(p, t, f) for p in range(3) for t, tar in enumerate(get('api/ajustes/ver', s='bocinas', p=p).get('aj', {}).get('t', [])) for f, fi in enumerate(tar.get('f', [])) if fi.get('n') == 'Procesador despierto']
    si('«Procesador despierto» esta en Bocinas', len(q) >= 1, q)
    if q:
        cp = lambda v: pide('POST', 'api/ajustes/pon', s='bocinas', p=q[0][0], t=q[0][1], f=q[0][2], n='Procesador despierto', v=v)[0]
        lat = lambda: open(r.extra['ROCOLA_CPU_LATENCIA'], 'rb').read()
        si('de fabrica no toca nada', lat() == b'', lat())
        si('«Del todo»: escribe 0', cp(2) == 200 and espera(lambda: lat() == bytes(4), 5), lat())
        si('«No»: lo suelta', cp(0) == 200 and espera(lambda: not [x for x in os.listdir('/proc/%d/fd' % r.p.pid) if os.path.realpath('/proc/%d/fd/%s' % (r.p.pid, x)) == os.path.realpath(r.extra['ROCOLA_CPU_LATENCIA'])], 5))
        b = r.bitacora()
        si('la bitacora lo dice', 'no se duerme nunca' in b and 'descansa como siempre' in b)
    # (la 69) la hoja «Quitar el ruido eléctrico», entera desde el celular
    def ver(): return pide('GET', 'api/ajustes/ver', s='bocinas', h='ruido')
    def toca(tx):
        for t, tar in enumerate(ver()[1].get('aj', {}).get('t', [])):
            for f, fi in enumerate(tar.get('f', [])):
                for k, bo in enumerate(fi.get('b') or []):
                    if isinstance(bo, dict) and tx in bo.values(): return pide('POST', 'api/ajustes/boton', s='bocinas', h='ruido', t=t, f=f, b=k, l=tx)[0]
        return 'no esta'
    rell = lambda: [x for x in os.listdir('/proc') if x.isdigit() and hijo(x)]
    def hijo(x):
        try: c = open('/proc/%s/stat' % x).read(); return '(rocola-relleno)' in c and c.rsplit(')', 1)[1].split()[1] == str(r.p.pid)
        except OSError: return False
    texto = lambda: json.dumps(ver()[1], ensure_ascii=False)
    si('la hoja del ruido abre en el celular', ver()[0] == 200 and 'Como siempre' in texto(), texto()[:300])
    si('«Empezar»: paso 1', toca('Empezar') == 200 and 'Paso 1 de 9' in texto(), texto()[:300])
    si('hasta el paso 5: el relleno trabaja', all(toca('Siguiente') == 200 for _ in range(4)) and 'Paso 5 de 9' in texto() and espera(lambda: len(rell()) == 1, 6), (rell(), texto()[:300]))
    si('«Anterior»: paso 4', toca('Anterior') == 200 and 'Paso 4 de 9' in texto())
    si('«Terminar sin cambiar»: no guarda y se acaba el relleno', toca('Terminar sin cambiar') == 200 and espera(lambda: not rell(), 5) and 'procesador_despierto=3' not in open(os.path.join(r.d, 'rocola_os.txt')).read(), rell())
    for _ in range(5): toca('Empezar'); toca('Siguiente')
    toca('Terminar sin cambiar'); toca('Empezar')
    for _ in range(4): toca('Siguiente')
    si('«Dejar este»: queda guardado y puesto', toca('Dejar este') == 200 and espera(lambda: 'procesador_despierto=4' in open(os.path.join(r.d, 'rocola_os.txt')).read() and len(rell()) == 1, 8), rell())
    si('y lo dice', 'Listo, quedó el paso 5' in texto(), texto()[:400])
    si('la bitacora lo apunta', 'esta apagada: ni se pide' in b and 'encendida otra vez' in b)
    r.cierra(); srv.shutdown()

def escena_parpadeo():   # (la 69) «Arreglar el parpadeo» tambien desde el celular; con el monitor simulado la rocola contesta que ahi no hay KMS: basta para ver que la orden llega
    print('== parpadeo')
    r = Rocola('parpadeo', extra={'ROCOLA_PANTALLA': '', 'ROCOLA_KMS_SIMULADO': '1280x1024@60*,1280x1024@75,1152x864@75,1024x768@60;gamma=256;ctm=0;controlador=radeon'})
    if not r.arranca(): return
    d = None
    for sec in [x['id'] for x in get('api/ajustes').get('aj', {}).get('secciones', [])]:
        for p in range(6):
            s, j = pide('GET', 'api/ajustes/ver', s=sec, p=p)
            if s != 200: continue
            for t, tar in enumerate(j.get('aj', {}).get('t', [])):
                for f, fi in enumerate(tar.get('f', [])):
                    for b, bo in enumerate(fi.get('b', []) if fi.get('k') == 'b' else []):
                        if bo.get('t') == 'Arreglar el parpadeo': d = (sec, p, t, f, b, bo)
    si('el boton sale en el celular', d is not None)
    if d:
        si('y se puede tocar (ni gris ni «solo en la rocola»)', not d[5]['g'] and not d[5]['fuera'], d[5])
        s, j = pide('POST', 'api/ajustes/boton', s=d[0], p=d[1], t=d[2], f=d[3], b=d[4], l='Arreglar el parpadeo')
        si('la orden llega a la pantalla de la rocola', s == 200 and 'sin pantalla de KMS' in json.dumps(j, ensure_ascii=False), (s, json.dumps(j, ensure_ascii=False)[:300]))
    r.cierra()

def escena_apagada():
    print('== apagada (celular_nuevo=0: sin «c59», sin rutas y «poner» como antes)')
    r = Rocola('apagada', ajustes='celular_nuevo=0\n')
    if not r.arranca(): return
    e = estado()
    si('el estado no trae «c59»', 'c59' not in e, list(e.keys()))
    cod = [(x, pide('GET', x)[0]) for x in SOLO_DUENO_GET + DE_ENCARGADO] + [(x, pide('POST', x)[0]) for x in SOLO_DUENO_POST]
    si('las %d rutas de api/c59 no existen (404)' % len(cod), all(v == 404 for _, v in cod), [x for x in cod if x[1] != 404])
    s, j = pide('GET', 'api/pedir/buscar', q='Amanecer')
    ref = (j.get('busca', {}).get('local') or [{}])[0].get('id')
    s, j = pide('POST', 'api/pedir/poner', id=ref)
    si('«poner» no agrega id, lugar ni min', s == 200 and not any(k in j for k in ('id', 'lugar', 'min')), (s, [k for k in j]))
    time.sleep(1.5)
    si('no escribe ningun archivo del celular nuevo', not [x for x in os.listdir(r.d) if x.startswith('rocola_c59')], os.listdir(r.d))
    r.cierra()

if __name__ == '__main__':   # (entera.py de celular59 usa esta misma rocola de prueba)
    for e in ESCENAS:
        try: globals()['escena_' + e]()
        except Exception as ex:
            import traceback; traceback.print_exc(); si('la escena %s termina' % e, False, ex)
    print('\n%d bien, %d mal' % (bien, mal))
    sys.exit(1 if mal else 0)
