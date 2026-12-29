import os, re, shutil, signal, subprocess, sys, time
G = os.path.dirname(os.path.abspath(__file__)); W = os.environ['W']; RX = os.environ['RX'].split(' ')
mal = 0; bien = 0
def si(que, v, visto=''):
    global mal, bien
    if v: bien += 1; print('BIEN  ' + que, flush=True)
    else: mal += 1; print('MAL   %s  %s' % (que, visto), flush=True)
def espera(cond, seg):
    fin = time.time() + seg
    while time.time() < fin:
        if cond(): return True
        time.sleep(0.2)
    return cond()
def lee(f):
    try: return open(f, encoding='utf-8', errors='replace').read()
    except OSError: return ''

class Rocola:
    def __init__(s, nom, carpetas=3, ajustes='spotify=0\r\n'):
        s.o = os.path.join(W, nom); s.d = s.o + '/datos'; s.disco = s.o + '/disco'; s.run = s.o + '/run'; s.p = None
        for c in (s.d + '/musica', s.disco + '/ia-xp', s.disco + '/catalogo', s.run): os.makedirs(c)
        for i in range(1, carpetas + 1):
            os.makedirs(s.carpeta(i))
            subprocess.check_call(['ffmpeg', '-hide_banner', '-loglevel', 'error', '-y', '-f', 'lavfi', '-i', 'sine=frequency=%d:duration=60' % (300 + i * 100), '-ac', '2',
                                   '-b:a', '64k', '-metadata', 'title=Etiqueta %d' % i, '-metadata', 'artist=Artista %d' % i, s.cancion(i)], stdin=subprocess.DEVNULL)
        open(s.d + '/rocola_os.txt', 'w', newline='').write('diagnostico=1\r\n' + ajustes)
        open(s.d + '/rocola_teclas.txt', 'w', newline='').write('arriba=38\r\nabajo=40\r\nizquierda=37\r\nderecha=39\r\nponer=13\r\nregresar=27\r\nmoneda=67\r\nsaltar=16\r\n')
    def carpeta(s, i): return s.d + '/musica/Grupo %d - Disco %d' % (i, i)
    def cancion(s, i): return s.carpeta(i) + '/0%d Cancion %d.mp3' % (i, i)
    def bitacora(s): return lee(s.d + '/rocola_os_bitacora.txt')[s.desde:]
    def estado(s): return lee(s.d + '/rocola_estado.txt')
    def abre(s, **env):
        s.desde = len(lee(s.d + '/rocola_os_bitacora.txt'))
        e = dict(os.environ, ROCOLA_OS='1', ROCOLA_DATOS=s.d, ROCOLA_RUN=s.run, ROCOLA_DISCO=s.disco, ROCOLA_IA_DATOS=s.disco + '/ia-xp', ROCOLA_ALSA='null',
                 ROCOLA_PANTALLA='fuera:1024x768', ROCOLA_CLIMA_API='http://127.0.0.1:7', ROCOLA_METAR_API='http://127.0.0.1:7', ROCOLA_LUGAR_API='http://127.0.0.1:7/l',
                 ROCOLA_LETRA_API='http://127.0.0.1:7', ROCOLA_CATALOGO_URL='http://127.0.0.1:7', ROCOLA_PORTADAS_CATALOGO='http://127.0.0.1:7', ROCOLA_RED_PRUEBA='127.0.0.1:7')
        e.update(env)
        s.t0 = time.time(); s.p = subprocess.Popen(RX, env=e, stdout=open(s.o + '/salida.txt', 'a'), stderr=subprocess.STDOUT)
        return s
    def cierra(s):
        if s.p is None: return
        s.p.send_signal(signal.SIGUSR1)
        try: s.p.wait(30)
        except subprocess.TimeoutExpired: s.p.kill(); s.p.wait()
        s.p = None
    def hasta(s, texto, seg=60): return espera(lambda: texto in s.bitacora(), seg)
    def primera(s, **env):   # la primera lectura: arma la biblioteca y guarda las fechas
        s.abre(**env); ok = espera(lambda: os.path.exists(s.d + '/rocola_biblioteca.txt') and 'biblioteca' in lee(s.d + '/rocola_os_bitacora.txt') + lee(s.d + '/rocola_biblioteca.txt'), 60)
        s.hasta('el indice del buscador nuevo', 60); time.sleep(1); s.cierra(); return ok
    def pedir_estado(s, sonando, cola=(), creditos=3):
        ts = 621355968000000000 + int((time.time() + time.localtime().tm_gmtoff) * 1e7)
        t = 'ROCOLA-ESTADO v1\r\ncon_fin=1\r\nts=%d\r\ncreditos=%d\r\nsonando=S|%s\r\n%sfin=1\r\n' % (ts, creditos, sonando, ''.join('cola=S|%s\r\n' % c for c in cola))
        open(s.d + '/rocola_estado.txt', 'w', newline='').write(t)
        for x in ('.bak', '.tmp'):
            if os.path.exists(s.d + '/rocola_estado.txt' + x): os.remove(s.d + '/rocola_estado.txt' + x)

