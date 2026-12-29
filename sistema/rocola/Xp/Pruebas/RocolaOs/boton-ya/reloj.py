#!/usr/bin/env python3
# reloj.py [TECLAS] : LA CUENTA CON RELOJ VIRTUAL del boton un cuadro antes (sin el ruido de la maquina): el bucle de la pantalla, el barrido, la tarjeta y
# el guardia, con las mismas reglas que RocolaOs/RocolaOs.BotonYa.cs. Tres programas con las mismas teclas:
#   66      = boton_ya=0            sin     = rehacer siempre, sin guardia (lo primero que se hizo en la 67)            ahora   = con guardia y con el costo de cada tecla
import math, random, sys
P = 16.661; MARGEN = 5.0; DIBUJO_MIN = 12.0; MEMORIA = .98   # (periodo; las tres ultimas, como en el programa)

def teclas(forma, entre, n, semilla):
    r = random.Random(semilla); t = 500.0; l = []
    for _ in range(n):
        t += r.uniform(*entre); k = 39; u = r.random()
        if forma == 'ligeras': at = r.uniform(0, 3); di = r.uniform(2, 5)
        elif forma == 'clases':   # flechas y, una de cada cinco, abrir un disco
            if u < .2: k = 13; at = r.uniform(3, 12) if r.random() < .75 else r.uniform(20, 60); di = r.uniform(16, 25)
            else: at = r.uniform(.5, 3.5); di = r.uniform(2, 7)
        else:                     # revueltas: cualquiera puede tardar
            at = r.uniform(.5, 5.5) if u < .8 else r.uniform(8, 30) if u < .95 else r.uniform(20, 74); di = r.uniform(2, 7) if r.random() < .7 else r.uniform(7, 15)
        l.append((t, at, di, k))
    return l

def corre(prog, ks, semilla):
    rt = random.Random(semilla + 1); rg = random.Random(semilla + 2); fin = ks[-1][0] + 500; n = len(ks); rehacer = prog != '66'
    e = dict(t=0., pend=None, listo=None, ult=0., vela=False, guardia=0); vistos = []   # cuadro = (cuando lo acaba la tarjeta, teclas que lleva, hora de lo que se mueve)
    ki = 0; prox = 0.; gpu = 0.; rehaz = False; hora = 0.; nueva = 0.; ats = 0; tras = False; tecla = -1; costo = {}; rehechos = 0
    def recoge(x):
        if e['pend'] and e['pend'][0] <= x: e['ult'] = e['pend'][0]; vistos.append((e['pend'][0], e['pend'][1][1], e['pend'][1][2])); e['pend'] = None
        return e['pend'] is None
    def pide(q, x): e['pend'] = (math.ceil((max(x, q[0]) + .3) / P) * P, q)
    def ocupado(x):   # el hilo de la pantalla ocupado hasta x: el guardia puede mandar el listo
        if prog == 'ahora' and e['vela'] and e['listo']:
            base = e['pend'][0] if e['pend'] else e['ult']; s = max(base + P - MARGEN + rg.uniform(0, .3), e['t'], base + .05)
            if s <= x: recoge(s); pide(e['listo'], s); e['listo'] = None; e['vela'] = False; e['guardia'] += 1
        e['t'] = x
    def espera_barrido():
        if e['pend']: e['t'] = max(e['t'], e['pend'][0] + .05); recoge(e['t'])
    while e['t'] < fin:
        while ki < n and ks[ki][0] <= e['t']:
            _, at, di, k = ks[ki]; ki += 1; nueva = max(nueva, di); ats = ki; rehaz = True
            if tecla < 0 or costo.get(k, 0) > costo.get(tecla, 0): tecla = k
            ocupado(e['t'] + at)
        rehace = False
        if rehacer and e['listo']:
            hay = rehaz; rehaz = False
            if hay:
                recoge(e['t']); queda = (e['pend'][0] if e['pend'] else e['ult']) + P - e['t']
                rehace = prog == 'sin' or queda > max(DIBUJO_MIN, costo.get(tecla, 0)) + MARGEN
            if not rehace: espera_barrido(); pide(e['listo'], e['t']); e['listo'] = None; continue
            rehechos += 1
        if not rehace:
            rehaz = False
            if e['t'] + .6 < prox: e['t'] = min(prox, max(ks[ki][0] if ki < n else 1e18, e['t'] + .02)); continue
            antes = hora; hora = e['t']; recoge(e['t'])
            if tras and prog == 'ahora' and e['t'] - e['ult'] < P: hora = max(antes, e['ult'] + .05)
            prox += 15
            if prox < e['t']: prox = e['t'] + 15
        d = nueva or 2.; nueva = 0.; ocupado(e['t'] + d); tras = rehace
        if tecla >= 0: costo[tecla] = max(d, costo.get(tecla, 0) * MEMORIA); tecla = -1
        gpu = max(gpu, e['t']) + max(1.5, rt.gauss(3.2, .8)); q = (gpu, ats, hora); sustituye = e['listo'] is not None; e['listo'] = None
        if rehacer and not sustituye and e['ult'] > 0 and not recoge(e['t']):
            nk = ks[ki][0] if ki < n else 1e18
            if nk < e['pend'][0]: e['listo'] = q; e['vela'] = True; e['t'] = max(e['t'], nk) + .02; continue
        espera_barrido(); pide(q, e['t'])
    lat = []; k = rep = des = may = 0; an = None
    for v, a, h in vistos:
        while k < a: lat.append(v - ks[k][0]); k += 1
        if an:
            x = round((v - an[0]) / P) - 1
            if x > 0: rep += x; may = max(may, x)
            if abs((h - an[1]) - (v - an[0])) > 8: des += 1
        an = (v, h)
    lat.sort(); L = len(lat); pc = lambda p: lat[min(L - 1, int(p * L))]
    return dict(p50=pc(.5), p95=pc(.95), p99=pc(.99), max=lat[-1], rep=rep * 1000 / L, des=des * 1000 / L, may=may, rehechos=rehechos, guardia=e['guardia'])

n = int(sys.argv[1]) if len(sys.argv) > 1 else 20000; mal = 0
for forma in ('ligeras', 'clases', 'revueltas'):
    for entre in ((120, 700), (8, 60)):
        ks = teclas(forma, entre, n, 3); print('== teclas %s, cada %d a %d ms' % (forma, *entre)); r = {}
        for prog in ('66', 'sin', 'ahora'):
            x = r[prog] = corre(prog, ks, 3)
            print('  %-6s de la tecla a verla: p50 %.1f p95 %.1f p99 %.1f max %.1f ms | por mil teclas: barridos repetidos %.1f (el hueco mayor %d), pasos desiguales %.1f | rehechos %d, del guardia %d' % (prog, x['p50'], x['p95'], x['p99'], x['max'], x['rep'], x['may'], x['des'], x['rehechos'], x['guardia']))
        ok = r['ahora']['p50'] < r['66']['p50'] and all(r['ahora'][c] <= r['66'][c] + .5 for c in ('p95', 'p99', 'rep')) and r['ahora']['rep'] + r['ahora']['des'] <= r['66']['rep'] + r['66']['des'] + .5
        print('  ' + ('BIEN' if ok else 'MAL') + '  ahora no repite mas barridos ni tarda mas que la 66'); mal += not ok
sys.exit(1 if mal else 0)
