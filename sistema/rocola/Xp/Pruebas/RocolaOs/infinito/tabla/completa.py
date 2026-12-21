# completa.py CARPETA: los elegidos que se quedaron sin canciones porque su nombre no casaba letra por letra (Korn, Enanitos Verdes...): se toma el
# primer resultado si se llama casi igual (sin «los», «the», «y»...; o uno contiene al otro) y tiene seguidores. Baja tambien sus muestras.
import urllib.request, urllib.parse, json, ssl, os, time, sys, unicodedata, re
ctx = ssl.create_default_context(cafile=os.environ.get('SSL_CERT_FILE') or None)
UA = {'User-Agent': 'rocola-infinito/0.1 (herramienta de catalogo)', 'Accept': 'application/json'}
D = sys.argv[1]
def n(s): return re.sub(r'\s+', ' ', re.sub(r'[^a-z0-9 ]', ' ', ''.join(c for c in unicodedata.normalize('NFD', s.lower()) if unicodedata.category(c) != 'Mn'))).strip()
def flojo(s): return ' '.join(w for w in n(s.replace('Я', 'R').replace('я', 'r')).split() if w not in ('los', 'las', 'la', 'el', 'the', 'y', 'and', 'de', 'del'))
def pide(u):
    for i in range(5):
        try: r = json.load(urllib.request.urlopen(urllib.request.Request(u, headers=UA), timeout=40, context=ctx)); time.sleep(0.2); return r
        except Exception: time.sleep(2 + 2 * i)
    return None
eleg = json.load(open(D + '/elegidos.json', encoding='utf-8')); top = json.load(open(D + '/top.json', encoding='utf-8'))
hechos = 0
for m, nom in eleg:
    if top.get(m): continue
    j = pide('https://api.deezer.com/search/artist?' + urllib.parse.urlencode({'q': nom, 'limit': 5}))
    a0 = flojo(nom); ar = []
    for a in (j or {}).get('data', []):
        b0 = flojo(a['name'])
        if a0 and b0 and (a0 == b0 or (len(a0) >= 6 and len(b0) >= 6 and (a0 in b0 or b0 in a0))) and a.get('nb_fan', 0) >= 2000: ar.append(a)
    if not ar: continue
    ar.sort(key=lambda a: -a.get('nb_fan', 0))
    t = pide('https://api.deezer.com/artist/%d/top?limit=14' % ar[0]['id'])
    r = [{'id': x['id'], 't': x['title'], 'dur': x.get('duration', 0), 'rank': x.get('rank', 0), 'p': x.get('preview', ''), 'a': x['artist']['name']} for x in (t or {}).get('data', []) if x.get('preview')]
    if not r: continue
    top[m] = r; hechos += 1; print(' ', nom, '->', ar[0]['name'], len(r), flush=True)
    vistos = set()
    for x in r:
        b = n(re.sub(r'\s*[\(\[].*?[\)\]]', '', x['t']).split(' - ')[0])
        if b in vistos or not b: continue
        vistos.add(b)
        if len(vistos) > 7: break
        f = os.path.join(D, 'mp3', '%d.mp3' % x['id'])
        if not os.path.exists(f):
            try: open(f + '.t', 'wb').write(urllib.request.urlopen(x['p'], timeout=30, context=ctx).read()); os.rename(f + '.t', f)
            except Exception: pass
json.dump(top, open(D + '/top.json.t', 'w', encoding='utf-8'), ensure_ascii=False); os.replace(D + '/top.json.t', D + '/top.json')
print('completados', hechos)
