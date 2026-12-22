# arma.py GUSTOS.tsv SIEMBRA.txt CATALOGO.tsv.gz INFINITO.cs CARPETA: los artistas parecidos (ListenBrainz, datos abiertos) y las canciones mas
# conocidas de cada uno (con su muestra de 30 s para medirla). Se puede cortar y volver a lanzar: sigue donde iba.
#   paso 1: el MBID de cada artista de la siembra y de los gustos (MusicBrainz, varios nombres por consulta, con paciencia)
#   paso 2: sus parecidos (ListenBrainz, similar-artists); se eligen hasta TOPE artistas y se piden los parecidos de los elegidos
#   paso 3: las canciones mas conocidas de cada elegido (Deezer; el filtro de cuales valen, en filtro.py) y su muestra
#   paso 4: EXTRAS artistas mas, solo con sus parecidos (ListenBrainz; su identificador, por uno de sus discos del catalogo), sin muestras
import urllib.request, urllib.parse, json, ssl, os, time, sys, re, gzip, threading, queue
from filtro import n, clave, conocidas as filtra
ctx = ssl.create_default_context(cafile=os.environ.get('SSL_CERT_FILE') or None)
UA = {'User-Agent': 'rocola-infinito/0.1 (herramienta de catalogo)', 'Accept': 'application/json'}
G, SIEMBRA, CAT, CS, D = sys.argv[1:6]
TOPE = int(os.environ.get('TOPE', '1500'))
os.makedirs(D + '/mp3', exist_ok=True)
ALG = 'session_based_days_7500_session_300_contribution_5_threshold_10_limit_100_filter_True_skip_30'
def pide(u, pausa=0.0, intentos=6):
    for i in range(intentos):
        try:
            r = json.load(urllib.request.urlopen(urllib.request.Request(u, headers=UA), timeout=40, context=ctx))
            if pausa: time.sleep(pausa)
            return r
        except Exception as e: time.sleep(2 + 2 * i)
    return None
def carga(f, d): return json.load(open(os.path.join(D, f), encoding='utf-8')) if os.path.exists(os.path.join(D, f)) else d
def guarda(f, o):
    json.dump(o, open(os.path.join(D, f + '.t'), 'w', encoding='utf-8'), ensure_ascii=False); os.replace(os.path.join(D, f + '.t'), os.path.join(D, f))
def en_hilos(cosas, hace, hilos):
    q = queue.Queue(); [q.put(x) for x in cosas]
    def uno():
        while True:
            try: x = q.get_nowait()
            except queue.Empty: return
            try: hace(x)
            except Exception as e: print('  fallo', str(e)[:80], flush=True)
    hs = [threading.Thread(target=uno) for _ in range(hilos)]; [h.start() for h in hs]; [h.join() for h in hs]
# el catalogo (genero y fama por clave) y lo que el infinito nunca pone (la lista de modernos del programa)
cat = {}; pais = {}; disco = {}; k_ = None
for l in gzip.open(CAT, 'rt', encoding='utf-8'):
    if l.startswith('D\t') and k_ not in disco:
        c = l.rstrip('\n').split('\t')
        if len(c) > 4 and len(c[4]) == 36: disco[k_] = c[4]
    if l.startswith('A\t'):
        c = l.rstrip('\n').split('\t'); k_ = clave(c[1]); cat.setdefault(clave(c[1]), (c[1], c[2], int(c[3] or 0))); pais.setdefault(clave(c[1]), c[5] if len(c) > 5 else '')
cs = open(CS, encoding='utf-8').read()
m = re.search(r'RocolaOsInfModernos = \{(.*?)\};', cs, re.S)
modernos = {clave(x) for x in re.findall(r'"([^"]+)"', m.group(1))}
print('modernos', len(modernos), flush=True)
semillas = {}   # clave -> nombre
for l in open(G, encoding='utf-8'):
    if not l.strip() or l[0] == '#': continue
    c = l.rstrip('\n').split('\t'); a = re.split(r', ', c[1])[0]
    if ' & ' in a and clave(a) not in cat: a = a.split(' & ')[0]
    semillas.setdefault(clave(a), a)
for l in open(SIEMBRA, encoding='utf-8'):
    a = l.strip()
    if a and a[0] != '#': semillas.setdefault(clave(a), a)
print('semillas', len(semillas), flush=True)
# paso 1: de 10 en 10 nombres por consulta; de cada nombre, el primero (el de mas puntos) que se llama igual
mb = carga('mbid.json', {})
faltan = [k for k in semillas if not mb.get(k)]
for i in range(0, len(faltan), 10):
    tanda = faltan[i:i + 10]
    q = ' OR '.join('artist:"%s"' % semillas[k].replace('"', ' ') for k in tanda)
    j = pide('https://musicbrainz.org/ws/2/artist/?' + urllib.parse.urlencode({'query': q, 'fmt': 'json', 'limit': 100}), 1.2, 10)
    for k in tanda:
        ok = [a for a in (j or {}).get('artists', []) if clave(a['name']) == k or any(clave(al.get('name', '')) == k for al in a.get('aliases', []) or []) and a.get('score', 0) >= 80]
        mb[k] = {'id': ok[0]['id'], 'n': ok[0]['name']} if ok else {}
    guarda('mbid.json', mb); print(' mbid', i + len(tanda), 'de', len(faltan), 'con', sum(1 for k in tanda if mb[k]), flush=True)
