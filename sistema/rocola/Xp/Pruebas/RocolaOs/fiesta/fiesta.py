#!/usr/bin/env python3
# Ver prueba.sh. Usa la rocola de prueba de telefono59-nuevo/api.py.
import datetime, os, signal, sys, time
G = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(G, '..', 'telefono59-nuevo'))
os.environ.setdefault('ESCENAS', '')
import api as A

def aj(r, clave):
    try:
        for l in open(os.path.join(r.d, 'rocola_os.txt'), encoding='utf-8', errors='replace'):
            if l.startswith(clave + '='): return l.strip().split('=', 1)[1]
    except OSError: pass
    return None
def fiesta(): return A.c59().get('fiesta', {})
def inf(): return A.c59().get('inf', {})
def cuando(**d): return (datetime.datetime.now() + datetime.timedelta(**d)).strftime('%Y-%m-%d %H:%M')
# la fiesta del dia del negocio de hoy (empieza a las 7): hasta las 8 AM del dia siguiente, como la pone la rocola (a cualquier hora que se pruebe)
def hasta_hoy(): return (datetime.datetime.now() - datetime.timedelta(hours=7) + datetime.timedelta(days=1)).strftime('%Y-%m-%d 08:00')
def fiesta_puesta(libre=1): return 'telefono_pedir=1\r\nfiesta_hasta=%s\r\nfiesta_libre=%d\r\nfiesta_inf=0\r\n' % (hasta_hoy(), libre)
# las pulsaciones de api.pagadas, sin las monedas: abre discos y pide canciones con VERDE
def sin_monedas(b): return ','.join('%g:%s' % (b + x, k) for x, k in [(0, '39'), (1.0, '13'), (2.5, '13'), (3.5, '40'), (4.0, '13'), (5.0, '27'), (5.6, '39'), (6.6, '13'), (8.0, '13')])
def monedas(b, n): return ','.join('%g:67' % (b + i * 0.4) for i in range(n))

