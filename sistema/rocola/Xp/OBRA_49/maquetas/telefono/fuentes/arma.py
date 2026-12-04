#!/usr/bin/env python3
"""Arma las capturas con lo dibujado encima: python3 arma.py CAPTURAS_DIR DESTINO
Convierte los PNG a JPEG 85, hace el QR de mentira y rellena los bloques <!--B nombre-->...<!--/B--> de index.html.
Todo lo dibujado es HTML sobre la captura; las medidas son pixeles de la captura de 1024x768 (--u = ancho/1024)."""
import sys, os, re, random
from PIL import Image
cap, dest = sys.argv[1], sys.argv[2]
for n in ['ventana-spotify', 'reposo', 'pared']:
    Image.open(f'{cap}/{n}.png').convert('RGB').save(f'{dest}/{n}.jpg', quality=85)

# QR de mentira: tres esquinas y cuadritos al azar (no se puede leer)
random.seed(49); N = 25; c = []
def finder(x, y):
    for i in range(7):
        for j in range(7):
            if i in (0, 6) or j in (0, 6) or (2 <= i <= 4 and 2 <= j <= 4): c.append((x + i, y + j))
for x, y in ((0, 0), (N - 7, 0), (0, N - 7)): finder(x, y)
for i in range(N):
    for j in range(N):
        if (i < 8 and j < 8) or (i >= N - 8 and j < 8) or (i < 8 and j >= N - 8): continue
        if random.random() < .48: c.append((i, j))
svg = f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="-1 -1 {N + 2} {N + 2}"><rect x="-1" y="-1" width="{N + 2}" height="{N + 2}" fill="#fff"/>' + ''.join(f'<rect x="{i}" y="{j}" width="1.02" height="1.02" fill="#000"/>' for i, j in c) + '</svg>'
open(f'{dest}/qr-de-mentira.svg', 'w').write(svg)

def u(v): return f'calc({v}*var(--u))'
def o(x, y, w=None, h=None, txt='', fs=13, color='#e6ebf5', bg=None, bd=None, rad=0, weight=400, extra=''):
    st = f'left:{u(x)};top:{u(y)};font-size:{u(fs)};color:{color};font-weight:{weight};'
    if w is not None: st += f'width:{u(w)};'
    if h is not None: st += f'height:{u(h)};'
    if bg: st += f'background:{bg};'
    if bd: st += f'border:{u(1)} solid {bd};'
    if rad: st += f'border-radius:{u(rad)};'
    return f'<div class="o" style="{st}{extra}">{txt}</div>'
def base(img, alt, inner, maxw=None):
    ms = f' style="max-width:{maxw}px;margin:auto"' if maxw else ' style="margin:8px 0"'
    return f'<div class="cap"{ms}><img src="{img}" alt="{alt}"><div class="o" style="inset:0;--u:calc(100cqw/1024)">{inner}</div></div>'
PAN, CARD, BORDE = '#0b0e20', '#161c38', '#1e2648'
def card(x, y, w, h, tit, dot='#7ee0a0'):
    return (o(x, y, w, h, bg=CARD, bd=BORDE, rad=12) + o(x + 16, y + 11, 14, 14, bg=dot, rad=2, extra=f'width:{u(3)};height:{u(14)};') +
            o(x + 30, y + 8, 300, 20, tit, 14, '#f0f3fa', weight=700, extra='letter-spacing:.02em;'))
# ---- 1. la ventana
v = o(32, 85, 168, 395, bg='#080b1a') + o(201, 36, 792, 674, bg=PAN)
cols = [('Sonido', '#7ee0a0'), ('Bocinas', '#ffc46b'), ('Billar', '#78bef2'), ('Spotify', '#7ee0a0'), ('Teléfono', '#7ee0a0'), ('Cielo', '#6fd6d6'), ('Pantalla', '#b69cff'), ('Equipo', '#ff96be'), ('Archivos', '#ffc46b')]
for k, (n, d) in enumerate(cols):
    cy = 108 + 43 * k; sel = n == 'Teléfono'
    if sel: v += o(42, cy - 19, 148, 38, bg='#1c3e68', bd='#cdd5de', rad=9)
    v += o(52, cy - 8, 3, 16, bg=d, rad=2) + o(74, cy - 11, 120, 22, n, 15, '#e6ebf5' if sel else '#8e96b0', weight=700)
