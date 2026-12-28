#!/usr/bin/env python3
# Arma RocolaOs/Recursos/autores.tsv con lo que bajo baja.py, mas a_mano.txt. Uso: arma.py CARPETA_CACHE [salida]
import collections, glob, json, os, re, sys, unicodedata
AQUI = os.path.dirname(os.path.abspath(__file__))
SALIDA = sys.argv[2] if len(sys.argv) > 2 else os.path.join(AQUI, '../../../RocolaOs/Recursos/autores.tsv')

def normaliza(t):   # como MotorBusqueda.Normaliza
    d = unicodedata.normalize('NFD', t.lower())
    r, esp = [], False
    for c in d:
        if unicodedata.category(c) == 'Mn' or c in "'\u2019\u2018\u02bc": continue
        if c.isalnum():
            if esp and r: r.append(' ')
            r.append(c); esp = False
        else: esp = True
    return ''.join(r)

def sin_articulo(k):
    for a in ('el ', 'la ', 'the '):
        if k.startswith(a) and len(k) > len(a): return k[len(a):]
    return k

BASURA = re.compile(r'\b(medley|popurri|potpourri|sonata|concerto|concierto para|symphony|sinfonia|prelude|preludio|overture|obertura|suite|op \d+|no \d+ in|interlude|soundtrack|untitled|jingle|acto? [ivx]+)\b')

def claves(titulo):
    titulo = titulo.strip()
    if ' / ' in titulo or ':' in titulo and re.search(r'\b(act|no\.|op\.|[IVX]+\.)', titulo): return []
    formas = [titulo]
    m = re.findall(r'[(\[]([^)\]]*)[)\]]', titulo)
    if m:
        formas.append(re.sub(r'\s*[(\[][^)\]]*[)\]]\s*', ' ', titulo))
        # la variante del parentesis, si es otro titulo y no una nota («Por que negar (Porque negar)»)
        formas += [x for x in m if len(x.split()) >= 2 and not re.search(r'(?i)version|versión|remix|live|vivo|from |instrumental|reprise|part|parte|feat|demo|acoustic|edit|spanish|english|español|inglés', x)]
    r = []
    for f in formas:
        k = sin_articulo(normaliza(f))
        if 2 <= len(k) <= 70 and all(ord(c) < 128 for c in k) and not BASURA.search(k) and not k.isdigit(): r.append(k)
    return r

def lista():
    for l in open(os.path.join(AQUI, 'autores.txt'), encoding='utf-8'):
        if l.strip() and not l.startswith('#'): yield (l.rstrip('\n').split('|') + ['', '', ''])[:4]

def main(cache):
    mbid = json.load(open(os.path.join(cache, 'mbid.json')))
    autores = [(n, o, m or mbid.get(n)) for n, p, o, m in lista()]
    autores = [a for a in autores if a[2]]
    de_mbid = {a[2]: i for i, a in enumerate(autores)}
    obras = {}
    for f in glob.glob(os.path.join(cache, 'w-*.json')):
        for w in json.load(open(f, encoding='utf-8'))['works']:
            obras[w['id']] = w
    porTitulo = collections.defaultdict(list)
    for w in obras.values():
        if w.get('type') not in (None, 'Song'): continue
        quienes = frozenset(de_mbid[x['artist']['id']] for x in w.get('relations', []) if x.get('type') in ('composer', 'lyricist', 'writer') and x.get('artist', {}).get('id') in de_mbid)
        if not quienes: continue
        ks = set(claves(w['title']))
        for al in w.get('aliases', []):
            if al.get('locale') in (None, 'es', 'en'): ks.update(claves(al['name']))
        for k in ks: porTitulo[k].append(quienes)
    tabla, comunes = {}, []
    for k, grupos in porTitulo.items():
        sueltos = []
        for g in grupos:   # obras que comparten autor cuentan como una
            junto = set(g)
            for s in [s for s in sueltos if s & junto]:
                junto |= s; sueltos.remove(s)
            sueltos.append(junto)
        if len(sueltos) >= 3: comunes.append(k); continue
        tabla[k] = set().union(*sueltos)
    # lo puesto a mano manda (huecos de MusicBrainz y titulos muy comunes que no deben perderse)
    nombres = {normaliza(a[0]): i for i, a in enumerate(autores)}
    amano = collections.defaultdict(set)
    for l in open(os.path.join(AQUI, 'a_mano.txt'), encoding='utf-8'):
        if l.strip() and not l.startswith('#'):
            quien, titulos = l.rstrip('\n').split(':', 1)
            for q in quien.split('+'):
                for t in titulos.split(';'):
                    for k in claves(t): amano[k].add(nombres[normaliza(q)])
    for k, g in amano.items():
        tabla[k] = g if k in comunes else tabla.get(k, set()) | g
    usados = sorted(set().union(*tabla.values()))
    nuevo = {v: i for i, v in enumerate(usados)}
    with open(SALIDA, 'w', encoding='utf-8', newline='\n') as f:
        f.write('# Quien escribio cada cancion. Datos basicos de MusicBrainz (CC0). Lo arma Pruebas/RocolaOs/autores65/arma.py: no editar.\n')
        for i in usados:
            n, o, _ = autores[i]
            f.write('@' + '\t'.join([n] + [x for x in o.split(';') if x]) + '\n')
        for k in sorted(tabla):
            f.write('%s\t%s\n' % (k, ','.join(str(nuevo[a]) for a in sorted(tabla[k]))))
    cuenta = collections.Counter(a for g in tabla.values() for a in g)
    print('autores', len(usados), 'titulos', len(tabla), 'comunes fuera', len(comunes), 'bytes', os.path.getsize(SALIDA))
    print('sin obras:', [autores[i][0] for i in range(len(autores)) if i not in nuevo])
    print('por autor:', ', '.join('%s %d' % (autores[i][0], cuenta[i]) for i in usados))

if __name__ == '__main__':
    main(sys.argv[1])
