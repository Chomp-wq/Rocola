#!/usr/bin/env python3
# (la 55, encargo TA) LA ESCENA «ajustes» de la bateria telefono: el «telefono» (curl desde Python) recorre el JSON de los Ajustes (api/ajustes) y cambia un mando de cada clase
# (interruptor, deslizador, eleccion, el ecualizador), comprobando que quedo en rocola_os.txt o rocola_config.txt como si se cambiara en Ctrl+F3.
#   ajustes.py URL_TELEFONO DATOS        imprime lineas «OK texto» o «NO texto» (las lee prueba.sh)
import json, os, sys, time, urllib.request, urllib.parse

T, D = sys.argv[1].rstrip('/'), sys.argv[2]
FASE = sys.argv[3] if len(sys.argv) > 3 else 'base'
n_ok = n_no = 0


def ok(c, t):
    global n_ok, n_no
    c = bool(c)
    print(('OK ' if c else 'NO ') + t)
    n_ok += c
    n_no += (not c)


def req(ruta, q=None, metodo='GET'):
    url = T + '/api/ajustes' + ruta + ('?' + urllib.parse.urlencode(q) if q else '')
    r = urllib.request.Request(url, method=metodo, data=b'' if metodo == 'POST' else None)
    time.sleep(0.25 if metodo == 'POST' else 0)   # (el tope de 5 ordenes por segundo)
    try:
        with urllib.request.urlopen(r, timeout=15) as f:
            return f.status, json.loads(f.read().decode())
    except urllib.error.HTTPError as e:
        try:
            return e.code, json.loads(e.read().decode())
        except Exception:
            return e.code, {}


def lee(archivo):
    try:
        return open(os.path.join(D, archivo), encoding='utf-8', errors='replace').read()
    except Exception:
        return ''


def clave(txt, k):
    for l in txt.splitlines():
        if l.startswith(k + '='):
            return l[len(k) + 1:].strip()
    return None


def hay_mon():
    try:
        r = urllib.request.urlopen(T + '/api/estado', timeout=10)
        return json.loads(r.read().decode()).get('mon', {})
    except Exception:
        return {}


def boton(sid, p, h, ti, fi, bi, l, extra=None, confirmo=0):
    q = {'s': sid, 'p': p, 'h': h, 't': ti, 'f': fi, 'b': bi, 'l': l}
    if confirmo:
        q['confirmo'] = 1
    if extra:
        for i, x in enumerate(extra):
            q['x%d' % i] = x
    return req('/boton', q, 'POST')


if FASE in ('salida-nada', 'salida-si'):
    # la rocola volvio con la prueba de la salida pedida desde el telefono: la pregunta sale EN EL TELEFONO
    t0 = time.time(); m = {}
    while time.time() - t0 < 25:
        m = hay_mon()
        if m.get('on'):
            break
        time.sleep(0.5)
    ok(m.get('on') and m.get('que') == 'salida' and m.get('titulo') == '¿Se oye bien?', 'al volver, «¿Se oye bien?» sale en el telefono con su cuenta (%s)' % m)
    ok(0 < m.get('seg', 0) <= 15, 'la cuenta es de 15 s como mucho (%s s)' % m.get('seg'))
    if FASE == 'salida-si':
        st, j = req('/monitor', {'acc': 'si'}, 'POST')
        ok(st == 200, 'confirmar «Sí» responde 200')
        time.sleep(1)
        ok(not hay_mon().get('on'), 'y la pregunta se quita')
    else:
        t0 = time.time()
        while time.time() - t0 < 30 and hay_mon().get('on'):
            time.sleep(0.5)
        ok(time.time() - t0 < 30, 'sin confirmar, la pregunta vence sola (vuelve a la de antes)')
    print('%d bien y %d mal' % (n_ok, n_no))
    sys.exit(1 if n_no else 0)

