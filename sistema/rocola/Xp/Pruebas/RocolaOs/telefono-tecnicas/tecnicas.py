#!/usr/bin/env python3
# (la 55, telefono-tecnicas, 17-12-2026) LAS TECNICAS DE PROCESAMIENTO AVANZADAS Y SUS HERRAMIENTAS, DESDE EL TELEFONO. El «telefono» es Python contra la rocola de prueba
# (prueba.sh la arranca con datos inventados y dos telefonos ya enlazados: el del dueno y uno de encargado). Comprueba que desde el telefono del dueno:
#   - se abre Ctrl+F3 -> Billar -> «Tecnicas de procesamiento avanzadas…» y cada tecnica (1, 3, 4, 5, 9, 10, 11, 23 y 25) trae su descripcion en letra chica;
#   - cada tecnica se enciende y se apaga, y la clave de rocola_os.txt cambia IGUAL que desde Ctrl+F3: la MISMA funcion de la hoja (UnicaTecnicaPon) deja su renglon
#     «Tecnicas: clave=valor» en la bitacora, y el telefono deja el suyo con su nombre;
#   - los grados de la 1 (suave, media, radio) se eligen, y en gris con su motivo si la tecnica esta apagada;
#   - sin el modo billar, las que solo actuan con el salen en gris con el motivo y no se pueden cambiar (409);
#   - Bocinas -> Camino, Retraso, Tope y Graves se abren; tocar los clics, las rafagas y los tonos PIDE CONFIRMAR en el telefono (y recuerda las perillas); los valores
#     se guardan; «Leer la grabacion de la USB» sigue solo en la rocola;
#   - el telefono de un encargado (T2) recibe 403 y no cambia nada.
#   tecnicas.py URL_DUENO URL_ENCARGADO DATOS      imprime «BIEN texto» o «MAL texto» y al final «N bien y M mal»
import json, os, sys, time, urllib.request, urllib.parse, urllib.error

TD, TE, D = sys.argv[1].rstrip('/'), sys.argv[2].rstrip('/'), sys.argv[3]
nb = nm = 0


def si(c, t):
    global nb, nm
    print(('BIEN  ' if c else 'MAL   ') + t)
    if c:
        nb += 1
    else:
        nm += 1


def req(T, ruta, q=None, metodo='GET'):
    url = T + '/api/ajustes' + ruta + ('?' + urllib.parse.urlencode(q) if q else '')
    r = urllib.request.Request(url, method=metodo, data=b'' if metodo == 'POST' else None)
    time.sleep(0.25 if metodo == 'POST' else 0.05)   # (el tope de 5 ordenes por segundo del telefono)
    try:
        with urllib.request.urlopen(r, timeout=20) as f:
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


def clave(k):
    for l in lee('rocola_os.txt').splitlines():
        if l.startswith(k + '='):
            return l[len(k) + 1:].strip()
    return None


def espera(k, v, seg=4.0):
    # rocola_os.txt se escribe medio segundo despues del ultimo cambio (RocolaOs.Ajustes.cs, A10): espera a que la clave diga v (o se acaba el tiempo)
    t0 = time.time()
    while time.time() - t0 < seg:
        if clave(k) == v:
            return v
        time.sleep(0.1)
    return clave(k)


def ver(sid, p=0, h='', T=None, fresco=1):
    # (fresco=0: la vista guardada, como la pide la pagina cada 2,5 s; lo que la hoja recuerda en sus cierres, como el escalon elegido, sigue ahi)
    st, j = req(T or TD, '/ver', {'s': sid, 'p': p, 'h': h, 'fresco': fresco})
    return j.get('aj') if st == 200 else None


def busca(a, k, nombre):
    # (tarjeta, fila, fila_json) del mando k ('i' interruptor, 'e' eleccion, 'd' deslizador) cuyo nombre empieza por «nombre»
    for ti, t in enumerate(a['t']):
        for fi, f in enumerate(t['f']):
            if f.get('k') == k and f.get('n', '').startswith(nombre):
                return ti, fi, f
    return None


