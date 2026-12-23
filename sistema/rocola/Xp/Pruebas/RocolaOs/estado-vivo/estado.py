#!/usr/bin/env python3
# Ver prueba.sh. Usa la rocola de prueba de telefono59-nuevo/api.py.
import datetime, glob, os, signal, subprocess, sys, time
G = os.path.dirname(os.path.abspath(__file__))
ESC = os.environ.get('ESCENAS', ''); os.environ['ESCENAS'] = ''
sys.path.insert(0, os.path.join(G, '..', 'telefono59-nuevo'))
import api as A
FIN = '\r\n'
def ticks(t): return int((t - datetime.datetime(1, 1, 1)).total_seconds() * 10000000)
def musica(r): return sorted(m for m in glob.glob(r.d + '/musica/*/*.mp3') if 'Relámpago' not in m and 'Tono de Cuarenta' not in m)
def ruta(r): return os.path.join(r.d, 'rocola_estado.txt')
def lee(r):
    try: return open(ruta(r), encoding='utf-8', newline='').read()
    except OSError: return ''
def pon(r, texto, a=''):
    with open(ruta(r) + a, 'w', encoding='utf-8', newline='') as f: f.write(texto)
def texto(creditos, lineas, cuando=None, nuevo=False):
    l = ['ROCOLA-ESTADO v1'] + (['con_fin=1'] if nuevo else []) + ['ts=%d' % ticks(cuando or datetime.datetime.now()), 'creditos=%d' % creditos] + lineas + (['fin=1'] if nuevo else [])
    return FIN.join(l) + FIN
def dato(r, clave):
    for l in lee(r).splitlines():
        if l.startswith(clave + '='): return l.split('=', 1)[1]
def total(): p = A.estado().get('pedir') or {}; return len(p.get('cola', [])) + p.get('mas', 0)
def suena(): return bool((A.estado().get('suena') or {}).get('hay'))
def corta(r): r.cierra(signal.SIGKILL)
def hasta_hoy(): return (datetime.datetime.now() - datetime.timedelta(hours=7) + datetime.timedelta(days=1)).strftime('%Y-%m-%d 08:00')