print('con mbid', sum(1 for k in semillas if mb.get(k)), 'de', len(semillas), '; sin:', ', '.join(semillas[k] for k in semillas if not mb.get(k))[:1500], flush=True)
# paso 2
par = carga('parecidos.json', {})   # mbid -> [[mbid, nombre, puntos]...]
cand = threading.Lock()
def parecidos(m):
    if m in par: return
    s = pide('https://labs.api.listenbrainz.org/similar-artists/json?' + urllib.parse.urlencode({'artist_mbids': m, 'algorithm': ALG}), 0.2)
    l = [[x['artist_mbid'], x['name'], x.get('score', 0)] for x in (s or [])[:40]] if isinstance(s, list) else None
    if l is None: return
    with cand:
        par[m] = l
        if len(par) % 50 == 0: guarda('parecidos.json', par); print(' parecidos', len(par), flush=True)
propios = [mb[k]['id'] for k in semillas if mb.get(k)]
nombre = {mb[k]['id']: mb[k]['n'] for k in semillas if mb.get(k)}
en_hilos(propios, parecidos, 3); guarda('parecidos.json', par)
def vale(m):
    k = clave(nombre[m]); c = cat.get(k)
    return k not in modernos and not (c and c[1] in ('Infantil', 'Hablado', 'Karaoke'))
suma = {}
for m in propios:
    l = par.get(m, []); t0 = l[0][2] if l else 1
    for x in l[:25]: nombre.setdefault(x[0], x[1]); suma[x[0]] = suma.get(x[0], 0) + x[2] / t0
elegidos = list(dict.fromkeys(propios)); dentro = set(elegidos)
# primero, por turnos, los 6 mas parecidos de cada semilla (para que ningun genero se quede sin los suyos); despues, los que mas salen
for puesto in range(6):
    for m in propios:
        l = par.get(m, [])
        if puesto < len(l) and l[puesto][0] not in dentro and vale(l[puesto][0]) and len(elegidos) < TOPE: elegidos.append(l[puesto][0]); dentro.add(l[puesto][0])
for m in sorted(suma, key=lambda m: -suma[m]):
    if len(elegidos) >= TOPE: break
    if m not in dentro and vale(m): elegidos.append(m); dentro.add(m)
print('elegidos', len(elegidos), 'de', len(suma) + len(propios), flush=True)
guarda('elegidos.json', [[m, nombre[m]] for m in elegidos])
en_hilos([m for m in elegidos if m not in par], parecidos, 3); guarda('parecidos.json', par)
# paso 3: las conocidas de cada uno (Deezer: el artista por su nombre y sus 30 mas escuchadas, con su disco) y
# paso 4: los artistas de mas, SOLO con sus parecidos: los EXTRAS mas famosos del catalogo que no estan (ListenBrainz). Los dos a la vez.
top = carga('top30.json', {})
freno = threading.Lock(); ultima = [0.0]
def deezer(u):
    with freno:   # el tope de Deezer es de 50 preguntas cada 5 s
        time.sleep(max(0, ultima[0] + 0.12 - time.time())); ultima[0] = time.time()
    j = pide(u, 0, 4)
    if j is None or 'error' in j: time.sleep(3); return None
    return j
def flojo(s): return ' '.join(w for w in n(s.replace('\u042f', 'R').replace('\u044f', 'r')).split() if w not in ('los', 'las', 'la', 'el', 'the', 'y', 'and', 'de', 'del'))
ALIAS = {'M\u0153nia': 'Moenia', 'PXNDX': 'Panda', 'Maldita Vecindad y Los Hijos del Quinto Patio': 'Maldita Vecindad'}
def conocidas(m):
    if m in top: return
    nom = ALIAS.get(nombre[m], nombre[m])   # (como lo llama Deezer)
    j = deezer('https://api.deezer.com/search/artist?' + urllib.parse.urlencode({'q': nom, 'limit': 5}))
    if j is None: return
    a0 = flojo(nom); ar = []
    for a in j.get('data', []):   # el mismo nombre, o casi (sin «los», «the»..., o uno contiene al otro) y con seguidores
        b0 = flojo(a['name'])
        if clave(a['name']) == clave(nom) or (a0 and b0 and (a0 == b0 or (len(a0) >= 6 and len(b0) >= 6 and (a0 in b0 or b0 in a0))) and a.get('nb_fan', 0) >= 2000): ar.append(a)
    ar.sort(key=lambda a: -a.get('nb_fan', 0))
    r = []
    for a in ar[:3]:   # (hay perfiles vacios con el mismo nombre: se prueba el siguiente)
        t = deezer('https://api.deezer.com/artist/%d/top?limit=30' % a['id'])
        if t is None: return
        r = [{'id': x['id'], 't': x['title'], 'dur': x.get('duration', 0), 'p': x.get('preview', ''), 'a': x['artist']['name'], 'al': x.get('album', {}).get('title', '')}
             for x in t.get('data', []) if x.get('preview')]
        if len(r) >= 5: break
    with cand:
        top[m] = r
        if len(top) % 100 == 0: guarda('top30.json', top); print(' top', len(top), flush=True)
