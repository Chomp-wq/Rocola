#!/usr/bin/env python3
# Baja de MusicBrainz (datos basicos CC0) las obras de cada autor de autores.txt. Uso: baja.py CARPETA_CACHE
# 1 peticion por segundo; lo bajado no se vuelve a pedir. Luego: arma.py CARPETA_CACHE
import json, os, ssl, sys, time, unicodedata, urllib.parse, urllib.request
AQUI = os.path.dirname(os.path.abspath(__file__))
CA = '/root/.ccr/ca-bundle.crt'
ctx = ssl.create_default_context(cafile=CA if os.path.exists(CA) else None)
ultima = [0.0]

def pide(url, archivo):
    if os.path.exists(archivo):
        with open(archivo, encoding='utf-8') as f: return json.load(f)
    for intento in range(60):
        time.sleep(max(0, ultima[0] + 1.1 - time.time()))
        ultima[0] = time.time()
        try:
            r = urllib.request.urlopen(urllib.request.Request(url, headers={'User-Agent': 'tabla-de-autores/1.0 (generic client)'}), context=ctx, timeout=40)
            d = json.load(r)
            with open(archivo + '.tmp', 'w', encoding='utf-8') as f: json.dump(d, f, ensure_ascii=False)
            os.replace(archivo + '.tmp', archivo)
            return d
        except Exception as e:
            if intento % 10 == 9: print('reintento', intento, str(e)[:80], flush=True)
            time.sleep(min(1.0 + 0.2 * intento, 4))
    return None

def llano(s):
    return ''.join(c for c in unicodedata.normalize('NFD', s.lower()) if not unicodedata.combining(c))

def lista():
    for l in open(os.path.join(AQUI, 'autores.txt'), encoding='utf-8'):
        if l.strip() and not l.startswith('#'):
            yield (l.rstrip('\n').split('|') + ['', '', ''])[:4]

def nota(a, nombre, pais):
    n = llano(nombre)
    nombres = [llano(a['name'])] + [llano(x['name']) for x in a.get('aliases', [])]
    v = a.get('score', 0) / 10.0
    if llano(a['name']) == n: v += 30
    elif n in nombres: v += 20
    if a.get('country') == pais: v += 25
    elif a.get('country'): v -= 15
    texto = llano(a.get('disambiguation', '') + ' ' + ' '.join(t['name'] for t in a.get('tags', [])))
    if any(p in texto for p in ('compos', 'songwriter', 'singer', 'cantautor', 'bolero', 'ranchera')): v += 8
    if a.get('type') == 'Person': v += 5
    return v

def nombra(a, nombre):
    return llano(nombre) in [llano(a['name'])] + [llano(x['name']) for x in a.get('aliases', [])]

# la busqueda va de diez en diez nombres (una peticion); el que no sale ahi se busca solo
def busca(lote, cache, n):
    if all(x[3] for x in lote):   # con el MBID ya puesto en autores.txt no hay nada que buscar
        for nombre, pais, otros, mbid in lote: yield nombre, mbid
        return
    q = urllib.parse.quote(' OR '.join('artist:"%s"' % x[0] for x in lote))
    d = pide('https://musicbrainz.org/ws/2/artist?fmt=json&limit=100&query=' + q, os.path.join(cache, 'l-%03d.json' % n)) or {'artists': []}
    for nombre, pais, otros, mbid in lote:
        if mbid: yield nombre, mbid; continue
        c = [a for a in d['artists'] if nombra(a, nombre) and a.get('country') == pais]
        if not c:
            u = urllib.parse.quote('artist:"%s" OR alias:"%s"' % (nombre, nombre))
            e = pide('https://musicbrainz.org/ws/2/artist?fmt=json&limit=15&query=' + u, os.path.join(cache, 'a-%s.json' % llano(nombre).replace(' ', '_'))) or {'artists': []}
            c = e['artists']
        if not c: print('SIN AUTOR', nombre); continue
        a = max(c, key=lambda x: nota(x, nombre, pais))
        print('AUTOR %s -> %s [%s] %s {%s} %s' % (nombre, a['name'], a.get('country'), a.get('type'), a.get('disambiguation', ''), a['id']), flush=True)
        yield nombre, a['id']

def main(cache):
    os.makedirs(cache, exist_ok=True)
    resueltos = {}
    todos = list(lista())
    primero = [x.strip() for x in PRIMERO.split(',')]
    todos.sort(key=lambda x: primero.index(x[0]) if x[0] in primero else len(primero))
    for n in range(0, len(todos), 10):
        for nombre, mbid in list(busca(todos[n:n + 10], cache, n // 10)):
            resueltos[nombre] = mbid
            json.dump(resueltos, open(os.path.join(cache, 'mbid.json'), 'w'), ensure_ascii=False, indent=0)
            off, d = 0, None
            while True:
                d = pide('https://musicbrainz.org/ws/2/work?fmt=json&limit=100&offset=%d&artist=%s&inc=artist-rels+aliases' % (off, mbid), os.path.join(cache, 'w-%s-%d.json' % (mbid, off)))
                if not d: print('FALLA', nombre, off, flush=True); break
                off += 100
                if off >= d.get('work-count', 0) or off >= 1200: break
            print('OBRAS', nombre, d.get('work-count') if d else None, flush=True)
    print('FIN', flush=True)

# los mas oidos se bajan primero (si el servidor no deja acabar, que no falten)
PRIMERO = ('Agustín Lara,Consuelo Velázquez,José Alfredo Jiménez,Juan Gabriel,Armando Manzanero,Álvaro Carrillo,Roberto Cantoral,Marco Antonio Solís,'
           'Joan Sebastian,Manuel Alejandro,Rafael Pérez Botija,José Luis Perales,Cuco Sánchez,Tomás Méndez,Rubén Fuentes,Martín Urieta,Camilo Sesto,Roberto Carlos,'
           'Leo Dan,Ana Gabriel,Teodoro Bello,Pedro Flores,Rafael Hernández,María Grever,Gonzalo Curiel,Luis Demetrio,Vicente Garrido,John Lennon,Paul McCartney,'
           'Manuel Esperón,César Portillo de la Luz,Ernesto Lecuona,Rubén Blades,Tite Curet Alonso,José Barros,Paulino Vargas,Horacio Palencia,Espinoza Paz,Álvaro Torres,Diane Warren')

if __name__ == '__main__':
    main(sys.argv[1])
