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
#   (la 57) las tecnicas 9, 10 y 11 piden su medida con un boton «Medir…»; la papelera se vacia desde el telefono (con la misma pregunta); «Corregir las bocinas con el
#   celular…» se hace desde el telefono (subir, leer y olvidar las grabaciones); la pagina trae el recorrido con las 12 mesas y los dos banos.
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
    ('G', 'Golpes sueltos', 'golpes_sueltos', True),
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

# (la 57) las que necesitan una medida la piden: un aviso «Falta medir…» y su boton «Medir…», que abre la hoja de Bocinas desde aqui mismo
for falta, boton, hoja in [('Falta medir el retraso', 'Medir el retraso', 'retardo'), ('Falta medir el tope', 'Medir el tope', 'tope'), ('Falta medir el grave', 'Medir los graves', 'graves')]:
    si(falta in textos(a), '(la 57) sin medir, la hoja dice «%s…»' % falta)
    mb = boton_de(a, boton)
    si(mb is not None and not mb[3]['fuera'] and not mb[3]['g'], '(la 57) y trae el botón «%s…» que se puede tocar (%s)' % (boton, mb[3] if mb else None))
    st, j = toca('billar', H, mb) if mb else (0, {})
    si(st == 200 and j.get('aj', {}).get('abre') == hoja, '(la 57) «%s…» abre la hoja «%s» (%s %s)' % (boton, hoja, st, j.get('aj', {}).get('abre')))
    hh = ver('billar', 0, hoja)
    si(hh is not None and len(hh.get('t') or []) > 0, '(la 57) y la hoja «%s» se ve desde Billar (%s)' % (hoja, hh.get('titulo') if hh else None))
    req(TD, '/sal', {'s': 'billar', 'h': hoja}, 'POST')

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
   'sin el modo billar, la 1, 3, 4, 5, 9, 11 y los golpes sueltos salen en gris con «Solo con el Modo billar (Ctrl+F3 → Billar).»; la 10, 23 y 25 se pueden tocar (%s)' % grises)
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
antes = clave('nivel_lufs')
st, j = toca('bocinas', 'tope', b) if b else (0, {})
time.sleep(1.0)
tp = clave('tecnica_tope_dbfs')
si(st == 200 and tp is not None and -20 <= int(tp) <= -1 and bitacora_tiene(DUENO, 'Usar este tope'), '«Usar este tope» guarda el tope medido (tecnica_tope_dbfs=%s) y lo apunta' % tp)
pon('bocinas', 'tope', busca(ver('bocinas', 0, 'tope'), 'i', 'Usar el tope'), 0)
si(espera('tecnica_tope', '0') == '0', '«Usar el tope» se apaga desde el teléfono')
time.sleep(1.0)
si(int(clave('nivel_lufs') or -18) == int(antes or -18) and not clave('tecnica_tope_nivel_antes'), 'al apagar el tope el nivel vuelve a como estaba (antes %s, ahora %s)' % (antes, clave('nivel_lufs')))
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

# (la 57) con el retraso, el tope y el paso alto ya guardados (arriba se pusieron desde sus hojas), ninguna pide medir
time.sleep(1.0)
a = ver('billar', 0, H)
si('Falta medir' not in textos(a) and boton_de(a, 'Medir el retraso') is not None,
   '(la 57) con lo medido guardado ya no sale ningún «Falta medir…»; el botón «Medir…» se queda para volver a medir (%s)' % [x for x in textos(a).split(' | ') if 'Falta' in x])
req(TD, '/sal', {'s': 'billar', 'h': H}, 'POST')

# ---------------------------------------------------------------- (la 57) vaciar la papelera desde el telefono
import secrets
pap = os.path.join(D, 'papelera')
os.makedirs(pap, exist_ok=True)
pid = secrets.token_hex(8)
os.makedirs(os.path.join(pap, pid, 'c'))
open(os.path.join(pap, pid, 'c', 'basura.txt'), 'w').write('x' * 1000)
open(os.path.join(pap, pid, 'info.txt'), 'w').write('de=datos\nruta=basura.txt\ncuando=%d\nbytes=1000\n' % int(time.time() * 1000))
st, j = req(TD, '/papelera')
si(st == 200 and any(x['n'] == 'basura.txt' for x in j.get('aj', {}).get('papelera', [])), '(la 57) la papelera del teléfono ve lo que hay (%s)' % st)
st, j = req(TD, '/papelera/vacia', None, 'POST')
pq = j.get('aj', {}).get('pregunta') or {}
si(st == 200 and pq.get('t') == '¿Vaciar la papelera?' and 'No se puede deshacer' in pq.get('x', '') and pq.get('si') == 'Sí, vaciar',
   '(la 57) «Vaciar la papelera» primero PREGUNTA, con las mismas palabras de la rocola (%s %s)' % (st, pq))
si(os.path.isdir(os.path.join(pap, pid)), '(la 57) y sin confirmar no borra nada')
st, j = req(TE, '/papelera/vacia', {'confirmo': 1}, 'POST')
si(st == 403 and os.path.isdir(os.path.join(pap, pid)), '(la 57) el encargado no la puede vaciar (%s)' % st)
st, j = req(TD, '/papelera/vacia', {'confirmo': 1}, 'POST')
t0 = time.time()
while os.path.isdir(os.path.join(pap, pid)) and time.time() - t0 < 5:
    time.sleep(0.1)
si(st == 200 and not os.path.isdir(os.path.join(pap, pid)), '(la 57) al confirmar, la papelera se vacía (%s)' % st)
si(bitacora_tiene('papelera vaciada desde el teléfono'), '(la 57) y la bitácora dice que se vació desde el teléfono')
st, j = req(TD, '/papelera/vacia', None, 'POST')
si(st == 409 and 'vacía' in j.get('error', ''), '(la 57) vacía, dice que ya está vacía (%s %s)' % (st, j.get('error')))

