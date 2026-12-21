# tabla.py CARPETA MEDIDAS.txt SIEMBRA.txt CATALOGO.tsv.gz INFINITO.cs SALIDA.tsv: de lo que bajo arma.py y de lo que midio
# «rocola-xp --infinito-intensidad CARPETA/mp3/*.mp3», la tabla de parecidos (RocolaOs/Recursos/infinito_parecidos.tsv):
#   «A nombre clase [ano]» (clase: R regional -ranchero, norteno, grupero, banda-, T tropical -cumbia, salsa...- o N ninguna de las dos; el ano solo
#   en los regionales «de antes» de la siembra, por si el catalogo no lo sabe), «P parecido peso» y
#   «C titulo segundos intensidad puesto»
import json, os, re, sys, unicodedata, gzip
D, MED, SIEMBRA, CAT, CS, OUT = sys.argv[1:7]
def n(s): return re.sub(r'\s+', ' ', re.sub(r'[^a-z0-9 ]', ' ', ''.join(c for c in unicodedata.normalize('NFD', s.lower()) if unicodedata.category(c) != 'Mn'))).strip()
def clave(a):
    k = n(re.split(r', | feat', a)[0]); return k[4:] if k.startswith('the ') and len(k) > 4 else k
def limpio(s): return re.sub(r'\s+', ' ', s.replace('\t', ' ')).strip()
med = {}
for l in open(MED, encoding='utf-8'):
    c = l.rstrip('\n').split('\t')
    if len(c) >= 3 and c[0] != '-':
        try: med[os.path.basename(c[2]).split('.')[0]] = float(c[0])
        except ValueError: pass
eleg = json.load(open(os.path.join(D, 'elegidos.json'), encoding='utf-8'))
par = json.load(open(os.path.join(D, 'parecidos.json'), encoding='utf-8'))
top = json.load(open(os.path.join(D, 'top.json'), encoding='utf-8'))
dentro = {m for m, _ in eleg}
# LA CLASE de cada artista. Fijas: la seccion de la siembra (regional de antes = R; cumbia y salsa = T; las demas = N) y las listas del programa.
# Los demas, por sus parecidos: si la mitad o mas de su peso va a artistas R, es R (igual con T); si el catalogo lo llama «Regional» y un tercio o mas
# va a R o T, lo que mas pese; si no, N. Asi un grupo de corridos que el catalogo no conoce no pasa por «pop», y La Lupita o Lucero (que el catalogo
# llama «Regional», una etiqueta muy ancha) no se quedan fuera de una sesion de rock o de pop.
cs = open(CS, encoding='utf-8').read()
def lista(nombre):
    m = re.search(nombre + r' = \{(.*?)\};', cs, re.S); return {clave(x) for x in re.findall(r'"([^"]+)"', m.group(1))} if m else set()
regN, troN, modN = lista('RocolaOsInfRegionalNombres'), lista('RocolaOsInfTropicalNombres'), lista('RocolaOsInfModernos')
cat = {}
for l in gzip.open(CAT, 'rt', encoding='utf-8'):
    if l.startswith('A\t'):
        c = l.rstrip('\n').split('\t'); cat.setdefault(clave(c[1]), c[2])
fija = {}; sec = ''
for l in open(SIEMBRA, encoding='utf-8'):
    a = l.strip()
    if a.startswith('#'): sec = 'R' if 'regional' in a else 'T' if ('cumbia' in a or 'salsa' in a) else 'N'; continue
    if a: fija.setdefault(clave(a), sec)
clase = {}
for m, nom in eleg:
    k = clave(nom)
    if k in fija: clase[m] = fija[k]
    elif k in regN or k in modN or any(' ' in x and k.startswith(x + ' ') for x in modN): clase[m] = 'R'
    elif k in troN: clase[m] = 'T'
fijos = set(clase)
deAntes = {m for m, nom in eleg if fija.get(clave(nom)) == 'R'}
for vuelta in range(3):
    nueva = {}
    for m, nom in eleg:
        if m in fijos: continue
        r = t = tot = 0.0
        for x in par.get(m, [])[:14]:
            if x[0] not in dentro: continue
            tot += x[2]; c = clase.get(x[0], '')
            if c == 'R': r += x[2]
            elif c == 'T': t += x[2]
        g = cat.get(clave(nom))
        if tot > 0 and r / tot >= 0.5: nueva[m] = 'R'
        elif tot > 0 and t / tot >= 0.5: nueva[m] = 'T'
        elif g == 'Regional' and tot > 0 and (r + t) / tot >= 0.34: nueva[m] = 'R' if r >= t else 'T'
        else: nueva[m] = 'N'
    clase.update(nueva)
na = nc = np = nr = nt = 0
with open(OUT, 'w', encoding='utf-8') as f:
    f.write('# La tabla de parecidos del infinito (la 59): A artista clase(R regional, T tropical) / P parecido peso(0-100) / C titulo segundos intensidad puesto. Como se arma: Pruebas/RocolaOs/infinito/tabla/LEEME.md\n')
    for m, nom in eleg:
        l = [x for x in par.get(m, []) if x[0] in dentro and x[0] != m][:14]
        canc = []; vistos = set()
        for x in top.get(m, []):
            b = n(re.sub(r'\s*[\(\[].*?[\)\]]', '', x['t']).split(' - ')[0])
            if not b or b in vistos: continue
            vistos.add(b)
            if len(vistos) > 9: break
            i = med.get(str(x['id']))
            if i is None or x.get('dur', 0) < 90 or x.get('dur', 0) > 480: continue
            canc.append((limpio(x['t']), x.get('dur', 0), i))
        if not l and not canc: continue
        c = clase.get(m, 'N')
        f.write('A\t%s\t%s%s\n' % (limpio(nom), c, '\t1990' if m in deAntes else '')); na += 1; nr += c == 'R'; nt += c == 'T'
        t0 = l[0][2] if l else 1
        for x in l: f.write('P\t%s\t%d\n' % (limpio(x[1]), max(1, round(100.0 * x[2] / t0)))); np += 1
        for k, (t, d, i) in enumerate(canc[:8]): f.write('C\t%s\t%d\t%.2f\t%d\n' % (t, d, i, k)); nc += 1
print('artistas %d (regional %d, tropical %d), parecidos %d, canciones %d' % (na, nr, nt, np, nc))