v += o(224, 40, 500, 30, 'Teléfono', 21, '#fff', weight=700) + o(224, 72, 740, 20, 'Enlaza tu teléfono para controlar la rocola desde la red del bar.', 13.5, '#98a1bd')
v += card(220, 103, 365, 232, 'ENLAZAR UN TELÉFONO NUEVO')
v += '<img class="o" src="qr-de-mentira.svg" alt="QR de mentira" style="left:%s;top:%s;width:%s;height:%s;border-radius:%s">' % (u(238), u(144), u(150), u(150), u(4))
v += o(404, 146, 168, 120, 'Abre la cámara de tu teléfono y apunta aquí. Tu teléfono debe estar en el WiFi del bar.', 12.5, '#cfd6ea')
v += o(404, 232, 168, 60, 'El QR cambia solo cada 10 minutos.', 11.5, '#98a1bd')
v += o(238, 302, 330, 20, 'QR de mentira, solo para la maqueta', 11, '#ffc46b')
v += card(220, 350, 365, 150, 'LA ROCOLA EN LA RED', '#78bef2')
v += o(238, 388, 335, 40, 'Dirección: <b>192.168.1.50</b> · puerto 8080', 13, '#e6ebf5') + o(238, 412, 335, 40, 'Si el router le cambia la dirección, el icono del teléfono deja de funcionar. Pídele al router que siempre le dé la misma.', 11.5, '#98a1bd')
v += o(238, 462, 330, 28, 'Ver los pasos para fijar la dirección…', 12.5, '#fff', bg='#28305a', bd='#3a4a7a', rad=8, weight=700, extra='text-align:center;line-height:%s;' % u(26))
v += card(603, 103, 368, 215, 'TELÉFONOS ENLAZADOS')
for k, (nom, des, ult) in enumerate((('Mi teléfono', 'enlazado el 4 dic 2026', 'visto hoy a las 22:14'), ('Teléfono de Ana', 'enlazado el 12 nov 2026', 'visto hace 3 días'))):
    y = 140 + 62 * k
    v += o(622, y, 230, 22, nom, 14, '#fff', weight=700) + o(622, y + 22, 235, 34, des + '<br>' + ult, 11.5, '#98a1bd')
    v += o(870, y + 6, 82, 28, 'Quitar', 12.5, '#ffb0b0', bg='#3a1a24', bd='#7a2a3a', rad=8, weight=700, extra='text-align:center;line-height:%s;' % u(26))
v += card(603, 333, 368, 170, 'MÚSICA DESDE LA APP DE SPOTIFY', '#ffc46b')
v += o(622, 372, 330, 22, '<span style="color:#98a1bd">●</span> Apagada', 14, '#fff', weight=700)
v += o(622, 396, 335, 50, 'Solo un teléfono enlazado puede encenderla. Se apaga sola cada vez que se reinicia la rocola.', 12, '#98a1bd')
v += o(622, 452, 150, 28, 'Apagar ahora', 12.5, '#6b7390', bg='#12172e', bd=BORDE, rad=8, weight=700, extra='text-align:center;line-height:%s;' % u(26))
v += o(36, 6, 300, 22, 'Rocola · Ajustes · Teléfono', 15, '#fff', bg='rgb(0,77,225)', weight=700, extra='line-height:%s;' % u(22))   # (la captura es la de Spotify)
v += o(36, 714, 790, 48, 'Dibujado sobre la ventana real. Con un teléfono enlazado y la música encendida, aquí diría «Encendida desde Mi teléfono hace 12 min» y el botón «Apagar ahora» se pondría activo.', 12.5, '#ffc46b', bg=PAN, extra='padding-top:%s;box-sizing:border-box;' % u(4))
blocks = {'cap1': base('ventana-spotify.jpg', 'Ctrl+F3 con la sección Teléfono dibujada', v)}