def boton_de(a, texto):
    for ti, t in enumerate(a['t']):
        for fi, f in enumerate(t['f']):
            if f.get('k') == 'b':
                for bi, b in enumerate(f['b']):
                    if b['t'].startswith(texto):
                        return ti, fi, bi, b
    return None


def textos(a):
    return ' | '.join(f.get('t', '') for t in a['t'] for f in t['f'] if f.get('k') == 't')


def pon(sid, h, m, v, T=None, p=0):
    ti, fi, f = m
    return req(T or TD, '/pon', {'s': sid, 'p': p, 'h': h, 't': ti, 'f': fi, 'n': f['n'], 'v': v}, 'POST')


def toca(sid, h, b, confirmo=0, T=None, p=0):
    ti, fi, bi, bb = b
    q = {'s': sid, 'p': p, 'h': h, 't': ti, 'f': fi, 'b': bi, 'l': bb['t']}
    if confirmo:
        q['confirmo'] = 1
    return req(T or TD, '/boton', q, 'POST')


def bitacora_tiene(*partes):
    for l in lee('rocola_os_bitacora.txt').splitlines():
        if all(x in l for x in partes):
            return True
    return False


DUENO = 'Teléfono del Dueño'
# las tecnicas del apartado, con su clave en rocola_os.txt y si solo actuan con el modo billar (el registro: RocolaOs.Tecnicas*.cs)
TEC = [
    ('1', 'Procesamiento tipo radio', 'tecnica_radio', True),
    ('3', 'Pasar a mono sin cancelaciones', 'tecnica_mono_bandas', True),
    ('4', 'Ecualizador que reacciona', 'tecnica_eq_reactivo', True),
    ('5', 'Graves y agudos según el volumen', 'tecnica_curva_volumen', True),
    ('9', 'Las dos zonas al mismo tiempo', 'tecnica_retardo', True),
    ('10', 'Que el amplificador no recorte', 'tecnica_tope', False),
    ('11', 'No pedirle a las bocinas lo que no aguantan', 'tecnica_paso_alto', True),
    ('23', 'Quitar el zumbido de la corriente, a fondo', 'tecnica_zumbido_mas', False),
    ('25', 'Tono parejo con la medida nueva', 'tecnica_tono_parejo_nuevo', False),
]

# ---------------------------------------------------------------- Billar -> Tecnicas
a = ver('billar')
b = boton_de(a, 'Técnicas de procesamiento avanzadas') if a else None
si(b is not None and not b[3]['fuera'] and not b[3]['g'], 'Billar: «Técnicas de procesamiento avanzadas…» ya NO sale en gris «Solo en la rocola» (%s)' % (b[3] if b else None))
st, j = toca('billar', '', b)
si(st == 200 and j.get('aj', {}).get('abre') == 'tecnicas', 'tocarlo abre la hoja de las técnicas en el teléfono (%s %s)' % (st, j.get('aj', {}).get('abre')))
H = 'tecnicas'
a = ver('billar', 0, H)
si(a is not None and a.get('titulo') == 'Técnicas de procesamiento avanzadas', 'la hoja sale con su título (%s)' % (a.get('titulo') if a else None))
filas = {}
for num, nom, k, solo in TEC:
    m = busca(a, 'i', nom)
    filas[num] = m
    si(m is not None and m[2].get('d') and len(m[2].get('a') or '') > 40 and not m[2].get('g'),
       'técnica %s «%s»: sale con su renglón y su descripción en letra chica, y se puede tocar' % (num, nom))
si(len([1 for t in a['t'] for f in t['f'] if f.get('k') == 'i']) == len(TEC), 'son %d interruptores, uno por técnica (la 13 no se enciende: es la hoja «Camino»)' % len(TEC))