def escena_libres():
    print('== libres (VERDE sin moneda; creditos al centavo; apagon; terminar con fila)')
    r = A.Rocola('libres', ajustes=fiesta_puesta())
    if not r.arranca(sin_monedas(14)): return
    A.si('la fiesta esta puesta y el celular lo dice', A.espera(lambda: fiesta().get('on') == 1 and fiesta().get('libre') == 1, 20), fiesta())
    A.si('sin una sola moneda: con VERDE suena una y esperan dos o mas', A.espera(lambda: len(A.fila()) >= 2, 60), (A.fila(), A.creditos()))
    time.sleep(6)
    f = A.fila(); n = len(f)
    A.si('creditos 0 y las libres no son de «moneda» ni devuelven', A.creditos() == 0 and all(x['por'] == 'nada' for x in f), (A.creditos(), f))
    A.si('los renglones de la fila en el estado vivo van con «N»', A.espera(lambda: open(os.path.join(r.d, 'rocola_estado.txt')).read().count('cola=N|') == n, 10), open(os.path.join(r.d, 'rocola_estado.txt')).read())
    # (24-12-2026, en la fiesta del dueno: «Lo prendi por accidente y ya no puedo apagarlo») «Repetir» se apaga aunque esperen canciones libres
    A.si('repetir la lista con libres esperando: rep1 0', A.pide('POST', 'api/c59/repetir', modo=1)[0] == 200 and A.c59().get('repetir') == 1 and A.c59().get('rep1') == 0, A.c59().get('rep1'))
    s, j = A.pide('POST', 'api/c59/repetir', modo=2)
    A.si('... y el siguiente toque lo APAGA (200, repetir 0)', s == 200 and j.get('c59', {}).get('repetir') == 0 and A.c59().get('repetir') == 0, (s, j.get('error'), A.c59().get('repetir')))
    A.si('no cuentan en lo mas pedido (sin rocola_estadisticas con pedidas)', 'cancion libre' in r.bitacora())
    A.pide('POST', 'api/pedir/saltar'); time.sleep(1.5)
    A.si('saltar una libre no regala credito', A.creditos() == 0, A.creditos())
    time.sleep(2); n = len(A.fila())
    r.cierra(signal.SIGKILL)
    if not r.arranca(monedas(16, 2)): return
    A.si('apagon a media fiesta: sigue la fiesta, vuelve la fila y no hay creditos regalados', A.espera(lambda: fiesta().get('on') == 1 and len(A.fila()) >= n - 1, 40) and A.creditos() == 0, (fiesta(), len(A.fila()), n, A.creditos()))
    A.si('las monedas que caen en la fiesta siguen dando creditos (8)', A.espera(lambda: A.creditos() == 8, 40), A.creditos())
    antes = A.fila()
    s, j = A.pide('POST', 'api/c59/fiesta', k=A.KE, on=0)
    A.si('el encargado no puede tocar la fiesta (403) ni la ve', s == 403 and 'fiesta' not in (A.estado(A.KE).get('c59') or {}), (s, j))
    s, j = A.pide('POST', 'api/c59/fiesta', on=0)
    A.si('terminar: 200, fiesta apagada, la fila entera y los 8 creditos', s == 200 and fiesta().get('on') == 0 and [x['id'] for x in A.fila()] == [x['id'] for x in antes] and A.creditos() == 8, (s, fiesta().get('on'), len(A.fila()), len(antes), A.creditos()))
    A.si('el archivo de ajustes queda sin fiesta', A.espera(lambda: (aj(r, 'fiesta_hasta') or '') == '', 15), aj(r, 'fiesta_hasta'))
    s, j = A.pide('POST', 'api/c59/fiesta', on=1, libre=0)
    A.si('empezar desde el celular, sin canciones libres: hasta las 8:00 AM', s == 200 and fiesta().get('on') == 1 and fiesta().get('libre') == 0 and fiesta().get('hasta') == '8:00 AM' and A.creditos() == 8, fiesta())
    lista = fiesta().get('lista', [])
    A.si('«¿Lista?»: de 5 a 6 renglones (internet, Spotify, volumen, horas, reloj)', 5 <= len(lista) <= 6 and any('internet' in x['texto'] for x in lista) and any('reloj' in x['texto'] for x in lista), lista)
    s, j = A.pide('POST', 'api/c59/fiesta', on=1, libre=1, sigue=1)
    A.si('«canciones libres» con la fiesta puesta: solo cambia eso', s == 200 and fiesta().get('on') == 1 and fiesta().get('libre') == 1, fiesta())
    A.pide('POST', 'api/c59/fiesta', on=0)
    s, j = A.pide('POST', 'api/c59/fiesta', on=1, libre=0, sigue=1)
    A.si('«canciones libres» de una hoja vieja, con la fiesta ya acabada: no empieza otra', s == 200 and fiesta().get('on') == 0, fiesta())
    r.cierra()