def paso3():
    for vuelta in range(2): en_hilos([m for m in elegidos if m not in top], conocidas, 8)
    with cand: guarda('top30.json', top)
    print('fin top', len(top), flush=True)
EXTRAS = int(os.environ.get('EXTRAS', '3500'))
HISPANOS = set('MX ES AR CL CO PE VE UY CU PR EC GT CR PA DO BO PY SV HN NI'.split())
def paso4():
    ya = {clave(nombre[m]) for m in elegidos} | modernos
    mas = [(k, v) for k, v in cat.items() if k not in ya and v[1] not in ('Infantil', 'Hablado', 'Karaoke', 'Soundtrack', 'Clasica') and len(k) > 1]
    mas.sort(key=lambda kv: -kv[1][2] * (1.2 if pais.get(kv[0]) in HISPANOS else 1.0))
    mas = mas[:EXTRAS]
    # el identificador de cada uno sale de uno de sus discos del catalogo (ListenBrainz contesta 40 discos de una vez: exacto y sin MusicBrainz)
    ex = carga('extras.json', {})   # clave -> [mbid, nombre]
    faltan = [(k, v[0]) for k, v in mas if not ex.get(k, [''])[0] and k in disco]
    for i in range(0, len(faltan), 40):
        tanda = faltan[i:i + 40]
        j = pide('https://api.listenbrainz.org/1/metadata/release_group/?release_group_mbids=' + ','.join(disco[k] for k, v in tanda) + '&inc=artist', 0.4)
        for k, nom in tanda:
            ars = ((j or {}).get(disco[k]) or {}).get('artist', {}).get('artists', [])
            ok = [a for a in ars if clave(a['name']) == k] or ars[:1]
            if ok: ex[k] = [ok[0]['artist_mbid'], nom]
    guarda('extras.json', ex)
    print('extras con identificador', sum(1 for k, v in mas if ex.get(k, [''])[0]), 'de', len(mas), flush=True)
    for k, v in mas:
        if ex.get(k, [''])[0] and ex[k][0] not in par: cola_par.put(ex[k][0])
cola_par = queue.Queue(); fin4 = threading.Event(); empieza = time.time(); LIMITE = int(os.environ.get('LIMITE', '1500'))
def obrero():
    while True:
        try: m = cola_par.get(timeout=1)
        except queue.Empty:
            if fin4.is_set(): return
            continue
        if time.time() - empieza > LIMITE: continue   # (tope de tiempo: se sigue con lo que haya)
        try: parecidos(m)
        except Exception as e: print('  fallo', str(e)[:80], flush=True)
h3 = threading.Thread(target=paso3); h3.start()
obreros = [threading.Thread(target=obrero) for _ in range(int(os.environ.get('HILOS', '6')))]; [h.start() for h in obreros]
if EXTRAS: paso4()
fin4.set(); [h.join() for h in obreros]; h3.join()
with cand: guarda('parecidos.json', par)
print('parecidos en total', len(par), flush=True)
# las muestras de las que van a entrar (8 por artista y 1 de reserva), en 6 hilos (las ya medidas, en medidas.txt, no se vuelven a bajar)
medidas = set()
if os.path.exists(os.path.join(D, 'medidas.txt')):
    for l in open(os.path.join(D, 'medidas.txt'), encoding='utf-8'):
        c = l.rstrip('\n').split('\t')
        if len(c) >= 3: medidas.add(os.path.basename(c[2]).split('.')[0])
bajar = []
for m in elegidos:
    for x in filtra(top.get(m, []), nombre[m])[:9]:
        f = os.path.join(D, 'mp3', '%d.mp3' % x['id'])
        if not os.path.exists(f) and str(x['id']) not in medidas: bajar.append((x['id'], x['p'], f))
print('muestras por bajar', len(bajar), flush=True)
def baja(c):
    num, u, f = c
    for i in range(3):
        try:
            d = urllib.request.urlopen(u, timeout=30, context=ctx).read()
            open(f + '.t', 'wb').write(d); os.rename(f + '.t', f); return
        except Exception:   # la direccion de la muestra caduca a los minutos: se pide una nueva
            j = deezer('https://api.deezer.com/track/%d' % num); u = (j or {}).get('preview') or u
en_hilos(bajar, baja, 6)
print('fin: muestras', len(os.listdir(D + '/mp3')), flush=True)
