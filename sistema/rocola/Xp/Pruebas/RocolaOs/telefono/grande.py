#!/usr/bin/env python3
# (la 59, ERRORES-59 punto 19) UNA SUBIDA QUE LA ROCOLA NO LEE ENTERA: la grabacion del barrido que dice pesar 250 MB (pasa del tope de 200).
#   python3 grande.py PUERTO RUTA      (RUTA: /t/<llave>/api/bocinas/grabacion?nombre=grande.wav)
# Manda la cabecera y el cuerpo a trozos, como un navegador; lee lo que conteste la rocola, y DESPUES intenta mandar 2 MB mas en 1 s:
#   «respuesta CODIGO CUERPO»  lo que contesto (o «respuesta ninguna»)
#   «reset si|no»               si la conexion se corto de golpe (un «reset») antes de leer la respuesta entera
#   «despues ok|reset»          si despues de contestar la rocola aun recibe (cierra sin cortar) o ya mando un «reset» (cerro con lo demas sin leer)
import socket, select, sys, time
puerto, ruta = int(sys.argv[1]), sys.argv[2]
LARGO = 250 << 20
s = socket.create_connection(('127.0.0.1', puerto))
s.setblocking(False)
cab = ('POST %s HTTP/1.1\r\nHost: 127.0.0.1\r\nContent-Type: audio/wav\r\nContent-Length: %d\r\n\r\n' % (ruta, LARGO)).encode()
pend = cab; trozo = b'\0' * 65536; mandado = 0; resp = b''; reset = False; fin = False
t0 = time.time()
while time.time() - t0 < 20 and not fin:
    r, w, _ = select.select([s], [s] if mandado < (16 << 20) else [], [], 0.5)
    if r:
        try:
            d = s.recv(65536)
            if not d: fin = True
            resp += d
        except ConnectionResetError: reset = True; break
        except BlockingIOError: pass
    if w and not fin:
        try:
            if pend: n = s.send(pend); pend = pend[n:]
            else: mandado += s.send(trozo)
        except BlockingIOError: pass
        except (BrokenPipeError, ConnectionResetError): reset = True; break
    if b'\r\n\r\n' in resp:
        c, cuerpo = resp.split(b'\r\n\r\n', 1)
        lg = [l for l in c.split(b'\r\n') if l.lower().startswith(b'content-length:')]
        if lg and len(cuerpo) >= int(lg[0].split(b':')[1]): break
if b'\r\n\r\n' in resp:
    c, cuerpo = resp.split(b'\r\n\r\n', 1)
    print('respuesta', c.split(b'\r\n')[0].split(b' ')[1].decode(), cuerpo.decode('utf-8', 'replace'))
else:
    print('respuesta ninguna')
print('reset', 'si' if reset else 'no')
# despues: ¿la rocola aun recibe lo que el navegador sigue mandando?
time.sleep(0.3)
ok = True; t1 = time.time(); dos = 0
while time.time() - t1 < 1.0 and dos < (2 << 20):
    try:
        _, w, _ = select.select([], [s], [], 0.2)
        if w: dos += s.send(trozo)
    except BlockingIOError: pass
    except (BrokenPipeError, ConnectionResetError): ok = False; break
print('despues', 'ok' if ok else 'reset', dos)
s.close()
