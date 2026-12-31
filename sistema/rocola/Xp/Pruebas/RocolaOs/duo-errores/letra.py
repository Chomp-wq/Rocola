# AJUSTAR LA LETRA DESDE EL CELULAR con la rocola entera y un LRCLIB falso (letra inventada, un verso cada 2 s): lo que ve el celular, el verso que lleva la rocola,
# que se recuerde al reabrir (aunque se vaya la luz) y que solo lo mueva el dueno. Lo llama prueba.sh.
import json, http.server, os, signal, sys, threading, time
G = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(G, '..', 'telefono59-nuevo'))
os.environ['ESCENAS'] = ''
import api as A
bien = [0, 0]
def si(que, v, d=None):
    bien[0 if v else 1] += 1; print(('BIEN  ' if v else 'MAL   ') + que + ('' if v or d is None else '   [%s]' % str(d)[:300]), flush=True)
class H(http.server.BaseHTTPRequestHandler):
    def do_GET(h):
        t = '\n'.join('[%02d:%05.2f] Verso inventado numero %d' % (i * 2 // 60, i * 2 % 60 + 1, i) for i in range(20))
        c = json.dumps({'syncedLyrics': t, 'plainLyrics': 'x', 'duration': 40}).encode()
        h.send_response(200); h.send_header('Content-Type', 'application/json'); h.send_header('Content-Length', str(len(c))); h.end_headers(); h.wfile.write(c)
    def log_message(h, *a): pass
srv = http.server.ThreadingHTTPServer(('127.0.0.1', A.PUERTO + 9), H); threading.Thread(target=srv.serve_forever, daemon=True).start()

r = A.Rocola('letra-ajuste', extra={'ROCOLA_LETRA_API': 'http://127.0.0.1:%d' % (A.PUERTO + 9), 'ROCOLA_RED_PRUEBA': '1', 'ROCOLA_LETRA_LOG': os.path.join(A.W, 'cielo.log')}, ajustes='letra_ia=0\nletra_alinea=0\n')
if not r.arranca(): sys.exit(1)
A.espera(lambda: len(A.locales('cuarenta')) > 0, 60)
letra = lambda k=None: A.pide('GET', 'api/c59/letra', k=k)[1]
def pon(): return A.pon('cuarenta')
def ajusta(k=None, **q): return A.pide('POST', 'api/c59/letra-ajuste', k=k, **q)
def verso():   # el que la rocola dice que se canta (lo pone cada segundo) contra el que toca por lo que se oye
    try: v = int([l for l in open(os.path.join(r.run, 'rocola-xp/letras/estado')) if l.startswith('verso=')][0][6:])
    except Exception: v = -9
    return v
def va(mueve):   # ¿lleva el verso de lo que se oye, con lo movido? (con 1.4 s de margen: el latido)
    o = A.c59().get('oye', -1); toca = lambda t: max(-1, min(19, int((t + mueve - 1) // 2)))
    v = verso(); return toca(o - 1.4) <= v <= toca(o + 0.4)
pon(); si('llega la letra, sin mover', A.espera(lambda: letra().get('estado') == 'si', 25) and letra().get('aj') == 0 and letra()['renglones'][3][0] == 7, letra())
A.espera(lambda: A.c59().get('oye', 0) > 4, 20); si('la rocola lleva el verso de lo que se oye', A.espera(lambda: va(0), 4), (verso(), A.c59().get('oye')))
# EL CIELO: con el reposo abierto (unos 20 s sin tocar nada), el renglon que alumbra la pantalla, cuadro por cuadro (ROCOLA_LETRA_LOG)
LOG = os.path.join(A.W, 'cielo.log')
def cielo(desde): return [(float(l.split('pos=')[1].split()[0]), int(l.split('cosa=')[1].split()[0])) for l in open(LOG).read().split('\n')[:-1] if 'pos=' in l and int(l.split()[0]) >= desde] if os.path.exists(LOG) else []
si('se abre el reposo y el cielo enseña la letra', A.espera(lambda: len(cielo(0)) > 20, 30), len(cielo(0)))
ref, lv = letra()['ref'], A.c59()['lv']
s, j = ajusta(ref=ref, d=500); si('«va tarde»: contesta con la letra medio segundo antes', s == 200 and j['letra']['aj'] == 500 and j['letra']['renglones'][3][0] == 6.5 and j['letra']['ref'] == ref, (s, str(j)[:200]))
si('... y los celulares se enteran (lv)', A.c59()['lv'] > lv)
for i in range(9): ajusta(ref=ref, d=500)
t5 = time.time() * 1000
si('diez veces: 5 s', letra().get('aj') == 5000 and letra()['renglones'][3][0] == 2 and letra()['renglones'][0][0] == 0, letra())
si('la rocola también lleva el verso 5 s antes', A.espera(lambda: va(5), 4), (verso(), A.c59().get('oye')))
time.sleep(3); antes = [c - (p - 1) // 2 for p, c in cielo(0)[:20]]; k = max(set(antes), key=antes.count); l5 = cielo(t5 + 400); mal = [(p, c) for p, c in l5 if not (p + 5 - 1.3) // 2 <= c - k <= (p + 5 - 0.7) // 2]
si('el cielo también va 5 s antes, en todos los cuadros (%d)' % len(l5), len(l5) > 15 and not mal, (k, mal[:5]))
e = letra(A.KE); si('el encargado ve la letra ya movida, sin los botones', e['renglones'][3][0] == 2 and 'aj' not in e, str(e)[:200])
si('... y no la puede mover (403)', ajusta(k=A.KE, ref=ref, d=500)[0] == 403 and letra()['aj'] == 5000)
si('de otra canción: 409; con un salto raro: 400', ajusta(ref='x', d=500)[0] == 409 and ajusta(ref=ref, d=700)[0] == 400 and ajusta(ref=ref)[0] == 400 and letra()['aj'] == 5000)
f = os.path.join(r.d, 'rocola_letra_ajuste.txt'); si('queda guardado', A.espera(lambda: open(f).read().startswith('5000\t'), 5))
r.cierra(signal.SIGKILL); si('se va la luz y vuelve', r.arranca()); A.espera(lambda: len(A.locales('cuarenta')) > 0, 60)
if A.estado().get('suena', {}).get('hay') is not True: pon()
si('... la misma canción sale ya ajustada', A.espera(lambda: letra().get('estado') == 'si', 25) and letra()['aj'] == 5000 and letra()['renglones'][3][0] == 2, letra())
s, j = ajusta(ref=letra()['ref'], normal=1); si('«Regresar a normal»: como llegó', s == 200 and j['letra']['aj'] == 0 and j['letra']['renglones'][3][0] == 7 and A.espera(lambda: open(f).read() == '', 5), (s, str(j)[:200]))
r.cierra()
# UNA DE SPOTIFY (la API y el Soloist FALSOS, compilados: API= y FALSO=, como en ../telefono59-nuevo): se ajusta igual y se recuerda para esa cancion
if os.environ.get('API') and os.environ.get('FALSO'):
    import atexit, subprocess
    sx = os.path.join(G, '..', 'spotify-xp'); B2 = 'http://127.0.0.1:%d' % (A.PUERTO + 8)
    r = A.Rocola('letra-spotify', ajustes='spotify=1\nletra_ia=0\n'); os.makedirs(os.path.join(r.dir, 'soloist')); od = os.path.join(r.dir, 'api'); os.makedirs(od)
    f = os.path.join(r.d, 'rocola_spotify_api.txt'); open(f, 'w').write('client_id=id-de-prueba\nclient_secret=secreto-de-prueba\n'); os.chmod(f, 0o600)
    ap = subprocess.Popen(['dotnet', os.environ['API'] + '/api-falsa.dll', str(A.PUERTO + 8), od, 'id-de-prueba', 'secreto-de-prueba', 'refresco-1'], stdout=open(od + '/salida.txt', 'w'), stderr=subprocess.STDOUT); atexit.register(ap.kill)
    A.espera(lambda: os.path.exists(od + '/listo'), 20)
    r.extra = {'ROCOLA_LETRA_API': 'http://127.0.0.1:%d' % (A.PUERTO + 9), 'ROCOLA_RED_PRUEBA': '1', 'ROCOLA_SPOTIFY_API': B2 + '/v1', 'ROCOLA_SPOTIFY_CUENTAS': B2, 'ROCOLA_CATALOGO_URL': B2 + '/catalogo', 'ROCOLA_PORTADAS_CATALOGO': B2,
               'ROCOLA_SOLOIST_DATOS': os.path.join(r.dir, 'soloist'), 'ROCOLA_SOLOIST_BIN': sx + '/vigilante-falso.sh', 'SOLOIST_FALSO_BIN': os.environ['FALSO'], 'SOLOIST_FALSO_LOG': r.dir + '/falso.txt', 'VIGILANTE_FALSO_LOG': r.dir + '/vigilante.txt'}
    if not r.arranca(): sys.exit(1)
    j = {}
    def busca(): j.clear(); j.update(A.get('api/c59/buscar', q='inventad')); return bool(j.get('spotify'))
    A.espera(busca, 60); c = max(j['spotify'], key=lambda x: x['seg']); print('      %s, %d s' % (c['titulo'], c['seg']))
    def pon():
        busca(); return A.pide('POST', 'api/pedir/poner', id=[x for x in j['spotify'] if x['titulo'] == c['titulo']][0]['ref'])[0]
    si('Spotify: suena y llega su letra, sin mover', pon() == 200 and A.espera(lambda: letra().get('estado') == 'si' and letra()['titulo'] == c['titulo'], 40) and letra()['aj'] == 0, letra())
    s, k = ajusta(ref=letra()['ref'], d=-500); si('Spotify: «va adelantada» la atrasa medio segundo', s == 200 and k['letra']['aj'] == -500 and k['letra']['renglones'][3][0] == 7.5, (s, str(k)[:200]))
    si('Spotify: la canción acaba', A.espera(lambda: not (A.estado().get('suena') or {}).get('hay'), c['seg'] + 20))
    si('Spotify: al pedirla otra vez sale ya ajustada', pon() == 200 and A.espera(lambda: letra().get('estado') == 'si', 40) and letra()['aj'] == -500 and letra()['renglones'][3][0] == 7.5, letra())
    r.cierra()
print('duo, letra: %d bien, %d mal' % tuple(bien)); sys.exit(1 if bien[1] else 0)