# cada una: encender y apagar desde el telefono; la clave cambia y la bitacora tiene el renglon de la funcion de Ctrl+F3 y el del telefono
for num, nom, k, solo in TEC:
    m = filas[num]
    antes = clave(k)
    st1, j1 = pon('billar', H, m, 1)
    v1 = espera(k, '1')
    a2 = ver('billar', 0, H)
    m2 = busca(a2, 'i', nom)
    st0, j0 = pon('billar', H, m2, 0)
    v0 = espera(k, '0')
    si(st1 == 200 and v1 == '1' and st0 == 200 and v0 == '0' and m2[2]['v'] in (1, True),
       'técnica %s: encender y apagar desde el teléfono deja %s=1 y luego %s=0 en rocola_os.txt (antes %s)' % (num, k, k, antes))
    si(bitacora_tiene('Técnicas: ' + k + '=1') and bitacora_tiene('Técnicas: ' + k + '=0'),
       'técnica %s: pasó por la MISMA función que Ctrl+F3 (su renglón «Técnicas: %s=1/0» en la bitácora)' % (num, k))
    si(bitacora_tiene(DUENO, nom, '= 1') and bitacora_tiene(DUENO, nom, '= 0'),
       'técnica %s: la bitácora apunta el cambio con el nombre del teléfono' % num)

# los grados de la 1
a = ver('billar', 0, H)
g = busca(a, 'e', 'Grado: procesamiento tipo radio')
si(g is not None and g[2]['o'] == ['Suave', 'Media', 'Radio'] and g[2]['g'] == 'Primero enciende la técnica.',
   'los grados de la 1 salen (Suave, Media, Radio) y, con la técnica apagada, en gris: «Primero enciende la técnica.» (%s)' % (g[2] if g else None))
st, j = pon('billar', H, g, 2)
si(st == 409 and clave('tecnica_radio_grado') in (None, '1'), 'con la 1 apagada, el grado no se puede cambiar (409: %s)' % j.get('error'))
pon('billar', H, filas['1'], 1)
a = ver('billar', 0, H)
g = busca(a, 'e', 'Grado: procesamiento tipo radio')
ok = not g[2]['g']
vals = []
for i in (0, 2, 1):
    st, j = pon('billar', H, g, i)
    vals.append((st, espera('tecnica_radio_grado', str(i))))
si(ok and vals == [(200, '0'), (200, '2'), (200, '1')], 'con la 1 encendida se eligen Suave, Radio y Media: tecnica_radio_grado = 0, 2 y 1 (%s)' % vals)
si(bitacora_tiene('Técnicas: tecnica_radio_grado=2'), 'y el grado también pasa por la función de Ctrl+F3')
a = ver('billar', 0, H)
pon('billar', H, busca(a, 'i', 'Procesamiento tipo radio'), 0)

# sin el modo billar: en gris con el motivo
a = ver('billar')
mb = busca(a, 'i', 'Modo billar')
st, j = pon('billar', '', mb, 0)
a = ver('billar', 0, H)
grises = {num: (busca(a, 'i', nom)[2].get('g') or '') for num, nom, k, solo in TEC}
si(st == 200 and all((('Modo billar' in grises[n]) == solo) for n, _, _, solo in TEC),
   'sin el modo billar, la 1, 3, 4, 5, 9 y 11 salen en gris con «Solo con el Modo billar (Ctrl+F3 → Billar).»; la 10, 23 y 25 se pueden tocar (%s)' % grises)
st, j = pon('billar', H, busca(a, 'i', 'Procesamiento tipo radio'), 1)
si(st == 409 and espera('tecnica_radio', '0') == '0', 'y una en gris no se puede cambiar desde el teléfono (409: %s)' % j.get('error'))
st, j = pon('billar', H, busca(a, 'i', 'Que el amplificador no recorte'), 1)
st2, j2 = pon('billar', H, busca(ver('billar', 0, H), 'i', 'Que el amplificador no recorte'), 0)
si(st == 200 and st2 == 200 and espera('tecnica_tope', '0') == '0', 'la 10 (no depende del billar) sí se cambia sin el modo billar')
a = ver('billar')
pon('billar', '', busca(a, 'i', 'Modo billar'), 1)
a = ver('billar', 0, H)
si(not any(busca(a, 'i', nom)[2].get('g') for _, nom, _, _ in TEC), 'con el modo billar otra vez, ninguna en gris')
req(TD, '/sal', {'s': 'billar', 'h': H}, 'POST')

