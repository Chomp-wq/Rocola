#!/usr/bin/env python3
# EL SERVIDOR DE MENTIRA DEL PAQUETE DE PORTADAS (4-12-2026, las escenas «actualiza-portadas» de prueba.sh): sirve una carpeta por HTTP en 127.0.0.1
# (el manifiesto rocola_portadas.txt y sus partes .pak) y, si se le pide, MUY DESPACIO (KBS kilobytes por segundo), para ver el avance moverse.
#   python3 portadas_falso.py CARPETA ARCHIVO_DEL_PUERTO [KBS]
import http.server, socketserver, sys, os, time

carpeta, archivo_puerto = sys.argv[1], sys.argv[2]
kbs = int(sys.argv[3]) if len(sys.argv) > 3 else 0


class H(http.server.BaseHTTPRequestHandler):
    def log_message(self, *a):
        pass

    def do_GET(self):
        nombre = os.path.basename(self.path.split('?')[0])
        ruta = os.path.join(carpeta, nombre)
        if not nombre or not os.path.isfile(ruta):
            self.send_response(404); self.send_header('Content-Length', '0'); self.end_headers(); return
        n = os.path.getsize(ruta)
        self.send_response(200); self.send_header('Content-Length', str(n)); self.send_header('Content-Type', 'application/octet-stream'); self.end_headers()
        trozo = 32768
        with open(ruta, 'rb') as f:
            while True:
                b = f.read(trozo)
                if not b:
                    break
                try:
                    self.wfile.write(b)
                except Exception:
                    return
                if kbs > 0 and nombre.endswith('.pak'):
                    time.sleep(len(b) / (kbs * 1024.0))


class S(socketserver.ThreadingMixIn, http.server.HTTPServer):
    daemon_threads = True


s = S(('127.0.0.1', 0), H)
with open(archivo_puerto + '.n', 'w') as f:
    f.write(str(s.server_address[1]))
os.rename(archivo_puerto + '.n', archivo_puerto)
s.serve_forever()
