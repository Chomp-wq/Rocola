# cruza.py METODOS.tsv MAPA-METODOS.txt: cruza lo que la herramienta da por muerto (metodos.tsv de su salida) con los metodos que de verdad
# lleva el binario NativeAOT (LEEME.md dice como sacar la lista del mapa de ILC). Un «CONFLICTO» es algo muerto aqui y presente alli: mirarlo.
import re, sys, collections, html
mapa = [html.unescape(l.strip()) for l in open(sys.argv[2], encoding='utf-8')]
# base: sin instanciacion generica del metodo ni indice de sobrecarga
def base(n):
    n = re.sub(r'<[^<>]*(<[^<>]*>[^<>]*)*>$', '', n)          # Metodo<...> al final
    n = re.sub(r'_\d+$', '', n)
    return n
enmapa = collections.Counter(base(n) for n in mapa)
# los tipos genericos: Tipo_1<Char>__M -> Tipo_1__M
enmapa2 = collections.Counter(re.sub(r'<[^_]*?(?:<.*?>)?[^<>]*>(?=_)', '', base(n)) for n in mapa)
grupos = collections.defaultdict(lambda: {'vivo': [], 'muerto': []})
for l in open(sys.argv[1], encoding='utf-8'):
    c = l.rstrip('\n').split('\t')
    grupos[c[0]][c[1]].append(c)
conf = []; amb = 0; ok = 0
for nom, g in grupos.items():
    if not g['muerto']: continue
    n = enmapa.get(nom, 0) + (enmapa2.get(nom, 0) if nom not in enmapa else 0)
    if n == 0: ok += len(g['muerto']); continue
    if not g['vivo']: conf.append((nom, n, g['muerto']))
    elif n > len(g['vivo']): conf.append((nom, n, g['muerto'] + [['(hay %d vivos con ese nombre)' % len(g['vivo'])]]))
    else: amb += len(g['muerto'])
print('metodos muertos segun la herramienta y AUSENTES del binario:', ok, '| con sobrecargas vivas (no se distingue):', amb, '| CONFLICTOS (muerto aqui, presente en el binario):', len(conf))
for nom, n, ms in conf:
    print(' ', nom, 'x', n)
    for m in ms: print('     ', ' | '.join(m[2:6]) if len(m) > 5 else m[0])