def escena_llena():
    print('== llena (30 libres esperando y creditos: VERDE no cobra; lo del celular no les quita lugar)')
    r = A.Rocola('llena', ajustes=fiesta_puesta())
    if not r.arranca(sin_monedas(14)): return
    A.espera(lambda: len(A.fila()) >= 2, 60); time.sleep(2)
    r.cierra(signal.SIGKILL)
    ruta = os.path.join(r.d, 'rocola_estado.txt')
    l = open(ruta, newline='').read().splitlines(keepends=True)
    cola = [x for x in l if x.startswith('cola=N|')]
    otras = [x for x in l if not x.startswith('cola=')]
    def con(tipo): open(ruta, 'w', newline='').write(''.join(otras + [cola[i % len(cola)].replace('cola=N|', 'cola=%s|' % tipo) for i in range(34)]))
    con('N')
    if not r.arranca(monedas(16, 1) + ',' + sin_monedas(20)): return
    A.si('la moneda da 4 creditos', A.espera(lambda: A.creditos() == 4, 40), A.creditos())
    n = len(A.fila()) + A.estado()['pedir'].get('mas', 0)
    time.sleep(14)
    n2 = len(A.fila()) + A.estado()['pedir'].get('mas', 0)
    A.si('con 30 libres o mas esperando, VERDE no cobra ni mete nada', A.creditos() == 4 and n2 <= n, (A.creditos(), n, n2))
    r.cierra(signal.SIGKILL)
    l = open(ruta, newline='').read().splitlines(keepends=True); otras = [x for x in l if not x.startswith('cola=')]
    con('T')
    if not r.arranca(sin_monedas(14)): return
    cr = A.creditos(); n = len(A.fila()) + A.estado()['pedir'].get('mas', 0)
    A.si('con 30 o mas del celular, el invitado aun pone libres y no cobra', A.espera(lambda: any(x['por'] == 'nada' for x in A.fila()) or len(A.fila()) + A.estado()['pedir'].get('mas', 0) > n, 60) and A.creditos() == cr, (n, cr, A.creditos(), len(A.fila())))
    r.cierra()

def escena_cae():
    # (D1) Spotify no empieza (el Soloist FALSO «cargando» y sin sonido): sus canciones esperan en la fila, pasa antes tu musica y no se toca ningun credito
    print('== cae (Spotify no suena: esperan y pasa antes tu musica)')
    import atexit, subprocess
    api, falso = os.environ.get('API', '/tmp/g1tel-api'), os.environ.get('FALSO', '/tmp/g1tel-falso')
    sx = os.path.join(G, '..', 'spotify-xp')
    if not (os.path.exists(api + '/api-falsa.dll') and os.path.exists(falso + '/soloist-falso.dll')):
        A.si('estan la API falsa y el Soloist falso compilados', False, (api, falso)); return
    r = A.Rocola('cae', ajustes='telefono_pedir=1\r\nspotify=1\r\n')
    with open(os.path.join(r.d, 'rocola_spotify_api.txt'), 'w') as f: f.write('client_id=id-de-prueba\nclient_secret=secreto-de-prueba\n')
    os.chmod(os.path.join(r.d, 'rocola_spotify_api.txt'), 0o600)
    puerto = A.PUERTO + 9; od = os.path.join(r.dir, 'api'); os.makedirs(od); os.makedirs(os.path.join(r.dir, 'soloist'))
    ap = subprocess.Popen(['dotnet', api + '/api-falsa.dll', str(puerto), od, 'id-de-prueba', 'secreto-de-prueba', 'refresco-1'], stdout=open(od + '/salida.txt', 'w'), stderr=subprocess.STDOUT)
    atexit.register(ap.kill)
    A.espera(lambda: os.path.exists(od + '/listo'), 20)
    B = 'http://127.0.0.1:%d' % puerto
    r.extra = {'ROCOLA_SPOTIFY_API': B + '/v1', 'ROCOLA_SPOTIFY_CUENTAS': B, 'ROCOLA_CATALOGO_URL': B + '/catalogo', 'ROCOLA_PORTADAS_CATALOGO': B, 'ROCOLA_SOLOIST_DATOS': os.path.join(r.dir, 'soloist'),
               'ROCOLA_SOLOIST_BIN': sx + '/vigilante-falso.sh', 'SOLOIST_FALSO_BIN': falso, 'SOLOIST_FALSO_LOG': r.dir + '/falso.txt', 'VIGILANTE_FALSO_LOG': r.dir + '/vigilante.txt', 'SOLOIST_FALSO_SOLO_CARGA': '1'}
    if not r.arranca(): return
    j = {}
    def busca():
        j.clear(); j.update(A.get('api/c59/buscar', q='inventad')); return len(j.get('spotify', [])) >= 3
    A.si('tres de Spotify para pedir', A.espera(busca, 90), j)
    if not j.get('spotify'): r.cierra(); ap.kill(); return
    cr = A.creditos()
    for x in j['spotify'][:3]: A.pide('POST', 'api/pedir/poner', id=x['ref']); time.sleep(1)
    A.pon('Ruido de Fondo')
    nombre = lambda: (A.estado().get('suena') or {}).get('titulo', '')
    A.si('la primera de Spotify no empieza y pasa tu musica', A.espera(lambda: 'Ruido' in nombre(), 70), (nombre(), A.fila()))
    cola = A.estado()['pedir']['cola']
    A.si('las tres de Spotify siguen en la fila, sin creditos de mas', len(cola) == 3 and A.creditos() == cr, (cola, cr, A.creditos()))
    A.pide('POST', 'api/pedir/saltar')
    time.sleep(8)
    A.si('sin mas de tu musica: esperan calladas, no se tiran una tras otra', len(A.estado()['pedir']['cola']) == 3 and not (A.estado().get('suena') or {}).get('hay'), (A.estado().get('suena'), len(A.estado()['pedir']['cola'])))
    A.si('el infinito entra con tu musica aunque haya de Spotify esperando', A.pide('POST', 'api/pedir/infinito', on=1)[0] == 200 and A.espera(lambda: (A.estado().get('suena') or {}).get('hay') and len(A.estado()['pedir']['cola']) >= 3, 60), (A.estado().get('suena'), A.estado()['pedir']['cola']))
    # corte de luz (cierre de golpe) con las de Spotify en la fila: al volver siguen ahi, sin creditos de mas
    fila0 = sorted(x['t'] for x in A.estado()['pedir']['cola']); cr = A.creditos(); time.sleep(3)
    r.p.kill(); r.p.wait(); r.salida.close(); r.p = None
    if not r.arranca(): return
    A.si('tras un corte de luz las de Spotify siguen en la fila', A.espera(lambda: set(fila0) <= set(x['t'] for x in A.estado()['pedir']['cola']) and len(fila0) > 0, 20), (fila0, A.estado()['pedir']['cola']))
    A.si('... y los creditos igual', A.creditos() == cr, (cr, A.creditos()))
    r.cierra(); ap.kill()