# ---------------------------------------------------------------- (la 57) «Corregir las bocinas con el celular…» desde el celular
a = ver('billar')
b = boton_de(a, 'Corregir las bocinas con el celular') if a else None
si(b is not None and not b[3]['fuera'] and not b[3]['g'], '(la 57) Billar: «Corregir las bocinas con el celular…» ya no sale en gris (%s)' % (b[3] if b else None))
st, j = toca('billar', '', b) if b else (0, {})
si(st == 200 and j.get('aj', {}).get('abre') == 'bocinas', '(la 57) tocarlo abre su hoja (%s %s)' % (st, j.get('aj', {}).get('abre')))
hb = ver('billar', 0, 'bocinas')
si(hb is not None and hb.get('titulo') == 'Corregir las bocinas con el celular', '(la 57) la hoja sale con su título (%s)' % (hb.get('titulo') if hb else None))
tb = boton_de(hb, 'Tocar el barrido') if hb else None
st, j = toca('billar', 'bocinas', tb) if tb else (0, {})
pq = j.get('aj', {}).get('pregunta') or {}
si(st == 200 and 'perillas' in pq.get('x', '') + pq.get('t', ''), '(la 57) «Tocar el barrido» pide confirmar y recuerda las perillas (%s %s)' % (st, pq))

def sube(T, nombre, cuerpo):
    r = urllib.request.Request(T + '/api/bocinas/grabacion?nombre=' + urllib.parse.quote(nombre), method='POST', data=cuerpo)
    time.sleep(0.3)
    try:
        with urllib.request.urlopen(r, timeout=30) as f:
            return f.status, json.loads(f.read().decode())
    except urllib.error.HTTPError as e:
        try:
            return e.code, json.loads(e.read().decode())
        except Exception:
            return e.code, {}

import struct
pcm = bytes(48000 * 2 * 2)   # un segundo de silencio, 48 kHz, 2 canales
wav = b'RIFF' + struct.pack('<I', 36 + len(pcm)) + b'WAVEfmt ' + struct.pack('<IHHIIHH', 16, 1, 2, 48000, 48000 * 4, 4, 16) + b'data' + struct.pack('<I', len(pcm)) + pcm
CG = os.path.join(D, 'rocola_bocinas_grabaciones')
st, j = sube(TD, 'Grabación 1 (sala).wav', wav)
si(st == 200 and j.get('estado') == 'ok' and os.path.isfile(os.path.join(CG, j.get('nombre', '-'))), '(la 57) una grabación subida desde el celular queda en los datos (%s %s)' % (st, j))
si(j.get('nombre', '').startswith('01-') and '/' not in j.get('nombre', '') and ' ' not in j.get('nombre', ''), '(la 57) con un nombre limpio (%s)' % j.get('nombre'))
st, j = sube(TD, 'notas.txt', b'hola')
si(st == 415, '(la 57) lo que no es una grabación no se sube (%s)' % st)
st, j = sube(TE, 'g.wav', wav)
si(st == 403 and len(os.listdir(CG)) == 1, '(la 57) el encargado no puede subir grabaciones (%s)' % st)
hb = ver('billar', 0, 'bocinas')
lb = boton_de(hb, 'Leer del celular') if hb else None
si(lb is not None and lb[3]['t'] == 'Leer del celular (1)' and not lb[3]['g'] and not lb[3]['fuera'], '(la 57) la hoja ofrece «Leer del celular (1)» (%s)' % (lb[3] if lb else None))
st, j = toca('billar', 'bocinas', lb) if lb else (0, {})
t0 = time.time(); txt = ''
while time.time() - t0 < 30:
    time.sleep(0.5)
    hb = ver('billar', 0, 'bocinas')
    txt = textos(hb) if hb else ''
    if 'No sirve' in txt or 'Sirve:' in txt:
        break
si(st == 200 and 'No sirve: 01-' in txt, '(la 57) la lee y dice que un segundo de silencio no sirve (%s)' % txt[:160])
ob = boton_de(hb, 'Olvidar lo leído') if hb else None
st, j = toca('billar', 'bocinas', ob) if ob else (0, {})
time.sleep(0.5)
si(st == 200 and len(os.listdir(CG)) == 0, '(la 57) «Olvidar lo leído» borra también las grabaciones subidas (%s %s)' % (st, os.listdir(CG)))
req(TD, '/sal', {'s': 'billar', 'h': 'bocinas'}, 'POST')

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
# (la 57) la pagina trae lo nuevo y su JavaScript se puede leer (node --check, si hay node)
si('data-a="pap-vacia"' in _pag and 'api/bocinas/grabacion' in _pag and "'Baño de hombres'" in _pag and "'Baño de mujeres'" in _pag and 'k<=12' in _pag,
   '(la 57) la página trae «Vaciar la papelera», la subida de grabaciones y el recorrido con los dos baños')
import re, shutil, subprocess, tempfile
if shutil.which('node'):
    ok = True
    for k, js in enumerate(re.findall(r'<script>(.*?)</script>', _pag, re.S)):
        with tempfile.NamedTemporaryFile('w', suffix='.js', delete=False) as tf:
            tf.write(js)
        r = subprocess.run(['node', '--check', tf.name], capture_output=True, text=True)
        os.unlink(tf.name)
        if r.returncode != 0:
            ok = False
            print(r.stderr[:400])
    si(ok, '(la 57) el JavaScript de la página se lee sin errores (node --check)')

req(TD, '/cierra', None, 'POST')
print('%d bien y %d mal' % (nb, nm))
sys.exit(1 if nm else 0)
