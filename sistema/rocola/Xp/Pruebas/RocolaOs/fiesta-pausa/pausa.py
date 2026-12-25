#!/usr/bin/env python3
# Ver prueba.sh. Usa la rocola de prueba de telefono59-nuevo/api.py.
import atexit, datetime, glob, os, re, signal, subprocess, sys, time
import numpy as np
G = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(G, '..', 'telefono59-nuevo'))
ESCENAS = os.environ['ESCENAS'].split()
os.environ['ESCENAS'] = ''
import api as A

def hasta(): return (datetime.datetime.now() - datetime.timedelta(hours=7) + datetime.timedelta(days=1)).strftime('%Y-%m-%d 08:00')
def fiesta_puesta(mas=''): return 'telefono_pedir=1\r\nfiesta_hasta=%s\r\nfiesta_libre=1\r\nfiesta_inf=0\r\n%s' % (hasta(), mas)
def fiesta(): return A.c59().get('fiesta', {})
def en_pausa(): return (fiesta().get('pausa') or {}).get('on')
def pausa(on): return A.pide('POST', 'api/c59/pausa', on=on)
def pos(): return A.c59().get('pos') or 0
def titulo(): return (A.estado().get('suena') or {}).get('titulo', '')
def cola(): return len(A.estado()['pedir']['cola'])