def escena_vuelve():
    # (la 59, segunda vuelta) solo hay de Spotify en la fila. Cortado desde antes de intentarlo: a los 45 s queda puesto «Spotify no disponible». Al volver
    # Spotify suena en un minuto como mucho, tambien despues del tercer fallo y aunque su conexion haya parpadeado varias veces antes
    print('== vuelve (Spotify regresa: suena en menos de un minuto; el aviso fijo sale tambien sin sesion)')
    import atexit, glob, subprocess
    api, falso = os.environ.get('API', '/tmp/g1tel-api'), os.environ.get('FALSO', '/tmp/g1tel-falso')
    if not (os.path.exists(api + '/api-falsa.dll') and os.path.exists(falso + '/soloist-falso.dll')):
        A.si('estan la API falsa y el Soloist falso compilados', False, (api, falso)); return
    r = A.Rocola('vuelve', ajustes='telefono_pedir=1\r\nspotify=1\r\n')
    with open(os.path.join(r.d, 'rocola_spotify_api.txt'), 'w') as f: f.write('client_id=id-de-prueba\nclient_secret=secreto-de-prueba\n')
    os.chmod(os.path.join(r.d, 'rocola_spotify_api.txt'), 0o600)
    puerto = A.PUERTO + 9; od = os.path.join(r.dir, 'api'); so = os.path.join(r.dir, 'soloist'); os.makedirs(od); os.makedirs(so)
    ap = subprocess.Popen(['dotnet', api + '/api-falsa.dll', str(puerto), od, 'id-de-prueba', 'secreto-de-prueba', 'refresco-1'], stdout=open(od + '/salida.txt', 'w'), stderr=subprocess.STDOUT)
    atexit.register(ap.kill)
    A.espera(lambda: os.path.exists(od + '/listo'), 20)
    # el vigilante falso de siempre, leyendo su modo de un archivo cada vez que vuelve a abrir el Soloist
    vig = os.path.join(r.dir, 'vigila.sh'); t = open(os.path.join(G, '..', 'spotify-xp', 'vigilante-falso.sh'), encoding='utf-8').read()
    ancla = '  dotnet "$SOLOIST_FALSO_BIN/soloist-falso.dll"'; assert t.count(ancla) == 1
    open(vig, 'w', encoding='utf-8').write(t.replace(ancla, '  set -a; unset SOLOIST_FALSO_SOLO_CARGA SOLOIST_FALSO_SESION; [ -f "$ROCOLA_SOLOIST_DATOS/modo.env" ] && . "$ROCOLA_SOLOIST_DATOS/modo.env"; set +a\n' + ancla)); os.chmod(vig, 0o755)
    def modo(x):
        open(so + '/modo.env', 'w').write(x + '\n')
        for c in glob.glob('/proc/[0-9]*/cmdline'):
            try: l = open(c, 'rb').read().split(b'\0')
            except OSError: continue
            if any(b'soloist-falso.dll' in x for x in l) and so.encode() in l: os.kill(int(c.split('/')[2]), signal.SIGKILL)
    B = 'http://127.0.0.1:%d' % puerto
    r.extra = {'ROCOLA_SPOTIFY_API': B + '/v1', 'ROCOLA_SPOTIFY_CUENTAS': B, 'ROCOLA_CATALOGO_URL': B + '/catalogo', 'ROCOLA_PORTADAS_CATALOGO': B, 'ROCOLA_SOLOIST_DATOS': so,
               'ROCOLA_SOLOIST_BIN': vig, 'SOLOIST_FALSO_BIN': falso, 'SOLOIST_FALSO_LOG': r.dir + '/falso.txt', 'VIGILANTE_FALSO_LOG': r.dir + '/vigilante.txt'}
    if not r.arranca(): return
    j = {}
    def busca():
        j.clear(); j.update(A.get('api/c59/buscar', q='inventad')); return len(j.get('spotify', [])) >= 3
    A.si('tres de Spotify para pedir', A.espera(busca, 90), j)
    if not j.get('spotify'): r.cierra(); ap.kill(); return
    suena = lambda: (A.estado().get('suena') or {})
    toca = lambda: suena().get('hay') and ((((A.estado().get('ideas') or {}).get('fila') or {}).get('suena') or {}).get('pos') or A.c59().get('pos') or 0) > 1   # (suena de verdad, no solo «cargando»)
    def bita(): return ''.join(open(f, encoding='utf-8', errors='replace').read() for f in glob.glob(r.d + '/rocola_os_bitacora*.txt'))
    cola = lambda: len(A.estado()['pedir']['cola'])
    # 1. «cargando» sin sonido: dos fallos y vuelve
    modo('SOLOIST_FALSO_SOLO_CARGA=1'); time.sleep(8); cr = A.creditos()
    # (con el Soloist recien reabierto y sin sesion la rocola contesta que no y no cobra: se insiste)
    A.si('entran las tres', all(A.espera(lambda: A.pide('POST', 'api/pedir/poner', id=x['ref'])[0] == 200, 40) for x in j['spotify'][:3]), cola())
    A.si('no empieza y las tres esperan', A.espera(lambda: bita().count('no empezo: espera en la fila') >= 1 and cola() == 3, 60), cola())
    A.si('sin nada mas que tocar se vuelve a probar al minuto (tres fallos)', A.espera(lambda: bita().count('no empezo: espera en la fila') >= 3, 230), bita().count('no empezo'))
    modo(''); t0 = time.time()
    A.si('vuelve despues del tercer fallo: suena en menos de 75 s', A.espera(toca, 75), (suena(), cola()))
    print('      tardo %.0f s' % (time.time() - t0))
    A.si('los creditos igual', A.creditos() == cr, (cr, A.creditos()))
    # 2. sin sesion desde antes de intentarla: el aviso fijo a los 45 s
    n = bita().count('queda puesto'); modo('SOLOIST_FALSO_SESION=0'); time.sleep(3)
    A.pide('POST', 'api/pedir/saltar')
    A.si('sin sesion: a los 45 s de silencio queda puesto el aviso', A.espera(lambda: bita().count('queda puesto') > n, 90), bita()[-600:])
    A.si('... y las que faltan siguen en la fila', cola() >= 1, cola())
    modo(''); t0 = time.time()
    A.si('vuelve la sesion: suena en menos de 75 s', A.espera(toca, 75), (suena(), cola()))
    print('      tardo %.0f s' % (time.time() - t0))
    r.cierra(); ap.kill()

