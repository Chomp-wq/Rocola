# Lo que comparten arma.py (que muestras bajar) y tabla.py (que canciones entran): nombres, navidenas y cuales son las mas conocidas de un artista
import re, unicodedata
def n(s): return re.sub(r'\s+', ' ', re.sub(r'[^a-z0-9 ]', ' ', ''.join(c for c in unicodedata.normalize('NFD', s.lower().replace('\u0153', 'oe').replace('\u00e6', 'ae')) if unicodedata.category(c) != 'Mn'))).strip()
def clave(a):
    k = n(re.split(r', | feat', a)[0]); return k[4:] if k.startswith('the ') and len(k) > 4 else k
def base(t): return n(re.sub(r'\s*[\(\[].*?[\)\]]', '', t).split(' - ')[0])
# las navidenas: titulo o disco. Ninguna va en la tabla (en diciembre salen las de la lista fija del programa, no estas)
NAVIDAD = ['navidad', 'navidena', 'navideno', 'christmas', 'xmas', 'villancico', 'noche de paz', 'jingle bell', 'santa claus', 'rudolph', 'nochebuena',
    'noche buena', 'peces en el rio', 'campana sobre campana', 'burrito sabanero', 'let it snow', 'winter wonderland', 'sleigh ride', 'silent night',
    'holy night', 'first noel', 'santa baby', 'frosty the snowman', 'mistletoe', 'drummer boy', 'joy to the world', 'carol of the bells', 'deck the halls',
    'cold outside', 'oh santa', 'nino del tambor', 'tamborilero', 'adeste fideles', 'santa tell me', 'underneath the tree', 'holly jolly', 'merry little',
    'chestnuts roasting', 'o come all ye faithful', 'hark the herald', 'silver bells', 'wonderful time of the year', 'here comes santa', 'auld lang syne',
    'we three kings', 'god rest ye', 'ding dong merrily', 'here we come a caroling', 'santa bring', 'back door santa', 'ano nuevo vida nueva']
# de artistas de lo regional que si entran (de antes del 2005), las suyas de ahora que no: (titulo, artista)
DE_AHORA = {('encerrado', 'el coyote y su banda tierra santa')}
NAVIDAD_DE = {('snowman', 'sia'), ('happy holiday', 'andy williams'), ('man with the bag', 'kay starr')}
def navidena(titulo, artista, disco=''):
    if clave(artista) == 'three dog night': disco = ''; titulo = titulo.replace('Joy to the World', '')
    t, d = ' ' + n(titulo) + ' ', ' ' + n(disco) + ' '
    return any(' ' + p in t or ' ' + p in d for p in NAVIDAD) or (base(titulo), clave(artista)) in NAVIDAD_DE
def en_vivo(t): return bool(re.search(r'[\(\[\-]\s*[^\)\]]*\b(live|en vivo|en directo|en concierto|ao vivo)\b', t, re.I) or re.search(r'\b(en vivo|en directo)\b', t, re.I))
def remezcla(t): return bool(re.search(r'\b(remix|rmx|club mix|extended|sped up|slowed|mashup|medley|popurri)\b', t, re.I))
def fuera(t): return bool(re.search(r'\b(karaoke|tribute|instrumental|interlude|skit|intro|outro|commentary)\b', n(t)))
def conocidas(top, nombre, moderno=lambda t: False):
    """de la lista de Deezer (ya en orden), las que valen, sin repetir: por cada cancion, la de estudio antes que la de en vivo o la remezcla"""
    k = clave(nombre); grupos = {}
    for i, x in enumerate(top):
        t = x['t']; b = base(t)
        if not b or fuera(t) or navidena(t, nombre, x.get('al', '')) or moderno(t) or (b, k) in DE_AHORA: continue
        d = x.get('dur', 0)
        if d < 90 or d > 480: continue
        g = grupos.setdefault(b, [i, x, 9])
        peor = 2 if en_vivo(t) else 1 if remezcla(t) else 0
        if peor < g[2]: g[1], g[2] = x, peor
    r = sorted(grupos.values(), key=lambda g: g[0])
    propias = [g[1] for g in r if clave(g[1].get('a', nombre)) == k]        # las suyas primero; si es invitado de otro, al final
    return propias + [g[1] for g in r if clave(g[1].get('a', nombre)) != k]
