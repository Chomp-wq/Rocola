# arma.py GUSTOS.tsv SIEMBRA.txt CATALOGO.tsv.gz INFINITO.cs CARPETA: los artistas parecidos (ListenBrainz, datos abiertos) y las canciones mas
# conocidas de cada uno (con su muestra de 30 s para medirla). Se puede cortar y volver a lanzar: sigue donde iba.
#   paso 1: el MBID de cada artista de la siembra y de los gustos (MusicBrainz, varios nombres por consulta, con paciencia)
#   paso 2: sus parecidos (ListenBrainz, similar-artists); se eligen hasta TOPE artistas y se piden los parecidos de los elegidos
#   paso 3: las canciones mas conocidas de cada elegido y su muestra (Deezer)
import urllib.request, urllib.parse, json, ssl, os, time, sys, unicodedata, re, gzip, threading, queue
ctx = ssl.create_default_context(cafile=os.environ.get('SSL_CERT_FILE') or None)
UA = {'User-Agent': 'rocola-infinito/0.1 (herramienta de catalogo)', 'Accept': 'application/json'}
G, SIEMBRA, CAT, CS, D = sys.argv[1:6]
TOPE = int(os.environ.get('TOPE', '1500')); POR_ARTISTA = 7
os.makedirs(D + '/mp3', exist_ok=True)
ALG = 'session_based_days_7500_session_300_contribution_5_threshold_10_limit_100_filter_True_skip_30'
def n(s): return re.sub(r'\s+', ' ', re.sub(r'[^a-z0-9 ]', ' ', ''.join(c for c in unicodedata.normalize('NFD', s.lower()) if unicodedata.category(c) != 'Mn'))).strip()
def clave(a):
    k = n(re.split(r', | feat', a)[0]); return k[4:] if k.startswith('the ') and len(k) > 4 else k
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
cat = {}
for l in gzip.open(CAT, 'rt', encoding='utf-8'):
    if l.startswith('A\t'):
        c = l.rstrip('\n').split('\t'); cat.setdefault(clave(c[1]), (c[1], c[2], int(c[3] or 0)))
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
# paso 3: las conocidas de cada uno (Deezer: el artista por su nombre y su top) y sus muestras
top = carga('top.json', {})
def conocidas(m):
    if m in top: return
    nom = nombre[m]
    j = pide('https://api.deezer.com/search/artist?' + urllib.parse.urlencode({'q': nom, 'limit': 5}), 0.15)
    if j is None or 'error' in j: time.sleep(3); return
    ar = [a for a in j.get('data', []) if clave(a['name']) == clave(nom)]
    r = []
    if ar:
        ar.sort(key=lambda a: -a.get('nb_fan', 0))
        t = pide('https://api.deezer.com/artist/%d/top?limit=14' % ar[0]['id'], 0.15)
        if t is None or 'error' in t: time.sleep(3); return
        r = [{'id': x['id'], 't': x['title'], 'dur': x.get('duration', 0), 'rank': x.get('rank', 0), 'p': x.get('preview', ''), 'a': x['artist']['name']} for x in t.get('data', []) if x.get('preview')]
    with cand:
        top[m] = r
        if len(top) % 50 == 0: guarda('top.json', top); print(' top', len(top), flush=True)
for vuelta in range(3): en_hilos([m for m in elegidos if m not in top], conocidas, 3)
guarda('top.json', top)
# las muestras, en 6 hilos (las ya medidas, en medidas.txt, no se vuelven a bajar)
medidas = set()
if os.path.exists(os.path.join(D, 'medidas.txt')):
    for l in open(os.path.join(D, 'medidas.txt'), encoding='utf-8'):
        c = l.rstrip('\n').split('\t')
        if len(c) >= 3: medidas.add(c[2].split('.')[0])
bajar = []
for m in elegidos:
    vistos = set()
    for x in top.get(m, []):
        b = n(re.sub(r'\s*[\(\[].*?[\)\]]', '', x['t']).split(' - ')[0])
        if b in vistos or not b: continue
        vistos.add(b)
        if len(vistos) > POR_ARTISTA: break
        f = os.path.join(D, 'mp3', '%d.mp3' % x['id'])
        if not os.path.exists(f) and str(x['id']) not in medidas: bajar.append((x['p'], f))
print('muestras por bajar', len(bajar), flush=True)
def baja(c):
    u, f = c
    for i in range(3):
        try: open(f + '.t', 'wb').write(urllib.request.urlopen(u, timeout=30, context=ctx).read()); os.rename(f + '.t', f); return
        except Exception: time.sleep(1 + i)
en_hilos(bajar, baja, 6)
print('fin: muestras', len(os.listdir(D + '/mp3')), flush=True)