def escena_tope():
    print('== tope (el celular del dueno en la fiesta: 20 por minuto y mas de 30 en la fila)')
    r = A.Rocola('tope', ajustes='telefono_pedir=1\r\n')
    if not r.arranca(A.pagadas(14)): return
    A.espera(lambda: len(A.fila()) >= 2, 60); time.sleep(3)
    cr = A.creditos()
    cod = [A.pon('Mirando la Luna' if i % 2 else 'Amanecer Contigo')[0] for i in range(7)]
    A.si('sin fiesta: la septima del minuto, 429', cod[:6] == [200] * 6 and cod[6] == 429, cod)
    A.pide('POST', 'api/c59/fiesta', on=1, libre=1)
    cod = [A.pon('Mirando la Luna' if i % 2 else 'Amanecer Contigo')[0] for i in range(15)]
    A.si('en fiesta: entran hasta 20 en el minuto y la 21 avisa', cod[:14] == [200] * 14 and cod[14] == 429, cod)
    cod = [A.pon('Ruido de Fondo')[0] for i in range(3)]
    A.si('...', cod[0] == 429, cod)
    time.sleep(62)
    cod = [A.pon('Mirando la Luna' if i % 2 else 'Amanecer Contigo')[0] for i in range(16)]
    n = len(A.estado()['pedir']['cola']) + A.estado()['pedir'].get('mas', 0)
    A.si('en fiesta: la fila pasa de 30 (hay %d) y los creditos no cambian' % n, n > 30 and A.creditos() == cr, (cod, n, cr, A.creditos()))
    A.pide('POST', 'api/c59/fiesta', on=0)
    s, j = A.pon('Sin Portada')
    A.si('terminada la fiesta vuelve el tope de 30 y lo que entro sigue ahi', s in (409, 429) and len(A.fila()) > 30, (s, j.get('error'), len(A.fila())))
    r.cierra()

