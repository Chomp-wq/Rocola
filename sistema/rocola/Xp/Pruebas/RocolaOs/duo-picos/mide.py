# LOS PICOS AL EMPEZAR CADA CANCION, con la rocola entera en NativeAOT y dos nucleos (el 0 y el 1). Los hilos del dibujo por programa (llvmpipe: aqui no hay Radeon) se apartan a los
# nucleos 2 y 3. Pide canciones desde el «telefono» y apunta cada cambio de tarea (sched_switch) de los nucleos 0 y 1. Pide root, perf y 4 nucleos.
#   PERF=/ruta/perf D0=DATOS PUERTO=19700 python3 mide.py SALIDA CARPETA-NATIVA ESCENA [clave=valor...]     luego:  python3 ritmo.py SALIDA...
#     D0: datos con musica/ ya leidos una vez y con rocola_teclas.txt (sin el, la rocola se queda en «configurar botones» y no se mide la pantalla de siempre); canciones de 90 s o mas cuyo titulo empiece con lo que diga BUSCA (de fabrica «Pieza»), N (4)
#     ESCENA: ritmo (sched_switch) o perfil (perf cada ms con las funciones: perf script -F comm,tid,time,ip,sym,dso)
import os, sys, time, json, subprocess, shutil, signal, threading, http.server
S, PROG, ESC = os.path.abspath(sys.argv[1]), os.path.abspath(sys.argv[2]), sys.argv[3]; G = os.path.dirname(os.path.abspath(__file__))
PERF, N, BUSCA = os.environ.get('PERF', 'perf'), int(os.environ.get('N', '4')), os.environ.get('BUSCA', 'Pieza')
os.environ.update(W=S, PUERTO=os.environ.get('PUERTO', '19700'), RX='x', ESCENAS=''); shutil.rmtree(S, ignore_errors=True); os.makedirs(S + '/alsa')
subprocess.run(['gcc', '-shared', '-fPIC', '-DPIC', '-O2', '-o', S + '/alsa/libasound_module_pcm_reloj.so', G + '/../../Windows/alsa/reloj.c', '-lasound'], check=True)
copia = shutil.copytree; shutil.copytree = lambda a, b, *r, **k: copia(a, b, copy_function=lambda x, y, **q: os.link(x, y) if x.endswith(('.mp3', '.jpg')) else shutil.copy2(x, y))
sys.path.insert(0, G + '/../telefono59-nuevo'); import api as A
A.RX[:] = ['taskset', '-c', '0,1', PROG + '/rocola-xp']
class L(http.server.BaseHTTPRequestHandler):   # un LRCLIB falso: letra inventada con tiempos
    def do_GET(h):
        c = json.dumps({'syncedLyrics': '\n'.join('[%02d:%05.2f] Verso inventado numero %d de esta cancion que sigue' % (i * 3 // 60, i * 3 % 60 + 1, i) for i in range(24)), 'plainLyrics': 'x', 'duration': 75}).encode()
        h.send_response(200); h.send_header('Content-Type', 'application/json'); h.send_header('Content-Length', str(len(c))); h.end_headers(); h.wfile.write(c)
    def log_message(h, *a): pass
threading.Thread(target=http.server.ThreadingHTTPServer(('127.0.0.1', A.PUERTO + 9), L).serve_forever, daemon=True).start()
r = A.Rocola('r', extra={'ROCOLA_LETRA_API': 'http://127.0.0.1:%d' % (A.PUERTO + 9), 'ROCOLA_RED_PRUEBA': '1'}, ajustes='\n'.join(sys.argv[4:]) + '\n')
assert r.arranca() and A.espera(lambda: len(A.locales(BUSCA)) >= N, 240); time.sleep(30)
for t in os.listdir('/proc/%d/task' % r.p.pid):
    if open('/proc/%d/task/%s/comm' % (r.p.pid, t)).read().startswith('llvmpipe'): os.sched_setaffinity(int(t), {2, 3})
json.dump([int(t) for t in os.listdir('/proc/%d/task' % r.p.pid)], open(S + '/hilos.json', 'w'))
que = ['-m', '4M', '-e', 'sched:sched_switch', '-C', '0,1'] if ESC == 'ritmo' else ['-F', '1000', '-e', 'cpu-clock', '--call-graph', 'fp', '-p', str(r.p.pid)]
pf = subprocess.Popen(['taskset', '-c', '2,3', PERF, 'record', '-q', '-k', 'CLOCK_MONOTONIC', '-o', S + '/perf.data'] + que); time.sleep(2)
for i in range(N): A.pide('POST', 'api/pedir/poner', id=A.locales(BUSCA)[i]['ref']); time.sleep(.5)
ev = []; ant = None
while len(ev) < N:
    s = A.estado().get('suena') or {}; t = s.get('titulo') if s.get('hay') else None
    if t and t != ant: ev.append((time.clock_gettime(time.CLOCK_MONOTONIC), 'suena ' + t)); print('%.1f %s' % ev[-1], flush=True); ant = t
    time.sleep(.2)
time.sleep(5); pf.send_signal(signal.SIGINT); pf.wait(); json.dump(ev, open(S + '/ev.json', 'w')); shutil.copy(r.d + '/rocola_os_bitacora.txt', S); r.cierra()