def escena_cortado():
    print('== cortado (el archivo de creditos y fila partido a la mitad; el de la 58, entero)')
    r = A.Rocola('cortado', ajustes='telefono_pedir=1\r\n'); m = musica(r)
    cola = ['sonando=S|' + m[0]] + ['cola=S|' + x for x in m[1:5]]
    # el de la 58 (sin el renglon final): se lee igual
    pon(r, texto(13, cola))
    if not r.arranca(): return
    A.si('uno de la 58, sin renglon final: 13 creditos, suena y esperan 4', A.espera(lambda: A.creditos() == 13 and suena() and total() == 4, 40), (A.creditos(), total()))
    A.pon('Ruido de Fondo'); A.espera(lambda: total() == 5, 10); time.sleep(3)
    t = lee(r); corta(r)
    A.si('lo que se guarda ahora trae su renglon final', t.rstrip().endswith('fin=1') and t.startswith('ROCOLA-ESTADO v1' + FIN), t[-80:])
    # partido a media fila (a la mitad de un renglon): la copia manda
    entero = lee(r); lineas = entero.split(FIN); k = [i for i, l in enumerate(lineas) if l.startswith('cola=')]
    pon(r, entero, '.bak'); pon(r, FIN.join(lineas[:k[1]]) + FIN + lineas[k[1]][:len(lineas[k[1]]) // 2])
    n = len(k); c = A.creditos()
    if not r.arranca(): return
    A.si('partido a la mitad: 13 creditos y las %d en la fila (de la copia)' % n, A.espera(lambda: A.creditos() is not None and suena(), 40) and A.creditos() == 13 and total() >= n - 1, (A.creditos(), total(), n))
    A.si('y la bitacora lo dice', 'se lee la copia' in r.bitacora())
    corta(r)
    # partido y sin copia: lo que quedo, como siempre
    try: os.remove(ruta(r) + '.bak')
    except OSError: pass
    pon(r, FIN.join(entero.split(FIN)[:k[1]]) + FIN)
    if not r.arranca(): return
    A.si('partido y sin copia: lo que quedo (13 creditos y suena)', A.espera(lambda: suena(), 40) and A.creditos() == 13, (A.creditos(), total()))
    r.cierra()

def escena_hora():
    print('== hora (prende en 1970 con creditos, llega la hora de internet, otro corte de luz)')
    r = A.Rocola('hora', ajustes='telefono_pedir=1\r\n')
    salto = os.path.join(r.dir, 'salto.txt'); viejo = -int(time.time()) + 3600 * 12
    def reloj(s):
        with open(salto + '.n', 'w') as f: f.write('%d\n' % s)
        os.replace(salto + '.n', salto)
    reloj(viejo)
    r.extra = {'LD_PRELOAD': os.path.join(A.W, 'salto.so'), 'SALTO_RELOJ': salto}
    if not r.arranca('25:67,25.6:67'): return
    A.si('dos monedas con el reloj en 1970: 8 creditos y nada suena', A.espera(lambda: A.creditos() == 8, 50) and not suena(), A.creditos())
    time.sleep(3)
    en1970 = lee(r); ts = int(dato(r, 'ts') or 0)
    A.si('(lo guardado lleva fecha de 1970)', 0 < ts < ticks(datetime.datetime(1971, 1, 1)), ts)
    reloj(0); time.sleep(4)
    A.si('llega la hora: siguen los 8 creditos', A.creditos() == 8, A.creditos())
    A.si('y se guardan otra vez con la fecha buena', int(dato(r, 'ts') or 0) > ticks(datetime.datetime(2024, 1, 1)) and dato(r, 'creditos') == '8', (dato(r, 'ts'), dato(r, 'creditos')))
    corta(r)
    if not r.arranca(): return
    A.si('segundo corte de luz, ya con hora: 8 creditos', A.espera(lambda: A.creditos() == 8, 20), A.creditos())
    corta(r)
    # el corte llega antes que la hora: lo guardado quedo en 1970 y al volver ya hay hora
    pon(r, en1970); pon(r, en1970, '.bak')
    if not r.arranca(): return
    A.si('cortado en 1970 y de vuelta con hora: 8 creditos', A.espera(lambda: A.creditos() == 8, 20), A.creditos())
    corta(r)
    # lo de anoche de verdad si se descarta
    ayer = datetime.datetime.now() - datetime.timedelta(days=2)
    pon(r, texto(5, [], ayer)); pon(r, texto(5, [], ayer), '.bak')
    if not r.arranca(): return
    time.sleep(4)
    A.si('lo de hace dos dias, con su fecha buena: se descarta como siempre', A.creditos() == 0, A.creditos())
    r.cierra()

def escena_segura():
    print('== segura (abre SIN Rocola OS, como el arranque seguro: lo del celular y lo gratis no pasa por pagado)')
    r = A.Rocola('segura', ajustes='telefono_pedir=1\r\n'); m = musica(r)
    # una de cliente que ya no esta (S), una del celular que ya no esta (T), una gratis que no esta (N); suena una del celular y esperan T, N y S
    pon(r, texto(2, ['sonando=T|' + m[0], 'cola=S|/no/esta/s.mp3', 'cola=T|/no/esta/t.mp3', 'cola=N|/no/esta/n.mp3', 'cola=T|' + m[1], 'cola=N|' + m[2], 'cola=S|' + m[3]], nuevo=True))
    r.extra = {'ROCOLA_OS': '0'}
    env = dict(os.environ); env.pop('ROCOLA_OS', None)
    with open(os.path.join(r.dir, 'alsa.conf'), 'w') as f:
        f.write('pcm_type.reloj { lib "%s/alsa/libasound_module_pcm_reloj.so" }\npcm.reloj { type reloj  file "%s/sonado.raw"  registro "%s/registro.txt" }\n' % (A.W, r.dir, r.dir))
    env.update(ROCOLA_PANTALLA='fuera:1024x768', ROCOLA_DATOS=r.d, ROCOLA_RUN=r.run, ROCOLA_ALSA='reloj', ALSA_CONFIG_PATH='/usr/share/alsa/alsa.conf:%s/alsa.conf' % r.dir,
               ROCOLA_PULSA='25:67,37:16', ROCOLA_CAPTURA_SALE='0')   # (una moneda; despues SALTAR la del celular)
    r.salida = open(os.path.join(r.dir, 'salida.txt'), 'a')
    r.p = subprocess.Popen(A.RX, cwd=r.d, env=env, stdout=r.salida, stderr=r.salida)
    def tipos(): return ''.join(l.split('=')[1][0] for l in lee(r).splitlines() if l.startswith(('sonando=', 'cola=')))
    visto = ['']
    def llega(): visto[0] = visto[0] or (tipos() if dato(r, 'creditos') == '7' else ''); return visto[0]
    A.si('la moneda da 4: 2 + 1 (la de cliente que ya no esta) + 4 = 7', A.espera(llega, 60), (dato(r, 'creditos'), tipos()))
    A.si('al guardar sin Rocola OS, cada una conserva su letra (T T N S)', visto[0] == 'TTNS', visto[0])
    A.si('saltar la del celular: sigue la otra y no devuelve credito', A.espera(lambda: tipos() == 'TNS', 25) and dato(r, 'creditos') == '7', (tipos(), dato(r, 'creditos')))
    A.si('sin Rocola OS el archivo es el de XP (sin renglones de mas)', 'fin=1' not in lee(r), lee(r)[:60])
    r.cierra(signal.SIGKILL)

def escena_lugar():
    print('== lugar (con el infinito encendido, la que se pide va siguiente: «lugar 1», no 2)')
    r = A.Rocola('lugar', ajustes='telefono_pedir=1\r\ninfinito_on=1\r\n', extra={'ROCOLA_INF_MIN_SEG': '5'})
    if not r.arranca(): return
    # (las canciones son de 25 s: el infinito siempre tiene ya la siguiente en la fila)
    def lista(): c = A.c59(); return len(c.get('fila', [])) == 1 and c['fila'][0]['por'] not in ('moneda', 'celular') and c.get('resta', 0) > 14
    A.si('suena una del infinito y ya espera otra suya', A.espera(lista, 150), A.c59().get('fila'))
    resta = A.c59().get('resta')
    s, j = A.pon('Mirando la Luna')
    A.si('al pedirla con %s s por delante: lugar 1' % resta, s == 200 and j.get('lugar') == 1, (s, j.get('lugar'), j.get('min'), j.get('error')))
    f = A.fila()
    A.si('y en la fila queda sola, de primera', len(f) == 1 and f[0]['por'] == 'celular', f)
    r.cierra()

def escena_repite():
    print('== repite (la lista del dueno llena, 80, con «Repetir la lista»: caben ademas las de los invitados)')
    r = A.Rocola('repite', ajustes='telefono_pedir=1\r\nfiesta_hasta=%s\r\nfiesta_libre=1\r\nfiesta_inf=0\r\n' % hasta_hoy()); m = musica(r)
    pon(r, texto(0, ['sonando=T|' + m[0]] + ['cola=T|' + m[1 + i % (len(m) - 1)] for i in range(80)]))
    open(os.path.join(r.run, 'rocola-fiesta-viva'), 'w').write('1\n'); open(os.path.join(r.run, 'rocola-c59-modos'), 'w').write('0 1\n')
    sin = lambda b: ','.join('%g:%s' % (b + x, k) for x, k in [(0, '39'), (1.0, '13'), (2.5, '13'), (3.5, '40'), (4.0, '13'), (5.0, '27'), (5.6, '39'), (6.6, '13'), (8.0, '13')])
    if not r.arranca(sin(22) + ',' + sin(34)): return
    A.si('fiesta con canciones libres, «Repetir la lista» y 80 en la fila', A.espera(lambda: A.c59().get('repetir') == 1 and (A.c59().get('fiesta') or {}).get('libre') == 1 and total() >= 79, 30), (A.c59().get('repetir'), total()))
    por = lambda q: sum(1 for x in A.fila() if x['por'] == q)
    A.si('los invitados ponen con VERDE: entran al menos 2 (las demas ya estan en la fila y solo avisan)', A.espera(lambda: por('nada') >= 2, 45), (por('celular'), por('nada'), total()))
    A.si('el celular del dueno las ensena todas (%d)' % total(), len(A.fila()) == total() and (A.estado()['pedir'].get('mas') or 0) == 0, (len(A.fila()), total()))
    s, j = A.pon('Sin Portada')
    A.si('lo que pone el dueno sigue topado en 80', s == 409, (s, j.get('error'), por('celular')))
    f = A.fila(); n = por('celular')
    A.pide('POST', 'api/c59/quita-varias', ids=str(f[5]['id'])); time.sleep(1.5); t = total()
    # tres canciones completas (25 s cada una): la lista no pierde ninguna
    n = por('celular'); libres = por('nada'); b0 = r.bitacora().count('repetir: «')
    A.espera(lambda: r.bitacora().count('repetir: «') >= b0 + 3, 100)
    A.si('al acabar 3 mas cada una vuelve al final: %d de la lista y %d libres, igual que antes' % (n, libres), r.bitacora().count('repetir: «') >= b0 + 3 and abs(por('celular') - n) <= 1 and por('nada') == libres, (n, por('celular'), libres, por('nada'), r.bitacora().count('repetir: «') - b0))
    r.cierra()

def escena_repitecorte():
    print('== repitecorte (se va la luz con «Repetir la lista» encendido y mas de 80 en la fila)')
    r = A.Rocola('repitecorte', ajustes='telefono_pedir=1\r\nfiesta_hasta=%s\r\nfiesta_libre=1\r\nfiesta_inf=0\r\n' % hasta_hoy()); m = musica(r)
    pon(r, texto(3, ['sonando=T|' + m[0]] + ['cola=T|' + m[1 + i % (len(m) - 1)] for i in range(70)] + ['cola=N|' + m[1 + i % (len(m) - 1)] for i in range(20)]))
    def sinluz():
        corta(r)
        for x in glob.glob(r.run + '/*') + glob.glob(r.run + '/.*'):
            if os.path.isfile(x): os.remove(x)   # (/run es memoria: tras un corte viene vacio)
    rep = lambda: A.c59().get('repetir')
    if not r.arranca(): return
    A.si('90 en la fila y sin repetir', A.espera(lambda: suena() and total() >= 88, 40) and rep() == 0, (rep(), total()))
    s, j = A.pide('POST', 'api/c59/repetir', modo='1'); time.sleep(2)
    A.si('se enciende desde el celular y queda guardado con la fila', s == 200 and dato(r, 'repetir') == '1' and lee(r).rstrip().endswith('fin=1'), (s, dato(r, 'repetir')))
    n = total(); sinluz()
    if not r.arranca(): return
    A.si('tras el corte: 3 creditos, la fila entera y «Repetir la lista» sigue', A.espera(lambda: suena() and total() >= n - 1 and rep() == 1, 40) and A.creditos() == 3, (A.creditos(), total(), n, rep()))
    A.si('y la bitacora lo dice', 'sigue «Repetir la lista»' in r.bitacora())
    s, j = A.pide('POST', 'api/c59/repetir', modo='0'); time.sleep(2); sinluz()
    if not r.arranca(): return
    A.si('apagado y otro corte: no se enciende solo', A.espera(lambda: suena() and total() >= n - 2, 40) and rep() == 0 and dato(r, 'repetir') is None, (rep(), dato(r, 'repetir'), total()))
    # encendido, y la rocola solo se reabre (con /run): manda lo de /run
    A.pide('POST', 'api/c59/repetir', modo='1'); time.sleep(2); corta(r); open(os.path.join(r.run, 'rocola-c59-modos'), 'w').write('0 0\n')
    if not r.arranca(): return
    A.si('reabierta sin corte: manda lo de /run', A.espera(lambda: suena() and total() >= n - 3, 40) and rep() == 0, (rep(), total()))
    r.cierra()

if __name__ == '__main__':
    for e in ESC.split() or ['cortado', 'hora', 'segura', 'lugar', 'repite', 'repitecorte']:
        try: globals()['escena_' + e]()
        except Exception as ex:
            import traceback; traceback.print_exc(); A.si('la escena %s termina' % e, False, ex)
        for v in A.vivas: v.cierra(signal.SIGKILL)
    print('\n%d bien, %d mal' % (A.bien, A.mal))
    sys.exit(1 if A.mal else 0)