def escena_infinito():
    print('== infinito (las 5 con su porque y sus botones)')
    r = A.Rocola('infinito', ajustes='telefono_pedir=1\r\n')
    if not r.arranca(A.pagadas(3)): return
    A.espera(lambda: len(A.fila()) >= 2, 60); time.sleep(2)
    for _ in range(12):   # las pagadas fuera (con lo puesto a mano esperando, el infinito no piensa); saltar una de cliente antes de la mitad devuelve su credito
        if not A.estado().get('suena') and not A.fila(): break
        A.pide('POST', 'api/pedir/saltar'); time.sleep(3)
    cr = A.creditos()
    s, j = A.pide('POST', 'api/c59/fiesta', on=1, libre=1)
    A.si('la fiesta enciende el infinito con animo Fiesta sin tocar infinito_on ni infinito_animo', s == 200 and inf().get('on') == 1 and inf().get('animo') == 3 and (aj(r, 'infinito_on') or '0') == '0' and aj(r, 'infinito_animo') is None, (inf(), aj(r, 'infinito_on')))
    A.si('hay pensadas con su porque', A.espera(lambda: A.estado().get('suena') and len(inf().get('cinco', [])) >= 2, 180), inf())
    time.sleep(8)
    c = inf().get('cinco', [])
    A.si('cinco: %d, con titulo, porque e id' % len(c), 2 <= len(c) <= 5 and all(x['titulo'] and x['porque'] and x['id'] for x in c), c)
    A.si('las cinco son distintas', len(set((x['titulo'], x.get('artista')) for x in c)) == len(c), c)
    A.pide('POST', 'api/c59/inf/quita', id=c[-1]['id'])
    A.si('quitar una: ya no esta', c[-1]['id'] not in [x['id'] for x in inf().get('cinco', [])], inf().get('cinco'))
    c = inf().get('cinco', [])
    s, j = A.pide('POST', 'api/c59/inf/sube', id=c[0]['id'])
    A.si('subir una: entra a la fila como del telefono («celular») y no cambia creditos', s == 200 and A.espera(lambda: any(x['por'] == 'celular' for x in A.fila()), 10) and A.creditos() == cr, (s, j.get('error'), A.fila(), A.creditos()))
    A.si('saltarla desde la fila: sin devolver credito', A.pide('POST', 'api/pedir/saltar')[0] == 200 and A.creditos() == cr, A.creditos())
    time.sleep(6)
    s, j = A.pide('POST', 'api/c59/inf/otras')
    A.si('«Otras 5»: 200', s == 200, (s, j.get('error')))
    s, j = A.pide('POST', 'api/c59/inf/empieza', ambiente='rock')
    A.si('«¿Con que empezamos?»: rock, 200', s == 200 and A.espera(lambda: (aj(r, 'infinito_rumbo') or '').startswith('rock|'), 15), (s, aj(r, 'infinito_rumbo')))
    A.pide('POST', 'api/pedir/saltar')   # la que subio (del telefono) fuera: la que sigue ya es del infinito
    A.espera(lambda: inf().get('porque'), 90); time.sleep(3)
    s, j = A.pide('POST', 'api/c59/inf/mas-asi')
    A.si('«Mas asi» con una del infinito: 200', s == 200, (s, j.get('error'), inf()))
    time.sleep(4)
    A.espera(lambda: inf().get('porque'), 60)
    suena = (A.estado().get('suena') or {})
    s, j = A.pide('POST', 'api/c59/inf/esta-no', que='nunca')
    A.si('«Esta no» (nunca): salta, sin credito, y queda en la lista para regresarla', s == 200 and A.creditos() == cr and len(inf().get('nunca', [])) == 1, (s, j.get('error'), inf().get('nunca'), suena))
    time.sleep(2)
    A.si('lo que no quiere queda guardado', os.path.exists(os.path.join(r.d, 'rocola_infinito_no.txt')) and 'nunca\t' in open(os.path.join(r.d, 'rocola_infinito_no.txt'), encoding='utf-8').read())
    n = (inf().get('nunca') or [{}])[0]
    s, j = A.pide('POST', 'api/c59/inf/nunca-quita', id=n.get('id', 0))
    A.si('regresarla: la lista queda vacia', s == 200 and inf().get('nunca') == [], inf().get('nunca'))
    s, j = A.pide('POST', 'api/pedir/infinito', on=0)
    A.si('apagar el infinito en fiesta solo apaga la capa de la fiesta', inf().get('on') == 0 and A.espera(lambda: aj(r, 'fiesta_inf') == '0', 15) and (aj(r, 'infinito_on') or '0') == '0', (inf(), aj(r, 'fiesta_inf')))
    A.pide('POST', 'api/c59/fiesta', on=0)
    A.si('al terminar la fiesta: infinito como estaba (apagado) y creditos iguales', inf().get('on') == 0 and A.creditos() == cr, (inf(), cr, A.creditos()))
    r.cierra()
    malas = [l for l in r.bitacora().splitlines() if 'Exception' in l and 'HttpRequestException' not in l]   # (internet y letra son falsos: esas se esperan)
    A.si('sin excepciones en la bitacora', not malas, malas[:3])