if FASE == 'cambia':
    # elegir otra salida desde el telefono: la lista, el boton, la pregunta EN EL TELEFONO y, al confirmar, la prueba queda en el archivo con quien la pidio
    st, j = req('/ver', {'s': 'bocinas', 'p': 0, 'h': '', 'fresco': 1})
    lis = None
    for ti, t in enumerate(j['aj']['t']):
        for fi, f in enumerate(t['f']):
            if f['k'] == 'l' and f['el'] and not lis:
                lis = (ti, fi, f)
    ok(lis is not None and len(lis[2]['i']) >= 2, 'Bocinas: la lista de salidas sale y se puede elegir (%s)' % (lis[2]['i'] if lis else None))
    idx = None
    for i, it in enumerate(lis[2]['i']):
        if i > 0 and it[1] != 'suena ahora':
            idx = i
            break
    st, j = req('/lista', {'s': 'bocinas', 'p': 0, 'h': '', 't': lis[0], 'f': lis[1], 'i': idx}, 'POST')
    ok(st == 200, 'elegir un renglon de la lista responde 200')
    bt = None
    for ti, t in enumerate(j['aj']['t']):
        for fi, f in enumerate(t['f']):
            if f['k'] == 'b':
                for bi, b in enumerate(f['b']):
                    if b['t'].startswith('Usar la') and not bt:
                        bt = (ti, fi, bi, b)
    ok(bt is not None and not bt[3]['g'], '«Usar la elegida» se puede tocar (%s)' % (bt[3] if bt else None))
    st, j = boton('bocinas', 0, '', bt[0], bt[1], bt[2], bt[3]['t'])
    ok(st == 200 and 'pregunta' in j['aj'] and 'Se oye bien' in j['aj']['pregunta']['x'], 'cambiar la salida PREGUNTA en el telefono y todavia no hace nada')
    ok('telefono=' not in lee('rocola_salida_prueba.txt'), '(y sin confirmar no deja ninguna prueba)')
    st, j = boton('bocinas', 0, '', bt[0], bt[1], bt[2], bt[3]['t'], confirmo=1)
    ok(st == 200 and j['aj'].get('hecho'), 'confirmar el cambio responde 200')
    time.sleep(2)
    pr = lee('rocola_salida_prueba.txt')
    ok('telefono=Telefono de ajustes' in pr and 'nueva=' in pr, 'la prueba queda en rocola_salida_prueba.txt con el telefono que la pidio (%s)' % pr.replace('\n', ' | ')[:160])
    print('%d bien y %d mal' % (n_ok, n_no))
    sys.exit(1 if n_no else 0)

if FASE == 'texto':
    # los campos de texto de Ctrl+F3 salen en el telefono, con las validaciones de hoy: agregar un cumpleanos y las coordenadas del bar
    cb = None
    for pe in range(5):
        st, j = req('/ver', {'s': 'cielo', 'p': pe, 'h': '', 'fresco': 1})
        for ti, t in enumerate(j['aj']['t']):
            for fi, f in enumerate(t['f']):
                if f['k'] == 'b':
                    for bi, b in enumerate(f['b']):
                        if b['t'].startswith('Agregar cumpleaños') and not cb:
                            cb = (pe, ti, fi, bi, b)
    ok(cb is not None and not cb[4]['g'], '«Agregar cumpleaños» sale en el telefono y se puede tocar (%s)' % (cb[4] if cb else None))
    pe, ti, fi, bi, b = cb
    st, j = boton('cielo', pe, '', ti, fi, bi, b['t'])
    pq = j.get('aj', {}).get('pregunta', {})
    ok(st == 200 and pq.get('campo') and pq.get('n') == 0, 'pide el nombre EN EL TELEFONO con un campo de texto (%s)' % pq.get('t'))
    st, j = boton('cielo', pe, '', ti, fi, bi, b['t'], ['Pepe'])
    pq = j.get('aj', {}).get('pregunta', {})
    ok(pq.get('campo') and pq.get('n') == 1, 'con el nombre, pide el dia')
    st, j = boton('cielo', pe, '', ti, fi, bi, b['t'], ['Pepe', '99-99'])
    pq = j.get('aj', {}).get('pregunta', {})
    ok(pq.get('campo') and pq.get('n') == 1 and pq.get('err'), 'un dia imposible no pasa: vuelve a pedirlo con el motivo de hoy (%s)' % pq.get('err'))
    st, j = boton('cielo', pe, '', ti, fi, bi, b['t'], ['Pepe', '15-03'])
    ok(st == 200 and 'pregunta' not in j.get('aj', {}), 'con un dia bueno se agrega')
    f = lee('rocola_fechas.txt')
    ok('Pepe' in f and '15-03' in f, 'y rocola_fechas.txt lo trae igual que si se agregara en Ctrl+F3 (%s)' % f.strip().replace('\n', ' | ')[:100])
    # las coordenadas: dos campos, o los dos juntos en uno
    pc = None
    for pe2 in range(5):
        st, j = req('/ver', {'s': 'cielo', 'p': pe2, 'h': '', 'fresco': 1})
        for ti2, t in enumerate(j['aj']['t']):
            for fi2, f2 in enumerate(t['f']):
                if f2['k'] == 'b':
                    for bi2, b2 in enumerate(f2['b']):
                        if b2['t'].startswith('Poner coordenadas') and not pc:
                            pc = (pe2, ti2, fi2, bi2, b2)
    if pc and not pc[4]['g']:
        st, j = boton('cielo', pc[0], '', pc[1], pc[2], pc[3], pc[4]['t'], ['20.6597, -103.3496'])
        time.sleep(1.5)
        ok(st == 200 and 'pregunta' not in j.get('aj', {}) and clave(lee('rocola_os.txt'), 'bar_lat') == '20.6597', 'poner las coordenadas del bar con los dos numeros juntos queda en rocola_os.txt (bar_lat=%s)' % clave(lee('rocola_os.txt'), 'bar_lat'))
    else:
        ok(True, '(«Poner coordenadas» esta en gris en este modo de la ciudad: no se prueba)')
    print('%d bien y %d mal' % (n_ok, n_no))
    sys.exit(1 if n_no else 0)