# lo que salio de la tarjeta: cada silencio, y por donde iba la cancion antes y despues (por la frecuencia)
def silencios(r, base, pend):
    reg = open(r.dir + '/registro.txt').read()
    rate, ch, fmt = [int(x) for x in re.search(r'rate=(\d+) ch=(\d+) fmt=(\d+)', reg).groups()]
    tipo, esc = {2: (np.int16, 32768.0), 10: (np.int32, 2147483648.0), 14: (np.float32, 1.0)}[fmt]
    x = np.fromfile(r.dir + '/sonado.raw', tipo)
    x = x[:len(x) // ch * ch].reshape(-1, ch)[:, 0].astype(np.float64) / esc
    b = rate // 100
    rms = np.sqrt((x[:len(x) // b * b].reshape(-1, b) ** 2).mean(axis=1))
    on = rms > 0.004
    def donde(a, z):
        v = x[a:z]; e = np.abs(np.fft.rfft(v * np.hanning(len(v)), 1 << 18)); k = int(e[1:].argmax()) + 1
        y0, y1, y2 = np.log(e[k - 1:k + 2] + 1e-20); k += 0.5 * (y0 - y2) / (y0 - 2 * y1 + y2)
        return (k * rate / (1 << 18) - base) / pend
    n = rate // 20
    res, i = [], 0
    idx = np.flatnonzero(on)
    for a, z in zip(idx[:-1], idx[1:]):
        if (z - a) * b < rate * 0.3: continue
        fin, ini = (a + 1) * b, z * b
        if fin - n * 5 < 0 or ini + n * 5 > len(x): continue
        # (50 ms metidos en el sonido entero, lejos de las rampas; el centro de la ventana da el instante)
        antes = donde(fin - int(rate * 0.2) - n, fin - int(rate * 0.2)) + 0.2 + 0.025
        despues = donde(ini + int(rate * 0.25), ini + int(rate * 0.25) + n) - 0.25 - 0.025
        res.append(((ini - fin) / rate, antes, despues))
    return res

# LOS 3 s QUE SIGUEN A CADA «seguir»: la cancion avanza pareja (sin brincos de mas de 0,1 s) y sin huecos mudos de mas de 50 ms. Lo que Soloist tira
# al pausar se oia un segundo DESPUES de seguir: mirar solo la orilla del silencio no lo ve.
def tirones(r, base, pend):
    reg = open(r.dir + '/registro.txt').read()
    rate, ch, fmt = [int(x) for x in re.findall(r'rate=(\d+) ch=(\d+) fmt=(\d+)', reg)[-1]]
    tipo, esc = {2: (np.int16, 32768.0), 10: (np.int32, 2147483648.0), 14: (np.float32, 1.0)}[fmt]
    x = np.fromfile(r.dir + '/sonado.raw', tipo)
    x = x[:len(x) // ch * ch].reshape(-1, ch)[:, 0].astype(np.float64) / esc
    W, H, N = rate // 25, rate // 100, 1 << 14
    n = max(0, (len(x) - W) // H)
    pos = np.full(n, np.nan); win = np.hanning(W)
    for i in range(n):
        v = x[i * H:i * H + W]
        if np.sqrt((v * v).mean()) < 0.003: continue
        e = np.abs(np.fft.rfft(v * win, N)); k = int(e[5:].argmax()) + 5
        a, b, c = np.log(e[k - 1:k + 2] + 1e-20); k += 0.5 * (a - c) / (a - 2 * b + c)
        pos[i] = (k * rate / N - base) / pend
    mudo = np.isnan(pos)
    res, vistas, i = [], 0, 0
    while i < n:
        if not mudo[i]: i += 1; continue
        j = i
        while j < n and mudo[j]: j += 1
        if (j - i) >= 60 and i > 0 and j < n:          # una pausa (0,6 s o mas): se mira lo que sigue
            a, z = j + 30, min(n, j + 300)
            k = a
            while k < z and not all(mudo[k:k + 60]): k += 1      # (hasta la siguiente pausa)
            if k < z: z = k - 40                                 # (sin la bajada de la pausa que sigue)
            if z - a > 50:
                vistas += 1
                off = pos[a:z] - np.arange(a, z) * H / rate
                hueco, seguido = 0, 0
                for m in mudo[a:z]:
                    seguido = seguido + 1 if m else 0; hueco = max(hueco, seguido)
                # (mediana de 70 ms: el cruce de 5 ms entre lo de antes y lo del seek desvia una o dos ventanas; un brinco de verdad se queda)
                liso = [np.median(v[~np.isnan(v)]) for v in (off[max(0, k - 3):k + 4] for k in range(len(off))) if (~np.isnan(v)).any()]
                brinco = float(max(liso) - min(liso))
                if hueco > 5 or brinco > 0.1: res.append((round(j * H / rate, 2), hueco * 10, round(brinco, 2)))
        i = j
    return vistas, res

def escena_mp3():
    print('== mp3 (pausar y seguir; moneda, pedir, boton SALTAR, saltar y regresar del celular, fin de la fiesta)')
    r = A.Rocola('mp3', ajustes=fiesta_puesta())
    if not r.arranca('26:67,52:16,52.25:16'): return   # (SALTAR dos veces seguidas: el segundo toque no salta la pagada)
    t0 = time.time()
    s, j = pausa(1)
    A.si('sin nada sonando: pausar contesta que no (409)', s == 409, (s, j))
    A.si('pide la del barrido y suena', A.pon('Largo')[0] == 200 and A.espera(lambda: titulo() == 'Largo' and pos() >= 4, 40), titulo())
    cr = A.creditos()
    A.si('el estado: puede 1, sin pausa', fiesta().get('puede') == 1 and en_pausa() == 0, fiesta())
    A.si('el encargado: 403', A.pide('POST', 'api/c59/pausa', k=A.KE, on=1)[0] == 403)
    s, j = pausa(1); s2, _ = pausa(1)
    A.si('pausa (dos veces: lo mismo)', s == 200 and s2 == 200 and en_pausa() == 1, (s, s2, fiesta()))
    time.sleep(1); pausa(0); A.si('sigue', en_pausa() == 0); time.sleep(3)
    for v in (1, 0, 1, 0): pausa(v)
    time.sleep(3)
    pausa(1); time.sleep(1); p0 = pos()
    A.si('con la pausa puesta entra la moneda (+4)', A.espera(lambda: A.creditos() == cr + 4, max(5, 34 - (time.time() - t0))), (cr, A.creditos()))
    A.si('y el celular pide: entra a la fila y no empieza', A.pon('Corto')[0] == 200 and cola() == 1 and titulo() == 'Largo', (cola(), titulo()))
    rv = A.get('api/c59/revisa?que=nosuena')
    A.si('«¿Que le pasa?» dice que esta en pausa', 'en pausa' in str(rv), rv)
    time.sleep(12)
    A.si('el celular ensena el mismo segundo que al pausar', pos() == p0, (p0, pos()))
    A.si('15 s despues (los vigias, a los 10 s) sigue igual: misma cancion, mismo sitio, sigue en pausa', titulo() == 'Largo' and abs(pos() - p0) <= 1 and en_pausa() == 1 and fiesta().get('pausa', {}).get('desde_seg', 0) >= 12, (titulo(), p0, pos(), fiesta()))
    A.si('el boton SALTAR (a los 52 s) solo quita la pausa: la misma, creditos iguales', A.espera(lambda: en_pausa() == 0, max(5, 62 - (time.time() - t0))) and titulo() == 'Largo' and cola() == 1 and A.creditos() == cr + 4, (titulo(), cola(), A.creditos()))
    time.sleep(3)
    sil = [s for s in silencios(r, 200, 20) if s[0] > 0.6]
    for d, a, b in sil: print('      silencio de %5.2f s: iba en %6.2f y sigue en %6.2f (%+.2f s)' % (d, a, b, b - a))
    A.si('en la tarjeta: las pausas largas callan y siguen donde iban (menos de 0,5 s)', len(sil) >= 2 and all(abs(b - a) <= 0.5 for _, a, b in sil), sil)
    pausa(1); time.sleep(1)
    A.pide('POST', 'api/pedir/saltar')
    A.si('saltar del celular en pausa: suena la siguiente, sin pausa', A.espera(lambda: titulo() == 'Corto' and en_pausa() == 0 and pos() >= 2, 20), (titulo(), en_pausa(), pos()))
    pausa(1); time.sleep(1)
    s, j = A.pide('POST', 'api/pedir/regresar')
    A.si('regresar del celular en pausa: vuelve la de antes, sin pausa', s == 200 and A.espera(lambda: titulo() == 'Largo' and en_pausa() == 0 and pos() >= 1, 20), (s, j.get('error'), titulo(), en_pausa()))
    pausa(1); time.sleep(1); p0 = pos()
    A.pide('POST', 'api/c59/fiesta', on=0)
    A.si('terminar la fiesta en pausa: sigue sola', A.espera(lambda: pos() > p0 + 1.5, 20), (p0, pos()))
    A.si('... y fuera de la fiesta ya no se puede pausar', pausa(1)[0] == 409)
    A.si('creditos al centavo', A.creditos() == cr + 4, (cr, A.creditos()))
    b = r.bitacora()
    A.si('la bitacora dice en pausa y sigue, con quien', b.count('en pausa (') >= 4 and 'sigue («Teléfono del Dueño»' in b and 'sigue (el boton SALTAR' in b and 'sigue (se acabo la fiesta' in b, b[-900:])
    r.cierra()

def escena_orillas():
    print('== orillas (pausa en los ultimos 2 s, al abrir, y apagon en pausa)')
    r = A.Rocola('orillas', ajustes=fiesta_puesta())
    if not r.arranca(): return
    A.pon('Corto'); A.si('suena la corta', A.espera(lambda: titulo() == 'Corto' and pos() >= 2, 40), titulo())
    A.pon('Largo'); cr = A.creditos()
    A.espera(lambda: pos() >= 32, 45)
    pausa(1); p0 = pos()
    time.sleep(6)
    A.si('pausa a %d s de 34: no pasa a la siguiente' % p0, titulo() == 'Corto' and cola() == 1 and en_pausa() == 1, (titulo(), pos(), cola()))
    q = A.estado()['pedir']['cola']
    s, j = A.pide('POST', 'api/pedir/mover?k=%s&a=0' % q[0]['k'])
    A.si('en pausa y por acabar, la fila se puede mover', s == 200, (s, j.get('error')))
    pausa(0)
    A.si('sigue: acaba y entra la otra sola', A.espera(lambda: titulo() == 'Largo' and pos() >= 1, 25), (titulo(), pos()))
    A.pon('Corto'); time.sleep(1)
    A.pide('POST', 'api/pedir/saltar'); pausa(1); time.sleep(5); p0 = pos()
    A.si('pausa al abrir: la nueva no avanza', titulo() == 'Corto' and en_pausa() == 1 and p0 <= 2, (titulo(), p0, en_pausa()))
    time.sleep(3); A.si('... quieta', pos() == p0, (p0, pos()))
    pausa(0); A.si('y al seguir suena', A.espera(lambda: pos() >= p0 + 2, 20), pos())
    A.pon('Largo'); pausa(1); time.sleep(3); antes = (titulo(), cola(), A.creditos())
    r.p.kill(); r.p.wait(); r.salida.close(); r.p = None
    if not r.arranca(): return
    A.si('apagon en pausa: vuelve SIN pausa, la misma fila y los mismos creditos', A.espera(lambda: titulo() == 'Corto' and pos() >= 1, 40) and en_pausa() == 0 and (titulo(), cola(), A.creditos()) == antes and A.creditos() == cr, (antes, titulo(), cola(), A.creditos(), fiesta()))
    r.cierra()

# vacia: si al pausar Soloist tira lo que no se habia leido (como el de verdad, hasta donde se sabe) o se lo queda (25-12-2026: asi se esperaban los dos)
def con_spotify(nombre, vacia, mas):
    api, falso = os.environ.get('API', '/tmp/g1tel-api'), os.environ.get('FALSO', '/tmp/g1tel-falso')
    if not (os.path.exists(api + '/api-falsa.dll') and os.path.exists(falso + '/soloist-falso.dll')):
        A.si('estan la API falsa y el Soloist falso compilados', False, (api, falso)); return None, None, None
    r = A.Rocola(nombre, ajustes=fiesta_puesta('spotify=1\r\n'))
    with open(os.path.join(r.d, 'rocola_spotify_api.txt'), 'w') as f: f.write('client_id=id-de-prueba\nclient_secret=secreto-de-prueba\n')
    os.chmod(os.path.join(r.d, 'rocola_spotify_api.txt'), 0o600)
    puerto = A.PUERTO + 9; od = os.path.join(r.dir, 'api'); so = os.path.join(r.dir, 'soloist'); os.makedirs(od); os.makedirs(so)
    ap = subprocess.Popen(['dotnet', api + '/api-falsa.dll', str(puerto), od, 'id-de-prueba', 'secreto-de-prueba', 'refresco-1'], stdout=open(od + '/salida.txt', 'w'), stderr=subprocess.STDOUT)
    atexit.register(ap.kill)
    A.espera(lambda: os.path.exists(od + '/listo'), 20)
    B = 'http://127.0.0.1:%d' % puerto
    r.extra = dict({'ROCOLA_SPOTIFY_API': B + '/v1', 'ROCOLA_SPOTIFY_CUENTAS': B, 'ROCOLA_CATALOGO_URL': B + '/catalogo', 'ROCOLA_PORTADAS_CATALOGO': B, 'ROCOLA_SOLOIST_DATOS': so,
               'ROCOLA_SOLOIST_BIN': os.path.join(G, '..', 'spotify-xp', 'vigilante-falso.sh'), 'SOLOIST_FALSO_BIN': falso, 'SOLOIST_FALSO_LOG': r.dir + '/falso.txt',
               'VIGILANTE_FALSO_LOG': r.dir + '/vigilante.txt', 'SOLOIST_FALSO_BARRIDO': '1', 'SOLOIST_FALSO_PAUSA_VACIA': vacia, 'SOLOIST_FALSO_COLCHON_MS': os.environ.get('COL', '250'), 'SOLOIST_FALSO_SEG': '100'}, **mas)
    return r, ap, so

# LA MUSICA DE LA CASA (la que se pone desde la app de Spotify): al quitar la pausa sigue la misma, no se queda callada
def escena_casa(vacia='1'):
    print('== casa (musica desde la app de Spotify; al pausar Soloist %s lo que no se habia leido)' % ('tira' if vacia == '1' else 'se queda con'))
    r, ap, so = con_spotify('casa' + vacia, vacia, {'SOLOIST_FALSO_GUION': '14:celular:spotify:track:f660d090aa'})
    if r is None or not r.arranca(): return
    A.pide('POST', 'api/spotify', on=1)
    A.si('suena la de la casa', A.espera(lambda: A.estado()['suena'].get('deLaCasa') and pos() >= 3, 50), (titulo(), pos()))
    cual = titulo()
    for seg in (3, 9):
        pausa(1); time.sleep(seg); p = pos(); pausa(0); t0 = time.time()
        ok = A.espera(lambda: pos() >= p + 2, 14)
        A.si('pausa de %g s: sigue la misma desde %g (tardo %.1f s)' % (seg, p, time.time() - t0), ok and titulo() == cual and time.time() - t0 < 8, (p, pos(), titulo(), A.estado()['suena']))
        time.sleep(2)
    time.sleep(6); A.si('... y a los 8 s ahi va', titulo() == cual and pos() >= p + 7, (p, pos(), titulo()))
    r.cierra(); ap.kill()

def escena_spotify(vacia='1'):
    print('== spotify (Soloist FALSO que al pausar %s lo que no se habia leido)' % ('tira' if vacia == '1' else 'se queda con'))
    r, ap, so = con_spotify('spotify' + vacia, vacia, {})
    if r is None: return
    if not r.arranca(): return
    def bita(): return ''.join(open(f, encoding='utf-8', errors='replace').read() for f in glob.glob(r.d + '/rocola_os_bitacora*.txt'))
    j = {}
    def busca():
        j.clear(); j.update(A.get('api/c59/buscar', q='inventad')); return len(j.get('spotify', [])) >= 3
    if not A.espera(busca, 90): A.si('hay de Spotify para pedir', False, j); r.cierra(); ap.kill(); return
    ref = j['spotify']
    A.si('pide una de Spotify y suena', A.espera(lambda: A.pide('POST', 'api/pedir/poner', id=ref[0]['ref'])[0] == 200, 30) and A.espera(lambda: pos() >= 4, 60), (titulo(), pos()))
    cual = titulo(); cr = A.creditos()
    def toca(seg):
        pausa(1); time.sleep(seg); p = pos(); pausa(0)
        ok = A.espera(lambda: pos() >= p + 2, 15)
        A.si('pausa de %g s: sigue la misma desde %g' % (seg, p), ok and titulo() == cual and A.creditos() == cr, (p, pos(), titulo(), A.creditos()))
        time.sleep(1)
    toca(1); toca(8)
    time.sleep(2)   # (que las rapidas no caigan en los 3 s que se miran de la anterior)
    for v in (1, 0, 1, 0): pausa(v)
    time.sleep(4)
    A.si('dos muy rapidas: sigue la misma', titulo() == cual and en_pausa() == 0, (titulo(), pos()))
    A.pide('POST', 'api/pedir/poner', id=ref[1]['ref'])
    pausa(1); time.sleep(25); p = pos()
    A.si('25 s en pausa: la misma, quieta, la otra espera', titulo() == cual and cola() == 1 and en_pausa() == 1, (titulo(), p, cola()))
    pausa(0); A.si('... y sigue', A.espera(lambda: pos() >= p + 2, 15) and titulo() == cual, (p, pos(), titulo()))
    time.sleep(3)
    vistas, mal = tirones(r, 200, 50)
    # (antes de la caida: ese camino, el de la cortada, manda play y luego seek y con el falso se cuela un trozo del principio; es el de siempre)
    A.si('en los 3 s que siguen a cada «seguir», ni hueco mudo (ms) ni brinco (s): %d miradas' % vistas, vistas >= 3 and not mal, mal)
    # Soloist se cae en plena pausa: al seguir se retoma por el camino de la cortada
    pausa(1); time.sleep(1); p = pos()
    for c in glob.glob('/proc/[0-9]*/cmdline'):
        try: l = open(c, 'rb').read().split(b'\0')
        except OSError: continue
        if any(b'soloist-falso.dll' in x for x in l) and so.encode() in l: os.kill(int(c.split('/')[2]), signal.SIGKILL)
    time.sleep(8); pausa(0)
    A.si('Soloist caido en pausa: al seguir vuelve la misma desde %g, sin tocar creditos' % p, A.espera(lambda: pos() >= p + 3, 30) and titulo() == cual and A.creditos() == cr and cola() == 1, (p, pos(), titulo(), A.creditos(), bita()[-900:]))
    time.sleep(2)
    sil = [s for s in silencios(r, 200, 50) if s[0] > 0.6]
    for d, a, b in sil: print('      silencio de %5.2f s: iba en %6.2f y sigue en %6.2f (%+.2f s)' % (d, a, b, b - a))
    A.si('en la tarjeta: cada pausa sigue donde iba (menos de 0,5 s)', len(sil) >= 4 and all(abs(b - a) <= 0.5 for _, a, b in sil), sil)
    f = open(r.dir + '/falso.txt', errors='replace').read()
    A.si('a Soloist se le pidio pause y play', 'pause' in f and '"play"' in f, f[-600:])
    pausa(1); time.sleep(1); A.pide('POST', 'api/pedir/saltar')
    A.si('saltar en pausa: la otra de Spotify suena', A.espera(lambda: titulo() != cual and pos() >= 3, 30) and en_pausa() == 0 and A.creditos() == cr, (titulo(), pos(), A.creditos()))
    A.si('nada se devolvio ni se dio por cortada', 'devuelv' not in bita().lower() and 'oportunidad' not in bita().lower(), [l for l in bita().splitlines() if 'devuelv' in l.lower()][:4])
    # TRAS UNA PAUSA CON SOLOIST CAIDO, la cancion no se queda sin su «una oportunidad»: un corte callado despues se intenta seguir
    def soloist(sen):
        for c in glob.glob('/proc/[0-9]*/cmdline'):
            try: l = open(c, 'rb').read().split(b'\0')
            except OSError: continue
            if any(b'soloist-falso.dll' in x for x in l) and so.encode() in l: os.kill(int(c.split('/')[2]), sen)
    otra = titulo(); pausa(1); time.sleep(1); soloist(signal.SIGKILL); time.sleep(6); pausa(0)
    p = pos(); A.si('Soloist caido otra vez en pausa: vuelve', A.espera(lambda: pos() >= p + 3, 30) and titulo() == otra, (p, pos(), titulo()))
    log = lambda: open(r.d + '/rocola_spotify.txt', encoding='utf-8', errors='replace').read()   # (lo de Soloist va en su propio diario)
    time.sleep(8); n0 = len(log()); soloist(signal.SIGSTOP); time.sleep(8); soloist(signal.SIGCONT); time.sleep(3)
    nuevo = log()[n0:]
    A.si('... y un corte callado despues se intenta seguir (no «ya no se intenta»)', 'se intenta seguir desde ahi' in nuevo and 'ya no se intenta' not in nuevo and titulo() == otra and A.creditos() == cr, (titulo(), nuevo[-900:]))
    r.cierra(); ap.kill()

for e in ESCENAS:
    {'mp3': escena_mp3, 'orillas': escena_orillas, 'spotify': escena_spotify, 'spotify0': lambda: escena_spotify('0'), 'casa': escena_casa, 'casa0': lambda: escena_casa('0')}[e]()
print('BIEN %d  MAL %d' % (A.bien, A.mal))
sys.exit(1 if A.mal else 0)