# ---------------------------------------------------------------- Bocinas -> Camino, Retraso, Tope, Graves
a = ver('bocinas')
for tx, hj in (('Camino…', 'camino'), ('Retraso…', 'retardo'), ('Tope…', 'tope'), ('Graves…', 'graves')):
    b = boton_de(a, tx)
    st, j = toca('bocinas', '', b) if b else (0, {})
    si(b is not None and not b[3]['fuera'] and st == 200 and j.get('aj', {}).get('abre') == hj, 'Bocinas: «%s» ya no sale en gris y abre su hoja en el teléfono' % tx)

c = ver('bocinas', 0, 'camino')
si(c is not None and len(textos(c)) > 80, 'la hoja «Camino» (técnica 13) se lee en el teléfono')


def suena(hj, tx, que):
    hoja = ver('bocinas', 0, hj)
    b = boton_de(hoja, tx)
    si(b is not None and not b[3]['fuera'], '«%s» sale en el teléfono (no «Solo en la rocola»)' % tx)
    n0 = lee('rocola_os_bitacora.txt').count('tecnicas_equipo')
    st, j = toca('bocinas', hj, b)
    pq = j.get('aj', {}).get('pregunta') or {}
    si(st == 200 and 'perillas del amplificador' in pq.get('x', '') and pq.get('x', '').endswith('?'),
       '«%s» PIDE CONFIRMAR en el teléfono y recuerda las perillas del amplificador (%s)' % (tx, pq.get('x', '')[:70]))
    si(lee('rocola_os_bitacora.txt').count('tecnicas_equipo') == n0 and not bitacora_tiene(DUENO, tx), 'sin confirmar no suena nada')
    st, j = toca('bocinas', hj, b, confirmo=1)
    time.sleep(0.6)
    hoja = ver('bocinas', 0, hj)
    si(st == 200 and bitacora_tiene(DUENO, tx, 'confirmado en el telefono'), 'confirmado, corre la misma acción de Ctrl+F3 y la bitácora lo apunta (la hoja dice: %s)' % textos(hoja)[:110])
    para = boton_de(hoja, 'Parar ')
    if para is not None:
        st, j = toca('bocinas', hj, para)
        si(st == 200, '«%s» para la prueba desde el teléfono' % para[3]['t'])
    return hoja


# 9: retraso
h = suena('retardo', 'Tocar los clics', 'retardo')
u = boton_de(h, 'Leer la grabación de la USB')
si(u is not None and u[3]['fuera'], '«Leer la grabación de la USB» sigue solo en la rocola (lo dejó fuera el dueño)')
st, j = toca('bocinas', 'retardo', u)
si(st == 403, 'y tocarlo desde el teléfono da 403')
m = busca(h, 'd', 'Retraso')
st, j = pon('bocinas', 'retardo', m, 20)
si(st == 200 and espera('tecnica_retardo_ms', '20') == '20', 'el retraso se guarda desde el teléfono (tecnica_retardo_ms=%s)' % clave('tecnica_retardo_ms'))
m = busca(ver('bocinas', 0, 'retardo'), 'e', 'Canal que se retrasa')
st, j = pon('bocinas', 'retardo', m, 1)
si(st == 200 and espera('tecnica_retardo_canal', '1') == '1', 'el canal que se retrasa se elige (tecnica_retardo_canal=%s)' % clave('tecnica_retardo_canal'))
m = busca(ver('bocinas', 0, 'retardo'), 'i', 'Usar el retraso')
st, j = pon('bocinas', 'retardo', m, 1)
v1 = espera('tecnica_retardo', '1')
pon('bocinas', 'retardo', busca(ver('bocinas', 0, 'retardo'), 'i', 'Usar el retraso'), 0)
si(st == 200 and v1 == '1' and espera('tecnica_retardo', '0') == '0', '«Usar el retraso» se enciende y se apaga (la misma clave que la técnica 9)')
req(TD, '/sal', {'s': 'bocinas', 'h': 'retardo'}, 'POST')