st, j = req('')
secs = j.get('aj', {}).get('secciones', []) if st == 200 else []
ids = [s['id'] for s in secs]
ok(st == 200 and len(secs) >= 9, 'el indice da las secciones de Ctrl+F3 (%d: %s)' % (len(secs), ' '.join(ids)))
ok(ids[:4] == ['sonido', 'bocinas', 'billar', 'spotify'], 'las secciones salen en el mismo orden que la rocola (Sonido, Bocinas, Billar, Spotify...)')

# ---- recorre TODAS las secciones, pestanas y las hojas que abren los botones permitidos
vistas = hojas = filas = 0
abre = ['Graves y madrugada', 'Ecualizador…', 'La biblioteca…', 'Ver la lista', 'Ver detalles', 'Afinar con el celular', 'Medir el convertidor…', 'Ajustar el amplificador',
        'Elegir la ciudad', 'Más tamaños', 'Poner a mano']
mal = []
todas = {}


def recorre(sid, p, h, fresco=1):
    global vistas, filas
    st, j = req('/ver', {'s': sid, 'p': p, 'h': h, 'fresco': fresco})
    vistas += 1
    if st != 200:
        mal.append('%s/%d/%s: %d' % (sid, p, h, st))
        return None
    a = j['aj']
    todas[(sid, p, h)] = a
    for t in a['t']:
        filas += len(t['f'])
    return a


for s in secs:
    a = recorre(s['id'], 0, '')
    if a is None:
        continue
    for p in range(1, len(a.get('pestanas') or [])):
        recorre(s['id'], p, '')
    for p in range(len(a.get('pestanas') or [])) if a.get('pestanas') else [0]:
        a = todas.get((s['id'], p, ''))
        if not a:
            continue
        for ti, t in enumerate(a['t']):
            for fi, f in enumerate(t['f']):
                if f['k'] != 'b':
                    continue
                for bi, b in enumerate(f['b']):
                    if b['g'] or not any(b['t'].startswith(x) for x in abre):
                        continue
                    st, j = req('/boton', {'s': s['id'], 'p': p, 'h': '', 't': ti, 'f': fi, 'b': bi, 'l': b['t']}, 'POST')
                    h = j.get('aj', {}).get('abre') if st == 200 else None
                    if h:
                        hojas += 1; print('  hoja', s['id'], h)
                        recorre(s['id'], p, h)
                        req('/sal', {'s': s['id'], 'h': h}, 'POST')
ok(not mal, 'todas las secciones, pestanas y hojas se arman sin error (%d vistas, %d hojas, %d filas; mal: %s)' % (vistas, hojas, filas, mal[:3]))
ok(hojas >= 6, 'los botones «…» abren sus hojas en el telefono (%d)' % hojas)

# ---- ninguna fila de lo que no va: «Dejar todo como de fabrica» sale en gris y no corre
fila_fab = None
for pe in (0, 1, 2):
    st, j = req('/ver', {'s': 'equipo', 'p': pe, 'h': ''})
    for ti, t in enumerate(j['aj']['t']):
        for fi, f in enumerate(t['f']):
            if f['k'] == 'b':
                for bi, b in enumerate(f['b']):
                    if b['t'].startswith('Dejar todo'):
                        fila_fab = (ti, fi, bi, b, pe)