# ---- 2. lo que ve el cliente (Ahora suena)
r = o(214, 660, 205, 26, '★ Puesta por la casa', 14, '#1d1400', bg='#ffc46b', rad=13, weight=700, extra='text-align:center;line-height:%s;' % u(26))
r += o(560, 560, 440, 22, '', 1)
r += o(740, 14, 270, 30, 'Música de la casa · encendida', 13.5, '#ffe3b0', bg='rgba(15,20,45,.78)', bd='#7a5a1a', rad=15, weight=700, extra='text-align:center;line-height:%s;' % u(28))
blocks['cap2'] = base('reposo.jpg', 'Ahora suena con la marquita de la casa', r, 760)

# ---- 3. las tres opciones sobre la pared
def pastilla_cola(n):
    return (o(585, 676, 196, 36, bg='#1b2a55', bd='#4a64aa', rad=18) + o(600, 682, 90, 24, 'En cola', 15, '#9ec0ff', weight=700) + o(672, 676, 30, 30, str(n), 22, '#9ec0ff', weight=700) +
            ''.join(o(710 + 24 * i, 684, 20, 20, bg='#9ec0ff' if i < n else 'transparent', bd='#4a64aa', rad=5) for i in range(3)))
tapa = o(96, 640, 480, 74, bg='#101a4a')
casa = tapa + o(100, 672, 440, 40, 'Hotel California', 29, '#7ee0a0', weight=700, extra='text-shadow:0 0 6px #000;') + o(104, 650, 220, 22, '★ Puesta por la casa', 13, '#1d1400', bg='#ffc46b', rad=11, weight=700, extra='text-align:center;line-height:%s;' % u(22))
A = casa + pastilla_cola(1) + o(250, 330, 520, 70, '<b>Tu canción va a sonar en cuanto acabe esta.</b>', 20, '#fff', bg='rgba(15,20,45,.85)', bd='#4a64aa', rad=14, extra='text-align:center;padding-top:%s;box-sizing:border-box;' % u(18))
B = casa + o(790, 676, 220, 34, 'Inserta una moneda', 14.5, '#fff', bg='#3a3f58', rad=17, extra='text-align:center;line-height:%s;' % u(34)) + o(150, 300, 724, 110, '<b style="font-size:%s">Música de la casa</b><br>Por ahora no se puede pedir. Si metes una moneda queda como crédito para después.' % u(26), 17, '#fff', bg='rgba(15,20,45,.9)', bd='#ffc46b', rad=14, extra='text-align:center;padding-top:%s;box-sizing:border-box;' % u(16))
C = (tapa + o(100, 672, 440, 40, 'La Chona', 29, '#7ee0a0', weight=700, extra='text-shadow:0 0 6px #000;') + pastilla_cola(0) +
     o(250, 330, 520, 70, '<b>▶ Suena la pedida de un cliente</b>', 20, '#fff', bg='rgba(15,20,45,.85)', bd='#4a64aa', rad=14, extra='text-align:center;padding-top:%s;box-sizing:border-box;' % u(18)) +
     o(250, 410, 520, 30, 'La música de la casa espera: Hotel California quedó en pausa', 14, '#ffe3b0', extra='text-align:center;'))
for k, inner in (('capA', A), ('capB', B), ('capC', C)):
    blocks[k] = base('pared.jpg', 'Opción ' + k[-1], inner)

p = f'{dest}/index.html'; s = open(p).read()
for k, h in blocks.items():
    s = re.sub(r'<!--B %s-->.*?<!--/B-->' % k, lambda m: f'<!--B {k}-->{h}<!--/B-->', s, flags=re.S)
open(p, 'w').write(s)
print('listo')
