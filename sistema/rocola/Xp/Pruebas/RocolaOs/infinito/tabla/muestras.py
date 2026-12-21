# dz.py LISTA.tsv CARPETA [columna_titulo columna_artista]: baja la muestra de 30 s de Deezer de cada cancion (MP3) y apunta bpm, ganancia y puesto
import urllib.request, urllib.parse, json, ssl, os, time, sys, unicodedata, re
ctx = ssl.create_default_context(cafile=os.environ.get('SSL_CERT_FILE') or None)
L, D = sys.argv[1], sys.argv[2]
ct = int(sys.argv[3]) if len(sys.argv) > 3 else 1; ca = int(sys.argv[4]) if len(sys.argv) > 4 else 2
os.makedirs(D, exist_ok=True)
def n(s): return re.sub(r'[^a-z0-9 ]', '', ''.join(c for c in unicodedata.normalize('NFD', s.lower()) if unicodedata.category(c) != 'Mn')).strip()
def base(t): return n(re.sub(r'\s*[\(\[].*?[\)\]]', '', re.split(r' - ', t)[0]))
def pide(u):
    for i in range(5):
        try: return json.load(urllib.request.urlopen(u, timeout=20, context=ctx))
        except Exception as e: time.sleep(1.5 + i)
    return {}
meta = {}
mf = os.path.join(D, 'meta.json')
if os.path.exists(mf): meta = json.load(open(mf, encoding='utf-8'))
k = 0
for num, l in enumerate(open(L, encoding='utf-8')):
    l = l.rstrip('\n')
    if not l or l[0] == '#': continue
    c = l.split('\t'); t, a = c[ct], c[ca]
    clave = '%04d' % num
    f = os.path.join(D, clave + '.mp3')
    if os.path.exists(f) or clave in meta: continue
    a1 = re.split(r', | & | feat', a)[0]
    j = pide('https://api.deezer.com/search?' + urllib.parse.urlencode({'q': 'artist:"%s" track:"%s"' % (a1, re.sub(r'\s*[\(\[].*?[\)\]]', '', t).split(' - ')[0]), 'limit': 8}))
    r = [x for x in j.get('data', []) if x.get('preview') and n(a1)[:6] in n(x['artist']['name'])]
    r.sort(key=lambda x: (0 if base(x['title']) == base(t) else 1, -x.get('rank', 0)))
    if not r:
        j = pide('https://api.deezer.com/search?' + urllib.parse.urlencode({'q': a1 + ' ' + t, 'limit': 8}))
        r = [x for x in j.get('data', []) if x.get('preview') and n(a1)[:6] in n(x['artist']['name'])]
        r.sort(key=lambda x: (0 if base(x['title']) == base(t) else 1, -x.get('rank', 0)))
    if not r: meta[clave] = {'t': t, 'a': a, 'no': 1}; continue
    x = r[0]
    try: open(f, 'wb').write(urllib.request.urlopen(x['preview'], timeout=30, context=ctx).read())
    except Exception as e: meta[clave] = {'t': t, 'a': a, 'no': 2}; continue
    tr = pide('https://api.deezer.com/track/%d' % x['id'])
    meta[clave] = {'t': t, 'a': a, 'dt': x['title'], 'da': x['artist']['name'], 'bpm': tr.get('bpm', 0), 'gain': tr.get('gain', 0), 'rank': x.get('rank', 0), 'dur': x.get('duration', 0), 'et': c[0]}
    k += 1
    if k % 20 == 0: json.dump(meta, open(mf, 'w', encoding='utf-8'), ensure_ascii=False)
    time.sleep(0.25)
json.dump(meta, open(mf, 'w', encoding='utf-8'), ensure_ascii=False)
print('fin: %d con muestra, %d sin' % (sum(1 for v in meta.values() if 'no' not in v), sum(1 for v in meta.values() if 'no' in v)))