PUBLICA_YA = 'la biblioteca se publica ya'

def vacia():
    print('== vacia: otra carpeta de musica sin archivos y un archivo con fecha 1601 no apagan lo de publicar antes')
    r = Rocola('vacia'); extra = r.o + '/otra-musica'; os.makedirs(extra)
    open(r.d + '/rocola_config.txt', 'w', newline='').write('dir=%s\r\n' % extra)
    viejo = r.carpeta(2) + '/leeme.txt'; open(viejo, 'w').write('x'); os.utime(viejo, ns=(-11644473600 * 10**9,) * 2)
    r.primera()
    si('se guardan las fechas (con la carpeta vacia)', extra in lee(r.d + '/rocola_carpetas68.txt'), r.bitacora()[-600:])
    r.abre(); ok = r.hasta(PUBLICA_YA); r.hasta('comprobada de fondo'); r.cierra()
    si('el segundo arranque publica antes de comprobar', ok, r.bitacora()[-600:])
    si('y la comprobacion dice que vale', 'la biblioteca publicada vale:' in r.bitacora())
    os.remove(r.d + '/rocola_carpetas68.txt'); r.abre(); r.hasta('guardadas las fechas'); r.cierra()
    si('sin las fechas, se dice en la bitacora por que no se publica antes', 'no hay fechas de carpetas guardadas' in r.bitacora(), r.bitacora()[-600:])

def renombrada():
    print('== renombrada: renombrar y reponer la fecha de la carpeta se ve; reescribir en su sitio no relee')
    r = Rocola('renombrada'); r.primera()
    with open(r.cancion(1), 'ab') as f: f.write(b'\0' * 100)
    r.abre(); r.hasta('comprobada de fondo'); r.cierra()
    si('reescrita en su sitio: vale, son los mismos nombres', 'son los mismos nombres' in r.bitacora(), r.bitacora()[-600:])
    st = os.stat(r.carpeta(1)); nueva = r.carpeta(1) + '/09 Renombrada.mp3'
    os.rename(r.cancion(1), nueva); os.utime(r.carpeta(1), ns=(st.st_atime_ns, st.st_mtime_ns))
    r.abre(ROCOLA_LIBRE_MIN='0'); r.hasta('comprobada de fondo')
    si('renombrada con la fecha repuesta: ya no es la del disco', 'ya no es la del disco' in r.bitacora(), r.bitacora()[-600:])
    ok = espera(lambda: '09 Renombrada' in lee(r.d + '/rocola_biblioteca.txt'), 90); r.cierra()
    si('y la biblioteca se lee otra vez: la cancion nueva esta', ok)

