# tabla.py CARPETA MEDIDAS.txt SIEMBRA.txt CATALOGO.tsv.gz INFINITO.cs SALIDA.tsv: de lo que bajo arma.py y de lo que midio
# «rocola-xp --infinito-intensidad CARPETA/mp3/*.mp3», la tabla de parecidos (RocolaOs/Recursos/infinito_parecidos.tsv):
#   «A nombre clase ano idioma genero»: clase R regional (ranchero, norteno, grupero, banda), T tropical (cumbia, salsa...) o N ninguna de las dos;
#       ano solo si el catalogo no lo sabe, si esta mal o si es un regional «de antes»; idioma es, en u ot (otro); genero solo si el catalogo no lo
#       sabe o esta mal (las columnas vacias: vale lo del catalogo)
#   «P parecido peso» y «C titulo segundos intensidad puesto», del ultimo A
#   «S nombre clase idioma i:peso,...»: los artistas de mas, solo con sus parecidos; i es el numero (desde 0) del renglon A al que se parece
import json, os, re, sys, gzip, collections
sys.dont_write_bytecode = True
from filtro import n, clave, conocidas
D, MED, SIEMBRA, CAT, CS, OUT = sys.argv[1:7]
TOPE_A = int(os.environ.get('TOPE_A', '90'))    # nadie es «parecido» de mas de tantos artistas de la tabla
TOPE_S = int(os.environ.get('TOPE_S', '220'))   # ni de mas de tantos de los de mas
CON_EXTRAS = os.environ.get('CON_EXTRAS', '1') == '1'
def limpio(s): return re.sub(r'\s+', ' ', s.replace('\t', ' ')).strip()
med = {}
for l in open(MED, encoding='utf-8'):
    c = l.rstrip('\n').split('\t')
    if len(c) >= 3 and c[0] != '-':
        try: med[os.path.basename(c[2]).split('.')[0]] = float(c[0])
        except ValueError: pass
def carga(f): return json.load(open(os.path.join(D, f), encoding='utf-8'))
eleg = carga('elegidos.json'); par = carga('parecidos.json'); top = carga('top30.json')
dentro = {m for m, _ in eleg}; nombre = dict(eleg)
cs = open(CS, encoding='utf-8').read()
def lista(nom):
    m = re.search(nom + r' = \{(.*?)\};', cs, re.S); return {clave(x) for x in re.findall(r'"([^"]+)"', m.group(1))} if m else set()
regN, troN, modN = lista('RocolaOsInfRegionalNombres'), lista('RocolaOsInfTropicalNombres'), lista('RocolaOsInfModernos')
cat = {}; cur = None
for l in gzip.open(CAT, 'rt', encoding='utf-8'):
    c = l.rstrip('\n').split('\t')
    if c[0] == 'A':
        k = clave(c[1]); cur = None
        if k not in cat: cat[k] = cur = {'n': c[1], 'g': c[2], 'fama': int(c[3] or 0), 'pais': c[5] if len(c) > 5 else '', 'anios': []}
    elif c[0] == 'D' and cur is not None and len(cur['anios']) < 6 and c[2][:4].isdigit(): cur['anios'].append(int(c[2][:4]))
# lo corregido a mano (correcciones.tsv): nombre, clase, ano, idioma, genero (vacio: no se toca)
corr = {}
for l in open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'correcciones.tsv'), encoding='utf-8'):
    if not l.strip() or l[0] == '#': continue
    c = (l.rstrip('\n') + '\t\t\t\t\t').split('\t'); corr[clave(c[0])] = c[1:6]
# «fuera» en la columna de la clase: no entra en la tabla (musica de videojuegos, o grupos que solo se oyen en Navidad y arrastran sus parecidos)
eleg = [(m, nom) for m, nom in eleg if corr.get(clave(nom), [''])[0] != 'fuera']; dentro = {m for m, _ in eleg}; nombre = dict(eleg)
fija = {}; sec = ''
for l in open(SIEMBRA, encoding='utf-8'):
    a = l.strip()
    if a.startswith('#'): sec = 'R' if 'regional' in a else 'T' if ('cumbia' in a or 'salsa' in a) else 'N'; continue
    if a: fija.setdefault(clave(a), sec)
# LA CLASE: fijas la seccion de la siembra y las listas del programa; los demas, por sus parecidos (la mitad o mas de su peso a R: es R; igual T;
# «Regional» del catalogo y un tercio o mas a R o T: lo que mas pese)
clase = {}
for m, nom in eleg:
    k = clave(nom)
    if corr.get(k, [''])[0]: clase[m] = corr[k][0]
    elif k in fija: clase[m] = fija[k]
    elif k in regN or k in modN or any(' ' in x and k.startswith(x + ' ') for x in modN): clase[m] = 'R'
    elif k in troN: clase[m] = 'T'