def escena_amanece():
    print('== amanece (las 8 AM, otro dia tras apagarla con su boton, apagon)')
    r = A.Rocola('amanece', ajustes='telefono_pedir=1\r\ninfinito_on=1\r\nfiesta_hasta=%s\r\nfiesta_inf=1\r\n' % cuando(minutes=-30))
    if not r.arranca(): return
    A.si('una fiesta que ya paso: al prender esta apagada', A.espera(lambda: fiesta().get('on') == 0 and (aj(r, 'fiesta_hasta') or '') == '', 20), (fiesta(), aj(r, 'fiesta_hasta')))
    A.si('el infinito del dueno (encendido) sigue: no se apago con el boton', aj(r, 'infinito_on') == '1')
    r.cierra(signal.SIGTERM)
    marca = os.path.join(r.d, 'rocola_apagada_boton.txt')
    A.si('apagar con el boton (SIGTERM) deja apuntado el dia', os.path.exists(marca) and len(open(marca).read().strip()) == 10, os.listdir(r.d))
    if not r.arranca(): return
    A.si('prendida el mismo dia: el infinito sigue encendido y la marca se borra', A.espera(lambda: not os.path.exists(marca), 20) and aj(r, 'infinito_on') == '1', aj(r, 'infinito_on'))
    r.cierra(signal.SIGKILL)
    A.si('un apagon no deja marca', not os.path.exists(marca))
    open(marca, 'w').write('2020-01-01\n')
    if not r.arranca(): return
    A.si('apagada con el boton y prendida otro dia: el infinito empieza apagado', A.espera(lambda: aj(r, 'infinito_on') == '0', 20), aj(r, 'infinito_on'))
    s, j = A.pide('POST', 'api/c59/fiesta', on=1, libre=1)
    hasta = aj(r, 'fiesta_hasta')
    r.cierra(signal.SIGTERM)
    open(marca, 'w').write('2020-01-01\n')
    if not r.arranca(): return
    A.si('una fiesta apagada con el boton y otro dia: se acaba', A.espera(lambda: fiesta().get('on') == 0, 20), (hasta, fiesta()))
    r.cierra()
    # la hora de fin llega con la rocola prendida
    r = A.Rocola('ocho', ajustes='telefono_pedir=1\r\nfiesta_hasta=%s\r\n' % cuando(minutes=3))   # (con la maquina cargada arrancar tarda mas de un minuto)
    # (como una reapertura: al prender de verdad, una fiesta que acaba hoy a deshoras se toma por la de otro dia; las de verdad acaban a las 8)
    open(os.path.join(r.run, 'rocola-fiesta-viva'), 'w').write('1\n')
    t0 = time.time()
    if not r.arranca(): return
    print('      (arranco en %.0f s)' % (time.time() - t0))
    A.si('con 3 minutos por delante: hay fiesta', A.espera(lambda: fiesta().get('on') == 1, 20), (aj(r, 'fiesta_hasta'), fiesta()))
    A.si('al llegar la hora se acaba sola', A.espera(lambda: fiesta().get('on') == 0 and (aj(r, 'fiesta_hasta') or '') == '', 200), (fiesta(), aj(r, 'fiesta_hasta')))
    r.cierra()

if __name__ == '__main__':
    for e in os.environ['ESCENAS'].split() or ['libres', 'llena', 'tope', 'infinito', 'amanece']:
        try: globals()['escena_' + e]()
        except Exception as ex:
            import traceback; traceback.print_exc(); A.si('la escena %s termina' % e, False, ex)
        for v in A.vivas: v.cierra(signal.SIGKILL)
    print('\n%d bien, %d mal' % (A.bien, A.mal))
    sys.exit(1 if A.mal else 0)