def cortada():
    print('== cortada: biblioteca guardada a la mitad y un archivo reescrito')
    r = Rocola('cortada'); r.primera()
    f = r.d + '/rocola_biblioteca.txt'; entero = os.path.getsize(f)
    os.truncate(f, entero // 2)
    for x in ('.bak', '.tmp'):
        if os.path.exists(f + x): os.remove(f + x)
    with open(r.cancion(2), 'ab') as h: h.write(b'\0' * 100)
    r.abre(); ok = r.hasta('no se pudo leer: se lee el disco') and espera(lambda: os.path.getsize(f) >= entero - 20, 60); r.hasta('el indice del buscador nuevo'); r.cierra()
    si('la biblioteca se vuelve a guardar entera', ok, (entero, os.path.getsize(f), r.bitacora()[-600:]))
    r.abre(); r.hasta('comprobada de fondo'); r.cierra()
    si('y el siguiente arranque publica antes y vale', PUBLICA_YA in r.bitacora() and 'la biblioteca publicada vale:' in r.bitacora(), r.bitacora()[-600:])

def indice():
    print('== indice: sin indice que valga y reanudando una cancion, se arma y SE GUARDA')
    r = Rocola('indice', carpetas=8); r.primera(); dic = r.disco + '/catalogo/rocola_musica_dic.bin'
    for vez in (1, 2, 3):
        if os.path.exists(dic): os.remove(dic)
        r.pedir_estado(r.cancion(1)); r.abre(); ok = r.hasta('el indice del buscador nuevo') and espera(lambda: os.path.exists(dic), 20); r.cierra()
        si('reanudando, vez %d: el indice queda guardado' % vez, ok, r.bitacora()[-600:])
    r.abre(); r.hasta('el indice del buscador nuevo'); r.cierra()
    si('y el arranque siguiente lo lee ya armado', 'leido ya armado del disco' in r.bitacora(), r.bitacora()[-600:])

def mft():
    print('== mft: la tabla muy partida (lista de atributos) se lee entera; si no se sabe donde esta, no se dice que si')
    r = Rocola('mft')
    for con, dice in (('', '16 de 160 KB leidos'), ('lista', '160 de 160 KB leidos')):
        img = r.o + '/ntfs%s.img' % con; subprocess.check_call([sys.executable, G + '/mft.py', img] + ([con] if con else []))
        r.abre(ROCOLA_MFT=img); r.hasta('tabla de archivos del disco'); r.cierra()
        l = [x for x in r.bitacora().splitlines() if 'tabla de archivos del disco' in x]
        si(('con la lista: ' if con else 'sin la lista: ') + dice, bool(l) and dice in l[0] and ('muy partida' in l[0]) == (con == ''), l)

def listas():
    print('== listas: al publicar no queda en memoria ninguna lista de carpetas')
    r = Rocola('listas'); r.primera(); os.remove(r.d + '/rocola_carpetas68.txt')
    r.abre(); r.hasta('quedan con'); r.cierra()
    si('comprobando antes de ensenar la pared: quedan con 0', 'quedan con 0 en memoria' in r.bitacora(), r.bitacora()[-600:])
    r.abre(); r.hasta('quedan con'); r.cierra()
    si('publicando antes: quedan con 0', 'quedan con 0 en memoria' in r.bitacora(), r.bitacora()[-600:])

def spotify():
    print('== spotify: la pared y los creditos no esperan; al prender, la que se reanuda conserva su turno')
    uri = 'spotify:track:fHZdSEGAAAAAAAAAAAAAAA'
    # reabre: la rocola que se reabre (como la 67: la local entra cuando la de Spotify no empieza, ~12 s). prende: recien prendido, la de Spotify primero
    for nom, sesion, frio in (('reabre', 15, '0'), ('prende', 9, '1'), ('sin-sesion', 100, '1')):
        r = Rocola('sp-' + nom, ajustes='spotify=1\r\n'); r.primera()
        open(r.d + '/rocola_estado_spotify.txt', 'w').write('%s\tDe Spotify\tArtista\tDisco\t60000\t\t\t0\n' % uri)
        vig = r.o + '/vigilante.sh'
        open(vig, 'w').write('#!/bin/bash\n# (el vigilante falso, mas tarde: la sesion llega a los %d s)\nt=0; while [ $t -lt %d ]; do kill -0 $PPID 2>/dev/null || exit 0; sleep 1; t=$((t+1)); done\nexec "%s" "$@"\n' % (sesion, sesion, os.environ['VIGILANTE']))
        os.chmod(vig, 0o755); os.makedirs(r.o + '/soloist')
        r.pedir_estado(uri, cola=[r.cancion(1)])
        r.abre(ROCOLA_ARR68_FRIO=frio, ROCOLA_SOLOIST_BIN=vig, ROCOLA_SOLOIST_DATOS=r.o + '/soloist', SOLOIST_FALSO_BIN=os.environ['FALSO'], SOLOIST_FALSO_LOG=r.o + '/falso.txt',
               ROCOLA_PULSA='5:67')   # (una moneda a los 5 s, todavia sin sesion)
        r.hasta(PUBLICA_YA, 30); tp = time.time() - r.t0
        si('%s: la biblioteca se publica sin esperar (%.1f s)' % (nom, tp), PUBLICA_YA in r.bitacora() and tp < 7, r.bitacora()[-400:])
        mas = espera(lambda: re.search(r'^creditos=7\r?$', r.estado(), re.M) is not None, 9 - min(8, time.time() - r.t0) + 3)
        si('%s: la moneda entra sin esperar (3 + 4 creditos)' % nom, mas, r.estado())
        def suena():
            m = re.search(r'^sonando=\w\|(.*?)\r?$', r.estado(), re.M); return m.group(1) if m else ''
        primero = ['']
        def algo():
            s = suena()
            # (lo guardado dice que suena la de Spotify desde antes de abrir: vale cuando el Soloist la recibio)
            if s.endswith('.mp3'): primero[0] = 'local'
            elif 'spotify:track:' in lee(r.o + '/falso.txt') and 'play' in lee(r.o + '/falso.txt'): primero[0] = 'spotify'
            return primero[0] != ''
        espera(algo, 45); cuando = time.time() - r.t0
        esperado = {'reabre': ('local', 0, 15), 'prende': ('spotify', 8, 17), 'sin-sesion': ('local', 17, 26)}[nom]
        si('%s: empieza %s (fue %s a los %.1f s)' % (nom, esperado[0], primero[0], cuando), primero[0] == esperado[0] and esperado[1] <= cuando <= esperado[2], r.bitacora()[-900:])
        si('%s: los creditos siguen en 7' % nom, re.search(r'^creditos=7\r?$', r.estado(), re.M) is not None, r.estado())
        si('%s: la otra sigue en la fila' % nom, (uri if esperado[0] == 'local' else r.cancion(1)) in r.estado(), r.estado())
        r.cierra()

for e in os.environ['ESCENAS'].split():
    try: globals()[e]()
    except Exception as ex:
        si(e + ': la escena termina', False, repr(ex))
print('TODO BIEN (%d comprobaciones)' % bien if mal == 0 else '%d MAL de %d' % (mal, mal + bien))
sys.exit(1 if mal else 0)