fijos = set(clase)
deAntes = {m for m, nom in eleg if fija.get(clave(nom)) == 'R'}
def porPeso(lista_, k_):
    r = t = tot = 0.0
    for x, w in lista_:
        tot += w; c = clase.get(x, '')
        if c == 'R': r += w
        elif c == 'T': t += w
    if tot > 0 and r / tot >= 0.5: return 'R'
    if tot > 0 and t / tot >= 0.5: return 'T'
    if cat.get(k_, {}).get('g') == 'Regional' and tot > 0 and (r + t) / tot >= 0.34: return 'R' if r >= t else 'T'
    return 'N'
for vuelta in range(3):
    clase.update({m: porPeso([(x[0], x[2]) for x in par.get(m, [])[:14] if x[0] in dentro], clave(nom)) for m, nom in eleg if m not in fijos})
# LAS CANCIONES: las 8 primeras de las que valen (filtro.py) y ya estan medidas
canc = {}
for m, nom in eleg:
    l = []
    for x in conocidas(top.get(m, []), nom):
        i = med.get(str(x['id']))
        if i is None: continue
        l.append((limpio(x['t']), x.get('dur', 0), i))
        if len(l) == 8: break
    canc[m] = l
# EL IDIOMA: por las palabras de sus titulos; si no dicen, por el pais del catalogo
ES = set('el la los las de del que mi tu te un una por para con sin amor corazon quiero como yo ya soy eres esta este mas noche vida solo nada siempre cuando donde porque cancion adios beso mujer hombre cielo asi nunca ella'.split())
EN = set('the you my love i and of to in on it is your we don be all this that what for with night like just baby heart one time when not up down girl man'.split())
HISPANOS = set('MX ES AR CL CO PE VE UY CU PR EC GT CR PA DO BO PY SV HN NI'.split())
OTROS = set('DE FR IT JP KR RU SE NO FI DK NL PL BR PT CN TW GR TR IN IL'.split())
def idiomaTitulos(titulos):
    es = en = 0
    for t in titulos:
        b = re.sub(r'\s*[\(\[].*?[\)\]]', '', t).split(' - ')[0]
        w = n(b).split()
        e = sum(x in ES for x in w) + (1 if re.search('[ñ¿¡áéíóú]', b.lower()) else 0); g = sum(x in EN for x in w)
        es += e > g; en += g > e
    return es, en
idioma = {}
for m, nom in eleg:
    k = clave(nom); pais = cat.get(k, {}).get('pais', '')
    es, en = idiomaTitulos([x[0] for x in canc[m]])
    if es >= 3 and es >= 2 * en: idioma[m] = 'es'
    elif en >= 3 and en >= 2 * es: idioma[m] = 'en'
    elif pais in HISPANOS or clase[m] in 'RT' or fija.get(k) == 'T': idioma[m] = 'es' if en <= es else 'en'
    elif es > en: idioma[m] = 'es'
    elif pais in OTROS and en == 0: idioma[m] = 'ot'
    else: idioma[m] = 'en'
    if corr.get(k, [''] * 5)[2]: idioma[m] = corr[k][2]