ok(fila_fab is not None and fila_fab[3]['g'] and fila_fab[3]['fuera'], '«Dejar todo como de fábrica…» sale en gris, «solo en la rocola»')
if fila_fab:
    st, j = req('/boton', {'s': 'equipo', 'p': fila_fab[4], 'h': '', 't': fila_fab[0], 'f': fila_fab[1], 'b': fila_fab[2], 'l': fila_fab[3]['t']}, 'POST')
    ok(st == 403, 'y el telefono no lo puede correr aunque lo intente (403)')
st, j = req('/ver', {'s': 'telefono', 'p': 0, 'h': ''})
txt = json.dumps(j)
ok(st == 200 and 'Enlazar otro' in txt and all(b['fuera'] for t in j['aj']['t'] for f in t['f'] if f['k'] == 'b' for b in f['b']), 'de «Teléfono» solo se ve la lista: enlazar y quitar salen fuera')
st, j = req('/ver', {'s': 'archivos', 'p': 0, 'h': ''})
ok(st == 200 and j['aj'].get('nativo') == 'archivos' and not j['aj']['t'], '«Archivos»: el gestor no va; la pagina pone sus tres cosas seguras')
st, j = req('/papelera')
ok(st == 200 and 'papelera' in j['aj'], '«Archivos»: la papelera se puede mirar')
st, j = req('/ver', {'s': 'billar', 'p': 0, 'h': 'bocinas'})
ok(st == 200 and j['aj'].get('titulo') == 'Corregir las bocinas con el celular', '(la 57) la hoja de corregir las bocinas con el celular ya va en el telefono (las grabaciones se suben desde el)')
st, j = req('/ver', {'s': 'nohay', 'p': 0, 'h': ''})
ok(st == 404, 'una seccion que no existe da 404')

# ---- cambiar un mando de cada clase y mirar que quedo igual que si se cambiara en Ctrl+F3
def busca(sid, p, h, nombre, k):
    a = recorre(sid, p, h, 0)
    for ti, t in enumerate(a['t']):
        for fi, f in enumerate(t['f']):
            if f['k'] == k and f.get('n') == nombre:
                return ti, fi, f
    return None


def pon(sid, p, h, nombre, k, v):
    r = busca(sid, p, h, nombre, k)
    if not r:
        return None, None
    ti, fi, f = r
    st, j = req('/pon', {'s': sid, 'p': p, 'h': h, 't': ti, 'f': fi, 'n': nombre, 'v': v}, 'POST')
    return st, j


os_antes, cfg_antes = lee('rocola_os.txt'), lee('rocola_config.txt')
# el interruptor (clave de rocola_os.txt): «Otro horario viernes y sábado»
r = busca('sonido', 0, '', 'Otro horario viernes y sábado', 'i')
ok(r is not None and r[2]['v'] == 0, 'el interruptor «Otro horario viernes y sábado» sale apagado de fabrica')
st, j = pon('sonido', 0, '', 'Otro horario viernes y sábado', 'i', 1)
ok(st == 200, 'cambiar el interruptor responde 200 (%s)' % st)
time.sleep(1.5)
ok(clave(lee('rocola_os.txt'), 'noche_finde') == '1', 'el interruptor quedo en rocola_os.txt como noche_finde=1 (igual que en Ctrl+F3)')
r = busca('sonido', 0, '', 'Otro horario viernes y sábado', 'i')
ok(r is not None and r[2]['v'] == 1, 'y el telefono lo ve encendido al volver a mirar')
# el deslizador (rocola_config.txt): «Cuánto se oye de noche» a 70 (de 50 a 90, de 5 en 5? los limites son los de Ctrl+F3)
r = busca('sonido', 0, '', 'Cuánto se oye de noche', 'd')
ok(r is not None and r[2]['min'] == 50 and r[2]['max'] == 90, 'el deslizador trae los limites de Ctrl+F3 (50 a 90)')
st, j = pon('sonido', 0, '', 'Cuánto se oye de noche', 'd', 63)
ok(st == 200, 'cambiar el deslizador responde 200')
time.sleep(0.5)
ok(clave(lee('rocola_config.txt'), 'noche_pct') == '63', 'el deslizador quedo en rocola_config.txt como noche_pct=63 (%s)' % clave(lee('rocola_config.txt'), 'noche_pct'))
st, j = pon('sonido', 0, '', 'Cuánto se oye de noche', 'd', 500)
r = busca('sonido', 0, '', 'Cuánto se oye de noche', 'd')
ok(r is not None and r[2]['v'] == 90, 'un valor fuera de limites se acota (500 -> 90)')
# la eleccion: la primera de la seccion Cielo, Spotify o Pantalla que no este en gris
elegida = None
for sid in ('cielo', 'spotify', 'pantalla', 'sonido', 'billar'):
    for (s2, p, h), a in list(todas.items()):
        if s2 != sid or h:
            continue
        for ti, t in enumerate(a['t']):
            for fi, f in enumerate(t['f']):
                if f['k'] == 'e' and not f['g'] and len(f['o']) >= 2 and not elegida:
                    elegida = (s2, p, h, f['n'], f['v'], len(f['o']))