# 10: tope
h = suena('tope', 'Tocar las ráfagas', 'tope')
m = busca(h, 'd', 'Primer escalón que sonó mal')
st, j = pon('bocinas', 'tope', m, 6)
h = ver('bocinas', 0, 'tope', fresco=0)
b = boton_de(h, 'Usar este tope')
si(st == 200 and b is not None and not b[3]['g'] and not b[3]['fuera'], 'elegir el primer escalón malo deja tocar «Usar este tope» (%s %s; %s)' % (st, j.get('error'), b[3] if b else None))
st, j = toca('bocinas', 'tope', b) if b else (0, {})
time.sleep(1.0)
tp = clave('tecnica_tope_dbfs')
si(st == 200 and tp is not None and -20 <= int(tp) <= -1 and bitacora_tiene(DUENO, 'Usar este tope'), '«Usar este tope» guarda el tope medido (tecnica_tope_dbfs=%s) y lo apunta' % tp)
pon('bocinas', 'tope', busca(ver('bocinas', 0, 'tope'), 'i', 'Usar el tope'), 0)
si(espera('tecnica_tope', '0') == '0', '«Usar el tope» se apaga desde el teléfono')
req(TD, '/sal', {'s': 'bocinas', 'h': 'tope'}, 'POST')

# 11: graves
h = suena('graves', 'Tocar los tonos', 'graves')
m = busca(h, 'd', 'Buenos desde')
st, j = pon('bocinas', 'graves', m, 3)
h = ver('bocinas', 0, 'graves', fresco=0)
b = boton_de(h, 'Usar este paso alto')
st, j = toca('bocinas', 'graves', b) if b else (0, {})
time.sleep(1.0)
pa = clave('tecnica_paso_alto_hz')
si(st == 200 and pa is not None and 50 <= int(pa) <= 150 and bitacora_tiene(DUENO, 'Usar este paso alto'), 'elegir el tono y «Usar este paso alto» guarda el corte (tecnica_paso_alto_hz=%s)' % pa)
m = busca(ver('bocinas', 0, 'graves'), 'd', 'Recorte suave de agudos')
st, j = pon('bocinas', 'graves', m, 12)
si(st == 200 and espera('tecnica_recorte_agudos_hz', '12000') == '12000', 'el recorte suave de agudos se guarda (tecnica_recorte_agudos_hz=%s)' % clave('tecnica_recorte_agudos_hz'))
pon('bocinas', 'graves', busca(ver('bocinas', 0, 'graves'), 'd', 'Recorte suave de agudos'), 0)
pon('bocinas', 'graves', busca(ver('bocinas', 0, 'graves'), 'i', 'Usar este paso alto'), 0)
si(espera('tecnica_paso_alto', '0') == '0', 'y el paso alto queda apagado otra vez')
req(TD, '/sal', {'s': 'bocinas', 'h': 'graves'}, 'POST')

# ---------------------------------------------------------------- el encargado (T2): 403 en todo
time.sleep(1.0)
copia = lee('rocola_os.txt')
codigos = []
codigos.append(req(TE, '')[0])
codigos.append(req(TE, '/ver', {'s': 'billar', 'p': 0, 'h': 'tecnicas', 'fresco': 1})[0])
codigos.append(req(TE, '/pon', {'s': 'billar', 'p': 0, 'h': 'tecnicas', 't': filas['1'][0], 'f': filas['1'][1], 'n': filas['1'][2]['n'], 'v': 1}, 'POST')[0])
time.sleep(1.0)
codigos.append(req(TE, '/boton', {'s': 'bocinas', 'p': 0, 'h': 'tope', 't': 0, 'f': 1, 'b': 0, 'l': 'Tocar las ráfagas (40 s)', 'confirmo': 1}, 'POST')[0])
si(codigos == [403, 403, 403, 403], 'el teléfono de un encargado recibe 403 al ver, cambiar o tocar las técnicas (%s)' % codigos)
si(lee('rocola_os.txt') == copia, 'y no cambió nada en rocola_os.txt')

# (16-12-2026, el dueno: «solo el interruptor ese es lo que debes quitar») la pagina ya no muestra «Música desde la app de Spotify»
import urllib.request as _u
_pag = _u.urlopen(TD + '/', timeout=20).read().decode('utf-8', 'replace')
si('id="tSp" hidden style="display:none"' in _pag, 'la página del teléfono ya no muestra el interruptor «Música desde la app de Spotify»')

req(TD, '/cierra', None, 'POST')
print('%d bien y %d mal' % (nb, nm))
sys.exit(1 if nm else 0)