# EL ANO Y EL GENERO: los del catalogo; si no los trae, los de sus parecidos; las correcciones mandan
def anioCat(k): a = sorted(cat.get(k, {}).get('anios', [])); return a[len(a) // 2] if a else 0
anio = {}; genero = {}; sinAnio = sinGen = 0
for m, nom in eleg:
    k = clave(nom); c = corr.get(k, [''] * 5)
    vecinos = [clave(nombre[x[0]]) for x in par.get(m, [])[:14] if x[0] in dentro]
    a = c[1] or ('1990' if m in deAntes else '')
    if not a and not anioCat(k):
        v = sorted(y for y in map(anioCat, vecinos) if y); a = str(v[len(v) // 2]) if v else ''; sinAnio += 1
    anio[m] = a
    g = c[3]
    if not g and cat.get(k, {}).get('g', '') in ('', 'Otros'):
        v = collections.Counter(cat[x]['g'] for x in vecinos if x in cat and cat[x]['g'] not in ('', 'Otros'))
        g = v.most_common(1)[0][0] if v else ''; sinGen += 1
    genero[m] = g
# LOS PARECIDOS: el peso de cada uno se baja por lo repetido que esta (peso x (1 - 0,5 x repetido)), y nadie pasa de TOPE_A listas: se reparte por
# turnos (el primero de cada artista, despues el segundo...), asi nadie se queda sin los suyos
def relativos(m):
    l = [x for x in par.get(m, []) if x[0] in dentro and x[0] != m]
    t0 = l[0][2] if l else 1
    return [(x[0], x[2] / t0) for x in l]
cuenta0 = collections.Counter(x for m, _ in eleg for x, _ in relativos(m)[:14]); mayor = max(cuenta0.values())
# (y lo que canta en otro idioma pesa un poco menos: a Shakira la sigue antes Juanes que Rihanna)
def rebajados(m): return sorted(((x, w * (1 - 0.5 * cuenta0[x] / mayor) * (1 if (idioma[x] == 'es') == (idioma[m] == 'es') else 0.75)) for x, w in relativos(m)), key=lambda p: -p[1])
def reparte(quienes, listas, cuantos, tope):
    cuenta = collections.Counter(); r = {m: [] for m in quienes}; pos = {m: 0 for m in quienes}
    for turno in range(cuantos):
        for m in quienes:
            l = listas[m]
            while pos[m] < len(l):
                x, w = l[pos[m]]; pos[m] += 1
                if cuenta[x] < tope: cuenta[x] += 1; r[m].append((x, w)); break
    return r, cuenta
quienes = [m for m, _ in eleg]
# (correcciones, ultima columna: los parecidos de quien los tenia mal, separados con «;»; van por delante de los suyos)
porClave = {clave(nom): m for m, nom in eleg}
def lista14(m):
    t = corr.get(clave(nombre[m]), [''] * 5)[4] or ''   # («=» delante: solo los de la lista, los suyos estaban mal)
    mano = [porClave[clave(a)] for a in t.lstrip('=').split(';') if clave(a) in porClave]
    return [(x, 1.0 - 0.03 * i) for i, x in enumerate(mano)] + [(x, w) for x, w in rebajados(m) if x not in mano and not t.startswith('=')]
P, cuenta = reparte(quienes, {m: lista14(m) for m in quienes}, 14, TOPE_A)
indice = {}; na = nc = np = 0
with open(OUT, 'w', encoding='utf-8', newline='\n') as f:
    f.write('# La tabla de parecidos del infinito (la 59): A artista clase ano idioma genero / P parecido peso(0-100) / C titulo segundos intensidad puesto / S artista clase idioma i:peso,... Como se arma: Pruebas/RocolaOs/infinito/tabla/LEEME.md\n')
    for m, nom in eleg:
        if not P[m] and not canc[m]: continue
        indice[m] = na; na += 1
    for m, nom in eleg:
        if m not in indice: continue
        f.write('\t'.join(['A', limpio(nom), clase[m], anio[m], idioma[m], genero[m]]).rstrip('\t') + '\n')
        l = sorted(P[m], key=lambda p: -p[1]); t0 = l[0][1] if l else 1
        for x, w in l: f.write('P\t%s\t%d\n' % (limpio(nombre[x]), max(1, round(100.0 * w / t0)))); np += 1
        for k, (t, d, i) in enumerate(canc[m]): f.write('C\t%s\t%d\t%.2f\t%d\n' % (t, d, i, k)); nc += 1
    ns = 0
    if CON_EXTRAS:
        ex = carga('extras.json'); ya = {clave(nom) for _, nom in eleg}
        mas = [(k, v) for k, v in ex.items() if v[0] and v[0] not in dentro and k not in ya and k not in modN and k in cat]
        mas.sort(key=lambda kv: -cat[kv[0]]['fama'])
        listas = {}
        for k, (mb, nom) in mas:
            l = [x for x in par.get(mb, []) if x[0] in indice]
            t0 = l[0][2] if l else 1
            listas[k] = sorted(((x[0], x[2] / t0 * (1 - 0.5 * cuenta0[x[0]] / mayor)) for x in l), key=lambda p: -p[1])
        S, _ = reparte([k for k, _ in mas], listas, 8, TOPE_S)
        for k, (mb, nom) in mas:
            l = sorted(S[k], key=lambda p: -p[1])
            if len(l) < 2: continue
            c = corr.get(k, [''] * 5); pais = cat[k]['pais']
            tot = sum(w for _, w in l)
            r = sum(w for x, w in l if clase[x] == 'R') / tot; t = sum(w for x, w in l if clase[x] == 'T') / tot; e = sum(w for x, w in l if idioma[x] == 'es') / tot
            cl = c[0] or ('R' if r >= 0.5 or k in regN else 'T' if t >= 0.5 or k in troN else '')   # (sin decir nada: vale lo del catalogo y las palabras)
            idi = c[2] or ('es' if e >= 0.7 and pais not in HISPANOS else 'en' if e == 0 and pais in HISPANOS else '')
            t0 = l[0][1]
            f.write('S\t%s\t%s\t%s\t%s\n' % (limpio(cat[k]['n']), cl, idi, ','.join('%d:%d' % (indice[x], max(1, round(100.0 * w / t0))) for x, w in l))); ns += 1
print('artistas %d (regional %d, tropical %d, sin ano %d, sin genero %d), parecidos %d, canciones %d, de mas %d' % (na, sum(clase[m] == 'R' for m in indice), sum(clase[m] == 'T' for m in indice), sinAnio, sinGen, np, nc, ns))
print('el mas repetido:', '; '.join('%s %d' % (nombre[x], c) for x, c in cuenta.most_common(5)))
print('idioma:', collections.Counter(idioma[m] for m in indice))