ok(elegida is not None, 'hay al menos una eleccion que se puede mover (%s)' % (elegida,))
if elegida:
    s2, p, h, nom, v0, no = elegida
    nuevo = (v0 + 1) % no
    st, j = pon(s2, p, h, nom, 'e', nuevo)
    time.sleep(1.2)
    r = busca(s2, p, h, nom, 'e')
    ok(st == 200 and r and r[2]['v'] == nuevo, 'la eleccion «%s» cambia de %d a %d y el telefono la ve' % (nom, v0, nuevo))
    ok(lee('rocola_os.txt') != os_antes or lee('rocola_config.txt') != cfg_antes, 'y algo quedo escrito en los archivos de ajustes')
    pon(s2, p, h, nom, 'e', v0)
# el ecualizador: la banda de 1 kHz a +3 dB (valor 6, medios dB)
a = recorre('sonido', 0, 'eq')
ok(a is not None and any(f['k'] == 'curva' for t in a['t'] for f in t['f']), 'la hoja del ecualizador trae su curva (hz, fija, tuya y suma)')
st, j = pon('sonido', 0, 'eq', '1 kHz', 'd', 6)
ok(st == 200, 'mover la banda de 1 kHz responde 200')
time.sleep(1.0)
cfg = lee('rocola_config.txt')
eq = clave(cfg, 'eq_dueno')
ok(eq is not None and '3' in eq, 'el ecualizador quedo en rocola_config.txt (eq_dueno=%s)' % eq)
r = busca('sonido', 0, 'eq', '1 kHz', 'd')
ok(r is not None and r[2]['v'] == 6 and r[2]['tv'].startswith('+3'), 'y el telefono ve la banda en +3 dB')
st, j = req('/boton', {'s': 'sonido', 'p': 0, 'h': 'eq', 't': 0, 'f': 10, 'b': 0, 'l': 'Todo en 0'}, 'POST')
r = busca('sonido', 0, 'eq', '1 kHz', 'd')
ok(st == 200 and r and r[2]['v'] == 0, '«Todo en 0» del ecualizador funciona desde el telefono')
st, j = req('/sal', {'s': 'sonido', 'h': 'eq'}, 'POST')
ok(st == 200, 'salir de la hoja del ecualizador')
# un mando con el motivo en gris no se deja mover; un mando que ya no es ese tampoco
st, j = req('/pon', {'s': 'sonido', 'p': 0, 'h': '', 't': 1, 'f': 2, 'n': 'nombre que no es', 'v': 1}, 'POST')
ok(st == 409, 'un mando que cambio de sitio no se mueve a ciegas (409)')
# la pregunta de reiniciar va EN EL TELEFONO: sin confirmo pregunta y no hace nada
a = recorre('equipo', 2, '')
fr = None
for ti, t in enumerate(a['t']):
    for fi, f in enumerate(t['f']):
        if f['k'] == 'b':
            for bi, b in enumerate(f['b']):
                if b['t'].startswith('Reabrir la rocola') and not b['g']:
                    fr = (ti, fi, bi, b['t'])
if fr:
    st, j = req('/boton', {'s': 'equipo', 'p': 2, 'h': '', 't': fr[0], 'f': fr[1], 'b': fr[2], 'l': fr[3]}, 'POST')
    ok(st == 200 and 'pregunta' in j.get('aj', {}), '«Reabrir la rocola ahora» pregunta EN EL TELEFONO y no hace nada hasta confirmar')
else:
    ok(True, '(«Reabrir la rocola ahora» esta en gris sin el lanzador de Rocola OS: la pregunta no se puede probar aqui)')
st, j = req('/cierra', None, 'POST')
ok(st == 200, 'cerrar los ajustes (lo que hace la ventana al cerrarse)')
print('%d bien y %d mal' % (n_ok, n_no))
sys.exit(1 if n_no else 0)
